# cLiMS

[![ci](https://github.com/tanathos/cLiMS/actions/workflows/ci.yml/badge.svg)](https://github.com/tanathos/cLiMS/actions/workflows/ci.yml)

A full-screen terminal client for [Lyrion Music Server](https://lyrion.org) (LMS, formerly Logitech Media Server), built on .NET 10 and [Terminal.Gui](https://github.com/gui-cs/Terminal.Gui) v2.

Browse a large library, search it as you type, see real cover art in the terminal, and control a player (play, pause, seek, volume, queue), all from the keyboard or the mouse.

> **Status:** usable and developed against one real server (LMS 9.1.1 on a Raspberry Pi, about 20 000 tracks). Windows Terminal is the reference terminal. Planning notes and the development log are in [`docs/`](docs), starting with [`docs/sprint.md`](docs/sprint.md).

## Features
- **Library** by Album Artist, Composer, Genre or Year (albums and tracks with several artists name them all; each name is its own link, and a shared album is listed under each of its artists), with albums, genres in italic, track lists and covers. The left column is resizable, sortable and filterable.
- **Recently added:** a fourth tab with the albums the server added last, in the Library's layout (covers, track lists), newest first.
- **Online:** a sixth tab with the radios and apps the server has installed (Spotty, SpotOn, TIDAL, radio directories, anything under the server's Radio and Apps menus). Browse them level by level, search them, and play or queue what you find on your player. Lists of albums, tracks, playlists, artists or stations show a small cover on each line, with the artist (or what the plugin puts on its second line) above the title; the covers come through the server, scaled, and are kept in memory only. The server does the work, so logins and accounts are set up in the server's own plugin settings.
- **Genres explorer:** a fifth tab. Pick a genre and the next column lists the genres that share at least one track with it; pick again to narrow further (Rock, then Heavy Metal, then Thrash Metal). The artists of the tracks tagged with the whole chain are listed underneath, and a random queue of 25, 50 or 100 of those tracks can replace or join the queue. Needs a resync once: a track can carry several genres, which the sync now reads from the server genre by genre.
- **Instant search** on every keystroke over a local index (about 2 ms on 20 000 tracks). The server's own search fills in while the index is incomplete.
- **Info** in the album menu (right click on a cover): a dialog of three quarters of the window with a picture of the artist, what MusicBrainz knows about the artist (type, origin, years, genres, members, links) and about the album (type, date, label, catalogue number, track count, rating). It looks things up only when opened, and keeps the answers in `info.db` for 30 days. The biography of the artist and a description of the album are the introductions of their English Wikipedia articles (CC BY-SA, credited in the dialog; found through the Wikidata links of MusicBrainz, else by a strict search). `r` looks everything up again, Tab and Enter (or a click) open a link in the default browser. The sources are providers (`Clims.Info`): MusicBrainz and Wikipedia.
- **Played:** a seventh tab (`7`) from a play log of its own: the tracks of the last days, and the albums listened to (half of them or more) in the last week and the last month, with how many times, and a ranking of the most played genres with the genres played along with each. The albums are a grid of covers with title, artist and listen count; `Tab` switches the list, a double click or `Enter` opens an album in the Library, a right click offers Play / Enqueue. `F7` turns the albums into a mosaic of covers only, where an album listened to twice, or three times and more, gets a larger cover.
- **Grid layout** (`F7`) for the Library and Recently added tabs: a wall of covers, where a click opens the album's tracklist in a panel under its row, on a pixellated or tinted version of the cover. In the panel the artist and the year are links to the Library (the artist, and the year), and the ▶ next to the title plays the album; all three light up under the pointer.
- **Real covers** as Sixel images (with half-block, quadrant and braille fallbacks for other terminals), or in other styles: sextant, octant, Game Boy and C64 palettes, chunky pixel art.
- **Playback** on your LMS player: play/pause, seek, volume, next/previous, status kept in step through server events.
- **Queue** you can reorder, trim and clear, plus **named saved queues** kept on your PC.
- **Waveform** of the current track, decoded from the real file (FLAC, MP3, Ogg, WAV). Click it to change its look: block characters, braille, or a Sixel image. The style at start-up is `UI.Waveform.Style` in `settings.json` (`Blocks`, `Braille`, `Sixel`).
- **Live spectrum** of what the player is outputting right now, in place of the waveform (radio streams too), in six styles (Bars, Slim, Mirror, Braille, Heat and Chromagram). It needs a small helper, [vismux](https://github.com/PaulWebster/vismux), next to Squeezelite on the player: see [Live spectrum (vismux)](#live-spectrum-vismux). `F8` switches between waveform and spectrum, `F9` (or a click on it) changes the style. Without vismux, `F8` still shows a spectrum computed from the file, following the playhead.
- **MilkDrop visualizer:** `clims-milk`, a companion program, draws MilkDrop presets in a window to the music the player is outputting, with about 9,800 presets to download, search and save as favorites. It is powered by [projectM](https://github.com/projectM-visualizer/projectm): see [MilkDrop visualizer](#milkdrop-visualizer-clims-milk).
- **Beat flash:** with the live feed, the spectrum bars rest a little dimmer and flash to the full accent colour on the drum hits, the snare above all (off by default; Settings → UI → Visualizer → *Beat flash*).
- **Visualizer in full screen:** an option adds the same waveform or spectrum to the full-screen album view, above the progress bars and under the lyrics.
- **Grey cover on pause:** an option turns the cover of the full-screen view to shades of grey while the player is paused.
- **Lyrics** in the full-screen album view: synced lines follow the music (highlighted and kept in the middle), plain ones scroll. Found once, stored for good in `lyrics.db`, so a song is never searched twice. Online lookup (LRCLIB, optionally DarkLyrics and lyrics.ovh) is off until you turn it on. See [Lyrics](#lyrics).
- **First-run connect screen:** finds servers on your network, or takes an address by hand, with optional username and password. Password-protected servers are supported everywhere. See [Connecting to a server](#connecting-to-a-server).
- **Offline friendly:** every server gets its own saved index (`catalog-<server uuid>.db`), so browsing works while the server is away, and switching servers never mixes libraries.
- Read-only toward your library: nothing is synced, and no player state changes, without you asking.

## Screenshots
The Library, with covers, genres in italic, a resizable and filterable left column whose heading stays pinned while the albums scroll, and the player footer (cover, live spectrum or waveform, controls). An album by several artists names them all, and is listed under each of them. The search box shows a hint until you focus it, and the terminal title follows the player (`cLiMS ▶ - Track name`):

![Library](screenshots/library.png)

`F6` changes the left column: Album Artist, Composer, Genre or Year. Here the composers, when the files name them:

![Library by composer](screenshots/library-composer.png)

A right click on a cover or a track opens its menu. *Play similar…* and *Enqueue similar…* pick 25, 50 or 100 random tracks of the same genres, the closer in year the better:

![Album menu with Play similar](screenshots/play-similar.png)

The same tab as a grid of covers (`F7`): a wall of covers with title and artist, and a click or `Enter` on one opens its tracklist in a panel under its row:

![Library grid](screenshots/grid.png)

![Library grid with an album open](screenshots/grid-open.png)

The Recently added tab: the newest 50 albums on the server, newest first:

![Recently added](screenshots/recent.png)

The Random albums tab (`8`): 50 albums picked at random from the library, in the same list (or grid) as Recently added; press `8` again for 50 others:

![Random albums](screenshots/random.png)

The Genres explorer: Death Metal, then Thrash Metal, then Experimental, each column narrowing to the genres that share tracks with the choices so far. The artists of the tracks tagged with all three are listed underneath (click "74 tracks" to list the tracks instead), and a random queue can be started from them:

![Genres](screenshots/genres.png)

The Played tab: the tracks played in the last few days, from a play log of its own:

![Played tracks](screenshots/played.png)

The same tab for the albums listened to in the last week (and month), a grid of covers with how many times each was played; Enter or a double click opens one in the Library:

![Played albums](screenshots/played-albums.png)

`F7` turns that grid into a mosaic of covers only: the more an album was listened to, the larger its cover. The line at the bottom names the selected one:

![Mosaic of the played albums](screenshots/played-mosaic.png)

The Online tab, with the radios and apps of the server. Stations, albums, tracks and playlists show a small cover, and stations what they are playing:

![Online stations](screenshots/online.png)

The most played genres, ranked by plays from the play log. Enter (or a click on the arrow) opens a genre to show the genres played along with it, and how many of its plays carried both:

![Most played genres](screenshots/played-genres.png)

A double click (or `t`) on a genre or a pair lists its plays in the bottom half of the view:

![Plays of a genre](screenshots/played-genres-open.png)

Info, from the right-click menu of an album: the artist's photo, biography (Wikipedia), members and links, then the album's facts and description. Links open in the browser with a click, `r` looks everything up again:

![Artist info](screenshots/info.png)

![Album info](screenshots/info-album.png)

Click the cover in the player (or press `Ctrl+Enter` or `F12`) to see the playing album full screen: the cover on the left; on the right the artist, album and year, the track, its composers when the files name them (read by the sync: for an index made before, the app offers a resync), genre, length and format, the lyrics, and at the bottom a progress bar for the track and, when the queue has more than one track, one for the whole queue. The queue bar is cut into one stretch per track, as long as the track, with a gap between them; with too many tracks for gaps, the stretches touch and alternate between shades of the accent colour.

![Full-screen cover](screenshots/cover.png)

In the last 15 seconds of a track, the next one fades in after its name:

![Next track in the full-screen view](screenshots/cover-next.png)

Above the progress bars, under the lyrics, the full-screen view can show the waveform or the live spectrum (Settings → UI → Visualizer → *Visualizer in full screen*; here the Slim style). With *Full-screen grey on pause* on (Settings → UI → Covers), the cover turns grey while the player is paused (the footer and the lists keep their colours) and the spectrum follows the playhead instead of the live feed:

![Full-screen cover, paused](screenshots/cover-paused.png)

The first five spectrum styles in the footer, top to bottom: Bars, Slim, Mirror, Braille and Heat (the upper row in the warning colour). `F9` or a click on the spectrum goes to the next one, `F8` switches back to the waveform:

![Spectrum styles](screenshots/spectrum-styles.png)

The sixth style, Chromagram, shows which notes are playing: a bar of two cells for each note from C3 up, as many as the width allows (up to five octaves, C3 to B7), with the names above (the Cs carry their octave: C3, C4 …) and the clearly strongest note in the warning colour. In a window too narrow for 12 notes the octaves are folded into the 12 pitch classes instead. It is worked out from the samples of the player, so it needs the live feed (without it the footer says so):

![Chromagram spectrum style](screenshots/spectrum-chromagram.png)

`R` in that view looks for the lyrics at the next enabled provider: here the synced lyrics from LRCLIB were replaced by the plain ones from DarkLyrics (press it again to go back):

![Lyrics from another provider](screenshots/lyrics-provider.png)

Search results appear as you type, with the matched text highlighted:

![Search](screenshots/search.png)

The live queue (reorder, remove, clear, save under a name):

![Queue](screenshots/queue.png)

The first-run Connect screen: servers found on the network, plus a form for a specific address with optional login:

![Connect screen](screenshots/connect.png)

Themes (settings page, Theme tab): nine predefined themes, a swatch and hex value per colour, and a colour picker dialog (✎ or `p`) to fine tune one. Here the light Paper theme on the Library:

![Paper theme](screenshots/theme-paper.png)

And the dark Matrix theme, the green of falling code on black (here with the live spectrum):

![Matrix theme](screenshots/theme-matrix.png)

The Theme tab with the light Sunny theme: every colour of the theme is listed and can be changed, and your changes can be saved under a name:

![Theme settings](screenshots/theme-settings.png)

The colour picker, here on the dark Obsidian theme:

![Colour picker](screenshots/theme-picker.png)

The UI tab of the settings page: the settings are grouped under *Views*, *Covers* and *Visualizer* (↻ marks what needs a restart):

![UI settings](screenshots/settings-ui.png)

Names, addresses, paths and colours are typed in an input box:

![Input box of the settings](screenshots/settings-input.png)

The built-in key reference (`?`):

![Help](screenshots/help.png)

In a small window the layout adapts instead of cutting things off: the tabs show only their numbers, the player buttons only their icons (the volume bar stays), the search box in the header narrows, and the key legend at the bottom drops its descriptions:

![Small window](screenshots/small-window.png)

### MilkDrop visualizer
`clims-milk`, the companion program (`Alt+V` opens it), draws MilkDrop presets with [projectM](https://github.com/projectM-visualizer/projectm), driven by what the player is outputting. Cards name the track and the preset when they change:

![MilkDrop visualizer with the track and preset cards](screenshots/milk.png)

A few of the 9,800 presets it can download:

![Four MilkDrop presets](screenshots/milk-presets.png)

`L` searches all the presets while the picture goes on behind the list (`S` saves the playing one as a favorite, `K` lists the favorites):

![Preset list](screenshots/milk-list.png)

`M` makes it a small frameless window that stays above the others and docks in a corner, here over cLiMS:

![Mini window over cLiMS](screenshots/milk-mini.png)

All its keys and options are in [MilkDrop visualizer (clims-milk)](#milkdrop-visualizer-clims-milk).

## Requirements
- [.NET 10 SDK](https://dotnet.microsoft.com/download) to build from source, or a published build: the default download needs no .NET, the `-framework-dependent` one needs the [.NET 10 runtime](https://dotnet.microsoft.com/download/dotnet/10.0).
- A true-colour terminal. [Windows Terminal](https://aka.ms/terminal) 1.22 or later is the reference and gives Sixel covers. Minimum comfortable size is 100x30; below that the footer drops the cover and waveform but keeps the controls (the `?` help scrolls when it does not fit).
- A Lyrion Music Server reachable from your PC (web port 9000, command line port 9090).

## Quick start
```
git clone https://github.com/tanathos/cLiMS.git
cd cLiMS
dotnet run --project src/Clims.Tui
```
With no saved settings the app opens the **Connect** screen. Pick your server (or type its address) and press Enter. To skip the screen, or to script it:
```
dotnet run --project src/Clims.Tui -- --lms http://192.168.1.x:9000
```
No server at hand? `dotnet run --project src/Clims.Tui -- --demo` starts with built-in fake data.

### First sync
After connecting, the app asks `Library not synced yet (N tracks, M albums). Sync now?` on the line above the tabs, at the right. Answer `Y` (or click). A sync takes about 1.5 minutes on a Raspberry Pi; the Library tab is usable after the first ten seconds (artists and albums), and albums on screen fetch their own tracks meanwhile. The index is saved in `%LOCALAPPDATA%\cLiMS\catalog-<server uuid>.db` (safe to delete; it is only a cache), so later launches start in a few seconds.

If the server's last scan or counts change, the header shows `Server changed, resync pending` and you are asked once; `Later` asks again at the next launch.

## Connecting to a server
The Connect screen opens when there is no address from `--lms`, `CLIMS_LMS_URL` or `settings.json`. It also opens at any time with **`F2`** or the **`⇄ Server`** button at the top right (`Esc` there keeps the current server).

1. **Discovery.** The app broadcasts a read-only request on your local network (UDP port 3483, the same one Squeezebox players use) and lists each server that answers: name, address, version. Pick one with `↑` `↓` and `Enter`, or double click. A single server is pre-selected but never connected automatically.
2. **Specific address.** A form is always shown: *Address* (`host`, `host:port` or a URL; port 9000 by default), *Username* and *Password* (both optional).
3. **Check.** `Connect` runs a read-only check and says in plain words what happened: connected, wrong username or password, nothing answered, or the address is not an LMS. Nothing is saved until it works.
4. `Esc` starts demo mode (nothing is saved, so the next launch asks again). `Ctrl+Q` quits.

Notes:
- Broadcast does not cross routers, VLANs or VPNs, and some firewalls block the reply. When nothing answers, type the address.
- Windows Firewall may ask once when the app opens its UDP socket.
- **Passwords.** The login is sent with every request: JSON-RPC, covers, waveform downloads and both event streams. It is stored only as a Windows DPAPI-protected value in `settings.json` (never in plain text, never in the log); on other systems it is not stored. A login the server rejects shows `✕ Login required (F2)` and is not retried.
- For scripts: `--user <name>` (or `CLIMS_LMS_USER`) and `--password-file <file>` (first line; or `CLIMS_LMS_PASSWORD`). There is deliberately no `--password` flag, since it would stay in shell history and the process list.

## Options and files
| Option | Meaning |
|---|---|
| `--lms <url>` | Server to use (also `CLIMS_LMS_URL`, or the address remembered from the last run) |
| `--user <name>`, `--password-file <file>` | Login for a password-protected server |
| `--player <id>` | Player to control, usually its MAC address (default: the first connected hardware player; also `PlayerId` of the server in `settings.json`) |
| `--demo` | Built-in fake library and player, no server |
| `--driver windows\|dotnet\|ansi` | Force a Terminal.Gui driver |

Files, all in `%LOCALAPPDATA%\cLiMS` (or the folder named by the `CLIMS_DATA` environment variable): `settings.json` (`settings.v1.json` is the backup of an old-style file, see Settings), `catalog-<server uuid>.db` (one index per server), `covers-<server uuid>.db` (cover cache), `lyrics.db` (lyrics, one file for all servers), `info.db` (artist and album information found online, a cache for all servers, a refresh with `r` in the dialog replaces it), `queues.json` (saved queues), `clims.log` (crashes, server problems and a line for each track that starts, lyrics search and artist/album info search, with the providers asked and the result taken; cut to its newest half past 1 MB; nothing is ever printed to the console while the UI runs). `CLIMS_PERF=<file>` writes per-view paint timings on exit.

## Settings

Press **`F10`** (or **`Alt+S`**, or click the **☰** at the top right) for the settings page. It has a tab for each group: **Servers** (the servers you have connected to: `Enter` connects to one now, `u` makes it the one that opens at start, `e` renames it, `d` removes it after asking, `+ Add a server…` opens the connect screen; the server in use cannot be removed), **UI** (in three groups under headings: *Views*, the album layout and its grid panel and the version number; *Covers*, the cover style for the library lists, the footer and the full-screen cover, the library cover size, the grey cover on pause and the style used where Sixel is not possible; *Visualizer*, whether the waveform is shown and its style, the spectrum style, the beat flash, the visualizer in the full-screen view whether to use the live feed, and how `clims-milk` opens), **Lyrics** (of the server that opens at start), **Cache** and **Startup** (the first tab, and whether to connect at once). `Tab` goes to the next tab, `↑` `↓` select, `←` `→` or `Enter` change (names, addresses, paths and colours are typed in an input box, where `Enter` saves and `Esc` gives up), `Esc` closes. Every change is saved as soon as it is made; styles and sizes apply at once, and the rows marked **↻** take effect at the next start.

The page edits `settings.json` (in the data folder, indented, safe to edit by hand while cLiMS is not running). Every value is optional; this is the layout with the defaults:

```json
{
  "Version": 2,
  "Servers": [
    {
      "Name": "Home NAS",
      "Url": "http://192.168.1.20:9000/",
      "Uuid": "7c1f32ca-…",
      "Username": null,
      "ProtectedPassword": null,
      "PlayerId": null,
      "Lyrics": { "Enabled": true, "OnlineLookup": false, "Providers": [ "lrclib" ], "MissRetryDays": 1, "Files": { "PathMap": {}, "ShareUser": null, "SharePassword": null } }
    }
  ],
  "Startup": { "Server": "7c1f32ca-…", "View": "Library", "AutoConnect": true },
  "Cache": { "Covers": { "Enabled": true, "Normal": { "TtlDays": 30, "MaxEntries": 0 }, "Big": { "TtlDays": 30, "MaxEntries": 50 } } },
  "UI": {
    "Covers": {
      "Footer": { "Style": "Sixel" },
      "Library": { "Style": "Sixel", "Size": "Medium" },
      "FullScreen": { "Style": "Sixel" },
      "FullScreenGrayOnPause": false,
      "SixelFallback": "Quadrant"
    },
    "Waveform": { "Enabled": true, "Style": "Blocks" },
    "Visualizer": { "LiveFeed": true, "Host": "", "Port": 23483, "Style": "Bars", "FullScreen": false, "BeatPulse": false, "MilkWindow": "Normal", "MilkProgram": "" },
    "NextTrackNotice": true,
    "ShowVersion": true,
    "Theme": { "Name": "Default", "Colors": {}, "Saved": {} }
  }
}
```

- `Servers` is the list behind the switcher; `Startup.Server` is the UUID (or address) of the one that opens at start, `Startup.View` the first tab (`Library`, `Recent`, `Queue`, `Genres`, `Search`) and `AutoConnect: false` shows the connect screen at every start (an address given with `--lms` or `CLIMS_LMS_URL` still connects at once). The lyrics settings belong to each server.
- **Theme.** `UI.Theme.Name` is `Default`, `Obsidian`, `Midnight`, `Matrix`, `Nord`, `High contrast`, `Light`, `Paper` or `Sunny`; `UI.Theme.Colors` overrides single colours of it, by slot name, as `#RRGGBB`, e.g. `"Colors": { "Accent": "#FF8800", "Bg": "#000000" }`. The slots are `Bg`, `BgHeader`, `BgAlt`, `BgSelected`, `BgSelectedDim`, `Fg`, `FgDim`, `Accent`, `Good`, `Bad`, `Warn`, `HoverBg`, `HoverFg`, `Border`, `Faint`, `Marker` and `Thumb`. Unknown names and bad colours are ignored. The Theme tab of the settings page picks the theme and edits every colour (Enter on a colour, empty text restores the theme's; `p` or a click on the ✎ icon opens a colour picker dialog to fine tune it); changes show at once. *Save theme as…* keeps the theme and your colour changes under a name (`UI.Theme.Saved`: the name → `{ "Base": "Nord", "Colors": { "Accent": "#FF8800" } }`); saved themes are listed after the predefined ones in the picker, so you can try other themes and come back, and *Delete saved theme* removes the one in use.
- **History.** `History.TrackDays` (default 3) is how far back the Played tab lists tracks; the album lists always cover 7 and 30 days. `History.ListenPercent` (50, 75 or 100; default 50) is how much of an album must be played for it to count as listened to. The log itself is `history-<server uuid>.db` in the data folder: it is never trimmed, and deleting the other `.db` files (caches) does not touch it.
- **Played albums.** `History.AlbumsView` (History page of the settings, *Albums view*) is `Grid` (default) or `Mosaic` for the week and month lists of the Played tab; `F7` on that tab switches for the session. The mosaic shows covers only, the most listened first, in three sizes (1, 2, 3 or more listens in the period); the bottom line names the album under the pointer, else the selected one. A window too low for the largest size makes it smaller.
- **Album layout.** `UI.AlbumLayout` is `List` (default) or `Grid` for the Library and Recently added tabs; `F7` switches for the session. The grid shows the covers in rows with title and artist; a click on a cover (or `Enter`) opens a panel under its row with the cover, title and tracklist, and a click on the cover or the ✕ (or `Esc`) closes it. ▶ next to the title plays the album, a double click on a track plays it, right click gives the Play / Enqueue menu. `UI.GridBackground` is `Pixellated` (the cover enlarged and blocky behind the panel, held back so the text stays readable) or `Tint` (one colour of the cover). Both are on the UI page of the settings.
- Cover `Style` is `Sixel`, `HalfBlock`, `Quadrant`, `Braille`, `Sextant`, `Octant`, `GameBoy`, `C64`, `GameBoyQuadrant`, `C64Quadrant`, `Chunky` or `ChunkyScanlines`; `Size` (library and recently added lists only) is `Small` (16x8 cells), `Medium` (24x12) or `Large` (32x16). `SixelFallback` is the style used on terminals without Sixel, or for a cover that is partly out of view. `F3` and `F4` change them for the session only. Waveform `Style` is `Blocks`, `Braille` or `Sixel`; `Enabled: false` hides the waveform and downloads no waveform files. `UI.ShowVersion: false` hides the faint version number under the volume bar (also a switch on the UI page of the settings). `UI.NextTrackNotice` (default `true`) shows, in the last 15 seconds of a track, the next one after its name in the full-screen view, fading in; `false` turns it off.
- **Visualizer.** `UI.Visualizer.LiveFeed` (default `true`) looks for vismux on the player in use and shows its live spectrum; `false` never asks (a restart applies it). The server says where the player is; `Host` is only for networks where that address is not the real one, such as a player behind Docker or a VPN, and names it by hand. `Port` is the port of vismux (23483). `Style` is `Bars`, `Slim`, `Mirror`, `Braille`, `Heat` or `Chromagram` (`F9` changes it for the session). `FullScreen: true` adds the waveform or spectrum to the full-screen album view. `BeatPulse` (default `false`) makes the spectrum bars flash on the drum hits of the live feed. `MilkWindow` is how `Alt+V` opens the MilkDrop visualizer: `Normal`, `Mini` or `FullScreen`; `MilkProgram` is the path of `clims-milk` or its folder (empty: it is looked for). `UI.Covers.FullScreenGrayOnPause: true` draws the full-screen cover in grey while the player is paused.
- **Older files.** A `settings.json` from before version 0.9.2 (flat keys such as `LmsUrl`, `Waveform` and `CoverCache`) is converted at the first launch: the old file is kept as `settings.v1.json` (`settings.v1.1.json` and so on if that name is taken) and the converted settings are saved as `settings.json`. The backup is never touched again.
- A wrong value, such as a misspelt style name, makes the whole file unreadable: it is then kept as `settings.v1.json` and the defaults are used, so check the names after editing by hand.

### Cover cache

Covers are also kept on disk, in `covers-<server uuid>.db` next to the index (a separate file, so a resync never touches it and you can delete it alone). It is filled lazily: a cover is stored the first time a view shows it, and later launches read it from disk instead of asking the server. Each resolution has its own rules in `Cache.Covers` of `settings.json` (or the Cache tab of the settings page); every value is optional and the defaults are:

```json
"Cache": {
  "Covers": {
    "Enabled": true,
    "Normal": { "TtlDays": 30, "MaxEntries": 0 },
    "Medium": { "TtlDays": 30, "MaxEntries": 200 },
    "Big":    { "TtlDays": 30, "MaxEntries": 50 }
  }
}
```

`Normal` is the 300 px cover in lists and the player (about 27 KB each, roughly 54 MB for 2,000 albums); `Medium` is the 600 px picture of the large covers in the Played mosaic (only the newest 200 are kept); `Big` is the 900 px full-screen cover (about 144 KB each, so only the newest 50 are kept). A cover older than `TtlDays` is fetched again; `TtlDays` of 0 turns that resolution off; `MaxEntries` of 0 means no limit; `Enabled: false` turns the cache off (covers still load, from the server, into memory). A broken or locked cache file is ignored, never an error.

### Lyrics

In the full-screen album view (click the cover in the player) the lyrics of the playing track appear under the album details. Lyrics are kept for good in `lyrics.db` next to the other files (one file for every server; it is not a cache, so it is never expired or trimmed), and a stored lyric is shown at once, offline too. Missing ones are searched on the internet only when you allow it: press `L` in the album view once, or turn on *Search online* in the Lyrics tab of the settings page (`OnlineLookup` in the `Lyrics` node of the server in `settings.json`). The artist, album, title and length of the track are then sent to the providers, and nothing else. The `Lyrics` node of a server (every value optional; the defaults are):

```json
"Lyrics": {
  "Enabled": true,
  "OnlineLookup": false,
  "Providers": [ "lrclib" ],
  "MissRetryDays": 1,
  "Files": { "PathMap": {}, "ShareUser": null, "SharePassword": null }
}
```

`Providers` are asked in order and the first that has the song wins: `lrclib` ([LRCLIB](https://lrclib.net), free, no key, usually with timestamps, the most accurate), `darklyrics` ([DarkLyrics](http://www.darklyrics.com), a metal archive, plain text; one request fills the store for the whole album, and requests are spaced one second apart), `lyricsovh` ([lyrics.ovh](https://lyrics.ovh), plain text). A search that finds nothing is remembered for `MissRetryDays` days (0: search every time) so a missing song is not asked for again at every play; enabling another provider searches again at once, and a provider that cannot be reached leaves nothing behind. `Enabled: false` turns lyrics off.

Two local sources are tried before any provider, and they work with `OnlineLookup` off because nothing leaves your PC. **Embedded lyrics** (the lyrics in the file's own tags: ID3 USLT, Vorbis LYRICS, MP4) are asked from the server, one small question per track; text with timestamps comes out synced, and junk such as `XXX|` is ignored. **Files next to the track** (`song.lrc` with timestamps, or `song.txt`, named like the audio file; failing that, an `.lrc` in the album folder whose name contains the title) need `Files.PathMap`, which says where the server's music folder is as this PC sees it, for example `{ "/mnt/Music": "\\\\192.168.1.100\\Music" }` (backslashes doubled, as JSON needs) (the longest matching folder is used; the address of a share that cannot be reached is not remembered as "no lyrics"). A `.txt` that is not named like the track (`info.txt`, `Tracklist.txt`) is never taken for lyrics. If the share asks for a login and this PC has none for it, set `Files.ShareUser` (`user` or `NAS\\user`) and `Files.SharePassword` in the same node: at the next launch cLiMS encrypts the password (Windows only, readable only by your Windows user on this PC) into `Files.ProtectedSharePassword` and removes the plain text from the file. The folder map and the share login are edited in `settings.json`, not in the settings page. On Linux and macOS mount the share with the system and point `Files.PathMap` at the mount.

Keys in the album view: `Up` `Down` `PgUp` `PgDn` and the wheel scroll (synced lyrics follow the music again after 8 seconds), `[` `]` shift the timing of synced lyrics by half a second, `R` looks for another version: it skips the provider the current lyrics came from and asks the next enabled one (each press tries the next, round and round; the stored lyrics stay when no other has the track), `L` turns online lookup on.

## Live spectrum (vismux)

The live spectrum shows what the player is outputting right now, so it needs a small helper on the player: [vismux](https://github.com/PaulWebster/vismux) reads the buffer of Squeezelite's visualiser and forwards it over UDP. Nothing is needed on the LMS server, which has no peak or spectrum data of its own. This is the setup that was tested, a Raspberry Pi with piCorePlayer (Squeezelite `v2.0.0-1476-pCP`), vismux on the same Pi and cLiMS on a PC in the same network:

1. **Squeezelite with `-v`.** On piCorePlayer: Squeezelite settings, *Various input*, add `-v`, save and restart Squeezelite. Check that `ls /dev/shm/squeezelite-*` shows a file.
2. **vismux on the player.** Download the build for your CPU from [the vismux releases](https://github.com/PaulWebster/vismux/releases) into `/home/tc`: `armhf` for a 32-bit Pi 2, 3, 4 or Zero 2 (`uname -m` says `armv7l`), `aarch64` for a 64-bit system, `armv6` for the first Pi and the Zero. Unpack it, `chmod +x` the binary and check that `./vismux-armhf --version` runs.
3. **Start it with the player.** The command is `/home/tc/vismux-armhf --player --wait-for-shm` (`--mac` names the player if there are several). On piCorePlayer put it in the *User command* of the Tweaks page and run `pcp br` to save it, otherwise it is gone after a reboot.
4. **Network.** UDP port 23483 (the data) and 23484 (discovery) of the player must be reachable from the PC.
5. **cLiMS.** Nothing to set: it asks the server for the address of the player and finds vismux there when it starts. With a track playing, the footer goes from the waveform to the spectrum within a few seconds. If vismux starts later, it is found within a minute. Settings → UI → Visualizer → *Live feed* turns this off.

To check the stream without the interface, run `dotnet run --project tools/Clims.VismuxProbe -- <player address>` while something plays: it subscribes like cLiMS does, draws a level meter and ends with `RESULT: OK` when samples arrive, or says what is missing. `clims.log` has a `Visualizer:` line for what the live feed does (subscribing, receiving, errors).

What to expect: 32 bands from 40 Hz to 16 kHz, drawn about 30 times a second, scaled to the loudest recent band over a 40 dB range, so dense music looks flatter than sparse music. The samples are what Squeezelite hands to the sound card, so the picture can run ahead of what you hear by the size of the sound card's buffer; this was not measured. The code assumes interleaved stereo samples (the data rate matches that, and the channel order was not tested with a hard-panned track).

### MilkDrop visualizer (clims-milk)

> **Powered by [projectM](https://github.com/projectM-visualizer/projectm).** Everything you see moving in `clims-milk` is drawn by projectM, the open-source reimplementation of MilkDrop. A big thank you to its maintainers and contributors: without their work this visualizer would not exist. If you enjoy it, give [their repository](https://github.com/projectM-visualizer/projectm) a star.

`clims-milk` is a separate program that shows MilkDrop presets in a window, driven by the same live feed: the samples go to [projectM](https://github.com/projectM-visualizer/projectm), the open-source MilkDrop engine (LGPL 2.1), which draws them with OpenGL. It listens to the player cLiMS uses, so with the steps above done and cLiMS connected to your server once, there is nothing more to set. Pictures of it are under [Screenshots](#milkdrop-visualizer).

1. **Get it (Windows).** Download `clims-milk-vX.Y.Z-win-x64.zip` from the [Releases page](https://github.com/tanathos/cLiMS/releases), unpack the whole folder and run `clims-milk.exe`. Nothing else to install: .NET, projectM and its libraries are inside (their licences and sources are in [`THIRD-PARTY.md`](src/Clims.Milk/THIRD-PARTY.md)). At the first start it offers to download the presets, `Enter` accepts: the [Cream of the Crop](https://github.com/projectM-visualizer/presets-cream-of-the-crop) pack (about 9,800) and the [texture pack](https://github.com/projectM-visualizer/presets-milkdrop-texture-pack), 36 MB, about 140 MB on disk, in `milk\` of the data folder (`%LOCALAPPDATA%\cLiMS\milk`). Delete `milk\presets` to be asked again.
   **From source:** run `src/Clims.Milk/setup.ps1` once (it downloads the same projectM, prebuilt by MSYS2, at pinned versions with checked SHA-256), then `dotnet run --project src/Clims.Milk`. On Linux and macOS there is no download; install libprojectM 4 with the package manager and build from source. That was not tested.
   **From cLiMS:** `Alt+V` opens it, from anywhere in the app, and brings its window to the front when it is already open (on Linux and macOS it only says so). It looks next to `clims.exe` (the same folder, or a `clims-milk*` folder in it or beside it), then where `clims-milk` last ran from: running it once by hand is enough, wherever it was unpacked. Settings → UI → Visualizer has *MilkDrop window* (normal, mini or full screen) and *MilkDrop program* (its path, for anything else). It opens on the server and player cLiMS is using, and stays open when cLiMS quits. It needs a screen, so it does not open over SSH.
2. **Options:** `--lms <url>` and `--player <id>` (another LMS server or player), `--host` and `--port` (where vismux is, when the server does not know the real address), `--seconds` (per preset, default 30), `--ordered` (by name instead of shuffled), `--fullscreen`, `--mini` (start as the mini window), `--presets <folder>`, `--version`, `--help`.
3. **Keys:** `L` opens the preset list, `S` saves the playing preset as a favorite (again: removes it), `K` opens the list of the favorites, `N` or `→` next preset, `P` or `←` previous, `Space` holds the preset (or lets it go), `R` goes back to the carousel (no hold, and the next preset at once, random unless `--ordered`), `M` the mini window, `F` or `F11` full screen, `I` shows the track and preset cards again, `C` saves a screenshot to `milk\shots`, `Esc` quits. The title bar names the preset and says when the player is paused or not reachable.
4. **Track and preset cards:** when a track starts, a card fades in at the bottom left for 8 seconds: its cover, the artist (in blue), the title in bold and the album with its year (for a radio stream, the station). When the preset changes, its name shows the same way at the bottom right. There is no box: a shade from the corner and a shadow under the text keep them readable over any preset. The track comes from LMS: the server cLiMS opens at start (or `--lms <url>`), with its saved login, asked once a second about the player vismux names when it accepts the subscription, so the card always belongs to the sound on screen. Covers come from the server at 300 px and are kept in memory only.
5. **Preset list (`L`):** a panel over the dimmed picture with every preset by name (numbers in order: *Mashup (14)* before *Mashup (107)*) and its folder. Type to search: every word must appear in the name or the folder, in any order, so `glow mirror` finds the Glowsticks Mirror presets. `↑` `↓` `PgUp` `PgDn` move, `Enter` or a double click plays the preset and closes the list, a single click plays it and keeps the list open to try others, `Esc` closes it. A preset picked from the list is held (the title says *held*) until `R` or `Space`. The playing preset is shown in blue, and favorites carry a heart; the picture keeps moving behind.
6. **Favorites (`S`, `K`):** the card at the bottom right confirms each save and removal, and marks a favorite with a heart whenever it comes up. `K` opens the same list with the favorites only: search, keys and hold work as in the full one. They are kept in `milk\favorites.txt`, one path per line, apart from the presets, so a new download of the pack leaves them alone.
7. **Mini window (`M`):** picture-in-picture: the window shrinks to a fifth of the screen's width, loses its frame, stays above the other windows and goes to the bottom right corner. Drag the picture to move it (it snaps to corners and edges, on any monitor) and turn the wheel over it to resize it, from 240 pixels wide up to half the screen. `M` again brings the window back as it was, and the next `M` finds the mini window where you left it, also after a restart (the place is kept in `milk\mini.txt`). `--mini` starts that way; while there are no presets yet, it starts as the normal window to offer the download. The other keys work in it too, after a click on it; `L`, `K` and `F` go back to the normal window first, because they need the room. On Linux under Wayland, programs may not place their own windows, so docking will not work there.

Measured on a Radeon RX 6750 XT at 1280x720: 60 frames a second, projectM taking 1–3 ms of each. A change of preset compiles its shaders and freezes the picture for 0.1–0.2 s; the sudden "hard cuts" on loud beats are turned off for that reason, so presets change only every `--seconds`, blending over 3 s. A few presets print shader errors and run without that effect; one that does not load at all is skipped.

## Header status
`○ Not synced` · `◐ Sync in progress, live search only · artists ✓ albums ✓ tracks 42%` · `● Synced (2 h ago)` · `◔ Server changed, resync pending` · `✕ Offline (using local index)` · `✕ Login required (F2)` · `◇ Demo data (no server)`. Click it, or press `F5`, to resync or cancel a running sync.

## Keys and mouse
Press `?` in the app for the same list.

| Key | Action |
|---|---|
| `/` | Focus the search box (typing switches to the Search tab and searches at once; `Esc` clears and returns to the previous tab, `Enter`/`Down` jumps to results) |
| `1` `2` `3` `4` `5` `6` `7` `8` | Search / Library / Queue / Recently added / Genres / Online / Played / Random albums tab (click the tab strip too; `4` on the tab again asks the server for the newest albums; `8` on the tab again picks 50 other random albums) |
| `Tab` | Move focus between panes |
| letters | Type-ahead in the left list (artist, genre or year) |
| `F7` | Library and Recently added: switch between the list and the grid of covers. In the grid the arrows move over the covers, `Enter` opens or closes the tracklist panel, `a` / `n` add / play next the whole album; with a panel open the arrows move over its tracks, `Enter` plays one, `Esc` closes it |
| `F6` | Switch the left list: Album Artist / Composer / Genre / Year (or click the ≡ icon in its header); click the ▾/▴ arrow to sort ascending/descending; drag the divider to resize the column (22 characters to half the screen); the ⌕ next to "All ..." (or `Ctrl+F`) turns that row into a filter field, `x` or `Esc` closes it |
| `Enter` or double click | Play the selected track, album or search result: replaces the queue and restarts the stream. A double click on the cover of an album in the list layout plays that album from its first track (not gapless). A single click only selects |
| Right click | On an album cover (whole album), a track, or an artist, genre or year of the Library's left list (all their albums): menu with Play and Enqueue (arrows, `Enter` and `Esc` work in it too). On an album cover, a track or such a search result also *Play similar…* and *Enqueue similar…*: 25, 50 or 100 random tracks of the same genres, the closer in year the better, which replace the queue and start playing (without asking), or are added to its end |
| `a` / `n` | Add the highlighted track to the end of the queue / play it next (gapless); `A` / `N` do the same for the whole album |
| Played tab | `Tab` / `Shift+Tab` switch between tracks, albums of the last week and of the last month, and the most played genres (`Enter` / `Space` / click on the arrow: the genres played along; double click or `t`: the plays of the genre, `Esc` closes them); the arrows move; `Enter` or a double click opens an album in the Library (a track: plays it); right click: Play / Enqueue / Play similar / Enqueue similar; `F7`: albums as a grid or a mosaic |
| Recently added tab | The Library's album list (same keys: `Enter` plays, `a` / `n` and `A` / `N` queue) with only the newest 50 albums, newest first |
| Genres tab | `Up` `Down` pick a genre, `Enter` or `Right` go to the next column of genres that share a track with it, `Left` or `Backspace` back, `Ctrl+F` filter the active column, `Esc` clear; `Alt+R` random queue that replaces the queue (asks first), `Alt+Q` random queue appended, `[` `]` queue size 25 / 50 / 100 |
| Online tab | `Enter` open a radio, app, folder or search box, or play what is playable (replaces the queue); `o` open something that is also playable, `a` add it, `n` play it next; in a list of tracks (a playlist, Liked Songs…) `A` adds all of them to the queue, `Alt+A` replaces the queue with them and starts playing (click *shuffle* in the footer first for a random order); `Esc` or `Backspace` up one level, `r` ask the server again |
| Queue tab | `Enter` play that entry, `x` or `Delete` remove, `X` remove everything after the selected entry, `Shift+Up/Down` move, `c` clear (asks), `s` save under a name, `o` saved queues (`Enter` replace after asking, `a` append, `x` delete, `Esc` back) |
| `Space` | Play / pause |
| `Left` `Right` | Seek -10 s / +10 s |
| `Alt+n` `Alt+p` (or `Alt+→` `Alt+←`) | Next / previous track (work everywhere, also while typing) |
| `+` `-` | Volume |
| `F2` | Connect screen: another server, or a login |
| `F10` or `Alt+S` | Settings page (or click the ☰ at the top right); `Esc` closes it |
| `F5` | Resync the library, or cancel a running sync |
| `F3` | Cycle the cover style of the lists (of the full-screen cover while it is open): Sixel (default, real pixels), half-block, quadrant, braille, sextant, octant, Game Boy, C64 (octant blocks), Game Boy and C64 (quadrant blocks), chunky, chunky with scanlines. For this session; the defaults are in `UI.Covers` of `settings.json` |
| `F8` | Footer (and the full-screen view, when it shows it): waveform or spectrum. For this session |
| `F9` | Next spectrum style: Bars, Slim, Mirror, Braille, Heat, Chromagram (and switches to the spectrum if the waveform was showing). A click on the spectrum does the same |
| `Alt+V` | Open the [MilkDrop visualizer](#milkdrop-visualizer-clims-milk) (`clims-milk`, a separate download), or bring its window to the front (works everywhere, also while typing) |
| `F4` | Cycle the list cover size: 24x12 cells (`Medium`, default), 32x16 (`Large`), 16x8 (`Small`). In the full-screen view it cycles the size of that cover: full height, 75%, 50% |
| `Y` / `L` / `N` / `Enter` / `Esc` | Answer a question shown above the tabs, at the right (`Enter` = first answer, `Esc` = last) |
| `?` | Key reference |
| `Ctrl+Q` | Quit (`Esc` never quits; it only closes or goes back) |

The mouse wheel scrolls the pane under the pointer. Lists show a scrollbar on their right edge; click it to jump. In the footer, click the progress bar to seek (pointing ahead of the playhead previews the jump), the track length to switch to the time left, the buttons to control playback, the volume bar to set it; click the artist or album of the playing track to jump to it in the Library.

## Build, test, publish
```
dotnet build          # warnings are errors
dotnet test
```
`dotnet test` runs fast tests only (fake servers, loopback sockets). Opt-in tests that read from a real server are skipped unless you set `CLIMS_LMS_URL`:
```
$env:CLIMS_LMS_URL = "http://host:9000/"      # read-only integration tests; a full sync takes about 1.5 minutes
$env:CLIMS_CATALOG_DB = "<path to catalog-*.db>"   # times the local search on your saved index, no server needed
```
Prebuilt single-file builds are on the [Releases page](https://github.com/tanathos/cLiMS/releases), in two flavours per platform: the default one is self-contained (about 45 MB, no .NET needed), the `-framework-dependent` one is smaller (about 26 MB) but needs the .NET 10 runtime installed.

Self-contained single-file build (about 45 MB, no .NET needed on the target):
```
dotnet publish src/Clims.Tui -c Release -r win-x64 --self-contained -p:EnableCompressionInSingleFile=true -p:PublishSingleFile=true -p:IncludeNativeLibrariesForSelfExtract=true
```
Framework-dependent single-file build (about 26 MB, needs the .NET 10 runtime; compression is not available here):
```
dotnet publish src/Clims.Tui -c Release -r win-x64 --no-self-contained -p:PublishSingleFile=true -p:IncludeNativeLibrariesForSelfExtract=true
```
[`.github/workflows/ci.yml`](.github/workflows/ci.yml) builds and tests on Windows and Ubuntu and publishes the Windows build as an artifact.

## Project layout
| Path | What it is |
|---|---|
| `src/Clims.Lms` | UI-free LMS client library: JSON-RPC, typed models, events, server discovery and connection check ([README](src/Clims.Lms/README.md)) |
| `src/Clims.Catalog` | UI-free local catalogue: in-memory model, SQLite store, sync service and state machine ([README](src/Clims.Catalog/README.md)) |
| `src/Clims.Visualizer` | UI-free live spectrum: subscribes to the vismux UDP stream of the player and turns the samples into bands |
| `src/Clims.Milk` | `clims-milk`, the MilkDrop visualizer: projectM through its C API in a Silk.NET (OpenGL) window, fed by `Clims.Visualizer`; `setup.ps1` installs projectM on Windows and adds it to the release |
| `tools/Clims.VismuxProbe` | Command-line probe: `dotnet run --project tools/Clims.VismuxProbe -- <player-ip>` shows whether the vismux stream arrives |
| `src/Clims.Waveform` | UI-free waveform peaks of a track: download, decode, cache ([README](src/Clims.Waveform/README.md)) |
| `src/Clims.Info` | UI-free artist and album information: a provider interface, the MusicBrainz and Wikipedia providers (with Wikidata for pictures), a SQLite cache and the service that ties them together |
| `src/Clims.Lyrics` | UI-free lyrics: LRC parser, permanent SQLite store, LRCLIB / DarkLyrics / lyrics.ovh providers and the service that ties them together |
| `src/Clims.Tui` | The app: `Data/` (player, fake player, demo catalogue, saved queues), `Ui/` (owner-drawn views, connect screen, cover pipeline), `Session` (everything tied to one server), `SecretStore` |
| `tests/` | One test project per library, plus `Clims.Tui.Tests` for logic that needs no terminal |
| `docs/` | Research notes, design and the [sprint plan and log](docs/sprint.md) |

## Roadmap
Done so far (details in [`docs/sprint.md`](docs/sprint.md)):

| Step | Content | State |
|---|---|---|
| 1 | TUI skeleton | Done |
| 2 | LMS client library | Done |
| 3 | Local catalogue, Library tab on a real library, covers, sync status | Done |
| 4 | Ranked search over the local index | Done |
| 5 | Real playback, queue, saved queues, waveform, help, log, packaging, CI | Done. Not verified: audio-level gaplessness (needs a listening test) and the controls against a real player (checked with fakes only) |
| 6 | First run: server discovery, connect screen with address form, password-protected servers, per-server index, `F2` / `⇄ Server` | Done. Auth is tested against fakes only (no password-protected server was available) |
| 7 | Recently added tab (key `4`) from LMS `albums sort:new` | Done |
| 0.7.0 | First tagged release: MIT license, changelog, release workflow for Windows, Linux and macOS | Done |
| 0.8.0 | Full-screen album view, album context menu, sort label, queue position in the player | Done |
| 0.9.0 | Genres explorer (tab `5`) with random queues, cover cache on disk, compressed and framework-dependent builds, mouse and resize fixes | Done |

Deferred: player selector, key binding configuration, remembering several servers at once.

## Releases
Versions follow [Semantic Versioning](https://semver.org/) (`0.y.z` until 1.0: minor versions may change behaviour). Each release is a git tag `vX.Y.Z` with a GitHub Release holding single-file builds for `win-x64`, `linux-x64` and `osx-arm64` (zip or tar.gz, plus `SHA256SUMS`), each as a self-contained build and a smaller `-framework-dependent` one that needs the .NET 10 runtime, and `clims-milk` for `win-x64` as a zip of its own. Changes are listed in [`CHANGELOG.md`](CHANGELOG.md). Download from the [Releases page](https://github.com/tanathos/cLiMS/releases); `Clims.Tui --version` prints the version. The builds are not code-signed, so Windows SmartScreen warns on first run, and only Windows Terminal has been tested.

To cut a release:
1. Set `<Version>` in [`Directory.Build.props`](Directory.Build.props) (the only place the version lives) and move the "Unreleased" notes in `CHANGELOG.md` under a new `## [X.Y.Z] - date` heading.
2. Commit, then `git tag -a vX.Y.Z -m "cLiMS X.Y.Z"` and `git push origin vX.Y.Z`.
3. [`.github/workflows/release.yml`](.github/workflows/release.yml) checks that the tag matches the version, builds and tests, publishes the three builds and `clims-milk`, and creates the Release with the changelog section as its notes. A tag with a dash (`v0.8.0-rc.1`) becomes a pre-release.

## Thanks
- **[projectM](https://github.com/projectM-visualizer/projectm)**, the engine behind `clims-milk`: thank you to everyone who has built it and keeps it alive, and for sharing it as a library other programs can use. Thank you also for the [Cream of the Crop](https://github.com/projectM-visualizer/presets-cream-of-the-crop) presets and the [texture pack](https://github.com/projectM-visualizer/presets-milkdrop-texture-pack), which `clims-milk` downloads from their repositories.
- **Ryan Geiss**, who created the original MilkDrop for Winamp, and the authors of the thousands of presets.

`clims-milk` is an independent program, not made or endorsed by the projectM project.

## License
[MIT](LICENSE), copyright (c) 2026 Eros Fratini. projectM is a separate library under the LGPL 2.1; it and the other software shipped with `clims-milk` are listed in [`THIRD-PARTY.md`](src/Clims.Milk/THIRD-PARTY.md).

## Coding standards
- **One type per file.** Every top-level class, record, struct, enum and interface lives in its own file, named after the type (`CoverKey` is in `CoverKey.cs`). This applies to `src` and `tests`: test helpers and fakes get their own files too. Nested types stay inside their parent.
- Warnings are errors.

## Notes for contributors
- Terminal.Gui is pinned to 2.5.0. The API is large and moves; check `Terminal.Gui.xml` in the NuGet cache instead of memory.
- A plain `View` container needs `CanFocus = true` or its children can never take focus.
- `View` already has `Activated`, `Frame`, `Title` and `Result`; do not reuse those names for your own members (the compiler warns, and warnings are errors).
- Inside `Clims.Tui` use the alias `MusicCatalog` for `Clims.Catalog.Catalog`: the plain name resolves to the namespace.
- Never slice display strings by index: an emoji cut in half crashes Terminal.Gui. Use `PaintView.Put` / `Clip`.
- Scroll panes: reveal the selection only when it changes (not every frame) or the wheel gets undone; reserve the last column for `PaintScrollbar`.
- Covers: views ask `CoverArt.Source` and draw a placeholder until the image arrives. Sixel cannot be clipped (only fully visible covers use it) and is erased by any text written over it; views whose cover never moves (the footer) must not repaint under it, and hidden views must release theirs (`SixelCovers.Release(this)`).
- A text field must keep the global shortcuts out of the way while typing (see the queue name bar, the Library filter and the connect screen).
- LMS quirks that bit us: `titles` with the genre tag only works with an explicit `sort:albumtrack`; `artists` includes track-only people; ids can change after a rescan.
- Anything that cancels work by "no longer wanted" needs a re-check after acquiring the slot: a freed slot can start the request that was just cancelled.
- Never log credentials: not the password, the `Authorization` header or the CLI `login` line.
- SkiaSharp ships natives for Windows and macOS only: Linux needs `SkiaSharp.NativeAssets.Linux.NoDependencies` (same version, kept in step with `SkiaSharp`).
- Warnings are errors.
