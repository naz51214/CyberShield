using CyberShield.Application.Dtos;
using CyberShield.Domain.Enums;

namespace CyberShield.Infrastructure.Ai;

// Offline fallback: simple rules that look for typical phishing signs. Used when the AI is off or fails.
public static class RuleBasedPhishingChecker
{
    private static readonly (string Pattern, string Reason)[] Rules =
    {
        ("password", "Asks for a password or login details."),
        ("verify your account", "Asks you to verify your account."),
        ("urgent", "Creates urgency to make you act fast."),
        ("immediately", "Creates urgency to make you act fast."),
        ("suspended", "Threatens that your account will be suspended."),
        ("click here", "Pushes you to click a link."),
        ("http://", "Contains an insecure (http) link."),
        ("bit.ly", "Contains a shortened link that hides the real address."),
        ("gift card", "Asks for gift cards or payment."),
        ("bank", "Mentions bank or payment details."),
        ("invoice", "Contains an unexpected invoice."),
        (".exe", "Mentions an executable attachment."),
        ("lottery", "Promises a prize or lottery win."),
    };

    public static PhishingCheckResult Check(string emailText)
    {
        var lower = emailText.ToLowerInvariant();
        var reasons = Rules.Where(r => lower.Contains(r.Pattern)).Select(r => r.Reason).Distinct().ToList();
        var isPhishing = reasons.Count >= 2;
        var confidence = Math.Min(95, 30 + reasons.Count * 15);

        if (reasons.Count == 0)
            reasons.Add("No common phishing signs were found.");

        var firstLine = emailText.Split('\n', StringSplitOptions.RemoveEmptyEntries).FirstOrDefault()?.Trim() ?? "Email";
        var title = (isPhishing ? "Phishing email: " : "Suspicious email: ") + firstLine;
        if (title.Length > 100) title = title[..100];

        return new PhishingCheckResult(
            isPhishing,
            isPhishing ? confidence : 100 - confidence,
            reasons,
            isPhishing ? "Do not click links or reply. Report it and delete the email." : "Be careful. Report it if you are not sure.",
            title,
            IncidentCategory.Phishing,
            $"Reported email (offline check: {string.Join(" ", reasons)})\n\n{Truncate(emailText, 1500)}",
            Array.Empty<string>(),
            UsedFallback: true);
    }

    private static string Truncate(string s, int max) => s.Length <= max ? s : s[..max] + "...";
}
