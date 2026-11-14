/* weshim.js - Release 1.4 part 5. The Wallpaper Engine API for an imported WEB wallpaper.
   The host puts this file as the FIRST script into every html page it serves from /we/<id>/ (WeLib.Inject). The page runs in a sandboxed frame without
   allow-same-origin (no cookies, no storage, no access to the program's own page or to the /__ endpoints), so everything goes through postMessage:
     frame -> program: {yd:'we-hello'} (ask for the properties), {yd:'we-audio-on'} (the wallpaper wants the sound spectrum)
     program -> frame: {yd:'we-init', props, fps}, {yd:'we-props', props}, {yd:'we-audio', a:[128 numbers]}, {yd:'we-pause', v}, {yd:'we-vol', m, v} (sound on / off + volume)
   Implemented: window.wallpaperPropertyListener (applyUserProperties, applyGeneralProperties, setPaused), wallpaperRegisterAudioListener (64 left + 64 right values),
   harmless empty versions of the media / file calls. localStorage and sessionStorage work in memory (a sandboxed frame has none). */
(function () {
  'use strict';
  if (window.__ydWeShim) return; window.__ydWeShim = 1;
  function mem() { const d = Object.create(null); return {getItem: k => (k in d) ? d[k] : null, setItem: (k, v) => { d[k] = String(v); }, removeItem: k => { delete d[k]; }, clear: () => { for (const k in d) delete d[k]; }, key: i => Object.keys(d)[i] || null, get length() { return Object.keys(d).length; }}; }
  ['localStorage', 'sessionStorage'].forEach(n => { let bad = false; try { void window[n]; } catch (e) { bad = true; } if (bad) { try { Object.defineProperty(window, n, {value: mem(), configurable: true}); } catch (_) {} } });

  let audioCb = null, init = null, tries = 0, loaded = document.readyState === 'complete';
  const none = () => {};
  window.wallpaperRegisterAudioListener = cb => { audioCb = typeof cb === 'function' ? cb : null; try { parent.postMessage({yd: 'we-audio-on'}, '*'); } catch (_) {} };
  ['wallpaperRegisterMediaStatusListener', 'wallpaperRegisterMediaPropertiesListener', 'wallpaperRegisterMediaThumbnailListener', 'wallpaperRegisterMediaPlaybackListener', 'wallpaperRegisterMediaTimelineListener', 'wallpaperRequestRandomFileForProperty'].forEach(n => { if (typeof window[n] !== 'function') window[n] = none; });

  const L = () => (window.wallpaperPropertyListener && typeof window.wallpaperPropertyListener === 'object') ? window.wallpaperPropertyListener : null;
  function applyInit() {
    const l = L(); if (!init) return true; if (!l) return false;
    try { if (typeof l.applyGeneralProperties === 'function') l.applyGeneralProperties({fps: init.fps || 30}); } catch (e) {}
    try { if (typeof l.applyUserProperties === 'function') l.applyUserProperties(init.props || {}); } catch (e) {}
    return true;
  }
  function retry() { if (applyInit() || ++tries > 20) return; setTimeout(retry, 250); }   // the wallpaper defines its listener when its own script runs: wait for it (5 s at most)
  const hello = () => { try { parent.postMessage({yd: 'we-hello'}, '*'); } catch (_) {} };
  addEventListener('message', e => {
    if (e.source !== parent || !e.data || typeof e.data !== 'object') return; const d = e.data;
    if (d.yd === 'we-init') { init = {props: d.props || {}, fps: d.fps}; tries = 0; retry(); }
    else if (d.yd === 'we-props') { const l = L(); try { if (l && typeof l.applyUserProperties === 'function') l.applyUserProperties(d.props || {}); } catch (_) {} if (init) Object.assign(init.props, d.props || {}); }
    else if (d.yd === 'we-audio') { if (audioCb && Array.isArray(d.a)) { try { audioCb(d.a); } catch (_) {} } }
    else if (d.yd === 'we-pause') { const l = L(); try { if (l && typeof l.setPaused === 'function') l.setPaused(!!d.v); } catch (_) {} }
  });
  /* SOUND: the program says {yd:'we-vol', m: muted, v: 0..1}. Everything the wallpaper plays goes through it: <audio> / <video> elements (also the ones created later)
     and the Web Audio graph (every AudioContext gets a master gain between its sources and the speakers). */
  let vol = {m: true, v: 0.5};
  function applyMedia(e) { try { e.muted = vol.m; e.volume = vol.v; } catch (_) {} }
  function applyAll() { document.querySelectorAll('audio,video').forEach(applyMedia); masters.forEach(g => { try { g.gain.value = vol.m ? 0 : vol.v; } catch (_) {} }); }
  const masters = [];
  ['AudioContext', 'webkitAudioContext'].forEach(n => {
    const C = window[n]; if (typeof C !== 'function') return;
    const W = function (...a) {
      const c = new C(...a);
      try { const g = c.createGain(); g.gain.value = vol.m ? 0 : vol.v; g.connect(c.destination); masters.push(g); Object.defineProperty(c, 'destination', {get: () => g, configurable: true}); } catch (_) {}
      return c;
    };
    W.prototype = C.prototype; try { Object.defineProperty(window, n, {value: W, configurable: true, writable: true}); } catch (_) {}
  });
  try {
    const P = HTMLMediaElement.prototype, pl = P.play;
    P.play = function () { applyMedia(this); return pl.apply(this, arguments); };
    ['muted', 'volume'].forEach(k => { const d = Object.getOwnPropertyDescriptor(P, k); if (d && d.set) Object.defineProperty(P, k, {get: d.get, set: function (x) { d.set.call(this, k === 'muted' ? vol.m : vol.v); }, configurable: true}); });
  } catch (_) {}
  setInterval(applyAll, 1500);       // media made after the last message
  addEventListener('message', e => {
    if (e.source !== parent || !e.data || e.data.yd !== 'we-vol') return;
    vol = {m: !!e.data.m, v: Math.max(0, Math.min(1, +e.data.v || 0))}; applyAll();
  });
  hello(); document.addEventListener('DOMContentLoaded', hello);
  addEventListener('load', () => { loaded = true; hello(); setTimeout(hello, 900); });
})();
