'use strict';
/* YD 4.1 - wresize.js (loaded after widgets2.js)
   Every widget gets its own width and height: hover it, then drag the right edge (width), the bottom edge (height) or the corner (both).
   The size snaps to guide lines: a grid of base sizes, the default size and the sizes of the other widgets.
   Alt = no snapping, double-click on a handle = default size, Esc = cancel. The top-left corner of the widget stays where it is. */
(function () {
  if (typeof state === 'undefined' || typeof SECONDARY === 'undefined') return;
  const SEL = {timer: '#timerWidget', daily: '#dailyWidget', calc: '#calcWidget', pct: '#pctWidget', musicw: '#mwWidget', aiPanel: '#aiPanel', weather: '#weatherWidget', notesPanel: '#notesPanel', progressPanel: '#progressPanel', sysPanel: '#sysPanel', mediaPanel: '#mediaPanel', chaos: '#chaosWidget', mediaHub: '#mediaHubWidget', wk1: '#wkWidget1', wk2: '#wkWidget2', wk3: '#wkWidget3', wk4: '#wkWidget4', cal: '#calWidget', rem: '#remWidget', face: '#faceWidget', rings: '#ringsWidget', nowp: '#nowpWidget', wxsq: '#wxsqWidget', batr: '#batrWidget'};
  const KEYS = Object.keys(SEL), ALL = KEYS.map(k => SEL[k]).join(',');
  const DEF = [400, 240], DEFH = {calc: 262, timer: 208, daily: 216, pct: 200, weather: 224, mediaHub: 400, wk1: 300, wk2: 300, wk3: 300, wk4: 300}, DEFC = {calc: 9, timer: 9, daily: 9, pct: 9, weather: 9}, PANELS = ['notesPanel', 'progressPanel', 'sysPanel', 'mediaPanel'], MIN = [180, 170], MAX = [900, 1000], STEP = 60, SNAP_PX = 18, NEAR = 130;
  const el = k => document.querySelector(SEL[k]);
  const wgsNow = () => parseFloat(getComputedStyle(document.documentElement).getPropertyValue('--wgs')) || 1;
  const sizeOf = k => {
    const z = state.wz && state.wz.s && state.wz.s[k]; if (z) return z;
    if (PANELS.includes(k)) { const e = document.querySelector(SEL[k]); if (e && e.offsetWidth) return [Math.round(e.offsetWidth), Math.round(e.offsetHeight)]; }   // the bottom panels: their size now = the default
    if (k === 'musicw') { const e = document.querySelector(SEL.musicw); if (e && e.offsetWidth) { const g = wgsNow(); return [Math.round(e.offsetWidth / g), Math.round(e.offsetHeight / g)]; } }   // Release 1: the player sits in the bottom row, its default size = size of the panels
    return defOf(k);
  };
  const clamp = (v, a, b) => Math.min(b, Math.max(a, v));
  
  const defUpd = () => { DEF[0] = Math.round(innerWidth / 48 * 10 / wgsNow()); DEF[1] = 240; };   // 10 cells wide (the same as --wg-dw in style.css)
  const DEFP = {cal: [200, 200], rem: [200, 200], face: [200, 200], rings: [200, 200], nowp: [200, 200], wxsq: [200, 200], batr: [200, 200]};   // 2.0: the small square widgets (sq2.js) have a fixed square default, same as --wg-w / --wg-h in sq2.css
  const defOf = k => DEFP[k] ? DEFP[k].slice() : [DEFC[k] ?Math.round(DEF[0] * DEFC[k] / 10) : DEF[0], DEFH[k] || DEF[1]];   // same numbers as --wg-w / --wg-h in style.css
  defUpd();
  let hov = null, hideT = 0, RZ = null;

  /* ---------- apply the saved sizes ---------- */
  function apply() {
    defUpd();
    for (const k of KEYS) {
      const e = el(k); if (!e) continue; const z = state.wz.s[k]; e.classList.toggle('wg-custom', !!z);
      if (z) { e.style.setProperty('--wg-w', z[0] + 'px'); e.style.setProperty('--wg-h', z[1] + 'px'); }
      else { e.style.removeProperty('--wg-w'); e.style.removeProperty('--wg-h'); }
    }
    if (hov) place();
  }
  window.wzApply = apply;
  /* 4.2: lock - a locked widget cannot be moved (mouse or arrow keys) and its resize handles are off; sizes can still be typed in */
  const lang = () => state.uiLang === 'EN' ? 1 : 0;
  const NAMES = {timer: ['Таймер', 'Timer'], daily: ['Задачі', 'Daily'], calc: ['Калькулятор', 'Calculator'], pct: ['Відсотки / заряд', 'Percent / battery'], musicw: ['Музика', 'Music'], aiPanel: ['ШІ-помічник', 'AI assistant'], weather: ['Погода', 'Weather'], notesPanel: ['Нотатки', 'Notes'], progressPanel: ['Прогрес', 'Progress'], sysPanel: ['Система', 'System'], mediaPanel: ['Плеєр (панель)', 'Player (panel)'], chaos: ['Хаос', 'Chaos'], cal: ['Календар', 'Calendar'], rem: ['Нагадування', 'Reminders'], face: ['Циферблат', 'Clock face'], rings: ['Комп’ютер', 'Computer'], nowp: ['Зараз грає', 'Now playing'], wxsq: ['Погода (квадрат)', 'Weather (square)'], batr: ['Батареї', 'Batteries']};
  const T = {lock: ['Заблокувати віджет (не посунеш випадково)', 'Lock widget (cannot be moved by accident)'], unlock: ['Розблокувати віджет', 'Unlock widget'], same: ['= як у…', '= same as…'],
    locked: ['Заблоковано', 'Locked'], lockS: ['Заблокувати', 'Lock'], w: ['Ширина', 'Width'], h: ['Висота', 'Height'], def: ['Розмір за замовчуванням', 'Default size']};
  const tt = k => T[k][lang()], nm = k => NAMES[k] ? NAMES[k][lang()] : window.t(chipNames[k]);   // the rest (media hub, own widgets) has its name in script.js
  const isLocked = k => !!(state.wz.lk && state.wz.lk[k]);
  window.wzLocked = isLocked;
  function setLock(k, v) { if (!state.wz.lk) state.wz.lk = {}; if (v) state.wz.lk[k] = 1; else delete state.wz.lk[k]; save(); lockClass(); if (hov) place(); }
  function lockClass() { for (const k of KEYS) { const e = el(k); if (e) e.classList.toggle('wg-locked', isLocked(k)); } }
  /* set a size by number (typed by hand): keeps the top-left corner in place */
  function setSize(k, w, h) {
    const e = el(k); if (!e) return; const r = e.getBoundingClientRect(), R = {k, left0: r.left, top0: r.top}, cur = sizeOf(k);
    w = clamp(Math.round(+w || cur[0]), MIN[0], MAX[0]); h = clamp(Math.round(+h || cur[1]), MIN[1], MAX[1]);
    if (k !== 'musicw' && !PANELS.includes(k) && w === defOf(k)[0] && h === defOf(k)[1]) delete state.wz.s[k]; else state.wz.s[k] = [w, h];
    apply(); if (window.keepCornerExt) keepCornerExt(R, e); save();
  }
  window.wzSetSize = setSize;
  if (SECONDARY) { apply(); return; }   // other monitors only show the sizes

  /* ---------- the handles (one overlay for all widgets, it survives re-drawing of the widgets) ---------- */
  const box = document.createElement('div'); box.id = 'wgRz';
  box.innerHTML = '<div class="wgrz-h wgrz-x" data-m="x"></div><div class="wgrz-h wgrz-y" data-m="y"></div><div class="wgrz-h wgrz-xy" data-m="xy"></div><div class="wgrz-tip"></div>';
  document.body.append(box);
  const hx = box.querySelector('.wgrz-x'), hy = box.querySelector('.wgrz-y'), hxy = box.querySelector('.wgrz-xy'), tip = box.querySelector('.wgrz-tip');
  function put(h, l, t, w, hh) { h.style.left = l + 'px'; h.style.top = t + 'px'; h.style.width = w + 'px'; h.style.height = hh + 'px'; }
  function place() {
    const e = hov && el(hov); if (!e) return; const r = e.getBoundingClientRect();
    put(hx, r.right - 7, r.top + 18, 14, Math.max(24, r.height - 36));
    put(hy, r.left + 18, r.bottom - 7, Math.max(24, r.width - 36), 14);
    put(hxy, r.right - 20, r.bottom - 20, 20, 20);
  }
  function show(k) { clearTimeout(hideT); hideT = 0; hov = k; place(); box.classList.add('on'); }
  function hide() { clearTimeout(hideT); hideT = 0; if (RZ) return; hov = null; box.classList.remove('on'); }
  const blocked = () => !state.wz.on || document.body.classList.contains('sheet-open') || document.body.classList.contains('fm-drag');

  /* ---------- snap points ---------- */
  function cands(k, ax) {
    const m = new Map();   // value -> kind (0 = grid, 1 = default, 2 = size of another widget)
    for (let v = 180; v <= MAX[ax]; v += STEP) if (v >= MIN[ax]) m.set(v, 0);
    m.set(defOf(k)[ax], 1); m.set(sizeOf(k)[1 - ax], 2);   // 4.2: also snaps to its own other side (a square)
    for (const o of KEYS) { if (o === k) continue; const e = el(o); if (!e || state.hidden[o] || !e.offsetWidth) continue; m.set(sizeOf(o)[ax], 2); }
    return [...m.entries()].sort((a, b) => a[0] - b[0]);
  }
  function nearest(list, v, tol) {
    let best = null, bd = tol; for (const [c] of list) { const d = Math.abs(c - v); if (d <= bd) { bd = d; best = c; } } return best;
  }

  /* ---------- dragging ---------- */
  function makeGuides(R) {
    R.g = [];
    [[R.xs, 'gx'], [R.ys, 'gy']].forEach(([list, cls]) => list.forEach(([v, kind]) => {
      const g = document.createElement('div'); g.className = 'wgrz-g ' + cls + (kind ? ' k' + kind : ''); g.dataset.v = v; box.append(g); R.g.push({g, v, ax: cls === 'gx' ? 0 : 1});
    }));
  }
  function drawGuides(R, w, locks) {
    const r = w.getBoundingClientRect();
    for (const o of R.g) {
      const raw = o.ax ? R.cur[1] : R.cur[0], on = (R.m === 'xy' || R.m === (o.ax ? 'y' : 'x')) && Math.abs(o.v - raw) < NEAR;
      o.g.classList.toggle('show', on); o.g.classList.toggle('lock', on && locks[o.ax] === o.v);
      if (!on) continue;
      if (o.ax === 0) { const x = r.left + o.v * R.ux; o.g.style.left = x + 'px'; o.g.style.top = (r.top - 16) + 'px'; o.g.style.height = (r.height + 32) + 'px'; }
      else { const y = r.top + o.v * R.uy; o.g.style.top = y + 'px'; o.g.style.left = (r.left - 16) + 'px'; o.g.style.width = (r.width + 32) + 'px'; }
    }
  }
  function keepCorner(R, w) {   // the widget may be anchored by its right edge: shift it so that the top-left corner stays
    const r = w.getBoundingClientRect(), dx = R.left0 - r.left, dy = R.top0 - r.top;
    if (Math.abs(dx) > .4 || Math.abs(dy) > .4) { const o = state.offsets[R.k]; setOffset(R.k, o[0] + dx / innerWidth * 100, o[1] + dy / innerHeight * 100); }
  }
  window.keepCornerExt = keepCorner;
  function begin(h, e) {
    const k = hov, w = k && el(k); if (!w || isLocked(k)) return;   // 4.2: locked = no handles
    const r = w.getBoundingClientRect(), cur = sizeOf(k).slice();
    RZ = {k, m: h.dataset.m, id: e.pointerId, sx: e.clientX, sy: e.clientY, ux: r.width / cur[0], uy: r.height / cur[1], w0: cur[0], h0: cur[1], cur: cur.slice(),
      left0: r.left, top0: r.top, off0: state.offsets[k].slice(), prev: state.wz.s[k] ? state.wz.s[k].slice() : null, xs: cands(k, 0), ys: cands(k, 1)};
    makeGuides(RZ); try { h.setPointerCapture(e.pointerId); } catch (_) {}
    document.body.classList.add('wgrz-busy'); document.body.dataset.wgm = RZ.m; e.preventDefault(); e.stopPropagation();
  }
  function move(e) {
    const R = RZ, w = el(R.k); if (!w) return;
    const blk = !e.altKey && window.ydGrid && ydGrid.on() && ydGrid.isBlock(R.k), free = e.altKey || blk, lk = [null, null]; let nw = R.w0, nh = R.h0;
    if (R.m !== 'y') { nw = clamp(R.w0 + (e.clientX - R.sx) / R.ux, MIN[0], MAX[0]); R.cur[0] = nw; if (!free) { const s = nearest(R.xs, nw, SNAP_PX / R.ux); if (s != null) { nw = s; lk[0] = s; } } }
    if (R.m !== 'x') { nh = clamp(R.h0 + (e.clientY - R.sy) / R.uy, MIN[1], MAX[1]); R.cur[1] = nh; if (!free) { const s = nearest(R.ys, nh, SNAP_PX / R.uy); if (s != null) { nh = s; lk[1] = s; } } }
    nw = Math.round(nw); nh = Math.round(nh); if (blk) [nw, nh] = ydGrid.fit(nw, nh);   // the block grid: jumps from size to size
    state.wz.s[R.k] = [nw, nh]; apply(); keepCorner(R, w); place(); if (!blk) drawGuides(R, w, lk);
    tip.textContent = blk ? ydGrid.name(nw, nh) : nw + ' \u00d7 ' + nh + (lk[0] != null || lk[1] != null ? '  \u25cf' : '');
    tip.style.left = clamp(e.clientX + 18, 4, innerWidth - 130) + 'px'; tip.style.top = clamp(e.clientY + 18, 4, innerHeight - 34) + 'px'; tip.classList.add('show');
  }
  function end(cancel) {
    const R = RZ; if (!R) return; RZ = null;
    R.g.forEach(o => o.g.remove()); tip.classList.remove('show'); document.body.classList.remove('wgrz-busy'); delete document.body.dataset.wgm;
    if (cancel) { if (R.prev) state.wz.s[R.k] = R.prev; else delete state.wz.s[R.k]; apply(); state.offsets[R.k] = R.off0; setOffset(R.k, R.off0[0], R.off0[1]); }
    save(); place(); if (window.sqTick) sqTick(); if (!cancel && window.ydGrid) setTimeout(() => ydGrid.settle(R.k), 60);
  }
  function reset(h) {
    const k = hov, w = k && el(k); if (!k || !w) return; const r = w.getBoundingClientRect(), R = {k, left0: r.left, top0: r.top};
    if (h.dataset.m === 'xy') delete state.wz.s[k];
    else { const s = sizeOf(k).slice(); s[h.dataset.m === 'x' ? 0 : 1] = defOf(k)[h.dataset.m === 'x' ? 0 : 1]; if (s[0] === defOf(k)[0] && s[1] === defOf(k)[1]) delete state.wz.s[k]; else state.wz.s[k] = s; }
    apply(); keepCorner(R, w); place(); save();
  }

  box.addEventListener('pointerdown', e => { const h = e.target.closest('.wgrz-h'); if (h && e.button === 0 && hov && !RZ) begin(h, e); });
  box.addEventListener('dblclick', e => { const h = e.target.closest('.wgrz-h'); if (h) reset(h); });
  document.addEventListener('pointermove', e => {
    if (RZ) { if (e.pointerId === RZ.id) move(e); return; }
    if (blocked()) { if (hov) hide(); return; }
    const t = e.target; if (!t || !t.closest) return;
    if (box.contains(t)) { clearTimeout(hideT); hideT = 0; return; }
    const w = t.closest(ALL), k = w && KEYS.find(x => el(x) === w);
    if (k && !state.hidden[k] && w.offsetWidth) { show(k); return; }
    if (hov && !hideT) hideT = setTimeout(hide, 300);
  }, true);
  document.addEventListener('pointerup', e => { if (RZ && e.pointerId === RZ.id) end(false); }, true);
  document.addEventListener('pointercancel', e => { if (RZ && e.pointerId === RZ.id) end(true); }, true);
  document.addEventListener('keydown', e => { if (e.key === 'Escape' && RZ) { e.stopPropagation(); end(true); } }, true);
  document.addEventListener('pointerdown', e => { if (!RZ && hov && !box.contains(e.target) && !e.target.closest(ALL)) hide(); }, true);
  window.addEventListener('blur', () => { if (RZ) end(true); });
  addEventListener('resize', () => { apply(); });
  /* ---------- Release 1: clocks have their own size too: digital = font size in px, analog = diameter in px (number in settings, corner handle, double-click / button = automatic) ---------- */
  const CKS = {
    clk: {sel: '#clock', key: 'cpx', zk: 'cs', lo: 40, hi: 320, name: ['Цифровий годинник, px', 'Digital clock, px'], dflt: 100},
    ana: {sel: '.analog-clock', key: 'apx', zk: 'as', lo: 120, hi: 800, name: ['Стрілковий годинник, px', 'Analog clock, px'], dflt: 340}
  };
  /* Release 1.3 part 23: ready sizes the clocks snap to while dragging the corner (free size stays: Alt = no snapping, or type a number) */
  const CK_SNAP = {clk: [48, 64, 80, 96, 112, 128, 160, 192, 224, 256, 288, 320], ana: [160, 200, 240, 280, 340, 400, 480, 560, 640, 720, 800]};
  const ckSnap = (k, v, off) => { if (off) return v; let best = v, bd = 1e9; for (const p of CK_SNAP[k]) { const d = Math.abs(p - v); if (d < bd) { bd = d; best = p; } } return bd <= Math.max(5, v * 0.045) ? best : v; };
  const ckEl = k => document.querySelector(CKS[k].sel);
  function ckStyle(k) {
    const c = CKS[k], e = ckEl(k); if (!e) return; const v = state.clk[c.key];
    e.style.zoom = v ? 1 : state.clk[c.zk] / 100;
    if (k === 'clk') e.style.setProperty('font-size', v ? v + 'px' : '', 'important'); else e.style.width = v ? v + 'px' : '';
  }
  function ckCur(k) {
    const c = CKS[k], v = state.clk[c.key]; if (v) return v; const e = ckEl(k); if (!e) return c.dflt;
    const cs = getComputedStyle(e), b = parseFloat(k === 'clk' ? cs.fontSize : cs.width); return Math.round((b || c.dflt) * state.clk[c.zk] / 100);
  }
  const ckSet = (k, v) => { const c = CKS[k]; state.clk[c.key] = Math.round(clamp(+v || ckCur(k), c.lo, c.hi)); state.clk[c.zk] = 100; };
  const ckReset = k => { const c = CKS[k]; state.clk[c.key] = 0; state.clk[c.zk] = 100; };
  const cbox = document.createElement('div'); cbox.id = 'ckRz'; cbox.innerHTML = '<div class="ckrz-h"></div><div class="ckrz-tip"></div>'; document.body.append(cbox);
  const ch = cbox.firstChild, ctip = cbox.lastChild; let chov = null, chT = 0, CZ = null;
  function ckPlace() { const e = chov && ckEl(chov); if (!e) return; const r = e.getBoundingClientRect(); ch.style.left = (r.right - 20) + 'px'; ch.style.top = (r.bottom - 20) + 'px'; }
  function ckShow(k) { clearTimeout(chT); chT = 0; chov = k; ckPlace(); cbox.classList.add('on'); }
  function ckHide() { clearTimeout(chT); chT = 0; if (CZ) return; chov = null; cbox.classList.remove('on'); }
  function ckAfter() { save(); if (window.w2Apply) w2Apply(); if (typeof w2Build === 'function') try { w2Build(); } catch (_) {} setTimeout(ckPlace, 60); }
  ch.addEventListener('pointerdown', e => {
    if (e.button !== 0 || !chov || CZ) return; const k = chov, el0 = ckEl(k); if (!el0) return; const r = el0.getBoundingClientRect(), c = CKS[k];
    CZ = {k, id: e.pointerId, sx: e.clientX, w0: r.width, v0: ckCur(k), p0: state.clk[c.key], p1: state.clk[c.zk]};
    try { ch.setPointerCapture(e.pointerId); } catch (_) {} document.body.classList.add('wgrz-busy'); e.preventDefault(); e.stopPropagation();
  });
  function ckMove(e) {
    const R = CZ, c = CKS[R.k]; if (!ckEl(R.k)) return;
    const raw = Math.round(clamp(R.v0 * (R.w0 + 2 * (e.clientX - R.sx)) / R.w0, c.lo, c.hi)), v = ckSnap(R.k, raw, e.altKey);   // the clock is centred, so the corner moves by half of the growth: 2 x the mouse shift keeps the corner under the mouse
    state.clk[c.key] = v; state.clk[c.zk] = 100; ckStyle(R.k); ckPlace();
    ctip.textContent = v + ' px' + (CK_SNAP[R.k].includes(v) ? '  \u2713' : ''); ctip.style.left = clamp(e.clientX + 18, 4, innerWidth - 100) + 'px'; ctip.style.top = clamp(e.clientY + 18, 4, innerHeight - 34) + 'px'; ctip.classList.add('show');
  }
  function ckEnd(cancel) {
    const R = CZ; if (!R) return; CZ = null; ctip.classList.remove('show'); document.body.classList.remove('wgrz-busy');
    if (cancel) { state.clk[CKS[R.k].key] = R.p0; state.clk[CKS[R.k].zk] = R.p1; }
    ckAfter();
  }
  ch.addEventListener('dblclick', () => { if (chov) { ckReset(chov); ckAfter(); } });
  document.addEventListener('pointermove', e => {
    if (CZ) { if (e.pointerId === CZ.id) ckMove(e); return; }
    if (RZ || blocked()) { if (chov) ckHide(); return; }
    const t = e.target; if (!t || !t.closest) return;
    if (cbox.contains(t)) { clearTimeout(chT); chT = 0; return; }
    const k = t.closest('#clock') ? 'clk' : t.closest('.analog-clock') ? 'ana' : null, ke = k && ckEl(k);
    if (ke && ke.offsetWidth) { ckShow(k); return; }
    if (chov && !chT) chT = setTimeout(ckHide, 300);
  }, true);
  document.addEventListener('pointerup', e => { if (CZ && e.pointerId === CZ.id) ckEnd(false); }, true);
  document.addEventListener('pointercancel', e => { if (CZ && e.pointerId === CZ.id) ckEnd(true); }, true);
  document.addEventListener('keydown', e => { if (e.key === 'Escape' && CZ) { e.stopPropagation(); ckEnd(true); } }, true);
  /* ---------- 4.2: settings block: every widget has its own row (lock, width, height, 'same as') ---------- */
  window.wzEditor = function (card, commit, which) {   // which: 'w' = only the widgets, 'c' = only the two clocks, nothing = both
    const wrap = document.createElement('div'); wrap.className = 'wz-rows';
    if (which !== 'c' && !CKS[which]) KEYS.forEach(k => {
      const row = document.createElement('div'); row.className = 'wz-row';
      const lb = document.createElement('span'); lb.className = 'wz-name'; lb.textContent = nm(k);
      const mk = ax => { const i = document.createElement('input'); i.type = 'number'; i.className = 'wz-in'; i.min = MIN[ax]; i.max = MAX[ax]; i.step = 10; i.value = sizeOf(k)[ax]; i.title = ax ? tt('h') : tt('w');
        i.onchange = () => { const c = sizeOf(k); setSize(k, ax ? c[0] : i.value, ax ? i.value : c[1]); commit(); }; return i; };
      const x = document.createElement('span'); x.textContent = '\u00d7'; x.className = 'wz-x';
      const df = document.createElement('button'); df.type = 'button'; df.className = 'wz-df'; df.textContent = '\u21ba'; df.title = tt('def'); df.onclick = () => { if (k === 'musicw' || PANELS.includes(k)) { const e = el(k), r = e && e.getBoundingClientRect(); delete state.wz.s[k]; apply(); if (r && window.keepCornerExt) keepCornerExt({k, left0: r.left, top0: r.top}, e); save(); } else setSize(k, defOf(k)[0], defOf(k)[1]); commit(); };
      const lk = document.createElement('button'); lk.type = 'button'; lk.className = 'wz-lk' + (isLocked(k) ? ' on' : ''); lk.textContent = isLocked(k) ? '\uD83D\uDD12 ' + tt('locked') : '\uD83D\uDD13 ' + tt('lockS');
      lk.onclick = () => { setLock(k, !isLocked(k)); commit(); };
      row.append(lb, mk(0), x, mk(1), df, lk); wrap.append(row);
    });
    if (which !== 'w') Object.keys(CKS).filter(k => !CKS[which] || which === k).forEach(k => {   // Release 1: the clocks: one number (px) + reset
      const c = CKS[k], row = document.createElement('div'); row.className = 'wz-row';
      const lb = document.createElement('span'); lb.className = 'wz-name'; lb.textContent = c.name[lang()];
      const i = document.createElement('input'); i.type = 'number'; i.className = 'wz-in'; i.min = c.lo; i.max = c.hi; i.step = 5; i.value = ckCur(k); i.title = c.name[lang()];
      i.onchange = () => { ckSet(k, i.value); commit(); i.value = ckCur(k); };
      const df = document.createElement('button'); df.type = 'button'; df.className = 'wz-df'; df.textContent = '\u21ba'; df.title = tt('def'); df.onclick = () => { ckReset(k); commit(); i.value = ckCur(k); };
      row.append(lb, i, df); wrap.append(row);
      const chips = document.createElement('div'); chips.className = 'wz-chips';   // part 23: ready sizes, one tap
      CK_SNAP[k].forEach(p => { const b = document.createElement('button'); b.type = 'button'; b.className = 'wz-chip' + (ckCur(k) === p ? ' on' : ''); b.textContent = p; b.onclick = () => { ckSet(k, p); commit(); i.value = ckCur(k); chips.querySelectorAll('.wz-chip').forEach(x => x.classList.toggle('on', +x.textContent === ckCur(k))); }; chips.append(b); });
      wrap.append(chips);
    });
    card.append(wrap);
  };
  apply(); lockClass(); setInterval(lockClass, 1500);
  if (typeof w2Build === 'function') try { w2Build(); } catch (_) {}   // the settings were built before this file loaded: build once more so the size rows appear
})();
