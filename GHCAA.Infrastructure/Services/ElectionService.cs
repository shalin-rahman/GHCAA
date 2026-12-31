using GHCAA.Application.DTOs;
using GHCAA.Application.Interfaces;
using GHCAA.Domain;
using GHCAA.Domain.Models;
using GHCAA.Infrastructure.Data;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;
using System.Data.Common;
using System.Security.Cryptography;
using System.Text.Json;
using static GHCAA.Domain.Constants;
using static GHCAA.Domain.Enums;

namespace GHCAA.Infrastructure.Services;

// orgConfig is optional so tests can build the service from a context alone. Without it the
// ballot order falls back to the CandidateOrder default, Random. Without fileStorage a nominee
// cannot upload a photo.
public sealed class ElectionService(ApplicationDbContext db, ILogger<ElectionService>? logger = null, IOrgConfigService? orgConfig = null, IElectionAuditWriter? audit = null, IFileStorageService? fileStorage = null, IElectionAccessService? access = null, INotificationService? notifications = null) : IElectionService
{
    private readonly IFileStorageService? _fileStorage = fileStorage;
    private readonly IElectionAccessService? _access = access;
    private readonly ApplicationDbContext _db = db;
    private readonly IElectionAuditWriter _audit = audit ?? new ElectionAuditWriter(db);
    private readonly ILogger<ElectionService>? _logger = logger;
    private readonly IOrgConfigService? _orgConfig = orgConfig;
    private readonly INotificationService? _notifications = notifications;

    public async Task<(ElectionSummaryDto? Election, string? Error)> CreateAsync(CreateElectionDto request, CancellationToken ct = default)
    {
        // A date the client left empty arrives as DateTime.MinValue, which would pass the order check.
        if (request.NominationOpensOn == default || request.NominationClosesOn == default
            || request.PollingOpensOn == default || request.PollingClosesOn == default)
            return (null, "dates-missing");

        // 37.14d. A limit above the OrgConfig default is refused. Null keeps the default.
        var defaults = _orgConfig == null ? new ElectionSettingsDto() : (await _orgConfig.GetConfigAsync()).Elections;
        if (ElectionLimitRules.Exceeded(defaults, request.MaxPollingExtensions, request.MaxExtensionHours, request.NominationReopenDays) != null)
            return (null, Elections.Replies.LimitAboveDefault);

        // Spec 023 D3. Scrutiny and the withdrawal deadline are optional, but when given they sit
        // between the close of nominations and the opening of polling.
        DateTime?[] steps = [request.NominationOpensOn, request.NominationClosesOn, request.ScrutinyOn, request.WithdrawalClosesOn, request.PollingOpensOn, request.PollingClosesOn];
        var given = steps.Where(x => x.HasValue).Select(x => AsUtc(x!.Value)).ToList();
        if (given.Zip(given.Skip(1)).Any(pair => pair.Second < pair.First)) return (null, "dates-out-of-order");

        // 37.1t. The winners are written into this period on Declare, so it has to be a real
        // period that starts once polling is over and has no committee in it yet. Dates are
        // compared by day because a period's start is stored as a date.
        // FR-047: a rehearsal skips the two checks that guard the real committee.
        var period = await _db.ECPeriods.AsNoTracking().FirstOrDefaultAsync(x => x.Id == request.ECPeriodId, ct);
        if (period == null) return (null, "no-period");
        if (!request.IsTest && period.StartDate.Date < AsUtc(request.PollingClosesOn).Date) return (null, "period-starts-early");
        if (!request.IsTest && await _db.ECMembers.AnyAsync(x => x.ECPeriodId == period.Id, ct)) return (null, "period-has-members");
        if (await _db.Elections.AnyAsync(x => x.ECPeriodId == period.Id && !x.IsTest && x.Phase != ElectionPhase.Archived, ct)) return (null, "period-in-use");

        var election = new Election
        {
            Title = request.Title,
            ECPeriodId = request.ECPeriodId,
            CreatedBy = request.CreatedBy,
            AnnouncedOn = DateTime.UtcNow,
            NominationOpensOn = AsUtc(request.NominationOpensOn),
            NominationClosesOn = AsUtc(request.NominationClosesOn),
            ScrutinyOn = request.ScrutinyOn is { } scrutinyOn ? AsUtc(scrutinyOn) : null,
            WithdrawalClosesOn = request.WithdrawalClosesOn is { } withdrawalClosesOn ? AsUtc(withdrawalClosesOn) : null,
            PollingOpensOn = AsUtc(request.PollingOpensOn),
            PollingClosesOn = AsUtc(request.PollingClosesOn),
            TieRule = request.TieRule,
            IsTest = request.IsTest,
            MaxPollingExtensions = request.MaxPollingExtensions,
            MaxExtensionHours = request.MaxExtensionHours,
            NominationReopenDays = request.NominationReopenDays
        };
        _db.Elections.Add(election);
        try
        {
            await _db.SaveChangesAsync(ct);
        }
        catch (DbUpdateException)
        {
            // Two creates raced past the check above and IX_Elections_ECPeriodId_Live stopped the second.
            _db.Entry(election).State = EntityState.Detached;
            if (!await _db.Elections.AnyAsync(x => x.ECPeriodId == period.Id && !x.IsTest && x.Phase != ElectionPhase.Archived, ct))
                throw;
            return (null, "period-in-use");
        }
        return (ToSummary(election, 0, 0), null);
    }

    public async Task<ElectionSummaryDto?> GetAsync(int id, CancellationToken ct = default)
    {
        var e = await _db.Elections.Include(x => x.VoterRoll).FirstOrDefaultAsync(x => x.Id == id, ct);
        return e == null ? null : ToSummary(e, e.VoterRoll.Count, e.VoterRoll.Count(x => x.IsEligible));
    }

    public async Task<ElectionSummaryDto?> GetCurrentAsync(CancellationToken ct = default)
    {
        var e = await _db.Elections
            .Include(x => x.VoterRoll)
            .Where(x => x.Phase != ElectionPhase.Announced && x.Phase != ElectionPhase.Declared && x.Phase != ElectionPhase.Archived)
            .Where(x => !x.IsTest)
            .OrderByDescending(x => x.AnnouncedOn)
            .FirstOrDefaultAsync(ct);
        return e == null ? null : ToSummary(e, e.VoterRoll.Count, e.VoterRoll.Count(x => x.IsEligible));
    }

    public async Task<ElectionSummaryDto?> GetLatestDeclaredAsync(CancellationToken ct = default)
    {
        var e = await _db.Elections
            .Include(x => x.VoterRoll)
            .Where(x => x.Phase == ElectionPhase.Declared || x.Phase == ElectionPhase.Archived)
            .Where(x => !x.IsTest)
            .OrderByDescending(x => x.DeclaredOn ?? x.AnnouncedOn)
            .FirstOrDefaultAsync(ct);
        return e == null ? null : ToSummary(e, e.VoterRoll.Count, e.VoterRoll.Count(x => x.IsEligible));
    }

    public async Task<int> AddSeatAsync(int id, ElectionSeatRequestDto request, CancellationToken ct = default)
    {
        var election = await _db.Elections.FindAsync([id], ct);
        if (election == null) throw new InvalidOperationException("Election was not found.");
        if (election.Phase != ElectionPhase.Announced) throw new InvalidOperationException("Seats cannot be changed after nominations open.");
        var problem = await CheckSeatAsync(id, request, ct);
        if (problem != null) throw new InvalidOperationException(problem);
        var seat = new ElectionSeat { ElectionId = id, Position = request.PositionId, SeatCount = request.SeatCount };
        _db.ElectionSeats.Add(seat);
        await _db.SaveChangesAsync(ct);
        return seat.Id;
    }

    // 95.2: an election cannot elect more people to a position than the committee has seats for,
    // or the governance page would hide the extra winners.
    public async Task<string?> CheckSeatAsync(int? electionId, ElectionSeatRequestDto request, CancellationToken ct = default)
    {
        var position = await _db.EcPositions.AsNoTracking().FirstOrDefaultAsync(p => p.Id == request.PositionId && p.IsActive, ct);
        if (position == null) return "That committee position does not exist or is retired.";
        if (request.SeatCount < 1 || request.SeatCount > position.SeatCount)
            return $"{position.Name} has {position.SeatCount} seat(s) on the committee, so the election can fill 1 to {position.SeatCount}.";
        if (electionId.HasValue && await _db.ElectionSeats.AnyAsync(s => s.ElectionId == electionId && s.Position == position.Id, ct))
            return $"{position.Name} is already on this election.";
        return null;
    }

    public async Task<bool> SetPhaseAsync(int id, ElectionPhase phase, CancellationToken ct = default)
    {
        var e = await _db.Elections.FindAsync([id], ct);
        if (e == null || phase == e.Phase || phase < e.Phase || phase > ElectionPhase.Archived || (int)phase > (int)e.Phase + 1) return false;
        if (phase == ElectionPhase.Polling && !(await ReadinessOfAsync(e, ct)).Ready) return false;
        if (phase == ElectionPhase.Counting && DateTime.UtcNow < e.PollingClosesOn) return false;
        // Spec 023 FR-008: only DeclareAsync may declare, so the ECMember rows are always written.
        if (phase == ElectionPhase.Declared) return false;
        // With every seat unopposed or vacant a ballot has nothing on it, and only the candidate list
        // can be declared without a poll, so the election must not move past it.
        if (phase == ElectionPhase.Campaign && !await HasContestedSeatAsync(id, ct)) return false;
        if (phase == ElectionPhase.CandidateList) await SetBallotOrderAsync(id, ct);
        var from = e.Phase;
        e.Phase = phase;
        await _audit.AppendAsync(id, Elections.AuditActions.PhaseChanged, null, new { from = from.ToString(), to = phase.ToString() }, ct);
        await _audit.SaveAsync(ct);
        return true;
    }

    public async Task<ElectionReadinessDto?> GetReadinessAsync(int id, CancellationToken ct = default)
    {
        var e = await _db.Elections.AsNoTracking().FirstOrDefaultAsync(x => x.Id == id, ct);
        return e == null ? null : await ReadinessOfAsync(e, ct);
    }

    // 37.12w. Regulations Article 11. Polling opens only from Campaign, which follows CandidateList,
    // where the ballot order is set. The key item needs a key (FR-001: no ballot may be cast before
    // there is a key to seal it under); the key-copies item needs every holder's confirmation.
    private async Task<ElectionReadinessDto> ReadinessOfAsync(Election e, CancellationToken ct)
    {
        var now = DateTime.UtcNow;
        var accepted = _db.Nominations.Where(x => x.ElectionId == e.Id && x.Status == NominationStatus.Accepted);
        var candidateList = e.Phase >= ElectionPhase.Campaign && await accepted.AnyAsync(ct)
            && !await accepted.AnyAsync(x => x.BallotOrder == null, ct);
        // An appointment still open must be accepted with its declaration signed, or be revoked.
        var appointmentsDone = !await _db.ElectionAppointments.AnyAsync(x => x.ElectionId == e.Id
            && x.RevokedAt == null && (x.ExpiresAt == null || x.ExpiresAt > now)
            && (x.AcceptedAt == null || x.DeclarationSignedAt == null), ct);
        // Polling may open early, so only the order and the closing date are checked.
        var window = e.PollingOpensOn < e.PollingClosesOn && e.PollingClosesOn > now;
        var attested = await AttestedConditionsAsync(e.Id, ct);
        var approvers = await ElectionAccessService.LiveApproverCountAsync(_db, e.Id, ct);
        // 37.14a. Counted only before polling; an election already past it keeps no copy rows to check.
        var copyCount = _orgConfig == null ? new ElectionSettingsDto().KeyCopyCount : Math.Max(1, (await _orgConfig.GetConfigAsync()).Elections.KeyCopyCount);
        // A copy counts only while its holder's appointment is live.
        var copies = await _db.ElectionKeyCopies.AsNoTracking().Where(x => x.ElectionId == e.Id)
            .Select(x => x.ConfirmedAt != null && _db.ElectionAppointments.Where(ElectionAppointment.LiveAt(now)).Any(a => a.Id == x.HolderAppointmentId)).ToListAsync(ct);
        var keyCopies = e.Phase >= ElectionPhase.Polling || (copies.Count == copyCount && copies.All(x => x));

        List<ElectionReadinessItemDto> items =
        [
            new(Elections.Readiness.RollFrozen, await _db.VoterRolls.AnyAsync(x => x.ElectionId == e.Id, ct)),
            new(Elections.Readiness.CandidateList, candidateList),
            new(Elections.Readiness.BallotKey, !string.IsNullOrEmpty(e.BallotPublicKey)),
            new(Elections.Readiness.KeyCopies, keyCopies),
            new(Elections.Readiness.Appointments, appointmentsDone),
            new(Elections.Readiness.PollingWindow, window),
            .. Elections.Readiness.Attested.Select(key => new ElectionReadinessItemDto(key, attested.Contains(key), Attestation: true)),
            new(Elections.Readiness.Approvers, approvers >= Elections.MinApproversBeforePolling, Advisory: true),
        ];
        return new ElectionReadinessDto(items.All(x => x.Met || x.Advisory), items);
    }

    private async Task<HashSet<string>> AttestedConditionsAsync(int id, CancellationToken ct)
    {
        var details = await _db.ElectionAuditEntries.AsNoTracking()
            .Where(x => x.ElectionId == id && x.Action == Elections.AuditActions.ReadinessAttested)
            .Select(x => x.DetailJson).ToListAsync(ct);
        var keys = new HashSet<string>(StringComparer.Ordinal);
        foreach (var json in details)
        {
            using var doc = JsonDocument.Parse(json);
            if (doc.RootElement.TryGetProperty("condition", out var condition) && condition.GetString() is { } key)
                keys.Add(key);
        }
        return keys;
    }

    public async Task<string?> AttestReadinessAsync(int id, int actorUserId, string condition, CancellationToken ct = default)
    {
        var e = await _db.Elections.AsNoTracking().Where(x => x.Id == id).Select(x => new { x.Phase }).FirstOrDefaultAsync(ct);
        if (e == null) return Elections.Replies.NotFound;
        if (!Elections.Readiness.Attested.Contains(condition)) return Elections.Replies.Invalid;
        if (e.Phase >= ElectionPhase.Polling) return Elections.Replies.WrongPhase;
        if ((await AttestedConditionsAsync(id, ct)).Contains(condition)) return Elections.Replies.AlreadyRecorded;
        await _audit.AppendAsync(id, Elections.AuditActions.ReadinessAttested, actorUserId, new { condition }, ct);
        await _audit.SaveAsync(ct);
        return null;
    }

    // Spec 023 FR-033 (37.12i). Only accepted, live appointments on public personas are listed.
    // An archived election keeps its roster: archiving revokes every appointment, so those ended
    // with the election still count. Anyone revoked for another reason stays off the board.
    // Turnout is shown once polling has closed, or during polling when the setting is on, and never
    // below the minimum ballot count, so a small turnout cannot point at known voters.
    public async Task<ElectionBoardDto?> GetBoardAsync(int id, CancellationToken ct = default)
    {
        var e = await _db.Elections.AsNoTracking().FirstOrDefaultAsync(x => x.Id == id, ct);
        if (e == null) return null;

        var now = DateTime.UtcNow;
        var archived = e.Phase == ElectionPhase.Archived;
        var rows = await _db.ElectionAppointments.AsNoTracking()
            .Where(a => a.AcceptedAt != null && a.DeclarationSignedAt != null)
            .Where(a => a.RevokedAt == null
                ? (a.ExpiresAt == null || a.ExpiresAt > now)
                : archived && a.RevokedReason == Elections.ElectionArchivedReason)
            .Where(a => a.ElectionId == id && a.Persona!.IsActive && a.Persona.ShowOnPublicBoard)
            .OrderBy(a => a.Persona!.SortOrder).ThenBy(a => a.Persona!.Id).ThenBy(a => a.AcceptedAt)
            .Select(a => new { Group = a.Persona!.GroupName, Persona = a.Persona.Name, a.DisplayName, AcceptedAt = a.AcceptedAt!.Value })
            .ToListAsync(ct);
        var groups = rows.GroupBy(r => r.Group)
            .Select(g => new ElectionBoardGroupDto(g.Key, g.Select(r => new ElectionBoardMemberDto(r.Persona, r.DisplayName, r.AcceptedAt)).ToArray()))
            .ToArray();

        ElectionBoardTurnoutDto? turnout = null;
        var showDuringPolling = _orgConfig != null && (await _orgConfig.GetConfigAsync()).Elections.ShowTurnoutDuringPolling;
        var turnoutOpen = e.Phase >= ElectionPhase.Counting || (e.Phase == ElectionPhase.Polling && showDuringPolling);
        if (turnoutOpen)
        {
            var size = await _db.VoterRolls.CountAsync(x => x.ElectionId == id && x.IsEligible, ct);
            var voted = await _db.VoterRolls.CountAsync(x => x.ElectionId == id && x.IsEligible && x.VotedAt != null, ct);
            if (voted >= Elections.MinimumBallotsToCount)
                turnout = new ElectionBoardTurnoutDto(voted, size);
        }

        // 37.12p. The head shown is the Declared row, not the newest row. Archiving adds a revoke row
        // per appointment, so a head noted on the day of the result would no longer match. The
        // check link still covers the rows after it. An election declared before the chain existed
        // has no Declared row and shows the newest one.
        string? head = null;
        if (e.Phase >= ElectionPhase.Declared)
        {
            var chain = _db.ElectionAuditEntries.AsNoTracking().Where(x => x.ElectionId == id);
            head = await chain.Where(x => x.Action == Elections.AuditActions.Declared)
                .OrderByDescending(x => x.Seq).Select(x => x.Hash).FirstOrDefaultAsync(ct)
                ?? await chain.OrderByDescending(x => x.Seq).Select(x => x.Hash).FirstOrDefaultAsync(ct);
            // A purge removes the chain. Its record keeps the last hash.
            if (await PurgeSummaryAsync(id, ct) is { } purged)
                head = purged.AuditChainHead;
        }

        return new ElectionBoardDto(e.Id, e.Title, e.Phase, e.IsTest, e.AnnouncedOn, e.NominationOpensOn, e.NominationClosesOn,
            e.ScrutinyOn, e.WithdrawalClosesOn, e.PollingOpensOn, e.PollingClosesOn, e.DeclaredOn, groups, turnout, e.BallotKeyFingerprint, head);
    }

    public Task<bool> IsTestAsync(int id, CancellationToken ct = default) =>
        _db.Elections.AsNoTracking().AnyAsync(x => x.Id == id && x.IsTest, ct);

    // Spec 023 FR-046 (37.13b). Saved in the same SaveChanges as the phase, so the order and the
    // phase change land together. Phases only move forward, so this runs once per election.
    // The order is recorded in the election's audit chain.
    private async Task SetBallotOrderAsync(int id, CancellationToken ct)
    {
        var order = _orgConfig == null ? ElectionCandidateOrder.Random : (await _orgConfig.GetConfigAsync()).Elections.CandidateOrder;
        var accepted = await (from n in _db.Nominations
                              join m in _db.Members on n.CandidateMemberId equals m.Id
                              where n.ElectionId == id && n.Status == NominationStatus.Accepted
                              select new { Nomination = n, m.FullName }).ToListAsync(ct);
        if (accepted.Count == 0 || accepted.Any(x => x.Nomination.BallotOrder != null)) return;

        var seats = new List<object>();
        foreach (var seat in accepted.GroupBy(x => x.Nomination.ElectionSeatId).OrderBy(g => g.Key))
        {
            var list = order == ElectionCandidateOrder.Alphabetical
                ? seat.OrderBy(x => x.FullName, StringComparer.OrdinalIgnoreCase).ThenBy(x => x.Nomination.Id).ToArray()
                : seat.ToArray();
            if (order != ElectionCandidateOrder.Alphabetical) RandomNumberGenerator.Shuffle(list.AsSpan());
            for (var i = 0; i < list.Length; i++) list[i].Nomination.BallotOrder = i + 1;
            seats.Add(new { seatId = seat.Key, nominationIds = list.Select(x => x.Nomination.Id).ToArray() });
        }
        await _audit.AppendAsync(id, Elections.AuditActions.CandidateOrderSet, null, new { order = order.ToString(), seats }, ct);
    }

    public async Task<(bool Success, string? Error, string? Fingerprint)> SetBallotKeyAsync(int id, string publicKeySpkiBase64, IReadOnlyList<int>? holderAppointmentIds = null, CancellationToken ct = default)
    {
        var e = await _db.Elections.FindAsync([id], ct);
        if (e == null) return (false, Elections.Replies.NotFound, null);
        // Once polling opens, ballots are sealed under the stored key, so it cannot change.
        if (e.Phase >= ElectionPhase.Polling) return (false, "phase-closed", null);
        var key = publicKeySpkiBase64?.Trim();
        var fingerprint = string.IsNullOrEmpty(key) ? null : BallotSeal.Fingerprint(key);
        if (fingerprint == null) return (false, "invalid-key", null);
        var holders = holderAppointmentIds ?? [];
        if (await CheckKeyHoldersAsync(id, holders, ct) is { } holderError) return (false, holderError, null);
        // The key and its audit row are saved together. The approval service already holds a
        // transaction when it calls this one, so that one is joined. Called alone, this opens its own.
        var ownsTransaction = _db.Database.CurrentTransaction == null;
        await using var transaction = ownsTransaction ? await _db.Database.BeginTransactionAsync(ct) : null;
        // The phase is checked again in the update itself, so a key cannot land after polling
        // opened between the read above and this write.
        var updated = await _db.Elections.Where(x => x.Id == id && x.Phase < ElectionPhase.Polling)
            .ExecuteUpdateAsync(s => s.SetProperty(x => x.BallotPublicKey, key).SetProperty(x => x.BallotKeyFingerprint, fingerprint), ct);
        _db.Entry(e).State = EntityState.Detached;
        if (updated != 1) return (false, "phase-closed", null);
        // A replaced key voids the old copies, so the holders start again.
        await _db.ElectionKeyCopies.Where(x => x.ElectionId == id).ExecuteDeleteAsync(ct);
        var recordedAt = DateTime.UtcNow;
        _db.ElectionKeyCopies.AddRange(holders.Select(h => new ElectionKeyCopy { ElectionId = id, HolderAppointmentId = h, RecordedAt = recordedAt }));
        await _audit.AppendAsync(id, Elections.AuditActions.BallotKeySet, null, new { fingerprint, holders }, ct);
        await _audit.SaveAsync(ct);
        if (transaction != null) await transaction.CommitAsync(ct);
        return (true, null, fingerprint);
    }

    // 37.14a. The count must match OrgConfig, each holder must hold a live accepted appointment in this
    // election, none may be a candidate, proposer or seconder, and nobody may appear twice.
    private async Task<string?> CheckKeyHoldersAsync(int electionId, IReadOnlyList<int> holders, CancellationToken ct)
    {
        var required = _orgConfig == null ? new ElectionSettingsDto().KeyCopyCount : Math.Max(1, (await _orgConfig.GetConfigAsync()).Elections.KeyCopyCount);
        if (holders.Count != required) return Elections.Replies.HolderCountWrong;
        if (holders.Distinct().Count() != holders.Count) return Elections.Replies.HolderDuplicate;
        var now = DateTime.UtcNow;
        var live = await _db.ElectionAppointments.AsNoTracking()
            .Where(x => x.ElectionId == electionId && holders.Contains(x.Id)).Where(ElectionAppointment.LiveAt(now))
            .Select(x => new { x.Id, x.MemberId, x.UserId }).ToListAsync(ct);
        if (live.Count != holders.Count) return Elections.Replies.HolderNotAppointed;
        // Two appointments of one person would give that person both copies.
        if (live.Select(x => x.UserId).Distinct().Count() != live.Count) return Elections.Replies.HolderDuplicate;
        var members = live.Where(x => x.MemberId != null).Select(x => x.MemberId!.Value).ToList();
        return await AnyTiedToNominationAsync(electionId, members, ct) ? Elections.Replies.HolderConflict : null;
    }

    private Task<bool> AnyTiedToNominationAsync(int electionId, List<int> memberIds, CancellationToken ct) =>
        _db.Nominations.AnyAsync(n => n.ElectionId == electionId
            && (memberIds.Contains(n.CandidateMemberId) || memberIds.Contains(n.ProposerMemberId) || memberIds.Contains(n.SeconderMemberId)), ct);

    public async Task<string?> ConfirmKeyCopyAsync(int id, int actorUserId, CancellationToken ct = default)
    {
        if (!await _db.Elections.AnyAsync(x => x.Id == id, ct)) return Elections.Replies.NotFound;
        var now = DateTime.UtcNow;
        var mine = await _db.ElectionKeyCopies
            .Where(x => x.ElectionId == id && _db.ElectionAppointments.Where(ElectionAppointment.LiveAt(now)).Any(a => a.Id == x.HolderAppointmentId && a.UserId == actorUserId))
            .OrderBy(x => x.Id).ToListAsync(ct);
        if (mine.Count == 0) return Elections.Replies.NotAHolder;
        var copy = mine.FirstOrDefault(x => x.ConfirmedAt == null);
        if (copy == null) return Elections.Replies.AlreadyRecorded;
        var memberId = await _db.ElectionAppointments.Where(a => a.Id == copy.HolderAppointmentId).Select(a => a.MemberId).FirstAsync(ct);
        if (memberId != null && await AnyTiedToNominationAsync(id, [memberId.Value], ct)) return Elections.Replies.HolderConflict;
        copy.ConfirmedAt = DateTime.UtcNow;
        await _audit.AppendAsync(id, Elections.AuditActions.KeyCopyConfirmed, actorUserId, new { appointmentId = copy.HolderAppointmentId }, ct);
        await _audit.SaveAsync(ct);
        return null;
    }

    public async Task<string?> CheckPollingExtensionAsync(int id, int hours, string? reason, CancellationToken ct = default)
    {
        var e = await _db.Elections.AsNoTracking().Where(x => x.Id == id)
            .Select(x => new { x.Phase, x.PollingClosesOn, x.PollingExtensionCount, x.MaxExtensionHours, x.MaxPollingExtensions }).FirstOrDefaultAsync(ct);
        return await CheckPollingExtensionAsync(e?.Phase, e?.PollingClosesOn, e?.PollingExtensionCount, e?.MaxExtensionHours, e?.MaxPollingExtensions, hours, reason);
    }

    private async Task<string?> CheckPollingExtensionAsync(ElectionPhase? phase, DateTime? closesOn, int? used, int? maxHours, int? maxCount, int hours, string? reason)
    {
        if (phase == null) return Elections.Replies.NotFound;
        if (phase != ElectionPhase.Polling) return Elections.Replies.WrongPhase;
        if (closesOn == null || DateTime.UtcNow > closesOn) return Elections.Replies.PollingClosed;
        if (string.IsNullOrWhiteSpace(reason)) return Elections.Replies.ExtensionReasonRequired;
        var defaults = _orgConfig == null ? new ElectionSettingsDto() : (await _orgConfig.GetConfigAsync()).Elections;
        if (used >= (maxCount ?? defaults.MaxPollingExtensions)) return Elections.Replies.ExtensionCountUsed;
        if (hours < 1) return Elections.Replies.ExtensionHoursInvalid;
        return hours > (maxHours ?? defaults.MaxExtensionHours) ? Elections.Replies.ExtensionTooLong : null;
    }

    public async Task<string?> ExtendPollingAsync(int id, int hours, string? reason, int actorUserId, CancellationToken ct = default)
    {
        var e = await _db.Elections.FirstOrDefaultAsync(x => x.Id == id, ct);
        var error = await CheckPollingExtensionAsync(e?.Phase, e?.PollingClosesOn, e?.PollingExtensionCount, e?.MaxExtensionHours, e?.MaxPollingExtensions, hours, reason);
        if (error != null) return error;
        var before = e!.PollingClosesOn;
        e.PollingClosesOn = before.AddHours(hours);
        e.PollingExtensionCount++;
        await _audit.AppendAsync(id, Elections.AuditActions.PollingExtensionApproved, actorUserId,
            new { hours, reason = reason!.Trim(), closesBefore = before, closesAfter = e.PollingClosesOn, extensionCount = e.PollingExtensionCount }, ct);
        await _audit.SaveAsync(ct);
        return null;
    }

    // Called after the approval commits. A failed notice is logged and never undoes the extension.
    public async Task NotifyPollingExtensionAsync(int id, CancellationToken ct = default)
    {
        if (_notifications == null) return;
        try
        {
            var e = await _db.Elections.AsNoTracking().FirstAsync(x => x.Id == id, ct);
            var voters = await _db.VoterRolls.AsNoTracking().Where(x => x.ElectionId == id && x.IsEligible).Select(x => x.MemberId).ToListAsync(ct);
            var message = $"Polling for {e.Title} now closes on {e.PollingClosesOn:dd-MM-yyyy HH:mm} UTC.";
            foreach (var memberId in voters)
                await _notifications.CreateNotificationAsync(memberId, "Polling extended", message, NotificationType.GeneralSystem, "/elections", ct);
        }
        catch (Exception ex)
        {
            _logger?.LogWarning(ex, "Election {ElectionId}: the polling extension notice failed.", id);
        }
    }

    public async Task<IReadOnlyList<ElectionKeyCopyDto>> GetKeyCopiesAsync(int id, int callerUserId, CancellationToken ct = default)
    {
        // Same live-appointment rule as confirming, so a row marked as the caller's can be confirmed.
        var now = DateTime.UtcNow;
        var mine = await _db.ElectionAppointments.Where(ElectionAppointment.LiveAt(now))
            .Where(a => a.ElectionId == id && a.UserId == callerUserId).Select(a => a.Id).ToListAsync(ct);
        return await _db.ElectionKeyCopies.AsNoTracking().Where(x => x.ElectionId == id).OrderBy(x => x.Id)
            .Select(x => new ElectionKeyCopyDto(x.HolderAppointmentId,
                _db.ElectionAppointments.Where(a => a.Id == x.HolderAppointmentId).Select(a => a.DisplayName).First(),
                x.RecordedAt, x.ConfirmedAt, x.DestroyedAt, mine.Contains(x.HolderAppointmentId))).ToListAsync(ct);
    }

    public async Task<int> FreezeVoterRollAsync(int id, CancellationToken ct = default)
    {
        var e = await _db.Elections.Include(x => x.VoterRoll).FirstOrDefaultAsync(x => x.Id == id, ct)
            ?? throw new InvalidOperationException("Election was not found.");
        if (e.Phase > ElectionPhase.Nomination) throw new InvalidOperationException("The voter roll cannot be frozen after the Nomination phase ends.");
        if (e.VoterRoll.Count != 0) return e.VoterRoll.Count;
        var now = DateTime.UtcNow;
        var members = await _db.Members
            .Where(MembershipRules.ActiveVotingMember)
            .ToListAsync(ct);
        var ids = members.Select(m => m.Id).ToHashSet();
        var unpaid = await _db.MembershipDues.Where(d => ids.Contains(d.MemberId)).Where(MembershipRules.OverdueAt(now))
            .Select(d => d.MemberId).Distinct().ToListAsync(ct);
        foreach (var m in members)
            e.VoterRoll.Add(new VoterRoll { MemberId = m.Id, IsEligible = !unpaid.Contains(m.Id), IneligibilityReason = unpaid.Contains(m.Id) ? "Membership dues are overdue." : null, FrozenAt = now });
        await _db.SaveChangesAsync(ct);
        return e.VoterRoll.Count;
    }

    public async Task<IReadOnlyList<VoterRollEntryDto>?> GetVoterRollAsync(int id, CancellationToken ct = default)
    {
        if (!await _db.Elections.AnyAsync(x => x.Id == id, ct)) return null;
        // A member archived after the freeze stays on the frozen roll, so the archive filter is off.
        return await _db.VoterRolls.IgnoreQueryFilters().AsNoTracking()
            .Where(v => v.ElectionId == id)
            .OrderBy(v => v.Member!.FullName).ThenBy(v => v.Id)
            .Select(v => new VoterRollEntryDto(v.Member!.MembershipNumber, v.Member.FullName, v.IsEligible, v.IneligibilityReason, v.FrozenAt))
            .ToListAsync(ct);
    }

    public async Task<(bool Success, string? Error, int Removed)> UnfreezeVoterRollAsync(int id, int userId, string reason, CancellationToken ct = default)
    {
        if (string.IsNullOrWhiteSpace(reason)) return (false, "reason-required", 0);
        var e = await _db.Elections.AsNoTracking().FirstOrDefaultAsync(x => x.Id == id, ct);
        if (e == null) return (false, "not-found", 0);
        if (e.Phase > ElectionPhase.Nomination) return (false, "phase-closed", 0);
        var cutoffDays = _orgConfig == null ? new ElectionSettingsDto().UnfreezeCutoffDaysBeforeNominationClose
            : (await _orgConfig.GetConfigAsync()).Elections.UnfreezeCutoffDaysBeforeNominationClose;
        if (DateTime.UtcNow > e.NominationClosesOn.AddDays(-cutoffDays)) return (false, "window-closed", 0);
        if (await _db.Nominations.AnyAsync(n => n.ElectionId == id, ct)) return (false, "has-nominations", 0);
        var ownsTransaction = _db.Database.CurrentTransaction == null;
        await using var transaction = ownsTransaction ? await _db.Database.BeginTransactionAsync(ct) : null;
        var removed = await _db.VoterRolls.Where(v => v.ElectionId == id).ExecuteDeleteAsync(ct);
        await _audit.AppendAsync(id, Elections.AuditActions.VoterRollUnfrozen, userId, new { reason = reason.Trim(), removed }, ct);
        await _audit.SaveAsync(ct);
        if (transaction != null) await transaction.CommitAsync(ct);
        return (true, null, removed);
    }

    public async Task<NominationViewDto> SubmitNominationAsync(int id, NominationDto request, CancellationToken ct = default)
    {
        var e = await _db.Elections.Include(x => x.VoterRoll).FirstOrDefaultAsync(x => x.Id == id, ct)
            ?? throw new InvalidOperationException("Election was not found.");
        var seat = await _db.ElectionSeats.AsNoTracking().FirstOrDefaultAsync(x => x.Id == request.ElectionSeatId && x.ElectionId == id, ct);
        var reopened = IsReopenedNow(seat, e.Phase);
        if (!reopened && (e.Phase != ElectionPhase.Nomination || DateTime.UtcNow > e.NominationClosesOn)) throw new InvalidOperationException("Nominations are closed.");
        if (seat == null) throw new InvalidOperationException("The election seat was not found.");
        var roll = e.VoterRoll.Where(x => x.IsEligible).Select(x => x.MemberId).ToHashSet();
        if (!roll.Contains(request.CandidateMemberId)) throw new InvalidOperationException("The candidate must be an eligible voter.");
        if (!roll.Contains(request.ProposerMemberId) || !roll.Contains(request.SeconderMemberId)) throw new InvalidOperationException("Proposer and seconder must be eligible voters.");
        if (request.CandidateMemberId == request.ProposerMemberId || request.CandidateMemberId == request.SeconderMemberId) throw new InvalidOperationException("Candidate cannot propose or second their own nomination.");
        // Spec 018: three different people. AddCandidateAsync already holds the staff path to this.
        if (request.ProposerMemberId == request.SeconderMemberId) throw new InvalidOperationException("The proposer and the seconder must be different members.");
        if (_access != null && await _access.HoldsAppointmentAsync(id, request.CandidateMemberId, ct))
            throw new ElectionConflictException(Elections.ConflictErrors.NomineeIsOfficial);
        var n = new Nomination { ElectionId = id, ElectionSeatId = request.ElectionSeatId, CandidateMemberId = request.CandidateMemberId, ProposerMemberId = request.ProposerMemberId, SeconderMemberId = request.SeconderMemberId, Statement = request.Statement, SubmittedAt = DateTime.UtcNow };
        _db.Nominations.Add(n);
        await _db.SaveChangesAsync(ct);
        return ToNomination(n);
    }

    public async Task<bool> DecideNominationAsync(int nominationId, int decidedByUserId, ScrutinyDto request, CancellationToken ct = default)
    {
        var n = await _db.Nominations.Include(x => x.Election).FirstOrDefaultAsync(x => x.Id == nominationId, ct);
        if (n == null || n.Status is NominationStatus.Withdrawn) return false;
        if (n.Election?.Phase != ElectionPhase.Scrutiny)
        {
            var seat = await _db.ElectionSeats.AsNoTracking().FirstOrDefaultAsync(x => x.Id == n.ElectionSeatId, ct);
            if (n.Status != NominationStatus.Submitted || !IsReopenedFiling(seat, n, n.Election?.Phase)) return false;
        }
        if (_access != null && await _access.CheckConflictAsync(n.ElectionId, decidedByUserId, nominationId, ct) is { } conflict)
            throw new ElectionConflictException(conflict);
        if (request.Accepted && n.ConsentAt == null)
            throw new ElectionConflictException(Elections.Replies.ConsentMissing);
        if (request.Accepted && await LacksFoundingCheckAsync(n, ct))
            throw new ElectionConflictException(Elections.Replies.FoundingCheckMissing);
        var reason = request.Reason?.Trim();
        // The candidate is told why they were turned down, so a rejection must carry a reason.
        if (!request.Accepted && string.IsNullOrEmpty(reason))
            throw new InvalidOperationException("Give a reason for rejecting the nomination.");
        n.Status = request.Accepted ? NominationStatus.Accepted : NominationStatus.Rejected;
        _db.ScrutinyDecisions.Add(new ScrutinyDecision { NominationId = nominationId, DecidedByUserId = decidedByUserId, Accepted = request.Accepted, Reason = string.IsNullOrEmpty(reason) ? null : reason, DecidedAt = DateTime.UtcNow });
        await _db.SaveChangesAsync(ct);
        return true;
    }

    // The constitution lets other members stand for a reserved seat when too few Founding Members
    // do, so an official's tick on the checklist settles it.
    private async Task<bool> LacksFoundingCheckAsync(Nomination n, CancellationToken ct) =>
        await _db.ElectionSeats.AnyAsync(x => x.Id == n.ElectionSeatId && EcPositionIds.ReservedForFounding.Contains(x.Position), ct)
        && await _db.Members.AnyAsync(x => x.Id == n.CandidateMemberId && x.MembershipType != MembershipType.Founding, ct)
        && !await _db.NominationScrutinyChecks.AnyAsync(x => x.NominationId == n.Id
            && x.Item == ScrutinyCheckItem.FoundingMemberRequirement && x.IsChecked, ct);

    // A reopened seat takes late nominations while the election is in a phase after the close.
    private static bool IsReopenedNow(ElectionSeat? seat, ElectionPhase? phase) =>
        seat?.NominationsReopenedUntil is { } until && until > DateTime.UtcNow &&
        phase is ElectionPhase.Scrutiny or ElectionPhase.Withdrawal or ElectionPhase.CandidateList;

    // A filing made inside the window stays decidable after the window ends.
    internal static bool IsReopenedFiling(ElectionSeat? seat, Nomination n, ElectionPhase? phase) =>
        seat?.NominationsReopenedUntil is { } until && n.SubmittedAt <= until &&
        phase is ElectionPhase.Scrutiny or ElectionPhase.Withdrawal or ElectionPhase.CandidateList;

    public async Task<(DateTime? Until, string? Error)> ReopenNominationsAsync(int electionId, int seatId, int actorUserId, CancellationToken ct = default)
    {
        var e = await _db.Elections.FirstOrDefaultAsync(x => x.Id == electionId, ct);
        var seat = await _db.ElectionSeats.FirstOrDefaultAsync(x => x.Id == seatId && x.ElectionId == electionId, ct);
        if (e == null || seat == null) return (null, Elections.Replies.NotFound);
        if (e.Phase is not (ElectionPhase.Scrutiny or ElectionPhase.Withdrawal or ElectionPhase.CandidateList))
            return (null, Elections.Replies.WrongPhase);
        if (await _db.Nominations.AnyAsync(x => x.ElectionSeatId == seatId && x.Status == NominationStatus.Accepted, ct))
            return (null, Elections.Replies.SeatHasCandidate);
        var days = e.NominationReopenDays
            ?? (_orgConfig == null ? new ElectionSettingsDto() : (await _orgConfig.GetConfigAsync()).Elections).NominationReopenDays;
        var until = DateTime.UtcNow.AddDays(days);
        // The roll has no freeze date of its own, so polling start is the limit.
        if (until > e.PollingOpensOn) return (null, Elections.Replies.ReopenTooLate);
        seat.NominationsReopenedUntil = until;
        await _audit.AppendAsync(electionId, Elections.AuditActions.NominationsReopened, actorUserId, new { seatId, until, days }, ct);
        await _audit.SaveAsync(ct);
        return (until, null);
    }

    public async Task<(NominationPhotoResultDto? Result, string? Error)> SetNominationPhotoAsync(int electionId, int nominationId, int memberId, UploadedFileDto file, CancellationToken ct = default)
    {
        var n = await _db.Nominations.Include(x => x.Election).FirstOrDefaultAsync(x => x.Id == nominationId && x.ElectionId == electionId, ct);
        if (n == null) return (null, "not-found");
        if (n.CandidateMemberId != memberId) return (null, "not-nominee");
        if (n.Election?.Phase != ElectionPhase.Nomination) return (null, "phase-closed");
        if (n.Status is NominationStatus.Rejected or NominationStatus.Withdrawn) return (null, "nomination-closed");
        if (_fileStorage == null) return (null, "no-storage");

        // The old file is kept: a path set before 37.16h could point at the member's profile photo.
        var path = await _fileStorage.SaveFileAsync(file.Content, file.FileName, memberId, FileUploadType.Photo, ct);
        n.PhotoPath = path;
        n.PhotoStatus = NominationPhotoStatus.Pending;
        n.PhotoApprovedByUserId = null;
        n.PhotoApprovedAt = null;
        try
        {
            await _db.SaveChangesAsync(ct);
        }
        catch (DbUpdateConcurrencyException)
        {
            _db.ChangeTracker.Clear();
            await _fileStorage.DeleteFileAsync(path, ct);
            return (null, "photo-changed");
        }
        return (new NominationPhotoResultDto(path, n.PhotoStatus), null);
    }

    public async Task<string?> DecideNominationPhotoAsync(int nominationId, bool approve, string reviewedPhotoPath, string? reason, int actorUserId, CancellationToken ct = default)
    {
        var n = await _db.Nominations.FirstOrDefaultAsync(x => x.Id == nominationId, ct);
        if (n == null) return "not-found";
        reason = reason?.Trim();
        if (!approve && string.IsNullOrEmpty(reason)) return "reason-required";
        if (n.PhotoStatus != NominationPhotoStatus.Pending) return "no-pending";
        if (!string.Equals(n.PhotoPath, reviewedPhotoPath, StringComparison.Ordinal)) return "photo-changed";
        n.PhotoStatus = approve ? NominationPhotoStatus.Approved : NominationPhotoStatus.Rejected;
        n.PhotoApprovedByUserId = actorUserId;
        n.PhotoApprovedAt = DateTime.UtcNow;
        await _audit.AppendAsync(n.ElectionId, approve ? Elections.AuditActions.NominationPhotoApproved : Elections.AuditActions.NominationPhotoRejected,
            actorUserId, new { nominationId, photoPath = n.PhotoPath, reason = string.IsNullOrEmpty(reason) ? null : reason }, ct);
        try
        {
            await _audit.SaveAsync(ct);
        }
        catch (DbUpdateConcurrencyException)
        {
            // PhotoPath and PhotoStatus are concurrency tokens: an upload or another decision won.
            _db.ChangeTracker.Clear();
            return "photo-changed";
        }
        return null;
    }

    public async Task<bool> WithdrawNominationAsync(int nominationId, int memberId, CancellationToken ct = default)
    {
        var n = await _db.Nominations.Include(x => x.Election).FirstOrDefaultAsync(x => x.Id == nominationId, ct);
        if (n == null || n.Status != NominationStatus.Accepted || n.Election?.Phase != ElectionPhase.Withdrawal ||
            n.CandidateMemberId != memberId) return false;
        n.Status = NominationStatus.Withdrawn; n.WithdrawnAt = DateTime.UtcNow;
        await _db.SaveChangesAsync(ct);
        return true;
    }

    public async Task<(bool Success, string? Error, string? TrackingCode)> CastBallotAsync(int id, int memberId, CastBallotDto request, CancellationToken ct = default)
    {
        var now = DateTime.UtcNow;
        // Spec 023 FR-004. The vote rows keep the date only, so they carry no order to match.
        var votedOn = now.Date;
        var e = await _db.Elections.Include(x => x.Seats).ThenInclude(s => s.EcPosition).FirstOrDefaultAsync(x => x.Id == id, ct);
        if (e == null || e.Phase != ElectionPhase.Polling || now < e.PollingOpensOn || now > e.PollingClosesOn || string.IsNullOrEmpty(e.BallotPublicKey)) return (false, "not-open", null);
        var voter = await _db.VoterRolls.SingleOrDefaultAsync(x => x.ElectionId == id && x.MemberId == memberId && x.IsEligible, ct);
        if (voter == null) return (false, "not-eligible", null);

        var accepted = await _db.Nominations.Where(x => x.ElectionId == id && x.Status == NominationStatus.Accepted)
            .Select(x => new { x.Id, x.ElectionSeatId }).ToListAsync(ct);
        if (!IsWholeBallotValid(e.Seats, accepted.Select(x => (x.Id, x.ElectionSeatId)), request)) return (false, "invalid-ballot", null);

        var trackingCode = NewTrackingCode();
        var choices = request.Seats.Select(x => new PendingChoice(x.ElectionSeatId, x.NominationIds.ToArray())).ToArray();
        var sealedChoices = BallotSeal.Seal(e.BallotPublicKey, JsonSerializer.Serialize(choices), e.Id, e.BallotSealVersion);

        // Item 84.53. Two votes cast at the same moment can make PostgreSQL drop one of them with
        // 40001. The whole transaction runs again, never one statement inside it, because the
        // execution strategy does not retry while a transaction is open. The reads sit inside the
        // try as well, since PostgreSQL can raise 40001 on a read, not only on a save.
        var voterId = voter.Id;
        for (var attempt = 1; ; attempt++)
        {
            await using var transaction = await _db.Database.BeginTransactionAsync(System.Data.IsolationLevel.Serializable, ct);
            try
            {
                // Read inside the transaction. A failed attempt clears the change tracker, so the
                // row read before it is no longer tracked.
                voter = await _db.VoterRolls.SingleAsync(x => x.Id == voterId, ct);
                if (voter.VotedAt != null || await _db.SeatVotes.AnyAsync(x => x.ElectionId == id && x.MemberId == memberId, ct))
                    return (false, "already-voted", null);
                // Read again inside the transaction, so a close that commits first makes this vote
                // fail instead of landing after the count, and a ballot is never kept under a key
                // the election no longer holds.
                if (!await _db.Elections.AnyAsync(x => x.Id == id && x.Phase == ElectionPhase.Polling && x.BallotKeyFingerprint == e.BallotKeyFingerprint, ct))
                    return (false, "not-open", null);

                foreach (var seat in e.Seats)
                    _db.SeatVotes.Add(new SeatVote { ElectionId = id, ElectionSeatId = seat.Id, MemberId = memberId, VotedAt = votedOn });
                voter.VotedAt = votedOn;
                _db.PendingBallots.Add(new PendingBallot { Id = Guid.NewGuid(), ElectionId = id, SealedChoices = sealedChoices });
                _db.BallotReceipts.Add(new BallotReceipt { Id = Guid.NewGuid(), ElectionId = id, TrackingCode = trackingCode });
                await _db.SaveChangesAsync(ct);
                await transaction.CommitAsync(ct);
                return (true, null, trackingCode);
            }
            catch (Exception ex) when (ex is DbUpdateException or DbException)
            {
                await RollbackQuietlyAsync(transaction);
                _db.ChangeTracker.Clear();
                if (DbErrors.IsSerializationFailure(ex) && attempt < Elections.CastAttempts)
                {
                    await Task.Delay(Random.Shared.Next(1, Elections.CastRetryMaxDelayMs * attempt), ct);
                    continue;
                }
                var voted = await _db.SeatVotes.AnyAsync(x => x.ElectionId == id && x.MemberId == memberId, ct);
                return (false, voted ? "already-voted" : "not-recorded", null);
            }
        }
    }

    public async Task<(IReadOnlyList<ElectionResultDto>? Results, string? Error)> CountAsync(int id, string? privateKeyPkcs8Base64, CancellationToken ct = default)
    {
        // Shares the paper count gate, so the figures cannot change between the approval check and the results.
        var gate = PaperCountLocks.GetOrAdd(id, _ => new SemaphoreSlim(1, 1));
        await gate.WaitAsync(ct);
        try
        {
            return await CountLockedAsync(id, privateKeyPkcs8Base64, ct);
        }
        finally
        {
            gate.Release();
        }
    }

    private async Task<(IReadOnlyList<ElectionResultDto>? Results, string? Error)> CountLockedAsync(int id, string? privateKeyPkcs8Base64, CancellationToken ct)
    {
        var e = await _db.Elections.AsNoTracking().FirstOrDefaultAsync(x => x.Id == id, ct);
        if (e == null || e.Phase != ElectionPhase.Counting) return (null, "not-counting");

        var stored = await StoredResultsAsync(id, ct);
        if (stored.Count != 0) return (stored, null);
        if (await _db.ElectionPaperCounts.AnyAsync(x => x.ElectionId == id && x.ApprovedAt == null, ct))
            return (null, Elections.Replies.PaperCountUnapproved);
        if (string.IsNullOrWhiteSpace(privateKeyPkcs8Base64) || e.BallotKeyFingerprint == null) return (null, "no-key");

        using var rsa = RSA.Create();
        byte[]? keyBytes = null;
        try
        {
            keyBytes = Convert.FromBase64String(privateKeyPkcs8Base64.Trim());
            rsa.ImportPkcs8PrivateKey(keyBytes, out _);
        }
        catch (Exception ex) when (ex is FormatException or CryptographicException)
        {
            return (null, "wrong-key");
        }
        finally
        {
            if (keyBytes != null) CryptographicOperations.ZeroMemory(keyBytes);
        }
        if (BallotSeal.PrivateKeyFingerprint(rsa) != e.BallotKeyFingerprint) return (null, "wrong-key");

        await using var transaction = await _db.Database.BeginTransactionAsync(System.Data.IsolationLevel.Serializable, ct);
        var pending = await _db.PendingBallots.Where(x => x.ElectionId == id).ToArrayAsync(ct);
        var alreadyMoved = await _db.Ballots.CountAsync(x => x.ElectionId == id, ct);
        var receipts = await _db.BallotReceipts.Where(x => x.ElectionId == id).ToArrayAsync(ct);
        var voted = await _db.VoterRolls.CountAsync(x => x.ElectionId == id && x.VotedAt != null, ct);
        var cast = pending.Length + alreadyMoved;
        // Spec 023 FR-003. Every voter marked as voted has one receipt and one ballot, or the
        // count stops before anything is written.
        if (cast != receipts.Length || cast != voted) return (null, "integrity");
        if (cast < Elections.MinimumBallotsToCount) return (null, "below-threshold");

        var opened = new List<PendingChoice[]>(pending.Length);
        try
        {
            foreach (var p in pending)
                opened.Add(JsonSerializer.Deserialize<PendingChoice[]>(BallotSeal.Open(rsa, p.SealedChoices, id, e.BallotSealVersion)) ?? []);
        }
        catch (Exception ex) when (ex is CryptographicException or JsonException or FormatException)
        {
            return (null, "unreadable");
        }

        // Spec 023 FR-001. One shuffle over the whole election, written in one transaction, so
        // every ballot row shares one transaction id and the stored order is random.
        var ballots = opened.ToArray();
        RandomNumberGenerator.Shuffle<PendingChoice[]>(ballots);
        foreach (var choices in ballots)
        {
            var ballot = new Ballot { Id = Guid.NewGuid(), ElectionId = id };
            foreach (var choice in choices)
                foreach (var nominationId in choice.N)
                    ballot.Votes.Add(new BallotVote { Id = Guid.NewGuid(), ElectionSeatId = choice.S, NominationId = nominationId });
            _db.Ballots.Add(ballot);
        }
        _db.PendingBallots.RemoveRange(pending);

        // The receipts were written in the voter's own transaction. Writing them again here
        // drops that link to the SeatVote rows.
        var codes = receipts.Select(x => x.TrackingCode).ToArray();
        RandomNumberGenerator.Shuffle<string>(codes);
        _db.BallotReceipts.RemoveRange(receipts);

        try
        {
            await _db.SaveChangesAsync(ct);
            _db.BallotReceipts.AddRange(codes.Select(c => new BallotReceipt { Id = Guid.NewGuid(), ElectionId = id, TrackingCode = c }));
            var results = await TallyAsync(id, ct);
            _db.ElectionResults.AddRange(results.Select(x => new ElectionResult { ElectionId = id, ElectionSeatId = x.ElectionSeatId, NominationId = x.NominationId, VoteCount = x.VoteCount, IsElected = x.IsElected, IsTie = x.IsTie }));
            // Inside the count transaction. A clash with a second count rolls this one back.
            await _audit.AppendAsync(id, Elections.AuditActions.Counted, null, new { ballots = codes.Length }, ct);
            await _db.SaveChangesAsync(ct);
            await transaction.CommitAsync(ct);
        }
        catch (Exception ex) when (ex is DbUpdateException or DbException)
        {
            // Two counts at once: the loser rolls back and returns what the winner stored.
            await RollbackQuietlyAsync(transaction);
            _db.ChangeTracker.Clear();
            var winner = await StoredResultsAsync(id, CancellationToken.None);
            return winner.Count != 0 ? (winner, null) : (null, "not-recorded");
        }

        await VacuumPendingBallotsAsync(id);
        return (await StoredResultsAsync(id, CancellationToken.None), null);
    }

    public async Task<bool> DeclareAsync(int id, CancellationToken ct = default)
    {
        var e = await _db.Elections.AsNoTracking().FirstOrDefaultAsync(x => x.Id == id, ct);
        if (e == null || e.Phase != ElectionPhase.Counting) return false;
        var results = await StoredResultsAsync(id, ct);
        if (results.Count == 0) return false;
        return await DeclareFromAsync(e, ElectionPhase.Counting, results, storeResults: false, ct);
    }

    public async Task<bool> DeclareUncontestedAsync(int id, CancellationToken ct = default)
    {
        var e = await _db.Elections.AsNoTracking().FirstOrDefaultAsync(x => x.Id == id, ct);
        if (e == null || e.Phase != ElectionPhase.CandidateList) return false;
        if (await HasOpenNominationsAsync(id, ct)) return false;
        var accepted = await AcceptedBySeatAsync(id, ct);
        // No accepted candidate at all is allowed: every seat stays vacant until a by-election.
        if (accepted.Any(x => x.Count() > 1) || !await _db.ElectionSeats.AnyAsync(x => x.ElectionId == id, ct)) return false;
        var results = accepted.OrderBy(x => x.Key)
            .Select(x => new ElectionResultDto(x.Key, x.Single(), 0, IsElected: true, IsTie: false, IsUnopposed: true)).ToList();
        return await DeclareFromAsync(e, ElectionPhase.CandidateList, results, storeResults: true, ct);
    }

    public async Task<bool> HasContestedSeatAsync(int id, CancellationToken ct = default) =>
        (await AcceptedBySeatAsync(id, ct)).Any(x => x.Count() > 1);

    // A seat still taking late filings, or a late filing not yet decided, can still become contested.
    public async Task<bool> HasOpenNominationsAsync(int id, CancellationToken ct = default)
    {
        var now = DateTime.UtcNow;
        return await _db.ElectionSeats.AnyAsync(x => x.ElectionId == id && x.NominationsReopenedUntil > now, ct)
            || await _db.Nominations.AnyAsync(x => x.ElectionId == id && x.Status == NominationStatus.Submitted
                && x.SubmittedAt <= x.ElectionSeat!.NominationsReopenedUntil, ct)
            // With nobody accepted, an undecided filing means scrutiny is not done, not that the seats are vacant.
            || !await _db.Nominations.AnyAsync(x => x.ElectionId == id && x.Status == NominationStatus.Accepted, ct)
                && await _db.Nominations.AnyAsync(x => x.ElectionId == id && x.Status == NominationStatus.Submitted, ct);
    }

    private async Task<ILookup<int, int>> AcceptedBySeatAsync(int electionId, CancellationToken ct) =>
        (await _db.Nominations.AsNoTracking().Where(x => x.ElectionId == electionId && x.Status == NominationStatus.Accepted)
            .Select(x => new { x.Id, x.ElectionSeatId }).ToListAsync(ct))
        .ToLookup(x => x.ElectionSeatId, x => x.Id);

    private async Task<bool> DeclareFromAsync(Election e, ElectionPhase from, IReadOnlyList<ElectionResultDto> results, bool storeResults, CancellationToken ct)
    {
        var id = e.Id;

        // The phase is claimed with a conditional update, so two declares at once cannot both
        // write the committee. The loser waits on the row, then finds the phase has moved on.
        // Leaving without a commit rolls the claim back. The approval service already holds a
        // transaction when it calls this, and EF refuses a nested one, so that one is joined
        // and its owner commits or rolls back.
        var ownsTransaction = _db.Database.CurrentTransaction == null;
        await using var transaction = ownsTransaction ? await _db.Database.BeginTransactionAsync(ct) : null;
        var declaredOn = DateTime.UtcNow;
        var claimed = await _db.Elections.Where(x => x.Id == id && x.Phase == from)
            .ExecuteUpdateAsync(s => s
                .SetProperty(x => x.Phase, ElectionPhase.Declared)
                .SetProperty(x => x.DeclaredOn, declaredOn), ct);
        if (claimed != 1) return false;

        // 37.1u. The winners take office when their period starts, not on the day of the result.
        // The outgoing committee stays current until an admin makes the new period active.
        // Members can be added to the period by hand while the election runs. The winners would
        // then sit beside them, so Declare refuses.
        // FR-047: a test election declares its result but puts nobody on the committee.
        if (!e.IsTest)
        {
            var period = await _db.ECPeriods.AsNoTracking().FirstOrDefaultAsync(x => x.Id == e.ECPeriodId, ct);
            if (period == null || await _db.ECMembers.AnyAsync(x => x.ECPeriodId == period.Id, ct)) return false;
            var periodStart = period.StartDate;
            var seatPositions = await _db.ElectionSeats.Where(x => x.ElectionId == id).ToDictionaryAsync(x => x.Id, x => x.Position, ct);
            var elected = results.Where(x => x.IsElected).ToList();
            var nominationIds = elected.Select(x => x.NominationId).ToList();
            var candidates = await _db.Nominations.Where(x => nominationIds.Contains(x.Id)).ToDictionaryAsync(x => x.Id, x => x.CandidateMemberId, ct);
            // 37.16g: winners go through the manual assignment checks. A refusal, such as a winner who
            // is no longer active, undoes the whole declare and the official sees why.
            int? seating = null;
            try
            {
                foreach (var r in elected)
                {
                    if (!candidates.TryGetValue(r.NominationId, out var memberId)) continue;
                    seating = memberId;
                    await EcMemberAssigner.AssignAsync(_db, e.ECPeriodId, memberId, seatPositions[r.ElectionSeatId], periodStart,
                        $"Elected: {e.Title}", ct, canReplaceHolder: false);
                }
            }
            catch (CommitteeRefusalException ex)
            {
                if (transaction != null) await RollbackQuietlyAsync(transaction);
                _db.ChangeTracker.Clear();
                var who = await _db.Members.AsNoTracking().Where(x => x.Id == seating).Select(x => x.FullName).FirstOrDefaultAsync(ct);
                throw new RequestConflictException($"Nothing was declared. {who ?? "A winner"} could not join the committee: {ex.Message} Fix that, then declare again.");
            }
        }
        // Nobody voted in an uncontested election, so its result rows are written here and not by the count.
        if (storeResults)
            _db.ElectionResults.AddRange(results.Select(r => new ElectionResult
            {
                ElectionId = id,
                ElectionSeatId = r.ElectionSeatId,
                NominationId = r.NominationId,
                IsElected = true,
            }));
        await SetAppointmentExpiryAsync(id, declaredOn, ct);
        await _audit.AppendAsync(id, Elections.AuditActions.Declared, null, new { elected = results.Count(x => x.IsElected) }, ct);
        try
        {
            // Inside the transaction the audit writer cannot retry a Seq clash, so a clash lands here.
            await _audit.SaveAsync(ct);
            if (transaction != null) await transaction.CommitAsync(ct);
        }
        catch (Exception ex) when (ownsTransaction && ex is (DbUpdateException or DbException))
        {
            await RollbackQuietlyAsync(transaction!);
            _db.ChangeTracker.Clear();
            return false;
        }
        return true;
    }

    // Queues callers within one process. Across processes the tokens on the row catch the clash.
    private static readonly System.Collections.Concurrent.ConcurrentDictionary<int, SemaphoreSlim> PaperCountLocks = new();

    public async Task<PaperCountDto?> GetPaperCountAsync(int id, CancellationToken ct = default) =>
        await _db.ElectionPaperCounts.AsNoTracking().Where(x => x.ElectionId == id).OrderByDescending(x => x.Id)
            .Select(x => new PaperCountDto(x.Issued, x.Unused, x.Spoiled, x.EnteredByUserId, x.EnteredAt, x.ApprovedByUserId, x.ApprovedAt))
            .FirstOrDefaultAsync(ct);

    public async Task<(bool Success, string? Error)> RecordPaperCountAsync(int electionId, int issued, int unused, int spoiled, int actorUserId, CancellationToken ct = default)
    {
        // Subtracting avoids the overflow that adding two large parts would give.
        if (issued < 0 || unused < 0 || spoiled < 0 || unused > issued || spoiled > issued - unused)
            return (false, Elections.Replies.Invalid);
        return await ChangePaperCountAsync(electionId, ct, async row =>
        {
            if (row?.ApprovedAt != null) return Elections.Replies.AlreadyRecorded;
            if (row == null) _db.ElectionPaperCounts.Add(row = new ElectionPaperCount { ElectionId = electionId });
            (row.Issued, row.Unused, row.Spoiled, row.EnteredByUserId, row.EnteredAt) = (issued, unused, spoiled, actorUserId, DateTime.UtcNow);
            await _audit.AppendAsync(electionId, Elections.AuditActions.PaperCountRecorded, actorUserId, new { issued, unused, spoiled }, ct);
            return null;
        });
    }

    public Task<(bool Success, string? Error)> ApprovePaperCountAsync(int electionId, SavePaperCountRequest seen, int actorUserId, CancellationToken ct = default) =>
        ChangePaperCountAsync(electionId, ct, async row =>
        {
            if (row == null || row.ApprovedAt != null) return Elections.Replies.NothingToApprove;
            if (row.EnteredByUserId == actorUserId) return Elections.Replies.SamePerson;
            // The entry may have been replaced since the approver read it.
            if ((row.Issued, row.Unused, row.Spoiled) != (seen.Issued, seen.Unused, seen.Spoiled)) return Elections.Replies.PaperCountChanged;
            (row.ApprovedByUserId, row.ApprovedAt) = (actorUserId, DateTime.UtcNow);
            await _audit.AppendAsync(electionId, Elections.AuditActions.PaperCountApproved, actorUserId, new { row.Issued, row.Unused, row.Spoiled }, ct);
            return null;
        });

    private async Task<(bool Success, string? Error)> ChangePaperCountAsync(int electionId, CancellationToken ct, Func<ElectionPaperCount?, Task<string?>> change)
    {
        var gate = PaperCountLocks.GetOrAdd(electionId, _ => new SemaphoreSlim(1, 1));
        await gate.WaitAsync(ct);
        try
        {
            var e = await _db.Elections.AsNoTracking().FirstOrDefaultAsync(x => x.Id == electionId, ct);
            if (e == null) return (false, Elections.Replies.NotFound);
            if (e.Phase is not (ElectionPhase.Polling or ElectionPhase.Counting)) return (false, Elections.Replies.WrongPhase);
            // Once the votes are counted the paper figures are fixed.
            if (await _db.ElectionResults.AnyAsync(x => x.ElectionId == electionId, ct)) return (false, Elections.Replies.AlreadyRecorded);
            var row = await _db.ElectionPaperCounts.Where(x => x.ElectionId == electionId).OrderByDescending(x => x.Id).FirstOrDefaultAsync(ct);
            var error = await change(row);
            if (error != null) return (false, error);
            await _audit.SaveAsync(ct);
            return (true, null);
        }
        catch (DbUpdateConcurrencyException)
        {
            _db.ChangeTracker.Clear();
            return (false, Elections.Replies.PaperCountChanged);
        }
        finally
        {
            gate.Release();
        }
    }

    // One caller at a time per election, so a double click cannot write the record twice.
    private static readonly System.Collections.Concurrent.ConcurrentDictionary<int, SemaphoreSlim> KeyDestroyedLocks = new();

    public async Task<string?> RecordKeyDestroyedAsync(int id, int actorUserId, CancellationToken ct = default)
    {
        var gate = KeyDestroyedLocks.GetOrAdd(id, _ => new SemaphoreSlim(1, 1));
        await gate.WaitAsync(ct);
        try
        {
            return await RecordKeyDestroyedLockedAsync(id, actorUserId, ct);
        }
        finally
        {
            gate.Release();
        }
    }

    private async Task<string?> RecordKeyDestroyedLockedAsync(int id, int actorUserId, CancellationToken ct)
    {
        var e = await _db.Elections.AsNoTracking().FirstOrDefaultAsync(x => x.Id == id, ct);
        if (e == null) return Elections.Replies.NotFound;
        if (e.Phase != ElectionPhase.Declared) return Elections.Replies.NotDeclared;
        // A purge removes the KeyDestroyed row, so the check below would let it be recorded again.
        if (await _db.ElectionPurgeRecords.AnyAsync(x => x.ElectionId == id, ct))
            return Elections.Replies.AlreadyPurged;
        // 37.14m. A recount needs the key, so it stays until the recount window has ended.
        if (e.RecountWindowEndsOn is not { } windowEnds || windowEnds > DateTime.UtcNow)
            return Elections.Replies.RecountWindowOpen;
        if (await _db.ElectionAuditEntries.AnyAsync(x => x.ElectionId == id && x.Action == Elections.AuditActions.KeyDestroyed, ct))
            return Elections.Replies.AlreadyRecorded;
        await _audit.AppendAsync(id, Elections.AuditActions.KeyDestroyed, actorUserId, new { fingerprint = e.BallotKeyFingerprint }, ct);
        var destroyedAt = DateTime.UtcNow;
        foreach (var copy in await _db.ElectionKeyCopies.Where(x => x.ElectionId == id).ToListAsync(ct))
            copy.DestroyedAt = destroyedAt;
        await _audit.SaveAsync(ct);
        return null;
    }

    // FR-032 (37.12g). Open appointments with no end date get one from the declare date. The access
    // service already refuses an expired row, so nothing has to run on that day. Saved with the phase.
    private async Task SetAppointmentExpiryAsync(int electionId, DateTime declaredOn, CancellationToken ct)
    {
        var days = _orgConfig == null ? new ElectionSettingsDto().AccessEndsDaysAfterDeclare : (await _orgConfig.GetConfigAsync()).Elections.AccessEndsDaysAfterDeclare;
        var ends = declaredOn.AddDays(days);
        var open = await _db.ElectionAppointments.Where(x => x.ElectionId == electionId && x.RevokedAt == null && x.ExpiresAt == null).ToListAsync(ct);
        foreach (var appointment in open)
            appointment.ExpiresAt = ends;
    }

    // Unopposed is not stored. It is a seat with one accepted nomination.
    private async Task<List<ElectionResultDto>> StoredResultsAsync(int id, CancellationToken ct)
    {
        var rows = await _db.ElectionResults.AsNoTracking().Where(x => x.ElectionId == id)
            .OrderBy(x => x.ElectionSeatId).ThenBy(x => x.NominationId)
            .Select(x => new ElectionResultDto(x.ElectionSeatId, x.NominationId, x.VoteCount, x.IsElected, x.IsTie, false)).ToListAsync(ct);
        var accepted = await AcceptedBySeatAsync(id, ct);
        return rows.Select(x => x with { IsUnopposed = accepted[x.ElectionSeatId].Count() == 1 }).ToList();
    }

    // Every accepted candidate gets a row, with zero when nobody chose them, so a stored result
    // always shows the count has run.
    private async Task<List<ElectionResultDto>> TallyAsync(int id, CancellationToken ct)
    {
        var counts = await _db.BallotVotes.Where(v => v.Ballot!.ElectionId == id && !v.Ballot.IsSpoiled)
            .GroupBy(v => v.NominationId).Select(g => new { NominationId = g.Key, Count = g.Count() })
            .ToDictionaryAsync(x => x.NominationId, x => x.Count, ct);
        var accepted = await _db.Nominations.Where(x => x.ElectionId == id && x.Status == NominationStatus.Accepted)
            .Select(x => new { x.Id, x.ElectionSeatId }).ToListAsync(ct);
        var places = await _db.ElectionSeats.Where(x => x.ElectionId == id).ToDictionaryAsync(x => x.Id, x => Math.Max(1, x.SeatCount), ct);
        return accepted.GroupBy(x => x.ElectionSeatId)
            .SelectMany(g => SeatResults(g.Key, places.GetValueOrDefault(g.Key, 1), g.Select(x => (x.Id, counts.GetValueOrDefault(x.Id)))))
            .OrderBy(x => x.ElectionSeatId).ThenBy(x => x.NominationId).ToList();
    }

    // The deleted pending and receipt rows stay in the table pages, with the voters' transaction
    // ids, until Postgres cleans them up. This asks for that now. It is best effort: a failure
    // here does not undo the count. Backups taken during polling are not touched (spec 023,
    // Known limits).
    private async Task VacuumPendingBallotsAsync(int id)
    {
        if (!_db.Database.IsNpgsql()) return;
        foreach (var sql in new[] { "VACUUM \"PendingBallots\"", "VACUUM \"BallotReceipts\"" })
        {
            try
            {
                await _db.Database.ExecuteSqlRawAsync(sql, CancellationToken.None);
            }
            catch (Exception ex)
            {
                _logger?.LogWarning(ex, "{Sql} after the count of election {ElectionId} failed.", sql, id);
            }
        }
    }

    // A seat with N places elects its top N. Candidates level on votes at the last place are a
    // tie, and none of them is elected until the election's tie rule settles it.
    private static IEnumerable<ElectionResultDto> SeatResults(int seatId, int places, IEnumerable<(int NominationId, int Count)> counts)
    {
        var ordered = counts.OrderByDescending(x => x.Count).ToList();
        if (ordered.Count <= places)
            return ordered.Select(x => new ElectionResultDto(seatId, x.NominationId, x.Count, true, false));

        var cutOff = ordered[places - 1].Count;
        var tie = ordered[places].Count == cutOff;
        return ordered.Select(x => new ElectionResultDto(seatId, x.NominationId, x.Count,
            tie ? x.Count > cutOff : x.Count >= cutOff, tie && x.Count == cutOff));
    }

    private static bool IsWholeBallotValid(IEnumerable<ElectionSeat> seats, IEnumerable<(int Id, int SeatId)> accepted, CastBallotDto request)
    {
        if (request?.Seats == null) return false;
        var places = seats.ToDictionary(x => x.Id, x => Math.Max(1, x.SeatCount));
        var acceptedBySeat = accepted.ToLookup(x => x.SeatId, x => x.Id);
        // Every seat with a choice to make must be on the ballot, even if left blank. A vacant or
        // unopposed seat never reaches the voter's screen.
        var contested = places.Keys.Where(x => acceptedBySeat[x].Count() > 1).ToList();
        if (contested.Count == 0 || contested.Any(x => !request.Seats.Any(s => s?.ElectionSeatId == x))) return false;
        var seen = new HashSet<int>();
        foreach (var entry in request.Seats)
        {
            if (entry?.NominationIds == null || !places.TryGetValue(entry.ElectionSeatId, out var seatCount) || !seen.Add(entry.ElectionSeatId)) return false;
            if (acceptedBySeat[entry.ElectionSeatId].Count() == 1) return false;
            if (entry.NominationIds.Count > seatCount || entry.NominationIds.Distinct().Count() != entry.NominationIds.Count) return false;
            if (entry.NominationIds.Any(n => !acceptedBySeat[entry.ElectionSeatId].Contains(n))) return false;
        }
        return true;
    }

    // A serializable transaction that failed at COMMIT is already finished, and rolling it back
    // again throws. Nothing was written either way.
    private static async Task RollbackQuietlyAsync(Microsoft.EntityFrameworkCore.Storage.IDbContextTransaction transaction)
    {
        try { await transaction.RollbackAsync(CancellationToken.None); }
        catch (InvalidOperationException) { }
    }

    // The web form sends a bare yyyy-MM-dd and mobile some dates with no offset. Those bind as
    // Unspecified, and ToUniversalTime would read them as server local time, so the stored date
    // would move by the server's offset. Same rule as the UTC converter in ApplicationDbContext.
    internal static DateTime AsUtc(DateTime value) =>
        value.Kind == DateTimeKind.Unspecified ? DateTime.SpecifyKind(value, DateTimeKind.Utc) : value.ToUniversalTime();

    private static string NewTrackingCode()
    {
        var length = Elections.TrackingCodeGroupLength;
        var raw = RandomNumberGenerator.GetString(Elections.TrackingCodeAlphabet, Elections.TrackingCodeGroups * length);
        return string.Join('-', Enumerable.Range(0, Elections.TrackingCodeGroups).Select(i => raw.Substring(i * length, length)));
    }

    // Short names keep the sealed choices small. S is the seat id and N the chosen nomination ids.
    private sealed record PendingChoice(int S, int[] N);

    public async Task<IReadOnlyList<NominationViewDto>> GetNominationsAsync(int id, CancellationToken ct = default) =>
        (await _db.Nominations.Where(x => x.ElectionId == id).OrderBy(x => x.ElectionSeatId).ToListAsync(ct)).Select(n => ToNomination(n)).ToList();

    public async Task<IReadOnlyList<NominationViewDto>> GetNominationsWithConsentAsync(int id, CancellationToken ct = default)
    {
        var rows = await (from n in _db.Nominations.AsNoTracking()
                          join m in _db.Members.AsNoTracking() on n.CandidateMemberId equals m.Id
                          where n.ElectionId == id
                          orderby n.ElectionSeatId, m.FullName
                          select new { Nomination = n, m.FullName }).ToListAsync(ct);
        var seats = await _db.ElectionSeats.AsNoTracking().Include(s => s.EcPosition)
            .Where(s => s.ElectionId == id).ToDictionaryAsync(s => s.Id, ct);
        return rows.Select(r => ToNomination(r.Nomination, withConsent: true) with
        {
            CandidateName = r.FullName,
            PositionTitle = seats.TryGetValue(r.Nomination.ElectionSeatId, out var seat) ? SeatTitle(seat) : null,
        }).ToList();
    }

    public async Task<BallotViewDto?> GetBallotAsync(int id, int memberId, CancellationToken ct = default)
    {
        var e = await _db.Elections.AsNoTracking().Include(x => x.Seats).ThenInclude(s => s.EcPosition).FirstOrDefaultAsync(x => x.Id == id, ct);
        if (e == null) return null;
        var hasVoted = await _db.SeatVotes.AnyAsync(x => x.ElectionId == id && x.MemberId == memberId, ct);
        var roll = await _db.VoterRolls.AsNoTracking().Where(x => x.ElectionId == id && x.MemberId == memberId)
            .Select(x => new { x.IsEligible, x.IneligibilityReason }).FirstOrDefaultAsync(ct);
        var rollFrozen = roll != null || await _db.VoterRolls.AnyAsync(x => x.ElectionId == id, ct);
        bool? isEligible = rollFrozen ? roll?.IsEligible == true : null;
        var reason = isEligible != false ? null
            : roll == null ? "You are not on the voter roll for this election."
            : roll.IneligibilityReason ?? "You are not eligible to vote in this election.";
        // 37.14b. The paper exists only from CandidateList through Polling. Outside that window
        // the member sees the phase and nothing else.
        if (e.Phase < ElectionPhase.CandidateList || e.Phase > ElectionPhase.Polling)
            return new BallotViewDto(e.Id, e.Title, e.Phase, hasVoted, e.BallotKeyFingerprint, [], isEligible, reason);
        var candidates = await (from n in _db.Nominations.AsNoTracking()
                                join m in _db.Members.AsNoTracking() on n.CandidateMemberId equals m.Id
                                where n.ElectionId == id && n.Status == NominationStatus.Accepted
                                select new { n.Id, n.ElectionSeatId, n.BallotOrder, m.FullName, Photo = n.PhotoStatus == NominationPhotoStatus.Approved ? n.PhotoPath : m.PhotoPath, n.Statement })
                               .ToListAsync(ct);
        // FR-046. Rows with no BallotOrder come from elections that reached CandidateList before
        // the order existed. They sort after any ordered row, by name.
        var bySeat = candidates.OrderBy(x => x.BallotOrder ?? int.MaxValue)
            .ThenBy(x => x.FullName, StringComparer.OrdinalIgnoreCase).ToLookup(x => x.ElectionSeatId);
        // A vacant or unopposed seat is not on the paper (see IsWholeBallotValid).
        var seats = e.Seats.Where(s => bySeat[s.Id].Count() > 1).OrderBy(s => s.EcPosition?.DisplayOrder ?? s.Position).ThenBy(s => s.Id)
            .Select(s => new BallotSeatViewDto(s.Id, SeatTitle(s), Math.Max(1, s.SeatCount),
                bySeat[s.Id].Select(c => new BallotCandidateDto(c.Id, c.FullName, c.Photo, c.Statement)).ToArray()))
            .ToArray();
        return new BallotViewDto(e.Id, e.Title, e.Phase, hasVoted, e.BallotKeyFingerprint, seats, isEligible, reason);
    }

    public async Task<IReadOnlyList<ElectionSeatViewDto>?> GetSeatsAsync(int id, CancellationToken ct = default)
    {
        var e = await _db.Elections.AsNoTracking().Include(x => x.Seats).ThenInclude(s => s.EcPosition).FirstOrDefaultAsync(x => x.Id == id, ct);
        if (e == null) return null;
        return e.Seats.OrderBy(s => s.EcPosition?.DisplayOrder ?? s.Position).ThenBy(s => s.Id)
            .Select(s => new ElectionSeatViewDto(s.Id, SeatTitle(s), Math.Max(1, s.SeatCount), s.NominationsReopenedUntil)).ToArray();
    }

    public async Task<IReadOnlyList<PublicCandidateSeatDto>?> GetPublicCandidateListAsync(int id, CancellationToken ct = default)
    {
        var e = await _db.Elections.AsNoTracking().Include(x => x.Seats).ThenInclude(s => s.EcPosition)
            .FirstOrDefaultAsync(x => x.Id == id, ct);
        if (e == null || e.IsTest || e.Phase < ElectionPhase.CandidateList) return null;

        var candidates = await (from n in _db.Nominations.AsNoTracking()
                                join m in _db.Members.AsNoTracking() on n.CandidateMemberId equals m.Id
                                where n.ElectionId == id && n.Status == NominationStatus.Accepted
                                select new { n.Id, n.ElectionSeatId, n.BallotOrder, m.FullName, Photo = n.PhotoStatus == NominationPhotoStatus.Approved ? n.PhotoPath : m.PhotoPath, n.Statement })
            .ToListAsync(ct);
        var bySeat = candidates.OrderBy(x => x.BallotOrder ?? int.MaxValue)
            .ThenBy(x => x.FullName, StringComparer.OrdinalIgnoreCase).ToLookup(x => x.ElectionSeatId);
        return e.Seats.Where(s => bySeat[s.Id].Any())
            .OrderBy(s => s.EcPosition?.DisplayOrder ?? s.Position).ThenBy(s => s.Id)
            .Select(s => new PublicCandidateSeatDto(s.Id, SeatTitle(s), Math.Max(1, s.SeatCount),
                bySeat[s.Id].Select(c => new BallotCandidateDto(c.Id, c.FullName, c.Photo, c.Statement)).ToArray()))
            .ToArray();
    }

    public async Task<IReadOnlyList<string>?> GetTrackingCodesAsync(int id, CancellationToken ct = default)
    {
        // During polling the receipt rows sit in the order voters cast them. The count rewrites
        // them in a random order, so the list is safe to show only after it has run.
        var e = await _db.Elections.AsNoTracking().FirstOrDefaultAsync(x => x.Id == id, ct);
        if (e == null || e.Phase < ElectionPhase.Counting) return null;
        if (!await _db.ElectionResults.AnyAsync(x => x.ElectionId == id, ct)) return null;
        return await _db.BallotReceipts.AsNoTracking().Where(x => x.ElectionId == id)
            .Select(x => x.TrackingCode).OrderBy(x => x).ToListAsync(ct);
    }

    // Spec 023 FR-049 (37.13c). Each seat's ballots are grouped by ballot and ordered by the smallest
    // BallotVote.Id in the group. The ids are random Guids, so the order is the same on every read
    // and unrelated between seats. Nothing is stored for it.
    public async Task<OpenedBallotsDto?> GetOpenedBallotsAsync(int id, CancellationToken ct = default)
    {
        var e = await _db.Elections.AsNoTracking().FirstOrDefaultAsync(x => x.Id == id, ct);
        if (e == null || (e.Phase != ElectionPhase.Declared && e.Phase != ElectionPhase.Archived)) return null;
        if (_orgConfig != null && !(await _orgConfig.GetConfigAsync()).Elections.PublishPerSeatBallots) return null;

        var votes = await _db.BallotVotes.AsNoTracking().Where(v => v.Ballot!.ElectionId == id && !v.Ballot.IsSpoiled)
            .Select(v => new { v.Id, v.BallotId, v.ElectionSeatId, v.NominationId }).ToListAsync(ct);
        var seats = votes.GroupBy(v => v.ElectionSeatId).OrderBy(g => g.Key).Select(seat => new OpenedSeatBallotsDto(
            seat.Key,
            seat.GroupBy(v => v.BallotId)
                .OrderBy(b => b.Min(v => v.Id))
                .Select(b => (IReadOnlyList<int>)b.Select(v => v.NominationId).OrderBy(n => n).ToArray())
                .ToArray())).ToArray();
        return new OpenedBallotsDto(id, seats);
    }

    public async Task<PublicElectionResultsDto?> GetPublicResultsAsync(int id, CancellationToken ct = default)
    {
        var e = await _db.Elections.AsNoTracking().Include(x => x.Seats).ThenInclude(s => s.EcPosition).FirstOrDefaultAsync(x => x.Id == id, ct);
        if (e == null || (e.Phase != ElectionPhase.Declared && e.Phase != ElectionPhase.Archived)) return null;

        var results = await StoredResultsAsync(id, ct);
        var names = await (from n in _db.Nominations.AsNoTracking()
                           join m in _db.Members.AsNoTracking() on n.CandidateMemberId equals m.Id
                           where n.ElectionId == id
                           select new { n.Id, m.FullName }).ToDictionaryAsync(x => x.Id, x => x.FullName, ct);
        var eligible = await _db.VoterRolls.CountAsync(x => x.ElectionId == id && x.IsEligible, ct);
        // After a purge the ballot rows are gone and the figures come from the purge record.
        var purged = await PurgeSummaryAsync(id, ct);
        var (cast, spoiled, ballotsPerSeat) = purged is null
            ? await BallotFiguresAsync(id, ct)
            : (purged.BallotsCast, purged.Spoiled, purged.BallotsPerSeat);
        var valid = cast - spoiled;

        var bySeat = results.ToLookup(x => x.ElectionSeatId);
        var seats = e.Seats.Where(s => bySeat[s.Id].Any()).OrderBy(s => s.EcPosition?.DisplayOrder ?? s.Position).ThenBy(s => s.Id)
            .Select(s => new PublicSeatResultDto(s.Id, SeatTitle(s), Math.Max(1, s.SeatCount),
                bySeat[s.Id].First().IsUnopposed ? 0 : valid - ballotsPerSeat.GetValueOrDefault(s.Id),
                bySeat[s.Id].OrderByDescending(r => r.VoteCount).ThenBy(r => names.GetValueOrDefault(r.NominationId))
                    .Select(r => new PublicCandidateResultDto(r.NominationId, names.GetValueOrDefault(r.NominationId) ?? string.Empty, r.VoteCount, r.IsElected, r.IsTie))
                    .ToArray(),
                bySeat[s.Id].First().IsUnopposed))
            .ToArray();
        return new PublicElectionResultsDto(e.Id, e.Title, e.Phase, e.DeclaredOn, eligible, cast, spoiled, seats);
    }

    private async Task<(int Cast, int Spoiled, Dictionary<int, int> BallotsPerSeat)> BallotFiguresAsync(int id, CancellationToken ct)
    {
        var cast = await _db.Ballots.CountAsync(x => x.ElectionId == id, ct);
        var spoiled = await _db.Ballots.CountAsync(x => x.ElectionId == id && x.IsSpoiled, ct);
        // A ballot that named nobody for a seat has no vote row for it.
        var ballotsPerSeat = (await _db.BallotVotes.Where(v => v.Ballot!.ElectionId == id && !v.Ballot.IsSpoiled)
                .Select(v => new { v.ElectionSeatId, v.BallotId }).Distinct().ToListAsync(ct))
            .GroupBy(x => x.ElectionSeatId).ToDictionary(g => g.Key, g => g.Count());
        return (cast, spoiled, ballotsPerSeat);
    }

    private static DateTime PurgeCutoff() => DateTime.UtcNow.AddYears(-Retention.ElectionBallotYears);

    public async Task<IReadOnlyList<ElectionPurgeCandidateDto>> GetPurgeCandidatesAsync(CancellationToken ct = default)
    {
        var cutoff = PurgeCutoff();
        return await _db.Elections.AsNoTracking()
            .Where(e => e.DeclaredOn < cutoff && !_db.ElectionPurgeRecords.Any(p => p.ElectionId == e.Id))
            .OrderBy(e => e.DeclaredOn)
            .Select(e => new ElectionPurgeCandidateDto(e.Id, e.Title, e.DeclaredOn!.Value))
            .ToListAsync(ct);
    }

    public async Task<string?> CheckPurgeAsync(int id, CancellationToken ct = default)
    {
        var election = await _db.Elections.AsNoTracking().Where(x => x.Id == id).Select(x => new { x.DeclaredOn }).FirstOrDefaultAsync(ct);
        if (election is null) return Elections.Replies.NotFound;
        if (await _db.ElectionPurgeRecords.AnyAsync(x => x.ElectionId == id, ct)) return Elections.Replies.AlreadyPurged;
        return election.DeclaredOn is { } declaredOn && declaredOn < PurgeCutoff() ? null : Elections.Replies.PurgeTooEarly;
    }

    public async Task<string?> PurgeBallotDataAsync(int id, int requestedByUserId, int approvedByUserId, CancellationToken ct = default)
    {
        if (await CheckPurgeAsync(id, ct) is { } refused) return refused;

        var ownsTransaction = _db.Database.CurrentTransaction == null;
        await using var transaction = ownsTransaction ? await _db.Database.BeginTransactionAsync(ct) : null;

        var election = await _db.Elections.AsNoTracking().FirstAsync(x => x.Id == id, ct);
        // Everything the record keeps is read before the first delete.
        var (cast, spoiled, ballotsPerSeat) = await BallotFiguresAsync(id, ct);
        var head = await _db.ElectionAuditEntries.Where(x => x.ElectionId == id)
            .OrderByDescending(x => x.Seq).Select(x => x.Hash).FirstOrDefaultAsync(ct) ?? Elections.AuditGenesisHash;

        // Children first, because of the foreign keys.
        var deleted = new Dictionary<string, int>
        {
            [nameof(_db.BallotVotes)] = await _db.BallotVotes.IgnoreQueryFilters().Where(v => v.Ballot!.ElectionId == id).ExecuteDeleteAsync(ct),
            [nameof(_db.SeatVotes)] = await _db.SeatVotes.IgnoreQueryFilters().Where(x => x.ElectionId == id).ExecuteDeleteAsync(ct),
            [nameof(_db.Ballots)] = await _db.Ballots.IgnoreQueryFilters().Where(x => x.ElectionId == id).ExecuteDeleteAsync(ct),
            [nameof(_db.PendingBallots)] = await _db.PendingBallots.IgnoreQueryFilters().Where(x => x.ElectionId == id).ExecuteDeleteAsync(ct),
            [nameof(_db.BallotReceipts)] = await _db.BallotReceipts.IgnoreQueryFilters().Where(x => x.ElectionId == id).ExecuteDeleteAsync(ct),
            [nameof(_db.ElectionApprovals)] = await _db.ElectionApprovals.IgnoreQueryFilters().Where(x => x.ElectionId == id).ExecuteDeleteAsync(ct),
            [nameof(_db.ElectionAuditEntries)] = await _db.ElectionAuditEntries.IgnoreQueryFilters().Where(x => x.ElectionId == id).ExecuteDeleteAsync(ct),
        };

        _db.ElectionPurgeRecords.Add(new ElectionPurgeRecord
        {
            ElectionId = id,
            Title = election.Title,
            DeclaredOn = election.DeclaredOn,
            RequestedByUserId = requestedByUserId,
            ApprovedByUserId = approvedByUserId,
            PurgedAt = DateTime.UtcNow,
            SummaryJson = JsonSerializer.Serialize(new ElectionPurgeSummary(cast, spoiled, ballotsPerSeat, deleted, head))
        });
        await _db.SaveChangesAsync(ct);
        if (transaction != null) await transaction.CommitAsync(ct);
        _logger?.LogInformation("Election {ElectionId}: ballot data purged, asked by user {RequestedBy} and approved by user {ApprovedBy}.", id, requestedByUserId, approvedByUserId);
        return null;
    }

    public async Task<ElectionPurgeRecordDto?> GetPurgeRecordAsync(int id, CancellationToken ct = default)
    {
        var record = await _db.ElectionPurgeRecords.AsNoTracking().FirstOrDefaultAsync(x => x.ElectionId == id, ct);
        if (record is null) return null;
        var names = await _db.Users.IgnoreQueryFilters()
            .Where(u => u.Id == record.RequestedByUserId || u.Id == record.ApprovedByUserId)
            .ToDictionaryAsync(u => u.Id, u => u.Username, ct);
        return new ElectionPurgeRecordDto(id, record.Title, record.DeclaredOn,
            record.RequestedByUserId, names.GetValueOrDefault(record.RequestedByUserId) ?? string.Empty,
            record.ApprovedByUserId, names.GetValueOrDefault(record.ApprovedByUserId) ?? string.Empty,
            record.PurgedAt, JsonSerializer.Deserialize<ElectionPurgeSummary>(record.SummaryJson)!);
    }

    private async Task<ElectionPurgeSummary?> PurgeSummaryAsync(int id, CancellationToken ct)
    {
        var json = await _db.ElectionPurgeRecords.AsNoTracking().Where(x => x.ElectionId == id)
            .Select(x => x.SummaryJson).FirstOrDefaultAsync(ct);
        return json is null ? null : JsonSerializer.Deserialize<ElectionPurgeSummary>(json);
    }

    public async Task<IReadOnlyList<AdminElectionDto>> ListAdminElectionsAsync(CancellationToken ct = default)
    {
        var elections = await _db.Elections.AsNoTracking()
            .Include(x => x.Seats).ThenInclude(s => s.EcPosition)
            .Include(x => x.VoterRoll)
            .OrderByDescending(x => x.AnnouncedOn)
            .ToListAsync(ct);
        return elections.Select(ToAdminElection).ToArray();
    }

    public async Task<AdminElectionDto?> GetAdminElectionAsync(int id, CancellationToken ct = default)
    {
        var election = await _db.Elections.AsNoTracking()
            .Include(x => x.Seats).ThenInclude(s => s.EcPosition)
            .Include(x => x.VoterRoll)
            .FirstOrDefaultAsync(x => x.Id == id, ct);
        return election is null ? null : ToAdminElection(election);
    }

    public async Task<(bool Success, string? Error, AdminElectionDto? Election)> AddCandidateAsync(int id, SaveCandidateRequest request, CancellationToken ct = default, int? actorUserId = null)
    {
        var e = await _db.Elections.Include(x => x.VoterRoll).FirstOrDefaultAsync(x => x.Id == id, ct);
        if (e == null) return (false, Elections.Replies.NotFound, null);
        // Spec 023 FR-009: an admin-added candidate still goes through scrutiny, so it has to
        // arrive while scrutiny can still happen.
        if (e.Phase > ElectionPhase.Scrutiny) return (false, "phase-closed", null);
        if (!await _db.ElectionSeats.AnyAsync(x => x.ElectionId == id && x.Id == request.PositionId, ct))
            return (false, "seat-not-found", null);

        var roll = e.VoterRoll.Where(x => x.IsEligible).Select(x => x.MemberId).ToHashSet();
        if (!roll.Contains(request.MemberId)) return (false, "not-eligible", null);
        if (!roll.Contains(request.ProposerMemberId) || !roll.Contains(request.SeconderMemberId) ||
            new[] { request.MemberId, request.ProposerMemberId, request.SeconderMemberId }.Distinct().Count() != 3)
            return (false, "invalid-proposer", null);
        if (_access != null)
        {
            if (actorUserId is int actor
                && await _access.CheckConflictAsync(id, actor, request.MemberId, request.ProposerMemberId, request.SeconderMemberId, ct) is { } conflict)
                return (false, conflict, null);
            if (await _access.HoldsAppointmentAsync(id, request.MemberId, ct))
                return (false, Elections.ConflictErrors.NomineeIsOfficial, null);
        }

        _db.Nominations.Add(new Nomination
        {
            ElectionId = id,
            ElectionSeatId = request.PositionId,
            CandidateMemberId = request.MemberId,
            ProposerMemberId = request.ProposerMemberId,
            SeconderMemberId = request.SeconderMemberId,
            Statement = request.Statement ?? string.Empty,
            Status = NominationStatus.Submitted,
            SubmittedAt = DateTime.UtcNow,
        });

        try
        {
            await _db.SaveChangesAsync(ct);
        }
        catch (DbUpdateException)
        {
            return (false, "duplicate-candidate", null);
        }

        return (true, null, await GetAdminElectionAsync(id, ct));
    }

    public async Task<(bool Success, string? Error)> RemoveCandidateAsync(int id, int candidateId, CancellationToken ct = default)
    {
        var nomination = await _db.Nominations.Include(x => x.Election).FirstOrDefaultAsync(x => x.ElectionId == id && x.Id == candidateId, ct);
        if (nomination is null) return (false, Elections.Replies.NotFound);
        // Once the candidate list is out, a candidate leaves only by withdrawing.
        if (nomination.Election!.Phase >= ElectionPhase.CandidateList) return (false, "phase-closed");

        _db.Nominations.Remove(nomination);
        try
        {
            await _db.SaveChangesAsync(ct);
        }
        catch (DbUpdateException)
        {
            return (false, "has-votes");
        }

        return (true, null);
    }

    private static AdminElectionDto ToAdminElection(Election election)
    {
        var positions = election.Seats
            .OrderBy(x => x.Id)
            .Select(x => new AdminElectionPositionDto(x.Id, SeatTitle(x), null, x.SeatCount))
            .ToArray();

        return new AdminElectionDto(
            election.Id,
            election.Title,
            null,
            election.Phase,
            election.AnnouncedOn,
            election.NominationOpensOn,
            election.NominationClosesOn,
            election.ScrutinyOn,
            election.WithdrawalClosesOn,
            election.PollingOpensOn,
            election.PollingClosesOn,
            election.DeclaredOn,
            election.IsActive,
            positions,
            Array.Empty<AdminElectionCandidateDto>(),
            election.VoterRoll.Count(x => x.IsEligible),
            election.VoterRoll.Any(x => x.VotedAt.HasValue),
            election.TieRule,
            election.BallotKeyFingerprint,
            IsTest: election.IsTest,
            FormDetails: new ElectionFormDetailsDto(election.FinalListOn, election.CampaignOpensOn, election.CampaignClosesOn, election.SilenceStartsAt,
                election.Venue, election.NoticeReference, election.RecountWindowEndsOn),
            PollingExtensionCount: election.PollingExtensionCount,
            MaxPollingExtensions: election.MaxPollingExtensions,
            MaxExtensionHours: election.MaxExtensionHours,
            NominationReopenDays: election.NominationReopenDays);
    }

    // 95.2: callers load Seats with ThenInclude(s => s.EcPosition).
    internal static string SeatTitle(ElectionSeat seat) => seat.EcPosition?.Name ?? $"Position {seat.Position}";

    public async Task<int?> FindPositionIdAsync(string? title, CancellationToken ct = default)
    {
        var wanted = CompactPositionText(title);
        if (wanted.Length == 0) return null;
        var positions = await _db.EcPositions.AsNoTracking().Where(p => p.IsActive).ToListAsync(ct);
        return positions.FirstOrDefault(p => CompactPositionText(p.Key) == wanted || CompactPositionText(p.Name) == wanted)?.Id;
    }

    // "Media Cultural & Sports Secretary" and "mediaculturalsportssecretary" compare equal.
    private static string CompactPositionText(string? value) =>
        string.Concat((value ?? string.Empty).Where(char.IsLetterOrDigit)).ToLowerInvariant();

    private static ElectionSummaryDto ToSummary(Election e, int count, int eligible) => new(e.Id, e.Title, e.Phase, e.ECPeriodId, count, eligible, e.BallotKeyFingerprint);
    // The public nominations list is anonymous, so the consent time only goes out on the admin read.
    // The nomination list is public, so a photo path and its status show there only once approved.
    // The officials' list (withConsent) shows every path so they can judge the pending one.
    private static NominationViewDto ToNomination(Nomination n, bool withConsent = false) =>
        new(n.Id, n.ElectionSeatId, n.CandidateMemberId, n.Status, n.Statement, withConsent ? n.ConsentAt : null,
            PhotoPath: withConsent || n.PhotoStatus == NominationPhotoStatus.Approved ? n.PhotoPath : null,
            PhotoStatus: withConsent || n.PhotoStatus == NominationPhotoStatus.Approved ? n.PhotoStatus : NominationPhotoStatus.None);
}
