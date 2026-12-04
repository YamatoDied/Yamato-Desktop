/* wopt.js - Release 1.3 part 46: the ARENA WINNER (bot "Hibryd") for the 4 standard widgets: Progress, Notes, System, Music.
   Loaded last. Each widget is switched on only after it proves it gives the SAME result as the original code (self-test at start);
   if a test fails, or this file throws, the original functions stay in place (nothing is replaced, nothing breaks). The arena: extras/arena/WIDGETS-ARENA-REPORT.md.
   html.wopt-bars-p / wopt-bars-s (set after the progress / system self-test) makes the bars move with transform (compositor) instead of width (layout). */
(function ydWopt() {
  'use strict';
  const G = window, ok = {}, note = (k, v, why) => { ok[k] = v; if (!v && window.console) console.warn('[wopt] ' + k + ' stays original: ' + why); };
  const $ = id => document.getElementById(id);

  /* ---------------- PROGRESS ---------------- */
  function progress() {
    const origRender = G.renderTime; if (typeof origRender !== 'function' || typeof clockEls === 'undefined') throw new Error('no renderTime');
    const NM = ['day', 'week', 'month', 'year'];
    function bounds(now) {
      const y = now.getFullYear(), m = now.getMonth(), d = now.getDate(), mon = (now.getDay() + 6) % 7;
      return {dS: +new Date(y, m, d), dE: +new Date(y, m, d + 1), wS: +new Date(y, m, d - mon), wE: +new Date(y, m, d - mon + 7), mS: +new Date(y, m, 1), mE: +new Date(y, m + 1, 1), yS: +new Date(y, 0, 1), yE: +new Date(y + 1, 0, 1)};
    }
    const nextChange = (t, s, e) => { const k = Math.round(parseFloat((((t - s) / (e - s)) * 100).toFixed(2)) * 100); return s + (k + .5) / 10000 * (e - s) - 1; };   // from the SHOWN number
    let b = null, next = 0, last = -1, bars = false;
    function mine(now) {
      const E = clockEls, ms = +now;   // not "t": that is the translate function (its shadow broke this whole part)
      setText(E.ch, pad2(clkHour(now.getHours()))); setText(E.cm, pad2(now.getMinutes())); setText(E.cs, pad2(now.getSeconds())); setText(E.date, fmtDate(now));   // the clock itself: unchanged
      if (E.dayPct._v == null) next = 0;   // forceClockUpdate() cleared the texts: draw everything again
      if (b && ms >= last && ms < next) return;
      last = ms;
      if (!b || ms < b.dS || ms >= b.dE || ms >= b.wE || ms >= b.mE || ms >= b.yE) b = bounds(now);
      const p = [(ms - b.dS) / (b.dE - b.dS) * 100, (ms - b.wS) / (b.wE - b.wS) * 100, (ms - b.mS) / (b.mE - b.mS) * 100, (ms - b.yS) / (b.yE - b.yS) * 100];
      for (let i = 0; i < 4; i++) {
        const v = Math.max(0, Math.min(100, p[i])), n = NM[i];
        if (setTextChanged(E[n + 'Pct'], p[i].toFixed(2) + '%')) E[n + 'Bar'].style[bars ? 'transform' : 'width'] = bars ? 'scaleX(' + v / 100 + ')' : v + '%';
      }
      setText(E.dayCounter, t('dayWord') + ' ' + (Math.round((b.dS - b.yS) / 86400000) + 1) + ' / ' + Math.round((b.yE - b.yS) / 86400000));
      next = Math.min(nextChange(ms, b.dS, b.dE), nextChange(ms, b.wS, b.wE), nextChange(ms, b.mS, b.mE), nextChange(ms, b.yS, b.yE), b.dE, b.wE, b.mE, b.yE);
    }
    const setTextChanged = (el, v) => { if (el._v !== v) { el._v = v; el.textContent = v; return true; } return false; };
    const snap = () => NM.map(n => clockEls[n + 'Pct'].textContent).join('|') + clockEls.dayCounter.textContent + clockEls.ch.textContent + clockEls.cm.textContent;
    const reset = () => { Object.values(clockEls).forEach(el => { if (el) el._v = null; }); b = null; next = 0; last = -1; };
    const stamps = [new Date(), new Date(2028, 1, 29, 12, 30, 5), new Date(2026, 11, 31, 23, 59, 59), new Date(2027, 2, 28, 3, 30, 0)];   // now, 29 Feb, new-year eve, a spring-forward day
    let same = true;
    for (const d of stamps) { reset(); origRender(d); const a = snap(); reset(); mine(d); if (a !== snap()) same = false; }
    reset(); [...document.querySelectorAll('.bar i')].forEach(i => { i.style.transform = ''; });   // the test must leave no trace on the bars
    if (!same) return note('progress', false, 'self-test differs');
    G.renderTime = mine; G.ydWoptBarsOn = on => { bars = !!on; reset(); };
    note('progress', true);
  }

  /* ---------------- NOTES ---------------- */
  function notes() {
    const orig = G.noteMarkdown; if (typeof orig !== 'function') throw new Error('no noteMarkdown');
    const ESC = {'&': '&amp;', '<': '&lt;', '>': '&gt;'}, esc = s => /[&<>]/.test(s) ? s.replace(/[&<>]/g, c => ESC[c]) : s;
    function inline(h) {
      if (h.indexOf('*') >= 0) h = h.replace(/\*\*(.+?)\*\*/g, '<strong>$1</strong>');
      if (h.indexOf('__') >= 0) h = h.replace(/(^|[^\w])__(?!\s)(.+?)(?<!\s)__(?!\w)/g, '$1<strong>$2</strong>');
      if (h.indexOf('++') >= 0) h = h.replace(/\+\+(.+?)\+\+/g, '<u>$1</u>');
      if (h.indexOf('~~') >= 0) h = h.replace(/~~(.+?)~~/g, '<s>$1</s>');
      if (h.indexOf('*') >= 0) h = h.replace(/\*(?![\s*])([^*\n]+?)(?<![\s*])\*/g, '<em>$1</em>');
      if (h.indexOf('_') >= 0) h = h.replace(/(^|[^\w])_(?![\s_])([^_\n]+?)(?<![\s_])_(?!\w)/g, '$1<em>$2</em>');
      return h;
    }
    function braces(h) {
      if (h.indexOf('{') < 0) return h;
      let open = 0;
      h = h.replace(/\{(?:s(\d{1,2})|f:([a-z]+)|c:(#[0-9a-fA-F]{6}))\}|\{\/\}/g, (m, sz, f, c) => {
        if (m === '{/}') { if (open > 0) { open--; return '</span>'; } return ''; }
        let st = '';
        if (sz) st = 'font-size:' + Math.max(8, Math.min(72, +sz)) + 'px;line-height:1.3'; else if (f && NOTE_FONTS[f]) st = 'font-family:' + NOTE_FONTS[f]; else if (c) st = 'color:' + c; else return m;
        open++; return '<span style="' + st + '">';
      });
      while (open-- > 0) h += '</span>';
      return h;
    }
    const lines = new Map(), whole = new Map();
    function mine(s) {
      s = String(s); let r = whole.get(s); if (r !== undefined) return r;
      const parts = s.split('\n'), out = new Array(parts.length);
      for (let i = 0; i < parts.length; i++) { let q = lines.get(parts[i]); if (q === undefined) { q = inline(esc(parts[i])); if (lines.size > 400) lines.clear(); lines.set(parts[i], q); } out[i] = q; }
      r = braces(out.join('\n')).replace(/\n/g, '<br>'); if (whole.size > 24) whole.clear(); whole.set(s, r); return r;
    }
    const tests = ['', 'hello', '**b** *i* ++u++ ~~s~~', '{s24}big{/} {f:serif}x{/} {c:#ff8800}c{/}', 'a < b && <script>alert(1)</script>', '2 * 3 * 4 my_file_name', '{s12}open\n\n**unclosed', '{/}{s99}x{/}{f:nofont}y{/}{c:#12}z{/}', 'Привіт\n_em_ __st__ \u{1F600}', 'line1\nline2 {c:#FF00ff}{s10}n{/}{/}\n'];
    for (const s of tests) if (orig(s) !== mine(s) || orig(s) !== mine(s)) return note('notes', false, 'self-test differs on ' + JSON.stringify(s));
    G.noteMarkdown = mine; note('notes', true);
  }

  /* ---------------- SYSTEM ---------------- */
  function system() {
    const orig = G.sysRender; if (typeof orig !== 'function' || typeof fmtRate !== 'function') throw new Error('no sysRender');
    let bars = false, pending = null, queued = false;
    const set = (id, pct, text) => {
      const v = Number(pct), ok2 = Number.isFinite(v) && v >= 0, s = ok2 ? (text || Math.round(v) + '%') : t('sysNA'), el = $(id + 'Pct'), br = $(id + 'Bar'); if (!el || !br) return;
      if (el._v !== s) { el._v = s; el.textContent = s; }
      const w = ok2 ? Math.max(0, Math.min(100, v)) : 0, val = bars ? 'scaleX(' + w / 100 + ')' : w + '%'; if (br._b !== val) { br._b = val; br.style[bars ? 'transform' : 'width'] = val; }
    };
    const title = (el, s) => { if (el && el._t !== s) { el._t = s; el.title = s; } };
    function apply(j) {
      set('sysCpu', j.cpu); set('sysRam', j.ram && j.ram.pct); set('sysGpu', j.gpu); set('sysDisk', j.disk && j.disk.pct);
      setText($('sysDiskLbl'), j.disk && j.disk.drive ? 'DISK ' + j.disk.drive : 'DISK');
      if (j.ram) title($('sysRamPct'), (j.ram.usedGb || 0).toFixed(1) + ' / ' + (j.ram.totalGb || 0).toFixed(1) + ' GB');
      if (j.disk) title($('sysDiskPct'), (j.disk.usedGb || 0).toFixed(0) + ' / ' + (j.disk.totalGb || 0).toFixed(0) + ' GB');
      setText($('sysNet'), '\u2193 ' + fmtRate(j.net && j.net.down) + '   \u2191 ' + fmtRate(j.net && j.net.up));
    }
    function mine(j) { pending = j; if (queued) return; queued = true; requestAnimationFrame(() => { queued = false; const x = pending; pending = null; if (x) apply(x); }); }   // one write per frame, latest data wins
    const ids = ['sysCpuPct', 'sysRamPct', 'sysGpuPct', 'sysDiskPct', 'sysDiskLbl', 'sysNet'], snap = () => ids.map(i => ($(i) || {}).textContent + '~' + ($(i) || {}).title).join('|');
    const sample = [{cpu: 12.4, ram: {pct: 41.2, usedGb: 13.2, totalGb: 32}, gpu: 7, disk: {pct: 63, drive: 'C:', usedGb: 300, totalGb: 476}, net: {down: 2048, up: 100}}, {}, {cpu: null, ram: {pct: 'x'}, net: {down: 1e12}}];
    let same = true; const reset = () => ids.concat(['sysCpuBar', 'sysRamBar', 'sysGpuBar', 'sysDiskBar']).forEach(i => { const e = $(i); if (e) { e._v = e._t = e._b = null; } });
    for (const j of sample) { reset(); orig(j); const a = snap(); reset(); apply(j); if (a !== snap()) same = false; }
    reset(); ['sysCpuBar', 'sysRamBar', 'sysGpuBar', 'sysDiskBar'].forEach(i => { const e = $(i); if (e) { e.style.transform = ''; e.style.width = '0%'; } });
    if (!same) return note('system', false, 'self-test differs');
    G.sysRender = mine; G.ydWoptSysBars = on => { bars = !!on; reset(); }; note('system', true);
  }

  /* ---------------- MUSIC ---------------- */
  function music() {
    const orig = G.mwDraw; if (typeof orig !== 'function' || typeof W2A === 'undefined' || typeof MD === 'undefined') throw new Error('no mwDraw');
    const N = 16, GR = [[0, 2], [2, 5], [5, 8], [8, 12], [12, 16]], cols = new Array(101);
    let lastK = -1, up = 0, dn = 0, geom = null, cv = null, g = null, box = null;
    function nowBars(playing) {
      if (box._p !== playing) { box._p = playing; box.classList.toggle('on', playing); }
      const bs = box.children, noMx = typeof MX === 'undefined' || !MX.got;
      for (let i = 0; i < 5; i++) {
        let s = 0; for (let j = GR[i][0]; j < GR[i][1]; j++) s += W2A.b[j];
        const v = playing ? Math.min(1, .18 + Math.pow(s / (GR[i][1] - GR[i][0]), .8) * 1.15 + (noMx ? .25 * (.5 + .5 * Math.sin(performance.now() / 170 + i * 1.7)) : 0)) : .14, str = 'scaleY(' + v.toFixed(2) + ')';
        if (bs[i]._s !== str) { bs[i]._s = str; bs[i].style.transform = str; }
      }
    }
    function mine() {
      const c2 = $('mwEq'); if (!c2) return;
      if (c2 !== cv) { cv = c2; g = cv.getContext('2d'); box = $('mwNow'); geom = null; }
      if (!box) return orig();
      const dr = !!state.mw.eq, W = cv.width, H = cv.height, st = state.mw.st, now2 = performance.now();
      const dt2 = Math.min(80, now2 - (W2A.t || now2)), k2 = dt2 / 32, gn = Math.max(.15, Math.min(3, ((state.music && state.music.gain) || 60) / 100)); W2A.t = now2;
      const vm1 = !!(state.music && state.music.vm === 1), src = HOST && typeof MX !== 'undefined' ? MX.tb : null; let sum = 0, moved = 0;
      if (k2 !== lastK || vm1 !== mine._vm) { lastK = k2; mine._vm = vm1; up = 1 - Math.pow(vm1 ? .06 : .62, k2); dn = 1 - Math.pow(vm1 ? .6 : .9, k2); }
      for (let i = 0; i < N; i++) { const old = W2A.b[i], tgt = src ? Math.min(1, (src[i] || 0) * gn) : old; if (src) W2A.b[i] += (tgt - old) * (tgt > old ? up : dn); const d = W2A.b[i] - old; if (d > moved) moved = d; else if (-d > moved) moved = -d; sum += W2A.b[i]; }
      W2A.lv = sum / N;
      if (now2 - W2A.colT > 1500) { W2A.colT = now2; const c = getComputedStyle(document.documentElement).getPropertyValue('--a').trim(); if (c && c !== W2A.col) { W2A.col = c; cols.fill(undefined); geom = null; } }
      nowBars(MD.st === 4 || (typeof MX !== 'undefined' && MX.play && !MD.ok));
      if (!dr) return;
      if (state.mw.lvl) { const tx = `${w2('load')} ${Math.round(W2A.lv * 100)}%`, lv = $('mwLv'); if (lv && lv._v !== tx) { lv._v = tx; lv.textContent = tx; } }
      if (moved < .0015 && geom !== null && geom.st === st && geom.W === W && geom.H === H) return;   // the picture would not change by more than a fraction of a pixel
      g.clearRect(0, 0, W, H); const gap = 6, bw = (W - gap * (N - 1)) / N; let curA = -1;
      for (let i = 0; i < N; i++) {
        const v = Math.max(.04, Math.min(1, W2A.b[i])), x = i * (bw + gap), a = Math.round((.45 + v * .55) * 20) / 20;
        if (a !== curA) { curA = a; const q = Math.round(a * 100); g.fillStyle = cols[q] || (cols[q] = `rgba(${W2A.col},${q / 100})`); }
        if (st === 1) { const h = v * H / 2; g.fillRect(x, H / 2 - h, bw, h * 2); }
        else if (st === 2) { const n = Math.max(1, Math.round(v * 6)); for (let k = 0; k < n; k++) { g.beginPath(); g.arc(x + bw / 2, H - 6 - k * 11, Math.min(bw / 2, 4.5), 0, 6.283); g.fill(); } }
        else { const h = v * H; g.fillRect(x, H - h, bw, h); }
      }
      geom = {st, W, H};
    }
    G.mwDraw = mine; note('music', true);   // the equaliser is a live canvas: its parity with the original is proven in the arena (extras/arena), a self-test here would need audio
  }

  /* ---------------- start ---------------- */
  for (const [k, f] of [['progress', progress], ['notes', notes], ['system', system], ['music', music]]) { try { f(); } catch (e) { note(k, false, String(e && e.message || e)); } }
  const root = document.documentElement.classList;
  if (ok.progress && G.ydWoptBarsOn) { root.add('wopt-bars-p'); G.ydWoptBarsOn(true); }   // CSS: width:100% + transform (see wopt.css)
  if (ok.system && G.ydWoptSysBars) { root.add('wopt-bars-s'); G.ydWoptSysBars(true); }
  if (ok.progress && G.forceClockUpdate) G.forceClockUpdate();
  G.ydWopt = ok;
})();
