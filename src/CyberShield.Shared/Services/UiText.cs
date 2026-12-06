using CyberShield.Domain.Enums;

namespace CyberShield.Shared.Services;

// Friendly labels and CSS classes for enums, used by many screens.
public static class UiText
{
    public static string Label(IncidentStatus s) => s switch
    {
        IncidentStatus.InProgress => "In progress",
        _ => s.ToString()
    };

    public static string Label(IncidentCategory c) => c switch
    {
        IncidentCategory.DataLeak => "Data leak",
        IncidentCategory.LostDevice => "Lost device",
        _ => c.ToString()
    };

    public static string Css(IncidentStatus s) => s.ToString().ToLowerInvariant();
    public static string Css(Severity s) => s.ToString().ToLowerInvariant();

    public static string Ago(DateTime utc)
    {
        var span = DateTime.UtcNow - DateTime.SpecifyKind(utc, DateTimeKind.Utc);
        if (span.TotalMinutes < 1) return "just now";
        if (span.TotalMinutes < 60) return $"{(int)span.TotalMinutes} min ago";
        if (span.TotalHours < 24) return $"{(int)span.TotalHours} h ago";
        if (span.TotalDays < 7) return $"{(int)span.TotalDays} d ago";
        return utc.ToLocalTime().ToString("dd MMM yyyy");
    }

    public static string Local(DateTime utc) =>
        DateTime.SpecifyKind(utc, DateTimeKind.Utc).ToLocalTime().ToString("dd MMM yyyy, HH:mm");
}
