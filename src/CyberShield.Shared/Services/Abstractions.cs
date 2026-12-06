using CyberShield.Application.Dtos;

namespace CyberShield.Shared.Services;

// Each host saves the login differently:
// Web (PWA) = browser localStorage, Mobile (MAUI) = SecureStorage (encrypted by the phone).
public interface ITokenStore
{
    Task<string?> GetAsync();
    Task SetAsync(string value);
    Task ClearAsync();
}

// Offline copy of "My Reports". Mobile = SQLite file on the phone. Web = nothing (always online).
public interface ILocalReportStore
{
    Task SaveMyReportsAsync(Guid userId, IReadOnlyList<IncidentDto> reports);
    Task<IReadOnlyList<IncidentDto>> GetMyReportsAsync(Guid userId);
}

public class NoLocalReportStore : ILocalReportStore
{
    public Task SaveMyReportsAsync(Guid userId, IReadOnlyList<IncidentDto> reports) => Task.CompletedTask;
    public Task<IReadOnlyList<IncidentDto>> GetMyReportsAsync(Guid userId) =>
        Task.FromResult<IReadOnlyList<IncidentDto>>(Array.Empty<IncidentDto>());
}

// Where the API lives. Set by each host (appsettings.json in Web, MauiProgram in Mobile).
public record ApiSettings(string BaseUrl);
