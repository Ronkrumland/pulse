using System.Net.Http.Json;
using System.Text.Json;
using Pulse.Contracts;
using Pulse.Web.Models;

namespace Pulse.Web.Services;

public sealed class PulseApiClient(HttpClient http)
{
    public Uri BaseAddress => http.BaseAddress ?? new Uri("/", UriKind.Relative);

    public async Task<IReadOnlyList<DeviceSnapshot>> GetDevicesAsync(CancellationToken cancellationToken = default)
    {
        var result = await http.GetFromJsonAsync<List<DeviceSnapshot>>(
            "api/devices",
            JsonSerializerOptions.Web,
            cancellationToken);
        return result ?? [];
    }

    public async Task<HealthResponse?> GetHealthAsync(CancellationToken cancellationToken = default)
    {
        try
        {
            return await http.GetFromJsonAsync<HealthResponse>(
                "healthz",
                JsonSerializerOptions.Web,
                cancellationToken);
        }
        catch
        {
            return null;
        }
    }

    public async Task<SessionCommandResult> SendCommandAsync(
        string deviceId,
        string action,
        object? parameters = null,
        CancellationToken cancellationToken = default)
    {
        JsonElement? paramElement = parameters is null
            ? null
            : JsonSerializer.SerializeToElement(parameters, JsonSerializerOptions.Web);

        var requestId = Guid.NewGuid().ToString("N")[..12];
        var payload = new SendCommandRequest(action, paramElement, requestId);

        using var response = await http.PostAsJsonAsync(
            $"api/devices/{Uri.EscapeDataString(deviceId)}/commands",
            payload,
            JsonSerializerOptions.Web,
            cancellationToken);

        if (response.IsSuccessStatusCode)
        {
            var result = await response.Content.ReadFromJsonAsync<SessionCommandResult>(
                JsonSerializerOptions.Web,
                cancellationToken);
            if (result is not null)
            {
                return result;
            }
        }

        string errorMessage = $"Request failed ({(int)response.StatusCode} {response.ReasonPhrase}).";
        try
        {
            using var doc = await response.Content.ReadFromJsonAsync<JsonDocument>(cancellationToken: cancellationToken);
            if (doc is not null && doc.RootElement.TryGetProperty("error", out var errProp) && errProp.ValueKind == JsonValueKind.String)
            {
                errorMessage = errProp.GetString() ?? errorMessage;
            }
        }
        catch
        {
            // Keep fallback error message
        }

        return new SessionCommandResult(requestId, deviceId, action, false, errorMessage, DateTimeOffset.UtcNow);
    }
}
