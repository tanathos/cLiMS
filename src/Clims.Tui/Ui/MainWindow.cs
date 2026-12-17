using Clims.Tui.Settings;
using Clims.Catalog;
using Clims.Info;
using Clims.Lms;
using Clims.Tui.Data;
using Clims.Visualizer;
using Clims.Waveform;
using Terminal.Gui.App;
using Terminal.Gui.Drawing;
using Terminal.Gui.Input;
using Terminal.Gui.ViewBase;
using Terminal.Gui.Views;

namespace Clims.Tui.Ui;

public sealed class MainWindow : Window
{
    private const int MinWidth = 100;
    private const int MinHeight = 30;
    private static readonly TimeSpan FrameInterval = TimeSpan.FromMilliseconds(100);
    private static readonly TimeSpan LiveInterval = TimeSpan.FromMilliseconds(33);
    private static readonly TimeSpan NoticeDuration = TimeSpan.FromSeconds(5);

    private readonly IApplication _app;
    private readonly ICatalogService _catalog;
    private readonly ISearchService _searchService;
    private readonly IPlayerController _player;
    private readonly AlbumRefresher _refresher;
    private readonly HeaderBar _header;
    private readonly TabStrip _tabs;
    private readonly MessageLine _messages;
    private readonly PlayedView _played;
    private readonly InfoDialog? _infoDialog;
    private bool _infoDialogVisible;
    private readonly Func<PlayHistoryStore?>? _history;
    private readonly SettingsStore? _userSettings;
    private readonly View[] _pages;
    private readonly LibraryTab _library;
    private readonly SearchTab _search;
    private readonly FooterView _footer;
    private readonly QueueTab _queue;
    private readonly RecentTab _recent;
    private readonly RandomTab _random;
    private readonly GenresTab _genres;
    private readonly OnlineTab _online;
    private readonly WaveformService? _waves;
    private readonly VismuxClient? _live;
    private readonly string? _connectedUrl;
    private readonly Func<string?>? _playerId;
    private bool _awaitingLive;
    private readonly bool _waveformEnabled;
    private readonly LyricsFeed? _lyrics;
    private string _waveSignature = "";
    private bool _helpVisible;
    private bool _infoVisible;
    private bool _menuVisible;
    private readonly ContextMenu _menu = new();
    private readonly ClickShield _shield = new();
    private readonly AlbumInfoOverlay _info = new();
    private readonly HelpOverlay _help = new();
    private readonly SettingsOverlay? _settings;
    private bool _settingsVisible;
    private int _currentTab = -1;
    private int _tabBeforeSearch = 1;
    private DateTime _lastTick = DateTime.UtcNow;
    private DateTime _lastSlowDraw = DateTime.MinValue;
    private DateTime _noticeUntil = DateTime.MinValue;
    private int _coversDirty;
    private bool _sixelSeen;

    /// <summary>Set when the user pressed F2: the host closes the window and shows the connect screen.</summary>
    public bool ChangeServerRequested { get; private set; }

    /// <summary>Set with <see cref="ChangeServerRequested"/> when the user chose a server in the settings: connect to it without the connect screen (its key: UUID or address).</summary>
    public string? RequestedServer { get; private set; }

    public MainWindow(
        IApplication app,
        ICatalogService catalog,
        ISearchService search,
        IPlayerController player,
        SavedQueueStore queues,
        WaveformService? waves = null,
        RecentAlbumsSource? recentAlbums = null,
        LyricsFeed? lyrics = null,
        WaveformStyle waveformStyle = WaveformStyle.Blocks,
        bool waveformEnabled = true,
        StartupView startupView = StartupView.Library,
        SettingsStore? settings = null,
        string? connectedUrl = null,
        OnlineSource? online = null,
        Func<PlayHistoryStore?>? history = null,
        InfoService? musicInfo = null,
        PlayerLocator? playerLocator = null)
    {
        _connectedUrl = connectedUrl;
        _playerId = online?.PlayerId;
        _history = history;
        _userSettings = settings;
        _waveformEnabled = waveformEnabled;
        _waves = waveformEnabled ? waves : null;
        _lyrics = lyrics;
        _app = app;
        _catalog = catalog;
        _searchService = search;
        _player = player;
        _refresher = new AlbumRefresher(catalog);

        Title = "";
        BorderStyle = LineStyle.None;
        SetScheme(Theme.Dark);

        _header = new HeaderBar(player, () => catalog.Status) { X = 0, Y = 0 };
        // Questions and notices: the blank bottom row of the header, right above the tabs.
        _messages = new MessageLine { X = 0, Y = HeaderBar.Rows - 1, Width = Dim.Fill(), Height = 1 };
        _tabs = new TabStrip("Search", "Library", "Queue", "Recently added", "Genres", "Online", "Played", "Random albums") { X = 0, Y = HeaderBar.Rows, Width = Dim.Fill(), Height = 1 };

        _search = new SearchTab();
        _library = new LibraryTab();
        _queue = new QueueTab(player, queues);
        _recent = new RecentTab(recentAlbums ?? ((_, _) => Task.FromResult<IReadOnlyList<int>>(Array.Empty<int>())));
        _genres = new GenresTab();
        _online = new OnlineTab(online, action => _app.Invoke(action));
        _played = new PlayedView();
        _played.PlayRequested += Play;
        _played.OpenRequested += album => ShowInLibrary(album, scrollToAlbum: true);
        _played.ContextRequested += OnAlbumContext;
        _random = new RandomTab();
        _random.Albums.ContextRequested += OnAlbumContext;
        _pages = new View[] { _search, _library, _queue, _recent, _genres, _online, _played, _random };
        foreach (var page in _pages)
        {
            page.X = 0;
            page.Y = HeaderBar.Rows + 1;
            page.Width = Dim.Fill();
            page.Height = Dim.Fill(FooterView.Rows);
        }

        _footer = new FooterView(player, _waves) { X = 0, Y = Pos.AnchorEnd(FooterView.Rows), Width = Dim.Fill(), Height = FooterView.Rows, WaveformStyle = waveformStyle, ShowVersion = settings?.Current.Ui.ShowVersion ?? true };
        _footer.SpectrumStyle = settings?.Current.Ui.Visualizer.Style ?? SpectrumStyle.Bars;
        if (settings?.Current.Ui.Visualizer is { LiveFeed: true } visualizer)
        {
            // Needs vismux on the player. Once it answers, the footer goes to the spectrum (see OnTick); without it nothing changes.
            _live = visualizer.Host.Length > 0 ? new VismuxClient(visualizer.Host, visualizer.Port, CrashLog.Info)
                : playerLocator is not null ? new VismuxClient(playerLocator.LocateAsync, visualizer.Port, CrashLog.Info)
                : null;
            _footer.Live = _live;
            _awaitingLive = _live is not null;
        }

        // The full-screen view draws its own copy of the waveform or spectrum (it has its own feed: reading the live one empties it).
        _info.Waves = _waves;
        var beatPulse = settings?.Current.Ui.Visualizer.BeatPulse ?? false;
        _footer.BeatPulse = beatPulse;
        _info.Feed = new SpectrumFeed(player, _waves) { Live = _live, BeatPulse = beatPulse };
        _info.ShowVisualizer = settings?.Current.Ui.Visualizer.FullScreen ?? false;
        _info.GrayscaleOnPause = settings?.Current.Ui.Covers.FullScreenGrayOnPause ?? false;
        _info.ShowNextTrack = settings?.Current.Ui.NextTrackNotice ?? true;
        SyncVisualizer();
        _info.VisualizerClicked += () =>
        {
            if (_footer.ShowSpectrum)
            {
                _footer.NextSpectrumStyle();
            }
            else
            {
                _footer.WaveformStyle = (WaveformStyle)(((int)_footer.WaveformStyle + 1) % Enum.GetValues<WaveformStyle>().Length);
            }

            SyncVisualizer();
        };

        _help.X = 0;
        _help.Y = HeaderBar.Rows + 1;
        _help.Width = Dim.Fill();
        _help.Height = Dim.Fill(FooterView.Rows);
        _help.Visible = false;
        if (settings is not null)
        {
            var model = new SettingsModel(settings, connectedUrl);
            _settings = new SettingsOverlay(model) { X = 0, Y = HeaderBar.Rows + 1, Width = Dim.Fill(), Height = Dim.Fill(FooterView.Rows), Visible = false };
            model.Changed += OnSettingsChanged;
            model.AddRequested += RequestServerChange;
            model.SwitchRequested += key =>
            {
                RequestedServer = key;
                RequestServerChange();
            };
            _settings.CloseRequested += ToggleSettings;
            _settings.PickColor = (name, colour) => ColorDialog.Show(_app, name, colour);
            _settings.DialogClosed += () =>
            {
                _tabTitle = ""; // the dialog put its own title on the terminal
                UpdateTabTitle();
            };
            _settings.AskText = (name, text, hint, accept) => TextDialog.Show(_app, name, text, hint, accept);
        }

        // The album view covers the whole screen.
        _info.X = 0;
        _info.Y = 0;
        _info.Width = Dim.Fill();
        _info.Height = Dim.Fill();
        _info.Visible = false;

        Add(_header, _header.Search, _messages, _tabs);
        Add(_pages);
        Add(_help);
        if (_settings is not null)
        {
            Add(_settings);
        }

        Add(_footer);
        Add(_info);
        _shield.Visible = false;
        Add(_shield);
        _menu.Visible = false;
        Add(_menu);
        if (musicInfo is not null)
        {
            _infoDialog = new InfoDialog(musicInfo) { X = Pos.Center(), Y = Pos.Center(), Width = Dim.Percent(75), Height = Dim.Percent(75), Visible = false };
            _infoDialog.CloseRequested += CloseMusicInfo;
            Add(_infoDialog);
        }

        _menu.Chosen += RunMenuEntry;
        _shield.Clicked += () =>
        {
            CloseMenu();
            CloseMusicInfo();
        };
        _library.Albums.ContextRequested += OnAlbumContext;
        _recent.Albums.ContextRequested += OnAlbumContext;
        _library.GroupContextRequested += OnGroupContext;
        _search.List.ContextRequested += OnSearchContext;
        _footer.SourceName = _info.SourceName = SourceOf;
        _info.Player = player;
        _footer.CoverClicked += OpenInfo;
        _footer.StationClicked += () =>
        {
            _tabs.Selected = 5;
            _online.ShowPlayed();
            FocusPage();
        };
        _info.CloseRequested += CloseInfo;

        _tabs.SelectedChanged += ShowTab;
        _tabs.TabClicked += _ => FocusPage();   // like the number keys: the page gets the keyboard, not the search box
        ShowTab(0);
        _tabs.Selected = startupView.TabIndex();

        _header.Search.TextChanged += (_, _) => OnSearchTextChanged();
        _header.SyncClicked += OfferResync;
        _header.ServerClicked += RequestServerChange;
        _header.SettingsClicked += ToggleSettings;
        _search.PlayRequested += Play;
        _search.QueueRequested += OnQueueRequested;
        _search.Notice += Notice;
        _search.GenreChosen += genre =>
        {
            _tabs.Selected = 1;
            _library.SelectGenre(genre.Name);
            _library.Artists.SetFocus();
        };
        search.Changed += outcome => _app.Invoke(() => _search.Show(outcome));
        _library.Albums.PlayRequested += Play;
        _library.Albums.QueueRequested += OnQueueRequested;
        _library.Albums.VisibleAlbumsChanged += _refresher.SetVisible;
        _recent.Albums.PlayRequested += Play;
        _recent.Albums.QueueRequested += OnQueueRequested;
        _recent.Albums.VisibleAlbumsChanged += _refresher.SetVisible;
        _random.Albums.PlayRequested += Play;
        _random.Albums.QueueRequested += OnQueueRequested;
        _random.Albums.VisibleAlbumsChanged += _refresher.SetVisible;
        foreach (var albums in new[] { _library.Albums, _recent.Albums, _random.Albums })
        {
            albums.ArtistClicked += (album, artist) => ShowInLibrary(album, scrollToAlbum: false, artist);
            albums.GenreClicked += genre =>
            {
                _tabs.Selected = 1;
                _library.CloseFilter();
                _library.SelectGenre(genre);
                _library.Artists.SetFocus();
            };
            albums.YearClicked += year =>
            {
                _tabs.Selected = 1;
                _library.CloseFilter();
                _library.SelectYear(year);
                _library.Artists.SetFocus();
            };
        }

        _footer.ArtistClicked += (album, artist) => ShowInLibrary(album, scrollToAlbum: false, artist);
        _footer.ArtistsOf = now => _catalog.Current is not { } library ? []
            : library.ArtistsOf(now.Track) is { Count: > 0 } ofTrack ? ofTrack
            : library.ArtistsOf(now.Album);
        _footer.AlbumClicked += album => ShowInLibrary(album, scrollToAlbum: true);
        _search.ArtistChosen += artist =>
        {
            // LMS also lists people who only appear on tracks (guests, "Band/Guest" credits). The Library's artist list is the Album
            // Artist list, so there is nothing to open: say so and stay on the results.
            if (_catalog.Current is { } index && index.AlbumCountOf(artist.Id) == 0)
            {
                Notice($"{artist.Name} has no album of its own: it only appears on tracks.");
                return;
            }

            _tabs.Selected = 1;
            _library.SelectArtist(artist.Id);
            _library.Artists.SetFocus();
        };

        // The service raises events on background threads; everything touching views goes through the UI thread.
        catalog.StatusChanged += _ => _app.Invoke(OnStatusChanged);
        catalog.CatalogChanged += _ => _app.Invoke(OnCatalogChanged);
        catalog.PromptRequested += p => _app.Invoke(() => OnPrompt(p));
        catalog.AlbumRefreshed += _ => _app.Invoke(() =>
        {
            if (_infoVisible)
            {
                return;
            }

            _library.Albums.SetNeedsDraw();
            _recent.Albums.SetNeedsDraw();
            _random.Albums.SetNeedsDraw();
        });
        CoverArt.Source.Updated += () => Interlocked.Exchange(ref _coversDirty, 1);

        _app.Keyboard.KeyDown += OnGlobalKey;
        // Esc is used inside the app (close, back, clear); only Ctrl+Q quits.
        if (_app.Keyboard.KeyBindings.TryGet(Key.Esc, out _))
        {
            _app.Keyboard.KeyBindings.Remove(Key.Esc);
        }

        _app.AddTimeout(FrameInterval, OnTick);
        // The footer is otherwise redrawn once a second (see OnTick); the spectrum needs about 30 frames a second.
        _app.AddTimeout(LiveInterval, () =>
        {
            if (_infoVisible)
            {
                if (_info.Animated)
                {
                    _info.SetNeedsDraw();
                }
            }
            else if (_footer.Animated)
            {
                _footer.SetNeedsDraw();
            }

            return true;
        });
        UpdateTabTitle();
        player.Changed += () => _app.Invoke(OnPlayerChanged);
        if (lyrics is not null)
        {
            lyrics.Changed += () => _app.Invoke(PushLyrics);
            lyrics.Notice += text => _app.Invoke(() => Notice(text));
        }

        player.Notice += text => _app.Invoke(() => Notice(text));
        _queue.Notice += Notice;
        _online.Notice += Notice;
        _genres.Notice += Notice;
        _genres.RandomRequested += OnRandomRequested;
        _genres.ArtistChosen += albumId =>
        {
            if (_catalog.Current?.Album(albumId) is { } album)
            {
                ShowInLibrary(album, scrollToAlbum: false);
            }
        };
        _queue.ClearRequested += () => _messages.ShowPrompt(
            "Clear the whole queue? Playback stops.",
            new PromptChoice('Y', "Clear", _player.ClearQueue),
            new PromptChoice('N', "No", () => { }));
        _queue.LoadRequested += (saved, replace) =>
        {
            if (!replace)
            {
                _player.PlaySaved(saved, false);
                return;
            }

            // Loading a queue restarts the stream, which is audible as a gap: say so before doing it.
            _messages.ShowPrompt(
                $"Replace the queue with \"{saved.Name}\"? The music restarts (not gapless).",
                new PromptChoice('Y', "Replace", () => _player.PlaySaved(saved, true)),
                new PromptChoice('N', "No", () => { }));
        };
        if (_waves is not null)
        {
            _waves.Updated += () => _app.Invoke(() => { if (!_infoVisible) { _footer.SetNeedsDraw(); } });
        }

        ApplyCatalog();
        _library.Artists.SetFocus();
    }

    protected override void Dispose(bool disposing)
    {
        if (disposing)
        {
            _recent.Cancel();
            _refresher.Dispose();
            _live?.Dispose();
        }

        base.Dispose(disposing);
    }

    /// <summary>True while a radio stream plays: it has no tracks to skip and no position to seek to.</summary>
    /// <summary>Where a streamed track comes from. Spotty and SpotOn both use Spotify addresses: the app it was played from tells which.</summary>
    private string? SourceOf(NowPlaying now) =>
        now.Source == "Spotify" && _online.PlayedApp is { Command: "spotty" or "spoton" } app ? app.Name : now.Source;

    private bool OnRadio => _player.Current?.Station is not null;

    private void RequestServerChange()
    {
        ChangeServerRequested = true;
        _app.RequestStop();
    }

    private void ShowInLibrary(CatalogAlbum album, bool scrollToAlbum, int? artist = null)
    {
        if ((artist ?? album.ArtistId) is not { } artistId)
        {
            Notice("This album has no album artist to open.");
            return;
        }

        if (artist is not null && _catalog.Current is { } index && index.AlbumCountOf(artistId) == 0)
        {
            Notice($"{index.ArtistName(artistId) ?? "This artist"} has no album of its own: it only appears on tracks.");
            return;
        }

        _tabs.Selected = 1;
        _library.SelectArtist(artistId);
        if (scrollToAlbum)
        {
            _library.Albums.ScrollToAlbum(album.Id);
        }

        _library.Artists.SetFocus();
    }

    private void ShowTab(int index)
    {
        if (_settingsVisible)
        {
            // A tab was clicked while the settings page is open: the page gives way to it.
            _settingsVisible = false;
            _settings!.Visible = false;
        }

        if (index == 0 && _currentTab > 0)
        {
            _tabBeforeSearch = _currentTab;
        }

        _currentTab = index;
        for (var i = 0; i < _pages.Length; i++)
        {
            _pages[i].Visible = i == index;
        }

        // Hidden views no longer paint, so what they showed must be withdrawn explicitly: their sixel images, their
        // pending cover requests and their on-view refreshes.
        if (index != 1)
        {
            SixelCovers.Release(_library.Albums);
            CoverArt.Source.Want(_library.Albums, Array.Empty<CoverKey>());
            _refresher.SetVisible(Array.Empty<CatalogAlbum>());
            _library.Albums.ForgetVisible();
        }

        if (index == 2)
        {
            _queue.Refresh();
        }

        if (index == 5)
        {
            _online.Show();
        }

        if (index == 6)
        {
            _played.ResetCovers();
            RefreshPlayed();
        }
        else
        {
            SixelCovers.Release(_played);
            CoverArt.Source.Want(_played, Array.Empty<CoverKey>());
        }

        if (index == 3)
        {
            _recent.Albums.ResetCovers();
            _recent.Refresh();
        }
        else
        {
            _recent.Cancel();
            SixelCovers.Release(_recent.Albums);
            CoverArt.Source.Want(_recent.Albums, Array.Empty<CoverKey>());
            _recent.Albums.ForgetVisible();
        }

        if (index == 7)
        {
            _random.Albums.ResetCovers();
        }
        else
        {
            SixelCovers.Release(_random.Albums);
            CoverArt.Source.Want(_random.Albums, Array.Empty<CoverKey>());
            _random.Albums.ForgetVisible();
        }

        if (index != 0)
        {
            SixelCovers.Release(_search.List);
            CoverArt.Source.Want(_search.List, Array.Empty<CoverKey>());
        }

        if (index == 5)
        {
            _online.List.ResetCovers();
        }
        else
        {
            SixelCovers.Release(_online.List);
            CoverArt.Source.Want(_online.List, Array.Empty<CoverKey>());
        }

        SetNeedsDraw();
    }

    /// <summary>A play was logged (any thread): the Played tab lists it when it is the one on show.</summary>
    public void OnPlayLogged() => _app.Invoke(() =>
    {
        if (_currentTab == 6)
        {
            RefreshPlayed();
        }
    });

    /// <summary>Reads the play log again and gives the Played tab its three lists.</summary>
    private void RefreshPlayed()
    {
        if (_history?.Invoke() is not { } store)
        {
            _played.SetMessage(_history is null ? "The play log is not available in demo mode." : "The play log starts once the server is known. Play something.");
            return;
        }

        var days = _userSettings?.Current.History.TrackDays ?? 3;
        _played.SetData(store.All(), _catalog.Current, days, DateTimeOffset.Now, _userSettings?.Current.History.ListenPercent ?? 50);
    }

    private void Play(CatalogAlbum album, IReadOnlyList<CatalogTrack> tracks, int trackIndex)
    {
        if (tracks.Count == 0)
        {
            Notice("This album's tracks are still loading.");
            return;
        }

        _player.Play(album, tracks, trackIndex);
    }

    private void OnQueueRequested(QueueAction action, CatalogAlbum album, IReadOnlyList<CatalogTrack> tracks, int trackIndex)
    {
        if (tracks.Count == 0)
        {
            Notice("This album's tracks are still loading.");
            return;
        }

        _player.Enqueue(action, album, tracks);
    }

    private string _tabTitle = "";

    /// <summary>The terminal tab title: "cLiMS", or "cLiMS ▶ - Track name" (⏸ while paused) once a track is loaded.</summary>
    private void UpdateTabTitle()
    {
        var title = _player.Current is { } now ? $"cLiMS {(_player.IsPlaying ? "▶" : "⏸")} - {now.Track.Title}" : "cLiMS";
        if (title == _tabTitle)
        {
            return;
        }

        _tabTitle = title;
        try
        {
            Console.Title = title;
        }
        catch (IOException)
        {
            // No console to title (redirected output): nothing to do.
        }
    }

    private void OnPlayerChanged()
    {
        UpdateTabTitle();
        if (_infoVisible)
        {
            if (_player.Current is { } playing)
            {
                _info.Show(playing, _catalog.Current);
                PushQueue();
                _lyrics?.Show(playing);
                PushLyrics();
            }
            else
            {
                CloseInfo();
            }
        }

        if (!_infoVisible)
        {
            _footer.SetNeedsDraw();
            _queue.Refresh();
        }

        WantWaveforms();
    }

    /// <summary>Asks the waveform service for the current track first and the next queue entry ahead of time.</summary>
    private void WantWaveforms()
    {
        if (_waves is null)
        {
            return;
        }

        var current = _player.Current?.Track.Id;
        var queue = _player.Queue;
        var next = _player.QueueIndex >= 0 && _player.QueueIndex + 1 < queue.Count ? queue[_player.QueueIndex + 1].Track.Id : (int?)null;
        var signature = $"{current}:{next}";   // streams have negative ids: nothing to analyse
        if (signature == _waveSignature)
        {
            return;
        }

        _waveSignature = signature;
        _waves.Want(new[] { current, next }.Where(i => i is > 0).Select(i => i!.Value).ToArray());
    }

    private void Notice(string text)
    {
        _messages.ShowNotice(text);
        _noticeUntil = DateTime.UtcNow + NoticeDuration;
    }

    private void OnStatusChanged()
    {
        _header.Refresh();
        ApplyCatalog();

        // Failures and cancellations explain themselves in the status detail; make sure the user sees it.
        var status = _catalog.Status;
        if (status.Detail is { Length: > 0 } detail && status.State is SyncState.NotSynced or SyncState.Offline or SyncState.LoginRequired)
        {
            Notice(detail);
        }
    }

    private void OnCatalogChanged()
    {
        _refresher.Reset();
        ApplyCatalog();

        // The index changed under the search results (a sync finished, or tracks arrived): search again.
        if (_header.Search.Text.Trim().Length > 0)
        {
            _searchService.Query(_header.Search.Text);
        }
    }

    /// <summary>Gives the tabs the current catalogue, or an explanation when there is none.</summary>
    private void ApplyCatalog()
    {
        var catalog = _catalog.Current;
        var status = _catalog.Status;
        var message = status.State switch
        {
            SyncState.Syncing => "Syncing the library…",
            SyncState.Offline => "The server cannot be reached and there is no saved library yet. Press F5 to retry.",
            SyncState.LoginRequired => "The server asks for a username and password. Press F2 to enter them.",
            _ => "Library not synced yet. Press F5 to sync.",
        };
        _library.SetCatalog(catalog, message);
        _recent.SetCatalog(catalog, message);
        _random.SetCatalog(catalog, message);
        RefreshPlayed();
        _genres.SetCatalog(catalog, message);
        _search.SetCatalog(catalog);
    }

    private void OnPrompt(SyncPrompt prompt)
    {
        var text = prompt.Reason switch
        {
            SyncPromptReason.FirstBuild => $"Library not synced yet ({prompt.Detail}). Sync now?",
            SyncPromptReason.IndexOutdated => $"The saved library lacks details this version reads ({prompt.Detail}). Resync now?",
            _ => $"Server library changed ({prompt.Detail}). Resync now?",
        };
        _messages.ShowPrompt(text, new PromptChoice('Y', "Sync now", StartSync), new PromptChoice('L', "Later", _catalog.DeferSync));
    }

    /// <summary>F5 or a click on the status: ask whether to resync, or whether to cancel a running sync.</summary>
    private void OfferResync()
    {
        var status = _catalog.Status;
        var now = DateTimeOffset.UtcNow;
        var (_, label, _) = HeaderBar.Describe(status, now);
        if (status.State == SyncState.Demo)
        {
            Notice("Demo mode: there is no server to sync with.");
        }
        else if (status.State == SyncState.Syncing)
        {
            _messages.ShowPrompt(label + ". Cancel it?", new PromptChoice('Y', "Cancel sync", _catalog.CancelSync), new PromptChoice('N', "Keep going", () => { }));
        }
        else
        {
            var text = status.State == SyncState.Synced ? $"Synced {HeaderBar.Age(status.SyncedAt, now)}" : label;
            _messages.ShowPrompt(text + ", resync now?", new PromptChoice('Y', "Resync", StartSync), new PromptChoice('N', "No", () => { }));
        }
    }

    /// <summary>A random queue from the Genres tab: appending just happens, replacing asks first (the music restarts).</summary>
    private void OnRandomRequested(IReadOnlyList<(CatalogAlbum Album, CatalogTrack Track)> items, bool replace, string what)
    {
        if (!replace || _player.Queue.Count == 0)
        {
            _player.PlayTracks(items, replace);
            return;
        }

        _messages.ShowPrompt(
            $"Replace the queue with {items.Count} random tracks of {what}? The music restarts (not gapless).",
            new PromptChoice('Y', "Replace", () => _player.PlayTracks(items, true)),
            new PromptChoice('N', "No", () => { }));
    }

    private void StartSync() => _ = RunSyncAsync();

    private async Task RunSyncAsync()
    {
        try
        {
            await _catalog.SyncAsync();
        }
        catch (Exception ex)
        {
            CrashLog.Write(ex); // SyncAsync reports LMS failures through the status; anything else is a bug worth a log line
        }
    }

    private void OnSearchTextChanged()
    {
        // Switch to the Search tab as soon as the user types. The local search is fast enough to run on every keystroke;
        // only the server part (while the index is incomplete) is debounced, inside the service.
        _tabs.Selected = 0;
        _searchService.Query(_header.Search.Text);
    }

    private (int W, int H) _lastSize;
    private DateTime _resizeSettledAt = DateTime.MinValue;
    private int _resizeRefreshes;

    /// <summary>
    /// A terminal erases its sixel images when the window is resized, while the user is still dragging and for a moment after.
    /// Once the size has stopped changing, send them again (twice, a little apart, as the terminal may finish later than we do).
    /// </summary>
    private void RedrawCoversAfterResize(DateTime now)
    {
        var size = (Viewport.Width, Viewport.Height);
        if (size != _lastSize)
        {
            _lastSize = size;
            _resizeRefreshes = 2;
            _resizeSettledAt = now + TimeSpan.FromMilliseconds(400);
            return;
        }

        if (_resizeRefreshes == 0 || now < _resizeSettledAt)
        {
            return;
        }

        _resizeRefreshes--;
        _resizeSettledAt = now + TimeSpan.FromMilliseconds(1000);
        SixelCovers.Refresh();
        _info.SetNeedsDraw();
        _library.Albums.SetNeedsDraw();
        _recent.Albums.SetNeedsDraw();
        _random.Albums.SetNeedsDraw();
        _played.SetNeedsDraw();
        _search.List.SetNeedsDraw();
        _online.List.SetNeedsDraw();
        _footer.SetNeedsDraw();
    }

    private bool OnTick()
    {
        if (_awaitingLive && _live is { IsFound: true })
        {
            // The live feed is there: the spectrum is what to show, unless the user chose already (F8, F9).
            _awaitingLive = false;
            _footer.ShowSpectrum = true;
            _footer.SetNeedsDraw();
            SyncVisualizer();
        }

        var now = DateTime.UtcNow;
        // Sixel support is detected asynchronously a moment after startup; repaint covers once it is known.
        if (!_sixelSeen && SixelCovers.Available)
        {
            _sixelSeen = true;
            _library.Albums.SetNeedsDraw();
            _recent.Albums.SetNeedsDraw();
            _random.Albums.SetNeedsDraw();
            _played.SetNeedsDraw();
            _search.List.SetNeedsDraw();
            _online.List.SetNeedsDraw();
        }

        RedrawCoversAfterResize(now);

        if (Interlocked.Exchange(ref _coversDirty, 0) == 1)
        {
            _info.SetNeedsDraw();
            if (!_infoVisible)
            {
            _library.Albums.SetNeedsDraw();
            _recent.Albums.SetNeedsDraw();
            _random.Albums.SetNeedsDraw();
            _played.SetNeedsDraw();
            _search.List.SetNeedsDraw();
            _online.List.SetNeedsDraw();
            }
        }

        if (_noticeUntil != DateTime.MinValue && now > _noticeUntil)
        {
            _noticeUntil = DateTime.MinValue;
            if (_messages.Choices.Count == 0)
            {
                _messages.ClearMessage();
            }
        }

        _player.Tick(now - _lastTick);
        _lastTick = now;
        _header.Adapt(Viewport.Width);
        _footer.ShowCover = Viewport.Width >= MinWidth;
        _footer.ShowWaveform = _waveformEnabled && Viewport.Height >= MinHeight;
        // While the album view is open the screen under it stays still: repainting it would wipe the cover image (a sixel is erased by any text written over it).
        // Once a second is enough (the clock shows whole seconds; changes of state redraw at once). Every redraw makes the driver
        // reposition the terminal's cursor, which restarts its blink: ten a second made a text field's cursor flicker.
        var secondPassed = now - _lastSlowDraw >= TimeSpan.FromSeconds(1);
        if (secondPassed)
        {
            _lastSlowDraw = now;
            if (!_infoVisible)
            {
                _footer.SetNeedsDraw();
            }

            _header.Refresh();
        }

        if (_infoVisible)
        {
            _info.Tick(_player.Elapsed, now);
        }

        return true;
    }

    private void OnGlobalKey(object? sender, Key key)
    {
        // Already used up, such as a keypad key that was sent again as its main key.
        if (key.Handled)
        {
            return;
        }

        // The dialogs of the settings page (colour picker, input box) are modal and take their own keys.
        if (_settings?.DialogOpen == true)
        {
            return;
        }

        if (key == Key.Q.WithCtrl)
        {
            _app.RequestStop();
            key.Handled = true;
            return;
        }

        // Next / previous track work from everywhere, even while typing in a text field.
        if (key == Key.N.WithAlt || key == Key.P.WithAlt || key == Key.CursorRight.WithAlt || key == Key.CursorLeft.WithAlt)
        {
            if (key == Key.N.WithAlt || key == Key.CursorRight.WithAlt)
            {
                if (!OnRadio) { _player.Next(); }
            }
            else
            {
                if (!OnRadio) { _player.Previous(); }
            }

            key.Handled = true;
            return;
        }

        // The MilkDrop visualizer, a program of its own, from everywhere too.
        if (key == Key.V.WithAlt)
        {
            OpenMilk();
            key.Handled = true;
            return;
        }

        // Ctrl+Enter or F12 opens the full-screen album view (as a click on the cover in the footer does). Not Ctrl+F: that opens the filter
        // of the Library and Genres tabs. F12 is for terminals that send Ctrl+Enter as a plain Enter.
        if ((key == Key.Enter.WithCtrl || key == Key.F12) && !_infoVisible && !_menuVisible)
        {
            OpenInfo();
            key.Handled = true;
            return;
        }

        if (_settings is not null && SettingsOverlay.IsToggleKey(key) && !_settingsVisible && !_infoVisible && !_menuVisible && !_helpVisible)
        {
            ToggleSettings();
            key.Handled = true;
            return;
        }

        // While the settings page is open it takes every key (F10 and Esc close it).
        if (_settingsVisible)
        {
            _settings!.HandleKey(key);
            key.Handled = true;
            return;
        }

        if (_infoDialogVisible)
        {
            if (key == Key.Esc || key.AsRune.Value is 'q' or 'Q')
            {
                CloseMusicInfo();
                key.Handled = true;
            }

            return; // the other keys are the dialog's (it scrolls), and nothing else may act under it
        }

        if (_menuVisible)
        {
            if (key == Key.CursorDown)
            {
                _menu.MoveSelection(1);
            }
            else if (key == Key.CursorUp)
            {
                _menu.MoveSelection(-1);
            }
            else if (key == Key.Enter)
            {
                RunMenuEntry();
            }
            else if (key == Key.Esc)
            {
                CloseMenu();
            }

            key.Handled = true;
            return;
        }

        if (_infoVisible)
        {
            var c = key.AsRune.Value;
            if (key == Key.Esc || key == Key.Enter || c is 'q' or 'Q')
            {
                CloseInfo();
            }
            else if (key == Key.Space)
            {
                _player.TogglePlay();
            }
            else if (c is '+' or '=')
            {
                _player.SetVolume(_player.Volume + 5);
            }
            else if (c == '-')
            {
                _player.SetVolume(_player.Volume - 5);
            }
            else if (key == Key.CursorRight || key == Key.CursorLeft)
            {
                if (!OnRadio) { _player.Seek(TimeSpan.FromSeconds(key == Key.CursorRight ? 10 : -10)); }
            }
            else if (c is 'r' or 'R')
            {
                _lyrics?.Show(_player.Current, refresh: true, otherProvider: true);
            }
            else if (c is 'l' or 'L')
            {
                _lyrics?.EnableOnline();
            }
            else if (key == Key.F3)
            {
                CoverArt.SetStyle(CoverPlace.FullScreen, CoverArt.NextStyle(CoverPlace.FullScreen));
                _info.ResetCovers();
                _info.SetNeedsDraw();
            }
            else if (key == Key.F4)
            {
                CoverArt.FullScreenSize = CoverArt.NextSize(CoverArt.FullScreenSize);
                _info.ResetCovers();
                _info.SetNeedsDraw();
            }
            else
            {
                _info.HandleLyricsKey(key);
            }

            key.Handled = true;
            return;
        }

        var searching = _header.Search.HasFocus;
        if (searching)
        {
            if (key == Key.Esc)
            {
                LeaveSearch();
                key.Handled = true;
            }
            else if (key == Key.Enter || key == Key.CursorDown)
            {
                FocusPage();
                key.Handled = true;
            }

            return;
        }

        // Typing a queue name: the text field gets every key except Esc and Enter.
        if (_queue.Naming)
        {
            if (key == Key.Esc)
            {
                _queue.CancelNaming();
                key.Handled = true;
            }
            else if (key == Key.Enter)
            {
                _queue.ConfirmName();
                key.Handled = true;
            }

            return;
        }

        // Typing the text of a search in an app: same, the text field gets every key except Esc and Enter.
        if (_online.Searching)
        {
            if (key == Key.Esc)
            {
                _online.CancelSearch();
                key.Handled = true;
            }
            else if (key == Key.Enter)
            {
                _online.ConfirmSearch();
                key.Handled = true;
            }

            return;
        }

        if (_helpVisible && key == Key.Esc)
        {
            ToggleHelp();
            key.Handled = true;
            return;
        }

        // Esc in the results clears the search and goes back to the tab the user came from.
        if (key == Key.Esc && _tabs.Selected == 0 && _messages.Choices.Count == 0)
        {
            LeaveSearch();
            key.Handled = true;
            return;
        }

        var ch = key.AsRune.Value is > 32 and < 0xFFFF ? (char)key.AsRune.Value : '\0';

        // A pending question (sync now?) takes its answer keys before anything else.
        if (_messages.Choices.Count > 0)
        {
            if ((key == Key.Enter && _messages.Answer(_messages.Choices[0].Key))
                || (key == Key.Esc && _messages.Answer(_messages.Choices[^1].Key))
                || (ch != '\0' && _messages.Answer(ch)))
            {
                key.Handled = true;
                return;
            }
        }

        if (ch == '?')
        {
            ToggleHelp();
            key.Handled = true;
            return;
        }

        // Filtering the left list of the Library: the text field gets every key except Esc (close) and Enter / Down (to the list).
        if (_library.Filtering && _library.Filter.Field.HasFocus)
        {
            if (key == Key.Esc)
            {
                _library.CloseFilter();
                key.Handled = true;
            }
            else if (key == Key.Enter || key == Key.CursorDown)
            {
                _library.Artists.SetFocus();
                key.Handled = true;
            }

            return;
        }

        if (key == Key.F.WithCtrl && _tabs.Selected == 1)
        {
            _library.BeginFilter();
            key.Handled = true;
            return;
        }

        if (_tabs.Selected == 4 && _genres.HasFocus && _genres.HandleKey(key))
        {
            key.Handled = true;
            return;
        }

        if (_tabs.Selected == 2 && _queue.List.HasFocus && _queue.HandleKey(key))
        {
            key.Handled = true;
            return;
        }

        if (_tabs.Selected == 5 && _online.List.HasFocus && _online.HandleKey(key))
        {
            key.Handled = true;
            return;
        }

        // Letters are type-ahead in the left list, and a/n mean add / play next in the album pane.
        // Digits switch tabs, except in the middle of typing a name to jump to (a name can start with a digit).
        var typeAhead = (_library.Artists.HasFocus && _library.Artists.Typing) || (_tabs.Selected == 4 && _genres.TypingAhead);
        var albumKeys = _library.Albums.HasFocus;
        switch (ch)
        {
            case '/':
                // Deferred, otherwise the same key press is also typed into the freshly focused field.
                _app.AddTimeout(TimeSpan.FromMilliseconds(1), () =>
                {
                    _header.Search.SetFocus();
                    return false;
                });
                break;
            case '1' or '2' or '3' or '4' or '5' or '6' or '7' or '8' when !typeAhead:
                if (ch == '4' && _tabs.Selected == 3)
                {
                    _recent.Refresh(); // pressing 4 on the tab itself asks the server again
                }

                if (ch == '8' && _tabs.Selected == 7)
                {
                    _random.Shuffle(); // pressing 8 on the tab itself picks again
                }

                _tabs.Selected = ch - '1';
                FocusPage();
                break;
            case '+' or '=':
                _player.SetVolume(_player.Volume + 5);
                break;
            case '-':
                _player.SetVolume(_player.Volume - 5);
                break;
            default:
                if (key == Key.Space)
                {
                    _player.TogglePlay();
                }
                else if (key == Key.CursorRight)
                {
                    if (GridArrows || PlayedArrows)
                    {
                        return; // the grid of albums, or the Played tab, takes them
                    }

                    if (!OnRadio) { _player.Seek(TimeSpan.FromSeconds(10)); }
                }
                else if (key == Key.CursorLeft)
                {
                    if (GridArrows || PlayedArrows)
                    {
                        return;
                    }

                    if (!OnRadio) { _player.Seek(TimeSpan.FromSeconds(-10)); }
                }
                else if (key == Key.F3)
                {
                    // The style of the place in front: the full-screen cover while it is open, else the lists. For this session only.
                    var place = _infoVisible ? CoverPlace.FullScreen : CoverPlace.Library;
                    CoverArt.SetStyle(place, CoverArt.NextStyle(place));
                    _library.Albums.ResetCovers();
                    _library.Albums.SetNeedsDraw();
                    _recent.Albums.ResetCovers();
                    _recent.Albums.SetNeedsDraw();
                    _random.Albums.ResetCovers();
                    _random.Albums.SetNeedsDraw();
                    _played.ResetCovers();
                    _played.SetNeedsDraw();
                    _info.SetNeedsDraw();
                }
                else if (key == Key.F4)
                {
                    CoverArt.LibrarySize = CoverArt.NextSize(CoverArt.LibrarySize);
                    _library.Albums.Relayout();
                    _recent.Albums.Relayout();
                    _random.Albums.Relayout();
                    _played.ResetCovers();
                    _played.SetNeedsDraw();
                }
                else if (key == Key.F7 && _played.Visible)
                {
                    // Albums of the Played tab: grid or mosaic. For this session only.
                    CoverArt.PlayedLayout = CoverArt.PlayedLayout == PlayedLayout.Grid ? PlayedLayout.Mosaic : PlayedLayout.Grid;
                    _played.LayoutChanged();
                }
                else if (key == Key.F7)
                {
                    // Album layout of the Library and Recently added tabs: list or grid. For this session only.
                    CoverArt.Layout = CoverArt.Layout == AlbumLayout.List ? AlbumLayout.Grid : AlbumLayout.List;
                    _library.Albums.LayoutChanged();
                    _recent.Albums.LayoutChanged();
                    _random.Albums.LayoutChanged();
                }
                else if (key == Key.F8)
                {
                    // Waveform or spectrum in the footer. For this session only.
                    _awaitingLive = false;
                    _footer.ShowSpectrum = !_footer.ShowSpectrum;
                    _footer.SetNeedsDraw();
                    SyncVisualizer();
                }
                else if (key == Key.F9)
                {
                    // The next spectrum style (and the spectrum itself, if the waveform was showing).
                    _awaitingLive = false;
                    _footer.ShowSpectrum = true;
                    _footer.NextSpectrumStyle();
                    SyncVisualizer();
                }
                else if (key == Key.F2)
                {
                    RequestServerChange();
                }
                else if (key == Key.F5)
                {
                    OfferResync();
                }
                else if (key == Key.F6)
                {
                    _library.CycleDimension();
                }
                else
                {
                    return;
                }

                break;
        }

        key.Handled = true;
    }

    private void OpenMilk()
    {
        if (MilkLauncher.Open(_userSettings?.Current.Ui.Visualizer ?? new VisualizerSettings(), _connectedUrl, _playerId?.Invoke(), text => _app.Invoke(() => MilkNotice(text))) is { } message)
        {
            MilkNotice(message);
        }
        else if (_messages.Choices.Count == 0)
        {
            _messages.ClearMessage(); // such as what was missing at the last try
        }
    }

    /// <summary>The full-screen view covers the message line: it closes, so the message is seen.</summary>
    private void MilkNotice(string text)
    {
        CloseInfo();
        Notice(text);
    }

    private void OpenInfo()
    {
        if (_infoVisible || _helpVisible || _settingsVisible || _infoDialogVisible || _player.Current is not { } now)
        {
            return;
        }

        _infoVisible = true;
        _info.Show(null, null); // forget the last album: the first show always paints
        _info.Show(now, _catalog.Current);
        PushQueue();
        _lyrics?.Show(now);
        PushLyrics();
        // Sixel images sit above any text and cannot be dimmed: while the view is open everything under it draws its covers in cells.
        PaintView.Dimmed = true;
        ReleaseSixels();
        _info.Visible = true;
        _info.SetFocus();
        SetNeedsDraw();
    }

    private void OnAlbumContext(CatalogAlbum album, IReadOnlyList<CatalogTrack> tracks, int index, System.Drawing.Point at)
    {
        if (tracks.Count == 0)
        {
            Notice("This album's tracks are still loading.");
            return;
        }

        // Index -1 is the cover: the whole album. Otherwise the one track (played with the rest of the album queued behind it).
        var from = Math.Max(0, index);
        IReadOnlyList<CatalogTrack> chosen = index >= 0 ? new[] { tracks[index] } : tracks;
        OpenMenu(
            WithInfo([new MenuEntry("Play", () => Play(album, tracks, from)), new MenuEntry("Enqueue", () => OnQueueRequested(QueueAction.Add, album, chosen, from)), .. SimilarEntries(album, chosen, at)], album),
            at);
    }

    /// <summary>"Play similar…" and "Enqueue similar…": each opens a second menu, where the first was, asking how many tracks.</summary>
    private IReadOnlyList<MenuEntry> SimilarEntries(CatalogAlbum album, IReadOnlyList<CatalogTrack> seed, System.Drawing.Point at)
    {
        MenuEntry Entry(string label, bool replace) => new(label, () => OpenMenu(
            [.. GenresTab.Sizes.Select(n => new MenuEntry($"{n} tracks", () => AddSimilar(album, seed, n, replace)))],
            at));

        return [Entry("Play similar…", true), Entry("Enqueue similar…", false)];
    }

    /// <summary>
    /// Random tracks like <paramref name="seed"/> (one track, or an album's): they replace the queue and start playing, or
    /// are appended to it. Replacing does not ask first: the menu said "Play".
    /// </summary>
    private void AddSimilar(CatalogAlbum album, IReadOnlyList<CatalogTrack> seed, int count, bool replace)
    {
        if (_catalog.Current is not { } catalog || seed.Count == 0)
        {
            Notice("The tracks are still loading.");
            return;
        }

        if (!SimilarTracks.HasGenre(catalog, seed))
        {
            Notice("The selection has no genre, so there is nothing to match.");
            return;
        }

        // When appending, what is queued is not picked again; a queue about to be replaced rules nothing out.
        var queued = replace ? [] : _player.Queue.Select(q => q.Track.Id);
        var items = SimilarTracks.Pick(catalog, album.Year, seed, count, queued, Random.Shared);
        if (items.Count == 0)
        {
            Notice(replace ? "No similar tracks." : "No similar tracks that are not queued already.");
            return;
        }

        _player.PlayTracks(items, replace);
    }

    /// <summary>The menu of a search result: an album or a track can also be matched with similar tracks.</summary>
    private void OnSearchContext(ResultItem item, System.Drawing.Point at)
    {
        var entries = new List<MenuEntry>
        {
            new("Play", _search.List.ActivateSelected),
            new("Enqueue", () => _search.List.RequestQueue(QueueAction.Add)),
        };
        if (_catalog.Current is { } catalog)
        {
            if (item.Data is CatalogAlbum album)
            {
                entries.AddRange(SimilarEntries(album, catalog.TracksOf(album.Id), at));
            }
            else if (item.Data is CatalogTrack track && catalog.Album(track.AlbumId) is { } owner)
            {
                // The library's own row of the track, when there is one: a hit from the server may carry less.
                entries.AddRange(SimilarEntries(owner, [catalog.TracksOf(owner.Id).FirstOrDefault(t => t.Id == track.Id) ?? track], at));
            }
        }

        OpenMenu(entries, at);
    }

    /// <summary>The entries of an album's menu, with Info after them when the lookups are available.</summary>
    private IReadOnlyList<MenuEntry> WithInfo(IReadOnlyList<MenuEntry> entries, CatalogAlbum album) =>
        _infoDialog is null ? entries : [.. entries, new MenuEntry("Info", () => OpenMusicInfo(album))];

    /// <summary>Opens the Info dialog of an album: its lookups start now.</summary>
    private void OpenMusicInfo(CatalogAlbum album)
    {
        if (_infoDialog is null || _infoDialogVisible || _infoVisible || _helpVisible || _settingsVisible)
        {
            return;
        }

        _infoDialogVisible = true;
        // Sixel images sit above any text: everything under the dialog draws its covers in cells, dimmed, while it is open.
        PaintView.Dimmed = true;
        ReleaseSixels();
        _shield.Visible = true;
        _infoDialog.Visible = true;
        _infoDialog.Show(album, _catalog.Current?.ArtistsOf(album).Select(a => a.Name).ToList());
        _infoDialog.SetFocus();
        SetNeedsDraw();
    }

    private void CloseMusicInfo()
    {
        if (!_infoDialogVisible)
        {
            return;
        }

        _infoDialogVisible = false;
        _infoDialog!.Cancel();
        _infoDialog.Visible = false;
        PaintView.Dimmed = false;
        _shield.Visible = false;
        SixelCovers.Release(_infoDialog);
        CoverArt.Source.Want(_infoDialog, Array.Empty<CoverKey>());
        ReleaseSixels();
        _footer.SetNeedsDraw();
        _library.Albums.SetNeedsDraw();
        _recent.Albums.SetNeedsDraw();
        _random.Albums.SetNeedsDraw();
        _played.SetNeedsDraw();
        _search.List.SetNeedsDraw();
        _online.List.SetNeedsDraw();
        FocusPage();
        SetNeedsDraw();
    }

    /// <summary>Right click on an artist, genre or year: play or enqueue every track of its albums.</summary>
    private void OnGroupContext(IReadOnlyList<CatalogAlbum> albums, string name, System.Drawing.Point at)
    {
        if (_catalog.Current is not { } catalog)
        {
            return;
        }

        var tracks = albums.SelectMany(a => catalog.TracksOf(a.Id).Select(t => (Album: a, Track: t))).ToList();
        if (tracks.Count == 0)
        {
            Notice("The tracks are still loading.");
            return;
        }

        OpenMenu(
            [new MenuEntry("Play", () => _player.PlayTracks(tracks, true)), new MenuEntry("Enqueue", () => _player.PlayTracks(tracks, false))],
            at);
    }

    private void OpenMenu(IReadOnlyList<MenuEntry> entries, System.Drawing.Point at)
    {
        if (_menuVisible || _infoVisible || _helpVisible || _settingsVisible || _infoDialogVisible)
        {
            return;
        }

        _menuVisible = true;
        // A cover under the popup is drawn in cells (a sixel would be painted over the popup); the others stay sharp.
        var (menuW, menuH) = ContextMenu.SizeFor(entries);
        var (menuX, menuY) = ContextMenu.Place(at.X, at.Y, menuW, menuH, Viewport.Width, Viewport.Height);
        PaintView.SixelHole = new System.Drawing.Rectangle(menuX, menuY, menuW, menuH);
        ReleaseSixels();
        _shield.Visible = true;
        _menu.Open(entries, at.X, at.Y, Viewport.Width, Viewport.Height);
        SetNeedsDraw();
    }

    private void CloseMenu()
    {
        if (!_menuVisible)
        {
            return;
        }

        _menuVisible = false;
        _menu.Close();
        PaintView.SixelHole = null;
        _shield.Visible = false;
        ReleaseSixels();
        _footer.SetNeedsDraw();
        _library.Albums.SetNeedsDraw();
        _recent.Albums.SetNeedsDraw();
        _random.Albums.SetNeedsDraw();
        _played.SetNeedsDraw();
        _search.List.SetNeedsDraw();
        _online.List.SetNeedsDraw();
        SetNeedsDraw();
    }

    private void RunMenuEntry()
    {
        var entries = _menu.Entries;
        var chosen = _menu.Selected;
        CloseMenu();
        if (chosen >= 0 && chosen < entries.Count)
        {
            entries[chosen].Run();
        }
    }

    /// <summary>Takes every sixel off the screen and has the views draw again (as cells when a modal view is open, as sixels otherwise).</summary>
    private void ReleaseSixels()
    {
        SixelCovers.Release(_library.Albums);
        SixelCovers.Release(_search.List);
        SixelCovers.Release(_recent.Albums);
        SixelCovers.Release(_random.Albums);
        SixelCovers.Release(_played);
        SixelCovers.Release(_online.List);
        SixelCovers.Release(_footer);
        _library.Albums.ResetCovers();
        _recent.Albums.ResetCovers();
        _random.Albums.ResetCovers();
        _played.ResetCovers();
        _search.List.ResetCovers();
        _online.List.ResetCovers();
        _footer.ResetCovers();
    }

    private void PushQueue()
    {
        var queue = _player.Queue;
        var index = _player.QueueIndex;
        var next = index >= 0 && index + 1 < queue.Count ? queue[index + 1].Track : null;
        var name = next is null ? null : next.Number > 0 ? $"{next.Number}. {next.Title}" : next.Title;
        _info.SetQueue(queue.Select(e => e.Track.Duration).ToList(), index, name);
    }

    private void PushLyrics()
    {
        if (_lyrics is not null && _infoVisible)
        {
            _info.SetLyrics(_lyrics.State, _lyrics.Result, _lyrics.CanEnableOnline);
        }
    }

    private void CloseInfo()
    {
        if (!_infoVisible)
        {
            return;
        }

        _infoVisible = false;
        _info.Visible = false;
        PaintView.Dimmed = false;
        SixelCovers.Release(_info);
        CoverArt.Source.Want(_info, Array.Empty<CoverKey>());
        ReleaseSixels();
        _footer.SetNeedsDraw();
        _library.Albums.SetNeedsDraw();
        _recent.Albums.SetNeedsDraw();
        _random.Albums.SetNeedsDraw();
        _played.SetNeedsDraw();
        _search.List.SetNeedsDraw();
        _online.List.SetNeedsDraw();
        SetNeedsDraw();
    }

    private void ToggleHelp()
    {
        _helpVisible = !_helpVisible;
        _help.Visible = _helpVisible;
        if (_helpVisible)
        {
            _help.ScrollToTop();
            HidePages();
            _help.SetFocus();
        }
        else
        {
            RestorePages();
        }

        SetNeedsDraw();
    }

    /// <summary>Sixel images sit above any text, so the pages underneath must stop showing theirs while a page of text is open over them.</summary>
    private void HidePages()
    {
        foreach (var page in _pages)
        {
            page.Visible = false;
        }

        SixelCovers.Release(_library.Albums);
        SixelCovers.Release(_search.List);
        SixelCovers.Release(_recent.Albums);
        SixelCovers.Release(_random.Albums);
        SixelCovers.Release(_played);
        SixelCovers.Release(_online.List);
        CoverArt.Source.Want(_random.Albums, Array.Empty<CoverKey>());
        CoverArt.Source.Want(_played, Array.Empty<CoverKey>());
        CoverArt.Source.Want(_library.Albums, Array.Empty<CoverKey>());
        CoverArt.Source.Want(_search.List, Array.Empty<CoverKey>());
        CoverArt.Source.Want(_online.List, Array.Empty<CoverKey>());
        CoverArt.Source.Want(_recent.Albums, Array.Empty<CoverKey>());
        _refresher.SetVisible(Array.Empty<CatalogAlbum>());
    }

    private void RestorePages()
    {
        ShowTab(_currentTab);
        FocusPage();
        _library.Albums.ResetCovers();
        _library.Albums.SetNeedsDraw();
        _recent.Albums.ResetCovers();
        _recent.Albums.SetNeedsDraw();
        _random.Albums.SetNeedsDraw();
        _search.List.SetNeedsDraw();
        _online.List.SetNeedsDraw();
    }

    /// <summary>Opens or closes the settings page (F10 or the gear in the header).</summary>
    private void ToggleSettings()
    {
        if (_settings is null || _infoVisible || _menuVisible || _helpVisible || _infoDialogVisible)
        {
            return;
        }

        _settingsVisible = !_settingsVisible;
        _settings.Visible = _settingsVisible;
        if (_settingsVisible)
        {
            _settings.Reset();
            HidePages();
            _settings.SetFocus();
        }
        else
        {
            RestorePages();
        }

        SetNeedsDraw();
    }

    /// <summary>The full-screen view draws the waveform or spectrum the way the footer does: same choice, same styles.</summary>
    private void SyncVisualizer()
    {
        _info.ShowSpectrum = _footer.ShowSpectrum;
        _info.SpectrumStyle = _footer.SpectrumStyle;
        _info.WaveformStyle = _footer.WaveformStyle;
        _info.SetNeedsDraw();
    }

    /// <summary>A setting was changed (and saved): what can be applied now is.</summary>
    private void OnSettingsChanged(UserSettings settings)
    {
        CoverArt.Apply(settings.Ui.Covers);
        CoverArt.ApplyLayout(settings.Ui);
        CoverArt.PlayedLayout = settings.History.AlbumsView;
        Theme.Apply(settings.Ui.Theme);
        SetScheme(Theme.Dark);
        SetNeedsDraw();
        _footer.WaveformStyle = settings.Ui.Waveform.Style;
        _footer.SpectrumStyle = settings.Ui.Visualizer.Style;
        _footer.BeatPulse = settings.Ui.Visualizer.BeatPulse;
        if (_info.Feed is { } feed)
        {
            feed.BeatPulse = settings.Ui.Visualizer.BeatPulse;
        }

        _info.ShowVisualizer = settings.Ui.Visualizer.FullScreen;
        _info.GrayscaleOnPause = settings.Ui.Covers.FullScreenGrayOnPause;
        _info.ShowNextTrack = settings.Ui.NextTrackNotice;
        SyncVisualizer();
        _footer.ShowVersion = settings.Ui.ShowVersion;
        _library.Albums.LayoutChanged();
        _recent.Albums.LayoutChanged();
        _random.Albums.LayoutChanged();
        _played.LayoutChanged();
        RefreshPlayed();
        // The cover (and a sixel waveform) are the same images in new cells: take them off the screen so they are sent again.
        SixelCovers.Release(_footer);
        _footer.SetNeedsDraw();
    }

    /// <summary>True when the arrow keys belong to the grid of albums (it has the focus) and not to the seek shortcut.</summary>
    private bool GridArrows => CoverArt.Layout == AlbumLayout.Grid && (_library.Albums.HasFocus || _recent.Albums.HasFocus || _random.Albums.HasFocus);

    /// <summary>True when the arrow keys belong to the Played tab's grid of albums (in its list of tracks they still seek).</summary>
    private bool PlayedArrows => _played.HasFocus && _played.Current is PlayedView.Section.Week or PlayedView.Section.Month;

    private void LeaveSearch()
    {
        _header.Search.Text = "";
        _searchService.Query("");
        _tabs.Selected = _tabBeforeSearch;
        FocusPage();
    }

    private void FocusPage()
    {
        switch (_tabs.Selected)
        {
            case 0:
                _search.List.SetFocus();
                break;
            case 1:
                _library.Albums.SetFocus();
                break;
            case 2:
                _queue.Refresh();
                _queue.List.SetFocus();
                break;
            case 3:
                _recent.Albums.SetFocus();
                break;
            case 4:
                _genres.FocusFirst();
                break;
            case 5:
                _online.List.SetFocus();
                break;
            case 6:
                _played.SetFocus();
                break;
            case 7:
                _random.Albums.SetFocus();
                break;
        }
    }
}
