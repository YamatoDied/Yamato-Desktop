/* polish2.js - Yamato 2.0: the last polish of the whole interface.
   1. MOVE MODE, redone (the user: "the move mode is total junk"):
      - every visible element gets a small pill label sitting ON its top-left corner (not a floating box above it); the labels never cover each other
      - the buttons of a label (edit, size, hide) appear only on hover / when the element is selected
      - switched-off widgets no longer litter the desktop with "SHOW" boxes: they wait in a "Hidden (N)" list in the top bar
      - the top bar is one glass pill: Free | Grid, undo / redo, Hidden, Tidy up, Done
   2. SOFT TEXT: buttons and labels of the desktop chrome (edge buttons, move mode, notes editor, AI chat) are written in sentence case, not CAPS.
   Overrides layoutChips() of script.js (a global function: positionChips() looks it up each time). */
(function () {
  'use strict';
  if (typeof state === 'undefined') return;
  const $ = id => document.getElementById(id), L = (u, e) => state.uiLang !== 'EN' ? u : e;

  /* ---------------- 2. sentence case for CAPS text in the chrome ---------------- */
  const KEEP = /^(CPU|GPU|RAM|DISK|AI|ШІ|UA|EN|OK|FPS|USB|PC|ПК|WE|URL|ID|GIF|MP4|HDR|RGB|B|I|U|S|A|Tx)$/;
  const isCaps = s => { const l = s.replace(/[^A-Za-zА-Яа-яІіЇїЄєҐґ]/g, ''); return l.length >= 3 && l === l.toUpperCase() && l !== l.toLowerCase(); };
  function soft(s) {
    return s.split(/(\s·\s|\s\/\s)/).map(part => {
      if (!isCaps(part)) return part;
      const words = part.split(/(\s+)/); let first = true;
      return words.map(w => {
        if (/^\s+$/.test(w) || !/[A-Za-zА-Яа-яІіЇїЄєҐґ]/.test(w)) return w;
        if (KEEP.test(w.replace(/[^A-Za-zА-Яа-яІіЇїЄєҐґ]/g, ''))) { first = false; return w; }
        let o = w.toLowerCase();
        if (first) { o = o.replace(/[a-zа-яіїєґ]/, c => c.toUpperCase()); first = false; }
        return o;
      }).join('');
    }).join('');
  }
  /* 2.0 stage 4 (H): the settings window too - but not the live widget previews inside it (the Workshop templates, widget faces) */
  const ROOTS = ['#edgeUi', '#moveBar', '#moveLayer', '#kbSheet', '#aiChat', '#toast', '.editor-shell'];
  const SKIP = '.wk-widget,.wk-tpl-pv,.panel-code,.wk-lbl,.wk-b,.s2-ys-pv,.lk-pv,.ydg-pv,.clock-preview,.ck-pv,.qs-th,textarea,input,code,pre';
  function softIn(root) {
    const w = document.createTreeWalker(root, NodeFilter.SHOW_TEXT); let n;
    while ((n = w.nextNode())) { const v = n.nodeValue; if (root.classList && root.classList.contains('editor-shell') && n.parentElement && n.parentElement.closest(SKIP)) continue; if (v && v.trim().length > 2 && isCaps(v.replace(/Ctrl\+Alt\+\w|Ctrl|Alt|Shift/g, 'X'))) { const s = soft(v); if (s !== v) n.nodeValue = s; } else if (v && /[А-ЯA-Z]{3,}/.test(v) && v.indexOf(' · ') > 0) { const s = soft(v); if (s !== v) n.nodeValue = s; } }
  }
  /* Stage 1 (E): this used to run 30 ms LATER, so the CAPS text was painted first and then replaced: a button whose text is re-set every few seconds
     (LOCK, every 3 s) blinked between "БЛОКУВАТИ" and "Блокувати" for ever. A MutationObserver callback runs before the next paint, so doing it
     right there means the CAPS text is never seen. Only the root that changed is walked; our own change triggers one more (empty) pass. */
  function softAll() { ROOTS.forEach(sel => { const r = document.querySelector(sel); if (r) { if (sel === '.editor-shell') softPart(r, r); else softIn(r); } }); }
  ROOTS.forEach(sel => { const r = document.querySelector(sel); if (!r) return;
    if (sel !== '.editor-shell') { new MutationObserver(() => softIn(r)).observe(r, {subtree: true, childList: true, characterData: true}); return; }
    /* the settings window is big and some pages tick every second: only the changed parts are walked */
    new MutationObserver(recs => { const seen = new Set(); recs.forEach(m => { const t = m.type === 'characterData' ? m.target.parentElement : m.target; if (t && !seen.has(t)) { seen.add(t); softPart(r, t); } }); }).observe(r, {subtree: true, childList: true, characterData: true});
  });
  /* word by word, for the settings: "НЕ на весь екран" -> "Не на весь екран", "ГАРЯЧА КЛАВІША (Ctrl+Alt+E)" -> "Гаряча клавіша (Ctrl+Alt+E)".
     Only words written fully in capitals change; short Latin ones (GPU, BPM, GLSL) and the KEEP list stay. */
  const LET = /[A-Za-zА-Яа-яІіЇїЄєҐґ]/, CAPW = /^[^a-zа-яіїєґ]*[A-ZА-ЯІЇЄҐ]{2,}[^a-zа-яіїєґ]*$/;
  function soft2(s) {
    if (!/[A-ZА-ЯІЇЄҐ]{2,}/.test(s)) return s;
    let start = true;
    return s.split(/(\s+)/).map(w => {
      if (/^\s+$/.test(w) || !LET.test(w)) { if (/[.!?:]$/.test(w)) start = true; return w; }
      const core = w.replace(/[^A-Za-zА-Яа-яІіЇїЄєҐґ]/g, ''), wasStart = start; start = /[.!?:]$/.test(w);
      if (!wasStart && /^[ЗВІУАЙОКСЯ]$/.test(core) && /^[^A-Za-zА-Яа-яІіЇїЄєҐґ]*[ЗВІУАЙОКСЯ][^A-Za-zА-Яа-яІіЇїЄєҐґ]*$/.test(w)) return w.toLowerCase();   // a lone Ukrainian preposition left in capitals (ЧАТ З ШІ)
      if (!CAPW.test(w) || KEEP.test(core) || (/^[A-Z]+$/.test(core) && core.length <= 4) || /\d/.test(w) && /^[A-Z0-9]+$/.test(core)) return w;
      let o = w.toLowerCase(); if (wasStart) o = o.replace(/[a-zа-яіїєґ]/, c => c.toUpperCase());
      return o;
    }).join('');
  }
  function softPart(root, el) { if (el.closest && el.closest(SKIP)) return; const w = document.createTreeWalker(el, NodeFilter.SHOW_TEXT); let n; while ((n = w.nextNode())) { if (n.parentElement && n.parentElement.closest(SKIP)) continue; const v = n.nodeValue; if (v && v.trim().length > 2) { const s = soft2(v); if (s !== v) n.nodeValue = s; } } }
  softAll();

  /* ---------------- 1. MOVE MODE ---------------- */
  const layer = $('moveLayer'), bar = $('moveBar'); if (!layer || !bar || typeof layoutChips !== 'function') return;
  const moving = () => document.body.classList.contains('move-mode');

  /* the labels: on the element's corner, pushed down / aside while they would cover one already placed */
  window.layoutChips = function () {
    if (!moving()) return;
    const W = innerWidth, H = innerHeight, placed = [];
    const chips = [...layer.querySelectorAll('.move-chip')].filter(c => !c.classList.contains('is-hidden'));
    const info = chips.map(chip => { const k = chip.dataset.key, el = $(elementIds[k]); return {chip, k, r: el ? el.getBoundingClientRect() : null}; }).filter(x => x.r && x.r.width + x.r.height > 0);
    info.sort((a, b) => a.r.top - b.r.top || a.r.left - b.r.left);
    info.forEach(({chip, k, r}) => {
      const w = chip.offsetWidth, h = chip.offsetHeight, small = r.width < w + 24 || r.height < h * 2.2;
      let x = r.left + (small ? 0 : 10), y = k === 'bottomGrid' ? r.bottom + 8 : small ? r.top - h - 6 : r.top + 10;
      x = Math.min(Math.max(6, x), W - w - 6); y = Math.min(Math.max(6, y), H - h - 6);
      for (let i = 0; i < 12; i++) {   // move away from labels already placed
        const hit = placed.find(p => x < p.x + p.w + 4 && x + w + 4 > p.x && y < p.y + p.h + 4 && y + h + 4 > p.y); if (!hit) break;
        y = hit.y + hit.h + 5; if (y + h > H - 6) { y = Math.max(6, r.top); x = hit.x + hit.w + 6; }
      }
      placed.push({x, y, w, h});
      chip.style.transform = 'translate(' + Math.round(x) + 'px,' + Math.round(y) + 'px)';
    });
    paintHidden();
  };

  /* chips: name, the hide button as a small ✕, tidy labels */
  function dressChips() {
    layer.querySelectorAll('.move-chip').forEach(chip => {
      const v = chip.querySelector('.chip-vis'); if (v && !v.dataset.p2) { v.dataset.p2 = 1; v.title = L('Сховати', 'Hide'); v.setAttribute('aria-label', v.title); }
      const g = chip.querySelector('.chip-grip'); if (g) g.textContent = '';
    });
  }
  new MutationObserver(() => { dressChips(); }).observe(layer, {childList: true});

  /* the top bar: Hidden (N) with its list, Tidy up */
  const hb = document.createElement('button'); hb.type = 'button'; hb.className = 'mini-btn mv-hid'; hb.id = 'mvHidden';
  const tb = document.createElement('button'); tb.type = 'button'; tb.className = 'mini-btn mv-tidy'; tb.id = 'mvTidy';
  const pop = document.createElement('div'); pop.className = 'mv-pop'; pop.id = 'mvPop';
  const done = $('doneMove'); if (done) { done.before(tb, hb); } else bar.append(tb, hb);
  bar.append(pop);
  hb.onclick = e => { e.stopPropagation(); pop.classList.toggle('open'); paintHidden(); };
  tb.onclick = e => { e.stopPropagation(); if (window.ydTidy && ydTidy()) { if (typeof positionChips === 'function') positionChips(); if (typeof toast === 'function') toast(L('Розкладено акуратно. ↶ — повернути', 'Tidied up. ↶ to undo')); } };
  document.addEventListener('pointerdown', e => { if (!e.target.closest('#mvPop,#mvHidden')) pop.classList.remove('open'); }, true);
  function paintHidden() {
    const keys = (typeof chipKeys !== 'undefined' ? chipKeys : []).filter(k => state.hidden && state.hidden[k]);
    hb.textContent = L('Сховані', 'Hidden') + ' · ' + keys.length; hb.disabled = !keys.length; if (!keys.length) pop.classList.remove('open');
    tb.textContent = L('Розкласти акуратно', 'Tidy up');
    const sig = keys.join() + state.uiLang; if (pop._s === sig) return; pop._s = sig; pop.textContent = '';
    const h = document.createElement('div'); h.className = 'mv-pop-h'; h.textContent = L('Вимкнені елементи — натисни, щоб показати', 'Switched-off items — click to show'); pop.append(h);
    keys.forEach(k => {
      const b = document.createElement('button'); b.type = 'button'; b.className = 'mv-pop-b';
      b.textContent = typeof t === 'function' && chipNames[k] ? t(chipNames[k]) : k;
      b.onclick = e => { e.stopPropagation(); state.hidden[k] = false; try { save(); } catch (_) {} setOffsetStyle(k); if (typeof refreshChip === 'function') refreshChip(k); if (typeof positionChips === 'function') positionChips(); };
      pop.append(b);
    });
  }
  /* re-place the labels when the window changes size or a widget changes size */
  addEventListener('resize', () => { if (moving() && typeof positionChips === 'function') positionChips(); });
  new MutationObserver(() => { if (moving()) { dressChips(); paintHidden(); if (typeof positionChips === 'function') positionChips(); } else pop.classList.remove('open'); })
    .observe(document.body, {attributes: true, attributeFilter: ['class']});
})();
