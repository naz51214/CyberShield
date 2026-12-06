using CyberShield.Domain.Enums;
using CyberShield.Domain.Exceptions;

namespace CyberShield.Domain.Entities;

// The AI result for one incident: type, severity, reason and exactly 3 steps for the admin.
public class IncidentAnalysis
{
    private IncidentAnalysis() { } // EF Core needs an empty constructor

    public Guid Id { get; private set; }
    public Guid IncidentId { get; private set; }
    public string Type { get; private set; } = string.Empty;
    public Severity Severity { get; private set; }
    public string Reason { get; private set; } = string.Empty;
    public string Step1 { get; private set; } = string.Empty;
    public string Step2 { get; private set; } = string.Empty;
    public string Step3 { get; private set; } = string.Empty;
    public string Sources { get; private set; } = string.Empty; // policy sections the AI used (proof of RAG)
    public DateTime CreatedAt { get; private set; }

    // Business rule: an analysis must have exactly 3 non-empty steps.
    public static IncidentAnalysis Create(Guid incidentId, string type, Severity severity,
        string reason, IReadOnlyList<string> steps, string? sources, DateTime now)
    {
        if (incidentId == Guid.Empty)
            throw new DomainException("Incident is required.");

        if (steps is null || steps.Count != 3 || steps.Any(string.IsNullOrWhiteSpace))
            throw new DomainException("An analysis needs exactly 3 non-empty steps.");

        if (string.IsNullOrWhiteSpace(type))
            throw new DomainException("Type is required.");

        if (string.IsNullOrWhiteSpace(reason))
            throw new DomainException("Reason is required.");

        return new IncidentAnalysis
        {
            Id = Guid.NewGuid(),
            IncidentId = incidentId,
            Type = type.Trim(),
            Severity = severity,
            Reason = reason.Trim(),
            Step1 = steps[0].Trim(),
            Step2 = steps[1].Trim(),
            Step3 = steps[2].Trim(),
            Sources = sources ?? string.Empty,
            CreatedAt = now
        };
    }
}
