using System.Diagnostics;
using System.Numerics;
using ImGuiNET;
using Silk.NET.OpenGL;

namespace Clims.Milk;

/// <summary>
/// The two cards over the picture, each shown for 8 seconds when its subject changes (and again with <c>I</c>): bottom left the
/// playing track (cover, artist, title in bold, album and year), bottom right the preset. No box: a soft shade from the corner and
/// a shadow under the text keep them readable over any preset. Drawn under the preset list, so the list dims them too.
/// </summary>
internal sealed class InfoCards : IDisposable
{
    private static readonly Vector4 Accent = new(0.55f, 0.75f, 1f, 1f);
    private static readonly Vector4 White = new(1f, 1f, 1f, 1f);
    private static readonly Vector4 Soft = new(1f, 1f, 1f, 0.72f);

    private readonly GL _gl;
    private readonly Stopwatch _clock = Stopwatch.StartNew();
    private NowPlaying? _track;
    private uint _cover;
    private TimeSpan _trackAt = TimeSpan.MinValue;
    private string _preset = "";
    private string _presetLabel = "";
    private TimeSpan _presetAt = TimeSpan.MinValue;
    private float _textSize;
    private bool _compact;

    public InfoCards(GL gl) => _gl = gl;

    /// <summary>A new track: its card, with the cover made into a texture (on the render thread, which owns the context).</summary>
    public void ShowTrack(NowPlaying track, CoverImage? cover)
    {
        _track = track;
        DeleteCover();
        if (cover is not null)
        {
            _cover = Upload(cover);
        }

        _trackAt = _clock.Elapsed;
    }

    /// <param name="label">The small line above the name: what it is, or what just happened to it.</param>
    public void ShowPreset(string name, string label)
    {
        (_preset, _presetLabel) = (name, label);
        _presetAt = _clock.Elapsed;
    }

    /// <summary>Both cards again, for another 8 seconds.</summary>
    public void ShowAgain()
    {
        if (_track is not null)
        {
            _trackAt = _clock.Elapsed;
        }

        if (_preset.Length > 0)
        {
            _presetAt = _clock.Elapsed;
        }
    }

    /// <param name="compact">For the mini window: smaller text, and the preset at the top, so each card has the whole width.</param>
    public void Draw(OverlayFonts fonts, bool compact)
    {
        var screen = ImGui.GetIO().DisplaySize;
        _compact = compact;
        _textSize = compact ? Math.Clamp(screen.Y * 0.062f, 12, fonts.BaseSize) : fonts.BaseSize;
        var list = ImGui.GetBackgroundDrawList();
        var margin = MathF.Round(screen.Y * 0.045f);
        var now = _clock.Elapsed;
        if (_track is { } track && CardFade.Alpha(now - _trackAt) is > 0 and var trackAlpha)
        {
            DrawTrack(list, fonts, screen, margin, track, trackAlpha);
        }

        if (_preset.Length > 0 && CardFade.Alpha(now - _presetAt) is > 0 and var presetAlpha)
        {
            DrawPreset(list, fonts, screen, margin, presetAlpha);
        }
    }

    private void DrawTrack(ImDrawListPtr list, OverlayFonts fonts, Vector2 screen, float margin, NowPlaying track, float alpha)
    {
        var lineSize = _textSize * OverlayFonts.LineScale;
        var titleSize = _textSize * OverlayFonts.TitleScale;
        var gap = MathF.Round(lineSize * 0.15f);
        var height = lineSize + titleSize + lineSize + gap * 2;
        var top = screen.Y - margin - height;
        var x = margin;
        var maxText = _compact ? screen.X - margin : screen.X * 0.6f; // the preset card keeps the right third

        // A shade rising from the bottom left corner, under everything.
        var shadeTop = top - margin;
        var shadeRight = MathF.Min(screen.X, margin + height + maxText * 0.8f + margin * 2);
        list.AddRectFilledMultiColor(new Vector2(0, shadeTop), new Vector2(shadeRight, screen.Y),
            Color(0, 0, 0, 0.10f * alpha), Color(0, 0, 0, 0), Color(0, 0, 0, 0), Color(0, 0, 0, 0.55f * alpha));

        if (_cover != 0)
        {
            var p0 = new Vector2(x, top);
            var p1 = p0 + new Vector2(height, height);
            list.AddRectFilled(p0 + new Vector2(3, 3), p1 + new Vector2(3, 3), Color(0, 0, 0, 0.45f * alpha), 3);
            list.AddImageRounded((nint)_cover, p0, p1, Vector2.Zero, Vector2.One, Color(1, 1, 1, alpha), 3);
            x += height + MathF.Round(lineSize * 0.7f);
        }

        var width = maxText - x;
        var y = top;
        Text(list, fonts.Line, lineSize, new Vector2(x, y), Fit(fonts.Line, lineSize, track.Artist, width), Accent, alpha);
        y += lineSize + gap;
        Text(list, fonts.Title, titleSize, new Vector2(x, y - titleSize * 0.08f), Fit(fonts.Title, titleSize, track.Title, width), White, alpha);
        y += titleSize + gap;
        Text(list, fonts.Line, lineSize, new Vector2(x, y), Fit(fonts.Line, lineSize, track.Album, width), Soft, alpha);
    }

    private void DrawPreset(ImDrawListPtr list, OverlayFonts fonts, Vector2 screen, float margin, float alpha)
    {
        var lineSize = _textSize * OverlayFonts.LineScale;
        var labelSize = _textSize * 0.9f;
        var name = Fit(fonts.Line, lineSize, _preset, _compact ? screen.X - margin * 2 : screen.X * 0.3f);
        var nameWidth = fonts.Line.CalcTextSizeA(lineSize, float.MaxValue, 0, name).X;
        var labelWidth = fonts.Line.CalcTextSizeA(labelSize, float.MaxValue, 0, _presetLabel).X;
        var right = screen.X - margin;
        var labelGap = MathF.Round(labelSize * 0.2f);
        var labelY = _compact ? margin : screen.Y - margin - lineSize - labelGap - labelSize;
        var nameY = labelY + labelSize + labelGap;

        // A shade from the corner, as for the track: the bottom right one, or the top right one in the mini window.
        var shadeLeft = right - MathF.Max(nameWidth, labelWidth) - margin * 2;
        var (atCorner, away) = (Color(0, 0, 0, 0.5f * alpha), Color(0, 0, 0, 0.10f * alpha));
        list.AddRectFilledMultiColor(new Vector2(shadeLeft, _compact ? 0 : labelY - margin), new Vector2(screen.X, _compact ? nameY + lineSize + margin : screen.Y),
            Color(0, 0, 0, 0), _compact ? atCorner : away, _compact ? away : atCorner, Color(0, 0, 0, 0));
        Text(list, fonts.Line, labelSize, new Vector2(right - labelWidth, labelY), _presetLabel, Soft with { W = 0.55f }, alpha);
        Text(list, fonts.Line, lineSize, new Vector2(right - nameWidth, nameY), name, White with { W = 0.9f }, alpha);
    }

    /// <summary>Text with a shadow under it, at <paramref name="alpha"/> of its colour.</summary>
    private static void Text(ImDrawListPtr list, ImFontPtr font, float size, Vector2 at, string text, Vector4 color, float alpha)
    {
        if (text.Length == 0)
        {
            return;
        }

        var shadow = MathF.Max(1, MathF.Round(size / 22));
        list.AddText(font, size, at + new Vector2(shadow, shadow), Color(0, 0, 0, 0.7f * alpha), text);
        list.AddText(font, size, at, Color(color.X, color.Y, color.Z, color.W * alpha), text);
    }

    /// <summary><paramref name="text"/>, cut with an ellipsis to fit <paramref name="width"/>.</summary>
    private static string Fit(ImFontPtr font, float size, string text, float width)
    {
        if (font.CalcTextSizeA(size, float.MaxValue, 0, text).X <= width)
        {
            return text;
        }

        var (low, high) = (0, text.Length);
        while (low < high)
        {
            var mid = (low + high + 1) / 2;
            if (font.CalcTextSizeA(size, float.MaxValue, 0, text[..mid].TrimEnd() + "…").X <= width)
            {
                low = mid;
            }
            else
            {
                high = mid - 1;
            }
        }

        return text[..low].TrimEnd() + "…";
    }

    private static uint Color(float r, float g, float b, float a) => ImGui.GetColorU32(new Vector4(r, g, b, a));

    private unsafe uint Upload(CoverImage image)
    {
        var texture = _gl.GenTexture();
        _gl.BindTexture(TextureTarget.Texture2D, texture);
        _gl.TexParameter(TextureTarget.Texture2D, TextureParameterName.TextureMinFilter, (int)TextureMinFilter.Linear);
        _gl.TexParameter(TextureTarget.Texture2D, TextureParameterName.TextureMagFilter, (int)TextureMagFilter.Linear);
        _gl.TexParameter(TextureTarget.Texture2D, TextureParameterName.TextureWrapS, (int)TextureWrapMode.ClampToEdge);
        _gl.TexParameter(TextureTarget.Texture2D, TextureParameterName.TextureWrapT, (int)TextureWrapMode.ClampToEdge);
        _gl.PixelStore(PixelStoreParameter.UnpackAlignment, 1);
        fixed (byte* pixels = image.Rgba)
        {
            _gl.TexImage2D(TextureTarget.Texture2D, 0, InternalFormat.Rgba, (uint)image.Width, (uint)image.Height, 0, PixelFormat.Rgba, PixelType.UnsignedByte, pixels);
        }

        _gl.BindTexture(TextureTarget.Texture2D, 0);
        return texture;
    }

    private void DeleteCover()
    {
        if (_cover != 0)
        {
            _gl.DeleteTexture(_cover);
            _cover = 0;
        }
    }

    public void Dispose() => DeleteCover();
}
