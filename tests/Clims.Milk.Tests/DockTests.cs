using Clims.Milk;
using Silk.NET.Maths;

namespace Clims.Milk.Tests;

public class DockTests
{
    private static readonly Rectangle<int> Area = new(0, 0, 1920, 1040);
    private static readonly Vector2D<int> Size = new(384, 216);

    [Fact]
    public void It_starts_a_fifth_of_the_screen_wide_in_the_bottom_right_corner()
    {
        Assert.Equal(Size, Dock.DefaultSize(Area));
        Assert.Equal(new Vector2D<int>(1520, 808), Dock.BottomRight(Size, Area));
    }

    [Theory]
    [InlineData(1500, 790, 1520, 808)] // near the bottom right corner
    [InlineData(-10, 40, 16, 16)] // a little outside the top left one
    [InlineData(1800, 1000, 1520, 808)] // pushed well past it
    [InlineData(700, 20, 700, 16)] // an edge only
    [InlineData(700, 400, 700, 400)] // free
    public void A_dragged_window_is_pulled_to_near_edges(int x, int y, int toX, int toY) =>
        Assert.Equal(new Vector2D<int>(toX, toY), Dock.Snap(new(x, y), Size, Area));

    [Fact]
    public void Edges_are_those_of_the_monitor_also_left_of_the_first() =>
        Assert.Equal(new Vector2D<int>(-1904, 116), Dock.Snap(new(-1910, 110), Size, new Rectangle<int>(-1920, 100, 1920, 1080)));

    [Fact]
    public void A_resize_keeps_the_docked_corner()
    {
        var to = new Vector2D<int>(480, 270);

        Assert.Equal(Dock.BottomRight(to, Area), Dock.Resize(Dock.BottomRight(Size, Area), Size, to, Area));
        Assert.Equal(new Vector2D<int>(16, 16), Dock.Resize(new(16, 16), Size, to, Area));
    }

    [Fact]
    public void The_size_stays_between_the_smallest_and_half_the_screen()
    {
        Assert.Equal(240, Dock.SizeFor(10, Area).X);
        var most = Dock.SizeFor(5000, Area);
        Assert.True(most.X <= 960 && most.Y <= 520);
    }

    [Fact]
    public void A_point_off_every_monitor_belongs_to_the_nearest()
    {
        var right = new Rectangle<int>(1920, 0, 1280, 1000);

        Assert.Equal(right, Dock.AreaAt(new(2000, 500), [Area, right]));
        Assert.Equal(right, Dock.AreaAt(new(4000, 500), [Area, right]));
        Assert.Null(Dock.AreaAt(new(0, 0), []));
    }

    [Fact]
    public void A_place_outside_is_brought_back_in() =>
        Assert.Equal(new Vector2D<int>(1536, 0), Dock.Inside(new(3000, -50), Size, Area));
}
