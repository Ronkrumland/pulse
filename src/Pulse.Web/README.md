# Pulse.Web

Blazor WebAssembly (.NET 10) multi-page telemetry dashboard and 2-way controller for Pulse. Designed for iPad (full-screen PWA or Safari) and desktop browsers (windowed or full-screen).

## Pages

- **`/` (Overview)**: Online/offline presence, active game, CPU/GPU temperature gauges, RAM/VRAM usage bars, quick audio & media controls, and peripheral battery badges.
- **`/controls` (Audio & Media)**: Touch-friendly playback & capture device switching, volume sliders with quick presets, mute toggles, and media transport controls backed by `POST /api/devices/{deviceId}/commands`.
- **`/hardware` (Hardware & Gear)**: Live session thermal sparkline, detailed RAM/VRAM breakdown, and peripheral/battery inventory.
- **`/settings` (Settings)**: Theme selector (`Midnight Pulse`, `Amber Terminal`, `Nordic Frost`, `OLED Pitch`, `Daylight Clean`), °C/°F unit toggle, density toggle, full-screen button, and server/MQTT diagnostics.

## Local development

Set `ApiBaseUrl` in `wwwroot/appsettings.json` (e.g. `http://localhost:5000`) when running against a local `Pulse.Server`, or leave it empty in production where nginx reverse-proxies `/api/` and `/healthz` to `sprawl-pulse-server:8080`.

```sh
dotnet run --project src/Pulse.Web/Pulse.Web.csproj
```

## Container image

Built from [Dockerfile](Dockerfile) and published to `ghcr.io/ronkrumland/pulse-web` via `.github/workflows/publish-web.yml`. Runs unprivileged nginx on port `8080` with `read_only: true` and `cap_drop: [ALL]`.
