using CyberShield.Application.Common;
using CyberShield.Application.Dtos;
using CyberShield.Application.Services;
using CyberShield.Domain.Entities;
using CyberShield.Domain.Enums;
using CyberShield.Domain.Exceptions;

namespace CyberShield.Tests.Application;

// Service tests with fakes (no database, no AI).
public class ServiceTests
{
    private readonly FakeUserRepository _users = new();
    private readonly FakeIncidentRepository _incidents = new();
    private readonly FakeUnitOfWork _uow = new();
    private readonly FakeQueue _queue = new();
    private readonly FakeNotifier _notifier = new();
    private readonly FakeCache _cache = new();

    private AuthService Auth() => new(_users, _uow, new FakeHasher(), new FakeTokenService(), TimeProvider.System);

    private ReportService Reports() => new(_incidents, _users, _uow, new FakePhishingChecker(), new FakeAnalyzer(),
        _queue, _notifier, _cache, TimeProvider.System);

    private User AddEmployee()
    {
        var user = User.Create("Ali", "ali@test.com", "hashed:Password123", UserRole.Employee, DateTime.UtcNow);
        _users.Users.Add(user);
        return user;
    }

    [Fact]
    public async Task Register_AlwaysCreatesEmployee()
    {
        var response = await Auth().RegisterAsync(new RegisterRequest("Sara", "sara@test.com", "Password123"));

        Assert.Equal("Employee", response.Role);
        Assert.Equal(UserRole.Employee, _users.Users.Single().Role);
    }

    [Fact]
    public async Task Register_DuplicateEmail_Throws()
    {
        AddEmployee();
        await Assert.ThrowsAsync<ConflictException>(() =>
            Auth().RegisterAsync(new RegisterRequest("Ali 2", "ALI@test.com", "Password123")));
    }

    [Fact]
    public async Task Login_WrongPassword_Throws()
    {
        AddEmployee();
        await Assert.ThrowsAsync<InvalidCredentialsException>(() =>
            Auth().LoginAsync(new LoginRequest("ali@test.com", "wrong")));
    }

    [Fact]
    public async Task CreateReport_SavesQueuesNotifiesAndClearsCache()
    {
        var user = AddEmployee();

        var dto = await Reports().CreateAsync(user.Id, new CreateIncidentRequest("Title", IncidentCategory.Phishing, "Text"));

        Assert.Single(_incidents.Incidents);
        Assert.Equal(dto.Id, _queue.Items.Single());
        Assert.Contains("IncidentCreated", _notifier.Events);
        Assert.Equal(1, _cache.Invalidations);
    }

    [Fact]
    public async Task RunAnalysis_AppliesSeverity()
    {
        var user = AddEmployee();
        var dto = await Reports().CreateAsync(user.Id, new CreateIncidentRequest("Title", IncidentCategory.Phishing, "Text"));

        await Reports().RunAnalysisAsync(dto.Id);

        var incident = _incidents.Incidents.Single();
        Assert.Equal(AnalysisState.Done, incident.AnalysisState);
        Assert.Equal(Severity.Critical, incident.Severity);
        Assert.Contains("IncidentAnalyzed", _notifier.Events);
    }

    [Fact]
    public async Task ChangeStatus_ResolvedCannotReopen()
    {
        var user = AddEmployee();
        var dto = await Reports().CreateAsync(user.Id, new CreateIncidentRequest("Title", IncidentCategory.Phishing, "Text"));
        await Reports().ChangeStatusAsync(dto.Id, IncidentStatus.Resolved);

        await Assert.ThrowsAsync<DomainException>(() => Reports().ChangeStatusAsync(dto.Id, IncidentStatus.Open));
    }

    [Fact]
    public async Task ChangeStatus_UnknownReport_ThrowsNotFound()
    {
        await Assert.ThrowsAsync<NotFoundException>(() => Reports().ChangeStatusAsync(Guid.NewGuid(), IncidentStatus.Resolved));
    }
}
