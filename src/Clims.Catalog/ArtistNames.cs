namespace Clims.Catalog;

/// <summary>Writes out the names of an album or track that has several artists. The server's own joined text cannot be
/// split reliably (names contain commas), so it is put together from the ids.</summary>
public static class ArtistNames
{
    /// <summary>The artists with the first one leading; empty when it has no name.</summary>
    /// <param name="ids">Artist ids, comma separated, as the server sends them.</param>
    /// <param name="primaryId">The first artist's id.</param>
    /// <param name="primary">The first artist's name.</param>
    /// <param name="nameOf">The name of an artist id, null when unknown (that artist is then left out).</param>
    /// <returns>The artists; an id of 0 stands for a first artist whose id is not known.</returns>
    public static IReadOnlyList<CatalogArtist> List(string? ids, int? primaryId, string? primary, Func<int, string?> nameOf)
    {
        var artists = new List<CatalogArtist>();
        if (!string.IsNullOrEmpty(primary))
        {
            artists.Add(new CatalogArtist(primaryId ?? 0, primary));
        }

        if (ids is null || !ids.Contains(','))
        {
            return artists;
        }

        foreach (var part in ids.Split(',', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries))
        {
            if (int.TryParse(part, out var id) && id != primaryId && nameOf(id) is { Length: > 0 } name && artists.All(a => a.Name != name))
            {
                artists.Add(new CatalogArtist(id, name));
            }
        }

        return artists;
    }

    /// <summary>The names of <see cref="List"/> joined with ", "; null when there is no more than one.</summary>
    /// <param name="ids">Artist ids, comma separated.</param>
    /// <param name="primaryId">The first artist's id.</param>
    /// <param name="primary">The first artist's name.</param>
    /// <param name="nameOf">The name of an artist id.</param>
    public static string? Join(string? ids, int? primaryId, string? primary, Func<int, string?> nameOf)
    {
        var artists = List(ids, primaryId, primary, nameOf);
        return artists.Count > 1 ? string.Join(", ", artists.Select(a => a.Name)) : null;
    }
}
