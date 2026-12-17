using System.Globalization;
using System.Text.Json;

namespace Clims.Milk;

/// <summary>
/// What the visualizer runs with. The server comes from the cLiMS settings and says where the player is, unless the
/// command line or <c>UI.Visualizer.Host</c> name an address.
/// </summary>
/// <param name="Host">The address to look for vismux at; null: where <see cref="Server"/> says the player is.</param>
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

    /// <summary>False: the live feed is switched off in cLiMS, so there is no sound to show (<see cref="Host"/> is null too).</summary>
    public bool LiveFeed { get; init; } = true;

    /// <summary>Print the versions (the program's and projectM's) and stop.</summary>
    public bool Version { get; init; }

    /// <summary>Start as the mini window; it wins over <see cref="FullScreen"/>.</summary>
    public bool Mini { get; init; }

    public const string Usage = """
        clims-milk: MilkDrop presets (projectM) for what the player plays, live from vismux.

          --host <address>   where vismux runs (default: the player, at the address the LMS server knows)
          --port <n>         its vismux port (default: UI.Visualizer.Port, else 23483)
          --seconds <n>      seconds per preset (default 30)
          --ordered          presets in name order instead of shuffled
          --fullscreen       start full screen
          --mini             start as the mini window, where it was the last time
          --presets <dir>    preset folder (default: milk/presets in the cLiMS data folder)
          --lms <url>        the LMS server: finds the player and the playing track (default: the server cLiMS opens at start)
          --player <id>      the player, as LMS names it (default: the one chosen in cLiMS, else the first connected)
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
        var (savedHost, savedPort, liveFeed) = FromSettings(settingsJson);
        var host = Value(args, "--host");
        var server = Value(args, "--lms") is { } url && Uri.TryCreate(url, UriKind.Absolute, out var uri)
            ? ServerFromSettings(settingsJson, uri) ?? new LmsServer(uri, null, null, null)
            : ServerFromSettings(settingsJson, null);
        if (server is not null && Value(args, "--player") is { } player)
        {
            server = server with { PlayerId = player };
        }

        return new MilkOptions(
            host ?? (liveFeed ? savedHost : null),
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
            LiveFeed = liveFeed || host is not null,
            Server = server,
        };
    }

    /// <summary>
    /// The saved server at <paramref name="address"/> (with its login), or null. Without an address: the one cLiMS opens at start
    /// (<c>Startup.Server</c>, a UUID or an address), else the first one listed.
    /// </summary>
    private static LmsServer? ServerFromSettings(string? json, Uri? address)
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
                if (address is not null)
                {
                    if (Uri.TryCreate(Text(server, "Url"), UriKind.Absolute, out var saved) && saved == address)
                    {
                        chosen = server;
                        break;
                    }

                    continue;
                }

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

    private static (string? Host, int? Port, bool LiveFeed) FromSettings(string? json)
    {
        if (string.IsNullOrWhiteSpace(json))
        {
            return (null, null, true);
        }

        try
        {
            using var doc = JsonDocument.Parse(json);
            if (!doc.RootElement.TryGetProperty("UI", out var ui) || !ui.TryGetProperty("Visualizer", out var vis))
            {
                return (null, null, true);
            }

            var host = vis.TryGetProperty("Host", out var h) && h.ValueKind == JsonValueKind.String && h.GetString() is { Length: > 0 } text ? text.Trim() : null;
            int? port = vis.TryGetProperty("Port", out var p) && p.ValueKind == JsonValueKind.Number && p.TryGetInt32(out var n) ? n : null;
            var live = !vis.TryGetProperty("LiveFeed", out var l) || l.ValueKind != JsonValueKind.False;
            return (host, port, live);
        }
        catch (JsonException)
        {
            return (null, null, true);
        }
    }
}
