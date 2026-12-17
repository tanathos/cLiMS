using Clims.Milk;
using Silk.NET.Maths;

namespace Clims.Milk.Tests;

public sealed class MiniPlaceTests : IDisposable
{
    private readonly string _folder = Path.Combine(Path.GetTempPath(), "clims-mini-" + Guid.NewGuid().ToString("N"));

    private string FilePath => Path.Combine(_folder, "milk", "mini.txt");

    [Fact]
    public void A_saved_place_comes_back_also_left_of_the_first_monitor()
    {
        var place = new MiniPlace(new Vector2D<int>(-1904, 16), 384);

        place.Save(FilePath);

        Assert.Equal(place, MiniPlace.Load(FilePath));
    }

    [Theory]
    [InlineData("")]
    [InlineData("10 20")]
    [InlineData("10 20 wide")]
    [InlineData("10 20 0")]
    [InlineData("2147483647 20 384")]
    public void A_file_that_makes_no_sense_is_no_place(string text)
    {
        Directory.CreateDirectory(Path.GetDirectoryName(FilePath)!);
        File.WriteAllText(FilePath, text);

        Assert.Null(MiniPlace.Load(FilePath));
    }

    [Fact]
    public void No_file_is_no_place() => Assert.Null(MiniPlace.Load(FilePath));

    public void Dispose()
    {
        if (Directory.Exists(_folder))
        {
            Directory.Delete(_folder, recursive: true);
        }
    }
}
