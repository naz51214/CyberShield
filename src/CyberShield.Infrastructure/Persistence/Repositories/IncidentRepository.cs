using CyberShield.Application.Abstractions;
using CyberShield.Application.Dtos;
using CyberShield.Domain.Entities;
using CyberShield.Domain.Enums;
using Microsoft.EntityFrameworkCore;

namespace CyberShield.Infrastructure.Persistence.Repositories;

public class IncidentRepository(AppDbContext db) : IIncidentRepository
{
    public async Task AddAsync(Incident incident, CancellationToken ct = default) =>
        await db.Incidents.AddAsync(incident, ct);

    public Task<Incident?> GetByIdAsync(Guid id, CancellationToken ct = default) =>
        db.Incidents.Include(i => i.Analysis).FirstOrDefaultAsync(i => i.Id == id, ct);

    public Task<IReadOnlyList<IncidentWithReporter>> GetByReporterAsync(Guid reporterId, CancellationToken ct = default) =>
        ToListWithReporterAsync(db.Incidents.Where(i => i.ReporterId == reporterId), ct);

    public Task<IReadOnlyList<IncidentWithReporter>> SearchAsync(IncidentFilter filter, CancellationToken ct = default)
    {
        var query = db.Incidents.AsQueryable();

        if (filter.Status is { } status) query = query.Where(i => i.Status == status);
        if (filter.Severity is { } severity) query = query.Where(i => i.Severity == severity);
        if (filter.Category is { } category) query = query.Where(i => i.Category == category);
        if (!string.IsNullOrWhiteSpace(filter.Search))
        {
            var pattern = $"%{filter.Search.Trim()}%";
            query = query.Where(i => EF.Functions.ILike(i.Title, pattern) || EF.Functions.ILike(i.Description, pattern));
        }

        return ToListWithReporterAsync(query, ct);
    }

    public async Task<IReadOnlyList<Guid>> GetUnanalyzedIdsAsync(CancellationToken ct = default) =>
        await db.Incidents.Where(i => i.AnalysisState != AnalysisState.Done).Select(i => i.Id).ToListAsync(ct);

    public async Task<IncidentStats> GetStatsAsync(CancellationToken ct = default)
    {
        // Group in the database, so only a few numbers come back.
        var byStatus = await db.Incidents.GroupBy(i => i.Status)
            .Select(g => new { g.Key, Count = g.Count() }).ToListAsync(ct);
        var bySeverity = await db.Incidents.Where(i => i.Severity != null).GroupBy(i => i.Severity!.Value)
            .Select(g => new { g.Key, Count = g.Count() }).ToListAsync(ct);

        return new IncidentStats(
            byStatus.Sum(x => x.Count),
            byStatus.Where(x => x.Key == IncidentStatus.Open).Sum(x => x.Count),
            byStatus.Where(x => x.Key == IncidentStatus.Resolved).Sum(x => x.Count),
            bySeverity.ToDictionary(x => x.Key, x => x.Count));
    }

    // Joins the reporter name and sorts newest first. AsNoTracking = read only, faster.
    private async Task<IReadOnlyList<IncidentWithReporter>> ToListWithReporterAsync(
        IQueryable<Incident> query, CancellationToken ct)
    {
        var rows = await query
            .AsNoTracking()
            .OrderByDescending(i => i.CreatedAt)
            .Take(500)
            .Join(db.Users, i => i.ReporterId, u => u.Id, (i, u) => new { Incident = i, u.FullName })
            .ToListAsync(ct);

        return rows.Select(r => new IncidentWithReporter(r.Incident, r.FullName)).ToList();
    }
}
