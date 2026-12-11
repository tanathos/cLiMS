using Clims.Catalog;
using Clims.Tui.Ui;

namespace Clims.Tui.Tests;

public class ArtistLineTests
{
    private static readonly CatalogArtist[] Two = [new(1, "Bell Witch"), new(2, "Aerial Ruin")];

    [Fact]
    public void Each_name_has_its_own_stretch_of_the_line()
    {
        var line = ArtistLine.Text(Two);

        Assert.Equal("Bell Witch, Aerial Ruin", line);
        Assert.Equal(new[] { "Bell Witch", "Aerial Ruin" }, ArtistLine.Spans(Two, line.Length).Select(s => line.Substring(s.Start, s.Length)));
    }

    [Fact]
    public void A_cut_line_cuts_the_last_name_that_shows()
    {
        Assert.Equal(new[] { (0, 10), (12, 3) }, ArtistLine.Spans(Two, 15).Select(s => (s.Start, s.Length)));
        Assert.Single(ArtistLine.Spans(Two, 11));
    }
}
