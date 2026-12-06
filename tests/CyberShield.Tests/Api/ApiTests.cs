using System.Net;
using System.Net.Http.Headers;
using System.Net.Http.Json;
using CyberShield.Application.Dtos;
using CyberShield.Domain.Enums;
using System.Text.Json;
using System.Text.Json.Serialization;

namespace CyberShield.Tests.Api;

// API tests: real HTTP requests to the API running in memory.
// They prove the security rules: no token = 401, wrong role = 403, resolved cannot reopen = 400.
public class ApiTests(ApiFactory factory) : IClassFixture<ApiFactory>
{
    private readonly HttpClient _client = factory.CreateClient();

    // Same JSON rules as the API: camelCase and enums as text.
    private static readonly JsonSerializerOptions Json = new(JsonSerializerDefaults.Web) { Converters = { new JsonStringEnumConverter() } };

    private async Task<string> RegisterEmployeeAsync()
    {
        var email = $"emp-{Guid.NewGuid():N}@test.local";
        var response = await _client.PostAsJsonAsync("/api/auth/register", new RegisterRequest("Test Employee", email, "Password123"));
        response.EnsureSuccessStatusCode();
        return (await response.Content.ReadFromJsonAsync<AuthResponse>(Json))!.Token;
    }

    private async Task<string> LoginAdminAsync()
    {
        await factory.SeedAdminAsync();
        var response = await _client.PostAsJsonAsync("/api/auth/login", new LoginRequest(ApiFactory.AdminEmail, ApiFactory.AdminPassword));
        response.EnsureSuccessStatusCode();
        return (await response.Content.ReadFromJsonAsync<AuthResponse>(Json))!.Token;
    }

    private static HttpRequestMessage Request(HttpMethod method, string url, string token, object? body = null)
    {
        var request = new HttpRequestMessage(method, url);
        request.Headers.Authorization = new AuthenticationHeaderValue("Bearer", token);
        if (body is not null) request.Content = JsonContent.Create(body, body.GetType(), options: Json);
        return request;
    }

    [Theory]
    [InlineData("/api/incidents/mine")]
    [InlineData("/api/incidents")]
    [InlineData("/api/dashboard/summary")]
    [InlineData("/api/policy")]
    public async Task NoToken_Returns401(string url)
    {
        var response = await _client.GetAsync(url);

        Assert.Equal(HttpStatusCode.Unauthorized, response.StatusCode);
    }

    [Theory]
    [InlineData("/api/incidents")]
    [InlineData("/api/dashboard/summary")]
    [InlineData("/api/policy")]
    public async Task EmployeeOnAdminRoute_Returns403(string url)
    {
        var token = await RegisterEmployeeAsync();

        var response = await _client.SendAsync(Request(HttpMethod.Get, url, token));

        Assert.Equal(HttpStatusCode.Forbidden, response.StatusCode);
    }

    [Fact]
    public async Task AdminOnEmployeeRoute_Returns403()
    {
        var token = await LoginAdminAsync();

        var response = await _client.SendAsync(Request(HttpMethod.Get, "/api/incidents/mine", token));

        Assert.Equal(HttpStatusCode.Forbidden, response.StatusCode);
    }

    [Fact]
    public async Task Register_CannotChooseAdminRole()
    {
        // Extra "role" field is ignored: sign up always creates an Employee.
        var response = await _client.PostAsJsonAsync("/api/auth/register",
            new { fullName = "Hacker", email = $"h-{Guid.NewGuid():N}@test.local", password = "Password123", role = "Admin" });
        var auth = await response.Content.ReadFromJsonAsync<AuthResponse>(Json);

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        Assert.Equal("Employee", auth!.Role);
    }

    [Fact]
    public async Task Login_WrongPassword_Returns401()
    {
        await factory.SeedAdminAsync();

        var response = await _client.PostAsJsonAsync("/api/auth/login", new LoginRequest(ApiFactory.AdminEmail, "wrong-password"));

        Assert.Equal(HttpStatusCode.Unauthorized, response.StatusCode);
    }

    [Fact]
    public async Task ResolvedReport_CannotBeReopened_Returns400()
    {
        var employee = await RegisterEmployeeAsync();
        var admin = await LoginAdminAsync();

        var created = await _client.SendAsync(Request(HttpMethod.Post, "/api/incidents", employee,
            new CreateIncidentRequest("Fake bank email", IncidentCategory.Phishing, "Asked for my PIN")));
        Assert.Equal(HttpStatusCode.Created, created.StatusCode);
        var incident = (await created.Content.ReadFromJsonAsync<IncidentDto>(Json))!;

        var resolve = await _client.SendAsync(Request(HttpMethod.Put, $"/api/incidents/{incident.Id}/status", admin,
            new ChangeStatusRequest(IncidentStatus.Resolved)));
        Assert.Equal(HttpStatusCode.OK, resolve.StatusCode);

        var reopen = await _client.SendAsync(Request(HttpMethod.Put, $"/api/incidents/{incident.Id}/status", admin,
            new ChangeStatusRequest(IncidentStatus.Open)));
        Assert.Equal(HttpStatusCode.BadRequest, reopen.StatusCode);
    }

    [Fact]
    public async Task Employee_SeesOwnReport_AdminSeesItInSummary()
    {
        var employee = await RegisterEmployeeAsync();
        var admin = await LoginAdminAsync();

        await _client.SendAsync(Request(HttpMethod.Post, "/api/incidents", employee,
            new CreateIncidentRequest("Lost phone", IncidentCategory.LostDevice, "Lost in the bus")));

        var mine = await (await _client.SendAsync(Request(HttpMethod.Get, "/api/incidents/mine", employee)))
            .Content.ReadFromJsonAsync<List<IncidentDto>>(Json);
        var summary = await _client.SendAsync(Request(HttpMethod.Get, "/api/dashboard/summary", admin));

        Assert.Single(mine!);
        Assert.Equal(HttpStatusCode.OK, summary.StatusCode);
    }

    [Fact]
    public async Task PhishingCheck_WorksOffline()
    {
        var employee = await RegisterEmployeeAsync();

        var response = await _client.SendAsync(Request(HttpMethod.Post, "/api/checks", employee,
            new PhishingCheckRequest("URGENT: click here and enter your password immediately")));
        var result = await response.Content.ReadFromJsonAsync<PhishingCheckResult>(Json);

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        Assert.True(result!.IsPhishing);
    }
}
