/* sq5.js - Yamato 2.0: SMART STACKS. Several widgets of the same size live in ONE tile (state.sq.stk = {g: [[keys], ...], auto}).
   Made by dragging a widget onto another one of the same size and waiting a moment (grid3.js). The first visible one of a group is the "host": it moves
   and resizes; the others are drawn exactly over it (the CSS "translate" property, which does not touch the move offset in "transform" or the hover "scale")
   and only one is visible at a time. Switch with the mouse wheel or the dots; "smart" picks by itself: music playing -> Now playing, an open reminder
   for today -> Reminders, the morning -> Weather; otherwise it turns to the next card now and then. Settings: a card on the WIDGETS page. */
(function () {
  'use strict';
  if (typeof state === 'undefined') return;
  const $ = id => document.getElementById(id), L = (u, e) => state.uiLang !== 'EN' ? u : e;
  const EL = k => $(elementIds[k]);
  const nameOf = k => typeof t === 'function' && chipNames[k] ? t(chipNames[k]) : k;
  const mk = (t, c, txt) => { const e = document.createElement(t); if (c) e.className = c; if (txt != null) e.textContent = txt; return e; };
  const ST = () => { if (!state.sq) state.sq = {}; const s = state.sq.stk; if (!s || !Array.isArray(s.g)) state.sq.stk = {g: [], auto: 1}; return state.sq.stk; };
  const live = () => document.body.classList.contains('move-mode') || document.body.classList.contains('fm-drag');
  const moving = () => document.body.classList.contains('move-mode');
  const members = g => g.filter(k => EL(k) && !(state.hidden && state.hidden[k]));

  /* ---------- the stacks ---------- */
  const RT = {};   // first key of the group -> {cur, man, smart, rot, shown}
  const rt = g => RT[g[0]] || (RT[g[0]] = {cur: 0, man: 0, smart: '', rot: Date.now(), shown: ''});
  const parseT = el => { const m = /(-?[\d.]+)px\s+(-?[\d.]+)px/.exec(el.style.translate || ''); return m ? [+m[1], +m[2]] : [0, 0]; };
  let used = new Set();
  function clear(k) { const e = EL(k); if (!e) return; e.style.translate = ''; e.style.removeProperty('--stk-w'); e.style.removeProperty('--stk-h'); e.classList.remove('stk-m', 'stk-host', 'stk-off'); const d = e.querySelector(':scope > .stk-dots'); if (d) d.remove(); }
  function sync() {
    const now = new Set();
    ST().g.forEach(g => {
      const M = members(g); if (M.length < 2) return;
      M.forEach(k => now.add(k)); const R = rt(g), host = EL(M[0]); host.style.translate = ''; host.classList.add('stk-m', 'stk-host');
      const hr = host.getBoundingClientRect(); if (moving()) R.cur = 0; if (R.cur >= M.length) R.cur = 0;
      M.forEach((k, i) => {
        const e = EL(k); watch(e); e.classList.add('stk-m');
        if (i) {
          e.style.setProperty('--stk-w', host.offsetWidth + 'px'); e.style.setProperty('--stk-h', host.offsetHeight + 'px');
          const t = parseT(e), r = e.getBoundingClientRect(), v = Math.round((hr.left - r.left + t[0]) * 10) / 10 + 'px ' + Math.round((hr.top - r.top + t[1]) * 10) / 10 + 'px';
          if (e.style.translate !== v) e.style.translate = v;
        }
        const off = i !== R.cur; if (e.classList.contains('stk-off') !== off) e.classList.toggle('stk-off', off);
        if (!off) dots(e, g, M, R.cur);
      });
      if (M[R.cur] !== R.shown) {   // the card that comes in plays a short entrance
        const e = EL(M[R.cur]); if (R.shown && e) { e.classList.remove('stk-in'); void e.offsetWidth; e.classList.add('stk-in'); setTimeout(() => e.classList.remove('stk-in'), 500); }
        R.shown = M[R.cur];
      }
      if (moving()) M.slice(1).forEach(k => { const c = document.querySelector('#moveLayer .move-chip[data-key="' + k + '"]'); if (c) c.style.display = 'none'; });
    });
    used.forEach(k => { if (!now.has(k)) clear(k); }); used = now;
  }
  function dots(e, g, M, cur) {
    let d = e.querySelector(':scope > .stk-dots'); const sig = M.join() + '|' + cur;
    if (d && d.dataset.s === sig) return;
    if (!d) { d = mk('div', 'stk-dots'); e.append(d); }
    d.dataset.s = sig; d.textContent = '';
    M.forEach((k, i) => { const b = mk('button', i === cur ? 'on' : ''); b.type = 'button'; b.dataset.i = i; b.title = nameOf(k); b.setAttribute('aria-label', b.title); d.append(b); });
  }
  const groupOf = el => ST().g.find(g => members(g).length > 1 && members(g).some(k => EL(k) === el));
  function go(g, i, manual) { const M = members(g), R = rt(g); if (M.length < 2) return; R.cur = (i + M.length) % M.length; if (manual) R.man = Date.now(); R.rot = Date.now(); sync(); }
  document.addEventListener('click', e => {
    const b = e.target.closest('.stk-dots button'); if (!b || moving()) return;
    const g = groupOf(b.closest('.stk-m')); if (!g) return; e.stopPropagation(); e.preventDefault(); go(g, +b.dataset.i, true);
  }, true);
  let wheelAt = 0;
  document.addEventListener('wheel', e => {
    const w = e.target.closest && e.target.closest('.stk-m'), g = w && !moving() && groupOf(w); if (!g) return;
    if (w.querySelector('.sq-rform')) return;
    for (let x = e.target; x && x !== w; x = x.parentElement) if (x.scrollHeight > x.clientHeight + 2 && /auto|scroll/.test(getComputedStyle(x).overflowY)) return;   // a long list inside scrolls itself
    e.preventDefault(); const now = Date.now(); if (now - wheelAt < 350) return; wheelAt = now;
    go(g, rt(g).cur + (e.deltaY > 0 ? 1 : -1), true);
  }, {passive: false});

  /* smart choice */
  function smart(M) {
    if (typeof MD !== 'undefined' && MD && MD.ok && MD.st === 4) { if (M.includes('nowp')) return 'nowp'; if (M.includes('musicw')) return 'musicw'; }
    const d = new Date(), p = n => (n < 10 ? '0' : '') + n, tk = d.getFullYear() + '-' + p(d.getMonth() + 1) + '-' + p(d.getDate());
    if (M.includes('rem') && (state.sq.rem && state.sq.rem.items || []).some(r => !r.done && r.d && r.d <= tk)) return 'rem';
    return M.includes('wxsq') && d.getHours() >= 6 && d.getHours() < 10 ? 'wxsq' : '';
  }
  function auto() {
    const st = ST(); if (!st.auto || live()) return;
    st.g.forEach(g => {
      const M = members(g), R = rt(g); if (M.length < 2 || Date.now() - R.man < 90000) return;   // the user picked a card: leave it for a while
      const w = smart(M);
      if (w && w !== R.smart) { R.smart = w; go(g, M.indexOf(w)); return; }
      if (!w) { R.smart = ''; if (Date.now() - R.rot > 45000) go(g, R.cur + 1); }
    });
  }
  /* a widget redraws itself with innerHTML: the dots come back at once */
  const seen = new WeakSet(), mo = new MutationObserver(recs => recs.forEach(r => { const e = r.target, g = e.classList.contains('stk-m') && !e.classList.contains('stk-off') && groupOf(e); if (g && !e.querySelector(':scope > .stk-dots')) dots(e, g, members(g), rt(g).cur); }));
  function watch(e) { if (!seen.has(e)) { seen.add(e); mo.observe(e, {childList: true}); } }
  let raf = 0, tail = 0;
  function loop() { raf = 0; if (!ST().g.length) return; sync(); if (live()) tail = Date.now() + 700; if (Date.now() < tail) raf = requestAnimationFrame(loop); }   // while moving (and while the spring settles) the cards follow the host every frame
  new MutationObserver(() => { if (!ST().g.length) return; if (live() && !raf) raf = requestAnimationFrame(loop); sync(); }).observe(document.body, {attributes: true, attributeFilter: ['class']});
  setInterval(() => { if (document.hidden || !ST().g.length && !used.size) return; sync(); auto(); }, 1000);
  addEventListener('resize', () => setTimeout(sync, 60));

  function changed() { ST().g = ST().g.filter(g => g.length > 1); try { save(); } catch (_) {} if (window.sqTick) sqTick(); sync(); paint(); }
  window.ydStack = {
    sync, group: k => ST().g.find(g => g.includes(k) && members(g).length > 1) || null,
    join(host, k) {   // k (and everything stacked with it) goes into the tile of host
      const st = ST(), from = st.g.find(g => g.includes(k)) || [k]; let to = st.g.find(g => g.includes(host)); if (from === to) return;
      st.g = st.g.filter(g => g !== from); if (!to) st.g.push(to = [host]);
      from.forEach(x => { if (!to.includes(x)) to.push(x); }); changed(); go(to, members(to).indexOf(k), true);
    },
    split(k) { const st = ST(), g = st.g.find(x => x.includes(k)); if (!g) return []; st.g = st.g.filter(x => x !== g); changed(); return g.slice(); }
  };
  window.ydStackSync = sync;

  /* ---------- the card on the WIDGETS page ---------- */
  let box = null;
  function card() {
    const pg = document.querySelector('.editor-page[data-page="widgets"]'); if (!pg) return;
    let c = pg.querySelector('.stk-home'); if (c && c._lang === state.uiLang) return paint(); if (c) c.remove();
    c = mk('div', 'layout-card s2-card stk-home'); c._lang = state.uiLang;
    c.append(mk('div', 'card-title', L('Розумний стек', 'Smart stack')), mk('p', '', L('Кілька віджетів в одній плитці. Перетягни віджет на інший такого ж розміру й затримай на секунду. Гортай колесом миші або крапками.', 'Several widgets in one tile. Drag a widget onto another one of the same size and hold it for a second. Scroll with the mouse wheel or the dots.')));
    box = mk('div', 'stk-keys'); const au = mk('label', 'stk-auto'), cb = mk('button', 'switch'); cb.type = 'button'; cb.append(mk('i'));
    au.append(cb, mk('span', '', L('Сам показує потрібне: музику, коли вона грає, нагадування на сьогодні, погоду зранку', 'Shows what matters by itself: music while it plays, today’s reminders, the weather in the morning')));
    cb.onclick = () => { const st = ST(); st.auto = st.auto ? 0 : 1; try { save(); } catch (_) {} paint(); };
    c.append(box, au); pg.append(c); paint();
  }
  function paint() {
    if (!box || !box.isConnected) return;
    box.textContent = ''; ST().g.forEach(g => { const b = mk('button', 'stk-k on', g.map(nameOf).join(' + ') + '  ×'); b.type = 'button'; b.title = L('Розділити стек', 'Split the stack'); b.onclick = () => { if (window.ydGrid) ydGrid.split(g[0]); else ydStack.split(g[0]); }; box.append(b); });
    if (!ST().g.length) box.append(mk('small', '', L('Стеків поки немає.', 'No stacks yet.')));
    const a = box.parentElement.querySelector('.switch'); a.classList.toggle('on', !!ST().auto);
  }
  if (window.ydPages) ydPages(card);
  sync();
})();