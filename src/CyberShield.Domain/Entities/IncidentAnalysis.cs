using CyberShield.Domain.Enums;
using CyberShield.Domain.Exceptions;

namespace CyberShield.Domain.Entities;

public class IncidentAnalysis
{
    private IncidentAnalysis() { }

    public Guid Id { get; private set; }
    public Guid IncidentId { get; private set; }
    public string Type { get; private set; } = string.Empty;
    public Severity Severity { get; private set; }
    public string Reason { get; private set; } = string.Empty;
    public string Step1 { get; private set; } = string.Empty;
    public string Step2 { get; private set; } = string.Empty;
    public string Step3 { get; private set; } = string.Empty;
    public string SourceChunkIds { get; private set; } = string.Empty;
    public DateTime CreatedAt { get; private set; }

    public static IncidentAnalysis Create(Guid incidentId, string type, Severity severity,
        string reason, IReadOnlyList<string> steps, string sourceChunkIds, DateTime now)
    {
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
            Step1 = steps[0],
            Step2 = steps[1],
            Step3 = steps[2],
            SourceChunkIds = sourceChunkIds ?? string.Empty,
            CreatedAt = now
        };
    }
}
