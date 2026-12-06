using CyberShield.Application.Dtos;

namespace CyberShield.Application.Abstractions;

// Queue of incident ids waiting for AI analysis (implemented with System.Threading.Channels).
public interface IAnalysisQueue
{
    ValueTask EnqueueAsync(Guid incidentId, CancellationToken ct = default);
    IAsyncEnumerable<Guid> ReadAllAsync(CancellationToken ct);
}

// Sends live events to the admin dashboard (implemented with SignalR in the API).
public interface IRealtimeNotifier
{
    Task IncidentCreatedAsync(IncidentDto incident, CancellationToken ct = default);
    Task IncidentAnalyzedAsync(IncidentDto incident, CancellationToken ct = default);
    Task IncidentStatusChangedAsync(IncidentDto incident, CancellationToken ct = default);
}

// 30-second cache for the dashboard summary.
public interface IDashboardCache
{
    Task<DashboardSummaryDto> GetOrCreateAsync(Func<CancellationToken, Task<DashboardSummaryDto>> factory, CancellationToken ct = default);
    void Invalidate();
}
