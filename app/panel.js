/* panel.js - Yamato 2.0: THE CONTROL PANEL. One control centre and the things that open it:
     dock  your programs, the open windows and the controls (dock3.js)     edge  a slim glass pill on a screen edge (drag it along any edge)     none  only the top bar
     top bar  a menu bar like macOS, next to any of them (bar3.js, state.pn.b)
   The control centre has everything the old column of buttons had, plus the wallpaper, the music volume and the screen brightness.
   It owns no logic of its own: the old buttons live hidden in #ydCmds (openEditor, wxEmph, wxHide, restartBtn, lockBtn, quitBtn) and are clicked from here, so wx.js, deskclick.js,
   the lock and the workshop actions work as before.
   The wallpaper sits BEHIND the desktop icons: the mouse reaches the page only inside the zones from ydPanel.zones() (deskclick.js asks for them, also while the mouse is locked).
   state.pn = {f: form, s: edge of the pill r|l|t|b, p: place along it 0-100, d: side of the dock b|t|l|r, a: 1 = hidden until the pointer comes, b: 1 = top bar, w: 1 = the dock shows the open windows}.
   ydPanel.kit = what dock3.js and bar3.js build with; everything that opens (menus, the control centre, pickers) goes through kit.show: one at a time, a click outside closes it. */
(function () {
  'use strict';
  if (typeof state === 'undefined' || (typeof SECONDARY !== 'undefined' && SECONDARY)) return;
  const $ = id => document.getElementById(id), L = (u, e) => state.uiLang !== 'EN' ? u : e;
  const mk = (t, c, x) => { const e = document.createElement(t); if (c) e.className = c; if (x != null) e.textContent = x; return e; };
  const onHost = typeof HOST !== 'undefined' && !!HOST, H = {'X-YD': '1'};
  const P = () => state.pn || (state.pn = {v: 1, f: 'dock', s: 'r', p: 50, d: 'b', a: 0, b: 0, w: 1});
  const keep = () => { try { save(); } catch (_) {} };
  const clamp = (v, a, b) => Math.max(a, Math.min(Math.max(a, b), v));
  const press = id => { const b = $(id); if (b) b.click(); };

  const PATH = {
    add: '<path d="M12 6v12M6 12h12"/>',
    eye: '<path d="M3 12s3.4-6 9-6 9 6 9 6-3.4 6-9 6-9-6-9-6z"/><circle cx="12" cy="12" r="2.6"/><path d="M4.5 19.5l15-15"/>',
    cc: '<rect x="3" y="4.5" width="18" height="6.4" rx="3.2"/><circle cx="17.6" cy="7.7" r="1.1" fill="currentColor"/><rect x="3" y="13.1" width="18" height="6.4" rx="3.2"/><circle cx="6.4" cy="16.3" r="1.1" fill="currentColor"/>',
    edit: '<path d="M4 20l1-4.2L16.2 4.6a1.9 1.9 0 0 1 2.7 0l.5.5a1.9 1.9 0 0 1 0 2.7L8.2 19z"/><path d="M14 6.8l3.2 3.2"/>',
    set: '<path d="M12.2 2h-.4a2 2 0 0 0-2 2v.2a2 2 0 0 1-1 1.7l-.4.3a2 2 0 0 1-2 0l-.2-.1a2 2 0 0 0-2.7.7l-.2.4a2 2 0 0 0 .7 2.7l.2.1a2 2 0 0 1 1 1.7v.5a2 2 0 0 1-1 1.8l-.2.1a2 2 0 0 0-.7 2.7l.2.4a2 2 0 0 0 2.7.7l.2-.1a2 2 0 0 1 2 0l.4.3a2 2 0 0 1 1 1.7v.2a2 2 0 0 0 2 2h.4a2 2 0 0 0 2-2v-.2a2 2 0 0 1 1-1.7l.4-.3a2 2 0 0 1 2 0l.2.1a2 2 0 0 0 2.7-.7l.2-.4a2 2 0 0 0-.7-2.7l-.2-.1a2 2 0 0 1-1-1.8v-.5a2 2 0 0 1 1-1.7l.2-.1a2 2 0 0 0 .7-2.7l-.2-.4a2 2 0 0 0-2.7-.7l-.2.1a2 2 0 0 1-2 0l-.4-.3a2 2 0 0 1-1-1.7V4a2 2 0 0 0-2-2z"/><circle cx="12" cy="12" r="3"/>',
    wid: '<rect x="3.5" y="3.5" width="7" height="7" rx="2"/><rect x="13.5" y="3.5" width="7" height="7" rx="2"/><rect x="3.5" y="13.5" width="17" height="7" rx="2"/>',
    emph: '<circle cx="12" cy="12" r="8.5"/><path d="M12 3.5a8.5 8.5 0 0 1 0 17z" fill="currentColor"/>',
    mouse: '<rect x="6.5" y="3" width="11" height="18" rx="5.5"/><path d="M12 7v3.4"/>',
    bolt: '<path d="M13 3 5.5 13.5H11L10 21l8-11h-5.5z"/>',
    glass: '<path d="M12 3.2c3.6 4.2 6 7 6 10.2a6 6 0 0 1-12 0c0-3.2 2.4-6 6-10.2z"/>',
    prev: '<path d="M14.5 6l-6 6 6 6"/>', next: '<path d="M9.5 6l6 6-6 6"/>',
    rnd: '<path d="M3 7h3.2c1.6 0 3 .8 3.9 2.1l3.8 5.8A4.6 4.6 0 0 0 17.8 17H21M3 17h3.2c1.2 0 2.2-.4 3-1.2M13.6 8.2A4.6 4.6 0 0 1 17.8 7H21M18.6 4.4L21.2 7l-2.6 2.6M18.6 14.4l2.6 2.6-2.6 2.6"/>',
    vol: '<path d="M4 9.6v4.8h3.2l4.6 3.8V5.8L7.2 9.6z"/><path d="M15.4 9.2a4 4 0 0 1 0 5.6M18 6.6a7.6 7.6 0 0 1 0 10.8"/>',
    sun: '<circle cx="12" cy="12" r="3.9"/><path d="M12 2.8v2M12 19.2v2M2.8 12h2M19.2 12h2M5.5 5.5l1.4 1.4M17.1 17.1l1.4 1.4M5.5 18.5l1.4-1.4M17.1 6.9l1.4-1.4"/>',
    find: '<circle cx="10.8" cy="10.8" r="6.3"/><path d="M15.6 15.6l4.6 4.6"/>',
    bell: '<path d="M6.2 16.4V11a5.8 5.8 0 0 1 11.6 0v5.4l1.5 1.8H4.7zM10 20.6a2.2 2.2 0 0 0 4 0"/>',
    tray: '<path d="M6.5 14.5L12 9l5.5 5.5"/>',
    bt: '<path d="M7 7.6l10 8.8-5 4.1V3.5l5 4.1-10 8.8"/>',
    wifi: '<path d="M2.8 9.2a13.4 13.4 0 0 1 18.4 0M6 12.7a8.6 8.6 0 0 1 12 0M9.2 16a4 4 0 0 1 5.6 0"/><circle cx="12" cy="19" r=".9" fill="currentColor"/>',
    lan: '<rect x="4" y="4.5" width="16" height="11" rx="2.5"/><path d="M12 15.5v4M8 19.5h8"/>',
    off: '<circle cx="12" cy="12" r="8.2"/><path d="M6.4 6.4l11.2 11.2"/>',
    head: '<path d="M4.5 17v-4.4a7.5 7.5 0 0 1 15 0V17"/><rect x="3.6" y="13.4" width="4.2" height="6.6" rx="2"/><rect x="16.2" y="13.4" width="4.2" height="6.6" rx="2"/>',
    spk: '<rect x="6" y="3" width="12" height="18" rx="3.4"/><circle cx="12" cy="14.6" r="3.2"/><circle cx="12" cy="7.2" r="1.1"/>',
    tv: '<rect x="3" y="4.5" width="18" height="12" rx="2.6"/><path d="M8.5 20h7"/>',
    mute: '<path d="M4 9.6v4.8h3.2l4.6 3.8V5.8L7.2 9.6z"/><path d="M15.6 9.6l4.8 4.8M20.4 9.6l-4.8 4.8"/>',
    win: '<rect x="3.5" y="5" width="17" height="14" rx="3"/><path d="M3.5 9.4h17"/>',
    pin: '<path d="M9 3.8h6l-.8 5.4 3.3 3v1.6h-11v-1.6l3.3-3zM12 13.8v6.4"/>',
    x: '<path d="M7 7l10 10M17 7L7 17"/>', ok: '<path d="M5.5 12.6l4.2 4.2 8.8-9.4"/>', file: '<path d="M6 3.5h7.5L18 8v12.5H6zM13 3.5V8.5h5"/>',
    calc: '<rect x="5" y="3" width="14" height="18" rx="3"/><path d="M8.5 7.5h7M8.7 12h.1M12 12h.1M15.3 12h.1M8.7 16h.1M12 16h.1M15.3 16h.1"/>',
    pic: '<rect x="3.5" y="4.5" width="17" height="15" rx="3"/><circle cx="9" cy="9.6" r="1.5"/><path d="M4 17l5-4.6 3.4 3 3-2.6L20 17"/>'
  };
  const ico = k => { const i = mk('i', 'pn-i'); i.innerHTML = '<svg viewBox="0 0 24 24" fill="none" stroke="currentColor" stroke-width="1.7" stroke-linecap="round" stroke-linejoin="round" aria-hidden="true">' + PATH[k] + '</svg>'; return i; };
  const btn = (c, k, label, fn) => { const b = mk('button', c); b.type = 'button'; if (k) b.append(ico(k)); b.setAttribute('aria-label', label); b.dataset.l = label; b.onclick = fn; return b; };

  /* ---------- actions ---------- */
  const A = {
    edit() { close(); if (typeof beginMove === 'function') beginMove(); },
    set() { close(); press('openEditor'); },
    page(n) { A.set(); setTimeout(() => { const t = document.querySelector('.editor-tab[data-tab="' + n + '"]'); if (t) t.click(); }, 60); }   // the simple settings always open on Home first
  };

  /* ---------- the pieces: the trigger (pill / bar / dock), a veil that catches the click outside, the control centre ---------- */
  const root = mk('div', 'pn-root'); root.id = 'ydPanel';
  const form = mk('div', 'pn-form'), grip = mk('i', 'pn-grip'), veil = mk('div', 'pn-veil'), cc = mk('div', 'pn-cc');
  veil.hidden = cc.hidden = true; cc.setAttribute('role', 'dialog');
  root.append(form, grip, veil, cc); ($('wallpaper') || document.body).append(root);
  const refresh = () => { if (window.ydDesk && ydDesk.refresh) try { ydDesk.refresh(); } catch (_) {} };
  const part = {}, BAR = 32;   // part.dock / part.bar: {el, on(), off()} from dock3.js and bar3.js; BAR = the height of the top bar
  const vert = s => s === 'l' || s === 'r';
  /* the part of the screen that the Windows taskbar (and our top bar) leave free */
  function area(whole) {
    const s = screen, t = clamp((s.availTop || 0), 0, 120), l = clamp((s.availLeft || 0), 0, 120);
    return {l, t: t + (P().b && !whole ? BAR : 0), r: innerWidth - clamp(s.width - s.availWidth - l, 0, 120), b: innerHeight - clamp(s.height - s.availHeight - t, 0, 120)};
  }
  const edgeOf = () => P().f === 'dock' ? P().d : P().s;

  let built = '';
  function build() {
    const p = P(), key = p.f + '|' + p.b + '|' + state.uiLang + '|' + Object.keys(part); if (key === built) return; built = key;
    close(); form.textContent = ''; form.className = 'pn-form pn-' + p.f; form.hidden = p.f === 'none';
    const c = btn('pn-b pn-ccb', 'cc', L('Центр керування', 'Control centre'), e => { e.stopPropagation(); toggle(c); });
    const ed = btn('pn-b', 'edit', L('Редагувати стіл', 'Edit the desktop'), A.edit), st = btn('pn-b', 'set', L('Налаштування', 'Settings'), A.set);
    if (p.f === 'dock') { if (part.dock) form.append(part.dock.el); else form.append(ed, st, c); }   // the dock has these buttons among its own icons: they can be dragged
    else if (p.f === 'edge') form.append(c, ed, st);
    if (part.dock) part.dock[p.f === 'dock' ? 'on' : 'off']();
    if (part.bar) part.bar[p.b ? 'on' : 'off']();
  }

  function place() {
    const p = P(), a = area(), s = edgeOf(); form.dataset.s = s;
    const v = {'--pn-by': innerHeight - a.b, '--pn-ay': a.t, '--pn-ax': a.l, '--pn-bx': innerWidth - a.r, '--pn-bar': area(true).t}; for (const k in v) root.style.setProperty(k, v[k] + 'px');
    if (p.f !== 'edge') {
      form.style.left = form.style.top = '';
      if (part.dock && p.f === 'dock') part.dock.fit(vert(s) ? a.b - a.t : a.r - a.l); return;
    }
    const w = form.offsetWidth, h = form.offsetHeight, G = 10; let x, y;
    if (vert(s)) { x = s === 'l' ? a.l + G : a.r - w - G; y = clamp(a.t + (a.b - a.t) * p.p / 100 - h / 2, a.t + G, a.b - h - G); }
    else { y = s === 't' ? a.t + G : a.b - h - G; x = clamp(a.l + (a.r - a.l) * p.p / 100 - w / 2, a.l + G, a.r - w - G); }
    form.style.left = Math.round(x) + 'px'; form.style.top = Math.round(y) + 'px';
  }

  /* ---------- hidden until the pointer comes (state.pn.a) ---------- */
  let awake = false, hideT = 0;
  const STRIP = 14;
  function strip() {
    const s = edgeOf(), r = box(), a = area(), m = 12;
    if (s === 'r') return {left: a.r - STRIP, top: r.top - m, right: a.r, bottom: r.bottom + m};
    if (s === 'l') return {left: a.l, top: r.top - m, right: a.l + STRIP, bottom: r.bottom + m};
    if (s === 't') return {left: r.left - m, top: a.t, right: r.right + m, bottom: a.t + STRIP};
    return {left: r.left - m, top: a.b - STRIP, right: r.right + m, bottom: a.b};
  }
  /* a small line at the edge shows where the hidden panel is (panel.css: only while it is away) */
  function setGrip() { if (!P().a || form.hidden) return; const r = strip(); grip.dataset.s = edgeOf(); grip.style.left = (r.left + r.right) / 2 + 'px'; grip.style.top = (r.top + r.bottom) / 2 + 'px'; }
  const inR = (r, e, m) => e.clientX >= r.left - m && e.clientX <= r.right + m && e.clientY >= r.top - m && e.clientY <= r.bottom + m;
  function wake(on) {
    clearTimeout(hideT); if (awake === on) return;
    awake = on; if (!on) setGrip(); form.classList.toggle('pn-away', !!P().a && !on); refresh();
  }
  document.addEventListener('pointermove', e => {
    if (!P().a || drag || form.hidden) return;
    if (open || peek || inR(strip(), e, 0) || (awake && inR(form.getBoundingClientRect(), e, 12))) { wake(true); clearTimeout(hideT); hideT = setTimeout(() => { if (!open && !peek) wake(false); }, 2600); }
    else if (awake) { clearTimeout(hideT); hideT = setTimeout(() => { if (!open && !peek) wake(false); }, 350); }
  }, true);

  /* ---------- drag the pill along the edges ---------- */
  let drag = null, dragged = 0;
  form.addEventListener('pointerdown', e => { if (e.button === 0 && P().f === 'edge') drag = {id: e.pointerId, x: e.clientX, y: e.clientY, on: false}; });
  document.addEventListener('pointermove', e => {
    if (!drag || e.pointerId !== drag.id) return;
    if (!drag.on) { if (Math.hypot(e.clientX - drag.x, e.clientY - drag.y) < 8) return; drag.on = true; close(); form.classList.add('pn-drag'); refresh(); }
    const p = P(), a = area(), d = {l: e.clientX - a.l, r: a.r - e.clientX, t: e.clientY - a.t, b: a.b - e.clientY};
    let s = p.s; for (const k in d) if (d[k] < d[s] - 50) s = k;   // 50 px in favour of the edge it is on: no jumping in a corner
    const v = s === 'l' || s === 'r';
    p.s = s; p.p = Math.round(clamp(v ? (e.clientY - a.t) / (a.b - a.t) : (e.clientX - a.l) / (a.r - a.l), 0, 1) * 1000) / 10;
    place(); e.preventDefault();
  });
  function drop(e) { if (!drag || e.pointerId !== drag.id) return; const on = drag.on; drag = null; if (on) { dragged = performance.now(); form.classList.remove('pn-drag'); keep(); paintCards(); refresh(); } }
  document.addEventListener('pointerup', drop); document.addEventListener('pointercancel', drop);
  form.addEventListener('click', e => { if (performance.now() - dragged < 120) { e.stopPropagation(); e.preventDefault(); } }, true);   // the end of a drag is not a click
  /* hover is a class, not :hover - some browsers get the mouse through the host (mouseinj.js), and a played pointer makes no :hover */
  root.addEventListener('pointerover', e => { const b = e.target.closest && e.target.closest('button'); root.querySelectorAll('.pn-h').forEach(x => { if (x !== b) x.classList.remove('pn-h'); }); if (b) b.classList.add('pn-h'); form.classList.toggle('pn-near', form.contains(e.target)); });
  root.addEventListener('pointerleave', () => { root.querySelectorAll('.pn-h').forEach(x => x.classList.remove('pn-h')); form.classList.remove('pn-near'); });
  document.addEventListener('pointerover', e => { if (!root.contains(e.target)) form.classList.remove('pn-near'); }, {passive: true});

  /* ================= THE CONTROL CENTRE ================= */
  let open = null, peek = null, idleT = 0, quitT = 0, ui = {}, ccLang = '';
  const locked = () => !!(window.ydDesk && ydDesk.opts().lock);
  function tile(k, title, get, set, words) {
    const b = mk('button', 'pn-t'), tx = mk('span'), s = mk('small'); b.type = 'button'; tx.append(mk('b', '', title), s); b.append(ico(k), tx);
    b.onclick = () => { set(); paint(); };
    return {b, paint() { const on = !!get(); b.classList.toggle('on', on); b.setAttribute('aria-pressed', String(on)); s.textContent = words[on ? 0 : 1]; }};
  }
  function slider(k, label, live, done) {
    const r = mk('label', 'pn-s'), i = mk('input'); i.type = 'range'; i.min = 0; i.max = 100; i.setAttribute('aria-label', label); r.title = label;
    const fill = () => i.style.setProperty('--v', i.value + '%');
    i.oninput = () => { fill(); if (live) live(+i.value); }; i.onchange = () => { fill(); if (done) done(+i.value); };
    r.append(ico(k), i);
    return {r, set(v) { if (document.activeElement !== i || !i.matches(':active,[data-yda]')) i.value = v; fill(); }};
  }
  function buildCC() {
    if (ccLang === state.uiLang) return; ccLang = state.uiLang; cc.textContent = ''; cc.setAttribute('aria-label', L('Центр керування', 'Control centre'));
    const top = mk('div', 'pn-top'), big = (k, t, fn) => { const b = mk('button', 'pn-big'); b.type = 'button'; b.append(ico(k), mk('b', '', t)); b.onclick = fn; return b; };
    top.append(big('edit', L('Редагувати стіл', 'Edit desktop'), A.edit), big('set', L('Налаштування', 'Settings'), A.set));

    const T = [tile('wid', L('Віджети', 'Widgets'), () => !(state.wx && state.wx.h), () => press('wxHide'), [L('Показано', 'Shown'), L('Сховано', 'Hidden')]),
      tile('emph', L('Виділення', 'Highlight'), () => state.wx && state.wx.e, () => press('wxEmph'), [L('Увімкнено', 'On'), L('Вимкнено', 'Off')]),
      onHost && tile('mouse', L('Миша на столі', 'Desktop mouse'), () => !locked(), () => press('lockBtn'), [L('Працює', 'Works'), L('Заблокована', 'Locked')]),
      tile('glass', L('Легке скло', 'Lite glass'), () => state.lite, () => { state.lite = state.lite ? 0 : 1; keep(); if (window.ydLiteApply) ydLiteApply(); }, [L('Увімкнено', 'On'), L('Вимкнено', 'Off')]),
      hideOk && tile('win', L('Панель Windows', 'Windows taskbar'), () => !HIDE.bar, () => hide.set('bar', !HIDE.bar), [L('Показано', 'Shown'), L('Сховано', 'Hidden')]),
      hideOk && tile('file', L('Іконки столу', 'Desktop icons'), () => !HIDE.icons, () => hide.set('icons', !HIDE.icons), [L('Показано', 'Shown'), L('Сховано', 'Hidden')])].filter(Boolean);
    const grid = mk('div', 'pn-grid'); T.forEach(t => grid.append(t.b));

    const prs = mk('div', 'pn-prs');
    const w = mk('div', 'pn-wall'), bar = mk('div', 'pn-wb'), nm = mk('button', 'pn-wn'); nm.type = 'button'; nm.onclick = () => A.page('style'); nm.title = L('Усі шпалери', 'All wallpapers');
    bar.append(nm, btn('pn-ws', 'prev', L('Попередні шпалери', 'Previous wallpaper'), () => step(-1)), btn('pn-ws', 'rnd', L('Випадкові шпалери', 'Random wallpaper'), () => step(0)), btn('pn-ws', 'next', L('Наступні шпалери', 'Next wallpaper'), () => step(1)));
    w.append(bar);

    const vol = slider('vol', L('Гучність музики', 'Music volume'), v => volume(v, false), v => volume(v, true));
    const bri = slider('sun', L('Яскравість екрана', 'Screen brightness'), null, v => fetch('/__sys/brightness', {method: 'POST', headers: H, body: JSON.stringify({v})}).catch(() => {}));
    vol.r.hidden = bri.r.hidden = true;

    cc.append(top, prs, grid, w, vol.r, bri.r); ui = {T, w, nm, vol, bri, prs};
    if (onHost) {
      const f = mk('div', 'pn-foot'), a = mk('button', '', L('Перезапустити', 'Restart')), q = mk('button', 'pn-quit', L('Вийти', 'Exit')); a.type = q.type = 'button';
      a.onclick = () => { close(); press('restartBtn'); };
      q.onclick = () => { if (quitT) { clearTimeout(quitT); quitT = 0; press('quitBtn'); return; } q.textContent = L('Точно вийти?', 'Really exit?'); q.classList.add('sure'); quitT = setTimeout(unquit, 3500); };   // two clicks: an exit by accident leaves an empty desktop
      const x = mk('button', '', L('Вийти з повного екрана', 'Exit full screen')); x.type = 'button'; x.onclick = () => { close(); if (window.ydFullLeave) ydFullLeave(); };
      f.append(a, x, q); cc.append(f); ui.q = q; ui.x = x;
    }
  }
  function unquit() { clearTimeout(quitT); quitT = 0; if (ui.q) { ui.q.textContent = L('Вийти', 'Exit'); ui.q.classList.remove('sure'); } }

  let volT = 0;
  function volume(v, end) {   // the same way as the player widget: the volume of the program that plays
    if (typeof MD === 'undefined' || typeof mwCmd !== 'function') return;
    MD.vol = MD.vv = v; MD.mute = 0; MD.volHold = performance.now() + 2500;
    if (end) { clearTimeout(volT); volT = 0; mwCmd('vol', v); } else if (!volT) volT = setTimeout(() => { volT = 0; mwCmd('vol', MD.vv); }, 110);
  }
  function paint() {
    if (!ui.T) return; ui.T.forEach(t => t.paint()); if (window.ydProf) ydProf.chips(ui.prs); if (ui.x) ui.x.hidden = !(window.ydFullNow && ydFullNow());
    const mb = state.mybg, sc = window.ydSceneList && ydSceneList[(state.scene | 0) - 1];
    if (mb && mb.on) {
      const pic = mb.f && /\.(jpe?g|png|webp|gif|bmp)$/i.test(mb.f);
      ui.w.style.background = pic ? 'center/cover url("/media/' + mb.f + '")' : ''; ui.nm.textContent = (mb.fn || '').replace(/\.[a-z0-9]{2,5}$/i, '') || L('Власні шпалери', 'Own wallpaper');
    } else if (sc) { ui.w.style.background = sc[3]; ui.nm.textContent = sc[1].split('|')[state.uiLang === 'EN' ? 1 : 0] || sc[1]; }
    else { ui.w.style.background = ''; ui.nm.textContent = L('Шпалери', 'Wallpaper'); }
    const m = typeof MD !== 'undefined' ? MD : null; ui.vol.r.hidden = !(m && m.vol >= 0); if (m && m.vol >= 0) ui.vol.set(m.mute ? 0 : m.vol);
  }
  function step(d) {
    const l = window.ydScOrder ? ydScOrder() : []; if (l.length < 2) return;
    const i = l.indexOf((state.scene | 0) - 1);
    let n; if (d) n = i < 0 ? 0 : (i + d + l.length) % l.length; else do { n = Math.floor(Math.random() * l.length); } while (n === i);
    ydScSet(l[n]); paint();
  }
  function bright() {
    if (!onHost) return;
    fetch('/__sys/brightness', {headers: H, cache: 'no-store'}).then(r => r.ok ? r.json() : null).then(j => { const ok = !!(j && j.ok && Number.isFinite(j.v)); if (!ui.bri) return; ui.bri.r.hidden = !ok; if (ok) ui.bri.set(j.v); if (open && open.el === cc) at(cc, open.anchor, open.side); }).catch(() => {});
  }
  /* where the trigger stands when it has finished sliding in (its rect is off while it moves) */
  function box() {
    const r = form.getBoundingClientRect(), m = new DOMMatrix(getComputedStyle(form).transform), d = P().f === 'dock', v = vert(edgeOf());
    return new DOMRect(r.x - m.e - (d && !v ? form.offsetWidth / 2 : 0), r.y - m.f - (d && v ? form.offsetHeight / 2 : 0), r.width, r.height);
  }
  /* el stands next to the button that opened it, inside the free part of the screen; side = the screen edge the button is at */
  function at(el, n0, s, G) {
    const a = area(), inForm = form.contains(n0), f0 = inForm ? form.getBoundingClientRect() : n0.parentElement.getBoundingClientRect(), f = inForm ? box() : f0, n = n0.getBoundingClientRect(), w = el.offsetWidth, h = el.offsetHeight; let x, y; G = G || (inForm ? 10 : 2);
    const r = new DOMRect(n.x + f.x - f0.x, n.y + f.y - f0.y, n.width, n.height), cx = r.left + r.width / 2, cy = r.top + r.height / 2;
    if (s === 'r') { x = f.left - G - w; y = cy - h / 2; } else if (s === 'l') { x = f.right + G; y = cy - h / 2; }
    else { x = inForm || el.classList.contains('pn-cc') ? cx - w / 2 : r.left; y = s === 't' ? f.bottom + G : f.top - G - h; }
    x = clamp(x, a.l + 10, a.r - w - 10); y = clamp(y, a.t + 6, a.b - h - 6);
    el.style.left = Math.round(x) + 'px'; el.style.top = Math.round(y) + 'px';
    el.style.transformOrigin = Math.round(clamp(cx - x, 0, w)) + 'px ' + Math.round(clamp(cy - y, 0, h)) + 'px';
  }
  const stay = () => { clearTimeout(idleT); idleT = setTimeout(close, 15000); };   // nobody moves the mouse over the page any more: it closes by itself
  /* opens el next to the button; the same button again closes it. off() runs when it closes */
  function show(el, btn0, side, off) {
    if (open && open.anchor === btn0 && open.el.dataset.k === el.dataset.k) { close(); return false; }
    close(); hidePeek(); open = {el, anchor: btn0, side, off}; if (form.contains(btn0)) wake(true);
    if (el !== cc) { el.classList.add('pn-pop'); root.append(el); } veil.hidden = el.hidden = false; at(el, btn0, side);
    el.classList.remove('pn-in'); void el.offsetWidth; el.classList.add('pn-in');
    btn0.classList.add('on'); btn0.setAttribute('aria-expanded', 'true'); stay(); refresh(); return true;
  }
  const again = () => { if (open) at(open.el, open.anchor, open.side); };   // its content grew
  function toggle(b) {
    buildCC(); paint(); cc.dataset.k = 'cc'; if (show(cc, b, form.contains(b) ? edgeOf() : 't')) bright();
  }
  function close() {
    if (!open) return; const o = open; open = null; clearTimeout(idleT); unquit(); veil.hidden = true;
    if (o.el === cc) cc.hidden = true; else o.el.remove();
    o.anchor.classList.remove('on'); o.anchor.setAttribute('aria-expanded', 'false');
    if (o.off) o.off(); if (P().a && awake) { clearTimeout(hideT); hideT = setTimeout(() => wake(false), 500); } refresh();
  }
  /* a light window that only follows the mouse (the previews of the dock): no veil, the desktop stays clickable around it */
  function showPeek(el, btn0, side) { if (peek && peek !== el) peek.remove(); peek = el; if (!el.isConnected) root.append(el); at(el, btn0, side, 20); form.classList.add('pn-pk'); refresh(); }
  function hidePeek() { if (!peek) return; peek.remove(); peek = null; form.classList.remove('pn-pk'); refresh(); }
  /* rows for a menu: {t, s: small text, k: icon, on, fn, stay}, null = a line, a node as it is */
  function menu(list, k) {
    const m = mk('div', 'pn-menu'); m.dataset.k = k; m.setAttribute('role', 'menu');
    list.forEach(i => {
      if (!i) return m.append(mk('hr')); if (i.nodeType) return m.append(i); if (!i.fn) return m.append(mk('div', 'pn-mh', i.t));
      const b = mk('button', 'pn-mi' + (i.on ? ' on' : '')), x = mk('span', '', i.t); b.type = 'button'; b.setAttribute('role', 'menuitem'); if (i.k) b.append(i.k.nodeType ? i.k : ico(i.k)); b.append(x); if (i.s) b.append(mk('small', '', i.s)); if (i.on) b.append(ico('ok'));
      b.onclick = e => { e.stopPropagation(); if (!i.stay) close(); i.fn(b); }; m.append(b);
    });
    return m;
  }
  veil.addEventListener('pointerdown', e => { e.preventDefault(); close(); });
  ['pointermove', 'pointerdown', 'keydown'].forEach(n => root.addEventListener(n, () => { if (open) stay(); }, {passive: true}));
  document.addEventListener('keydown', e => { if (e.key === 'Escape' && open) { e.stopPropagation(); close(); } }, true);
  document.addEventListener('yd-state', () => { if (open && open.el === cc) paint(); });

  /* ================= the settings card (Home, Desktop & mouse) ================= */
  const FORMS = () => [['dock', L('Док', 'Dock'), L('Твої програми, відкриті вікна й керування', 'Your programs, the open windows and the controls')],
    ['edge', L('Край', 'Edge'), L('Тонка пігулка збоку. Перетягни на будь-який край', 'A slim pill at the side. Drag it to any edge')],
    ['none', L('Лише рядок зверху', 'Top bar only'), L('Центр керування відкривається з нього', 'The control centre opens from it')]];
  const SIDES = () => [['b', L('Знизу', 'Bottom')], ['l', L('Зліва', 'Left')], ['r', L('Справа', 'Right')], ['t', L('Зверху', 'Top')]];
  const HIDE = {icons: false, bar: false}; let hideOk = onHost && !(typeof EXTRA !== 'undefined' && EXTRA);
  const askHide = (q, o) => fetch('/__tb/hide' + q, Object.assign({headers: H, cache: 'no-store'}, o)).then(r => r.ok ? r.json() : Promise.reject()).then(j => { Object.assign(HIDE, j); }).catch(() => { hideOk = false; }).then(() => { paintCards(); paint(); if (part.dock) part.dock.sync(); });
  const hide = {ok: () => hideOk, on: k => k ? HIDE[k] : HIDE.icons && HIDE.bar, set: (k, v) => askHide('?k=' + k + '&on=' + (v ? 1 : 0), {method: 'POST'}), all: v => hide.set('bar', v).then(() => hide.set('icons', v))};
  function sw(key, t, s, get, set) {
    const r = mk('div', 'switch-row'), tx = mk('div', 'switch-text'), b = mk('button', 'switch'); b.type = 'button'; b.setAttribute('role', 'switch'); b.setAttribute('aria-label', t); b.append(mk('i'));
    r.dataset.sw = key; r._get = get; tx.append(mk('b', '', t), mk('small', '', s)); b.onclick = set; r.append(tx, b); return r;
  }
  const changed = () => { keep(); apply(); if (window.ydGrid) ydGrid.clear(); };   // the user moved the panel: the widgets under it step aside
  const flip = k => () => { P()[k] = P()[k] ? 0 : 1; changed(); };
  function fillCard(c) {
    c.textContent = ''; c.append(mk('div', 'card-title', L('Панель керування', 'Control panel')));
    const row = mk('div', 'pn-pick'), side = mk('div', 'pn-seg'); side.setAttribute('role', 'group'); side.setAttribute('aria-label', L('Місце дока', 'Dock position'));
    FORMS().forEach(([f, n, d]) => { const b = mk('button', 'pn-o'); b.type = 'button'; b.dataset.f = f; const v = mk('span', 'pn-pv pn-pv-' + f); v.append(mk('i')); b.append(v, mk('b', '', n), mk('small', '', d)); b.onclick = () => { P().f = f; if (f === 'none') P().b = 1; changed(); }; row.append(b); });
    SIDES().forEach(([s, n]) => { const b = mk('button', '', n); b.type = 'button'; b.dataset.s = s; b.onclick = () => { P().d = s; changed(); }; side.append(b); });
    c.append(row, side,
      sw('w', L('Відкриті вікна в доку', 'Open windows in the dock'), L('Як панель задач: клік перемикає, згортає й розгортає', 'Like a taskbar: a click switches, minimizes and restores'), () => P().w, flip('w')),
      sw('b', L('Рядок меню зверху', 'Top menu bar'), L('Як у macOS: меню, пошук, звук, мережа, розкладка, годинник', 'Like macOS: menus, search, sound, network, keyboard layout, clock'), () => P().b, () => { P().b = P().b ? 0 : 1; if (!P().b && P().f === 'none') P().f = 'dock'; changed(); }),
      sw('a', L('Ховати, поки не потрібна', 'Hide until needed'), L('Виїжджає, коли підводиш мишу до її краю екрана', 'Slides out when you move the mouse to its screen edge'), () => P().a, flip('a')),
      sw('bar', L('Ховати панель задач Windows', 'Hide the Windows taskbar'), L('Виїжджає, якщо торкнутися мишею краю екрана. Після виходу з Yamato повернеться сама', 'It slides out when the mouse touches the screen edge. It comes back when Yamato closes'), () => HIDE.bar, () => askHide('?k=bar&on=' + (HIDE.bar ? 0 : 1), {method: 'POST'})),
      sw('icons', L('Ховати іконки робочого столу', 'Hide the desktop icons'), L('Файли лишаються на місці. Після виходу з Yamato іконки повернуться самі', 'The files stay where they are. The icons come back when Yamato closes'), () => HIDE.icons, () => askHide('?k=icons&on=' + (HIDE.icons ? 0 : 1), {method: 'POST'})));
    if (part.dock && onHost) c.append(part.dock.editor()); return c;
  }
  const cards = new Set();
  function card() { const c = mk('div', 'layout-card s2-card pn-card'); cards.add(c); fillCard(c); paintCards(); return c; }
  function paintCards() {
    const p = P(), dock = p.f === 'dock';
    cards.forEach(c => {
      if (!c.isConnected && c._was) { cards.delete(c); return; } c._was = c.isConnected;
      const press = (b, on) => { b.classList.toggle('on', on); b.setAttribute('aria-pressed', String(on)); };
      c.querySelectorAll('.pn-o').forEach(b => press(b, b.dataset.f === p.f)); c.querySelectorAll('.pn-seg button').forEach(b => press(b, b.dataset.s === p.d));
      c.querySelectorAll('[data-sw]').forEach(r => { const on = !!r._get(), k = r.dataset.sw, b = r.querySelector('.switch'); b.classList.toggle('on', on); b.setAttribute('aria-checked', String(on)); r.hidden = k === 'w' ? !dock || !onHost : k === 'a' ? p.f === 'none' : (k === 'bar' || k === 'icons') && !hideOk; });
      c.querySelectorAll('.pn-seg,.pn-ed').forEach(e => { e.hidden = !dock; });
    });
  }

  /* ================= wiring ================= */
  function apply() { const p = P(); if (p.f === 'none') p.b = 1; build(); awake = !p.a; form.classList.toggle('pn-away', !!p.a); for (const k in part) part[k].sync(); place(); setGrip(); paintCards(); refresh(); }
  const gone = () => { const c = document.body.classList; return c.contains('move-mode') || c.contains('wz-on'); };   // the same classes hide it in panel.css
  const barBox = () => { const a = area(true); return new DOMRect(0, a.t, innerWidth, BAR); };
  const hits = (r, x, y, w, h, g) => x < r.right + g && x + w > r.left - g && y < r.bottom + g && y + h > r.top - g;
  window.ydPanel = {
    apply, card, close,
    kit: {root, form, part, hide, P, L, H, A, mk, btn, ico, menu, show, close, again, showPeek, hidePeek, step, toggle, slider, keep, changed, refresh, press, clamp, edgeOf, vert, onHost, isOpen: b => !!open && (!b || open.anchor === b), peek: () => peek},
    /* dock3.js / bar3.js put their part in here */
    add(name, o) { part[name] = o; cards.forEach(c => { if (c.isConnected) fillCard(c); }); apply(); },
    /* where the mouse belongs to the panel (CSS px). While something is open or the pill is dragged: the whole screen, so a click anywhere closes it */
    zones() {
      if (gone()) return [];
      if (open || (drag && drag.on)) return [{left: 0, top: 0, right: innerWidth, bottom: innerHeight}];
      const z = []; if (P().b) z.push(barBox());
      if (!form.hidden) { const f = P().a && !awake ? strip() : box(); f.drop = P().f === 'dock'; z.push(f); if (peek) { const q = peek.getBoundingClientRect(), g = 24; z.push({left: q.left - g, top: q.top - g, right: q.right + g, bottom: q.bottom + g}); } }   // with the gap between it and the dock
      return z;
    },
    /* the places other things must keep free */
    rects() { const o = []; if (P().b) o.push(barBox()); if (!P().a && !form.hidden) o.push(box()); return o; },
    /* moves a box of w x h at x, y out of the panel's way by the shortest step */
    free(x, y, w, h, gap) {
      if (P().b) y = Math.max(y, barBox().bottom + gap);
      if (P().a || form.hidden) return [x, y]; const r = box(), s = edgeOf(); if (!hits(r, x, y, w, h, gap)) return [x, y];
      return s === 'r' ? [r.left - gap - w, y] : s === 'l' ? [r.right + gap, y] : s === 't' ? [x, r.bottom + gap] : [x, r.top - gap - h];
    }
  };
  addEventListener('resize', () => { close(); hidePeek(); place(); setGrip(); refresh(); });
  if (screen.addEventListener) screen.addEventListener('change', () => { place(); setGrip(); refresh(); });   // the Windows taskbar was hidden or moved: the page keeps its size, so there is no resize
  const pt = window.aiOnTranslate; window.aiOnTranslate = function () { const r = pt && pt.apply(this, arguments); close(); cards.forEach(c => { if (c.isConnected) fillCard(c); }); apply(); return r; };
  const slot = $('pnSet'); if (slot) slot.append(card());
  if (hideOk) askHide('');
  apply();
})();
