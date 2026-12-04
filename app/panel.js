/* panel.js - Yamato 2.0: THE CONTROL PANEL. One control centre, three ways to open it (state.pn.f; the dock is the default):
     edge  a slim glass pill on a screen edge (drag it along any edge)      bar  a menu bar at the top, like macOS      dock  your programs + controls at the bottom
   The control centre has everything the old column of buttons had, plus the wallpaper, the music volume and the screen brightness.
   It owns no logic of its own: the old buttons live hidden in #ydCmds (openEditor, wxEmph, wxHide, restartBtn, lockBtn, quitBtn) and are clicked from here, so wx.js, deskclick.js,
   the lock and the workshop actions work as before.
   The wallpaper sits BEHIND the desktop icons: the mouse reaches the page only inside the zones from ydPanel.zones() (deskclick.js asks for them, also while the mouse is locked).
   state.pn = {f: form, s: edge r|l|t|b, p: place along it 0-100, a: 1 = hidden until the pointer comes}. */
(function () {
  'use strict';
  if (typeof state === 'undefined' || (typeof SECONDARY !== 'undefined' && SECONDARY)) return;
  const $ = id => document.getElementById(id), L = (u, e) => state.uiLang !== 'EN' ? u : e;
  const mk = (t, c, x) => { const e = document.createElement(t); if (c) e.className = c; if (x != null) e.textContent = x; return e; };
  const onHost = typeof HOST !== 'undefined' && !!HOST, H = {'X-YD': '1'};
  const P = () => state.pn || (state.pn = {v: 1, f: 'dock', s: 'r', p: 50, a: 0});
  const keep = () => { try { save(); } catch (_) {} };
  const clamp = (v, a, b) => Math.max(a, Math.min(Math.max(a, b), v));
  const press = id => { const b = $(id); if (b) b.click(); };

  const PATH = {
    add: '<path d="M12 6v12M6 12h12"/>',
    cc: '<rect x="3" y="4.5" width="18" height="6.4" rx="3.2"/><circle cx="17.6" cy="7.7" r="1.1" fill="currentColor"/><rect x="3" y="13.1" width="18" height="6.4" rx="3.2"/><circle cx="6.4" cy="16.3" r="1.1" fill="currentColor"/>',
    edit: '<path d="M4 20l1-4.2L16.2 4.6a1.9 1.9 0 0 1 2.7 0l.5.5a1.9 1.9 0 0 1 0 2.7L8.2 19z"/><path d="M14 6.8l3.2 3.2"/>',
    set: '<path d="M12.2 2h-.4a2 2 0 0 0-2 2v.2a2 2 0 0 1-1 1.7l-.4.3a2 2 0 0 1-2 0l-.2-.1a2 2 0 0 0-2.7.7l-.2.4a2 2 0 0 0 .7 2.7l.2.1a2 2 0 0 1 1 1.7v.5a2 2 0 0 1-1 1.8l-.2.1a2 2 0 0 0-.7 2.7l.2.4a2 2 0 0 0 2.7.7l.2-.1a2 2 0 0 1 2 0l.4.3a2 2 0 0 1 1 1.7v.2a2 2 0 0 0 2 2h.4a2 2 0 0 0 2-2v-.2a2 2 0 0 1 1-1.7l.4-.3a2 2 0 0 1 2 0l.2.1a2 2 0 0 0 2.7-.7l.2-.4a2 2 0 0 0-.7-2.7l-.2-.1a2 2 0 0 1-1-1.8v-.5a2 2 0 0 1 1-1.7l.2-.1a2 2 0 0 0 .7-2.7l-.2-.4a2 2 0 0 0-2.7-.7l-.2.1a2 2 0 0 1-2 0l-.4-.3a2 2 0 0 1-1-1.7V4a2 2 0 0 0-2-2z"/><circle cx="12" cy="12" r="3"/>',
    wid: '<rect x="3.5" y="3.5" width="7" height="7" rx="2"/><rect x="13.5" y="3.5" width="7" height="7" rx="2"/><rect x="3.5" y="13.5" width="17" height="7" rx="2"/>',
    emph: '<circle cx="12" cy="12" r="8.5"/><path d="M12 3.5a8.5 8.5 0 0 1 0 17z" fill="currentColor"/>',
    mouse: '<rect x="6.5" y="3" width="11" height="18" rx="5.5"/><path d="M12 7v3.4"/>',
    glass: '<path d="M12 3.2c3.6 4.2 6 7 6 10.2a6 6 0 0 1-12 0c0-3.2 2.4-6 6-10.2z"/>',
    prev: '<path d="M14.5 6l-6 6 6 6"/>', next: '<path d="M9.5 6l6 6-6 6"/>',
    rnd: '<path d="M3 7h3.2c1.6 0 3 .8 3.9 2.1l3.8 5.8A4.6 4.6 0 0 0 17.8 17H21M3 17h3.2c1.2 0 2.2-.4 3-1.2M13.6 8.2A4.6 4.6 0 0 1 17.8 7H21M18.6 4.4L21.2 7l-2.6 2.6M18.6 14.4l2.6 2.6-2.6 2.6"/>',
    vol: '<path d="M4 9.6v4.8h3.2l4.6 3.8V5.8L7.2 9.6z"/><path d="M15.4 9.2a4 4 0 0 1 0 5.6M18 6.6a7.6 7.6 0 0 1 0 10.8"/>',
    sun: '<circle cx="12" cy="12" r="3.9"/><path d="M12 2.8v2M12 19.2v2M2.8 12h2M19.2 12h2M5.5 5.5l1.4 1.4M17.1 17.1l1.4 1.4M5.5 18.5l1.4-1.4M17.1 6.9l1.4-1.4"/>',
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
  /* the part of the screen that the Windows taskbar leaves free */
  function area() {
    const s = screen, t = clamp((s.availTop || 0), 0, 120), l = clamp((s.availLeft || 0), 0, 120);
    return {l, t, r: innerWidth - clamp(s.width - s.availWidth - l, 0, 120), b: innerHeight - clamp(s.height - s.availHeight - t, 0, 120)};
  }
  const edgeOf = () => P().f === 'bar' ? 't' : P().f === 'dock' ? 'b' : P().s;

  let built = '', anchor = null;
  function build() {
    const p = P(), key = p.f + '|' + state.uiLang; if (key === built) return; built = key;
    close(); form.textContent = ''; form.className = 'pn-form pn-' + p.f; anchor = null; clearTimeout(clkT); clearTimeout(batT);
    const c = btn('pn-b pn-ccb', 'cc', L('Центр керування', 'Control centre'), e => { e.stopPropagation(); toggle(c); }); anchor = c; c.setAttribute('aria-expanded', 'false');
    const ed = btn('pn-b', 'edit', L('Редагувати стіл', 'Edit the desktop'), A.edit), st = btn('pn-b', 'set', L('Налаштування', 'Settings'), A.set);
    if (p.f === 'bar') {
      const l = mk('div', 'pn-l'), r = mk('div', 'pn-r'), it = (t, fn, c) => { const b = mk('button', 'pn-m' + (c || ''), t); b.type = 'button'; b.onclick = fn; return b; };
      l.append(it('Yamato', () => A.page('home'), ' pn-brand'), it(L('Редагувати', 'Edit'), A.edit), it(L('Шпалери', 'Wallpapers'), () => A.page('style')), it(L('Віджети', 'Widgets'), () => A.page('widgets')), it(L('Налаштування', 'Settings'), A.set));
      r.append(stW, stB, stC, c); form.append(l, r); paintClock(); pollBat();
    } else if (p.f === 'dock') {
      form.append(apps, ed, st, c); if (onHost) apps.append(addB()); loadApps();
    } else form.append(c, ed, st);
  }

  function place() {
    const p = P(), a = area(), s = edgeOf(); form.dataset.s = s;
    if (p.f !== 'edge') { form.style.left = form.style.top = ''; form.style.setProperty('--pn-by', (innerHeight - a.b) + 'px'); form.style.setProperty('--pn-ay', a.t + 'px'); return; }
    const w = form.offsetWidth, h = form.offsetHeight, G = 10, v = s === 'l' || s === 'r'; let x, y;
    if (v) { x = s === 'l' ? a.l + G : a.r - w - G; y = clamp(a.t + (a.b - a.t) * p.p / 100 - h / 2, a.t + G, a.b - h - G); }
    else {
      y = s === 't' ? a.t + G : a.b - h - G; x = clamp(a.l + (a.r - a.l) * p.p / 100 - w / 2, a.l + G, a.r - w - G);
    }
    form.style.left = Math.round(x) + 'px'; form.style.top = Math.round(y) + 'px';
  }

  /* ---------- hidden until the pointer comes (state.pn.a) ---------- */
  let awake = false, hideT = 0;
  const STRIP = 14;
  function strip() {
    const s = edgeOf(), r = form.getBoundingClientRect(), a = area(), f = P().f, m = 12;
    const box = f === 'edge' ? {l: r.left, t: parseFloat(form.style.top) || 0, w: form.offsetWidth, h: form.offsetHeight} : {l: f === 'bar' ? 0 : innerWidth / 2 - r.width / 2, t: 0, w: f === 'bar' ? innerWidth : r.width, h: form.offsetHeight};
    if (s === 'r') return {left: a.r - STRIP, top: box.t - m, right: a.r, bottom: box.t + box.h + m};
    if (s === 'l') return {left: a.l, top: box.t - m, right: a.l + STRIP, bottom: box.t + box.h + m};
    const lx = f === 'edge' ? parseFloat(form.style.left) || 0 : box.l;
    if (s === 't') return {left: lx - m, top: a.t, right: lx + box.w + m, bottom: a.t + STRIP};
    return {left: lx - m, top: a.b - STRIP, right: lx + box.w + m, bottom: a.b};
  }
  /* a small line at the edge shows where the hidden panel is (panel.css: only while it is away) */
  function setGrip() { if (!P().a) return; const r = strip(); grip.dataset.s = edgeOf(); grip.style.left = (r.left + r.right) / 2 + 'px'; grip.style.top = (r.top + r.bottom) / 2 + 'px'; }
  const inR = (r, e, m) => e.clientX >= r.left - m && e.clientX <= r.right + m && e.clientY >= r.top - m && e.clientY <= r.bottom + m;
  function wake(on) {
    clearTimeout(hideT); if (awake === on) return;
    awake = on; if (!on) setGrip(); form.classList.toggle('pn-away', !!P().a && !on); refresh();
  }
  document.addEventListener('pointermove', e => {
    if (!P().a || drag) return;
    if (open || inR(strip(), e, 0) || (awake && inR(form.getBoundingClientRect(), e, 12))) { wake(true); clearTimeout(hideT); hideT = setTimeout(() => { if (!open) wake(false); }, 2600); }
    else if (awake) { clearTimeout(hideT); hideT = setTimeout(() => { if (!open) wake(false); }, 350); }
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
  let open = false, idleT = 0, quitT = 0, ui = {}, ccLang = '';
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
    return {r, set(v) { if (document.activeElement !== i || !open) i.value = v; fill(); }};
  }
  function buildCC() {
    if (ccLang === state.uiLang) return; ccLang = state.uiLang; cc.textContent = ''; cc.setAttribute('aria-label', L('Центр керування', 'Control centre'));
    const top = mk('div', 'pn-top'), big = (k, t, fn) => { const b = mk('button', 'pn-big'); b.type = 'button'; b.append(ico(k), mk('b', '', t)); b.onclick = fn; return b; };
    top.append(big('edit', L('Редагувати стіл', 'Edit desktop'), A.edit), big('set', L('Налаштування', 'Settings'), A.set));

    const T = [tile('wid', L('Віджети', 'Widgets'), () => !(state.wx && state.wx.h), () => press('wxHide'), [L('Показано', 'Shown'), L('Сховано', 'Hidden')]),
      tile('emph', L('Виділення', 'Highlight'), () => state.wx && state.wx.e, () => press('wxEmph'), [L('Увімкнено', 'On'), L('Вимкнено', 'Off')]),
      onHost && tile('mouse', L('Миша на столі', 'Desktop mouse'), () => !locked(), () => press('lockBtn'), [L('Працює', 'Works'), L('Заблокована', 'Locked')]),
      tile('glass', L('Легке скло', 'Lite glass'), () => state.lite, () => { state.lite = state.lite ? 0 : 1; keep(); if (window.ydLiteApply) ydLiteApply(); }, [L('Увімкнено', 'On'), L('Вимкнено', 'Off')])].filter(Boolean);
    const grid = mk('div', 'pn-grid'); T.forEach(t => grid.append(t.b));

    const w = mk('div', 'pn-wall'), bar = mk('div', 'pn-wb'), nm = mk('button', 'pn-wn'); nm.type = 'button'; nm.onclick = () => A.page('style'); nm.title = L('Усі шпалери', 'All wallpapers');
    bar.append(nm, btn('pn-ws', 'prev', L('Попередні шпалери', 'Previous wallpaper'), () => step(-1)), btn('pn-ws', 'rnd', L('Випадкові шпалери', 'Random wallpaper'), () => step(0)), btn('pn-ws', 'next', L('Наступні шпалери', 'Next wallpaper'), () => step(1)));
    w.append(bar);

    const vol = slider('vol', L('Гучність музики', 'Music volume'), v => volume(v, false), v => volume(v, true));
    const bri = slider('sun', L('Яскравість екрана', 'Screen brightness'), null, v => fetch('/__sys/brightness', {method: 'POST', headers: H, body: JSON.stringify({v})}).catch(() => {}));
    vol.r.hidden = bri.r.hidden = true;

    cc.append(top, grid, w, vol.r, bri.r); ui = {T, w, nm, vol, bri};
    if (onHost) {
      const f = mk('div', 'pn-foot'), a = mk('button', '', L('Перезапустити', 'Restart')), q = mk('button', 'pn-quit', L('Вийти', 'Exit')); a.type = q.type = 'button';
      a.onclick = () => { close(); press('restartBtn'); };
      q.onclick = () => { if (quitT) { clearTimeout(quitT); quitT = 0; press('quitBtn'); return; } q.textContent = L('Точно вийти?', 'Really exit?'); q.classList.add('sure'); quitT = setTimeout(unquit, 3500); };   // two clicks: an exit by accident leaves an empty desktop
      f.append(a, q); cc.append(f); ui.q = q;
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
    if (!ui.T) return; ui.T.forEach(t => t.paint());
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
    fetch('/__sys/brightness', {headers: H, cache: 'no-store'}).then(r => r.ok ? r.json() : null).then(j => { const ok = !!(j && j.ok && Number.isFinite(j.v)); if (!ui.bri) return; ui.bri.r.hidden = !ok; if (ok) ui.bri.set(j.v); if (open) at(); }).catch(() => {});
  }
  /* where the trigger stands when it has finished sliding in (its rect is 28 px off while it moves) */
  function box() {
    const r = form.getBoundingClientRect(), m = new DOMMatrix(getComputedStyle(form).transform);
    return new DOMRect(r.x - m.e - (P().f === 'dock' ? form.offsetWidth / 2 : 0), r.y - m.f, r.width, r.height);
  }
  function at() {   // next to the button that opened it, inside the free part of the screen
    const a = area(), f = box(), q = form.getBoundingClientRect(), n = anchor.getBoundingClientRect(), r = new DOMRect(n.x + f.x - q.x, n.y + f.y - q.y, n.width, n.height), s = edgeOf(), w = cc.offsetWidth, h = cc.offsetHeight, G = 10; let x, y;
    if (s === 'r') { x = f.left - G - w; y = f.top + f.height / 2 - h / 2; } else if (s === 'l') { x = f.right + G; y = f.top + f.height / 2 - h / 2; }
    else { x = r.left + r.width / 2 - w / 2; y = s === 't' ? f.bottom + G : f.top - G - h; }
    x = clamp(x, a.l + G, a.r - w - G); y = clamp(y, a.t + G, a.b - h - G);
    cc.style.left = Math.round(x) + 'px'; cc.style.top = Math.round(y) + 'px';
    cc.style.transformOrigin = Math.round(clamp(r.left + r.width / 2 - x, 0, w)) + 'px ' + Math.round(clamp(r.top + r.height / 2 - y, 0, h)) + 'px';
  }
  const stay = () => { clearTimeout(idleT); idleT = setTimeout(close, 15000); };   // nobody moves the mouse over the page any more: it closes by itself
  function toggle() {
    if (open) return close();
    buildCC(); open = true; wake(true); paint(); veil.hidden = cc.hidden = false; at();
    cc.classList.remove('pn-in'); void cc.offsetWidth; cc.classList.add('pn-in');
    anchor.classList.add('on'); anchor.setAttribute('aria-expanded', 'true'); stay(); bright(); refresh();
  }
  function close() {
    if (!open) return; open = false; clearTimeout(idleT); unquit(); veil.hidden = cc.hidden = true;
    if (anchor) { anchor.classList.remove('on'); anchor.setAttribute('aria-expanded', 'false'); }
    if (P().a) wake(false); refresh();
  }
  veil.addEventListener('pointerdown', e => { e.preventDefault(); close(); });
  cc.addEventListener('pointermove', stay); cc.addEventListener('pointerdown', stay);
  document.addEventListener('keydown', e => { if (e.key === 'Escape' && open) { e.stopPropagation(); close(); } }, true);
  document.addEventListener('yd-state', () => { if (open) paint(); });

  /* ================= MENU BAR: weather, battery, clock ================= */
  const stW = mk('span', 'pn-st'), stB = mk('span', 'pn-st'), stC = mk('span', 'pn-st pn-clk'); stW.hidden = stB.hidden = true;
  let clkT = 0, batT = 0;
  function paintClock() {
    clearTimeout(clkT); if (P().f !== 'bar') return;
    const d = new Date(), h12 = !!(state.clk && state.clk.h12), loc = state.uiLang === 'EN' ? 'en-US' : 'uk-UA';
    stC.textContent = d.toLocaleDateString(loc, {weekday: 'short', day: 'numeric', month: 'short'}).replace(/\.$/, '') + '   ' + d.toLocaleTimeString(loc, {hour: h12 ? 'numeric' : '2-digit', minute: '2-digit', hour12: h12});
    const w = $('weatherWidget'), m = w && /(-?\d{1,2})\s*°/.exec(w.textContent || ''); stW.hidden = !m; if (m) stW.textContent = m[1] + '°';
    clkT = setTimeout(paintClock, 60000 - Date.now() % 60000 + 200);   // wakes only when the minute changes
  }
  function pollBat() {
    clearTimeout(batT); if (P().f !== 'bar' || !onHost) return;
    fetch('/__battery', {headers: H, cache: 'no-store'}).then(r => r.ok ? r.json() : null).then(j => {
      const ok = !!(j && j.ok && j.pct >= 0); stB.hidden = !ok; if (!ok) return;
      stB.textContent = Math.round(j.pct) + '%'; const g = mk('i', 'pn-bat' + (j.pct <= 20 && !j.ac ? ' low' : '') + (j.ac ? ' ac' : '')); g.style.setProperty('--v', Math.round(j.pct) + '%'); stB.append(g);
    }).catch(() => {});
    batT = setTimeout(pollBat, 120000);
  }

  /* ================= DOCK: the pinned programs =================
     The host keeps them (/__apps/cfg) and starts them only by id. They are changed in the settings card below ("+" in the dock opens it). */
  const apps = mk('div', 'pn-apps'), MAX = 12, IC = {}; let appsAt = 0, appsSig = '', CF = null, BY = {}, LIST = [];
  const FIRST = [/^file explorer$|^провідник$/i, /^google chrome$|^microsoft edge$|^firefox$|^opera/i, /^telegram/i, /^discord$/i, /^spotify$/i, /^steam$/i, /^settings$/i];
  const addB = () => btn('pn-b pn-add', 'add', L('Додати програму', 'Add a program'), () => { A.page('home'); setTimeout(() => { const e = document.querySelector('.editor-page[data-page="home"] .pn-ed'); if (e) e.scrollIntoView({block: 'center'}); }, 260); });
  const nameOf = id => String((CF.names && CF.names[id]) || BY[id].n), pins = () => CF ? CF.pins.filter(id => BY[id]).slice(0, MAX) : [];
  const letter = id => mk('span', 'pn-let', nameOf(id).charAt(0).toUpperCase());
  function icon(id, i) {
    (IC[id] = IC[id] || fetch('/__apps/icon?id=' + encodeURIComponent(id), {headers: H}).then(r => r.ok ? r.text() : '').catch(() => '')).then(x => { if (!/^data:image\/png;base64,/.test(x)) { delete IC[id]; return; } const m = new Image(); m.src = x; m.alt = ''; m.draggable = false; i.replaceWith(m); });
    return i;
  }
  function saveApps() { fetch('/__apps/cfg', {method: 'POST', headers: H, body: JSON.stringify(CF)}).catch(() => {}); paintApps(); }
  function loadApps(force) {
    if (!onHost || !force && appsAt && performance.now() - appsAt < 20000) return; appsAt = performance.now();
    const get = p => fetch(p, {headers: H, cache: 'no-store'}).then(r => r.ok ? r.json() : r.status === 404 ? 0 : Promise.reject());
    return Promise.all([get('/__apps/cfg'), get('/__apps/list')]).then(([c, l]) => {
      if (!Array.isArray(l)) return; LIST = l; BY = {}; l.forEach(a => { BY[a.id] = a; });
      if (c && Array.isArray(c.pins)) { CF = c; return paintApps(); }
      CF = {pins: [], uses: {}, names: {}};   // the first start: a few programs most people have (a failed request never comes here: it would wipe the user's own list)
      FIRST.forEach(re => { const a = l.find(x => re.test(x.n)); if (a) CF.pins.push(a.id); }); saveApps();
    }).catch(() => {});
  }
  function paintApps() {
    if (!CF) return; const list = pins(), sig = JSON.stringify([list, list.map(nameOf), state.uiLang]); if (sig === appsSig) return; appsSig = sig;
    apps.textContent = '';
    list.forEach(id => {
      const n = nameOf(id), b = mk('button', 'pn-b pn-app'); b.type = 'button'; b.dataset.l = n; b.setAttribute('aria-label', n); b.append(icon(id, letter(id)));
      b.onclick = () => { b.classList.remove('pn-hop'); void b.offsetWidth; b.classList.add('pn-hop'); fetch('/__apps/run?id=' + encodeURIComponent(id), {method: 'POST', headers: H}).catch(() => {}); };
      apps.append(b);
    });
    apps.append(addB()); cards.forEach(c => { const e = c.querySelector('.pn-ed'); if (e) e._paint(); }); refresh();
  }
  /* the list in the settings: drag to change the order, x to remove, type a name to add */
  function appsEd() {
    const e = mk('div', 'pn-ed'), row = mk('div', 'pn-pins'), add = mk('div', 'pn-find'), q = mk('input'), file = mk('button', 'wide-btn', L('Вибрати файл…', 'Pick a file…')), out = mk('div', 'pn-found');
    q.type = 'text'; q.maxLength = 40; q.autocomplete = 'off'; q.spellcheck = false; q.placeholder = L('Додати програму: почни писати назву', 'Add a program: start typing its name'); file.type = 'button';
    const pin = id => { if (pins().length >= MAX) { if (typeof toast === 'function') toast(L('У доку вже ' + MAX + ' програм — прибери одну', 'The dock already has ' + MAX + ' programs — remove one')); return; } CF.pins = pins().concat(id); saveApps(); find(); };
    const find = () => {
      out.textContent = ''; const s = q.value.trim().toLowerCase(); if (!s || !CF) return;
      const l = LIST.filter(a => !CF.pins.includes(a.id) && nameOf(a.id).toLowerCase().includes(s)).sort((a, b) => nameOf(a.id).toLowerCase().indexOf(s) - nameOf(b.id).toLowerCase().indexOf(s)).slice(0, 8);
      l.forEach(a => { const b = mk('button', 'pn-fnd'); b.type = 'button'; b.append(icon(a.id, letter(a.id)), mk('span', '', nameOf(a.id))); b.onclick = () => { q.value = ''; pin(a.id); q.focus(); }; out.append(b); });
      if (!l.length) out.append(mk('small', '', L('Не знайдено. Спробуй «Вибрати файл…»', 'Not found. Try "Pick a file…"')));
    };
    q.oninput = find; q.onkeydown = ev => { if (ev.key === 'Enter' && out.firstChild && out.firstChild.click) out.firstChild.click(); };
    file.onclick = () => { file.disabled = true; fetch('/__apps/add', {method: 'POST', headers: H}).then(r => r.ok ? r.json() : null).then(j => j && j.id && loadApps(true).then(() => { if (BY[j.id] && !CF.pins.includes(j.id)) pin(j.id); })).catch(() => {}).then(() => { file.disabled = false; }); };
    e._paint = () => {
      row.textContent = '';
      pins().forEach(id => {
        const c = mk('div', 'pn-pin'), x = mk('button', '', '×'); c.dataset.id = id; x.type = 'button'; x.setAttribute('aria-label', L('Прибрати', 'Remove') + ' ' + nameOf(id)); x.title = L('Прибрати', 'Remove');
        x.onclick = () => { CF.pins = pins().filter(p => p !== id); saveApps(); if (BY[id].k === 'custom') fetch('/__apps/remove?id=' + encodeURIComponent(id), {method: 'POST', headers: H}).catch(() => {}); };
        c.append(icon(id, letter(id)), mk('span', '', nameOf(id)), x); row.append(c);
      });
    };
    let g = null;
    row.addEventListener('pointerdown', ev => { const c = ev.target.closest('.pn-pin'); if (c && !ev.button && !ev.target.closest('button')) { g = {c, x: ev.clientX, y: ev.clientY, on: false}; try { row.setPointerCapture(ev.pointerId); } catch (_) {} } });
    row.addEventListener('pointermove', ev => {
      if (!g || !g.on && Math.hypot(ev.clientX - g.x, ev.clientY - g.y) < 6) return; g.on = true; g.c.classList.add('pn-mv');
      const o = [...row.children].find(k => { const r = k.getBoundingClientRect(); return k !== g.c && ev.clientX > r.left && ev.clientX < r.right && ev.clientY > r.top && ev.clientY < r.bottom; });
      if (o) { const r = o.getBoundingClientRect(); row.insertBefore(g.c, ev.clientX > r.left + r.width / 2 ? o.nextSibling : o); }
    });
    const up = () => { if (!g) return; const on = g.on; g.c.classList.remove('pn-mv'); g = null; if (on) { CF.pins = [...row.children].map(k => k.dataset.id); saveApps(); } };
    row.addEventListener('pointerup', up); row.addEventListener('pointercancel', up);
    add.append(q, file); e.append(mk('b', '', L('Програми в доку', 'Programs in the dock')), row, add, out); e._paint(); return e;
  }
  let magX = -1, magR = 0;
  function mag() { magR = 0; form.querySelectorAll('.pn-b').forEach(b => { if (magX < 0 || P().f !== 'dock') { b.style.removeProperty('--m'); return; } const r = b.getBoundingClientRect(), d = magX - (r.left + r.width / 2); b.style.setProperty('--m', (1 + .34 * Math.exp(-d * d / 4200)).toFixed(3)); }); }
  form.addEventListener('pointermove', e => { if (P().f !== 'dock') return; magX = e.clientX; if (!magR) magR = requestAnimationFrame(mag); });
  form.addEventListener('pointerenter', () => { if (P().f === 'dock') loadApps(); });
  form.addEventListener('pointerleave', () => { magX = -1; if (!magR) magR = requestAnimationFrame(mag); });

  /* ================= the settings card (Home, Desktop & mouse) ================= */
  const FORMS = () => [['dock', L('Док', 'Dock'), L('Твої програми й керування внизу', 'Your programs and the controls at the bottom')],
    ['edge', L('Край', 'Edge'), L('Тонка пігулка збоку. Перетягни на будь-який край', 'A slim pill at the side. Drag it to any edge')],
    ['bar', L('Рядок меню', 'Menu bar'), L('Смужка зверху, як у macOS', 'A strip at the top, like macOS')]];
  function fillCard(c) {
    c.textContent = ''; c.append(mk('div', 'card-title', L('Панель керування', 'Control panel')));
    const row = mk('div', 'pn-pick');
    FORMS().forEach(([f, n, d]) => { const b = mk('button', 'pn-o'); b.type = 'button'; b.dataset.f = f; const v = mk('span', 'pn-pv pn-pv-' + f); v.append(mk('i')); b.append(v, mk('b', '', n), mk('small', '', d)); b.onclick = () => { P().f = f; keep(); apply(); }; row.append(b); });
    const r = mk('div', 'switch-row'), tx = mk('div', 'switch-text'), s = mk('button', 'switch pn-auto'); s.type = 'button'; s.setAttribute('role', 'switch'); s.append(mk('i'));
    tx.append(mk('b', '', L('Ховати, поки не потрібна', 'Hide until needed')), mk('small', '', L('З’являється, коли підводиш мишу до її краю екрана', 'It appears when you move the mouse to its screen edge')));
    s.onclick = () => { P().a = P().a ? 0 : 1; keep(); apply(); }; r.append(tx, s); c.append(row, r); if (onHost) c.append(appsEd()); return c;
  }
  const cards = new Set();
  function card() { const c = mk('div', 'layout-card s2-card pn-card'); cards.add(c); fillCard(c); paintCards(); return c; }
  function paintCards() { cards.forEach(c => { if (!c.isConnected && c._was) { cards.delete(c); return; } c._was = c.isConnected; const ed = c.querySelector('.pn-ed'); if (ed) ed.hidden = P().f !== 'dock'; c.querySelectorAll('.pn-o').forEach(b => { const on = b.dataset.f === P().f; b.classList.toggle('on', on); b.setAttribute('aria-pressed', String(on)); }); const s = c.querySelector('.pn-auto'); if (s) { s.classList.toggle('on', !!P().a); s.setAttribute('aria-checked', String(!!P().a)); } }); }

  /* ================= wiring ================= */
  function apply() { build(); awake = !P().a; form.classList.toggle('pn-away', !!P().a); place(); setGrip(); paintCards(); refresh(); }
  const gone = () => { const c = document.body.classList; return c.contains('move-mode') || c.contains('wz-on'); };   // the same classes hide it in panel.css
  window.ydPanel = {
    apply, card, close,
    /* where the mouse belongs to the panel (CSS px). While the control centre is open or the pill is dragged: the whole screen, so a click anywhere closes it */
    zones() {
      if (gone()) return [];
      if (open || (drag && drag.on)) return [{left: 0, top: 0, right: innerWidth, bottom: innerHeight}];
      if (P().a && !awake) return [strip()];
      return [box()];
    },
    /* the place other things must keep free */
    rect() { return P().a ? null : box(); },
    /* moves a box of w x h at x, y out of the panel's way by the shortest step */
    free(x, y, w, h, gap) {
      const r = this.rect(); if (!r || x >= r.right + gap || x + w <= r.left - gap || y >= r.bottom + gap || y + h <= r.top - gap) return [x, y];
      const s = edgeOf(); return s === 'r' ? [r.left - gap - w, y] : s === 'l' ? [r.right + gap, y] : s === 't' ? [x, r.bottom + gap] : [x, r.top - gap - h];
    }
  };
  addEventListener('resize', () => { close(); place(); setGrip(); refresh(); });
  const pt = window.aiOnTranslate; window.aiOnTranslate = function () { const r = pt && pt.apply(this, arguments); close(); cards.forEach(c => { if (c.isConnected) fillCard(c); }); apply(); return r; };
  const slot = $('pnSet'); if (slot) slot.append(card());
  apply();
})();
