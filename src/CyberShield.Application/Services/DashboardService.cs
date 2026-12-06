using CyberShield.Application.Abstractions;
using CyberShield.Application.Dtos;
using CyberShield.Domain.Enums;

namespace CyberShield.Application.Services;

public interface IDashboardService
{
    Task<DashboardSummaryDto> GetSummaryAsync(CancellationToken ct = default);
}

// Dashboard numbers. The result is cached for 30 seconds; ReportService clears the cache on every change.
public class DashboardService(IIncidentRepository incidents, IDashboardCache cache, TimeProvider clock) : IDashboardService
{
    public Task<DashboardSummaryDto> GetSummaryAsync(CancellationToken ct = default) =>
        cache.GetOrCreateAsync(async token =>
        {
            var stats = await incidents.GetStatsAsync(token);

            // Every severity appears in the chart, even with 0 reports.
            var bySeverity = Enum.GetValues<Severity>()
                .ToDictionary(s => s.ToString(), s => stats.BySeverity.GetValueOrDefault(s));

            return new DashboardSummaryDto(
                stats.Total,
                stats.Open,
                stats.BySeverity.GetValueOrDefault(Severity.Critical),
                stats.Resolved,
                bySeverity,
                clock.GetUtcNow().UtcDateTime);
        }, ct);
}
