namespace Clims.Milk.Tests;

public sealed class FavoritesTests : IDisposable
{
    private readonly string _folder = Directory.CreateTempSubdirectory("clims-milk-test-").FullName;
    private static readonly PresetEntry Swarm = new(0, "Geiss - Swarm", "Particles", "pack/Particles/Geiss - Swarm.milk");
    private static readonly PresetEntry Submarine = new(1, "submarine", "Fractal", "pack/Fractal/submarine.milk");

    private string FilePath => Path.Combine(_folder, "milk", "favorites.txt");

    public void Dispose() => Directory.Delete(_folder, recursive: true);

    [Fact]
    public void A_saved_preset_is_still_a_favorite_after_a_restart()
    {
        Assert.True(new Favorites(FilePath).Toggle(Swarm));

        var later = new Favorites(FilePath);
        Assert.True(later.Contains(Swarm));
        Assert.False(later.Contains(Submarine));
    }

    [Fact]
    public void Saving_a_favorite_again_removes_it()
    {
        var favorites = new Favorites(FilePath);
        favorites.Toggle(Swarm);

        Assert.False(favorites.Toggle(Swarm));
        Assert.False(favorites.Contains(Swarm));
        Assert.Empty(File.ReadAllLines(FilePath));
    }

    [Fact]
    public void What_another_window_saved_is_kept()
    {
        var first = new Favorites(FilePath);
        var second = new Favorites(FilePath);

        first.Toggle(Swarm);
        second.Toggle(Submarine);

        Assert.Equal([Swarm.Path, Submarine.Path], File.ReadAllLines(FilePath));
        Assert.True(second.Contains(Swarm));
    }

    [Fact]
    public void The_favorites_list_keeps_the_places_in_the_playlist()
    {
        var root = Path.Combine(_folder, "presets");
        var all = new PresetList([Path.Combine(root, "pack", "a.milk"), Path.Combine(root, "pack", "Dancer", "b.milk")], root);
        var favorites = new Favorites(FilePath);
        favorites.Toggle(all.AtPosition(1)!);

        var only = all.Only(favorites.Contains);

        Assert.Equal(1, only.Count);
        Assert.Equal(1, only.All[0].Index);
        Assert.Equal("pack/Dancer/b.milk", only.All[0].Path);
        Assert.Empty(only.Filter("a.milk"));
    }
}
