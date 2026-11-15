/* ===========================================================================================================================================
   wk.js - Release 1.4 part 28: the WORKSHOP engine (own widgets). The editor is wkui.js.
   - state.wk = {v, lib: [{id, name, kind: 'blocks'|'code', ok: [granted permissions], need?, spec | code}], slots: {wk1..wk4: library id}}.
     A library holds up to 60 widgets; 4 of them can stand on the desktop (the slots wk1..wk4 are normal widgets of the program: they move, resize, hide like the others).
   - DATA: one bus of named channels (time.*, sys.*, bat.*, media.*, net.online, mouse.speed, display.brightness, page.uptime, rand.dice, web.<id> of the widget itself).
     A source is polled only while some visible widget listens to it.
   - PERMISSIONS: sys (the computer: CPU, RAM, battery, mouse speed, brightness), media (what plays), net (the internet), ctl (it may CHANGE things: buttons / sliders / actions).
     A widget needs only what it uses; it works with what the user has granted (item.ok). Imported and AI-made widgets start with nothing granted.
   - TWO KINDS: 'blocks' = a JSON recipe drawn by this file (text / big number / bar / graph / picture / button / slider / countdown), every string goes in as TEXT;
     'code' = the user's own HTML + CSS + JS in an iframe with sandbox="allow-scripts" and a CSP: no access to the page, the host, the files or the cookies; it talks only through
     postMessage and the same permissions. This is the line that keeps a widget from somebody else from doing more than a widget made by hand.
   =========================================================================================================================================== */
(function () {
  'use strict';
  if (typeof state === 'undefined') return;
  const $ = id => document.getElementById(id), UA = () => state.uiLang !== 'EN', L = (u, e) => UA() ? u : e;
  const H = {'X-YD': '1'}, SLOTS = ['wk1', 'wk2', 'wk3', 'wk4'], PERMS = ['sys', 'media', 'net', 'ctl'];
  const PERM_NAME = {sys: ['комп\'ютер: процесор, пам\'ять, батарея, миша, яскравість', 'the computer: CPU, memory, battery, mouse, brightness'], media: ['що зараз грає', 'what is playing'], net: ['інтернет', 'the internet'], ctl: ['змінювати речі: кнопки, повзунки, дії', 'change things: buttons, sliders, actions']};

  /* ---------------- the catalogue of channels: id, permission, [UA, EN], default format ---------------- */
  const CH = [
    ['time.hm', '', ['Час (години:хвилини)', 'Time (hh:mm)']], ['time.hms', '', ['Час із секундами', 'Time with seconds']], ['time.h', '', ['Година', 'Hour']], ['time.m', '', ['Хвилина', 'Minute']], ['time.s', '', ['Секунда', 'Second']],
    ['time.date', '', ['Дата', 'Date']], ['time.dow', '', ['День тижня', 'Weekday']], ['time.day', '', ['Число місяця', 'Day of month']], ['time.month', '', ['Місяць (число)', 'Month (number)']], ['time.year', '', ['Рік', 'Year']],
    ['time.week', '', ['Номер тижня', 'Week number']], ['time.dayPct', '', ['Скільки дня минуло, %', 'Day elapsed, %'], 'pct'], ['time.yearPct', '', ['Скільки року минуло, %', 'Year elapsed, %'], 'pct'],
    ['page.uptime', '', ['Скільки працюють шпалери', 'How long the wallpaper runs'], 'dur'],
    ['sys.cpu', 'sys', ['Процесор, %', 'CPU, %'], 'pct'], ['sys.gpu', 'sys', ['Відеокарта, %', 'GPU, %'], 'pct'], ['sys.ram', 'sys', ['Пам\'ять, %', 'Memory, %'], 'pct'], ['sys.ramUsed', 'sys', ['Пам\'ять зайнято, ГБ', 'Memory used, GB'], 'gb'],
    ['sys.ramTotal', 'sys', ['Пам\'ять всього, ГБ', 'Memory total, GB'], 'gb'], ['sys.disk', 'sys', ['Диск, %', 'Disk, %'], 'pct'], ['sys.diskUsed', 'sys', ['Диск зайнято, ГБ', 'Disk used, GB'], 'gb'], ['sys.diskTotal', 'sys', ['Диск всього, ГБ', 'Disk total, GB'], 'gb'],
    ['sys.down', 'sys', ['Мережа: завантаження', 'Network: download'], 'rate'], ['sys.up', 'sys', ['Мережа: віддача', 'Network: upload'], 'rate'], ['sys.cpuName', 'sys', ['Назва процесора', 'CPU name']], ['sys.gpuName', 'sys', ['Назва відеокарти', 'GPU name']],
    ['bat.pct', 'sys', ['Батарея ноутбука, %', 'Laptop battery, %'], 'pct'], ['bat.charging', 'sys', ['Батарея заряджається', 'Battery is charging'], 'bool'],
    ['mouse.speed', 'sys', ['Швидкість миші (1-20)', 'Mouse speed (1-20)']], ['display.brightness', 'sys', ['Яскравість екрана, %', 'Screen brightness, %'], 'pct'],
    ['media.title', 'media', ['Що грає: назва', 'Playing: title']], ['media.artist', 'media', ['Що грає: виконавець', 'Playing: artist']], ['media.app', 'media', ['Що грає: програма', 'Playing: app']], ['media.playing', 'media', ['Щось грає', 'Something plays'], 'bool'],
    ['media.pos', 'media', ['Позиція треку', 'Track position'], 'dur'], ['media.len', 'media', ['Довжина треку', 'Track length'], 'dur'], ['media.progress', 'media', ['Прогрес треку, %', 'Track progress, %'], 'pct'], ['media.vol', 'media', ['Гучність програми, %', 'Player volume, %'], 'pct'], ['media.muted', 'media', ['Звук програми вимкнено', 'Player is muted'], 'bool'], ['media.cover', 'media', ['Обкладинка (для блоку «картинка»)', 'Cover (for the picture block)']],
    ['net.online', '', ['Є інтернет', 'Online'], 'bool'], ['rand.dice', '', ['Кубик (1-6)', 'Dice (1-6)']]
  ].map(a => ({id: a[0], perm: a[1], name: a[2], fmt: a[3] || ''}));
  const CHM = {}; CH.forEach(c => { CHM[c.id] = c; });
  const WEB_RE = /^web\.[a-z0-9_]{1,16}$/;
  const chInfo = id => CHM[id] || (WEB_RE.test(id) ? {id, perm: 'net', name: [id, id], fmt: ''} : null);
  const FMTS = ['', '0', '1', '2', 'pct', 'rate', 'dur', 'gb', 'upper', 'lower', 'bool', 'k'];

  /* ---------------- the actions (what a button / slider / code may DO). All need the permission ctl ---------------- */
  const hostOn = () => typeof HOST !== 'undefined' && !!HOST;
  const hs = {mouse: '', display: ''};   // part 35: WHY a host control does not answer: 'old' (the host is an old build: 404), 'unsupported' (this screen / PC cannot do it), 'fail'
  const hsOf = (res, g) => { hs[g] = res && res.ok ? 'ok' : res && res.status === 404 ? 'old' : res && res.err === 'unsupported' ? 'unsupported' : 'fail'; return res; };
  const hsText = c => { const g = c === 'display.brightness' ? 'display' : 'mouse'; return hs[g] === 'old' ? L('потрібна нова збірка (Build.bat)', 'needs a new build (Build.bat)') : hs[g] === 'unsupported' ? L('цей екран не вміє', 'this screen cannot') : hs[g] === 'fail' ? L('не вдалося', 'failed') : '—'; };
  const hPost = (p, body) => hostOn() ? fetch(p, {method: 'POST', headers: Object.assign({'Content-Type': 'application/json'}, H), body: body ? JSON.stringify(body) : undefined}).then(r => r.ok ? r.json().catch(() => ({ok: true})) : {ok: false, status: r.status}).catch(() => ({ok: false})) : Promise.resolve({ok: false});
  /* the player helpers: the same things the standard player widget does (widgets2.js), so both always agree */
  const mdOk = () => typeof MD !== 'undefined' && typeof mwCmd === 'function';
  let volT = 0;
  function wkSeek(sec) { if (!mdOk()) return; sec = Math.max(0, Math.round(sec) || 0); if (MD.len > 0) sec = Math.min(MD.len, sec); const n = performance.now(); MD.pos0 = sec; MD.at = n; MD.seekHold = n + 2500; mwCmd('seek', sec); if (typeof mdBurst === 'function') mdBurst(); }
  function wkVol(v, final) { if (!mdOk()) return; v = Math.max(0, Math.min(100, Math.round(v) || 0)); MD.vol = MD.vv = v; MD.mute = 0; MD.volHold = performance.now() + 2500; if (final) { clearTimeout(volT); volT = 0; mwCmd('vol', v); } else if (!volT) volT = setTimeout(() => { volT = 0; mwCmd('vol', MD.vv); }, 110); }
  function wkMute() { if (!mdOk()) return; MD.mute = MD.mute ? 0 : 1; MD.volHold = performance.now() + 2500; mwCmd('mute', MD.mute); }
  const mdPos = () => { if (typeof MD === 'undefined' || !MD.ok) return 0; const p = Math.max(0, (+MD.pos0 || 0) + (MD.st === 4 && MD.at ? (performance.now() - MD.at) / 1000 : 0)); return MD.len > 0 ? Math.min(MD.len, p) : p; };
  const ACT = {
    'media.playpause': {name: ['Плей / пауза', 'Play / pause'], fn: () => { if (typeof mwKey === 'function') mwKey('play'); }},
    'media.next': {name: ['Наступний трек', 'Next track'], fn: () => { if (typeof mwKey === 'function') mwKey('next'); }},
    'media.prev': {name: ['Попередній трек', 'Previous track'], fn: () => { if (typeof mwKey === 'function') mwKey('prev'); }},
    'media.rew10': {name: ['Назад на 10 с', 'Back 10 s'], fn: () => { if (typeof mwStep === 'function') mwStep(-10); }},
    'media.fwd10': {name: ['Вперед на 10 с', 'Forward 10 s'], fn: () => { if (typeof mwStep === 'function') mwStep(10); }},
    'media.vol': {name: ['Гучність програми (0-100)', 'Player volume (0-100)'], arg: [0, 100], fn: a => wkVol(a, true)},
    'media.mute': {name: ['Звук програми: вимк / увімк', 'Player mute / unmute'], fn: () => wkMute()},
    'media.fav': {name: ['Додати трек у плейлист (серце)', 'Add the track to the playlist (heart)'], fn: () => { if (typeof mwToggleFav === 'function') mwToggleFav(); }},
    'vol.up': {name: ['Гучніше', 'Volume up'], fn: () => hPost('/__mediakey?k=volup')},
    'vol.down': {name: ['Тихіше', 'Volume down'], fn: () => hPost('/__mediakey?k=voldown')},
    'vol.mute': {name: ['Вимкнути звук', 'Mute'], fn: () => hPost('/__mediakey?k=mute')},
    'mouse.set': {name: ['Швидкість миші (1-20)', 'Mouse speed (1-20)'], arg: [1, 20], fn: a => hPost('/__sys/mouse', {v: Math.max(1, Math.min(20, Math.round(a) || 10))}).then(res => { hsOf(res, 'mouse'); poll('mouse', true); return res; })},
    'display.set': {name: ['Яскравість екрана (0-100)', 'Screen brightness (0-100)'], arg: [0, 100], fn: a => hPost('/__sys/brightness', {v: Math.max(0, Math.min(100, Math.round(a) || 0))}).then(res => { hsOf(res, 'display'); poll('display', true); return res; })},
    'snow.toggle': {name: ['Сніг: увімк / вимк', 'Snow on / off'], fn: () => { if (!state.snow) return; state.snow.on = state.snow.on ? 0 : 1; if (typeof save === 'function') save(); if (window.ydSnowApply) ydSnowApply(); }},
    'wx.hide': {name: ['Сховати / показати віджети', 'Hide / show the widgets'], fn: () => { const b = $('wxHide'); if (b) b.click(); }},
    'wx.emph': {name: ['Виділити віджети від фону', 'Highlight the widgets'], fn: () => { const b = $('wxEmph'); if (b) b.click(); }},
    'rand.roll': {name: ['Кинути кубик', 'Roll the dice'], fn: () => setV('rand.dice', 1 + Math.floor(Math.random() * 6))}
  };

  /* ---------------- the bus ---------------- */
  const vals = {}, subs = new Map(), users = {}, stops = {};
  function setV(ch, v) { if (v === undefined) v = null; if (vals[ch] === v) return; vals[ch] = v; const s = subs.get(ch); if (s) s.forEach(fn => { try { fn(v, ch); } catch (_) {} }); }
  const groupOf = ch => ch.startsWith('time.') || ch.startsWith('page.') ? 'time' : ch.startsWith('sys.') ? 'sys' : ch.startsWith('bat.') ? 'bat' : ch.startsWith('media.') ? 'media' : ch === 'mouse.speed' ? 'mouse' : ch === 'display.brightness' ? 'display' : ch === 'net.online' ? 'net' : ch.startsWith('rand.') ? 'rand' : '';
  function sub(ch, fn) {   // returns the function that stops listening
    let s = subs.get(ch); if (!s) subs.set(ch, s = new Set()); s.add(fn);
    const g = groupOf(ch); if (g) { users[g] = (users[g] || 0) + 1; if (users[g] === 1) start(g); }
    if (ch in vals) { try { fn(vals[ch], ch); } catch (_) {} }
    let done = false;
    return () => { if (done) return; done = true; s.delete(fn); if (g && --users[g] === 0) stop(g); };
  }
  const get = ch => vals[ch] === undefined ? null : vals[ch];
  function start(g) { const f = SRC[g]; if (f && f.start) { stops[g] = f.start(); } }
  function stop(g) { const s = stops[g]; if (typeof s === 'function') s(); delete stops[g]; }
  function poll(g, force) { const f = SRC[g]; if (f && f.poll && (users[g] || force)) f.poll(); }

  const p2 = n => String(n).padStart(2, '0'), T0 = Date.now();
  const SRC = {
    time: {start() {
      const tick = () => {
        const d = new Date(), y = d.getFullYear(), loc = UA() ? 'uk-UA' : 'en-GB';
        setV('time.h', d.getHours()); setV('time.m', d.getMinutes()); setV('time.s', d.getSeconds()); setV('time.hm', p2(d.getHours()) + ':' + p2(d.getMinutes())); setV('time.hms', p2(d.getHours()) + ':' + p2(d.getMinutes()) + ':' + p2(d.getSeconds()));
        setV('time.date', p2(d.getDate()) + '.' + p2(d.getMonth() + 1) + '.' + y); setV('time.dow', d.toLocaleDateString(loc, {weekday: 'long'})); setV('time.day', d.getDate()); setV('time.month', d.getMonth() + 1); setV('time.year', y);
        const j1 = new Date(y, 0, 1), dayOfYear = Math.floor((d - j1) / 864e5), dl = Date.UTC(y, d.getMonth(), d.getDate()), wk = Math.ceil(((dl - Date.UTC(y, 0, 1)) / 864e5 + new Date(Date.UTC(y, 0, 1)).getUTCDay() + 1) / 7);
        setV('time.week', wk); setV('time.dayPct', Math.round((d.getHours() * 3600 + d.getMinutes() * 60 + d.getSeconds()) / 864) / 1); setV('time.yearPct', Math.round(dayOfYear / (((y % 4 === 0 && y % 100 !== 0) || y % 400 === 0) ? 366 : 365) * 1000) / 10);
        setV('page.uptime', Math.floor((Date.now() - T0) / 1000));
      };
      tick(); const t = setInterval(() => { if (!document.hidden) tick(); }, 1000); return () => clearInterval(t);
    }},
    sys: {start() { this.poll(); const t = setInterval(() => this.poll(), 2000); if (hostOn()) fetch('/__hwinfo', {headers: H, cache: 'no-store'}).then(r => r.ok ? r.json() : null).then(j => { if (j) { setV('sys.cpuName', typeof j.cpu === 'string' ? j.cpu.slice(0, 80) : null); setV('sys.gpuName', typeof j.gpu === 'string' ? j.gpu.slice(0, 80) : null); } }).catch(() => {}); return () => clearInterval(t); },
      poll() {
        if (!hostOn() || document.hidden || (window.ydPf && ydPf.sysSkip && ydPf.sysSkip())) return;
        fetch('/__sysinfo', {headers: H, cache: 'no-store'}).then(r => r.ok ? r.json() : null).then(j => {
          if (!j) return; const n = v => Number.isFinite(v) ? v : null;
          setV('sys.cpu', n(j.cpu)); setV('sys.gpu', n(j.gpu)); setV('sys.ram', n(j.ram && j.ram.pct)); setV('sys.ramUsed', n(j.ram && j.ram.usedGb)); setV('sys.ramTotal', n(j.ram && j.ram.totalGb));
          setV('sys.disk', n(j.disk && j.disk.pct)); setV('sys.diskUsed', n(j.disk && j.disk.usedGb)); setV('sys.diskTotal', n(j.disk && j.disk.totalGb)); setV('sys.down', n(j.net && j.net.down)); setV('sys.up', n(j.net && j.net.up));
        }).catch(() => {});
      }},
    bat: {start() {
      let off = false, b = null; const upd = () => { if (b) { setV('bat.pct', Math.round(b.level * 100)); setV('bat.charging', !!b.charging); } };
      if (navigator.getBattery) navigator.getBattery().then(x => { if (off) return; b = x; upd(); x.addEventListener('levelchange', upd); x.addEventListener('chargingchange', upd); }).catch(() => {});
      return () => { off = true; if (b) { b.removeEventListener('levelchange', upd); b.removeEventListener('chargingchange', upd); } };
    }},
    media: {start() {
      window.ydMdWant = (window.ydMdWant || 0) + 1; if (typeof mdPoll === 'function') mdPoll();   // the host is asked even when the standard player widget is hidden
      const rd = () => {
        if (typeof MD === 'undefined') return; const ok = !!MD.ok;
        setV('media.title', ok ? String(MD.t || '').slice(0, 200) : ''); setV('media.artist', ok ? String(MD.a || '').slice(0, 120) : ''); setV('media.app', ok ? String(typeof mwSrcName === 'function' ? mwSrcName(MD.app) : MD.app || '').slice(0, 60) : '');
        setV('media.playing', ok && MD.st === 4); const pos = ok ? mdPos() : 0, len = ok ? Math.max(0, +MD.len || 0) : 0;   // the position is counted on, like in the standard player (MD.pos was never filled)
        setV('media.pos', Math.round(pos)); setV('media.len', Math.round(len)); setV('media.progress', len > 0 ? Math.min(100, Math.round(pos / len * 100)) : 0);
        setV('media.vol', ok ? (MD.vol >= 0 ? MD.vol : MD.vv) : null); setV('media.muted', ok && !!MD.mute);
        const a = ok ? (typeof MD.art === 'string' && MD.art ? MD.art : (state.mw && state.mw.web && typeof MD.web === 'string' ? MD.web : '')) : ''; setV('media.cover', /^(blob:|data:image\/|\/__mediaart|https:\/\/)/.test(a) ? a : '');
      };
      rd(); const t = setInterval(() => { if (!document.hidden) rd(); }, 300); return () => { clearInterval(t); window.ydMdWant = Math.max(0, (window.ydMdWant || 1) - 1); };
    }},
    net: {start() { const f = () => setV('net.online', navigator.onLine !== false); f(); addEventListener('online', f); addEventListener('offline', f); return () => { removeEventListener('online', f); removeEventListener('offline', f); }; }},
    rand: {start() { if (vals['rand.dice'] == null) setV('rand.dice', 1 + Math.floor(Math.random() * 6)); }},
    mouse: {start() { this.poll(); const t = setInterval(() => this.poll(), 10000); return () => clearInterval(t); },
      poll() { if (!hostOn()) return; fetch('/__sys/mouse', {headers: H, cache: 'no-store'}).then(r => r.status === 404 ? {ok: false, status: 404} : r.ok ? r.json() : {ok: false}).then(j => { hsOf(j, 'mouse'); setV('mouse.speed', j && j.ok && Number.isFinite(j.v) ? j.v : null); }).catch(() => { hs.mouse = 'fail'; setV('mouse.speed', null); }); }},
    display: {start() { this.poll(); const t = setInterval(() => this.poll(), 60000); return () => clearInterval(t); },   // the host asks PowerShell for it: not often
      poll() { if (!hostOn()) return; fetch('/__sys/brightness', {headers: H, cache: 'no-store'}).then(r => r.status === 404 ? {ok: false, status: 404} : r.ok ? r.json() : {ok: false}).then(j => { hsOf(j, 'display'); setV('display.brightness', j && j.ok && Number.isFinite(j.v) ? j.v : null); }).catch(() => { hs.display = 'fail'; setV('display.brightness', null); }); }}
  };

  /* ---------------- formats ---------------- */
  function fmt(v, f) {
    if (v === null || v === undefined || v === '') return '—';
    if (typeof v === 'boolean') return f === 'bool' || !f ? (v ? L('так', 'yes') : L('ні', 'no')) : (v ? '1' : '0');
    const n = typeof v === 'number' ? v : NaN;
    switch (f) {
      case '0': return Number.isFinite(n) ? String(Math.round(n)) : String(v); case '1': return Number.isFinite(n) ? n.toFixed(1) : String(v); case '2': return Number.isFinite(n) ? n.toFixed(2) : String(v);
      case 'pct': return Number.isFinite(n) ? Math.round(n) + '%' : String(v);
      case 'rate': { if (!Number.isFinite(n)) return String(v); const u = ['B/s', 'KB/s', 'MB/s', 'GB/s']; let i = 0, x = n; while (x >= 1024 && i < 3) { x /= 1024; i++; } return (x >= 100 || i === 0 ? Math.round(x) : x.toFixed(1)) + ' ' + u[i]; }
      case 'dur': { if (!Number.isFinite(n)) return String(v); const s = Math.max(0, Math.round(n)), h = Math.floor(s / 3600), m = Math.floor(s % 3600 / 60); return h ? h + ':' + p2(m) + ':' + p2(s % 60) : m + ':' + p2(s % 60); }
      case 'gb': return Number.isFinite(n) ? n.toFixed(1) + ' ' + L('ГБ', 'GB') : String(v);
      case 'upper': return String(v).toUpperCase(); case 'lower': return String(v).toLowerCase();
      case 'k': return Number.isFinite(n) ? (Math.abs(n) >= 1e6 ? (n / 1e6).toFixed(1) + 'M' : Math.abs(n) >= 1e3 ? (n / 1e3).toFixed(1) + 'k' : String(Math.round(n * 100) / 100)) : String(v);
      default: return Number.isFinite(n) ? (Number.isInteger(n) ? String(n) : String(Math.round(n * 10) / 10)) : String(v);
    }
  }
  const TOK = /\{([a-z][a-z0-9_.]{1,40})(?:\|([a-z0-9]{1,6}))?\}/gi;
  const tokens = s => { const r = []; String(s || '').replace(TOK, (m, c, f) => { r.push(c); return m; }); return r; };

  /* ---------------- the cleaner: whatever comes (the editor, an import, the AI, a hand-edited file) becomes a spec that is safe to draw ---------------- */
  const S = (v, n) => typeof v === 'string' ? v.replace(/[\u0000-\u0008\u000b\u000c\u000e-\u001f]/g, '').slice(0, n) : '';
  const NUM = (v, lo, hi, d) => { v = Number(v); return Number.isFinite(v) ? Math.max(lo, Math.min(hi, v)) : d; };
  const TONES = ['norm', 'dim', 'accent', 'warn', 'ok'], BT = ['text', 'big', 'bar', 'spark', 'img', 'btn', 'slider', 'count', 'sep', 'player', 'gauge', 'stat', 'switch'];   // part 36: gauge (ring), stat (a line: name ... value), switch (a toggle for an action)
  const SLIDERS = {'display.brightness': {ch: 'display.brightness', min: 0, max: 100, fmt: 'pct', act: 'display.set'}, 'mouse.speed': {ch: 'mouse.speed', min: 1, max: 20, fmt: '0', act: 'mouse.set'}, 'media.volume': {ch: 'media.vol', min: 0, max: 100, fmt: 'pct', act: 'media.vol'}};   // part 36: the player volume is a slider too
  const ORIG = {};   // part 36: the value a control had when we first saw it = what the round button "back as it was" returns to
  const chOk = c => typeof c === 'string' && chInfo(c) ? c : '';
  const urlOk = u => typeof u === 'string' && /^https:\/\/[^\s"'<>]{3,300}$/.test(u) ? u : '';
  function cleanBlock(b) {
    if (!b || typeof b !== 'object' || !BT.includes(b.t)) return null;
    const o = {t: b.t};
    if (b.t === 'text') { o.v = S(b.v, 240); o.size = NUM(b.size, 10, 44, 14); o.align = ['l', 'c', 'r'].includes(b.align) ? b.align : 'l'; o.tone = TONES.includes(b.tone) ? b.tone : 'norm'; }
    else if (b.t === 'big') { o.src = chOk(b.src); o.fmt = FMTS.includes(b.fmt) ? b.fmt : ''; o.unit = S(b.unit, 8); o.label = S(b.label, 30); o.size = NUM(b.size, 20, 72, 36); o.tone = TONES.includes(b.tone) ? b.tone : 'accent'; }
    else if (b.t === 'bar') { o.src = chOk(b.src); o.max = NUM(b.max, 1, 1e9, 100); o.label = S(b.label, 30); o.fmt = FMTS.includes(b.fmt) ? b.fmt : ''; o.tone = TONES.includes(b.tone) ? b.tone : 'accent'; }
    else if (b.t === 'spark') { o.src = chOk(b.src); o.n = Math.round(NUM(b.n, 10, 120, 60)); o.label = S(b.label, 30); o.tone = TONES.includes(b.tone) ? b.tone : 'accent'; }
    else if (b.t === 'img') { o.src = chOk(b.src) || ''; o.url = o.src ? '' : urlOk(b.url); o.h = Math.round(NUM(b.h, 30, 320, 120)); o.fit = b.fit === 'contain' ? 'contain' : 'cover'; o.round = b.round ? 1 : 0; }
    else if (b.t === 'btn') { o.label = S(b.label, 30); o.act = ACT[b.act] ? b.act : ''; o.arg = Number.isFinite(Number(b.arg)) && b.arg !== '' && b.arg !== null ? Number(b.arg) : null; }
    else if (b.t === 'slider') { o.label = S(b.label, 30); o.ctl = SLIDERS[b.ctl] ? b.ctl : 'mouse.speed'; o.min = SLIDERS[o.ctl].min; o.max = SLIDERS[o.ctl].max; }
    else if (b.t === 'gauge') { o.src = chOk(b.src); o.max = NUM(b.max, 1, 1e9, 100); o.label = S(b.label, 30); o.fmt = FMTS.includes(b.fmt) ? b.fmt : ''; o.size = Math.round(NUM(b.size, 60, 170, 96)); o.tone = TONES.includes(b.tone) ? b.tone : 'accent'; }
    else if (b.t === 'stat') { o.src = chOk(b.src); o.label = S(b.label, 30); o.fmt = FMTS.includes(b.fmt) ? b.fmt : ''; o.unit = S(b.unit, 8); o.tone = TONES.includes(b.tone) ? b.tone : 'norm'; }
    else if (b.t === 'switch') { o.label = S(b.label, 30); o.act = ACT[b.act] ? b.act : ''; o.arg = Number.isFinite(Number(b.arg)) && b.arg !== '' && b.arg !== null ? Number(b.arg) : null; o.st = chOk(b.st); }
    else if (b.t === 'player') { o.cover = b.cover === 0 || b.cover === false ? 0 : 1; o.skip = b.skip === 0 || b.skip === false ? 0 : 1; o.fav = b.fav === 0 || b.fav === false ? 0 : 1; o.vol = b.vol === 0 || b.vol === false ? 0 : 1; }
    else if (b.t === 'count') { o.to = /^\d{4}-\d{2}-\d{2}(T\d{2}:\d{2})?$/.test(b.to) ? b.to : ''; o.label = S(b.label, 30); }
    if (b.join && b.t !== 'btn' && b.t !== 'sep') o.join = 1;   // part 36: stands in ONE row with the block above
    return o;
  }
  function cleanSpec(sp) {
    sp = (sp && typeof sp === 'object') ? sp : {}; const ids = new Set(), sources = [];
    (Array.isArray(sp.sources) ? sp.sources : []).slice(0, 4).forEach(s => {
      if (!s || typeof s !== 'object' || !/^[a-z0-9_]{1,16}$/.test(s.id) || ids.has(s.id)) return; const u = urlOk(s.url); if (!u) return; ids.add(s.id);
      sources.push({id: s.id, url: u, path: S(s.path, 120).replace(/[^\w.\[\]$-]/g, ''), every: Math.round(NUM(s.every, 10, 3600, 60))});
    });
    const blocks = (Array.isArray(sp.blocks) ? sp.blocks : []).slice(0, 40).map(cleanBlock).filter(Boolean);
    blocks.forEach(b => { if (b.src && b.src.startsWith('web.') && !ids.has(b.src.slice(4))) b.src = ''; });
    return {title: S(sp.title, 40), sources, blocks};
  }
  function needOf(item) {   // which permissions the widget uses
    const need = new Set(), hosts = new Set();
    if (!item) return {need: [], hosts: []};
    if (item.kind === 'code') { (Array.isArray(item.need) ? item.need : []).forEach(p => PERMS.includes(p) && need.add(p)); return {need: PERMS.filter(p => need.has(p)), hosts: []}; }
    const sp = cleanSpec(item.spec), add = c => { const i = c && chInfo(c); if (i && i.perm) need.add(i.perm); };
    sp.sources.forEach(s => { need.add('net'); try { hosts.add(new URL(s.url).hostname); } catch (_) {} });
    sp.blocks.forEach(b => {
      if (b.t === 'text') tokens(b.v).forEach(add); add(b.src);
      if (b.t === 'player') { need.add('media'); need.add('ctl'); }
      if (b.t === 'btn' && b.act) need.add('ctl'); if (b.t === 'slider') { need.add('ctl'); add(SLIDERS[b.ctl] ? SLIDERS[b.ctl].ch : b.ctl); }
      if (b.t === 'switch') { if (b.act) need.add('ctl'); add(b.st); }
      if (b.t === 'img' && b.url) { need.add('net'); try { hosts.add(new URL(b.url).hostname); } catch (_) {} }
    });
    return {need: PERMS.filter(p => need.has(p)), hosts: [...hosts]};
  }
  const granted = (item, perm) => !perm || (Array.isArray(item.ok) && item.ok.includes(perm));

  /* ---------------- the instances on the desktop ---------------- */
  const inst = {};   // slot -> {el, id, sig, offs: [], timer}
  const libItem = id => (state.wk && state.wk.lib || []).find(x => x.id === id) || null;
  const mk = (tag, cls, txt) => { const e = document.createElement(tag); if (cls) e.className = cls; if (txt != null) e.textContent = txt; return e; };
  function tplText(item, s, scope) { return String(s || '').replace(TOK, (m, c, f) => { const i = chInfo(c); if (!i) return m; if (!granted(item, i.perm)) return '[' + i.perm + ']'; const v = scope && c.startsWith('web.') ? scope[c.slice(4)] : get(c); return fmt(v === undefined ? null : v, f || i.fmt); }); }
  function lockTxt(p) { return '[' + L('потрібен дозвіл', 'permission needed') + ': ' + p + ']'; }

  function drawBlocks(k, item, root) {
    const sp = cleanSpec(item.spec), I = inst[k], web = {}, upd = [], offs = I.offs, timers = I.timers; let btnRow = null;
    const bind = (chs, fn) => { upd.push(fn); chs.forEach(c => { if (c.startsWith('web.')) return; const i = chInfo(c); if (i && granted(item, i.perm)) offs.push(sub(c, () => dirty())); }); };
    let flag = 0; const dirty = () => { if (flag) return; flag = setTimeout(() => { flag = 0; upd.forEach(f => { try { f(); } catch (_) {} }); }, 90); }; I.dirty = dirty;
    // the web sources of the widget (its own values: web.<id>)
    if (sp.sources.length && granted(item, 'net')) sp.sources.forEach(s => {
      const go = () => { if (document.hidden) return; const ac = typeof AbortController === 'function' ? new AbortController() : null, to = setTimeout(() => { if (ac) ac.abort(); }, 10000);
        fetch(s.url, {credentials: 'omit', referrerPolicy: 'no-referrer', signal: ac ? ac.signal : undefined}).then(r => r.ok ? r.json() : Promise.reject()).then(j => {
          let v = j; s.path.split(/[.\[\]]+/).filter(Boolean).forEach(p => { v = (v !== null && typeof v === 'object' && Object.prototype.hasOwnProperty.call(v, p)) ? v[p] : null; });
          web[s.id] = (typeof v === 'number' || typeof v === 'boolean') ? v : typeof v === 'string' ? v.slice(0, 200) : null; dirty();
        }).catch(() => { web[s.id] = null; dirty(); }).then(() => clearTimeout(to)); };
      go(); timers.push(setInterval(go, s.every * 1000));
    });
    const valOf = c => !c ? null : c.startsWith('web.') ? (web[c.slice(4)] === undefined ? null : web[c.slice(4)]) : get(c);
    const gate = c => { const i = c && chInfo(c); return !i || granted(item, i.perm) ? '' : i.perm; };
    const toneCls = t => 'wk-tone-' + t;
    let prevEl = null, jrow = null;
    sp.blocks.forEach(b => {
      let el, lock = ''; if (b.t !== 'btn') btnRow = null;
      if (b.t === 'text') {
        el = mk('div', 'wk-b wk-text ' + toneCls(b.tone)); el.style.fontSize = b.size + 'px'; el.style.textAlign = b.align === 'c' ? 'center' : b.align === 'r' ? 'right' : 'left';
        const chs = tokens(b.v); bind(chs, () => { el.textContent = tplText(item, b.v, web); }); el.textContent = tplText(item, b.v, web);
      } else if (b.t === 'big') {
        el = mk('div', 'wk-b wk-big'); const v = mk('div', 'wk-bigv ' + toneCls(b.tone)), l = mk('div', 'wk-lbl', b.label); v.style.fontSize = b.size + 'px'; el.append(l, v);
        lock = gate(b.src); const f = () => { v.textContent = lock ? lockTxt(lock) : fmt(valOf(b.src), b.fmt || (chInfo(b.src) || {}).fmt) + (b.unit && valOf(b.src) !== null ? ' ' + b.unit : ''); }; bind([b.src], f); f();
      } else if (b.t === 'bar') {
        el = mk('div', 'wk-b wk-bar'); const top = mk('div', 'wk-barh'), l = mk('span', 'wk-lbl', b.label), v = mk('span', 'wk-barv'), tr = mk('div', 'wk-track'), i = mk('i', toneCls(b.tone)); tr.append(i); top.append(l, v); el.append(top, tr);
        lock = gate(b.src); const f = () => { const x = valOf(b.src); if (lock) { v.textContent = lockTxt(lock); i.style.width = '0%'; return; } v.textContent = fmt(x, b.fmt || (chInfo(b.src) || {}).fmt); i.style.width = (Number.isFinite(x) ? Math.max(0, Math.min(100, x / b.max * 100)) : 0) + '%'; }; bind([b.src], f); f();
      } else if (b.t === 'spark') {
        el = mk('div', 'wk-b wk-spark'); const l = mk('div', 'wk-lbl', b.label), cv = mk('canvas'); cv.width = 480; cv.height = 88; el.append(l, cv); const hist = []; lock = gate(b.src); const isWeb = b.src.startsWith('web.');
        const draw = () => { const g = cv.getContext('2d'); g.clearRect(0, 0, 480, 88); if (hist.length < 2) return; let lo = Math.min(...hist), hi = Math.max(...hist); if (hi - lo < 1e-9) { lo -= 1; hi += 1; }
          g.beginPath(); hist.forEach((y, j) => { const px = j / (b.n - 1) * 480, py = 84 - (y - lo) / (hi - lo) * 80; j ? g.lineTo(px, py) : g.moveTo(px, py); }); g.strokeStyle = (getComputedStyle(root).getPropertyValue('--accent') || '').trim() || '#7ab'; g.lineWidth = 3; g.lineJoin = 'round'; g.stroke(); };
        const sample = () => { const x = valOf(b.src); if (!Number.isFinite(x) || (isWeb && hist.length && hist[hist.length - 1] === x)) return; hist.push(x); if (hist.length > b.n) hist.shift(); draw(); };   // a point every second (a web value: only when it changes), not only when the value happens to change
        if (lock) l.textContent = (b.label ? b.label + ' ' : '') + lockTxt(lock); else { bind([b.src], isWeb ? sample : draw); if (!isWeb) { sample(); timers.push(setInterval(() => { if (!document.hidden) sample(); }, 1000)); } }
      } else if (b.t === 'img') {
        el = mk('div', 'wk-b wk-img'); const im = mk('img'); im.alt = ''; im.referrerPolicy = 'no-referrer'; im.style.height = b.h + 'px'; im.style.objectFit = b.fit; if (b.round) im.style.borderRadius = '12px'; el.append(im); lock = b.url ? (granted(item, 'net') ? '' : 'net') : gate(b.src);
        const f = () => { const u = lock ? '' : b.url || String(valOf(b.src) || ''); if (u && im.getAttribute('src') !== u) im.src = u; im.style.display = u ? '' : 'none'; }; im.onerror = () => { im.style.display = 'none'; }; if (b.src) bind([b.src], f); f();
      } else if (b.t === 'btn') {
        if (!btnRow) { btnRow = mk('div', 'wk-b wk-btnrow'); root.append(btnRow); } const bt = mk('button', 'mini-btn wk-btn', b.label || (b.act && ACT[b.act] ? ACT[b.act].name[UA() ? 0 : 1] : '')); bt.type = 'button'; btnRow.append(bt); el = null;   // neighbouring buttons stand in ONE row
        if (!b.act) bt.disabled = true; else if (!granted(item, 'ctl')) { bt.disabled = true; bt.title = lockTxt('ctl'); } else bt.onclick = e => { e.stopPropagation(); try { ACT[b.act].fn(b.arg); } catch (_) {} };
      } else if (b.t === 'slider') {
        const SL = SLIDERS[b.ctl] || SLIDERS['mouse.speed'], pctF = SL.fmt;
        el = mk('div', 'wk-b wk-slider'); const top = mk('div', 'wk-barh'), l = mk('span', 'wk-lbl', b.label), rv = mk('span', 'wk-rv'), v = mk('span', 'wk-barv'), rs = mk('button', 'wk-rst', '\u21BA'), r = mk('input', 'tw-range'); rs.type = 'button'; rs.title = L('Повернути як було', 'Back to how it was'); r.type = 'range'; r.min = b.min; r.max = b.max; rv.append(rs, v); top.append(l, rv); el.append(top, r);
        const fillR = () => { const p = (Number(r.value) - b.min) / (b.max - b.min); r.style.setProperty('--pn', String(Math.max(0, Math.min(1, p)))); r.style.setProperty('--p', Math.max(0, Math.min(1, p)) * 100 + '%'); };   // the filled part follows the thumb exactly (also while the editor is closed)
        const need = !granted(item, 'ctl') ? 'ctl' : gate(SL.ch); let lastSend = 0;
        const send = (x, fin) => { try { ACT[SL.act].fn(x); } catch (_) {} };
        const f = () => { const x = get(SL.ch); if (need) { v.textContent = lockTxt(need); r.disabled = true; rs.disabled = true; fillR(); return; } if (Number.isFinite(x) && ORIG[SL.ch] === undefined) ORIG[SL.ch] = x; if (document.activeElement !== r && Number.isFinite(x)) r.value = x; fillR(); v.textContent = Number.isFinite(x) ? fmt(x, pctF) : (SL.ch === 'media.vol' ? L('нічого не грає', 'nothing plays') : hostOn() ? hsText(b.ctl) : L('лише в програмі', 'in the program only')); r.disabled = !Number.isFinite(x); rs.disabled = !Number.isFinite(x) || ORIG[SL.ch] === undefined || Math.abs(x - ORIG[SL.ch]) < 0.5; };
        r.oninput = () => { v.textContent = fmt(+r.value, pctF); fillR(); if (b.ctl !== 'display.brightness' && Date.now() - lastSend > (b.ctl === 'media.volume' ? 110 : 250)) { lastSend = Date.now(); send(+r.value); } };
        r.onchange = () => { send(+r.value, true); r.blur(); };
        rs.onclick = e => { e.stopPropagation(); if (ORIG[SL.ch] === undefined) return; r.value = ORIG[SL.ch]; fillR(); v.textContent = fmt(ORIG[SL.ch], pctF); send(ORIG[SL.ch], true); setTimeout(f, 400); };
        bind([SL.ch], f); f();
      } else if (b.t === 'gauge') {
        el = mk('div', 'wk-b wk-gauge'); const gb = mk('div', 'wk-gbox'), ring = mk('div', 'wk-ring ' + toneCls(b.tone)), v = mk('div', 'wk-ringv'), l = mk('div', 'wk-lbl', b.label); gb.style.setProperty('--sz', b.size + 'px'); gb.append(ring, v); el.append(gb, l);
        lock = gate(b.src); const f = () => { const x = valOf(b.src); if (lock) { v.textContent = lockTxt(lock); ring.style.setProperty('--g', '0'); return; } v.textContent = fmt(x, b.fmt || (chInfo(b.src) || {}).fmt); ring.style.setProperty('--g', String(Number.isFinite(x) ? Math.max(0, Math.min(100, x / b.max * 100)) : 0)); }; bind([b.src], f); f();
      } else if (b.t === 'stat') {
        el = mk('div', 'wk-b wk-stat'); const l = mk('span', 'wk-lbl', b.label), v = mk('span', 'wk-statv ' + toneCls(b.tone)); el.append(l, v);
        lock = gate(b.src); const f = () => { const x = valOf(b.src); v.textContent = lock ? lockTxt(lock) : fmt(x, b.fmt || (chInfo(b.src) || {}).fmt) + (b.unit && x !== null ? ' ' + b.unit : ''); }; bind([b.src], f); f();
      } else if (b.t === 'switch') {
        el = mk('div', 'wk-b wk-switch'); const l = mk('span', 'wk-lbl', b.label || (ACT[b.act] ? ACT[b.act].name[UA() ? 0 : 1] : '')), sw = mk('button', 'switch'); sw.type = 'button'; sw.append(mk('i')); sw.setAttribute('role', 'switch'); el.append(l, sw);
        const can = !!b.act && granted(item, 'ctl'), gs = b.st ? gate(b.st) : '';
        const f = () => { const on = b.st && !gs ? !!valOf(b.st) : !!sw._on; sw.classList.toggle('on', on); sw.setAttribute('aria-checked', String(on)); };
        if (!can) { sw.disabled = true; sw.title = b.act ? lockTxt('ctl') : ''; } else sw.onclick = e => { e.stopPropagation(); try { ACT[b.act].fn(b.arg); } catch (_) {} if (!b.st || gs) { sw._on = !sw._on; f(); } };
        if (b.st) bind([b.st], f); f();
      } else if (b.t === 'count') {
        el = mk('div', 'wk-b wk-count'); const l = mk('div', 'wk-lbl', b.label), v = mk('div', 'wk-bigv wk-tone-accent'); el.append(l, v);
        const f = () => { const t = b.to ? new Date(b.to).getTime() : NaN; if (!Number.isFinite(t)) { v.textContent = '—'; return; } let s = Math.max(0, Math.floor((t - Date.now()) / 1000)); const d = Math.floor(s / 86400); s %= 86400; v.textContent = (d ? d + L('д ', 'd ') : '') + p2(Math.floor(s / 3600)) + ':' + p2(Math.floor(s % 3600 / 60)) + ':' + p2(s % 60); };
        bind(['time.s'], f); f();
      } else if (b.t === 'player') { el = drawPlayer(item, b, I, sub);
      } else el = mk('hr', 'wk-b wk-sep');
      if (el) { if (b.join && prevEl) { if (!jrow) { jrow = mk('div', 'wk-b wk-jrow'); root.insertBefore(jrow, prevEl); jrow.append(prevEl); } jrow.append(el); } else { jrow = null; root.append(el); prevEl = el; } } else if (b.t === 'btn') { prevEl = null; jrow = null; }
    });
    if (!sp.blocks.length) root.append(mk('div', 'wk-empty', L('Порожній віджет: додай блоки в МАЙСТЕРНІ', 'An empty widget: add blocks in the WORKSHOP')));
    upd.forEach(f => { try { f(); } catch (_) {} });
  }


  /* the PLAYER block: the same player as the standard widget (cover, title, source, time line with seek and +-10 s, prev / play-pause / next, heart, volume with mute), drawn with the same mw-* classes */
  function drawPlayer(item, b, I, subFn) {
    const mOk = granted(item, 'media'), cOk = granted(item, 'ctl'), live = hostOn() && typeof MD !== 'undefined', box = mk('div', 'wk-b wk-player');
    if (!mOk) { box.append(mk('div', 'wk-empty', lockTxt('media'))); return box; }
    const ico = k => (typeof MW_ICO !== 'undefined' && MW_ICO[k]) || '', fill = (e, p) => e.style.setProperty('--v', Math.max(0, Math.min(100, p)) + '%'), put = (e, t) => { if (e._v !== t) { e._v = t; e.textContent = t; } };
    const body = mk('div', 'mw-body'), al = mk('div', 'mw-album', '\u266B'), main = mk('div', 'mw-main'), tr = mk('div', 'mw-track'), ar = mk('div', 'mw-artist'), ap = mk('div', 'mw-app');
    main.append(tr, ar, ap); if (b.cover) body.append(al); else body.style.gridTemplateColumns = 'minmax(0,1fr)'; body.append(main); box.append(body);
    const tl = mk('div', 'mw-tl'), pe = mk('span', '', '0:00'), le = mk('span', '', '0:00'), sk = mk('input', 'mw-range'); sk.type = 'range'; sk.min = 0; sk.max = 1000; sk.value = 0;
    const skipBtn = t => { const x = mk('button', 'mw-skip-btn'); x.type = 'button'; x.append(mk('span', 'mw-sec', t)); x.title = t + ' ' + L('с', 's'); return x; };
    const rew = b.skip ? skipBtn('-10') : null, fwd = b.skip ? skipBtn('+10') : null;
    if (rew) tl.append(rew); tl.append(pe, sk, le); if (fwd) tl.append(fwd); box.append(tl);
    const ctl = mk('div', 'mw-ctl'), cb = (k, cls, ic) => { const x = mk('button', cls || 'mw-btn'); x.type = 'button'; x.innerHTML = ico(ic || k); return x; };
    const bp = cb('prev', 'mw-btn mw-pn'), bg = cb('play', 'mw-big'), bn = cb('next', 'mw-btn mw-pn'), bf = b.fav ? cb('heart', 'mw-btn mw-fav') : null;
    ctl.append(bp, bg, bn); if (bf) ctl.append(bf); box.append(ctl);
    let vr = null, vt = null, bm = null, drag = false;
    if (b.vol) { const v = mk('div', 'mw-vol'); bm = mk('button'); bm.type = 'button'; bm.innerHTML = ico('vol'); vr = mk('input', 'mw-range'); vr.type = 'range'; vr.min = 0; vr.max = 100; vr.value = 50; vt = mk('span', '', '50%'); v.append(bm, vr, vt); box.append(v); }
    const run = (btn, f) => { btn.onclick = e => { e.stopPropagation(); try { f(); } catch (_) {} }; };
    run(bp, () => ACT['media.prev'].fn()); run(bg, () => ACT['media.playpause'].fn()); run(bn, () => ACT['media.next'].fn());
    if (rew) { run(rew, () => ACT['media.rew10'].fn()); run(fwd, () => ACT['media.fwd10'].fn()); } if (bf) run(bf, () => ACT['media.fav'].fn());
    sk.oninput = () => { drag = true; fill(sk, sk.value / 10); put(pe, fmt(sk.value / 1000 * (MD.len || 0), 'dur')); }; sk.onchange = () => { wkSeek(sk.value / 1000 * (MD.len || 0)); setTimeout(() => { drag = false; }, 300); };
    if (vr) { vr.oninput = () => { fill(vr, +vr.value); put(vt, vr.value + '%'); wkVol(+vr.value, false); }; vr.onchange = () => wkVol(+vr.value, true); run(bm, () => wkMute()); }
    const off = !cOk || !live;   // the controls work only with the permission ctl and inside the program (the host)
    [bp, bg, bn, bf, rew, fwd, bm, sk, vr].forEach(x => { if (x) { x.disabled = off; if (off) x.title = !cOk ? lockTxt('ctl') : L('лише в програмі', 'in the program only'); } });
    const tick = () => {
      if (document.hidden || typeof MD === 'undefined') return;
      const ok = !!MD.ok && !!(MD.t || MD.a), src = ok && typeof mwSrcName === 'function' ? mwSrcName(MD.app) : '', playing = MD.st === 4;
      put(tr, ok ? (MD.t || src) : (live ? L('Зараз нічого не грає', 'Nothing is playing') : L('Лише в програмі', 'In the program only'))); put(ar, ok ? (MD.a || '') : ''); put(ap, src ? L('Джерело · ', 'Source · ') + src : '');
      if (b.cover) { const pic = ok ? (MD.art || (state.mw && state.mw.web ? MD.web : '')) || '' : ''; if (al._p !== pic) { al._p = pic; al.textContent = '\u266B'; if (/^(data:image\/|https:\/\/)/.test(pic)) { const im = mk('img'); im.alt = ''; im.referrerPolicy = 'no-referrer'; im.onerror = () => { im.remove(); }; im.src = pic; al.textContent = ''; al.append(im); } } }
      const ic = playing ? 'pause' : 'play'; if (bg._i !== ic) { bg._i = ic; bg.innerHTML = ico(ic); }
      const has = ok && MD.len > 0; tl.classList.toggle('wk-off', !has);
      if (has) { const pos = mdPos(); if (!drag) { sk.value = Math.round(pos / MD.len * 1000); fill(sk, sk.value / 10); put(pe, fmt(pos, 'dur')); } put(le, fmt(MD.len, 'dur')); } else if (!drag) { sk.value = 0; fill(sk, 0); put(pe, '0:00'); put(le, '0:00'); }
      if (vr) { const lv = MD.vol >= 0 ? MD.vol : MD.vv; if (document.activeElement !== vr) { vr.value = lv; fill(vr, lv); } put(vt, (MD.mute ? 0 : lv) + '%'); const mi = MD.mute ? 'mute' : 'vol'; if (bm._i !== mi) { bm._i = mi; bm.innerHTML = ico(mi); } }
      if (bf) { const t = (MD.t || '').trim(), a = (MD.a || '').trim(); bf.classList.toggle('active', !!(t && state.favMusic && state.favMusic.some(x => (x.track || x.title) === t && (x.artist || '') === a))); }
    };
    I.offs.push(subFn('media.playing', () => {}));   // being a listener of the media channels keeps the poll of the player alive
    I.timers.push(setInterval(tick, 250)); tick(); return box;
  }

  /* COMBINING: several blocks-widgets (or templates) become ONE. Web sources with the same address are used once, a name that clashes is renamed
     (and the blocks that use it follow), nothing is lost silently: the second value says how many parts did not fit (40 blocks / 4 sources). */
  function mergeSpecs(list, opt) {
    opt = opt || {}; const out = {title: '', sources: [], blocks: []}; let cut = 0;
    (list || []).forEach((it, idx) => {
      const sp = cleanSpec(it.spec), map = {};
      sp.sources.forEach(s => {
        const same = out.sources.find(o => o.url === s.url && o.path === s.path); if (same) { map[s.id] = same.id; if (s.every < same.every) same.every = s.every; return; }
        if (out.sources.length >= 4) { cut++; map[s.id] = ''; return; }
        let id = s.id, n = 2; while (out.sources.some(o => o.id === id)) id = s.id.slice(0, 16 - String(n).length) + n++;
        map[s.id] = id; out.sources.push(Object.assign({}, s, {id}));
      });
      const fixTok = v => String(v).replace(TOK, (m, c, f) => { if (!c.startsWith('web.')) return m; const k = c.slice(4); return map[k] === undefined ? m : map[k] ? '{web.' + map[k] + (f ? '|' + f : '') + '}' : '—'; });
      const room = () => out.blocks.length < 40, add = b => { if (room()) out.blocks.push(b); else cut++; };
      if (idx > 0 && out.blocks.length && opt.sep !== false) add({t: 'sep'});
      if (it.label === undefined ? opt.labels : it.label) add({t: 'text', v: String(it.name || '').replace(/[{}]/g, '').slice(0, 40), size: 11, align: 'l', tone: 'dim'});
      sp.blocks.forEach(b0 => {
        const b = JSON.parse(JSON.stringify(b0));
        if (typeof b.src === 'string' && b.src.startsWith('web.')) b.src = map[b.src.slice(4)] ? 'web.' + map[b.src.slice(4)] : '';
        if (b.t === 'text') b.v = fixTok(b.v); add(b);
      });
    });
    return {spec: cleanSpec(out), cut};
  }

  /* the sandbox for code widgets */
  const SDK = '(function(){var cb={},vals={};window.YD={perms:[],sub:function(c,f){(cb[c]=cb[c]||[]).push(f);parent.postMessage({wk:1,k:"sub",ch:c},"*");if(c in vals){try{f(vals[c],c)}catch(e){}}},get:function(c){return c in vals?vals[c]:null},act:function(a,g){parent.postMessage({wk:1,k:"act",a:a,arg:g===undefined?null:g},"*")},ready:function(f){if(document.readyState!=="loading")f();else document.addEventListener("DOMContentLoaded",f)}};window.addEventListener("message",function(e){var d=e.data;if(e.source!==parent||!d||d.wk!==1)return;if(d.k==="v"){vals[d.ch]=d.v;(cb[d.ch]||[]).forEach(function(f){try{f(d.v,d.ch)}catch(x){}})}else if(d.k==="init"){window.YD.perms=d.perms||[]}})})();';
  function codeDoc(item, root) {
    const c = item.code || {}, net = granted(item, 'net'), cs = getComputedStyle(root), v = n => (cs.getPropertyValue(n) || '').trim();
    const csp = "default-src 'none'; script-src 'unsafe-inline'; style-src 'unsafe-inline'; img-src data: blob:" + (net ? ' https:' : '') + "; font-src data:" + (net ? ' https:' : '') + "; media-src data:" + (net ? ' https:' : '') + "; connect-src " + (net ? 'https:' : "'none'") + "; base-uri 'none'; form-action 'none'";
    const rootCss = ':root{--accent:' + (v('--accent') || '#7ab') + ';--font:' + (v('--font') || 'sans-serif').replace(/[<>;{}]/g, '') + '}html,body{margin:0;height:100%;background:transparent;color:' + (cs.color || '#ddd') + ';font:13px ' + (v('--font') || 'sans-serif').replace(/[<>;{}]/g, '') + ';overflow:hidden}';
    return '<!doctype html><html><head><meta charset="utf-8"><meta http-equiv="Content-Security-Policy" content="' + csp.replace(/"/g, '') + '"><style>' + rootCss + '</style><style>' + String(c.css || '').replace(/<\/style/gi, '<\\/style') + '</style></head><body>' + String(c.html || '') + '<script>' + SDK + '<\/script><script>' + String(c.js || '').replace(/<\/script/gi, '<\\/script') + '<\/script></body></html>';
  }
  const frames = new Set();   // {win, item, offs: Map(ch -> off), acts: [times]}
  function drawCode(k, item, root) {
    const fr = document.createElement('iframe'); fr.setAttribute('sandbox', 'allow-scripts'); fr.setAttribute('referrerpolicy', 'no-referrer'); fr.title = item.name; fr.className = 'wk-frame';
    const rec = {item, offs: new Map(), acts: [], el: fr}; frames.add(rec); inst[k].offs.push(() => { frames.delete(rec); rec.offs.forEach(o => o()); rec.offs.clear(); });
    fr.srcdoc = codeDoc(item, root); fr.addEventListener('load', () => { try { fr.contentWindow.postMessage({wk: 1, k: 'init', perms: item.ok || []}, '*'); } catch (_) {} }); root.append(fr);
  }
  window.addEventListener('message', e => {
    const d = e.data; if (!d || d.wk !== 1 || typeof d.k !== 'string') return;
    let rec = null; frames.forEach(r => { if (r.el.contentWindow === e.source) rec = r; }); if (!rec) return;
    if (d.k === 'sub' && typeof d.ch === 'string') {
      const i = chInfo(d.ch); if (!i || d.ch.startsWith('web.') || rec.offs.has(d.ch) || rec.offs.size >= 30 || !granted(rec.item, i.perm) || i.id === 'media.cover') return;
      rec.offs.set(d.ch, sub(d.ch, v => { try { e.source.postMessage({wk: 1, k: 'v', ch: d.ch, v: (typeof v === 'number' || typeof v === 'boolean') ? v : typeof v === 'string' ? v.slice(0, 300) : null}, '*'); } catch (_) {} }));
    } else if (d.k === 'act' && typeof d.a === 'string' && ACT[d.a] && granted(rec.item, 'ctl')) {
      const now = Date.now(); rec.acts = rec.acts.filter(t => now - t < 1000); if (rec.acts.length >= 8) return; rec.acts.push(now);
      const a = d.arg === null || d.arg === undefined ? null : Number(d.arg); try { ACT[d.a].fn(Number.isFinite(a) ? a : null); } catch (_) {}
    }
  });

  /* mounting: a slot shows its widget only while the widget is ON the desktop; unmounted widgets cost nothing (no polling, no iframe) */
  function unmount(k) { const I = inst[k]; if (!I) return; I.offs.forEach(o => { try { o(); } catch (_) {} }); I.timers.forEach(clearInterval); if (I.el) I.el.innerHTML = ''; delete inst[k]; }
  function sigOf(k) { const it = libItem(state.wk.slots[k]); return it ? [it.id, it.name, (it.ok || []).join(), state.uiLang, it.look ? JSON.stringify(it.look) : ''].join('|') : ''; }   // cheap on purpose: it runs every second (an edited widget is a NEW object in the library, see I.ref)
  /* part 36: the LOOK of a widget: skin 0-6, own accent colour, corner radius, background strength, header on/off. Drawn on the outer glass element (the same on the desktop and in every preview). */
  const cleanLook = l => { l = l && typeof l === 'object' ? l : {}; const o = {}; const sk = Math.round(Number(l.sk)); if (sk >= 1 && sk <= 6) o.sk = sk; if (typeof l.ac === 'string' && /^#[0-9a-fA-F]{6}$/.test(l.ac)) o.ac = l.ac.toLowerCase(); const r = Number(l.r); if (l.r !== undefined && l.r !== '' && l.r !== null && Number.isFinite(r) && r >= 0 && r <= 44) o.r = Math.round(r); const op = Number(l.op); if (Number.isFinite(op) && op >= 15 && op < 100) o.op = Math.round(op); if (l.hd === 0 || l.hd === false) o.hd = 0; const sc = Number(l.sc); if (Number.isFinite(sc) && sc >= 80 && sc <= 140 && sc !== 100) o.sc = Math.round(sc); return o; };
  function applyLook(el, item) {
    ['data-sk', 'data-wop'].forEach(a => el.removeAttribute(a)); ['--accent', '--wk-ac', '--wk-op', '--wk-sc'].forEach(p => el.style.removeProperty(p)); el.style.borderRadius = ''; el.classList.remove('wk-nohead');
    const lk = cleanLook(item && item.look); if (lk.sk) el.setAttribute('data-sk', String(lk.sk)); if (lk.ac) { el.style.setProperty('--accent', lk.ac); el.style.setProperty('--wk-ac', lk.ac); }
    if (lk.r !== undefined) el.style.borderRadius = lk.r + 'px'; if (lk.op) { el.setAttribute('data-wop', '1'); el.style.setProperty('--wk-op', String(lk.op / 100)); } if (lk.hd === 0) el.classList.add('wk-nohead'); if (lk.sc) el.style.setProperty('--wk-sc', String(lk.sc / 100));
  }
  function mount(k) {
    const el = $('wkWidget' + k.slice(2)); if (!el) return; const item = libItem(state.wk.slots[k]);
    unmount(k); if (!item) { el.innerHTML = ''; return; }
    inst[k] = {el, offs: [], timers: [], sig: sigOf(k), ref: item};
    const w = mk('div', 'w2-inner wk-inner'), head = mk('div', 'pw-head panel-head'); head.append(mk('span', '', '// ' + item.name.toUpperCase()), mk('span', 'panel-code', item.kind === 'code' ? 'CODE' : 'BLOCKS'));
    const body = mk('div', 'wk-body'); w.append(head, body); el.innerHTML = ''; el.append(w); applyLook(el, item);
    if (item.kind === 'code') drawCode(k, item, body); else drawBlocks(k, item, body);
  }
  function preview(container, item, key) {   // the editor: the same drawing as on the desktop, into any element (null = stop). part 35: key = one of several previews at once (template gallery)
    key = key || 'prev'; unmount(key); if (!container || !item) return;
    inst[key] = {el: container, offs: [], timers: [], sig: ''};
    const w = mk('div', 'w2-inner wk-inner'), head = mk('div', 'pw-head panel-head'); head.append(mk('span', '', '// ' + String(item.name || '').toUpperCase()), mk('span', 'panel-code', item.kind === 'code' ? 'CODE' : 'BLOCKS'));
    const body = mk('div', 'wk-body'); w.append(head, body); container.innerHTML = ''; container.append(w); applyLook(container, item);
    if (item.kind === 'code') drawCode(key, item, body); else drawBlocks(key, item, body);
  }
  function stopPreviews(prefix) { Object.keys(inst).filter(k => k.startsWith(prefix)).forEach(unmount); }
  /* part 37: put the Workshop slots into the four corners (two left, two right of the clock) by MEASURING where they really are: the fixed numbers of part 34 depended on the screen and sometimes landed on the clock.
     only = true: only a slot that still has its factory place is moved (a widget the user placed himself stays where he put it) */
  const FACTORY = {wk1: [-5, -4], wk2: [5, -4], wk3: [-5, -1], wk4: [5, -1]};
  function tidy(keys, only) {
    const W_ = innerWidth, H_ = innerHeight; let n = 0;
    (keys || SLOTS).forEach(k => {
      const el = $('wkWidget' + k.slice(2)), o = state.offsets && state.offsets[k]; if (!el || !Array.isArray(o)) return;
      if (only && !(o[0] === FACTORY[k][0] && o[1] === FACTORY[k][1])) return;
      const was = el.classList.contains('hidden-element'); if (was) el.classList.remove('hidden-element');
      const r = el.getBoundingClientRect(); if (was) el.classList.add('hidden-element'); if (!r.width || !r.height) return;
      const i = SLOTS.indexOf(k), right = i % 2 === 1, row = i >> 1, gap = Math.max(8, H_ * 0.012), g = $('bottomGrid'), gr = g && g.getBoundingClientRect(), floor = gr && gr.height > 20 && gr.top > H_ * 0.4 ? gr.top - 8 : H_ - 12;   // the two rows must end above the bottom row of panels
      const top0 = Math.max(H_ * 0.03, Math.min(H_ * 0.075, floor - 2 * r.height - gap));
      const tx = right ? W_ - W_ * 0.025 - r.width : W_ * 0.025, ty = top0 + row * (r.height + gap);
      state.offsets[k] = [Math.round((o[0] + (tx - r.left) / W_ * 100) * 10) / 10, Math.round((o[1] + (ty - r.top) / H_ * 100) * 10) / 10]; n++;
    });
    if (n) { try { if (typeof applyOffsets === 'function') applyOffsets(); } catch (_) {} }
    return n;
  }
  function syncAll() {
    if (!state.wk) return;
    SLOTS.forEach(k => {
      const want = !!state.wk.slots[k] && !(state.hidden && state.hidden[k]), I = inst[k];
      if (!want) { if (I) unmount(k); return; }
      if (!I || I.ref !== libItem(state.wk.slots[k]) || I.sig !== sigOf(k)) mount(k);
    });
  }
  setInterval(syncAll, 1000);
  document.addEventListener('yd-state', syncAll);

  /* ---------------- the library: ids, export / import ---------------- */
  const newId = () => 'w' + Date.now().toString(36) + Math.random().toString(36).slice(2, 6);
  const b64 = s => { const u = new TextEncoder().encode(s); let b = ''; u.forEach(x => { b += String.fromCharCode(x); }); return btoa(b); };
  const unb64 = s => { const b = atob(s), u = new Uint8Array(b.length); for (let i = 0; i < b.length; i++) u[i] = b.charCodeAt(i); return new TextDecoder().decode(u); };
  function cleanItem(it, keepOk) {   // a library item from anything
    if (!it || typeof it !== 'object') return null;
    const o = {id: typeof it.id === 'string' && /^[A-Za-z0-9_-]{1,24}$/.test(it.id) ? it.id : newId(), name: S(it.name, 40).trim() || L('Мій віджет', 'My widget'), kind: it.kind === 'code' ? 'code' : 'blocks', au: it.au ? 1 : 0, ok: keepOk && Array.isArray(it.ok) ? it.ok.filter(p => PERMS.includes(p)) : []};   // au = made by the user himself: what it needs is granted by itself
    if (o.kind === 'code') { const c = it.code && typeof it.code === 'object' ? it.code : {}; o.code = {html: S(c.html, 60000), css: S(c.css, 60000), js: S(c.js, 60000)}; o.need = (Array.isArray(it.need) ? it.need : []).filter(p => PERMS.includes(p)).filter((p, i, a) => a.indexOf(p) === i); }
    else o.spec = cleanSpec(it.spec);
    const lk = cleanLook(it.look); if (Object.keys(lk).length) o.look = lk;
    return o;
  }
  const exportText = item => 'YDW1:' + b64(JSON.stringify({v: 1, name: item.name, kind: item.kind, spec: item.kind === 'blocks' ? cleanSpec(item.spec) : undefined, look: item.look && Object.keys(cleanLook(item.look)).length ? cleanLook(item.look) : undefined, code: item.kind === 'code' ? item.code : undefined, need: item.kind === 'code' ? item.need || needOf(item).need : undefined}));
  function importText(text) {   // -> {item} (nothing granted yet) or {err}
    try {
      let t = String(text || '').trim(); if (t.length > 300000) return {err: 'big'};
      if (t.startsWith('YDW1:')) t = unb64(t.slice(5).replace(/\s+/g, '')); else if (!t.startsWith('{')) return {err: 'format'};
      const j = JSON.parse(t); if (!j || typeof j !== 'object' || (j.kind !== 'blocks' && j.kind !== 'code')) return {err: 'format'};
      const item = cleanItem({name: j.name, kind: j.kind, spec: j.spec, code: j.code, need: j.need, look: j.look}, false); item.id = newId();
      return {item, info: needOf(item)};
    } catch (_) { return {err: 'format'}; }
  }

  window.ydWk = {tidy, cleanLook, applyLook, SLIDERS, stopPreviews, hs, mergeSpecs, wkSeek, wkVol, CH, CHM, ACT, PERMS, PERM_NAME, FMTS, SLOTS, BT, TONES, cleanSpec, cleanItem, cleanBlock, needOf, granted, exportText, importText, newId, mount, unmount, preview, syncAll, fmt, tokens, get, sub, setV, chInfo, instances: inst, frames, users: () => Object.assign({}, users)};
})();
