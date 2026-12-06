using CyberShield.Application.Abstractions;
using CyberShield.Application.Dtos;
using Microsoft.Extensions.Caching.Memory;

namespace CyberShield.Infrastructure.Caching;

// Keeps the dashboard summary in memory for 30 seconds, so many admins refreshing do not hit the database.
public class MemoryDashboardCache(IMemoryCache cache) : IDashboardCache
{
    private const string Key = "dashboard-summary";
    public static readonly TimeSpan Duration = TimeSpan.FromSeconds(30);

    public async Task<DashboardSummaryDto> GetOrCreateAsync(
        Func<CancellationToken, Task<DashboardSummaryDto>> factory, CancellationToken ct = default)
    {
        if (cache.TryGetValue(Key, out DashboardSummaryDto? cached) && cached is not null)
            return cached;

        var fresh = await factory(ct);
        cache.Set(Key, fresh, Duration);
        return fresh;
    }

    // Called when a report is created or changed, so the next request gets fresh numbers.
    public void Invalidate() => cache.Remove(Key);
}
