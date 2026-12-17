using GHCAA.Application.DTOs;
using GHCAA.Application.Interfaces;
using GHCAA.Domain;
using GHCAA.Domain.Models;
using GHCAA.Infrastructure.Data;
using GHCAA.Infrastructure.Options;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;
using System.Security.Cryptography;
using static GHCAA.Domain.Enums;

namespace GHCAA.Infrastructure.Services;

// Spec 023 (37.12d). Appointing, accepting and ending election appointments.
public sealed class ElectionAppointmentService(
    ApplicationDbContext db,
    IOrgConfigService orgConfig,
    IElectionAccessService access,
    ICommunicationService communication,
    INotificationService notifications,
    ITokenService tokens,
    IOptions<AppSettingsOptions> appSettings,
    ILogger<ElectionAppointmentService> logger,
    IElectionFreezeService freeze,
    IElectionAuditWriter? audit = null) : IElectionAppointmentService
{
    private readonly IElectionAuditWriter _audit = audit ?? new ElectionAuditWriter(db);
    public async Task<(bool Success, string? Error, ElectionAppointmentDto? Appointment)> AppointAsync(int electionId, AppointDto dto, int actorUserId, CancellationToken ct)
    {
        if (!await db.Elections.AnyAsync(x => x.Id == electionId, ct))
            return (false, Constants.Elections.Replies.NotFound, null);
        await freeze.EnsureNotFrozenAsync(Constants.Elections.FrozenRules.Appointment, new { action = "appoint", dto.PersonaId, dto.MemberId }, electionId, ct);
        var persona = await db.ElectionPersonas.FirstOrDefaultAsync(x => x.Id == dto.PersonaId && x.IsActive, ct);
        if (persona is null)
            return (false, "persona-not-found", null);
        if (!await MayAppointAsync(electionId, actorUserId, ct))
            return (false, "forbidden", null);

        User? user;
        string displayName, email;
        string? phone;
        var createdUser = false;

        if (dto.MemberId is int memberId)
        {
            var member = await db.Members.FirstOrDefaultAsync(x => x.Id == memberId && x.Status == MembershipStatus.Active, ct);
            if (member is null)
                return (false, "member-not-found", null);
            if (await access.IsNomineeAsync(electionId, member.Id, ct))
                return (false, Constants.Elections.ConflictErrors.AppointeeIsNominee, null);
            user = await db.Users.FirstOrDefaultAsync(x => x.MemberId == member.Id, ct);
            if (user is null)
                return (false, "member-no-login", null);
            (displayName, email, phone) = (member.FullName, member.Email, member.MobileNo);
        }
        else
        {
            email = dto.Email!.Trim();
            var lower = email.ToLower();
            if (await db.Members.IgnoreQueryFilters().AnyAsync(x => x.Email.ToLower() == lower, ct))
                return (false, "email-is-member", null);

            user = await db.Users.FirstOrDefaultAsync(x => x.MemberId == null && x.Username.ToLower() == lower, ct);
            if (user is null)
            {
                user = new User
                {
                    Username = email,
                    PasswordHash = BCrypt.Net.BCrypt.HashPassword(Convert.ToBase64String(RandomNumberGenerator.GetBytes(32))),
                    MustChangePassword = true,
                    IsActive = true
                };
                db.Users.Add(user);
                createdUser = true;
            }
            else
            {
                // A past revoke may have switched the login off.
                user.IsActive = true;
            }
            (displayName, phone) = (dto.DisplayName!.Trim(), dto.Phone?.Trim());
        }

        if (!createdUser && await db.ElectionAppointments.AnyAsync(x => x.ElectionId == electionId && x.PersonaId == persona.Id && x.UserId == user.Id && x.RevokedAt == null, ct))
            return (false, "duplicate", null);
        if (dto.IsReturningOfficer)
        {
            // The one-officer index ignores ExpiresAt, so an expired row would block every new one. Close it first.
            var now = DateTime.UtcNow;
            await db.ElectionAppointments
                .Where(x => x.ElectionId == electionId && x.IsReturningOfficer && x.RevokedAt == null && x.ExpiresAt != null && x.ExpiresAt <= now)
                .ExecuteUpdateAsync(s => s
                    .SetProperty(x => x.RevokedAt, now)
                    .SetProperty(x => x.RevokedByUserId, actorUserId)
                    .SetProperty(x => x.RevokedReason, Constants.Elections.AppointmentExpiredReason), ct);
            if (await ReturningOfficerTakenAsync(electionId, ct))
                return (false, "returning-officer-taken", null);
        }

        var appointment = new ElectionAppointment
        {
            ElectionId = electionId,
            PersonaId = persona.Id,
            User = user,
            MemberId = dto.MemberId,
            DisplayName = displayName,
            IsReturningOfficer = dto.IsReturningOfficer,
            Email = email,
            Phone = phone,
            AppointedByUserId = actorUserId,
            AppointedAt = DateTime.UtcNow
        };
        db.ElectionAppointments.Add(appointment);
        try
        {
            await db.SaveChangesAsync(ct);
        }
        catch (DbUpdateException) when (dto.IsReturningOfficer)
        {
            // Two appointments raced past the check above and the unique index stopped the second.
            db.Entry(appointment).State = EntityState.Detached;
            if (createdUser)
                db.Entry(user).State = EntityState.Detached;
            if (!await ReturningOfficerTakenAsync(electionId, ct))
                throw;
            return (false, "returning-officer-taken", null);
        }

        await _audit.AppendAsync(electionId, Constants.Elections.AuditActions.Appointed, actorUserId, new { appointmentId = appointment.Id, isReturningOfficer = dto.IsReturningOfficer }, ct);
        await _audit.SaveAsync(ct);
        await SendInviteAsync(appointment, persona, user, ct);

        return (true, null, (await LoadAsync(db.ElectionAppointments.Where(x => x.Id == appointment.Id), ct)).Single());
    }

    private Task<bool> ReturningOfficerTakenAsync(int electionId, CancellationToken ct) =>
        db.ElectionAppointments.AnyAsync(x => x.ElectionId == electionId && x.IsReturningOfficer && x.RevokedAt == null, ct);

    public async Task<(bool Success, string? Error)> AcceptAsync(int appointmentId, int userId, AcceptAppointmentDto dto, string? ip, CancellationToken ct)
    {
        var appointment = await db.ElectionAppointments.Include(x => x.Persona)
            .FirstOrDefaultAsync(x => x.Id == appointmentId && x.UserId == userId && x.RevokedAt == null, ct);
        // Loaded on its own so the User filter cannot hide the appointment row. An archived user is
        // not found here, so cannot accept.
        var user = await db.Users.Include(u => u.Roles).FirstOrDefaultAsync(u => u.Id == userId, ct);
        if (appointment is null || user is null)
            return (false, Constants.Elections.Replies.NotFound);
        // Accepting makes a pending appointment live, so it is frozen too. Declining is not,
        // because it only takes someone out.
        await freeze.EnsureNotFrozenAsync(Constants.Elections.FrozenRules.Appointment, new { action = "accept", appointmentId }, appointment.ElectionId, ct);
        if (appointment.AcceptedAt is not null)
            return (false, "already-accepted");
        if (appointment.ExpiresAt is DateTime expires && expires <= DateTime.UtcNow)
            return (false, "expired");
        if (!dto.AgreeToDeclaration)
            return (false, "declaration-required");
        if (user.MemberId is int memberId && await access.IsNomineeAsync(appointment.ElectionId, memberId, ct))
            return (false, Constants.Elections.ConflictErrors.AppointeeIsNominee);

        var now = DateTime.UtcNow;
        appointment.AcceptedAt = now;
        appointment.DeclarationSignedAt = now;
        appointment.DeclarationTextSnapshot = appointment.Persona!.DeclarationText;
        appointment.SignedFromIp = ip;
        await _audit.AppendAsync(appointment.ElectionId, Constants.Elections.AuditActions.AppointmentAccepted, userId, new { appointmentId }, ct);

        if (!user.Roles.Any(r => r.Name == Constants.Roles.ElectionOfficial))
        {
            // The role is seeded at boot, so a fresh database without the seeder run may lack it.
            var role = await db.Roles.FirstOrDefaultAsync(r => r.Name == Constants.Roles.ElectionOfficial, ct)
                ?? db.Roles.Add(new Role { Name = Constants.Roles.ElectionOfficial }).Entity;
            user.Roles.Add(role);
        }
        // No new stamp here. Adding a role takes nothing away, and the client's refresh picks it
        // up. A new stamp made SecurityStampMiddleware reject that refresh, since it still carries
        // the old access token, and the client logged the new official out.

        await _audit.SaveAsync(ct);
        return (true, null);
    }

    public async Task<(bool Success, string? Error)> DeclineAsync(int appointmentId, int userId, string? reason, CancellationToken ct)
    {
        var appointment = await db.ElectionAppointments.FirstOrDefaultAsync(x => x.Id == appointmentId && x.UserId == userId && x.RevokedAt == null, ct);
        if (appointment is null)
            return (false, Constants.Elections.Replies.NotFound);

        appointment.RevokedAt = DateTime.UtcNow;
        appointment.RevokedByUserId = userId;
        appointment.RevokedReason = string.IsNullOrWhiteSpace(reason) ? "Declined" : $"Declined: {reason.Trim()}";
        await _audit.AppendAsync(appointment.ElectionId, Constants.Elections.AuditActions.AppointmentRevoked, userId, new { appointmentId, declined = true }, ct);
        await _audit.SaveAsync(ct);

        await EndAccessIfNoneLeftAsync(userId, ct);
        return (true, null);
    }

    public async Task<(bool Success, string? Error)> RevokeAsync(int appointmentId, int actorUserId, string? reason, CancellationToken ct)
    {
        var appointment = await db.ElectionAppointments.FirstOrDefaultAsync(x => x.Id == appointmentId && x.RevokedAt == null, ct);
        if (appointment is null)
            return (false, Constants.Elections.Replies.NotFound);
        if (!await MayAppointAsync(appointment.ElectionId, actorUserId, ct))
            return (false, "forbidden");
        // FR-040: revoking inside the window goes through the emergency path (37.13r), not this one.
        await freeze.EnsureNotFrozenAsync(Constants.Elections.FrozenRules.AppointmentRevoke, new { action = "revoke", appointmentId, reason }, appointment.ElectionId, ct);

        appointment.RevokedAt = DateTime.UtcNow;
        appointment.RevokedByUserId = actorUserId;
        appointment.RevokedReason = reason?.Trim();
        await _audit.AppendAsync(appointment.ElectionId, Constants.Elections.AuditActions.AppointmentRevoked, actorUserId, new { appointmentId }, ct);
        await _audit.SaveAsync(ct);

        await EndAccessIfNoneLeftAsync(appointment.UserId, ct);
        return (true, null);
    }

    public async Task EndAllAsync(int electionId, string reason, CancellationToken ct)
    {
        var open = await db.ElectionAppointments.Where(x => x.ElectionId == electionId && x.RevokedAt == null).ToListAsync(ct);
        if (open.Count == 0)
            return;

        var now = DateTime.UtcNow;
        foreach (var appointment in open)
        {
            appointment.RevokedAt = now;
            appointment.RevokedReason = reason;
            await _audit.AppendAsync(electionId, Constants.Elections.AuditActions.AppointmentRevoked, null, new { appointmentId = appointment.Id, ended = true }, ct);
        }
        await _audit.SaveAsync(ct);

        foreach (var userId in open.Select(x => x.UserId).Distinct())
            await EndAccessIfNoneLeftAsync(userId, ct);
    }

    public async Task EndAccessIfNoneLeftAsync(int userId, CancellationToken ct)
    {
        if (await db.ElectionAppointments.Where(ElectionAppointment.LiveAt(DateTime.UtcNow)).AnyAsync(x => x.UserId == userId, ct))
            return;

        var user = await db.Users.Include(x => x.Roles).FirstOrDefaultAsync(x => x.Id == userId, ct);
        if (user is null)
            return;

        var role = user.Roles.FirstOrDefault(r => r.Name == Constants.Roles.ElectionOfficial);
        if (role is not null)
        {
            user.Roles.Remove(role);
            user.RotateSecurityStamp();
        }
        // Someone let in only to run an election has nothing left to sign in for.
        if (user.MemberId is null && user.Roles.Count == 0)
            user.IsActive = false;

        await db.SaveChangesAsync(ct);
        if (role is not null)
            await tokens.RevokeAllRefreshTokensAsync(userId, ct);
    }

    public async Task<(bool Success, string? Error)> DeclareConflictAsync(int appointmentId, int nominationId, ElectionConflictRelation relation, int actorUserId, CancellationToken ct)
    {
        if (!Enum.IsDefined(relation))
            return (false, Constants.Elections.Replies.Invalid);
        var appointment = await db.ElectionAppointments.FirstOrDefaultAsync(x => x.Id == appointmentId && x.RevokedAt == null, ct);
        if (appointment is null || !await db.Nominations.AnyAsync(x => x.Id == nominationId && x.ElectionId == appointment.ElectionId, ct))
            return (false, Constants.Elections.Replies.NotFound);
        if (appointment.UserId != actorUserId && !await MayAppointAsync(appointment.ElectionId, actorUserId, ct))
            return (false, "forbidden");
        // The same tie declared twice changes nothing, so it adds no row and no audit entry.
        if (await db.ElectionConflictDeclarations.AnyAsync(x => x.AppointmentId == appointmentId && x.NominationId == nominationId && x.Relation == relation, ct))
            return (true, null);

        db.ElectionConflictDeclarations.Add(new ElectionConflictDeclaration
        {
            AppointmentId = appointmentId,
            NominationId = nominationId,
            Relation = relation,
            DeclaredByUserId = actorUserId,
            DeclaredAt = DateTime.UtcNow,
        });
        await _audit.AppendAsync(appointment.ElectionId, Constants.Elections.AuditActions.ConflictDeclared, actorUserId,
            new { appointmentId, nominationId, relation = relation.ToString() }, ct);
        await _audit.SaveAsync(ct);
        return (true, null);
    }

    public async Task<IReadOnlyList<ElectionConflictDto>> ListConflictsAsync(int electionId, CancellationToken ct) =>
        await (from d in db.ElectionConflictDeclarations
               join a in db.ElectionAppointments on d.AppointmentId equals a.Id
               where a.ElectionId == electionId
               orderby d.DeclaredAt
               select new ElectionConflictDto(d.Id, d.AppointmentId, a.DisplayName, d.NominationId, d.Relation, d.DeclaredAt))
            .ToListAsync(ct);

    public async Task<IReadOnlyList<ElectionAppointmentDto>?> ListAsync(int electionId, int actorUserId, CancellationToken ct)
    {
        if (!await HasAsync(electionId, actorUserId, ElectionPermission.ViewDashboard, ct))
            return null;
        return await LoadAsync(db.ElectionAppointments.Where(x => x.ElectionId == electionId), ct);
    }

    public Task<IReadOnlyList<ElectionAppointmentDto>> ListMineAsync(int userId, CancellationToken ct) =>
        LoadAsync(db.ElectionAppointments.Where(x => x.UserId == userId && x.RevokedAt == null), ct);

    public async Task<IReadOnlyList<ElectionAppointmentSummaryDto>> ListLiveSummariesAsync(int userId, CancellationToken ct) =>
        await db.ElectionAppointments.Where(ElectionAppointment.LiveAt(DateTime.UtcNow)).Where(x => x.UserId == userId)
            .OrderBy(x => x.ElectionId)
            .Select(x => new ElectionAppointmentSummaryDto(x.ElectionId, x.Election!.Title, x.Persona!.Name, x.Persona.Permissions))
            .ToListAsync(ct);

    // Admin appoints until a persona that takes over from admin is live on the election, unless the
    // org config keeps admin in control. After that only AppointOfficials holders or a SuperAdmin may.
    private Task<bool> MayAppointAsync(int electionId, int actorUserId, CancellationToken ct) =>
        HasAsync(electionId, actorUserId, ElectionPermission.AppointOfficials, ct);

    // Services get a user id, not claims, so the roles come from the database.
    private async Task<bool> HasAsync(int electionId, int userId, ElectionPermission needed, CancellationToken ct)
    {
        var roles = await db.Users.Where(x => x.Id == userId).SelectMany(x => x.Roles.Select(r => r.Name)).ToListAsync(ct);
        return await access.HasAsync(electionId, userId, roles, needed, ct);
    }

    // A member hears through the portal. Anyone else gets the password-reset link so they can set a
    // password for the new login. The send is best effort; the appointment stands either way.
    private async Task SendInviteAsync(ElectionAppointment appointment, ElectionPersona persona, User user, CancellationToken ct)
    {
        try
        {
            if (appointment.MemberId is int memberId)
            {
                await notifications.CreateNotificationAsync(memberId, "Election appointment",
                    $"You have been appointed {persona.Name}. Open My appointments to accept or decline.",
                    NotificationType.GeneralSystem, AppointmentsUrl, ct);
                return;
            }

            var hours = (await orgConfig.GetConfigAsync()).Elections.InviteLinkHours;
            var token = Guid.NewGuid().ToString("N");
            user.ResetToken = token;
            user.ResetTokenExpiry = DateTime.UtcNow.AddHours(hours);
            await db.SaveChangesAsync(ct);

            var url = $"{appSettings.Value.ClientUrl}/reset-password?email={Uri.EscapeDataString(appointment.Email)}&token={token}&invite=1";
            await communication.SendEmailByCodeAsync(appointment.Email, Constants.TemplateCodes.PasswordReset,
                new Dictionary<string, string> { ["ResetUrl"] = url, ["FullName"] = appointment.DisplayName }, cancellationToken: ct);
        }
        catch (Exception ex)
        {
            logger.LogWarning(ex, "Appointment {AppointmentId} saved but the invite could not be sent.", appointment.Id);
        }
    }

    private const string AppointmentsUrl = "/officials/my-appointments";

    private static async Task<IReadOnlyList<ElectionAppointmentDto>> LoadAsync(IQueryable<ElectionAppointment> query, CancellationToken ct)
    {
        var rows = await query.Include(x => x.Election).Include(x => x.Persona).OrderBy(x => x.AppointedAt).ToListAsync(ct);
        var now = DateTime.UtcNow;
        return rows.Select(x => new ElectionAppointmentDto(
            x.Id, x.ElectionId, x.Election!.Title, x.PersonaId, x.Persona!.Name, x.Persona.DeclarationText,
            x.UserId, x.MemberId, x.DisplayName, x.Email, x.Phone, x.AppointedAt, x.AcceptedAt,
            x.DeclarationSignedAt, x.RevokedAt, x.RevokedReason, x.ExpiresAt, x.IsLive(now), x.IsReturningOfficer)).ToList();
    }
}
