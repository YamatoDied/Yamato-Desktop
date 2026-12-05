/* mirror.js - LIVE SYNC OF THE MONITORS that share the settings. Since stage 2.1 it works both ways: the main page takes the changes made on the others too.
   Before: everything the main monitor changed (a moved widget, colours, a Workshop widget, the clock look ...) reloaded the page of the extra monitor 2-3 s later (a flash, the video starts again).
   Now: when only "look and layout" keys changed, the new values are put into this page and drawn at once, the same way Ctrl+Z does it on the main monitor (undo.js). Anything this file does not know
   (a key that is not on the list) still reloads the page, exactly as before: a new setting can never be lost silently. script.js (the poll of /__state) asks window.mirrorLive(text) first. */
(function () {
  'use strict';
  if (typeof state === 'undefined' || OWN) return;
  const LIVE = ['tpl', 'palette', 'custom', 'show', 'dtheme', 'scene', 'scrot', 'wfx', 'offsets', 'panelSizes', 'hidden', 'wz', 'wl', 'note', 'nts', 'prg', 'aiw', 'fm', 'mw', 'pct', 'cx', 'clk', 'snap', 'texts', 'uiScale', 'presets', 'scfav', 'auto', 'wk', 'ed', 'uiLang', 'mybg', 'videoPlaylist', 'ys', 'wg', 'lite', 'eco', 'pn', 'mvg', 'wzLayout', 'wzPack', 'gt', 'dn', 'sq', 'music', 'mbacc', 'wsp'];   // 2.0: widget style / colours / lite glass were a full reload (flash + the shader restarts = lag)
  const HAND = ['timer', 'daily', 'calc', 'mons', 'wx', 'snow'];   // these have their own live handlers (timer.js, daily.js, calc.js, mons.js, wx.js, snow.js)
  const same = (a, b) => JSON.stringify(a) === JSON.stringify(b), cl = v => JSON.parse(JSON.stringify(v));
  const why = s => { try { if (typeof ydNote === 'function') ydNote('mirror: ' + s + ' -> reload'); } catch (_) {} return false; };
  window.mirrorLive = function (txt) {
    let raw; try { raw = JSON.parse(txt); } catch (_) { return why('bad settings text'); }
    if (typeof fromSaved !== 'function') return why('no fromSaved');
    let ns; try { ns = fromSaved(raw); } catch (e) { return why('fromSaved threw ' + (e && e.message)); }
    const changed = Object.keys(ns).filter(k => !same(state[k], ns[k])), rest = changed.filter(k => !HAND.includes(k) && !LIVE.includes(k));
    if (rest.length && !EXTRA) { rest.forEach(k => { state[k] = cl(ns[k]); }); rest.length = 0; }   // the main page never reloads itself because of another monitor
    if (rest.length) { try { if (typeof ydNote === 'function') ydNote('mirror: not a live key (' + rest.join(',') + ') -> reload'); } catch (_) {} return false; }
    const own = changed.filter(k => HAND.includes(k));
    if (own.length) {   // their own handlers read the text themselves; one of them says no -> reload
      const hs = [window.twLive, window.dyLive, window.calcLive, window.monLive, window.wxLive, window.snowLive].filter(f => typeof f === 'function');
      for (const f of hs) { let r = false; try { r = f(txt); } catch (_) {} if (!r) return why('a handler said no (' + own.join(',') + ')'); }
    }
    const mine = changed.filter(k => LIVE.includes(k)); if (!mine.length) return true;
    try {
      mine.forEach(k => { state[k] = cl(ns[k]); });
      ydRedraw(mine);   // undo.js
      return true;
    } catch (e) { return why('redraw of ' + mine.join(',') + ' threw ' + (e && e.message)); }
  };
})();
