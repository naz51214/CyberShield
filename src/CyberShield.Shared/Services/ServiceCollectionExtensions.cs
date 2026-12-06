using Microsoft.Extensions.DependencyInjection;

namespace CyberShield.Shared.Services;

public static class ServiceCollectionExtensions
{
    // Both hosts (Web and Mobile) call this, then add their own ITokenStore / ILocalReportStore.
    public static IServiceCollection AddCyberShieldShared(this IServiceCollection services, string apiBaseUrl)
    {
        if (!apiBaseUrl.EndsWith('/')) apiBaseUrl += "/";
        var settings = new ApiSettings(apiBaseUrl);

        services.AddSingleton(settings);
        services.AddScoped<AuthSession>();
        services.AddScoped(sp => new CyberShieldApi(
            new HttpClient { BaseAddress = new Uri(settings.BaseUrl), Timeout = TimeSpan.FromSeconds(60) },
            sp.GetRequiredService<AuthSession>()));
        services.AddScoped<IncidentsHubClient>();
        return services;
    }
}
