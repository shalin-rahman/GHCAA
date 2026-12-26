using GHCAA.Application.DTOs;
using static GHCAA.Domain.Enums;

namespace GHCAA.Application.Interfaces;

// Spec 023 (37.12f). The two-person rule. Roles are passed in because Approve comes from the
// caller's role as well as their appointments.
public interface IElectionApprovalService
{
    // Runs the step at once when it is not a two-person step, or the caller is SuperAdmin and
    // SuperAdminActsAlone is on. Otherwise stores it. newPublicKey is used only by ReplaceBallotKey.
    Task<ElectionApprovalRunResult> RunOrRequestAsync(int electionId, ElectionApprovalAction action, int userId, IReadOnlyCollection<string> roles, string? newPublicKey = null, IReadOnlyList<int>? holderAppointmentIds = null, CancellationToken ct = default);
    // 37.1p. A recount decision always needs a second person, unless SuperAdminActsAlone is on and the caller is SuperAdmin.
    // 37.12y. Always needs a second person, even with SuperAdminActsAlone on. Error is a named refusal.
    Task<ElectionApprovalRunResult> RequestPollingExtensionAsync(int electionId, int hours, string? reason, int userId, CancellationToken ct = default);
    Task<ElectionApprovalRunResult> RunOrRequestRecountAsync(int electionId, int recountId, DecideRecountRequest decision, int userId, IReadOnlyCollection<string> roles, CancellationToken ct = default);
    Task<(bool Success, string? Error, ElectionApprovalDto? Approval)> RequestAsync(int electionId, ElectionApprovalAction action, int userId, string? newPublicKey = null, IReadOnlyList<int>? holderAppointmentIds = null, CancellationToken ct = default);
    // Spec 023 FR-040 (37.13r). Always needs a second person, even with SuperAdminActsAlone on.
    Task<(bool Success, string? Error, ElectionApprovalDto? Approval)> RequestEmergencyRevokeAsync(int appointmentId, int userId, IReadOnlyCollection<string> roles, string? reason, CancellationToken ct = default);
    Task<(bool Success, string? Error)> ApproveAsync(int approvalId, int userId, IReadOnlyCollection<string> roles, CancellationToken ct = default);
    Task<(bool Success, string? Error)> RejectAsync(int approvalId, int userId, IReadOnlyCollection<string> roles, string? reason, CancellationToken ct = default);
    // 37.13h. When Count is a two-person step, the first call stores a request and a second person
    // approves it. The key is never stored, so the count runs on a later call that brings the key,
    // and that call uses the approval up. The approver cannot run the count.
    Task<ElectionCountRunResult> CountAsync(int electionId, int userId, IReadOnlyCollection<string> roles, string? privateKeyPkcs8Base64, CancellationToken ct = default);
    // Includes an approved Count that has not run yet.
    Task<IReadOnlyList<ElectionApprovalDto>> ListOpenAsync(int electionId, CancellationToken ct = default);
    // 37.13x. Writes the expired audit row for each emergency revoke that ran out untouched. Returns how many it wrote.
    Task<int> AuditExpiredRevokesAsync(CancellationToken ct = default);
}
