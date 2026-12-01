// 2.0 The Island: a pill at the top of the screen that opens on hover into music + pinned programs + search.
// The host (YamatoHost.cs, THE ISLAND) clips its window to the shape this page asks for (/__island/shape), so the page and the window move together.
(function () {
  'use strict';
  const $ = id => document.getElementById(id);
  const isl = $('isl'), panel = $('panel'), q = $('q'), appsEl = $('apps'), listEl = $('list');
  const PILL = {w: 210, h: 38, r: 19}, OPEN_W = 620, OPEN_R = 32;
  const api = (p, o) => fetch(p, Object.assign({cache: 'no-store'}, o || {}, {headers: {'X-YD': '1'}}));
  const post = p => api(p, {method: 'POST'}).catch(() => {});

  // ---------------- language + the desktop's widget style ----------------
  let UA = true;
  const T = {
    q: ['Пошук програм…', 'Search apps…'], hint: ['ПКМ по іконці — відкріпити', 'Right-click an icon to unpin'],
    hintQ: ['Enter — відкрити · ☆ — закріпити', 'Enter to open · ☆ to pin'], none: ['Нічого не знайдено', 'Nothing found'],
    noPins: ['Знайди програму в пошуку й натисни ☆, щоб закріпити її тут', 'Find an app in the search and press ☆ to pin it here'],
    bat: ['Батарея', 'Battery'], charging: ['заряджається', 'charging'],
    edT: ['Мої програми', 'My apps'], edS: ['до 16 · перетягуй, щоб змінити порядок', 'up to 16 · drag to reorder'],
    edAdd: ['+ Додати свою програму…', '+ Add your own app…'], edDone: ['Готово', 'Done'],
    edEmpty: ['Поки порожньо. Додай програму кнопкою нижче або знайди в пошуку й натисни ☆.', 'Empty for now. Add an app below, or find one in the search and press ☆.'],
    labels: ['Назви під іконками', 'Names under the icons'],
    where: ['Показувати', 'Show'], whereAll: ['Усюди', 'Everywhere'], whereDesk: ['Лише на столі', 'Desktop only'], drag: ['Перетягни, щоб змінити порядок', 'Drag to change the order'],
    hkToggle: ['Відкрити / закрити острів', 'Open / close the Island'], hkHide: ['Сховати / показати острів', 'Hide / show the Island'],
    hkNone: ['+ гаряча клавіша', '+ hotkey'], hkRec: ['Натисни клавіші…', 'Press the keys…'], hkBad: ['зайнято', 'taken'],
    hkNote: ['Клікни й натисни комбінацію з Ctrl, Alt, Shift або Win. Esc — скасувати, Backspace — прибрати.', 'Click, then press a combo with Ctrl, Alt, Shift or Win. Esc cancels, Backspace removes it.'],
    pinOn: ['Закріплено: острів видно навіть поверх ігор', 'Pinned: the Island stays even over games'], pinOff: ['Закріпити поверх ігор (зараз ховається в іграх)', 'Keep over games (now it hides in games)'],
    hideT: ['Сховати острів. Повернути: значок Yamato в треї або твоя гаряча клавіша', 'Hide the Island. Bring it back: the Yamato tray icon or your hotkey'],
    up: ['Вище', 'Up'], down: ['Нижче', 'Down'], del: ['Прибрати', 'Remove'], own: ['своя', 'own'], full: ['Уже 16 програм — прибери якусь', 'Already 16 apps — remove one first'],
    days: [['неділя', 'понеділок', 'вівторок', 'середа', 'четвер', 'пʼятниця', 'субота'], ['Sunday', 'Monday', 'Tuesday', 'Wednesday', 'Thursday', 'Friday', 'Saturday']],
    months: [['січня', 'лютого', 'березня', 'квітня', 'травня', 'червня', 'липня', 'серпня', 'вересня', 'жовтня', 'листопада', 'грудня'], ['January', 'February', 'March', 'April', 'May', 'June', 'July', 'August', 'September', 'October', 'November', 'December']]
  };
  const tr = k => T[k][UA ? 0 : 1];
  function texts() {
    q.placeholder = tr('q'); $('hint').textContent = isl.classList.contains('q') ? tr('hintQ') : tr('hint'); document.documentElement.lang = UA ? 'uk' : 'en';
    $('edT').textContent = tr('edT'); $('edS').textContent = tr('edS'); $('edAdd').textContent = tr('edAdd'); $('edDone').textContent = tr('edDone');
    $('edLabelsT').textContent = tr('labels');
    $('whereT').textContent = tr('where'); $('whereAll').textContent = tr('whereAll'); $('whereDesk').textContent = tr('whereDesk');
    $('hkToggleT').textContent = tr('hkToggle'); $('hkHideT').textContent = tr('hkHide'); $('hkNote').textContent = tr('hkNote');
    $('hideIsl').title = tr('hideT'); $('pinTop').title = $('pinTop').classList.contains('on') ? tr('pinOn') : tr('pinOff');
    if (!isl.classList.contains('q')) tick();   // the footer shows the time and date (while music hides the big clock); the "right-click to unpin" tip lives in each icon's tooltip
  }
  function labels() { const on = CFG.labels !== false; isl.classList.toggle('nolabels', !on); $('edLabelsSw').classList.toggle('on', on); $('edLabels').setAttribute('aria-checked', String(on)); }
  function readState() {
    api('/__state').then(r => r.ok ? r.json() : null).then(s => {
      if (!s) return;
      const ua = s.uiLang !== 'EN'; if (ua !== UA) { UA = ua; texts(); tick(); renderApps(); if (q.value) search(); }
      document.documentElement.dataset.ys = String([0, 1, 2, 3, 4].includes(s.ys) ? s.ys : 0);
    }).catch(() => {});
  }
  // 2.0: the desktop's accent colour (sent by the wallpaper page): the Island's bars, buttons and tints follow the desktop
  let thK = '';
  function readTheme() {
    api('/__island/theme').then(r => r.ok ? r.json() : null).then(t => {
      if (!t) return; const k = JSON.stringify(t); if (k === thK) return; thK = k;
      const a = typeof t.a === 'string' && /^(#[0-9a-fA-F]{3,8}|rgba?\([0-9., %]+\))$/.test(t.a) ? t.a : '';
      if (a) document.documentElement.style.setProperty('--desk-a', a); else document.documentElement.style.removeProperty('--desk-a');
      // 2.0 stage 2: the two glow colours of the widgets (wg2.js) and the wallpaper's own background colour, so the Island wears the same look
      [['g', '--desk-g'], ['h', '--desk-h'], ['b', '--desk-b']].forEach(([k, v]) => {
        const c = typeof t[k] === 'string' && /^#[0-9a-fA-F]{6}$/.test(t[k]) ? t[k] : '';
        if (c) document.documentElement.style.setProperty(v, c); else document.documentElement.style.removeProperty(v);
      });
      document.documentElement.dataset.wg = /^[0-3]$/.test(t.m || '') ? t.m : '0';
      if (t.ys && /^[0-4]$/.test(t.ys)) document.documentElement.dataset.ys = t.ys;   // the style changes at once, not after the next state read
      // 2.0 stage 5: a running timer of the desktop ("r" + end ms, "p" + seconds left while paused): the pill counts down instead of the clock
      const tm = typeof t.t === 'string' ? /^([rp])(\d{1,15})$/.exec(t.t) : null;
      TMR = tm ? {run: tm[1] === 'r', v: +tm[2]} : null; tick();
    }).catch(() => {});
  }
  setInterval(readTheme, 2500);

  // ---------------- shape ----------------
  // How it moves: the PAGE switches its layout at once (nothing is animated in size here), and the HOST reveals / hides it by animating the window's
  // shape over pixels that are already drawn. So no frame ever shows a half-drawn page (that was the "rough" opening and the light edge).
  let open = false, cur = '', swapT = 0;
  const CLOSE_MS = 150;   // must match the host's closing time
  function post2(w, h, r) {
    // where the page sits inside the browser window: the browser keeps a title strip of its own above the page, so the host must know the offset
    const oy = Math.max(0, outerHeight - innerHeight), cx = Math.max(0, (outerWidth - innerWidth) / 2) + innerWidth / 2;
    const key = w + 'x' + h + 'x' + r + 'x' + oy + 'x' + cx; if (key === cur) return; cur = key;
    post('/__island/shape?w=' + w + '&h=' + h + '&r=' + r + '&oy=' + oy + '&cx=' + cx);
  }
  function size(w, h) { isl.style.width = Math.round(w) + 'px'; isl.style.height = Math.round(h) + 'px'; }
  const pillW = () => PILL.w + (isl.classList.contains('music') ? 40 : 0);
  const panelH = () => Math.min(innerHeight - 16, panel.offsetHeight);
  function fit() {
    if (swapT) return;   // closing: the layout changes when the shape has shrunk
    if (open) { size(OPEN_W, panelH()); post2(OPEN_W, panelH(), OPEN_R); } else { size(pillW(), PILL.h); post2(pillW(), PILL.h, PILL.r); }
  }
  function setOpen(v, focus) {
    clearTimeout(openT); clearTimeout(closeT);
    if (v === open) { if (v && focus) q.focus(); return; }
    open = v;
    if (v) {
      if (swapT) { clearTimeout(swapT); swapT = 0; }
      isl.classList.add('open'); size(OPEN_W, panelH());
      mdPoll(); if (appsEl.querySelector('.ic.none')) renderApps();   // an icon that failed before is asked for again
      requestAnimationFrame(() => requestAnimationFrame(() => { if (open) post2(OPEN_W, panelH(), OPEN_R); }));   // drawn first, revealed next
      if (focus) { typing(true); setTimeout(() => { window.focus(); q.focus(); }, 60); }   // opened by the user's hotkey: straight into the search
    } else {
      isl.classList.add('closing'); post2(pillW(), PILL.h, PILL.r); typing(false);
      swapT = setTimeout(() => {
        swapT = 0; isl.classList.remove('open', 'closing', 'q'); q.value = ''; q.blur(); texts(); edit(false);
        size(pillW(), PILL.h);
      }, CLOSE_MS);
    }
  }
  let openT = 0, closeT = 0;
  isl.addEventListener('mouseenter', () => { clearTimeout(closeT); if (!open) openT = setTimeout(() => setOpen(true), 40); });   // just hovering opens it (a tiny wait so a mouse passing by does not)
  isl.addEventListener('mouseleave', () => { clearTimeout(openT); if (open && !picking && !isl.classList.contains('edit') && !document.querySelector('.dragging') && !(q.value && document.activeElement === q)) closeT = setTimeout(() => setOpen(false), 160); });
  window.addEventListener('blur', () => setTimeout(() => { if (!document.hasFocus() && !picking) setOpen(false); }, 120));
  new ResizeObserver(() => { if (open) fit(); }).observe(panel);
  addEventListener('resize', () => { cur = ''; fit(); });   // the host changed the window: the offset is sent again

  // ---------------- clock + date ----------------
  const two = n => (n < 10 ? '0' : '') + n;
  function dateText() { const d = new Date(); return UA ? tr('days')[d.getDay()] + ', ' + d.getDate() + ' ' + tr('months')[d.getMonth()] : tr('days')[d.getDay()] + ', ' + tr('months')[d.getMonth()] + ' ' + d.getDate(); }
  let TMR = null;
  function tmrText() {
    if (!TMR) return '';
    const s = TMR.run ? Math.max(0, Math.ceil((TMR.v - Date.now()) / 1000)) : TMR.v;
    if (TMR.run && s <= 0) { TMR = null; return ''; }
    const h = Math.floor(s / 3600), m = Math.floor(s / 60) % 60, x = s % 60;
    return (h ? h + ':' + two(m) : m) + ':' + two(x);
  }
  function tick() {
    const d = new Date(), hm = two(d.getHours()) + ':' + two(d.getMinutes()), tt = tmrText();
    $('pTime').textContent = tt || hm; $('hTime').textContent = hm;
    const pl = $('pill'); pl.classList.toggle('tmr', !!tt); pl.classList.toggle('tmr-p', !!tt && TMR && !TMR.run);
    $('hDate').textContent = dateText();
    if (!isl.classList.contains('q')) $('hint').textContent = '';   // the clock is always at the top of the panel now
  }
  setInterval(tick, 1000);

  // ---------------- music (the same Windows media session the Media hub reads) ----------------
  // the position: many players (browsers, Spotify) report it only now and then, so it is counted on locally and only a real jump is taken
  const MD = {an: null, ok: false, pos0: 0, at: 0, np: -1, len: 0, st: 0, t: '', hold: 0, cover: false, app: ''};
  const NOART = 'data:image/svg+xml,' + encodeURIComponent('<svg xmlns="http://www.w3.org/2000/svg" viewBox="0 0 64 64"><defs><linearGradient id="g" x1="0" y1="0" x2="1" y2="1"><stop offset="0" stop-color="#8b5cff"/><stop offset="1" stop-color="#ff7eb6"/></linearGradient></defs><rect width="64" height="64" fill="url(#g)"/><path d="M26 18v20.5a6 6 0 1 0 4 5.6V26l14-3v11.5a6 6 0 1 0 4 5.6V14z" fill="#fff" fill-opacity=".9"/></svg>');
  $('pArt').src = $('npArt').src = NOART;
  const curPos = () => Math.max(0, Math.min(MD.len || 1e9, MD.pos0 + (MD.st === 4 ? (performance.now() - MD.at) / 1000 : 0)));
  const fmt = s => { s = Math.max(0, Math.round(s)); const h = Math.floor(s / 3600), m = Math.floor(s / 60) % 60, x = s % 60; return (h ? h + ':' + two(m) : m) + ':' + two(x); };
  // the program that plays (chrome.exe, Spotify.exe ...) -> its icon from the list of programs
  const SRC = {chrome: /^google chrome$/i, msedge: /^microsoft edge$/i, firefox: /firefox/i, opera: /^opera/i, brave: /brave/i, spotify: /^spotify$/i, telegram: /^telegram/i, discord: /^discord$/i, vlc: /vlc/i, 'yandex': /yandex/i};
  function srcApp(app) {
    const k = (app || '').replace(/\.exe$/i, '').replace(/^.*!/, '').toLowerCase(); if (!k) return null;
    const re = SRC[k] || SRC[Object.keys(SRC).find(x => k.includes(x))];
    return APPS.find(a => re ? re.test(a.n) : a.n.toLowerCase().includes(k)) || null;
  }
  function srcIcon() {
    const a = srcApp(MD.app), s = $('npSrc'), big = $('npArt');
    const put = src => { s.src = src; s.classList.toggle('on', MD.cover); if (!MD.cover) { big.src = src; big.classList.add('appicon'); } };
    s.classList.remove('on'); if (!MD.cover) { big.classList.remove('appicon'); big.src = NOART; }
    if (!a) return;
    if (ICON[a.id]) put(ICON[a.id]);
    else api('/__apps/icon?id=' + a.id).then(r => r.text()).then(x => { if (/^data:image\/png;base64,/.test(x)) { ICON[a.id] = x; put(x); } }).catch(() => {});
  }
  function mdPoll() {
    api('/__media').then(r => r.ok ? r.json() : null).then(j => {
      const ok = !!(j && j.ok && j.t);
      const was = isl.classList.contains('music');
      isl.classList.toggle('music', ok); isl.classList.toggle('paused', ok && j.st !== 4);
      if (!ok) {
        if (was && performance.now() - MD.lastOk < 4000) return;   // a player switching tracks reports "nothing" for a moment: the music stays on screen
        MD.ok = false; if (was) { fit(); tick(); } return;
      }
      MD.lastOk = performance.now();
      const now = performance.now(), np = j.pos | 0, changed = j.t !== MD.t || j.st !== MD.st || (j.len | 0) !== MD.len;
      MD.ok = true; MD.t = j.t; MD.len = j.len | 0;
      if (now > MD.hold) {
        const est = curPos(), stale = !changed && j.st === 4 && np === MD.np;
        if (changed || j.st !== 4 || (!stale && Math.abs(np + .5 - est) > 3)) { MD.pos0 = np + (j.st === 4 ? .5 : 0); MD.at = now; }
      }
      MD.np = np; MD.st = j.st;
      $('npT').textContent = j.t; $('npA').textContent = j.a || j.al || (j.app || '').replace(/\.exe$/i, '').replace(/^.*!/, '');
      $('npPlay').innerHTML = j.st === 4 ? '<path d="M6 4.5h4v15H6zM14 4.5h4v15h-4z"/>' : '<path d="M7 4.5v15L19.5 12z"/>';
      if (j.app !== MD.app) { MD.app = j.app; srcIcon(); }
      prog();
      if (j.an !== MD.an) { MD.an = j.an; art(); }
      if (!was) { fit(); tick(); }
    }).catch(() => {});
  }
  function prog() {
    const p = MD.len > 0 ? curPos() / MD.len * 100 : 0;
    $('npP').style.width = p + '%'; $('npK').style.left = p + '%';
    $('npC').textContent = fmt(curPos()); $('npL').textContent = MD.len > 0 ? fmt(MD.len) : '';
  }
  function art() {
    api('/__mediaart').then(r => r.text()).then(x => {
      x = (x || '').trim(); if (/^data:[^;,]*;base64,/.test(x) && !/^data:image\//.test(x)) x = x.replace(/^data:[^;,]*/, 'data:image/jpeg');
      const ok = /^data:image\//.test(x) && x.length > 200;
      MD.cover = ok; $('npArt').classList.remove('appicon');
      for (const el of [$('pArt'), $('npArt')]) el.src = ok ? x : NOART;
      srcIcon();   // no cover: the app's own icon takes its place; with a cover it is a small badge in the corner
    }).catch(() => {});
  }
  function seekTo(s) {
    if (!(MD.len > 0)) return;
    s = Math.max(0, Math.min(MD.len - 1, s)); MD.pos0 = s; MD.at = performance.now(); MD.hold = MD.at + 2500; prog();
    post('/__mediacmd?c=seek&v=' + Math.round(s));
  }
  document.querySelectorAll('.np-btns button[data-k]').forEach(b => b.addEventListener('click', () => { post('/__mediakey?k=' + b.dataset.k); setTimeout(mdPoll, 350); setTimeout(mdPoll, 1200); }));
  document.querySelectorAll('.np-btns button[data-s]').forEach(b => b.addEventListener('click', () => seekTo(curPos() + (+b.dataset.s))));
  $('npBar').addEventListener('click', e => { const r = $('npBar').getBoundingClientRect(); seekTo((e.clientX - r.left) / r.width * MD.len); });
  setInterval(() => { if (open || MD.ok) mdPoll(); }, 1000);
  setInterval(() => { if (open && MD.ok) prog(); }, 250);
  setInterval(() => { if (!open && !MD.ok) mdPoll(); }, 3000);

  // ---------------- programs ----------------
  let APPS = [], BYID = {}, CFG = {pins: [], uses: {}, names: {}};
  const nm = a => (CFG.names[a.id] || a.n);   // the user's own name for an app (editor), else the shortcut's name
  const ICON = {};
  const DEFAULT_PINS = [/^file explorer$|^провідник$/i, /^google chrome$|^microsoft edge$|^firefox$|^opera/i, /^telegram/i, /^discord$/i, /^spotify$/i, /^steam$/i, /^obs studio$/i, /^settings$/i];
  function saveCfg() { api('/__island/cfg', {method: 'POST', body: JSON.stringify(CFG)}).catch(() => {}); }
  function loadApps(force) {
    return api('/__apps/list' + (force ? '?force=1' : '')).then(r => r.ok ? r.json() : []).then(l => {
      APPS = Array.isArray(l) ? l : []; BYID = {}; for (const a of APPS) BYID[a.id] = a;
    }).catch(() => {});
  }
  function loadCfg() {
    return api('/__island/cfg').then(r => r.ok ? r.json() : null).then(c => {
      if (c && Array.isArray(c.pins)) {
        CFG.pins = c.pins.filter(x => typeof x === 'string').slice(0, 16); CFG.uses = c.uses && typeof c.uses === 'object' ? c.uses : {};
        CFG.names = {}; if (c.names && typeof c.names === 'object') for (const k in c.names) if (typeof c.names[k] === 'string') CFG.names[k] = c.names[k].slice(0, 40);
        CFG.labels = c.labels !== false; labels();
        CFG.hk = {}; if (c.hk && typeof c.hk === 'object') for (const k in c.hk) { const h = c.hk[k]; if (h && (h.m | 0) > 0 && (h.vk | 0) > 0 && /^(toggle|hide)$/.test(k)) CFG.hk[k] = {m: h.m | 0, vk: h.vk | 0, l: label(h.m | 0, h.vk | 0)}; }
        return;
      }
      CFG.pins = [];   // first start: a few programs most people have
      for (const re of DEFAULT_PINS) { const a = APPS.find(x => re.test(x.n) && !CFG.pins.includes(x.id)); if (a) CFG.pins.push(a.id); }
      saveCfg();
    }).catch(() => {});
  }
  function icon(id, holder, letter) {
    const put = src => { holder.classList.remove('none'); holder.textContent = ''; const im = new Image(); im.src = src; im.alt = ''; holder.appendChild(im); };
    holder.classList.add('none'); holder.textContent = letter;
    if (ICON[id]) { put(ICON[id]); return; }
    let c = null; try { c = localStorage.getItem('ic:' + id); } catch (e) {}
    if (c) { ICON[id] = c; put(c); return; }
    api('/__apps/icon?id=' + id).then(r => r.text()).then(x => {
      if (!/^data:image\/png;base64,/.test(x)) return;
      ICON[id] = x; try { localStorage.setItem('ic:' + id, x); } catch (e) {}
      if (holder.isConnected) put(x);
    }).catch(() => {});
  }
  function run(id) {
    CFG.uses[id] = (CFG.uses[id] || 0) + 1; saveCfg();
    post('/__apps/run?id=' + id);
    setOpen(false);
  }
  function togglePin(id) {
    const i = CFG.pins.indexOf(id);
    if (i >= 0) CFG.pins.splice(i, 1); else if (CFG.pins.length < 16) CFG.pins.push(id);
    saveCfg(); renderApps(); if (q.value) search();
  }
  function renderApps() {
    appsEl.textContent = '';
    const pins = CFG.pins.filter(id => BYID[id]);
    if (!pins.length) { const e = document.createElement('div'); e.className = 'empty'; e.textContent = tr('noPins'); appsEl.appendChild(e); return; }
    for (const id of pins) {
      const a = BYID[id], b = document.createElement('button'); b.className = 'app'; b.dataset.id = id; b.title = nm(a) + '\n' + tr('hint');
      const ic = document.createElement('div'); ic.className = 'ic'; const s = document.createElement('span'); s.textContent = nm(a);
      b.append(ic, s); appsEl.appendChild(b); icon(id, ic, nm(a).charAt(0).toUpperCase());
      b.addEventListener('click', () => { if (performance.now() - dragJustEnded > 300) run(id); });   // the end of a drag is not a click
      b.addEventListener('contextmenu', e => { e.preventDefault(); togglePin(id); });
    }
    sortable(appsEl, '.app', null, 'xy');   // drag an icon to change the order
  }

  // ---------------- search ----------------
  let sel = 0, hits = [];
  function score(a, s) {
    const n = (nm(a) + (CFG.names[a.id] ? ' ' + a.n : '')).toLowerCase(); let v = 0;   // a renamed app is found by both names
    if (n.startsWith(s)) v = 30; else if (n.split(/[\s\-_.()]+/).some(w => w.startsWith(s))) v = 20; else if (n.includes(s)) v = 10; else return 0;
    return v + Math.min(15, (CFG.uses[a.id] || 0)) + (CFG.pins.includes(a.id) ? 3 : 0) - n.length / 100;
  }
  function search() {
    const s = q.value.trim().toLowerCase();
    isl.classList.toggle('q', !!s); texts();
    if (!s) { listEl.textContent = ''; fit(); return; }
    hits = APPS.map(a => [a, score(a, s)]).filter(x => x[1] > 0).sort((x, y) => y[1] - x[1]).slice(0, 7).map(x => x[0]);
    sel = 0; listEl.textContent = '';
    if (!hits.length) { const e = document.createElement('div'); e.className = 'none-found'; e.textContent = tr('none'); listEl.appendChild(e); }
    hits.forEach((a, i) => {
      const row = document.createElement('div'); row.className = 'row' + (i === 0 ? ' sel' : ''); row.setAttribute('role', 'button');
      const ic = document.createElement('div'); ic.className = 'ic'; const b = document.createElement('b'); b.textContent = nm(a);
      const pin = document.createElement('button'); pin.className = 'pin' + (CFG.pins.includes(a.id) ? ' on' : '');
      pin.innerHTML = CFG.pins.includes(a.id) ? '<svg viewBox="0 0 24 24"><path d="M12 3l2.7 5.6 6.1.9-4.4 4.3 1 6.1L12 17l-5.4 2.9 1-6.1-4.4-4.3 6.1-.9z"/></svg>' : '<svg viewBox="0 0 24 24"><path d="M12 3l2.7 5.6 6.1.9-4.4 4.3 1 6.1L12 17l-5.4 2.9 1-6.1-4.4-4.3 6.1-.9zm0 4.5l-1.4 2.9-3.2.5 2.3 2.2-.5 3.2 2.8-1.5 2.8 1.5-.5-3.2 2.3-2.2-3.2-.5z"/></svg>';
      pin.addEventListener('click', e => { e.stopPropagation(); togglePin(a.id); });
      row.append(ic, b, pin); listEl.appendChild(row); icon(a.id, ic, a.n.charAt(0).toUpperCase());
      row.addEventListener('click', () => run(a.id));
      row.addEventListener('mousemove', () => { if (sel !== i) { sel = i; mark(); } });
    });
    fit();
  }
  function mark() { [...listEl.children].forEach((r, i) => r.classList.toggle('sel', i === sel)); }
  q.addEventListener('input', search);
  q.addEventListener('keydown', e => {
    if (e.key === 'ArrowDown' && hits.length) { sel = (sel + 1) % hits.length; mark(); e.preventDefault(); }
    else if (e.key === 'ArrowUp' && hits.length) { sel = (sel - 1 + hits.length) % hits.length; mark(); e.preventDefault(); }
    else if (e.key === 'Enter' && hits[sel]) run(hits[sel].id);
  });
  document.addEventListener('keydown', e => { if (e.key === 'Escape') { if (isl.classList.contains('edit')) edit(false); else if (q.value) { q.value = ''; search(); } else setOpen(false); } });
  isl.addEventListener('mousedown', e => { if (open && e.target === panel) q.focus(); });

  // ---------------- the editor (gear): order, own names, remove, add a program of your own ----------------
  let picking = false;   // a Windows file dialog is open: the Island must not close meanwhile
  const SVG = {
    up: '<svg viewBox="0 0 24 24"><path d="M12 7l6 6-1.4 1.4L12 9.8l-4.6 4.6L6 13z"/></svg>',
    down: '<svg viewBox="0 0 24 24"><path d="M12 17l-6-6 1.4-1.4 4.6 4.6 4.6-4.6L18 11z"/></svg>',
    del: '<svg viewBox="0 0 24 24"><path d="M6.4 5L12 10.6 17.6 5 19 6.4 13.4 12l5.6 5.6-1.4 1.4-5.6-5.6L6.4 19 5 17.6l5.6-5.6L5 6.4z"/></svg>',
    grip: '<svg viewBox="0 0 24 24"><circle cx="9" cy="6" r="1.6"/><circle cx="15" cy="6" r="1.6"/><circle cx="9" cy="12" r="1.6"/><circle cx="15" cy="12" r="1.6"/><circle cx="9" cy="18" r="1.6"/><circle cx="15" cy="18" r="1.6"/></svg>'
  };
  function edit(v) {
    isl.classList.toggle('edit', v);
    if (v) { isl.classList.remove('q'); q.value = ''; renderEd(); }
    else { renderApps(); }
    if (open) fit();
  }
  function renderEd() {
    const L = $('edList'); L.textContent = '';
    const pins = CFG.pins.filter(id => BYID[id]);
    if (!pins.length) { const e = document.createElement('div'); e.className = 'empty'; e.style.cssText = 'color:var(--ink-3);font-size:13px;padding:8px'; e.textContent = tr('edEmpty'); L.appendChild(e); }
    pins.forEach((id, i) => {
      const a = BYID[id], row = document.createElement('div'); row.className = 'ed-row';
      const ic = document.createElement('div'); ic.className = 'ic';
      const inp = document.createElement('input'); inp.value = nm(a); inp.maxLength = 40; inp.spellcheck = false; inp.placeholder = a.n;
      inp.addEventListener('change', () => { const v = inp.value.trim(); if (!v || v === a.n) delete CFG.names[id]; else CFG.names[id] = v; inp.value = nm(a); saveCfg(); });
      inp.addEventListener('keydown', e => { if (e.key === 'Enter') inp.blur(); });
      const mk = (k, dis, fn) => { const b = document.createElement('button'); b.innerHTML = SVG[k]; b.title = tr(k); b.className = k; b.disabled = dis; b.addEventListener('click', fn); return b; };
      row.dataset.id = id;
      const grip = document.createElement('span'); grip.className = 'grip'; grip.title = tr('drag'); grip.innerHTML = SVG.grip;
      row.append(grip, ic, inp);
      row.append(mk('del', false, () => {
        CFG.pins.splice(CFG.pins.indexOf(id), 1); delete CFG.names[id]; saveCfg();
        if (a.k === 'custom') post('/__apps/remove?id=' + id).then(() => loadApps());   // an app the user added himself goes away completely
        renderEd();
      }));
      L.appendChild(row); icon(id, ic, nm(a).charAt(0).toUpperCase());
    });
    sortable(L, '.ed-row', '.grip', 'y');
    if (open) fit();
  }
  /* DRAG TO REORDER (the editor list by its grip, the row of icons by the icon itself). Pointer events, not HTML drag and drop:
     the item follows the mouse, the others slide out of the way, the new order is saved on release. A drag never counts as a click. */
  let dragJustEnded = 0;
  function sortable(box, itemSel, handleSel, axis) {
    if (box._sortable) return; box._sortable = 1;   // the list is rebuilt often; one listener on the box is enough
    box.addEventListener('pointerdown', e => {
      if (e.button !== 0) return;
      const item = e.target.closest(itemSel); if (!item || !box.contains(item)) return;
      if (handleSel && !e.target.closest(handleSel)) return;
      const sx = e.clientX, sy = e.clientY, pid = e.pointerId; let on = false;
      const items = () => [...box.querySelectorAll(itemSel)];
      const move = ev => {
        const dx = ev.clientX - sx, dy = ev.clientY - sy;
        if (!on) { if (Math.hypot(dx, dy) < 6) return; on = true; item.classList.add('dragging'); box.classList.add('sorting'); try { box.setPointerCapture(pid); } catch (_) {} }
        item.style.transform = axis === 'y' ? 'translateY(' + dy + 'px)' : 'translate(' + dx + 'px,' + dy + 'px)';
        const r0 = item.getBoundingClientRect(), cx = r0.left + r0.width / 2, cy = r0.top + r0.height / 2;
        for (const o of items()) {
          if (o === item) continue;
          const r = o.getBoundingClientRect();
          const past = axis === 'y' ? (cy > r.top + r.height / 2 && item.compareDocumentPosition(o) & 4) || (cy < r.top + r.height / 2 && item.compareDocumentPosition(o) & 2)
                                    : cx > r.left && cx < r.right && cy > r.top && cy < r.bottom;
          if (!past) continue;
          const before = item.compareDocumentPosition(o) & 2;   // o is before the item -> put the item before o, else after
          const was = item.getBoundingClientRect();
          box.insertBefore(item, before ? o : o.nextSibling);
          const now = item.getBoundingClientRect();
          // keep the item under the mouse after it jumped in the DOM
          const ox = axis === 'y' ? 0 : now.left - was.left, oy = now.top - was.top;
          item._ox = (item._ox || 0) + ox; item._oy = (item._oy || 0) + oy;
          break;
        }
        if (item._ox || item._oy) item.style.transform = axis === 'y' ? 'translateY(' + (dy - (item._oy || 0)) + 'px)' : 'translate(' + (dx - (item._ox || 0)) + 'px,' + (dy - (item._oy || 0)) + 'px)';
      };
      const up = () => {
        removeEventListener('pointermove', move); removeEventListener('pointerup', up); removeEventListener('pointercancel', up);
        if (!on) return;
        dragJustEnded = performance.now();
        item.classList.remove('dragging'); box.classList.remove('sorting'); item.style.transform = ''; item._ox = item._oy = 0;
        const order = items().map(x => x.dataset.id).filter(Boolean);
        CFG.pins = order.concat(CFG.pins.filter(id => !order.includes(id))); saveCfg();
        if (box === appsEl) renderApps(); else renderEd();
      };
      addEventListener('pointermove', move); addEventListener('pointerup', up); addEventListener('pointercancel', up);
    });
  }
  $('gear').addEventListener('click', () => edit(true));
  $('edLabels').addEventListener('click', () => { CFG.labels = CFG.labels === false; saveCfg(); labels(); });
  $('edDone').addEventListener('click', () => edit(false));
  $('edAdd').addEventListener('click', () => {
    if (CFG.pins.length >= 16) { $('edS').textContent = tr('full'); return; }
    picking = true;
    api('/__apps/add', {method: 'POST'}).then(r => r.json()).then(j => {
      if (!j || !j.id) return;
      return loadApps(true).then(() => { if (BYID[j.id] && !CFG.pins.includes(j.id)) { CFG.pins.push(j.id); saveCfg(); } renderEd(); });
    }).catch(() => {}).then(() => { picking = false; window.focus(); });
  });

  // ---------------- the keyboard: the Island takes it ONLY while you type in it ----------------
  // The window is "no-activate" (a click on music, an app or a button leaves the keyboard with the game). A click into a text field or a hotkey field
  // asks the host for the keyboard; leaving the field, closing the Island or switching away gives it back.
  let typingOn = false;
  function typing(on) {
    if (on === typingOn) return; typingOn = on;
    post('/__island/typing?on=' + (on ? 1 : 0));
  }
  const editable = el => !!el && (el.tagName === 'INPUT' || el.tagName === 'TEXTAREA' || (el.classList && el.classList.contains('hk')));
  document.addEventListener('mousedown', e => {
    const el = e.target.closest ? e.target.closest('input,textarea,.hk') : null;
    if (!editable(el)) return;
    typing(true);
    if (el.tagName === 'INPUT' || el.tagName === 'TEXTAREA') setTimeout(() => { window.focus(); el.focus(); }, 60);   // the window became active a moment later
  }, true);
  document.addEventListener('focusout', () => setTimeout(() => { if (!editable(document.activeElement) && !rec) typing(false); }, 80));
  window.addEventListener('blur', () => typing(false));

  // ---------------- keep over games / hide (host switches) ----------------
  function mode(q) {
    api('/__island/mode' + (q ? '?' + q : ''), q ? {method: 'POST'} : undefined).then(r => r.json()).then(j => {
      $('pinTop').classList.toggle('on', !!j.top); $('whereDesk').classList.toggle('on', !!j.desk); $('whereAll').classList.toggle('on', !j.desk); texts();
    }).catch(() => {});
  }
  $('whereAll').addEventListener('click', () => mode('desk=0'));
  $('whereDesk').addEventListener('click', () => mode('desk=1'));
  $('pinTop').addEventListener('click', () => mode('top=' + ($('pinTop').classList.contains('on') ? 0 : 1)));
  $('hideIsl').addEventListener('click', () => { setOpen(false); setTimeout(() => mode('hide=1'), CLOSE_MS + 40); });

  // ---------------- the user's hotkeys: open / close, hide / show, and one per pinned app ----------------
  // CFG.hk = {action: {m: mods (Alt 1, Ctrl 2, Shift 4, Win 8), vk, l: label}}, action = toggle | hide | run:<id>. The host registers them (island-hk.txt).
  let rec = null, HKBAD = new Set();
  const KEYV = {Space: 32, ArrowLeft: 37, ArrowUp: 38, ArrowRight: 39, ArrowDown: 40, Home: 36, End: 35, PageUp: 33, PageDown: 34, Insert: 45, Backquote: 192, Minus: 189, Equal: 187, BracketLeft: 219, BracketRight: 221, Backslash: 220, Semicolon: 186, Quote: 222, Comma: 188, Period: 190, Slash: 191, Tab: 9, Enter: 13};
  const KEYN = {32: 'Space', 37: '←', 38: '↑', 39: '→', 40: '↓', 36: 'Home', 35: 'End', 33: 'PgUp', 34: 'PgDn', 45: 'Ins', 192: '`', 189: '-', 187: '=', 219: '[', 221: ']', 220: '\\', 186: ';', 222: "'", 188: ',', 190: '.', 191: '/', 9: 'Tab', 13: 'Enter'};
  function vkOf(code) {
    let m;
    if ((m = /^Key([A-Z])$/.exec(code))) return m[1].charCodeAt(0);
    if ((m = /^Digit(\d)$/.exec(code))) return 48 + +m[1];
    if ((m = /^Numpad(\d)$/.exec(code))) return 96 + +m[1];
    if ((m = /^F(\d{1,2})$/.exec(code)) && +m[1] >= 1 && +m[1] <= 24) return 111 + +m[1];
    return KEYV[code] || 0;
  }
  function keyName(vk) { return vk >= 65 && vk <= 90 || vk >= 48 && vk <= 57 ? String.fromCharCode(vk) : vk >= 96 && vk <= 105 ? 'Num' + (vk - 96) : vk >= 112 && vk <= 135 ? 'F' + (vk - 111) : KEYN[vk] || '?'; }
  function label(m, vk) { return (m & 2 ? 'Ctrl+' : '') + (m & 1 ? 'Alt+' : '') + (m & 4 ? 'Shift+' : '') + (m & 8 ? 'Win+' : '') + keyName(vk); }
  function hkShow(btn) {
    const a = btn.dataset.hk, h = CFG.hk && CFG.hk[a];
    btn.classList.toggle('set', !!h); btn.classList.toggle('rec', rec && rec.btn === btn); btn.classList.toggle('bad', !!h && HKBAD.has(a));
    const r = rec && rec.btn === btn;
    if (btn.classList.contains('mini') && !h && !r) { btn.innerHTML = KBD; btn.title = tr('hkNone').replace('+ ', ''); return; }   // in the list of apps: just a small keyboard until a hotkey is set
    btn.textContent = r ? tr('hkRec') : h ? h.l + (HKBAD.has(a) ? ' · ' + tr('hkBad') : '') : tr('hkNone');
    btn.title = h && HKBAD.has(a) ? tr('hkBad') : '';
  }
  const KBD = '<svg viewBox="0 0 24 24"><path d="M4 6h16a2 2 0 0 1 2 2v8a2 2 0 0 1-2 2H4a2 2 0 0 1-2-2V8a2 2 0 0 1 2-2zm0 2v8h16V8zm1.5 1.5h2v2h-2zm3.5 0h2v2H9zm3.5 0h2v2h-2zm3.5 0h2v2h-2zm-9 3.5h9v1.5H7.5z"/></svg>';
  const hkAll = () => document.querySelectorAll('.hk').forEach(hkShow);
  function hkSend() {
    const lines = Object.keys(CFG.hk || {}).filter(a => a === 'toggle' || a === 'hide').map(a => CFG.hk[a].m + ' ' + CFG.hk[a].vk + ' ' + a);
    api('/__island/hk', {method: 'POST', body: lines.join('\n')}).then(r => r.json()).then(res => { HKBAD = new Set((res || []).filter(x => !x.ok).map(x => x.a)); hkAll(); }).catch(() => {});
  }
  function hkBtn(action) { const b = document.createElement('button'); b.className = 'hk'; b.dataset.hk = action; hkShow(b); return b; }
  document.addEventListener('click', e => {
    const b = e.target.closest && e.target.closest('.hk'); if (!b) return;
    e.stopPropagation(); rec = rec && rec.btn === b ? null : {btn: b}; window.focus(); hkAll();
  }, true);
  document.addEventListener('keydown', e => {
    if (!rec) return;
    e.preventDefault(); e.stopPropagation();
    const a = rec.btn.dataset.hk;
    if (e.key === 'Escape') { rec = null; hkAll(); return; }
    if (e.key === 'Backspace' || e.key === 'Delete') { if (CFG.hk) delete CFG.hk[a]; rec = null; saveCfg(); hkSend(); hkAll(); return; }
    if (/^(Control|Alt|Shift|Meta|OS)/.test(e.key)) return;   // still holding the modifiers
    const m = (e.altKey ? 1 : 0) | (e.ctrlKey ? 2 : 0) | (e.shiftKey ? 4 : 0) | (e.metaKey ? 8 : 0), vk = vkOf(e.code);
    if (!m || !vk) return;   // a combo needs Ctrl / Alt / Shift / Win and a normal key
    CFG.hk = CFG.hk || {};
    for (const k in CFG.hk) if (CFG.hk[k].m === m && CFG.hk[k].vk === vk) delete CFG.hk[k];   // one combo, one action
    CFG.hk[a] = {m, vk, l: label(m, vk)}; rec = null; saveCfg(); hkSend(); hkAll();
  }, true);

  // ---------------- battery ----------------
  function bat() {
    api('/__battery').then(r => r.ok ? r.json() : null).then(j => {
      const l = j && j.lap; $('bat').textContent = l && typeof l.p === 'number' ? tr('bat') + ' ' + l.p + '%' + (l.c ? ' · ' + tr('charging') : '') : '';
    }).catch(() => {});
  }

  // ---------------- Ctrl+Alt+Space from the host ----------------
  let seq = -1;
  setInterval(() => {
    api('/__island/poll').then(r => r.json()).then(j => {
      if (seq >= 0 && j.open !== seq) { if (open && !isl.classList.contains('edit')) setOpen(false); else { window.focus(); setOpen(true, true); } }   // the user's hotkey: open / close
      seq = j.open;
    }).catch(() => {});
  }, 400);

  // ---------------- start ----------------
  texts(); tick(); readState(); readTheme(); setInterval(readState, 15000);
  loadApps().then(loadCfg).then(() => {
    renderApps(); if (MD.ok) srcIcon();
    hkSend();   // also clears program hotkeys from an older version (only open / close and hide / show remain)
  });
  mode();
  setInterval(() => loadApps().then(renderApps), 300000);
  mdPoll(); bat(); setInterval(bat, 60000);
  fit();
})();
