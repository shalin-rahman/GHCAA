using System.Globalization;
using System.Net;
using GHCAA.Application.Interfaces;
using GHCAA.Domain;
using GHCAA.Infrastructure.Data;
using Microsoft.EntityFrameworkCore;
using static GHCAA.Domain.Enums;

namespace GHCAA.API.Services;

// 84.81. Sends one reminder per unpaid due and per approved event registration inside the OrgConfig
// lead window. ReminderSentAt is saved after each send, so a restart mid-pass never resends.
// Archived members and inactive events drop out through the global query filters.
public sealed class ReminderSweep(IServiceScopeFactory scopes, ILogger<ReminderSweep> logger) : BackgroundService
{
    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        await Task.Yield();
        await RunOnceAsync(DateTime.UtcNow, stoppingToken);

        using var timer = new PeriodicTimer(TimeSpan.FromHours(Constants.Reminders.SweepHours));
        while (await timer.WaitForNextTickAsync(stoppingToken))
            await RunOnceAsync(DateTime.UtcNow, stoppingToken);
    }

    public async Task RunOnceAsync(DateTime utcNow, CancellationToken ct)
    {
        try
        {
            await using var scope = scopes.CreateAsyncScope();
            var services = scope.ServiceProvider;
            var workflow = (await services.GetRequiredService<IOrgConfigService>().GetConfigAsync()).Workflow;
            var db = services.GetRequiredService<ApplicationDbContext>();
            var comm = services.GetRequiredService<ICommunicationService>();

            if (workflow.DueReminderLeadDays > 0)
                await SendDueRemindersAsync(db, comm, utcNow, workflow.DueReminderLeadDays, ct);
            if (workflow.EventReminderLeadDays > 0)
                await SendEventRemindersAsync(db, comm, services.GetRequiredService<IMailPreferenceService>(), utcNow, workflow.EventReminderLeadDays, ct);
        }
        catch (OperationCanceledException) when (ct.IsCancellationRequested)
        {
        }
        catch (Exception ex)
        {
            // Marks are saved per item, so the next pass picks up whatever this one did not reach.
            logger.LogError(ex, "Reminder sweep failed.");
        }
    }

    // The window runs from the start of today to the end of today plus the lead days.
    private static (DateTime From, DateTime Before) Window(DateTime utcNow, int leadDays) =>
        (utcNow.Date, utcNow.Date.AddDays(leadDays + 1));

    private async Task SendDueRemindersAsync(ApplicationDbContext db, ICommunicationService comm, DateTime utcNow, int leadDays, CancellationToken ct)
    {
        var (from, before) = Window(utcNow, leadDays);
        var dues = await db.MembershipDues
            .Include(d => d.Member!).ThenInclude(m => m.AcademicHistory)
            .Include(d => d.Member!).ThenInclude(m => m.ProfessionalHistory)
            .Where(d => !d.IsPaid && d.ReminderSentAt == null && d.DueDate >= from && d.DueDate < before)
            .OrderBy(d => d.Id)
            .ToListAsync(ct);

        foreach (var due in dues)
        {
            var member = due.Member!;
            try
            {
                var vars = new Dictionary<string, string>
                {
                    ["DueYear"] = due.Year.ToString(CultureInfo.InvariantCulture),
                    ["DueAmount"] = due.Amount.ToString("0.##", CultureInfo.InvariantCulture),
                    ["DueDate"] = due.DueDate.ToString(Constants.Localization.DayMonthYearDateFormat, CultureInfo.InvariantCulture)
                };
                if (!await comm.SendEmailByCodeAsync(member.Email, Constants.TemplateCodes.FeeReminder, vars, member, ct))
                    continue;
                due.ReminderSentAt = utcNow;
                await db.SaveChangesAsync(ct);
            }
            catch (Exception ex) when (ex is not OperationCanceledException)
            {
                DiscardPendingChanges(db);
                logger.LogWarning(ex, "Due reminder for due {DueId} was not sent.", due.Id);
            }
        }
    }

    private async Task SendEventRemindersAsync(ApplicationDbContext db, ICommunicationService comm, IMailPreferenceService preferences,
        DateTime utcNow, int leadDays, CancellationToken ct)
    {
        var (from, before) = Window(utcNow, leadDays);
        var registrations = await db.EventRegistrations
            .Include(r => r.Event)
            .Where(r => r.Status == EventRegistrationStatus.Approved && r.ReminderSentAt == null && r.MemberId != null
                && r.Event != null && r.Event.IsActive && r.Event.StartDate >= from && r.Event.StartDate < before)
            .OrderBy(r => r.Id)
            .ToListAsync(ct);

        foreach (var reg in registrations)
        {
            var memberId = reg.MemberId!.Value;
            try
            {
                if (!await preferences.MayReceiveAsync(memberId, Constants.MailKinds.RegistrationUpdate, ct))
                    continue;
                var evt = reg.Event!;
                var title = WebUtility.HtmlEncode(evt.Title);
                var date = evt.StartDate.ToString(Constants.Localization.DayMonthYearDateFormat, CultureInfo.InvariantCulture);
                var location = WebUtility.HtmlEncode(evt.Location);
                var body = $"<p>This is a reminder that <strong>{title}</strong> takes place on {date} at {location}.</p>" +
                           "<p>Your registration is approved. We look forward to seeing you.</p>";
                var subject = $"Reminder: {evt.Title} on {date}";
                await comm.SendMemberCustomEmailAsync(memberId, subject, body, ct);
                // The send returns nothing, so read the EmailLog it just added to this scope's context.
                var log = db.EmailLogs.Local.LastOrDefault(l => l.RecipientMemberId == memberId && l.Subject == subject);
                if (log?.Status != "Sent")
                    continue;
                reg.ReminderSentAt = utcNow;
                await db.SaveChangesAsync(ct);
            }
            catch (Exception ex) when (ex is not OperationCanceledException)
            {
                DiscardPendingChanges(db);
                logger.LogWarning(ex, "Event reminder for registration {RegistrationId} was not sent.", reg.Id);
            }
        }
    }

    // A failed save leaves its changes tracked, and every later save in the pass would retry them and fail too.
    private static void DiscardPendingChanges(ApplicationDbContext db)
    {
        foreach (var entry in db.ChangeTracker.Entries().Where(e => e.State is EntityState.Added or EntityState.Modified or EntityState.Deleted).ToList())
        {
            if (entry.State == EntityState.Added)
            {
                entry.State = EntityState.Detached;
                continue;
            }
            entry.CurrentValues.SetValues(entry.OriginalValues);
            entry.State = EntityState.Unchanged;
        }
    }
}
