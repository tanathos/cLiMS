using Clims.Lms;
using Clims.Milk;

namespace Clims.Milk.Tests;

public class NowPlayingTests
{
    private static readonly Uri Server = new("http://192.168.1.20:9000/");

    private static Track Track(int id = 42, string title = "Serpent on the Cross", string? artist = "Paradise Lost", string? album = "Ascension",
        int? year = 2025, string? artwork = "a1b2c3", bool remote = false, string? station = null) =>
        new(id, title, artist, 1, album, 2, 1, 1, TimeSpan.FromMinutes(5), year, null, null, null, artwork, null, null, null, null, null, null, remote, station);

    [Fact]
    public void A_file_shows_its_artist_title_and_album_with_the_year_and_its_cover_at_300_px()
    {
        var now = NowPlaying.From(Track(), Server)!;

        Assert.Equal(("Paradise Lost", "Serpent on the Cross", "Ascension  ·  2025"), (now.Artist, now.Title, now.Album));
        Assert.Equal("http://192.168.1.20:9000/music/a1b2c3/cover_300x300_o.jpg", now.Cover?.ToString());
    }

    [Fact]
    public void A_stream_shows_its_station_and_its_cover_comes_through_the_image_proxy_scaled()
    {
        var now = NowPlaying.From(Track(id: -5, title: "Song", album: null, year: null, artwork: "/imageproxy/https%3A%2F%2Fcdn%2Fx/image.png", remote: true, station: "Radio Paradise"), Server)!;

        Assert.Equal("Radio Paradise", now.Album);
        Assert.Equal("http://192.168.1.20:9000/imageproxy/https%3A%2F%2Fcdn%2Fx/image_300x300_m.png", now.Cover?.ToString());
    }

    [Fact]
    public void Without_an_artwork_id_a_file_asks_by_track_id_and_a_stream_has_no_cover()
    {
        Assert.Equal("http://192.168.1.20:9000/music/42/cover_300x300_o.jpg", NowPlaying.From(Track(artwork: null), Server)!.Cover?.ToString());
        Assert.Null(NowPlaying.From(Track(id: -1, artwork: null, remote: true), Server)!.Cover);
    }

    [Fact]
    public void The_key_changes_with_the_song_of_a_stream_and_nothing_playing_gives_no_card()
    {
        var first = NowPlaying.From(Track(id: -5, title: "One", remote: true), Server)!;
        var second = NowPlaying.From(Track(id: -5, title: "Two", remote: true), Server)!;

        Assert.NotEqual(first.Key, second.Key);
        Assert.Null(NowPlaying.From(null, Server));
        Assert.Null(NowPlaying.From(Track(title: " "), Server));
    }

    [Theory]
    [InlineData(-1.0, 0f)]
    [InlineData(0.25, 0.5f)]
    [InlineData(4.0, 1f)]
    [InlineData(7.4, 0.5f)]
    [InlineData(8.0, 0f)]
    public void A_card_fades_in_stays_and_fades_out_over_eight_seconds(double seconds, float alpha) =>
        Assert.Equal(alpha, CardFade.Alpha(TimeSpan.FromSeconds(seconds)), 3);
}
