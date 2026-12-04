using System.Text.Json;
using Pulse.Contracts;

namespace Pulse.Web.Models;

public sealed record DeviceSnapshot(
    string DeviceId,
    bool Online,
    bool IsStale,
    DateTimeOffset? LastAvailabilityChangedAt,
    DeviceTelemetry? Telemetry,
    DateTimeOffset? LastTelemetryReceivedAt,
    bool SessionOnline,
    string? SessionUserName,
    DateTimeOffset? SessionLastAvailabilityChangedAt,
    SessionTelemetry? SessionTelemetry,
    DateTimeOffset? LastSessionTelemetryReceivedAt,
    DateTimeOffset? LastSeenAt);

public sealed record SendCommandRequest(
    string Action,
    JsonElement? Parameters = null,
    string? RequestId = null);

public sealed record HealthResponse(
    string Status,
    string MqttState,
    string MqttDetail,
    int DeviceCount);

public sealed record ThermalPoint(
    DateTimeOffset Timestamp,
    float? CpuCelsius,
    float? GpuCelsius);

public sealed record CommandFeedback(
    string Action,
    bool IsPending,
    bool Succeeded,
    string Message,
    DateTimeOffset Timestamp);

public enum StreamConnectionState
{
    Connecting,
    Live,
    Reconnecting,
    Offline
}
