using GHCAA.Application.Interfaces;
using GHCAA.Domain;
using GHCAA.Domain.Models;
using GHCAA.Infrastructure.Data;
using Microsoft.EntityFrameworkCore;
using static GHCAA.Domain.Enums;

namespace GHCAA.Infrastructure.Services;

// Spec 023 (37.12e). No cache: each check is two small queries, and a revoke must take effect at once.
public sealed class ElectionAccessService(ApplicationDbContext db, IOrgConfigService orgConfig) : IElectionAccessService
{
    private static readonly ElectionPermission All =
        Enum.GetValues<ElectionPermission>().Aggregate(ElectionPermission.None, (acc, p) => acc | p);

    // Appeals go to a body independent of the administration, so Admin never decides them.
    private static readonly ElectionPermission AdminDefault = All & ~ElectionPermission.DecideAppeals;

    // An archived user's appointment stays on record for admins but grants nothing (94.5). The
    // navigation join applies User's !IsArchived filter, which is the point here.
    private IQueryable<ElectionAppointment> LiveAppointments() => LiveAppointments(db);

    private static IQueryable<ElectionAppointment> LiveAppointments(ApplicationDbContext db) =>
        db.ElectionAppointments.Where(ElectionAppointment.LiveAt(DateTime.UtcNow)).Where(x => !x.User!.IsArchived);

    // 37.12w. ElectionService counts approvers for the readiness list without taking this service.
    internal static Task<int> LiveApproverCountAsync(ApplicationDbContext db, int electionId, CancellationToken ct) =>
        LiveApprovers(db, electionId).CountAsync(ct);

    internal static async Task<IReadOnlyList<int>> LiveApproverIdsAsync(ApplicationDbContext db, int electionId, CancellationToken ct) =>
        await LiveApprovers(db, electionId).ToListAsync(ct);

    private static IQueryable<int> LiveApprovers(ApplicationDbContext db, int electionId) =>
        LiveAppointments(db).Where(ElectionAppointment.GrantsApprove)
            .Where(x => x.ElectionId == electionId).Select(x => x.UserId).Distinct();

    public async Task<ElectionPermission> GetPermissionsAsync(int electionId, int userId, IReadOnlyCollection<string> roles, CancellationToken ct = default)
    {
        if (roles.Contains(Constants.Roles.SuperAdmin))
            return All;

        var live = await LiveAppointments()
            .Where(x => x.ElectionId == electionId)
            .Select(x => new { x.UserId, x.Persona!.Permissions, x.Persona.TakesOverFromAdmin })
            .ToListAsync(ct);

        var granted = live.Where(x => x.UserId == userId)
            .Aggregate(ElectionPermission.None, (acc, x) => acc | x.Permissions);

        if (!roles.Contains(Constants.Roles.Admin))
            return granted;

        if (live.Any(x => x.TakesOverFromAdmin) && !(await orgConfig.GetConfigAsync()).Elections.AdminKeepsControlAfterHandover)
            return granted;

        return granted | AdminDefault;
    }

    public async Task<bool> HasAsync(int electionId, int userId, IReadOnlyCollection<string> roles, ElectionPermission needed, CancellationToken ct = default) =>
        (await GetPermissionsAsync(electionId, userId, roles, ct) & needed) == needed;

    public Task<bool> IsHandedOverAsync(int electionId, CancellationToken ct = default) =>
        LiveAppointments()
            .AnyAsync(x => x.ElectionId == electionId && x.Persona!.TakesOverFromAdmin, ct);

    public Task<int> LiveApproverCountAsync(int electionId, CancellationToken ct = default) =>
        LiveApproverCountAsync(db, electionId, ct);

    public async Task<int?> ElectionIdForAsync(ElectionIdLookup kind, int id, CancellationToken ct = default) => kind switch
    {
        ElectionIdLookup.Nomination => await db.Nominations.Where(x => x.Id == id).Select(x => (int?)x.ElectionId).FirstOrDefaultAsync(ct),
        ElectionIdLookup.Appointment => await db.ElectionAppointments.Where(x => x.Id == id).Select(x => (int?)x.ElectionId).FirstOrDefaultAsync(ct),
        ElectionIdLookup.Approval => await db.ElectionApprovals.Where(x => x.Id == id).Select(x => (int?)x.ElectionId).FirstOrDefaultAsync(ct),
        _ => id,
    };

    public async Task<IReadOnlyCollection<int>> ElectionIdsWithLiveAppointmentAsync(int userId, CancellationToken ct = default) =>
        await LiveAppointments()
            .Where(x => x.UserId == userId)
            .Select(x => x.ElectionId).Distinct().ToListAsync(ct);

    public async Task<string?> CheckConflictAsync(int electionId, int actorUserId, int nominationId, CancellationToken ct = default)
    {
        var n = await db.Nominations.Where(x => x.Id == nominationId && x.ElectionId == electionId)
            .Select(x => new { x.CandidateMemberId, x.ProposerMemberId, x.SeconderMemberId })
            .FirstOrDefaultAsync(ct);
        if (n is null)
            return null;
        if (await CheckConflictAsync(electionId, actorUserId, n.CandidateMemberId, n.ProposerMemberId, n.SeconderMemberId, ct) is { } code)
            return code;
        var declared = await db.ElectionConflictDeclarations.AnyAsync(d => d.NominationId == nominationId
            && db.ElectionAppointments.Any(a => a.Id == d.AppointmentId && a.UserId == actorUserId && a.RevokedAt == null), ct);
        return declared ? Constants.Elections.ConflictErrors.ActorDeclared : null;
    }

    public async Task<string?> CheckConflictAsync(int electionId, int actorUserId, int candidateMemberId, int proposerMemberId, int seconderMemberId, CancellationToken ct = default)
    {
        var memberId = await db.Users.IgnoreQueryFilters().Where(x => x.Id == actorUserId).Select(x => x.MemberId).FirstOrDefaultAsync(ct);
        if (memberId is not int actor)
            return null;
        if (actor == candidateMemberId) return Constants.Elections.ConflictErrors.ActorIsCandidate;
        if (actor == proposerMemberId) return Constants.Elections.ConflictErrors.ActorIsProposer;
        if (actor == seconderMemberId) return Constants.Elections.ConflictErrors.ActorIsSeconder;
        return null;
    }

    public Task<bool> IsNomineeAsync(int electionId, int memberId, CancellationToken ct = default) =>
        db.Nominations.AnyAsync(x => x.ElectionId == electionId
            && x.Status != NominationStatus.Withdrawn && x.Status != NominationStatus.Rejected
            && (x.CandidateMemberId == memberId || x.ProposerMemberId == memberId || x.SeconderMemberId == memberId), ct);

    public Task<bool> HoldsAppointmentAsync(int electionId, int memberId, CancellationToken ct = default)
    {
        var now = DateTime.UtcNow;
        return db.ElectionAppointments.AnyAsync(x => x.ElectionId == electionId && x.MemberId == memberId
            && x.RevokedAt == null && (x.ExpiresAt == null || x.ExpiresAt > now), ct);
    }
}
