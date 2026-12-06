using CyberShield.Application.Dtos;
using CyberShield.Domain.Entities;

namespace CyberShield.Application.Services;

// Turns domain entities into DTOs. Kept in one place so every service returns the same shape.
public static class IncidentMapper
{
    public static IncidentDto ToDto(this Incident i, string reporterName) => new(
        i.Id, i.Title, i.Category, i.Description, i.Status, i.Severity, i.AnalysisState,
        i.ReporterId, reporterName, i.CreatedAt, i.UpdatedAt, i.ResolvedAt);

    public static AnalysisDto ToDto(this IncidentAnalysis a) => new(
        a.Type, a.Severity, a.Reason, new[] { a.Step1, a.Step2, a.Step3 }, a.Sources, a.CreatedAt);
}
