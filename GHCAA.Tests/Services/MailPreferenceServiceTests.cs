using FluentAssertions;
using GHCAA.Application.Interfaces;
using GHCAA.Domain;
using GHCAA.Domain.Models;
using GHCAA.Infrastructure.Services;
using Microsoft.AspNetCore.DataProtection;

namespace GHCAA.Tests.Services;

[TestFixture]
[Category("FR-13")]
public class MailPreferenceServiceTests : TestBase
{
    private MailPreferenceService _service = null!;

    [SetUp]
    public void Setup() => _service = new MailPreferenceService(_context, new EphemeralDataProtectionProvider());

    private async Task<int> MemberWithEveryFlagOffAsync()
    {
        var member = await CreateAndSaveTestMemberAsync();
        member.NotifyEventCreation = false;
        member.NotifyParticipationApproval = false;
        member.NotifyRegistrationUpdate = false;
        member.NotifyRelevantUpdates = false;
        member.NotifyCommitteeChanges = false;
        await _context.SaveChangesAsync();
        return member.Id;
    }

    [TestCase(Constants.MailKinds.EventCreation)]
    [TestCase(Constants.MailKinds.ParticipationApproval)]
    [TestCase(Constants.MailKinds.RegistrationUpdate)]
    [TestCase(Constants.MailKinds.RelevantUpdates)]
    [TestCase(Constants.MailKinds.CommitteeChanges)]
    public async Task MayReceive_FlagOff_ReturnsFalse(string kind)
    {
        var memberId = await MemberWithEveryFlagOffAsync();

        (await _service.MayReceiveAsync(memberId, kind)).Should().BeFalse();
    }

    [Test]
    public async Task MayReceive_FlagOn_ReturnsTrue()
    {
        var member = await CreateAndSaveTestMemberAsync();

        (await _service.MayReceiveAsync(member.Id, Constants.MailKinds.EventCreation)).Should().BeTrue();
    }

    [TestCase(Constants.MailKinds.AccountSecurity)]
    [TestCase(Constants.MailKinds.PaymentReceipt)]
    [TestCase(Constants.MailKinds.ElectionNotice)]
    [TestCase(Constants.MailKinds.MembershipStatus)]
    public async Task MayReceive_AlwaysSentKind_IgnoresFlags(string kind)
    {
        var memberId = await MemberWithEveryFlagOffAsync();

        (await _service.MayReceiveAsync(memberId, kind)).Should().BeTrue();
    }

    [Test]
    public async Task MayReceive_UnknownMember_ReturnsFalse()
    {
        (await _service.MayReceiveAsync(999_999, Constants.MailKinds.RelevantUpdates)).Should().BeFalse();
    }

    [Test]
    public async Task MayReceive_UnknownKind_Throws()
    {
        var member = await CreateAndSaveTestMemberAsync();

        var act = () => _service.MayReceiveAsync(member.Id, "no-such-kind");

        await act.Should().ThrowAsync<ArgumentOutOfRangeException>();
    }

    [Test]
    public void MayReceive_LoadedMember_ReadsFlagWithoutQuery()
    {
        var member = new Member { NotifyCommitteeChanges = false, NotifyEventCreation = true };

        _service.MayReceive(member, Constants.MailKinds.CommitteeChanges).Should().BeFalse();
        _service.MayReceive(member, Constants.MailKinds.EventCreation).Should().BeTrue();
        _service.MayReceive(member, Constants.MailKinds.AccountSecurity).Should().BeTrue();
    }

    [Test]
    public void AlwaysSent_HoldsTheFourKindsOfD8()
    {
        Constants.MailKinds.AlwaysSent.Should().BeEquivalentTo(new[]
        {
            Constants.MailKinds.AccountSecurity, Constants.MailKinds.PaymentReceipt,
            Constants.MailKinds.ElectionNotice, Constants.MailKinds.MembershipStatus
        });
    }

    [TestCase(Constants.TemplateCodes.Otp, Constants.MailKinds.AccountSecurity)]
    [TestCase(Constants.TemplateCodes.PasswordReset, Constants.MailKinds.AccountSecurity)]
    [TestCase(Constants.TemplateCodes.FamilyLinkRequest, Constants.MailKinds.AccountSecurity)]
    [TestCase(Constants.TemplateCodes.FamilyLinkAccepted, Constants.MailKinds.AccountSecurity)]
    [TestCase(Constants.TemplateCodes.PaymentReceived, Constants.MailKinds.PaymentReceipt)]
    [TestCase(Constants.TemplateCodes.PaymentStatusUpdated, Constants.MailKinds.PaymentReceipt)]
    [TestCase(Constants.TemplateCodes.Welcome, Constants.MailKinds.MembershipStatus)]
    [TestCase(Constants.TemplateCodes.ApplicationRejected, Constants.MailKinds.MembershipStatus)]
    [TestCase(Constants.TemplateCodes.FeeReminder, Constants.MailKinds.MembershipStatus)]
    [TestCase(Constants.TemplateCodes.EventParticipationReceived, Constants.MailKinds.RegistrationUpdate)]
    [TestCase(Constants.TemplateCodes.EventParticipationApproved, Constants.MailKinds.ParticipationApproval)]
    [TestCase("SOME_ADMIN_TEMPLATE", Constants.MailKinds.RelevantUpdates)]
    [TestCase(null, Constants.MailKinds.RelevantUpdates)]
    public void ForTemplate_MapsCodeToKind(string? code, string kind)
    {
        Constants.MailKinds.ForTemplate(code).Should().Be(kind);
    }

    [Test]
    public async Task Unsubscribe_TurnsKindOff_AndUndoTurnsItBackOn()
    {
        var member = await CreateAndSaveTestMemberAsync();
        var token = _service.CreateUnsubscribeToken(member.Id, Constants.MailKinds.EventCreation);

        var off = await _service.SetSubscribedAsync(token, false);
        off.Should().Be(new UnsubscribeResult(Constants.MailKinds.EventCreation, false));
        (await _service.MayReceiveAsync(member.Id, Constants.MailKinds.EventCreation)).Should().BeFalse();
        (await _service.MayReceiveAsync(member.Id, Constants.MailKinds.RelevantUpdates)).Should().BeTrue();

        var on = await _service.SetSubscribedAsync(token, true);
        on!.Subscribed.Should().BeTrue();
        (await _service.MayReceiveAsync(member.Id, Constants.MailKinds.EventCreation)).Should().BeTrue();
    }

    [TestCase("")]
    [TestCase("not-a-token")]
    public async Task SetSubscribed_BadToken_ReturnsNull(string token)
    {
        (await _service.SetSubscribedAsync(token, false)).Should().BeNull();
    }

    [Test]
    public async Task SetSubscribed_TokenForGoneMember_ReturnsNull()
    {
        var token = _service.CreateUnsubscribeToken(999_999, Constants.MailKinds.EventCreation);

        (await _service.SetSubscribedAsync(token, false)).Should().BeNull();
    }

    [Test]
    public void CreateToken_ForAlwaysSentKind_Throws()
    {
        var act = () => _service.CreateUnsubscribeToken(1, Constants.MailKinds.AccountSecurity);

        act.Should().Throw<ArgumentOutOfRangeException>();
    }
}
