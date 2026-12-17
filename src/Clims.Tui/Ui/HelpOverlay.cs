using Terminal.Gui.Drivers;
using Terminal.Gui.Input;

namespace Clims.Tui.Ui;

/// <summary>The key reference, drawn over the tabs when <c>?</c> is pressed (any tab, any time the search box is not being typed in).</summary>
public sealed class HelpOverlay : PaintView
{
    private static readonly (string Keys, string What)[] Lines =
    {
        ("Everywhere", ""),
        ("/", "Search (type; Esc clears and goes back; Enter or Down moves to the results)"),
        ("1 – 8", "Search / Library / Queue / Recently added / Genres / Online / Played / Random albums tab (4 again: ask the server for the newest albums; 8 again: pick 50 other random albums)"),
        ("Tab  (Played tab)", "Tracks played lately / albums listened to in the last week / in the last month / most played genres (Enter, Space or a click on the arrow shows the genres played along; a double click or t shows the plays, Esc closes them). Albums: Enter or a double click opens it in the Library, a right click offers Play / Enqueue"),
        ("Space", "Play / pause"),
        ("Left  Right", "Seek -10 s / +10 s (or click the progress bar)"),
        ("Alt+n/p  Alt+→/←", "Next / previous track, from anywhere (previous restarts the track after 3 s)"),
        ("+  -", "Volume"),
        ("F2  ⇄ Server", "Connect to another server or enter a login (button at the top right)"),
        ("F5", "Resync the library, or cancel a running sync"),
        ("F3  F4", "Cover style / cover size (full-screen view: its own)"),
        ("F8  F9", "Footer: waveform / spectrum (live from the player when vismux is set up, else from the file) / next spectrum style; a click on the spectrum changes its style too"),
        ("Alt+V", "MilkDrop visualizer (clims-milk, a separate download) in a window of its own, or to the front when it is open"),
        ("F10  Alt+S  ☰", "Settings (the ☰ at the top right): servers, cover and waveform styles, lyrics, cache, start-up; saved at once"),
        ("?  Ctrl+Q", "This help / Quit"),
        ("Library and search results", ""),
        ("Enter  double click", "Play (replaces the queue, restarts the stream), open an artist or genre; a single click only selects"),
        ("Right click", "Menu on a cover or track: Play, Enqueue, Play similar and Enqueue similar (25, 50 or 100 random tracks of the same genres and near years; Play replaces the queue); on a cover also Info (artist and album details, biography from Wikipedia; in it r refreshes, Tab+Enter or a click opens a link; Esc closes)"),
        ("a  n", "Add the highlighted track to the end of the queue / play it next (gapless)"),
        ("A  N", "The same for the whole album (Library and Recently added tabs)"),
        ("F6", "Library view: Album Artist / Composer / Genre / Year"),
        ("F7", "Library and Recently added: list or grid of covers. Grid: a click on a cover or Enter opens its tracklist under the row (Esc or another click closes it)"),
        ("F7", "Played albums: grid or mosaic (covers only, more listens make a larger cover; the bottom line names the album)"),
        ("Album view (click the player's cover, or Ctrl+Enter or F12)", ""),
        ("Up  Down  PgUp  PgDn", "Scroll the lyrics (the mouse wheel too); synced lyrics follow the music again after 8 s"),
        ("[  ]", "Shift the timing of synced lyrics by -0.5 s / +0.5 s"),
        ("R  L", "Lyrics: look for another version from the next enabled provider (each press tries the next one) / turn online lookup on (it sends artist, album, title and length to the providers)"),
        ("Queue tab", ""),
        ("Enter", "Play that entry"),
        ("x  Delete", "Remove the entry"),
        ("X", "Remove every entry after the selected one"),
        ("Shift+Up  Shift+Down", "Move the entry"),
        ("c", "Clear the queue (asks first)"),
        ("s", "Save the queue under a name (kept on this PC, by file address)"),
        ("o", "Saved queues: Enter replaces the queue (asks first), a appends, x deletes, Esc back"),
        ("Online tab (radio and apps)", ""),
        ("Enter", "Open a radio or app, a folder or search box; play what is playable (replaces the queue)"),
        ("o  a  n", "Open something that is also playable / add it to the queue / play it next"),
        ("A", "In a list of tracks: add all of them to the queue"),
        ("Alt+A", "In a list of tracks: replace the queue with all of them and play (switch shuffle on in the footer for a random order)"),
        ("Esc  Backspace  r", "Up one level / ask the server again"),
        ("Genres tab", ""),
        ("Up  Down  Enter", "Pick a genre: the next column lists the genres that share a track with it; Enter or Right goes there, Left or Backspace back"),
        ("Ctrl+F  Esc", "Filter the active column (Enter keeps it, Esc clears it); Esc with no filter clears the whole chain"),
        ("Alt+R  Alt+Q", "Random queue of the tagged tracks: replace the queue (asks first) / append"),
        ("[  ]", "Random queue size: 25, 50 or 100 tracks (or click it)"),
    };

    private const string Note = "Playing an album from the library restarts the stream; adding to the queue keeps playback gapless.";

    private int _offset;

    public HelpOverlay()
    {
        // Focusable, so that hiding the pages under it does not hand the keyboard to the search box.
        CanFocus = true;
    }

    protected override Attribute Base => new(Theme.Fg, Theme.BgAlt);

    /// <summary>Back to the top, for when the help is opened again.</summary>
    public void ScrollToTop() => _offset = 0;

    /// <summary>Rows that fit under the title.</summary>
    private int Room => Math.Max(1, H - 3);

    /// <summary>What is drawn: every line, a blank row before each section title but the first, and the closing note.</summary>
    private static int RowCount => Lines.Length + Lines.Count(l => l.What.Length == 0) - 1 + 1;

    protected override void Paint()
    {
        var attr = Theme.LegendLabel(Theme.BgAlt);
        var head = new Attribute(Theme.Accent, Theme.BgAlt, Terminal.Gui.Drawing.TextStyle.Bold);
        var dim = new Attribute(Theme.FgDim, Theme.BgAlt);
        var scrolls = RowCount > Room;
        _offset = Math.Clamp(_offset, 0, Math.Max(0, RowCount - Room));
        var title = Put(2, 1, "cLiMS keys   ", head);
        PutLegend(title, 1, Math.Max(0, W - title - 2),
            scrolls ? [("? or Esc", "close"), ("↑ ↓ PgUp PgDn", "scroll")] : [("? or Esc", "close")], Theme.BgAlt);

        var row = 0;
        void Emit(Action<int> draw)
        {
            var y = 3 + row - _offset;
            if (y >= 3 && y < 3 + Room)
            {
                draw(y);
            }

            row++;
        }

        foreach (var (keys, what) in Lines)
        {
            if (what.Length == 0)
            {
                if (row > 0)
                {
                    Emit(_ => { });
                }

                Emit(y => Put(2, y, keys, head));
                continue;
            }

            Emit(y =>
            {
                Put(4, y, keys, Theme.LegendKey(Theme.BgAlt));
                Put(26, y, Clip(what, W - 28), attr);
            });
        }

        Emit(y => Put(2, y, Clip(Note, W - 4), dim));
        PaintScrollbar(RowCount, _offset, Room);
    }

    protected override bool OnKeyDown(Key key)
    {
        var page = Math.Max(1, Room - 1);
        switch (key.KeyCode)
        {
            case KeyCode.CursorDown:
                Scroll(1);
                return true;
            case KeyCode.CursorUp:
                Scroll(-1);
                return true;
            case KeyCode.PageDown:
                Scroll(page);
                return true;
            case KeyCode.PageUp:
                Scroll(-page);
                return true;
            case KeyCode.Home:
                Scroll(-RowCount);
                return true;
            case KeyCode.End:
                Scroll(RowCount);
                return true;
        }

        return base.OnKeyDown(key);
    }

    protected override bool OnMouseEvent(Mouse mouse)
    {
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

        return base.OnMouseEvent(mouse);
    }

    private void Scroll(int delta)
    {
        _offset = Math.Clamp(_offset + delta, 0, Math.Max(0, RowCount - Room));
        SetNeedsDraw();
    }
}
