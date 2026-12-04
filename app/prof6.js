/* prof6.js - Yamato 2.0 (stage 2.6): PROFILES = workspaces. A profile is a whole desktop (wallpaper, style, clock, widgets and their places); one click switches, nothing reloads.
   They are the old presets (state.presets), so the voice, the schedule, the search and the menu bar know them:
     {id, name, look, desk: the desktop, ic: icon, lk: 1 = changes are not kept, g: 1 = switch on with a game, a: [{id, n}] = with these programs, tp: made from this template}
   state.wsp = {cur: the profile that is on, back: where to return after an automatic switch, hot: the profile whose rule holds now}.
   What you change belongs to the profile that is on: it is written down when you leave it. Notes, tasks, reminders and timers are never a part of a profile.
   A .yamato file (host: class Setup) = "YAMATO1", a line of JSON and the own wallpaper. window.ydProf. */
(function () {
  'use strict';
  if (typeof state === 'undefined') return;
  const L = (u, e) => state.uiLang === 'EN' ? e : u, mk = (t, c, x) => { const e = document.createElement(t); if (c) e.className = c; if (x != null) e.textContent = x; return e; };
  const safe = f => { try { return f(); } catch (_) {} }, say = t => { if (typeof toast === 'function') toast(t); }, onHost = typeof HOST !== 'undefined' && !!HOST, H = {'X-YD': '1'}, MAX = 24;
  const KEYS = ['tpl', 'palette', 'custom', 'show', 'dtheme', 'scene', 'scrot', 'wfx', 'offsets', 'panelSizes', 'hidden', 'wz', 'wl', 'fm', 'mw', 'pct', 'cx', 'clk', 'music', 'snap', 'ys', 'wg', 'gt', 'lite', 'dn', 'mybg', 'mbacc', 'sq', 'uiScale', 'wzLayout', 'wzPack'];
  const W = () => state.wsp || (state.wsp = {cur: '', back: '', hot: ''}), find = id => state.presets.find(p => p.id === id), keepNow = () => safe(() => save());

  /* ================= a desktop as data ================= */
  function snap() {
    const o = {}; KEYS.forEach(k => { if (state[k] !== undefined) o[k] = clone(state[k]); });
    if (o.sq) { delete o.sq.rem; delete o.sq.act; } if (o.mybg) delete o.mybg.lib;   // reminders, the categories of programs and the list of own wallpapers belong to the user, not to a desktop
    o.brand = String((state.texts && state.texts.brand) || '').slice(0, 60); return o;
  }
  /* from anywhere (a profile, a file): only known keys, cleaned by the same checks as the settings */
  function clean(raw) {
    if (!raw || typeof raw !== 'object' || Array.isArray(raw)) return null;
    const c = clone(state), has = KEYS.filter(k => raw[k] !== undefined && raw[k] !== null), obj = v => v && typeof v === 'object' && !Array.isArray(v);
    has.forEach(k => { c[k] = obj(raw[k]) ? merge(obj(defaults[k]) ? defaults[k] : {}, raw[k]) : clone(raw[k]); });
    if (c.sq) Object.assign(c.sq = Object.assign({}, clone(state.sq), c.sq), {rem: clone(state.sq.rem), act: clone(state.sq.act)});
    if (c.mybg) c.mybg.lib = clone((state.mybg && state.mybg.lib) || {});
    c.presets = []; try { sanitize(c); } catch (_) { return null; }
    const o = {}; has.forEach(k => { o[k] = c[k]; }); if (typeof raw.brand === 'string') o.brand = raw.brand.replace(/[\u0000-\u001f]/g, '').slice(0, 60); return has.length ? o : null;
  }
  function put(desk) {
    const d = clean(desk); if (!d) return false; const ch = KEYS.filter(k => d[k] !== undefined && JSON.stringify(d[k]) !== JSON.stringify(state[k]));
    ch.forEach(k => { state[k] = d[k]; }); if (typeof d.brand === 'string' && state.texts) state.texts.brand = d.brand;
    if (window.ydRedraw) ydRedraw(ch); return true;
  }

  /* ================= switching ================= */
  const uniq = n => { n = String(n || '').replace(/\s+/g, ' ').trim().slice(0, 24) || L('Профіль', 'Profile'); let r = n, i = 2; while (state.presets.some(p => p.name.toLowerCase() === r.toLowerCase())) r = n.slice(0, 21) + ' ' + i++; return r; };
  function add(o) {
    if (state.presets.length >= MAX) { say(L('Профілів уже 24. Видали зайвий', 'There are 24 profiles already. Delete one')); return null; }
    const p = Object.assign({id: 'p' + Date.now().toString(36) + Math.random().toString(36).slice(2, 5), look: curLook(), desk: snap(), ic: 'star'}, o, {name: uniq(o.name)}); state.presets.push(p); return p;
  }
  function write(p) { p.look = curLook(); p.desk = snap(); }
  /* before another desktop comes: this one is written down. The first time it becomes a profile itself, so it can never be lost */
  function leave() { const p = find(W().cur); if (p) { if (!p.lk) write(p); return true; } const n = add({name: L('Мій стіл', 'My desktop'), ic: 'home'}); if (n) W().cur = n.id; return !!n; }
  function go(id, auto) {   // put() checks the whole state and makes new objects of the profiles and of state.wsp: ask for them again after it
    const p = find(id); if (!p) return false;
    if (W().cur === id && !p.lk) { if (!auto) say(L('Цей профіль уже ввімкнено', 'This profile is already on')); return true; }
    if (W().cur !== id && !leave()) return false;
    if (!(p.desk && put(p.desk))) { applyLook(p.look); refreshLook(); }
    W().cur = id; if (!auto) W().back = ''; keepNow(); draw(); say(L('Профіль: ', 'Profile: ') + p.name); return true;
  }

  /* ================= the first three, made of the ready pieces ================= */
  const T = [
    {id: 'work', ic: 'work', n: ['Робота', 'Work'], d: ['Календар, задачі, нотатки', 'Calendar, tasks, notes'], k: {sc: 'g2silk', ys: 4, lay: 'focus', ds: -1, w: ['cal', 'rem', 'daily', 'timer', 'notesPanel']}},
    {id: 'game', ic: 'game', n: ['Ігри', 'Games'], d: ['Вмикається разом із грою', 'Comes on with a game'], g: 1, lite: 1, k: {sc: 'starrynight', ys: 4, lay: 'bottom', ds: 27, w: ['rings', 'batr', 'nowp']}},
    {id: 'chill', ic: 'music', n: ['Музика', 'Music'], d: ['Великий плеєр і сяйво', 'A big player and the aurora'], k: {sc: 'g2aurora', ys: 1, lay: 'mosaic', ds: 28, w: ['nowp', 'face', 'batr']}}];
  const fresh = () => T.filter(t => !state.presets.some(p => p.tp === t.id));
  function make(t) {
    if (!window.ydPacks || !leave()) return; const p = add({name: L(t.n[0], t.n[1]), ic: t.ic, tp: t.id, g: t.g || 0}); if (!p) return; W().cur = p.id; W().back = '';
    ydPacks.run(Object.assign({id: ''}, t.k)); state.wzPack = ''; state.lite = t.lite ? 1 : 0; if (window.ydLiteApply) ydLiteApply(); keepNow(); draw(); say(L('Профіль: ', 'Profile: ') + p.name);
    setTimeout(() => { if (W().cur === p.id) { write(find(p.id)); keepNow(); draw(); } }, 1200);   // when the widgets stand in their places
  }

  /* ================= by itself: with a game or a program ================= */
  let off = 0;
  function watch() {
    const w = W(), rules = state.presets.filter(p => p.g || (p.a && p.a.length)), b = document.body.classList; if ((!rules.length && !w.hot) || b.contains('move-mode') || b.contains('wz-on')) return;
    fetch('/__tb/live?s=x', {headers: H, cache: 'no-store'}).then(r => r.ok ? r.json() : Promise.reject()).then(j => {
      const runs = a => j.w.some(x => x.g === a.id || x.p.split(' ').includes(a.id)), m = rules.find(p => (p.a || []).some(runs)) || (j.gm && rules.find(p => p.g)), id = m ? m.id : '', was = w.hot;
      if (id === was) { off = 0; return; } if (!id && ++off < 3) return; off = 0; w.hot = id;   // a game closes its first window and opens another one: wait a little
      if (id) { if (w.cur !== id) { const from = w.back || w.cur; if (go(id, true)) W().back = from || (state.presets.find(p => p.ic === 'home') || {}).id || ''; } }
      else if (w.back && w.cur === was) { const t = w.back; w.back = ''; go(t, true); } else w.back = '';
      keepNow();
    }).catch(() => {});
  }
  if (onHost && !EXTRA) setInterval(watch, 4000);

  /* ================= pictures ================= */
  const IC = {
    home: '<path d="M4 11l8-7 8 7v8.5a1.5 1.5 0 0 1-1.5 1.5H15v-6H9v6H5.5A1.5 1.5 0 0 1 4 19.5z"/>', work: '<rect x="3.5" y="7.5" width="17" height="12" rx="3"/><path d="M9 7.5V6a1.5 1.5 0 0 1 1.5-1.5h3A1.5 1.5 0 0 1 15 6v1.5M3.5 12.5h17"/>',
    game: '<rect x="2.8" y="7" width="18.4" height="11" rx="5.5"/><path d="M8 10.5v4M6 12.5h4M15.2 11.4h.1M17.6 13.6h.1"/>', music: '<path d="M9 17.5V6l10-2v11.5"/><circle cx="6.7" cy="17.5" r="2.3"/><circle cx="16.7" cy="15.5" r="2.3"/>',
    moon: '<path d="M20 14.2A8.2 8.2 0 0 1 9.8 4a8.2 8.2 0 1 0 10.2 10.2z"/>', book: '<path d="M12 6.2C10 4.6 7 4.2 4 4.6v13.6c3-.4 6 0 8 1.6 2-1.6 5-2 8-1.6V4.6c-3-.4-6 0-8 1.6zM12 6.2v13.6"/>',
    code: '<path d="M8.5 7.5L4 12l4.5 4.5M15.5 7.5L20 12l-4.5 4.5M13.4 5l-2.8 14"/>', film: '<rect x="3.5" y="5" width="17" height="14" rx="3"/><path d="M10 9.2v5.6l4.8-2.8z"/>', star: '<path d="M12 4l2.4 5 5.6.7-4.1 3.8 1.1 5.5L12 16.2 7 19l1.1-5.5L4 9.7 9.6 9z"/>'};
  const ico = k => { const i = mk('i', 'pn-i pf6-i'); i.innerHTML = '<svg viewBox="0 0 24 24" fill="none" stroke="currentColor" stroke-width="1.7" stroke-linecap="round" stroke-linejoin="round" aria-hidden="true">' + (IC[k] || IC.star) + '</svg>'; return i; };
  function wall(d, id) {   // the wallpaper of a profile as a CSS background
    const b = d && d.mybg, S = window.ydSceneList || [], s = id ? S.find(x => x[0] === id) : S[((d && d.scene) | 0) - 1];
    return b && b.on && /^bg_\d+\.(jpe?g|png|webp|gif|bmp)$/i.test(b.f || '') ? 'center/cover url("/media/' + b.f + '")' : s ? s[3] : '';
  }

  /* ================= the control centre and the menu bar ================= */
  const items = () => state.presets.map(p => ({t: p.name, k: ico(p.ic), on: W().cur === p.id, fn: () => go(p.id)})).concat(fresh().map(t => ({t: L(t.n[0], t.n[1]), k: ico(t.ic), s: L('Новий', 'New'), fn: () => make(t)})));
  function chips(box) {
    box.textContent = ''; const l = items(), on = l.findIndex(i => i.on); if (on > 3) l.splice(3, 0, ...l.splice(on, 1));
    l.slice(0, 4).forEach(i => { const b = mk('button', 'pn-pr' + (i.on ? ' on' : '')); b.type = 'button'; b.append(i.k, mk('span', '', i.t)); b.setAttribute('aria-pressed', String(!!i.on)); b.onclick = () => { if (window.ydPanel) ydPanel.close(); i.fn(); }; box.append(b); });
  }

  /* ================= the settings page ================= */
  const page = document.getElementById('profPage'); let sel = '', sure = 0, files = null;
  const btn = (c, t, fn) => { const b = mk('button', c, t); b.type = 'button'; b.onclick = fn; return b; };
  const sw = (t, s, on, fn) => { const r = mk('div', 'switch-row'), x = mk('div', 'switch-text'), b = mk('button', 'switch' + (on ? ' on' : '')); b.type = 'button'; b.setAttribute('role', 'switch'); b.setAttribute('aria-checked', String(!!on)); b.setAttribute('aria-label', t); b.append(mk('i')); x.append(mk('b', '', t), mk('small', '', s)); b.onclick = fn; r.append(x, b); return r; };
  function tile(o) {
    const c = mk('div', 'pf6-t' + (o.on ? ' on' : '') + (o.neu ? ' neu' : '')), b = btn('pf6-b', null, o.fn), v = mk('span', 'pf6-v'), x = mk('span', 'pf6-n'); v.style.background = o.bg || ''; v.append(ico(o.ic)); x.append(mk('b', '', o.t), mk('small', '', o.s)); b.append(v, x); c.append(b);
    if (o.more) { const m = btn('pf6-m', '•••', o.more); m.setAttribute('aria-label', L('Налаштувати', 'Set up') + ': ' + o.t); m.setAttribute('aria-expanded', String(!!o.open)); c.append(m); } return c;
  }
  function draw() {
    if (!page || !page.closest('.editor-overlay.open')) return; const f = document.activeElement; if (f && page.contains(f) && /^INPUT$/.test(f.tagName) && f.type === 'text') return;
    page.textContent = ''; const c = mk('div', 'layout-card'), g = mk('div', 'pf6-g'), cur = W().cur;
    state.presets.forEach(p => g.append(tile({t: p.name, ic: p.ic, bg: wall(p.desk), on: cur === p.id, open: sel === p.id, s: cur === p.id ? L('Увімкнено', 'On') : p.g ? L('Разом із грою', 'With a game') : p.a && p.a.length ? L('Разом із ', 'With ') + p.a[0].n : L('Натисни, щоб увімкнути', 'Click to switch'), fn: () => go(p.id), more() { sel = sel === p.id ? '' : p.id; sure = 0; draw(); }})));
    fresh().forEach(t => g.append(tile({neu: 1, t: L(t.n[0], t.n[1]), ic: t.ic, bg: wall(null, t.k.sc), s: L(t.d[0], t.d[1]), fn: () => make(t)})));
    if (state.presets.length < MAX) g.append(tile({neu: 1, t: L('Зберегти цей стіл', 'Save this desktop'), ic: 'star', s: L('Як новий профіль', 'As a new profile'), fn() { const was = find(W().cur); if (was && !was.lk) write(was); const p = add({name: L('Профіль', 'Profile')}); if (p) { W().cur = sel = p.id; keepNow(); draw(); } }}));
    c.append(g); const p = find(sel); if (p) c.append(editor(p)); page.append(c);
    const k = mk('div', 'layout-card'), row = mk('div', 'pf6-r'), inp = mk('input'), st = mk('p', 'pf6-st'); inp.type = 'file'; inp.accept = '.yamato'; inp.hidden = true; inp.onchange = () => { if (inp.files[0]) load(inp.files[0]); inp.value = ''; }; files = st;
    k.append(mk('div', 'card-title', L('Стіл в одному файлі', 'The desktop in one file')), mk('p', '', L('Шпалери, стиль, годинник і розкладка віджетів у файлі .yamato: для друга чи для іншого комп’ютера. Нотаток, задач і ключів у ньому немає.', 'The wallpaper, style, clock and widget layout in a .yamato file: for a friend or for another computer. No notes, tasks or keys are in it.')));
    if (onHost) row.append(btn('wide-btn primary', L('Зберегти у файл', 'Save to a file'), () => store(null)));
    row.append(btn('wide-btn', L('Відкрити файл', 'Open a file'), () => inp.click()), inp); k.append(row, st); page.append(k);
  }
  function editor(p0) {
    const id = p0.id, p = new Proxy({}, {get: (_, k) => (find(id) || p0)[k], set(_, k, v) { (find(id) || p0)[k] = v; return true; }});   // always the living object
    const e = mk('div', 'pf6-e'), n = mk('input', 'ex-input'), ics = mk('div', 'pf6-ics'); n.type = 'text'; n.maxLength = 24; n.value = p.name; n.spellcheck = false; n.setAttribute('aria-label', L('Назва', 'Name'));
    n.onchange = () => { const v = n.value.replace(/\s+/g, ' ').trim(); if (v && v !== p.name) { p.name = ''; p.name = uniq(v); keepNow(); } n.blur(); draw(); }; n.onkeydown = ev => { if (ev.key === 'Enter') n.blur(); };
    Object.keys(IC).forEach(k => { const b = btn('pf6-ic' + (p.ic === k ? ' on' : ''), null, () => { p.ic = k; keepNow(); draw(); }); b.setAttribute('aria-label', k); b.setAttribute('aria-pressed', String(p.ic === k)); b.append(ico(k)); ics.append(b); });
    const hd = mk('div', 'pf6-h'); hd.append(n, ics); e.append(hd);
    if (onHost) {
      e.append(sw(L('Вмикати разом із грою', 'Switch on with a game'), L('Коли гру закрито, повернеться попередній профіль', 'When the game is closed the profile before comes back'), p.g, () => { p.g = p.g ? 0 : 1; keepNow(); draw(); }));
      const r = mk('div', 'pf6-a'), q = mk('input', 'ex-input'), out = mk('div', 'pf6-f'); q.type = 'text'; q.placeholder = L('Разом із програмою: почни писати назву', 'With a program: start typing its name'); q.spellcheck = false; q.maxLength = 40; q.setAttribute('aria-label', q.placeholder);
      (p.a || []).forEach(a => { const b = btn('pf6-x', a.n + ' ×', () => { p.a = p.a.filter(x => x !== a); keepNow(); draw(); }); b.setAttribute('aria-label', L('Прибрати ', 'Remove ') + a.n); r.append(b); });
      const look = () => { const s = q.value.trim().toLowerCase(); out.textContent = ''; if (s && window.ydDock) ydDock.list().filter(a => a.n.toLowerCase().includes(s) && !(p.a || []).some(x => x.id === a.id)).slice(0, 6).forEach(a => { const b = btn('pf6-o', null, () => { p.a = (p.a || []).concat({id: a.id, n: a.n.slice(0, 40)}).slice(0, 8); q.blur(); keepNow(); draw(); }); b.append(ydDock.icon(a.id), mk('span', '', a.n)); out.append(b); }); };
      q.oninput = look; if (window.ydDock) ydDock.load(); r.append(q); e.append(r, out);
    }
    e.append(sw(L('Не змінювати', 'Keep as it is'), L('Завжди вмикається таким, яким його збережено. Інакше твої зміни запам’ятовуються самі', 'It always comes back the way it was saved. Otherwise your changes are remembered by themselves'), p.lk, () => { if (W().cur === p.id) write(p); p.lk = p.lk ? 0 : 1; keepNow(); draw(); }));
    const r = mk('div', 'pf6-r'); if (W().cur !== p.id || p.lk) r.append(btn('wide-btn', L('Записати сюди цей стіл', 'Write this desktop here'), () => { write(p); keepNow(); draw(); say(L('Записано в «', 'Written to «') + p.name + '»'); }));
    if (onHost) r.append(btn('wide-btn', L('У файл', 'To a file'), () => store(p)));
    r.append(btn('wide-btn pf6-del', sure ? L('Точно видалити?', 'Really delete?') : L('Видалити', 'Delete'), () => { if (!sure) { sure = 1; return draw(); } sure = 0; sel = ''; const w = W(); state.presets = state.presets.filter(x => x.id !== id); ['cur', 'back', 'hot'].forEach(k => { if (w[k] === id) w[k] = ''; }); keepNow(); draw(); }));
    e.append(r); return e;
  }

  /* ================= the file ================= */
  const tell = (t, bad) => { if (files) { files.textContent = t; files.classList.toggle('err', !!bad); } };
  function store(p) {
    if (p && W().cur === p.id && !p.lk) write(p); const d = p && p.desk ? clone(p.desk) : snap(), b = d.mybg, f = b && b.on && /^bg_\d+\.[a-z0-9]{2,5}$/.test(b.f || '') ? b.f : '', name = p ? p.name : (find(W().cur) || {}).name || 'Yamato';
    if (d.hidden) ['wk1', 'wk2', 'wk3', 'wk4'].forEach(k => { d.hidden[k] = true; });   // own widgets of the Workshop have their own way to be shared
    delete d.brand; if (b && !f) d.mybg = {on: 0}; else if (b) Object.assign(b, {u: '', w: '', wt: '', wf: '', wp: {}, yt: '', fn: ''});   // no name, links or file names of this user
    const o = {v: 1, n: name, ic: p ? p.ic : 'star', look: p ? p.look : curLook(), desk: d}; if (f) o.bg = f.split('.').pop(); tell(L('Обери, куди зберегти…', 'Choose where to save…'));
    fetch('/__setup/save?n=' + encodeURIComponent(name) + (f ? '&f=' + f : ''), {method: 'POST', headers: H, body: JSON.stringify(o)}).then(r => r.ok ? r.json() : Promise.reject()).then(j => tell(j.ok ? L('Збережено: ', 'Saved: ') + j.n : j.err || '', j.err)).catch(() => tell(L('Не вдалося зберегти файл', 'The file could not be saved'), 1));
  }
  async function load(file) {
    const bad = () => tell(L('Це не файл .yamato або він пошкоджений', 'This is not a .yamato file or it is damaged'), 1); tell(L('Відкриваю…', 'Opening…'));
    try {
      const u = new Uint8Array(await file.slice(0, 1200000).arrayBuffer()), a = u.indexOf(10), z = u.indexOf(10, a + 1); if (a !== 7 || z < 0 || new TextDecoder().decode(u.subarray(0, 7)) !== 'YAMATO1') return bad();
      const o = JSON.parse(new TextDecoder().decode(u.subarray(8, z))); if (!o || o.v !== 1 || !o.desk || typeof o.desk !== 'object') return bad(); const d = clean(o.desk); if (!d) return bad();
      if (d.mybg) {   // addresses on the net and things of the other computer do not come along, only the file itself
        const m = d.mybg; m.u = m.w = m.wt = m.wf = m.yt = ''; m.wp = {}; m.pl = 0; m.f = ''; m.on = 0;
        if (o.bg && /^(jpe?g|png|webp|gif|bmp|mp4|m4v|webm|ogv)$/.test(o.bg) && onHost && file.size > z + 1) { const r = await fetch('/__bg/up?ext=' + o.bg, {method: 'POST', headers: H, body: file.slice(z + 1)}); const j = r.ok ? await r.json() : null; if (j && j.f) { m.f = j.f; m.on = 1; state.mybg.lib = Object.assign({}, state.mybg.lib, {[j.f]: String(o.n || 'Yamato').replace(/[\u0000-\u001f<>]/g, '').slice(0, 60)}); } }
      }
      const tmp = clone(state); tmp.presets = [{id: 'x', name: String(o.n || 'Yamato'), look: o.look && typeof o.look === 'object' ? o.look : curLook(), desk: d, ic: o.ic}]; sanitizeExtra(tmp); const q = tmp.presets[0]; if (!q) return bad();
      const p = add({name: q.name, look: q.look, desk: d, ic: q.ic}); if (!p) return tell(''); keepNow(); go(p.id); if (window.ydGrid) setTimeout(() => ydGrid.clear(), 900); draw(); tell(L('Додано профіль «', 'Added the profile «') + p.name + '»');
    } catch (_) { bad(); }
  }

  window.ydDeskSnap = snap; window.applyPresetFull = p => { go(p.id); return 'desk'; };   // the voice and the chat (ai.js, extras.js)
  window.ydProf = {go, items, chips, draw, load, put, snap, cur: () => W().cur, add(name) { const p = find(W().cur); if (p && !p.lk) write(p); const n = add({name}); if (n) W().cur = n.id; return n; }};
  const ov = document.getElementById('editorOverlay'); let was = false; if (ov) new MutationObserver(() => { const o = ov.classList.contains('open'); if (o && !was) { sel = ''; sure = 0; draw(); } was = o; }).observe(ov, {attributes: true, attributeFilter: ['class']});
  const pt = window.aiOnTranslate; window.aiOnTranslate = function () { const r = pt && pt.apply(this, arguments); safe(draw); return r; };
  document.addEventListener('yd-state', () => safe(draw));
})();
