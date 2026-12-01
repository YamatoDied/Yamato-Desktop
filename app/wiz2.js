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
  if (typeof state === 'undefined' || typeof HOST === 'undefined' || (typeof SECONDARY !== 'undefined' && SECONDARY)) return;
  const $ = id => document.getElementById(id), UA = () => state.uiLang !== 'EN', L = (u, e) => UA() ? u : e;
  const esc = v => String(v).replace(/[&<>"]/g, c => ({'&': '&amp;', '<': '&lt;', '>': '&gt;', '"': '&quot;'}[c]));
  const mk = (t, c, x) => { const e = document.createElement(t); if (c) e.className = c; if (x != null) e.textContent = x; return e; };
  const SQK = ['face', 'cal', 'rings', 'wxsq', 'nowp', 'batr', 'rem'];
  const MANAGED = ['heroGroup', 'analog', 'notesPanel', 'musicw', 'progressPanel', 'sysPanel', 'mediaPanel', 'timer', 'daily', 'calc', 'pct', 'chaos', 'weather', 'mediaHub', 'aiPanel', 'custom1', 'custom2', 'custom3'].concat(SQK);
  const G = 16;

  /* ================= READY LAYOUTS =================
     make(sz, W, H) -> items [{k, x, y}] (top-left corners). sz(k) = [w, h]: measured on the real desktop, or nominal sizes for the thumbnails.
     No weather in a layout: it goes online, so it stays a choice of its own. */
  const row = (keys, cx, top, sz) => { const ws = keys.map(k => sz(k)[0]), tw = ws.reduce((a, b) => a + b, 0) + G * (keys.length - 1); let x = cx - tw / 2; return keys.map((k, i) => { const it = {k, x, y: top}; x += ws[i] + G; return it; }); };
  const at = (k, cx, cy, sz) => ({k, x: cx - sz(k)[0] / 2, y: cy - sz(k)[1] / 2});
  const LAYOUTS = [
    {id: 'lock', n: ['Як на iPhone', 'Like an iPhone'], d: ['Великий час угорі, плитки під ним', 'Big time on top, tiles below'], clock: 'd', cs: 110,
      show: ['heroGroup', 'cal', 'nowp', 'rings'],
      make: (sz, W, H) => { const c = at('heroGroup', W / 2, H * .25, sz); return [c].concat(row(['cal', 'nowp', 'rings'], W / 2, c.y + sz('heroGroup')[1] + H * .07, sz)); }},
    {id: 'focus', n: ['Фокус', 'Focus'], d: ['Годинник ліворуч, усе потрібне праворуч', 'Clock on the left, the essentials on the right'], clock: 'd', cs: 100,
      show: ['heroGroup', 'cal', 'rem', 'rings'], wide: ['cal'],
      make: (sz, W, H) => {
        const c = at('heroGroup', W * .34, H * .47, sz), cw = sz('cal'), rw = sz('rem'), bw = Math.max(cw[0], rw[0] + G + sz('rings')[0]), bh = cw[1] + G + rw[1];
        const bx = W * .67 - bw / 2, by = H * .47 - bh / 2;
        return [c, {k: 'cal', x: bx, y: by}, {k: 'rem', x: bx, y: by + cw[1] + G}, {k: 'rings', x: bx + rw[0] + G, y: by + cw[1] + G}];
      }},
    {id: 'calm', n: ['Тиша', 'Calm'], d: ['Лише час посередині — і шпалера', 'Only the time in the middle — and the wallpaper'], clock: 'd', cs: 120,
      show: ['heroGroup'],
      make: (sz, W, H) => [at('heroGroup', W / 2, H * .44, sz)]},
    {id: 'music', n: ['Музика', 'Music'], d: ['Що грає — велике, спектр унизу', 'What is playing, big; the spectrum below'], clock: 'd', cs: 90, bars: 1,
      show: ['heroGroup', 'nowp', 'face'], wide: ['nowp'],
      make: (sz, W, H) => { const c = at('heroGroup', W / 2, H * .27, sz); return [c].concat(row(['nowp', 'face'], W / 2, c.y + sz('heroGroup')[1] + H * .07, sz)); }},
    {id: 'analog', n: ['Циферблат', 'Clock face'], d: ['Стрілковий годинник і чотири плитки', 'A dial and four tiles'], clock: 'a', apx: 360,
      show: ['analog', 'cal', 'rings', 'nowp', 'rem'],
      make: (sz, W, H) => {
        const a = at('analog', W * .33, H * .48, sz), s = sz('cal'), bw = s[0] * 2 + G, bh = s[1] * 2 + G, bx = W * .66 - bw / 2, by = H * .48 - bh / 2;
        return [a, {k: 'cal', x: bx, y: by}, {k: 'rings', x: bx + s[0] + G, y: by}, {k: 'nowp', x: bx, y: by + s[1] + G}, {k: 'rem', x: bx + s[0] + G, y: by + s[1] + G}];
      }},
    {id: 'work', n: ['Робочий', 'Workspace'], d: ['Задачі, таймер, календар і нагадування', 'Tasks, timer, calendar and reminders'], clock: 'd', cs: 75,
      show: ['heroGroup', 'daily', 'timer', 'cal', 'rem'],
      make: (sz, W, H) => { const c = at('heroGroup', W / 2, H * .2, sz); return [c].concat(row(['daily', 'timer', 'cal', 'rem'], W / 2, c.y + sz('heroGroup')[1] + H * .06, sz)); }},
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
      if (state.sq && state.sq.stk) state.sq.stk.on = 0;
      if (state.sq) state.sq.v2 = 1;   // sq2.js must not put its own first set on top of the layout
      state.music = Object.assign({}, state.music, {bars: !!P.bars || !!(state.music && state.music.bars && P.classic)});
      SQK.forEach(k => { const wide = (P.wide || []).includes(k), cur = state.wz && state.wz.s && state.wz.s[k]; if (window.wzSetSize && (wide || cur)) safe(() => wzSetSize(k, wide ? 414 : 200, 200)); });
      MANAGED.concat(['bottomGrid', 'brand']).forEach(k => { if (defaultOffsets[k]) state.offsets[k] = defaultOffsets[k].slice(); });
      safe(() => applyVisual()); safe(() => window.ckApply && ckApply());
      MANAGED.concat(['bottomGrid', 'brand']).forEach(k => safe(() => setOffsetStyle(k)));
      safe(() => window.sqTick && sqTick());
      requestAnimationFrame(() => requestAnimationFrame(() => {
        if (!P.classic) {
          const W = innerWidth, H = innerHeight, items = P.make(liveSz, W, H), eu = $('edgeUi'), er = eu && eu.offsetWidth ? eu.getBoundingClientRect() : null, M = Math.round(W * .02);
          items.forEach(it => {
            const s = liveSz(it.k); let x = Math.max(M, Math.min(W - M - s[0], it.x)), y = Math.max(M, Math.min(H - M - s[1], it.y));
            if (er && x < er.right && x + s[0] > er.left - G && y < er.bottom && y + s[1] > er.top) x = Math.max(M, er.left - G - s[0]);   // never under the side panel
            moveTo(it.k, x, y);
          });
        }
        placeBrand();
        safe(() => save());
        state.wzLayout = id;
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

  /* ================= THE WIZARD ================= */
  const TX = {
    hello: ['Вітаю в Yamato Desktop', 'Welcome to Yamato Desktop'],
    helloS: ['Живий робочий стіл за хвилину: обери вигляд і розкладку — решта підлаштується.', 'A living desktop in a minute: pick a look and a layout, the rest follows.'],
    b1: ['Живі шпалери й віджети під іконками', 'Living wallpapers and widgets under your icons'],
    b2: ['Налаштування лишаються на цьому ПК', 'Settings stay on this PC'],
    b3: ['Без збору даних — в інтернет лише те, що ти сам увімкнеш', 'No data collection — only what you turn on goes online'],
    more: ['Детальніше про мережу', 'Network details'],
    start: ['Почати', 'Start'],
    lookT: ['Обери образ', 'Pick a look'], lookS: ['Шпалера і стиль віджетів одразу на столі', 'The wallpaper and the widget style show on the desktop at once'],
    layT: ['Обери макет', 'Pick a layout'], layS: ['Де стоїть годинник і віджети. Потім усе можна посунути', 'Where the clock and widgets stand. Everything can be moved later'],
    doneT: ['Майже все', 'Almost done'], doneS: ['Підпиши свій стіл, якщо хочеш', 'Sign your desktop if you like'],
    nick: ['Твоє ім’я або нік (не обов’язково)', 'Your name or nick (optional)'], h24: ['24 години', '24-hour'], h12: ['12 годин', '12-hour'],
    next: ['Далі', 'Next'], back: ['Назад', 'Back'], skip: ['Пропустити', 'Skip'], finish: ['Готово', 'Done'], peek: ['Подивитись стіл', 'Peek at the desktop'],
    keep: ['Залишити як є', 'Keep as is'], tip: ['Усе це є в Налаштуваннях → Головна', 'All of this is in Settings → Home'],
    ok: ['Готово! Посунути віджети — кнопка «Редагування» праворуч', 'Done! Move widgets with the Edit button on the right']
  };
  const t = k => TX[k][UA() ? 0 : 1];
  let root = null, W = null;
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
    render();
  }
  function close() { if (!root) return; root.classList.add('wz-out'); const r = root; root = null; document.body.classList.remove('wz-on', 'wz-peeking'); setTimeout(() => r.remove(), 260); }
  function nickNow() { const m = /^(.*?)\s*\/\s*desktop\s*$/i.exec((state.texts && state.texts.brand) || ''); return m && m[1] && m[1].toLowerCase() !== 'yamato' ? m[1] : ''; }
  const dots = () => '<div class="wz-dots">' + [1, 2, 3].map(i => '<i class="' + (W.step >= i ? 'on' : '') + '"></i>').join('') + '</div>';
  const lang = () => '<div class="wz-lang"><button type="button" data-lang="UA" class="' + (UA() ? 'on' : '') + '">UA</button><button type="button" data-lang="EN" class="' + (UA() ? '' : 'on') + '">EN</button></div>';

  function render() {
    if (!root) return;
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
    keep.append(mk('span', 'wz-pv'), mk('b', '', t('keep'))); keep.onclick = () => { W.look = -1; mark(); }; strip.append(keep);
    LK.list.forEach((x, k) => {
      const i = LK.sceneIdx(x[0]); if (i < 0) return;
      const b = mk('button', 'wz-tile' + (W.look === k ? ' on' : '')); b.type = 'button'; b.dataset.k = k;
      const pv = mk('span', 'wz-pv'); pv.style.background = SL[i][3]; pv.append(mk('i', 'wz-pv-w ys' + x[1]));
      b.append(pv, mk('b', '', LK.name(x[2])), mk('small', '', LK.name(x[3])));
      b.onclick = () => { W.look = k; mark(); safe(() => LK.apply(x)); };
      strip.append(b);
    });
    function mark() { strip.querySelectorAll('.wz-tile').forEach(b => b.classList.toggle('on', b.classList.contains('wz-keep') ? W.look === -1 : +b.dataset.k === W.look)); }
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
  function wire() {
    const st = root.querySelector('.wz-strip'); if (st) st.addEventListener('wheel', e => { if (Math.abs(e.deltaY) > Math.abs(e.deltaX)) { e.preventDefault(); st.scrollBy({left: e.deltaY * 1.2, behavior: 'smooth'}); } }, {passive: false});   // the wheel scrolls the row sideways
    root.querySelectorAll('[data-lang]').forEach(b => b.onclick = () => { state.uiLang = b.dataset.lang; safe(() => save()); safe(() => { applyTranslations(); if (typeof renderPickers === 'function') renderPickers(); if (window.aiOnTranslate) aiOnTranslate(); }); render(); });
    root.querySelectorAll('[data-h]').forEach(b => b.onclick = () => { W.h12 = b.dataset.h === '1'; root.querySelectorAll('[data-h]').forEach(x => x.classList.toggle('on', x === b)); });
    root.querySelectorAll('[data-go]').forEach(b => b.onclick = () => {
      const g = b.dataset.go;
      if (g === 'next') {
        if (W.step === 0) { state.consentSeen = true; safe(() => save()); }
        if (W.step === 2 && !W.lay) { applyLayout('lock', () => {}); W.lay = 'lock'; }   // nothing picked: the first layout, so a fresh desktop never stays messy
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
    state.texts = Object.assign({}, state.texts, {brand: (nick || 'Yamato') + ' / Desktop'});
    state.hidden.brand = !nick;
    state.clk = Object.assign({}, state.clk, {h12: W.h12 ? 1 : 0});
    state.qsSeen = true; state.consentSeen = true;
    safe(() => applyVisual()); safe(() => window.ckApply && ckApply()); safe(() => setOffsetStyle('brand'));
    requestAnimationFrame(() => { placeBrand(); safe(() => save()); });
    close();
    if (typeof toast === 'function') setTimeout(() => toast(t('ok')), 300);
  }
  window.ydWiz2 = {open};

  /* ---------- HOME: the same ready layouts, with "Put it back" ---------- */
  let undoSnap = null;
  function homeCard() {
    const pg = document.querySelector('.editor-page[data-page="home"]'); if (!pg || pg.childElementCount < 2) return;
    let c = pg.querySelector('.wz-home');
    if (c && c._lang === state.uiLang) { c.querySelectorAll('.wz-tile').forEach(b => b.classList.toggle('on', b.dataset.id === state.wzLayout)); return; }
    if (c) c.remove();
    c = mk('div', 'layout-card s2-card wz-home'); c._lang = state.uiLang;
    c.append(mk('div', 'card-title', L('Готові макети', 'Ready layouts')), mk('p', '', L('Годинник і віджети стають красиво за один клік. Твої віджети не губляться — їх можна повернути.', 'The clock and widgets line up nicely in one click. Nothing is lost: you can put it back.')));
    const strip = mk('div', 'wz-strip');
    LAYOUTS.forEach(P => {
      const b = mk('button', 'wz-tile wz-lay' + (state.wzLayout === P.id ? ' on' : '')); b.type = 'button'; b.dataset.id = P.id;
      const pv = mk('span', 'wz-pv'); pv.append(thumb(P)); b.append(pv, mk('b', '', L(P.n[0], P.n[1])), mk('small', '', L(P.d[0], P.d[1])));
      b.onclick = () => {
        if (busy) return;
        if (!undoSnap) undoSnap = {o: JSON.parse(JSON.stringify(state.offsets)), h: JSON.parse(JSON.stringify(state.hidden)), clk: Object.assign({}, state.clk), wz: JSON.parse(JSON.stringify((state.wz && state.wz.s) || {})), stk: state.sq && state.sq.stk ? state.sq.stk.on : 0, l: state.wzLayout};
        applyLayout(P.id, () => { placeBrand(); safe(() => save()); });
        strip.querySelectorAll('.wz-tile').forEach(x => x.classList.toggle('on', x === b)); ub.disabled = false;
      };
      strip.append(b);
    });
    const row = mk('div', 's2-row'), ub = mk('button', 'wide-btn', L('Повернути як було', 'Put it back')); ub.type = 'button'; ub.disabled = !undoSnap;
    ub.onclick = () => {
      const u = undoSnap; if (!u) return; undoSnap = null; ub.disabled = true;
      state.offsets = u.o; state.hidden = u.h; state.clk = u.clk; if (state.wz) state.wz.s = u.wz; if (state.sq && state.sq.stk) state.sq.stk.on = u.stk; state.wzLayout = u.l;
      safe(() => { if (window.wzApply) wzApply(); applyVisual(); if (window.ckApply) ckApply(); applyOffsets(); Object.keys(elementIds).forEach(k => setOffsetStyle(k)); if (window.sqTick) sqTick(); save(); });
      strip.querySelectorAll('.wz-tile').forEach(x => x.classList.toggle('on', x.dataset.id === state.wzLayout));
    };
    row.append(ub); c.append(strip, row);
    const lk = pg.querySelector('.lk-card'); if (lk) lk.after(c); else pg.append(c);
  }
  setInterval(homeCard, 1500); setTimeout(homeCard, 600);

  /* ---------- when it starts ---------- */
  if (state.consentSeen === true && state.qsSeen !== true) { state.qsSeen = true; safe(() => save()); }   // people who already use the program: never by itself
  function boot() {
    if (state.consentSeen !== true) open(false);
    const rr = $('qsRerun'); if (rr) rr.addEventListener('click', e => { e.stopImmediatePropagation(); open(true); }, true);   // "Run again" in SYSTEM opens this wizard
    window.ydQuickStart = () => open(true);
  }
  if (document.readyState === 'loading') document.addEventListener('DOMContentLoaded', boot); else setTimeout(boot, 0);
})();
