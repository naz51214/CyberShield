using CyberShield.Shared.Services;

namespace CyberShield.Mobile.Services;

// Mobile: saves the login in SecureStorage (Android Keystore / Windows DPAPI), encrypted by the device.
public class SecureStorageTokenStore : ITokenStore
{
    private const string Key = "cybershield.auth";

    public Task<string?> GetAsync() => SecureStorage.Default.GetAsync(Key);

    public Task SetAsync(string value) => SecureStorage.Default.SetAsync(Key, value);

    public Task ClearAsync()
    {
        SecureStorage.Default.Remove(Key);
        return Task.CompletedTask;
    }
}
