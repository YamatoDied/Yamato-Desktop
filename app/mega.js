/* 3.82: A TICKER THAT THE BROWSER CANNOT THROTTLE. A page that a maximized / fullscreen window covers counts as hidden for the browser; after ~5 minutes the browser lets its timers fire only ONCE A MINUTE
   ("intensive wake up throttling"). The heartbeat (every 10 s) then came too late, the host took the page for frozen and restarted the browser: the whole screen flashed again and again while a game was open.
   The timers of a dedicated worker are not throttled and its messages reach the page at once, so ONE worker ticks every 250 ms and ydEvery(ms, fn) runs fn from those ticks (on the main thread of the page: if the page
   really freezes, nothing runs and the host still notices). If a worker cannot be made or does not tick, plain setInterval is used. Used by: the heartbeat (script.js), the sleep check below, the spinner tick (spinner.js). */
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
/* Yamato Desktop 3.78 - MEGA OPTIMIZATION (3.78: only the PICTURE sleeps; the spinner, resonance, gadgets, minis and coins keep being calculated by spinner.js, see spSleepRun). The host (YamatoHost.cs) tells this page when another window (maximized or fullscreen: a game, a video, a browser)
   covers this monitor. Then nobody can see the wallpaper, so it "sleeps": document.hidden reports true (everything that already checks it stops: system panel polling,
   music analysis, particles, analog hands), animations are paused and the picture freezes on its last frame (3.81: it is no longer hidden). The game logic (spinner, coins, turns, gadgets) keeps running without drawing. It wakes up within ~1.5 s. */
(function () {
  'use strict';
  let paused = false;
  const realHidden = Object.getOwnPropertyDescriptor(Document.prototype, 'hidden').get;
  try { Object.defineProperty(document, 'hidden', {configurable: true, get() { return paused || realHidden.call(document); }}); } catch (e) {}
  window.YD_PAUSED = () => paused;
  function set(v) {
    if (v === paused) return;
    paused = v;
    document.documentElement.classList.toggle('yd-paused', v);
    try { document.dispatchEvent(new Event('visibilitychange')); } catch (e) {}
  }
  function poll() {
    let mon = 0; try { mon = YD_MON | 0; } catch (e) {}
    const eo = document.getElementById('editorOverlay');
    if (eo && eo.classList.contains('open')) { set(false); return; }   // never sleep while the editor is open
    fetch('/__fs?mon=' + mon, {headers: {'X-YD': '1'}, cache: 'no-store'}).then(r => r.json()).then(j => set(!!j.cov)).catch(() => {});
  }
  window.addEventListener('load', () => { try { if (typeof HOST !== 'undefined' && HOST) window.ydEvery(1500, poll); /* 3.82: not setInterval (throttled while covered = the wake-up took up to a minute) */ } catch (e) {} });
})();
