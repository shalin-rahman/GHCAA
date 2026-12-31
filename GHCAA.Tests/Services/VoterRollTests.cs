using FluentAssertions;
using GHCAA.Domain;
using GHCAA.Domain.Models;
using GHCAA.Infrastructure.Services;
using Microsoft.EntityFrameworkCore;

namespace GHCAA.Tests.Services;

[TestFixture]
public class VoterRollTests : TestBase
{
    private async Task<Election> AddElectionAsync()
    {
        var period = new ECPeriod { Title = "Roll period", StartDate = DateTime.UtcNow.AddDays(-1) };
        _context.ECPeriods.Add(period);
        await _context.SaveChangesAsync();
        var now = DateTime.UtcNow;
        var election = new Election { Title = "Roll election", ECPeriodId = period.Id, NominationOpensOn = now, NominationClosesOn = now.AddDays(1), PollingOpensOn = now.AddDays(2), PollingClosesOn = now.AddDays(3) };
        _context.Elections.Add(election);
        await _context.SaveChangesAsync();
        return election;
    }

    [Category("FR-38")]
    [Category("DC-03")]
    [Test]
    public async Task Roll_ListsVotingTiersOnly_AndGivesTheReasonAMemberIsNotEligible()
    {
        var paidUp = await CreateAndSaveTestMemberAsync("Asha", "asha@example.com", "01710000001", "9600000001");
        paidUp.MembershipNumber = "GHC-1";
        var inArrears = await CreateAndSaveTestMemberAsync("Babul", "babul@example.com", "01710000002", "9600000002");
        var associate = await CreateAndSaveTestMemberAsync("Chitra", "chitra@example.com", "01710000003", "9600000003");
        associate.MembershipType = Enums.MembershipType.Associate;
        var lapsed = await CreateAndSaveTestMemberAsync("Dolon", "dolon@example.com", "01710000004", "9600000004");
        lapsed.Status = Enums.MembershipStatus.InactivePayment;
        _context.MembershipDues.Add(new MembershipDue { MemberId = inArrears.Id, Year = 2025, Amount = 1000, DueDate = DateTime.UtcNow.AddDays(-1) });
        var election = await AddElectionAsync();
        var service = new ElectionService(_context);
        await service.FreezeVoterRollAsync(election.Id);

        var roll = (await service.GetVoterRollAsync(election.Id))!;

        roll.Select(r => r.FullName).Should().Equal("Asha", "Babul");
        roll[0].MembershipNumber.Should().Be("GHC-1");
        roll[0].IsEligible.Should().BeTrue();
        roll[0].IneligibilityReason.Should().BeNull();
        roll[1].IsEligible.Should().BeFalse();
        roll[1].IneligibilityReason.Should().Be("Membership dues are overdue.");
    }

    [Category("FR-38")]
    [Test]
    public async Task Roll_StaysAsFrozen_WhenAMemberIsArchivedLater()
    {
        var member = await CreateAndSaveTestMemberAsync("Asha", "asha@example.com", "01710000001", "9600000001");
        var election = await AddElectionAsync();
        var service = new ElectionService(_context);
        await service.FreezeVoterRollAsync(election.Id);
        await _context.Members.Where(m => m.Id == member.Id).ExecuteUpdateAsync(s => s.SetProperty(m => m.IsArchived, true));

        (await service.GetVoterRollAsync(election.Id)).Should().ContainSingle(r => r.FullName == "Asha" && r.IsEligible);
    }

    [Category("FR-38")]
    [Test]
    public async Task Roll_IsEmptyBeforeTheFreeze_AndNullForAnUnknownElection()
    {
        await CreateAndSaveTestMemberAsync();
        var election = await AddElectionAsync();
        var service = new ElectionService(_context);

        (await service.GetVoterRollAsync(election.Id)).Should().BeEmpty();
        (await service.GetVoterRollAsync(999999)).Should().BeNull();
    }
}
