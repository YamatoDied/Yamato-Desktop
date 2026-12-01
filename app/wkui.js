/* ===========================================================================================================================================
   wkui.js - Release 1.4 part 28: the WORKSHOP tab (EDIT -> МАЙСТЕРНЯ). The engine is wk.js.
   Library (templates, own widgets, import) -> editor (blocks / code, live preview, AI helper) -> slots on the desktop. All texts of widgets are put in as TEXT.
   =========================================================================================================================================== */
(function () {
  'use strict';
  if (typeof state === 'undefined' || !window.ydWk) return;
  const W = window.ydWk, $ = id => document.getElementById(id), UA = () => state.uiLang !== 'EN', L = (u, e) => UA() ? u : e;
  const mk = (tag, cls, txt) => { const e = document.createElement(tag); if (cls) e.className = cls; if (txt != null) e.textContent = txt; return e; };
  const clone = o => JSON.parse(JSON.stringify(o)), nm = o => o.name[UA() ? 0 : 1];
  const WK = () => { if (!state.wk || typeof state.wk !== 'object') state.wk = {v: 1, lib: [], slots: {wk1: '', wk2: '', wk3: '', wk4: ''}}; return state.wk; };
  const persist = () => { if (typeof save === 'function') save(); W.syncAll(); };
  /* part 35: the live pictures of the templates run ONLY while the WORKSHOP page is on screen (the tab is rendered at start-up too, but nothing may listen or fetch then) */
  const OVL = () => document.getElementById('editorOverlay');
  const wkOpen = () => { const p = document.querySelector('.editor-page[data-page="workshop"]'), o = OVL(); return !!(p && p.classList.contains('active') && o && o.classList.contains('open')); };
  const PN = p => W.PERM_NAME[p][UA() ? 0 : 1];

  /* ---------------- ready templates ---------------- */
  const yr = new Date().getFullYear() + 1;
  const B = (t, o) => Object.assign({t}, o);
  const TPL = [
    {id: 'sys', name: ['Система', 'System'], desc: ['Процесор, пам\'ять, відеокарта, диск, мережа і графік', 'CPU, memory, GPU, disk, network and a graph'], item: {name: 'Система', kind: 'blocks', spec: {blocks: [B('bar', {src: 'sys.cpu', label: 'CPU'}), B('spark', {src: 'sys.cpu', label: 'CPU'}), B('bar', {src: 'sys.ram', label: 'RAM'}), B('bar', {src: 'sys.gpu', label: 'GPU'}), B('bar', {src: 'sys.disk', label: 'DISK'}), B('text', {v: '↓ {sys.down}    ↑ {sys.up}', size: 12, tone: 'dim'})]}}},
    {id: 'play', name: ['Плеєр', 'Player'], desc: ['Як стандартний плеєр: обкладинка, час із перемоткою, кнопки, серце, гучність', 'Like the standard player: cover, seekable time line, buttons, heart, volume'], item: {name: 'Плеєр', kind: 'blocks', spec: {blocks: [B('player')]}}},
    {id: 'playmini', name: ['Що грає (міні)', 'Now playing (mini)'], desc: ['Обкладинка, назва, прогрес і три кнопки в ряд', 'Cover, title, progress and three buttons in a row'], item: {name: 'Що грає', kind: 'blocks', spec: {blocks: [B('img', {src: 'media.cover', h: 110, round: 1}), B('text', {v: '{media.title}', size: 16}), B('text', {v: '{media.artist}', size: 12, tone: 'dim'}), B('bar', {src: 'media.progress', label: ''}), B('btn', {label: '⏮', act: 'media.prev'}), B('btn', {label: '⏯', act: 'media.playpause'}), B('btn', {label: '⏭', act: 'media.next'})]}}},
    {id: 'bright', name: ['Яскравість і миша', 'Brightness and mouse'], desc: ['Повзунки яскравості екрана й швидкості миші', 'Sliders for screen brightness and mouse speed'], item: {name: 'Яскравість і миша', kind: 'blocks', spec: {blocks: [B('slider', {label: 'Яскравість екрана', ctl: 'display.brightness'}), B('slider', {label: 'Швидкість миші', ctl: 'mouse.speed'}), B('text', {v: 'Працює лише в програмі. Яскравість: екран ноутбука або зовнішній монітор з DDC/CI (увімкни його в меню монітора)', size: 11, tone: 'dim'})]}}},
    {id: 'clock', name: ['Годинник-міні', 'Mini clock'], desc: ['Великий час, день тижня і дата', 'Big time, weekday and date'], item: {name: 'Годинник', kind: 'blocks', spec: {blocks: [B('big', {src: 'time.hm', size: 56}), B('text', {v: '{time.dow|upper}', size: 14, align: 'c', tone: 'accent'}), B('text', {v: '{time.date}', size: 13, align: 'c', tone: 'dim'}), B('bar', {src: 'time.dayPct', label: 'День'})]}}},
    {id: 'btc', name: ['Курс Bitcoin', 'Bitcoin price'], desc: ['Дані з інтернету (CoinGecko), оновлення раз на 2 хв', 'Data from the internet (CoinGecko), every 2 min'], item: {name: 'Bitcoin', kind: 'blocks', spec: {sources: [{id: 'btc', url: 'https://api.coingecko.com/api/v3/simple/price?ids=bitcoin&vs_currencies=usd', path: 'bitcoin.usd', every: 120}], blocks: [B('big', {src: 'web.btc', fmt: '0', unit: '$', label: 'Bitcoin', size: 40}), B('spark', {src: 'web.btc', label: 'за сесію'})]}}},
    {id: 'count', name: ['Дні до...', 'Countdown'], desc: ['Зворотний відлік до Нового року (дату можна змінити)', 'Countdown to New Year (the date can be changed)'], item: {name: 'Відлік', kind: 'blocks', spec: {blocks: [B('count', {to: yr + '-01-01T00:00', label: 'До Нового року'}), B('bar', {src: 'time.yearPct', label: 'Рік минув'})]}}},
    {id: 'dice', name: ['Кубик', 'Dice'], desc: ['Кинути кубик одним натиском', 'Roll a dice with one press'], item: {name: 'Кубик', kind: 'blocks', spec: {blocks: [B('big', {src: 'rand.dice', size: 72}), B('btn', {label: 'Кинути', act: 'rand.roll'})]}}},
    {id: 'ctl', name: ['Пульт столу', 'Desk remote'], desc: ['Сніг, сховати віджети, гучність і музика кнопками', 'Snow, hide widgets, volume and music buttons'], item: {name: 'Пульт', kind: 'blocks', spec: {blocks: [B('btn', {label: 'Сніг', act: 'snow.toggle'}), B('btn', {label: 'Сховати віджети', act: 'wx.hide'}), B('btn', {label: 'Виділити віджети', act: 'wx.emph'}), B('btn', {label: 'Гучніше', act: 'vol.up'}), B('btn', {label: 'Тихіше', act: 'vol.down'}), B('btn', {label: 'Без звуку', act: 'vol.mute'})]}}},
    {id: 'bat', name: ['Батарея й мережа', 'Battery and network'], desc: ['Заряд ноутбука і чи є інтернет', 'Laptop charge and whether you are online'], item: {name: 'Батарея', kind: 'blocks', spec: {blocks: [B('big', {src: 'bat.pct', fmt: 'pct', size: 44}), B('bar', {src: 'bat.pct', label: 'Заряд', tone: 'ok'}), B('text', {v: 'Заряджається: {bat.charging}', size: 12, tone: 'dim'}), B('text', {v: 'Інтернет: {net.online}', size: 12, tone: 'dim'})]}}},
    {id: 'code1', name: ['Піксельний годинник (код)', 'Pixel clock (code)'], desc: ['Приклад свого коду: HTML + CSS + JS', 'An example of own code: HTML + CSS + JS'], item: {name: 'Код-годинник', kind: 'code', need: [], code: {html: '<div id="t">--:--:--</div><div id="d"></div>', css: '#t{font:700 38px ui-monospace,Consolas,monospace;color:var(--accent);text-align:center;margin-top:18px;letter-spacing:.06em;text-shadow:0 0 12px var(--accent)}#d{text-align:center;opacity:.6;margin-top:6px}', js: 'YD.sub("time.hms", function (v) { document.getElementById("t").textContent = v; });\nYD.sub("time.date", function (v) { document.getElementById("d").textContent = v; });'}}},
    {id: 'code2', name: ['Графік CPU (код)', 'CPU graph (code)'], desc: ['Приклад: канвас і дані системи', 'An example: a canvas and system data'], item: {name: 'Код-графік', kind: 'code', need: ['sys'], code: {html: '<canvas id="c" width="260" height="120"></canvas><div id="v"></div>', css: 'canvas{width:100%;height:120px}#v{text-align:center;font-size:22px;color:var(--accent)}', js: 'var h = [], c = document.getElementById("c"), g = c.getContext("2d");\nYD.sub("sys.cpu", function (v) {\n  if (v === null) return; h.push(v); if (h.length > 60) h.shift();\n  g.clearRect(0, 0, 260, 120); g.beginPath();\n  h.forEach(function (y, i) { var x = i * 260 / 59, yy = 118 - y * 1.16; i ? g.lineTo(x, yy) : g.moveTo(x, yy); });\n  g.strokeStyle = getComputedStyle(document.body).getPropertyValue("--accent") || "#7ab"; g.lineWidth = 2; g.stroke();\n  document.getElementById("v").textContent = Math.round(v) + "%";\n});'}}},
    {id: 'rings', name: ['Кільця системи', 'System rings'], desc: ['Три кільця в один ряд: процесор, пам\'ять, відеокарта', 'Three rings in a row: CPU, memory, GPU'], item: {name: 'Кільця', kind: 'blocks', spec: {blocks: [B('gauge', {src: 'sys.cpu', label: 'CPU', size: 84}), B('gauge', {src: 'sys.ram', label: 'RAM', size: 84, join: 1}), B('gauge', {src: 'sys.gpu', label: 'GPU', size: 84, join: 1, tone: 'ok'}), B('stat', {src: 'sys.disk', label: 'DISK C:', fmt: 'pct'})]}}},
    {id: 'volume', name: ['Гучність', 'Volume'], desc: ['Повзунок гучності плеєра з кнопкою «як було» і вимикачем звуку', 'Player volume slider with a \"back as it was\" button and a mute switch'], item: {name: 'Гучність', kind: 'blocks', spec: {blocks: [B('text', {v: '{media.title}', size: 14}), B('slider', {label: 'Гучність', ctl: 'media.volume'}), B('switch', {label: 'Звук вимкнено', act: 'media.mute', st: 'media.muted'})]}}},
    {id: 'switches', name: ['Перемикачі', 'Switches'], desc: ['Сніг, звук, сховати віджети: вимикачі з видимим станом', 'Snow, sound, hide widgets: switches that show their state'], item: {name: 'Перемикачі', kind: 'blocks', spec: {blocks: [B('switch', {label: 'Сніг', act: 'snow.toggle'}), B('switch', {label: 'Звук плеєра вимкнено', act: 'media.mute', st: 'media.muted'}), B('switch', {label: 'Сховати віджети', act: 'wx.hide'}), B('sep', {}), B('stat', {src: 'net.online', label: 'Інтернет', fmt: 'bool'})]}}},
    {id: 'compact', name: ['Компактний статус', 'Compact status'], desc: ['Рядки «назва ... значення»: час, заряд, процесор, мережа', 'Lines \"name ... value\": time, battery, CPU, network'], item: {name: 'Статус', kind: 'blocks', spec: {blocks: [B('stat', {src: 'time.hms', label: 'Час'}), B('stat', {src: 'bat.pct', label: 'Заряд', fmt: 'pct'}), B('stat', {src: 'sys.cpu', label: 'CPU', fmt: 'pct'}), B('stat', {src: 'sys.down', label: 'Вниз', fmt: 'rate'}), B('stat', {src: 'sys.up', label: 'Вгору', fmt: 'rate'})]}}},
  ];

  /* ---------------- helpers for the forms ---------------- */
  const fld = (label, input) => { const f = mk('label', 'ex-field'); f.append(mk('span', '', label), input); return f; };
  const inp = (val, on, o) => { o = o || {}; const i = mk('input', 'ex-input'); i.type = o.type || 'text'; i.value = val == null ? '' : val; if (o.ph) i.placeholder = o.ph; if (o.min != null) i.min = o.min; if (o.max != null) i.max = o.max; i.oninput = () => on(i.value); return i; };
  const sel = (opts, val, on) => { const s = mk('select'); opts.forEach(o => { if (o.group) { const g = mk('optgroup'); g.label = o.group; o.items.forEach(x => { const op = mk('option', '', x[1]); op.value = x[0]; g.append(op); }); s.append(g); } else { const op = mk('option', '', o[1]); op.value = o[0]; s.append(op); } }); s.value = val; s.onchange = () => on(s.value); return s; };
  const copyText = t => { try { if (navigator.clipboard && navigator.clipboard.writeText) return navigator.clipboard.writeText(t).then(() => true).catch(() => false); } catch (_) {} const a = mk('textarea'); a.value = t; document.body.append(a); a.select(); let ok = false; try { ok = document.execCommand('copy'); } catch (_) {} a.remove(); return Promise.resolve(ok); };
  const say = (u, e) => { if (typeof toast === 'function') toast(L(u, e)); };
  function chOptions(item, withEmpty, only) {
    const groups = [{group: L('Час і сторінка', 'Time and page'), items: W.CH.filter(c => c.id.startsWith('time.') || c.id.startsWith('page.')).map(c => [c.id, c.name[UA() ? 0 : 1]])},
      {group: L('Комп\'ютер', 'Computer'), items: W.CH.filter(c => c.id.startsWith('sys.') || c.id.startsWith('bat.') || c.id === 'mouse.speed' || c.id === 'display.brightness').map(c => [c.id, c.name[UA() ? 0 : 1]])},
      {group: L('Що грає', 'Playing'), items: W.CH.filter(c => c.id.startsWith('media.')).map(c => [c.id, c.name[UA() ? 0 : 1]])},
      {group: L('Інше', 'Other'), items: W.CH.filter(c => c.id === 'net.online' || c.id.startsWith('rand.')).map(c => [c.id, c.name[UA() ? 0 : 1]])}];
    const web = ((item.spec && item.spec.sources) || []).filter(s => s && s.id).map(s => ['web.' + s.id, L('З інтернету: ', 'From the web: ') + s.id]); if (web.length) groups.push({group: L('З інтернету (цього віджета)', 'From the web (this widget)'), items: web});
    return (withEmpty ? [['', L('— не вибрано —', '— none —')]] : []).concat(only ? groups.map(g => ({group: g.group, items: g.items.filter(x => only(x[0]))})).filter(g => g.items.length) : groups);
  }

  /* ---------------- the state of the tab ---------------- */
  let view = 'lib', ed = null, pend = null, shown = '', exportOf = '', sub = '', pick = new Set(), mpick = new Set();
  const root = () => $('wkTabRoot');
  const page = () => { const h = mk('div', 'page-heading'); const d = mk('div'); d.append(mk('h2', '', L('МАЙСТЕРНЯ ВІДЖЕТІВ', 'WIDGET WORKSHOP')), mk('p', '', L('Зроби власний віджет: з блоків, за описом для AI або своїм кодом. Готовий віджет ставиться на стіл у один із чотирьох слотів.', 'Make your own widget: from blocks, from a description for the AI, or with your own code. A ready widget goes to one of four slots on the desktop.'))); h.append(d); return h; };
  const card = title => { const c = mk('div', 'layout-card move-card'); c.append(mk('div', 'card-title', title)); return c; };
  const btn = (t, f, cls) => { const b = mk('button', 'mini-btn ' + (cls || ''), t); b.type = 'button'; b.onclick = f; return b; };

  function render() {
    const r = root(); if (!r) return; r.innerHTML = ''; W.preview(null); W.stopPreviews('tp');
    if (view === 'edit' && ed) { renderEditor(r); return; }
    r.append(page());
    if (pend) r.append(reviewCard());
    if (!sub) sub = WK().lib.length ? 'my' : 'tpl';
    r.append(createCard(), subNav());
    r.append(sub === 'tpl' ? tplCard() : sub === 'slots' ? slotCard() : libCard());
    if (exportOf) r.append(exportCard());
  }

  /* ---------------- the library ---------------- */
  function subNav() {   // one section at a time: nothing is pushed far down the page
    const n = mk('div', 'wk-nav'), lib = WK().lib, on = Object.keys(WK().slots).filter(k => WK().slots[k] && !state.hidden[k]).length;
    [['my', L('Мої віджети', 'My widgets') + ' · ' + lib.length], ['tpl', L('Готові шаблони', 'Templates') + ' · ' + TPL.length], ['slots', L('На столі', 'On the desktop') + ' · ' + on + '/4']].forEach(t => { const b = mk('button', 'wk-navb' + (sub === t[0] ? ' on' : ''), t[1]); b.type = 'button'; b.onclick = () => { sub = t[0]; render(); }; n.append(b); });
    return n;
  }
  function createCard() {
    const c = card(L('СТВОРИТИ', 'CREATE')), row = mk('div', 'wk-btns');
    row.append(btn(L('＋ З блоків', '＋ From blocks'), () => openEditor(newItem('blocks'), true), 'wk-pri'), btn(L('‹/› Свій код', '‹/› Own code'), () => openEditor(newItem('code'), true)), btn(L('✦ Описати для AI', '✦ Describe for the AI'), () => { const it = newItem('blocks'); openEditor(it, true, true); }), btn(L('⇩ Імпорт', '⇩ Import'), () => { importBox(); }));
    c.append(row, mk('div', 'wk-note', L('З блоків: текст, число, смужка, графік, кнопка та інші. Свій код працює в ізольованій пісочниці: він не бачить ні сторінки, ні твоїх файлів.', 'From blocks: text, number, bar, graph, button and more. Your own code runs in an isolated sandbox: it sees neither the page nor your files.')));
    if (shown === 'import') c.append(importForm());
    return c;
  }
  function newItem(kind) { return kind === 'code' ? {id: W.newId(), name: L('Мій код-віджет', 'My code widget'), kind: 'code', au: 1, ok: [], need: [], code: {html: '<div id="t">Hello</div>', css: '#t{font-size:22px;text-align:center;margin-top:30px;color:var(--accent)}', js: 'YD.sub("time.hms", function (v) { document.getElementById("t").textContent = v; });'}} : {id: W.newId(), name: L('Мій віджет', 'My widget'), kind: 'blocks', au: 1, ok: [], spec: {title: '', sources: [], blocks: [{t: 'text', v: L('Привіт! Зараз {time.hms}', 'Hello! It is {time.hms}'), size: 16, align: 'l', tone: 'norm'}]}}; }
  /* picking several things and combining them: ONE bar, redrawn alone (the page does not jump) */
  function pickBar(n, canMerge, hint, onAdd, onMerge, onClear) {
    const bar = mk('div', 'wk-pickbar'), t = mk('span', 'wk-pickn', n ? L('Вибрано: ', 'Selected: ') + n : hint), row = mk('div', 'wk-btns'); row.style.marginTop = '0';
    const m = btn(L('Поєднати в один віджет', 'Combine into one widget'), onMerge, 'wk-pri'); m.disabled = !canMerge;
    if (onAdd) { const a = btn(L('Додати окремо', 'Add separately'), onAdd); a.disabled = !n; row.append(a); }
    const c = btn(L('Скинути', 'Clear'), onClear); c.disabled = !n; row.append(m, c); bar.append(t, row); return bar;
  }
  function combine(parts, from) {   // parts: [{name, spec}] -> the editor opens with the combined widget (nothing is saved until Save)
    const r = W.mergeSpecs(parts, {labels: true}), it = {id: W.newId(), name: parts.map(p => p.name).join(' + ').slice(0, 40), kind: 'blocks', au: 1, ok: [], spec: r.spec};
    if (r.cut) say('Не все помістилося: максимум 40 блоків і 4 джерела з інтернету. Пропущено: ' + r.cut, 'Not everything fits: 40 blocks and 4 web sources at most. Skipped: ' + r.cut);
    else say('Поєднано: ' + parts.length + '. Перевір і збережи', 'Combined: ' + parts.length + '. Check it and save');
    openEditor(it, true);
  }
  function tplCard() {
    const c = card(L('ГОТОВІ ШАБЛОНИ', 'READY TEMPLATES')), g = mk('div', 'wk-grid'); let bar = null;
    const chosen = () => TPL.filter(t => pick.has(t.id));
    const mkBar = () => { const items = chosen(), code = items.some(t => t.item.kind === 'code');
      return pickBar(items.length, items.length >= 2 && !code, L('Познач кілька шаблонів, щоб додати їх або поєднати в один віджет', 'Mark several templates to add them or combine them into one widget'),
        () => { items.forEach(t => { const it = W.cleanItem(Object.assign(clone(t.item), {id: W.newId(), au: 1}), false); it.au = 1; it.ok = W.needOf(it).need; WK().lib.push(it); }); pick.clear(); persist(); sub = 'my'; say('Додано до «Моїх віджетів»: ' + items.length, 'Added to My widgets: ' + items.length); render(); },
        () => { const p = items.map(t => ({name: nm(t), spec: t.item.spec})); pick.clear(); combine(p, 'tpl'); },
        () => { pick.clear(); render(); }); };
    const quick = t => {   // part 35: one press = a widget of its own AND on the desktop in the first free slot
      const it = W.cleanItem(Object.assign(clone(t.item), {id: W.newId(), au: 1}), false); it.au = 1; it.ok = W.needOf(it).need; WK().lib.push(it);
      const sl = WK().slots, free = W.SLOTS.find(k => !sl[k]) || W.SLOTS.find(k => state.hidden && state.hidden[k]);
      if (free) { putInSlot(it.id, free); say('«' + it.name + '» на столі: слот ' + (W.SLOTS.indexOf(free) + 1), '\"' + it.name + '\" is on the desktop: slot ' + (W.SLOTS.indexOf(free) + 1)); }
      else { persist(); say('Усі 4 слоти зайняті. Віджет у «Моїх віджетах»: звільни слот', 'All 4 slots are busy. The widget is in My widgets: free a slot'); render(); }
    };
    TPL.forEach((t, ti) => {
      const b = mk('div', 'wk-tpl' + (pick.has(t.id) ? ' on' : '')); b.tabIndex = 0; b.setAttribute('role', 'button'); b.dataset.tpl = t.id;
      const pvb = mk('div', 'wk-tpl-pv'); if (t.item.kind === 'code') pvb.append(mk('span', 'wk-tpl-code', '</>')); else if (wkOpen()) { const w = mk('div', 'wk-widget wk-pvw'); pvb.append(w); const pit = clone(t.item); pit.spec = W.cleanSpec(pit.spec); pit.au = 1; pit.ok = W.needOf(pit).need.filter(p => p !== 'net'); try { W.preview(w, pit, 'tp' + ti); } catch (_) {} }   // a picture never goes to the internet; it is inert (no focus, no clicks)
      pvb.inert = true;
      const go = btn(L('＋ На стіл', '＋ To desktop'), () => quick(t), 'wk-pri wk-tpl-go'); go.addEventListener('click', e => e.stopPropagation()); go.title = L('Додати у «Мої віджети» і поставити на стіл', 'Add to My widgets and put on the desktop');
      b.append(pvb, mk('b', '', nm(t)), mk('small', '', t.desc[UA() ? 0 : 1]), mk('em', '', t.item.kind === 'code' ? L('код: не поєднується', 'code: cannot be combined') : ''), go);
      const tog = () => { if (pick.has(t.id)) pick.delete(t.id); else pick.add(t.id); b.classList.toggle('on', pick.has(t.id)); const nb = mkBar(); bar.replaceWith(nb); bar = nb; };
      b.onclick = tog; b.onkeydown = e => { if ((e.key === 'Enter' || e.key === ' ') && e.target === b) { e.preventDefault(); tog(); } };
      g.append(b);
    });
    bar = mkBar(); c.append(bar, g, mk('div', 'wk-note', L('Натискай шаблони, щоб їх позначити. «Додати окремо» кладе кожен у «Мої віджети»; «Поєднати» збирає вибрані в один віджет (годинник + система + плеєр...), який відкриється в редакторі.', 'Press templates to mark them. \"Add separately\" puts each into My widgets; \"Combine\" builds the marked ones into ONE widget (clock + system + player...), which opens in the editor.'))); return c;
  }
  function libCard() {
    const c = card(L('МОЇ ВІДЖЕТИ', 'MY WIDGETS')), lib = WK().lib; let bar = null; mpick = new Set([...mpick].filter(id => lib.some(x => x.id === id)));
    const mkBar = () => { const items = lib.filter(x => mpick.has(x.id));
      return pickBar(items.length, items.length >= 2, L('Познач галочкою кілька віджетів «з блоків», щоб поєднати їх в один (оригінали лишаються)', 'Tick several block widgets to combine them into one (the originals stay)'), null,
        () => { const p = items.map(x => ({name: x.name, spec: x.spec})); mpick.clear(); combine(p, 'lib'); }, () => { mpick.clear(); render(); }); };
    if (lib.filter(x => x.kind === 'blocks').length >= 2) { bar = mkBar(); c.append(bar); }
    if (!lib.length) c.append(mk('div', 'wk-note', L('Поки порожньо. Створи віджет або візьми шаблон.', 'Empty for now. Create a widget or take a template.')));
    lib.forEach(it => {
      const row = mk('div', 'wk-row'), top = mk('div', 'wk-top'), n = mk('div', 'wk-nm'), info = W.needOf(it);
      if (bar) { const cb = mk('input', 'wk-cb'); cb.type = 'checkbox'; cb.checked = mpick.has(it.id); cb.disabled = it.kind !== 'blocks'; cb.title = it.kind === 'blocks' ? L('Позначити для поєднання', 'Mark to combine') : L('Код не поєднується', 'Code cannot be combined'); cb.onchange = () => { if (cb.checked) mpick.add(it.id); else mpick.delete(it.id); const nb = mkBar(); bar.replaceWith(nb); bar = nb; }; top.append(cb); }
      n.append(mk('b', '', it.name), mk('small', '', (it.kind === 'code' ? L('свій код', 'own code') : L('з блоків', 'from blocks')) + (info.hosts.length ? ' · ' + info.hosts.join(', ') : '')));
      const slot = Object.keys(WK().slots).find(k => WK().slots[k] === it.id) || '', ss = sel([['', L('не на столі', 'not on the desktop')], ['wk1', L('слот 1', 'slot 1')], ['wk2', L('слот 2', 'slot 2')], ['wk3', L('слот 3', 'slot 3')], ['wk4', L('слот 4', 'slot 4')]], slot, v => putInSlot(it.id, v));
      ss.className = 'wk-sel'; ss.title = L('Де віджет стоїть на столі', 'Where the widget stands on the desktop');
      const onDesk = !!(slot && !state.hidden[slot]), qs = mk('button', 'switch' + (onDesk ? ' on' : ''), ''); qs.type = 'button'; qs.append(mk('i')); qs.setAttribute('role', 'switch'); qs.setAttribute('aria-checked', String(onDesk)); qs.title = onDesk ? L('Вимкнути: прибрати зі столу (віджет лишається у списку)', 'Turn off: take it off the desktop (the widget stays in the list)') : L('Увімкнути: поставити на стіл у вільний слот', 'Turn on: put it on the desktop in a free slot');
      qs.onclick = () => { if (onDesk) putInSlot(it.id, ''); else { const sl = WK().slots, free = slot || W.SLOTS.find(k => !sl[k]) || W.SLOTS.find(k => state.hidden && state.hidden[k]); if (free) putInSlot(it.id, free); else say('Усі 4 слоти зайняті: звільни один', 'All 4 slots are busy: free one'); } };
      top.append(n, qs, ss);
      const acts = mk('div', 'wk-acts');
      acts.append(btn(L('Змінити', 'Edit'), () => openEditor(clone(it), false), 'wk-pri'), btn(L('Копія', 'Copy'), () => { const c2 = clone(it); c2.id = W.newId(); c2.name = (c2.name + ' ' + L('(копія)', '(copy)')).slice(0, 40); WK().lib.push(c2); persist(); render(); }), btn(L('Експорт', 'Export'), () => { exportOf = W.exportText(it); render(); }), btn(L('Видалити', 'Delete'), () => { if (!confirm(L('Видалити віджет «' + it.name + '»?', 'Delete the widget \"' + it.name + '\"?'))) return; WK().lib = WK().lib.filter(x => x.id !== it.id); Object.keys(WK().slots).forEach(k => { if (WK().slots[k] === it.id) { WK().slots[k] = ''; state.hidden[k] = true; } }); if (typeof applyOffsets === 'function') applyOffsets(); persist(); render(); }, 'wk-del'));
      row.append(top);
      if (info.need.length) {
        const pr = mk('div', 'wk-perm'), chips = mk('div', 'wk-chips'); pr.append(mk('small', '', L('Дозволи:', 'Allowed:')));
        info.need.forEach(p => { const ch = mk('button', 'wk-chip' + (W.granted(it, p) ? ' on' : ''), p); ch.type = 'button'; ch.title = PN(p) + ' - ' + (W.granted(it, p) ? L('дозволено', 'allowed') : L('не дозволено', 'not allowed')); ch.onclick = () => { it.ok = it.ok || []; const i = it.ok.indexOf(p); if (i < 0) it.ok.push(p); else it.ok.splice(i, 1); persist(); render(); }; chips.append(ch); });
        pr.append(chips); row.append(pr);
      }
      row.append(acts); c.append(row);
    });
    if (lib.length) c.append(mk('div', 'wk-note', L('Мітки sys / media / net / ctl: що віджет використовує (комп\'ютер, музика, інтернет, зміна речей). Підсвічена мітка = дозволено, натисни, щоб змінити.', 'The marks sys / media / net / ctl show what the widget uses (the computer, music, the internet, changing things). A lit mark = allowed, press to change.')));
    return c;
  }
  function putInSlot(id, slot) {
    const s = WK().slots; Object.keys(s).forEach(k => { if (s[k] === id) { s[k] = ''; state.hidden[k] = true; } });
    if (slot) { s[slot] = id; state.hidden[slot] = false; }
    if (typeof applyOffsets === 'function') applyOffsets(); if (slot) { W.syncAll(); setTimeout(() => { if (W.tidy([slot], true)) persist(); }, 60); }   // a slot that still has its factory place goes to its corner, clear of the clock
    persist(); render();
  }
  function slotCard() {
    const c = card(L('СЛОТИ НА СТОЛІ', 'SLOTS ON THE DESKTOP')), s = WK().slots, g = mk('div', 'wk-slots');
    W.SLOTS.forEach((k, i) => {
      const it = WK().lib.find(x => x.id === s[k]), on = !!(it && !state.hidden[k]), t = mk('div', 'wk-slot' + (on ? ' on' : '') + (it ? '' : ' empty'));
      const n = mk('div', 'wk-nm'); n.append(mk('b', '', L('Слот ', 'Slot ') + (i + 1)), mk('small', '', it ? it.name : L('порожньо: постав віджет у «Мої віджети»', 'empty: put a widget in \"My widgets\"')));
      const sw = mk('button', 'switch' + (on ? ' on' : ''), ''); sw.type = 'button'; sw.append(mk('i')); sw.disabled = !it; sw.title = L('Показати / сховати на столі', 'Show / hide on the desktop'); sw.setAttribute('role', 'switch'); sw.setAttribute('aria-checked', String(on));
      sw.onclick = () => { state.hidden[k] = !state.hidden[k]; if (typeof applyOffsets === 'function') applyOffsets(); persist(); render(); };
      t.append(n, sw); g.append(t);
    });
    const bulk = mk('div', 'wk-btns'), anyOn = W.SLOTS.some(k => s[k] && !state.hidden[k]);
    bulk.append(btn(L('Показати всі', 'Show all'), () => { W.SLOTS.forEach(k => { if (s[k]) state.hidden[k] = false; }); if (typeof applyOffsets === 'function') applyOffsets(); persist(); render(); }), btn(L('Сховати всі', 'Hide all'), () => { W.SLOTS.forEach(k => { if (s[k]) state.hidden[k] = true; }); if (typeof applyOffsets === 'function') applyOffsets(); persist(); render(); }), btn(L('Звільнити всі слоти', 'Empty all slots'), () => { if (!confirm(L('Прибрати всі віджети зі столу? У списку вони залишаться.', 'Take every widget off the desktop? They stay in the list.'))) return; W.SLOTS.forEach(k => { s[k] = ''; state.hidden[k] = true; }); if (typeof applyOffsets === 'function') applyOffsets(); persist(); render(); }, 'wk-del'), btn(L('Розкласти слоти', 'Tidy the slots'), () => { W.syncAll(); W.tidy(W.SLOTS.filter(k => s[k] && !state.hidden[k])); persist(); say('Слоти розкладено по місцях', 'The slots are back in their places'); }));
    c.append(g, bulk, mk('div', 'wk-note', L('Віджет зі слота рухається й змінює розмір, як усі: Редагування на боковій панелі.', 'A widget from a slot moves and resizes like all the others: EDIT → move mode.')));
    return c;
  }
  function exportCard() {
    const c = card(L('КОД ВІДЖЕТА (для друзів)', 'WIDGET CODE (to share)')), t = mk('textarea', 'ex-input wk-ta'); t.value = exportOf; t.readOnly = true; t.onclick = () => t.select();
    c.append(t, mk('div', 'wk-btns'));
    c.lastChild.append(btn(L('Скопіювати', 'Copy'), () => copyText(exportOf).then(ok => say(ok ? 'Скопійовано' : 'Не вдалося скопіювати: виділи й скопіюй вручну', ok ? 'Copied' : 'Could not copy: select and copy by hand'))), btn(L('Закрити', 'Close'), () => { exportOf = ''; render(); }));
    c.append(mk('div', 'wk-note', L('Хто це отримає, побачить, що віджет використовує, і сам вирішить, що йому дозволити.', 'Whoever gets this will see what the widget uses and decide what to allow.'))); return c;
  }

  /* import / AI review: nothing is granted until the user says so */
  function importBox() { shown = shown === 'import' ? '' : 'import'; render(); }
  function importForm() {
    const w = mk('div'), t = mk('textarea', 'ex-input wk-ta'), f = mk('input'); t.placeholder = L('Встав сюди код віджета (YDW1:...)', 'Paste the widget code here (YDW1:...)'); f.type = 'file'; f.accept = '.txt,.ydw,.json';
    f.onchange = () => { const fl = f.files && f.files[0]; if (!fl || fl.size > 300000) return; const rd = new FileReader(); rd.onload = () => { t.value = String(rd.result || ''); }; rd.readAsText(fl); };
    const row = mk('div', 'wk-btns'); row.append(btn(L('Перевірити', 'Check'), () => { const r = W.importText(t.value); if (r.err) { say(r.err === 'big' ? 'Занадто великий файл' : 'Це не код віджета', r.err === 'big' ? 'Too big' : 'This is not a widget code'); return; } pend = {item: r.item, info: r.info, picked: [], from: 'import'}; shown = ''; render(); }));
    w.append(mk('div', 'wk-note', ''), t, f, row); return w;
  }
  function reviewCard() {
    const c = card(pend.from === 'ai' ? L('AI СТВОРИВ ВІДЖЕТ: ПЕРЕВІР', 'THE AI MADE A WIDGET: CHECK IT') : L('ІМПОРТ: ПЕРЕВІР', 'IMPORT: CHECK IT')); c.classList.add('wk-warn');
    const it = pend.item, info = pend.info;
    c.append(mk('div', 'wk-note', L('Віджет «' + it.name + '» (' + (it.kind === 'code' ? 'код' : 'блоки') + ') хоче:', 'The widget "' + it.name + '" (' + it.kind + ') wants to:')));
    if (!info.need.length) c.append(mk('div', 'wk-note', L('Нічого особливого: лише час і дата.', 'Nothing special: only the time and date.')));
    info.need.forEach(p => { const l = mk('label', 'switch-row'); const t = mk('div', 'switch-text'); t.append(mk('b', '', p + ': ' + PN(p)), mk('small', '', p === 'net' && info.hosts.length ? L('звертається до: ', 'talks to: ') + info.hosts.join(', ') : '')); const cb = mk('input'); cb.type = 'checkbox'; cb.checked = pend.picked.includes(p); cb.onchange = () => { const i = pend.picked.indexOf(p); if (cb.checked && i < 0) pend.picked.push(p); else if (!cb.checked && i >= 0) pend.picked.splice(i, 1); }; l.append(t, cb); c.append(l); });
    if (it.kind === 'code') c.append(mk('div', 'wk-note', L('Це код: він виконується в ізольованій пісочниці й бачить лише те, що ти дозволиш. Для «net» він зможе звертатися до будь-яких сайтів.', 'This is code: it runs in an isolated sandbox and sees only what you allow. With "net" it can talk to any website.')));
    const row = mk('div', 'wk-btns'); row.append(btn(L('Додати до бібліотеки', 'Add to the library'), () => { it.ok = pend.picked.slice(); WK().lib.push(it); const p = pend; pend = null; persist(); say('Додано: ' + p.item.name, 'Added: ' + p.item.name); render(); }), btn(L('Змінити перед додаванням', 'Edit first'), () => { const p = pend; pend = null; p.item.ok = p.picked.slice(); openEditor(p.item, true); }), btn(L('Відхилити', 'Reject'), () => { pend = null; render(); }));
    c.append(row); return c;
  }

  /* ---------------- the editor ---------------- */
  function openEditor(item, isNew, aiFirst) { ed = {item, isNew, ai: !!aiFirst, tm: 0}; view = 'edit'; render(); }
  let pvT = 0;
  function pv() {
    clearTimeout(pvT); pvT = setTimeout(() => {
      const box = $('wkPrev'); if (!box || !ed) return; const it = clone(ed.item); if (it.kind === 'blocks') it.spec = W.cleanSpec(it.spec); const need = W.needOf(it).need;
      it.ok = it.au ? need : (it.ok || []).filter(p => need.includes(p)); W.preview(box, it);
    }, 250);
  }
  function renderEditor(r) {
    const it = ed.item, sp = it.kind === 'blocks' ? (it.spec = it.spec || {title: '', sources: [], blocks: []}) : null;
    const top = card(L('РЕДАКТОР: ', 'EDITOR: ') + (it.kind === 'code' ? L('КОД', 'CODE') : L('БЛОКИ', 'BLOCKS'))), nrow = mk('div', 'wk-cols');
    nrow.append(fld(L('Назва віджета', 'Widget name'), inp(it.name, v => { it.name = v.slice(0, 40); pv(); }, {ph: L('Назва', 'Name')})));
    const bt = mk('div', 'wk-btns'); bt.append(btn(L('Зберегти', 'Save'), saveEd), btn(L('Скасувати', 'Cancel'), () => { view = 'lib'; ed = null; render(); }));
    top.append(nrow, bt);
    const pc = card(L('ПОПЕРЕДНІЙ ПЕРЕГЛЯД', 'PREVIEW')), pb = mk('div', 'wk-prevbox'), box = mk('div', 'wk-widget'); box.id = 'wkPrev'; pb.append(box); pc.append(pb, mk('div', 'wk-note', L('Так віджет виглядатиме на столі (кнопки й повзунки в перегляді теж працюють, якщо дозволено).', 'This is how the widget will look on the desktop (buttons and sliders work here too when allowed).')));
    const grid = mk('div', 'wk-edgrid'), left = mk('div', 'wk-edl'), right = mk('div', 'wk-edr');   // part 35: preview + name + Save stay on the left (sticky), the long list of blocks is on the right
    left.append(top, pc);
    if (it.kind === 'blocks') right.append(blocksCard(sp), lookCard(it), sourcesCard(sp), insertCard(sp), aiCard()); else right.append(codeCard(it), lookCard(it), aiCard());   // the thing you edit most (blocks / code) comes first, the helpers below
    grid.append(left, right); r.append(page(), grid);
    pv();
  }
  /* part 36: LOOK of the widget (skin, accent colour, corners, background, header, text size): saved with the widget, the preview shows it at once */
  function lookCard(it) {
    const c = card(L('ВИГЛЯД ВІДЖЕТА', 'WIDGET LOOK')), lk = () => (it.look = it.look && typeof it.look === 'object' ? it.look : {});
    const done = () => { const k = W.cleanLook(it.look); if (Object.keys(k).length) it.look = k; else delete it.look; pv(); };
    const SK = [['', L('Скло (як усі)', 'Glass (as all)')], ['1', L('Суцільний', 'Solid')], ['2', L('Контур', 'Outline')], ['3', L('Мінімал', 'Minimal')], ['4', L('Неон', 'Neon')], ['5', L('Папір', 'Paper')], ['6', L('Терміна', 'Terminal')]];
    const chips = mk('div', 'wk-skins'); const cur = () => String((it.look && it.look.sk) || '');
    SK.forEach(([v, n]) => { const b = mk('button', 'wk-skin' + (cur() === v ? ' on' : ''), n); b.type = 'button'; b.dataset.sk = v || '0'; b.onclick = () => { if (v) lk().sk = +v; else delete lk().sk; chips.querySelectorAll('.wk-skin').forEach(x => x.classList.toggle('on', x === b)); done(); }; chips.append(b); });
    c.append(chips);
    const row = mk('div', 'wk-cols'), rng = (label, key, lo, hi, def, unit, off) => { const w = mk('label', 'ex-field wk-lk'), v = mk('span', 'wk-lkv'), r = mk('input', 'tw-range'); r.type = 'range'; r.min = lo; r.max = hi; const cur = () => it.look && it.look[key] !== undefined ? it.look[key] : def; const fillR = () => { const p = (r.value - lo) / (hi - lo); r.style.setProperty('--pn', String(p)); r.style.setProperty('--p', p * 100 + '%'); v.textContent = (+r.value === off ? L('авто', 'auto') : r.value + unit); }; r.value = cur(); fillR(); r.oninput = () => { fillR(); if (+r.value === def) delete lk()[key]; else lk()[key] = +r.value; done(); }; const h = mk('span', ''); h.append(mk('span', '', label), v); w.append(h, r); return w; };
    row.append(rng(L('Закруглення', 'Corners'), 'r', 0, 44, 22, 'px', -1), rng(L('Фон (прозорість)', 'Background'), 'op', 15, 100, 100, '%', 100), rng(L('Розмір тексту', 'Text size'), 'sc', 80, 140, 100, '%', 100));
    const ac = mk('input'); ac.type = 'color'; ac.value = (it.look && it.look.ac) || '#7da7de'; ac.oninput = () => { lk().ac = ac.value; done(); };
    const acRow = mk('div', 'wk-acrow'); const sw = ['#7da7de', '#7ad7a0', '#e0a458', '#e07a7a', '#b68cf0', '#5fd0d6', '#f2f2f2'].map(h => { const b = mk('button', 'wk-sw'); b.type = 'button'; b.style.background = h; b.title = h; b.onclick = () => { lk().ac = h; ac.value = h; done(); }; return b; });
    const auto = btn(L('Колір теми', 'Theme colour'), () => { delete lk().ac; done(); });
    acRow.append(mk('span', '', L('Колір акценту', 'Accent colour')), ...sw, ac, auto);
    const hd = mk('label', 'wk-join'), hc = mk('input'); hc.type = 'checkbox'; hc.checked = !(it.look && it.look.hd === 0); hc.onchange = () => { if (hc.checked) delete lk().hd; else lk().hd = 0; done(); }; hd.append(hc, mk('span', '', L('Показувати заголовок віджета', 'Show the widget title bar')));
    c.append(row, acRow, hd, btn(L('Скинути вигляд', 'Reset the look'), () => { delete it.look; render(); pv(); }));
    return c;
  }
  function insertCard(sp) {   // add the blocks of a ready template / another own widget to THIS widget
    const c = card(L('ДОДАТИ ГОТОВЕ ДО ЦЬОГО ВІДЖЕТА', 'ADD SOMETHING READY TO THIS WIDGET')), row = mk('div', 'wk-btns');
    const opts = [{group: L('Готові шаблони', 'Templates'), items: TPL.filter(t => t.item.kind === 'blocks').map(t => ['t:' + t.id, nm(t)])}], mine = WK().lib.filter(x => x.kind === 'blocks' && x.id !== ed.item.id);
    if (mine.length) opts.push({group: L('Мої віджети', 'My widgets'), items: mine.map(x => ['l:' + x.id, x.name])});
    let val = opts[0].items[0][0]; const s = sel(opts, val, v => { val = v; }); s.className = 'wk-sel';
    row.append(s, btn(L('＋ Додати блоки', '＋ Add the blocks'), () => {
      const src = val.startsWith('t:') ? TPL.find(t => 't:' + t.id === val) : null, own = val.startsWith('l:') ? mine.find(x => 'l:' + x.id === val) : null, part = src ? {name: nm(src), spec: src.item.spec} : own ? {name: own.name, spec: own.spec} : null; if (!part) return;
      const r = W.mergeSpecs([{name: '', spec: sp, label: false}, Object.assign({label: true}, part)], {});
      ed.item.spec = r.spec; if (r.cut) say('Не все помістилося (40 блоків, 4 джерела). Пропущено: ' + r.cut, 'Not everything fits (40 blocks, 4 sources). Skipped: ' + r.cut); render();
    }, 'wk-pri'));
    c.append(row, mk('div', 'wk-note', L('Блоки додаються вниз, з розділювачем і підписом. Так можна скласти, наприклад, годинник + систему + плеєр в одному віджеті.', 'The blocks are added at the bottom, with a divider and a label. That is how you build, for example, a clock + system + player in one widget.'))); return c;
  }
  function saveEd() {
    const it = ed.item, c = W.cleanItem(it, true); if (!c) return; c.au = it.au ? 1 : 0; const need = W.needOf(c).need; c.ok = c.au ? need : (it.ok || []).filter(p => need.includes(p));
    const lib = WK().lib, i = lib.findIndex(x => x.id === c.id); if (i >= 0) lib[i] = c; else lib.push(c);
    persist(); view = 'lib'; ed = null; say('Збережено: ' + c.name, 'Saved: ' + c.name); render();
  }

  /* blocks */
  const BLK = {text: ['Текст', 'Text'], big: ['Велике число', 'Big number'], bar: ['Смужка', 'Bar'], spark: ['Графік', 'Graph'], img: ['Картинка', 'Picture'], btn: ['Кнопка', 'Button'], slider: ['Повзунок', 'Slider'], count: ['Відлік до дати', 'Countdown'], player: ['Плеєр', 'Player'], sep: ['Роздільник', 'Divider'], gauge: ['Кільце', 'Ring gauge'], stat: ['Рядок значення', 'Value line'], switch: ['Перемикач', 'Switch']};
  const TONE = () => [['norm', L('звичайний', 'normal')], ['dim', L('тьмяний', 'dim')], ['accent', L('акцентний', 'accent')], ['warn', L('попередження', 'warning')], ['ok', L('добре', 'good')]];
  const FMT = () => [['', L('авто', 'auto')], ['0', '0'], ['1', '0.0'], ['2', '0.00'], ['pct', '%'], ['rate', L('швидкість', 'rate')], ['dur', L('час (м:с)', 'time (m:s)')], ['gb', L('ГБ', 'GB')], ['upper', L('ВЕЛИКІ', 'UPPER')], ['lower', L('малі', 'lower')], ['bool', L('так/ні', 'yes/no')], ['k', '1.2k']];
  function blocksCard(sp) {
    const c = card(L('БЛОКИ', 'BLOCKS')), list = mk('div');
    const redraw = () => { const nc = blocksCard(sp); c.replaceWith(nc); pv(); };
    sp.blocks.forEach((b, i) => {
      const bx = mk('div', 'wk-blk'), h = mk('div', 'wk-blk-h'), ctl = mk('div', 'wk-btns'); ctl.style.marginTop = '0';
      h.append(mk('b', '', (i + 1) + '. ' + BLK[b.t][UA() ? 0 : 1].toUpperCase()), ctl);
      ctl.append(btn('↑', () => { if (i > 0) { sp.blocks.splice(i - 1, 0, sp.blocks.splice(i, 1)[0]); redraw(); } }), btn('↓', () => { if (i < sp.blocks.length - 1) { sp.blocks.splice(i + 1, 0, sp.blocks.splice(i, 1)[0]); redraw(); } }), btn(L('Копія', 'Copy'), () => { sp.blocks.splice(i + 1, 0, clone(b)); redraw(); }), btn('✕', () => { sp.blocks.splice(i, 1); redraw(); }));
      bx.append(h, blockForm(b, sp)); list.append(bx);
    });
    const add = mk('div', 'wk-btns'); Object.keys(BLK).forEach(t => add.append(btn('＋ ' + BLK[t][UA() ? 0 : 1], () => { if (sp.blocks.length >= 40) return; sp.blocks.push(defBlock(t)); redraw(); })));
    c.append(list, mk('div', 'wk-note', L('Додати блок:', 'Add a block:')), add, mk('div', 'wk-note', L('У тексті можна вставляти дані так: {sys.cpu|pct} або {time.hms}. Формати: 0, 1, 2 (знаки), pct, rate, dur, gb, upper, lower, bool, k.', 'In a text you can insert data like {sys.cpu|pct} or {time.hms}. Formats: 0, 1, 2 (decimals), pct, rate, dur, gb, upper, lower, bool, k.')));
    return c;
  }
  function defBlock(t) { return {text: {t, v: '{time.hms}', size: 16, align: 'l', tone: 'norm'}, big: {t, src: 'sys.cpu', fmt: 'pct', unit: '', label: 'CPU', size: 36, tone: 'accent'}, bar: {t, src: 'sys.ram', max: 100, label: 'RAM', fmt: '', tone: 'accent'}, spark: {t, src: 'sys.cpu', n: 60, label: 'CPU', tone: 'accent'}, img: {t, src: 'media.cover', url: '', h: 120, fit: 'cover', round: 1}, btn: {t, label: L('Сніг', 'Snow'), act: 'snow.toggle', arg: null}, slider: {t, label: L('Яскравість', 'Brightness'), ctl: 'display.brightness'}, count: {t, to: yr + '-01-01T00:00', label: L('До Нового року', 'To New Year')}, sep: {t}, player: {t, cover: 1, skip: 1, fav: 1, vol: 1}, gauge: {t, src: 'sys.cpu', max: 100, label: 'CPU', fmt: 'pct', size: 96, tone: 'accent'}, stat: {t, src: 'sys.ram', label: 'RAM', fmt: 'pct', unit: '', tone: 'norm'}, switch: {t, label: L('Звук вимкнено', 'Muted'), act: 'media.mute', arg: null, st: 'media.muted'}}[t]; }
  function blockForm(b, sp) {
    const w = mk('div'), row = mk('div', 'wk-cols'), P = () => pv(), item = ed.item;
    const set = (k, conv) => v => { b[k] = conv ? conv(v) : v; P(); };
    const num = (k, lo, hi) => v => { const n = Number(v); b[k] = Number.isFinite(n) ? Math.max(lo, Math.min(hi, n)) : lo; P(); };
    const chSel = (k, only) => fld(L('Дані', 'Data'), sel(chOptions(item, true, only), b[k] || '', v => { b[k] = v; P(); }));
    const t = b.t;
    if (t === 'text') {
      const ta = mk('textarea', 'ex-input wk-ta'); ta.value = b.v || ''; ta.rows = 2; ta.oninput = () => { b.v = ta.value.slice(0, 240); P(); };
      const ins = sel([['', L('+ вставити дані...', '+ insert data...')]].concat(chOptions(item, false)), '', v => { if (!v) return; const pos = ta.selectionStart == null ? ta.value.length : ta.selectionStart; ta.value = ta.value.slice(0, pos) + '{' + v + '}' + ta.value.slice(pos); b.v = ta.value.slice(0, 240); ins.value = ''; P(); });
      w.append(ta, row); row.append(fld(L('Вставити дані', 'Insert data'), ins), fld(L('Розмір', 'Size'), inp(b.size, num('size', 10, 44), {type: 'number', min: 10, max: 44})), fld(L('Вирівнювання', 'Align'), sel([['l', L('ліворуч', 'left')], ['c', L('по центру', 'centre')], ['r', L('праворуч', 'right')]], b.align, set('align'))), fld(L('Колір', 'Tone'), sel(TONE(), b.tone, set('tone'))));
    } else if (t === 'big') row.append(chSel('src'), fld(L('Формат', 'Format'), sel(FMT(), b.fmt || '', set('fmt'))), fld(L('Одиниця', 'Unit'), inp(b.unit, set('unit'))), fld(L('Підпис', 'Label'), inp(b.label, set('label'))), fld(L('Розмір', 'Size'), inp(b.size, num('size', 20, 72), {type: 'number', min: 20, max: 72})), fld(L('Колір', 'Tone'), sel(TONE(), b.tone, set('tone'))));
    else if (t === 'bar') row.append(chSel('src'), fld(L('Максимум', 'Maximum'), inp(b.max, num('max', 1, 1e9), {type: 'number'})), fld(L('Підпис', 'Label'), inp(b.label, set('label'))), fld(L('Формат', 'Format'), sel(FMT(), b.fmt || '', set('fmt'))), fld(L('Колір', 'Tone'), sel(TONE(), b.tone, set('tone'))));
    else if (t === 'spark') row.append(chSel('src'), fld(L('Точок', 'Points'), inp(b.n, num('n', 10, 120), {type: 'number', min: 10, max: 120})), fld(L('Підпис', 'Label'), inp(b.label, set('label'))), fld(L('Колір', 'Tone'), sel(TONE(), b.tone, set('tone'))));
    else if (t === 'img') row.append(fld(L('Дані', 'Data'), sel(chOptions(item, true, id => id === 'media.cover'), b.src || '', v => { b.src = v; P(); })), fld(L('Або посилання (https://)', 'Or a link (https://)'), inp(b.url, set('url'), {ph: 'https://...'})), fld(L('Висота', 'Height'), inp(b.h, num('h', 30, 320), {type: 'number', min: 30, max: 320})), fld(L('Вписати', 'Fit'), sel([['cover', L('заповнити', 'cover')], ['contain', L('вмістити', 'contain')]], b.fit, set('fit'))), fld(L('Закруглити', 'Round'), sel([['1', L('так', 'yes')], ['0', L('ні', 'no')]], b.round ? '1' : '0', v => { b.round = v === '1' ? 1 : 0; P(); })));
    else if (t === 'btn') { const acts = Object.keys(W.ACT).map(k => [k, W.ACT[k].name[UA() ? 0 : 1]]); row.append(fld(L('Напис', 'Label'), inp(b.label, set('label'))), fld(L('Дія', 'Action'), sel(acts, b.act || 'snow.toggle', v => { b.act = v; if (W.ACT[v].arg) b.arg = W.ACT[v].arg[0] + Math.round((W.ACT[v].arg[1] - W.ACT[v].arg[0]) / 2); else b.arg = null; redrawBlock(); })), W.ACT[b.act] && W.ACT[b.act].arg ? fld(L('Значення', 'Value'), inp(b.arg, set('arg', v => v === '' ? null : Number(v)), {type: 'number'})) : mk('span')); }
    else if (t === 'slider') row.append(fld(L('Напис', 'Label'), inp(b.label, set('label'))), fld(L('Що змінює', 'What it changes'), sel([['display.brightness', L('яскравість екрана', 'screen brightness')], ['mouse.speed', L('швидкість миші', 'mouse speed')], ['media.volume', L('гучність плеєра', 'player volume')]], b.ctl, set('ctl'))));
    else if (t === 'player') { const yn = (k, lab) => fld(lab, sel([['1', L('так', 'yes')], ['0', L('ні', 'no')]], b[k] === 0 ? '0' : '1', v => { b[k] = v === '1' ? 1 : 0; P(); })); row.append(yn('cover', L('Обкладинка', 'Cover')), yn('skip', L('Кнопки ±10 с', '±10 s buttons')), yn('fav', L('Серце (в плейлист)', 'Heart (playlist)')), yn('vol', L('Гучність', 'Volume'))); }
    else if (t === 'gauge') row.append(chSel('src'), fld(L('Максимум', 'Maximum'), inp(b.max, num('max', 1, 1e9), {type: 'number'})), fld(L('Підпис', 'Label'), inp(b.label, set('label'))), fld(L('Формат', 'Format'), sel(FMT(), b.fmt || '', set('fmt'))), fld(L('Розмір кільця', 'Ring size'), inp(b.size, num('size', 60, 170), {type: 'number', min: 60, max: 170})), fld(L('Колір', 'Tone'), sel(TONE(), b.tone, set('tone'))));
    else if (t === 'stat') row.append(chSel('src'), fld(L('Підпис', 'Label'), inp(b.label, set('label'))), fld(L('Формат', 'Format'), sel(FMT(), b.fmt || '', set('fmt'))), fld(L('Одиниця', 'Unit'), inp(b.unit, set('unit'))), fld(L('Колір', 'Tone'), sel(TONE(), b.tone, set('tone'))));
    else if (t === 'switch') { const acts = Object.keys(W.ACT).map(k => [k, W.ACT[k].name[UA() ? 0 : 1]]); row.append(fld(L('Напис', 'Label'), inp(b.label, set('label'))), fld(L('Дія при натисканні', 'Action when pressed'), sel(acts, b.act || 'media.mute', v => { b.act = v; if (W.ACT[v].arg) b.arg = W.ACT[v].arg[0] + Math.round((W.ACT[v].arg[1] - W.ACT[v].arg[0]) / 2); else b.arg = null; redrawBlock(); })), W.ACT[b.act] && W.ACT[b.act].arg ? fld(L('Значення', 'Value'), inp(b.arg, set('arg', v => v === '' ? null : Number(v)), {type: 'number'})) : mk('span'), fld(L('Звідки знати, що увімкнено', 'Where "on" comes from'), sel(chOptions(item, true, id => /^(media\.(playing|muted)|net\.online|bat\.(charging|ac))$/.test(id) || (W.CH.find(c => c[0] === id) || [])[3] === 'bool'), b.st || '', v => { b.st = v; P(); }))); }
    else if (t === 'count') row.append(fld(L('До дати', 'Until'), inp(b.to, set('to'), {type: 'datetime-local'})), fld(L('Підпис', 'Label'), inp(b.label, set('label'))));
    if (t !== 'btn' && t !== 'sep' && sp.blocks.indexOf(b) > 0) { const jf = mk('label', 'wk-join'), cb = mk('input'); cb.type = 'checkbox'; cb.checked = !!b.join; cb.onchange = () => { if (cb.checked) b.join = 1; else delete b.join; P(); }; jf.append(cb, mk('span', '', L('в один ряд із блоком вище', 'in one row with the block above'))); w.append(row, jf); return w; }
    w.append(row); return w;
    function redrawBlock() { render(); }   // a block changed its shape (a button action with a value): the editor is drawn again
  }
  function sourcesCard(sp) {
    const c = card(L('ДАНІ З ІНТЕРНЕТУ', 'DATA FROM THE INTERNET')); sp.sources = sp.sources || [];
    const redraw = () => { render(); };
    sp.sources.forEach((s, i) => {
      const bx = mk('div', 'wk-blk'), row = mk('div', 'wk-cols'), out = mk('div', 'wk-note', '');
      row.append(fld(L('Ім\'я (a-z, 0-9, _)', 'Name (a-z, 0-9, _)'), inp(s.id, v => { s.id = v.toLowerCase().replace(/[^a-z0-9_]/g, '').slice(0, 16); pv(); })), fld(L('Посилання на JSON (https://)', 'Link to JSON (https://)'), inp(s.url, v => { s.url = v; pv(); }, {ph: 'https://api...'})), fld(L('Шлях до значення (a.b[0].c)', 'Path to the value (a.b[0].c)'), inp(s.path, v => { s.path = v; pv(); })), fld(L('Раз на (с)', 'Every (s)'), inp(s.every, v => { s.every = Math.max(10, Math.min(3600, Number(v) || 60)); pv(); }, {type: 'number', min: 10, max: 3600})));
      const bt = mk('div', 'wk-btns'); bt.append(btn(L('Перевірити', 'Test'), () => { out.textContent = L('Запит...', 'Asking...'); const u = String(s.url || ''); if (!/^https:\/\//.test(u)) { out.textContent = L('Потрібне посилання https://', 'An https:// link is needed'); return; } fetch(u, {credentials: 'omit', referrerPolicy: 'no-referrer'}).then(r => r.json()).then(j => { let v = j; String(s.path || '').split(/[.\[\]]+/).filter(Boolean).forEach(p => { v = (v !== null && typeof v === 'object' && p in v) ? v[p] : undefined; }); out.textContent = v === undefined ? L('Відповідь є, але за цим шляхом нічого нема. Початок відповіді: ', 'The answer came but nothing is at that path. Start of the answer: ') + JSON.stringify(j).slice(0, 160) : L('Значення: ', 'Value: ') + String(typeof v === 'object' ? JSON.stringify(v) : v).slice(0, 120); }).catch(() => { out.textContent = L('Не вдалося: сайт не відповів або не дозволяє читати дані з іншої сторінки (CORS)', 'Failed: the site did not answer or does not allow reading from another page (CORS)'); }); }), btn(L('Видалити', 'Remove'), () => { sp.sources.splice(i, 1); redraw(); }));
      bx.append(row, bt, out); c.append(bx);
    });
    c.append(mk('div', 'wk-btns')); c.lastChild.append(btn(L('＋ Додати джерело', '＋ Add a source'), () => { if (sp.sources.length >= 4) return; sp.sources.push({id: 'src' + (sp.sources.length + 1), url: '', path: '', every: 60}); redraw(); }));
    c.append(mk('div', 'wk-note', L('Значення з джерела з\'являється в списку «Дані» як «З інтернету: ім\'я». Сайт має віддавати JSON і дозволяти читання (CORS). Віджет робить запити, лише поки стоїть на столі.', 'A value from a source shows up in the "Data" list as "From the web: name". The site must give JSON and allow reading (CORS). The widget makes requests only while it is on the desktop.')));
    return c;
  }

  /* code */
  function codeCard(it) {
    const c = card(L('КОД ВІДЖЕТА', 'WIDGET CODE')); it.code = it.code || {html: '', css: '', js: ''}; it.need = it.need || [];
    [['html', 'HTML'], ['css', 'CSS'], ['js', 'JavaScript']].forEach(([k, lab]) => { const ta = mk('textarea', 'ex-input wk-ta code'); ta.value = it.code[k] || ''; ta.spellcheck = false; ta.oninput = () => { it.code[k] = ta.value.slice(0, 60000); pv(); }; ta.onkeydown = e => { if (e.key === 'Tab') { e.preventDefault(); const p = ta.selectionStart; ta.value = ta.value.slice(0, p) + '  ' + ta.value.slice(ta.selectionEnd); ta.selectionStart = ta.selectionEnd = p + 2; ta.oninput(); } }; c.append(mk('div', 'wk-note', lab), ta); });
    const pr = mk('div', 'wk-chips'); pr.style.marginTop = '10px'; W.PERMS.forEach(p => { const ch = mk('button', 'wk-chip' + (it.need.includes(p) ? ' on' : ''), p); ch.type = 'button'; ch.title = PN(p); ch.onclick = () => { const i = it.need.indexOf(p); if (i < 0) it.need.push(p); else it.need.splice(i, 1); ch.classList.toggle('on'); pv(); }; pr.append(ch); });
    c.append(mk('div', 'wk-note', L('Що віджету дозволено (його власний код сам не може цього обійти):', 'What the widget may use (its own code cannot get around this):')), pr);
    const d = mk('details'); d.append(mk('summary', '', L('Довідка: що вміє YD у твоєму коді', 'Help: what YD can do in your code')));
    const pre = mk('pre', 'wk-note'); pre.style.whiteSpace = 'pre-wrap'; pre.textContent = ['YD.sub("sys.cpu", function (v) { ... });   // ' + L('підписка на дані (потрібен дозвіл для sys / media)', 'listen to data (needs the permission for sys / media)'), 'YD.get("time.hm")                          // ' + L('останнє значення', 'the last value'), 'YD.act("snow.toggle")                      // ' + L('дія (потрібен дозвіл ctl)', 'an action (needs ctl)'), 'YD.act("mouse.set", 12)                    // ' + L('швидкість миші 1-20', 'mouse speed 1-20'), 'fetch("https://...")                       // ' + L('лише з дозволом net', 'only with the permission net'), '', L('Канали: ', 'Channels: ') + W.CH.filter(x => x.id !== 'media.cover').map(x => x.id).join(', '), L('Дії: ', 'Actions: ') + Object.keys(W.ACT).join(', '), '', L('Кольори: var(--accent). Код не бачить сторінку, файли й cookies.', 'Colours: var(--accent). The code sees neither the page, nor files, nor cookies.')].join('\n');
    d.append(pre); c.append(d); return c;
  }

  /* the AI helper */
  function aiSystem(kind) {
    const ch = W.CH.filter(x => x.id !== 'media.cover').map(x => x.id + (x.perm ? ' [' + x.perm + ']' : '')).join(', '), ac = Object.keys(W.ACT).join(', ');
    const common = 'You design a small desktop widget for a wallpaper program. Answer with ONE JSON object and nothing else (no markdown). Name in the language of the user. Data channels (permission in brackets): ' + ch + ', and web.<id> for sources you define. Actions: ' + ac + '. Formats for {channel|format}: 0,1,2,pct,rate,dur,gb,upper,lower,bool,k.';
    if (kind === 'code') return common + ' Output: {"name":"...","kind":"code","need":["sys"|"media"|"net"|"ctl"],"code":{"html":"...","css":"...","js":"..."}}. The code runs in a sandboxed iframe (transparent background, use var(--accent) for colour). API in js: YD.sub(channel, fn(value)), YD.get(channel), YD.act(action, number). fetch() works only if "net" is in need. No external scripts, no localStorage. Keep it small and good looking.';
    return common + ' Output: {"name":"...","kind":"blocks","spec":{"sources":[{"id":"a-z0-9_","url":"https://...","path":"a.b[0].c","every":60}],"blocks":[...]}}. Block types: {"t":"text","v":"text with {channel|fmt}","size":10-44,"align":"l|c|r","tone":"norm|dim|accent|warn|ok"}, {"t":"big","src":channel,"fmt":"","unit":"","label":"","size":20-72,"tone":"accent"}, {"t":"bar","src":channel,"max":100,"label":""}, {"t":"spark","src":channel,"n":60,"label":""}, {"t":"img","src":"media.cover","h":120} or {"t":"img","url":"https://..."}, {"t":"btn","label":"","act":action,"arg":number|null}, {"t":"slider","label":"","ctl":"display.brightness|mouse.speed"}, {"t":"count","to":"YYYY-MM-DDTHH:mm","label":""}, {"t":"sep"}, {\"t\":\"player\"} (a full music player: cover, title, time line, buttons, volume; needs media + ctl). At most 40 blocks and 4 sources. Use only listed channels and actions.';
  }
  function aiCard() {
    const c = card(L('✦ ПОМІЧНИК AI', '✦ AI HELPER')), ta = mk('textarea', 'ex-input wk-ta'); ta.placeholder = L('Опиши, який віджет хочеш. Наприклад: «показуй температуру процесора графіком і кнопку, що вимикає сніг»', 'Describe the widget you want. For example: "show the CPU load as a graph and a button that switches the snow off"'); ta.rows = 3;
    const out = mk('div', 'wk-note', ''), row = mk('div', 'wk-btns');
    row.append(btn(L('Створити за описом', 'Create from the description'), async () => {
      const d = ta.value.trim(); if (!d) { out.textContent = L('Спершу опиши віджет.', 'Describe the widget first.'); return; }
      if (typeof aiChat !== 'function') { out.textContent = L('AI недоступний. Налаштуй його у вкладці «Налаштування ШІ».', 'The AI is not available. Set it up in the AI settings tab.'); return; }
      out.textContent = L('AI збирає віджет... (до хвилини)', 'The AI is building the widget... (up to a minute)');
      try {
        const raw = await aiChat({system: aiSystem(ed.item.kind), messages: [{role: 'user', content: d.slice(0, 1500)}], json: true, temp: 0.4, maxTokens: 2400, timeout: 90000});
        const r = aiParse(raw); if (!r) { out.textContent = L('AI відповів не так, як треба. Спробуй описати інакше.', 'The AI answered in the wrong shape. Try describing it differently.'); return; }
        pend = {item: r, info: W.needOf(r), picked: [], from: 'ai'}; view = 'lib'; ed = null; render();
      } catch (e) { out.textContent = L('Не вдалося: ', 'Failed: ') + String((e && e.message) || e).slice(0, 160); }
    }));
    c.append(ta, row, out, mk('div', 'wk-note', L('AI збирає чернетку, а ти її перевіряєш: він нічого не отримує сам, поки ти не дозволиш. Для цього потрібен налаштований AI (вкладка «Налаштування ШІ»).', 'The AI only drafts it and you check it: it gets nothing until you allow it. It needs a configured AI (the AI settings tab).')));
    return c;
  }
  function aiParse(raw) {
    let t = String(raw || '').trim().replace(/^```(?:json)?/i, '').replace(/```$/, '').trim(); const a = t.indexOf('{'), b = t.lastIndexOf('}'); if (a < 0 || b <= a) return null;
    try { const j = JSON.parse(t.slice(a, b + 1)); if (!j || (j.kind !== 'blocks' && j.kind !== 'code')) return null; const it = W.cleanItem({name: j.name, kind: j.kind, spec: j.spec, code: j.code, need: j.need, au: 0}, false); it.id = W.newId(); it.au = 0; it.ok = []; return it; } catch (_) { return null; }
  }

  /* ---------------- wiring ---------------- */
  /* opening the tab resets the section to the default one (My widgets, or Templates while the library is empty) */
  document.addEventListener('click', e => { if (e.target.closest && e.target.closest('[data-tab="workshop"]')) { if (view === 'edit') return; sub = ''; render(); } else if (e.target.closest && e.target.closest('.editor-tab') && root() && root().firstChild) { W.preview(null); W.stopPreviews('tp'); } });
  try { new MutationObserver(() => { if (!wkOpen()) W.stopPreviews('tp'); else if (view === 'lib' && sub === 'tpl' && !document.querySelector('.wk-tpl-pv .wk-pvw')) render(); }).observe(OVL(), {attributes: true, attributeFilter: ['class']}); } catch (_) {}
  document.addEventListener('yd-state', () => { if (view === 'lib') render(); });
  if (typeof applyTranslations === 'function') { const o = applyTranslations; window.applyTranslations = function () { const r = o.apply(this, arguments); if (view === 'lib') render(); return r; }; }
  window.ydWkUi = {render, TPL, aiParse, aiSystem, openEditor, newItem, putInSlot, state: () => ({view, ed, pend})};
  const go = () => { if (view === 'lib') render(); };
  if (document.readyState === 'loading') document.addEventListener('DOMContentLoaded', go); else go();
})();
