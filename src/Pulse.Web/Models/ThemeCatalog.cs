namespace Pulse.Web.Models;

public sealed record ThemeDefinition(
    string Id,
    string Name,
    string Description,
    string Mode,
    string BackgroundSwatch,
    string SurfaceSwatch,
    string AccentSwatch,
    string SecondarySwatch);

public static class ThemeCatalog
{
    public const string DefaultThemeId = "midnight-pulse";

    public static IReadOnlyList<ThemeDefinition> All { get; } =
    [
        new(
            Id: "midnight-pulse",
            Name: "Midnight Pulse",
            Description: "Deep obsidian slate with electric cyan and violet telemetry accents.",
            Mode: "Dark",
            BackgroundSwatch: "#0b101b",
            SurfaceSwatch: "#141c2f",
            AccentSwatch: "#38bdf8",
            SecondarySwatch: "#a78bfa"),
        new(
            Id: "amber-terminal",
            Name: "Amber Terminal",
            Description: "Warm industrial charcoal inspired by Wintermute phosphor consoles.",
            Mode: "Dark",
            BackgroundSwatch: "#110f0c",
            SurfaceSwatch: "#1c1813",
            AccentSwatch: "#f59e0b",
            SecondarySwatch: "#fb7185"),
        new(
            Id: "nordic-frost",
            Name: "Nordic Frost",
            Description: "Muted arctic slate and frost-blue highlights for low-glare viewing.",
            Mode: "Dark",
            BackgroundSwatch: "#1b212c",
            SurfaceSwatch: "#262f3f",
            AccentSwatch: "#88c0d0",
            SecondarySwatch: "#81a1c1"),
        new(
            Id: "oled-pitch",
            Name: "OLED Pitch",
            Description: "True black background with crisp emerald accents for OLED iPads.",
            Mode: "Dark",
            BackgroundSwatch: "#000000",
            SurfaceSwatch: "#0d1112",
            AccentSwatch: "#10b981",
            SecondarySwatch: "#22d3ee"),
        new(
            Id: "daylight-clean",
            Name: "Daylight Clean",
            Description: "High-clarity light theme with soft alabaster cards and cobalt controls.",
            Mode: "Light",
            BackgroundSwatch: "#f3f6fb",
            SurfaceSwatch: "#ffffff",
            AccentSwatch: "#2563eb",
            SecondarySwatch: "#0891b2")
    ];

    public static ThemeDefinition Resolve(string? id) =>
        All.FirstOrDefault(t => t.Id.Equals(id, StringComparison.OrdinalIgnoreCase)) ?? All[0];
}
