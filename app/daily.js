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
  elDaily: 'Daily tasks', dyTitleW: '// DAILY TASKS',
  dyTitle: 'DAILY TASKS', dyText: 'A checklist on the desktop. The tasks stay forever, only the marks are cleared: every task starts the day with a cross and you tick it when it is done.',
  dyAddLabel: 'Daily tasks widget', dyAddSub: 'Show the checklist on the desktop',
  dyTasksTitle: 'YOUR TASKS', dyEmpty: 'No tasks yet. Add the first one below.', dyNewPh: 'New task...', dyAddBtn: 'ADD',
  dyHourLabel: 'MARKS RESET AT (HOUR, 0-23)', dyHourHint: 'At this hour every day all ticks turn back into crosses. Default: 6 (06:00).',
  dySizeLabel: 'Widget size', dyBarLabel: 'Progress bar', dyBarSub: 'The thin line under the list',
  dyResetNow: 'CLEAR ALL MARKS NOW',
  dyHint: 'The wallpaper sits behind the desktop icons, so it cannot be clicked there. Tick tasks here, or click them on the widget while the AI chat is open (Ctrl+Alt+A). In Lively / Wallpaper Engine you can click them directly.',
  dyEmptyW: 'No tasks yet. Add them in Edit -> Layout -> Daily tasks.', dyFoot: 'RESETS DAILY AT {h}',
  dyStatus: 'Done today', dyMax: 'At most {n} tasks.', dyDel: 'Delete', dyDelSure: 'SURE?', dyMarkTip: 'Done / not done',
  dyMsgOn: 'Daily tasks widget added', dyMsgOff: 'Daily tasks widget removed', dyMsgCleared: 'All marks cleared', noteEditTip: 'Edit note'
});
Object.assign(i18n.UA, {
  elDaily: 'Щоденні задачі', dyTitleW: '// ЩОДЕННІ ЗАДАЧІ',
  dyTitle: 'ЩОДЕННІ ЗАДАЧІ', dyText: 'Чек-лист на робочому столі. Задачі лишаються назавжди, очищаються лише позначки: кожна задача починає день із хрестика, а коли виконав — ставиш галочку.',
  dyAddLabel: 'Віджет «Щоденні задачі»', dyAddSub: 'Показати чек-лист на робочому столі',
  dyTasksTitle: 'ТВОЇ ЗАДАЧІ', dyEmpty: 'Задач ще немає. Додай першу нижче.', dyNewPh: 'Нова задача...', dyAddBtn: 'ДОДАТИ',
  dyHourLabel: 'ОНОВЛЕННЯ ПОЗНАЧОК О (ГОДИНА, 0-23)', dyHourHint: 'О цій годині щодня всі галочки знову стають хрестиками. За замовчуванням: 6 (06:00).',
  dySizeLabel: 'Розмір віджета', dyBarLabel: 'Смужка прогресу', dyBarSub: 'Тонка лінія під списком',
  dyResetNow: 'ОЧИСТИТИ ВСІ ПОЗНАЧКИ ЗАРАЗ',
  dyHint: 'Шпалера лежить за іконками робочого столу, тому клікати по ній там не можна. Став галочки тут або клікай по задачах на віджеті, поки відкритий ШІ-чат (Ctrl+Alt+A). У Lively / Wallpaper Engine клікати можна прямо на віджеті.',
  dyEmptyW: 'Задач ще немає. Додай їх: Edit -> Розкладка -> Щоденні задачі.', dyFoot: 'ОНОВЛЕННЯ ЩОДНЯ О {h}',
  dyStatus: 'Виконано сьогодні', dyMax: 'Максимум {n} задач.', dyDel: 'Видалити', dyDelSure: 'ТОЧНО?', dyMarkTip: 'Виконано / не виконано',
  dyMsgOn: 'Віджет щоденних задач додано', dyMsgOff: 'Віджет щоденних задач прибрано', dyMsgCleared: 'Усі позначки очищено', noteEditTip: 'Редагувати нотатку'
});

/* ---------- task day ---------- */
const dyPad = n => String(n).padStart(2, '0');
function dyDayKey(now) {   // "2026-10-08": the date of the task day. Before the reset hour we are still in the previous task day.
  const d = now ? new Date(now) : new Date();
  if (d.getHours() < state.daily.hour) d.setDate(d.getDate() - 1);
  return `${d.getFullYear()}-${dyPad(d.getMonth() + 1)}-${dyPad(d.getDate())}`;
}
const dyDone = x => x.done && state.daily.day >= dyDayKey();      // a tick from an older task day counts as a cross
const dyHourText = () => dyPad(state.daily.hour) + ':00';
/* primary monitor: a new task day started -> clear every mark. (A key that went backwards - clock or reset hour changed - is just adopted.) */
function dyRollover() {
  if (SECONDARY) return false;
  const D = state.daily, k = dyDayKey();
  if (D.day === k) return false;
  if (k > D.day) D.tasks.forEach(x => { x.done = false; });
  D.day = k; save(); return true;
}

/* ---------- marks ---------- */
const DY_CROSS = '<svg viewBox="0 0 24 24" aria-hidden="true"><path d="M6 6l12 12M18 6L6 18"/></svg>';
const DY_TICK = '<svg viewBox="0 0 24 24" aria-hidden="true"><path d="M5 12.5l4.5 4.5L19 7.5"/></svg>';
const dyMark = on => on ? DY_TICK : DY_CROSS;
const dyRandId = () => 'd' + Math.random().toString(36).slice(2, 9);

/* ---------- state changes (primary monitor only) ---------- */
function dyCommit() { save(); dyRender(); dyRenderEditor(); }
function dyShow() { if (SECONDARY) return; if (state.hidden.daily) { state.hidden.daily = false; setOffsetStyle('daily'); save(); dyRender(); dyRenderEditor(); } }
function dyHide() { if (SECONDARY) return; state.hidden.daily = true; setOffsetStyle('daily'); save(); dyRenderEditor(); }
function dyToggle(id) {
  if (SECONDARY) return;
  dyRollover();
  const x = state.daily.tasks.find(q => q.id === id); if (!x) return;
  x.done = !x.done; dyCommit();
}
function dyAdd(name) {
  if (SECONDARY) return false;
  name = String(name || '').trim().slice(0, 40); if (!name) return false;
  if (state.daily.tasks.length >= DY_MAX) { dyStatusText(t('dyMax').replace('{n}', DY_MAX), true); return false; }
  dyRollover(); state.daily.tasks.push({id: dyRandId(), name, done: false}); dyCommit(); return true;
}
function dyRename(id, name) {
  if (SECONDARY) return;
  const x = state.daily.tasks.find(q => q.id === id); if (!x) return;
  name = String(name || '').trim().slice(0, 40);
  if (name && name !== x.name) { x.name = name; save(); dyRender(); }
  const inp = document.querySelector('.dy-row[data-id="' + id + '"] input'); if (inp) inp.value = x.name;   // an emptied field goes back to the old name (no list rebuild, so a click on the next button is not lost)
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
  w.classList.toggle('all-done', tasks.length > 0 && done === tasks.length);
  // the list is rebuilt only when something in it changed (so a click is never lost to a redraw)
  const sig = state.uiLang + '|' + tasks.map(x => x.id + ':' + x.name + ':' + (dyDone(x) ? 1 : 0)).join('|');
  if (sig === dyWSig) return;
  dyWSig = sig;
  const box = $('dwList'); box.innerHTML = '';
  if (!tasks.length) { const e = document.createElement('div'); e.className = 'dw-empty'; e.textContent = t('dyEmptyW'); box.appendChild(e); return; }
  tasks.forEach(x => {
    const on = dyDone(x);
    const row = document.createElement('div'); row.className = 'dw-row' + (on ? ' is-done' : ''); row.dataset.id = x.id;
    const mk = document.createElement('button'); mk.type = 'button'; mk.className = 'dw-mark'; mk.innerHTML = dyMark(on); mk.title = t('dyMarkTip');
    const nm = document.createElement('span'); nm.className = 'dw-name'; nm.textContent = x.name;
    row.append(mk, nm);
    row.onclick = e => { e.stopPropagation(); dyToggle(x.id); };
    box.appendChild(row);
  });
}
function dyApplyLook() {
  const w = $('dailyWidget'); if (!w) return;
  w.style.setProperty('--dws', DY_SIZES[state.daily.size] ?? 1);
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
    row.append(mk, inp, del); box.appendChild(row);
  });
}
function dyRenderEditor(force) {
  if (!$('dyAddToggle')) return;
  const D = state.daily, on = !state.hidden.daily;
  const sw = $('dyAddToggle'); sw.classList.toggle('on', on); sw.setAttribute('aria-checked', String(on));
  $('dyEditBox').classList.toggle('on', on);
  const sig = state.uiLang + '|' + D.tasks.map(x => x.id).join(',');
  if (force || sig !== dyListSig) { dyListSig = sig; dyBuildList(); }
  $('dyList').querySelectorAll('.dy-row').forEach(row => {   // marks and names are refreshed in place, so typing or a pending click is not disturbed
    const x = D.tasks.find(q => q.id === row.dataset.id); if (!x) return;
    const mk = row.querySelector('.dy-mark'), on2 = dyDone(x);
    if (mk.dataset.on !== (on2 ? '1' : '0')) { mk.dataset.on = on2 ? '1' : '0'; mk.classList.toggle('on', on2); mk.innerHTML = dyMark(on2); }
    const inp = row.querySelector('input'); if (document.activeElement !== inp && inp.value !== x.name) inp.value = x.name;
  });
  $('dyNew').placeholder = t('dyNewPh');
  const st = $('dyStatus'); if (!st.classList.contains('err') || !st.textContent) dyStatusText(`${t('dyStatus')}: ${D.tasks.filter(dyDone).length}/${D.tasks.length} \u00b7 \u21bb ${dyHourText()}`, false);
  if (document.activeElement !== $('dyHour')) $('dyHour').value = D.hour;
  $('dySizeVal').textContent = DY_SIZE_NAMES[D.size]; $('dySizeDown').disabled = D.size <= 0; $('dySizeUp').disabled = D.size >= 4;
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
