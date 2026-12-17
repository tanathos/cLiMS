using System.Globalization;
using System.Text.Json;

namespace Clims.Milk;

/// <summary>
/// What the visualizer runs with. The player comes from the cLiMS settings (<c>UI.Visualizer.Host</c> and <c>Port</c>, the live
/// feed of the spectrum), unless the command line names one.
/// </summary>
/// <param name="Host">The player running vismux; null when neither the settings nor the command line name one.</param>
/// <param name="PresetSeconds">How long a preset plays before the next one blends in.</param>
/// <param name="Shuffle">True: presets in random order; false: in file name order.</param>
internal sealed record MilkOptions(
    string? Host,
    int Port,
    double PresetSeconds,
    bool Shuffle,
    bool FullScreen,
    string Presets,
    string Textures,
    bool Help)
{
    public const int DefaultPort = 23483;

    /// <summary>The server to ask for the playing track (artist, title, album, cover); null: no track card.</summary>
    public LmsServer? Server { get; init; }

    /// <summary>Print the versions (the program's and projectM's) and stop.</summary>
    public bool Version { get; init; }

    /// <summary>Start as the mini window; it wins over <see cref="FullScreen"/>.</summary>
    public bool Mini { get; init; }

    public const string Usage = """
        clims-milk: MilkDrop presets (projectM) for what the player plays, live from vismux.

          --host <address>   the player running vismux (default: UI.Visualizer.Host of the cLiMS settings)
          --port <n>         its vismux port (default: UI.Visualizer.Port, else 23483)
          --seconds <n>      seconds per preset (default 30)
          --ordered          presets in name order instead of shuffled
          --fullscreen       start full screen
          --mini             start as the mini window, where it was the last time
          --presets <dir>    preset folder (default: milk/presets in the cLiMS data folder)
          --lms <url>        the LMS server, for the playing track (default: the server cLiMS opens at start)
          --version          the versions of clims-milk and projectM
          --help             this text

        Keys: L preset list (type to search; a preset picked there is held), S save the preset as a favorite (again: remove it),
        K list of the favorites, N or Right next preset, P or Left previous, Space hold the preset,
        R back to the carousel (no hold, next preset now), I show the track and preset again,
        M mini window (small, no frame, always on top: drag it to move it, wheel to resize it, M again to go back),
        F or F11 full screen, C screenshot, Esc quit.
        When there are no presets yet, it offers to download them.
        """;

    /// <summary>Reads the command line, falling back on <paramref name="settingsJson"/> (the cLiMS settings file, or null).</summary>
    public static MilkOptions Parse(IReadOnlyList<string> args, string? settingsJson)
    {
        var (savedHost, savedPort) = FromSettings(settingsJson);
        return new MilkOptions(
            Value(args, "--host") ?? savedHost,
            int.TryParse(Value(args, "--port"), NumberStyles.Integer, CultureInfo.InvariantCulture, out var port) ? port : savedPort ?? DefaultPort,
            double.TryParse(Value(args, "--seconds"), NumberStyles.Float, CultureInfo.InvariantCulture, out var seconds) && seconds > 0 ? seconds : 30,
            !args.Contains("--ordered"),
            args.Contains("--fullscreen"),
            Value(args, "--presets") ?? MilkPaths.Presets,
            MilkPaths.Textures,
            args.Contains("--help") || args.Contains("-h") || args.Contains("/?"))
        {
            Version = args.Contains("--version"),
            Mini = args.Contains("--mini"),
            Server = Value(args, "--lms") is { } url && Uri.TryCreate(url, UriKind.Absolute, out var uri)
                ? new LmsServer(uri, null, null, null)
                : ServerFromSettings(settingsJson),
        };
    }

    /// <summary>The server cLiMS opens at start (<c>Startup.Server</c>, a UUID or an address), else the first one listed.</summary>
    private static LmsServer? ServerFromSettings(string? json)
    {
        if (string.IsNullOrWhiteSpace(json))
        {
            return null;
        }

        try
        {
            using var doc = JsonDocument.Parse(json);
            var root = doc.RootElement;
            if (!root.TryGetProperty("Servers", out var servers) || servers.ValueKind != JsonValueKind.Array)
            {
                return null;
            }

            var startup = root.TryGetProperty("Startup", out var s) && s.TryGetProperty("Server", out var key) && key.ValueKind == JsonValueKind.String ? key.GetString() : null;
            JsonElement? chosen = null;
            foreach (var server in servers.EnumerateArray())
            {
                chosen ??= server;
                if (startup is not null && (string.Equals(Text(server, "Uuid"), startup, StringComparison.OrdinalIgnoreCase)
                    || string.Equals(Text(server, "Url"), startup, StringComparison.OrdinalIgnoreCase)))
                {
                    chosen = server;
                    break;
                }
            }

            return chosen is { } c && Uri.TryCreate(Text(c, "Url"), UriKind.Absolute, out var url)
                ? new LmsServer(url, Text(c, "Username"), Text(c, "ProtectedPassword"), Text(c, "PlayerId"))
                : null;
        }
        catch (JsonException)
        {
            return null;
        }
    }

    private static string? Text(JsonElement e, string name) =>
        e.TryGetProperty(name, out var v) && v.ValueKind == JsonValueKind.String && v.GetString() is { Length: > 0 } text ? text : null;

    private static string? Value(IReadOnlyList<string> args, string name)
    {
        for (var i = 0; i < args.Count - 1; i++)
        {
            if (string.Equals(args[i], name, StringComparison.OrdinalIgnoreCase))
            {
                return args[i + 1];
            }
        }

        return null;
    }

    private static (string? Host, int? Port) FromSettings(string? json)
    {
        if (string.IsNullOrWhiteSpace(json))
        {
            return (null, null);
        }

        try
        {
            using var doc = JsonDocument.Parse(json);
            if (!doc.RootElement.TryGetProperty("UI", out var ui) || !ui.TryGetProperty("Visualizer", out var vis))
            {
                return (null, null);
            }

            var host = vis.TryGetProperty("Host", out var h) && h.ValueKind == JsonValueKind.String && h.GetString() is { Length: > 0 } text ? text.Trim() : null;
            int? port = vis.TryGetProperty("Port", out var p) && p.ValueKind == JsonValueKind.Number && p.TryGetInt32(out var n) ? n : null;
            return (host, port);
        }
        catch (JsonException)
        {
            return (null, null);
        }
    }
}
