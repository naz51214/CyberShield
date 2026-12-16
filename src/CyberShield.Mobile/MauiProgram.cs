using CyberShield.Mobile.Services;
using CyberShield.Shared.Services;
using Microsoft.Extensions.Logging;

namespace CyberShield.Mobile;

public static class MauiProgram
{
    // Public API on Railway. Leave empty ("") to use the local API instead
    // (Android emulator reaches the laptop through 10.0.2.2).
    public const string DeployedApiUrl = "https://cybershield-production-86a9817a.up.railway.app/";

    private static string ApiBaseUrl =>
        !string.IsNullOrEmpty(DeployedApiUrl) ? DeployedApiUrl
        : DeviceInfo.Platform == DevicePlatform.Android ? "http://10.0.2.2:5092/"
        : "http://localhost:5092/";

    public static MauiApp CreateMauiApp()
    {
        var builder = MauiApp.CreateBuilder();
        builder
            .UseMauiApp<App>()
            .ConfigureFonts(fonts =>
            {
                fonts.AddFont("OpenSans-Regular.ttf", "OpenSansRegular");
            });

        builder.Services.AddMauiBlazorWebView();

        // Shared screens + services, then the mobile versions of token store and offline store.
        builder.Services.AddCyberShieldShared(ApiBaseUrl);
        builder.Services.AddSingleton<ITokenStore, SecureStorageTokenStore>();
        builder.Services.AddSingleton<ILocalReportStore>(
            new SqliteLocalReportStore(Path.Combine(FileSystem.AppDataDirectory, "cybershield.db3")));

#if DEBUG
        builder.Services.AddBlazorWebViewDeveloperTools();
        builder.Logging.AddDebug();
#endif

        return builder.Build();
    }
}
