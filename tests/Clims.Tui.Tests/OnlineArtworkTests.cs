using Clims.Tui.Ui;

namespace Clims.Tui.Tests;

public class OnlineArtworkTests
{
    [Theory]
    [InlineData("/imageproxy/https%3A%2F%2Fi.scdn.co%2Fimage%2Fab67/image.png", "/imageproxy/https%3A%2F%2Fi.scdn.co%2Fimage%2Fab67/image_100x100_m.png")]
    [InlineData("https://i.scdn.co/image/ab67", "/imageproxy/https%3A%2F%2Fi.scdn.co%2Fimage%2Fab67/image_100x100_m.png")]
    [InlineData("plugins/SpotOn/html/images/album.png", "/plugins/SpotOn/html/images/album_100x100_m.png")]
    [InlineData("/music/12/cover_300x300_o.jpg", "/music/12/cover_300x300_o.jpg")]
    [InlineData("/imageproxy/https%3A%2F%2Fi.scdn.co%2Fimage%2Fab67", "/imageproxy/https%3A%2F%2Fi.scdn.co%2Fimage%2Fab67")]
    [InlineData("/html/images/radio.png?x=1", "/html/images/radio.png?x=1")]
    public void A_picture_is_asked_from_the_server_scaled_when_it_can_be(string image, string expected)
    {
        Assert.Equal(expected, OnlineArtwork.PathOf(image));
    }

    [Fact]
    public void No_picture_gives_no_path()
    {
        Assert.Null(OnlineArtwork.PathOf(null));
        Assert.Null(OnlineArtwork.PathOf("  "));
    }

    [Theory]
    [InlineData("/imageproxy/https%3A%2F%2Fcdn%2Fa/image.png", true)]
    [InlineData("https://cdn/a.jpg", true)]
    [InlineData("plugins/SpotOn/html/images/home.png", false)]
    [InlineData("/plugins/Spotty/html/images/icon.png", false)]
    [InlineData("html/images/musicfolder.png", false)]
    [InlineData(null, false)]
    public void Only_real_artwork_counts_not_the_icons_of_a_menu(string? image, bool artwork)
    {
        Assert.Equal(artwork, OnlineArtwork.IsArtwork(image));
    }
}
