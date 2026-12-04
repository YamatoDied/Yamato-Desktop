/* ===========================================================================================================================================
   mediahub.js - Release 1.4 part 16: the Media Hub widget (data-key="mediaHub"), the same look as the other widgets.
   - one tile: MUSIC playlist (links) or VIDEO WALLPAPER playlist (YouTube links), switch with the two tabs
   - looks like the PLAYER widget (same header, cover, timeline, round buttons, volume) and shows the playlist under the buttons (scroll it, press a row to play it)
   - music (part 19): the track plays INSIDE the tile (YouTube / YouTube Music, Spotify, SoundCloud embedded player). ONE round button is play AND pause (YouTube: real
     pause; Spotify / SoundCloud have no remote control, there the button stops the frame). Next / previous change the track in the same frame, YouTube moves on by itself.
     A link that cannot be embedded (a YouTube Music SEARCH link, which is what a liked track gets when it is added to a playlist) is not guessed: the row asks for the exact
     link. Other services open in the default browser through the host (/__music/open; window.open is blocked on the wallpaper page)
   - video: the item becomes the wallpaper through mybg.js (ydVideoPlay): a direct https link to mp4 / m4v / webm / ogv at once, a YouTube link through the YouTube download
   - part 21: the VIDEO tab controls the wallpaper video like a player: ONE play / pause button (state.mybg.hp, the video freezes on every monitor), -10 / +10 s, the time bar, the
     volume + mute (state.mybg.vol / snd = the same values as in WALLPAPERS), next / previous, repeat. The list shows NAMES (title, author, source, length, cover), never a link:
     a title comes from the service (oEmbed: youtube.com, open.spotify.com, soundcloud.com; asked once per link, only while the tile is on screen), the cover of a YouTube item
     from i.ytimg.com; the length is learned when the item plays. No SEARCH tag, no link buttons.
    =========================================================================================================================================== */
(function () {
  'use strict';
  if (typeof window === 'undefined') return;
  const UA = () => !(typeof state !== 'undefined' && state.uiLang === 'EN');
  const L = (u, e) => UA() ? u : e;
  const $ = id => document.getElementById(id);
  const esc = s => String(s == null ? '' : s).replace(/[&<>"']/g, c => ({'&': '&amp;', '<': '&lt;', '>': '&gt;', '"': '&quot;', "'": '&#39;'}[c]));
  const H = {'X-YD': '1'};

  function ensureState() {
    if (typeof state === 'undefined') return false;
    if (!state.mediaHub) state.mediaHub = {mode: 'music', playing: false, btn: true};
    if (!state.videoPlaylist) state.videoPlaylist = {items: [], loop: 'all', curIdx: 0};
    if (!state.userPlaylists) state.userPlaylists = {pl_default: {id: 'pl_default', name: 'Мій плейлист', items: []}};
    if (!state.activePlaylistId || !state.userPlaylists[state.activePlaylistId]) state.activePlaylistId = Object.keys(state.userPlaylists)[0];
    return true;
  }
  const isYt = u => /^https:\/\/((www|m|music)\.)?(youtube\.com|youtu\.be)\//i.test(u || '');
  /* the embedded player for a link: {kind, src, h} or null. Only these three services, only https, the id is checked, so nothing else can get into the frame */
  function embedFor(url, origin) {
    let x; try { x = new URL(String(url || '')); } catch (_) { return null; }
    if (x.protocol !== 'https:' || x.username || x.password) return null;
    const h = x.hostname.toLowerCase(), seg = x.pathname.split('/').filter(Boolean);
    if (/^((www|m|music)\.)?youtube\.com$/.test(h) || h === 'youtu.be' || h === 'www.youtu.be') {
      let id = '';
      if (h.indexOf('youtu.be') >= 0) id = seg[0] || '';
      else if (seg[0] === 'watch') id = x.searchParams.get('v') || '';
      else if (/^(shorts|embed|live)$/.test(seg[0] || '')) id = seg[1] || '';
      if (!/^[\w-]{11}$/.test(id)) return null;
      return {kind: 'yt', src: 'https://www.youtube-nocookie.com/embed/' + id + '?autoplay=1&rel=0&playsinline=1&enablejsapi=1' + (/^https?:\/\//.test(origin || '') ? '&origin=' + encodeURIComponent(origin) : ''), h: 0};
    }
    if (h === 'open.spotify.com') {
      const i = /^intl-[a-z-]+$/i.test(seg[0] || '') ? 1 : 0, t = seg[i], id = seg[i + 1] || '';
      if (!/^(track|album|playlist|episode|show|artist)$/.test(t || '') || !/^[A-Za-z0-9]{22}$/.test(id)) return null;
      return {kind: 'sp', src: 'https://open.spotify.com/embed/' + t + '/' + id + '?utm_source=generator', h: 152};
    }
    if (h === 'soundcloud.com' || h === 'www.soundcloud.com') {
      if (seg.length < 1) return null;
      return {kind: 'sc', src: 'https://w.soundcloud.com/player/?url=' + encodeURIComponent('https://soundcloud.com' + x.pathname) + '&auto_play=true&visual=false&show_comments=false&hide_related=true', h: 166};
    }
    return null;
  }
  const isSearchUrl = u => /^https:\/\/((www|m|music)\.)?youtube\.com\/(results|search)\b/i.test(u || '');   // a search page, not a track
  const hostOf = u => { try { return new URL(u).hostname.replace(/^www\./, ''); } catch (_) { return ''; } };
  const fmt = t => { t = Math.max(0, Math.floor(t || 0)); return Math.floor(t / 60) + ':' + String(t % 60).padStart(2, '0'); };
  const ic = n => typeof ydIco === 'function' ? ydIco(n) : '';
  const MI = n => (typeof MW_ICO !== 'undefined' && MW_ICO[n]) || '';   // the round-button icons of the PLAYER widget (widgets2.js)
  /* ---------- names instead of links ---------- */
  const urlish = t => { t = String(t || '').trim(); return !t || (!/\s/.test(t) && /^(https?:\/\/)?([a-z0-9-]+\.)+[a-z]{2,}(\/|$)/i.test(t)); };   // a title that is only a link (older versions saved the link as the title)
  const THUMB_OK = /^https:\/\/([\w-]+\.)*(ytimg\.com|ggpht\.com|sndcdn\.com|scdn\.co|spotifycdn\.com)\/[^\s"'<>]*$/i;
  const platOf = it => {
    const h = hostOf(it.url || '');
    if (/(^|\.)music\.youtube\.com$/.test(h)) return 'YouTube Music';
    if (/(^|\.)youtube\.com$/.test(h) || h === 'youtu.be') return 'YouTube';
    if (/(^|\.)spotify\.com$/.test(h)) return 'Spotify';
    if (/(^|\.)soundcloud\.com$/.test(h)) return 'SoundCloud';
    return it.platform && it.platform !== 'x' ? String(it.platform) : h;
  };
  function nameOf(it, i, video) {
    const t = String(it.title || '').trim(); if (t && !urlish(t)) return t;
    if (video) { try { const f = decodeURIComponent(new URL(it.url).pathname.split('/').pop() || ''); if (/\.(mp4|m4v|webm|ogv)$/i.test(f)) return f.replace(/\.[a-z0-9]+$/i, '').replace(/[_-]+/g, ' ').trim(); } catch (_) {} }
    return (video ? L('Відео', 'Video') : L('Трек', 'Track')) + ' ' + (i + 1);
  }
  const subOf = it => [it.author, platOf(it)].filter(Boolean).join(' · ');
  function thumbOf(it) {
    if (it.thumb && THUMB_OK.test(it.thumb)) return it.thumb;
    const e = embedFor(it.url, ''), m = e && e.kind === 'yt' ? /\/embed\/([\w-]{11})/.exec(e.src) : null;
    return m ? 'https://i.ytimg.com/vi/' + m[1] + '/mqdefault.jpg' : '';
  }
  window.ydHubUtil = {embedFor, isYt, isSearchUrl, hostOf, fmt, urlish, nameOf, thumbOf, subOf};   // for extras/tests

  const musicPl = () => state.userPlaylists[state.activePlaylistId];
  const videoPl = () => state.videoPlaylist;
  const curPl = () => state.mediaHub.mode === 'video' ? videoPl() : musicPl();
  const isVideo = () => state.mediaHub.mode === 'video';
  function curItem() {
    const pl = curPl(); if (!pl || !pl.items || !pl.items.length) return null;
    const idx = (pl.curIdx | 0) % pl.items.length;
    return {item: pl.items[idx], idx, total: pl.items.length, name: isVideo() ? L('Відео-шпалери', 'Video wallpapers') : (pl.name || '')};
  }
  const wantVol = () => (typeof state !== 'undefined' && state.mediaHub && typeof state.mediaHub.vol === 'number') ? Math.max(0, Math.min(100, state.mediaHub.vol)) : null;   // the YouTube volume the user chose: kept for every next track and after a restart
  const say = (u, e) => { if (typeof toast === 'function') toast(L(u, e)); };
  const useEmbed = () => state.mediaHub.embed !== 0 && !isVideo();
  let started = false;      // music: something was started from the tile (embedded frame or the browser)
  let frame = null, ytState = -1, ytInfo = {t: 0, d: 0, v: 50}, ytMuted = false, errRun = 0;
  let volDone = false, frameLoaded = false, loadSince = 0, loadT = 0, findingItem = null;   // volDone: the volume of the user was given to the NEW frame of a track; frameLoaded / loadSince / findingItem: for the loading line   // frame = the embedded player iframe (lives in #hubStage, paint() never rebuilds it); ytState: 1 playing, 2 paused, 0 ended

  function openMusic(url) {
    if (!/^https:\/\//i.test(url || '')) { say('Для музики потрібне посилання https://', 'Music needs an https:// link'); return; }
    fetch('/__music/open', {method: 'POST', headers: H, body: JSON.stringify({url})}).then(r => {
      if (r.status === 404) say('Потрібна нова збірка програми (Build.bat), щоб відкривати музику', 'Rebuild the app (Build.bat) to open music');
      else if (!r.ok) say('Це посилання не підтримується', 'This link is not supported');
      else { started = true; paint(); }
    }).catch(() => say('Не вдалося відкрити посилання', 'Could not open the link'));
  }
  window.ydOpenMusicUrl = openMusic;   // also used by the MUSIC tab (window.open is blocked on the wallpaper page)

  /* ---------- the wallpaper video (VIDEO tab): everything goes through state.mybg, so every monitor and the WALLPAPERS tab see the same values ---------- */
  const vidEl = () => { const v = document.querySelector('#myBg video'); return v && v.tagName === 'VIDEO' ? v : null; };
  const vRunning = () => !!(state.mybg && state.mybg.on && state.mybg.pl);
  const applyBg = () => { try { if (window.ydMyBgSync) window.ydMyBgSync(); else if (window.ydMyBgApply) window.ydMyBgApply(); } catch (_) {} };
  /* part 34: the volume bar is ALWAYS there. A YouTube frame / a video wallpaper: its own volume. A Spotify / SoundCloud frame cannot be steered from the page (it is another site), so the bar then
     drives the volume of the system player (the host's /__mediacmd, like the PLAYER tile). With nothing playing it sets the volume the NEXT track / video will start with. */
  const sysEmbed = () => { const e = (started && useEmbed() && frame) ? curEmbed() : null; return !!e && e.kind !== 'yt'; };
  let sysAt = 0, sysMuted = false;
  const sysVolNow = () => (state.mediaHub && typeof state.mediaHub.sysVol === 'number') ? state.mediaHub.sysVol : 50;
  const sysCmd = (c, v, force) => { const n = Date.now(); if (!force && n - sysAt < 120) return; sysAt = n; fetch('/__mediacmd?c=' + c + '&v=' + v, {method: 'POST', headers: H}).catch(() => {}); };
  function liveInfo() {   // time / length / volume of what is playing (a video wallpaper or the YouTube frame)
    if (sysEmbed()) return {t: 0, d: 0, v: sysVolNow(), muted: sysMuted};
    if (isVideo()) { const v = vidEl(), m = state.mybg || {}; return {t: v ? v.currentTime || 0 : 0, d: v && isFinite(v.duration) ? v.duration : 0, v: m.snd ? (m.vol == null ? 50 : m.vol) : 0, muted: !m.snd}; }
    const w = wantVol();
    return {t: ytInfo.t, d: ytInfo.d, v: (frame && started && ytState >= 0) || w == null ? ytInfo.v : w, muted: ytMuted};   // nothing playing: the volume the next track will get
  }
  function seekTo(t) {
    if (isVideo()) { const v = vidEl(); if (v && isFinite(v.duration)) v.currentTime = Math.max(0, Math.min(v.duration - 0.2, t)); }
    else ytCmd('seekTo', Math.max(0, t));
  }
  function setVol(p) {
    p = Math.max(0, Math.min(100, Math.round(p)));
    if (sysEmbed()) { if (state.mediaHub) state.mediaHub.sysVol = p; sysMuted = false; sysCmd('vol', p); }
    else if (isVideo()) { const m = state.mybg || (state.mybg = {}); m.vol = p; m.snd = p > 0 ? 1 : 0; applyBg(); }
    else { ytInfo.v = p; ytCmd('setVolume', p); if (state.mediaHub) state.mediaHub.vol = p; }
  }
  function toggleMute() {
    if (sysEmbed()) { sysMuted = !sysMuted; sysCmd('mute', 2, true); syncLive(); return; }
    if (isVideo()) { const m = state.mybg; m.snd = m.snd ? 0 : 1; if (m.snd && !m.vol) m.vol = 50; save(); applyBg(); paint(); return; }
    ytMuted = !ytMuted; ytCmd(ytMuted ? 'mute' : 'unMute'); syncLive();
  }
  /* the length of an item is learned when it plays (a service gives it only then); it is shown in the list afterwards */
  let saveT = 0;
  const later = () => { clearTimeout(saveT); saveT = setTimeout(() => { try { save(); paint(); } catch (_) {} }, 500); };
  function learnDur(d) {
    const c = curItem(); d = Math.round(d); if (!c || !(d > 0) || c.item.dur === d) return;
    c.item.dur = d; later();
  }

  /* ---------- names and covers from the service (oEmbed), once per link, one at a time, only while the tile is shown ---------- */
  const metaCache = new Map(); let metaBusy = false, metaRuns = 0;   // metaRuns: at most 60 questions to the services per start (a list of hundreds must not look like scraping)   // link -> {t, a, th}, or null when the service did not answer (not asked again until the next start)
  function oembed(u) {
    const e = embedFor(u, ''); if (!e) return '';
    if (e.kind === 'yt') { const m = /\/embed\/([\w-]{11})/.exec(e.src); return m ? 'https://www.youtube.com/oembed?format=json&url=' + encodeURIComponent('https://www.youtube.com/watch?v=' + m[1]) : ''; }
    if (e.kind === 'sp') { const m = /\/embed\/(\w+)\/(\w{22})/.exec(e.src); return m ? 'https://open.spotify.com/oembed?url=' + encodeURIComponent('https://open.spotify.com/' + m[1] + '/' + m[2]) : ''; }
    try { const x = new URL(e.src).searchParams.get('url'); return x ? 'https://soundcloud.com/oembed?format=json&url=' + encodeURIComponent(x) : ''; } catch (_) { return ''; }
  }
  const clean = (t, n) => typeof t === 'string' ? t.replace(/[\u0000-\u001f<>]/g, '').trim().slice(0, n) : '';
  function giveMeta(items, url, mm) {   // the same link twice in a list (or added again later): every row gets the name
    let ch = false;
    items.filter(x => x && x.url === url && !x.mt).forEach(x => {
      if (mm.t && urlish(x.title)) { x.title = mm.t; ch = true; }
      if (mm.a) { x.author = mm.a; ch = true; }
      if (mm.th) { x.thumb = mm.th; ch = true; }
      if (ch) x.mt = 1;
    });
    return ch;
  }
  function ensureMeta() {
    try {
      if (metaBusy || document.hidden || !ensureState() || (state.hidden && state.hidden.mediaHub)) return;
      const pl = curPl(); if (!pl || !pl.items) return;
      const need = pl.items.filter(x => x && x.url && !x.mt && oembed(x.url)); let ch = false;
      need.forEach(x => { const mm = metaCache.get(x.url); if (mm && giveMeta(pl.items, x.url, mm)) ch = true; });
      if (ch) later();
      const it = need.find(x => !x.mt && !metaCache.has(x.url)); if (!it || metaRuns >= 60) return;
      metaCache.set(it.url, null); metaBusy = true; metaRuns++;
      const ac = typeof AbortController === 'function' ? new AbortController() : null, to = setTimeout(() => { if (ac) ac.abort(); }, 8000);
      fetch(oembed(it.url), {credentials: 'omit', referrerPolicy: 'no-referrer', signal: ac ? ac.signal : undefined}).then(r => r.ok ? r.json() : Promise.reject()).then(j => {
        const mm = {t: clean(j && j.title, 160), a: clean(j && j.author_name, 80), th: (j && typeof j.thumbnail_url === 'string' && THUMB_OK.test(j.thumbnail_url)) ? j.thumbnail_url : ''};
        metaCache.set(it.url, mm); if (giveMeta(pl.items, it.url, mm)) later();
      }).catch(() => {}).then(() => { clearTimeout(to); metaBusy = false; setTimeout(ensureMeta, 600); });
    } catch (_) { metaBusy = false; }
  }

  /* ---------- a liked track is only a name: the host finds its YouTube video (yt-dlp "ytsearch1:", nothing is downloaded), then it plays inside the tile like any other link ---------- */
  let findBusy = false, findOff = '', findRuns = 0; const findTried = new Set();   // findOff: why no more questions this session ('old' = the host has no /__yt/find yet, 'no-ytdlp' = yt-dlp is not installed yet)
  function queryOf(it) { try { const x = new URL(it.url), q = x.searchParams.get('q') || x.searchParams.get('search_query'); if (q) return q; } catch (_) {} return String(it.title || ''); }
  function resolve(it, manual) {
    const q = clean(queryOf(it), 150).replace(/["\\]/g, ' ').trim();
    if (q.length < 2) return Promise.resolve(false);
    if (findOff === 'old') { if (manual) say('Щоб знаходити треки за назвою, потрібна нова збірка програми (Build.bat)', 'To find tracks by name the program needs a rebuild (Build.bat)'); return Promise.resolve(false); }
    if (findOff === 'no-ytdlp') { if (manual) say('Потрібен yt-dlp: постав будь-яке YouTube-відео на шпалери, і він завантажиться один раз', 'yt-dlp is needed: put any YouTube video on the wallpaper once and it gets downloaded'); return Promise.resolve(false); }
    findBusy = true;
    return fetch('/__yt/find', {method: 'POST', headers: H, body: JSON.stringify({q})}).then(r => r.status === 404 ? 'old' : r.json()).then(j => {
      if (j === 'old') { findOff = 'old'; if (manual) say('Щоб знаходити треки за назвою, потрібна нова збірка програми (Build.bat)', 'To find tracks by name the program needs a rebuild (Build.bat)'); return false; }
      if (j && j.ok && /^[\w-]{11}$/.test(j.id || '')) {
        it.url = 'https://www.youtube.com/watch?v=' + j.id; it.platform = 'YouTube'; delete it.mt;   // from now on it is an exact link: it plays at once, also in the MUSIC tab
        if (j.dur > 0) it.dur = j.dur | 0;
        const a = clean(j.author, 80); if (a) it.author = a;
        later(); return true;
      }
      if (j && j.err === 'no-ytdlp') { findOff = 'no-ytdlp'; if (manual) say('Потрібен yt-dlp: постав будь-яке YouTube-відео на шпалери, і він завантажиться один раз', 'yt-dlp is needed: put any YouTube video on the wallpaper once and it gets downloaded'); }
      else if (manual) say('Не знайшов цей трек на YouTube', 'Could not find this track on YouTube');
      return false;
    }).catch(() => { if (manual) say('Не вдалося знайти трек', 'Could not look the track up'); return false; }).then(ok => { findBusy = false; return ok; });
  }
  function ensureFind() {   // in the background, one by one: when a liked track is pressed it is usually found already (at most 12 per start)
    try {
      if (findBusy || findOff || findRuns >= 12 || document.hidden || isVideo() || typeof HOST === 'undefined' || !HOST || !ensureState() || (state.hidden && state.hidden.mediaHub)) return;
      const pl = curPl(); if (!pl || !pl.items) return;
      const it = pl.items.find(x => x && isSearchUrl(x.url) && !findTried.has(queryOf(x))); if (!it) return;
      findTried.add(queryOf(it)); findRuns++;
      resolve(it, false).then(() => setTimeout(ensureFind, 1200));
    } catch (_) { findBusy = false; }
  }

  /* ---------- a YouTube video becoming the wallpaper: the percent of the download is shown here, with CANCEL (the WALLPAPERS card applies the file when it is ready) ---------- */
  let dl = null, dlT = 0;
  const DLMSG = {installing: ['Завантажую yt-dlp (одноразово)…', 'Downloading yt-dlp (once)…'], 'installing-ffmpeg': ['Завантажую ffmpeg (одноразово, понад 100 МБ)…', 'Downloading ffmpeg (once, over 100 MB)…'], updating: ['Оновлюю yt-dlp…', 'Updating yt-dlp…']};
  const DLERR = {busy: ['Вже щось завантажується', 'A download is already running'], 'no-ytdlp': ['Не вдалося отримати yt-dlp (потрібен інтернет і github.com)', 'Could not get yt-dlp (needs the internet and github.com)'], signin: ['YouTube просить підтвердити, що ти не бот. Спробуй інше відео', 'YouTube asks to confirm you are not a bot. Try another video'], 'no-js': ['YouTube просить Deno або Node.js для цього відео', 'YouTube wants Deno or Node.js for this video'], 'too-big': ['Відео завелике (понад 1,5 ГБ)', 'The video is too big (over 1.5 GB)'], 'bad-checksum': ['Контрольна сума yt-dlp не збіглась, спробуй пізніше', 'The yt-dlp checksum did not match, try later']};
  const dlText = () => dl.msg && DLMSG[dl.msg] ? L(DLMSG[dl.msg][0], DLMSG[dl.msg][1]) + (dl.pct ? ' ' + dl.pct + '%' : '') : dl.pct ? L('Завантажую відео для шпалер… ', 'Downloading the wallpaper video… ') + dl.pct + '%' : L('Готую завантаження…', 'Getting ready…');
  function dlDraw() { const b = $('hubDlBar'), t = $('hubDlTxt'); if (!b || !t) { paint(); return; } b.style.width = dl.pct + '%'; t.textContent = dlText(); }
  function dlTick() {
    clearTimeout(dlT);
    fetch('/__yt/status', {headers: H, cache: 'no-store'}).then(r => r.ok ? r.json() : Promise.reject()).then(j => {
      if (!dl) return;
      if (j.st === 'run') { dl.pct = Math.max(0, Math.min(100, j.pct | 0)); dl.msg = String(j.msg || ''); dlDraw(); dlT = setTimeout(dlTick, 600); return; }
      const e = j.st === 'err' ? String(j.msg || 'failed') : '';
      dl = null;
      if (e && e !== 'cancelled') say(DLERR[e] ? DLERR[e][0] : 'Не вдалося завантажити відео', DLERR[e] ? DLERR[e][1] : 'Could not download the video');
      paint();
    }).catch(() => { dl = null; paint(); });
  }
  function dlStart() { dl = {pct: 0, msg: ''}; dlTick(); }
  function dlCancel() { fetch('/__yt/cancel', {method: 'POST', headers: H}).catch(() => {}); }

  /* ---------- what is playing right now (for the icon of the one round play / pause button) ---------- */
  function curEmbed() { const c = isVideo() ? null : curItem(); return c ? embedFor(c.item.url, location.origin) : null; }
  function isPlaying() {
    if (isVideo()) return vRunning() && !(state.mybg && state.mybg.hp);
    if (!started) return false;
    const em = frame ? curEmbed() : null;
    if (em) return em.kind === 'yt' ? ytState === 1 : true;   // Spotify / SoundCloud: the frame is open, the button stops it
    return typeof MD !== 'undefined' && !!MD.ok && MD.st === 4;   // the browser way: what the real player says
  }

  function startItem(idx) {
    const pl = curPl(); if (!pl || !pl.items || !pl.items[idx]) return;
    pl.curIdx = idx; save();
    if (isVideo()) { videoGo(idx); paint(); return; }
    playCur(); paint();
  }
  function videoGo(idx) {
    const it = videoPl().items[idx]; if (!it) return;
    if (!window.ydVideoPlay) { say('Потрібна вкладка шпалер (mybg.js)', 'The wallpapers module is missing'); return; }
    if (state.mybg && state.mybg.hp) state.mybg.hp = 0;   // a new video always starts playing, also after PAUSE
    if (ydVideoPlay(idx)) { const direct = window.ydVideoUrl && ydVideoUrl(it.url); if (direct) say('Відео-шпалери увімкнено', 'Video wallpaper is on'); else dlStart(); }   // a YouTube link: the percent is shown in the tile (part 22)
    else if (!window.ydVideoOk || !ydVideoOk(it.url)) say('Для відео-шпалер потрібне посилання YouTube або пряме посилання на файл mp4 / webm', 'Video wallpapers need a YouTube link or a direct link to an mp4 / webm file');
    else if (typeof HOST !== 'undefined' && !HOST) say('Відео-шпалери працюють лише в окремій програмі (хості)', 'Video wallpapers work only in the standalone program (host)');
    else say('Зараз йде інше завантаження, спробуй за мить', 'Another download is running, try again in a moment');
  }
  function playCur() {
    const c = curItem(); if (!c) { say('Плейлист порожній', 'The playlist is empty'); return; }
    if (isVideo()) { videoGo(c.idx); return; }
    const url = c.item.url;
    if (useEmbed() && embedFor(url, location.origin)) { started = true; errRun = 0; return; }   // plays inside the tile
    if (isSearchUrl(url)) {   // a liked track: only a name. The host finds the video, then it plays right here; no browser window opens (part 22)
      findingItem = c.item; syncLive();
      resolve(c.item, true).then(ok => { if (findingItem === c.item) findingItem = null; const n = curItem(); if (ok && n && n.item === c.item) { started = true; errRun = 0; } paint(); });
      return;
    }
    openMusic(url);   // some other link that cannot be embedded: only the default browser can play it
  }
  function step(d) {
    const pl = curPl(); if (!pl || !pl.items || !pl.items.length) return;
    pl.curIdx = (((pl.curIdx | 0) + d) % pl.items.length + pl.items.length) % pl.items.length;
    save();
    const running = isVideo() ? vRunning() : started;
    if (running) playCur();   // something is already running: the new item starts at once
    paint();
  }
  function togglePlay() {
    const c = curItem(); if (!c) { say('Плейлист порожній', 'The playlist is empty'); return; }
    if (isVideo()) {
      if (!vRunning()) { playCur(); paint(); return; }
      state.mybg.hp = state.mybg.hp ? 0 : 1; save(); applyBg(); paint(); return;   // the video freezes / goes on, on every monitor
    }
    if (!started) { playCur(); paint(); return; }
    if (!useEmbed() || !frame) { if (typeof mwKey === 'function') mwKey('play'); return; }   // started in the browser: the media key
    if (/youtube/.test(frame.src)) { ytCmd(ytState === 1 ? 'pauseVideo' : 'playVideo'); return; }
    started = false; paint();   // Spotify / SoundCloud cannot be paused from outside: the button closes the frame
  }

  /* ---------- the embedded player: one iframe in #hubStage, replaced only when the track changes ---------- */
  function stage() {
    const st = $('hubStage'); if (!st) return;
    const em = (started && useEmbed()) ? curEmbed() : null;
    if (!em) { if (frame) { frame.remove(); frame = null; } st.hidden = true; st.className = 'hub-stage'; delete st.dataset.src; ytState = -1; return; }
    st.hidden = false; st.className = 'hub-stage k-' + em.kind;   // k-yt: only the sound is wanted, the picture is kept out of sight (wx.css)
    if (st.dataset.src === em.src && frame) return;
    if (frame) frame.remove();
    ytState = -1; ytInfo = {t: 0, d: 0, v: wantVol() != null ? wantVol() : ytInfo.v}; volDone = false; frameLoaded = false; loadSince = 0; st.dataset.src = em.src;
    frame = document.createElement('iframe'); frame.title = 'player'; frame.setAttribute('allow', 'autoplay; encrypted-media; fullscreen'); frame.setAttribute('referrerpolicy', 'strict-origin-when-cross-origin'); frame.setAttribute('allowfullscreen', '');
    if (em.kind !== 'yt') frame.style.height = em.h + 'px';
    frame.onload = () => { frameLoaded = true; if (em.kind === 'yt') { try { frame.contentWindow.postMessage(JSON.stringify({event: 'listening', id: 1, channel: 'widget'}), '*'); } catch (_) {} } syncLive(); };   // yt: so that the state, the time and the end of a track reach us
    frame.src = em.src; st.append(frame);
  }
  function ytCmd(fn, arg) { try { frame.contentWindow.postMessage(JSON.stringify({event: 'command', func: fn, args: arg == null ? '' : [arg]}), '*'); } catch (_) {} }
  /* what is taking time right now (shown as a spinner line under the title, on the play button and in the row): looking a liked track up, a track / frame loading, buffering, a video wallpaper loading */
  function loadInfo() {
    if (isVideo()) {
      if (dl) return '';   // the download has its own bar
      const v = vidEl(); return v && vRunning() && !(state.mybg && state.mybg.hp) && v.readyState < 3 && !v.error ? L('Завантажую відео…', 'Loading the video…') : '';
    }
    const c = curItem(); if (findingItem && c && c.item === findingItem) return L('Шукаю трек…', 'Looking the track up…');
    const em = (started && useEmbed() && frame) ? curEmbed() : null; if (!em) return '';
    if (em.kind === 'yt') return (ytState === 1 || ytState === 2) ? '' : ytState === 3 ? L('Буферизація…', 'Buffering…') : L('Завантажую трек…', 'Loading the track…');
    return frameLoaded ? '' : L('Завантажую…', 'Loading…');
  }
  function syncLoad() {
    let t = loadInfo(); if (t) { if (!loadSince) loadSince = Date.now(); if (Date.now() - loadSince > 10000) t += ' ' + L('Довго… перевір інтернет', 'Taking long… check the internet'); } else loadSince = 0;
    const lb = $('hubLoad'); if (lb) { lb.hidden = !t; if (lb.lastChild) lb.lastChild.textContent = t; }
    const on = !!t || !!dl, pb = $('hubPlay'); if (pb) pb.classList.toggle('ld', on);
    const row = document.querySelector('#mediaHubWidget .hub-item.cur'); if (row) row.classList.toggle('ld', on);
    if (on && !loadT) loadT = setInterval(syncLive, 700); else if (!on && loadT) { clearInterval(loadT); loadT = 0; }   // the "taking long" note and the end of loading are noticed even when no message comes
  }
  function syncLive() {
    syncLoad();   // the icon of the play button, the time and the volume follow the player without a repaint
    const b = $('hubPlay'); if (b) { const pl = isPlaying(); if (b._p !== pl) { b._p = pl; b.innerHTML = MI(pl ? 'pause' : 'play'); } }
    const i = liveInfo();
    const seek = $('hubSeek'); if (seek && document.activeElement !== seek) { seek.value = i.d ? Math.round(i.t / i.d * 1000) : 0; if (typeof mwFill === 'function') mwFill(seek, seek.value / 10); }
    const pos = $('hubPos'), len = $('hubLen'); if (pos && document.activeElement !== seek) pos.textContent = fmt(i.t); if (len) len.textContent = fmt(i.d);
    const vr = $('hubVolR'); if (vr && document.activeElement !== vr) { const v = i.muted ? 0 : i.v; vr.value = v; if (typeof mwFill === 'function') mwFill(vr, v); const vt = $('hubVolT'); if (vt) vt.textContent = Math.round(v) + '%'; }
    const mb = $('hubMute'); if (mb && mb._m !== !!i.muted) { mb._m = !!i.muted; mb.innerHTML = MI(i.muted ? 'mute' : 'vol'); mb.classList.toggle('is-muted', !!i.muted); }
  }
  /* YouTube tells the page about its state: the end of a track starts the next one, a video that cannot be embedded is skipped */
  window.addEventListener('message', e => {
    try {
      if (!frame || e.source !== frame.contentWindow || typeof e.data !== 'string' || e.origin.indexOf('youtube') < 0) return;
      const d = JSON.parse(e.data), was = ytState;
      if (d.event === 'onError') {
        errRun++; const pl = curPl();
        if (pl && pl.items && pl.items.length > 1 && errRun < pl.items.length) { say('Цей трек не можна відтворити тут, вмикаю наступний', 'This track cannot be played here, starting the next one'); step(1); }
        else { say('Цей трек не можна відтворити тут', 'This track cannot be played here'); started = false; paint(); }
        return;
      }
      if (!volDone && (d.event === 'infoDelivery' || d.event === 'initialDelivery' || d.event === 'onStateChange')) { const wv = wantVol(); if (wv != null) { ytInfo.v = wv; ytCmd('setVolume', wv); } if (ytMuted) ytCmd('mute'); }   // every NEW frame starts at its own 100%: give it the volume of the user (repeated until it plays: a command sent before the player is ready is lost)
      if (d.event === 'onStateChange' && typeof d.info === 'number') { ytState = d.info; if (ytState === 1) volDone = true; }
      else if ((d.event === 'infoDelivery' || d.event === 'initialDelivery') && d.info) {
        const i = d.info;
        if (typeof i.playerState === 'number') { ytState = i.playerState; if (ytState === 1) volDone = true; }
        if (typeof i.currentTime === 'number') ytInfo.t = i.currentTime;
        if (typeof i.duration === 'number' && i.duration > 0) { ytInfo.d = i.duration; learnDur(i.duration); }
        if (typeof i.volume === 'number' && (volDone || wantVol() == null)) ytInfo.v = i.volume;
        if (typeof i.muted === 'boolean' && volDone) ytMuted = i.muted;
        const vd = i.videoData, c = curItem();
        if (vd && c && typeof vd.title === 'string' && urlish(c.item.title)) { c.item.title = clean(vd.title, 160); if (typeof vd.author === 'string' && !c.item.author) c.item.author = clean(vd.author, 80); later(); }
      } else return;
      if (ytState === 1) errRun = 0;
      if (ytState === 0 && was !== 0) { const pl = curPl(); if (pl && pl.items && pl.items.length > 1) { step(1); return; } }
      syncLive();
    } catch (_) {}
  });

  /* ---------- the view (pure: a model in, html out, so it can be tested without a browser) ---------- */
  function view(m) {
    const play = m.playing, head = `<div class="pw-head panel-head"><span>// ${L('МЕДІА-ХАБ', 'MEDIA HUB')}</span><span class="panel-code">${m.music ? 'AUDIO' : 'VIDEO'}</span></div>
      <div class="hub-mode-row"><button type="button" class="hub-mode-tab${m.music ? ' active' : ''}" data-m="music">${L('Музика', 'Music')}</button><button type="button" class="hub-mode-tab${m.music ? '' : ' active'}" data-m="video">${L('Відео', 'Video')}</button></div>${m.music && m.pls && m.pls.length > 1 ? `<select class="hub-pl" aria-label="${L('Плейлист', 'Playlist')}" title="${L('Який плейлист грає зараз', 'Which playlist plays now')}">${m.pls.map(p => `<option value="${esc(p.id)}"${p.cur ? ' selected' : ''}>${esc(p.name)} (${p.n})</option>`).join('')}</select>` : ''}`;
    const tl = m.tl ? `<div class="mw-tl hub-tl${m.live ? '' : ' off'}"${m.live ? '' : ` title="${L('Перемотка працює, коли щось грає', 'Seeking works while something plays')}"`}><button type="button" class="mw-skip-btn" data-a="rew"${m.live ? '' : ' disabled'} title="${L('Назад на 10 сек', 'Back 10 s')}" aria-label="-10s"><span class="mw-sec">-10</span></button><span id="hubPos">0:00</span><input id="hubSeek" class="mw-range" type="range" min="0" max="1000" value="0" aria-label="Seek"${m.live ? '' : ' disabled'}><span id="hubLen">0:00</span><button type="button" class="mw-skip-btn" data-a="fwd"${m.live ? '' : ' disabled'} title="${L('Вперед на 10 сек', 'Forward 10 s')}" aria-label="+10s"><span class="mw-sec">+10</span></button></div>` : '';
    const vol = m.vol ? `<div class="mw-vol hub-vol"${m.sys ? ` title="${L('Гучність системного плеєра: Spotify / SoundCloud у вікні сам не віддає керування', 'Volume of the system player: a Spotify / SoundCloud frame cannot be steered from here')}"` : ''}><button type="button" id="hubMute" class="mw-mute-btn" data-a="mute" title="${L('Вимкнути / увімкнути звук', 'Mute / unmute')}" aria-label="Mute">${MI('vol')}</button><input id="hubVolR" class="mw-range" type="range" min="0" max="100" value="50" aria-label="Volume"><span id="hubVolT">50%</span></div>` : '';
    const playTitle = m.stopOnly && play ? L('Зупинити', 'Stop') : L('Плей / Пауза', 'Play / pause');
    const ctl = `<div class="mw-ctl hub-ctl">
        <button type="button" class="mw-btn mw-pn" data-a="prev" title="${L('Попередній', 'Previous')}" aria-label="Previous">${MI('prev')}</button>
        <button type="button" id="hubPlay" class="mw-big" data-a="play" title="${playTitle}" aria-label="Play / pause">${MI(play ? 'pause' : 'play')}</button>
        <button type="button" class="mw-btn mw-pn" data-a="next" title="${L('Наступний', 'Next')}" aria-label="Next">${MI('next')}</button>
        ${m.music ? '' : `<button type="button" class="mw-btn" data-a="loop" title="${m.loop === 'single' ? L('Повтор: одне й те саме', 'Repeat: the same one') : L('Повтор: весь список', 'Repeat: whole list')}" aria-label="Repeat">${ic(m.loop === 'single' ? 'loopOne' : 'loopAll')}</button>`}
      </div>`;
    const rows = m.items.length ? m.items.map((it, i) => {
      const th = it.thumb ? `<span class="hub-th"><img src="${esc(it.thumb)}" alt="" loading="lazy" referrerpolicy="no-referrer"></span>` : '';
      return `<div class="hub-item${it.cur ? ' cur' : ''}"><div class="hub-row" role="button" tabindex="0" data-i="${i}"><span class="hub-n">${it.cur && play ? ic('play') : i + 1}</span>${th}<span class="hub-t"><b>${esc(it.title)}</b><small>${esc(it.sub)}</small></span><span class="hub-d">${it.dur ? fmt(it.dur) : ''}</span></div></div>`;
    }).join('') : `<button type="button" class="hub-empty">${m.music ? L('+ Додати музику', '+ Add music') : L('+ Додати відео', '+ Add videos')}</button>`;
    const cover = m.cover ? `<img src="${esc(m.cover)}" alt="" referrerpolicy="no-referrer">` : ic(m.music ? 'note' : 'film');
    const body = `<div class="mw-body"><div class="mw-album">${cover}</div><div class="mw-main"><div class="mw-track">${esc(m.title)}</div><div class="mw-artist">${esc(m.sub)}</div><div id="hubLoad" class="hub-load" hidden><i></i><span></span></div></div></div>
      ${tl}<div class="mw-row">${ctl}${vol}</div>${m.dl ? `<div class="hub-dl"><div class="hub-dl-bar"><i id="hubDlBar" style="width:${m.dlPct | 0}%"></i></div><div class="hub-dl-row"><span id="hubDlTxt">${esc(m.dl)}</span><button type="button" class="hub-dlx" data-a="dlx">${L('СКАСУВАТИ', 'CANCEL')}</button></div></div>` : ''}${m.vsw ? `<button type="button" class="hub-vsw ${m.vsw}" data-a="vsw" aria-pressed="${m.vsw === 'on'}" title="${m.vsw === 'on' ? L('Прибрати відео зі шпалер: повернуться звичайні шпалери. Відео не видаляється', 'Take the video off the wallpaper: the usual wallpapers come back. The video is kept') : L('Знову поставити відео на шпалери', 'Put the video on the wallpaper again')}">${m.vsw === 'on' ? L('ВИМКНУТИ ВІДЕО-ШПАЛЕРИ', 'SWITCH VIDEO WALLPAPER OFF') : L('УВІМКНУТИ ВІДЕО-ШПАЛЕРИ', 'SWITCH VIDEO WALLPAPER ON')}</button>` : ''}<div class="hub-list" role="list">${rows}</div>`;
    return {head, body};
  }
  window.ydHubView = view;
  window.ydHubPaint = () => { try { paint(); } catch (_) {} };   // part 33: MY WALLPAPERS adds ready videos to the video list and asks the tile to redraw

  function model() {
    const music = !isVideo(), pl = curPl(), c = curItem(), em = (started && useEmbed() && frame) ? curEmbed() : null, vid = !music && vRunning();
    const items = ((pl && pl.items) || []).map((it, i) => ({title: nameOf(it, i, !music), sub: subOf(it), dur: it.dur | 0, thumb: thumbOf(it), cur: !!c && c.idx === i}));
    const cur = c ? items[c.idx] : null;
    return {music, pls: music ? Object.keys(state.userPlaylists).map(id => ({id, name: state.userPlaylists[id].name, n: (state.userPlaylists[id].items || []).length, cur: id === state.activePlaylistId})) : [], items, playing: isPlaying(), tl: true, vol: true, live: (!!em && em.kind === 'yt') || vid, sys: sysEmbed(), stopOnly: !!em && em.kind !== 'yt', loop: videoPl().loop === 'single' ? 'single' : 'all',
      title: cur ? cur.title : L('Плейлист порожній', 'Playlist is empty'), sub: cur ? cur.sub : '', cover: cur ? cur.thumb : '',
      dl: dl ? dlText() : '', dlPct: dl ? dl.pct : 0,
      vsw: !music && !!(state.mybg && (state.mybg.f || state.mybg.u || state.mybg.w)) ? (state.mybg.on ? 'on' : 'off') : ''};   // part 22: the video wallpaper can be switched off (the usual wallpapers come back) and on again
  }

  let paintLater = false;
  function paint() {
    const root = $('mediaHubWidget'); if (!root || !ensureState()) return;
    const ae = document.activeElement; if (ae && ae.tagName === 'INPUT' && root.contains(ae)) { paintLater = true; return; }   // a slider is being dragged: rebuilding the tile now would drop it; it is repainted when the finger / mouse is released (part 27)
    paintLater = false;
    if (!$('hubStage')) { root.innerHTML = '<div class="w2-inner hub-inner"><div id="hubTop"></div><div id="hubStage" class="hub-stage" hidden></div><div id="hubBody"></div></div>'; frame = null; }
    stage();   // before the view: the timeline and the volume exist only while a YouTube frame is open (or a video wallpaper plays)
    const v = view(model());
    $('hubTop').innerHTML = v.head; $('hubBody').innerHTML = v.body;
    $('hubTop').querySelectorAll('.hub-mode-tab').forEach(b => b.onclick = e => { e.stopPropagation(); if (state.mediaHub.mode !== b.dataset.m) { state.mediaHub.mode = b.dataset.m; started = false; save(); paint(); } });
    const plSel = $('hubTop').querySelector('.hub-pl');
    if (plSel) { plSel.onclick = e => e.stopPropagation(); plSel.onchange = e => { e.stopPropagation(); if (state.userPlaylists[plSel.value]) { state.activePlaylistId = plSel.value; started = false; save(); paint(); } }; }   // another playlist from the tile itself (the same choice as in the MUSIC tab)
    const B = $('hubBody'), add = B.querySelector('.hub-empty'); root.classList.toggle('hub-nol', state.mediaHub.ls === 0);
    if (add) add.onclick = e => { e.stopPropagation(); if (document.body.classList.contains('move-mode')) return; if (!editorOpen) setEditor(true); setTimeout(() => { const b = document.querySelector('.editor-tab[data-tab="' + (isVideo() ? 'style' : 'music') + '"]'); if (b) b.click(); }, 60); };
    B.querySelectorAll('.mw-ctl button').forEach(b => b.onclick = e => {
      e.stopPropagation(); const a = b.dataset.a;
      if (a === 'play') togglePlay(); else if (a === 'next') step(1); else if (a === 'prev') step(-1);
      else if (a === 'loop') { videoPl().loop = videoPl().loop === 'single' ? 'all' : 'single'; save(); if (window.ydMyBgApply) ydMyBgApply(); paint(); }
    });
    const dlx = B.querySelector('.hub-dlx'); if (dlx) dlx.onclick = e => { e.stopPropagation(); dlx.disabled = true; dlCancel(); };
    const vsw = B.querySelector('.hub-vsw'); if (vsw) vsw.onclick = e => { e.stopPropagation(); state.mybg.on = state.mybg.on ? 0 : 1; save(); applyBg(); paint(); };   // the same switch as in WALLPAPERS: the file stays, only the layer goes away / comes back
    B.querySelectorAll('.hub-tl button').forEach(b => b.onclick = e => { e.stopPropagation(); seekTo(liveInfo().t + (b.dataset.a === 'fwd' ? 10 : -10)); });
    const mu = $('hubMute'); if (mu) mu.onclick = e => { e.stopPropagation(); toggleMute(); };
    const sk = $('hubSeek'), vr = $('hubVolR');
    if (sk) { sk.oninput = () => { const p = $('hubPos'); if (p) p.textContent = fmt(liveInfo().d * sk.value / 1000); }; sk.onchange = () => { seekTo(liveInfo().d * sk.value / 1000); sk.blur(); if (paintLater) paint(); }; }
    if (vr) { vr.oninput = () => { setVol(+vr.value); const t = $('hubVolT'); if (t) t.textContent = vr.value + '%'; if (typeof mwFill === 'function') mwFill(vr, +vr.value); syncLive(); }; vr.onchange = () => { if (sysEmbed()) sysCmd('vol', +vr.value, true); save(); vr.blur(); if (paintLater) paint(); }; }
    B.querySelectorAll('.hub-row').forEach(r => { const go = e => { e.stopPropagation(); startItem(+r.dataset.i); }; r.onclick = go; r.onkeydown = e => { if (e.key === 'Enter' || e.key === ' ') { e.preventDefault(); go(e); } }; });
    syncLive();
    setTimeout(ensureMeta, 300); setTimeout(ensureFind, 1500);
  }

  window.ydRenderMediaHub = paint;
  /* playlists are edited in other tabs: refresh the tile when they change (cheap check, only while the tile is shown) */
  let sig = '';
  setInterval(() => {
    try {
      if (document.hidden || !ensureState() || (state.hidden && state.hidden.mediaHub)) return;
      const p = curPl(), m = state.mybg || {}, s = state.mediaHub.mode + '|' + state.activePlaylistId + '|' + (p && p.items ? p.items.length : 0) + '|' + (p ? p.curIdx | 0 : 0) + '|' + (p && p.items ? p.items.map(i => i.url + '~' + (i.title || '') + '~' + (i.dur | 0) + '~' + (i.thumb ? 1 : 0)).join(',') : '') + '|' + (state.uiLang || '') + '|' + (isPlaying() ? 1 : 0) + '|' + (videoPl().loop || '') + '|' + (m.on ? 1 : 0) + (m.pl ? 1 : 0) + (m.hp ? 1 : 0);
      if (s !== sig) { sig = s; paint(); }
    } catch (_) {}
  }, 2500);
  /* the video wallpaper moves on its own: the time bar follows it (half a second, only in the VIDEO tab and only while the tile is shown) */
  setInterval(() => {
    try {
      if (document.hidden || !ensureState() || !isVideo() || (state.hidden && state.hidden.mediaHub) || !vidEl()) return;
      const v = vidEl(); if (isFinite(v.duration) && v.duration > 0) learnDur(v.duration);
      syncLive();
    } catch (_) {}
  }, 500);
  const go = () => setTimeout(() => { try { paint(); if (typeof HOST !== 'undefined' && HOST) fetch('/__yt/status', {headers: H, cache: 'no-store'}).then(r => r.ok ? r.json() : null).then(j => { if (j && j.st === 'run' && !dl) { dl = {pct: j.pct | 0, msg: String(j.msg || '')}; dlTick(); paint(); } }).catch(() => {}); } catch (_) {} }, 900);   // the page was reloaded while a video was downloading
  if (document.readyState === 'loading') document.addEventListener('DOMContentLoaded', go); else go();
})();
