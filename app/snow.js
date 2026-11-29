/* ===========================================================================================================================================
   snow.js - Release 1.4 part 25: SNOW over the whole desktop (EDIT -> SNOW).
   state.snow = {on, n: amount, sz: size, sp: speed, wd: wind (-100 left .. 100 right), op: opacity, lay: snow lies on the widgets}
   - one canvas above the widgets (z-index 8, no mouse): flakes in three depths (far = small / slow / pale, near = big / fast / bright) and four kinds: tiny crisp dots, soft
     flakes, six-armed crystals that tumble and twinkle, and a few big blurred "bokeh" flakes; each has its own sway, the wind comes in gusts; ~30 fps;
   - lay = most of the flakes that hit the top edge of a widget stay there and build a snowdrift: a height map per widget that slides into a soft hill, thin at the rounded corners
     (the border-radius of the widget is followed), a soft shadow on the widget face, a bright rim and a few sparkles. It grows over a minute or two; a moved widget's snow melts away;
   - Windows draws the desktop icons itself, above the wallpaper: the snow can only fall BEHIND them (the page cannot paint over them);
   - sleeps with the wallpaper (a fullscreen window over it: html.yd-paused, a paused monitor: html.yd-monpaused, a hidden page) and costs nothing when off;
   - the extra monitors get the change live (script.js: window.snowLive), each monitor draws its own snow.
   =========================================================================================================================================== */
(function () {
  'use strict';
  if (typeof state === 'undefined') return;
  const $ = id => document.getElementById(id), root = document.documentElement;
  const L = (u, e) => state.uiLang === 'EN' ? e : u;
  const DEF = {on: 0, n: 50, sz: 45, sp: 45, wd: 15, op: 85, lay: 1};
  const PRE = [   // key, [UA, EN], values
    ['light',  ['Легкий', 'Light'],      {n: 25,  sz: 30, sp: 30, wd: 10, op: 80}],
    ['normal', ['Звичайний', 'Normal'],  {n: 50,  sz: 45, sp: 45, wd: 15, op: 85}],
    ['calm',   ['Тихий', 'Calm'],        {n: 30,  sz: 75, sp: 18, wd: 0,  op: 90}],
    ['storm',  ['Хуртовина', 'Blizzard'], {n: 100, sz: 55, sp: 90, wd: 70, op: 90}]
  ];
  const S = () => (state.snow && typeof state.snow === 'object') ? state.snow : (state.snow = Object.assign({}, DEF));
  const clamp = (v, lo, hi, d) => { v = Number(v); return isFinite(v) ? Math.max(lo, Math.min(hi, Math.round(v))) : d; };

  /* ---------------- the engine ---------------- */
  const LS = [0.55, 1, 1.55], VS = [0.55, 1, 1.45], WS = [0.5, 1, 1.4], AL = [0.6, 0.88, 1];   // per depth: size, fall speed, wind, brightness
  const WSEL = '.panel,.timer-widget,.daily-widget,.calculator-widget,.pct-widget,.mw-widget,.weather-widget,.chaos-widget,.ai-panel,.media-hub-widget,.wk-widget,.sq-widget,#heroCopy,#analogWrap .analog-clock';   // part 33: snow also settles on the clock (the digital one with the date, the round analog face)
  /* flake kinds: 0 = a tiny crisp dot (far), 1 = a soft flake, 2 = a six-armed crystal that tumbles and twinkles (near), 3 = a big blurred bokeh flake very close to the "camera" */
  const KS = [0.6, 1.25, 2.1, 2.9], KA = [0.9, 0.95, 0.95, 0.42];   // size and brightness per kind
  let wasEd = false, cv = null, cx = null, W = 0, H = 0, raf = 0, last = 0, tm = 0, fl = [], spr = null, caps = [], ghosts = [], capT = 0, rsz = 0, fr = 0, ema = 0, qf = 1;   // ema: the cost of one frame (ms), qf: 1..0.4 = the share of flakes kept when this PC is slow (like the scenes do)

  const rnd = Math.random;
  function kindFor(l) { const r = rnd(); return l === 0 ? (r < 0.7 ? 0 : 1) : l === 1 ? (r < 0.72 ? 1 : 2) : (r < 0.07 ? 3 : r < 0.5 ? 2 : 1); }
  function mk(first, f) {   // a new flake, or (f given) the same object born again at the top: no garbage while it snows
    const r = rnd(), l = r < 0.45 ? 0 : r < 0.8 ? 1 : 2; f = f || {};
    f.x = rnd() * W; f.y = first ? rnd() * H : -12 - rnd() * 30; f.l = l; f.kd = kindFor(l); f.ph = rnd() * 6.28; f.fq = 0.6 + rnd() * 0.9; f.sa = 5 + rnd() * 9; f.k = 0.75 + rnd() * 0.5; f.rot = rnd() * 6.28; f.vr = (rnd() - 0.5) * 1.6; f.tw = rnd() * 6.28;
    return f;
  }
  function want() { const area = Math.max(0.5, (W * H) / (1920 * 1080)); return Math.max(6, Math.min(520, Math.round(S().n * 4.2 * area * qf))); }
  const r0 = () => 1 + S().sz / 100 * 3.6;   // radius of a mid flake, px

  function sprites() {   // four sprites, drawn once (the size is set when drawing, so the size slider needs no rebuild)
    const mkc = (d, fn) => { const c = document.createElement('canvas'); c.width = c.height = d; fn(c.getContext('2d'), d); return c; };
    const disc = (g, d, stops) => { const gr = g.createRadialGradient(d / 2, d / 2, 0, d / 2, d / 2, d / 2); stops.forEach(x => gr.addColorStop(x[0], 'rgba(255,255,255,' + x[1] + ')')); g.fillStyle = gr; g.fillRect(0, 0, d, d); };
    spr = [
      mkc(16, (g, d) => disc(g, d, [[0, 1], [0.55, 0.92], [1, 0]])),
      mkc(32, (g, d) => disc(g, d, [[0, 1], [0.35, 0.82], [1, 0]])),
      mkc(64, (g, d) => {   // a crystal: six arms with two pairs of side branches and a soft glow
        disc(g, d, [[0, 0.5], [0.3, 0.12], [1, 0]]); g.translate(d / 2, d / 2); g.strokeStyle = '#fff'; g.lineCap = 'round';
        for (let a = 0; a < 6; a++) {
          g.save(); g.rotate(a * Math.PI / 3);
          g.lineWidth = 3; g.beginPath(); g.moveTo(0, 0); g.lineTo(0, -28); g.stroke();
          g.lineWidth = 2; g.beginPath(); g.moveTo(0, -12); g.lineTo(-7, -19); g.moveTo(0, -12); g.lineTo(7, -19); g.moveTo(0, -20); g.lineTo(-5, -25); g.moveTo(0, -20); g.lineTo(5, -25); g.stroke();
          g.restore();
        }
      }),
      mkc(64, (g, d) => disc(g, d, [[0, 0.1], [0.7, 0.22], [0.9, 0.4], [1, 0]]))
    ];
  }
  function size() {
    if (!cv) return; W = cv.width = Math.max(1, window.innerWidth); H = cv.height = Math.max(1, window.innerHeight);
    fl.forEach(f => { if (f.x > W) f.x = rnd() * W; if (f.y > H) f.y = rnd() * H; });
  }

  /* ---------------- snowdrifts on the widgets ---------------- */
  const visible = e => { if (!e || e.classList.contains('hidden-element') || e.closest('.editor-overlay')) return false; const c = getComputedStyle(e); return c.display !== 'none' && c.visibility !== 'hidden' && parseFloat(c.opacity) > 0.05; };
  const CW = 5;   // width of one column of a drift (px)
  const maxH = () => 5 + S().sz / 100 * 10;
  function env(c, j) {   // a drift is thin near the rounded corners and thickest in the middle (a smooth step)
    const px = (j + 0.5) * c.w / c.h.length, e = Math.min(px, c.w - px), k = Math.max(0, Math.min(1, (e - 2) / (c.rad + 16)));
    return k * k * (3 - 2 * k);
  }
  const edShell = () => { const o = $('editorOverlay'); return (o && o.classList.contains('open')) ? o.querySelector('.editor-shell') : null; };
  function refreshCaps() {
    const next = [], sh = edShell(), er = sh ? sh.getBoundingClientRect() : null;
    const all = [];
    if (S().lay) document.querySelectorAll(WSEL).forEach(e => { if (!(e.parentElement && e.parentElement.closest(WSEL)) && visible(e)) all.push({e, r: e.getBoundingClientRect()}); });   // every rect is read ONCE (before: again for every pair of widgets)
    all.forEach((a, ai) => {
      const e = a.e, r = a.r; if (r.width < 60 || r.height < 30 || r.top < 20 || r.top > H - 20) return;
      const mx = r.left + r.width / 2, my = r.top + 3;   // another widget lies over the middle of this edge (it comes later in the page): no snow there
      if (all.some((o, oi) => oi !== ai && (e.compareDocumentPosition(o.e) & 4) && o.r.left <= mx && o.r.right >= mx && o.r.top <= my && o.r.bottom >= my)) return;
      const old = caps.find(c => c.e === e), rad = Math.max(0, Math.min(parseFloat(getComputedStyle(e).borderTopLeftRadius) || 0, r.width / 2, r.height / 2));
      let c;
      if (old && Math.abs(old.l - r.left) < 2 && Math.abs(old.t - r.top) < 2 && Math.abs(old.w - r.width) < 2) { old.rad = rad; c = old; }   // the same place: keeps its snow
      else { const m = Math.max(4, Math.round(r.width / CW)); c = {e, l: r.left, t: r.top, w: r.width, rad, h: new Float32Array(m), d: new Float32Array(m), s1: rnd() * 6, s2: rnd() * 6}; }   // moved / new: starts clean
      // the Edit window is see-through and blurred: a drift of a widget BEHIND it would shine through as a white stripe over the window. Such a drift keeps its snow but is not drawn
      c.hid = !!(er && r.left < er.right && r.right > er.left && r.top - 20 < er.bottom && r.top > er.top - 20);
      next.push(c);
    });
    caps.forEach(c => { if (!next.includes(c)) { if (ghosts.length < 16 && !c.hid && c.d.some(x => x > 0.6)) ghosts.push({c, a: 1}); } });   // moved or gone: its snow melts away softly
    caps = next;
  }
  function drop(c, x, rad) {   // a flake stays: the drift grows where it fell and a little around it
    const m = c.h.length, i = Math.max(0, Math.min(m - 1, Math.floor((x - c.l) / (c.w / m)))), dep = 0.7 + rad * 0.32, mx = maxH();
    const add = (j, v) => { if (j >= 0 && j < m) c.h[j] = Math.min(mx * env(c, j), c.h[j] + v); };
    add(i, dep); add(i - 1, dep * 0.55); add(i + 1, dep * 0.55); add(i - 2, dep * 0.2); add(i + 2, dep * 0.2);
  }
  function settle(c, dt) {   // the snow slides into a soft hill (no spikes) and the shown height follows the real one smoothly
    const h = c.h, d = c.d, m = h.length, sl = 1.1, mx = maxH();
    for (let p = 0; p < 2; p++) for (let i = 1; i < m; i++) { const df = h[i] - h[i - 1]; if (df > sl) { const t = (df - sl) / 2; h[i] -= t; h[i - 1] += t; } else if (df < -sl) { const t = (-df - sl) / 2; h[i] += t; h[i - 1] -= t; } }
    const k = Math.min(1, dt * 5); for (let i = 0; i < m; i++) { const lim = mx * env(c, i); if (h[i] > lim) h[i] = lim; d[i] += (h[i] - d[i]) * k; }
  }
  function drawCap(c, a) {
    const m = c.d.length, cw = c.w / m; let a0 = -1, a1 = -1, mxh = 0;
    for (let i = 0; i < m; i++) if (c.d[i] > 0.25) { if (a0 < 0) a0 = i; a1 = i; if (c.d[i] > mxh) mxh = c.d[i]; }
    if (a0 < 0 || mxh < 0.4) return;
    const R = c.rad, bY = x => { if (R <= 0) return c.t; const dx = x < c.l + R ? c.l + R - x : x > c.l + c.w - R ? x - (c.l + c.w - R) : 0; return dx > 0 ? c.t + R - Math.sqrt(Math.max(0, R * R - dx * dx)) : c.t; };   // the top edge of the widget, with its rounded corners
    const px = i => c.l + (i + 0.5) * cw, py = i => bY(px(i)) - c.d[i] * (1 + 0.12 * (Math.sin(i * 1.9 + c.s1) * 0.5 + Math.sin(i * 0.7 + c.s2) * 0.5));
    const xa = c.l + a0 * cw, xb = c.l + (a1 + 1) * cw, base = x => bY(Math.max(c.l, Math.min(c.l + c.w, x)));
    cx.globalAlpha = a;
    // a soft shadow of the drift on the face of the widget
    let g = cx.createLinearGradient(0, c.t, 0, c.t + 9); g.addColorStop(0, 'rgba(70,100,150,.34)'); g.addColorStop(1, 'rgba(70,100,150,0)');
    cx.fillStyle = g; cx.beginPath(); cx.moveTo(xa, base(xa) + 2);
    for (let x = xa; x <= xb; x += cw) cx.lineTo(x, base(x) + 2);
    for (let x = xb; x >= xa; x -= cw) cx.lineTo(x, base(x) + 9);
    cx.closePath(); cx.fill();
    // the drift: a smooth hill, white on top and a little bluish at the bottom
    g = cx.createLinearGradient(0, c.t - mxh, 0, c.t + 3); g.addColorStop(0, '#ffffff'); g.addColorStop(0.5, '#f1f7ff'); g.addColorStop(1, 'rgba(198,216,243,.97)'); cx.fillStyle = g;
    cx.beginPath(); cx.moveTo(xa, base(xa) + 2); cx.lineTo(px(a0), py(a0));
    for (let i = a0; i < a1; i++) cx.quadraticCurveTo(px(i), py(i), (px(i) + px(i + 1)) / 2, (py(i) + py(i + 1)) / 2);
    cx.lineTo(px(a1), py(a1)); cx.lineTo(xb, base(xb) + 2);
    for (let x = xb; x >= xa; x -= cw) cx.lineTo(x, base(x) + 2);
    cx.closePath(); cx.fill();
    // a bright rim on the top and a few sparkles
    cx.strokeStyle = 'rgba(255,255,255,.95)'; cx.lineWidth = 1.2; cx.beginPath(); cx.moveTo(px(a0), py(a0));
    for (let i = a0; i < a1; i++) cx.quadraticCurveTo(px(i), py(i), (px(i) + px(i + 1)) / 2, (py(i) + py(i + 1)) / 2);
    cx.stroke();
    if (mxh > 2.5) for (let k = 0; k < 4; k++) { const i = a0 + (((k * 37 + Math.floor(tm * 1.3 + k * 2.1) * 11) % (a1 - a0 + 1)) + (a1 - a0 + 1)) % (a1 - a0 + 1); cx.globalAlpha = a * (0.5 + 0.5 * Math.sin(tm * 4 + k * 2)); cx.fillStyle = '#fff'; cx.fillRect(px(i) - 0.8, py(i) - 1.6, 1.6, 1.6); }
  }

  function frame(ts) {
    raf = requestAnimationFrame(frame);
    if (document.hidden || root.classList.contains('yd-paused') || root.classList.contains('yd-monpaused')) { last = 0; return; }   // the wallpaper sleeps: nothing is calculated or drawn
    if (window.ydPf && ydPf.still()) { last = 0; return; }   // OPTIMIZATION -> "still picture": the last frame stays
    if (!last) last = ts;
    const eo = $('editorOverlay'), edOpen = !!(eo && eo.classList.contains('open'));   // the blurred Edit window re-blurs the picture under it on every frame: 20 fps there, nobody watches the snow in detail
    if (edOpen !== wasEd) { wasEd = edOpen; capT = 0; }   // the Edit window opened / closed: the drifts under it are decided again at once
    const dtm = ts - last; if (dtm < 1000 / Math.min(edOpen ? 20 : 30, window.ydPf ? ydPf.sceneFps(30) : 30) - 2) return;   // 30 fps by default (the OPTIMIZATION tab lowers it, AFK makes it 1): snow does not need more
    last = ts; const dt = Math.min(dtm, 100) / 1000; tm += dt;
    const s = S(), n = want();
    while (fl.length < n) fl.push(mk(true)); if (fl.length > n) fl.length = n;
    if (!spr) sprites();
    const base = 22 + s.sp * 1.1, gust = 0.8 + 0.2 * Math.sin(tm * 0.31) + 0.12 * Math.sin(tm * 0.83 + 1.3), wind = s.wd / 100 * 150 * gust, rb = r0();
    if (ts - capT > 1200) { capT = ts; refreshCaps(); }
    const t0 = performance.now();
    cx.clearRect(0, 0, W, H);
    // the drifts first: the flakes fall in front of them
    for (let k = 0; k < caps.length; k++) { settle(caps[k], dt); if (!caps[k].hid) drawCap(caps[k], Math.min(1, s.op / 100 * 1.05)); }
    for (let k = ghosts.length - 1; k >= 0; k--) { const gh = ghosts[k]; gh.a -= dt * 1.6; if (gh.a <= 0) { ghosts.splice(k, 1); continue; } drawCap(gh.c, gh.a * Math.min(1, s.op / 100)); }
    let rot = false, lastGa = -1;
    for (let i = 0; i < fl.length; i++) {
      const f = fl[i], py = f.y;
      f.y += base * VS[f.l] * f.k * (f.kd === 2 ? 0.82 + 0.18 * Math.sin(tm * 1.3 + f.ph) : 1) * dt;
      f.x += (wind * WS[f.l] + Math.sin(f.ph + tm * f.fq) * f.sa * (1 + f.l * 0.3)) * dt;
      f.rot += f.vr * dt;
      if (s.lay && f.l > 0 && f.kd !== 3 && caps.length) for (let k = 0; k < caps.length; k++) {   // the two near depths can stay on the top edge of a widget
        const c = caps[k]; if (!c.hid && py < c.t - 1 && f.y >= c.t - 1 && f.x > c.l + 4 && f.x < c.l + c.w - 4 && rnd() < 0.75) { drop(c, f.x, rb * LS[f.l]); f.y = H + 50; break; }
      }
      if (f.y > H + 12) mk(false, f);
      if (f.x > W + 12) f.x -= W + 24; else if (f.x < -12) f.x += W + 24;
      const d = rb * 2 * LS[f.l] * KS[f.kd] * f.k;
      const ga = s.op / 100 * AL[f.l] * KA[f.kd] * (f.kd === 2 ? 0.8 + 0.2 * Math.sin(tm * 2.2 + f.tw) : 1); if (Math.abs(ga - lastGa) > 0.004) { cx.globalAlpha = ga; lastGa = ga; }
      if (f.kd === 2) { const co = Math.cos(f.rot), si = Math.sin(f.rot); cx.setTransform(co, si, -si, co, f.x, f.y); cx.drawImage(spr[2], -d / 2, -d / 2, d, d); rot = true; }
      else { if (rot) { cx.setTransform(1, 0, 0, 1, 0, 0); rot = false; } cx.drawImage(spr[f.kd], f.x - d / 2, f.y - d / 2, d, d); }
    }
    if (rot) cx.setTransform(1, 0, 0, 1, 0, 0);
    cx.globalAlpha = 1; fr++;
    ema = ema ? ema * 0.94 + (performance.now() - t0) * 0.06 : performance.now() - t0;
    if (ema > 9 && qf > 0.4) { qf = Math.max(0.4, qf - 0.1); ema = 0; }   // this PC is slow: fewer flakes, by itself
    else if (ema < 3 && qf < 1 && (fr & 127) === 0) qf = Math.min(1, qf + 0.1);
  }

  function start() {
    if (cv) return;
    cv = document.createElement('canvas'); cv.id = 'snowCanvas'; cv.setAttribute('aria-hidden', 'true'); document.body.append(cv); cx = cv.getContext('2d');
    size(); sprites(); fl = []; caps = []; ghosts = []; last = 0; capT = 0;
    for (let i = 0, n = want(); i < n; i++) fl.push(mk(true));
    raf = requestAnimationFrame(frame);
    window.addEventListener('resize', onResize);
  }
  function stop() {
    if (!cv) return;
    cancelAnimationFrame(raf); raf = 0; window.removeEventListener('resize', onResize);
    cv.remove(); cv = cx = null; fl = []; caps = []; ghosts = []; spr = null;
  }
  function onResize() { clearTimeout(rsz); rsz = setTimeout(() => { size(); caps = []; ghosts = []; }, 150); }
  function apply() { if (S().on) start(); else stop(); if (cv && !S().lay) { caps = []; ghosts = []; } }
  window.ydSnowApply = apply;
  window.ydSnowInfo = () => ({on: !!cv, frames: fr, flakes: fl.length, caps: caps.length, drift: caps.reduce((a, c) => a + c.h.reduce((x, y) => x + y, 0), 0), of: id => caps.filter(c => c.e && c.e.id === id).reduce((a, c) => a + c.h.reduce((x, y) => x + y, 0), 0), maxh: caps.reduce((a, c) => Math.max(a, ...c.d), 0), ms: ema, q: qf});   // for extras/tests

  /* the extra monitors: only state.snow changed in the settings file -> apply it, no page reload (script.js calls this) */
  window.snowLive = function (txt) {
    try { const o = JSON.parse(txt).snow || {}; state.snow = {on: o.on ? 1 : 0, n: clamp(o.n, 1, 100, 50), sz: clamp(o.sz, 0, 100, 45), sp: clamp(o.sp, 0, 100, 45), wd: clamp(o.wd, -100, 100, 15), op: clamp(o.op, 20, 100, 85), lay: o.lay === 0 ? 0 : 1}; apply(); render(); return true; } catch (_) { return false; }
  };

  /* ---------------- the tab ---------------- */
  const el = (t, c, h) => { const e = document.createElement(t); if (c) e.className = c; if (h != null) e.innerHTML = h; return e; };
  const CHG = fn => { fn(); save(); apply(); render(); };
  function sw(on, label, small, onclick) {
    const r = el('div', 'switch-row', '<div class="switch-text"><b>' + label + '</b><small>' + small + '</small></div>');
    const b = el('button', 'switch' + (on ? ' on' : ''), '<i></i>'); b.type = 'button'; b.setAttribute('role', 'switch'); b.setAttribute('aria-checked', String(!!on)); b.onclick = onclick; r.append(b); return r;
  }
  function slider(label, key, lo, hi, unit, fmt) {
    const s = S(), f = el('label', 'ex-field sn-sl'), t = el('span'), v = el('span', 'sn-v'), r = el('input', 'tw-range');
    const show = x => fmt ? fmt(x) : x + unit;
    t.append(label + ' · ', v); r.type = 'range'; r.min = lo; r.max = hi; r.step = 1; r.value = s[key]; v.textContent = show(s[key]);
    r.oninput = () => { S()[key] = +r.value; v.textContent = show(+r.value); apply(); marks(); };
    r.onchange = () => { save(); };
    f.append(t, r); return f;
  }
  let presetBtns = [];
  function curPre() { const s = S(); const p = PRE.find(x => Object.keys(x[2]).every(k => s[k] === x[2][k])); return p ? p[0] : ''; }
  function marks() { const c = curPre(); presetBtns.forEach(b => b.classList.toggle('active', b.dataset.k === c)); }
  function render() {
    const rt = $('snowTabRoot'); if (!rt) return;
    const s = S(); rt.innerHTML = ''; presetBtns = [];
    const head = el('div', 'page-heading'); head.innerHTML = '<div><h2>' + L('СНІГ', 'SNOW') + '</h2><p>' + L('Сніг падає поверх віджетів і всього на робочому столі. Вмикається одним перемикачем, а налаштування нижче можна крутити просто на ходу.', 'Snow falls over the widgets and everything on the desktop. One switch turns it on, and the settings below can be turned live.') + '</p></div>';
    rt.append(head);
    const card = el('div', 'layout-card move-card sn-card');
    card.append(el('div', 'card-title', L('СНІГ НА РОБОЧОМУ СТОЛІ', 'SNOW ON THE DESKTOP')));
    card.append(sw(s.on, L('Увімкнути сніг', 'Snow on'), L('Лише картинка: клік проходить крізь сніг, віджети працюють як завжди', 'A picture only: clicks go through the snow, widgets work as usual'), () => CHG(() => { S().on = S().on ? 0 : 1; })));
    const pf = el('div', 'ex-field'); pf.append(el('span', '', L('Готові налаштування', 'Quick settings')));
    const sg = el('div', 'seg tw-seg sn-pre');
    PRE.forEach(p => { const b = el('button', 'mini-btn', p[1][state.uiLang === 'EN' ? 1 : 0]); b.type = 'button'; b.dataset.k = p[0]; b.onclick = () => CHG(() => Object.assign(S(), p[2])); presetBtns.push(b); sg.append(b); });
    pf.append(sg); card.append(pf);
    card.append(slider(L('Кількість', 'Amount'), 'n', 1, 100, '%'), slider(L('Розмір сніжинок', 'Flake size'), 'sz', 0, 100, '%'), slider(L('Швидкість падіння', 'Fall speed'), 'sp', 0, 100, '%'),
      slider(L('Вітер', 'Wind'), 'wd', -100, 100, '', x => x === 0 ? L('немає', 'none') : (x < 0 ? '← ' : '→ ') + Math.abs(x) + '%'), slider(L('Прозорість', 'Opacity'), 'op', 20, 100, '%'));
    card.append(sw(s.lay, L('Сніг лягає на віджети', 'Snow lies on the widgets'), L('Частина сніжинок залишається на верхньому краї віджета й збирається в маленьку кучугуру. Коли віджет пересунути, вона зникає', 'Some flakes stay on the top edge of a widget and build a small drift. It goes away when the widget is moved'), () => CHG(() => { S().lay = S().lay ? 0 : 1; })));
    const bt = el('div', 'sn-btns'), cl = el('button', 'mini-btn', L('Прибрати кучугури', 'Clear the drifts')), rs = el('button', 'mini-btn', L('Скинути налаштування', 'Reset the settings'));
    cl.type = rs.type = 'button'; cl.onclick = () => { caps = []; ghosts = []; capT = 0; };
    rs.onclick = () => CHG(() => { const on = S().on; state.snow = Object.assign({}, DEF, {on}); });
    bt.append(cl, rs); card.append(bt);
    card.append(el('p', 'mb-lead', L('Значки робочого столу малює сам Windows поверх шпалер, тому сніг падає позаду них. Він також спить, коли поверх шпалер повний екран.', 'Windows draws the desktop icons itself above the wallpaper, so the snow falls behind them. It also sleeps while a fullscreen window covers the wallpaper.')));
    rt.append(card); marks();
  }
  document.addEventListener('click', e => { if (e.target.closest && e.target.closest('[data-tab="snow"]')) render(); });
  document.addEventListener('yd-state', () => { apply(); render(); });
  if (typeof applyTranslations === 'function') { const o = applyTranslations; window.applyTranslations = function () { const r = o.apply(this, arguments); render(); return r; }; }
  const go = () => { apply(); render(); };
  if (document.readyState === 'loading') document.addEventListener('DOMContentLoaded', go); else go();
})();
