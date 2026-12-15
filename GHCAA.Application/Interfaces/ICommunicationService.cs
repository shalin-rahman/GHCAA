using GHCAA.Application.DTOs;
using GHCAA.Domain.Models;

namespace GHCAA.Application.Interfaces
{
    public interface ICommunicationService
    {
        // Email Templates CRUD
        Task<IEnumerable<EmailTemplate>> GetAllTemplatesAsync(CancellationToken cancellationToken = default);
        Task<EmailTemplate?> GetTemplateByCodeAsync(string code, CancellationToken cancellationToken = default);
        Task<EmailTemplate> UpdateTemplateAsync(EmailTemplate template, CancellationToken cancellationToken = default);
        Task<EmailTemplate> CreateTemplateAsync(EmailTemplate template, CancellationToken cancellationToken = default);
        Task DeleteTemplateAsync(int id, CancellationToken cancellationToken = default);
        Task<IEnumerable<EmailLog>> GetRecentLogsAsync(int count = 100, CancellationToken cancellationToken = default);
        Task<CommunicationLogPageDto> GetMemberLogsAsync(int memberId, int page, int pageSize, CancellationToken cancellationToken = default);
        Task<CommunicationLogPageDto> GetAdminMemberLogsAsync(int memberId, int page, int pageSize, CancellationToken cancellationToken = default);

        // Sending logic
        Task SendIndividualEmailAsync(int memberId, string templateCode, Dictionary<string, string>? customVars = null, CancellationToken cancellationToken = default);
        // The type and custom sends return how many members were skipped because they turned that kind of mail off.
        Task<int> SendTypeEmailAsync(IEnumerable<string> membershipTypes, string templateCode, Dictionary<string, string>? customVars = null, CancellationToken cancellationToken = default);

        // 100.4. A templated batch send is previewed, then queued and sent by MailBatchWorker.
        // Preview and queue return null when the template does not exist.
        Task<BatchPreviewDto?> PreviewBatchAsync(IEnumerable<int> passingYears, string templateCode, CancellationToken cancellationToken = default);
        Task<BatchQueuedDto?> QueueBatchEmailAsync(IEnumerable<int> passingYears, string templateCode, Dictionary<string, string>? customVars, int? createdByUserId, CancellationToken cancellationToken = default);
        Task<BatchStatusDto?> GetBatchStatusAsync(int batchId, CancellationToken cancellationToken = default);
        // Sends up to max pending rows and returns how many it handled.
        Task<int> ProcessPendingBatchRecipientsAsync(int max, CancellationToken cancellationToken = default);
        // Rows left in Sending by a stopped server are marked Failed, not resent.
        Task<int> RecoverInterruptedBatchRecipientsAsync(CancellationToken cancellationToken = default);

        // Custom one-off email
        Task<int> SendCustomEmailAsync(IEnumerable<string> emails, string? templateCode, string? subject, string? htmlBody, Dictionary<string, string>? customVars = null, CancellationToken cancellationToken = default);
        Task<int> SendBatchCustomEmailAsync(IEnumerable<int> passingYears, string subject, string htmlBody, CancellationToken cancellationToken = default);
        Task<int> SendTypeCustomEmailAsync(IEnumerable<string> membershipTypes, string subject, string htmlBody, CancellationToken cancellationToken = default);
        Task SendMemberCustomEmailAsync(int memberId, string subject, string htmlBody, CancellationToken cancellationToken = default);
        // False when the template is missing or the send failed. The failure is also written to EmailLogs.
        Task<bool> SendEmailByCodeAsync(string to, string templateCode, Dictionary<string, string>? customVars = null, Member? member = null, CancellationToken cancellationToken = default);

        /// <summary>
        /// Resolves an EmailTemplate's Subject/Body against the same variable set SendEmailByCodeAsync
        /// uses (member fields + org branding + customVars), without sending anything. Returns null if
        /// no template with that code exists — callers decide their own fallback text.
        /// </summary>
        Task<(string Subject, string Body)?> ResolveTemplateTextAsync(string templateCode, int? memberId = null, Dictionary<string, string>? customVars = null, CancellationToken cancellationToken = default);
    }
}
