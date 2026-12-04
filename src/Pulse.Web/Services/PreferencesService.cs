using Microsoft.JSInterop;
using Pulse.Web.Models;

namespace Pulse.Web.Services;

public sealed class PreferencesService(IJSRuntime js)
{
    private const string ThemeKey = "pulse.theme";
    private const string UnitKey = "pulse.tempUnit";
    private const string DensityKey = "pulse.density";

    private bool _initialized;

    public string ThemeId { get; private set; } = ThemeCatalog.DefaultThemeId;
    public bool UseFahrenheit { get; private set; }
    public bool CompactMode { get; private set; }

    public event Action? Changed;

    public async Task InitializeAsync()
    {
        if (_initialized)
        {
            return;
        }

        _initialized = true;
        try
        {
            var savedTheme = await js.InvokeAsync<string?>("pulseApp.getStorage", ThemeKey);
            ThemeId = ThemeCatalog.Resolve(savedTheme).Id;

            var savedUnit = await js.InvokeAsync<string?>("pulseApp.getStorage", UnitKey);
            UseFahrenheit = string.Equals(savedUnit, "F", StringComparison.OrdinalIgnoreCase);

            var savedDensity = await js.InvokeAsync<string?>("pulseApp.getStorage", DensityKey);
            CompactMode = string.Equals(savedDensity, "compact", StringComparison.OrdinalIgnoreCase);

            await ApplyDomAttributesAsync();
        }
        catch
        {
            // Keep defaults if JS storage is unavailable
        }

        Changed?.Invoke();
    }

    public async Task SetThemeAsync(string themeId)
    {
        var resolved = ThemeCatalog.Resolve(themeId).Id;
        if (ThemeId == resolved)
        {
            return;
        }

        ThemeId = resolved;
        await SafeSetStorageAsync(ThemeKey, ThemeId);
        await ApplyDomAttributesAsync();
        Changed?.Invoke();
    }

    public async Task SetTemperatureUnitAsync(bool useFahrenheit)
    {
        if (UseFahrenheit == useFahrenheit)
        {
            return;
        }

        UseFahrenheit = useFahrenheit;
        await SafeSetStorageAsync(UnitKey, useFahrenheit ? "F" : "C");
        Changed?.Invoke();
    }

    public async Task SetCompactModeAsync(bool compact)
    {
        if (CompactMode == compact)
        {
            return;
        }

        CompactMode = compact;
        await SafeSetStorageAsync(DensityKey, compact ? "compact" : "comfortable");
        await ApplyDomAttributesAsync();
        Changed?.Invoke();
    }

    public string FormatTemperature(float? celsius)
    {
        if (celsius is null)
        {
            return "—";
        }

        return UseFahrenheit
            ? $"{(celsius.Value * 9f / 5f) + 32f:0.0}°F"
            : $"{celsius.Value:0.0}°C";
    }

    public async Task<bool> ToggleFullscreenAsync()
    {
        try
        {
            return await js.InvokeAsync<bool>("pulseApp.toggleFullscreen");
        }
        catch
        {
            return false;
        }
    }

    private async Task ApplyDomAttributesAsync()
    {
        try
        {
            await js.InvokeVoidAsync("pulseApp.applyTheme", ThemeId, CompactMode ? "compact" : "comfortable");
        }
        catch
        {
            // Ignore interop errors during early startup
        }
    }

    private async Task SafeSetStorageAsync(string key, string value)
    {
        try
        {
            await js.InvokeVoidAsync("pulseApp.setStorage", key, value);
        }
        catch
        {
            // Ignore private-mode storage errors
        }
    }
}
