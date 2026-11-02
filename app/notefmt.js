/* YD Release 1.1 part 8: text formatting for the Notes widget.
   Buttons: bold, italic, underline, strike, font, size (A-, A+, number, presets), colour, clear. A live preview shows the result.
   The note stays a plain string with small marks (so undo, AI, presets and the host keep working):
   **bold** *italic* ++underline++ ~~strike~~ {s24}size{/} {f:serif}font{/} {c:#ff8800}colour{/}   (rendered by noteMarkdown in script.js) */
(function () {
  'use strict';
  const $ = id => document.getElementById(id);
  const ta = () => $('sheetEditor');
  const TAG = '\\{(?:s\\d{1,2}|f:[a-z]+|c:#[0-9a-fA-F]{6})\\}';
  const BASE = 16;

  /* ---------- helpers ---------- */
  function wordRange(v, s, e) {   // no selection = the word under the caret
    if (s !== e) return [s, e];
    let a = s, b = e;
    while (a > 0 && /\S/.test(v[a - 1])) a--;
    while (b < v.length && /\S/.test(v[b])) b++;
    return [a, b];
  }
  function inner(v, s, e) {   // a selection that holds a whole {tag}...{/} moves inside it
    const re = new RegExp('^(' + TAG + ')');
    for (let i = 0; i < 6; i++) {
      const m = re.exec(v.slice(s, e));
      if (!m || !v.slice(s, e).endsWith('{/}') || e - s <= m[1].length + 3) break;
      s += m[1].length; e -= 3;
    }
    return [s, e];
  }
  function chain(v, s, e) {   // tags that wrap exactly [s, e]: nearest first
    const opens = []; let p = s;
    const re = new RegExp('(' + TAG + ')$');
    let m;
    while ((m = re.exec(v.slice(0, p)))) { opens.push({start: p - m[0].length, end: p, tag: m[1].slice(1, -1)}); p -= m[0].length; }
    let closes = 0, q = e;
    while (v.startsWith('{/}', q)) { closes++; q += 3; }
    return opens.slice(0, closes).map((o, k) => Object.assign(o, {closeAt: e + 3 * k}));
  }
  function active(v, pos) {   // which size / font / colour is in force at pos (display only)
    const stack = [], re = new RegExp(TAG + '|\\{\\/\\}', 'g'); let m;
    const head = v.slice(0, pos);
    while ((m = re.exec(head))) { if (m[0] === '{/}') stack.pop(); else stack.push(m[0].slice(1, -1)); }
    const r = {s: null, f: null, c: null};
    stack.forEach(t => { if (/^s\d/.test(t)) r.s = +t.slice(1); else if (t.startsWith('f:')) r.f = t.slice(2); else if (t.startsWith('c:')) r.c = t.slice(2); });
    return r;
  }
  function put(v2, s, e) {
    const el = ta();
    if (v2.length > el.maxLength) { if (window.toast) toast('2000 / 2000'); return false; }
    el.focus({preventScroll: true});
    el.value = v2; el.setSelectionRange(Math.max(0, s), Math.max(0, e));
    commitField(); updateTools(); return true;
  }

  /* ---------- simple marks: ** * ++ ~~ ---------- */
  function run(v, i, dir, ch) { let n = 0; for (let k = dir < 0 ? i - 1 : i; k >= 0 && k < v.length && v[k] === ch; k += dir) n++; return n; }
  function toggleMark(m) {
    const el = ta(), v = el.value;
    let [s, e] = wordRange(v, el.selectionStart, el.selectionEnd);
    if (s === e) { put(v.slice(0, s) + m + m + v.slice(e), s + m.length, s + m.length); return; }   // empty: a pair, caret in the middle
    const L = m.length;
    let on = false;
    if (m === '*') { const b = run(v, s, -1, '*'), a = run(v, e, 1, '*'); on = b % 2 === 1 && a % 2 === 1; }
    else if (m === '**') { on = run(v, s, -1, '*') >= 2 && run(v, e, 1, '*') >= 2 && v.slice(s - 2, s) === '**' && v.slice(e, e + 2) === '**'; }
    else on = v.slice(s - L, s) === m && v.slice(e, e + L) === m;
    if (on) { put(v.slice(0, s - L) + v.slice(s, e) + v.slice(e + L), s - L, e - L); return; }
    const sel = v.slice(s, e);
    if (m !== '*' && sel.length > 2 * L && sel.startsWith(m) && sel.endsWith(m)) { put(v.slice(0, s) + sel.slice(L, -L) + v.slice(e), s, e - 2 * L); return; }   // the marks themselves are selected
    put(v.slice(0, s) + m + sel + m + v.slice(e), s + L, e + L);
  }

  /* ---------- tags: size / font / colour ---------- */
  const isKind = (tag, kind) => kind === 's' ? /^s\d/.test(tag) : tag.startsWith(kind + ':');
  function setTag(kind, val) {   // val === null removes it
    const el = ta(), v = el.value;
    let [s, e] = wordRange(v, el.selectionStart, el.selectionEnd);
    const tagStr = val == null ? '' : (kind === 's' ? 's' + val : kind + ':' + val);
    if (s === e) { if (tagStr) put(v.slice(0, s) + '{' + tagStr + '}{/}' + v.slice(e), s + tagStr.length + 2, s + tagStr.length + 2); return; }
    [s, e] = inner(v, s, e);
    const same = chain(v, s, e).find(o => isKind(o.tag, kind));
    if (same) {
      if (!tagStr) {   // remove this pair
        const out = v.slice(0, same.start) + v.slice(same.end, same.closeAt) + v.slice(same.closeAt + 3);
        put(out, s - (same.end - same.start), e - (same.end - same.start)); return;
      }
      const out = v.slice(0, same.start) + '{' + tagStr + '}' + v.slice(same.end);
      const d = tagStr.length + 2 - (same.end - same.start);
      put(out, s + d, e + d); return;
    }
    if (!tagStr) return;
    put(v.slice(0, s) + '{' + tagStr + '}' + v.slice(s, e) + '{/}' + v.slice(e), s + tagStr.length + 2, e + tagStr.length + 2);
  }
  function curSize() { const el = ta(); const a = active(el.value, el.selectionStart); return a.s || BASE; }
  const clampSize = n => Math.max(8, Math.min(72, Math.round(n)));
  function stepSize(d) { setTag('s', clampSize(curSize() + d)); }

  function clearFormat() {
    const el = ta(), v = el.value;
    let [s, e] = wordRange(v, el.selectionStart, el.selectionEnd);
    if (s === e) return;
    [s, e] = inner(v, s, e);
    let ch = chain(v, s, e), out = v, ns = s, ne = e;
    for (let k = ch.length - 1; k >= 0; k--) {   // outer first: cut closes and opens from the back
      const o = ch[k];
      out = out.slice(0, o.closeAt) + out.slice(o.closeAt + 3);
    }
    let removed = 0;
    ch.slice().sort((a, b) => b.start - a.start).forEach(o => { out = out.slice(0, o.start) + out.slice(o.end); removed += o.end - o.start; });
    ns -= removed; ne -= removed;
    const sel = out.slice(ns, ne).replace(new RegExp(TAG + '|\\{\\/\\}|\\*\\*|\\+\\+|~~|__|\\*', 'g'), '');
    out = out.slice(0, ns) + sel + out.slice(ne);
    put(out, ns, ns + sel.length);
  }

  /* ---------- toolbar state + preview ---------- */
  function updateTools() {
    if (typeof isNote !== 'function' || !isNote()) return;
    const el = ta(), v = el.value, a = active(v, el.selectionStart);
    const sz = $('fmtSize'); if (sz && document.activeElement !== sz) sz.value = a.s || '';
    const fs = $('fmtFont'); if (fs && document.activeElement !== fs) fs.value = a.f && fs.querySelector('option[value="' + a.f + '"]') ? a.f : '';
    const [s, e] = [el.selectionStart, el.selectionEnd];
    const [ws, we] = wordRange(v, s, e), sel = v.slice(ws, we);
    const has = (m) => ws !== we && (m === '*' ? run(v, ws, -1, '*') % 2 === 1 && run(v, we, 1, '*') % 2 === 1 : v.slice(ws - m.length, ws) === m && v.slice(we, we + m.length) === m);
    const mark = {b: '**', i: '*', u: '++', s: '~~'};
    document.querySelectorAll('#fmtTools [data-fmt]').forEach(b => { const m = mark[b.dataset.fmt]; if (m) b.classList.toggle('on', ws !== we && has(m)); });
    const col = $('fmtColor'); if (col && a.c) col.value = a.c;
  }
  window.ydNotePrev = function () {
    const p = $('notePreview'); if (!p) return;
    if (typeof isNote !== 'function' || !isNote()) return;
    const v = ta().value;
    const html = v ? noteMarkdown(v) : '';
    if (p._h !== html) { p._h = html; p.innerHTML = html; }
    p.classList.toggle('empty', !v);
  };

  /* ---------- wiring ---------- */
  function init() {
    const bar = $('fmtTools'); if (!bar) return;
    bar.addEventListener('mousedown', e => { if (!e.target.closest('select,input,label')) e.preventDefault(); });   // buttons must not steal the selection
    bar.addEventListener('click', e => {
      const b = e.target.closest('[data-fmt]'); if (!b) return;
      switch (b.dataset.fmt) {
        case 'b': toggleMark('**'); break;
        case 'i': toggleMark('*'); break;
        case 'u': toggleMark('++'); break;
        case 's': toggleMark('~~'); break;
        case 'sizeUp': stepSize(2); break;
        case 'sizeDown': stepSize(-2); break;
        case 'small': setTag('s', 12); break;
        case 'big': setTag('s', 24); break;
        case 'huge': setTag('s', 34); break;
        case 'clear': clearFormat(); break;
      }
    });
    $('fmtFont').addEventListener('change', e => { const f = e.target.value; setTag('f', f || null); e.target.blur(); ta().focus({preventScroll: true}); });
    $('fmtSize').addEventListener('change', e => { const n = parseInt(e.target.value, 10); setTag('s', Number.isFinite(n) ? clampSize(n) : null); ta().focus({preventScroll: true}); });
    $('fmtSize').addEventListener('keydown', e => { if (e.key === 'Enter') { e.preventDefault(); e.target.dispatchEvent(new Event('change')); } e.stopPropagation(); });
    $('fmtColor').addEventListener('change', e => { setTag('c', e.target.value); ta().focus({preventScroll: true}); });
    const el = ta();
    ['keyup', 'mouseup', 'input', 'focus', 'select'].forEach(n => el.addEventListener(n, () => { updateTools(); window.ydNotePrev(); }));
    el.addEventListener('keydown', e => {   // Ctrl+B / Ctrl+I / Ctrl+U
      if (typeof isNote !== 'function' || !isNote() || !(e.ctrlKey || e.metaKey) || e.altKey || e.shiftKey) return;
      const k = String(e.key).toLowerCase(), m = {b: '**', i: '*', u: '++'}[k];
      if (m) { e.preventDefault(); toggleMark(m); }
    });
    const open0 = window.openSheet;
    if (typeof open0 === 'function') window.openSheet = function (k) { const r = open0.apply(this, arguments); setTimeout(() => { window.ydNotePrev(); updateTools(); }, 0); return r; };
  }
  if (document.readyState === 'loading') document.addEventListener('DOMContentLoaded', init); else init();
})();

/* ===== part 8b: the note window - drag by its head, resize by edges / corners, text scale of the widget ===== */
(function () {
  'use strict';
  const $ = id => document.getElementById(id);
  const KEY = 'yd_sheet_v1';
  let sh = null, sc = 1;
  const num = (v, d) => { const n = parseFloat(v); return Number.isFinite(n) ? n : d; };
  const getV = n => num(sh.style.getPropertyValue(n), 0);
  const uiScale = () => { sc = num(getComputedStyle(document.documentElement).getPropertyValue('--ui'), 1) || 1; return sc; };
  function store() { try { localStorage.setItem(KEY, JSON.stringify({x: getV('--kdx'), y: getV('--kdy'), w: num(sh.style.getPropertyValue('--kwu'), 0), h: num(sh.style.getPropertyValue('--ked'), 0)})); } catch (_) {} }
  function clampIn() {   // the window never leaves the screen
    if (!sh || !sh.classList.contains('open')) return;
    const r = sh.getBoundingClientRect(); let dx = 0, dy = 0;
    if (r.left < 6) dx = 6 - r.left; else if (r.right > innerWidth - 6) dx = innerWidth - 6 - r.right;
    if (r.height > innerHeight - 12 || r.top < 6) dy = 6 - r.top; else if (r.bottom > innerHeight - 6) dy = innerHeight - 6 - r.bottom;
    if (dx) sh.style.setProperty('--kdx', (getV('--kdx') + dx) + 'px');
    if (dy) sh.style.setProperty('--kdy', (getV('--kdy') + dy) + 'px');
  }
  function drag(el, onMove, cls) {
    el.addEventListener('pointerdown', e => {
      if (e.button !== 0 || e.target.closest('button,input,select,label,textarea')) return;
      const dir = el.dataset && el.dataset.dir, st = {x: e.clientX, y: e.clientY, kx: getV('--kdx'), ky: getV('--kdy'), w: sh.offsetWidth, ed: $('sheetEditor').offsetHeight};
      uiScale(); sh.classList.add(cls); try { el.setPointerCapture(e.pointerId); } catch (_) {} e.preventDefault(); e.stopPropagation();
      const mv = ev => onMove(ev, st, dir);
      const up = () => { el.removeEventListener('pointermove', mv); el.removeEventListener('pointerup', up); el.removeEventListener('pointercancel', up); sh.classList.remove(cls); clampIn(); store(); };
      el.addEventListener('pointermove', mv); el.addEventListener('pointerup', up); el.addEventListener('pointercancel', up);
    });
  }
  function init() {
    sh = $('kbSheet'); if (!sh) return;
    try { const o = JSON.parse(localStorage.getItem(KEY) || 'null'); if (o) { if (o.x || o.y) { sh.style.setProperty('--kdx', num(o.x, 0) + 'px'); sh.style.setProperty('--kdy', num(o.y, 0) + 'px'); } if (o.w > 300) sh.style.setProperty('--kwu', o.w + 'px'); if (o.h > 60) sh.style.setProperty('--ked', o.h + 'px'); } } catch (_) {}
    /* move: by the head (the whole bar, not only an empty edge) */
    drag($('sheetHead'), (ev, st) => {
      sh.style.setProperty('--kdx', (st.kx + ev.clientX - st.x) + 'px');
      sh.style.setProperty('--kdy', (st.ky + ev.clientY - st.y) + 'px');
      const r = sh.getBoundingClientRect();   // soft walls while dragging
      let dx = 0, dy = 0;
      if (r.left < 4) dx = 4 - r.left; else if (r.right > innerWidth - 4) dx = innerWidth - 4 - r.right;
      if (r.top < 4) dy = 4 - r.top; else if (r.bottom > innerHeight - 4) dy = innerHeight - 4 - r.bottom;
      if (dx) sh.style.setProperty('--kdx', (getV('--kdx') + dx) + 'px');
      if (dy) sh.style.setProperty('--kdy', (getV('--kdy') + dy) + 'px');
    }, 'dragging');
    $('sheetHead').addEventListener('dblclick', e => { if (e.target.closest('button')) return; ['--kdx', '--kdy', '--kwu', '--ked'].forEach(n => sh.style.removeProperty(n)); try { localStorage.removeItem(KEY); } catch (_) {} });
    /* resize: sides change the width (the opposite edge stays), the bottom / corners change the height of the text field */
    sh.querySelectorAll('.sheet-grip').forEach(g => drag(g, (ev, st, dir) => {
      const dxs = ev.clientX - st.x, dys = ev.clientY - st.y;
      if (dir.includes('e') || dir.includes('w')) {
        const sign = dir.includes('e') ? 1 : -1;
        const w = Math.max(440, Math.min((innerWidth - 12) / sc, st.w + sign * dxs / sc));
        sh.style.setProperty('--kwu', w + 'px');
        sh.style.setProperty('--kdx', (st.kx + sign * (w - st.w) * sc / 2) + 'px');
      }
      if (dir.includes('s')) {
        const h = Math.max(70, Math.min(innerHeight * .62 / sc, st.ed + dys / sc));
        sh.style.setProperty('--ked', h + 'px');
        sh.style.setProperty('--kdy', Math.min(60, st.ky + (h - st.ed) * sc) + 'px');   // the top edge stays where it was
      }
    }, 'resizing'));
    window.addEventListener('resize', clampIn);
    const o0 = window.openSheet;
    if (typeof o0 === 'function') window.openSheet = function () { const r = o0.apply(this, arguments); setTimeout(() => { clampIn(); fsShow(); }, 650); return r; };

    /* text scale of the Notes widget (10-44 px): buttons in the window, on the panel, and Ctrl + wheel over the note */
    const clampFs = n => Math.max(10, Math.min(44, Math.round(n)));
    const curFs = () => (state.wl && state.wl.nfs) || 16;
    function fsShow() { const v = $('shFsVal'); if (v) v.textContent = curFs(); const d = $('shFsDown'), u = $('shFsUp'); if (d) d.disabled = curFs() <= 10; if (u) u.disabled = curFs() >= 44; }
    function setFs(n) {
      n = clampFs(n); if (n === curFs()) return;
      state.wl.nfs = n; document.documentElement.style.setProperty('--note-fs', n + 'px');
      save(); if (window.w2Apply) try { w2Apply(); } catch (_) {}
      fsShow();
    }
    [['shFsDown', -1], ['shFsUp', 1], ['noteFsDown', -1], ['noteFsUp', 1]].forEach(([id, d]) => { const b = $(id); if (b) b.addEventListener('click', e => { e.stopPropagation(); setFs(curFs() + d); }); });
    ['noteFsDown', 'noteFsUp'].forEach(id => { const b = $(id); if (b) b.addEventListener('pointerdown', e => e.stopPropagation()); });
    const nd = $('noteDisplay');
    if (nd) nd.addEventListener('wheel', e => { if (!e.ctrlKey) return; e.preventDefault(); setFs(curFs() + (e.deltaY < 0 ? 1 : -1)); }, {passive: false});
    fsShow();
  }
  if (document.readyState === 'loading') document.addEventListener('DOMContentLoaded', init); else init();
})();

/* Release 1.3 part 48: the texts of the notes window (toolbar, hints) follow the language. Before, they were written into index.html in Ukrainian only. */
Object.assign(i18n.EN, {nfDrag: 'Drag by this bar', nfFs: 'Text size in the widget', nfFont: 'Font', nfSmall: 'small', nfBig: 'big', nfHuge: 'heading', nfColor: 'Colour', nfClear: 'Clear formatting'});
Object.assign(i18n.UA, {nfDrag: 'Перетягни за цю смугу', nfFs: 'Розмір тексту у віджеті', nfFont: 'Шрифт', nfSmall: 'малий', nfBig: 'великий', nfHuge: 'заголовок', nfColor: 'Колір', nfClear: 'Прибрати форматування'});
window.ydNoteFmtLang = function () {
  const L = k => { const v = i18n[state.uiLang === 'UA' ? 'UA' : 'EN'][k]; return v === undefined ? i18n.EN[k] : v; };
  const T = (sel, a, k) => { const e = document.querySelector(sel); if (e) { if (a === 'text') e.textContent = L(k); else e.setAttribute(a, L(k)); } };
  T('#sheetHead', 'title', 'nfDrag'); T('#kbSheet .sheet-fs', 'title', 'nfFs'); T('#fmtFont option[value=""]', 'text', 'nfFont');
  T('#fmtTools .fmt-small', 'text', 'nfSmall'); T('#fmtTools .fmt-big', 'text', 'nfBig'); T('#fmtTools .fmt-huge', 'text', 'nfHuge');
  T('#fmtTools .fmt-color', 'title', 'nfColor'); T('#fmtTools [data-fmt="clear"]', 'title', 'nfClear');
};
try { window.ydNoteFmtLang(); } catch (_) {}
