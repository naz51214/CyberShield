using System.Text.RegularExpressions;
using CyberShield.Application.Dtos;
using CyberShield.Domain.Enums;

namespace CyberShield.Infrastructure.Ai;

// Offline fallback when the AI is off or fails. It reads the email like a security person would:
// who is it from, does the sender domain fake a known brand, what does it ask for, how urgent is it.
// Then it writes a clean title, category and description for the report form.
public static partial class RuleBasedPhishingChecker
{
    // Brands that phishing emails often pretend to be. Key = how it appears in a domain.
    private static readonly (string Key, string Name)[] Brands =
    {
        ("microsoft", "Microsoft"), ("office365", "Microsoft 365"), ("outlook", "Outlook"), ("paypal", "PayPal"),
        ("google", "Google"), ("apple", "Apple"), ("amazon", "Amazon"), ("netflix", "Netflix"), ("dhl", "DHL"),
        ("fedex", "FedEx"), ("linkedin", "LinkedIn"), ("facebook", "Facebook"), ("whatsapp", "WhatsApp"),
        ("hbl", "HBL"), ("meezan", "Meezan Bank"), ("jazzcash", "JazzCash"), ("easypaisa", "Easypaisa"), ("bank", "a bank")
    };

    private static readonly (string[] Words, string Reason, int Weight)[] Signs =
    {
        (new[] { "password", "login", "log in", "sign in", "verify your account", "credentials", "otp", "pin" }, "Asks for a password, PIN or login details.", 3),
        (new[] { "urgent", "immediately", "within 24 hours", "right away", "act now", "final notice" }, "Pushes you to act fast (urgency).", 2),
        (new[] { "suspended", "locked", "deactivated", "disabled", "unusual activity" }, "Threatens that your account will be blocked.", 2),
        (new[] { "click here", "click the link", "follow the link", "open the link" }, "Pushes you to click a link.", 1),
        (new[] { "bit.ly", "tinyurl", "t.co/", "is.gd" }, "Uses a short link that hides the real address.", 2),
        (new[] { "gift card", "wire transfer", "bank details", "new account number", "payment", "invoice" }, "Asks for money, payment or bank changes.", 2),
        (new[] { ".exe", ".zip", ".docm", ".xlsm", "enable macros", "attachment" }, "Has a risky attachment or asks to enable macros.", 2),
        (new[] { "lottery", "you have won", "prize", "inheritance" }, "Promises a prize or money.", 2),
        (new[] { "dear customer", "dear user", "dear employee" }, "Uses a generic greeting instead of your name.", 1),
    };

    public static PhishingCheckResult Check(string emailText)
    {
        var text = emailText.Replace("\r\n", "\n");
        var lower = text.ToLowerInvariant();
        var sender = SenderRegex().Match(text) is { Success: true } s ? s.Groups[1].Value.Trim() : null;
        var subject = SubjectRegex().Match(text) is { Success: true } m ? m.Groups[1].Value.Trim() : null;
        var senderDomain = sender is not null && DomainRegex().Match(sender) is { Success: true } d ? d.Groups[1].Value.ToLowerInvariant() : null;

        var reasons = new List<string>();
        var score = 0;

        // 1) Fake brand in the sender domain, e.g. "micros0ft-helpdesk.com" (0 instead of o).
        string? fakeBrand = null;
        if (senderDomain is not null)
        {
            var normalized = senderDomain.Replace('0', 'o').Replace('1', 'l').Replace("rn", "m");
            foreach (var (key, name) in Brands)
            {
                if (!normalized.Contains(key)) continue;
                var official = senderDomain == $"{key}.com" || senderDomain.EndsWith($".{key}.com");
                if (!official)
                {
                    fakeBrand = name;
                    score += senderDomain.Contains(key) ? 3 : 4; // look-alike letters are worse
                    reasons.Add($"Sender domain \"{senderDomain}\" pretends to be {name}.");
                }
                break;
            }
        }

        // 2) Insecure link.
        if (lower.Contains("http://"))
        {
            score += 1;
            reasons.Add("Contains an insecure (http) link.");
        }

        // 3) Content signs.
        var asksCredentials = false;
        var asksMoney = false;
        var hasAttachment = false;
        foreach (var (words, reason, weight) in Signs)
        {
            if (!words.Any(lower.Contains)) continue;
            score += weight;
            reasons.Add(reason);
            asksCredentials |= reason.StartsWith("Asks for a password");
            asksMoney |= reason.StartsWith("Asks for money");
            hasAttachment |= reason.StartsWith("Has a risky attachment");
        }

        var isPhishing = score >= 4;
        var confidence = isPhishing ? Math.Min(97, 55 + score * 5) : Math.Max(55, 90 - score * 10);
        if (reasons.Count == 0) reasons.Add("No common phishing signs were found.");

        // Kind of attack -> title and category.
        var (kind, category) = hasAttachment ? ("Malware attachment", IncidentCategory.Malware)
            : asksMoney ? ("Payment fraud", IncidentCategory.Phishing)
            : asksCredentials ? ("Credential phishing", IncidentCategory.Phishing)
            : isPhishing ? ("Phishing email", IncidentCategory.Phishing)
            : ("Suspicious email", IncidentCategory.Other);

        var about = fakeBrand is not null
            ? $"fake {fakeBrand}{(lower.Contains("support") || lower.Contains("helpdesk") || lower.Contains("it team") ? " IT support" : "")}"
            : subject ?? (sender is not null ? $"email from {sender}" : "reported email");
        var title = Shorten($"{kind}: {about}", 120);

        var description =
            $"{(isPhishing ? "Likely phishing" : "Possibly suspicious")} email" +
            $"{(sender is not null ? $" from {sender}" : "")}" +
            $"{(subject is not null ? $" with the subject \"{subject}\"" : "")}.\n" +
            $"\nWarning signs:\n{string.Join("\n", reasons.Select(r => "- " + r))}\n\n" +
            "I did not click any link or reply.";

        return new PhishingCheckResult(
            isPhishing,
            confidence,
            reasons,
            isPhishing
                ? "Do not click links, open attachments or reply. Send this report, then delete the email."
                : "Be careful. If you are not sure, send the report and let the security team check it.",
            title,
            category,
            description,
            Array.Empty<string>(),
            UsedFallback: true);
    }

    private static string Shorten(string s, int max) => s.Length <= max ? s : s[..(max - 3)].TrimEnd() + "...";

    [GeneratedRegex(@"^\s*from\s*:\s*(.+)$", RegexOptions.IgnoreCase | RegexOptions.Multiline)]
    private static partial Regex SenderRegex();

    [GeneratedRegex(@"^\s*subject\s*:\s*(.+)$", RegexOptions.IgnoreCase | RegexOptions.Multiline)]
    private static partial Regex SubjectRegex();

    [GeneratedRegex(@"@([a-z0-9.\-]+\.[a-z]{2,})", RegexOptions.IgnoreCase)]
    private static partial Regex DomainRegex();
}
