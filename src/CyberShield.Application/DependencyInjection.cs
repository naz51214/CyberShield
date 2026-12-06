using CyberShield.Application.Services;
using Microsoft.Extensions.DependencyInjection;

namespace CyberShield.Application;

// Registers the Application services. Program.cs calls builder.Services.AddApplication().
public static class DependencyInjection
{
    public static IServiceCollection AddApplication(this IServiceCollection services)
    {
        services.AddSingleton(TimeProvider.System);
        services.AddScoped<IAuthService, AuthService>();
        services.AddScoped<IReportService, ReportService>();
        services.AddScoped<IDashboardService, DashboardService>();
        services.AddScoped<IPolicyService, PolicyService>();
        return services;
    }
}
