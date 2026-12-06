using CyberShield.Domain.Enums;

namespace CyberShield.Application.Dtos;

public record PhishingCheckRequest(string EmailText);

// AI answer for "is this email phishing?". The Suggested* fields fill the report form.
// Sources shows which policy sections the AI used (proof that RAG works).
public record PhishingCheckResult(
    bool IsPhishing,
    int Confidence,
    IReadOnlyList<string> Reasons,
    string RecommendedAction,
    string SuggestedTitle,
    IncidentCategory SuggestedCategory,
    string SuggestedDescription,
    IReadOnlyList<string> Sources,
    bool UsedFallback);
