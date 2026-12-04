/* 3.82: A TICKER THAT THE BROWSER CANNOT THROTTLE. A page that a maximized / fullscreen window covers counts as hidden for the browser; after ~5 minutes the browser lets its timers fire only ONCE A MINUTE
   ("intensive wake up throttling"). The heartbeat (every 10 s) then came too late, the host took the page for frozen and restarted the browser: the whole screen flashed again and again while a game was open.
   The timers of a dedicated worker are not throttled and its messages reach the page at once, so ONE worker ticks every 250 ms and ydEvery(ms, fn) runs fn from those ticks (on the main thread of the page: if the page
   really freezes, nothing runs and the host still notices). If a worker cannot be made or does not tick, plain setInterval is used. Used by: the heartbeat (script.js), the sleep check below. */
(function () {
  'use strict';
  const subs = []; let w = null, fb = false, got = false;
  function fall() {   // no worker: every registered function gets an ordinary timer
    if (fb) return; fb = true;
    try { if (w) w.terminate(); } catch (e) {}
    w = null; subs.forEach(s => { s.id = setInterval(s.fn, s.ms); });
  }
  try {
    w = new Worker(URL.createObjectURL(new Blob(['setInterval(function(){postMessage(1)},250)'], {type: 'text/javascript'})));
    w.onmessage = function () {
      got = true; if (fb) return;
      const now = performance.now();
      for (let i = 0; i < subs.length; i++) { const s = subs[i]; if (now - s.at >= s.ms - 30) { s.at = now; try { s.fn(); } catch (e) {} } }
    };
    w.onerror = fall;
    setTimeout(function () { if (!got) fall(); }, 6000);
  } catch (e) { w = null; fb = true; }
  window.ydEvery = function (ms, fn) { const s = {ms: ms, fn: fn, at: performance.now(), id: 0}; subs.push(s); if (fb) s.id = setInterval(fn, ms); return s; };
})();
/* Yamato Desktop 3.78 - MEGA OPTIMIZATION (3.78: only the PICTURE sleeps; only the drawing stops). The host (YamatoHost.cs) tells this page when another window (maximized or fullscreen: a game, a video, a browser)
   covers this monitor. Then nobody can see the wallpaper, so it "sleeps": document.hidden reports true (everything that already checks it stops: system panel polling,
   music analysis, particles, analog hands), animations are paused and the picture freezes on its last frame (3.81: it is no longer hidden). It wakes up within ~1.5 s. */
(function () {
  'use strict';
  let paused = false, userPause = false, covered = false;   // Release 1.4 part 11: userPause = THIS monitor was paused by hand (mons.js), covered = a window covers it
  const realHidden = Object.getOwnPropertyDescriptor(Document.prototype, 'hidden').get;
  try { Object.defineProperty(document, 'hidden', {configurable: true, get() { return paused || realHidden.call(document); }}); } catch (e) {}
  window.YD_PAUSED = () => paused;
  window.YD_AFK = false;   // Release 1.3 part 6: the host says nobody touched the keyboard / mouse for the AFK time -> the wallpaper sleeps exactly like under a fullscreen window
  /* 1.5: the widgets appear with a fade-in from opacity 0 (style.css: .panel / .clock / ... "fade", "rise"). A page that started while its monitor was already covered
     froze those animations at the very start: half-transparent "ghost" widgets (seen on the second monitor). The first ENTER ms after loading the pause waits. */
  const ENTER = 4000; let want = false, wait = 0, until = Infinity;   // until = no pause before this moment (counted from the first drawn frame, a busy PC draws it late)
  requestAnimationFrame(function () { until = performance.now() + ENTER; });
  /* the wallpaper was changed while this monitor sleeps: wake for a moment, else the new one stays frozen at the start of its fade-in (= an empty picture) */
  document.addEventListener('DOMContentLoaded', function () { const w = document.getElementById('wallpaper');
    if (w) new MutationObserver(function (r) { if (paused && r.some(function (m) { return [].some.call(m.addedNodes, function (n) { return n.classList && n.classList.contains('yd-sc'); }); })) { until = performance.now() + 2500; const v = want; set(false); set(v); } }).observe(w, {childList: true}); });
  function set(v) {
    want = v;
    const left = Math.min(ENTER, until - performance.now());
    if (v && left > 0) { if (!wait) wait = setTimeout(function () { wait = 0; set(want); }, left); return; }
    if (v === paused) return;
    paused = v;
    document.documentElement.classList.toggle('yd-paused', v);
    try { document.dispatchEvent(new Event('visibilitychange')); } catch (e) {}
  }
  /* Release 1.4 part 11: the user paused this monitor (EDIT -> MY WALLPAPERS -> MONITORS). It sleeps exactly like under a fullscreen window, but stays asleep until it is resumed. */
  window.ydMonPause = function (v) { userPause = !!v; const eo = document.getElementById('editorOverlay'); set(!(eo && eo.classList.contains('open')) && (covered || userPause)); };
  /* Stage 1 (F): windows cover a good part of this monitor, or you work in a program on it -> perf.js runs the picture lighter (20 FPS, glass without blur).
     Two thresholds (on at 45 % / 20 % with the focus, off below 30 % / 10 %) so it does not flip at the border; never while editing. */
  let uOn = false;
  function under(j) {
    if (!window.ydPf || !ydPf.setUnder || typeof j.part !== 'number') return;
    const p = j.part, b = !!j.busy, eo = document.getElementById('editorOverlay');
    if (eo && eo.classList.contains('open')) uOn = false;
    else uOn = uOn ? (p >= .3 || (b && p >= .1)) : (p >= .45 || (b && p >= .2));
    ydPf.setUnder(uOn);
  }
  function poll() {
    let mon = 0; try { mon = YD_MON | 0; } catch (e) {}
    const eo = document.getElementById('editorOverlay');
    if (eo && eo.classList.contains('open')) { set(false); if (uOn && window.ydPf && ydPf.setUnder) { uOn = false; ydPf.setUnder(false); } return; }   // never sleep (or go lighter) while the editor is open
    fetch('/__fs?mon=' + mon, {headers: {'X-YD': '1'}, cache: 'no-store'}).then(r => r.json()).then(j => { window.YD_AFK = !!j.afk; document.documentElement.classList.toggle('yd-afk', !!j.afk); if (window.ydPf) window.ydPf.afk = !!j.afk; covered = !!j.cov; under(j); set(!(eo && eo.classList.contains('open')) && (covered || userPause)); })   /* part 40: the editor may have opened while the request was in flight */.catch(() => {});
  }
  window.addEventListener('load', () => { try { if (typeof HOST !== 'undefined' && HOST) window.ydEvery(1500, poll); /* 3.82: not setInterval (throttled while covered = the wake-up took up to a minute) */ } catch (e) {} });
})();
