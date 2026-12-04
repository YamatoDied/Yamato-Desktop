/* wiz2.js - Yamato 2.0: the NEW first-run wizard (replaces the consent screen + the 7-step quick start of qs.js on the first run and on "Run again").
   Light and quick: 5 short steps, nothing reloads, every choice shows on the desktop at once.
     0 Hello      - what the program is, 3 short promises, the network details one click away, language. "Start" = the consent (state.consentSeen).
     1 Look       - a bottom sheet over the live desktop: the ready desktops, applied live.
     2 Widgets    - the same sheet: the widget style and which widgets are on the desktop.
     3 Layout     - the READY LAYOUTS drawn with exactly these widgets.
     4 Done       - an optional name for the desktop label, 24 / 12 h, done.
   Why the old one lagged: a full-screen backdrop blur over a running GPU wallpaper (every frame), and a page reload to place the widgets.
   Here: no full-screen blur, no reload: widgets are measured and moved in place (the same moving code as the move mode: setOffset).
   The layouts are also offered later on HOME ("Ready layouts"): window.ydLayouts. */
(function () {
  'use strict';
  if (typeof state === 'undefined' || typeof HOST === 'undefined' || EXTRA) return;
  const $ = id => document.getElementById(id), UA = () => state.uiLang !== 'EN', L = (u, e) => UA() ? u : e;
  const esc = v => String(v).replace(/[&<>"]/g, c => ({'&': '&amp;', '<': '&lt;', '>': '&gt;', '"': '&quot;'}[c]));
  const mk = (t, c, x) => { const e = document.createElement(t); if (c) e.className = c; if (x != null) e.textContent = x; return e; };
  const SQK = ['face', 'cal', 'rings', 'wxsq', 'nowp', 'batr', 'act', 'rem'];
  const STD = ['nowp', 'rings', 'cal', 'batr'];   // the standard set. No weather: it goes online, so it waits in the catalogue
  /* what the wizard offers: key, name, icon (sq2.js has the icons of the square ones) */
  const POOL = [['nowp', 'Плеєр', 'Player'], ['rings', 'Комп’ютер', 'Computer'], ['cal', 'Календар', 'Calendar'], ['batr', 'Батареї', 'Batteries'], ['act', 'Активність', 'Activity'], ['rem', 'Нагадування', 'Reminders'], ['face', 'Циферблат', 'Clock face'],
    ['timer', 'Таймер', 'Timer', '<circle cx="12" cy="13.5" r="7.5"/><path d="M12 9.5v4l2.5 1.5M9.5 3h5"/>'], ['daily', 'Задачі дня', 'Daily tasks', '<rect x="4" y="4" width="16" height="16" rx="4"/><path d="M8.5 12l2.5 2.5 4.5-5"/>'],
    ['notesPanel', 'Нотатки', 'Notes', '<path d="M6 3.5h8l4 4v13H6zM9 11h6M9 15h6"/>'], ['calc', 'Калькулятор', 'Calculator', '<rect x="5" y="3" width="14" height="18" rx="3"/><path d="M8.5 7h7M9 12h.01M12 12h.01M15 12h.01M9 16h.01M12 16h.01M15 16h.01"/>'], ['wxsq', 'Погода', 'Weather']];
  const WKEYS = POOL.map(p => p[0]).concat(['musicw', 'progressPanel', 'sysPanel', 'mediaPanel', 'pct', 'chaos', 'weather', 'mediaHub', 'aiPanel', 'wk1', 'wk2', 'wk3', 'wk4']);

  /* ================= READY LAYOUTS =================
     A layout says only WHERE things stand; the widgets are the ones the user picked. They are put together from blocks of the grid (grid3.js) into a full
     rectangle: wide ones alone in a row, small ones in pairs, and a widget grows when a column would end with a hole. */
  const size = k => k === 'nowp' || k === 'rings' ? [2, 1] : k === 'calc' ? [2, 2] : ydGrid.born(k);
  function bricks(keys) {   // rows two blocks wide: {h, it: [[key, x, w]]}
    const out = []; let one = null;
    keys.forEach(k => { const z = size(k); if (z[0] > 1) out.push({h: z[1], it: [[k, 0, 2]]}); else if (one) { one.it.push([k, 1, 1]); one = null; } else out.push(one = {h: 1, it: [[k, 0, 1]]}); });
    if (one) one.it[0][2] = 2;
    return out;
  }
  const high = c => c.reduce((n, b) => n + b.h, 0);
  function pack(keys, m, h0) {   // columns of at most m rows; the first column is the short one, so its first widget becomes the big one
    const bs = bricks(keys), n = Math.ceil(high(bs) / m), T = Math.ceil(high(bs) / n), cols = [[]]; if (!bs.length || bs.some(b => b.h > m)) return null;
    bs.slice().reverse().forEach(b => { if (cols[0].length && high(cols[0]) + b.h > T) cols.unshift([]); cols[0].unshift(b); });
    const H = Math.max(h0 || 0, ...cols.map(high)), it = [];
    cols.forEach((c, i) => {
      for (let b; high(c) < H && (b = c.find(x => x.h === 1));) b.h = 2;
      let y = 0; c.forEach(b => { b.it.forEach(([k, x, w]) => it.push({k, c: w, r: b.h, x: i * 2 + x, y})); y += b.h; });
    });
    return {w: cols.length * 2, h: H, it};
  }
  /* C = the screen: {W, H, s: scale of the widgets, F: the lattice, busy: rectangles that are taken, clk: [w, h] of the clock, out: the result} */
  function region(C, keys, ms, want, h0) {   // the widgets as one rectangle near want(w, h); ms = the numbers of rows to try, the best first
    if (!keys.length) return 0; let best = null;
    ms.forEach((m, i) => {
      const R = pack(keys, m, h0); if (!R) return; const w = (R.w * 214 - 14) * C.s, h = (R.h * 214 - 14) * C.s, p = ydGrid.free(C.F, w, h, ...want(w, h), C.busy); if (!p) return;
      const q = p.d + i * C.H * .15; if (!best || q < best.q) best = {q, p, R};
    });
    if (best) best.R.it.forEach(o => C.out.push(Object.assign(o, {x: best.p.x + o.x * 214 * C.s, y: best.p.y + o.y * 214 * C.s, w: (o.c * 214 - 14) * C.s, h: (o.r * 214 - 14) * C.s})));
    else keys.forEach(k => {   // a small screen: each one for itself, what has no place stays off
      const z = size(k), p = [z, [1, 1]].slice(0, SQK.includes(k) ? 2 : 1).map(q => ({q, f: ydGrid.free(C.F, (q[0] * 214 - 14) * C.s, (q[1] * 214 - 14) * C.s, ...want(C.W * .2, C.H * .2), C.busy.concat(C.out))})).find(q => q.f);
      if (p) C.out.push({k, c: p.q[0], r: p.q[1], x: p.f.x, y: p.f.y, w: p.f.w, h: p.f.h});
    });
    C.busy = C.busy.concat(C.out); return best ? best.R.h : 0;
  }
  function clock(C, cx, cy) { let x = cx - C.clk[0] / 2, y = cy - C.clk[1] / 2; if (C.safe) [x, y] = C.safe(x, y, C.clk[0], C.clk[1]); C.at = {x, y, w: C.clk[0], h: C.clk[1]}; C.busy.push(C.at); return C.at; }
  const LAYOUTS = [
    {id: 'lock', n: ['Під годинником', 'Under the clock'], d: ['Великий час угорі, віджети рядом під ним', 'Big time on top, the widgets in a row below'], cs: 110,
      make: (C, K) => { const c = clock(C, C.W / 2, C.H * .25); region(C, K, [1, 2, 3], w => [(C.W - w) / 2, c.y + c.h + C.H * .07]); }},
    {id: 'mosaic', n: ['Мозаїка', 'Mosaic'], d: ['Один великий віджет і менші навколо', 'One big widget and smaller ones around it'], cs: 100,
      make: (C, K) => { const c = clock(C, C.W / 2, C.H * .2); region(C, K, [2, 3], w => [(C.W - w) / 2, c.y + c.h + C.H * .06]); }},
    {id: 'focus', n: ['Фокус', 'Focus'], d: ['Годинник ліворуч, віджети праворуч', 'The clock on the left, the widgets on the right'], cs: 100,
      make: (C, K) => { clock(C, C.W * .32, C.H * .46); region(C, K, [3, 2], (w, h) => [C.W * .74 - w / 2, C.H * .47 - h / 2]); }},
    {id: 'side', n: ['Збоку', 'Side'], d: ['Віджети ліворуч, годинник праворуч', 'The widgets on the left, the clock on the right'], cs: 105,
      make: (C, K) => { clock(C, C.W * .68, C.H * .46); region(C, K, [3, 2, 4], (w, h) => [C.W * .05, C.H * .47 - h / 2]); }},
    {id: 'flank', n: ['З двох боків', 'Both sides'], d: ['Годинник по центру, віджети обабіч', 'The clock in the middle, widgets on both sides'], cs: 100,
      make: (C, K) => {
        const b = bricks(K).map(x => x.it.map(i => i[0])), n = Math.ceil(b.length / 2), y = h => C.H * .47 - h / 2; clock(C, C.W / 2, C.H * .46);
        const h = region(C, b.slice(0, n).flat(), [3, 2, 4], (w, h) => [C.W * .04, y(h)]); region(C, b.slice(n).flat(), [3, 2, 4], (w, h) => [C.W * .96 - w, y(h)], h);
      }},
    {id: 'bottom', n: ['Знизу', 'Bottom'], d: ['Годинник угорі ліворуч, віджети рядом унизу', 'The clock top-left, a row of widgets at the bottom'], cs: 90,
      make: (C, K) => { clock(C, C.W * .06 + C.clk[0] / 2, C.H * .12 + C.clk[1] / 2); region(C, K, [1, 2], (w, h) => [(C.W - w) / 2, C.H * .96 - h]); }},
    {id: 'calm', n: ['Тиша', 'Calm'], d: ['Лише час посередині — і шпалера', 'Only the time in the middle — and the wallpaper'], cs: 120, only: [],
      make: C => { clock(C, C.W / 2, C.H * .44); }},
    {id: 'classic', n: ['Класика', 'Classic'], d: ['Годинник, нотатки, плеєр, прогрес і комп’ютер', 'The clock, notes, player, progress and computer'], cs: 100, only: ['notesPanel', 'nowp', 'progressPanel', 'rings'],
      make: (C, K) => { const c = clock(C, C.W / 2, C.H * .22); region(C, K, [2, 3], w => [(C.W - w) / 2, c.y + c.h + C.H * .06]); }}
  ];

  /* the thumbnail: the layout drawn at 1920 x 1080 into a small 16:9 picture */
  function thumb(P, keys) {
    const W = 1920, H = 1080, k = (P.cs || 100) / 100, C = {W, H, s: 1, F: ydGrid.field(W, H, 1), busy: [], out: [], clk: [496 * k, 182 * k]}, box = mk('span', 'wz-th');
    P.make(C, P.only || keys || STD);
    const put = (c, r, txt) => { const e = mk('i', c); e.style.cssText = 'left:' + (r.x / W * 100).toFixed(2) + '%;top:' + (r.y / H * 100).toFixed(2) + '%;width:' + (r.w / W * 100).toFixed(2) + '%;height:' + (r.h / H * 100).toFixed(2) + '%'; if (txt) e.append(mk('b', '', txt)); box.append(e); };
    put('wz-t-clk', C.at, '12:30'); C.out.forEach(r => put('wz-t-sq', r)); return box;
  }

  /* applying a layout on the real desktop: everything is measured and moved in one go, the widgets glide to their new places */
  const safe = f => { try { f(); } catch (_) {} };
  function el(k) { return typeof elementIds !== 'undefined' ? $(elementIds[k]) : null; }
  function moveTo(k, x, y) {
    const e = el(k); if (!e) return; const r = e.getBoundingClientRect(); if (!r.width && !r.height) return;
    const o = state.offsets[k] || [0, 0];
    state.offsets[k] = [Math.round((o[0] + (x - r.left) / innerWidth * 100) * 1000) / 1000, Math.round((o[1] + (y - r.top) / innerHeight * 100) * 1000) / 1000];
    safe(() => setOffsetStyle(k));
  }
  const current = () => WKEYS.filter(k => !state.hidden[k] && ydGrid.visible(k));
  let last = STD;   // the widgets before "Calm" hid them
  const shownNow = () => { const k = current(); return k.length ? k : last; };
  /* keys = the widgets to show; without them the ones that are on the desktop now are only arranged. Returns the keys that found a place */
  function applyLayout(id, done, keys) {
    const P = LAYOUTS.find(x => x.id === id); if (!P) return [];
    const was = current(), locked = keys ? [] : was.filter(k => window.wzLocked && wzLocked(k)), group = k => (window.ydStack && ydStack.group(k)) || [k];
    if (!keys) { keys = was.filter(k => !locked.includes(k)); if (keys.length) last = keys; else if (!locked.length) keys = last; }
    else if (state.sq && state.sq.stk) state.sq.stk.g = [];
    const dial = !!state.hidden.heroGroup && !!(state.clk && state.clk.aon), ck = dial ? 'analog' : 'heroGroup';   // a desktop with only the round clock keeps it
    if (P.only) keys = P.only;
    const on = new Set(keys.concat(locked).flatMap(group));
    WKEYS.forEach(k => { state.hidden[k] = !on.has(k); });
    if (!dial) { state.hidden.heroGroup = false; state.hidden.analog = true; state.clk = Object.assign({}, state.clk, {aon: 0, don: 1, dateon: 1, cs: P.cs || 100, apx: 0}); }
    if (state.sq) state.sq.v2 = 1;   // sq2.js must not put its own first set on top of the layout
    state.offsets.bottomGrid = defaultOffsets.bottomGrid.slice();
    safe(() => applyVisual()); safe(() => window.ckApply && ckApply()); safe(() => applyOffsets());
    const still = k => { const e = el(k); if (e) e.getAnimations().forEach(a => safe(() => a.finish())); };   // exact rectangles: nothing may be on its way
    const rects = () => (window.ydPanel ? ydPanel.rects() : []).map(p => ({x: p.left, y: p.top, w: p.width, h: p.height}));
    still(ck); const cr = el(ck).getBoundingClientRect(), s = ydGrid.scale();
    const C = {W: innerWidth, H: innerHeight, s, F: ydGrid.field(), out: [], clk: [cr.width, cr.height], busy: rects().concat(locked.map(k => { const r = el(k).getBoundingClientRect(); return {x: r.left, y: r.top, w: r.width, h: r.height}; })),
      safe: (x, y, w, h) => { const M = Math.round(innerWidth * .02); x = Math.max(M, Math.min(innerWidth - M - w, x)); y = Math.max(M, Math.min(innerHeight - M - h, y)); return window.ydPanel ? ydPanel.free(x, y, w, h, 16) : [x, y]; }};
    P.make(C, keys);
    const got = C.out.map(o => o.k), lost = keys.filter(k => !got.includes(k));
    lost.forEach(k => { state.hidden[k] = true; safe(() => setOffsetStyle(k)); });
    C.out.forEach(o => { const p = ydGrid.px(o.c, o.r); group(o.k).forEach(k => safe(() => wzSetSize(k, p[0], p[1]))); });
    safe(() => window.sqTick && sqTick());
    ydGrid.moveTo(ck, C.at.x, C.at.y);
    C.out.forEach((o, i) => {
      still(o.k); const isNew = !was.includes(o.k); ydGrid.moveTo(o.k, o.x, o.y, isNew);
      if (isNew) el(o.k).animate([{opacity: 0, translate: '0 18px'}, {opacity: 1, translate: '0 0'}], {duration: 420, delay: i * 45, easing: 'cubic-bezier(.2,.9,.25,1)', fill: 'backwards'});
    });
    state.wzLayout = id; safe(() => save());
    const me = ++turn;
    requestAnimationFrame(() => requestAnimationFrame(() => { if (me !== turn) return; placeBrand(C.at); safe(() => save()); if (done) done(); }));
    return got;
  }
  let turn = 0;
  /* the label (nick / Desktop) centred above the clock, or hidden when there is no name */
  let spot = null;   // where the clock goes (it may still be gliding there)
  function placeBrand(at) {
    if (at) spot = at; const b = el('brand'); if (!b || state.hidden.brand) return;
    const c = el(state.hidden.heroGroup ? 'analog' : 'heroGroup'); if (!c) return;
    const q = c.getBoundingClientRect(), r = spot || {x: q.left, y: q.top, w: q.width}, s = b.getBoundingClientRect(); if (!r.w || !s.width) return;
    b.style.translate = ''; moveTo('brand', r.x + r.w / 2 - s.width / 2, Math.max(14, r.y - s.height - 22));
  }
  window.ydLayouts = {list: LAYOUTS, apply: applyLayout, thumb};

  /* ================= STYLE PACKS =================
     One click = a whole desktop: wallpaper + widget style + clock design + layout. Every pack has its own layout, so they differ by more than a few pixels. */
  const PACKS = [
    {id: 'iphone', n: ['iPhone', 'iPhone'], d: ['Як екран блокування', 'Like the lock screen'], sc: 'g2glass', ys: 1, lay: 'lock', ds: 28, w: STD},
    {id: 'pixel', n: ['Pixel', 'Pixel'], d: ['Android, м’які кольори', 'Android, soft colours'], sc: 'g2waves', ys: 2, lay: 'focus', ds: 29, w: ['nowp', 'cal', 'batr', 'rings']},
    {id: 'mac', n: ['macOS', 'macOS'], d: ['Чисто й спокійно', 'Clean and calm'], sc: 'g2dune', ys: 1, lay: 'calm', ds: 30, w: STD},
    {id: 'win', n: ['Windows 11', 'Windows 11'], d: ['Скло, віджети внизу', 'Glass, widgets at the bottom'], sc: 'g2aurora', ys: 4, lay: 'bottom', ds: 27, w: ['rings', 'cal', 'batr', 'nowp']},
    {id: 'nothing', n: ['Nothing', 'Nothing'], d: ['Крапковий годинник, віджети ліворуч', 'A dot-matrix clock, widgets on the left'], sc: 'g2silk', ys: 3, lay: 'side', ds: -1, tune: {br: 50, sat: 60}, w: ['face', 'batr', 'rings', 'nowp']},
    {id: 'work', n: ['Робочий', 'Workspace'], d: ['Нагадування, таймер і календар', 'Reminders, a timer and a calendar'], sc: 'g2bokeh', ys: 4, lay: 'focus', ds: -1, w: ['timer', 'cal', 'rem', 'nowp']},
    {id: 'kde', n: ['KDE Plasma', 'KDE Plasma'], d: ['Мозаїка з великим плеєром', 'A mosaic with a big player'], sc: 'g2nebula', ys: 4, lay: 'mosaic', ds: 32, w: STD},
    {id: 'gnome', n: ['GNOME', 'GNOME'], d: ['Океан, віджети з двох боків', 'The ocean, widgets on both sides'], sc: 'g2ocean', ys: 0, lay: 'flank', ds: 31, w: STD}
  ];

  /* ONE snapshot of everything a pack touches: "Put it back" returns the whole desktop (wallpaper, styles, clock, panel, widgets) */
  const clone = o => JSON.parse(JSON.stringify(o == null ? null : o));
  function snap() {
    return {sc: state.scene | 0, ys: state.ys | 0, gt: clone(state.gt), o: clone(state.offsets), h: clone(state.hidden), clk: clone(state.clk), wz: clone((state.wz && state.wz.s) || {}), stk: clone(state.sq && state.sq.stk), l: state.wzLayout || '', pk: state.wzPack || '',
      pn: clone(state.pn), music: clone(state.music), v2: state.sq ? state.sq.v2 : 0};
  }
  function restore(u) {
    const cur = state.scene | 0;
    if (cur !== u.sc && typeof ydScSet === 'function') safe(() => ydScSet(u.sc ? u.sc - 1 : cur - 1));   // ydScSet on the scene that is on switches it off
    state.ys = u.ys; state.gt = u.gt; state.offsets = u.o; state.hidden = u.h; state.clk = u.clk; state.wzLayout = u.l; state.wzPack = u.pk; state.pn = u.pn; state.music = u.music;
    if (state.wz) state.wz.s = u.wz; if (state.sq) { if (u.stk) state.sq.stk = u.stk; state.sq.v2 = u.v2; }
    safe(() => { if (window.wzApply) wzApply(); applyVisual(); if (window.ckApply) ckApply(); applyOffsets(); Object.keys(elementIds).forEach(k => setOffsetStyle(k)); if (window.sqTick) sqTick(); if (window.ydPanel) ydPanel.apply(); save(); });
  }
  let undo = null;
  const dirty = () => { document.querySelectorAll('.wz-undo').forEach(b => { b.disabled = !undo; }); };
  const mark = () => { if (!undo) { undo = snap(); dirty(); } };
  function runPack(p, keys) {
    const LK = window.ydLooks; if (!LK) return; mark();
    safe(() => LK.apply([p.sc, p.ys]));
    state.clk = Object.assign({}, state.clk, {ds: p.ds != null ? p.ds : -1, ast: p.ast != null ? p.ast : -1}); state.hidden.heroGroup = false;
    state.music = Object.assign({}, state.music, {bars: false});
    if (p.tune) { state.gt = state.gt || {f: 1, s: {}}; state.gt.s = state.gt.s || {}; state.gt.s[p.sc] = Object.assign({}, state.gt.s[p.sc], p.tune); safe(() => save()); }   // e.g. a darker, quieter wallpaper so the clock does not melt into it
    last = keys || p.w; applyLayout(p.lay, null, last);
  }
  window.ydPacks = {list: PACKS, run: runPack};
  /* ================= THE WIZARD ================= */
  const TX = {
    hello: ['Вітаю в Yamato Desktop', 'Welcome to Yamato Desktop'],
    helloS: ['Живий робочий стіл за хвилину: обери вигляд і розкладку — решта підлаштується.', 'A living desktop in a minute: pick a look and a layout, the rest follows.'],
    b1: ['Живі шпалери й віджети під іконками', 'Living wallpapers and widgets under your icons'],
    b2: ['Налаштування лишаються на цьому ПК', 'Settings stay on this PC'],
    b3: ['Без збору даних — в інтернет лише те, що ти сам увімкнеш', 'No data collection — only what you turn on goes online'],
    more: ['Детальніше про мережу', 'Network details'],
    start: ['Почати', 'Start'],
    lookT: ['Обери стиль', 'Pick a style'], lookS: ['Шпалери, віджети, годинник і розкладка — одразу на столі', 'Wallpaper, widgets, clock and layout show on the desktop at once'],
    wgT: ['Обери віджети', 'Pick your widgets'], wgS: ['Натисни, щоб додати чи прибрати. Стіл перебудується сам', 'Click to add or remove. The desktop rearranges by itself'], sty: ['Стиль', 'Style'],
    layT: ['Як їх розташувати?', 'How should they stand?'], layS: ['Твої віджети в різних композиціях. Потім усе можна посунути', 'Your widgets in different compositions. Everything can be moved later'],
    full: ['На екрані більше немає місця', 'There is no more room on the screen'],
    doneT: ['Майже все', 'Almost done'], doneS: ['Підпиши свій стіл, якщо хочеш', 'Sign your desktop if you like'],
    nick: ['Твоє ім’я або нік (не обов’язково)', 'Your name or nick (optional)'], h24: ['24 години', '24-hour'], h12: ['12 годин', '12-hour'],
    next: ['Далі', 'Next'], back: ['Назад', 'Back'], skip: ['Пропустити', 'Skip'], finish: ['Готово', 'Done'], peek: ['Подивитись стіл', 'Peek at the desktop'],
    keep: ['Залишити як є', 'Keep as is'], tip: ['Усе це є в Налаштуваннях → Головна', 'All of this is in Settings → Home'],
    ok: ['Готово! Посунути віджети — кнопка «Редагувати стіл» на панелі', 'Done! Move widgets with the Edit button on the panel']
  };
  const t = k => TX[k][UA() ? 0 : 1];
  let root = null, W = null, cleanup = [];

  function open(rerun) {
    if (root) return;
    document.querySelectorAll('#ydConsent,#ydQs').forEach(x => x.remove());
    W = {step: rerun ? 1 : 0, rerun: !!rerun, look: -1, lay: state.wzLayout || '', keys: rerun ? current() : STD.slice(), own: false, nick: nickNow(), h12: !!(state.clk && state.clk.h12)};
    root = mk('div', 'wz-root'); root.id = 'ydWiz';
    document.body.append(root);
    document.body.classList.add('wz-on');
    safe(() => window.ydPf && ydPf.hold && ydPf.hold(true));   // lighter wallpaper while the wizard is open
    render();
  }
  function close() { if (!root) return; safe(() => window.ydPf && ydPf.hold && ydPf.hold(false)); cleanup.forEach(f => f()); cleanup = []; root.classList.add('wz-out'); const r = root; root = null; document.body.classList.remove('wz-on', 'wz-peeking'); setTimeout(() => r.remove(), 260); }
  function nickNow() { const m = /^(.*?)\s*\/\s*desktop\s*$/i.exec((state.texts && state.texts.brand) || ''); return m && m[1] && m[1].toLowerCase() !== 'yamato' ? m[1] : ''; }
  const dots = () => '<div class="wz-dots">' + [1, 2, 3, 4].map(i => '<i class="' + (W.step >= i ? 'on' : '') + '"></i>').join('') + '</div>';
  const lang = () => '<div class="wz-lang"><button type="button" data-lang="UA" class="' + (UA() ? 'on' : '') + '">UA</button><button type="button" data-lang="EN" class="' + (UA() ? '' : 'on') + '">EN</button></div>';

  function render() {
    if (!root) return;
    cleanup.forEach(f => f()); cleanup = [];
    const s = W.step;
    root.className = 'wz-root ' + (s > 0 && s < 4 ? 'wz-sheet' : 'wz-center') + ' wz-s' + s;
    let h = '';
    if (s === 0) {
      h = '<div class="wz-card wz-hello"><div class="wz-top"><span class="wz-logo"></span>' + lang() + '</div>' +
        '<h1>' + t('hello') + '</h1><p class="wz-sub">' + t('helloS') + '</p>' +
        '<ul class="wz-pts"><li class="p1">' + t('b1') + '</li><li class="p2">' + t('b2') + '</li><li class="p3">' + t('b3') + '</li></ul>' +
        '<details class="wz-more"><summary>' + t('more') + '</summary><div class="wz-legal"></div></details>' +
        '<button type="button" class="wz-main" data-go="next">' + t('start') + '</button></div>';
    } else if (s < 4) {
      h = '<div class="wz-card wz-panel"><div class="wz-head">' + dots() + '<div class="wz-ht"><b>' + t(['', 'lookT', 'wgT', 'layT'][s]) + '</b><span>' + t(['', 'lookS', 'wgS', 'layS'][s]) + '</span></div>' +
        '<button type="button" class="wz-peek" data-go="peek" title="' + t('peek') + '" aria-label="' + t('peek') + '"></button></div>' + (s === 2 ? '<div class="wz-seg wz-sty"></div><div class="wz-wgs"></div>' : '<div class="wz-strip"></div>') +
        '<div class="wz-foot">' + (s > 1 || !W.rerun ? '<button type="button" class="wz-ghost" data-go="back">' + t('back') + '</button>' : '<span></span>') +
        '<span class="wz-sp"></span><button type="button" class="wz-link" data-go="skip">' + t('skip') + '</button><button type="button" class="wz-main" data-go="next">' + t('next') + '</button></div></div>';
    } else {
      h = '<div class="wz-card wz-done">' + dots() + '<h1>' + t('doneT') + '</h1><p class="wz-sub">' + t('doneS') + '</p>' +
        '<input class="wz-nick" maxlength="24" autocomplete="off" spellcheck="false" placeholder="' + t('nick') + '" value="' + esc(W.nick) + '">' +
        '<div class="wz-prev"><span></span></div>' +
        '<div class="wz-seg"><button type="button" data-h="0" class="' + (W.h12 ? '' : 'on') + '">' + t('h24') + '</button><button type="button" data-h="1" class="' + (W.h12 ? 'on' : '') + '">' + t('h12') + '</button></div>' +
        '<div class="wz-foot"><button type="button" class="wz-ghost" data-go="back">' + t('back') + '</button><span class="wz-sp"></span><button type="button" class="wz-main" data-go="finish">' + t('finish') + '</button></div>' +
        '<p class="wz-tip">' + t('tip') + '</p></div>';
    }
    root.innerHTML = h;
    if (s === 0) { const lg = root.querySelector('.wz-legal'); const src = window.ydConsentText ? ydConsentText() : null; if (lg && src) src.forEach(p => lg.append(mk('p', '', p))); }
    if (s === 1) fillLooks();
    if (s === 2) fillWidgets();
    if (s === 3) fillLayouts();
    if (s === 4) { const i = root.querySelector('.wz-nick'), pv = root.querySelector('.wz-prev span'), up = () => { pv.textContent = (W.nick.trim() || 'Yamato') + ' / Desktop'; }; up(); i.oninput = () => { W.nick = i.value; up(); }; setTimeout(() => { try { i.focus({preventScroll: true}); } catch (_) {} }, 80); i.onkeydown = e => { if (e.key === 'Enter') finish(); }; }
    wire();
  }
  function fillLooks() {
    const strip = root.querySelector('.wz-strip'), LK = window.ydLooks, SL = window.ydSceneList || []; if (!LK) return;
    const keep = mk('button', 'wz-tile wz-keep' + (W.look === -1 ? ' on' : '')); keep.type = 'button';
    keep.append(mk('span', 'wz-pv'), mk('b', '', t('keep'))); keep.onclick = () => { W.look = -1; sel(); }; if (W.rerun) strip.append(keep);
    PACKS.forEach((p, k) => {
      const i = LK.sceneIdx(p.sc); if (i < 0) return;
      const b = mk('button', 'wz-tile' + (W.look === k ? ' on' : '')); b.type = 'button'; b.dataset.k = k;
      const pv = mk('span', 'wz-pv'); pv.style.background = SL[i][3];
      const lay = LAYOUTS.find(x => x.id === p.lay); if (lay) pv.append(thumb(lay, p.w));
      b.append(pv, mk('b', '', L(p.n[0], p.n[1])), mk('small', '', L(p.d[0], p.d[1])));
      b.onclick = () => { W.look = k; W.lay = p.lay; if (!W.own) W.keys = p.w.slice(); sel(); runPack(p, W.keys); state.wzPack = p.id; };   // widgets picked by hand stay
      strip.append(b);
    });
    function sel() { strip.querySelectorAll('.wz-tile').forEach(b => b.classList.toggle('on', b.classList.contains('wz-keep') ? W.look === -1 : +b.dataset.k === W.look)); }
    if (!W.rerun && W.look === -1) { const b = strip.querySelector('.wz-tile'); if (b) b.click(); }   // a new desktop starts with a finished look, not with an empty one
    const on = strip.querySelector('.on'); if (on) setTimeout(() => on.scrollIntoView({inline: 'center', block: 'nearest'}), 30);
  }
  function fillWidgets() {
    const seg = root.querySelector('.wz-sty'), box = root.querySelector('.wz-wgs'), ic = window.sqIcons || {};
    [L('Класичний', 'Classic'), 'iOS', 'Pixel', 'Nothing', 'Yamato'].forEach((n, i) => {
      const b = mk('button', (state.ys | 0) === i ? 'on' : '', n); b.type = 'button';
      b.onclick = () => { mark(); state.ys = i; safe(() => ydYsApply()); safe(() => ckApply()); safe(() => save()); [...seg.children].forEach(x => x.classList.toggle('on', x === b)); }; seg.append(b);
    });
    const paint = () => [...box.children].forEach(b => { const on = W.keys.includes(b.dataset.k); b.classList.toggle('on', on); b.setAttribute('aria-pressed', on); });
    POOL.forEach(([k, ua, en, svg]) => {
      const b = mk('button', 'wz-wg'); b.type = 'button'; b.dataset.k = k; b.innerHTML = '<svg viewBox="0 0 24 24" aria-hidden="true">' + (svg || ic[k] || '') + '</svg><span>' + esc(L(ua, en)) + '</span><i></i>';
      b.onclick = () => { toggle(k); paint(); }; box.append(b);
    });
    paint();
  }
  function toggle(k) {
    const on = !W.keys.includes(k); mark(); W.own = true; W.keys = on ? W.keys.concat(k) : W.keys.filter(x => x !== k);
    if (W.rerun && W.look === -1) {   // "Keep as is": the own arrangement stays, only this widget comes or goes
      state.hidden[k] = !on; safe(() => setOffsetStyle(k)); if (on) { ydGrid.birth(k); safe(() => sqTick()); ydGrid.settle(k); } safe(() => save()); return;
    }
    const P = LAYOUTS.find(x => x.id === W.lay); if (!P || P.only) W.lay = 'lock';
    const got = applyLayout(W.lay, null, W.keys);
    if (got.length < W.keys.length) { W.keys = W.keys.filter(x => got.includes(x)); if (typeof toast === 'function') toast(t('full')); }
  }
  function fillLayouts() {
    const strip = root.querySelector('.wz-strip');
    LAYOUTS.filter(P => P.id !== 'classic').forEach(P => {
      const b = mk('button', 'wz-tile wz-lay' + (W.lay === P.id ? ' on' : '')); b.type = 'button'; b.dataset.id = P.id;
      const pv = mk('span', 'wz-pv'); pv.append(thumb(P, W.keys));
      b.append(pv, mk('b', '', L(P.n[0], P.n[1])), mk('small', '', L(P.d[0], P.d[1])));
      b.onclick = () => { mark(); W.lay = P.id; strip.querySelectorAll('.wz-tile').forEach(x => x.classList.toggle('on', x === b)); applyLayout(P.id, null, W.keys); };
      strip.append(b);
    });
  }
  /* The native scrollbar of the strip cannot be dragged when the desktop is not fullscreen (the mouse is played by the host), so the strip gets its own:
     arrow buttons, a slider (click on the track or drag the thumb), dragging the tiles themselves and a hint. Nothing here needs the native scrollbar. */
  function strip2(st) {
    const nav = mk('div', 'wz-nav'), prev = mk('button', 'wz-arr', '‹'), next = mk('button', 'wz-arr', '›'), tr = mk('div', 'wz-track'), th = mk('i', 'wz-thumb');
    prev.type = next.type = 'button'; prev.setAttribute('aria-label', L('Назад', 'Back')); next.setAttribute('aria-label', L('Далі', 'Next'));
    tr.append(th); nav.append(prev, tr, next, mk('span', 'wz-hint', L('Гортай стрілками, повзунком, колесом або просто перетягни', 'Use the arrows, the slider, the wheel or just drag')));
    st.after(nav);
    const max = () => Math.max(0, st.scrollWidth - st.clientWidth);
    const paint = () => { const m = max(), r = st.clientWidth / Math.max(1, st.scrollWidth), w = Math.max(.12, Math.min(1, r)); th.style.width = (w * 100) + '%'; th.style.left = (m ? st.scrollLeft / m * (1 - w) * 100 : 0) + '%'; nav.classList.toggle('wz-nonav', m < 4); prev.disabled = st.scrollLeft < 4; next.disabled = st.scrollLeft > m - 4; };
    st.addEventListener('scroll', paint, {passive: true}); window.addEventListener('resize', paint); cleanup.push(() => window.removeEventListener('resize', paint)); setTimeout(paint, 40); setTimeout(paint, 400);
    const step = d => st.scrollBy({left: d * Math.max(200, st.clientWidth * .8), behavior: 'smooth'});
    prev.onclick = () => step(-1); next.onclick = () => step(1);
    // the slider: the thumb follows the pointer; a click on the empty track jumps there
    let sd = null;
    const toScroll = x => { const r = tr.getBoundingClientRect(), w = th.offsetWidth, k = Math.max(0, Math.min(1, (x - r.left - (sd ? sd.off : w / 2)) / Math.max(1, r.width - w))); st.scrollLeft = k * max(); };
    tr.addEventListener('pointerdown', e => { if (e.button) return; const tb = th.getBoundingClientRect(); sd = {off: e.target === th ? e.clientX - tb.left : th.offsetWidth / 2}; toScroll(e.clientX); tr.classList.add('on'); e.preventDefault(); });
    // dragging the tiles: a drag of more than 6 px scrolls and swallows the click that follows
    let dg = null, moved = false;
    st.addEventListener('pointerdown', e => { if (e.button) return; dg = {x: e.clientX, l: st.scrollLeft}; moved = false; });
    const mv = e => {
      if (sd) toScroll(e.clientX);
      if (dg) { const dx = e.clientX - dg.x; if (!moved && Math.abs(dx) > 6) { moved = true; st.classList.add('wz-drag'); } if (moved) st.scrollLeft = dg.l - dx; }
    };
    window.addEventListener('pointermove', mv);
    const up = () => { sd = null; tr.classList.remove('on'); if (dg) { dg = null; st.classList.remove('wz-drag'); } };
    window.addEventListener('pointerup', up); window.addEventListener('pointercancel', up);
    cleanup.push(() => { window.removeEventListener('pointermove', mv); window.removeEventListener('pointerup', up); window.removeEventListener('pointercancel', up); });
    st.addEventListener('click', e => { if (moved) { e.preventDefault(); e.stopPropagation(); moved = false; } }, true);
  }
  function wire() {
    const st = root.querySelector('.wz-strip'); if (st) { st.addEventListener('wheel', e => { if (Math.abs(e.deltaY) > Math.abs(e.deltaX)) { e.preventDefault(); st.scrollBy({left: e.deltaY * 1.2, behavior: 'smooth'}); } }, {passive: false}); strip2(st); }   // the wheel scrolls the row sideways
    root.querySelectorAll('[data-lang]').forEach(b => b.onclick = () => { state.uiLang = b.dataset.lang; safe(() => save()); safe(() => { applyTranslations(); if (typeof renderPickers === 'function') renderPickers(); if (window.aiOnTranslate) aiOnTranslate(); }); render(); });
    root.querySelectorAll('[data-h]').forEach(b => b.onclick = () => { W.h12 = b.dataset.h === '1'; root.querySelectorAll('[data-h]').forEach(x => x.classList.toggle('on', x === b)); });
    root.querySelectorAll('[data-go]').forEach(b => b.onclick = () => {
      const g = b.dataset.go;
      if (g === 'next') {
        if (W.step === 0) { state.consentSeen = true; safe(() => save()); }
        if (W.step === 3 && !W.lay && !W.rerun) { applyLayout('lock', null, W.keys); W.lay = 'lock'; }   // nothing picked: the first layout, so a fresh desktop never stays messy. On a second run the user's own desktop stays
        W.step++; render();
      } else if (g === 'back') { W.step = Math.max(W.rerun ? 1 : 0, W.step - 1); render(); }
      else if (g === 'skip') { if (W.step === 0) state.consentSeen = true; state.qsSeen = true; if (state.sq) state.sq.v2 = 1; safe(() => save()); close(); }
      else if (g === 'peek') peek();
      else if (g === 'finish') finish();
    });
  }
  let peekT = 0;
  function peek() { document.body.classList.add('wz-peeking'); clearTimeout(peekT); peekT = setTimeout(() => document.body.classList.remove('wz-peeking'), 2600); }
  document.addEventListener('pointerdown', () => { if (document.body.classList.contains('wz-peeking')) { clearTimeout(peekT); peekT = setTimeout(() => document.body.classList.remove('wz-peeking'), 250); } }, true);
  function finish() {
    const nick = String(W.nick || '').replace(/[<>]/g, '').replace(/\s+/g, ' ').trim().slice(0, 24);
    const brand = !W.rerun || nick !== nickNow();
    if (brand) {   // a second run without a new name keeps the own text and its on / off
      state.texts = Object.assign({}, state.texts, {brand: (nick || 'Yamato') + ' / Desktop'});
      state.hidden.brand = !nick;
    }
    state.clk = Object.assign({}, state.clk, {h12: W.h12 ? 1 : 0});
    state.qsSeen = true; state.consentSeen = true;
    safe(() => applyVisual()); safe(() => window.ckApply && ckApply()); safe(() => setOffsetStyle('brand'));
    requestAnimationFrame(() => { if (brand) placeBrand(); safe(() => save()); });
    close();
    if (typeof toast === 'function') setTimeout(() => toast(t('ok')), 300);
  }
  window.ydWiz2 = {open};

  /* ---------- HOME: READY DESKTOPS (a whole look in one click) + READY LAYOUTS (only where things stand), one "Put it back" for both ---------- */
  function undoRow() {
    const row = mk('div', 's2-row'), ub = mk('button', 'wide-btn wz-undo', L('Повернути як було', 'Put it back')); ub.type = 'button'; ub.disabled = !undo;
    ub.onclick = () => { const u = undo; if (!u) return; undo = null; dirty(); restore(u); homeMark(); };
    row.append(ub); return row;
  }
  function homeMark() { document.querySelectorAll('.wz-lay').forEach(b => b.classList.toggle('on', b.dataset.id === state.wzLayout)); document.querySelectorAll('.wz-home .wz-pk').forEach(b => b.classList.toggle('on', b.dataset.id === state.wzPack)); }
  function packsCard() {
    const c = mk('div', 'layout-card s2-card wz-home wz-packs'); c._lang = state.uiLang;
    c.append(mk('div', 'card-title', L('Готові столи', 'Ready desktops')), mk('p', '', L('Шпалери, стиль віджетів, годинник і розкладка — одним кліком. Усе можна повернути.', 'Wallpaper, widget style, clock and layout in one click. Everything can be put back.')));
    const strip = mk('div', 'wz-strip'), LK = window.ydLooks, SL = window.ydSceneList || [];
    PACKS.forEach(p => {
      const i = LK ? LK.sceneIdx(p.sc) : -1; if (i < 0) return;
      const b = mk('button', 'wz-tile wz-pk' + (state.wzPack === p.id ? ' on' : '')); b.type = 'button'; b.dataset.id = p.id;
      const pv = mk('span', 'wz-pv'); pv.style.background = SL[i][3]; const lay = LAYOUTS.find(x => x.id === p.lay); if (lay) pv.append(thumb(lay, p.w));
      b.append(pv, mk('b', '', L(p.n[0], p.n[1])), mk('small', '', L(p.d[0], p.d[1])));
      b.onclick = () => { runPack(p); state.wzPack = p.id; safe(() => save()); homeMark(); };
      strip.append(b);
    });
    c.append(strip, undoRow()); return c;
  }
  function layoutsCard() {
    const c = mk('div', 'layout-card s2-card wz-home wz-lays'); c._lang = state.uiLang + shownNow();
    c.append(mk('div', 'card-title', L('Готові макети', 'Ready layouts')), mk('p', '', L('Лише розстановка: годинник і віджети стають красиво за один клік.', 'Only the arrangement: the clock and widgets line up nicely in one click.')));
    const strip = mk('div', 'wz-strip');
    LAYOUTS.forEach(P => {
      const b = mk('button', 'wz-tile wz-lay' + (state.wzLayout === P.id ? ' on' : '')); b.type = 'button'; b.dataset.id = P.id;
      const pv = mk('span', 'wz-pv'); pv.append(thumb(P, shownNow())); b.append(pv, mk('b', '', L(P.n[0], P.n[1])), mk('small', '', L(P.d[0], P.d[1])));
      b.onclick = () => { mark(); state.wzPack = ''; applyLayout(P.id); homeMark(); };
      strip.append(b);
    });
    const row = undoRow(), td = mk('button', 'wide-btn', L('Рівні колонки', 'Neat columns')); td.type = 'button'; td.title = L('Теперішні віджети стануть рівними колонками, годинник не рухається', 'The widgets you have now line up in columns, the clock stays');
    td.onclick = () => { const u = snap(); if (window.ydTidy && ydTidy()) { if (!undo) undo = u; dirty(); } };
    row.prepend(td); c.append(strip, row); return c;
  }
  /* HOME has the ready desktops, WIDGETS has the layouts */
  function homeCard() {
    [['home', '.wz-packs', packsCard], ['widgets', '.wz-lays', layoutsCard]].forEach(([p, q, make]) => {
      const pg = document.querySelector('.editor-page[data-page="' + p + '"]'); if (!pg || (p === 'home' && pg.childElementCount < 2)) return;
      const c = pg.querySelector(q); if (c && c._lang === state.uiLang + (p === 'widgets' ? shownNow() : '')) return;
      if (c) c.remove(); pg.append(make());
    });
    homeMark();
  }
  if (window.ydPages) ydPages(homeCard);
  /* ---------- when it starts ---------- */
  if (state.consentSeen === true && state.qsSeen !== true) { state.qsSeen = true; safe(() => save()); }   // people who already use the program: never by itself
  function boot() {
    if (state.consentSeen !== true) open(false);
    const rr = $('qsRerun'); if (rr) rr.addEventListener('click', e => { e.stopImmediatePropagation(); open(true); }, true);   // "Run again" in SYSTEM opens this wizard
    window.ydQuickStart = () => open(true);
  }
  if (document.readyState === 'loading') document.addEventListener('DOMContentLoaded', boot); else setTimeout(boot, 0);
})();
