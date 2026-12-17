using System.Runtime.InteropServices;
using ImGuiNET;
using Silk.NET.OpenGL.Extensions.ImGui;

namespace Clims.Milk;

/// <summary>
/// The fonts of everything drawn over the picture: Segoe UI on Windows for the preset list, and two larger cuts for the cards (the
/// title in bold, the other lines regular), each made at the size it is drawn so it stays sharp. They carry Latin with its
/// accents, Greek, Cyrillic and the usual punctuation (dashes, quotes), so names like <c>Motörhead</c> or <c>Сплин</c> read right.
/// </summary>
internal sealed class OverlayFonts
{
    // Pairs of first and last character, ending in 0; ImGui reads them until the atlas is gone, so they stay pinned.
    private static readonly ushort[] Ranges = [0x0020, 0x024F, 0x0370, 0x03FF, 0x0400, 0x04FF, 0x1E00, 0x1EFF, 0x2000, 0x206F, 0x20A0, 0x20CF, 0x2100, 0x214F, 0x2665, 0x2665, 0];
    private static readonly GCHandle Pinned = GCHandle.Alloc(Ranges, GCHandleType.Pinned);

    private OverlayFonts(float baseSize, ImFontPtr title, ImFontPtr line)
    {
        (BaseSize, Title, Line) = (baseSize, title, line);
    }

    /// <summary>The size of the list's text; the cards scale from it.</summary>
    public float BaseSize { get; }

    /// <summary>The track's title on its card.</summary>
    public ImFontPtr Title { get; }

    /// <summary>The artist, album and preset lines.</summary>
    public ImFontPtr Line { get; }

    public const float TitleScale = 1.8f;
    public const float LineScale = 1.15f;

    /// <summary>The mark of a favorite; ImGui's own font, used where there is no Segoe UI, has no heart.</summary>
    public static readonly string Heart = File.Exists(Path("segoeui.ttf")) ? "♥" : "*";

    public static nint GlyphRanges => Pinned.AddrOfPinnedObject();

    /// <summary>The size of the list's text for a window <paramref name="height"/> pixels high.</summary>
    public static int SizeFor(int height) => Math.Clamp(height * 20 / 720, 16, 34);

    /// <summary>The default font for the ImGui controller (the list): Segoe UI when the system has it.</summary>
    public static ImGuiFontConfig? Default(int size) =>
        File.Exists(Path("segoeui.ttf")) ? new ImGuiFontConfig(Path("segoeui.ttf"), size, _ => GlyphRanges) : null;

    /// <summary>
    /// Adds the card fonts to ImGui's atlas. Call it from the controller's configure callback, which runs before the atlas is made
    /// into a texture. Without Segoe UI the default font serves for all.
    /// </summary>
    public static OverlayFonts Add(int size)
    {
        var fonts = ImGui.GetIO().Fonts;
        var regular = Path("segoeui.ttf");
        var bold = File.Exists(Path("segoeuib.ttf")) ? Path("segoeuib.ttf") : regular;
        if (!File.Exists(regular))
        {
            var only = fonts.Fonts[0];
            return new OverlayFonts(size, only, only);
        }

        var title = fonts.AddFontFromFileTTF(bold, size * TitleScale, null, GlyphRanges);
        var line = fonts.AddFontFromFileTTF(regular, size * LineScale, null, GlyphRanges);
        return new OverlayFonts(size, title, line);
    }

    private static string Path(string file) => System.IO.Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.Fonts), file);
}
