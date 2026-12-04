/* dock2.js - Yamato 2.0 stage 4 (O): the right edge panel.
   - EDIT is now two buttons: "Налаштування" (opens the settings) and "Редагування" (the move mode straight away)
   - four looks, state.dk: 0 pills (a column of glass pills), 1 dock (round icon buttons in a glass bar, names on hover),
     2 card (a small control card, tiles with an icon and a name), 3 one button (a small round button; a click opens the card = control centre)
   - every button gets a drawn icon (CSS mask) and a clean name (data-l, without the old emoji); the buttons and their ids stay the same,
     so everything else (deskclick.js hot zones, wx.js, the lock) keeps working.
   - the look is picked on HOME and next to the edge panel switches (Desk & mouse). */
(function () {
  'use strict';
  if (typeof state === 'undefined') return;
  const $ = id => document.getElementById(id), L = (u, e) => state.uiLang !== 'EN' ? u : e;
  const box = $('edgeUi'), se = $('openEditor'); if (!box || !se) return;
  const mk = (t, c, txt) => { const e = document.createElement(t); if (c) e.className = c; if (txt != null) e.textContent = txt; return e; };

  /* ---------- icons ---------- */
  const SV = p => 'url("data:image/svg+xml,' + encodeURIComponent('<svg xmlns="http://www.w3.org/2000/svg" viewBox="0 0 24 24" fill="none" stroke="#000" stroke-width="1.9" stroke-linecap="round" stroke-linejoin="round">' + p + '</svg>') + '")';
  const IC = {
    openEditor: '<path d="M4 7h9M17 7h3M4 17h3M11 17h9"/><circle cx="15" cy="7" r="2.2"/><circle cx="9" cy="17" r="2.2"/>',
    dkMove: '<path d="M12 3v18M3 12h18M9 6l3-3 3 3M9 18l3 3 3-3M6 9l-3 3 3 3M18 9l3 3-3 3"/>',
    wxEmph: '<circle cx="12" cy="12" r="8.5"/><path d="M12 3.5a8.5 8.5 0 0 1 0 17z" fill="#000"/>',
    wxHide: '<path d="M3 3l18 18M10.6 6.1A10 10 0 0 1 12 6c5 0 9 6 9 6a15.5 15.5 0 0 1-2.7 3.2M6.6 6.7C4.3 8.2 3 12 3 12s4 6 9 6a8.7 8.7 0 0 0 4.3-1.1M9.9 9.9a3 3 0 0 0 4.2 4.2"/>',
    restartBtn: '<path d="M20 12a8 8 0 1 1-2.4-5.7M20 4v4.6h-4.6"/>',
    lockBtn: '<rect x="5" y="11" width="14" height="9.5" rx="2.4"/><path d="M8 11V8a4 4 0 0 1 7.6-1.8"/>',
    lockOn: '<rect x="5" y="11" width="14" height="9.5" rx="2.4"/><path d="M8 11V8a4 4 0 0 1 8 0v3"/>',
    quitBtn: '<path d="M12 3.5v8M7.1 6.4a7.2 7.2 0 1 0 9.8 0"/>',
    dkBtn: '<rect x="4" y="4" width="7" height="7" rx="2.2"/><rect x="13" y="4" width="7" height="7" rx="2.2"/><rect x="4" y="13" width="7" height="7" rx="2.2"/><rect x="13" y="13" width="7" height="7" rx="2.2"/>',
    close: '<path d="M6 6l12 12M18 6L6 18"/>'
  };
  const st = mk('style'); st.id = 'dk2Icons';
  st.textContent = Object.keys(IC).map(k => k === 'lockOn' ? '#lockBtn.on{--dk-i:' + SV(IC.lockOn) + '}' : k === 'close' ? '#edgeUi.dk-open #dkBtn{--dk-i:' + SV(IC.close) + '}' : '#' + k + '{--dk-i:' + SV(IC[k]) + '}').join('\n');
  document.head.append(st);

  /* ---------- the new buttons ---------- */
  const mv = mk('button', 'open-editor dk-move'); mv.type = 'button'; mv.id = 'dkMove';
  se.after(mv);
  mv.onclick = () => { closeCC(); if (typeof beginMove === 'function') beginMove(); };
  const cb = mk('button', 'open-editor dk-btn'); cb.type = 'button'; cb.id = 'dkBtn';
  box.prepend(cb);
  const head = mk('div', 'dk-head'); head.id = 'dkHead'; cb.after(head);
  se.addEventListener('click', () => closeCC());

  /* ---------- clean names ---------- */
  const NAMES = () => ({openEditor: L('Налаштування', 'Settings'), dkMove: L('Редагування', 'Edit'), dkBtn: L('Керування', 'Controls')});
  const clean = s => String(s || '').replace(/^[^\p{L}\p{N}]+/u, '').trim();
  function label() {
    const N = NAMES();
    box.querySelectorAll('.open-editor').forEach(b => {
      let l = N[b.id] || clean(b.textContent);
      if (b.id === 'openEditor' || b.id === 'dkMove' || b.id === 'dkBtn') { if (b.textContent !== l) b.textContent = l; }
      if (b.dataset.l !== l) b.dataset.l = l;
      if (!b.getAttribute('aria-label') || b.dataset.al === '1') { b.setAttribute('aria-label', l); b.dataset.al = '1'; }
    });
    const hl = L('Керування', 'Controls'); if (head.textContent !== hl) head.textContent = hl;
  }
  new MutationObserver(() => label()).observe(box, {subtree: true, childList: true, characterData: true});
  label();

  /* ---------- the looks ---------- */
  const LOOKS = [
    {n: ['Меню', 'Menu'], d: ['Один акуратний список з іконками', 'One tidy list with icons']},
    {n: ['Док', 'Dock'], d: ['Круглі іконки, назва при наведенні', 'Round icons, the name on hover']},
    {n: ['Картка', 'Card'], d: ['Маленька картка керування', 'A small control card']},
    {n: ['Одна кнопка', 'One button'], d: ['Відкриває центр керування', 'Opens a control centre']},
    {n: ['Рядок меню', 'Menu bar'], d: ['Тонка смужка зверху, як у macOS', 'A thin strip at the top, like macOS']},
    {n: ['Док знизу', 'Bottom dock'], d: ['Іконки внизу, ростуть під курсором', 'Icons at the bottom, they grow under the cursor']},
    {n: ['Windows 11', 'Windows 11'], d: ['Панель завдань унизу, іконки по центру', 'A taskbar at the bottom, icons in the middle']},
    {n: ['GNOME', 'GNOME'], d: ['Верхня смужка: Огляд, час, система', 'A top bar: Activities, the clock, the system area']},
    {n: ['Pixel', 'Pixel'], d: ['Смужка статусу, тап — шторка швидких налаштувань', 'A status strip, a tap pulls the quick settings sheet']},
    {n: ['Пілюля', 'Pill'], d: ['Плаваюча пілюля знизу з двома кнопками й меню', 'A floating pill at the bottom: two buttons and a menu']},
    {n: ['Рейка', 'Rail'], d: ['Вузька смужка іконок на лівому краю', 'A narrow strip of icons on the left edge']},
    {n: ['Радіальне', 'Radial'], d: ['Кругла кнопка в кутку, кнопки віялом', 'A round button in the corner, the buttons fan out']},
    {n: ['Куточок', 'Corner'], d: ['Маленька кнопка в кутку відкриває меню', 'A small corner button opens the menu']}
  ];
  /* 4 menu bar and 5 bottom dock have their own place; 0-3 can stand at the right, the left, the top or the bottom (state.dkc.pos) */
  function apply() {
    const v = state.dk | 0, c = dkc(), pos = c.pos || 'r';
    for (let i = 0; i < 13; i++) box.classList.toggle('dk-' + i, i === v || (i === 1 && v === 5));   // the bottom dock is the dock look turned sideways
    ['l', 't', 'b'].forEach(k => box.classList.toggle('dk-p-' + k, v < 4 && pos === k));
    box.classList.toggle('dk-row', v >= 4 || ((v === 0 || v === 1) && (pos === 't' || pos === 'b')));
    box.classList.toggle('dk-top', v === 4 || (v < 4 && pos === 't'));
    box.classList.add('dk2');
    box.dataset.dkOff = c.off.join(' '); box.style.setProperty('--dk-z', String([.85, 1, 1.2][c.sz]));
    box.classList.toggle('dk-mag', !!c.mag && (v === 1 || v === 5));
    document.querySelectorAll('.dk-where').forEach(w => { w.hidden = v >= 4; });
    if (window.euPlace) try { euPlace(); } catch (_) {}
    if (v !== 3) closeCC();
    paintPickers();
    if (window.ydDesk && ydDesk.refresh) try { ydDesk.refresh(); } catch (_) {}
  }
  /* control centre (look 3) */
  let ccT = 0;
  function openCC() { box.classList.add('dk-open'); bump(); }
  function closeCC() { clearTimeout(ccT); box.classList.remove('dk-open'); }
  function bump() { clearTimeout(ccT); ccT = setTimeout(closeCC, 9000); }
  cb.onclick = e => { e.stopPropagation(); if (box.classList.contains('dk-open')) closeCC(); else openCC(); setTimeout(() => { if (window.ydDesk && ydDesk.refresh) try { ydDesk.refresh(); } catch (_) {} }, 30); };
  box.addEventListener('pointermove', () => { if (box.classList.contains('dk-open')) bump(); });
  box.addEventListener('click', e => { const b = e.target.closest('.open-editor'); if (b && b !== cb && b.id !== 'lockBtn' && !b.classList.contains('wx-half')) closeCC(); });
  document.addEventListener('keydown', e => { if (e.key === 'Escape') closeCC(); });
  document.addEventListener('pointerdown', e => { if (!e.target.closest('#edgeUi')) closeCC(); }, true);

  /* ---------- which buttons, size, macOS-style magnify (state.dkc) ---------- */
  const dkc = () => state.dkc || (state.dkc = {off: [], sz: 1, mag: 1, pos: 'r'});
  const BTN = () => [['dkMove', L('Редагування', 'Edit')], ['wxSplit', L('Погода: виділити / сховати', 'Weather: highlight / hide')], ['restartBtn', L('Перезапуск', 'Restart')], ['lockBtn', L('Блокування', 'Lock')], ['quitBtn', L('Вихід', 'Exit')]];
  let mx = -1, my = -1, magRaf = 0;
  function magnify() {   // like the macOS Dock: the icons near the pointer grow, the others stay
    magRaf = 0;
    const on = box.classList.contains('dk-mag') && mx >= 0;
    box.querySelectorAll('.open-editor').forEach(b => {
      if (!on) { b.style.removeProperty('--mag'); return; }
      const r = b.getBoundingClientRect(), row = box.classList.contains('dk-row'), d = Math.abs(row ? mx - (r.left + r.width / 2) : my - (r.top + r.height / 2)), s = 1 + .62 * Math.exp(-(d * d) / (2 * 46 * 46));
      b.style.setProperty('--mag', s.toFixed(3));
    });
  }
  box.addEventListener('pointermove', e => { mx = e.clientX; my = e.clientY; if (!magRaf && box.classList.contains('dk-mag')) magRaf = requestAnimationFrame(magnify); });
  box.addEventListener('pointerleave', () => { mx = -1; if (!magRaf) magRaf = requestAnimationFrame(magnify); });
  const css1 = mk('style'); css1.textContent = BTN_CSS(); document.head.append(css1);
  function BTN_CSS() { return ['dkMove', 'wxSplit', 'restartBtn', 'lockBtn', 'quitBtn'].map(i => '#edgeUi[data-dk-off~="' + i + '"] #' + i).join(',') + '{display:none!important}'; }
  function extras() {
    const c = mk('div', 'dk-extra');
    const t1 = mk('div', 'dk-et', L('Кнопки на панелі', 'Buttons on the panel')), chips = mk('div', 'dk-chips');
    const first = mk('span', 'dk-chip on dk-fix', L('Налаштування', 'Settings')); first.title = L('Завжди на місці, щоб не загубити меню', 'Always there, so you can never lose the menu'); chips.append(first);
    BTN().forEach(([id, n]) => {
      const b = mk('button', 'dk-chip', n); b.type = 'button'; b.dataset.id = id;
      b.onclick = () => { const o = dkc().off, i = o.indexOf(id); if (i < 0) o.push(id); else o.splice(i, 1); try { save(); } catch (_) {} apply(); };
      chips.append(b);
    });
    const tw = mk('div', 'dk-et dk-where', L('Де стоїть панель', 'Where the panel stands')), wg = mk('div', 'dk-seg dk-where dk-pos');
    [['r', L('Праворуч', 'Right')], ['l', L('Ліворуч', 'Left')], ['t', L('Згори', 'Top')], ['b', L('Знизу', 'Bottom')]].forEach(([k, n]) => { const b = mk('button', '', n); b.type = 'button'; b.dataset.pos = k; b.onclick = () => { dkc().pos = k; state.eu = Object.assign({}, state.eu, {x: -1, y: -1}); try { save(); } catch (_) {} apply(); }; wg.append(b); });
    tw.hidden = wg.hidden = (state.dk | 0) >= 4;
    const t2 = mk('div', 'dk-et', L('Розмір', 'Size')), sg = mk('div', 'dk-seg');
    [L('Менша', 'Small'), L('Звичайна', 'Normal'), L('Більша', 'Large')].forEach((n, i) => { const b = mk('button', '', n); b.type = 'button'; b.dataset.sz = i; b.onclick = () => { dkc().sz = i; try { save(); } catch (_) {} apply(); }; sg.append(b); });
    const mg = mk('button', 'dk-chip dk-magb', L('Збільшення, як у macOS (для Дока)', 'Magnify like macOS (Dock look)')); mg.type = 'button'; mg.onclick = () => { dkc().mag = dkc().mag ? 0 : 1; try { save(); } catch (_) {} apply(); };
    c.append(tw, wg, t1, chips, t2, sg, mg); return c;
  }
  function paintExtras() {
    const k = dkc();
    document.querySelectorAll('.dk-chip[data-id]').forEach(b => b.classList.toggle('on', !k.off.includes(b.dataset.id)));
    document.querySelectorAll('.dk-seg [data-sz]').forEach(b => b.classList.toggle('on', +b.dataset.sz === k.sz));
    document.querySelectorAll('.dk-pos [data-pos]').forEach(b => b.classList.toggle('on', b.dataset.pos === (k.pos || 'r')));
    document.querySelectorAll('.dk-magb').forEach(b => b.classList.toggle('on', !!k.mag));
  }

  /* ---------- the picker (HOME + Desk & mouse) ---------- */
  function picker() {
    const c = mk('div', 'layout-card s2-card dk-card'); c.dataset.dk = '1';
    c.append(mk('div', 'card-title', L('Бокова панель', 'Side panel')), mk('p', 'dk-sub', L('Кнопки керування столом: Налаштування, Редагування, Виділити, Сховати, Перезапуск, Блокувати, Вийти. Обери вигляд і місце: збоку, зверху (як рядок меню) або знизу (як док).', 'The desktop controls: Settings, Edit, Highlight, Hide, Restart, Lock, Exit. Pick the look and the place: at a side, at the top (like a menu bar) or at the bottom (like a dock).')));
    const row = mk('div', 'dk-looks');
    LOOKS.forEach((o, i) => {
      const b = mk('button', 'dk-look'); b.type = 'button'; b.dataset.v = i;
      const pv = mk('span', 'dk-pv dk-pv' + i);
      for (let k = 0; k < (i === 3 ? 1 : i === 4 ? 7 : i === 5 ? 5 : i === 9 ? 3 : i >= 11 ? 1 : 6); k++) pv.append(mk('i'));
      b.append(pv, mk('b', '', L(o.n[0], o.n[1])), mk('small', '', L(o.d[0], o.d[1])));
      b.onclick = () => { state.dk = i; try { save(); } catch (_) {} apply(); };
      row.append(b);
    });
    c.append(row, extras()); return c;
  }
  function paintPickers() { document.querySelectorAll('.dk-look').forEach(b => b.classList.toggle('on', +b.dataset.v === (state.dk | 0))); paintExtras(); }
  function ensure() {
    const home = document.querySelector('.editor-page[data-page="home"]');
    if (home && !home.querySelector('[data-dk]') && home.childElementCount > 1) { const c = picker(), lk = home.querySelector('.s2-links'); if (lk) lk.before(c); else home.append(c); }
    const er = document.querySelector('.eu-row');
    if (er && !er.parentNode.querySelector('[data-dk]')) er.before(picker());
    paintPickers();
  }
  const pages = document.querySelector('.editor-pages');
  if (pages) new MutationObserver(() => { const h = document.querySelector('.editor-page[data-page="home"]'); if (h && !h.querySelector('[data-dk]')) ensure(); }).observe(pages, {subtree: true, childList: true});
  const pt = window.aiOnTranslate; window.aiOnTranslate = function () { const r = pt && pt.apply(this, arguments); label(); document.querySelectorAll('[data-dk]').forEach(x => x.remove()); ensure(); return r; };
  ensure(); apply();
  window.ydDockApply = apply; window.ydDockIcons = {SV, IC};
})();
