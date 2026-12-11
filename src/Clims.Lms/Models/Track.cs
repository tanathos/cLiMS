using System.Text.Json;
using Clims.Lms.Json;

namespace Clims.Lms;

/// <summary>A track as listed by <c>titles</c>, <c>status</c> or <c>songinfo</c>. Fields not requested via tags are null.</summary>
/// <param name="Id">LMS track id; may change after a full rescan, so persist <see cref="Url"/> instead.</param>
/// <param name="Title">Track title.</param>
/// <param name="Artist">Track artist.</param>
/// <param name="ArtistId">Artist id.</param>
/// <param name="Album">Album title.</param>
/// <param name="AlbumId">Album id.</param>
/// <param name="TrackNumber">Track number within its disc.</param>
/// <param name="DiscNumber">Disc number.</param>
/// <param name="Duration">Length of the track.</param>
/// <param name="Year">Year, when known.</param>
/// <param name="Url">File URL, the durable identifier of a track across rescans.</param>
/// <param name="Genre">Genre name.</param>
/// <param name="GenreId">Genre id.</param>
/// <param name="ArtworkTrackId">Id to build cover art URLs from.</param>
/// <param name="CoverId">LMS cover id (per track).</param>
/// <param name="Bitrate">Bitrate text as LMS formats it, for example <c>820kbps VBR</c>.</param>
/// <param name="SampleRate">Sample rate in Hz.</param>
/// <param name="SampleSize">Bits per sample.</param>
/// <param name="IsLossless">True for lossless formats such as FLAC.</param>
/// <param name="IsCompilation">True when the track belongs to a compilation.</param>
/// <param name="IsRemote">True for a stream that is not a file of the library (radio, Spotify, TIDAL…).</param>
/// <param name="RemoteTitle">For a radio stream, the name of the station.</param>
/// <param name="ComposerIds">Contributor ids of the composers, comma separated.</param>
/// <param name="ArtistIds">Ids of every track artist, comma separated, when requested with <see cref="TrackTags.RoleIds"/>.</param>
public sealed record Track(
    int Id,
    string Title,
    string? Artist,
    int? ArtistId,
    string? Album,
    int? AlbumId,
    int? TrackNumber,
    int? DiscNumber,
    TimeSpan Duration,
    int? Year,
    string? Url,
    string? Genre,
    int? GenreId,
    string? ArtworkTrackId,
    string? CoverId,
    string? Bitrate,
    int? SampleRate,
    int? SampleSize,
    bool? IsLossless,
    bool? IsCompilation,
    bool IsRemote = false,
    string? RemoteTitle = null,
    string? ComposerIds = null,
    string? ArtistIds = null)
{
    internal static Track From(JsonElement e) =>
        new(
            e.GetInt("id"),
            e.GetStringOrNull("title") ?? string.Empty,
            e.GetStringOrNull("artist"),
            e.GetIntOrNull("artist_id"),
            e.GetStringOrNull("album"),
            e.GetIntOrNull("album_id"),
            e.GetIntOrNull("tracknum"),
            e.GetIntOrNull("disc"),
            e.GetSeconds("duration"),
            e.GetIntOrNull("year"),
            e.GetStringOrNull("url"),
            e.GetStringOrNull("genre"),
            e.GetIntOrNull("genre_id"),
            e.GetStringOrNull("artwork_track_id") ?? (LooksRemote(e) ? RemoteArtwork(e.GetStringOrNull("artwork_url")) : null),
            e.GetStringOrNull("coverid"),
            e.GetStringOrNull("bitrate"),
            e.GetIntOrNull("samplerate"),
            e.GetIntOrNull("samplesize"),
            e.TryGet("lossless", out _) ? e.GetBool("lossless") : null,
            e.TryGet("compilation", out _) ? e.GetBool("compilation") : null,
            LooksRemote(e),
            e.GetStringOrNull("remote_title"),
            e.GetStringOrNull("composer_ids"),
            // Sent for tracks whose artists are not the album artist; "artist_id" names only the first of them.
            e.GetStringOrNull("trackartist_ids"));

    /// <summary>Streams are flagged <c>remote</c> (when asked for) and have negative ids.</summary>
    private static bool LooksRemote(JsonElement e) => e.GetBool("remote") || e.GetInt("id") < 0;

    /// <summary>A stream's artwork as a path on the server itself (the server fetches and passes on the image): absolute addresses go through its image proxy.</summary>
    private static string? RemoteArtwork(string? address) =>
        string.IsNullOrWhiteSpace(address) ? null
        : address.StartsWith("http", StringComparison.OrdinalIgnoreCase) ? "/imageproxy/" + Uri.EscapeDataString(address) + "/image.png"
        : address.StartsWith('/') ? address : "/" + address;

    /// <summary>
    /// Builds a track from <c>songinfo</c>, which returns one single-property object per field in
    /// <c>songinfo_loop</c> instead of one object per track.
    /// </summary>
    internal static Track FromSongInfo(JsonElement result)
    {
        var merged = new Dictionary<string, JsonElement>();
        foreach (var part in result.GetLoop("songinfo_loop"))
        {
            foreach (var property in part.EnumerateObject())
            {
                merged[property.Name] = property.Value;
            }
        }

        // Re-serialise the merged fields as one object so the normal mapping applies.
        using var stream = new MemoryStream();
        using (var writer = new Utf8JsonWriter(stream))
        {
            writer.WriteStartObject();
            foreach (var (name, value) in merged)
            {
                writer.WritePropertyName(name);
                value.WriteTo(writer);
            }

            writer.WriteEndObject();
        }

        using var doc = JsonDocument.Parse(stream.ToArray());
        return From(doc.RootElement);
    }
}
