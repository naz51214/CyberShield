using System.Security.Cryptography;
using CyberShield.Application.Abstractions;
using CyberShield.Domain.Entities;
using CyberShield.Domain.Enums;
using CyberShield.Infrastructure.Persistence;

namespace CyberShield.Api.Infrastructure;

// Demo reports so the dashboard looks alive on the first run (only when "SeedDemoData": true
// and the Incidents table is empty). Demo employees get a random password nobody knows,
// so nobody can log in as them.
public static class DemoData
{
    private record Sample(string Title, IncidentCategory Category, string Description, string Type,
        Severity Severity, string Reason, string[] Steps, IncidentStatus Status, double DaysAgo);

    private static readonly Sample[] Samples =
    {
        new("Fake Microsoft 365 password reset", IncidentCategory.Phishing,
            "Email from 'IT-support@micros0ft-help.com' asked me to reset my password through a link.",
            "Credential phishing", Severity.High, "The sender domain imitates Microsoft and the link asks for login details.",
            new[] { "Block the sender domain on the mail gateway.", "Remove the email from all mailboxes.", "Remind staff never to enter passwords from email links." },
            IncidentStatus.Resolved, 9.2),
        new("CEO asks for urgent gift cards", IncidentCategory.Phishing,
            "WhatsApp-style email signed by the CEO asking me to buy 10 gift cards today and send the codes.",
            "CEO fraud", Severity.High, "Urgent payment request from a fake executive account.",
            new[] { "Do not buy or send anything.", "Confirm with the CEO by phone.", "Report the sender address to IT." },
            IncidentStatus.Resolved, 8.1),
        new("USB stick found in parking", IncidentCategory.Malware,
            "Found an unlabeled USB stick near the entrance. I did not plug it in.",
            "Possible malware device", Severity.Medium, "Unknown USB devices can carry malware.",
            new[] { "Hand the device to IT, do not plug it in.", "Check CCTV for who dropped it.", "Remind staff about USB policy." },
            IncidentStatus.Resolved, 7.4),
        new("Laptop stolen from car", IncidentCategory.LostDevice,
            "My work laptop was stolen from my car last night. It has the finance spreadsheets.",
            "Lost device with sensitive data", Severity.Critical, "A lost laptop with finance data may expose company information.",
            new[] { "Wipe the laptop remotely now.", "Reset the user's passwords and tokens.", "File a police report and inform management." },
            IncidentStatus.InProgress, 6.3),
        new("Invoice attachment with macro", IncidentCategory.Malware,
            "Supplier invoice email had a .docm attachment that asked to enable macros.",
            "Malware attachment", Severity.Critical, "Macro documents are a common way to install ransomware.",
            new[] { "Quarantine the email and attachment.", "Scan the PC of anyone who opened it.", "Block .docm attachments at the gateway." },
            IncidentStatus.Resolved, 5.6),
        new("Customer list shared on public link", IncidentCategory.DataLeak,
            "A spreadsheet with customer phone numbers was shared with 'Anyone with the link'.",
            "Data exposure", Severity.High, "Personal data is reachable by anyone with the link.",
            new[] { "Turn off public sharing now.", "Check the access log for outside views.", "Inform the data protection officer." },
            IncidentStatus.InProgress, 4.2),
        new("Bank details change request", IncidentCategory.Phishing,
            "Email from a 'supplier' asked us to pay invoices to a new bank account from now on.",
            "Payment fraud", Severity.High, "Bank detail changes by email are a common fraud.",
            new[] { "Call the supplier on a known number.", "Freeze payments to the new account.", "Warn the finance team." },
            IncidentStatus.Open, 3.1),
        new("Lost office access card", IncidentCategory.LostDevice,
            "I lost my office access card somewhere in the cafeteria.",
            "Lost access card", Severity.Low, "A lost card can let someone enter the office.",
            new[] { "Disable the card in the access system.", "Issue a new card.", "Check door logs for the old card." },
            IncidentStatus.Resolved, 2.7),
        new("Pop-up says PC is infected", IncidentCategory.Malware,
            "Browser pop-up says my computer has 5 viruses and asks me to call a phone number.",
            "Tech support scam", Severity.Medium, "Fake virus warnings try to get remote access or money.",
            new[] { "Close the browser, do not call the number.", "Run an antivirus scan.", "Clear browser notifications permission." },
            IncidentStatus.InProgress, 1.9),
        new("Parcel delivery SMS link", IncidentCategory.Phishing,
            "SMS said my parcel is held and I must pay a small fee through a short link.",
            "Smishing", Severity.Low, "Delivery fee messages are a known SMS phishing trick.",
            new[] { "Do not open the link.", "Delete the message.", "Report the number as spam." },
            IncidentStatus.Open, 1.2),
        new("Shared password in team chat", IncidentCategory.DataLeak,
            "A colleague posted the admin password for the HR system in the team chat.",
            "Credential exposure", Severity.Critical, "An admin password is visible to many people.",
            new[] { "Change the HR admin password now.", "Delete the chat message.", "Move shared passwords to a password manager." },
            IncidentStatus.Open, 0.6),
        new("Unknown login alert", IncidentCategory.Other,
            "I got an alert about a sign-in to my account from another country.",
            "Suspicious sign-in", Severity.Medium, "Someone may know the user's password.",
            new[] { "Reset the password.", "Turn on multi-factor authentication.", "Review recent account activity." },
            IncidentStatus.Open, 0.2),
    };

    public static async Task SeedAsync(AppDbContext db, IPasswordHasher hasher)
    {
        var now = DateTime.UtcNow;
        var names = new[] { ("Ayesha Khan", "ayesha.demo"), ("Bilal Ahmed", "bilal.demo"), ("Sara Malik", "sara.demo") };
        var employees = names.Select(n => User.Create(n.Item1, $"{n.Item2}@cybershield.local",
            hasher.Hash(Convert.ToBase64String(RandomNumberGenerator.GetBytes(24))), UserRole.Employee, now.AddDays(-12))).ToList();
        db.Users.AddRange(employees);

        for (var i = 0; i < Samples.Length; i++)
        {
            var s = Samples[i];
            var created = now.AddDays(-s.DaysAgo);
            var incident = Incident.Create(s.Title, s.Category, s.Description, employees[i % employees.Count].Id, created);
            var analysis = IncidentAnalysis.Create(incident.Id, s.Type, s.Severity, s.Reason, s.Steps, "Demo data", created.AddMinutes(1));
            incident.ApplyAnalysis(analysis, created.AddMinutes(1));

            if (s.Status != IncidentStatus.Open)
                incident.ChangeStatus(IncidentStatus.InProgress, created.AddHours(2));
            if (s.Status == IncidentStatus.Resolved)
                incident.ChangeStatus(IncidentStatus.Resolved, created.AddHours(20));

            db.Incidents.Add(incident);
        }

        await db.SaveChangesAsync();
    }
}
