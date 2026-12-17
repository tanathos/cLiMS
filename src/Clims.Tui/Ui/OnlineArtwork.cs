using System.Text.RegularExpressions;

namespace Clims.Tui.Ui;

/// <summary>
/// The pictures of the Online tab. Every one is asked from the server, which fetches web pictures itself (its image proxy) and
/// scales them, so a list of covers costs a few kilobytes each. A server path (it starts with <c>/</c>) is the kind of id the
/// cover source keeps in memory only, never on disk.
/// </summary>
public static partial class OnlineArtwork
{
    /// <summary>Pixels asked for: plenty for the small covers of a list.</summary>
    public const int Size = 100;

    /// <summary>
    /// True for real artwork (a cover, a portrait, a station logo): a web address or a server path such as <c>/imageproxy/…</c>.
    /// The icons a plugin ships for its menus (<c>plugins/…</c>, <c>html/…</c>) are not, so menus stay one line per item.
    /// </summary>
    public static bool IsArtwork(string? image)
    {
        if (string.IsNullOrWhiteSpace(image))
        {
            return false;
        }

        var path = image.TrimStart('/');
        return !path.StartsWith("plugins/", StringComparison.OrdinalIgnoreCase) && !path.StartsWith("html/", StringComparison.OrdinalIgnoreCase);
    }

    /// <summary>
    /// The server path to fetch an item's picture from, scaled to <paramref name="size"/> pixels when the server can do it; null when
    /// there is no picture. A web address goes through the server's image proxy.
    /// </summary>
    public static string? PathOf(string? image, int size = Size)
    {
        if (string.IsNullOrWhiteSpace(image))
        {
            return null;
        }

        image = image.Trim();
        var path = image.StartsWith("http://", StringComparison.OrdinalIgnoreCase) || image.StartsWith("https://", StringComparison.OrdinalIgnoreCase)
            ? "/imageproxy/" + Uri.EscapeDataString(image) + "/image.png"
            : "/" + image.TrimStart('/');
        if (path.Contains('?'))
        {
            return path;
        }

        // "…/image.png" becomes "…/image_100x100_m.png": the server scales it (keeping its shape). Left alone when already sized.
        var slash = path.LastIndexOf('/');
        var dot = path.LastIndexOf('.');
        if (dot <= slash || !Picture().IsMatch(path[(dot + 1)..]) || Sized().IsMatch(path[(slash + 1)..dot]))
        {
            return path;
        }

        return $"{path[..dot]}_{size}x{size}_m{path[dot..]}";
    }

    [GeneratedRegex("^(png|jpe?g|gif|webp)$", RegexOptions.IgnoreCase)]
    private static partial Regex Picture();

    [GeneratedRegex(@"_\d+x\d+(_[a-zA-Z])?$")]
    private static partial Regex Sized();
}
