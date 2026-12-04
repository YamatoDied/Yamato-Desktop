/* bar2.js - 2.0 panel look 4 "Menu bar": a real macOS-style bar over the top of the wallpaper.
   left: logo + "Yamato" menu, Settings, Edit, View menu (highlight / hide / the panel look)   right: weather, battery, date + time, control centre.
   It owns no logic: every item clicks the REAL panel button (#openEditor, #dkMove, #wxEmph, #wxHide, #restartBtn, #lockBtn, #quitBtn), which stay in #edgeUi (hidden in this look),
   so deskclick.js / wx.js / the lock keep working.
   Also: one shared tooltip (#dkTip) for the dock looks and a "running" dot under the active buttons (settings open, edit mode, lock on, highlight / hide on). */
(function () {
  'use strict';
  if (typeof state === 'undefined') return;
  const $ = id => document.getElementById(id), L = (u, e) => state.uiLang !== 'EN' ? u : e;
  const box = $('edgeUi'); if (!box || (typeof SECONDARY !== 'undefined' && SECONDARY)) return;
  const mk = (t, c, x) => { const e = document.createElement(t); if (c) e.className = c; if (x != null) e.textContent = x; return e; };
  const hostOn = () => typeof HOST !== 'undefined' && !!HOST;
  const ICO = () => window.ydDockIcons || null;
  const maskOf = (el, id) => { const I = ICO(); if (I && I.IC[id]) el.style.setProperty('--dk-i', I.SV(I.IC[id])); };
  const off = id => ((state.dkc && state.dkc.off) || []).indexOf(id) >= 0;
  const press = id => { const b = $(id); return !!b && (b.getAttribute('aria-pressed') === 'true' || b.classList.contains('on')); };
  const go = id => { const b = $(id); if (b) b.click(); };

  /* ---------- the bar ---------- */
  const bar = mk('div', 'dk-bar'); bar.id = 'dkBar'; bar.hidden = true;
  const left = mk('div', 'dkb-l'), right = mk('div', 'dkb-r'), pop = mk('div', 'dkb-pop'); pop.hidden = true;
  const logo = mk('button', 'dkb-it dkb-logo'); logo.type = 'button'; logo.append(mk('i', 'dkb-mark'), mk('b', '', 'Yamato'));
  const bSet = mk('button', 'dkb-it'), bEdit = mk('button', 'dkb-it'), bView = mk('button', 'dkb-it');
  [bSet, bEdit, bView].forEach(b => { b.type = 'button'; });
  const sWx = mk('span', 'dkb-st dkb-wx'), sBat = mk('span', 'dkb-st dkb-bat'), sClk = mk('span', 'dkb-st dkb-clk'), bCC = mk('button', 'dkb-it dkb-cc'); bCC.type = 'button'; bCC.append(mk('i'));
  const mid = mk('div', 'dkw-c'); bCC.dataset.al = 'r';
  bar.append(left, mid, right, pop);
  document.body.append(bar);
  const LOOKN = () => [[0, L('Меню', 'Menu')], [1, L('Док', 'Dock')], [2, L('Картка', 'Card')], [3, L('Одна кнопка', 'One button')], [4, L('Рядок меню', 'Menu bar')], [5, L('Док знизу', 'Bottom dock')], [6, 'Windows 11'], [7, 'GNOME'], [8, 'Pixel'], [9, L('Пілюля', 'Pill')], [10, L('Рейка', 'Rail')], [11, L('Радіальне', 'Radial')], [12, L('Куточок', 'Corner')]];
  const lookRows = () => [{h: L('Вигляд панелі', 'Panel look')}].concat(LOOKN().map(([v, n]) => ({t: n, on: (state.dk | 0) === v, act: () => { state.dk = v; try { save(); } catch (_) {} if (window.ydDockApply) ydDockApply(); }})));
  const kind = () => { const v = state.dk | 0; return v === 4 || v >= 6 ? v : 0; };
  /* the three bars share the pieces (status spans, the drop-down); only the layout differs */
  let lkey = '';
  function layout() {
    const k = kind(), key = k + '|' + L('u', 'e') + '|' + ((state.dkc && state.dkc.off) || []).join();
    if (key === lkey) return; lkey = key; closeMenu();
    bar.className = 'dk-bar dkb-k' + k; left.textContent = mid.textContent = right.textContent = '';
    if (k === 4) { labels(); left.append(logo, bSet, bEdit, bView); right.append(sWx, sBat, sClk, bCC); }
    else if (k === 6) {   // Windows 11: a taskbar, the icons in the middle, the tray on the right
      const st = mk('button', 'dkb-it dkw-b dkw-start'); st.type = 'button'; st.dataset.l = L('Меню Yamato', 'Yamato menu'); st.append(mk('i', 'dkw-win')); st.onclick = e => { e.stopPropagation(); openMenu('app', st); };
      mid.append(st);
      [['openEditor', L('Налаштування', 'Settings')], ['dkMove', L('Редагування', 'Edit')], ['wxEmph', L('Виділити погоду', 'Highlight the weather')], ['wxHide', L('Сховати віджети', 'Hide the widgets')], ['lockBtn', L('Блокування', 'Lock')], ['restartBtn', L('Перезапуск', 'Restart')]].forEach(([id, n]) => {
        if (id !== 'openEditor' && off(id === 'wxEmph' || id === 'wxHide' ? 'wxSplit' : id)) return; if ((id === 'lockBtn' || id === 'restartBtn') && !hostOn()) return;
        const b = mk('button', 'dkb-it dkw-b'); b.type = 'button'; b.dataset.id = id; b.dataset.l = n; const ic = mk('i', 'dkb-ic'); maskOf(ic, id); b.append(ic); b.onclick = () => { closeMenu(); go(id); }; mid.append(b);
      });
      right.append(sWx, sBat, sClk); paintRun();
    } else if (k === 7) {   // GNOME: a thin top bar, Activities on the left, the system area on the right (the middle stays free for the Island)
      const ac = mk('button', 'dkb-it dkg-act', L('Огляд', 'Activities')); ac.type = 'button'; ac.onclick = e => { e.stopPropagation(); openMenu('cc', ac); }; ac.onpointerenter = () => { if (cur && cur !== 'cc') openMenu('cc', ac); };
      const sy = mk('button', 'dkb-it dkb-cc dkg-sys'); sy.dataset.al = 'r'; sy.type = 'button'; sy.append(mk('i')); sy.onclick = e => { e.stopPropagation(); openMenu('app', sy); }; sy.onpointerenter = () => { if (cur && cur !== 'app') openMenu('app', sy); };
      left.append(ac); right.append(sWx, sBat, sClk, sy);
    } else if (k === 8) {   // Pixel: a slim status strip; a tap pulls the quick-settings sheet down
      const pull = mk('button', 'dkp-pull'); pull.type = 'button'; pull.dataset.al = 'c'; pull.setAttribute('aria-label', L('Швидкі налаштування', 'Quick settings')); pull.onclick = e => { e.stopPropagation(); openMenu('cc', pull); };
      left.append(sClk); right.append(sWx, sBat, mk('i', 'dkp-grip')); bar.prepend(pull);
    } else if (k === 9) {   // floating pill: bottom centre, two words and a menu
      [['openEditor', L('Налаштування', 'Settings')], ['dkMove', L('Редагування', 'Edit')]].forEach(([id, n]) => { if (id !== 'openEditor' && off(id)) return; const b = mk('button', 'dkb-it dkpl-b'); b.type = 'button'; const ic = mk('i', 'dkb-ic'); maskOf(ic, id); b.append(ic, mk('span', '', n)); b.onclick = () => { closeMenu(); go(id); }; left.append(b); });
      const more = mk('button', 'dkb-it dkpl-more'); more.type = 'button'; more.dataset.al = 'c'; more.setAttribute('aria-label', L('Ще', 'More')); more.append(mk('i')); more.onclick = e => { e.stopPropagation(); openMenu('app', more); };
      right.append(more);
    } else if (k === 10) {   // vertical rail on the left edge
      const lg = mk('button', 'dkb-it dkw-b dkr-logo'); lg.type = 'button'; lg.dataset.l = L('Меню Yamato', 'Yamato menu'); lg.dataset.al = 's'; lg.append(mk('i', 'dkb-mark')); lg.onclick = e => { e.stopPropagation(); openMenu('app', lg); };
      left.append(lg, ...railBtns(['openEditor', 'dkMove', 'wxEmph', 'wxHide']));
      right.append(sClk, ...railBtns(['lockBtn', 'restartBtn']));
    } else if (k === 11) {   // radial: a round button in the corner, the others fan out on an arc
      const main = mk('button', 'dkr-main'); main.type = 'button'; main.setAttribute('aria-label', L('Керування', 'Controls')); main.append(mk('i'));
      main.onclick = e => { e.stopPropagation(); hideTip(); bar.classList.toggle('open'); };
      const ids = ['openEditor', 'dkMove', 'wxEmph', 'wxHide', 'lockBtn', 'restartBtn', 'quitBtn'].filter(id => id === 'openEditor' || !off(id === 'wxEmph' || id === 'wxHide' ? 'wxSplit' : id)).filter(id => hostOn() || !/lockBtn|restartBtn|quitBtn/.test(id));
      const n = ids.length, R = 150;
      ids.forEach((id, i) => { const b = iconBtn(id, ''), a = Math.PI + (n > 1 ? i / (n - 1) : 0) * Math.PI / 2; b.className = 'dkb-it dkw-b dkr-i' + (id === 'quitBtn' ? ' bad' : ''); b.style.setProperty('--x', (Math.cos(a) * R).toFixed(1) + 'px'); b.style.setProperty('--y', (Math.sin(a) * R).toFixed(1) + 'px'); b.style.setProperty('--d', (i * 28) + 'ms'); b.onclick = () => { bar.classList.remove('open'); go(id); }; mid.append(b); });
      mid.append(main);
    } else if (k === 12) {   // a small corner button that opens one list
      const b = mk('button', 'dkc-btn'); b.type = 'button'; b.dataset.al = 'r'; b.setAttribute('aria-label', L('Меню Yamato', 'Yamato menu')); b.append(mk('i')); b.onclick = e => { e.stopPropagation(); openMenu('app', b); };
      left.append(b);
    }
  }
  const NAME6 = () => ({openEditor: L('Налаштування', 'Settings'), dkMove: L('Редагування', 'Edit'), wxEmph: L('Виділити погоду', 'Highlight the weather'), wxHide: L('Сховати віджети', 'Hide the widgets'), lockBtn: L('Блокування', 'Lock'), restartBtn: L('Перезапуск', 'Restart'), quitBtn: L('Вихід', 'Exit')});
  function iconBtn(id) { const b = mk('button', 'dkb-it dkw-b'); b.type = 'button'; b.dataset.id = id; b.dataset.l = NAME6()[id]; const ic = mk('i', 'dkb-ic'); maskOf(ic, id); b.append(ic); b.onclick = () => { closeMenu(); go(id); }; return b; }
  function railBtns(ids) { return ids.filter(id => (id === 'openEditor' || !off(id === 'wxEmph' || id === 'wxHide' ? 'wxSplit' : id)) && (hostOn() || !/lockBtn|restartBtn/.test(id))).map(iconBtn); }
  {
  }

  /* ---------- menus ---------- */
  const MENUS = {
    app: () => [
      {id: 'openEditor', t: L('Налаштування…', 'Settings…')}, {id: 'dkMove', t: L('Редагувати стіл', 'Edit the desktop')}, '-',
      hostOn() && {id: 'restartBtn', t: L('Перезапустити', 'Restart')}, hostOn() && {id: 'lockBtn', t: press('lockBtn') ? L('Розблокувати', 'Unlock') : L('Заблокувати', 'Lock'), ic: press('lockBtn') ? 'lockOn' : 'lockBtn'}, '-',
      hostOn() && {id: 'quitBtn', t: L('Вийти з Yamato', 'Quit Yamato'), bad: 1}
    ].concat(kind() === 4 ? [] : ['-', {id: 'wxEmph', t: L('Виділити погоду', 'Highlight the weather'), on: press('wxEmph')}, {id: 'wxHide', t: L('Сховати віджети', 'Hide the widgets'), on: press('wxHide')}, '-'].concat(lookRows())),
    view: () => [
      {id: 'wxEmph', t: L('Виділити погоду', 'Highlight the weather'), on: press('wxEmph')}, {id: 'wxHide', t: L('Сховати віджети', 'Hide the widgets'), on: press('wxHide')}, '-',
      ...lookRows()
    ],
    cc: () => [{id: 'openEditor', t: L('Налаштування', 'Settings')}, {id: 'dkMove', t: L('Редагування', 'Edit')}, {id: 'wxEmph', t: L('Виділити', 'Highlight'), on: press('wxEmph')}, {id: 'wxHide', t: L('Сховати', 'Hide'), on: press('wxHide')},
      hostOn() && {id: 'lockBtn', t: L('Блокування', 'Lock'), on: press('lockBtn'), ic: press('lockBtn') ? 'lockOn' : 'lockBtn'}, hostOn() && {id: 'restartBtn', t: L('Перезапуск', 'Restart')}, hostOn() && {id: 'quitBtn', t: L('Вихід', 'Exit'), bad: 1}]
  };
  let cur = null;
  function closeMenu() { bar.classList.remove('open'); cur = null; pop.hidden = true; pop.textContent = ''; bar.querySelectorAll('.dkb-it.open').forEach(b => b.classList.remove('open')); }
  function openMenu(name, trg) {
    if (cur === name) return closeMenu();
    closeMenu(); cur = name; trg.classList.add('open');
    const grid = name === 'cc'; pop.className = 'dkb-pop' + (grid ? ' dkb-grid' : '');
    MENUS[name]().filter(x => x && !(x.id && off(x.id) && x.id !== 'openEditor')).forEach(x => {
      if (x === '-') return pop.append(mk('div', 'dkb-sep'));
      if (x.h) return pop.append(mk('div', 'dkb-h', x.h));
      const r = mk('button', 'dkb-row' + (x.on ? ' on' : '') + (x.bad ? ' bad' : '')); r.type = 'button';
      const ic = mk('i', 'dkb-ic'); if (x.id) maskOf(ic, x.ic || x.id); else ic.classList.add('dkb-chk');
      r.append(ic, mk('span', '', x.t));
      r.onclick = () => { closeMenu(); if (x.act) x.act(); else go(x.id); };
      pop.append(r);
    });
    pop.hidden = false;
    const tr = trg.getBoundingClientRect(), w = pop.offsetWidth, h = pop.offsetHeight, al = trg.dataset.al, up = tr.top > innerHeight / 2 && al !== 's', k = kind();
    pop.classList.toggle('dkb-up', up); pop.classList.toggle('dkb-wide', k === 8 && grid);
    pop.style.top = up ? 'auto' : al === 's' ? Math.max(8, Math.min(innerHeight - h - 8, tr.top)) + 'px' : (k === 8 ? '0px' : ''); pop.style.bottom = up ? (innerHeight - tr.top + 8) + 'px' : '';
    pop.style.left = (al === 's' ? tr.right + 10 : Math.max(6, Math.min(innerWidth - w - 6, al === 'r' ? tr.right - w : al === 'c' ? tr.left + tr.width / 2 - w / 2 : tr.left))) + 'px';
  }
  [[logo, 'app'], [bView, 'view'], [bCC, 'cc']].forEach(([b, n]) => {
    b.onclick = e => { e.stopPropagation(); openMenu(n, b); };
    b.onpointerenter = () => { if (cur && cur !== n) openMenu(n, b); };   // like macOS: slide from one open menu to the next
  });
  bSet.onclick = () => { closeMenu(); go('openEditor'); };
  bEdit.onclick = () => { closeMenu(); go('dkMove'); };
  bSet.onpointerenter = bEdit.onpointerenter = () => { if (cur) closeMenu(); };
  document.addEventListener('pointerdown', e => { if (cur && !e.target.closest('#dkBar')) closeMenu(); }, true);
  document.addEventListener('keydown', e => { if (e.key === 'Escape') closeMenu(); });
  window.addEventListener('blur', closeMenu);

  /* ---------- the right side: weather, battery, clock ---------- */
  let bt = 0, bpct = -1, bac = 0, clkT = 0;
  function paintClock() {
    clearTimeout(clkT);
    if (bar.hidden) return;
    const d = new Date(), h12 = state.clk && state.clk.h12, loc = state.uiLang === 'EN' ? 'en-US' : 'uk-UA';
    const day = d.toLocaleDateString(loc, {weekday: 'short', day: 'numeric', month: 'short'}).replace(/\.$/, '');
    const tm = d.toLocaleTimeString(loc, {hour: h12 ? 'numeric' : '2-digit', minute: '2-digit', hour12: !!h12});
    const kk = kind(); if (kk === 6) { sClk.textContent = ''; sClk.append(mk('b', '', tm), mk('small', '', day)); } else sClk.textContent = kk === 10 ? d.toLocaleTimeString(loc, {hour: h12 ? 'numeric' : '2-digit', minute: '2-digit', hour12: !!h12}).replace(/\s?[AP]M/i, '') : kk === 8 ? tm : day + '  ' + tm;
    const w = $('weatherWidget'), m = w && /(-?\d{1,2})\s*°/.exec(w.textContent || '');
    sWx.textContent = m ? m[1] + '°' : ''; sWx.hidden = !m;
    clkT = setTimeout(paintClock, 60000 - (Date.now() % 60000) + 250);   // wakes only when the minute changes
  }
  function paintBat() {
    sBat.hidden = bpct < 0; if (bpct < 0) return;
    sBat.textContent = ''; const g = mk('i', 'dkb-bi'), f = mk('u'); f.style.width = Math.max(8, bpct) + '%'; g.append(f); g.classList.toggle('low', bpct <= 20 && !bac);
    sBat.append(mk('span', '', bpct + '%'), g); if (bac) sBat.append(mk('em', '', '⚡'));
  }
  function pollBat() {
    clearTimeout(bt); if (bar.hidden || !hostOn()) return;
    fetch('/__battery', {headers: {'X-YD': '1'}, cache: 'no-store'}).then(r => r.ok ? r.json() : null).then(j => { if (j && j.ok && typeof j.pct === 'number' && j.pct >= 0) { bpct = Math.round(j.pct); bac = j.ac ? 1 : 0; } else bpct = -1; paintBat(); }).catch(() => {});
    bt = setTimeout(pollBat, 120000);
  }

  /* ---------- show / hide with the look ---------- */
  function labels() { bSet.textContent = L('Налаштування', 'Settings'); bEdit.textContent = L('Редагування', 'Edit'); bView.textContent = L('Вигляд', 'View'); }
  function sync() {
    const on = kind() !== 0;
    if (on) layout();
    if (bar.hidden !== !on) { bar.hidden = !on; if (!on) { closeMenu(); clearTimeout(clkT); clearTimeout(bt); } else { paintClock(); pollBat(); } }
    document.body.classList.toggle('dk-bar-on', on);
    if (on && kind() === 4) { labels(); bEdit.hidden = off('dkMove'); }
  }
  new MutationObserver(sync).observe(box, {attributes: true, attributeFilter: ['class', 'data-dk-off']});
  const pt = window.aiOnTranslate; window.aiOnTranslate = function () { const r = pt && pt.apply(this, arguments); labels(); lkey = ''; sync(); paintClock(); return r; };

  /* ---------- the dock looks: shared tooltip + running dots ---------- */
  const tip = mk('div', 'dk-tip'); tip.id = 'dkTip'; tip.hidden = true; document.body.append(tip);
  function showTip(b, bar6) {
    if ((!bar6 && !box.classList.contains('dk-1')) || !b.dataset.l) return hideTip();
    tip.textContent = b.dataset.l; tip.hidden = false;
    const r = b.getBoundingClientRect(), t = tip.getBoundingClientRect(), row = bar6 && kind() !== 10 || (!bar6 && box.classList.contains('dk-row')), top = !bar6 && box.classList.contains('dk-top');
    let x, y;
    if (row) { x = r.left + r.width / 2 - t.width / 2; y = top ? r.bottom + 10 : r.top - t.height - 10; }
    else { const leftSide = !bar6 && r.left + r.width / 2 > innerWidth / 2; x = leftSide ? r.left - t.width - 12 : r.right + 12; y = r.top + r.height / 2 - t.height / 2; }
    tip.style.left = Math.max(6, Math.min(innerWidth - t.width - 6, x)) + 'px'; tip.style.top = Math.max(6, Math.min(innerHeight - t.height - 6, y)) + 'px';
  }
  function hideTip() { tip.hidden = true; }
  box.addEventListener('pointerover', e => { const b = e.target.closest('.open-editor'); if (b) showTip(b); });
  box.addEventListener('pointerout', e => { if (!e.relatedTarget || !e.relatedTarget.closest || !e.relatedTarget.closest('.open-editor')) hideTip(); });
  box.addEventListener('pointerdown', hideTip);
  bar.addEventListener('pointerover', e => { const b = e.target.closest('.dkw-b'); if (b && !cur && !(kind() === 11 && !bar.classList.contains('open'))) showTip(b, true); else hideTip(); });
  bar.addEventListener('pointerleave', hideTip);
  function paintRun() { const ov = $('editorOverlay'), on = {openEditor: !!(ov && ov.classList.contains('open')), dkMove: document.body.classList.contains('move-mode'), lockBtn: press('lockBtn'), wxEmph: press('wxEmph'), wxHide: press('wxHide')}; bar.querySelectorAll('.dkw-b[data-id]').forEach(b => b.classList.toggle('dk-run', !!on[b.dataset.id])); }
  function runDots() {
    paintRun();
    const ov = $('editorOverlay'), on = {openEditor: !!(ov && ov.classList.contains('open')), dkMove: document.body.classList.contains('move-mode'), lockBtn: press('lockBtn'), wxEmph: press('wxEmph'), wxHide: press('wxHide')};
    Object.keys(on).forEach(id => { const b = $(id); if (b) b.classList.toggle('dk-run', on[id]); });
  }
  const mo = new MutationObserver(runDots);
  [$('editorOverlay'), document.body, $('lockBtn'), $('wxEmph'), $('wxHide')].forEach(el => { if (el) mo.observe(el, {attributes: true, attributeFilter: ['class', 'aria-pressed']}); });
  runDots(); labels(); sync();
})();
