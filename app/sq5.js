/* sq5.js - Yamato 2.0 stage 5: the square widgets grow up.
   1. SMART STACK (state.sq.stk = {on, k: [keys], auto}): several squares live in ONE tile. The first visible one of the list is the "host": it is the one
      that moves and resizes; the others are drawn exactly over it (the CSS "translate" property, which does not touch the move offset in "transform"
      or the hover "scale") and only one is visible at a time. Switch with the mouse wheel or the dots; "smart" picks by itself: music playing ->
      Now playing, an open reminder for today -> Reminders, the morning -> Weather; otherwise it turns to the next card now and then.
   2. 2 x 1: in the move mode every square's label gets a "2×1" button (a wide tile; sq2.js draws a wide layout for it), again = back to 1 x 1.
   3. HOME card "Smart stack". */
(function () {
  'use strict';
  if (typeof state === 'undefined') return;
  const $ = id => document.getElementById(id), L = (u, e) => state.uiLang !== 'EN' ? u : e;
  const SEC = typeof SECONDARY !== 'undefined' && SECONDARY;
  const KEYS = ['face', 'cal', 'rings', 'wxsq', 'nowp', 'batr', 'rem'];
  const NAME = {face: ['Циферблат', 'Clock face'], cal: ['Календар', 'Calendar'], rings: ['Кільця', 'Rings'], wxsq: ['Погода', 'Weather'], nowp: ['Зараз грає', 'Now playing'], batr: ['Батареї', 'Batteries'], rem: ['Нагадування', 'Reminders']};
  const EL = k => $(k + 'Widget');
  const mk = (t, c, txt) => { const e = document.createElement(t); if (c) e.className = c; if (txt != null) e.textContent = txt; return e; };
  const ST = () => { if (!state.sq) state.sq = {}; if (!state.sq.stk || typeof state.sq.stk !== 'object') state.sq.stk = {on: 0, k: ['face', 'wxsq', 'nowp', 'cal'], auto: 1}; return state.sq.stk; };
  const moving = () => document.body.classList.contains('move-mode');
  const members = () => ST().k.filter(k => EL(k) && !(state.hidden && state.hidden[k]));

  /* ---------- 1. the stack ---------- */
  let cur = 0, manualAt = 0, lastSmart = '', rotAt = Date.now(), shownKey = '';
  function parseT(el) { const m = /(-?[\d.]+)px\s+(-?[\d.]+)px/.exec(el.style.translate || ''); return m ? [+m[1], +m[2]] : [0, 0]; }
  function clear(k) { const e = EL(k); if (!e) return; e.style.translate = ''; e.classList.remove('stk-m', 'stk-host', 'stk-off'); const d = e.querySelector(':scope > .stk-dots'); if (d) d.remove(); }
  function sync() {
    const st = ST(), M = st.on ? members() : [];
    KEYS.forEach(k => { if (!M.includes(k) || M.length < 2) clear(k); });
    document.body.classList.toggle('stk-on', M.length >= 2);
    if (M.length < 2) { shownKey = ''; return; }
    const host = EL(M[0]); host.style.translate = ''; host.classList.add('stk-m', 'stk-host');
    const hr = host.getBoundingClientRect();
    document.body.style.setProperty('--stk-w', hr.width + 'px'); document.body.style.setProperty('--stk-h', hr.height + 'px');
    if (moving()) cur = 0;
    if (cur >= M.length) cur = 0;
    M.forEach((k, i) => {
      const e = EL(k); e.classList.add('stk-m');
      if (i) {
        const t = parseT(e), r = e.getBoundingClientRect(), nx = r.left - t[0], ny = r.top - t[1];
        const v = Math.round((hr.left - nx) * 10) / 10 + 'px ' + Math.round((hr.top - ny) * 10) / 10 + 'px';
        if (e.style.translate !== v) e.style.translate = v;
      }
      const off = i !== cur; if (e.classList.contains('stk-off') !== off) e.classList.toggle('stk-off', off);
      if (!off) dotsIn(e, M);
    });
    if (M[cur] !== shownKey) {   // the card that comes in plays a short entrance
      const e = EL(M[cur]); if (shownKey && e) { e.classList.remove('stk-in'); void e.offsetWidth; e.classList.add('stk-in'); setTimeout(() => e.classList.remove('stk-in'), 500); }
      shownKey = M[cur];
    }
    if (moving()) M.slice(1).forEach(k => { const c = document.querySelector('#moveLayer .move-chip[data-key="' + k + '"]'); if (c) c.style.display = 'none'; });
  }
  function dotsIn(e, M) {
    let d = e.querySelector(':scope > .stk-dots');
    const sig = M.join() + '|' + cur;
    if (d && d.dataset.s === sig) return;
    if (!d) { d = mk('div', 'stk-dots'); e.append(d); }
    d.dataset.s = sig; d.textContent = '';
    M.forEach((k, i) => { const b = mk('button', i === cur ? 'on' : ''); b.type = 'button'; b.dataset.i = i; b.title = L(NAME[k][0], NAME[k][1]); b.setAttribute('aria-label', b.title); d.append(b); });
  }
  function go(i, manual) { const M = members(); if (M.length < 2) return; cur = (i + M.length) % M.length; if (manual) manualAt = Date.now(); rotAt = Date.now(); sync(); }
  document.addEventListener('click', e => {
    const b = e.target.closest('.stk-dots button'); if (!b || moving()) return;
    e.stopPropagation(); e.preventDefault(); go(+b.dataset.i, true);
  }, true);
  let wheelAt = 0;
  document.addEventListener('wheel', e => {
    const w = e.target.closest && e.target.closest('.sq-widget.stk-m'); if (!w || moving() || !ST().on) return;
    if (w.matches('#remWidget') && w.querySelector('.sq-rform')) return;
    e.preventDefault(); const now = Date.now(); if (now - wheelAt < 350) return; wheelAt = now;
    go(cur + (e.deltaY > 0 ? 1 : -1), true);
  }, {passive: false});

  /* smart choice */
  function smart(M) {
    const playing = typeof MD !== 'undefined' && MD && MD.ok && MD.st === 4;
    if (playing && M.includes('nowp')) return 'nowp';
    const today = new Date(), p = n => (n < 10 ? '0' : '') + n, tk = today.getFullYear() + '-' + p(today.getMonth() + 1) + '-' + p(today.getDate());
    const R = state.sq && state.sq.rem && state.sq.rem.items || [];
    if (M.includes('rem') && R.some(r => !r.done && r.d && r.d <= tk)) return 'rem';
    const h = today.getHours(); if (M.includes('wxsq') && h >= 6 && h < 10) return 'wxsq';
    return '';
  }
  function auto() {
    const st = ST(); if (!st.on || !st.auto || moving()) return;
    const M = members(); if (M.length < 2) return;
    if (Date.now() - manualAt < 90000) return;   // the user picked a card: leave it for a while
    const w = smart(M);
    if (w && w !== lastSmart) { lastSmart = w; go(M.indexOf(w)); return; }
    if (!w) lastSmart = '';
    if (!w && Date.now() - rotAt > 45000) go(cur + 1);
  }
  /* sq2.js redraws a tile with innerHTML: the dots come back at once */
  const mo = new MutationObserver(recs => { if (!ST().on) return; const M = members(); recs.forEach(r => { const e = r.target, k = e.id.replace('Widget', ''); if (M.length > 1 && M[cur] === k && !e.querySelector(':scope > .stk-dots')) dotsIn(e, M); }); });
  KEYS.forEach(k => { const e = EL(k); if (e) mo.observe(e, {childList: true}); });
  let raf = 0;
  function loop() { raf = 0; sync(); if (moving() && ST().on) raf = requestAnimationFrame(loop); }   // while moving, the stacked cards follow the host every frame
  new MutationObserver(() => { if (moving() && !raf) raf = requestAnimationFrame(loop); sync(); }).observe(document.body, {attributes: true, attributeFilter: ['class']});
  setInterval(() => { if (document.hidden) return; sync(); auto(); }, 1000);
  addEventListener('resize', () => setTimeout(sync, 60));
  window.ydStackSync = sync;

  /* ---------- 2. 2 x 1 on the move labels ---------- */
  const layer = $('moveLayer');
  const sizeOf = k => (state.wz && state.wz.s && state.wz.s[k]) || [200, 200];
  function wideBtns() {
    if (!layer || SEC) return;
    layer.querySelectorAll('.move-chip').forEach(chip => {
      const k = chip.dataset.key; if (!KEYS.includes(k) || chip.querySelector('.chip-wide')) return;
      const b = mk('button', 'chip-btn chip-wide'); b.type = 'button';
      const paint = () => { const s = sizeOf(k), w = s[0] >= s[1] * 1.6; b.textContent = w ? '1×1' : '2×1'; b.title = w ? L('Зробити квадратним', 'Make it square') : L('Зробити широким (2×1)', 'Make it wide (2×1)'); b.setAttribute('aria-label', b.title); };
      b.onclick = e => { e.stopPropagation(); const s = sizeOf(k), h = s[1], wide = s[0] >= h * 1.6; if (window.wzSetSize) wzSetSize(k, wide ? h : Math.round(h * 2 + 14), h); paint(); setTimeout(() => { if (window.sqTick) sqTick(); if (typeof positionChips === 'function') positionChips(); sync(); }, 60); };
      paint(); const vis = chip.querySelector('.chip-vis'); if (vis) vis.before(b); else chip.append(b);
    });
  }
  if (layer) new MutationObserver(wideBtns).observe(layer, {childList: true});

  /* ---------- 3. HOME card ---------- */
  function card() {
    const pg = document.querySelector('.editor-page[data-page="home"]'); if (!pg || SEC) return;
    let c = pg.querySelector('.stk-home');
    if (c && c._lang === state.uiLang) { paint(c); return; }
    if (c) c.remove();
    c = mk('div', 'layout-card s2-card stk-home'); c._lang = state.uiLang;
    const top = mk('div', 'stk-top'), tx = mk('div');
    tx.append(mk('div', 'card-title', L('Розумний стек', 'Smart stack')), mk('p', '', L('Кілька квадратних віджетів в одній плитці. Гортай колесом миші або крапками. Розумний режим сам показує потрібне: музику, коли вона грає, нагадування на сьогодні, погоду зранку.', 'Several square widgets in one tile. Scroll with the mouse wheel or the dots. Smart mode shows what matters by itself: music while it plays, today’s reminders, the weather in the morning.')));
    const sw = mk('button', 'switch stk-sw'); sw.type = 'button'; sw.append(mk('i'));
    sw.onclick = () => { const st = ST(); st.on = st.on ? 0 : 1; if (st.on) st.k.forEach(k => { if (state.hidden) state.hidden[k] = false; try { setOffsetStyle(k); } catch (_) {} }); try { save(); } catch (_) {} if (window.sqTick) sqTick(); setTimeout(sync, 80); paint(c); };
    top.append(tx, sw); c.append(top);
    const g = mk('div', 'stk-keys');
    KEYS.forEach(k => {
      const b = mk('button', 'stk-k'); b.type = 'button'; b.dataset.k = k; b.textContent = L(NAME[k][0], NAME[k][1]);
      b.onclick = () => { const st = ST(), i = st.k.indexOf(k); if (i >= 0) st.k.splice(i, 1); else { st.k.push(k); if (st.on && state.hidden) { state.hidden[k] = false; try { setOffsetStyle(k); } catch (_) {} } } try { save(); } catch (_) {} if (window.sqTick) sqTick(); setTimeout(sync, 80); paint(c); };
      g.append(b);
    });
    const au = mk('label', 'stk-auto'), cb = mk('button', 'switch'); cb.type = 'button'; cb.append(mk('i')); au.append(cb, mk('span', '', L('Розумний вибір', 'Smart choice')));
    cb.onclick = () => { const st = ST(); st.auto = st.auto ? 0 : 1; try { save(); } catch (_) {} paint(c); };
    c.append(g, au);
    const sqc = pg.querySelector('.sq-home'); if (sqc) sqc.after(c); else { const lk = pg.querySelector('.s2-links'); if (lk) lk.before(c); else pg.append(c); }
    paint(c);
  }
  function paint(c) {
    const st = ST();
    const sw = c.querySelector('.stk-sw'); sw.classList.toggle('on', !!st.on); sw.setAttribute('aria-pressed', String(!!st.on));
    c.querySelectorAll('.stk-k').forEach(b => { const i = st.k.indexOf(b.dataset.k); b.classList.toggle('on', i >= 0); b.dataset.n = i >= 0 ? String(i + 1) : ''; });
    const a = c.querySelector('.stk-auto .switch'); a.classList.toggle('on', !!st.auto);
    c.classList.toggle('stk-dim', !st.on);
  }
  setInterval(card, 1500); card();
  sync();
})();
