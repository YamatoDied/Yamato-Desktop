/* ===========================================================================================================================================
   clocks.js - Release 1.4: the CLOCK tab = two INDEPENDENT widgets.

   DIGITAL clock (with its date)   state.clk: don, dateon, ds, dfmt, h12, sec, lz, blink, font, dcol / dhex, cpx / cs
   ANALOG clock                    state.clk: aon, ast, anum, ticks, hand, smooth, adate, acol, apx / as

   - Each clock has its own switch, its own designs and its own settings. The hero block of the page is a 3-column grid (style.css): digital = middle
     column, analog = right column, so switching one clock never moves the other. Each one can be dragged anywhere on its own (data-key heroGroup / analog).
   - The date is a part of the digital clock: it goes away together with it (style.css: body.no-clock #date).
   - ds / ast = -1 means "like the template" (the old behaviour: the template of the STYLE tab decides the look of the clocks).
   - Design numbers: digital 0-15 = the old templates (their CSS is style.css, selector body[data-dstyle]), 16-26 = new (clocks.css);
     analog 0-3 = the old looks (classic / large / glass / neon), 4-11 = new (clocks.css, selector body[data-astyle]).
   - Number of designs: YD_DS_N / YD_AS_N in script.js (must match the lists below).
   =========================================================================================================================================== */
(function () {
  'use strict';
  const L = (u, e) => state.uiLang === 'UA' ? u : e;
  const fnt = '"Segoe UI",sans-serif';

  /* ---------- digital designs: [name UA, name EN, preview css, optional preview text] (0-15 are taken from the templates list `tpls`) ---------- */
  const DS_NEW = [
    ['Жирний', 'Heavy', 'font:900 24px "Segoe UI Black","Segoe UI",sans-serif'],
    ['Крапки', 'Dots', 'font:900 26px Consolas,monospace;color:transparent;background:radial-gradient(circle,var(--text) 0 1.2px,transparent 1.5px) 0 0/4px 4px;-webkit-background-clip:text;background-clip:text'],
    ['Дуотон', 'Duotone', 'font:200 26px ' + fnt + ';color:var(--accent)'],
    ['Неон-контур', 'Neon outline', 'font:700 24px ' + fnt + ';color:transparent;-webkit-text-stroke:1px var(--accent);text-shadow:0 0 10px var(--accent)'],
    ['Капсули', 'Capsules', 'font:500 17px ' + fnt + ';background:rgba(var(--t),.1);border:1px solid rgba(var(--t),.25);border-radius:999px;padding:2px 14px'],
    ['Підкреслення', 'Underline', 'font:200 26px ' + fnt + ';border-bottom:3px solid var(--accent);padding:0 6px'],
    ['Об’ємний', '3D', 'font:900 24px "Segoe UI Black","Segoe UI",sans-serif;text-shadow:1px 1px 0 var(--accent),2px 2px 0 var(--accent),3px 3px 0 var(--accent)'],
    ['Дужки', 'Brackets', 'font:200 22px Consolas,monospace', '[ 12:34 ]'],
    ['Елегантний', 'Elegant', 'font:italic 300 26px Georgia,"Times New Roman",serif'],
    ['Хром', 'Chrome', 'font:800 26px ' + fnt + ';color:transparent;background:linear-gradient(180deg,var(--text),var(--accent));-webkit-background-clip:text;background-clip:text'],
    ['Піксель', 'Pixel', 'font:800 22px "Courier New",monospace;text-shadow:3px 3px 0 rgba(var(--a),.7);letter-spacing:.08em'],
    ['Windows 11', 'Windows 11', 'font:600 26px "Segoe UI Variable Display","Segoe UI",sans-serif'],
    /* 2.0: clocks in the style of other systems (28-39). Their CSS: clocks.css, part "2.0 SYSTEM LOOKS" */
    ['iPhone', 'iPhone', 'font:650 30px "SF Pro Rounded","Segoe UI Variable Display","Segoe UI",sans-serif;letter-spacing:-.04em;color:#fff'],
    ['Pixel', 'Pixel', 'font:500 15px/0.9 "Google Sans","Segoe UI Variable Display",sans-serif;display:flex;flex-direction:column;align-items:center;font-size:21px;color:color-mix(in srgb,var(--accent) 60%,#fff)', '12\n34'],
    ['macOS', 'macOS', 'font:700 27px "SF Pro Rounded","Segoe UI Variable Display","Segoe UI",sans-serif;letter-spacing:-.03em;color:rgba(255,255,255,.78)'],
    ['GNOME', 'GNOME', 'font:700 25px Cantarell,Ubuntu,"Segoe UI",sans-serif;color:#fff'],
    ['KDE Plasma', 'KDE Plasma', 'font:300 27px "Noto Sans","Segoe UI",sans-serif;color:#fff'],
    ['Перекидний', 'Flip clock', 'font:700 19px Bahnschrift,"Segoe UI",sans-serif;color:#f2f2f2;background:linear-gradient(180deg,#2c2c30 0 49%,#000 49% 52%,#1e1e22 52%);padding:3px 7px;border-radius:5px'],
    ['Nixie', 'Nixie', 'font:300 25px "Segoe UI",sans-serif;color:#ffb25a;text-shadow:0 0 4px #ff8a1e,0 0 10px rgba(255,100,0,.8)'],
    ['LCD-годинник', 'LCD watch', 'font:italic 700 19px Bahnschrift,Consolas,monospace;color:#1d2318;background:linear-gradient(180deg,#aab69b,#8e9b7f);padding:2px 8px;border-radius:3px;box-shadow:0 0 0 3px #1b1b1d'],
    ['Windows XP', 'Windows XP', 'font:400 18px Tahoma,"Segoe UI",sans-serif;color:#fff;text-shadow:1px 1px 0 rgba(0,0,0,.45);background:linear-gradient(180deg,#3d95ff,#0a58d2 60%,#0848b6);padding:3px 10px;border-radius:3px'],
    ['Windows 98', 'Windows 98', 'font:400 17px Tahoma,"MS Sans Serif",sans-serif;color:#000;background:#c0c0c0;padding:3px 8px;box-shadow:inset -1px -1px #fff,inset 1px 1px #808080'],
    ['Mac OS 9', 'Mac OS 9', 'font:700 18px Charcoal,Chicago,Geneva,"Segoe UI",sans-serif;color:#000;background:#dedede;padding:3px 9px;box-shadow:0 0 0 1px #000,inset 1px 1px #fff'],
    ['Термінал', 'Terminal', 'font:400 17px "Cascadia Mono",Consolas,monospace;color:#5af78e;background:#0c0c0e;padding:3px 8px;border-radius:5px', '$ 12:34▌'],
    ['iPhone Liquid Glass', 'iPhone Liquid Glass', 'font:600 30px "SF Pro Rounded","Segoe UI Variable Display","Segoe UI",sans-serif;letter-spacing:-.04em;color:rgba(255,255,255,.12);-webkit-text-stroke:.8px rgba(255,255,255,.75)']   // 40: clk3.js
  ];
  // the order in the CLOCK tab: system looks first (the best looking first), then the other designs, the old templates last
  const DS_SYS = [40, 28, 30, 29, 27, 31, 32, 33, 34, 35, 39, 36, 37, 38];
  const DS_MORE = [16, 18, 25, 19, 20, 21, 24, 17, 22, 23, 26];
  const dsName = i => i < 16 ? (typeof tpls !== 'undefined' && tpls[i] ? tpls[i][0] : 'Style ' + (i + 1)) : L(DS_NEW[i - 16][0], DS_NEW[i - 16][1]);
  const dsPrev = i => { const d = document.createElement('span'); d.textContent = (i >= 16 && DS_NEW[i - 16][3]) || '12:34'; d.style.cssText = i < 16 ? 'font:' + tpls[i][1] : DS_NEW[i - 16][2]; if (i === 29) d.style.whiteSpace = 'pre'; return d; };
  /* the date in the words of each system (only with the default LONG date format; the user's own choice still wins) */
  const DF = {27: 'wdm', 28: 'wdm', 29: 'wdm', 30: 'mac', 31: 'wdm', 32: 'wdm', 33: 'wdm', 34: 'wdm', 35: 'lcd', 36: 'num', 37: 'num', 38: 'mac', 39: 'term', 40: 'wdm'};
  const DF_YS = {1: 'wdm', 2: 'wdm', 4: 'wdm'};   // "like the style": the lock-screen clocks of iOS / Pixel / Yamato 2.0
  function sysDate(f, now) {
    const ua = state.uiLang === 'UA', d = now.getDate(), m = now.getMonth(), w = now.getDay(), p2 = n => String(n).padStart(2, '0');
    const cap = s => s.charAt(0).toUpperCase() + s.slice(1).toLowerCase();
    const wd = cap((ua ? weekdaysUA : weekdays)[w]), mn = (ua ? monthsUA : months)[m].toLowerCase(), mnE = cap(mn);
    if (f === 'wdm') return ua ? wd + ', ' + d + ' ' + mn : wd + ', ' + mnE + ' ' + d;
    if (f === 'mac') return ua ? cap(wdShortUA[w]) + ', ' + d + ' ' + mn : wd.slice(0, 3) + ' ' + d + ' ' + mnE;
    if (f === 'num') return p2(d) + '.' + p2(m + 1) + '.' + now.getFullYear();
    if (f === 'lcd') return (ua ? wdShortUA[w] : weekdays[w].slice(0, 2).toUpperCase()) + ' ' + p2(d) + '-' + p2(m + 1);
    if (f === 'term') return (ua ? cap(wdShortUA[w]) + ' ' + p2(d) + ' ' + mn.slice(0, 3) : wd.slice(0, 3) + ' ' + mnE.slice(0, 3) + ' ' + p2(d)) + ' ' + now.getFullYear();
    return '';
  }
  if (typeof window.fmtDate === 'function' && !window.fmtDate._ck) {
    const base = window.fmtDate;
    window.fmtDate = function (now) {
      const K = state.clk;
      if (K && (K.dfmt | 0) === 0) { const f = K.ds >= 0 ? DF[K.ds] : DF_YS[state.ys | 0]; if (f) return sysDate(f, now); }
      return base(now);
    };
    window.fmtDate._ck = 1;
  }

  /* ---------- analog designs: [name UA, name EN, preview params] ---------- */
  const AS = [
    ['Класичний', 'Classic', {ring: 2}],
    ['Великий', 'Large', {ring: 3.4}],
    ['Скло', 'Glass', {ring: 1.6, fill: 1}],
    ['Неон', 'Neon', {ring: 2, accent: 1, glow: 1}],
    ['Мінімал', 'Minimal', {ring: 1, thin: 1, ticks: 'm'}],
    ['Диск', 'Disc', {ring: 0, fill: 2, accent: 1}],
    ['Кільце', 'Ring', {ring: 6, accent: 1, ticks: 'n'}],
    ['Квадрат', 'Squircle', {ring: 2, sq: 1}],
    ['Товсті стрілки', 'Bold hands', {ring: 2, bold: 1, accent: 1}],
    ['Сегменти', 'Segments', {ring: 1, ticks: 'seg'}],
    ['Градієнт', 'Gradient', {ring: 5, grad: 1, fill: 1}],
    ['Подвійне коло', 'Double ring', {ring: 2, dbl: 1}],
    /* 2.0: 12-15 */
    ['iPhone', 'iPhone', {face: '#f5f5f7', hc: '#1c1c1e', sc: '#ff9500', num: 1}],
    ['Вокзальний', 'Station', {face: '#fafafa', hc: '#111', sc: '#e5261f', bars: 1, ring: 1}],
    ['Pixel', 'Pixel', {face: 'color-mix(in srgb,var(--accent) 32%,#1b1b1f)', hc: '#fff', sc: 'var(--accent)', fat: 1}],
    ['Темний iOS', 'Dark iOS', {face: '#1c1c1e', hc: '#fff', sc: '#ff9500', num: 1}]
  ];
  const AS_ORDER = [12, 15, 13, 14, 4, 5, 6, 8, 10, 0, 1, 2, 3, 7, 9, 11];   // the best looking first
  function asSvg(p) {
    const ln = (a, r1, r2, w, cls) => { const x = Math.sin(a * Math.PI / 180), y = -Math.cos(a * Math.PI / 180); return `<line x1="${(50 + r1 * x).toFixed(1)}" y1="${(50 + r1 * y).toFixed(1)}" x2="${(50 + r2 * x).toFixed(1)}" y2="${(50 + r2 * y).toFixed(1)}" stroke-width="${w}" class="${cls}" stroke-linecap="round"/>`; };
    let s = '<svg viewBox="0 0 100 100" aria-hidden="true">';
    if (p.face) {   // 2.0: a solid face with its own hand colours
      s += `<circle cx="50" cy="50" r="47" style="fill:${p.face}"${p.ring ? ' stroke="#222" stroke-width="2"' : ''}/>`;
      if (p.num) [[50, 17, '12'], [83, 53, '3'], [50, 89, '6'], [17, 53, '9']].forEach(n => { s += `<text x="${n[0]}" y="${n[1] + 4}" text-anchor="middle" font-size="13" font-weight="600" font-family="Segoe UI" style="fill:${p.hc}">${n[2]}</text>`; });
      if (p.bars) for (let a = 0; a < 360; a += 30) s += ln(a, 34, 44, 4, '').replace('class=""', `style="stroke:${p.hc}"`);
      const w1 = p.fat ? 9 : 4.4, w2 = p.fat ? 6 : 3.2;
      s += ln(300, 0, 22, w1, '').replace('class=""', `style="stroke:${p.hc}"`) + ln(60, 0, 33, w2, '').replace('class=""', `style="stroke:${p.hc}"`);
      s += ln(150, -8, 36, 1.6, '').replace('class=""', `style="stroke:${p.sc}"`) + `<circle cx="50" cy="50" r="3.4" style="fill:${p.sc}"/></svg>`;
      return s;
    }
    const ringCls = p.grad ? 'g' : p.accent ? 'a' : 't', fill = p.fill === 2 ? 'fp' : p.fill ? 'ft' : 'fn';
    if (p.sq) s += `<rect x="5" y="5" width="90" height="90" rx="22" class="${fill} ${ringCls}" stroke-width="${p.ring * 1.6}"/>`;
    else s += `<circle cx="50" cy="50" r="${p.ring > 4 ? 44 : 46}" class="${fill} ${ringCls}" stroke-width="${p.ring * 1.6}"/>`;
    if (p.dbl) s += '<circle cx="50" cy="50" r="38" class="fn t" stroke-width="1" opacity=".5"/>';
    if (p.ticks === 'seg') for (let a = 0; a < 360; a += 30) s += ln(a, 38, 43, 3.4, 't');
    else if (p.ticks !== 'n') [0, 90, 180, 270].forEach(a => { s += ln(a, 36, p.ticks === 'm' ? 40 : 41, 2, 't o'); });
    const hw = p.thin ? 2 : p.bold ? 6 : 3.6, hc = p.accent ? 'a' : 't';
    s += ln(300, 0, 22, hw, hc) + ln(60, 0, 32, p.bold ? 4.4 : hw * .8, hc) + ln(150, -6, 34, p.thin ? 1 : 1.6, 'w');
    s += `<circle cx="50" cy="50" r="${p.bold ? 5.4 : 3}" class="${hc}f"/></svg>`;
    return s;
  }

  /* ---------- the tab ---------- */
  const seg = (card, label, pairs, get, set) => {   // like w2Seg, but the value of a button may differ from its place
    const f = w2El('div', 'ex-field'); f.append(w2El('span', '', label)); const sg = w2El('div', 'seg tw-seg'), bs = [];
    pairs.forEach(([v, n]) => { const b = w2El('button', 'mini-btn', n); b.type = 'button'; b.onclick = () => { set(v); w2Commit(); }; sg.append(b); bs.push([b, v]); });
    f.append(sg); card.append(f); W2S.push(() => bs.forEach(([b, v]) => b.classList.toggle('active', get() === v)));
  };
  let followRefs = null;   // the two "like the template" cards: their preview changes with the template (ckApply)
  function grid(card, label, items, get, set) {
    const f = w2El('div', 'ex-field'); if (label) f.append(w2El('span', '', label));
    const g = w2El('div', 'tpl-grid ck-grid'), cs = [];
    items.forEach(it => {
      const b = w2El('button', 'tpl-card'); b.type = 'button'; const pv = w2El('div', 'tpl-prev'), nm = w2El('strong', '', it.name);
      pv.append(it.prev); b.append(pv, nm); b.onclick = () => { set(it.v); w2Commit(); }; g.append(b); cs.push([b, it.v]);
      if (it.follow) followRefs[it.follow] = {pv, nm};
    });
    f.append(g); card.append(f); W2S.push(() => cs.forEach(([b, v]) => b.classList.toggle('selected', get() === v)));
  }
  const svgNode = p => { const d = document.createElement('div'); d.className = 'an-prev'; d.innerHTML = asSvg(p); return d; };

  window.ckBuildTab = function (root) {
    const K = new Proxy({}, {get: (_, k) => state.clk[k], set: (_, k, v) => { state.clk[k] = v; return true; }});   // always the CURRENT state.clk (sanitize() may replace the object)
    followRefs = {};
    const fl = L('ЯК У ШАБЛОНІ', 'LIKE THE TEMPLATE');
    /* ===== DIGITAL ===== */
    let c = w2Card(L('ЦИФРОВИЙ ГОДИННИК', 'DIGITAL CLOCK'), L('Окремий віджет разом з датою. Вимкнеш його, зникне й дата. Стрілковий годинник від цього не рухається.', 'A widget of its own, together with the date. Switch it off and the date goes too. The analog clock does not move.'));
    c.classList.add('ck-card');
    w2Sw(c, L('Цифровий годинник', 'Digital clock'), L('Показувати на робочому столі', 'Show it on the desktop'), () => K.don, v => K.don = v);
    root.append(c);
    c = w2Card(L('ЦИФРОВИЙ: ДИЗАЙН', 'DIGITAL: DESIGN'), L('«Як у стилі» — годинник обраного стилю віджетів. Свій дизайн завжди перемагає стиль.', '"Like the style" is the clock of the chosen widget style. A design picked here always wins over the style.'));
    const it = i => ({v: i, name: dsName(i), prev: dsPrev(i)});
    grid(c, L('Як в інших системах', 'Like other systems'), [{v: -1, name: L('Як у стилі', 'Like the style'), prev: dsPrev(Math.min(state.tpl, 15)), follow: 'd'}].concat(DS_SYS.filter(i => i < YD_DS_N).map(it)), () => K.ds, v => K.ds = v);
    grid(c, L('Ще дизайни', 'More designs'), DS_MORE.map(it), () => K.ds, v => K.ds = v);
    const old = []; for (let i = 0; i < 16; i++) old.push(it(i));
    grid(c, L('Класичні шаблони', 'Classic templates'), old, () => K.ds, v => K.ds = v);
    root.append(c);
    c = w2Card('LIQUID GLASS', L('Працює з дизайном «iPhone Liquid Glass».', 'Works with the design "iPhone Liquid Glass".'));
    w2Range(c, L('Прозорість скла', 'Transparency'), 30, 100, 5, () => 100 - K.lgo, v => K.lgo = 100 - v, v => v + '%');
    w2Range(c, L('Товщина цифр', 'Weight of the digits'), 200, 800, 50, () => K.lgw, v => K.lgw = v, v => String(v));
    w2Sw(c, L('Автоконтраст', 'Contrast by itself'), L('На світлих шпалерах скло стає темним', 'Dark glass over a bright wallpaper'), () => K.lga, v => K.lga = v);
    root.append(c);
    c = w2Card(L('КРАПКОВИЙ ГОДИННИК', 'DOT-MATRIX CLOCK'), L('Годинник стилю Nothing (коли обрано «Як у стилі»).', 'The clock of the Nothing style (with "Like the style").'));
    seg(c, L('Крапки', 'Dots'), [[0, L('КРУГЛІ', 'ROUND')], [1, L('КВАДРАТНІ', 'SQUARE')]], () => K.ndq, v => K.ndq = v);
    w2Sw(c, L('Секунди крапками', 'Seconds as dots'), '', () => K.nds, v => K.nds = v);
    w2Sw(c, L('Дата крапками', 'Date as dots'), '', () => K.ndd, v => K.ndd = v);
    w2Sw(c, L('М’яке світіння', 'Soft glow'), '', () => K.ndg, v => K.ndg = v);
    root.append(c);
    c = w2Card(L('ЦИФРОВИЙ: ЩО ПОКАЗУВАТИ', 'DIGITAL: WHAT TO SHOW'));
    w2Sw(c, L('Секунди', 'Seconds'), '', () => K.sec, v => K.sec = v);
    w2Sw(c, L('12-годинний формат (AM/PM)', '12-hour format (AM/PM)'), '', () => K.h12, v => K.h12 = v);
    w2Sw(c, L('Нуль перед годинами (09:05)', 'Zero before the hour (09:05)'), '', () => K.lz, v => K.lz = v);
    w2Sw(c, L('Двокрапки блимають', 'Blinking colons'), '', () => K.blink, v => K.blink = v);
    w2Sw(c, L('Дата під годинником', 'Date under the clock'), L('Дата належить цьому годиннику', 'The date belongs to this clock'), () => K.dateon, v => K.dateon = v);
    seg(c, L('Формат дати', 'Date format'), [[0, L('ПОВНИЙ', 'LONG')], [1, L('КОРОТКИЙ', 'SHORT')], [6, L('ДЕНЬ І МІСЯЦЬ', 'DAY + MONTH')], [2, L('ЦИФРАМИ', 'NUMERIC')], [4, 'ISO'], [5, L('ЛИШЕ ДЕНЬ ТИЖНЯ', 'WEEKDAY ONLY')]], () => K.dfmt, v => K.dfmt = v);
    root.append(c);
    c = w2Card(L('ЦИФРОВИЙ: ВИГЛЯД', 'DIGITAL: LOOK'));
    seg(c, L('Шрифт цифр', 'Digits font'), [0, 1, 2, 3, 4].map(i => [i, w2i('fonts', i)]), () => K.font, v => K.font = v);
    seg(c, L('Колір', 'Colour'), [[0, L('ЗА ТЕМОЮ', 'THEME')], [4, L('БІЛИЙ', 'WHITE')], [1, L('АКЦЕНТ', 'ACCENT')], [2, L('ДЕТАЛІ', 'DETAIL')], [3, L('СВІЙ', 'CUSTOM')]], () => K.dcol, v => K.dcol = v);
    const cf = w2El('label', 'ex-field'); cf.append(w2El('span', '', L('Свій колір', 'Custom colour'))); const ci = w2El('input'); ci.type = 'color';
    ci.oninput = () => { K.dhex = ci.value; K.dcol = 3; w2Commit(); }; cf.append(ci); c.append(cf); W2S.push(() => { if (document.activeElement !== ci) ci.value = K.dhex; });
    root.append(c);
    c = w2Card(L('ЦИФРОВИЙ: РОЗМІР', 'DIGITAL: SIZE'));
    if (window.wzEditor) window.wzEditor(c, w2Commit, 'clk');
    const rd = w2El('button', 'wide-btn', L('СКИНУТИ НАЛАШТУВАННЯ ЦИФРОВОГО', 'RESET THE DIGITAL CLOCK')); rd.type = 'button';
    rd.onclick = () => { Object.assign(K, {ds: -1, dfmt: 0, h12: 0, sec: 1, lz: 1, blink: 0, font: 0, dcol: 0, dateon: 1, cpx: 0, cs: 100}); w2Commit(); w2Build(); };
    c.append(rd); root.append(c);

    /* ===== ANALOG ===== */
    c = w2Card(L('СТРІЛКОВИЙ ГОДИННИК', 'ANALOG CLOCK'), L('Окремий віджет. Тягни його по робочому столу незалежно від цифрового.', 'A widget of its own. Drag it around the desktop independently of the digital one.'));
    c.classList.add('ck-card');
    w2Sw(c, L('Стрілковий годинник', 'Analog clock'), L('Показувати на робочому столі', 'Show it on the desktop'), () => K.aon, v => K.aon = v);
    root.append(c);
    c = w2Card(L('СТРІЛКОВИЙ: ДИЗАЙН', 'ANALOG: DESIGN'));
    const aItems = [{v: -1, name: fl, prev: svgNode(AS[AS_FOLLOW[state.tpl] || 0][2]), follow: 'a'}];
    AS_ORDER.filter(i => i < YD_AS_N && AS[i]).forEach(i => aItems.push({v: i, name: L(AS[i][0], AS[i][1]), prev: svgNode(AS[i][2])}));
    grid(c, '', aItems, () => K.ast, v => K.ast = v);
    root.append(c);
    c = w2Card(L('СТРІЛКОВИЙ: ЩО ПОКАЗУВАТИ', 'ANALOG: WHAT TO SHOW'));
    w2Sw(c, L('Секундна стрілка', 'Second hand'), '', () => K.hand, v => K.hand = v);
    w2Sw(c, L('Плавний хід секундної', 'Smooth second hand'), '', () => K.smooth, v => K.smooth = v);
    w2Sw(c, L('Число й день тижня на циферблаті', 'Date on the dial'), '', () => K.adate, v => K.adate = v);
    seg(c, L('Цифри на циферблаті', 'Numerals'), [[0, L('БЕЗ ЦИФР', 'NONE')], [1, '12 · 3 · 6 · 9'], [2, '1 – 12'], [3, 'I – XII']], () => K.anum, v => K.anum = v);
    seg(c, L('Поділки', 'Marks'), [[0, L('4 ЗА ЗВИЧАЄМ', '4 DEFAULT')], [1, L('12 ПОДІЛОК', '12 MARKS')], [3, L('60 ПОДІЛОК', '60 MARKS')], [2, L('БЕЗ ПОДІЛОК', 'NONE')]], () => K.ticks, v => K.ticks = v);
    root.append(c);
    c = w2Card(L('СТРІЛКОВИЙ: ВИГЛЯД', 'ANALOG: LOOK'));
    seg(c, L('Колір циферблата', 'Dial colour'), [[0, L('ЗА ТЕМОЮ', 'THEME')], [3, L('БІЛИЙ', 'WHITE')], [1, L('АКЦЕНТ', 'ACCENT')], [2, L('ДЕТАЛІ', 'DETAIL')]], () => K.acol, v => K.acol = v);
    root.append(c);
    c = w2Card(L('СТРІЛКОВИЙ: РОЗМІР', 'ANALOG: SIZE'));
    if (window.wzEditor) window.wzEditor(c, w2Commit, 'ana');
    const ra = w2El('button', 'wide-btn', L('СКИНУТИ НАЛАШТУВАННЯ СТРІЛКОВОГО', 'RESET THE ANALOG CLOCK')); ra.type = 'button';
    ra.onclick = () => { Object.assign(K, {ast: -1, hand: 1, smooth: 1, ticks: 0, anum: 0, adate: 0, acol: 0, apx: 0, as: 100}); w2Commit(); w2Build(); };
    c.append(ra); root.append(c);
  };

  /* ---------- applying (called from applyVisual and w2Apply, cheap) ---------- */
  const ROM = ['I', 'II', 'III', 'IV', 'V', 'VI', 'VII', 'VIII', 'IX', 'X', 'XI', 'XII'];
  let numMode = -1;
  function dial() {
    const an = document.querySelector('.analog-clock'); if (!an) return null;
    if (!an.querySelector('.an-num')) {
      const fr = document.createDocumentFragment();
      for (let i = 1; i <= 12; i++) { const e = document.createElement('span'); e.className = 'an-num' + (i % 3 === 0 ? ' q' : ''); const a = i * Math.PI / 6; e.style.left = (50 + 35 * Math.sin(a)).toFixed(2) + '%'; e.style.top = (50 - 35 * Math.cos(a)).toFixed(2) + '%'; fr.append(e); }
      const d = document.createElement('div'); d.className = 'an-date'; d.id = 'anDate'; fr.append(d); an.prepend(fr); numMode = -1;
    }
    return an;
  }
  window.ckApply = function () {
    try {
      const B = document.body, K = state.clk, R = document.documentElement.style, sh = show(); if (!K) return;
      B.classList.toggle('no-analog', !sh.analog); B.classList.toggle('no-clock', !sh.clock); B.classList.toggle('no-date', !sh.date);
      B.dataset.dstyle = effDS(); B.dataset.astyle = effAS();
      // 2.0: a clock design picked by hand wins over the clock of the widget style (yd15.css: body:not(.ck-own))
      B.classList.toggle('ck-own', K.ds >= 0);
      B.classList.toggle('ck-sd', (K.dfmt | 0) === 0 && !!(K.ds >= 0 ? DF[K.ds] : DF_YS[state.ys | 0]));
      const hc = document.getElementById('heroCopy'); if (hc) hc.dataset.ckt = K.ds === 39 ? 'yamato@desktop: ~' : L('Годинник', 'Clock');
      flipWatch(); if (window.ydClk3) ydClk3();
      B.classList.toggle('clk-blink', !!K.blink); B.classList.toggle('clk-t3', K.ticks === 3);
      B.classList.toggle('dc-a', K.dcol === 1); B.classList.toggle('dc-w', K.dcol === 2); B.classList.toggle('dc-c', K.dcol === 3);
      B.classList.toggle('ac-a', K.acol === 1); B.classList.toggle('ac-w', K.acol === 2);
      B.classList.toggle('dc-h', K.dcol === 4); B.classList.toggle('ac-h', K.acol === 3);
      if (K.dcol === 3) { const h = hex2rgb(K.dhex); R.setProperty('--dcx', K.dhex); R.setProperty('--dcxt', h.join(',')); }
      for (let i = 1; i <= 3; i++) B.classList.toggle('an-n' + i, K.anum === i);
      B.classList.toggle('an-date-on', !!K.adate);
      if (dial() && numMode !== K.anum) {
        numMode = K.anum;
        document.querySelectorAll('.an-num').forEach((e, i) => { e.textContent = K.anum === 3 ? ROM[i] : String(i + 1); });
      }
      if (K.adate) ckTime(new Date());
      if (followRefs) {
        if (followRefs.d && followRefs.d.pv.isConnected) { followRefs.d.pv.replaceChildren(dsPrev(Math.min(state.tpl, 15))); }
        if (followRefs.a && followRefs.a.pv.isConnected) { followRefs.a.pv.replaceChildren(svgNode(AS[AS_FOLLOW[state.tpl] || 0][2])); }
      }
    } catch (e) { if (typeof ydNote === 'function') ydNote('ckApply: ' + (e && e.message)); }
  };
  /* the flip clock: a card turns over when its number changes */
  let flipMo = null;
  function flipWatch() {
    if (flipMo) return;
    const ids = ['ch', 'cm', 'cs'].map(i => document.getElementById(i)).filter(Boolean); if (!ids.length || !window.MutationObserver) return;
    flipMo = new MutationObserver(ms => {
      if (document.body.dataset.dstyle !== '33') return;
      ms.forEach(m => { const el = m.target.nodeType === 1 ? m.target : m.target.parentElement; if (!el || !el.id) return; el.classList.remove('ck-flip'); void el.offsetWidth; el.classList.add('ck-flip'); });
    });
    ids.forEach(e => flipMo.observe(e, {childList: true, characterData: true, subtree: true}));
  }
  window.ckTime = function (now) {
    const K = state.clk, e = document.getElementById('anDate'); if (!K || !K.adate || !e) return;
    const v = (window.ydWdShort ? ydWdShort(now.getDay()) : weekdays[now.getDay()].slice(0, 3).toUpperCase()) + ' ' + String(now.getDate()).padStart(2, '0');
    if (e._v !== v) { e._v = v; e.textContent = v; }
  };
  ckApply();
  if (typeof w2Build === 'function') try { w2Build(); } catch (_) {}
})();
