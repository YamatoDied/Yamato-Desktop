'use strict';
/* YD Release 1.1 - FULL DESKTOP presets + export / import by a text code.
   Loaded after extras.js (it uses state, save, merge, sanitize, sanitizeExtra, clone, toast, copyText, flat, applyLook, refreshLook, replay, PRESET_MAX).
   A full preset = the look (clock style, colours) + the visual parts of the desktop: scene, theme, widget switches, positions, sizes,
   wallpaper effects, cursor effects, clock details, music reaction. It NEVER contains notes, timer, tasks, spinner progress, AI keys or settings of the program itself. */

const YD_DESK_KEYS = ['tpl', 'palette', 'custom', 'show', 'dtheme', 'scene', 'scrot', 'wfx', 'offsets', 'panelSizes', 'hidden', 'wz', 'wl', 'fm', 'eu', 'mw', 'pct', 'cx', 'clk', 'music', 'snap'];
const YD_SKIP_KEYS = ['spinner', 'spin2'];   // the spinner is switched off in this release: presets never touch it

Object.assign(i18n.EN, {
  slotsT: 'QUICK SLOTS', slotsSub: 'Six cells for your favourite desktops: save the current desktop into a slot and bring it back with one click. Slots are normal presets with a number.',
  slotEmpty: 'EMPTY SLOT', slotSaveHere: 'SAVE HERE', slotOver: 'OVERWRITE', slotSure: 'SURE?', slotFree: 'UNPIN', slotWord: 'Slot', slotSaved: 'Saved to slot',
  presetListTitle: 'ALL PRESETS', presetActive: 'APPLIED', presetUpdateBtn: 'UPDATE', presetUpdateTip: 'Overwrite this preset with the current desktop',
  presetsSub: 'Save the whole desktop (look, scene, widgets, positions, effects) under a name and bring it back with one click or by voice: "turn on night". Codes let you share a preset with a friend.',
  presetSaveTitle: 'SAVE CURRENT DESKTOP',
  presetNone: 'No presets yet. Set up the desktop you like, type a name above and press SAVE. A preset remembers the clock style, colours, scene, widgets, positions, sizes and effects. Notes, timers and tasks are never saved in it.',
  presetFullTag: 'FULL DESKTOP', presetLookTag: 'LOOK ONLY', presetCopy: 'COPY CODE', presetCopied: 'Preset code copied', presetCopyFail: 'Could not copy: the code is in the field below, press Ctrl+C',
  presetShareTitle: 'SHARE PRESETS',
  presetShareText: 'A code is one line of text that starts with YDP1:. Send it to a friend; they paste it below and press IMPORT. Imported presets are only added to the list, they never switch on by themselves. Notes, timers, tasks, AI keys are never inside a code.',
  presetExportAll: 'COPY CODE OF ALL PRESETS', presetImport: 'IMPORT', presetCodeClear: 'CLEAR', presetCodePh: 'Paste a code here (it starts with YDP1:)',
  presetImported: 'Imported presets', presetImportBad: 'This is not a valid preset code', presetImportEmpty: 'Paste a code first', presetImportNone: 'Nothing was imported (the list is full or the code is empty)', presetNoneToExport: 'You have no presets to copy yet', presetReload: 'Preset applied, reloading the desktop...'
});
Object.assign(i18n.UA, {
  slotsT: 'ШВИДКІ СЛОТИ', slotsSub: 'Шість комірок для улюблених робочих столів: збережи поточний стіл у слот і повертай його одним кліком. Слот це звичайний пресет із номером.',
  slotEmpty: 'ПОРОЖНІЙ СЛОТ', slotSaveHere: 'ЗБЕРЕГТИ СЮДИ', slotOver: 'ПЕРЕЗАПИСАТИ', slotSure: 'ТОЧНО?', slotFree: 'ЗВІЛЬНИТИ', slotWord: 'Слот', slotSaved: 'Збережено в слот',
  presetListTitle: 'УСІ ПРЕСЕТИ', presetActive: 'УВІМКНЕНО', presetUpdateBtn: 'ОНОВИТИ', presetUpdateTip: 'Перезаписати цей пресет поточним столом',
  presetsSub: 'Збережи весь робочий стіл (вигляд, сцену, віджети, позиції, ефекти) під назвою й повертай його одним кліком або голосом: «увімкни нічний». Код дозволяє поділитися пресетом з другом.',
  presetSaveTitle: 'ЗБЕРЕГТИ ПОТОЧНИЙ РОБОЧИЙ СТІЛ',
  presetNone: 'Пресетів ще немає. Налаштуй робочий стіл, що подобається, впиши назву вище й натисни ЗБЕРЕГТИ. Пресет пам\'ятає стиль годинника, кольори, сцену, віджети, позиції, розміри й ефекти. Нотатки, таймери й завдання в нього ніколи не потрапляють.',
  presetFullTag: 'ВЕСЬ СТІЛ', presetLookTag: 'ЛИШЕ ВИГЛЯД', presetCopy: 'КОПІЮВАТИ КОД', presetCopied: 'Код пресета скопійовано', presetCopyFail: 'Не вдалося скопіювати: код у полі нижче, натисни Ctrl+C',
  presetShareTitle: 'ПОДІЛИТИСЯ ПРЕСЕТАМИ',
  presetShareText: 'Код це один рядок тексту, що починається з YDP1:. Надішли його другові; він вставляє код нижче й натискає ІМПОРТ. Імпортовані пресети лише додаються до списку й самі ніколи не вмикаються. Нотатки, таймери, завдання, ключі ШІ в коді ніколи не лежать.',
  presetExportAll: 'КОПІЮВАТИ КОД УСІХ ПРЕСЕТІВ', presetImport: 'ІМПОРТ', presetCodeClear: 'ОЧИСТИТИ', presetCodePh: 'Встав сюди код (він починається з YDP1:)',
  presetImported: 'Імпортовано пресетів', presetImportBad: 'Це не схоже на код пресета', presetImportEmpty: 'Спершу встав код', presetImportNone: 'Нічого не імпортовано (список повний або код порожній)', presetNoneToExport: 'У тебе ще немає пресетів для копіювання', presetReload: 'Пресет застосовано, перезавантажую робочий стіл...'
});

/* ---------- the desktop part of a preset ---------- */
function ydDeskStrip(o) {   // removes everything about the spinner from a (partial) snapshot
  if (o.hidden && typeof o.hidden === 'object') YD_SKIP_KEYS.forEach(k => delete o.hidden[k]);
  if (o.offsets && typeof o.offsets === 'object') YD_SKIP_KEYS.forEach(k => delete o.offsets[k]);
  if (o.wz && typeof o.wz === 'object') for (const part of ['s', 'lk']) if (o.wz[part] && typeof o.wz[part] === 'object') YD_SKIP_KEYS.forEach(k => delete o.wz[part][k]);
}
function ydDeskSnap() {
  const o = {};
  YD_DESK_KEYS.forEach(k => { if (state[k] !== undefined) o[k] = clone(state[k]); });
  ydDeskStrip(o);
  o.brand = String((state.texts && state.texts.brand) || '').slice(0, 60);
  return o;
}
/* a snapshot from anywhere (a saved preset, a pasted code) is cleaned by the SAME sanitizers as the settings file; only known keys survive */
function ydDeskClean(raw) {
  if (!raw || typeof raw !== 'object' || Array.isArray(raw)) return null;
  const pick = {};
  YD_DESK_KEYS.forEach(k => { if (raw[k] !== undefined && raw[k] !== null) pick[k] = clone(raw[k]); });
  ydDeskStrip(pick);
  let cand;
  try { cand = merge(clone(state), pick); cand.presets = []; sanitize(cand); } catch (_) { return null; }
  const out = {};
  Object.keys(pick).forEach(k => { out[k] = clone(cand[k]); });
  ydDeskStrip(out);   // the merge above filled the object from the local settings: the spinner parts must not come back
  if (typeof raw.brand === 'string') out.brand = raw.brand.replace(/[\u0000-\u001f]/g, '').slice(0, 60);
  return Object.keys(out).length ? out : null;
}
function ydDeskApply(desk) {
  const d = ydDeskClean(desk); if (!d) return false;
  YD_DESK_KEYS.forEach(k => {
    if (d[k] === undefined) return;
    state[k] = (d[k] && typeof d[k] === 'object' && !Array.isArray(d[k]) && state[k] && typeof state[k] === 'object') ? merge(state[k], d[k]) : clone(d[k]);
  });
  if (typeof d.brand === 'string' && state.texts) state.texts.brand = d.brand;
  if (d.wl && state.wl) state.wl.pd = clone(d.wl.pd || {});   // Release 1.1: the own designs of single widgets are replaced, not mixed with the old ones
  sanitize(state); save();
  return true;
}
/* one entry point for the buttons, the voice command and the AI */
function applyPresetFull(p) {
  try { localStorage.setItem('yd.lastPreset', p.id); } catch (_) {}
  if (p.desk && ydDeskApply(p.desk)) {
    toast(t('presetReload'));
    Promise.resolve(typeof hostFlush === 'function' ? hostFlush() : 0).catch(() => {}).then(() => setTimeout(() => location.reload(), 350));
    return 'desk';
  }
  applyLook(p.look); refreshLook(); replay();
  return 'look';
}

/* ---------- codes ---------- */
const YD_CODE_PREFIX = 'YDP1:';
function ydB64e(s) { const b = new TextEncoder().encode(s); let bin = ''; b.forEach(x => { bin += String.fromCharCode(x); }); return btoa(bin).replace(/\+/g, '-').replace(/\//g, '_').replace(/=+$/, ''); }
function ydB64d(s) { s = s.replace(/-/g, '+').replace(/_/g, '/'); while (s.length % 4) s += '='; const bin = atob(s), b = new Uint8Array(bin.length); for (let i = 0; i < bin.length; i++) b[i] = bin.charCodeAt(i); return new TextDecoder().decode(b); }
function ydPresetsExport(list) {
  return YD_CODE_PREFIX + ydB64e(JSON.stringify({v: 1, p: list.map(p => ({n: p.name, l: p.look, d: p.desk || null}))}));
}
/* -> {list:[{name,look,desk}]} or {err:'bad'} ; nothing is applied here */
function ydPresetsParse(text) {
  const m = String(text || '').replace(/\s+/g, '').match(/YDP1:([A-Za-z0-9_-]+)/);
  if (!m || m[1].length > 600000) return {err: 'bad'};
  let o; try { o = JSON.parse(ydB64d(m[1])); } catch (_) { return {err: 'bad'}; }
  if (!o || o.v !== 1 || !Array.isArray(o.p)) return {err: 'bad'};
  const list = [];
  for (const e of o.p.slice(0, PRESET_MAX)) {
    if (!e || typeof e !== 'object' || typeof e.n !== 'string' || !e.l || typeof e.l !== 'object') continue;
    const tmp = clone(state); tmp.presets = [{id: 'imp', name: e.n, look: e.l}];
    try { sanitizeExtra(tmp); } catch (_) { continue; }
    const c = tmp.presets[0]; if (!c) continue;
    list.push({name: c.name, look: c.look, desk: e.d ? ydDeskClean(e.d) : null});
  }
  return list.length ? {list} : {err: 'bad'};
}
function ydUniqueName(base) {
  base = String(base || '').replace(/\s+/g, ' ').trim().slice(0, 24) || t('presetAuto');
  let n = base, i = 2;
  while (state.presets.some(p => flat(p.name) === flat(n))) { const suf = ' ' + i++; n = base.slice(0, 24 - suf.length) + suf; }
  return n;
}
function ydPresetsImport(text) {
  const r = ydPresetsParse(text);
  if (r.err) return {err: r.err};
  let added = 0;
  for (const e of r.list) {
    if (state.presets.length >= PRESET_MAX) break;
    const p = {id: 'p' + Date.now().toString(36) + Math.random().toString(36).slice(2, 5), name: ydUniqueName(e.name), look: e.look};
    if (e.desk) p.desk = e.desk;
    state.presets.push(p); added++;
  }
  if (!added) return {err: 'none'};
  sanitize(state); save(); renderAll();
  return {added};
}

/* ---------- screen ---------- */
function ydCodeBox() { return $('presetCode'); }
async function ydCopyCode(code) {
  const ok = await copyText(code);
  if (ok) toast(t('presetCopied'));
  else { const b = ydCodeBox(); if (b) { b.value = code; b.focus(); b.select(); } toast(t('presetCopyFail')); }
}
function ydWirePresets2() {
  const box = ydCodeBox(); if (!box) return;
  box.placeholder = t('presetCodePh');
  $('presetExportAll').onclick = () => { if (!state.presets.length) { toast(t('presetNoneToExport')); return; } ydCopyCode(ydPresetsExport(state.presets)); };
  $('presetCodeClear').onclick = () => { box.value = ''; };
  $('presetImportBtn').onclick = () => {
    const txt = box.value.trim(); if (!txt) { toast(t('presetImportEmpty')); return; }
    const r = ydPresetsImport(txt);
    if (r.err === 'bad') toast(t('presetImportBad'));
    else if (r.err) toast(t('presetImportNone'));
    else { box.value = ''; toast(t('presetImported') + ': ' + r.added); }
  };
}
ydWirePresets2();
applyTranslations(); renderPresets();
