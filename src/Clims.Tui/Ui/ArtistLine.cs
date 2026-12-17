using Clims.Catalog;

namespace Clims.Tui.Ui;

/// <summary>Where each name lies in a line of artists written "A, B", so that every one can be its own link.</summary>
public static class ArtistLine
{
    private const string Separator = ", ";

    /// <summary>The line as shown.</summary>
    /// <param name="artists">The artists, in order.</param>
    public static string Text(IReadOnlyList<CatalogArtist> artists) => string.Join(Separator, artists.Select(a => a.Name));

    /// <summary>Each artist with the column its name starts at and its length, cut to <paramref name="room"/> columns; those that do not fit are left out.</summary>
    /// <param name="artists">The artists, in order.</param>
    /// <param name="room">Columns available for the line.</param>
    public static IEnumerable<(CatalogArtist Artist, int Start, int Length)> Spans(IReadOnlyList<CatalogArtist> artists, int room)
    {
        var start = 0;
        foreach (var artist in artists)
        {
            var length = Math.Min(artist.Name.Length, room - start);
            if (length <= 0)
            {
                yield break;
            }

            yield return (artist, start, length);
            start += artist.Name.Length + Separator.Length;
        }
    }
}
