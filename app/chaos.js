'use strict';
/* Yamato Desktop 1.2 part 3e - CHAOS WIDGET (chaos.js).
   A small widget with 3 tool slots: SLEDGEHAMMER (click), CHAINSAW (hold and drag), BOMB (click).
   The tool replaces the mouse cursor over the whole screen and breaks the widgets, the clock, the text and the sound bars into pieces
   (every part is a clipped copy of the real element, so the real settings and data are never touched). Chaos points are counted in the widget;
   the RESTORE button (or a restart) puts everything back. Installed / uninstalled in Edit -> WIDGETS -> CHAOS.
   The loop runs only while a tool is in hand or something is flying, so an idle desktop costs nothing. */

Object.assign(i18n.EN, {
  elChaos: 'Chaos', chaosTitle: '// CHAOS',
  chaosWarn: '\u26a0 Hard to optimize: Chaos eats a lot of CPU and GPU, especially the hammer and the chainsaw in windowed (desktop) mode. If it lags, pick the HEAVY set in the OPTIMIZATION tab or break fewer things at once.',
  chaosAddSub: 'A small widget with three tools: sledgehammer, chainsaw and bomb. Smash widgets, the clock and the sound bars to pieces. Chaos points are counted, RESTORE puts everything back.',
  chaosInstallBtn: 'INSTALL CHAOS', chaosUninstallBtn: 'UNINSTALL WIDGET', chaosInstalled: 'INSTALLED', chaosNotInstalled: 'NOT INSTALLED',
  chaosHint: 'Pick a tool in the widget: hammer = hold the handle and swing the mouse, chainsaw = hold and drag, bomb = click. Esc or the right mouse button puts the tool away. Broken things come back with RESTORE or after a restart.',
  chaosResetPts: 'RESET CHAOS POINTS', chaosPtsReset: 'Chaos points reset', chaosMsgInstalled: 'Chaos installed', chaosMsgUninstalled: 'Chaos uninstalled',
  chHammer: 'Hammer', chSaw: 'Saw', chBomb: 'Bomb', chRestore: '\u21ba RESTORE', chRestored: 'Everything is back',
  chRanks: ['Quiet one', 'Pest', 'Wrecker', 'Vandal', 'Apocalypse', 'Chaos god'],
  fsExit: '\u26f6 FULLSCREEN \u00b7 Ctrl+Alt+E or Esc to leave'
});
Object.assign(i18n.UA, {
  chaosWarn: '\u26a0 \u0412\u0430\u0436\u043a\u043e \u043e\u043f\u0442\u0438\u043c\u0456\u0437\u0443\u0432\u0430\u0442\u0438: \u0445\u0430\u043e\u0441 \u0431\u0430\u0433\u0430\u0442\u043e \u0457\u0441\u0442\u044c (\u043f\u0440\u043e\u0446\u0435\u0441\u043e\u0440 \u0456 \u0432\u0456\u0434\u0435\u043e\u043a\u0430\u0440\u0442\u0430), \u043e\u0441\u043e\u0431\u043b\u0438\u0432\u043e \u043a\u0443\u0432\u0430\u043b\u0434\u0430 \u0439 \u0431\u0435\u043d\u0437\u043e\u043f\u0438\u043b\u0430 \u043d\u0430 \u0440\u043e\u0431\u043e\u0447\u043e\u043c\u0443 \u0441\u0442\u043e\u043b\u0456. \u042f\u043a\u0449\u043e \u043b\u0430\u0433\u0430\u0454, \u043e\u0431\u0435\u0440\u0438 \u043d\u0430\u0431\u0456\u0440 \u0421\u0415\u0420\u0419\u041e\u0417\u041d\u0410 \u0443 \u0432\u043a\u043b\u0430\u0434\u0446\u0456 \u041e\u041f\u0422\u0418\u041c\u0406\u0417\u0410\u0426\u0406\u042f \u0430\u0431\u043e \u043b\u0430\u043c\u0430\u0439 \u043c\u0435\u043d\u0448\u0435 \u0437\u0430 \u0440\u0430\u0437.',
  elChaos: '\u0425\u0430\u043e\u0441', chaosTitle: '// \u0425\u0410\u041e\u0421',
  chaosAddSub: '\u041c\u0430\u043b\u0435\u043d\u044c\u043a\u0438\u0439 \u0432\u0456\u0434\u0436\u0435\u0442-\u0441\u043b\u043e\u0442 \u0437 \u0442\u0440\u044c\u043e\u043c\u0430 \u0456\u043d\u0441\u0442\u0440\u0443\u043c\u0435\u043d\u0442\u0430\u043c\u0438: \u043a\u0443\u0432\u0430\u043b\u0434\u0430, \u0431\u0435\u043d\u0437\u043e\u043f\u0438\u043b\u0430 \u0456 \u0431\u043e\u043c\u0431\u0430. \u041b\u0430\u043c\u0430\u0439 \u0432\u0456\u0434\u0436\u0435\u0442\u0438, \u0433\u043e\u0434\u0438\u043d\u043d\u0438\u043a \u0456 \u0441\u043c\u0443\u0436\u043a\u0438 \u0437\u0432\u0443\u043a\u0443 \u043d\u0430 \u0448\u043c\u0430\u0442\u043a\u0438. \u0411\u0430\u043b\u0438 \u0445\u0430\u043e\u0441\u0443 \u043a\u043e\u043f\u043b\u044f\u0442\u044c\u0441\u044f, \u043a\u043d\u043e\u043f\u043a\u0430 \u0412\u0406\u0414\u041d\u041e\u0412\u0418\u0422\u0418 \u043f\u043e\u0432\u0435\u0440\u0442\u0430\u0454 \u0432\u0441\u0435 \u043d\u0430 \u043c\u0456\u0441\u0446\u0435.',
  chaosInstallBtn: '\u0412\u0421\u0422\u0410\u041d\u041e\u0412\u0418\u0422\u0418 \u0425\u0410\u041e\u0421', chaosUninstallBtn: '\u0414\u0415\u0406\u041d\u0421\u0422\u0410\u041b\u042e\u0412\u0410\u0422\u0418 \u0412\u0406\u0414\u0416\u0415\u0422', chaosInstalled: '\u0412\u0421\u0422\u0410\u041d\u041e\u0412\u041b\u0415\u041d\u041e', chaosNotInstalled: '\u041d\u0415 \u0412\u0421\u0422\u0410\u041d\u041e\u0412\u041b\u0415\u041d\u041e',
  chaosHint: '\u041e\u0431\u0435\u0440\u0438 \u0456\u043d\u0441\u0442\u0440\u0443\u043c\u0435\u043d\u0442 \u0443 \u0432\u0456\u0434\u0436\u0435\u0442\u0456: \u043a\u0443\u0432\u0430\u043b\u0434\u0430 \u2014 \u0440\u043e\u0437\u043a\u0440\u0443\u0447\u0443\u0439 \u043c\u0438\u0448\u0435\u044e \u0439 \u0431\u0438\u0439 \u0433\u043e\u043b\u043e\u0432\u043a\u043e\u044e, \u0431\u0435\u043d\u0437\u043e\u043f\u0438\u043b\u0430 \u2014 \u0437\u0430\u0442\u0438\u0441\u043d\u0438 \u0439 \u0432\u0435\u0434\u0438, \u0431\u043e\u043c\u0431\u0430 \u2014 \u043a\u043b\u0456\u043a. Esc \u0430\u0431\u043e \u043f\u0440\u0430\u0432\u0430 \u043a\u043d\u043e\u043f\u043a\u0430 \u043c\u0438\u0448\u0456 \u0445\u043e\u0432\u0430\u0454 \u0456\u043d\u0441\u0442\u0440\u0443\u043c\u0435\u043d\u0442. \u0417\u043b\u0430\u043c\u0430\u043d\u0435 \u043f\u043e\u0432\u0435\u0440\u0442\u0430\u0454\u0442\u044c\u0441\u044f \u043a\u043d\u043e\u043f\u043a\u043e\u044e \u0412\u0406\u0414\u041d\u041e\u0412\u0418\u0422\u0418 \u0430\u0431\u043e \u043f\u0456\u0441\u043b\u044f \u043f\u0435\u0440\u0435\u0437\u0430\u043f\u0443\u0441\u043a\u0443.',
  chaosResetPts: '\u0421\u041a\u0418\u041d\u0423\u0422\u0418 \u0411\u0410\u041b\u0418 \u0425\u0410\u041e\u0421\u0423', chaosPtsReset: '\u0411\u0430\u043b\u0438 \u0445\u0430\u043e\u0441\u0443 \u0441\u043a\u0438\u043d\u0443\u0442\u043e', chaosMsgInstalled: '\u0425\u0430\u043e\u0441 \u0432\u0441\u0442\u0430\u043d\u043e\u0432\u043b\u0435\u043d\u043e', chaosMsgUninstalled: '\u0425\u0430\u043e\u0441 \u0434\u0435\u0456\u043d\u0441\u0442\u0430\u043b\u044c\u043e\u0432\u0430\u043d\u043e',
  chHammer: '\u041a\u0443\u0432\u0430\u043b\u0434\u0430', chSaw: '\u041f\u0438\u043b\u0430', chBomb: '\u0411\u043e\u043c\u0431\u0430', chRestore: '\u21ba \u0412\u0406\u0414\u041d\u041e\u0412\u0418\u0422\u0418', chRestored: '\u0423\u0441\u0435 \u0432\u0456\u0434\u043d\u043e\u0432\u043b\u0435\u043d\u043e',
  chRanks: ['\u0422\u0438\u0445\u043e\u043d\u044f', '\u0428\u043a\u0456\u0434\u043d\u0438\u043a', '\u0420\u0443\u0439\u043d\u0456\u0432\u043d\u0438\u043a', '\u0412\u0430\u043d\u0434\u0430\u043b', '\u0410\u043f\u043e\u043a\u0430\u043b\u0456\u043f\u0441\u0438\u0441', '\u0411\u043e\u0433 \u0445\u0430\u043e\u0441\u0443'],
  fsExit: '\u26f6 \u041f\u041e\u0412\u041d\u0418\u0419 \u0415\u041a\u0420\u0410\u041d \u00b7 Ctrl+Alt+E \u0430\u0431\u043e Esc \u2014 \u0432\u0438\u0439\u0442\u0438'
});

(function () {
  const $ = id => document.getElementById(id);
  const W = $('chaosWidget');
  const SEC = EXTRA;
  /* ---------- saved state: only the points (what is broken is never saved) ---------- */
  (function sanitize() {
    const c = (state.chaos && typeof state.chaos === 'object') ? state.chaos : {};
    state.chaos = {pts: (Number.isFinite(c.pts) && c.pts > 0) ? Math.min(1e12, Math.floor(c.pts)) : 0};
    if (state.hidden && typeof state.hidden.chaos !== 'boolean') state.hidden.chaos = true;
  })();
  window.ydChaosOn = () => false;
  if (!W) return;
  if (SEC) { W.style.display = 'none'; return; }   // extra monitors only show the wallpaper

  const rnd = (a, b) => a + Math.random() * (b - a), clamp = (v, a, b) => Math.min(b, Math.max(a, v)), PI = Math.PI;
  const note = m => { try { if (typeof ydNote === 'function') ydNote('chaos: ' + m); } catch (_) {} };

  /* what can be broken (the widgets, the clocks, the texts and the sound bars; the buttons and this widget never) */
  const TARGETS = ['#heroCopy', '#analogWrap', '#brandText', '#customText1', '#customText2', '#customText3', '#notesPanel', '#progressPanel', '#sysPanel', '#mediaPanel', '#aiPanel',
    '#mwWidget', '#timerWidget', '#dailyWidget', '#calcWidget', '#pctWidget', '#weatherWidget', '#mediaHubWidget', '#wkWidget1', '#wkWidget2', '#wkWidget3', '#wkWidget4', '#calWidget', '#remWidget', '#faceWidget', '#ringsWidget', '#nowpWidget', '#wxsqWidget', '#batrWidget', '#mxBars'];
  const MAXP = 56, MAXPW = 100, SAW_LEN = 20, SAW_MIN_MS = 520;   // part 8.5: SAW_LEN is now only the lower bound; the real path depends on the size of the piece (sawLen), and a cut takes at least SAW_MIN_MS   // MAXPW: the limit of pieces while wood is broken (small shards are cheap canvas chips, not pieces)
  const roots = new Map(), all = [], flying = new Set(), bombs = new Set(), FX = [], CH = [], SD = [];
  let heap = new Float32Array(0), heapOn = false, heapT = 0, heapTm = 0, tool = null, pressed = false, px = -100, py = -100, acc = 0, saveT = 0, raf = 0, last = 0;

  /* ---------- geometry (polygons are lists of [x, y] in the root's own pixels) ---------- */
  const areaOf = p => { let a = 0; for (let i = 0; i < p.length; i++) { const q = p[(i + 1) % p.length]; a += p[i][0] * q[1] - q[0] * p[i][1]; } return Math.abs(a) / 2; };
  const centOf = p => {
    let a = 0, cx = 0, cy = 0;
    for (let i = 0; i < p.length; i++) { const q = p[(i + 1) % p.length], f = p[i][0] * q[1] - q[0] * p[i][1]; a += f; cx += (p[i][0] + q[0]) * f; cy += (p[i][1] + q[1]) * f; }
    if (Math.abs(a) < 1e-6) return [p[0][0], p[0][1]];
    a *= 3; return [cx / a, cy / a];
  };
  function splitPoly(poly, x, y, ang) {   // cut by the line through (x, y); the first part is on the +normal side
    const nx = -Math.sin(ang), ny = Math.cos(ang), A = [], B = [];
    for (let i = 0; i < poly.length; i++) {
      const a = poly[i], b = poly[(i + 1) % poly.length], da = (a[0] - x) * nx + (a[1] - y) * ny, db = (b[0] - x) * nx + (b[1] - y) * ny;
      if (da >= 0) A.push(a); if (da <= 0) B.push(a);
      if ((da > 0 && db < 0) || (da < 0 && db > 0)) { const t = da / (da - db), m = [a[0] + (b[0] - a[0]) * t, a[1] + (b[1] - a[1]) * t]; A.push(m); B.push(m); }
    }
    if (A.length < 3 || B.length < 3 || areaOf(A) < 60 || areaOf(B) < 60) return null;
    return [A, B];
  }
  function inPoly(p, x, y, m) {   // m = margin in px: a point closer than that to an edge does not count
    let c = false;
    for (let i = 0, j = p.length - 1; i < p.length; j = i++) if ((p[i][1] > y) !== (p[j][1] > y) && x < (p[j][0] - p[i][0]) * (y - p[i][1]) / (p[j][1] - p[i][1]) + p[i][0]) c = !c;
    if (!c || !m) return c;
    for (let i = 0, j = p.length - 1; i < p.length; j = i++) {
      const ax = p[j][0], ay = p[j][1], bx = p[i][0], by = p[i][1], dx = bx - ax, dy = by - ay, l2 = dx * dx + dy * dy || 1;
      const t = clamp(((x - ax) * dx + (y - ay) * dy) / l2, 0, 1); if (Math.hypot(x - ax - dx * t, y - ay - dy * t) < m) return false;
    }
    return true;
  }
  const circleHitsRect = (x, y, r, b) => { const cx = clamp(x, b.left, b.right), cy = clamp(y, b.top, b.bottom); return Math.hypot(x - cx, y - cy) <= r; };
  function genCells(w, h, n) {
    let polys = [[[0, 0], [w, 0], [w, h], [0, h]]];
    for (let guard = 0; polys.length < n && guard < n * 4; guard++) {
      polys.sort((a, b) => areaOf(b) - areaOf(a)); const big = polys.shift(), c = centOf(big), s = Math.sqrt(areaOf(big));
      const res = splitPoly(big, c[0] + rnd(-.2, .2) * s, c[1] + rnd(-.2, .2) * s, rnd(0, PI));
      if (res && areaOf(res[0]) > areaOf(big) * .12 && areaOf(res[1]) > areaOf(big) * .12) polys.push(res[0], res[1]); else polys.push(big);
    }
    return polys;
  }

  /* ---------- breakable things ---------- */
  function visibleEl(e) {
    if (!e || e.classList.contains('chaos-gone')) return false;
    const cs = getComputedStyle(e); if (cs.display === 'none' || cs.visibility === 'hidden' || parseFloat(cs.opacity) < .05) return false;
    const r = e.getBoundingClientRect(); return r.width >= 24 && r.height >= 24 && r.right > 0 && r.bottom > 0 && r.left < innerWidth && r.top < innerHeight;
  }
  const breakables = () => TARGETS.map(q => document.querySelector(q)).filter(visibleEl);
  let ec = [], ect = 0;   // the list of breakable things with their rectangles is re-read only every 200 ms (reading it every frame made a swung hammer lag)
  function els() { const n = performance.now(); if (n - ect > 200) { ec = breakables().map(e => [e, e.getBoundingClientRect()]); ect = n; } return ec.filter(a => !roots.has(a[0])); }
  function snapCanvas(cv) {
    const im = document.createElement('img'); try { im.src = cv.toDataURL(); } catch (_) {}
    for (const a of cv.attributes) if (a.name !== 'width' && a.name !== 'height') im.setAttribute(a.name, a.value);
    return im;
  }
  function buildProto(el) {   // a copy that is safe to clone many times: canvases (sound bars) become pictures
    let c;
    if (el.tagName === 'CANVAS') c = snapCanvas(el);
    else {
      c = el.cloneNode(true);
      const s = el.querySelectorAll('canvas'), d = c.querySelectorAll('canvas');
      for (let i = 0; i < s.length && i < d.length; i++) d[i].replaceWith(snapCanvas(s[i]));
    }
    c.classList.add('chaos-piece'); c.classList.remove('chaos-gone', 'hidden-element');
    return c;
  }
  const BASE = 'position:fixed!important;margin:0!important;right:auto!important;bottom:auto!important;box-sizing:border-box!important;max-width:none!important;max-height:none!important;min-width:0!important;min-height:0!important;'
    + 'transition:none!important;animation:none!important;pointer-events:none!important;visibility:visible!important;opacity:1!important;z-index:40!important;box-shadow:none!important;text-shadow:none!important;backdrop-filter:none!important;-webkit-backdrop-filter:none!important;contain:layout paint style;transform:none;';
  function calibrate(root) {   // one test copy tells where "left: 0" really is and how many screen pixels one css pixel is (page zoom, scaled parents)
    const c = root.proto.cloneNode(true), st = (root.proto.getAttribute('style') || '') + ';';
    c.style.cssText = st + BASE + 'left:0px;top:0px;width:' + root.w + 'px;height:' + root.h + 'px;';
    root.parent.appendChild(c);
    const a = c.getBoundingClientRect(); c.style.left = '100px'; c.style.top = '100px'; const b = c.getBoundingClientRect(); c.remove();
    root.fx = (b.left - a.left) / 100 || 1; root.fy = (b.top - a.top) / 100 || 1;
    root.css = st + BASE + 'left:' + ((root.l - a.left) / root.fx).toFixed(2) + 'px!important;top:' + ((root.t - a.top) / root.fy).toFixed(2) + 'px!important;width:'
      + (root.w / root.fx).toFixed(2) + 'px!important;height:' + (root.h / root.fy).toFixed(2) + 'px!important;';
  }
  function makeRoot(el, n) {
    let root = roots.get(el); if (root) return root;
    const r = el.getBoundingClientRect(); if (!(r.width >= 24 && r.height >= 24)) return null;
    root = {el, parent: el.parentNode, l: r.left, t: r.top, w: r.width, h: r.height, proto: buildProto(el), css: '', fx: 1, fy: 1, pieces: [], wood: woodOf(el), rimmed: false};
    calibrate(root); roots.set(el, root);
    const cells = n > 1 ? (root.wood ? genCellsWood(root.w, root.h, clamp(Math.round(root.w * root.h / 9000), 7, Math.round(n * 1.9))) : genCells(root.w, root.h, clamp(Math.round(root.w * root.h / 20000), 4, n))) : [[[0, 0], [root.w, 0], [root.w, root.h], [0, root.h]]];
    cells.forEach(poly => mkPiece(root, poly, 0, 0));
    el.classList.add('chaos-gone');   // the real element only hides; its settings and data are untouched
    return root;
  }
  function mkPiece(root, poly, tx, ty) {
    const area = areaOf(poly), c = centOf(poly), el = root.proto.cloneNode(true);
    const pts = poly.map(p => (p[0] / root.w * 100).toFixed(2) + '% ' + (p[1] / root.h * 100).toFixed(2) + '%').join(',');
    el.style.cssText = root.css + 'clip-path:polygon(' + pts + ');transform-origin:' + (c[0] / root.w * 100).toFixed(2) + '% ' + (c[1] / root.h * 100).toFixed(2) + '%;';
    el.setAttribute('aria-hidden', 'true'); root.parent.appendChild(el);
    const p = {root, el, poly, area, cx: c[0], cy: c[1], rad: Math.sqrt(area) * .5, tx, ty, rot: 0, vx: 0, vy: 0, vr: 0, mode: 0, cut: 0, saw: null, tok: 0, born: performance.now()};
    root.pieces.push(p); all.push(p); if (tx || ty) setT(p);
    if (root.wood && root.rimmed) addRim(p);
    return p;
  }
  function setT(p) { const v = 'translate3d(' + (p.tx / p.root.fx).toFixed(1) + 'px,' + (p.ty / p.root.fy).toFixed(1) + 'px,0) rotate(' + p.rot.toFixed(1) + 'deg)'; if (p.tv === v) return; p.tv = v; p.el.style.transform = v; }
  function killPiece(p) {
    p.el.remove(); flying.delete(p);
    let i = all.indexOf(p); if (i >= 0) all.splice(i, 1);
    i = p.root.pieces.indexOf(p); if (i >= 0) p.root.pieces.splice(i, 1);
  }
  const ck = () => window.ydPf && ydPf.chaosK ? ydPf.chaosK() : 1;   // the optimization level scales the limits
  function maxp() { const k = ck(); for (const r of roots.values()) if (r.wood) return Math.round(MAXPW * k); return Math.round(MAXP * k); }
  function room(n) {   // the oldest pieces lying on the floor make room for new ones
    const mx = maxp();
    if (all.length + n <= mx) return true;
    for (const p of all.slice().sort((a, b) => a.born - b.born)) { if (all.length + n <= mx) break; if (p.mode === 2) killPiece(p); }
    return all.length + n <= mx;
  }
  const gpos = p => [p.root.l + p.cx + p.tx, p.root.t + p.cy + p.ty];
  const rest = p => p.mode === 0 && Math.abs(p.rot) < 1;
  function fracture(p, k, gx, gy) {   // crack one piece into k smaller ones (the first crack goes through the hit point)
    const root = p.root, lx = gx - root.l - p.tx, ly = gy - root.t - p.ty; let polys = [p.poly];
    for (let i = 1; i < k; i++) {
      polys.sort((a, b) => areaOf(b) - areaOf(a)); const big = polys.shift(); let res = null;
      for (let tr = 0; tr < 4 && !res; tr++) {
        const c = centOf(big), s = Math.sqrt(areaOf(big)), at = i === 1 && inPoly(big, lx, ly, 0);
        res = splitPoly(big, at ? lx + rnd(-8, 8) : c[0] + rnd(-.22, .22) * s, at ? ly + rnd(-8, 8) : c[1] + rnd(-.22, .22) * s, rnd(0, PI));
      }
      if (!res) { polys.push(big); break; }
      polys.push(res[0], res[1]);
    }
    if (polys.length < 2) return [p];
    const out = polys.map(q => mkPiece(root, q, p.tx, p.ty)); killPiece(p); return out;
  }
  function fling(p, x, y, power) {
    const g = gpos(p); let dx = g[0] - x, dy = g[1] - y, d = Math.hypot(dx, dy);
    if (d < 2) { const a = rnd(0, 2 * PI); dx = Math.cos(a); dy = Math.sin(a); d = 1; }
    const small = 1.35 - Math.min(1, p.rad / 220) * .7, sp = power * small * rnd(.65, 1.15);
    p.vx = dx / d * sp + rnd(-60, 60); p.vy = dy / d * sp - rnd(120, 380); p.vr = rnd(-480, 480) * (1.2 - Math.min(1, p.rad / 220) * .7);
    if (p.mode === 0) acc += Math.ceil(2 + p.rad / 22);
    if (p.root.wood) { p.vr *= .7; if (p.mode === 0) edgeChips(p, 2 + Math.min(8, p.rad / 14 | 0), Math.atan2(p.vy, p.vx), 260); ensureRim(p.root); }   // wood: heavier, torn fresh edges + chips from the break
    p.mode = 1; p.el.style.willChange = 'transform'; flying.add(p); kick();
  }
  function expire(p) {   // pieces lying on the floor fade away after a while (keeps the page light)
    const tok = ++p.tok, ms = p.area < 2500 ? 2200 : 5000;
    setTimeout(() => {
      if (p.tok !== tok || p.mode !== 2 || !all.includes(p)) return;
      p.el.style.setProperty('transition', 'opacity .6s', 'important'); p.el.style.setProperty('opacity', '0', 'important');
      setTimeout(() => { if (p.tok === tok && all.includes(p)) killPiece(p); }, 650);
    }, ms);
  }

  /* ---------- points ---------- */
  function rankOf(n) { const T = [0, 150, 700, 2000, 6000, 15000]; let i = 0; for (let k = 0; k < T.length; k++) if (n >= T[k]) i = k; return i; }
  function paintPts(pop) {
    const e = $('chPts'); if (!e) return;
    e.textContent = state.chaos.pts.toLocaleString(state.uiLang === 'EN' ? 'en' : 'uk');
    if (pop) { e.classList.remove('pop'); void e.offsetWidth; e.classList.add('pop'); }
    const r = $('chRank'), names = t('chRanks'); if (r) r.textContent = (Array.isArray(names) ? names[rankOf(state.chaos.pts)] : '');
  }
  function addPts(n) {
    if (n <= 0) return; state.chaos.pts = Math.min(1e12, state.chaos.pts + n); paintPts(true);
    clearTimeout(saveT); saveT = setTimeout(() => { try { save(); } catch (_) {} }, 1500);
  }
  function commit(x, y) { if (acc > 0) { addPts(acc); fxText(x, y - 24, '+' + acc); } acc = 0; }

  /* ---------- effects: one transparent canvas (sparks, dust, rings, flashes, +points) ---------- */
  const fc = document.createElement('canvas'); fc.id = 'chaosFx'; fc.style.display = 'none'; document.body.append(fc);   // on only while something is drawn: an empty full-screen layer still costs the graphics card
  const g = fc.getContext('2d', {desynchronized: true}); let FW = 0, FH = 0, fxDirty = false;
  const fit = () => { FW = fc.width = innerWidth; FH = fc.height = innerHeight; heap = new Float32Array(0); heapOn = false; };
  fit(); addEventListener('resize', fit);
  let slow = 0;   // smoothed frame time over budget -> fewer effects
  const addFx = o => { if (FX.length < Math.round((slow > 1 ? 160 : 360) * ck())) FX.push(o); kick(); };
  function sparks(x, y, n, ang, spread) { for (let i = 0; i < n; i++) { const a = ang + rnd(-spread, spread), s = rnd(120, 520); addFx({k: 's', x, y, vx: Math.cos(a) * s, vy: Math.sin(a) * s - 60, life: rnd(.18, .5), max: .5}); } }
  function dust(x, y, n, s0, col) { for (let i = 0; i < n; i++) { const a = rnd(0, 2 * PI), s = rnd(20, s0 || 160); addFx({k: 'd', x, y, vx: Math.cos(a) * s, vy: Math.sin(a) * s - 30, r: rnd(3, 9), life: rnd(.35, .8), max: .8, col}); } }
  const ring = (x, y, R, col) => addFx({k: 'r', x, y, R, col: col || '255,220,150', life: .35, max: .35});
  const fxText = (x, y, s) => addFx({k: 't', x, y, s, life: .9, max: .9});
  function stepFx(dt) {
    if (!FX.length && !CH.length && !SD.length && !heapOn) { if (fxDirty) { g.clearRect(0, 0, FW, FH); fxDirty = false; fc.style.display = 'none'; } return false; }
    if (!fxDirty) fc.style.display = ''; fxDirty = true; g.clearRect(0, 0, FW, FH);
    for (let i = FX.length - 1; i >= 0; i--) {
      const p = FX[i]; p.life -= dt; if (p.life <= 0) { FX.splice(i, 1); continue; }
      const k = p.life / p.max;
      if (p.k === 's') { p.vy += 900 * dt; p.x += p.vx * dt; p.y += p.vy * dt; if (g.globalCompositeOperation !== 'lighter') g.globalCompositeOperation = 'lighter'; g.strokeStyle = 'rgba(255,' + (150 + 90 * k | 0) + ',60,' + k + ')'; g.lineWidth = 2; g.beginPath(); g.moveTo(p.x, p.y); g.lineTo(p.x - p.vx * .03, p.y - p.vy * .03); g.stroke(); }
      else if (p.k === 'd') { p.x += p.vx * dt; p.y += p.vy * dt; p.vx *= .95; p.vy *= .95; if (g.globalCompositeOperation !== 'source-over') g.globalCompositeOperation = 'source-over'; g.fillStyle = 'rgba(' + (p.col || '190,190,200') + ',' + (k * .45).toFixed(3) + ')'; g.beginPath(); g.arc(p.x, p.y, p.r * (1.6 - k * .6), 0, 2 * PI); g.fill(); }
      else if (p.k === 'r') { if (g.globalCompositeOperation !== 'lighter') g.globalCompositeOperation = 'lighter'; g.strokeStyle = 'rgba(' + p.col + ',' + k.toFixed(3) + ')'; g.lineWidth = 3 + 10 * k; g.beginPath(); g.arc(p.x, p.y, p.R * (1 - k), 0, 2 * PI); g.stroke(); }
      else if (p.k === 'f') { g.globalCompositeOperation = 'lighter'; const gr = g.createRadialGradient(p.x, p.y, 0, p.x, p.y, p.R); gr.addColorStop(0, 'rgba(255,240,200,' + k.toFixed(3) + ')'); gr.addColorStop(.4, 'rgba(255,140,50,' + (k * .6).toFixed(3) + ')'); gr.addColorStop(1, 'rgba(255,80,20,0)'); g.fillStyle = gr; g.beginPath(); g.arc(p.x, p.y, p.R, 0, 2 * PI); g.fill(); }
      else if (p.k === 'w') { if (g.globalCompositeOperation !== 'source-over') g.globalCompositeOperation = 'source-over'; g.fillStyle = 'rgba(255,250,235,' + (k * .55).toFixed(3) + ')'; g.fillRect(0, 0, FW, FH); }
      else if (p.k === 'c') { g.globalCompositeOperation = 'source-over'; const a = Math.min(1, k * 2) * .55, gr = g.createRadialGradient(p.x, p.y, 0, p.x, p.y, p.R); gr.addColorStop(0, 'rgba(8,8,10,' + a.toFixed(3) + ')'); gr.addColorStop(1, 'rgba(8,8,10,0)'); g.fillStyle = gr; g.beginPath(); g.arc(p.x, p.y, p.R, 0, 2 * PI); g.fill(); }
      else if (p.k === 'm') { p.x += p.vx * dt; p.y += p.vy * dt; p.vx *= .97; p.vy *= .97; if (g.globalCompositeOperation !== 'source-over') g.globalCompositeOperation = 'source-over'; g.fillStyle = 'rgba(70,70,78,' + (k * .4).toFixed(3) + ')'; g.beginPath(); g.arc(p.x, p.y, p.r * (2 - k), 0, 2 * PI); g.fill(); }
      else if (p.k === 't') { p.y -= 38 * dt; g.globalCompositeOperation = 'source-over'; g.font = '700 20px sans-serif'; g.textAlign = 'center'; g.fillStyle = 'rgba(255,214,102,' + Math.min(1, k * 1.6).toFixed(3) + ')'; g.shadowColor = 'rgba(0,0,0,.7)'; g.shadowBlur = 6; g.fillText(p.s, p.x, p.y); g.shadowBlur = 0; }
    }
    g.globalCompositeOperation = 'source-over';
    const wb = stepWood(dt);
    return FX.length > 0 || wb;
  }

  /* ---------- WOOD (Release 1.2 part 6) ----------
     A widget in a wood design (data-wd 30-33) breaks like a real plank: the cracks follow the grain (horizontal) or snap across it, the broken edges are torn
     (fibres, steps, now and then a long splinter) and show the pale fresh wood, many small shards fly as canvas chips (cheap), the chainsaw throws sawdust
     that falls and lies on the floor as a small heap. The big parts stay real copies of the widget, so the wood texture and the text break with them. */
  const WOODS = {
    30: {rim: '#efcf98', rim2: '#7a4c1e', face: '#a87840', chips: ['#f2d8a4', '#e4bf84', '#cc9d62', '#a87840', '#82592c'], dust: ['240,214,160', '222,186,126', '196,154,98']},
    31: {rim: '#cda273', rim2: '#2b180a', face: '#4f3320', chips: ['#d2a878', '#a97d52', '#7a5232', '#4f3320', '#35200f'], dust: ['205,170,126', '150,110,76', '104,72,46']},
    32: {rim: '#fdeec6', rim2: '#a77a40', face: '#dcc08d', chips: ['#fbe9bd', '#f0d6a0', '#dcc08d', '#c4a368', '#a8854c'], dust: ['250,234,192', '236,212,160', '214,186,130']},
    33: {rim: '#85695a', rim2: '#0c0705', face: '#1c1511', chips: ['#8a6c5a', '#5e473a', '#3a2a21', '#1c1511', '#120d0a'], dust: ['124,98,82', '84,64,52', '52,38,30']}
  };
  const DUSTCSS = []; for (let k = 30; k <= 33; k++) WOODS[k].dust.forEach((c, i) => { DUSTCSS[(k - 30) * 3 + i] = 'rgb(' + c + ')'; });
  const woodOf = el => { const d = el && el.getAttribute ? +el.getAttribute('data-wd') : 0; return WOODS[d] ? d : 0; };
  const woodAng = () => { const r = Math.random(); return r < .58 ? rnd(-.2, .2) : r < .86 ? PI / 2 + rnd(-.5, .5) : rnd(0, PI); };   // the grain runs along x: most cracks follow it, some snap across

  function tearLine(p0, p1, o) {   // the points of a torn break line between p0 and p1 (not counting the ends)
    const dx = p1[0] - p0[0], dy = p1[1] - p0[1], L = Math.hypot(dx, dy), out = [];
    if (L < 16) return out;
    const ux = dx / L, uy = dy / L, nx = -uy, ny = ux, W = o.w || 1e9, H = o.h || 1e9, rough = o.rough || 3, spk = o.spikes || 0;
    const pt = (s, off) => [clamp(p0[0] + ux * s + nx * off, 0, W), clamp(p0[1] + uy * s + ny * off, 0, H)];
    let s = rnd(3, 9);
    while (s < L - 4) {
      const e = Math.sin(PI * s / L), off = rnd(-1, 1) * rough * (.4 + .6 * e);   // the tear meets the border of the widget with no step
      if (spk && L > 46 && s > 10 && s < L - 34 && Math.random() < spk) {   // a splinter: a long thin tooth
        const len = rnd(12, Math.min(38, L * .38)), h = rnd(8, 22) * (Math.random() < .5 ? -1 : 1) * e;
        out.push(pt(s, off), pt(s + len * .14, h), pt(s + len, off * .4)); s += len + rnd(3, 8); continue;
      }
      out.push(pt(s, off)); s += rnd(3.5, 11);
    }
    return out;
  }
  function splitWood(poly, x, y, ang, o) {   // like splitPoly, but the break line is torn; both halves get exactly the same torn line, so they fit together
    const nx = -Math.sin(ang), ny = Math.cos(ang), A = [], B = [], kind = new Map();
    for (let i = 0; i < poly.length; i++) {
      const a = poly[i], b = poly[(i + 1) % poly.length], da = (a[0] - x) * nx + (a[1] - y) * ny, db = (b[0] - x) * nx + (b[1] - y) * ny;
      if (da >= 0) A.push(a); if (da <= 0) B.push(a);
      if ((da > 0 && db < 0) || (da < 0 && db > 0)) { const t = da / (da - db), m = [a[0] + (b[0] - a[0]) * t, a[1] + (b[1] - a[1]) * t]; kind.set(m, da > 0 ? 1 : 0); A.push(m); B.push(m); }
    }
    if (A.length < 3 || B.length < 3 || areaOf(A) < 40 || areaOf(B) < 40) return null;
    const tears = new Map();
    for (let i = 0; i < A.length; i++) {
      const u = A[i], v = A[(i + 1) % A.length];
      if (kind.get(u) === 1 && kind.get(v) === 0 && inPoly(poly, (u[0] + v[0]) / 2, (u[1] + v[1]) / 2, 0)) tears.set(u, {v, J: tearLine(u, v, o || {})});
    }
    if (!tears.size) return [A, B];
    const oA = [], oB = [];
    for (let i = 0; i < A.length; i++) { oA.push(A[i]); const t = tears.get(A[i]); if (t && A[(i + 1) % A.length] === t.v) for (const q of t.J) oA.push(q); }
    for (let i = 0; i < B.length; i++) {
      oB.push(B[i]);
      if (kind.get(B[i]) === 0) { const u = B[(i + 1) % B.length], t = kind.get(u) === 1 ? tears.get(u) : null; if (t && t.v === B[i]) for (let j = t.J.length - 1; j >= 0; j--) oB.push(t.J[j]); }
    }
    return [oA, oB];
  }
  function genCellsWood(w, h, n) {
    let polys = [[[0, 0], [w, 0], [w, h], [0, h]]];
    for (let guard = 0; polys.length < n && guard < n * 5; guard++) {
      polys.sort((a, b) => areaOf(b) - areaOf(a)); const big = polys.shift(), c = centOf(big), s = Math.sqrt(areaOf(big));
      const res = splitWood(big, c[0] + rnd(-.22, .22) * s, c[1] + rnd(-.22, .22) * s, woodAng(), {w, h, rough: 2.8, spikes: .1});
      if (res && areaOf(res[0]) > areaOf(big) * .1 && areaOf(res[1]) > areaOf(big) * .1) polys.push(res[0], res[1]); else polys.push(big);
    }
    return polys;
  }
  function fractureWood(p, k, gx, gy, vx, vy) {   // the blow cracks the plank into k parts: cracks run through the hit point, along the grain, radially and across; tiny parts become flying chips
    const root = p.root, W = WOODS[root.wood], lx = gx - root.l - p.tx, ly = gy - root.t - p.ty, o = {w: root.w, h: root.h, rough: 3.4, spikes: .24};
    let polys = [p.poly];
    for (let i = 0; i < k - 1; i++) {
      let bi = -1, bs = 0;
      polys.forEach((q, j) => { const a = areaOf(q); if (a < 900) return; const c = centOf(q), sc = a / (1 + Math.hypot(c[0] - lx, c[1] - ly) / 70) * (inPoly(q, lx, ly, 0) ? 2.5 : 1); if (sc > bs) { bs = sc; bi = j; } });
      if (bi < 0) break;
      const big = polys.splice(bi, 1)[0]; let res = null;
      for (let tr = 0; tr < 5 && !res; tr++) {
        const c = centOf(big), s = Math.sqrt(areaOf(big)), near = tr < 3 && inPoly(big, lx, ly, 0), sp = 10 + i * 5;
        const r = Math.random(), an = r < .5 ? rnd(-.18, .18) : r < .75 ? Math.atan2(c[1] - ly, c[0] - lx) + rnd(-.3, .3) : PI / 2 + rnd(-.5, .5);
        res = splitWood(big, near ? lx + rnd(-sp, sp) : c[0] + rnd(-.25, .25) * s, near ? ly + rnd(-sp, sp) : c[1] + rnd(-.25, .25) * s, an, o);
      }
      if (!res) { polys.push(big); break; }
      polys.push(res[0], res[1]);
    }
    if (polys.length < 2) return [p];
    let th = 1700; if (polys.filter(q => areaOf(q) >= th).length < 2) th = 250;
    const keep = polys.filter(q => areaOf(q) >= th), small = polys.filter(q => areaOf(q) < th);
    const out = keep.map(q => mkPiece(root, q, p.tx, p.ty)); killPiece(p);
    small.forEach(q => {
      const c = centOf(q), cx = root.l + p.tx + c[0], cy = root.t + p.ty + c[1], a = Math.atan2(cy - gy, cx - gx) + rnd(-.4, .4), s = rnd(240, 640);
      addChip(cx, cy, Math.cos(a) * s + vx * .2, Math.sin(a) * s + vy * .2 - rnd(80, 260), q.map(v => [v[0] - c[0], v[1] - c[1]]), W.face, W.rim); acc += 2;
    });
    return out;
  }
  function freshSegs(p) {   // the edges of the piece that are not the outer border of the widget = the torn / cut edges
    const w = p.root.w, h = p.root.h, e = 1.5, poly = p.poly, out = [];
    for (let i = 0; i < poly.length; i++) {
      const a = poly[i], b = poly[(i + 1) % poly.length];
      if ((a[0] < e && b[0] < e) || (a[0] > w - e && b[0] > w - e) || (a[1] < e && b[1] < e) || (a[1] > h - e && b[1] > h - e)) continue;
      out.push([a, b]);
    }
    return out;
  }
  function addRim(p) {   // a thin svg inside the clipped piece: shade + pale fresh wood along the torn edges
    if (!p.root.wood || p.rim) return;
    const segs = freshSegs(p); if (!segs.length) return;
    const W = WOODS[p.root.wood], d = segs.map(s => 'M' + s[0][0].toFixed(1) + ' ' + s[0][1].toFixed(1) + 'L' + s[1][0].toFixed(1) + ' ' + s[1][1].toFixed(1)).join('');
    const sv = document.createElementNS('http://www.w3.org/2000/svg', 'svg');
    sv.setAttribute('class', 'ch-rim'); sv.setAttribute('viewBox', '0 0 ' + p.root.w.toFixed(1) + ' ' + p.root.h.toFixed(1)); sv.setAttribute('preserveAspectRatio', 'none');
    sv.style.cssText = 'position:absolute;left:0;top:0;width:100%;height:100%;overflow:visible;pointer-events:none;z-index:9';
    sv.innerHTML = '<path d="' + d + '" fill="none" stroke="rgba(0,0,0,.32)" stroke-width="13" stroke-linejoin="round"/><path d="' + d + '" fill="none" stroke="' + W.rim + '" stroke-width="5.2" stroke-linejoin="miter" stroke-miterlimit="3"/><path d="' + d + '" fill="none" stroke="' + W.rim2 + '" stroke-width="1.1" stroke-opacity=".55"/>';
    p.el.appendChild(sv); p.rim = true;
  }
  function ensureRim(root) { if (!root.wood || root.rimmed) return; root.rimmed = true; root.pieces.forEach(addRim); }   // the first break shows the cracks of the whole widget
  function scorch(q, k) { if (!q.root.wood || k > .6) return; q.el.style.filter = 'brightness(' + (.42 + k * .7).toFixed(2) + ') sepia(.35)'; }   // burnt by the bomb
  function edgeChips(p, n, ang, pow) {
    const segs = freshSegs(p); if (!segs.length || !p.root.wood) return;
    for (let i = 0; i < n; i++) { const s = segs[Math.random() * segs.length | 0], t = Math.random(); woodChips(p.root.wood, p.root.l + p.tx + s[0][0] + (s[1][0] - s[0][0]) * t, p.root.t + p.ty + s[0][1] + (s[1][1] - s[0][1]) * t, 1, pow || 240, ang, 1.4); }
  }
  function woodHitFx(wk, x, y, sp, ang) {
    dust(x, y, 8, 200, WOODS[wk].dust[0]); sawdust(wk, x, y, ang + PI, 18 + (sp / 60 | 0), 1.4); woodChips(wk, x, y, 7 + (sp / 140 | 0), 360 + sp * .2, ang, 1.3); ring(x, y, 44, '255,236,200');
  }

  /* chips (small polygons, each one different) + sawdust (fine particles) + the heap on the floor: all drawn on the one effects canvas */
  function chipPoly(len, wid) {   // an irregular sliver, long along the grain
    const n = 5 + (Math.random() * 3 | 0), pts = [];
    for (let i = 0; i < n; i++) { const a = i / n * 2 * PI + rnd(-.25, .25), c = Math.cos(a), s = Math.sin(a), tip = Math.abs(c) > .8 ? 1.22 : 1; pts.push([c * len * .5 * rnd(.72, 1.1) * tip, s * wid * .5 * rnd(.6, 1.15)]); }
    return pts;
  }
  function addChip(x, y, vx, vy, pts, col, edge) { if (CH.length >= 340) CH.shift(); CH.push({x, y, vx, vy, r: rnd(0, 2 * PI), vr: rnd(-15, 15), pts, col, edge, life: rnd(3, 6.5), st: 0}); kick(); }
  function woodChips(wk, x, y, n, pow, ang, spread) {
    const W = WOODS[wk];
    for (let i = 0; i < n; i++) {
      const t = Math.random(), len = t < .58 ? rnd(12, 46) : t < .88 ? rnd(7, 18) : rnd(3, 7), wid = t < .58 ? rnd(1.6, 4.2) : t < .88 ? rnd(4, 9) : rnd(2, 5), a = ang + rnd(-spread, spread), s = pow * rnd(.25, 1);
      addChip(x + rnd(-6, 6), y + rnd(-6, 6), Math.cos(a) * s, Math.sin(a) * s - rnd(60, 260), chipPoly(len, wid), W.chips[Math.random() * W.chips.length | 0], null);
    }
  }
  function sawdust(wk, x, y, ang, n, spread) {   // fine dust thrown out of the kerf (ang = the way it is thrown)
    for (let i = 0; i < n && SD.length < 900; i++) {
      const a = ang + rnd(-(spread || .9), spread || .9), s = rnd(60, 430);
      SD.push({x: x + rnd(-3, 3), y: y + rnd(-3, 3), vx: Math.cos(a) * s, vy: Math.sin(a) * s - rnd(20, 160), r: rnd(.7, 2.4), key: (wk - 30) * 3 + (Math.random() * 3 | 0), life: rnd(.9, 2.6)});
    }
    kick();
  }
  function heapAdd(x, amt) {
    const nb = Math.ceil(FW / 6) + 2; if (heap.length !== nb) heap = new Float32Array(nb);
    const i = clamp(x / 6 | 0, 1, nb - 2); heap[i] += amt;
    for (const j of [i - 1, i + 1]) { const d = heap[i] - heap[j]; if (d > 1.5) { const m = (d - 1.5) * .45; heap[i] -= m; heap[j] += m; } }
    if (heap[i] > 44) heap[i] = 44;
    heapOn = true; heapT = performance.now(); clearTimeout(heapTm); heapTm = setTimeout(kick, 10300);   // the heap stays ~10 s, then melts away
  }
  function stepWood(dt) {   // returns true while something still moves
    const now = performance.now(), fl = FH - 2; let busy = false;
    if (SD.length) {
      const k = Math.exp(-1.7 * dt); busy = true;
      for (let i = SD.length - 1; i >= 0; i--) {
        const s = SD[i]; s.life -= dt; if (s.life <= 0) { SD.splice(i, 1); continue; }
        s.vy += 560 * dt; s.vx *= k; s.vy *= k; s.x += s.vx * dt; s.y += s.vy * dt;
        if (s.y >= fl) { heapAdd(s.x, .05 + s.r * .03); SD.splice(i, 1); }
      }
      const used = {}; for (const s of SD) used[s.key] = 1;
      for (const key in used) { g.fillStyle = DUSTCSS[key]; for (const s of SD) if (s.key == key) { g.globalAlpha = Math.min(1, s.life / .5) * .9; g.fillRect(s.x, s.y, s.r * 1.6, s.r * 1.6); } }
      g.globalAlpha = 1;
    }
    if (CH.length) {
      busy = true;
      for (let i = CH.length - 1; i >= 0; i--) {
        const c = CH[i]; c.life -= dt; if (c.life <= 0) { CH.splice(i, 1); continue; }
        if (!c.st) {
          c.vy += 2100 * dt; c.x += c.vx * dt; c.y += c.vy * dt; c.r += c.vr * dt;
          if (c.y > FH - 2) { c.y = FH - 2; if (Math.abs(c.vy) < 140) { c.st = 1; c.vx = c.vy = c.vr = 0; } else { c.vy *= -.3; c.vx *= .7; c.vr *= .5; } }
          if (c.x < -80 || c.x > FW + 80) { CH.splice(i, 1); continue; }
        }
        const cs = Math.cos(c.r), sn = Math.sin(c.r); g.setTransform(cs, sn, -sn, cs, c.x, c.y); g.globalAlpha = Math.min(1, c.life / .8);
        g.beginPath(); c.pts.forEach((v, j) => { if (j) g.lineTo(v[0], v[1]); else g.moveTo(v[0], v[1]); }); g.closePath();
        g.fillStyle = c.col; g.fill(); g.strokeStyle = c.edge || 'rgba(50,26,8,.55)'; g.lineWidth = c.edge ? 1.8 : .8; g.stroke();
      }
      g.setTransform(1, 0, 0, 1, 0, 0); g.globalAlpha = 1;
    }
    if (heapOn) {
      const fading = now - heapT > 10000; let mx = 0;
      if (fading) for (let i = 0; i < heap.length; i++) if (heap[i] > 0) heap[i] = Math.max(0, heap[i] - dt * 3);
      const hv = i => (heap[i] * 2 + (heap[i - 1] || 0) + (heap[i + 1] || 0)) / 4;
      g.beginPath(); g.moveTo(0, FH);
      for (let i = 0; i < heap.length; i++) { const h = hv(i); if (h > mx) mx = h; g.lineTo(i * 6, FH - h); }
      g.lineTo(FW, FH); g.closePath(); const gr = g.createLinearGradient(0, FH - 44, 0, FH); gr.addColorStop(0, '#dcbd86'); gr.addColorStop(1, '#9c7a48'); g.fillStyle = gr; g.fill();
      g.beginPath(); let pen = false; for (let i = 0; i < heap.length; i++) { const h = hv(i); if (h > .6) { if (pen) g.lineTo(i * 6, FH - h); else { g.moveTo(i * 6, FH - h); pen = true; } } else pen = false; }
      g.strokeStyle = 'rgba(248,230,190,.75)'; g.lineWidth = 1.2; g.stroke();
      if (mx < .05) heapOn = false; else if (fading) busy = true;
    }
    return busy;
  }

  /* ---------- the tools in hand ---------- */
  const LH = 110;   // handle length: the cursor holds the END of the handle, the head hangs LH px away
  const HAMMER = '<svg viewBox="-130 -150 260 180" width="260" height="180"><defs><linearGradient id="chM" x1="0" y1="0" x2="0" y2="1"><stop offset="0" stop-color="#eef2f7"/><stop offset=".5" stop-color="#9aa6b5"/><stop offset="1" stop-color="#46505f"/></linearGradient><linearGradient id="chW" x1="0" x2="1"><stop offset="0" stop-color="#c58d47"/><stop offset="1" stop-color="#6e4318"/></linearGradient></defs>'
    + '<rect x="-5.5" y="-112" width="11" height="116" rx="4" fill="url(#chW)" stroke="#2b1a08" stroke-width="1.5"/><circle cx="0" cy="0" r="8" fill="#3a2410" stroke="#1b1005" stroke-width="1.5"/>'
    + '<rect x="-34" y="-132" width="68" height="42" rx="5" fill="url(#chM)" stroke="#1d232d" stroke-width="2"/><rect x="-34" y="-132" width="10" height="42" rx="3" fill="#000" opacity=".2"/><rect x="24" y="-132" width="10" height="42" rx="3" fill="#000" opacity=".2"/><rect x="-34" y="-132" width="68" height="7" rx="3" fill="#fff" opacity=".35"/></svg>';
  const SAW = '<svg viewBox="-200 -60 240 120" width="240" height="120"><defs><linearGradient id="chO" x1="0" y1="0" x2="0" y2="1"><stop offset="0" stop-color="#ff9a3c"/><stop offset="1" stop-color="#c2500d"/></linearGradient></defs>'
    + '<rect x="-122" y="-10" width="124" height="20" rx="10" fill="#7a8493" stroke="#2a313c" stroke-width="2"/><rect x="-118" y="-7" width="116" height="14" rx="7" fill="none" stroke="#14181e" stroke-width="3.2" stroke-dasharray="5 4" class="ch-chain"/>'
    + '<rect x="-196" y="-30" width="82" height="62" rx="12" fill="url(#chO)" stroke="#5a2605" stroke-width="2"/><rect x="-186" y="-22" width="30" height="14" rx="4" fill="#2b2f36"/><path d="M-176 -30 v-18 h46 v18" fill="none" stroke="#22262d" stroke-width="7" stroke-linecap="round" stroke-linejoin="round"/>'
    + '<circle cx="-140" cy="12" r="9" fill="#2b2f36"/><circle cx="-140" cy="12" r="3.5" fill="#9aa3af"/></svg>';
  const BOMB = '<svg viewBox="-50 -70 100 120" width="100" height="120"><defs><radialGradient id="chB" cx=".35" cy=".3" r=".8"><stop offset="0" stop-color="#6b7280"/><stop offset=".55" stop-color="#242830"/><stop offset="1" stop-color="#0b0d11"/></radialGradient></defs>'
    + '<circle cx="0" cy="0" r="31" fill="url(#chB)" stroke="#000" stroke-width="2"/><ellipse cx="-11" cy="-12" rx="8" ry="5" fill="#fff" opacity=".28" transform="rotate(-35 -11 -12)"/><rect x="-8" y="-40" width="16" height="12" rx="3" fill="#3a3f4a" stroke="#000" stroke-width="1.5"/>'
    + '<path d="M0 -40 C 6 -52 16 -48 22 -52" fill="none" stroke="#c9a15a" stroke-width="3" stroke-linecap="round"/><circle cx="22" cy="-52" r="5" fill="#ffd45a" class="ch-spark"/></svg>';
  const SPR = {hammer: [HAMMER, -130, -150, '130px', '150px'], saw: [SAW, -200, -60, '200px', '60px'], bomb: [BOMB, -50, -70, '50px', '70px']};
  const ICON = {
    hammer: '<svg viewBox="0 0 48 48"><g transform="rotate(35 24 24)"><rect x="21.5" y="3" width="5" height="40" rx="2" fill="currentColor" opacity=".55"/><rect x="9" y="5" width="30" height="15" rx="3" fill="currentColor"/></g></svg>',
    saw: '<svg viewBox="0 0 48 48"><rect x="2" y="15" width="22" height="20" rx="4" fill="currentColor"/><rect x="22" y="21" width="24" height="8" rx="4" fill="none" stroke="currentColor" stroke-width="3" stroke-dasharray="3 2.5"/><path d="M7 15v-6h12v6" fill="none" stroke="currentColor" stroke-width="3" stroke-linecap="round"/></svg>',
    bomb: '<svg viewBox="0 0 48 48"><circle cx="21" cy="29" r="14" fill="currentColor"/><path d="M29 18l5-6 5 2" fill="none" stroke="currentColor" stroke-width="3" stroke-linecap="round"/><circle cx="41" cy="13" r="3" fill="currentColor"/><path d="M41 5v3M47 13h-3M45 8l-2 2" stroke="currentColor" stroke-width="2" stroke-linecap="round"/></svg>'
  };
  const TOOLS = ['hammer', 'saw', 'bomb'];
  const toolEl = document.createElement('div'); toolEl.id = 'chaosTool'; document.body.append(toolEl);
  const catcher = document.createElement('div'); catcher.id = 'chaosCatch'; document.body.append(catcher);
  let hx = 0, hy = 0, hvx = 0, hvy = 0, hcx = 0, hcy = 0, hcool = 0, sawDir = 1;
  let spr = null, ang = 0, angv = 0, lpx = 0, lpy = 0; const sv = {x: 0, y: 0};
  function setSprite(n) {
    const c = SPR[n]; toolEl.innerHTML = c[0]; spr = toolEl.firstElementChild;
    spr.style.left = c[1] + 'px'; spr.style.top = c[2] + 'px'; spr.style.setProperty('--ox', c[3]); spr.style.setProperty('--oy', c[4]);
    ang = 0; angv = 0; th = PI / 2; thv = 0; cvx = cvy = pvx = pvy = wms = 0; hx = px; hy = py + LH; hvx = hvy = 0; hcx = px; hcy = py; hcool = 0; sawDir = 1; sv.x = sv.y = 0; lpx = px; lpy = py; toolEl.classList.remove('run'); placeTool(0, 0);
  }
  function placeTool(jx, jy) { toolEl.style.transform = 'translate(' + (px + jx).toFixed(1) + 'px,' + (py + jy).toFixed(1) + 'px)'; }
  const HM = {drive: 1.05, max: 24, resp: 2.1, grav: 1500, mouse: .5, damp: .26};   // part 8.5: hammer weight (before: drive 1.6, max 32, resp 5, grav 1100, mouse .7, damp .2)
  let th = PI / 2, thv = 0, cvx = 0, cvy = 0, pvx = 0, pvy = 0, wms = 0;
  function stepHammer(dt) {   // the head is on a rod around the cursor (angle th, spin thv). Circle the mouse and the spin is wound up; it keeps spinning and hits whatever the head meets
    const d = Math.max(dt, .001), vx = (px - hcx) / d, vy = (py - hcy) / d; hcx = px; hcy = py;
    const f = Math.min(1, d * 14), ox = cvx, oy = cvy; cvx += (vx - cvx) * f; cvy += (vy - cvy) * f;
    const sp = Math.hypot(cvx, cvy), spo = Math.hypot(ox, oy);
    let wm = 0; if (sp > 140 && spo > 140) wm = clamp(Math.atan2(ox * cvy - oy * cvx, ox * cvx + oy * cvy) / d, -40, 40);   // how fast the mouse path turns
    wms += (wm - wms) * Math.min(1, d * 8);
    const ax = clamp((cvx - pvx) / d, -30000, 30000), ay = clamp((cvy - pvy) / d, -30000, 30000); pvx = cvx; pvy = cvy;
    if (sp > 140) thv += (clamp(wms * HM.drive, -HM.max, HM.max) - thv) * Math.min(1, d * HM.resp) * Math.min(1, sp / 400);   // part 8.5: a HEAVIER hammer: slower to wind up, lower top spin
    const n = 3, h = d / n;
    for (let i = 0; i < n; i++) {
      const acc2 = (HM.grav * Math.cos(th) + HM.mouse * (ax * Math.sin(th) - ay * Math.cos(th))) / LH - HM.damp * thv;
      thv = clamp(thv + acc2 * h, -HM.max, HM.max); th += thv * h;
    }
    hx = px + Math.cos(th) * LH; hy = py + Math.sin(th) * LH;
    hvx = cvx - Math.sin(th) * thv * LH; hvy = cvy + Math.cos(th) * thv * LH;
    hcool -= d; const speed = Math.hypot(hvx, hvy);
    if (hcool <= 0 && speed > 520) { try { if (hammer(hx, hy, speed, hvx, hvy)) { thv *= .9; hcool = .09; } } catch (er) { note('hammer ' + er); } }
    if (spr) spr.style.transform = 'rotate(' + (th * 180 / PI + 90).toFixed(1) + 'deg)';
    placeTool(0, 0);
  }
  function stepTool(dt) {
    if (tool === 'hammer') { stepHammer(dt); return; }
    const d = Math.max(dt, .001), vx = (px - lpx) / d, vy = (py - lpy) / d; lpx = px; lpy = py;
    const f = Math.min(1, dt * 10); sv.x += (vx - sv.x) * f; sv.y += (vy - sv.y) * f;
    let jx = 0, jy = 0;
    if (tool === 'saw') {
      if (Math.abs(sv.x) > 200) sawDir = sv.x >= 0 ? 1 : -1;
      if (Math.hypot(sv.x, sv.y) > 140) ang += (clamp(Math.atan2(sv.y, Math.max(Math.abs(sv.x), 60)) * 180 / PI, -55, 55) - ang) * Math.min(1, dt * 10);
      if (pressed) { jx = rnd(-1.4, 1.4); jy = rnd(-1.4, 1.4); }
      if (spr) spr.style.transform = 'scaleX(' + sawDir + ') rotate(' + ang.toFixed(1) + 'deg)';
      placeTool(jx, jy); return;
    } else { const tg = clamp(sv.x * .03, -35, 35); angv += ((tg - ang) * 160 - angv * 9) * dt; ang += angv * dt; }
    if (spr) spr.style.transform = 'rotate(' + ang.toFixed(1) + 'deg)';
    placeTool(jx, jy);
  }
  function selectTool(n) {
    if (n === tool) n = null;
    tool = n; pressed = false; document.body.classList.toggle('chaos-on', !!n);
    W.querySelectorAll('.ch-tool').forEach(b => { const on = b.dataset.tool === n; b.classList.toggle('on', on); b.setAttribute('aria-pressed', on ? 'true' : 'false'); });
    if (n) { setSprite(n); kick(); } else { toolEl.innerHTML = ''; spr = null; }
  }
  window.ydChaosOn = () => !!tool;
  window.ydChaosDbg = () => ({th, thv, hx, hy, pts: state.chaos.pts, pieces: all.length});

  /* ---------- the tools at work ---------- */
  function hammer(x, y, sp, vx, vy) {   // the head hits at (x, y) with speed sp; returns how many things it hit
    const R = clamp(70 + sp * .04, 80, 140); let hit = 0, wk = 0;
    for (const a of els()) if (circleHitsRect(x, y, 34, a[1]) && makeRoot(a[0], 8)) hit++;
    for (const root of roots.values()) for (const p of root.pieces.slice()) {
      const gp = gpos(p), d = Math.hypot(gp[0] - x, gp[1] - y), under = rest(p) && inPoly(p.poly, x - root.l - p.tx, y - root.t - p.ty, 0);
      if (!under && d > R * .8 + p.rad * .4) continue;
      let list = [p];
      if (root.wood) { wk = root.wood; if (under && p.area > 2200 && room(5)) list = fractureWood(p, clamp(Math.round(p.area / 3600), 5, 14), x, y, vx, vy); }
      else if (under && p.area > 9000 && room(3)) list = fracture(p, p.area > 40000 ? 4 : 3, x, y);
      for (const q of list) {
        const gq = gpos(q), dq = Math.hypot(gq[0] - x, gq[1] - y);
        if (under || dq < R + q.rad) { fling(q, x, y, (260 + sp * .45) * (1 - Math.min(1, dq / (R * 1.6))) + 200); q.vx += vx * .3; q.vy += vy * .3; hit++; }
      }
    }
    if (hit) { if (wk) woodHitFx(wk, x, y, sp, Math.atan2(vy, vx)); else { ring(x, y, 70, '255,255,255'); dust(x, y, 10, 220); sparks(x, y, 6, Math.atan2(vy, vx), .8); } }
    commit(x, y); return hit;
  }
  const sawLen = p => Math.max(SAW_LEN, Math.min(210, Math.sqrt(p.area) * .6));   // a big board needs a long cut, a small shard a short one
  function sawMove(x0, y0, x1, y1) {
    const dx = x1 - x0, dy = y1 - y0, L = Math.hypot(dx, dy); if (L < .5) return;
    const n = Math.max(1, Math.ceil(L / 9)), now = performance.now(), list = els(), hit = new Set();
    for (let i = 1; i <= n; i++) {
      const x = x0 + dx * i / n, y = y0 + dy * i / n;
      for (const [e, r] of list) if (!roots.has(e) && x >= r.left && x <= r.right && y >= r.top && y <= r.bottom) makeRoot(e, 1);
      for (const root of roots.values()) for (const p of root.pieces.slice()) {
        if (p.mode !== 0 || !all.includes(p)) continue;
        const lx = x - root.l - p.tx, ly = y - root.t - p.ty; if (!inPoly(p.poly, lx, ly, 2)) continue;
        hit.add(p);
        if (root.wood) { if (i === n || i % 2 === 0) { const a0 = Math.atan2(dy, dx) + PI; sawdust(root.wood, x, y, Math.atan2(Math.sin(a0) * .5 + .8, Math.cos(a0) * .9), 3 + Math.min(5, L / n | 0), 1); if (Math.random() < .22) woodChips(root.wood, x, y, 1, 280, a0, 1.1); } }
        else if (i === n || i % 2 === 0) sparks(x, y, 2, Math.atan2(dy, dx) + PI * .8, .9);
        if (!p.saw) p.saw = {x: lx, y: ly, len: 0, t: now}; else p.saw.len += L / n;
        if (p.saw.len >= sawLen(p) && now - p.saw.t >= SAW_MIN_MS && now - p.cut > 60 && p.area > 1500 && room(1)) cutPiece(p, lx, ly, Math.hypot(sv.x, sv.y) > 80 ? Math.atan2(sv.y, sv.x) : Math.atan2(dy, dx));
      }
    }
    for (const p of all) if (p.saw && !hit.has(p)) p.saw = null;
    commit(x1, y1);
  }
  function cutPiece(p, lx, ly, a) {
    const wood = p.root.wood, res = wood ? splitWood(p.poly, lx, ly, a, {w: p.root.w, h: p.root.h, rough: 1.9, spikes: .07}) : splitPoly(p.poly, lx, ly, a); p.saw = null;
    if (wood) { const gx = lx + p.root.l + p.tx, gy = ly + p.root.t + p.ty; sawdust(wood, gx, gy, a + PI * .5, 24, 1.3); woodChips(wood, gx, gy, 4, 300, a + PI * .5, 1.2); }
    else sparks(lx + p.root.l + p.tx, ly + p.root.t + p.ty, 10, a + PI, .7);
    if (!res) { p.cut = performance.now(); return; }
    const nx = -Math.sin(a), ny = Math.cos(a), A = mkPiece(p.root, res[0], p.tx, p.ty), B = mkPiece(p.root, res[1], p.tx, p.ty); killPiece(p);
    const sm = A.area <= B.area ? A : B, big = sm === A ? B : A, sg = sm === A ? 1 : -1;   // the smaller part loses its hold and falls, the bigger one stays (moved apart a little)
    sm.vx = nx * sg * rnd(60, 130); sm.vy = ny * sg * rnd(60, 130) - rnd(0, 50); sm.vr = sg * rnd(60, 220); sm.mode = 1; sm.el.style.willChange = 'transform'; flying.add(sm);
    big.vx = -nx * sg * rnd(15, 45); big.vy = rnd(-10, 25); big.vr = -sg * rnd(12, 55); big.mode = 1; big.el.style.willChange = 'transform'; flying.add(big);   // part 8.5: cut THROUGH: the bigger part is released too (it falls slower)
    const gap = wood ? 5 : 3; big.tx -= nx * sg * gap; big.ty -= ny * sg * gap; sm.tx += nx * sg * gap; sm.ty += ny * sg * gap; setT(big); setT(sm); A.cut = B.cut = performance.now();
    acc += 3 + Math.ceil(sm.rad / 30); kick();
    if (wood) { ensureRim(p.root); edgeChips(sm, 5, a + PI * .5, 200); }
  }
  function plantBomb(x, y) {
    const b = document.createElement('div'); b.className = 'ch-bomb'; b.style.left = x + 'px'; b.style.top = y + 'px'; b.innerHTML = BOMB; document.body.append(b);
    const info = {el: b, x, y, t: 0}; bombs.add(info);
    setTimeout(() => b.classList.add('hot'), 450);
    info.t = setTimeout(() => detonate(info), 900);
  }
  function detonate(info) {
    if (!bombs.has(info)) return; bombs.delete(info); clearTimeout(info.t); info.el.remove();
    try { boom(info.x, info.y); } catch (e) { note('boom ' + e); }
  }
  function boom(x, y) {
    const R = 270; addFx({k: 'w', life: .22, max: .22}); addFx({k: 'f', x, y, R: R * 1.15, life: .5, max: .5}); ring(x, y, R, '255,190,110'); ring(x, y, R * .55, '255,255,255');
    addFx({k: 'c', x, y, R: R * .55, life: 8, max: 8}); dust(x, y, 22, 380); for (let i = 0; i < 10; i++) addFx({k: 'm', x: x + rnd(-40, 40), y: y + rnd(-30, 30), vx: rnd(-90, 90), vy: rnd(-160, -40), r: rnd(18, 40), life: rnd(.9, 1.6), max: 1.6});
    sparks(x, y, 36, 0, PI); for (const b of [...bombs]) if (Math.hypot(b.x - x, b.y - y) < R * .85) { clearTimeout(b.t); b.t = setTimeout(() => detonate(b), 110 + Math.random() * 140); }   // chain reaction
    for (const a of els()) if (circleHitsRect(x, y, R * .9, a[1])) makeRoot(a[0], 8);
    for (const root of roots.values()) if (root.wood && circleHitsRect(x, y, R * 1.2, {left: root.l, right: root.l + root.w, top: root.t, bottom: root.t + root.h})) { woodChips(root.wood, x, y, 60, 1050, -PI / 2, PI); sawdust(root.wood, x, y, -PI / 2, 170, PI); dust(x, y, 14, 300, WOODS[root.wood].dust[1]); break; }
    for (const root of roots.values()) for (const p of root.pieces.slice()) {
      const gp = gpos(p), d0 = Math.hypot(gp[0] - x, gp[1] - y); if (d0 > R * 1.4 + p.rad * .5) continue;
      let list = [p];
      if (p.root.wood) { if (d0 < R + p.rad * .5 && rest(p) && p.area > 1800 && room(6)) list = fractureWood(p, d0 < R * .45 ? 12 : 8, x, y, 0, 0); }
      else if (d0 < R + p.rad * .5 && rest(p) && p.area > 3500 && room(3)) list = fracture(p, d0 < R * .45 ? 4 : 3, gp[0], gp[1]);   // close to the blast the parts are shredded smaller
      for (const q of list) { const gq = gpos(q), dq = Math.hypot(gq[0] - x, gq[1] - y); fling(q, x, y, 1250 * (1 - Math.min(1, dq / (R * 1.5))) + 300); scorch(q, dq / R); }
    }
    commit(x, y);
  }
  function restore(silent) {
    for (const p of all.slice()) p.el.remove();
    all.length = 0; flying.clear();
    for (const root of roots.values()) root.el.classList.remove('chaos-gone');
    roots.clear(); bombs.forEach(b => { clearTimeout(b.t); b.el.remove(); }); bombs.clear(); FX.length = 0; CH.length = 0; SD.length = 0; heapOn = false; clearTimeout(heapTm); g.clearRect(0, 0, FW, FH); fxDirty = false; fc.style.display = 'none'; acc = 0; ect = 0;
    if (!silent) toast(t('chRestored'));
  }

  /* ---------- physics of the flying pieces + the loop ---------- */
  function stepPieces(dt) {
    if (!flying.size) return false;
    const fl = innerHeight, wr = innerWidth;
    for (const p of flying) {
      p.vy += 2300 * dt; p.tx += p.vx * dt; p.ty += p.vy * dt; p.rot += p.vr * dt;
      const gp = gpos(p), r = Math.min(p.rad, 90) * .62;
      if (gp[1] + r > fl - 1) {   // the floor: bounce and settle
        p.ty -= gp[1] + r - (fl - 1);
        if (Math.abs(p.vy) < 90) { p.vy = 0; p.vx = 0; p.vr = 0; p.mode = 2; p.el.style.willChange = ''; flying.delete(p); setT(p); expire(p); continue; }
        if (p.root.wood) { if (Math.abs(p.vy) > 260) { woodChips(p.root.wood, gp[0], fl - 3, 2 + (Math.abs(p.vy) / 500 | 0), 180, -PI / 2, .8); dust(gp[0], fl - 4, 2, 90, WOODS[p.root.wood].dust[0]); } p.vy *= -.22; p.vx *= .68; p.vr *= .5; }
        else { p.vy *= -.34; p.vx *= .78; p.vr *= .6; }
      }
      if (gp[0] < r * .5) { p.tx += r * .5 - gp[0]; p.vx = Math.abs(p.vx) * .5; } else if (gp[0] > wr - r * .5) { p.tx -= gp[0] - (wr - r * .5); p.vx = -Math.abs(p.vx) * .5; }
      setT(p);
    }
    return flying.size > 0;
  }
  function kick() { if (!raf && !document.hidden) { last = performance.now(); raf = requestAnimationFrame(loop); } }
  function loop(now) {
    raf = 0; const raw = now - last, dt = clamp(raw / 1000, .001, .035); last = now; slow = clamp(slow + (raw > 26 || (window.ydPf && ydPf.adLevel && ydPf.adLevel() > 0) ? .25 : -.08), 0, 2);
    try {
      let busy = stepPieces(dt); if (stepFx(dt)) busy = true; if (tool) { stepTool(dt); busy = true; }
      if (busy) raf = requestAnimationFrame(loop);
    } catch (e) { note('loop ' + e); }
  }

  /* ---------- the mouse ---------- */
  catcher.addEventListener('pointerdown', e => {
    if (e.button === 2) { selectTool(null); e.preventDefault(); return; }
    if (e.button !== 0 || !tool) return;
    try { catcher.setPointerCapture(e.pointerId); } catch (_) {}
    pressed = true; px = e.clientX; py = e.clientY; e.preventDefault();
    try {
      if (tool === 'saw') toolEl.classList.add('run'); else if (tool === 'bomb') plantBomb(px, py);
    } catch (er) { note(tool + ' ' + er); }
    kick();
  });
  window.addEventListener('pointermove', e => {
    const x0 = px, y0 = py; px = e.clientX; py = e.clientY; if (!tool) return;
    if (pressed && tool === 'saw') { try { sawMove(x0, y0, px, py); } catch (er) { note('saw ' + er); } }
    placeTool(0, 0); kick();
  }, true);
  const release = () => { if (!pressed) return; pressed = false; toolEl.classList.remove('run'); for (const p of all) p.saw = null; };
  ['pointerup', 'pointercancel', 'lostpointercapture'].forEach(n => catcher.addEventListener(n, release));
  addEventListener('blur', release);
  catcher.addEventListener('contextmenu', e => { e.preventDefault(); selectTool(null); });
  document.addEventListener('keydown', e => { if (e.key === 'Escape' && tool) { selectTool(null); e.preventDefault(); e.stopImmediatePropagation(); } }, true);

  /* ---------- the widget itself ---------- */
  function build() {
    W.innerHTML = '<div class="ch-head"><span class="ch-title"></span><b class="ch-pts" id="chPts">0</b></div><div class="ch-tools">'
      + TOOLS.map(k => '<button type="button" class="ch-tool" data-tool="' + k + '" aria-pressed="false">' + ICON[k] + '<span data-l="' + k + '"></span></button>').join('')
      + '</div><div class="ch-foot"><span id="chRank"></span><button type="button" class="ch-restore" id="chRestore"></button></div>';
    W.querySelectorAll('.ch-tool').forEach(b => { b.onclick = e => { e.stopPropagation(); px = e.clientX; py = e.clientY; selectTool(b.dataset.tool); }; if (b.dataset.tool === tool) b.classList.add('on'); });
    $('chRestore').onclick = e => { e.stopPropagation(); restore(); };
    labels();
  }
  function labels() {
    const ti = W.querySelector('.ch-title'); if (ti) ti.textContent = t('chaosTitle');
    const nm = {hammer: 'chHammer', saw: 'chSaw', bomb: 'chBomb'};
    W.querySelectorAll('.ch-tool').forEach(b => { b.querySelector('span').textContent = t(nm[b.dataset.tool]); b.title = t(nm[b.dataset.tool]); });
    const r = $('chRestore'); if (r) r.textContent = t('chRestore'); paintPts(false);
  }

  /* ---------- Edit -> WIDGETS -> CHAOS (install / uninstall / reset points) ---------- */
  function renderEditor() {
    const on = !state.hidden.chaos;
    const st = $('chaosStatus'); if (st) st.textContent = on ? t('chaosInstalled') : t('chaosNotInstalled');
    const bi = $('chaosInstallBtn'); if (bi) bi.style.display = on ? 'none' : 'block';
    const bu = $('chaosUninstallBtn'); if (bu) bu.style.display = on ? 'block' : 'none';
    const ed = $('chaosEditBox'); if (ed) ed.classList.toggle('on', on);
  }
  function install() { state.hidden.chaos = false; setOffsetStyle('chaos'); save(); renderEditor(); toast(t('chaosMsgInstalled')); }
  function uninstall() { selectTool(null); restore(true); state.hidden.chaos = true; setOffsetStyle('chaos'); save(); renderEditor(); toast(t('chaosMsgUninstalled')); }
  (function wire() {
    const bi = $('chaosInstallBtn'); if (bi) bi.onclick = install;
    const bu = $('chaosUninstallBtn'); if (bu) bu.onclick = uninstall;
    const br = $('chaosResetPts'); if (br) br.onclick = () => { state.chaos.pts = 0; paintPts(false); save(); toast(t('chaosPtsReset')); };
  })();

  build(); setOffsetStyle('chaos'); renderEditor();
  const eo = $('editorOverlay');
  if (eo) new MutationObserver(() => { if (eo.classList.contains('open')) { if (tool) selectTool(null); renderEditor(); } }).observe(eo, {attributes: true, attributeFilter: ['class']});
  new MutationObserver(() => { if (tool && document.body.classList.contains('move-mode')) selectTool(null); }).observe(document.body, {attributes: true, attributeFilter: ['class']});
  document.querySelectorAll('.editor-tab').forEach(b => b.addEventListener('click', () => setTimeout(renderEditor, 0)));
  const origTr = applyTranslations;
  applyTranslations = function () { origTr(); labels(); renderEditor(); };
})();
