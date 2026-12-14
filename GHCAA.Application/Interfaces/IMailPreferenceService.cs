namespace GHCAA.Application.Interfaces;

// 100.3. Every email send checks the Notify flags here. Push notifications check them in NotificationService.
public interface IMailPreferenceService
{
    // True for an always-sent kind without reading the flags. Throws for a kind not in Constants.MailKinds.
    Task<bool> MayReceiveAsync(int memberId, string kind, CancellationToken ct = default);

    // Same check for a member already loaded, so a batch does not query once per recipient.
    bool MayReceive(GHCAA.Domain.Models.Member member, string kind);

    string CreateUnsubscribeToken(int memberId, string kind);

    // Null when the token was changed, never issued, or names a member that is gone.
    Task<UnsubscribeResult?> SetSubscribedAsync(string token, bool subscribed, CancellationToken ct = default);
}

public record UnsubscribeResult(string Kind, bool Subscribed);
