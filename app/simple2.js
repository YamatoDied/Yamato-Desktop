/* simple2.js - Yamato 2.0: SIMPLE and ADVANCED settings.
   - a new first page, HOME: the ready looks, the widget style, four everyday switches and big links - everything most people ever need
   - SIMPLE (the default) shows only a few tabs: Home, Wallpapers & style, Widgets, Clock, Sound. A switch at the bottom of the side bar
     ("Advanced settings") shows all the other tabs. Saved in state.ed.adv. Nothing else changes: every tab still works the same way. */
(function () {
  'use strict';
  const OV = document.getElementById('editorOverlay'); if (!OV || typeof state === 'undefined') return;
  const SH = OV.querySelector('.editor-shell'), TABS = SH && SH.querySelector('.editor-tabs'), PAGES = SH && SH.querySelector('.editor-pages'); if (!SH || !TABS || !PAGES) return;
  const UA = () => state.uiLang !== 'EN', L = (u, e) => UA() ? u : e;
  const HOST_ON = typeof HOST !== 'undefined' && HOST;
  const ed = () => (state.ed && typeof state.ed === 'object') ? state.ed : (state.ed = {});
  const SIMPLE = ['home', 'style', 'widgets', 'clock', 'sound'];
  const mk = (t, c, txt) => { const e = document.createElement(t); if (c) e.className = c; if (txt != null) e.textContent = txt; return e; };
  const api = (p, body) => fetch(p, {method: body === undefined ? 'GET' : 'POST', headers: {'X-YD': '1'}, body: body === undefined ? undefined : body, cache: 'no-store'}).then(r => r.ok ? r.json() : null).catch(() => null);

  /* ---------- the HOME tab and page ---------- */
  const tab = mk('button', 'editor-tab'); tab.type = 'button'; tab.dataset.tab = 'home';
  tab.style.setProperty('--ic', 'url("data:image/svg+xml,%3Csvg xmlns=\'http://www.w3.org/2000/svg\' viewBox=\'0 0 24 24\' fill=\'none\' stroke=\'%23000\' stroke-width=\'2\' stroke-linecap=\'round\' stroke-linejoin=\'round\'%3E%3Cpath d=\'M3 11l9-7 9 7v9a1 1 0 0 1-1 1h-5v-6h-6v6H4a1 1 0 0 1-1-1z\'/%3E%3C/svg%3E")');
  tab.onclick = () => {   // the same as the other tabs (script.js wires only the tabs that existed at start)
    document.querySelectorAll('.editor-tab').forEach(x => x.classList.toggle('active', x === tab));
    document.querySelectorAll('.editor-page').forEach(x => x.classList.toggle('active', x.dataset.page === 'home'));
  };
  const page = mk('section', 'editor-page'); page.dataset.page = 'home';
  PAGES.prepend(page);
  function keepFirst() { if (TABS.firstElementChild !== tab) TABS.prepend(tab); }   // ui3.js re-orders the side bar; Home stays on top
  keepFirst(); new MutationObserver(keepFirst).observe(TABS, {childList: true});

  function sw(title, sub, get, set) {
    const row = mk('div', 'switch-row'), tx = mk('div', 'switch-text'), b = mk('button', 'switch'); b.type = 'button'; b.append(mk('i'));
    tx.append(mk('b', '', title), mk('small', '', sub)); row.append(tx, b);
    const show = v => { b.classList.toggle('on', !!v); b.setAttribute('aria-pressed', String(!!v)); };
    Promise.resolve(get()).then(show);
    b.onclick = () => { const v = !b.classList.contains('on'); show(v); Promise.resolve(set(v)).then(r => { if (r !== undefined && r !== null) show(r); }); };
    return row;
  }
  /* TIDY GRID (like Familiar): the big clock stays where it is; every visible widget goes into neat columns in the top-left corner,
     with the same gap between them, under the Island. Only the saved offsets change, so "Undo" (and the button below) bring the old places back. */
  const TIDY_ORDER = ['analog', 'mediaHub', 'musicw', 'weather', 'face', 'cal', 'rings', 'wxsq', 'nowp', 'batr', 'rem', 'pct', 'timer', 'daily', 'calc', 'notesPanel', 'progressPanel', 'sysPanel', 'mediaPanel', 'aiPanel', 'chaos', 'wk1', 'wk2', 'wk3', 'wk4'];
  let tidyBefore = null;
  function tidy() {
    if (typeof state === 'undefined' || !state.offsets) return false;
    const W = innerWidth, H = innerHeight, M = Math.round(W * .018), TOP = 64, GAP = 14, BOTTOM = H - 64;
    const items = TIDY_ORDER.map(k => [k, document.querySelector('.moveable[data-key="' + k + '"]')])
      .filter(([k, el]) => el && !(state.hidden && state.hidden[k]) && el.offsetWidth > 20 && el.offsetHeight > 20 && getComputedStyle(el).display !== 'none');
    if (!items.length) return false;
    tidyBefore = JSON.parse(JSON.stringify(state.offsets));
    // the big clock is a no-go zone: columns fill the left side up to it, the rest goes into columns along the right edge
    const hero = document.getElementById('heroCopy'), hr = hero && !(state.hidden && state.hidden.heroGroup) ? hero.getBoundingClientRect() : null;
    const leftLimit = hr && hr.width ? hr.left - GAP : W - M, rightStart = hr && hr.width ? hr.right + GAP : W;
    const place = (k, el, x, y) => {
      const r = el.getBoundingClientRect(), off = state.offsets[k] || [0, 0];
      state.offsets[k] = [Math.round((off[0] + (x - r.left) / W * 100) * 1000) / 1000, Math.round((off[1] + (y - r.top) / H * 100) * 1000) / 1000];
    };
    let x = M, y = TOP, colW = 0, side = 'L', rx = W - M;
    for (const [k, el] of items) {
      const r = el.getBoundingClientRect();
      if (side === 'L') {
        if (y > TOP && y + r.height > BOTTOM) { x += colW + GAP; y = TOP; colW = 0; }
        if (x + r.width > leftLimit && x > M) { side = 'R'; y = TOP; colW = 0; }   // no room left of the clock: switch to the right side
      }
      if (side === 'R') {
        if (y > TOP && y + r.height > BOTTOM) { rx -= colW + GAP; y = TOP; colW = 0; }
        const w = Math.max(colW, r.width);
        if (rx - w < rightStart && rx < W - M) { rx = W - M; }   // nothing fits anywhere: stack it in the last column
        place(k, el, rx - r.width, y);
      } else place(k, el, x, y);
      y += r.height + GAP; colW = Math.max(colW, r.width);
    }
    try { save(); } catch (_) {}
    try { if (typeof applyOffsets === 'function') applyOffsets(); if (typeof positionChips === 'function') positionChips(); } catch (_) {}
    return true;
  }
  function untidy() { if (!tidyBefore) return; state.offsets = tidyBefore; tidyBefore = null; try { save(); } catch (_) {} try { applyOffsets(); } catch (_) {} }
  window.ydTidy = tidy;

  function go(tabName) { const b = TABS.querySelector('.editor-tab[data-tab="' + tabName + '"]'); if (b) b.click(); }
  function build() {
    page.textContent = '';
    const h = mk('div', 'page-heading'), hd = mk('div');
    hd.append(mk('h2', '', L('Твій робочий стіл', 'Your desktop')), mk('p', '', L('Найголовніше на одній сторінці. Обери образ, стиль віджетів — і готово. Усе інше є в розширених налаштуваннях.', 'The essentials on one page. Pick a look and a widget style and you are done. Everything else lives in the advanced settings.')));
    h.append(hd); page.append(h);
    // looks2.js puts the LOOKS card right under the heading (its page list includes 'home')

    // widget style
    const st = mk('div', 'layout-card s2-card'); st.append(mk('div', 'card-title', L('Стиль віджетів', 'Widget style')));
    const row = mk('div', 's2-ys');
    [['Класичний', 'Classic'], ['iOS', 'iOS'], ['Pixel', 'Pixel'], ['Nothing', 'Nothing'], ['Yamato 2.0', 'Yamato 2.0']].forEach((n, i) => {
      const b = mk('button', 's2-ys-b ys' + i); b.type = 'button'; b.dataset.v = i;
      const pv = mk('span', 's2-ys-pv'); pv.append(mk('i')); b.append(pv, mk('b', '', L(n[0], n[1])));
      b.onclick = () => { state.ys = i; try { save(); } catch (_) {} if (window.ydYsApply) ydYsApply(); mark(); };
      row.append(b);
    });
    st.append(row); page.append(st);

    // everyday switches
    const q = mk('div', 'layout-card s2-card'); q.append(mk('div', 'card-title', L('Швидкі перемикачі', 'Quick switches')));
    if (HOST_ON) {
      q.append(sw(L('Острів угорі екрана', 'Island at the top'), L('Музика, програми й пошук при наведенні', 'Music, apps and search on hover'),
        () => api('/__island/on').then(j => j && j.on), v => api('/__island/on?v=' + (v ? 1 : 0), '').then(j => { if (v) api('/__island/mode?hide=0', ''); return j && j.on; })));
      q.append(sw(L('Запускати з Windows', 'Start with Windows'), L('Стіл оживає одразу після входу', 'The desktop comes alive right after you sign in'),
        () => api('/__autostart').then(j => j && j.on), v => api('/__autostart', JSON.stringify({on: v})).then(j => j && j.on)));
      q.append(sw(L('Спати в іграх', 'Sleep in games'), L('Шпалера зупиняється, коли гра або відео на весь екран — FPS не страждає', 'The wallpaper stops while a game or video is full screen — no FPS lost'),
        () => api('/__mega').then(j => j && j.on), v => api('/__mega', JSON.stringify({on: v})).then(j => j && j.on)));
    }
    q.append(sw(L('Сніг', 'Snow'), L('Падає за іконками й лягає на віджети', 'Falls behind the icons and settles on the widgets'),
      () => !!(state.snow && state.snow.on), v => { state.snow = Object.assign({}, state.snow || {}, {on: v ? 1 : 0}); try { save(); } catch (_) {} if (window.ydSnowApply) ydSnowApply(); return v; }));
    q.append(sw(L('Легке скло', 'Lite glass'), L('Без розмиття під склом — менше навантаження на відеокарту', 'No blur behind the glass — less work for the graphics card'),
      () => !!state.lite, v => { state.lite = v ? 1 : 0; try { save(); } catch (_) {} if (window.ydLiteApply) ydLiteApply(); return v; }));
    page.append(q);

    // tidy grid
    const td = mk('div', 'layout-card s2-card'); td.append(mk('div', 'card-title', L('Акуратна сітка', 'Tidy grid')));
    td.append(mk('p', '', L('Віджети стануть рівними колонками в лівому верхньому куті, а решта столу залишиться вільною — як у мінімалістичних столах. Великий годинник не рухається.', 'The widgets line up in neat columns in the top-left corner and the rest of the desktop stays free, like a minimal desktop. The big clock does not move.')));
    const tb = mk('div', 's2-row'), b1 = mk('button', 'wide-btn primary', L('Розкласти акуратно', 'Tidy up')), b2 = mk('button', 'wide-btn', L('Повернути як було', 'Put them back'));
    b1.type = b2.type = 'button'; b2.disabled = true;
    b1.onclick = () => { if (tidy()) b2.disabled = false; };
    b2.onclick = () => { untidy(); b2.disabled = true; };
    tb.append(b1, b2); td.append(tb); page.append(td);

    // big links
    const lk = mk('div', 's2-links');
    [[L('Усі шпалери', 'All wallpapers'), L('Живі, космос, кіберпанк, природа', 'Living, space, cyberpunk, nature'), 'style'],
     [L('Віджети', 'Widgets'), L('Увімкнути, розставити, налаштувати', 'Switch on, arrange, set up'), 'widgets'],
     [L('Звук і еквалайзер', 'Sound and equalizer'), L('Для всього звуку Windows', 'For all Windows sound'), 'sound'],
     [L('Годинник', 'Clock'), L('Вигляд, 12 / 24 год, дата', 'Look, 12 / 24 h, date'), 'clock']].forEach(x => {
      const b = mk('button', 's2-link'); b.type = 'button'; b.append(mk('b', '', x[0]), mk('small', '', x[1]), mk('span', 's2-arrow', '›'));
      b.onclick = () => go(x[2]); lk.append(b);
    });
    page.append(lk);
    mark();
  }
  function mark() { page.querySelectorAll('.s2-ys-b').forEach(b => b.classList.toggle('on', +b.dataset.v === (state.ys | 0))); }

  /* ---------- SIMPLE / ADVANCED ---------- */
  const foot = mk('div', 's2-adv'); const fb = mk('button', 'switch'); fb.type = 'button'; fb.append(mk('i'));
  const ft = mk('span'); foot.append(ft, fb);
  fb.onclick = () => { ed().adv = ed().adv ? 0 : 1; try { save(); } catch (_) {} apply(); };
  function apply() {
    const simple = SH.getAttribute('data-edlay') === '9' && !ed().adv;
    SH.classList.toggle('s2-simple', simple);
    TABS.querySelectorAll('.editor-tab').forEach(b => b.classList.toggle('s2-hide', simple && !SIMPLE.includes(b.dataset.tab)));
    if (foot.parentNode !== TABS || TABS.lastElementChild !== foot) TABS.append(foot);
    ft.textContent = L('Розширені налаштування', 'Advanced settings'); fb.classList.toggle('on', !!ed().adv);
    tab.textContent = L('Головна', 'Home');
    const act = TABS.querySelector('.editor-tab.active');
    if (simple && act && act.classList.contains('s2-hide')) tab.click();   // the open tab was hidden: go home
  }
  new MutationObserver(() => { if (TABS.lastElementChild !== foot) TABS.append(foot); }).observe(TABS, {childList: true});
  new MutationObserver(apply).observe(SH, {attributes: true, attributeFilter: ['data-edlay']});
  // every time the settings open in the simple mode, they open on HOME
  let wasOpen = OV.classList.contains('open');
  new MutationObserver(() => { const o = OV.classList.contains('open'); if (o && !wasOpen && SH.classList.contains('s2-simple')) tab.click(); wasOpen = o; }).observe(OV, {attributes: true, attributeFilter: ['class']});
  const pt = window.aiOnTranslate; window.aiOnTranslate = function () { const r = pt && pt.apply(this, arguments); build(); apply(); return r; };
  build(); apply();
  setInterval(() => { mark(); if (page.childElementCount < 2) build(); }, 2000);
  window.ydSimpleApply = apply;
})();
