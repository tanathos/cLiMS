using Clims.Lms;
using Clims.Visualizer;
using ImGuiNET;
using Silk.NET.Input;
using Silk.NET.Maths;
using Silk.NET.OpenGL;
using Silk.NET.OpenGL.Extensions.ImGui;
using Silk.NET.Windowing;

namespace Clims.Milk;

/// <summary>
/// The visualizer window: an OpenGL context projectM draws into, the playlist of presets, and the samples of the player handed to
/// projectM before every frame. The title names the preset and, when there is no sound, why.
/// </summary>
internal sealed class MilkWindow : IDisposable
{
    private readonly MilkOptions _options;
    private readonly IWindow _window;
    private readonly SampleQueue _samples = new();
    private readonly VismuxClient? _feed;
    private readonly Favorites _favorites = new(MilkPaths.Favorites);
    private readonly PresetBrowser _browser;
    private readonly TrackWatcher? _watcher;
    private ImGuiController? _imgui;
    private OverlayFonts? _fonts;
    private InfoCards? _cards;
    private PresetList? _presets;
    private PresetDownload? _download;
    private PresetOffer? _offer;
    private readonly LmsClient? _locatorClient;
    private MiniWindow? _mini;
    private GL? _gl;
    private nint _pm;
    private nint _playlist;
    private int _maxFrames;
    private uint _shownPosition = uint.MaxValue;
    private string _preset = "";
    private bool _locked;
    private DateTime _titleAt = DateTime.MinValue;

    public MilkWindow(MilkOptions options)
    {
        _options = options;
        _browser = new PresetBrowser(_favorites);
        _window = Window.Create(WindowOptions.Default with
        {
            Size = new Vector2D<int>(1280, 720),
            Title = "clims-milk",
            // A compatibility context, as most projectM hosts use; projectM 4 also runs on a 3.3 core one.
            API = new GraphicsAPI(ContextAPI.OpenGL, ContextProfile.Compatability, ContextFlags.Default, new APIVersion(3, 3)),
            VSync = true,
            WindowState = options.FullScreen && !options.Mini ? WindowState.Fullscreen : WindowState.Normal,
            // Shown by OnLoad once it is small, so the large window does not flash first.
            IsVisible = !options.Mini,
        });
        if (options.Host is { } host)
        {
            _feed = new VismuxClient(host, options.Port, Console.WriteLine);
        }
        else if (options is { LiveFeed: true, Server: { } lms })
        {
            _locatorClient = lms.CreateClient();
            _feed = new VismuxClient(new PlayerLocator(_locatorClient.Server, lms.Url, () => lms.PlayerId).LocateAsync, options.Port, Console.WriteLine);
        }

        if (_feed is not null)
        {
            _feed.SamplesReceived += _samples.Add;
        }

        // The track card asks LMS about the player whose sound this is: vismux names it once subscribed.
        if (options.Server is { } server)
        {
            _watcher = new TrackWatcher(server, () => _feed?.PlayerMac ?? server.PlayerId, Console.WriteLine);
        }

        _window.Load += OnLoad;
        _window.FramebufferResize += OnResize;
        _window.Render += OnRender;
        _window.Closing += OnClosing;
    }

    /// <summary>The picture could not start; the console says why.</summary>
    public bool Failed { get; private set; }

    public void Run() => _window.Run();

    private void OnLoad()
    {
        _gl = _window.CreateOpenGL();
        Console.WriteLine($"OpenGL {_gl.GetStringS(StringName.Version)} on {_gl.GetStringS(StringName.Renderer)}");
        var glew = Glew.Init();
        if (glew != 0)
        {
            Console.WriteLine($"GLEW could not start (code {glew}).");
            Failed = true;
            _window.Close();
            return;
        }

        _pm = ProjectM.projectm_create();
        if (_pm == 0)
        {
            Console.WriteLine("projectM could not start on this OpenGL context.");
            Failed = true;
            _window.Close();
            return;
        }

        Console.WriteLine("projectM " + ProjectM.Take(ProjectM.projectm_get_version_string(), ProjectM.projectm_free_string));
        OnResize(_window.FramebufferSize);
        ProjectM.projectm_set_fps(_pm, 60);
        ProjectM.projectm_set_mesh_size(_pm, 64, 48);
        ProjectM.projectm_set_preset_duration(_pm, _options.PresetSeconds);
        ProjectM.projectm_set_soft_cut_duration(_pm, 3);
        // Hard cuts (a sudden switch on a loud beat) stall a frame while the next preset compiles: only the timed blends remain.
        ProjectM.projectm_set_hard_cut_enabled(_pm, false);
        SetTexturePath(_options.Textures);
        _maxFrames = (int)ProjectM.projectm_pcm_get_max_samples();

        _playlist = ProjectM.projectm_playlist_create(_pm);
        unsafe
        {
            ProjectM.projectm_playlist_set_preset_switch_failed_event_callback(_playlist, &PresetFailures.OnFailed, 0);
        }

        LoadPresets();
        if (_presets is null && _options.Presets == MilkPaths.Presets)
        {
            _download = new PresetDownload(new HttpClient(), MilkPaths.Milk, PresetDownload.Packs);
            _offer = new PresetOffer(_download);
            _offer.Open();
        }

        // A preset picked from the list is the one the user wants to watch: it is held until R (or Space) lets the timer go on.
        _browser.Chosen += (position, _) =>
        {
            ProjectM.projectm_playlist_set_position(_playlist, (uint)position, false);
            Hold(true);
        };

        var input = _window.CreateInput();
        var fontSize = OverlayFonts.SizeFor(_window.FramebufferSize.Y);
        _imgui = new ImGuiController(_gl, _window, input, OverlayFonts.Default(fontSize), () =>
        {
            NoIniFile();
            _fonts = OverlayFonts.Add(fontSize);
        });
        _cards = new InfoCards(_gl);
        _mini = new MiniWindow(_window, input, MilkPaths.Mini);
        if (_options.Mini && _offer is not { IsOpen: true })
        {
            _mini.Toggle();
        }

        _window.IsVisible = true;
        foreach (var keyboard in input.Keyboards)
        {
            keyboard.KeyDown += OnKey;
        }
    }

    /// <summary>Fills the playlist from the preset folder and starts it; with no presets, projectM shows its idle picture.</summary>
    private void LoadPresets()
    {
        var count = Directory.Exists(_options.Presets) ? ProjectM.projectm_playlist_add_path(_playlist, _options.Presets, true, false) : 0;
        Console.WriteLine($"{count} presets in {_options.Presets}");
        if (count == 0)
        {
            return;
        }

        if (_options.Shuffle)
        {
            ProjectM.projectm_playlist_set_shuffle(_playlist, true);
        }
        else
        {
            ProjectM.projectm_playlist_sort(_playlist, 0, count, 1, 0); // by file name, ascending
        }

        ProjectM.projectm_playlist_play_next(_playlist, true);
        _presets = new PresetList(ProjectM.PlaylistFiles(_playlist), _options.Presets);
    }

    /// <summary>When the download has ended well, the presets play, with the textures they ask for.</summary>
    private void TakeDownload()
    {
        if (_presets is null && _offer is { IsOpen: true } && _download?.State == PresetDownloadState.Done)
        {
            _offer.Close();
            SetTexturePath(_options.Textures);
            LoadPresets();
        }
    }

    private void OnKey(IKeyboard keyboard, Key key, int scancode)
    {
        // While the preset list is open, keys are typed into its search box: only Esc is ours, to close it.
        if (_browser.IsOpen)
        {
            if (key == Key.Escape)
            {
                _browser.Close();
            }

            return;
        }

        if (_offer is { IsOpen: true } offer)
        {
            switch (key)
            {
                case Key.Enter or Key.KeypadEnter:
                    offer.Accept();
                    return;
                case Key.Escape:
                    offer.Dismiss();
                    return;
            }
        }

        // The lists and the offer need room, and full screen has its own size: they start from the normal window.
        if (key is Key.L or Key.K or Key.F or Key.F11)
        {
            _mini?.Leave();
        }

        switch (key)
        {
            case Key.M when _offer is not { IsOpen: true }:
                _mini?.Toggle();
                break;
            case Key.L or Key.K when _presets is null:
                _offer?.Open();
                break;
            case Key.L when _presets is { Count: > 0 } presets:
                _browser.Open(presets, (int)ProjectM.projectm_playlist_get_position(_playlist), favoritesOnly: false);
                break;
            case Key.K when _presets is { Count: > 0 } presets:
                _browser.Open(presets, (int)ProjectM.projectm_playlist_get_position(_playlist), favoritesOnly: true);
                break;
            case Key.S:
                ToggleFavorite();
                break;
            case Key.N or Key.Right:
                ProjectM.projectm_playlist_play_next(_playlist, false);
                break;
            case Key.P or Key.Left:
                ProjectM.projectm_playlist_play_previous(_playlist, false);
                break;
            case Key.Space:
                Hold(!_locked);
                break;
            case Key.R:
                // Back to the carousel: no more hold, and on at once to the next preset (a random one unless --ordered).
                Hold(false);
                ProjectM.projectm_playlist_play_next(_playlist, false);
                break;
            case Key.F or Key.F11:
                _window.WindowState = _window.WindowState == WindowState.Fullscreen ? WindowState.Normal : WindowState.Fullscreen;
                break;
            case Key.I:
                ShowPresetCard();
                _cards?.ShowAgain();
                break;
            case Key.C:
                Screenshot();
                break;
            case Key.Escape:
                _window.Close();
                break;
        }
    }

    /// <summary>The playing preset as the list knows it; null while there are none.</summary>
    private PresetEntry? Playing => _presets?.AtPosition((int)ProjectM.projectm_playlist_get_position(_playlist));

    private void ShowPresetCard()
    {
        if (Playing is { } preset)
        {
            _cards?.ShowPreset(preset.Name, _favorites.Contains(preset) ? OverlayFonts.Heart + " FAVORITE" : "PRESET");
        }
    }

    /// <summary>Saves the playing preset as a favorite, or removes it when it is one; its card says which.</summary>
    private void ToggleFavorite()
    {
        if (Playing is not { } preset)
        {
            return;
        }

        string label;
        try
        {
            label = _favorites.Toggle(preset) ? OverlayFonts.Heart + " SAVED TO FAVORITES" : "REMOVED FROM FAVORITES";
        }
        catch (Exception e) when (e is IOException or UnauthorizedAccessException)
        {
            Console.WriteLine("Favorites: " + e.Message);
            label = "COULD NOT SAVE THE FAVORITE";
        }

        _cards?.ShowPreset(preset.Name, label);
    }

    /// <summary>Holds the playing preset (the timer no longer changes it), or lets the timer go on; the title says "held".</summary>
    private void Hold(bool hold)
    {
        _locked = hold;
        ProjectM.projectm_set_preset_locked(_pm, hold);
        _titleAt = DateTime.MinValue;
    }

    private void OnResize(Vector2D<int> size)
    {
        _gl?.Viewport(size);
        if (_pm != 0 && size.X > 0 && size.Y > 0)
        {
            ProjectM.projectm_set_window_size(_pm, (nuint)size.X, (nuint)size.Y);
        }
    }

    private unsafe void OnRender(double delta)
    {
        if (_pm == 0)
        {
            return;
        }

        _mini?.Update();
        TakeDownload();
        _samples.Drain(_maxFrames, (block, offset, frames) =>
        {
            fixed (short* p = block)
            {
                ProjectM.projectm_pcm_add_int16(_pm, p + offset, (uint)frames, ProjectM.Stereo);
            }
        });
        ProjectM.projectm_opengl_render_frame(_pm);
        UpdateTitle();

        // The preset list, drawn over the picture. The controller runs every frame, open or not, so it keeps up with the input.
        if (_imgui is not null)
        {
            if (_watcher?.TryTake(out var track, out var cover) == true)
            {
                _cards?.ShowTrack(track, cover);
            }

            _imgui.Update((float)delta);
            if (_fonts is not null)
            {
                _cards?.Draw(_fonts, compact: _mini is { IsOn: true });
            }

            _browser.Draw();
            _offer?.Draw();
            _imgui.Render();
        }
    }

    private void UpdateTitle()
    {
        var position = ProjectM.projectm_playlist_get_position(_playlist);
        if (_presets is not null && position != _shownPosition)
        {
            _shownPosition = position;
            _preset = Path.GetFileNameWithoutExtension(ProjectM.Take(ProjectM.projectm_playlist_item(_playlist, position), ProjectM.projectm_playlist_free_string));
            Console.WriteLine("Preset: " + _preset);
            _browser.SetPlaying((int)position);
            ShowPresetCard();
            _titleAt = DateTime.MinValue;
        }

        // Once a second is enough for the feed's state; a new preset or the hold changes it at once.
        if (DateTime.UtcNow - _titleAt < TimeSpan.FromSeconds(1))
        {
            return;
        }

        _titleAt = DateTime.UtcNow;
        var status = _feed is null ? "no live feed"
            : _feed.State switch
            {
                VisualState.Live => "",
                VisualState.Paused => "paused",
                _ => $"waiting for vismux on {_feed.Host ?? "the player"}",
            };
        var title = string.Join("  ·  ", new[] { _preset, _locked ? "held" : "", status, "clims-milk" }.Where(s => s.Length > 0));
        if (title != _window.Title)
        {
            _window.Title = title;
        }
    }

    /// <summary>ImGui would save its window places to an imgui.ini wherever the program was started from.</summary>
    private static unsafe void NoIniFile() => ImGui.GetIO().NativePtr->IniFilename = null;

    private unsafe void SetTexturePath(string folder)
    {
        var utf8 = System.Runtime.InteropServices.Marshal.StringToCoTaskMemUTF8(folder);
        try
        {
            var paths = stackalloc nint[1];
            paths[0] = utf8;
            ProjectM.projectm_set_texture_search_paths(_pm, paths, 1);
        }
        finally
        {
            System.Runtime.InteropServices.Marshal.FreeCoTaskMem(utf8);
        }
    }

    private void Screenshot()
    {
        if (_gl is null)
        {
            return;
        }

        var size = _window.FramebufferSize;
        var pixels = new byte[size.X * size.Y * 4];
        _gl.BindFramebuffer(FramebufferTarget.Framebuffer, 0);
        _gl.ReadPixels(0, 0, (uint)size.X, (uint)size.Y, PixelFormat.Rgba, PixelType.UnsignedByte, pixels.AsSpan());
        Directory.CreateDirectory(MilkPaths.Shots);
        var name = string.Concat((_preset.Length > 0 ? _preset : "milk").Split(Path.GetInvalidFileNameChars()));
        var path = Path.Combine(MilkPaths.Shots, $"{DateTime.Now:yyyyMMdd-HHmmss} {name}.png");
        PngFile.Write(path, pixels, size.X, size.Y);
        Console.WriteLine("Saved " + path);
    }

    private void OnClosing()
    {
        _mini?.SavePlace();
        _cards?.Dispose();
        _cards = null;
        _imgui?.Dispose();
        _imgui = null;
        if (_playlist != 0)
        {
            ProjectM.projectm_playlist_destroy(_playlist);
            _playlist = 0;
        }

        if (_pm != 0)
        {
            ProjectM.projectm_destroy(_pm);
            _pm = 0;
        }

        if (PresetFailures.Count > 0)
        {
            Console.WriteLine($"{PresetFailures.Count} preset(s) would not load and were skipped.");
        }
    }

    public void Dispose()
    {
        _download?.Dispose();
        _watcher?.Dispose();
        _feed?.Dispose();
        _locatorClient?.Dispose();
        _window.Dispose();
    }
}
