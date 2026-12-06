using System.Net;
using System.Net.Http.Headers;
using System.Net.Http.Json;
using System.Text.Json;
using System.Text.Json.Serialization;
using CyberShield.Application.Dtos;
using CyberShield.Domain.Enums;

namespace CyberShield.Shared.Services;

// Error from the API with a friendly message (the "detail" of ProblemDetails).
public class ApiException(string message, HttpStatusCode status) : Exception(message)
{
    public HttpStatusCode Status { get; } = status;
}

// Typed HttpClient: one method per API endpoint. Screens never build URLs or JSON themselves.
public class CyberShieldApi(HttpClient http, AuthSession session)
{
    // The API sends enums as text ("Open", "Critical"), so the client reads them the same way.
    public static readonly JsonSerializerOptions Json = new(JsonSerializerDefaults.Web)
    {
        Converters = { new JsonStringEnumConverter() }
    };

    // ---- Auth (public)
    public Task<AuthResponse> RegisterAsync(RegisterRequest r) => SendAsync<AuthResponse>(HttpMethod.Post, "api/auth/register", r);
    public Task<AuthResponse> LoginAsync(LoginRequest r) => SendAsync<AuthResponse>(HttpMethod.Post, "api/auth/login", r);

    // ---- Employee
    public Task<PhishingCheckResult> CheckEmailAsync(string emailText) =>
        SendAsync<PhishingCheckResult>(HttpMethod.Post, "api/checks", new PhishingCheckRequest(emailText));
    public Task<IncidentDto> CreateIncidentAsync(CreateIncidentRequest r) => SendAsync<IncidentDto>(HttpMethod.Post, "api/incidents", r);
    public Task<List<IncidentDto>> GetMyIncidentsAsync() => SendAsync<List<IncidentDto>>(HttpMethod.Get, "api/incidents/mine");

    // ---- Admin
    public Task<List<IncidentDto>> SearchIncidentsAsync(IncidentFilter f)
    {
        var query = new List<string>();
        if (f.Status is { } s) query.Add($"status={s}");
        if (f.Severity is { } v) query.Add($"severity={v}");
        if (f.Category is { } c) query.Add($"category={c}");
        if (!string.IsNullOrWhiteSpace(f.Search)) query.Add($"search={Uri.EscapeDataString(f.Search)}");
        var url = "api/incidents" + (query.Count > 0 ? "?" + string.Join("&", query) : "");
        return SendAsync<List<IncidentDto>>(HttpMethod.Get, url);
    }
    public Task<IncidentDetailDto> GetIncidentAsync(Guid id) => SendAsync<IncidentDetailDto>(HttpMethod.Get, $"api/incidents/{id}");
    public Task<IncidentDto> ChangeStatusAsync(Guid id, IncidentStatus status) =>
        SendAsync<IncidentDto>(HttpMethod.Put, $"api/incidents/{id}/status", new ChangeStatusRequest(status));
    public Task<DashboardSummaryDto> GetSummaryAsync() => SendAsync<DashboardSummaryDto>(HttpMethod.Get, "api/dashboard/summary");
    public Task<PolicyDocumentDto> UploadPolicyAsync(PolicyUploadRequest r) => SendAsync<PolicyDocumentDto>(HttpMethod.Post, "api/policy", r);
    public Task<List<PolicyDocumentDto>> GetPoliciesAsync() => SendAsync<List<PolicyDocumentDto>>(HttpMethod.Get, "api/policy");

    // One place for: token header, JSON, and turning errors into ApiException.
    private async Task<T> SendAsync<T>(HttpMethod method, string url, object? body = null)
    {
        await session.EnsureLoadedAsync(); // after a page refresh the saved token must be read first
        using var request = new HttpRequestMessage(method, url);
        if (session.Current?.Token is { } token)
            request.Headers.Authorization = new AuthenticationHeaderValue("Bearer", token);
        if (body is not null)
            request.Content = JsonContent.Create(body, body.GetType(), options: Json);

        using var response = await http.SendAsync(request);

        if (response.IsSuccessStatusCode)
            return (await response.Content.ReadFromJsonAsync<T>(Json))!;

        if (response.StatusCode == HttpStatusCode.Unauthorized && !url.StartsWith("api/auth"))
        {
            await session.SignOutAsync(); // token expired: back to login
            throw new ApiException("Your session has expired. Please sign in again.", response.StatusCode);
        }

        throw new ApiException(await ReadErrorAsync(response), response.StatusCode);
    }

    private static async Task<string> ReadErrorAsync(HttpResponseMessage response)
    {
        try
        {
            var problem = await response.Content.ReadFromJsonAsync<JsonElement>();
            if (problem.TryGetProperty("detail", out var detail) && detail.GetString() is { Length: > 0 } d) return d;
            if (problem.TryGetProperty("title", out var title) && title.GetString() is { Length: > 0 } t) return t;
        }
        catch { /* not JSON */ }

        return response.StatusCode switch
        {
            HttpStatusCode.Forbidden => "You do not have access to this page.",
            HttpStatusCode.NotFound => "Not found.",
            _ => "Something went wrong. Please try again."
        };
    }
}
