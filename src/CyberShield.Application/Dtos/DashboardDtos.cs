namespace CyberShield.Application.Dtos;

// Numbers for the 4 dashboard cards and the severity chart.
public record DashboardSummaryDto(
    int Total,
    int Open,
    int Critical,
    int Resolved,
    IReadOnlyDictionary<string, int> BySeverity,
    DateTime GeneratedAt);
