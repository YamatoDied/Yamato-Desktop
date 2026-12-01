/* qs.js - Release 1.3 part 37: the wizard grew to 7 steps (name -> needs -> layout -> clock/widgets -> look -> sound/effects -> summary); Classic = the original look
   (clock on top, 4 tiles 2 | gap | 2). Part 35 text follows. QUICK START ("Швидкий старт"). Shown once on the primary monitor right after the first-run notice (consent.js),
   and again on demand from the SYSTEM tab. Three short steps: (1) what do you need, (2) a layout picked for those answers, (3) clock + widgets.
   The language is chosen on the very first screen (consent.js) and can be switched here too.
   What it touches: uiLang, hidden / offsets of the 8 local widgets and of the digital clock group, the clock switches of the current template, clk.h12 / sec / cs / apx.
   What it NEVER touches: weather, AI and chaos widgets (network / opt-in things stay off until the person turns them on), scene, notes.
   Part 37 also sets: the brand label (nick + ' / Desktop', its place or hidden), palette, clock template, spectrum / edge rings, cursor and click effects.
   Placement: the exact offsets cannot be baked in (the bottom row re-flows with the number of visible tiles), so the choice is saved together with a
   plan (state.qsPlan = target places as fractions of the screen), the page reloads, and after the first layout pass the real elements are measured and moved
   to the plan (placePlan). state.qsSeen / state.qsPlan are owned by this file (not in `defaults`, same pattern as consentSeen). */
(function () {
  'use strict';
  if (typeof HOST === 'undefined' || SECONDARY) return;

  const lang = () => (state.uiLang === 'EN') ? 1 : 0;
  const TOP = 110 / 1080, BOT = 652 / 1080, MID = 0.5, CX = c => c / 48;   // slots are given in cells of the 48-column grid (x) and fractions of the height (y)
  const WK = ['notesPanel', 'musicw', 'progressPanel', 'sysPanel', 'timer', 'daily', 'calc', 'pct'];   // the only widgets this screen manages
  const WN = {
    notesPanel: ['Нотатки', 'Notes'], musicw: ['Плеєр', 'Player'], progressPanel: ['Прогрес', 'Progress'], sysPanel: ['Система', 'System'],
    timer: ['Таймер', 'Timer'], daily: ['Задачі', 'Tasks'], calc: ['Калькулятор', 'Calculator'], pct: ['Батарея', 'Battery']
  };
  const PRI = {   // which widgets come first for which need (also the order they take the free places in)
    work:  ['daily', 'timer', 'notesPanel', 'calc', 'progressPanel', 'pct', 'musicw', 'sysPanel'],
    media: ['musicw', 'notesPanel', 'progressPanel', 'timer', 'sysPanel', 'pct', 'daily', 'calc'],
    look:  ['progressPanel', 'musicw', 'notesPanel', 'timer', 'daily', 'pct', 'sysPanel', 'calc']
  };
  /* hero = where the CENTRE of the clock goes ({d: digital, a: analog}, null = where it already stands), slots = top-left corners of the widgets,
     row = the bottom row, centred for however many tiles there are. cs / apx = clock size (digital % / analog px, 0 = automatic). */
  const PRESETS = [
    {id: 'minimal', n: ['Мінімал', 'Minimal'], d: ['Тільки годинник по центру', 'Just the clock in the middle'], cs: 100, apx: 0,
      hero: {d: [.5, MID], a: [.5, MID]}, slots: []},
    {id: 'classic', n: ['Класика', 'Classic'], d: ['Як було: годинник зверху, 4 віджети внизу (2 | пауза | 2)', 'As it was: clock on top, 4 widgets below (2 | gap | 2)'], cs: 100, apx: 0,
      hero: {d: [.5, 231 / 1080], a: [.5, 394 / 1080]}, row: true, rowY: 720 / 1080, cap: 4},
    {id: 'left', n: ['Годинник ліворуч', 'Clock left'], d: ['Великий годинник ліворуч, віджети праворуч', 'Big clock on the left, widgets on the right'], cs: 100, apx: 0,
      hero: {d: [500 / 1920, MID], a: [500 / 1920, MID]}, slots: [[CX(25), TOP], [CX(36), TOP], [CX(25), BOT], [CX(36), BOT]]},
    {id: 'right', n: ['Годинник праворуч', 'Clock right'], d: ['Великий годинник праворуч, віджети ліворуч', 'Big clock on the right, widgets on the left'], cs: 100, apx: 0,
      hero: {d: [1420 / 1920, MID], a: [1420 / 1920, MID]}, slots: [[CX(2), TOP], [CX(13), TOP], [CX(2), BOT], [CX(13), BOT]]},
    {id: 'analog', n: ['Аналоговий', 'Analog'], d: ['Аналоговий годинник по центру, віджети з боків', 'Analog clock in the middle, widgets on the sides'], cs: 100, apx: 0, kind: 'analog',
      hero: {d: [.5, MID], a: [.5, MID]}, slots: [[CX(2), TOP], [CX(36), TOP], [CX(2), BOT], [CX(36), BOT]]},
    {id: 'work', n: ['Робочий', 'Workspace'], d: ['Малий годинник у куті, віджети для роботи зліва', 'Small clock in the corner, work widgets on the left'], cs: 60, apx: 170,
      hero: {d: [230 / 1920, 165 / 1080], a: [200 / 1920, 150 / 1080]}, slots: [[CX(2), 270 / 1080], [CX(13), 270 / 1080], [CX(2), 560 / 1080], [CX(13), 560 / 1080]]}
  ];
  const cap = P => P.row ? P.cap : P.slots.length;

  const TXT = {
    title: ['Швидкий старт', 'Quick start'],
    s0t: ['Привіт! Як тебе звати?', 'Hi! What is your name?'],
    s0p: ['Нік з’явиться в написі на столі. Усе можна змінити пізніше в Налаштуваннях.', 'Your name goes into the label on the desktop. You can change everything later in Settings.'],
    nickL: ['Твій нік', 'Your name'], nickPh: ['Yamato', 'Yamato'],
    prevL: ['Так виглядатиме напис', 'The label will look like this'],
    bposT: ['Де напис?', 'Where is the label?'], bpos: [['Над годинником', 'Above the clock'], ['Внизу по центру', 'Bottom, centred'], ['Без напису', 'No label']],
    s4t: ['Вигляд', 'Look'], palT: ['Кольорова тема', 'Colour theme'], styT: ['Стиль годинника', 'Clock style'], lookT: ['Образ: шпалера + стиль віджетів', 'Look: a wallpaper + a widget style'], lookKeep: ['Без змін', 'Keep as is'], ysT: ['Стиль віджетів', 'Widget style'],
    sty: [['Скляний', 'Glass'], ['Тонкий', 'Thin'], ['Неон', 'Neon'], ['Мінімал', 'Minimal']],
    s5t: ['Звук і ефекти', 'Sound and effects'], s5p: ['Усе це можна точно налаштувати пізніше у вкладках ЗВУК і СТІЛ І МИША.', 'All of this can be fine-tuned later in the SOUND and DESKTOP & MOUSE tabs.'],
    barsT: ['Спектр унизу', 'Spectrum at the bottom'], edgeT: ['Кільця по краях екрана', 'Rings on the screen edges'], onoff: [['Увімк.', 'On'], ['Вимк.', 'Off']],
    curT: ['Ефект за курсором', 'Cursor effect'], cur: [['Без', 'None'], ['Слід', 'Trail'], ['Іскри', 'Sparkles'], ['Кільце', 'Ring']],
    clkT: ['Ефект кліку', 'Click effect'], clk: [['Без', 'None'], ['Хвиля', 'Ripple'], ['Вибух', 'Burst']],
    s6t: ['Підсумок', 'Summary'], s6p: ['Перевір вибір і натисни «Готово». Стіл перезавантажиться й розставить усе сам.', 'Check your choices and press Done. The desktop reloads and places everything for you.'],
    sumName: ['Напис', 'Label'], sumLay: ['Розкладка', 'Layout'], sumClock: ['Годинник', 'Clock'], sumW: ['Віджети', 'Widgets'], sumLook: ['Вигляд', 'Look'], sumFx: ['Звук і ефекти', 'Sound and effects'],
    none: ['немає', 'none'], hrs: [['24 год', '24 h'], ['12 год', '12 h']], secS: [['із секундами', 'with seconds'], ['без секунд', 'no seconds']],
    stepOf: ['Крок {a} з {b}', 'Step {a} of {b}'],
    s1t: ['Що тобі потрібно?', 'What do you need?'],
    s1p: ['Три швидких питання, і я запропоную розкладку столу. Усе можна змінити пізніше в Налаштуваннях.', 'Three quick questions and I will suggest a desktop layout. You can change everything later in Settings.'],
    q1: ['Для чого тобі комп’ютер найчастіше?', 'What do you use the computer for most?'],
    q1a: [['Робота й навчання', 'Work and study'], ['Музика, відео, ігри', 'Music, video, games'], ['Просто хочу гарний стіл', 'I just want a nice desktop']],
    q2: ['Скільки всього має бути на екрані?', 'How much should be on the screen?'],
    q2a: [['Мінімум, чисто', 'As little as possible'], ['Небагато', 'A few things'], ['Багато віджетів', 'Lots of widgets']],
    q3: ['Який годинник до душі?', 'Which clock do you like?'],
    q3a: [['Цифровий', 'Digital'], ['Аналоговий', 'Analog']],
    s2t: ['Обери розкладку', 'Pick a layout'],
    s2p: ['Підібрано за твоїми відповідями. Найкращий збіг позначено.', 'Picked from your answers. The best match is marked.'],
    best: ['Рекомендую', 'Best match'],
    s3t: ['Годинник і віджети', 'Clock and widgets'],
    clockT: ['Годинник', 'Clock'], kinds: [['Цифровий', 'Digital'], ['Аналоговий', 'Analog']],
    hours: [['24 години', '24-hour'], ['12 годин', '12-hour']],
    secs: [['Із секундами', 'With seconds'], ['Без секунд', 'No seconds']],
    wT: ['Віджети', 'Widgets'],
    wP: ['У цій розкладці є місце для {n}. Щоб додати ще один, вимкни котрийсь із вибраних; решту можна додати пізніше кнопкою «Редагування» → «Додати віджет».', 'This layout has room for {n}. To add another one, turn one of the chosen off; the rest can be added later with Edit → Add widget.'],
    wNone: ['Ця розкладка без віджетів: лише годинник.', 'This layout has no widgets: just the clock.'],
    wNet: ['Погоду й інші віджети можна ввімкнути пізніше у вкладці ВІДЖЕТИ.', 'Weather and other widgets can be turned on later in the WIDGETS tab.'],
    wFull: ['місць немає', 'no room left'],
    next: ['Далі', 'Next'], back: ['Назад', 'Back'], done: ['Готово', 'Done'], skip: ['Пропустити', 'Skip'], cancel: ['Скасувати', 'Cancel'],
    working: ['Налаштовую стіл…', 'Setting up your desktop…'],
    sysTitle: ['ШВИДКИЙ СТАРТ', 'QUICK START'],
    sysText: ['Кілька питань про твої потреби й готова розкладка робочого столу: годинник, віджети, мова.', 'A few questions about what you need and a ready desktop layout: clock, widgets, language.'],
    sysBtn: ['ЗАПУСТИТИ ЗНОВУ', 'RUN AGAIN']
  };
  const t = k => TXT[k][lang()];
  const fill = (s, o) => s.replace(/\{(\w+)\}/g, (_, k) => o[k]);

  Object.assign(i18n.UA, {qsSysTitle: TXT.sysTitle[0], qsSysText: TXT.sysText[0], qsSysBtn: TXT.sysBtn[0]});
  Object.assign(i18n.EN, {qsSysTitle: TXT.sysTitle[1], qsSysText: TXT.sysText[1], qsSysBtn: TXT.sysBtn[1]});

  /* ---------- the choice -> state ---------- */
  function ranking(W) {
    const sc = {minimal: 0, classic: 0.5, left: 0, right: 0, analog: 0, work: 0};
    if (W.dens === 'min') sc.minimal += 4;
    if (W.dens === 'mid') { sc.classic += 3; sc.left += 1; sc.right += 1; sc.work += 1; }
    if (W.dens === 'many') { sc.work += 3; sc.analog += 1; sc.classic += 1; sc.left += 1; sc.right += 1; }
    if (W.use === 'work') sc.work += 3;
    if (W.use === 'media') { sc.classic += 1; sc.left += 1; sc.right += 1; }
    if (W.use === 'look') { sc.left += 2; sc.right += 1; sc.minimal += 1; sc.analog += 1; }
    if (W.clock === 'analog') sc.analog += 5;
    return PRESETS.map(p => p.id).sort((a, b) => sc[b] - sc[a] || PRESETS.findIndex(p => p.id === a) - PRESETS.findIndex(p => p.id === b));
  }
  const preset = id => PRESETS.find(p => p.id === id) || PRESETS[1];
  const STD = ['notesPanel', 'musicw', 'progressPanel', 'sysPanel'];   // the original four, in the order they stand in the page
  const order = (W, list) => { const o = (preset(W.preset).id === 'classic') ? STD.concat(PRI[W.use || 'look']) : PRI[W.use || 'look']; return list.slice().sort((a, b) => o.indexOf(a) - o.indexOf(b)); };
  function defaultSel(W, P) {
    const n = Math.min(cap(P), W.dens === 'min' ? 2 : (W.dens === 'many' ? 8 : 3));
    if (P.id === 'classic') return STD.slice(0, W.dens === 'min' ? 2 : 4);
    return PRI[W.use || 'look'].slice(0, n);
  }
  function slotsFor(P, list) {
    if (P.row) {
      const n = list.length, y = P.rowY || BOT;
      if (n === 4) return [2, 13, 25, 36].map(c => [c / 48, y]);   // exactly the original: 4 tiles of 400 px, a gap in the middle
      const start = (48 - (11 * n - 1)) / 2; return list.map((k, i) => [(start + i * 11) / 48, y]);
    }
    return list.map((k, i) => P.slots[i]);
  }

  const nickOf = W => String(W.nick || '').replace(/[<>]/g, '').replace(/\s+/g, ' ').trim().slice(0, 24) || 'Yamato';
  const brandText = W => nickOf(W) + ' / Desktop';
  /* phase 1: write the choice, remember the plan, reload */
  function applyChoice(W) {
    const P = preset(W.preset), list = order(W, W.sel).slice(0, cap(P)), analog = W.kind === 'analog';
    try { sanitize(state); } catch (_) {}   // settle the one-time migrations first (the first one resets the clock switches of a fresh settings file)
    state.uiLang = state.uiLang === 'EN' ? 'EN' : 'UA';
    state.texts = Object.assign({}, state.texts, {brand: brandText(W)});
    state.hidden.brand = W.bpos === 'off';
    if (palettes[W.pal]) state.palette = W.pal;
    if (Number.isInteger(W.tpl) && W.tpl >= 0 && W.tpl < TPL_COUNT) state.tpl = W.tpl;
    state.music = Object.assign({}, state.music, {bars: !!W.bars, edge: !!W.edge});
    state.cx = Object.assign({}, state.cx, {cur: W.cur, clk: W.clk2});
    WK.forEach(k => { state.hidden[k] = !list.includes(k); });
    state.hidden.heroGroup = analog;   // analog only: the (empty) glass card of the digital clock would stay beside the dial, so the whole group is hidden (it still keeps its place)
    ['heroGroup', 'analog', 'bottomGrid', 'brand'].concat(WK).forEach(k => { state.offsets[k] = defaultOffsets[k].slice(); });
    state.clk = Object.assign({}, state.clk, {aon: analog ? 1 : 0, don: analog ? 0 : 1, dateon: analog ? 0 : 1, h12: W.h12 ? 1 : 0, sec: W.sec ? 1 : 0, cs: P.cs, apx: analog ? P.apx : 0});
    const h = P.hero && P.hero[analog ? 'a' : 'd'], pos = slotsFor(P, list);
    const plan = list.map((k, i) => ({k: k, x: pos[i][0], y: pos[i][1]}));
    if (W.bpos !== 'off') {   // the brand label: centred above the clock (it never lands on the icons) or at the bottom
      const hx = h ? h[0] : .5, hy = h ? h[1] : (analog ? 394 / 1080 : 231 / 1080), dial = P.id === 'work' ? P.apx : 320;
      const dy = analog ? dial / 2 + 40 : 182 * P.cs / 200 + 28;
      plan.push(W.bpos === 'bottom' ? {k: 'brand', x: .5, y: 962 / 1080, c: 1} : {k: 'brand', x: hx, y: Math.max(34, hy * 1080 - dy) / 1080, c: 1});
    }
    state.qsPlan = {hk: analog ? 'analog' : 'heroGroup', h: h || null, s: plan};
    try { const LK = window.ydLooks; if (LK && W.look >= 0 && LK.list[W.look]) LK.apply(LK.list[W.look]); } catch (_) {}   // 2.0 stage 4: the chosen look (wallpaper + widget style)
    if (Number.isInteger(W.ys) && W.ys >= 0 && W.ys <= 4) state.ys = W.ys;
    state.qsSeen = true;
    try { sanitize(state); } catch (_) {}
    save();
    veil();
    Promise.resolve(typeof hostFlush === 'function' ? hostFlush() : 0).catch(() => {}).then(() => setTimeout(() => location.reload(), 350));
  }

  /* phase 2 (after the reload): measure the real elements and move them to the plan */
  function veil() {
    if (document.getElementById('ydQsVeil')) return;
    const v = document.createElement('div'); v.id = 'ydQsVeil';
    v.style.cssText = 'position:fixed;inset:0;z-index:2147483640;display:flex;align-items:center;justify-content:center;background:#10171e;color:#eaf0f4;font:600 12px/1 var(--font,system-ui,sans-serif);letter-spacing:.12em;transition:opacity .5s ease';
    v.textContent = t('working');
    document.body.appendChild(v);
  }
  function placePlan() {
    const plan = state.qsPlan; if (!plan) return;
    const vw = innerWidth / 100, vh = innerHeight / 100, r2 = n => Math.round(n * 100) / 100;
    const moveTo = (key, tx, ty, centre) => {
      const e = $(elementIds[key]); if (!e) return;
      const r = e.getBoundingClientRect(); if (!r.width && !r.height) return;
      const o = state.offsets[key] || [0, 0];
      state.offsets[key] = [r2(o[0] + (tx - (centre ? r.left + r.width / 2 : r.left)) / vw), r2(o[1] + (ty - (centre ? r.top + r.height / 2 : r.top)) / vh)];
      setOffsetStyle(key);
    };
    document.body.classList.add('qs-placing');
    for (let pass = 0; pass < 2; pass++) {   // the second pass corrects what the first one moved (e.g. a tile that left the row)
      if (plan.h) moveTo(plan.hk, plan.h[0] * innerWidth, plan.h[1] * innerHeight, true);
      plan.s.forEach(s => moveTo(s.k, s.x * innerWidth, s.y * innerHeight, !!s.c));
    }
    delete state.qsPlan;
    save();
    if (typeof positionChips === 'function' && typeof moveMode !== 'undefined' && moveMode) positionChips();
    requestAnimationFrame(() => document.body.classList.remove('qs-placing'));
  }
  function finishVeil() {
    const v = document.getElementById('ydQsVeil'); if (!v) return;
    v.style.opacity = '0'; setTimeout(() => v.remove(), 600);
  }
  function resumePlan() {
    if (!state.qsPlan) return;
    veil();
    const go = () => setTimeout(() => { try { placePlan(); } catch (e) { try { delete state.qsPlan; save(); } catch (_) {} } finishVeil(); }, 1300);
    if (document.readyState === 'complete') go(); else window.addEventListener('load', go);
  }

  /* ---------- the screen ---------- */
  const css = document.createElement('style');
  css.textContent =
    'body.qs-placing .moveable{transition:none!important}' +
    '#ydQs{position:fixed;inset:0;z-index:2147483590;display:flex;align-items:center;justify-content:center;background:rgba(0,0,0,.72);backdrop-filter:blur(10px);font:13px/1.5 var(--font,system-ui,sans-serif);color:#eaf0f4}' +
    '#ydQs .qs-box{width:min(720px,94vw);max-height:92vh;overflow:auto;background:#10171e;border:1px solid rgba(255,255,255,.13);border-radius:18px;box-shadow:0 25px 80px rgba(0,0,0,.5);padding:24px 26px}' +
    '#ydQs .qs-top{display:flex;align-items:center;justify-content:space-between;gap:12px;margin-bottom:6px}' +
    '#ydQs .qs-step{font-size:11px;letter-spacing:.12em;color:rgba(234,240,244,.55)}' +
    '#ydQs h2{margin:4px 0 6px;font-size:17px;letter-spacing:.03em}' +
    '#ydQs p{margin:0 0 14px;color:rgba(234,240,244,.72)}' +
    '#ydQs .qs-q{margin:14px 0 6px;font-weight:600;color:#bfe0f3}' +
    '#ydQs .qs-row{display:flex;flex-wrap:wrap;gap:8px}' +
    '#ydQs button{font:600 12px var(--font,system-ui,sans-serif);color:#eaf0f4;cursor:pointer;border-radius:10px;border:1px solid rgba(255,255,255,.16);background:rgba(255,255,255,.05);padding:9px 14px;letter-spacing:.04em}' +
    '#ydQs button:hover{background:rgba(255,255,255,.1)}' +
    '#ydQs button.on{border-color:rgba(115,168,212,.7);background:rgba(115,168,212,.22)}' +
    '#ydQs button:disabled{opacity:.35;cursor:default}' +
    '#ydQs .qs-lang{display:flex;gap:4px}#ydQs .qs-lang button{padding:5px 10px}' +
    '#ydQs .qs-foot{display:flex;align-items:center;gap:10px;margin-top:20px}' +
    '#ydQs .qs-foot .sp{flex:1}' +
    '#ydQs .qs-foot .main{padding:12px 22px;border-color:rgba(115,168,212,.5);background:rgba(115,168,212,.18)}' +
    '#ydQs .qs-foot .main:hover{background:rgba(115,168,212,.3)}' +
    '#ydQs .qs-link{border:0;background:none;color:rgba(234,240,244,.55);padding:9px 4px;text-decoration:underline}' +
    '#ydQs .qs-grid{display:grid;grid-template-columns:repeat(3,1fr);gap:10px}' +
    '@media(max-width:640px){#ydQs .qs-grid{grid-template-columns:repeat(2,1fr)}}' +
    '#ydQs .qs-card{display:flex;flex-direction:column;gap:6px;text-align:left;padding:8px;position:relative}' +
    '#ydQs .qs-card b{font-size:12px}#ydQs .qs-card small{font-weight:400;font-size:11px;line-height:1.35;color:rgba(234,240,244,.6)}' +
    '#ydQs .qs-badge{display:inline-block;margin-left:4px;vertical-align:1px;font-size:9px;letter-spacing:.1em;padding:2px 7px;border-radius:99px;background:#73a8d4;color:#10171e}' +
    '#ydQs .qs-th{position:relative;width:100%;aspect-ratio:16/9;border-radius:7px;background:rgba(115,168,212,.07);border:1px solid rgba(255,255,255,.1);overflow:hidden}' +
    '#ydQs .qs-th i{position:absolute;display:block;box-sizing:border-box;border-radius:3px;background:rgba(234,240,244,.28);border:1px solid rgba(234,240,244,.4)}' +
    '#ydQs .qs-th i.c{background:rgba(115,168,212,.55);border-color:rgba(115,168,212,.9);transform:translate(-50%,-50%)}' +
    '#ydQs .qs-th i.a{border-radius:50%;aspect-ratio:1}' +
    '#ydQs .qs-wcount{margin-left:8px;color:rgba(234,240,244,.55);font-weight:400}' +
    '#ydQs .qs-hint{font-size:11.5px;color:rgba(234,240,244,.55);margin:8px 0 0}' +
    '#ydQs .qs-prog{display:flex;gap:5px;margin:8px 0 14px}#ydQs .qs-prog i{flex:1;height:4px;border-radius:3px;background:rgba(255,255,255,.1)}#ydQs .qs-prog i.on{background:#73a8d4}' +
    '#ydQs input.qs-nick{width:100%;box-sizing:border-box;font:600 16px var(--font,system-ui,sans-serif);color:#eaf0f4;background:rgba(255,255,255,.06);border:1px solid rgba(255,255,255,.2);border-radius:10px;padding:11px 14px;outline:none;letter-spacing:.03em}' +
    '#ydQs input.qs-nick:focus{border-color:rgba(115,168,212,.8)}' +
    '#ydQs .qs-prev{margin-top:10px;padding:14px;border-radius:10px;background:rgba(115,168,212,.07);border:1px dashed rgba(255,255,255,.14);text-align:center;font-size:14px;font-weight:600;letter-spacing:.16em;color:rgba(234,240,244,.85)}' +
    '#ydQs .qs-sw{display:flex;flex-wrap:wrap;gap:8px}#ydQs .qs-sw button{display:flex;align-items:center;gap:7px;padding:6px 10px 6px 6px}' +
    '#ydQs .qs-sw i{display:block;width:26px;height:26px;border-radius:7px;border:1px solid rgba(255,255,255,.25)}' +
    '#ydQs .qs-sum{display:grid;grid-template-columns:auto 1fr;gap:7px 16px;margin:6px 0 0;font-size:12.5px}#ydQs .qs-sum dt{color:rgba(234,240,244,.55)}#ydQs .qs-sum dd{margin:0;font-weight:600}';
  document.head.appendChild(css);

  let box = null, W = null, onClose = null;

  function thumb(P, kind, count) {
    const analog = kind === 'analog', h = P.hero && P.hero[analog ? 'a' : 'd'], c = h || [.5, 394 / 1080];
    let html;
    if (analog) { const dpx = (P.id === 'work' ? P.apx : 320); html = '<i class="c a" style="left:' + c[0] * 100 + '%;top:' + c[1] * 100 + '%;width:' + dpx / 19.2 + '%"></i>'; }
    else { const k = P.cs / 100; html = '<i class="c" style="left:' + c[0] * 100 + '%;top:' + c[1] * 100 + '%;width:' + 496 * k / 19.2 + '%;height:' + 182 * k / 10.8 + '%"></i>'; }
    const pos = slotsFor(P, new Array(Math.min(count, cap(P))).fill(0));
    pos.forEach(p => { html += '<i style="left:' + p[0] * 100 + '%;top:' + p[1] * 100 + '%;width:' + 400 / 19.2 + '%;height:' + 194 / 10.8 + '%"></i>'; });
    return '<div class="qs-th">' + html + '</div>';
  }
  const langSw = () => '<div class="qs-lang"><button type="button" data-lang="UA" class="' + (state.uiLang !== 'EN' ? 'on' : '') + '">UA</button><button type="button" data-lang="EN" class="' + (state.uiLang === 'EN' ? 'on' : '') + '">EN</button></div>';
  const seg = (name, opts, cur) => '<div class="qs-row">' + opts.map((o, i) => '<button type="button" data-' + name + '="' + (o.v !== undefined ? o.v : i) + '" class="' + ((o.v !== undefined ? o.v : i) === cur ? 'on' : '') + '">' + o.l + '</button>').join('') + '</div>';

  const S = {hello: 0, need: 1, layout: 2, clock: 3, look: 4, fx: 5, sum: 6}, LAST = 6;
  const PAL = ['Yamato', 'Forest', 'Deep Green', 'Ocean', 'Midnight Blue', 'Neon Cyan', 'Violet', 'Crimson', 'Sakura', 'Sunset', 'Gold', 'Graphite'].map(n => palettes.findIndex(p => p.name === n)).filter(i => i >= 0);   // palettes offered here (indices of `palettes`)
  const onoff = (name, cur) => '<div class="qs-row">' + TXT.onoff.map((a, i) => '<button type="button" data-' + name + '="' + (i ? 0 : 1) + '" class="' + ((cur ? 1 : 0) === (i ? 0 : 1) ? 'on' : '') + '">' + a[lang()] + '</button>').join('') + '</div>';
  const esc = v => String(v).replace(/[&<>"]/g, c => ({'&': '&amp;', '<': '&lt;', '>': '&gt;', '"': '&quot;'}[c]));
  const CURV = [0, 1, 2, 4], CLKV = [0, 1, 2], STYV = [8, 1, 9, 3];

  function summary() {
    const L = lang(), P = preset(W.preset), list = order(W, W.sel).slice(0, cap(P)), row = (k, v) => '<dt>' + t(k) + '</dt><dd>' + v + '</dd>';
    const cur = TXT.cur[CURV.indexOf(W.cur)], clk = TXT.clk[CLKV.indexOf(W.clk2)];
    return '<dl class="qs-sum">' +
      row('sumName', W.bpos === 'off' ? t('none') : esc(brandText(W)) + ' · ' + TXT.bpos[['above', 'bottom', 'off'].indexOf(W.bpos)][L]) +
      row('sumLay', P.n[L]) +
      row('sumClock', TXT.kinds[W.kind === 'analog' ? 1 : 0][L] + ', ' + TXT.hrs[W.h12 ? 1 : 0][L] + ', ' + TXT.secS[W.sec ? 0 : 1][L]) +
      row('sumW', list.length ? list.map(k => WN[k][L]).join(', ') : t('none')) +
      row('sumLook', (window.ydLooks && W.look >= 0 && ydLooks.list[W.look] ? esc(ydLooks.name(ydLooks.list[W.look][2])) + ' · ' + ['Класичний', 'iOS', 'Pixel', 'Nothing', 'Yamato 2.0'][W.ys | 0] : esc((palettes[W.pal] || {}).name || '')) + (W.kind === 'analog' ? '' : ' · ' + (STYV.indexOf(W.tpl) >= 0 ? TXT.sty[STYV.indexOf(W.tpl)][L] : esc((tpls[W.tpl] || [''])[0])))) +
      row('sumFx', [(W.bars ? t('barsT') : ''), (W.edge ? t('edgeT') : ''), (cur && W.cur ? cur[L] : ''), (clk && W.clk2 ? clk[L] : '')].filter(Boolean).join(', ') || t('none')) +
      '</dl><p class="qs-hint">' + t('s6p') + '</p>';
  }

  function render() {
    const L = lang(), P = preset(W.preset);
    let body = '';
    if (W.step === S.hello) {
      body = '<h2>' + t('s0t') + '</h2><p>' + t('s0p') + '</p>' +
        '<div class="qs-q">' + t('nickL') + '</div><input class="qs-nick" id="qsNick" maxlength="24" autocomplete="off" spellcheck="false" placeholder="' + t('nickPh') + '" value="' + esc(W.nick) + '">' +
        '<div class="qs-prev" id="qsPrev">' + esc(brandText(W)) + '</div>' +
        '<div class="qs-q">' + t('bposT') + '</div>' + seg('bpos', TXT.bpos.map((a, i) => ({v: ['above', 'bottom', 'off'][i], l: a[L]})), W.bpos);
    } else if (W.step === S.need) {
      const qa = (key, tq, ta, vals) => '<div class="qs-q">' + t(tq) + '</div>' + seg(key, TXT[ta].map((a, i) => ({v: vals[i], l: a[L]})), W[key]);
      body = '<h2>' + t('s1t') + '</h2><p>' + t('s1p') + '</p>' +
        qa('use', 'q1', 'q1a', ['work', 'media', 'look']) + qa('dens', 'q2', 'q2a', ['min', 'mid', 'many']) + qa('clock', 'q3', 'q3a', ['digital', 'analog']);
    } else if (W.step === S.layout) {
      body = '<h2>' + t('s2t') + '</h2><p>' + t('s2p') + '</p><div class="qs-grid">' + W.rank.map((id, i) => {
        const p = preset(id), k = W.clock === 'analog' || (p.kind === 'analog' && W.clock !== 'digital') ? 'analog' : 'digital';
        return '<button type="button" class="qs-card ' + (W.preset === id ? 'on' : '') + '" data-preset="' + id + '">' + thumb(p, k, defaultSel(W, p).length) + '<b>' + p.n[L] + (i === 0 ? ' <span class="qs-badge">' + t('best') + '</span>' : '') + '</b><small>' + p.d[L] + '</small></button>';
      }).join('') + '</div>';
    } else if (W.step === S.clock) {
      const c = cap(P), full = W.sel.length >= c;
      body = '<h2>' + t('s3t') + '</h2>' +
        '<div class="qs-q">' + t('clockT') + '</div>' + seg('kind', TXT.kinds.map((a, i) => ({v: ['digital', 'analog'][i], l: a[L]})), W.kind) +
        '<div class="qs-row" style="margin-top:8px">' + TXT.hours.map((a, i) => '<button type="button" data-h12="' + i + '" class="' + ((!!i) === W.h12 ? 'on' : '') + '">' + a[L] + '</button>').join('') +
        TXT.secs.map((a, i) => '<button type="button" data-sec="' + i + '" class="' + ((!i) === W.sec ? 'on' : '') + '">' + a[L] + '</button>').join('') + '</div>' +
        '<div class="qs-q">' + t('wT') + (c ? '<span class="qs-wcount">' + W.sel.length + ' / ' + c + '</span>' : '') + '</div>' +
        (c ? '<div class="qs-row">' + PRI[W.use || 'look'].map(k => {
          const on = W.sel.includes(k);
          return '<button type="button" data-w="' + k + '" class="' + (on ? 'on' : '') + '"' + (!on && full ? ' disabled title="' + t('wFull') + '"' : '') + '>' + WN[k][L] + '</button>';
        }).join('') + '</div><p class="qs-hint">' + fill(t('wP'), {n: c}) + '</p>' : '<p class="qs-hint">' + t('wNone') + '</p>') +
        '<p class="qs-hint">' + t('wNet') + '</p>';
    } else if (W.step === S.look) {
      const LK = window.ydLooks, SL = window.ydSceneList || [];   // 2.0 stage 4: the ready looks (looks2.js) instead of the old colour themes
      body = '<h2>' + t('s4t') + '</h2>' +
        (LK ? '<div class="qs-q">' + t('lookT') + '</div><div class="qs-looks">' + LK.list.slice(0, 11).map((x, k) => {
          const i = LK.sceneIdx(x[0]); if (i < 0) return ''; const sc = SL[i];
          return '<button type="button" data-look="' + k + '" class="qs-look ' + (W.look === k ? 'on' : '') + '"><span class="qs-lpv" style="background:' + esc(sc[3]) + '"></span><b>' + esc(LK.name(x[2])) + '</b><small>' + esc(LK.name(x[3])) + '</small></button>';
        }).join('') + '<button type="button" data-look="-1" class="qs-look qs-keep ' + (W.look === -1 ? 'on' : '') + '"><span class="qs-lpv"></span><b>' + t('lookKeep') + '</b><small>&nbsp;</small></button></div>' +
          '<div class="qs-q">' + t('ysT') + '</div>' + seg('ys', [['Класичний', 'Classic'], ['iOS', 'iOS'], ['Pixel', 'Pixel'], ['Nothing', 'Nothing'], ['Yamato 2.0', 'Yamato 2.0']].map((a, i) => ({v: String(i), l: a[L]})), String(W.ys))
        : '<div class="qs-q">' + t('palT') + '</div><div class="qs-sw">' + PAL.concat(PAL.includes(W.pal) ? [] : [W.pal]).filter(i => palettes[i]).map(i => {
          const q = palettes[i]; return '<button type="button" data-pal="' + i + '" class="' + (W.pal === i ? 'on' : '') + '"><i style="background:linear-gradient(135deg,' + q.bg + ' 52%,' + q.accent + ' 52%)"></i>' + q.name + '</button>';
        }).join('') + '</div>') +
        (W.kind === 'analog' ? '' : '<div class="qs-q">' + t('styT') + '</div>' + seg('tpl', TXT.sty.map((a, i) => ({v: String(STYV[i]), l: a[L]})), String(W.tpl)));
    } else if (W.step === S.fx) {
      body = '<h2>' + t('s5t') + '</h2><p>' + t('s5p') + '</p>' +
        '<div class="qs-q">' + t('barsT') + '</div>' + onoff('bars', W.bars) +
        '<div class="qs-q">' + t('edgeT') + '</div>' + onoff('edge', W.edge) +
        '<div class="qs-q">' + t('curT') + '</div>' + seg('cur', TXT.cur.map((a, i) => ({v: String(CURV[i]), l: a[L]})), String(W.cur)) +
        '<div class="qs-q">' + t('clkT') + '</div>' + seg('clk2', TXT.clk.map((a, i) => ({v: String(CLKV[i]), l: a[L]})), String(W.clk2));
    } else {
      body = '<h2>' + t('s6t') + '</h2>' + summary();
    }
    const prog = '<div class="qs-prog">' + [0, 1, 2, 3, 4, 5, 6].map(i => '<i class="' + (i <= W.step ? 'on' : '') + '"></i>').join('') + '</div>';
    box.innerHTML = '<div class="qs-box" role="dialog" aria-modal="true"><div class="qs-top"><span class="qs-step">' + t('title') + ' · ' + fill(t('stepOf'), {a: W.step + 1, b: LAST + 1}) + '</span>' + langSw() + '</div>' + prog + body +
      '<div class="qs-foot">' + (W.step > 0 ? '<button type="button" data-go="back">' + t('back') + '</button>' : '') +
      '<span class="sp"></span><button type="button" class="qs-link" data-go="skip">' + (W.rerun ? t('cancel') : t('skip')) + '</button>' +
      '<button type="button" class="main" data-go="' + (W.step === LAST ? 'done' : 'next') + '">' + (W.step === LAST ? t('done') : t('next')) + '</button></div></div>';
    wire();
  }

  function enter(step) {
    const prev = W.step; W.step = step;
    if (step === S.layout && prev === S.need) { W.rank = ranking(W); W.preset = W.rank[0]; }
    if (step >= S.clock) {
      const P = preset(W.preset);
      if (W.selFor !== W.preset + '|' + W.use + '|' + W.dens) { W.sel = defaultSel(W, P); W.selFor = W.preset + '|' + W.use + '|' + W.dens; }
      if (W.kindFor !== W.preset + '|' + W.clock) { W.kind = (W.clock === 'analog' || (P.kind === 'analog' && W.clock !== 'digital')) ? 'analog' : 'digital'; W.kindFor = W.preset + '|' + W.clock; }
    }
    render();
  }
  function wire() {
    const q = (s, f) => box.querySelectorAll(s).forEach(f);
    q('[data-lang]', b => b.onclick = () => {
      state.uiLang = b.dataset.lang; save();
      try { applyTranslations(); if (typeof renderPickers === 'function') renderPickers(); } catch (_) {}
      render();
    });
    ['use', 'dens', 'clock', 'bpos'].forEach(k => q('[data-' + k + ']', b => b.onclick = () => { W[k] = b.dataset[k]; render(); }));
    q('[data-pal]', b => b.onclick = () => { W.pal = +b.dataset.pal; render(); });
    q('[data-look]', b => b.onclick = () => { W.look = +b.dataset.look; const LK = window.ydLooks; if (LK && W.look >= 0 && LK.list[W.look]) W.ys = LK.list[W.look][1]; render(); });
    q('[data-ys]', b => b.onclick = () => { W.ys = +b.dataset.ys; render(); });
    q('[data-tpl]', b => b.onclick = () => { W.tpl = +b.dataset.tpl; render(); });
    q('[data-bars]', b => b.onclick = () => { W.bars = b.dataset.bars === '1'; render(); });
    q('[data-edge]', b => b.onclick = () => { W.edge = b.dataset.edge === '1'; render(); });
    q('[data-cur]', b => b.onclick = () => { W.cur = +b.dataset.cur; render(); });
    q('[data-clk2]', b => b.onclick = () => { W.clk2 = +b.dataset.clk2; render(); });
    const ni = box.querySelector('#qsNick');
    if (ni) {   // the label preview follows the typing (no re-render: the field keeps focus)
      ni.oninput = () => { W.nick = ni.value; const pv = box.querySelector('#qsPrev'); if (pv) pv.textContent = brandText(W); };
      ni.onkeydown = e => { if (e.key === 'Enter') { e.preventDefault(); enter(S.need); } };
      if (!W.nickFocused) { W.nickFocused = true; setTimeout(() => { try { ni.focus(); ni.select(); } catch (_) {} }, 60); }
    }
    q('[data-preset]', b => b.onclick = () => { W.preset = b.dataset.preset; render(); });
    q('[data-kind]', b => b.onclick = () => { W.kind = b.dataset.kind; render(); });
    q('[data-h12]', b => b.onclick = () => { W.h12 = b.dataset.h12 === '1'; render(); });
    q('[data-sec]', b => b.onclick = () => { W.sec = b.dataset.sec === '0'; render(); });
    q('[data-w]', b => b.onclick = () => {
      const k = b.dataset.w, i = W.sel.indexOf(k);
      if (i >= 0) W.sel.splice(i, 1); else if (W.sel.length < cap(preset(W.preset))) W.sel.push(k);
      render();
    });
    q('[data-go]', b => b.onclick = () => {
      const g = b.dataset.go;
      if (g === 'next') enter(W.step + 1);
      else if (g === 'back') enter(W.step - 1);
      else if (g === 'skip') { close(); if (!W.rerun) { state.qsSeen = true; try { save(); } catch (_) {} } }
      else { close(); applyChoice(W); }
    });
  }
  function close() { if (box) { box.remove(); box = null; } }

  function open(rerun) {
    if (box) return;
    const bm = /^(.*?)\s*\/\s*desktop\s*$/i.exec((state.texts && state.texts.brand) || ''), mu = state.music || {}, cx = state.cx || {};
    W = {step: 0, use: null, dens: null, clock: null, preset: 'classic', rank: PRESETS.map(p => p.id), kind: 'digital', h12: !!(state.clk && state.clk.h12), sec: !(state.clk && state.clk.sec === 0), sel: [], rerun: !!rerun,
      nick: (bm && bm[1] && bm[1].toLowerCase() !== 'yamato') ? bm[1] : '', bpos: (state.hidden && state.hidden.brand) ? 'off' : 'above',
      pal: Number.isInteger(state.palette) ? state.palette : 0, tpl: Number.isInteger(state.tpl) ? state.tpl : 8,
      look: rerun ? -1 : 0, ys: Number.isInteger(state.ys) ? state.ys : 4,
      bars: mu.bars !== false, edge: mu.edge !== false, cur: (cx.cur | 0), clk2: (cx.clk | 0)};
    box = document.createElement('div'); box.id = 'ydQs';
    document.body.appendChild(box);
    render();
  }
  window.ydQuickStart = () => open(true);

  /* ---------- when does it start ---------- */
  if (state.consentSeen === true && state.qsSeen !== true) { state.qsSeen = true; try { save(); } catch (_) {} }   // people who already use the program: never shown by itself
  document.addEventListener('yd-consent-done', () => { if (state.qsSeen !== true) open(false); });
  const rerun = document.getElementById('qsRerun');
  if (rerun) rerun.addEventListener('click', () => open(true));
  applyTranslations();
  resumePlan();
})();
