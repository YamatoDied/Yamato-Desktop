/* wd6.js - Yamato 2.0 (stage 2.5): the everyday widgets in the new look. TIMER (stopwatch, pomodoro), TASKS, CALCULATOR, PROGRESS, NOTES.
   Like the squares (sq2.js): one layout for every block size (data-z), drawn for exactly that size in px; the styles are in wd6.css.
   A widget is {sig: what its HTML depends on, html(z), paint(box): what changes every second, click(action, element)}. window.ydW6 = {draw(key), cards(root), opts(key, box)}.
   The logic stays where it was: timer.js, daily.js, calc.js, script.js (the note). */
(function () {
  'use strict';
  if (typeof state === 'undefined' || !window.ydSq) return;
  const $ = id => document.getElementById(id), L = (u, e) => state.uiLang !== 'EN' ? u : e, V = {}, {scale, busy} = ydSq;
  const esc = s => String(s).replace(/[&<>"']/g, c => ({'&': '&amp;', '<': '&lt;', '>': '&gt;', '"': '&quot;', "'": '&#39;'}[c]));
  const svg = d => '<svg viewBox="0 0 24 24" aria-hidden="true"><path d="' + d + '"/></svg>';
  const I = {copy: svg('M9 9h10v11H9zM15 9V4H5v11h4'), play: svg('M8 5.5v13l11-6.5z'), pause: svg('M8 6v12M16 6v12'), reset: svg('M5 12a7 7 0 1 0 2.2-5.1M5 4.5V8h3.5'), plus: svg('M12 6v12M6 12h12'), minus: svg('M6 12h12'), lap: svg('M7 4v16M7 5h10l-2.5 3.5L17 12H7'), sw: svg('M12 21a7.5 7.5 0 1 0 0-15 7.5 7.5 0 0 0 0 15zM12 10v3.5M9.5 3h5M18 6l1.5 1.5'), tm: svg('M7 3.5h10M7 20.5h10M8 3.5c0 5 8 5.500 8 8.500s-8 3.500-8 8.500M16 3.500c0 5-8 5.500-8 8.500s8 3.500 8 8.500'), pen: svg('M5 19l1-4L16.500 4.500l3 3L9 18zM14 7l3 3')};
  const btn = (a, icon, tip, c) => '<button type="button" class="w6-b' + (c ? ' ' + c : '') + '" data-a="' + a + '" title="' + esc(tip) + '" aria-label="' + esc(tip) + '">' + icon + '</button>';
  const head = (name, right) => '<div class="sq-head"><span>' + esc(name) + '</span>' + (right || '') + '</div>';

  function draw(k, force) {
    const v = V[k]; if (!v || state.hidden[k] || v.hold) return;
    const q = scale(v.el); if (!q) return;
    const z = v.el.dataset.z, s = q + state.uiLang + '|' + v.sig();
    if (force || s !== v.s) { v.s = s; v.box.dataset.z = z; v.html(z, v.box); }
    if (v.paint) v.paint(v.box, z);
  }
  function add(k, v) {
    v.el = $(elementIds[k]); if (!v.el) return;
    v.el.classList.add('w6'); if (!v.el.classList.contains('panel')) v.el.classList.add('sq-widget');
    v.box = document.createElement('div'); v.box.className = (v.raw ? 'w6-raw ' : 'sq-in ') + 'w6-in w6-' + k; v.el.append(v.box); V[k] = v;
    v.el.addEventListener('click', e => { const b = e.target.closest('[data-a]'); if (!b || busy()) return; e.stopPropagation(); v.click(b.dataset.a, b, e); draw(k); });
    if (v.wire) v.wire(v.el);
    draw(k);
  }
  const keep = k => { try { save(); } catch (_) {} draw(k); };

  /* ================= TIMER ================= */
  const laps = [];
  add('timer', {
    sig() { const T = state.timer; return [T.subMode, T.mode, T.quick.join(), T.pm.on, laps.length, T.bar, T.total <= 60].join(); },
    html(z, box) {
      const T = state.timer, sw = T.subMode === 'sw', run = T.mode === 'run', idle = T.mode === 'idle', big = z !== '1x1';
      const go = btn('go', run ? I.pause : I.play, run ? L('Пауза', 'Pause') : L('Старт', 'Start'), 'w6-go');
      const ctl = sw ? btn('reset', I.reset, L('Скинути', 'Reset')) + go + btn('lap', I.lap, L('Коло', 'Lap'))
        : idle ? btn('-60', I.minus, L('Хвилина менше', 'A minute less')) + go + btn('+60', I.plus, L('Хвилина більше', 'A minute more'))
          : btn('reset', I.reset, L('Скинути', 'Reset')) + go + btn('+60', '<i>+1</i>', L('Ще хвилина', 'One more minute'));
      const side = sw ? '<div class="w6-laps">' + (laps.length ? laps.slice(-12).map((x, i, a) => { const n = laps.length - a.length + i; return '<div><span>' + (n + 1) + '</span><b>' + twFmt(x - (n ? laps[n - 1] : 0)) + '</b><em>' + twFmt(x) + '</em></div>'; }).reverse().join('') : '<small>' + L('Прапорець записує коло', 'The flag saves a lap') + '</small>') + '</div>'
        : '<div class="w6-q">' + T.quick.map(m => '<button type="button" data-a="q" data-m="' + m + '"><b>' + m + '</b> ' + L('хв', 'min') + '</button>').join('') + '</div>' +
          '<button type="button" class="w6-pm' + (T.pm.on ? ' on' : '') + '" data-a="pm" title="' + L('Робота, перерва, знову робота', 'Focus, a break, focus again') + '">' + L('Помодоро', 'Pomodoro') + '<u></u><u></u><u></u><u></u></button>';
      box.innerHTML = head(sw ? L('Секундомір', 'Stopwatch') : L('Таймер', 'Timer'), btn('sw', sw ? I.tm : I.sw, sw ? L('Таймер', 'Timer') : L('Секундомір', 'Stopwatch'), 'w6-s')) +
        '<div class="w6-m"><div class="w6-dial" data-a="dial">' + (T.bar === false ? '' : '<svg viewBox="0 0 100 100" aria-hidden="true"><circle cx="50" cy="50" r="47"/><circle class="w6-v" cx="50" cy="50" r="47" pathLength="100"/></svg>') + '<b></b><small></small></div>' +
        '<div class="w6-side">' + (big ? side : '') + '<div class="w6-c">' + ctl + '</div></div></div>';
    },
    paint(box) {
      const T = state.timer, sw = T.subMode === 'sw', left = twLeft(), s = twFmt(left), P = T.pm, ring = box.querySelector('.w6-v');
      const p = sw ? left % 60 / 60 : T.mode === 'done' ? 1 : T.total ? left / T.total : 0;
      const at = () => new Date(T.endAt).toLocaleTimeString(state.uiLang !== 'EN' ? 'uk-UA' : 'en-GB', {hour: '2-digit', minute: '2-digit'});
      const step = P.on && !sw && T.mode !== 'idle' ? P.n % 2 ? L('Перерва', 'Break') : L('Робота', 'Focus') : '';
      const sub = T.mode === 'done' ? L('Час вийшов', 'Time is up') : T.mode === 'pause' ? L('Пауза', 'Paused') : T.mode === 'run' && !sw && T.end !== false ? (step ? step + ' ' : '') + L('до ', 'until ') + at() : step;
      const b = box.querySelector('.w6-dial b'), m = box.querySelector('.w6-dial small');
      if (b.textContent !== s) b.textContent = s; b.classList.toggle('lg', s.length > 5); if (m.textContent !== sub) m.textContent = sub;
      if (ring) { ring.style.strokeDasharray = (p * 100).toFixed(2) + ' 200'; ring.style.opacity = p ? '' : 0; }
      const w = V.timer.el; w.classList.toggle('is-run', T.mode === 'run'); w.classList.toggle('is-done', T.mode === 'done'); w.classList.toggle('w6-rest', P.on && P.n % 2 === 1 && T.mode === 'run');
      w.classList.toggle('ring', T.ring !== false && T.mode === 'done' && Date.now() < T.endAt + 30000);
      box.querySelectorAll('.w6-pm u').forEach((u, i) => u.classList.toggle('on', P.on && T.mode !== 'idle' && i <= P.n >> 1));
    },
    click(a, b) {
      const T = state.timer;
      if (a === 'sw') { T.subMode = T.subMode === 'sw' ? 'tm' : 'sw'; laps.length = 0; twReset(); }
      else if (a === 'dial') { if (T.mode === 'done') twReset(); else twToggle(); }
      else if (a === 'go') twToggle();
      else if (a === 'reset') { laps.length = 0; twReset(); }
      else if (a === 'lap') { if (T.mode === 'run') laps.push(twLeft()); }
      else if (a === 'q') twSet(b.dataset.m * 60, true);
      else if (a === 'pm') { T.pm.on = !T.pm.on; T.pm.n = 0; if (T.pm.on && T.mode === 'idle' && T.total < 600) T.total = T.left = T.pm.f = 1500; twCommit(); }
      else turn(+a);
    },
    wire(el) { el.addEventListener('wheel', e => { if (!e.target.closest('.w6-dial') || busy() || state.timer.mode !== 'idle' || state.timer.subMode === 'sw') return; e.preventDefault(); turn(e.deltaY < 0 ? 60 : -60); }, {passive: false}); }
  });
  function turn(d) { const T = state.timer; if (T.mode === 'idle') { d = Math.max(60, T.total + d) - T.total; if (!d) return; } twAdd(d); }

  /* ================= TASKS ================= */
  const REP = () => ({d: L('Щодня', 'Daily'), w: L('Щотижня', 'Weekly'), m: L('Щомісяця', 'Monthly'), o: L('Один раз', 'Once')});
  let rep = 'd';
  add('daily', {
    sig() { const D = state.daily; return dyDayKey() + D.hd + D.sr + D.st + D.tasks.map(x => x.id + x.name + (dyDone(x) ? 1 : 0) + x.rep + x.dow + x.dom + x.due).join('|'); },
    html(z, box) {
      const D = state.daily, all = D.tasks.length, n = D.tasks.filter(dyDone).length, daily = D.tasks.filter(x => x.rep === 'd'), st = D.sr ? D.st + (daily.length && daily.every(dyDone) ? 1 : 0) : 0;
      const list = D.tasks.filter(x => !(D.hd && dyDone(x))).sort((a, b) => dyDone(a) - dyDone(b)), days = st % 10 === 1 && st % 100 !== 11 ? 'день' : st % 10 > 1 && st % 10 < 5 && (st % 100 < 10 || st % 100 > 20) ? 'дні' : 'днів';
      const row = x => { const s = dySub(x), tip = x.rep === 'd' ? '' : s.txt.split(' · ').slice(1).join(' · '); return '<div class="sq-it' + (dyDone(x) ? ' sq-done' : '') + '"><button type="button" class="sq-ck" data-a="ck" data-id="' + esc(x.id) + '" aria-label="' + L('Готово', 'Done') + '"></button><span class="sq-tx">' + esc(x.name) + (tip ? '<small class="' + (s.late ? 'sq-late' : '') + '">' + esc(tip) + '</small>' : '') + '</span><button type="button" class="sq-rdel" data-a="del" data-id="' + esc(x.id) + '" aria-label="' + L('Видалити', 'Delete') + '">×</button></div>'; };
      const ring = '<div class="w6-dial w6-n"><svg viewBox="0 0 100 100" aria-hidden="true"><circle cx="50" cy="50" r="46"/><circle class="w6-v" cx="50" cy="50" r="46" pathLength="100" style="stroke-dasharray:' + (all ? n / all * 100 : 0).toFixed(1) + ' 200' + (n ? '' : ';opacity:0') + '"/></svg><b>' + n + '<i>/' + all + '</i></b></div>';
      box.innerHTML = head(L('Задачі', 'Tasks'), btn('add', '+', L('Додати задачу', 'Add a task'), 'sq-radd')) + '<div class="w6-m"><div class="w6-top">' + ring + (st ? '<div class="w6-st"><b>' + st + '</b><small>' + L(days + ' поспіль', st === 1 ? 'day in a row' : 'days in a row') + '</small></div>' : '') + '</div>' +
        '<div class="w6-list">' + (list.length ? list.map(row).join('') : '<div class="sq-empty">' + (all ? L('Усе зроблено ✓', 'All done ✓') : L('Натисни +, щоб додати', 'Press + to add one')) + '</div>') + '</div></div>';
    },
    click(a, b) {
      const id = b.dataset.id;
      if (a === 'add') form(); else if (a === 'x') shut(); else if (a === 'ok') ok();
      else if (a === 'rep') { rep = b.dataset.r; b.parentElement.querySelectorAll('button').forEach(x => x.classList.toggle('on', x === b)); V.daily.box.querySelector('input').focus({preventScroll: true}); }
      else if (a === 'del') dyRemove(id);
      else if (a === 'ck') { const it = b.closest('.sq-it'); if (it.classList.contains('sq-done')) { dyToggle(id); return; } it.classList.add('sq-done', 'sq-pulse'); V.daily.hold = 1; setTimeout(() => { V.daily.hold = 0; dyToggle(id); }, 380); }   // the tick plays first
    }
  });
  function shut() { V.daily.hold = 0; draw('daily', true); }
  function form() {   // a new task right on the desktop (the same form as the reminders)
    const v = V.daily, R = REP(); v.hold = 1;
    v.box.innerHTML = '<div class="sq-rform w6-form">' + head(L('Нова задача', 'New task'), '<button type="button" class="sq-rx" data-a="x" aria-label="' + L('Закрити', 'Close') + '">×</button>') + '<input class="sq-rin" maxlength="40" autocomplete="off" spellcheck="false" placeholder="' + L('Що зробити?', 'What to do?') + '"><div class="sq-rdates">' +
      Object.keys(R).map(r => '<button type="button" data-a="rep" data-r="' + r + '" class="' + (r === rep ? 'on' : '') + '">' + R[r] + '</button>').join('') + '</div><button type="button" class="sq-rok" data-a="ok">' + L('Додати', 'Add') + '</button></div>';
    const i = v.box.querySelector('input'); setTimeout(() => i.focus({preventScroll: true}), 30);
    i.onkeydown = e => { if (e.key === 'Enter') { e.preventDefault(); ok(); } else if (e.key === 'Escape') { e.preventDefault(); e.stopPropagation(); shut(); } };
    setTimeout(() => { if (i.isConnected && !i.value) shut(); }, 60000);
  }
  function ok() { const i = V.daily.box.querySelector('input'); if (!i.value.trim()) { i.focus(); return; } V.daily.hold = 0; if (!dyAdd(i.value, rep)) { if (typeof toast === 'function') toast(t('dyMax').replace('{n}', DY_MAX)); shut(); } }

  /* ================= CALCULATOR ================= */
  const KEYS = ['C', '(', ')', '÷', '7', '8', '9', '×', '4', '5', '6', '−', '1', '2', '3', '+', '0', ',', '%', '='];
  let sum = '', fresh = false;   // fresh = the line holds a result: a digit starts anew, an operation goes on with it
  const nice = v => { const s = String(v); return /e/.test(s) ? s.replace('.', ',') : s.replace(/^(-?\d+)(?:\.(\d+))?$/, (m, a, b) => a.replace(/\B(?=(\d{3})+$)/g, ' ') + (b ? ',' + b : '')); };
  add('calc', {
    sig: () => JSON.stringify(state.calc.h) + state.calc.hs,
    html(z, box) {
      const was = document.activeElement === box.querySelector('input'), h = state.calc.hs ? state.calc.h : [];
      box.innerHTML = head(L('Калькулятор', 'Calculator'), btn('copy', I.copy, L('Копіювати результат', 'Copy the result'), 'w6-s')) +
        '<div class="w6-m"><div class="w6-out"><div class="w6-h">' + h.map((x, i) => '<button type="button" data-a="h" data-i="' + i + '"><span>' + esc(x[0]) + '</span><b>= ' + esc(x[1]) + '</b></button>').join('') + '</div><input class="w6-sum" inputmode="none" autocomplete="off" spellcheck="false" maxlength="60" placeholder="0" aria-label="' + L('Приклад', 'Sum') + '"><div class="w6-res"></div></div>' +
        '<div class="w6-keys">' + KEYS.map(k => '<button type="button" data-a="k" data-k="' + k + '" class="' + (/[÷×−+]/.test(k) ? 'op' : k === '=' ? 'eq' : /[C()%]/.test(k) ? 'fn' : '') + '">' + k + '</button>').join('') + '</div></div>';
      const i = box.querySelector('input'); i.value = sum; if (was) i.focus({preventScroll: true});
      i.oninput = () => { sum = i.value; fresh = false; live(); };
      i.onkeydown = e => { if (e.key === 'Enter' || e.key === '=') { e.preventDefault(); press('='); } else if (e.key === 'Escape') { e.preventDefault(); e.stopPropagation(); press('C'); } else if (fresh && /^[\d.,(]$/.test(e.key)) { sum = i.value = ''; fresh = false; } };
      live();
    },
    click(a, b) {
      if (a === 'k') press(b.dataset.k);
      else if (a === 'h') { const x = state.calc.h[+b.dataset.i]; if (x) { sum += (fresh || !sum ? '' : /[\d)%]$/.test(sum) ? ' + ' : '') + x[1]; if (fresh) sum = x[1]; fresh = false; show(); } }
      else if (a === 'copy') copy();
    }
  });
  function result() { const v = calcEval(sum); return Number.isFinite(v) ? nice(v) : ''; }
  function live() { const r = V.calc.box.querySelector('.w6-res'), s = result(); if (r) r.textContent = s && !fresh && s !== sum.trim() ? '= ' + s : ''; }
  function show() { const i = V.calc.box.querySelector('input'); if (i) { i.value = sum; i.scrollLeft = 1e5; } live(); }
  function copy() { const s = (result() || sum).replace(/ /g, ''); if (!s) return; const ok = () => { if (typeof toast === 'function') toast(L('Скопійовано: ', 'Copied: ') + s); }; navigator.clipboard.writeText(s).then(ok, () => { const i = document.createElement('input'); i.value = s; document.body.append(i); i.select(); if (document.execCommand('copy')) ok(); i.remove(); }); }
  function press(k) {
    if (k === 'C') { sum = fresh ? '' : sum.trimEnd().slice(0, -1).trimEnd(); fresh = false; }   // one character back; held = everything (wire below)
    else if (k === '=') {
      const r = result(); if (!r) return; const s = sum.trim();
      if (s !== r && !fresh) { const C = state.calc; C.h = [[s, r]].concat(C.h.filter(x => x[0] !== s)).slice(0, 12); sum = r; fresh = true; if (C.cp) copy(); keep('calc'); } else fresh = true;
    } else {
      const op = /[÷×−+]/.test(k); if (fresh && !op && k !== '%') sum = ''; fresh = false;
      if (op) { sum = sum.trimEnd().replace(/\s*[÷×−+]$/, ''); if (!sum && k !== '−') return; sum += sum ? ' ' + k + ' ' : k; } else if (sum.length < 60) sum += k;
    }
    show();
  }
  { let t0 = 0; const c = V.calc && V.calc.el; if (c) { c.addEventListener('pointerdown', e => { if (e.target.closest('[data-k="C"]')) t0 = setTimeout(() => { sum = ''; fresh = false; show(); }, 450); }); ['pointerup', 'pointerleave'].forEach(n => c.addEventListener(n, () => clearTimeout(t0))); } }

  /* ================= PROGRESS: how much of the day, week, month and year has gone ================= */
  const RG = {};
  add('progressPanel', {
    raw: 1, sig: () => JSON.stringify(state.prg),
    html(z, box) {
      const P = state.prg; box.classList.add('sq-rings'); box.classList.toggle('w6-nol', !P.l); ydSq.rings(box, RG, P.w ? L('роботи', 'of work') : 0);
      if (P.w) { const e = box.querySelector('.sq-leg em'); e.textContent = z === '1x1' ? L('Р', 'W') : L('Робочий день', 'Working day'); }
    },
    paint() {
      const v = ydSq.ringsVals(), P = state.prg;
      if (P.w) { const n = new Date(), a = new Date(n.getFullYear(), n.getMonth(), n.getDate(), P.a), b = new Date(n.getFullYear(), n.getMonth(), n.getDate(), P.b); v[0] = [Math.max(0, Math.min(100, (n - a) / (b - a) * 100)), Math.max(0, b - Math.max(a, n))]; }
      ydSq.ringsPaint(RG, v);
    }, click() {}
  });

  /* ================= NOTES: pages, writing right on the desktop, boxes that can be ticked =================
     The text itself (#noteDisplay, the formatting, the big editor behind the pencil) is the old one: script.js and notefmt.js */
  const np = $('notesPanel'), nd = $('noteDisplay'); let area = null;
  const N = () => state.nts;
  function store() { N().l[N().i] = state.note; }
  function page(i) { const s = N(); store(); if (!s.l[s.i].trim() && s.l.length > 1) { s.l.splice(s.i, 1); if (i > s.i) i--; } if (i >= s.l.length && s.l.length < 9) s.l.push(''); s.i = Math.max(0, Math.min(s.l.length - 1, i)); state.note = s.l[s.i]; setNoteText(); keep('notesPanel'); }
  function write() {
    if (area || busy() || document.body.classList.contains('sheet-open')) return;
    area = document.createElement('textarea'); area.className = 'w6-ta'; area.maxLength = NOTE_MAX; area.spellcheck = false; area.value = state.note || ''; area.placeholder = L('Пиши тут…', 'Write here…'); area.style.fontSize = getComputedStyle(nd).fontSize;
    nd.after(area); np.classList.add('w6-wr'); area.focus({preventScroll: true}); area.setSelectionRange(area.value.length, area.value.length);
    area.oninput = () => { state.note = area.value; store(); clearTimeout(area.t); area.t = setTimeout(save, 500); };
    area.onkeydown = e => { e.stopPropagation(); if (e.key === 'Escape') { e.preventDefault(); wrote(); } };
    area.onblur = wrote;
  }
  function wrote() { const a = area; if (!a) return; area = null; clearTimeout(a.t); state.note = a.value; store(); a.remove(); np.classList.remove('w6-wr'); setNoteText(); keep('notesPanel'); }
  if (np && nd) {
    window.ydNoteTicks = function () {   // script.js calls it after every redraw of the text: the boxes become buttons
      if (nd.innerHTML && !nd.querySelector('.w6-ck') && /[☐☑]/.test(nd.textContent)) { let n = 0; nd.innerHTML = nd.innerHTML.replace(/[☐☑]/g, c => '<button type="button" class="w6-ck' + (c === '☑' ? ' on' : '') + '" data-n="' + n++ + '"></button>'); }
    };
    const pg = document.createElement('span'); pg.className = 'w6-pg'; np.querySelector('.panel-head-r').prepend(pg);
    np.addEventListener('click', e => {
      if (busy()) return; const c = e.target.closest('.w6-ck'), p = e.target.closest('[data-p]');
      if (c) { e.stopPropagation(); let n = -1; state.note = state.note.replace(/[☐☑]/g, x => ++n === +c.dataset.n ? x === '☐' ? '☑' : '☐' : x); store(); setNoteText(); try { save(); } catch (_) {} }
      else if (p) { e.stopPropagation(); wrote(); page(+p.dataset.p); }
      else if (N().ed && e.target.closest('#noteDisplay') && !String(getSelection())) { e.stopPropagation(); write(); }
    });
    V.notesPanel = {el: np, box: pg, sig: () => [N().i, N().l.length, N().pp].join(), html(z, b) {
      const s = N(); b.innerHTML = (s.l.length > 1 ? s.l.map((_, i) => '<button type="button" data-p="' + i + '" class="' + (i === s.i ? 'on' : '') + '" aria-label="' + (i + 1) + '"></button>').join('') : '') + (s.l.length < 9 ? '<button type="button" class="w6-new" data-p="' + s.l.length + '" title="' + L('Нова сторінка', 'New page') + '">+</button>' : '');
      np.dataset.pp = s.pp;
    }};
    np.classList.add('w6-notes'); ydNoteTicks(); draw('notesPanel');
  }

  /* ================= the settings ================= */
  function cards(root) {
    const T = state.timer; let c = w2Card(L('Таймер', 'Timer'), L('Таймер, секундомір і помодоро. Коліщатко миші над циферблатом міняє час, клік запускає.', 'Timer, stopwatch and pomodoro. The mouse wheel over the dial changes the time, a click starts it.')), b;
    w2Inst(c, 'timer'); b = w2El('div', 'w2-box'); c.append(b);
    const q = w2El('label', 'ex-field', '<span>' + L('Швидкі кнопки, хвилини', 'Quick buttons, minutes') + '</span><input class="ex-input" type="text" maxlength="40" autocomplete="off" spellcheck="false">'), qi = q.querySelector('input');
    qi.onchange = () => { const v = twParseQuick(qi.value); state.timer.quick = v.length ? v : defaults.timer.quick.slice(); twCommit(); }; W2S.push(() => { if (document.activeElement !== qi) qi.value = state.timer.quick.join(', '); }); b.append(q);
    const sw = (k, n, s, f) => w2Sw(b, n, s, () => state.timer[k] !== false ? 1 : 0, v => { state.timer[k] = !!v; if (f) f(); draw('timer', true); });
    sw('end', L('О котрій закінчиться', 'When it ends'), L('Під часом, поки таймер іде', 'Under the time while the timer runs'));
    sw('ring', L('Світитися, коли час вийшов', 'Glow when the time is up'), '');
    sw('bar', L('Кільце навколо часу', 'The ring around the time'), '');
    sw('sound', L('Звук', 'Sound'), '');
    w2Range(b, L('Гучність', 'Volume'), 0, 100, 5, () => state.timer.vol, v => { state.timer.vol = v; }, v => v + '%');
    w2Seg(b, L('Сигнал', 'Signal'), [L('Короткий', 'Short'), L('Середній', 'Medium'), L('Довгий', 'Long')], () => [1, 2, 4].indexOf(state.timer.beeps), i => { state.timer.beeps = [1, 2, 4][i]; twAlarm(); }); root.append(c);
    c = w2Card(L('Калькулятор', 'Calculator'), L('Рахує, поки пишеш. Відсотки як на телефоні: 200 + 10% = 220. «C» стирає знак, довге натискання стирає все.', 'Counts while you type. Percent like on a phone: 200 + 10% = 220. "C" deletes a character, hold it to clear all.'));
    w2Inst(c, 'calc'); b = w2El('div', 'w2-box'); c.append(b);
    w2Sw(b, L('Показувати історію', 'Show the history'), L('На плитці від 2×1', 'On a tile of 2×1 and bigger'), () => state.calc.hs ? 1 : 0, v => { state.calc.hs = !!v; draw('calc', true); });
    w2Sw(b, L('Копіювати результат', 'Copy the result'), L('Одразу після «=»', 'Right after "="'), () => state.calc.cp ? 1 : 0, v => { state.calc.cp = !!v; }); root.append(c);
  }
  function opts(k, b) {   // more switches for the cards that widgets2.js builds
    if (k === 'notesPanel') {
      w2Sw(b, L('Писати по кліку', 'Write with a click'), L('Клік по тексту прямо на столі', 'A click on the text right on the desktop'), () => state.nts.ed ? 1 : 0, v => { state.nts.ed = !!v; });
      w2Seg(b, L('Папір', 'Paper'), [L('Скло', 'Glass'), L('Жовтий', 'Yellow'), L('Рожевий', 'Pink'), L('Синій', 'Blue'), L('Зелений', 'Green')], () => state.nts.pp, i => { state.nts.pp = i; draw('notesPanel', true); });
    } else if (k === 'aiPanel') {
      w2Sw(b, L('Вітання', 'Greeting'), L('День і дата, поки немає відповіді', 'The day and the date while there is no answer'), () => state.aiw.g ? 1 : 0, v => { state.aiw.g = !!v; aiLook(); });
      w2Sw(b, L('Кубик', 'The dice'), L('Випадковий вигляд столу одним кліком', 'A random look of the desktop with one click'), () => state.aiw.d ? 1 : 0, v => { state.aiw.d = !!v; aiLook(); });
    } else if (k === 'progressPanel') {
      const P = state.prg;
      w2Sw(b, L('Скільки лишилось', 'What is left'), L('На плитці від 2×1', 'On a tile of 2×1 and bigger'), () => state.prg.l ? 1 : 0, v => { state.prg.l = !!v; draw(k, true); });
      w2Sw(b, L('Робочий день замість доби', 'The working day, not the whole day'), '', () => state.prg.w ? 1 : 0, v => { state.prg.w = !!v; draw(k, true); });
      w2Range(b, L('Початок роботи', 'Work starts'), 0, 23, 1, () => state.prg.a, v => { state.prg.a = v; if (state.prg.b <= v) state.prg.b = v + 1; draw(k, true); }, v => v + ':00');
      w2Range(b, L('Кінець роботи', 'Work ends'), 1, 24, 1, () => state.prg.b, v => { state.prg.b = v; if (state.prg.a >= v) state.prg.a = v - 1; draw(k, true); }, v => v + ':00');
    }
  }
  const aiLook = () => { const a = $('aiPanel'); if (a) { a.classList.toggle('w6-nog', !state.aiw.g); a.classList.toggle('w6-nod', !state.aiw.d); } };
  aiLook(); window.ydW6 = {draw, cards, opts};
  const all = () => Object.keys(V).forEach(k => draw(k));
  setInterval(() => { if (!document.hidden) all(); }, 1000);
  document.addEventListener('yd-state', () => { setNoteText(); aiLook(); Object.keys(V).forEach(k => draw(k, true)); });
  if (typeof w2Build === 'function' && $('w2Root') && $('w2Root').childElementCount) try { w2Build(); } catch (_) {}
})();
