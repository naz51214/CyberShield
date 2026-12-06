using CyberShield.Domain.Entities;
using CyberShield.Domain.Enums;
using CyberShield.Domain.Exceptions;

namespace CyberShield.Tests.Domain;

// Tests for the "exactly 3 steps" analysis rule.
public class IncidentAnalysisTests
{
    private static readonly DateTime Now = new(2026, 12, 6, 10, 0, 0, DateTimeKind.Utc);

    [Fact]
    public void Create_ThreeSteps_Works()
    {
        var analysis = IncidentAnalysis.Create(Guid.NewGuid(), "Phishing", Severity.Critical, "Reason",
            new[] { " Step one ", "Step two", "Step three" }, "Section 1", Now);

        Assert.Equal("Step one", analysis.Step1);
        Assert.Equal("Step two", analysis.Step2);
        Assert.Equal("Step three", analysis.Step3);
        Assert.Equal(Severity.Critical, analysis.Severity);
    }

    [Theory]
    [InlineData(0)]
    [InlineData(2)]
    [InlineData(4)]
    public void Create_NotThreeSteps_Throws(int count)
    {
        var steps = Enumerable.Range(1, count).Select(i => $"Step {i}").ToArray();

        Assert.Throws<DomainException>(() =>
            IncidentAnalysis.Create(Guid.NewGuid(), "Phishing", Severity.Low, "Reason", steps, null, Now));
    }

    [Fact]
    public void Create_EmptyStep_Throws()
    {
        Assert.Throws<DomainException>(() =>
            IncidentAnalysis.Create(Guid.NewGuid(), "Phishing", Severity.Low, "Reason",
                new[] { "A", " ", "C" }, null, Now));
    }

    [Fact]
    public void Create_EmptyType_Throws()
    {
        Assert.Throws<DomainException>(() =>
            IncidentAnalysis.Create(Guid.NewGuid(), "", Severity.Low, "Reason",
                new[] { "A", "B", "C" }, null, Now));
    }
}
