'use strict';
/* diag.js - Release 1.2 part 3: DETAILED DIAGNOSTICS.
   - window.ydLog(text): a line goes into a small ring buffer (kept in memory) and, for important events, to the host log %TEMP%\yd-diag.log (/__diag).
   - JS errors (window error / unhandledrejection) are caught and logged, so a silent failure leaves a trace.
   - window.ydDiagReport(): a promise with ONE text: page state (player, music, mouse modifiers, cover) + the page log + the tails of the host logs
     (yd-diag.log, yd-media-vol.log, yd-media-art.log). Button "DIAGNOSTICS: COPY" in Edit -> OPTIMIZATION puts it into the clipboard. */
(function () {
  const HOSTP = location.protocol === 'http:' && location.hostname === '127.0.0.1';
  const MON = (typeof YD_MON === 'number') ? YD_MON : 0;
  const buf = [], seen = {}; let posted = 0;
  function post(line) {
    if (!HOSTP || posted > 300) return; posted++;
    try { fetch('/__diag', {method: 'POST', headers: {'X-YD': '1'}, body: line, keepalive: true}).catch(() => {}); } catch (_) {}
  }
  function log(msg, local) {
    msg = String(msg).slice(0, 500);
    buf.push(new Date().toTimeString().slice(0, 8) + ' ' + msg); if (buf.length > 250) buf.shift();
    if (local !== true) post('m' + MON + ' ' + msg);
  }
  window.ydLog = log;
  window.ydLogLocal = m => log(m, true);   // only into the page buffer (chatty things)
  window.addEventListener('error', e => {
    const k = (e.message || '') + '@' + (e.filename || '') + ':' + (e.lineno || 0); if (seen[k]) return; seen[k] = 1;
    log('JS error: ' + (e.message || '?') + ' @ ' + String(e.filename || '').replace(/^.*\//, '') + ':' + (e.lineno || 0) + ':' + (e.colno || 0));
  });
  window.addEventListener('unhandledrejection', e => {
    const m = e.reason && (e.reason.stack || e.reason.message) || String(e.reason); const k = 'p' + String(m).slice(0, 120); if (seen[k]) return; seen[k] = 1;
    log('Promise error: ' + String(m).replace(/\s+/g, ' ').slice(0, 300));
  });
  function safe(f, d) { try { return f(); } catch (e) { return d === undefined ? '(' + e.message + ')' : d; } }
  window.ydDiagReport = function () {
    const L = ['YD diagnostics · ' + new Date().toLocaleString() + ' · monitor ' + MON + ' · ' + navigator.userAgent];
    L.push('host page: ' + HOSTP + ' · typeof HOST: ' + (typeof HOST !== 'undefined' ? HOST : 'n/a') + ' · lang: ' + safe(() => state.uiLang));
    L.push('player: ' + safe(() => JSON.stringify({hostOk: MD.hostOk, ok: MD.ok, title: MD.t, artist: MD.a, app: MD.app, st: MD.st, len: MD.len, vol: MD.vol, vv: MD.vv, mute: MD.mute, volSource: MD.vp, hostDiag: MD.dg, artLen: (MD.art || '').length, artTries: MD.artTries, webCover: MD.web, webFor: MD.webFor, webBusy: MD.webBusy})));
    L.push('player settings: ' + safe(() => JSON.stringify(state.mw)));
    L.push('cover: ' + safe(() => { const im = document.querySelector('#mwAlbum img.fg'), wd = document.getElementById('mwWidget'); return im ? JSON.stringify({natural: im.naturalWidth + 'x' + im.naturalHeight, complete: im.complete, shown: Math.round(im.getBoundingClientRect().width) + 'x' + Math.round(im.getBoundingClientRect().height), ratioVar: wd.style.getPropertyValue('--mwa-r'), src: im.src.slice(0, 40)}) : 'no picture element'; }));
    L.push('music: ' + safe(() => JSON.stringify({masterOn: state.music.on, bars: state.music.bars, edge: state.music.edge, panels: state.music.panels, clock: state.music.clock, listening: mxActive(), got: MX.got, playing: MX.play, errors: MX.errs, mode: MX.mode, rest: MX.rest})));
    L.push('modifiers (host): ' + safe(() => JSON.stringify(window.ydMods)));
    L.push('desk: ' + safe(() => JSON.stringify(state.dsk)));
    L.push('--- page log ---'); buf.slice(-120).forEach(x => L.push(x));
    if (!HOSTP) { L.push('(not running inside the host: no host log)'); return Promise.resolve(L.join('\n')); }
    return fetch('/__diag', {headers: {'X-YD': '1'}, cache: 'no-store'}).then(r => r.ok ? r.text() : Promise.reject(new Error('HTTP ' + r.status + ' (old YamatoDesktop.exe: run Build.bat)')))
      .then(t => { L.push('--- host ---', t); return L.join('\n'); })
      .catch(e => { L.push('--- host log unavailable: ' + e.message + ' ---'); return L.join('\n'); });
  };
  log('page started; monitor ' + MON + '; ' + navigator.userAgent.replace(/^.*?(Edg|Chrome)\//, '$1/').slice(0, 40));
})();
