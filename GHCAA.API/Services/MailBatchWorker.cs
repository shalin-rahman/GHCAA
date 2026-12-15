using GHCAA.Application.Interfaces;
using GHCAA.Domain;

namespace GHCAA.API.Services;

// 100.4. Sends queued batch email in the background. On start it marks rows a stopped server left
// in Sending as Failed, because the mail may already have gone out and resending would mail the
// member twice. It then works through pending rows in chunks and polls for new ones.
public sealed class MailBatchWorker(IServiceScopeFactory scopes, ILogger<MailBatchWorker> logger) : BackgroundService
{
    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        // Leave the host's start path before touching the database.
        await Task.Yield();
        await RecoverAsync(stoppingToken);
        await DrainAsync(stoppingToken);

        using var timer = new PeriodicTimer(TimeSpan.FromSeconds(Constants.MailBatches.PollSeconds));
        while (await timer.WaitForNextTickAsync(stoppingToken))
            await DrainAsync(stoppingToken);
    }

    public async Task RecoverAsync(CancellationToken ct)
    {
        try
        {
            await using var scope = scopes.CreateAsyncScope();
            var count = await scope.ServiceProvider.GetRequiredService<ICommunicationService>().RecoverInterruptedBatchRecipientsAsync(ct);
            if (count > 0)
                logger.LogWarning("{Count} batch email row(s) were interrupted by a restart and marked failed.", count);
        }
        catch (OperationCanceledException) when (ct.IsCancellationRequested)
        {
        }
        catch (Exception ex)
        {
            logger.LogError(ex, "Batch email recovery failed.");
        }
    }

    // Runs chunks until one comes back short, so a large batch does not wait a poll interval per chunk.
    public async Task DrainAsync(CancellationToken ct)
    {
        try
        {
            int handled;
            do
            {
                // A new scope per chunk keeps the change tracker small.
                await using var scope = scopes.CreateAsyncScope();
                handled = await scope.ServiceProvider.GetRequiredService<ICommunicationService>()
                    .ProcessPendingBatchRecipientsAsync(Constants.MailBatches.ChunkSize, ct);
            }
            while (handled >= Constants.MailBatches.ChunkSize && !ct.IsCancellationRequested);
        }
        catch (OperationCanceledException) when (ct.IsCancellationRequested)
        {
        }
        catch (Exception ex)
        {
            // One bad pass must not stop the timer. Claimed rows left in Sending are failed on the next start.
            logger.LogError(ex, "Batch email pass failed.");
        }
    }
}
