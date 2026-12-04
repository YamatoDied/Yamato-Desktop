/* ui2.js - Editor comfort (Release 1.1 part 10)
   - every card of every Edit tab can be folded (click the title); state is remembered
   - WIDGETS tab = a plain list: name + ON / OFF badge, a click unfolds the settings underneath
   - search bar + "expand all / collapse all" under the tabs; tabs without a match get dimmed, tabs with matches show a count
   - the last opened tab is remembered
   - EDITOR tab: look of the editor window itself (design, background opacity, blur / darkening of the wallpaper behind, size, corners); saved in state.ed */
(function () {
  'use strict';
  const OV = document.getElementById('editorOverlay');
  if (!OV) return;
  const $ = id => document.getElementById(id);
  const el = (tag, cls, html) => { const e = document.createElement(tag); if (cls) e.className = cls; if (html != null) e.innerHTML = html; return e; };
  const lang = () => (typeof state !== 'undefined' && state && state.uiLang === 'EN') ? 1 : 0;

  const TX = {
    search: ['Пошук налаштувань...  (Ctrl+F)', 'Search settings...  (Ctrl+F)'],
    openAll: ['РОЗГОРНУТИ ВСЕ', 'EXPAND ALL'], closeAll: ['ЗГОРНУТИ ВСЕ', 'COLLAPSE ALL'],
    on: ['УВІМК.', 'ON'], off: ['ВИМК.', 'OFF'],
    gW: ['СТАНДАРТНІ ВІДЖЕТИ', 'STANDARD WIDGETS'], gX: ['ЩОДЕННІ ВІДЖЕТИ', 'DAILY WIDGETS'], gY: ['ОНЛАЙН І ОСОБЛИВІ', 'ONLINE & SPECIAL'], gL: ['ВИГЛЯД І НАЛАШТУВАННЯ', 'LOOK & SETTINGS'],
    tab: ['РЕДАКТОР', 'EDITOR'],
    head: ['Вікно редактора', 'Editor window'],
    headSub: ['Міняй вигляд самого вікна Edit: повзунки діють одразу, це вікно змінюється на очах.', 'Change how the Edit window itself looks: the sliders work at once, this window changes in front of you.'],
    thT: ['// ДИЗАЙН ВІКНА', '// WINDOW DESIGN'],
    thSub: ['Дизайн ставить кольори, а також підходящі прозорість і розмиття (їх можна підправити нижче).', 'A design sets the colours and a fitting opacity and blur (you can fine-tune them below).'],
    th: [['Класика', 'Скло', 'Графіт', 'Неон', 'Теплий', 'Індиго', 'Ліс', 'Рожевий', 'Золото', 'Океан', 'Аврора', 'Мінімал', 'Термінал'], ['Classic', 'Glass', 'Graphite', 'Neon', 'Warm', 'Indigo', 'Forest', 'Rose', 'Gold', 'Ocean', 'Aurora', 'Minimal', 'Terminal']],
    trT: ['// ПРОЗОРІСТЬ І РОЗМИТТЯ', '// OPACITY & BLUR'],
    trSub: ['Прозорість фону вікна, затемнення й розмиття шпалер, що видно за ним, поки редактор відкритий.', 'Opacity of the window background, and the darkening and blur of the wallpaper behind it while the editor is open.'],
    a: ['Прозорість фону вікна', 'Window background opacity'], bl: ['Розмиття шпалер за вікном', 'Blur of the wallpaper behind'], dim: ['Затемнення шпалер за вікном', 'Darkening of the wallpaper behind'],
    szT: ['// РОЗМІР І ФОРМА', '// SIZE & SHAPE'],
    szSub: ['Розмір вікна у відсотках від звичайного. Загальний масштаб меню (A- / A+) нагорі працює як і раніше.', 'Window size in percent of the usual one. The overall menu scale (A- / A+) at the top works as before.'],
    w: ['Ширина вікна', 'Window width'], h: ['Висота вікна', 'Window height'], r: ['Заокруглення кутів', 'Corner radius'],
    reset: ['СКИНУТИ ВИГЛЯД РЕДАКТОРА', 'RESET EDITOR LOOK']
  };
  const L = k => TX[k][lang()];

  /* ---------- remembered UI bits (open/closed cards, last tab) ---------- */
  const LSK = 'yd.edui';
  const U = {acc: {}, tab: ''};
  try { const j = JSON.parse(localStorage.getItem(LSK) || '{}'); if (j && typeof j === 'object') { if (j.acc && typeof j.acc === 'object') U.acc = j.acc; if (typeof j.tab === 'string') U.tab = j.tab; } } catch (_) {}
  const usave = () => { try { localStorage.setItem(LSK, JSON.stringify(U)); } catch (_) {} };

  /* ---------- 1) foldable cards + ON / OFF in the widget list ---------- */
  const topCard = c => !(c.parentElement && c.parentElement.closest('.layout-card'));
  function wkeyOf(card) {
    if (card.dataset.wkey) return card.dataset.wkey;
    if (card.classList.contains('widgets-card')) return 'timer';
    if (card.classList.contains('calc-card')) return 'calc';
    if (card.classList.contains('daily-card')) return 'daily';
    return '';
  }
  const isOn = k => { try { return !state.hidden[k]; } catch (_) { return false; } };
  const put = (e, s) => { if (e.textContent.toLowerCase() !== s.toLowerCase()) e.textContent = s; };   // polish2.js shows it in sentence case: not a change. Comparing the exact text made the two files rewrite each other 16 times a second, for ever
  function paintPill(p, k) {
    const on = isOn(k), tx = on ? L('on') : L('off');
    put(p, tx);
    if (p.classList.contains('on') !== on) p.classList.toggle('on', on);
    const cd = p.closest('.layout-card'); if (cd && cd.classList.contains('w2-on') !== on) cd.classList.toggle('w2-on', on);   // Release 1.2 part 8.5: the green tile glow for EVERY widget (Chaos has its own install bar and never got it)
  }
  function syncAria(card) {
    const t = card.firstElementChild; if (!t || !t.classList.contains('card-title')) return;
    const open = card.classList.contains('open') || card.classList.contains('ed-force');
    if (t.getAttribute('aria-expanded') !== String(open)) t.setAttribute('aria-expanded', String(open));
  }
  function enhance() {
    document.querySelectorAll('.editor-page .layout-card').forEach(card => {
      if (!topCard(card)) return;
      const title = card.firstElementChild;
      if (!title || !title.classList.contains('card-title')) return;
      const wk = wkeyOf(card);
      if (wk && !card.dataset.wkey) card.dataset.wkey = wk;
      if (!wk && !card.querySelector('button,input,select,textarea')) return;   // a plain text card: nothing to fold
      if (!card.classList.contains('acc')) {
        const pg = card.closest('.editor-page'), pk = pg ? pg.dataset.page : '';
        card.dataset.accKey = pk + '|' + (wk || (title.textContent || '').trim().slice(0, 48));
        card.classList.add('acc');
        const st = U.acc[card.dataset.accKey];
        card.classList.toggle('open', st === undefined ? (card.dataset.accDef === 'closed' ? false : pk !== 'widgets') : !!st);   // the widget list starts folded, other tabs start unfolded
      }
      if (title.getAttribute('role') !== 'button') { title.setAttribute('role', 'button'); title.tabIndex = 0; }
      if (!title.querySelector(':scope > .acc-sp')) title.append(el('span', 'acc-sp'));
      if (wk) {
        let pill = title.querySelector(':scope > .acc-pill');
        if (!pill) { pill = el('span', 'acc-pill'); title.append(pill); }
        paintPill(pill, wk);
      }
      syncAria(card);
    });
    const root = $('w2Root');
    if (root) {
      let g1 = root.querySelector(':scope > .ed-g1'), g2 = root.querySelector(':scope > .ed-g2');
      if (!g1) { g1 = el('div', 'ed-group ed-g1'); root.append(g1); }
      if (!g2) { g2 = el('div', 'ed-group ed-g2'); root.append(g2); }
      let gx = root.querySelector(':scope > .ed-gx'); if (!gx) { gx = el('div', 'ed-group ed-gx'); root.append(gx); }   // 1.3: the standard widgets (bottom row) are a group of their own, the other widgets are below it
      put(gx, L('gX'));
      let gy = root.querySelector(':scope > .ed-gy'); if (!gy) { gy = el('div', 'ed-group ed-gy'); root.append(gy); }   // 1.3 part 46: the extra widgets are two groups: daily (timer, tasks, calculator, battery) and online / special (weather, AI, chaos)
      put(gy, L('gY'));
      put(g1, L('gW'));
      put(g2, L('gL'));
    }
    if (obs) obs.takeRecords();
  }
  function refreshPills() {
    document.querySelectorAll('.acc-pill').forEach(p => { const c = p.closest('.layout-card'); if (c && c.dataset.wkey) paintPill(p, c.dataset.wkey); });
    if (obs) obs.takeRecords();
  }
  function pillToggle(card) {   // presses the card's own install / uninstall button, so every widget keeps its own logic
    const k = card && card.dataset.wkey; if (!k) return;
    const on = isOn(k), b = card.querySelector(on ? '.inst-btn.uninst' : '.inst-btn:not(.uninst)');
    if (b) { b.click(); return; }
    try { state.hidden[k] = on; if (typeof setOffsetStyle === 'function') setOffsetStyle(k); if (typeof save === 'function') save(); } catch (_) {}
  }
  function toggleCard(card) {
    if (card.classList.contains('ed-force')) { card.classList.remove('ed-force'); card.classList.remove('open'); }   // opened only by the search: a click folds it
    else card.classList.toggle('open');
    U.acc[card.dataset.accKey] = card.classList.contains('open'); usave(); syncAria(card);
  }
  const pagesEl = document.querySelector('.editor-pages');
  if (pagesEl) {
    pagesEl.addEventListener('click', e => {
      const pl = e.target.closest('.layout-card.acc > .card-title > .acc-pill');
      if (pl) { pillToggle(pl.closest('.layout-card')); setTimeout(refreshPills, 40); return; }   // Release 1.2 part 8.5: a click on ON / OFF switches the widget at once (the card does not fold)
      const t = e.target.closest('.layout-card.acc > .card-title');
      if (t) toggleCard(t.parentElement);
      setTimeout(refreshPills, 40);   // install / remove buttons change ON / OFF
    });
    pagesEl.addEventListener('keydown', e => {
      if (e.key !== 'Enter' && e.key !== ' ') return;
      const t = e.target.closest ? e.target.closest('.layout-card.acc > .card-title') : null;
      if (t && e.target === t) { e.preventDefault(); toggleCard(t.parentElement); }
    });
  }
  window.edEnhance = () => { enhance(); if (qNow()) runSearch(); };

  /* the cards are rebuilt by other scripts (language switch, reset...): fold them again, debounced */
  let obs = null, obsT = 0;
  if (pagesEl && window.MutationObserver) {
    obs = new MutationObserver(() => { clearTimeout(obsT); obsT = setTimeout(() => { enhance(); refreshPills(); if (qNow()) runSearch(); }, 60); });
    obs.observe(pagesEl, {subtree: true, childList: true, characterData: true});
  }
  /* sliders: the filled part of the track follows the value (CSS variable --p) */
  function fillRange(i) { const mn = +i.min || 0, mx = i.max === '' ? 100 : +i.max, v = +i.value, p = mx > mn ? Math.max(0, Math.min(100, (v - mn) / (mx - mn) * 100)) : 0, t = p.toFixed(1) + '%'; if (i._p !== t) { i._p = t; i.style.setProperty('--p', t); i.style.setProperty('--pn', String(p / 100)); } }
  const fillAll = () => document.querySelectorAll('.tw-range').forEach(fillRange);
  document.addEventListener('input', e => { if (e.target && e.target.classList && e.target.classList.contains('tw-range')) fillRange(e.target); }, true);
  setInterval(() => { if (OV.classList.contains('open')) { refreshPills(); applyEd(); fillAll(); } }, 700);

  /* ---------- 2) search + fold all ---------- */
  const norm = s => String(s || '').toLowerCase().replace(/\s+/g, ' ').trim();
  const qNow = () => { const i = $('edSearch'); return i ? norm(i.value) : ''; };
  function runSearch() {
    const q = qNow();
    document.querySelectorAll('.editor-page').forEach(pg => {
      const cards = [...pg.querySelectorAll('.layout-card')].filter(topCard);
      let n = 0;
      cards.forEach(c => {
        const hit = !q || norm(c.textContent).includes(q);
        c.classList.toggle('ed-nomatch', !hit); c.classList.toggle('ed-force', !!q && hit);
        if (q && hit) n++;
      });
      if (q && n === 0 && norm(pg.textContent).includes(q)) { cards.forEach(c => c.classList.remove('ed-nomatch', 'ed-force')); n = 1; }   // the text sits outside the cards: keep the page as it is
      pg._edN = n;
      const tb = document.querySelector('.editor-tab[data-tab="' + pg.dataset.page + '"]');
      if (tb) {
        if (q) tb.setAttribute('data-n', String(n)); else tb.removeAttribute('data-n');
        tb.classList.toggle('ed-dim', !!q && n === 0);
      }
    });
    document.querySelectorAll('.layout-card.acc').forEach(syncAria);
    if (obs) obs.takeRecords();
  }
  function buildTools() {
    if ($('edTools')) return;
    const tabs = document.querySelector('.editor-tabs'); if (!tabs) return;
    const bar = el('div', 'ed-tools'); bar.id = 'edTools';
    bar.innerHTML = '<input id="edSearch" class="ed-search" type="search" autocomplete="off" spellcheck="false"><button id="edOpenAll" class="ed-tb" type="button"></button><button id="edCloseAll" class="ed-tb" type="button"></button>';
    tabs.after(bar);
    const inp = $('edSearch');
    inp.addEventListener('input', runSearch);
    inp.addEventListener('keydown', e => {
      e.stopPropagation();   // typing here must never reach the hotkeys of the wallpaper
      if (e.key === 'Escape') { inp.value = ''; runSearch(); inp.blur(); }
      else if (e.key === 'Enter') {
        const pg = document.querySelector('.editor-page.active');
        if (pg && pg._edN > 0) return;
        const first = [...document.querySelectorAll('.editor-tab')].find(t => t.offsetParent !== null && (document.querySelector('.editor-page[data-page="' + t.dataset.tab + '"]') || {})._edN > 0);
        if (first) first.click();
      }
    });
    const act = open => {
      const pg = document.querySelector('.editor-page.active'); if (!pg) return;
      pg.querySelectorAll('.layout-card.acc').forEach(c => { c.classList.remove('ed-force'); c.classList.toggle('open', open); U.acc[c.dataset.accKey] = open; syncAria(c); });
      usave();
    };
    $('edOpenAll').onclick = () => act(true);
    $('edCloseAll').onclick = () => act(false);
    document.addEventListener('keydown', e => {
      if (e.ctrlKey && !e.altKey && !e.shiftKey && (e.key === 'f' || e.key === 'F') && OV.classList.contains('open')) { e.preventDefault(); inp.focus(); inp.select(); }
    });
  }
  function labels() {
    const i = $('edSearch'); if (i) i.placeholder = L('search');
    const a = $('edOpenAll'); if (a) a.textContent = L('openAll');
    const b = $('edCloseAll'); if (b) b.textContent = L('closeAll');
    const t = $('edwinTab'); if (t) t.textContent = L('tab');
  }

  /* ---------- 3) remember the last tab ---------- */
  const tabsEl = document.querySelector('.editor-tabs');
  if (tabsEl) tabsEl.addEventListener('click', e => {
    const b = e.target.closest('.editor-tab'); if (!b) return;
    U.tab = b.dataset.tab; usave();
    setTimeout(() => { try { b.scrollIntoView({block: 'nearest', inline: 'center', behavior: 'smooth'}); } catch (_) {} }, 0);
  });

  /* ---------- 4) look of the editor window (state.ed) ---------- */
  const ED_DEF = {a: 100, dim: 64, bl: 8, w: 100, h: 100, r: 18, th: 0};
  const THEMES = [
    {sw: 'linear-gradient(135deg,#131c25,#0f161d)', p: {a: 100, dim: 64, bl: 8}},
    {sw: 'linear-gradient(135deg,rgba(143,208,255,.6),rgba(28,40,56,.75))', p: {a: 92, dim: 68, bl: 16}},
    {sw: 'linear-gradient(135deg,#2c2c30,#161619)', p: {a: 100, dim: 64, bl: 8}},
    {sw: 'linear-gradient(135deg,#0a0e1a,#07111d 55%,#19e3ff)', p: {a: 94, dim: 70, bl: 10}},
    {sw: 'linear-gradient(135deg,#261b1a,#44302a)', p: {a: 100, dim: 64, bl: 8}},
    {sw: 'linear-gradient(135deg,#1b193a,#27193a 60%,#a9b6ff)', p: {a: 96, dim: 68, bl: 12}},
    {sw: 'linear-gradient(135deg,#0a1713,#11241e 60%,#7fe3ab)', p: {a: 100, dim: 66, bl: 8}},
    {sw: 'linear-gradient(135deg,#1b0e18,#2b1825 60%,#ffa6c6)', p: {a: 96, dim: 66, bl: 12}},
    {sw: 'linear-gradient(135deg,#0b0a07,#17150e 60%,#f2c45e)', p: {a: 100, dim: 72, bl: 8}},
    {sw: 'linear-gradient(135deg,#061921,#0b2731 60%,#66d9ec)', p: {a: 96, dim: 66, bl: 12}},
    {sw: 'linear-gradient(135deg,#7a5cff,#181638 55%,#35c8ff)', p: {a: 94, dim: 66, bl: 14, r: 24}},
    {sw: 'linear-gradient(135deg,#1b1b1e,#111113 70%,#e9e9ee)', p: {a: 100, dim: 70, bl: 6, r: 10}},
    {sw: 'repeating-linear-gradient(0deg,#0a1612 0 2px,#07100d 2px 4px),#07100d', p: {a: 100, dim: 72, bl: 6, r: 2}}
  ];
  const ed = () => (state.ed && typeof state.ed === 'object') ? state.ed : (state.ed = Object.assign({}, ED_DEF));
  let appliedSig = '';
  function applyEd() {
    if (typeof state === 'undefined' || !state) return;
    const E = ed(), sig = [E.a, E.dim, E.bl, E.w, E.h, E.r, E.th].join('|');
    if (sig === appliedSig) return; appliedSig = sig;
    const r = document.documentElement.style, sh = OV.querySelector('.editor-shell');
    const safeA = Math.max(0.85, (E.a == null ? 100 : E.a) / 100);
    const safeDim = Math.max(0.55, (E.dim == null ? 64 : E.dim) / 100);
    r.setProperty('--ed-a', safeA.toFixed(2));
    r.setProperty('--ed-dim', safeDim.toFixed(2));
    r.setProperty('--ed-bl', (E.bl || 8) + 'px');
    r.setProperty('--ed-ws', ((E.w || 100) / 100).toFixed(2));
    r.setProperty('--ed-hs', ((E.h || 100) / 100).toFixed(2));
    r.setProperty('--ed-r', (E.r || 18) + 'px');
    if (sh) sh.setAttribute('data-edtheme', String(E.th | 0));
  }
  window.edApply = applyEd;
  let SYNC = [];
  const syncAll = () => SYNC.forEach(f => f());
  function slider(card, label, min, max, step, key, fmt) {
    const f = el('label', 'ex-field'), sp = el('span'), val = el('span'); sp.append(label + ' \u00b7 ', val);
    const inp = el('input', 'tw-range'); inp.type = 'range'; inp.min = min; inp.max = max; inp.step = step;
    inp.oninput = () => { ed()[key] = +inp.value; val.textContent = fmt(+inp.value); applyEd(); save(); };
    f.append(sp, inp); card.append(f);
    SYNC.push(() => { const v = ed()[key]; if (document.activeElement !== inp) inp.value = v; val.textContent = fmt(v); });
  }
  function card(title, sub) { const c = el('div', 'layout-card move-card'); c.append(el('div', 'card-title', title)); if (sub) c.append(el('p', '', sub)); return c; }
  function buildEdwin() {
    const root = $('edWinRoot'); if (!root) return;
    root.innerHTML = ''; SYNC = [];
    root.append(el('div', 'page-heading', '<div><h2>' + L('head') + '</h2><p>' + L('headSub') + '</p></div>'));
    let c = card(L('thT'), L('thSub'));
    const grid = el('div', 'ed-themes'), btns = [];
    THEMES.forEach((t, i) => {
      const b = el('button', 'ed-th', '<i style="background:' + t.sw + '"></i><span>' + TX.th[lang()][i] + '</span>'); b.type = 'button';
      b.onclick = () => { Object.assign(ed(), {th: i, r: 18}, t.p); applyEd(); save(); syncAll(); };
      if (i >= 10) b.style.order = i - 20;   // part 52: the three full designs stand first in the grid
      grid.append(b); btns.push(b);
    });
    c.append(grid); SYNC.push(() => btns.forEach((b, i) => b.classList.toggle('active', (ed().th | 0) === i)));
    root.append(c);
    c = card(L('trT'), L('trSub'));
    slider(c, L('a'), 30, 100, 1, 'a', v => v + '%');
    slider(c, L('bl'), 0, 40, 1, 'bl', v => v + 'px');
    slider(c, L('dim'), 0, 90, 1, 'dim', v => v + '%');
    root.append(c);
    c = card(L('szT'), L('szSub'));
    slider(c, L('w'), 70, 150, 1, 'w', v => v + '%');
    slider(c, L('h'), 70, 130, 1, 'h', v => v + '%');
    slider(c, L('r'), 0, 32, 1, 'r', v => v + 'px');
    const rb = el('button', 'wide-btn', L('reset')); rb.type = 'button';
    rb.onclick = () => { Object.assign(ed(), ED_DEF); applyEd(); save(); syncAll(); };
    c.append(rb); root.append(c);
    syncAll();
  }

  /* ---------- start + language switch ---------- */
  function build() { buildTools(); labels(); buildEdwin(); enhance(); refreshPills(); fillAll(); if (qNow()) runSearch(); }
  const prev = window.aiOnTranslate;
  window.aiOnTranslate = function () { if (prev) prev.apply(this, arguments); build(); };
  build(); applyEd(); fillAll();
  if (U.tab) {
    const b = document.querySelector('.editor-tab[data-tab="' + U.tab + '"]');
    if (b && b.offsetParent !== null) b.click();
  }
})();
