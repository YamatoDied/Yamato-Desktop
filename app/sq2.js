/* sq2.js - Yamato 2.0: the small SQUARE widgets (agreed idea: "like Familiar").
   - CALENDAR (#calWidget, key cal): the month, today in an accent circle, a dot on days that have an open reminder; ‹ › show other months
     (back to today by itself after a minute, or a click on the year). state.sq.cal = {mon: week from Monday, dot: show the dots}
   - REMINDERS (#remWidget, key rem): open count + a short list; a click on the ring marks it done. Added / removed in the WIDGETS tab.
     state.sq.rem = {items: [{id, t, d: 'YYYY-MM-DD' | '', done}], hd: hide the done ones}. Cleaned by sanitizeSq() in script.js.
   Both are normal widgets of the program: they move, resize (wresize.js), hide, tidy (simple2.js) and follow the widget family (yd15.css). */
(function () {
  'use strict';
  if (typeof state === 'undefined') return;
  const $ = id => document.getElementById(id), UA = () => state.uiLang !== 'EN', L = (u, e) => UA() ? u : e;
  const SEC = typeof SECONDARY !== 'undefined' && SECONDARY;
  const esc = s => String(s).replace(/[&<>"']/g, c => ({'&': '&amp;', '<': '&lt;', '>': '&gt;', '"': '&quot;', "'": '&#39;'}[c]));
  const sq = () => { if (!state.sq || typeof state.sq !== 'object') state.sq = {cal: {mon: 1, dot: 1}, rem: {items: [], hd: 0}}; return state.sq; };
  const pad = n => (n < 10 ? '0' : '') + n;
  const dkey = d => d.getFullYear() + '-' + pad(d.getMonth() + 1) + '-' + pad(d.getDate());
  const loc = () => UA() ? 'uk-UA' : 'en-GB';
  const busy = () => document.body.classList.contains('move-mode');   // while moving widgets a click must not tick anything
  function commit() { if (SEC) return; try { save(); } catch (_) {} sig = ''; tick(); if (typeof W2S !== 'undefined') W2S.forEach(f => { try { f(); } catch (_) {} }); }

  /* ---------- CALENDAR ---------- */
  let calOff = 0, calT = 0;
  const calEl = $('calWidget');
  function calNav(d) { calOff = d ? calOff + d : 0; clearTimeout(calT); if (calOff) calT = setTimeout(() => { calOff = 0; sig = ''; tick(); }, 60000); sig = ''; tick(); }
  function calRender() {
    if (!calEl) return;
    const C = sq().cal, now = new Date(), base = new Date(now.getFullYear(), now.getMonth() + calOff, 1), y = base.getFullYear(), m = base.getMonth();
    const mon = C.mon !== 0, first = (base.getDay() + (mon ? 6 : 0)) % 7, days = new Date(y, m + 1, 0).getDate(), today = calOff ? -1 : now.getDate();
    const dots = {}; if (C.dot !== 0) sq().rem.items.forEach(r => { if (!r.done && r.d && r.d.slice(0, 7) === y + '-' + pad(m + 1)) dots[+r.d.slice(8)] = 1; });
    let mName = ''; try { mName = new Intl.DateTimeFormat(loc(), {month: 'long'}).format(base); } catch (_) { mName = String(m + 1); }
    let h = '<div class="sq-in"><div class="sq-head"><span>' + esc(mName) + '</span><span class="sq-nav"><button type="button" data-nav="-1" aria-label="' + L('Попередній місяць', 'Previous month') + '">‹</button>' +
      '<span class="sq-sub sq-yr" data-nav="0">' + y + '</span><button type="button" data-nav="1" aria-label="' + L('Наступний місяць', 'Next month') + '">›</button></span></div><div class="sq-grid">';
    for (let i = 0; i < 7; i++) {
      const wd = new Date(2024, 0, (mon ? 1 : 7) + i);   // 1 Jan 2024 was a Monday, 7 Jan a Sunday
      let n = ''; try { n = new Intl.DateTimeFormat(loc(), {weekday: 'narrow'}).format(wd); } catch (_) { n = '·'; }
      const we = wd.getDay() === 0 || wd.getDay() === 6; h += '<span class="sq-wd' + (we ? ' sq-we' : '') + '">' + esc(n) + '</span>';
    }
    for (let i = 0; i < first; i++) h += '<span></span>';
    for (let d = 1; d <= days; d++) {
      const dw = new Date(y, m, d).getDay(), cls = 'sq-day' + (dw === 0 || dw === 6 ? ' sq-we' : '') + (d === today ? ' sq-today' : '') + (dots[d] ? ' sq-dot' : '');   // own prefix: .dot / .we already exist elsewhere
      h += '<span class="' + cls + '">' + d + '</span>';
    }
    for (let i = first + days; i < 42; i++) h += '<span></span>';   // always 6 rows: the tile never jumps
    calEl.innerHTML = h + '</div></div>';
    calEl.classList.toggle('sq-away', !!calOff);
  }
  if (calEl) calEl.addEventListener('click', e => {
    const b = e.target.closest('[data-nav]'); if (!b || busy()) return;
    e.stopPropagation(); calNav(+b.dataset.nav);
  });

  /* ---------- REMINDERS ---------- */
  const remEl = $('remWidget');
  function due(d) {
    if (!d) return ['', ''];
    const t = dkey(new Date()), tm = new Date(); tm.setDate(tm.getDate() + 1);
    if (d === t) return [L('сьогодні', 'today'), 'sq-now'];
    if (d === dkey(tm)) return [L('завтра', 'tomorrow'), ''];
    let s = d; try { s = new Intl.DateTimeFormat(loc(), {day: 'numeric', month: 'short'}).format(new Date(+d.slice(0, 4), +d.slice(5, 7) - 1, +d.slice(8))); } catch (_) {}
    return [s.replace(/\.$/, ''), d < t ? 'sq-late' : ''];
  }
  function sorted() {
    const R = sq().rem, k = r => (r.done ? 2 : 0) + (r.d ? 0 : 1);
    return R.items.filter(r => !(R.hd && r.done)).slice().sort((a, b) => k(a) - k(b) || (a.d < b.d ? -1 : a.d > b.d ? 1 : 0));
  }
  function remRender() {
    if (!remEl) return;
    const list = sorted(), open = sq().rem.items.filter(r => !r.done).length;
    const g = wgs(), k = +remEl.style.getPropertyValue('--sq-k') || 1;
    const room = Math.max(1, Math.floor(((remEl.clientHeight - 28 * g) / (g * k) - 30 - 36) / 19));   // how many rows fit (padding, the header, the count row)
    let h = '<div class="sq-in"><div class="sq-head"><span>' + L('Нагадування', 'Reminders') + '</span></div><div class="sq-rtop"><span class="sq-ric"><i></i></span><b class="sq-rn">' + open + '</b></div><div class="sq-list">';
    if (!list.length) h += '<div class="sq-empty">' + (sq().rem.items.length ? L('Усе зроблено ✓', 'All done ✓') : L('Додай у налаштуваннях → Віджети', 'Add some in Settings → Widgets')) + '</div>';
    const show = list.length > room ? list.slice(0, room - 1) : list;
    show.forEach(r => {
      const [dt, dc] = due(r.done ? '' : r.d);
      h += '<div class="sq-it' + (r.done ? ' sq-done' : '') + '" data-id="' + esc(r.id) + '"><button type="button" class="sq-ck" aria-label="' + L('Готово', 'Done') + '"></button><span class="sq-tx">' + esc(r.t) + '</span>' + (dt ? '<span class="sq-due ' + dc + '">' + esc(dt) + '</span>' : '') + '</div>';
    });
    if (list.length > show.length) h += '<div class="sq-more">+ ' + (list.length - show.length) + ' ' + L('ще', 'more') + '</div>';
    remEl.innerHTML = h + '</div></div>';
  }
  if (remEl) remEl.addEventListener('click', e => {
    const b = e.target.closest('.sq-ck'); if (!b || busy() || SEC) return;
    const it = b.closest('.sq-it'), r = it && sq().rem.items.find(x => x.id === it.dataset.id); if (!r) return;
    e.stopPropagation(); r.done = !r.done; commit();
  });

  /* ---------- draw only when something changed (the day, the settings, the language, the size) ---------- */
  /* the content grows with the tile: a tile made bigger by dragging its corner gets bigger text, not just more empty space (k = 1 at 200 x 200) */
  const wgs = () => parseFloat(getComputedStyle(document.documentElement).getPropertyValue('--wgs')) || 1;
  function scale(el) { if (!el || !el.clientWidth) return ''; const k = Math.max(.8, Math.min(2.6, Math.min(el.clientWidth, el.clientHeight) / (200 * wgs()))).toFixed(2); if (el.style.getPropertyValue('--sq-k') !== k) el.style.setProperty('--sq-k', k); return k; }
  let sig = '';
  function tick() {
    const H = state.hidden || {}, s = dkey(new Date()) + '|' + state.uiLang + '|' + calOff + '|' + JSON.stringify(sq()) + '|' + H.cal + H.rem + '|' + scale(calEl) + scale(remEl) + '|' + (remEl ? remEl.clientHeight : 0) + '|' + (state.ys | 0);
    if (s === sig) return; sig = s;
    if (!H.cal) calRender();
    if (!H.rem) remRender();
  }
  setInterval(() => { if (!document.hidden) tick(); }, 1000);
  tick();
  window.sqTick = () => { sig = ''; tick(); };

  /* ---------- the cards in the WIDGETS tab (widgets2.js w2Build calls this) ---------- */
  window.sqCards = function (root) {
    if (typeof w2Card !== 'function') return;
    // calendar
    let c = w2Card(L('Календар', 'Calendar'), L('Маленький квадратний календар на місяць. Сьогодні — у колі, крапка — день із нагадуванням. Стрілки ‹ › з’являються при наведенні.', 'A small square month calendar. Today sits in a circle, a dot marks a day with a reminder. The ‹ › arrows show up on hover.'));
    w2Inst(c, 'cal'); let b = w2El('div', 'w2-box'); c.append(b);
    w2Sw(b, L('Тиждень з понеділка', 'Week starts on Monday'), '', () => sq().cal.mon !== 0 ? 1 : 0, v => { sq().cal.mon = v ? 1 : 0; sig = ''; tick(); });
    w2Sw(b, L('Крапки на днях із нагадуваннями', 'Dots on days with reminders'), '', () => sq().cal.dot !== 0 ? 1 : 0, v => { sq().cal.dot = v ? 1 : 0; sig = ''; tick(); });
    root.append(c);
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
      tx.value = ''; st.textContent = ''; if (state.hidden.rem) { state.hidden.rem = false; if (typeof setOffsetStyle === 'function') setOffsetStyle('rem'); }
      commit(); tx.focus();
    };
    ab.onclick = doAdd; tx.onkeydown = e => { if (e.key === 'Enter') { e.preventDefault(); doAdd(); } };
    const paint = () => {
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
    };
    W2S.push(paint);
    w2Sw(b, L('Ховати зроблені', 'Hide the done ones'), '', () => sq().rem.hd ? 1 : 0, v => { sq().rem.hd = v ? 1 : 0; sig = ''; tick(); });
    const cl = w2El('button', 'wide-btn', L('Прибрати всі зроблені', 'Clear all done')); cl.type = 'button';
    cl.onclick = () => { sq().rem.items = sq().rem.items.filter(x => !x.done); commit(); }; b.append(cl);
    root.append(c);
  };
  if (typeof w2Build === 'function' && $('w2Root') && $('w2Root').childElementCount) try { w2Build(); } catch (_) {}   // the tab was built before this file loaded
})();
