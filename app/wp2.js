/* wp2.js - 2.0 stage 3: WALLPAPERS THAT FOLLOW YOUR STYLE + tuning of the living (GPU) wallpapers + day / night + the accent from your own picture.
   state.gt = {f: follow the widget style 0/1, s: {sceneId: {sp speed %, dn density %, sat %, br %, tm 0 own colours / 1 two colours, c1, c2, ta tint %}}}
   state.dn = {on, d: day scene id, n: night scene id, h1: day starts (hour), h2: night starts}
   state.mbacc = 1: with an own picture / video on, the accent of the desktop is taken from it
   gl2.js asks ydGlTweak(sceneId) every frame (the answer is cached, it only changes when the settings or the style change). */
(function () {
  'use strict';
  if (typeof state === 'undefined') return;
  const UA = () => state.uiLang === 'UA', L = (u, e) => UA() ? u : e;
  const mk = (t, c, x) => { const e = document.createElement(t); if (c) e.className = c; if (x != null) e.textContent = x; return e; };
  const GT = () => state.gt || (state.gt = {f: 1, s: {}}), DN = () => state.dn || (state.dn = {on: 0, d: '', n: '', h1: 7, h2: 20});
  const SC = () => window.ydSceneList || [];
  const curId = () => { const n = state.scene | 0, s = SC()[n - 1]; return s && !(window.ydMyBgOn && ydMyBgOn()) ? s[0] : ''; };
  const isGl = id => { const s = SC().find(x => x[0] === id); return !!(s && s[4].some(l => l[0] === 'gl')); };
  const nameOf = id => { const s = SC().find(x => x[0] === id); return s ? s[1].split('|')[UA() ? 0 : 1] : id; };
  const rgb = hex => { const h = (window.ydHex ? ydHex(hex) : hex).replace('#', ''), n = parseInt(h, 16) || 0; return [(n >> 16 & 255) / 255, (n >> 8 & 255) / 255, (n & 255) / 255]; };
  const save2 = () => { try { save(); } catch (_) {} cache = {}; };

  /* ---------- what the GPU scenes get ---------- */
  let cache = {}, styleKey = '';
  function styleNow() {   // the widget style and its colours, read from the page (cheap enough every ~half second)
    const cs = getComputedStyle(document.documentElement), a = (cs.getPropertyValue('--accent') || '#8b7bff').trim(), g2 = (cs.getPropertyValue('--yd-g2') || a).trim(), w = state.wg || {};
    const pair = w.m === 3 ? [w.c1, w.c2] : w.m === 2 ? ['#cfd4de', '#8e95a6'] : [a, g2];
    return {ys: state.ys | 0, wg: w.m | 0, a: rgb(pair[0]), b: rgb(pair[1])};
  }
  let sty = null, styT = 0;
  window.ydGlTweak = function (sid) {
    const now = performance.now();
    if (!sty || now - styT > 600) { sty = styleNow(); styT = now; const k = JSON.stringify(sty) + JSON.stringify(GT()); if (k !== styleKey) { styleKey = k; cache = {}; } }   // the settings may also change from another monitor or an undo
    if (cache[sid]) return cache[sid];
    const g = GT(), S = (g.s && g.s[sid]) || {};
    const o = {sp: (S.sp || 100) / 100, zm: (S.dn || 100) / 100, sat: (S.sat == null ? 100 : S.sat) / 100, br: (S.br || 100) / 100, ta: 0, g1: [1, 1, 1], g2: [1, 1, 1]};
    if (S.tm === 1) { o.ta = (S.ta == null ? 45 : S.ta) / 100; o.g1 = rgb(S.c1 || '#7c5cff'); o.g2 = rgb(S.c2 || '#ff4f9a'); }
    else if (g.f) {   // the wallpaper follows the widget style: the same mood on the whole desktop
      if (sty.ys === 3) o.sat *= .12;                                            // Nothing: almost black and white
      else if (sty.ys === 2) { o.ta = .24; o.g1 = sty.a; o.g2 = sty.b; }          // Pixel: toned by the accent, like Material You
      else if (sty.ys === 4) { o.ta = .16; o.g1 = sty.a; o.g2 = sty.b; o.sat *= 1.04; }   // Yamato 2.0: a light veil of the widget colours
      else if (sty.ys === 1) o.sat *= 1.08;                                      // iOS: a touch more vivid
      if (sty.wg === 2) o.sat *= .55;                                            // the widget colour "Glass": calmer
      if (sty.wg === 3 && sty.ys !== 3) { o.ta = Math.max(o.ta, .2); o.g1 = sty.a; o.g2 = sty.b; }
    }
    return (cache[sid] = o);
  };

  /* ---------- day and night ---------- */
  let lastPer = null;
  function dayNight() {
    const d = DN(); if (!d.on || !d.d || !d.n || (window.ydMyBgOn && ydMyBgOn())) { lastPer = null; return; }
    const h = new Date().getHours(), day = d.h1 <= d.h2 ? (h >= d.h1 && h < d.h2) : !(h >= d.h2 && h < d.h1), per = day ? 'd' : 'n';
    if (per === lastPer) return; lastPer = per;
    const id = day ? d.d : d.n, i = SC().findIndex(s => s[0] === id);
    if (i >= 0 && (state.scene | 0) !== i + 1 && typeof ydScSet === 'function') ydScSet(i);
  }
  setInterval(dayNight, 30000); setTimeout(dayNight, 3000);

  /* ---------- the accent from your own picture / video ---------- */
  let accPal = null, accKey = '';
  const cv = document.createElement('canvas'); cv.width = 48; cv.height = 27; const cx = cv.getContext('2d', {willReadFrequently: true});
  function hsv(r, g, b) { const mx = Math.max(r, g, b), mn = Math.min(r, g, b), d = mx - mn; let h = 0; if (d) h = mx === r ? ((g - b) / d) % 6 : mx === g ? (b - r) / d + 2 : (r - g) / d + 4; return [(h * 60 + 360) % 360, mx ? d / mx : 0, mx / 255]; }
  const hex = (r, g, b) => '#' + [r, g, b].map(v => Math.max(0, Math.min(255, Math.round(v))).toString(16).padStart(2, '0')).join('');
  function sample() {
    const m = state.mybg || {}, on = !!(state.mbacc && m.on && m.f), key = on ? m.f : '';
    if (!on) { if (accPal) { accPal = null; accKey = ''; try { applyPalette(); } catch (_) {} } return; }
    const el = document.querySelector('#myBg .mb-m'); if (!el || (el.tagName === 'IMG' && !el.naturalWidth) || (el.tagName === 'VIDEO' && el.readyState < 2)) return;
    if (key === accKey && accPal) return;
    try { cx.drawImage(el, 0, 0, cv.width, cv.height); } catch (_) { return; }
    let px; try { px = cx.getImageData(0, 0, cv.width, cv.height).data; } catch (_) { return; }
    let best = null, bs = -1, ar = 0, ag = 0, ab = 0, n = 0;
    for (let i = 0; i < px.length; i += 4) {
      const r = px[i], g = px[i + 1], b = px[i + 2], [h, s, v] = hsv(r, g, b); ar += r; ag += g; ab += b; n++;
      const score = s * s * (v > .25 ? v : v * .3);
      if (score > bs) { bs = score; best = [r, g, b, h]; }
    }
    if (!best || !n) return;
    ar /= n; ag /= n; ab /= n;
    // make the accent bright enough to read on dark glass
    let [r, g, b] = best; const mx = Math.max(r, g, b, 1), k = mx < 200 ? 200 / mx : 1; r *= k; g *= k; b *= k;
    const warm = 'hsl(' + Math.round((best[3] + 40) % 360) + ' 85% 68%)';
    accPal = {bg: hex(ar * .35, ag * .35, ab * .35), text: '#f3f2f7', accent: hex(r, g, b), warm: window.ydHex ? ydHex(warm) : '#ffb070', panel: hex(ar * .12, ag * .12, ab * .12)};
    accKey = key; try { applyPalette(); } catch (_) {}
  }
  if (typeof window.ydScDef === 'function' && !window.ydScDef._wp2) {
    const base = window.ydScDef;
    window.ydScDef = function () { if (accPal && state.mbacc && window.ydMyBgOn && ydMyBgOn()) return {pal: accPal}; return base.apply(this, arguments); };
    window.ydScDef._wp2 = 1;
  }
  setInterval(sample, 2500);
  setInterval(() => { const v = GT().f ? '1' : '0'; if (document.documentElement.dataset.gtf !== v) document.documentElement.dataset.gtf = v; }, 1000);

  /* ---------- the card ---------- */
  let card = null, R = {};
  function sw(title, sub, get, set) {
    const row = mk('div', 'switch-row'), tx = mk('div', 'switch-text'), b = mk('button', 'switch'); b.type = 'button'; b.append(mk('i'));
    tx.append(mk('b', '', title), mk('small', '', sub)); row.append(tx, b);
    b.onclick = () => { set(!b.classList.contains('on')); save2(); paint(); };
    row._p = () => b.classList.toggle('on', !!get());
    return row;
  }
  function range(label, min, max, unit, get, set) {
    const r = mk('div', 'mb2-row'), i = mk('input'), v = mk('span', 'mb2-v'); i.type = 'range'; i.min = min; i.max = max; i.step = 5;
    i.oninput = () => { set(+i.value); v.textContent = i.value + unit; i.style.setProperty('--pn', String((i.value - min) / (max - min))); save2(); };
    r.append(mk('span', 'mb2-l', label), i, v);
    r._p = () => { const x = get(); if (document.activeElement !== i) i.value = x; v.textContent = x + unit; i.style.setProperty('--pn', String((x - min) / (max - min))); };
    return r;
  }
  const S = () => { const id = curId(), g = GT(); g.s = g.s || {}; return g.s[id] || (g.s[id] = {}); };
  function build() {
    const sp = document.querySelector('[data-subpage="scenes"]'); if (!sp || sp.querySelector('.wp2-card')) return;
    const c = card = mk('div', 'layout-card wp2-card'); c.dataset.accDef = 'closed';   // folded: the grid of wallpapers comes first
    c.append(mk('div', 'card-title', L('Шпалера під твій стиль', 'A wallpaper in your style')));
    R.follow = sw(L('Підлаштовувати під стиль віджетів', 'Follow the widget style'), L('Nothing — майже чорно-біла, Pixel — у тонах акценту, Yamato 2.0 — легка вуаль кольорів віджетів', 'Nothing: almost black and white, Pixel: toned by the accent, Yamato 2.0: a light veil of the widget colours'), () => GT().f, v => { GT().f = v ? 1 : 0; });
    c.append(R.follow);
    // tuning of the current living scene
    const tune = R.tune = mk('div', 'wp2-tune');
    R.tname = mk('div', 'wp2-tname');
    R.rows = [
      range(L('Швидкість', 'Speed'), 25, 300, '%', () => S().sp || 100, v => { S().sp = v; }),
      range(L('Щільність', 'Density'), 50, 200, '%', () => S().dn || 100, v => { S().dn = v; }),
      range(L('Насиченість', 'Saturation'), 0, 200, '%', () => S().sat == null ? 100 : S().sat, v => { S().sat = v; }),
      range(L('Яскравість', 'Brightness'), 50, 150, '%', () => S().br || 100, v => { S().br = v; })
    ];
    const cr = mk('div', 'mb2-row'), segb = mk('div', 'mb2-seg');
    [[0, L('Свої кольори', 'Its own colours')], [1, L('Два мої кольори', 'My two colours')]].forEach(([v, n]) => { const b = mk('button', '', n); b.type = 'button'; b.dataset.v = v; b.onclick = () => { S().tm = v; save2(); paint(); }; segb.append(b); });
    const c1 = mk('input'), c2 = mk('input'); c1.type = c2.type = 'color';
    c1.oninput = () => { S().c1 = c1.value; S().tm = 1; save2(); paint(); }; c2.oninput = () => { S().c2 = c2.value; S().tm = 1; save2(); paint(); };
    R.cols = mk('span', 'wp2-cols'); R.cols.append(c1, c2); R.c1 = c1; R.c2 = c2;
    cr.append(mk('span', 'mb2-l', L('Колір', 'Colour')), segb, R.cols); R.seg = segb;
    R.amt = range(L('Сила кольору', 'Colour strength'), 10, 100, '%', () => S().ta == null ? 45 : S().ta, v => { S().ta = v; });
    const rs = mk('button', 'ydg-reset', L('Скинути цю шпалеру', 'Reset this wallpaper')); rs.type = 'button'; rs.onclick = () => { const g = GT(); delete g.s[curId()]; save2(); paint(); };
    tune.append(R.tname, ...R.rows, cr, R.amt, rs);
    R.none = mk('p', 'wp2-none', L('Увімкни живу шпалеру (✨ 2.0 Живі), щоб налаштувати її швидкість, щільність і кольори.', 'Switch on a living wallpaper (✨ 2.0 Living) to tune its speed, density and colours.'));
    c.append(tune, R.none);
    // day and night
    const dn = mk('div', 'wp2-dn');
    R.dnSw = sw(L('День і ніч', 'Day and night'), L('Одна шпалера вдень, інша вночі — міняються самі', 'One wallpaper by day, another at night: they change by themselves'), () => DN().on, v => { DN().on = v ? 1 : 0; lastPer = null; dayNight(); });
    const selRow = (label, key) => {
      const r = mk('div', 'mb2-row'), s = mk('select', 'ydg-sel');
      s.onchange = () => { DN()[key] = s.value; save2(); lastPer = null; dayNight(); };
      r.append(mk('span', 'mb2-l', label), s); r._s = s; return r;
    };
    const hrs = (label, key) => {
      const r = mk('div', 'mb2-row'), s = mk('select', 'ydg-sel wp2-h');
      for (let h = 0; h < 24; h++) { const o = mk('option', '', String(h).padStart(2, '0') + ':00'); o.value = h; s.append(o); }
      s.onchange = () => { DN()[key] = +s.value; save2(); lastPer = null; dayNight(); };
      r.append(mk('span', 'mb2-l', label), s); r._s = s; return r;
    };
    R.dRow = selRow(L('Вдень', 'By day'), 'd'); R.nRow = selRow(L('Вночі', 'At night'), 'n');
    R.h1 = hrs(L('День з', 'Day from'), 'h1'); R.h2 = hrs(L('Ніч з', 'Night from'), 'h2');
    const hb = mk('div', 'wp2-hrs'); hb.append(R.h1, R.h2);
    dn.append(R.dnSw, R.dRow, R.nRow, hb);
    c.append(dn);
    // accent from the own picture
    R.acc = sw(L('Акцент зі своєї картинки', 'The accent from your own picture'), L('Коли стоїть твоє фото чи відео, колір віджетів береться з нього', 'With your own photo or video on, the colour of the widgets is taken from it'), () => state.mbacc, v => { state.mbacc = v ? 1 : 0; accKey = ''; if (!v) { accPal = null; try { applyPalette(); } catch (_) {} } else sample(); });
    c.append(R.acc);
    const ph = sp.querySelector('#scZone') || sp.firstElementChild;
    if (ph && ph.parentNode === sp) sp.insertBefore(c, ph); else sp.prepend(c);
    fillScenes(); paint();
  }
  function fillScenes() {
    if (!R.dRow) return;
    const hide = id => !SC().some(s => s[0] === id);
    [R.dRow._s, R.nRow._s].forEach(s => {
      if (s._n === SC().length) return; s._n = SC().length; s.textContent = '';
      const o0 = mk('option', '', L('— обери —', '— choose —')); o0.value = ''; s.append(o0);
      const live = SC().filter(x => x[4].some(l => l[0] === 'gl')), rest = SC().filter(x => !x[4].some(l => l[0] === 'gl') && !/^(g[xbmsho]\d+|l(sprint|tycoon|master))$/.test(x[0]));
      [[L('Живі 2.0', 'Living 2.0'), live], [L('Інші', 'Others'), rest]].forEach(([n, arr]) => { const g = mk('optgroup'); g.label = n; arr.forEach(x => { const o = mk('option', '', x[1].split('|')[UA() ? 0 : 1]); o.value = x[0]; g.append(o); }); s.append(g); });
      void hide;
    });
  }
  function paint() {
    if (!card) return;
    const id = curId(), gl = id && isGl(id);
    R.follow._p(); R.dnSw._p(); R.acc._p();
    R.tune.hidden = !gl; R.none.hidden = !!gl;
    if (gl) {
      R.tname.textContent = nameOf(id);
      R.rows.forEach(r => r._p()); R.amt._p();
      const s = (GT().s || {})[id] || {}, tm = s.tm === 1 ? 1 : 0;
      R.seg.querySelectorAll('button').forEach(b => b.classList.toggle('on', +b.dataset.v === tm));
      R.cols.style.opacity = tm ? '1' : '.4'; R.amt.hidden = !tm;
      if (document.activeElement !== R.c1) R.c1.value = s.c1 || '#7c5cff'; if (document.activeElement !== R.c2) R.c2.value = s.c2 || '#ff4f9a';
    }
    const d = DN(); [R.dRow, R.nRow, R.h1, R.h2].forEach(r => { r.hidden = !d.on; });
    if (document.activeElement !== R.dRow._s) R.dRow._s.value = d.d || ''; if (document.activeElement !== R.nRow._s) R.nRow._s.value = d.n || '';
    R.h1._s.value = d.h1; R.h2._s.value = d.h2;
  }
  function start() { build(); }
  if (document.readyState === 'loading') document.addEventListener('DOMContentLoaded', start); else start();
  setInterval(() => { if (!document.querySelector('.wp2-card')) { card = null; R = {}; build(); } else { const ov = document.getElementById('editorOverlay'); if (ov && ov.classList.contains('open')) { fillScenes(); paint(); } } }, 1200);
})();
