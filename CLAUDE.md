# Yamato Desktop — notes for Claude

Living desktop for Windows (and a Linux beta): animated wallpapers + widgets under the desktop icons, a "Dynamic Island" at the top.
The user writes in Ukrainian; answer in Ukrainian, short and plain.

## How it is built
- `YamatoHost.cs` — the whole Windows host, C# **5** only (csc v4: no `$""`, `?.`, `out var`, no `nameof`). Starts Edge/Chrome windows, docks them behind the icons, runs an HttpListener on 127.0.0.1.
- `app/` — the wallpaper page: ~50 plain global-scope JS files, **load order in `app/index.html` matters**. Settings live in `state` (script.js); new keys must be added to `sanitize()` or they are dropped (e.g. `s.ed`, `s.ys`).
- Build: `Build.bat` (kills and restarts the app!). For a check only: compile to a temp exe with
  `csc /target:winexe /out:%TEMP%\x.exe /r:System.dll /r:System.Windows.Forms.dll /r:System.Drawing.dll /r:System.Management.dll /r:System.Security.dll YamatoHost.cs`.
- All `/__*` routes need header `X-YD: 1` and a local Host.

## 2.0 work (branch `yamato-2.0`, not released yet)
- **Island**: `app/island.html|css|js` in its own Edge window (`--app`, profile `profile_island`, title `[YDI]`). Host part: "THE ISLAND" section in YamatoHost.cs. The window has a fixed size; only its **region** is animated (the page lays out at once, then posts `/__island/shape`). DirectComposition is off for it (else a grey square). No-activate window: it takes the keyboard only via `/__island/typing`. Registry flags `IslandTop`, `IslandHide`, `IslandDesk`. Programs: class `AppList` (Start menu + desktop + custom file, run by id only).
- **Living wallpapers**: `app/gl2.js` (WebGL fragment shaders, uniforms R T M D A S), used by scenes.js layer `['gl', {k, q}]`.
- **Scenes**: `SC` array in `app/scenes.js` — the index is saved in settings, so **only append at the end**; hide with `HIDE15` / `HIDE20`. Categories `SC_CAT`, ranking `SC_RANK`.
- **Widget styles**: `app/yd15.css` + `yd15.js`, `state.ys` 0 classic, 1 iOS, 2 Pixel, 3 Nothing (SVG dot-matrix clock), 4 Yamato 2.0.
- **Looks** (theme in one click): `app/looks2.js`. **Settings 2.0**: `editor2.css` / `editor2.js` (layout 9 = default), `simple2.js` (Home page, simple / advanced, tidy grid). Equalizer: `eq15.js` + host `EqApo`.
- Design tokens: `app/ds2.css`.
- **AURORA look** (`app/yd2x.css`, loads last): the user disliked "one-colour rectangles and square buttons". Style 4 widgets = glass with two coloured glows per widget (`--yd-g`/`--yd-g2` per id), gradient edge via the padding-box/border-box background trick (no pseudo-elements), pill edge buttons, round settings window.
- **Move mode + soft text**: `app/polish2.js` overrides `layoutChips` (pills on the element corner, no overlap, hidden widgets in a "Hidden" list in the bar, Tidy button) and rewrites CAPS text to sentence case inside the chrome (#edgeUi, #moveBar, #kbSheet, #aiChat, #toast). Chat rules need `html body #aiShell` (style.css uses that specificity).
- **Square widgets**: `app/sq2.js|css`, keys `cal` `rem` `face` `rings` `nowp` `wxsq` `batr` (HOME card "Square widgets" + `sqArrange`; first run shows face/cal/rings once via `state.sq.v2`), state `state.sq` (`sanitizeSq` in script.js). A new widget key must be added in: script.js (editKeyList, elementIds, chipNames, defaultOffsets, hidden defaults, wz lists, i18n el*), wresize.js, simple2.js TIDY_ORDER, ui3.js WN, deskclick.js, chaos.js, snow.js, wx.css, yd15.css. Use own class prefixes (`.dot`, `.we` already exist).

## Testing without touching the user's screen
- The page reloads unless the host is `127.0.0.1` (guard.js) — test on 127.0.0.1 with a mock host (python `http.server` serving `app/`, answering `/__state` etc.; send `Cache-Control: no-store`).
- The user often plays games or watches videos: **do not restart the app, minimize windows or move the mouse without asking**. Restarting = it vanishes for a few seconds.

## Pitfalls already hit
- PowerShell 5 `Get-Content`/`Set-Content` re-encode UTF-8 as ANSI → Cyrillic turns into mojibake. Use `[IO.File]::ReadAllText/WriteAllText` with UTF-8 (no BOM).
- A CSS class name may already exist (`sc-gl` was the round glow layer and cut a scene into an oval) — grep before naming.
- Editor pages are flex columns: new cards need `flex:none` or they get squeezed.
- Never push, publish a release or post anything without the user's explicit OK.

## Next ideas (agreed with the user)
Done: square widgets (calendar, reminders, face, rings, now playing, weather, batteries), AURORA look, new move mode.
Plan (2026-11-29), in order:
1. Finish 2.0: Aurora for the other styles (classic / iOS / Pixel / Nothing), first-run wizard + consent in the new look, check every settings page in layout 9, Lite glass switch (backdrop blur costs GPU).
2. Fixes seen: squares on extra monitors (weather.js returns on SECONDARY, nowp empty there), first-run squares may cover the user's widgets, Arrange with very big tiles goes over the clock.
3. Widgets: add reminders right on the desktop, a "smart stack" (several squares in one, scroll), timer / now playing in the Island, more square sizes (2x1 wide).
4. Wallpapers: a few more living shaders, auto day / night wallpaper, the accent taken from the wallpaper.
5. Code: one widget registry instead of ~13 lists per key, fewer !important layers, the mock host (python) kept in the repo for tests.
6. Release 2.0 (changelog, version, clean-profile test, GitHub release only with the user's OK), then TikTok demo clips.
Ideas from the user (not decided yet): a MINI GAME as a widget - the user wants an idle CLICKER (own original idea, design it together later); a strong REDESIGN of the settings and of the control menu on the right edge (EDIT / Highlight / Hide / Restart / Lock / Exit) - maybe one small button that opens a control centre, or the controls inside the Island.
