/* sq2.js - Yamato 2.0: the small SQUARE widgets (agreed idea: "like Familiar"). Six of them, all 200 x 200 by default:
   - cal   CALENDAR: the month, today in an accent circle, a dot on days with an open reminder; ‹ › other months (back to today after a minute / click on the year)
   - rem   REMINDERS: open count + a short list, the ring ticks one off. Added / removed in Settings -> Widgets
   - face  CLOCK FACE: a round analog dial (numerals, smooth second hand, date window)
   - rings RINGS: day / week / month / year as four activity rings, the day % in the middle
   - nowp  NOW PLAYING: the cover fills the tile, title / artist, a thin progress line, prev / play / next (the host's media session)
   - wxsq  WEATHER: big temperature, icon, the sky as the background (sun, night, clouds, rain, snow, storm). Data from weather.js
   state.sq = {cal, rem, face, v2} (sanitizeSq in script.js). They are normal widgets: move, resize (wresize.js), hide, tidy (simple2.js), widget family (yd15.css).
   HOME gets a card "Square widgets": switch each one + "Arrange" (a neat grid right of the big clock). */
(function () {
  'use strict';
  if (typeof state === 'undefined') return;
  const $ = id => document.getElementById(id), UA = () => state.uiLang !== 'EN', L = (u, e) => UA() ? u : e;
  const SEC = typeof SECONDARY !== 'undefined' && SECONDARY, HOST_ON = typeof HOST !== 'undefined' && !!HOST;
  const KEYS = ['face', 'cal', 'rings', 'wxsq', 'nowp', 'batr', 'rem'];
  const NAME = {face: ['Циферблат', 'Clock face'], cal: ['Календар', 'Calendar'], rings: ['Кільця', 'Rings'], wxsq: ['Погода', 'Weather'], nowp: ['Зараз грає', 'Now playing'], batr: ['Батареї', 'Batteries'], rem: ['Нагадування', 'Reminders']};
  const EL = {}; KEYS.forEach(k => { EL[k] = $(k + 'Widget'); });
  const esc = s => String(s).replace(/[&<>"']/g, c => ({'&': '&amp;', '<': '&lt;', '>': '&gt;', '"': '&quot;', "'": '&#39;'}[c]));
  const sq = () => { if (!state.sq || typeof state.sq !== 'object') state.sq = {}; const q = state.sq;
    if (!q.cal) q.cal = {mon: 1, dot: 1}; if (!q.rem) q.rem = {items: [], hd: 0}; if (!q.face) q.face = {num: 1, sec: 1, date: 1}; return q; };
  const pad = n => (n < 10 ? '0' : '') + n;
  const dkey = d => d.getFullYear() + '-' + pad(d.getMonth() + 1) + '-' + pad(d.getDate());
  const loc = () => UA() ? 'uk-UA' : 'en-GB';
  const fmt = (o, d) => { try { return new Intl.DateTimeFormat(loc(), o).format(d); } catch (_) { return ''; } };
  const busy = () => document.body.classList.contains('move-mode');   // while moving widgets a click must not do anything
  const shown = k => EL[k] && !(state.hidden && state.hidden[k]);
  const wgs = () => parseFloat(getComputedStyle(document.documentElement).getPropertyValue('--wgs')) || 1;
  function commit() { if (SEC) return; try { save(); } catch (_) {} sig = ''; tick(); if (typeof W2S !== 'undefined') W2S.forEach(f => { try { f(); } catch (_) {} }); }
  const SVG = 'http://www.w3.org/2000/svg';

  /* ================= CALENDAR ================= */
  let calOff = 0, calT = 0;
  function calNav(d) { calOff = d ? calOff + d : 0; clearTimeout(calT); if (calOff) calT = setTimeout(() => { calOff = 0; sig = ''; tick(); }, 60000); sig = ''; tick(); }
  function calRender(el) {
    const C = sq().cal, now = new Date(), base = new Date(now.getFullYear(), now.getMonth() + calOff, 1), y = base.getFullYear(), m = base.getMonth();
    const mon = C.mon !== 0, first = (base.getDay() + (mon ? 6 : 0)) % 7, days = new Date(y, m + 1, 0).getDate(), today = calOff ? -1 : now.getDate();
    const dots = {}; if (C.dot !== 0) sq().rem.items.forEach(r => { if (!r.done && r.d && r.d.slice(0, 7) === y + '-' + pad(m + 1)) dots[+r.d.slice(8)] = 1; });
    let h = '<div class="sq-in"><div class="sq-head"><span>' + esc(fmt({month: 'long'}, base) || String(m + 1)) + '</span><span class="sq-nav"><button type="button" data-nav="-1" aria-label="' + L('Попередній місяць', 'Previous month') + '">‹</button>' +
      '<span class="sq-sub sq-yr" data-nav="0">' + y + '</span><button type="button" data-nav="1" aria-label="' + L('Наступний місяць', 'Next month') + '">›</button></span></div><div class="sq-grid">';
    for (let i = 0; i < 7; i++) {
      const wd = new Date(2024, 0, (mon ? 1 : 7) + i);   // 1 Jan 2024 was a Monday, 7 Jan a Sunday
      h += '<span class="sq-wd' + (wd.getDay() % 6 === 0 ? ' sq-we' : '') + '">' + esc(fmt({weekday: 'narrow'}, wd) || '·') + '</span>';
    }
    for (let i = 0; i < first; i++) h += '<span></span>';
    for (let d = 1; d <= days; d++) {
      const dw = new Date(y, m, d).getDay();
      h += '<span class="sq-day' + (dw % 6 === 0 ? ' sq-we' : '') + (d === today ? ' sq-today' : '') + (dots[d] ? ' sq-dot' : '') + '">' + d + '</span>';   // own prefix: .dot / .we already exist elsewhere
    }
    for (let i = first + days; i < 42; i++) h += '<span></span>';   // always 6 rows: the tile never jumps
    el.innerHTML = h + '</div></div>';
    el.classList.toggle('sq-away', !!calOff);
    if (isWide(el)) {   // 2.0 stage 5: today big + the next open reminders
      const nx = sq().rem.items.filter(r => !r.done && r.d && r.d >= dkey(now)).sort((a, b) => a.d < b.d ? -1 : 1).slice(0, 3);
      el.insertAdjacentHTML('beforeend', '<div class="sq-side sq-cal-side"><span class="sq-sd-w">' + esc(fmt({weekday: 'long'}, now)) + '</span><b class="sq-sd-n">' + now.getDate() + '</b><span class="sq-sd-m">' + esc(fmt({month: 'long', year: 'numeric'}, now)) + '</span>' +
        (nx.length ? '<div class="sq-sd-list">' + nx.map(r => '<div><i></i><span>' + esc(r.t) + '</span><em>' + esc(due(r.d)[0]) + '</em></div>').join('') + '</div>' : '<div class="sq-sd-free">' + L('Жодних нагадувань', 'No reminders') + '</div>') + '</div>');
    }
  }
  if (EL.cal) EL.cal.addEventListener('click', e => { const b = e.target.closest('[data-nav]'); if (!b || busy()) return; e.stopPropagation(); calNav(+b.dataset.nav); });

  /* ================= REMINDERS ================= */
  function due(d) {
    if (!d) return ['', ''];
    const t = dkey(new Date()), tm = new Date(); tm.setDate(tm.getDate() + 1);
    if (d === t) return [L('сьогодні', 'today'), 'sq-now'];
    if (d === dkey(tm)) return [L('завтра', 'tomorrow'), ''];
    const s = fmt({day: 'numeric', month: 'short'}, new Date(+d.slice(0, 4), +d.slice(5, 7) - 1, +d.slice(8))) || d;
    return [s.replace(/\.$/, ''), d < t ? 'sq-late' : ''];
  }
  function remRender(el) {
    const R = sq().rem, k = r => (r.done ? 2 : 0) + (r.d ? 0 : 1);
    const list = R.items.filter(r => !(R.hd && r.done)).slice().sort((a, b) => k(a) - k(b) || (a.d < b.d ? -1 : a.d > b.d ? 1 : 0)), open = R.items.filter(r => !r.done).length;
    const g = wgs(), kk = +el.style.getPropertyValue('--sq-k') || 1;
    const room = Math.max(1, Math.floor(((el.clientHeight - 28 * g) / (g * kk) - 30 - 36) / 19));   // how many rows fit (padding, the header, the count row)
    let h = '<div class="sq-in"><div class="sq-head"><span>' + L('Нагадування', 'Reminders') + '</span>' + (SEC ? '' : '<button type="button" class="sq-radd" aria-label="' + L('Додати нагадування', 'Add a reminder') + '" title="' + L('Додати нагадування', 'Add a reminder') + '">+</button>') + '</div><div class="sq-rtop"><span class="sq-ric"><i></i></span><b class="sq-rn">' + open + '</b></div><div class="sq-list">';
    if (!list.length) h += '<div class="sq-empty">' + (R.items.length ? L('Усе зроблено ✓', 'All done ✓') : L('Натисни +, щоб додати', 'Press + to add one')) + '</div>';
    const show = list.length > room ? list.slice(0, room - 1) : list;
    show.forEach(r => {
      const [dt, dc] = due(r.done ? '' : r.d);
      h += '<div class="sq-it' + (r.done ? ' sq-done' : '') + '" data-id="' + esc(r.id) + '"><button type="button" class="sq-ck" aria-label="' + L('Готово', 'Done') + '"></button><span class="sq-tx">' + esc(r.t) + '</span>' + (dt ? '<span class="sq-due ' + dc + '">' + esc(dt) + '</span>' : '') + (SEC ? '' : '<button type="button" class="sq-rdel" aria-label="' + L('Видалити', 'Delete') + '">×</button>') + '</div>';
    });
    if (list.length > show.length) h += '<div class="sq-more">+ ' + (list.length - show.length) + ' ' + L('ще', 'more') + '</div>';
    el.innerHTML = h + '</div></div>';
  }
  /* 2.0 stage 5: add a reminder right on the desktop: "+" opens a small form inside the tile (text + no date / today / tomorrow), Enter saves, Esc closes */
  let remEd = null;
  function remForm(el) {
    const tm = new Date(); tm.setDate(tm.getDate() + 1);
    const opts = [['', L('Без дати', 'No date')], [dkey(new Date()), L('Сьогодні', 'Today')], [dkey(tm), L('Завтра', 'Tomorrow')]];
    remEd = {d: remEd ? remEd.d : ''};
    el.innerHTML = '<div class="sq-in sq-rform"><div class="sq-head"><span>' + L('Нове нагадування', 'New reminder') + '</span><button type="button" class="sq-rx" aria-label="' + L('Закрити', 'Close') + '">×</button></div>' +
      '<input class="sq-rin" maxlength="60" autocomplete="off" spellcheck="false" placeholder="' + L('Що нагадати?', 'Remind me to…') + '">' +
      '<div class="sq-rdates">' + opts.map(o => '<button type="button" data-d="' + o[0] + '" class="' + (o[0] === remEd.d ? 'on' : '') + '">' + esc(o[1]) + '</button>').join('') + '</div>' +
      '<button type="button" class="sq-rok">' + L('Додати', 'Add') + '</button></div>';
    const inp = el.querySelector('.sq-rin'); setTimeout(() => { try { inp.focus({preventScroll: true}); } catch (_) {} }, 30);
    inp.addEventListener('keydown', e => { if (e.key === 'Enter') { e.preventDefault(); remSave(el); } else if (e.key === 'Escape') { e.preventDefault(); e.stopPropagation(); remEd = null; sig = ''; tick(); } });
  }
  function remSave(el) {
    const inp = el.querySelector('.sq-rin'), t = inp ? inp.value.replace(/[\u0000-\u001f]/g, ' ').trim().slice(0, 60) : '';
    if (!t) { if (inp) inp.focus(); return; }
    const R = sq().rem; if (R.items.length >= (typeof SQ_MAX !== 'undefined' ? SQ_MAX : 40)) { if (typeof toast === 'function') toast(L('Забагато нагадувань', 'Too many reminders')); return; }
    R.items.push({id: 'r' + Date.now().toString(36).slice(-6) + Math.random().toString(36).slice(2, 5), t, d: remEd ? remEd.d : '', done: false});
    remEd = null; commit();
  }
  window.sqRemAdd = () => { if (shown('rem') && EL.rem) remForm(EL.rem); };
  if (EL.rem) EL.rem.addEventListener('click', e => {
    if (busy() || SEC) return;
    if (e.target.closest('.sq-radd')) { e.stopPropagation(); remForm(EL.rem); return; }
    if (e.target.closest('.sq-rx')) { e.stopPropagation(); remEd = null; sig = ''; tick(); return; }
    const dd = e.target.closest('.sq-rdates [data-d]'); if (dd) { e.stopPropagation(); remEd.d = dd.dataset.d; EL.rem.querySelectorAll('.sq-rdates button').forEach(x => x.classList.toggle('on', x === dd)); const i = EL.rem.querySelector('.sq-rin'); if (i) i.focus(); return; }
    if (e.target.closest('.sq-rok')) { e.stopPropagation(); remSave(EL.rem); return; }
    const del = e.target.closest('.sq-rdel'); if (del) { e.stopPropagation(); const it = del.closest('.sq-it'), R = sq().rem, i = it ? R.items.findIndex(x => x.id === it.dataset.id) : -1; if (i >= 0) { R.items.splice(i, 1); commit(); } return; }
    const b = e.target.closest('.sq-ck'); if (!b) return;
    const it = b.closest('.sq-it'), r = it && sq().rem.items.find(x => x.id === it.dataset.id); if (!r) return;
    e.stopPropagation(); r.done = !r.done;
    if (r.done) { it.classList.add('sq-done', 'sq-pulse'); setTimeout(commit, 380); } else commit();   // let the tick animation play before the list is redrawn
  });

  /* ================= CLOCK FACE ================= */
  const FACE = {};
  function faceBuild(el) {
    const F = sq().face;
    let s = '<svg class="sq-dial" viewBox="0 0 100 100" aria-hidden="true"><circle class="sq-fc" cx="50" cy="50" r="48"/>';
    for (let i = 0; i < 60; i++) { const big = i % 5 === 0; if (F.num && big) continue; s += '<line class="' + (big ? 'sq-tk5' : 'sq-tk') + '" x1="50" y1="' + (big ? 5.5 : 4.5) + '" x2="50" y2="' + (big ? 11 : 7.5) + '" transform="rotate(' + i * 6 + ' 50 50)"/>'; }
    if (F.num) for (let i = 1; i <= 12; i++) { const a = i * Math.PI / 6, x = 50 + Math.sin(a) * 38.5, y = 50 - Math.cos(a) * 38.5; s += '<text class="sq-num' + (i % 3 === 0 ? ' sq-num3' : '') + '" x="' + x.toFixed(2) + '" y="' + y.toFixed(2) + '">' + i + '</text>'; }
    /* Stage 1 (B): no date window any more. It sat between the hub and the 3 with a nearly invisible frame and on the 1st of the month read as a
       stray "1" inside the dial; the user asked to remove the date from the dial completely (state.sq.face.date is ignored) */
    s +='<g class="sq-hh"><line x1="50" y1="54" x2="50" y2="27"/></g><g class="sq-mh"><line x1="50" y1="56" x2="50" y2="13"/></g>' +
      (F.sec ? '<g class="sq-sh"><line x1="50" y1="60" x2="50" y2="9"/><circle cx="50" cy="50" r="2.4"/></g>' : '') + '<circle class="sq-hub" cx="50" cy="50" r="1.6"/></svg>';
    el.innerHTML = '<div class="sq-in sq-face-in">' + s + '</div>' + (isWide(el) ? '<div class="sq-side sq-face-side"><b class="sq-sd-t"></b><span class="sq-sd-w"></span></div>' : '');
    FACE.dt = el.querySelector('.sq-sd-t'); FACE.dw = el.querySelector('.sq-face-side .sq-sd-w');
    FACE.h = el.querySelector('.sq-hh'); FACE.m = el.querySelector('.sq-mh'); FACE.s = el.querySelector('.sq-sh');
  }
  function faceTick() {
    if (!FACE.h) return;
    const n = new Date(), sec = n.getHours() * 3600 + n.getMinutes() * 60 + n.getSeconds();   // seconds since midnight: the angle only grows, so the CSS turn never spins backwards
    FACE.h.setAttribute('transform', 'rotate(' + (sec / 120).toFixed(2) + ' 50 50)');
    FACE.m.setAttribute('transform', 'rotate(' + (sec / 10).toFixed(2) + ' 50 50)');
    if (FACE.s) FACE.s.style.transform = 'rotate(' + sec * 6 + 'deg)';
    if (FACE.dt) { const t = fmt({hour: '2-digit', minute: '2-digit', hour12: !!(state.clk && state.clk.h12)}, n); if (FACE.dt.textContent !== t) { FACE.dt.textContent = t; FACE.dw.textContent = fmt({weekday: 'long', day: 'numeric', month: 'long'}, n); } }
  }

  /* ================= RINGS ================= */
  const RG = {}, RG_R = [44, 34.5, 25, 15.5];
  function ringsBuild(el) {
    let s = '<svg class="sq-rg" viewBox="0 0 100 100" aria-hidden="true">';
    RG_R.forEach((r, i) => { s += '<circle class="sq-rt sq-c' + i + '" cx="50" cy="50" r="' + r + '"/><circle class="sq-rv sq-c' + i + '" cx="50" cy="50" r="' + r + '" pathLength="100" stroke-dasharray="0 100"/>'; });
    s += '</svg>';
    const lab = [L('День', 'Day'), L('Тиждень', 'Week'), L('Місяць', 'Month'), L('Рік', 'Year')];
    el.innerHTML = '<div class="sq-in sq-rings-in"><div class="sq-rbox">' + s + '<div class="sq-rc"><b></b><small>' + L('дня', 'of day') + '</small></div></div><div class="sq-leg">' +
      lab.map((n, i) => '<span class="sq-c' + i + '" title="' + esc(n) + '"><i></i><em>' + esc(n.slice(0, 1)) + '</em><b></b></span>').join('') + '</div></div>';
    RG.v = [...el.querySelectorAll('.sq-rv')]; RG.c = el.querySelector('.sq-rc b'); RG.l = [...el.querySelectorAll('.sq-leg b')]; RG.last = '';
  }
  function ringsVals() {
    const n = new Date(), t = n.getTime(), d0 = new Date(n.getFullYear(), n.getMonth(), n.getDate()), mon = sq().cal.mon !== 0;
    const w0 = new Date(d0); w0.setDate(w0.getDate() - ((n.getDay() + (mon ? 6 : 0)) % 7));
    const m0 = new Date(n.getFullYear(), n.getMonth(), 1), m1 = new Date(n.getFullYear(), n.getMonth() + 1, 1), y0 = new Date(n.getFullYear(), 0, 1), y1 = new Date(n.getFullYear() + 1, 0, 1);
    return [(t - d0) / 864e5, (t - w0) / (7 * 864e5), (t - m0) / (m1 - m0), (t - y0) / (y1 - y0)].map(v => Math.max(0, Math.min(1, v)) * 100);
  }
  function ringsTick() {
    if (!RG.v) return;
    const v = ringsVals(), k = v.map(x => x.toFixed(1)).join(); if (k === RG.last) return; RG.last = k;
    v.forEach((p, i) => { RG.v[i].setAttribute('stroke-dasharray', Math.max(.01, p).toFixed(2) + ' 100'); RG.l[i].textContent = Math.floor(p); });
    RG.c.textContent = Math.floor(v[0]) + '%';
  }

  /* ================= NOW PLAYING ================= */
  const NP = {};
  const mdOn = () => typeof MD !== 'undefined';
  function npBuild(el) {
    el.innerHTML = '<div class="sq-np-bg"></div><div class="sq-in sq-np-in"><div class="sq-np-top"><span class="sq-np-art"><i>♪</i></span><span class="sq-np-eq" aria-hidden="true"><i></i><i></i><i></i></span></div>' +
      '<div class="sq-np-meta"><b class="sq-np-t"></b><span class="sq-np-a"></span></div><div class="sq-np-bar"><i></i></div>' +
      '<div class="sq-np-ctl"><button type="button" data-k="prev" aria-label="' + L('Попередній', 'Previous') + '"><svg viewBox="0 0 24 24"><path d="M7 6v12M18 6l-8 6 8 6z"/></svg></button>' +
      '<button type="button" data-k="play" class="sq-np-pp" aria-label="' + L('Грати / пауза', 'Play / pause') + '"><svg viewBox="0 0 24 24"><path class="sq-pl" d="M8 5.5v13l11-6.5z"/><path class="sq-pa" d="M8 5.5v13M16 5.5v13"/></svg></button>' +
      '<button type="button" data-k="next" aria-label="' + L('Наступний', 'Next') + '"><svg viewBox="0 0 24 24"><path d="M17 6v12M6 6l8 6-8 6z"/></svg></button></div></div>';
    NP.bg = el.querySelector('.sq-np-bg'); NP.art = el.querySelector('.sq-np-art'); NP.t = el.querySelector('.sq-np-t'); NP.a = el.querySelector('.sq-np-a'); NP.bar = el.querySelector('.sq-np-bar i'); NP.src = null; NP.tt = null;
  }
  function npTick() {
    const el = EL.nowp; if (!NP.t || !el) return;
    const ok = mdOn() && MD.ok && (MD.t || MD.a), play = ok && MD.st === 4;
    const src = ok ? (MD.art || MD.web || '') : '';
    if (src !== NP.src) {
      NP.src = src; const u = src ? 'url("' + src.replace(/["\\\n\r]/g, '') + '")' : '';
      NP.bg.style.backgroundImage = u; NP.art.style.backgroundImage = u; el.classList.toggle('sq-np-has', !!src);
    }
    const tt = ok ? (MD.t || '') + '\n' + (MD.a || MD.app || '') : '';
    if (tt !== NP.tt) {
      NP.tt = tt;
      NP.t.textContent = ok ? (MD.t || MD.app || '') : L('Нічого не грає', 'Nothing playing');
      NP.a.textContent = ok ? (MD.a || MD.app || '') : (HOST_ON ? L('Увімкни музику в будь-якому плеєрі', 'Play music in any player') : L('Потрібна програма YamatoDesktop.exe', 'Needs YamatoDesktop.exe'));
    }
    let p = 0; if (ok && MD.len > 0) { const pos = (+MD.pos0 || 0) + (MD.st === 4 && MD.at ? (performance.now() - MD.at) / 1000 : 0); p = Math.max(0, Math.min(100, pos / MD.len * 100)); }
    NP.bar.style.width = p.toFixed(2) + '%';
    el.classList.toggle('sq-np-play', !!play); el.classList.toggle('sq-np-idle', !ok);
  }
  if (EL.nowp) EL.nowp.addEventListener('click', e => {
    const b = e.target.closest('[data-k]'); if (!b || busy() || SEC) return; e.stopPropagation();
    if (typeof mwKey === 'function') mwKey(b.dataset.k); if (typeof mdBurst === 'function') mdBurst();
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
  function wxRender(el) {
    const d = window.wtData ? wtData() : null, W = state.weather || {};
    let h;
    if (!d || d.error || !d.current) {
      const msg = !d ? L('Завантажую погоду…', 'Loading weather…') : L('Немає погоди. Обери місто: Віджети → Погода.', 'No weather. Pick a city: Widgets → Weather.');
      h = '<div class="sq-in sq-wx-in"><div class="sq-head"><span>' + L('Погода', 'Weather') + '</span></div><div class="sq-empty">' + msg + '</div></div>';
      el.dataset.sky = 'cloud';
    } else {
      const c = d.current, dy = d.daily || {}, hr = new Date().getHours(), night = hr < 6 || hr >= 20, T = v => window.wtTemp ? wtTemp(v) : Math.round(v);
      const hi = dy.temperature_2m_max ? T(dy.temperature_2m_max[0]) : '', lo = dy.temperature_2m_min ? T(dy.temperature_2m_min[0]) : '';
      el.dataset.sky = wxKind(c.weather_code | 0, night);
      h = '<div class="sq-in sq-wx-in"><div class="sq-wx-top"><span class="sq-wx-city">' + esc(d.city || W.city || '') + '</span><span class="sq-wx-ic">' + (window.wtIcon ? wtIcon(c.weather_code) : '') + '</span></div>' +
        '<div class="sq-wx-t">' + T(c.temperature_2m) + '°</div><div class="sq-wx-bot"><span class="sq-wx-d">' + esc(window.wtDesc ? wtDesc(c.weather_code) : '') + '</span>' +
        (hi !== '' ? '<span class="sq-wx-hl">↑' + hi + '° ↓' + lo + '°</span>' : '') + '</div></div>';
      if (isWide(el) && dy.time && dy.temperature_2m_max) {   // 2.0 stage 5: the next three days on the right
        let f = ''; for (let i = 1; i <= 3 && i < dy.time.length; i++) { const dd = new Date(dy.time[i] + 'T12:00'); f += '<div class="sq-fc-d"><span>' + esc(fmt({weekday: 'short'}, dd)) + '</span><i>' + (window.wtIcon && dy.weather_code ? wtIcon(dy.weather_code[i]) : '') + '</i><b>' + T(dy.temperature_2m_max[i]) + '°</b><em>' + T(dy.temperature_2m_min[i]) + '°</em></div>'; }
        h += '<div class="sq-side sq-wx-side">' + f + '</div>';
      }
    }
    el.innerHTML = h;
  }

  /* ================= BATTERIES (like the phone's Batteries widget): the laptop + Bluetooth gadgets with a level, up to four rings ================= */
  let batSig = '';
  function batRender(el, force) {
    const items = typeof pbShown === 'function' ? pbShown().slice(0, 4) : [];
    const s = state.uiLang + '|' + items.map(i => i.k + i.n + Math.round(i.p) + (i.c ? 'c' : '')).join('~') + '|' + (typeof PB !== 'undefined' && PB.got + '' + PB.bt);
    if (s === batSig && !force && el.firstChild) return; batSig = s;
    if (!items.length) {
      const hint = (typeof PB !== 'undefined' && PB.bt === false && L('Bluetooth вимкнено', 'Bluetooth is off')) || (typeof pctHint === 'function' && pctHint()) || L('Шукаю батареї…', 'Looking for batteries…');
      el.innerHTML = '<div class="sq-in"><div class="sq-head"><span>' + L('Батареї', 'Batteries') + '</span></div><div class="sq-empty">' + esc(hint) + '</div></div>';
      return;
    }
    const one = it => {
      const m = /^(\S+)\s+(.*)$/.exec(it.n) || [0, '🔋', it.n], v = Math.max(0, Math.min(100, it.p));
      return '<div class="sq-bt' + (v <= 20 && !it.c ? ' sq-low' : '') + (it.c ? ' sq-chg' : '') + '" title="' + esc(m[2]) + '"><span class="sq-btr"><svg viewBox="0 0 40 40"><circle class="sq-btt" cx="20" cy="20" r="16.5"/><circle class="sq-btv" cx="20" cy="20" r="16.5" pathLength="100" stroke-dasharray="' + v.toFixed(1) + ' 100"/></svg><i>' + m[1] + '</i>' + (it.c ? '<em>⚡</em>' : '') + '</span><b>' + Math.round(v) + '%</b></div>';
    };
    /* Stage 1 (L): only the laptop and the Bluetooth radio is off -> say so, otherwise "where are my headphones?" has no answer */
    const off = items.length === 1 && items[0].lap && typeof PB !== 'undefined' && PB.bt === false;
    el.innerHTML = '<div class="sq-in sq-bat-in sq-bn' + items.length + '">' + items.map(one).join('') + (off ? '<div class="sq-btoff">' + L('Bluetooth вимкнено', 'Bluetooth is off') + '</div>' : '') + '</div>';
  }

  /* ================= drawing ================= */
  /* the content grows with the tile: a tile made bigger by its corner gets bigger content, not empty space (k = 1 at 200 x 200) */
  /* 2.0 stage 5: a tile at least 1.6 times wider than tall (2 x 1) gets the WIDE layout: the square part on the left, more on the right */
  function scale(el) { if (!el || !el.clientWidth) return ''; const k = Math.max(.8, Math.min(2.6, Math.min(el.clientWidth, el.clientHeight) / (200 * wgs()))).toFixed(2); if (el.style.getPropertyValue('--sq-k') !== k) el.style.setProperty('--sq-k', k);
    const wide = el.clientWidth >= el.clientHeight * 1.6; if (el.classList.contains('sq-wide') !== wide) el.classList.toggle('sq-wide', wide); return k + (wide ? 'w' : ''); }
  const isWide = el => !!el && el.classList.contains('sq-wide');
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
      '|' + (EL.rem ? EL.rem.clientHeight : 0) + '|' + (state.weather && state.weather.unit) + '|' + (wd ? (wd.error ? 'e' : JSON.stringify(wd.current)) : '-');
    if (s !== sig) {
      sig = s; NP.tt = null;
      if (shown('cal')) calRender(EL.cal);
      if (shown('rem') && !remEd) remRender(EL.rem);
      if (shown('face')) faceBuild(EL.face);
      if (shown('rings')) ringsBuild(EL.rings);
      if (shown('nowp') && !NP.t) npBuild(EL.nowp);
      if (shown('wxsq')) wxRender(EL.wxsq);
      if (shown('batr')) batRender(EL.batr, true);
      if (EL.nowp && !NP.t) npBuild(EL.nowp);
    }
    if (shown('batr')) { if (typeof pbPoll === 'function') pbPoll(); batRender(EL.batr); }   // pbPoll asks the host at most every 10 s
    if (shown('face')) faceTick();
    if (shown('rings')) ringsTick();
    if (shown('nowp')) npTick();
  }
  setInterval(() => { if (document.hidden) return; tick(); if (++slow % 2 === 0) npPoll(); }, 1000);
  tick(); npPoll();
  window.sqTick = () => { sig = ''; tick(); };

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
    const edge = $('edgeUi'), er = edge && edge.offsetWidth ? edge.getBoundingClientRect() : null;
    let right = W - M; if (er && er.left > W * .6 && er.top < TOP + ch * 3) right = Math.min(right, er.left - GAP);   // keep clear of the EDIT buttons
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
    if (er) add(er);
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
    const want = on ? KEYS.filter(k => k !== 'rem' || sq().rem.items.length).filter(k => k !== 'nowp' || HOST_ON) : [];
    KEYS.forEach(k => setOn(k, want.includes(k)));
    commit(); if (on) setTimeout(() => { arrange(); sig = ''; tick(); }, 120);
  };
  /* 2.0, once: the set appears by itself the first time (clock face, calendar, rings), arranged right of the big clock */
  if (!SEC && !sq().v2 && state.consentSeen === true) {   // a brand new install gets its layout from the first-run wizard (wiz2.js) instead
    sq().v2 = 1;
    ['face', 'cal', 'rings'].forEach(k => setOn(k, true));
    try { save(); } catch (_) {}
    setTimeout(() => { arrange(['face', 'cal', 'rings'], true); sig = ''; tick(); }, 1600);
  }

  /* ================= HOME card (simple2.js page "home") ================= */
  const mk = (t, c, txt) => { const e = document.createElement(t); if (c) e.className = c; if (txt != null) e.textContent = txt; return e; };
  const ICON = {face: '<circle cx="12" cy="12" r="9"/><path d="M12 7v5l3 2"/>', cal: '<rect x="3.5" y="5" width="17" height="15" rx="3"/><path d="M3.5 10h17M8 3v4M16 3v4"/>',
    rings: '<circle cx="12" cy="12" r="9"/><circle cx="12" cy="12" r="5"/>', wxsq: '<path d="M7 18a4 4 0 0 1 0-8 5 5 0 0 1 9.6-1.4A3.6 3.6 0 1 1 17 18z"/>',
    nowp: '<path d="M9 18V6l11-2v12"/><circle cx="6.5" cy="18" r="2.5"/><circle cx="17.5" cy="16" r="2.5"/>', batr: '<rect x="3" y="7" width="16" height="10" rx="2.5"/><path d="M21 10.5v3M6.5 10v4M9.5 10v4"/>', rem: '<circle cx="6" cy="7" r="2"/><circle cx="6" cy="17" r="2"/><path d="M11 7h9M11 17h9"/>'};
  function homeCard() {
    const pg = document.querySelector('.editor-page[data-page="home"]'); if (!pg || SEC) return;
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
      const anchor = pg.querySelector('.s2-card'); if (anchor) anchor.before(c); else pg.append(c);
    }
    paintHome();
  }
  function paintHome() { document.querySelectorAll('.sq-hb').forEach(b => b.classList.toggle('on', shown(b.dataset.k))); }
  setInterval(homeCard, 1000); setTimeout(homeCard, 300);

  /* ================= cards in the WIDGETS tab (widgets2.js w2Build calls this) ================= */
  window.sqCards = function (root) {
    if (typeof w2Card !== 'function') return;
    let c, b;
    // clock face
    c = w2Card(L('Циферблат', 'Clock face'), L('Круглий стрілковий годинник у квадратній плитці, як на телефоні.', 'A round analog clock in a square tile, like on a phone.'));
    w2Inst(c, 'face'); b = w2El('div', 'w2-box'); c.append(b);
    w2Sw(b, L('Цифри', 'Numerals'), '', () => sq().face.num ? 1 : 0, v => { sq().face.num = v ? 1 : 0; sig = ''; });
    w2Sw(b, L('Секундна стрілка', 'Second hand'), '', () => sq().face.sec ? 1 : 0, v => { sq().face.sec = v ? 1 : 0; sig = ''; });    root.append(c);
    // rings
    c = w2Card(L('Кільця', 'Rings'), L('Скільки минуло дня, тижня, місяця й року — чотири кільця, як «Активність» на годиннику.', 'How much of the day, week, month and year has gone — four rings like a watch\'s Activity.'));
    w2Inst(c, 'rings'); root.append(c);
    // calendar
    c = w2Card(L('Календар', 'Calendar'), L('Маленький календар на місяць. Сьогодні — у колі, крапка — день із нагадуванням. Стрілки ‹ › з’являються при наведенні.', 'A small month calendar. Today sits in a circle, a dot marks a day with a reminder. The ‹ › arrows show up on hover.'));
    w2Inst(c, 'cal'); b = w2El('div', 'w2-box'); c.append(b);
    w2Sw(b, L('Тиждень з понеділка', 'Week starts on Monday'), '', () => sq().cal.mon !== 0 ? 1 : 0, v => { sq().cal.mon = v ? 1 : 0; sig = ''; });
    w2Sw(b, L('Крапки на днях із нагадуваннями', 'Dots on days with reminders'), '', () => sq().cal.dot !== 0 ? 1 : 0, v => { sq().cal.dot = v ? 1 : 0; sig = ''; });
    root.append(c);
    // weather
    c = w2Card(L('Погода (квадрат)', 'Weather (square)'), L('Температура великими цифрами, а фон — небо за вікном: сонце, ніч, хмари, дощ, сніг. Місто — у картці «Погода».', 'The temperature in big digits on a background of the sky outside: sun, night, clouds, rain, snow. The city is set in the Weather card.'));
    w2Inst(c, 'wxsq'); root.append(c);
    // now playing
    c = w2Card(L('Зараз грає', 'Now playing'), L('Обкладинка на всю плитку, назва, прогрес і кнопки. Працює з будь-яким плеєром Windows (Spotify, браузер…).', 'The cover fills the tile, with title, progress and buttons. Works with any Windows player (Spotify, a browser…).'));
    w2Inst(c, 'nowp'); root.append(c);
    // batteries
    c = w2Card(L('Батареї', 'Batteries'), L('Кільця заряду: ноутбук і Bluetooth-пристрої (навушники, мишка, телефон). Які саме показувати — у картці «Віджет заряду».', 'Charge rings: the laptop and Bluetooth gadgets (headphones, mouse, phone). Which ones to show is set in the Battery widget card.'));
    w2Inst(c, 'batr'); root.append(c);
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
    w2Sw(b, L('Ховати зроблені', 'Hide the done ones'), '', () => sq().rem.hd ? 1 : 0, v => { sq().rem.hd = v ? 1 : 0; sig = ''; });
    const cl = w2El('button', 'wide-btn', L('Прибрати всі зроблені', 'Clear all done')); cl.type = 'button';
    cl.onclick = () => { sq().rem.items = sq().rem.items.filter(x => !x.done); commit(); }; b.append(cl);
    root.append(c);
  };
  if (typeof w2Build === 'function' && $('w2Root') && $('w2Root').childElementCount) try { w2Build(); } catch (_) {}   // the tab was built before this file loaded
})();
