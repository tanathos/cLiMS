using Clims.Lms;

namespace Clims.Catalog.Tests;

public class SeveralArtistsTests
{
    private static string? Name(int id) => id switch { 1 => "Bell Witch", 2 => "Aerial Ruin", 3 => "Rob King", _ => null };

    [Fact]
    public void The_first_artist_leads_and_the_others_follow()
    {
        Assert.Equal("Bell Witch, Aerial Ruin", ArtistNames.Join("2,1", 1, "Bell Witch", Name));
        Assert.Equal("Bell Witch, Aerial Ruin, Rob King", ArtistNames.Join("1,2,99,3", 1, "Bell Witch", Name));
    }

    [Theory]
    [InlineData(null)]
    [InlineData("1")]
    [InlineData("1,99")]
    public void One_known_artist_needs_no_list(string? ids) => Assert.Null(ArtistNames.Join(ids, 1, "Bell Witch", Name));

    [Fact]
    public async Task A_sync_names_every_artist_and_keeps_them_in_the_index()
    {
        var lms = FakeLms.WithLibrary(artists: 2, albumsPerArtist: 1, tracksPerAlbum: 2);
        lms.Albums[0] = lms.Albums[0] with { ArtistIds = "1,2" };
        lms.Tracks[0] = lms.Tracks[0] with { ArtistId = 1, Artist = "Artist 1", ArtistIds = "1,2" };
        using var dir = new TempFolder();
        var store = new SqliteCatalogStore(dir.File("c.db"));
        using var service = Build.Service(lms, new MemoryStore());
        await service.StartAsync();

        await service.SyncAsync();

        store.Save(service.Current!);
        var loaded = store.Load()!;
        var album = loaded.Album(lms.Albums[0].Id)!;
        Assert.Equal("Artist 1, Artist 2", album.DisplayArtist);
        Assert.Equal("Artist 1", album.ArtistName); // still the one the album is filed and looked up under
        var track = loaded.TracksOf(album.Id)[0];
        Assert.Equal("Artist 1, Artist 2", track.DisplayArtist);
        Assert.Equal("Artist 1", track.Artist);
        Assert.Equal("Artist 2", loaded.Album(lms.Albums[1].Id)!.DisplayArtist);
        Assert.Contains(loaded.Search(SearchQuery.Parse("Artist 2"), 10, 10, 10, 10).Albums.Items, a => a.Id == album.Id);
    }

    [Fact]
    public async Task A_shared_album_is_listed_under_each_of_its_artists()
    {
        var lms = FakeLms.WithLibrary(artists: 2, albumsPerArtist: 1, tracksPerAlbum: 1);
        var shared = lms.Albums[0] = lms.Albums[0] with { ArtistIds = "1,2" };
        using var service = Build.Service(lms, new MemoryStore());
        await service.StartAsync();

        await service.SyncAsync();

        var catalog = service.Current!;
        Assert.Contains(catalog.AlbumsOfArtist(1), a => a.Id == shared.Id);
        Assert.Contains(catalog.AlbumsOfArtist(2), a => a.Id == shared.Id);
        Assert.Equal(2, catalog.AlbumCountOf(2));
        Assert.Equal(2, catalog.Albums.Count); // still one album in the library
        Assert.Equal(new[] { new CatalogArtist(1, "Artist 1"), new CatalogArtist(2, "Artist 2") }, catalog.ArtistsOf(catalog.Album(shared.Id)!));
    }

    [Fact]
    public async Task An_index_that_read_less_is_offered_a_resync_once()
    {
        var lms = FakeLms.WithLibrary();
        var store = new MemoryStore();
        using (var first = Build.Service(lms, store))
        {
            await first.StartAsync();
            await first.SyncAsync();
        }

        var full = store.Load()!;
        store.Save(new Catalog(full.Genres, full.Artists, full.Albums, full.SnapshotTracks(), full.Meta! with { Details = 0 }));
        using var service = Build.Service(lms, store);
        var prompts = new List<SyncPromptReason>();
        service.PromptRequested += p => prompts.Add(p.Reason);

        await service.StartAsync();
        service.DeferSync();
        await service.CheckServerAsync();

        Assert.Equal(new[] { SyncPromptReason.IndexOutdated }, prompts);
        Assert.Equal(SyncState.Synced, service.Status.State);
    }
}
