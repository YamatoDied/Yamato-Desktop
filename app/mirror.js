/* mirror.js - LIVE SYNC OF THE MONITORS that share the settings. Since stage 2.1 it works both ways: the main page takes the changes made on the others too.
   Before: everything the main monitor changed (a moved widget, colours, a Workshop widget, the clock look ...) reloaded the page of the extra monitor 2-3 s later (a flash, the video starts again).
   Now: when only "look and layout" keys changed, the new values are put into this page and drawn at once, the same way Ctrl+Z does it on the main monitor (undo.js). Anything this file does not know
   (a key that is not on the list) still reloads the page, exactly as before: a new setting can never be lost silently. script.js (the poll of /__state) asks window.mirrorLive(text) first. */
(function () {
  'use strict';
  if (typeof state === 'undefined' || OWN) return;
  const LIVE = ['tpl', 'palette', 'custom', 'show', 'dtheme', 'scene', 'scrot', 'wfx', 'offsets', 'panelSizes', 'hidden', 'wz', 'wl', 'note', 'nts', 'prg', 'aiw', 'fm', 'mw', 'pct', 'cx', 'clk', 'snap', 'texts', 'uiScale', 'presets', 'scfav', 'auto', 'wk', 'ed', 'uiLang', 'mybg', 'videoPlaylist', 'ys', 'wg', 'lite', 'eco', 'pn', 'mvg', 'wzLayout'];   // 2.0: widget style / colours / lite glass were a full reload (flash + the shader restarts = lag)
  const HAND = ['timer', 'daily', 'calc', 'mons', 'wx', 'snow'];   // these have their own live handlers (timer.js, daily.js, calc.js, mons.js, wx.js, snow.js)
  const same = (a, b) => JSON.stringify(a) === JSON.stringify(b), cl = v => JSON.parse(JSON.stringify(v));
  window.mirrorLive = function (txt) {
    let raw; try { raw = JSON.parse(txt); } catch (_) { return false; }
    if (typeof fromSaved !== 'function') return false;
    let ns; try { ns = fromSaved(raw); } catch (_) { return false; }
    const changed = Object.keys(ns).filter(k => !same(state[k], ns[k])), rest = changed.filter(k => !HAND.includes(k) && !LIVE.includes(k));
    if (rest.length && !EXTRA) { rest.forEach(k => { state[k] = cl(ns[k]); }); rest.length = 0; }   // the main page never reloads itself because of another monitor
    if (rest.length) { try { if (typeof ydNote === 'function') ydNote('mirror: not a live key (' + rest.join(',') + ') -> reload'); } catch (_) {} return false; }
    const own = changed.filter(k => HAND.includes(k));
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
      if (mine.some(k => ['wl', 'clk', 'pct', 'mw', 'fm', 'wz', 'cx', 'hidden', 'panelSizes'].includes(k))) run(() => { if (typeof w2Build === 'function') w2Build(); });
      if (mine.includes('ys')) run(() => { if (typeof ydYsApply === 'function') ydYsApply(); });
      if (mine.includes('wg')) run(() => { if (typeof ydWgApply === 'function') ydWgApply(true); });
      if (mine.includes('eco')) run(() => { if (typeof ydEcoApply === 'function') ydEcoApply(); });
      if (mine.includes('lite')) run(() => { if (typeof ydLiteApply === 'function') ydLiteApply(); });
      run(() => { document.body.classList.toggle('grid-mode', state.snap === 'grid'); });
      run(() => document.dispatchEvent(new Event('yd-state')));
      return true;
    } catch (_) { return false; }
  };
})();
