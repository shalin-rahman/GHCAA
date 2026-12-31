using FluentAssertions;
using GHCAA.Application.DTOs;
using GHCAA.Application.Interfaces;
using GHCAA.Domain;
using GHCAA.Domain.Models;
using GHCAA.Infrastructure.Data;
using GHCAA.Infrastructure.Services;
using Microsoft.EntityFrameworkCore;
using Moq;
using System.Security.Cryptography;
using static GHCAA.Domain.Enums;

namespace GHCAA.Tests.Services;

[TestFixture]
public sealed class ElectionServiceTests : TestBase
{
    // One 3072-bit key for the whole fixture. Making a new one per test is slow.
    private static readonly RSA OfficerKey = RSA.Create(Constants.Elections.BallotKeyMinBits);
    private static readonly string OfficerPublicKey = Convert.ToBase64String(OfficerKey.ExportSubjectPublicKeyInfo());
    private static readonly string OfficerPrivateKey = Convert.ToBase64String(OfficerKey.ExportPkcs8PrivateKey());

    [OneTimeTearDown]
    public void DisposeKey() => OfficerKey.Dispose();

    // FR-39
    [TestCase("President", EcPositionIds.President)]
    [TestCase("general secretary", EcPositionIds.GeneralSecretary)]
    [TestCase("Media Cultural & Sports Secretary", EcPositionIds.MediaCulturalAndSportsSecretary)]
    [TestCase("MediaCulturalAndSportsSecretary", EcPositionIds.MediaCulturalAndSportsSecretary)]
    [TestCase("joint-secretary 2", EcPositionIds.JointSecretary2)]
    public async Task FindPositionIdAsync_MatchesKeyOrNameIgnoringCaseAndPunctuation(string title, int expected)
    {
        var id = await new ElectionService(_context).FindPositionIdAsync(title);

        id.Should().Be(expected);
    }

    // FR-39
    [TestCase(null)]
    [TestCase("  ")]
    [TestCase("Chief Whip")]
    public async Task FindPositionIdAsync_ReturnsNullWhenNothingMatches(string? title)
    {
        var id = await new ElectionService(_context).FindPositionIdAsync(title);

        id.Should().BeNull();
    }

    // FR-39
    [Test]
    public async Task FindPositionIdAsync_SkipsARetiredPosition()
    {
        var law = await _context.EcPositions.SingleAsync(p => p.Id == EcPositionIds.LawSecretary);
        law.IsActive = false;
        await _context.SaveChangesAsync();

        var id = await new ElectionService(_context).FindPositionIdAsync("Law Secretary");

        id.Should().BeNull();
    }

    [Test]
    public async Task FreezeVoterRollAsync_UsesMembershipAndDuesSnapshot()
    {
        var member = await CreateAndSaveTestMemberAsync();
        var period = new ECPeriod { Title = "2026", StartDate = DateTime.UtcNow.AddDays(-1) };
        _context.ECPeriods.Add(period);
        await _context.SaveChangesAsync();
        var election = new Election { Title = "Election", ECPeriodId = period.Id, NominationOpensOn = DateTime.UtcNow, NominationClosesOn = DateTime.UtcNow.AddDays(1), PollingOpensOn = DateTime.UtcNow.AddDays(2), PollingClosesOn = DateTime.UtcNow.AddDays(3) };
        _context.Elections.Add(election);
        await _context.SaveChangesAsync();

        var count = await new ElectionService(_context).FreezeVoterRollAsync(election.Id);

        count.Should().Be(1);
        _context.VoterRolls.Single().IsEligible.Should().BeTrue();
        _context.VoterRolls.Single().FrozenAt.Should().NotBe(default);
    }

    [Category("FR-39")]
    [Test]
    public async Task FreezeVoterRoll_TakesOnlyVotingTypes()
    {
        var byType = new Dictionary<MembershipType, int>();
        var n = 0;
        foreach (var type in Enum.GetValues<MembershipType>())
        {
            n++;
            var m = await CreateAndSaveTestMemberAsync($"Member {type}", $"m{n}@example.com", $"0171000000{n}", $"900000000{n}");
            m.MembershipType = type;
            byType[type] = m.Id;
        }
        await _context.SaveChangesAsync();
        var period = new ECPeriod { Title = "2026", StartDate = DateTime.UtcNow.AddDays(-1) };
        _context.ECPeriods.Add(period);
        await _context.SaveChangesAsync();
        var election = new Election { Title = "Election", ECPeriodId = period.Id, NominationOpensOn = DateTime.UtcNow, NominationClosesOn = DateTime.UtcNow.AddDays(1), PollingOpensOn = DateTime.UtcNow.AddDays(2), PollingClosesOn = DateTime.UtcNow.AddDays(3) };
        _context.Elections.Add(election);
        await _context.SaveChangesAsync();

        await new ElectionService(_context).FreezeVoterRollAsync(election.Id);

        _context.VoterRolls.Select(v => v.MemberId).ToList().Should().BeEquivalentTo(
            new[] { byType[MembershipType.Founding], byType[MembershipType.Executive], byType[MembershipType.General] });
    }

    private async Task<Election> CreateFrozenElectionAsync(DateTime nominationClosesOn)
    {
        await CreateAndSaveTestMemberAsync();
        var period = new ECPeriod { Title = "2026", StartDate = DateTime.UtcNow.AddDays(-1) };
        _context.ECPeriods.Add(period);
        await _context.SaveChangesAsync();
        var election = new Election { Title = "Election", ECPeriodId = period.Id, Phase = ElectionPhase.Nomination, NominationOpensOn = DateTime.UtcNow, NominationClosesOn = nominationClosesOn, PollingOpensOn = nominationClosesOn.AddDays(2), PollingClosesOn = nominationClosesOn.AddDays(3) };
        _context.Elections.Add(election);
        await _context.SaveChangesAsync();
        await new ElectionService(_context).FreezeVoterRollAsync(election.Id);
        return election;
    }

    [Test]
    public async Task UnfreezeVoterRollAsync_DeletesTheRollAndWritesAnAuditRow()
    {
        var election = await CreateFrozenElectionAsync(DateTime.UtcNow.AddDays(10));

        var (ok, error, removed) = await new ElectionService(_context).UnfreezeVoterRollAsync(election.Id, 7, " Wrong roll ");

        ok.Should().BeTrue();
        error.Should().BeNull();
        removed.Should().Be(1);
        _context.VoterRolls.Should().BeEmpty();
        var row = _context.ElectionAuditEntries.Single(a => a.Action == Constants.Elections.AuditActions.VoterRollUnfrozen);
        row.ActorUserId.Should().Be(7);
        row.DetailJson.Should().Contain("Wrong roll");
    }

    [Test]
    public async Task UnfreezeVoterRollAsync_RefusesABlankReason()
    {
        var election = await CreateFrozenElectionAsync(DateTime.UtcNow.AddDays(10));

        var (ok, error, _) = await new ElectionService(_context).UnfreezeVoterRollAsync(election.Id, 7, "  ");

        ok.Should().BeFalse();
        error.Should().Be("reason-required");
        _context.VoterRolls.Should().HaveCount(1);
    }

    [Test]
    public async Task UnfreezeVoterRollAsync_RefusesAfterNominationsOpenPhase()
    {
        var election = await CreateFrozenElectionAsync(DateTime.UtcNow.AddDays(10));
        election.Phase = ElectionPhase.Scrutiny;
        await _context.SaveChangesAsync();

        var (ok, error, _) = await new ElectionService(_context).UnfreezeVoterRollAsync(election.Id, 7, "Mistake");

        ok.Should().BeFalse();
        error.Should().Be("phase-closed");
    }

    [Test]
    public async Task UnfreezeVoterRollAsync_RefusesInsideTheCutoffWindow()
    {
        // Default cutoff is 2 days, so a close date one day away is already too late.
        var election = await CreateFrozenElectionAsync(DateTime.UtcNow.AddDays(1));

        var (ok, error, _) = await new ElectionService(_context).UnfreezeVoterRollAsync(election.Id, 7, "Mistake");

        ok.Should().BeFalse();
        error.Should().Be("window-closed");
        _context.VoterRolls.Should().HaveCount(1);
    }

    [Test]
    public async Task UnfreezeVoterRollAsync_RefusesOnceANominationExists()
    {
        var election = await CreateFrozenElectionAsync(DateTime.UtcNow.AddDays(10));
        var seat = new ElectionSeat { ElectionId = election.Id, Position = EcPositionIds.President };
        _context.ElectionSeats.Add(seat);
        await _context.SaveChangesAsync();
        _context.Nominations.Add(new Nomination { ElectionId = election.Id, ElectionSeatId = seat.Id, CandidateMemberId = 1, ProposerMemberId = 1, SeconderMemberId = 1, Statement = "x", SubmittedAt = DateTime.UtcNow });
        await _context.SaveChangesAsync();

        var (ok, error, _) = await new ElectionService(_context).UnfreezeVoterRollAsync(election.Id, 7, "Mistake");

        ok.Should().BeFalse();
        error.Should().Be("has-nominations");
        _context.VoterRolls.Should().HaveCount(1);
    }

    [Test]
    public async Task UnfreezeVoterRollAsync_ReturnsNotFoundForAnUnknownElection()
    {
        var (ok, error, _) = await new ElectionService(_context).UnfreezeVoterRollAsync(9999, 7, "Mistake");

        ok.Should().BeFalse();
        error.Should().Be("not-found");
    }

    [Test]
    public async Task GetCurrentAsync_ReturnsElectionInAnActivePhase()
    {
        var period = new ECPeriod { Title = "2026", StartDate = DateTime.UtcNow.AddDays(-1) };
        _context.ECPeriods.Add(period);
        await _context.SaveChangesAsync();
        var election = new Election { Title = "Election", ECPeriodId = period.Id, Phase = ElectionPhase.Nomination, NominationOpensOn = DateTime.UtcNow, NominationClosesOn = DateTime.UtcNow.AddDays(1), PollingOpensOn = DateTime.UtcNow.AddDays(2), PollingClosesOn = DateTime.UtcNow.AddDays(3) };
        _context.Elections.Add(election);
        await _context.SaveChangesAsync();

        var result = await new ElectionService(_context).GetCurrentAsync();

        result.Should().NotBeNull();
        result!.Id.Should().Be(election.Id);
    }

    [Test]
    public async Task GetCurrentAsync_ReturnsNullWhenNoElectionIsActive()
    {
        var period = new ECPeriod { Title = "2026", StartDate = DateTime.UtcNow.AddDays(-1) };
        _context.ECPeriods.Add(period);
        await _context.SaveChangesAsync();
        var election = new Election { Title = "Election", ECPeriodId = period.Id, Phase = ElectionPhase.Declared, NominationOpensOn = DateTime.UtcNow, NominationClosesOn = DateTime.UtcNow.AddDays(1), PollingOpensOn = DateTime.UtcNow.AddDays(2), PollingClosesOn = DateTime.UtcNow.AddDays(3) };
        _context.Elections.Add(election);
        await _context.SaveChangesAsync();

        var result = await new ElectionService(_context).GetCurrentAsync();

        result.Should().BeNull();
    }

    [Test]
    [Category("FR-39")]
    public async Task CastBallotAsync_RecordsTheWholeBallotAndMarksTheVoter()
    {
        var poll = await CreatePollingElectionAsync(voters: 1);

        var (success, error, code) = await new ElectionService(_context).CastBallotAsync(poll.Election.Id, poll.Voters[0].Id, poll.BallotFor(0));

        success.Should().BeTrue(error);
        code.Should().MatchRegex("^[0-9A-Z]{4}-[0-9A-Z]{4}-[0-9A-Z]{4}$");
        _context.PendingBallots.Should().ContainSingle();
        _context.BallotReceipts.Should().ContainSingle(x => x.TrackingCode == code);
        _context.SeatVotes.Should().HaveCount(2);
        _context.VoterRolls.Single(x => x.MemberId == poll.Voters[0].Id).VotedAt.Should().NotBeNull();
    }

    [Test]
    [Category("FR-39")]
    public void BallotTables_HaveNoMemberOrTimeColumn()
    {
        foreach (var type in new[] { typeof(Ballot), typeof(BallotVote), typeof(PendingBallot), typeof(BallotReceipt) })
            type.GetProperties().Should().NotContain(p =>
                p.PropertyType == typeof(DateTime) || p.PropertyType == typeof(DateTime?) || p.Name.Contains("Member"),
                $"{type.Name} must not tie a ballot to a voter or a time");
    }

    // 84.53. PostgreSQL drops one of two votes cast at the same moment with 40001. The vote runs
    // its transaction again and is recorded once.
    [Test]
    [Category("NFR-R5")]
    public async Task CastBallotAsync_RetriesASerializationFailureAndRecordsTheVoteOnce()
    {
        var poll = await CreatePollingElectionAsync(voters: 1);
        var clash = new SerializationClash(failures: 1);
        await using var context = ContextWith(clash);

        var (success, error, code) = await new ElectionService(context).CastBallotAsync(poll.Election.Id, poll.Voters[0].Id, poll.BallotFor(0));

        success.Should().BeTrue(error);
        clash.Thrown.Should().Be(1);
        _context.PendingBallots.Should().ContainSingle();
        _context.BallotReceipts.Should().ContainSingle(x => x.TrackingCode == code);
        _context.SeatVotes.Should().HaveCount(2);
        // The vote was saved through the second context, so skip this one's cached row.
        _context.VoterRolls.AsNoTracking().Single(x => x.MemberId == poll.Voters[0].Id).VotedAt.Should().NotBeNull();
    }

    [Test]
    [Category("NFR-R5")]
    public async Task CastBallotAsync_GivesUpAfterTheLastAttemptAndWritesNothing()
    {
        var poll = await CreatePollingElectionAsync(voters: 1);
        var clash = new SerializationClash(failures: int.MaxValue);
        await using var context = ContextWith(clash);

        var (success, error, _) = await new ElectionService(context).CastBallotAsync(poll.Election.Id, poll.Voters[0].Id, poll.BallotFor(0));

        success.Should().BeFalse();
        error.Should().Be("not-recorded");
        clash.Thrown.Should().Be(Constants.Elections.CastAttempts);
        _context.PendingBallots.Should().BeEmpty();
        _context.SeatVotes.Should().BeEmpty();
    }

    // 84.53. PostgreSQL can drop the transaction on a read too, before anything is saved.
    [Test]
    [Category("NFR-R5")]
    public async Task CastBallotAsync_RetriesASerializationFailureOnARead()
    {
        var poll = await CreatePollingElectionAsync(voters: 1);
        var clash = new ReadClash();
        await using var context = ContextWith(clash);

        var (success, error, _) = await new ElectionService(context).CastBallotAsync(poll.Election.Id, poll.Voters[0].Id, poll.BallotFor(0));

        success.Should().BeTrue(error);
        clash.Thrown.Should().BeTrue();
        _context.PendingBallots.Should().ContainSingle();
        _context.SeatVotes.Should().HaveCount(2);
    }

    private ApplicationDbContext ContextWith(Microsoft.EntityFrameworkCore.Diagnostics.IInterceptor interceptor) =>
        new(new DbContextOptionsBuilder<ApplicationDbContext>()
            .UseSqlite(_context.Database.GetDbConnection())
            .AddInterceptors(interceptor)
            .Options);

    // Fails the first few saves the way Npgsql reports a lost Serializable transaction.
    private sealed class SerializationClash(int failures) : Microsoft.EntityFrameworkCore.Diagnostics.SaveChangesInterceptor
    {
        public int Thrown { get; private set; }

        public override ValueTask<Microsoft.EntityFrameworkCore.Diagnostics.InterceptionResult<int>> SavingChangesAsync(
            Microsoft.EntityFrameworkCore.Diagnostics.DbContextEventData eventData,
            Microsoft.EntityFrameworkCore.Diagnostics.InterceptionResult<int> result,
            CancellationToken cancellationToken = default)
        {
            if (Thrown >= failures) return ValueTask.FromResult(result);
            Thrown++;
            throw new DbUpdateException("save failed",
                new Npgsql.PostgresException("could not serialize access", "ERROR", "ERROR", Npgsql.PostgresErrorCodes.SerializationFailure));
        }
    }

    // Fails the first read made inside a transaction. Npgsql throws that one bare.
    private sealed class ReadClash : Microsoft.EntityFrameworkCore.Diagnostics.DbCommandInterceptor
    {
        public bool Thrown { get; private set; }

        public override ValueTask<Microsoft.EntityFrameworkCore.Diagnostics.InterceptionResult<System.Data.Common.DbDataReader>> ReaderExecutingAsync(
            System.Data.Common.DbCommand command,
            Microsoft.EntityFrameworkCore.Diagnostics.CommandEventData eventData,
            Microsoft.EntityFrameworkCore.Diagnostics.InterceptionResult<System.Data.Common.DbDataReader> result,
            CancellationToken cancellationToken = default)
        {
            if (Thrown || command.Transaction == null) return ValueTask.FromResult(result);
            Thrown = true;
            throw new Npgsql.PostgresException("could not serialize access", "ERROR", "ERROR", Npgsql.PostgresErrorCodes.SerializationFailure);
        }
    }

    [Test]
    [Category("NFR-R5")]
    public async Task CastBallotAsync_RejectsReplayAfterTheFirstVote()
    {
        var poll = await CreatePollingElectionAsync(voters: 1);
        var service = new ElectionService(_context);

        (await service.CastBallotAsync(poll.Election.Id, poll.Voters[0].Id, poll.BallotFor(0))).Success.Should().BeTrue();
        var replay = await service.CastBallotAsync(poll.Election.Id, poll.Voters[0].Id, poll.BallotFor(0));

        replay.Success.Should().BeFalse();
        replay.Error.Should().Be("already-voted");
        _context.PendingBallots.Should().HaveCount(1);
        _context.SeatVotes.Should().HaveCount(2);
    }

    [Test]
    [Category("FR-39")]
    public async Task CastBallotAsync_StoresOnlySealedChoicesOfAFixedSize()
    {
        var poll = await CreatePollingElectionAsync(voters: 2);
        var service = new ElectionService(_context);
        await service.CastBallotAsync(poll.Election.Id, poll.Voters[0].Id, poll.BallotFor(0));
        await service.CastBallotAsync(poll.Election.Id, poll.Voters[1].Id, new CastBallotDto([
            new BallotSeatChoiceDto(poll.Seats[0].Id, []),
            new BallotSeatChoiceDto(poll.Seats[1].Id, []),
        ]));

        var stored = _context.PendingBallots.Select(x => x.SealedChoices).ToList();
        stored.Should().OnlyContain(x => !x.Contains("\"N\"") && !x.Contains("\"S\""));
        // Padding hides how many choices a ballot carries.
        stored.Select(x => x.Length).Distinct().Should().ContainSingle();
        stored.Should().OnlyContain(x => x.StartsWith(Constants.Elections.BallotSealPrefix));
        BallotSeal.Open(OfficerKey, stored[0], poll.Election.Id, poll.Election.BallotSealVersion).Should().Contain($"{poll.Nominations[0].Id}");
    }

    [Test]
    [Category("FR-39")]
    public async Task CastBallotAsync_RefusesWhenTheElectionHasNoKey()
    {
        var poll = await CreatePollingElectionAsync(voters: 1);
        poll.Election.BallotPublicKey = null;
        await _context.SaveChangesAsync();

        (await new ElectionService(_context).CastBallotAsync(poll.Election.Id, poll.Voters[0].Id, poll.BallotFor(0))).Error.Should().Be("not-open");
        _context.PendingBallots.Should().BeEmpty();
    }

    [Test]
    [Category("FR-39")]
    public async Task CastBallotAsync_KeepsTheDateOnlyOnTheVoteRows()
    {
        var poll = await CreatePollingElectionAsync(voters: 1);

        await new ElectionService(_context).CastBallotAsync(poll.Election.Id, poll.Voters[0].Id, poll.BallotFor(0));

        _context.VoterRolls.Single(x => x.MemberId == poll.Voters[0].Id).VotedAt!.Value.TimeOfDay.Should().Be(TimeSpan.Zero);
        _context.SeatVotes.Should().OnlyContain(x => x.VotedAt.TimeOfDay == TimeSpan.Zero);
    }

    [Test]
    [Category("FR-39")]
    public async Task CastBallotAsync_OneBadSeatWritesNothing()
    {
        var poll = await CreatePollingElectionAsync(voters: 1);
        var ballot = new CastBallotDto([
            new BallotSeatChoiceDto(poll.Seats[0].Id, [poll.Nominations[0].Id]),
            new BallotSeatChoiceDto(poll.Seats[1].Id, [poll.Nominations[0].Id]),
        ]);

        var result = await new ElectionService(_context).CastBallotAsync(poll.Election.Id, poll.Voters[0].Id, ballot);

        result.Error.Should().Be("invalid-ballot");
        _context.PendingBallots.Should().BeEmpty();
        _context.SeatVotes.Should().BeEmpty();
        _context.VoterRolls.Single(x => x.MemberId == poll.Voters[0].Id).VotedAt.Should().BeNull();
    }

    [Test]
    [Category("FR-39")]
    public async Task CastBallotAsync_RejectsABallotThatLeavesOutASeat()
    {
        var poll = await CreatePollingElectionAsync(voters: 1);
        var ballot = new CastBallotDto([new BallotSeatChoiceDto(poll.Seats[0].Id, [poll.Nominations[0].Id])]);

        var result = await new ElectionService(_context).CastBallotAsync(poll.Election.Id, poll.Voters[0].Id, ballot);

        result.Error.Should().Be("invalid-ballot");
    }

    [Test]
    [Category("FR-39")]
    public async Task CastBallotAsync_RejectsMoreChoicesThanPlaces()
    {
        var poll = await CreatePollingElectionAsync(voters: 1);
        var ballot = new CastBallotDto([
            new BallotSeatChoiceDto(poll.Seats[0].Id, [poll.Nominations[0].Id]),
            new BallotSeatChoiceDto(poll.Seats[1].Id, [poll.Nominations[1].Id, poll.Nominations[2].Id, poll.Nominations[1].Id]),
        ]);

        (await new ElectionService(_context).CastBallotAsync(poll.Election.Id, poll.Voters[0].Id, ballot)).Error.Should().Be("invalid-ballot");
    }

    [Test]
    [Category("FR-39")]
    public async Task CastBallotAsync_AcceptsABlankSeat()
    {
        var poll = await CreatePollingElectionAsync(voters: 1);
        var ballot = new CastBallotDto([
            new BallotSeatChoiceDto(poll.Seats[0].Id, [poll.Nominations[0].Id]),
            new BallotSeatChoiceDto(poll.Seats[1].Id, []),
        ]);

        (await new ElectionService(_context).CastBallotAsync(poll.Election.Id, poll.Voters[0].Id, ballot)).Success.Should().BeTrue();
    }

    [Test]
    [Category("FR-39")]
    public async Task CastBallotAsync_RejectsAVoterNotOnTheRoll()
    {
        var poll = await CreatePollingElectionAsync(voters: 1);
        var outsider = await CreateAndSaveTestMemberAsync("Outsider", "outsider@example.com", "01799999999", "9999999999");

        (await new ElectionService(_context).CastBallotAsync(poll.Election.Id, outsider.Id, poll.BallotFor(0))).Error.Should().Be("not-eligible");
    }

    [Test]
    [Category("FR-39")]
    public async Task CastBallotAsync_RejectsAVoterOnTheRollWhoIsNotEligible()
    {
        var poll = await CreatePollingElectionAsync(voters: 1);
        _context.VoterRolls.Single(x => x.MemberId == poll.Voters[0].Id).IsEligible = false;
        await _context.SaveChangesAsync();

        var cast = await new ElectionService(_context).CastBallotAsync(poll.Election.Id, poll.Voters[0].Id, poll.BallotFor(0));

        cast.Error.Should().Be("not-eligible");
        _context.SeatVotes.Any().Should().BeFalse();
    }

    [Test]
    [Category("FR-48")]
    public async Task AuditEntries_AfterCastAndCount_HoldNoVoterOrBallotIdentity()
    {
        var poll = await CreatePollingElectionAsync(voters: Constants.Elections.MinimumBallotsToCount);
        var service = new ElectionService(_context);
        var codes = new List<string>();
        for (var i = 0; i < poll.Voters.Length; i++)
            codes.Add((await service.CastBallotAsync(poll.Election.Id, poll.Voters[i].Id, poll.BallotFor(i))).TrackingCode!);
        await CloseAndStartCountingAsync(service, poll.Election);
        (await service.CountAsync(poll.Election.Id, OfficerPrivateKey)).Error.Should().BeNull();

        var entries = _context.ElectionAuditEntries.AsNoTracking().Where(x => x.ElectionId == poll.Election.Id).ToList();
        entries.Should().NotBeEmpty();
        entries.Should().OnlyContain(x => x.ActorUserId == null);
        var ballotIds = _context.Ballots.AsNoTracking().Select(b => b.Id.ToString()).ToList();
        foreach (var entry in entries)
        {
            codes.Should().OnlyContain(c => !entry.DetailJson.Contains(c));
            ballotIds.Should().OnlyContain(b => !entry.DetailJson.Contains(b));
            poll.Voters.Should().OnlyContain(v => !entry.DetailJson.Contains("memberId"));
        }
    }

    [Test]
    [Category("FR-39")]
    public async Task CountAsync_MovesEveryBallotAtOnceAndRewritesTheReceipts()
    {
        var poll = await CreatePollingElectionAsync(voters: 2 * Constants.Elections.MinimumBallotsToCount);
        var service = new ElectionService(_context);
        var issued = new List<string>();
        for (var i = 0; i < poll.Voters.Length; i++)
            issued.Add((await service.CastBallotAsync(poll.Election.Id, poll.Voters[i].Id, poll.BallotFor(i))).TrackingCode!);
        var receiptIdsAtVote = _context.BallotReceipts.Select(x => x.Id).ToList();
        _context.Ballots.Should().BeEmpty();

        await CloseAndStartCountingAsync(service, poll.Election);
        (await service.CountAsync(poll.Election.Id, OfficerPrivateKey)).Error.Should().BeNull();

        _context.ChangeTracker.Clear();
        _context.PendingBallots.Should().BeEmpty();
        _context.Ballots.Should().HaveCount(issued.Count);
        _context.BallotReceipts.Select(x => x.TrackingCode).Should().BeEquivalentTo(issued);
        _context.BallotReceipts.Select(x => x.Id).Should().NotIntersectWith(receiptIdsAtVote);
    }

    [Test]
    [Category("FR-39")]
    public async Task CountAsync_RefusesWhenFewerBallotsThanTheMinimumWereCast()
    {
        var poll = await CreatePollingElectionAsync(voters: Constants.Elections.MinimumBallotsToCount - 1);
        var service = new ElectionService(_context);
        await CastAllAsync(service, poll);
        await CloseAndStartCountingAsync(service, poll.Election);

        (await service.CountAsync(poll.Election.Id, OfficerPrivateKey)).Error.Should().Be("below-threshold");
        _context.Ballots.Should().BeEmpty();
        _context.ElectionResults.Should().BeEmpty();
    }

    [Test]
    [Category("FR-39")]
    public async Task CountAsync_RefusesAKeyTheElectionWasNotSealedUnder()
    {
        var poll = await CreatePollingElectionAsync(voters: Constants.Elections.MinimumBallotsToCount);
        var service = new ElectionService(_context);
        await CastAllAsync(service, poll);
        await CloseAndStartCountingAsync(service, poll.Election);
        using var other = RSA.Create(Constants.Elections.BallotKeyMinBits);

        (await service.CountAsync(poll.Election.Id, Convert.ToBase64String(other.ExportPkcs8PrivateKey()))).Error.Should().Be("wrong-key");
        (await service.CountAsync(poll.Election.Id, "not base64")).Error.Should().Be("wrong-key");
        (await service.CountAsync(poll.Election.Id, null)).Error.Should().Be("no-key");
        _context.PendingBallots.Should().HaveCount(Constants.Elections.MinimumBallotsToCount);
    }

    [Test]
    [Category("FR-39")]
    public async Task CountAsync_StopsWhenReceiptsAndBallotsDoNotMatch()
    {
        var poll = await CreatePollingElectionAsync(voters: Constants.Elections.MinimumBallotsToCount);
        var service = new ElectionService(_context);
        await CastAllAsync(service, poll);
        _context.BallotReceipts.Remove(_context.BallotReceipts.First());
        await _context.SaveChangesAsync();
        await CloseAndStartCountingAsync(service, poll.Election);

        (await service.CountAsync(poll.Election.Id, OfficerPrivateKey)).Error.Should().Be("integrity");
        _context.ElectionResults.Should().BeEmpty();
    }

    // TODO 37.13j. Both elections are sealed under the same key, so only the election id in the
    // seal stops a ballot from one being counted in the other.
    [Test]
    [Category("FR-39")]
    public async Task CountAsync_RefusesABallotSealedForAnotherElection()
    {
        var poll = await CreatePollingElectionAsync(voters: Constants.Elections.MinimumBallotsToCount);
        var service = new ElectionService(_context);
        await CastAllAsync(service, poll);
        var moved = _context.PendingBallots.First();
        var choices = BallotSeal.Open(OfficerKey, moved.SealedChoices, poll.Election.Id, poll.Election.BallotSealVersion);
        moved.SealedChoices = BallotSeal.Seal(OfficerPublicKey, choices, poll.Election.Id + 1, Constants.Elections.BallotSealVersion);
        await _context.SaveChangesAsync();
        await CloseAndStartCountingAsync(service, poll.Election);

        (await service.CountAsync(poll.Election.Id, OfficerPrivateKey)).Error.Should().Be("unreadable");
        _context.ChangeTracker.Clear();
        _context.Ballots.Should().BeEmpty();
        _context.ElectionResults.Should().BeEmpty();
        _context.PendingBallots.Should().HaveCount(Constants.Elections.MinimumBallotsToCount);
    }

    [Test]
    [Category("FR-39")]
    public async Task CountAsync_RefusesALegacyBallotInAVersion2Election()
    {
        var poll = await CreatePollingElectionAsync(voters: Constants.Elections.MinimumBallotsToCount);
        var service = new ElectionService(_context);
        await CastAllAsync(service, poll);
        var moved = _context.PendingBallots.First();
        var choices = BallotSeal.Open(OfficerKey, moved.SealedChoices, poll.Election.Id, poll.Election.BallotSealVersion);
        moved.SealedChoices = BallotSeal.Seal(OfficerPublicKey, choices, poll.Election.Id, Constants.Elections.BallotSealLegacyVersion);
        await _context.SaveChangesAsync();
        await CloseAndStartCountingAsync(service, poll.Election);

        (await service.CountAsync(poll.Election.Id, OfficerPrivateKey)).Error.Should().Be("unreadable");
        _context.ElectionResults.Should().BeEmpty();
    }

    [Test]
    [Category("FR-39")]
    public async Task CountAsync_StillCountsAnElectionSealedInTheLegacyFormat()
    {
        var poll = await CreatePollingElectionAsync(voters: Constants.Elections.MinimumBallotsToCount);
        poll.Election.BallotSealVersion = Constants.Elections.BallotSealLegacyVersion;
        await _context.SaveChangesAsync();
        var service = new ElectionService(_context);
        await CastAllAsync(service, poll);
        _context.PendingBallots.Select(x => x.SealedChoices).ToList()
            .Should().OnlyContain(x => !x.StartsWith(Constants.Elections.BallotSealPrefix));
        await CloseAndStartCountingAsync(service, poll.Election);

        (await service.CountAsync(poll.Election.Id, OfficerPrivateKey)).Error.Should().BeNull();
    }

    [Test]
    [Category("FR-39")]
    public async Task CountAsync_RefusesDuringPolling()
    {
        var poll = await CreatePollingElectionAsync(voters: 1);

        var (results, error) = await new ElectionService(_context).CountAsync(poll.Election.Id, OfficerPrivateKey);

        results.Should().BeNull();
        error.Should().Be("not-counting");
    }

    [Test]
    [Category("FR-39")]
    public async Task CountAsync_ElectsTheTopCandidatesUpToTheSeatCount()
    {
        // Two places on the second seat and two candidates, so both are elected.
        var poll = await CreatePollingElectionAsync(voters: Constants.Elections.MinimumBallotsToCount);
        var service = new ElectionService(_context);
        await CastAllAsync(service, poll);
        await CloseAndStartCountingAsync(service, poll.Election);

        var first = (await service.CountAsync(poll.Election.Id, OfficerPrivateKey)).Results!;
        // Once stored, the results come back without the key.
        var second = (await service.CountAsync(poll.Election.Id, null)).Results;

        first.Should().NotBeNull();
        first.Single(x => x.NominationId == poll.Nominations[0].Id).VoteCount.Should().Be(Constants.Elections.MinimumBallotsToCount);
        first.Where(x => x.ElectionSeatId == poll.Seats[1].Id).Should().OnlyContain(x => x.IsElected && !x.IsTie);
        second.Should().BeEquivalentTo(first);
        _context.ElectionResults.Should().HaveCount(first.Count);
    }

    [Test]
    [Category("FR-39")]
    public async Task CountAsync_FlagsATieAtTheLastPlace()
    {
        // One place on the first seat and two candidates level on votes.
        var poll = await CreatePollingElectionAsync(voters: Constants.Elections.MinimumBallotsToCount);
        var service = new ElectionService(_context);
        for (var i = 0; i < poll.Voters.Length; i++)
            await service.CastBallotAsync(poll.Election.Id, poll.Voters[i].Id, new CastBallotDto([
                new BallotSeatChoiceDto(poll.Seats[0].Id, [poll.Nominations[i % 2 == 0 ? 0 : 3].Id]),
                new BallotSeatChoiceDto(poll.Seats[1].Id, []),
            ]));
        await CloseAndStartCountingAsync(service, poll.Election);

        var results = (await service.CountAsync(poll.Election.Id, OfficerPrivateKey)).Results;

        results!.Where(x => x.ElectionSeatId == poll.Seats[0].Id).Should().HaveCount(2).And.OnlyContain(x => x.IsTie && !x.IsElected);
    }

    [Test]
    [Category("FR-39")]
    public async Task SetPhaseAsync_CannotDeclare()
    {
        var poll = await CreatePollingElectionAsync(voters: 1);
        await ClosePollingAsync(poll.Election);
        var service = new ElectionService(_context);
        await service.SetPhaseAsync(poll.Election.Id, ElectionPhase.Counting);

        (await service.SetPhaseAsync(poll.Election.Id, ElectionPhase.Declared)).Should().BeFalse();
    }

    [Test]
    [Category("FR-48")]
    public async Task SetPhase_WritesAnAuditEntryThatNamesNoVoter()
    {
        var poll = await CreatePollingElectionAsync(voters: 1);
        var service = new ElectionService(_context);

        await CloseAndStartCountingAsync(service, poll.Election);

        var entry = _context.ElectionAuditEntries.Single(x => x.Action == Constants.Elections.AuditActions.PhaseChanged);
        entry.DetailJson.Should().Contain("Counting");
        entry.ActorUserId.Should().BeNull();
    }

    [Test]
    [Category("FR-48")]
    public async Task Count_AndDeclare_WriteAuditEntriesInAWholeChain()
    {
        var poll = await CreatePollingElectionAsync(voters: Constants.Elections.MinimumBallotsToCount);
        var service = new ElectionService(_context);
        await CastAllAsync(service, poll);
        await CloseAndStartCountingAsync(service, poll.Election);
        await service.CountAsync(poll.Election.Id, OfficerPrivateKey);
        await service.DeclareAsync(poll.Election.Id);

        _context.ElectionAuditEntries.Select(x => x.Action).Should().Contain([Constants.Elections.AuditActions.Counted, Constants.Elections.AuditActions.Declared]);
        (await new GHCAA.Infrastructure.Services.ElectionAuditWriter(_context).VerifyAsync(poll.Election.Id)).Ok.Should().BeTrue();
    }

    [Test]
    public async Task Declare_InsideTheCallersTransaction_JoinsItAndLeavesTheCommitToTheCaller()
    {
        var poll = await CreatePollingElectionAsync(voters: Constants.Elections.MinimumBallotsToCount);
        var service = new ElectionService(_context);
        await CastAllAsync(service, poll);
        await CloseAndStartCountingAsync(service, poll.Election);
        await service.CountAsync(poll.Election.Id, OfficerPrivateKey);

        await using var outer = await _context.Database.BeginTransactionAsync();
        var declared = await service.DeclareAsync(poll.Election.Id);

        declared.Should().BeTrue();
        _context.Database.CurrentTransaction.Should().BeSameAs(outer);
        await outer.RollbackAsync();
        (await _context.Elections.AsNoTracking().SingleAsync(x => x.Id == poll.Election.Id)).Phase.Should().Be(ElectionPhase.Counting);
    }

    [Test]
    [Category("FR-50")]
    public async Task KeyDestroyed_WritesAuditEntry()
    {
        var (service, id, _) = await DeclaredPollAsync();
        await service.DeclareAsync(id);
        await SetRecountWindowEndsAsync(id, DateTime.UtcNow.AddDays(-1));

        var error = await service.RecordKeyDestroyedAsync(id, 7);

        error.Should().BeNull();
        var entry = _context.ElectionAuditEntries.Single(x => x.ElectionId == id && x.Action == Constants.Elections.AuditActions.KeyDestroyed);
        entry.ActorUserId.Should().Be(7);
        (await new GHCAA.Infrastructure.Services.ElectionAuditWriter(_context).VerifyAsync(id)).Ok.Should().BeTrue();
        (await service.RecordKeyDestroyedAsync(id, 7)).Should().Be(Constants.Elections.Replies.AlreadyRecorded);
    }

    [Test]
    [Category("FR-39")]
    public async Task KeyDestroyed_MarksEveryCopyDestroyed()
    {
        var (service, id, _) = await DeclaredPollAsync();
        var holders = await HolderIdsAsync(id);
        _context.ElectionKeyCopies.AddRange(holders.Select(h => new ElectionKeyCopy { ElectionId = id, HolderAppointmentId = h, RecordedAt = DateTime.UtcNow, ConfirmedAt = DateTime.UtcNow }));
        await _context.SaveChangesAsync();
        await service.DeclareAsync(id);
        await SetRecountWindowEndsAsync(id, DateTime.UtcNow.AddDays(-1));

        (await service.RecordKeyDestroyedAsync(id, 7)).Should().BeNull();

        _context.ChangeTracker.Clear();
        _context.ElectionKeyCopies.Where(x => x.ElectionId == id).Should().OnlyContain(x => x.DestroyedAt != null);
    }

    [Test]
    [Category("FR-50")]
    public async Task KeyDestroyed_IndexRefusesASecondRowForTheSameElection()
    {
        var (service, id, _) = await DeclaredPollAsync();
        await service.DeclareAsync(id);
        await SetRecountWindowEndsAsync(id, DateTime.UtcNow.AddDays(-1));
        (await service.RecordKeyDestroyedAsync(id, 7)).Should().BeNull();

        _context.ElectionAuditEntries.Add(new ElectionAuditEntry
        {
            ElectionId = id,
            Seq = 9999,
            Action = Constants.Elections.AuditActions.KeyDestroyed,
            DetailJson = "{}",
            PrevHash = new string('0', 64),
            Hash = new string('1', 64),
            At = DateTime.UtcNow
        });
        var save = async () => await _context.SaveChangesAsync();

        await save.Should().ThrowAsync<DbUpdateException>();
        _context.ChangeTracker.Clear();
    }

    [Test]
    [Category("FR-50")]
    public async Task KeyDestroyed_TwoAtOnce_WritesOneRecord()
    {
        var (service, id, _) = await DeclaredPollAsync();
        await service.DeclareAsync(id);
        await SetRecountWindowEndsAsync(id, DateTime.UtcNow.AddDays(-1));

        var replies = await Task.WhenAll(service.RecordKeyDestroyedAsync(id, 7), service.RecordKeyDestroyedAsync(id, 8));

        replies.Count(r => r == null).Should().Be(1);
        replies.Count(r => r == "already-recorded").Should().Be(1);
        _context.ElectionAuditEntries.Count(x => x.ElectionId == id && x.Action == Constants.Elections.AuditActions.KeyDestroyed).Should().Be(1);
    }

    [Test]
    [Category("NFR-R5")]
    public async Task KeyDestroyed_BeforeDeclared_Refused()
    {
        var (service, id, _) = await DeclaredPollAsync();

        var error = await service.RecordKeyDestroyedAsync(id, 7);

        error.Should().Be(Constants.Elections.Replies.NotDeclared);
        _context.ElectionAuditEntries.Any(x => x.Action == Constants.Elections.AuditActions.KeyDestroyed).Should().BeFalse();
    }

    [Test]
    [Category("NFR-R5")]
    public async Task KeyDestroyed_MissingElection_NotFound()
    {
        var (service, id, _) = await DeclaredPollAsync();

        var error = await service.RecordKeyDestroyedAsync(id + 999, 7);

        error.Should().Be(Constants.Elections.Replies.NotFound);
    }

    [Test]
    [Category("FR-50")]
    public async Task KeyDestroyed_RecountWindowNotSet_Refused()
    {
        var (service, id, _) = await DeclaredPollAsync();
        await service.DeclareAsync(id);

        var error = await service.RecordKeyDestroyedAsync(id, 7);

        error.Should().Be(Constants.Elections.Replies.RecountWindowOpen);
        _context.ElectionAuditEntries.Any(x => x.Action == Constants.Elections.AuditActions.KeyDestroyed).Should().BeFalse();
    }

    [Test]
    [Category("FR-50")]
    public async Task KeyDestroyed_RecountWindowStillOpen_Refused()
    {
        var (service, id, _) = await DeclaredPollAsync();
        await service.DeclareAsync(id);
        await SetRecountWindowEndsAsync(id, DateTime.UtcNow.AddDays(3));

        var error = await service.RecordKeyDestroyedAsync(id, 7);

        error.Should().Be(Constants.Elections.Replies.RecountWindowOpen);
        _context.ElectionAuditEntries.Any(x => x.Action == Constants.Elections.AuditActions.KeyDestroyed).Should().BeFalse();
    }

    private Task SetRecountWindowEndsAsync(int id, DateTime endsOn) =>
        _context.Elections.Where(x => x.Id == id).ExecuteUpdateAsync(s => s.SetProperty(x => x.RecountWindowEndsOn, endsOn));

    private async Task<(ElectionService Service, int ElectionId, int Cast)> DeclaredPollAsync(bool publish = true, int voters = 12)
    {
        var poll = await CreatePollingElectionAsync(voters);
        var config = new Moq.Mock<GHCAA.Application.Interfaces.IOrgConfigService>();
        config.Setup(x => x.GetConfigAsync()).Returns(Task.FromResult(new OrgConfigDto { Elections = new ElectionSettingsDto { PublishPerSeatBallots = publish } }));
        var service = new ElectionService(_context, null, config.Object);
        await CastAllAsync(service, poll);
        await CloseAndStartCountingAsync(service, poll.Election);
        await service.CountAsync(poll.Election.Id, OfficerPrivateKey);
        return (service, poll.Election.Id, poll.Voters.Length);
    }

    [Test]
    [Category("FR-49")]
    public async Task OpenedBallots_BeforeDeclared_ReturnsNull()
    {
        var (service, id, _) = await DeclaredPollAsync();

        (await service.GetOpenedBallotsAsync(id)).Should().BeNull();
    }

    [Test]
    [Category("FR-49")]
    public async Task OpenedBallots_SettingOff_ReturnsNull()
    {
        var (service, id, _) = await DeclaredPollAsync(publish: false);
        await service.DeclareAsync(id);

        (await service.GetOpenedBallotsAsync(id)).Should().BeNull();
    }

    [Test]
    [Category("FR-49")]
    public async Task OpenedBallots_AfterDeclared_HoldOneRowPerBallotAndSeat()
    {
        var (service, id, cast) = await DeclaredPollAsync();
        await service.DeclareAsync(id);

        var opened = (await service.GetOpenedBallotsAsync(id))!;

        opened.Seats.Should().NotBeEmpty();
        opened.Seats.Should().OnlyContain(s => s.Ballots.Count <= cast);
        opened.Seats.Sum(s => s.Ballots.Sum(b => b.Count)).Should().Be(_context.BallotVotes.Count());
        (await service.GetOpenedBallotsAsync(id))!.Seats.Select(s => s.Ballots.Select(b => string.Join(",", b))).Should()
            .BeEquivalentTo(opened.Seats.Select(s => s.Ballots.Select(b => string.Join(",", b))), o => o.WithStrictOrdering());
    }

    // 37.14g. Anyone can recount the published ballots, so they must add up to the declared result.
    [Test]
    [Category("FR-49")]
    public async Task OpenedBallots_CountsMatchResults()
    {
        var (service, id, _) = await DeclaredPollAsync();
        await service.DeclareAsync(id);

        var opened = (await service.GetOpenedBallotsAsync(id))!;
        var recount = opened.Seats.SelectMany(s => s.Ballots.SelectMany(b => b.Select(n => (Seat: s.ElectionSeatId, Nomination: n))))
            .GroupBy(x => x).ToDictionary(g => g.Key, g => g.Count());
        var declared = _context.ElectionResults.Where(r => r.ElectionId == id && r.VoteCount > 0)
            .ToDictionary(r => (Seat: r.ElectionSeatId, Nomination: r.NominationId), r => r.VoteCount);

        recount.Should().BeEquivalentTo(declared);
    }

    // 37.14g. Voters on seat 1 alternate between two candidates. If the published list kept the cast
    // order, it would alternate too. With 40 ballots a shuffle lands on that order about once in 10^11.
    [Test]
    [Category("FR-49")]
    public async Task OpenedBallots_NotInCastOrder()
    {
        var (service, id, cast) = await DeclaredPollAsync(voters: 40);
        await service.DeclareAsync(id);
        var seat = _context.ElectionSeats.Single(x => x.ElectionId == id && x.Position == EcPositionIds.Member1);
        var nominations = _context.Nominations.Where(x => x.ElectionSeatId == seat.Id).OrderBy(x => x.Id).Select(x => x.Id).ToArray();
        var castOrder = Enumerable.Range(0, cast).Select(i => nominations[i % 2]).ToArray();

        var opened = (await service.GetOpenedBallotsAsync(id))!.Seats.Single(s => s.ElectionSeatId == seat.Id);

        opened.Ballots.Select(b => b.Single()).Should().NotEqual(castOrder);
    }

    [Test]
    [Category("FR-39")]
    public async Task DeclareAsync_WritesTheWinnersAsECMembers()
    {
        var poll = await CreatePollingElectionAsync(voters: Constants.Elections.MinimumBallotsToCount);
        var service = new ElectionService(_context);
        await CastAllAsync(service, poll);
        await CloseAndStartCountingAsync(service, poll.Election);

        (await service.DeclareAsync(poll.Election.Id)).Should().BeFalse("nothing has been counted yet");
        await service.CountAsync(poll.Election.Id, OfficerPrivateKey);
        (await service.DeclareAsync(poll.Election.Id)).Should().BeTrue();

        _context.ECMembers.Should().HaveCount(3);
        _context.ECMembers.Should().ContainSingle(x => x.MemberId == poll.Nominations[0].CandidateMemberId && x.Position == EcPositionIds.President);
        _context.Elections.AsNoTracking().Single().Phase.Should().Be(ElectionPhase.Declared);
    }

    [Test]
    [Category("FR-39")]
    public async Task Declare_WinnerGetsSameRowAsManualAssignment()
    {
        var poll = await CountedPollAsync();
        var service = new ElectionService(_context);
        (await service.DeclareAsync(poll.Election.Id)).Should().BeTrue();
        var president = poll.Nominations[0].CandidateMemberId;
        var declared = _context.ECMembers.AsNoTracking().Single(x => x.MemberId == president);

        var otherPeriod = new ECPeriod { Title = "2028", StartDate = DateTime.UtcNow.AddYears(2) };
        _context.ECPeriods.Add(otherPeriod);
        await _context.SaveChangesAsync();
        var governance = new GovernanceService(_context, new Moq.Mock<GHCAA.Application.Interfaces.INotificationService>().Object);
        await governance.AssignMemberToRoleAsync(otherPeriod.Id, president, EcPositionIds.President, "Elected: Election");
        var manual = _context.ECMembers.AsNoTracking().Single(x => x.ECPeriodId == otherPeriod.Id);

        declared.Should().BeEquivalentTo(manual, o => o
            .Excluding(x => x.Id).Excluding(x => x.ECPeriodId).Excluding(x => x.StartDate)
            .Excluding(x => x.Member).Excluding(x => x.ECPeriod).Excluding(x => x.EcPosition));
        declared.StartDate.Should().Be(_context.ECPeriods.AsNoTracking().Single(x => x.Id == poll.Election.ECPeriodId).StartDate);
        declared.ChangeReason.Should().Be("Elected: Election");
    }

    [Test]
    [Category("FR-39")]
    public async Task Declare_SeatAlreadyFull_RollsBackAndSaysWhy()
    {
        var poll = await CountedPollAsync();
        // Two winners for a position that now has one committee seat.
        (await _context.EcPositions.SingleAsync(x => x.Id == EcPositionIds.Member1)).SeatCount = 1;
        await _context.SaveChangesAsync();
        _context.ChangeTracker.Clear();

        var act = () => new ElectionService(_context).DeclareAsync(poll.Election.Id);

        var message = (await act.Should().ThrowAsync<RequestConflictException>()).Which.Message;
        message.Should().StartWith("Nothing was declared.").And.Contain("Member 1 is held by")
            .And.EndWith("End their term first. Fix that, then declare again.");
        _context.ECMembers.Should().BeEmpty();
        var election = _context.Elections.AsNoTracking().Single();
        election.Phase.Should().Be(ElectionPhase.Counting);
        election.DeclaredOn.Should().BeNull();
        _context.ElectionAuditEntries.Select(x => x.Action).Should().NotContain(Constants.Elections.AuditActions.Declared);
    }

    [Test]
    [Category("FR-39")]
    public async Task Declare_WinnerNoLongerActive_RollsBackAndSaysWhy()
    {
        var poll = await CountedPollAsync();
        (await _context.Members.SingleAsync(x => x.Id == poll.Nominations[0].CandidateMemberId)).Status = MembershipStatus.InactivePayment;
        await _context.SaveChangesAsync();
        _context.ChangeTracker.Clear();

        var act = () => new ElectionService(_context).DeclareAsync(poll.Election.Id);

        var winner = await _context.Members.AsNoTracking().SingleAsync(x => x.Id == poll.Nominations[0].CandidateMemberId);
        await act.Should().ThrowAsync<RequestConflictException>()
            .WithMessage($"Nothing was declared. {winner.FullName} could not join the committee: Only active members*");
        _context.ECMembers.Should().BeEmpty();
        _context.Elections.AsNoTracking().Single().Phase.Should().Be(ElectionPhase.Counting);
    }

    private async Task<PollingElection> CountedPollAsync()
    {
        var poll = await CreatePollingElectionAsync(voters: Constants.Elections.MinimumBallotsToCount);
        var service = new ElectionService(_context);
        await CastAllAsync(service, poll);
        await CloseAndStartCountingAsync(service, poll.Election);
        await service.CountAsync(poll.Election.Id, OfficerPrivateKey);
        return poll;
    }

    [Test]
    [Category("FR-39")]
    public async Task Declare_SetsAppointmentExpiryFromSetting()
    {
        var poll = await CreatePollingElectionAsync(voters: Constants.Elections.MinimumBallotsToCount);
        var service = new ElectionService(_context);
        await CastAllAsync(service, poll);
        await CloseAndStartCountingAsync(service, poll.Election);
        await service.CountAsync(poll.Election.Id, OfficerPrivateKey);
        var appointmentId = await AddLiveAppointmentAsync(poll.Election.Id, null);

        (await service.DeclareAsync(poll.Election.Id)).Should().BeTrue();

        var row = _context.ElectionAppointments.AsNoTracking().Single(x => x.Id == appointmentId);
        var declaredOn = _context.Elections.AsNoTracking().Single(x => x.Id == poll.Election.Id).DeclaredOn!.Value;
        row.ExpiresAt.Should().Be(declaredOn.AddDays(new ElectionSettingsDto().AccessEndsDaysAfterDeclare));
    }

    [Test]
    [Category("FR-39")]
    public async Task Declare_KeepsExistingExpiry()
    {
        var poll = await CreatePollingElectionAsync(voters: Constants.Elections.MinimumBallotsToCount);
        var service = new ElectionService(_context);
        await CastAllAsync(service, poll);
        await CloseAndStartCountingAsync(service, poll.Election);
        await service.CountAsync(poll.Election.Id, OfficerPrivateKey);
        var fixedExpiry = DateTime.UtcNow.AddDays(3);
        var appointmentId = await AddLiveAppointmentAsync(poll.Election.Id, fixedExpiry);

        (await service.DeclareAsync(poll.Election.Id)).Should().BeTrue();

        _context.ElectionAppointments.AsNoTracking().Single(x => x.Id == appointmentId).ExpiresAt.Should().Be(fixedExpiry);
    }

    private async Task<List<int>> HolderIdsAsync(int electionId, int count = 2)
    {
        var ids = new List<int>();
        for (var i = 0; i < count; i++)
            ids.Add(await AddLiveAppointmentAsync(electionId, null));
        return ids;
    }

    private async Task ConfirmAllCopiesAsync(int electionId)
    {
        foreach (var copy in _context.ElectionKeyCopies.Where(x => x.ElectionId == electionId))
            copy.ConfirmedAt = DateTime.UtcNow;
        await _context.SaveChangesAsync();
    }

    private async Task<(PollingElection Poll, List<int> Holders, ElectionService Service)> CampaignWithHoldersAsync()
    {
        var poll = await CreatePollingElectionAsync(voters: 1);
        var holders = await HolderIdsAsync(poll.Election.Id);
        _context.Elections.Single(x => x.Id == poll.Election.Id).Phase = ElectionPhase.Campaign;
        await _context.SaveChangesAsync();
        return (poll, holders, new ElectionService(_context));
    }

    private int HolderUser(int appointmentId) => _context.ElectionAppointments.AsNoTracking().Single(x => x.Id == appointmentId).UserId;

    [Test]
    [Category("FR-39")]
    public async Task SetBallotKey_WrongHolderCount_Refused()
    {
        var (poll, holders, service) = await CampaignWithHoldersAsync();

        (await service.SetBallotKeyAsync(poll.Election.Id, OfficerPublicKey, holders.Take(1).ToList())).Error.Should().Be(Constants.Elections.Replies.HolderCountWrong);
        (await service.SetBallotKeyAsync(poll.Election.Id, OfficerPublicKey, null)).Error.Should().Be(Constants.Elections.Replies.HolderCountWrong);
    }

    [Test]
    [Category("FR-39")]
    public async Task SetBallotKey_SameHolderTwice_Refused()
    {
        var (poll, holders, service) = await CampaignWithHoldersAsync();

        (await service.SetBallotKeyAsync(poll.Election.Id, OfficerPublicKey, [holders[0], holders[0]])).Error.Should().Be(Constants.Elections.Replies.HolderDuplicate);
    }

    [Test]
    [Category("FR-39")]
    public async Task SetBallotKey_HolderWithoutLiveAppointment_Refused()
    {
        var (poll, holders, service) = await CampaignWithHoldersAsync();
        _context.ElectionAppointments.Single(x => x.Id == holders[1]).RevokedAt = DateTime.UtcNow;
        await _context.SaveChangesAsync();

        (await service.SetBallotKeyAsync(poll.Election.Id, OfficerPublicKey, holders)).Error.Should().Be(Constants.Elections.Replies.HolderNotAppointed);
        (await service.SetBallotKeyAsync(poll.Election.Id, OfficerPublicKey, [holders[0], 999999])).Error.Should().Be(Constants.Elections.Replies.HolderNotAppointed);
    }

    [Test]
    [Category("FR-39")]
    public async Task SetBallotKey_HolderIsCandidate_Refused()
    {
        var (poll, holders, service) = await CampaignWithHoldersAsync();
        _context.ElectionAppointments.Single(x => x.Id == holders[0]).MemberId = poll.Nominations[0].CandidateMemberId;
        await _context.SaveChangesAsync();

        (await service.SetBallotKeyAsync(poll.Election.Id, OfficerPublicKey, holders)).Error.Should().Be(Constants.Elections.Replies.HolderConflict);
    }

    [Test]
    [Category("FR-39")]
    public async Task SetBallotKey_Replace_ClearsOldCopies()
    {
        var (poll, holders, service) = await CampaignWithHoldersAsync();
        (await service.SetBallotKeyAsync(poll.Election.Id, OfficerPublicKey, holders)).Success.Should().BeTrue();
        await ConfirmAllCopiesAsync(poll.Election.Id);

        using var other = RSA.Create(3072);
        (await service.SetBallotKeyAsync(poll.Election.Id, Convert.ToBase64String(other.ExportSubjectPublicKeyInfo()), holders)).Success.Should().BeTrue();

        var copies = await service.GetKeyCopiesAsync(poll.Election.Id, 987654);
        copies.Should().HaveCount(2).And.OnlyContain(x => x.ConfirmedAt == null && !x.IsMine);
    }

    [Test]
    [Category("FR-39")]
    public async Task GetKeyCopies_MarksTheCallersOwnCopy()
    {
        var (poll, holders, service) = await CampaignWithHoldersAsync();
        (await service.SetBallotKeyAsync(poll.Election.Id, OfficerPublicKey, holders)).Success.Should().BeTrue();
        var userId = HolderUser(holders[0]);

        var copies = await service.GetKeyCopiesAsync(poll.Election.Id, userId);

        copies.Where(x => x.IsMine).Select(x => x.AppointmentId).Should().Equal(holders[0]);
    }

    [Test]
    [Category("FR-39")]
    public async Task ConfirmKeyCopy_NotAHolder_Refused()
    {
        var (poll, holders, service) = await CampaignWithHoldersAsync();
        (await service.SetBallotKeyAsync(poll.Election.Id, OfficerPublicKey, holders)).Success.Should().BeTrue();

        (await service.ConfirmKeyCopyAsync(poll.Election.Id, 987654)).Should().Be(Constants.Elections.Replies.NotAHolder);
        (await service.ConfirmKeyCopyAsync(404404, 1)).Should().Be(Constants.Elections.Replies.NotFound);
    }

    [Test]
    [Category("FR-39")]
    public async Task ConfirmKeyCopy_Twice_Refused()
    {
        var (poll, holders, service) = await CampaignWithHoldersAsync();
        (await service.SetBallotKeyAsync(poll.Election.Id, OfficerPublicKey, holders)).Success.Should().BeTrue();
        var holderUser = HolderUser(holders[0]);

        (await service.ConfirmKeyCopyAsync(poll.Election.Id, holderUser)).Should().BeNull();
        (await service.ConfirmKeyCopyAsync(poll.Election.Id, holderUser)).Should().Be(Constants.Elections.Replies.AlreadyRecorded);
        _context.ElectionAuditEntries.Count(x => x.Action == Constants.Elections.AuditActions.KeyCopyConfirmed).Should().Be(1);
    }

    [Test]
    [Category("FR-39")]
    public async Task ConfirmKeyCopy_RevokedHolder_Refused()
    {
        var (poll, holders, service) = await CampaignWithHoldersAsync();
        (await service.SetBallotKeyAsync(poll.Election.Id, OfficerPublicKey, holders)).Success.Should().BeTrue();
        _context.ElectionAppointments.Single(x => x.Id == holders[0]).RevokedAt = DateTime.UtcNow;
        await _context.SaveChangesAsync();

        (await service.ConfirmKeyCopyAsync(poll.Election.Id, HolderUser(holders[0]))).Should().Be(Constants.Elections.Replies.NotAHolder);
    }

    [Test]
    [Category("FR-39")]
    public async Task Readiness_ConfirmedCopyOfRevokedHolder_NoLongerCounts()
    {
        var (poll, holders, service) = await CampaignWithHoldersAsync();
        (await service.SetBallotKeyAsync(poll.Election.Id, OfficerPublicKey, holders)).Success.Should().BeTrue();
        foreach (var h in holders)
            (await service.ConfirmKeyCopyAsync(poll.Election.Id, HolderUser(h))).Should().BeNull();
        async Task<bool> MetAsync() => (await service.GetReadinessAsync(poll.Election.Id))!.Items.Single(x => x.Key == Constants.Elections.Readiness.KeyCopies).Met;
        (await MetAsync()).Should().BeTrue();

        _context.ElectionAppointments.Single(x => x.Id == holders[0]).RevokedAt = DateTime.UtcNow;
        await _context.SaveChangesAsync();

        (await MetAsync()).Should().BeFalse();
    }

    [Test]
    [Category("FR-39")]
    public async Task Readiness_ListsKeyCopiesUntilAllConfirmed()
    {
        var (poll, holders, service) = await CampaignWithHoldersAsync();
        (await service.SetBallotKeyAsync(poll.Election.Id, OfficerPublicKey, holders)).Success.Should().BeTrue();
        async Task<bool> MetAsync() => (await service.GetReadinessAsync(poll.Election.Id))!.Items.Single(x => x.Key == Constants.Elections.Readiness.KeyCopies).Met;
        (await MetAsync()).Should().BeFalse();

        foreach (var h in holders)
            (await service.ConfirmKeyCopyAsync(poll.Election.Id, HolderUser(h))).Should().BeNull();

        (await MetAsync()).Should().BeTrue();
    }

    [Test]
    [Category("FR-39")]
    public async Task SetPhase_Polling_RefusedUntilCopiesConfirmed()
    {
        var (poll, holders, service) = await CampaignWithHoldersAsync();
        var order = 1;
        foreach (var n in _context.Nominations.Where(x => x.ElectionId == poll.Election.Id))
            n.BallotOrder = order++;
        await _context.SaveChangesAsync();
        await AttestAllAsync(service, poll.Election.Id);
        (await service.SetBallotKeyAsync(poll.Election.Id, OfficerPublicKey, holders)).Success.Should().BeTrue();

        (await service.SetPhaseAsync(poll.Election.Id, ElectionPhase.Polling)).Should().BeFalse();
        await ConfirmAllCopiesAsync(poll.Election.Id);
        (await service.SetPhaseAsync(poll.Election.Id, ElectionPhase.Polling)).Should().BeTrue();
    }

    private async Task<int> AddLiveAppointmentAsync(int electionId, DateTime? expiresAt)
    {
        var persona = new ElectionPersona { Name = "Scrutineer " + Guid.NewGuid(), GroupName = "Officials", Description = "d", DeclarationText = "d", IsActive = true };
        var user = new User { Username = "official-" + Guid.NewGuid(), PasswordHash = "x" };
        _context.ElectionPersonas.Add(persona);
        _context.Users.Add(user);
        await _context.SaveChangesAsync();
        var row = new ElectionAppointment { ElectionId = electionId, PersonaId = persona.Id, UserId = user.Id, DisplayName = "o", Email = "o@example.com", AppointedByUserId = user.Id, AppointedAt = DateTime.UtcNow, AcceptedAt = DateTime.UtcNow, DeclarationSignedAt = DateTime.UtcNow, ExpiresAt = expiresAt };
        _context.ElectionAppointments.Add(row);
        await _context.SaveChangesAsync();
        _context.ChangeTracker.Clear();
        return row.Id;
    }

    [Test]
    [Category("FR-39")]
    public async Task SetPhaseAsync_WillNotOpenPollingWithoutAKey()
    {
        var poll = await CreatePollingElectionAsync(voters: 1);
        var holders = await HolderIdsAsync(poll.Election.Id);
        _context.Elections.Single(x => x.Id == poll.Election.Id).BallotPublicKey = null;
        var service = await BackToCampaignAsync(poll);

        await AttestAllAsync(service, poll.Election.Id);

        (await service.SetPhaseAsync(poll.Election.Id, ElectionPhase.Polling)).Should().BeFalse();
        (await service.SetBallotKeyAsync(poll.Election.Id, OfficerPublicKey, holders)).Success.Should().BeTrue();
        await ConfirmAllCopiesAsync(poll.Election.Id);
        _context.ElectionAuditEntries.Select(x => x.Action).Should().Contain(Constants.Elections.AuditActions.BallotKeySet);
        (await service.SetPhaseAsync(poll.Election.Id, ElectionPhase.Polling)).Should().BeTrue();
    }

    [Test]
    [Category("FR-39")]
    public async Task Readiness_WithoutAttestations_ListsOnlyThoseUnmet_AndPollingStaysShut()
    {
        var poll = await CreatePollingElectionAsync(voters: 1);
        var service = await BackToCampaignAsync(poll);

        var readiness = await service.GetReadinessAsync(poll.Election.Id);

        readiness!.Ready.Should().BeFalse();
        readiness.Items.Where(x => !x.Met && !x.Advisory).Select(x => x.Key).Should().BeEquivalentTo(Constants.Elections.Readiness.Attested);
        readiness.Items.Where(x => x.Attestation).Select(x => x.Key).Should().BeEquivalentTo(Constants.Elections.Readiness.Attested);
        (await service.SetPhaseAsync(poll.Election.Id, ElectionPhase.Polling)).Should().BeFalse();
    }

    [Test]
    [Category("FR-39")]
    public async Task Readiness_TooFewApprovers_IsAdvisory_AndDoesNotBlockPolling()
    {
        var poll = await CreatePollingElectionAsync(voters: 1);
        var service = await BackToCampaignAsync(poll);
        await AttestAllAsync(service, poll.Election.Id);

        var readiness = await service.GetReadinessAsync(poll.Election.Id);

        readiness!.Ready.Should().BeTrue();
        readiness.Items.Should().ContainSingle(x => x.Key == Constants.Elections.Readiness.Approvers && !x.Met && x.Advisory);
        (await service.SetPhaseAsync(poll.Election.Id, ElectionPhase.Polling)).Should().BeTrue();
    }

    [Test]
    [Category("FR-39")]
    public async Task Readiness_TestElection_StillNeedsTheAttestations()
    {
        var poll = await CreatePollingElectionAsync(voters: 1);
        poll.Election.IsTest = true;

        var readiness = await (await BackToCampaignAsync(poll)).GetReadinessAsync(poll.Election.Id);

        readiness!.Ready.Should().BeFalse();
        readiness.Items.Where(x => x.Attestation).Should().HaveCount(4).And.OnlyContain(x => !x.Met);
    }

    [TestCase(Constants.Elections.Readiness.RollFrozen)]
    [TestCase(Constants.Elections.Readiness.CandidateList)]
    [TestCase(Constants.Elections.Readiness.BallotKey)]
    [TestCase(Constants.Elections.Readiness.Appointments)]
    [TestCase(Constants.Elections.Readiness.PollingWindow)]
    [Category("FR-39")]
    public async Task Readiness_EachStoredItem_BlocksPollingWhenUnmet(string key)
    {
        var poll = await CreatePollingElectionAsync(voters: 1);
        var service = await BackToCampaignAsync(poll);
        await AttestAllAsync(service, poll.Election.Id);
        switch (key)
        {
            case Constants.Elections.Readiness.RollFrozen:
                _context.VoterRolls.RemoveRange(_context.VoterRolls.Where(x => x.ElectionId == poll.Election.Id));
                break;
            case Constants.Elections.Readiness.CandidateList:
                poll.Nominations[1].BallotOrder = null;
                break;
            case Constants.Elections.Readiness.BallotKey:
                poll.Election.BallotPublicKey = null;
                break;
            case Constants.Elections.Readiness.Appointments:
                var persona = new ElectionPersona { Name = "Scrutineer", GroupName = "Officials", Description = "d", DeclarationText = "d" };
                var user = new User { Username = "official", PasswordHash = "x" };
                _context.AddRange(persona, user);
                await _context.SaveChangesAsync();
                _context.ElectionAppointments.Add(new ElectionAppointment { ElectionId = poll.Election.Id, PersonaId = persona.Id, UserId = user.Id, DisplayName = "o", Email = "o@example.com", AppointedByUserId = user.Id, AppointedAt = DateTime.UtcNow, AcceptedAt = DateTime.UtcNow });
                break;
            case Constants.Elections.Readiness.PollingWindow:
                poll.Election.PollingClosesOn = DateTime.UtcNow.AddMinutes(-1);
                break;
        }
        await _context.SaveChangesAsync();

        var readiness = await service.GetReadinessAsync(poll.Election.Id);

        readiness!.Ready.Should().BeFalse();
        readiness.Items.Where(x => !x.Met && !x.Advisory).Select(x => x.Key).Should().Equal(key);
        (await service.SetPhaseAsync(poll.Election.Id, ElectionPhase.Polling)).Should().BeFalse();
    }

    [Test]
    [Category("FR-39")]
    public async Task Readiness_UnknownElection_IsNull()
    {
        (await new ElectionService(_context).GetReadinessAsync(999_999)).Should().BeNull();
    }

    [Test]
    [Category("FR-39")]
    public async Task AttestReadiness_IsRecordedOnTheAuditChain_WithTheActor()
    {
        var poll = await CreatePollingElectionAsync(voters: 1);
        var user = new User { Username = "chief", PasswordHash = "x" };
        _context.Users.Add(user);
        var service = await BackToCampaignAsync(poll);

        (await service.AttestReadinessAsync(poll.Election.Id, user.Id, Constants.Elections.Readiness.MockElection)).Should().BeNull();

        var entry = _context.ElectionAuditEntries.Single(x => x.Action == Constants.Elections.AuditActions.ReadinessAttested);
        entry.ActorUserId.Should().Be(user.Id);
        entry.DetailJson.Should().Contain(Constants.Elections.Readiness.MockElection);
        (await service.GetReadinessAsync(poll.Election.Id))!.Items
            .Single(x => x.Key == Constants.Elections.Readiness.MockElection).Met.Should().BeTrue();
    }

    [Test]
    [Category("FR-39")]
    public async Task AttestReadiness_RefusesUnknownElection_StoredItem_SecondTime_AndAfterPollingOpens()
    {
        var poll = await CreatePollingElectionAsync(voters: 1);
        var service = await BackToCampaignAsync(poll);

        (await service.AttestReadinessAsync(999_999, 0, Constants.Elections.Readiness.MockElection)).Should().Be(Constants.Elections.Replies.NotFound);
        (await service.AttestReadinessAsync(poll.Election.Id, 0, Constants.Elections.Readiness.BallotKey)).Should().Be(Constants.Elections.Replies.Invalid);
        (await service.AttestReadinessAsync(poll.Election.Id, 0, Constants.Elections.Readiness.PaperStock)).Should().BeNull();
        (await service.AttestReadinessAsync(poll.Election.Id, 0, Constants.Elections.Readiness.PaperStock)).Should().Be(Constants.Elections.Replies.AlreadyRecorded);

        poll.Election.Phase = ElectionPhase.Polling;
        await _context.SaveChangesAsync();
        (await service.AttestReadinessAsync(poll.Election.Id, 0, Constants.Elections.Readiness.TechnicalAudit)).Should().Be(Constants.Elections.Replies.WrongPhase);
    }

    [Test]
    [Category("FR-39")]
    public async Task SetBallotKeyAsync_RefusesAWeakKeyAndAnyChangeOncePollingOpens()
    {
        var poll = await CreatePollingElectionAsync(voters: 1);
        var holders = await HolderIdsAsync(poll.Election.Id);
        var service = new ElectionService(_context);
        using var weak = RSA.Create(2048);

        (await service.SetBallotKeyAsync(poll.Election.Id, OfficerPublicKey, holders)).Error.Should().Be("phase-closed");
        _context.Elections.Single(x => x.Id == poll.Election.Id).Phase = ElectionPhase.Scrutiny;
        await _context.SaveChangesAsync();
        (await service.SetBallotKeyAsync(poll.Election.Id, Convert.ToBase64String(weak.ExportSubjectPublicKeyInfo()), holders)).Error.Should().Be("invalid-key");
        (await service.SetBallotKeyAsync(poll.Election.Id, "junk", holders)).Error.Should().Be("invalid-key");
        var ok = await service.SetBallotKeyAsync(poll.Election.Id, OfficerPublicKey, holders);
        ok.Fingerprint.Should().Be(BallotSeal.PrivateKeyFingerprint(OfficerKey));
    }

    [Test]
    public async Task SetBallotKeyAsync_SavesTheKeyAndItsAuditRowTogether()
    {
        var poll = await CreatePollingElectionAsync(voters: 1);
        var holders = await HolderIdsAsync(poll.Election.Id);
        _context.Elections.Single(x => x.Id == poll.Election.Id).Phase = ElectionPhase.Scrutiny;
        await _context.SaveChangesAsync();

        using var other = RSA.Create(3072);
        var result = await new ElectionService(_context).SetBallotKeyAsync(poll.Election.Id, Convert.ToBase64String(other.ExportSubjectPublicKeyInfo()), holders);

        result.Success.Should().BeTrue();
        _context.ChangeTracker.Clear();
        (await _context.Elections.AsNoTracking().SingleAsync(x => x.Id == poll.Election.Id)).BallotKeyFingerprint.Should().Be(result.Fingerprint);
        _context.ElectionAuditEntries.Count(x => x.ElectionId == poll.Election.Id && x.Action == Constants.Elections.AuditActions.BallotKeySet).Should().Be(1);
        _context.Database.CurrentTransaction.Should().BeNull();
    }

    [Test]
    public async Task SetBallotKeyAsync_JoinsAnOuterTransactionAndLeavesNothingWhenItRollsBack()
    {
        var poll = await CreatePollingElectionAsync(voters: 1);
        var holders = await HolderIdsAsync(poll.Election.Id);
        _context.Elections.Single(x => x.Id == poll.Election.Id).Phase = ElectionPhase.Scrutiny;
        await _context.SaveChangesAsync();

        var before = poll.Election.BallotKeyFingerprint;
        using var other = RSA.Create(3072);
        await using (var outer = await _context.Database.BeginTransactionAsync())
        {
            (await new ElectionService(_context).SetBallotKeyAsync(poll.Election.Id, Convert.ToBase64String(other.ExportSubjectPublicKeyInfo()), holders)).Success.Should().BeTrue();
            await outer.RollbackAsync();
        }

        _context.ChangeTracker.Clear();
        (await _context.Elections.AsNoTracking().SingleAsync(x => x.Id == poll.Election.Id)).BallotKeyFingerprint.Should().Be(before);
        _context.ElectionAuditEntries.Any(x => x.ElectionId == poll.Election.Id && x.Action == Constants.Elections.AuditActions.BallotKeySet).Should().BeFalse();
    }

    [Test]
    [Category("FR-39")]
    public async Task AddCandidateAsync_FailsAfterScrutiny()
    {
        var poll = await CreatePollingElectionAsync(voters: 3);

        var result = await new ElectionService(_context).AddCandidateAsync(poll.Election.Id,
            new SaveCandidateRequest(poll.Voters[0].Id, poll.Seats[0].Id, null, poll.Voters[1].Id, poll.Voters[2].Id));

        result.Error.Should().Be("phase-closed");
    }

    [Test]
    [Category("FR-39")]
    public async Task AddCandidateAsync_NeedsTwoOtherEligibleVotersAsProposerAndSeconder()
    {
        var poll = await CreatePollingElectionAsync(voters: 3);
        poll.Election.Phase = ElectionPhase.Scrutiny;
        await _context.SaveChangesAsync();
        var service = new ElectionService(_context);

        var self = await service.AddCandidateAsync(poll.Election.Id,
            new SaveCandidateRequest(poll.Voters[0].Id, poll.Seats[0].Id, null, poll.Voters[0].Id, poll.Voters[1].Id));
        var ok = await service.AddCandidateAsync(poll.Election.Id,
            new SaveCandidateRequest(poll.Voters[0].Id, poll.Seats[0].Id, null, poll.Voters[1].Id, poll.Voters[2].Id));

        self.Error.Should().Be("invalid-proposer");
        ok.Success.Should().BeTrue(ok.Error);
        _context.Nominations.Single(x => x.CandidateMemberId == poll.Voters[0].Id).Status.Should().Be(NominationStatus.Submitted);
    }

    [Test]
    [Category("FR-39")]
    public async Task RemoveCandidateAsync_FailsOnceTheCandidateListIsOut()
    {
        var poll = await CreatePollingElectionAsync(voters: 1);

        var result = await new ElectionService(_context).RemoveCandidateAsync(poll.Election.Id, poll.Nominations[1].Id);

        result.Error.Should().Be("phase-closed");
        _context.Nominations.Should().HaveCount(4);
    }

    [Test]
    [Category("FR-39")]
    public async Task CreateAsync_NeedsAnEmptyPeriodThatStartsOnceVotingIsOver()
    {
        var closes = DateTime.UtcNow.AddDays(10);
        var early = new ECPeriod { Title = "Early", StartDate = closes.AddDays(-1) };
        var taken = new ECPeriod { Title = "Taken", StartDate = closes.AddDays(5) };
        var fresh = new ECPeriod { Title = "Fresh", StartDate = closes.Date };
        _context.ECPeriods.AddRange(early, taken, fresh);
        var sitting = await CreateAndSaveTestMemberAsync();
        _context.ECMembers.Add(new ECMember { ECPeriod = taken, MemberId = sitting.Id, Position = EcPositionIds.President, StartDate = taken.StartDate });
        await _context.SaveChangesAsync();
        var service = new ElectionService(_context);
        CreateElectionDto For(int periodId) => new("Election", periodId, closes.AddDays(-9), closes.AddDays(-5), closes.AddDays(-1), closes, sitting.Id);

        (await service.CreateAsync(For(fresh.Id + 100))).Error.Should().Be("no-period");
        (await service.CreateAsync(For(early.Id))).Error.Should().Be("period-starts-early");
        (await service.CreateAsync(For(taken.Id))).Error.Should().Be("period-has-members");
        _context.Elections.Should().BeEmpty();

        var (created, error) = await service.CreateAsync(For(fresh.Id));

        error.Should().BeNull();
        created!.ECPeriodId.Should().Be(fresh.Id);
        _context.Elections.Should().ContainSingle();
        (await service.CreateAsync(For(fresh.Id))).Error.Should().Be("period-in-use");
    }

    [TestCase(3, null, null)]
    [TestCase(null, 25, null)]
    [TestCase(null, null, 4)]
    [Category("FR-39")]
    public async Task Create_LimitAboveOrgDefault_Refused(int? extensions, int? hours, int? days)
    {
        var (period, sitting, closes) = await AddFreshPeriodAsync();

        var (created, error) = await new ElectionService(_context).CreateAsync(
            new("Election", period.Id, closes.AddDays(-9), closes.AddDays(-5), closes.AddDays(-1), closes, sitting.Id, MaxPollingExtensions: extensions, MaxExtensionHours: hours, NominationReopenDays: days));

        created.Should().BeNull();
        error.Should().Be(Constants.Elections.Replies.LimitAboveDefault);
        _context.Elections.Should().BeEmpty();
    }

    [Test]
    [Category("FR-39")]
    public async Task Create_NullLimits_StoredAsNull()
    {
        var (period, sitting, closes) = await AddFreshPeriodAsync();

        var (_, error) = await new ElectionService(_context).CreateAsync(
            new("Election", period.Id, closes.AddDays(-9), closes.AddDays(-5), closes.AddDays(-1), closes, sitting.Id));

        error.Should().BeNull();
        var saved = await _context.Elections.SingleAsync();
        saved.MaxPollingExtensions.Should().BeNull();
        saved.MaxExtensionHours.Should().BeNull();
        saved.NominationReopenDays.Should().BeNull();
        saved.PollingExtensionCount.Should().Be(0);
    }

    [Test]
    [Category("FR-39")]
    public async Task Create_LimitAtOrBelowDefault_IsStored()
    {
        var (period, sitting, closes) = await AddFreshPeriodAsync();

        var (_, error) = await new ElectionService(_context).CreateAsync(
            new("Election", period.Id, closes.AddDays(-9), closes.AddDays(-5), closes.AddDays(-1), closes, sitting.Id, MaxPollingExtensions: 0, MaxExtensionHours: 24, NominationReopenDays: 1));

        error.Should().BeNull();
        var saved = await _context.Elections.SingleAsync();
        (saved.MaxPollingExtensions, saved.MaxExtensionHours, saved.NominationReopenDays).Should().Be((0, 24, 1));
    }

    private async Task<(ECPeriod Period, Member Sitting, DateTime Closes)> AddFreshPeriodAsync()
    {
        var closes = DateTime.UtcNow.AddDays(10);
        var period = new ECPeriod { Title = "Fresh", StartDate = closes.Date };
        _context.ECPeriods.Add(period);
        var sitting = await CreateAndSaveTestMemberAsync();
        await _context.SaveChangesAsync();
        return (period, sitting, closes);
    }

    [Test]
    [Category("FR-39")]
    public async Task Database_HoldsOneLiveElectionPerPeriod_ButAnArchivedOneDoesNotCount()
    {
        var period = new ECPeriod { Title = "Next", StartDate = DateTime.UtcNow.AddDays(30) };
        _context.ECPeriods.Add(period);
        await _context.SaveChangesAsync();
        Election Make(ElectionPhase phase) => new()
        {
            Title = "Election",
            ECPeriodId = period.Id,
            Phase = phase,
            NominationOpensOn = DateTime.UtcNow,
            NominationClosesOn = DateTime.UtcNow.AddDays(1),
            PollingOpensOn = DateTime.UtcNow.AddDays(2),
            PollingClosesOn = DateTime.UtcNow.AddDays(3)
        };
        _context.Elections.AddRange(Make(ElectionPhase.Archived), Make(ElectionPhase.Polling));
        await _context.SaveChangesAsync();

        _context.Elections.Add(Make(ElectionPhase.Announced));

        await FluentActions.Awaiting(() => _context.SaveChangesAsync())
            .Should().ThrowAsync<Microsoft.EntityFrameworkCore.DbUpdateException>("two admins can race past the service check");
    }

    private async Task<ECPeriod> AddPeriodAsync(string title, int startsInDays)
    {
        var period = new ECPeriod { Title = title, StartDate = DateTime.UtcNow.AddDays(startsInDays) };
        _context.ECPeriods.Add(period);
        await _context.SaveChangesAsync();
        return period;
    }

    private static Election MakeElection(int periodId, ElectionPhase phase, bool isTest = false, DateTime? declaredOn = null) => new()
    {
        Title = "Election",
        ECPeriodId = periodId,
        Phase = phase,
        IsTest = isTest,
        DeclaredOn = declaredOn,
        NominationOpensOn = DateTime.UtcNow,
        NominationClosesOn = DateTime.UtcNow.AddDays(1),
        PollingOpensOn = DateTime.UtcNow.AddDays(2),
        PollingClosesOn = DateTime.UtcNow.AddDays(3)
    };

    [Test]
    [Category("FR-47")]
    public async Task Database_ARehearsalDoesNotBlockTheRealElection_InEitherOrder()
    {
        var first = await AddPeriodAsync("First", 30);
        var second = await AddPeriodAsync("Second", 60);
        _context.Elections.AddRange(
            MakeElection(first.Id, ElectionPhase.Polling, isTest: true), MakeElection(first.Id, ElectionPhase.Polling),
            MakeElection(second.Id, ElectionPhase.Polling), MakeElection(second.Id, ElectionPhase.Polling, isTest: true));
        await _context.SaveChangesAsync();

        _context.Elections.Add(MakeElection(first.Id, ElectionPhase.Announced));

        await FluentActions.Awaiting(() => _context.SaveChangesAsync())
            .Should().ThrowAsync<DbUpdateException>("two real elections still cannot share a period");
    }

    [Test]
    [Category("FR-47")]
    public async Task CreateAsync_ARehearsalAndTheRealElectionDoNotBlockEachOther()
    {
        var closes = DateTime.UtcNow.AddDays(10);
        var period = new ECPeriod { Title = "Next", StartDate = closes.Date };
        _context.ECPeriods.Add(period);
        var member = await CreateAndSaveTestMemberAsync();
        await _context.SaveChangesAsync();
        var service = new ElectionService(_context);
        CreateElectionDto For(bool isTest) => new("Election", period.Id, closes.AddDays(-9), closes.AddDays(-5), closes.AddDays(-1), closes, member.Id, IsTest: isTest);

        (await service.CreateAsync(For(true))).Error.Should().BeNull();
        (await service.CreateAsync(For(true))).Error.Should().BeNull("a second rehearsal is fine");
        (await service.CreateAsync(For(false))).Error.Should().BeNull("the rehearsals are not live elections");
        (await service.CreateAsync(For(false))).Error.Should().Be("period-in-use");
        _context.Elections.Count(x => !x.IsTest).Should().Be(1);
    }

    [Test]
    [Category("FR-47")]
    public async Task CreateAsync_ARehearsalSkipsThePeriodStartAndMembersChecks()
    {
        var closes = DateTime.UtcNow.AddDays(10);
        var early = new ECPeriod { Title = "Early", StartDate = closes.AddDays(-1) };
        var taken = new ECPeriod { Title = "Taken", StartDate = closes.AddDays(5) };
        _context.ECPeriods.AddRange(early, taken);
        var sitting = await CreateAndSaveTestMemberAsync();
        _context.ECMembers.Add(new ECMember { ECPeriod = taken, MemberId = sitting.Id, Position = EcPositionIds.President, StartDate = taken.StartDate });
        await _context.SaveChangesAsync();
        var service = new ElectionService(_context);
        CreateElectionDto For(int periodId, bool isTest) => new("Election", periodId, closes.AddDays(-9), closes.AddDays(-5), closes.AddDays(-1), closes, sitting.Id, IsTest: isTest);

        (await service.CreateAsync(For(early.Id, true))).Error.Should().BeNull();
        (await service.CreateAsync(For(taken.Id, true))).Error.Should().BeNull();
        (await service.CreateAsync(For(early.Id, false))).Error.Should().Be("period-starts-early");
        (await service.CreateAsync(For(taken.Id, false))).Error.Should().Be("period-has-members");
    }

    [Test]
    [Category("FR-39")]
    public async Task DeclareAsync_SecondCallIsRefused_AndNothingIsWrittenTwice()
    {
        var poll = await CreatePollingElectionAsync(voters: Constants.Elections.MinimumBallotsToCount);
        var service = new ElectionService(_context);
        await CastAllAsync(service, poll);
        await CloseAndStartCountingAsync(service, poll.Election);
        await service.CountAsync(poll.Election.Id, OfficerPrivateKey);
        var options = new DbContextOptionsBuilder<GHCAA.Infrastructure.Data.ApplicationDbContext>()
            .UseSqlite(_context.Database.GetDbConnection()).Options;
        await using var other = new GHCAA.Infrastructure.Data.ApplicationDbContext(options);

        (await service.DeclareAsync(poll.Election.Id)).Should().BeTrue();
        (await new ElectionService(other).DeclareAsync(poll.Election.Id)).Should().BeFalse("the election is no longer in Counting");

        _context.ECMembers.AsNoTracking().Should().HaveCount(3);
        _context.ElectionAuditEntries.AsNoTracking().Count(x => x.Action == Constants.Elections.AuditActions.Declared).Should().Be(1);
    }

    [Test]
    [Category("FR-39")]
    public async Task GetLatestDeclaredAsync_IsNullWhenNothingIsDeclared()
    {
        var period = await AddPeriodAsync("P", 30);
        _context.Elections.Add(MakeElection(period.Id, ElectionPhase.Counting));
        await _context.SaveChangesAsync();

        (await new ElectionService(_context).GetLatestDeclaredAsync()).Should().BeNull();
    }

    [Test]
    [Category("FR-39")]
    public async Task GetLatestDeclaredAsync_PicksTheNewestDeclaredOrArchivedAndSkipsRehearsals()
    {
        var now = DateTime.UtcNow;
        var p1 = await AddPeriodAsync("P1", 30);
        var p2 = await AddPeriodAsync("P2", 60);
        var p3 = await AddPeriodAsync("P3", 90);
        var p4 = await AddPeriodAsync("P4", 120);
        var older = MakeElection(p1.Id, ElectionPhase.Archived, declaredOn: now.AddDays(-30));
        var newest = MakeElection(p2.Id, ElectionPhase.Declared, declaredOn: now.AddDays(-5));
        var rehearsal = MakeElection(p3.Id, ElectionPhase.Declared, isTest: true, declaredOn: now.AddDays(-1));
        var counting = MakeElection(p4.Id, ElectionPhase.Counting);
        _context.Elections.AddRange(older, newest, rehearsal, counting);
        await _context.SaveChangesAsync();

        var result = await new ElectionService(_context).GetLatestDeclaredAsync();

        result.Should().NotBeNull();
        result!.Id.Should().Be(newest.Id);
        result.Phase.Should().Be(ElectionPhase.Declared);
    }

    [Test]
    [Category("FR-39")]
    public async Task GetBallotAsync_ShowsNamesAndPlacesAndWhetherTheMemberHasVoted()
    {
        var poll = await CreatePollingElectionAsync(voters: 1);
        var service = new ElectionService(_context);

        var before = await service.GetBallotAsync(poll.Election.Id, poll.Voters[0].Id);

        before!.HasVoted.Should().BeFalse();
        before.BallotKeyFingerprint.Should().Be(poll.Election.BallotKeyFingerprint);
        before.Seats.Select(s => s.PositionTitle).Should().Equal("President", "Member 1");
        before.Seats.Select(s => s.Places).Should().Equal(1, 2);
        before.Seats[1].Candidates.Select(c => c.Name).Should().Equal("Member 1", "Member 2");
        before.Seats[1].Candidates.Select(c => c.NominationId).Should().Equal(poll.Nominations[1].Id, poll.Nominations[2].Id);

        await service.CastBallotAsync(poll.Election.Id, poll.Voters[0].Id, poll.BallotFor(0));

        (await service.GetBallotAsync(poll.Election.Id, poll.Voters[0].Id))!.HasVoted.Should().BeTrue();
        (await service.GetBallotAsync(poll.Election.Id + 100, poll.Voters[0].Id)).Should().BeNull();
    }

    // 37.14b. Seats and candidates show from CandidateList through Polling only.
    [TestCase(ElectionPhase.Nomination, 0)]
    [TestCase(ElectionPhase.Scrutiny, 0)]
    [TestCase(ElectionPhase.CandidateList, 2)]
    [TestCase(ElectionPhase.Polling, 2)]
    [TestCase(ElectionPhase.Counting, 0)]
    [TestCase(ElectionPhase.Declared, 0)]
    [Category("FR-39")]
    public async Task GetBallotAsync_ShowsThePaperOnlyFromCandidateListThroughPolling(ElectionPhase phase, int seatCount)
    {
        var poll = await CreatePollingElectionAsync(voters: 1);
        poll.Election.Phase = phase;
        await _context.SaveChangesAsync();

        var ballot = await new ElectionService(_context).GetBallotAsync(poll.Election.Id, poll.Voters[0].Id);

        ballot!.Phase.Should().Be(phase);
        ballot.Seats.Should().HaveCount(seatCount);
    }

    [Test]
    [Category("FR-39")]
    public async Task GetSeatsAsync_ListsEverySeatEvenBeforeTheCandidateList()
    {
        var poll = await CreatePollingElectionAsync(voters: 1);
        poll.Election.Phase = ElectionPhase.Nomination;
        await _context.SaveChangesAsync();
        var service = new ElectionService(_context);

        var seats = await service.GetSeatsAsync(poll.Election.Id);

        seats.Should().HaveCount(2);
        seats!.Should().OnlyContain(s => s.Places >= 1 && s.PositionTitle != "");
        (await service.GetSeatsAsync(poll.Election.Id + 100)).Should().BeNull();
    }

    [Test]
    [Category("FR-39")]
    public async Task GetBallotAsync_SaysWhetherTheMemberCanVoteAndWhyNot()
    {
        var poll = await CreatePollingElectionAsync(voters: 2);
        var unpaid = _context.VoterRolls.Single(x => x.MemberId == poll.Voters[1].Id);
        unpaid.IsEligible = false;
        unpaid.IneligibilityReason = "Membership dues are overdue.";
        var outsider = await CreateAndSaveTestMemberAsync("Outsider", "outsider@example.com", "01799999999", "9999999999");
        await _context.SaveChangesAsync();
        var service = new ElectionService(_context);

        var eligible = await service.GetBallotAsync(poll.Election.Id, poll.Voters[0].Id);
        var onRollButNot = await service.GetBallotAsync(poll.Election.Id, poll.Voters[1].Id);
        var notOnRoll = await service.GetBallotAsync(poll.Election.Id, outsider.Id);

        eligible!.IsEligible.Should().BeTrue();
        eligible.IneligibilityReason.Should().BeNull();
        onRollButNot!.IsEligible.Should().BeFalse();
        onRollButNot.IneligibilityReason.Should().Be("Membership dues are overdue.");
        notOnRoll!.IsEligible.Should().BeFalse();
        notOnRoll.IneligibilityReason.Should().Be("You are not on the voter roll for this election.");
    }

    [Test]
    [Category("FR-39")]
    public async Task GetBallotAsync_LeavesEligibilityOpenUntilTheRollIsFrozen()
    {
        var poll = await CreatePollingElectionAsync(voters: 1);
        _context.VoterRolls.RemoveRange(_context.VoterRolls);
        await _context.SaveChangesAsync();

        var ballot = await new ElectionService(_context).GetBallotAsync(poll.Election.Id, poll.Voters[0].Id);

        ballot!.IsEligible.Should().BeNull();
        ballot.IneligibilityReason.Should().BeNull();
    }

    [Test]
    [Category("FR-39")]
    public async Task GetBallotAsync_GivesAReasonWhenTheRollRowHasNone()
    {
        var poll = await CreatePollingElectionAsync(voters: 1);
        _context.VoterRolls.Single(x => x.MemberId == poll.Voters[0].Id).IsEligible = false;
        await _context.SaveChangesAsync();

        var ballot = await new ElectionService(_context).GetBallotAsync(poll.Election.Id, poll.Voters[0].Id);

        ballot!.IsEligible.Should().BeFalse();
        ballot.IneligibilityReason.Should().Be("You are not eligible to vote in this election.");
    }

    [Test]
    [Category("FR-39")]
    public async Task GetTrackingCodesAsync_StaysHiddenUntilTheCountHasRun()
    {
        var poll = await CreatePollingElectionAsync(voters: Constants.Elections.MinimumBallotsToCount);
        var service = new ElectionService(_context);
        var issued = new List<string>();
        for (var i = 0; i < poll.Voters.Length; i++)
            issued.Add((await service.CastBallotAsync(poll.Election.Id, poll.Voters[i].Id, poll.BallotFor(i))).TrackingCode!);

        (await service.GetTrackingCodesAsync(poll.Election.Id)).Should().BeNull("receipts are still in voting order");
        await CloseAndStartCountingAsync(service, poll.Election);
        (await service.GetTrackingCodesAsync(poll.Election.Id)).Should().BeNull("the count has not run");
        await service.CountAsync(poll.Election.Id, OfficerPrivateKey);

        var codes = await service.GetTrackingCodesAsync(poll.Election.Id);

        codes.Should().BeEquivalentTo(issued);
        codes.Should().BeInAscendingOrder();
    }

    [Test]
    [Category("FR-39")]
    public async Task GetPublicResultsAsync_ShowsTurnoutAbstentionsAndCandidatesWithNoVotes()
    {
        var poll = await CreatePollingElectionAsync(voters: Constants.Elections.MinimumBallotsToCount);
        var service = new ElectionService(_context);
        var blankSeat = new CastBallotDto([
            new BallotSeatChoiceDto(poll.Seats[0].Id, [poll.Nominations[0].Id]),
            new BallotSeatChoiceDto(poll.Seats[1].Id, []),
        ]);
        (await service.CastBallotAsync(poll.Election.Id, poll.Voters[0].Id, blankSeat)).Success.Should().BeTrue();
        for (var i = 1; i < poll.Voters.Length; i++)
            (await service.CastBallotAsync(poll.Election.Id, poll.Voters[i].Id, poll.BallotFor(i))).Success.Should().BeTrue();
        await CloseAndStartCountingAsync(service, poll.Election);
        await service.CountAsync(poll.Election.Id, OfficerPrivateKey);

        (await service.GetPublicResultsAsync(poll.Election.Id)).Should().BeNull("the result is not declared yet");
        (await service.DeclareAsync(poll.Election.Id)).Should().BeTrue();

        var result = (await service.GetPublicResultsAsync(poll.Election.Id))!;

        result.EligibleVoters.Should().Be(poll.Voters.Length + 4);
        result.BallotsCast.Should().Be(poll.Voters.Length);
        result.SpoiledBallots.Should().Be(0);
        result.Seats.Select(s => s.Abstentions).Should().Equal(0, 1);
        var president = result.Seats[0].Candidates;
        president.Select(c => c.Name).Should().Equal("Member 0", "Member 3");
        president.Select(c => c.VoteCount).Should().Equal(poll.Voters.Length, 0);
        president.Select(c => c.IsElected).Should().Equal(true, false);
    }

    [Test]
    [Category("FR-39")]
    public async Task DeclareAsync_StartsTheWinnersWhenTheirPeriodStarts()
    {
        var poll = await CreatePollingElectionAsync(voters: Constants.Elections.MinimumBallotsToCount);
        var periodStart = DateTime.UtcNow.Date.AddDays(30);
        poll.Election.ECPeriod!.StartDate = periodStart;
        await _context.SaveChangesAsync();
        var service = new ElectionService(_context);
        await CastAllAsync(service, poll);
        await CloseAndStartCountingAsync(service, poll.Election);
        await service.CountAsync(poll.Election.Id, OfficerPrivateKey);

        (await service.DeclareAsync(poll.Election.Id)).Should().BeTrue();

        _context.ECMembers.Should().HaveCount(3).And.OnlyContain(x => x.StartDate == periodStart);
    }

    [Test]
    [Category("FR-39")]
    public async Task DeclareAsync_RefusesWhenThePeriodWasFilledMeanwhile()
    {
        var poll = await CreatePollingElectionAsync(voters: Constants.Elections.MinimumBallotsToCount);
        var service = new ElectionService(_context);
        await CastAllAsync(service, poll);
        await CloseAndStartCountingAsync(service, poll.Election);
        await service.CountAsync(poll.Election.Id, OfficerPrivateKey);
        var outsider = await CreateAndSaveTestMemberAsync();
        var added = new ECMember { ECPeriodId = poll.Election.ECPeriodId, MemberId = outsider.Id, Position = EcPositionIds.President, StartDate = DateTime.UtcNow };
        _context.ECMembers.Add(added);
        await _context.SaveChangesAsync();

        (await service.DeclareAsync(poll.Election.Id)).Should().BeFalse("someone was put in the period by hand");
        _context.ECMembers.Should().ContainSingle();
    }

    [Test]
    [Category("FR-39")]
    public async Task SetPhaseAsync_ToCandidateList_NumbersEachSeatFromOne()
    {
        var poll = await CreatePollingElectionAsync(voters: 1);
        poll.Election.Phase = ElectionPhase.Withdrawal;
        await _context.SaveChangesAsync();

        (await new ElectionService(_context).SetPhaseAsync(poll.Election.Id, ElectionPhase.CandidateList)).Should().BeTrue();

        new[] { poll.Nominations[0].BallotOrder, poll.Nominations[3].BallotOrder }.Should().BeEquivalentTo(new int?[] { 1, 2 });
        new[] { poll.Nominations[1].BallotOrder, poll.Nominations[2].BallotOrder }.Should().BeEquivalentTo(new int?[] { 1, 2 });
        _context.ElectionAuditEntries.Should().ContainSingle(x => x.Action == Constants.Elections.AuditActions.CandidateOrderSet);
    }

    [Test]
    [Category("FR-39")]
    public async Task SetPhaseAsync_AlphabeticalSetting_OrdersByName()
    {
        var (election, nominations) = await CreateWithdrawalElectionAsync("Zara", "adil", "Mina");
        var config = new Moq.Mock<GHCAA.Application.Interfaces.IOrgConfigService>();
        config.Setup(x => x.GetConfigAsync()).Returns(Task.FromResult(new OrgConfigDto
        {
            Elections = new ElectionSettingsDto { CandidateOrder = ElectionCandidateOrder.Alphabetical },
        }));

        (await new ElectionService(_context, null, config.Object).SetPhaseAsync(election.Id, ElectionPhase.CandidateList)).Should().BeTrue();

        nominations.Select(n => n.BallotOrder).Should().Equal(3, 1, 2);
    }

    [Test]
    [Category("FR-39")]
    public async Task SetPhaseAsync_PastCandidateList_KeepsTheOrder()
    {
        var poll = await CreatePollingElectionAsync(voters: 1);
        poll.Election.Phase = ElectionPhase.Withdrawal;
        await _context.SaveChangesAsync();
        var service = new ElectionService(_context);
        (await service.SetPhaseAsync(poll.Election.Id, ElectionPhase.CandidateList)).Should().BeTrue();
        var order = poll.Nominations.Select(n => n.BallotOrder).ToArray();

        (await service.SetPhaseAsync(poll.Election.Id, ElectionPhase.Campaign)).Should().BeTrue();

        poll.Nominations.Select(n => n.BallotOrder).Should().Equal(order);
        _context.ElectionAuditEntries.Count(x => x.Action == Constants.Elections.AuditActions.CandidateOrderSet).Should().Be(1);
    }

    [Test]
    [Category("FR-39")]
    public async Task GetBallotAsync_SortsByBallotOrder()
    {
        var poll = await CreatePollingElectionAsync(voters: 1);
        poll.Nominations[1].BallotOrder = 2;
        poll.Nominations[2].BallotOrder = 1;
        await _context.SaveChangesAsync();

        var ballot = await new ElectionService(_context).GetBallotAsync(poll.Election.Id, poll.Voters[0].Id);

        ballot!.Seats[1].Candidates.Select(c => c.NominationId).Should().Equal(poll.Nominations[2].Id, poll.Nominations[1].Id);
    }

    [Test]
    [Category("FR-39")]
    public async Task GetBallotAsync_NominationsWithoutAnOrder_FallBackToName()
    {
        var poll = await CreatePollingElectionAsync(voters: 1);
        (await _context.Members.FindAsync(poll.Nominations[1].CandidateMemberId))!.FullName = "Zara";
        (await _context.Members.FindAsync(poll.Nominations[2].CandidateMemberId))!.FullName = "Adil";
        await _context.SaveChangesAsync();

        var ballot = await new ElectionService(_context).GetBallotAsync(poll.Election.Id, poll.Voters[0].Id);

        ballot!.Seats[1].Candidates.Select(c => c.Name).Should().Equal("Adil", "Zara");
    }

    [Test]
    [Category("FR-39")]
    public async Task GetCurrentAsync_SkipsATestElection()
    {
        var period = new ECPeriod { Title = "2026", StartDate = DateTime.UtcNow.AddDays(-1) };
        _context.ECPeriods.Add(period);
        await _context.SaveChangesAsync();
        _context.Elections.Add(new Election { Title = "Rehearsal", ECPeriodId = period.Id, Phase = ElectionPhase.Polling, IsTest = true, NominationOpensOn = DateTime.UtcNow, NominationClosesOn = DateTime.UtcNow.AddDays(1), PollingOpensOn = DateTime.UtcNow.AddDays(2), PollingClosesOn = DateTime.UtcNow.AddDays(3) });
        await _context.SaveChangesAsync();
        var service = new ElectionService(_context);

        (await service.GetCurrentAsync()).Should().BeNull();
        (await service.IsTestAsync(_context.Elections.Single().Id)).Should().BeTrue();
    }

    [Test]
    [Category("FR-39")]
    public async Task DeclareAsync_TestElection_WritesNoCommitteeMembers()
    {
        var poll = await CreatePollingElectionAsync(voters: Constants.Elections.MinimumBallotsToCount);
        poll.Election.IsTest = true;
        await _context.SaveChangesAsync();
        var service = new ElectionService(_context);
        await CastAllAsync(service, poll);
        await CloseAndStartCountingAsync(service, poll.Election);
        await service.CountAsync(poll.Election.Id, OfficerPrivateKey);

        (await service.DeclareAsync(poll.Election.Id)).Should().BeTrue();

        _context.ECMembers.Should().BeEmpty();
        _context.Elections.AsNoTracking().Single().Phase.Should().Be(ElectionPhase.Declared);
    }

    [Test]
    [Category("FR-39")]
    public async Task CreateAsync_KeepsTheTestFlag()
    {
        var period = new ECPeriod { Title = "Next", StartDate = DateTime.UtcNow.AddDays(30) };
        _context.ECPeriods.Add(period);
        await _context.SaveChangesAsync();

        var (created, _) = await new ElectionService(_context).CreateAsync(new CreateElectionDto(
            "Rehearsal", period.Id, DateTime.UtcNow, DateTime.UtcNow.AddDays(1), DateTime.UtcNow.AddDays(2), DateTime.UtcNow.AddDays(3), 1, IsTest: true));

        created.Should().NotBeNull();
        (await new ElectionService(_context).GetAdminElectionAsync(created!.Id))!.IsTest.Should().BeTrue();
    }

    [Test]
    [Category("FR-39")]
    public async Task CreateAsync_SetsScrutinyAndWithdrawalDates()
    {
        var period = new ECPeriod { Title = "Next", StartDate = DateTime.UtcNow.AddDays(30) };
        _context.ECPeriods.Add(period);
        await _context.SaveChangesAsync();
        var start = DateTime.UtcNow.Date.AddDays(1);

        var (created, error) = await new ElectionService(_context).CreateAsync(new CreateElectionDto(
            "Election", period.Id, start, start.AddDays(5), start.AddDays(10), start.AddDays(12), 1,
            ElectionTieRule.RunOff, ScrutinyOn: start.AddDays(6), WithdrawalClosesOn: start.AddDays(8)));

        error.Should().BeNull();
        var stored = _context.Elections.Single(x => x.Id == created!.Id);
        stored.ScrutinyOn.Should().Be(start.AddDays(6));
        stored.WithdrawalClosesOn.Should().Be(start.AddDays(8));
        stored.TieRule.Should().Be(ElectionTieRule.RunOff);
    }

    [Test]
    [Category("FR-39")]
    public async Task CreateAsync_DatesOutOfOrder_Refused()
    {
        var period = new ECPeriod { Title = "Next", StartDate = DateTime.UtcNow.AddDays(30) };
        _context.ECPeriods.Add(period);
        await _context.SaveChangesAsync();
        var start = DateTime.UtcNow.Date.AddDays(1);
        var service = new ElectionService(_context);

        // Scrutiny before nominations close, then a withdrawal deadline after polling opens.
        var early = await service.CreateAsync(new CreateElectionDto(
            "Election", period.Id, start, start.AddDays(5), start.AddDays(10), start.AddDays(12), 1, ScrutinyOn: start.AddDays(4)));
        var late = await service.CreateAsync(new CreateElectionDto(
            "Election", period.Id, start, start.AddDays(5), start.AddDays(10), start.AddDays(12), 1, WithdrawalClosesOn: start.AddDays(11)));

        early.Error.Should().Be("dates-out-of-order");
        late.Error.Should().Be("dates-out-of-order");
        _context.Elections.Should().BeEmpty();
    }

    [Test]
    [Category("NFR-R5")]
    public async Task CreateAsync_MainDateMissing_Refused()
    {
        var period = new ECPeriod { Title = "Next", StartDate = DateTime.UtcNow.AddDays(30) };
        _context.ECPeriods.Add(period);
        await _context.SaveChangesAsync();
        var start = DateTime.UtcNow.Date.AddDays(1);

        // An empty date input reaches the server as DateTime.MinValue.
        var (created, error) = await new ElectionService(_context).CreateAsync(new CreateElectionDto(
            "Election", period.Id, default, default, default, default, 1, ScrutinyOn: start, WithdrawalClosesOn: start.AddDays(2)));

        created.Should().BeNull();
        error.Should().Be("dates-missing");
    }

    [Test]
    [Category("FR-39")]
    public async Task CreateAsync_DateWithNoZone_StoredAsUtcWithoutShift()
    {
        var period = new ECPeriod { Title = "Next", StartDate = DateTime.UtcNow.AddDays(60) };
        _context.ECPeriods.Add(period);
        await _context.SaveChangesAsync();
        // Built the way a bare yyyy-MM-dd from the web form binds, with no zone.
        var start = DateTime.SpecifyKind(DateTime.UtcNow.Date.AddDays(1), DateTimeKind.Unspecified);

        var (created, error) = await new ElectionService(_context).CreateAsync(new CreateElectionDto(
            "Election", period.Id, start, start.AddDays(5), start.AddDays(10), start.AddDays(12), 1, ScrutinyOn: start.AddDays(6)));

        error.Should().BeNull();
        var stored = _context.Elections.Single(x => x.Id == created!.Id);
        stored.NominationOpensOn.Should().Be(DateTime.SpecifyKind(start, DateTimeKind.Utc));
        stored.NominationOpensOn.Kind.Should().Be(DateTimeKind.Utc);
        stored.ScrutinyOn.Should().Be(DateTime.SpecifyKind(start.AddDays(6), DateTimeKind.Utc));
        stored.PollingClosesOn.Should().Be(DateTime.SpecifyKind(start.AddDays(12), DateTimeKind.Utc));
    }

    [Test]
    [Category("FR-39")]
    public async Task CountAsync_TwoPicksOnATwoPlaceSeat_CountsBoth()
    {
        var poll = await CreatePollingElectionAsync(voters: Constants.Elections.MinimumBallotsToCount);
        var service = new ElectionService(_context);
        foreach (var voter in poll.Voters)
        {
            var ballot = new CastBallotDto([
                new BallotSeatChoiceDto(poll.Seats[0].Id, [poll.Nominations[0].Id]),
                new BallotSeatChoiceDto(poll.Seats[1].Id, [poll.Nominations[1].Id, poll.Nominations[2].Id]),
            ]);
            (await service.CastBallotAsync(poll.Election.Id, voter.Id, ballot)).Success.Should().BeTrue();
        }
        await CloseAndStartCountingAsync(service, poll.Election);

        var results = (await service.CountAsync(poll.Election.Id, OfficerPrivateKey)).Results!;

        results.Where(x => x.ElectionSeatId == poll.Seats[1].Id).Select(x => x.VoteCount)
            .Should().Equal(Constants.Elections.MinimumBallotsToCount, Constants.Elections.MinimumBallotsToCount);
    }

    // 37.16h. A nominee uploads the photo voters see. An official approves or rejects it first.
    private sealed class FakePhotoStore : IFileStorageService
    {
        public int Saved { get; private set; }
        public List<string> Deleted { get; } = [];

        public Task<string> SaveFileAsync(Stream fileStream, string fileName, int memberId, FileUploadType uploadType, CancellationToken cancellationToken = default)
        {
            Saved++;
            return Task.FromResult($"/uploads/members/{memberId}/photo/{Saved}-{fileName}");
        }

        public Task DeleteFileAsync(string relativePath, CancellationToken cancellationToken = default)
        {
            Deleted.Add(relativePath);
            return Task.CompletedTask;
        }

        public string GetRelativeFilePath(int memberId, FileUploadType uploadType, string fileName) => fileName;
        public string? GetThumbnailPath(string relativePath) => null;
        public Task<StoredFile?> OpenReadAsync(string relativePath, CancellationToken cancellationToken = default) => Task.FromResult<StoredFile?>(null);
        public Task<bool> IsAvailableAsync(CancellationToken cancellationToken = default) => Task.FromResult(true);
    }

    private static UploadedFileDto PhotoFile() => new()
    {
        Content = new MemoryStream([1, 2, 3]),
        FileName = "me.jpg",
        ContentType = "image/jpeg",
        Length = 3,
    };

    private async Task<(ElectionService Service, Election Election, Nomination Nomination, Member[] Members)> SubmittedNominationAsync()
    {
        var (election, seat, m) = await CreateNominationElectionAsync();
        var service = new ElectionService(_context, fileStorage: new FakePhotoStore());
        var view = await service.SubmitNominationAsync(election.Id, Nominate(seat, m[0].Id, m[1].Id, m[2].Id));
        return (service, election, _context.Nominations.Single(x => x.Id == view.Id), m);
    }

    [Test]
    [Category("FR-39")]
    public async Task SubmitNomination_IgnoresPhotoPathInRequest()
    {
        var (election, seat, m) = await CreateNominationElectionAsync();

        await new ElectionService(_context).SubmitNominationAsync(election.Id,
            new NominationDto(seat.Id, m[0].Id, m[1].Id, m[2].Id, "Run", "https://elsewhere.example/photo.jpg"));

        var saved = _context.Nominations.Single();
        saved.PhotoPath.Should().BeNull();
        saved.PhotoStatus.Should().Be(NominationPhotoStatus.None);
    }

    [Test]
    [Category("FR-39")]
    public async Task SetNominationPhoto_ByTheNominee_IsSavedAsPending()
    {
        var (service, election, n, m) = await SubmittedNominationAsync();

        var (result, error) = await service.SetNominationPhotoAsync(election.Id, n.Id, m[0].Id, PhotoFile());

        error.Should().BeNull();
        result!.PhotoStatus.Should().Be(NominationPhotoStatus.Pending);
        n.PhotoPath.Should().Be(result.PhotoPath);
        n.PhotoStatus.Should().Be(NominationPhotoStatus.Pending);
    }

    [Test]
    [Category("FR-39")]
    public async Task SetNominationPhoto_NotTheNominee_Refused()
    {
        var (service, election, n, m) = await SubmittedNominationAsync();

        var (result, error) = await service.SetNominationPhotoAsync(election.Id, n.Id, m[1].Id, PhotoFile());

        result.Should().BeNull();
        error.Should().Be("not-nominee");
        n.PhotoStatus.Should().Be(NominationPhotoStatus.None);
    }

    [Test]
    [Category("FR-39")]
    public async Task SetNominationPhoto_OutsideNominationPhase_Refused()
    {
        var (service, election, n, m) = await SubmittedNominationAsync();
        election.Phase = ElectionPhase.Scrutiny;
        await _context.SaveChangesAsync();

        var (_, error) = await service.SetNominationPhotoAsync(election.Id, n.Id, m[0].Id, PhotoFile());

        error.Should().Be("phase-closed");
    }

    [Test]
    [Category("FR-39")]
    public async Task SetNominationPhoto_WrongElectionOrNoStore_Refused()
    {
        var (service, election, n, m) = await SubmittedNominationAsync();

        (await service.SetNominationPhotoAsync(election.Id + 100, n.Id, m[0].Id, PhotoFile())).Error.Should().Be("not-found");
        (await new ElectionService(_context).SetNominationPhotoAsync(election.Id, n.Id, m[0].Id, PhotoFile())).Error.Should().Be("no-storage");
    }

    [Test]
    [Category("FR-39")]
    public async Task SetNominationPhoto_NewUploadAfterApproval_GoesBackToPending()
    {
        var (service, election, n, m) = await SubmittedNominationAsync();
        var first = (await service.SetNominationPhotoAsync(election.Id, n.Id, m[0].Id, PhotoFile())).Result!;
        (await service.DecideNominationPhotoAsync(n.Id, true, first.PhotoPath, null, 7)).Should().BeNull();

        var second = (await service.SetNominationPhotoAsync(election.Id, n.Id, m[0].Id, PhotoFile())).Result!;

        second.PhotoPath.Should().NotBe(first.PhotoPath);
        n.PhotoStatus.Should().Be(NominationPhotoStatus.Pending);
        n.PhotoApprovedByUserId.Should().BeNull();
        n.PhotoApprovedAt.Should().BeNull();
    }

    [Test]
    [Category("FR-39")]
    public async Task DecidePhoto_RejectWithoutReason_Refused()
    {
        var (service, election, n, m) = await SubmittedNominationAsync();
        var photo = (await service.SetNominationPhotoAsync(election.Id, n.Id, m[0].Id, PhotoFile())).Result!;

        (await service.DecideNominationPhotoAsync(n.Id, false, photo.PhotoPath, "   ", 7)).Should().Be("reason-required");

        n.PhotoStatus.Should().Be(NominationPhotoStatus.Pending);
        _context.ElectionAuditEntries.Any(x => x.Action == Constants.Elections.AuditActions.NominationPhotoRejected).Should().BeFalse();
    }

    [Test]
    [Category("FR-39")]
    public async Task DecidePhoto_NothingPending_Refused()
    {
        var (service, _, n, _) = await SubmittedNominationAsync();

        (await service.DecideNominationPhotoAsync(n.Id, true, "/uploads/any.jpg", null, 7)).Should().Be("no-pending");
        (await service.DecideNominationPhotoAsync(n.Id + 100, true, "/uploads/any.jpg", null, 7)).Should().Be("not-found");
    }

    [Test]
    [Category("FR-39")]
    public async Task DecidePhoto_WritesOneAuditEntry()
    {
        var (service, election, n, m) = await SubmittedNominationAsync();
        var photo = (await service.SetNominationPhotoAsync(election.Id, n.Id, m[0].Id, PhotoFile())).Result!;

        (await service.DecideNominationPhotoAsync(n.Id, false, photo.PhotoPath, " Not a clear face ", 7)).Should().BeNull();

        n.PhotoStatus.Should().Be(NominationPhotoStatus.Rejected);
        n.PhotoApprovedByUserId.Should().Be(7);
        var entry = _context.ElectionAuditEntries.Single(x => x.ElectionId == election.Id
            && (x.Action == Constants.Elections.AuditActions.NominationPhotoApproved || x.Action == Constants.Elections.AuditActions.NominationPhotoRejected));
        entry.Action.Should().Be(Constants.Elections.AuditActions.NominationPhotoRejected);
        entry.DetailJson.Should().Contain("Not a clear face").And.Contain(photo.PhotoPath);
        (await new ElectionAuditWriter(_context).VerifyAsync(election.Id)).Ok.Should().BeTrue();
    }

    [Test]
    [Category("FR-39")]
    public async Task DecidePhoto_Approve_WritesOneAuditEntryWithActorAndPhoto()
    {
        var (service, election, n, m) = await SubmittedNominationAsync();
        var photo = (await service.SetNominationPhotoAsync(election.Id, n.Id, m[0].Id, PhotoFile())).Result!;

        (await service.DecideNominationPhotoAsync(n.Id, true, photo.PhotoPath, null, 7)).Should().BeNull();

        n.PhotoStatus.Should().Be(NominationPhotoStatus.Approved);
        n.PhotoApprovedAt.Should().NotBeNull();
        var entry = _context.ElectionAuditEntries.Single(x => x.ElectionId == election.Id && x.Action == Constants.Elections.AuditActions.NominationPhotoApproved);
        entry.ActorUserId.Should().Be(7);
        entry.DetailJson.Should().Contain($"\"nominationId\":{n.Id}").And.Contain(photo.PhotoPath);
    }

    // The official reviewed the first photo, then the nominee uploaded a second one.
    [Test]
    [Category("FR-39")]
    public async Task DecidePhoto_PhotoReplacedSinceReview_RefusedAndNothingDecided()
    {
        var (service, election, n, m) = await SubmittedNominationAsync();
        var reviewed = (await service.SetNominationPhotoAsync(election.Id, n.Id, m[0].Id, PhotoFile())).Result!;
        await service.SetNominationPhotoAsync(election.Id, n.Id, m[0].Id, PhotoFile());

        (await service.DecideNominationPhotoAsync(n.Id, true, reviewed.PhotoPath, null, 7)).Should().Be("photo-changed");

        n.PhotoStatus.Should().Be(NominationPhotoStatus.Pending);
        _context.ElectionAuditEntries.Any(x => x.Action == Constants.Elections.AuditActions.NominationPhotoApproved).Should().BeFalse();
    }

    // Another request changes the row after this one read it. The tracked copy stays stale, so the
    // save meets the concurrency tokens, as it would on a real race.
    [TestCase(true)]
    [TestCase(false)]
    [Category("FR-39")]
    public async Task DecidePhoto_RowChangedBetweenReadAndSave_RefusedWithoutAuditEntry(bool pathChanged)
    {
        var (service, election, n, m) = await SubmittedNominationAsync();
        var photo = (await service.SetNominationPhotoAsync(election.Id, n.Id, m[0].Id, PhotoFile())).Result!;
        if (pathChanged)
            await _context.Database.ExecuteSqlAsync($"UPDATE Nominations SET PhotoPath = {"/uploads/newer.jpg"} WHERE Id = {n.Id}");
        else
            await _context.Database.ExecuteSqlAsync($"UPDATE Nominations SET PhotoStatus = {(int)NominationPhotoStatus.Approved} WHERE Id = {n.Id}");

        (await service.DecideNominationPhotoAsync(n.Id, true, photo.PhotoPath, null, 7)).Should().Be("photo-changed");

        _context.ElectionAuditEntries.AsNoTracking().Any(x => x.Action == Constants.Elections.AuditActions.NominationPhotoApproved).Should().BeFalse();
    }

    [Test]
    [Category("FR-39")]
    public async Task SetNominationPhoto_DecidedWhileUploading_RefusedAndFileRemoved()
    {
        var (election, seat, m) = await CreateNominationElectionAsync();
        var store = new FakePhotoStore();
        var service = new ElectionService(_context, fileStorage: store);
        var view = await service.SubmitNominationAsync(election.Id, Nominate(seat, m[0].Id, m[1].Id, m[2].Id));
        await service.SetNominationPhotoAsync(election.Id, view.Id, m[0].Id, PhotoFile());
        await _context.Database.ExecuteSqlAsync($"UPDATE Nominations SET PhotoStatus = {(int)NominationPhotoStatus.Approved} WHERE Id = {view.Id}");

        var (result, error) = await service.SetNominationPhotoAsync(election.Id, view.Id, m[0].Id, PhotoFile());

        result.Should().BeNull();
        error.Should().Be("photo-changed");
        store.Deleted.Should().ContainSingle().Which.Should().EndWith("/2-me.jpg");
    }

    [TestCase(NominationStatus.Rejected)]
    [TestCase(NominationStatus.Withdrawn)]
    [Category("FR-39")]
    public async Task SetNominationPhoto_RejectedOrWithdrawnNomination_Refused(NominationStatus status)
    {
        var (service, election, n, m) = await SubmittedNominationAsync();
        n.Status = status;
        await _context.SaveChangesAsync();

        (await service.SetNominationPhotoAsync(election.Id, n.Id, m[0].Id, PhotoFile())).Error.Should().Be("nomination-closed");
        n.PhotoPath.Should().BeNull();
    }

    // Voters must not learn that a photo is waiting or was refused.
    [TestCase(NominationPhotoStatus.Pending)]
    [TestCase(NominationPhotoStatus.Rejected)]
    [Category("FR-39")]
    public async Task NominationLists_PublicHidesUnapprovedPhoto_OfficialsSeeIt(NominationPhotoStatus status)
    {
        var (service, election, n, _) = await SubmittedNominationAsync();
        n.PhotoPath = "/uploads/nomination.jpg";
        n.PhotoStatus = status;
        await _context.SaveChangesAsync();

        var shown = (await service.GetNominationsAsync(election.Id)).Single(x => x.Id == n.Id);
        var official = (await service.GetNominationsWithConsentAsync(election.Id)).Single(x => x.Id == n.Id);

        shown.PhotoPath.Should().BeNull();
        shown.PhotoStatus.Should().Be(NominationPhotoStatus.None);
        official.PhotoPath.Should().Be("/uploads/nomination.jpg");
        official.PhotoStatus.Should().Be(status);
    }

    [Test]
    [Category("FR-39")]
    public async Task NominationModel_PhotoPathAndStatusAreConcurrencyTokens()
    {
        var entity = _context.Model.FindEntityType(typeof(Nomination))!;

        entity.FindProperty(nameof(Nomination.PhotoPath))!.IsConcurrencyToken.Should().BeTrue();
        entity.FindProperty(nameof(Nomination.PhotoStatus))!.IsConcurrencyToken.Should().BeTrue();
        await Task.CompletedTask;
    }

    // The candidate's profile photo stands in until the nomination photo is approved.
    private async Task<PollingElection> PollWithPhotosAsync(NominationPhotoStatus status)
    {
        var poll = await CreatePollingElectionAsync(voters: 1);
        var candidate = _context.Members.Single(x => x.Id == poll.Nominations[0].CandidateMemberId);
        candidate.PhotoPath = "/uploads/profile.jpg";
        poll.Nominations[0].PhotoPath = "/uploads/nomination.jpg";
        poll.Nominations[0].PhotoStatus = status;
        await _context.SaveChangesAsync();
        return poll;
    }

    [TestCase(NominationPhotoStatus.Pending, "/uploads/profile.jpg")]
    [TestCase(NominationPhotoStatus.Rejected, "/uploads/profile.jpg")]
    [TestCase(NominationPhotoStatus.Approved, "/uploads/nomination.jpg")]
    [Category("FR-39")]
    public async Task Ballot_ShowsNominationPhotoOnlyWhenApproved(NominationPhotoStatus status, string expected)
    {
        var poll = await PollWithPhotosAsync(status);

        var ballot = await new ElectionService(_context).GetBallotAsync(poll.Election.Id, poll.Voters[0].Id);

        ballot!.Seats.SelectMany(s => s.Candidates).Single(c => c.NominationId == poll.Nominations[0].Id).PhotoUrl.Should().Be(expected);
    }

    [TestCase(NominationPhotoStatus.Pending, "/uploads/profile.jpg")]
    [TestCase(NominationPhotoStatus.Approved, "/uploads/nomination.jpg")]
    [Category("FR-39")]
    public async Task PublicList_ShowsNominationPhotoOnlyWhenApproved(NominationPhotoStatus status, string expected)
    {
        var poll = await PollWithPhotosAsync(status);

        var list = await new ElectionService(_context).GetPublicCandidateListAsync(poll.Election.Id);

        list!.SelectMany(s => s.Candidates).Single(c => c.NominationId == poll.Nominations[0].Id).PhotoUrl.Should().Be(expected);
    }

    // Nomination phase, one President seat, and three eligible members: candidate, proposer, seconder.
    private async Task<(Election Election, ElectionSeat Seat, Member[] Members)> CreateNominationElectionAsync()
    {
        var members = new[]
        {
            await CreateAndSaveTestMemberAsync("Candidate", "candidate@example.com", "01600000001", "6000000001"),
            await CreateAndSaveTestMemberAsync("Proposer", "proposer@example.com", "01600000002", "6000000002"),
            await CreateAndSaveTestMemberAsync("Seconder", "seconder@example.com", "01600000003", "6000000003"),
        };
        var election = new Election
        {
            Title = "Election",
            ECPeriod = new ECPeriod { Title = "2026", StartDate = DateTime.UtcNow.AddDays(30) },
            Phase = ElectionPhase.Nomination,
            NominationOpensOn = DateTime.UtcNow.AddDays(-1),
            NominationClosesOn = DateTime.UtcNow.AddDays(1),
            PollingOpensOn = DateTime.UtcNow.AddDays(3),
            PollingClosesOn = DateTime.UtcNow.AddDays(4),
        };
        var seat = new ElectionSeat { Election = election, Position = EcPositionIds.President };
        _context.Elections.Add(election);
        _context.ElectionSeats.Add(seat);
        foreach (var m in members)
            _context.VoterRolls.Add(new VoterRoll { Election = election, MemberId = m.Id, IsEligible = true, FrozenAt = DateTime.UtcNow });
        await _context.SaveChangesAsync();
        return (election, seat, members);
    }

    private static NominationDto Nominate(ElectionSeat seat, int candidate, int proposer, int seconder) =>
        new(seat.Id, candidate, proposer, seconder, "Run", null);

    [Test]
    [Category("FR-39")]
    public async Task SubmitNominationAsync_SavesASubmittedNomination()
    {
        var (election, seat, m) = await CreateNominationElectionAsync();

        var view = await new ElectionService(_context).SubmitNominationAsync(election.Id, Nominate(seat, m[0].Id, m[1].Id, m[2].Id));

        var saved = _context.Nominations.Single();
        saved.Id.Should().Be(view.Id);
        saved.CandidateMemberId.Should().Be(m[0].Id);
        saved.Status.Should().Be(NominationStatus.Submitted);
    }

    [Test]
    [Category("FR-39")]
    public async Task SubmitNominationAsync_RefusesAfterTheCloseDate()
    {
        var (election, seat, m) = await CreateNominationElectionAsync();
        election.NominationClosesOn = DateTime.UtcNow.AddMinutes(-1);
        await _context.SaveChangesAsync();

        var act = () => new ElectionService(_context).SubmitNominationAsync(election.Id, Nominate(seat, m[0].Id, m[1].Id, m[2].Id));

        await act.Should().ThrowAsync<InvalidOperationException>().WithMessage("Nominations are closed.");
    }

    [Test]
    [Category("FR-39")]
    public async Task SubmitNominationAsync_RefusesASeatFromAnotherElection()
    {
        var (election, _, m) = await CreateNominationElectionAsync();

        var act = () => new ElectionService(_context).SubmitNominationAsync(election.Id, new NominationDto(999, m[0].Id, m[1].Id, m[2].Id, "Run", null));

        await act.Should().ThrowAsync<InvalidOperationException>().WithMessage("The election seat was not found.");
    }

    [Test]
    [Category("FR-39")]
    public async Task SubmitNominationAsync_RefusesAProposerWhoIsNotEligible()
    {
        var (election, seat, m) = await CreateNominationElectionAsync();
        _context.VoterRolls.Single(v => v.MemberId == m[1].Id).IsEligible = false;
        await _context.SaveChangesAsync();

        var act = () => new ElectionService(_context).SubmitNominationAsync(election.Id, Nominate(seat, m[0].Id, m[1].Id, m[2].Id));

        await act.Should().ThrowAsync<InvalidOperationException>().WithMessage("Proposer and seconder must be eligible voters.");
    }

    [Test]
    [Category("FR-39")]
    public async Task SubmitNominationAsync_RefusesOneMemberAsProposerAndSeconder()
    {
        var (election, seat, m) = await CreateNominationElectionAsync();

        var act = () => new ElectionService(_context).SubmitNominationAsync(election.Id, Nominate(seat, m[0].Id, m[1].Id, m[1].Id));

        await act.Should().ThrowAsync<InvalidOperationException>().WithMessage("The proposer and the seconder must be different members.");
        _context.Nominations.Should().BeEmpty();
    }

    [Test]
    [Category("FR-39")]
    public async Task SubmitNominationAsync_RefusesASelfProposal()
    {
        var (election, seat, m) = await CreateNominationElectionAsync();

        var act = () => new ElectionService(_context).SubmitNominationAsync(election.Id, Nominate(seat, m[0].Id, m[0].Id, m[2].Id));

        await act.Should().ThrowAsync<InvalidOperationException>().WithMessage("Candidate cannot propose or second their own nomination.");
        _context.Nominations.Should().BeEmpty();
    }

    [Test]
    [Category("FR-39")]
    public async Task DecideNominationAsync_RejectsAndKeepsTheReason()
    {
        var (election, nominations) = await CreateWithdrawalElectionAsync("Zara");
        election.Phase = ElectionPhase.Scrutiny;
        var official = new User { Username = "scrutineer", PasswordHash = "x" };
        _context.Users.Add(official);
        await _context.SaveChangesAsync();

        var ok = await new ElectionService(_context).DecideNominationAsync(nominations[0].Id, official.Id, new ScrutinyDto(false, "Dues unpaid"));

        ok.Should().BeTrue();
        nominations[0].Status.Should().Be(NominationStatus.Rejected);
        var decision = _context.ScrutinyDecisions.Single();
        decision.DecidedByUserId.Should().Be(official.Id);
        decision.Reason.Should().Be("Dues unpaid");
    }

    [Test]
    [Category("FR-39")]
    [TestCase(null)]
    [TestCase("")]
    [TestCase("   ")]
    public async Task DecideNominationAsync_RefusesARejectionWithoutAReason(string? reason)
    {
        var (election, nominations) = await CreateWithdrawalElectionAsync("Zara");
        election.Phase = ElectionPhase.Scrutiny;
        await _context.SaveChangesAsync();

        var act = () => new ElectionService(_context).DecideNominationAsync(nominations[0].Id, 5, new ScrutinyDto(false, reason));

        await act.Should().ThrowAsync<InvalidOperationException>().WithMessage("Give a reason*");
        nominations[0].Status.Should().NotBe(NominationStatus.Rejected);
        _context.ScrutinyDecisions.Should().BeEmpty();
    }

    [Test]
    [Category("FR-39")]
    public async Task DecideNominationAsync_TrimsTheReasonAndAcceptsWithoutOne()
    {
        var (election, nominations) = await CreateWithdrawalElectionAsync("Zara", "Abir");
        election.Phase = ElectionPhase.Scrutiny;
        var official = new User { Username = "scrutineer", PasswordHash = "x" };
        _context.Users.Add(official);
        await _context.SaveChangesAsync();
        var service = new ElectionService(_context);

        nominations[1].ConsentAt = DateTime.UtcNow;
        TickFoundingCheck(nominations[1].Id, official.Id);
        await _context.SaveChangesAsync();
        await service.DecideNominationAsync(nominations[0].Id, official.Id, new ScrutinyDto(false, "  Dues unpaid  "));
        await service.DecideNominationAsync(nominations[1].Id, official.Id, new ScrutinyDto(true, "  "));

        _context.ScrutinyDecisions.Single(d => d.NominationId == nominations[0].Id).Reason.Should().Be("Dues unpaid");
        _context.ScrutinyDecisions.Single(d => d.NominationId == nominations[1].Id).Reason.Should().BeNull();
    }

    private ElectionService ServiceWithAccess()
    {
        var config = new Mock<IOrgConfigService>();
        config.Setup(s => s.GetConfigAsync()).ReturnsAsync(new OrgConfigDto());
        return new ElectionService(_context, access: new ElectionAccessService(_context, config.Object));
    }

    private async Task<int> UserForMemberAsync(string name, int memberId)
    {
        var user = new User { Username = name, PasswordHash = "x", MemberId = memberId };
        _context.Users.Add(user);
        await _context.SaveChangesAsync();
        return user.Id;
    }

    [Test]
    [Category("FR-37.16e")]
    public async Task DecideNomination_ConflictedOfficial_Refused()
    {
        var (_, election, n, m) = await SubmittedNominationAsync();
        election.Phase = ElectionPhase.Scrutiny;
        var official = await UserForMemberAsync("proposer-official", m[1].Id);

        var act = () => ServiceWithAccess().DecideNominationAsync(n.Id, official, new ScrutinyDto(true, null));

        (await act.Should().ThrowAsync<ElectionConflictException>()).WithMessage(Constants.Elections.ConflictErrors.ActorIsProposer);
        _context.ScrutinyDecisions.Should().BeEmpty();
    }

    [Test]
    [Category("FR-37.16e")]
    public async Task DecideNomination_UntiedOfficial_Decides()
    {
        var (_, election, n, _) = await SubmittedNominationAsync();
        election.Phase = ElectionPhase.Scrutiny;
        n.ConsentAt = DateTime.UtcNow;
        var other = await CreateAndSaveTestMemberAsync("Other", "other@example.com", "01600000009", "6000000009");
        var official = await UserForMemberAsync("untied-official", other.Id);
        TickFoundingCheck(n.Id, official);
        await _context.SaveChangesAsync();

        var ok = await ServiceWithAccess().DecideNominationAsync(n.Id, official, new ScrutinyDto(true, null));

        ok.Should().BeTrue();
        _context.ScrutinyDecisions.Should().ContainSingle();
    }

    [Test]
    [Category("FR-37.16e")]
    public async Task AddCandidate_ConflictedOfficial_Refused()
    {
        var (election, seat, m) = await CreateNominationElectionAsync();
        election.Phase = ElectionPhase.Scrutiny;
        var official = await UserForMemberAsync("proposer-official", m[1].Id);

        var result = await ServiceWithAccess().AddCandidateAsync(election.Id,
            new SaveCandidateRequest(m[0].Id, seat.Position, null, m[1].Id, m[2].Id), default, official);

        result.Success.Should().BeFalse();
        result.Error.Should().Be(Constants.Elections.ConflictErrors.ActorIsProposer);
        _context.Nominations.Should().BeEmpty();
    }

    [Test]
    [Category("FR-37.16e")]
    public async Task SubmitNomination_AppointedOfficial_Refused()
    {
        var (election, seat, m) = await CreateNominationElectionAsync();
        var persona = new ElectionPersona { Name = "Scrutineer", GroupName = "Officials", Description = "d", DeclarationText = "t", Permissions = ElectionPermission.DecideNominations, IsActive = true };
        _context.ElectionPersonas.Add(persona);
        var official = await UserForMemberAsync("candidate-official", m[0].Id);
        await _context.SaveChangesAsync();
        _context.ElectionAppointments.Add(new ElectionAppointment { ElectionId = election.Id, PersonaId = persona.Id, UserId = official, MemberId = m[0].Id, AppointedByUserId = official, DisplayName = "Official", Email = "o@example.com", AppointedAt = DateTime.UtcNow });
        await _context.SaveChangesAsync();

        var act = () => ServiceWithAccess().SubmitNominationAsync(election.Id, Nominate(seat, m[0].Id, m[1].Id, m[2].Id));

        (await act.Should().ThrowAsync<ElectionConflictException>()).WithMessage(Constants.Elections.ConflictErrors.NomineeIsOfficial);
        _context.Nominations.Should().BeEmpty();
    }

    [Test]
    [Category("FR-39")]
    public async Task GetNominationsWithConsentAsync_NamesTheCandidateAndTheSeat()
    {
        var (election, nominations) = await CreateWithdrawalElectionAsync("Zara", "Abir");

        var list = await new ElectionService(_context).GetNominationsWithConsentAsync(election.Id);

        list.Select(n => n.CandidateName).Should().Equal("Abir", "Zara");
        list.Should().OnlyContain(n => !string.IsNullOrEmpty(n.PositionTitle));
        list.Select(n => n.Id).Should().BeEquivalentTo(nominations.Select(n => n.Id));
    }

    [Test]
    [Category("FR-39")]
    public async Task GetNominationsAsync_KeepsNamesOffThePublicList()
    {
        var (election, _) = await CreateWithdrawalElectionAsync("Zara");

        var list = await new ElectionService(_context).GetNominationsAsync(election.Id);

        list.Single().CandidateName.Should().BeNull();
        list.Single().ConsentAt.Should().BeNull();
    }

    [Test]
    [Category("FR-39")]
    public async Task DecideNominationAsync_RefusesOutsideScrutiny()
    {
        var (_, nominations) = await CreateWithdrawalElectionAsync("Zara");

        var ok = await new ElectionService(_context).DecideNominationAsync(nominations[0].Id, 5, new ScrutinyDto(true, null));

        ok.Should().BeFalse();
        _context.ScrutinyDecisions.Should().BeEmpty();
    }

    [Test]
    [Category("FR-39")]
    public async Task DecideNominationAsync_LeavesAWithdrawnNominationAlone()
    {
        var (election, nominations) = await CreateWithdrawalElectionAsync("Zara");
        election.Phase = ElectionPhase.Scrutiny;
        nominations[0].Status = NominationStatus.Withdrawn;
        await _context.SaveChangesAsync();

        var ok = await new ElectionService(_context).DecideNominationAsync(nominations[0].Id, 5, new ScrutinyDto(true, null));

        ok.Should().BeFalse();
        nominations[0].Status.Should().Be(NominationStatus.Withdrawn);
    }

    [Test]
    [Category("FR-39")]
    public async Task WithdrawNominationAsync_WithdrawsTheCandidatesOwnNomination()
    {
        var (_, nominations) = await CreateWithdrawalElectionAsync("Zara");

        var ok = await new ElectionService(_context).WithdrawNominationAsync(nominations[0].Id, nominations[0].CandidateMemberId);

        ok.Should().BeTrue();
        nominations[0].Status.Should().Be(NominationStatus.Withdrawn);
        nominations[0].WithdrawnAt.Should().NotBeNull();
    }

    [Test]
    [Category("FR-39")]
    public async Task WithdrawNominationAsync_RefusesSomeoneElse()
    {
        var (_, nominations) = await CreateWithdrawalElectionAsync("Zara");

        var ok = await new ElectionService(_context).WithdrawNominationAsync(nominations[0].Id, nominations[0].ProposerMemberId);

        ok.Should().BeFalse();
        nominations[0].Status.Should().Be(NominationStatus.Accepted);
    }

    [Test]
    [Category("FR-39")]
    public async Task WithdrawNominationAsync_RefusesOutsideTheWithdrawalPhase()
    {
        var (election, nominations) = await CreateWithdrawalElectionAsync("Zara");
        election.Phase = ElectionPhase.CandidateList;
        await _context.SaveChangesAsync();

        var ok = await new ElectionService(_context).WithdrawNominationAsync(nominations[0].Id, nominations[0].CandidateMemberId);

        ok.Should().BeFalse();
    }

    // One President seat in Withdrawal, the phase before CandidateList, one accepted nomination per name, in the order given.
    private async Task<(Election Election, Nomination[] Nominations)> CreateWithdrawalElectionAsync(params string[] names)
    {
        var candidates = new List<Member>();
        for (var i = 0; i < names.Length; i++)
            candidates.Add(await CreateAndSaveTestMemberAsync(names[i], $"cand{i}@example.com", $"018{i:D8}", $"80{i:D8}"));
        var proposer = await CreateAndSaveTestMemberAsync("Proposer", "proposer@example.com", "01900000001", "7000000001");
        var seconder = await CreateAndSaveTestMemberAsync("Seconder", "seconder@example.com", "01900000002", "7000000002");
        var election = new Election
        {
            Title = "Election",
            ECPeriod = new ECPeriod { Title = "2026", StartDate = DateTime.UtcNow.AddDays(30) },
            Phase = ElectionPhase.Withdrawal,
            NominationOpensOn = DateTime.UtcNow.AddDays(-3),
            NominationClosesOn = DateTime.UtcNow.AddDays(-2),
            PollingOpensOn = DateTime.UtcNow.AddDays(1),
            PollingClosesOn = DateTime.UtcNow.AddDays(2),
        };
        var seat = new ElectionSeat { Election = election, Position = EcPositionIds.President };
        var nominations = candidates.Select(c => new Nomination
        {
            Election = election,
            ElectionSeat = seat,
            CandidateMemberId = c.Id,
            ProposerMemberId = proposer.Id,
            SeconderMemberId = seconder.Id,
            Statement = "Run",
            Status = NominationStatus.Accepted,
            SubmittedAt = DateTime.UtcNow,
        }).ToArray();
        _context.Elections.Add(election);
        _context.ElectionSeats.Add(seat);
        _context.Nominations.AddRange(nominations);
        await _context.SaveChangesAsync();
        return (election, nominations);
    }

    // 37.1p. A seat with one valid candidate is declared without a vote.
    private async Task<PollingElection> CreateUncontestedElectionAsync()
    {
        var poll = await CreatePollingElectionAsync(voters: 0, contestedPresident: false);
        _context.Nominations.Remove(poll.Nominations[2]);
        poll.Election.Phase = ElectionPhase.CandidateList;
        await _context.SaveChangesAsync();
        return poll;
    }

    private async Task CastSeatOneAsync(ElectionService service, PollingElection poll)
    {
        foreach (var voter in poll.Voters)
            (await service.CastBallotAsync(poll.Election.Id, voter.Id, new([new BallotSeatChoiceDto(poll.Seats[1].Id, [poll.Nominations[1].Id])]))).Success.Should().BeTrue();
    }

    [Test]
    [Category("FR-39")]
    public async Task Ballot_LeavesOutUnopposedSeat()
    {
        var poll = await CreatePollingElectionAsync(voters: 1, contestedPresident: false);
        var service = new ElectionService(_context);

        var ballot = await service.GetBallotAsync(poll.Election.Id, poll.Voters[0].Id);

        ballot!.Seats.Select(x => x.SeatId).Should().Equal(poll.Seats[1].Id);
        var withPresident = new CastBallotDto([
            new BallotSeatChoiceDto(poll.Seats[0].Id, [poll.Nominations[0].Id]),
            new BallotSeatChoiceDto(poll.Seats[1].Id, []),
        ]);
        (await service.CastBallotAsync(poll.Election.Id, poll.Voters[0].Id, withPresident)).Error.Should().Be("invalid-ballot");
        await CastSeatOneAsync(service, poll);
    }

    [Test]
    [Category("FR-39")]
    public async Task Count_UnopposedSeat_ElectedWithZeroVotes()
    {
        var poll = await CreatePollingElectionAsync(voters: Constants.Elections.MinimumBallotsToCount, contestedPresident: false);
        var service = new ElectionService(_context);
        await CastSeatOneAsync(service, poll);
        await CloseAndStartCountingAsync(service, poll.Election);

        var (results, error) = await service.CountAsync(poll.Election.Id, OfficerPrivateKey);

        error.Should().BeNull();
        var president = results!.Single(x => x.ElectionSeatId == poll.Seats[0].Id);
        president.VoteCount.Should().Be(0);
        president.IsElected.Should().BeTrue();
        president.IsUnopposed.Should().BeTrue();
        results!.Where(x => x.ElectionSeatId == poll.Seats[1].Id).Should().OnlyContain(x => !x.IsUnopposed);
    }

    [Test]
    [Category("FR-39")]
    public async Task DeclareUncontested_AssignsWinnersLikeDeclare()
    {
        var poll = await CreateUncontestedElectionAsync();
        var service = new ElectionService(_context);

        (await service.DeclareUncontestedAsync(poll.Election.Id)).Should().BeTrue();

        _context.Elections.AsNoTracking().Single(x => x.Id == poll.Election.Id).Phase.Should().Be(ElectionPhase.Declared);
        _context.ElectionResults.AsNoTracking().Where(x => x.ElectionId == poll.Election.Id).Should()
            .HaveCount(2).And.OnlyContain(x => x.IsElected && x.VoteCount == 0);
        _context.ECMembers.AsNoTracking().Where(x => x.ECPeriodId == poll.Election.ECPeriodId).Should().HaveCount(2);
    }

    [TestCase(NominationStatus.Rejected, true)]
    [TestCase(NominationStatus.Submitted, false)]
    [Category("FR-39")]
    public async Task DeclareUncontested_EverySeatVacant(NominationStatus status, bool declared)
    {
        var poll = await CreateUncontestedElectionAsync();
        foreach (var nomination in poll.Nominations.Take(2))
            nomination.Status = status;
        await _context.SaveChangesAsync();
        var service = new ElectionService(_context);

        (await service.SetPhaseAsync(poll.Election.Id, ElectionPhase.Campaign)).Should().BeFalse();
        (await service.DeclareUncontestedAsync(poll.Election.Id)).Should().Be(declared);

        _context.Elections.AsNoTracking().Single(x => x.Id == poll.Election.Id).Phase
            .Should().Be(declared ? ElectionPhase.Declared : ElectionPhase.CandidateList);
        _context.ElectionResults.Should().BeEmpty();
    }

    [Test]
    [Category("FR-39")]
    public async Task DeclareUncontested_ContestedSeat_Refused()
    {
        var poll = await CreatePollingElectionAsync(voters: 0, contestedPresident: false);
        poll.Election.Phase = ElectionPhase.CandidateList;
        await _context.SaveChangesAsync();
        var service = new ElectionService(_context);

        (await service.HasContestedSeatAsync(poll.Election.Id)).Should().BeTrue();
        (await service.DeclareUncontestedAsync(poll.Election.Id)).Should().BeFalse();

        _context.Elections.AsNoTracking().Single(x => x.Id == poll.Election.Id).Phase.Should().Be(ElectionPhase.CandidateList);
        _context.ElectionResults.Should().BeEmpty();
    }

    [Test]
    [Category("FR-39")]
    public async Task SetPhaseAsync_EverySeatUnopposed_CannotLeaveCandidateList()
    {
        var poll = await CreateUncontestedElectionAsync();

        (await new ElectionService(_context).SetPhaseAsync(poll.Election.Id, ElectionPhase.Campaign)).Should().BeFalse();

        _context.Elections.AsNoTracking().Single(x => x.Id == poll.Election.Id).Phase.Should().Be(ElectionPhase.CandidateList);
    }

    [TestCase(1)]
    [TestCase(-1)]
    [Category("FR-39")]
    public async Task DeclareUncontested_ReopenedSeatStillOpenOrUndecided_Refused(int hoursLeft)
    {
        var poll = await CreateUncontestedElectionAsync();
        poll.Seats[0].NominationsReopenedUntil = DateTime.UtcNow.AddHours(hoursLeft);
        if (hoursLeft < 0)
        {
            poll.Nominations[0].Status = NominationStatus.Submitted;
            poll.Nominations[0].SubmittedAt = DateTime.UtcNow.AddHours(-2);
        }
        await _context.SaveChangesAsync();
        var service = new ElectionService(_context);

        (await service.HasOpenNominationsAsync(poll.Election.Id)).Should().BeTrue();
        (await service.DeclareUncontestedAsync(poll.Election.Id)).Should().BeFalse();

        _context.ElectionResults.Should().BeEmpty();
    }

    [Test]
    [Category("FR-39")]
    public async Task PaperCount_AfterTheCount_Refused()
    {
        var poll = await CreatePollingElectionAsync(voters: Constants.Elections.MinimumBallotsToCount, contestedPresident: false);
        var service = new ElectionService(_context);
        await CastSeatOneAsync(service, poll);
        await CloseAndStartCountingAsync(service, poll.Election);
        (await service.CountAsync(poll.Election.Id, OfficerPrivateKey)).Error.Should().BeNull();

        var (ok, error) = await service.RecordPaperCountAsync(poll.Election.Id, 10, 4, 1, await ChiefAsync());

        ok.Should().BeFalse();
        error.Should().Be(Constants.Elections.Replies.AlreadyRecorded);
        _context.ElectionPaperCounts.Should().BeEmpty();
    }

    [Test]
    [Category("FR-39")]
    public async Task PublicResults_MarkUnopposed()
    {
        var poll = await CreateUncontestedElectionAsync();
        var service = new ElectionService(_context);
        await service.DeclareUncontestedAsync(poll.Election.Id);

        var results = await service.GetPublicResultsAsync(poll.Election.Id);

        results!.Seats.Should().HaveCount(2).And.OnlyContain(x => x.IsUnopposed && x.Abstentions == 0);
    }

    [TestCase(10, 8, 3)]
    [TestCase(-1, 0, 0)]
    [TestCase(10, -1, 0)]
    [TestCase(10, 0, -1)]
    [TestCase(10, int.MaxValue, int.MaxValue)]
    [Category("FR-39")]
    public async Task PaperCount_PartsAboveIssued_Refused(int issued, int unused, int spoiled)
    {
        var poll = await CreatePollingElectionAsync(voters: 0);

        var (ok, error) = await new ElectionService(_context).RecordPaperCountAsync(poll.Election.Id, issued, unused, spoiled, await ChiefAsync());

        ok.Should().BeFalse();
        error.Should().Be(Constants.Elections.Replies.Invalid);
        _context.ElectionPaperCounts.Should().BeEmpty();
    }

    [Test]
    [Category("FR-39")]
    public async Task PaperCount_ApprovedBySamePerson_Refused()
    {
        var poll = await CreatePollingElectionAsync(voters: 0);
        var service = new ElectionService(_context);
        var chief = await ChiefAsync();
        (await service.RecordPaperCountAsync(poll.Election.Id, 10, 4, 1, chief)).Success.Should().BeTrue();

        var (ok, error) = await service.ApprovePaperCountAsync(poll.Election.Id, new(10, 4, 1), chief);

        ok.Should().BeFalse();
        error.Should().Be(Constants.Elections.Replies.SamePerson);
        (await service.GetPaperCountAsync(poll.Election.Id))!.ApprovedAt.Should().BeNull();
    }

    [Test]
    [Category("FR-39")]
    public async Task PaperCount_ChangeAfterApproval_Refused()
    {
        var poll = await CreatePollingElectionAsync(voters: 0);
        var service = new ElectionService(_context);
        var chief = await ChiefAsync();
        var officer = await UserForMemberAsync("officer", (await CreateAndSaveTestMemberAsync("Officer", "officer@example.com", "01600000078", "6000000078")).Id);
        (await service.ApprovePaperCountAsync(poll.Election.Id, new(10, 4, 1), officer)).Error.Should().Be(Constants.Elections.Replies.NothingToApprove);
        (await service.RecordPaperCountAsync(poll.Election.Id, 10, 4, 1, chief)).Success.Should().BeTrue();
        // A new entry replaces one that nobody has approved yet.
        (await service.RecordPaperCountAsync(poll.Election.Id, 12, 4, 1, chief)).Success.Should().BeTrue();
        _context.ElectionPaperCounts.AsNoTracking().Should().ContainSingle().Which.Issued.Should().Be(12);
        (await service.ApprovePaperCountAsync(poll.Election.Id, new(12, 4, 1), officer)).Success.Should().BeTrue();

        var (ok, error) = await service.RecordPaperCountAsync(poll.Election.Id, 20, 4, 1, chief);

        ok.Should().BeFalse();
        error.Should().Be(Constants.Elections.Replies.AlreadyRecorded);
        (await service.ApprovePaperCountAsync(poll.Election.Id, new(12, 4, 1), officer)).Error.Should().Be(Constants.Elections.Replies.NothingToApprove);
        _context.ElectionAuditEntries.AsNoTracking().Select(x => x.Action).Should()
            .Contain([Constants.Elections.AuditActions.PaperCountRecorded, Constants.Elections.AuditActions.PaperCountApproved]);
    }

    [Test]
    [Category("FR-39")]
    public async Task PaperCount_ApproveReplacedFigures_Refused()
    {
        var poll = await CreatePollingElectionAsync(voters: 0);
        var service = new ElectionService(_context);
        var chief = await ChiefAsync();
        var officer = await UserForMemberAsync("officer", (await CreateAndSaveTestMemberAsync("Officer", "officer@example.com", "01600000078", "6000000078")).Id);
        await service.RecordPaperCountAsync(poll.Election.Id, 10, 4, 1, chief);
        await service.RecordPaperCountAsync(poll.Election.Id, 12, 4, 1, chief);

        var (ok, error) = await service.ApprovePaperCountAsync(poll.Election.Id, new(10, 4, 1), officer);

        ok.Should().BeFalse();
        error.Should().Be(Constants.Elections.Replies.PaperCountChanged);
        (await service.GetPaperCountAsync(poll.Election.Id))!.ApprovedAt.Should().BeNull();
    }

    [Test]
    [Category("FR-39")]
    public async Task PaperCount_ChangedByAnotherServer_ApprovalRefused()
    {
        var poll = await CreatePollingElectionAsync(voters: 0);
        var service = new ElectionService(_context);
        var chief = await ChiefAsync();
        var officer = await UserForMemberAsync("officer", (await CreateAndSaveTestMemberAsync("Officer", "officer@example.com", "01600000078", "6000000078")).Id);
        await service.RecordPaperCountAsync(poll.Election.Id, 10, 4, 1, chief);
        // This context still holds the row as first entered, as a slower server would.
        await _context.ElectionPaperCounts.SingleAsync();
        await _context.Database.ExecuteSqlRawAsync("UPDATE ElectionPaperCounts SET Issued = 12, EnteredAt = '2000-01-01 00:00:00'");

        var (ok, error) = await service.ApprovePaperCountAsync(poll.Election.Id, new(10, 4, 1), officer);

        ok.Should().BeFalse();
        error.Should().Be(Constants.Elections.Replies.PaperCountChanged);
        (await service.GetPaperCountAsync(poll.Election.Id))!.ApprovedAt.Should().BeNull();
        _context.ElectionAuditEntries.AsNoTracking().Should().NotContain(x => x.Action == Constants.Elections.AuditActions.PaperCountApproved);
    }

    [Test]
    [Category("FR-39")]
    public async Task Count_UnapprovedPaperCount_Refused()
    {
        var poll = await CreatePollingElectionAsync(voters: Constants.Elections.MinimumBallotsToCount);
        var service = new ElectionService(_context);
        await CastAllAsync(service, poll);
        var chief = await ChiefAsync();
        var officer = await UserForMemberAsync("officer", (await CreateAndSaveTestMemberAsync("Officer", "officer@example.com", "01600000078", "6000000078")).Id);
        await service.RecordPaperCountAsync(poll.Election.Id, 10, 4, 1, chief);
        await CloseAndStartCountingAsync(service, poll.Election);

        (await service.CountAsync(poll.Election.Id, OfficerPrivateKey)).Error.Should().Be(Constants.Elections.Replies.PaperCountUnapproved);
        _context.ElectionResults.Should().BeEmpty();

        await service.ApprovePaperCountAsync(poll.Election.Id, new(10, 4, 1), officer);
        (await service.CountAsync(poll.Election.Id, OfficerPrivateKey)).Error.Should().BeNull();
    }

    private sealed record PollingElection(Election Election, ElectionSeat[] Seats, Nomination[] Nominations, Member[] Voters)
    {
        // Every voter picks the President candidate. On the two-place seat, even voters pick
        // the second nomination and odd voters the third.
        public CastBallotDto BallotFor(int voter) => new([
            new BallotSeatChoiceDto(Seats[0].Id, [Nominations[0].Id]),
            new BallotSeatChoiceDto(Seats[1].Id, [Nominations[1 + voter % 2].Id]),
        ]);
    }

    // Seat 0 is President with one place and seat 1 has two places. Nominations 0 to 2 are the
    // President candidate and the two seat-1 candidates. A fourth, for President, keeps that seat
    // contested; without it the seat is unopposed and left off the paper.
    private async Task<PollingElection> CreatePollingElectionAsync(int voters, bool contestedPresident = true)
    {
        var members = new List<Member>();
        for (var i = 0; i < voters + 4; i++)
            members.Add(await CreateAndSaveTestMemberAsync($"Member {i}", $"member{i}@example.com", $"017{i:D8}", $"90{i:D8}"));
        var candidates = members.Take(4).ToArray();
        var electors = members.Skip(4).ToArray();

        var election = new Election
        {
            Title = "Election",
            ECPeriod = new ECPeriod { Title = "2026", StartDate = DateTime.UtcNow.AddDays(-1) },
            Phase = ElectionPhase.Polling,
            NominationOpensOn = DateTime.UtcNow.AddDays(-3),
            NominationClosesOn = DateTime.UtcNow.AddDays(-2),
            PollingOpensOn = DateTime.UtcNow.AddHours(-1),
            PollingClosesOn = DateTime.UtcNow.AddHours(1),
            BallotPublicKey = OfficerPublicKey,
            BallotKeyFingerprint = BallotSeal.Fingerprint(OfficerPublicKey),
        };
        var seats = new[]
        {
            new ElectionSeat { Election = election, Position = EcPositionIds.President },
            new ElectionSeat { Election = election, Position = EcPositionIds.Member1, SeatCount = 2 },
        };
        _context.Elections.Add(election);
        _context.ElectionSeats.AddRange(seats);
        // The committee position needs both seats too, or the declare cannot seat the second winner.
        (await _context.EcPositions.SingleAsync(x => x.Id == EcPositionIds.Member1)).SeatCount = 2;
        foreach (var m in members)
            _context.VoterRolls.Add(new VoterRoll { Election = election, MemberId = m.Id, IsEligible = true, FrozenAt = DateTime.UtcNow });

        var entries = new List<(ElectionSeat Seat, Member Candidate)> { (seats[0], candidates[0]), (seats[1], candidates[1]), (seats[1], candidates[2]) };
        if (contestedPresident)
            entries.Add((seats[0], candidates[3]));
        var nominations = entries.Select(x => new Nomination
        {
            Election = election,
            ElectionSeat = x.Seat,
            CandidateMemberId = x.Candidate.Id,
            ProposerMemberId = candidates.First(c => c != x.Candidate).Id,
            SeconderMemberId = candidates.Last(c => c != x.Candidate).Id,
            Statement = "Run",
            Status = NominationStatus.Accepted,
            SubmittedAt = DateTime.UtcNow,
        }).ToArray();
        _context.Nominations.AddRange(nominations);
        await _context.SaveChangesAsync();
        return new PollingElection(election, seats, nominations, electors);
    }

    // 37.12w. Polling opens from Campaign, once each candidate has a place on the ballot.
    private async Task<ElectionService> BackToCampaignAsync(PollingElection poll)
    {
        poll.Election.Phase = ElectionPhase.Campaign;
        _context.Elections.Single(x => x.Id == poll.Election.Id).Phase = ElectionPhase.Campaign;
        for (var i = 0; i < poll.Nominations.Length; i++)
        {
            poll.Nominations[i].BallotOrder = i + 1;
            var id = poll.Nominations[i].Id;
            _context.Nominations.Single(x => x.Id == id).BallotOrder = i + 1;
        }
        // Confirmed key copies, so a readiness test sees only the item it targets as unmet.
        if (!_context.ElectionKeyCopies.Any(x => x.ElectionId == poll.Election.Id))
        {
            await _context.SaveChangesAsync();
            var persona = new ElectionPersona { Name = "Holder " + Guid.NewGuid(), GroupName = "Officials", Description = "d", DeclarationText = "d", IsActive = true };
            _context.ElectionPersonas.Add(persona);
            await _context.SaveChangesAsync();
            for (var i = 0; i < new ElectionSettingsDto().KeyCopyCount; i++)
            {
                var user = new User { Username = "holder-" + Guid.NewGuid(), PasswordHash = "x" };
                _context.Users.Add(user);
                await _context.SaveChangesAsync();
                var appointment = new ElectionAppointment { ElectionId = poll.Election.Id, PersonaId = persona.Id, UserId = user.Id, DisplayName = "h", Email = "h@example.com", AppointedByUserId = user.Id, AppointedAt = DateTime.UtcNow, AcceptedAt = DateTime.UtcNow, DeclarationSignedAt = DateTime.UtcNow };
                _context.ElectionAppointments.Add(appointment);
                await _context.SaveChangesAsync();
                _context.ElectionKeyCopies.Add(new ElectionKeyCopy { ElectionId = poll.Election.Id, HolderAppointmentId = appointment.Id, RecordedAt = DateTime.UtcNow, ConfirmedAt = DateTime.UtcNow });
            }
        }
        await _context.SaveChangesAsync();
        return new ElectionService(_context);
    }

    private static async Task AttestAllAsync(ElectionService service, int electionId)
    {
        foreach (var key in Constants.Elections.Readiness.Attested)
            (await service.AttestReadinessAsync(electionId, 0, key)).Should().BeNull();
    }

    private async Task ClosePollingAsync(Election election)
    {
        election.PollingClosesOn = DateTime.UtcNow.AddMinutes(-1);
        await _context.SaveChangesAsync();
    }

    private async Task CloseAndStartCountingAsync(ElectionService service, Election election)
    {
        await ClosePollingAsync(election);
        (await service.SetPhaseAsync(election.Id, ElectionPhase.Counting)).Should().BeTrue();
    }

    private static async Task CastAllAsync(ElectionService service, PollingElection poll)
    {
        for (var i = 0; i < poll.Voters.Length; i++)
            (await service.CastBallotAsync(poll.Election.Id, poll.Voters[i].Id, poll.BallotFor(i))).Success.Should().BeTrue();
    }

    private async Task<int> ChiefAsync() => await UserForMemberAsync("chief", (await CreateAndSaveTestMemberAsync("Chief", "chief@example.com", "01600000077", "6000000077")).Id);

    [Test]
    [Category("FR-37.1p")]
    public async Task DecideNomination_AcceptWithoutConsent_Refused()
    {
        var (service, election, n, _) = await SubmittedNominationAsync();
        election.Phase = ElectionPhase.Scrutiny;
        await _context.SaveChangesAsync();

        var chief = await ChiefAsync();
        var act = () => service.DecideNominationAsync(n.Id, chief, new ScrutinyDto(true, null));

        (await act.Should().ThrowAsync<ElectionConflictException>()).WithMessage(Constants.Elections.Replies.ConsentMissing);
        _context.Nominations.Single().Status.Should().NotBe(NominationStatus.Accepted);
        _context.ScrutinyDecisions.Should().BeEmpty();
    }

    private void TickFoundingCheck(int nominationId, int userId, bool isChecked = true) =>
        _context.NominationScrutinyChecks.Add(new NominationScrutinyCheck
        {
            NominationId = nominationId,
            Item = ScrutinyCheckItem.FoundingMemberRequirement,
            IsChecked = isChecked,
            SetByUserId = userId,
            SetAt = DateTime.UtcNow,
        });

    [TestCase(EcPositionIds.President, MembershipType.Executive, null, false)]
    [TestCase(EcPositionIds.GeneralSecretary, MembershipType.General, false, false)]
    [TestCase(EcPositionIds.Treasurer, MembershipType.Executive, null, false)]
    [TestCase(EcPositionIds.President, MembershipType.Executive, true, true)]
    [TestCase(EcPositionIds.President, MembershipType.Founding, null, true)]
    [TestCase(EcPositionIds.VicePresident, MembershipType.Executive, null, true)]
    [Category("DC-10")]
    [Category("FR-34")]
    public async Task DecideNomination_ReservedSeat_NeedsAFoundingMemberOrATick(int position, MembershipType type, bool? tick, bool accepted)
    {
        var (service, election, n, m) = await SubmittedNominationAsync();
        election.Phase = ElectionPhase.Scrutiny;
        n.ConsentAt = DateTime.UtcNow;
        m[0].MembershipType = type;
        _context.ElectionSeats.Single().Position = position;
        var chief = await ChiefAsync();
        if (tick is { } value) TickFoundingCheck(n.Id, chief, value);
        await _context.SaveChangesAsync();

        var act = () => service.DecideNominationAsync(n.Id, chief, new ScrutinyDto(true, null));

        if (accepted) (await act()).Should().BeTrue();
        else (await act.Should().ThrowAsync<ElectionConflictException>()).WithMessage(Constants.Elections.Replies.FoundingCheckMissing);
        n.Status.Should().Be(accepted ? NominationStatus.Accepted : NominationStatus.Submitted);
    }

    [Test]
    [Category("FR-37.1p")]
    public async Task DecideNomination_RejectWithoutConsent_Allowed()
    {
        var (service, election, n, _) = await SubmittedNominationAsync();
        election.Phase = ElectionPhase.Scrutiny;
        await _context.SaveChangesAsync();

        (await service.DecideNominationAsync(n.Id, await ChiefAsync(), new ScrutinyDto(false, "Dues unpaid"))).Should().BeTrue();

        _context.Nominations.Single().Status.Should().Be(NominationStatus.Rejected);
    }

    [Test]
    [Category("FR-37.1p")]
    public async Task DecideNomination_FiledInReopenWindow_StillDecidableAfterItEnds()
    {
        var (service, election, n, _) = await SubmittedNominationAsync();
        election.Phase = ElectionPhase.CandidateList;
        var seat = _context.ElectionSeats.Single();
        n.SubmittedAt = DateTime.UtcNow.AddHours(-3);
        seat.NominationsReopenedUntil = DateTime.UtcNow.AddHours(-1);
        await _context.SaveChangesAsync();

        (await service.DecideNominationAsync(n.Id, await ChiefAsync(), new ScrutinyDto(false, "Dues unpaid"))).Should().BeTrue();
    }

    [Test]
    [Category("FR-37.1p")]
    public async Task DecideNomination_AlreadyRejected_NotDecidedAgainInReopenWindow()
    {
        var (service, election, n, _) = await SubmittedNominationAsync();
        election.Phase = ElectionPhase.CandidateList;
        n.Status = NominationStatus.Rejected;
        n.ConsentAt = DateTime.UtcNow.AddDays(-2);
        n.SubmittedAt = DateTime.UtcNow.AddDays(-5);
        _context.ElectionSeats.Single().NominationsReopenedUntil = DateTime.UtcNow.AddDays(1);
        await _context.SaveChangesAsync();

        (await service.DecideNominationAsync(n.Id, await ChiefAsync(), new ScrutinyDto(true, null))).Should().BeFalse();
    }

    [Test]
    [Category("FR-37.1p")]
    public async Task ReopenNominations_SeatWithNoValidCandidate_Opens()
    {
        var (election, seat, _) = await CreateNominationElectionAsync();
        election.Phase = ElectionPhase.Scrutiny;
        election.NominationReopenDays = 2;
        await _context.SaveChangesAsync();

        var (until, error) = await new ElectionService(_context, audit: new ElectionAuditWriter(_context)).ReopenNominationsAsync(election.Id, seat.Id, 1);

        error.Should().BeNull();
        until.Should().BeCloseTo(DateTime.UtcNow.AddDays(2), TimeSpan.FromMinutes(1));
        (await _context.ElectionSeats.AsNoTracking().SingleAsync()).NominationsReopenedUntil.Should().Be(until);
        (await _context.ElectionAuditEntries.AsNoTracking().Select(x => x.Action).ToListAsync()).Should().Contain(Constants.Elections.AuditActions.NominationsReopened);
    }

    [Test]
    [Category("FR-37.1p")]
    public async Task ReopenNominations_SeatWithCandidate_Refused()
    {
        var (election, nominations) = await CreateWithdrawalElectionAsync("Zara");
        election.Phase = ElectionPhase.Scrutiny;
        await _context.SaveChangesAsync();

        var (until, error) = await new ElectionService(_context, audit: new ElectionAuditWriter(_context)).ReopenNominationsAsync(election.Id, nominations[0].ElectionSeatId, 1);

        (until, error).Should().Be(((DateTime?)null, Constants.Elections.Replies.SeatHasCandidate));
    }

    [Test]
    [Category("FR-37.1p")]
    public async Task ReopenNominations_PastRollFreeze_Refused()
    {
        var (election, seat, _) = await CreateNominationElectionAsync();
        election.Phase = ElectionPhase.Scrutiny;
        election.NominationReopenDays = 5;
        election.PollingOpensOn = DateTime.UtcNow.AddDays(1);
        await _context.SaveChangesAsync();

        var (until, error) = await new ElectionService(_context, audit: new ElectionAuditWriter(_context)).ReopenNominationsAsync(election.Id, seat.Id, 1);

        (until, error).Should().Be(((DateTime?)null, Constants.Elections.Replies.ReopenTooLate));
        (await _context.ElectionSeats.AsNoTracking().SingleAsync()).NominationsReopenedUntil.Should().BeNull();
    }

    [Test]
    [Category("FR-37.1p")]
    public async Task SubmitNomination_ReopenedSeat_Accepted()
    {
        var (election, seat, m) = await CreateNominationElectionAsync();
        election.Phase = ElectionPhase.Scrutiny;
        election.NominationClosesOn = DateTime.UtcNow.AddDays(-1);
        seat.NominationsReopenedUntil = DateTime.UtcNow.AddDays(1);
        await _context.SaveChangesAsync();
        var service = new ElectionService(_context);

        var view = await service.SubmitNominationAsync(election.Id, Nominate(seat, m[0].Id, m[1].Id, m[2].Id));

        view.Should().NotBeNull();
        seat.NominationsReopenedUntil = DateTime.UtcNow.AddMinutes(-1);
        await _context.SaveChangesAsync();
        var act = () => service.SubmitNominationAsync(election.Id, Nominate(seat, m[0].Id, m[1].Id, m[2].Id));
        await act.Should().ThrowAsync<InvalidOperationException>().WithMessage("Nominations are closed.");
    }

    [Test]
    [Category("FR-37.1p")]
    public async Task Ballot_EmptySeatAtPolling_IsVacant()
    {
        var (election, _, m) = await CreateNominationElectionAsync();
        election.Phase = ElectionPhase.Polling;
        await _context.SaveChangesAsync();

        var ballot = await new ElectionService(_context).GetBallotAsync(election.Id, m[0].Id);

        ballot!.Seats.Should().BeEmpty();
        _context.ElectionResults.Should().BeEmpty();
    }

    [TestCase(0, "Because the roll was slow", Constants.Elections.Replies.ExtensionHoursInvalid)]
    [TestCase(25, "Because the roll was slow", Constants.Elections.Replies.ExtensionTooLong)]
    [TestCase(2, " ", Constants.Elections.Replies.ExtensionReasonRequired)]
    [Category("FR-39")]
    public async Task CheckPollingExtension_BadInput_Refused(int hours, string reason, string expected)
    {
        var poll = await CreatePollingElectionAsync(1);

        (await new ElectionService(_context).CheckPollingExtensionAsync(poll.Election.Id, hours, reason)).Should().Be(expected);
    }

    [Test]
    [Category("FR-39")]
    public async Task CheckPollingExtension_NotInPolling_Refused()
    {
        var poll = await CreatePollingElectionAsync(1);
        _context.Elections.Single(x => x.Id == poll.Election.Id).Phase = ElectionPhase.Campaign;
        await _context.SaveChangesAsync();

        (await new ElectionService(_context).CheckPollingExtensionAsync(poll.Election.Id, 2, "Slow roll")).Should().Be(Constants.Elections.Replies.WrongPhase);
    }

    [Test]
    [Category("FR-39")]
    public async Task CheckPollingExtension_AfterClose_Refused()
    {
        var poll = await CreatePollingElectionAsync(1);
        _context.Elections.Single(x => x.Id == poll.Election.Id).PollingClosesOn = DateTime.UtcNow.AddMinutes(-1);
        await _context.SaveChangesAsync();

        (await new ElectionService(_context).CheckPollingExtensionAsync(poll.Election.Id, 2, "Slow roll")).Should().Be(Constants.Elections.Replies.PollingClosed);
    }

    [Test]
    [Category("FR-39")]
    public async Task CheckPollingExtension_CountUsedUp_Refused()
    {
        var poll = await CreatePollingElectionAsync(1);
        var e = _context.Elections.Single(x => x.Id == poll.Election.Id);
        e.PollingExtensionCount = 2;
        await _context.SaveChangesAsync();

        (await new ElectionService(_context).CheckPollingExtensionAsync(poll.Election.Id, 2, "Slow roll")).Should().Be(Constants.Elections.Replies.ExtensionCountUsed);
    }

    [Test]
    [Category("FR-39")]
    public async Task ExtendPolling_MovesCloseCountsAndAuditsApproval()
    {
        var poll = await CreatePollingElectionAsync(1);
        var before = _context.Elections.Single(x => x.Id == poll.Election.Id).PollingClosesOn;

        var error = await new ElectionService(_context).ExtendPollingAsync(poll.Election.Id, 3, "Slow roll", 1);

        error.Should().BeNull();
        var e = _context.Elections.AsNoTracking().Single(x => x.Id == poll.Election.Id);
        e.PollingClosesOn.Should().Be(before.AddHours(3));
        e.PollingExtensionCount.Should().Be(1);
        _context.ElectionAuditEntries.Any(x => x.ElectionId == poll.Election.Id && x.Action == Constants.Elections.AuditActions.PollingExtensionApproved).Should().BeTrue();
    }

    [Test]
    [Category("FR-39")]
    public async Task ExtendPolling_SendsOneNoticePerEligibleVoter()
    {
        var poll = await CreatePollingElectionAsync(3);
        var notifications = new Mock<INotificationService>();
        var service = new ElectionService(_context, notifications: notifications.Object);

        (await service.ExtendPollingAsync(poll.Election.Id, 2, "Slow roll", 1)).Should().BeNull();
        notifications.Invocations.Should().BeEmpty();
        await service.NotifyPollingExtensionAsync(poll.Election.Id);

        var eligible = _context.VoterRolls.Count(x => x.ElectionId == poll.Election.Id && x.IsEligible);
        notifications.Verify(n => n.CreateNotificationAsync(It.IsAny<int>(), It.IsAny<string>(), It.IsAny<string>(), It.IsAny<NotificationType>(), It.IsAny<string?>(), It.IsAny<CancellationToken>()), Times.Exactly(eligible));
    }

    [Test]
    [Category("FR-39")]
    public async Task Vote_AfterOldCloseWithinExtension_Accepted()
    {
        var poll = await CreatePollingElectionAsync(1);
        var e = _context.Elections.Single(x => x.Id == poll.Election.Id);
        e.PollingClosesOn = DateTime.UtcNow.AddMinutes(-30);
        e.PollingExtensionCount = 1;
        await _context.SaveChangesAsync();
        var service = new ElectionService(_context);
        (await service.CastBallotAsync(poll.Election.Id, poll.Voters[0].Id, poll.BallotFor(0))).Success.Should().BeFalse();

        e.PollingClosesOn = DateTime.UtcNow.AddHours(1);
        await _context.SaveChangesAsync();

        (await service.CastBallotAsync(poll.Election.Id, poll.Voters[0].Id, poll.BallotFor(0))).Success.Should().BeTrue();
    }

    // 37.14f. A declared election with one row in every table the purge empties.
    private async Task<Election> SeedDeclaredElectionAsync(int yearsAgo)
    {
        var member = await CreateAndSaveTestMemberAsync(email: $"c{Guid.NewGuid():N}@example.com", phone: "017" + Random.Shared.Next(10_000_000, 99_999_999), nid: Random.Shared.NextInt64(1_000_000_000, 9_999_999_999).ToString());
        var user = await CreateAndSaveTestUserAsync(member.Id, $"u{Guid.NewGuid():N}");
        var declared = DateTime.UtcNow.AddYears(-yearsAgo).AddDays(-1);
        var period = new ECPeriod { Title = "old", StartDate = declared };
        _context.ECPeriods.Add(period);
        await _context.SaveChangesAsync();
        var election = new Election { Title = "Old election", ECPeriodId = period.Id, Phase = ElectionPhase.Archived, DeclaredOn = declared, NominationOpensOn = declared, NominationClosesOn = declared, PollingOpensOn = declared, PollingClosesOn = declared };
        _context.Elections.Add(election);
        await _context.SaveChangesAsync();
        var seat = new ElectionSeat { ElectionId = election.Id, Position = EcPositionIds.President };
        _context.ElectionSeats.Add(seat);
        await _context.SaveChangesAsync();
        var nomination = new Nomination { ElectionId = election.Id, ElectionSeatId = seat.Id, CandidateMemberId = member.Id, ProposerMemberId = member.Id, SeconderMemberId = member.Id, Statement = "s" };
        _context.Nominations.Add(nomination);
        await _context.SaveChangesAsync();

        var voted = new Ballot { Id = Guid.NewGuid(), ElectionId = election.Id };
        voted.Votes.Add(new BallotVote { Id = Guid.NewGuid(), ElectionSeatId = seat.Id, NominationId = nomination.Id });
        _context.Ballots.AddRange(voted, new Ballot { Id = Guid.NewGuid(), ElectionId = election.Id }, new Ballot { Id = Guid.NewGuid(), ElectionId = election.Id, IsSpoiled = true });
        _context.SeatVotes.Add(new SeatVote { ElectionId = election.Id, ElectionSeatId = seat.Id, MemberId = member.Id, VotedAt = declared });
        _context.PendingBallots.Add(new PendingBallot { Id = Guid.NewGuid(), ElectionId = election.Id, SealedChoices = "x" });
        _context.BallotReceipts.Add(new BallotReceipt { Id = Guid.NewGuid(), ElectionId = election.Id, TrackingCode = "code" });
        _context.ElectionApprovals.Add(new ElectionApproval { ElectionId = election.Id, Action = ElectionApprovalAction.Declare, RequestedByUserId = user.Id, RequestedAt = declared, ExpiresAt = declared });
        _context.ElectionAuditEntries.Add(new ElectionAuditEntry { ElectionId = election.Id, Seq = 1, At = declared, Action = "declared", PrevHash = Constants.Elections.AuditGenesisHash, Hash = "head" });
        _context.ElectionResults.Add(new ElectionResult { ElectionId = election.Id, ElectionSeatId = seat.Id, NominationId = nomination.Id, VoteCount = 1, IsElected = true });
        await _context.SaveChangesAsync();
        return election;
    }

    // The purge record points at two real users.
    private async Task<(int Asked, int Approved)> SeedPurgersAsync()
    {
        var ids = new List<int>();
        foreach (var n in new[] { 1, 2 })
        {
            var member = await CreateAndSaveTestMemberAsync(email: $"p{n}@example.com", phone: $"0180000000{n}", nid: $"555000000{n}");
            ids.Add((await CreateAndSaveTestUserAsync(member.Id, $"purger{n}")).Id);
        }
        return (ids[0], ids[1]);
    }

    [Test]
    [Category("FR-39")]
    public async Task PurgeCandidates_OnlyOlderThanTenYears()
    {
        var (asked, approved) = await SeedPurgersAsync();
        var old = await SeedDeclaredElectionAsync(11);
        await SeedDeclaredElectionAsync(9);
        var service = new ElectionService(_context);

        (await service.GetPurgeCandidatesAsync()).Should().ContainSingle(x => x.ElectionId == old.Id);

        (await service.PurgeBallotDataAsync(old.Id, asked, approved)).Should().BeNull();
        (await service.GetPurgeCandidatesAsync()).Should().BeEmpty();
    }

    [Test]
    [Category("FR-39")]
    public async Task Purge_UnderTenYears_Refused()
    {
        var (asked, approved) = await SeedPurgersAsync();
        var election = await SeedDeclaredElectionAsync(9);

        var error = await new ElectionService(_context).PurgeBallotDataAsync(election.Id, asked, approved);

        error.Should().Be(Constants.Elections.Replies.PurgeTooEarly);
        (await _context.Ballots.CountAsync()).Should().Be(3);
        (await _context.ElectionPurgeRecords.AnyAsync()).Should().BeFalse();
    }

    [Test]
    [Category("FR-39")]
    public async Task Purge_RemovesBallotDataKeepsResultAndRecord()
    {
        var (asked, approved) = await SeedPurgersAsync();
        var election = await SeedDeclaredElectionAsync(11);
        var other = await SeedDeclaredElectionAsync(11);
        var service = new ElectionService(_context);
        var before = await service.GetPublicResultsAsync(election.Id);

        (await service.PurgeBallotDataAsync(election.Id, asked, approved)).Should().BeNull();

        (await _context.BallotVotes.CountAsync()).Should().Be(1, "the other election keeps its vote");
        (await _context.Ballots.AnyAsync(x => x.ElectionId == election.Id)).Should().BeFalse();
        (await _context.SeatVotes.AnyAsync(x => x.ElectionId == election.Id)).Should().BeFalse();
        (await _context.PendingBallots.AnyAsync(x => x.ElectionId == election.Id)).Should().BeFalse();
        (await _context.BallotReceipts.AnyAsync(x => x.ElectionId == election.Id)).Should().BeFalse();
        (await _context.ElectionApprovals.AnyAsync(x => x.ElectionId == election.Id)).Should().BeFalse();
        (await _context.ElectionAuditEntries.AnyAsync(x => x.ElectionId == election.Id)).Should().BeFalse();
        (await _context.Ballots.CountAsync(x => x.ElectionId == other.Id)).Should().Be(3);

        (await _context.Elections.AnyAsync(x => x.Id == election.Id)).Should().BeTrue();
        (await _context.ElectionSeats.AnyAsync(x => x.ElectionId == election.Id)).Should().BeTrue();
        (await _context.Nominations.AnyAsync(x => x.ElectionId == election.Id)).Should().BeTrue();
        (await _context.ElectionResults.AnyAsync(x => x.ElectionId == election.Id)).Should().BeTrue();
        (await service.GetPublicResultsAsync(election.Id)).Should().BeEquivalentTo(before);

        var record = (await service.GetPurgeRecordAsync(election.Id))!;
        record.Title.Should().Be("Old election");
        record.DeclaredOn.Should().BeCloseTo(election.DeclaredOn!.Value, TimeSpan.FromSeconds(1));
        (record.RequestedByUserId, record.ApprovedByUserId).Should().Be((asked, approved));
        record.Summary.AuditChainHead.Should().Be("head");
        record.Summary.BallotsCast.Should().Be(3);
        record.Summary.RowsDeleted.Should().HaveCount(7).And.ContainKey("Ballots").WhoseValue.Should().Be(3);
    }

    [Test]
    [Category("FR-39")]
    public async Task Purge_Twice_Refused()
    {
        var (asked, approved) = await SeedPurgersAsync();
        var election = await SeedDeclaredElectionAsync(11);
        var service = new ElectionService(_context);
        await service.PurgeBallotDataAsync(election.Id, asked, approved);

        (await service.PurgeBallotDataAsync(election.Id, asked, approved)).Should().Be(Constants.Elections.Replies.AlreadyPurged);
        (await _context.ElectionPurgeRecords.CountAsync()).Should().Be(1);
    }

    [Test]
    [Category("FR-39")]
    public async Task Purge_RecordCannotBeSaved_NothingIsDeleted()
    {
        var election = await SeedDeclaredElectionAsync(11);

        // No such users, so saving the record fails after the deletes have run.
        var purge = () => new ElectionService(_context).PurgeBallotDataAsync(election.Id, 999_998, 999_999);

        await purge.Should().ThrowAsync<DbUpdateException>();
        (await _context.Ballots.CountAsync()).Should().Be(3);
        (await _context.ElectionAuditEntries.CountAsync()).Should().Be(1);
    }

    [Test]
    [Category("FR-39")]
    public async Task Purge_BoardKeepsTheAuditHead_AndTheKeyCannotBeRecordedDestroyed()
    {
        var (asked, approved) = await SeedPurgersAsync();
        var election = await SeedDeclaredElectionAsync(11);
        await _context.Elections.Where(x => x.Id == election.Id).ExecuteUpdateAsync(s => s.SetProperty(x => x.Phase, ElectionPhase.Declared));
        var service = new ElectionService(_context);
        await service.PurgeBallotDataAsync(election.Id, asked, approved);

        (await service.GetBoardAsync(election.Id))!.AuditHeadHash.Should().Be("head");
        (await service.RecordKeyDestroyedAsync(election.Id, asked)).Should().Be(Constants.Elections.Replies.AlreadyPurged);

        // A later entry links to the purged chain, and the check counts the purged entries too.
        var writer = new ElectionAuditWriter(_context);
        var before = (await writer.VerifyAsync(election.Id)).Entries;
        await writer.AppendAsync(election.Id, Constants.Elections.AuditActions.Declared, asked, null);
        await writer.SaveAsync();
        var entry = await _context.ElectionAuditEntries.AsNoTracking().SingleAsync(x => x.ElectionId == election.Id);
        (entry.PrevHash, entry.Seq).Should().Be(("head", before + 1));
        (await writer.VerifyAsync(election.Id)).Should().Be(new ElectionAuditVerifyDto(true, before + 1, null));
    }
}
