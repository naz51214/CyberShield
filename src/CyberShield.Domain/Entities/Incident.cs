using CyberShield.Domain.Enums;
using CyberShield.Domain.Exceptions;

namespace CyberShield.Domain.Entities;

public class Incident
{
    private Incident() { }

    public Guid Id { get; private set; }
    public string Title { get; private set; } = string.Empty;
    public IncidentCategory Category { get; private set; }
    public string Description { get; private set; } = string.Empty;
    public IncidentStatus Status { get; private set; }
    public Severity? Severity { get; private set; }
    public AnalysisState AnalysisState { get; private set; }
    public Guid ReporterId { get; private set; }
    public DateTime CreatedAt { get; private set; }
    public DateTime UpdatedAt { get; private set; }
    public DateTime? ResolvedAt { get; private set; }
    public IncidentAnalysis? Analysis { get; private set; }

    public static Incident Create(string title, IncidentCategory category, string description, Guid reporterId, DateTime now)
    {
        if (string.IsNullOrWhiteSpace(title))
            throw new DomainException("Title is required.");

        if (string.IsNullOrWhiteSpace(description))
            throw new DomainException("Description is required.");

        if (reporterId == Guid.Empty)
            throw new DomainException("Reporter is required.");

        return new Incident
        {
            Id = Guid.NewGuid(),
            Title = title.Trim(),
            Category = category,
            Description = description.Trim(),
            Status = IncidentStatus.Open,
            AnalysisState = AnalysisState.Pending,
            ReporterId = reporterId,
            CreatedAt = now,
            UpdatedAt = now
        };
    }

    public void ChangeStatus(IncidentStatus newStatus, DateTime now)
    {
        if (Status == IncidentStatus.Resolved)
            throw new DomainException("A resolved incident cannot be reopened or changed.");

        if (newStatus == Status)
            throw new DomainException($"The incident is already {Status}.");

        Status = newStatus;
        UpdatedAt = now;

        if (newStatus == IncidentStatus.Resolved)
            ResolvedAt = now;
    }

    public void ApplyAnalysis(Severity severity, DateTime now)
    {
        Severity = severity;
        AnalysisState = AnalysisState.Done;
        UpdatedAt = now;
    }

    public void MarkAnalysisFailed(DateTime now)
    {
        AnalysisState = AnalysisState.Failed;
        UpdatedAt = now;
    }
}
