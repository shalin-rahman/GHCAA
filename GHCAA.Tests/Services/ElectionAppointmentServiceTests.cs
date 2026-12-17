using FluentAssertions;
using GHCAA.Application.DTOs;
using GHCAA.Application.Interfaces;
using GHCAA.Domain;
using GHCAA.Domain.Models;
using GHCAA.Infrastructure.Services;
using Microsoft.EntityFrameworkCore;
using Moq;
using static GHCAA.Domain.Enums;

namespace GHCAA.Tests.Services;

[TestFixture]
[Category("FR-39")]
public sealed class ElectionAppointmentServiceTests : TestBase
{
    private Mock<ITokenService> _tokens = null!;
    private ElectionAppointmentService _service = null!;
    private Election _election = null!;
    private ElectionPersona _persona = null!;
    private User _admin = null!;

    [SetUp]
    public async Task SetUpFixture()
    {
        _tokens = new Mock<ITokenService>();
        var orgConfig = new Mock<IOrgConfigService>();
        orgConfig.Setup(s => s.GetConfigAsync()).ReturnsAsync(new OrgConfigDto());
        _service = NewAppointments(orgConfig.Object, _tokens.Object);

        var period = new ECPeriod { Title = "2027", StartDate = DateTime.UtcNow.AddDays(-1) };
        _context.ECPeriods.Add(period);
        await _context.SaveChangesAsync();
        _election = new Election { Title = "Election", ECPeriodId = period.Id, NominationOpensOn = DateTime.UtcNow, NominationClosesOn = DateTime.UtcNow.AddDays(1), PollingOpensOn = DateTime.UtcNow.AddDays(2), PollingClosesOn = DateTime.UtcNow.AddDays(3) };
        _persona = new ElectionPersona { Name = "Scrutineer Test", GroupName = "Officials", Description = "d", DeclarationText = "I will be fair.", Permissions = ElectionPermission.DecideNominations, IsActive = true };
        _context.Elections.Add(_election);
        _context.ElectionPersonas.Add(_persona);
        _admin = new User { Username = "admin-test", PasswordHash = "x" };
        _admin.Roles.Add(await RoleAsync(Constants.Roles.Admin));
        _context.Users.Add(_admin);
        await _context.SaveChangesAsync();
    }

    private async Task<Role> RoleAsync(string name) =>
        await _context.Roles.FirstOrDefaultAsync(r => r.Name == name) ?? _context.Roles.Add(new Role { Name = name }).Entity;

    private Task<(bool Success, string? Error, ElectionAppointmentDto? Appointment)> AppointOutsiderAsync(string email = "outsider@example.com") =>
        _service.AppointAsync(_election.Id, new AppointDto { PersonaId = _persona.Id, DisplayName = "Out Sider", Email = email }, _admin.Id, CancellationToken.None);

    private Task<(bool Success, string? Error)> AcceptAsync(ElectionAppointmentDto a) =>
        _service.AcceptAsync(a.Id, a.UserId, new AcceptAppointmentDto { AgreeToDeclaration = true }, "10.0.0.1", CancellationToken.None);

    private Task<(bool Success, string? Error, ElectionAppointmentDto? Appointment)> AppointReturningOfficerAsync(string email) =>
        _service.AppointAsync(_election.Id, new AppointDto { PersonaId = _persona.Id, DisplayName = "Returning Officer", Email = email, IsReturningOfficer = true }, _admin.Id, CancellationToken.None);

    [Test]
    public async Task Appoint_SecondReturningOfficer_IsRefused()
    {
        (await AppointReturningOfficerAsync("ro1@example.com")).Appointment!.IsReturningOfficer.Should().BeTrue();

        var (success, error, _) = await AppointReturningOfficerAsync("ro2@example.com");

        success.Should().BeFalse();
        error.Should().Be("returning-officer-taken");
    }

    [Test]
    public async Task Appoint_ReturningOfficer_AllowedAgainAfterRevoke()
    {
        var first = (await AppointReturningOfficerAsync("ro1@example.com")).Appointment!;
        await _service.RevokeAsync(first.Id, _admin.Id, "Stood down", CancellationToken.None);

        (await AppointReturningOfficerAsync("ro2@example.com")).Success.Should().BeTrue();
    }

    [Test]
    public async Task Appoint_ReturningOfficer_AllowedAfterTheOldOneExpired()
    {
        var first = (await AppointReturningOfficerAsync("ro1@example.com")).Appointment!;
        var past = DateTime.UtcNow.AddMinutes(-1);
        await _context.ElectionAppointments.Where(x => x.Id == first.Id).ExecuteUpdateAsync(s => s.SetProperty(x => x.ExpiresAt, past));

        (await AppointReturningOfficerAsync("ro2@example.com")).Success.Should().BeTrue();
        (await _context.ElectionAppointments.AsNoTracking().SingleAsync(x => x.Id == first.Id)).RevokedReason.Should().Be(Constants.Elections.AppointmentExpiredReason);
    }

    [Test]
    public async Task Database_RefusesTwoLiveReturningOfficers()
    {
        var first = (await AppointReturningOfficerAsync("ro1@example.com")).Appointment!;
        var second = (await AppointOutsiderAsync("ro2@example.com")).Appointment!;

        var row = await _context.ElectionAppointments.SingleAsync(x => x.Id == second.Id);
        row.IsReturningOfficer = true;
        var save = () => _context.SaveChangesAsync();

        await save.Should().ThrowAsync<DbUpdateException>();
        first.IsReturningOfficer.Should().BeTrue();
    }

    [Test]
    public async Task Appoint_Member_UsesTheMembersUser()
    {
        var member = await CreateAndSaveTestMemberAsync();
        var user = new User { Username = "member-login", PasswordHash = "x", MemberId = member.Id };
        _context.Users.Add(user);
        await _context.SaveChangesAsync();

        var (success, _, appointment) = await _service.AppointAsync(_election.Id, new AppointDto { PersonaId = _persona.Id, MemberId = member.Id }, _admin.Id, CancellationToken.None);

        success.Should().BeTrue();
        appointment!.UserId.Should().Be(user.Id);
        appointment.Email.Should().Be(member.Email);
    }

    [Test]
    public async Task Appoint_NonMember_CreatesOneUserAndReusesItForTheSameEmail()
    {
        var first = (await AppointOutsiderAsync()).Appointment!;
        var second = new ElectionPersona { Name = "Polling Test", GroupName = "Officials", Description = "d", DeclarationText = "t", IsActive = true };
        _context.ElectionPersonas.Add(second);
        await _context.SaveChangesAsync();

        var again = (await _service.AppointAsync(_election.Id, new AppointDto { PersonaId = second.Id, DisplayName = "Out Sider", Email = "OUTSIDER@example.com" }, _admin.Id, CancellationToken.None)).Appointment!;

        again.UserId.Should().Be(first.UserId);
        var user = _context.Users.Single(u => u.Username == "outsider@example.com");
        user.MustChangePassword.Should().BeTrue();
        user.MemberId.Should().BeNull();
    }

    [Test]
    public async Task Appoint_NonMemberPathWithAMembersEmail_IsRefused()
    {
        var member = await CreateAndSaveTestMemberAsync(email: "taken@example.com");

        var (success, error, _) = await AppointOutsiderAsync(member.Email);

        success.Should().BeFalse();
        error.Should().Be("email-is-member");
    }

    [Test]
    public async Task Appointment_IsNotLiveUntilAccepted()
    {
        var appointment = (await AppointOutsiderAsync()).Appointment!;

        appointment.IsLive.Should().BeFalse();
        (await _service.ListLiveSummariesAsync(appointment.UserId, CancellationToken.None)).Should().BeEmpty();
        (await _service.AcceptAsync(appointment.Id, appointment.UserId, new AcceptAppointmentDto(), null, CancellationToken.None)).Error.Should().Be("declaration-required");
    }

    [Test]
    public async Task Accept_StoresTheDeclarationAndAddsTheRoleOnce()
    {
        var appointment = (await AppointOutsiderAsync()).Appointment!;
        var stampBefore = _context.Users.Single(u => u.Id == appointment.UserId).SecurityStamp;

        (await AcceptAsync(appointment)).Success.Should().BeTrue();
        _persona.DeclarationText = "Changed later.";
        await _context.SaveChangesAsync();

        var row = _context.ElectionAppointments.Single();
        row.DeclarationTextSnapshot.Should().Be("I will be fair.");
        row.SignedFromIp.Should().Be("10.0.0.1");
        var user = _context.Users.Include(u => u.Roles).Single(u => u.Id == appointment.UserId);
        user.Roles.Count(r => r.Name == Constants.Roles.ElectionOfficial).Should().Be(1);
        // The session must survive the accept so the refresh can add the role.
        user.SecurityStamp.Should().Be(stampBefore);
        (await _service.ListLiveSummariesAsync(appointment.UserId, CancellationToken.None)).Should().ContainSingle();
        (await AcceptAsync(appointment)).Error.Should().Be("already-accepted");
    }

    [Test]
    public async Task Revoke_LastLiveAppointment_RemovesRoleRotatesStampAndDeactivatesNonMember()
    {
        var appointment = (await AppointOutsiderAsync()).Appointment!;
        await AcceptAsync(appointment);
        var stampBefore = _context.Users.Single(u => u.Id == appointment.UserId).SecurityStamp;

        (await _service.RevokeAsync(appointment.Id, _admin.Id, "Stood down", CancellationToken.None)).Success.Should().BeTrue();

        var user = _context.Users.Include(u => u.Roles).Single(u => u.Id == appointment.UserId);
        user.Roles.Should().BeEmpty();
        user.SecurityStamp.Should().NotBe(stampBefore);
        user.IsActive.Should().BeFalse();
        _tokens.Verify(t => t.RevokeAllRefreshTokensAsync(appointment.UserId, It.IsAny<CancellationToken>()), Times.Once);
    }

    [Test]
    public async Task Revoke_OneOfTwo_LeavesTheRole()
    {
        var first = (await AppointOutsiderAsync()).Appointment!;
        var second = new ElectionPersona { Name = "Polling Test", GroupName = "Officials", Description = "d", DeclarationText = "t", IsActive = true };
        _context.ElectionPersonas.Add(second);
        await _context.SaveChangesAsync();
        var other = (await _service.AppointAsync(_election.Id, new AppointDto { PersonaId = second.Id, DisplayName = "Out Sider", Email = "outsider@example.com" }, _admin.Id, CancellationToken.None)).Appointment!;
        await AcceptAsync(first);
        await AcceptAsync(other);

        await _service.RevokeAsync(first.Id, _admin.Id, null, CancellationToken.None);

        var user = _context.Users.Include(u => u.Roles).Single(u => u.Id == first.UserId);
        user.Roles.Should().Contain(r => r.Name == Constants.Roles.ElectionOfficial);
        user.IsActive.Should().BeTrue();
        _tokens.Verify(t => t.RevokeAllRefreshTokensAsync(It.IsAny<int>(), It.IsAny<CancellationToken>()), Times.Never);
    }

    [Test]
    public async Task Appoint_AfterTakeover_RefusesPlainAdmin()
    {
        var commission = new ElectionPersona { Name = "Commission Test", GroupName = "Commission", Description = "d", DeclarationText = "t", TakesOverFromAdmin = true, Permissions = ElectionPermission.AppointOfficials, IsActive = true };
        _context.ElectionPersonas.Add(commission);
        await _context.SaveChangesAsync();
        var chief = (await _service.AppointAsync(_election.Id, new AppointDto { PersonaId = commission.Id, DisplayName = "Chief", Email = "chief@example.com" }, _admin.Id, CancellationToken.None)).Appointment!;
        await AcceptAsync(chief);

        (await AppointOutsiderAsync()).Error.Should().Be("forbidden");
        (await _service.AppointAsync(_election.Id, new AppointDto { PersonaId = _persona.Id, DisplayName = "Out Sider", Email = "outsider@example.com" }, chief.UserId, CancellationToken.None)).Success.Should().BeTrue();
    }

    [Test]
    public async Task EndAll_RevokesEveryAppointment()
    {
        var first = (await AppointOutsiderAsync("a@example.com")).Appointment!;
        var second = (await AppointOutsiderAsync("b@example.com")).Appointment!;
        await AcceptAsync(first);

        await _service.EndAllAsync(_election.Id, Constants.Elections.ElectionArchivedReason, CancellationToken.None);

        var rows = await _context.ElectionAppointments.AsNoTracking().Where(x => x.ElectionId == _election.Id).ToListAsync();
        rows.Should().HaveCount(2).And.OnlyContain(x => x.RevokedAt != null && x.RevokedReason == Constants.Elections.ElectionArchivedReason);
        rows.Select(x => x.Id).Should().BeEquivalentTo(new[] { first.Id, second.Id });
        _context.ElectionAuditEntries.Count(x => x.ElectionId == _election.Id && x.Action == Constants.Elections.AuditActions.AppointmentRevoked).Should().Be(2);
    }

    [Test]
    public async Task EndAll_DeactivatesNonMemberWithNoOtherRole()
    {
        var appointment = (await AppointOutsiderAsync()).Appointment!;
        await AcceptAsync(appointment);

        await _service.EndAllAsync(_election.Id, Constants.Elections.ElectionArchivedReason, CancellationToken.None);

        var user = _context.Users.Include(u => u.Roles).Single(u => u.Id == appointment.UserId);
        user.Roles.Should().BeEmpty();
        user.IsActive.Should().BeFalse();
        _tokens.Verify(t => t.RevokeAllRefreshTokensAsync(appointment.UserId, It.IsAny<CancellationToken>()), Times.Once);
    }

    [Test]
    public async Task EndAll_MemberOfficialKeepsMemberAccess()
    {
        var member = await CreateAndSaveTestMemberAsync();
        var user = new User { Username = "member-login", PasswordHash = "x", MemberId = member.Id };
        _context.Users.Add(user);
        await _context.SaveChangesAsync();
        var appointment = (await _service.AppointAsync(_election.Id, new AppointDto { PersonaId = _persona.Id, MemberId = member.Id }, _admin.Id, CancellationToken.None)).Appointment!;
        await AcceptAsync(appointment);

        await _service.EndAllAsync(_election.Id, Constants.Elections.ElectionArchivedReason, CancellationToken.None);

        var after = _context.Users.Include(u => u.Roles).Single(u => u.Id == user.Id);
        after.IsActive.Should().BeTrue();
        after.Roles.Should().NotContain(r => r.Name == Constants.Roles.ElectionOfficial);
    }

    [Test]
    public async Task EndAll_RotatesSecurityStamp()
    {
        var appointment = (await AppointOutsiderAsync()).Appointment!;
        await AcceptAsync(appointment);
        var stampBefore = _context.Users.Single(u => u.Id == appointment.UserId).SecurityStamp;

        await _service.EndAllAsync(_election.Id, Constants.Elections.ElectionArchivedReason, CancellationToken.None);

        _context.Users.Single(u => u.Id == appointment.UserId).SecurityStamp.Should().NotBe(stampBefore);
    }

    private async Task<(Member[] M, Nomination N)> NominationAsync()
    {
        var m = new[]
        {
            await CreateAndSaveTestMemberAsync("Cand", "c@example.com", "01700000001", "7000000001"),
            await CreateAndSaveTestMemberAsync("Prop", "p@example.com", "01700000002", "7000000002"),
            await CreateAndSaveTestMemberAsync("Sec", "s@example.com", "01700000003", "7000000003"),
        };
        var seat = new ElectionSeat { ElectionId = _election.Id, Position = EcPositionIds.President };
        _context.ElectionSeats.Add(seat);
        await _context.SaveChangesAsync();
        var n = new Nomination { ElectionId = _election.Id, ElectionSeatId = seat.Id, CandidateMemberId = m[0].Id, ProposerMemberId = m[1].Id, SeconderMemberId = m[2].Id, Statement = "s", SubmittedAt = DateTime.UtcNow };
        _context.Nominations.Add(n);
        await _context.SaveChangesAsync();
        return (m, n);
    }

    [Test]
    [Category("FR-37.16e")]
    public async Task Appoint_Candidate_Refused()
    {
        var (m, _) = await NominationAsync();

        var (success, error, _) = await _service.AppointAsync(_election.Id, new AppointDto { PersonaId = _persona.Id, MemberId = m[0].Id }, _admin.Id, CancellationToken.None);

        success.Should().BeFalse();
        error.Should().Be(Constants.Elections.ConflictErrors.AppointeeIsNominee);
        _context.ElectionAppointments.Should().BeEmpty();
    }

    [Test]
    [Category("FR-37.16e")]
    public async Task Accept_Proposer_Refused()
    {
        var (m, _) = await NominationAsync();
        var appointment = (await AppointOutsiderAsync()).Appointment!;
        (await _context.Users.FindAsync(appointment.UserId))!.MemberId = m[1].Id;
        await _context.SaveChangesAsync();

        var (success, error) = await AcceptAsync(appointment);

        success.Should().BeFalse();
        error.Should().Be(Constants.Elections.ConflictErrors.AppointeeIsNominee);
    }

    [Test]
    [Category("FR-37.16e")]
    public async Task DeclareConflict_TakesEffectAtOnce()
    {
        var (m, n) = await NominationAsync();
        var appointment = (await AppointOutsiderAsync()).Appointment!;
        await AcceptAsync(appointment);
        var access = new ElectionAccessService(_context, Mock.Of<IOrgConfigService>(s => s.GetConfigAsync() == Task.FromResult(new OrgConfigDto())));
        (await access.CheckConflictAsync(_election.Id, appointment.UserId, n.Id)).Should().BeNull();

        var (success, _) = await _service.DeclareConflictAsync(appointment.Id, n.Id, ElectionConflictRelation.Sibling, appointment.UserId, CancellationToken.None);

        success.Should().BeTrue();
        (await access.CheckConflictAsync(_election.Id, appointment.UserId, n.Id)).Should().Be(Constants.Elections.ConflictErrors.ActorDeclared);
    }

    [Test]
    [Category("FR-37.16e")]
    public async Task DeclareConflict_WritesAuditEntry()
    {
        var (_, n) = await NominationAsync();
        var appointment = (await AppointOutsiderAsync()).Appointment!;
        await AcceptAsync(appointment);

        await _service.DeclareConflictAsync(appointment.Id, n.Id, ElectionConflictRelation.Parent, appointment.UserId, CancellationToken.None);

        _context.ElectionAuditEntries.Should().Contain(x => x.ElectionId == _election.Id && x.Action == Constants.Elections.AuditActions.ConflictDeclared);
    }

    [Category("NFR-R5")]
    [Test]
    public async Task EndAll_NoOpenAppointments_DoesNothing()
    {
        var act = () => _service.EndAllAsync(_election.Id, Constants.Elections.ElectionArchivedReason, CancellationToken.None);

        await act.Should().NotThrowAsync();
        _tokens.Verify(t => t.RevokeAllRefreshTokensAsync(It.IsAny<int>(), It.IsAny<CancellationToken>()), Times.Never);
    }
}
