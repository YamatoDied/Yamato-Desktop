/* dock3.js - Yamato 2.0 (2.3): THE DOCK AS A TASKBAR: the pinned programs, then every other program that has a window.
   The host keeps the pins (/__apps/cfg), starts programs only by id and tells which windows are open (/__tb/live, a long request: it answers when something changes).
   A click switches to the window, minimizes it or starts the program; several windows: a list. Under the mouse: pictures of the windows. Right click: a menu.
   EVERYTHING in the dock can be dragged, the buttons too: another order, out of the dock = gone (except the control centre), an open program among the pinned ones = pinned.
   New programs: "+" (a click adds, a drag puts it right on its place) or an icon of the desktop dropped on the dock (the host should see the drop and say so in ydDock.live.dr: NOT WRITTEN YET, see PLAN-2.0.md).
   CF.pins = the order of it all: program ids and '@' parts ('@run' = where the open windows stand); CF.off = the buttons the user took out.
   ydDock.live = the last answer of the host (bar3.js takes the keyboard layout from it). */
(function () {
  'use strict';
  if (!window.ydPanel) return;
  const K = ydPanel.kit, {root, form, P, L, H, A, mk, btn, ico, menu, onHost} = K, MAX = 24, IC = {};
  const get = p => fetch(p, {headers: H, cache: 'no-store'}).then(r => r.ok ? r.json() : r.status === 404 ? 0 : Promise.reject());
  const post = (p, body) => fetch(p, {method: 'POST', headers: H, body}).then(r => r.ok ? r : Promise.reject()).catch(() => null);
  const say = t => { if (typeof toast === 'function') toast(t); };

  /* ================= the pinned programs ================= */
  const apps = mk('div', 'pn-apps'), line = mk('i', 'pn-line'); let appsAt = 0, CF = onHost ? null : {pins: []}, BY = {}, LIST = [], on = false, edits = 0;
  /* the buttons of the dock: k = icon, n = name, can = it makes sense here, stay = cannot be taken out */
  const SYS = {
    '@add': {k: 'add', n: () => L('Додати програму', 'Add a program'), can: () => onHost, fn: b => picker(b)},
    '@hide': {k: 'eye', n: () => K.hide.on() ? L('Показати панель Windows та іконки', 'Show the Windows taskbar and icons') : L('Сховати панель Windows та іконки', 'Hide the Windows taskbar and icons'), can: () => K.hide.ok(), act: () => K.hide.on(), fn: () => K.hide.all(!K.hide.on())},
    '@edit': {k: 'edit', n: () => L('Редагувати стіл', 'Edit the desktop'), fn: A.edit},
    '@set': {k: 'set', n: () => L('Налаштування', 'Settings'), fn: A.set},
    '@cc': {k: 'cc', n: () => L('Центр керування', 'Control centre'), stay: 1, fn: b => K.toggle(b)}
  };
  const order = () => { const p = CF.pins, off = CF.off || []; return p.concat(['@run'].concat(Object.keys(SYS)).filter(k => !p.includes(k) && !off.includes(k))); };
  const FIRST = [/^file explorer$|^провідник$/i, /^google chrome$|^microsoft edge$|^firefox$|^opera/i, /^telegram/i, /^discord$/i, /^spotify$/i, /^steam$/i, /^settings$/i];
  const nameOf = id => String((CF && CF.names && CF.names[id]) || (BY[id] ? BY[id].n : '')), pins = () => CF ? CF.pins.filter(id => BY[id]).slice(0, MAX) : [];   // a pin that is not in the list of programs just now (a moved shortcut) stays in CF.pins
  const letter = n => mk('span', 'pn-let', (n || '?').charAt(0).toUpperCase());
  /* the picture of a program; until it comes: its first letter. q = the request that answers with the picture */
  function icon(q, n) {
    const i = letter(n);
    (IC[q] = IC[q] || fetch(q, {headers: H}).then(r => r.ok ? r.text() : '').catch(() => '')).then(x => { if (!/^data:image\/png;base64,/.test(x)) { delete IC[q]; return; } const m = new Image(); m.src = x; m.alt = ''; m.draggable = false; i.replaceWith(m); });
    return i;
  }
  const appIcon = id => icon('/__apps/icon?id=' + encodeURIComponent(id), nameOf(id));
  function saveApps() { edits++; post('/__apps/cfg', JSON.stringify(CF)); paint(); ED.forEach(e => e._paint()); }
  function loadApps(force) {
    if (!onHost || !force && appsAt && performance.now() - appsAt < 60000) return Promise.resolve(); appsAt = performance.now(); const was = edits;
    return Promise.all([get('/__apps/cfg'), get('/__apps/list')]).then(([c, l]) => {
      if (!Array.isArray(l)) return; LIST = l; BY = {}; l.forEach(a => { BY[a.id] = a; });
      if (c && Array.isArray(c.pins)) { if (edits === was) CF = c;   // changed here while the answer was on its way: the newer list wins
        paint(); ED.forEach(e => e._paint()); return; }
      CF = {pins: [], uses: {}, names: {}};   // the first start: a few programs most people have (a failed request never comes here: it would wipe the user's own list)
      FIRST.forEach(re => { const a = l.find(x => re.test(x.n)); if (a) CF.pins.push(a.id); }); saveApps();
    }).catch(() => {});
  }
  /* before = the key it goes in front of (nothing: after the last pinned program) */
  function pin(id, before) {
    if (!CF || CF.pins.includes(id)) return;
    if (BY[id] && pins().length >= MAX) return say(L('У доку вже ' + MAX + ' програм: прибери одну', 'The dock already has ' + MAX + ' programs: remove one'));
    const o = order(), i = o.indexOf(before || '@run'); o.splice(i < 0 ? o.length : i, 0, id); CF.pins = o; CF.off = (CF.off || []).filter(k => k !== id); saveApps();
  }
  function unpin(id) { CF.pins = order().filter(p => p !== id); if (SYS[id]) CF.off = (CF.off || []).concat(id); saveApps(); }
  const pinGroup = (g, before) => post('/__tb/pin?g=' + g).then(r => r && r.json()).then(j => j && j.id && loadApps(true).then(() => pin(j.id, before)));

  /* ================= the open windows ================= */
  const D = window.ydDock = {live: null, sub: [], list: () => LIST, load: loadApps, icon: appIcon, run, act, wake: go};
  let sig = '', busy = false, dead = !onHost, dr = null;
  const asleep = () => document.hidden || document.documentElement.classList.contains('yd-paused');
  const need = () => !dead && !asleep() && (on || P().b);
  function go() {
    if (busy || !need()) return; busy = true;
    fetch('/__tb/live?s=' + sig, {headers: H, cache: 'no-store'}).then(r => { if (r.status === 404) dead = true; return r.ok ? r.json() : Promise.reject(); }).then(j => {
      busy = false; if (j.s !== sig) { sig = j.s; D.live = j; dropped(j.dr || ''); paint(); D.sub.forEach(f => f(j)); } go();
    }).catch(() => { busy = false; setTimeout(go, 4000); });
  }
  document.addEventListener('visibilitychange', go); new MutationObserver(go).observe(document.documentElement, {attributes: true, attributeFilter: ['class']});   // the desktop can be seen again (yd-paused is gone)
  function act(a, h) { return post('/__tb/win?a=' + a + '&h=' + h); }
  function run(id) { return post('/__apps/run?id=' + encodeURIComponent(id)); }

  /* desktop icons dropped on the dock: "number:monitor:id,id"; they go where the mouse is */
  function dropped(v) {
    const was = dr; dr = v; if (was === null || !v || v === was) return; const [, m, ids] = v.split(':'); if (+m !== (typeof MON === 'undefined' ? 0 : +MON)) return;
    if (!ids) return say(L('Цей значок додати не можна', 'This icon cannot be added')); const at = near(); loadApps(true).then(() => ids.split(',').forEach(id => pin(id, at)));
  }
  function near() { const v = K.vert(K.edgeOf()), k = kids().find(k => { const r = k.getBoundingClientRect(); return mx >= 0 && mx < (v ? r.top + r.height / 2 : r.left + r.width / 2); }); return k && k._i && (k._i.id || k._i.sys) ? k._i.key : k ? '@run' : ''; }

  /* what stands in the dock: {key, id: the pin, sys: a button, g: the group of windows, n: name, w: windows} */
  let runs = [];   // the order of the programs that are only open (the user may drag them)
  function items() {
    const G = new Map(), o = [], list = pins();
    if (P().w && D.live) D.live.w.forEach(w => { const id = w.p.split(' ').find(p => list.includes(p)), k = id || w.g; if (!G.has(k)) G.set(k, {key: k, id, g: w.g, n: id ? nameOf(id) : w.n || w.t, w: []}); G.get(k).w.push(w); });
    const run = [...G.values()].filter(i => !i.id).slice(0, 14), at = i => { const n = runs.indexOf(i.key); return n < 0 ? 99 : n; }; run.sort((a, b) => at(a) - at(b));
    if (CF) order().forEach(id => {
      if (id === '@run') return o.push({key: id, n: '', w: []}, ...run); const s = SYS[id];
      if (s) { if (!s.can || s.can()) o.push({key: id, sys: s, n: s.n(), w: []}); } else if (list.includes(id)) o.push(G.get(id) || {key: id, id, g: '', n: nameOf(id), w: []});
    });
    return o;
  }
  const B = new Map(); let shown = [], size = 0;
  function paint() {
    if (!on || dragging) return; shown = items(); const keys = new Set(shown.map(i => i.key)), run = shown.some(i => i.g && !i.id); let grew = false;
    B.forEach((b, k) => { if (!keys.has(k)) { b.remove(); B.delete(k); grew = true; } else b.hidden = false; });
    let prev = null;
    shown.forEach((i, n) => {
      let b = B.get(i.key);
      if (i.key === '@run') { b = line; b._i = i; line.hidden = !run || !n; }   // the line in front of the programs that are only open
      else if (!b) { b = make(i); grew = true; }
      b._i = i; if (b.dataset.l !== i.n) { b.dataset.l = i.n; b.setAttribute('aria-label', i.n); }
      b.classList.toggle('run', i.w.length > 0); b.classList.toggle('act', i.w.some(w => w.a)); b.classList.toggle('many', i.w.length > 1); b.classList.toggle('low', i.w.length > 0 && i.w.every(w => w.m));
      if (i.sys && i.sys.act) b.classList.toggle('act', !!i.sys.act());
      const after = prev ? prev.nextSibling : apps.firstChild; if (after !== b) apps.insertBefore(b, after); prev = b;
    });
    if (grew || !size) { fit(); K.refresh(); }
    if (peekOf) { const i = shown.find(x => x.key === peekOf); if (i && i.w.length) fillPeek(i); else unpeek(); }
  }
  function make(i) {
    const b = mk('button', 'pn-b ' + (i.sys ? 'pn-' + i.key.slice(1) : 'pn-app')); b.type = 'button'; b._i = i; B.set(i.key, b);
    b.append(i.sys ? ico(i.sys.k) : i.id ? appIcon(i.id) : icon('/__tb/icon?g=' + i.g, i.n)); if (!i.sys) b.append(mk('i', 'pn-dot')); return b;
  }
  let len = innerWidth;
  function fit(l) { if (l) len = l; const s = K.clamp(Math.floor((len - 110) / Math.max(shown.length, 1)) - 6, 26, 46); if (s !== size) { size = s; form.style.setProperty('--pn-s', s + 'px'); } }

  function click(b) {
    const i = b._i; if (i.sys) { unpeek(); i.sys.fn(b); return paint(); }
    if (!i.w.length) { b.classList.remove('pn-hop'); void b.offsetWidth; b.classList.add('pn-hop'); return run(i.id); }
    if (i.w.length > 1) { if (peekOf === i.key && peekFix) unpeek(); else { peekAt(b); peekFix = true; } return; }
    unpeek(); const w = i.w[0]; act(w.a && !w.m ? 'min' : 'show', w.h);
  }
  function again(i) { return i.id ? run(i.id) : post('/__tb/win?a=new&g=' + i.g); }
  apps.addEventListener('click', e => { const b = e.target.closest('.pn-b'); if (!b) return; e.stopPropagation(); if (performance.now() - dropAt > 150) click(b); });
  apps.addEventListener('mousedown', e => { const b = e.target.closest('.pn-app'); if (b && e.button === 1) { e.preventDefault(); again(b._i); } });   // the middle button: a new window, like the Windows taskbar

  /* ---------- pictures of the windows under the mouse ---------- */
  let peekOf = '', peekT = 0, peekFix = false, shotAt = 0; const peek = mk('div', 'pn-peek');
  function unpeek() { clearTimeout(peekT); if (!peekOf) return; peekOf = ''; peekFix = false; peek.textContent = ''; K.hidePeek(); }
  function peekAt(b) { if (K.isOpen() || dragging) return; const i = b._i; if (peekOf !== i.key) { peek.textContent = ''; shotAt = 0; } peekOf = i.key; fillPeek(i); K.showPeek(peek, b, K.edgeOf()); }
  function fillPeek(i) {
    const old = {}; [...peek.children].forEach(c => { old[c.dataset.h] = c; }); const fresh = performance.now() - shotAt > 4000; if (fresh) shotAt = performance.now();
    i.w.slice(0, 8).forEach(w => {
      let c = old[w.h]; delete old[w.h];
      if (!c) {
        c = mk('div', 'pn-pw'); c.dataset.h = w.h; const t = mk('button', 'pn-pt'), v = mk('span', 'pn-pv2'), x = btn('pn-px', 'x', L('Закрити вікно', 'Close the window'), () => act('close', w.h)); t.type = 'button';
        v.append(i.id ? appIcon(i.id) : icon('/__tb/icon?g=' + i.g, i.n)); t.append(mk('b'), v); t.onclick = () => { unpeek(); act('show', w.h); }; c.append(t, x); peek.append(c);
      }
      c.querySelector('b').textContent = w.t; c.classList.toggle('act', !!w.a); c.classList.toggle('low', !!w.m);
      if (!w.m && (fresh || !c._s)) { c._s = 1; fetch('/__tb/shot?h=' + w.h, {headers: H, cache: 'no-store'}).then(r => r.ok ? r.blob() : null).then(bl => { if (!bl || !c.isConnected) return; const v = c.querySelector('.pn-pv2'), m = new Image(); m.className = 'pn-shot'; m.alt = ''; m.onload = () => { URL.revokeObjectURL(m.src); const o = v.querySelector('.pn-shot'); if (o) o.remove(); v.append(m); }; m.src = URL.createObjectURL(bl); }).catch(() => {}); }
    });
    Object.values(old).forEach(c => c.remove());
  }
  root.addEventListener('pointerover', e => {
    const b = e.target.closest && e.target.closest('.pn-app'); clearTimeout(peekT);
    if (b && b._i && !K.isOpen()) { if (b._i.key === peekOf) return; peekFix = false; if (b._i.w.length) peekT = setTimeout(() => peekAt(b), peekOf ? 60 : 420); else unpeek(); }
    else if (peekOf && !peek.contains(e.target)) peekT = setTimeout(unpeek, 280);
  });
  root.addEventListener('pointerleave', () => { clearTimeout(peekT); if (peekOf) peekT = setTimeout(unpeek, 320); });
  document.addEventListener('pointerdown', e => { if (peekOf && !root.contains(e.target)) unpeek(); }, true);
  document.addEventListener('pointermove', e => { if (!peekOf || root.contains(e.target)) return; clearTimeout(peekT); peekT = setTimeout(unpeek, 280); }, {passive: true});

  /* ---------- right click ---------- */
  form.addEventListener('contextmenu', e => {
    if (P().f !== 'dock') return; e.preventDefault(); const b = e.target.closest('.pn-app'); unpeek();
    if (!b) {
      const s = [['b', L('Док знизу', 'Dock at the bottom')], ['l', L('Док зліва', 'Dock on the left')], ['r', L('Док справа', 'Dock on the right')], ['t', L('Док зверху', 'Dock at the top')]], h = e.target.closest('button'), a = h || B.get('@cc'), y = h && h._i, m = [];
      if (onHost) m.push({t: L('Додати програму…', 'Add a program…'), k: 'add', fn: () => picker(a)});
      if (y && y.sys && !y.sys.stay) m.push({t: L('Прибрати цю кнопку', 'Take out this button'), k: 'x', fn: () => unpin(y.key)});
      if (K.hide.ok()) m.push(null, {t: L('Ховати панель Windows', 'Hide the Windows taskbar'), on: K.hide.on('bar'), fn: () => K.hide.set('bar', !K.hide.on('bar'))}, {t: L('Ховати іконки столу', 'Hide the desktop icons'), on: K.hide.on('icons'), fn: () => K.hide.set('icons', !K.hide.on('icons'))});
      m.push({t: L('Ховати док, поки не потрібен', 'Hide the dock until needed'), on: P().a, fn() { P().a = P().a ? 0 : 1; K.changed(); }}, null, ...s.map(([k, t]) => ({t, on: P().d === k, fn() { P().d = k; K.changed(); }})), null, {t: L('Налаштування дока', 'Dock settings'), k: 'set', fn: toCard});
      return K.show(menu(m, 'dock'), a, K.edgeOf());
    }
    const i = b._i, m = [{t: i.n}];
    if (i.w.length > 1) i.w.slice(0, 8).forEach(w => m.push({t: w.t, k: 'win', on: !!w.a, fn: () => act('show', w.h)}));
    if (i.w.length > 1) m.push(null);
    m.push({t: i.w.length ? L('Нове вікно', 'New window') : L('Відкрити', 'Open'), k: 'add', fn: () => again(i)});
    m.push(i.id ? {t: L('Відкріпити від дока', 'Unpin from the dock'), k: 'pin', fn: () => unpin(i.id)} : {t: L('Закріпити в доку', 'Pin to the dock'), k: 'pin', fn: () => pinGroup(i.g)});
    if (i.w.length) m.push({t: i.w.length > 1 ? L('Закрити всі вікна', 'Close all windows') : L('Закрити вікно', 'Close the window'), k: 'x', fn: () => i.w.forEach(w => act('close', w.h))});
    K.show(menu(m, 'app-' + i.key), b, K.edgeOf());
  });
  function toCard() { A.page('home'); setTimeout(() => { const e = document.querySelector('.editor-page[data-page="home"] .pn-card'); if (e) e.scrollIntoView({block: 'center'}); }, 260); }

  /* ---------- drag: the icon follows the mouse, the others make room for it ---------- */
  let g = null, dragging = false, dropAt = -1e3;
  const kids = () => [...apps.children].filter(k => !k.hidden), EASE = {duration: 190, easing: 'cubic-bezier(.3,.7,.2,1)'};
  function glide(change) {
    const l = kids(), was = l.map(k => k.getBoundingClientRect()); l.forEach(k => { if (k._fl) k._fl.cancel(); }); change();
    l.forEach((k, i) => { if (k.hidden || (g && k === g.b)) return; const r = k.getBoundingClientRect(), x = was[i].left - r.left, y = was[i].top - r.top; if (Math.abs(x) + Math.abs(y) > 1) k._fl = k.animate([{translate: x + 'px ' + y + 'px'}, {translate: '0 0'}], EASE); });
  }
  const grab = (e, o) => { if (e.button === 0) g = Object.assign({x: e.clientX, y: e.clientY, id: e.pointerId, out: false}, o); };
  apps.addEventListener('pointerdown', e => { const b = e.target.closest('.pn-b'); if (b && !b.classList.contains('on')) grab(e, {b}); });
  function lift() {
    if (g.add) { if (pins().length >= MAX && BY[g.add]) { g = null; return say(L('У доку вже ' + MAX + ' програм: прибери одну', 'The dock already has ' + MAX + ' programs: remove one')); } const s = SYS[g.add]; g.b = make({key: g.add, id: s ? undefined : g.add, sys: s, n: s ? s.n() : nameOf(g.add), w: []}); g.b.hidden = g.out = true; apps.append(g.b); }
    unpeek(); K.close(); dragging = true; mx = -1; mag(); form.classList.add('pn-sort'); const i = g.b._i; g.can = !!g.add || !!i.id || !!(i.sys && !i.sys.stay);
    g.c = g.b.cloneNode(true); g.c.hidden = false; g.c.className = 'pn-ghost' + (i.sys ? ' sys' : ''); g.c.style.width = g.c.style.height = size + 'px'; g.c.dataset.l = L('Прибрати', 'Remove'); root.append(g.c); g.b.classList.add('pn-mv');
  }
  document.addEventListener('pointermove', e => {
    if (!g || e.pointerId !== g.id) return;
    if (!dragging) { if (Math.hypot(e.clientX - g.x, e.clientY - g.y) < 6) return; lift(); if (!g) return; }
    g.c.style.translate = (e.clientX - size / 2) + 'px ' + (e.clientY - size / 2) + 'px';
    const f = form.getBoundingClientRect(), d = Math.max(f.left - e.clientX, e.clientX - f.right, f.top - e.clientY, e.clientY - f.bottom), out = g.can && d > (g.out ? 24 : 60);
    if (out !== g.out) { g.out = out; glide(() => { g.b.hidden = out; }); }
    g.c.classList.toggle('out', out && !g.add); if (out || d > 60) return;
    const v = K.vert(K.edgeOf()), p = v ? e.clientY - f.top : e.clientX - f.left;   // the places without the glide: offsetLeft does not know transforms
    const next = kids().find(k => k !== g.b && p < (v ? k.offsetTop + k.offsetHeight / 2 : k.offsetLeft + k.offsetWidth / 2)) || null; let n = g.b.nextElementSibling; while (n && n.hidden) n = n.nextElementSibling;
    if (next !== n) glide(() => apps.insertBefore(g.b, next));
  });
  function drop(e) {
    if (!g || e.pointerId !== g.id) return; const d = g; g = null; if (!dragging) return; dragging = false; dropAt = performance.now(); form.classList.remove('pn-sort');
    const i = d.b._i, key = i.key, gone = d.out || e.type === 'pointercancel', done = () => { d.c.remove(); d.b.classList.remove('pn-mv'); };
    if (gone) { done(); d.b.hidden = false; if (d.add) { d.b.remove(); B.delete(key); } else if (d.out && e.type !== 'pointercancel') return unpin(key); return paint(); }
    const r = d.b.getBoundingClientRect(), fly = d.c.animate([{}, {translate: r.left + 'px ' + r.top + 'px', scale: r.width / size}], {duration: 150, easing: EASE.easing, fill: 'forwards'}); fly.onfinish = fly.oncancel = done; setTimeout(done, 400);
    /* the new order as it stands. An open program left its group (the line and the open programs after it): it is pinned there */
    const all = [...apps.children].filter(k => k._i), at = all.indexOf(d.b), inRun = k => k && (k === line || (k._i.g && !k._i.id)), q = all.slice(at + 1).find(k => !inRun(k));
    if (!i.id && !i.sys && !(line.hidden ? false : inRun(all[at - 1]))) { if (inRun(all[at + 1]) && all[at + 1] !== line) runs = []; else return void pinGroup(i.g, all[at + 1] === line ? '@run' : q ? q._i.key : '').then(paint); }
    runs = all.filter(k => k !== line && inRun(k)).map(k => k._i.key);
    const seen = all.filter(k => k === line || !inRun(k)).map(k => k._i.key), full = order();   // what is not shown just now (a lost shortcut, a button that makes no sense here) keeps its place behind its neighbour
    full.forEach((k, n) => { if (!seen.includes(k) && k !== key) { const a = seen.indexOf(full[n - 1]); seen.splice(a + 1, 0, k); } });
    CF.pins = seen; if (d.add) CF.off = (CF.off || []).filter(k => k !== key); saveApps();
  }
  document.addEventListener('pointerup', drop); document.addEventListener('pointercancel', drop);

  /* ================= add a program: a search over everything installed ================= */
  function finder(drag) {
    const e = mk('div', 'pn-fi'), q = mk('input'), out = mk('div', 'pn-found'), file = mk('button', 'pn-file'); q.type = 'text'; q.maxLength = 40; q.autocomplete = 'off'; q.spellcheck = false; q.placeholder = L('Пошук програми', 'Find a program'); q.setAttribute('aria-label', q.placeholder);
    file.type = 'button'; file.append(ico('file'), mk('span', '', L('Вибрати файл або ярлик…', 'Pick a file or a shortcut…')));
    const find = () => {
      out.textContent = ''; if (!CF) return; const s = q.value.trim().toLowerCase(), at = a => nameOf(a.id).toLowerCase().indexOf(s);
      const l = LIST.filter(a => !CF.pins.includes(a.id) && at(a) >= 0); l.sort((a, b) => s ? at(a) - at(b) : (b.k === 'desk') - (a.k === 'desk'));   // without a search: first what lies on the desktop
      const row = (id, pic, n) => { const b = mk('button', 'pn-fnd'); b.type = 'button'; b.append(pic, mk('span', '', n)); b.onclick = ev => { ev.stopPropagation(); if (performance.now() - dropAt < 150) return; pin(id); const y = out.scrollTop; find(); out.scrollTop = y; K.again(); }; if (drag) b.addEventListener('pointerdown', ev => grab(ev, {add: id})); out.append(b); };
      if (!s) (CF.off || []).forEach(k => SYS[k] && row(k, ico(SYS[k].k), SYS[k].n()));   // the buttons that were taken out
      l.slice(0, s ? 12 : 60).forEach(a => row(a.id, appIcon(a.id), nameOf(a.id)));
      if (!out.firstChild) out.append(mk('small', '', L('Не знайдено. Спробуй вибрати файл', 'Not found. Try to pick a file')));
    };
    q.oninput = find; q.onkeydown = ev => { if (ev.key === 'Enter' && out.firstChild && out.firstChild.click) out.firstChild.click(); };
    file.onclick = () => { file.disabled = true; post('/__apps/add').then(r => r && r.json()).then(j => j && j.id && loadApps(true).then(() => pin(j.id))).catch(() => {}).then(() => { file.disabled = false; find(); }); };
    e.append(q, out, file); e._find = find; e._q = q; return e;
  }
  function picker(b) { const f = finder(true); f.classList.add('pn-addp'); f.dataset.k = 'add'; f._find(); f.prepend(mk('small', 'pn-tip', L('Клікни або перетягни на місце в доку', 'Click, or drag it to its place in the dock'))); if (K.show(f, b, K.edgeOf())) f._q.focus({preventScroll: true}); loadApps().then(f._find); }

  /* the same list in the settings: drag to change the order, x to remove */
  const ED = new Set();
  function editor() {
    const e = mk('div', 'pn-ed'), row = mk('div', 'pn-pins'), f = finder(); ED.forEach(x => { if (!x.isConnected) ED.delete(x); }); ED.add(e);
    e._paint = () => {
      row.textContent = ''; f._find();
      pins().forEach(id => {
        const c = mk('div', 'pn-pin'), x = mk('button', '', '×'); c.dataset.id = id; x.type = 'button'; x.setAttribute('aria-label', L('Прибрати', 'Remove') + ' ' + nameOf(id)); x.title = L('Прибрати', 'Remove');
        x.onclick = () => { const cu = BY[id].k === 'custom'; unpin(id); if (cu) post('/__apps/remove?id=' + encodeURIComponent(id)); }; c.append(appIcon(id), mk('span', '', nameOf(id)), x); row.append(c);
      });
    };
    let m = null;
    row.addEventListener('pointerdown', ev => { const c = ev.target.closest('.pn-pin'); if (c && !ev.button && !ev.target.closest('button')) { m = {c, x: ev.clientX, y: ev.clientY, on: false}; try { row.setPointerCapture(ev.pointerId); } catch (_) {} } });
    row.addEventListener('pointermove', ev => {
      if (!m || !m.on && Math.hypot(ev.clientX - m.x, ev.clientY - m.y) < 6) return; m.on = true; m.c.classList.add('pn-mv');
      const o = [...row.children].find(k => { const r = k.getBoundingClientRect(); return k !== m.c && ev.clientX > r.left && ev.clientX < r.right && ev.clientY > r.top && ev.clientY < r.bottom; });
      if (o) { const r = o.getBoundingClientRect(); row.insertBefore(m.c, ev.clientX > r.left + r.width / 2 ? o.nextSibling : o); }
    });
    const up = () => { if (!m) return; const was = m.on; m.c.classList.remove('pn-mv'); m = null; if (was) { const l = [...row.children].map(k => k.dataset.id), o = order(); CF.pins = o.map(id => l.includes(id) ? null : id); let n = 0; CF.pins = CF.pins.map(id => id === null ? l[n++] : id); saveApps(); } };
    row.addEventListener('pointerup', up); row.addEventListener('pointercancel', up);
    e.append(mk('b', '', L('Програми в доку', 'Programs in the dock')), row, f); e._paint(); return e;
  }

  /* ---------- the icons grow under the mouse ---------- */
  let mx = -1, mr = 0;
  function mag() { mr = 0; const v = K.vert(K.edgeOf()); form.querySelectorAll('.pn-b').forEach(b => { if (mx < 0 || P().f !== 'dock') { b.style.removeProperty('--m'); return; } const r = b.getBoundingClientRect(), d = mx - (v ? r.top + r.height / 2 : r.left + r.width / 2); b.style.setProperty('--m', (1 + .34 * Math.exp(-d * d / 4200)).toFixed(3)); }); }
  const soon = () => { if (!mr) mr = requestAnimationFrame(mag); };
  form.addEventListener('pointermove', e => { if (P().f !== 'dock' || dragging) return; mx = K.vert(K.edgeOf()) ? e.clientY : e.clientX; soon(); });
  form.addEventListener('pointerenter', () => { if (P().f === 'dock') loadApps(); });
  form.addEventListener('pointerleave', () => { mx = -1; soon(); });

  ydPanel.add('dock', {
    el: apps, editor, fit,
    on() { on = true; paint(); loadApps(); }, off() { on = false; unpeek(); },
    sync() { paint(); go(); }   // a switch in the settings changed
  });
})();
