/* perf.js - Release 1.2 part 1: OPTIMIZATION (tab Edit -> ОПТИМІЗАЦІЯ / OPTIMIZATION).
   Loaded right after mega.js (before script.js) so that the profiler sees every timer from the very start.
   1) PROFILER (measures, changes nothing): FPS, worst frame, time spent in callbacks per module (file:line), active timers, requests to the host per second,
      JS memory, DOM nodes, canvases, running CSS animations, a scanner for heavy CSS (backdrop-filter, blur, big shadows), a small on-screen HUD,
      and a BEFORE / AFTER comparison. The wrappers only measure while the profiler is on (HUD switch or the tab is open); otherwise they pass straight through.
   2) SWITCHES (state.perf): the other files ask window.ydPf.* for a value (edge canvas resolution, FPS caps, poll rates ...).
      Master switch state.perf.on = 0 gives exactly the old behaviour (every ydPf.* returns the old constant). Defaults = the BALANCED preset.
   3) CSS switches are html classes: pf-nobd (no backdrop-filter), pf-noanim (UI animations run once), pf-still (frozen wallpaper), pf-lite2 (extra monitor). */
(function () {
  'use strict';
  const HOSTP = location.protocol === 'http:' && location.hostname === '127.0.0.1';
  const MONP = (typeof YD_MON === 'number') ? YD_MON : 0, SEC = HOSTP && MONP > 0;
  const $ = id => document.getElementById(id);

  /* ---------- settings ---------- */
  const OLD = {fpsD: 0, edgeRes: 100, dpr: 1.25, fps: 30, fps2: 30, fx: 70, sceneQ: 1.4, sceneFps: 30, noBd: 0, noAnim: 0, still: 0, lite2: 0, poll2: 0, audio: 60, dirty: 0, mdIdle: 0, adapt: 0, chaos: 1, hud: 0, under: 0};   // what the code did before this tab existed
  const BAL = {fpsD: 0, edgeRes: 50, dpr: 1, fps: 30, fps2: 30, fx: 110, sceneQ: 1, sceneFps: 60, noBd: 0, noAnim: 0, still: 0, lite2: 1, poll2: 1, audio: 80, dirty: 1, mdIdle: 1, adapt: 1, chaos: .8, hud: 0, under: 1};   // default
  const MAX = {fpsD: 0, edgeRes: 25, dpr: 1, fps: 20, fps2: 15, fx: 200, sceneQ: .7, sceneFps: 20, noBd: 1, noAnim: 1, still: 0, lite2: 1, poll2: 1, audio: 100, dirty: 1, mdIdle: 1, adapt: 1, chaos: .6, hud: 0};
  const LIGHT = {fpsD: 0, edgeRes: 50, dpr: 1, fps: 30, fps2: 20, fx: 70, sceneQ: 1.2, sceneFps: 60, noBd: 0, noAnim: 0, still: 0, lite2: 1, poll2: 1, audio: 60, dirty: 1, mdIdle: 1, adapt: 1, chaos: .9, hud: 0};   // LIGHT: changes you cannot see, scenes only a little slower
  const P = () => (typeof state !== 'undefined' && state && state.perf && typeof state.perf === 'object') ? state.perf : null;
  const isOn = () => { const p = P(); return !p || p.on !== 0; };
  function v(k) { const p = P(); if (p && p.on === 0) return OLD[k]; return (p && p[k] !== undefined && p[k] !== null) ? p[k] : BAL[k]; }
  const lite = () => SEC && !!v('lite2');
  const desk = () => !(window.ydFullNow && window.ydFullNow());   // Release 1.2 part 8.5: true = the normal desktop (not the fullscreen Edit)
  const deskF = () => (desk() && +v('fpsD')) || 0;   // FPS chosen for the desktop mode (0 = use the general values)

  /* ---------- profiler core ---------- */
  const PRF = {on: false, lab: new WeakMap(), acc: new Map(), net: new Map(), frames: 0, worst: 0, lastT: 0, lt: 0, ltMs: 0, cur: null, hist: [], misses: 0, missAt: 0, cb: null, sampler: 0, raf: 0, extra: 0};
  const IV = new Map(), WK = [];
  const oRAF = window.requestAnimationFrame.bind(window), oSI = window.setInterval.bind(window), oCI = window.clearInterval.bind(window), oST = window.setTimeout.bind(window), oFetch = window.fetch ? window.fetch.bind(window) : null;
  function srcOf() {
    try {
      const s = (new Error()).stack.split('\n');
      for (let i = 2; i < s.length; i++) { if (s[i].indexOf('perf.js') >= 0) continue; const m = s[i].match(/([A-Za-z0-9_.\-]+\.(?:js|html)):(\d+)/); if (m) return m[1] + ':' + m[2]; }
    } catch (_) {}
    return '?';
  }
  function labelOf(fn) {
    let l = PRF.lab.get(fn); if (l) return l;
    const now = performance.now(); if (now - PRF.missAt > 1000) { PRF.missAt = now; PRF.misses = 0; }
    if (++PRF.misses > 150) return 'other';   // transient closures: do not spend more than a few stack captures a second on them
    l = srcOf() + (fn.name && fn.name !== 'anonymous' ? ' ' + fn.name : ''); PRF.lab.set(fn, l); return l;
  }
  function meas(lab, fn, self, args) {
    const t = performance.now();
    try { return fn.apply(self, args); }
    finally { const d = performance.now() - t; let a = PRF.acc.get(lab); if (!a) { a = {n: 0, ms: 0, max: 0}; PRF.acc.set(lab, a); } a.n++; a.ms += d; if (d > a.max) a.max = d; }
  }
  window.requestAnimationFrame = function (cb) {
    if (!PRF.on || typeof cb !== 'function') return oRAF(cb);
    const lab = labelOf(cb) + ' (rAF)';
    return oRAF(function (ts) { return meas(lab, cb, this, [ts]); });
  };
  window.setTimeout = function (fn, ms) {
    if (!PRF.on || typeof fn !== 'function') return oST.apply(window, arguments);
    const a = Array.prototype.slice.call(arguments), lab = labelOf(fn) + ' (timeout)';
    a[0] = function () { return meas(lab, fn, this, arguments); };
    return oST.apply(window, a);
  };
  /* ONE BEAT for all slow timers. ~45 modules have their own setInterval of 0.5 - 60 s; each woke the page at its own moment. Now they are all called from one 250 ms beat
     (a timer of 700 ms comes at 750: nobody sees it). Faster timers stay exact. */
  const BEAT = new Map(); let beatId = 1e9, beatOn = 0;
  function beat() {
    const now = performance.now();
    BEAT.forEach(s => { if (now - s.at < s.ms - 20) return; s.at = now - s.at > s.ms * 2 ? now : s.at + s.ms; try { s.fn.apply(window, s.a); } catch (e) { oST(() => { throw e; }); } });
  }
  window.setInterval = function (fn, ms) {   // the registry of intervals is always kept (rare calls); the timing only while profiling
    const a = Array.prototype.slice.call(arguments);
    let src = '?';
    if (typeof fn === 'function') {
      src = srcOf() + (fn.name && fn.name !== 'anonymous' ? ' ' + fn.name : '');
      a[0] = function () { if (!PRF.on) return fn.apply(this, arguments); return meas(src + ' (' + (ms | 0) + ' ms)', fn, this, arguments); };
    }
    let id;
    if (typeof fn === 'function' && ms >= 500) { id = ++beatId; const n = performance.now(); BEAT.set(id, {fn: a[0], a: a.slice(2), ms: +ms, at: n - n % 250}); if (!beatOn) beatOn = oSI(beat, 250); }
    else id = oSI.apply(window, a);
    IV.set(id, {ms: ms | 0, src: src}); return id;
  };
  window.clearInterval = function (id) { IV.delete(id); if (!BEAT.delete(id)) oCI(id); };
  if (typeof window.ydEvery === 'function') {   // the worker ticker of mega.js
    const oE = window.ydEvery;
    window.ydEvery = function (ms, fn) {
      const src = srcOf() + (fn && fn.name ? ' ' + fn.name : ''); WK.push({ms: ms | 0, src: src});
      return oE(ms, function () { if (!PRF.on) return fn(); return meas(src + ' (' + (ms | 0) + ' ms, worker)', fn, null, []); });
    };
  }
  if (oFetch) window.fetch = function (u) {
    if (PRF.on) { try { const s = String(typeof u === 'string' ? u : (u && u.url) || ''); const k = s.replace(/^https?:\/\/[^/]+/, '').replace(/[?#].*$/, '') || '/'; PRF.net.set(k, (PRF.net.get(k) || 0) + 1); } catch (_) {} }
    return oFetch.apply(window, arguments);
  };
  try {
    if (window.PerformanceObserver) new PerformanceObserver(l => { l.getEntries().forEach(e => { PRF.lt++; PRF.ltMs += e.duration; }); }).observe({entryTypes: ['longtask']});
  } catch (_) {}

  function frameLoop(ts) {
    if (!PRF.on) { PRF.raf = 0; return; }
    PRF.raf = oRAF(frameLoop);
    if (PRF.lastT) { const d = ts - PRF.lastT; if (d > PRF.worst) PRF.worst = d; }
    PRF.lastT = ts; PRF.frames++;
  }
  const mb = n => (n / 1048576);
  function canvases() {
    const out = []; let px = 0;
    document.querySelectorAll('canvas').forEach(c => { const r = c.width * c.height; px += r; if (r > 0) out.push({n: (c.id || c.className || 'canvas'), w: c.width, h: c.height, mb: r * 4 / 1048576, vis: !!c.offsetParent || getComputedStyle(c).display !== 'none'}); });
    out.sort((a, b) => b.mb - a.mb); return {list: out, mb: px * 4 / 1048576};
  }
  function sample() {
    const dt = (performance.now() - (PRF.t0 || performance.now())) / 1000 || 1; PRF.t0 = performance.now();
    const s = {t: Date.now(), fps: PRF.frames / dt, worst: PRF.worst, lt: PRF.lt, ltMs: PRF.ltMs, js: 0, top: [], net: [], iv: IV.size + WK.length, ivHz: 0};
    let tot = 0; const rows = [];
    PRF.acc.forEach((a, k) => { tot += a.ms; rows.push({k: k, ms: a.ms / dt, n: a.n / dt, max: a.max}); });
    rows.sort((a, b) => b.ms - a.ms); s.js = tot / dt; s.top = rows.slice(0, 10);
    PRF.net.forEach((n, k) => s.net.push({k: k, n: n / dt})); s.net.sort((a, b) => b.n - a.n); s.netTotal = s.net.reduce((x, y) => x + y.n, 0);
    IV.forEach(i => { if (i.ms > 0) s.ivHz += 1000 / i.ms; }); WK.forEach(i => { if (i.ms > 0) s.ivHz += 1000 / i.ms; });
    if (performance.memory) { s.heap = mb(performance.memory.usedJSHeapSize); s.heapTot = mb(performance.memory.totalJSHeapSize); }
    PRF.extra++;
    if (PRF.extra % 3 === 1) {
      s.nodes = document.getElementsByTagName('*').length; const c = canvases(); s.cv = c; try { const an = document.getAnimations ? document.getAnimations() : []; s.anim = an.filter(a => a.playState === 'running').length; } catch (_) { s.anim = -1; }
      PRF.slow = {nodes: s.nodes, cv: c, anim: s.anim};
    } else if (PRF.slow) { s.nodes = PRF.slow.nodes; s.cv = PRF.slow.cv; s.anim = PRF.slow.anim; }
    s.paused = document.documentElement.classList.contains('yd-paused');
    PRF.acc.clear(); PRF.net.clear(); PRF.frames = 0; PRF.worst = 0;
    PRF.cur = s; PRF.hist.push(s); if (PRF.hist.length > 12) PRF.hist.shift();
    paintHud(s); if (PRF.cb) { try { PRF.cb(s); } catch (_) {} }
  }
  function wantProf() { return !!v('hud') && isOn() || PRF.ui; }
  function refreshProf() {
    const w = wantProf();
    if (w && !PRF.on) { PRF.on = true; PRF.t0 = performance.now(); PRF.frames = 0; PRF.worst = 0; PRF.acc.clear(); PRF.net.clear(); PRF.lastT = 0; PRF.raf = oRAF(frameLoop); PRF.sampler = oSI(sample, 1000); }
    else if (!w && PRF.on) { PRF.on = false; oCI(PRF.sampler); PRF.sampler = 0; PRF.cur = null; paintHud(null); }
  }
  /* averages over the last samples (for the before / after comparison) */
  function avg() {
    const h = PRF.hist.slice(-8); if (!h.length) return null;
    const m = f => h.reduce((a, s) => a + (f(s) || 0), 0) / h.length, last = h[h.length - 1];
    return {fps: m(s => s.fps), worst: Math.max.apply(null, h.map(s => s.worst)), js: m(s => s.js), heap: last.heap || 0, nodes: last.nodes || 0, iv: last.iv, ivHz: last.ivHz, net: m(s => s.netTotal), cv: last.cv ? last.cv.mb : 0, anim: last.anim, mon: MONP, t: Date.now()};
  }

  const U_EN = () => typeof state !== 'undefined' && !!state && state.uiLang === 'EN';   // part 48
  /* ---------- HUD on the wallpaper ---------- */
  function paintHud(s) {
    let h = $('pfHud');
    if (!s || !(v('hud') && isOn())) { if (h) h.remove(); return; }
    if (!h) { h = document.createElement('div'); h.id = 'pfHud'; (document.body || document.documentElement).appendChild(h); }
    const t = 'M' + MONP + ' · ' + s.fps.toFixed(0) + ' FPS (min ' + (s.worst > 0 ? Math.round(1000 / s.worst) : '-') + ') · JS ' + s.js.toFixed(1) + (U_EN() ? ' ms/s · ' : ' мс/с · ') + (s.heap ? s.heap.toFixed(0) + (U_EN() ? ' MB · ' : ' МБ · ') : '') + s.iv + (U_EN() ? ' timers · ' : ' таймерів · ') + s.netTotal.toFixed(0) + (U_EN() ? ' requests/s' : ' запитів/с') + (s.paused ? (U_EN() ? ' · ASLEEP' : ' · СПИТЬ') : '');
    if (h.textContent !== t) h.textContent = t;
  }

  /* ---------- the values the other files ask for ---------- */
  /* Release 1.2 part 8.3: ADAPTIVE QUALITY. When the wallpaper itself is slow (windowed desktop mode, weak GPU) the real frame time is measured:
     over ~30 ms -> level 1 (scenes <= 20 FPS, no backdrop-filter), still slow -> level 2 (scenes <= 15 FPS); fast again for ~8 s -> one level back. */
  const AD = {lv: 0, ema: 16, last: 0, slowN: 0, fastN: 0, run: false};
  const underFps = () => performance.now() - PF._uAt < 15000 ? 30 : 20;   // Stage 1 (F): the animation speed while windows cover the desktop: first a small step, then the full saving
  function adTick(ts) {
    if (!(isOn() && v('adapt'))) { AD.run = false; if (AD.lv) { AD.lv = 0; classes(); } return; }
    const d = ts - AD.last; AD.last = ts;
    if (document.hidden) { AD.last = 0; oST(() => oRAF(adTick), 4000); return; }
    if (d > 0 && d <= 250) AD.ema += (d - AD.ema) * .12;
    if (++AD.n % 30) { oRAF(adTick); return; }
    AD.last = 0; oST(() => oRAF(adTick), 3500);   // a short look every few seconds: measuring all the time kept the page awake 60 times a second
    if (AD.ema > 31 && AD.lv < 2) { if (++AD.slowN >= 2) { AD.lv++; AD.slowN = 0; AD.fastN = 0; classes(); } }
    else if (AD.ema < 21 && AD.lv > 0) { if (++AD.fastN >= 3) { AD.lv--; AD.fastN = 0; classes(); } }
    else { AD.slowN = 0; if (AD.ema >= 21) AD.fastN = 0; }
  }
  AD.n = 0;
  function adStart() { if (!AD.run && isOn() && v('adapt')) { AD.run = true; AD.last = 0; oRAF(adTick); } }
  const ecoFps = () => PF.eco > 1 ? 15 : PF.eco ? 30 : 99;
  const PF = window.ydPf = {
    eco: 0, setEco: n => { PF.eco = n; classes(); },   // eco.js: 1 = on battery, 2 = saving hard (the wallpaper stands still). Works also with the optimization off
    adLevel: () => AD.lv,
    chaosK: () => isOn() ? (v('chaos') || 1) * (AD.lv >= 2 ? .8 : 1) : 1,
    on: isOn, v: v, snap: avg,
    afk: false,   // set by mega.js: nobody at the PC -> the wallpaper is NOT frozen, it just redraws once per second
    /* Stage 1 (F): UNDER WINDOWS. mega.js sets it when other windows cover a good part of this monitor or a program on it has the focus (you work, the desktop
       is only seen in the gaps). Then the animations run at 30, later 20 FPS: the programs in front get the GPU. The glass keeps its blur: taking it away made every widget
       blink at each change of the window. Back to full quality as soon as the desktop is free. Switch: OPTIMIZATION -> "Lighter under windows" (state.perf.under). */
    under: false,
    _under: false, _held: false,   // what mega.js says / the first-run wizard is open. (The flag used to share the name of the function below, so it was always "true": 20 FPS and no glass blur for ever)
    setUnder: on => { PF._under = !!on; const u = (PF._under || PF._held) && !!v('under'); if (u === PF.under) return; PF.under = u; PF._uAt = performance.now(); classes(); }, _uAt: 0,
    hold: on => { PF._held = !!on; PF.setUnder(PF._under); },   // the first-run wizard: the wallpaper goes lighter while the sheet is open
    fpsMs: def => { if (PF.afk) return 1000; const u = Math.max(PF.under ? Math.max(8, 1000 / underFps() - 3) : 0, PF.eco ? 1000 / ecoFps() - 3 : 0); if (!isOn()) return Math.max(def, u); let f = lite() ? v('fps2') : v('fps'); const d = deskF(); if (d) f = lite() ? Math.min(d, f) : d; return Math.max(u, f >= 60 ? 1 : Math.max(8, 1000 / f - 3)); },
    edgeScale: () => (v('edgeRes') || 100) / 100,
    dprCap: def => isOn() ? v('dpr') : def,
    fxMs: def => isOn() ? v('fx') : def,
    audioMs: def => !isOn() ? def : (lite() ? Math.max(v('audio'), 120) : v('audio')),
    sceneQ: def => isOn() ? v('sceneQ') : def,
    sceneFps: def => { if (PF.afk) return 1; return Math.min(PF.under ? underFps() : 999, ecoFps(), PF._sceneFps(def)); },
    _sceneFps: def => { if (!isOn()) return def; const cap = AD.lv >= 2 ? 20 : AD.lv >= 1 ? 30 : 99, d = deskF(); if (d) return Math.min(lite() ? Math.min(d, v('fps2')) : d, cap); return Math.min(def, lite() ? Math.min(v('sceneFps'), v('fps2')) : v('sceneFps'), cap); },
    still: () => PF.eco > 1 || isOn() && !!v('still'),
    /* the next frame of a loop that draws `fps` times a second. A plain requestAnimationFrame loop wakes the whole page 60 times a second to draw 30 pictures;
       this sleeps in between, and all loops wake on the same beat (one page update for all of them). */
    next: (cb, fps) => {
      if (!(fps < 50)) return requestAnimationFrame(cb);
      const T = 1000 / fps; let w = T - performance.now() % T; if (w < T * .4) w += T;
      setTimeout(() => requestAnimationFrame(cb), Math.max(0, w - 8));
    },
    statePollMs: def => (isOn() && v('poll2')) ? Math.max(def, 2500) : def,
    sysSkip: () => { if (!(isOn() && lite())) return false; PF._sy = (PF._sy || 0) + 1; return PF._sy % 3 !== 0; },
    dirtyOk: () => {   // the 0.7 s safety net of script.js serialises the whole state: only while you are working, otherwise about every 6 s
      if (!(isOn() && v('dirty'))) return true;
      PF._dk = (PF._dk || 0) + 1; return (performance.now() - PF._act < 5000) || PF._dk % 8 === 0;
    },
    mdSkip: MD => {   // widgets2.js mdPoll: nothing plays -> ask every 3 s; extra monitor -> every 2.5 s
      if (!isOn() || !(v('mdIdle') || lite())) return false;
      const now = performance.now(); if (MD.busy || MD.drag || (MD.sw && now < MD.sw)) return false;
      let gap = 0; if (lite()) gap = 2500; else if (v('mdIdle') && !MD.ok) gap = 3000;
      if (gap && now - (PF._md || 0) < gap) return true; PF._md = now; return false;
    },
    _act: 0
  };
  ['pointerdown', 'keydown', 'input', 'change', 'wheel', 'touchstart'].forEach(e => window.addEventListener(e, () => { PF._act = performance.now(); }, {capture: true, passive: true}));

  let bdT = 0; const oCT = window.clearTimeout.bind(window);
  function classes() {
    const h = document.documentElement, on = isOn();
    /* the glass goes / comes back with a short fade (perf.css), not with a jump; the automatic quality takes it only at its second step */
    const nb = on && (!!v('noBd') || (!!v('adapt') && AD.lv >= 2));
    if (nb !== h.classList.contains('pf-nobd')) { h.classList.add('pf-bdfade'); oCT(bdT); bdT = oST(() => h.classList.remove('pf-bdfade'), 900); h.classList.toggle('pf-nobd', nb); }
    adStart(); h.classList.toggle('yd-under', PF.under); h.classList.toggle('pf-noanim', on && !!v('noAnim'));
    h.classList.toggle('pf-still', PF.still()); h.classList.toggle('pf-lite2', on && lite());
  }

  /* ---------- the tab ---------- */
  const lang = () => (typeof state !== 'undefined' && state && state.uiLang === 'EN') ? 1 : 0;
  const L = (a) => a[lang()];
  const SEGS = {
    edgeRes: [[100, '100%', '100%'], [50, '50%', '50%'], [25, '25%', '25%']],
    dpr: [[1, '1×', '1×'], [1.25, '1.25× (було)', '1.25× (old)']],
    fps: [[15, '15', '15'], [20, '20', '20'], [30, '30', '30'], [60, '60', '60']],
    fps2: [[10, '10', '10'], [15, '15', '15'], [20, '20', '20'], [30, '30', '30']],
    fx: [[70, '14 Гц (було)', '14 Hz (old)'], [110, '9 Гц', '9 Hz'], [200, '5 Гц', '5 Hz']],
    sceneQ: [[1.4, 'висока (було)', 'high (old)'], [1.2, 'трохи нижча', 'slightly lower'], [1, 'звичайна', 'normal'], [.7, 'низька', 'low']],
    fpsD: [[0, 'як вище', 'as above'], [15, '15', '15'], [20, '20', '20'], [30, '30', '30'], [60, '60', '60'], [120, '120', '120'], [999, 'без ліміту', 'no limit']],
    sceneFps: [[15, '15', '15'], [20, '20', '20'], [30, '30', '30'], [60, '60', '60']],
    audio: [[60, '60 мс (було)', '60 ms (old)'], [80, '80 мс', '80 ms'], [100, '100 мс', '100 ms'], [120, '120 мс', '120 ms']]
  };
  const CARDS = [
    {id: 'gpu', t: ['ГРАФІКА (GPU)', 'GRAPHICS (GPU)'], p: ['Усе, що перемальовується на екрані. Найбільше дають роздільність країв, FPS і backdrop-filter.', 'Everything that is repainted on screen. Edge resolution, FPS and backdrop-filter give the most.'], rows: [
      {k: 'edgeRes', seg: 1, t: ['Роздільність канвасу країв екрана', 'Resolution of the screen-edge canvas'], d: ['Світіння й так розмите, тому 50% майже не видно, а пікселів удвічі менше по кожній осі (у 4 рази всього). 25% = у 16 разів менше.', 'The glow is soft anyway, so 50% is hardly visible but has 4 times fewer pixels. 25% = 16 times fewer.']},
      {k: 'dpr', seg: 1, t: ['Чіткість смуг звуку (щільність пікселів)', 'Sharpness of the sound bars (pixel density)'], d: ['На 4K або з масштабом Windows понад 100% 1× набагато легше, на око різниця мала.', 'On 4K or with Windows scaling above 100%, 1× is much lighter and the difference is small.']},
      {k: 'fps', seg: 1, t: ['FPS смуг і країв екрана', 'FPS of the bars and screen edges'], d: ['Менше кадрів = менше роботи для CPU і GPU. 30 було раніше; 20 ще плавно для світіння.', 'Fewer frames = less work for the CPU and GPU. 30 was the old value; 20 is still smooth for a glow.']},
      {k: 'fps2', seg: 1, t: ['FPS на другому моніторі', 'FPS on the extra monitor'], d: ['Працює, коли ввімкнено «Полегшений режим другого монітора».', 'Works when the "Light mode of the extra monitor" is on.']},
      {k: 'fx', seg: 1, t: ['Оновлення світіння віджетів і годинника', 'Update rate of the widget / clock glow'], d: ['box-shadow і text-shadow з великим розмиттям перемальовуються при кожній зміні. Рідше = дешевше для GPU, світіння трохи «ступінчастіше».', 'box-shadow / text-shadow with a big blur are repainted at every change. Less often = cheaper for the GPU, the glow is a bit more stepped.']},
      {k: 'sceneQ', seg: 1, t: ['Якість анімованих шпалер (канваси сцен)', 'Quality of animated wallpapers (scene canvases)'], d: ['Розмір внутрішнього полотна сцен. Низька = у ~2 рази менше пікселів.', 'Size of the inner canvas of the scenes. Low = about 2 times fewer pixels.']},
      {k: 'sceneFps', seg: 1, t: ['FPS анімованих шпалер', 'FPS of animated wallpapers'], d: ['Верхня межа для канвас-сцен (CSS-сцени керуються браузером).', 'Upper limit for canvas scenes (CSS scenes are driven by the browser).']},
      {k: 'fpsD', seg: 1, t: ['FPS на робочому столі (не повний екран)', 'FPS on the desktop (not fullscreen)'], d: ['Для звичайного режиму, коли шпалери стоять за іконками (смуги, краї й анімовані сцени). «як вище» = беруться загальні значення. У повному екрані редагування працюють загальні значення. Авто-якість усе одно може знизити FPS, якщо шпалери гальмують.', 'For the normal mode, when the wallpaper sits behind the icons (bars, edges and animated scenes). "as above" = the general values are used. In the fullscreen Edit the general values work. Auto quality can still lower the FPS if the wallpaper is slow.']},
      {k: 'adapt', sw: 1, t: ['Авто-якість (знижувати, коли шпалери гальмують)', 'Auto quality (lower it when the wallpaper is slow)'], d: ['Міряє справжній час кадру. Якщо шпалери гальмують (особливо у віконному режимі), сцени йдуть на 30, потім на 20 FPS і плавно зникає розмиття скла; коли стає легко, якість повертається сама.', 'Measures the real frame time. If the wallpaper is slow (especially in windowed mode), scenes drop to 30, then 20 FPS and the glass blur fades out; when it is smooth again the quality comes back by itself.']},
      {k: 'under', sw: 1, t: ['Легше під вікнами', 'Lighter under windows'], d: ['Коли вікна програм закривають більшу частину столу або ти працюєш в іншій програмі, анімації йдуть на 20-30 FPS, а відеокарта лишається програмам. Щойно стіл вільний, повна якість повертається.', 'When program windows cover most of the desktop or you work in another program, animations run at 20-30 FPS and the graphics card is left to the programs. As soon as the desktop is free, full quality comes back.']},
      {k: 'noBd', sw: 1, t: ['Вимкнути backdrop-filter (скло за панелями)', 'Turn off backdrop-filter (glass behind panels)'], d: ['Розмиття того, що за панеллю, дуже дороге на великих площах, особливо над анімованими шпалерами. Панелі лишаються напівпрозорими, без розмиття.', 'Blurring what is behind a panel is very expensive on big areas, especially over animated wallpapers. Panels stay translucent, just not blurred.']},
      {k: 'noAnim', sw: 1, t: ['Зупиняти нескінченні CSS-анімації інтерфейсу', 'Stop endless CSS animations of the interface'], d: ['Пульсації кнопок, дзвінок таймера тощо програються один раз. Анімації шпалер і курсора лишаються.', 'Button pulses, the timer ring etc. play once. Wallpaper and cursor animations stay.']},
      {k: 'still', sw: 1, t: ['Заморозити анімацію шпалер', 'Freeze the wallpaper animation'], d: ['Шпалери стають статичною картинкою: канвас-сцени не малюються, CSS-анімації на паузі. Найбільша економія, але шпалери «мертві».', 'The wallpaper becomes a still picture: canvas scenes are not drawn, CSS animations are paused. The biggest saving, but the wallpaper is "dead".']}
    ]},
    {id: 'cpu', t: ['ПРОЦЕСОР І ЗАПИТИ', 'CPU AND REQUESTS'], p: ['Таймери, опитування програми-хоста і другий монітор (там працює повна копія сторінки).', 'Timers, polling of the host program and the extra monitor (it runs a full copy of the page).'], rows: [
      {k: 'lite2', sw: 1, t: ['Полегшений режим другого монітора', 'Light mode of the extra monitor'], d: ['Другий монітор малює з нижчим FPS, рідше питає звук і плеєр, рідше читає стан. Основний монітор не змінюється.', 'The extra monitor draws at a lower FPS and asks for sound and the player less often. The main monitor is not changed.']},
      {k: 'poll2', sw: 1, t: ['Стан другого монітора раз на 2,5 с', 'State of the extra monitor every 2.5 s'], d: ['Було раз на секунду: завантажується весь файл налаштувань.', 'It was once a second: the whole settings file is loaded.']},
      {k: 'audio', seg: 1, t: ['Як часто питати звук у програми', 'How often to ask the program for sound'], d: ['60 мс = 16 запитів на секунду (було). На другому моніторі в полегшеному режимі не частіше 120 мс.', '60 ms = 16 requests a second (old). On the extra monitor in light mode not more often than 120 ms.']},
      {k: 'mdIdle', sw: 1, t: ['Рідше питати плеєр, коли нічого не грає', 'Ask the player less often when nothing plays'], d: ['Раз на 3 с замість раз на секунду. Коли щось заграє, віджет це побачить за кілька секунд.', 'Every 3 s instead of every second. When something starts playing, the widget notices within a few seconds.']},
      {k: 'dirty', sw: 1, t: ['Розумна перевірка збереження', 'Smart save check'], d: ['Раніше кожні 0,7 с увесь стан перетворювався на текст (JSON), щоб побачити зміни. Тепер так лише поки ти працюєш, а в спокої раз на ~6 с. Саме збереження не змінюється.', 'Before, the whole state was turned into text (JSON) every 0.7 s to look for changes. Now only while you work, otherwise about every 6 s. Saving itself is unchanged.']}
    ]},
    {id: 'mem', t: ['ПАМ’ЯТЬ', 'MEMORY'], p: ['Що тримається в пам’яті без потреби.', 'What is kept in memory without need.'], rows: [
    ]}
  ];
  const S = {
    tab: ['ОПТИМІЗАЦІЯ', 'OPTIMIZATION'], head: ['ОПТИМІЗАЦІЯ', 'OPTIMIZATION'],
    sub: ['Профайлер показує, що вантажить комп’ютер, а перемикачі нижче це зменшують. Кожну зміну можна вимкнути.', 'The profiler shows what loads the computer, the switches below reduce it. Every change can be turned off.'],
    mT: ['ЗАГАЛЬНИЙ ПЕРЕМИКАЧ І НАБОРИ', 'MASTER SWITCH AND SETS'],
    mL: ['Оптимізація увімкнена', 'Optimization is on'],
    mS: ['ВИМК = усе працює точно як у Release 1.1 (усі перемикачі нижче ігноруються).', 'OFF = everything works exactly as in Release 1.1 (all switches below are ignored).'],
    pOld: ['ЯК БУЛО', 'AS BEFORE'], pLight: ['ЛЕГКА', 'LIGHT'], pBal: ['СЕРЕДНЯ (рекомендовано)', 'MEDIUM (recommended)'], pMax: ['СЕРЙОЗНА', 'HEAVY'],
    pH: ['Набір ставить усі перемикачі одразу, потім кожен можна змінити окремо. Зміни застосовуються й на другому моніторі (він сам перезавантажиться).', 'A set puts every switch at once, then each can be changed on its own. Changes reach the extra monitor too (it reloads itself).'],
    prT: ['ПРОФАЙЛЕР', 'PROFILER'],
    prP: ['Вимірює, поки відкрита ця вкладка або ввімкнено панель на шпалерах. Саме вимірювання трохи вантажить, тож закривай вкладку, коли не дивишся.', 'It measures while this tab is open or the on-screen panel is on. Measuring itself costs a little, so close the tab when you are not looking.'],
    hudL: ['Панель FPS на шпалерах', 'FPS panel on the wallpaper'],
    hudS: ['Маленький рядок у кутку (FPS, навантаження JS, пам’ять, таймери). Видно на кожному моніторі окремо: так можна порівняти один і два монітори.', 'A small line in the corner (FPS, JS load, memory, timers). Shown on each monitor separately, so you can compare one and two monitors.'],
    live: ['Зараз', 'Now'],
    topT: ['ЧАС У ФУНКЦІЯХ ЗА СЕКУНДУ (топ)', 'TIME IN FUNCTIONS PER SECOND (top)'],
    topH: ['файл:рядок, функція · мс/с · викликів/с · найдовший виклик', 'file:line, function · ms/s · calls/s · longest call'],
    netT: ['ЗАПИТИ ДО ПРОГРАМИ-ХОСТА (за секунду)', 'REQUESTS TO THE HOST PROGRAM (per second)'],
    ivT: ['АКТИВНІ ТАЙМЕРИ', 'ACTIVE TIMERS'],
    cvT: ['ПОЛОТНА (CANVAS)', 'CANVASES'],
    sysT: ['СИСТЕМНІ РЕСУРСИ WINDOWS (RAM / SSD)', 'WINDOWS SYSTEM RESOURCES (RAM / SSD)'],
    btnStress: ['СТРЕС-ТЕСТ (ЩО НАВАНТАЖУЄ НАЙБІЛЬШЕ)', 'STRESS TEST (BOTTLENECK DETECTOR)'],
    stressHint: ['Запускає автоматичний тест, по черзі навантажуючи скло, сцени та анімації для точного пошуку вузького місця.', 'Runs an automated test stressing glass, canvas scenes and animations to detect the exact bottleneck.'],
    btnA: ['ЗАПИСАТИ «ДО»', 'SAVE "BEFORE"'], btnB: ['ЗАПИСАТИ «ПІСЛЯ»', 'SAVE "AFTER"'], btnC: ['КОПІЮВАТИ ЗВІТ', 'COPY REPORT'], btnD: ['ДІАГНОСТИКА: КОПІЮВАТИ (плеєр, гучність, музика, клавіші)', 'DIAGNOSTICS: COPY (player, volume, music, keys)'], btnS: ['ШУКАТИ ВАЖКІ СТИЛІ', 'SCAN HEAVY STYLES'],
    cmpT: ['ПОРІВНЯННЯ «ДО» / «ПІСЛЯ»', 'COMPARE "BEFORE" / "AFTER"'],
    cmpP: ['Натисни «ДО», змінюй перемикачі, дай пройти 10 секунд, натисни «ПІСЛЯ». Записується середнє за останні ~8 с цього монітора.', 'Press "BEFORE", change switches, wait 10 seconds, press "AFTER". The average of the last ~8 s of this monitor is saved.'],
    scanN: ['Шукаю…', 'Scanning…'], scanNo: ['Важких стилів на великих площах не знайдено.', 'No heavy styles found on big areas.'],
    noProf: ['Профайлер ще збирає дані… (перша цифра за секунду)', 'The profiler is still collecting data… (first numbers in a second)'],
    reload: ['ПЕРЕЗАВАНТАЖИТИ СТОРІНКУ', 'RELOAD THE PAGE'],
    rst: ['СКИНУТИ ВСЕ НА ЦІЙ ВКЛАДЦІ', 'RESET EVERYTHING ON THIS TAB'],
    mdE: ['ЛЕГКО', 'EASY'], mdD: ['ДОКЛАДНО', 'DETAILED'],
    eT: ['ЯК ТВІЙ КОМП’ЮТЕР?', 'HOW IS YOUR COMPUTER DOING?'],
    eP: ['Натисни кнопку, яка найкраще пасує. Більше нічого робити не треба. Якщо стало гірше чи краще, просто натисни іншу.', 'Press the button that fits best. Nothing else to do. If it gets worse or better, just press another one.'],
    eMax: ['Дуже лагає', 'It lags a lot'], eMaxS: ['Найбільша економія. Шпалери трохи простіші, зате плавно.', 'Biggest saving. The wallpaper is a bit simpler but smooth.'],
    eBal: ['Трохи лагає (рекомендовано)', 'It lags a little (recommended)'], eBalS: ['Золота середина: майже не видно різниці, а комп’ютер дихає легше.', 'The golden middle: hardly any visible difference, the computer breathes easier.'],
    eLow: ['Майже не лагає', 'It hardly lags'], eLowS: ['Тільки зміни, яких не видно.', 'Only changes you cannot see.'],
    eOld: ['Потужний ПК, максимум краси', 'Powerful PC, maximum beauty'], eOldS: ['Оптимізація вимкнена: усе як було, нічого не урізано.', 'Optimization off: everything as it was, nothing cut.'],
    eFps: ['Зараз', 'Now'], eGood: ['відмінно', 'excellent'], eOk: ['нормально', 'fine'], eBad: ['лагає', 'lagging'],
    eS1: ['Прибрати розмиття скла', 'Remove glass blur'], eS1d: ['Розмите скло гарне, але сильно вантажить відеокарту.', 'Blurred glass looks nice but loads the graphics card a lot.'],
    eS2: ['Заморозити шпалери', 'Freeze the wallpaper'], eS2d: ['Картинка стоїть, віджети живі. Найбільше економить.', 'The picture stands still, widgets stay alive. Saves the most.'],
    eS3: ['Полегшити другий монітор', 'Lighten the second monitor'], eS3d: ['Другий екран малює простіше й рідше.', 'The second screen draws simpler and less often.'],
    copied: ['Звіт скопійовано', 'Report copied'], noMem: ['пам’ять JS недоступна в цьому браузері', 'JS memory is not available in this browser']
  };
  const t = k => S[k][lang()];
  const esc = s => String(s).replace(/[&<>"]/g, c => ({'&': '&amp;', '<': '&lt;', '>': '&gt;', '"': '&quot;'}[c]));
  let root = null, built = false, scanRes = null, scanning = false;

  function setP(k, val) {
    if (typeof state === 'undefined') return;
    state.perf = Object.assign({}, state.perf || {}); state.perf[k] = val;
    try { save(); } catch (_) {} classes(); refreshProf(); render();
  }
  function setMany(o) {
    state.perf = Object.assign({}, o); try { save(); } catch (_) {} classes(); refreshProf(); render();
  }
  function rowHtml(r) {
    if (r.sw) return '<div class="switch-row" data-row="' + r.k + '"><div class="switch-text"><b data-r="' + r.k + ':t"></b><small data-r="' + r.k + ':d"></small></div><button class="switch" type="button" role="switch" data-sw="' + r.k + '" aria-checked="false"><i></i></button></div>';
    return '<div class="switch-row pf-segrow" data-row="' + r.k + '"><div class="switch-text"><b data-r="' + r.k + ':t"></b><small data-r="' + r.k + ':d"></small></div><div class="seg">' +
      SEGS[r.k].map((o, i) => '<button class="mini-btn" type="button" data-seg="' + r.k + '" data-i="' + i + '" data-l="' + esc(o[1]) + '|' + esc(o[2]) + '"></button>').join('') + '</div></div>';
  }
  function build() {
    if (built || !root) return; built = true;
    let h = '<div class="pf-mode"><button id="pfModeE" class="wide-btn" type="button" data-k="mdE"></button><button id="pfModeD" class="wide-btn" type="button" data-k="mdD"></button></div>';
    h += '<div class="layout-card move-card pf-card pf-ecard"><div class="card-title sp" data-k="eT"></div><p class="ex-hint" data-k="eP"></p>' +
      '<div class="pf-live" id="pfEFps"></div>' +
      '<div class="pf-btns pf-big">' + [['pfEMax', 'eMax', 'eMaxS'], ['pfEBal', 'eBal', 'eBalS'], ['pfELow', 'eLow', 'eLowS'], ['pfEOld', 'eOld', 'eOldS']].map(a => '<button id="' + a[0] + '" class="wide-btn pf-bigbtn" type="button"><b data-k="' + a[1] + '"></b><small data-k="' + a[2] + '"></small></button>').join('') + '</div>' +
      [['noBd', 'eS1'], ['still', 'eS2'], ['lite2', 'eS3']].map(a => '<div class="switch-row"><div class="switch-text"><b data-k="' + a[1] + '"></b><small data-k="' + a[1] + 'd"></small></div><button class="switch" type="button" role="switch" data-sw="' + a[0] + '" aria-checked="false"><i></i></button></div>').join('') +
      '<div class="pf-live" id="pfESys"></div>' +
      '<div class="pf-btns"><button id="pfEStress" class="wide-btn pf-stress-btn" type="button"><b data-k="btnStress"></b></button></div>' +
      '<div class="pf-tbl" id="pfEStressOut"></div>' +
      '<div class="pf-live" id="pfEGpu"></div></div>';
    h += '<div class="layout-card move-card pf-card"><div class="card-title sp" data-k="mT"></div>' +
      '<div class="switch-row"><div class="switch-text"><b data-k="mL"></b><small data-k="mS"></small></div><button id="pfMaster" class="switch" type="button" role="switch" aria-checked="true"><i></i></button></div>' +
      '<div class="pf-btns"><button id="pfPOld" class="wide-btn" type="button" data-k="pOld"></button><button id="pfPLight" class="wide-btn" type="button" data-k="pLight"></button><button id="pfPBal" class="wide-btn" type="button" data-k="pBal"></button><button id="pfPMax" class="wide-btn" type="button" data-k="pMax"></button></div>' +
      '<p class="ex-hint" data-k="pH"></p></div>';
    h += '<div class="layout-card move-card pf-card"><div class="card-title sp" data-k="prT"></div><p class="ex-hint" data-k="prP"></p>' +
      '<div class="switch-row"><div class="switch-text"><b data-k="hudL"></b><small data-k="hudS"></small></div><button id="pfHudSw" class="switch" type="button" role="switch" aria-checked="false" data-sw="hud"><i></i></button></div>' +
      '<div class="pf-live" id="pfLive"></div>' +
      '<div class="pf-sub" data-k="sysT"></div><div class="pf-tbl" id="pfSys"></div>' +
      '<div class="pf-sub" data-k="topT"></div><div class="pf-hint" data-k="topH"></div><div class="pf-tbl" id="pfTop"></div>' +
      '<div class="pf-sub" data-k="netT"></div><div class="pf-tbl" id="pfNet"></div>' +
      '<div class="pf-sub" data-k="ivT"></div><div class="pf-tbl" id="pfIv"></div>' +
      '<div class="pf-sub" data-k="cvT"></div><div class="pf-tbl" id="pfCv"></div>' +
      '<div class="pf-btns"><button id="pfStress" class="wide-btn pf-stress-btn" type="button"><b data-k="btnStress"></b></button></div>' +
      '<p class="ex-hint" data-k="stressHint"></p>' +
      '<div class="pf-tbl" id="pfStressOut"></div>' +
      '<div class="pf-btns"><button id="pfScan" class="wide-btn" type="button" data-k="btnS"></button><button id="pfCopy" class="wide-btn" type="button" data-k="btnC"></button></div>' +
      '<div class="pf-btns"><button id="pfDiag" class="wide-btn" type="button" data-k="btnD"></button></div>' +
      '<div class="pf-tbl" id="pfScanOut"></div></div>';
    h += '<div class="layout-card move-card pf-card"><div class="card-title sp" data-k="cmpT"></div><p class="ex-hint" data-k="cmpP"></p>' +
      '<div class="pf-btns"><button id="pfSnapA" class="wide-btn" type="button" data-k="btnA"></button><button id="pfSnapB" class="wide-btn" type="button" data-k="btnB"></button></div><div class="pf-tbl" id="pfCmp"></div></div>';
    CARDS.forEach(c => { h += '<div class="layout-card move-card pf-card"><div class="card-title sp" data-c="' + c.id + ':t"></div><p class="ex-hint" data-c="' + c.id + ':p"></p>' + (c.id === 'gpu' ? '<div class=\"pf-live\" id=\"pfGpu\"></div>' : '') + c.rows.map(rowHtml).join('') + (c.id === 'mem' ? '<div class="pf-live" id="pfMem"></div><div class="pf-btns"><button id="pfReload" class="wide-btn" type="button" data-k="reload"></button></div>' : '') + '</div>'; });
    h += '<div class="layout-card move-card pf-card"><button id="pfReset" class="wide-btn" type="button" data-k="rst"></button></div>';
    root.innerHTML = h;
    root.addEventListener('click', e => {
      const sw = e.target.closest('[data-sw]'); if (sw) { const k = sw.dataset.sw, nv = v(k) ? 0 : 1; if (!isOn() && sw.closest('.pf-ecard')) { setMany(Object.assign({}, BAL, {on: 1, hud: v('hud') ? 1 : 0, fpsD: +v('fpsD') || 0}, {[k]: nv})); } else setP(k, nv); return; }
      const sg = e.target.closest('[data-seg]'); if (sg) { const k = sg.dataset.seg; setP(k, SEGS[k][+sg.dataset.i][0]); return; }
    });
    $('pfMaster').onclick = () => setP('on', isOn() ? 0 : 1);
    $('pfModeE').onclick = () => setMode('easy'); $('pfModeD').onclick = () => setMode('full');
    const keepV = () => ({hud: v('hud') ? 1 : 0, fpsD: +v('fpsD') || 0});
    $('pfEMax').onclick = () => setMany(Object.assign({}, MAX, {on: 1}, keepV()));
    $('pfEBal').onclick = () => setMany(Object.assign({}, BAL, {on: 1}, keepV()));
    $('pfELow').onclick = () => setMany(Object.assign({}, LIGHT, {on: 1}, keepV()));
    $('pfEOld').onclick = () => setMany(Object.assign({}, OLD, {on: 0}));
    $('pfPOld').onclick = () => setMany(Object.assign({}, OLD, {on: 0}));
    $('pfPLight').onclick = () => setMany(Object.assign({}, LIGHT, {on: 1, hud: v('hud') ? 1 : 0, fpsD: +v('fpsD') || 0}));
    $('pfPBal').onclick = () => setMany(Object.assign({}, BAL, {on: 1, hud: v('hud') ? 1 : 0, fpsD: +v('fpsD') || 0}));
    $('pfPMax').onclick = () => setMany(Object.assign({}, MAX, {on: 1, hud: v('hud') ? 1 : 0, fpsD: +v('fpsD') || 0}));
    $('pfReset').onclick = () => { const hud = v('hud'); setMany(Object.assign({}, BAL, {on: 1, hud: hud ? 1 : 0})); };
    $('pfReload').onclick = () => { try { save(); } catch (_) {} setTimeout(() => location.reload(), 200); };
    $('pfCopy').onclick = copyReport; $('pfScan').onclick = scan; $('pfDiag').onclick = copyDiag;
    $('pfSnapA').onclick = () => snapSave('A'); $('pfSnapB').onclick = () => snapSave('B');
    const ps = $('pfStress'); if (ps) ps.onclick = runStressTest;
    const pes = $('pfEStress'); if (pes) pes.onclick = runStressTest;
    texts(); render();
  }
  const MODEK = 'ydPfMode';
  function getMode() { try { return localStorage.getItem(MODEK) === 'full' ? 'full' : 'easy'; } catch (_) { return 'easy'; } }
  function setMode(m) { try { localStorage.setItem(MODEK, m); } catch (_) {} render(); }
  let lastLang = -1;
  function texts() {
    root.querySelectorAll('[data-k]').forEach(e => { const x = t(e.dataset.k); if (e.textContent !== x) e.textContent = x; });
    root.querySelectorAll('[data-c]').forEach(e => { const [id, f] = e.dataset.c.split(':'), c = CARDS.find(c => c.id === id); const x = L(c[f]); if (e.textContent !== x) e.textContent = x; });
    root.querySelectorAll('[data-r]').forEach(e => { const [k, f] = e.dataset.r.split(':'); let r = null; CARDS.some(c => (r = c.rows.find(r => r.k === k))); const x = L(r[f]); if (e.textContent !== x) e.textContent = x; });
    root.querySelectorAll('[data-l]').forEach(e => { const x = e.dataset.l.split('|')[lang()]; if (e.textContent !== x) e.textContent = x; });
    const tb = $('perfTab'); if (tb && tb.textContent !== t('tab')) tb.textContent = t('tab');
    const hh = $('pfH'); if (hh && hh.textContent !== t('head')) hh.textContent = t('head');
    const pp = $('pfP'); if (pp && pp.textContent !== t('sub')) pp.textContent = t('sub');
    lastLang = lang();
  }
  function render() {
    if (!built) return;
    const on = isOn(); const m = $('pfMaster'); m.classList.toggle('on', on); m.setAttribute('aria-checked', String(on));
    root.classList.toggle('pf-off', !on);
    root.querySelectorAll('[data-sw]').forEach(b => { const a = !!v(b.dataset.sw); b.classList.toggle('on', a); b.setAttribute('aria-checked', String(a)); });
    root.querySelectorAll('[data-seg]').forEach(b => { b.classList.toggle('active', Math.abs((+v(b.dataset.seg)) - SEGS[b.dataset.seg][+b.dataset.i][0]) < 1e-6); });
    const pm = {pfPOld: null, pfPLight: LIGHT, pfPBal: BAL, pfPMax: MAX, pfEOld: null, pfELow: LIGHT, pfEBal: BAL, pfEMax: MAX};   // Release 1.2 part 8.5: the set that is on now is lit
    Object.keys(pm).forEach(id => { const b = $(id); if (!b) return; const P0 = pm[id]; const act = P0 ? (on && Object.keys(P0).every(k => k === 'hud' || k === 'fpsD' || Math.abs((+v(k)) - P0[k]) < 1e-6)) : !on; b.classList.toggle('active', act); b.setAttribute('aria-pressed', String(act)); });
    const gp = $('pfGpu'); if (gp) { const h = rowsHtml(gpuText()); if (gp._h !== h) { gp._h = h; gp.innerHTML = h; } }
    renderCmp();
    const md = getMode(); root.classList.toggle('pf-easy', md === 'easy');
    [['pfModeE', 'easy'], ['pfModeD', 'full']].forEach(a => { const b = $(a[0]); if (b) { b.classList.toggle('active', md === a[1]); b.setAttribute('aria-pressed', String(md === a[1])); } });
    const eg = $('pfEGpu'); if (eg) { const h = rowsHtml(gpuText()); if (eg._h !== h) { eg._h = h; eg.innerHTML = h; } }
    const ef = $('pfEFps'); if (ef && !ef._h) { ef.textContent = t('noProf'); }
  }
  const f1 = x => (x === undefined || x === null || !isFinite(x)) ? '-' : (Math.round(x * 10) / 10).toString();
  const rowsHtml = (rows) => rows.map(r => '<div class="pf-r"><span>' + esc(r[0]) + '</span><b>' + esc(r[1]) + '</b></div>').join('');
  function paintLive(s) {
    if (!s) { $('pfLive').textContent = t('noProf'); return; }
    const ef = $('pfEFps'); if (ef && isFinite(s.fps)) { const f = Math.round(s.fps), k = f >= 50 ? 'eGood' : f >= 30 ? 'eOk' : 'eBad'; const x = t('eFps') + ': FPS ' + f + ' · ' + t(k); ef._h = 1; if (ef.textContent !== x) ef.textContent = x; ef.dataset.q = k; }
    const E = lang();
    const L2 = [
      ['FPS', f1(s.fps) + (s.worst ? (E ? '  (min ' + Math.round(1000 / s.worst) + ', longest frame ' + Math.round(s.worst) + ' ms)' : '  (мін ' + Math.round(1000 / s.worst) + ', найдовший кадр ' + Math.round(s.worst) + ' мс)') : '')],
      [E ? 'JS in callbacks' : 'JS у колбеках', f1(s.js) + (E ? ' ms/s (≈ ' + f1(s.js / 10) + '% of one core)' : ' мс/с (≈ ' + f1(s.js / 10) + '% одного ядра)')],
      [E ? 'Long tasks' : 'Довгі задачі', (s.lt || 0) + (E ? ' (' + Math.round(s.ltMs || 0) + ' ms in total)' : ' (' + Math.round(s.ltMs || 0) + ' мс всього)')],
      [E ? 'JS memory' : 'Пам’ять JS', s.heap ? f1(s.heap) + (E ? ' MB (allocated ' : ' МБ (виділено ') + f1(s.heapTot) + ')' : t('noMem')],
      [E ? 'DOM elements' : 'Елементів DOM', s.nodes],
      [E ? 'CSS animations running' : 'CSS-анімацій біжить', s.anim],
      [E ? 'Timers / requests per s' : 'Таймерів / запитів за с', s.iv + ' / ' + f1(s.netTotal)],
      [E ? 'State' : 'Стан', (s.paused ? (E ? 'WALLPAPER ASLEEP (covered by a window)' : 'ШПАЛЕРИ СПЛЯТЬ (закриті вікном)') : (E ? 'drawing' : 'малюються')) + (E ? ' · monitor ' : ' · монітор ') + MONP]
    ];
    $('pfLive').innerHTML = rowsHtml(L2);
    $('pfTop').innerHTML = s.top.length ? s.top.map(r => '<div class="pf-r"><span>' + esc(r.k) + '</span><b>' + f1(r.ms) + (E ? ' ms/s · ' : ' мс/с · ') + f1(r.n) + (E ? '/s · ' : '/с · ') + f1(r.max) + (E ? ' ms' : ' мс') + '</b></div>').join('') : '<div class="pf-r"><span>-</span></div>';
    $('pfNet').innerHTML = s.net.length ? s.net.slice(0, 8).map(r => '<div class="pf-r"><span>' + esc(r.k) + '</span><b>' + f1(r.n) + (E ? '/s' : '/с') + '</b></div>').join('') : '<div class="pf-r"><span>-</span></div>';
    const g = {}; IV.forEach(i => { const k = i.src + ' @' + i.ms; g[k] = (g[k] || 0) + 1; }); WK.forEach(i => { const k = i.src + ' @' + i.ms + ' (worker)'; g[k] = (g[k] || 0) + 1; });
    const ge = Object.keys(g).map(k => [k, g[k], +((k.match(/@(\d+)/) || [0, 0])[1])]).sort((a, b) => (b[2] ? 1000 / b[2] : 0) * b[1] - (a[2] ? 1000 / a[2] : 0) * a[1]);
    $('pfIv').innerHTML = '<div class="pf-r"><span>' + (lang() ? 'total / calls per second if all fire' : 'усього / викликів за секунду, якщо всі спрацьовують') + '</span><b>' + s.iv + ' / ' + f1(s.ivHz) + '</b></div>' + ge.slice(0, 14).map(r => '<div class="pf-r"><span>' + esc(r[0]) + '</span><b>' + (r[1] > 1 ? '×' + r[1] : '') + '</b></div>').join('');
    $('pfCv').innerHTML = s.cv && s.cv.list.length ? '<div class="pf-r"><span>' + (lang() ? 'total memory' : 'усього пам’яті') + '</span><b>' + f1(s.cv.mb) + (E ? ' MB' : ' МБ') + '</b></div>' + s.cv.list.slice(0, 8).map(c => '<div class="pf-r"><span>' + esc(String(c.n).slice(0, 40)) + (c.vis ? '' : ' (прихований)') + '</span><b>' + c.w + '×' + c.h + ' · ' + f1(c.mb) + ' МБ</b></div>').join('') : '';
    const me = $('pfMem'); if (me) me.innerHTML = rowsHtml([[lang() ? 'JS memory' : 'Пам’ять JS', s.heap ? f1(s.heap) + (E ? ' MB' : ' МБ') : t('noMem')], [lang() ? 'DOM elements' : 'Елементів DOM', s.nodes], [lang() ? 'Canvases' : 'Полотна', s.cv ? f1(s.cv.mb) + (E ? ' MB' : ' МБ') : '-']]);
  }
  /* before / after */
  function snaps() { try { return JSON.parse(localStorage.getItem('ydPerfSnap' + MONP) || '{}'); } catch (_) { return {}; } }
  function snapSave(w) { const a = avg(); if (!a) return; const o = snaps(); o[w] = a; try { localStorage.setItem('ydPerfSnap' + MONP, JSON.stringify(o)); } catch (_) {} renderCmp(); }
  function renderCmp() {
    const el = $('pfCmp'); if (!el) return; const o = snaps(), A = o.A, B = o.B;
    const E = lang(), rows = [['FPS', 'fps', 0], [E ? 'JS ms/s' : 'JS мс/с', 'js', 1], [E ? 'longest frame, ms' : 'найдовший кадр, мс', 'worst', 1], [E ? 'JS memory, MB' : 'пам’ять JS, МБ', 'heap', 1], [E ? 'timers' : 'таймерів', 'iv', 1], [E ? 'requests/s' : 'запитів/с', 'net', 1], [E ? 'canvases, MB' : 'полотна, МБ', 'cv', 1]];
    el.innerHTML = '<div class="pf-r pf-h"><span></span><b>' + (E ? 'BEFORE / AFTER · Δ' : 'ДО / ПІСЛЯ · Δ') + '</b></div>' + rows.map(r => {
      const a = A ? A[r[1]] : null, b = B ? B[r[1]] : null; let d = '';
      if (a != null && b != null) { const x = b - a, good = r[2] ? x < 0 : x > 0; d = ' · <i class="' + (Math.abs(x) < 1e-9 ? '' : good ? 'pf-good' : 'pf-bad') + '">' + (x > 0 ? '+' : '') + f1(x) + '</i>'; }
      return '<div class="pf-r"><span>' + r[0] + '</span><b>' + f1(a) + ' / ' + f1(b) + d + '</b></div>';
    }).join('');
  }
  /* Release 1.2 part 8.5: does this browser draw with the graphics card or in software (CPU)? Asked once through a throw-away WebGL context. */
  let GPUI = null;
  function gpuProbe() {
    if (GPUI) return GPUI;
    GPUI = {name: '', soft: null};
    try {
      const cv = document.createElement('canvas'), gl = cv.getContext('webgl', {failIfMajorPerformanceCaveat: false}) || cv.getContext('experimental-webgl');
      if (!gl) { GPUI.soft = true; GPUI.name = 'WebGL: no'; return GPUI; }
      const ex = gl.getExtension('WEBGL_debug_renderer_info');
      GPUI.name = ex ? String(gl.getParameter(ex.UNMASKED_RENDERER_WEBGL)) : String(gl.getParameter(gl.RENDERER));
      GPUI.soft = /swiftshader|llvmpipe|softpipe|basic render|software|microsoft basic/i.test(GPUI.name);
      const lose = gl.getExtension('WEBGL_lose_context'); if (lose) lose.loseContext();
    } catch (_) { GPUI.soft = null; }
    return GPUI;
  }
  function gpuText() {
    const g = gpuProbe(), ui = lang();
    let host = ''; try { if (typeof gpuOn !== 'undefined') host = ' · ' + (ui ? 'GPU mode of the program: ' : 'GPU-режим програми: ') + (gpuOn ? (ui ? 'ON' : 'УВІМК.') : (ui ? 'OFF' : 'ВИМК.')); } catch (_) {}
    const st = g.soft === null ? (ui ? 'unknown' : 'невідомо') : g.soft ? (ui ? 'SOFTWARE (CPU)' : 'ПРОГРАМНО (процесор)') : (ui ? 'GRAPHICS CARD' : 'ВІДЕОКАРТА');
    return [[ui ? 'Drawing' : 'Малює', st + host], [ui ? 'Renderer' : 'Рендерер', g.name || '-']];
  }
  function reportText() {
    const s = PRF.cur || avg() || {}, p = P() || {};
    const L2 = ['YD Release 1.2 · profiler report · monitor ' + MONP + ' · ' + new Date().toLocaleString(), 'perf settings: ' + JSON.stringify(Object.assign({}, BAL, p)), 'gpu: ' + gpuText().map(r => r.join(' = ')).join(' ; '),
      'fps ' + f1(s.fps) + ' worst ' + f1(s.worst) + ' ms · js ' + f1(s.js) + ' ms/s · heap ' + f1(s.heap) + ' MB · nodes ' + s.nodes + ' · timers ' + s.iv + ' · requests/s ' + f1(s.netTotal), '--- top ---'];
    (s.top || []).forEach(r => L2.push(r.k + ' : ' + f1(r.ms) + ' ms/s, ' + f1(r.n) + '/s, max ' + f1(r.max) + ' ms'));
    L2.push('--- requests ---'); (s.net || []).forEach(r => L2.push(r.k + ' : ' + f1(r.n) + '/s'));
    L2.push('--- timers ---'); IV.forEach(i => L2.push(i.src + ' @' + i.ms)); WK.forEach(i => L2.push(i.src + ' @' + i.ms + ' (worker)'));
    return L2.join('\n');
  }
  function copyText(txt) {
    const done = () => { try { if (typeof toast === 'function') toast(t('copied')); } catch (_) {} };
    try { navigator.clipboard.writeText(txt).then(done, fb); } catch (_) { fb(); }
    function fb() { const ta = document.createElement('textarea'); ta.value = txt; ta.style.cssText = 'position:fixed;left:-9999px;top:0'; document.body.appendChild(ta); ta.select(); try { document.execCommand('copy'); done(); } catch (_) {} ta.remove(); }
  }
  function copyReport() { copyText(reportText()); }
  function copyDiag() {   // Release 1.2 part 3: page state + page log + the host logs in one text
    if (window.ydDiagReport) window.ydDiagReport().then(copyText); else copyText('diag.js is not loaded');
  }
  /* scanner of heavy CSS on big areas: backdrop-filter, blur, big blurred shadows, endless animations */
  function scan() {
    if (scanning) return; scanning = true; const out = $('pfScanOut'); out.textContent = t('scanN');
    oST(() => {
      const res = [], vw = innerWidth * innerHeight;
      document.querySelectorAll('body *').forEach(el => {
        if (el.closest('.editor-overlay') || el.id === 'pfHud') return;
        const r = el.getBoundingClientRect(); if (r.width * r.height < 30000) return;
        const c = getComputedStyle(el); if (c.display === 'none' || c.visibility === 'hidden') return;
        const why = [];
        const bf = c.backdropFilter || c.webkitBackdropFilter; if (bf && bf !== 'none') why.push('backdrop-filter ' + bf);
        if (c.filter && /blur/.test(c.filter)) why.push('filter ' + c.filter);
        if (c.boxShadow && c.boxShadow !== 'none') { const m = c.boxShadow.match(/\)\s+(-?\d+)px\s+(-?\d+)px\s+(\d+)px/g); if (m && m.some(x => +x.match(/(\d+)px\s*$/)[1] >= 30)) why.push(lang() ? 'big blurred shadow' : 'велика розмита тінь'); }
        if (c.animationName && c.animationName !== 'none' && c.animationIterationCount === 'infinite') why.push('animation ' + c.animationName + ' ∞');
        if (!why.length) return;
        res.push({n: el.tagName.toLowerCase() + (el.id ? '#' + el.id : '') + (typeof el.className === 'string' && el.className ? '.' + el.className.trim().split(/\s+/).slice(0, 2).join('.') : ''), a: r.width * r.height / vw, why: why.join(', ')});
      });
      res.sort((a, b) => b.a - a.a); scanRes = res; scanning = false;
      out.innerHTML = res.length ? res.slice(0, 14).map(x => '<div class="pf-r"><span>' + esc(x.n) + ' · ' + Math.round(x.a * 100) + '% ' + (lang() ? 'of screen' : 'екрана') + '</span><b>' + esc(x.why) + '</b></div>').join('') : t('scanNo');
    }, 30);
  }

  /* ---------- system hardware stats (RAM / SSD) ---------- */
  let sysInfo = null;
  function paintSys() {
    if (!sysInfo) return;
    const ui = lang();
    const rows = [
      [ui ? 'System RAM' : 'Оперативна пам’ять (RAM)', (ui ? 'Used ' : 'Зайнято ') + sysInfo.ramUsed + ' / ' + sysInfo.ramTot + (ui ? ' GB (' : ' ГБ (') + sysInfo.ramPct + '%) · ' + (ui ? 'App: ' : 'Програма: ') + sysInfo.procMb + (ui ? ' MB' : ' МБ')],
      [ui ? ('Disk SSD (' + sysInfo.diskName + ')') : ('Диск SSD (' + sysInfo.diskName + ')'), (ui ? 'Used ' : 'Зайнято ') + sysInfo.diskUsed + ' / ' + sysInfo.diskTot + (ui ? ' GB (' : ' ГБ (') + sysInfo.diskPct + '%) · ' + (ui ? 'Free: ' : 'Вільно: ') + sysInfo.diskFree + (ui ? ' GB' : ' ГБ')],
      [ui ? 'CPU' : 'Процесор (CPU)', sysInfo.cpus + (ui ? ' logical cores' : ' логічних ядер')]
    ];
    const h = rowsHtml(rows);
    const el = $('pfSys'); if (el && el._h !== h) { el._h = h; el.innerHTML = h; }
    const eel = $('pfESys'); if (eel && eel._h !== h) { eel._h = h; eel.innerHTML = h; }
  }
  function pollSys() {
    if (!HOSTP) return;
    fetch('/__sysinfo', {headers: {'X-YD': '1'}, cache: 'no-store'})
      .then(r => r.ok ? r.json() : null)
      .then(j => { if (j && j.ok) { sysInfo = j; paintSys(); } })
      .catch(() => {});
  }

  /* ---------- stress test & bottleneck detector ---------- */
  let stressActive = false;
  function runStressTest() {
    if (stressActive) return;
    stressActive = true;
    const ui = lang();
    const out = $('pfStressOut'), eout = $('pfEStressOut');
    const setMsg = (txt) => {
      const h = '<div class="pf-r"><span>' + esc(txt) + '</span><b>⏳</b></div>';
      if (out) out.innerHTML = h;
      if (eout) eout.innerHTML = h;
    };

    const isFull = !!(document.fullscreenElement || document.body.classList.contains('yd-fs') || (window.ydFullNow && window.ydFullNow()));
    if (!isFull) {
      const askFsHtml = '<div class="pf-r"><span style="color:#ffb347;font-weight:700">⚠️ ' +
        (ui ? 'FULLSCREEN REQUIRED FOR ACCURATE TEST' : 'ДЛЯ ТОЧНОГО ТЕСТУ ПОТРІБЕН ПОВНИЙ ЕКРАН') + '</span></div>' +
        '<div style="font-size:12px;margin:8px 0;opacity:.9">' +
        (ui ? 'In wallpaper mode behind icons, Windows throttles frame rates. Expand to fullscreen for full GPU performance without OS limits.'
            : 'У режимі шпалер під іконками Windows штучно обмежує частоту кадрів. Розгорни на повний екран для максимальної потужності GPU.') +
        '</div>' +
        '<div class="pf-btns" style="margin-top:10px"><button id="pfGoFsBtn" class="wide-btn" type="button" style="background:#73a8d4;color:#000;font-weight:700">⛶ ' +
        (ui ? 'ENTER FULLSCREEN & START TEST' : 'УВІМКНУТИ ПОВНИЙ ЕКРАН ТА ПОЧАТИ ТЕСТ') + '</button></div>';
      if (out) out.innerHTML = askFsHtml;
      if (eout) eout.innerHTML = askFsHtml;
      const bFs = $('pfGoFsBtn');
      if (bFs) bFs.onclick = () => {
        try {
          if (document.documentElement.requestFullscreen) document.documentElement.requestFullscreen().catch(() => {});
          else if (document.body.requestFullscreen) document.body.requestFullscreen().catch(() => {});
        } catch (_) {}
        fetch('/__full', {method: 'POST', headers: {'X-YD': '1'}, body: '1'}).catch(() => {});
        document.body.classList.add('yd-fs');
        setTimeout(() => { stressActive = false; runStressTest(); }, 600);
      };
      stressActive = false;
      return;
    }

    let stressCv = document.getElementById('pfStressCanvas');
    if (!stressCv) {
      stressCv = document.createElement('canvas');
      stressCv.id = 'pfStressCanvas';
      stressCv.style.cssText = 'position:fixed;left:0;top:0;width:100vw;height:100vh;pointer-events:none;z-index:99999;display:none;';
      document.body.appendChild(stressCv);
    }
    const ctx = stressCv.getContext('2d');
    let cvRaf = 0;
    const particles = [];
    for (let i = 0; i < 900; i++) particles.push({x: Math.random() * innerWidth, y: Math.random() * innerHeight, vx: (Math.random() - 0.5) * 5, vy: (Math.random() - 0.5) * 5, r: 2 + Math.random() * 5, c: 'hsl(' + (Math.random() * 360) + ',80%,60%)'});

    function drawParticles() {
      if (!stressCv || stressCv.style.display === 'none') return;
      ctx.clearRect(0, 0, stressCv.width, stressCv.height);
      ctx.shadowBlur = 14;
      for (let i = 0; i < particles.length; i++) {
        const p = particles[i];
        p.x += p.vx; p.y += p.vy;
        if (p.x < 0 || p.x > stressCv.width) p.vx *= -1;
        if (p.y < 0 || p.y > stressCv.height) p.vy *= -1;
        ctx.fillStyle = p.c;
        ctx.shadowColor = p.c;
        ctx.beginPath();
        ctx.arc(p.x, p.y, p.r, 0, 6.28);
        ctx.fill();
      }
      cvRaf = oRAF(drawParticles);
    }

    const results = {};
    const measurePhase = (durationMs) => new Promise(resolve => {
      let frames = 0, t0 = performance.now();
      function f() {
        frames++;
        if (performance.now() - t0 < durationMs) {
          oRAF(f);
        } else {
          const dt = (performance.now() - t0) / 1000;
          resolve(Math.round(frames / dt));
        }
      }
      oRAF(f);
    });

    setMsg(ui ? 'Stage 1/4: Measuring baseline FPS...' : 'Етап 1/4: Замір базового FPS...');
    measurePhase(2200).then(baseFps => {
      results.base = Math.max(1, baseFps);

      setMsg(ui ? 'Stage 2/4: Testing Glass & Blur (backdrop-filter)...' : 'Етап 2/4: Тест розмиття скла (backdrop-filter)...');
      document.documentElement.classList.add('pf-stress-blur-active');
      return measurePhase(2200).then(blurFps => {
        results.blur = blurFps;
        document.documentElement.classList.remove('pf-stress-blur-active');

        setMsg(ui ? 'Stage 3/4: Testing Canvas & Glow particles...' : 'Етап 3/4: Тест полотен і світіння часток...');
        stressCv.width = innerWidth;
        stressCv.height = innerHeight;
        stressCv.style.display = 'block';
        cvRaf = oRAF(drawParticles);

        return measurePhase(2200).then(canvasFps => {
          results.canvas = canvasFps;
          cancelAnimationFrame(cvRaf);
          stressCv.style.display = 'none';

          setMsg(ui ? 'Stage 4/4: Testing DOM & Animations...' : 'Етап 4/4: Тест DOM-елементів та анімацій...');
          document.documentElement.classList.add('pf-stress-dom-active');

          return measurePhase(2200).then(domFps => {
            results.dom = domFps;
            document.documentElement.classList.remove('pf-stress-dom-active');
            stressActive = false;

            const base = results.base;
            const dropBlur = Math.max(0, base - results.blur);
            const dropCv = Math.max(0, base - results.canvas);
            const dropDom = Math.max(0, base - results.dom);
            const minFps = Math.min(results.blur, results.canvas, results.dom);
            const avgStressFps = Math.round((results.blur + results.canvas + results.dom) / 3);

            let worst = 'none', maxDrop = 0;
            if (dropBlur > maxDrop) { maxDrop = dropBlur; worst = 'blur'; }
            if (dropCv > maxDrop) { maxDrop = dropCv; worst = 'canvas'; }
            if (dropDom > maxDrop) { maxDrop = dropDom; worst = 'dom'; }

            let title = '', rec = '', recPreset = 'pfEOld';
            // Realistic criteria:
            // 1. If under high stress the system maintains >= 50 FPS: System is powerful (Old/Original or Light preset)
            if (minFps >= 50 || avgStressFps >= 55) {
              title = ui ? 'EXCELLENT: Smooth 60+ FPS on all effects' : 'ВІДМІННО: Комп’ютер легко тримає 60+ FPS на всіх ефектах';
              rec = ui ? 'High-performance GPU detected. All visual effects, glass blur and live wallpaper run at maximum quality.' : 'Потужне залізо (GPU). Усі ефекти, розмиття скла та анімації працюють на максимальній плавності.';
              recPreset = 'pfEOld';
            }
            // 2. If FPS is between 28 and 49: Balanced preset
            else if (minFps >= 28) {
              if (worst === 'blur') {
                title = ui ? 'GOOD: Minor load from Glass Blur' : 'ДОБРЕ: Невелике навантаження від розмиття скла';
                rec = ui ? 'Recommended: "BALANCED" preset keeps good quality while saving GPU resources.' : 'Рекомендація: набір «БАЛАНС» зберігає високу якість і не навантажує відеокарту.';
              } else if (worst === 'canvas') {
                title = ui ? 'GOOD: Minor load from Canvas glow' : 'ДОБРЕ: Невелике навантаження від світіння полотен';
                rec = ui ? 'Recommended: "BALANCED" preset (50% edge resolution).' : 'Рекомендація: набір «БАЛАНС» (50% роздільність країв).';
              } else {
                title = ui ? 'GOOD: Minor load from Animations' : 'ДОБРЕ: Набір «БАЛАНС» забезпечить стабільність';
                rec = ui ? 'Recommended: "BALANCED" preset.' : 'Рекомендація: стандартний набір «БАЛАНС».';
              }
              recPreset = 'pfEBal';
            }
            // 3. Only if FPS falls below 28: Maximum savings
            else {
              title = ui ? 'MAX SAVINGS RECOMMENDED (< 30 FPS)' : 'РЕКОМЕНДОВАНО: МАКСИМАЛЬНА ЕКОНОМІЯ (< 30 FPS)';
              rec = ui ? 'Noticeable frame drop under heavy load. Recommendation: "MAX SAVINGS" (caps FPS, disables heavy animations).' : 'Помітне просідання кадрів при навантаженні. Рекомендація: «МАКСИМАЛЬНА ЕКОНОМІЯ» (обмеження FPS, вимкнення важких анімацій).';
              recPreset = 'pfEMax';
            }

            const html = '<div class="pf-r"><span style="color:#73a8d4;font-weight:700">' + esc(title) + '</span><b>' + (ui ? 'Baseline: ' : 'Базовий FPS: ') + base + '</b></div>' +
              '<div class="pf-r"><span>' + (ui ? '1. Glass blur (backdrop-filter)' : '1. Розмиття скла (backdrop-filter)') + '</span><b class="' + (results.blur >= 45 ? 'pf-good' : 'pf-bad') + '">' + results.blur + ' FPS (-' + dropBlur + ')</b></div>' +
              '<div class="pf-r"><span>' + (ui ? '2. Canvases & Particle Glow' : '2. Полотна та світіння часток') + '</span><b class="' + (results.canvas >= 45 ? 'pf-good' : 'pf-bad') + '">' + results.canvas + ' FPS (-' + dropCv + ')</b></div>' +
              '<div class="pf-r"><span>' + (ui ? '3. CSS Animations & DOM' : '3. Анімації та трансформації') + '</span><b class="' + (results.dom >= 45 ? 'pf-good' : 'pf-bad') + '">' + results.dom + ' FPS (-' + dropDom + ')</b></div>' +
              '<div class="pf-stress-rec">' + esc(rec) + '</div>' +
              '<div class="pf-btns" style="margin-top:8px"><button id="pfApplyRec" class="wide-btn" type="button" style="background:var(--ed-acc,#73a8d4);color:#000;font-weight:700">' + (ui ? 'APPLY RECOMMENDED PRESET' : 'ЗАСТОСУВАТИ РЕКОМЕНДОВАНИЙ НАБІР') + '</button></div>';

            if (out) out.innerHTML = html;
            if (eout) eout.innerHTML = html;
            const bRec = $('pfApplyRec');
            if (bRec) bRec.onclick = () => { const btn = $(recPreset); if (btn) btn.click(); };
          });
        });
      });
    }).catch(() => { stressActive = false; setMsg(ui ? 'Test cancelled' : 'Тест перервано'); });
  }

  /* ---------- init ---------- */
  const uiActive = () => { const ov = $('editorOverlay'), pg = root && root.closest('.editor-page'); return !!(ov && ov.classList.contains('open') && pg && pg.classList.contains('active')); };
  function init() {
    classes();
    root = $('pfRoot');
    if (root) {
      build();
      PRF.cb = s => { if (uiActive()) paintLive(s); };
      const tb = $('perfTab'); if (tb) tb.addEventListener('click', () => setTimeout(() => { texts(); render(); pollSys(); }, 30));
      const prev = window.aiOnTranslate; window.aiOnTranslate = function () { if (prev) prev.apply(this, arguments); setTimeout(() => { texts(); render(); }, 140); };
      oSI(() => { const a = uiActive(); if (a !== PRF.ui) { PRF.ui = a; refreshProf(); if (a) { if (lastLang !== lang()) texts(); render(); pollSys(); } } }, 500);
      oSI(() => { if (uiActive()) pollSys(); }, 3000);
    }
    refreshProf();
  }
  if (document.readyState === 'loading') document.addEventListener('DOMContentLoaded', init); else init();
  window.addEventListener('load', classes);
})();
