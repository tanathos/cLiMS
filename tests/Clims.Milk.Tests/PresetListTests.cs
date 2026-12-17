using Clims.Milk;

namespace Clims.Milk.Tests;

public class PresetListTests
{
    private static readonly string Root = Path.Combine(Path.GetTempPath(), "presets");

    private static string P(params string[] parts) => Path.Combine([Root, .. parts]);

    private static PresetList Create() => new(
    [
        P("cream-of-the-crop", "Dancer", "Glowsticks Mirror", "Royal - Mashup (107).milk"),
        P("cream-of-the-crop", "Dancer", "Glowsticks Mirror", "Royal - Mashup (14).milk"),
        P("cream-of-the-crop", "Fractal", "Core", "fiShbRaiN - submarine.milk"),
        P("cream-of-the-crop", "Particles", "Points", "Geiss - Swarm.milk"),
    ], Root);

    [Fact]
    public void Presets_are_listed_by_name_with_numbers_by_value_and_the_single_pack_folder_left_out()
    {
        var list = Create();

        Assert.Equal(new[] { "fiShbRaiN - submarine", "Geiss - Swarm", "Royal - Mashup (14)", "Royal - Mashup (107)" }, list.All.Select(e => e.Name));
        Assert.Equal("Dancer/Glowsticks Mirror", list.All[2].Folder);
        Assert.Equal(1, list.All[2].Index); // its place in the playlist, not in the list
    }

    [Fact]
    public void Several_packs_keep_their_folder()
    {
        var list = new PresetList([P("pack-a", "x.milk"), P("pack-b", "Dancer", "y.milk")], Root);

        Assert.Equal(new[] { "pack-a", "pack-b/Dancer" }, list.All.Select(e => e.Folder));
    }

    [Theory]
    [InlineData("", 4)]
    [InlineData("mashup", 2)]
    [InlineData("GLOW mirror", 2)] // words of the folder, case ignored
    [InlineData("mirror 107", 1)]  // in any order, name and folder together
    [InlineData("swarm points", 1)]
    [InlineData("swarm fractal", 0)]
    public void Every_word_must_appear_in_the_name_or_the_folder(string query, int matches) =>
        Assert.Equal(matches, Create().Filter(query).Count);

    [Fact]
    public void A_playlist_position_finds_its_preset()
    {
        var list = Create();

        Assert.Equal("fiShbRaiN - submarine", list.AtPosition(2)?.Name);
        Assert.Null(list.AtPosition(4));
        Assert.Null(list.AtPosition(-1));
    }

    [Theory]
    [InlineData("a (2)", "a (10)", -1)]
    [InlineData("a (010)", "a (10)", 0)]
    [InlineData("Alpha", "alpha", 0)]
    [InlineData("alpha", "alpha 2", -1)]
    [InlineData("b", "a", 1)]
    public void Natural_order_compares_numbers_by_value(string a, string b, int sign) =>
        Assert.Equal(sign, Math.Sign(PresetList.Natural(a, b)));

    [Theory]
    [InlineData(5, 1, 10, 6)]
    [InlineData(9, 1, 10, 9)]
    [InlineData(2, -20, 10, 0)]
    [InlineData(0, 3, 0, 0)]
    public void The_highlight_stays_inside_the_list(int highlight, int delta, int count, int expected) =>
        Assert.Equal(expected, PresetBrowser.Move(highlight, delta, count));
}
