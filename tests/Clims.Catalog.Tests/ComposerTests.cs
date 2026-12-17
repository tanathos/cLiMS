using Clims.Lms;
using Microsoft.Data.Sqlite;

namespace Clims.Catalog.Tests;

public class ComposerTests
{
    private static Catalog Library(CatalogMeta? meta = null) => new(
        Array.Empty<CatalogGenre>(),
        Array.Empty<CatalogArtist>(),
        new[] { new CatalogAlbum(1, "A", null, "X", 1990, null, false, 1) },
        new[]
        {
            new CatalogTrack(1, 1, "Two", "X", null, 1, 1, TimeSpan.FromMinutes(3), null, null, "8,7"),
            new CatalogTrack(2, 1, "None", "X", null, 1, 2, TimeSpan.FromMinutes(3), null),
        },
        meta,
        composers: [new CatalogComposer(7, "Bach"), new CatalogComposer(8, "Orff, Carl")]);

    private static CatalogMeta Meta => new("u", null, 2, 1, 0, 0, DateTimeOffset.UnixEpoch);

    [Fact]
    public void Names_follow_the_order_of_the_ids_and_unknown_ids_are_skipped()
    {
        var catalog = Library();
        var track = catalog.TracksOf(1)[0];

        Assert.Equal(new[] { "Orff, Carl", "Bach" }, catalog.ComposersOf(track));
        Assert.Equal(new[] { "Bach" }, catalog.ComposersOf(track with { ComposerIds = "99,7" }));
        Assert.Empty(catalog.ComposersOf(catalog.TracksOf(1)[1]));
    }

    [Fact]
    public void Albums_of_a_composer_are_those_with_one_of_their_tracks_by_artist_then_year()
    {
        var catalog = new Catalog(
            Array.Empty<CatalogGenre>(),
            Array.Empty<CatalogArtist>(),
            new[]
            {
                new CatalogAlbum(1, "Late", null, "B", 2000, null, false, 1),
                new CatalogAlbum(2, "Early", null, "B", 1990, null, false, 1),
                new CatalogAlbum(3, "Other", null, "A", 2010, null, false, 1),
                new CatalogAlbum(4, "None", null, "A", 2010, null, false, 1),
            },
            new[]
            {
                new CatalogTrack(1, 1, "t", "B", null, 1, 1, TimeSpan.FromMinutes(3), null, null, "7"),
                new CatalogTrack(2, 1, "t", "B", null, 1, 2, TimeSpan.FromMinutes(3), null, null, "7, 8"),
                new CatalogTrack(3, 2, "t", "B", null, 1, 1, TimeSpan.FromMinutes(3), null, null, "7"),
                new CatalogTrack(4, 3, "t", "A", null, 1, 1, TimeSpan.FromMinutes(3), null, null, "8,7"),
                new CatalogTrack(5, 4, "t", "A", null, 1, 1, TimeSpan.FromMinutes(3), null),
            },
            null,
            composers: [new CatalogComposer(7, "Bach"), new CatalogComposer(8, "Orff, Carl")]);

        Assert.Equal(new[] { 3, 2, 1 }, catalog.AlbumsOfComposer(7).Select(a => a.Id));
        Assert.Equal(new[] { 3, 1 }, catalog.AlbumsOfComposer(8).Select(a => a.Id));
        Assert.Equal(0, catalog.AlbumCountOfComposer(99));
    }

    [Fact]
    public void A_refreshed_album_updates_the_albums_of_a_composer()
    {
        var catalog = Library();
        Assert.Single(catalog.AlbumsOfComposer(7));

        catalog.ReplaceAlbumTracks(1, new[] { catalog.TracksOf(1)[0] with { ComposerIds = "8" } });

        Assert.Empty(catalog.AlbumsOfComposer(7));
        Assert.Single(catalog.AlbumsOfComposer(8));
    }

    [Fact]
    public async Task A_sync_reads_the_composers_and_who_composed_each_track()
    {
        var lms = FakeLms.WithLibrary(artists: 2, albumsPerArtist: 1, tracksPerAlbum: 2);
        lms.Composers.Add(new Artist(50, "Bach", null));
        lms.Tracks[0] = lms.Tracks[0] with { ComposerIds = "50" };
        using var service = Build.Service(lms, new MemoryStore());
        await service.StartAsync();

        await service.SyncAsync();

        var catalog = service.Current!;
        Assert.Equal(new[] { new CatalogComposer(50, "Bach") }, catalog.Composers);
        var track = catalog.SnapshotTracks().Single(t => t.Id == lms.Tracks[0].Id);
        Assert.Equal(new[] { "Bach" }, catalog.ComposersOf(track));
        Assert.Equal(2, catalog.Artists.Count); // composers are not added to the artists
    }

    [Fact]
    public void Composers_survive_a_save_and_load()
    {
        using var dir = new TempFolder();
        var store = new SqliteCatalogStore(dir.File("c.db"));
        var original = Library(Meta);
        store.Save(original);

        var loaded = store.Load()!;

        Assert.Equal(original.Composers, loaded.Composers);
        Assert.Equal(original.TracksOf(1), loaded.TracksOf(1));
    }

    [Fact]
    public void An_index_from_before_composers_loads_and_takes_a_refreshed_album()
    {
        using var dir = new TempFolder();
        var path = dir.File("old.db");
        var store = new SqliteCatalogStore(path);
        store.Save(Library(Meta));
        using (var connection = new SqliteConnection($"Data Source={path};Pooling=False"))
        {
            connection.Open();
            using var command = connection.CreateCommand();
            command.CommandText = "ALTER TABLE tracks DROP COLUMN composer_ids; DROP TABLE composers";
            command.ExecuteNonQuery();
        }

        var old = store.Load()!;
        Assert.Empty(old.Composers);
        Assert.All(old.TracksOf(1), t => Assert.Null(t.ComposerIds));

        store.ReplaceAlbumTracks(1, Library().TracksOf(1));

        Assert.Equal("8,7", store.Load()!.TracksOf(1)[0].ComposerIds);
    }
}
