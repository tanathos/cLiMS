using Silk.NET.Maths;

namespace Clims.Milk;

/// <summary>
/// Where the mini window goes: its size on a monitor, and the edges it sticks to. Everything is in desktop pixels; the area is the
/// monitor without its taskbar.
/// </summary>
internal static class Dock
{
    /// <summary>The gap left between the window and the edges it is docked to.</summary>
    public const int Margin = 16;

    /// <summary>How near to its docked place a dragged window is pulled in.</summary>
    public const int Pull = 32;

    public const int MinWidth = 240;

    /// <summary>The first size: a fifth of the area wide, 16:9.</summary>
    public static Vector2D<int> DefaultSize(Rectangle<int> area) => SizeFor(Math.Max(320, area.Size.X / 5), area);

    /// <summary>A 16:9 size of about this width, no smaller than <see cref="MinWidth"/> and no larger than half the area.</summary>
    public static Vector2D<int> SizeFor(int width, Rectangle<int> area)
    {
        var most = Math.Max(MinWidth, Math.Min(area.Size.X / 2, area.Size.Y / 2 * 16 / 9));
        width = Math.Clamp(width, MinWidth, most);
        return new Vector2D<int>(width, width * 9 / 16);
    }

    public static Vector2D<int> BottomRight(Vector2D<int> size, Rectangle<int> area) => area.Origin + area.Size - size - new Vector2D<int>(Margin, Margin);

    /// <summary>The position of a window being dragged: docked to an edge, or a corner (two edges), when it is near or past it.</summary>
    public static Vector2D<int> Snap(Vector2D<int> position, Vector2D<int> size, Rectangle<int> area) => new(
        Snap(position.X, size.X, area.Origin.X, area.Size.X),
        Snap(position.Y, size.Y, area.Origin.Y, area.Size.Y));

    /// <summary>The position after a change of size: the sides nearest to the edges of the area stay where they are.</summary>
    public static Vector2D<int> Resize(Vector2D<int> position, Vector2D<int> from, Vector2D<int> to, Rectangle<int> area) => new(
        Resize(position.X, from.X, to.X, area.Origin.X, area.Size.X),
        Resize(position.Y, from.Y, to.Y, area.Origin.Y, area.Size.Y));

    /// <summary>The nearest position with the whole window in the area.</summary>
    public static Vector2D<int> Inside(Vector2D<int> position, Vector2D<int> size, Rectangle<int> area) => new(
        Math.Clamp(position.X, area.Origin.X, Math.Max(area.Origin.X, area.Origin.X + area.Size.X - size.X)),
        Math.Clamp(position.Y, area.Origin.Y, Math.Max(area.Origin.Y, area.Origin.Y + area.Size.Y - size.Y)));

    /// <summary>The area a point is in, else the nearest one; null when there are none.</summary>
    public static Rectangle<int>? AreaAt(Vector2D<int> point, IReadOnlyList<Rectangle<int>> areas) =>
        areas.Count == 0 ? null : areas.MinBy(a =>
        {
            var away = Inside(point, Vector2D<int>.Zero, a) - point;
            return (long)away.X * away.X + (long)away.Y * away.Y;
        });

    private static int Snap(int at, int length, int start, int room)
    {
        var first = start + Margin;
        var last = start + room - length - Margin;
        return at <= first + Pull ? first : at >= last - Pull ? last : at;
    }

    private static int Resize(int at, int from, int to, int start, int room)
    {
        var before = at - start;
        var after = start + room - (at + from);
        return after < before ? at + from - to : at;
    }
}
