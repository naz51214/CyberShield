using CyberShield.Shared.Services;
using Microsoft.JSInterop;

namespace CyberShield.Web.Services;

// PWA: saves the login in the browser's localStorage, so a page refresh keeps you signed in.
public class LocalStorageTokenStore(IJSRuntime js) : ITokenStore
{
    private const string Key = "cybershield.auth";

    public async Task<string?> GetAsync() => await js.InvokeAsync<string?>("localStorage.getItem", Key);
    public async Task SetAsync(string value) => await js.InvokeVoidAsync("localStorage.setItem", Key, value);
    public async Task ClearAsync() => await js.InvokeVoidAsync("localStorage.removeItem", Key);
}
