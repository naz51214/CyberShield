using CyberShield.Domain.Enums;
using CyberShield.Domain.Exceptions;

namespace CyberShield.Domain.Entities;

// Incident = one security report sent by an employee.
// All business rules live inside this class (rich domain model), so no other layer can break them.
public class Incident
{
    public const int MaxTitleLength = 200;
    public const int MaxDescriptionLength = 5000;

    private Incident() { } // EF Core needs an empty constructor

    public Guid Id { get; private set; }
    public string Title { get; private set; } = string.Empty;
    public IncidentCategory Category { get; private set; }
    public string Description { get; private set; } = string.Empty;
    public IncidentStatus Status { get; private set; }
    public Severity? Severity { get; private set; }            // empty until the AI analysis is done
    public AnalysisState AnalysisState { get; private set; }
    public Guid ReporterId { get; private set; }
    public DateTime CreatedAt { get; private set; }
    public DateTime UpdatedAt { get; private set; }
    public DateTime? ResolvedAt { get; private set; }
    public IncidentAnalysis? Analysis { get; private set; }

    // Factory method: the only way to create a valid incident.
    public static Incident Create(string title, IncidentCategory category, string description, Guid reporterId, DateTime now)
    {
        if (string.IsNullOrWhiteSpace(title))
            throw new DomainException("Title is required.");

        if (title.Trim().Length > MaxTitleLength)
            throw new DomainException($"Title can have at most {MaxTitleLength} characters.");

        if (string.IsNullOrWhiteSpace(description))
            throw new DomainException("Description is required.");

        if (description.Trim().Length > MaxDescriptionLength)
            throw new DomainException($"Description can have at most {MaxDescriptionLength} characters.");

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

    // Business rule: a resolved report can never be reopened or changed.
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

    // Called by the background worker when the AI analysis succeeds.
    public void ApplyAnalysis(IncidentAnalysis analysis, DateTime now)
    {
        if (analysis is null)
            throw new DomainException("Analysis is required.");

        if (analysis.IncidentId != Id)
            throw new DomainException("The analysis belongs to another incident.");

        Analysis = analysis;
        Severity = analysis.Severity;
        AnalysisState = AnalysisState.Done;
        UpdatedAt = now;
    }

    // Called by the background worker when all retries failed.
    public void MarkAnalysisFailed(DateTime now)
    {
        AnalysisState = AnalysisState.Failed;
        UpdatedAt = now;
    }
}
