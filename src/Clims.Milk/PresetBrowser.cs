using System.Numerics;
using ImGuiNET;

namespace Clims.Milk;

/// <summary>
/// The preset list (<c>L</c>), or the favorites alone (<c>K</c>): a panel half the width of the window over the dimmed picture, with a search box and every preset by
/// name. Typing filters; Up, Down, Page Up and Page Down move the highlight; Enter or a double click plays the preset and closes the
/// panel, a single click plays it and keeps the panel open (to try a few); Esc closes it. The picture keeps running behind it.
/// </summary>
internal sealed class PresetBrowser(Favorites favorites)
{
    private const uint Dim = 0x99000000; // ABGR: black at 60 %
    private static readonly Vector4 Playing = new(0.55f, 0.75f, 1f, 1f);
    private static readonly Vector4 Heart = new(1f, 0.45f, 0.5f, 1f);
    private static readonly Vector4 Highlight = new(0.26f, 0.45f, 0.75f, 1f);
    private static readonly Vector4 Hover = new(1f, 1f, 1f, 0.08f);

    private PresetList? _list;
    private IReadOnlyList<PresetEntry> _shown = [];
    private string _query = "";
    private bool _favoritesOnly;
    private int _highlight;
    private int _playing = -1;
    private bool _focusSearch;
    private bool _scrollToHighlight;

    /// <summary>A preset was chosen: its playlist position, and whether the panel closed with it.</summary>
    public event Action<int, bool>? Chosen;

    public bool IsOpen { get; private set; }

    /// <summary>Opens the panel on every preset, or on the favorites alone, with the playing one highlighted and in view.</summary>
    public void Open(PresetList presets, int playing, bool favoritesOnly)
    {
        _favoritesOnly = favoritesOnly;
        var list = favoritesOnly ? presets.Only(favorites.Contains) : presets;
        (_list, _playing, _query, IsOpen) = (list, playing, "", true);
        _shown = list.All;
        _highlight = Math.Max(0, IndexOf(_shown, playing));
        (_focusSearch, _scrollToHighlight) = (true, true);
    }

    public void Close() => IsOpen = false;

    /// <summary>The playing preset changed (the timer, or a key): it is marked in the list.</summary>
    public void SetPlaying(int position) => _playing = position;

    /// <summary>Draws the panel for this frame, between the ImGui controller's Update and Render.</summary>
    public void Draw()
    {
        if (!IsOpen || _list is null)
        {
            return;
        }

        var io = ImGui.GetIO();
        var screen = io.DisplaySize;
        ImGui.GetBackgroundDrawList().AddRectFilled(Vector2.Zero, screen, Dim);

        var size = new Vector2(MathF.Max(360, screen.X * 0.5f), screen.Y * 0.85f);
        ImGui.SetNextWindowPos((screen - size) / 2);
        ImGui.SetNextWindowSize(size);
        ImGui.SetNextWindowBgAlpha(0.92f);
        const ImGuiWindowFlags flags = ImGuiWindowFlags.NoTitleBar | ImGuiWindowFlags.NoResize | ImGuiWindowFlags.NoMove
            | ImGuiWindowFlags.NoCollapse | ImGuiWindowFlags.NoSavedSettings | ImGuiWindowFlags.NoScrollbar;
        if (!ImGui.Begin("Presets", flags))
        {
            ImGui.End();
            return;
        }

        ImGui.Text(_favoritesOnly ? "Favorites" : "Presets");
        ImGui.SameLine();
        ImGui.TextDisabled(_shown.Count == _list.Count ? $"{_list.Count}" : $"{_shown.Count} of {_list.Count}");

        ImGui.SetNextItemWidth(-1);
        if (_focusSearch)
        {
            // Asked for on the opening frame, it takes effect on the next: the key that opened the panel is not typed into it.
            ImGui.SetKeyboardFocusHere();
            _focusSearch = false;
        }

        if (ImGui.InputTextWithHint("##search", "Search: words of the name or folder", ref _query, 200))
        {
            _shown = _list.Filter(_query);
            _highlight = 0;
            var playingRow = IndexOf(_shown, _playing);
            if (_query.Length == 0 && playingRow >= 0)
            {
                _highlight = playingRow;
            }

            _scrollToHighlight = true;
        }

        var footer = ImGui.GetTextLineHeightWithSpacing() + ImGui.GetStyle().ItemSpacing.Y;
        var listHeight = ImGui.GetContentRegionAvail().Y - footer;
        var rowHeight = ImGui.GetTextLineHeightWithSpacing();
        var page = Math.Max(1, (int)(listHeight / rowHeight) - 1);
        HandleKeys(page);

        // The highlighted row is the strong one; the row under the pointer only lights up a little, so the two are not confused.
        ImGui.PushStyleColor(ImGuiCol.Header, Highlight);
        ImGui.PushStyleColor(ImGuiCol.HeaderHovered, Hover);
        ImGui.PushStyleColor(ImGuiCol.HeaderActive, Highlight);
        ImGui.BeginChild("list", new Vector2(0, listHeight));
        if (_scrollToHighlight)
        {
            ImGui.SetScrollY(MathF.Max(0, _highlight * rowHeight - listHeight / 2 + rowHeight));
            _scrollToHighlight = false;
        }

        if (_list.Count == 0)
        {
            ImGui.TextDisabled("No favorites yet: press S while a preset plays to save it.");
        }

        DrawRows();
        ImGui.EndChild();
        ImGui.PopStyleColor(3);

        ImGui.TextDisabled("Up/Down, PgUp/PgDn move  ·  Enter or double click play  ·  click try it  ·  Esc close");
        ImGui.End();
    }

    /// <summary>The highlight after a move of <paramref name="delta"/> rows in a list of <paramref name="count"/>, kept inside it.</summary>
    public static int Move(int highlight, int delta, int count) => count == 0 ? 0 : Math.Clamp(highlight + delta, 0, count - 1);

    private void HandleKeys(int page)
    {
        var delta = 0;
        if (ImGui.IsKeyPressed(ImGuiKey.DownArrow)) delta = 1;
        if (ImGui.IsKeyPressed(ImGuiKey.UpArrow)) delta = -1;
        if (ImGui.IsKeyPressed(ImGuiKey.PageDown)) delta = page;
        if (ImGui.IsKeyPressed(ImGuiKey.PageUp)) delta = -page;
        if (delta != 0)
        {
            _highlight = Move(_highlight, delta, _shown.Count);
            _scrollToHighlight = true;
        }

        if ((ImGui.IsKeyPressed(ImGuiKey.Enter) || ImGui.IsKeyPressed(ImGuiKey.KeypadEnter)) && _highlight < _shown.Count)
        {
            Choose(_shown[_highlight], close: true);
        }
    }

    private unsafe void DrawRows()
    {
        var clipper = new ImGuiListClipperPtr(ImGuiNative.ImGuiListClipper_ImGuiListClipper());
        clipper.Begin(_shown.Count);
        while (clipper.Step())
        {
            for (var i = clipper.DisplayStart; i < clipper.DisplayEnd; i++)
            {
                var entry = _shown[i];
                var playing = entry.Index == _playing;
                if (playing)
                {
                    ImGui.PushStyleColor(ImGuiCol.Text, Playing);
                }

                if (ImGui.Selectable($"{entry.Name}##{entry.Index}", i == _highlight, ImGuiSelectableFlags.AllowDoubleClick))
                {
                    _highlight = i;
                    Choose(entry, close: ImGui.IsMouseDoubleClicked(ImGuiMouseButton.Left));
                }

                if (playing)
                {
                    ImGui.PopStyleColor();
                }

                if (!_favoritesOnly && favorites.Contains(entry))
                {
                    ImGui.SameLine();
                    ImGui.TextColored(Heart, OverlayFonts.Heart);
                }

                if (entry.Folder.Length > 0)
                {
                    ImGui.SameLine();
                    ImGui.TextDisabled(entry.Folder);
                }
            }
        }

        clipper.End();
        clipper.Destroy();
    }

    private void Choose(PresetEntry entry, bool close)
    {
        _playing = entry.Index;
        if (close)
        {
            IsOpen = false;
        }

        Chosen?.Invoke(entry.Index, close);
    }

    private static int IndexOf(IReadOnlyList<PresetEntry> rows, int position)
    {
        for (var i = 0; i < rows.Count; i++)
        {
            if (rows[i].Index == position)
            {
                return i;
            }
        }

        return -1;
    }
}
