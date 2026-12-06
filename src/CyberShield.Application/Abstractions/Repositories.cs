using CyberShield.Application.Dtos;
using CyberShield.Domain.Entities;
using CyberShield.Domain.Enums;

namespace CyberShield.Application.Abstractions;

// Repository interfaces (Dependency Inversion: Application defines them, Infrastructure implements them with EF Core).

public interface IUserRepository
{
    Task<User?> GetByEmailAsync(string email, CancellationToken ct = default);
    Task<User?> GetByIdAsync(Guid id, CancellationToken ct = default);
    Task<bool> EmailExistsAsync(string email, CancellationToken ct = default);
    Task AddAsync(User user, CancellationToken ct = default);
}

// One incident row plus the reporter's name, for lists.
public record IncidentWithReporter(Incident Incident, string ReporterName);

// Counts for the dashboard, calculated in the database.
public record IncidentStats(int Total, int Open, int Resolved, IReadOnlyDictionary<Severity, int> BySeverity);

public interface IIncidentRepository
{
    Task AddAsync(Incident incident, CancellationToken ct = default);
    Task<Incident?> GetByIdAsync(Guid id, CancellationToken ct = default); // includes Analysis
    Task<IReadOnlyList<IncidentWithReporter>> GetByReporterAsync(Guid reporterId, CancellationToken ct = default);
    Task<IReadOnlyList<IncidentWithReporter>> SearchAsync(IncidentFilter filter, CancellationToken ct = default);
    Task<IncidentStats> GetStatsAsync(CancellationToken ct = default);
    Task<IReadOnlyList<Guid>> GetUnanalyzedIdsAsync(CancellationToken ct = default); // Pending or Failed
}

public interface IPolicyRepository
{
    Task AddAsync(PolicyDocument document, CancellationToken ct = default);
    Task<IReadOnlyList<PolicyDocumentDto>> GetAllAsync(CancellationToken ct = default);
    Task<IReadOnlyList<(PolicyChunk Chunk, string DocumentTitle)>> GetAllChunksAsync(CancellationToken ct = default);
}

// Saves all changes of one request in one database transaction.
public interface IUnitOfWork
{
    Task SaveChangesAsync(CancellationToken ct = default);
}
