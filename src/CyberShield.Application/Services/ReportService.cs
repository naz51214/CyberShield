using CyberShield.Application.Abstractions;
using CyberShield.Application.Common;
using CyberShield.Application.Dtos;
using CyberShield.Domain.Entities;
using CyberShield.Domain.Enums;

namespace CyberShield.Application.Services;

public interface IReportService
{
    Task<PhishingCheckResult> CheckEmailAsync(string emailText, CancellationToken ct = default);
    Task<IncidentDto> CreateAsync(Guid reporterId, CreateIncidentRequest request, CancellationToken ct = default);
    Task<IReadOnlyList<IncidentDto>> GetMineAsync(Guid reporterId, CancellationToken ct = default);
    Task<IReadOnlyList<IncidentDto>> SearchAsync(IncidentFilter filter, CancellationToken ct = default);
    Task<IncidentDetailDto> GetByIdAsync(Guid id, CancellationToken ct = default);
    Task<IncidentDto> ChangeStatusAsync(Guid id, IncidentStatus status, CancellationToken ct = default);
    Task RunAnalysisAsync(Guid incidentId, CancellationToken ct = default);
    Task MarkAnalysisFailedAsync(Guid incidentId, CancellationToken ct = default);
}

// The main use cases of the app: check an email, create a report, list reports, change status, run AI analysis.
public class ReportService(
    IIncidentRepository incidents,
    IUserRepository users,
    IUnitOfWork unitOfWork,
    IPhishingChecker phishingChecker,
    IIncidentAnalyzer analyzer,
    IAnalysisQueue queue,
    IRealtimeNotifier notifier,
    IDashboardCache cache,
    TimeProvider clock) : IReportService
{
    public const int MaxEmailLength = 10_000;

    private DateTime Now => clock.GetUtcNow().UtcDateTime;

    public Task<PhishingCheckResult> CheckEmailAsync(string emailText, CancellationToken ct = default)
    {
        if (string.IsNullOrWhiteSpace(emailText))
            throw new ValidationException("Paste the email text first.");

        if (emailText.Length > MaxEmailLength)
            throw new ValidationException($"The email can have at most {MaxEmailLength} characters.");

        return phishingChecker.CheckAsync(emailText, ct);
    }

    public async Task<IncidentDto> CreateAsync(Guid reporterId, CreateIncidentRequest request, CancellationToken ct = default)
    {
        var reporter = await users.GetByIdAsync(reporterId, ct)
            ?? throw new NotFoundException("User not found.");

        // Domain checks the create rules.
        var incident = Incident.Create(request.Title, request.Category, request.Description, reporterId, Now);

        await incidents.AddAsync(incident, ct);
        await unitOfWork.SaveChangesAsync(ct);

        // After saving: start AI analysis in the background, clear the cache, tell the dashboard.
        await queue.EnqueueAsync(incident.Id, ct);
        cache.Invalidate();
        var dto = incident.ToDto(reporter.FullName);
        await notifier.IncidentCreatedAsync(dto, ct);
        return dto;
    }

    public async Task<IReadOnlyList<IncidentDto>> GetMineAsync(Guid reporterId, CancellationToken ct = default)
    {
        var list = await incidents.GetByReporterAsync(reporterId, ct);
        return list.Select(x => x.Incident.ToDto(x.ReporterName)).ToList();
    }

    public async Task<IReadOnlyList<IncidentDto>> SearchAsync(IncidentFilter filter, CancellationToken ct = default)
    {
        var list = await incidents.SearchAsync(filter, ct);
        return list.Select(x => x.Incident.ToDto(x.ReporterName)).ToList();
    }

    public async Task<IncidentDetailDto> GetByIdAsync(Guid id, CancellationToken ct = default)
    {
        var incident = await GetIncidentAsync(id, ct);
        var reporterName = await GetReporterNameAsync(incident.ReporterId, ct);
        return new IncidentDetailDto(incident.ToDto(reporterName), incident.Analysis?.ToDto());
    }

    public async Task<IncidentDto> ChangeStatusAsync(Guid id, IncidentStatus status, CancellationToken ct = default)
    {
        var incident = await GetIncidentAsync(id, ct);

        incident.ChangeStatus(status, Now); // domain rule: resolved can never be reopened

        await unitOfWork.SaveChangesAsync(ct);
        cache.Invalidate();
        var dto = incident.ToDto(await GetReporterNameAsync(incident.ReporterId, ct));
        await notifier.IncidentStatusChangedAsync(dto, ct);
        return dto;
    }

    // Called by the background worker. If the AI fails, the exception goes up and the worker retries.
    public async Task RunAnalysisAsync(Guid incidentId, CancellationToken ct = default)
    {
        var incident = await GetIncidentAsync(incidentId, ct);
        if (incident.AnalysisState == AnalysisState.Done)
            return;

        var result = await analyzer.AnalyzeAsync(incident, ct);
        var analysis = IncidentAnalysis.Create(incident.Id, result.Type, result.Severity, result.Reason,
            result.Steps, result.Sources, Now);

        incident.ApplyAnalysis(analysis, Now);
        await unitOfWork.SaveChangesAsync(ct);

        cache.Invalidate();
        await notifier.IncidentAnalyzedAsync(incident.ToDto(await GetReporterNameAsync(incident.ReporterId, ct)), ct);
    }

    // Called by the worker after the last retry failed.
    public async Task MarkAnalysisFailedAsync(Guid incidentId, CancellationToken ct = default)
    {
        var incident = await GetIncidentAsync(incidentId, ct);
        incident.MarkAnalysisFailed(Now);
        await unitOfWork.SaveChangesAsync(ct);
        await notifier.IncidentAnalyzedAsync(incident.ToDto(await GetReporterNameAsync(incident.ReporterId, ct)), ct);
    }

    private async Task<Incident> GetIncidentAsync(Guid id, CancellationToken ct) =>
        await incidents.GetByIdAsync(id, ct) ?? throw new NotFoundException("Report not found.");

    private async Task<string> GetReporterNameAsync(Guid reporterId, CancellationToken ct) =>
        (await users.GetByIdAsync(reporterId, ct))?.FullName ?? "Unknown";
}
