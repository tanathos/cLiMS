using Terminal.Gui.Drawing;
using Terminal.Gui.Drivers;
using Terminal.Gui.Input;

namespace Clims.Tui.Ui;

/// <summary>
/// Virtualised single-column list: only visible rows are drawn, so 1 000+ rows cost the same as 30.
/// Optional type-ahead and A-Z jump on the first letter. The last column is a scrollbar.
/// </summary>
public sealed class RowList : PaintView
{
    private IReadOnlyList<Row> _rows = Array.Empty<Row>();
    private int _selected = -1;
    private int _offset;
    private bool _revealSelection;
    private string _typed = "";
    private DateTime _typedAt;

    public RowList()
    {
        CanFocus = true;
    }

    public bool TypeAhead { get; init; }

    /// <summary>True while the user is in the middle of typing a name to jump to (a pause of about a second ends it).</summary>
    public bool Typing => TypeAhead && _typed.Length > 0 && (DateTime.UtcNow - _typedAt).TotalMilliseconds <= 900;

    public bool Zebra { get; init; }

    /// <summary>Optional small clickable glyph drawn after the text of some rows (null = none).</summary>
    public Func<Row, string?>? IconFor { get; init; }

    /// <summary>The glyph of a row was clicked (the row is not activated).</summary>
    public event Action<Row>? IconClicked;

    /// <summary>Raised on a right click on a row (which is selected first) with the screen position.</summary>
    public event Action<Row, System.Drawing.Point>? ContextRequested;

    private static int IconX(Row row) => 1 + row.Text.Length + 2;

    public IReadOnlyList<Row> Rows
    {
        get => _rows;
        set
        {
            _rows = value;
            _offset = 0;
            _selected = -1;
            Select(NextSelectable(-1, 1), raise: false);
            SetNeedsDraw();
        }
    }

    public int SelectedIndex => _selected;

    /// <summary>Index of the first visible row (clamped when drawn); lets a caller that reloads the same rows keep the scroll position.</summary>
    public int Offset
    {
        get => _offset;
        set
        {
            _offset = Math.Max(0, value);
            SetNeedsDraw();
        }
    }

    public Row? SelectedRow => _selected >= 0 && _selected < _rows.Count ? _rows[_selected] : null;

    public event Action<Row>? SelectionChanged;

    public event Action<Row>? RowActivated;

    public void SelectIndex(int index) => Select(index, raise: true);

    /// <summary>Nothing highlighted until the user moves or clicks.</summary>
    public void ClearSelection()
    {
        _selected = -1;
        SetNeedsDraw();
    }

    protected override void Paint()
    {
        // Applied at paint time, not in Select: the view has no size yet when the first selection is made.
        // Only when the selection moved, otherwise wheel scrolling would be snapped back to the selected row.
        if (_revealSelection && _selected >= 0 && H > 0)
        {
            _offset = _selected < _offset ? _selected : Math.Max(_offset, FirstShowing(_selected));
            _revealSelection = false;
        }

        _offset = Math.Clamp(_offset, 0, MaxOffset());

        var focused = HasFocus;
        var contentWidth = W - 1;
        for (int i = _offset, y = 0; i < _rows.Count && y < H; y += _rows[i].Height, i++)
        {
            var row = _rows[i];
            var attr = i == _selected
                ? (focused ? Theme.Selected : Theme.SelectedDim)
                : row.Kind == RowKind.Header ? Theme.Heading
                : row.Kind == RowKind.More ? Theme.Dim
                : Zebra && i % 2 == 1 ? Theme.Alt : Theme.Normal;

            for (var r = 0; r < row.Height; r++)
            {
                FillRow(y + r, 0, contentWidth, attr);
            }

            var right = row.Right.Length > 0 ? row.Right + " " : "";
            var x = 1;
            var textY = y;
            if (row.Cover is { } cover)
            {
                DrawCover(1, y, CoverCols, CoverRows, cover, CoverPlace.Library);
                x = 1 + CoverCols + 1;
                if (row.Caption is { Length: > 0 } caption)
                {
                    Put(x, y, Clip(caption, contentWidth - x - right.Length), i == _selected ? attr : new Attribute(Theme.FgDim, attr.Background));
                    textY = y + 1;
                }
            }

            var shown = Clip(row.Text, contentWidth - x - (textY == y ? right.Length : 0));
            // A row with a cover has its text in bold, unless it says which part is.
            Put(x, textY, shown, row.Cover is null || row.Bold is not null ? attr : new Attribute(attr.Foreground, attr.Background, attr.Style | TextStyle.Bold));
            if (row.Bold is { } bold && bold.Start < shown.Length)
            {
                var bolded = new Attribute(attr.Foreground, attr.Background, attr.Style | TextStyle.Bold);
                Put(x + bold.Start, textY, shown.Substring(bold.Start, Math.Min(bold.Length, shown.Length - bold.Start)), bolded);
            }

            if (row.Cover is null && IconFor?.Invoke(row) is { } icon && IconX(row) + icon.Length < contentWidth - right.Length)
            {
                Put(IconX(row), y, icon, i == _selected ? attr : new Attribute(Theme.Accent, attr.Background));
            }

            if (right.Length > 0)
            {
                Put(contentWidth - right.Length, y, right, i == _selected ? attr : new Attribute(Theme.FgDim, attr.Background));
            }
        }

        PaintScrollbar(_rows.Count, _offset, Math.Max(1, FitCount()));
    }

    /// <summary>Cells of the cover of a row that has one: square on a usual terminal cell (about twice as tall as wide).</summary>
    private const int CoverCols = 4;

    private const int CoverRows = 2;

    /// <summary>The row under line <paramref name="line"/> of the view, or -1.</summary>
    private int RowAt(int line)
    {
        for (int i = _offset, y = 0; i < _rows.Count && line >= 0; i++)
        {
            y += _rows[i].Height;
            if (line < y)
            {
                return i;
            }
        }

        return -1;
    }

    /// <summary>How many rows fit completely from the current offset.</summary>
    private int FitCount()
    {
        var n = 0;
        for (int i = _offset, y = 0; i < _rows.Count; i++, n++)
        {
            y += _rows[i].Height;
            if (y > H)
            {
                break;
            }
        }

        return n;
    }

    /// <summary>The first row from which everything to the end fits in the view.</summary>
    private int MaxOffset() => _rows.Count == 0 ? 0 : FirstShowing(_rows.Count - 1);

    /// <summary>The lowest offset at which row <paramref name="last"/> still fits at the bottom of the view.</summary>
    private int FirstShowing(int last)
    {
        var first = last;
        for (int i = last, y = 0; i >= 0; i--)
        {
            y += _rows[i].Height;
            if (y > H)
            {
                break;
            }

            first = i;
        }

        return first;
    }

    protected override bool OnKeyDown(Key key)
    {
        switch (key.KeyCode)
        {
            case KeyCode.CursorDown:
                Select(NextSelectable(_selected, 1), true);
                return true;
            case KeyCode.CursorUp:
                Select(NextSelectable(_selected, -1), true);
                return true;
            case KeyCode.PageDown:
                Select(NextSelectable(Math.Min(_rows.Count - 1, _selected + Page) - 1, 1), true);
                return true;
            case KeyCode.PageUp:
                Select(NextSelectable(Math.Max(0, _selected - Page) + 1, -1), true);
                return true;
            case KeyCode.Home:
                Select(NextSelectable(-1, 1), true);
                return true;
            case KeyCode.End:
                Select(NextSelectable(_rows.Count, -1), true);
                return true;
            case KeyCode.Enter:
                if (SelectedRow is { } r)
                {
                    RowActivated?.Invoke(r);
                }

                return true;
        }

        if (TypeAhead && !key.IsCtrl && !key.IsAlt && key.AsRune.Value is > 32 and < 0xFFFF
            && char.IsLetterOrDigit((char)key.AsRune.Value))
        {
            TypeChar(char.ToLowerInvariant((char)key.AsRune.Value));
            return true;
        }

        return base.OnKeyDown(key);
    }

    protected override bool OnMouseEvent(Mouse mouse)
    {
        if (StrayClick(mouse))
        {
            return true;
        }

        // Wheel works on the hovered list whether or not it has focus.
        if (mouse.Flags.HasFlag(MouseFlags.WheeledDown))
        {
            Scroll(3);
            return true;
        }

        if (mouse.Flags.HasFlag(MouseFlags.WheeledUp))
        {
            Scroll(-3);
            return true;
        }

        if (ScrollbarMouse(mouse, MaxOffset() > 0, y =>
            {
                _offset = Math.Clamp(OffsetFromScrollbar(y, _rows.Count, Math.Max(1, FitCount())), 0, MaxOffset());
                SetNeedsDraw();
            }))
        {
            return true;
        }

        if (mouse.Flags.HasFlag(MouseFlags.RightButtonClicked) && mouse.Position is { } rp)
        {
            SetFocus();
            var at = RowAt(rp.Y);
            if (at >= 0 && at < _rows.Count && _rows[at].Kind != RowKind.Header)
            {
                Select(at, true);
                ContextRequested?.Invoke(_rows[at], mouse.ScreenPosition);
            }

            return true;
        }

        var click = mouse.Flags.HasFlag(MouseFlags.LeftButtonClicked) || mouse.Flags.HasFlag(MouseFlags.LeftButtonDoubleClicked);
        var doubleClick = mouse.Flags.HasFlag(MouseFlags.LeftButtonDoubleClicked);
        if (click && mouse.Position is { } p)
        {
            if (click)
            {
                SetFocus();
                var i = RowAt(p.Y);
                if (i >= 0 && i < _rows.Count && _rows[i].Cover is null && IconFor?.Invoke(_rows[i]) is { } glyph
                    && p.X >= IconX(_rows[i]) - 1 && p.X <= IconX(_rows[i]) + glyph.Length)
                {
                    SetFocus();
                    IconClicked?.Invoke(_rows[i]);
                    return true;
                }

                if (i >= 0 && i < _rows.Count && _rows[i].Kind != RowKind.Header)
                {
                    Select(i, true);
                    if (doubleClick)
                    {
                        RowActivated?.Invoke(_rows[i]);
                    }
                }

                return true;
            }
        }

        return base.OnMouseEvent(mouse);
    }

    private void TypeChar(char c)
    {
        var now = DateTime.UtcNow;
        _typed = (now - _typedAt).TotalMilliseconds > 900 ? c.ToString() : _typed + c;
        _typedAt = now;

        // Skip a leading article the same way the fake library sorts, so "the" does not hide everything.
        for (var i = 0; i < _rows.Count; i++)
        {
            if (_rows[i].Kind != RowKind.Item)
            {
                continue;
            }

            var name = _rows[i].Text;
            if (name.StartsWith("The ", StringComparison.OrdinalIgnoreCase))
            {
                name = name[4..];
            }

            if (name.StartsWith(_typed, StringComparison.OrdinalIgnoreCase))
            {
                Select(i, true);
                return;
            }
        }
    }

    private int NextSelectable(int from, int step)
    {
        for (var i = from + step; i >= 0 && i < _rows.Count; i += step)
        {
            if (_rows[i].Kind != RowKind.Header)
            {
                return i;
            }
        }

        return from >= 0 && from < _rows.Count ? from : -1;
    }

    /// <summary>Rows a Page Up / Page Down moves: one screen less one row (as many rows as fit, which is fewer when they are taller).</summary>
    private int Page => Math.Max(1, FitCount() - 1);

    private void Scroll(int delta)
    {
        _offset = Math.Clamp(_offset + delta, 0, MaxOffset());
        SetNeedsDraw();
    }

    private void Select(int index, bool raise)
    {
        if (index < 0 || index >= _rows.Count)
        {
            return;
        }

        _selected = index;
        _revealSelection = true;
        SetNeedsDraw();
        if (raise)
        {
            SelectionChanged?.Invoke(_rows[index]);
        }
    }
}
