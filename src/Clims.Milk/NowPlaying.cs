using System.Globalization;
using Clims.Lms;

namespace Clims.Milk;

/// <summary>What the track card shows: the artist above, the title, and the album with its year (or the station of a stream).</summary>
/// <param name="Key">Changes when the track does, also when a radio stream moves to its next song.</param>
/// <param name="Cover">The cover at 300 px on the server, or null when there is none to ask for.</param>
internal sealed record NowPlaying(string Key, string Artist, string Title, string Album, Uri? Cover)
{
    public const int CoverSize = 300;

    /// <summary>The card for a track as LMS reports it; null for nothing at all.</summary>
    public static NowPlaying? From(Track? track, Uri server)
    {
        if (track is null || string.IsNullOrWhiteSpace(track.Title))
        {
            return null;
        }

        var album = track.Album ?? "";
        if (track.Year is > 0 && album.Length > 0)
        {
            album += "  ·  " + track.Year.Value.ToString(CultureInfo.InvariantCulture);
        }

        if (album.Length == 0 && track.IsRemote && !string.IsNullOrWhiteSpace(track.RemoteTitle))
        {
            album = track.RemoteTitle!;
        }

        return new NowPlaying(
            $"{track.Id}|{track.Title}|{track.Artist}|{track.Album}",
            track.Artist ?? "",
            track.Title,
            album,
            CoverOf(track, server));
    }

    /// <summary>
    /// The address of a track's cover, sized by the server: its artwork id, a path on the server for a stream (through the server's
    /// image proxy, which scales too), or the track id itself for a file without one.
    /// </summary>
    public static Uri? CoverOf(Track track, Uri server)
    {
        if (track.ArtworkTrackId is { Length: > 0 } art)
        {
            if (art.StartsWith('/'))
            {
                var path = art.StartsWith("/imageproxy/", StringComparison.Ordinal) && art.EndsWith("/image.png", StringComparison.Ordinal)
                    ? art[..^"image.png".Length] + $"image_{CoverSize}x{CoverSize}_m.png"
                    : art;
                return new Uri(server, path.TrimStart('/'));
            }

            return ArtworkUrl.Cover(server, art, CoverSize, CoverSize);
        }

        return track.Id > 0 && !track.IsRemote ? ArtworkUrl.Cover(server, track.Id, CoverSize, CoverSize) : null;
    }
}
