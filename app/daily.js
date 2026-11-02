'use strict';
/* Yamato Desktop YD 3.02 - DAILY TASKS WIDGET.
   Loaded after script.js, ai.js, extras.js and timer.js (uses their globals: state, save, SIDE, localIntent, i18n ...).
   - The widget is hidden until the user adds it (Edit -> LAYOUT -> DAILY TASKS, or "add daily tasks" in the AI chat).
   - Tasks are set up in Edit -> LAYOUT -> DAILY TASKS. They never disappear: only their mark is cleared.
   - Every task shows a cross (not done) by default; a click turns it into a tick. At 06:00 (the hour can be changed) every tick turns back into a cross.
   - state.daily.day is the "task day" the ticks belong to. When it is older than the current task day, ticks are shown as not done at once
     (so every monitor is right even before the primary monitor saves the clear). Only the primary monitor writes the settings. */

const DY_PRIMARY = !SECONDARY;
const DY_SIZES = [.72, .86, 1, 1.28, 1.65], DY_SIZE_NAMES = ['XS', 'S', 'M', 'L', 'XL'];

Object.assign(i18n.EN, {
  elDaily: 'Tasks', dyTitleW: '// TASKS',
  dyTitle: 'TASKS', dyText: 'A checklist on the desktop. Every task repeats daily, weekly or monthly, or is a one-off with a deadline. The tasks stay forever: only the tick is cleared when the task renews.',
  dyAddLabel: 'Tasks widget', dyAddSub: 'Show the checklist on the desktop',
  dyTasksTitle: 'YOUR TASKS', dyEmpty: 'No tasks yet. Add the first one below.', dyNewPh: 'New task...', dyAddBtn: 'ADD',
  dyHourLabel: 'NEW DAY STARTS AT (HOUR, 0-23)', dyHourHint: 'Daily, weekly and monthly tasks renew at this hour on their renewal day. Default: 6 (06:00).',
  dySizeLabel: 'Widget size', dyBarLabel: 'Progress bar', dyBarSub: 'The thin line under the list',
  dyResetNow: 'CLEAR ALL MARKS NOW',
  dyTsLabel: 'Task text size in the widget', dyUp: 'Move up', dyDown: 'Move down', dyRepD: 'Daily', dyRepW: 'Weekly', dyRepM: 'Monthly', dyRepO: 'One-off', dyRepL: 'Repeat', dyOnDay: 'on', dyDueL: 'Deadline', dyNoDue: 'no deadline', dyDomL: 'day of month',
  dySubRenewD: 'renews at {h}', dySubRenewIn: 'renews in {n} d', dySubUntil: 'until {d}', dySubLeft: '{n} d left', dySubToday: 'due today', dySubLate: 'overdue by {n} d', dySubDone: 'done', dyDayOfM: 'on the {n}th',
  dyHint: 'The wallpaper sits behind the desktop icons, so it cannot be clicked there. Tick tasks here, or click them on the widget while the AI chat is open (Ctrl+Alt+A). In Lively / Wallpaper Engine you can click them directly.',
  dyEmptyW: 'No tasks yet. Add them in Edit -> Layout -> Tasks.', dyFoot: 'NEW DAY AT {h}',
  dyStatus: 'Done', dyMax: 'At most {n} tasks.', dyDel: 'Delete', dyDelSure: 'SURE?', dyMarkTip: 'Done / not done',
  dyMsgOn: 'Tasks widget added', dyMsgOff: 'Tasks widget removed', dyMsgCleared: 'All marks cleared', noteEditTip: 'Edit note'
});
Object.assign(i18n.UA, {
  elDaily: 'Задачі', dyTitleW: '// ЗАДАЧІ',
  dyTitle: 'ЗАДАЧІ', dyText: 'Чек-лист на робочому столі. Кожна задача повторюється щодня, щотижня чи щомісяця, або це разова задача зі строком. Задачі лишаються назавжди: коли задача оновлюється, очищається лише галочка.',
  dyAddLabel: 'Віджет «Задачі»', dyAddSub: 'Показати чек-лист на робочому столі',
  dyTasksTitle: 'ТВОЇ ЗАДАЧІ', dyEmpty: 'Задач ще немає. Додай першу нижче.', dyNewPh: 'Нова задача...', dyAddBtn: 'ДОДАТИ',
  dyHourLabel: 'НОВИЙ ДЕНЬ ПОЧИНАЄТЬСЯ О (ГОДИНА, 0-23)', dyHourHint: 'О цій годині в день оновлення щоденні, щотижневі й щомісячні задачі знову стають невиконаними. За замовчуванням: 6 (06:00).',
  dySizeLabel: 'Розмір віджета', dyBarLabel: 'Смужка прогресу', dyBarSub: 'Тонка лінія під списком',
  dyResetNow: 'ОЧИСТИТИ ВСІ ПОЗНАЧКИ ЗАРАЗ',
  dyTsLabel: 'Розмір задач у віджеті', dyUp: 'Вгору', dyDown: 'Вниз', dyRepD: 'Щодня', dyRepW: 'Щотижня', dyRepM: 'Щомісяця', dyRepO: 'Разова', dyRepL: 'Повтор', dyOnDay: 'у', dyDueL: 'Строк', dyNoDue: 'без строку', dyDomL: 'число місяця',
  dySubRenewD: 'оновл. о {h}', dySubRenewIn: 'оновл. через {n} дн.', dySubUntil: 'до {d}', dySubLeft: 'ще {n} дн.', dySubToday: 'строк сьогодні', dySubLate: 'прострочено на {n} дн.', dySubDone: 'виконано', dyDayOfM: '{n} числа',
  dyHint: 'Шпалера лежить за іконками робочого столу, тому клікати по ній там не можна. Став галочки тут або клікай по задачах на віджеті, поки відкритий ШІ-чат (Ctrl+Alt+A). У Lively / Wallpaper Engine клікати можна прямо на віджеті.',
  dyEmptyW: 'Задач ще немає. Додай їх: Edit -> Розкладка -> Задачі.', dyFoot: 'НОВИЙ ДЕНЬ О {h}',
  dyStatus: 'Виконано', dyMax: 'Максимум {n} задач.', dyDel: 'Видалити', dyDelSure: 'ТОЧНО?', dyMarkTip: 'Виконано / не виконано',
  dyMsgOn: 'Віджет «Задачі» додано', dyMsgOff: 'Віджет «Задачі» прибрано', dyMsgCleared: 'Усі позначки очищено', noteEditTip: 'Редагувати нотатку'
});

/* ---------- task day ---------- */
const dyPad = n => String(n).padStart(2, '0');
function dyDayKey(now) {   // "2026-10-08": the date of the task day. Before the reset hour we are still in the previous task day.
  const d = now ? new Date(now) : new Date();
  if (d.getHours() < state.daily.hour) d.setDate(d.getDate() - 1);
  return `${d.getFullYear()}-${dyPad(d.getMonth() + 1)}-${dyPad(d.getDate())}`;
}
/* part 32: every task has its own period. rep d = a new period every task day, w = every week on the weekday x.dow, m = every month on the day x.dom, o = one-off (never renews).
   x.pk = the first day of the period in which the task was ticked; a tick from an older period counts as a cross. Dates are kept as "YYYY-MM-DD" (they compare as text). */
const dyDate = key => { const a = key.split('-').map(Number); return new Date(a[0], a[1] - 1, a[2], 12); };   // noon: a change of summer time never shifts the day
const dyKeyOf = d => `${d.getFullYear()}-${dyPad(d.getMonth() + 1)}-${dyPad(d.getDate())}`;
const dyDim = (y, m0) => new Date(y, m0 + 1, 0).getDate();
function dyPeriodKey(x, dayKey) {
  const k = dayKey || dyDayKey();
  if (x.rep === 'w') { const T = dyDate(k); T.setDate(T.getDate() - ((T.getDay() - x.dow + 7) % 7)); return dyKeyOf(T); }
  if (x.rep === 'm') {
    const T = dyDate(k); let y = T.getFullYear(), m = T.getMonth();
    if (T.getDate() < Math.min(x.dom, dyDim(y, m))) { m--; if (m < 0) { m = 11; y--; } }
    return dyKeyOf(new Date(y, m, Math.min(x.dom, dyDim(y, m)), 12));
  }
  return k;
}
function dyDaysToRenew(x) {   // whole days from the task day to the next renewal (w, m)
  const T = dyDate(dyDayKey());
  if (x.rep === 'w') return (x.dow - T.getDay() + 7) % 7 || 7;
  let y = T.getFullYear(), m = T.getMonth();
  if (T.getDate() >= Math.min(x.dom, dyDim(y, m))) { m++; if (m > 11) { m = 0; y++; } }
  return Math.round((new Date(y, m, Math.min(x.dom, dyDim(y, m)), 12) - T) / 86400000);
}
const dyDone = x => x.done && (x.rep === 'o' || x.pk >= dyPeriodKey(x));      // a tick from an older period counts as a cross
const dyHourText = () => dyPad(state.daily.hour) + ':00';
/* primary monitor: a new period started for a task -> clear its mark. (A key that went backwards - clock or reset hour changed - is just adopted.) */
function dyRollover() {
  if (SECONDARY) return false;
  const D = state.daily, k = dyDayKey(); let ch = D.day !== k;
  D.tasks.forEach(x => { if (x.done && x.rep !== 'o' && x.pk < dyPeriodKey(x, k)) { x.done = false; ch = true; } });
  if (ch) { D.day = k; save(); }
  return ch;
}
/* the small grey line under a task: how it repeats, when it renews / is due */
const dyWd = () => (i18n[state.uiLang === 'UA' ? 'UA' : 'EN'].wtDays || ['Sun', 'Mon', 'Tue', 'Wed', 'Thu', 'Fri', 'Sat']);
const dyFmtDate = key => key.slice(8, 10) + '.' + key.slice(5, 7);
function dySub(x) {   // -> {txt, late}
  const R = {d: t('dyRepD'), w: t('dyRepW'), m: t('dyRepM'), o: t('dyRepO')}[x.rep];
  if (x.rep === 'd') return {txt: R + ' · ' + t('dySubRenewD').replace('{h}', dyHourText()), late: false};
  if (x.rep === 'w') return {txt: R + ' · ' + dyWd()[x.dow] + ' · ' + t('dySubRenewIn').replace('{n}', dyDaysToRenew(x)), late: false};
  if (x.rep === 'm') return {txt: R + ' · ' + t('dyDayOfM').replace('{n}', x.dom) + ' · ' + t('dySubRenewIn').replace('{n}', dyDaysToRenew(x)), late: false};
  if (dyDone(x)) return {txt: R + ' · ' + t('dySubDone'), late: false};
  if (!x.due) return {txt: R + ' · ' + t('dyNoDue'), late: false};
  const left = Math.round((dyDate(x.due) - dyDate(dyDayKey())) / 86400000);
  const tail = left > 0 ? t('dySubLeft').replace('{n}', left) : left === 0 ? t('dySubToday') : t('dySubLate').replace('{n}', -left);
  return {txt: R + ' · ' + t('dySubUntil').replace('{d}', dyFmtDate(x.due)) + ' · ' + tail, late: left < 0};
}

/* ---------- marks ---------- */
const DY_CROSS = '<svg viewBox="0 0 24 24" aria-hidden="true"><path d="M6 6l12 12M18 6L6 18"/></svg>';
const DY_TICK = '<svg viewBox="0 0 24 24" aria-hidden="true"><path d="M5 12.5l4.5 4.5L19 7.5"/></svg>';
const dyMark = on => on ? DY_TICK : DY_CROSS;
const DY_REPS = ['d', 'w', 'm', 'o'];
const dyRandId = () => 'd' + Math.random().toString(36).slice(2, 9);

/* ---------- state changes (primary monitor only) ---------- */
function dyCommit() { save(); dyRender(); dyRenderEditor(); }
function dyShow() { if (SECONDARY) return; if (state.hidden.daily) { state.hidden.daily = false; setOffsetStyle('daily'); save(); dyRender(); dyRenderEditor(); } }
function dyHide() { if (SECONDARY) return; state.hidden.daily = true; setOffsetStyle('daily'); save(); dyRenderEditor(); }
function dyToggle(id) {
  if (SECONDARY) return;
  dyRollover();
  const x = state.daily.tasks.find(q => q.id === id); if (!x) return;
  x.done = !x.done; if (x.done) x.pk = dyPeriodKey(x); dyCommit();
}
function dyAdd(name) {
  if (SECONDARY) return false;
  name = String(name || '').trim().slice(0, 40); if (!name) return false;
  if (state.daily.tasks.length >= DY_MAX) { dyStatusText(t('dyMax').replace('{n}', DY_MAX), true); return false; }
  const sel = $('dyNewRep'), rep = sel && DY_REPS.includes(sel.value) ? sel.value : 'd';
  dyRollover(); state.daily.tasks.push({id: dyRandId(), name, done: false, rep, dow: 1, dom: 1, due: '', pk: ''}); dyCommit(); return true;
}
function dyRename(id, name) {
  if (SECONDARY) return;
  const x = state.daily.tasks.find(q => q.id === id); if (!x) return;
  name = String(name || '').trim().slice(0, 40);
  if (name && name !== x.name) { x.name = name; save(); dyRender(); }
  const inp = document.querySelector('.dy-row[data-id="' + id + '"] input'); if (inp) inp.value = x.name;   // an emptied field goes back to the old name (no list rebuild, so a click on the next button is not lost)
}
function dyMove(id, d) {   // part 32: move a task up (-1) or down (+1)
  if (SECONDARY) return;
  const a = state.daily.tasks, i = a.findIndex(q => q.id === id), j = i + d; if (i < 0 || j < 0 || j >= a.length) return;
  const x = a[i]; a[i] = a[j]; a[j] = x; dyListSig = null; dyCommit();
}
function dyRemove(id) { if (SECONDARY) return; state.daily.tasks = state.daily.tasks.filter(q => q.id !== id); dyCommit(); }
function dyClearAll() { if (SECONDARY) return; state.daily.tasks.forEach(x => { x.done = false; }); state.daily.day = dyDayKey(); dyCommit(); }
function dyCycleSize(d) {   // the - / + buttons on the widget tag in "move elements" mode and in the settings
  if (SECONDARY) return;
  const D = state.daily, v = Math.max(0, Math.min(4, D.size + d)); if (v === D.size) return;
  D.size = v; save(); dyApplyLook(); dyRenderEditor();
  if (typeof refreshChip === 'function') refreshChip('daily');
  if (typeof followChips === 'function') followChips(750);
}

/* ---------- widget view ---------- */
let dyWSig = '';
function dyRender() {
  const w = $('dailyWidget'); if (!w) return;
  const D = state.daily, tasks = D.tasks, done = tasks.filter(dyDone).length;
  $('dwCount').textContent = `${done}/${tasks.length}`;
  $('dwFoot').textContent = t('dyFoot').replace('{h}', dyHourText());
  $('dwBar').style.width = (tasks.length ? done / tasks.length * 100 : 0).toFixed(1) + '%';
  w.classList.toggle('has-late', tasks.some(x => !dyDone(x) && x.rep === 'o' && x.due && x.due < dyDayKey()));
  w.classList.toggle('all-done', tasks.length > 0 && done === tasks.length);
  // the list is rebuilt only when something in it changed (so a click is never lost to a redraw)
  const sig = state.uiLang + '|' + dyDayKey() + '|' + tasks.map(x => x.id + ':' + x.name + ':' + (dyDone(x) ? 1 : 0) + x.rep + x.dow + '.' + x.dom + x.due).join('|');
  if (sig === dyWSig) return;
  dyWSig = sig;
  const box = $('dwList'); box.innerHTML = '';
  if (!tasks.length) { const e = document.createElement('div'); e.className = 'dw-empty'; e.textContent = t('dyEmptyW'); box.appendChild(e); return; }
  tasks.forEach(x => {
    const on = dyDone(x);
    const row = document.createElement('div'); row.className = 'dw-row' + (on ? ' is-done' : ''); row.dataset.id = x.id; row.dataset.rep = x.rep;
    const mk = document.createElement('button'); mk.type = 'button'; mk.className = 'dw-mark'; mk.innerHTML = dyMark(on); mk.title = t('dyMarkTip');
    const nm = document.createElement('span'); nm.className = 'dw-name'; nm.textContent = x.name;
    const sb = dySub(x), sp = document.createElement('small'); sp.className = 'dw-sub' + (sb.late && !on ? ' late' : ''); sp.textContent = sb.txt;
    const tx = document.createElement('div'); tx.className = 'dw-tx'; tx.append(nm, sp);
    row.append(mk, tx);
    row.onclick = e => { e.stopPropagation(); dyToggle(x.id); };
    box.appendChild(row);
  });
}
function dyApplyLook() {
  const w = $('dailyWidget'); if (!w) return;
  w.style.setProperty('--dws', DY_SIZES[state.daily.size] ?? 1);
  w.style.setProperty('--dts', (state.daily.ts / 100).toFixed(2));
  $('dwBar').parentElement.style.display = state.daily.bar === false ? 'none' : '';
}

/* ---------- editor card (Edit -> LAYOUT -> DAILY TASKS) ---------- */
let dyListSig = null, dyArmId = null, dyArmTimer = null;
function dyStatusText(msg, err) { const s = $('dyStatus'); if (!s) return; s.textContent = msg; s.classList.toggle('err', !!err); }
function dyBuildList() {
  const box = $('dyList'); box.innerHTML = '';
  const tasks = state.daily.tasks;
  if (!tasks.length) { const e = document.createElement('div'); e.className = 'dy-empty'; e.textContent = t('dyEmpty'); box.appendChild(e); return; }
  tasks.forEach(x => {
    const row = document.createElement('div'); row.className = 'dy-row'; row.dataset.id = x.id;
    const mk = document.createElement('button'); mk.type = 'button'; mk.className = 'dy-mark'; mk.title = t('dyMarkTip');
    mk.onclick = () => dyToggle(x.id);
    const inp = document.createElement('input'); inp.type = 'text'; inp.className = 'ex-input'; inp.maxLength = 40; inp.autocomplete = 'off'; inp.spellcheck = false; inp.value = x.name;
    inp.addEventListener('change', () => dyRename(x.id, inp.value));
    inp.addEventListener('keydown', e => { if (e.key === 'Enter') { e.preventDefault(); inp.blur(); } });
    const del = document.createElement('button'); del.type = 'button'; del.className = 'dy-del'; del.textContent = '\u00d7'; del.title = t('dyDel');
    del.onclick = () => {   // the second click confirms
      if (dyArmId !== x.id) { dyArmId = x.id; del.classList.add('armed'); del.textContent = t('dyDelSure'); clearTimeout(dyArmTimer); dyArmTimer = setTimeout(() => { dyArmId = null; dyListSig = null; dyRenderEditor(); }, 3000); return; }
      clearTimeout(dyArmTimer); dyArmId = null; dyRemove(x.id);
    };
    const idx = tasks.indexOf(x);
    const mvB = (txt, d, tip) => { const b = document.createElement('button'); b.type = 'button'; b.className = 'dy-mv'; b.textContent = txt; b.title = tip; b.disabled = idx + d < 0 || idx + d >= tasks.length; b.onclick = () => dyMove(x.id, d); return b; };
    row.dataset.rep = x.rep;
    row.append(mk, inp, mvB('\u25b2', -1, t('dyUp')), mvB('\u25bc', 1, t('dyDown')), del);
    // part 32: how the task repeats. d: nothing more to set; w: the weekday it renews; m: the day of the month; o: the deadline (optional)
    const opt = document.createElement('div'); opt.className = 'dy-opts';
    const rs = document.createElement('select'); rs.className = 'ex-input'; rs.setAttribute('aria-label', t('dyRepL'));
    DY_REPS.forEach(r => { const o = document.createElement('option'); o.value = r; o.textContent = {d: t('dyRepD'), w: t('dyRepW'), m: t('dyRepM'), o: t('dyRepO')}[r]; rs.appendChild(o); });
    rs.value = x.rep;
    rs.onchange = () => { x.rep = rs.value; if (x.rep === 'o') { x.pk = x.done ? dyDayKey() : x.pk; } else if (x.done) x.pk = dyPeriodKey(x); dyRollover(); dyListSig = null; dyCommit(); };
    opt.appendChild(rs);
    if (x.rep === 'w') {
      const ws = document.createElement('select'); ws.className = 'ex-input';
      [1, 2, 3, 4, 5, 6, 0].forEach(d => { const o = document.createElement('option'); o.value = d; o.textContent = dyWd()[d]; ws.appendChild(o); });
      ws.value = x.dow; ws.onchange = () => { x.dow = +ws.value; if (x.done) x.pk = dyPeriodKey(x); dyRollover(); dyCommit(); };
      opt.appendChild(ws);
    } else if (x.rep === 'm') {
      const ds = document.createElement('input'); ds.type = 'number'; ds.min = 1; ds.max = 31; ds.step = 1; ds.className = 'ex-input dy-num'; ds.value = x.dom; ds.title = t('dyDomL');
      ds.onchange = () => { const v = Math.floor(Number(ds.value)); if (v >= 1 && v <= 31) { x.dom = v; if (x.done) x.pk = dyPeriodKey(x); dyRollover(); dyCommit(); } else ds.value = x.dom; };
      opt.appendChild(ds);
    } else if (x.rep === 'o') {
      const di = document.createElement('input'); di.type = 'date'; di.className = 'ex-input'; di.value = x.due; di.title = t('dyDueL');
      di.onchange = () => { x.due = /^\d{4}-\d\d-\d\d$/.test(di.value) ? di.value : ''; dyCommit(); };
      opt.appendChild(di);
    }
    const sb = dySub(x), sm = document.createElement('small'); sm.className = 'dy-sub' + (sb.late ? ' late' : ''); sm.textContent = sb.txt; opt.appendChild(sm);
    row.appendChild(opt); box.appendChild(row);
  });
}
function dyRenderEditor(force) {
  if (!$('dyAddToggle')) return;
  const D = state.daily, on = !state.hidden.daily;
  const sw = $('dyAddToggle'); sw.classList.toggle('on', on); sw.setAttribute('aria-checked', String(on));
  $('dyEditBox').classList.toggle('on', on);
  const sig = state.uiLang + '|' + D.tasks.map(x => x.id + x.rep).join(',');
  if (force || sig !== dyListSig) { dyListSig = sig; dyBuildList(); }
  $('dyList').querySelectorAll('.dy-row').forEach(row => {   // marks and names are refreshed in place, so typing or a pending click is not disturbed
    const x = D.tasks.find(q => q.id === row.dataset.id); if (!x) return;
    const mk = row.querySelector('.dy-mark'), on2 = dyDone(x);
    if (mk.dataset.on !== (on2 ? '1' : '0')) { mk.dataset.on = on2 ? '1' : '0'; mk.classList.toggle('on', on2); mk.innerHTML = dyMark(on2); }
    const inp = row.querySelector('input'); if (document.activeElement !== inp && inp.value !== x.name) inp.value = x.name;
    const sm = row.querySelector('.dy-sub'); if (sm) { const sb = dySub(x); if (sm.textContent !== sb.txt) sm.textContent = sb.txt; sm.classList.toggle('late', sb.late); }
  });
  $('dyNew').placeholder = t('dyNewPh');
  const ns = $('dyNewRep'); if (ns && ns._l !== state.uiLang) { ns._l = state.uiLang; const v = ns.value || 'd'; ns.innerHTML = ''; DY_REPS.forEach(r => { const o = document.createElement('option'); o.value = r; o.textContent = {d: t('dyRepD'), w: t('dyRepW'), m: t('dyRepM'), o: t('dyRepO')}[r]; ns.appendChild(o); }); ns.value = v; }
  const st = $('dyStatus'); if (!st.classList.contains('err') || !st.textContent) dyStatusText(`${t('dyStatus')}: ${D.tasks.filter(dyDone).length}/${D.tasks.length} \u00b7 \u21bb ${dyHourText()}`, false);
  if (document.activeElement !== $('dyHour')) $('dyHour').value = D.hour;
  $('dySizeVal').textContent = DY_SIZE_NAMES[D.size]; $('dySizeDown').disabled = D.size <= 0; $('dySizeUp').disabled = D.size >= 4;
  const ts = $('dyTs'); if (ts) { if (document.activeElement !== ts) ts.value = D.ts; $('dyTsVal').textContent = D.ts + '%'; }
  const b = $('dyBarToggle'); b.classList.toggle('on', D.bar !== false); b.setAttribute('aria-checked', String(D.bar !== false));
}
function dyWireEditor() {
  $('dyAddToggle').onclick = () => { if (state.hidden.daily) dyShow(); else dyHide(); dyRenderEditor(); };
  const add = () => { const inp = $('dyNew'); if (dyAdd(inp.value)) { inp.value = ''; dyStatusText('', false); dyRenderEditor(); inp.focus({preventScroll: true}); } };
  $('dyAddBtn').onclick = add;
  $('dyNew').addEventListener('keydown', e => { if (e.key === 'Enter') { e.preventDefault(); add(); } });
  $('dyNew').addEventListener('input', () => { if ($('dyStatus').classList.contains('err')) { dyStatusText('', false); dyRenderEditor(); } });
  $('dyHour').addEventListener('change', () => {
    if (SECONDARY) return;
    const v = Math.floor(Number($('dyHour').value));
    if (Number.isFinite(v) && v >= 0 && v <= 23) { state.daily.hour = v; dyRollover(); dyCommit(); } else $('dyHour').value = state.daily.hour;
  });
  $('dyTs').addEventListener('input', () => { if (SECONDARY) return; state.daily.ts = +$('dyTs').value; $('dyTsVal').textContent = state.daily.ts + '%'; save(); dyApplyLook(); });
  $('dySizeDown').onclick = () => dyCycleSize(-1); $('dySizeUp').onclick = () => dyCycleSize(1);
  $('dyBarToggle').onclick = () => { if (SECONDARY) return; state.daily.bar = state.daily.bar === false; save(); dyApplyLook(); dyRenderEditor(); };
  $('dyResetNow').onclick = () => { dyClearAll(); toast(t('dyMsgCleared')); };
}

/* extra monitors call this when only the daily tasks changed in the settings file: no page reload needed */
window.dyLive = function (txt) {
  try {
    const o = JSON.parse(txt), tmp = {daily: o.daily, hidden: {daily: o.hidden && typeof o.hidden.daily === 'boolean' ? o.hidden.daily : true}};
    sanitizeDaily(tmp);
    state.daily = tmp.daily; state.hidden.daily = tmp.hidden.daily;
    setOffsetStyle('daily'); dyApplyLook(); dyRender();
    return true;
  } catch (_) { return false; }
};

/* ---------- AI chat / voice: "add daily tasks", "remove daily tasks" ---------- */
function dyIntent(text) {
  const low = String(text).toLowerCase();
  if (!/(щоденн[\u0400-\u04ff]*\s+(задач|завдан|справ|чек)|daily\s+(tasks?|to-?dos?|checklist)|чек-?лист)/.test(low)) return null;
  if (low.split(/\s+/).filter(Boolean).length > 14) return null;
  if (/(^|\s)(як|how|чому|why|що таке|what is)(\s|$)/.test(low)) return null;
  const A = a => ({reply: '', actions: [a]});
  if (/(прибери|прибрати|сховай|сховати|видали|видалити|вимкни|вимкнути|remove|hide|delete|disable)/.test(low)) return A({type: 'daily_widget', on: false});
  if (/(додай|додати|покажи|показати|увімкни|ввімкни|включи|створи|зроби|add|show|enable|create|make)/.test(low)) return A({type: 'daily_widget', on: true});
  return null;
}
if (typeof localIntent === 'function' && typeof SIDE === 'object') {
  const dyOrigIntent = localIntent;
  localIntent = function (text, strict) { return dyIntent(text) || dyOrigIntent(text, strict); };   // eslint-disable-line no-global-assign
  SIDE.daily_widget = a => { if (typeof a.on !== 'boolean') return null; if (a.on) dyShow(); else dyHide(); return t(a.on ? 'dyMsgOn' : 'dyMsgOff'); };
}

/* ---------- start ---------- */
(function dyInit() {
  dyWireEditor();
  dyRollover();                       // a new task day may have started while the PC was off
  new MutationObserver(() => { if ($('editorOverlay').classList.contains('open')) dyRenderEditor(true); }).observe($('editorOverlay'), {attributes: true, attributeFilter: ['class']});
  document.querySelectorAll('.editor-tab').forEach(b => b.addEventListener('click', () => setTimeout(dyRenderEditor, 0)));
  setOffsetStyle('daily'); dyApplyLook();
  const dyOrigTranslate = applyTranslations;   // language switch: rebuild the texts of the widget too
  applyTranslations = function () { dyOrigTranslate(); dyWSig = ''; dyListSig = null; dyApplyLook(); dyRender(); dyRenderEditor(); const p = $('noteEditBtn'); if (p) { p.title = t('noteEditTip'); p.setAttribute('aria-label', t('noteEditTip')); } };   // eslint-disable-line no-global-assign
  applyTranslations();
  /* once a second: the new task day starts exactly at the reset hour (the primary monitor saves the clear, extra monitors just redraw) */
  let lastKey = dyDayKey();
  setInterval(() => { const k = dyDayKey(); if (k !== lastKey) { lastKey = k; dyRollover(); dyWSig = ''; dyRender(); dyRenderEditor(); } }, 1000);
})();
