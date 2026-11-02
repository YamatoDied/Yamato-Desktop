'use strict';
/* Yamato Desktop YD 3.1 - TIMER WIDGET.
   Loaded after script.js, ai.js and extras.js (uses their globals: state, save, SIDE, localIntent, i18n ...).
   - The widget is hidden until the user adds it (Edit -> LAYOUT -> WIDGETS, or "add a timer" in the AI chat).
   - A running timer saves only the moment it ends (state.timer.endAt), so every monitor counts down by itself and nothing is written each second.
   - Only the primary monitor changes the state and plays the alarm; extra monitors just mirror it. */

const TW_PRIMARY = !SECONDARY;
const TW_SIZES = [.72, .86, 1, 1.28, 1.65], TW_SIZE_NAMES = ['XS', 'S', 'M', 'L', 'XL'];   // 3.1: widget scale
const TW_BEEPS = [1, 2, 4];                      // signal length = number of beep rounds (short / medium / long)
const twQuickList = () => state.timer.quick;     // minutes, one click on the widget = set and start

Object.assign(i18n.EN, {
  elTimer: 'Timer', twTitle: '// TIMER', twReady: 'READY', twRunning: 'RUNNING', twPaused: 'PAUSED', twDone: 'TIME IS UP', twMinShort: 'min',
  wgTitle: 'WIDGETS', wgText: 'Add extra widgets to the desktop. Move them in "Move elements" mode like everything else.',
  twAddLabel: 'Timer widget', twAddSub: 'Show a countdown timer and stopwatch on the desktop',
  twInstallBtn: 'INSTALL TIMER', twUninstallBtn: 'UNINSTALL WIDGET',
  twInstalled: 'INSTALLED', twNotInstalled: 'NOT INSTALLED',
  twHours: 'HOURS', twMinutes: 'MINUTES', twSeconds: 'SECONDS',
  twStartBtn: 'START', twPauseBtn: 'PAUSE', twResumeBtn: 'RESUME', twResetBtn: 'RESET',
  twModeTimer: 'TIMER', twModeStopwatch: 'STOPWATCH',
  twSoundLabel: 'Sound when time is up', twSoundSub: 'A short series of beeps', twTest: 'TEST SOUND',
  twHint: 'The wallpaper sits behind the desktop icons, so it cannot be clicked there. Control the timer here, in the AI chat (Ctrl+Alt+A: "timer for 10 minutes", "pause the timer", "remove the timer"), or click the widget buttons while the chat is open.',
  twStLeft: 'Left', twStOff: 'Timer widget is not installed. Click Install above.',
  twMsgTimer: 'Timer', twMsgStart: 'Timer started', twMsgPause: 'Timer paused', twMsgReset: 'Timer reset', twMsgOn: 'Timer installed', twMsgOff: 'Timer uninstalled'
});
Object.assign(i18n.UA, {
  elTimer: 'Таймер', twTitle: '// ТАЙМЕР', twReady: 'ГОТОВИЙ', twRunning: 'ПРАЦЮЄ', twPaused: 'ПАУЗА', twDone: 'ЧАС ВИЙШОВ', twMinShort: 'хв',
  wgTitle: 'ВІДЖЕТИ', wgText: 'Додавай на робочий стіл додаткові віджети. Пересувай їх у режимі «Пересування», як і решту елементів.',
  twAddLabel: 'Віджет «Таймер»', twAddSub: 'Показати на робочому столі таймер зворотного відліку та секундомір',
  twInstallBtn: 'ВСТАНОВИТИ ТАЙМЕР', twUninstallBtn: 'ДЕІНСТАЛЮВАТИ ВІДЖЕТ',
  twInstalled: 'ВСТАНОВЛЕНО', twNotInstalled: 'НЕ ВСТАНОВЛЕНО',
  twHours: 'ГОДИНИ', twMinutes: 'ХВИЛИНИ', twSeconds: 'СЕКУНДИ',
  twStartBtn: 'СТАРТ', twPauseBtn: 'ПАУЗА', twResumeBtn: 'ПРОДОВЖИТИ', twResetBtn: 'СКИНУТИ',
  twModeTimer: 'ТАЙМЕР', twModeStopwatch: 'СЕКУНДОМІР',
  twSoundLabel: 'Звук, коли час вийшов', twSoundSub: 'Коротка серія сигналів', twTest: 'ПЕРЕВІРИТИ ЗВУК',
  twHint: 'Шпалера лежить за іконками робочого столу, тому клікати по ній там не можна. Керуй таймером тут, у ШІ-чаті (Ctrl+Alt+A: «таймер на 10 хвилин», «пауза таймера», «прибери таймер») або кнопками на віджеті, поки чат відкритий.',
  twStLeft: 'Залишилось', twStOff: 'Віджет таймера не встановлено. Натисни «Встановити» вище.',
  twMsgTimer: 'Таймер', twMsgStart: 'Таймер запущено', twMsgPause: 'Таймер на паузі', twMsgReset: 'Таймер скинуто', twMsgOn: 'Таймер встановлено', twMsgOff: 'Таймер деінстальовано'
});

Object.assign(i18n.EN, {
  twLookTitle: 'TIMER LOOK & BEHAVIOUR', twSizeLabel: 'Widget size',
  twBarLabel: 'Progress bar', twBarSub: 'The thin line under the time',
  twRingLabel: 'Pulse when time is up', twRingSub: 'The widget glows for 30 seconds',
  twVolLabel: 'VOLUME', twLenLabel: 'SIGNAL LENGTH', twLenShort: 'SHORT', twLenMid: 'MEDIUM', twLenLong: 'LONG',
  twQuickLabel: 'QUICK BUTTONS (MINUTES)', twQuickHint: 'Up to 6 numbers separated by commas, for example 5, 10, 25. One click on such a button sets that time and starts the timer.',
  twLookReset: 'RESET TIMER SETTINGS', twLookResetMsg: 'Timer settings reset'
});
Object.assign(i18n.UA, {
  twLookTitle: 'ВИГЛЯД І ПОВЕДІНКА ТАЙМЕРА', twSizeLabel: 'Розмір віджета',
  twBarLabel: 'Смужка прогресу', twBarSub: 'Тонка лінія під часом',
  twRingLabel: 'Пульсація, коли час вийшов', twRingSub: 'Віджет світиться 30 секунд',
  twVolLabel: 'ГУЧНІСТЬ', twLenLabel: 'ТРИВАЛІСТЬ СИГНАЛУ', twLenShort: 'КОРОТКИЙ', twLenMid: 'СЕРЕДНІЙ', twLenLong: 'ДОВГИЙ',
  twQuickLabel: 'ШВИДКІ КНОПКИ (ХВИЛИНИ)', twQuickHint: 'До 6 чисел через кому, наприклад 5, 10, 25. Один клік по такій кнопці ставить цей час і одразу запускає таймер.',
  twLookReset: 'СКИНУТИ НАЛАШТУВАННЯ ТАЙМЕРА', twLookResetMsg: 'Налаштування таймера скинуто'
});

/* ---------- time helpers ---------- */
const twPad = n => String(n).padStart(2, '0');
const twClamp = sec => Math.min(TM_MAX, Math.max(1, Math.round(sec)));
function twFmt(sec) {
  sec = Math.max(0, Math.round(sec));
  const h = Math.floor(sec / 3600), m = Math.floor(sec % 3600 / 60), s = sec % 60;
  return h ? `${h}:${twPad(m)}:${twPad(s)}` : `${twPad(m)}:${twPad(s)}`;
}
function twLeft() {
  const T = state.timer;
  if (T.subMode === 'sw') {
    if (T.mode === 'run') return Math.max(0, Math.floor((Date.now() - (T.swStart || Date.now())) / 1000));
    if (T.mode === 'pause') return T.left || 0;
    return 0;
  }
  if (T.mode === 'run') return Math.max(0, Math.ceil((T.endAt - Date.now()) / 1000));
  if (T.mode === 'pause') return T.left;
  if (T.mode === 'done') return 0;
  return T.total;
}

/* ---------- alarm (Web Audio, no files needed) ---------- */
let twCtx = null, twMaster = null;
function twAudio() {
  try {
    if (!twCtx) twCtx = new (window.AudioContext || window.webkitAudioContext)();
    if (twCtx.state === 'suspended') twCtx.resume();
    return twCtx;
  } catch (_) { return null; }
}
function twAlarmStop() {
  if (!twMaster) return;
  try { twMaster.gain.cancelScheduledValues(0); twMaster.gain.value = 0; twMaster.disconnect(); } catch (_) {}
  twMaster = null;
}
function twAlarm() {
  const ctx = twAudio(); if (!ctx) return;
  twAlarmStop();
  const master = ctx.createGain(); master.gain.value = (state.timer.vol / 100) * .31; master.connect(ctx.destination); twMaster = master;
  const t0 = ctx.currentTime + .05;
  for (let round = 0; round < (state.timer.beeps || 4); round++) for (let b = 0; b < 3; b++) {
    const o = ctx.createOscillator(), g = ctx.createGain(), st = t0 + round * 1.5 + b * .28;
    o.type = 'sine'; o.frequency.value = b === 2 ? 1175 : 880;
    g.gain.setValueAtTime(0, st); g.gain.linearRampToValueAtTime(1, st + .02); g.gain.setValueAtTime(1, st + .13); g.gain.linearRampToValueAtTime(0, st + .18);
    o.connect(g); g.connect(master); o.start(st); o.stop(st + .2);
  }
}

/* ---------- state changes (primary monitor only) ---------- */
function twCommit() { save(); twRender(); twRenderEditor(); }
function twShow() { if (SECONDARY) return; if (state.hidden.timer) { state.hidden.timer = false; setOffsetStyle('timer'); save(); twRenderEditor(); } }
function twHide() {   // removing the widget also stops the timer, so nothing keeps ringing for an invisible widget
  if (SECONDARY) return;
  const T = state.timer; T.mode = 'idle'; T.left = T.total; T.endAt = 0; T.swStart = 0;
  state.hidden.timer = true; setOffsetStyle('timer'); twAlarmStop(); save(); twRenderEditor(); twRender();
}
function twSet(sec, startNow) {
  if (SECONDARY) return false;
  const T = state.timer; sec = twClamp(sec); twAlarmStop();
  T.total = sec; T.left = sec; T.endAt = 0; T.mode = 'idle';
  if (startNow) { T.mode = 'run'; T.endAt = Date.now() + sec * 1000; }
  twCommit(); return true;
}
function twStart() {
  if (SECONDARY) return;
  const T = state.timer; twAlarmStop();
  if (T.mode === 'run') return;
  if (T.subMode === 'sw') {
    T.swStart = Date.now() - (T.left || 0) * 1000;
  } else {
    if (T.mode === 'pause' && T.left > 0) T.endAt = Date.now() + T.left * 1000;
    else { T.left = T.total; T.endAt = Date.now() + T.total * 1000; }
  }
  T.mode = 'run'; twCommit();
}
function twPause() {
  if (SECONDARY) return;
  const T = state.timer; if (T.mode !== 'run') return;
  T.left = Math.max(0, twLeft()); T.endAt = 0; T.swStart = 0; T.mode = 'pause'; twCommit();
}
const twToggle = () => state.timer.mode === 'run' ? twPause() : twStart();
function twReset() {
  if (SECONDARY) return;
  const T = state.timer; twAlarmStop();
  T.mode = 'idle'; T.left = (T.subMode === 'sw' ? 0 : T.total); T.endAt = 0; T.swStart = 0; twCommit();
}
function twAdd(d) {   // +/- seconds, works in every mode
  if (SECONDARY) return;
  const T = state.timer; twAlarmStop();
  if (T.mode === 'run' || T.mode === 'pause') {
    const nl = twClamp(twLeft() + d);
    T.total = Math.max(nl, twClamp(T.total + d));
    if (T.mode === 'run') T.endAt = Date.now() + nl * 1000; else T.left = nl;
  } else { T.total = twClamp(T.total + d); T.left = T.total; T.mode = 'idle'; T.endAt = 0; }
  twCommit();
}
/* called every 250 ms: finishes a timer whose time ran out */
let twTickSig = '';
function twTick() {
  const T = state.timer;
  if (T.subMode !== 'sw' && T.mode === 'run' && Date.now() >= T.endAt) {
    T.mode = 'done'; T.left = 0;
    if (TW_PRIMARY) { save(); if (T.sound !== false) twAlarm(); twRenderEditor(); }
  }
  if (!state.hidden.timer || editorOpen) {
    if (!editorOpen && (document.hidden || document.documentElement.classList.contains('yd-paused'))) return;   // part 25: covered picture = no redraw
    const sig = T.mode + '|' + T.subMode + '|' + twFmt(twLeft()) + '|' + (T.mode === 'done' && Date.now() < T.endAt + 30000 ? 1 : 0) + '|' + (T.ring !== false ? 1 : 0);
    if (!editorOpen && sig === twTickSig) return;   // part 25: nothing changed = no DOM writes (was 4 times a second)
    twTickSig = sig; twRender();
  }
}

/* ---------- widget view ---------- */
function twRender() {
  const w = $('timerWidget'); if (!w) return;
  const T = state.timer;
  if (T.subMode === 'sw') {
    const elapsed = twLeft();
    $('twTime').textContent = twFmt(elapsed);
    $('twState').textContent = t(T.mode === 'run' ? 'twRunning' : (T.mode === 'pause' ? 'twPaused' : 'twReady')) + ' [SW]';
    $('twBar').style.width = ((elapsed % 60) / 60 * 100).toFixed(2) + '%';
    w.classList.toggle('is-run', T.mode === 'run'); w.classList.toggle('is-pause', T.mode === 'pause'); w.classList.remove('is-done', 'ring');
    $('twStart').textContent = T.mode === 'run' ? '\u275A\u275A' : '\u25B6\uFE0E';
    return;
  }
  const left = twLeft();
  $('twTime').textContent = twFmt(left);
  $('twState').textContent = t({idle: 'twReady', run: 'twRunning', pause: 'twPaused', done: 'twDone'}[T.mode]);
  const pct = T.mode === 'done' ? 100 : T.mode === 'idle' ? 0 : Math.min(100, Math.max(0, (T.total - left) / T.total * 100));
  $('twBar').style.width = pct.toFixed(2) + '%';
  w.classList.toggle('is-run', T.mode === 'run'); w.classList.toggle('is-pause', T.mode === 'pause'); w.classList.toggle('is-done', T.mode === 'done');
  w.classList.toggle('ring', T.ring !== false && T.mode === 'done' && Date.now() < T.endAt + 30000);   // pulses for 30 s after the end
  $('twStart').textContent = T.mode === 'run' ? '\u275A\u275A' : '\u25B6\uFE0E';
}
function twApplyLook() {   // size and the progress bar come from the settings
  const w = $('timerWidget'); if (!w) return;
  const T = state.timer;
  w.style.setProperty('--tws', TW_SIZES[T.size] ?? 1);
  $('twBar').parentElement.style.display = T.bar === false ? 'none' : '';
}
function twCycleSize(d) {   // the - / + buttons on the widget tag in "move elements" mode
  if (SECONDARY) return;
  const T = state.timer, v = Math.max(0, Math.min(4, T.size + d)); if (v === T.size) return;
  T.size = v; save(); twApplyLook(); twRenderEditor();
  if (typeof refreshChip === 'function') refreshChip('timer');
  if (typeof followChips === 'function') followChips(750);
}
function twBuildWidget() {
  const box = $('twPresets'); box.innerHTML = '';
  twQuickList().forEach(m => {
    const b = document.createElement('button'); b.type = 'button'; b.className = 'tw-btn'; b.textContent = m + ' ' + t('twMinShort');
    b.onclick = e => { e.stopPropagation(); state.timer.subMode = 'tm'; twSet(m * 60, true); };
    box.appendChild(b);
  });
  // Quick +5m button
  const b5 = document.createElement('button'); b5.type = 'button'; b5.className = 'tw-btn tw-main'; b5.textContent = '+5 ' + t('twMinShort');
  b5.onclick = e => { e.stopPropagation(); twAdd(300); };
  box.appendChild(b5);
  // Stopwatch switch button
  const bSw = document.createElement('button'); bSw.type = 'button'; bSw.className = 'tw-btn';
  bSw.textContent = (state.timer && state.timer.subMode === 'sw') ? '⏱ TM' : '⏱ SW';
  bSw.onclick = e => {
    e.stopPropagation();
    state.timer.subMode = (state.timer.subMode === 'sw') ? 'tm' : 'sw';
    twReset();
    twBuildWidget();
    twRender();
  };
  box.appendChild(bSw);

  $('twStart').onclick = twToggle; $('twReset').onclick = twReset;
  $('twPlus').onclick = () => twAdd(60); $('twMinus').onclick = () => twAdd(-60);
}

/* ---------- editor card (Edit -> LAYOUT -> WIDGETS) ---------- */
function twFillInputs(force) {
  const T = state.timer, a = document.activeElement;
  if (!force && (a === $('twInH') || a === $('twInM') || a === $('twInS'))) return;
  $('twInH').value = Math.floor(T.total / 3600); $('twInM').value = Math.floor(T.total % 3600 / 60); $('twInS').value = T.total % 60;
}
function twReadInputs() {
  const n = (id, hi) => Math.min(hi, Math.max(0, Math.floor(Number($(id).value) || 0)));
  return n('twInH', 23) * 3600 + n('twInM', 59) * 60 + n('twInS', 59);
}
function twRenderEditor() {
  const on = !state.hidden.timer, T = state.timer;
  const st = $('twStatus'); if (st) st.textContent = on ? t('twInstalled') : t('twNotInstalled');
  const bInst = $('twInstallBtn'); if (bInst) bInst.style.display = on ? 'none' : 'block';
  const bUn = $('twUninstallBtn'); if (bUn) bUn.style.display = on ? 'block' : 'none';
  if ($('twAddToggle')) {
    const sw = $('twAddToggle'); sw.classList.toggle('on', on); sw.setAttribute('aria-checked', String(on));
  }
  $('twEditBox').classList.toggle('on', on);
  const so = $('twSoundToggle'); so.classList.toggle('on', T.sound !== false); so.setAttribute('aria-checked', String(T.sound !== false));
  $('twEdStart').textContent = t(T.mode === 'run' ? 'twPauseBtn' : T.mode === 'pause' ? 'twResumeBtn' : 'twStartBtn');
  $('twSizeVal').textContent = TW_SIZE_NAMES[T.size]; $('twSizeDown').disabled = T.size <= 0; $('twSizeUp').disabled = T.size >= 4;
  [['twBarToggle', T.bar !== false], ['twRingToggle', T.ring !== false]].forEach(([id, on2]) => { const b = $(id); b.classList.toggle('on', on2); b.setAttribute('aria-checked', String(on2)); });
  if (document.activeElement !== $('twVol')) $('twVol').value = T.vol;
  $('twVolVal').textContent = T.vol + '%';
  $('twLen').querySelectorAll('button').forEach((b, i) => b.classList.toggle('active', TW_BEEPS[i] === T.beeps));
  if (document.activeElement !== $('twQuick')) $('twQuick').value = T.quick.join(', ');
  $('twEdStatus').textContent = on ? `${t('twStLeft')}: ${twFmt(twLeft())} \u00b7 ${t({idle: 'twReady', run: 'twRunning', pause: 'twPaused', done: 'twDone'}[T.mode])}` : t('twStOff');
  twFillInputs(false);
}
function twWireEditor() {
  const bInst = $('twInstallBtn'); if (bInst) bInst.onclick = () => { twShow(); toast(t('twMsgOn')); };
  const bUn = $('twUninstallBtn'); if (bUn) bUn.onclick = () => { twHide(); toast(t('twMsgOff')); };
  if ($('twAddToggle')) $('twAddToggle').onclick = () => { if (state.hidden.timer) twShow(); else twHide(); twRenderEditor(); };
  const apply = () => { const v = twReadInputs(); if (v > 0) twSet(v, false); else twFillInputs(true); };
  ['twInH', 'twInM', 'twInS'].forEach(id => $(id).addEventListener('change', apply));
  $('twEdStart').onclick = () => {
    const T = state.timer;
    if (T.mode === 'idle' || T.mode === 'done') { const v = twReadInputs(); if (v > 0 && v !== T.total) { T.total = v; T.left = v; } }
    twToggle();
  };
  $('twEdReset').onclick = () => { twReset(); twFillInputs(true); };
  $('twSoundToggle').onclick = () => { state.timer.sound = state.timer.sound === false; save(); twRenderEditor(); };
  $('twTestSound').onclick = twAlarm;
  /* 3.1: look and behaviour */
  const look = fn => () => { if (SECONDARY) return; fn(state.timer); save(); twApplyLook(); twBuildWidget(); twRender(); twRenderEditor(); if (typeof followChips === 'function') followChips(600); };
  $('twSizeDown').onclick = () => twCycleSize(-1); $('twSizeUp').onclick = () => twCycleSize(1);
  $('twBarToggle').onclick = look(T => { T.bar = T.bar === false; });
  $('twRingToggle').onclick = look(T => { T.ring = T.ring === false; });
  $('twVol').addEventListener('input', look(T => { T.vol = Math.min(100, Math.max(0, Math.round(Number($('twVol').value) || 0))); }));
  $('twVol').addEventListener('change', () => { if (state.timer.sound !== false) twBeepOnce(); });
  $('twLen').querySelectorAll('button').forEach((b, i) => b.onclick = look(T => { T.beeps = TW_BEEPS[i]; }));
  $('twQuick').addEventListener('change', look(T => { const q = twParseQuick($('twQuick').value); T.quick = q.length ? q : defaults.timer.quick.slice(); }));
  $('twLookReset').onclick = () => { if (SECONDARY) return; Object.assign(state.timer, {size: defaults.timer.size, bar: true, ring: true, vol: defaults.timer.vol, beeps: defaults.timer.beeps, quick: defaults.timer.quick.slice()}); save(); twApplyLook(); twBuildWidget(); twRender(); twRenderEditor(); if (typeof refreshChip === 'function') refreshChip('timer'); if (typeof followChips === 'function') followChips(600); toast(t('twLookResetMsg')); };
}
function twParseQuick(str) {   // "5, 10 25" -> [5, 10, 25]: whole minutes 1-1440, no repeats, at most 6
  const out = [];
  String(str).split(/[\s,;]+/).forEach(x => { const n = Math.round(Number(x)); if (n >= 1 && n <= 1440 && !out.includes(n) && out.length < 6) out.push(n); });
  return out;
}
function twBeepOnce() {   // one short beep so the volume can be judged while dragging the slider
  const ctx = twAudio(); if (!ctx) return;
  const o = ctx.createOscillator(), g = ctx.createGain(), t0 = ctx.currentTime + .02;
  o.type = 'sine'; o.frequency.value = 880; g.gain.value = (state.timer.vol / 100) * .31;
  g.gain.setValueAtTime(g.gain.value, t0); g.gain.linearRampToValueAtTime(0, t0 + .22);
  o.connect(g); g.connect(ctx.destination); o.start(t0); o.stop(t0 + .24);
}
/* 3.1: extra monitors call this when only the timer changed in the settings file (start, pause, size ...): no page reload needed */
window.twLive = function (txt) {
  try {
    const o = JSON.parse(txt), tmp = {timer: o.timer, hidden: {timer: !!(o.hidden && o.hidden.timer)}};
    sanitizeTimer(tmp);
    state.timer = tmp.timer; state.hidden.timer = tmp.hidden.timer;
    setOffsetStyle('timer'); twApplyLook(); twBuildWidget(); twRender();
    return true;
  } catch (_) { return false; }
};

/* ---------- AI chat / voice: "timer for 10 minutes", "pause the timer", "remove the timer" ---------- */
function twDuration(low) {
  const U = '(годин[\\u0400-\\u04ff]*|год(?![\\u0400-\\u04ff])|hours?|hrs?|h(?![a-z])|хвилин[\\u0400-\\u04ff]*|хвил[\\u0400-\\u04ff]*|хв(?![\\u0400-\\u04ff])|minutes?|mins?|m(?![a-z])|секунд[\\u0400-\\u04ff]*|сек(?![\\u0400-\\u04ff])|seconds?|secs?|s(?![a-z]))';
  const re = new RegExp('(\\d+(?:[.,]\\d+)?)\\s*' + U, 'g');
  let sec = 0, m, found = false;
  while ((m = re.exec(low))) {
    const n = Number(m[1].replace(',', '.')), u = m[2];
    if (/^(год|hour|hr|h)/.test(u)) sec += n * 3600;
    else if (/^(сек|sec|s)/.test(u)) sec += n;
    else sec += n * 60;
    found = true;
  }
  if (found) return Math.round(sec);
  if (/(півгодини|пів години|half an hour|half hour)/.test(low)) return 1800;
  if (/(^|\s)(годину|hour)(\s|$)/.test(low)) return 3600;
  if (/(^|\s)(хвилину|minute)(\s|$)/.test(low)) return 60;
  return 0;
}
function twIntent(text) {
  const low = String(text).toLowerCase();
  if (!/(таймер|timer|відлік|відлічуй|countdown)/.test(low)) return null;
  if (low.split(/\s+/).filter(Boolean).length > 16) return null;
  if (/(^|\s)(як|how|чому|why|що таке|what is)(\s|$)/.test(low)) return null;
  const A = a => ({reply: '', actions: [a]});
  if (/(прибери|прибрати|сховай|сховати|видали|видалити|remove|hide|delete)/.test(low)) return A({type: 'timer_widget', on: false});
  const dur = twDuration(low);
  if (dur > 0 && dur <= TM_MAX) return A({type: 'timer_set', seconds: dur, start: true});
  if (/(пауза|на паузу|поставь на паузу|зупини|зупинити|стоп|pause|stop)/.test(low)) return A({type: 'timer_pause'});
  if (/(скинь|скинути|обнули|обнулити|скасуй|вимкни|вимкнути|reset|cancel|clear)/.test(low)) return A({type: 'timer_reset'});
  if (/(продовж|запусти|запустити|старт|почни|почати|resume|continue|start|begin)/.test(low)) return A({type: 'timer_start'});
  if (/(додай|додати|покажи|показати|увімкни|ввімкни|включи|створи|постав|поставити|зроби|add|show|enable|create|make|set)/.test(low)) return A({type: 'timer_widget', on: true});
  return null;
}
if (typeof localIntent === 'function' && typeof SIDE === 'object') {
  const twOrigIntent = localIntent;
  localIntent = function (text, strict) { return twIntent(text) || twOrigIntent(text, strict); };   // eslint-disable-line no-global-assign
  SIDE.timer_set = a => {
    let sec = Number(a.seconds);
    if (!Number.isFinite(sec) && Number.isFinite(Number(a.minutes))) sec = Number(a.minutes) * 60;
    if (!Number.isFinite(sec) || sec < 1 || sec > TM_MAX) return null;
    sec = Math.round(sec); const go = a.start !== false;
    twShow(); twSet(sec, go);
    return `${t('twMsgTimer')}: ${twFmt(sec)}${go ? ' \u25B6' : ''}`;
  };
  SIDE.timer_start = () => { twShow(); twStart(); return t('twMsgStart'); };
  SIDE.timer_pause = () => { twPause(); return t('twMsgPause'); };
  SIDE.timer_reset = () => { twReset(); return t('twMsgReset'); };
  SIDE.timer_widget = a => { if (typeof a.on !== 'boolean') return null; if (a.on) twShow(); else twHide(); return t(a.on ? 'twMsgOn' : 'twMsgOff'); };
}

/* ---------- start ---------- */
(function twInit() {
  twBuildWidget(); twWireEditor();
  const T = state.timer;
  // a timer that ended long ago (the PC was off) is shown as finished, without a late alarm
  if (T.mode === 'run' && Date.now() > T.endAt + 60000) { T.mode = 'done'; T.left = 0; if (TW_PRIMARY) save(); }
  new MutationObserver(() => { if ($('editorOverlay').classList.contains('open')) { twRenderEditor(); twFillInputs(true); } }).observe($('editorOverlay'), {attributes: true, attributeFilter: ['class']});
  document.querySelectorAll('.editor-tab').forEach(b => b.addEventListener('click', () => setTimeout(twRenderEditor, 0)));
  setOffsetStyle('timer'); twApplyLook();
  const twOrigTranslate = applyTranslations;   // language switch: rebuild the labels of the widget too
  applyTranslations = function () { twOrigTranslate(); twApplyLook(); twBuildWidget(); twRender(); twRenderEditor(); };   // eslint-disable-line no-global-assign
  applyTranslations();      // the texts of this file were added after the first translation pass
  twFillInputs(true);
  setInterval(twTick, 250);
})();
