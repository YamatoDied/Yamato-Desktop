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

## State on 2026-12-04 (the big review: wallpapers repaired, new control panel; waits for the user's check, not committed)
**Control panel** = `app/panel.js|css` (the only one; `dock2.*` and `bar2.*` are in `extras/old-panel/`). One control centre, opened by the dock, the edge pill or the top bar: `state.pn = {f: 'dock'|'edge'|'none', s / p: edge and place of the pill, d: side of the dock b|t|l|r, a: 1 = hidden until the pointer comes, b: 1 = top bar, w: 1 = open windows in the dock}`. `state.dk / dkc / eu` are gone (`sanitize()` migrates them). API `window.ydPanel` = `apply, card, close, zones(), rects(), free(x, y, w, h, gap)`. The old engine buttons live hidden in `#ydCmds` (`openEditor`, `wxEmph`, `wxHide`, `restartBtn`, `lockBtn`, `quitBtn`) and are clicked by code.
- `deskclick.js` takes the mouse zones from `ydPanel.zones()`. A new clickable thing on the desktop must be in the zones, else it cannot be clicked on the real desktop (the old looks had this bug).
- `:hover` does not work when the mouse is played by `mouseinj.js`: the panel uses the class `.pn-h`.

**Settings**: HOME is short (ready desktops, own wallpaper, widget style, panel, quick switches; the order is in `editor2.css`). A module that adds a card to a settings page uses `ydPages(fn)` from `simple2.js`, never a timer. Ready desktops and layouts: `wiz2.js`. Own wallpapers: `mb2.js` (HOME and Wallpapers are one library; the same file is not uploaded twice).

**Root causes found, do not repeat them:**
- `nm is not defined` in `sanitize()`: every load of REAL settings threw, the page fell back to defaults and saved them over the user's. An empty profile hides such bugs: **always test with a real saved state too** (POST a copy of the user's state to the mock's `/__state`, header `X-YD: 1`).
- `state` and other `let` / `const` globals are NOT on `window`: `window.state` is undefined (English never worked in 3 files). Use `typeof state !== 'undefined'`.
- One exception in the `aiOnTranslate` chain stops the language switch for all modules after it.
- Two files that write the same text in different case (CAPS / sentence case, `polish2.js` softens CAPS) rewrite each other for ever (was ~600 DOM writes a second with the settings closed). Write sentence case, compare without case. Check with a MutationObserver: an idle page should change ~10 nodes a second.
- A wallpaper mounted while `html.yd-paused` is on stays frozen at the start of its fade-in (`mega.js` wakes it for a moment).

**Tests**: `py -I extras/tests/lint.py` (static check of all files in load order, needs deno.exe: set `DENO`); mock host `extras/tests/mock_host.py` (`GET /__log` = what the page asked the host last).

## The big upgrade (started 2026-12-04, stages from the user's plan; backups: branches `backup/before-upgrade-2026-12-04`, `backup/stage-1-done`)
**Stage 1 DONE, checked on the mock page only (the real desktop was not started):**
- Mouse: inject mode is the real path on the user's PC (posted messages never arrive). `mouseinj.js` plays hover along the whole ancestor chain and rewrites every `:hover` / `:active` rule to `:is(:hover,[data-ydh])` / `[data-yda]`. Never set these attributes on `#wallpaper` / `body` (restyles 7000 elements, 15 ms). The host shows the CSS cursor through `CursorPad` (`POST /__cursor`).
- `.editor-shell` has `content-visibility:hidden` while the settings are closed. `setInterval` >= 500 ms runs from one shared beat (perf.js).
- `gl2.js`: GPU timer query instead of `gl.finish()`, at most 2.07 MP. `qs.js` is removed, `consent.js` holds only texts.
**Stage 2.1 monitors (mock: checked with two tabs, ?mon=1; the host part is only compiled):** every monitor runs the FULL page. `SECONDARY` is always false; `EXTRA` = not the main screen, `OWN` = own settings (`/__state?own=N` -> state_mN.json, flag `state.mons.m[N].own` in the MAIN file), `MIRROR` = shares the settings (things that must happen once check `!MIRROR`). Sync both ways: `/__statewait` (long request) -> `mirrorLive`; a MIRROR page saves only within 15 s of input on it. Host: zones, mouse and wheel queues live in `Slot`, `SlotAt(x, y)` finds the page. `ydSyncOn()`: GL scenes and videos take their phase from the clock. Test trap: a hidden Browser pane runs no requestAnimationFrame (cards of `ydPages` do not appear) until a screenshot is taken.

**Stage 2.4 clocks + 2.2 block grid (mock only):** **what is left of the user's big task is in `PLAN-2.0.md` (read it before going on).**
- `clk3.js|css`: Liquid Glass clock (digital design 40, bevel map + backdrop-filter, contrast by itself through `ydBright`; a GL wallpaper is read through `window.ydGlTap`) and the dot-matrix clock of the Nothing style. Keys `state.clk` lgo / lgw / lga / ndq / nds / ndd / ndg.
- `grid3.js|css`: `state.snap = 'block'` (default, switched on once by `s.blk3`): sizes 1x1 ... 3x2, neighbours move aside, no overlaps, Alt = free; API `ydGrid`. `brandText` steps aside by itself. `sq5.js` = smart stacks `state.sq.stk = {g: [[keys]], auto}`, API `ydStack`.
- The size of a widget under the mouse is `--sc` (inside `transform`), never the CSS `scale` property: that one multiplies the move offset too and the widget jumps aside.
- **Layout per size (2.2 done)**: `scale()` in `sq2.js` sets `data-z="1x1"` ... `"3x2"` on a square tile; the render functions read it with `Z(el)`, the layouts are in `sq5.css` ("THE SIZES"), drawn for exact block px (no more `sq-wide`). `--sq-k` only evens out free sizes. World clocks: `state.sq.face.tz`. A classic widget gets its block size when added: `ydGrid.birth(k)` (list `TALL` = 2x2, the rest 2x1).
- `rect()` in `grid3.js` takes the place a gliding widget goes to, not where it is now (else quick size changes in a row overlap).
**Stage 2.3 taskbar dock + top bar (mock only; the read-only host parts were tried on the real PC):**
- `dock3.js` (pins + open windows, previews, right-click menu, drag), `bar3.js` (top bar), `spot3.js` (search, `ydSpot.open()`). They build with `ydPanel.kit` and register with `ydPanel.add(name, {on, off, sync})`; everything that opens goes through `kit.show` (one at a time). After the USER moves the panel call `kit.changed()`: it saves and `ydGrid.clear()` moves the widgets out from under it.
- Host: classes `TaskWins`, `Snd`, `Wifi`, `Shell`, `DeskHide`, routes `/__tb/live` (long request: windows + keyboard layout), `snd`, `net`, `hide`, `icon`, `shot`, `win`, `pin`, `open`. Programs start through explorer.exe, else they die with the host.
- Hidden icons / Windows taskbar: a second process (`--guard <pid>`) puts them back if the host is killed.
- The dock lives on the desktop: a maximized window covers it. Always on top = native core (stage 3).
- One COM class (`[ComImport]` + Guid) per object in the whole host: a second class with the same Guid throws (killed `/__tb/snd` on the real host, not in a test exe).
- The mouse hook ignores injected clicks: computer use cannot click the wallpaper, the user has to.
- The Browser pane flips `document.hidden` about every second: the dock sleeps then, so updates look late there. Override `document.hidden` in a test.
- Backups: `backup/stage-2-grid` (the newest). Stage 2.3 is committed on `yamato-2.0`.
**Stage 2.5 first part (mock only): wizard.** `wiz2.js`: hello -> ready desktop -> widget style + widgets (`POOL`) -> composition -> name. `LAYOUTS` say only WHERE things stand (`make(C, keys)`), `pack()` builds a full rectangle of grid blocks from any widgets, `applyLayout(id, done, keys)` without keys arranges what is on the desktop now. The old panels (notes, progress, system) now scale with `--wgs` like the other widgets.

## Next ideas (agreed with the user)
Done: square widgets (calendar, reminders, face, rings, now playing, weather, batteries), AURORA look, new move mode.
Plan (2026-11-29), in order:
1. Finish 2.0: Aurora for the other styles (classic / iOS / Pixel / Nothing), first-run wizard + consent in the new look, check every settings page in layout 9, Lite glass switch (backdrop blur costs GPU).
2. Fixes seen: squares on extra monitors (weather.js returns on SECONDARY, nowp empty there), first-run squares may cover the user's widgets, Arrange with very big tiles goes over the clock.
3. Widgets: add reminders right on the desktop, a "smart stack" (several squares in one, scroll), timer / now playing in the Island, more square sizes (2x1 wide).
4. Wallpapers: a few more living shaders, auto day / night wallpaper, the accent taken from the wallpaper.
5. Code: one widget registry instead of ~13 lists per key, fewer !important layers, the mock host (python) kept in the repo for tests.
6. Release 2.0 (changelog, version, clean-profile test, GitHub release only with the user's OK), then TikTok demo clips.
New requests from the user (2026-12-01, do these before step 6 "Release"; everything smooth, clean, not overloaded):
A. Widget gradient made easy: one quick panel - presets (calm single colour, mono glass, two-tone, the current per-widget colours), pick 2 colours + angle, apply to all widgets or to one, live preview. Some people will not like every widget in a different colour.
B. Clock: the ANALOG clock widget looks bad (a "1"-like mark inside it - find what it is and fix). The date text ("вівторок 01 грудня") looks low-resolution - make it crisp. Many more clock looks, styles of other systems: iPhone lock screen (main wish), Android / Pixel, Windows 11, macOS, Linux (GNOME / KDE), old ones (Windows XP / 98, Mac OS 9, flip clock, Casio LCD, Nixie). Sort them: the best looking first.
C. Wallpapers: some look a bit blurry - check render scale / devicePixelRatio, canvas size, video quality. In the quick wallpaper picker put first the ones that look good AND are stable (not just the flashiest).
D. Own video / image wallpapers: redo how they are set (drop or pick a file, own library, fit / fill / crop, mute, speed, loop), simple and clear.
E. The "Lock" button on the right edge flickers - fix.
F. Less lag when the desktop is not fullscreen-covered (windows over it): lower fps / pause hidden parts, cheaper glass.
G. Island vs fullscreen: when the cursor goes to the top in a fullscreen app (video, browser, game) the system shows an "exit fullscreen" button - the Island must not cover or block it (hide / step aside in fullscreen or when the cursor is at the top edge).
H. Settings audit: every page - nothing overlaps, not oversaturated, colours and styles match each other; ties in with the settings / control menu redesign below.
I. Rewrite widgets where needed (the user allows it) so they fit the new looks.
J. Island fully matches the wallpaper / chosen look (colours, glass, accent), not a separate style.
K. Move mode: a better snapping grid, a clear way to switch a widget off (remove), and an "Add widget" button (picker of all widgets).
L. Batteries widget: it only shows the laptop battery, Bluetooth devices do not appear (works badly). Make connected devices show their charge (another app, Familiar Desktop, does this) - fix on the host side.
M. Wallpapers follow the chosen style (look / widget style changes the wallpaper tint and mood), and stylised (shader) wallpapers can be tweaked by the user: colours, speed, density, etc.
N. An "AI" option inside: the user describes a wallpaper and an algorithm (procedural, maybe the existing AI chat) builds or tunes one - design it together first.
O. Right edge panel: rename "EDIT" to "Налаштування" (settings) and add a separate "Редагування" (edit = move mode) button. Make several looks for this side panel to choose from: e.g. a macOS-like dock / menu, a widget-style card, a single small button that opens a control centre, others - ideas to propose to the user (ties in with the control menu redesign idea below).
Quality bar from the user: everything top level, especially the styles.
STAGES (one chat each, in this order; the user checks the result before the next):
- Stage 1 Bugs: E, B (the "1" in the analog clock + crisp date only), L, G, F, plus old step 2 fixes. DONE 2026-12-01 (waits for the user's check): Lock text no longer fights polish2.js; the "1" was the date window of the square clock face (removed at the user's wish; also restored ~100 lines of clocks.css lost in 1.4 part 35: dial numerals, analog 4-11, digital 16-26); date blur = `rise` animation fill holding a filter (now `backwards`) + offsets rounded to px; host: fast Bluetooth levels via cfgmgr32 every ~8 s + "Bluetooth is off" (`bt` in /__battery); Island steps aside at the top of fullscreen apps (+ SHQueryUserNotificationState); /__fs gives `part` / `busy` -> perf.js `yd-under` (20 FPS, no blur); squares on extra monitors, Arrange avoids every visible widget.
- Stage 2 Styles: A, B (more clock looks, best first), J, I, old step 1 Aurora for classic / iOS / Pixel / Nothing. DONE 2026-12-01 (waits for the user's check): `wg2.js` widget colour card (HOME + WIDGETS: presets colourful / calm / glass / two colours, 2 colours + direction + glow, per widget; state.wg, vars --yd-gi / --yd-ang / --yd-p1 / --yd-p2 in yd2x.css); clocks.js digital 27-39 (Windows 11, iPhone, Pixel, macOS, GNOME, KDE, flip, Nixie, LCD, XP, 98, Mac OS 9, terminal; YD_DS_N 40) + analog 12-15 (iPhone, station, Pixel, dark iOS; YD_AS_N 16), system looks first; `body.ck-own` = a hand-picked clock design wins over the widget style (yd15.css rules are `body:not(.ck-own)`); per-design date words via a fmtDate wrapper; Island gets --desk-g / --desk-h / --desk-b (widget colours + wallpaper bg) through /__island/theme.
- Stage 3 Wallpapers: C, D, M, old step 4. DONE 2026-12-01 (waits for the user's check): GL scenes sized in DEVICE pixels (~1.5x old quality, cap 3.7 MP, climbs back after a slow spell), canvas scenes 1.25x; picker sorts by "Best" (SC_GOOD + rank - cost); `mb2.js` own wallpapers card (drop zone, LIBRARY via host GET /__bg/list - files are no longer deleted on replace, zoom, focus point, speed, play once; state.mybg z / pos / rate / once / lib); `wp2.js` (tuning per GL scene: speed, density, saturation, brightness, own two-colour tint - gl2.js wraps every shader: sceneMain + grade, uniforms G1 G2 GQ, gl_FragCoord -> ydFC; follow the widget style; day / night scenes state.dn; accent from own picture state.mbacc); 4 new GL scenes appended: g2glass, g2dune, g2bokeh, g2waves. Test page: `py -I extras/tests/mock_host.py` -> http://127.0.0.1:8765/.
- Stage 4 Settings and panel: H, K, O, old step 1 rest (first-run wizard, every page in layout 9, Lite glass). DONE 2026-12-01 (waits for the user's check): the edge panel (replaced by panel.js on 2026-12-04); `move2.js|css` overrides computeShift (magnets to other widgets / margins / centre, own guides .mv2-guide; grid sizes state.mvg), "Add widget" sheet (#mvAdd, free spot), Remove = chip-vis with a word + Delete key; `s4.js|css` Lite glass state.lite (html.yd-lite), consent + quick start reskin (qs.js step Look = looks2 `window.ydLooks` + widget style); polish2.js softens CAPS in .editor-shell word by word (soft2, skips widget previews).
- Stage 5 Together with the user: N (design first), old step 3 widgets, old step 5 code cleanup, then step 6 release. PARTLY DONE 2026-12-01 (waits for the user's check): `sq5.js|css` smart stack state.sq.stk {on, k, auto} (members drawn over the host with the CSS `translate` property, dots, wheel, smart pick), 2x1 button on square chips + wide layouts in sq2.js (`sq-wide` when w >= 1.6 h), reminders added on the desktop ("+" form in #remWidget); Island pill counts down the desktop timer (yd15.js sends `t` in /__island/theme); N first version `aiwp2.js` "Describe a wallpaper" (offline keywords -> GL scene + wp2 tuning, Undo / Another one) - the AI-chat step is to design with the user. Left: widget registry refactor, fewer !important layers, release (RELEASE-2.0.md is the changelog draft; version bump + GitHub release only with the user's OK).
- 2026-12-02 the user: the first-run wizard was crooked and laggy -> NEW `wiz2.js|css` (replaces consent.js screen + qs.js on first run and "Run again"): hello (consent, network text from consent.js `ydConsentText`) -> look (bottom sheet, live) -> READY LAYOUTS (live, no reload: measure + setOffset; `window.ydLayouts`, also a HOME card with "Put it back"; state.wzLayout) -> name + 12/24 h. The lag was a full-screen backdrop blur over the GPU wallpaper + a page reload: never blur a full-screen overlay. Body classes wz-on / wz-fade / wz-measure / wz-peeking (a body class equal to a button class turned body into the button).
Ideas from the user (not decided yet): a MINI GAME as a widget - the user wants an idle CLICKER (own original idea, design it together later); a strong REDESIGN of the settings and of the control menu on the right edge (EDIT / Highlight / Hide / Restart / Lock / Exit) - maybe one small button that opens a control centre, or the controls inside the Island.
