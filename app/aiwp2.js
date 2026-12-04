/* aiwp2.js - Yamato 2.0 stage 5 (N), first version: DESCRIBE A WALLPAPER.
   The user writes a few words ("спокійний океан на заході сонця", "neon city at night, fast") and a small offline algorithm builds the wallpaper:
   - the words pick one of the living GPU scenes (gl2.js) by keyword scores (Ukrainian + English stems)
   - mood words set the tuning of wp2.js (state.gt.s[scene]): speed, density, brightness, saturation
   - colour words (and things like "sunset", "night") give the two own colours + their strength
   Nothing leaves the computer. "Another one" takes the next best scene, "Undo" brings back what was on before.
   An "improve with AI" step (the AI chat writes the same parameters) is planned together with the user. */
(function () {
  'use strict';
  if (typeof state === 'undefined' || (typeof SECONDARY !== 'undefined' && SECONDARY)) return;
  const L = (u, e) => state.uiLang !== 'EN' ? u : e;
  const mk = (t, c, x) => { const e = document.createElement(t); if (c) e.className = c; if (x != null) e.textContent = x; return e; };
  const SC = () => window.ydSceneList || [];

  /* ---------- the dictionary ---------- */
  const SCENES = {
    g2ocean: ['океан', ' море', ' моря', ' морі', ' морськ', 'пляж', 'берег', 'ocean', ' sea ', 'beach', 'shore'],
    g2waves: ['хвил', 'плавн', 'потік', 'wave', 'flow', 'smooth'],
    g2aurora: ['сяйв', 'північ', 'аврор', 'фіорд', ' гори ', ' гір', 'aurora', 'northern', 'fjord', 'mountain'],
    g2liquid: ['хром', 'рідк', 'метал', 'ртут', 'срібл', 'chrome', 'liquid', 'metal', 'mercury', 'silver'],
    g2synth: ['синтвейв', 'траса', 'дорог', 'ретро', 'вісімдес', '80', 'кібер', 'неон', 'synthwave', 'drive', 'road', 'retro', 'cyber', 'neon', 'neon city', 'outrun'],
    g2nebula: ['космос', 'туманн', 'зор', 'галакт', 'всесвіт', 'space', 'nebula', 'star', 'galaxy', 'cosmos', 'universe'],
    g2dots: ['крапк', 'точк', 'пікс', 'мінімал', 'dots', 'dot', 'pixel', 'minimal', 'nothing'],
    g2bh: ['чорна діра', 'чорної діри', 'діра', 'гравітац', 'горизонт', 'black hole', 'hole', 'gravity', 'horizon', 'interstellar'],
    g2silk: ['шовк', 'тканин', 'атлас', 'ніжн', 'м’як', "м'як", 'розкіш', 'silk', 'fabric', 'satin', 'soft', 'luxury'],
    g2lava: ['лава', 'лампа', 'вулкан', 'бульбаш', 'lava', 'lamp', 'volcano', 'blob', 'bubble'],
    g2rain: ['дощ', 'крапл', 'злива', 'осін', 'місто', 'rain', 'drop', 'storm', 'autumn', 'city'],
    g2glass: ['скло', ' склі ', 'градієнт', 'переливи', 'веселк', 'glass', 'gradient', 'rainbow', 'iridescent'],
    g2dune: ['дюн', 'пустел', 'пісок', 'сахар', 'desert', 'dune', 'sand'],
    g2bokeh: ['боке', 'вогн', 'вогник', 'гірлянд', 'свят', 'різдв', 'новий рік', 'bokeh', 'lights', 'garland', 'christmas', 'festive', 'party']
  };
  const MOOD = [
    [['швидк', 'енергійн', 'динамічн', 'бадьор', 'шален', 'fast', 'energetic', 'dynamic', 'wild', 'crazy'], {sp: 175}],
    [['повільн', 'спокійн', ' тих', 'релакс', 'медитат', 'сонн', 'лагідн', 'slow', 'calm', 'quiet', 'relax', 'chill', 'sleepy', 'gentle'], {sp: 55}],
    [['густ', 'багато', 'насичено', 'щільн', 'dense', 'many', 'busy', 'lots'], {dn: 150}],
    [['рідкіс', ' мало ', 'просто', 'чисто', 'sparse', 'few', 'clean', 'simple'], {dn: 72}],
    [['яскрав', 'світл', 'сонячн', 'день', 'bright', 'light', 'sunny', 'day'], {br: 125}],
    [['темн', 'нічн', 'вночі', ' ночі', 'похмур', 'глибок', 'dark', 'night', 'moody', 'deep', 'gloomy'], {br: 76}],
    [['соковит', 'насичен', 'кислотн', 'vivid', 'saturated', 'juicy', 'acid'], {sat: 150}],
    [['пастел', 'блід', 'приглуш', 'спокійних кольор', 'pastel', 'pale', 'muted', 'faded'], {sat: 55}],
    [['чорно-біл', 'чорно біл', 'монохром', 'сір', 'black and white', 'monochrome', 'grey', 'gray', 'b&w'], {sat: 0}]
  ];
  const COLORS = [
    [['червон', ' red', 'scarlet'], '#ff3b4a'], [['бордов', 'вишнев', 'crimson', 'wine'], '#b3123c'], [['помаранч', 'оранж', 'orange'], '#ff8a2b'],
    [['жовт', 'золот', 'yellow', 'gold'], '#ffcc33'], [['зелен', 'смарагд', 'green', 'emerald'], '#2fd17a'], [['м’ят', "м'ят", 'mint'], '#7dffc8'],
    [['бірюз', 'cyan', 'teal', 'turquoise'], '#1fd1e6'], [['блакит', 'голуб', 'небесн', 'sky', 'light blue'], '#5ab0ff'], [[' синій', ' синя', ' синь', ' сині', ' синє', ' синю', ' синьо', 'blue', 'navy'], '#3557ff'],
    [['фіолет', 'бузков', 'лаванд', 'purple', 'violet', 'lavender'], '#8b5cf6'], [['рожев', 'pink', 'magenta'], '#ff5fa8'], [[' біл', 'сніг', 'white', 'snow'], '#eef2ff'],
    [['коричн', ' кав', 'шоколад', 'brown', 'coffee', 'chocolate'], '#8a5a3c'], [['персик', 'peach', 'coral', 'корал'], '#ff9a76']
  ];
  const THEMES = [   // phrases that bring two colours at once
    [['захід сонця', 'заході сонця', 'захід', 'sunset'], ['#ff7a45', '#ff3d81']], [['світанок', 'схід сонця', 'ранок', 'sunrise', 'dawn', 'morning'], ['#ffb37a', '#a78bfa']],
    [[' ніч', 'вночі', ' ночі', 'nocturn', 'midnight', 'опівн'], ['#3b5bff', '#7c3aed']], [['кібер', 'неон', 'cyber', 'neon'], ['#22e4ff', '#ff2bd6']], [['ліс', 'природ', 'forest', 'nature'], ['#2fd17a', '#0f766e']],
    [['вогонь', 'полум', 'fire', 'flame'], ['#ff5a1f', '#ffcc33']], [['лід', 'зим', 'мороз', 'ice', 'winter', 'frost'], ['#a5f3fc', '#60a5fa']], [['осін', 'autumn', 'fall'], ['#ff8a2b', '#b3123c']]
  ];
  const has = (txt, words) => words.some(w => txt.indexOf(w) >= 0);

  function build(text, skip) {
    const t = ' ' + String(text || '').toLowerCase().replace(/[.,!?;:()"«»]/g, ' ').replace(/\s+/g, ' ') + ' ';
    const live = SC().map((s, i) => [s[0], i]).filter(([id]) => SCENES[id]);
    // scene scores
    const sc = {}; live.forEach(([id]) => { sc[id] = 0; SCENES[id].forEach(w => { if (t.indexOf(w) >= 0) sc[id] += w.length > 5 ? 3 : 2; }); });
    const o = {};
    MOOD.forEach(([w, v]) => { if (has(t, w)) Object.assign(o, v); });
    const cols = [];   // the colours the user named come first, in their order; a theme (sunset, night...) only when none was named
    COLORS.map(([w, c]) => [Math.min(...w.map(x => t.indexOf(x)).filter(k => k >= 0)), c]).filter(x => x[0] < 1e9).sort((a, b) => a[0] - b[0]).slice(0, 2).forEach(x => cols.push(x[1]));
    if (!cols.length) { const th = THEMES.find(([w]) => has(t, w)); if (th) cols.push(...th[1]); }
    // nothing about the scene itself: the mood decides
    if (!Object.values(sc).some(v => v > 0)) {
      if (o.sp > 100) { sc.g2synth = (sc.g2synth || 0) + 2; sc.g2bokeh = (sc.g2bokeh || 0) + 1.5; }
      if (o.sp < 100) { sc.g2silk = (sc.g2silk || 0) + 2; sc.g2glass = (sc.g2glass || 0) + 1.5; sc.g2waves = (sc.g2waves || 0) + 1; }
      if (o.br < 100) { sc.g2nebula = (sc.g2nebula || 0) + 1.5; sc.g2bh = (sc.g2bh || 0) + 1; }
      if (o.br > 100) { sc.g2glass = (sc.g2glass || 0) + 1.5; sc.g2ocean = (sc.g2ocean || 0) + 1; }
      if (cols.length) { sc.g2glass = (sc.g2glass || 0) + 1; sc.g2silk = (sc.g2silk || 0) + 1; }
    }
    const vis = window.ydScOrder ? new Set(ydScOrder()) : null;   // a scene hidden in the picker only when it was asked for by name
    const rank = live.filter(([id, i]) => !vis || vis.has(i) || sc[id] > 0).map(([id, i]) => [id, i, (sc[id] || 0) + Math.random() * .4]).sort((a, b) => b[2] - a[2]);
    const pick = rank[(skip || 0) % Math.max(1, rank.length)];
    if (!pick) return null;
    const tune = {};
    if (o.sp) tune.sp = o.sp; if (o.dn) tune.dn = o.dn; if (o.br) tune.br = o.br; if (o.sat != null) tune.sat = o.sat;
    if (cols.length) { tune.tm = 1; tune.c1 = cols[0]; tune.c2 = cols[1] || shift(cols[0]); tune.ta = o.sat === 0 ? 30 : 55; }
    return {id: pick[0], i: pick[1], tune, cols};
  }
  function shift(hex) {   // a second colour next to the first one (the hue turned by ~40 degrees)
    const n = parseInt(hex.slice(1), 16), r = (n >> 16 & 255) / 255, g = (n >> 8 & 255) / 255, b = (n & 255) / 255;
    const mx = Math.max(r, g, b), mn = Math.min(r, g, b), d = mx - mn; let h = 0; if (d) h = mx === r ? ((g - b) / d) % 6 : mx === g ? (b - r) / d + 2 : (r - g) / d + 4;
    h = (h * 60 + 40 + 360) % 360; const s = mx ? d / mx : 0, v = mx, c = v * s, x = c * (1 - Math.abs((h / 60) % 2 - 1)), m = v - c;
    const [R, G, B] = h < 60 ? [c, x, 0] : h < 120 ? [x, c, 0] : h < 180 ? [0, c, x] : h < 240 ? [0, x, c] : h < 300 ? [x, 0, c] : [c, 0, x];
    return '#' + [R, G, B].map(q => Math.round((q + m) * 255).toString(16).padStart(2, '0')).join('');
  }
  function describe(r) {
    const n = SC()[r.i] ? SC()[r.i][1].split('|')[state.uiLang !== 'EN' ? 0 : 1] : r.id, p = [n], T = r.tune;
    if (T.sp) p.push(T.sp > 100 ? L('швидко', 'fast') : L('повільно', 'slow'));
    if (T.dn) p.push(T.dn > 100 ? L('густо', 'dense') : L('просторо', 'airy'));
    if (T.br) p.push(T.br > 100 ? L('яскраво', 'bright') : L('темно', 'dark'));
    if (T.sat === 0) p.push(L('чорно-біло', 'black and white')); else if (T.sat) p.push(T.sat > 100 ? L('соковито', 'vivid') : L('пастельно', 'pastel'));
    if (T.tm === 1) p.push(L('твої кольори', 'your colours'));
    return p.join(' · ');
  }

  /* ---------- applying + undo ---------- */
  let before = null, lastText = '', skip = 0, lastRes = null;
  function apply(r) {
    if (!r) return false;
    if (!before) before = {scene: state.scene | 0, gt: JSON.parse(JSON.stringify(state.gt || {f: 1, s: {}}))};
    if (!state.gt) state.gt = {f: 1, s: {}}; if (!state.gt.s) state.gt.s = {};
    state.gt.s[r.id] = Object.assign({}, r.tune);
    if (window.ydMyBgOn && ydMyBgOn()) { before.mb = 1; state.mybg.on = 0; try { if (typeof ydMyBgApply === 'function') ydMyBgApply(); } catch (_) {} }   // an own picture would cover the scene: off (it stays in the library, Undo puts it back)
    if ((state.scene | 0) !== r.i + 1 && typeof ydScSet === 'function') ydScSet(r.i);
    try { save(); } catch (_) {}
    try { if (typeof ydScUi === 'function') ydScUi(); } catch (_) {}
    lastRes = r; return true;
  }
  function undo() {
    if (!before) return;
    state.gt = before.gt;
    const i = before.scene - 1;
    if (i >= 0 && (state.scene | 0) !== before.scene && typeof ydScSet === 'function') ydScSet(i);
    else if (i < 0 && (state.scene | 0) && typeof ydScSet === 'function') ydScSet((state.scene | 0) - 1);   // there was no scene: switch the one we put off again
    if (before.mb && state.mybg) { state.mybg.on = 1; try { if (typeof ydMyBgApply === 'function') ydMyBgApply(); } catch (_) {} }
    try { save(); } catch (_) {}
    before = null; lastRes = null;
  }

  /* ---------- the card ---------- */
  const EX = () => [L('спокійний океан на заході сонця', 'a calm ocean at sunset'), L('неонове місто вночі, швидко', 'neon city at night, fast'), L('ніжний рожевий шовк', 'soft pink silk'),
    L('темний космос, фіолетовий', 'dark space, purple'), L('зимові вогники', 'winter lights'), L('чорно-біла мінімальна', 'minimal black and white')];
  function card(where) {
    const c = mk('div', 'layout-card aw-card'); c.dataset.aw = where;
    const head = mk('div', 'aw-head'); head.append(mk('span', 'aw-spark'), mk('div', 'card-title', L('Опиши шпалеру', 'Describe a wallpaper')));
    c.append(head, mk('p', 'aw-sub', L('Напиши кількома словами, що хочеш бачити — я підберу живу шпалеру, її рух і кольори. Працює без інтернету.', 'Say in a few words what you want to see — I will pick a living wallpaper, its motion and colours. Works offline.')));
    const row = mk('div', 'aw-row'), inp = mk('input', 'aw-in'), go = mk('button', 'aw-go', L('Створити', 'Create'));
    inp.maxLength = 120; inp.placeholder = L('Напр.: спокійний океан на заході сонця', 'E.g. a calm ocean at sunset'); inp.spellcheck = false; inp.autocomplete = 'off'; go.type = 'button';
    row.append(inp, go); c.append(row);
    const chips = mk('div', 'aw-chips'); EX().forEach(x => { const b = mk('button', 'aw-chip', x); b.type = 'button'; b.onclick = () => { inp.value = x; run(); }; chips.append(b); }); c.append(chips);
    const res = mk('div', 'aw-res'); res.hidden = true; c.append(res);
    function run(again) {
      const v = inp.value.trim(); if (!v) { inp.focus(); return; }
      if (!again || v !== lastText) { skip = 0; lastText = v; } else skip++;
      const r = build(v, skip); if (!apply(r)) return;
      res.hidden = false; res.textContent = '';
      const sw = mk('span', 'aw-sw'); if (r.cols.length) sw.style.background = 'linear-gradient(135deg,' + r.tune.c1 + ',' + r.tune.c2 + ')'; else sw.classList.add('aw-own');
      const tx = mk('div', 'aw-rt'); tx.append(mk('b', '', L('Готово', 'Done')), mk('span', '', describe(r)));
      const b1 = mk('button', 'aw-b', L('Ще варіант', 'Another one')), b2 = mk('button', 'aw-b', L('Скасувати', 'Undo')); b1.type = b2.type = 'button';
      b1.onclick = () => run(true); b2.onclick = () => { undo(); res.hidden = true; };
      res.append(sw, tx, b1, b2);
      document.querySelectorAll('.aw-card').forEach(o => { if (o !== c) { const rr = o.querySelector('.aw-res'); if (rr) rr.hidden = true; } });
    }
    go.onclick = () => run(); inp.addEventListener('keydown', e => { if (e.key === 'Enter') { e.preventDefault(); run(); } });
    return c;
  }
  function ensure() {
    const sp = document.querySelector('[data-subpage="scenes"]');
    if (sp && !sp.querySelector('.aw-card')) { const w = sp.querySelector('.wp2-card'); const c = card('sc'); if (w) w.before(c); else sp.prepend(c); }
  }
  const pt = window.aiOnTranslate; window.aiOnTranslate = function () { const r = pt && pt.apply(this, arguments); document.querySelectorAll('.aw-card').forEach(x => x.remove()); ensure(); return r; };
  if (window.ydPages) ydPages(ensure); else ensure();
  window.ydDescribeWallpaper = (text, n) => apply(build(text, n || 0));   // for tests and for the AI chat later
  window.ydDescribeBuild = build;
})();
