/* spot3.js - Yamato 2.0 (2.3): SEARCH, like Spotlight. Programs, open windows, files, sums, wallpapers, profiles, settings pages and commands. ydSpot.open() (the magnifier in the top bar). Alt+Space opens the window of the host (class SearchBox): this page lies behind the programs. */
(function () {
  'use strict';
  if (!window.ydPanel || !window.ydDock) return;
  const K = ydPanel.kit, {root, L, A, mk, ico} = K, box = mk('div', 'pn-spot'), q = mk('input'), out = mk('div', 'pn-so'), head = mk('label', 'pn-sh');
  q.type = 'text'; q.maxLength = 80; q.autocomplete = 'off'; q.spellcheck = false; head.append(ico('find'), q); box.append(head, out); box.dataset.k = 'spot'; box.setAttribute('role', 'dialog'); out.setAttribute('role', 'listbox');
  const pivot = mk('button', 'pn-sp'); pivot.type = 'button'; pivot.tabIndex = -1; pivot.setAttribute('aria-hidden', 'true'); root.append(pivot);   // the search stands in the middle of the screen, not at a button
  let sel = 0, rows = [];

  /* + - * / ^ % ( ) with decimal points or commas; no eval. null = not a sum */
  function sum(s) {
    s = s.replace(/\s+/g, '').replace(/,/g, '.').replace(/[×х]/g, '*').replace(/÷|:/g, '/').replace(/−/g, '-').replace(/=$/, ''); if (!/^[\d.+\-*/^%()]+$/.test(s) || !/\d[+\-*/^%]/.test(s)) return null;
    let i = 0; const bad = () => { throw 0; };
    const atom = () => {
      let v; if (s[i] === '-') { i++; return -pow(); } if (s[i] === '+') { i++; return pow(); }
      if (s[i] === '(') { i++; v = add(); if (s[i++] !== ')') bad(); } else { const m = /^(\d+\.?\d*|\.\d+)/.exec(s.slice(i)); if (!m) bad(); i += m[0].length; v = +m[0]; }
      while (s[i] === '%' && !/[\d.(]/.test(s[i + 1] || '')) { i++; v /= 100; } return v;
    };
    const pow = () => { const v = atom(); if (s[i] === '^') { i++; return Math.pow(v, pow()); } return v; };
    const mul = () => { let v = pow(); while (/[*/%]/.test(s[i] || '')) { const o = s[i++], b = pow(); v = o === '*' ? v * b : o === '/' ? v / b : v % b; } return v; };
    const add = () => { let v = mul(); while (/[+-]/.test(s[i] || '')) { const o = s[i++], j = i; let b = mul(); if (/^[\d.]+%$/.test(s.slice(j, i))) b *= v; v = o === '+' ? v + b : v - b; } return v; };   // 200 + 10% = 220, like on a phone
    try { const v = add(); return i === s.length && Number.isFinite(v) ? +v.toPrecision(12) : null; } catch (_) { return null; }
  }
  /* the latin letters typed with the Ukrainian layout on and the other way round: "штдсщкв" finds Discord */
  const EN = "qwertyuiop[]asdfghjkl;'zxcvbnm,.", UA = 'йцукенгшщзхїфівапролджєячсмитьбю', flip = s => [...s].map(c => { const a = EN.indexOf(c), b = UA.indexOf(c); return a >= 0 ? UA[a] : b >= 0 ? EN[b] : c; }).join('');
  const score = (t, s) => { t = t.toLowerCase(); const i = t.indexOf(s); return i < 0 ? 0 : i === 0 ? 3 : /[\s\-_.(«"]/.test(t[i - 1]) ? 2 : 1; };

  /* files by name come from the host a moment later (the index of Windows) */
  let files = [], asked = 0, ft = 0;
  function ask() {
    const s = q.value.trim(), me = ++asked; clearTimeout(ft); files = files.filter(f => s.length > 1 && f.n.toLowerCase().includes(s.toLowerCase())); if (s.length < 2 || sum(s) !== null) return;
    ft = setTimeout(() => fetch('/__tb/files?q=' + encodeURIComponent(s), {headers: {'X-YD': '1'}, cache: 'no-store'}).then(r => r.ok ? r.json() : []).then(l => { if (me !== asked || !box.isConnected) return; const was = sel && rows[sel] && rows[sel].t; files = l; find(); const i = rows.findIndex(x => x.t === was); if (i > 0) mark(i); }).catch(() => {}), 160);
  }
  const pics = {}, fico = id => { const i = mk('img'); i.alt = ''; (pics[id] = pics[id] || fetch('/__tb/ficon?id=' + id, {headers: {'X-YD': '1'}}).then(r => r.ok ? r.text() : '').catch(() => '')).then(u => { if (u) i.src = u; }); return i; };
  function all() {
    const o = [], add = (g, t, k, fn) => o.push({g, t, k, fn}), g = {w: L('Вікно', 'Window'), a: L('Програма', 'Program'), c: L('Дія', 'Action'), p: L('Профіль', 'Profile'), s: L('Налаштування', 'Settings'), b: L('Шпалери', 'Wallpaper')};
    ((ydDock.live && ydDock.live.w) || []).forEach(w => add(g.w, w.t, 'win', () => ydDock.act('show', w.h)));
    ydDock.list().forEach(a => add(g.a, a.n, () => ydDock.icon(a.id), () => ydDock.run(a.id)));
    [[L('Редагувати стіл', 'Edit the desktop'), 'edit', A.edit], [L('Випадкові шпалери', 'Random wallpaper'), 'rnd', () => K.step(0)], [L('Наступні шпалери', 'Next wallpaper'), 'next', () => K.step(1)], [L('Показати або сховати віджети', 'Show or hide the widgets'), 'wid', () => K.press('wxHide')], [L('Відкрити налаштування', 'Open the settings'), 'set', A.set]].forEach(x => add(g.c, x[0], x[1], x[2]));
    if (window.ydProf) ydProf.items().forEach(i => add(g.p, i.t, () => i.k, i.fn));
    document.querySelectorAll('.editor-tabs .editor-tab[data-tab]').forEach(b => { if (b.textContent.trim()) add(g.s, b.textContent.trim(), 'set', () => A.page(b.dataset.tab)); });
    if (window.ydScOrder && window.ydSceneList) ydScOrder().forEach(i => { const n = ydSceneList[i][1].split('|'); add(g.b, n[state.uiLang === 'EN' ? 1 : 0] || n[0], 'pic', () => { if ((state.scene | 0) - 1 !== i) ydScSet(i); }); });
    return o;
  }
  function find() {
    const s = q.value.trim().toLowerCase(), f = flip(s), list = all(); let r = [];
    if (!s) r = list.filter(x => x.k === 'win' || ['rnd', 'edit', 'set', 'wid'].includes(x.k) && x.g === L('Дія', 'Action')).slice(0, 8);
    else {
      r = list.map((x, i) => ({x, i, n: Math.max(score(x.t, s) * 2, s.length > 1 ? score(x.t, f) : 0)})).filter(e => e.n).sort((a, b) => b.n - a.n || a.i - b.i).slice(0, 8).map(e => e.x);
      if (files.length) r = r.slice(0, Math.max(8 - files.length, 5)).concat(files.map(f => ({g: L('Файл', 'File'), d: f.d, t: f.n, k: () => fico(f.id), fn: () => fetch('/__tb/file?id=' + f.id, {method: 'POST', headers: {'X-YD': '1'}})}))).slice(0, 8);
      const v = sum(q.value); if (v !== null) { const t = String(v).replace('.', state.uiLang === 'EN' ? '.' : ','); r.unshift({g: L('Скопіювати', 'Copy'), t: '= ' + t, k: 'calc', fn: () => { if (typeof copyText === 'function') copyText(t); if (typeof toast === 'function') toast(L('Скопійовано: ', 'Copied: ') + t); }}); }
    }
    rows = r; sel = 0; out.textContent = '';
    r.forEach((x, i) => { const b = mk('button', 'pn-sr'); b.type = 'button'; b.setAttribute('role', 'option'); b.append(typeof x.k === 'function' ? x.k() : ico(x.k), mk('span', '', x.t), mk('small', '', x.g)); if (x.d) { b.title = x.d; b.children[1].append(mk('i', '', x.d)); } b.onclick = () => go(i); b.onpointerenter = () => mark(i); out.append(b); });
    if (s && !r.length) out.append(mk('p', '', L('Нічого не знайдено', 'Nothing found'))); mark(0);
  }
  function mark(i) { sel = i; [...out.children].forEach((b, k) => { b.classList.toggle('on', k === i); if (b.type) b.setAttribute('aria-selected', String(k === i)); }); }
  function go(i) { const x = rows[i]; if (!x) return; K.close(); x.fn(); }
  q.oninput = () => { ask(); find(); };
  q.addEventListener('keydown', e => {
    if (e.key === 'ArrowDown' || e.key === 'ArrowUp') { e.preventDefault(); if (rows.length) mark((sel + (e.key === 'ArrowDown' ? 1 : rows.length - 1)) % rows.length); } else if (e.key === 'Enter') { e.preventDefault(); go(sel); }
  });
  window.ydSpot = {
    sum,
    open() { q.value = ''; files = []; asked++; clearTimeout(ft); q.placeholder = L('Програми, вікна, файли, шпалери, 12 × 8…', 'Programs, windows, files, wallpapers, 12 × 8…'); q.setAttribute('aria-label', L('Пошук', 'Search')); find(); if (!K.show(box, pivot, 't')) return; q.focus({preventScroll: true}); ydDock.load().then(() => { if (box.isConnected) find(); }); }
  };
})();
