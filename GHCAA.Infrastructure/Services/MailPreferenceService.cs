using System.Globalization;
using System.Security.Cryptography;
using GHCAA.Application.Interfaces;
using GHCAA.Domain;
using GHCAA.Domain.Models;
using GHCAA.Infrastructure.Data;
using Microsoft.AspNetCore.DataProtection;
using Microsoft.EntityFrameworkCore;

namespace GHCAA.Infrastructure.Services;

public class MailPreferenceService(ApplicationDbContext db, IDataProtectionProvider dataProtection) : IMailPreferenceService
{
    private readonly IDataProtector _protector = dataProtection.CreateProtector(Constants.Unsubscribe.ProtectorPurpose);

    public async Task<bool> MayReceiveAsync(int memberId, string kind, CancellationToken ct = default)
    {
        if (Constants.MailKinds.AlwaysSent.Contains(kind)) return true;
        RequireFlagKind(kind);

        var member = await db.Members.AsNoTracking().FirstOrDefaultAsync(m => m.Id == memberId, ct);
        return member != null && ReadFlag(member, kind);
    }

    public bool MayReceive(Member member, string kind)
    {
        if (Constants.MailKinds.AlwaysSent.Contains(kind)) return true;
        RequireFlagKind(kind);
        return ReadFlag(member, kind);
    }

    // Data protection encrypts and signs the token. It holds the issue time so a later change can
    // add an expiry without breaking links already sent.
    public string CreateUnsubscribeToken(int memberId, string kind)
    {
        RequireFlagKind(kind);
        var issued = DateTimeOffset.UtcNow.ToUnixTimeSeconds();
        return _protector.Protect(string.Create(CultureInfo.InvariantCulture, $"{memberId}|{kind}|{issued}"));
    }

    public async Task<UnsubscribeResult?> SetSubscribedAsync(string token, bool subscribed, CancellationToken ct = default)
    {
        if (!TryRead(token, out var memberId, out var kind)) return null;

        var member = await db.Members.FirstOrDefaultAsync(m => m.Id == memberId, ct);
        if (member == null) return null;

        if (ReadFlag(member, kind) != subscribed)
        {
            WriteFlag(member, kind, subscribed);
            await db.SaveChangesAsync(ct);
        }
        return new UnsubscribeResult(kind, subscribed);
    }

    private bool TryRead(string token, out int memberId, out string kind)
    {
        memberId = 0;
        kind = string.Empty;
        if (string.IsNullOrWhiteSpace(token)) return false;

        string payload;
        try
        {
            payload = _protector.Unprotect(token);
        }
        catch (Exception ex) when (ex is CryptographicException or FormatException)
        {
            return false;
        }

        var parts = payload.Split('|');
        if (parts.Length != 3 || !int.TryParse(parts[0], NumberStyles.None, CultureInfo.InvariantCulture, out memberId)) return false;
        kind = parts[1];
        return Constants.MailKinds.FlagKinds.Contains(kind);
    }

    private static void RequireFlagKind(string kind)
    {
        if (!Constants.MailKinds.FlagKinds.Contains(kind))
            throw new ArgumentOutOfRangeException(nameof(kind), kind, "Not a mail kind a member can turn off.");
    }

    private static bool ReadFlag(Member m, string kind) => kind switch
    {
        Constants.MailKinds.EventCreation => m.NotifyEventCreation,
        Constants.MailKinds.ParticipationApproval => m.NotifyParticipationApproval,
        Constants.MailKinds.RegistrationUpdate => m.NotifyRegistrationUpdate,
        Constants.MailKinds.RelevantUpdates => m.NotifyRelevantUpdates,
        Constants.MailKinds.CommitteeChanges => m.NotifyCommitteeChanges,
        _ => throw new ArgumentOutOfRangeException(nameof(kind), kind, null)
    };

    private static void WriteFlag(Member m, string kind, bool on)
    {
        switch (kind)
        {
            case Constants.MailKinds.EventCreation: m.NotifyEventCreation = on; break;
            case Constants.MailKinds.ParticipationApproval: m.NotifyParticipationApproval = on; break;
            case Constants.MailKinds.RegistrationUpdate: m.NotifyRegistrationUpdate = on; break;
            case Constants.MailKinds.RelevantUpdates: m.NotifyRelevantUpdates = on; break;
            case Constants.MailKinds.CommitteeChanges: m.NotifyCommitteeChanges = on; break;
            default: throw new ArgumentOutOfRangeException(nameof(kind), kind, null);
        }
    }
}
