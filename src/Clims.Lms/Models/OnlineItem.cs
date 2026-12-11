using Clims.Lms.Json;
using System.Text.Json;

namespace Clims.Lms;

/// <summary>One line of a plugin's browse tree: a folder, a search box, something playable, or plain text.</summary>
/// <param name="Id">The id to browse into or play (<c>2.0.1</c>): opaque, the plugin makes it up.</param>
/// <param name="Name">The text to show.</param>
/// <param name="Type">The plugin's own type (<c>link</c>, <c>playlist</c>, <c>audio</c>, <c>search</c>, <c>text</c>…).</param>
/// <param name="IsAudio">True when it can be played or queued.</param>
/// <param name="HasItems">True when it can be opened.</param>
/// <param name="Image">
/// The picture of the line as the plugin gives it: a server path (<c>/imageproxy/…</c>), a path of a plugin's own icon
/// (<c>plugins/…/icon.png</c>) or a web address; null when there is none.
/// </param>
/// <param name="Title">The title alone, without what <paramref name="Name"/> may add to it (a track's artist); null when the plugin gave none.</param>
/// <param name="Subtitle">The second line the plugin shows under the title (an album's artist, a playlist's owner), without a year; null when there is none.</param>
/// <param name="Year">The year the plugin added to the second line (an album's release), or null.</param>
public sealed record OnlineItem(
    string Id,
    string Name,
    string Type,
    bool IsAudio,
    bool HasItems,
    string? Image = null,
    string? Title = null,
    string? Subtitle = null,
    int? Year = null)
{
    /// <summary>True for a search box: opening it needs a text.</summary>
    public bool IsSearch => string.Equals(Type, "search", StringComparison.OrdinalIgnoreCase);

    /// <summary>True for a line that only informs (a message such as "please log in"): nothing to open or play.</summary>
    public bool IsText => !IsAudio && !IsSearch && (Type is "text" or "textarea" || !HasItems);

    /// <summary>The title to show: the title alone when known, else the name.</summary>
    public string DisplayTitle => string.IsNullOrWhiteSpace(Title) ? Name : Title;

    internal static OnlineItem From(JsonElement e) => new(
        e.GetStringOrNull("id") ?? string.Empty,
        e.GetStringOrNull("name") ?? e.GetStringOrNull("title") ?? string.Empty,
        e.GetStringOrNull("type") ?? string.Empty,
        e.GetBool("isaudio"),
        e.GetBool("hasitems"),
        NullIfBlank(e.GetStringOrNull("image") ?? e.GetStringOrNull("icon")),
        NullIfBlank(e.GetStringOrNull("title")));

    private static string? NullIfBlank(string? text) => string.IsNullOrWhiteSpace(text) ? null : text.Trim();
}
