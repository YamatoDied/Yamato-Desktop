/* wiz2.js - Yamato 2.0: the NEW first-run wizard (replaces the consent screen + the 7-step quick start of qs.js on the first run and on "Run again").
   Light and quick: 4 short steps, nothing reloads, every choice shows on the desktop at once.
     0 Hello      - what the program is, 3 short promises, the network details one click away, language. "Start" = the consent (state.consentSeen).
     1 Look       - a bottom sheet over the live desktop: the ready looks (wallpaper + widget style), applied live.
     2 Layout     - the same sheet: READY LAYOUTS (where the clock and the widgets stand), applied live with a soft fade.
     3 Done       - an optional name for the desktop label, 24 / 12 h, done.
   Why the old one lagged: a full-screen backdrop blur over a running GPU wallpaper (every frame), and a page reload to place the widgets.
   Here: no full-screen blur, no reload: widgets are measured and moved in place (the same moving code as the move mode: setOffset).
   The layouts are also offered later on HOME ("Ready layouts"): window.ydLayouts. */
(function () {
  'use strict';
  if (typeof state === 'undefined' || typeof HOST === 'undefined' || EXTRA) return;
  const $ = id => document.getElementById(id), UA = () => state.uiLang !== 'EN', L = (u, e) => UA() ? u : e;
  const esc = v => String(v).replace(/[&<>"]/g, c => ({'&': '&amp;', '<': '&lt;', '>': '&gt;', '"': '&quot;'}[c]));
  const mk = (t, c, x) => { const e = document.createElement(t); if (c) e.className = c; if (x != null) e.textContent = x; return e; };
  const SQK = ['face', 'cal', 'rings', 'wxsq', 'nowp', 'batr', 'rem'];
  const MANAGED = ['heroGroup', 'analog', 'notesPanel', 'musicw', 'progressPanel', 'sysPanel', 'mediaPanel', 'timer', 'daily', 'calc', 'pct', 'chaos', 'weather', 'mediaHub', 'aiPanel', 'custom1', 'custom2', 'custom3'].concat(SQK);
  const G = 16;

  /* ================= READY LAYOUTS =================
     make(sz, W, H) -> items [{k, x, y}] (top-left corners). sz(k) = [w, h]: measured on the real desktop, or nominal sizes for the thumbnails.
     The tiles are the ones people look at every day: weather, calendar, what is playing, the computer. The weather tile goes online only after a click on it (weather.js). */
  const row = (keys, cx, top, sz) => { const ws = keys.map(k => sz(k)[0]), tw = ws.reduce((a, b) => a + b, 0) + G * (keys.length - 1); let x = cx - tw / 2; return keys.map((k, i) => { const it = {k, x, y: top}; x += ws[i] + G; return it; }); };
  /* a block of tiles from x, vertically centred: cols = 1 (a column) or 2 (a square); a column that is too tall for the screen becomes two */
  const block = (keys, x, H, sz, cols) => {
    const w = Math.max.apply(null, keys.map(k => sz(k)[0])), h = Math.max.apply(null, keys.map(k => sz(k)[1])), n = keys.length;
    if (cols === 1 && n * h + (n - 1) * G > H * .84) cols = 2;
    const rows = Math.ceil(n / cols), top = H * .46 - (rows * h + (rows - 1) * G) / 2;
    return keys.map((k, i) => ({k, x: x + (i % cols) * (w + G), y: top + Math.floor(i / cols) * (h + G)}));
  };
  const at = (k, cx, cy, sz) => ({k, x: cx - sz(k)[0] / 2, y: cy - sz(k)[1] / 2});
  const LAYOUTS = [
    {id: 'lock', n: ['Як на iPhone', 'Like an iPhone'], d: ['Великий час угорі, плитки під ним', 'Big time on top, tiles below'], clock: 'd', cs: 110,
      show: ['heroGroup', 'wxsq', 'cal', 'nowp'],
      make: (sz, W, H) => { const c = at('heroGroup', W / 2, H * .25, sz); return [c].concat(row(['wxsq', 'cal', 'nowp'], W / 2, c.y + sz('heroGroup')[1] + H * .07, sz)); }},
    {id: 'focus', n: ['Фокус', 'Focus'], d: ['Годинник ліворуч, усе потрібне праворуч', 'Clock on the left, the essentials on the right'], clock: 'd', cs: 100,
      show: ['heroGroup', 'cal', 'wxsq', 'rings'], wide: ['cal'],
      make: (sz, W, H) => {
        const c = at('heroGroup', W * .34, H * .47, sz), cw = sz('cal'), rw = sz('wxsq'), bw = Math.max(cw[0], rw[0] + G + sz('rings')[0]), bh = cw[1] + G + rw[1];
        const bx = W * .67 - bw / 2, by = H * .47 - bh / 2;
        return [c, {k: 'cal', x: bx, y: by}, {k: 'wxsq', x: bx, y: by + cw[1] + G}, {k: 'rings', x: bx + rw[0] + G, y: by + cw[1] + G}];
      }},
    {id: 'calm', n: ['Тиша', 'Calm'], d: ['Лише час посередині — і шпалера', 'Only the time in the middle — and the wallpaper'], clock: 'd', cs: 120,
      show: ['heroGroup'],
      make: (sz, W, H) => [at('heroGroup', W / 2, H * .44, sz)]},
    {id: 'music', n: ['Музика', 'Music'], d: ['Що грає — велике, спектр унизу', 'What is playing, big; the spectrum below'], clock: 'd', cs: 90, bars: 1,
      show: ['heroGroup', 'nowp', 'wxsq'], wide: ['nowp'],
      make: (sz, W, H) => { const c = at('heroGroup', W / 2, H * .27, sz); return [c].concat(row(['nowp', 'wxsq'], W / 2, c.y + sz('heroGroup')[1] + H * .07, sz)); }},
    {id: 'work', n: ['Робочий', 'Workspace'], d: ['Нагадування, таймер, календар і погода', 'Reminders, timer, calendar and weather'], clock: 'd', cs: 75,
      show: ['heroGroup', 'rem', 'timer', 'cal', 'wxsq'],
      make: (sz, W, H) => { const c = at('heroGroup', W / 2, H * .2, sz); return [c].concat(row(['rem', 'timer', 'cal', 'wxsq'], W / 2, c.y + sz('heroGroup')[1] + H * .06, sz)); }},
    {id: 'side', n: ['Збоку', 'Side'], d: ['Годинник праворуч, плитки колонкою зліва', 'Clock on the right, tiles in a column on the left'], clock: 'd', cs: 105,
      show: ['heroGroup', 'wxsq', 'cal', 'rings'],
      make: (sz, W, H) => [at('heroGroup', W * .68, H * .46, sz)].concat(block(['wxsq', 'cal', 'rings'], W * .1, H, sz, 1))},
    {id: 'bottom', n: ['Знизу', 'Bottom'], d: ['Годинник угорі ліворуч, плитки рядом унизу', 'Clock top-left, a row of tiles at the bottom'], clock: 'd', cs: 90,
      show: ['heroGroup', 'wxsq', 'cal', 'nowp', 'rings'],
      make: (sz, W, H) => [{k: 'heroGroup', x: W * .06, y: H * .12}].concat(row(['wxsq', 'cal', 'nowp', 'rings'], W / 2, H * .82 - sz('cal')[1], sz))},
    {id: 'col4', n: ['4 плитки зліва', '4 tiles on the left'], d: ['Колонка плиток зліва, годинник по центру', 'A column of tiles on the left, the clock in the middle'], clock: 'd', cs: 110,
      show: ['heroGroup', 'wxsq', 'cal', 'nowp', 'rings'],
      make: (sz, W, H) => [at('heroGroup', W / 2, H * .46, sz)].concat(block(['wxsq', 'cal', 'nowp', 'rings'], W * .04, H, sz, 1))},
    {id: 'grid22', n: ['Блок 2×2', '2×2 block'], d: ['Чотири плитки квадратом зліва, годинник по центру', 'Four tiles in a square on the left, the clock in the middle'], clock: 'd', cs: 110,
      show: ['heroGroup', 'wxsq', 'cal', 'nowp', 'rings'],
      make: (sz, W, H) => [at('heroGroup', W * .56, H * .46, sz)].concat(block(['wxsq', 'cal', 'nowp', 'rings'], W * .04, H, sz, 2))},
    {id: 'flank', n: ['З двох боків', 'Both sides'], d: ['Годинник по центру, по дві плитки ліворуч і праворуч', 'The clock in the middle, two tiles on each side'], clock: 'd', cs: 105,
      show: ['heroGroup', 'wxsq', 'cal', 'nowp', 'rings'],
      make: (sz, W, H) => { const L2 = block(['wxsq', 'cal'], W * .06, H, sz, 1), a = sz('nowp'), R2 = block(['nowp', 'rings'], W * .94 - a[0], H, sz, 1); return [at('heroGroup', W / 2, H * .46, sz)].concat(L2, R2); }},
    {id: 'classic', n: ['Класика', 'Classic'], d: ['Як було: годинник і чотири панелі', 'As it was: the clock and four panels'], clock: 'd', cs: 100,
      show: ['heroGroup', 'notesPanel', 'musicw', 'progressPanel', 'sysPanel'], classic: 1,
      make: () => []}
  ];
  const NOM = {heroGroup: [496, 182], analog: [320, 320], daily: [360, 216], timer: [360, 208], notesPanel: [400, 240], musicw: [400, 240], progressPanel: [400, 240], sysPanel: [400, 240]};
  const nomSz = P => k => { if (k === 'heroGroup') { const c = (P.cs || 100) / 100; return [496 * c, 182 * c]; } if (k === 'analog') return [P.apx || 320, P.apx || 320]; if (SQK.includes(k)) return (P.wide || []).includes(k) ? [414, 200] : [200, 200]; return NOM[k] || [300, 200]; };

  /* the thumbnail: the layout drawn at 1920 x 1080 into a small 16:9 picture */
  function thumb(P) {
    const W = 1920, H = 1080, sz = nomSz(P), box = mk('span', 'wz-th');
    let items = P.make(sz, W, H);
    if (P.classic) items = [at('heroGroup', W / 2, 250, sz)].concat(row(['notesPanel', 'musicw', 'progressPanel', 'sysPanel'], W / 2, 690, sz));
    items.forEach(it => {
      const s = sz(it.k), e = mk('i', 'wz-t-' + (it.k === 'heroGroup' ? 'clk' : it.k === 'analog' ? 'dial' : SQK.includes(it.k) ? 'sq' : 'w'));
      e.style.cssText = 'left:' + (it.x / W * 100).toFixed(2) + '%;top:' + (it.y / H * 100).toFixed(2) + '%;width:' + (s[0] / W * 100).toFixed(2) + '%;height:' + (s[1] / H * 100).toFixed(2) + '%';
      if (it.k === 'heroGroup') e.append(mk('b', '', '12:30'));
      box.append(e);
    });
    return box;
  }

  /* applying a layout on the real desktop (no reload) */
  const safe = f => { try { f(); } catch (_) {} };
  function el(k) { return typeof elementIds !== 'undefined' ? $(elementIds[k]) : null; }
  function liveSz(k) { const e = el(k); if (!e) return [0, 0]; const r = e.getBoundingClientRect(); return [r.width, r.height]; }
  function moveTo(k, x, y) {
    const e = el(k); if (!e) return; const r = e.getBoundingClientRect(); if (!r.width && !r.height) return;
    const o = state.offsets[k] || [0, 0];
    state.offsets[k] = [Math.round((o[0] + (x - r.left) / innerWidth * 100) * 1000) / 1000, Math.round((o[1] + (y - r.top) / innerHeight * 100) * 1000) / 1000];
    safe(() => setOffsetStyle(k));
  }
  let busy = false;
  function applyLayout(id, done) {
    const P = LAYOUTS.find(x => x.id === id); if (!P || busy) return;
    busy = true; const B = document.body;
    B.classList.add('wz-fade');
    setTimeout(() => {
      B.classList.add('wz-measure');
      const show = P.show, analog = P.clock === 'a';
      MANAGED.forEach(k => { if (state.hidden) state.hidden[k] = !show.includes(k); });
      state.hidden.heroGroup = analog || !show.includes('heroGroup');
      state.clk = Object.assign({}, state.clk, {aon: analog ? 1 : 0, don: analog ? 0 : 1, dateon: analog ? 0 : 1, cs: P.cs || 100, apx: analog ? (P.apx || 0) : 0});
      if (state.sq && state.sq.stk) state.sq.stk.g = [];
      if (state.sq) state.sq.v2 = 1;   // sq2.js must not put its own first set on top of the layout
      state.music = Object.assign({}, state.music, {bars: !!P.bars || !!(state.music && state.music.bars && P.classic)});
      SQK.forEach(k => { const wide = (P.wide || []).includes(k), cur = state.wz && state.wz.s && state.wz.s[k]; if (window.wzSetSize && (wide || cur)) safe(() => wzSetSize(k, wide ? 414 : 200, 200)); });
      if (show.includes('timer') && window.wzSetSize) safe(() => wzSetSize('timer', 360, 200));   // as tall as the square tiles next to it
      MANAGED.concat(['bottomGrid', 'brand']).forEach(k => { if (defaultOffsets[k]) state.offsets[k] = defaultOffsets[k].slice(); });
      safe(() => applyVisual()); safe(() => window.ckApply && ckApply());
      MANAGED.concat(['bottomGrid', 'brand']).forEach(k => safe(() => setOffsetStyle(k)));
      safe(() => window.sqTick && sqTick());
      requestAnimationFrame(() => requestAnimationFrame(() => {
        if (!P.classic) {
          const W = innerWidth, H = innerHeight, items = P.make(liveSz, W, H), M = Math.round(W * .02);
          items.forEach(it => {
            const s = liveSz(it.k); let x = Math.max(M, Math.min(W - M - s[0], it.x)), y = Math.max(M, Math.min(H - M - s[1], it.y));
            if (window.ydPanel) [x, y] = ydPanel.free(x, y, s[0], s[1], G);   // never under the control panel
            moveTo(it.k, x, y);
          });
        }
        placeBrand();
        state.wzLayout = id;
        safe(() => save());
        B.classList.remove('wz-fade');
        setTimeout(() => { B.classList.remove('wz-measure'); busy = false; if (done) done(); }, 420);
      }));
    }, 170);
  }
  /* the label (nick / Desktop) centred above the clock, or hidden when there is no name */
  function placeBrand() {
    const b = el('brand'); if (!b || state.hidden.brand) return;
    const c = el(state.hidden.heroGroup ? 'analog' : 'heroGroup'); if (!c) return;
    const r = c.getBoundingClientRect(), s = b.getBoundingClientRect(); if (!r.width || !s.width) return;
    moveTo('brand', r.left + r.width / 2 - s.width / 2, Math.max(14, r.top - s.height - 22));
  }
  window.ydLayouts = {list: LAYOUTS, apply: applyLayout, thumb};

  /* ================= STYLE PACKS =================
     One click = a whole desktop: wallpaper + widget style + clock design + layout. Every pack has its own layout, so they differ by more than a few pixels. */
  const PACKS = [
    {id: 'iphone', n: ['iPhone', 'iPhone'], d: ['Як екран блокування', 'Like the lock screen'], sc: 'g2glass', ys: 1, lay: 'lock', ds: 28},
    {id: 'pixel', n: ['Pixel', 'Pixel'], d: ['Android, м’які кольори', 'Android, soft colours'], sc: 'g2waves', ys: 2, lay: 'focus', ds: 29},
    {id: 'mac', n: ['macOS', 'macOS'], d: ['Чисто й спокійно', 'Clean and calm'], sc: 'g2dune', ys: 1, lay: 'calm', ds: 30},
    {id: 'win', n: ['Windows 11', 'Windows 11'], d: ['Скло, плитки внизу', 'Glass, tiles at the bottom'], sc: 'g2aurora', ys: 4, lay: 'bottom', ds: 27},
    {id: 'nothing', n: ['Nothing', 'Nothing'], d: ['Крапковий годинник, колонка плиток зліва', 'A dot-matrix clock, a column of tiles on the left'], sc: 'g2silk', ys: 3, lay: 'col4', ds: -1, tune: {br: 50, sat: 60}},
    {id: 'work', n: ['Робочий', 'Workspace'], d: ['Нагадування, таймер і календар', 'Reminders, a timer and a calendar'], sc: 'g2bokeh', ys: 4, lay: 'work', ds: -1},
    {id: 'kde', n: ['KDE Plasma', 'KDE Plasma'], d: ['Блок 2×2 зліва, годинник по центру', 'A 2×2 block on the left, the clock in the middle'], sc: 'g2nebula', ys: 4, lay: 'grid22', ds: 32},
    {id: 'gnome', n: ['GNOME', 'GNOME'], d: ['Океан, плитки з двох боків', 'The ocean, tiles on both sides'], sc: 'g2ocean', ys: 0, lay: 'flank', ds: 31}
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
  let queued = null;
  function runPack(p, keep) {
    const LK = window.ydLooks; if (!LK) return;
    if (!keep && !undo) { undo = snap(); dirty(); }
    safe(() => LK.apply([p.sc, p.ys]));
    state.clk = Object.assign({}, state.clk, {ds: p.ds != null ? p.ds : -1, ast: p.ast != null ? p.ast : -1});
    if (p.tune) { state.gt = state.gt || {f: 1, s: {}}; state.gt.s = state.gt.s || {}; state.gt.s[p.sc] = Object.assign({}, state.gt.s[p.sc], p.tune); safe(() => save()); }   // e.g. a darker, quieter wallpaper so the clock does not melt into it
    if (busy) { queued = p; return; }
    applyLayout(p.lay, () => { if (queued) { const q = queued; queued = null; runPack(q, true); } });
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
    layT: ['Що на столі?', 'What is on the desktop?'], layS: ['Інший розклад, якщо хочеш. Потім усе можна посунути', 'A different arrangement if you like. Everything can be moved later'],
    doneT: ['Майже все', 'Almost done'], doneS: ['Підпиши свій стіл, якщо хочеш', 'Sign your desktop if you like'],
    nick: ['Твоє ім’я або нік (не обов’язково)', 'Your name or nick (optional)'], h24: ['24 години', '24-hour'], h12: ['12 годин', '12-hour'],
    next: ['Далі', 'Next'], back: ['Назад', 'Back'], skip: ['Пропустити', 'Skip'], finish: ['Готово', 'Done'], peek: ['Подивитись стіл', 'Peek at the desktop'],
    keep: ['Залишити як є', 'Keep as is'], tip: ['Усе це є в Налаштуваннях → Головна', 'All of this is in Settings → Home'],
    ok: ['Готово! Посунути віджети — кнопка «Редагувати стіл» на панелі', 'Done! Move widgets with the Edit button on the panel']
  };
  const t = k => TX[k][UA() ? 0 : 1];
  let root = null, W = null, cleanup = [];
  const css = document.createElement('style');
  css.textContent = 'body.wz-measure .moveable{transition:opacity .4s ease!important;animation:none!important}body.wz-fade .moveable{opacity:0!important;transition:opacity .16s ease!important}';
  document.head.append(css);

  function open(rerun) {
    if (root) return;
    document.querySelectorAll('#ydConsent,#ydQs').forEach(x => x.remove());
    W = {step: rerun ? 1 : 0, rerun: !!rerun, look: -1, lay: state.wzLayout || '', nick: nickNow(), h12: !!(state.clk && state.clk.h12)};
    root = mk('div', 'wz-root'); root.id = 'ydWiz';
    document.body.append(root);
    document.body.classList.add('wz-on');
    safe(() => window.ydPf && ydPf.hold && ydPf.hold(true));   // lighter wallpaper while the wizard is open
    render();
  }
  function close() { if (!root) return; safe(() => window.ydPf && ydPf.hold && ydPf.hold(false)); cleanup.forEach(f => f()); cleanup = []; root.classList.add('wz-out'); const r = root; root = null; document.body.classList.remove('wz-on', 'wz-peeking'); setTimeout(() => r.remove(), 260); }
  function nickNow() { const m = /^(.*?)\s*\/\s*desktop\s*$/i.exec((state.texts && state.texts.brand) || ''); return m && m[1] && m[1].toLowerCase() !== 'yamato' ? m[1] : ''; }
  const dots = () => '<div class="wz-dots">' + [1, 2, 3].map(i => '<i class="' + (W.step >= i ? 'on' : '') + '"></i>').join('') + '</div>';
  const lang = () => '<div class="wz-lang"><button type="button" data-lang="UA" class="' + (UA() ? 'on' : '') + '">UA</button><button type="button" data-lang="EN" class="' + (UA() ? '' : 'on') + '">EN</button></div>';

  function render() {
    if (!root) return;
    cleanup.forEach(f => f()); cleanup = [];
    const s = W.step;
    root.className = 'wz-root ' + (s === 1 || s === 2 ? 'wz-sheet' : 'wz-center') + ' wz-s' + s;
    let h = '';
    if (s === 0) {
      h = '<div class="wz-card wz-hello"><div class="wz-top"><span class="wz-logo"></span>' + lang() + '</div>' +
        '<h1>' + t('hello') + '</h1><p class="wz-sub">' + t('helloS') + '</p>' +
        '<ul class="wz-pts"><li class="p1">' + t('b1') + '</li><li class="p2">' + t('b2') + '</li><li class="p3">' + t('b3') + '</li></ul>' +
        '<details class="wz-more"><summary>' + t('more') + '</summary><div class="wz-legal"></div></details>' +
        '<button type="button" class="wz-main" data-go="next">' + t('start') + '</button></div>';
    } else if (s === 1 || s === 2) {
      h = '<div class="wz-card wz-panel"><div class="wz-head">' + dots() + '<div class="wz-ht"><b>' + t(s === 1 ? 'lookT' : 'layT') + '</b><span>' + t(s === 1 ? 'lookS' : 'layS') + '</span></div>' +
        '<button type="button" class="wz-peek" data-go="peek" title="' + t('peek') + '" aria-label="' + t('peek') + '"></button></div><div class="wz-strip"></div>' +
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
    if (s === 2) fillLayouts();
    if (s === 3) { const i = root.querySelector('.wz-nick'), pv = root.querySelector('.wz-prev span'), up = () => { pv.textContent = (W.nick.trim() || 'Yamato') + ' / Desktop'; }; up(); i.oninput = () => { W.nick = i.value; up(); }; setTimeout(() => { try { i.focus({preventScroll: true}); } catch (_) {} }, 80); i.onkeydown = e => { if (e.key === 'Enter') finish(); }; }
    wire();
  }
  function fillLooks() {
    const strip = root.querySelector('.wz-strip'), LK = window.ydLooks, SL = window.ydSceneList || []; if (!LK) return;
    const keep = mk('button', 'wz-tile wz-keep' + (W.look === -1 ? ' on' : '')); keep.type = 'button';
    keep.append(mk('span', 'wz-pv'), mk('b', '', t('keep'))); keep.onclick = () => { W.look = -1; mark(); }; if (W.rerun) strip.append(keep);
    PACKS.forEach((p, k) => {
      const i = LK.sceneIdx(p.sc); if (i < 0) return;
      const b = mk('button', 'wz-tile' + (W.look === k ? ' on' : '')); b.type = 'button'; b.dataset.k = k;
      const pv = mk('span', 'wz-pv'); pv.style.background = SL[i][3];
      const lay = LAYOUTS.find(x => x.id === p.lay); if (lay) pv.append(thumb(lay));
      b.append(pv, mk('b', '', L(p.n[0], p.n[1])), mk('small', '', L(p.d[0], p.d[1])));
      b.onclick = () => { W.look = k; W.lay = p.lay; mark(); runPack(p); state.wzPack = p.id; };
      strip.append(b);
    });
    function mark() { strip.querySelectorAll('.wz-tile').forEach(b => b.classList.toggle('on', b.classList.contains('wz-keep') ? W.look === -1 : +b.dataset.k === W.look)); }
    if (!W.rerun && W.look === -1) { const b = strip.querySelector('.wz-tile'); if (b) b.click(); }   // a new desktop starts with a finished look, not with an empty one
    const on = strip.querySelector('.on'); if (on) setTimeout(() => on.scrollIntoView({inline: 'center', block: 'nearest'}), 30);
  }
  function fillLayouts() {
    const strip = root.querySelector('.wz-strip');
    LAYOUTS.forEach(P => {
      const b = mk('button', 'wz-tile wz-lay' + (W.lay === P.id ? ' on' : '')); b.type = 'button'; b.dataset.id = P.id;
      const pv = mk('span', 'wz-pv'); pv.append(thumb(P));
      b.append(pv, mk('b', '', L(P.n[0], P.n[1])), mk('small', '', L(P.d[0], P.d[1])));
      b.onclick = () => { if (busy) return; W.lay = P.id; strip.querySelectorAll('.wz-tile').forEach(x => x.classList.toggle('on', x === b)); applyLayout(P.id); };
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
        if (W.step === 2 && !W.lay && !W.rerun) { applyLayout('lock', () => {}); W.lay = 'lock'; }   // nothing picked: the first layout, so a fresh desktop never stays messy. On a second run the user's own desktop stays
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
    ub.onclick = () => { if (busy) { setTimeout(() => ub.click(), 150); return; } const u = undo; if (!u) return; undo = null; dirty(); restore(u); homeMark(); };   // not while a layout is still moving in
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
      const pv = mk('span', 'wz-pv'); pv.style.background = SL[i][3]; const lay = LAYOUTS.find(x => x.id === p.lay); if (lay) pv.append(thumb(lay));
      b.append(pv, mk('b', '', L(p.n[0], p.n[1])), mk('small', '', L(p.d[0], p.d[1])));
      b.onclick = () => { if (busy) return; runPack(p); state.wzPack = p.id; safe(() => save()); homeMark(); };
      strip.append(b);
    });
    c.append(strip, undoRow()); return c;
  }
  function layoutsCard() {
    const c = mk('div', 'layout-card s2-card wz-home wz-lays'); c._lang = state.uiLang;
    c.append(mk('div', 'card-title', L('Готові макети', 'Ready layouts')), mk('p', '', L('Лише розстановка: годинник і віджети стають красиво за один клік.', 'Only the arrangement: the clock and widgets line up nicely in one click.')));
    const strip = mk('div', 'wz-strip');
    LAYOUTS.forEach(P => {
      const b = mk('button', 'wz-tile wz-lay' + (state.wzLayout === P.id ? ' on' : '')); b.type = 'button'; b.dataset.id = P.id;
      const pv = mk('span', 'wz-pv'); pv.append(thumb(P)); b.append(pv, mk('b', '', L(P.n[0], P.n[1])), mk('small', '', L(P.d[0], P.d[1])));
      b.onclick = () => { if (busy) return; if (!undo) { undo = snap(); dirty(); } state.wzPack = ''; applyLayout(P.id, () => { placeBrand(); safe(() => save()); homeMark(); }); homeMark(); };
      strip.append(b);
    });
    const row = undoRow(), td = mk('button', 'wide-btn', L('Рівні колонки', 'Neat columns')); td.type = 'button'; td.title = L('Теперішні віджети стануть рівними колонками, годинник не рухається', 'The widgets you have now line up in columns, the clock stays');
    td.onclick = () => { if (busy) return; const u = snap(); if (window.ydTidy && ydTidy()) { if (!undo) undo = u; dirty(); } };
    row.prepend(td); c.append(strip, row); return c;
  }
  /* HOME has the ready desktops, WIDGETS has the layouts */
  function homeCard() {
    [['home', '.wz-packs', packsCard], ['widgets', '.wz-lays', layoutsCard]].forEach(([p, q, make]) => {
      const pg = document.querySelector('.editor-page[data-page="' + p + '"]'); if (!pg || (p === 'home' && pg.childElementCount < 2)) return;
      const c = pg.querySelector(q); if (c && c._lang === state.uiLang) return;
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
