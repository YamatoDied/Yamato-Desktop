'use strict';
/* Yamato Desktop YD 3.43 - SPINNER WIDGET (fidget spinner: 2-12 legs, 9 upgrades, 5 gadgets, 18 skins with bonuses, prestige).
   Loaded after script.js, ai.js, extras.js, timer.js, daily.js and spinner-shared.js (uses their globals: state, save, SIDE, localIntent, i18n ...).
   - The widget is hidden until the user adds it (Edit -> LAYOUT -> BAR SPINNER, or "add spinner" in the AI chat).
   - Click (or hold) the round centre: the bar spins faster and faster. Let go: it coasts and slowly stops.
   - 3.3: every full turn gives 1 coin. Coins buy two upgrades (levels 0-10): MAX SPEED (+150 RPM per level) and COASTING (the bar loses speed slower).
     Five spinner types: 2, 3, 4, 5 and 6 legs (Edit -> LAYOUT -> SPINNER). Size, record, coins, upgrades and type are saved.
   - 3.31: upgrades, spinner type, size and the record reset moved OUT of Edit into a popup window on the widget itself (opened by the UPGRADES button, a gear in 3.31).
     Edit -> LAYOUT -> SPINNER keeps only the on/off switch. The popup works wherever the widget is clickable (AI chat open / Lively / Wallpaper Engine).
   - 3.33: big UPGRADES button under the spinner (was a small gear in the header; it glows when you can afford something). Four upgrades with NO level limit:
     MAX SPEED, COASTING TIME, PUSH POWER (a click / hold pushes harder) and COINS PER TURN. Buy x1 / x10 / MAX at once. Prices grow steadily, big numbers are shortened (12.3M).
   - 3.34: TURN COUNTER (every full turn is counted forever, shown shortened: 1.23K, 45.6M, 2.5B, 7T ...) and the spinner can be opened as its OWN WINDOW
     (spinner-window.html, a small always-on-top browser window), so you can watch YouTube and spin at the same time. While that window is open the copy on the wallpaper
     is hidden; the window and this page share the same coins / turns / upgrades through the host (/__spwin), see "the spinner in its own window" below.
   - 3.35: NINE UPGRADES (new: MOTOR, COIN BONUS, LUCKY TURN, RESONANCE, DISCOUNT), SIX SKINS bought with coins (1 000 / 5 000 / 10 000 / 50 000 / 100 000) and a new popup with stats and
     tabs UPGRADES / SKINS / SETTINGS. The constants, formulas, prices and the whole popup moved into spinner-shared.js, which the own window (spinner-window.js) uses too.
   - 3.36: PRESTIGE (new tab in the popup). From 100 000 turns everything can be reset (coins, turns, record, upgrades, skins) for permanent bonuses to everything and ONE MORE LEG
     (the spinner switches to the new leg at once). Free choice of the spinner type is gone: the settings only offer the legs you have unlocked (so you can go back to fewer).
     The rules are in spinner-shared.js (spDoPrestige); this file only resets the animation and saves.
   - 3.37: harder spinning (lower top speed, weaker click and hold), GADGETS (autoclicker, its power, double click, coin generator, turbo charge; new popup tab), every skin gives its own
     bonuses (10 skins), the prestige / skin bonuses are written under the numbers of every upgrade, COINS and TURNS PER SECOND on the widget and in the popup, and a big IN A WINDOW button
     right on the widget (and in the popup header). A 4 times a second timer (spTick) runs the gadgets, the speed numbers and saves the coins now and then, because gadgets earn without spinning.
   - (older note) Only the size and the record (RPM) were saved in 3.02. The spinning itself lives only on the screen where you clicked,
     and the animation loop runs only while the bar is moving (nothing is drawn when it stands still).
   - Extra monitors show the bar, but it is only clickable on the primary monitor. */

const SP_PRIMARY = !SECONDARY;
const SP_SIZES = [.72, .86, 1, 1.28, 1.65], SP_SIZE_NAMES = ['XS', 'S', 'M', 'L', 'XL'];
const spLangNow = () => state.uiLang === 'EN' ? 'EN' : 'UA';   // spinner-shared.js asks which language the popup should use

Object.assign(i18n.EN, {
  elSpinner: 'Bar spinner', spTitleW: '// SPINNER',
  spTitle: 'SPINNER', spText: 'A game on the desktop: a fidget spinner. Click the round centre (or hold it) and it spins faster and faster. Spin to earn coins, upgrade it and buy skins.',
  spAddLabel: 'Spinner widget', spAddSub: 'Install or remove the spinner widget on the desktop',
  spInstallBtn: 'INSTALL SPINNER', spUninstallBtn: 'UNINSTALL SPINNER',
  spInstalled: 'INSTALLED', spNotInstalled: 'NOT INSTALLED',
  spHint: 'The wallpaper sits behind the desktop icons, so it cannot be clicked there. Play while the AI chat is open (Ctrl+Alt+A): the widget becomes clickable. In Lively / Wallpaper Engine you can click it directly.',
  spTipIdle: 'CLICK THE CENTER', spTipSpin: 'FASTER!', spTipMax: 'MAX SPEED!', spTipCrit: 'LUCKY TURN x5!',
  spMsgOn: 'Bar spinner installed', spMsgOff: 'Bar spinner uninstalled',
  spCoins: '{n} COINS', spTurns: 'TURNS {n}', spMsgType: 'Spinner type: {n} legs',
  spCogLabel: 'UPGRADES', spCogTip: 'Upgrades, gadgets, skins, prestige and settings',
  spEditNote: 'Upgrades, gadgets, skins, prestige, spinner legs, size and record are in a popup: press the big UPGRADES button under the spinner.',
  spWinOpen: 'OPEN IN A WINDOW', spWinClose: 'CLOSE THE WINDOW (back to wallpaper)', spWinShort: 'IN A WINDOW', spWinTip: 'Open the spinner in its own window (stays on top of other windows)',
  spWinHint: 'The spinner opens as a normal small window that stays on top of other windows, so you can watch YouTube and spin at the same time. While it is open the copy on the wallpaper is hidden; coins, turns, upgrades and skins are shared. Also in the tray menu.',
  spMsgWinOpen: 'Spinner window opened', spMsgWinClosed: 'Spinner window closed', spMsgWinFail: 'Could not open the spinner window'
});
Object.assign(i18n.UA, {
  elSpinner: 'Спінер-планка', spTitleW: '// СПІНЕР',
  spTitle: 'СПІНЕР', spText: 'Гра на робочому столі: спінер. Клікай по круглому центру (або тримай його) — він крутиться дедалі сильніше. Крути, заробляй монети, прокачуй його й купуй скіни.',
  spAddLabel: 'Віджет «Спінер»', spAddSub: 'Встановити або деінсталювати віджет спінера на робочому столі',
  spInstallBtn: 'ВСТАНОВИТИ СПІНЕР', spUninstallBtn: 'ДЕІНСТАЛЮВАТИ СПІНЕР',
  spInstalled: 'ВСТАНОВЛЕНО', spNotInstalled: 'НЕ ВСТАНОВЛЕНО',
  spHint: 'Шпалера лежить за іконками робочого столу, тому клікати по ній там не можна. Грай, поки відкритий ШІ-чат (Ctrl+Alt+A): тоді віджет клікабельний. У Lively / Wallpaper Engine клікати можна прямо на ньому.',
  spTipIdle: 'КЛІК ПО ЦЕНТРУ', spTipSpin: 'ШВИДШЕ!', spTipMax: 'МАКС. ШВИДКІСТЬ!', spTipCrit: 'ВДАЛИЙ ОБЕРТ ×5!',
  spMsgOn: 'Спінер встановлено', spMsgOff: 'Спінер деінстальовано',
  spCoins: '{n} МОНЕТ', spTurns: 'ОБЕРТІВ {n}', spMsgType: 'Вид спінера: ніжок {n}',
  spCogLabel: 'ПРОКАЧКА', spCogTip: 'Прокачка, гаджети, скіни, престиж і налаштування',
  spEditNote: 'Прокачка, гаджети, скіни, престиж, ніжки, розмір і рекорд спінера у вікні: натисни велику кнопку «ПРОКАЧКА» під спінером.',
  spWinOpen: 'ВІДКРИТИ У ВІКНІ', spWinClose: 'ЗАКРИТИ ВІКНО (повернути на шпалери)', spWinShort: 'ВІДКРИТИ У ВІКНІ', spWinTip: 'Відкрити спінер в окремому вікні (поверх інших вікон)',
  spWinHint: 'Спінер відкривається як звичайне маленьке вікно поверх інших вікон, тож можна дивитись YouTube і крутити спінер одночасно. Поки вікно відкрите, копія на шпалерах прихована; монети, оберти, прокачка й скіни спільні. Також є в меню біля годинника (трей).',
  spMsgWinOpen: 'Вікно спінера відкрито', spMsgWinClosed: 'Вікно спінера закрито', spMsgWinFail: 'Не вдалося відкрити вікно спінера'
});

/* ---------- physics (the formulas live in spinner-shared.js) ---------- */
let spAng = 0, spW = 0;          // angle (deg) and angular speed (deg/s)
let spRaf = 0, spLast = 0, spHeld = false, spHeldAt = 0, spPointer = null;
let spSession = 0, spRev = 0, spSavedCoins = -1, spCoinsShown = -1;   // spRev = degrees turned since the last full turn; spSession = fastest speed of the current spin (the record is saved when the bar stops)
let spTurnsShown = -1, spWinOn = false, spPresAnn = null;   // 3.34: spWinOn = the spinner lives in its own window right now (the wallpaper copy is hidden and does not spin)
let spMotorUntil = 0, spCritUntil = 0;    // 3.35: MOTOR keeps charging until this moment; the LUCKY TURN message is shown until this moment
const spRpm = () => Math.round(spW / 6);

function spKick() {
  if (state.hidden.spinner || spWinOn) return;
  const P = state.spinner;
  spW = spManualClick(P, spW);   // 3.37: the DOUBLE CLICK gadget may push twice
  { const V = spSgP(P); if (V.upMotor) spMotorUntil = performance.now() + spMotorMs(V.upMotor, V); }   // 3.35 (3.90: the singularity has its own motor level): the motor keeps charging for a while after the click
  const h = $('spHub'); if (h) { h.classList.add('kick'); setTimeout(() => h.classList.remove('kick'), 110); }
  spStart();
}
function spStart() { if (!spRaf) { spLast = performance.now(); spRaf = requestAnimationFrame(spFrame); } }
/* 3.78: the SLEEP of the MEGA optimization (mega.js) only pauses the PICTURE. The game itself keeps being calculated: spSim() is one whole game step (speed, resonance, turns, coins)
   without any drawing. While the wallpaper is awake it runs inside spFrame (every animation frame); while it sleeps the animation loop is OFF (nothing is drawn, no frames are
   requested = the cheapest possible) and spTick (4 times a second) calls spSleepRun(), which makes the same steps from the clock, in fixed steps of 0.05 s. */
const spAsleep = () => { try { return !!(window.YD_PAUSED && window.YD_PAUSED()); } catch (e) { return false; } };
function spSim(now, dt, withGadgets) {
  const P = state.spinner;
  if (SP_PRIMARY && withGadgets) spGadgetStep(now, true);   // 3.37: gadgets (autoclicker, turbo charge, coin generator) are also run inside the animation loop (asleep: spTick runs them)
  const motor = now < spMotorUntil;
  spW = spAdvance(P, spW, dt, (spHeld && !(P.chA && typeof spChNoHold === 'function' && spChNoHold(P)) && now - spHeldAt > SP_HOLD_DELAY) || motor);   // 3.97: ZEN = no hand hold
  if (SP_PRIMARY) spResStep(P, spW, dt);   // 3.62: RESONANCE (the timer of holding the top speed; rules in spinner-shared.js)
  spAng = (spAng + spVisW(spW) * dt) % 360;   // 3.57: the drawn speed is slower than the real one (spVisW)
  if (SP_PRIMARY && spW > 0) {   // 1 full turn = coins (3.35: x lucky turn, x bonus, x resonance) and one more turn on the counter
    spRev += spW * dt; spRateAdd(now, 0, spW * dt / 360);   // 3.37: the turned part of a turn goes to the turns-per-second number
    if (spRev >= 360) {
      const n = Math.floor(spRev / 360); spRev -= n * 360;
      const e = spEarn(P, n, spW);
      spCredit(P, now, e.gain);   // 3.90: coins (normal game) or stardust, 100 times less (singularity)
      { const nt = spPxTurns(P, n); if (!spSg(P)) { P.turns = Math.min(SP_TURN_CAP, (P.turns || 0) + nt); P.tot = Math.min(SP_TURN_CAP, (P.tot || 0) + nt); } else P.sgT = Math.min(SP_TURN_CAP, (P.sgT || 0) + nt);   /* 3.88: the turns of the normal game do not grow in the singularity */ }   // 3.41: tot = turns of all time
      if (e.crits && withGadgets) spCrit(now);   // (asleep: nobody sees the flash)
    }
  }
  if (spW > spSession) spSession = spW;
  return motor;
}
function spFrame(now) {
  spRaf = 0;
  if (spAsleep()) { spSleepLast = performance.now(); return; }   // 3.78: asleep = no animation loop at all; spSleepRun (in spTick) keeps the game going and the visibilitychange below restarts the loop
  if (now - spLast < (spAfkOn(state.spinner) ? SP_AFK_FRAME_MS : 15)) { spRaf = requestAnimationFrame(spFrame); return; }   // 3.71: at most ~60 frames a second
  const dt = Math.min(0.05, Math.max(0.001, (now - spLast) / 1000)); spLast = now;
  const motor = spSim(now, dt, true);
  spDraw();
  if (spW > 0 || spHeld || motor) spRaf = requestAnimationFrame(spFrame);
  else spStopped();
}
let spSleepLast = 0;
function spSleepRun(now) {   // 3.78: called from spTick; true = the wallpaper sleeps (the caller then skips everything that only draws)
  if (!spAsleep()) { spSleepLast = 0; return false; }
  const P = state.spinner;
  if (!spSleepLast) spSleepLast = now;
  let el = Math.min(now - spSleepLast, 60000) / 1000; spSleepLast = now;   // after a very long gap (the computer slept) at most one minute is replayed
  const live = spW > 0 || spHeld || now < spMotorUntil || spAfkOn(P);
  if (!live) return true;
  let steps = 0, motor = false;
  while (el > 0.0005 && steps < 1300) { const dt = Math.min(0.05, el); el -= dt; motor = spSim(now, dt, false); steps++; }
  if (!(spW > 0 || spHeld || motor || spAfkOn(P))) spStopped();   // it came to a stop while asleep: resonance off, coins saved
  return true;
}
document.addEventListener('visibilitychange', () => {   // 3.78: the wallpaper woke up: show the numbers and start the animation loop again if something is still turning
  if (spAsleep()) return;
  spSleepLast = 0; spCoinsShown = -1; spTurnsShown = -1;
  if (SP_PRIMARY && !state.hidden.spinner && !spWinOn && (spW > 0 || spHeld || spAfkOn(state.spinner))) spStart();
  spDraw();
});
function spCrit(now) {   // a lucky turn: the ring flashes and the hint line says so for a moment
  spCritUntil = now + 800;
  const w = $('spinnerWidget'); if (!w) return;
  w.classList.add('crit'); setTimeout(() => w.classList.remove('crit'), 380);
}
function spStopped() {   // the bar stood still: save the new coins (once, not on every frame). 3.38: the record is gone
  spSession = 0; spResReset(); spResDraw(state.spinner); spSparkClear();   // 3.62: a stopped spinner has no resonance
  if (!SP_PRIMARY) return;
  if (state.spinner.coins !== spSavedCoins) { spSavedCoins = state.spinner.coins; save(); spRenderEditor(); }
}

/* ---------- drawing ---------- */
function spDraw() {
  const rod = $('spRod'); if (!rod) return;
  if (document.hidden) return;   // 3.77: the wallpaper sleeps (covered by another window)
  const P = state.spinner, w = $('spinnerWidget'), g = Math.min(1, spW / spMaxW(P)), now = performance.now();
  if (!!P.mouse !== spLastMouse) { spLastMouse = !!P.mouse; document.body.classList.toggle('sp-mouse', spLastMouse); }
  spVisDraw(w, rod, spAng, spW, spMaxW(P), $('spRpm'), $('spMeter'), $('spTip'), spTipText(g), now);   // 3.71: one cheap update (spinner-shared.js)
  spAfkChipDraw(P, w);   // 3.73: the AUTO chip on the spinner (cheap: only touches the page when the state changes)
  spResDraw(P);   // 3.62: the resonance bar under the meter
  spSparkFrame(P, spW, spAng);   // 3.63: sparks while the resonance is on
  if (P.coins !== spCoinsShown || spTurnsOf(P) !== spTurnsShown || (P.sd || 0) !== spDustShown) spRenderCoins();
}
let spLastMouse = null, spDustShown = -1;
function spTipText(g) { if (spAfkOn(state.spinner)) return spx('afkTip'); return t(performance.now() < spCritUntil ? 'spTipCrit' : g >= .98 ? 'spTipMax' : spW > 0 ? 'spTipSpin' : 'spTipIdle'); }
let spPopTimer = 0;
function spRenderCoins() {
  spCoinsShown = state.spinner.coins;
  spDustShown = state.spinner.sd || 0;
  const e = $('spCoins'); if (e) e.textContent = spSg(state.spinner) ? spx('sdBal', {n: spFmt(spDustShown)}) : t('spCoins').replace('{n}', spFmt(spCoinsShown));   // 3.87: stardust instead of coins inside the singularity
  spTurnsShown = spTurnsOf(state.spinner);   // 3.93: the singularity shows ITS OWN turns
  const te = $('spTurns'); if (te) te.textContent = t('spTurns').replace('{n}', spAbbr(spTurnsShown));
  const rdy = spCanPrestige(state.spinner);   // 3.36: one short message when the prestige becomes available (not at start-up, not on extra monitors)
  if (rdy && spPresAnn === false && SP_PRIMARY && !state.hidden.spinner && !spWinOn) toast(spx('presAvail'));
  spPresAnn = rdy;
  spRenderRates(performance.now());
  const cg = $('spCog'); if (cg) cg.classList.toggle('can', spSg(state.spinner) ? (spCanSd(state.spinner, 'sg') || spCanSd(state.spinner, 'pu') || spCanSd(state.spinner, 'hz')) : (spCanBuy(state.spinner) || spCanGad(state.spinner) || spCanSkin(state.spinner) || spCanHy(state.spinner) || spCanPx(state.spinner) || rdy));   // the big button glows when something can be bought (or the prestige is ready)
  if (spPopOpen && !spPopTimer) spPopTimer = setTimeout(() => { spPopTimer = 0; spRenderPopup(); }, 150);   // the open popup follows the coins (a few times per second is enough)
}
function spRenderRates(now) {   // 3.37: "12 COINS/S - 8.2 TURNS/S" under the spinner
  const e = $('spRates'); if (!e) return;
  const r = spRates(now), s = spSg(state.spinner) ? spx('rates_sg', {d: spRateFmt(r.c), t: spRateFmt(r.n)}) : spx('rates', {c: spRateFmt(r.c), t: spRateFmt(r.n)});
  if (e.textContent !== s) e.textContent = s;
}
/* 3.37: gadgets: what happened since the last call is applied here (the autoclicker clicks WITHOUT starting the motor; the turbo charge works like the motor) */
function spGadgetStep(now, inFrame) {
  const P = state.spinner;
  if (!spHasGad(P)) { spGadgetsReset(); return; }
  const r = spGadgets(P, now); let go = false;
  if (r.coins) spCredit(P, now, r.coins);
  if (r.pulse) spPulseFx($('spinnerWidget'), $('spStage'), r.pulse);   // 3.73 PULSE
  if (r.turns) { const nt = spPxTurns(P, r.turns); if (!spSg(P)) { P.turns = Math.min(SP_TURN_CAP, (P.turns || 0) + nt); P.tot = Math.min(SP_TURN_CAP, (P.tot || 0) + nt); } else P.sgT = Math.min(SP_TURN_CAP, (P.sgT || 0) + nt);   /* 3.88: the turns of the normal game do not grow in the singularity */ spRateAdd(now, 0, r.turns); }   // 3.68: turns of the MINIS
  for (let i = 0; i < r.clicks; i++) { spW = spAutoClick(P, spW); go = true; }
  if (r.zap) { spW = spMaxW(P); go = true; }   // 3.65 THUNDERBOLT
  if (r.turbo) { spMotorUntil = Math.max(spMotorUntil, now + spTurboMs(spSgP(P).gTurbo, spSgP(P))); go = true; }
  if (go) { const h = $('spHub'); if (h) { h.classList.add('kick'); setTimeout(() => h.classList.remove('kick'), 90); } if (!inFrame) spStart(); }
}
let spLastSave = 0;
function spTick() {   // 3.68: the minis are drawn first (also on a second monitor)
  spMiniDraw(state.spinner);
  // four times a second: gadgets, speed numbers, coins of the generator on screen, and the coins are saved every few seconds even if the bar never stops
  if (!SP_PRIMARY) return;
  if (state.hidden.spinner || spWinOn) { spGadgetsReset(); return; }
  const now = performance.now(), P = state.spinner;
  const asleep = spSleepRun(now);   // 3.78: asleep (covered by a full screen window) = the game goes on, only the drawing is skipped
  if (!asleep && (spAfkOn(P) || spW > 0) && !spRaf) spStart();   // 3.72: the AUTO-SPIN keeps the spinner turning (also right after the start of the program; 3.78: also a spin that was left running by the sleep)
  spGadgetStep(now, false); spAbuRun(now);
  { const got = spAchScan(P, spW); if (got.length) { spCoinsShown = -1; save(); got.forEach(i => toast(spAchMsg(i))); } }   // 3.79: ACHIEVEMENTS (a message only when awake is not needed: the bit is already saved)
  if (spSdTick(P)) { save(); toast(spx('sdOpen')); }
  if (!asleep) { if (P.coins !== spCoinsShown || (P.sd || 0) !== spDustShown) spRenderCoins(); else spRenderRates(now); if (spPopOpen) spRenderPopup(); }
  if (now - spLastSave > 5000) { spLastSave = now; if (P.coins !== spSavedCoins) { spSavedCoins = P.coins; save(); } }
}
(window.ydEvery || ((ms, f) => setInterval(f, ms)))(250, spTick);   // 3.82: from the ticker the browser cannot throttle: covered by a game, a plain timer fires once a minute and the gadgets / minis lose almost all of their time (spGadgets counts at most 5 s per call)
let spBuilt = -1;
function spArms(n) {   // n legs, evenly spread around the centre; every leg is a bar with a ball at its end
  let h = '';
  for (let i = 0; i < n; i++) h += '<b class="sp-arm" style="transform:rotate(' + (360 / n * i).toFixed(2) + 'deg)"><i></i></b>';
  return h;
}
function spBuild() {   // (re)build the legs of the spinner and of its motion-blur copies when the type changes
  const w = $('spinnerWidget'); if (!w) return;
  const ty = spTypeNow(state.spinner);
  if (spBuilt === ty) return; spBuilt = ty;
  const html = spArms(3);   // Release 1.1: the spinner always has 3 legs
  w.querySelectorAll('.sp-rod').forEach(el => { el.innerHTML = html; });
  w.style.setProperty('--th', SP_THICK[ty] || 11);
}
function spApplyLook() {
  const w = $('spinnerWidget'); if (!w) return;
  w.style.setProperty('--sps', SP_SIZES[spSizeOf(state.spinner)] ?? 1);
  spApplyTheme(state.spinner, [w, $('spPopup')]);   // 3.74: the spinner theme (0 = like the wallpaper)
  { document.body.classList.toggle('sg-mode', spSg(state.spinner)); const sk0 = spSkinNow(state.spinner); w.dataset.skin = String(sk0); spSkinVars(w, sk0); }   // 3.87: no skin inside the singularity   // 3.35: the skin is drawn by style.css ([data-skin="N"])
  spBuild(); spRenderCoins(); spMiniDraw(state.spinner);
  const cg = $('spCog'); if (cg) { cg.title = t('spCogTip'); cg.setAttribute('aria-label', t('spCogTip')); }
  const cl = $('spCogLabel'); if (cl) cl.textContent = t('spCogLabel');
  const wl = $('spWinBtnL'); if (wl) wl.textContent = t('spWinShort');   // 3.37: the big IN A WINDOW button on the widget
  const wb = $('spWinBtn'); if (wb) { wb.title = t('spWinTip'); wb.setAttribute('aria-label', t('spWinTip')); }
  spRenderPopup();
  if (spPopOpen) setTimeout(spPlacePopup, 60);
}

/* ---------- input: the round centre ---------- */
function spWire() {
  const hub = $('spHub');
  hub.addEventListener('pointerdown', e => {
    if (SECONDARY || spWinOn || e.button > 0) return;
    e.preventDefault(); e.stopPropagation();
    try { hub.setPointerCapture(e.pointerId); spPointer = e.pointerId; } catch (_) {}
    spHeld = true; spHeldAt = performance.now();
    spKick();
  });
  const release = e => { if (spPointer !== null && e && e.pointerId !== undefined && e.pointerId !== spPointer) return; spHeld = false; spPointer = null; };
  ['pointerup', 'pointercancel', 'lostpointercapture'].forEach(ev => hub.addEventListener(ev, release));
  window.addEventListener('blur', () => { spHeld = false; spPointer = null; });
  hub.addEventListener('keydown', e => { if (e.key === 'Enter' || e.key === ' ') { e.preventDefault(); spKick(); } });
  hub.addEventListener('click', e => e.stopPropagation());
  $('spinnerWidget').addEventListener('contextmenu', e => e.preventDefault());
  spMouseWire($('spStage'), {   // 3.55: spin by dragging the mouse in circles
    on: () => !!state.spinner.mouse, ok: () => !SECONDARY && !spWinOn && !state.hidden.spinner && !document.querySelector('.move-mode'),
    center: () => { const r = $('spHub').getBoundingClientRect(); return {x: r.left + r.width / 2, y: r.top + r.height / 2}; },
    add: d => { spW = spMouseGain(state.spinner, spW, d); spStart(); },
    end: () => { const V = spSgP(state.spinner); if (V.upMotor) spMotorUntil = performance.now() + spMotorMs(V.upMotor, V); spStart(); }
  });
}

/* ---------- state changes (primary monitor only) ---------- */
function spShow() { if (SECONDARY) return; if (state.hidden.spinner) { state.hidden.spinner = false; setOffsetStyle('spinner'); save(); spDraw(); spRenderEditor(); } }
function spHide() { if (SECONDARY) return; spClosePopup(); state.hidden.spinner = true; spHeld = false; spW = 0; setOffsetStyle('spinner'); save(); spDraw(); spRenderEditor(); }
function spSetTheme(i) {   // 3.74: the THEME of the spinner (widget, panel, window); lives in the number size
  if (SECONDARY) return;
  const P = state.spinner; spSizeSet(P, {th: Math.max(0, Math.min(SP_THEMES.length - 1, i))}); save(); spApplyLook(); spRenderPopup();
}
function spSetMenu(i) {   // 3.75: the STYLE of the menu (panel); lives in the number size
  if (SECONDARY) return;
  spSizeSet(state.spinner, {mn: Math.max(0, Math.min(3, i))}); save(); spRenderPopup();
}
function spAbuToggle(bit) {   // 3.75: AUTO BEST UPGRADE on / off for the desktop widget (bit 0) or the spinner window (bit 1)
  if (SECONDARY) return;
  const P = state.spinner; if (!spAbuUnlocked(P)) { toast(spx('abuLocked', {n: SP_ABU_PRES, v: P.pres || 0})); return; }
  spSizeSet(P, {ab: spAbuOf(P) ^ (1 << bit)}); save(); spRenderPopup(); spDraw();
  toast(spx('abuChipN') + ': ' + spx(spAbuOn(P, bit) ? 'abuOn' : 'abuOff') + ' (' + spx(bit ? 'abuWin' : 'abuDesk') + ')');
}
function spAbuRun(now) {   // 3.75: called four times a second by spTick; the rules are in spAbuStep (spinner-shared.js)
  const P = state.spinner; if (!spAbuOn(P, 0)) return;
  const got = spAbuStep(P, now); if (!got) return;
  spSavedCoins = P.coins; save(); spRenderCoins(); spRenderEditor(); spDraw(); got.forEach(spPopFlash);
}
function spCycleSize(d) {   // the - / + buttons on the widget tag in "move elements" mode and in the settings
  if (SECONDARY) return;
  const P = state.spinner, sz = spSizeOf(P), v = Math.max(0, Math.min(4, sz + d)); if (v === sz) return;
  spSizeSet(P, {sz: v}); save(); spApplyLook(); spRenderEditor();
  if (typeof refreshChip === 'function') refreshChip('spinner');
  if (typeof followChips === 'function') followChips(750);
}

/* ---------- types, upgrades, skins (primary monitor only; the rules are in spinner-shared.js) ---------- */
function spSetType(ty) {
  if (SECONDARY || ty === state.spinner.type || !SP_LEGS[ty] || ty > spTypeMax(state.spinner)) return;   // 3.36: only the unlocked legs
  state.spinner.type = ty; save(); spBuild(); spDraw(); spRenderEditor();
  toast(t('spMsgType').replace('{n}', SP_LEGS[ty]));
}
function spBuy(id, mode) {
  if (SECONDARY) return;
  const P = state.spinner, r = spDoBuy(P, id, mode);
  if (!r) { toast(spx(spSg(P) ? 'noDust' : 'noCoins')); return; }
  spSavedCoins = P.coins; save(); spRenderCoins(); spRenderEditor(); spDraw();
  spPopFlash(r.u.id);
  toast(spx('bought', {n: spx(SP_NAME[id]) + ' ' + spLv(P, r.u)}) + (r.free ? spx('freeBuy') : ''));
}
function spHyBuy(id, mode) {   // 3.59: HYPERCHARGE (the rules are in spDoHyBuy, spinner-shared.js)
  if (SECONDARY) return;
  const P = state.spinner, r = spDoHyBuy(P, id, mode);
  if (!r) { toast(spx('noCoins')); return; }
  spSavedCoins = P.coins; save(); spRenderCoins(); spRenderEditor(); spDraw();
  spPopFlash(r.u.id);
  toast(spx('bought', {n: spx('hn_' + id) + ' ' + spHyLv(P.hy, r.u.i)}));
}
function spPxBuy(id, mode) {   // 3.65: PARADOXES (the rules are in spDoPxBuy, spinner-shared.js)
  if (SECONDARY) return;
  const P = state.spinner, r = spDoPxBuy(P, id, mode);
  if (!r) { toast(spx('noCoins')); return; }
  spSavedCoins = P.coins; save(); spRenderCoins(); spRenderEditor(); spDraw();
  spPopFlash(r.u.id);
  toast(spx('bought', {n: spx('pn_' + id) + ' ' + spPxLv(P.px, r.u.i)}));
}
function spSdResetAct(wipe) {   // 3.89: reset of the stardust upgrades (the rules are in spSdReset, spinner-shared.js)
  if (SECONDARY || spWinOn) return;
  const P = state.spinner, r = spSdReset(P, !!wipe); if (!r) return;
  spDustShown = -1; save(); spRenderCoins(); spRenderEditor(); spDraw();
  toast(r.wipe ? spx('sdRstDoneAll') : spx('sdRstDoneLv', {n: spFmt(r.refund)}));
}
function spHzChargeAct(mode) {   // 3.92 (4.03: by the chosen mode)
  if (SECONDARY || spWinOn) return;
  const P = state.spinner, r = spDoHzCharge(P, mode); if (!r) return;
  if (!r.n) { toast(spx(r.full ? 'hzFull' : 'noDust')); return; }
  spDustShown = -1; save(); spRenderCoins(); spRenderEditor(); toast(spx('hzCharged', {n: spFmt(r.n), c: spFmt(r.cost)}));
}
function spHzCollectAct() {
  if (SECONDARY || spWinOn) return;
  const P = state.spinner, r = spDoHzCollect(P); if (!r) return;
  spDustShown = -1; save(); spRenderCoins(); spRenderEditor(); toast(spx('hzGot', {n: spFmt(r.n)}));
}
function spSdBuy(id, mode) {   // 3.85: STARDUST windows (the rules are in spDoSdBuy, spinner-shared.js)
  if (SECONDARY) return;
  const P = state.spinner, r = spDoSdBuy(P, id, mode);
  if (!r) { const u0 = SP_SD[SP_SD_IX[id]]; toast(u0 && spSdLv(P, u0.i) >= u0.cap ? spx('maxed') : spx('noDust')); return; }   // 3.89: maxed is not 'no dust'
  save(); spRenderEditor(); spDraw(); spPopFlash(r.u.id);
  toast(spx('bought', {n: spx('pn_' + id) + ' ' + spSdLv(P, r.u.i)}));
}
function spMiniAct(op, a, b) {   // 3.68: MINIS (the rules are in spMiniOp, spinner-shared.js; 3.69: + take off / equip / replace / throw away)
  if (SECONDARY) return;
  const P = state.spinner, r = spMiniOp(P, op, a, b);
  if (!r.ok) { toast(spx(r.k)); return; }
  spSavedCoins = P.coins; save(); spRenderCoins(); spRenderEditor(); spMiniDraw(P); spDraw(); spRenderPopup();
  toast(spx(r.k, r.p));
}
function spBuyAll(scope) {   // 3.62: UPGRADE ALL (the rules are in spDoBuyAll, spinner-shared.js)
  if (SECONDARY) return;
  const P = state.spinner, r = spDoBuyAll(P, scope);
  if (!r) { toast(spx(spSg(P) ? 'noDust' : 'noCoins')); return; }
  spSavedCoins = P.coins; save(); spRenderCoins(); spRenderEditor(); spDraw();
  r.ids.forEach(spPopFlash);
  toast(spx('buyAllDone', {n: r.levels, c: spFmt(r.cost)}));
}
function spAfk() {   // 3.72: AUTO-SPIN on / off (the rules are in spinner-shared.js)
  if (SECONDARY) return;
  const P = state.spinner; spAfkSet(P, !spAfkOn(P)); spResReset(); spGadgetsReset(); spHeld = false;
  save(); spRenderPopup(); spDraw(); spStart(); toast(spx(spAfkOn(P) ? 'afkOnMsg' : 'afkOffMsg'));
}
function spSkin(i) {
  if (SECONDARY) return;
  const P = state.spinner, r = spDoSkin(P, i);
  if (r === 'no') { toast(spx('noCoins')); return; }
  if (r === 'same') return;
  spSavedCoins = P.coins; save(); spApplyLook(); spDraw(); spRenderEditor();
  toast(spx(r === 'buy' ? 'skinBought' : 'skinSel', {n: spx(SP_SKINS[i].k)}));
}
function spSgMode() {   // 3.87: the ENTER / BACK button of the singularity (the rules are in spDoSgMode, spinner-shared.js)
  if (SECONDARY || spWinOn) return;
  const P = state.spinner, r = spDoSgMode(P); if (!r) return;
  spW = 0; spRev = 0; spSession = 0; spMotorUntil = 0; spCritUntil = 0; spRateReset(); spGadgetsReset();
  spCoinsShown = -1; spTurnsShown = -1; spDustShown = -1; spBuilt = -1;
  save(); spApplyLook(); spMiniDraw(P); spDraw(); spRenderEditor(); spuiTab('up', true);
  toast(spx(r === 2 ? 'sgToastIn' : 'sgToastOut'));
}
function spPrestige() {   // 3.36: the rules and the reset are in spDoPrestige (spinner-shared.js); here the animation is stopped and everything is redrawn and saved
  if (SECONDARY || spWinOn) return;
  const P = state.spinner, r = spDoPrestige(P, SPX.refund, SPX.pbulk);   // 3.83: SPX.pbulk = how many prestiges at once
  if (!r) return;
  spW = 0; spRev = 0; spSession = 0; spMotorUntil = 0; spCritUntil = 0; spBuilt = -1; spRateReset(); spGadgetsReset();
  spSavedCoins = P.coins; spCoinsShown = -1; spTurnsShown = -1;
  save(); spApplyLook(); spDraw(); spRenderEditor();
  toast(spx(r.k > 1 ? 'presDoneK' : 'presDone', {n: r.pres, k: r.k, l: SP_LEGS[P.type]})); if (r.hy) setTimeout(() => toast(spx('hyOpened')), 2200); if (r.px) setTimeout(() => toast(spx('pxOpened')), 2200); if (r.mini) setTimeout(() => toast(spx('miniOpened')), 2200);   // 3.59 / 3.68
  if (typeof lbKick === 'function') lbKick();   // 3.41: send the new prestige to the leaderboard soon
}
function spNode(id) {   // 3.52: one level of a tree node
  if (SECONDARY || spWinOn) return;
  const P = state.spinner, r = spTreeBuy(P, id);
  if (r !== 'ok') { toast(spx(r === 'poor' ? 'ptPoor' : 'ptLockT')); return; }
  save(); spDraw(); spRenderEditor();
}
function spWipe() {   // 3.6: reset ALL the progress of the spinner (spDoWipe, spinner-shared.js)
  if (SECONDARY || spWinOn) return;
  const P = state.spinner; spDoWipe(P);
  spW = 0; spRev = 0; spSession = 0; spMotorUntil = 0; spCritUntil = 0; spBuilt = -1; spRateReset(); spGadgetsReset();
  spSavedCoins = P.coins; spCoinsShown = -1; spTurnsShown = -1;
  save(); spApplyLook(); spDraw(); spRenderEditor(); toast(spx('wipeDone'));
}
function spEmpty() {   // 3.52: empty prestige: reset the run, no prestige gained, all points back
  if (SECONDARY || spWinOn) return;
  const P = state.spinner; spDoEmpty(P);
  spW = 0; spRev = 0; spSession = 0; spMotorUntil = 0; spCritUntil = 0; spBuilt = -1; spRateReset(); spGadgetsReset();
  spSavedCoins = P.coins; spCoinsShown = -1; spTurnsShown = -1;
  save(); spApplyLook(); spDraw(); spRenderEditor(); toast(spx('emptyDone'));
}
/* 3.61 ADMIN TOOLS: the test mode (the rules and the copy of the data are in spinner-shared.js; script.js saves the copy while it is on) */
function spAdmEnter() {
  if (SECONDARY || spWinOn) return;
  if (!spAdminStart(state.spinner)) return;
  save(); spRenderPopup(); spDraw(); toast(spx('admOn'));
}
function spAdmExit(why) {
  if (!window.ADMIN_SNAP) return;
  spAdminStop(state.spinner);
  spW = 0; spRev = 0; spSession = 0; spMotorUntil = 0; spCritUntil = 0; spBuilt = -1; spRateReset(); spGadgetsReset();
  spSavedCoins = state.spinner.coins; spCoinsShown = -1; spTurnsShown = -1;
  save(); spApplyLook(); spDraw(); spRenderEditor(); toast(spx(why === 'win' ? 'admWinOff' : 'admOff'));
}
function spAdm(id) {
  if (SECONDARY || !spAdminOn()) return;
  const P = state.spinner;
  if (id === 'wmax') spW = spMaxW(P); else if (id === 'w0') spW = 0; else if (!spAdminApply(P, id)) return;
  spBuilt = -1; spCoinsShown = -1; spTurnsShown = -1; spApplyLook(); spDraw(); spStart();
}
function spPopFlash(id) {   // a short glow on the row that was just upgraded
  const u = SP_UPS.concat(SP_HY).find(x => x.id === id), r = u && u.el && u.el.row; if (!r) return;
  r.classList.remove('bought'); void r.offsetWidth; r.classList.add('bought');
}

/* ---------- editor card (Edit -> LAYOUT -> SPINNER): only the on/off switch (3.31) ---------- */
function spRenderEditor() {
  ['spOpenWin', 'spOpenWinEdit'].forEach(id => { const b = $(id); if (b) b.textContent = t(spWinOn ? 'spWinClose' : 'spWinOpen'); });   // 3.34: one button, open <-> close
  const on = !state.hidden.spinner;
  const st = $('spStatus'); if (st) st.textContent = on ? t('spInstalled') : t('spNotInstalled');
  const bInst = $('spInstallBtn'); if (bInst) bInst.style.display = on ? 'none' : 'block';
  const bUn = $('spUninstallBtn'); if (bUn) bUn.style.display = on ? 'block' : 'none';
  if ($('spAddToggle')) {
    const sw = $('spAddToggle'); sw.classList.toggle('on', on); sw.setAttribute('aria-checked', String(on));
  }
  if ($('spEditBox')) $('spEditBox').classList.toggle('on', on);
  spRenderPopup();
}

/* ---------- popup window on the widget: stats, upgrades, skins, settings (3.31; rebuilt in 3.35) ---------- */
let spPopOpen = false, spPopViaChat = false;
function spRenderPopup() {
  if (!$('spPopup')) return;
  spuiRender(state.spinner);
  const P = state.spinner;
  if ($('spSizeVal')) { $('spSizeVal').textContent = SP_SIZE_NAMES[spSizeOf(P)]; $('spSizeDown').disabled = spSizeOf(P) <= 0; $('spSizeUp').disabled = spSizeOf(P) >= 4; }
}
function spPlacePopup() {   // next to the widget: left of it if there is room, else right, always inside the screen
  const pop = $('spPopup'), w = $('spinnerWidget'); if (!pop || !w || !spPopOpen) return;
  const r = w.getBoundingClientRect(), pw = pop.offsetWidth, ph = pop.offsetHeight, vw = window.innerWidth, vh = window.innerHeight, gap = 14;
  let x = r.left - pw - gap, side = 'r';   // side = the popup grows out of the widget on its right edge (popup is left of the widget)
  if (x < 8) { x = r.right + gap; side = 'l'; }
  if (x + pw > vw - 8) { x = Math.max(8, Math.min(vw - pw - 8, r.left + (r.width - pw) / 2)); side = 'c'; }
  let y = r.top;
  if (y + ph > vh - 8) y = vh - ph - 8;
  pop.style.left = Math.round(Math.max(8, x)) + 'px'; pop.style.top = Math.round(Math.max(8, y)) + 'px';
  pop.dataset.side = side;
}
function spOpenPopup() {
  if (SECONDARY || state.hidden.spinner || document.body.classList.contains('move-mode')) return;
  spPopOpen = true; spPopViaChat = !!($('aiChat') && $('aiChat').classList.contains('open'));
  const pop = $('spPopup'); spRenderPopup(); pop.classList.add('open'); pop.setAttribute('aria-hidden', 'false');
  $('spinnerWidget').classList.add('pop-on'); $('spCog').setAttribute('aria-expanded', 'true');
  spPlacePopup();
}
function spClosePopup() {
  if (!spPopOpen) return;
  spPopOpen = false; spPopViaChat = false;
  const pop = $('spPopup'); if (pop) { pop.classList.remove('open'); pop.setAttribute('aria-hidden', 'true'); }
  const w = $('spinnerWidget'); if (w) w.classList.remove('pop-on');
  const c = $('spCog'); if (c) c.setAttribute('aria-expanded', 'false');
}
function spTogglePopup() { if (spPopOpen) spClosePopup(); else spOpenPopup(); }
function spWirePopup() {
  $('spCog').addEventListener('click', e => { e.stopPropagation(); spTogglePopup(); });
  $('spCog').addEventListener('pointerdown', e => e.stopPropagation());
  $('spPopClose').addEventListener('click', e => { e.stopPropagation(); spClosePopup(); });
  $('spPopup').addEventListener('pointerdown', e => e.stopPropagation());
  $('spPopup').addEventListener('click', e => e.stopPropagation());
  $('spPopup').addEventListener('contextmenu', e => e.preventDefault());
  /* a click anywhere outside the popup, the buttons and the widget (so you can still spin while it is open) closes it */
  document.addEventListener('pointerdown', e => { if (spPopOpen && !e.target.closest('#spPopup, #spCog, #spWinBtn, #spinnerWidget')) spClosePopup(); }, true);
  document.addEventListener('keydown', e => { if (e.key === 'Escape' && spPopOpen) { spClosePopup(); e.stopPropagation(); } }, true);
  window.addEventListener('resize', () => { if (spPopOpen) spPlacePopup(); });
  /* the AI chat layer closing (it was the thing that made the widget clickable) takes the popup with it; so do Edit and "move elements" */
  if ($('aiChat')) new MutationObserver(() => { if (spPopOpen && spPopViaChat && !$('aiChat').classList.contains('open')) spClosePopup(); }).observe($('aiChat'), {attributes: true, attributeFilter: ['class']});
  new MutationObserver(() => { if (spPopOpen && $('editorOverlay').classList.contains('open')) spClosePopup(); }).observe($('editorOverlay'), {attributes: true, attributeFilter: ['class']});
  new MutationObserver(() => { if (spPopOpen && document.body.classList.contains('move-mode')) spClosePopup(); }).observe(document.body, {attributes: true, attributeFilter: ['class']});
}
function spWireEditor() {   // the switch is in Edit; the buttons below live in the popup (3.31)
  const bInst = $('spInstallBtn'); if (bInst) bInst.onclick = () => { spShow(); toast(t('spMsgOn')); };
  const bUn = $('spUninstallBtn'); if (bUn) bUn.onclick = () => { spHide(); toast(t('spMsgOff')); };
  const wb = $('spWinBtn'); if (wb) { wb.addEventListener('click', e => { e.stopPropagation(); spWinToggle(true); }); wb.addEventListener('pointerdown', e => e.stopPropagation()); }   // 3.37
  ['spOpenWin', 'spOpenWinEdit'].forEach(id => { const b = $(id); if (b) b.onclick = () => spWinToggle(); });
  if ($('spAddToggle')) $('spAddToggle').onclick = () => { if (state.hidden.spinner) spShow(); else spHide(); spRenderEditor(); };
}
const SP_ACT = {   // what the popup buttons do on this page (spinner-shared.js builds the popup and calls these)
  afk: spAfk, mouse: () => { if (SECONDARY) return; state.spinner.mouse = state.spinner.mouse ? 0 : 1; spHeld = false; save(); spRenderPopup(); spDraw(); },
  theme: spSetTheme, menu: spSetMenu, abu: spAbuToggle, buy: spBuy, hbuy: spHyBuy, pbuy: spPxBuy, sdbuy: spSdBuy, hzcharge: spHzChargeAct, hzcollect: spHzCollectAct, sdreset: spSdResetAct, sgmode: spSgMode, mini: spMiniAct, buyall: spBuyAll, adm: spAdm, admEnter: spAdmEnter, admExit: () => spAdmExit(), skin: spSkin, dtheme: j => { if (typeof ydSetDeskTheme === 'function') ydSetDeskTheme(j); }, type: spSetType, prestige: spPrestige, node: spNode, empty: spEmpty, wipe: spWipe, size: d => spCycleSize(d), win: () => spWinToggle(),
  rerender: () => spRenderPopup(), changed: () => { if (spPopOpen) setTimeout(spPlacePopup, 0); }
};

/* extra monitors call this when only the spinner changed in the settings file (shown / hidden / size / record): no page reload needed */
window.spLive = function (txt) {
  try {
    const o = JSON.parse(txt), tmp = {spinner: o.spinner, hidden: {spinner: o.hidden && typeof o.hidden.spinner === 'boolean' ? o.hidden.spinner : true}};
    sanitizeSpinner(tmp);
    state.spinner = tmp.spinner; state.hidden.spinner = tmp.hidden.spinner;
    setOffsetStyle('spinner'); spApplyLook(); spDraw(); spRenderEditor();
    return true;
  } catch (_) { return false; }
};

/* ---------- 3.34: the spinner in its own window ----------
   The host (YamatoDesktop.exe) opens spinner-window.html in a small separate browser window (always on top, own profile). That page is a complete little spinner.
   Both pages talk through the host: the window sends its spinner data (coins, turns, upgrades, record, type) to /__spwin about once a second and the host
   also writes it into the settings file; this page asks /__spwin every 0.5 s while the host says the window is open, adopts the numbers and hides its own copy.
   Colours and language go the other way (this page -> host -> window). Closing the window shows the wallpaper copy again with all the new numbers. */
function spHostFetch(path, opt) { opt = opt || {}; opt.headers = Object.assign({'X-YD': '1'}, opt.headers || {}); opt.cache = 'no-store'; return fetch(path, opt); }
function spUiPayload() {   // colours and language of this page, for the window
  const p = state.palette === -1 ? state.custom : (palettes[state.palette] || palettes[0]);
  const ui = spThemeUi(state.spinner, {lang: state.uiLang, bg: p.bg, text: p.text, accent: p.accent, warm: p.warm, panel: p.panel || ''}), w = state.swin;
  ui.win = (w && w.on) ? w : {on: 0};   // 3.95: the own look of the window (<= 1000 characters in all)
  return JSON.stringify(ui);   // 3.74: the spinner theme wins over the palette
}
let spWinSeq = -1, spWinUiStr = '', spWinBusy = false;
function spWinSetOn(on) {
  if (spWinOn === on) return;
  spWinOn = on;
  const w = $('spinnerWidget'); if (w) w.classList.toggle('sp-popped', on);
  if (on) { spHeld = false; spW = 0; spResReset(); spSparkClear(); spClosePopup(); }
  spDraw(); spRenderEditor();
}
function spWinAdopt(o) {   // numbers coming from the window replace ours (size stays: it belongs to the wallpaper copy)
  const tmp = {spinner: o, hidden: {spinner: true}}; sanitizeSpinner(tmp);
  tmp.spinner.size = spSizePack(spSizeOf(state.spinner), spThemeOf(tmp.spinner), spMenuOf(tmp.spinner), spAbuOf(tmp.spinner));   // 3.74: the SIZE stays ours, the THEME may come from the window; 3.75: so do the menu style and the Best Upgrade flags
  if (JSON.stringify(tmp.spinner) === JSON.stringify(state.spinner)) return;
  state.spinner = tmp.spinner; spSavedCoins = state.spinner.coins; spCoinsShown = -1; spTurnsShown = -1;
  spApplyLook(); spRenderEditor(); save();
}
function spWinSync() {
  if (!HOST || SECONDARY || !hostKnown || spWinBusy) return;
  spWinBusy = true;
  spHostFetch('/__spwin').then(r => r.ok ? r.json() : null).then(j => {
    spWinBusy = false; if (!j) return;
    if (j.open && window.ADMIN_SNAP) spAdmExit('win');   // 3.61: the window opened: the test mode ends first (your data comes back), then the numbers of the window are adopted
    if (j.spinner && j.seq !== spWinSeq && (j.open || spWinOn)) { spWinSeq = j.seq; spWinAdopt(j.spinner); }
    spWinSetOn(!!j.open);
    const ui = spUiPayload(); if (ui !== spWinUiStr) { spWinUiStr = ui; spHostFetch('/__spwin/ui', {method: 'POST', body: ui}).catch(() => {}); }   // colours + language for the window (also while it is closed: the next open already has them)
  }).catch(() => { spWinBusy = false; });
}
function spWinToggle(forceOn) {
  if (!HOST || SECONDARY) return;
  const want = typeof forceOn === 'boolean' ? forceOn : !spWinOn;
  if (want === spWinOn) return;
  if (want && window.ADMIN_SNAP) spAdmExit('win');   // 3.61: the window reads the real data: leave the test mode first
  if (!want) { spHostFetch('/__spwin/close', {method: 'POST', body: '{}'}).then(() => setTimeout(spWinSync, 300)).catch(() => {}); return; }
  const go = () => { const ui = spUiPayload(); spWinUiStr = ui;
    spHostFetch('/__spwin/open', {method: 'POST', body: ui}).then(r => { if (!r.ok) throw new Error('open'); toast(t('spMsgWinOpen')); setTimeout(spWinSync, 350); setTimeout(spWinSync, 1200); }).catch(() => toast(t('spMsgWinFail'))); };
  (typeof hostFlush === 'function' ? hostFlush() : Promise.resolve()).then(go, go);   // the window reads the settings file, so write everything first
}
if (HOST && SP_PRIMARY) setInterval(spWinSync, 500);

/* ---------- AI chat / voice: "add spinner", "remove spinner" ---------- */
function spIntent(text) {
  const low = String(text).toLowerCase();
  if (!/(спінер|спинер|вертушк|spinner|fidget)/.test(low)) return null;
  if (low.split(/\s+/).filter(Boolean).length > 12) return null;
  if (/(^|\s)(як|how|чому|why|що таке|what is)(\s|$)/.test(low)) return null;
  const A = a => ({reply: '', actions: [a]});
  if (/(вікн|окремо|окреме|отдєльн|window|pop-?out)/.test(low)) return A({type: 'spinner_window', on: !/(закрий|закрити|сховай|прибери|прибрати|close|hide|remove)/.test(low)});   // 3.34
  if (/(прибери|прибрати|сховай|сховати|видали|видалити|вимкни|вимкнути|remove|hide|delete|disable)/.test(low)) return A({type: 'spinner_widget', on: false});
  if (/(додай|додати|покажи|показати|увімкни|ввімкни|включи|створи|зроби|add|show|enable|create|make)/.test(low)) return A({type: 'spinner_widget', on: true});
  return null;
}
if (typeof localIntent === 'function' && typeof SIDE === 'object') {
  const spOrigIntent = localIntent;
  localIntent = function (text, strict) { return spIntent(text) || spOrigIntent(text, strict); };   // eslint-disable-line no-global-assign
  SIDE.spinner_window = a => { if (typeof a.on !== 'boolean' || !HOST || SECONDARY) return null; spWinToggle(a.on); return t(a.on ? 'spMsgWinOpen' : 'spMsgWinClosed'); };   // 3.34
  SIDE.spinner_widget = a => { if (typeof a.on !== 'boolean') return null; if (a.on) spShow(); else spHide(); return t(a.on ? 'spMsgOn' : 'spMsgOff'); };
}

/* ---------- start ---------- */
(function spInit() {
  if (SP_PRIMARY) { const m4 = spMigrate84(state.spinner); if (m4 > 0) { save(); setTimeout(() => toast(spx('capCut', {c: spFmt(m4)})), 5200); } }   // 3.84: levels above 100 are cut and refunded
  if (SP_PRIMARY) { const mg = spMigrate83(state.spinner); if (mg > 0) { save(); setTimeout(() => toast(spx('afkGone', {c: spFmt(mg)})), 3500); } }   // 3.83: the AUTO tab was removed: its levels are cut away and the coins come back
  if (typeof lbInit === 'function' && SP_PRIMARY) lbInit({get: () => state.spinner, touch: () => save(), toast: m => toast(m), active: () => !spWinOn});   // 3.41
  spuiMount($('spPopup'), true, SP_ACT);   // 3.35: the popup content is built by spinner-shared.js
  spResMount($('spinnerWidget')); spSparkMount($('spStage')); spAfkChipMount($('spinnerWidget')); SPX.surf = 0;   // 3.73: the AUTO chip; 3.62: the resonance bar; 3.63: the canvas of the sparks
  spWire(); spWireEditor(); spWirePopup();
  new MutationObserver(() => { if ($('editorOverlay').classList.contains('open')) spRenderEditor(); }).observe($('editorOverlay'), {attributes: true, attributeFilter: ['class']});
  document.querySelectorAll('.editor-tab').forEach(b => b.addEventListener('click', () => setTimeout(spRenderEditor, 0)));
  setOffsetStyle('spinner'); spApplyLook();
  const spOrigTranslate = applyTranslations;   // language switch: rebuild the texts of the widget too
  applyTranslations = function () { spOrigTranslate(); spApplyLook(); spRenderCoins(); spDraw(); spRenderEditor(); };   // eslint-disable-line no-global-assign
  applyTranslations();
})();
