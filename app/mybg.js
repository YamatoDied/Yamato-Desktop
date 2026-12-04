/* ===========================================================================================================================================
   mybg.js - Release 1.3 part 3: YOUR OWN picture / GIF / video as the wallpaper background.

   state.mybg = {on, f, fit, dim, bl}: on = 0/1, f = the file name in the host's media folder (bg_<number>.<ext>, %LOCALAPPDATA%\YamatoDesktop\media),
   fit = 0 fill (cover) / 1 whole picture (contain) / 2 stretch, dim = darkening %, bl = blur px.
   - The page cannot read a path on the disk, so the chosen file is SENT to the host (POST /__bg/up, nothing leaves the computer) and shown from
     http://127.0.0.1:<port>/media/<name>. Only one file is kept: a new one replaces the old one (GET /__bg/del).
   - Supported: jpg, png, webp, gif, bmp, mp4 / m4v, webm, ogv (what Edge plays). A video is muted, loops, and is paused while the picture is
     closed (document.hidden is overridden by mega.js) or the page is in the paused mode (html.yd-paused).
   - While it is on, the live scene is unmounted (scenes.js ydScSync asks ydMyBgOn), so no hidden animation eats the processor.
   - Works only with the standalone host (HOST); the card says so otherwise.
   - Part 10: FIT also works for a web wallpaper (it is drawn at 1920x1080 and scaled: whole = letterbox, stretch = fill both ways; fill = the page gets the real screen size,
     as in Wallpaper Engine), a picture shown WHOLE gets a blurred copy of itself behind it (no black bars), the card shows what is in use, takes a dropped file and has a
     YouTube block for Windows too (host: YtLib in YamatoHost.cs).
   =========================================================================================================================================== */
(function () {
  'use strict';
  const escH = s => String(s == null ? '' : s).replace(/[&<>"']/g, c => ({'&': '&amp;', '<': '&lt;', '>': '&gt;', '"': '&quot;', "'": '&#39;'}[c]));   // part 27: names / titles / artists come from outside (a video title, a playing track) and must never become HTML
  const L = (u, e) => state.uiLang === 'UA' ? u : e;
  const VID = /\.(mp4|m4v|webm|ogv)$/i, OKX = /^(jpe?g|png|webp|gif|bmp|mp4|m4v|webm|ogv)$/i, MAX = 1.5 * 1024 * 1024 * 1024;
  const M = () => state.mybg || (state.mybg = {on: 0, f: '', w: '', wt: '', wf: '', wp: {}, fit: 0, dim: 0, bl: 0});
  let mbTab = 'yt';   // part 33: the tab of the MY WALLPAPERS card that was open last
  let ytPl = false, ytPlNext = false;   // a YouTube download that was started from the video playlist
  let layer = null, media = null, curF = '', watch = 0, st = null, bar = null, barI = null, srcImg = null, soft = 0, lowT = 0, lastFit = -1;
  /* Release 1.4 part 11: SETTINGS PER MONITOR (state.mons, see mons.js). eff(k) = the value of THIS monitor (dim / bl / fit) or, when it has none (-1), the general one from this card.
     soundHere() = only ONE monitor plays the sound (state.mons.snd, the primary one by default): every monitor is its own page with its own copy of the video, and with the sound on all of them
     the same video played twice, a little out of step (the "doubling"). A monitor that is paused never plays. */
  const MO = () => (state.mons && state.mons.m && state.mons['m'][MON]) || {};
  const eff = k => { const v = MO()[k]; return (v == null || v < 0) ? M()[k] : v; };
  const soundHere = () => !!M().snd && ((state.mons ? state.mons.snd | 0 : 0) === (MON | 0)) && !MO().p;
  window.ydSoundHere = soundHere;
  window.ydMyBgOn = () => !!(state.mybg && state.mybg.on && (state.mybg.f || state.mybg.w || state.mybg.u));   // part 5: a file of the media folder OR an imported Wallpaper Engine wallpaper (weimport.js)

  /* 1.5: BLACK BARS THAT ARE PART OF THE VIDEO (a 4:3 clip inside a 16:9 file, like many old music videos). In FILL mode the host finds once where the real
     picture is (GET /__bg/crop: ffmpeg cropdetect on a few seconds, cached next to the file) and the video is enlarged so that the bars fall outside the screen.
     Nothing is re-encoded: only the size and the place of the <video> change. */
  let cropKey = '', crop = null;
  function cropApply() {
    if (!media) return;
    const s0 = media.style;
    if (!crop || !layer) { if (media._crp) { s0.inset = s0.width = s0.height = s0.left = s0.top = s0.objectFit = ''; media._crp = 0; } return; }
    const R = layer.getBoundingClientRect(); if (!R.width || !R.height) return;
    const k = Math.max(R.width / crop.w, R.height / crop.h);
    s0.inset = 'auto'; s0.objectFit = 'fill';
    s0.width = (crop.W * k).toFixed(1) + 'px'; s0.height = (crop.H * k).toFixed(1) + 'px';
    s0.left = (R.width / 2 - (crop.x + crop.w / 2) * k).toFixed(1) + 'px'; s0.top = (R.height / 2 - (crop.y + crop.h / 2) * k).toFixed(1) + 'px';
    media._crp = 1;
  }
  function cropFor(f) {   // f = own video file in FILL mode, '' = no cropping
    if (f === cropKey) { cropApply(); return; }
    cropKey = f; crop = null; cropApply();
    if (!f) return;
    fetch('/__bg/crop?f=' + encodeURIComponent(f), {headers: {'X-YD': '1'}, cache: 'no-store'}).then(r => r.ok ? r.json() : null).then(j => {
      if (cropKey !== f) return;
      crop = (j && j.ok && j.w > 0 && j.h > 0 && j.W > 0 && j.H > 0) ? j : null; cropApply();
    }).catch(() => {});
  }
  window.addEventListener('resize', cropApply);

  function drop() {
    if (watch) { clearInterval(watch); watch = 0; }
    if (media && media.tagName === 'VIDEO') { try { media.pause(); media.removeAttribute('src'); media.load(); } catch (_) {} }
    if (window.ydWeDetach) window.ydWeDetach();
    if (layer) layer.remove(); layer = media = srcImg = null; soft = 0; lastFit = -1; curF = ''; document.body.classList.remove('mybg-on');
  }

  /* A small picture (a Wallpaper Engine scene preview, an old photo) stretched over a big screen shows square blocks. The browser enlarges in ONE big jump, which is what
     makes them. Here it is enlarged in steps of at most x2 with high-quality smoothing, then a light blur hides what is left of the JPEG squares (the old way was a
     strong blur that made everything muddy). GIFs, videos and big enough pictures are left alone. */
  function lowRes() {
    try {
      const img = srcImg; if (!layer || !img || !img.naturalWidth) return;
      const m = M(), dpr = Math.min(2, window.devicePixelRatio || 1), W = Math.max(2, Math.round(layer.clientWidth * dpr)), H = Math.max(2, Math.round(layer.clientHeight * dpr));
      const iw = img.naturalWidth, ih = img.naturalHeight, fit = eff('fit') | 0, ratio = Math.max(W / iw, H / ih);
      if (ratio < 1.5 || /\.gif$/i.test(m.w ? m.wf : m.f)) {   // big enough (or animated): the plain picture
        if (media && media.tagName === 'CANVAS' && media.parentNode === layer) { img.className = 'mb-m'; layer.replaceChild(img, media); media = img; }
        soft = 0; return;
      }
      const sc = fit === 1 ? Math.min(W / iw, H / ih) : ratio, tw = fit === 2 ? W : Math.round(iw * sc), th = fit === 2 ? H : Math.round(ih * sc);
      let cur = img, cw = iw, ch = ih;
      while (cw * 2 < tw || ch * 2 < th) {
        const nw = Math.min(cw * 2, tw), nh = Math.min(ch * 2, th), c = document.createElement('canvas'); c.width = nw; c.height = nh;
        const x = c.getContext('2d'); x.imageSmoothingEnabled = true; x.imageSmoothingQuality = 'high'; x.drawImage(cur, 0, 0, nw, nh); cur = c; cw = nw; ch = nh;
      }
      const out = document.createElement('canvas'); out.width = W; out.height = H; out.className = 'mb-m'; out.draggable = false;
      const g = out.getContext('2d'); g.imageSmoothingEnabled = true; g.imageSmoothingQuality = 'high'; if (fit !== 1) { g.fillStyle = '#000'; g.fillRect(0, 0, W, H); }
      g.drawImage(cur, Math.round((W - tw) / 2), Math.round((H - th) / 2), tw, th);
      if (media && media.parentNode === layer) layer.replaceChild(out, media); media = out;
      soft = Math.min(2.5, 0.2 * ratio);   // the smaller the source, the more of the blocks to hide
      setSt(L('Малий розмір картинки (', 'Small picture (') + iw + '×' + ih + L('): збільшено плавно. З більшого фото буде чіткіше.', '): enlarged smoothly. A bigger photo looks sharper.'));
    } catch (_) {}
  }
  window.addEventListener('resize', () => { clearTimeout(lowT); lowT = setTimeout(() => { if (srcImg) { lowRes(); ydMyBgApply(); } else if (media && media.tagName === 'IFRAME') ydMyBgApply(); }, 250); });
  /* A web wallpaper is a page: it has no object-fit. FILL = the page gets the real screen size (what Wallpaper Engine does). WHOLE / STRETCH: the page is laid out
     at 1920x1080 and scaled, uniformly (WHOLE, bars stay black) or separately in x and y (STRETCH). */
  function webFit(f, m, zoom) {
    const W = layer.clientWidth || window.innerWidth, H = layer.clientHeight || window.innerHeight, fit = eff('fit') | 0;
    f.style.left = '0'; f.style.top = '0';
    if (fit === 0 || !W || !H) { f.style.width = '100%'; f.style.height = '100%'; f.style.transformOrigin = ''; f.style.transform = zoom ? 'scale(1.06)' : 'translateZ(0)'; return; }
    const vw = 1920, vh = 1080, sx = W / vw, sy = H / vh, k = Math.min(sx, sy), kx = fit === 2 ? sx : k, ky = fit === 2 ? sy : k;
    f.style.width = vw + 'px'; f.style.height = vh + 'px'; f.style.transformOrigin = '0 0';
    f.style.transform = 'translate(' + Math.round((W - vw * kx) / 2) + 'px,' + Math.round((H - vh * ky) / 2) + 'px) scale(' + kx.toFixed(5) + ',' + ky.toFixed(5) + ')';
  }
  /* the same video on several monitors runs in step: the place in the video comes from the clock; small differences are closed by a slightly other speed, so nothing jumps */
  function vsync(v) {
    const m = state.mybg, d = v.duration, rt = (m && m.rate) || 1; if (!m || m.pl || m.once || !(d > 2) || !isFinite(d) || v.readyState < 2 || v.seeking || !window.ydSyncOn || !ydSyncOn()) return;
    let e = Date.now() / 1000 * rt % d - v.currentTime; if (e > d / 2) e -= d; else if (e < -d / 2) e += d;
    if (Math.abs(e) > 1) v.currentTime = Math.min(d - .05, Math.max(0, v.currentTime + e + .1));
    v.playbackRate = Math.abs(e) > .04 && Math.abs(e) <= 1 ? rt * (1 + Math.max(-.08, Math.min(.08, e * .3))) : rt;
  }
  window.ydMyBgApply = function () {
    try {
      const m = state.mybg, host = document.querySelector('.wallpaper'); if (!host) return;
      if (!m || !m.on || !(m.f || m.w || m.u) || !HOST) { if (layer) { drop(); if (typeof ydScSync === 'function') ydScSync(); } return; }
      const key = m.u ? 'u:' + m.u : m.w ? m.w + '/' + m.wf : m.f;   // part 19: m.u = a direct https link to a video file   // part 5
      if (!layer || curF !== key) {
        drop();
        layer = document.createElement('div'); layer.id = 'myBg';
        const web = !!m.w && m.wt === 'web', vid = m.u ? true : m.w ? m.wt === 'video' : VID.test(m.f), url = m.u ? m.u : m.w ? '/we/' + m.w + '/' + m.wf.split('/').map(encodeURIComponent).join('/') : '/media/' + m.f;
        media = document.createElement(web ? 'iframe' : vid ? 'video' : 'img'); media.className = 'mb-m'; media.draggable = false; if (!web) media.alt = '';
        if (web) { media.setAttribute('sandbox', 'allow-scripts'); media.setAttribute('aria-hidden', 'true'); media.tabIndex = -1; media.setAttribute('scrolling', 'no'); media.setAttribute('allow', 'autoplay'); }   // part 5: somebody else's JavaScript: NO allow-same-origin (it can not reach this page or the /__ calls)
        if (vid) { media.muted = true; media.loop = true; media.autoplay = true; media.playsInline = true; media.preload = 'auto'; media.setAttribute('muted', ''); }
        if (vid) media.onended = () => { try { const mm = state.mybg, pl = state.videoPlaylist; if (!mm || !mm.pl || media.loop || (MON | 0) !== 0 || !pl.items.length) return; window.ydVideoPlay(((pl.curIdx | 0) + 1) % pl.items.length); } catch (_) {} };   // part 19: only the first monitor moves on, the others follow the shared state
        media.onerror = () => { setSt(L('Не вдалося показати файл. Для відео підходять mp4 (H.264) і webm.', 'Cannot show the file. Videos: use mp4 (H.264) or webm.'), true); };
        if (!vid && !web) { srcImg = media; media.onload = () => { lowRes(); ydMyBgApply(); }; }   // a small picture (e.g. the preview of a Wallpaper Engine scene) is enlarged smoothly, see lowRes()
        media.src = url; layer._img = (!vid && !web) ? url : ''; layer.append(media); host.prepend(layer); curF = key; document.body.classList.add('mybg-on');
        if (web && window.ydWeAttach) window.ydWeAttach(media, m.w);
        if (web) watch = setInterval(() => { const f = media; if (!f || f.tagName !== 'IFRAME') return; const stop = document.hidden || document.documentElement.classList.contains('yd-paused'); if (stop !== !!f._st) { f._st = stop; f.style.display = stop ? 'none' : ''; if (window.ydWePause) window.ydWePause(stop); } }, 1000);   // a frame that is not shown draws nothing
        else if (vid) watch = setInterval(() => { const v = media; if (!v || v.tagName !== 'VIDEO') return; const stop = document.hidden || document.documentElement.classList.contains('yd-paused') || !!(state.mybg && state.mybg.hp) || (v.muted && !!window.ydPf && ydPf.still()); if (stop && !v.paused) v.pause(); else if (!stop && v.paused && !v.ended) { const p = v.play(); if (p && p.catch) p.catch(() => {}); } if (!stop) vsync(v); }, 1000);
        if (typeof ydScSync === 'function') ydScSync();
      }
      applySound();
      if (media && media.tagName === 'VIDEO') { if (m.hp) { if (!media.paused) media.pause(); } else if (media.paused && !(media.muted && window.ydPf && ydPf.still()) && !document.hidden && !document.documentElement.classList.contains('yd-paused')) { const pp = media.play(); if (pp && pp.catch) pp.catch(() => {}); } }   // part 21: Media Hub pause / resume at once (the 1 s watcher below only keeps it)
      if (media && media.tagName === 'VIDEO') { const pl = state.videoPlaylist; media.loop = !(m.pl && pl && pl.loop !== 'single' && pl.items && pl.items.length > 1); }   // part 19: LOOP SINGLE / own file = repeat, LOOP ENTIRE PLAYLIST = next item
      // 2.0 stage 3 (mb2.js): play once (stays on the last frame), speed, zoom and the focus point of the picture
      if (media && media.tagName === 'VIDEO') { if (m.once && !m.pl) media.loop = false; else if (!m.pl && media.ended) { media.currentTime = 0; const pp = media.play(); if (pp && pp.catch) pp.catch(() => {}); } const rt = m.rate || 1; if (media.playbackRate !== rt) { media.playbackRate = rt; media.defaultPlaybackRate = rt; } }
      if (media && media.tagName !== 'IFRAME') { media.style.objectPosition = m.pos || ''; media.style.scale = (m.z | 0) > 100 ? String(m.z / 100) : ''; media.style.transformOrigin = m.pos || ''; }
      const fv = eff('fit') | 0; layer.classList.toggle('mb-fit1', fv === 1); layer.classList.toggle('mb-fit2', fv === 2);
      cropFor(media && media.tagName === 'VIDEO' && m.f && !m.w && !m.u && fv === 0 ? m.f : '');   // 1.5: bars inside the video file
      layer.style.setProperty('--mb-dim', (eff('dim') / 100).toFixed(2));
      if (srcImg && srcImg.naturalWidth && lastFit !== fv) { lastFit = fv; lowRes(); }
      layer.style.setProperty('--mb-bg', (fv === 1 && layer._img) ? 'url("' + layer._img + '")' : 'none');   // WHOLE: a blurred copy of the picture fills the bars
      const bl = (eff('bl') || 0) + (media.tagName === 'CANVAS' ? soft : 0), zoom = bl > 0;
      media.style.filter = bl ? 'blur(' + bl.toFixed(1) + 'px)' : '';
      if (media.tagName === 'IFRAME') webFit(media, m, zoom); else media.style.transform = zoom ? 'scale(1.06)' : 'translateZ(0)';   // a little zoom hides the pale blurred edge
    } catch (e) { if (typeof ydNote === 'function') ydNote('mybg: ' + (e && e.message)); }
  };

  /* SOUND (state.mybg.snd / vol): the same switch for a video of your own, a YouTube video and a Wallpaper Engine wallpaper (video or web page). Off by default. */
  function applySound() {
    const m = M(), v = media;
    if (v && v.tagName === 'VIDEO') {
      const on = soundHere(); v.volume = Math.max(0, Math.min(1, (m.vol == null ? 50 : m.vol) / 100)); v.muted = !on; if (on) v.removeAttribute('muted'); else v.setAttribute('muted', '');
      if (on && v.paused && !m.hp) { const p = v.play(); if (p && p.catch) p.catch(() => { v.muted = true; setSt(L('Система не дозволила звук без кліку: клікни по картці або перезапусти шпалери.', 'The system blocked the sound until a click: click the card or restart the wallpaper.'), true); }); }
    }
    if (window.ydWeVol) window.ydWeVol();
  }
  function setSt(t, err) { if (st) { st.textContent = t; st.classList.toggle('err', !!err); } }
  const del = f => { try { fetch('/__bg/del?f=' + encodeURIComponent(f), {method: 'POST', headers: {'X-YD': '1'}}).catch(() => {}); } catch (_) {} };

  function upload(file) {
    const ext = (file.name.split('.').pop() || '').toLowerCase();
    if (!OKX.test(ext)) { setSt(L('Цей тип файлу не підходить. Бери jpg, png, webp, gif, bmp, mp4, webm.', 'This file type is not supported. Use jpg, png, webp, gif, bmp, mp4, webm.'), true); return; }
    if (file.size > MAX) { setSt(L('Файл більший за 1,5 ГБ.', 'The file is bigger than 1.5 GB.'), true); return; }
    const x = new XMLHttpRequest(); x.open('POST', '/__bg/up?ext=' + encodeURIComponent(ext)); x.setRequestHeader('X-YD', '1');
    bar.style.display = 'block'; barI.style.width = '0%'; setSt(L('Завантаження…', 'Loading…'));
    x.upload.onprogress = e => { if (e.lengthComputable) barI.style.width = Math.round(e.loaded * 100 / e.total) + '%'; };
    x.onerror = () => { bar.style.display = 'none'; setSt(L('Хост не відповів.', 'The host did not answer.'), true); };
    x.onload = () => {
      bar.style.display = 'none';
      let j = null; try { j = JSON.parse(x.responseText); } catch (_) {}
      if (x.status !== 200 || !j || !j.f) { setSt(L('Не вдалося зберегти файл (', 'Could not store the file (') + x.status + ').', true); return; }
      const old = M().f; Object.assign(state.mybg, {f: j.f, u: '', pl: 0, on: 1, w: '', wt: '', wf: '', wp: {}, yt: '', fn: file.name.slice(0, 90)}); /* 2.0: the old file stays in the own library (mb2.js) */
      save(); ydMyBgApply(); sync(); setSt(file.name + ' · ' + (j.size / 1048576).toFixed(1) + ' MB');
    };
    x.send(file);
  }

  /* ---------- the card (STYLE -> MY WALLPAPERS, next to PALETTES and LIVE WALLPAPERS) ---------- */
  const el = (t, c, h) => { const e = document.createElement(t); if (c) e.className = c; if (h != null) e.innerHTML = h; return e; };
  let syncs = [];
  function sync() { syncs.forEach(f => f()); if (window.ydWeSync) window.ydWeSync(); }   // part 5: the Wallpaper Engine card shows which one is in use
  const H = {'X-YD': '1'};
  function build() {
    const sp = document.querySelector('[data-subpage="mybg"]'); if (!sp || sp.querySelector('.mb-card')) return;
    const c = el('div', 'layout-card mb-card');
    const sec = t => el('div', 'mb-sec', t);
    c.append(el('div', 'card-title', L('МОЇ ШПАЛЕРИ: ФОТО, GIF, ВІДЕО, YOUTUBE', 'MY WALLPAPERS: PHOTO, GIF, VIDEO, YOUTUBE')));
    c.append(el('p', 'mb-lead', L('Файл копіюється в теку програми й показується замість живої сцени. Відео без звуку (звук вмикається нижче), з повтором; на паузі, коли шпалери закриті вікном. Важке відео (4K) вантажить відеокарту.', 'The file is copied into the program folder and shown instead of the live scene. A video is muted (the sound is switched on below), loops, and pauses while a window covers the wallpaper. A heavy video (4K) loads the graphics card.')));
    if (!HOST) { c.append(el('p', 'mb-st err', L('Потрібна окрема програма (хост): у Lively / Wallpaper Engine ця картка не працює.', 'Needs the standalone program (host): this card does not work in Lively / Wallpaper Engine.'))); sp.append(c); return; }

    /* ---------- what is in use now ---------- */
    const cur = el('div', 'mb-cur'), th = el('div', 'mb-cur-th'), inf = el('div', 'mb-cur-i'), cn = el('div', 'mb-cur-n'), cs = el('div', 'mb-cur-s');
    inf.append(cn, cs);
    const off = el('button', 'mini-btn mb-cur-x', L('ПРИБРАТИ', 'REMOVE')); off.type = 'button';
    off.onclick = () => { const f = M().f; Object.assign(state.mybg, {on: 0, pl: 0, f: '', u: '', w: '', wt: '', wf: '', wp: {}, yt: '', fn: ''}); void f;   /* 2.0: the file stays in the library (mb2.js deletes) */ save(); ydMyBgApply(); sync(); setSt(L('Прибрано.', 'Removed.')); };
    cur.append(th, inf, off); c.append(cur);
    function curInfo() {
      const m = M();
      if (m.w) { const i = window.ydWeInfo ? window.ydWeInfo(m.w) : null, T = {video: 'VIDEO', web: 'WEB', img: L('СЦЕНА (лише картинка)', 'SCENE (picture only)')}; return {key: 'w' + m.w, name: i ? i.title : 'Wallpaper Engine', sub: 'Wallpaper Engine · ' + (T[m.wt] || ''), weThumb: i ? i.thumb : ''}; }
      if (m.u) return {key: 'u' + m.u, name: m.fn || m.u.replace(/^https:\/\//, ''), sub: L('відео за посиланням', 'video from a link'), url: m.u, vid: true};
      if (m.f) { const vid = VID.test(m.f); return {key: 'f' + m.f, name: m.yt || m.fn || m.f, sub: (m.yt ? 'YouTube · ' : '') + (vid ? L('відео', 'video') : L('картинка', 'picture')), url: '/media/' + m.f, vid}; }
      return null;
    }
    function updCur() {
      const i = curInfo(), m = M(); cur.classList.toggle('mb-none', !i); cur.classList.toggle('mb-offnow', !!i && !m.on);
      if (!i) { cn.textContent = L('Нічого не вибрано', 'Nothing chosen'); cs.textContent = L('Обери файл, встав посилання YouTube або додай шпалери Wallpaper Engine нижче.', 'Choose a file, paste a YouTube link or add a Wallpaper Engine wallpaper below.'); th.innerHTML = ''; th._k = ''; return; }
      cn.textContent = i.name; cs.textContent = i.sub + (m.on ? '' : ' · ' + L('вимкнено', 'switched off'));
      if (th._k === i.key) return; th._k = i.key; th.innerHTML = '';
      if (i.url) { const t = i.vid ? el('video') : el('img'); if (i.vid) { t.muted = true; t.preload = 'metadata'; t.playsInline = true; t.src = i.url + '#t=0.1'; } else { t.alt = ''; t.src = i.url; } t.draggable = false; th.append(t); }
      else if (i.weThumb) { const t = el('img'); t.alt = ''; t.draggable = false; th.append(t); fetch(i.weThumb, {headers: H}).then(r => r.ok ? r.blob() : Promise.reject()).then(b => { const u = URL.createObjectURL(b); t.onload = () => URL.revokeObjectURL(u); if (th._k === i.key) t.src = u; }).catch(() => {}); }
      else th.append(el('span', 'mb-cur-ic', ydIco('film')));
    }
    syncs.push(updCur);
    bar = el('div', 'mb-bar'); barI = el('i'); bar.append(barI); st = el('div', 'mb-st'); c.append(bar, st);

    /* ---------- switch ---------- */
    const sw = el('div', 'switch-row', '<div class="switch-text"><b>' + L('Показувати свій фон', 'Show my background') + '</b><small>' + L('Вимкнеш, живі шпалери повернуться; файл лишиться', 'Switch it off and the live scene returns; the file stays') + '</small></div>');
    const sb = el('button', 'switch', '<i></i>'); sb.type = 'button'; sb.setAttribute('role', 'switch');
    sb.onclick = () => { if (!M().f && !M().w && !M().u) { setSt(L('Спершу обери файл.', 'Choose a file first.'), true); return; } state.mybg.on = state.mybg.on ? 0 : 1; save(); ydMyBgApply(); sync(); };
    sw.append(sb); c.append(sw); syncs.push(() => { const on = !!(M().on && (M().f || M().w || M().u)); sb.classList.toggle('on', on); sb.setAttribute('aria-checked', String(on)); });

    /* ---------- 1) a file of your own (button, click on the frame or drop on the card) ---------- */
    c.append(sec(L('ВЛАСНИЙ ФАЙЛ', 'YOUR OWN FILE')));
    const inp = el('input'); inp.type = 'file'; inp.accept = 'image/*,video/mp4,video/webm,.gif,.mp4,.m4v,.webm,.ogv'; inp.style.display = 'none';
    inp.onchange = () => { const f = inp.files && inp.files[0]; inp.value = ''; if (f) upload(f); };
    const drop = el('div', 'mb-drop', L('Перетягни сюди фото, GIF або відео<small>jpg · png · webp · gif · bmp · mp4 · webm · до 1,5 ГБ</small>', 'Drop a photo, GIF or video here<small>jpg · png · webp · gif · bmp · mp4 · webm · up to 1.5 GB</small>')); drop.tabIndex = 0; drop.setAttribute('role', 'button');
    drop.onclick = () => inp.click(); drop.onkeydown = e => { e.stopPropagation(); if (e.key === 'Enter' || e.key === ' ') { e.preventDefault(); inp.click(); } };
    c.append(drop, inp);
    let dd = 0; const over = on => drop.classList.toggle('over', on), hasFiles = e => e.dataTransfer && [...(e.dataTransfer.types || [])].includes('Files');
    c.addEventListener('dragenter', e => { if (!hasFiles(e)) return; e.preventDefault(); dd++; over(true); });
    c.addEventListener('dragover', e => { if (hasFiles(e)) e.preventDefault(); });
    c.addEventListener('dragleave', () => { dd = Math.max(0, dd - 1); if (!dd) over(false); });
    c.addEventListener('drop', e => {
      if (!hasFiles(e)) return; e.preventDefault(); dd = 0; over(false);
      const it = e.dataTransfer.items && e.dataTransfer.items[0], en = it && it.webkitGetAsEntry ? it.webkitGetAsEntry() : null;
      if (en && en.isDirectory) { setSt(L('Це папка. Папку шпалер Wallpaper Engine додавай у картці нижче.', 'This is a folder. Add a Wallpaper Engine folder in the card below.'), true); return; }
      const f = e.dataTransfer.files && e.dataTransfer.files[0]; if (f) upload(f);
    });

    /* ---------- 2) YouTube link ---------- */
    c.append(sec(L('ВІДЕО З YOUTUBE', 'YOUTUBE VIDEO')));
    c.append(el('p', 'mb-hint', L('Встав посилання: програма завантажить відео в свою теку (потрібен yt-dlp; у Windows він завантажується сам один раз з github.com) і воно грає як власний файл, без браузера й без реклами.', 'Paste a link: the program downloads the video into its own folder (needs yt-dlp; on Windows it is fetched once from github.com by itself) and plays it like your own file, no browser and no ads.')));
    const yin = el('input', 'mb-yt-in'); yin.type = 'text'; yin.placeholder = 'https://www.youtube.com/watch?v=…'; yin.spellcheck = false; yin.maxLength = 300; yin.id = 'ytIn';   // part 19: ydVideoPlay() looks these two up (the playlist button used to look for ids that never existed, so a YouTube item did nothing)
    const yq = el('select', 'mb-yt-q'); [[480, '480p'], [720, '720p'], [1080, '1080p'], [1440, '1440p']].forEach(([v, n]) => { const o = el('option', '', n); o.value = v; yq.append(o); }); yq.value = '1080';
    const ygo = el('button', 'wide-btn', L('ЗАВАНТАЖИТИ', 'DOWNLOAD')); ygo.type = 'button'; ygo.id = 'ytGo';
    const ycx = el('button', 'wide-btn mb-yt-x', L('СКАСУВАТИ', 'CANCEL')); ycx.type = 'button'; ycx.style.display = 'none';
    const yrow = el('div', 'mb-row mb-yt-row'); yrow.append(yin, yq, ygo, ycx); c.append(yrow);
    /* part 31: READY VIDEOS - a click puts the link into the field and starts the download (the same DOWNLOAD button). The links are public YouTube uploads; if one is removed
       one day, the normal error is shown and the others still work. To add your own: one line {n: name, id: video id, k: 0 meme / 1 base}. */
    const YT_PRE = [
      {n: 'Rick Roll', id: 'dQw4w9WgXcQ', k: 0}, {n: 'Crab Rave', id: 'LDU_Txk06tM', k: 0}, {n: 'Trololo', id: '2Z4m4lnjxkY', k: 0}, {n: 'Keyboard Cat', id: 'J---aiyznGQ', k: 0},
      {n: 'Darude - Sandstorm', id: 'y6120QOlsfU', k: 0}, {n: 'Gangnam Style', id: '9bZkp7q19f0', k: 0}, {n: 'PPAP', id: '0E00Zuayv9Q', k: 0}, {n: 'Dramatic Chipmunk', id: 'a1Y73sPHKxw', k: 0},
      /* part 33: the original Numa Numa (KmtzQCSh6xk) was removed from YouTube in 2023, so it never downloaded. `alt` = spare ids: if the first one fails, the next is tried by itself,
         and the id that worked is stored in the playlist. The old id stays LAST (in case it comes back). */
      {n: 'Numa Numa', id: '60og9gwKh1o', alt: ['_9MzKJak_ZQ', 'KmtzQCSh6xk'], k: 0}, {n: 'Charlie bit my finger', id: '_OBlgSz8sSM', k: 0}, {n: 'Bad Apple!!', id: 'FtutLA63Cp8', k: 0},
      {n: 'Big Buck Bunny', id: 'aqz-KE-bpKQ', k: 1}, {n: 'Sintel', id: 'eRsGyueVLvQ', k: 1}, {n: 'Tears of Steel', id: 'R6MlUcmOul8', k: 1}];
    let ytLabel = '', curPre = null;   // curPre = {p, ids, i, idx}: the ready video that is downloading now (ids = the main id + the spare ones, i = the one being tried, idx = its place in the playlist)
    const ytUrl = id => 'https://www.youtube.com/watch?v=' + id, preIds = p => [p.id].concat(p.alt || []);
    const plItems = () => { const pl = state.videoPlaylist || (state.videoPlaylist = {items: [], loop: 'all', curIdx: 0}); if (!Array.isArray(pl.items)) pl.items = []; return pl.items; };
    const plFind = p => { const ids = preIds(p); return plItems().findIndex(it => it && typeof it.url === 'string' && ids.some(id => it.url.indexOf(id) >= 0)); };
    /* a ready video goes into the video playlist = the list of the MEDIA HUB (VIDEO tab), once; returns its place or -1 */
    const plAdd = p => { let i = plFind(p); if (i >= 0) return i; const it = plItems(); if (it.length >= 500) return -1; it.push({url: ytUrl(p.id), title: p.n, addedAt: Date.now()}); save(); return it.length - 1; };
    const ypBox = el('div', 'mb-yp'); const ypHead = el('div', 'mb-gh'); ypHead.append(el('span', '', L('ГОТОВІ ВІДЕО · натисни: воно потрапить у список Медіа-хабу й завантажиться', 'READY VIDEOS · press one: it goes into the Media Hub list and downloads')));
    const ypRow = el('div', 'mb-yg'), ypCards = [];
    const ypAdd = p => {
      const w = el('div', 'mb-yc' + (p.k ? ' base' : '')); w.dataset.id = p.id;
      const b = el('button', 'mb-yc-main'); b.type = 'button'; b.title = ytUrl(p.id) + (p.k ? L('  (вільний мультфільм Blender)', '  (free Blender film)') : '');
      const im = el('img', 'mb-yc-i'); im.alt = ''; im.loading = 'lazy'; im.draggable = false; im.referrerPolicy = 'no-referrer'; im.onerror = () => { im.style.visibility = 'hidden'; }; im.src = 'https://i.ytimg.com/vi/' + p.id + '/mqdefault.jpg';
      const tt = el('span', 'mb-yc-t'); tt.textContent = p.n; b.append(im, tt);
      const tag = el('span', 'mb-yc-in', L('У ХАБІ', 'IN HUB'));
      const ad = el('button', 'mb-yc-add', '+'); ad.type = 'button'; ad.title = L('Тільки додати у список Медіа-хабу, без завантаження', 'Only add to the Media Hub list, no download'); ad.setAttribute('aria-label', ad.title);
      ad.onclick = e => { e.stopPropagation(); if (plAdd(p) < 0) { setSt(L('Список повний (500).', 'The list is full (500).'), true); return; } save(); refreshPl(); if (typeof toast === 'function') toast(L('Додано в Медіа-хаб: ', 'Added to the Media Hub: ') + p.n); };
      b.onclick = () => {
        if (ygo.disabled) { setSt(L('Вже щось завантажується.', 'A download is already running.'), true); return; }
        const i = plAdd(p); if (i < 0) { setSt(L('Список повний (500).', 'The list is full (500).'), true); return; }
        plItems()[i].url = ytUrl(p.id); state.videoPlaylist.curIdx = i; save(); refreshPl();
        ytLabel = p.n; curPre = {p, ids: preIds(p), i: 0, idx: i}; w.classList.add('busy'); yin.value = ytUrl(p.id); ytPlNext = true; ygo.click();
      };
      w.append(b, tag, ad); ypRow.append(w); ypCards.push({p, w});
    };
    YT_PRE.forEach(ypAdd);
    const refreshCards = () => ypCards.forEach(x => x.w.classList.toggle('inpl', plFind(x.p) >= 0));
    const rnd = el('button', 'mini-btn', L('ВИПАДКОВЕ МЕМНЕ', 'RANDOM MEME')); rnd.type = 'button'; rnd.onclick = () => { const m = YT_PRE.filter(x => !x.k); const p = m[Math.floor(Math.random() * m.length)]; const x = ypCards.find(c => c.p === p); if (x) x.w.querySelector('.mb-yc-main').click(); };
    const all = el('button', 'mini-btn', L('+ ДОДАТИ ВСІ В МЕДІА-ХАБ', '+ ADD ALL TO THE MEDIA HUB')); all.type = 'button'; all.title = L('Лише додає у список, нічого не завантажує', 'Only adds them to the list, downloads nothing');
    all.onclick = () => { let n = 0; YT_PRE.forEach(p => { if (plFind(p) < 0 && plAdd(p) >= 0) n++; }); save(); refreshPl(); if (typeof toast === 'function') toast(n ? L('Додано в Медіа-хаб: ', 'Added to the Media Hub: ') + n : L('Усі вже в списку.', 'All are already in the list.')); };
    const hb = el('span', 'mb-gh-b'); hb.style.cssText = 'display:flex;gap:6px;flex-wrap:wrap'; hb.append(rnd, all); ypHead.append(hb);
    ypBox.append(ypHead, ypRow);
    /* the PROGRESS PANEL: right under the link field (the old thin bar was at the top of the card, out of sight, so a download looked like a freeze). It always MOVES: a spinner, a bar
       (a running stripe while the percent is still unknown), the stage in words, the time that has passed and a calm note when the percent stands still for a while. */
    const pn = el('div', 'mb-pg'); pn.style.display = 'none';
    pn.innerHTML = '<div class="mb-pg-h"><span class="mb-spin"></span><b class="mb-pg-t"></b><span class="mb-pg-p"></span></div><div class="mb-pg-bar"><i></i></div><div class="mb-pg-s"></div><div class="mb-pg-n"></div>';
    const pcx = el('button', 'mini-btn mb-pg-x', L('СКАСУВАТИ', 'CANCEL')); pcx.type = 'button'; pcx.onclick = () => ycx.click(); pn.append(pcx);
    const q = k => pn.querySelector(k), P = {t0: 0, pct: 0, mv: 0, msg: '', tm: 0, hide: 0}, fmtT = ms => { const x = Math.floor(ms / 1000); return Math.floor(x / 60) + ':' + String(x % 60).padStart(2, '0'); };
    const pgDraw = () => { const now = Date.now(), still = now - P.mv, known = P.pct > 0;
      q('.mb-pg-p').textContent = known ? P.pct + '%' : ''; q('.mb-pg-bar').classList.toggle('ind', !known); q('.mb-pg-bar i').style.width = known ? P.pct + '%' : ''; q('.mb-pg-s').textContent = P.msg;
      q('.mb-pg-n').textContent = '\u23F1 ' + fmtT(now - P.t0) + '  \u00B7  ' + (still > 12000 ? L('Це нормально: YouTube віддає відео не одразу, нічого не зависло. Просто почекай і не закривай програму.', 'This is normal: YouTube does not hand the video over at once, nothing is stuck. Just wait and do not close the program.') : L('Іде завантаження. Програмою можна користуватись далі.', 'Downloading. You can keep using the program.')); };
    const pg = {
      start: label => { clearTimeout(P.hide); const now = Date.now(); Object.assign(P, {t0: now, mv: now, pct: 0, msg: L('Підключаюсь до YouTube…', 'Connecting to YouTube…')}); pn.className = 'mb-pg run'; pn.style.display = ''; q('.mb-pg-t').textContent = L('Завантажую: ', 'Downloading: ') + (label || 'YouTube'); ypRow.classList.add('lock'); ygo.textContent = L('ЗАВАНТАЖУЮ…', 'DOWNLOADING…'); clearInterval(P.tm); P.tm = setInterval(pgDraw, 500); pgDraw(); try { pn.scrollIntoView({block: 'nearest', behavior: 'smooth'}); } catch (_) {} },
      run: j => { const pc = j.pct || 0; if (pc !== P.pct) P.mv = Date.now(); P.pct = pc;
        const m = MSG[j.msg]; P.msg = m ? m + (/ffmpeg|installing/.test(j.msg) ? L('  (лише перший раз, може бути кілька хвилин)', '  (first time only, it can take a few minutes)') : '') : pc >= 100 ? L('Майже готово: склеюю відео й звук…', 'Almost done: joining video and sound…') : pc > 0 ? L('Завантажую відео…', 'Downloading the video…') : L('Готую відео (YouTube відповідає)…', 'Preparing the video (YouTube is answering)…'); pgDraw(); },
      stop: () => { clearInterval(P.tm); ypRow.classList.remove('lock'); ypRow.querySelectorAll('.busy').forEach(b => b.classList.remove('busy')); ygo.textContent = L('ЗАВАНТАЖИТИ', 'DOWNLOAD'); },
      done: (txt, warn) => { pg.stop(); pn.className = 'mb-pg ' + (warn ? 'warn' : 'ok'); q('.mb-pg-t').textContent = (warn ? '\u2714 ' : '\u2714 ') + L('Готово, відео стало шпалерами', 'Done, the video is your wallpaper'); q('.mb-pg-p').textContent = ''; q('.mb-pg-s').textContent = txt; q('.mb-pg-n').textContent = L('Звук вимкнено: вмикається нижче, в розділі ЗВУК. Видалити шпалери: кнопка «Вимкнути» вгорі картки.', 'Sound is off: turn it on below, in the SOUND section. To remove the wallpaper use the Off button at the top of the card.'); P.hide = setTimeout(() => { if (pn.classList.contains('ok')) pn.style.display = 'none'; }, 20000); },
      fail: txt => { pg.stop(); pn.className = 'mb-pg err'; pn.style.display = ''; q('.mb-pg-t').textContent = '\u2716 ' + L('Не вийшло', 'It did not work'); q('.mb-pg-p').textContent = ''; q('.mb-pg-s').textContent = txt; q('.mb-pg-n').textContent = L('Спробуй інше відео зі списку або іншу якість (480p / 720p).', 'Try another video from the list or another quality (480p / 720p).'); },
      hide: () => { pg.stop(); pn.style.display = 'none'; } };
    c.append(pn, ypBox, el('p', 'mb-hint', L('Як це працює: 1) натисни відео зі списку, 2) дивись на смужку вище: поки вона рухається, усе добре, 3) коли напише «Готово», воно саме стане шпалерами.', 'How it works: 1) press a video from the list, 2) watch the bar above: while it moves, all is well, 3) when it says Done, it becomes your wallpaper by itself.')));
    const YERR = {'bad-url': L('Це не посилання на YouTube.', 'This is not a YouTube link.'), busy: L('Вже щось завантажується.', 'A download is already running.'), cancelled: L('Скасовано.', 'Cancelled.'),
      'no-ytdlp': L('Не вдалося отримати yt-dlp (потрібен інтернет і доступ до github.com). Linux: pip install yt-dlp у venv програми.', 'Could not get yt-dlp (needs the internet and github.com). Linux: pip install yt-dlp in the program venv.'),
      'bad-checksum': L('Завантажений файл не збігся з контрольною сумою: його видалено. Спробуй пізніше.', 'The downloaded file did not match its checksum: it was deleted. Try again later.'),
      'no-js': L('YouTube просить JavaScript-рушій для цього відео. Встанови Deno (winget install DenoLand.Deno) або Node.js і повтори.', 'YouTube wants a JavaScript runtime for this video. Install Deno (winget install DenoLand.Deno) or Node.js and try again.'),
      signin: L('YouTube просить підтвердити, що ти не бот (віковий або закритий ролик). Спробуй інше відео.', 'YouTube asks to confirm you are not a bot (age-limited or private video). Try another video.'),
      'too-big': L('Відео завелике (понад 1,5 ГБ). Обери меншу якість.', 'The video is too big (over 1.5 GB). Pick a lower quality.')};
    const MSG = {installing: L('Завантажую yt-dlp (одноразово)…', 'Downloading yt-dlp (once)…'), 'installing-ffmpeg': L('Завантажую ffmpeg (одноразово, понад 100 МБ)…', 'Downloading ffmpeg (once, over 100 MB)…'), updating: L('Оновлюю yt-dlp…', 'Updating yt-dlp…')};
    let ytPoll = 0;
    /* part 33: a finished YouTube download is always in the Media Hub list: a ready video keeps the id that worked and gets its real title; a link pasted by hand (or a list item) is added / renamed */
    function plAfterDl(j) {
      const its = plItems(), title = String(j.title || '').replace(/[\u0000-\u001f<>]/g, '').slice(0, 120);
      if (curPre) { const it = its[curPre.idx]; if (it) { it.url = ytUrl(curPre.ids[curPre.i]); if (title) it.title = title; } curPre = null; ypRow.querySelectorAll('.busy').forEach(x => x.classList.remove('busy')); return; }
      const u = yin.value.trim(); let i = its.findIndex(it => it && it.url === u);
      if (i < 0 && YTRX.test(u) && its.length < 500) { its.push({url: u, title: title || u.replace(/^https?:\/\//i, ''), addedAt: Date.now()}); i = its.length - 1; }
      else if (i >= 0 && title && (!its[i].title || its[i].title === u.replace(/^https?:\/\//i, '') || its[i].title === u)) its[i].title = title;
      if (i >= 0) state.videoPlaylist.curIdx = i;
    }
    const ytEnd = () => { ytPoll = 0; ygo.disabled = false; ycx.style.display = 'none'; pg.stop(); };
    const ytErr = k => {
      if (curPre && !YERR[k] && curPre.i + 1 < curPre.ids.length) {   // part 33: this id is gone (removed / private): try the next spare id of the same ready video
        curPre.i++; yin.value = ytUrl(curPre.ids[curPre.i]); ytPlNext = true; setSt(L('Це посилання вже не працює, пробую запасне…', 'This link no longer works, trying a spare one…')); ygo.click(); return;
      }
      curPre = null; ypRow.querySelectorAll('.busy').forEach(x => x.classList.remove('busy'));
      const m = YERR[k] || (String(k).indexOf('failed') === 0 ? L('Не вдалося завантажити: ', 'Download failed: ') + String(k).slice(7) : L('Не вдалося завантажити.', 'Download failed.')); setSt(m, k !== 'cancelled'); if (k === 'cancelled') pg.hide(); else pg.fail(m); };
    const noYt = () => { const m = L('Цей хост не вміє завантажувати з YouTube. Для Windows потрібен оновлений YamatoDesktop.exe (запусти Build.bat).', 'This host cannot download from YouTube. On Windows you need the rebuilt YamatoDesktop.exe (run Build.bat).'); setSt(m, true); pg.fail(m); };
    function ytTick() {
      fetch('/__yt/status', {headers: H, cache: 'no-store'}).then(r => r.ok ? r.json() : Promise.reject()).then(j => {
        if (j.st === 'run') { ygo.disabled = true; ycx.style.display = ''; if (pn.style.display === 'none' || !pn.classList.contains('run')) pg.start(ytLabel || L('відео', 'video')); pg.run(j); setSt(MSG[j.msg] ? MSG[j.msg] + (j.pct ? ' ' + j.pct + '%' : '') : L('Завантаження з YouTube… ', 'Downloading from YouTube… ') + (j.pct || 0) + '%'); ytPoll = setTimeout(ytTick, 700); return; }
        ytEnd();
        if (j.st === 'done' && j.f) {
          const old = M().f; Object.assign(state.mybg, {f: j.f, u: '', pl: ytPl ? 1 : 0, on: 1, w: '', wt: '', wf: '', wp: {}, yt: j.title || 'YouTube', fn: ''}); /* 2.0: the old file stays in the own library (mb2.js) */
          plAfterDl(j); save(); ydMyBgApply(); sync(); refreshPl();
          setSt(j.note === 'noffmpeg' ? L('Готово, але без ffmpeg якість до ~720p. Поклади ffmpeg.exe в %LOCALAPPDATA%\\YamatoDesktop\\bin і завантаж ще раз.', 'Done, but without ffmpeg the quality is up to ~720p. Put ffmpeg.exe into %LOCALAPPDATA%\\YamatoDesktop\\bin and download again.') : 'YouTube · ' + (j.title || ''), j.note === 'noffmpeg'); pg.done(j.note === 'noffmpeg' ? L('Але без ffmpeg якість до ~720p.', 'But without ffmpeg the quality is up to ~720p.') : 'YouTube · ' + (j.title || ytLabel || ''), j.note === 'noffmpeg'); ytLabel = '';
        } else if (j.st === 'err') ytErr(j.msg || 'failed');
      }).catch(() => { ytEnd(); noYt(); });
    }
    ygo.onclick = () => {
      ytPl = ytPlNext; ytPlNext = false;
      const u = yin.value.trim(); if (!u) { setSt(L('Встав посилання.', 'Paste a link.'), true); return; }
      ygo.disabled = true; setSt(L('Починаю…', 'Starting…')); pg.start(ytLabel || u.replace(/^https?:\/\/(www\.)?/, '').slice(0, 40));
      fetch('/__yt/start', {method: 'POST', headers: H, body: JSON.stringify({url: u, q: +yq.value})}).then(r => r.status === 404 ? Promise.reject() : r.json()).then(j => {
        if (j && j.ok) { ycx.style.display = ''; ytTick(); } else { ygo.disabled = false; ytErr(j && j.err); }
      }).catch(() => { ygo.disabled = false; noYt(); });
    };
    ycx.onclick = () => { ycx.disabled = true; fetch('/__yt/cancel', {method: 'POST', headers: H}).catch(() => {}).then(() => { ycx.disabled = false; }); };
    yin.onkeydown = e => { e.stopPropagation(); if (e.key === 'Enter') ygo.click(); };
    fetch('/__yt/status', {headers: H, cache: 'no-store'}).then(r => r.ok ? r.json() : null).then(j => { if (j && j.st === 'run' && !ytPoll) { ygo.disabled = true; pg.start(L('відео (завантаження вже йшло)', 'video (the download was already running)')); ytTick(); } }).catch(() => {});   // the page was reloaded while a download was running

    /* ---------- 3) look ---------- */
    c.append(sec(L('ВИГЛЯД', 'LOOK')));
    const ff = el('div', 'ex-field'); ff.append(el('span', '', L('Як вписати', 'Fit'))); const sg = el('div', 'seg tw-seg'), bs = [];
    [L('ЗАПОВНИТИ', 'FILL'), L('ЦІЛКОМ', 'WHOLE'), L('РОЗТЯГНУТИ', 'STRETCH')].forEach((n, i) => { const b = el('button', 'mini-btn', n); b.type = 'button'; b.onclick = () => { M().fit = i; save(); ydMyBgApply(); sync(); }; sg.append(b); bs.push(b); });
    ff.append(sg); c.append(ff);
    const fh = el('div', 'mb-hint mb-fit-h'); c.append(fh);
    const FH = [L('ЗАПОВНИТИ: на весь екран без викривлення, зайве по краях обрізається.', 'FILL: covers the screen with no distortion, the extra at the edges is cropped.'), L('ЦІЛКОМ: видно все, без обрізання; зайве місце заповнює розмита копія картинки.', 'WHOLE: everything is visible, nothing is cropped; the spare space is filled with a blurred copy of the picture.'), L('РОЗТЯГНУТИ: підганяє точно під екран, пропорції спотворюються.', 'STRETCH: fits the screen exactly, the proportions are distorted.')];
    syncs.push(() => { bs.forEach((b, i) => b.classList.toggle('active', M().fit === i)); fh.textContent = FH[M().fit] || FH[0]; });
    const rng = (label, key, max, unit) => {
      const f = el('label', 'ex-field'), s1 = el('span'), v = el('span'); s1.append(label + ' · ', v);
      const r = el('input', 'tw-range'); r.type = 'range'; r.min = 0; r.max = max; r.step = 1;
      r.oninput = () => { M()[key] = +r.value; v.textContent = r.value + unit; save(); ydMyBgApply(); };
      f.append(s1, r); c.append(f); syncs.push(() => { if (document.activeElement !== r) r.value = M()[key]; v.textContent = M()[key] + unit; });
    };
    rng(L('Затемнення', 'Darkening'), 'dim', 90, '%'); rng(L('Розмиття', 'Blur'), 'bl', 30, ' px');

    /* ---------- 4) sound: one switch for video of your own, YouTube and Wallpaper Engine (video and web) ---------- */
    c.append(sec(L('ЗВУК', 'SOUND')));
    const sw2 = el('div', 'switch-row', '<div class="switch-text"><b>' + L('Звук шпалер', 'Wallpaper sound') + '</b><small>' + L('Для свого відео, YouTube і шпалер з Wallpaper Engine. Вимкнено за замовчуванням', 'For your own video, YouTube and Wallpaper Engine wallpapers. Off by default') + '</small></div>');
    const sb2 = el('button', 'switch', '<i></i>'); sb2.type = 'button'; sb2.setAttribute('role', 'switch');
    sb2.onclick = () => { M().snd = M().snd ? 0 : 1; save(); applySound(); sync(); };
    sw2.append(sb2); c.append(sw2); syncs.push(() => { const on = !!M().snd; sb2.classList.toggle('on', on); sb2.setAttribute('aria-checked', String(on)); });
    rng(L('Гучність', 'Volume'), 'vol', 100, '%');
    sp.append(c); sync();

    /* =========================================================================
       Card 2: Плейлист відео-шпалер (Перенесено у вікно «Особисті шпалери»)
       ========================================================================= */
    if (!state.videoPlaylist) {
      state.videoPlaylist = { items: [], loop: 'all', curIdx: 0 };
    }
    const cPl = el('div', 'layout-card mb-card mb-playlist-card');
    cPl.append(el('div', 'card-title', L('ПЛЕЙЛИСТ ВІДЕО-ШПАЛЕР', 'VIDEO WALLPAPER PLAYLIST')));
    cPl.append(el('p', 'mb-lead', L('Додавай посилання на відео, стріми чи шпалери. Вони відтворюються на робочому столі по черзі або по колу.', 'Add links to videos, streams or wallpapers. They play as desktop background in order or looped.')));

    /* Mode selector */
    const modeBox = el('div', 'ex-field');
    modeBox.append(el('span', '', L('Режим повтору плейлиста:', 'Playlist loop mode:')));
    const seg = el('div', 'seg tw-seg');
    const isLoopAll = (state.videoPlaylist.loop || 'all') !== 'single';
    const bAll = el('button', 'mini-btn' + (isLoopAll ? ' active' : ''), ydIco('loopAll') + L('ПО ЧЕРЗІ ВЕСЬ СПИСОК', 'LOOP ENTIRE PLAYLIST'));
    const bSingle = el('button', 'mini-btn' + (!isLoopAll ? ' active' : ''), ydIco('loopOne') + L('ОДНЕ Й ТЕ Ж ПО КОЛУ', 'LOOP SINGLE ITEM'));
    bAll.type = bSingle.type = 'button';
    bAll.onclick = () => { state.videoPlaylist.loop = 'all'; save(); ydMyBgApply(); renderPl(); };
    bSingle.onclick = () => { state.videoPlaylist.loop = 'single'; save(); ydMyBgApply(); renderPl(); };
    seg.append(bAll, bSingle);
    modeBox.append(seg);
    cPl.append(modeBox);

    /* Input row */
    const inRow = el('div', 'mus-in-row');
    const plInp = el('input', 'ex-input mus-in');
    plInp.type = 'url';
    plInp.placeholder = L('Вставте посилання на відео чи стрім (YouTube, mp4, webm)...', 'Paste video or stream URL (YouTube, mp4, webm)...');
    const addBtn = el('button', 'mus-add-btn', L('+ ДОДАТИ В ШПАЛЕРИ', '+ ADD TO WALLPAPERS'));
    addBtn.type = 'button';
    const doAdd = () => {
      const v = (plInp.value || '').trim();
      if (!v) return;
      if (!window.ydVideoOk(v)) { if (typeof toast === 'function') toast(L('Підходить посилання YouTube або пряме посилання на mp4 / webm', 'Use a YouTube link or a direct link to an mp4 / webm file')); return; }
      if (!state.videoPlaylist.items) state.videoPlaylist.items = [];
      state.videoPlaylist.items.push({ url: v, title: v.replace(/^https?:\/\//i, ''), addedAt: Date.now() });
      save();
      plInp.value = '';
      refreshPl();
      if (typeof toast === 'function') toast(L('Додано у відео-шпалери!', 'Added to video wallpapers!'));
    };
    addBtn.onclick = doAdd;
    plInp.onkeydown = e => { if (e.key === 'Enter') doAdd(); };
    inRow.append(plInp, addBtn);
    cPl.append(inRow);

    const plList = el('div', 'mus-list');
    cPl.append(plList);

    function renderPl() {
      plList.innerHTML = '';
      const items = state.videoPlaylist.items || [];
      if (!items.length) {
        plList.append(el('div', 'mus-empty', L('Плейлист відео-шпалер поки порожній. Вставте перше посилання вище!', 'Video wallpaper playlist is empty. Paste a link above!')));
        return;
      }
      items.forEach((it, idx) => {
        const row = el('div', 'mus-item-row');
        const isCurrent = (state.videoPlaylist.curIdx | 0) === idx;
        if (isCurrent) row.classList.add('mus-item-active');
        const num = el('span', 'mus-num', '#' + (idx + 1));
        const ym = /(?:[?&]v=|youtu\.be\/)([\w-]{11})/.exec(it.url || '');
        const badge = ym ? el('img', 'mb-pl-th') : el('span', 'mus-plat-badge plat-yt', ydIco('film') + L('ВІДЕО', 'VIDEO'));
        if (ym) { badge.alt = ''; badge.draggable = false; badge.referrerPolicy = 'no-referrer'; badge.onerror = () => { badge.style.visibility = 'hidden'; }; badge.src = 'https://i.ytimg.com/vi/' + ym[1] + '/default.jpg'; }
        const info = el('div', 'mus-item-info', `<b>${escH(it.title || it.url)}</b><small>${escH(it.url)}</small>`);
        const actions = el('div', 'mus-item-acts');

        const playBtn = el('button', 'mini-btn mus-btn-play' + (isCurrent ? ' active' : ''), ydIco(isCurrent ? 'pause' : 'play') + (isCurrent ? L('АКТИВНО', 'ACTIVE') : L('УВІМКНУТИ', 'PLAY')));
        playBtn.type = 'button';
        playBtn.onclick = () => {
          if (!window.ydVideoPlay(idx)) setSt(HOST ? L('Не вдалося увімкнути: або йде інше завантаження, або це не відео-посилання.', 'Could not start: another download is running or this is not a video link.') : L('Це працює лише в окремій програмі (хост).', 'This works only in the standalone program (host).'), true);
          renderPl();
          if (typeof toast === 'function') toast(L('Увімкнено відео-шпалери: ', 'Enabled wallpaper: ') + (it.title || ''));
        };

        const delBtn = el('button', 'mini-btn mus-btn-del', ydIco('x')); delBtn.setAttribute('aria-label', L('Видалити', 'Delete'));
        delBtn.type = 'button';
        delBtn.onclick = () => {
          state.videoPlaylist.items.splice(idx, 1);
          if (state.videoPlaylist.curIdx >= state.videoPlaylist.items.length) {
            state.videoPlaylist.curIdx = Math.max(0, state.videoPlaylist.items.length - 1);
          }
          save();
          refreshPl();
        };

        actions.append(playBtn, delBtn);
        row.append(num, badge, info, actions);
        plList.append(row);
      });
    }
    /* part 33: ONE function brings every view of the video list in step (the list, the ready-video cards, the tab label, the Media Hub tile) */
    function refreshPl() { renderPl(); refreshCards(); if (tabList) tabList.textContent = L('СПИСОК ВІДЕО', 'VIDEO LIST') + ' (' + plItems().length + ')'; try { if (window.ydHubPaint) window.ydHubPaint(); } catch (_) {} }
    window.ydPlRefresh = refreshPl;

    /* ---------- TABS: the card was one very long column. Now: the top (what is on, the switch, the status and the download progress) always stays; below it one tab at a time ---------- */
    let tabList = null;
    const kids = [...c.children], top = [], groups = []; let gcur = null;
    kids.forEach(k => { if (k.classList.contains('mb-sec')) { gcur = []; groups.push(gcur); k.remove(); } else if (gcur) gcur.push(k); else top.push(k); });
    if (groups.length === 4) {
      const ytNodes = groups[1].filter(k => k !== pn); if (pn.parentNode === c) { c.insertBefore(pn, st.nextSibling); }   // the progress panel stays in view whatever tab is open
      const cPlKids = [...cPl.children].filter(k => !k.classList.contains('card-title'));
      const defs = [['file', L('ФАЙЛ', 'FILE'), groups[0]], ['yt', 'YOUTUBE', ytNodes], ['list', '', cPlKids], ['look', L('ВИГЛЯД І ЗВУК', 'LOOK & SOUND'), groups[2].concat(groups[3])]];
      const tabs = el('div', 'mb-tabs'); tabs.setAttribute('role', 'tablist'); c.append(tabs);
      const paneEls = {}, tabEls = {};
      const show = id => { mbTab = id; Object.keys(paneEls).forEach(k => { paneEls[k].hidden = k !== id; tabEls[k].classList.toggle('on', k === id); tabEls[k].setAttribute('aria-selected', String(k === id)); }); };
      defs.forEach(([id, name, nodes]) => {
        const b = el('button', 'mb-tab', name); b.type = 'button'; b.setAttribute('role', 'tab'); b.onclick = () => show(id); tabs.append(b); tabEls[id] = b;
        const pane = el('div', 'mb-pane'); pane.setAttribute('role', 'tabpanel'); pane.hidden = true; nodes.forEach(n => pane.append(n)); c.append(pane); paneEls[id] = pane;
      });
      tabList = tabEls.list; cPl.remove();
      tabs.onkeydown = e => { e.stopPropagation(); const ids = defs.map(d => d[0]), i = ids.indexOf(mbTab); if (e.key === 'ArrowRight') { show(ids[(i + 1) % ids.length]); tabEls[mbTab].focus(); } else if (e.key === 'ArrowLeft') { show(ids[(i + ids.length - 1) % ids.length]); tabEls[mbTab].focus(); } };
      show(paneEls[mbTab] ? mbTab : 'yt');
    } else sp.append(cPl);   // the layout is not the expected one: keep the old separate cards rather than lose anything
    refreshPl();
  }
  build(); ydMyBgApply();
  document.addEventListener('yd-state', () => { ydMyBgApply(); sync(); });   // harmless if never fired
  window.ydMyBgSync = () => { ydMyBgApply(); sync(); };
  const YTRX = /^https:\/\/((www|m|music)\.)?(youtube\.com|youtu\.be)\//i;
  window.ydVideoOk = u => !!(window.ydVideoUrl(u) || YTRX.test(String(u || '').trim()));
  /* play item idx of the video playlist as the wallpaper: a direct link at once, a YouTube link through the same download as the YOUTUBE block (the card polls it and applies the file) */
  window.ydVideoPlay = idx => {
    const pl = state.videoPlaylist, it = pl && pl.items && pl.items[idx]; if (!it) return false;
    pl.curIdx = idx; save();
    if (window.ydVideoUrl(it.url)) return window.ydMyBgSetUrl(it.url, it.title, 1);
    if (YTRX.test(it.url)) { const yin = $('ytIn'), ygo = $('ytGo'); if (!yin || !ygo || ygo.disabled) return false; yin.value = it.url; ytPlNext = true; ygo.click(); return true; }
    return false;
  };
  /* Release 1.4 part 19: a DIRECT https link to a video file (mp4 / m4v / webm / ogv) as the wallpaper. It is played from the link (nothing is downloaded or stored), so it needs the internet.
     ydVideoUrl(u) returns the clean link or '' (the same rule as sanitize() in script.js). Used by the Media Hub and by the playlist card. */
  window.ydVideoUrl = u => { u = String(u || '').trim(); return (u.length <= 2000 && /^https:\/\/[^\s\/@?#]+\/[^\s?#]*\.(mp4|m4v|webm|ogv)(\?[^\s#]*)?$/i.test(u)) ? u : ''; };
  window.ydMyBgSetUrl = (u, title, pl) => {   // pl = 1: started from the video playlist (then the playlist loop mode decides what happens at the end)
    const v = window.ydVideoUrl(u); if (!v || !HOST) return false;
    const old = M().f; Object.assign(state.mybg, {u: v, pl: pl ? 1 : 0, on: 1, f: '', w: '', wt: '', wf: '', wp: {}, yt: '', fn: String(title || '').replace(/[\u0000-\u001f<>]/g, '').slice(0, 90)});
    void old;   // 2.0: the old file stays in the own library (mb2.js)
    save(); ydMyBgApply(); sync(); return true;
  };
})();
