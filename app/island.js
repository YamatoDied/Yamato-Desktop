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
    days: [['неділя', 'понеділок', 'вівторок', 'середа', 'четвер', 'пʼятниця', 'субота'], ['Sunday', 'Monday', 'Tuesday', 'Wednesday', 'Thursday', 'Friday', 'Saturday']],
    months: [['січня', 'лютого', 'березня', 'квітня', 'травня', 'червня', 'липня', 'серпня', 'вересня', 'жовтня', 'листопада', 'грудня'], ['January', 'February', 'March', 'April', 'May', 'June', 'July', 'August', 'September', 'October', 'November', 'December']]
  };
  const tr = k => T[k][UA ? 0 : 1];
  function texts() { q.placeholder = tr('q'); $('hint').textContent = isl.classList.contains('q') ? tr('hintQ') : tr('hint'); document.documentElement.lang = UA ? 'uk' : 'en'; }
  function readState() {
    api('/__state').then(r => r.ok ? r.json() : null).then(s => {
      if (!s) return;
      const ua = s.uiLang !== 'EN'; if (ua !== UA) { UA = ua; texts(); tick(); renderApps(); if (q.value) search(); }
      document.documentElement.dataset.ys = String([0, 1, 2, 3].includes(s.ys) ? s.ys : 0);
    }).catch(() => {});
  }

  // ---------------- shape ----------------
  let open = false, cur = '';
  function shape(w, h, r) {
    w = Math.round(w); h = Math.round(h);
    isl.style.width = w + 'px'; isl.style.height = h + 'px';
    // where the page sits inside the browser window: the browser keeps a title strip of its own above the page, so the host must know the offset
    const oy = Math.max(0, outerHeight - innerHeight), cx = Math.max(0, (outerWidth - innerWidth) / 2) + innerWidth / 2;
    const key = w + 'x' + h + 'x' + r + 'x' + oy + 'x' + cx; if (key === cur) return; cur = key;
    post('/__island/shape?w=' + w + '&h=' + h + '&r=' + r + '&oy=' + oy + '&cx=' + cx);
  }
  function fit() { if (open) shape(OPEN_W, Math.min(530, panel.offsetHeight), OPEN_R); else shape(PILL.w + (isl.classList.contains('music') ? 40 : 0), PILL.h, PILL.r); }
  function setOpen(v, focus) {
    clearTimeout(openT); clearTimeout(closeT);
    if (v === open) { if (v && focus) q.focus(); return; }
    open = v; isl.classList.toggle('open', v);
    if (!v) { q.value = ''; isl.classList.remove('q'); q.blur(); texts(); }
    else { mdPoll(); if (appsEl.querySelector('.ic.none')) renderApps(); }   // an icon that failed before is asked for again
    fit();
    if (v && focus) setTimeout(() => q.focus(), 30);
  }
  let openT = 0, closeT = 0;
  isl.addEventListener('mouseenter', () => { clearTimeout(closeT); if (!open) openT = setTimeout(() => setOpen(true), 70); });   // just hovering opens it (a very short wait so a mouse passing by does not)
  isl.addEventListener('mouseleave', () => { clearTimeout(openT); if (open && !(q.value && document.activeElement === q)) closeT = setTimeout(() => setOpen(false), 380); });
  window.addEventListener('blur', () => setTimeout(() => { if (!document.hasFocus()) setOpen(false); }, 120));
  new ResizeObserver(() => { if (open) fit(); }).observe(panel);
  addEventListener('resize', () => { cur = ''; fit(); });   // the host changed the window: the offset is sent again

  // ---------------- clock + date ----------------
  const two = n => (n < 10 ? '0' : '') + n;
  function tick() {
    const d = new Date(), hm = two(d.getHours()) + ':' + two(d.getMinutes());
    $('pTime').textContent = hm; $('hTime').textContent = hm;
    $('hDate').textContent = UA ? tr('days')[d.getDay()] + ', ' + d.getDate() + ' ' + tr('months')[d.getMonth()] : tr('days')[d.getDay()] + ', ' + tr('months')[d.getMonth()] + ' ' + d.getDate();
  }
  setInterval(tick, 1000);

  // ---------------- music (the same Windows media session the Media hub reads) ----------------
  const MD = {an: null, ok: false, pos: 0, len: 0, st: 0, at: 0};
  const NOART = 'data:image/svg+xml,' + encodeURIComponent('<svg xmlns="http://www.w3.org/2000/svg" viewBox="0 0 64 64"><defs><linearGradient id="g" x1="0" y1="0" x2="1" y2="1"><stop offset="0" stop-color="#8b5cff"/><stop offset="1" stop-color="#ff7eb6"/></linearGradient></defs><rect width="64" height="64" fill="url(#g)"/><path d="M26 18v20.5a6 6 0 1 0 4 5.6V26l14-3v11.5a6 6 0 1 0 4 5.6V14z" fill="#fff" fill-opacity=".9"/></svg>');
  $('pArt').src = $('npArt').src = NOART;
  function mdPoll() {
    api('/__media').then(r => r.ok ? r.json() : null).then(j => {
      const ok = !!(j && j.ok && j.t);
      const was = isl.classList.contains('music');
      isl.classList.toggle('music', ok); isl.classList.toggle('paused', ok && j.st !== 4);
      if (!ok) { MD.ok = false; if (was) fit(); return; }
      MD.ok = true; MD.st = j.st; MD.len = j.len | 0; MD.pos = j.pos | 0; MD.at = performance.now();
      $('npT').textContent = j.t; $('npA').textContent = j.a || j.al || (j.app || '').replace(/\.exe$/i, '').replace(/^.*!/, '');
      $('npPlay').innerHTML = j.st === 4 ? '<path d="M6 4.5h4v15H6zM14 4.5h4v15h-4z"/>' : '<path d="M7 4.5v15L19.5 12z"/>';
      prog();
      if (j.an !== MD.an) { MD.an = j.an; art(); }
      if (!was) fit();
    }).catch(() => {});
  }
  function prog() { const p = MD.len > 0 ? Math.min(100, (MD.pos + (MD.st === 4 ? (performance.now() - MD.at) / 1000 : 0)) / MD.len * 100) : 0; $('npP').style.width = p + '%'; }
  function art() {
    api('/__mediaart').then(r => r.text()).then(x => {
      x = (x || '').trim(); if (/^data:[^;,]*;base64,/.test(x) && !/^data:image\//.test(x)) x = x.replace(/^data:[^;,]*/, 'data:image/jpeg');
      const ok = /^data:image\//.test(x) && x.length > 200;
      for (const el of [$('pArt'), $('npArt')]) el.src = ok ? x : NOART;
    }).catch(() => {});
  }
  document.querySelectorAll('.np-btns button').forEach(b => b.addEventListener('click', () => { post('/__mediakey?k=' + b.dataset.k); setTimeout(mdPoll, 350); setTimeout(mdPoll, 1200); }));
  setInterval(() => { if (open || MD.ok) mdPoll(); prog(); }, 1000);
  setInterval(() => { if (!open && !MD.ok) mdPoll(); }, 3000);

  // ---------------- programs ----------------
  let APPS = [], BYID = {}, CFG = {pins: [], uses: {}};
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
      if (c && Array.isArray(c.pins)) { CFG.pins = c.pins.filter(x => typeof x === 'string').slice(0, 16); CFG.uses = c.uses && typeof c.uses === 'object' ? c.uses : {}; return; }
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
      const a = BYID[id], b = document.createElement('button'); b.className = 'app'; b.title = a.n;
      const ic = document.createElement('div'); ic.className = 'ic'; const s = document.createElement('span'); s.textContent = a.n;
      b.append(ic, s); appsEl.appendChild(b); icon(id, ic, a.n.charAt(0).toUpperCase());
      b.addEventListener('click', () => run(id));
      b.addEventListener('contextmenu', e => { e.preventDefault(); togglePin(id); });
    }
  }

  // ---------------- search ----------------
  let sel = 0, hits = [];
  function score(a, s) {
    const n = a.n.toLowerCase(); let v = 0;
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
      const ic = document.createElement('div'); ic.className = 'ic'; const b = document.createElement('b'); b.textContent = a.n;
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
  document.addEventListener('keydown', e => { if (e.key === 'Escape') { if (q.value) { q.value = ''; search(); } else setOpen(false); } });
  isl.addEventListener('mousedown', e => { if (open && e.target === panel) q.focus(); });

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
      if (seq >= 0 && j.open !== seq) { window.focus(); setOpen(true, true); }
      seq = j.open;
    }).catch(() => {});
  }, 400);

  // ---------------- start ----------------
  texts(); tick(); readState(); setInterval(readState, 15000);
  loadApps().then(loadCfg).then(renderApps);
  setInterval(() => loadApps().then(renderApps), 300000);
  mdPoll(); bat(); setInterval(bat, 60000);
  fit();
})();
