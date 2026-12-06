using System.Text.Json;
using CyberShield.Application.Dtos;

namespace CyberShield.Shared.Services;

// Remembers who is logged in (token, name, role) and tells the layout when it changes.
public class AuthSession(ITokenStore store)
{
    private Task? _loading;

    public AuthResponse? Current { get; private set; }
    public bool IsLoggedIn => Current is not null && Current.ExpiresAt > DateTime.UtcNow;
    public bool IsAdmin => IsLoggedIn && Current!.Role == "Admin";
    public bool IsEmployee => IsLoggedIn && Current!.Role == "Employee";

    public event Action? Changed;

    // Reads the saved login once (after an app restart the user stays logged in).
    // Layout and page call this at the same time, so they share one Task (no race).
    public Task EnsureLoadedAsync() => _loading ??= LoadAsync();

    private async Task LoadAsync()
    {
        try
        {
            var json = await store.GetAsync();
            Current = string.IsNullOrEmpty(json) ? null : JsonSerializer.Deserialize<AuthResponse>(json);
            if (Current is not null && Current.ExpiresAt <= DateTime.UtcNow)
                await SignOutAsync();
        }
        catch
        {
            Current = null; // broken saved value: just ask for login again
        }
    }

    public async Task SignInAsync(AuthResponse response)
    {
        Current = response;
        await store.SetAsync(JsonSerializer.Serialize(response));
        Changed?.Invoke();
    }

    public async Task SignOutAsync()
    {
        Current = null;
        await store.ClearAsync();
        Changed?.Invoke();
    }

    // Start page per role.
    public string HomePath => IsAdmin ? "admin" : IsEmployee ? "report" : "login";
}
