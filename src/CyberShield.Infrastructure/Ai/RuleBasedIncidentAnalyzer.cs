using CyberShield.Application.Abstractions;
using CyberShield.Domain.Entities;
using CyberShield.Domain.Enums;

namespace CyberShield.Infrastructure.Ai;

// Offline fallback analysis by category. Used when no AI key is configured.
public static class RuleBasedIncidentAnalyzer
{
    public static AnalysisResult Analyze(Incident incident) => incident.Category switch
    {
        IncidentCategory.Phishing => new("Phishing", Severity.High, "Phishing can steal passwords. (Offline rule)",
            new[] { "Block the sender and remove the email from all mailboxes.", "Reset the password of anyone who clicked the link.", "Warn staff about this email." }, "Offline rules"),
        IncidentCategory.Malware => new("Malware", Severity.Critical, "Malware can spread to other computers. (Offline rule)",
            new[] { "Disconnect the device from the network.", "Run a full antivirus scan.", "Restore from a clean backup if needed." }, "Offline rules"),
        IncidentCategory.DataLeak => new("Data leak", Severity.Critical, "Company data may be exposed. (Offline rule)",
            new[] { "Find out which data was exposed.", "Remove access to the leaked data.", "Inform management and affected people." }, "Offline rules"),
        IncidentCategory.LostDevice => new("Lost device", Severity.Medium, "A lost device may hold company data. (Offline rule)",
            new[] { "Lock or wipe the device remotely.", "Reset the user's passwords.", "Record the device as lost." }, "Offline rules"),
        _ => new("Other", Severity.Low, "General security report. (Offline rule)",
            new[] { "Contact the reporter for more details.", "Check the affected system.", "Decide if more action is needed." }, "Offline rules")
    };
}
