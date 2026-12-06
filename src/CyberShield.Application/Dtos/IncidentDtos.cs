using CyberShield.Domain.Enums;

namespace CyberShield.Application.Dtos;

public record CreateIncidentRequest(string Title, IncidentCategory Category, string Description);

public record ChangeStatusRequest(IncidentStatus Status);

// Optional filters for the admin table. Null means "no filter".
public record IncidentFilter(IncidentStatus? Status = null, Severity? Severity = null,
    IncidentCategory? Category = null, string? Search = null);

public record IncidentDto(
    Guid Id,
    string Title,
    IncidentCategory Category,
    string Description,
    IncidentStatus Status,
    Severity? Severity,
    AnalysisState AnalysisState,
    Guid ReporterId,
    string ReporterName,
    DateTime CreatedAt,
    DateTime UpdatedAt,
    DateTime? ResolvedAt);

public record AnalysisDto(string Type, Severity Severity, string Reason, IReadOnlyList<string> Steps,
    string Sources, DateTime CreatedAt);

public record IncidentDetailDto(IncidentDto Incident, AnalysisDto? Analysis);
