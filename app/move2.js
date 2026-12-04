/* move2.js - Yamato 2.0 stage 4 (K): a better move mode.
   1. SNAPPING: "Free" now has magnets - a widget clings to the edges / centres of the other widgets, to the safe margin of the screen and to its
      centre (thin guide lines show where). "Grid" has three sizes (state.mvg 0 small, 1 medium, 2 large), its dots are shown while moving.
      Overrides computeShift() of script.js (a global function: onPointerMove / fmMove look it up each time).
   2. REMOVE: the selected widget's label shows a clear "Прибрати" button; Delete / Backspace removes the selected widget too.
   3. ADD WIDGET: a button in the top bar opens a picker of every widget, grouped; a click puts a switched-off widget on a free place
      (or removes one that is on). Replaces the old "Hidden (N)" list of polish2.js. */
(function () {
  'use strict';
  if (typeof state === 'undefined' || typeof computeShift !== 'function') return;
  const $ = id => document.getElementById(id), L = (u, e) => state.uiLang !== 'EN' ? u : e;
  const mk = (t, c, txt) => { const e = document.createElement(t); if (c) e.className = c; if (txt != null) e.textContent = txt; return e; };
  const bar = $('moveBar'), layer = $('moveLayer'); if (!bar || !layer) return;
  const moving = () => document.body.classList.contains('move-mode');
  const CELLS = [64, 48, 32];
  const mvg = () => (state.mvg === undefined || state.mvg === null) ? 1 : state.mvg | 0;
  const step = () => innerWidth / CELLS[Math.min(2, mvg())];
  const GAP = 14, MAG = 9;

  /* ---------- 1. snapping ---------- */
  const gV = mk('div', 'mv2-guide mv2-gv'), gH = mk('div', 'mv2-guide mv2-gh'); document.body.append(gV, gH);
  function dragKey() {
    try { if (typeof dragging !== 'undefined' && dragging && dragging.key) return dragging.key; } catch (_) {}
    try { if (typeof FM !== 'undefined' && FM && FM.d && FM.d.key) return FM.d.key; } catch (_) {}
    return null;
  }
  let cache = null;
  function targets(rect) {
    if (cache && cache.rect === rect) return cache;
    const W = innerWidth, H = innerHeight, k = dragKey(), me = k && $(elementIds[k]);
    const xs = [], ys = [], M = Math.round(Math.min(W, H) * .022);
    xs.push({v: M, e: 'l'}, {v: W - M, e: 'r'}, {v: W / 2, e: 'c'});
    ys.push({v: M, e: 't'}, {v: H - M, e: 'b'}, {v: H / 2, e: 'c'});
    document.querySelectorAll('.moveable').forEach(el => {
      if (!el || el === me || (me && (me.contains(el) || el.contains(me)))) return;
      if (el.classList.contains('hidden-element')) return;
      const r = el.getBoundingClientRect(); if (r.width < 8 || r.height < 8) return;
      const cs = getComputedStyle(el); if (cs.display === 'none' || cs.visibility === 'hidden' || +cs.opacity < .05) return;
      xs.push({v: r.left, e: 'l'}, {v: r.right, e: 'r'}, {v: r.left + r.width / 2, e: 'c'}, {v: r.right + GAP, e: 'l', o: 1}, {v: r.left - GAP, e: 'r', o: 1});
      ys.push({v: r.top, e: 't'}, {v: r.bottom, e: 'b'}, {v: r.top + r.height / 2, e: 'c'}, {v: r.bottom + GAP, e: 't', o: 1}, {v: r.top - GAP, e: 'b', o: 1});
    });
    cache = {rect, xs, ys}; return cache;
  }
  function best(edges, list) {   // edges: {l: x, c: x, r: x}; finds the smallest pull within MAG
    let b = null;
    list.forEach(t => {
      const keys = t.e === 'c' ? ['c'] : t.o ? [t.e] : t.e === 'l' || t.e === 'r' ? ['l', 'r'] : ['t', 'b'];
      keys.forEach(k => { if (edges[k] === undefined) return; const d = t.v - edges[k]; if (Math.abs(d) <= MAG && (!b || Math.abs(d) < Math.abs(b.d))) b = {d, at: t.v}; });
    });
    return b;
  }
  const old = window.computeShift;
  window.computeShift = function (rect, dx, dy, snap) {
    if (snap === 'none' || !moving() && !dragKey()) { hideGuides(); return old.apply(this, arguments); }
    const W = innerWidth, H = innerHeight;
    let gx = null, gy = null;
    if (snap === 'grid') {
      const st = step();
      dx = Math.round((rect.left + dx) / st) * st - rect.left;
      dy = Math.round((rect.top + dy) / st) * st - rect.top;
    } else {
      const T = targets(rect), l = rect.left + dx, t = rect.top + dy;
      const bx = best({l, c: l + rect.width / 2, r: l + rect.width}, T.xs), by = best({t, c: t + rect.height / 2, b: t + rect.height}, T.ys);
      if (bx) { dx += bx.d; gx = bx.at; }
      if (by) { dy += by.d; gy = by.at; }
    }
    dx = Math.min(Math.max(dx, -rect.left), W - rect.right);
    dy = Math.min(Math.max(dy, -rect.top), H - rect.bottom);
    showGuide(gV, gx, 'left'); showGuide(gH, gy, 'top');
    return {dx, dy, gv: false, gh: false};
  };
  function showGuide(g, v, side) { if (v === null) { g.classList.remove('on'); return; } g.style[side] = Math.round(v) + 'px'; g.classList.add('on'); }
  function hideGuides() { gV.classList.remove('on'); gH.classList.remove('on'); }
  addEventListener('pointerup', () => { cache = null; hideGuides(); }, true);
  addEventListener('pointercancel', () => { cache = null; hideGuides(); }, true);

  /* the grid seg: Free (magnets) | Grid + its size */
  const seg = bar.querySelector('.seg');
  const sz = mk('div', 'seg mv2-size');
  [['Дрібна', 'Small'], ['Середня', 'Medium'], ['Велика', 'Large']].forEach((n, i) => { const b = mk('button', 'mini-btn'); b.type = 'button'; b.dataset.v = i; b.onclick = e => { e.stopPropagation(); state.mvg = i; try { save(); } catch (_) {} paintGrid(); }; sz.append(b); });
  if (seg) seg.after(sz);
  function paintGrid() {
    const g = $('gridOverlay'); if (g) g.style.setProperty('--cell', step() + 'px');
    sz.querySelectorAll('button').forEach((b, i) => { b.textContent = L(['Дрібна', 'Середня', 'Велика'][i], ['Small', 'Medium', 'Large'][i]); b.classList.toggle('active', mvg() === i); });
    sz.hidden = state.snap !== 'grid';
    const f = $('modeFree'), gr = $('modeGrid');
    if (f) { f.textContent = L('Магніти', 'Magnets'); f.title = L('Вільно: віджет липне до країв і центрів інших віджетів', 'Free: a widget clings to the edges and centres of the others'); }
    if (gr) gr.textContent = L('Сітка', 'Grid');
  }
  ['modeFree', 'modeGrid'].forEach(id => { const b = $(id); if (b) b.addEventListener('click', () => setTimeout(paintGrid, 0)); });
  addEventListener('resize', () => { if (moving()) paintGrid(); });

  /* ---------- 2. remove ---------- */
  function removeKey(k) {
    if (!k || !state.hidden) return;
    state.hidden[k] = true; try { save(); } catch (_) {}
    try { setOffsetStyle(k); } catch (_) {}
    try { if (typeof refreshChip === 'function') refreshChip(k); if (typeof positionChips === 'function') positionChips(); } catch (_) {}
    if (typeof toast === 'function') toast(L('Прибрано. Повернути — кнопка «Додати віджет»', 'Removed. Bring it back with "Add widget"'));
    paintAdd();
  }
  function dress() {
    layer.querySelectorAll('.move-chip').forEach(chip => {
      const v = chip.querySelector('.chip-vis'); if (!v || v.dataset.m2) return; v.dataset.m2 = 1;
      v.dataset.l = L('Прибрати', 'Remove'); v.title = L('Прибрати зі столу', 'Remove from the desktop');
    });
  }
  new MutationObserver(dress).observe(layer, {childList: true});
  document.addEventListener('keydown', e => {
    if (!moving() || e.repeat) return;
    if (e.target && e.target.closest && e.target.closest('input,textarea,[contenteditable="true"]')) return;
    if ((e.key === 'Delete' || e.key === 'Backspace') && typeof selectedMove !== 'undefined' && selectedMove) { e.preventDefault(); const k = selectedMove; try { selectMove(null); } catch (_) {} removeKey(k); }
  });

  /* ---------- 3. add widget ---------- */
  const GROUPS = [
    {n: ['Інформація', 'Information'], k: ['cal', 'nowp', 'rings', 'batr', 'wxsq', 'act', 'face', 'progressPanel']},
    {n: ['Справи', 'To do'], k: ['timer', 'daily', 'rem', 'notesPanel', 'calc']},
    {n: ['Більше', 'More'], k: ['mediaHub', 'aiPanel', 'chaos']},
    {n: ['Старі', 'Old ones'], old: 1, k: ['musicw', 'weather', 'sysPanel', 'mediaPanel', 'pct']},   // every one has a newer twin above: only shown while it is on the desktop
    {n: ['Годинник і написи', 'Clock and labels'], k: ['heroGroup', 'analog', 'brand', 'custom1', 'custom2', 'custom3', 'bottomGrid']},
    {n: ['Майстерня', 'Workshop'], k: ['wk1', 'wk2', 'wk3', 'wk4']}
  ];
  const keysOk = () => (typeof chipKeys !== 'undefined' ? chipKeys : editKeyList);
  const nameOf = k => (typeof t === 'function' && chipNames[k]) ? t(chipNames[k]) : k;
  const ab = mk('button', 'mini-btn mv2-add'); ab.type = 'button'; ab.id = 'mvAdd';
  const sheet = mk('div', 'mv2-sheet'); sheet.id = 'mvAddSheet';
  const done = $('doneMove'); if (done) done.before(ab); else bar.append(ab);
  bar.append(sheet);
  ab.onclick = e => { e.stopPropagation(); sheet.classList.toggle('open'); if (sheet.classList.contains('open')) buildSheet(); };
  document.addEventListener('pointerdown', e => { if (!e.target.closest('#mvAddSheet,#mvAdd')) sheet.classList.remove('open'); }, true);
  function paintAdd() {
    const n = keysOk().filter(k => state.hidden && state.hidden[k]).length;
    ab.textContent = L('＋ Додати віджет', '＋ Add widget');
    ab.title = n ? L('Вимкнено: ' + n, 'Switched off: ' + n) : '';
    if (sheet.classList.contains('open')) buildSheet();
  }
  function buildSheet() {
    sheet.textContent = '';
    const top = mk('div', 'mv2-sh-top'); top.append(mk('b', '', L('Додати віджет', 'Add widget')), mk('small', '', L('Натисни, щоб поставити на вільне місце. Ще раз — прибрати.', 'Click to put it on a free place. Again to remove it.')));
    sheet.append(top);
    const ok = keysOk();
    GROUPS.forEach(g => {
      const ks = g.k.filter(k => ok.includes(k) && $(elementIds[k]) && !(g.old && state.hidden[k])); if (!ks.length) return;
      sheet.append(mk('div', 'mv2-sh-h', L(g.n[0], g.n[1])));
      const grid = mk('div', 'mv2-sh-grid');
      ks.forEach(k => {
        const on = !(state.hidden && state.hidden[k]);
        const b = mk('button', 'mv2-tile' + (on ? ' on' : '')); b.type = 'button'; b.dataset.k = k;
        b.append(mk('span', 'mv2-ic mv2-ic-' + k), mk('b', '', nameOf(k)), mk('small', '', on ? L('На столі', 'On the desktop') : L('Додати', 'Add')));
        b.onclick = e => { e.stopPropagation(); if (on) removeKey(k); else addKey(k); buildSheet(); };
        grid.append(b);
      });
      sheet.append(grid);
    });
  }
  /* a free place: scan the screen for a spot of the widget's size that touches no visible widget, nearest to the top-left */
  function freeSpot(el) {
    const W = innerWidth, H = innerHeight, r = el.getBoundingClientRect(), w = r.width, h = r.height, M = Math.round(W * .018), TOP = 64;
    const busy = [];
    document.querySelectorAll('.moveable').forEach(o => {
      if (o === el || o.contains(el) || el.contains(o) || o.classList.contains('hidden-element')) return;
      const q = o.getBoundingClientRect(); if (q.width < 8 || q.height < 8) return;
      const cs = getComputedStyle(o); if (cs.display === 'none' || cs.visibility === 'hidden') return;
      busy.push(q);
    });
    if (window.ydPanel) busy.push(...ydPanel.rects());
    const hit = (x, y) => busy.some(q => x < q.right + GAP && x + w + GAP > q.left && y < q.bottom + GAP && y + h + GAP > q.top);
    const st = 16;
    for (let x = M; x + w <= W - M; x += st) for (let y = TOP; y + h <= H - M; y += st) if (!hit(x, y)) return [x, y];
    return null;
  }
  function addKey(k) {
    state.hidden[k] = false; try { save(); } catch (_) {}
    try { setOffsetStyle(k); } catch (_) {}
    const el = $(elementIds[k]);
    requestAnimationFrame(() => requestAnimationFrame(() => {
      if (el) {
        if (window.ydGrid) ydGrid.birth(k);
        const p = freeSpot(el);
        if (p) { const r = el.getBoundingClientRect(), o = state.offsets[k] || [0, 0]; try { setOffset(k, o[0] + (p[0] - r.left) / innerWidth * 100, o[1] + (p[1] - r.top) / innerHeight * 100); save(); } catch (_) {} }
        if (window.ydGrid) ydGrid.settle(k);
        try { el.animate([{opacity: 0, filter: 'blur(6px)'}, {opacity: 1, filter: 'blur(0)'}], {duration: 320, easing: 'ease-out'}); } catch (_) {}
      }
      try { if (typeof refreshChip === 'function') refreshChip(k); if (typeof positionChips === 'function') positionChips(); if (typeof selectMove === 'function') selectMove(k); } catch (_) {}
      paintAdd();
    }));
  }
  window.ydAddWidget = addKey;

  /* ---------- keep it painted ---------- */
  function onMode() { hideGuides(); if (moving()) { paintGrid(); paintAdd(); dress(); } else sheet.classList.remove('open'); }
  new MutationObserver(onMode).observe(document.body, {attributes: true, attributeFilter: ['class']});
  const pt = window.aiOnTranslate; window.aiOnTranslate = function () { const r = pt && pt.apply(this, arguments); layer.querySelectorAll('.chip-vis').forEach(v => delete v.dataset.m2); onMode(); return r; };
  paintGrid(); paintAdd();
})();
