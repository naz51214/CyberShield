using CyberShield.Application.Abstractions;
using CyberShield.Application.Services;

namespace CyberShield.Api.Workers;

// Background service: reads incident ids from the queue and runs the AI analysis.
// Tries 3 times (wait 2s, then 4s). If all 3 fail, the report is marked AnalysisState = Failed.
public class AnalysisWorker(IAnalysisQueue queue, IServiceScopeFactory scopeFactory, ILogger<AnalysisWorker> logger)
    : BackgroundService
{
    public const int MaxAttempts = 3;

    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        await RequeueUnfinishedAsync(stoppingToken);

        await foreach (var incidentId in queue.ReadAllAsync(stoppingToken))
        {
            for (var attempt = 1; attempt <= MaxAttempts; attempt++)
            {
                try
                {
                    // New scope per try: fresh DbContext (DbContext is scoped, the worker is a singleton).
                    using var scope = scopeFactory.CreateScope();
                    var reports = scope.ServiceProvider.GetRequiredService<IReportService>();
                    await reports.RunAnalysisAsync(incidentId, stoppingToken);
                    logger.LogInformation("Incident {Id} analyzed (try {Attempt}).", incidentId, attempt);
                    break;
                }
                catch (OperationCanceledException) when (stoppingToken.IsCancellationRequested)
                {
                    return;
                }
                catch (Exception ex)
                {
                    logger.LogWarning(ex, "Analysis of {Id} failed (try {Attempt}/{Max}).", incidentId, attempt, MaxAttempts);
                    if (attempt == MaxAttempts)
                    {
                        await MarkFailedAsync(incidentId, stoppingToken);
                        break;
                    }
                    await Task.Delay(TimeSpan.FromSeconds(2 * attempt), stoppingToken);
                }
            }
        }
    }

    // The queue lives in memory, so after a restart we put back every report that is not analyzed yet
    // (Pending, or Failed earlier). This way no report stays "Analyzing" forever.
    private async Task RequeueUnfinishedAsync(CancellationToken ct)
    {
        try
        {
            using var scope = scopeFactory.CreateScope();
            var ids = await scope.ServiceProvider.GetRequiredService<IIncidentRepository>().GetUnanalyzedIdsAsync(ct);
            foreach (var id in ids) await queue.EnqueueAsync(id, ct);
            if (ids.Count > 0) logger.LogInformation("Re-queued {Count} reports for analysis.", ids.Count);
        }
        catch (Exception ex) when (ex is not OperationCanceledException)
        {
            logger.LogWarning(ex, "Could not re-queue unfinished reports.");
        }
    }

    private async Task MarkFailedAsync(Guid incidentId, CancellationToken ct)
    {
        try
        {
            using var scope = scopeFactory.CreateScope();
            await scope.ServiceProvider.GetRequiredService<IReportService>().MarkAnalysisFailedAsync(incidentId, ct);
        }
        catch (Exception ex)
        {
            logger.LogError(ex, "Could not mark {Id} as failed.", incidentId);
        }
    }
}
