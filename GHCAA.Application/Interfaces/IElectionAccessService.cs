using static GHCAA.Domain.Enums;

namespace GHCAA.Application.Interfaces;

// Spec 023 (37.12e). Which id a route carries when it is not the election id itself.
public enum ElectionIdLookup { Election, Nomination, Appointment, Approval }

// Spec 023 (37.12e). What a user may do on one election, from their role and live appointments.
public interface IElectionAccessService
{
    Task<ElectionPermission> GetPermissionsAsync(int electionId, int userId, IReadOnlyCollection<string> roles, CancellationToken ct = default);
    Task<bool> HasAsync(int electionId, int userId, IReadOnlyCollection<string> roles, ElectionPermission needed, CancellationToken ct = default);
    // True once a live appointment with a persona that takes over from admin exists on the election.
    Task<bool> IsHandedOverAsync(int electionId, CancellationToken ct = default);
    // Live officials on the election whose active persona grants Approve.
    Task<int> LiveApproverCountAsync(int electionId, CancellationToken ct = default);
    // Null when the nomination, appointment or approval does not exist.
    Task<int?> ElectionIdForAsync(ElectionIdLookup kind, int id, CancellationToken ct = default);
    // Elections where the user holds a live appointment.
    Task<IReadOnlyCollection<int>> ElectionIdsWithLiveAppointmentAsync(int userId, CancellationToken ct = default);
    // 37.16e. Null when the actor may act on the nomination, else a Constants.Elections.ConflictErrors code:
    // the actor is its candidate, proposer or seconder, or has a declared tie to it.
    Task<string?> CheckConflictAsync(int electionId, int actorUserId, int nominationId, CancellationToken ct = default);
    // The same member check for a nomination that does not exist yet. Declarations need a stored nomination.
    Task<string?> CheckConflictAsync(int electionId, int actorUserId, int candidateMemberId, int proposerMemberId, int seconderMemberId, CancellationToken ct = default);
    // True when the member is the candidate, proposer or seconder of a nomination still in the running.
    Task<bool> IsNomineeAsync(int electionId, int memberId, CancellationToken ct = default);
    // True when the member has an appointment on the election that is neither revoked nor expired, accepted or not.
    Task<bool> HoldsAppointmentAsync(int electionId, int memberId, CancellationToken ct = default);
}
