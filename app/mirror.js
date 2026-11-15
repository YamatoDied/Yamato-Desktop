/* mirror.js - Release 1.4 part 36: LIVE SYNC OF THE EXTRA MONITORS. Loaded last, works only on an extra monitor (?mon=1, 2 ...).
   Before: everything the main monitor changed (a moved widget, colours, a Workshop widget, the clock look ...) reloaded the page of the extra monitor 2-3 s later (a flash, the video starts again).
   Now: when only "look and layout" keys changed, the new values are put into this page and drawn at once, the same way Ctrl+Z does it on the main monitor (undo.js). Anything this file does not know
   (a key that is not on the list) still reloads the page, exactly as before: a new setting can never be lost silently. script.js (the poll of /__state) asks window.mirrorLive(text) first. */
(function () {
  'use strict';
  if (typeof SECONDARY === 'undefined' || !SECONDARY || typeof state === 'undefined') return;
  const LIVE = ['tpl', 'palette', 'custom', 'show', 'dtheme', 'scene', 'scrot', 'wfx', 'offsets', 'panelSizes', 'hidden', 'wz', 'wl', 'fm', 'eu', 'mw', 'pct', 'cx', 'clk', 'snap', 'texts', 'uiScale', 'presets', 'scfav', 'auto', 'wk', 'ed', 'uiLang', 'mybg', 'videoPlaylist'];
  const OWN = ['timer', 'daily', 'calc', 'mons', 'wx', 'snow'];   // these have their own live handlers (timer.js, daily.js, calc.js, mons.js, wx.js, snow.js)
  const same = (a, b) => JSON.stringify(a) === JSON.stringify(b), cl = v => JSON.parse(JSON.stringify(v));
  window.mirrorLive = function (txt) {
    let raw; try { raw = JSON.parse(txt); } catch (_) { return false; }
    if (typeof fromSaved !== 'function') return false;
    let ns; try { ns = fromSaved(raw); } catch (_) { return false; }
    const changed = Object.keys(ns).filter(k => !same(state[k], ns[k])), rest = changed.filter(k => !OWN.includes(k) && !LIVE.includes(k));
    if (rest.length) { try { if (typeof ydNote === 'function') ydNote('mirror: not a live key (' + rest.join(',') + ') -> reload'); } catch (_) {} return false; }
    const own = changed.filter(k => OWN.includes(k));
    if (own.length) {   // their own handlers read the text themselves; one of them says no -> reload
      const hs = [window.twLive, window.dyLive, window.calcLive, window.monLive, window.wxLive, window.snowLive].filter(f => typeof f === 'function');
      for (const f of hs) { let r = false; try { r = f(txt); } catch (_) {} if (!r) return false; }
    }
    const mine = changed.filter(k => LIVE.includes(k)); if (!mine.length) return true;
    try {
      mine.forEach(k => { state[k] = cl(ns[k]); });
      const run = f => { try { f(); } catch (_) {} };
      run(() => { if (typeof applyVisual === 'function') applyVisual(); }); run(() => { if (typeof applyOffsets === 'function') applyOffsets(); }); run(() => { if (typeof applyUiScale === 'function') applyUiScale(); });
      run(() => { if (typeof renderAll === 'function') renderAll(); }); run(() => { if (typeof w2Apply === 'function') w2Apply(); }); run(() => { if (typeof wzApply === 'function') wzApply(); }); run(() => { if (typeof cfxApply === 'function') cfxApply(); });
      if (mine.includes('mybg') || mine.includes('videoPlaylist')) run(() => { if (typeof ydMyBgSync === 'function') ydMyBgSync(); });
      if (mine.includes('scene') || mine.includes('scrot') || mine.includes('mybg')) { run(() => { if (typeof ydScSync === 'function') ydScSync(); }); run(() => { if (typeof ydScUi === 'function') ydScUi(); }); }
      if (mine.includes('wfx')) run(() => { if (typeof ydWfxSync === 'function') ydWfxSync(); });
      if (mine.some(k => ['wl', 'clk', 'pct', 'mw', 'eu', 'fm', 'wz', 'cx', 'hidden', 'panelSizes'].includes(k))) run(() => { if (typeof w2Build === 'function') w2Build(); });
      run(() => { document.body.classList.toggle('grid-mode', state.snap === 'grid'); });
      run(() => document.dispatchEvent(new Event('yd-state')));
      return true;
    } catch (_) { return false; }
  };
})();
