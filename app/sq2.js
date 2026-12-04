/* sq2.js - Yamato 2.0: the small SQUARE widgets (agreed idea: "like Familiar"). Six of them, all 200 x 200 by default:
   - cal   CALENDAR: the month, today in an accent circle, a dot on days with an open reminder; ‹ › other months (back to today after a minute / click on the year)
   - rem   REMINDERS: open count + a short list, the ring ticks one off. Added / removed in Settings -> Widgets
   - face  CLOCK FACE: a round analog dial (numerals, smooth second hand, date window)
   - rings COMPUTER: processor, memory, graphics, disk as four gauges (or, by choice, day / week / month / year as rings)
   - nowp  NOW PLAYING: the cover fills the tile, title / artist, a thin progress line, prev / play / next (the host's media session)
   - wxsq  WEATHER: big temperature, icon, the sky as the background (sun, night, clouds, rain, snow, storm). Data from weather.js
   state.sq = {cal, rem, face, v2} (sanitizeSq in script.js). They are normal widgets: move, resize (wresize.js), hide, tidy (simple2.js), widget family (yd15.css).
   HOME gets a card "Square widgets": switch each one + "Arrange" (a neat grid right of the big clock). */
(function () {
  'use strict';
  if (typeof state === 'undefined') return;
  const $ = id => document.getElementById(id), UA = () => state.uiLang !== 'EN', L = (u, e) => UA() ? u : e;
  const SEC = typeof SECONDARY !== 'undefined' && SECONDARY, HOST_ON = typeof HOST !== 'undefined' && !!HOST;
  const KEYS = ['face', 'cal', 'rings', 'wxsq', 'nowp', 'batr', 'act', 'rem'];
  const NAME = {face: ['Циферблат', 'Clock face'], cal: ['Календар', 'Calendar'], rings: ['Комп’ютер', 'Computer'], wxsq: ['Погода', 'Weather'], nowp: ['Зараз грає', 'Now playing'], batr: ['Батареї', 'Batteries'], act: ['Активність', 'Activity'], rem: ['Нагадування', 'Reminders']};
  const EL = {}; KEYS.forEach(k => { EL[k] = $(k + 'Widget'); });
  const esc = s => String(s).replace(/[&<>"']/g, c => ({'&': '&amp;', '<': '&lt;', '>': '&gt;', '"': '&quot;', "'": '&#39;'}[c]));
  const sq = () => { if (!state.sq || typeof state.sq !== 'object') state.sq = {}; const q = state.sq;
    if (!q.cal) q.cal = {mon: 1, dot: 1}; if (!q.rem) q.rem = {items: [], hd: 0}; if (!q.wxsq) q.wxsq = {f: 1, p: 1}; if (!q.face) q.face = {num: 1, sec: 1, date: 1}; if (!q.rings) q.rings = {m: 0}; if (!q.nowp) q.nowp = {c: 1, m: 1}; if (!q.act) q.act = {m: 0, w: 1, d: 1, c: {}}; return q; };
  const Z = el => el.dataset.z || '1x1';   // the layout of a tile, see scale()
  const pad = n => (n < 10 ? '0' : '') + n;
  const dkey = d => d.getFullYear() + '-' + pad(d.getMonth() + 1) + '-' + pad(d.getDate());
  const loc = () => UA() ? 'uk-UA' : 'en-GB';
  const fmt = (o, d) => { try { return new Intl.DateTimeFormat(loc(), o).format(d); } catch (_) { return ''; } };
  const busy = () => document.body.classList.contains('move-mode');   // while moving widgets a click must not do anything
  const shown = k => EL[k] && !(state.hidden && state.hidden[k]);
  const wgs = () => parseFloat(getComputedStyle(document.documentElement).getPropertyValue('--wgs')) || 1;
  function commit() { if (SEC) return; try { save(); } catch (_) {} sig = ''; tick(); if (remEd && remEd.day) remForm(remEd.el, remEd.day); if (typeof W2S !== 'undefined') W2S.forEach(f => { try { f(); } catch (_) {} }); }
  const SVG = 'http://www.w3.org/2000/svg';

  /* ================= CALENDAR ================= */
  let calOff = 0, calT = 0;
  function calNav(d) { calOff = d ? calOff + d : 0; clearTimeout(calT); if (calOff) calT = setTimeout(() => { calOff = 0; sig = ''; tick(); }, 60000); sig = ''; tick(); }
  function calMonth(base, nav) {
    const C = sq().cal, now = new Date(), y = base.getFullYear(), m = base.getMonth();
    const mon = C.mon !== 0, first = (base.getDay() + (mon ? 6 : 0)) % 7, days = new Date(y, m + 1, 0).getDate(), today = y === now.getFullYear() && m === now.getMonth() ? now.getDate() : -1;
    const dots = {}; if (C.dot !== 0) sq().rem.items.forEach(r => { if (!r.done && r.d && r.d.slice(0, 7) === y + '-' + pad(m + 1)) dots[+r.d.slice(8)] = 1; });
    let h = '<div class="sq-m"><div class="sq-head"><span>' + esc(fmt({month: 'long'}, base) || String(m + 1)) + '</span><span class="sq-nav">' + (nav ? '<button type="button" data-nav="-1" aria-label="' + L('Попередній місяць', 'Previous month') + '">‹</button>' : '') +
      '<span class="sq-sub sq-yr" data-nav="0">' + y + '</span>' + (nav ? '<button type="button" data-nav="1" aria-label="' + L('Наступний місяць', 'Next month') + '">›</button>' : '') + '</span></div><div class="sq-grid">';
    for (let i = 0; i < 7; i++) {
      const wd = new Date(2024, 0, (mon ? 1 : 7) + i);   // 1 Jan 2024 was a Monday, 7 Jan a Sunday
      h += '<span class="sq-wd' + (wd.getDay() % 6 === 0 ? ' sq-we' : '') + '">' + esc(fmt({weekday: 'narrow'}, wd) || '·') + '</span>';
    }
    for (let i = 0; i < first; i++) h += '<span></span>';
    for (let d = 1; d <= days; d++) {
      const dw = new Date(y, m, d).getDay();
      h += '<span class="sq-day' + (dw % 6 === 0 ? ' sq-we' : '') + (d === today ? ' sq-today' : '') + (dots[d] ? ' sq-dot' : '') + '" data-day="' + y + '-' + pad(m + 1) + '-' + pad(d) + '">' + d + '</span>';   // own prefix: .dot / .we already exist elsewhere
    }
    for (let i = first + days; i < 42; i++) h += '<span></span>';   // always 6 rows: the tile never jumps
    return h + '</div></div>';
  }
  function calRender(el) {
    const z = Z(el), now = new Date(), base = new Date(now.getFullYear(), now.getMonth() + calOff, 1), n = {'2x1': 3, '1x2': 4, '2x2': 3, '3x1': 3, '3x2': 9}[z];
    let h = calMonth(base, true);
    if (z === '3x1') h += calMonth(new Date(base.getFullYear(), base.getMonth() + 1, 1));
    if (n) {   // today + the next open reminders
      const nx = sq().rem.items.filter(r => !r.done && r.d && r.d >= dkey(now)).sort((a, b) => a.d < b.d ? -1 : 1).slice(0, n);
      h += '<div class="sq-ag"><div class="sq-ag-d"><span class="sq-sd-w">' + esc(fmt({weekday: 'long'}, now)) + '</span><b class="sq-sd-n">' + now.getDate() + '</b><span class="sq-sd-m">' + esc(fmt({month: 'long'}, now)) + '</span></div>' +
        (nx.length ? '<div class="sq-sd-list">' + nx.map(r => '<div><i></i><span>' + esc(r.t) + '</span><em>' + esc(due(r.d)[0]) + '</em></div>').join('') + '</div>' : '<div class="sq-sd-free">' + L('Нагадувань немає', 'No reminders') + '</div>') + '</div>';
    }
    el.innerHTML = '<div class="sq-in">' + h + '</div>';
    el.classList.toggle('sq-away', !!calOff);
  }
  if (EL.cal) EL.cal.addEventListener('click', e => {
    const b = e.target.closest('[data-nav]'), d = e.target.closest('[data-day]'); if (busy()) return;
    if (b) { e.stopPropagation(); calNav(+b.dataset.nav); } else if (d && !SEC) { e.stopPropagation(); remForm(EL.cal, d.dataset.day); } else remClick(e);
  });

  /* ================= REMINDERS ================= */
  function due(d) {
    if (!d) return ['', ''];
    const t = dkey(new Date()), tm = new Date(); tm.setDate(tm.getDate() + 1);
    if (d === t) return [L('сьогодні', 'today'), 'sq-now'];
    if (d === dkey(tm)) return [L('завтра', 'tomorrow'), ''];
    const s = fmt({day: 'numeric', month: 'short'}, new Date(+d.slice(0, 4), +d.slice(5, 7) - 1, +d.slice(8))) || d;
    return [s.replace(/\.$/, ''), d < t ? 'sq-late' : ''];
  }
  function remRow(r) {
    const [dt, dc] = due(r.done ? '' : r.d);
    return '<div class="sq-it' + (r.done ? ' sq-done' : '') + '" data-id="' + esc(r.id) + '"><button type="button" class="sq-ck" aria-label="' + L('Готово', 'Done') + '"></button><span class="sq-tx">' + esc(r.t) + '</span>' + (dt ? '<span class="sq-due ' + dc + '">' + esc(dt) + '</span>' : '') + (SEC ? '' : '<button type="button" class="sq-rdel" aria-label="' + L('Видалити', 'Delete') + '">×</button>') + '</div>';
  }
  const remMore = n => n > 0 ? '<div class="sq-more">+ ' + n + ' ' + L('ще', 'more') + '</div>' : '';
  function remGroups(gs, room) {   // a column: groups with a small title, as many rows as fit
    let h = '', left = 0;
    gs.forEach(([name, list, always]) => {
      if (!list.length && !always) return; if (room < 2) { left += list.length; return; }
      const s = list.slice(0, --room); room -= s.length; left += list.length - s.length;
      h += '<div class="sq-gh">' + name + '<b>' + list.length + '</b></div>' + s.map(remRow).join('');
    });
    return '<div class="sq-list">' + h + remMore(left) + '</div>';
  }
  function remRender(el) {
    const R = sq().rem, k = r => (r.done ? 2 : 0) + (r.d ? 0 : 1), z = Z(el);
    const list = R.items.filter(r => !(R.hd && r.done) && !(R.td && r.d > dkey(new Date()))).slice().sort((a, b) => k(a) - k(b) || (a.d < b.d ? -1 : a.d > b.d ? 1 : 0)), open = R.items.filter(r => !r.done).length;
    const H = (el.clientHeight - 28 * wgs()) / (wgs() * (+el.style.getPropertyValue('--sq-k') || 1)), big = z === '2x2' || z[0] === '3';   // the room inside, in px of the layout
    let h = '<div class="sq-head"><span>' + L('Нагадування', 'Reminders') + '</span>' + (SEC ? '' : '<button type="button" class="sq-radd" aria-label="' + L('Додати нагадування', 'Add a reminder') + '" title="' + L('Додати нагадування', 'Add a reminder') + '">+</button>') + '</div>';
    if (!big || !list.length) h += '<div class="sq-rtop"><span class="sq-ric"><i></i></span><b class="sq-rn">' + open + '</b></div>';
    if (!list.length) h += '<div class="sq-list"><div class="sq-empty">' + (R.items.length ? L('Усе зроблено ✓', 'All done ✓') : L('Натисни +, щоб додати', 'Press + to add one')) + '</div></div>';
    else if (!big) {
      const room = Math.max(1, Math.floor((z === '2x1' ? H : H - 66) / (z === '1x2' ? 36 : 20))), show = list.length > room ? list.slice(0, room - 1) : list;
      h += '<div class="sq-list">' + show.map(remRow).join('') + remMore(list.length - show.length) + '</div>';
    } else {
      const t = dkey(new Date()), room = Math.floor((H - 30) / (z === '3x2' ? 38 : 23)) - (z === '3x2' ? 0 : 1), g = (n, f, a) => [n, list.filter(f), a];
      const now = g(L('Сьогодні', 'Today'), r => !r.done && r.d && r.d <= t, 1), next = g(L('Далі', 'Next'), r => !r.done && r.d > t, 1), any = g(L('Без дати', 'No date'), r => !r.done && !r.d), done = g(L('Зроблено', 'Done'), r => r.done);
      h += '<div class="sq-cols">' + (z === '2x2' ? remGroups([now, next, any, done], room) : remGroups([now], room) + remGroups([next], room) + remGroups([any, done], room)) + '</div>';
    }
    el.innerHTML = '<div class="sq-in">' + h + '</div>';
  }
  /* 2.0 stage 5: add a reminder right on the desktop: "+" opens a small form inside the tile (text + no date / today / tomorrow), Enter saves, Esc closes */
  let remEd = null;   // {el, d, day}: the open form. In the calendar it belongs to one day and lists what that day already has
  const remShut = () => { remEd = null; sig = ''; tick(); };
  function remForm(el, day) {
    const was = remEd && remEd.el === el && remEd.day === day ? el.querySelector('.sq-rin') : null, text = was ? was.value : '';
    if (remEd && remEd.el !== el) remShut();
    const tm = new Date(); tm.setDate(tm.getDate() + 1);
    const opts = [['', L('Без дати', 'No date')], [dkey(new Date()), L('Сьогодні', 'Today')], [dkey(tm), L('Завтра', 'Tomorrow')]], has = day ? sq().rem.items.filter(r => r.d === day) : [];
    remEd = {el, day, d: day || (remEd ? remEd.d : '')};
    el.innerHTML = '<div class="sq-in sq-rform"><div class="sq-head"><span>' + (day ? esc(fmt({day: 'numeric', month: 'long'}, new Date(day + 'T12:00'))) : L('Нове нагадування', 'New reminder')) + '</span><button type="button" class="sq-rx" aria-label="' + L('Закрити', 'Close') + '">×</button></div>' +
      (day ? '<div class="sq-list">' + has.slice(0, 2).map(remRow).join('') + remMore(has.length - 2) + '</div>' : '') +
      '<input class="sq-rin" maxlength="60" autocomplete="off" spellcheck="false" placeholder="' + L('Що нагадати?', 'Remind me to…') + '">' +
      (day ? '' : '<div class="sq-rdates">' + opts.map(o => '<button type="button" data-d="' + o[0] + '" class="' + (o[0] === remEd.d ? 'on' : '') + '">' + esc(o[1]) + '</button>').join('') + '</div>') +
      '<button type="button" class="sq-rok">' + L('Додати', 'Add') + '</button></div>';
    const inp = el.querySelector('.sq-rin'), me = remEd; inp.value = text; setTimeout(() => { try { inp.focus({preventScroll: true}); } catch (_) {} }, 30);
    inp.addEventListener('keydown', e => { if (e.key === 'Enter') { e.preventDefault(); remSave(el); } else if (e.key === 'Escape') { e.preventDefault(); e.stopPropagation(); remShut(); } });
    setTimeout(() => { if (remEd === me && !inp.value) remShut(); }, 60000);   // a forgotten empty form does not hide the widget for ever
  }
  function remSave(el) {
    const inp = el.querySelector('.sq-rin'), t = inp ? inp.value.replace(/[\u0000-\u001f]/g, ' ').trim().slice(0, 60) : '';
    if (!t) { if (inp) inp.focus(); return; }
    const R = sq().rem; if (R.items.length >= (typeof SQ_MAX !== 'undefined' ? SQ_MAX : 40)) { if (typeof toast === 'function') toast(L('Забагато нагадувань', 'Too many reminders')); return; }
    R.items.push({id: 'r' + Date.now().toString(36).slice(-6) + Math.random().toString(36).slice(2, 5), t, d: remEd ? remEd.d : '', done: false});
    remEd = null; commit();
  }
  window.sqRemAdd = () => { if (shown('rem') && EL.rem) remForm(EL.rem); };
  if (EL.rem) EL.rem.addEventListener('click', remClick);
  function remClick(e) {
    const el = e.currentTarget; if (busy() || SEC) return;
    if (e.target.closest('.sq-radd')) { e.stopPropagation(); remForm(el); return; }
    if (e.target.closest('.sq-rx')) { e.stopPropagation(); remShut(); return; }
    const dd = e.target.closest('.sq-rdates [data-d]'); if (dd) { e.stopPropagation(); remEd.d = dd.dataset.d; el.querySelectorAll('.sq-rdates button').forEach(x => x.classList.toggle('on', x === dd)); const i = el.querySelector('.sq-rin'); if (i) i.focus(); return; }
    if (e.target.closest('.sq-rok')) { e.stopPropagation(); remSave(el); return; }
    const del = e.target.closest('.sq-rdel'); if (del) { e.stopPropagation(); const it = del.closest('.sq-it'), R = sq().rem, i = it ? R.items.findIndex(x => x.id === it.dataset.id) : -1; if (i >= 0) { R.items.splice(i, 1); commit(); } return; }
    const b = e.target.closest('.sq-ck'); if (!b) return;
    const it = b.closest('.sq-it'), r = it && sq().rem.items.find(x => x.id === it.dataset.id); if (!r) return;
    e.stopPropagation(); r.done = !r.done;
    if (r.done) { it.classList.add('sq-done', 'sq-pulse'); setTimeout(commit, 380); } else commit();   // let the tick animation play before the list is redrawn
  }

  /* ================= CLOCK FACE ================= */
  const FACE = {};
  const TZ = [['Europe/London', 'Лондон', 'London'], ['Europe/Berlin', 'Берлін', 'Berlin'], ['Europe/Warsaw', 'Варшава', 'Warsaw'], ['Europe/Kiev', 'Київ', 'Kyiv'], ['Europe/Istanbul', 'Стамбул', 'Istanbul'], ['Asia/Dubai', 'Дубай', 'Dubai'], ['Asia/Kolkata', 'Делі', 'Delhi'], ['Asia/Shanghai', 'Пекін', 'Beijing'], ['Asia/Seoul', 'Сеул', 'Seoul'], ['Asia/Tokyo', 'Токіо', 'Tokyo'],
    ['Australia/Sydney', 'Сідней', 'Sydney'], ['America/New_York', 'Нью-Йорк', 'New York'], ['America/Toronto', 'Торонто', 'Toronto'], ['America/Chicago', 'Чикаго', 'Chicago'], ['America/Los_Angeles', 'Лос-Анджелес', 'Los Angeles'], ['America/Sao_Paulo', 'Сан-Паулу', 'São Paulo']];
  const TZ0 = ['Europe/London', 'America/New_York', 'Asia/Tokyo', 'Australia/Sydney'], tzOf = i => { const a = sq().face.tz; return TZ.find(t => t[0] === (a && a[i] || TZ0[i])) || TZ[0]; };
  function faceBuild(el) {
    const F = sq().face, z = Z(el);
    let s = '<svg class="sq-dial" viewBox="0 0 100 100" aria-hidden="true"><circle class="sq-fc" cx="50" cy="50" r="48"/>';
    for (let i = 0; i < 60; i++) { const big = i % 5 === 0; if (F.num && big) continue; s += '<line class="' + (big ? 'sq-tk5' : 'sq-tk') + '" x1="50" y1="' + (big ? 5.5 : 4.5) + '" x2="50" y2="' + (big ? 11 : 7.5) + '" transform="rotate(' + i * 6 + ' 50 50)"/>'; }
    if (F.num) for (let i = 1; i <= 12; i++) { const a = i * Math.PI / 6, x = 50 + Math.sin(a) * 38.5, y = 50 - Math.cos(a) * 38.5; s += '<text class="sq-num' + (i % 3 === 0 ? ' sq-num3' : '') + '" x="' + x.toFixed(2) + '" y="' + y.toFixed(2) + '">' + i + '</text>'; }
    /* Stage 1 (B): no date window any more. It sat between the hub and the 3 with a nearly invisible frame and on the 1st of the month read as a
       stray "1" inside the dial; the user asked to remove the date from the dial completely (state.sq.face.date is ignored) */
    s +='<g class="sq-hh"><line x1="50" y1="54" x2="50" y2="27"/></g><g class="sq-mh"><line x1="50" y1="56" x2="50" y2="13"/></g>' +
      (F.sec ? '<g class="sq-sh"><line x1="50" y1="60" x2="50" y2="9"/><circle cx="50" cy="50" r="2.4"/></g>' : '') + '<circle class="sq-hub" cx="50" cy="50" r="1.6"/></svg>';
    el.innerHTML = '<div class="sq-in sq-face-in">' + s + (z === '1x1' ? '' : '<div class="sq-fs"><b class="sq-sd-t"></b><span class="sq-sd-w"></span><small></small></div>') +
      (z[0] === '3' ? '<div class="sq-tz">' + TZ0.map((_, i) => '<div><span>' + esc(L(tzOf(i)[1], tzOf(i)[2])) + '</span><em></em><b></b></div>').join('') + '</div>' : '') + '</div>';
    FACE.dt = el.querySelector('.sq-sd-t'); FACE.dw = el.querySelector('.sq-fs .sq-sd-w'); FACE.dx = el.querySelector('.sq-fs small'); FACE.z = [...el.querySelectorAll('.sq-tz>div')];
    FACE.h = el.querySelector('.sq-hh'); FACE.m = el.querySelector('.sq-mh'); FACE.s = el.querySelector('.sq-sh');
  }
  function faceTick() {
    if (!FACE.h) return;
    const n = new Date(), sec = n.getHours() * 3600 + n.getMinutes() * 60 + n.getSeconds();   // seconds since midnight: the angle only grows, so the CSS turn never spins backwards
    FACE.h.setAttribute('transform', 'rotate(' + (sec / 120).toFixed(2) + ' 50 50)');
    FACE.m.setAttribute('transform', 'rotate(' + (sec / 10).toFixed(2) + ' 50 50)');
    if (FACE.s) FACE.s.style.transform = 'rotate(' + sec * 6 + 'deg)';
    if (!FACE.dt) return;
    const o = {hour: '2-digit', minute: '2-digit', hour12: !!(state.clk && state.clk.h12)}, t = fmt(o, n); if (FACE.dt.textContent === t) return;   // the texts change once a minute
    FACE.dt.textContent = t; FACE.dw.textContent = fmt({weekday: 'long', day: 'numeric', month: 'long'}, n);
    const th = new Date(n.getFullYear(), n.getMonth(), n.getDate() + 3 - (n.getDay() + 6) % 7), y0 = new Date(th.getFullYear(), 0, 1);   // the Thursday of this week gives the ISO week
    FACE.dx.textContent = L('Тиждень ', 'Week ') + (1 + Math.floor(Math.round((th - y0) / 864e5) / 7));
    FACE.z.forEach((d, i) => {
      const z = tzOf(i)[0], h = Math.round((new Date(n.toLocaleString('en-US', {timeZone: z})) - n) / 9e5) / 4;
      d.children[1].textContent = h ? (h > 0 ? '+' : '−') + Math.abs(h) + L(' год', ' h') : L('як тут', 'same'); d.children[2].textContent = fmt(Object.assign({timeZone: z}, o), n);
    });
  }

  /* ================= COMPUTER: four gauges; the host is asked every 3 s, only while the tile can be seen. Bigger tiles add numbers, the network and the last 3 minutes ================= */
  const PC = {k: ['cpu', 'ram', 'gpu', 'disk'], v: {}, n: {}, j: null, h: {cpu: [], gpu: [], ram: []}, c: []}, PCN = 60, pcOn = () => HOST_ON && sq().rings.m !== 1;
  function pcBuild(el) {
    const nm = {cpu: L('Процесор', 'CPU'), ram: L('Пам’ять', 'Memory'), gpu: L('Графіка', 'Graphics'), disk: L('Диск', 'Disk')}, z = Z(el), more = z !== '1x1';
    el.innerHTML = '<div class="sq-in sq-pcr"><div class="sq-bat-in sq-bn4 sq-pc">' + PC.k.map(k => '<div class="sq-bt" data-k="' + k + '"><span class="sq-btr"><svg viewBox="0 0 40 40"><circle class="sq-btt" cx="20" cy="20" r="16.5"/><circle class="sq-btv" cx="20" cy="20" r="16.5" pathLength="100" stroke-dasharray="0 100"/></svg><i></i></span><b>' + esc(nm[k]) + '</b>' + (more ? '<small></small>' : '') + '</div>').join('') + '</div>' +
      (z === '2x2' || z[0] === '3' ? '<div class="sq-chs">' + Object.keys(PC.h).map(k => '<div class="sq-ch" data-c="' + k + '"><span>' + esc(nm[k]) + '</span><b></b><div><svg viewBox="0 0 ' + (PCN - 1) + ' 100" preserveAspectRatio="none" aria-hidden="true"><path class="sq-cha"/><path class="sq-chl"/></svg><i></i></div></div>').join('') + '</div>' : '') +
      (more ? '<div class="sq-net"><span>↓ <b></b></span><span>↑ <b></b></span><span class="sq-vram" hidden>' + L('Відеопам’ять', 'Video memory') + ' <b></b></span></div>' : '') + '</div>';
    PC.k.forEach(k => { const b = el.querySelector('[data-k="' + k + '"]'); PC.n[k] = {b, c: b.querySelector('.sq-btv'), t: b.querySelector('i'), s: b.querySelector('small'), l: b.querySelector('b'), nm: nm[k], p: null}; });
    PC.c = [...el.querySelectorAll('.sq-ch')]; PC.net = [...el.querySelectorAll('.sq-net b')]; pcPaint();
  }
  function pcPaint() {
    const j = PC.j || {}, gb = o => o && o.totalGb ? Math.round(o.usedGb) + ' / ' + Math.round(o.totalGb) + L(' ГБ', ' GB') : '', avg = a => a.length ? L('сер. ', 'avg ') + Math.round(a.reduce((x, y) => x + y, 0) / a.length) + '%' : '';
    const x = j.x || {}, R = sq().rings, deg = v => R.t !== 0 && v > 0 ? Math.round(v) + '°' : '', hz = v => R.f !== 0 && v > 0 ? v < 1000 ? Math.round(v) + L(' МГц', ' MHz') : (v / 1000).toFixed(1) + L(' ГГц', ' GHz') : '';
    const T = {cpu: deg(x.ct), gpu: deg(x.gt)}, F = {cpu: hz(x.cf), gpu: hz(x.gf)};
    PC.k.forEach(k => {
      const n = PC.n[k], v = PC.v[k]; if (!n) return;
      const s = n.s ? PC.h[k] && k !== 'ram' ? [T[k], F[k]].filter(Boolean).join(' · ') || avg(PC.h[k]) : gb(j[k]) : T[k] ? n.nm + ' ' + T[k] : n.nm, e = n.s || n.l;   // the small tile has room for the degrees only
      if (e.textContent !== s) e.textContent = s;
      if (n.p === v && n.t.textContent) return; n.p = v;
      const ok = Number.isFinite(v) && v >= 0, p = ok ? Math.min(100, Math.round(v)) : 0;
      n.t.textContent = ok ? p : '–'; n.c.setAttribute('stroke-dasharray', p + ' 100'); n.c.style.opacity = p ? '' : 0; n.b.classList.toggle('sq-hot', p >= 90);
    });
    if (PC.net && PC.net[0] && typeof fmtRate === 'function') ['down', 'up'].forEach((d, i) => { PC.net[i].textContent = fmtRate(j.net && j.net[d]); });
    if (PC.net && PC.net[2]) { PC.net[2].parentElement.hidden = !(R.f !== 0 && x.vt > 0); PC.net[2].textContent = x.vt > 0 ? x.vu.toFixed(1) + ' / ' + Math.round(x.vt) + L(' ГБ', ' GB') : ''; }
    PC.c.forEach(c => {
      const a = PC.h[c.dataset.c], x0 = PCN - a.length, p = a.map((v, i) => (x0 + i) + ' ' + (100 - v).toFixed(1)).join('L'), path = c.querySelectorAll('path');
      path[1].setAttribute('d', p ? 'M' + p : ''); path[0].setAttribute('d', p ? 'M' + x0 + ' 100L' + p + 'L' + (PCN - 1) + ' 100Z' : '');
      if (!c.classList.contains('sq-hv')) c.querySelector('b').textContent = a.length ? Math.round(a[a.length - 1]) + '%' : '–';
    });
  }
  if (EL.rings) {   // a chart under the pointer: the value at that moment
    EL.rings.addEventListener('pointermove', e => {
      const box = e.target.closest('.sq-ch>div'); PC.c.forEach(c => { if (!box || c !== box.parentElement) c.classList.remove('sq-hv'); }); if (!box) return;
      const c = box.parentElement, a = PC.h[c.dataset.c], r = box.getBoundingClientRect(), i = Math.round((e.clientX - r.left) / r.width * (PCN - 1)), v = a[i - PCN + a.length]; if (v === undefined) return;
      c.classList.add('sq-hv'); box.querySelector('i').style.left = i / (PCN - 1) * 100 + '%'; const s = (PCN - 1 - i) * 3;
      c.querySelector('b').textContent = Math.round(v) + '% · ' + (s ? Math.floor(s / 60) + ':' + pad(s % 60) + L(' тому', ' ago') : L('зараз', 'now'));
    });
    EL.rings.addEventListener('pointerleave', () => { if (PC.c.some(c => c.classList.contains('sq-hv'))) { PC.c.forEach(c => c.classList.remove('sq-hv')); pcPaint(); } });
  }
  function pcPoll() {
    if (!shown('rings') || !pcOn() || document.documentElement.classList.contains('yd-paused') || (window.ydPf && ydPf.sysSkip && ydPf.sysSkip())) return;
    fetch('/__sysinfo', {headers: {'X-YD': '1'}, cache: 'no-store'}).then(r => r.ok ? r.json() : null).then(j => {
      if (!j) return; PC.j = j; PC.v = {cpu: j.cpu, gpu: j.gpu, ram: j.ram && j.ram.pct, disk: j.disk && j.disk.pct};
      Object.keys(PC.h).forEach(k => { const v = PC.v[k], a = PC.h[k]; if (Number.isFinite(v) && v >= 0) { a.push(Math.min(100, v)); if (a.length > PCN) a.shift(); } });
      pcPaint();
    }).catch(() => {});
  }

  /* ================= RINGS (the second look of the tile: the time that has gone) ================= */
  const RG = {}, RG_R = [44, 34.5, 25, 15.5];
  function ringsBuild(el, R = RG, first) {   // the panel "Progress" (wd6.js) draws the same rings with its own R
    let s = '<svg class="sq-rg" viewBox="0 0 100 100" aria-hidden="true">';
    RG_R.forEach((r, i) => { s += '<circle class="sq-rt sq-c' + i + '" cx="50" cy="50" r="' + r + '"/><circle class="sq-rv sq-c' + i + '" cx="50" cy="50" r="' + r + '" pathLength="100" stroke-dasharray="0 100"/>'; });
    s += '</svg>';
    const lab = [L('День', 'Day'), L('Тиждень', 'Week'), L('Місяць', 'Month'), L('Рік', 'Year')], one = Z(el) === '1x1';
    el.innerHTML = '<div class="sq-in sq-rings-in"><div class="sq-rbox">' + s + '<div class="sq-rc"><b></b><small>' + (first || L('дня', 'of day')) + '</small></div></div><div class="sq-leg">' +
      lab.map((n, i) => '<span class="sq-c' + i + '" title="' + esc(n) + '"><i></i><em>' + esc(one ? n.slice(0, 1) : n) + '</em>' + (one ? '' : '<small></small>') + '<b></b></span>').join('') + '</div></div>';
    R.v = [...el.querySelectorAll('.sq-rv')]; R.c = el.querySelector('.sq-rc b'); R.l = [...el.querySelectorAll('.sq-leg b')]; R.r = [...el.querySelectorAll('.sq-leg small')]; R.last = '';
  }
  function ringsVals() {   // [gone %, what is left in ms]
    const n = new Date(), t = n.getTime(), d0 = new Date(n.getFullYear(), n.getMonth(), n.getDate()), mon = sq().cal.mon !== 0;
    const w0 = new Date(d0); w0.setDate(w0.getDate() - ((n.getDay() + (mon ? 6 : 0)) % 7));
    const m0 = new Date(n.getFullYear(), n.getMonth(), 1), m1 = new Date(n.getFullYear(), n.getMonth() + 1, 1), y0 = new Date(n.getFullYear(), 0, 1), y1 = new Date(n.getFullYear() + 1, 0, 1);
    return [[d0, +d0 + 864e5], [w0, +w0 + 7 * 864e5], [m0, m1], [y0, y1]].map(([a, b]) => [Math.max(0, Math.min(1, (t - a) / (b - a))) * 100, b - t]);
  }
  function ringsTick() { if (RG.v && !pcOn()) ringsPaint(RG, ringsVals()); }
  function ringsPaint(R, v) {
    const k = v.map(x => x[0].toFixed(1)).join(); if (k === R.last) return; R.last = k;
    v.forEach(([p, left], i) => {
      R.v[i].setAttribute('stroke-dasharray', Math.max(.01, p).toFixed(2) + ' 100'); R.l[i].textContent = Math.floor(p) + (R.r.length ? '%' : '');
      if (R.r[i]) R.r[i].textContent = L('ще ', '') + (left < 864e5 ? Math.ceil(left / 36e5) + L(' год', ' h') : Math.ceil(left / 864e5) + L(' дн', ' d')) + L('', ' left');
    });
    R.c.textContent = Math.floor(v[0][0]) + '%';
  }

  /* ================= NOW PLAYING (the small tile hides the seek line, the times, ±10 s and the volume: sq5.css) ================= */
  const NP = {};
  const mdOn = () => typeof MD !== 'undefined';
  function npBuild(el) {
    const b = (k, n, svg, c) => '<button type="button" data-k="' + k + '" class="' + (c || '') + '" aria-label="' + n + '" title="' + n + '">' + svg + '</button>';
    el.innerHTML = '<div class="sq-np-bg"></div><div class="sq-in sq-np-in"><div class="sq-np-top"><span class="sq-np-art"><i>♪</i></span><span class="sq-np-eq" aria-hidden="true"><i></i><i></i><i></i></span></div>' +
      '<div class="sq-np-meta"><em class="sq-np-app"></em><b class="sq-np-t"><span></span></b><span class="sq-np-a"></span></div><div class="sq-np-bar"><i></i></div>' +
      '<div class="sq-np-seek"><input class="mw-range" type="range" min="0" max="1000" value="0" aria-label="' + L('Перемотати', 'Seek') + '"><span></span><span></span></div>' +
      '<div class="sq-np-ctl">' + b('-10', L('Назад на 10 с', 'Back 10 s'), '−10', 'sq-np-x') + b('prev', L('Попередній', 'Previous'), '<svg viewBox="0 0 24 24"><path d="M7 6v12M18 6l-8 6 8 6z"/></svg>') +
      b('play', L('Грати / пауза', 'Play / pause'), '<svg viewBox="0 0 24 24"><path class="sq-pl" d="M8 5.5v13l11-6.5z"/><path class="sq-pa" d="M8 5.5v13M16 5.5v13"/></svg>', 'sq-np-pp') +
      b('next', L('Наступний', 'Next'), '<svg viewBox="0 0 24 24"><path d="M17 6v12M6 6l8 6-8 6z"/></svg>') + b('10', L('Вперед на 10 с', 'Forward 10 s'), '+10', 'sq-np-x') + '</div>' +
      '<div class="sq-np-vol"><svg viewBox="0 0 24 24" aria-hidden="true"><path d="M4 9.5v5h4l5 4v-13l-5 4z"/><path d="M16.5 9a4.5 4.5 0 0 1 0 6"/></svg><input class="mw-range" type="range" min="0" max="100" value="50" aria-label="' + L('Гучність', 'Volume') + '"></div></div>';
    NP.bg = el.querySelector('.sq-np-bg'); NP.art = el.querySelector('.sq-np-art'); NP.t = el.querySelector('.sq-np-t span'); NP.col = ''; NP.a = el.querySelector('.sq-np-a'); NP.app = el.querySelector('.sq-np-app'); NP.bar = el.querySelector('.sq-np-bar i'); NP.src = null; NP.tt = null;
    const [sk, vr] = el.querySelectorAll('.mw-range'); NP.sk = sk; NP.vr = vr; NP.tm = el.querySelectorAll('.sq-np-seek span');
    const hold = () => { NP.hold = performance.now() + 2500; };
    sk.addEventListener('input', () => { hold(); mwFill(sk, sk.value / 10); NP.tm[0].textContent = mwFmt(sk.value / 1000 * MD.len); });
    sk.addEventListener('change', () => { if (MD.len > 0) { NP.hold = 0; mwStep(sk.value / 1000 * MD.len - npPos()); } });
    let vt = 0; const vol = () => { vt = 0; mwCmd('vol', MD.vv); };
    vr.addEventListener('input', () => { MD.vol = MD.vv = +vr.value; MD.mute = 0; MD.volHold = performance.now() + 2500; mwFill(vr, vr.value); if (!vt) vt = setTimeout(vol, 110); });
    vr.addEventListener('change', () => { clearTimeout(vt); vol(); });
  }
  const npPos = () => (+MD.pos0 || 0) + (MD.st === 4 && MD.at ? (performance.now() - MD.at) / 1000 : 0);
  function npColor(im) {   // the liveliest colour of the cover as "r,g,b", made light enough for the dark tile; a picture from another site cannot be read
    try {
      const c = document.createElement('canvas'), g = c.getContext('2d', {willReadFrequently: true}); c.width = c.height = 16; g.drawImage(im, 0, 0, 16, 16);
      const d = g.getImageData(0, 0, 16, 16).data; let best = 24, o = '';
      for (let i = 0; i < d.length; i += 4) {
        const p = [d[i], d[i + 1], d[i + 2]], hi = Math.max(...p), s = hi - Math.min(...p); if (s <= best) continue; best = s;
        const k = 255 / hi, q = p.map(v => v * k), l = .3 * q[0] + .59 * q[1] + .11 * q[2], w = Math.max(0, (165 - l) / (255 - l)); o = q.map(v => Math.round(v + (255 - v) * w)).join(',');
      }
      return o;
    } catch (_) { return ''; }
  }
  function npTick() {
    const el = EL.nowp; if (!NP.t || !el) return;
    const ok = mdOn() && MD.ok && (MD.t || MD.a), play = ok && MD.st === 4;
    const src = ok ? (MD.art || MD.web || '') : '';
    if (src !== NP.src) {
      NP.src = src; const u = src ? 'url("' + src.replace(/["\\\n\r]/g, '') + '")' : '', im = new Image();
      const put = () => { if (NP.src !== src) return; NP.bg.style.backgroundImage = u; NP.art.style.backgroundImage = u; el.classList.toggle('sq-np-has', !!src); NP.col = src ? npColor(im) : ''; };
      if (src) { im.src = src; im.decode().then(put, put); } else put();   // decoded first: the old cover melts into the new one, without an empty moment
    }
    const tt = ok ? (MD.t || '') + '\n' + (MD.a || MD.app || '') : '';
    if (tt !== NP.tt) {
      NP.tt = tt; NP.app.textContent = ok ? MD.app || '' : '';
      NP.t.textContent = ok ? (MD.t || MD.app || '') : L('Нічого не грає', 'Nothing playing');
      const o = NP.t.offsetWidth - NP.t.parentElement.clientWidth, me = NP.t.closest('.sq-np-meta');
      NP.t.parentElement.classList.toggle('sq-np-long', o > 2 && sq().nowp.m !== 0); NP.t.style.setProperty('--mx', -o - 8 + 'px'); NP.t.style.setProperty('--mt', Math.round(4 + o / 24) + 's');
      if (NP.was !== tt) { NP.was = tt; me.classList.remove('sq-np-new'); void me.offsetWidth; me.classList.add('sq-np-new'); }   // a new song, not just a redraw
      NP.a.textContent = ok ? (MD.a || MD.app || '') : (HOST_ON ? L('Увімкни музику в будь-якому плеєрі', 'Play music in any player') : L('Потрібна програма YamatoDesktop.exe', 'Needs YamatoDesktop.exe'));
    }
    const col = sq().nowp.c !== 0 ? NP.col : ''; if (el.style.getPropertyValue('--np-a') !== col) el.style.setProperty('--np-a', col);
    const len = ok ? MD.len : 0, pos = len > 0 ? Math.max(0, Math.min(len, npPos())) : 0, p = len > 0 ? pos / len * 100 : 0;
    NP.bar.style.width = p.toFixed(2) + '%';
    if (Z(el) !== '1x1') {
      if (!(performance.now() < NP.hold)) { NP.sk.value = Math.round(p * 10); mwFill(NP.sk, p); NP.tm[0].textContent = mwFmt(pos); NP.tm[1].textContent = len > 0 ? mwFmt(len) : ''; }
      if (mdOn() && performance.now() > MD.volHold) { const v = MD.mute ? 0 : MD.vol >= 0 ? MD.vol : MD.vv; NP.vr.value = v; mwFill(NP.vr, v); }
    }
    el.classList.toggle('sq-np-play', !!play); el.classList.toggle('sq-np-idle', !ok);
  }
  if (EL.nowp) EL.nowp.addEventListener('click', e => {
    const b = e.target.closest('[data-k]'); if (!b || busy() || SEC) return; e.stopPropagation();
    if (+b.dataset.k) { if (typeof mwStep === 'function') mwStep(+b.dataset.k); }
    else { if (typeof mwKey === 'function') mwKey(b.dataset.k); if (typeof mdBurst === 'function') mdBurst(); }
    b.classList.remove('sq-tap'); void b.offsetWidth; b.classList.add('sq-tap');
  });
  let mdWant = false;
  function npPoll() {   // the host is asked for "now playing" even while the big player widget is hidden (same trick as the Workshop, wk.js)
    const want = shown('nowp') && HOST_ON;   // Stage 1: also on an extra monitor (it was always "Nothing playing" there); only the buttons stay off there
    if (want !== mdWant) { mdWant = want; window.ydMdWant = Math.max(0, (window.ydMdWant || 0) + (want ? 1 : -1)); }
    if (want && state.hidden.musicw && typeof mdPoll === 'function' && !document.hidden) mdPoll();
  }

  /* ================= WEATHER ================= */
  function wxKind(code, night) {
    if (code >= 95) return 'storm'; if (code >= 71 && code <= 86 && !(code >= 80 && code <= 82)) return 'snow';
    if (code >= 51) return 'rain'; if (code === 45 || code === 48) return 'fog'; if (code >= 2) return night ? 'night' : 'cloud';
    return night ? 'night' : 'clear';
  }
  /* the parts of the bigger weather tiles */
  function wxHours(d, n, step) {
    const h = d.hourly; if (!h || !h.time || !d.current.time) return '';
    const i0 = h.time.indexOf(d.current.time.slice(0, 13) + ':00'); let s = ''; if (i0 < 0) return '';
    for (let i = i0, j = 0; j < n && i < h.time.length; i += step, j++) { const r = h.precipitation_probability ? h.precipitation_probability[i] : 0; s += '<div><span>' + (j ? h.time[i].slice(11, 13) : L('Зараз', 'Now')) + '</span><i>' + wtIcon(h.weather_code[i]) + '</i><em>' + (r >= 20 ? r + '%' : '') + '</em><b>' + wtTemp(h.temperature_2m[i]) + '°</b></div>'; }
    return '<div class="sq-wx-h">' + s + '</div>';
  }
  function wxDays(d, n) {   // one row a day: the bar shows where the day lies between the coldest and the warmest of the week
    const y = d.daily; if (!y || !y.time) return ''; const lo = y.temperature_2m_min, hi = y.temperature_2m_max, a = Math.min(...lo), w = Math.max(1, Math.max(...hi) - a); let s = '';
    for (let i = 0; i < n && i < y.time.length; i++) s += '<div class="sq-fc-d"><span>' + (i ? esc(fmt({weekday: 'short'}, new Date(y.time[i] + 'T12:00'))) : L('Сьог.', 'Today')) + '</span><i>' + wtIcon(y.weather_code[i]) + '</i><em>' + wtTemp(lo[i]) + '°</em><u><s style="left:' + ((lo[i] - a) / w * 100).toFixed(1) + '%;right:' + (100 - (hi[i] - a) / w * 100).toFixed(1) + '%"></s></u><b>' + wtTemp(hi[i]) + '°</b></div>';
    return '<div class="sq-wx-days">' + s + '</div>';
  }
  function wxFacts(d, all) {
    const c = d.current, y = d.daily || {}, f = [[L('Відчув.', 'Feels'), Number.isFinite(c.apparent_temperature) ? wtTemp(c.apparent_temperature) + '°' : '–'], [L('Вологість', 'Humidity'), Math.round(c.relative_humidity_2m) + '%'], [L('Вітер', 'Wind'), Math.round(c.wind_speed_10m) + L(' км/год', ' km/h')]];
    if (all && y.sunrise) f.push([L('Схід', 'Sunrise'), y.sunrise[0].slice(11)], [L('Захід', 'Sunset'), y.sunset[0].slice(11)]);
    return '<div class="sq-wx-f">' + f.map(x => '<div><span>' + x[0] + '</span><b>' + x[1] + '</b></div>').join('') + '</div>';
  }
  function wxRender(el) {
    const d = window.wtData ? wtData() : null, W = state.weather || {}, z = Z(el);
    el.classList.toggle('sq-nof', !sq().wxsq.f); el.classList.toggle('sq-nop', !sq().wxsq.p); let h;
    if (window.wtAllowed && !wtAllowed()) {
      h = '<div class="sq-in sq-wx-in sq-wx-msg"><div class="sq-head"><span>' + L('Погода', 'Weather') + '</span></div><div class="sq-empty">' + L('Місто визначиться за IP-адресою', 'The city is guessed by the IP address') + '</div>' + (SEC ? '' : '<button type="button" class="sq-wxgo">' + L('Показати погоду', 'Show the weather') + '</button>') + '</div>';
      el.dataset.sky = 'clear';
    } else if (!d || d.error || !d.current) {
      const msg = !d ? L('Завантажую погоду…', 'Loading weather…') : L('Немає погоди. Обери місто: Віджети → Погода.', 'No weather. Pick a city: Widgets → Weather.');
      h = '<div class="sq-in sq-wx-in sq-wx-msg"><div class="sq-head"><span>' + L('Погода', 'Weather') + '</span></div><div class="sq-empty">' + msg + '</div></div>';
      el.dataset.sky = 'cloud';
    } else {
      const c = d.current, dy = d.daily || {}, hr = new Date().getHours(), night = hr < 6 || hr >= 20, T = v => window.wtTemp ? wtTemp(v) : Math.round(v);
      const hi = dy.temperature_2m_max ? T(dy.temperature_2m_max[0]) : '', lo = dy.temperature_2m_min ? T(dy.temperature_2m_min[0]) : '';
      el.dataset.sky = wxKind(c.weather_code | 0, night);
      h = '<div class="sq-in sq-wx-in"><div class="sq-wx-c"><div class="sq-wx-top"><span class="sq-wx-city">' + esc(d.city || W.city || '') + '</span><span class="sq-wx-ic">' + (window.wtIcon ? wtIcon(c.weather_code) : '') + '</span></div>' +
        '<div class="sq-wx-t">' + T(c.temperature_2m) + '°</div><div class="sq-wx-bot"><span class="sq-wx-d">' + esc(window.wtDesc ? wtDesc(c.weather_code) : '') + '</span>' +
        (hi !== '' ? '<span class="sq-wx-hl">↑' + hi + '° ↓' + lo + '°</span>' : '') + '</div></div>' +
        ({'2x1': () => wxFacts(d) + wxHours(d, 5, 2), '1x2': () => wxFacts(d) + wxDays(d, 4), '2x2': () => wxFacts(d) + wxHours(d, 7, 2) + wxDays(d, 4), '3x1': () => wxFacts(d) + wxHours(d, 5, 2) + wxDays(d, 5), '3x2': () => wxFacts(d, true) + wxHours(d, 8, 2) + wxDays(d, 7)}[z] || (() => ''))() + '</div>';
    }
    el.innerHTML = h;
  }

  if (EL.wxsq) EL.wxsq.addEventListener('click', e => { if (!e.target.closest('.sq-wxgo') || busy() || SEC || !window.wtAllow) return; e.stopPropagation(); wtAllow(); sig = ''; tick(); });

  /* ================= BATTERIES (like the phone's Batteries widget): the laptop + Bluetooth gadgets with a level, up to four rings ================= */
  const BI = {'💻': '<rect x="5" y="5" width="14" height="10" rx="1.8"/><path d="M2.5 18.5h19"/>', '🎧': '<path d="M4.5 15v-3a7.5 7.5 0 0 1 15 0v3"/><rect x="3.5" y="14" width="4" height="6" rx="1.8"/><rect x="16.5" y="14" width="4" height="6" rx="1.8"/>', '📱': '<rect x="7" y="2.5" width="10" height="19" rx="2.4"/><path d="M11 18.5h2"/>',
    '🖱️': '<rect x="7" y="3" width="10" height="18" rx="5"/><path d="M12 7v3.5"/>', '⌨️': '<rect x="2.5" y="6.5" width="19" height="11" rx="2"/><path d="M6.5 10.5h0M10 10.5h0M13.5 10.5h0M17 10.5h0M8 14h8"/>', '🔊': '<rect x="6" y="3" width="12" height="18" rx="2.5"/><circle cx="12" cy="14.5" r="3.2"/><path d="M12 7h0"/>',
    '⌚': '<rect x="6.5" y="6.5" width="11" height="11" rx="3"/><path d="M9 6.5 9.6 3h4.8l.6 3.5M9 17.5l.6 3.5h4.8l.6-3.5"/>', '🎮': '<path d="M8 7h8a5.5 5.5 0 0 1 5.4 6.5l-.5 2.7a2.4 2.4 0 0 1-4.2 1.1L15 15H9l-1.7 2.3a2.4 2.4 0 0 1-4.2-1.1l-.5-2.7A5.5 5.5 0 0 1 8 7z"/><path d="M8.5 9.5v3M7 11h3M15.5 10h0M17 12h0"/>', '🔋': '<rect x="3" y="7.5" width="16" height="9" rx="2.5"/><path d="M21.5 10.5v3"/>'};
  let batSig = '';
  function batRender(el, force) {
    const z = Z(el), items = typeof pbShown === 'function' ? pbShown().slice(0, {'1x2': 6, '2x2': 6, '3x1': 6, '3x2': 8}[z] || 4) : [];
    const s = z + state.uiLang + '|' + items.map(i => i.k + i.n + Math.round(i.p) + (i.c ? 'c' : '')).join('~') + '|' + (typeof PB !== 'undefined' && PB.got + '' + PB.bt);
    if (s === batSig && !force && el.firstChild) return; batSig = s;
    if (!items.length) {
      const hint = (typeof PB !== 'undefined' && PB.bt === false && L('Bluetooth вимкнено', 'Bluetooth is off')) || (typeof pctHint === 'function' && pctHint()) || L('Шукаю батареї…', 'Looking for batteries…');
      el.innerHTML = '<div class="sq-in"><div class="sq-head"><span>' + L('Батареї', 'Batteries') + '</span></div><div class="sq-empty">' + esc(hint) + '</div></div>';
      return;
    }
    const one = it => {
      const m = /^(\S+)\s+(.*)$/.exec(it.n) || [0, '🔋', it.n], v = Math.max(0, Math.min(100, it.p)), sub = it.lap && typeof pbSub === 'function' ? pbSub().replace(/^⚡ /, '') : v <= 20 ? L('Час зарядити', 'Time to charge') : L('Від батареї', 'On battery');
      return '<div class="sq-bt' + (v <= 20 && !it.c ? ' sq-low' : '') + (it.c ? ' sq-chg' : '') + '" title="' + esc(m[2]) + '"><span class="sq-btr"><svg viewBox="0 0 40 40"><circle class="sq-btt" cx="20" cy="20" r="16.5"/><circle class="sq-btv" cx="20" cy="20" r="16.5" pathLength="100" stroke-dasharray="' + v.toFixed(1) + ' 100"/></svg><i>' + (BI[m[1]] ? '<svg viewBox="0 0 24 24">' + BI[m[1]] + '</svg>' : m[1]) + '</i>' + (it.c ? '<em><svg viewBox="0 0 24 24"><path d="M13.5 2 5 13.5h5.5L9.5 22 19 10h-6z"/></svg></em>' : '') + '</span><b>' + Math.round(v) + '%</b>' + (z === '1x1' ? '' : '<u>' + esc(m[2]) + '</u><small>' + esc(sub) + '</small>') + '</div>';
    };
    /* Stage 1 (L): only the laptop and the Bluetooth radio is off -> say so, otherwise "where are my headphones?" has no answer */
    const off = items.length === 1 && items[0].lap && typeof PB !== 'undefined' && PB.bt === false;
    el.innerHTML = '<div class="sq-in sq-bat-in sq-bn' + items.length + '">' + items.map(one).join('') + (off ? '<div class="sq-btoff">' + L('Bluetooth вимкнено', 'Bluetooth is off') + '</div>' : '') + '</div>';
  }

  /* ================= drawing ================= */
  /* 2.2: every block size has its OWN layout (data-z = "1x1" ... "3x2", the same sizes as grid3.js), drawn for exactly that size in px.
     A tile of a free size takes the nearest layout and only then is zoomed a little (--sq-k = 1 at a block size) */
  const SIZES = [[1, 1], [2, 1], [1, 2], [2, 2], [3, 1], [3, 2]], blk = n => n * 214 - 14;
  function scale(el) {
    if (!el || !el.clientWidth) return '';
    const g = wgs(), w = el.offsetWidth / g, h = el.offsetHeight / g, off = s => Math.abs(blk(s[0]) - w) + Math.abs(blk(s[1]) - h);
    const s = SIZES.reduce((a, b) => off(b) < off(a) ? b : a), z = s.join('x'), k = Math.max(.8, Math.min(2.6, Math.min(w / blk(s[0]), h / blk(s[1])))).toFixed(2);
    if (el.style.getPropertyValue('--sq-k') !== k) el.style.setProperty('--sq-k', k);
    if (el.dataset.z !== z) el.dataset.z = z;
    return k + z;
  }
  window.ydSq = {scale, busy, rings: ringsBuild, ringsVals, ringsPaint};   // for wd6.js
  const wasShown = {};
  let sig = '', slow = 0;
  function tick() {
    const H = state.hidden || {};
    KEYS.forEach(k => {   // a widget that was just switched on plays its entrance
      const on = shown(k); if (on && wasShown[k] === false && EL[k]) { EL[k].classList.remove('sq-pop'); void EL[k].offsetWidth; EL[k].classList.add('sq-pop'); setTimeout(() => EL[k].classList.remove('sq-pop'), 900); }
      wasShown[k] = on;
    });
    const wd = window.wtData ? wtData() : null;
    const s = dkey(new Date()) + '|' + new Date().getHours() + '|' + state.uiLang + '|' + calOff + '|' + JSON.stringify(sq()) + '|' + KEYS.map(k => H[k] ? 0 : 1).join('') + '|' + KEYS.map(k => scale(EL[k])).join() +
      '|' + (EL.rem ? EL.rem.clientHeight : 0) + '|' + (state.weather && state.weather.unit) + (window.wtAllowed && wtAllowed() ? 1 : 0) + '|' + (wd ? (wd.error ? 'e' : JSON.stringify(wd.current)) : '-');
    if (s !== sig) {
      sig = s; NP.tt = null;
      if (shown('cal') && !(remEd && remEd.el === EL.cal)) calRender(EL.cal);
      if (shown('rem') && !(remEd && remEd.el === EL.rem)) remRender(EL.rem);
      if (shown('face')) faceBuild(EL.face);
      if (shown('rings')) (pcOn() ? pcBuild : ringsBuild)(EL.rings);
      if (shown('nowp') && !NP.t) npBuild(EL.nowp);
      if (shown('wxsq')) wxRender(EL.wxsq);
      if (shown('batr')) batRender(EL.batr, true);
      if (shown('act')) ydAct.draw();   // act5.js
      if (EL.nowp && !NP.t) npBuild(EL.nowp);
    }
    if (shown('batr')) { if (typeof pbPoll === 'function') pbPoll(); batRender(EL.batr); }   // pbPoll asks the host at most every 10 s
    if (shown('face')) faceTick();
    if (shown('rings')) ringsTick();
    if (shown('nowp')) npTick();
  }
  setInterval(() => { if (document.hidden) return; tick(); if (++slow % 2 === 0) npPoll(); if (slow % 3 === 0) pcPoll(); }, 1000);
  tick(); npPoll(); pcPoll();
  window.sqTick = () => { sig = ''; tick(); if (shown('rings') && PC.v.cpu == null) pcPoll(); };

  /* the weather data: weather.js loads it while the big weather OR this square one is on */
  let wxWas = false;
  setInterval(() => { const on = shown('wxsq'); if (on && !wxWas && window.wtLoad) wtLoad(true); wxWas = on; }, 1500);

  /* ================= ARRANGE: a neat grid of the squares to the right of the big clock ================= */
  function arrange(keys, first) {
    if (SEC || !state.offsets) return false;
    keys = (keys || KEYS).filter(k => shown(k)); if (!keys.length) return false;
    /* Stage 1: measured with no animation running: a tile that had just appeared (sq-pop, scaled .82) or was still gliding to an older place gave a wrong
       rectangle, and the new offset was computed from it (tiles landed on other widgets) */
    const meas = (typeof elementIds === 'object' ? Object.values(elementIds) : []).map(id => $(id)).filter(Boolean);
    meas.forEach(e => e.classList.add('sq-measure')); void document.body.offsetWidth;
    try { return arrangeNow(keys, first); } finally { requestAnimationFrame(() => meas.forEach(e => e.classList.remove('sq-measure'))); }
  }
  function arrangeNow(keys, first) {
    const W = innerWidth, H = innerHeight, GAP = Math.round(14 * wgs()), TOP = 64, M = Math.round(W / 48 * 2);
    const sz = k => { const r = EL[k].getBoundingClientRect(); return [r.width, r.height]; };
    const cw = Math.max(...keys.map(k => sz(k)[0])), ch = Math.max(...keys.map(k => sz(k)[1]));
    const hero = $('heroCopy'), hr = hero && !(state.hidden && state.hidden.heroGroup) && hero.offsetWidth ? hero.getBoundingClientRect() : null;
    const er = window.ydPanel ? ydPanel.rects() : [];
    let right = W - M; er.forEach(r => { if (r.left > W * .6 && r.top < TOP + ch * 3) right = Math.min(right, r.left - GAP); });   // keep clear of the EDIT buttons
    const left = hr ? hr.right + GAP * 2 : W * .55;
    let cols = Math.max(1, Math.floor((right - left + GAP) / (cw + GAP))); cols = Math.min(cols, 3, keys.length);
    const rowsMax = Math.max(1, Math.floor((H - TOP - 64 + GAP) / (ch + GAP)));
    if (Math.ceil(keys.length / cols) > rowsMax) cols = Math.min(keys.length, Math.ceil(keys.length / rowsMax));
    const x0 = right - cols * cw - (cols - 1) * GAP;
    /* Stage 1: the tiles go only where nothing else is. Before, the grid was put right of the clock whatever stood there: on the first run the squares
       covered the user's own widgets, and very big tiles (one column wider than the free space) went over the clock. Now every visible widget, the clock,
       the texts and the edge panel are obstacles; each tile takes the first free place, scanning rows from the top, columns from the right
       (the first 'cols' columns are the old neat block, more columns to the left only when needed). No free place -> the old grid position. */
    const obst = [];
    const add = r => { if (r && r.width > 4 && r.height > 4) obst.push({l: r.left - GAP, t: r.top - GAP, r: r.right + GAP, b: r.bottom + GAP}); };
    if (typeof elementIds === 'object') Object.keys(elementIds).forEach(k => {
      if (keys.includes(k) || k === 'bottomGrid' || (state.hidden && state.hidden[k])) return;   // bottomGrid is only the frame of the panels inside it
      const e = $(elementIds[k]); if (!e || !e.offsetWidth || e.classList.contains('hidden-element')) return;
      const cs = getComputedStyle(e); if (cs.display === 'none' || cs.visibility === 'hidden' || +cs.opacity < .05) return;
      add(e.getBoundingClientRect());
    });
    er.forEach(add);
    const free = (x, y) => x >= M / 2 && y >= 8 && x + cw <= W - 4 && y + ch <= H - 8 && !obst.some(o => x < o.r && x + cw > o.l && y < o.b && y + ch > o.t);
    const maxC = Math.max(cols, Math.floor((right - M / 2 + GAP) / (cw + GAP)));
    const spot = () => {
      for (let y = TOP; y + ch <= H - 8; y += 4)
        for (let c = 0; c < maxC; c++) {   // c = 0 is the leftmost column of the neat block, then to the right, then the extra columns further left
          const cc = c < cols ? c : cols - 1 - c, x = x0 + cc * (cw + GAP);
          if (free(x, y)) return [x, y];
        }
      return null;
    };
    keys.forEach((k, i) => {
      let p = spot();
      if (!p && first) { setOn(k, false); return; }   // the first run never covers the user's own widgets: no room = this square stays off
      p = p || [x0 + (i % cols) * (cw + GAP), TOP + Math.floor(i / cols) * (ch + GAP)]; const x = p[0], y = p[1];
      obst.push({l: x - GAP, t: y - GAP, r: x + cw + GAP, b: y + ch + GAP});
      const b = EL[k].getBoundingClientRect(), off = state.offsets[k] || [0, 0];
      state.offsets[k] = [Math.round((off[0] + (x - b.left) / W * 100) * 1000) / 1000, Math.round((off[1] + (y - b.top) / H * 100) * 1000) / 1000];
      if (typeof setOffsetStyle === 'function') setOffsetStyle(k);
    });
    try { save(); } catch (_) {}
    try { if (typeof positionChips === 'function') positionChips(); } catch (_) {}
    return true;
  }
  function setOn(k, v) { if (!state.hidden) return; state.hidden[k] = !v; if (typeof setOffsetStyle === 'function') setOffsetStyle(k); }
  window.sqArrange = arrange;
  window.sqSet = function (on) {   // the whole set: on = switch on the ones that work without extra setup, then arrange
    if (SEC) return;
    const want = on ? KEYS.filter(k => k !== 'wxsq' || shown(k)).filter(k => k !== 'rem' || sq().rem.items.length).filter(k => k !== 'nowp' || HOST_ON) : [];
    KEYS.forEach(k => setOn(k, want.includes(k)));
    commit(); if (on) setTimeout(() => { arrange(); sig = ''; tick(); }, 120);
  };
  /* 2.0, once: the set appears by itself the first time (player, computer, calendar, batteries; the weather waits in the catalogue), arranged right of the big clock */
  if (!SEC && !sq().v2 && state.consentSeen === true) {   // a brand new install gets its layout from the first-run wizard (wiz2.js) instead
    sq().v2 = 1;
    ['nowp', 'rings', 'cal', 'batr'].forEach(k => setOn(k, true));
    try { save(); } catch (_) {}
    setTimeout(() => { arrange(['nowp', 'rings', 'cal', 'batr'], true); sig = ''; tick(); }, 1600);
  }

  /* ================= the card on the WIDGETS page ================= */
  const mk = (t, c, txt) => { const e = document.createElement(t); if (c) e.className = c; if (txt != null) e.textContent = txt; return e; };
  const ICON = {face: '<circle cx="12" cy="12" r="9"/><path d="M12 7v5l3 2"/>', cal: '<rect x="3.5" y="5" width="17" height="15" rx="3"/><path d="M3.5 10h17M8 3v4M16 3v4"/>',
    rings: '<rect x="6" y="6" width="12" height="12" rx="2.5"/><path d="M9.5 3v3M14.5 3v3M9.5 18v3M14.5 18v3M3 9.5h3M3 14.5h3M18 9.5h3M18 14.5h3"/>', wxsq: '<path d="M7 18a4 4 0 0 1 0-8 5 5 0 0 1 9.6-1.4A3.6 3.6 0 1 1 17 18z"/>',
    nowp: '<path d="M9 18V6l11-2v12"/><circle cx="6.5" cy="18" r="2.5"/><circle cx="17.5" cy="16" r="2.5"/>', batr: '<rect x="3" y="7" width="16" height="10" rx="2.5"/><path d="M21 10.5v3M6.5 10v4M9.5 10v4"/>', act: '<path d="M4 20V11M9.3 20V5M14.7 20v-6M20 20V8"/>', rem: '<circle cx="6" cy="7" r="2"/><circle cx="6" cy="17" r="2"/><path d="M11 7h9M11 17h9"/>'};
  window.sqIcons = ICON;
  function homeCard() {
    const pg = document.querySelector('.editor-page[data-page="widgets"]'); if (!pg || SEC) return;
    let c = pg.querySelector('.sq-home');
    if (!c || c._lang !== state.uiLang) {
      if (c) c.remove();
      c = mk('div', 'layout-card s2-card sq-home'); c._lang = state.uiLang;
      c.append(mk('div', 'card-title', L('Квадратні віджети', 'Square widgets')), mk('p', '', L('Маленькі плитки як на телефоні. Натисни, щоб увімкнути чи вимкнути. «Розкласти» ставить їх рівною сіткою праворуч від годинника.', 'Small tiles like on a phone. Click one to switch it on or off. "Arrange" puts them in a neat grid right of the clock.')));
      const g = mk('div', 'sq-hgrid');
      KEYS.forEach(k => {
        const b = mk('button', 'sq-hb'); b.type = 'button'; b.dataset.k = k;
        b.innerHTML = '<svg viewBox="0 0 24 24" aria-hidden="true">' + ICON[k] + '</svg><b>' + esc(L(NAME[k][0], NAME[k][1])) + '</b><i></i>';
        b.onclick = () => { setOn(k, !!(state.hidden && state.hidden[k])); commit(); paintHome(); };
        g.append(b);
      });
      const row = mk('div', 's2-row'), b1 = mk('button', 'wide-btn primary', L('Увімкнути набір і розкласти', 'Switch on the set and arrange')), b2 = mk('button', 'wide-btn', L('Розкласти', 'Arrange')), b3 = mk('button', 'wide-btn', L('Вимкнути всі', 'Switch all off'));
      b1.type = b2.type = b3.type = 'button';
      b1.onclick = () => { window.sqSet(true); setTimeout(paintHome, 200); };
      b2.onclick = () => arrange();
      b3.onclick = () => { window.sqSet(false); paintHome(); };
      row.append(b1, b2, b3); c.append(g, row);
      pg.append(c);
    }
    paintHome();
  }
  function paintHome() { document.querySelectorAll('.sq-hb').forEach(b => b.classList.toggle('on', shown(b.dataset.k))); }
  addEventListener('DOMContentLoaded', () => { if (window.ydPages) ydPages(homeCard); });

  /* ================= cards in the WIDGETS tab (widgets2.js w2Build calls this) ================= */
  window.sqCards = function (root) {
    if (typeof w2Card !== 'function') return;
    let c, b;
    // clock face
    c = w2Card(L('Циферблат', 'Clock face'), L('Круглий стрілковий годинник у квадратній плитці, як на телефоні.', 'A round analog clock in a square tile, like on a phone.'));
    w2Inst(c, 'face'); b = w2El('div', 'w2-box'); c.append(b);
    w2Sw(b, L('Цифри', 'Numerals'), '', () => sq().face.num ? 1 : 0, v => { sq().face.num = v ? 1 : 0; sig = ''; });
    w2Sw(b, L('Секундна стрілка', 'Second hand'), '', () => sq().face.sec ? 1 : 0, v => { sq().face.sec = v ? 1 : 0; sig = ''; });
    TZ0.forEach((_, i) => {   // the cities shown on the 3 x 1 and 3 x 2 tile
      const row = w2El('div', 'wd-row', '<span>' + L('Місто ', 'City ') + (i + 1) + '</span>'), s = w2El('select', 'wd-sel'); TZ.forEach(t => { const o = w2El('option', '', esc(L(t[1], t[2]))); o.value = t[0]; s.append(o); });
      s.onchange = () => { sq().face.tz = TZ0.map((_, j) => j === i ? s.value : tzOf(j)[0]); sig = ''; w2Commit(); }; row.append(s); b.append(row); W2S.push(() => { s.value = tzOf(i)[0]; });
    });
    b.append(w2El('small', 'w2-devnone', L('Міста видно на плитці 3×1 і 3×2.', 'The cities show on the 3×1 and 3×2 tile.'))); root.append(c);
    // computer
    c = w2Card(L('Комп’ютер', 'Computer'), L('Наскільки зайняті процесор, пам’ять, відеокарта й диск.', 'How busy the processor, memory, graphics card and disk are.'));
    w2Inst(c, 'rings'); b = w2El('div', 'w2-box'); c.append(b);
    w2Sw(b, L('Показувати час замість цього', 'Show time instead'), L('Скільки минуло дня, тижня, місяця й року', 'How much of the day, week, month and year has gone'), () => sq().rings.m === 1 ? 1 : 0, v => { sq().rings.m = v ? 1 : 0; sig = ''; });
    w2Sw(b, L('Температура', 'Temperature'), L('Процесор і відеокарта', 'Processor and graphics card'), () => sq().rings.t !== 0 ? 1 : 0, v => { sq().rings.t = v ? 1 : 0; sig = ''; });
    w2Sw(b, L('Частоти й відеопам’ять', 'Clocks and video memory'), L('На плитці від 2×1', 'On a tile of 2×1 and bigger'), () => sq().rings.f !== 0 ? 1 : 0, v => { sq().rings.f = v ? 1 : 0; sig = ''; }); root.append(c);
    // calendar
    c = w2Card(L('Календар', 'Calendar'), L('Маленький календар на місяць. Сьогодні — у колі, крапка — день із нагадуванням. Клацни день, щоб додати нагадування. Стрілки ‹ › з’являються при наведенні.', 'A small month calendar. Today sits in a circle, a dot marks a day with a reminder. Click a day to add one. The ‹ › arrows show up on hover.'));
    w2Inst(c, 'cal'); b = w2El('div', 'w2-box'); c.append(b);
    w2Sw(b, L('Тиждень з понеділка', 'Week starts on Monday'), '', () => sq().cal.mon !== 0 ? 1 : 0, v => { sq().cal.mon = v ? 1 : 0; sig = ''; });
    w2Sw(b, L('Крапки на днях із нагадуваннями', 'Dots on days with reminders'), '', () => sq().cal.dot !== 0 ? 1 : 0, v => { sq().cal.dot = v ? 1 : 0; sig = ''; });
    root.append(c);
    // weather
    c = w2Card(L('Погода (квадрат)', 'Weather (square)'), L('Температура великими цифрами, а фон — небо за вікном: сонце, ніч, хмари, дощ, сніг. Місто — у картці «Погода».', 'The temperature in big digits on a background of the sky outside: sun, night, clouds, rain, snow. The city is set in the Weather card.'));
    w2Inst(c, 'wxsq'); b = w2El('div', 'w2-box'); c.append(b);
    w2Sw(b, L('Подробиці', 'Details'), L('Як відчувається, вологість, вітер', 'Feels like, humidity, wind'), () => sq().wxsq.f ? 1 : 0, v => { sq().wxsq.f = v ? 1 : 0; sig = ''; });
    w2Sw(b, L('Імовірність дощу', 'Chance of rain'), '', () => sq().wxsq.p ? 1 : 0, v => { sq().wxsq.p = v ? 1 : 0; sig = ''; }); root.append(c);
    // now playing
    c = w2Card(L('Зараз грає', 'Now playing'), L('Обкладинка на всю плитку, назва, прогрес і кнопки. Працює з будь-яким плеєром Windows (Spotify, браузер…).', 'The cover fills the tile, with title, progress and buttons. Works with any Windows player (Spotify, a browser…).'));
    w2Inst(c, 'nowp'); b = w2El('div', 'w2-box'); c.append(b);
    w2Sw(b, L('Колір з обкладинки', 'Colour of the cover'), '', () => sq().nowp.c !== 0 ? 1 : 0, v => { sq().nowp.c = v ? 1 : 0; sig = ''; });
    w2Sw(b, L('Довга назва біжить', 'A long title runs'), L('Коли починається пісня і під мишкою', 'When a song starts and under the mouse'), () => sq().nowp.m !== 0 ? 1 : 0, v => { sq().nowp.m = v ? 1 : 0; sig = ''; }); root.append(c);
    // batteries
    c = w2Card(L('Батареї', 'Batteries'), L('Кільця заряду: ноутбук і Bluetooth-пристрої (навушники, мишка, телефон). Які саме показувати — у картці «Віджет заряду».', 'Charge rings: the laptop and Bluetooth gadgets (headphones, mouse, phone). Which ones to show is set in the Battery widget card.'));
    w2Inst(c, 'batr'); b = w2El('div', 'w2-box'); c.append(b);
    w2Sw(b, L('Ноутбук', 'Laptop'), '', () => state.pct.lap, v => { state.pct.lap = v; sig = ''; });
    w2Sw(b, L('Бездротові пристрої', 'Wireless devices'), L('Навушники, мишка, геймпад, телефон', 'Headphones, mouse, gamepad, phone'), () => state.pct.dev, v => { state.pct.dev = v; sig = ''; }); root.append(c);
    ydAct.card(root);
    // reminders
    c = w2Card(L('Нагадування', 'Reminders'), L('Короткий список справ із датою. На столі клацни кружечок — і справу зроблено.', 'A short to-do list with dates. Click the ring on the desktop to tick one off.'));
    w2Inst(c, 'rem'); b = w2El('div', 'w2-box'); c.append(b);
    const add = w2El('div', 'sq-ed-add'), tx = w2El('input'), dt = w2El('input'), ab = w2El('button', 'wide-btn primary ex-inline', L('Додати', 'Add'));
    tx.type = 'text'; tx.maxLength = 60; tx.placeholder = L('Що нагадати?', 'Remind me to…'); tx.autocomplete = 'off'; tx.spellcheck = false; dt.type = 'date'; ab.type = 'button';
    add.append(tx, dt, ab); b.append(add);
    const list = w2El('div', 'sq-ed-list'); b.append(list);
    const st = w2El('div', 'ex-status'); b.append(st);
    const doAdd = () => {
      const t = tx.value.trim(); if (!t) { tx.focus(); return; }
      const R = sq().rem; if (R.items.length >= (typeof SQ_MAX !== 'undefined' ? SQ_MAX : 30)) { st.textContent = L('Забагато нагадувань — прибери зроблені.', 'Too many reminders — clear the done ones.'); return; }
      R.items.push({id: 'r' + Date.now().toString(36) + Math.random().toString(36).slice(2, 5), t: t.slice(0, 60), d: /^\d{4}-\d\d-\d\d$/.test(dt.value) ? dt.value : '', done: false});
      tx.value = ''; st.textContent = ''; if (state.hidden.rem) setOn('rem', true);
      commit(); tx.focus();
    };
    ab.onclick = doAdd; tx.onkeydown = e => { if (e.key === 'Enter') { e.preventDefault(); doAdd(); } };
    W2S.push(() => {
      const s = JSON.stringify(sq().rem.items) + state.uiLang; if (list._s === s) return; list._s = s; list.textContent = '';
      sq().rem.items.forEach(r => {
        const row = w2El('div', 'sq-ed-row' + (r.done ? ' sq-done' : '')), ck = w2El('button', '', r.done ? '☑' : '☐'), sp = w2El('span'), sm = w2El('small'), del = w2El('button', '', '×');
        ck.type = del.type = 'button'; ck.title = L('Готово / не готово', 'Done / not done'); del.title = L('Видалити', 'Delete');
        sp.textContent = r.t; sm.textContent = r.d ? due(r.d)[0] : '';
        ck.onclick = () => { r.done = !r.done; commit(); };
        del.onclick = () => { sq().rem.items = sq().rem.items.filter(x => x !== r); commit(); };
        row.append(ck, sp, sm, del); list.append(row);
      });
      if (!sq().rem.items.length) list.append(w2El('small', 'w2-devnone', L('Поки порожньо.', 'Nothing yet.')));
    });
    w2Sw(b, L('Лише сьогоднішні', 'Only for today'), L('Разом із простроченими та без дати', 'With the late ones and the ones without a date'), () => sq().rem.td ? 1 : 0, v => { sq().rem.td = v ? 1 : 0; sig = ''; });
    w2Sw(b, L('Ховати зроблені', 'Hide the done ones'), '', () => sq().rem.hd ? 1 : 0, v => { sq().rem.hd = v ? 1 : 0; sig = ''; });
    const cl = w2El('button', 'wide-btn', L('Прибрати всі зроблені', 'Clear all done')); cl.type = 'button';
    cl.onclick = () => { sq().rem.items = sq().rem.items.filter(x => !x.done); commit(); }; b.append(cl);
    root.append(c);
  };
  if (typeof w2Build === 'function' && $('w2Root') && $('w2Root').childElementCount) try { w2Build(); } catch (_) {}   // the tab was built before this file loaded
})();
