using System.Globalization;
using Silk.NET.Maths;

namespace Clims.Milk;

/// <summary>
/// Where the mini window was and how wide, in desktop pixels: one line, <c>x y width</c>, in <c>milk/mini.txt</c>. The height
/// follows from the width.
/// </summary>
internal sealed record MiniPlace(Vector2D<int> Position, int Width)
{
    /// <summary>The saved place; null when there is none, or the file cannot be read or makes no sense.</summary>
    public static MiniPlace? Load(string file)
    {
        try
        {
            var parts = File.Exists(file) ? File.ReadAllText(file).Split((char[]?)null, StringSplitOptions.RemoveEmptyEntries) : [];
            return parts.Length == 3 && Number(parts[0], out var x) && Number(parts[1], out var y) && Number(parts[2], out var width) && width > 0
                ? new MiniPlace(new Vector2D<int>(x, y), width)
                : null;
        }
        catch (Exception e) when (e is IOException or UnauthorizedAccessException)
        {
            return null;
        }
    }

    /// <exception cref="IOException">The file cannot be written.</exception>
    /// <exception cref="UnauthorizedAccessException">The same, for want of permission.</exception>
    public void Save(string file)
    {
        Directory.CreateDirectory(Path.GetDirectoryName(file)!);
        File.WriteAllText(file, string.Create(CultureInfo.InvariantCulture, $"{Position.X} {Position.Y} {Width}\n"));
    }

    // Within a million pixels, so that no sum with a monitor's place overflows.
    private static bool Number(string text, out int value) =>
        int.TryParse(text, NumberStyles.AllowLeadingSign, CultureInfo.InvariantCulture, out value) && value is > -1_000_000 and < 1_000_000;
}
