'use strict';
/* Yamato Desktop YD 2.9 - saved looks (presets), auto theme by time of day, random schedule, system panel.
   Loaded after script.js and ai.js, so it can use their globals (state, save, palettes, tpls, ACTIONS, dayKey ...).
   Only the primary monitor changes and saves anything (SECONDARY pages just mirror the settings file). */

const EX_PRIMARY = !SECONDARY;
const PRESET_MAX = 24, PRESET_SLOTS = 6;

Object.assign(i18n.EN, {
  tabPresets: 'PRESETS', tabAuto: 'AUTO',
  presetsHeading: 'Presets', presetsSub: 'Save the current look under a name and bring it back with one click or by voice: "turn on night".',
  presetSaveTitle: 'SAVE CURRENT LOOK', presetNamePh: 'Name, e.g. work, night, gaming', presetSave: 'SAVE', presetListTitle: 'MY PRESETS',
  presetNone: 'No presets yet. Set up a look you like (clock style, colours, switches), type a name above and press SAVE. A look = clock style + colours + which clock parts are shown.',
  presetApply: 'APPLY', presetDelete: 'DELETE', presetDeleteConfirm: 'SURE?', presetAuto: 'Look',
  presetSaved: 'Saved look', presetUpdated: 'Look updated', presetSame: 'This look is already saved as', presetFull: 'Too many presets (max 24)', presetApplied: 'Preset', presetUnknown: 'No such preset',
  aiSaveShort: '\uD83D\uDCBE SAVE LOOK', aiSaveLook: '\uD83D\uDCBE SAVE THIS LOOK', presetListIs: 'Your presets: ', presetListNone: 'You have no presets yet. Say "save this look as night".',
  autoHeading: 'Auto', autoSub: 'Theme by time of day and a timer for random changes.',
  autoThemeTitle: 'AUTO THEME', autoOnLabel: 'Change look by time of day', autoOnSub: 'Day, evening and night can each have their own preset or palette.',
  autoMode: 'Switch times', autoModeTime: 'By the clock (set below)', autoModeSun: 'By sunrise / sunset',
  slotDay: 'DAY', slotEve: 'EVENING', slotNight: 'NIGHT', slotKeep: '\u2014 do not change \u2014', grpPresets: 'My presets', grpPalettes: 'Palettes',
  autoLat: 'LATITUDE', autoLon: 'LONGITUDE', autoSunHint: 'Needs your coordinates (no internet is used). Day starts at sunrise, evening 1 h before sunset, night 1 h after. Without coordinates the clock times are used.',
  autoApplyNow: 'APPLY CURRENT SLOT NOW', autoSkipOff: 'DO NOT CHANGE ANYTHING TODAY', autoSkipOn: 'TODAY IS FROZEN \u2014 CLICK TO RESUME',
  autoNow: 'Now', autoNext: 'next change', autoOffTxt: 'Auto theme is off.',
  autoThemeMsg: 'Auto theme', skipOnMsg: 'Nothing will change today (auto theme and schedule paused).', skipOffMsg: 'Auto changes resumed.',
  schedTitle: 'RANDOM BY SCHEDULE', schedOnLabel: 'Change the look on a timer', schedOnSub: 'Picks something new by itself, e.g. a new palette every day at 9:00.',
  schedWhat: 'WHAT TO CHANGE', wPalette: 'Palette', wTemplate: 'Clock style', wAll: 'Everything (style + colours)', wColors: 'Brand-new generated colours',
  schedEvery: 'HOW OFTEN', eDaily: 'Every day at a set time', eHourly: 'Every hour', eMins: 'Every N minutes', schedAt: 'TIME', schedMins: 'MINUTES',
  schedNext: 'Next change', schedOffTxt: 'Schedule is off.', schedMsgOn: 'Schedule', schedMsgOff: 'Schedule turned off.',
  dDaily: 'every day at', dHourly: 'every hour', dMins: 'every {n} min', sysNA: 'N/A'
});
Object.assign(i18n.UA, {
  tabPresets: 'ПРЕСЕТИ', tabAuto: 'АВТО',
  presetsHeading: 'Пресети', presetsSub: 'Збережи поточний вигляд під назвою й повертай його одним кліком або голосом: «увімкни нічний».',
  presetSaveTitle: 'ЗБЕРЕГТИ ПОТОЧНИЙ ВИГЛЯД', presetNamePh: 'Назва, напр. робочий, нічний, ігровий', presetSave: 'ЗБЕРЕГТИ', presetListTitle: 'МОЇ ПРЕСЕТИ',
  presetNone: 'Пресетів ще немає. Налаштуй вигляд, що подобається (стиль годинника, кольори, перемикачі), впиши назву вище й натисни ЗБЕРЕГТИ. Вигляд = стиль годинника + кольори + які частини годинника показано.',
  presetApply: 'ЗАСТОСУВАТИ', presetDelete: 'ВИДАЛИТИ', presetDeleteConfirm: 'ТОЧНО?', presetAuto: 'Вигляд',
  presetSaved: 'Вигляд збережено', presetUpdated: 'Вигляд оновлено', presetSame: 'Такий вигляд уже збережено як', presetFull: 'Забагато пресетів (максимум 24)', presetApplied: 'Пресет', presetUnknown: 'Немає такого пресета',
  aiSaveShort: '\uD83D\uDCBE ЗБЕРЕГТИ ВИГЛЯД', aiSaveLook: '\uD83D\uDCBE ЗБЕРЕГТИ ЦЕЙ ВИГЛЯД', presetListIs: 'Твої пресети: ', presetListNone: 'Пресетів ще немає. Скажи: «збережи цей вигляд як нічний».',
  autoHeading: 'Авто', autoSub: 'Тема за часом доби і таймер для випадкових змін.',
  autoThemeTitle: 'АВТОТЕМА', autoOnLabel: 'Міняти вигляд за часом доби', autoOnSub: 'Для дня, вечора й ночі можна вибрати свій пресет або палітру.',
  autoMode: 'Коли перемикати', autoModeTime: 'За годинником (час нижче)', autoModeSun: 'За сходом / заходом сонця',
  slotDay: 'ДЕНЬ', slotEve: 'ВЕЧІР', slotNight: 'НІЧ', slotKeep: '\u2014 не змінювати \u2014', grpPresets: 'Мої пресети', grpPalettes: 'Палітри',
  autoLat: 'ШИРОТА', autoLon: 'ДОВГОТА', autoSunHint: 'Потрібні твої координати (інтернет не використовується). День починається зі сходом, вечір за годину до заходу, ніч через годину після заходу. Без координат діє час за годинником.',
  autoApplyNow: 'ЗАСТОСУВАТИ ПОТОЧНИЙ ПЕРІОД ЗАРАЗ', autoSkipOff: 'СЬОГОДНІ НІЧОГО НЕ МІНЯТИ', autoSkipOn: 'СЬОГОДНІ ЗАМОРОЖЕНО \u2014 НАТИСНИ, ЩОБ ПРОДОВЖИТИ',
  autoNow: 'Зараз', autoNext: 'наступна зміна', autoOffTxt: 'Автотему вимкнено.',
  autoThemeMsg: 'Автотема', skipOnMsg: 'Сьогодні нічого не змінюватиму (автотема й розклад на паузі).', skipOffMsg: 'Автоматичні зміни знову працюють.',
  schedTitle: 'ВИПАДКОВО ЗА РОЗКЛАДОМ', schedOnLabel: 'Міняти вигляд за таймером', schedOnSub: 'Сам вибирає щось нове, напр. нову палітру щодня о 9:00.',
  schedWhat: 'ЩО МІНЯТИ', wPalette: 'Палітру', wTemplate: 'Стиль годинника', wAll: 'Усе (стиль + кольори)', wColors: 'Нові згенеровані кольори',
  schedEvery: 'ЯК ЧАСТО', eDaily: 'Щодня в задану годину', eHourly: 'Щогодини', eMins: 'Кожні N хвилин', schedAt: 'ЧАС', schedMins: 'ХВИЛИН',
  schedNext: 'Наступна зміна', schedOffTxt: 'Розклад вимкнено.', schedMsgOn: 'Розклад', schedMsgOff: 'Розклад вимкнено.',
  dDaily: 'щодня о', dHourly: 'щогодини', dMins: 'кожні {n} хв', sysNA: 'Н/Д'
});

/* ====================================================================== presets ====================================================================== */
function refreshLook() { sanitize(state); save(); applyVisual(); renderPalettes(); renderTemplates(); renderPickers(); }
function curLook() {
  const sh = show();
  return {tpl: state.tpl, palette: state.palette, custom: clone(state.custom), show: {analog: !!sh.analog, clock: !!sh.clock, date: !!sh.date, code: !!sh.code}};
}
function lookColors(l) { return l.palette === -1 ? l.custom : (palettes[l.palette] || palettes[0]); }
function lookEq(a, b) {
  if (a.tpl !== b.tpl || a.palette !== b.palette) return false;
  if (a.palette === -1 && ['bg', 'text', 'accent', 'warm'].some(k => String(a.custom[k]).toLowerCase() !== String(b.custom[k]).toLowerCase())) return false;
  return ['analog', 'clock', 'date', 'code'].every(k => !!a.show[k] === !!b.show[k]);
}
function applyLook(l) {
  state.tpl = l.tpl;
  state.dtheme = 0; state.scene = 0;   // 3.8: a saved look is a normal palette: the special theme goes off
  if (l.palette === -1) { state.custom = clone(l.custom); state.palette = -1; } else state.palette = l.palette;
  state.show[l.tpl] = {...l.show};
}
/* a saved look by name, tolerant to Ukrainian endings ("нічний" / "нічного") */
function findPresetByName(v) {
  const f = flat(v); if (!f || !state.presets.length) return null;
  const exact = state.presets.find(p => flat(p.name) === f); if (exact) return exact;
  const tk = toks(v), joined = tk.join(''); let best = null, bl = 0;
  for (const p of state.presets) {
    const full = flat(p.name); if (!full) continue;
    const stem = full.length >= 6 ? full.slice(0, full.length - 2) : full;
    if (stem.length < 3) continue;
    if ((joined.includes(full) || tk.some(w => w.length >= stem.length && w.startsWith(stem))) && stem.length > bl) { best = p; bl = stem.length; }
  }
  return best;
}
/* name empty = automatic name; an existing name is overwritten with the current look */
function savePreset(name) {
  name = String(name || '').replace(/\s+/g, ' ').trim().slice(0, 24);
  const look = curLook();
  if (!name) {
    const dk = ydDeskSnap(), dup = state.presets.find(p => lookEq(p.look, look) && JSON.stringify(p.desk || null) === JSON.stringify(dk)); if (dup) return {p: dup, status: 'same'};
    let n = state.presets.length + 1, nm;
    do { nm = t('presetAuto') + ' ' + n++; } while (state.presets.some(p => flat(p.name) === flat(nm)));
    name = nm;
  }
  const ex = state.presets.find(p => flat(p.name) === flat(name)), desk = ydKeepDesk(ydDeskSnap());   // Release 1.1: a preset is the whole desktop
  if (ex) { ex.look = look; if (desk) ex.desk = desk; else delete ex.desk; save(); renderAll(); return {p: ex, status: 'updated'}; }
  if (state.presets.length >= PRESET_MAX) return {p: null, status: 'full'};
  const p = {id: 'p' + Date.now().toString(36) + Math.random().toString(36).slice(2, 5), name, look}; if (desk) p.desk = desk;
  state.presets.push(p); save(); renderAll();
  return {p, status: 'new'};
}
function presetMsg(r) {
  if (!r.p) return t('presetFull');
  return (r.status === 'same' ? t('presetSame') : r.status === 'updated' ? t('presetUpdated') : t('presetSaved')) + ': \u00ab' + r.p.name + '\u00bb';
}
function presetListText() { return state.presets.length ? t('presetListIs') + state.presets.map(p => '\u00ab' + p.name + '\u00bb').join(', ') : t('presetListNone'); }

function presetSlotSave(n) {   // Release 1.1: quick slot = a preset that remembers a number
  const look = curLook(), desk = ydKeepDesk(ydDeskSnap()), ex = state.presets.find(p => p.slot === n);
  if (ex) { ex.look = look; if (desk) ex.desk = desk; else delete ex.desk; save(); renderAll(); toast(t('slotSaved') + ' ' + n); return ex; }
  if (state.presets.length >= PRESET_MAX) { toast(t('presetFull')); return null; }
  const p = {id: 'p' + Date.now().toString(36) + Math.random().toString(36).slice(2, 5), name: ydUniqueName(t('slotWord') + ' ' + n), look, slot: n}; if (desk) p.desk = desk;
  state.presets.push(p); save(); renderAll(); toast(t('slotSaved') + ' ' + n); return p;
}
function presetSetSlot(p, n) {   // n = 0 -> no slot; a slot holds one preset: the old one just loses its number
  state.presets.forEach(x => { if (n && x !== p && x.slot === n) x.slot = 0; });
  p.slot = n; save(); renderAll();
}
const presetLast = () => { try { return localStorage.getItem('yd.lastPreset') || ''; } catch (_) { return ''; } };
function presetSwatch(p, cls) {
  const sw = document.createElement('div'); sw.className = cls || 'preset-sw';
  const c = lookColors(p.look); [c.bg, c.accent, c.text, c.warm].forEach(col => { const s = document.createElement('span'); s.style.background = col; sw.appendChild(s); });
  return sw;
}
function presetArmed(btn, label, sure, fn) {   // a button that needs a second click within 3 s
  let armed = null;
  btn.textContent = label;
  btn.onclick = e => {
    e.stopPropagation();
    if (!armed) { btn.textContent = sure; btn.classList.add('armed'); armed = setTimeout(() => { armed = null; btn.textContent = label; btn.classList.remove('armed'); }, 3000); return; }
    clearTimeout(armed); armed = null; fn();
  };
}
function renderPresetSlots() {
  const box = $('presetSlots'); if (!box) return;
  box.innerHTML = '';
  const last = presetLast();
  for (let n = 1; n <= PRESET_SLOTS; n++) {
    const p = state.presets.find(x => x.slot === n);
    const card = document.createElement('div'); card.className = 'slot-card' + (p ? ' full' : ' empty') + (p && p.id === last ? ' last' : '');
    const num = document.createElement('div'); num.className = 'slot-n'; num.textContent = String(n);
    const body = document.createElement('div'); body.className = 'slot-body';
    if (p) {
      body.appendChild(presetSwatch(p, 'slot-sw'));
      const nm = document.createElement('div'); nm.className = 'slot-name'; nm.textContent = p.name; nm.title = p.name;
      const meta = document.createElement('div'); meta.className = 'slot-meta'; meta.textContent = (p.id === last ? '● ' + t('presetActive') + ' · ' : '') + t(p.desk ? 'presetFullTag' : 'presetLookTag');
      body.append(nm, meta);
      card.onclick = () => { applyPresetFull(p); };
      card.tabIndex = 0; card.setAttribute('role', 'button');
      card.onkeydown = e => { if (e.key === 'Enter' || e.key === ' ') { e.preventDefault(); applyPresetFull(p); } };
    } else {
      const e0 = document.createElement('div'); e0.className = 'slot-empty'; e0.textContent = t('slotEmpty'); body.appendChild(e0);
    }
    const act = document.createElement('div'); act.className = 'slot-act';
    const sv = document.createElement('button'); sv.type = 'button'; sv.className = 'mini-act';
    if (p) presetArmed(sv, t('slotOver'), t('slotSure'), () => presetSlotSave(n)); else { sv.textContent = t('slotSaveHere'); sv.onclick = e => { e.stopPropagation(); presetSlotSave(n); }; }
    act.appendChild(sv);
    if (p) { const fr = document.createElement('button'); fr.type = 'button'; fr.className = 'mini-act'; fr.textContent = t('slotFree'); fr.onclick = e => { e.stopPropagation(); presetSetSlot(p, 0); }; act.appendChild(fr); }
    card.append(num, body, act); box.appendChild(card);
  }
}
function renderPresets() {
  renderPresetSlots();
  const box = $('presetList'); if (!box) return;
  box.innerHTML = '';
  if (!state.presets.length) { const e = document.createElement('div'); e.className = 'preset-empty'; e.textContent = t('presetNone'); box.appendChild(e); return; }
  const last = presetLast();
  state.presets.forEach(p => {
    const row = document.createElement('div'); row.className = 'preset-row' + (p.id === last ? ' last' : '');
    const sw = presetSwatch(p);
    const inp = document.createElement('input'); inp.type = 'text'; inp.className = 'ex-input'; inp.maxLength = 24; inp.value = p.name; inp.spellcheck = false;
    inp.onchange = () => {
      const nv = inp.value.replace(/\s+/g, ' ').trim().slice(0, 24);
      if (!nv || state.presets.some(x => x !== p && flat(x.name) === flat(nv))) { inp.value = p.name; return; }
      p.name = nv; save(); renderAll();
    };
    const meta = document.createElement('span'); meta.className = 'preset-meta'; meta.textContent = String(p.look.tpl + 1).padStart(2, '0') + ' ' + tpls[p.look.tpl][0] + ' · ' + t(p.desk ? 'presetFullTag' : 'presetLookTag');
    const sl = document.createElement('select'); sl.className = 'preset-slot-sel'; sl.title = t('slotWord');
    for (let n = 0; n <= PRESET_SLOTS; n++) { const o = document.createElement('option'); o.value = String(n); o.textContent = n ? '№ ' + n : '—'; sl.appendChild(o); }
    sl.value = String(p.slot || 0); sl.onchange = () => presetSetSlot(p, +sl.value);
    const ap = document.createElement('button'); ap.type = 'button'; ap.className = 'mini-act primary'; ap.textContent = t('presetApply');
    ap.onclick = () => { applyPresetFull(p); };
    const up = document.createElement('button'); up.type = 'button'; up.className = 'mini-act'; up.title = t('presetUpdateTip');
    presetArmed(up, t('presetUpdateBtn'), t('slotSure'), () => { const look = curLook(), desk = ydKeepDesk(ydDeskSnap()); p.look = look; if (desk) p.desk = desk; else delete p.desk; save(); renderAll(); toast(t('presetUpdated') + ': «' + p.name + '»'); });
    const cp = document.createElement('button'); cp.type = 'button'; cp.className = 'mini-act'; cp.textContent = t('presetCopy');
    cp.onclick = () => { ydCopyCode(ydPresetsExport([p])); };
    const del = document.createElement('button'); del.type = 'button'; del.className = 'mini-act';
    presetArmed(del, t('presetDelete'), t('presetDeleteConfirm'), () => { state.presets = state.presets.filter(x => x !== p); sanitize(state); save(); renderAll(); });
    row.append(sw, inp, meta, sl, ap, up, cp, del); box.appendChild(row);
  });
}

/* ====================================================================== sun & slots ====================================================================== */
const SLOT_KEYS = ['day', 'eve', 'night'];
/* sunrise / sunset in minutes of the local day (NOAA-style approximation, accurate to a few minutes); null near the poles */
function sunTimes(date, lat, lon) {
  const rad = Math.PI / 180, N = Math.floor((Date.UTC(date.getFullYear(), date.getMonth(), date.getDate()) - Date.UTC(date.getFullYear(), 0, 0)) / 86400000);
  const lngHour = lon / 15, mod = (v, m) => ((v % m) + m) % m;
  const calc = rise => {
    const tt = N + ((rise ? 6 : 18) - lngHour) / 24, M = 0.9856 * tt - 3.289;
    const L = mod(M + 1.916 * Math.sin(M * rad) + 0.020 * Math.sin(2 * M * rad) + 282.634, 360);
    let RA = mod(Math.atan(0.91764 * Math.tan(L * rad)) / rad, 360);
    RA += Math.floor(L / 90) * 90 - Math.floor(RA / 90) * 90; RA /= 15;
    const sinDec = 0.39782 * Math.sin(L * rad), cosDec = Math.cos(Math.asin(sinDec));
    const cosH = (Math.cos(90.833 * rad) - sinDec * Math.sin(lat * rad)) / (cosDec * Math.cos(lat * rad));
    if (cosH > 1 || cosH < -1) return null;
    const H = (rise ? 360 - Math.acos(cosH) / rad : Math.acos(cosH) / rad) / 15;
    const T = H + RA - 0.06571 * tt - 6.622, UT = mod(T - lngHour, 24);
    return mod(UT - date.getTimezoneOffset() / 60, 24) * 60;
  };
  const r = calc(true), s = calc(false);
  return r == null || s == null ? null : {rise: r, set: s};
}
const hm = str => { const m = /^(\d\d):(\d\d)$/.exec(str); return m ? Number(m[1]) * 60 + Number(m[2]) : 0; };
const fmtHm = min => { min = ((Math.round(min) % 1440) + 1440) % 1440; return pad2(Math.floor(min / 60)) + ':' + pad2(min % 60); };
/* [{slot, at}] for the given day: from the typed times, or from the sun when that mode is on and coordinates are known */
function slotBounds(now) {
  const th = state.auto.theme;
  if (th.mode === 'sun' && th.lat !== '' && th.lon !== '') {
    const s = sunTimes(now, th.lat, th.lon);
    if (s) return [{slot: 'day', at: s.rise}, {slot: 'eve', at: s.set - 60}, {slot: 'night', at: s.set + 60}].map(x => ({slot: x.slot, at: ((x.at % 1440) + 1440) % 1440}));
  }
  return SLOT_KEYS.map(k => ({slot: k, at: hm(th.t[k])}));
}
function slotInfo(now) {
  const b = slotBounds(now).sort((x, y) => x.at - y.at), m = now.getHours() * 60 + now.getMinutes();
  let cur = b[b.length - 1];                       // before the first boundary of the day = still the last one of yesterday
  for (const x of b) if (x.at <= m) cur = x;
  const nx = b.find(x => x.at > m) || b[0];
  return {slot: cur.slot, next: nx.at, bounds: b};
}
function applyRef(ref) {
  if (!ref) return false;
  if (ref.startsWith('p:')) { const p = state.presets.find(x => x.id === ref.slice(2)); if (!p) return false; applyLook(p.look); }
  else if (ref.startsWith('pal:')) { const i = Number(ref.slice(4)); if (!palettes[i]) return false; state.palette = i; state.dtheme = 0; state.scene = 0; }
  else return false;
  refreshLook(); return true;
}

/* ====================================================================== auto theme + schedule engine ====================================================================== */
const isSkipped = () => state.auto.skip === dayKey();
function autoTick() {
  if (!EX_PRIMARY) return;
  const A = state.auto, th = A.theme, now = new Date();
  if (th.on) {
    const cur = slotInfo(now).slot;
    if (th.last !== cur) {
      th.last = cur;                       // while the day is frozen the change is only "seen", so it does not jump in at midnight
      if (!isSkipped()) applyRef(th[cur]);
      save();
    }
  }
  if (A.sched.on && schedDue(now)) {
    A.sched.last = now.getTime();
    if (!isSkipped()) { ACTIONS.randomize({what: A.sched.what}); refreshLook(); }
    save();
  }
  renderAutoStatus();
}
function schedDue(now) {
  const s = state.auto.sched, last = s.last || 0, tm = now.getTime();
  if (s.every === 'daily') { const h = hm(s.at), target = new Date(now.getFullYear(), now.getMonth(), now.getDate(), Math.floor(h / 60), h % 60).getTime(); return tm >= target && last < target; }
  if (s.every === 'hourly') return last < new Date(now.getFullYear(), now.getMonth(), now.getDate(), now.getHours()).getTime();
  return tm - last >= s.mins * 60000;
}
function schedNextText(now) {
  const s = state.auto.sched, tm = now.getTime();
  let at;
  if (s.every === 'daily') { const h = hm(s.at); at = new Date(now.getFullYear(), now.getMonth(), now.getDate(), Math.floor(h / 60), h % 60); if (at.getTime() <= tm || (s.last || 0) >= at.getTime()) at = new Date(at.getTime() + 86400000); }
  else if (s.every === 'hourly') at = new Date(now.getFullYear(), now.getMonth(), now.getDate(), now.getHours() + 1);
  else at = new Date(Math.max(tm, (s.last || 0) + s.mins * 60000));
  return pad2(at.getHours()) + ':' + pad2(at.getMinutes());
}
function describeSched() {
  const s = state.auto.sched, what = {palette: t('wPalette'), template: t('wTemplate'), all: t('wAll'), colors: t('wColors')}[s.what];
  const when = s.every === 'daily' ? t('dDaily') + ' ' + s.at : s.every === 'hourly' ? t('dHourly') : t('dMins').replace('{n}', s.mins);
  return when + ' \u00b7 ' + what.toLowerCase();
}
/* called by the chat / voice (SIDE actions in ai.js) and by the editor */
function setAutoTheme(on) {
  const th = state.auto.theme; th.on = !!on; th.last = '';
  if (on && !th.day && !th.eve && !th.night) {     // first time: sensible defaults (light day, warm evening, dark night)
    const pi = n => palettes.findIndex(p => p.name === n);
    th.day = 'pal:' + pi('Arctic'); th.eve = 'pal:' + pi('Warm Sand'); th.night = 'pal:' + pi('Midnight Blue');
  }
  sanitize(state); save(); renderAutoUi(); if (on) autoTick();
}
function setSkipToday(on) { state.auto.skip = on ? dayKey() : ''; save(); renderAutoUi(); }
function applyScheduleCfg(a) {
  const s = state.auto.sched;
  if (a.on === false) { s.on = false; save(); renderAutoUi(); return t('schedMsgOff'); }
  if (a.what !== undefined) { if (!['palette', 'template', 'all', 'colors'].includes(a.what)) return null; s.what = a.what; }
  if (a.every !== undefined) { if (!['daily', 'hourly', 'mins'].includes(a.every)) return null; s.every = a.every; }
  if (a.at !== undefined) { if (!HM_RE.test(String(a.at))) return null; s.at = String(a.at); }
  if (a.mins !== undefined) { const n = Math.round(Number(a.mins)); if (!(n >= 5 && n <= 1440)) return null; s.mins = n; }
  s.on = true; s.last = Date.now(); sanitize(state); save(); renderAutoUi();
  return t('schedMsgOn') + ': ' + describeSched();
}

/* ====================================================================== editor UI: AUTO tab ====================================================================== */
function fillSlotSelect(sel, value) {
  sel.innerHTML = '';
  const keep = document.createElement('option'); keep.value = ''; keep.textContent = t('slotKeep'); sel.appendChild(keep);
  if (state.presets.length) {
    const g = document.createElement('optgroup'); g.label = t('grpPresets');
    state.presets.forEach(p => { const o = document.createElement('option'); o.value = 'p:' + p.id; o.textContent = p.name; g.appendChild(o); });
    sel.appendChild(g);
  }
  const g2 = document.createElement('optgroup'); g2.label = t('grpPalettes');
  palettes.forEach((p, i) => { const o = document.createElement('option'); o.value = 'pal:' + i; o.textContent = p.name; g2.appendChild(o); });
  sel.appendChild(g2); sel.value = value || '';
}
function buildSlots() {
  const box = $('autoSlots'); if (!box) return; box.innerHTML = '';
  SLOT_KEYS.forEach(k => {
    const row = document.createElement('div'); row.className = 'slot-row';
    const lab = document.createElement('b'); lab.textContent = t({day: 'slotDay', eve: 'slotEve', night: 'slotNight'}[k]);
    const tm = document.createElement('input'); tm.type = 'time'; tm.className = 'ex-input'; tm.id = 'slotT_' + k;
    tm.onchange = () => { if (HM_RE.test(tm.value)) { state.auto.theme.t[k] = tm.value; state.auto.theme.last = ''; save(); autoTick(); } renderAutoUi(); };
    const sel = document.createElement('select'); sel.id = 'slotS_' + k;
    sel.onchange = () => { state.auto.theme[k] = sel.value; state.auto.theme.last = ''; sanitize(state); save(); autoTick(); };
    row.append(lab, tm, sel); box.appendChild(row);
  });
}
function renderAutoUi() {
  if (!$('autoSlots')) return;
  const A = state.auto, th = A.theme, s = A.sched, sun = th.mode === 'sun';
  const sw = (id, on) => { const b = $(id); b.classList.toggle('on', !!on); b.setAttribute('aria-checked', String(!!on)); };
  sw('autoThemeToggle', th.on); sw('schedToggle', s.on);
  $('autoMode').value = th.mode;
  $('sunBox').classList.toggle('on', sun);
  if (document.activeElement !== $('autoLat')) $('autoLat').value = th.lat; if (document.activeElement !== $('autoLon')) $('autoLon').value = th.lon;
  const b = slotBounds(new Date()), at = {}; b.forEach(x => at[x.slot] = x.at);
  SLOT_KEYS.forEach(k => {
    const tm = $('slotT_' + k), sel = $('slotS_' + k);
    tm.value = fmtHm(sun && th.lat !== '' && th.lon !== '' ? at[k] : hm(th.t[k])); tm.disabled = sun && th.lat !== '' && th.lon !== '';
    fillSlotSelect(sel, th[k]);
  });
  const sk = isSkipped(), skb = $('autoSkip'); skb.textContent = t(sk ? 'autoSkipOn' : 'autoSkipOff'); skb.classList.toggle('armed', sk);
  $('schedWhat').value = s.what; $('schedEvery').value = s.every;
  if (document.activeElement !== $('schedAt')) $('schedAt').value = s.at; if (document.activeElement !== $('schedMins')) $('schedMins').value = s.mins;
  $('schedAtBox').style.display = s.every === 'daily' ? '' : 'none'; $('schedMinsBox').style.display = s.every === 'mins' ? '' : 'none';
  renderAutoStatus();
}
function renderAutoStatus() {
  const a = $('autoStatus'), b = $('schedStatus'); if (!a || !b) return;
  const th = state.auto.theme, s = state.auto.sched, now = new Date();
  if (th.on) { const i = slotInfo(now); a.textContent = t('autoNow') + ': ' + t({day: 'slotDay', eve: 'slotEve', night: 'slotNight'}[i.slot]) + ' \u00b7 ' + t('autoNext') + ' ' + fmtHm(i.next) + (isSkipped() ? ' \u00b7 \u2744' : ''); }
  else a.textContent = t('autoOffTxt');
  b.textContent = s.on ? describeSched() + ' \u00b7 ' + t('schedNext') + ' ' + schedNextText(now) + (isSkipped() ? ' \u00b7 \u2744' : '') : t('schedOffTxt');
}
function renderAll() { renderPresets(); renderAutoUi(); }

function wireExtras() {
  const nm = $('presetName'); nm.placeholder = t('presetNamePh');
  const doSave = () => { const r = savePreset(nm.value); if (r.p) { nm.value = ''; toast(presetMsg(r)); } else toast(presetMsg(r)); };
  $('presetSaveBtn').onclick = doSave;
  nm.addEventListener('keydown', e => { if (e.key === 'Enter') { e.preventDefault(); doSave(); } });
  $('autoThemeToggle').onclick = () => setAutoTheme(!state.auto.theme.on);
  $('autoMode').onchange = e => { state.auto.theme.mode = e.target.value; state.auto.theme.last = ''; save(); renderAutoUi(); autoTick(); };
  const coord = (id, key) => $(id).onchange = e => { const v = e.target.value.trim(); state.auto.theme[key] = v === '' ? '' : Number(v.replace(',', '.')); state.auto.theme.last = ''; sanitize(state); save(); renderAutoUi(); autoTick(); };
  coord('autoLat', 'lat'); coord('autoLon', 'lon');
  $('autoApplyNow').onclick = () => { const cur = slotInfo(new Date()).slot; if (!applyRef(state.auto.theme[cur])) toast(t('slotKeep')); else { state.auto.theme.last = cur; save(); } };
  $('autoSkip').onclick = () => setSkipToday(!isSkipped());
  $('schedToggle').onclick = () => { const s = state.auto.sched; if (s.on) applyScheduleCfg({on: false}); else applyScheduleCfg({}); };
  $('schedWhat').onchange = e => { state.auto.sched.what = e.target.value; save(); renderAutoUi(); };
  $('schedEvery').onchange = e => { state.auto.sched.every = e.target.value; state.auto.sched.last = Date.now(); save(); renderAutoUi(); };
  $('schedAt').onchange = e => { if (HM_RE.test(e.target.value)) { state.auto.sched.at = e.target.value; state.auto.sched.last = Date.now(); save(); } renderAutoUi(); };
  $('schedMins').onchange = e => { const n = Math.round(Number(e.target.value)); if (n >= 5 && n <= 1440) { state.auto.sched.mins = n; state.auto.sched.last = Date.now(); save(); } renderAutoUi(); };
}

/* ====================================================================== system panel ====================================================================== */
const fmtRate = b => {
  b = Math.max(0, Number(b) || 0);
  if (b < 1024) return Math.round(b) + ' B/s';
  if (b < 1048576) return (b / 1024).toFixed(b < 10240 ? 1 : 0) + ' KB/s';
  return (b / 1048576).toFixed(b < 10485760 ? 1 : 0) + ' MB/s';
};
function sysSet(id, pct, text) {
  const v = Number(pct), ok = Number.isFinite(v) && v >= 0;
  setText($(id + 'Pct'), ok ? (text || Math.round(v) + '%') : t('sysNA'));
  $(id + 'Bar').style.width = (ok ? Math.max(0, Math.min(100, v)) : 0) + '%';
}
function sysRender(j) {
  sysSet('sysCpu', j.cpu); sysSet('sysRam', j.ram && j.ram.pct);
  sysSet('sysGpu', j.gpu);
  sysSet('sysDisk', j.disk && j.disk.pct);
  setText($('sysDiskLbl'), j.disk && j.disk.drive ? 'DISK ' + j.disk.drive : 'DISK');
  if (j.ram) $('sysRamPct').title = (j.ram.usedGb || 0).toFixed(1) + ' / ' + (j.ram.totalGb || 0).toFixed(1) + ' GB';
  if (j.disk) $('sysDiskPct').title = (j.disk.usedGb || 0).toFixed(0) + ' / ' + (j.disk.totalGb || 0).toFixed(0) + ' GB';
  setText($('sysNet'), '\u2193 ' + fmtRate(j.net && j.net.down) + '   \u2191 ' + fmtRate(j.net && j.net.up));
}
/* 3.1: real component names instead of the bare words CPU / GPU. The host asks Windows once (WMI), the page shortens the names so they fit the panel. */
function hwShort(raw, kind) {
  let s = String(raw || '').replace(/\((R|TM|C)\)/gi, '').replace(/[\u00ae\u2122]/g, '').replace(/\s+/g, ' ').trim();
  if (kind === 'cpu') {
    s = s.replace(/\s*@\s*[\d.,]+\s*[GM]Hz/i, '').replace(/^\d+(st|nd|rd|th)\s+Gen\s+/i, '').replace(/^(Intel|AMD)\s+/i, '')
      .replace(/\b(\d+|Dual|Quad|Six|Eight|Twelve|Sixteen)[- ]Core\b/i, '').replace(/\b(Processor|CPU)\b/gi, '').replace(/\s+with\s+Radeon.*$/i, '');
  } else {
    s = s.replace(/^(NVIDIA|AMD|ATI|Intel)\s+/i, '').replace(/^GeForce\s+/i, '').replace(/^Radeon\s+(?=RX|PRO|R\d|HD|VII)/i, '').replace(/\s+(Laptop\s+)?GPU$/i, m => /laptop/i.test(m) ? ' Laptop' : '');
  }
  s = s.replace(/\s+/g, ' ').trim();
  return s || '';
}
let hwDone = false, hwTries = 0;
function hwApply(j) {
  [['sysCpuLbl', j.cpu, 'cpu', 'CPU'], ['sysGpuLbl', j.gpu, 'gpu', 'GPU']].forEach(([id, raw, kind, def]) => {
    const el = $(id); if (!el) return;
    const n = hwShort(raw, kind);
    setText(el, n || def); el.classList.toggle('hw-name', !!n); el.title = raw ? String(raw) : '';
  });
}
function hwPoll() {
  if (!HOST || hwDone) return;
  fetch('/__hwinfo', {headers: {'X-YD': '1'}, cache: 'no-store'}).then(r => r.ok ? r.json() : null).then(j => {
    if (j && (j.cpu || j.gpu)) { hwDone = true; hwApply(j); }
    else if (++hwTries < 8) setTimeout(hwPoll, 4000);
  }).catch(() => { if (++hwTries < 8) setTimeout(hwPoll, 4000); });
}
function sysPoll() {
  if (!HOST || state.hidden.sysPanel || document.hidden) return; if (window.ydPf && ydPf.sysSkip()) return;   // Release 1.2: the extra monitor asks 3 times less often
  fetch('/__sysinfo', {headers: {'X-YD': '1'}, cache: 'no-store'}).then(r => r.ok ? r.json() : null).then(j => { if (j) sysRender(j); }).catch(() => {});
}

/* ====================================================================== init ====================================================================== */
(function initExtras() {
  const prev = window.aiOnTranslate;
  window.aiOnTranslate = () => { if (prev) prev(); $('presetName').placeholder = t('presetNamePh'); buildSlots(); renderAll(); };
  buildSlots(); wireExtras(); renderAll();
  if (HOST) { sysPoll(); setInterval(sysPoll, 2000); hwPoll(); }
  if (EX_PRIMARY) { setTimeout(autoTick, 2500); setInterval(autoTick, 20000); }
  else setInterval(renderAutoStatus, 20000);
})();
