/* grid3.js - Yamato 2.0: the BLOCK GRID (state.snap = 'block', the default). A block is 200 x 200, the gap is 14.
   - SIZES: 1x1, 2x1, 1x2, 2x2, 3x1, 3x2. Pulling the edge of a widget jumps from size to size (wresize.js asks ydGrid.fit); in the move mode every
     label has a size button with a small menu.
   - DRAGGING like on iOS / macOS: the place where the widget will land is shown, the neighbours move aside on a spring and come back when you leave.
     Nothing ever overlaps: the clock, the panel and locked widgets are walls. Alt = free placement.
   - STACK: held over a widget of the same size for half a second -> they become a smart stack (sq5.js).
   - The label "Yamato / Desktop" steps aside by itself: it never lies on a widget (CSS "translate", its own place is kept). */
(function () {
  'use strict';
  if (typeof state === 'undefined' || typeof computeShift !== 'function') return;
  const $ = id => document.getElementById(id), L = (u, e) => state.uiLang !== 'EN' ? u : e;
  const mk = (t, c, txt) => { const e = document.createElement(t); if (c) e.className = c; if (txt != null) e.textContent = txt; return e; };
  const U = 200, G = 14, P = U + G, SIZES = [[1, 1], [2, 1], [1, 2], [2, 2], [3, 1], [3, 2]];
  const WALLS = ['heroGroup', 'analog', 'custom1', 'custom2', 'custom3'], LOOSE = ['brand', 'bottomGrid'];
  const SPRING = 'linear(0,.009,.035 2.1%,.141 4.4%,.723 12.9%,.938 16.7%,1.017,1.077,1.121,1.149 24.3%,1.159,1.163,1.161,1.154 29.9%,1.129 32.8%,1.051 39.6%,1.017 43.1%,.991,.977 51%,.974 53.8%,.975 57.1%,.997 69.8%,1.003 76.9%,1.004 83.8%,1)';
  const scale = () => parseFloat(getComputedStyle(document.documentElement).getPropertyValue('--wgs')) || 1;
  const on = () => state.snap === 'block';
  const isBlock = k => !!k && !WALLS.includes(k) && !LOOSE.includes(k) && !!$(elementIds[k]);
  const px = (c, r) => [c * P - G, r * P - G];
  const fit = (w, h) => SIZES.map(s => ({s, d: Math.abs(px(s[0], s[1])[0] - w) + Math.abs(px(s[0], s[1])[1] - h)})).sort((a, b) => a.d - b.d)[0].s;

  /* ---------- rectangles (without the hover scale and running animations) ---------- */
  function visible(el) {
    if (!el || !el.offsetWidth || el.classList.contains('hidden-element') || el.classList.contains('stk-m') && !el.classList.contains('stk-host')) return false;
    const c = getComputedStyle(el); return c.display !== 'none' && c.visibility !== 'hidden';
  }
  function rect(el) {
    const r = el.getBoundingClientRect(); let w = r.width, h = r.height; const v = parseFloat(getComputedStyle(el).getPropertyValue('--sc')) || 1; w /= v; h /= v;
    const t = glide.has(el) ? live(el) : [0, 0];   // still gliding to its place: the place counts, not where it is now
    const x = r.left + (r.width - w) / 2 - t[0], y = r.top + (r.height - h) / 2 - t[1]; return {x, y, w, h};
  }
  const glide = new Map();   // element -> the animation of moveTo()
  const live = el => { const m = /(-?[\d.]+)px(?:\s+(-?[\d.]+)px)?/.exec(getComputedStyle(el).translate) || [0, 0, 0]; return [+m[1] || 0, +m[2] || 0]; };
  const hit = (a, b, g) => a.x < b.x + b.w + g && a.x + a.w + g > b.x && a.y < b.y + b.h + g && a.y + a.h + g > b.y;
  function walls(skip) {   // what never moves away
    const o = []; const add = el => { if (visible(el)) { const r = rect(el); if (r.w > 4 && r.h > 4) o.push(r); } };
    if (!state.hidden.heroGroup) ['clock', 'ndClock', 'date'].forEach(id => add($(id)));
    ['analog', 'custom1', 'custom2', 'custom3'].forEach(k => { if (k !== skip && !state.hidden[k]) { const e = $(elementIds[k]); if (k === 'analog' ? document.body.classList.contains('no-analog') : !e || !e.textContent.trim()) return; add(e); } });
    if (window.ydPanel) ydPanel.rects().forEach(p => o.push({x: p.left, y: p.top, w: p.width, h: p.height}));
    return o;
  }
  function field(W = innerWidth, H = innerHeight, s = scale()) {   // the lattice: half blocks, centred on the screen
    const st = P * s / 2, M = 20, n = Math.floor((W - 2 * M + G * s) / (P * s)), m = Math.floor((H - 2 * M + G * s) / (P * s));
    return {st, g: G * s, x0: Math.round((W - n * P * s + G * s) / 2), y0: Math.round((H - m * P * s + G * s) / 2), W, H};
  }
  function spots(F, w, h, fx, fy) {   // all places for a w x h widget, the nearest to (fx, fy) first
    const o = []; const a = Math.floor((8 - F.x0) / F.st), b = Math.floor((8 - F.y0) / F.st);
    for (let i = a; F.x0 + i * F.st + w <= F.W - 8; i++) for (let j = b; F.y0 + j * F.st + h <= F.H - 8; j++) {
      const x = Math.round(F.x0 + i * F.st), y = Math.round(F.y0 + j * F.st); if (x >= 8 && y >= 8) o.push({x, y, w, h, d: Math.hypot(x - fx, y - fy)});
    }
    return o.sort((p, q) => p.d - q.d);
  }
  const free = (F, w, h, fx, fy, busy) => spots(F, w, h, fx, fy).find(p => !busy.some(b => hit(p, b, F.g - 1)));

  /* ---------- the animated shift of a neighbour (over "translate", the saved place is not touched until the drop) ---------- */
  const shift = new Map();   // element -> {a: animation, x, y}
  function slide(el, x, y, ms) {
    const s = shift.get(el); if (s && s.x === x && s.y === y) return; if (!s && !x && !y) return;
    const c = getComputedStyle(el).translate, m = /(-?[\d.]+)px(?:\s+(-?[\d.]+)px)?/.exec(c) || [0, 0, 0];
    const a = el.animate([{translate: (m[1] || 0) + 'px ' + (m[2] || 0) + 'px'}, {translate: x + 'px ' + y + 'px'}], {duration: ms || 620, easing: SPRING, fill: 'forwards'});
    if (s) s.a.cancel(); shift.set(el, {a, x, y});
    if (!x && !y) a.onfinish = () => { const q = shift.get(el); if (q && q.a === a) { a.cancel(); shift.delete(el); } };
  }
  function moveTo(k, x, y, still) {   // the new place is saved, the widget glides to it
    const el = $(elementIds[k]), s = shift.get(el), r0 = rect(el), g = glide.get(el); if (s) { s.a.cancel(); shift.delete(el); }
    if (g) { const t = live(el); r0.x += t[0]; r0.y += t[1]; g.cancel(); glide.delete(el); }
    const r = rect(el), o = state.offsets[k] || [0, 0];
    setOffset(k, o[0] + (x - r.x) / innerWidth * 100, o[1] + (y - r.y) / innerHeight * 100);
    const dx = r0.x - x, dy = r0.y - y; if (still || Math.abs(dx) + Math.abs(dy) <= 1) return;
    const a = el.animate([{translate: dx + 'px ' + dy + 'px'}, {translate: '0px 0px'}], {duration: 560, easing: SPRING}); glide.set(el, a); a.onfinish = () => { if (glide.get(el) === a) glide.delete(el); };
  }

  /* where do the others go when "me" lies at D? null = there is no room */
  function plan(S, D) {
    const busy = S.walls.concat([D]), out = new Map(), push = [];
    S.others.forEach(o => { if (hit(o.r, D, S.F.g - 2)) push.push(o); else { busy.push(o.r); out.set(o, null); } });
    push.sort((a, b) => b.r.w * b.r.h - a.r.w * a.r.h);
    for (const o of push) { const p = free(S.F, o.r.w, o.r.h, o.r.x, o.r.y, busy); if (!p) return null; busy.push(p); out.set(o, p); }
    return out;
  }
  const others = k => editKeyList.filter(o => o !== k && isBlock(o) && visible($(elementIds[o])) && !(window.wzLocked && wzLocked(o))).map(o => ({k: o, el: $(elementIds[o]), r: rect($(elementIds[o]))}));
  const lockedWalls = k => editKeyList.filter(o => o !== k && isBlock(o) && window.wzLocked && wzLocked(o) && visible($(elementIds[o]))).map(o => rect($(elementIds[o])));

  /* ---------- dragging ---------- */
  const ghost = mk('div', 'gr3-ghost'); document.body.append(ghost);
  let S = null;
  function dragKey() {
    try { if (typeof dragging !== 'undefined' && dragging) return dragging; } catch (_) {}
    try { if (FM.d && FM.d.on) return FM.d; } catch (_) {}
    return null;
  }
  function begin(d, r) {
    const el = $(elementIds[d.key]); ghost.style.borderRadius = getComputedStyle(el).borderRadius;
    const same = rect(el); S = {d, k: d.key, el, F: field(), w: same.w, h: same.h, home: {x: r.left, y: r.top, w: same.w, h: same.h}, others: others(d.key), walls: walls(d.key).concat(lockedWalls(d.key)), sig: '', D: null, plan: null, over: null, merge: null, t: 0};
    el.classList.add('gr3-drag');
  }
  function over(x, y) {   // the centre of the widget is over the middle of another one of the same size -> a stack
    const cx = x + S.w / 2, cy = y + S.h / 2;
    return S.others.find(o => Math.abs(o.r.w - S.w) < 8 && Math.abs(o.r.h - S.h) < 8 && Math.abs(o.r.x + o.r.w / 2 - cx) < S.w * .24 && Math.abs(o.r.y + o.r.h / 2 - cy) < S.h * .24) || null;
  }
  function setMerge(o) { if (S.merge) S.merge.el.classList.remove('gr3-merge'); S.merge = o; if (o) o.el.classList.add('gr3-merge'); ghost.classList.toggle('on', !o && !!S.D); }
  function drag(x, y) {
    const o = over(x, y);
    if (o !== S.over) { clearTimeout(S.t); if (S.merge) setMerge(null); S.over = o; if (o) { const me = S; S.t = setTimeout(() => { if (S === me && S.over === o) setMerge(o); }, 550); } }
    if (o) { S.sig = ''; return; }   // wait: perhaps a stack
    let D = null, pl = null; const list = spots(S.F, S.w, S.h, x, y).filter(p => !S.walls.some(w => hit(p, w, S.F.g - 1)));
    if (!list.length) return;
    const sig = list[0].x + ',' + list[0].y; if (sig === S.sig) return; S.sig = sig;
    for (const p of list.slice(0, 12)) { pl = plan(S, p); if (pl) { D = p; break; } }
    if (!D) return;
    S.D = D; S.plan = pl; pl.forEach((p, q) => slide(q.el, p ? p.x - q.r.x : 0, p ? p.y - q.r.y : 0));
    ghost.style.cssText += ';left:' + D.x + 'px;top:' + D.y + 'px;width:' + D.w + 'px;height:' + D.h + 'px'; ghost.classList.add('on');
  }
  const prev = window.computeShift;
  window.computeShift = function (r, dx, dy, snap) {
    const d = snap === 'none' ? null : dragKey();
    if (!d || !on() || !isBlock(d.key) || (window.ydMods && ydMods.alt)) { if (S) cancel(); return prev.call(this, r, dx, dy, snap === 'block' ? 'free' : snap); }
    if (!S || S.d !== d) begin(d, r);
    dx = Math.min(Math.max(dx, -r.left), innerWidth - r.right); dy = Math.min(Math.max(dy, -r.top), innerHeight - r.bottom);
    drag(r.left + dx, r.top + dy);
    return {dx, dy, gv: false, gh: false};
  };
  function cancel() { const s = S; S = null; if (!s) return; clearTimeout(s.t); s.el.classList.remove('gr3-drag'); if (s.merge) s.merge.el.classList.remove('gr3-merge'); ghost.classList.remove('on'); s.others.forEach(o => slide(o.el, 0, 0)); }
  function drop() {
    const s = S; if (!s) return; S = null; clearTimeout(s.t);
    s.el.classList.remove('gr3-drag'); ghost.classList.remove('on');
    if (s.merge) { s.merge.el.classList.remove('gr3-merge'); s.others.forEach(o => slide(o.el, 0, 0)); moveTo(s.k, s.home.x, s.home.y, true); if (window.ydStack) ydStack.join(s.merge.k, s.k); }
    else {
      if (s.over && !s.plan) { s.D = null; }
      if (s.D) { s.plan.forEach((p, o) => { if (p) moveTo(o.k, p.x, p.y); else slide(o.el, 0, 0); }); moveTo(s.k, s.D.x, s.D.y); }
      else moveTo(s.k, s.home.x, s.home.y);
    }
    save(); later();
  }
  ['pointerup', 'pointercancel'].forEach(ev => addEventListener(ev, () => { if (S) setTimeout(drop, 0); }, true));
  addEventListener('blur', () => { if (S) setTimeout(drop, 0); });

  /* a widget that grew or appeared: the neighbours make room */
  function settle(k) {
    const el = $(elementIds[k]); if (!on() || !isBlock(k) || !visible(el)) return;
    const r = rect(el), s = {F: field(), others: others(k), walls: walls(k).concat(lockedWalls(k))};
    const list = spots(s.F, r.w, r.h, r.x, r.y).filter(p => !s.walls.some(w => hit(p, w, s.F.g - 1)));
    for (const p of list.slice(0, 60)) { const pl = plan(s, p); if (!pl) continue; pl.forEach((q, o) => { if (q) moveTo(o.k, q.x, q.y); }); moveTo(k, p.x, p.y); break; }
    save(); later();
  }
  /* the panel took another place (panel.js): the widgets under it step aside */
  function clear() {
    if (!on() || !window.ydPanel) return; const z = ydPanel.rects().map(p => ({x: p.left, y: p.top, w: p.width, h: p.height})), F = field(), all = others(''), bad = all.filter(o => z.some(p => hit(o.r, p, 2)));
    const busy = walls('').concat(lockedWalls(''), all.filter(o => !bad.includes(o)).map(o => o.r));
    bad.sort((a, b) => a.r.y - b.r.y || a.r.x - b.r.x).forEach(o => { const p = free(F, o.r.w, o.r.h, o.r.x, o.r.y, busy); if (p) { busy.push(p); moveTo(o.k, p.x, p.y); } else busy.push(o.r); });   // together, so a column stays a column
    if (bad.length) { save(); later(); }
  }
  function setSize(k, c, r) { const [w, h] = px(c, r); const g = window.ydStack && ydStack.group(k); (g || [k]).forEach(x => wzSetSize(x, w, h)); if (window.sqTick) sqTick(); requestAnimationFrame(() => { settle(k); if (typeof positionChips === 'function') positionChips(); }); }
  const sizeOf = k => { const e = $(elementIds[k]), s = scale(); return e && e.offsetWidth ? fit(e.offsetWidth / s, e.offsetHeight / s) : [1, 1]; };
  /* a widget that was just added gets a block size; the tall ones do not fit into one row. The squares are 1x1 already, a size chosen by hand stays */
  const TALL = ['mediaHub', 'musicw', 'weather', 'pct', 'aiPanel', 'wk1', 'wk2', 'wk3', 'wk4'];
  const born = k => $(elementIds[k]).classList.contains('sq-widget') ? fit(...wzDef(k)) : [2, TALL.includes(k) ? 2 : 1];
  function birth(k) { if (!on() || !isBlock(k) || state.wz.s[k] || $(elementIds[k]).classList.contains('sq-widget')) return; const p = px(...born(k)); wzSetSize(k, p[0], p[1]); }
  function split(k) { const g = ydStack.split(k); requestAnimationFrame(() => g.slice(1).forEach(settle)); }
  window.ydGrid = {field, free, born, moveTo, scale, visible: k => isBlock(k) && visible($(elementIds[k])), fit: (w, h) => { const s = fit(w, h); return px(s[0], s[1]); }, name: (w, h) => fit(w, h).join(' × '), settle, clear, birth, setSize, sizeOf, split, px, isBlock};

  /* ---------- the bar: Blocks | Magnets | Grid; the size button on the labels ---------- */
  const seg = document.querySelector('#moveBar .seg'), bb = mk('button', 'mini-btn'); bb.type = 'button'; bb.id = 'modeBlock';
  if (seg) seg.prepend(bb);
  const paint = () => { bb.textContent = L('Блоки', 'Blocks'); bb.title = L('Блочна сітка: сусіди розсуваються самі. Alt = вільно', 'Block grid: the neighbours move aside by themselves. Alt = free'); bb.classList.toggle('active', on()); if (on()) $('modeFree').classList.remove('active'); };
  bb.onclick = () => { setDragMode('block'); paint(); const z = document.querySelector('.mv2-size'); if (z) z.hidden = true; };
  ['modeFree', 'modeGrid'].forEach(id => $(id).addEventListener('click', () => setTimeout(paint, 0)));
  const layer = $('moveLayer'), pop = mk('div', 'gr3-pop'); document.body.append(pop);
  function menu(k, b) {
    pop.textContent = ''; const cur = sizeOf(k).join();
    SIZES.forEach(s => { const o = mk('button', s.join() === cur ? 'on' : ''); o.type = 'button'; const i = mk('i'); i.style.cssText = 'width:' + s[0] * 10 + 'px;height:' + s[1] * 10 + 'px'; o.append(i, mk('span', '', s.join('×'))); o.onclick = e => { e.stopPropagation(); pop.classList.remove('on'); setSize(k, s[0], s[1]); }; pop.append(o); });
    const r = b.getBoundingClientRect(); pop.classList.add('on'); pop.style.left = Math.min(innerWidth - pop.offsetWidth - 8, Math.max(8, r.left)) + 'px'; pop.style.top = (r.bottom + 8 + pop.offsetHeight > innerHeight ? r.top - pop.offsetHeight - 8 : r.bottom + 8) + 'px';
  }
  document.addEventListener('pointerdown', e => { if (!e.target.closest('.gr3-pop')) pop.classList.remove('on'); }, true);
  function dress() {
    paint();
    layer.querySelectorAll('.move-chip').forEach(c => {
      const k = c.dataset.key; if (!isBlock(k) || c.querySelector('.chip-size')) return;
      const b = mk('button', 'chip-btn chip-size', '▦'); b.type = 'button'; b.title = L('Розмір', 'Size'); b.setAttribute('aria-label', b.title);
      b.onclick = e => { e.stopPropagation(); menu(k, b); }; const v = c.querySelector('.chip-vis'); if (v) v.before(b); else c.append(b);
      if (window.ydStack && ydStack.group(k)) { const x = mk('button', 'chip-btn chip-split', '⧉'); x.type = 'button'; x.title = L('Розділити стек', 'Split the stack'); x.setAttribute('aria-label', x.title); x.onclick = e => { e.stopPropagation(); split(k); if (typeof buildChips === 'function') buildChips(); }; b.after(x); }
    });
  }
  if (layer) new MutationObserver(dress).observe(layer, {childList: true});
  const tr = window.aiOnTranslate; window.aiOnTranslate = function () { const r = tr && tr.apply(this, arguments); paint(); return r; };
  paint();

  /* ---------- the label never lies on a widget ---------- */
  let bt = 0, bsig = '';
  function brand() {
    bt = 0; const el = $('brandText'); if (!el || S || document.hidden) return;
    if (state.hidden.brand || !el.offsetWidth) { bsig = ''; return; }
    const busy = walls('').concat(editKeyList.filter(k => isBlock(k) && visible($(elementIds[k]))).map(k => rect($(elementIds[k]))));
    const c = getComputedStyle(el).translate, m = /(-?[\d.]+)px(?:\s+(-?[\d.]+)px)?/.exec(c) || [0, 0, 0], r = rect(el), b = {x: r.x - (+m[1] || 0), y: r.y - (+m[2] || 0), w: r.w, h: r.h};
    const sig = [b.x | 0, b.y | 0, b.w | 0, innerWidth, innerHeight].concat(busy.map(o => [o.x | 0, o.y | 0, o.w | 0, o.h | 0].join())).join('|'); if (sig === bsig) return; bsig = sig;
    let best = [0, 0]; const bad = (x, y) => x < 8 || y < 8 || x + b.w > innerWidth - 8 || y + b.h > innerHeight - 8 || busy.some(o => hit({x, y, w: b.w, h: b.h}, o, 10));
    if (bad(b.x, b.y)) {
      let d = 1e9; for (let y = 10; y < innerHeight - b.h; y += 8) for (let x = 10; x < innerWidth - b.w; x += 12) { const q = Math.hypot((x - b.x) * 1.4, y - b.y); if (q < d && !bad(x, y)) { d = q; best = [x - b.x, y - b.y]; } }
      const cx = innerWidth / 2 - b.w / 2; if (d < 1e9 && Math.abs(b.x - cx) < 60 && !bad(b.x, b.y + best[1])) best[0] = 0;   // a centred label stays centred when it can
    }
    const v = best[0] || best[1] ? Math.round(best[0]) + 'px ' + Math.round(best[1]) + 'px' : ''; if (el.style.translate !== v) el.style.translate = v;
  }
  function later() { if (!bt) bt = setTimeout(brand, 700); }
  setInterval(brand, 2000); later(); addEventListener('resize', later);
})();