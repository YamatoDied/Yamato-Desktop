/* bar3.js - Yamato 2.0 (2.3): THE TOP BAR, like macOS (state.pn.b). Left: menus. Right: search, keyboard layout, sound (one click: headphones <-> speakers), network, Bluetooth, battery, clock, control centre.
   The data comes from the host (/__tb/snd, /__tb/net, /__battery; the layout through ydDock.live) and is asked only while the bar is on and the desktop is awake. */
(function () {
  'use strict';
  if (!window.ydPanel || !window.ydDock) return;
  const K = ydPanel.kit, {root, P, L, H, A, mk, btn, ico, menu, onHost} = K;
  const get = p => fetch(p, {headers: H, cache: 'no-store'}).then(r => r.ok ? r.json() : Promise.reject());
  const post = (p, o) => fetch(p, {method: 'POST', headers: H, body: o && JSON.stringify(o)}).then(r => r.ok).catch(() => false);
  const win = u => () => post('/__tb/open?u=' + u), say = t => { if (typeof toast === 'function') toast(t); };
  const bar = mk('div', 'pn-bar'), l = mk('div', 'pn-l'), r = mk('div', 'pn-r'); bar.append(l, r); bar.hidden = true; root.append(bar);
  const asleep = () => document.hidden || document.documentElement.classList.contains('yd-paused');
  let on = false, lang = '';

  /* ================= the menus on the left ================= */
  const press = K.press, loc = () => state.uiLang === 'EN' ? 'en-US' : 'uk-UA';
  const MENUS = () => [
    ['yd', 'Yamato', () => [{t: L('Налаштування', 'Settings'), k: 'set', fn: A.set}, {t: L('Гарячі клавіші', 'Hotkeys'), fn: () => A.page('hotkeys')}, {t: L('Про Yamato Desktop', 'About Yamato Desktop'), fn: () => A.page('about')}].concat(onHost ? [null, {t: L('Перезапустити', 'Restart'), fn: () => press('restartBtn')}, {t: L('Вийти', 'Exit'), stay: 1, fn(b) { if (b._sure) return press('quitBtn'); b._sure = 1; b.querySelector('span').textContent = L('Точно вийти?', 'Really exit?'); }}] : [])],
    ['ed', L('Редагування', 'Edit'), () => [{t: L('Редагувати стіл', 'Edit the desktop'), k: 'edit', fn: A.edit}, {t: L('Вирівняти віджети', 'Tidy up the widgets'), fn: () => window.ydTidy && ydTidy()}, null,
      {t: L('Миша на столі', 'Desktop mouse'), on: !(window.ydDesk && ydDesk.opts().lock), fn: () => press('lockBtn')}, {t: L('Виділення віджетів', 'Highlight widgets'), on: state.wx && state.wx.e, fn: () => press('wxEmph')}]],
    ['wp', L('Шпалери', 'Wallpaper'), () => [{t: L('Наступні', 'Next'), k: 'next', stay: 1, fn: () => K.step(1)}, {t: L('Попередні', 'Previous'), k: 'prev', stay: 1, fn: () => K.step(-1)}, {t: L('Випадкові', 'Random'), k: 'rnd', stay: 1, fn: () => K.step(0)}, null, {t: L('Усі шпалери', 'All wallpapers'), k: 'pic', fn: () => A.page('style')}]],
    ['wd', L('Віджети', 'Widgets'), () => [{t: L('Показувати віджети', 'Show the widgets'), on: !(state.wx && state.wx.h), fn: () => press('wxHide')}, {t: L('Додати віджет', 'Add a widget'), k: 'add', fn() { A.edit(); setTimeout(() => press('mvAdd'), 120); }}, null, {t: L('Налаштувати віджети', 'Set up the widgets'), k: 'wid', fn: () => A.page('widgets')}]],
    ['pr', L('Профілі', 'Profiles'), () => {
      const own = (state.presets || []).map(p => ({t: p.name, on: lastPreset() === p.id, fn: () => applyPresetFull(p)})), packs = window.ydPacks ? ydPacks.list.map(p => ({t: L(p.n[0], p.n[1]), fn() { ydPacks.run(p); state.wzPack = p.id; K.keep(); }})) : [];
      return (own.length ? [{t: L('Мої', 'Mine')}].concat(own, null) : []).concat([{t: L('Готові столи', 'Ready desktops')}], packs, null, {t: L('Зберегти цей стіл…', 'Save this desktop…'), fn: () => A.page('presets')});
    }]];
  const lastPreset = () => { try { return localStorage.getItem('yd.lastPreset'); } catch (_) { return ''; } };
  function build() {
    if (lang === state.uiLang) return; lang = state.uiLang; l.textContent = r.textContent = '';
    MENUS().forEach(([k, t, f]) => { const b = mk('button', 'pn-m' + (k === 'yd' ? ' pn-brand' : ''), t); b.type = 'button'; b._open = () => K.show(menu(f(), 'm-' + k), b, 't'); b.onclick = b._open; l.append(b); });
    r.append(IT.find.b, ...(onHost ? [IT.lang.b, IT.dev.b, IT.vol.b, IT.net.b, IT.bt.b, IT.bat.b] : []), clk, IT.cc.b, ...(onHost ? [IT.tray.b, IT.bell.b] : []));
    for (const k in IT) { const n = IT[k].n(); IT[k].b.setAttribute('aria-label', n); IT[k].b.dataset.l = n; }
  }
  bar.addEventListener('pointerdown', e => { if (!e.target.closest('button')) K.close(); });
  /* an open menu follows the mouse to the next title, like macOS */
  l.addEventListener('pointerover', e => { const b = e.target.closest('.pn-m'); if (b && b._open && !K.isOpen(b) && [...l.children].some(x => K.isOpen(x))) b._open(); });

  /* ================= the icons on the right ================= */
  const it = (n, k, fn) => { const b = mk('button', 'pn-m pn-ic'); b.type = 'button'; if (k) b.append(ico(k)); b.onclick = () => fn(b); return {b, n, set(x) { if (b.dataset.k === x) return; b.dataset.k = x; b.textContent = ''; b.append(ico(x)); }}; };
  const IT = {
    find: it(() => L('Пошук', 'Search'), 'find', () => window.ydSpot && ydSpot.open()),
    lang: it(() => L('Розкладка клавіатури', 'Keyboard layout'), '', langs),
    dev: it(() => L('Навушники чи колонки: один клік', 'Headphones or speakers: one click'), 'spk', swap),
    vol: it(() => L('Звук', 'Sound'), 'vol', sound),
    net: it(() => L('Мережа', 'Network'), 'wifi', nets),
    bt: it(() => L('Bluetooth', 'Bluetooth'), 'bt', blue),
    bat: it(() => L('Батарея', 'Battery'), '', blue),
    cc: it(() => L('Центр керування', 'Control centre'), 'cc', b => K.toggle(b)),
    tray: it(() => L('Приховані значки Windows', 'Hidden icons of Windows'), 'tray', win('tray')),
    bell: it(() => L('Сповіщення Windows', 'Windows notifications'), 'bell', win('notif'))
  };
  const clk = mk('button', 'pn-m pn-clk'); clk.type = 'button'; clk.onclick = () => cal(0);

  /* ---------- keyboard layout: a click switches to the next one (more than two: a list) ---------- */
  function langs(b) {
    const j = ydDock.live; if (!j || !j.kl) return; const i = j.kl.findIndex(x => x.id === j.k), set = x => post('/__tb/win?a=lang&h=' + x.id);
    if (j.kl.length < 3) return void (j.kl.length && set(j.kl[(i + 1) % j.kl.length]));
    K.show(menu(j.kl.map(x => ({t: x.t, s: x.n, on: x.id === j.k, fn: () => set(x)})).concat(null, {t: L('Налаштування мови', 'Language settings'), fn: win('lang')}), 'lang'), b, 't');
  }
  const gotLang = j => { const c = (j.kl || []).find(x => x.id === j.k); IT.lang.b.hidden = !j.kl || !j.kl.length; if (c && IT.lang.b.textContent !== c.n) IT.lang.b.textContent = c.n; };
  ydDock.sub.push(gotLang); if (ydDock.live) gotLang(ydDock.live);

  /* ---------- sound ---------- */
  let S = null; const kindOf = d => d.bt || d.f === 3 || d.f === 5 || /head|навуш|buds|airpods|гарнітур/i.test(d.n + ' ' + d.h) ? 'head' : d.f === 9 || d.f === 8 ? 'tv' : 'spk', full = d => d.h ? d.n + ' (' + d.h + ')' : d.n;
  const mem = (k, v) => { try { if (v === undefined) return localStorage.getItem(k) || ''; localStorage.setItem(k, v); } catch (_) {} return ''; };
  function gotSnd(j) {
    if (!j.ok) return; S = j; const d = j.dev.find(x => x.d); IT.vol.set(j.m || !j.v ? 'mute' : 'vol'); if (!d) return;
    IT.dev.set(kindOf(d)); IT.dev.b.hidden = j.dev.length < 2; IT.dev.b.dataset.l = L('Звук: ', 'Sound: ') + full(d);
    const c = mem('yd.snd.now'); if (c !== d.id) { if (c) mem('yd.snd.was', c); mem('yd.snd.now', d.id); }   // the last two devices: one click jumps between them
  }
  const askSnd = apps => get('/__tb/snd' + (apps ? '?apps=1' : '')).then(j => { gotSnd(j); return j; }).catch(() => null);
  function swap() {
    askSnd().then(j => {
      if (!j) return; const d = j.dev.find(x => x.d), o = j.dev.filter(x => !x.d), t = o.find(x => x.id === mem('yd.snd.was') && x.on) || o.find(x => d && kindOf(x) !== kindOf(d) && kindOf(x) !== 'tv') || o[0]; if (!t) return;
      use(t);
    });
  }
  function use(d) { return post('/__tb/snd', {dev: d.id}).then(ok => { say(ok ? (d.on ? L('Звук: ', 'Sound: ') : L('Підключаю: ', 'Connecting: ')) + full(d) : L('Не вдалося перемкнути звук', 'Could not switch the sound')); askSnd(); if (ok && !d.on) setTimeout(askSnd, 6000); return ok; }); }
  const lim = f => { let t = 0, v; return x => { v = x; if (!t) t = setTimeout(() => { t = 0; f(v); }, 70); }; };   // a slider sends at most ~14 values a second
  function row(k, name, v, m, send, node) {
    const s = K.slider(k, name, lim(x => send({v: x, m: 0})), x => send({v: x, m: 0})), q = mk('button', 'pn-mu'); q.type = 'button'; q.setAttribute('aria-label', L('Вимкнути звук: ', 'Mute: ') + name); let mu = m; const first = s.r.firstChild;
    q.append(node || first); if (node) { first.remove(); s.r.prepend(mk('span', 'pn-nm', name)); } q.onclick = e => { e.preventDefault(); mu = mu ? 0 : 1; s.r.classList.toggle('off', !!mu); send({m: mu}); }; s.r.prepend(q); s.r.classList.toggle('off', !!m); s.set(v); return s.r;
  }
  function sound(b) {
    const e = mk('div', 'pn-menu pn-wide'); e.dataset.k = 'snd'; if (!K.show(e, b, 't')) return;
    askSnd(true).then(j => {
      if (!j || !e.isConnected) return; e.append(row('vol', L('Гучність', 'Volume'), j.v, j.m, o => { post('/__tb/snd', o); if (S) { if (o.v != null) S.v = o.v; S.m = o.m; gotSnd(S); } }), mk('div', 'pn-mh', L('Де грає', 'Output')));
      const list = mk('div'); e.append(list); const fill = x => { list.textContent = ''; x.dev.forEach(d => list.append(menu([{t: full(d), k: kindOf(d), on: d.d, s: d.on ? '' : L('Підключити', 'Connect'), stay: 1, fn: () => use(d).then(() => askSnd()).then(y => y && fill(y))}], '').firstChild)); K.again(); }; fill(j);
      const a = j.app.filter(x => x.id !== 'sys' || j.app.length < 2); if (a.length) e.append(mk('div', 'pn-mh', L('Програми', 'Programs')));
      a.forEach(x => { const n = x.n || L('Звуки Windows', 'Windows sounds'), i = mk('span', 'pn-let', n.charAt(0)); e.append(row('vol', n, x.v, x.m, o => post('/__tb/snd', Object.assign({app: x.id}, o)), i)); if (x.id !== 'sys') fetch('/__tb/icon?a=' + x.id, {headers: H}).then(q => q.text()).then(u => { if (/^data:image/.test(u)) { const m = new Image(); m.src = u; m.alt = ''; i.replaceWith(m); } }).catch(() => {}); });
      e.append(mk('hr'), menu([{t: L('Налаштування звуку', 'Sound settings'), fn: win('sound')}], '').firstChild); K.again();
    });
  }
  IT.vol.b.addEventListener('wheel', e => { if (!S) return; e.preventDefault(); S.v = Math.max(0, Math.min(100, S.v + (e.deltaY < 0 ? 4 : -4))); S.m = 0; post('/__tb/snd', {v: S.v, m: 0}); gotSnd(S); say(L('Гучність ', 'Volume ') + S.v + '%'); }, {passive: false});

  /* ---------- network ---------- */
  function gotNet(j) { IT.net.set(j.k === 'lan' ? 'lan' : j.k === 'wifi' ? 'wifi' : 'off'); IT.net.b.dataset.l = j.k === 'none' ? L('Немає інтернету', 'No internet') : j.n || (j.k === 'lan' ? L('Кабель', 'Cable') : 'Wi-Fi'); }
  const askNet = f => get('/__tb/net' + (f ? '?full=1' : '')).then(j => { gotNet(j); return j; }).catch(() => null);
  function nets(b) {
    const e = mk('div', 'pn-menu pn-wide'); e.dataset.k = 'net'; if (!K.show(e, b, 't')) return; e.append(mk('div', 'pn-mh', L('Мережа', 'Network')));
    askNet(true).then(j => {
      if (!j || !e.isConnected) return; const known = j.l.filter(n => n.kn || n.on), m = [];
      if (j.k === 'lan') m.push({t: j.n || L('Кабель', 'Cable'), k: 'lan', on: 1, stay: 1, fn() {}}); else if (j.k === 'wifi' && !known.some(n => n.on)) m.push({t: j.n || 'Wi-Fi', k: 'wifi', on: 1, stay: 1, fn() {}}); else if (j.k === 'none') m.push({t: L('Немає підключення', 'Not connected')});
      known.forEach(n => m.push({t: n.n, k: 'wifi', s: n.q + '%', on: n.on, stay: n.on, fn: () => !n.on && post('/__tb/net?id=' + n.id).then(ok => { say(ok ? L('Підключаю: ', 'Connecting: ') + n.n : L('Не вдалося підключитися', 'Could not connect')); setTimeout(askNet, 5000); })}));
      m.push(null); if (j.card) m.push({t: L('Інші мережі…', 'Other networks…'), fn: win('nets')}); m.push({t: L('Налаштування мережі', 'Network settings'), fn: win('wifi')});
      [...menu(m, '').childNodes].forEach(x => e.append(x)); K.again();
    });
  }

  /* ---------- Bluetooth and batteries ---------- */
  const cell = (p, ac) => { const g = mk('i', 'pn-bat' + (p <= 20 && !ac ? ' low' : '') + (ac ? ' ac' : '')); g.style.setProperty('--v', p + '%'); return g; };
  const askBat = () => get('/__battery').then(j => {
    const p = j.lap && j.lap.p; IT.bat.b.hidden = !j.lap; IT.bt.b.hidden = j.bt === false && !(j.dev || []).length;
    if (j.lap) { const s = p + '|' + j.lap.c; if (IT.bat.b.dataset.s !== s) { IT.bat.b.dataset.s = s; IT.bat.b.textContent = p + '%'; IT.bat.b.append(cell(p, j.lap.c)); } } return j;
  }).catch(() => null);
  function blue(b) {
    const e = mk('div', 'pn-menu pn-wide'); e.dataset.k = 'bt'; if (!K.show(e, b, 't')) return;
    const fill = () => Promise.all([askBat(), askSnd()]).then(([j, s]) => {
      if (!e.isConnected) return; e.textContent = ''; const m = [], line = (n, p, c) => { const d = mk('div', 'pn-ln'); d.append(mk('span', '', n), mk('small', '', p < 0 ? '' : p + '%')); if (p >= 0) d.append(cell(p, c)); return d; };
      const heads = s ? s.dev.filter(d => d.bt) : [];
      if (heads.length) m.push({t: L('Навушники', 'Headphones')}); heads.forEach(d => m.push({t: d.n, k: 'head', on: d.on, s: d.on ? L('Відключити', 'Disconnect') : L('Підключити', 'Connect'), stay: 1, fn: () => (d.on ? post('/__tb/snd', {off: d.id}) : use(d)).then(() => setTimeout(fill, d.on ? 2500 : 5000))}));
      const ds = j ? (j.lap ? [[L('Ноутбук', 'Laptop'), j.lap.p, j.lap.c]] : []).concat((j.dev || []).map(d => [d.n, d.p, 0])) : [];
      if (ds.length) m.push({t: L('Заряд', 'Battery')}, ...ds.map(d => line(d[0], d[1], d[2]))); else if (!heads.length) m.push({t: L('Пристроїв немає', 'No devices')});
      if (window.ydEco && j && j.lap) m.push(null, {t: L('Економний режим', 'Eco mode'), k: 'bolt', on: ydEco.on(), s: ydEco.on() ? '' : L('Увімкнути', 'Switch on'), stay: 1, fn: () => { ydEco.flip(); fill(); }});
      m.push(null, {t: L('Налаштування Bluetooth', 'Bluetooth settings'), k: 'bt', fn: win('bt')}); [...menu(m, '').childNodes].forEach(x => e.append(x)); K.again();
    }); fill();
  }

  /* ---------- clock and calendar ---------- */
  let clkT = 0;
  function tick() {
    clearTimeout(clkT); if (!on) return; const d = new Date(), h12 = !!(state.clk && state.clk.h12);
    const t = d.toLocaleDateString(loc(), {weekday: 'short', day: 'numeric', month: 'short'}).replace(/\.$/, '') + '   ' + d.toLocaleTimeString(loc(), {hour: h12 ? 'numeric' : '2-digit', minute: '2-digit', hour12: h12}); if (clk.textContent !== t) clk.textContent = t;
    clkT = setTimeout(tick, 60000 - Date.now() % 60000 + 200);   // wakes only when the minute changes
  }
  function cal() {
    const e = mk('div', 'pn-menu pn-cal'); e.dataset.k = 'cal'; let o = 0;
    const draw = () => {
      e.textContent = ''; const n = new Date(), f = new Date(n.getFullYear(), n.getMonth() + o, 1), top = mk('div', 'pn-ct'), g = mk('div', 'pn-cg'), days = new Date(f.getFullYear(), f.getMonth() + 1, 0).getDate();
      const t = mk('button', '', f.toLocaleDateString(loc(), {month: 'long', year: 'numeric'}).replace(/\s*р\.$/, '')); t.type = 'button'; t.onclick = () => { o = 0; draw(); };
      top.append(t, btn('pn-ws', 'prev', L('Попередній місяць', 'Previous month'), () => { o--; draw(); }), btn('pn-ws', 'next', L('Наступний місяць', 'Next month'), () => { o++; draw(); }));
      for (let i = 0; i < 7; i++) g.append(mk('small', '', new Date(2024, 0, 1 + i).toLocaleDateString(loc(), {weekday: 'short'}).slice(0, 2)));   // 1 January 2024 was a Monday
      for (let i = (f.getDay() + 6) % 7; i > 0; i--) g.append(mk('span')); for (let i = 1; i <= days; i++) g.append(mk('span', !o && i === n.getDate() ? 'now' : '', i));
      e.append(top, g); if (onHost) e.append(mk('hr'), menu([{t: L('Сповіщення Windows', 'Windows notifications'), k: 'bell', fn: win('notif')}], '').firstChild);
    };
    draw(); K.show(e, clk, 't');
  }

  /* ---------- the data is asked only while somebody can see it ---------- */
  setInterval(() => { if (on && onHost && !asleep()) { askSnd(); } }, 6000);
  setInterval(() => { if (on && onHost && !asleep()) { askNet(); askBat(); } }, 30000);
  ydPanel.add('bar', {
    on() { build(); if (on) return; on = true; bar.hidden = false; tick(); if (onHost) { askSnd(); askNet(); askBat(); } }, off() { on = false; bar.hidden = true; clearTimeout(clkT); },
    sync() { if (on) { build(); tick(); } }
  });
})();
