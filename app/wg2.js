/* wg2.js - 2.0: WIDGET COLOURS made easy (the user: "some people will not like every widget in a different colour").
   One card (on HOME and at the top of WIDGETS):
   - four presets: Colourful (every widget its own pair, yd2x.css), Calm (one colour = the accent), Glass (mono, no colour), Two colours (own pair)
   - two colours + the angle of the gradient + how strong the glow is
   - for all widgets or for ONE widget (an own pair that wins over the preset)
   Everything is live: the desktop changes while you drag. state.wg = {m, c1, c2, ang, i, per: {elementId: [c1, c2]}} (sanitize() in script.js).
   It only sets the colour variables that yd2x.css already uses: --yd-g / --yd-g2 (per widget), --yd-gi (glow strength), --yd-ang / --yd-p1 / --yd-p2 (direction). */
(function () {
  'use strict';
  if (typeof state === 'undefined') return;
  const UA = () => state.uiLang === 'UA', L = (u, e) => UA() ? u : e;
  const WSEL = '.panel,.timer-widget,.daily-widget,.calculator-widget,.pct-widget,.mw-widget,.weather-widget,.chaos-widget,.ai-panel,.media-hub-widget,.wk-widget,.sq-widget';
  const g = () => state.wg || (state.wg = {m: 0, c1: '#7c5cff', c2: '#ff4f9a', ang: 135, i: 100, per: {}});
  const mk = (t, c, x) => { const e = document.createElement(t); if (c) e.className = c; if (x != null) e.textContent = x; return e; };
  const st = document.createElement('style'); st.id = 'ydgStyle'; document.head.append(st);
  const PRESETS = [
    [0, 'Різнокольорові', 'Colourful', 'Кожен віджет — своя пара кольорів', 'Every widget its own pair'],
    [1, 'Спокійний', 'Calm', 'Один колір — акцент теми', 'One colour: the accent'],
    [2, 'Скло', 'Glass', 'Без кольору, лише скло й світло', 'No colour, just glass and light'],
    [3, 'Два кольори', 'Two colours', 'Твоя пара для всіх віджетів', 'Your own pair for every widget']
  ];
  const QUICK = [['#7c5cff', '#ff4f9a'], ['#5ac8fa', '#3ddc84'], ['#ff7a59', '#ffd76a'], ['#ff4f9a', '#ffb347'], ['#3ddc84', '#5ac8fa'], ['#a78bfa', '#5ac8fa'], ['#ff3b30', '#ff9f0a'], ['#e0e0e0', '#7c5cff']];

  const widgets = () => [...document.querySelectorAll(WSEL)].filter(e => e.id && !e.closest('.editor-overlay'));
  let key = '';
  function apply(force) {
    const w = g(), ids = widgets().map(e => e.id), k = JSON.stringify([w, ids]);
    if (!force && k === key) return; key = k;
    const R = document.documentElement.style, a = (w.ang | 0) * Math.PI / 180, sx = Math.sin(a), cy = -Math.cos(a);
    const pos = s => Math.round(Math.max(0, Math.min(100, 50 + s * 70))) + '%';
    R.setProperty('--yd-gi', String((w.i | 0) / 100));
    R.setProperty('--yd-ang', (w.ang | 0) + 'deg');
    R.setProperty('--yd-p1', pos(-sx) + ' ' + pos(-cy)); R.setProperty('--yd-p2', pos(sx) + ' ' + pos(cy));
    const sel = ids.length ? 'html body :is(' + ids.map(i => '#' + CSS.escape(i)).join(',') + ')' : '';
    let css = '';
    if (sel && w.m === 1) css += sel + '{--yd-g:var(--accent);--yd-g2:color-mix(in oklch,var(--accent),#fff 35%)}';
    if (sel && w.m === 2) css += sel + '{--yd-g:#cfd4de;--yd-g2:#8e95a6}';
    if (sel && w.m === 3) css += sel + '{--yd-g:' + w.c1 + ';--yd-g2:' + w.c2 + '}';
    for (const id in w.per) { const p = w.per[id]; css += 'html body #' + CSS.escape(id) + '#' + CSS.escape(id) + '{--yd-g:' + p[0] + ';--yd-g2:' + p[1] + '}'; }
    if (st.textContent !== css) st.textContent = css;
    document.documentElement.dataset.wg = String(w.m);
  }
  window.ydWgApply = apply;
  const commit = () => { try { save(); } catch (_) {} apply(true); sync(); };

  /* ---------- the card ---------- */
  const cards = [];
  function nameOf(el) {
    const k = el.dataset.key || (el.closest('.moveable[data-key]') || {dataset: {}}).dataset.key;
    try { if (k && typeof chipNames !== 'undefined' && chipNames[k] && typeof t === 'function') return t(chipNames[k]); } catch (_) {}
    const h = el.querySelector('.panel-head>span:first-child,.tw-head>span:first-child,.sq-head'); return (h && h.textContent.replace('// ', '').trim()) || el.id;
  }
  function colorsOf(el) { const cs = getComputedStyle(el); return [cs.getPropertyValue('--yd-g').trim(), cs.getPropertyValue('--yd-g2').trim()]; }
  const cv = document.createElement('canvas'); cv.width = cv.height = 1; const cx = cv.getContext('2d', {willReadFrequently: true});
  const toHex = c => {   // any CSS colour (also color-mix / oklch) -> #rrggbb, through an element and a 1 px canvas
    if (/^#[0-9a-f]{6}$/i.test(c)) return c.toLowerCase();
    const d = document.createElement('i'); d.style.color = c; document.body.append(d); const v = getComputedStyle(d).color; d.remove();
    cx.clearRect(0, 0, 1, 1); cx.fillStyle = '#7c5cff'; cx.fillStyle = v; cx.fillRect(0, 0, 1, 1); const p = cx.getImageData(0, 0, 1, 1).data;
    return '#' + [p[0], p[1], p[2]].map(x => x.toString(16).padStart(2, '0')).join('');
  };
  window.ydHex = c => { try { return toHex(String(c || '#000')); } catch (_) { return '#000000'; } };   // any CSS colour as #rrggbb

  function build(pageName, after) {
    const page = document.querySelector('.editor-page[data-page="' + pageName + '"]'); if (!page || page.querySelector('.ydg-card')) return;
    const c = mk('div', 'layout-card ydg-card');
    const head = mk('div', 'ydg-head'), tt = mk('div', 'card-title', L('Колір віджетів', 'Widget colour'));
    const pv = mk('div', 'ydg-pv'); pv.append(mk('i'), mk('b'));
    head.append(tt);
    const p = mk('p', 'ydg-sub', L('Один дотик — і всі віджети в одному настрої. Або підбери пару кольорів і напрям світіння.', 'One tap and every widget shares one mood. Or pick a pair of colours and the direction of the glow.'));
    const pre = mk('div', 'ydg-pre');
    PRESETS.forEach(P => {
      const b = mk('button', 'ydg-p'); b.type = 'button'; b.dataset.m = P[0];
      const sw = mk('span', 'ydg-sw ydg-sw' + P[0]); b.append(sw, mk('b', '', L(P[1], P[2])), mk('small', '', L(P[3], P[4])));
      b.onclick = () => { g().m = P[0]; target = ''; commit(); };
      pre.append(b);
    });
    // target: all or one widget
    const tg = mk('div', 'ydg-row'), tl = mk('span', 'ydg-l', L('Для', 'For')), sel = mk('select', 'ydg-sel');
    tg.append(tl, sel);
    const ed = mk('div', 'ydg-ed');
    const c1 = mk('input'), c2 = mk('input'); c1.type = c2.type = 'color';
    const swp = mk('button', 'ydg-mini', '⇄'); swp.type = 'button'; swp.title = L('Поміняти місцями', 'Swap');
    const cr = mk('div', 'ydg-row'); cr.append(mk('span', 'ydg-l', L('Кольори', 'Colours')), c1, swp, c2);
    const qk = mk('div', 'ydg-quick');
    QUICK.forEach(q => { const b = mk('button', 'ydg-q'); b.type = 'button'; b.style.background = 'linear-gradient(135deg,' + q[0] + ',' + q[1] + ')'; b.onclick = () => setPair(q[0], q[1]); qk.append(b); });
    const ar = mk('div', 'ydg-row'), ang = mk('input'), dial = mk('span', 'ydg-dial'); ang.type = 'range'; ang.min = 0; ang.max = 359; ang.step = 1; dial.append(mk('i'));
    ar.append(mk('span', 'ydg-l', L('Напрям', 'Direction')), ang, dial);
    const ir = mk('div', 'ydg-row'), inten = mk('input'), iv = mk('span', 'ydg-v'); inten.type = 'range'; inten.min = 0; inten.max = 200; inten.step = 5;
    ir.append(mk('span', 'ydg-l', L('Світіння', 'Glow')), inten, iv);
    const rs = mk('button', 'ydg-reset', L('Як у всіх', 'Like the others')); rs.type = 'button';
    ed.append(cr, qk, ar);
    c.append(head, p, pre, pv, tg, ed, ir, rs);
    if (after && after.parentNode === page) after.after(c); else { const ph = page.querySelector(':scope > .page-heading'); if (ph) ph.after(c); else page.prepend(c); }

    let target = '';
    function setPair(a, b) {
      const w = g();
      if (target) w.per[target] = [a, b]; else { w.c1 = a; w.c2 = b; w.m = 3; }
      commit();
    }
    c1.oninput = () => setPair(c1.value, c2.value); c2.oninput = () => setPair(c1.value, c2.value);
    swp.onclick = () => setPair(c2.value, c1.value);
    ang.oninput = () => { g().ang = +ang.value; commit(); };
    inten.oninput = () => { g().i = +inten.value; commit(); };
    sel.onchange = () => { target = sel.value; refresh(); };
    rs.onclick = () => { if (target) { delete g().per[target]; commit(); } };
    function fillSel() {
      const ws = widgets().filter(e => e.offsetWidth > 0), k = ws.map(e => e.id).join();
      if (sel._k === k) return; sel._k = k; const cur = sel.value; sel.textContent = '';
      const o = mk('option', '', L('Усі віджети', 'All widgets')); o.value = ''; sel.append(o);
      ws.forEach(e => { const op = mk('option', '', nameOf(e) + (g().per[e.id] ? ' •' : '')); op.value = e.id; sel.append(op); });
      sel.value = ws.some(e => e.id === cur) ? cur : ''; target = sel.value;
    }
    function refresh() {
      fillSel();
      const w = g(), el = target && document.getElementById(target);
      c.querySelectorAll('.ydg-p').forEach(b => b.classList.toggle('on', !target && +b.dataset.m === w.m));
      pre.classList.toggle('dim', !!target);
      let pair = [w.c1, w.c2];
      if (target && el) pair = w.per[target] || colorsOf(el).map(toHex);
      else if (w.m !== 3) { const any = widgets()[0]; if (w.m === 0 && any) pair = colorsOf(any).map(toHex); else if (any) pair = colorsOf(any).map(toHex); }
      if (document.activeElement !== c1) c1.value = toHex(pair[0]); if (document.activeElement !== c2) c2.value = toHex(pair[1]);
      ang.value = w.ang; inten.value = w.i; iv.textContent = (w.i | 0) + '%';
      ang.style.setProperty('--pn', String(w.ang / 359)); inten.style.setProperty('--pn', String(w.i / 200));
      dial.style.setProperty('--a', w.ang + 'deg');
      rs.hidden = !(target && w.per[target]);
      ed.classList.toggle('ydg-off', !target && w.m !== 3);
      // the live preview: a little widget in the colours that are on right now
      const src = (target && el) || widgets()[0];
      if (src) { const [a, b] = colorsOf(src); pv.style.setProperty('--yd-g', a); pv.style.setProperty('--yd-g2', b); }
      pv.dataset.m = w.m;
    }
    cards.push(refresh); refresh();
  }
  function sync() { cards.forEach(f => { try { f(); } catch (_) {} }); }
  function start() {
    apply(true);
    build('widgets', document.querySelector('.editor-page[data-page="widgets"] .ys-card'));
  }
  if (document.readyState === 'loading') document.addEventListener('DOMContentLoaded', start); else start();
  /* no timer on the idle desktop: undo, looks and the other monitor call ydWgApply themselves; the card only has to follow while the settings are open */
  const ov = document.getElementById('editorOverlay'); let tm = 0;
  if (ov) new MutationObserver(() => {
    const on = ov.classList.contains('open'); if (on === !!tm) return;
    if (!on) { clearInterval(tm); tm = 0; return; }
    apply(); if (!document.querySelector('.ydg-card')) start(); sync(); tm = setInterval(() => { apply(); sync(); }, 1500);
  }).observe(ov, {attributes: true, attributeFilter: ['class']});
})();
