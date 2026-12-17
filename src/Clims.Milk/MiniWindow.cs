using Silk.NET.GLFW;
using Silk.NET.Input;
using Silk.NET.Maths;
using Silk.NET.Windowing;
using MouseButton = Silk.NET.Input.MouseButton;

namespace Clims.Milk;

/// <summary>
/// The picture-in-picture mode of the window (<c>M</c>): small, without a frame, above all others and docked in a corner. Dragging
/// the picture moves it, the wheel resizes it. Its place and size are kept in a file,
/// for the next <c>M</c> and the next start.
/// </summary>
internal sealed unsafe class MiniWindow
{
    private readonly IWindow _window;
    private readonly Glfw _glfw = GlfwProvider.GLFW.Value;
    private readonly WindowHandle* _handle;
    private readonly string _file;
    private (Vector2D<int> Position, Vector2D<int> Size, bool Maximized) _normal;
    private MiniPlace? _place;
    private (double X, double Y)? _grab;

    /// <param name="file">Where the place is kept from one start to the next.</param>
    public MiniWindow(IWindow window, IInputContext input, string file)
    {
        _window = window;
        _file = file;
        _place = MiniPlace.Load(file);
        _handle = (WindowHandle*)(window.Native?.Glfw ?? 0);
        foreach (var mouse in input.Mice)
        {
            mouse.MouseDown += (_, button) =>
            {
                if (IsOn && button == MouseButton.Left)
                {
                    _glfw.GetCursorPos(_handle, out var x, out var y);
                    _grab = (x, y);
                }
            };
            mouse.MouseUp += (_, button) =>
            {
                if (button == MouseButton.Left && _grab is not null)
                {
                    _grab = null;
                    SavePlace();
                }
            };
            mouse.Scroll += (_, wheel) => Resize(wheel.Y);
        }
    }

    public bool IsOn { get; private set; }

    public void Toggle()
    {
        if (IsOn)
        {
            Leave();
        }
        else
        {
            Enter();
        }
    }

    /// <summary>Back to the window as it was before.</summary>
    public void Leave()
    {
        if (!IsOn)
        {
            return;
        }

        SavePlace();
        _grab = null;
        IsOn = false;
        _window.TopMost = false;
        _window.WindowBorder = WindowBorder.Resizable;
        _window.Size = _normal.Size;
        _window.Position = _normal.Position;
        if (_normal.Maximized)
        {
            _window.WindowState = WindowState.Maximized;
        }
    }

    /// <summary>Keeps where the mini window is now; nothing when it is off, or minimized (it has no place then).</summary>
    public void SavePlace()
    {
        if (!IsOn || _window.WindowState == WindowState.Minimized)
        {
            return;
        }

        var place = new MiniPlace(_window.Position, _window.Size.X);
        if (place == _place)
        {
            return;
        }

        _place = place;
        try
        {
            place.Save(_file);
        }
        catch (Exception e) when (e is IOException or UnauthorizedAccessException)
        {
            Console.WriteLine("Mini window: " + e.Message);
        }
    }

    /// <summary>Moves the window with the pointer while it is dragged; once a frame.</summary>
    public void Update()
    {
        if (_grab is not { } grab)
        {
            return;
        }

        // Both asked from the system now: the positions in the mouse events are relative to where the window was before its last move.
        _glfw.GetCursorPos(_handle, out var x, out var y);
        _glfw.GetWindowPos(_handle, out var left, out var top);
        var to = new Vector2D<int>(left + (int)Math.Round(x - grab.X), top + (int)Math.Round(y - grab.Y));
        var size = _window.Size;
        if (Dock.AreaAt(to + size / 2, Areas()) is { } area)
        {
            to = Dock.Snap(to, size, area);
        }

        if (to != new Vector2D<int>(left, top))
        {
            _window.Position = to;
        }
    }

    private void Enter()
    {
        var maximized = _window.WindowState == WindowState.Maximized;
        if (_window.WindowState != WindowState.Normal)
        {
            _window.WindowState = WindowState.Normal;
        }

        _normal = (_window.Position, _window.Size, maximized);
        var centre = _place is { } last ? last.Position + new Vector2D<int>(last.Width, last.Width * 9 / 16) / 2 : _normal.Position + _normal.Size / 2;
        if (Dock.AreaAt(centre, Areas()) is not { } area)
        {
            return;
        }

        // The monitors may have changed since the last time: the size and the place are fitted to what is there now.
        var size = _place is { } m ? Dock.SizeFor(m.Width, area) : Dock.DefaultSize(area);
        var position = _place is { } n ? Dock.Inside(n.Position, size, area) : Dock.BottomRight(size, area);
        IsOn = true;
        _window.WindowBorder = WindowBorder.Hidden;
        _window.TopMost = true;
        _window.Size = size;
        _window.Position = position;
    }

    private void Resize(float steps)
    {
        if (!IsOn || _grab is not null || steps == 0)
        {
            return;
        }

        var (position, size) = (_window.Position, _window.Size);
        if (Dock.AreaAt(position + size / 2, Areas()) is not { } area)
        {
            return;
        }

        var to = Dock.SizeFor((int)Math.Round(size.X * Math.Pow(1.1, steps)), area);
        if (to != size)
        {
            _window.Size = to;
            _window.Position = Dock.Inside(Dock.Resize(position, size, to, area), to, area);
        }
    }

    /// <summary>Every monitor without its taskbar.</summary>
    private List<Rectangle<int>> Areas()
    {
        var monitors = _glfw.GetMonitors(out var count);
        var areas = new List<Rectangle<int>>(count);
        for (var i = 0; i < count; i++)
        {
            _glfw.GetMonitorWorkarea(monitors[i], out var x, out var y, out var width, out var height);
            areas.Add(new Rectangle<int>(x, y, width, height));
        }

        return areas;
    }
}
