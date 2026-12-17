# Changelog
All notable changes are listed here. The format follows [Keep a Changelog](https://keepachangelog.com/en/1.1.0/) and the project uses [Semantic Versioning](https://semver.org/). Below 1.0.0, minor versions may change behaviour.

## [Unreleased]

## [0.9.6] - 2026-12-17

> **Thank you, projectM!** The new MilkDrop visualizer is powered by [projectM](https://github.com/projectM-visualizer/projectm), the open-source reimplementation of MilkDrop. A big thank you to its maintainers and contributors, who made it possible: visit [their repository](https://github.com/projectM-visualizer/projectm) and give it a star.

### Added

- **MilkDrop visualizer (`clims-milk`, new program):** MilkDrop presets in a window, driven live by the player through vismux, drawn by [projectM](https://github.com/projectM-visualizer/projectm) (the open-source MilkDrop engine, through its C API). It listens to the player cLiMS uses. For Windows it is a download of its own, `clims-milk-v0.9.6-win-x64.zip`, with projectM inside: unpack it and run `clims-milk.exe`. At the first start it offers to download about 9,800 presets (36 MB) into `%LOCALAPPDATA%\cLiMS\milk`. Keys: next and previous preset, hold, full screen, screenshot, and `L` for a searchable list of every preset over the dimmed picture (type words of the name or folder; Enter plays, a click tries one and keeps the list open). A preset picked there is held; `R` goes back to the random carousel. `S` saves the playing preset as a favorite (or removes it) and `K` opens the list of the favorites. When a track starts, a card fades in at the bottom left for 8 seconds with its cover, artist, title and album with year (asked from LMS for the player vismux names); the preset name shows the same way at the bottom right, and `I` shows both again. `M` turns the window into a small frameless one that stays on top, picture-in-picture style: drag it to a corner or an edge (it snaps), resize it with the wheel, `M` to go back. Its place is remembered, and `--mini` starts with it. See *MilkDrop visualizer* in the README.
- **`Alt+V` opens the MilkDrop visualizer** from anywhere in cLiMS, or brings its window to the front. `clims-milk` is found next to cLiMS or where it last ran from, and opens on the server and player in use. Settings → UI → Visualizer: *MilkDrop window* (`UI.Visualizer.MilkWindow`: `Normal`, `Mini` or `FullScreen`) and *MilkDrop program* (`UI.Visualizer.MilkProgram`, its path).
- **Live feed for other programs:** `VismuxClient.SamplesReceived` hands out the raw samples of each datagram, for visualizers that do their own analysis.
- **Composers:** the full-screen view shows the composers of the playing track, under its name, when the files name any. The sync now reads them and keeps them in the index. An index made before has none until it is synced again (`F5`).
- **Covers in the Online tab:** lists of albums, tracks, playlists, artists or stations of a plugin (SpotOn, Spotty, TIDAL, radio directories…) show a small cover on each line, with the second line the plugin gives (an album's artist, a track's artist and album, a playlist's owner) above the title, and an album's year after its title. Covers are fetched through the server's image proxy at 100 px and kept in memory only, never on disk; menus keep one line per item. The second line costs one more request per page, sent only for pages with something playable.
- **Next track in the full-screen view:** in the last 15 seconds of a track, the next one in the queue (number and title) appears after its name, behind an arrow, fading in from 10 % of the text colour to full, one step a second. On by default; Settings → UI → Views → *Next track in full screen* (`UI.NextTrackNotice`) turns it off.
- **Library by Composer:** a fourth choice for the Library's left column (`F6`, after Album Artist): every composer with the albums that have at least one of their tracks, by artist then year.
- **Play similar and Enqueue similar:** the right-click menu of an album cover, a track, or an album or track search result has *Play similar…*, which replaces the queue with 25, 50 or 100 random tracks like it and starts playing, and *Enqueue similar…*, which appends them. Genres decide first (all of the selection's, then half, then any), the year within that; the selection is left out (when appending, so are the tracks already queued), and an album gives at most two tracks and an artist four while there are others to choose from.
- **Mosaic of played albums:** `F7` on the Played tab (or Settings → History → *Albums view*, `History.AlbumsView`) shows the albums of the last week and month as covers only, the most listened first, larger for two listens and larger again for three or more. With Sixel covers the two larger sizes are fetched at 600 px, cached under their own rules (`Cache.Covers.Medium`).

### Changed

- **Several artists:** an album or track with more than one artist now shows all of them (*Bell Witch, Aerial Ruin*) instead of only the first: album lists and covers, the player, the full-screen view, queue, search and the Played tab. Searching for any of them in the synced library finds it. The Album Artist list of the Library lists a shared album under each of its artists, each name in the player and the album lists is a link of its own, and *Info* looks up every album artist (up to four). A saved library made before is offered a resync when the app starts.
- **Track numbers** in the album lists (Library, Recently added and Random albums, list and grid) are drawn at half strength, so the titles stand out.
- **Live feed without an address:** the live spectrum finds the player by itself, at the address the server knows, so *Live feed: player address* is gone from the settings; *Live feed* (`UI.Visualizer.LiveFeed`, on by default) turns it off. The footer starts on the waveform and goes to the spectrum once vismux answers; without vismux nothing changes. An address already in `UI.Visualizer.Host` keeps working, for networks where the server does not know the real one.
- **Settings, typed values** (names, addresses, paths, colours) open an input box, with a cursor, selection and paste, instead of being typed into the row. A long value no longer pushes the description aside: it is cut to its column.
- **Key legends:** every legend (footer, tabs, settings, dialogs, full-screen view, connect screen and the `?` help) draws its keys in the accent colour and what they do dimmed.
- **Footer key legend:** keys and descriptions are drawn in two shades, `F5` and `F6` are left out (both stay in the `?` help), and `?` comes last, with the label *help*.
- **Full-screen view key:** `Ctrl+Enter` or `F12` opens the full-screen album view, instead of `Ctrl+F`, which now belongs to the filters. `F12` is for terminals that send `Ctrl+Enter` as a plain `Enter`.
- **Format in the full-screen view:** a disc (`◉`) marks lossless files (FLAC, WAV, ALAC…) and a note (`♪`) lossy ones (MP3, AAC, OGG…), instead of a filled or hollow diamond.
- New README screenshots: the MilkDrop visualizer (cards, presets, list, mini window), the Library by composer, *Play similar*, the mosaic of played albums, the Online covers, the next track in full screen and the settings' input box. Library, search, UI settings and help are new pictures too.

### Fixed

- **Colour picker:** `Esc` closes it without changing the colour, as it was meant to; it did nothing.
- **Terminal title:** it goes back to the playing track after a dialog of the settings is closed; it kept the name of the dialog.
- **Help (`?`):** `F6` names the Composer view too, and the keys of the tabs and of next / previous track no longer run into their descriptions.
- **Numeric keypad:** its `Enter` works like the main `Enter` everywhere, and its digits and `+` `-` `*` `/` `.` type and act like the main keys (volume, search fields). Terminals that speak the kitty keyboard protocol report the keypad keys apart, and the app ignored them.
- **`Ctrl+F` in the Library and Genres tabs** opens the filter of the left column or of the active genre column again, as documented; it used to open the full-screen view instead.
- **Played → Genres, plays of a genre:** the mouse wheel scrolls the list of plays as soon as the pointer is over it, and as far as the list goes; it used to stay stuck on the selected play, so nothing scrolled until a play was clicked, and then only while that play stayed in sight.

## [0.9.5] - 2026-11-24

### Added

- **Live spectrum.** With [vismux](https://github.com/PaulWebster/vismux) running next to Squeezelite (started with `-v`) on the player, the footer draws the spectrum of what the player is outputting right now instead of the waveform, radio streams included. Set the player's address under Settings → UI → Visualizer → *Live feed: player address* (`UI.Visualizer.Host`, optionally `Port`) and restart; without an address nothing changes. Setup steps are in the new README section *Live spectrum (vismux)*. New library `Clims.Visualizer` (the vismux UDP protocol, the sample ring, a 32-band analyzer) and `tools/Clims.VismuxProbe`, a command-line probe that shows whether the stream arrives.
- **Spectrum styles:** Bars, Slim, Mirror, Braille, Heat and Chromagram. `F9`, or a click on the spectrum, goes to the next one; the style at start-up is Settings → UI → Visualizer → *Spectrum style* (`UI.Visualizer.Style`).
- **Chromagram** spectrum style: which notes are playing, a bar of two cells for each from C3 up, as many as the width allows (up to five octaves, C3 to B7). The names are above the bars (the Cs carry their octave) and the clearly strongest note is drawn in the warning colour; in a window too narrow for 12 notes the octaves are folded into the 12 pitch classes. It is worked out from the samples of the player (an 8192-point FFT, its spectral peaks placed on the nearest note), so it needs the live feed; without one the footer says so. New `Chromagram` in `Clims.Visualizer`, new `IVisualSource.TakeChroma`, new screenshot `spectrum-chromagram.png`.
- **Beat flash** (Settings → UI → Visualizer, `UI.Visualizer.BeatPulse`, off by default): with the live feed, the drum hits (the snare above all) are found in the samples (a sudden rise of the bands from 1.5 to 11 kHz, every 12 ms) and the spectrum bars rest dimmer and flash to the full accent colour on each, in the footer and in the full-screen strip. The spectrum computed from the file does not flash. New `OnsetDetector`.
- **`F8`** switches the footer between the waveform and the spectrum. Without a live feed the spectrum is the one computed from the file, following the playhead, so `F8` works without vismux too. The spectrum is repainted about 30 times a second while it moves.
- **Visualizer in full screen** (Settings → UI → Visualizer, `UI.Visualizer.FullScreen`, off by default): the full-screen album view also shows the waveform or spectrum, above the progress bars and under the lyrics. It follows the footer's choice (`F8`, `F9`), and a click on it changes the style. It is left out when the window is too small to leave the lyrics three rows.
- **Grey cover on pause** (Settings → UI → Covers → *Full-screen grey on pause*, `UI.Covers.FullScreenGrayOnPause`, off by default): the cover of the full-screen view turns to shades of grey while the player is paused or stopped, and back to colour when it plays.
- **Matrix theme:** a new predefined theme, the green of falling code on black: phosphor green (`#00FF41`) for accents, a paler green for text, deep green for selections and frames. It is listed after Midnight in the theme picker (`UI.Theme.Name: "Matrix"`); every colour can be changed and saved like those of the other themes.
- New README screenshots: the full-screen view with the spectrum, the same view paused with the grey cover, the five spectrum styles, and the grouped UI settings.

- **Grid panel links:** in the open panel of the grid layout the artist and the year under the title are links, underlined like those of the list layout: the artist opens the Library on that artist, the year the Library's Year view on that year. They, and the ▶ that plays the album, change colour under the pointer.
- **Double click on a cover plays the album:** in the list layout of the Library, Recently added and Random albums, a double click on an album's cover replaces the queue with the album and starts its first track (a single click still does nothing).

### Changed

- **Messages have their own line.** Questions with answers (*Sync now?*, *Clear the whole queue?*…) and short notices (such as the sync progress) are now shown on the blank row of the header just above the tabs, right-aligned and ending where the *⇄ Server* button ends, instead of in the free space of the tab strip. They get the whole width of the window, so long messages are no longer cut short. The answers work as before: `Y` / `N` / `L`, `Enter` (the first answer), `Esc` (the last), or a click.
- **Settings, UI tab:** the settings are grouped under headings: *Views* (album layout, grid panel background, version number), *Covers* (everything about cover images) and *Visualizer* (waveform, spectrum and the live feed). Headings cannot be selected: the arrow keys, `Home` and the mouse skip them.
- `cover.png` in the README is a new screenshot of the full-screen view (it now shows the spectrum strip).

### Fixed

- Search: choosing an artist that has no album of its own (LMS also lists people who only appear on tracks, such as a "Band/Guest" credit) used to go to the Library and show nothing. It now stays on the results and says so on the message line above the tabs.
- Grid layout: the cover in an open panel no longer loses its left edge column (a black band) when the panel is repainted, for example when moving over its tracks or pointing at a link. The cells next to a Sixel image are left alone while the image stays where it is, because the terminal erases the image's edge column when a neighbouring cell is rewritten.
- Settings page: a click on a row that cannot be selected (an information row, now also a heading) no longer changes the setting that was selected before.

## [0.9.4] - 2026-11-18

### Added

- **Random albums:** an eighth tab (`8`) showing 50 random albums of the library in the same list or grid as Recently added; `8` again on the tab picks 50 others.
- `Ctrl+F` opens the full-screen album view, like a click on the cover in the player.
- `Alt+→` and `Alt+←` act as `Alt+n` and `Alt+p`: next / previous track, from anywhere.
- Played tab: a fourth list, **Genres · most played**, ranking the genres of everything in the play log. Open a genre (Enter, Space or a click on its arrow) to see the genres played along with it and how many plays carried both (e.g. Melodic Death Metal under Death Metal). A double click (or `t`) opens the plays of the genre (or of the genre pair) in the bottom half of the view.

### Changed

- New README screenshots: Random albums, the most played genres (opened and with their plays) and the small-window layout.
- **Small windows:** the layout adapts instead of cutting things off. When the tab names do not fit, the tab strip shows only the numbers; when the player buttons and the volume do not all fit, the buttons show only their icons (shuffle included) and the volume bar shortens, so the volume never disappears; the search box in the header narrows to keep the player name, the Server button and the menu icon visible; and the key legend at the bottom of the footer drops its descriptions and shows only the keys.

### Fixed

- Albums now show every genre their tracks carry (Library, Recently added, full-screen album view), not only the one the sync read for each track; clicking a genre lists albums that have it as a second genre too. A resync (F5) is needed once for indexes made before the full genre lists were stored.

## [0.9.3] - 2026-11-14

### Added

- New screenshots in the README for the grid layout, the Played tab, the Info dialog and the lyrics provider switch; the footer hint now says `1-7 tabs`.
- In the big cover view, **R** now looks for the lyrics of the **next enabled provider** (the one that gave the current lyrics is skipped; repeating walks through all of them and round again), and tells which provider answered, or that no other has them. The lyrics already stored are kept when nobody else finds anything.
- `clims.log` now also records each **track that starts**, each **lyrics search** (providers asked, what each answered, the result selected; LRCLIB also tells how many candidates its search returned) and each **artist/album info lookup** (providers asked, matches, stored answers used).
- An **Info** entry in the album menu (right click on a cover, in the Library, Recently added and Played tabs): a dialog of 75% of the window with a picture of the artist (when MusicBrainz or its Wikidata entry has one; else the album cover), the artist's type, origin, years, genres, members and links, and the album's type, release date, label, catalogue number, track count, genres and rating. The lookups run when the dialog opens, each part appears as it arrives, and the answers are kept 30 days in `info.db`. New `Clims.Info` library with a provider interface (`IInfoProvider`) and the MusicBrainz provider; A **Wikipedia provider** adds the biography (the article's introduction, found through the artist's Wikidata entry, credited as CC BY-SA); results of providers are merged. In the dialog `r` refreshes (asks the providers again, ignoring the stored answer), and links are clickable (mouse, or Tab then Enter) and open in the default browser. More sources can be added as providers. The Wikipedia provider also describes the **album** (the introduction of its article, found through the album's Wikidata entry on MusicBrainz, else by a search that must hit a record by that artist), shown under the MusicBrainz facts.
- A Played tab (`7`): the tracks played in the last few days (3 by default, `History.TrackDays` in the settings), and the albums listened to in the last 7 days and in the last 30 days (a rolling range, not the calendar week or month), switched with Tab or a click on the name. The albums are a grid of covers with title, artist and how many times each was listened to (in the range and in total); an album counts as a listen once half of its tracks were played (50%, 75% or 100%: `History.ListenPercent` in the settings). A double click or Enter opens the album in the Library, a right click offers Play / Enqueue. LMS keeps no play dates it can be asked for (only a play count and an order of recently played albums, capped at 100), so cLiMS keeps its own log: a track is logged once it has played for half its length (at most 4 minutes), in `history-<server uuid>.db` next to the catalogue. Each row keeps the artist, album and track names, and albums are matched to the library by those names, so the history survives a wipe and rescan of the server (new ids). The log is never trimmed and a library sync does not touch it; it starts with this version, and only records what plays while cLiMS is running.
- An Online tab (`6`) for the radios and apps the server has installed: Spotty, SpotOn, TIDAL, radio directories and any other plugin of the server's Radio and Apps menus. Browse each one level by level, search where the plugin has a search box, and play (`Enter`), add (`a`) or play next (`n`) what you find. Streams in the footer: a radio shows "Station · Artist · Title" (the station is a link back to where it was chosen in the Online tab) with the station's cover when it has one, and any stream shows "Waveform not available" instead of trying to analyse it.
- Online tab, in a list of tracks: `A` adds all of them to the queue, `Alt+A` replaces the queue with them and starts playing. Every page of the list is read first, not only the lines shown. The list is first tried as a whole folder in one command (when the server queues it all, it is instant) and otherwise queued track by track.
- A *shuffle* switch after the last transport button of the footer (the server's shuffle mode: the next track is picked at random; lit in the accent colour while on).
- Full-screen album view: only Esc closes it now (a click no longer does); the progress bars reach the right edge with the total time right-aligned, and a click on it switches to the minus time remaining; the playback controls, shuffle included, sit centred under the progress bars.
- In the full-screen album view `F3` and `F4` act on its cover: `F3` cycles its style, `F4` its size (full height, 75% or 50%, for the session). They did nothing there before.
- The settings page warns when a cover style needs a Sixel terminal or a font with sextants or octants.
- Six more cover styles, in the F3 cycle and the UI page of the settings: `Sextant` (2x3 samples per cell) and `Octant` (2x4, solid blocks, needs a recent font), `GameBoy` and `C64` (the four greens and the 16 colours of those machines, with Bayer dithering, 2x4 samples per cell: 48x48 for a medium cover, drawn with octant blocks; `GameBoyQuadrant` and `C64Quadrant` use 2x2 samples and quadrant blocks, which every font has), and the pixel-art Sixel styles `Chunky` (about 48x48 blocks) and `ChunkyScanlines` (64x64 with a darker line under each block row). Chunky styles use `SixelFallback` where Sixel is not possible.
- Sixel covers keep their colours: they are encoded with a 256-colour palette built by median cut and dithered, instead of Terminal.Gui's encoder, which merged similar colours into a handful of flat tones.
- Library tab: right-click an artist, genre or year in the left list for a Play / Enqueue menu acting on all their albums.
- An alternate grid layout for the Library and Recently added tabs (`UI.AlbumLayout: Grid`, `F7` for the session, or the UI page of the settings): covers in rows with the title and artist under each. A click on a cover opens its tracklist in a panel under that row, another click closes it (one panel at a time). The panel's background is the cover enlarged and pixellated, or one tint of it (`UI.GridBackground`: `Pixellated` or `Tint`), mixed into the theme so the text stays readable.
- The queue view reads up to 5 000 tracks instead of 500.
- Online tab: "Load more…" no longer scrolls the list back to the top; the selection moves to the first new line.
- The version number shows very faint under the volume bar, right-aligned. The "Version number" switch on the UI page of the settings (`UI.ShowVersion`) hides it.
- A track streamed from Spotty, SpotOn, TIDAL or another service shows "[From SpotOn]" in front of the artist, in the footer and in the full-screen album view.

### Changed

- Online tab: the server's "Sounds & Effects" entry is no longer listed under Apps.
- Full-screen album view: the key legend at the bottom is reduced to "Esc close" and "↑↓ scroll"; the other keys are in the help (`?`).

## [0.9.2] - 2026-11-12

### Added

- Themes: `UI.Theme` in `settings.json` picks a predefined theme (`Default`, the colours cLiMS always had, dark `Obsidian`, `Midnight`, `Nord` and `High contrast`, light `Light`, `Paper` and `Sunny`) and overrides single colours by name (`Accent`, `Bg`, …, as `#RRGGBB`). The Theme tab of the settings page does both, with a swatch per colour, and applies at once. The ✎ icon next to a colour (or `p`) opens a dialog with Terminal.Gui's colour picker to fine tune it. Colours that were hard-coded in views (frames, scrollbars, album view markers) are now theme colours. Your colour changes can be saved under a name (*Save theme as…*) and picked again later; *Delete saved theme* removes one.
- A settings page (`F10`, `Alt+S` or the ☰ at the top right) with a tab for Servers, UI, Theme, Lyrics, Cache and Startup. Every change is saved at once; cover and waveform styles apply immediately, the rows marked ↻ at the next start. The Servers tab is the server switcher: connect to a saved server (with its saved login) without the connect screen, choose the one that opens at start, rename, remove (the server in use cannot be removed) or add one.
- `CLIMS_DATA` names another data folder (settings, caches, lyrics, log), for tests and portable use.
- Cover styles per place: `UI.Covers` in `settings.json` sets the style (`Sixel`, `HalfBlock`, `Quadrant`, `Braille`) separately for the footer, the lists (library, recently added, search, genres) and the full-screen cover, and `SixelFallback` the style used where Sixel is not possible. The lists also have a size, `Small` (16x8 cells), `Medium` (24x12, the default) or `Large` (32x16).

- `Startup` in `settings.json`: `View` (`Library`, `Recent`, `Queue`, `Genres` or `Search`) is the tab shown first, and `AutoConnect: false` opens the connect screen at every start (`Esc` keeps the saved server; an address given with `--lms` or `CLIMS_LMS_URL` still connects at once).
- `UI.Waveform.Enabled: false` hides the waveform and stops downloading waveform files.

### Fixed

- The cover cache node of `settings.json` no longer writes its computed `Active` and `Ttl` values.

### Changed

- Footer: the elapsed time lines up with the artist name and the track length with the queue position, which makes the progress bar two characters shorter. Click the track length to count down instead (`-03:12`, the time left); click again to go back. Pointing at the progress bar ahead of the playhead draws the stretch up to the pointer in a faint accent.

- `F3` now changes the cover style of the lists, or of the full-screen cover while it is open (the footer keeps its own style), and `F4` cycles the three list cover sizes instead of two. Both last for the session; the defaults come from the settings.

- `settings.json` has a new layout (version 2): a `Servers` list (address, login, player and lyrics settings of each server), `Startup`, `Cache.Covers` (was `CoverCache`) and `UI.Waveform.Style` (was `Waveform`), written indented. At the first launch an old file is renamed to `settings.v1.json` (a numbered name if that exists) and the converted settings are saved as `settings.json`; the backup is never touched again. The lyrics options of a server moved into its `Servers` entry, with the share keys grouped under `Lyrics.Files`.

## [0.9.1] - 2026-11-10

### Added

- Three waveform styles in the footer: the block characters, braille (twice the columns) and a Sixel image (braille where the terminal has no Sixel). Click the waveform to switch; the style at start-up is the `Waveform` setting in `settings.json` (`Blocks`, `Braille` or `Sixel`; missing means `Blocks`).
- Lyrics in the full-screen album view, under the album details. Synced lyrics highlight the line being sung and keep it in the middle; plain ones scroll (Up, Down, Page Up/Down, the wheel; synced lyrics follow the music again after 8 seconds). `[` and `]` shift the timing by half a second, `R` searches again, `L` turns online lookup on.
- Lyrics store: found lyrics are kept for good in `lyrics.db` (one file for all servers, never expired), so a song is never searched twice and stored lyrics show offline. A search that found nothing is remembered for a day (`Lyrics.MissRetryDays` in `settings.json`, 0 to search every time); enabling another provider searches again at once, and a provider that could not be reached leaves nothing behind.
- Lyrics from the track itself, tried before any provider and not needing online lookup: the lyrics in the file's tags (asked from the server through its lyrics tag; LRC text comes out synced, junk like `XXX|` is ignored) and `.lrc` / `.txt` files next to the track (named like the audio file, or an `.lrc` in the folder named with the title), located through the new `Lyrics.MusicPathMap` setting (the server's music folder as this PC sees it, for example `/mnt/Music` to `\\nas\Music`). A share that cannot be reached is not remembered as "no lyrics". A share that needs a login takes `Lyrics.MusicShareUser` and `Lyrics.MusicSharePassword`; the password is encrypted (Windows) and removed from `settings.json` at the next launch.
- Lyrics providers: LRCLIB (synced, free, no key), DarkLyrics (metal, plain text, one page fills the whole album) and lyrics.ovh (plain text). Online lookup is off by default and is turned on with `L` in the album view or `Lyrics.OnlineLookup`; only the artist, album, title and length are sent. See the new "Lyrics" section of the README.

- Album view progress bars at the bottom: the playing track's, and, when the queue has more than one track, the whole queue's. The queue bar has one stretch per track, as long as the track and separated by a constant gap (drawn in half cells for precision); when there are too many tracks for gaps, the stretches touch and alternate between four shades of the accent colour. The queue's total length ends the bar.
- Queue tab: `X` removes every entry after the selected one.
- Hover highlight in light gray on clickable things: the tabs, the "⇄ Server" button and status icon, the transport buttons, the artist and album links in the player, and the artist, genre and year links on album lists. (It needs a terminal that reports mouse movement, such as Windows Terminal.)

### Changed
- The album view now covers the whole screen. The cover has a one-character margin on the left and one row above and below; the artist starts on the cover's first row, and the album's year sits next to its title. A "Track" line was added to the details, and "Runtime" shows the length of the current track (it showed the whole album's).
- The album view's details (artist, album, genre, runtime, format) are anchored to the top of the cover and a little closer together, to leave room for the lyrics. Lines already sung fade out in three steps.
- Queue tab: the heading shows "Queue" on the left and "N tracks · total · remaining" on the right; the keys are listed on the last row, separated by dots.

### Fixed
- Queue tab: removing an entry no longer scrolls the list so that the selection ends up on the bottom row.

## [0.9.0] - 2026-11-09

### Added
- Cover cache: covers are kept in a SQLite file of their own (`covers-<server uuid>.db`) and filled lazily, so later launches show them without asking the server. The normal (300 px) and full-screen (900 px) covers each have a time to live and an optional entry limit in the `CoverCache` node of `settings.json` (on by default, 30 days; the full-screen covers keep the newest 50).
- Genres explorer, a fifth tab (key `5`): pick a genre and the next column lists the genres that share at least one track with it, pick again to narrow further. The artists of the tracks tagged with the whole chain are listed underneath, and a random queue of 25, 50 or 100 of those tracks can replace the queue or be appended. Because a track can carry several genres (the track listing reports only one), the sync now also asks the server for the tracks of each genre (about 40 s more on a 20,000-track library) and the index stores those links. An index saved before this keeps working (each track has its one genre then); resync with F5 to get them all.
- Genres explorer, bottom panel: "Items tagged Death Metal + Thrash Metal · N artists · N tracks". The artists are shown first; click "N tracks" to list the tracks instead (artist · album · title, with how many genres each carries), click "N artists" to go back. It stays empty until a genre is chosen and takes the bottom third of the tab. The filter uses the same ⌕ icon as the Library (or `Ctrl+F`).
- The search box shows a dim "Search..." hint while it is empty and not focused.
- The terminal title follows the player: `cLiMS ▶ - Track name` while playing, `cLiMS ⏸ - Track name` while paused, `cLiMS` with nothing loaded.

### Changed
- Releases ship two builds per platform: the default self-contained one is now compressed (about 45 MB instead of 96 MB), and a new `-framework-dependent` one (about 26 MB) needs the .NET 10 runtime installed.
- Digit keys switch tabs even when a list with type-ahead has focus, unless a jump is in progress (they used to be typed into the list's type-ahead).
- The `?` help scrolls (arrow keys, Page Up/Down, Home/End, the wheel) when it does not fit the window, and lists the Genres tab keys.

### Fixed
- Covers (Sixel images) no longer stay missing after the terminal window is resized: once the size stops changing they are sent to the terminal again.
- Clicking the "5 Genres" tab (or any tab) puts the focus on its page; it used to leave it in the search box.
- Dragging a scrollbar no longer selects whatever is under the pointer when the button is released, in the Library, Recently added, Search and Genres lists; and a scrollbar drag that passes over the Library's divider no longer starts resizing the column.
- In the Genres tab, clicking a genre no longer scrolls its column so that the genre ends up on the last row, and switching to another tab and back keeps the whole chain of chosen genres (only the first one was kept).
- Clicking a column title in the Genres tab no longer picks a genre, and no genre looks highlighted while nothing is chosen.
- The CI timing test for the local search on 20,000 tracks no longer fails on a busy runner (it takes the fastest of several runs).

## [0.8.0] - 2026-11-08

### Added
- Album lists show a sort label at the top right of the heading row ("Year ▼" / "Year ▲"); click it to flip the direction.
- The artist, year and genres on an album's line are links (underlined): the artist opens in the Library, a genre opens the Genre view with that genre selected, the year opens the Year view with that year selected. They work on the Library and Recently added tabs.
- Click the cover in the player to open the playing album full screen: large cover on the left; artist, album title, genres, runtime in minutes and file format (with a lossless/lossy icon) on the right. The rest of the screen stays visible, dimmed. Esc, Enter, `q` or a click closes it; playback keys still work.
- Right-click an album cover or a track (in the Library, Recently added and Search tabs) for a menu with "Play" and "Enqueue". On a cover they act on the whole album, on a track on that track. Arrow keys, Enter, Esc and the mouse work in the menu.
- Multi-disc albums show a "Disc N" heading above each disc, and every disc's tracks are split into two columns of their own.
- The player shows the position in the queue, for example "(3/12)", at the end of the title line.

### Changed
- The Library's left column starts 6 characters wider (36). The Recently added tab shows the newest 50 albums instead of 100.
- Header: the server area shows only the player name and a coloured status icon (no "Synced (… ago)" text, no volume). Click the icon to see the status ("Synced 1 min ago, resync now?"). Only the icon and the "⇄ Server" button are clickable, and clicking empty header space no longer focuses the search box. The footer volume bar is labelled with a 🔊 icon instead of "Vol".
- Album lists are ordered by year, newest first, by default (albums without a year come last). Recently added keeps the server's newest-first order.
- The track title in the player is bold, and the waveform is drawn in softer colours.

## [0.7.0] - 2026-11-07
First tagged release.

### Fixed
- Linux: covers could not load (and 9 tests failed on Ubuntu CI) because the native `libSkiaSharp` was missing; `SkiaSharp.NativeAssets.Linux.NoDependencies` is now referenced.

### Added
- Library by Album Artist, Genre or Year with covers (Sixel, with half-block, quadrant and braille fallbacks), track lists, a resizable, sortable and filterable left column.
- Instant ranked search over a local SQLite index, with the server's own search filling in while the index is incomplete.
- Playback on an LMS player (play/pause, seek, volume, next/previous), kept in step through server events.
- Queue tab: reorder, remove, clear, and named saved queues kept on your PC.
- Waveform of the current track, decoded from the real file (FLAC, MP3, Ogg, WAV).
- First-run connect screen with server discovery and a manual address form; password-protected servers; `F2` / `⇄ Server` to switch servers; one saved index per server.
- "Recently added" tab (key `4`): the newest 100 albums from the server, newest first.
- `--version` option.

### Known limits
- Gapless playback is implemented by editing the queue in place but has not been verified by listening.
- Password-protected servers are tested against fakes only.
- Windows Terminal is the reference terminal. Linux and macOS builds are published but untested.
- The binaries are not code-signed (Windows SmartScreen will warn on first run).

[0.7.0]: https://github.com/tanathos/cLiMS/releases/tag/v0.7.0
[0.8.0]: https://github.com/tanathos/cLiMS/releases/tag/v0.8.0
[0.9.0]: https://github.com/tanathos/cLiMS/releases/tag/v0.9.0
[0.9.1]: https://github.com/tanathos/cLiMS/releases/tag/v0.9.1
