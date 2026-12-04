'use strict';
/* Yamato Desktop YD 3.1 - TIMER WIDGET.
   Loaded after script.js, ai.js and extras.js (uses their globals: state, save, SIDE, localIntent, i18n ...).
   - The widget is hidden until the user adds it (Edit -> LAYOUT -> WIDGETS, or "add a timer" in the AI chat).
   - A running timer saves only the moment it ends (state.timer.endAt), so every monitor counts down by itself and nothing is written each second.
   - Only the primary monitor changes the state and plays the alarm; extra monitors just mirror it. */

const TW_PRIMARY = !MIRROR;

Object.assign(i18n.EN, {elTimer: 'Timer', twMsgTimer: 'Timer', twMsgStart: 'Timer started', twMsgPause: 'Timer paused', twMsgReset: 'Timer reset', twMsgOn: 'Timer is on the desktop', twMsgOff: 'Timer removed'});
Object.assign(i18n.UA, {elTimer: 'Таймер', twMsgTimer: 'Таймер', twMsgStart: 'Таймер запущено', twMsgPause: 'Таймер на паузі', twMsgReset: 'Таймер скинуто', twMsgOn: 'Таймер на столі', twMsgOff: 'Таймер прибрано'});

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
function twCommit() { save(); twRender(); if (typeof W2S !== 'undefined') W2S.forEach(f => { try { f(); } catch (_) {} }); }
function twShow() { if (SECONDARY) return; if (state.hidden.timer) { state.hidden.timer = false; setOffsetStyle('timer'); twCommit(); } }
function twHide() {   // removing the widget also stops the timer, so nothing keeps ringing for an invisible widget
  if (SECONDARY) return;
  const T = state.timer; T.mode = 'idle'; T.left = T.total; T.endAt = 0; T.swStart = 0;
  state.hidden.timer = true; setOffsetStyle('timer'); twAlarmStop(); twCommit();
}
function twSet(sec, startNow) {
  if (SECONDARY) return false;
  const T = state.timer; sec = twClamp(sec); twAlarmStop();
  T.total = sec; T.left = sec; T.endAt = 0; T.mode = 'idle'; T.pm.n = 0; T.pm.f = sec;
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
    else { if (!(T.pm.n % 2)) T.pm.f = T.total; T.left = T.total; T.endAt = Date.now() + T.total * 1000; }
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
  if (T.pm.on && T.pm.n && T.subMode !== 'sw') T.total = T.pm.f; T.pm.n = 0;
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
    if (TW_PRIMARY) { if (T.sound !== false) twAlarm(); twPomo(); save(); }
  }
  if (!state.hidden.timer) {
    if ((document.hidden || document.documentElement.classList.contains('yd-paused'))) return;   // part 25: covered picture = no redraw
    const sig = T.mode + '|' + T.subMode + '|' + twFmt(twLeft()) + '|' + (T.mode === 'done' && Date.now() < T.endAt + 30000 ? 1 : 0) + '|' + (T.ring !== false ? 1 : 0);
    if (sig === twTickSig) return;   // part 25: nothing changed = no DOM writes (was 4 times a second)
    twTickSig = sig; twRender();
  }
}

/* the widget and its settings card: wd6.js */
function twRender() { if (window.ydW6) ydW6.draw('timer'); }
function twParseQuick(str) {   // "5, 10 25" -> [5, 10, 25]: whole minutes 1-1440, no repeats, at most 6
  const out = [];
  String(str).split(/[\s,;]+/).forEach(x => { const n = Math.round(Number(x)); if (n >= 1 && n <= 1440 && !out.includes(n) && out.length < 6) out.push(n); });
  return out;
}
/* Pomodoro: focus, break, focus ... The length of the focus is the time the user set, the break is a fifth of it, every fourth break is three times longer.
   state.timer.pm = {on, n: step 0-7 (odd = break), f: focus in seconds} */
function twPomo() {
  const T = state.timer, P = T.pm; if (!P.on || T.subMode === 'sw' || Date.now() > T.endAt + 60000) return false;   // the computer slept: it does not go on by itself
  P.n = (P.n + 1) % 8; T.total = T.left = P.n % 2 ? Math.max(60, Math.round(P.f / 5) * (P.n === 7 ? 3 : 1)) : P.f;
  T.mode = 'run'; T.endAt = Date.now() + T.total * 1000; return true;
}
/* 3.1: extra monitors call this when only the timer changed in the settings file (start, pause, size ...): no page reload needed */
window.twLive = function (txt) {
  try {
    const o = JSON.parse(txt), tmp = {timer: o.timer, hidden: {timer: !!(o.hidden && o.hidden.timer)}};
    sanitizeTimer(tmp);
    state.timer = tmp.timer; state.hidden.timer = tmp.hidden.timer;
    setOffsetStyle('timer'); twRender();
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
  const T = state.timer;
  // a timer that ended long ago (the PC was off) is shown as finished, without a late alarm
  if (T.subMode !== 'sw' && T.mode === 'run' && Date.now() > T.endAt + 60000) { T.mode = 'done'; T.left = 0; if (TW_PRIMARY) save(); }
  setOffsetStyle('timer');
  const twOrigTranslate = applyTranslations;   // language switch: rebuild the labels of the widget too
  applyTranslations = function () { twOrigTranslate(); twRender(); };   // eslint-disable-line no-global-assign
  applyTranslations();      // the texts of this file were added after the first translation pass
  setInterval(twTick, 250);
})();
