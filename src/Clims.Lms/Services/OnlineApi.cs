using System.Text.Json;
using Clims.Lms.Json;

namespace Clims.Lms;

/// <summary>Default <see cref="IOnlineApi"/>.</summary>
public sealed partial class OnlineApi : IOnlineApi
{
    private readonly ILmsRpcClient _rpc;

    /// <summary>Creates the API over the server's JSON-RPC client.</summary>
    public OnlineApi(ILmsRpcClient rpc)
    {
        _rpc = rpc;
    }

    /// <inheritdoc />
    public async Task<IReadOnlyList<OnlineApp>> GetAppsAsync(string playerId, CancellationToken ct)
    {
        var apps = new List<OnlineApp>();
        foreach (var (word, radio) in new[] { ("radios", true), ("apps", false) })
        {
            var reply = await _rpc.RequestAsync(playerId, new object[] { word, 0, 200 }, RequestKind.Read, ct).ConfigureAwait(false);
            foreach (var e in Loop(reply))
            {
                var command = e.GetStringOrNull("cmd");
                var type = e.GetStringOrNull("type") ?? string.Empty;
                if (string.IsNullOrEmpty(command) || !type.StartsWith("xmlbrowser", StringComparison.OrdinalIgnoreCase))
                {
                    continue;
                }

                var name = (e.GetStringOrNull("name") ?? command).Trim();
                if (!radio && string.Equals(name, "Sounds & Effects", StringComparison.OrdinalIgnoreCase))
                {
                    continue; // the server's sleep-sound plugin: nothing to play on a music player
                }

                apps.Add(new OnlineApp(name, command, radio,type.EndsWith("_search", StringComparison.OrdinalIgnoreCase)));
            }
        }

        return apps;
    }

    /// <inheritdoc />
    public async Task<OnlineListing> BrowseAsync(string playerId, string command, string? itemId, string? search, int start, int count, CancellationToken ct)
    {
        var words = new List<object> { command, "items", start, count };
        if (!string.IsNullOrEmpty(itemId))
        {
            words.Add("item_id:" + itemId);
        }

        if (!string.IsNullOrEmpty(search))
        {
            words.Add("search:" + search);
        }

        var reply = await _rpc.RequestAsync(playerId, words, RequestKind.Read, ct).ConfigureAwait(false);
        var items = Loop(reply).Select(OnlineItem.From).ToList();
        if (items.Any(i => i.IsAudio))
        {
            items = await WithSecondLinesAsync(playerId, words, items, ct).ConfigureAwait(false);
        }

        return new OnlineListing(reply.GetStringOrNull("title") ?? string.Empty, items, Math.Max(reply.GetInt("count"), start + items.Count), start);
    }

    /// <summary>
    /// The plain listing names an album but not its artist: the same page asked the way the Squeezebox apps ask it (<c>menu:1</c>) has
    /// a "title\nsecond line" text per item, matched by item id. Only for pages with something playable (albums, tracks, playlists);
    /// when that second request fails, the items are returned as they were.
    /// </summary>
    private async Task<List<OnlineItem>> WithSecondLinesAsync(string playerId, List<object> words, List<OnlineItem> items, CancellationToken ct)
    {
        Dictionary<string, (string Title, string? Subtitle, int? Year)> lines;
        try
        {
            var reply = await _rpc.RequestAsync(playerId, [.. words, "menu:1"], RequestKind.Read, ct).ConfigureAwait(false);
            lines = new Dictionary<string, (string, string?, int?)>();
            foreach (var e in Loop(reply))
            {
                if (e.TryGetProperty("params", out var p) && p.ValueKind == JsonValueKind.Object
                    && p.GetStringOrNull("item_id") is { Length: > 0 } id
                    && e.GetStringOrNull("text") is { Length: > 0 } text)
                {
                    lines.TryAdd(id, SplitText(text));
                }
            }
        }
        catch (Exception ex) when (!ct.IsCancellationRequested && ex is LmsException or HttpRequestException or TaskCanceledException or JsonException)
        {
            return items;
        }

        return items.Select(i => lines.TryGetValue(i.Id, out var l) ? i with { Title = l.Title, Subtitle = l.Subtitle ?? i.Subtitle, Year = l.Year ?? i.Year } : i).ToList();
    }

    /// <summary>
    /// "Astral Weeks\nVan Morrison (1968)": the title, the second line (null when there is none) and, when the second line ends with
    /// a year in brackets (as plugins write an album's), that year, taken off the second line.
    /// </summary>
    private static (string Title, string? Subtitle, int? Year) SplitText(string text)
    {
        var cut = text.IndexOf('\n');
        if (cut < 0)
        {
            return (text.Trim(), null, null);
        }

        var second = text[(cut + 1)..].Replace('\n', ' ').Trim();
        int? year = null;
        if (TrailingYear().Match(second) is { Success: true } m)
        {
            year = int.Parse(m.Groups[2].Value, System.Globalization.CultureInfo.InvariantCulture);
            second = m.Groups[1].Value.Trim();
        }

        return (text[..cut].Trim(), second.Length > 0 ? second : null, year);
    }

    [System.Text.RegularExpressions.GeneratedRegex(@"^(.*?)\s*\(((?:1[89]|20)\d\d)\)$")]
    private static partial System.Text.RegularExpressions.Regex TrailingYear();

    /// <inheritdoc />
    public Task PlayAsync(string playerId, string command, string itemId, OnlineAction action, CancellationToken ct) =>
        _rpc.RequestAsync(
            playerId,
            [command, "playlist", action switch { OnlineAction.Add => "add", OnlineAction.Insert => "insert", _ => "play" }, "item_id:" + itemId],
            RequestKind.Command,
            ct);

    /// <inheritdoc />
    public async Task<int> QueueLengthAsync(string playerId, CancellationToken ct)
    {
        var reply = await _rpc.RequestAsync(playerId, new object[] { "status", "-", 1 }, RequestKind.Read, ct).ConfigureAwait(false);
        return reply.GetInt("playlist_tracks");
    }

    /// <summary>The lines of a reply: the plugins name the array after themselves (<c>loop_loop</c>, <c>appss_loop</c>…).</summary>
    private static IEnumerable<JsonElement> Loop(JsonElement reply)
    {
        if (reply.ValueKind != JsonValueKind.Object)
        {
            yield break;
        }

        foreach (var property in reply.EnumerateObject())
        {
            if (property.Name.EndsWith("_loop", StringComparison.Ordinal) && property.Value.ValueKind == JsonValueKind.Array)
            {
                foreach (var e in property.Value.EnumerateArray())
                {
                    yield return e;
                }

                yield break;
            }
        }
    }
}
