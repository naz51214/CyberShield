using CyberShield.Application.Abstractions;
using CyberShield.Application.Dtos;
using CyberShield.Domain.Entities;
using CyberShield.Domain.Enums;

namespace CyberShield.Tests.Application;

// Simple in-memory fakes, so services can be tested without a database, AI or SignalR.

public class FakeUserRepository : IUserRepository
{
    public List<User> Users { get; } = new();
    public Task<User?> GetByEmailAsync(string email, CancellationToken ct = default) => Task.FromResult(Users.FirstOrDefault(u => u.Email == email));
    public Task<User?> GetByIdAsync(Guid id, CancellationToken ct = default) => Task.FromResult(Users.FirstOrDefault(u => u.Id == id));
    public Task<bool> EmailExistsAsync(string email, CancellationToken ct = default) => Task.FromResult(Users.Any(u => u.Email == email));
    public Task AddAsync(User user, CancellationToken ct = default) { Users.Add(user); return Task.CompletedTask; }
}

public class FakeIncidentRepository : IIncidentRepository
{
    public List<Incident> Incidents { get; } = new();
    public Task AddAsync(Incident incident, CancellationToken ct = default) { Incidents.Add(incident); return Task.CompletedTask; }
    public Task<Incident?> GetByIdAsync(Guid id, CancellationToken ct = default) => Task.FromResult(Incidents.FirstOrDefault(i => i.Id == id));
    public Task<IReadOnlyList<IncidentWithReporter>> GetByReporterAsync(Guid reporterId, CancellationToken ct = default) =>
        Task.FromResult<IReadOnlyList<IncidentWithReporter>>(Incidents.Where(i => i.ReporterId == reporterId).Select(i => new IncidentWithReporter(i, "Test")).ToList());
    public Task<IReadOnlyList<IncidentWithReporter>> SearchAsync(IncidentFilter filter, CancellationToken ct = default) =>
        Task.FromResult<IReadOnlyList<IncidentWithReporter>>(Incidents.Select(i => new IncidentWithReporter(i, "Test")).ToList());
    public Task<IReadOnlyList<Guid>> GetUnanalyzedIdsAsync(CancellationToken ct = default) =>
        Task.FromResult<IReadOnlyList<Guid>>(Incidents.Where(i => i.AnalysisState != AnalysisState.Done).Select(i => i.Id).ToList());
    public Task<IncidentStats> GetStatsAsync(CancellationToken ct = default) => Task.FromResult(new IncidentStats(
        Incidents.Count, Incidents.Count(i => i.Status == IncidentStatus.Open), Incidents.Count(i => i.Status == IncidentStatus.Resolved),
        Incidents.Where(i => i.Severity != null).GroupBy(i => i.Severity!.Value).ToDictionary(g => g.Key, g => g.Count())));
}

public class FakeUnitOfWork : IUnitOfWork
{
    public int Saves { get; private set; }
    public Task SaveChangesAsync(CancellationToken ct = default) { Saves++; return Task.CompletedTask; }
}

public class FakeHasher : IPasswordHasher
{
    public string Hash(string password) => "hashed:" + password;
    public bool Verify(string password, string hash) => hash == "hashed:" + password;
}

public class FakeTokenService : ITokenService
{
    public (string Token, DateTime ExpiresAt) CreateToken(User user) => ("token-" + user.Role, DateTime.UtcNow.AddHours(1));
}

public class FakeQueue : IAnalysisQueue
{
    public List<Guid> Items { get; } = new();
    public ValueTask EnqueueAsync(Guid incidentId, CancellationToken ct = default) { Items.Add(incidentId); return ValueTask.CompletedTask; }
    public IAsyncEnumerable<Guid> ReadAllAsync(CancellationToken ct) => throw new NotSupportedException();
}

public class FakeNotifier : IRealtimeNotifier
{
    public List<string> Events { get; } = new();
    public Task IncidentCreatedAsync(IncidentDto incident, CancellationToken ct = default) { Events.Add("IncidentCreated"); return Task.CompletedTask; }
    public Task IncidentAnalyzedAsync(IncidentDto incident, CancellationToken ct = default) { Events.Add("IncidentAnalyzed"); return Task.CompletedTask; }
    public Task IncidentStatusChangedAsync(IncidentDto incident, CancellationToken ct = default) { Events.Add("IncidentStatusChanged"); return Task.CompletedTask; }
}

public class FakeCache : IDashboardCache
{
    public int Invalidations { get; private set; }
    public Task<DashboardSummaryDto> GetOrCreateAsync(Func<CancellationToken, Task<DashboardSummaryDto>> factory, CancellationToken ct = default) => factory(ct);
    public void Invalidate() => Invalidations++;
}

public class FakeAnalyzer : IIncidentAnalyzer
{
    public Task<AnalysisResult> AnalyzeAsync(Incident incident, CancellationToken ct = default) =>
        Task.FromResult(new AnalysisResult("Phishing", Severity.Critical, "Reason", new[] { "A", "B", "C" }, "Policy #1"));
}

public class FakePhishingChecker : IPhishingChecker
{
    public Task<PhishingCheckResult> CheckAsync(string emailText, CancellationToken ct = default) =>
        Task.FromResult(new PhishingCheckResult(true, 90, new[] { "r" }, "a", "t", IncidentCategory.Phishing, "d", Array.Empty<string>(), false));
}
