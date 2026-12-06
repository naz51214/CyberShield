using CyberShield.Domain.Entities;
using CyberShield.Domain.Enums;
using CyberShield.Domain.Exceptions;

namespace CyberShield.Tests.Domain;

// Tests for the Incident business rules (create rules + ChangeStatus rule).
public class IncidentTests
{
    private static readonly DateTime Now = new(2026, 12, 6, 10, 0, 0, DateTimeKind.Utc);
    private static readonly Guid ReporterId = Guid.NewGuid();

    private static Incident NewIncident() =>
        Incident.Create("Suspicious email", IncidentCategory.Phishing, "Email asks for my password", ReporterId, Now);

    [Fact]
    public void Create_ValidData_StartsOpenAndPending()
    {
        var incident = NewIncident();

        Assert.NotEqual(Guid.Empty, incident.Id);
        Assert.Equal(IncidentStatus.Open, incident.Status);
        Assert.Equal(AnalysisState.Pending, incident.AnalysisState);
        Assert.Null(incident.Severity);
        Assert.Null(incident.ResolvedAt);
        Assert.Equal(Now, incident.CreatedAt);
    }

    [Fact]
    public void Create_TrimsTitleAndDescription()
    {
        var incident = Incident.Create("  Title  ", IncidentCategory.Other, "  Text  ", ReporterId, Now);

        Assert.Equal("Title", incident.Title);
        Assert.Equal("Text", incident.Description);
    }

    [Theory]
    [InlineData("")]
    [InlineData("   ")]
    public void Create_EmptyTitle_Throws(string title)
    {
        Assert.Throws<DomainException>(() =>
            Incident.Create(title, IncidentCategory.Phishing, "Description", ReporterId, Now));
    }

    [Fact]
    public void Create_EmptyDescription_Throws()
    {
        Assert.Throws<DomainException>(() =>
            Incident.Create("Title", IncidentCategory.Phishing, " ", ReporterId, Now));
    }

    [Fact]
    public void Create_TooLongTitle_Throws()
    {
        var title = new string('a', Incident.MaxTitleLength + 1);

        Assert.Throws<DomainException>(() =>
            Incident.Create(title, IncidentCategory.Phishing, "Description", ReporterId, Now));
    }

    [Fact]
    public void Create_EmptyReporter_Throws()
    {
        Assert.Throws<DomainException>(() =>
            Incident.Create("Title", IncidentCategory.Phishing, "Description", Guid.Empty, Now));
    }

    [Fact]
    public void ChangeStatus_OpenToInProgress_Works()
    {
        var incident = NewIncident();
        var later = Now.AddMinutes(5);

        incident.ChangeStatus(IncidentStatus.InProgress, later);

        Assert.Equal(IncidentStatus.InProgress, incident.Status);
        Assert.Equal(later, incident.UpdatedAt);
        Assert.Null(incident.ResolvedAt);
    }

    [Fact]
    public void ChangeStatus_ToResolved_SetsResolvedAt()
    {
        var incident = NewIncident();
        var later = Now.AddHours(1);

        incident.ChangeStatus(IncidentStatus.Resolved, later);

        Assert.Equal(IncidentStatus.Resolved, incident.Status);
        Assert.Equal(later, incident.ResolvedAt);
    }

    [Theory]
    [InlineData(IncidentStatus.Open)]
    [InlineData(IncidentStatus.InProgress)]
    public void ChangeStatus_ResolvedIncident_CannotBeReopened(IncidentStatus newStatus)
    {
        var incident = NewIncident();
        incident.ChangeStatus(IncidentStatus.Resolved, Now);

        var ex = Assert.Throws<DomainException>(() => incident.ChangeStatus(newStatus, Now.AddMinutes(1)));

        Assert.Contains("resolved", ex.Message, StringComparison.OrdinalIgnoreCase);
        Assert.Equal(IncidentStatus.Resolved, incident.Status);
    }

    [Fact]
    public void ChangeStatus_SameStatus_Throws()
    {
        var incident = NewIncident();

        Assert.Throws<DomainException>(() => incident.ChangeStatus(IncidentStatus.Open, Now));
    }

    [Fact]
    public void ApplyAnalysis_SetsSeverityAndDone()
    {
        var incident = NewIncident();
        var analysis = IncidentAnalysis.Create(incident.Id, "Phishing", Severity.High, "Fake login link",
            new[] { "Block sender", "Reset password", "Warn staff" }, "Section 2", Now);

        incident.ApplyAnalysis(analysis, Now.AddMinutes(1));

        Assert.Equal(Severity.High, incident.Severity);
        Assert.Equal(AnalysisState.Done, incident.AnalysisState);
        Assert.Same(analysis, incident.Analysis);
    }

    [Fact]
    public void ApplyAnalysis_OfAnotherIncident_Throws()
    {
        var incident = NewIncident();
        var analysis = IncidentAnalysis.Create(Guid.NewGuid(), "Phishing", Severity.Low, "Reason",
            new[] { "A", "B", "C" }, null, Now);

        Assert.Throws<DomainException>(() => incident.ApplyAnalysis(analysis, Now));
    }

    [Fact]
    public void MarkAnalysisFailed_SetsFailed()
    {
        var incident = NewIncident();

        incident.MarkAnalysisFailed(Now);

        Assert.Equal(AnalysisState.Failed, incident.AnalysisState);
        Assert.Null(incident.Severity);
    }
}
