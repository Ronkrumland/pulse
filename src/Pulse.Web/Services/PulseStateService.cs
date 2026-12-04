using System.Text.Json;
using Microsoft.JSInterop;
using Pulse.Contracts;
using Pulse.Web.Models;

namespace Pulse.Web.Services;

public sealed class PulseStateService(PulseApiClient api, IJSRuntime js) : IAsyncDisposable
{
    private const int MaxHistoryPoints = 60;

    private readonly Dictionary<string, DeviceSnapshot> _devices = new(StringComparer.OrdinalIgnoreCase);
    private readonly Dictionary<string, List<ThermalPoint>> _thermalHistory = new(StringComparer.OrdinalIgnoreCase);
    private DotNetObjectReference<PulseStateService>? _dotNetRef;
    private bool _started;

    public StreamConnectionState ConnectionState { get; private set; } = StreamConnectionState.Connecting;
    public HealthResponse? ServerHealth { get; private set; }
    public string? SelectedDeviceId { get; private set; }
    public CommandFeedback? LastCommand { get; private set; }
    public string? LastError { get; private set; }
    public DateTimeOffset? LastUpdatedAt { get; private set; }

    public IReadOnlyList<DeviceSnapshot> Devices =>
        _devices.Values
            .OrderByDescending(d => d.Online || d.SessionOnline)
            .ThenBy(d => d.DeviceId, StringComparer.OrdinalIgnoreCase)
            .ToArray();

    public DeviceSnapshot? SelectedDevice
    {
        get
        {
            if (!string.IsNullOrWhiteSpace(SelectedDeviceId) && _devices.TryGetValue(SelectedDeviceId, out var selected))
            {
                return selected;
            }

            return Devices.FirstOrDefault();
        }
    }

    public event Action? StateChanged;

    public async Task StartAsync()
    {
        if (_started)
        {
            return;
        }

        _started = true;
        await RefreshAsync();

        try
        {
            _dotNetRef = DotNetObjectReference.Create(this);
            var eventsUrl = new Uri(api.BaseAddress, "api/events").ToString();
            await js.InvokeVoidAsync("pulseApp.startEvents", eventsUrl, _dotNetRef);
        }
        catch (Exception ex)
        {
            ConnectionState = StreamConnectionState.Offline;
            LastError = $"Live stream unavailable: {ex.Message}";
            Notify();
        }
    }

    public async Task RefreshAsync()
    {
        try
        {
            var devicesTask = api.GetDevicesAsync();
            var healthTask = api.GetHealthAsync();
            await Task.WhenAll(devicesTask, healthTask);

            ServerHealth = healthTask.Result;
            ApplySnapshotList(devicesTask.Result);
            LastError = null;
            LastUpdatedAt = DateTimeOffset.UtcNow;
        }
        catch (Exception ex)
        {
            LastError = $"Could not reach Pulse.Server: {ex.Message}";
            if (ConnectionState != StreamConnectionState.Live)
            {
                ConnectionState = StreamConnectionState.Offline;
            }
        }

        Notify();
    }

    public void SelectDevice(string deviceId)
    {
        if (!string.IsNullOrWhiteSpace(deviceId) && _devices.ContainsKey(deviceId))
        {
            SelectedDeviceId = deviceId;
            Notify();
        }
    }

    public IReadOnlyList<ThermalPoint> GetThermalHistory(string? deviceId)
    {
        if (string.IsNullOrWhiteSpace(deviceId) || !_thermalHistory.TryGetValue(deviceId, out var history))
        {
            return [];
        }

        return history;
    }

    public async Task<SessionCommandResult> SendCommandAsync(string deviceId, string action, object? parameters = null)
    {
        LastCommand = new CommandFeedback(action, IsPending: true, Succeeded: false, $"Sending {action}...", DateTimeOffset.UtcNow);
        Notify();

        try
        {
            var result = await api.SendCommandAsync(deviceId, action, parameters);
            LastCommand = new CommandFeedback(
                action,
                IsPending: false,
                Succeeded: result.Succeeded,
                Message: string.IsNullOrWhiteSpace(result.Message)
                    ? (result.Succeeded ? "Command succeeded." : "Command failed.")
                    : result.Message,
                Timestamp: result.CompletedAt ?? DateTimeOffset.UtcNow);
            Notify();
            return result;
        }
        catch (Exception ex)
        {
            var failure = new SessionCommandResult("", deviceId, action, false, ex.Message, DateTimeOffset.UtcNow);
            LastCommand = new CommandFeedback(action, IsPending: false, Succeeded: false, ex.Message, DateTimeOffset.UtcNow);
            Notify();
            return failure;
        }
    }

    public void ClearCommandFeedback()
    {
        LastCommand = null;
        Notify();
    }

    [JSInvokable]
    public void OnStreamOpen()
    {
        ConnectionState = StreamConnectionState.Live;
        LastError = null;
        Notify();
    }

    [JSInvokable]
    public void OnStreamError()
    {
        ConnectionState = StreamConnectionState.Reconnecting;
        Notify();
    }

    [JSInvokable]
    public void OnSnapshotReceived(string json)
    {
        try
        {
            var list = JsonSerializer.Deserialize<List<DeviceSnapshot>>(json, JsonSerializerOptions.Web);
            if (list is not null)
            {
                ApplySnapshotList(list);
                ConnectionState = StreamConnectionState.Live;
                LastUpdatedAt = DateTimeOffset.UtcNow;
                LastError = null;
                Notify();
            }
        }
        catch
        {
            // Ignore malformed event payloads
        }
    }

    [JSInvokable]
    public void OnDeviceUpdated(string json)
    {
        try
        {
            var device = JsonSerializer.Deserialize<DeviceSnapshot>(json, JsonSerializerOptions.Web);
            if (device is not null)
            {
                UpsertDevice(device);
                ConnectionState = StreamConnectionState.Live;
                LastUpdatedAt = DateTimeOffset.UtcNow;
                LastError = null;
                Notify();
            }
        }
        catch
        {
            // Ignore malformed event payloads
        }
    }

    private void ApplySnapshotList(IReadOnlyList<DeviceSnapshot> list)
    {
        foreach (var device in list)
        {
            UpsertDevice(device);
        }

        EnsureSelection();
    }

    private void UpsertDevice(DeviceSnapshot device)
    {
        _devices[device.DeviceId] = device;
        EnsureSelection();

        if (device.Telemetry is { } t)
        {
            if (!_thermalHistory.TryGetValue(device.DeviceId, out var history))
            {
                history = [];
                _thermalHistory[device.DeviceId] = history;
            }

            if (history.Count == 0 || history[^1].Timestamp != t.ObservedAt)
            {
                history.Add(new ThermalPoint(t.ObservedAt, t.CpuTemperatureCelsius, t.GpuTemperatureCelsius));
                if (history.Count > MaxHistoryPoints)
                {
                    history.RemoveAt(0);
                }
            }
        }
    }

    private void EnsureSelection()
    {
        if (string.IsNullOrWhiteSpace(SelectedDeviceId) || !_devices.ContainsKey(SelectedDeviceId))
        {
            SelectedDeviceId = Devices.FirstOrDefault()?.DeviceId;
        }
    }

    private void Notify() => StateChanged?.Invoke();

    public async ValueTask DisposeAsync()
    {
        try
        {
            await js.InvokeVoidAsync("pulseApp.stopEvents");
        }
        catch
        {
            // Ignore disposal errors
        }

        _dotNetRef?.Dispose();
    }
}
