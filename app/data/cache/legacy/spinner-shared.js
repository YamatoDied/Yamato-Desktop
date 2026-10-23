var YD_ZK=['coins', 'best', 'upMax', 'upCoast', 'upKick', 'upCoin', 'upCrit', 'upBonus', 'upMotor', 'upReson', 'upRes', 'upResT', 'upResR', 'upDisc', 'gAuto', 'gPow', 'gEcho', 'gGen', 'gTurbo', 'gJack', 'gRain', 'tot', 'type', 'turns', 'skins', 'skin', 'pres', 'pt', 'hy', 'px', 'nx', 'mn', 'mi', 'ac', 'sd', 'sdl', 'su', 'sdt', 'sdm', 'cm', 'sde', 'sdx', 'sgA', 'sgB', 'sgC', 'sgD', 'sgT', 'sgp', 'hze', 'hzs', 'hzt', 's2', 't2a', 't2b', 't2c'];
function ydZn(k){return 'z'+k.replace('2','x');}   // 3.98: names of the saved copy (letters only: the host wants it)
function ydZfix(o){const r={chS:(o&&o.chS===1)?1:0};YD_ZK.forEach(k=>{const v=o&&o[ydZn(k)];r[ydZn(k)]=Number.isFinite(v)?Math.min(1e20,Math.max(0,Math.round(v))):0;});return r;}
'use strict';
/* Yamato Desktop YD 3.72 - SHARED SPINNER CORE. (3.72: AUTO-SPIN, a calm mode for leaving the spinner alone: tab AUTO, 3 own upgrades, see README)
   Yamato Desktop YD 3.71 - (3.7: lighter balance + two more eternal skins: tower cooler, air conditioner; see README)
   Loaded by BOTH pages that show a spinner: index.html (the wallpaper widget, spinner.js) and spinner-window.html (the own window, spinner-window.js),
   so the physics numbers, upgrades, skins, prices and the whole upgrades popup are written once and cannot drift apart.
   - constants and formulas (speed, coasting, push, coins, price) - same as 3.34, plus the new ones below;
   - 3.35 NINE UPGRADES in three groups: MOTION (max speed, coasting time, push power, motor), COINS (coins per turn, coin bonus, lucky turn, resonance), ECONOMY (discount);
   - 3.35 SKINS: 5 skins bought with coins (1 000 / 5 000 / 10 000 / 50 000 / 100 000) + the free classic one; the look itself is in style.css ([data-skin="N"]);
   - 3.35 the popup (stats, tabs UPGRADES / SKINS / SETTINGS) is built here by spuiMount() and refreshed by spuiRender().
   - 3.36 PRESTIGE: from 100 000 turns you can reset EVERYTHING (coins, turns, upgrades, skins, record) for permanent bonuses and one more leg; the spinner type is no longer free to pick
     (only the legs you have unlocked, one more per prestige, 2 -> 12). The popup got a fourth tab, PRESTIGE. One new saved number: pres (how many prestiges were made).
   - 3.37: HARDER SPINNING (lower top speed, weaker click, slower hold), EVERY SKIN GIVES OWN BONUSES (4 new, more expensive skins: 10 in total; the bonuses of the chosen skin work),
     GADGETS (new tab: autoclicker, its power, double click, coin generator, turbo charge - they work by themselves and are upgraded with coins), prestige / skin bonuses are written
     right under the numbers of every upgrade, and COINS / TURNS PER SECOND are shown. New saved numbers: gAuto gPow gEcho gGen gTurbo (22 in total).
   - 3.38: bonuses of prestige / skin are now INCLUDED in the numbers of every upgrade (no separate boxed line); skins show their price; the record is gone; the autoclicker and the motor are weaker;
     upgrades open at a number of turns (u.need) and the gadgets from 50 000 turns and are much dearer; the prestige price doubles every 2 prestiges (turns needed) and the bonuses of later prestiges are bigger.
   - 3.41: LEADERBOARD (leaderboard.js, tab RATING): new saved numbers tot (turns of all time, they are not reset by a prestige), lbIdA lbIdB (a random secret id), lbNickA lbNickB (the chosen nickname packed into
     two numbers, 0 = the automatic playerNNNNN), lbOff (1 = do not take part): 28 numbers in total. The MOTOR is dearer and the seconds are rounded (no 1.2000000000000002).
   - 3.43: BALANCE. Upgrades that open by turns cost seconds of income at their unlock (SP_UPS bases are higher, x2.7 per prestige: SP_GATE_GROW) and open at the same PART of the run (spNeedOf); EVERY prestige costs 1.5x more turns (SP_PRES_STEP);
     COIN GENERATOR = 2% of the full-speed income per level; spCapOf = the real cap of LUCKY TURN / COASTING; 8 new skins (index 10-17, shown sorted by price: SP_SKIN_ORDER). No new saved numbers.
   - 3.45: SKIN PRICES x10-25 for the cheap ones (no more skipping them), 8 NEW VERY EXPENSIVE SKINS (index 18-25, 26 in total, up to 900T), UPGRADES ARE SORTED BY THE MOMENT THEY OPEN (SP_UPS_SHOWN), the panel can open BESIDE the spinner in the window (spinner-window.html / .js).
  
   - 3.47: UNLOCK TURNS OF UPGRADES AND GADGETS ARE THE SAME ON EVERY PRESTIGE (spNeedOf = u.need); two new gadgets (JACKPOT gJack: bigger lucky turn multiplier, COIN RAIN gRain: a lump of coins from time to time);
     three new prestige bonuses (gadget speed, gadget income, starting coins - they are computed from the number of prestiges, nothing new is saved for them). Two new saved numbers: gJack gRain (30 in total, the host accepts 40).
   - 3.6: BALANCE. HYPERCHARGE opens at 2 prestiges (was 10) but is dearer (x2) and weaker; ALL skins are 3-5x dearer and their bonuses are much smaller (coin / speed / push: x0.8 up to +100%, above that 0.8 x square root;
     lucky turn x0.6, drag x0.7, discount x0.6); MYTHIC skins are no longer eternal (only the SPECIAL ones stay after a prestige); the prestige bonuses are smaller (coins +35%, speed +7%, push +5% ...).
   - 3.59: SKIN BALANCE (the special / mythic skins gave far too much: the free achievement skins beat everything you could buy, so the whole ladder was pointless), a third branch of the prestige tree (GADGETS),
     and HYPERCHARGE: a new tab that opens at SP_HY_NEED prestiges, eight very expensive upgrades (trillions and more) that are NEVER reset (not by a prestige, not by an empty prestige).
     One new saved number: hy (the levels of the eight upgrades, 5 bits each); coins now go up to 1e18 (SP_COIN_CAP). 33 saved numbers in total, the host accepts 40: the exe does not have to be rebuilt.
   - 3.62: PRESTIGE bonuses and the PRESTIGE TREE are buffed, the autoclicker clicks every 5 s -> 3 s, HYPERCHARGE is ~25x cheaper at the start (~260x for the whole set), the descriptions of gadgets / HYPERCHARGE
     are written from the constants (spDescArgs), new button UPGRADE ALL in the UPGRADES / GADGETS / HYPERCHARGE tabs (spDoBuyAll).
   - 3.61: COASTING TIME is much dearer (base 25 000, growth x1.6 per level up to level 10 and x1.25 after it; was 2 500 / x1.55 / x1.22), HYPERCHARGE is NOT permanent any more (a prestige and an empty prestige reset it),
     and ADMIN TOOLS (settings tab, password SP_ADMIN_PASS): a test mode in which NOTHING is saved; when you leave it, the spinner data comes back exactly as it was (see the section ADMIN TOOLS below).
   The host only accepts the saved spinner object as flat "name":number pairs (max 20 names, letters only), so every saved field is a plain number (22 of them since 3.37):
   skins = a bit mask of the owned skins (bit 0 = classic, always owned), skin = the chosen one. */

/* ---------- constants ---------- */
const SP_MAX = 3600;              // base top speed, degrees per second (= 600 RPM; 3.37: was 900); each MAX SPEED level adds SP_MAX_STEP
const SP_MAX_STEP = 600;          // +600 deg/s = +100 RPM per level (3.37: was 150)
const SP_LVL_CAP = 100;           // 3.84: the upgrades that had NO cap (max speed, push, coasting, coins per turn, coin bonus, mini resonance) now stop at level 100 (the saved number is cut to it too)
const SP_COIN_CAP = 1e20, SP_TURN_CAP = 1e18;   // 3.59: the coin cap is 1e18 (was 1e15) because HYPERCHARGE costs up to ~1e17
const SP_KICK_STEP = .15;         // PUSH POWER: +25% push per level
const SP_COAST_STEP = 0.035, SP_COAST_FLOOR = .28;   // 3.52 NERF: -3.5% of the drag per level (was -5%); the drag never goes below 28% (was 2%): from top speed to half it takes ~6 s at best, so an autoclicker cannot hold 80-100% by itself
//       // COASTING: -7% of the drag per level (up to level 10)
const SP_LEGS = [2, 3, 4, 5, 6, 7, 8, 9, 10, 11, 12], SP_THICK = [11, 10, 9, 8, 7, 6.5, 6, 5.5, 5, 4.5, 4];   // 3.36: 11 spinner types (2-12 legs; one more leg per prestige) and how thick the legs are (% of the stage)
const SP_FRICTION = 0.20, SP_BRAKE = 18;   // 4.07: much lighter friction so the spinner spins smoothly and effortlessly
                          // air drag (share per second) and constant brake (deg/s^2)
const SP_KICK_MUL = 1.055, SP_KICK_ADD = 110;   // 4.07: solid satisfying kick impulse
                      // one click: speed = speed * 1.06 + 120 (3.37: was * 1.15 + 260, so a click gives about half the turns)
const SP_TQ_FROM = .42, SP_TQ_DROP = .58;   // 4.07: push sustains better into higher speeds
                          // 3.54 TORQUE: above 45% of the top speed a click / holding the centre gives less and less; at the top speed only 30% of the push is left
const SP_HOLD_DELAY = 15, SP_HOLD_ACCEL = 1.25;   // 4.07: virtually ZERO delay (15ms) on hold so it charges instantaneously on press without lingering
                   // holding the centre: charges up fast and smoothly
const SP_CRIT_MUL = 5, SP_CRIT_STEP = .01, SP_CRIT_MAXP = .5;     // 3.35 LUCKY TURN: +1% chance per level (max 50%), a lucky turn pays x5
const SP_BONUS_STEP = .05;                                        // 3.35 COIN BONUS: +5% coins per level
const SP_RESON_AT = .8, SP_RESON_STEP = .1;                       // 3.35 RESONANCE: +10% coins per level while the speed is above 80% of the top speed
const SP_MOTOR_SEC = .3;                                          // 3.35 MOTOR: after a click it keeps charging the spinner for this many seconds per level (3.38: was 2 s; the cap is 30 levels, was 60)
const SP_DISC_STEP = .01, SP_DISC_MAXL = 50;                      // 3.35 DISCOUNT: -1% price per level (max 50%)
/* 3.36 PRESTIGE: needs SP_PRES_NEED turns (counted since the last prestige: a prestige sets the counter back to 0). Every prestige gives these permanent bonuses: */
const SP_PRES_NEED = 100000, SP_PRES_CAP = 1000;                  // turns needed for the FIRST prestige; safety cap for the saved number
const SP_PRES_STEP = 1.4;   // 3.7: x1.4 per prestige (3.43-3.69: x1.5; the 10th prestige needs ~2.9M turns instead of 5.8M). 3.43: EVERY prestige needs 1.5x more turns than the one before (100K, 150K, 230K, 340K, 510K, 760K, 1.1M ...); every 2 prestiges that is x2.25
const SP_PRES_DOUBLE = 2;                                         // 3.38: every 2 prestiges the price (in turns) doubles: 100K, 100K, 200K, 200K, 400K, 400K ...
const SP_PRES_GROW = .25;                                         // 3.38: ...and the bonus of a prestige in every next "price step" is 25% bigger (steps: x1, x1.25, x1.5, x1.75 ...)
const SP_PRES_COIN = .60, SP_PRES_MAX = .12, SP_PRES_KICK = .10;   // 3.62 BUFF (3.6: .35 / .07 / .05): per prestige coins, top speed, push power
const SP_PRES_COAST = .98, SP_PRES_DISC = .025, SP_PRES_CRIT = .012;   // 3.62 BUFF (3.6: .99 / .015 / .007): per prestige drag x, prices, lucky turn chance
const SP_PRES_GAD = .96, SP_PRES_GAD_MIN = .5;                    // 3.62 BUFF (was .97): per prestige the gadget timers are x0.96 (never below x0.5)
const SP_PRES_GEN = .25;                                          // 3.62 BUFF (was .10): per prestige +25% coins from the coin generator
const SP_PRES_START = 5000;                                       // 3.62 BUFF (was 1000): per prestige you start the next run with this many coins

/* 3.37 GADGETS (bought and upgraded with coins, they work on their own while the spinner is on the screen) */
const SP_AUTO_START = 5, SP_AUTO_MIN = 3, SP_AUTO_K = .9825, SP_AUTO_ABS = 2;   // 3.62 AUTOCLICKER: one click per 5 s at level 1, every level makes the gap x0.9825 (3 s at level 30); with the prestige / tree speed-ups never faster than SP_AUTO_ABS s (3.61: 30 s / 8 s / x0.97)
const SP_APOW_STEP = .10;                                          // AUTOCLICKER POWER: +25% push of the autoclicker's click per level (3.38: was +50%)
const SP_ECHO_STEP = .02, SP_ECHO_MAXP = .5;                       // DOUBLE CLICK: +2% chance per level (max 50%) that a click pushes twice
const SP_GEN_PCT = .02;                                            // 3.43 COIN GENERATOR: every level pays 2% of what the spinner earns at full speed, per second (it grows together with your progress; 3.37-3.42: a flat 3 coins/s, useless later)
const SP_GATE_GROW = 1;                                             // 3.45: 1 = the prices of the upgrades do NOT grow with a prestige any more (3.43: x2.7 per prestige); it was: the base price of every upgrade that opens by turns grew x2.7 with every prestige (your income grows about that fast), so it never becomes pocket change
const SP_TURBO_EVERY = 90, SP_TURBO_STEP = 1, SP_TURBO_MIN = 40; // TURBO CHARGE: every 60 s at level 1 (-1.5 s per level, min 15 s) it charges the spinner like holding the centre...
const SP_TURBO_SEC = 1.5, SP_TURBO_SEC_STEP = .12;                    // ...for 2 s + 0.3 s per level
const SP_RAIN_EVERY = 90, SP_RAIN_STEP = 1, SP_RAIN_MIN = 45;   // 3.5: the COIN RAIN is now GOLD RUSH: every 90 s (-1 s per level, min 45 s) for a few seconds ALL coins are multiplied      // 3.47 COIN RAIN: every 60 s at level 1 (-1 s per level, min 30 s) a lump of coins drops...
const SP_RAIN_SEC = 8, SP_RAIN_SEC_STEP = .5, SP_RUSH_MUL = 1.5, SP_RUSH_STEP = .05;   // 3.5: rush lasts 8 s + 0.5 s per level, coins x1.5 + 0.05 per level                       // ...worth 5 s of the full-speed income + 1 s per level
const SP_JACK_STEP = .3;
/* 3.57 LOOK: nobody checks that the picture matches the real RPM, so the angle that is DRAWN is slower and saturates smoothly (no strobe at huge speeds):
   visual speed = CAP * (1 - e^(-w * K / CAP)), e.g. at the base top speed (3600 deg/s) the fan turns ~930 deg/s on the screen. Coins and turns still use the real speed. */
const SP_VIS_CAP = 1200, SP_VIS_K = .5;
const spVisW = w => w > 0 ? SP_VIS_CAP * (1 - Math.exp(-w * SP_VIS_K / SP_VIS_CAP)) : 0;
/* 3.57 SWIRL: at 80% of the top speed (and above) the blades blur into a coloured whirl (all skins, not only the coolers); it switches off below 76% (no flicker) */
const SP_SWIRL_ON = .8, SP_SWIRL_OFF = .76;
/* ===== 3.74 THEMES: the look of the spinner (widget + window). The choice lives in the number "size": size = SIZE (0-4) + 5 * THEME (the host accepts only 40 numbers and all are used).
   Theme 0 = like the wallpaper (the page palette); the others replace the colours of the widget, the panel and the window. ===== */
const SP_THEMES = [
  {id: 'auto'},
  {id: 'neon',   bg: '#070d1a', text: '#d9e8ff', accent: '#4fd8ff', warm: '#ffb347'},
  {id: 'sakura', bg: '#170a1a', text: '#ffe1f1', accent: '#ff6fb5', warm: '#ffd27a'},
  {id: 'emerald',bg: '#06150f', text: '#d8ffec', accent: '#3ee89a', warm: '#ffd166'},
  {id: 'amber',  bg: '#1a1006', text: '#ffeccf', accent: '#ffa63d', warm: '#ffe27a'},
  {id: 'violet', bg: '#0f0a1f', text: '#e9e0ff', accent: '#9b7bff', warm: '#ff9ad5'},
  {id: 'ice',    bg: '#eef3fa', text: '#1a2433', accent: '#2563eb', warm: '#d97706'},
  {id: 'mint',   bg: '#eef8f3', text: '#123024', accent: '#0f9d6b', warm: '#c2410c'},
  {id: 'graphite',bg: '#0e0f12', text: '#e7e9ee', accent: '#c9ced8', warm: '#f2c14e'}
];
/* 3.75: the number size packs FOUR small settings (no new saved field is needed): widget size 0-4, theme 0-9, menu style 0-3, Best Upgrade auto flags 0-3 (bit 0 = desktop widget, bit 1 = spinner window) */
const SP_SIZE_MAX = 800;
const spSizeOf = P => ((P && P.size) || 0) % 5;
const spThemeOf = P => Math.min(SP_THEMES.length - 1, Math.floor(((P && P.size) || 0) / 5) % 10);
const spMenuOf = P => Math.floor(((P && P.size) || 0) / 50) % 4;
const spAbuOf = P => Math.floor(((P && P.size) || 0) / 200) % 4;
const spSizePack = (sz, th, mn, ab) => sz + 5 * th + 50 * mn + 200 * ab;
function spSizeSet(P, o) { P.size = spSizePack(o.sz !== undefined ? o.sz : spSizeOf(P), o.th !== undefined ? o.th : spThemeOf(P), o.mn !== undefined ? o.mn : spMenuOf(P), o.ab !== undefined ? o.ab : spAbuOf(P)); }
function spThemeVars(i) {   // the CSS variables of a theme (the same maths as the window uses for the colours of the wallpaper)
  const th = SP_THEMES[i]; if (!th || !th.bg) return null;
  const rgb = h => [1, 3, 5].map(k => parseInt(h.substr(k, 2), 16)), bg = rgb(th.bg), lum = (.2126 * bg[0] + .7152 * bg[1] + .0722 * bg[2]) / 255;
  const pn = lum > .55 ? bg.map(v => Math.min(255, v + 4)) : bg.map(v => Math.round(v * .4));
  return {'--bg': th.bg, '--text': th.text, '--accent': th.accent, '--warm': th.warm, '--t': rgb(th.text).join(','), '--a': rgb(th.accent).join(','), '--p': pn.join(',')};
}
function spApplyTheme(P, els) {   // theme 0 removes our own values (the page palette shows again); the window root is never cleared (its colours come from the host)
  const k = spThemeOf(P), v = spThemeVars(k);
  els.forEach(el => {
    if (!el) return;
    ['--bg', '--text', '--accent', '--warm', '--t', '--a', '--p'].forEach(n => { if (v) el.style.setProperty(n, v[n]); else if (el !== document.documentElement) el.style.removeProperty(n); });
  });
}
function spThemeUi(P, ui) {   // the colours + language the main page sends to the window: the theme wins over the wallpaper palette
  const v = spThemeVars(spThemeOf(P)); if (!v) return ui;
  const th = SP_THEMES[spThemeOf(P)]; return Object.assign({}, ui, {bg: th.bg, text: th.text, accent: th.accent, warm: th.warm, panel: ''});
}

/* ===== 3.74 ADVISOR: what is the best to upgrade RIGHT NOW? Every upgrade is tried "+1 level" on a copy of your numbers; the steady income (coins / second) before and after is compared,
   and the one that pays itself back the fastest (price / extra income) is the advice. The income model: HOLD mode = the top speed with the resonance (averaged over 10 minutes) + lucky turns + the coin generator;
   AUTO mode = the auto speed x auto coins x flywheel + auto generator + pulse. Clicks / combo / kick and the other gadgets are not in the model (they do not change the steady income). ===== */
const SP_ADV_SESSION = 600;
const spResKavg = P => { const T = SP_ADV_SESSION, h = spResHold(P), r = Math.max(1, spResRamp(P)); if (T <= h) return 0; if (T < h + r) return (T - h) * (T - h) / (2 * r * T); return (r / 2 + (T - h - r)) / T; };
function spModelIncome(P, afk) {
  const sk = spSkB(P), pc = spCritP(P.upCrit, spPres(P), sk.crit), ch = spNL(P, 'chain');
  const critF = 1 + pc * (1 + (ch ? spChainAvg(ch) : 0)) * (spCritMul(P) - 1);
  const base = spMaxBase(P), cpt = spCoinsPerTurn(P.upCoin) * spBonusF(P.upBonus) * spCoinMul(P) * critF;
  if (afk) {
    const f = spAfkFrac(P), fl = spNL(P, 'afly'), mul = spAfkCoinF(P) * (1 + (fl ? SP_FLY_STEP * fl * .85 : 0)), idle = spIdleInc(P), pl = spNL(P, 'apul');
    let inc = f * base / 360 * cpt * (f >= SP_RESON_AT ? spResonF(P.upReson) : 1) * mul;
    inc += spNL(P, 'agen') * SP_AFK_GEN_STEP * idle * mul;
    if (pl) inc += idle * spPulSec(pl) * mul / spPulEvery(pl);
    return inc;
  }
  const w = base * (1 + spResMax(P) * spResKavg(P));
  return w / 360 * cpt * spResonF(P.upReson) + P.gGen * SP_GEN_PCT * spIdleInc(P) * spPGen(spPres(P)) * spTGen(P);
}
function spAdvise(P, scope) {   // scope: 'up' | 'gad' | 'afk' | 'all' -> {inc, list: [{u, cost, d, pct, pay}] best first}
  const afk = scope === 'afk' ? true : spAfkOn(P), inc = spModelIncome(P, afk), list = [];
  SP_UPS.forEach(u => {
    if (u.grp === 'eco') return;
    if (scope === 'up' && (u.grp === 'gad' || u.grp === 'afk')) return;
    if (scope === 'gad' && u.grp !== 'gad') return;
    if (scope === 'afk' && u.grp !== 'afk') return;
    const pl = spPlan(P, u, 1); if (pl.maxed || pl.locked || !Number.isFinite(pl.cost) || pl.cost <= 0) return;
    const c = Object.assign({}, P); spSetLv(c, u, spLv(P, u) + 1);
    const d = spModelIncome(c, afk) - inc; if (!(d > inc * 1e-9) || !(d > 0)) return;
    list.push({u, cost: pl.cost, d, pct: d / inc * 100, pay: pl.cost / d});
  });
  list.sort((a, b) => a.pay - b.pay);
  return {inc, list, afk};
}
const spAdvTime = sec => !Number.isFinite(sec) ? '\u221e' : sec < 1 ? '<1' + spx('advSec') : sec > 86400 * 30 ? '30+' + spx('advDay') : spDur(Math.max(1, Math.round(sec)));
const spAdvPct = p => p >= 10 ? String(Math.round(p)) : p >= 1 ? p.toFixed(1) : p.toFixed(2);
const SP_ADV_SCOPES = {Up: 'up', Gad: 'gad'};   // 3.83: the AUTO tab is gone
/* 3.75 AUTO BEST UPGRADE: from 5 prestiges the program can buy the Best Upgrade BY ITSELF. It is the same advice as the card shows (the one that pays itself back the fastest, over ALL tabs):
   one level at a time, only when the coins are enough (so never below zero), at most 3 levels every 2 seconds. It is switched on / off SEPARATELY for the desktop widget and for the spinner window. */
const SP_ABU_PRES = 5, SP_ABU_EVERY = 2000, SP_ABU_BURST = 3, SPABU = {at: -1e9};
const spAbuUnlocked = P => !!P && (P.pres || 0) >= SP_ABU_PRES;
const spAbuOn = (P, surf) => spAbuUnlocked(P) && ((spAbuOf(P) >> surf) & 1) === 1;   // surf: 0 = desktop widget, 1 = spinner window
function spAbuStep(P, now) {   // -> ids that got a level, or null
  if (spSg(P)) return null;   // 3.87: nothing is bought with coins inside the singularity
  if (now - SPABU.at < SP_ABU_EVERY) return null; SPABU.at = now;
  const got = [];
  for (let i = 0; i < SP_ABU_BURST; i++) {
    const b = spAdvise(P, 'all').list[0]; if (!b || !(P.coins >= b.cost)) break;
    if (!spDoBuy(P, b.u.id, 1)) break; got.push(b.u.id);
  }
  return got.length ? got : null;
}
function spAdvRender(P) {
  Object.keys(SP_ADV_SCOPES).forEach(k => {
    const card = spq('spAdv' + k); if (!card) return;
    if (spSg(P)) { card.style.display = 'none'; return; } card.style.display = '';   // 3.90: the advisor works with coins only
    const r = spAdvise(P, SP_ADV_SCOPES[k]), b = r.list[0], q = id => card.querySelector(id);
    SP_UPS.forEach(u => { if (u.el && u.el.row && u.el.row.closest('.sp-pane') === card.closest('.sp-pane')) u.el.row.classList.toggle('best', !!b && b.u === u); });
    card.classList.toggle('none', !b); card.dataset.id = b ? b.u.id : '';
    spSet(q('.sp-adv-k'), spx('advK'));
    if (!b) { spSet(q('.sp-adv-n'), spx('advNone')); spSet(q('.sp-adv-d'), ''); spSet(q('.sp-adv-alt'), ''); return; }
    const lv = spLv(P, b.u) + 1, afford = P.coins >= b.cost, wait = afford ? 0 : (b.cost - P.coins) / Math.max(1e-9, r.inc);
    spSet(q('.sp-adv-n'), spx(SP_NAME[b.u.id]) + ' \u2192 ' + spx('advLv', {n: lv}));
    spSet(q('.sp-adv-d'), spx('advD', {p: spAdvPct(b.pct), t: spAdvTime(b.pay)}) + (afford ? '' : ' \u00b7 ' + spx('advWait', {c: spFmt(b.cost - P.coins), t: spAdvTime(wait)})));
    const bt = q('.sp-adv-buy'); spSet(bt, spx('advBuy') + ' \u00b7 ' + spFmt(b.cost)); bt.disabled = !afford; bt.classList.toggle('can', afford);
    const alt = r.list.slice(1, 3).map(x => spx(SP_NAME[x.u.id]) + ' (+' + spAdvPct(x.pct) + '%)').join(', ');
    spSet(q('.sp-adv-alt'), alt ? spx('advAlt', {a: alt}) : '');
    card.title = spx('advTip');
  });
}
function spAdvHtml(k) {
  return '<div id="spAdv' + k + '" class="sp-adv"><i class="sp-adv-ic" aria-hidden="true"><svg viewBox="0 0 24 24" fill="none" stroke="currentColor" stroke-width="1.9" stroke-linecap="round" stroke-linejoin="round"><path d="M12 3l2.7 5.6 6.1.9-4.4 4.3 1 6.1L12 17l-5.4 2.9 1-6.1L3.2 9.5l6.1-.9z"/></svg></i>' +
    '<div class="sp-adv-txt"><span class="sp-adv-k"></span><b class="sp-adv-n"></b><small class="sp-adv-d"></small><small class="sp-adv-alt"></small></div><button type="button" class="sp-adv-buy"></button></div>';
}
function spThemeRender(P) {
  const box = spq('spThemes'); if (!box) return;
  const cur = spThemeOf(P);
  box.querySelectorAll('button').forEach((b, i) => { b.classList.toggle('on', i === cur); b.setAttribute('aria-pressed', String(i === cur)); spSet(b.querySelector('em'), spx('th_' + SP_THEMES[i].id)); });
  spSet(spq('spThemeLabel'), spx('themeLabel'));
}
const SP_MENUS = ['classic', 'compact', 'side', 'cards'];
function spSetExtraMount() {   // 3.75: MENU STYLE + AUTO BEST UPGRADE in the settings
  const m = spq('spMenus'); if (m && !m.childNodes.length) SP_MENUS.forEach((id, i) => { const b = document.createElement('button'); b.type = 'button'; b.className = 'sp-menu-b'; b.innerHTML = '<span class="sp-menu-pv pv-' + id + '"><i></i><i></i><i></i></span><em></em>'; b.onclick = () => { if (SPX.act && SPX.act.menu) SPX.act.menu(i); }; m.appendChild(b); });
  const a = spq('spAbu'); if (a && !a.childNodes.length) [0, 1].forEach(bit => { const b = document.createElement('button'); b.type = 'button'; b.className = 'sp-abu-b'; b.innerHTML = '<i class="sp-abu-dot" aria-hidden="true"></i><span></span><b></b>'; b.onclick = () => { if (SPX.act && SPX.act.abu) SPX.act.abu(bit); }; a.appendChild(b); });
}
function spSetExtraRender(P) {
  const cur = spMenuOf(P), m = spq('spMenus');
  if (m) m.querySelectorAll('button').forEach((b, i) => { b.classList.toggle('on', i === cur); b.setAttribute('aria-pressed', String(i === cur)); spSet(b.querySelector('em'), spx('menu_' + SP_MENUS[i])); });
  spSet(spq('spMenuLabel'), spx('menuLabel'));
  const un = spAbuUnlocked(P), ab = spAbuOf(P);
  spSet(spq('spAbuLabel'), spx('abuLabel')); spSet(spq('spAbuNote'), un ? spx('abuNote') : spx('abuLocked', {n: SP_ABU_PRES, v: P.pres || 0}));
  const a = spq('spAbu'); if (a) { a.classList.toggle('lock', !un); a.querySelectorAll('button').forEach((b, bit) => { const on = un && ((ab >> bit) & 1) === 1; b.disabled = !un; b.classList.toggle('on', on); b.setAttribute('aria-pressed', String(on)); spSet(b.querySelector('span'), spx(bit ? 'abuWin' : 'abuDesk')); spSet(b.querySelector('b'), spx(on ? 'abuOn' : 'abuOff')); }); }
  const pop = document.getElementById('spPopup'); if (pop) SP_MENUS.forEach((id, i) => pop.classList.toggle('ms-' + id, i === cur));   // the menu style is a class of the panel
}
function spThemeMount() {
  const box = spq('spThemes'); if (!box || box.childNodes.length) return;
  SP_THEMES.forEach((th, i) => {
    const b = document.createElement('button'); b.type = 'button'; b.className = 'sp-theme';
    b.innerHTML = '<span class="sp-th-sw"' + (th.bg ? ' style="background:linear-gradient(135deg,' + th.bg + ' 0 55%,' + th.accent + ' 55% 80%,' + th.warm + ' 80%)"' : '') + '>' + (th.bg ? '' : '<svg viewBox="0 0 24 24" fill="none" stroke="currentColor" stroke-width="2" stroke-linecap="round"><path d="M12 3v18M3 12h18"/></svg>') + '</span><em></em>';
    b.onclick = () => { if (SPX.act && SPX.act.theme) SPX.act.theme(i); };
    box.appendChild(b);
  });
}

/* 3.73 AUTO CHIP: a small button right on the spinner (under the meter): always visible, shows ON / OFF at a glance and switches the mode (the rules are the same as the switch in the AUTO tab) */
const SPC = {el: null, abu: null, key: ''};
function spAfkChipMount(widget) {   // 3.83: only the AUTO BEST UPGRADE chip is left (the AUTO-SPIN chip was removed)
  if (!widget || widget.querySelector('.sp-afk-chip')) return;
  const a = document.createElement('button'); a.type = 'button'; a.id = 'spAbuChip'; a.className = 'sp-afk-chip sp-abu-chip'; a.setAttribute('role', 'switch'); a.setAttribute('aria-checked', 'false');   // 3.75: AUTO BEST UPGRADE (visible from 5 prestiges)
  a.innerHTML = '<i class="sp-afk-dot" aria-hidden="true"></i><span class="sp-afk-n"></span><b class="sp-afk-s"></b>';
  const row = document.createElement('div'); row.className = 'sp-chips'; row.hidden = true; row.appendChild(a);
  const foot = widget.querySelector('.sp-foot'); if (foot) widget.insertBefore(row, foot); else widget.appendChild(row);
  a.addEventListener('click', e => { e.stopPropagation(); if (SPX.act && SPX.act.abu) SPX.act.abu(SPX.surf || 0); });
  SPC.el = a; SPC.abu = a; SPC.row = row; SPC.key = '';
}
function spAfkChipDraw(P, widget) {   // cheap: the DOM is touched only when the state or the language changes
  const a = SPC.abu; if (!a || !P) return;
  const un = spAbuUnlocked(P), ao = spAbuOn(P, SPX.surf || 0), key = (un ? '1' : '0') + (ao ? '1' : '0') + spx('abuChipN');
  if (SPC.key === key) return;
  SPC.key = key; if (SPC.row) SPC.row.hidden = !un; a.hidden = !un; a.classList.toggle('on', ao); a.setAttribute('aria-checked', String(ao)); a.title = spx(ao ? 'abuChipTipOn' : 'abuChipTipOff');
  a.querySelector('.sp-afk-n').textContent = spx('abuChipN'); a.querySelector('.sp-afk-s').textContent = spx(ao ? 'afkS1' : 'afkS0');
}
function spPulseFx(widget, stage, coins) {   // 3.73 PULSE: a ring flash and a "+coins" that floats up
  if (widget) { widget.classList.remove('pulse'); void widget.offsetWidth; widget.classList.add('pulse'); setTimeout(() => widget.classList.remove('pulse'), 900); }
  if (stage && coins > 0) { const f = document.createElement('span'); f.className = 'sp-float'; f.textContent = '+' + spFmt(coins); stage.appendChild(f); setTimeout(() => f.remove(), 1500); }
}
/* 3.71: ONE cheap per-frame update of the look (the page and the window both call it): the blades turn, the glow (--g) moves in 25 steps and only when it changed, the classes and texts are touched only when they change. */
const SPV = {el: null, tr: [], g: '', fast: null, mv: null, mw: '', rpm: '', rpmAt: 0, tip: ''};
function spVisDraw(el, rod, ang, w, mx, rpmEl, meterEl, tipEl, tipText, now) {
  if (SPV.el !== el) { SPV.el = el; SPV.tr = Array.from(el.querySelectorAll('.sp-trail')); SPV.g = ''; SPV.fast = SPV.mv = null; SPV.mw = SPV.rpm = SPV.tip = ''; }
  const g = Math.min(1, w / mx), vw = spVisW(w), tr = SPV.tr;
  rod.style.transform = 'rotate(' + ang.toFixed(1) + 'deg)';
  for (let i = 0; i < tr.length; i++) { const k = tr.length - i; tr[i].style.transform = 'rotate(' + (ang - Math.min(70, vw * 0.03 * k)).toFixed(1) + 'deg)'; tr[i].style.opacity = (g > 0.04 ? Math.min(.5, g * 1.1) / (k + .6) : 0).toFixed(2); }
  const gq = (Math.round(g * 25) / 25).toFixed(2); if (SPV.g !== gq) { SPV.g = gq; el.style.setProperty('--g', gq); }
  const fast = g > 0.35; if (SPV.fast !== fast) { SPV.fast = fast; el.classList.toggle('fast', fast); }
  spSwirl(el, g);
  const mv = w > 0; if (SPV.mv !== mv) { SPV.mv = mv; el.classList.toggle('moving', mv); }
  const rp = Math.round(w / 6) + ' RPM'; if (SPV.rpm !== rp && (!mv || now - SPV.rpmAt > 90)) { SPV.rpm = rp; SPV.rpmAt = now; if (rpmEl) rpmEl.textContent = rp; }   // the number is rewritten ~11 times a second, not 60
  const mw = (g * 100).toFixed(0) + '%'; if (SPV.mw !== mw && meterEl) { SPV.mw = mw; meterEl.style.width = mw; }
  if (SPV.tip !== tipText && tipEl) { SPV.tip = tipText; tipEl.textContent = tipText; }
}
function spSwirl(el, g) { const on = el.classList.contains('swirl'); if (on ? g < SP_SWIRL_OFF : g >= SP_SWIRL_ON) el.classList.toggle('swirl', !on); }                                           // 3.47 JACKPOT: a lucky turn pays x5 + 0.5 per level (max level 20 = x15)

/* ---------- the nine upgrades + 3.37 five gadgets (group 'gad'): id, saved field, base price, group, level cap (0 = none) ---------- */
const SP_GAD_FROM = 10000;   // 4.06: gadgets unlock from 10,000 turns (was 50,000) for smoother early-game flow
/* 4.06: Need and base costs smoothed: coasting and combo unlock early so players feel instant responsiveness */
const SP_UPS = [
  {id: 'max',   f: 'upMax',   base: 100,     grp: 'move', cap: 100,  need: 0},
  {id: 'kick',  f: 'upKick',  base: 80,      grp: 'move', cap: 100,  need: 0},
  {id: 'coast', f: 'upCoast', base: 400,     grp: 'move', cap: 0,    need: 100, g: [1.45, 1.2]},   // unlocks early so spinner doesn't immediately stop
  {id: 'motor', f: 'upMotor', base: 150000,  grp: 'move', cap: 30,   need: 15000},
  {id: 'coin',  f: 'upCoin',  base: 150,     grp: 'coin', cap: 100,  need: 0},
  {id: 'bonus', f: 'upBonus', base: 800,     grp: 'coin', cap: 100,  need: 400},
  {id: 'crit',  f: 'upCrit',  base: 2000,    grp: 'coin', cap: 50,   need: 1000},
  {id: 'reson', f: 'upReson', base: 10000,   grp: 'coin', cap: 100,  need: 3500},
  {id: 'res',   f: 'upRes',   base: 250000,  grp: 'move', cap: 30,   need: 20000},
  {id: 'resT',  f: 'upResT',  base: 400000,  grp: 'move', cap: 24,   need: 25000},
  {id: 'resR',  f: 'upResR',  base: 600000,  grp: 'move', cap: 22,   need: 35000},
  {id: 'disc',  f: 'upDisc',  base: 20000,   grp: 'eco',  cap: SP_DISC_MAXL, need: 5000},
  {id: 'auto',  f: 'gAuto',   base: 90000,   grp: 'gad',  cap: 30,   need: 12000},
  {id: 'gen',   f: 'gGen',    base: 50000,   grp: 'gad',  cap: 40,   need: SP_GAD_FROM},
  {id: 'apow',  f: 'gPow',    base: 400000,  grp: 'gad',  cap: 30,   need: 25000},
  {id: 'echo',  f: 'gEcho',   base: 800000,  grp: 'gad',  cap: 25,   need: 35000},
  {id: 'turbo', f: 'gTurbo',  base: 1500000, grp: 'gad',  cap: 30,   need: 45000},
  {id: 'jack',  f: 'gJack',   base: 1200000, grp: 'gad',  cap: 20,   need: 55000},
  {id: 'rain',  f: 'gRain',   base: 900000,  grp: 'gad',  cap: 30,   need: 40000},
  {id: 'hold',  f: 'nx', pk: 0, base: 5000,  grp: 'move', cap: 30,   need: 2000},
  {id: 'combo', f: 'nx', pk: 1, base: 250,   grp: 'coin', cap: 30,   need: 50},
  {id: 'gyro',  f: 'nx', pk: 2, base: 2000000, grp: 'gad', cap: 25,  need: 60000},
  {id: 'chain', f: 'nx', pk: 3, base: 2500000, grp: 'gad', cap: 25,  need: 70000},
];
const SP_NX_BASE = 64, SP_NX_SLOTS = 8, SP_NX_MAX = 9007199254740991;   // 3.73: nx can now use all 53 exact bits (the old limit was 64^8 - 1)
/* 3.72 AUTO-SPIN: a calm mode. The spinner turns BY ITSELF at a steady speed: no clicks, no hold, no friction fight; the gadgets and the resonance are paused (they are not lost).
   Everything else works as usual: skins, minis, paradoxes, prestige, tree, hypercharge and all the coin bonuses (it is the same spEarn). The switch lives in nx (slot 7) and survives a prestige. */
/* 3.73 FLYWHEEL + PULSE (the two new upgrades of the AUTO tab) */
const SP_FLY_STEP = .03, SP_FLY_RAMP = 900;                                   // FLYWHEEL: up to +3% coins per level, reached after 15 minutes of auto-spin without a break
const SP_PUL_EVERY = 70, SP_PUL_MIN = 25, SP_PUL_STEP = 1.55, SP_PUL_SEC0 = 1, SP_PUL_SEC_STEP = .25;   // PULSE: every 70 s (down to 25 s at level 30), a lump of 1 s (+0.25 s per level) of full-speed income
const spPulEvery = lvl => lvl ? Math.max(SP_PUL_MIN, SP_PUL_EVERY - SP_PUL_STEP * (lvl - 1)) : 0;
const spPulSec = lvl => lvl ? SP_PUL_SEC0 + SP_PUL_SEC_STEP * lvl : 0;
const SP_AFK_SLOT = 7, SP_AFK_SPD0 = .30, SP_AFK_SPD_STEP = .02, SP_AFK_COIN_STEP = .06, SP_AFK_GEN_STEP = .01, SP_AFK_EASE = 1.2, SP_AFK_FRAME_MS = 33;   // 33 ms = ~30 frames a second (the normal mode: 15 ms)
const spAfkOn = P => false;   // 3.83: AUTO-SPIN is removed for good (a stub: the old code paths that ask about it stay harmless and never run)
function spAfkSet(P, on) {}   // 3.83: nothing to switch any more
const SP_UPD = {}; SP_UPS.forEach(u => { SP_UPD[u.id] = u; });
/* 3.90: THE SINGULARITY LADDER. Inside the singularity the same upgrades and gadgets exist (same formulas, same caps), but with their OWN levels (7 bits each, 7 per saved number sgA..sgD)
   and they are paid with STARDUST that costs SP_SG_DIV (100) times less (and is earned 100 times slower). The normal game's levels are never touched. */
const SP_SG_DIV = 100, SP_SG_F = ['sgA', 'sgB', 'sgC', 'sgD'], SP_SG_B = 128, SP_SG_PER = 7;
SP_UPS.forEach((u, i) => { u.si = i; });
const spSgCapOf = u => u.cap || SP_LVL_CAP;
const spSgLv = (P, u) => Math.floor(((P && P[SP_SG_F[(u.si / SP_SG_PER) | 0]]) || 0) / Math.pow(SP_SG_B, u.si % SP_SG_PER)) % SP_SG_B;
function spSgSetLv(P, u, n) { const f = SP_SG_F[(u.si / SP_SG_PER) | 0], q = Math.pow(SP_SG_B, u.si % SP_SG_PER); P[f] = (P[f] || 0) + (Math.min(SP_SG_B - 1, Math.max(0, n)) - spSgLv(P, u)) * q; }
function spSgFix(v, k) { let out = 0; SP_UPS.forEach(u => { if (((u.si / SP_SG_PER) | 0) !== k) return; out += Math.min(spSgCapOf(u), spSgLv({[SP_SG_F[k]]: v}, u)) * Math.pow(SP_SG_B, u.si % SP_SG_PER); }); return out; }
const SP_SG_FMAP = {}; SP_UPS.forEach(u => { if (u.pk === undefined) SP_SG_FMAP[u.f] = u; });
/* the level of ANY upgrade / gadget (a packed one is cut out of nx) and a way to change it */
const spNxQ = u => u.q || Math.pow(SP_NX_BASE, u.pk), spNxM = u => u.m || SP_NX_BASE;   // 3.73: where a packed upgrade lives inside nx
const spLv$ = (P, u) => P.su === 2 ? spSgLv(P, u) : u.pk === undefined ? (P[u.f] || 0) : Math.floor((P.nx || 0) / spNxQ(u)) % spNxM(u);
const spLv = (P, u) => spLv$(P, u) + ((P.su === 2 || P.__v || typeof spS2Lv !== 'function') ? 0 : spS2Lv(P, u));   // 3.98: STAGE II is not a window any more: the levels simply go on past the old maximum (stage2.js keeps them in t2a..t2c)
function spSetLv(P, u, n) {
  if (P.su === 2) { spSgSetLv(P, u, n); return; }   // 3.90: the singularity has its own levels
  if (typeof spS2Split === 'function') n = spS2Split(P, u, n);   // 3.98: what is above the old cap goes to the stage II levels
  if (u.pk === undefined) { P[u.f] = n; return; }
  const cur = spLv$(P, u), q = spNxQ(u); P.nx = (P.nx || 0) + (Math.min(spNxM(u) - 1, n) - cur) * q;
}
const spNL = (P, id) => spLv(P, SP_UPD[id]);
function spNxFix(nx) {   // 3.73: the switch (bit 0 of slot 7) + every packed upgrade cut to its own cap
  nx = Math.max(0, Math.min(SP_NX_MAX, Math.floor(nx || 0)));
  let out = 0;   // 3.83: the AUTO switch (slot 7) is gone
  SP_UPS.forEach(u => { if (u.pk !== undefined) out += Math.min(u.cap, Math.floor(nx / spNxQ(u)) % spNxM(u)) * spNxQ(u); });
  return out;
}
/* 3.83: the AUTO tab is removed. Old saves may still hold its levels in nx (slots 4-8) and the on / off switch (slot 7): they are cut away and the coins that were paid
   for those levels come back (the plain price, without discounts). Slots 0-3 (charge, combo, gyroscope, chain reaction) stay. Returns the refunded coins (0 = nothing to do). */
function spMigrate83(P) {
  const nx = Math.max(0, Math.floor(P && P.nx || 0)), keep = nx % Math.pow(SP_NX_BASE, 4);
  if (nx === keep) return 0;
  let refund = 0;
  [[Math.pow(2, 24), 64, 40000], [Math.pow(2, 30), 64, 60000], [Math.pow(2, 36), 64, 90000], [Math.pow(2, 43), 32, 140000], [Math.pow(2, 48), 32, 220000]].forEach(a => {
    const n = Math.min(30, Math.floor(nx / a[0]) % a[1]);
    for (let i = 0; i < n; i++) refund += spCostOf(a[2], i);
  });
  P.nx = keep; P.coins = Math.min(SP_COIN_CAP, Math.round((P.coins || 0) + refund));
  return refund;
}
const SP_HOLD_STEP = .05, SP_GYRO_AT = .6, SP_GYRO_STEP = .01;
const SP_COMBO_STEP = .003, SP_COMBO_MAX = 20, SP_COMBO_WIN = 1.5, SP_COMBO_WIN_STEP = .04;   // COMBO: +0.3% coins per level per streak click; the gap allowed between two clicks is 1.5 s (+0.04 s per level)
const SP_CHAIN_STEP = .02, SP_CHAIN_MAX = 12, SP_CHAIN_P = .5;   // CHAIN REACTION: +2% chance per level (max 50%), a chain is never longer than 12 links
const spHoldF = P => 1 + SP_HOLD_STEP * spNL(P, 'hold');
const spGyroF = lvl => 1 - SP_GYRO_STEP * lvl;
const spComboWin = lvl => SP_COMBO_WIN + SP_COMBO_WIN_STEP * lvl;
const spChainP = lvl => Math.min(SP_CHAIN_P, SP_CHAIN_STEP * lvl);
const spChainAvg = lvl => { const p = spChainP(lvl); return p > 0 ? p * (1 - Math.pow(p, SP_CHAIN_MAX)) / (1 - p) : 0; };   // the average number of extra lucky turns per lucky turn
const SP_GROUPS = ['move', 'coin', 'eco'];   // groups shown in the UPGRADES tab; the 'gad' ones live in the GADGETS tab
/* 3.45: the order of the rows on screen = the order in which they OPEN (turns needed, then the base price), not the groups */
const SP_TIE = ['max', 'kick', 'coin'], spTie = u => { const i = SP_TIE.indexOf(u.id); return i < 0 ? 99 : i; };   // 3.46: among the upgrades that are open from the start MAX SPEED is first
const spByOpen = (a, b) => (a.need || 0) - (b.need || 0) || spTie(a) - spTie(b) || a.base - b.base;
const SP_UPS_SHOWN = SP_UPS.filter(u => u.grp !== 'gad' && u.grp !== 'afk').sort(spByOpen), SP_AFKS = SP_UPS.filter(u => u.grp === 'afk'), SP_GADS_SHOWN = SP_UPS.filter(u => u.grp === 'gad').sort(spByOpen);
const SP_ICONS = {   // 24x24 line icons
  aspd: '<path d="M4 15a8 8 0 1 1 16 0"/><path d="M12 15l4-5"/><path d="M5 19h14"/>',   // 3.72
  acoin: '<circle cx="12" cy="12" r="8"/><path d="M12 8v8M9 12h6"/>',
  agen: '<path d="M13 3L5 14h6l-1 7 8-11h-6z"/>',
  afly: '<circle cx="12" cy="12" r="8"/><circle cx="12" cy="12" r="2.4"/><path d="M12 4v5.6M12 14.4V20M4 12h5.6M14.4 12H20"/>',   // 3.73
  apul: '<path d="M3 12h4l2.2-6 4 12 2.3-6H21"/>',   // 3.73
  max: '<path d="M13 2.5L4.5 13.5H11l-1 8 8.5-11H12z"/>',
  coast: '<circle cx="12" cy="12" r="8.5"/><path d="M12 7v5.2l3.2 2"/>',
  kick: '<path d="M5 19L18.5 5.5M9 5h10v10"/>',
  motor: '<circle cx="12" cy="12" r="3.2"/><circle cx="12" cy="12" r="7"/><path d="M12 2.5v2.5M12 19v2.5M2.5 12H5M19 12h2.5M5.3 5.3l1.8 1.8M16.9 16.9l1.8 1.8M18.7 5.3l-1.8 1.8M7.1 16.9l-1.8 1.8"/>',
  coin: '<circle cx="12" cy="12" r="8.5"/><path d="M12 6.8v10.4M9.2 9.6c0-1.2 1.2-1.8 2.8-1.8s2.8.7 2.8 1.9-1.2 1.6-2.8 2-2.8.8-2.8 2.1 1.2 1.9 2.8 1.9 2.8-.7 2.8-1.9"/>',
  bonus: '<path d="M12 3l2.7 5.8 6.3.8-4.6 4.4 1.2 6.3L12 17.2l-5.6 3.1 1.2-6.3L3 9.6l6.3-.8z"/>',
  crit: '<rect x="4" y="4" width="16" height="16" rx="3.5"/><circle cx="9" cy="9" r="1.3" fill="currentColor"/><circle cx="15" cy="15" r="1.3" fill="currentColor"/><circle cx="12" cy="12" r="1.3" fill="currentColor"/>',
  reson: '<path d="M2.5 12h4l2.2-6.5 4 13 3-9.5 1.8 3h4"/>',
  disc: '<path d="M3.5 12.5l8.8-8.8H20v7.7l-8.8 8.8z"/><circle cx="16" cy="8" r="1.4" fill="currentColor"/>',
  auto: '<path d="M6 3l12 9.2-5.4 1.1 3 5.9-2.6 1.3-3-5.9L6 17z"/>',
  apow: '<circle cx="12" cy="12" r="2.2"/><path d="M12 3v5M12 16v5M3 12h5M16 12h5M6 6l2.6 2.6M15.4 15.4L18 18M18 6l-2.6 2.6M8.6 15.4L6 18"/>',
  echo: '<circle cx="9" cy="12" r="5.2"/><circle cx="15" cy="12" r="5.2"/>',
  gen: '<rect x="2.8" y="7" width="15" height="10" rx="2"/><path d="M21 10.2v3.6M10.6 9.2l-2.2 3h3.2l-2.2 3"/>',
  turbo: '<path d="M4 17.5a8 8 0 1 1 16 0"/><path d="M12 17.5l4-6"/><circle cx="12" cy="17.5" r="1.3" fill="currentColor"/>',
  jack: '<path d="M12 3v4M12 17v4M3 12h4M17 12h4"/><path d="M12 8.5l1.4 2.1 2.1 1.4-2.1 1.4L12 15.5l-1.4-2.1L8.5 12l2.1-1.4z"/>',
  rain: '<path d="M7.5 14.5a4 4 0 0 1-.4-8 5.5 5.5 0 0 1 10.6 1.4 3.6 3.6 0 0 1-.7 6.6z"/><path d="M9 18v2.5M13 17.5V21M17 18v2.5"/>',
  res: '<path d="M2.5 12h3l2-5 3 10 3-8 2 3h6"/><path d="M12 2.8v2.4M19 5l-1.6 1.6M5 5l1.6 1.6"/>',
  resT: '<circle cx="12" cy="13" r="7.5"/><path d="M12 13V8.5M9.5 2.8h5M12 2.8v2.7"/>',
  resR: '<path d="M3 19c4-1 7-5 9-9s4-6 9-7M15 3h6v6"/>',
  hRes: '<circle cx="12" cy="12" r="3"/><path d="M2.5 12h4l2-5 3 10 2-6 1.5 3h6.5"/>',
  hResR: '<path d="M4 18l6-6 3 3 7-8M15 7h5v5"/>',
  /* 3.66 */
  hold: '<path d="M12 21V9M7.5 13.5L12 9l4.5 4.5"/><path d="M5 5.5h14"/>',
  combo: '<path d="M4 18l4-6 3 3 4-8 5 9"/><path d="M4 21h16"/><circle cx="19" cy="6" r="1.4" fill="currentColor"/>',
  gyro: '<ellipse cx="12" cy="12" rx="9" ry="3.6"/><ellipse cx="12" cy="12" rx="3.6" ry="9"/><circle cx="12" cy="12" r="1.3" fill="currentColor"/>',
  chain: '<circle cx="7" cy="8" r="3.6"/><circle cx="17" cy="16" r="3.6"/><path d="M9.8 10.4l4.4 3.2"/>',
  xGift: '<rect x="4" y="9" width="16" height="11" rx="1.5"/><path d="M3 9h18v-2.5H3zM12 6.5V20M12 6.5C10 3 6.5 3.5 7.5 6M12 6.5C14 3 17.5 3.5 16.5 6"/>',
  xHeir: '<path d="M12 3l8 4v5c0 4.5-3.2 7.6-8 9-4.8-1.4-8-4.5-8-9V7z"/><path d="M12 8v7M9.2 11.2c0-1 1.2-1.4 2.8-1.4s2.8.5 2.8 1.5-1.2 1.2-2.8 1.5"/>',
  /* 3.65 PARADOXES */
  xPhase: '<path d="M4 8h11M11 4l4 4-4 4M20 16H9M13 12l-4 4 4 4"/>',
  xZero: '<circle cx="12" cy="14.5" r="5"/><path d="M12 3v5M9.5 5.5L12 3l2.5 2.5"/>',
  xCold: '<path d="M12 3v18M4.2 7.5l15.6 9M19.8 7.5L4.2 16.5"/><path d="M9.5 4.5L12 6.5l2.5-2M9.5 19.5l2.5-2 2.5 2"/>',
  xInt: '<path d="M5 19L19 5"/><circle cx="7" cy="7" r="2.3"/><circle cx="17" cy="17" r="2.3"/>',
  xSing: '<ellipse cx="12" cy="12" rx="9.5" ry="4" transform="rotate(-25 12 12)"/><circle cx="12" cy="12" r="2.3" fill="currentColor"/>',
  xGold: '<path d="M4 18h16M4 18L3 8l5 4 4-7 4 7 5-4-1 10z"/>',
  sdHor: '<circle cx="12" cy="12" r="3"/><ellipse cx="12" cy="12" rx="9" ry="3.5"/>', sdLeap: '<path d="M4 18l5-6 4 3 7-9"/><path d="M15 6h5v5"/>', sdCore: '<circle cx="12" cy="12" r="5"/><path d="M12 3v3M12 18v3M3 12h3M18 12h3"/>', sdDark: '<path d="M20 14.5A8 8 0 1 1 9.5 4a6.5 6.5 0 0 0 10.5 10.5z"/>', sdPulse: '<path d="M3 12h4l2-6 4 12 2-6h6"/>', sdForge: '<path d="M12 3l2.5 6 6 .5-4.6 4 1.5 6L12 16.5 6.6 19.5l1.5-6L3.5 9.5l6-.5z"/>', sdLens: '<circle cx="10" cy="10" r="6"/><path d="M15 15l5 5"/>', sdInf: '<path d="M7 9a3 3 0 1 0 0 6c4 0 6-6 10-6a3 3 0 1 1 0 6c-4 0-6-6-10-6z"/>',
  xZap: '<path d="M7 15a4 4 0 0 1-.4-8 5.5 5.5 0 0 1 10.6 1.4A3.5 3.5 0 0 1 17 15"/><path d="M12.5 11l-2.5 4h3.5l-2 5"/>',
  xWind: '<path d="M3 9h11a3 3 0 1 0-3-3M3 14h15a3 3 0 1 1-3 3M3 19h7"/>',
  /* 3.59 HYPERCHARGE */
  hCoin: '<circle cx="12" cy="12" r="8.5"/><path d="M12.8 6.5l-3.6 6h3.2l-1 5 3.6-6h-3.2z"/>',
  hSpd: '<path d="M5 12l7-7 7 7M5 19l7-7 7 7"/>',
  hKick: '<path d="M4 20L14 10M9 8h7v7M3.5 14.5l3-3"/>',
  hCoast: '<path d="M12 12c-2-3-3.5-4-5.5-4a4 4 0 0 0 0 8c2 0 3.5-1 5.5-4zm0 0c2 3 3.5 4 5.5 4a4 4 0 0 0 0-8c-2 0-3.5 1-5.5 4z"/>',
  hGen: '<circle cx="12" cy="12" r="3"/><circle cx="12" cy="12" r="8.5" stroke-dasharray="3 3"/><path d="M12 2.5v3M12 18.5v3M2.5 12h3M18.5 12h3"/>',
  hCrit: '<path d="M11 3l1.8 5.2 5.2 1.8-5.2 1.8L11 17l-1.8-5.2L4 10l5.2-1.8z"/><path d="M18.5 15v5M16 17.5h5"/>',
  hDisc: '<path d="M3.5 12.5l8.8-8.8H20v7.7l-8.8 8.8z"/><path d="M13.5 8.5l-4 4m0-3.2v3.2h3.2"/>',
  hPres: '<path d="M12 5l2 4.2 4.6.6-3.3 3.2.8 4.6-4.1-2.2-4.1 2.2.8-4.6L5.4 9.8 10 9.2z"/><circle cx="12" cy="12" r="10" opacity=".45"/>'
};

/* ---------- skins: price, colours of the little preview (the real look is in style.css as [data-skin="N"]) ---------- */
/* 3.37: every skin gives its own bonuses while it is the chosen one (b: coin = +x coins, max = +x top speed, kick = +x push power, crit = +x lucky turn chance,
   drag = -x drag (coasts longer), disc = -x prices); the more expensive the skin, the more it gives. 10 skins now. */
const SP_SKINS = [
  {price: 0,         c1: 'currentColor', c2: 'currentColor', bf: 'rgba(0,0,0,.45)', bs: 'currentColor', k: 'skClassic', b: {}},
  {price: 160000,     c1: '#ff3df0', c2: '#2de2ff', bf: '#12041f', bs: '#2de2ff', k: 'skNeon',   b: {coin: 0.08}},
  {price: 970000,    c1: '#8a5a00', c2: '#ffe58a', bf: '#f1c232', bs: '#fff0a0', k: 'skGold',   b: {coin: 0.2, crit: 0.012}},
  {price: 2400000,    c1: '#ffffff', c2: '#6fd0ff', bf: '#d6f6ff', bs: '#ffffff', k: 'skIce',    b: {coin: 0.28, max: 0.08, drag: 0.07}, dia: true},
  {price: 16000000,   c1: '#ffee55', c2: '#d40000', bf: '#ff7a00', bs: '#ffd000', k: 'skLava',   b: {coin: 0.48, max: 0.12, kick: 0.2}},
  {price: 40000000,   c1: '#a86bff', c2: '#38e8ff', bf: '#4a2bd0', bs: '#ffffff', k: 'skGalaxy', b: {coin: 0.8, max: 0.2, kick: 0.2, crit: 0.03, drag: 0.1}},
  {price: 240000000,  c1: '#00ffa6', c2: '#0a7bff', bf: '#00225c', bs: '#00ffa6', k: 'skPlasma', b: {coin: 1.1, max: 0.28, kick: 0.32, crit: 0.048, drag: 0.14, disc: 0.03}},
  {price: 2100000000,  c1: '#ff4d4d', c2: '#4dc3ff', bf: '#ffd93d', bs: '#ffffff', k: 'skRainbow', b: {coin: 1.4, max: 0.4, kick: 0.48, crit: 0.06, drag: 0.2, disc: 0.048}},
  {price: 21000000000, c1: '#3a0a6a', c2: '#b266ff', bf: '#050008', bs: '#b266ff', k: 'skVoid',   b: {coin: 2, max: 0.6, kick: 0.8, crit: 0.09, drag: 0.27, disc: 0.072}},
  {price: 210000000000, c1: '#ffffff', c2: '#ffc93d', bf: '#fff3b8', bs: '#ffffff', k: 'skDivine', b: {coin: 2.8, max: 0.88, kick: 0.98, crit: 0.12, drag: 0.35, disc: 0.12}},
  /* 3.43: EIGHT NEW SKINS. They are added at the END of the list (index 10-17) so every saved skin number keeps its meaning; the SKINS tab shows them sorted by price (SP_SKIN_ORDER). */
  {price: 400000,       c1: '#ff5ca8', c2: '#ffffff', bf: '#ffb3d9', bs: '#ff5ca8', k: 'skCandy',    b: {coin: 0.14}},
  {price: 6300000,      c1: '#b9ffd6', c2: '#2ecc71', bf: '#d8ffe8', bs: '#0a8f45', k: 'skEmerald',  b: {coin: 0.36, max: 0.096, kick: 0.08, drag: 0.084}, dia: true},
  {price: 97000000,     c1: '#ffd1e8', c2: '#ff7ab8', bf: '#fff0f7', bs: '#ff7ab8', k: 'skSakura',   b: {coin: 0.95, max: 0.24, kick: 0.26, crit: 0.036, drag: 0.12, disc: 0.012}},
  {price: 630000000,    c1: '#b6ff00', c2: '#1f6b00', bf: '#0b2a00', bs: '#b6ff00', k: 'skToxic',    b: {coin: 1.2, max: 0.34, kick: 0.4, crit: 0.054, drag: 0.17, disc: 0.039}},
  {price: 6300000000,   c1: '#5ee7ff', c2: '#0a3d91', bf: '#04204f', bs: '#aef0ff', k: 'skOcean',    b: {coin: 1.6, max: 0.48, kick: 0.64, crit: 0.072, drag: 0.23, disc: 0.06}},
  {price: 63000000000,  c1: '#4dffb8', c2: '#ff5cd6', bf: '#2a1670', bs: '#7a5cff', k: 'skAurora',   b: {coin: 2.3, max: 0.76, kick: 0.89, crit: 0.1, drag: 0.31, disc: 0.096}},
  {price: 840000000000, c1: '#ffffff', c2: '#7de8ff', bf: '#ffd6f7', bs: '#ffffff', k: 'skEternity', b: {coin: 3.6, max: 1.1, kick: 1.2, crit: 0.15, drag: 0.39, disc: 0.16}},
  {price: 4000000000000,  c1: '#ffcf40', c2: '#ff8a00', bf: '#000000', bs: '#ffd34d', k: 'skEclipse',  b: {coin: 5.1, max: 1.3, kick: 1.5, crit: 0.18, drag: 0.43, disc: 0.19}},
  /* 3.45: EIGHT VERY EXPENSIVE SKINS (index 18-25, appended at the end so saved skin numbers keep their meaning). Prices stay below SP_COIN_CAP (1e15). */
  {price: 13000000000000,    c1: '#ff6ad5', c2: '#7a5cff', bf: '#12064a', bs: '#ffb3f2', k: 'skNebula',    b: {coin: 7.2, max: 1.5, kick: 1.8, crit: 0.21, drag: 0.46, disc: 0.23}},
  {price: 40000000000000,   c1: '#fff7a0', c2: '#ff3d00', bf: '#ffb300', bs: '#fff3a0', k: 'skSolar',     b: {coin: 9.8, max: 1.7, kick: 2.1, crit: 0.24, drag: 0.49, disc: 0.26}},
  {price: 110000000000000,   c1: '#ffffff', c2: '#0a5cff', bf: '#7df3ff', bs: '#ffffff', k: 'skQuasar',    b: {coin: 12, max: 1.8, kick: 2.3, crit: 0.27, drag: 0.5, disc: 0.26}},
  {price: 260000000000000,  c1: '#ffffff', c2: '#c24dff', bf: '#ffffff', bs: '#ffd93d', k: 'skPrism',     b: {coin: 16, max: 2, kick: 2.6, crit: 0.3, drag: 0.53, disc: 0.29}, dia: true},
  {price: 530000000000000,  c1: '#000000', c2: '#ff7a00', bf: '#000000', bs: '#ff8a1f', k: 'skBlackhole', b: {coin: 18, max: 2.1, kick: 2.8, crit: 0.3, drag: 0.55, disc: 0.3}},
  {price: 1100000000000000, c1: '#ffffff', c2: '#5c6bff', bf: '#ff5c5c', bs: '#ffffff', k: 'skSupernova', b: {coin: 23, max: 2.3, kick: 3.1, crit: 0.3, drag: 0.57, disc: 0.32}},
  {price: 1700000000000000, c1: '#9fe8ff', c2: '#4a5cff', bf: '#05021f', bs: '#aef0ff', k: 'skCosmos',    b: {coin: 29, max: 2.5, kick: 3.6, crit: 0.3, drag: 0.59, disc: 0.35}},
  {price: 2400000000000000, c1: '#ffffff', c2: '#ff5cd6', bf: '#ffd34d', bs: '#ffffff', k: 'skOmega',     b: {coin: 34, max: 2.8, kick: 4, crit: 0.3, drag: 0.6, disc: 0.37}},
  /* 3.56: FOUR COOLER (PC fan) SKINS, index 26-29 (fan: true = blades instead of legs with balls, the look is in style.css) */
  {price: 3200000,          c1: '#cfd8e3', c2: '#5b6b80', bf: '#2a313b', bs: '#9fb0c4', k: 'skFan',    fan: true, b: {coin: 0.32, max: 0.08, kick: 0.064}},
  {price: 120000000,         c1: '#ff3df0', c2: '#2de2ff', bf: '#10101a', bs: '#2de2ff', k: 'skFanRgb', fan: true, b: {coin: 1, max: 0.26, kick: 0.28, crit: 0.042, drag: 0.13, disc: 0.018}},
  {price: 5300000000,       c1: '#aef0ff', c2: '#0a7bff', bf: '#04204f', bs: '#5ee7ff', k: 'skFanLiq', fan: true, b: {coin: 1.7, max: 0.52, kick: 0.68, crit: 0.072, drag: 0.24, disc: 0.06}},
  {price: 790000000000000,  c1: '#e8eef5', c2: '#ff7a00', bf: '#15181d', bs: '#ff8a1f', k: 'skFanJet', fan: true, rd: true, b: {coin: 20, max: 2.2, kick: 2.9, crit: 0.3, drag: 0.55, disc: 0.31}},
  /* 3.58: SIXTEEN NEW COOLERS (index 30-45, the look is in style.css) + TWO SPECIAL ones (46, 47: given for an achievement, cannot be bought; special = eternal) */
  {price: 1900000, c1: '#ffffff', c2: '#ffd21f', bf: '#0f1a12', bs: '#3f8f3a', k: 'skFanDaisy', fan: true, rd: true, b: {coin: 0.24, max: 0.064, kick: 0.048, drag: 0.056}},
  {price: 9700000, c1: '#ffcf5a', c2: '#e8452c', bf: '#2a1608', bs: '#d9822b', k: 'skFanPizza', fan: true, rd: true, b: {coin: 0.4, max: 0.096, kick: 0.096}},
  {price: 24000000, c1: '#c98a4b', c2: '#e0b040', bf: '#1a1008', bs: '#b8860b', k: 'skFanWood', fan: true, rd: true, b: {coin: 0.6, max: 0.12, kick: 0.14, crit: 0.018, drag: 0.07}},
  {price: 74000000, c1: '#e1e6ee', c2: '#6a7584', bf: '#1a2029', bs: '#aab4c0', k: 'skFanGear', fan: true, rd: true, b: {coin: 0.91, max: 0.21, kick: 0.24, crit: 0.03, drag: 0.1, disc: 0.012}},
  {price: 320000000, c1: '#3b4a66', c2: '#7fa0ff', bf: '#0a0e18', bs: '#46557a', k: 'skFanStealth', fan: true, b: {coin: 1.1, max: 0.3, kick: 0.36, crit: 0.048, drag: 0.15, disc: 0.03}},
  {price: 1100000000, c1: '#ffe14d', c2: '#a8651f', bf: '#0d1708', bs: '#3f8f3a', k: 'skFanSun', fan: true, rd: true, b: {coin: 1.3, max: 0.37, kick: 0.48, crit: 0.06, drag: 0.18, disc: 0.042}},
  {price: 3800000000, c1: '#f2f5fa', c2: '#8d98a8', bf: '#1c0b0e', bs: '#d9414f', k: 'skFanStar', fan: true, rd: true, b: {coin: 1.6, max: 0.46, kick: 0.6, crit: 0.066, drag: 0.22, disc: 0.054}},
  {price: 12000000000, c1: '#ffd34d', c2: '#2a2418', bf: '#0a0905', bs: '#ffc928', k: 'skFanBlackGold', fan: true, b: {coin: 1.8, max: 0.56, kick: 0.76, crit: 0.078, drag: 0.25, disc: 0.066}},
  {price: 42000000000, c1: '#ffffff', c2: '#7fd8ff', bf: '#061a2b', bs: '#9fe6ff', k: 'skFanSnow', fan: true, rd: true, b: {coin: 2.1, max: 0.7, kick: 0.88, crit: 0.096, drag: 0.29, disc: 0.09}},
  {price: 120000000000, c1: '#e8edf3', c2: '#5b6470', bf: '#14171c', bs: '#7d8590', k: 'skFanTurbine', fan: true, rd: true, b: {coin: 2.5, max: 0.82, kick: 0.95, crit: 0.11, drag: 0.33, disc: 0.11}},
  {price: 530000000000, c1: '#f1dca0', c2: '#caa24a', bf: '#15110a', bs: '#d9c288', k: 'skFanOrbit', fan: true, rd: true, b: {coin: 3.2, max: 0.98, kick: 1.1, crit: 0.14, drag: 0.37, disc: 0.14}},
  {price: 1700000000000, c1: '#ff9a4d', c2: '#8a3d12', bf: '#1c0f06', bs: '#ff8a1f', k: 'skFanCopper', fan: true, rd: true, b: {coin: 4.2, max: 1.2, kick: 1.4, crit: 0.16, drag: 0.41, disc: 0.17}},
  {price: 7900000000000, c1: '#ffffff', c2: '#6ec8ff', bf: '#0a2438', bs: '#cfeeff', k: 'skFanCryo', fan: true, b: {coin: 5.9, max: 1.4, kick: 1.7, crit: 0.19, drag: 0.45, disc: 0.21}},
  {price: 32000000000000, c1: '#ffc2e0', c2: '#ff5cae', bf: '#2a0c1c', bs: '#ff7ab8', k: 'skFanLotus', fan: true, rd: true, b: {coin: 8.4, max: 1.6, kick: 2, crit: 0.23, drag: 0.48, disc: 0.25}},
  {price: 180000000000000, c1: '#ffe27a', c2: '#e0a000', bf: '#2a0a0a', bs: '#ffcf40', k: 'skFanRuby', fan: true, b: {coin: 14, max: 1.9, kick: 2.4, crit: 0.28, drag: 0.52, disc: 0.28}},
  {price: 1300000000000000, c1: '#b266ff', c2: '#3a0a6a', bf: '#0a0314', bs: '#a14dff', k: 'skFanAmethyst', fan: true, b: {coin: 25, max: 2.4, kick: 3.3, crit: 0.3, drag: 0.57, disc: 0.34}},
  {price: 0, c1: '#ffe27a', c2: '#ff3d00', bf: '#1a0500', bs: '#ffb300', k: 'skFanPhoenix', fan: true, rd: true, ach: {k: 'pres', n: 10}, b: {coin: 7.4, max: 1.365, kick: 1.65, crit: 0.192, drag: 0.417, disc: 0.21}},
  {price: 0, c1: '#d8f4ff', c2: '#00e0ff', bf: '#02121c', bs: '#7df3ff', k: 'skFanEngine', fan: true, rd: true, ach: {k: 'tot', n: 10000000}, b: {coin: 6.2, max: 1.281, kick: 1.551, crit: 0.175, drag: 0.407, disc: 0.193}},
  /* 3.7: TWO MORE ETERNAL (special) skins, index 48 and 49: a TOWER COOLER (5 prestiges) and an AIR CONDITIONER (3M turns of all time). They are given for the goal, cannot be bought and a prestige does not take them. */
  {price: 0, c1: '#eef3f9', c2: '#00d4ff', bf: '#0e141c', bs: '#d98a4a', k: 'skFanTower', fan: true, ach: {k: 'pres', n: 5}, b: {coin: 3.8, max: 1.02, kick: 1.14, crit: 0.138, drag: 0.357, disc: 0.147}},
  {price: 0, c1: '#ffffff', c2: '#8fdcff', bf: '#dfe9f2', bs: '#9fb2c4', k: 'skAC', fan: true, ac: true, ach: {k: 'tot', n: 3000000}, b: {coin: 4.4, max: 1.1, kick: 1.28, crit: 0.148, drag: 0.373, disc: 0.157}}
];
/* 3.79: FOURTEEN NEW SPECIAL (eternal) skins, index 50-63. Given for an achievement (see the ACHIEVEMENTS tab), cannot be bought, a prestige does not take them. Modest bonuses: more to collect, not more power.
   ach.bit = the place of the achievement in the saved number ac (one bit each; the first four specials, 46-49, have no bit: their goal is just prestiges / turns and is always known). */
SP_SKINS.push(
  {price: 0, c1: '#d9fff0', c2: '#2dd4a0', bf: '#06201a', bs: '#4fe3b8', k: 'skMint', fan: true, ach: {k: 'pres', n: 1, bit: 0}, b: {coin: 0.5, max: 0.108, kick: 0.171, drag: 0.011}},
  {price: 0, c1: '#7a8497', c2: '#ff7a1a', bf: '#0e1014', bs: '#ff7a1a', k: 'skCoal', fan: true, ach: {k: 'tot', n: 10000, bit: 1}, b: {coin: 0.6, max: 0.108, kick: 0.126, crit: 0.016, drag: 0.063}},
  {price: 0, c1: '#ffe9a3', c2: '#ff9d00', bf: '#2a1700', bs: '#ffbf3a', k: 'skAmber', fan: true, rd: true, ach: {k: 'tot', n: 100000, bit: 2}, b: {coin: 3.4, max: 0.936, kick: 1.035, crit: 0.131, drag: 0.342, disc: 0.135}},
  {price: 0, c1: '#9aa7ff', c2: '#2a2f9e', bf: '#0a0c26', bs: '#6d78ff', k: 'skIndigo', fan: true, ach: {k: 'pres', n: 2, bit: 3}, b: {coin: 1.7, max: 0.468, kick: 0.612, crit: 0.065, drag: 0.216, disc: 0.054}},
  {price: 0, c1: '#f0e1ff', c2: '#a67cff', bf: '#1a1030', bs: '#c3a0ff', k: 'skLavender', fan: true, rd: true, ach: {k: 'pres', n: 3, bit: 4}, b: {coin: 2.1, max: 0.63, kick: 0.792, crit: 0.086, drag: 0.261, disc: 0.081}},
  {price: 0, c1: '#fffbb0', c2: '#ffe11a', bf: '#2a2600', bs: '#fff06a', k: 'skLemon', fan: true, rd: true, ach: {k: 'coin', n: 100000, bit: 5}, b: {coin: 1.1, max: 0.27, kick: 0.324, crit: 0.043, drag: 0.135, disc: 0.027}},
  {price: 0, c1: '#ffd1c4', c2: '#ff6b57', bf: '#2a0f0b', bs: '#ff8f7e', k: 'skCoral', fan: true, rd: true, ach: {k: 'coin', n: 10000000, bit: 6}, b: {coin: 3, max: 0.837, kick: 0.936, crit: 0.117, drag: 0.324, disc: 0.117}},
  {price: 0, c1: '#c6fff6', c2: '#00bfae', bf: '#032622', bs: '#4df0dc', k: 'skTurq', fan: true, ach: {k: 'coin', n: 1000000000, bit: 7}, b: {coin: 5.6, max: 1.226, kick: 1.462, crit: 0.168, drag: 0.398, disc: 0.182}},
  {price: 0, c1: '#8aa2d6', c2: '#1a2a55', bf: '#05070f', bs: '#5b78c4', k: 'skMidnight', fan: true, ach: {k: 'mini', n: 2, bit: 8}, b: {coin: 2.7, max: 0.774, kick: 0.873, crit: 0.105, drag: 0.309, disc: 0.105}},
  {price: 0, c1: '#f2f2f2', c2: '#d4af37', bf: '#1a1608', bs: '#e6c64a', k: 'skGilded', fan: true, ach: {k: 'skins', n: 6, bit: 9}, b: {coin: 5, max: 1.16, kick: 1.34, crit: 0.16, drag: 0.385, disc: 0.169}},
  {price: 0, c1: '#ffffff', c2: '#ffe600', bf: '#14120a', bs: '#fff27a', k: 'skBolt', fan: true, ach: {k: 'max', n: 1, bit: 10}, b: {coin: 1.4, max: 0.36, kick: 0.432, crit: 0.054, drag: 0.18, disc: 0.043}},
  {price: 0, c1: '#e8f7e4', c2: '#7fbf7a', bf: '#0f1a0e', bs: '#a4d6a0', k: 'skZen', fan: true, rd: true, ach: {k: 'ups', n: 10, bit: 11}, b: {coin: 0.7, max: 0.144, kick: 0.153, crit: 0.022, drag: 0.076}},
  {price: 0, c1: '#ffd6ff', c2: '#c23dff', bf: '#150220', bs: '#e27aff', k: 'skHyperion', fan: true, ach: {k: 'hy', n: 3, bit: 12}, b: {coin: 6.8, max: 1.322, kick: 1.592, crit: 0.183, drag: 0.411, disc: 0.201}},
  {price: 0, c1: '#fff6d0', c2: '#ffb300', bf: '#1a1100', bs: '#ffe27a', k: 'skLegend', fan: true, ach: {k: 'tot', n: 25000000, bit: 13}, b: {coin: 9.5, max: 1.511, kick: 1.871, crit: 0.214, drag: 0.439, disc: 0.232}}
);
/* 3.81: FOUR STRONGER ETERNAL skins, index 64-67 (bits 25-28 of ac). Titan: 25 prestiges, Zenith: 500M turns of all time, Singularity: 100T coins held, Absolute: every other achievement. All of them stay weaker than Omega (coins +34).
   3.81 CALIBRATION of the eternal skins: the coin bonus grows with the difficulty of the goal (so the order in the tabs goes from easy to hard) and every other bonus is 90 percent of what a BOUGHT skin with the same coin bonus gives. */
SP_SKINS.push(
  {price: 0, c1: '#f0f3f7', c2: '#7c8796', bf: '#0f1217', bs: '#c4cfdb', k: 'skTitan', fan: true, ach: {k: 'pres', n: 25, bit: 25}, b: {coin: 11, max: 1.579, kick: 1.988, crit: 0.231, drag: 0.446, disc: 0.234}},
  {price: 0, c1: '#ffffff', c2: '#4db8ff', bf: '#06182e', bs: '#9fe0ff', k: 'skZenith', fan: true, rd: true, ach: {k: 'tot', n: 500000000, bit: 26}, b: {coin: 14, max: 1.71, kick: 2.16, crit: 0.252, drag: 0.468, disc: 0.252}},
  {price: 0, c1: '#000000', c2: '#a14dff', bf: '#000000', bs: '#d9a6ff', k: 'skSingularity', fan: true, rd: true, ach: {k: 'coin', n: 100000000000000, bit: 27}, b: {coin: 17, max: 1.845, kick: 2.43, crit: 0.27, drag: 0.486, disc: 0.266}},
  {price: 0, c1: '#ffffff', c2: '#ff5cd6', bf: '#1a0a2e', bs: '#ffe27a', k: 'skAbsolute', fan: true, ach: {k: 'ach', n: 0, bit: 28}, b: {coin: 22, max: 2.04, kick: 2.73, crit: 0.27, drag: 0.507, disc: 0.285}}
);

SP_SKINS.push(   /* 3.86: SIX SINGULARITY skins (index 68-73, bits 29-34 of ac). Goals: comets caught, stardust earned, singularity levels, maxed upgrades. All stay weaker than Absolute */
  {price: 0, c1: '#ffffff', c2: '#5ad7ff', bf: '#04141f', bs: '#9fe8ff', k: 'skSgComet', fan: true, ach: {k: 'sdl', n: 6, bit: 29}, b: {coin: 12, max: 1.623, kick: 2.062, crit: 0.238, drag: 0.453, disc: 0.239}},
  {price: 0, c1: '#fff6d8', c2: '#e0b45a', bf: '#1a1204', bs: '#ffe6a0', k: 'skSgDust', fan: true, ach: {k: 'sde', n: 10000, bit: 30}, b: {coin: 13, max: 1.668, kick: 2.135, crit: 0.244, drag: 0.459, disc: 0.245}},
  {price: 0, c1: '#ffd29a', c2: '#ff6a1f', bf: '#120400', bs: '#ffb06a', k: 'skSgHorizon', fan: true, ach: {k: 'sdl', n: 20, bit: 31}, b: {coin: 15, max: 1.756, kick: 2.283, crit: 0.257, drag: 0.473, disc: 0.255}},
  {price: 0, c1: '#ffffff', c2: '#3dd6ff', bf: '#02101c', bs: '#bff3ff', k: 'skSgPulsar', fan: true, ach: {k: 'sdm', n: 2, bit: 32}, b: {coin: 16, max: 1.800, kick: 2.357, crit: 0.264, drag: 0.479, disc: 0.261}},
  {price: 0, c1: '#1a0d33', c2: '#7a3dff', bf: '#08031a', bs: '#c9a8ff', k: 'skSgDark', fan: true, ach: {k: 'sde', n: 40000, bit: 33}, b: {coin: 18, max: 1.889, kick: 2.504, crit: 0.270, drag: 0.493, disc: 0.271}},
  {price: 0, c1: '#ffffff', c2: '#ff8cf0', bf: '#14081f', bs: '#ffd6fa', k: 'skSgOmega', fan: true, ach: {k: 'sdl', n: 120, bit: 34}, b: {coin: 20, max: 1.978, kick: 2.651, crit: 0.270, drag: 0.506, disc: 0.282}}
);
const SP_MASK_BITS = 52;   // 3.79: only skins 0-51 can have a bit in the saved number skins; the newer special skins are owned through their achievement (bit in ac)
const SP_SKIN_MASK = Math.pow(2, Math.min(SP_MASK_BITS, SP_SKINS.length)) - 1;   // 3.57: NOT a 32-bit mask any more (the skins passed 31): plain numbers, bit i = Math.pow(2, i); up to 52 skins fit in one saved number
const spBit = i => Math.pow(2, i);
const spHasBit = (m, i) => Math.floor((m || 0) / spBit(i)) % 2 === 1;
/* 3.57 RARITY: 0 common, 1 rare, 2 epic, 3 legendary, 4 mythic (by price), 5 special (given for an achievement, cannot be bought). 3.6: ONLY the special skins are ETERNAL (not lost by a prestige); the mythic ones are reset like all the others. */
const SP_RAR_COL = ['#9aa7b5', '#4da3ff', '#b36bff', '#ffb830', '#ff4d6d', '#2dffb0'], SP_RAR_KEYS = ['rCommon', 'rRare', 'rEpic', 'rLegend', 'rMythic', 'rSpecial'];
const spRarOf = s => s.ach ? 5 : s.price < 7.9e6 ? 0 : s.price <= 7.9e8 ? 1 : s.price <= 2.1e11 ? 2 : s.price < 7.9e13 ? 3 : 4;   // 3.7: prices and thresholds x0.53 in total (same rarities)
//   // 3.6: thresholds moved with the new prices (same skins in the same rarity as before)
SP_SKINS.forEach(s => { if (s.b.max) s.b.res = Math.round(s.b.max * 50) / 100; });   // 3.64: every skin that adds top speed adds HALF of it to the resonance bonus (Omega: top speed +280%, resonance bonus +140%)
SP_SKINS.forEach(s => { s.r = spRarOf(s); s.eter = s.r >= 5; });   // 3.6: ONLY the special (achievement) skins are eternal; mythic ones are reset by a prestige like all the others
const spAchOk = (P, s) => !!s.ach && (s.ach.bit !== undefined ? spHasBit(P.ac, s.ach.bit) : (s.ach.k === 'pres' ? spPres(P) : (P.tot || 0)) >= s.ach.n);
/* 3.8: DESKTOP THEMES. Each one is the reward of an achievement (like the special skins) but it changes the WHOLE desktop: its own colours (bg, text, accent, warm, panel) and an animated background (fx, the look is in style.css as
   body[data-fx="..."]). A done theme is chosen in Edit -> STYLE -> COLOURS (the cards at the bottom) and stays forever. ach.bit = the bit in the saved number ac (bits 0-13 are the special skins of 3.79). The ORDER is the number
   saved in the settings (state.dtheme = number + 1, 0 = none): only append new themes. The 'ach' goal counts every OTHER achievement (skins and themes), its n is filled in below. */
const SP_DT = [
  {k: 'dtDawn',    fx: 'dawn',    ach: {k: 'ups',  n: 20,        bit: 14}, pal: {bg: '#3b2c45', text: '#fff1e8', accent: '#ffb48a', warm: '#ff8fa3', panel: '#170f1c'}},
  {k: 'dtAurora',  fx: 'aurora',  ach: {k: 'tot',  n: 50000,     bit: 15}, pal: {bg: '#0c1f2c', text: '#e6fff6', accent: '#4dffc3', warm: '#b78bff', panel: '#050f17'}},
  {k: 'dtStars',   fx: 'stars',   ach: {k: 'coin', n: 5000000,   bit: 16}, pal: {bg: '#070b1f', text: '#e8ecff', accent: '#9db4ff', warm: '#ffd98a', panel: '#03050f'}},
  {k: 'dtMatrix',  fx: 'matrix',  ach: {k: 'gad',  n: 10,        bit: 17}, pal: {bg: '#04120a', text: '#d5ffe4', accent: '#2dff7a', warm: '#a6ff00', panel: '#020a05'}},
  {k: 'dtSynth',   fx: 'synth',   ach: {k: 'pres', n: 2,         bit: 18}, pal: {bg: '#1a0b33', text: '#ffe9ff', accent: '#ff4fd8', warm: '#37e8ff', panel: '#0b0418'}},
  {k: 'dtMagma',   fx: 'magma',   ach: {k: 'tot',  n: 500000,    bit: 19}, pal: {bg: '#240a07', text: '#fff0e0', accent: '#ff6a2a', warm: '#ffc233', panel: '#0f0302'}},
  {k: 'dtDeep',    fx: 'deep',    ach: {k: 'px',   n: 6,         bit: 20}, pal: {bg: '#021a2b', text: '#dff6ff', accent: '#35c8ff', warm: '#7affd9', panel: '#010c15'}},
  {k: 'dtCyber',   fx: 'cyber',   ach: {k: 'hy',   n: 8,         bit: 21}, pal: {bg: '#12081f', text: '#f3ecff', accent: '#ffe600', warm: '#ff2d95', panel: '#08030f'}},
  {k: 'dtRoyal',   fx: 'royal',   ach: {k: 'coin', n: 1e9,       bit: 22}, pal: {bg: '#1c1405', text: '#fff6dc', accent: '#ffcf40', warm: '#ff9d2e', panel: '#0b0702'}},
  {k: 'dtCrystal', fx: 'crystal', ach: {k: 'skins', n: 10,       bit: 23}, pal: {bg: '#102a3a', text: '#eefaff', accent: '#8fe9ff', warm: '#d9b8ff', panel: '#06141d'}},
  {k: 'dtEternal', fx: 'eternal', ach: {k: 'ach',  n: 0,         bit: 24}, pal: {bg: '#0b0b16', text: '#ffffff', accent: '#ffd6ff', warm: '#9ff0ff', panel: '#05050c'}},
  /* 3.86: EIGHT SPACE WALLPAPERS (bits 35-42), the goals are about the singularity */
  {k: 'dtSgNebula', fx: 'sgnebula', ach: {k: 'sde', n: 2000, bit: 35}, pal: {bg: '#0a0720', text: '#f3ecff', accent: '#ff7ac8', warm: '#7aa8ff', panel: '#05030f'}},
  {k: 'dtSgGalaxy', fx: 'sggalaxy', ach: {k: 'sde', n: 200, bit: 36}, pal: {bg: '#070a1c', text: '#eaf0ff', accent: '#8fa8ff', warm: '#ffd98a', panel: '#03050f'}},
  {k: 'dtSgRings', fx: 'sgrings', ach: {k: 'sdl', n: 8, bit: 37}, pal: {bg: '#0a0c1f', text: '#fff1e0', accent: '#ffb36b', warm: '#ffe3b8', panel: '#04050e'}},
  {k: 'dtSgMeteor', fx: 'sgmeteor', ach: {k: 'sdl', n: 8, bit: 38}, pal: {bg: '#050818', text: '#eef3ff', accent: '#9fc2ff', warm: '#ffffff', panel: '#02040c'}},
  {k: 'dtSgHole', fx: 'sghole', ach: {k: 'sdl', n: 25, bit: 39}, pal: {bg: '#050408', text: '#fff0de', accent: '#ff9a3c', warm: '#ffe2a8', panel: '#020104'}},
  {k: 'dtSgNova', fx: 'sgnova', ach: {k: 'sde', n: 20000, bit: 40}, pal: {bg: '#0d040c', text: '#fff0e6', accent: '#ff6a8a', warm: '#ffd27a', panel: '#060106'}},
  {k: 'dtSgPulsar', fx: 'sgpulsar', ach: {k: 'sdm', n: 2, bit: 41}, pal: {bg: '#040a1c', text: '#e6f6ff', accent: '#6fd8ff', warm: '#b9ecff', panel: '#02060f'}},
  {k: 'dtSgMilky', fx: 'sgmilky', ach: {k: 'sdl', n: 60, bit: 42}, pal: {bg: '#060711', text: '#f4f0ff', accent: '#b9a8ff', warm: '#ffe9c4', panel: '#030309'}}
];
/* 3.79 ACHIEVEMENTS. Every special skin is the reward of one achievement (name, goal, reward). kinds: pres / tot (turns of all time) / coin (coins held at some moment) / mini (minis owned) / skins (skins owned) /
   max (reached the top speed) / afk (AUTO-SPIN switched on) / hy (hypercharge levels). The old four (no bit) are always computed from prestiges / turns; the others are remembered in the bit ac, so they stay done
   even if the coins are spent later. spAchScan() is called a few times a second by the pages. */
function spAchProg(P, s) {   // the current value of the goal
  const a = s.ach;
  switch (a.k) {
    case 'pres': return spPres(P);
    case 'tot': return P.tot || 0;
    case 'coin': return P.coins || 0;
    case 'mini': return spMiniOwned(P);
    case 'skins': return SP_SKINS.reduce((c, x, i) => c + (spOwns(P, i) ? 1 : 0), 0);
    case 'afk': return spAfkOn(P) ? 1 : 0;
    case 'hy': return SP_HY.reduce((c, u, i) => c + spHyLv(P.hy, i), 0);
    case 'ups': return SP_UPS_SHOWN.reduce((c, u) => c + spLv(P, u), 0);   // 3.8: levels of all the ordinary upgrades together
    case 'gad': return SP_GADS_SHOWN.reduce((c, u) => c + spLv(P, u), 0);   // 3.8: levels of all the gadgets together
    case 'px': return SP_PX.reduce((c, u, i) => c + spPxLv(P.px, i), 0);   // 3.8: levels of all the paradoxes together
    case 'sdl': return SP_SD.reduce((c, u, i) => c + spSdLv(P, i), 0);   // 3.86: levels of all the singularity / pulsar upgrades together
    case 'cm': return P.cm || 0;                                          // comets caught
    case 'sde': return Math.max(P.sde || 0, (P.sd || 0) + spSdSpent(P));  // all the stardust ever earned (old saves: held + spent)
    case 'sdm': return SP_SD.filter((u, i) => spSdLv(P, i) >= u.cap).length;   // upgrades at the top level
    case 'ach': return spAchCountPlain(P);   // 3.8: how many of the other achievements are done
    default: return 0;
  }
}
function spAchMet(P, s, w) { return s.ach.k === 'max' ? (w > 0 && w >= spMaxW(P) * 0.98) : spAchProg(P, s) >= s.ach.n; }
SP_SKINS.slice(68, 74).forEach(s => { s.sg = true; s.b = {max: s.b.max, kick: s.b.kick, drag: s.b.drag}; });   // only speed, push power and drag of the cosmic skins work inside the singularity   // 3.88: the six cosmic skins belong to the SINGULARITY
const SP_ACH_ORDER = SP_SKINS.map((s, i) => i).filter(i => SP_SKINS[i].ach && !SP_SKINS[i].sg).sort((a, b) => (SP_SKINS[a].b.coin || 0) - (SP_SKINS[b].b.coin || 0) || a - b);   // the achievements from EASY to HARD (3.81: the coin bonus grows with the difficulty of the goal)
/* 3.8: the goal 'ach' = "finish all the OTHER achievements" (skins and desktop themes whose goal is not 'ach' too) */
SP_DT.forEach(d => { if (/^(cm|sde|sdl|sdm)$/.test(d.ach.k)) d.sg = true; });   // 3.88: the space wallpapers belong to the SINGULARITY
const SP_SG_ORDER = SP_SKINS.map((s, i) => i).filter(i => SP_SKINS[i].sg);
const SP_SGDT = SP_DT.filter(d => d.sg), SP_NDT = SP_DT.filter(d => !d.sg);
const spSgAchDone = P => SP_SG_ORDER.filter(i => spOwns(P, i)).length + SP_DT.filter((d, j) => d.sg && spDtOwn(P, j)).length;
const SP_SG_TOTAL = SP_SG_ORDER.length + SP_SGDT.length;
const spAchPlain = () => SP_ACH_ORDER.map(i => SP_SKINS[i]).concat(SP_NDT).filter(x => x.ach.k !== 'ach');
function spAchCountPlain(P) { return SP_ACH_ORDER.filter(i => SP_SKINS[i].ach.k !== 'ach' && spOwns(P, i)).length + SP_DT.filter((d, j) => !d.sg && d.ach.k !== 'ach' && spDtOwn(P, j)).length; }
SP_ACH_ORDER.map(i => SP_SKINS[i]).concat(SP_DT).forEach(x => { if (x.ach.k === 'ach') x.ach.n = spAchPlain().length; });
const SP_ACH_TOTAL = SP_ACH_ORDER.length + SP_DT.filter(d => !d.sg).length;   // 3.8: all the achievements
function spAchScan(P, w) {   // returns the skin numbers that were just earned (their bit is set here; the caller shows a message and saves)
  const got = [];
  SP_ACH_ORDER.concat(SP_SG_ORDER).forEach(i => { const s = SP_SKINS[i]; if (s.ach.bit === undefined || spHasBit(P.ac, s.ach.bit)) return; if (spAchMet(P, s, w)) { P.ac = (P.ac || 0) + spBit(s.ach.bit); got.push(i); } });
  SP_DT.forEach((d, j) => { if (spHasBit(P.ac, d.ach.bit)) return; if (spAchMet(P, d, w)) { P.ac = (P.ac || 0) + spBit(d.ach.bit); got.push(1000 + j); } });   // 3.8: the DESKTOP THEMES (1000 + number of the theme)
  if (typeof spChScan === 'function') spChScan(P).forEach(id => got.push(2000 + id));   // 3.97: CHALLENGES (2000 + number)
  return got;
}
/* 3.8: the message for a finished achievement (i < 1000: a skin, i >= 1000: a desktop theme) */
const spAchMsg = i => i >= 3000 ? spS2Msg() : i >= 2000 ? spChMsg(i - 2000) : i >= 1000 ? spx('achDoneMsgT', {a: spx('an' + SP_DT[i - 1000].k), s: spx(SP_DT[i - 1000].k)}) : spx('achDoneMsg', {a: spx('an' + SP_SKINS[i].k), s: spx(SP_SKINS[i].k)});
const spDtOwn = (P, j) => !!SP_DT[j] && spHasBit(P && P.ac, SP_DT[j].ach.bit);   // 3.8: is the desktop theme j (0-based) earned
const spAchDone = P => SP_ACH_ORDER.filter(i => spOwns(P, i)).length + SP_DT.filter((d, j) => !d.sg && spDtOwn(P, j)).length;   // 3.8: skins + desktop themes   // 3.57: the condition of an achievement skin (prestiges made / turns of all time)
const spOwns = (P, i) => { const s = SP_SKINS[i]; return !!s && (spHasBit(P.skins, i) || spAchOk(P, s)); };
const spKeepMask = P => SP_SKINS.reduce((m, s, i) => m + (i > 0 && i < SP_MASK_BITS && s.eter && spHasBit(P.skins, i) ? spBit(i) : 0), 1);   // 3.57: the skins that survive a prestige
const spOrdKey = i => SP_SKINS[i].ach ? Infinity : SP_SKINS[i].price;   // 3.58: the special (achievement) skins go to the very end of the list
const SP_SKIN_ORDER = SP_SKINS.map((s, i) => i).sort((a, b) => (spOrdKey(a) === spOrdKey(b) ? 0 : spOrdKey(a) < spOrdKey(b) ? -1 : 1) || ((SP_SKINS[a].ach ? SP_SKINS[a].b.coin || 0 : 0) - (SP_SKINS[b].ach ? SP_SKINS[b].b.coin || 0 : 0)) || a - b);   // 3.81: the special skins stay at the end, from the smallest coin bonus (easiest goal) to the biggest   // 3.43: the order of the cards on screen (cheapest first)
const SP_BN_KEYS = ['coin', 'max', 'kick', 'crit', 'drag', 'disc', 'res'];   // 3.64: + res (the resonance bonus)   // the bonus kinds a skin can have, in the order they are listed

/* ---------- formulas (P = the spinner object: state.spinner on the main page) ---------- */
const spPres = P => (P && P.pres) || 0;                                          // 3.36: prestiges made
/* 3.38: the bonus of every prestige depends on its price step (a step = 2 prestiges): the first two give x1, the next two x1.25, then x1.5 ... spPW(n) = the sum for n prestiges
   (so for n = 1, 2 it is 1, 2 as before; n = 3 -> 3.25, n = 4 -> 4.5, n = 6 -> 7.5 ...) */
const spPW = n => { const q = Math.floor(n / SP_PRES_DOUBLE), r = n - q * SP_PRES_DOUBLE; return SP_PRES_DOUBLE * q + SP_PRES_GROW * SP_PRES_DOUBLE * q * (q - 1) / 2 + r * (1 + SP_PRES_GROW * q); };
const spPCoin = n => 1 + SP_PRES_COIN * spPW(n), spPMax = n => 1 + SP_PRES_MAX * spPW(n), spPKick = n => 1 + SP_PRES_KICK * spPW(n);   // 3.36: prestige multipliers
const spPCoast = n => Math.pow(SP_PRES_COAST, spPW(n));                          // drag multiplier (smaller = coasts longer)
const spPDisc = n => 1 - Math.min(.5, SP_PRES_DISC * spPW(n));                   // price multiplier
const spPCrit = n => SP_PRES_CRIT * spPW(n);                                     // extra lucky turn chance
const spPGad = n => Math.max(SP_PRES_GAD_MIN, Math.pow(SP_PRES_GAD, spPW(n)));   // 3.47: timer multiplier of the gadgets (smaller = faster)
const spPGen = n => 1 + SP_PRES_GEN * spPW(n);                                   // 3.47: coin generator / coin rain multiplier
const spPStart = n => Math.round(SP_PRES_START * spPW(n));                       // 3.47: coins you start a run with

/* ---------- 3.52 PRESTIGE POINTS and the TREE: 1 prestige = 1 point; points are spent on the tree (levels are packed into ONE saved number pt, 3 bits per slot);
   a prestige (with the "return points" switch) or an EMPTY prestige returns all spent points. The ORDER of SP_TREE is the slot number: only append new nodes. ---------- */
const SP_PT_BASE = 8, SP_TREE_SLOTS = 16;   // 3.62: the tree is BUFFED: every node is ~50% stronger and the dear nodes are cheaper (old saves stay valid: the points spent can only go down)
const SP_TREE = [   // id, parent (must stand BEFORE its child), branch, price of every level, v = effect per level
  {id: 'tSpd',  par: null,   br: 'speed', c: [1, 1, 1, 1, 2], v: .12},   // top speed
  {id: 'tKick', par: 'tSpd', br: 'speed', c: [1, 1, 1, 1, 2], v: .15},   // push power
  {id: 'tGrip', par: 'tKick', br: 'speed', c: [1, 1, 1],      v: .18},   // holding the centre charges faster
  {id: 'tBear', par: 'tKick', br: 'speed', c: [1, 1, 2],      v: .06},   // less drag and a lower drag limit
  {id: 'tMot',  par: 'tSpd', br: 'speed', c: [1, 1, 1],      v: .22},   // the motor works longer
  /* 3.56: second branch ECONOMY (slots 5-7; nothing new is saved: pt has room for 16 slots) */
  {id: 'tCoin', par: null,    br: 'eco', c: [1, 1, 1, 2, 2], v: .20},   // coins from turns
  {id: 'tDisc', par: 'tCoin', br: 'eco', c: [1, 1, 2],       v: .05},   // cheaper upgrades and gadgets
  {id: 'tGen',  par: 'tCoin', br: 'eco', c: [1, 1, 1, 2],    v: .25},   // coin generator
  /* 3.59: third branch GADGETS (slots 8-11; nothing new is saved: pt has room for 16 slots) */
  {id: 'tGad',   par: null,   br: 'gad', c: [1, 1, 1, 2], v: .22},   // gadget timers run faster (autoclicker, turbo, gold rush)
  {id: 'tAPow',  par: 'tGad', br: 'gad', c: [1, 1, 2],    v: .30},   // the autoclicker pushes harder
  {id: 'tTurbo', par: 'tGad', br: 'gad', c: [1, 1, 1],    v: .30},   // the turbo charge lasts longer
  {id: 'tRush',  par: 'tGad', br: 'gad', c: [1, 1, 2],    v: .22},   // the gold rush lasts longer
  /* 3.64: fourth branch RESONANCE (slots 12-14; pt has room for 16 slots, nothing new is saved) */
  {id: 'tRes',   par: null,   br: 'res', c: [1, 1, 2, 2], v: .20},   // the biggest resonance bonus x(1 + 20% per level)
  {id: 'tResT',  par: 'tRes', br: 'res', c: [1, 1, 1],    v: .12},   // the hold timer -12% per level
  {id: 'tResR',  par: 'tRes', br: 'res', c: [1, 2, 2],    v: .12}    // the ramp -12% per level
];
SP_TREE.forEach(n => { n.max = n.c.length; n.dep = n.par ? SP_TREE.find(x => x.id === n.par).dep + 1 : 0; });
const spTreeLv = (pt, i) => Math.floor((pt || 0) / Math.pow(SP_PT_BASE, i)) % SP_PT_BASE;
const spTL = (P, id) => { const i = SP_TREE.findIndex(n => n.id === id); return i < 0 ? 0 : spTreeLv(P && P.pt, i); };
const spTreeSpentOf = pt => SP_TREE.reduce((s, n, i) => s + n.c.slice(0, spTreeLv(pt, i)).reduce((a, b) => a + b, 0), 0);
const spPoints = P => Math.max(0, spPres(P) - spTreeSpentOf(P.pt));         // free points
function spTreeFix(pres, pt) {   // a broken save: levels above the max or without the parent are cut; more spent than earned = the tree is emptied
  const lv = SP_TREE.map((n, i) => Math.min(n.max, spTreeLv(pt, i)));
  SP_TREE.forEach((n, i) => { if (n.par && !lv[SP_TREE.findIndex(x => x.id === n.par)]) lv[i] = 0; });
  let out = 0, spent = 0; lv.forEach((l, i) => { out += l * Math.pow(SP_PT_BASE, i); spent += SP_TREE[i].c.slice(0, l).reduce((a, b) => a + b, 0); });
  return spent > pres ? 0 : out;
}
function spTreeCan(P, id) {   // 'ok' | 'max' | 'lock' | 'poor'
  const n = SP_TREE.find(x => x.id === id); if (!n) return 'max';
  const l = spTL(P, id); if (l >= n.max) return 'max';
  if (n.par && !spTL(P, n.par)) return 'lock';
  return spPoints(P) >= n.c[l] ? 'ok' : 'poor';
}
function spTreeBuy(P, id) {
  const r = spTreeCan(P, id); if (r !== 'ok') return r;
  const i = SP_TREE.findIndex(x => x.id === id); P.pt = (P.pt || 0) + Math.pow(SP_PT_BASE, i); return 'ok';
}
const spTMax = P => (1 + SP_TREE[0].v * spTL(P, 'tSpd')) * spHSpd(P), spTKick = P => (1 + SP_TREE[1].v * spTL(P, 'tKick')) * spHKick(P), spTGrip = P => 1 + SP_TREE[2].v * spTL(P, 'tGrip');
const spTCoin = P => (1 + SP_TREE.find(n => n.id === 'tCoin').v * spTL(P, 'tCoin')) * spHCoin(P), spTDisc = P => (1 - SP_TREE.find(n => n.id === 'tDisc').v * spTL(P, 'tDisc')) * spHDisc(P), spTGen = P => (1 + SP_TREE.find(n => n.id === 'tGen').v * spTL(P, 'tGen')) * spHGen(P);   // 3.59: the HYPERCHARGE multipliers are folded in here, so every formula that used the tree uses them too
const spTBear = P => (1 - SP_TREE[3].v * spTL(P, 'tBear')) * spHCoast(P), spTMot = P => 1 + SP_TREE[4].v * spTL(P, 'tMot');
/* 3.59 GADGET BRANCH of the tree: P may be missing (then 1 = no bonus) */
const spTv = (P, id) => { const n = SP_TREE.find(x => x.id === id); return n && P ? n.v * spTL(P, id) : 0; };
const spTGadF = P => 1 + spTv(P, 'tGad'), spTAPow = P => 1 + spTv(P, 'tAPow'), spTTurbo = P => 1 + spTv(P, 'tTurbo'), spTRush = P => 1 + spTv(P, 'tRush');

/* ---------- 3.59 HYPERCHARGE: a page of very expensive upgrades (3.61: they are reset by a prestige and by an empty prestige, they are NOT permanent) ----------
   It opens at SP_HY_NEED prestiges. The levels of all eight are packed into ONE saved number hy (5 bits = 32 values per slot, so a cap is at most 31).
   They cost COINS (not discounted by anything), so you save up for them during a run; 3.61: they last until the next prestige (spDoPrestige / spDoEmpty set P.hy = 0; only the full reset and the prestige lose them, nothing else does).
   The ORDER of SP_HY is the slot number: only append new ones. v = effect per level. */
const SP_HY_NEED = 2, SP_HY_BASE = 32;   // 3.62: HYPERCHARGE is MUCH CHEAPER (first levels ~25x, the whole set ~260x: from ~1e16 instead of ~2.6e18); the effects are unchanged   // 3.6: opens at 2 prestiges (was 10); the prices below are x2 and the effects smaller
const SP_HY = [
  {id: 'hCoin',  base: 400e9,  grow: 1.45, cap: 20, v: .15},   // all coins x(1 + 15% per level)                       (max x4)
  {id: 'hSpd',   base: 650e9,  grow: 1.50, cap: 15, v: .07},   // top speed +7% per level                               (max x2.05)
  {id: 'hKick',  base: 500e9,  grow: 1.50, cap: 15, v: .10},   // push power +10% per level                             (max x2.5)
  {id: 'hCoast', base: 1.2e12, grow: 1.55, cap: 10, v: .02},   // drag -2% per level (and its floor)                    (max -20%)
  {id: 'hGen',   base: 550e9,  grow: 1.45, cap: 20, v: .30},   // coin generator +30% per level                         (max x7)
  {id: 'hCrit',  base: 1e12,   grow: 1.55, cap: 15, v: .5},    // a lucky turn pays +0.5 more per level                 (x5 -> x12.5)
  {id: 'hDisc',  base: 2e12,   grow: 1.60, cap: 15, v: .01},   // prices of upgrades and gadgets -1% per level          (max -15%)
  {id: 'hPres',  base: 1.6e12, grow: 1.60, cap: 10, v: .04},   // ECHO OF PRESTIGES: the prestige coin bonus is raised to the power 1 + 4% per level (max ^1.4; grows with every prestige)
  {id: 'hRes',   base: 900e9,  grow: 1.55, cap: 15, v: .10},   // 3.64 RESONANCE CORE: the biggest resonance bonus +10% per level (max x2.5)
  {id: 'hResR',  base: 1.4e12, grow: 1.60, cap: 10, v: .03}    // 3.64 RESONANCE SURGE: the ramp 3% shorter per level (max -30%). NOTE: the hy number has 10 slots of 5 bits = 50 bits, the limit of a safe whole number, so this is the LAST slot that can be added
];
SP_HY.forEach((u, i) => { u.i = i; u.f = 'hy'; });
const SP_HY_IX = {}; SP_HY.forEach(u => { SP_HY_IX[u.id] = u.i; });
const spHyLv = (hy, i) => Math.floor((hy || 0) / Math.pow(SP_HY_BASE, i)) % SP_HY_BASE;
const spHL = (P, id) => spHyLv(P && P.hy, SP_HY_IX[id]);
const spHyV = (P, id) => spHL(P, id) * SP_HY[SP_HY_IX[id]].v;
const spHCoin = P => 1 + spHyV(P, 'hCoin'), spHSpd = P => 1 + spHyV(P, 'hSpd'), spHKick = P => 1 + spHyV(P, 'hKick'), spHCoast = P => 1 - spHyV(P, 'hCoast');
const spHGen = P => 1 + spHyV(P, 'hGen'), spHCrit = P => spHyV(P, 'hCrit'), spHDisc = P => 1 - spHyV(P, 'hDisc'), spHPres = P => 1 + spHyV(P, 'hPres');
const spHyUnlocked = P => spPres(P) >= SP_HY_NEED;
function spHyFix(hy) {   // a broken save: levels above the cap are cut
  let out = 0; SP_HY.forEach((u, i) => { out += Math.min(u.cap, spHyLv(hy, i)) * Math.pow(SP_HY_BASE, i); }); return out;
}
const spHyPrice = (u, lvl) => spNice(u.base * Math.pow(u.grow, lvl));   // 2 significant digits: 5T, 8.5T, 14T ...
function spHyPlan(P, u, mode) {   // like spPlan: n = how many levels can be bought now, cost = their price together
  const lvl = spHyLv(P.hy, u.i), want = mode === 'max' ? 1000 : mode;
  if (lvl >= u.cap) return {n: 0, cost: 0, maxed: true};
  if (!spHyUnlocked(P)) return {n: 0, cost: spHyPrice(u, lvl), maxed: false, locked: true};
  let n = 0, total = 0;
  while (n < want && lvl + n < u.cap) { const c = spHyPrice(u, lvl + n); if (total + c > P.coins) break; total += c; n++; }
  return n ? {n, cost: total, maxed: false} : {n: 0, cost: spHyPrice(u, lvl), maxed: false};
}
const spHyTotal = () => SP_HY.reduce((t, u) => { for (let l = 0; l < u.cap; l++) t += spHyPrice(u, l); return t; }, 0);   // 3.62: the price of the whole set (for the note)
const spCanHy = P => spHyUnlocked(P) && SP_HY.some(u => spHyPlan(P, u, 1).n > 0);
function spDoHyBuy(P, id, mode) {   // changes P; returns {u, n, cost} or null
  const u = SP_HY[SP_HY_IX[id]]; if (!u) return null;
  const pl = spHyPlan(P, u, mode); if (!pl.n) return null;
  P.coins -= pl.cost; P.hy = (P.hy || 0) + pl.n * Math.pow(SP_HY_BASE, u.i);
  return {u, n: pl.n, cost: pl.cost};
}
/* ---------- 3.65 PARADOXES: a tab of UNIQUE upgrades that bend the rules (opens at SP_PX_NEED prestige). They cost COINS and are reset by a prestige like the other upgrades.
   Levels of all of them are packed into ONE saved number px (5 bits = 32 values per slot, cap <= 31). The ORDER of SP_PX is the slot number: only append new ones (3.66: all 10 slots are used now, no more can be added). ---------- */
const SP_PX_NEED = 1, SP_PX_BASE = 32;
const SP_PX_PRICE = 22;   // 3.7: paradoxes are ~45% cheaper (3.66-3.69: x40). 3.66: the paradoxes were far too cheap: ALL their prices are x40 (and the growth per level is steeper). Change this one number to make them cheaper / dearer
const SP_PX = [
  {id: 'xPhase', base: 2e6,   grow: 1.60, cap: 20, v: .05},    // PHASE SHIFT: +5% turns on the counter per level (prestige comes sooner)   (max x2)
  {id: 'xZero',  base: 1.2e6, grow: 1.55, cap: 20, v: .15},    // WEIGHTLESS: after your click there is no drag for 0.15 s per level          (max 3 s)
  {id: 'xCold',  base: 8e5,   grow: 1.55, cap: 15, v: .2},     // COLD START: a click on a slow spinner (below 30% of top speed) pushes +20% per level (max x4)
  {id: 'xInt',   base: 6e6,   grow: 1.60, cap: 15, v: .001},   // INTEREST: every second +0.1% of your coins per level, but no more than 0.25 s of full-speed income per level
  {id: 'xSing',  base: 9e6,   grow: 1.60, cap: 15, v: 3},      // SINGULARITY: every 120 s (-2.5 s per level, min 60 s) pays at once 15 s (+3 s per level) of full-speed income
  {id: 'xGold',  base: 4e6,   grow: 1.60, cap: 20, v: .5},     // GOLDEN TURN: every 20th turn pays x(2.5 + 0.5 per level)
  {id: 'xZap',   base: 3e6,   grow: 1.60, cap: 15, v: 2.5},    // THUNDERBOLT: every 60 s (-2.5 s per level, min 30 s) the spinner is thrown to its TOP SPEED at once
  {id: 'xWind',  base: 3.5e6, grow: 1.60, cap: 15, v: .04},     // SECOND WIND: a spinner that is about to stop spins up again by itself to 4% per level of its peak speed (max 60%), once per 45 s (-1.5 s per level, min 15 s)
  {id: 'xGift',  base: 5e6,   grow: 1.60, cap: 15, v: .02},    // 3.66 GIFT OF THE UNIVERSE: every purchase of an upgrade / gadget has a +2% chance per level (max 30%) to be FREE (the coins come back at once)
  {id: 'xHeir',  base: 3e6,   grow: 1.55, cap: 15, v: .01}     // 3.66 HEIRLOOM: a PRESTIGE does not take all your coins: +1% of them per level (max 15%) survive into the next run
];
SP_PX.forEach((u, i) => { u.i = i; u.f = 'px'; });
const SP_PX_IX = {}; SP_PX.forEach(u => { SP_PX_IX[u.id] = u.i; });
const SP_PX_COLD_AT = .3, SP_GOLD_EVERY = 20, SP_GOLD_BASE = 2.5, SP_INT_CAP = .25, SP_SING_EVERY = 120, SP_SING_STEP = 2.5, SP_SING_MIN = 60, SP_SING_SEC = 15;
const spPxLv = (px, i) => Math.floor((px || 0) / Math.pow(SP_PX_BASE, i)) % SP_PX_BASE;
const spPL = (P, id) => spPxLv(P && P.px, SP_PX_IX[id]);
const spPxV = id => SP_PX[SP_PX_IX[id]].v;
const spGiftRoll = P => { const l = spPL(P, 'xGift'); return l > 0 && Math.random() < spPxV('xGift') * l; };   // 3.66: true = this purchase is free
const spHeirKeep = P => { const l = spPL(P, 'xHeir'); return l > 0 ? Math.floor((P.coins || 0) * spPxV('xHeir') * l) : 0; };   // 3.66: coins that survive a prestige
const spComboNow = P => { const l = spNL(P, 'combo'); return (l > 0 && SPZ.combo > 0 && performance.now() - SPZ.comboAt <= spComboWin(l) * 1000) ? SPZ.combo : 0; };
const spPxUnlocked = P => spPres(P) >= SP_PX_NEED;
function spPxFix(px) { let out = 0; SP_PX.forEach((u, i) => { out += Math.min(u.cap, spPxLv(px, i)) * Math.pow(SP_PX_BASE, i); }); return out; }
const spPxPrice = (u, lvl) => spNice(u.base * SP_PX_PRICE * Math.pow(u.grow, lvl));
function spPxPlan(P, u, mode) {   // like spHyPlan
  const lvl = spPxLv(P.px, u.i), want = mode === 'max' ? 1000 : mode;
  if (lvl >= u.cap) return {n: 0, cost: 0, maxed: true};
  if (!spPxUnlocked(P)) return {n: 0, cost: spPxPrice(u, lvl), maxed: false, locked: true};
  let n = 0, total = 0;
  while (n < want && lvl + n < u.cap) { const c = spPxPrice(u, lvl + n); if (total + c > P.coins) break; total += c; n++; }
  return n ? {n, cost: total, maxed: false} : {n: 0, cost: spPxPrice(u, lvl), maxed: false};
}
const spCanPx = P => spPxUnlocked(P) && SP_PX.some(u => spPxPlan(P, u, 1).n > 0);
function spDoPxBuy(P, id, mode) {   // changes P; returns {u, n, cost} or null
  const u = SP_PX[SP_PX_IX[id]]; if (!u) return null;
  const pl = spPxPlan(P, u, mode); if (!pl.n) return null;
  P.coins -= pl.cost; P.px = (P.px || 0) + pl.n * Math.pow(SP_PX_BASE, u.i);
  return {u, n: pl.n, cost: pl.cost};
}

/* ---------- 3.85 STARDUST: the end of the game. When EVERY upgrade, gadget, hypercharge and paradox is at its top level (a prestige is the only thing left), those four windows hide until the next prestige (the levels and
   their bonuses stay) and TWO new windows open for good: SINGULARITY and PULSAR. They cost STARDUST, a new slow currency (comets, turns, prestiges) that a prestige does not take. Levels are packed in ONE number sdl (5 bits each). ---------- */
const SP_SD_BASE = 32, SP_SD_TURNS = 6000, SP_SD_CAP = 9e15;   // 3.89 rework: 1 stardust per 6 000 turns (was 20 000) once the windows are open
const SP_SD = [   // 3.93 balance. GRAVITY (win 'sg') MAKES singular points, HORIZON (win 'pu') only makes them STRONGER, AUTOMATION (win 'hz') = the event horizon. Slots 0-7 = sdl, 8-11 = sdm (5 bits each)
  {id: 'sgWell', win: 'sg', base: 8, grow: 1.38, cap: 20, v: 0.2},
  {id: 'sgCatch', win: 'sg', base: 14, grow: 1.38, cap: 20, v: 0.03},
  {id: 'sgStore', win: 'sg', base: 18, grow: 1.38, cap: 20, v: 0.6},
  {id: 'sgComet', win: 'sg', base: 40, grow: 1.39, cap: 15, v: 20},
  {id: 'sgLens', win: 'pu', base: 25, grow: 1.38, cap: 20, v: 0.3},
  {id: 'sgHawk', win: 'pu', base: 120, grow: 1.41, cap: 15, v: 0.001},
  {id: 'sgDop', win: 'pu', base: 60, grow: 1.38, cap: 20, v: 0.003},
  {id: 'sgEcho', win: 'pu', base: 90, grow: 1.39, cap: 15, v: 0.01},
  {id: 'hzEff', win: 'hz', base: 500, grow: 1.41, cap: 15, v: 0.02},   // EVENT HORIZON (automation): efficiency 20% + 2% per level
  {id: 'hzCap', win: 'hz', base: 400, grow: 1.41, cap: 15, v: 300},    // the stash limit: 15 min of work + 5 min per level
  {id: 'hzLeak', win: 'hz', base: 300, grow: 1.41, cap: 15, v: 0.05}   // the charge leaks 5% slower per level
];
SP_SD.forEach((u, i) => { u.i = i; });
const SP_SD_IX = {}; SP_SD.forEach(u => { SP_SD_IX[u.id] = u.i; });
const SP_SD_FLD = ['sdl', 'sdm', 'sdx'], spSdPart = i => i < 8 ? 0 : i < 12 ? 1 : 2;   // 3.90: three saved numbers
const spSdLv = (P, i) => Math.floor(((P && P[SP_SD_FLD[spSdPart(i)]]) || 0) / Math.pow(SP_SD_BASE, i % 8)) % SP_SD_BASE;
const spSdL = (P, id) => (P && P.su === 2 && SP_SD_IX[id] !== undefined && (P.sdl || P.sdm || P.sdx)) ? spSdLv(P, SP_SD_IX[id]) : 0;   // 3.90: the stardust upgrades give a bonus ONLY inside the singularity (the normal game reads 0)
const spSdV = id => { const u = SP_SD[SP_SD_IX[id]]; return u ? u.v : 0; };   // 3.91: ids of removed upgrades read 0
const spSgTotLv = P => SP_UPS.reduce((c, u) => c + spSgLv(P, u), 0);   // levels bought in the singularity ladder
/* 3.92 EVENT HORIZON: you CHARGE it with stardust; while it has charge it works by itself (also while the program is closed: it counts the real time) and fills a STASH with
   stardust, but only EFFICIENCY (20%..50%) of what full-speed spinning earns. The stash has a limit (what does not fit is lost), the charge leaks slowly, and the dust has to be COLLECTED by hand. */
const SP_HZ_ECAP = 7200, SP_HZ_COST = 0.1;   // the charge holds 2 hours of work; 1 second of charge costs 10% of one second of full-speed dust
const spHzEff = P => 0.2 + spSdV('hzEff') * spSdL(P, 'hzEff');
const spHzCapSec = P => 900 + spSdV('hzCap') * spSdL(P, 'hzCap');
const spHzLeak = P => 0.0002 * (1 - spSdV('hzLeak') * spSdL(P, 'hzLeak'));
const spHzFull = V => spIdleInc(V) / SP_SG_DIV;   // V = the view of the singularity (spSgP): dust per second at full speed
function spHzTick(P) {   // P = the view of the singularity; real time, so it also pays for the time the program was closed
  const nw = Date.now(), t = P.hzt || 0; P.hzt = nw;
  if (!(P.hze > 0) || !t) return;
  let el = Math.min((nw - t) / 1000, 172800); if (!(el > 0)) return;
  const rate = spHzFull(P) * spHzEff(P), cap = rate * spHzCapSec(P), lk = spHzLeak(P);
  let e = P.hze, s = P.hzs || 0;
  while (el > 0 && e > 0.5) { const d = Math.min(el, 10); el -= d; if (s < cap) { const run = Math.min(d, e); s = Math.min(cap, s + rate * run); e -= run; } e -= e * lk * d; }
  P.hze = e > 0.5 ? e : 0; P.hzs = s;
}
const spHzWant = mode => mode === 'max' ? Infinity : Math.max(1, Number(mode) || 1) * 60;   // 4.03: x1 = 1 min of charge, x10 = 10 min, MAX = as much as the dust and the room allow
const spHzMin = x => String(+(x / 60).toFixed(1));
function spDoHzCharge(P, mode) {
  if (!spSg(P)) return null;
  const c1 = Math.max(0.01, spHzFull(spSgP(P)) * SP_HZ_COST), room = Math.floor(SP_HZ_ECAP - (P.hze || 0));
  const n = Math.min(room, Math.floor((P.sd || 0) / c1), spHzWant(mode)); if (n < 1) return {n: 0, full: room < 1};
  const cost = Math.min(P.sd || 0, Math.ceil(n * c1)); P.sd = (P.sd || 0) - cost; P.hze = (P.hze || 0) + n; P.hzt = Date.now(); return {n, cost};
}
function spDoHzCollect(P) { if (!spSg(P)) return null; const k = Math.floor(P.hzs || 0); if (k < 1) return null; P.hzs -= k; spSdGive(P, k); return {n: k}; }
function spHzRender(P) {
  const V = spSgP(P), full = spHzFull(V), rate = full * spHzEff(P), m = x => spHzMin(x);
  spSet(spq('spHzI1'), spx('hzInfo1', {e: m(P.hze || 0), m: m(SP_HZ_ECAP), s: spFmt(Math.floor(P.hzs || 0)), c: spFmt(Math.floor(rate * spHzCapSec(P)))}));
  const hzI2 = spx('hzInfo2', {r: spFmtD(rate), p: String(Math.round(spHzEff(P) * 100)), k: spFmtD(Math.max(0.01, full * SP_HZ_COST) * 60)});
  const b1 = spq('spHzCh'), b2 = spq('spHzCo');
  { const c1 = Math.max(0.01, full * SP_HZ_COST), room = Math.floor(SP_HZ_ECAP - (P.hze || 0)), n = Math.min(room, Math.floor((P.sd || 0) / c1), spHzWant(SPX.mode));   // 4.03: what the button will do RIGHT NOW
    const cap = rate * spHzCapSec(P), st = (P.hze || 0) < 0.5 ? 'hzStOff' : (P.hzs || 0) >= cap - 0.5 ? 'hzStFull' : 'hzStOn';
    spSet(spq('spHzI2'), hzI2); { const e = spq('spHzSt'); if (e) { spSet(e, spx(st)); e.dataset.st = st; } }
    spSet(b1.querySelector('.sp-pres-btn-l'), spx('hzCh'));
    spSet(b1.querySelector('small'), room < 1 ? spx('hzFull') : n < 1 ? spx('noDust') : spx('hzChS2', {m: spHzMin(n), c: spFmt(Math.min(P.sd || 0, Math.ceil(n * c1)))}));
    b1.disabled = n < 1; b1.classList.toggle('can', n >= 1); }   // 4.05: the lit look comes from the class 'can' (it was never set, so the buttons always looked locked)
  spSet(b2.querySelector('.sp-pres-btn-l'), spx('hzCo')); spSet(b2.querySelector('small'), spx('hzCoS', {n: spFmt(Math.floor(P.hzs || 0))})); b2.disabled = (P.hzs || 0) < 1; b2.classList.toggle('can', (P.hzs || 0) >= 1);
}
const spSgpPts = P => (P && P.su === 2) ? Math.max(0, P.sgp || 0) : 0;   // 3.91 SINGULAR POINTS
const spSgpCap = P => Math.floor(100 * Math.pow(1 + spSdV('sgStore') * spSdL(P, 'sgStore'), 2));
function spSgpAdd(P, x) { if (!(x > 0) || !P || P.su !== 2) return; P.sgp = Math.min(spSgpCap(P), (P.sgp || 0) + x); }
const spSgpE = P => 0.02 * (1 + spSdV('sgLens') * spSdL(P, 'sgLens'));
const spSdCoin = P => (P && P.su === 2) ? 1 + spSgpE(P) * Math.sqrt(spSgpPts(P)) : 1;   // the points give a coin (stardust) bonus; the LENS makes it stronger
const spSgpSpd = P => (P && P.su === 2) ? Math.min(1.5, spSdV('sgDop') * spSdL(P, 'sgDop') * Math.sqrt(spSgpPts(P))) : 0;   // DOPPLER: top speed, at most +150%
const SP_HAWK_EFF = 0.25;   // HAWKING GLOW: a quarter of the converted points comes out as stardust
function spSdFix(v, part) { part |= 0; let out = 0; SP_SD.forEach((u, i) => { if (spSdPart(i) !== part) return; const o = {}; o[SP_SD_FLD[part]] = v; out += Math.min(u.cap, spSdLv(o, i)) * Math.pow(SP_SD_BASE, i % 8); }); return out; }   // part 0 = sdl, 1 = sdm, 2 = sdx
const spSdPrice = (u, lvl) => Math.max(1, Math.round(u.base * Math.pow(u.grow, lvl)));
function spSdPlan(P, u, mode) {
  const lvl = spSdLv(P, u.i), want = mode === 'max' ? 1000 : mode, have = P.sd || 0;
  if (lvl >= u.cap) return {n: 0, cost: 0, maxed: true};
  let n = 0, total = 0;
  while (n < want && lvl + n < u.cap) { const c = spSdPrice(u, lvl + n); if (total + c > have) break; total += c; n++; }
  return n ? {n, cost: total, maxed: false} : {n: 0, cost: spSdPrice(u, lvl), maxed: false};
}
const spCanSd = (P, win) => spSg(P) && SP_SD.some(u => u.win === win && spSdPlan(P, u, 1).n > 0);
function spDoSdBuy(P, id, mode) {
  const u = SP_SD[SP_SD_IX[id]]; if (!u || !spSg(P)) return null;
  const pl = spSdPlan(P, u, mode); if (!pl.n) return null;
  P.sd -= pl.cost; { const f = SP_SD_FLD[spSdPart(u.i)]; P[f] = (P[f] || 0) + pl.n * Math.pow(SP_SD_BASE, u.i % 8); }
  return {u, n: pl.n, cost: pl.cost};
}
const spMaxedScope = (P, scope) => { window.YD_S2_OFF = true; try { return spMaxedScope$(P, scope); } finally { window.YD_S2_OFF = false; } };   // 3.98: 'everything maxed' (the singularity gate) means the first maxima, as before
const spMaxedScope$ = (P, scope) => (scope === 'hy' ? SP_HY : scope === 'px' ? SP_PX : SP_UPS.filter(u => (u.grp === 'gad') === (scope === 'gad'))).every(u => (scope === 'hy' ? spHyPlan(P, u, 1) : scope === 'px' ? spPxPlan(P, u, 1) : spPlan(P, u, 1)).maxed);
const spAllMaxed = P => ['up', 'gad', 'hy', 'px'].every(sc => spMaxedScope(P, sc));
function spDoSgMode(P) { if (!P.su) return 0; P.su = P.su === 2 ? 1 : 2; return P.su; }   // 3.87: the button ENTER / BACK (returns the new mode)
function spSdTick(P) { if (P.su || !spAllMaxed(P)) return false; P.su = 1; return true; }   // true = the two windows have just opened
/* 3.86: every stardust that is earned goes through spSdGive (sde = all the dust earned, for the achievements) */
function spSdGive(P, n) { n = Math.max(0, Math.floor(n)); if (!n) return; P.sd = Math.min(SP_SD_CAP, (P.sd || 0) + n); P.sde = Math.min(9e15, (P.sde || 0) + n); }
const spSdSpent = P => SP_SD.reduce((c, u, i) => { let s = 0; for (let k = 0; k < spSdLv(P, i); k++) s += spSdPrice(u, k); return c + s; }, 0);
const spSdCometMul = P => 1 + Math.min(9, spSdV('sgEcho') * spSdL(P, 'sgEcho') * Math.sqrt(spSgpPts(P)));   // 3.91 COMET ECHO   // TIDAL WAVE: comets give more stardust
const spSdCometVal = P => Math.max(2, Math.round(spIdleInc(spSgP(P)) / SP_SG_DIV * 20 * spSdCometMul(P)));   // 3.90: one comet = ~20 s of full-speed income (min 2), x TIDAL WAVE
const SPSG = {acc: 0, ch: 0, last: 0, until: 0, ready: false, an: 0, bar: 0};
/* 4.03: SINGULAR SURGE. Earning in the singularity CHARGES it (25 s of real spinning); when it is ready the NEXT CLICK ON THE CENTRE fires it: for 8 s (+1 s per 2 levels of SURGE POWER) all dust is x3 (+0.4 per level).
   ANOMALY: now and then (1.5% of the payouts, at most every 6 s) one payout is x7. Nothing flies over the screen: the bar under the spinner shows the charge, the glow shows ready / on. */
const SP_SURGE_NEED = 25;
const spSurgeLv = P => spSdL(P, 'sgComet');
const spSurgeMul = P => 3 + 0.4 * spSurgeLv(P), spSurgeMs = P => (8 + Math.floor(spSurgeLv(P) / 2)) * 1000;
function spSurgeUi(now) {
  const on = now < SPSG.until, b = document.body; if (!b) return;
  const v = on ? Math.max(0, (SPSG.until - now) / SPSG.dur) : Math.min(1, SPSG.ch / SP_SURGE_NEED), k = Math.round(v * 40) / 40;
  if (k !== SPSG.bar) { SPSG.bar = k; b.style.setProperty('--sgc', String(k)); }
  b.classList.toggle('sg-surge', on); b.classList.toggle('sg-ready', !on && SPSG.ready);
}
function spSurgeFire(P) {
  const now = performance.now(); if (!SPSG.ready || now < SPSG.until) return false;
  SPSG.ready = false; SPSG.ch = 0; SPSG.dur = spSurgeMs(P); SPSG.until = now + SPSG.dur; SPSG.mul = spSurgeMul(P); P.cm = (P.cm || 0) + 1;   // P.cm (old comet counter) now counts the surges
  spSurgeUi(now); setTimeout(() => spSurgeUi(performance.now()), SPSG.dur + 60);
  if (typeof toast === 'function') toast(spx('surgeOn', {m: String(+SPSG.mul.toFixed(1)), s: String(Math.round(SPSG.dur / 1000))}));
  return true;
}
function spCredit(P, now, c) {   // 3.90: one place that pays what the spinner earned: coins in the normal game, STARDUST (100 times less) in the singularity
  if (!(c > 0)) return;
  if (spSg(P)) {
    if (now < SPSG.until) c *= SPSG.mul || 3;   // 4.03: SURGE
    else { const dt = SPSG.last ? Math.min(0.6, (now - SPSG.last) / 1000) : 0; if (!SPSG.ready) { SPSG.ch += dt; if (SPSG.ch >= SP_SURGE_NEED) { SPSG.ready = true; if (typeof toast === 'function') toast(spx('surgeReady')); } } }
    SPSG.last = now;
    if (now - SPSG.an > 6000 && Math.random() < 0.015) { SPSG.an = now; c *= 7; if (typeof toast === 'function') toast(spx('anomaly')); }   // 4.03: ANOMALY x7
    spSurgeUi(now);
    const ct = spSdL(P, 'sgCatch'); if (ct) spSgpAdd(P, c * spSdV('sgCatch') * ct); const d = c / SP_SG_DIV; spRateAdd(now, d, 0); SPSG.acc += d; const k = Math.floor(SPSG.acc); if (k > 0) { SPSG.acc -= k; spSdGive(P, k); } }
  else { P.coins = Math.min(SP_COIN_CAP, P.coins + c); spRateAdd(now, c, 0); if (P.chA && typeof spChCoins === 'function') spChCoins(P, c); }   // 3.97: coins of a challenge
}
const spSgLadderSpent = P => SP_UPS.reduce((c, u) => { let t = 0; for (let k = 0, n = spSgLv(P, u); k < n; k++) t += Math.max(1, Math.ceil(spCostOf(u.base, k, u.g) / SP_SG_DIV)); return c + t; }, 0);   // plain price (no discounts) of the ladder levels
/* 3.90 RESET: wipe = false: drop ALL the levels (stardust upgrades AND the singularity ladder) and GET THE SPENT DUST BACK; wipe = true: drop all the levels AND the dust (the counters sde / cm for the achievements stay). Returns {refund, wipe} or null */
function spSdReset(P, wipe) {
  if (!P || !P.su) return null;
  const spent = spSdSpent(P) + spSgLadderSpent(P);
  P.sdl = 0; P.sdx = 0; P.sdm = Math.floor((P.sdm || 0) / SP_SG_MUL) * SP_SG_MUL;   // the chosen cosmic skin (high part of sdm) stays
  P.sgA = 0; P.sgB = 0; P.sgC = 0; P.sgD = 0;
  SPG.hk = 0;
  if (wipe) { P.sgp = 0; P.hze = 0; P.hzs = 0; P.sd = 0; P.sdt = 0; P.sgT = 0; SPSG.acc = 0; return {refund: 0, wipe: true}; }
  P.sd = Math.min(SP_SD_CAP, (P.sd || 0) + spent); return {refund: spent, wipe: false};
}
function spSdAdd(P, n) {}   // 3.90: no stardust from the turn counter any more (the dust is earned by spinning, like the coins)
function spSdVal(u, lvl) {
  if (!lvl && u.win !== 'hz') return spx('off');
  const v = u.v * lvl, p = x => '+' + String(+(x * 100).toFixed(1)) + '%';
  switch (u.id) {
    case 'hzEff': return String(Math.round((0.2 + v) * 100)) + '%';
    case 'hzCap': return String(Math.round((900 + v) / 60)) + ' ' + spx('minShort');
    case 'hzLeak': return '\u2212' + String(+(v * 100).toFixed(1)) + '%';
    case 'sgWell': return '+' + String(+v.toFixed(1)) + ' / ' + spx('s');
    case 'sgCatch': return p(v);
    case 'sgStore': return spFmt(Math.floor(100 * Math.pow(1 + u.v * lvl, 2)));
    case 'sgComet': return '\u00d7' + String(+(3 + 0.4 * lvl).toFixed(1)) + ' / ' + String(8 + Math.floor(lvl / 2)) + spx('s');   // 4.03: SURGE power (the old comet upgrade slot)
    case 'sgLens': return p(v);
    case 'sgHawk': return String(+(v * 100).toFixed(1)) + '% / ' + spx('s');
    case 'sgDop': case 'sgEcho': return '+' + String(+(v * 100).toFixed(1)) + '% \u00d7 \u221a';
  }
  return '';
}
const SPZ = {until: 0, cnt: 0, extra: 0, pk: 0, windAt: 0, combo: 0, comboAt: 0};   // WEIGHTLESS until (ms), GOLDEN TURN counter, PHASE SHIFT carry
function spPxReset() { SPZ.until = 0; SPZ.cnt = 0; SPZ.extra = 0; SPZ.pk = 0; SPZ.windAt = 0; SPZ.combo = 0; SPZ.comboAt = 0; }
function spPxTurns() { arguments[0] = spSgP(arguments[0]); return spPxTurns$.apply(null, arguments); }
function spPxTurns$(P, n) {   // PHASE SHIFT: n real turns -> turns on the counter (the fraction is carried over); 3.85: QUANTUM LEAP (a chance of x2) and the stardust of the turns
  const l = spPL(P, 'xPhase'); let k = n;
  if (l) { const raw = n * (1 + l * spPxV('xPhase')) + SPZ.extra; k = Math.floor(raw); SPZ.extra = raw - k; }
  spSdAdd(P, k); return k;
}
const spSingEvery = l => Math.max(SP_SING_MIN, SP_SING_EVERY - SP_SING_STEP * (l - 1));
const spSingSec = l => SP_SING_SEC + spPxV('xSing') * (l - 1);
const spGoldMul = l => SP_GOLD_BASE + spPxV('xGold') * l;
const SP_ZAP_EVERY = 60, SP_ZAP_MIN = 30, SP_WIND_EVERY = 45, SP_WIND_MIN = 15, SP_WIND_MAXF = .6;
const spZapEvery = l => Math.max(SP_ZAP_MIN, SP_ZAP_EVERY - spPxV('xZap') * (l - 1));
const spWindEvery = l => Math.max(SP_WIND_MIN, SP_WIND_EVERY - 1.5 * (l - 1));
const spWindF = l => Math.min(SP_WIND_MAXF, spPxV('xWind') * l);
function spWind(P) {   // 3.65 SECOND WIND: called when the drag has just stopped the spinner; returns the new speed (0 = it really stops)
  const l = spPL(P, 'xWind'), now = performance.now(); let w = 0;
  if (l && SPZ.pk > 0 && now >= SPZ.windAt) { SPZ.windAt = now + spWindEvery(l) * 1000; w = Math.min(spMaxW(P) * .9, SPZ.pk * spWindF(l)); }
  SPZ.pk = w; return w;
}
/* ---------- 3.68 MINIS: small pet spinners that spin BESIDE yours by themselves (they open at SP_MINI_NEED prestiges) ----------
   A mini is bought in the MINIS tab: press ADD MINI, pick the skin it will wear (the price depends on the skin) and then level it up.
   It is like a tiny spinner that turns at a part of YOUR top speed without any clicks: it pays coins and adds turns to the prestige counter.
   Minis are NOT reset by a prestige (they are pets); only the full reset of the spinner removes them.
   ALL minis live in ONE saved number mn (4 slots, every slot = 1 + skin * 32 + level, base SP_MINI_B). Tune the economy with the constants below. ---------- */
const SP_MINI_NEED = 3, SP_MINI_MAX = 4, SP_MINI_CAP = 25, SP_MINI_B = 1700;
const SP_INV_MAX = 5, SP_INV_B = 1250;   // 3.69 INVENTORY: up to 5 minis that are taken off wait there (ONE saved number mi: slot = 1 + skin * 26 + level, base 1250; 1250^5 fits in 2^53; good for 48 skins, if there are more raise SP_INV_B and lower SP_INV_MAX)
const SP_MINI_F0 = .02, SP_MINI_FL = .008, SP_MINI_SK = .15;     // part of your top speed a mini turns at: 2% + 0.8% per level (x skin coin bonus x 0.15); 4 maxed minis ~ 1 x your full-speed income
const SP_MINI_ADD = .4, SP_MINI_FLOOR = 3e7, SP_MINI_NEXT = 2.5;   // 3.7: floor 30M (was 50M), x2.5 per mini (was x3)
//    // price of a new mini = 40% of the skin price (at least 50M), x3 for every mini you already have
const SP_MINI_UP = .05, SP_MINI_GROW = 1.3;                       // price of a level = 5% of the skin price (at least 20M), x1.3 per level
/* 3.87: SINGULARITY MODE. P.su: 0 = closed, 1 = open (the normal game is on), 2 = the player is INSIDE the singularity: only the stardust windows, no coins / skins / minis / prestige. A button switches both ways. */
const spSg = P => !!P && P.su === 2;
const spTurnsOf = P => spSg(P) ? (P.sgT || 0) : (P.turns || 0);   // 3.90: the singularity counts its own turns (they open the ladder like the normal ones)
const spBal = P => P.su === 2 ? (P.sd || 0) : (P.coins || 0);      // what is spent on the upgrades: stardust inside the singularity, coins outside
function spPay(P, c) { if (P.su === 2) P.sd = Math.max(0, (P.sd || 0) - c); else P.coins -= c; }
const spMiniUnlocked = P => spPres(P) >= SP_MINI_NEED && !spSg(P);
function spMiniParse(mn) {   // the saved number -> [{sk, lv}]
  const out = []; let m = Math.max(0, Math.floor(mn || 0));
  for (let i = 0; i < SP_MINI_MAX; i++) {
    const v = m % SP_MINI_B; m = Math.floor(m / SP_MINI_B); if (!v) continue;
    const sk = Math.floor((v - 1) / 32), lv = (v - 1) % 32, s = SP_SKINS[sk];
    if (!s || s.ach) continue;
    out.push({sk, lv: Math.min(SP_MINI_CAP, lv)});
  }
  return out;
}
function spMiniPack(list) { let mn = 0; list.slice(0, SP_MINI_MAX).forEach((o, i) => { mn += (1 + o.sk * 32 + o.lv) * Math.pow(SP_MINI_B, i); }); return mn; }
const spMiniFix = mn => spMiniPack(spMiniParse(mn));
/* 3.69 INVENTORY of minis: a mini that is taken off keeps its skin and level and waits here (it earns nothing). A prestige does NOT touch it (like the minis); only the full reset removes it. */
function spInvParse(mi) {
  const out = []; let m = Math.max(0, Math.floor(mi || 0));
  for (let i = 0; i < SP_INV_MAX; i++) {
    const v = m % SP_INV_B; m = Math.floor(m / SP_INV_B); if (!v) continue;
    const sk = Math.floor((v - 1) / 26), lv = (v - 1) % 26, s = SP_SKINS[sk];
    if (!s || s.ach || lv > SP_MINI_CAP) continue;
    out.push({sk, lv});
  }
  return out;
}
function spInvPack(list) { let mi = 0; list.slice(0, SP_INV_MAX).forEach((o, i) => { const v = 1 + o.sk * 26 + o.lv; if (v < SP_INV_B) mi += v * Math.pow(SP_INV_B, i); }); return mi; }
const spInvFix = mi => spInvPack(spInvParse(mi));
const spMiniOwned = P => spMiniParse(P.mn).length + spInvParse(P.mi).length;   // worn + in the inventory (the price of a NEW mini grows with this, so taking one off does not make the next one cheap)
const spMiniF = o => Math.min(1, (SP_MINI_F0 + SP_MINI_FL * o.lv) * (1 + (SP_SKINS[o.sk].b.coin || 0) * SP_MINI_SK));   // the part of your top speed this mini turns at
const spMiniFrac = P => spSg(P) ? 0 : spMiniParse(spSgP(P).mn).reduce((a, o) => a + spMiniF(o), 0);
const spMiniDur = f => (4 / (1 + f * 14)).toFixed(2);               // seconds per turn of the DRAWN mini
const spMiniSkins = () => SP_SKIN_ORDER.filter(i => !SP_SKINS[i].ach);   // every skin that can be bought (cheapest first)
const spMiniAddPrice = (P, sk) => spNice(Math.max(SP_MINI_FLOOR, SP_SKINS[sk].price * SP_MINI_ADD) * Math.pow(SP_MINI_NEXT, spMiniOwned(P)));
const spMiniUpPrice = o => spNice(Math.max(SP_MINI_FLOOR * .4, SP_SKINS[o.sk].price * SP_MINI_UP) * Math.pow(SP_MINI_GROW, o.lv));
function spCanMini(P) {
  if (!spMiniUnlocked(P)) return false;
  const list = spMiniParse(P.mn), inv = spInvParse(P.mi);
  return list.some(o => o.lv < SP_MINI_CAP && spMiniUpPrice(o) <= P.coins) || ((list.length < SP_MINI_MAX || inv.length < SP_INV_MAX) && spMiniSkins().some(i => spMiniAddPrice(P, i) <= P.coins));
}
/* 3.69: every action of the MINIS tab in one place (both pages call it). op: 'add' (a = skin), 'up' (a = worn slot), 'off' (a = worn slot: take off into the inventory),
   'on' (a = inventory slot, b = worn slot to REPLACE when all 4 places are taken), 'drop' (a = inventory slot: throw away). Returns {ok, k, p}: k = text key for the toast, p = its numbers. */
function spMiniOp(P, op, a, b) {
  if (!spMiniUnlocked(P)) return {ok: false, k: 'noCoins'};
  const list = spMiniParse(P.mn), inv = spInvParse(P.mi);
  const done = (k, p) => { P.mn = spMiniPack(list); P.mi = spInvPack(inv); return {ok: true, k, p}; };
  const nm = o => spx(SP_SKINS[o.sk].k);
  if (op === 'add') {
    if (!SP_SKINS[a] || SP_SKINS[a].ach) return {ok: false, k: 'noCoins'};
    if (list.length >= SP_MINI_MAX && inv.length >= SP_INV_MAX) return {ok: false, k: 'miniFullAll'};
    const c = spMiniAddPrice(P, a); if (!(P.coins >= c)) return {ok: false, k: 'noCoins'};
    P.coins -= c; const o = {sk: a, lv: 0};
    if (list.length < SP_MINI_MAX) { list.push(o); return done('miniAdded', {n: nm(o)}); }
    inv.push(o); return done('tAddInv', {n: nm(o)});
  }
  if (op === 'up') {
    const o = list[a]; if (!o || o.lv >= SP_MINI_CAP) return {ok: false, k: 'noCoins'};
    const c = spMiniUpPrice(o); if (!(P.coins >= c)) return {ok: false, k: 'noCoins'};
    P.coins -= c; o.lv++; return done('miniLvUp', {n: nm(o), l: o.lv});
  }
  if (op === 'off') {
    const o = list[a]; if (!o) return {ok: false, k: 'noCoins'};
    if (inv.length >= SP_INV_MAX) return {ok: false, k: 'miniInvFull'};
    list.splice(a, 1); inv.push(o); return done('tOff', {n: nm(o), l: o.lv});
  }
  if (op === 'on') {
    const o = inv[a]; if (!o) return {ok: false, k: 'noCoins'};
    if (list.length < SP_MINI_MAX) { inv.splice(a, 1); list.push(o); return done('tOn', {n: nm(o), l: o.lv}); }
    const out = list[b]; if (!out) return {ok: false, k: 'miniPickRep'};
    list[b] = o; inv[a] = out; return done('tSwap', {n: nm(o), l: o.lv, m: nm(out), q: out.lv});
  }
  if (op === 'drop') {
    const o = inv[a]; if (!o) return {ok: false, k: 'noCoins'};
    inv.splice(a, 1); return done('tDrop', {n: nm(o), l: o.lv});
  }
  return {ok: false, k: 'noCoins'};
}
let spMiniKey = '';
function spMiniDraw(P) {   // the little spinners under the big one (rebuilt only when the minis change; they turn by CSS)
  const el = document.getElementById('spMinis'); if (!el || !P) return;
  const on = spMiniUnlocked(P), key = on ? String(P.mn || 0) : '';
  if (el.dataset.k === key) return; el.dataset.k = key;
  const list = on ? spMiniParse(P.mn) : [];
  el.style.display = list.length ? '' : 'none';
  el.innerHTML = list.map((o, n) => '<span class="sp-mini" style="--d:' + spMiniDur(spMiniF(o)) + 's;--n:' + n + '">' + spSkinSvg(o.sk, 'm' + n) + '</span>').join('');
}
const spNice = x => { if (!(x >= 1e5)) return Math.round(x); const d = Math.pow(10, Math.floor(Math.log10(x)) - 1); return Math.round(x / d) * d; };   // 3.43: round to 2 significant digits (230 000, not 225 000)
const spPresNeedN = n => spNice(SP_PRES_NEED * Math.pow(SP_PRES_STEP, n));   // 3.38: turns needed for the prestige number n + 1 (doubles every 2 prestiges)
const spPresNeed = P => spPresNeedN(spPres(P));
const spTypeMax = P => Math.min(SP_LEGS.length - 1, spPres(P));                  // 3.36: the highest spinner type that is unlocked (type = legs - 2)
const spCanPrestige = P => !spSg(P) && spPresNeed(P) <= SP_TURN_CAP && P.turns >= spPresNeed(P) && spPres(P) < SP_PRES_CAP;
/* 3.83 BULK PRESTIGE: several prestiges in ONE go. The i-th prestige of the batch (i = 0, 1, 2 ...) needs its usual turns x SP_BULK_GROW^i, so a batch is NOT the same price as the same
   number of single prestiges: every extra prestige in it is dearer than the one before (x1.25 on top of the usual x1.4). All the turns of the run are counted together; the run resets once. */
const SP_BULK_GROW = 1.25, SP_BULK_MAX = 50, SP_BULK_OPTS = [1, 5, 10, 25, 'max'];
const spPresNeedK = (P, k) => { const p = spPres(P); let s = 0; for (let i = 0; i < Math.max(1, k); i++) s += spPresNeedN(p + i) * Math.pow(SP_BULK_GROW, i); return spNice(s); };
function spPresMaxK(P) {   // how many prestiges the turns of this run pay for right now (0 = not even one)
  const p = spPres(P), lim = Math.min(P.turns || 0, SP_TURN_CAP); let s = 0, k = 0;
  while (k < SP_BULK_MAX && p + k < SP_PRES_CAP) { s += spPresNeedN(p + k) * Math.pow(SP_BULK_GROW, k); if (spNice(s) > lim) break; k++; }
  return k;
}
const spBulkK = P => {   // the batch size chosen in the PRESTIGE tab (never above what the cap allows)
  const o = SPX.pbulk === undefined ? 1 : SPX.pbulk, room = Math.max(1, SP_PRES_CAP - spPres(P));
  return Math.min(room, o === 'max' ? Math.max(1, spPresMaxK(P)) : Math.max(1, Math.min(SP_BULK_MAX, Number(o) || 1)));
};
const SP_LENS_CACHE = {};
const spSkB = P => SP_SKINS[spSkinNow(P)] || SP_SKINS[0] ? (SP_SKINS[spSkinNow(P)] || SP_SKINS[0]).b : SP_SKINS[0].b;   // 3.93: the lens upgrade is gone
//               // 3.37: bonuses of the chosen skin
const spCoinMul = P => Math.pow(spPCoin(spPres(P)), spHPres(P)) * (1 + (spSkB(P).coin || 0)) * spTCoin(P) * spSdCoin(P);   // 3.85: EVENT HORIZON + INFINITY
//           // 3.37: prestige x skin coin multiplier (3.65: x SYMMETRY) (everything that pays coins uses it)
/* ---------- 3.62 RESONANCE ----------
   Keep the spinner at its top speed (the speed WITHOUT the resonance, SP_RES_AT of it) for SP_RES_HOLD seconds: the RESONANCE starts. From then on the top speed grows the longer you hold it:
   the bonus rises in a straight line during SP_RES_RAMP seconds up to its maximum (+25% by default, multiplied by the prestiges). If the speed falls below the line, the timer waits SP_RES_GRACE s,
   then the resonance dies away SP_RES_DECAY times faster than it grew. The state is only on the screen (it is not saved: a prestige, a stop or the window switching resets it).
   (The upgrade that used to be called "Resonance" - more coins above 80% of the top speed - is now MINI RESONANCE; its id / saved field upReson are the same.) */
const SP_RES_HOLD = 10, SP_RES_RAMP = 300, SP_RES_BASE = .25;   // seconds to hold, seconds to grow, the maximum bonus (0.25 = +25%)
const SP_RES_AT = .97, SP_RES_GRACE = 1.5, SP_RES_DECAY = 4;     // "at the top speed" = 97% of the base top speed; grace pause; the decay is x4 faster than the growth
const SP_RES_CAPX = 5;                                           // 3.64: the bonus can never be above +500% (top speed x6): all the multipliers together are very strong
const SP_RESU_STEP = .02, SP_RESH_STEP = .25, SP_RESR_STEP = 8;   // 3.64 upgrades: +2% of the base bonus per level, hold -0.25 s per level, ramp -8 s per level
const SP_RESH_MIN = 3, SP_RESR_MIN = 60;                         // 3.64: with every bonus the hold is never shorter than 3 s and the ramp never shorter than 60 s
const SP_PRES_RES = .10;                                         // per prestige step (like the other prestige bonuses, spPW): the maximum resonance bonus is multiplied by 1 + 10% x spPW
const spPResB = n => 1 + SP_PRES_RES * spPW(n);
const SPRES = {t: 0, grace: 0, dom: null};                       // t = seconds the speed has been held (0 .. HOLD + RAMP)
const spResReset = () => { SPRES.t = 0; SPRES.grace = 0; };
/* 3.64: what the tree (branch RESONANCE), HYPERCHARGE and the skin do to the resonance */
const spTRes = P => (1 + SP_TREE.find(n => n.id === 'tRes').v * spTL(P, 'tRes')) * (1 + spHyV(P, 'hRes'));         // x the biggest bonus
const spTResT = P => 1 - SP_TREE.find(n => n.id === 'tResT').v * spTL(P, 'tResT');                                  // x the hold timer
const spTResR = P => (1 - SP_TREE.find(n => n.id === 'tResR').v * spTL(P, 'tResR')) * (1 - spHyV(P, 'hResR'));       // x the ramp time
const spResHoldAt = (P, lvl) => Math.max(SP_RESH_MIN, (SP_RES_HOLD - SP_RESH_STEP * lvl) * spTResT(P));
const spResRampAt = (P, lvl) => Math.max(SP_RESR_MIN, (SP_RES_RAMP - SP_RESR_STEP * lvl) * spTResR(P));
const spResHold = P => spResHoldAt(P, P.upResT || 0), spResRamp = P => spResRampAt(P, P.upResR || 0);
const spResMaxAt = (P, lvl) => P.su === 2 ? 0 : Math.min(SP_RES_CAPX, (SP_RES_BASE + SP_RESU_STEP * lvl) * spPResB(spPres(P)) * (1 + (spSkB(P).res || 0)) * spTRes(P));   // 3.64: (25% + upgrade) x prestige x skin x tree x hypercharge
const spResMax = P => spResMaxAt(P, P.upRes || 0);     // the biggest bonus (a fraction) at the end of the ramp
const spResK = P => { const h = spResHold(P); return SPRES.t <= h ? 0 : Math.min(1, (SPRES.t - h) / spResRamp(P)); };   // 0 .. 1 how far the ramp is
const spResOn = P => P.su !== 2 && SPRES.t >= spResHold(P);   // 3.92: no resonance in the singularity
const spResMul = P => 1 + spResMax(P) * spResK(P);   // 3.88: no resonance in the singularity                                  // what the top speed is multiplied by right now
const spMaxBase = P => spMaxBase$(spSgP(P));
const spMaxBase$ = P => (SP_MAX + SP_MAX_STEP * P.upMax) * spPMax(spPres(P)) * (1 + (spSkB(P).max || 0)) * spTMax(P);   // 3.62: the top speed WITHOUT the resonance (it was spMaxW)
const spMaxW = P => spMaxW$(spSgP(P));
const spMaxW$ = P => spMaxBase(P) * spResMul(P) * (1 + spSgpSpd(P));   // 3.85: DARK MATTER
//   // current top speed, deg/s (x prestige, 3.37: x skin, 3.62: x resonance)
function spResStep() { arguments[0] = spSgP(arguments[0]); return spResStep$.apply(null, arguments); }
function spResStep$(P, w, dt) {   // called every animation frame with the speed AFTER the step
  if (spAfkOn(P)) { SPRES.t = 0; SPRES.grace = 0; return; }   // 3.72 AUTO-SPIN: no resonance
  if (w >= SP_RES_AT * spMaxBase(P)) { SPRES.grace = SP_RES_GRACE; SPRES.t = Math.min(spResHold(P) + spResRamp(P), SPRES.t + dt); }
  else if (SPRES.grace > 0) SPRES.grace -= dt;
  else if (SPRES.t > 0) SPRES.t = Math.max(0, SPRES.t - dt * SP_RES_DECAY);
}
/* the little bar under the speed meter: counts the 10 seconds, then shows the bonus */
function spResMount(widget) {
  if (!widget || SPRES.dom) return;
  const meter = widget.querySelector('.sp-meter'); if (!meter) return;
  const box = document.createElement('div'); box.className = 'sp-res'; box.setAttribute('aria-hidden', 'true');
  box.innerHTML = '<span class="sp-res-t"></span><div class="sp-res-bar"><i></i></div>';
  meter.parentNode.insertBefore(box, meter.nextSibling);
  SPRES.dom = {box, t: box.querySelector('.sp-res-t'), i: box.querySelector('i'), w: widget};
}
function spResDraw(P) {
  const D = SPRES.dom; if (!D || !P) return;
  const hold = spResHold(P), on = spResOn(P), k = spResK(P), show = SPRES.t > 0.05 && P.su !== 2;
  if (D.sh !== show) { D.sh = show; D.box.classList.toggle('show', show); }   // 3.71: the DOM is touched only when something changed
  if (D.on !== on) { D.on = on; D.box.classList.toggle('on', on); D.w.classList.toggle('res-on', on); }
  const rq = (Math.round(k * 25) / 25).toFixed(2); if (D.rq !== rq) { D.rq = rq; D.w.style.setProperty('--rk', rq); }   // 3.71: 25 steps are enough for a glow
  if (!show) return;
  spSet(D.t, on ? spx('resRun', {p: String(+(spResMax(P) * k * 100).toFixed(1))}) : spx('resWait', {t: (Math.max(0, hold - SPRES.t)).toFixed(1)}));
  const bw = ((on ? k : SPRES.t / hold) * 100).toFixed(0) + '%'; if (D.bw !== bw) { D.bw = bw; D.i.style.width = bw; }
}

/* ---------- 3.63 SPARKS ----------
   While the RESONANCE is on, sparks fly off the sides of the blades and leave a trail (a canvas laid over the stage). The longer the resonance, the more sparks (14 per second at the start,
   about 160 at the end of the ramp), the longer the trails and the bigger the sparks; a burst comes when the resonance starts. The LOOK depends on the skin: SP_SPK maps a skin (its key k) to
   [kind, colours]; the kinds (SP_SPK_K) say how a particle is drawn and how it moves (trail, gravity, drag, size, life, glowing blend). A skin that is not in the table gets plain yellow sparks. */
const SP_SPK_MAX = 130;   // 3.71: was 280 (fewer particles = much less work)
const SP_SPK_RATE = 9, SP_SPK_RATE_K = 80, SP_SPK_FAN = .55;   // 3.71: sparks per second at the start / extra at the end of the ramp (was 14 / 150); a COOLER skin (fan) gets x0.55 of that
const SP_SPK_CV = 440;   // 3.71: the spark canvas is never bigger than this many pixels (was up to 2x the screen pixels)
const SP_SPK_K = {   // tl = trail (seconds of flight), g = gravity (stage sizes per s^2, minus = rises), d = drag per s, sz = size, lf = life, add = glowing (lighter) blend
  spark:   {tl: .05,  g: .5,   d: 2.6, sz: 1,   lf: 1,   add: 1},   // grinder sparks: bright streaks
  ember:   {tl: .03,  g: -.45, d: 1.8, sz: 1.5, lf: 1.5, add: 1},   // glowing embers that float up
  flake:   {tl: .02,  g: .25,  d: 2.2, sz: 1.9, lf: 1.4, add: 0},   // crystal / ice flakes (little diamonds)
  star:    {tl: .02,  g: 0,    d: 2.4, sz: 2.4, lf: 1.5, add: 1},   // twinkling four-point stars
  arc:     {tl: .07,  g: 0,    d: 3.4, sz: 1,   lf: .7,  add: 1},   // electric zigzag bolts
  petal:   {tl: 0,    g: .3,   d: 2.8, sz: 2.6, lf: 1.7, add: 0},   // petals
  drop:    {tl: .06,  g: 1.2,  d: 1.4, sz: 1.3, lf: 1.1, add: 0},   // water drops that fall
  smoke:   {tl: 0,    g: -.12, d: 2.2, sz: 3.4, lf: 1.6, add: 0},   // soft dark puffs
  rainbow: {tl: .05,  g: .35,  d: 2.6, sz: 1.1, lf: 1,   add: 1},   // streaks that change colour
  glitter: {tl: .015, g: .5,   d: 2.4, sz: 1.5, lf: 1.2, add: 1},   // twinkling squares (glitter, crumbs, sawdust)
  bubble:  {tl: 0,    g: -.3,  d: 2.2, sz: 1.8, lf: 1.5, add: 0}    // rising rings
};
const SP_SPK_DEF = ['spark', ['#ffe9a8', '#ffffff']];
const SP_SPK = {
  skMint: ['flake', ['#d9fff0', '#2dd4a0']], skCoal: ['ember', ['#7a8497', '#ff7a1a']], skAmber: ['ember', ['#ffe9a3', '#ff9d00']], skIndigo: ['spark', ['#9aa7ff', '#2a2f9e']], skLavender: ['petal', ['#f0e1ff', '#a67cff']], skLemon: ['bubble', ['#fffbb0', '#ffe11a']], skCoral: ['drop', ['#ffd1c4', '#ff6b57']], skTurq: ['drop', ['#c6fff6', '#00bfae']], skMidnight: ['star', ['#8aa2d6', '#1a2a55']], skGilded: ['glitter', ['#f2f2f2', '#d4af37']], skBolt: ['arc', ['#ffffff', '#ffe600']], skZen: ['petal', ['#e8f7e4', '#7fbf7a']], skHyperion: ['star', ['#ffd6ff', '#c23dff']], skLegend: ['star', ['#fff6d0', '#ffb300']], skTitan: ['spark', ['#f0f3f7', '#c4cfdb', '#7c8796']], skZenith: ['star', ['#ffffff', '#4db8ff', '#ffe27a']], skSingularity: ['smoke', ['#a14dff', '#3a0a6a', '#0a0314']], skAbsolute: ['rainbow', ['#fff']],   // 3.81   // 3.79
  skClassic: ['spark', ['#ffe9a8', '#ffffff', '#ffb347']], skNeon: ['arc', ['#ff3df0', '#2de2ff']], skGold: ['glitter', ['#fff3b0', '#ffd24d', '#e8b923']],
  skIce: ['flake', ['#ffffff', '#8fdcff', '#bdeeff']], skLava: ['ember', ['#ffee55', '#ff7a00', '#ff3d00']], skGalaxy: ['star', ['#a86bff', '#38e8ff', '#ffffff']],
  skPlasma: ['arc', ['#00ffa6', '#0a7bff', '#c8fff0']], skRainbow: ['rainbow', ['#fff']], skVoid: ['smoke', ['#b266ff', '#5a1a9a', '#2a0a4a']],
  skDivine: ['star', ['#ffffff', '#ffe58a', '#ffc93d']], skCandy: ['glitter', ['#ff5ca8', '#ffffff', '#ffb3d9']], skEmerald: ['flake', ['#b9ffd6', '#2ecc71', '#ffffff']],
  skSakura: ['petal', ['#ffd1e8', '#ff7ab8', '#ffffff']], skToxic: ['bubble', ['#b6ff00', '#7dff3a', '#1f9b00']], skOcean: ['drop', ['#5ee7ff', '#aef0ff', '#2a90d0']],
  skAurora: ['spark', ['#4dffb8', '#ff5cd6', '#7a5cff']], skEternity: ['star', ['#ffffff', '#7de8ff', '#ffd6f7']], skEclipse: ['spark', ['#ffcf40', '#ff8a00', '#fff3b8']],
  skNebula: ['star', ['#ff6ad5', '#7a5cff', '#ffb3f2']], skSolar: ['ember', ['#fff7a0', '#ff3d00', '#ffb300']], skQuasar: ['arc', ['#ffffff', '#0a5cff', '#7df3ff']],
  skPrism: ['rainbow', ['#fff']], skBlackhole: ['smoke', ['#ff8a1f', '#7a3000', '#1a0a00']], skSupernova: ['spark', ['#ffffff', '#5c6bff', '#ff5c5c']],
  skCosmos: ['star', ['#9fe8ff', '#4a5cff', '#ffffff']], skOmega: ['star', ['#ffffff', '#ff5cd6', '#ffd34d']],
  skFan: ['spark', ['#cfd8e3', '#ffffff']], skFanRgb: ['rainbow', ['#fff']], skFanLiq: ['drop', ['#aef0ff', '#0a7bff', '#5ee7ff']], skFanJet: ['ember', ['#ffffff', '#ff8a1f', '#ff7a00']],
  skFanDaisy: ['petal', ['#ffffff', '#ffd21f']], skFanPizza: ['glitter', ['#ffcf5a', '#e8452c', '#fff0a0']], skFanWood: ['glitter', ['#c98a4b', '#e0b040', '#f1dca0']],
  skFanGear: ['spark', ['#e1e6ee', '#ffffff', '#ffcf6a']], skFanStealth: ['arc', ['#7fa0ff', '#3b4a66', '#c8d6ff']], skFanSun: ['ember', ['#ffe14d', '#ffb300', '#fff3b0']],
  skFanStar: ['star', ['#f2f5fa', '#d9414f']], skFanBlackGold: ['glitter', ['#ffd34d', '#ffc928', '#fff3b0']], skFanSnow: ['flake', ['#ffffff', '#7fd8ff']],
  skFanTurbine: ['spark', ['#e8edf3', '#8d98a8', '#ffffff']], skFanOrbit: ['star', ['#f1dca0', '#caa24a', '#ffffff']], skFanCopper: ['ember', ['#ff9a4d', '#c4561a', '#ffd0a8']],
  skFanCryo: ['flake', ['#ffffff', '#6ec8ff']], skFanLotus: ['petal', ['#ffc2e0', '#ff5cae', '#ffffff']], skFanRuby: ['glitter', ['#ff4d6d', '#ffe27a', '#ffffff']],
  skFanAmethyst: ['star', ['#b266ff', '#e0c0ff', '#ffffff']], skFanPhoenix: ['ember', ['#ffe27a', '#ff3d00', '#ff8a00']], skFanEngine: ['arc', ['#00e0ff', '#d8f4ff', '#ffffff']],
  skFanTower: ['arc', ['#00d4ff', '#eef3f9', '#ffb070']], skAC: ['flake', ['#ffffff', '#8fdcff', '#bdeeff']]
};
const SPK = {cv: null, cx: null, ps: [], last: 0, acc: 0, wasOn: false, hue: 0, dirty: false};
function spSparkMount(stage) {   // the canvas is 128% of the stage (the sparks may leave the stage a little) and never takes a click
  if (!stage || SPK.cv) return;
  const cv = document.createElement('canvas'); cv.className = 'sp-sparks'; cv.setAttribute('aria-hidden', 'true'); stage.appendChild(cv);
  SPK.cv = cv; SPK.cx = cv.getContext('2d');
}
function spSparkClear() {
  SPK.ps.length = 0; SPK.acc = 0; SPK.wasOn = false; SPK.last = 0;
  if (SPK.cx) SPK.cx.clearRect(0, 0, SPK.cv.width, SPK.cv.height);
}
function spSparkFrame(P, w, ang) {   // every animation frame: P = the spinner, w = the real speed, ang = the DRAWN angle (deg)
  const cv = SPK.cv; if (!cv || !P) return;
  const now = performance.now(), dt = Math.min(.05, Math.max(.001, (now - (SPK.last || now)) / 1000)); SPK.last = now;
  const on0 = spResOn(P) && w > 0;
  if (document.hidden) return;   // 3.71: nobody sees it
  if (!on0 && !SPK.ps.length) { SPK.acc = 0; SPK.wasOn = false; if (SPK.dirty) { SPK.dirty = false; SPK.cx.clearRect(0, 0, SPK.cv.width, SPK.cv.height); } return; }   // 3.71: nothing flies: no canvas work at all
  const dpr = Math.min(1.25, window.devicePixelRatio || 1), cw = Math.min(SP_SPK_CV, Math.round(cv.clientWidth * dpr));
  if (cw < 8) return;
  if (cv.width !== cw) { cv.width = cw; cv.height = cw; }
  const C = cw / 2, U = cw / 1.28, cx = SPK.cx, ps = SPK.ps;
  const sk = SP_SKINS[spSkinNow(P)] || SP_SKINS[0], def = SP_SPK[sk.k] || SP_SPK_DEF, kind = def[0], kd = SP_SPK_K[kind], cols = def[1], rb = kind === 'rainbow';
  const on = spResOn(P) && w > 0, k = on ? spResK(P) : 0, n = 3;
  const spawn = () => {
    if (ps.length >= SP_SPK_MAX) return;
    const a = (ang + Math.floor(Math.random() * n) * 360 / n) * Math.PI / 180, ca = Math.cos(a), sa = Math.sin(a);   // a random blade; (ca, sa) = along the blade, (-sa, ca) = the direction it moves
    const r = (.28 + .19 * Math.random()) * U, side = (Math.random() < .5 ? -1 : 1) * (SP_THICK[P.type] || 11) / 100 * U * .5 * Math.random();   // a point on the blade, near its edge
    const vis = Math.min(2.4 * U, spVisW(w) * Math.PI / 180 * r), v0 = vis * (.18 + .3 * Math.random()) * (.6 + .8 * k) + U * .12, out = U * (.15 + .5 * Math.random()) * (.5 + k);
    const life = (.3 + .45 * Math.random()) * kd.lf * (.8 + .6 * k);
    ps.push({x: C + ca * r - sa * side, y: C + sa * r + ca * side, vx: -sa * v0 + ca * out, vy: ca * v0 + sa * out, life, ttl: life,
      sz: (1 + 1.3 * Math.random()) * kd.sz * (.8 + .9 * k) * U / 200, col: rb ? 'h' + Math.round((SPK.hue + Math.random() * 90) % 360) : cols[(Math.random() * cols.length) | 0], rot: Math.random() * 6.28, vr: (Math.random() - .5) * 9});
  };
  const fm = sk.fan ? SP_SPK_FAN : 1;   // 3.71: a cooler throws fewer sparks
  if (on) { SPK.acc += (SP_SPK_RATE + SP_SPK_RATE_K * k) * fm * dt; let c = 0; while (SPK.acc >= 1 && c++ < 8) { SPK.acc -= 1; spawn(); } if (SPK.acc > 3) SPK.acc = 3; } else SPK.acc = 0;
  if (on && !SPK.wasOn) for (let i = 0, nb = Math.round(18 * fm); i < nb; i++) spawn();   // the burst when the resonance starts (3.71: 18, was 34)
  SPK.wasOn = on; SPK.hue = (SPK.hue + dt * 140) % 360;
  cx.clearRect(0, 0, cw, cw);
  SPK.dirty = true;
  if (!ps.length) return;
  cx.globalCompositeOperation = kd.add ? 'lighter' : 'source-over'; cx.lineCap = 'round'; cx.lineJoin = 'round';
  const tl = kd.tl * (1 + k), dm = Math.max(0, 1 - kd.d * dt);
  for (let i = ps.length - 1; i >= 0; i--) {
    const p = ps[i]; p.life -= dt;
    if (p.life <= 0) { ps[i] = ps[ps.length - 1]; ps.pop(); continue; }
    p.vx *= dm; p.vy = p.vy * dm + kd.g * U * dt; p.x += p.vx * dt; p.y += p.vy * dt; p.rot += p.vr * dt;
    const ex = (p.x - C) / C, ey = (p.y - C) / C, rr = Math.sqrt(ex * ex + ey * ey);   // 3.71: SOFT EDGE: a spark fades out before the end of the canvas (no hard cut-off line)
    if (rr >= 1) { ps[i] = ps[ps.length - 1]; ps.pop(); continue; }
    const f = p.life / p.ttl, al = Math.min(1, f * 1.8) * (rr > .72 ? (1 - rr) / .28 : 1), col = p.col[0] === 'h' ? 'hsl(' + p.col.slice(1) + ',100%,62%)' : p.col;
    cx.globalAlpha = al; cx.strokeStyle = col; cx.fillStyle = col;
    if (kind === 'spark' || kind === 'rainbow') {
      cx.lineWidth = Math.max(1, p.sz * (.5 + .5 * f)); cx.beginPath(); cx.moveTo(p.x - p.vx * tl, p.y - p.vy * tl); cx.lineTo(p.x, p.y); cx.stroke();
      if (f > .55) { cx.fillStyle = '#fff'; cx.beginPath(); cx.arc(p.x, p.y, Math.max(.8, p.sz * .5), 0, 6.283); cx.fill(); }
    } else if (kind === 'ember') {
      cx.lineWidth = Math.max(1, p.sz * .5); cx.beginPath(); cx.moveTo(p.x - p.vx * tl, p.y - p.vy * tl); cx.lineTo(p.x, p.y); cx.stroke();
      cx.beginPath(); cx.arc(p.x, p.y, Math.max(.8, p.sz * (.4 + .6 * f)), 0, 6.283); cx.fill();
    } else if (kind === 'flake' || kind === 'glitter') {
      const s = Math.max(1, p.sz * (kind === 'glitter' ? .6 : .8)); if (kind === 'glitter') cx.globalAlpha = al * (.45 + .55 * Math.abs(Math.sin(p.life * 38 + p.rot)));
      { const cr = Math.cos(p.rot), sr = Math.sin(p.rot); cx.setTransform(cr, sr, -sr, cr, p.x, p.y); }
      if (kind === 'flake') { cx.beginPath(); cx.moveTo(0, -s * 1.5); cx.lineTo(s, 0); cx.lineTo(0, s * 1.5); cx.lineTo(-s, 0); cx.closePath(); cx.fill(); } else cx.fillRect(-s, -s, s * 2, s * 2);
      cx.setTransform(1, 0, 0, 1, 0, 0);
    } else if (kind === 'star') {
      const s = Math.max(1.2, p.sz * (.5 + .5 * f)); cx.globalAlpha = al * (.55 + .45 * Math.abs(Math.sin(p.life * 22 + p.rot)));
      { const cr = Math.cos(p.rot), sr = Math.sin(p.rot); cx.setTransform(cr, sr, -sr, cr, p.x, p.y); } cx.beginPath();
      cx.moveTo(0, -s * 1.6); cx.lineTo(s * .28, -s * .28); cx.lineTo(s * 1.6, 0); cx.lineTo(s * .28, s * .28); cx.lineTo(0, s * 1.6); cx.lineTo(-s * .28, s * .28); cx.lineTo(-s * 1.6, 0); cx.lineTo(-s * .28, -s * .28); cx.closePath(); cx.fill(); cx.setTransform(1, 0, 0, 1, 0, 0);
    } else if (kind === 'arc') {
      const sp = Math.hypot(p.vx, p.vy) || 1, px = -p.vy / sp, py = p.vx / sp, j = p.sz * 4;
      cx.lineWidth = Math.max(1, p.sz * .55); cx.beginPath(); cx.moveTo(p.x, p.y);
      for (let q = 1; q <= 4; q++) { const o = (Math.random() - .5) * j; cx.lineTo(p.x - p.vx * tl * q / 4 + px * o, p.y - p.vy * tl * q / 4 + py * o); }
      cx.stroke();
    } else if (kind === 'petal') {
      { const cr = Math.cos(p.rot), sr = Math.sin(p.rot); cx.setTransform(cr, sr, -sr, cr, p.x, p.y); } cx.beginPath(); cx.ellipse(0, 0, Math.max(1.5, p.sz * 1.5), Math.max(1, p.sz * .8), 0, 0, 6.283); cx.fill(); cx.setTransform(1, 0, 0, 1, 0, 0);
    } else if (kind === 'drop') {
      cx.lineWidth = Math.max(1, p.sz * .6); cx.beginPath(); cx.moveTo(p.x - p.vx * tl, p.y - p.vy * tl); cx.lineTo(p.x, p.y); cx.stroke();
      cx.beginPath(); cx.arc(p.x, p.y, Math.max(1, p.sz * .6), 0, 6.283); cx.fill();
    } else if (kind === 'smoke') {
      cx.globalAlpha = al * .38; cx.beginPath(); cx.arc(p.x, p.y, Math.max(2, p.sz * (1.2 + (1 - f) * 2.2)), 0, 6.283); cx.fill();
    } else {   // bubble
      cx.lineWidth = Math.max(1, p.sz * .3); cx.beginPath(); cx.arc(p.x, p.y, Math.max(1.5, p.sz * (.8 + (1 - f) * 1.1)), 0, 6.283); cx.stroke();
    }
  }
  cx.globalAlpha = 1; cx.globalCompositeOperation = 'source-over';
}

/* coasting: up to level 10 the old formula (-7% per level), after that every level makes the drag 6% smaller (never below 2%) */
const spCoastK = (lvl, pres, skDrag, tr) => { tr = tr || 1; return Math.max(SP_COAST_FLOOR * tr, (lvl <= 10 ? 1 - SP_COAST_STEP * lvl : (1 - SP_COAST_STEP * 10) * Math.pow(.96, lvl - 10)) * spPCoast(pres || 0) * (1 - (skDrag || 0) * .5) * tr); };   // 3.52: weaker levels (-3.5%, then x0.96), a skin gives half of its drag bonus, floor 28%, tr = tree (Bearings)
const spKickF = lvl => 1 + SP_KICK_STEP * lvl;
const spCoinsPerTurn = lvl => 1 + lvl;
const spCritMul = P => SP_CRIT_MUL + SP_JACK_STEP * ((P && P.gJack) || 0) + spHCrit(P) ;   // 3.90: + LUCKY STAR   // 3.59: + HYPERCHARGE        // 3.47: what a lucky turn pays (x5, +0.5 per JACKPOT level)
const spCritP = (lvl, pres, skCrit) => Math.min(SP_CRIT_MAXP, SP_CRIT_STEP * lvl + spPCrit(pres || 0) + (skCrit || 0));
const spBonusF = lvl => 1 + SP_BONUS_STEP * lvl;
const spResonF = lvl => 1 + SP_RESON_STEP * lvl;
const spMotorMs = (lvl, P) => SP_MOTOR_SEC * 1000 * lvl * (P ? spTMot(P) : 1);
const spDiscF = lvl => 1 - SP_DISC_STEP * Math.min(SP_DISC_MAXL, lvl);

const spTorque = (w, MX) => { const r = MX > 0 ? w / MX : 0; if (r <= SP_TQ_FROM) return 1; const x = Math.min(1, (r - SP_TQ_FROM) / (1 - SP_TQ_FROM)); return 1 - SP_TQ_DROP * x * x; };   // 3.54: 1 = full push, falls smoothly towards 0.3 at the top speed
/* one click: the faster it spins, the bigger the push; PUSH POWER makes both the flat push and the multiplier bigger */
function spKickW(P, w) {
  const kl = P.upKick;
  const MX = spMaxW(P), cl = spPL(P, 'xCold'), cold = (cl && w < SP_PX_COLD_AT * MX) ? 1 + spPxV('xCold') * cl : 1;   // 3.65 COLD START
  const gain = w * (SP_KICK_MUL - 1 + Math.min(.2, .006 * kl)) + SP_KICK_ADD * spKickF(kl) * spPKick(spPres(P)) * spTKick(P) * (1 + (spSkB(P).kick || 0));
  return Math.min(MX, w + gain * cold * spTorque(w, MX));   // 3.54: less push at high revs
}
/* 3.37: a real click (can push twice with the DOUBLE CLICK gadget) and a click of the AUTOCLICKER (stronger with AUTOCLICKER POWER; it never starts the motor, the page decides that) */
const spEchoP = lvl => Math.min(SP_ECHO_MAXP, SP_ECHO_STEP * lvl);
/* 3.72 AUTO-SPIN */
const spAfkFrac = (P, lvl) => SP_AFK_SPD0 + SP_AFK_SPD_STEP * (lvl === undefined ? spNL(P, 'aspd') : lvl);   // the steady speed as a part of the top speed (WITHOUT the resonance)
const spAfkCoinF = (P, lvl) => 1 + SP_AFK_COIN_STEP * (lvl === undefined ? spNL(P, 'acoin') : lvl);
const spFlyF = P => { const l = spNL(P, 'afly'); return l ? 1 + SP_FLY_STEP * l * Math.min(1, SPG.fly / SP_FLY_RAMP) : 1; };   // 3.73 FLYWHEEL: the coin multiplier right now (SPG.fly = seconds of auto-spin without a break)
const spFlyMax = (P, lvl) => 1 + SP_FLY_STEP * (lvl === undefined ? spNL(P, 'afly') : lvl);
const spAfkMul = P => spAfkCoinF(P) * spFlyF(P);   // AUTO COINS x FLYWHEEL
const spAfkGenRate = P => { const l = spNL(P, 'agen'); return l ? l * SP_AFK_GEN_STEP * spIdleInc(P) * spAfkMul(P) : 0; };   // coins a second
function spAfkAdvance(P, w, dt) { const tg = spAfkFrac(P) * spMaxBase(P); return w + (tg - w) * (1 - Math.exp(-SP_AFK_EASE * dt)); }
function spManualClick() { const P0 = arguments[0]; if (P0 && P0.chA && typeof spChNoHand === 'function' && spChNoHand(P0)) return arguments[1]; arguments[0] = spSgP(arguments[0]); return spManualClick$.apply(null, arguments); }   // 3.97: ZEN challenge: no hand clicks
function spManualClick$(P, w) {
  if (spAfkOn(P)) return w;
  if (P.su === 2) spSurgeFire(P);   // 4.03: a ready SURGE goes off on the next click (the click itself still pushes)   // 3.72: in the AUTO-SPIN clicks do nothing
  const zl = spPL(P, 'xZero'); if (zl) SPZ.until = performance.now() + zl * spPxV('xZero') * 1000;   // 3.65 WEIGHTLESS: no drag for a while after a click
  w = spKickW(P, w);
  if (P.gEcho && Math.random() < spEchoP(P.gEcho)) w = spKickW(P, w);
  const cb = spNL(P, 'combo'); if (cb) { const now = performance.now(); SPZ.combo = (SPZ.combo > 0 && now - SPZ.comboAt <= spComboWin(cb) * 1000) ? Math.min(SP_COMBO_MAX, SPZ.combo + 1) : 1; SPZ.comboAt = now; }   // 3.66 COMBO: only YOUR clicks (not the autoclicker's)
  return w;
}
function spAutoClick(P, w) {
  if (spAfkOn(P)) return w;   // 3.72
  const f = (1 + SP_APOW_STEP * P.gPow) * spTAPow(P), push = x => { const k = spKickW(P, x); return Math.min(spMaxW(P), x + (k - x) * f); };
  w = push(w);
  if (P.gEcho && Math.random() < spEchoP(P.gEcho)) w = push(w);
  return w;
}
/* 3.55 MOUSE SPIN (setting "mouse" = 1): instead of clicking / holding the centre you drag the mouse in circles (clockwise) around the spinner.
   Every degree of the mouse arc pushes the spinner (same upgrades / skin / prestige as a click, same torque curve); the motor starts when you let go. */
const SP_MOUSE_K = 2.6;   // 4.07: boosted mouse/touch swipe response (was 1.1)
function spMouseGain(P, w, deg) { const MX = spMaxW(P); return Math.min(MX, w + deg * SP_MOUSE_K * spKickF(P.upKick) * spPKick(spPres(P)) * spTKick(P) * (1 + (spSkB(P).kick || 0)) * spTorque(w, MX)); }
function spMouseWire(el, o) {   // o: {on, ok, center, add(deg), end, press, release}
  let id = null, last = 0, lastT = 0, history = [];
  el.addEventListener('pointerdown', e => {
    if (e.button > 0 || !(o.ok ? o.ok() : o.on())) return;
    const c = o.center();
    last = Math.atan2(e.clientY - c.y, e.clientX - c.x);
    lastT = performance.now();
    history = [{t: lastT, a: last, d: 0}];
    id = e.pointerId;
    try { el.setPointerCapture(id); } catch (_) {}
    e.preventDefault();
    if (typeof o.press === 'function') o.press(e);
  }, false);
  el.addEventListener('pointermove', e => {
    if (id === null || e.pointerId !== id) return;
    const now = performance.now();
    const c = o.center(), dx = e.clientX - c.x, dy = e.clientY - c.y;
    if (Math.hypot(dx, dy) < 6) return;
    const a = Math.atan2(dy, dx);
    let d = (a - last) * 180 / Math.PI;
    last = a;
    if (d > 180) d -= 360;
    if (d < -180) d += 360;
    const absD = Math.abs(d);
    lastT = now;
    history.push({t: now, a: a, d: absD});
    if (history.length > 7) history.shift();
    if (absD > 0) o.add(Math.min(absD * 1.8, 180));
  });
  const up = e => {
    if (id === null || (e && e.pointerId !== undefined && e.pointerId !== id)) return;
    id = null;
    if (typeof o.release === 'function') o.release(e);
    const now = performance.now();
    // Compute release flick velocity over the last 130ms
    const recent = history.filter(h => now - h.t < 130);
    if (recent.length >= 2) {
      let totalDeg = 0;
      for (let i = 0; i < recent.length; i++) totalDeg += recent[i].d || 0;
      const duration = Math.max(0.02, (now - recent[0].t) / 1000);
      const flickSpeed = totalDeg / duration; // degrees per second
      if (flickSpeed > 180) {
        // One-swipe flick launch: inject momentum directly into the spinner
        o.add(Math.min(flickSpeed * 0.55, 1200));
        try { if (typeof haptic === 'function') haptic(25); } catch (_) {}
      }
    }
    history = [];
    o.end();
  };
  ['pointerup', 'pointercancel', 'lostpointercapture'].forEach(ev => el.addEventListener(ev, up));
}

/* one animation step: charging (holding the centre, or the motor is running) speeds up, otherwise the spinner coasts */
function spAdvance() { const P0 = arguments[0]; if (P0 && P0.chA && typeof spChAdvance === 'function') spChAdvance(P0, arguments[1], arguments[2], arguments[3]); arguments[0] = spSgP(arguments[0]); return spAdvance$.apply(null, arguments); }   // 3.97: speed time for the MARATHON; ZEN: no hold
function spAdvance$(P, w, dt, charging) {
  if (spAfkOn(P)) return spAfkAdvance(P, w, dt);   // 3.72 AUTO-SPIN: the speed is led to a steady one
  if (w > SPZ.pk) SPZ.pk = w;   // 3.65: the peak speed of this spin (SECOND WIND)
  const MX = spMaxW(P), sk = spSkB(P);
  if (charging) w = Math.min(MX, w + spTorque(w, MX) * spHoldF(P) * (SP_KICK_ADD * 1.8 * spKickF(P.upKick) * spPKick(spPres(P)) * spTKick(P) * (1 + (sk.kick || 0)) + Math.max(150, w) * SP_HOLD_ACCEL * spTGrip(P) * (1 + .03 * P.upKick)) * dt);   // 3.66: x CHARGE
  else if (w > 0 && !(SPZ.until > performance.now())) { let k = spCoastK(P.upCoast, spPres(P), (sk.drag || 0), spTBear(P)); /* 3.85: NEUTRON CORE */ const gy = spNL(P, 'gyro'); if (gy && w >= SP_GYRO_AT * MX) k *= spGyroF(gy); /* 3.66 GYROSCOPE */ w -= (w * SP_FRICTION * k + SP_BRAKE * k) * dt; if (w < 3) w = spWind(P); }
  return w > MX ? MX : w;
}
/* n full turns at speed w -> coins. COINS PER TURN is the base, then x5 for lucky turns, x COIN BONUS, x RESONANCE (fast spinning), x PRESTIGE (3.36). Fractions are carried over. */
let spCarry = 0;
function spEarn() { const P0 = arguments[0]; arguments[0] = spSgP(arguments[0]); const r = spEarn$.apply(null, arguments); if (P0 && P0.chA && typeof spChTurns === 'function') spChTurns(P0, arguments[1]); return r; }   // 3.97: the turns of a challenge
function spEarn$(P, n, w) {
  const p = spCritP(P.upCrit, spPres(P), spSkB(P).crit); let crits = 0;
  if (p > 0) { if (n <= 40) { for (let i = 0; i < n; i++) if (Math.random() < p) crits++; } else crits = Math.round(n * p); }
  const fast = w >= SP_RESON_AT * spMaxBase(P) - 1;   // 3.62: MINI RESONANCE counts from the speed WITHOUT the resonance
  const gl = spPL(P, 'xGold'); let gold = 0;   // 3.65 GOLDEN TURN: every 20th turn pays more
  if (gl) { const t = SPZ.cnt + n; gold = Math.floor(t / SP_GOLD_EVERY); SPZ.cnt = t % SP_GOLD_EVERY; }
  const cn = spNL(P, 'chain');   // 3.66 CHAIN REACTION: every lucky turn may trigger the next one
  if (cn && crits > 0) {
    const pc = spChainP(cn);
    if (crits <= 40) { let extra = 0; for (let i = 0; i < crits; i++) { let k = 0; while (k < SP_CHAIN_MAX && Math.random() < pc) k++; extra += k; } crits += extra; } else crits = Math.round(crits * (1 + spChainAvg(cn)));
  }
  const cbl = spNL(P, 'combo'), warm = cbl ? 1 + SP_COMBO_STEP * cbl * spComboNow(P) : 1, kin = 1;   // 3.66 COMBO
  const raw = (n + crits * (spCritMul(P) - 1) + gold * (spGoldMul(gl) - 1)) * spCoinsPerTurn(P.upCoin) * spBonusF(P.upBonus) * (fast ? spResonF(P.upReson) : 1) * warm * kin * spCoinMul(P) * spRushMul(P) * (spAfkOn(P) ? spAfkMul(P) : 1) + spCarry;   // 3.72: x AUTO COINS in the AUTO-SPIN (3.73: x FLYWHEEL)
  //   // 3.37: prestige x skin
  const gain = Math.floor(raw); spCarry = raw - gain;
  return {gain, crits};
}

/* price of the NEXT level (lvl = current level): up to level 10 x1.55 per level, then x1.22 per level */
const SP_UP_PRICE_K = 0.9;   // 3.7: all ordinary upgrades and gadgets cost 10% less (one number: change it to make them cheaper / dearer)
function spCostOf(base, lvl, g) {   // 3.61: g = [growth up to level 10, growth after it] (an upgrade may have its own, steeper one)
  g = g || [1.47, 1.2];   // 3.7: a bit flatter (3.43-3.69: 1.55 / 1.22)
  const c = SP_UP_PRICE_K * (lvl < 10 ? base * Math.pow(g[0], lvl) : base * Math.pow(g[0], 10) * Math.pow(g[1], lvl - 10));
  return c >= 1e300 ? Infinity : (c < 1e6 ? Math.round(c / 10) * 10 : Math.round(c));
}
function spPriceOf(P, u, lvl) {   // 3.90: in the singularity the price is 100 times smaller (rounded up, at least 1 stardust)
  if (P && P.chA && typeof spChBlocks === 'function' && spChBlocks(P, u)) return Infinity;   // 3.97: this kind of upgrade is closed in the challenge
  let c = spPriceOf$(spSgP(P), u, lvl); if (P && P.su !== 2 && lvl >= (u.cap || 0) && typeof spS2Mul === 'function') c *= spS2Mul(u);   // 3.98: stage II levels cost x10
  return (P && P.su === 2 && Number.isFinite(c)) ? Math.max(1, Math.ceil(c / SP_SG_DIV)) : c;
}
function spPriceOf$(P, u, lvl) {   // with the DISCOUNT upgrade (it does not discount itself), the prestige discount and (3.37) the skin discount: those two are for every upgrade and gadget
  let c = spCostOf(u.base, lvl, u.g);
  if (!Number.isFinite(c)) return c;
  if (u.need) { c *= Math.min(1e100, Math.pow(SP_GATE_GROW, spPres(P))); c = c >= 1e300 ? Infinity : c; if (!Number.isFinite(c)) return c; }   // 3.43: upgrades that open by turns get dearer with every prestige
  const f = Math.max(.12, spPDisc(spPres(P)) * (u.id === 'disc' || !P.upDisc ? 1 : spDiscF(P.upDisc)) * (1 - (spSkB(P).disc || 0)) * spTDisc(P));
  if (f >= 1) return c;
  const d = c * f;
  return d < 1e6 ? Math.max(10, Math.round(d / 10) * 10) : Math.round(d);
}
/* 3.43: the real level cap. LUCKY TURN stops being useful when its chance reaches 50% (prestige and the skin add chance too), COASTING when the drag reaches its floor:
   before, you could keep paying for levels that did nothing. A level you already have above the cap is kept. */
function spCapOf(P, u) {
  P = spSgP(P);
  if (u.id === 'crit') { const sk = spSkB(P); return Math.max(0, Math.min(u.cap, Math.ceil((SP_CRIT_MAXP - spPCrit(spPres(P)) - (sk.crit || 0)) / SP_CRIT_STEP - 1e-9))); }
  if (u.id === 'coast') { const sk = spSkB(P); for (let l = 0; l < 100; l++) if (spCoastK(l, spPres(P), sk.drag, spTBear(P)) <= SP_COAST_FLOOR * spTBear(P) + 1e-7) return l; return 100; }   // 3.84: never above 100
  return (u.cap || 0) + (typeof spS2Cap === 'function' ? spS2Cap(P, u) : 0);   // 3.98: + the stage II levels
}
/* how many levels can be bought now and what they cost together (n = 0: nothing; cost = price of the next level; maxed = the cap is reached) */
const spNeedOf = (P, u) => u.need || 0;   // 3.47: the unlock turns are THE SAME on every prestige (3.43-3.46: they grew with the prestige price, so late prestiges opened upgrades and gadgets very late)
function spLocked(P, u) { P = spSgP(P); return spPres(P) < 1 && spNeedOf(P, u) > spTurnsOf(P); }   // 3.66: the turn limits work ONLY until the first prestige; after it everything is open at once (3.38: not open yet = turns since the last prestige)
function spPlan(P, u, mode) {
  const lvl = spLv(P, u), ucap = spCapOf(P, u), capd = u.cap > 0 || u.id === 'coast', cap = capd ? ucap : SP_LVL_CAP, want = mode === 'max' ? 1000 : mode;   // 3.45: capd = has a cap (a cap of 0 means MAXED, e.g. the skin already gives the 50% lucky turn chance)
  if (capd && lvl >= cap) return {n: 0, cost: 0, maxed: true};
  if (spLocked(P, u)) return {n: 0, cost: spPriceOf(P, u, lvl), maxed: false, locked: true};
  let n = 0, total = 0;
  while (n < want && lvl + n < cap) {
    const c = spPriceOf(P, u, lvl + n);
    if (!Number.isFinite(c) || total + c > spBal(P)) break;
    total += c; n++;
  }
  return n ? {n, cost: total, maxed: false} : {n: 0, cost: spPriceOf(P, u, lvl), maxed: false};
}
const spCanBuy = P => SP_UPS.some(u => u.grp !== 'gad' && u.grp !== 'afk' && spPlan(P, u, 1).n > 0);
const spCanAfk = P => SP_AFKS.some(u => spPlan(P, u, 1).n > 0);   // 3.72
const spCanGad = P => SP_UPS.some(u => u.grp === 'gad' && spPlan(P, u, 1).n > 0);   // 3.37: something to buy in the GADGETS tab
const spCanSkin = P => SP_SKINS.some((s, i) => !s.ach && !spHasBit(P.skins, i) && s.price <= P.coins);
function spDoBuy(P, id, mode) {   // changes P; returns the plan that was bought or null
  const u = SP_UPS.find(x => x.id === id); if (!u) return null;
  const pl = spPlan(P, u, mode);
  if (!pl.n) return null;
  spPay(P, pl.cost); spSetLv(P, u, spLv(P, u) + pl.n);
  const free = spSg(P) ? 0 : spGiftRoll(P); if (free) P.coins = Math.min(SP_COIN_CAP, P.coins + pl.cost);   // 3.66 GIFT OF THE UNIVERSE
  return {u, n: pl.n, cost: pl.cost, free};
}
/* 3.62 BUY ALL: scope = 'up' (UPGRADES tab) | 'gad' (GADGETS tab) | 'hy' (HYPERCHARGE tab).
   Every step buys ONE level of the cheapest thing that can be bought right now, then the prices are counted again (a bought DISCOUNT makes the rest cheaper, caps and unlocks are re-checked),
   so the order is always from the cheapest to the dearest and the coins can never go below zero: a level is bought only when its price <= the coins that are left.
   Returns {levels, cost, ids: [ids that got something]} or null when nothing could be bought. Only coins and the levels of this scope are changed. */
const SP_BUYALL_STEPS = 6000;   // a safety stop (a huge pile of coins buys a few hundred levels; if it stops here just press again)
function spDoBuyAll(P, scope) {
  const list = scope === 'hy' ? SP_HY : scope === 'px' ? SP_PX : scope === 'afk' ? SP_AFKS : SP_UPS.filter(u => u.grp !== 'afk' && (u.grp === 'gad') === (scope === 'gad'));
  if ((scope === 'hy' && !spHyUnlocked(P)) || (scope === 'px' && !spPxUnlocked(P))) return null;
  let levels = 0, cost = 0; const ids = [];
  for (let step = 0; step < SP_BUYALL_STEPS; step++) {
    let best = null, bestC = Infinity;
    for (const u of list) {
      const pl = scope === 'hy' ? spHyPlan(P, u, 1) : scope === 'px' ? spPxPlan(P, u, 1) : spPlan(P, u, 1);
      if (pl.n > 0 && pl.cost < bestC) { best = u; bestC = pl.cost; }
    }
    if (!best || !(bestC <= spBal(P))) break;
    spPay(P, bestC); cost += bestC; levels++;
    if (scope !== 'hy' && scope !== 'px' && !spSg(P) && spGiftRoll(P)) { P.coins = Math.min(SP_COIN_CAP, P.coins + bestC); cost -= bestC; }   // 3.66 GIFT OF THE UNIVERSE
    if (scope === 'hy') P.hy = (P.hy || 0) + Math.pow(SP_HY_BASE, best.i); else if (scope === 'px') P.px = (P.px || 0) + Math.pow(SP_PX_BASE, best.i); else spSetLv(P, best, spLv(P, best) + 1);
    if (!ids.includes(best.id)) ids.push(best.id);
  }
  return levels ? {levels, cost, ids} : null;
}
const spCanAll = (P, scope) => scope === 'afk' ? spCanAfk(P) : scope === 'px' ? spCanPx(P) : scope === 'hy' ? spCanHy(P) : scope === 'gad' ? spCanGad(P) : spCanBuy(P);
function spDoSkin(P, i) {   // 'sel' = chosen, 'buy' = bought and chosen, 'no' = not enough coins
  const s = SP_SKINS[i]; if (!s) return 'no';
  if (s.sg) { if (!spSg(P) || !spOwns(P, i)) return 'no'; if (spSgSkinIdx(P) === i) return 'same'; spSgSkinSet(P, i); return 'sel'; }   // 3.88: a cosmic skin (only inside the singularity)
  if (spSg(P)) return 'no';
  if (P.chA && s.ach) return 'no';   // 4: an eternal skin cannot even be put on in a challenge
  if (spOwns(P, i)) { if (i < SP_MASK_BITS && !spHasBit(P.skins, i)) P.skins += spBit(i); if (P.skin === i) return 'same'; P.skin = i; return 'sel'; }   // 3.57: an achievement skin gets its bit when it is first chosen (so the choice survives a reload)
  if (s.ach || P.coins < s.price) return 'no';
  P.coins -= s.price; P.skins += spBit(i); P.skin = i; return 'buy';
}
/* 3.36: the prestige. Resets EVERYTHING (coins, turns, record, all upgrade levels, 3.37: all gadget levels too, bought skins) and keeps only the widget size and the number of prestiges.
   The spinner gets the new leg at once (the type is set to the highest unlocked one; the settings let you go back to fewer legs). Returns {pres, legs} or null. */
function spDoPrestige(P, refund, k) {
  if (spSg(P)) return null;   // 3.87: no prestige inside the singularity   // 3.52: refund = true returns all spent prestige points (the tree is emptied). 3.83: k = how many prestiges at once (1 by default, 'max' = all that the turns pay for)
  const kmax = spPresMaxK(P), n = k === 'max' ? kmax : (Math.floor(k) || 1);
  if (n < 1 || n > kmax) return null;
  if (P.chA && typeof spChPrestige === 'function') spChPrestige(P);   // 3.97: a prestige breaks a no-prestige challenge
  const before = spPres(P);
  P.pres = before + n; if (refund) P.pt = 0; if (P.su) spSdGive(P, Math.round(n * (1 + Math.floor(P.pres / 5)) * spSdCometMul(P))); /* 3.85: a prestige pays stardust */
  const keep = spHeirKeep(P), afk = spAfkOn(P);   // 3.66 HEIRLOOM (before the levels are reset); 3.72: the AUTO-SPIN switch is kept
  P.coins = Math.min(SP_COIN_CAP, spPStart(P.pres) + keep); P.best = 0; P.turns = 0; P.px = 0;   // 3.47: a head start of coins that grows with the prestige
  P.hy = 0;   // 3.61: HYPERCHARGE is NOT permanent any more: a prestige resets it like everything else in a run
  SP_UPS.forEach(u => { P[u.f] = 0; }); spAfkSet(P, afk);
  P.skins = spKeepMask(P); if (!spOwns(P, P.skin)) P.skin = 0;   // 3.57: ETERNAL skins stay
  P.type = spTypeMax(P);
  spCarry = 0; spResReset(); spPxReset();
  return {pres: P.pres, k: n, legs: SP_LEGS[P.type], hy: before < SP_HY_NEED && P.pres >= SP_HY_NEED, px: before < SP_PX_NEED && P.pres >= SP_PX_NEED, mini: before < SP_MINI_NEED && P.pres >= SP_MINI_NEED};   // 3.59: hy = HYPERCHARGE has just opened
}
/* 3.52: EMPTY PRESTIGE - available at any moment: the run is reset like in a prestige, but NO prestige is gained; all spent points come back. The legs stay as they are. */
function spDoEmpty(P) {
  if (spSg(P)) return null;   // 3.87
  const afk = spAfkOn(P), keep = spHeirKeep(P);   // 3.66 HEIRLOOM; 3.72: the AUTO-SPIN switch is kept
  P.pt = 0; P.coins = Math.min(SP_COIN_CAP, spPStart(spPres(P)) + keep); P.best = 0; P.turns = 0; P.hy = 0; P.px = 0;   // 3.61: the empty prestige resets HYPERCHARGE too
  SP_UPS.forEach(u => { P[u.f] = 0; }); spAfkSet(P, afk);
  P.skins = spKeepMask(P); if (!spOwns(P, P.skin)) P.skin = 0; P.type = Math.min(P.type || 0, spTypeMax(P)); spCarry = 0; spResReset(); spPxReset();
  return {pres: spPres(P), legs: SP_LEGS[P.type]};
}
/* 3.6: FULL RESET of the spinner (settings > button): everything is zero like a new game (coins, record, turns of all time, upgrades, gadgets, skins, prestiges, tree, HYPERCHARGE).
   Kept: the widget size, the mouse switch and the leaderboard identity (id / nickname / on-off). */
const SP_WIPE_KEEP = ['size', 'mouse', 'lbIdA', 'lbIdB', 'lbNickA', 'lbNickB', 'lbOff'];
function spDoWipe(P) {
  Object.keys(P).forEach(k => { if (!SP_WIPE_KEEP.includes(k)) P[k] = 0; });
  P.skins = 1; P.skin = 0; P.type = 0; spCarry = 0; spResReset(); spPxReset();
  return {};
}
/* 3.41: turns of all time. Old saves have no such number: the best guess is the turns of this run plus 100 000 for every prestige made (that is what a prestige cost before). */
const SP_LB_MAXN = 9e15, SP_LB_NICKN = Math.pow(65, 8) - 1;   // ids are random numbers below 9e15 (safe integers); a nickname is 8 + 8 characters, every one of 65 values
function spTotOf(o, turns, pres) {
  const t = Number.isFinite(o.tot) ? Math.min(SP_TURN_CAP, Math.max(0, Math.round(o.tot))) : 0;
  return Math.max(t, o.tot === undefined ? turns + pres * SP_PRES_NEED : turns);
}
/* the same checks the host does: a flat object of plain numbers */
/* 3.84: the six upgrades that had no cap are cut to level 100. The coins paid for the levels above 100 come back (the plain price, without discounts; never above SP_COIN_CAP). Returns the refund. */
const SP_UNCAPPED = [['upMax', 100, undefined], ['upKick', 80, undefined], ['upCoast', 25000, [1.52, 1.22]], ['upCoin', 150, undefined], ['upBonus', 1400, undefined], ['upReson', 16000, undefined]];
function spMigrate84(P) {
  if (!P) return 0;
  let refund = 0;
  SP_UNCAPPED.forEach(a => {
    const L = Math.floor(P[a[0]] || 0); if (L <= 100) return;
    for (let i = 100; i < L && refund < SP_COIN_CAP; i++) { const c = spCostOf(a[1], i, a[2]); if (!Number.isFinite(c)) { refund = SP_COIN_CAP; break; } refund += c; }
    P[a[0]] = 100;
  });
  if (refund > 0) P.coins = Math.min(SP_COIN_CAP, Math.round((P.coins || 0) + Math.min(refund, SP_COIN_CAP)));
  return refund;
}
function spSanitize(o) { const raw = Object.assign({}, (o && typeof o === 'object') ? o : {}); spMigrate84(raw); return (r => { spMigrate83(r); return r; })(spSanitize0(raw)); }   // 3.83: the AUTO levels are cut away and refunded
/* 3.91: the old 3.90 stardust upgrades (and the ladder copy of the normal upgrades) are gone: everything spent on them comes back as stardust, once */
const SP_SD_OLD = [[40, 1.38], [200, 1.42], [60, 1.38], [90, 1.4], [450, 1.42], [500, 1.45], [400, 1.42], [800, 1.45], [250, 1.4], [300, 1.42], [600, 1.42], [12000, 1.5], [2000, 1.45], [3000, 1.45], [350, 1.4], [150, 1.4], [5000, 1.5], [120, 1.38]];
function spMig91(o) {
  let back = 0; const f = ['sdl', 'sdm', 'sdx'];
  SP_SD_OLD.forEach((a, i) => { const part = i < 8 ? 0 : i < 12 ? 1 : 2, lv = Math.floor((o[f[part]] || 0) / Math.pow(32, i % 8)) % 32; for (let k = 0; k < lv; k++) back += Math.max(1, Math.round(a[0] * Math.pow(a[1], k))); });
  back += spSgLadderSpent(o);
  o.sdl = 0; o.sdx = 0; o.sdm = Math.floor((o.sdm || 0) / SP_SG_MUL) * SP_SG_MUL; o.sgA = 0; o.sgB = 0; o.sgC = 0; o.sgD = 0;
  o.sd = Math.min(SP_SD_CAP, (o.sd || 0) + back); o.sv = 91;
}
function spSanitize0(o) {
  o = (o && typeof o === 'object') ? o : {};
  if ((Number(o.sv) || 0) < 91) { o = Object.assign({}, o); spMig91(o); }
  const num = (v, lo, hi) => Number.isFinite(v) ? Math.min(hi, Math.max(lo, Math.round(v))) : lo;
  let skins = num(o.skins, 0, 9007199254740991) % Math.pow(2, Math.min(SP_MASK_BITS, SP_SKINS.length)); if (skins % 2 === 0) skins += 1;   // 3.57: no 32-bit operations (bit 0 = classic, always owned)
  const skin = num(o.skin, 0, SP_SKINS.length - 1);
  const pres = num(o.pres, 0, SP_PRES_CAP), tmax = Math.min(SP_LEGS.length - 1, pres);   // 3.36: only the unlocked legs can be chosen
  return {size: (Number.isInteger(o.size) && o.size >= 0 && o.size < SP_SIZE_MAX) ? o.size : 2, best: num(o.best, 0, 9999999), coins: num(o.coins, 0, SP_COIN_CAP),
    upMax: num(o.upMax, 0, SP_LVL_CAP), upCoast: num(o.upCoast, 0, SP_LVL_CAP), upKick: num(o.upKick, 0, SP_LVL_CAP), upCoin: num(o.upCoin, 0, SP_LVL_CAP),
    upCrit: num(o.upCrit, 0, 50), upBonus: num(o.upBonus, 0, SP_LVL_CAP), upMotor: num(o.upMotor, 0, 30), upReson: num(o.upReson, 0, SP_LVL_CAP), upDisc: num(o.upDisc, 0, SP_DISC_MAXL),
    upRes: num(o.upRes, 0, 30), upResT: num(o.upResT, 0, 24), upResR: num(o.upResR, 0, 22),   // 3.64: the resonance upgrades
    gAuto: num(o.gAuto, 0, 30), gPow: num(o.gPow, 0, 30), gEcho: num(o.gEcho, 0, 25), gGen: num(o.gGen, 0, SP_LVL_CAP), gTurbo: num(o.gTurbo, 0, 30), gJack: num(o.gJack, 0, 20), gRain: num(o.gRain, 0, 30),
    turns: num(o.turns, 0, SP_TURN_CAP), type: num(o.type, 0, tmax), pres, pt: spTreeFix(pres, num(o.pt, 0, Math.pow(SP_PT_BASE, SP_TREE_SLOTS) - 1)), skins, skin: ((skin < SP_MASK_BITS && spHasBit(skins, skin)) || spAchOk({pres, tot: spTotOf(o, num(o.turns, 0, SP_TURN_CAP), pres), ac: num(o.ac, 0, Math.pow(2, SP_MASK_BITS) - 1)}, SP_SKINS[skin])) ? skin : 0, ac: num(o.ac, 0, Math.pow(2, SP_MASK_BITS) - 1), sd: num(o.sd, 0, SP_SD_CAP), sgp: num(o.sgp, 0, 9e15), sv: 91, hze: num(o.hze, 0, 7200), hzs: num(o.hzs, 0, 9e15), hzt: num(o.hzt, 0, 9e15), sdx: spSdFix(num(o.sdx, 0, Math.pow(SP_SD_BASE, 8) - 1), 2), sgA: spSgFix(num(o.sgA, 0, 562949953421311), 0), sgB: spSgFix(num(o.sgB, 0, 562949953421311), 1), sgC: spSgFix(num(o.sgC, 0, 562949953421311), 2), sgD: spSgFix(num(o.sgD, 0, 562949953421311), 3), sgT: num(o.sgT, 0, SP_TURN_CAP), sdl: spSdFix(num(o.sdl, 0, Math.pow(SP_SD_BASE, 8) - 1), 0), sdm: (v => spSdFix(v, 1) + (Math.floor(v / 1048576) % 16) * 1048576)(num(o.sdm, 0, 16777215)), cm: num(o.cm, 0, 1e9), sde: num(o.sde, 0, 9e15), su: num(o.su, 0, 2), sdt: num(o.sdt, 0, SP_SD_TURNS),   // 3.85
    tot: spTotOf(o, num(o.turns, 0, SP_TURN_CAP), pres), lbIdA: num(o.lbIdA, 0, SP_LB_MAXN), lbIdB: num(o.lbIdB, 0, SP_LB_MAXN), lbNickA: num(o.lbNickA, 0, SP_LB_NICKN), lbNickB: num(o.lbNickB, 0, SP_LB_NICKN), lbOff: 1, mouse: num(o.mouse, 0, 1), hy: spHyFix(num(o.hy, 0, Math.pow(SP_HY_BASE, SP_HY.length) - 1)), mn: spMiniFix(num(o.mn, 0, Math.pow(SP_MINI_B, SP_MINI_MAX) - 1)), mi: spInvFix(num(o.mi, 0, Math.pow(SP_INV_B, SP_INV_MAX) - 1)), px: spPxFix(num(o.px, 0, Math.pow(SP_PX_BASE, SP_PX.length) - 1)), nx: spNxFix(num(o.nx, 0, SP_NX_MAX)), chA: num(o.chA, 0, 99), chD: num(o.chD, 0, 4503599627370495), cpa: num(o.cpa, 0, 9e15), cpb: num(o.cpb, 0, 9e15), cpc: num(o.cpc, 0, 9e15), cpd: num(o.cpd, 0, 9e15), cpe: num(o.cpe, 0, 9e15), cpf: num(o.cpf, 0, 9e15), cpg: num(o.cpg, 0, 9e15), cph: num(o.cph, 0, 9e15), cqa: num(o.cqa, 0, 9e15), cqb: num(o.cqb, 0, 9e15), cqc: num(o.cqc, 0, 9e15), cqd: num(o.cqd, 0, 9e15), cqe: num(o.cqe, 0, 9e15), wl: num(o.wl, 0, 1073741823), s2: num(o.s2, 0, 1), t2a: (typeof spS2Fix === 'function' ? spS2Fix : v => v)(num(o.t2a, 0, 5.6e14), 0), t2b: (typeof spS2Fix === 'function' ? spS2Fix : v => v)(num(o.t2b, 0, 5.6e14), 1), t2c: (typeof spS2Fix === 'function' ? spS2Fix : v => v)(num(o.t2c, 0, 5.6e14), 2), ...ydZfix(o)};   // 3.97: STAGE II (stage2.js)   // 3.97: CHALLENGES (challenge.js): chA = the active one, chD = done (bits), cpa..cph = progress of each   // 3.66: nx = levels of the 4 newest upgrades / gadgets   // 3.59: hy = HYPERCHARGE levels
}

/* ---------- 3.61 ADMIN TOOLS ----------
   Settings tab > ADMIN TOOLS > password > TEST MODE. On entering, a copy of ALL spinner numbers is made (window.ADMIN_SNAP). While the mode is on:
   - the pages save / send to the host the COPY, never the numbers you are playing with (script.js: stateStr(), spinner-window.js: push()), so nothing of the test reaches the settings file;
   - the leaderboard sends nothing (leaderboard.js);
   - you can change coins, turns, prestiges, levels, skins and speed with the tool buttons, buy / prestige / reset as usual.
   On leaving, the copy is put back and everything is exactly as it was before. If the page is closed or reloaded in the test mode, the saved data is the real one (the copy).
   The password is a plain text here (it is not a protection against someone who opens the files, only against clicking by accident): change it in SP_ADMIN_PASS. */
const SP_ADMIN_PASS = 'yamato';
const spAdminOn = () => !!window.ADMIN_SNAP;
const spAdminCheck = s => String(s || '').trim() === SP_ADMIN_PASS;
function spAdminStart(P) {   // true = the test mode has just started
  if (window.ADMIN_SNAP || !P) return false;
  window.ADMIN_SNAP = JSON.parse(JSON.stringify(P)); spCarry = 0; spResReset(); return true;
}
function spAdminStop(P) {   // true = everything is put back
  const snap = window.ADMIN_SNAP; if (!snap || !P) return false;
  Object.keys(P).forEach(k => { delete P[k]; }); Object.assign(P, snap);
  window.ADMIN_SNAP = null; spCarry = 0; spResReset(); return true;
}
const SP_ADM_TOOLS = [   // [group text key, [[label, tool id], ...]]
  {g: 'admCoins', b: [['+1M', 'c6'], ['+1B', 'c9'], ['+1T', 'c12'], ['+1Qa', 'c15'], ['MAX', 'cmax'], ['0', 'c0']]},
  {g: 'admTurns', b: [['+10K', 't4'], ['+100K', 't5'], ['+1M', 't6'], ['0', 't0']]},
  {g: 'admPres',  b: [['+1', 'p+'], ['\u22121', 'p-'], ['0', 'p0']]},
  {g: 'admUp',    b: [['+10', 'u10'], ['+100', 'u100'], ['0', 'u0']]},
  {g: 'admHy',    b: [['MAX', 'hmax'], ['0', 'h0']]},
  {g: 'admPx',    b: [['MAX', 'xmax'], ['0', 'x0']]},
  {g: 'admRes',   b: [['10 s', 'r10'], ['MAX', 'rmax'], ['0', 'r0']]},   // 3.62: the resonance timer (the speed must stay at the top for the timer to keep running)
  {g: 'admSkins', b: [['ALL', 'sall'], ['1', 's1']]},
  {g: 'admSpeed', b: [['MAX', 'wmax'], ['0', 'w0']]}
];
function spAdmHtml() {
  return '<button id="spAdmBtn" class="wide-btn sp-openwin sp-adm-open" type="button"></button>' +
    '<div id="spAdmLogin" class="lb-nick sp-adm-login" style="display:none"><input id="spAdmPass" type="password" autocomplete="off" spellcheck="false"><button id="spAdmGo" class="lb-set" type="button"></button></div>' +
    '<p id="spAdmErr" class="sp-note sp-adm-err"></p>' +
    '<div id="spAdmBox" class="sp-adm-box" style="display:none"><p id="spAdmNote" class="sp-note"></p>' +
    SP_ADM_TOOLS.map(g => '<div class="sp-sub sp-adm-h" data-k="' + g.g + '"></div><div class="sp-adm-row">' + g.b.map(b => '<button type="button" data-t="' + b[1] + '">' + b[0] + '</button>').join('') + '</div>').join('') +
    '<button id="spAdmExit" class="wide-btn sp-openwin sp-adm-exit" type="button"></button></div>';
}
function spAdminApply(P, id) {   // the number tools (speed tools are done by the pages: they own the animation); false = unknown tool
  let m;
  if ((m = /^c(\d+)$/.exec(id))) { const n = +m[1]; P.coins = n ? Math.min(SP_COIN_CAP, (P.coins || 0) + Math.pow(10, n)) : 0; }
  else if (id === 'cmax') P.coins = SP_COIN_CAP;
  else if ((m = /^t(\d)$/.exec(id))) { const n = +m[1]; if (!n) P.turns = 0; else { const d = Math.pow(10, n); P.turns = Math.min(SP_TURN_CAP, (P.turns || 0) + d); P.tot = Math.min(SP_TURN_CAP, (P.tot || 0) + d); } }
  else if (id === 'p+') { if (spPres(P) < SP_PRES_CAP) { P.pres = spPres(P) + 1; P.type = spTypeMax(P); } }
  else if (id === 'p-') { if (spPres(P) > 0) { P.pres = spPres(P) - 1; P.pt = spTreeFix(P.pres, P.pt || 0); P.type = Math.min(P.type || 0, spTypeMax(P)); } }
  else if (id === 'p0') { P.pres = 0; P.pt = 0; P.type = 0; }
  else if (id === 'u10' || id === 'u100' || id === 'u0') {
    SP_UPS.forEach(u => {
      const lvl = spLv(P, u); if (id === 'u0') { spSetLv(P, u, 0); return; }
      const capd = u.cap > 0 || u.id === 'coast', hi = capd ? Math.max(lvl, spCapOf(P, u)) : SP_LVL_CAP;
      spSetLv(P, u, Math.min(hi, lvl + (id === 'u10' ? 10 : 100)));
    });
  }
  else if (id === 'r10') SPRES.t = Math.max(SPRES.t, spResHold(P));
  else if (id === 'rmax') SPRES.t = spResHold(P) + spResRamp(P);
  else if (id === 'r0') spResReset();
  else if (id === 'hmax') P.hy = SP_HY.reduce((s, u) => s + u.cap * Math.pow(SP_HY_BASE, u.i), 0);
  else if (id === 'h0') P.hy = 0;
  else if (id === 'xmax') P.px = SP_PX.reduce((s, u) => s + u.cap * Math.pow(SP_PX_BASE, u.i), 0);
  else if (id === 'x0') P.px = 0;
  else if (id === 'sall') P.skins = SP_SKIN_MASK;
  else if (id === 's1') { P.skins = 1; P.skin = 0; }
  else return false;
  if (!spOwns(P, P.skin || 0)) P.skin = 0;
  return true;
}

/* ---------- 3.88: THE SINGULARITY IS ITS OWN GAME ----------
   Inside it (P.su === 2) every number of the normal game (upgrade levels, gadgets, prestiges and their tree, HYPERCHARGE, paradoxes, minis, bought / chosen skins ...) reads as 0, so NONE of its bonuses works there: the spinner
   starts from the plain base values and only the STARDUST upgrades (and the cosmic skins of the singularity) change it. spSgP(P) is a view of the player: reads of the kept numbers are real, everything else is 0, writes go through.
   The wrappers around spManualClick / spAdvance / spEarn / spResStep / spPxTurns / spGadgets / spMaxBase / spMaxW give them that view. No coins and no turns of the normal game are earned there (only stardust). */
const SP_SG_KEEP = new Set(['size', 'type', 'su', 'sd', 'sdl', 'sdm', 'sdx', 'sdt', 'sde', 'sgp', 'sv', 'hze', 'hzs', 'hzt', 'sgA', 'sgB', 'sgC', 'sgD', 'sgT', 'turns', 'tot', 'fl', 'mouse', 'lbIdA', 'lbIdB', 'lbNickA', 'lbNickB', 'lbOff']);
const SP_SG_VIEWS = new WeakMap();
function spSgP(P) {
  if (P && P.su !== 2) { const B = (typeof spS2P === 'function') ? spS2P(P) : P; return (P.chA && typeof spChP === 'function') ? spChP(B) : B; }   // 3.97: stage II levels, then the challenge switches   // 3.97: a challenge may switch some bonuses off (challenge.js)
  if (!P || P.su !== 2) return P;
  let v = SP_SG_VIEWS.get(P);
  if (!v) { v = new Proxy(P, {get: (t, k) => { if (typeof k === 'string') { const u = SP_SG_FMAP[k]; if (u) return spSgLv(t, u); if (k === 'nx') return SP_UPS.reduce((c, x) => x.pk === undefined ? c : c + spSgLv(t, x) * spNxQ(x), 0); if (typeof t[k] === 'number' && !SP_SG_KEEP.has(k)) return 0; } return t[k]; }}); SP_SG_VIEWS.set(P, v); }   // 3.90: the upgrade / gadget levels read as the levels of the singularity ladder
  return v;
}
/* the cosmic skins of the singularity (the six skins 68-73; they only work INSIDE it): the chosen one is a number 0-6 in the high part of sdm (the low 20 bits are the levels of the pulsar upgrades) */
const SP_SG_MUL = 1048576;
const spSgSel = P => Math.floor(((P && P.sdm) || 0) / SP_SG_MUL) % 16;
const spSgSkinIdx = P => { const k = spSgSel(P); return k > 0 && SP_SKINS[67 + k] && SP_SKINS[67 + k].sg ? 67 + k : 0; };
function spSgSkinSet(P, i) { const low = (P.sdm || 0) % SP_SG_MUL; P.sdm = low + (i > 0 ? i - 67 : 0) * SP_SG_MUL; }
const spSkinNow = P => spSg(P) ? spSgSkinIdx(P) : (P && P.chA && SP_SKINS[P.skin || 0] && SP_SKINS[P.skin || 0].ach) ? 0 : (   // 4: in a challenge the ETERNAL (achievement) skins do nothing; the skins bought for coins work as always
  (SP_SKINS[(P && P.skin) || 0] && !SP_SKINS[(P && P.skin) || 0].sg) ? ((P && P.skin) || 0) : 0);   // the skin that is drawn / works NOW
/* 4.03: ONE source for the legs: inside the singularity the legs match the skin preview EXACTLY (cosmic skin = 5 blades like spSkinSvg draws; no skin = 3 legs); the normal game uses the prestige type */
const spTypeNow = P => { if (!spSg(P)) return P.type || 0; const i = spSgSkinIdx(P), s = SP_SKINS[i]; return (i > 0 && s && s.fan) ? 3 : 1; };
/* ---------- 3.37: GADGETS and the speed of earning ----------
   spGadgets(P, nowMs) is called often by the page (every animation frame and four times a second); it keeps its own clock, so it can be called as often as you like.
   It returns what happened since the last call: clicks = autoclicker clicks to apply, turbo = the turbo charge starts, coins = coins of the generator. */
const SPG = {fly: 0, pul: 0, ac: 0, last: 0, auto: 0, turbo: 0, carry: 0, rain: 0, rush: 0, pc: 0, sing: 0, zap: 0, mc: 0, mt: 0};
function spGadgetsReset() { SPG.fly = 0; SPG.pul = 0; SPG.ac = 0; SPG.last = 0; SPG.auto = 0; SPG.turbo = 0; SPG.carry = 0; SPG.rain = 0; SPG.rush = 0; SPG.pc = 0; SPG.sing = 0; SPG.zap = 0; SPG.mc = 0; SPG.mt = 0; }
const spHasGad = P => !!((spAfkOn(P) && (spNL(P, 'agen') || spNL(P, 'afly') || spNL(P, 'apul'))) || P.gAuto || P.gGen || P.gTurbo || P.gRain || P.px || spSdL(P, 'sgWell') || spSdL(P, 'sgHawk') || (P.su === 2 && P.hze > 0) || (P.mn && spMiniUnlocked(P)));   // 3.47: any gadget that works by the clock (the pages use this to skip the work)
const spAutoSec = (lvl, pres, P) => lvl ? Math.max(SP_AUTO_ABS, Math.max(SP_AUTO_MIN, SP_AUTO_START * Math.pow(SP_AUTO_K, lvl - 1)) * spPGad(pres || 0) / spTGadF(P)) : 0;   // 3.47: x prestige gadget speed
const spTurboEvery = (lvl, pres, P) => lvl ? Math.max(SP_TURBO_MIN, SP_TURBO_EVERY - SP_TURBO_STEP * (lvl - 1)) * spPGad(pres || 0) / spTGadF(P) : 0;
const spRainEvery = (lvl, pres, P) => lvl ? Math.max(SP_RAIN_MIN, SP_RAIN_EVERY - SP_RAIN_STEP * (lvl - 1)) * spPGad(pres || 0) / spTGadF(P) : 0;   // 3.47: seconds between two coin rains
const spRainSec = (lvl, P) => lvl ? (SP_RAIN_SEC + SP_RAIN_SEC_STEP * (lvl - 1)) * spTRush(P) : 0;                                                    // 3.47: seconds of full-speed income in one rain
const spTurboMs = (lvl, P) => (SP_TURBO_SEC + SP_TURBO_SEC_STEP * lvl) * 1000 * spTTurbo(P);
const spIdleInc = P => spMaxBase(P) / 360 * spCoinsPerTurn(P.upCoin) * spBonusF(P.upBonus) * spCoinMul(P);   // 3.43: coins per second the spinner earns at full speed (no lucky turns / resonance)
const spGenRate = P => P.gGen * SP_GEN_PCT * spIdleInc(P) * spPGen(spPres(P)) * spTGen(P) * spRushMul(P);   // coins per second (3.47: x prestige gadget income)
const spRushMul = P => (SPG.rush > 0 && P.gRain) ? SP_RUSH_MUL + SP_RUSH_STEP * (P.gRain - 1) : 1;   // 3.5: the coin multiplier while GOLD RUSH is on
const spRushX = lvl => lvl ? SP_RUSH_MUL + SP_RUSH_STEP * (lvl - 1) : 0;
function spGadgets() { arguments[0] = spSgP(arguments[0]); return spGadgets$.apply(null, arguments); }
function spGadgets$(P, now) {
  const out = {clicks: 0, turbo: 0, coins: 0, zap: 0, turns: 0};
  if (!spHasGad(P)) { SPG.last = 0; return out; }
  if (!SPG.last) { SPG.last = now; return out; }
  let dt = (now - SPG.last) / 1000; SPG.last = now;
  if (!(dt > 0)) return out;
  const af = spAfkOn(P);   // 3.72: in the AUTO-SPIN the gadgets (autoclicker, turbo, generator, rain) are paused; minis, paradoxes and the AUTO GENERATOR work
  if (dt > 5) dt = 5;   // after a sleep / a stall nothing is paid out for the lost time
  if (P.gAuto && !af) { SPG.auto += dt; const iv = spAutoSec(P.gAuto, spPres(P), P); while (SPG.auto >= iv && out.clicks < 20) { SPG.auto -= iv; out.clicks++; } } else SPG.auto = 0;
  if (P.gTurbo && !af) { SPG.turbo += dt; const iv = spTurboEvery(P.gTurbo, spPres(P), P); if (SPG.turbo >= iv) { SPG.turbo = 0; out.turbo = 1; } } else SPG.turbo = 0;
  if (af && spNL(P, 'agen')) { const rw = spAfkGenRate(P) * dt + SPG.ac; const k = Math.floor(rw); out.coins += k; SPG.ac = rw - k; } else SPG.ac = 0;   // 3.72 AUTO GENERATOR
  if (af && spNL(P, 'afly')) SPG.fly = Math.min(SP_FLY_RAMP, SPG.fly + dt); else SPG.fly = 0;   // 3.73 FLYWHEEL: the warm-up runs while the auto-spin runs
  if (af && spNL(P, 'apul')) { const pl = spNL(P, 'apul'); SPG.pul += dt; const iv = spPulEvery(pl); if (SPG.pul >= iv) { SPG.pul -= iv; const c = Math.floor(spIdleInc(P) * spPulSec(pl) * spAfkMul(P)); out.coins += c; out.pulse = c; } } else SPG.pul = 0;   // 3.73 PULSE
  if (P.gGen && !af) { const raw = spGenRate(P) * dt + SPG.carry; out.coins = Math.floor(raw); SPG.carry = raw - out.coins; } else SPG.carry = 0;
  const xz = spPL(P, 'xZap'); if (xz) { SPG.zap += dt; if (SPG.zap >= spZapEvery(xz)) { SPG.zap = 0; out.zap = 1; } } else SPG.zap = 0;   // 3.65 THUNDERBOLT
  const xi = spPL(P, 'xInt'), xs = spPL(P, 'xSing');   // 3.65: INTEREST and SINGULARITY pay coins by the clock
  if (xi) { const rate = Math.min(P.coins * spPxV('xInt') * xi, spIdleInc(P) * SP_INT_CAP * xi), raw = rate * dt + SPG.pc, k = Math.floor(raw); out.coins += k; SPG.pc = raw - k; } else SPG.pc = 0;
  if (spSg(P)) spHzTick(P);   // 3.92
  { const wl = spSdL(P, 'sgWell'); if (wl) spSgpAdd(P, spSdV('sgWell') * wl * dt); }   // 3.91 GRAVITY WELL: points by the clock
  { const hk = spSdL(P, 'sgHawk'), pt = spSgpPts(P); if (hk && pt > 0) { const cv = Math.min(pt, pt * spSdV('sgHawk') * hk * dt); P.sgp = pt - cv; const raw = cv * SP_HAWK_EFF + (SPG.hk || 0), k = Math.floor(raw); SPG.hk = raw - k; if (k > 0) spSdGive(P, k); } else SPG.hk = 0; }   // 3.91 HAWKING GLOW
  if (xs) { SPG.sing += dt; const iv = spSingEvery(xs); if (SPG.sing >= iv) { SPG.sing -= iv; out.coins += Math.floor(spIdleInc(P) * spSingSec(xs)); } } else SPG.sing = 0;
  if (P.gRain && !af) { SPG.rain += dt; const iv = spRainEvery(P.gRain, spPres(P), P); if (SPG.rain >= iv) { SPG.rain -= iv; SPG.rush = spRainSec(P.gRain, P); } if (SPG.rush > 0) SPG.rush -= dt; } else { SPG.rain = 0; SPG.rush = 0; }   // 3.47: coin rain
  if (P.mn && spMiniUnlocked(P)) {   // 3.68 MINIS: tiny spinners that turn by themselves (a part of YOUR top speed): coins and turns on the counter
    const fr = spMiniFrac(P);
    if (fr > 0) {
      const rc = spIdleInc(P) * fr * dt + SPG.mc, kc = Math.floor(rc); out.coins += kc; SPG.mc = rc - kc;
      const rt = spMaxBase(P) / 360 * fr * dt + SPG.mt, kt = Math.floor(rt); out.turns += kt; SPG.mt = rt - kt;
    }
  } else { SPG.mc = 0; SPG.mt = 0; }
  return out;
}
/* coins and turns per second: the last 2 s in 8 slices of 0.25 s (the page adds coins when they are earned and the turned fraction of a turn every frame) */
const SPR = {c: [0, 0, 0, 0, 0, 0, 0, 0], n: [0, 0, 0, 0, 0, 0, 0, 0], idx: 0, b: -1};
function spRateReset() { SPR.c.fill(0); SPR.n.fill(0); SPR.b = -1; }
function spRateRoll(now) {
  const b = Math.floor(now / 250);
  if (SPR.b < 0 || b - SPR.b >= 8) { SPR.c.fill(0); SPR.n.fill(0); SPR.b = b; return; }
  while (SPR.b < b) { SPR.b++; SPR.idx = (SPR.idx + 1) & 7; SPR.c[SPR.idx] = 0; SPR.n[SPR.idx] = 0; }
}
function spRateAdd(now, coins, turns) { spRateRoll(now); SPR.c[SPR.idx] += coins; SPR.n[SPR.idx] += turns; }
function spRates(now) {
  spRateRoll(now);
  let c = 0, n = 0; for (let i = 0; i < 8; i++) { c += SPR.c[i]; n += SPR.n[i]; }
  const sec = 7 * .25 + (now - SPR.b * 250) / 1000;   // seven finished slices plus the one that is running
  return {c: c / sec, n: n / sec};
}
function spRateFmt(n) { if (!(n >= .05)) return '0'; if (n < 10) return n.toFixed(1); if (n < 1000) return String(Math.round(n)); return spFmt(Math.round(n)); }
const spFmtD = n => !Number.isFinite(n) ? '\u221e' : n < 100 ? String(+n.toFixed(1)) : spFmt(Math.round(n));   // numbers that may have a fraction: 1.5, 12.5, 340

/* ---------- numbers ---------- */
function spFmt(n) {   // prices / coins: 12345678 -> 12.3M
  if (!Number.isFinite(n)) return '\u221e';
  if (n < 1e7) return String(Math.round(n));
  if (n >= 1e21) return n.toExponential(2);
  const U = ['', 'K', 'M', 'B', 'T', 'Qa', 'Qi']; let i = 0;
  while (n >= 1000 && i < U.length - 1) { n /= 1000; i++; }
  const s = n.toFixed(n < 10 ? 2 : n < 100 ? 1 : 0);
  return (s.indexOf('.') >= 0 ? s.replace(/\.?0+$/, '') : s) + U[i];
}
const SP_UNITS = ['', 'K', 'M', 'B', 'T', 'Qa', 'Qi', 'Sx', 'Sp', 'Oc', 'No', 'Dc'];
function spAbbr(n) {   // counters (turns): cut (not rounded) to 3 digits, so 1999 shows 1.99K, never 2K too early
  if (!Number.isFinite(n)) return '\u221e';
  n = Math.floor(Math.max(0, n));
  if (n < 1000) return String(n);
  let v = n, i = 0;
  while (v >= 1000 && i < SP_UNITS.length - 1) { v /= 1000; i++; }
  const d = v < 10 ? 2 : v < 100 ? 1 : 0, f = Math.pow(10, d);
  const s = (Math.floor(v * f + 1e-9) / f).toFixed(d);
  return (s.indexOf('.') >= 0 ? s.replace(/\.?0+$/, '') : s) + SP_UNITS[i];
}
const spGroup = n => String(Math.round(n)).replace(/\B(?=(\d{3})+(?!\d))/g, '\u2009');   // 100000 -> 100 000
function spStopTime(coastLvl, maxLvl, pres, sk, P) {   // seconds from top speed to a full stop (exact solution of the drag formula the animation uses); sk = bonuses of the skin (3.37)
  pres = pres || 0; sk = sk || {};
  const k = spCoastK(coastLvl, pres, sk.drag, P ? spTBear(P) : 1), a = SP_BRAKE / SP_FRICTION, w0 = (SP_MAX + SP_MAX_STEP * maxLvl) * spPMax(pres) * (1 + (sk.max || 0)) * (P ? spTMax(P) : 1);
  return Math.max(1, Math.round(Math.log((w0 + a) / (3 + a)) / (k * SP_FRICTION)));
}

/* ---------- texts of the popup (both pages use these, whatever their own text system is) ---------- */
const SP_TX = {
  EN: {
    upHold: 'Charge', dHold: 'Holding the centre charges faster.', upCombo: 'Combo', dCombo: 'Click without pauses: every click of the streak pays more.', comboVal: 'up to \u00d7{m} (gap {w} s)',
    nGyro: 'Gyroscope', dGyro: 'Less drag while spinning fast.', gyroVal: '\u2212{p}% drag above 60%', nChain: 'Chain reaction', dChain: 'A lucky turn can trigger another lucky turn.', chainVal: '{p}% to repeat, lucky turns \u00d7{x}',
    pn_xGift: 'Gift of the universe', pd_xGift: 'Some purchases are free.', pn_xHeir: 'Heirloom', pd_xHeir: 'A prestige does not take all your coins.', giftVal: '{p}% of purchases are free', heirVal: 'keeps {p}% of coins', freeBuy: ' \u2014 FREE!',
    tabPar: 'PARADOXES', admPx: 'Paradoxes', pxOpened: 'PARADOXES unlocked! New tab.', perSec: '/s', singVal: 'every {e} s: +{d} s', goldVal: 'every {n}th: \u00d7{m}',
    pn_xPhase: 'Phase shift', pd_xPhase: 'Extra turns on the prestige counter.', pn_xZero: 'Weightless', pd_xZero: 'No drag for a while after your click.', pn_xCold: 'Cold start', pd_xCold: 'Clicks on a slow spinner hit harder.',
    pn_xInt: 'Interest', pd_xInt: 'Your coins earn coins.', pn_xSing: 'Singularity', pd_xSing: 'Instant payout of seconds of income.', pn_xGold: 'Golden turn', pd_xGold: 'Every 20th turn pays more.',
    pn_xZap: 'Thunderbolt', pd_xZap: 'Periodically throws the spinner to top speed.', pn_xWind: 'Second wind', pd_xWind: 'A stopping spinner spins up again by itself.', zapVal: 'every {e} s', windVal: '{p}% of peak, every {e} s',
    tabLb: 'RATING', tabGad: 'GADGETS', menuLabel: 'MENU STYLE', menu_classic: 'Classic', menu_compact: 'Compact', menu_side: 'Sidebar', menu_cards: 'Cards', abuLabel: 'AUTO BEST UPGRADE', abuNote: 'Buys the Best Upgrade by itself as soon as there are enough coins: one level at a time, never below zero. Choose where it works:', abuLocked: 'Unlocks at {n} prestiges (you have {v}).', abuDesk: 'Desktop widget', abuWin: 'Spinner window', abuOn: 'ON', abuOff: 'OFF', abuChipN: 'AUTO BEST UPGRADE', abuChipTipOn: 'Auto Best Upgrade is ON here \u2014 tap to switch it off', abuChipTipOff: 'Auto Best Upgrade is OFF here \u2014 tap to switch it on', tabAfk: 'AUTO', afkTitle: 'AUTO-SPIN', afkNote: 'The spinner turns by itself, no clicking needed. Gadgets and resonance wait on pause (nothing is lost). The upgrades below work only in this mode.', afkTogOn: 'Tap to turn off', afkTogOff: 'Tap to turn on', afkInfo: 'Now: {r} RPM ({p}% of top speed) \u00b7 coins \u00d7{c}', afkTip: 'AUTO-SPIN', afkOnMsg: 'Auto-spin is ON', afkOffMsg: 'Normal mode', afkGenVal: '+{p}% of the full-speed income a second', advK: 'BEST UPGRADE', advLv: 'level {n}', advD: '+{p}% income \u00b7 pays back in {t}', advWait: '{c} more to save (~{t})', advAlt: 'Next: {a}', advBuy: 'Buy', advNone: 'Nothing here changes your income right now.', advTip: 'Estimate by the steady income (hold + lucky turns + generator, or the AUTO mode). Clicks, combo and kick are not counted.', advSec: ' s', advDay: ' days', themeLabel: 'THEME', th_auto: 'Like wallpaper', th_neon: 'Neon', th_sakura: 'Sakura', th_emerald: 'Emerald', th_amber: 'Amber', th_violet: 'Violet', th_ice: 'Ice', th_mint: 'Mint', th_graphite: 'Graphite', afkChipN: 'AUTO-SPIN', afkS1: 'ON', afkS0: 'OFF', afkStOn: 'ON', afkStOff: 'OFF', afkSubOn: 'Turning by itself. Clicks do nothing.', afkSubOff: 'Normal mode. You spin it yourself.', afkInfoFly: 'flywheel \u00d7{f} of \u00d7{m}', nAfly: 'Flywheel', dAfly: 'The longer auto-spin runs without a break, the more coins: the bonus grows up to +{p}% per level over {t}. Turning the mode off restarts the warm-up.', afkFlyVal: 'up to +{p}% coins after {t}', nApul: 'Pulse', dApul: 'Every few seconds the spinner sends out a pulse, a lump of coins at once. Each level: pulses come more often ({e} s \u2192 {n} s) and pay more (+{s} s of income).', afkPulVal: 'every {e} s: {s} s of income',
    nAspd: 'Auto speed', dAspd: 'How fast it turns by itself: {a}% of top speed, +{p}% per level (up to {b}%). From {r}% the MINI RESONANCE coin bonus works too.', nAcoin: 'Auto coins', dAcoin: 'More coins per turn in auto-spin: +{p}% per level.', nAgen: 'Auto generator', dAgen: 'Coins by the clock in auto-spin: +{p}% of the full-speed income per level (\u00d7 Auto coins).', stRateC: 'COINS / S', stRateT: 'TURNS / S', rates: '{c} COINS/S \u00b7 {t} TURNS/S', winShort: 'IN A WINDOW',
    nAuto: 'Autoclicker', nApow: 'Autoclicker power', nEcho: 'Double click', nGen: 'Coin generator', nTurbo: 'Turbo charge', nJack: 'Jackpot', nRain: 'Gold rush',
    dAuto: 'Clicks the spinner by itself.', dApow: 'Stronger autoclicker clicks.',
    dEcho: 'Chance to push twice.', dGen: 'Coins all the time, even when standing still.',
    dTurbo: 'Charges the spinner by itself.',
    dJack: 'Lucky turn pays more.',
    dRain: 'Periodically multiplies all coins.',
    rainVal: 'every {e} s: x{c} for {d} s',
    everyS: 'once per {t} s', coinSec: 'coins/s', turboVal: 'every {e} s, for {d} s', gadNote: '',
    unlockAt: 'opens at {n} turns', locked: 'LOCKED', turnsShort: 'turns',
    bnPres: 'prestige', bnSkin: 'skin', bnBonus: 'coin bonus', bnNone: 'no bonuses',
    bnCoin: 'Coins', bnMax: 'Top speed', bnKick: 'Push', bnCrit: 'Lucky turn', bnDrag: 'Drag', bnDisc: 'Prices',
    skPlasma: 'Plasma', skRainbow: 'Rainbow', skVoid: 'Void', skDivine: 'Divine',
    skCandy: 'Candy', skEmerald: 'Emerald', skSakura: 'Sakura', skToxic: 'Toxic', skOcean: 'Ocean', skAurora: 'Aurora', skEternity: 'Eternity', skEclipse: 'Eclipse',
    skNebula: 'Nebula', skSolar: 'Solar', skQuasar: 'Quasar', skPrism: 'Prism', skBlackhole: 'Black hole', skSupernova: 'Supernova', skCosmos: 'Cosmos', skOmega: 'Omega', skFan: 'Cooler', skFanRgb: 'RGB cooler', skFanLiq: 'Liquid cooling', skFanJet: 'Jet turbine', skFanDaisy: 'Daisy', skFanPizza: 'Pizza', skFanWood: 'Wooden', skFanGear: 'Gears', skFanStealth: 'Stealth', skFanSun: 'Sunflower', skFanStar: 'Shuriken', skFanBlackGold: 'Black gold', skFanSnow: 'Snowflake', skFanTurbine: 'Turbine', skFanOrbit: 'Orbits', skFanCopper: 'Copper', skFanCryo: 'Cryo', skFanLotus: 'Lotus', skFanRuby: 'Ruby', skFanAmethyst: 'Amethyst', skFanPhoenix: 'Phoenix', skFanEngine: 'Perpetual engine', skFanTower: 'Tower cooler', skAC: 'Air conditioner', skMint: 'Mint breeze', skCoal: 'Charcoal', skAmber: 'Amber', skIndigo: 'Indigo', skLavender: 'Lavender', skLemon: 'Lemonade', skCoral: 'Coral', skTurq: 'Turquoise', skMidnight: 'Midnight', skGilded: 'Gilded', skBolt: 'Lightning', skZen: 'Zen', skHyperion: 'Hyperion', skLegend: 'Legend', skTitan: 'Titan', skZenith: 'Zenith', skSingularity: 'Singularity', skAbsolute: 'Absolute', anskMint: 'First prestige', anskCoal: 'Warm-up', anskAmber: 'A million turns', anskIndigo: 'Reborn twice', anskLavender: 'The third lap', anskLemon: 'Millionaire', anskCoral: 'Billionaire', anskTurq: 'Trillionaire', anskMidnight: 'A pack of minis', anskGilded: 'Skin collector', anskBolt: 'Full throttle', anskZen: 'Calm', anskHyperion: 'Beyond the limit', anskLegend: 'Legend', anskTitan: 'Twenty-five lives', anskZenith: 'Half a billion', anskSingularity: 'A hundred trillion', anskAbsolute: 'Everything else', anskFanPhoenix: 'Ten rebirths', anskFanEngine: 'Perpetual motion', anskFanTower: 'Five rebirths', anskAC: 'Three million turns',
    popTitle: '// SPINNER', close: 'Close', stCoins: 'COINS', stBest: 'RECORD', stTurns: 'TURNS',
     upRes: 'Resonance power', upResT: 'Quick resonance', upResR: 'Resonance ramp', bnRes: 'Resonance',
     dRes: 'Bigger max Resonance bonus.',
     dResT: 'Resonance starts sooner.',
     dResR: 'Resonance grows faster.',
     br_res: 'RESONANCE', tn_tRes: 'Resonator', td_tRes: 'The biggest resonance bonus x +{v}% per level',
     tn_tResT: 'Quick start', td_tResT: 'The hold before the resonance -{v}% per level', tn_tResR: 'Pressure', td_tResR: 'The resonance grows faster: ramp -{v}% per level',
     hn_hRes: 'Resonance core', hd_hRes: 'Max Resonance bonus.', hn_hResR: 'Resonance surge', hd_hResR: 'Faster Resonance ramp.',
    resWait: 'RESONANCE in {t} s', resRun: 'RESONANCE +{p}% top speed', admRes: 'Resonance',
     resNote: 'RESONANCE: hold the top speed for {h} (up to +{p}% over {r}).',
     prRes: 'Resonance (max bonus to top speed)',
    tabUp: 'UPGRADES', tabSkin: 'SKINS', tabPres: 'PRESTIGE', tabSet: 'SETTINGS',
    gMove: 'MOTION', gCoin: 'COINS', gEco: 'ECONOMY',
    upMax: 'Max speed', upCoast: 'Coasting time', upKick: 'Push power', upMotor: 'Motor', upCoin: 'Coins per turn', upBonus: 'Coin bonus', upCrit: 'Lucky turn', upReson: 'Mini Resonance', upDisc: 'Discount',
    dMax: 'Higher top speed.', dCoast: 'Spins longer after release.', dKick: 'Stronger clicks and hold.',
    dMotor: 'Keeps charging after a click.', dCoin: 'Coins per full turn.', dBonus: 'Multiplies all coins.',
    dCrit: 'Chance of a turn that pays more.', dReson: 'More coins above 80% of top speed.', dDisc: 'Cheaper upgrades.',
    off: 'off', lv: 'LV {l}', lvCap: 'LV {l}/{m}', rpm: 'RPM', coinTurn: 'coin(s) per turn', s: 's', min: 'min', h: 'h',
    buyAll: 'UPGRADE ALL', buyAllTip: 'Buys the cheapest levels while coins last.', buyAllDone: 'Upgraded: {n} levels for {c}', buy: 'UPGRADE', buyN: 'UPGRADE x{n}', maxed: 'MAX LEVEL', next: '\u2192',
    chance: '{p}% chance, x{x}', resonVal: '+{p}% above 80%', afterClick: '{t}',
    modeLabel: 'Buy amount', all: 'MAX',
    skinNote: '',
    rCommon: 'Common', rRare: 'Rare', rEpic: 'Epic', rLegend: 'Legendary', rMythic: 'Mythic', rSpecial: 'Special', flt_all: 'ALL', flt_eter: '\u221e ETERNAL', flt_norm: 'REGULAR',
    eterTip: 'Eternal skin: it is NOT lost by a prestige', achPres: '{v}/{n} prestiges', achTurns: '{v}/{n} turns',
    skClassic: 'Classic', skNeon: 'Neon', skGold: 'Gold', skIce: 'Crystal', skLava: 'Inferno', skGalaxy: 'Galaxy',
    skFree: 'FREE', skUse: 'USE', skOn: 'IN USE', skBuy: 'BUY', skNeed: 'need {n} more',
    mouseOn: 'SPIN BY MOUSE: ON', mouseOff: 'SPIN BY MOUSE: OFF', mouseNote: 'ON: drag the mouse in circles around the spinner. OFF: click / hold the centre.',
    typeLabel: 'SPINNER TYPE', typeNote: '', legs: '{n} legs',
    presTitle: 'PRESTIGE', presLv: 'PRESTIGE {n}', presNote: 'Reset everything for permanent bonuses and one more leg. Each prestige needs more turns.',
    presProg: 'TURNS SINCE THE LAST PRESTIGE', presBonus: 'PERMANENT BONUSES', presNow: 'now', presNext: 'next',
    prCoin: 'All coins', prMax: 'Top speed', prKick: 'Push power', prDrag: 'Drag (it coasts longer)', prDisc: 'Prices of upgrades', prCrit: 'Lucky turn chance', prGad: 'Gadget speed (shorter timers)', prGen: 'Gadget income (generator)', prStart: 'Starting coins', prLegs: 'Spinner legs',
    ptTitle: 'PRESTIGE POINTS', ptSum: 'free {f} of {t}', ptNote: '1 prestige = 1 point.',
    br_speed: 'SPEED', br_eco: 'ECONOMY', tn_tCoin: 'Investments', td_tCoin: 'Coins +{v}% per level', tn_tDisc: 'Wholesale', td_tDisc: 'Upgrades and gadgets -{v}% per level', tn_tGen: 'Dynamo', td_tGen: 'Coin generator +{v}% per level', ptLockT: 'Buy the node above first', ptPoor: 'Not enough prestige points', ptBought: '{n}', ptMaxL: 'MAX',
    tn_tSpd: 'Overclock', td_tSpd: 'Top speed +{v}% per level', tn_tKick: 'Heavy hand', td_tKick: 'Push power +{v}% per level', tn_tGrip: 'Grip', td_tGrip: 'Holding the centre charges +{v}% faster per level',
    tn_tBear: 'Bearings', td_tBear: 'Drag and its lower limit -{v}% per level', tn_tMot: 'Overdrive', td_tMot: 'The motor works +{v}% longer per level',
    br_gad: 'GADGETS', tn_tGad: 'Automation', td_tGad: 'Gadget timers run +{v}% faster per level', tn_tAPow: 'Servo drive', td_tAPow: 'Autoclicker push +{v}% per level', tn_tTurbo: 'Accumulator', td_tTurbo: 'Turbo charge lasts +{v}% longer per level', tn_tRush: 'Gilding', td_tRush: 'Gold rush lasts +{v}% longer per level',
    admBtn: 'ADMIN TOOLS', admPassPh: 'password', admGo: 'ENTER', admBad: 'Wrong password.', admBanner: 'ADMIN MODE \u00b7 nothing is saved', admExitShort: 'EXIT',
    admNote: 'Test mode: nothing is saved. Your data returns when you leave.',
    admExit: 'EXIT ADMIN MODE (restore my data)', admOn: 'Admin mode ON: nothing is saved', admOff: 'Admin mode OFF: your data is back', admWinOff: 'Admin mode OFF, your data is back (the spinner window opened)',
    admCoins: 'Coins', admTurns: 'Turns', admPres: 'Prestiges', admUp: 'Upgrades and gadgets (levels)', admHy: 'Hypercharge', admSkins: 'Skins', admSpeed: 'Speed',
    tabHy: 'HYPERCHARGE', hyTitle: 'HYPERCHARGE', presShort: 'prest.', hyOpened: 'HYPERCHARGE is open! A new tab appeared.',
    hyNote: '',
    hyTease: 'HYPERCHARGE opens at {n} prestiges ({v}/{n}).', hyOpenNote: '',
    hn_hCoin: 'Quantum income', hd_hCoin: 'All coins.', hn_hSpd: 'Overspeed', hd_hSpd: 'Top speed.', hn_hKick: 'Impulse', hd_hKick: 'Click and hold power.',
    hn_hCoast: 'Perpetual motion', hd_hCoast: 'Less drag.', hn_hGen: 'Reactor', hd_hGen: 'Coin generator income.',
    hn_hCrit: 'Jackpot core', hd_hCrit: 'Lucky turn pays more.', hn_hDisc: 'Black market', hd_hDisc: 'Cheaper upgrades and gadgets.',
    hn_hPres: 'Echo of prestiges', hd_hPres: 'Boosts the prestige coin bonus.',
    presRefund: 'Return my spent points (empty the tree)', emptyBtn: 'EMPTY PRESTIGE', emptySub: 'no prestige gained, the run is reset, ALL points come back', emptySure: 'ARE YOU SURE? PRESS AGAIN', emptyDone: 'Empty prestige: all points returned', 
    presWarnT: 'WILL BE RESET:', presWarn: 'coins, turns, upgrades, gadgets, paradoxes, hypercharge and skins (except ETERNAL ∞).',
    presBtn: 'MAKE A PRESTIGE', presSure: 'ARE YOU SURE? PRESS AGAIN', presSureSub: 'everything will be reset', presNeed: '{n} more turns needed', presReady: 'ready: all progress becomes bonuses', presMax: 'MAX PRESTIGE',
    capCut: '+{c} coins: the levels above 100 were returned (the upgrades now stop at level 100)',
    presDone: 'PRESTIGE {n}! Legs: {l}', presDoneK: 'PRESTIGE {n}! (+{k}) Legs: {l}', presBtnK: 'MAKE {k} PRESTIGES', bulkLabel: 'PRESTIGES AT ONCE', bulkNote: 'Make several prestiges in one go. Every extra prestige in the batch needs {g}% more turns than the one before it (on top of the usual rise), so a big batch is much dearer than the same prestiges one by one.', bulkMax: 'MAX', afkGone: 'The AUTO tab was removed. Coins spent on its upgrades are back: +{c}', presAvail: 'Prestige is available!', sizeLabel: 'Widget size', resetBest: 'RESET RECORD', wipeBtn: 'RESET ALL SPINNER PROGRESS', wipeSure: 'ARE YOU SURE? PRESS AGAIN', wipeNote: 'Deletes EVERYTHING. Cannot be undone.', wipeDone: 'Spinner progress reset', winOpen: 'OPEN IN A WINDOW', winClose: 'CLOSE THE WINDOW (back to wallpaper)',
    bought: 'Upgraded: {n}', noCoins: 'Not enough coins', skinBought: 'New skin: {n}', skinSel: 'Skin: {n}',
    tabAch: 'GOALS', achTitle: 'ACHIEVEMENTS & CHALLENGES', achNote: 'Finish the goals to get eternal skins and desktop themes. A prestige does not take them. Tap a finished one to use it.', achSum: 'Done: {a} / {b}', achReward: 'Reward: skin {s}', achGot: 'USE', achDoneMsg: 'ACHIEVEMENT: {a} - reward: skin {s}!',
    sgAchTitle: 'SINGULARITY ACHIEVEMENTS', sgAchNote: 'Only for the singularity: the rewards are cosmic skins (they work only here) and space wallpapers for the whole desktop. The achievements of the normal game are in the normal game.', tabSg: 'SINGULARITY', tabPu: 'PULSAR', sdNoteSg: 'The singularity is a SEPARATE GAME: no upgrade, gadget, prestige, tree, hypercharge, mini or skin bonus of the normal game works here. The spinner starts from the plain base and grows only from stardust upgrades and the cosmic skins you earn here.', sdNotePu: 'The second window of the end game. Stardust is slow on purpose: every level is a real step.', sdBal: 'Stardust: {n}', noDust: 'Not enough stardust', perPres: 'prestige', sdOpen: 'EVERYTHING IS UPGRADED! The windows SINGULARITY and PULSAR are open (stardust).', cometGot: 'Comet! +{n} stardust',
    achUps: '{v}/{n} upgrade levels', achGad: '{v}/{n} gadget levels', achPx: '{v}/{n} paradox levels', achAch: '{v}/{n} other achievements',
    s2Open: 'STAGE II OPEN! Everything is maxed: the second levels of the upgrades are at the bottom of the UPGRADES tab (dearer, more bonuses).',
    achRewardT: 'Reward: desktop theme {s}', achDoneMsgT: 'ACHIEVEMENT: {a} - reward: desktop theme {s}! Choose it in Edit -> STYLE -> COLOURS.',
    achThemeHead: 'DESKTOP THEMES', achThemeNote: 'These rewards change the whole desktop: colours and a living background. Choose a finished one in Edit -> STYLE -> COLOURS (or tap it here on the wallpaper).',
    dtHintWin: 'Choose it in Edit -> STYLE -> COLOURS on the wallpaper', dtOnMsg: 'Desktop theme: {s}', dtOffMsg: 'Desktop theme off',
    dtDawn: 'Dawn', andtDawn: 'Tinkerer', dtAurora: 'Polar lights', andtAurora: 'Half a million', dtStars: 'Starry night', andtStars: 'Piggy bank',
    dtMatrix: 'Matrix', andtMatrix: 'Gadget freak', dtSynth: 'Synthwave', andtSynth: 'Retro wave', dtMagma: 'Magma', andtMagma: 'Hot streak',
    dtDeep: 'Deep sea', andtDeep: 'Deep dive', dtCyber: 'Cyberpunk', andtCyber: 'Overload', dtRoyal: 'Royal gold', andtRoyal: 'Gold rush',
    dtCrystal: 'Crystal', andtCrystal: 'Collector', dtEternal: 'Eternity', andtEternal: 'Everything at once',
    achCoins: '{v}/{n} coins', achMini: '{v}/{n} minis', achSkins: '{v}/{n} skins', achHy: '{v}/{n} hypercharge levels', achMax: 'reach the top speed', achMaxDone: 'top speed reached', achAfk: 'switch on AUTO-SPIN', achAfkDone: 'AUTO-SPIN used',
    tabMini: 'MINIS', miniTitle: 'MINIS', miniNote: 'Tiny pet spinners turn beside yours all by themselves and pay coins and turns. Take a weak one off into the INVENTORY (its level is kept) and put a better one on. A prestige does NOT reset the minis or the inventory.',
    miniSum: 'Minis {n}/{m}: +{c} coins/s, +{t} turns/s', miniEmpty: 'No minis yet. Add the first one!', miniAdd: '+ ADD A MINI', miniAddOff: 'CANCEL',
    miniPick: 'Pick the skin of the new mini (the skin sets its price):', miniMax: 'The maximum number of minis. Level them up!', miniLv: 'LV {l}/{m}',
    miniEff: 'turns at {p}% of your top speed: +{c} coins/s, +{t} turns/s', miniUp: 'LEVEL UP', miniAdded: 'New mini: {n}', miniLvUp: 'Mini {n}: level {l}',
    miniInv: 'INVENTORY', miniInvEmpty: 'Empty. A mini you take off waits here with its level kept; you can put it back or swap it for a better one.', miniBtnOff: 'TAKE OFF', miniBtnOn: 'EQUIP', miniBtnSwap: 'SWAP\u2026', miniBtnRep: 'REPLACE', miniBtnSure: 'SURE?', miniPickRep: 'Pick which worn mini to replace (it goes to the inventory):', miniBuyInv: '+ BUY A MINI (to the inventory)', tOff: '{n} (lv {l}) is in the inventory', tOn: '{n} (lv {l}) is on', tSwap: '{n} (lv {l}) is on, {m} (lv {q}) went to the inventory', tDrop: '{n} (lv {l}) thrown away', tAddInv: 'New mini in the inventory: {n}', miniInvFull: 'The inventory is full: throw one away first.', miniFullAll: 'No room: the 4 places and the inventory are full.', miniOpened: 'MINIS are open! A new tab appeared.', unlTitle: 'OPENS WITH:', unlItem: 'from {n} prest.: {t}'
  },
  UA: {
    upHold: 'Зарядка', dHold: 'Утримання центру заряджає швидше.', upCombo: 'Комбо', dCombo: 'Клікай без пауз: кожен клік серії платить більше.', comboVal: 'до \u00d7{m} (пауза {w} с)',
    nGyro: 'Гіроскоп', dGyro: 'Менше тертя на високій швидкості.', gyroVal: '\u2212{p}% тертя вище 60%', nChain: 'Ланцюгова реакція', dChain: 'Вдалий оберт може запустити ще один вдалий оберт.', chainVal: '{p}% повтору, вдалих обертів \u00d7{x}',
    pn_xGift: 'Подарунок всесвіту', pd_xGift: 'Частина покупок безкоштовна.', pn_xHeir: 'Спадщина', pd_xHeir: 'Престиж забирає не всі твої монети.', giftVal: '{p}% покупок безкоштовні', heirVal: 'зберігає {p}% монет', freeBuy: ' \u2014 БЕЗКОШТОВНО!',
    tabPar: 'ПАРАДОКСИ', admPx: 'Парадокси', pxOpened: 'ПАРАДОКСИ відкрито! Нова вкладка.', perSec: '/с', singVal: 'раз на {e} с: +{d} с', goldVal: 'кожен {n}-й: \u00d7{m}',
    pn_xPhase: 'Фазовий зсув', pd_xPhase: 'Додаткові оберти до лічильника престижу.', pn_xZero: 'Невагомість', pd_xZero: 'Після кліку тертя вимкнене.', pn_xCold: 'Холодний старт', pd_xCold: 'Клік по повільному спінеру б’є сильніше.',
    pn_xInt: 'Відсотки', pd_xInt: 'Твої монети приносять монети.', pn_xSing: 'Сингулярність', pd_xSing: 'Миттєва виплата за секунди доходу.', pn_xGold: 'Золотий оберт', pd_xGold: 'Кожен 20-й оберт платить більше.',
    pn_xZap: 'Грозовий розряд', pd_xZap: 'Періодично кидає спінер на макс. швидкість.', pn_xWind: 'Другий вітер', pd_xWind: 'Спінер, що зупиняється, сам розкручується знову.', zapVal: 'раз на {e} с', windVal: '{p}% піку, раз на {e} с',
    tabLb: 'РЕЙТИНГ', tabGad: 'ГАДЖЕТИ', menuLabel: 'СТИЛЬ МЕНЮ', menu_classic: 'Класичний', menu_compact: 'Компактний', menu_side: 'Бічна панель', menu_cards: 'Картки', abuLabel: 'AUTO BEST UPGRADE', abuNote: 'Сам купує Best Upgrade, щойно вистачає монет: по одному рівню, в мінус не йде. Обери, де він працює:', abuLocked: 'Відкриється на {n} престижах (зараз {v}).', abuDesk: 'Віджет на робочому столі', abuWin: 'Вікно спінера', abuOn: 'УВІМК.', abuOff: 'ВИМК.', abuChipN: 'AUTO BEST UPGRADE', abuChipTipOn: 'Auto Best Upgrade тут УВІМКНЕНО \u2014 натисни, щоб вимкнути', abuChipTipOff: 'Auto Best Upgrade тут ВИМКНЕНО \u2014 натисни, щоб увімкнути', tabAfk: 'АВТО', afkTitle: 'АВТО-КРУТІННЯ', afkNote: 'Спінер крутиться сам, клікати не треба. Гаджети й резонанс стоять на паузі (нічого не губиться). Прокачки нижче діють лише в цьому режимі.', afkTogOn: 'Натисни, щоб вимкнути', afkTogOff: 'Натисни, щоб увімкнути', afkInfo: 'Зараз: {r} об/хв ({p}% від максимуму) \u00b7 монети \u00d7{c}', afkTip: 'АВТО-КРУТІННЯ', afkOnMsg: 'Авто-крутіння увімкнено', afkOffMsg: 'Звичайний режим', afkGenVal: '+{p}% від доходу на повній швидкості щосекунди', advK: 'BEST UPGRADE', advLv: 'рів. {n}', advD: '+{p}% доходу \u00b7 окупиться за {t}', advWait: 'ще накопичити {c} (~{t})', advAlt: 'Далі: {a}', advBuy: 'Купити', advNone: 'Тут зараз нічого, що змінює дохід.', advTip: 'Оцінка за стабільним доходом (утримання + щасливі оберти + генератор, або АВТО-режим). Кліки, комбо й поштовх не враховані.', advSec: ' с', advDay: ' діб', themeLabel: 'ТЕМА', th_auto: 'Як шпалери', th_neon: 'Неон', th_sakura: 'Сакура', th_emerald: 'Смарагд', th_amber: 'Бурштин', th_violet: 'Фіалка', th_ice: 'Лід', th_mint: 'М\u02bcята', th_graphite: 'Графіт', afkChipN: 'АВТО-КРУТІННЯ', afkS1: 'УВІМК.', afkS0: 'ВИМК.', afkStOn: 'УВІМКНЕНО', afkStOff: 'ВИМКНЕНО', afkSubOn: 'Крутиться сам. Кліки нічого не роблять.', afkSubOff: 'Звичайний режим. Крутиш сам.', afkInfoFly: 'маховик \u00d7{f} з \u00d7{m}', nAfly: 'Маховик', dAfly: 'Чим довше авто-крутіння йде без перерви, тим більше монет: бонус росте до +{p}% за рівень за {t}. Вимкнеш режим \u2014 розгін почнеться заново.', afkFlyVal: 'до +{p}% монет за {t}', nApul: 'Імпульс', dApul: 'Раз на кілька секунд спінер видає імпульс \u2014 одразу пачку монет. Кожен рівень: імпульси частіші ({e} с \u2192 {n} с) і більші (+{s} с доходу).', afkPulVal: 'кожні {e} с: {s} с доходу',
    nAspd: 'Швидкість авто', dAspd: 'Як швидко крутиться сам: {a}% від максимуму, +{p}% за рівень (до {b}%). Від {r}% працює й бонус МІНІ РЕЗОНАНСУ.', nAcoin: 'Авто-монети', dAcoin: 'Більше монет за оберт в авто-крутінні: +{p}% за рівень.', nAgen: 'Авто-генератор', dAgen: 'Монети за часом в авто-крутінні: +{p}% від доходу на повній швидкості за рівень (\u00d7 Авто-монети).', stRateC: 'МОНЕТ / С', stRateT: 'ОБЕРТІВ / С', rates: '{c} МОН/С · {t} ОБ/С', winShort: 'У ВІКНІ',
    nAuto: 'Автоклікер', nApow: 'Сила автоклікера', nEcho: 'Подвійний клік', nGen: 'Генератор монет', nTurbo: 'Турбо-заряд', nJack: 'Джекпот', nRain: 'Золота лихоманка',
    dAuto: 'Сам клікає по спінеру.', dApow: 'Сильніші кліки автоклікера.',
    dEcho: 'Шанс вдарити двічі.', dGen: 'Монети постійно, навіть коли спінер стоїть.',
    dTurbo: 'Сам розкручує спінер.',
    dJack: 'Вдалий оберт платить більше.',
    dRain: 'Періодично множить усі монети.',
    rainVal: 'кожні {e} с: x{c} на {d} с',
    everyS: 'раз на {t} с', coinSec: 'монет/с', turboVal: 'кожні {e} с, на {d} с', gadNote: '',
    unlockAt: 'відкриється від {n} обертів', locked: 'ЗАКРИТО', turnsShort: 'об.',
    bnPres: 'престиж', bnSkin: 'скін', bnBonus: 'бонус монет', bnNone: 'без бонусів',
    bnCoin: 'Монети', bnMax: 'Макс. швидкість', bnKick: 'Поштовх', bnCrit: 'Вдалий оберт', bnDrag: 'Тертя', bnDisc: 'Ціни',
    skPlasma: 'Плазма', skRainbow: 'Веселка', skVoid: 'Безодня', skDivine: 'Божество',
    skCandy: 'Льодяник', skEmerald: 'Смарагд', skSakura: 'Сакура', skToxic: 'Токсик', skOcean: 'Океан', skAurora: 'Аврора', skEternity: 'Вічність', skEclipse: 'Затемнення',
    skNebula: 'Туманність', skSolar: 'Сонце', skQuasar: 'Квазар', skPrism: 'Призма', skBlackhole: 'Чорна діра', skSupernova: 'Наднова', skCosmos: 'Космос', skOmega: 'Омега', skFan: 'Кулер', skFanRgb: 'RGB-кулер', skFanLiq: 'Водяне охолодження', skFanJet: 'Реактивна турбіна', skFanDaisy: 'Ромашка', skFanPizza: 'Піца', skFanWood: 'Дерев\'яний', skFanGear: 'Шестерні', skFanStealth: 'Стелс', skFanSun: 'Соняшник', skFanStar: 'Сюрікен', skFanBlackGold: 'Чорне золото', skFanSnow: 'Сніжинка', skFanTurbine: 'Турбіна', skFanOrbit: 'Орбіти', skFanCopper: 'Мідь', skFanCryo: 'Кріо', skFanLotus: 'Лотос', skFanRuby: 'Рубін', skFanAmethyst: 'Аметист', skFanPhoenix: 'Фенікс', skFanEngine: 'Вічний двигун', skFanTower: 'Баштовий кулер', skAC: 'Кондиціонер', skMint: 'М\'ятний бриз', skCoal: 'Вугілля', skAmber: 'Бурштин', skIndigo: 'Індиго', skLavender: 'Лаванда', skLemon: 'Лимонад', skCoral: 'Корал', skTurq: 'Бірюза', skMidnight: 'Північ', skGilded: 'Позолота', skBolt: 'Блискавка', skZen: 'Дзен', skHyperion: 'Гіперіон', skLegend: 'Легенда', skTitan: 'Титан', skZenith: 'Зеніт', skSingularity: 'Сингулярність', skAbsolute: 'Абсолют', anskMint: 'Перший престиж', anskCoal: 'Розігрів', anskAmber: 'Мільйон обертів', anskIndigo: 'Двічі переродився', anskLavender: 'Третє коло', anskLemon: 'Мільйонер', anskCoral: 'Мільярдер', anskTurq: 'Трильйонер', anskMidnight: 'Зграя мініків', anskGilded: 'Збирач скінів', anskBolt: 'На повну', anskZen: 'Спокій', anskHyperion: 'За межею', anskLegend: 'Легенда', anskTitan: 'Двадцять п\'ять життів', anskZenith: 'Пів мільярда', anskSingularity: 'Сто трильйонів', anskAbsolute: 'Усе інше', anskFanPhoenix: 'Десять переродженнь', anskFanEngine: 'Вічний рух', anskFanTower: 'П\'ять переродженнь', anskAC: 'Три мільйони обертів',
    popTitle: '// СПІНЕР', close: 'Закрити', stCoins: 'МОНЕТИ', stBest: 'РЕКОРД', stTurns: 'ОБЕРТИ',
     upRes: 'Сила Резонансу', upResT: 'Швидкий Резонанс', upResR: 'Розгін Резонансу', bnRes: 'Резонанс',
     dRes: 'Більший макс. бонус Резонансу.',
     dResT: 'Резонанс починається раніше.',
     dResR: 'Резонанс росте швидше.',
     br_res: 'РЕЗОНАНС', tn_tRes: 'Резонатор', td_tRes: 'Макс. бонус резонансу ×(1 + {v}% за рівень)',
     tn_tResT: 'Швидкий старт', td_tResT: 'Утримання перед резонансом -{v}% за рівень', tn_tResR: 'Нагнітання', td_tResR: 'Резонанс росте швидше: розгін -{v}% за рівень',
     hn_hRes: 'Ядро резонансу', hd_hRes: 'Макс. бонус Резонансу.', hn_hResR: 'Сплеск резонансу', hd_hResR: 'Швидший розгін Резонансу.',
    resWait: 'РЕЗОНАНС через {t} с', resRun: 'РЕЗОНАНС +{p}% до макс. швидкості', admRes: 'Резонанс',
     resNote: 'РЕЗОНАНС: тримай макс. швидкість {h} (до +{p}% за {r}).',
     prRes: 'Резонанс (макс. бонус до обертів)',
    tabUp: 'ПРОКАЧКА', tabSkin: 'СКІНИ', tabPres: 'ПРЕСТИЖ', tabSet: 'НАЛАШТУВАННЯ',
    gMove: 'РУХ', gCoin: 'МОНЕТИ', gEco: 'ЕКОНОМІКА',
    upMax: 'Макс. швидкість', upCoast: 'Час інерції', upKick: 'Сила поштовху', upMotor: 'Мотор', upCoin: 'Монет за оберт', upBonus: 'Бонус монет', upCrit: 'Вдалий оберт', upReson: 'Міні Резонанс', upDisc: 'Знижка',
    dMax: 'Вища макс. швидкість.', dCoast: 'Довше крутиться після відпускання.', dKick: 'Сильніший клік і розгін.',
    dMotor: 'Сам розкручує після кліку.', dCoin: 'Монет за повний оберт.', dBonus: 'Множить усі монети.',
    dCrit: 'Шанс оберту з більшою виплатою.', dReson: 'Більше монет понад 80% швидкості.', dDisc: 'Дешевші прокачки.',
    off: 'вимк.', lv: 'РІВ. {l}', lvCap: 'РІВ. {l}/{m}', rpm: 'об/хв', coinTurn: 'монет за оберт', s: 'с', min: 'хв', h: 'год',
    buyAll: 'ПРОКАЧАТИ ВСЕ', buyAllTip: 'Купує найдешевші рівні, поки вистачає монет.', buyAllDone: 'Прокачано: {n} рів. за {c}', buy: 'ПОКРАЩИТИ', buyN: 'ПОКРАЩИТИ ×{n}', maxed: 'МАКС. РІВЕНЬ', next: '\u2192',
    chance: 'шанс {p}%, ×{x}', resonVal: '+{p}% понад 80%', afterClick: '{t}',
    modeLabel: 'Скільки купувати', all: 'МАКС',
    skinNote: '',
    rCommon: 'Звичайний', rRare: 'Рідкісний', rEpic: 'Епічний', rLegend: 'Легендарний', rMythic: 'Міфічний', rSpecial: 'Особливий', flt_all: 'УСІ', flt_eter: '\u221e ВІЧНІ', flt_norm: 'ЗВИЧАЙНІ',
    eterTip: 'Вічний скін: престиж його НЕ скидає', achPres: '{v}/{n} престижів', achTurns: '{v}/{n} обертів',
    skClassic: 'Класика', skNeon: 'Неон', skGold: 'Золото', skIce: 'Кристал', skLava: 'Пекло', skGalaxy: 'Галактика',
    skFree: 'БЕЗКОШТОВНО', skUse: 'ОБРАТИ', skOn: 'ОБРАНО', skBuy: 'КУПИТИ', skNeed: 'ще {n}',
    mouseOn: 'КРУТИТИ МИШКОЮ: УВІМК', mouseOff: 'КРУТИТИ МИШКОЮ: ВИМК', mouseNote: 'УВІМК: крути мишкою колами навколо спінера. ВИМК: клік / утримання центру.',
    typeLabel: 'ВИД СПІНЕРА', typeNote: '', legs: 'Ніжок: {n}',
    presTitle: 'ПРЕСТИЖ', presLv: 'ПРЕСТИЖ {n}', presNote: 'Скинь усе за постійні бонуси і ще одну ніжку. Кожен престиж потребує більше обертів.',
    presProg: 'ОБЕРТІВ ВІД ОСТАННЬОГО ПРЕСТИЖУ', presBonus: 'ПОСТІЙНІ БОНУСИ', presNow: 'зараз', presNext: 'далі',
    prCoin: 'Усі монети', prMax: 'Макс. швидкість', prKick: 'Сила поштовху', prDrag: 'Тертя (крутиться довше)', prDisc: 'Ціни прокачок', prCrit: 'Шанс вдалого оберту', prGad: 'Швидкість гаджетів (коротші таймери)', prGen: 'Дохід гаджетів (генератор, дощ)', prStart: 'Стартові монети', prLegs: 'Ніжок у спінера',
    ptTitle: 'ОЧКИ ПРЕСТИЖУ', ptSum: 'вільних {f} з {t}', ptNote: '1 престиж = 1 очко.',
    br_speed: 'ШВИДКІСТЬ', br_eco: 'ЕКОНОМІКА', tn_tCoin: 'Інвестиції', td_tCoin: 'Монети +{v}% за рівень', tn_tDisc: 'Опт', td_tDisc: 'Покращення і гаджети -{v}% за рівень', tn_tGen: 'Динамо', td_tGen: 'Генератор монет +{v}% за рівень', ptLockT: 'Спочатку купи вузол вище', ptPoor: 'Не вистачає очок престижу', ptBought: '{n}', ptMaxL: 'МАКС',
    tn_tSpd: 'Розгін', td_tSpd: 'Макс. швидкість +{v}% за рівень', tn_tKick: 'Важка рука', td_tKick: 'Сила поштовху +{v}% за рівень', tn_tGrip: 'Хват', td_tGrip: 'Утримання центру заряджає на +{v}% швидше за рівень',
    tn_tBear: 'Підшипники', td_tBear: 'Тертя і його нижня межа -{v}% за рівень', tn_tMot: 'Форсаж', td_tMot: 'Мотор працює на +{v}% довше за рівень',
    br_gad: 'ГАДЖЕТИ', tn_tGad: 'Автоматика', td_tGad: 'Таймери гаджетів швидші на +{v}% за рівень', tn_tAPow: 'Сервопривід', td_tAPow: 'Сила автоклікера +{v}% за рівень', tn_tTurbo: 'Накопичувач', td_tTurbo: 'Турбо-заряд триває на +{v}% довше за рівень', tn_tRush: 'Позолота', td_tRush: 'Золота лихоманка триває на +{v}% довше за рівень',
    admBtn: 'АДМІН ТУЛС', admPassPh: 'пароль', admGo: 'УВІЙТИ', admBad: 'Невірний пароль.', admBanner: 'АДМІН-РЕЖИМ \u00b7 нічого не зберігається', admExitShort: 'ВИЙТИ',
    admNote: 'Тест-режим: нічого не зберігається. Після виходу дані повернуться.',
    admExit: 'ВИЙТИ З АДМІН-РЕЖИМУ (повернути мої дані)', admOn: 'Адмін-режим УВІМК.: нічого не зберігається', admOff: 'Адмін-режим ВИМК.: дані повернуто', admWinOff: 'Адмін-режим вимкнено, дані повернуто (відкрилось вікно спінера)',
    admCoins: 'Монети', admTurns: 'Оберти', admPres: 'Престижі', admUp: 'Прокачки й гаджети (рівні)', admHy: 'Гіперзаряд', admSkins: 'Скіни', admSpeed: 'Швидкість',
    tabHy: 'ГІПЕРЗАРЯД', hyTitle: 'ГІПЕРЗАРЯД', presShort: 'прест.', hyOpened: 'ГІПЕРЗАРЯД відкрито! З’явилась нова вкладка.',
    hyNote: '',
    hyTease: 'ГІПЕРЗАРЯД відкриється на {n} престижах ({v}/{n}).', hyOpenNote: '',
    hn_hCoin: 'Квантовий дохід', hd_hCoin: 'Усі монети.', hn_hSpd: 'Надрозгін', hd_hSpd: 'Макс. швидкість.', hn_hKick: 'Імпульс', hd_hKick: 'Сила кліку й утримання.',
    hn_hCoast: 'Вічний рух', hd_hCoast: 'Менше тертя.', hn_hGen: 'Реактор', hd_hGen: 'Дохід генератора.',
    hn_hCrit: 'Джекпот-ядро', hd_hCrit: 'Вдалий оберт платить більше.', hn_hDisc: 'Чорний ринок', hd_hDisc: 'Дешевші прокачки й гаджети.',
    hn_hPres: 'Ехо престижів', hd_hPres: 'Підсилює бонус монет від престижів.',
    presRefund: 'Повернути витрачені очки (скинути дерево)', emptyBtn: 'ПУСТИЙ ПРЕСТИЖ', emptySub: 'престиж не додається, забіг скидається, ВСІ очки повертаються', emptySure: 'ТОЧНО? НАТИСНИ ЩЕ РАЗ', emptyDone: 'Пустий престиж: усі очки повернено',
    presWarnT: 'БУДЕ СКИНУТО:', presWarn: 'монети, оберти, прокачки, гаджети, парадокси, гіперзаряд і скіни (крім ВІЧНИХ ∞).',
    presBtn: 'ЗРОБИТИ ПРЕСТИЖ', presSure: 'ТОЧНО? НАТИСНИ ЩЕ РАЗ', presSureSub: 'усе буде скинуто', presNeed: 'ще {n} обертів', presReady: 'готово: увесь прогрес стане бонусами', presMax: 'МАКС. ПРЕСТИЖ',
    capCut: '+{c} монет: рівні вище 100 повернено (прокачки тепер зупиняються на рівні 100)',
    presDone: 'ПРЕСТИЖ {n}! Ніжок: {l}', presDoneK: 'ПРЕСТИЖ {n}! (+{k}) Ніжок: {l}', presBtnK: 'ЗРОБИТИ {k} ПРЕСТИЖІВ', bulkLabel: 'ПРЕСТИЖІВ ЗА РАЗ', bulkNote: 'Кілька престижів за один раз. Кожен наступний престиж у пачці потребує на {g}% більше обертів, ніж попередній (понад звичайне подорожчання), тож велика пачка набагато дорожча, ніж ті самі престижі по одному.', bulkMax: 'МАКС', afkGone: 'Вкладку АВТО прибрано. Монети, вкладені в її прокачки, повернуто: +{c}', presAvail: 'Престиж доступний!', sizeLabel: 'Розмір віджета', resetBest: 'СКИНУТИ РЕКОРД', wipeBtn: 'СКИНУТИ ВЕСЬ ПРОГРЕС СПІНЕРА', wipeSure: 'ТОЧНО? НАТИСНИ ЩЕ РАЗ', wipeNote: 'Видаляє ВСЕ. Не скасувати.', wipeDone: 'Прогрес спінера скинуто', winOpen: 'ВІДКРИТИ У ВІКНІ', winClose: 'ЗАКРИТИ ВІКНО (повернути на шпалери)',
    bought: 'Покращено: {n}', noCoins: 'Не вистачає монет', skinBought: 'Новий скін: {n}', skinSel: 'Скін: {n}',
    tabAch: 'ЦІЛІ', achTitle: 'ДОСЯГНЕННЯ ТА ЧЕЛЕНДЖІ', achNote: 'Виконуй цілі й отримуй вічні скіни та теми столу. Престиж їх не забирає. Торкнись виконаного, щоб його вдягнути.', achSum: 'Виконано: {a} з {b}', achReward: 'Нагорода: скін {s}', achGot: 'ОБРАТИ', achDoneMsg: 'ДОСЯГНЕННЯ: {a} - нагорода: скін {s}!',
    sgAchTitle: 'ДОСЯГНЕННЯ СИНГУЛЯРНОСТІ', sgAchNote: 'Лише для сингулярності: нагороди це космічні скіни (вони працюють тільки тут) і космічні шпалери для всього робочого столу. Досягнення звичайної гри лишаються у звичайній грі.', tabSg: 'СИНГУЛЯРНІСТЬ', tabPu: 'ПУЛЬСАР', sdNoteSg: 'Сингулярність це ОКРЕМА ГРА: жодна прокачка, гаджет, престиж, дерево, гіперзаряд, міні чи скін звичайної гри тут не діють. Спінер стартує з чистої бази й росте лише від пилових прокачок і космічних скінів, які ти заробиш тут.', sdNotePu: 'Друге вікно кінця гри. Пил повільний навмисно: кожен рівень - справжній крок.', sdBal: 'Зоряний пил: {n}', noDust: 'Не вистачає зоряного пилу', perPres: 'престиж', sdOpen: 'УСЕ ПРОКАЧАНО! Відкрились вікна СИНГУЛЯРНІСТЬ і ПУЛЬСАР (зоряний пил).', cometGot: 'Комета! +{n} зоряного пилу',
    achUps: '{v}/{n} рівнів прокачок', achGad: '{v}/{n} рівнів гаджетів', achPx: '{v}/{n} рівнів парадоксів', achAch: '{v}/{n} інших досягнень',
    s2Open: 'ЕТАП II ВІДКРИТО! Усе вимаксовано: другі рівні прокачок унизу вкладки ПРОКАЧКА (дорожчі, більше бонусів).',
    achRewardT: 'Нагорода: тема столу {s}', achDoneMsgT: 'ДОСЯГНЕННЯ: {a} - нагорода: тема столу {s}! Обери її в Edit -> СТИЛЬ -> КОЛЬОРИ.',
    achThemeHead: 'ТЕМИ СТОЛУ', achThemeNote: 'Ці нагороди змінюють увесь робочий стіл: кольори й живий фон. Обери виконану в Edit -> СТИЛЬ -> КОЛЬОРИ (або торкнись її тут, на шпалерах).',
    dtHintWin: 'Обери її в Edit -> СТИЛЬ -> КОЛЬОРИ на шпалерах', dtOnMsg: 'Тема столу: {s}', dtOffMsg: 'Тему столу вимкнено',
    dtDawn: 'Світанок', andtDawn: 'Налагоджувач', dtAurora: 'Полярне сяйво', andtAurora: 'Пів мільйона', dtStars: 'Зоряна ніч', andtStars: 'Скарбничка',
    dtMatrix: 'Матриця', andtMatrix: 'Гаджетоман', dtSynth: 'Синтвейв', andtSynth: 'Ретро-хвиля', dtMagma: 'Магма', andtMagma: 'Гаряча серія',
    dtDeep: 'Глибина', andtDeep: 'Занурення', dtCyber: 'Кіберпанк', andtCyber: 'Перевантаження', dtRoyal: 'Королівське золото', andtRoyal: 'Золота лихоманка',
    dtCrystal: 'Кришталь', andtCrystal: 'Колекціонер', dtEternal: 'Вічність', andtEternal: 'Усе й одразу',
    achCoins: '{v}/{n} монет', achMini: '{v}/{n} мініків', achSkins: '{v}/{n} скінів', achHy: '{v}/{n} рівнів гіперзаряду', achMax: 'розкрути до максимальної швидкості', achMaxDone: 'макс. швидкість досягнуто', achAfk: 'увімкни АВТО-КРУТІННЯ', achAfkDone: 'авто-крутіння ввімкнено',
    tabMini: 'МІНІКИ', miniTitle: 'МІНІКИ', miniNote: 'Малі спінери-улюбленці крутяться поруч із твоїм самі по собі та дають монети й оберти. Слабкого можна ЗНЯТИ в ІНВЕНТАР (рівень збережеться) і поставити кращого. Престиж НЕ скидає ні мініків, ні інвентар.',
    miniSum: 'Мініків {n}/{m}: +{c} монет/с, +{t} обертів/с', miniEmpty: 'Поки немає жодного мініка. Додай першого!', miniAdd: '+ ДОДАТИ МІНІКА', miniAddOff: 'СКАСУВАТИ',
    miniPick: 'Обери скін для нового мініка (від скіна залежить ціна):', miniMax: 'Максимум мініків. Прокачуй наявних!', miniLv: 'РІВ. {l}/{m}',
    miniEff: 'крутиться на {p}% від твоєї макс. швидкості: +{c} монет/с, +{t} обертів/с', miniUp: 'ПРОКАЧАТИ', miniAdded: 'Новий мінік: {n}', miniLvUp: 'Мінік {n}: рівень {l}',
    miniInv: 'ІНВЕНТАР', miniInvEmpty: 'Порожньо. Знятий мінік чекає тут із збереженим рівнем: можна повернути або замінити кращим.', miniBtnOff: 'ЗНЯТИ', miniBtnOn: 'ПОСТАВИТИ', miniBtnSwap: 'ЗАМІНИТИ…', miniBtnRep: 'ЗАМІНИТИ ЦИМ', miniBtnSure: 'ТОЧНО?', miniPickRep: 'Обери, якого мініка замінити (він піде в інвентар):', miniBuyInv: '+ КУПИТИ МІНІКА (в інвентар)', tOff: '{n} (рів. {l}) в інвентарі', tOn: '{n} (рів. {l}) стоїть', tSwap: '{n} (рів. {l}) стоїть, {m} (рів. {q}) пішов в інвентар', tDrop: '{n} (рів. {l}) викинуто', tAddInv: 'Новий мінік в інвентарі: {n}', miniInvFull: 'Інвентар повний: спершу викинь когось.', miniFullAll: 'Немає місця: 4 слоти й інвентар заповнені.', miniOpened: 'МІНІКИ відкрито! З’явилась нова вкладка.', unlTitle: 'ВІДКРИВАЄТЬСЯ:', unlItem: 'від {n} прест.: {t}'
  }
};
const SP_DESC = {aspd: 'dAspd', acoin: 'dAcoin', agen: 'dAgen', afly: 'dAfly', apul: 'dApul', max: 'dMax', coast: 'dCoast', kick: 'dKick', motor: 'dMotor', coin: 'dCoin', bonus: 'dBonus', crit: 'dCrit', reson: 'dReson', res: 'dRes', resT: 'dResT', resR: 'dResR', disc: 'dDisc', auto: 'dAuto', apow: 'dApow', echo: 'dEcho', gen: 'dGen', turbo: 'dTurbo', jack: 'dJack', rain: 'dRain', hold: 'dHold', combo: 'dCombo', gyro: 'dGyro', chain: 'dChain'};
const SP_NAME = {aspd: 'nAspd', acoin: 'nAcoin', agen: 'nAgen', afly: 'nAfly', apul: 'nApul', max: 'upMax', coast: 'upCoast', kick: 'upKick', motor: 'upMotor', coin: 'upCoin', bonus: 'upBonus', crit: 'upCrit', reson: 'upReson', res: 'upRes', resT: 'upResT', resR: 'upResR', disc: 'upDisc', auto: 'nAuto', apow: 'nApow', echo: 'nEcho', gen: 'nGen', turbo: 'nTurbo', jack: 'nJack', rain: 'nRain', hold: 'upHold', combo: 'upCombo', gyro: 'nGyro', chain: 'nChain'};
const SP_GNAME = {move: 'gMove', coin: 'gCoin', eco: 'gEco'};

/* the page that loads this file defines spLangNow() -> 'UA' | 'EN' */
function spx(key, o) {
  const L = typeof spLangNow === 'function' ? spLangNow() : 'UA';
  let s = (SP_TX[L] && SP_TX[L][key]);
  if (s === undefined) s = SP_TX.EN[key];
  if (s === undefined) s = key;
  return o ? s.replace(/\{(\w+)\}/g, (m, k) => o[k] !== undefined ? o[k] : m) : s;
}
function spDur(sec) {   // 3.41: rounded to 0.1 s, so 0.4 x 3 shows 1.2 s and not 1.2000000000000002
  sec = Math.round(sec * 10) / 10;
  if (sec < 90) return String(sec) + ' ' + spx('s');
  const r = Math.round(sec);
  if (r < 5400) return Math.floor(r / 60) + ' ' + spx('min') + ' ' + (r % 60) + ' ' + spx('s');
  return Math.floor(r / 3600) + ' ' + spx('h') + ' ' + Math.round(r % 3600 / 60) + ' ' + spx('min');
}
/* 3.62: the numbers inside the descriptions of gadgets and HYPERCHARGE come from the constants above, so a text can never disagree with the game */
function spDescArgs(id) {
  const f = x => String(+x.toFixed(2)), pc = x => String(+(x * 100).toFixed(1));
  const hy = SP_HY[SP_HY_IX[id]];
  if (id === 'aspd') return {a: pc(SP_AFK_SPD0), p: pc(SP_AFK_SPD_STEP), m: SP_UPD.aspd.cap, b: pc(SP_AFK_SPD0 + SP_AFK_SPD_STEP * SP_UPD.aspd.cap), r: pc(SP_RESON_AT)};   // 3.72
  if (id === 'acoin') return {p: pc(SP_AFK_COIN_STEP)};
  if (id === 'agen') return {p: pc(SP_AFK_GEN_STEP)};
  if (id === 'afly') return {p: pc(SP_FLY_STEP), t: spDur(SP_FLY_RAMP)};   // 3.73
  if (id === 'apul') return {e: f(SP_PUL_EVERY), n: f(SP_PUL_MIN), s: f(SP_PUL_SEC_STEP)};
  if (id === 'auto') return {a: f(SP_AUTO_START), b: f(SP_AUTO_MIN), p: pc(1 - SP_AUTO_K), f: f(SP_AUTO_ABS), m: SP_UPS.find(u => u.id === 'auto').cap};
  if (id === 'apow') return {p: pc(SP_APOW_STEP)};
  if (id === 'echo') return {p: pc(SP_ECHO_STEP), m: pc(SP_ECHO_MAXP)};
  if (id === 'gen') return {p: pc(SP_GEN_PCT)};
  if (id === 'turbo') return {e: f(SP_TURBO_EVERY), s: f(SP_TURBO_STEP), n: f(SP_TURBO_MIN), d: f(SP_TURBO_SEC + SP_TURBO_SEC_STEP), t: f(SP_TURBO_SEC_STEP)};
  if (id === 'jack') return {c: f(SP_CRIT_MUL), j: f(SP_JACK_STEP)};
  if (id === 'rain') return {e: f(SP_RAIN_EVERY), s: f(SP_RAIN_STEP), n: f(SP_RAIN_MIN), d: f(SP_RAIN_SEC), t: f(SP_RAIN_SEC_STEP), c: f(SP_RUSH_MUL), u: f(SP_RUSH_STEP)};
  if (id === 'res') return {p: pc(SP_RESU_STEP), b: pc(SP_RES_BASE)};
  if (id === 'resT') return {s: f(SP_RESH_STEP), n: f(SP_RESH_MIN)};
  if (id === 'resR') return {s: f(SP_RESR_STEP), n: f(SP_RESR_MIN)};
  if (hy) return {v: pc(hy.v), a: f(hy.v), tot: pc(hy.v * hy.cap), m: hy.cap, x: f(1 + hy.v * hy.cap), c0: f(SP_CRIT_MUL), cm: f(SP_CRIT_MUL + hy.v * hy.cap), pw: f(1 + hy.v * hy.cap), n: SP_HY_NEED};
  return {};
}
function spUpVal(P, id, lvl) {   // value of one upgrade / gadget at a given level, as text. 3.38: the bonuses of prestige and of the chosen skin are INCLUDED (the real number)
  const pr = spPres(P), sk = spSkB(P), m = x => '\u00d7' + String(+x.toFixed(2));
  if (id === 'max') return Math.round((SP_MAX + SP_MAX_STEP * lvl) * spPMax(pr) * (1 + (sk.max || 0)) * spTMax(P) / 6) + ' ' + spx('rpm');
  if (id === 'coast') return spDur(spStopTime(lvl, P.upMax, pr, sk, P));
  if (id === 'kick') return m(spKickF(lvl) * spPKick(pr) * spTKick(P) * (1 + (sk.kick || 0)));
  if (id === 'coin') return spFmtD(spCoinsPerTurn(lvl) * spCoinMul(P)) + ' ' + spx('coinTurn');
  if (id === 'bonus') return m(spBonusF(lvl) * spCoinMul(P));
  if (id === 'crit') { const p = spCritP(lvl, pr, sk.crit); return p > 0 ? spx('chance', {p: Math.round(p * 100), x: String(+spCritMul(P).toFixed(1))}) : spx('off'); }
  if (id === 'res') return '+' + String(+(spResMaxAt(P, lvl) * 100).toFixed(1)) + '%';
  if (id === 'resT') return spDur(spResHoldAt(P, lvl));
  if (id === 'resR') return spDur(spResRampAt(P, lvl));
  if (id === 'reson') return lvl ? spx('resonVal', {p: spFmt(Math.round(lvl * SP_RESON_STEP * 100))}) : spx('off');
  if (id === 'motor') return lvl ? spx('afterClick', {t: spDur(SP_MOTOR_SEC * lvl)}) : spx('off');
  if (id === 'disc') { const d = Math.round((1 - Math.max(.12, spPDisc(pr) * spDiscF(lvl) * (1 - (sk.disc || 0)) * spTDisc(P))) * 100); return d > 0 ? '\u2212' + d + '%' : spx('off'); }
  if (id === 'auto') return lvl ? spx('everyS', {t: String(+spAutoSec(lvl, pr, P).toFixed(1))}) : spx('off');
  if (id === 'apow') return '\u00d7' + String(+((1 + SP_APOW_STEP * lvl) * spTAPow(P)).toFixed(2));
  if (id === 'echo') return lvl ? spx('chance', {p: Math.round(spEchoP(lvl) * 100)}).replace(/, .*$/, '') : spx('off');
  if (id === 'gen') return lvl ? spFmtD(lvl * SP_GEN_PCT * spIdleInc(P) * spPGen(pr)) + ' ' + spx('coinSec') : spx('off');
  if (id === 'turbo') return lvl ? spx('turboVal', {e: String(+spTurboEvery(lvl, pr, P).toFixed(1)), d: String(+(spTurboMs(lvl, P) / 1000).toFixed(1))}) : spx('off');
  if (id === 'jack') return '\u00d7' + String(+(SP_CRIT_MUL + SP_JACK_STEP * lvl).toFixed(1));
  if (id === 'hold') return '\u00d7' + String(+(1 + SP_HOLD_STEP * lvl).toFixed(2));
  if (id === 'combo') return lvl ? spx('comboVal', {m: String(+(1 + SP_COMBO_STEP * lvl * SP_COMBO_MAX).toFixed(2)), w: String(+spComboWin(lvl).toFixed(2))}) : spx('off');
  if (id === 'gyro') return lvl ? spx('gyroVal', {p: String(+(SP_GYRO_STEP * lvl * 100).toFixed(1))}) : spx('off');
  if (id === 'aspd') return Math.round(spAfkFrac(P, lvl) * spMaxBase(P) / 6) + ' ' + spx('rpm') + ' (' + Math.round(spAfkFrac(P, lvl) * 100) + '%)';   // 3.72
  if (id === 'acoin') return m(spAfkCoinF(P, lvl));
  if (id === 'agen') return lvl ? spx('afkGenVal', {p: String(+(SP_AFK_GEN_STEP * lvl * 100).toFixed(1))}) : spx('off');
  if (id === 'afly') return lvl ? spx('afkFlyVal', {p: String(+(SP_FLY_STEP * lvl * 100).toFixed(1)), t: spDur(SP_FLY_RAMP)}) : spx('off');   // 3.73
  if (id === 'apul') return lvl ? spx('afkPulVal', {e: String(+spPulEvery(lvl).toFixed(1)), s: String(+spPulSec(lvl).toFixed(2))}) : spx('off');
  if (id === 'chain') return lvl ? spx('chainVal', {p: String(+(spChainP(lvl) * 100).toFixed(1)), x: String(+(1 + spChainAvg(lvl)).toFixed(2))}) : spx('off');
  if (id === 'rain') return lvl ? spx('rainVal', {e: String(+spRainEvery(lvl, pr, P).toFixed(1)), c: String(+spRushX(lvl).toFixed(2)), d: String(+spRainSec(lvl, P).toFixed(1))}) : spx('off');
  return '';
}
function spPxVal(P, u, lvl) {   // 3.65: the value of one PARADOX at a given level
  const id = u.id, m = x => '\u00d7' + String(+x.toFixed(2)), off = spx('off'), v = u.v * lvl;
  if (!lvl) return off;
  if (id === 'xPhase') return '+' + Math.round(v * 100) + '%';
  if (id === 'xZero') return spDur(v);
  if (id === 'xCold') return m(1 + v);
  if (id === 'xInt') return String(+(v * 100).toFixed(1)) + '% ' + spx('perSec');
  if (id === 'xSing') return spx('singVal', {e: String(+spSingEvery(lvl).toFixed(1)), d: String(+spSingSec(lvl).toFixed(1))});
  if (id === 'xGold') return spx('goldVal', {n: SP_GOLD_EVERY, m: String(+spGoldMul(lvl).toFixed(1))});
  if (id === 'xZap') return spx('zapVal', {e: String(+spZapEvery(lvl).toFixed(1))});
  if (id === 'xGift') return spx('giftVal', {p: String(+(v * 100).toFixed(1))});
  if (id === 'xHeir') return spx('heirVal', {p: String(+(v * 100).toFixed(1))});
  if (id === 'xWind') return spx('windVal', {p: Math.round(spWindF(lvl) * 100), e: String(+spWindEvery(lvl).toFixed(1))});
  return '';
}
function spHyVal(P, u, lvl) {   // 3.59: the value of one HYPERCHARGE upgrade at a given level
  const m = x => '\u00d7' + String(+x.toFixed(2)), id = u.id, v = u.v * lvl;
  if (id === 'hCoin' || id === 'hSpd' || id === 'hKick' || id === 'hGen') return m(1 + v);
  if (id === 'hCoast') return v ? '\u2212' + Math.round(v * 100) + '%' : spx('off');
  if (id === 'hCrit') return v ? '+' + v : spx('off');
  if (id === 'hDisc') return v ? '\u2212' + String(+(v * 100).toFixed(1)) + '%' : spx('off');
  if (id === 'hPres') return '^' + String(+(1 + v).toFixed(2));
  if (id === 'hRes') return m(1 + v);
  if (id === 'hResR') return v ? '\u2212' + String(+(v * 100).toFixed(1)) + '%' : spx('off');
  return '';
}
function spSkinVars(el, i) {   // 3.57: the two colours of the whirl (the colours of the chosen skin; very dark ones are replaced by a lighter one of the same skin)
  const s = SP_SKINS[i] || SP_SKINS[0], lum = c => { const m = /^#([0-9a-f]{6})$/i.exec(c); if (!m) return 1; const v = parseInt(m[1], 16); return (((v >> 16) & 255) * .3 + ((v >> 8) & 255) * .59 + (v & 255) * .11) / 255; };
  let a = s.c1, b = s.c2; if (a === 'currentColor') { a = 'var(--accent)'; b = 'var(--warm)'; } else if (lum(a) < .3) { a = lum(b) < .3 ? s.bs : b; b = s.bs; } else if (lum(b) < .3) b = s.bs;
  el.style.setProperty('--sc1', a); el.style.setProperty('--sc2', b);
}
function spAchText(P, s) {   // 3.57: "10 PRESTIGES 3/10" / "10M TURNS 4.2M/10M"; 3.79: all kinds of goals
  const a = s.ach, v = spAchProg(P, s);
  const own = SP_SKINS.indexOf(s) >= 0 ? spOwns(P, SP_SKINS.indexOf(s)) : spDtOwn(P, SP_DT.indexOf(s));   // 3.8: a skin or a desktop theme
  if (a.k === 'max') return spx(own ? 'achMaxDone' : 'achMax');
  if (a.k === 'afk') return spx(own ? 'achAfkDone' : 'achAfk');
  const key = {pres: 'achPres', tot: 'achTurns', coin: 'achCoins', mini: 'achMini', skins: 'achSkins', hy: 'achHy', ups: 'achUps', gad: 'achGad', px: 'achPx', ach: 'achAch', sdl: 'achSdl', cm: 'achCm', sde: 'achSde', sdm: 'achSdm'}[a.k], f = a.k === 'coin' ? spFmt : spAbbr;
  return spx(key, {n: f(a.n), v: f(own ? a.n : Math.min(v, a.n))});   // 3.8: a finished goal always shows full (the levels / coins may have been spent since)
}
function spSkBn(i) {   // the bonus lines of skin i, as texts
  const b = SP_SKINS[i].b;
  return SP_BN_KEYS.filter(k => b[k]).map(k => spx('bn' + k[0].toUpperCase() + k.slice(1)) + ' ' + (k === 'drag' || k === 'disc' ? '\u2212' : '+') + Math.round(b[k] * 100) + '%');
}

/* ---------- 3.36: the rows of the PRESTIGE tab (value at n prestiges) ---------- */
const spMul = x => '\u00d7' + String(+x.toFixed(2));
const SP_PRES_ROWS = [
  {k: 'prCoin', v: n => spMul(spPCoin(n))},
  {k: 'prMax',  v: n => spMul(spPMax(n))},
  {k: 'prRes',  v: n => '+' + String(+(Math.min(SP_RES_CAPX, SP_RES_BASE * spPResB(n)) * 100).toFixed(1)) + '%'},   // 3.62: the biggest resonance bonus to the top speed
  {k: 'prKick', v: n => spMul(spPKick(n))},
  {k: 'prDrag', v: n => '\u2212' + Math.round((1 - spPCoast(n)) * 100) + '%'},
  {k: 'prDisc', v: n => '\u2212' + Math.round((1 - spPDisc(n)) * 100) + '%'},
  {k: 'prCrit', v: n => '+' + Math.round(spPCrit(n) * 100) + '%'},
  {k: 'prGad',  v: n => '\u2212' + Math.round((1 - spPGad(n)) * 100) + '%'},   // 3.47
  {k: 'prGen',  v: n => spMul(spPGen(n))},                                      // 3.47
  {k: 'prStart', v: n => spFmt(spPStart(n))},                                   // 3.47
  {k: 'prLegs', v: n => String(SP_LEGS[Math.min(SP_LEGS.length - 1, n)])}
];

/* ---------- small pictures ---------- */
function spTypeIcon(n) {   // spinner with n legs, for the type buttons
  let s = '<svg viewBox="-20 -20 40 40" fill="none" stroke="currentColor" stroke-width="2.4" stroke-linecap="round">';
  for (let i = 0; i < n; i++) { const a = Math.PI * 2 * i / n - Math.PI / 2, x = Math.cos(a) * 12, y = Math.sin(a) * 12; s += '<line x1="0" y1="0" x2="' + x.toFixed(1) + '" y2="' + y.toFixed(1) + '"/><circle cx="' + (Math.cos(a) * 14.5).toFixed(1) + '" cy="' + (Math.sin(a) * 14.5).toFixed(1) + '" r="3.6" fill="currentColor" stroke="none"/>'; }
  return s + '<circle cx="0" cy="0" r="4" fill="rgba(0,0,0,.35)"/></svg>';
}
function spSkinSvg(i, uid) {   // a small 3-leg spinner in the colours of skin i (3.68: uid = a mini: own gradient id, the turning part is a <g class="sp-mn-rot">)
  const s = SP_SKINS[i], id = 'spsk' + i + (uid || '');
  const R0 = uid ? '<g class="sp-mn-rot"><circle r="25" fill="none" stroke="none"/>' : '', R1 = uid ? '</g>' : '';   // 3.68: the invisible circle makes the box of the turning part symmetric: the centre of the turn is exactly the hub
  let h = '<svg viewBox="-26 -26 52 52"><defs><linearGradient id="' + id + '" x1="0" y1="0" x2="1" y2="0"><stop offset="0" stop-color="' + s.c1 + '"/><stop offset="1" stop-color="' + s.c2 + '"/></linearGradient></defs>';
  if (s.ac) {   // 3.7: an air conditioner (outdoor unit): body, round grille, 3 wide blades, hub
    h += '<rect x="-24" y="-24" width="48" height="48" rx="7" fill="' + s.bf + '" stroke="' + s.bs + '" stroke-width="1.6"/>';
    [21, 16, 11].forEach(r => { h += '<circle r="' + r + '" fill="none" stroke="' + s.bs + '" stroke-width=".7" opacity=".75"/>'; });
    h += R0;
    for (let k = 0; k < 3; k++) h += '<path transform="rotate(' + (k * 120) + ')" d="M0 0 C4 -11 14 -20 21 -12 C17 -4 8 0 0 0Z" fill="url(#' + id + ')" stroke="' + s.bs + '" stroke-width=".6"/>';
    return h + '<circle r="5" fill="#2a7fb0" stroke="#ffffff" stroke-width="1.4"/>' + R1 + '</svg>';
  }
  if (s.fan) {   // 3.56: a cooler: frame, 5 curved blades, hub
    h += (s.rd ? '<circle r="24" fill="' + s.bf + '" stroke="' + s.bs + '" stroke-width="1.6"/>' : '<rect x="-24" y="-24" width="48" height="48" rx="9" fill="' + s.bf + '" stroke="' + s.bs + '" stroke-width="1.6"/><circle r="21" fill="none" stroke="' + s.c2 + '" stroke-width=".8" opacity=".6"/>');   // 3.58: round frames (rd) for the round coolers
    h += R0;
    for (let k = 0; k < 5; k++) h += '<path transform="rotate(' + (k * 72) + ')" d="M0 0 C3 -9 12 -20 20 -14 C16 -7 8 -2 0 0Z" fill="url(#' + id + ')" stroke="' + s.bs + '" stroke-width=".6"/>';
    return h + '<circle r="5" fill="#0a1018" stroke="' + s.bs + '" stroke-width="1.6"/>' + R1 + '</svg>';
  }
  h += R0;
  [-90, 30, 150].forEach(a => {
    h += '<g transform="rotate(' + a + ')"><rect x="0" y="-2.8" width="16" height="5.6" rx="2.8" fill="url(#' + id + ')"/>';
    h += s.dia ? '<rect x="13" y="-5.2" width="10.4" height="10.4" rx="1.6" transform="rotate(45 18.2 0)" fill="' + s.bf + '" stroke="' + s.bs + '" stroke-width="1.5"/>'
               : '<circle cx="19" cy="0" r="5.4" fill="' + s.bf + '" stroke="' + s.bs + '" stroke-width="1.6"/>';
    h += '</g>';
  });
  return h + '<circle r="5.6" fill="#0a1018" stroke="' + s.c2 + '" stroke-width="1.8"/>' + R1 + '</svg>';
}

/* ======================= THE POPUP (stats, tabs UPGRADES / GADGETS / SKINS / PRESTIGE / SETTINGS) =======================
   spuiMount(root, main, act)  builds it once. main = the wallpaper page (it also has the size buttons and the "open in a window" buttons).
   act = {buy(id, mode), skin(i), type(i), reset(), size(d), win(), changed()}: what the pages do with the clicks (they change their own spinner object and save it).
   spuiRender(P) refreshes all texts and states in place (cheap: nothing is rebuilt). 3.37: tab GADGETS, coins / turns per second, the bonus line under every upgrade, skin bonuses. */
const SPX = {surf: 0, miniPick: false, miniSel: -1, miniDel: -1, tab: 'up', flt: 'all', mode: 1, act: null, main: false, mounted: false, pconf: false, ptm: 0};
const spq = id => document.getElementById(id);
const spSet = (el, s) => { if (el && el.textContent !== s) el.textContent = s; };
const SP_MODE_HTML = '<button type="button" data-m="1">&times;1</button><button type="button" data-m="10">&times;10</button><button type="button" data-m="max">MAX</button>';

function spMakeRow(u, parent, hy) {   // one upgrade / gadget row (3.59: hy = a HYPERCHARGE row)
  const row = document.createElement('div'); row.className = (hy === 'px' || hy === 'sd') ? 'sp-up px' : hy ? 'sp-up hy' : 'sp-up'; row.dataset.id = u.id;
  row.innerHTML = '<span class="sp-up-ic"><svg viewBox="0 0 24 24" fill="none" stroke="currentColor" stroke-width="1.9" stroke-linecap="round" stroke-linejoin="round">' + SP_ICONS[u.id] + '</svg></span>' +
    '<div class="sp-up-info"><div class="sp-up-top"><b></b><em class="sp-lv"></em></div><small class="sp-up-d"></small><div class="sp-up-val"></div><div class="sp-up-bar"><i></i></div></div>' +
    '<button class="sp-buy" type="button"><span class="sp-buy-l"></span><b class="sp-buy-p"></b></button>';
  u.el = {row, name: row.querySelector('b'), lv: row.querySelector('.sp-lv'), d: row.querySelector('.sp-up-d'), val: row.querySelector('.sp-up-val'), bar: row.querySelector('.sp-up-bar'), barI: row.querySelector('.sp-up-bar i'),
    btn: row.querySelector('.sp-buy'), bl: row.querySelector('.sp-buy-l'), bp: row.querySelector('.sp-buy-p')};
  u.el.btn.onclick = () => { if (hy === 'sd') { if (SPX.act.sdbuy) SPX.act.sdbuy(u.id, SPX.mode); } else if (hy === 'px') { if (SPX.act.pbuy) SPX.act.pbuy(u.id, SPX.mode); } else if (hy) { if (SPX.act.hbuy) SPX.act.hbuy(u.id, SPX.mode); } else if (SPX.act.buy) SPX.act.buy(u.id, SPX.mode); };
  parent.appendChild(row);
}
function spuiMount(root, main, act) {
  if (!root || SPX.mounted) return;
  SPX.mounted = true; SPX.main = !!main; SPX.act = act || {};
  root.innerHTML =
    '<div class="sp-pop-head"><span id="spPopTitle" class="sp-pop-title"></span><span id="spPopPres" class="sp-pop-pres" style="display:none"></span><span class="sp-pop-r">' +
      '<button type="button" class="sp-pop-ic" data-tab="lb" id="spIcLb"><svg viewBox="0 0 24 24"><path d="M7 4h10v5a5 5 0 0 1-10 0zM7 6H4v1a3 3 0 0 0 3 3M17 6h3v1a3 3 0 0 1-3 3M12 14v4M8.5 20h7"/></svg></button><button type="button" class="sp-pop-ic" data-tab="set" id="spIcSet"><svg viewBox="0 0 24 24"><circle cx="12" cy="12" r="3"/><path d="M12 3v3M12 18v3M3 12h3M18 12h3M5.6 5.6l2.1 2.1M16.3 16.3l2.1 2.1M18.4 5.6l-2.1 2.1M7.7 16.3l-2.1 2.1"/></svg></button>' +
      (main ? '<button id="spPopWin" class="sp-pop-win" type="button"></button>' : '') + '<button id="spPopClose" class="sp-pop-x" type="button">&times;</button></span></div>' +
    '<div id="spAdmBanner" class="sp-adm-banner" style="display:none"><span id="spAdmBannerT"></span><button id="spAdmQuit" type="button"></button></div>' +
    '<div id="spModeBar" class="sp-modebar" style="display:none"><button id="spModeBtn" class="sp-modebtn" type="button"></button></div>' +
    '<div class="sp-stats"><div class="sp-stat coin"><small id="spStL1"></small><b id="spStCoins"></b></div><div class="sp-stat"><small id="spStL2"></small><b id="spStTurns"></b></div></div>' +
    '<div class="sp-stats sp-rates"><div class="sp-stat"><small id="spStL4"></small><b id="spStRC"></b></div><div class="sp-stat"><small id="spStL5"></small><b id="spStRT"></b></div></div>' +
    '<div id="spTabs" class="sp-tabs" role="tablist"><button type="button" role="tab" data-tab="up"><svg class="sp-tab-ic" viewBox="0 0 24 24" fill="none" stroke="currentColor" stroke-width="1.9" stroke-linecap="round" stroke-linejoin="round" aria-hidden="true"><path d="M12 19V5M5 12l7-7 7 7"/></svg><span></span><i></i></button><button type="button" role="tab" data-tab="gad"><svg class="sp-tab-ic" viewBox="0 0 24 24" fill="none" stroke="currentColor" stroke-width="1.9" stroke-linecap="round" stroke-linejoin="round" aria-hidden="true"><path d="M13 3L5 14h6l-1 7 8-11h-6z"/></svg><span></span><i></i></button><button type="button" role="tab" data-tab="par"><svg class="sp-tab-ic" viewBox="0 0 24 24" fill="none" stroke="currentColor" stroke-width="1.9" stroke-linecap="round" stroke-linejoin="round" aria-hidden="true"><circle cx="12" cy="12" r="1.8"/><ellipse cx="12" cy="12" rx="9" ry="3.6"/><ellipse cx="12" cy="12" rx="9" ry="3.6" transform="rotate(60 12 12)"/><ellipse cx="12" cy="12" rx="9" ry="3.6" transform="rotate(120 12 12)"/></svg><span></span><i></i></button><button type="button" role="tab" data-tab="hy"><svg class="sp-tab-ic" viewBox="0 0 24 24" fill="none" stroke="currentColor" stroke-width="1.9" stroke-linecap="round" stroke-linejoin="round" aria-hidden="true"><path d="M12 3l2.5 6.5L21 12l-6.5 2.5L12 21l-2.5-6.5L3 12l6.5-2.5z"/></svg><span></span><i></i></button><button type="button" role="tab" data-tab="mini"><svg class="sp-tab-ic" viewBox="0 0 24 24" fill="none" stroke="currentColor" stroke-width="1.9" stroke-linecap="round" stroke-linejoin="round" aria-hidden="true"><rect x="4" y="4" width="7" height="7" rx="1.5"/><rect x="13" y="4" width="7" height="7" rx="1.5"/><rect x="4" y="13" width="7" height="7" rx="1.5"/><rect x="13" y="13" width="7" height="7" rx="1.5"/></svg><span></span><i></i></button><button type="button" role="tab" data-tab="skin"><svg class="sp-tab-ic" viewBox="0 0 24 24" fill="none" stroke="currentColor" stroke-width="1.9" stroke-linecap="round" stroke-linejoin="round" aria-hidden="true"><path d="M12 3c4 4.5 6 7.5 6 10.5a6 6 0 0 1-12 0C6 10.5 8 7.5 12 3z"/></svg><span></span><i></i></button><button type="button" role="tab" data-tab="sg"><span></span><i></i></button><button type="button" role="tab" data-tab="pu"><span></span><i></i></button><button type="button" role="tab" data-tab="hz"><span></span><i></i></button><button type="button" role="tab" data-tab="ach"><svg class="sp-tab-ic" viewBox="0 0 24 24" fill="none" stroke="currentColor" stroke-width="1.9" stroke-linecap="round" stroke-linejoin="round" aria-hidden="true"><circle cx="12" cy="9" r="5"/><path d="M8.6 13.4L7 21l5-3 5 3-1.6-7.6"/></svg><span></span><i></i></button><button type="button" role="tab" data-tab="pres"><svg class="sp-tab-ic" viewBox="0 0 24 24" fill="none" stroke="currentColor" stroke-width="1.9" stroke-linecap="round" stroke-linejoin="round" aria-hidden="true"><path d="M4 18l2-10 6 5 6-5 2 10z"/></svg><span></span><i></i></button></div>' +
    '<div class="sp-body">' +
      '<section class="sp-pane" data-pane="up">' + spAdvHtml('Up') + '<p id="spResNote" class="sp-note sp-res-note"></p><div class="sp-buymode" role="group">' + SP_MODE_HTML + '</div><button type="button" class="sp-buyall" data-scope="up"></button><div id="spUps"></div></section>' +
      '<section class="sp-pane" data-pane="gad">' + spAdvHtml('Gad') + '<p id="spGadNote" class="sp-note"></p><div class="sp-buymode" role="group">' + SP_MODE_HTML + '</div><button type="button" class="sp-buyall" data-scope="gad"></button><div id="spGads"></div></section>' +
      '<section class="sp-pane" data-pane="par"><div class="sp-buymode" role="group">' + SP_MODE_HTML + '</div><button type="button" class="sp-buyall" data-scope="px"></button><div id="spPxs"></div></section>' +
      '<section class="sp-pane" data-pane="mini"><div class="sp-hy-hero sp-mn-hero"><b id="spMnTitle"></b><p id="spMnNote" class="sp-note"></p><p id="spMnSum" class="sp-note sp-mn-sum"></p></div><div id="spMnBody" class="sp-mn-body"></div></section>' +
      '<section class="sp-pane" data-pane="skin"><p id="spSkinNote" class="sp-note"></p><div id="spSkinFlt" class="sp-buymode sp-skin-flt" role="group"><button type="button" data-f="all"></button><button type="button" data-f="eter"></button><button type="button" data-f="norm"></button></div><div id="spSkins" class="sp-skins"></div></section>' +
      '<section class="sp-pane" data-pane="pres">' +
        '<div class="sp-pres-hero"><b id="spPrLv" class="sp-pres-lv"></b><p id="spPrNote" class="sp-note"></p></div><p id="spPrHy" class="sp-note sp-hy-tease"></p>' +
        '<div class="sp-pres-prog"><div class="sp-pres-ptxt"><span id="spPrPT"></span><b id="spPrPV"></b></div><div class="sp-up-bar sp-pres-bar"><i id="spPrBar"></i></div></div>' +
        '<div id="spPrHead" class="sp-grp"></div><div class="sp-pres-cols"><span id="spPrC1"></span><span id="spPrC2"></span></div><div id="spPrRows" class="sp-pres-rows"></div>' +
        '<div id="spPtHead" class="sp-grp"></div><p id="spPtNote" class="sp-note"></p><div id="spPtSum" class="sp-pt-sum"></div><div id="spTree" class="sp-tree"></div>' +
        '<div class="sp-pres-warn"><b id="spPrWT"></b> <span id="spPrW"></span></div>' +
        '<button id="spRefund" class="sp-pt-tog" type="button"></button>' +
        '<div id="spPrBulkL" class="sp-grp"></div><p id="spPrBulkN" class="sp-note"></p><div id="spPrBulk" class="sp-buymode sp-bulk" role="group"></div>' +
        '<button id="spPrBtn" class="sp-pres-btn" type="button"><span id="spPrBtnL" class="sp-pres-btn-l"></span><small id="spPrBtnS"></small></button>' +
        '<button id="spEmptyBtn" class="sp-pres-btn sp-empty" type="button"><span id="spEmptyL" class="sp-pres-btn-l"></span><small id="spEmptyS"></small></button>' +
      '</section>' +
      '<section class="sp-pane" data-pane="hy"><div class="sp-hy-hero"><b id="spHyTitle"></b><p id="spHyNote" class="sp-note"></p></div><div class="sp-buymode" role="group">' + SP_MODE_HTML + '</div><button type="button" class="sp-buyall" data-scope="hy"></button><div id="spHys"></div></section>' +
      '<section class="sp-pane" data-pane="sg"><div class="sp-hy-hero"><b id="spSgTitle"></b><p id="spSgNote" class="sp-note"></p><p id="spSgBal" class="sp-note sp-mn-sum"></p></div><div class="sp-buymode" role="group">' + SP_MODE_HTML + '</div><div id="spSgs"></div>' + '<div class="sp-sdrst-box"><button type="button" class="sp-pres-btn sp-empty sp-sdrst" data-w="0"><span class="sp-pres-btn-l"></span><small></small></button><button type="button" class="sp-pres-btn sp-empty sp-sdrst" data-w="1"><span class="sp-pres-btn-l"></span><small></small></button></div>' + '</section>' +
      '<section class="sp-pane" data-pane="pu"><div class="sp-hy-hero"><b id="spPuTitle"></b><p id="spPuNote" class="sp-note"></p><p id="spPuBal" class="sp-note sp-mn-sum"></p></div><div class="sp-buymode" role="group">' + SP_MODE_HTML + '</div><div id="spPus"></div>' + '<div class="sp-sdrst-box"><button type="button" class="sp-pres-btn sp-empty sp-sdrst" data-w="0"><span class="sp-pres-btn-l"></span><small></small></button><button type="button" class="sp-pres-btn sp-empty sp-sdrst" data-w="1"><span class="sp-pres-btn-l"></span><small></small></button></div>' + '</section>' +
      '<section class="sp-pane" data-pane="hz"><div class="sp-hy-hero"><b id="spHzTitle"></b><p id="spHzNote" class="sp-note"></p><p id="spHzBal" class="sp-note sp-mn-sum"></p><p id="spHzI1" class="sp-note"></p><p id="spHzI2" class="sp-note"></p><p id="spHzSt" class="sp-note sp-hz-st"></p></div><div class="sp-sdrst-box"><button type="button" id="spHzCh" class="sp-pres-btn sp-empty"><span class="sp-pres-btn-l"></span><small></small></button><button type="button" id="spHzCo" class="sp-pres-btn sp-empty"><span class="sp-pres-btn-l"></span><small></small></button></div><div class="sp-buymode" role="group">' + SP_MODE_HTML + '</div><div id="spHzs"></div></section>' +
      '<section class="sp-pane" data-pane="ach"><div class="sp-hy-hero"><b id="spAchTitle"></b><p id="spAchNote" class="sp-note"></p><p id="spAchSum" class="sp-note sp-mn-sum"></p></div><div id="spAchList" class="sp-ach-list"></div></section>' +
      '<section class="sp-pane" data-pane="lb">' + (typeof lbPaneHtml === 'function' ? lbPaneHtml() : '') + '</section>' +
      '<section class="sp-pane" data-pane="set"><div id="spTypeLabel" class="sp-sub"></div><div id="spTypes" class="sp-types"></div><p id="spTypeNote" class="sp-note"></p><div id="spThemeLabel" class="sp-sub"></div><div id="spThemes" class="sp-themes"></div><div id="spMenuLabel" class="sp-sub"></div><div id="spMenus" class="sp-menus"></div><div id="spAbuLabel" class="sp-sub" style="display:none"></div><p id="spAbuNote" class="sp-note" style="display:none"></p><div id="spAbu" class="sp-abu" style="display:none"></div><button id="spMouseBtn" class="wide-btn sp-openwin" type="button" style="display:none"></button><p id="spMouseNote" class="sp-note" style="display:none"></p><button id="spWipeBtn" class="wide-btn sp-openwin sp-wipe" type="button"></button><p id="spWipeNote" class="sp-note"></p>' + spAdmHtml() +
        (main ? '<div class="size-row sp-size-row"><span id="spSizeName" class="size-row-name"></span><div class="size-controls"><button id="spSizeDown" type="button" aria-label="-">&minus;</button><span id="spSizeVal" class="size-value">M</span><button id="spSizeUp" type="button" aria-label="+">+</button></div></div>' +
                 '<button id="spOpenWin" class="wide-btn sp-openwin host-only" type="button"></button>' : '') +
        '</section>' +
    '</div>';
  // upgrade rows (built once, grouped) and gadget rows
  const box = spq('spUps'), gbox = spq('spGads');
  SP_UPS_SHOWN.forEach(u => spMakeRow(u, box));   // 3.45: one list, sorted by the moment they open
  SP_GADS_SHOWN.forEach(u => spMakeRow(u, gbox));
  SP_SD.forEach(u => spMakeRow(u, spq(u.win === 'sg' ? 'spSgs' : u.win === 'hz' ? 'spHzs' : 'spPus'), 'sd'));   // 3.85
  SP_PX.forEach(u => spMakeRow(u, spq('spPxs'), 'px'));   // 3.65: PARADOXES rows
  SP_HY.forEach(u => spMakeRow(u, spq('spHys'), true));   // 3.59: HYPERCHARGE rows
  // skin cards (3.37: with the bonus lines)
  const sk = spq('spSkins');
  SP_SKIN_ORDER.forEach(i => {
    const s = SP_SKINS[i], b = document.createElement('button'); b.type = 'button'; b.className = 'sp-skin'; b.dataset.sk = i;
    b.innerHTML = '<span class="sp-skin-pv">' + spSkinSvg(i) + '</span><b></b><em class="sp-skin-r"></em><small></small><span class="sp-skin-bns">' + '<i></i><i></i><i></i><i></i><i></i><i></i><i></i>' + '</span><span class="sp-skin-btn"></span>';
    b.style.setProperty('--rc', SP_RAR_COL[s.r]); if (s.eter) b.classList.add('eter');
    s.el = {card: b, name: b.querySelector('b'), rar: b.querySelector('.sp-skin-r'), small: b.querySelector('small'), bns: [...b.querySelectorAll('.sp-skin-bns i')], btn: b.querySelector('.sp-skin-btn')};
    b.onclick = () => { if (SPX.act.skin) SPX.act.skin(i); };
    sk.appendChild(b);
  });
  // 3.79: achievement rows (built once; texts are refreshed by spuiAch while the tab is open)
  const al = spq('spAchList');
  if (al) SP_ACH_ORDER.concat(SP_SG_ORDER).forEach(i => {
    const s = SP_SKINS[i], row = document.createElement('button'); row.type = 'button'; row.className = 'sp-ach'; row.dataset.sk = i;
    row.innerHTML = '<span class=\"sp-ach-pv\">' + spSkinSvg(i, 'a') + '</span><span class=\"sp-ach-i\"><b></b><small></small><em></em><span class=\"sp-up-bar\"><i></i></span></span><span class=\"sp-ach-st\"></span>';
    s.achEl = {row, name: row.querySelector('b'), goal: row.querySelector('small'), rew: row.querySelector('em'), bar: row.querySelector('.sp-up-bar i'), st: row.querySelector('.sp-ach-st')};
    row.onclick = () => { if (row.classList.contains('done') && SPX.act.skin) SPX.act.skin(i); };
    al.appendChild(row);
  });
  if (al) {   // 3.8: the DESKTOP THEME rows (below the skins, with their own heading)
    const h = document.createElement('div'); h.className = 'sp-ach-h'; h.innerHTML = '<b></b><small></small>'; al.appendChild(h); SPX.achH = {t: h.children[0], n: h.children[1]};
    SP_DT.forEach((d, j) => {
      const row = document.createElement('button'); row.type = 'button'; row.className = 'sp-ach sp-ach-dt'; row.dataset.dt = j;
      row.innerHTML = '<span class="sp-ach-pv">' + spDtSvg(j) + '</span><span class="sp-ach-i"><b></b><small></small><em></em><span class="sp-up-bar"><i></i></span></span><span class="sp-ach-st"></span>';
      d.achEl = {row, name: row.querySelector('b'), goal: row.querySelector('small'), rew: row.querySelector('em'), bar: row.querySelector('.sp-up-bar i'), st: row.querySelector('.sp-ach-st')};
      row.onclick = () => { if (row.classList.contains('done') && SPX.act.dtheme) SPX.act.dtheme(j); };
      al.appendChild(row);
    });
  }
  // prestige rows + button (3.36)
  const pr = spq('spPrRows');
  SP_PRES_ROWS.forEach(r => {
    const d = document.createElement('div'); d.className = 'sp-pres-row';
    d.innerHTML = '<span class="sp-pres-k"></span><span class="sp-pres-v"></span><span class="sp-pres-arr">\u2192</span><span class="sp-pres-v nx"></span>';
    r.el = {k: d.children[0], now: d.children[1], next: d.children[3], arr: d.children[2]}; pr.appendChild(d);
  });
  spq('spModeBtn').onclick = () => { if (SPX.act.sgmode) SPX.act.sgmode(); };   // 3.87: ENTER / BACK
  spq('spPrBtn').onclick = () => {   // two presses: the first one only asks "are you sure?" (it falls back after a few seconds), the second one does it
    if (spq('spPrBtn').disabled) return;
    if (!SPX.pconf) { SPX.pconf = true; clearTimeout(SPX.ptm); SPX.ptm = setTimeout(() => { SPX.pconf = false; if (SPX.act.rerender) SPX.act.rerender(); }, 4500); if (SPX.act.rerender) SPX.act.rerender(); return; }
    SPX.pconf = false; clearTimeout(SPX.ptm);
    if (SPX.act.prestige) SPX.act.prestige();
  };
  // 3.52: the prestige point tree (built once) + the switch and the empty prestige
  const tr = spq('spTree'); let lastBr = null;
  SP_TREE.forEach(n => {
    if (n.br !== lastBr) { lastBr = n.br; const h = document.createElement('div'); h.className = 'sp-pt-br'; n.brEl = h; tr.appendChild(h); }
    const b = document.createElement('button'); b.type = 'button'; b.className = 'sp-pt-n'; b.style.marginLeft = (n.dep * 14) + 'px';
    b.innerHTML = '<b></b><small></small><span class="sp-pt-lv"></span><span class="sp-pt-cost"></span>';
    n.el = {btn: b, name: b.children[0], desc: b.children[1], lv: b.children[2], cost: b.children[3]};
    b.onclick = () => { if (SPX.act.node) SPX.act.node(n.id); };
    tr.appendChild(b);
  });
  spq('spRefund').onclick = () => { SPX.refund = !SPX.refund; if (SPX.act.rerender) SPX.act.rerender(); };
  SP_BULK_OPTS.forEach(o => {   // 3.83: the batch size chips (x1 / x5 / x10 / x25 / MAX)
    const b = document.createElement('button'); b.type = 'button'; b.dataset.k = String(o);
    b.onclick = () => { SPX.pbulk = o; SPX.pconf = false; clearTimeout(SPX.ptm); if (SPX.act.rerender) SPX.act.rerender(); };
    spq('spPrBulk').appendChild(b);
  });
  spq('spWipeBtn').onclick = () => {   // 3.6: full reset, two presses
    if (!SPX.wconf) { SPX.wconf = true; clearTimeout(SPX.wtm); SPX.wtm = setTimeout(() => { SPX.wconf = false; if (SPX.act.rerender) SPX.act.rerender(); }, 4500); if (SPX.act.rerender) SPX.act.rerender(); return; }
    SPX.wconf = false; clearTimeout(SPX.wtm); if (SPX.act.wipe) SPX.act.wipe();
  };
  spq('spEmptyBtn').onclick = () => {
    if (!SPX.econf) { SPX.econf = true; clearTimeout(SPX.etm); SPX.etm = setTimeout(() => { SPX.econf = false; if (SPX.act.rerender) SPX.act.rerender(); }, 4500); if (SPX.act.rerender) SPX.act.rerender(); return; }
    SPX.econf = false; clearTimeout(SPX.etm); if (SPX.act.empty) SPX.act.empty();
  };
  { const h1 = spq('spHzCh'), h2 = spq('spHzCo'); if (h1) h1.onclick = () => { if (SPX.act.hzcharge) SPX.act.hzcharge(SPX.mode); }; if (h2) h2.onclick = () => { if (SPX.act.hzcollect) SPX.act.hzcollect(); }; }   // 3.92
  root.querySelectorAll('.sp-sdrst').forEach(b => { b.onclick = () => {   // 3.89: reset of the stardust upgrades (two clicks)
    const w = b.dataset.w;
    if (SPX.sdrc !== w) { SPX.sdrc = w; clearTimeout(SPX.sdrt); SPX.sdrt = setTimeout(() => { SPX.sdrc = null; if (SPX.act.rerender) SPX.act.rerender(); }, 4500); if (SPX.act.rerender) SPX.act.rerender(); return; }
    SPX.sdrc = null; clearTimeout(SPX.sdrt); if (SPX.act.sdreset) SPX.act.sdreset(w === '1');
  }; });
  // tabs, buy mode (one for upgrades, one for gadgets: they always show the same choice), settings
  root.querySelectorAll('#spTabs button').forEach(b => { b.onclick = () => spuiTab(b.dataset.tab); });
  spThemeMount(); spSetExtraMount(); root.querySelectorAll('.sp-adv-buy').forEach(b => { b.onclick = () => { const id = b.closest('.sp-adv').dataset.id; if (id && SPX.act.buy) SPX.act.buy(id, 1); }; });   // 3.74
  { const bar = root.querySelector('#spTabs'); if (bar) bar.addEventListener('wheel', e => { if (bar.scrollWidth > bar.clientWidth && Math.abs(e.deltaY) > Math.abs(e.deltaX)) { bar.scrollLeft += e.deltaY; e.preventDefault(); } }, {passive: false}); }   // 3.73: the mouse wheel scrolls the tabs sideways
  root.querySelectorAll('.sp-pop-ic').forEach(b => { b.onclick = () => spuiTab(SPX.tab === b.dataset.tab ? 'up' : b.dataset.tab); });   // 3.51: RATING and SETTINGS are icons in the header (press again to go back)
  root.querySelectorAll('.sp-buymode:not(.lb-cats):not(.sp-skin-flt):not(.sp-bulk) button').forEach(b => { b.onclick = () => { SPX.mode = b.dataset.m === 'max' ? 'max' : Number(b.dataset.m); if (SPX.act.rerender) SPX.act.rerender(); }; });
  root.querySelectorAll('.sp-buyall').forEach(b => { b.onclick = () => { if (!b.disabled && SPX.act.buyall) SPX.act.buyall(b.dataset.scope); }; });   // 3.62: UPGRADE ALL
  {   // 3.68 MINIS: one handler for the whole pane (the rows are rebuilt when something changes)
    const mb = spq('spMnBody');
    if (mb) mb.onclick = e => {
      const b = e.target.closest ? e.target.closest('button') : null; if (!b || !mb.contains(b)) return;
      const A = SPX.act.mini, cl = b.classList, slot = Number(b.dataset.slot), iv = Number(b.dataset.inv);
      if (!A) return;
      if (cl.contains('sp-mn-up')) { SPX.miniDel = -1; A('up', slot); }
      else if (cl.contains('sp-mn-off')) { SPX.miniDel = -1; A('off', slot); }
      else if (cl.contains('sp-mn-rep')) { const s = SPX.miniSel; SPX.miniSel = -1; SPX.miniDel = -1; A('on', s, slot); }   // 3.69: replace the worn mini with the chosen one from the inventory
      else if (cl.contains('sp-mn-on')) { SPX.miniDel = -1; if (b.dataset.m === 'swap') { SPX.miniSel = SPX.miniSel === iv ? -1 : iv; if (SPX.act.rerender) SPX.act.rerender(); } else A('on', iv); }
      else if (cl.contains('sp-mn-drop')) { SPX.miniSel = -1; if (SPX.miniDel === iv) { SPX.miniDel = -1; A('drop', iv); } else { SPX.miniDel = iv; if (SPX.act.rerender) SPX.act.rerender(); } }   // two clicks: the first asks "SURE?"
      else if (cl.contains('sp-mn-sk')) { SPX.miniPick = false; SPX.miniSel = -1; SPX.miniDel = -1; A('add', Number(b.dataset.sk)); }
      else if (b.id === 'spMnAdd') { SPX.miniPick = !SPX.miniPick; if (SPX.act.rerender) SPX.act.rerender(); }
    };
  }
  const tp = spq('spTypes');
  SP_LEGS.forEach((n, i) => { const b = document.createElement('button'); b.type = 'button'; b.className = 'sp-type'; b.dataset.ty = i; b.innerHTML = spTypeIcon(n) + '<span></span>'; b.onclick = () => { if (SPX.act.type) SPX.act.type(i); }; tp.appendChild(b); });
  spq('spMouseBtn').onclick = () => { if (SPX.act.mouse) SPX.act.mouse(); };
  root.querySelectorAll('#spSkinFlt button').forEach(b => { b.onclick = () => { SPX.flt = b.dataset.f; if (SPX.act.rerender) SPX.act.rerender(); }; });   // 3.57: ALL / ETERNAL / REGULAR
  if (main) {
    spq('spSizeDown').onclick = () => { if (SPX.act.size) SPX.act.size(-1); };
    spq('spSizeUp').onclick = () => { if (SPX.act.size) SPX.act.size(1); };
    spq('spOpenWin').onclick = () => { if (SPX.act.win) SPX.act.win(); };
    spq('spPopWin').onclick = () => { if (SPX.act.win) SPX.act.win(); };
  }
  {   // 3.61: ADMIN TOOLS (password -> test mode; the pages decide what entering / leaving does: SPX.act.admEnter / admExit / adm)
    const inp = spq('spAdmPass');
    if (inp) {
      ['keydown', 'keyup', 'keypress'].forEach(ev => inp.addEventListener(ev, e => e.stopPropagation()));   // typing must not reach the hotkeys of the page
      const go = () => {
        const ok = spAdminCheck(inp.value); inp.value = '';
        if (ok) { SPX.admAsk = false; SPX.admErr = false; if (SPX.act.admEnter) SPX.act.admEnter(); } else SPX.admErr = true;
        if (SPX.act.rerender) SPX.act.rerender();
      };
      inp.addEventListener('keydown', e => { if (e.key === 'Enter') { e.preventDefault(); go(); } });
      if (spq('spAdmGo')) spq('spAdmGo').onclick = go;
      if (spq('spAdmBtn')) spq('spAdmBtn').onclick = () => { SPX.admAsk = !SPX.admAsk; SPX.admErr = false; inp.value = ''; if (SPX.act.rerender) SPX.act.rerender(); if (SPX.admAsk) setTimeout(() => inp.focus(), 60); };
      if (spq('spAdmExit')) spq('spAdmExit').onclick = () => { if (SPX.act.admExit) SPX.act.admExit(); };
      if (spq('spAdmQuit')) spq('spAdmQuit').onclick = () => { if (SPX.act.admExit) SPX.act.admExit(); };
      root.querySelectorAll('.sp-adm-row button').forEach(b => { b.onclick = () => { if (spAdminOn() && SPX.act.adm) SPX.act.adm(b.dataset.t); }; });
    }
  }
  if (typeof lbMount === 'function') lbMount();   // 3.41: the RATING tab
  spuiTab(SPX.tab, true);
}
function spTabScroll(tab) {   // 3.72: with ten tabs the strip scrolls sideways; the open tab is kept in the middle
  try { const b = document.querySelector('#spTabs button[data-tab="' + tab + '"]'), bar = b && b.parentNode; if (bar && bar.scrollWidth > bar.clientWidth) bar.scrollLeft = b.offsetLeft - (bar.clientWidth - b.offsetWidth) / 2; } catch (_) {}
}
function spuiTab(tab, quiet) {
  SPX.tab = tab; SPX.pconf = false; clearTimeout(SPX.ptm); spTabScroll(tab);
  document.querySelectorAll('#spPopup .sp-pane').forEach(p => p.classList.toggle('on', p.dataset.pane === tab));
  document.querySelectorAll('.sp-pop-ic').forEach(b => b.classList.toggle('on', b.dataset.tab === tab));
  document.querySelectorAll('#spTabs button').forEach(b => { const on = b.dataset.tab === tab; b.classList.toggle('on', on); b.setAttribute('aria-selected', String(on)); });
  const body = document.querySelector('#spPopup .sp-body'); if (body) body.scrollTop = 0;
  if (!quiet && SPX.act && SPX.act.rerender) SPX.act.rerender();
  if (!quiet && SPX.act && SPX.act.changed) SPX.act.changed();
}
function spDtSvg(j) {   // 3.8: the little picture of a desktop theme (a tiny screen in its colours)
  const p = SP_DT[j].pal;
  return '<svg viewBox="0 0 42 42"><rect x="3" y="5" width="36" height="32" rx="7" fill="' + p.bg + '" stroke="' + p.accent + '" stroke-width="1.6"/><rect x="8" y="10" width="14" height="5" rx="2.5" fill="' + p.accent + '"/><rect x="8" y="19" width="26" height="3" rx="1.5" fill="' + p.text + '" opacity=".75"/><circle cx="29" cy="29" r="4.5" fill="' + p.warm + '"/></svg>';
}
function spuiAch(P) {   // 3.79: the ACHIEVEMENTS tab
  spSet(spq('spAchTitle'), spx('achTitle')); spSet(spq('spAchNote'), spx('achNote'));
  spSet(spq('spAchSum'), spx('achSum', {a: spAchDone(P), b: SP_ACH_TOTAL}));
  if (SPX.achH) { spSet(SPX.achH.t, spx('achThemeHead')); spSet(SPX.achH.n, spx('achThemeNote')); }
  const sgM = spSg(P), sgOn = spSgSkinIdx(P);
  spSet(spq('spAchTitle'), spx(sgM ? 'sgAchTitle' : 'achTitle')); spSet(spq('spAchNote'), spx(sgM ? 'sgAchNote' : 'achNote')); spSet(spq('spAchSum'), spx('achSum', {a: sgM ? spSgAchDone(P) : spAchDone(P), b: sgM ? SP_SG_TOTAL : SP_ACH_TOTAL}));
  SP_ACH_ORDER.concat(SP_SG_ORDER).forEach(i => {
    const s = SP_SKINS[i], E = s.achEl; if (!E) return;
    E.row.style.display = !!s.sg === sgM ? '' : 'none';
    const done = spOwns(P, i), a = s.ach, v = spAchProg(P, s), pct = done ? 100 : a.k === 'max' || a.k === 'afk' ? 0 : Math.min(100, v / a.n * 100);
    const cur = s.sg ? sgOn === i : P.skin === i;
    E.row.classList.toggle('done', done); E.row.classList.toggle('on', cur);
    spSet(E.name, spx('an' + s.k)); spSet(E.goal, spAchText(P, s)); spSet(E.rew, spx('achReward', {s: spx(s.k)}));
    E.bar.style.width = pct.toFixed(1) + '%'; spSet(E.st, done ? (cur ? '\u2713' : spx('achGot')) : '');
  });
  if (typeof spuiChal === 'function') spuiChal(P);   // 3.97: the CHALLENGES block
  const dtOn = typeof ydDtActive === 'function' ? ydDtActive() : 0;   // 3.8: the desktop theme rows (ydDtActive lives on the wallpaper page; the spinner window has none)
  SP_DT.forEach((d, j) => {
    const E = d.achEl; if (!E) return;
    E.row.style.display = !!d.sg === sgM ? '' : 'none';
    const done = spDtOwn(P, j), a = d.ach, v = spAchProg(P, d), pct = done ? 100 : a.k === 'max' || a.k === 'afk' ? 0 : Math.min(100, v / a.n * 100);
    E.row.classList.toggle('done', done); E.row.classList.toggle('on', done && dtOn === j + 1);
    spSet(E.name, spx('an' + d.k)); spSet(E.goal, spAchText(P, d)); spSet(E.rew, spx('achRewardT', {s: spx(d.k)}));
    E.bar.style.width = pct.toFixed(1) + '%'; spSet(E.st, done ? (dtOn === j + 1 ? '\u2713' : spx('achGot')) : '');
  });
}
function spuiMini(P) {   // 3.68: the MINIS pane (rebuilt only when its content changes, so clicks never get lost); 3.69: + take off / replace / INVENTORY
  const body = spq('spMnBody'); if (!body) return;
  spSet(spq('spMnTitle'), spx('miniTitle')); spSet(spq('spMnNote'), spx('miniNote'));
  const list = spMiniParse(P.mn), inv = spInvParse(P.mi), eqFull = list.length >= SP_MINI_MAX, invFull = inv.length >= SP_INV_MAX, all = eqFull && invFull, pick = !!SPX.miniPick && !all;
  if (!eqFull || SPX.miniSel >= inv.length) SPX.miniSel = -1;   // "replace" mode only exists while all 4 places are taken
  if (SPX.miniDel >= inv.length) SPX.miniDel = -1;
  const sel = SPX.miniSel, del = SPX.miniDel;
  const inc = spIdleInc(P), spd = spMaxBase(P) / 360, fr = spMiniFrac(P);
  spSet(spq('spMnSum'), list.length ? spx('miniSum', {n: list.length, m: SP_MINI_MAX, c: spRateFmt(inc * fr), t: spRateFmt(spd * fr)}) : spx('miniEmpty'));
  const sig = [P.mn || 0, P.mi || 0, pick ? 1 : 0, sel, del, list.map(o => o.lv >= SP_MINI_CAP ? 'M' : spMiniUpPrice(o) <= P.coins ? '1' : '0').join(''),
    pick ? spMiniSkins().map(i => spMiniAddPrice(P, i) <= P.coins ? '1' : '0').join('') : (!all && spMiniSkins().some(i => spMiniAddPrice(P, i) <= P.coins) ? 'c' : 'n'),
    spRateFmt(inc * fr), spRateFmt(spd * fr), typeof spLangNow === 'function' ? spLangNow() : ''].join('|');
  if (body.dataset.sig === sig) return; body.dataset.sig = sig;
  const effOf = f => spx('miniEff', {p: Math.round(f * 100), c: spRateFmt(inc * f), t: spRateFmt(spd * f)});
  let h = '';
  if (sel >= 0) h += '<p class="sp-note sp-mn-hint">' + spx('miniPickRep') + '</p>';
  list.forEach((o, i) => {
    const s = SP_SKINS[o.sk], f = spMiniF(o), maxed = o.lv >= SP_MINI_CAP, pr = spMiniUpPrice(o), can = !maxed && pr <= P.coins;
    h += '<div class="sp-mn-row" style="--rc:' + SP_RAR_COL[s.r] + ';--d:' + spMiniDur(f) + 's"><span class="sp-mn-pv">' + spSkinSvg(o.sk, 'r' + i) + '</span><div class="sp-mn-i"><b>' + spx(s.k) + ' \u00b7 ' + spx('miniLv', {l: o.lv, m: SP_MINI_CAP}) + '</b><small>' + effOf(f) + '</small></div>' +
      '<div class="sp-mn-acts"><button type="button" class="sp-mn-up' + (can ? ' can' : '') + '" data-slot="' + i + '"' + (maxed ? ' disabled' : '') + '>' + (maxed ? spx('maxed') : spx('miniUp') + ' \u00b7 ' + spFmt(pr)) + '</button>' +
      (sel >= 0 ? '<button type="button" class="sp-mn-rep" data-slot="' + i + '">' + spx('miniBtnRep') + '</button>' : '<button type="button" class="sp-mn-off" data-slot="' + i + '"' + (invFull ? ' disabled' : '') + '>' + spx('miniBtnOff') + '</button>') + '</div></div>';
  });
  if (all) h += '<p class="sp-note">' + spx('miniMax') + '</p>';
  else {
    h += '<button type="button" id="spMnAdd" class="sp-mn-add' + (pick ? ' on' : '') + '">' + (pick ? spx('miniAddOff') : eqFull ? spx('miniBuyInv') + '  (' + inv.length + '/' + SP_INV_MAX + ')' : spx('miniAdd') + '  (' + list.length + '/' + SP_MINI_MAX + ')') + '</button>';
    if (pick) {
      h += '<p class="sp-note">' + spx('miniPick') + '</p><div class="sp-mn-pick">';
      spMiniSkins().forEach(i => {
        const s = SP_SKINS[i], c = spMiniAddPrice(P, i);
        h += '<button type="button" class="sp-mn-sk' + (c <= P.coins ? ' can' : '') + '" data-sk="' + i + '" style="--rc:' + SP_RAR_COL[s.r] + '"><span class="sp-mn-spv">' + spSkinSvg(i, 'p' + i) + '</span><b>' + spx(s.k) + '</b><small>' + spFmt(c) + '</small></button>';
      });
      h += '</div>';
    }
  }
  h += '<div class="sp-sub sp-mn-invh">' + spx('miniInv') + '  (' + inv.length + '/' + SP_INV_MAX + ')</div>';
  if (!inv.length) h += '<p class="sp-note">' + spx('miniInvEmpty') + '</p>';
  inv.forEach((o, i) => {
    const s = SP_SKINS[o.sk], f = spMiniF(o);
    h += '<div class="sp-mn-row sp-mn-idle' + (sel === i ? ' sel' : '') + '" style="--rc:' + SP_RAR_COL[s.r] + '"><span class="sp-mn-pv">' + spSkinSvg(o.sk, 'v' + i) + '</span><div class="sp-mn-i"><b>' + spx(s.k) + ' \u00b7 ' + spx('miniLv', {l: o.lv, m: SP_MINI_CAP}) + '</b><small>' + effOf(f) + '</small></div>' +
      '<div class="sp-mn-acts"><button type="button" class="sp-mn-on' + (sel === i ? ' sel' : '') + '" data-inv="' + i + '" data-m="' + (eqFull ? 'swap' : 'eq') + '">' + (sel === i ? spx('miniAddOff') : eqFull ? spx('miniBtnSwap') : spx('miniBtnOn')) + '</button>' +
      '<button type="button" class="sp-mn-drop' + (del === i ? ' sure' : '') + '" data-inv="' + i + '">' + (del === i ? spx('miniBtnSure') : '\u2715') + '</button></div></div>';
  });
  body.innerHTML = h;
}
const pres0 = P => spPres(P);
function spuiRender(P) {
  if (!SPX.mounted || !spq('spStCoins')) return;
  spMiniDraw(P);
  spSet(spq('spPopTitle'), spx('popTitle')); spq('spPopClose').setAttribute('aria-label', spx('close'));
  if (spq('spPopWin')) { spSet(spq('spPopWin'), spx('winShort')); spq('spPopWin').title = spx('winOpen'); }
  const sgM = spSg(P);   // 3.87: inside the singularity the coins are replaced by STARDUST
  spSet(spq('spStL1'), spx(sgM ? 'stDust' : 'stCoins')); spSet(spq('spStL2'), spx('stTurns'));
  spSet(spq('spStCoins'), sgM ? spFmt(P.sd || 0) : spFmt(P.coins)); spSet(spq('spStTurns'), spAbbr(spTurnsOf(P)));
  const R = spRates(performance.now());   // 3.37: coins and turns per second
  spSet(spq('spStL4'), spx(sgM ? 'stNextDust' : 'stRateC')); spSet(spq('spStL5'), spx('stRateT')); spSet(spq('spStRC'), spRateFmt(R.c)); spSet(spq('spStRT'), spRateFmt(R.n));
  { const mb = spq('spModeBar'), bb = spq('spModeBtn'); if (mb && bb) { mb.style.display = P.su ? '' : 'none'; spSet(bb, spx(sgM ? 'sgBack' : 'sgEnter')); bb.classList.toggle('back', sgM); bb.title = spx(sgM ? 'sgBackTip' : 'sgEnterTip'); } }
  // tabs (a dot = something can be bought there)
  const tabs = {up: ['tabUp', spCanBuy(P)], gad: ['tabGad', spCanGad(P)], skin: ['tabSkin', spCanSkin(P)], pres: ['tabPres', spCanPrestige(P)], par: ['tabPar', spCanPx(P)], hy: ['tabHy', spCanHy(P)], mini: ['tabMini', spCanMini(P)], ach: ['tabAch', false], sg: ['tabSg', spCanSd(P, 'sg')], pu: ['tabPu', spCanSd(P, 'pu')], hz: ['tabHz', spCanSd(P, 'hz') || (P.hzs || 0) >= 1], lb: ['tabLb', false], set: ['tabSet', false]};
  [['spIcLb', 'tabLb'], ['spIcSet', 'tabSet']].forEach(([i, k]) => { const e = spq(i); if (e) { e.title = spx(k); e.setAttribute('aria-label', spx(k)); } });
  document.querySelectorAll('#spTabs button').forEach(b => { const d = tabs[b.dataset.tab]; spSet(b.querySelector('span'), spx(d[0])); b.querySelector('i').classList.toggle('on', d[1]); if (b.dataset.tab === 'hy') b.style.display = spHyUnlocked(P) ? '' : 'none'; if (b.dataset.tab === 'par') b.style.display = spPxUnlocked(P) ? '' : 'none'; if (b.dataset.tab === 'mini') b.style.display = spMiniUnlocked(P) ? '' : 'none'; });   // 3.59: the HYPERCHARGE tab exists only when it is open
  { const okT = sgM ? ['sg', 'pu', 'hz', 'skin', 'ach', 'lb', 'set'] : ['up', 'gad', 'par', 'hy', 'mini', 'skin', 'pres', 'ach', 'lb', 'set'];   // 3.87: two separate worlds; nothing is hidden because it is maxed any more
    document.querySelectorAll('#spTabs button').forEach(b => { const t = b.dataset.tab; if (!okT.includes(t)) b.style.display = 'none'; else if (!['hy', 'par', 'mini'].includes(t)) b.style.display = ''; });
    if (!okT.includes(SPX.tab)) spuiTab(sgM ? 'sg' : 'up', true); }
  if ((SPX.tab === 'hy' && !spHyUnlocked(P)) || (SPX.tab === 'par' && !spPxUnlocked(P)) || (SPX.tab === 'mini' && !spMiniUnlocked(P))) { spuiTab('up', true); }
  // upgrades + gadgets
  document.querySelectorAll('.sp-buymode:not(.lb-cats):not(.sp-skin-flt):not(.sp-bulk) button').forEach(b => { const on = String(b.dataset.m) === String(SPX.mode); b.classList.toggle('on', on); b.setAttribute('aria-pressed', String(on)); spSet(b, b.dataset.m === 'max' ? spx('all') : '\u00d7' + b.dataset.m); });
  document.querySelectorAll('.sp-buyall').forEach(b => { const can = spCanAll(P, b.dataset.scope); b.disabled = !can; b.classList.toggle('can', can); spSet(b, spx('buyAll')); b.title = spx('buyAllTip'); });   // 3.62: UPGRADE ALL (grey when nothing can be bought)
  const PV = spSgP(P);   // 3.90: the singularity ladder is shown with the real numbers of the singularity
  spSet(spq('spResNote'), spx('resNote', {h: spDur(spResHold(PV)), p: String(+(spResMax(PV) * 100).toFixed(1)), r: spDur(spResRamp(PV))}));   // 3.62
  document.querySelectorAll('#spUps .sp-grp').forEach(h => spSet(h, spx(SP_GNAME[h.dataset.g])));
  spSet(spq('spGadNote'), spx('gadNote', {n: spGroup(spNeedOf(P, SP_UPS.find(x => x.id === 'auto')))}));
  SP_UPS.forEach(u => {
    const lvl = spLv(P, u), pl = spPlan(P, u, SPX.mode), E = u.el, can = pl.n > 0;
    spSet(E.name, spx(SP_NAME[u.id])); spSet(E.d, spx(SP_DESC[u.id], spDescArgs(u.id)));
    const ucap = spCapOf(P, u), capd = u.cap > 0 || u.id === 'coast', ucm = capd ? Math.max(ucap, lvl) : 0;   // 3.43: the real cap
    spSet(E.lv, capd ? spx('lvCap', {l: lvl, m: ucm}) : spx('lv', {l: spFmt(lvl)}));
    spSet(E.val, pl.locked ? spx('unlockAt', {n: spGroup(spNeedOf(P, u))}) : pl.maxed ? spUpVal(PV, u.id, lvl) : spUpVal(PV, u.id, lvl) + '  ' + spx('next') + '  ' + spUpVal(PV, u.id, lvl + 1));   // 3.38: the real numbers, prestige and skin included
    E.row.classList.toggle('locked', !!pl.locked);
    E.bar.style.display = ucm ? '' : 'none'; if (ucm) E.barI.style.width = Math.min(100, lvl / ucm * 100).toFixed(1) + '%';
    E.row.classList.toggle('can', can); E.row.classList.toggle('maxed', !!pl.maxed);
    E.btn.disabled = !can;
    if (pl.locked) { spSet(E.bl, spx('locked')); spSet(E.bp, spAbbr(spNeedOf(P, u)) + ' ' + spx('turnsShort')); }
    else if (pl.maxed) { spSet(E.bl, spx('maxed')); spSet(E.bp, '\u2713'); }
    else { spSet(E.bl, pl.n > 1 ? spx('buyN', {n: pl.n}) : spx('buy')); spSet(E.bp, (sgM ? '\u2736 ' : '') + spFmt(pl.cost)); }
  });
  spAdvRender(P); spThemeRender(P); spSetExtraRender(P);   // 3.74
  // skins
  spSet(spq('spSkinNote'), spx('skinNote'));
  document.querySelectorAll('#spSkinFlt button').forEach(b => { const on = (SPX.flt || 'all') === b.dataset.f; b.classList.toggle('on', on); b.setAttribute('aria-pressed', String(on)); spSet(b, spx('flt_' + b.dataset.f)); });
  SP_SKINS.forEach((s, i) => {
    const E = s.el, own = spOwns(P, i), on = s.sg ? spSgSkinIdx(P) === i : P.skin === i, can = !own && !s.ach && P.coins >= s.price;
    E.card.style.display = (!!s.sg !== sgM) || (!sgM && ((SPX.flt === 'eter' && !s.eter) || (SPX.flt === 'norm' && s.eter))) ? 'none' : '';
    E.card.classList.toggle('on', on); E.card.classList.toggle('own', own); E.card.classList.toggle('can', can); E.card.classList.toggle('lock', !own && !can);
    E.card.setAttribute('aria-pressed', String(on));
    spSet(E.name, spx(s.k));
    spSet(E.rar, spx(SP_RAR_KEYS[s.r]) + (s.eter ? ' \u00b7 \u221e' : '')); E.card.title = s.eter ? spx('eterTip') : '';
    spSet(E.small, own ? (on ? spx('skOn') : spx('skUse')) : '\u00a0');   // 3.38: the price is on the button
    const lines = spSkBn(i); if (!lines.length) lines.push(spx('bnNone'));
    E.bns.forEach((el, j) => { spSet(el, lines[j] || ''); el.style.display = lines[j] ? '' : 'none'; });
    spSet(E.btn, own ? (on ? '\u2713' : '\u25b6') : s.ach ? spAchText(P, s) : (can ? spx('skBuy') + ' ' : '') + spFmt(s.price));   // 3.38: always the PRICE (not what is left to save); 3.57: an achievement skin shows its goal
  });
  if (SPX.tab === 'sg' || SPX.tab === 'pu' || SPX.tab === 'hz') {   // 3.85 / 3.91 / 3.92
    const W = SPX.tab === 'sg' ? 'Sg' : SPX.tab === 'hz' ? 'Hz' : 'Pu'; if (SPX.tab === 'hz') spHzRender(P);
    spSet(spq('sp' + W + 'Title'), spx('tab' + W)); spSet(spq('sp' + W + 'Note'), spx('sdNote' + W)); spSet(spq('sp' + W + 'Bal'), spx('sdBal', {n: spFmt(P.sd || 0)}) + '   ' + spx('sgpLine', {n: spFmt(Math.floor(spSgpPts(P))), c: spFmt(spSgpCap(P)), m: String(+spSdCoin(P).toFixed(2))}));
    SP_SD.forEach(u => {
      if (u.win !== SPX.tab) return;
      const lvl = spSdLv(P, u.i), pl = spSdPlan(P, u, SPX.mode), E = u.el, can = pl.n > 0;
      spSet(E.name, spx('pn_' + u.id)); spSet(E.d, spx('pd_' + u.id)); spSet(E.lv, spx('lvCap', {l: lvl, m: u.cap}));
      spSet(E.val, pl.maxed ? spSdVal(u, lvl) : spSdVal(u, lvl) + '  ' + spx('next') + '  ' + spSdVal(u, lvl + 1));
      E.bar.style.display = ''; E.barI.style.width = Math.min(100, lvl / u.cap * 100).toFixed(1) + '%';
      E.row.classList.toggle('can', can); E.row.classList.toggle('maxed', !!pl.maxed); E.btn.disabled = !can;
      if (pl.maxed) { spSet(E.bl, spx('maxed')); spSet(E.bp, '\u2713'); } else { spSet(E.bl, pl.n > 1 ? spx('buyN', {n: pl.n}) : spx('buy')); spSet(E.bp, '\u2736 ' + spFmt(pl.cost)); }
    });
    document.querySelectorAll('.sp-sdrst').forEach(b => {   // 3.89: reset buttons
      const w = b.dataset.w, sure = SPX.sdrc === w, sp = spSdSpent(P) + spSgLadderSpent(P);
      b.classList.toggle('sure', sure); b.disabled = w === '1' ? !(sp || P.sd) : !sp;
      spSet(b.querySelector('.sp-pres-btn-l'), sure ? spx('sdRstSure') : spx(w === '1' ? 'sdRstAll' : 'sdRstLv'));
      spSet(b.querySelector('small'), w === '1' ? spx('sdRstAllS') : spx('sdRstLvS', {n: spFmt(sp)}));
    });
  }
  if (SPX.tab === 'ach') spuiAch(P);   // 3.79
  if (typeof spuiS2 === 'function') spuiS2(P);   // 3.97: STAGE II (bottom of the UPGRADES tab)
  // 3.65: PARADOXES
  SP_PX.forEach(u => {
    const lvl = spPxLv(P.px, u.i), pl = spPxPlan(P, u, SPX.mode), E = u.el, can = pl.n > 0;
    spSet(E.name, spx('pn_' + u.id)); spSet(E.d, spx('pd_' + u.id));
    spSet(E.lv, spx('lvCap', {l: lvl, m: u.cap}));
    spSet(E.val, pl.maxed ? spPxVal(P, u, lvl) : spPxVal(P, u, lvl) + '  ' + spx('next') + '  ' + spPxVal(P, u, lvl + 1));
    E.bar.style.display = ''; E.barI.style.width = Math.min(100, lvl / u.cap * 100).toFixed(1) + '%';
    E.row.classList.toggle('locked', !!pl.locked); E.row.classList.toggle('can', can); E.row.classList.toggle('maxed', !!pl.maxed);
    E.btn.disabled = !can;
    if (pl.maxed) { spSet(E.bl, spx('maxed')); spSet(E.bp, '\u2713'); }
    else { spSet(E.bl, pl.n > 1 ? spx('buyN', {n: pl.n}) : spx('buy')); spSet(E.bp, spFmt(pl.cost)); }
  });
  // 3.59: HYPERCHARGE
  {
    const open = spHyUnlocked(P);
    spSet(spq('spHyTitle'), spx('hyTitle')); spSet(spq('spHyNote'), spx('hyNote', {n: SP_HY_NEED, a: spFmt(Math.min.apply(null, SP_HY.map(u => spHyPrice(u, 0)))), t: spFmt(spHyTotal())}));
    SP_HY.forEach(u => {
      const lvl = spHyLv(P.hy, u.i), pl = spHyPlan(P, u, SPX.mode), E = u.el, can = pl.n > 0;
      spSet(E.name, spx('hn_' + u.id)); spSet(E.d, spx('hd_' + u.id, spDescArgs(u.id)));
      spSet(E.lv, spx('lvCap', {l: lvl, m: u.cap}));
      spSet(E.val, pl.maxed ? spHyVal(P, u, lvl) : spHyVal(P, u, lvl) + '  ' + spx('next') + '  ' + spHyVal(P, u, lvl + 1));
      E.bar.style.display = ''; E.barI.style.width = Math.min(100, lvl / u.cap * 100).toFixed(1) + '%';
      E.row.classList.toggle('locked', !!pl.locked); E.row.classList.toggle('can', can); E.row.classList.toggle('maxed', !!pl.maxed);
      E.btn.disabled = !can;
      if (pl.locked) { spSet(E.bl, spx('locked')); spSet(E.bp, SP_HY_NEED + ' ' + spx('presShort')); }
      else if (pl.maxed) { spSet(E.bl, spx('maxed')); spSet(E.bp, '\u2713'); }
      else { spSet(E.bl, pl.n > 1 ? spx('buyN', {n: pl.n}) : spx('buy')); spSet(E.bp, spFmt(pl.cost)); }
    });
    spSet(spq('spPrHy'), spx('unlTitle') + '  ' + [['tabPar', SP_PX_NEED], ['tabHy', SP_HY_NEED], ['tabMini', SP_MINI_NEED]].map(a => spx('unlItem', {n: a[1], t: spx(a[0])}) + (spPres(P) >= a[1] ? ' \u2713' : '')).join('   \u00b7   '));   // 3.68: 1 prestige = PARADOXES, 2 = HYPERCHARGE, 3 = MINIS
    spuiMini(P);
  }
  // prestige (3.36)
  {
    const pres = spPres(P), kk = spBulkK(P), need = spPresNeedK(P, kk), can = spPresMaxK(P) >= kk && need <= SP_TURN_CAP, capped = pres >= SP_PRES_CAP;   // 3.83: kk = the batch size
    spSet(spq('spPrLv'), pres ? spx('presLv', {n: pres}) : spx('presTitle')); spSet(spq('spPrNote'), spx('presNote'));
    spSet(spq('spPrPT'), spx('presProg')); spSet(spq('spPrPV'), spAbbr(Math.min(P.turns, need)) + ' / ' + spAbbr(need));
    spq('spPrBar').style.width = Math.min(100, P.turns / need * 100).toFixed(1) + '%'; spq('spPrBar').parentNode.classList.toggle('full', can);
    spSet(spq('spPrHead'), spx('presBonus')); spSet(spq('spPrC1'), spx('presNow')); spSet(spq('spPrC2'), spx('presNext'));
    SP_PRES_ROWS.forEach(r => {
      const a = r.v(pres), b = r.v(pres + kk);
      spSet(r.el.k, spx(r.k)); spSet(r.el.now, a); spSet(r.el.next, b);
      const same = a === b; r.el.next.style.visibility = r.el.arr.style.visibility = same ? 'hidden' : '';
    });
    spSet(spq('spPrWT'), spx('presWarnT')); spSet(spq('spPrW'), spx('presWarn'));
    const btn = spq('spPrBtn'), conf = SPX.pconf && can;
    btn.disabled = !can; btn.classList.toggle('can', can); btn.classList.toggle('sure', conf);
    spSet(spq('spPrBulkL'), spx('bulkLabel')); spSet(spq('spPrBulkN'), spx('bulkNote', {g: String(Math.round((SP_BULK_GROW - 1) * 100))}));
    spq('spPrBulk').querySelectorAll('button').forEach(b => { const o = b.dataset.k; spSet(b, o === 'max' ? spx('bulkMax') : '\u00d7' + o); b.classList.toggle('on', String(SPX.pbulk === undefined ? 1 : SPX.pbulk) === o); });
    spSet(spq('spPrBtnL'), capped ? spx('presMax') : conf ? spx('presSure') : kk > 1 ? spx('presBtnK', {k: kk}) : spx('presBtn'));
    spSet(spq('spPrBtnS'), capped ? '' : conf ? spx('presSureSub') : can ? spx('presReady') : spx('presNeed', {n: spAbbr(Math.max(0, need - P.turns))}));
  }
  {   // 3.52: the tree
    spSet(spq('spPtHead'), spx('ptTitle')); spSet(spq('spPtNote'), spx('ptNote')); spSet(spq('spPtSum'), '\u2605 ' + spx('ptSum', {f: spPoints(P), t: spPres(P)}));
    SP_TREE.forEach(n => {
      if (n.brEl) spSet(n.brEl, spx('br_' + n.br));
      const l = spTL(P, n.id), st = spTreeCan(P, n.id);
      spSet(n.el.name, spx('tn_' + n.id)); spSet(n.el.desc, spx('td_' + n.id, {v: String(Math.round(n.v * 100))}));
      spSet(n.el.lv, l + '/' + n.max); spSet(n.el.cost, st === 'max' ? spx('ptMaxL') : st === 'lock' ? '\u{1F512}' : '\u2605 ' + n.c[l]);
      n.el.btn.classList.toggle('on', l > 0); n.el.btn.classList.toggle('can', st === 'ok'); n.el.btn.classList.toggle('lock', st === 'lock'); n.el.btn.classList.toggle('max', st === 'max');
    });
    const rf = spq('spRefund'); rf.classList.toggle('on', !!SPX.refund); rf.setAttribute('aria-pressed', String(!!SPX.refund)); spSet(rf, (SPX.refund ? '\u2611 ' : '\u2610 ') + spx('presRefund'));
    const eb = spq('spEmptyBtn'), ec = !!SPX.econf; eb.classList.toggle('sure', ec); spSet(spq('spEmptyL'), ec ? spx('emptySure') : spx('emptyBtn')); spSet(spq('spEmptyS'), spx('emptySub'));
  }
  if (SPX.tab === 'lb' && typeof lbRender === 'function') lbRender(P);   // 3.41
  // settings (3.36: only the legs you have unlocked can be chosen; no free switching to a type you have not earned)
  spSet(spq('spTypeLabel'), spx('typeLabel')); spSet(spq('spTypeNote'), spx('typeNote')); spSet(spq('spResetBest'), spx('resetBest'));
  { const wb = spq('spWipeBtn'), wc = !!SPX.wconf; wb.classList.toggle('sure', wc); spSet(wb, spx(wc ? 'wipeSure' : 'wipeBtn')); spSet(spq('spWipeNote'), spx('wipeNote')); }
  spSet(spq('spMouseBtn'), spx(P.mouse ? 'mouseOn' : 'mouseOff')); spq('spMouseBtn').classList.toggle('on', !!P.mouse); spSet(spq('spMouseNote'), spx('mouseNote'));
  const tmax = spTypeMax(P);
  [...spq('spTypes').children].forEach((b, i) => { b.style.display = i <= tmax ? '' : 'none'; b.classList.toggle('on', i === P.type); b.setAttribute('aria-pressed', String(i === P.type)); spSet(b.lastChild, spx('legs', {n: SP_LEGS[i]})); });
  {   // 3.61: ADMIN TOOLS
    const on = spAdminOn(), ask = !!SPX.admAsk && !on;
    if (spq('spAdmBanner')) { spq('spAdmBanner').style.display = on ? '' : 'none'; spSet(spq('spAdmBannerT'), spx('admBanner')); spSet(spq('spAdmQuit'), spx('admExitShort')); }
    if (spq('spAdmBtn')) { spq('spAdmBtn').style.display = on ? 'none' : ''; spSet(spq('spAdmBtn'), spx('admBtn')); }
    if (spq('spAdmLogin')) { spq('spAdmLogin').style.display = ask ? '' : 'none'; if (spq('spAdmPass')) spq('spAdmPass').placeholder = spx('admPassPh'); spSet(spq('spAdmGo'), spx('admGo')); }
    spSet(spq('spAdmErr'), ask && SPX.admErr ? spx('admBad') : '');
    if (spq('spAdmBox')) { spq('spAdmBox').style.display = on ? '' : 'none'; spSet(spq('spAdmNote'), spx('admNote')); spSet(spq('spAdmExit'), spx('admExit')); }
    document.querySelectorAll('#spAdmBox .sp-adm-h').forEach(h => spSet(h, spx(h.dataset.k)));
    document.body.classList.toggle('sp-admin', on);
  }
  const pp = spq('spPopPres'); if (pp) { const sh = pres0(P) && !spSg(P); spSet(pp, sh ? '\u2605 ' + pres0(P) : ''); pp.style.display = sh ? '' : 'none'; }   // 3.87: no prestige badge inside the singularity
  if (SPX.main) { spSet(spq('spSizeName'), spx('sizeLabel')); }
}

/* ---------- 3.86: texts and sparks of the new singularity content ---------- */
Object.assign(SP_TX.EN, {"pn_sdTide": "Tidal wave", "pd_sdTide": "Comets and prestiges give more stardust.", "pn_sdRift": "Reality rift", "pd_sdRift": "A separate multiplier of all coins.", "pn_sdDrone": "Comet drone", "pd_sdDrone": "Collects a comet for you after a few seconds.", "pn_sdBot": "Stardust bot", "pd_sdBot": "Buys the cheapest upgrade of these two windows by itself.", "droneVal": "after {e} s", "botVal": "every {e} s", "botBought": "Bot bought: {n}", "achSdl": "{v}/{n} singularity levels", "achCm": "{v}/{n} comets caught", "achSde": "{v}/{n} stardust earned", "achSdm": "{v}/{n} upgrades at the top level", "skSgComet": "Comet", "anskSgComet": "Comet catcher", "skSgDust": "Stardust", "anskSgDust": "Dust collector", "skSgHorizon": "Event horizon", "anskSgHorizon": "Past the line", "skSgPulsar": "Pulsar", "anskSgPulsar": "Perfectionist", "skSgDark": "Dark matter", "anskSgDark": "Comet hunter", "skSgOmega": "Singularity Omega", "anskSgOmega": "Master of the singularity", "dtSgNebula": "Nebula", "andtSgNebula": "First dust", "dtSgGalaxy": "Spiral galaxy", "andtSgGalaxy": "First comets", "dtSgRings": "Ringed planet", "andtSgRings": "Warming up", "dtSgMeteor": "Meteor shower", "andtSgMeteor": "Sky watcher", "dtSgHole": "Black hole", "andtSgHole": "Gravity", "dtSgNova": "Supernova", "andtSgNova": "Dust storm", "dtSgPulsar": "Pulsar beams", "andtSgPulsar": "Three at the top", "dtSgMilky": "Milky Way", "andtSgMilky": "Almost everything"});
Object.assign(SP_TX.UA, {"pn_sdTide": "Припливна хвиля", "pd_sdTide": "Комети й престижі дають більше зоряного пилу.", "pn_sdRift": "Розлом реальності", "pd_sdRift": "Окремий множник усіх монет.", "pn_sdDrone": "Дрон-збирач", "pd_sdDrone": "Сам збирає комету через кілька секунд.", "pn_sdBot": "Зоряний бот", "pd_sdBot": "Сам купує найдешевшу прокачку цих двох вікон.", "droneVal": "через {e} с", "botVal": "раз на {e} с", "botBought": "Бот купив: {n}", "achSdl": "{v}/{n} рівнів сингулярності", "achCm": "Спіймано комет: {v}/{n}", "achSde": "Зібрано пилу: {v}/{n}", "achSdm": "Прокачок на максимумі: {v}/{n}", "skSgComet": "Комета", "anskSgComet": "Ловець комет", "skSgDust": "Зоряний пил", "anskSgDust": "Збирач пилу", "skSgHorizon": "Горизонт подій", "anskSgHorizon": "За межею", "skSgPulsar": "Пульсар", "anskSgPulsar": "Перфекціоніст", "skSgDark": "Темна матерія", "anskSgDark": "Мисливець за кометами", "skSgOmega": "Омега Сингулярності", "anskSgOmega": "Володар сингулярності", "dtSgNebula": "Туманність", "andtSgNebula": "Перший пил", "dtSgGalaxy": "Спіральна галактика", "andtSgGalaxy": "Перші комети", "dtSgRings": "Планета з кільцями", "andtSgRings": "Розігрів", "dtSgMeteor": "Метеорний дощ", "andtSgMeteor": "Небесний сторож", "dtSgHole": "Чорна діра", "andtSgHole": "Гравітація", "dtSgNova": "Наднова", "andtSgNova": "Пилова буря", "dtSgPulsar": "Промені пульсара", "andtSgPulsar": "Три на максимумі", "dtSgMilky": "Чумацький Шлях", "andtSgMilky": "Майже все"});
Object.assign(SP_SPK, {"skSgComet": ["spark", ["#ffffff", "#5ad7ff"]], "skSgDust": ["glitter", ["#fff6d8", "#e0b45a", "#ffffff"]], "skSgHorizon": ["ember", ["#ffd29a", "#ff6a1f"]], "skSgPulsar": ["arc", ["#ffffff", "#3dd6ff"]], "skSgDark": ["smoke", ["#7a3dff", "#3a1a80", "#1a0d33"]], "skSgOmega": ["star", ["#ffffff", "#ff8cf0", "#7df3ff"]]});

/* ---------- 3.87: SINGULARITY IS A SEPARATE MODE (ENTER / BACK button, stardust instead of coins, no skins / minis / prestige inside) ---------- */
Object.assign(SP_TX.EN, {
  sgEnter: '\u2605 ENTER THE SINGULARITY', sgBack: '\u2190 BACK TO THE NORMAL GAME', sgEnterTip: 'Switch to the singularity: stardust instead of coins, no skins, minis or prestige there.', sgBackTip: 'Leave the singularity: coins, upgrades, skins, minis and prestige come back.',
  stDust: 'Stardust', stNextDust: 'Turns to dust', sgToastIn: 'You are in the singularity: stardust is the only currency here.', sgToastOut: 'Back in the normal game.', rates_sg: '{d} stardust \u00b7 {t} turns/s',
  sdNoteSg: 'The singularity is a SEPARATE GAME: no upgrade, gadget, prestige, tree, hypercharge, mini or skin bonus of the normal game works here. The spinner starts from the plain base and grows only from stardust upgrades and the cosmic skins you earn here.',
  sdNotePu: 'The second window of the end game. Stardust is slow on purpose: every level is a real step.',
  sdOpen: 'EVERYTHING IS UPGRADED! The SINGULARITY is open: press the button at the top of the panel to enter it (and to come back).'
});
Object.assign(SP_TX.UA, {
  sgEnter: '\u2605 \u0423\u0412\u0406\u0419\u0422\u0418 \u0412 \u0421\u0418\u041d\u0413\u0423\u041b\u042f\u0420\u041d\u0406\u0421\u0422\u042c', sgBack: '\u2190 \u041d\u0410\u0417\u0410\u0414 \u0412 \u0417\u0412\u0418\u0427\u0410\u0419\u041d\u0423 \u0413\u0420\u0423', sgEnterTip: '\u041f\u0435\u0440\u0435\u0439\u0442\u0438 \u0432 \u0441\u0438\u043d\u0433\u0443\u043b\u044f\u0440\u043d\u0456\u0441\u0442\u044c: \u0437\u0430\u043c\u0456\u0441\u0442\u044c \u043c\u043e\u043d\u0435\u0442 \u043f\u0438\u043b, \u0431\u0435\u0437 \u0441\u043a\u0456\u043d\u0456\u0432, \u043c\u0456\u043d\u0456\u043a\u0456\u0432 \u0456 \u043f\u0440\u0435\u0441\u0442\u0438\u0436\u0443.', sgBackTip: '\u0412\u0438\u0439\u0442\u0438 \u0437 \u0441\u0438\u043d\u0433\u0443\u043b\u044f\u0440\u043d\u043e\u0441\u0442\u0456: \u043c\u043e\u043d\u0435\u0442\u0438, \u043f\u0440\u043e\u043a\u0430\u0447\u043a\u0438, \u0441\u043a\u0456\u043d\u0438, \u043c\u0456\u043d\u0456\u043a\u0438 \u0456 \u043f\u0440\u0435\u0441\u0442\u0438\u0436 \u043f\u043e\u0432\u0435\u0440\u043d\u0443\u0442\u044c\u0441\u044f.',
  stDust: '\u0417\u043e\u0440\u044f\u043d\u0438\u0439 \u043f\u0438\u043b', stNextDust: '\u041e\u0431\u0435\u0440\u0442\u0456\u0432 \u0434\u043e \u043f\u0438\u043b\u0443', sgToastIn: '\u0422\u0438 \u0432 \u0441\u0438\u043d\u0433\u0443\u043b\u044f\u0440\u043d\u043e\u0441\u0442\u0456: \u0442\u0443\u0442 \u043b\u0438\u0448\u0435 \u043f\u0438\u043b, \u0431\u0435\u0437 \u043c\u043e\u043d\u0435\u0442.', sgToastOut: '\u041f\u043e\u0432\u0435\u0440\u043d\u0443\u0432\u0441\u044f \u0432 \u0437\u0432\u0438\u0447\u0430\u0439\u043d\u0443 \u0433\u0440\u0443.', rates_sg: '{d} \u043f\u0438\u043b\u0443 \u00b7 {t} \u043e\u0431\u0435\u0440\u0442\u0456\u0432/\u0441',
  sdNoteSg: '\u0421\u0438\u043d\u0433\u0443\u043b\u044f\u0440\u043d\u0456\u0441\u0442\u044c \u0446\u0435 \u041e\u041a\u0420\u0415\u041c\u0410 \u0413\u0420\u0410: \u0436\u043e\u0434\u043d\u0456 \u043f\u0440\u043e\u043a\u0430\u0447\u043a\u0438, \u0433\u0430\u0434\u0436\u0435\u0442\u0438, \u043f\u0440\u0435\u0441\u0442\u0438\u0436\u0456, \u0434\u0435\u0440\u0435\u0432\u043e, \u0433\u0456\u043f\u0435\u0440\u0437\u0430\u0440\u044f\u0434, \u043c\u0456\u043d\u0456 \u0447\u0438 \u0441\u043a\u0456\u043d\u0438 \u0437\u0432\u0438\u0447\u0430\u0439\u043d\u043e\u0457 \u0433\u0440\u0438 \u0442\u0443\u0442 \u043d\u0435 \u0434\u0456\u044e\u0442\u044c. \u0421\u043f\u0456\u043d\u0435\u0440 \u0441\u0442\u0430\u0440\u0442\u0443\u0454 \u0437 \u0447\u0438\u0441\u0442\u043e\u0457 \u0431\u0430\u0437\u0438 \u0439 \u0440\u043e\u0441\u0442\u0435 \u043b\u0438\u0448\u0435 \u0432\u0456\u0434 \u043f\u0440\u043e\u043a\u0430\u0447\u043e\u043a \u0437\u043e\u0440\u044f\u043d\u043e\u0433\u043e \u043f\u0438\u043b\u0443 \u0442\u0430 \u043a\u043e\u0441\u043c\u0456\u0447\u043d\u0438\u0445 \u0441\u043a\u0456\u043d\u0456\u0432, \u044f\u043a\u0456 \u0442\u0438 \u0437\u0430\u0440\u043e\u0431\u0438\u0448 \u0442\u0443\u0442.',
  sdNotePu: '\u0414\u0440\u0443\u0433\u0435 \u0432\u0456\u043a\u043d\u043e \u043a\u0456\u043d\u0446\u044f \u0433\u0440\u0438. \u041f\u0438\u043b \u0442\u0443\u0442 \u0431\u0440\u0430\u043a\u0443\u0454 \u043d\u0430\u0432\u043c\u0438\u0441\u043d\u043e: \u043a\u043e\u0436\u043d\u0438\u0439 \u0440\u0456\u0432\u0435\u043d\u044c \u2014 \u0441\u043f\u0440\u0430\u0432\u0436\u043d\u0456\u0439 \u043a\u0440\u043e\u043a.',
  sdOpen: '\u0423\u0421\u0415 \u041f\u0420\u041e\u041a\u0410\u0427\u0410\u041d\u041e! \u0421\u0418\u041d\u0413\u0423\u041b\u042f\u0420\u041d\u0406\u0421\u0422\u042c \u0432\u0456\u0434\u043a\u0440\u0438\u0442\u0430: \u043d\u0430\u0442\u0438\u0441\u043d\u0438 \u043a\u043d\u043e\u043f\u043a\u0443 \u0437\u0432\u0435\u0440\u0445\u0443 \u043f\u0430\u043d\u0435\u043b\u0456, \u0449\u043e\u0431 \u0443\u0432\u0456\u0439\u0442\u0438 (\u0456 \u043f\u043e\u0432\u0435\u0440\u043d\u0443\u0442\u0438\u0441\u044f).'
});

/* ---------- 3.89: stardust rework: reset buttons ---------- */
Object.assign(SP_TX.EN, {
  sdRstLv: 'RESET UPGRADES', sdRstLvS: 'All levels go to 0, the {n} dust you spent comes back.', sdRstAll: 'RESET UPGRADES AND DUST', sdRstAllS: 'All levels AND all the dust go to 0. Nothing comes back.', sdRstSure: 'PRESS AGAIN TO CONFIRM',
  sdRstDoneLv: 'Upgrades reset: {n} stardust returned.', sdRstDoneAll: 'Everything reset: levels and stardust are 0.'
});
Object.assign(SP_TX.UA, {
  sdRstLv: '\u0421\u041a\u0418\u041d\u0423\u0422\u0418 \u041f\u0420\u041e\u041a\u0410\u0427\u041a\u0418', sdRstLvS: '\u0423\u0441\u0456 \u0440\u0456\u0432\u043d\u0456 \u043d\u0430 0, \u0432\u0438\u0442\u0440\u0430\u0447\u0435\u043d\u0438\u0439 \u043f\u0438\u043b ({n}) \u043f\u043e\u0432\u0435\u0440\u0442\u0430\u0454\u0442\u044c\u0441\u044f.', sdRstAll: '\u0421\u041a\u0418\u041d\u0423\u0422\u0418 \u041f\u0420\u041e\u041a\u0410\u0427\u041a\u0418 \u0406 \u041f\u0418\u041b', sdRstAllS: '\u0423\u0441\u0456 \u0440\u0456\u0432\u043d\u0456 \u0406 \u0432\u0435\u0441\u044c \u043f\u0438\u043b \u043d\u0430 0. \u041d\u0456\u0447\u043e\u0433\u043e \u043d\u0435 \u043f\u043e\u0432\u0435\u0440\u0442\u0430\u0454\u0442\u044c\u0441\u044f.', sdRstSure: '\u041d\u0410\u0422\u0418\u0421\u041d\u0418 \u0429\u0415 \u0420\u0410\u0417 \u0414\u041b\u042f \u041f\u0406\u0414\u0422\u0412\u0415\u0420\u0414\u0416\u0415\u041d\u041d\u042f',
  sdRstDoneLv: '\u041f\u0440\u043e\u043a\u0430\u0447\u043a\u0438 \u0441\u043a\u0438\u043d\u0443\u0442\u043e: \u043f\u043e\u0432\u0435\u0440\u043d\u0443\u0442\u043e {n} \u043f\u0438\u043b\u0443.', sdRstDoneAll: '\u0423\u0441\u0435 \u0441\u043a\u0438\u043d\u0443\u0442\u043e: \u0440\u0456\u0432\u043d\u0456 \u0439 \u0437\u043e\u0440\u044f\u043d\u0438\u0439 \u043f\u0438\u043b \u043d\u0430 0.'
});

Object.assign(SP_ICONS, {   // 3.90: icons of the new singularity upgrades
});
Object.assign(SP_TX.EN, {   /* 3.90 */
  novaVal: 'every {e} s: {s} s of income',
  perLvl: 'per level',
  stNextDust: 'Stardust / s',
  rates_sg: '{d} stardust/s \u00b7 {t} turns/s',
  sdNoteSg: 'The singularity is a SEPARATE GAME that goes like the normal one, but with STARDUST that is earned and spent 100 times smaller. The UPGRADES and GADGETS tabs here have their own levels, and the stardust upgrades below work only here.',
  sdNotePu: 'The second window of stardust upgrades: automation and events (supernova, comets, bot). They work only inside the singularity.',
  sdOpen: 'EVERYTHING IS UPGRADED! The SINGULARITY is open: press the button at the top of the panel to enter it (and to come back).'
});
Object.assign(SP_TX.UA, {   /* 3.90 */
  novaVal: '\u0440\u0430\u0437 \u043d\u0430 {e} \u0441: {s} \u0441 \u0434\u043e\u0445\u043e\u0434\u0443',
  perLvl: '\u0437\u0430 \u0440\u0456\u0432\u0435\u043d\u044c',
  stNextDust: '\u041f\u0438\u043b\u0443 / \u0441',
  rates_sg: '{d} \u043f\u0438\u043b\u0443/\u0441 \u00b7 {t} \u043e\u0431\u0435\u0440\u0442\u0456\u0432/\u0441',
  sdNoteSg: '\u0421\u0438\u043d\u0433\u0443\u043b\u044f\u0440\u043d\u0456\u0441\u0442\u044c \u0446\u0435 \u041e\u041a\u0420\u0415\u041c\u0410 \u0413\u0420\u0410, \u044f\u043a\u0430 \u0439\u0434\u0435 \u0442\u0430\u043a \u0441\u0430\u043c\u043e, \u044f\u043a \u0437\u0432\u0438\u0447\u0430\u0439\u043d\u0430, \u0430\u043b\u0435 \u043d\u0430 \u0417\u041e\u0420\u042f\u041d\u041e\u041c\u0423 \u041f\u0418\u041b\u0423, \u044f\u043a\u0438\u0439 \u0437\u0430\u0440\u043e\u0431\u043b\u044f\u0454\u0442\u044c\u0441\u044f \u0439 \u0432\u0438\u0442\u0440\u0430\u0447\u0430\u0454\u0442\u044c\u0441\u044f \u0443 100 \u0440\u0430\u0437\u0456\u0432 \u043c\u0435\u043d\u0448\u0435. \u0412\u043a\u043b\u0430\u0434\u043a\u0438 \u041f\u0420\u041e\u041a\u0410\u0427\u041a\u0418 \u0442\u0430 \u0413\u0410\u0414\u0416\u0415\u0422\u0418 \u0442\u0443\u0442 \u043c\u0430\u044e\u0442\u044c \u0441\u0432\u043e\u0457 \u0440\u0456\u0432\u043d\u0456, \u0430 \u0437\u043e\u0440\u044f\u043d\u0456 \u043f\u0440\u043e\u043a\u0430\u0447\u043a\u0438 \u043d\u0438\u0436\u0447\u0435 \u0434\u0456\u044e\u0442\u044c \u043b\u0438\u0448\u0435 \u0442\u0443\u0442.',
  sdNotePu: '\u0414\u0440\u0443\u0433\u0435 \u0432\u0456\u043a\u043d\u043e \u0437\u043e\u0440\u044f\u043d\u0438\u0445 \u043f\u0440\u043e\u043a\u0430\u0447\u043e\u043a: \u0430\u0432\u0442\u043e\u043c\u0430\u0442\u0438\u0437\u0430\u0446\u0456\u044f \u0442\u0430 \u043f\u043e\u0434\u0456\u0457 (\u043d\u0430\u0434\u043d\u043e\u0432\u0430, \u043a\u043e\u043c\u0435\u0442\u0438, \u0431\u043e\u0442). \u0412\u043e\u043d\u0438 \u0434\u0456\u044e\u0442\u044c \u043b\u0438\u0448\u0435 \u0432\u0441\u0435\u0440\u0435\u0434\u0438\u043d\u0456 \u0441\u0438\u043d\u0433\u0443\u043b\u044f\u0440\u043d\u043e\u0441\u0442\u0456.',
  sdOpen: '\u0423\u0421\u0415 \u041f\u0420\u041e\u041a\u0410\u0427\u0410\u041d\u041e! \u0421\u0418\u041d\u0413\u0423\u041b\u042f\u0420\u041d\u0406\u0421\u0422\u042c \u0432\u0456\u0434\u043a\u0440\u0438\u0442\u0430: \u043d\u0430\u0442\u0438\u0441\u043d\u0438 \u043a\u043d\u043e\u043f\u043a\u0443 \u0437\u0432\u0435\u0440\u0445\u0443 \u043f\u0430\u043d\u0435\u043b\u0456, \u0449\u043e\u0431 \u0443\u0432\u0456\u0439\u0442\u0438 (\u0456 \u043f\u043e\u0432\u0435\u0440\u043d\u0443\u0442\u0438\u0441\u044f).'
});
Object.assign(SP_TX.EN, {"tabSg": "GRAVITY", "tabPu": "HORIZON", "sdNoteSg": "Singular points are a new resource of the singularity. Here you learn to MAKE them. On their own they give a small coin bonus; the HORIZON window makes them much stronger.", "sdNotePu": "Nothing here makes points: these upgrades only make the points you already have stronger. No points - no effect.", "sgpLine": "Singular points: {n} / {c}  \u00b7  dust \u00d7{m}", "pn_sgWell": "Gravity well", "pd_sgWell": "The well makes singular points by itself, every second.", "pn_sgCatch": "Capture", "pd_sgCatch": "A part of your income also turns into singular points.", "pn_sgStore": "Storage", "pd_sgStore": "The most points you can hold (100 at the start).", "pn_sgComet": "Comet trails", "pd_sgComet": "A caught comet also gives singular points.", "pn_sgLens": "Lens", "pd_sgLens": "Makes the coin bonus of the points stronger.", "pn_sgHawk": "Hawking glow", "pd_sgHawk": "Turns points into stardust (a quarter comes out). The points are spent.", "pn_sgDop": "Doppler shift", "pd_sgDop": "The more points, the higher the top speed (at most +150%).", "pn_sgEcho": "Comet echo", "pd_sgEcho": "The more points, the more stardust from comets (at most x10)."});
Object.assign(SP_TX.UA, {"tabSg": "\u0413\u0420\u0410\u0412\u0406\u0422\u0410\u0426\u0406\u042f", "tabPu": "\u0413\u041e\u0420\u0418\u0417\u041e\u041d\u0422", "sdNoteSg": "\u0421\u0438\u043d\u0433\u0443\u043b\u044f\u0440\u043d\u0456 \u0442\u043e\u0447\u043a\u0438 \u2014 \u043d\u043e\u0432\u0438\u0439 \u0440\u0435\u0441\u0443\u0440\u0441 \u0441\u0438\u043d\u0433\u0443\u043b\u044f\u0440\u043d\u043e\u0441\u0442\u0456. \u0422\u0443\u0442 \u0442\u0438 \u0432\u0447\u0438\u0448\u0441\u044f \u0457\u0445 \u0412\u0418\u0420\u041e\u0411\u041b\u042f\u0422\u0418. \u0421\u0430\u043c\u0456 \u043f\u043e \u0441\u043e\u0431\u0456 \u0432\u043e\u043d\u0438 \u0434\u0430\u044e\u0442\u044c \u043c\u0430\u043b\u0438\u0439 \u0431\u043e\u043d\u0443\u0441 \u0434\u043e \u043c\u043e\u043d\u0435\u0442, \u0432\u0456\u043a\u043d\u043e \u0413\u041e\u0420\u0418\u0417\u041e\u041d\u0422 \u0440\u043e\u0431\u0438\u0442\u044c \u0457\u0445 \u043d\u0430\u0431\u0430\u0433\u0430\u0442\u043e \u0441\u0438\u043b\u044c\u043d\u0456\u0448\u0438\u043c\u0438.", "sdNotePu": "\u0422\u0443\u0442 \u043d\u0456\u0447\u043e\u0433\u043e \u043d\u0435 \u0432\u0438\u0440\u043e\u0431\u043b\u044f\u0454 \u0442\u043e\u0447\u043a\u0438: \u0446\u0456 \u043f\u0440\u043e\u043a\u0430\u0447\u043a\u0438 \u043b\u0438\u0448\u0435 \u043f\u0456\u0434\u0441\u0438\u043b\u044e\u044e\u0442\u044c \u0442\u0456 \u0442\u043e\u0447\u043a\u0438, \u0449\u043e \u0443 \u0442\u0435\u0431\u0435 \u0432\u0436\u0435 \u0454. \u041d\u0435\u043c\u0430\u0454 \u0442\u043e\u0447\u043e\u043a \u2014 \u043d\u0435\u043c\u0430\u0454 \u0435\u0444\u0435\u043a\u0442\u0443.", "sgpLine": "\u0421\u0438\u043d\u0433\u0443\u043b\u044f\u0440\u043d\u0456 \u0442\u043e\u0447\u043a\u0438: {n} / {c}  \u00b7  \u043f\u0438\u043b \u00d7{m}", "pn_sgWell": "\u0413\u0440\u0430\u0432\u0456\u0442\u0430\u0446\u0456\u0439\u043d\u0430 \u0441\u0432\u0435\u0440\u0434\u043b\u043e\u0432\u0438\u043d\u0430", "pd_sgWell": "\u0421\u0432\u0435\u0440\u0434\u043b\u043e\u0432\u0438\u043d\u0430 \u0441\u0430\u043c\u0430 \u0440\u043e\u0431\u0438\u0442\u044c \u0441\u0438\u043d\u0433\u0443\u043b\u044f\u0440\u043d\u0456 \u0442\u043e\u0447\u043a\u0438 \u043a\u043e\u0436\u043d\u0443 \u0441\u0435\u043a\u0443\u043d\u0434\u0443.", "pn_sgCatch": "\u0417\u0430\u0445\u043e\u043f\u043b\u0435\u043d\u043d\u044f", "pd_sgCatch": "\u0427\u0430\u0441\u0442\u0438\u043d\u0430 \u0434\u043e\u0445\u043e\u0434\u0443 \u0442\u0430\u043a\u043e\u0436 \u043f\u0435\u0440\u0435\u0442\u0432\u043e\u0440\u044e\u0454\u0442\u044c\u0441\u044f \u043d\u0430 \u0441\u0438\u043d\u0433\u0443\u043b\u044f\u0440\u043d\u0456 \u0442\u043e\u0447\u043a\u0438.", "pn_sgStore": "\u0421\u0445\u043e\u0432\u0438\u0449\u0435", "pd_sgStore": "\u0421\u043a\u0456\u043b\u044c\u043a\u0438 \u0442\u043e\u0447\u043e\u043a \u043c\u043e\u0436\u043d\u0430 \u0442\u0440\u0438\u043c\u0430\u0442\u0438 (\u043d\u0430 \u043f\u043e\u0447\u0430\u0442\u043a\u0443 100).", "pn_sgComet": "\u0421\u043b\u0456\u0434\u0438 \u043a\u043e\u043c\u0435\u0442", "pd_sgComet": "\u041f\u0456\u0439\u043c\u0430\u043d\u0430 \u043a\u043e\u043c\u0435\u0442\u0430 \u0434\u0430\u0454 \u0449\u0435 \u0439 \u0441\u0438\u043d\u0433\u0443\u043b\u044f\u0440\u043d\u0456 \u0442\u043e\u0447\u043a\u0438.", "pn_sgLens": "\u041b\u0456\u043d\u0437\u0430", "pd_sgLens": "\u0420\u043e\u0431\u0438\u0442\u044c \u0431\u043e\u043d\u0443\u0441 \u0442\u043e\u0447\u043e\u043a \u0434\u043e \u043c\u043e\u043d\u0435\u0442 \u0441\u0438\u043b\u044c\u043d\u0456\u0448\u0438\u043c.", "pn_sgHawk": "\u0421\u044f\u0439\u0432\u043e \u0425\u043e\u043a\u0456\u043d\u0433\u0430", "pd_sgHawk": "\u041f\u0435\u0440\u0435\u0442\u0432\u043e\u0440\u044e\u0454 \u0442\u043e\u0447\u043a\u0438 \u043d\u0430 \u0437\u043e\u0440\u044f\u043d\u0438\u0439 \u043f\u0438\u043b (\u0432\u0438\u0445\u043e\u0434\u0438\u0442\u044c \u0447\u0432\u0435\u0440\u0442\u044c). \u0422\u043e\u0447\u043a\u0438 \u0432\u0438\u0442\u0440\u0430\u0447\u0430\u044e\u0442\u044c\u0441\u044f.", "pn_sgDop": "\u0414\u043e\u043f\u043b\u0435\u0440\u0456\u0432 \u0437\u0441\u0443\u0432", "pd_sgDop": "\u0427\u0438\u043c \u0431\u0456\u043b\u044c\u0448\u0435 \u0442\u043e\u0447\u043e\u043a, \u0442\u0438\u043c \u0432\u0438\u0449\u0430 \u043c\u0430\u043a\u0441. \u0448\u0432\u0438\u0434\u043a\u0456\u0441\u0442\u044c (\u043d\u0435 \u0431\u0456\u043b\u044c\u0448\u0435 +150%).", "pn_sgEcho": "\u0415\u0445\u043e \u043a\u043e\u043c\u0435\u0442", "pd_sgEcho": "\u0427\u0438\u043c \u0431\u0456\u043b\u044c\u0448\u0435 \u0442\u043e\u0447\u043e\u043a, \u0442\u0438\u043c \u0431\u0456\u043b\u044c\u0448\u0435 \u0437\u043e\u0440\u044f\u043d\u043e\u0433\u043e \u043f\u0438\u043b\u0443 \u0437 \u043a\u043e\u043c\u0435\u0442 (\u043d\u0435 \u0431\u0456\u043b\u044c\u0448\u0435 \u00d710)."});   // 3.91
Object.assign(SP_TX.EN, {"tabHz": "AUTOMATION", "sdNoteHz": "The EVENT HORIZON works while you are away. Charge it with stardust: it fills a stash with a part of the dust that spinning at full speed would give. The stash has a limit, the charge slowly leaks, and the dust has to be collected by hand. Spinning yourself always pays more.", "minShort": "min", "hzInfo1": "Charge: {e} / {m} min  \u00b7  Stash: {s} / {c} dust", "hzInfo2": "Output: {r} dust/s (efficiency {p}%)  \u00b7  Charging costs {k} dust per minute of work", "hzCh": "CHARGE", "hzChS": "Spends stardust and fills the charge", "hzCo": "COLLECT", "hzCoS": "Take the stash: {n} dust", "hzCharged": "Charged +{n} s for {c} dust.", "hzGot": "Collected {n} dust from the horizon.", "hzFull": "The charge is full.", "pn_hzEff": "Efficiency", "pd_hzEff": "How much of the full-speed dust the horizon makes (20% at the start).", "pn_hzCap": "Accumulator", "pd_hzCap": "How long the stash fills before it is full (15 min at the start).", "pn_hzLeak": "Insulation", "pd_hzLeak": "The charge leaks slower."});
Object.assign(SP_TX.UA, {"tabHz": "\u0410\u0412\u0422\u041e\u041c\u0410\u0422\u0418\u041a\u0410", "sdNoteHz": "\u0413\u041e\u0420\u0418\u0417\u041e\u041d\u0422 \u041f\u041e\u0414\u0406\u0407 \u043f\u0440\u0430\u0446\u044e\u0454, \u043f\u043e\u043a\u0438 \u0442\u0435\u0431\u0435 \u043d\u0435\u043c\u0430\u0454. \u0417\u0430\u0440\u044f\u0434\u0438 \u0439\u043e\u0433\u043e \u0437\u043e\u0440\u044f\u043d\u0438\u043c \u043f\u0438\u043b\u043e\u043c: \u0432\u0456\u043d \u043d\u0430\u043a\u043e\u043f\u0438\u0447\u0443\u0454 \u0447\u0430\u0441\u0442\u0438\u043d\u0443 \u043f\u0438\u043b\u0443, \u044f\u043a\u0443 \u0434\u0430\u0432\u0430\u0432 \u0431\u0438 \u0434\u043e\u0445\u0456\u0434 \u043d\u0430 \u043f\u043e\u0432\u043d\u0456\u0439 \u0448\u0432\u0438\u0434\u043a\u043e\u0441\u0442\u0456. \u0423 \u0441\u0445\u043e\u0432\u0438\u0449\u0430 \u0454 \u043b\u0456\u043c\u0456\u0442, \u0437\u0430\u0440\u044f\u0434 \u043f\u043e\u0432\u0456\u043b\u044c\u043d\u043e \u0432\u0438\u0442\u0456\u043a\u0430\u0454, \u0430 \u043f\u0438\u043b \u0442\u0440\u0435\u0431\u0430 \u0437\u0430\u0431\u0438\u0440\u0430\u0442\u0438 \u0440\u0443\u043a\u0430\u043c\u0438. \u0421\u0430\u043c\u0430 \u043a\u0440\u0443\u0442\u0438\u0442\u0438 \u0437\u0430\u0432\u0436\u0434\u0438 \u0432\u0438\u0433\u0456\u0434\u043d\u0456\u0448\u0435.", "minShort": "\u0445\u0432", "hzInfo1": "\u0417\u0430\u0440\u044f\u0434: {e} / {m} \u0445\u0432  \u00b7  \u0421\u0445\u043e\u0432\u0438\u0449\u0435: {s} / {c} \u043f\u0438\u043b\u0443", "hzInfo2": "\u0412\u0438\u0445\u0456\u0434: {r} \u043f\u0438\u043b\u0443/\u0441 (\u041a\u041a\u0414 {p}%)  \u00b7  \u0417\u0430\u0440\u044f\u0434\u043a\u0430 \u043a\u043e\u0448\u0442\u0443\u0454 {k} \u043f\u0438\u043b\u0443 \u043d\u0430 \u0445\u0432\u0438\u043b\u0438\u043d\u0443 \u0440\u043e\u0431\u043e\u0442\u0438", "hzCh": "\u0417\u0410\u0420\u042f\u0414\u0418\u0422\u0418", "hzChS": "\u0412\u0438\u0442\u0440\u0430\u0447\u0430\u0454 \u0437\u043e\u0440\u044f\u043d\u0438\u0439 \u043f\u0438\u043b \u0456 \u0437\u0430\u043f\u043e\u0432\u043d\u044e\u0454 \u0437\u0430\u0440\u044f\u0434", "hzCo": "\u0417\u0410\u0411\u0420\u0410\u0422\u0418", "hzCoS": "\u0412\u0437\u044f\u0442\u0438 \u0441\u0445\u043e\u0432\u0438\u0449\u0435: {n} \u043f\u0438\u043b\u0443", "hzCharged": "\u0417\u0430\u0440\u044f\u0434\u0436\u0435\u043d\u043e +{n} \u0441 \u0437\u0430 {c} \u043f\u0438\u043b\u0443.", "hzGot": "\u0417\u0456\u0431\u0440\u0430\u043d\u043e {n} \u043f\u0438\u043b\u0443 \u0437 \u0433\u043e\u0440\u0438\u0437\u043e\u043d\u0442\u0443.", "hzFull": "\u0417\u0430\u0440\u044f\u0434 \u043f\u043e\u0432\u043d\u0438\u0439.", "pn_hzEff": "\u041a\u041a\u0414", "pd_hzEff": "\u042f\u043a\u0443 \u0447\u0430\u0441\u0442\u0438\u043d\u0443 \u043f\u0438\u043b\u0443 \u043f\u043e\u0432\u043d\u043e\u0457 \u0448\u0432\u0438\u0434\u043a\u043e\u0441\u0442\u0456 \u0440\u043e\u0431\u0438\u0442\u044c \u0433\u043e\u0440\u0438\u0437\u043e\u043d\u0442 (20% \u043d\u0430 \u043f\u043e\u0447\u0430\u0442\u043a\u0443).", "pn_hzCap": "\u041d\u0430\u043a\u043e\u043f\u0438\u0447\u0443\u0432\u0430\u0447", "pd_hzCap": "\u0421\u043a\u0456\u043b\u044c\u043a\u0438 \u0447\u0430\u0441\u0443 \u0441\u0445\u043e\u0432\u0438\u0449\u0435 \u0437\u0430\u043f\u043e\u0432\u043d\u044e\u0454\u0442\u044c\u0441\u044f, \u043f\u043e\u043a\u0438 \u043d\u0435 \u0441\u0442\u0430\u043d\u0435 \u043f\u043e\u0432\u043d\u0438\u043c (15 \u0445\u0432 \u043d\u0430 \u043f\u043e\u0447\u0430\u0442\u043a\u0443).", "pn_hzLeak": "\u0406\u0437\u043e\u043b\u044f\u0446\u0456\u044f", "pd_hzLeak": "\u0417\u0430\u0440\u044f\u0434 \u0432\u0438\u0442\u0456\u043a\u0430\u0454 \u043f\u043e\u0432\u0456\u043b\u044c\u043d\u0456\u0448\u0435."});
Object.assign(SP_ICONS, {"sgWell": "<circle cx=\"12\" cy=\"12\" r=\"3\"/><circle cx=\"12\" cy=\"12\" r=\"8\"/>", "sgCatch": "<path d=\"M4 6h16l-6 7v5l-4 2v-7z\"/>", "sgStore": "<rect x=\"5\" y=\"9\" width=\"14\" height=\"10\" rx=\"2\"/><path d=\"M8 9V6h8v3\"/>", "sgComet": "<circle cx=\"17\" cy=\"7\" r=\"3\"/><path d=\"M14.5 9.5L4 20M12 11l-6 2M15 13l-2 6\"/>", "sgLens": "<ellipse cx=\"12\" cy=\"12\" rx=\"9\" ry=\"4\"/><circle cx=\"12\" cy=\"12\" r=\"2\"/>", "sgHawk": "<circle cx=\"12\" cy=\"12\" r=\"4\"/><path d=\"M12 2v3M12 19v3M2 12h3M19 12h3M5 5l2 2M17 17l2 2M19 5l-2 2M7 17l-2 2\"/>", "sgDop": "<path d=\"M3 12h5l2-6 4 12 2-6h5\"/>", "sgEcho": "<path d=\"M6 12a6 6 0 0112 0M3 12a9 9 0 0118 0\"/><circle cx=\"12\" cy=\"16\" r=\"1.5\"/>", "hzEff": "<path d=\"M13 2L5 14h6l-1 8 8-12h-6z\"/>", "hzCap": "<rect x=\"3\" y=\"8\" width=\"16\" height=\"9\" rx=\"2\"/><path d=\"M21 11v3M7 11v3M11 11v3\"/>", "hzLeak": "<path d=\"M12 3s6 6.5 6 11a6 6 0 01-12 0c0-4.5 6-11 6-11z\"/>"});   // 3.92 (+ the icons of the 3.91 upgrades)
/* 4.03: AUTOMATION: charge by the chosen mode (x1 = 1 min, x10 = 10 min, MAX), minutes instead of seconds, a status line */
Object.assign(SP_TX.EN, {hzCharged: 'Charged +{n} min for {c} dust.', hzChS2: '+{m} min for {c} dust', hzStOff: 'OFF: no charge', hzStOn: 'WORKING: the stash is filling', hzStFull: 'STASH IS FULL: collect it, the charge is wasted', hzCoS: 'Take the stash: {n} dust', sdNoteHz: 'The EVENT HORIZON works while you are away. Pick x1 / x10 / MAX, then press CHARGE: x1 = 1 min of work, x10 = 10 min, MAX = as much as your dust allows. It fills a stash with a part of the dust that spinning at full speed would give. The stash has a limit, the charge slowly leaks, and the dust has to be collected by hand. Spinning yourself always pays more.'});
Object.assign(SP_TX.UA, {hzCharged: 'Заряджено +{n} хв за {c} пилу.', hzChS2: '+{m} хв за {c} пилу', hzStOff: 'ВИМКНЕНО: заряду немає', hzStOn: 'ПРАЦЮЄ: сховище наповнюється', hzStFull: 'СХОВИЩЕ ПОВНЕ: забери пил, заряд марнується', hzCoS: 'Забрати сховище: {n} пилу', sdNoteHz: 'ГОРИЗОНТ ПОДІЇ працює, поки тебе немає. Обери \u00d71 / \u00d710 / MAX і натисни ЗАРЯДИТИ: \u00d71 = 1 хв роботи, \u00d710 = 10 хв, MAX = стільки, скільки дозволяє твій пил. Він накопичує у сховищі частину пилу, яку давав би дохід на повній швидкості. У сховища є ліміт, заряд повільно витікає, а пил треба забирати руками. Сама крутити завжди вигідніше.'});
/* 4.03: METEOR SHOWER (singularity event) */
Object.assign(SP_TX.EN, {showerStart: 'METEOR SHOWER! Catch the comets in a row: each next one pays more.', showerGot: 'Comet x{k}: +{n} dust', showerEnd: 'Shower caught: {c} comets, +{n} dust.', showerMiss: 'A comet got away. Shower over: {c} caught, +{n} dust.'});
Object.assign(SP_TX.UA, {showerStart: 'МЕТЕОРНИЙ ПОТІК! Лови комети підряд: кожна наступна дає більше.', showerGot: 'Комета x{k}: +{n} пилу', showerEnd: 'Потік зловлено: {c} комет, +{n} пилу.', showerMiss: 'Комета втекла. Потік скінчився: {c} зловлено, +{n} пилу.'});
/* 4.03: SURGE + ANOMALY (replace the comets) */
Object.assign(SP_TX.EN, {surgeReady: 'SURGE READY! Click the centre of the spinner.', surgeOn: 'SURGE! Dust x{m} for {s} s', anomaly: 'ANOMALY! This payout is x7',
  pn_sgComet: 'Surge power', pd_sgComet: 'The surge gives more dust and lasts longer.', pd_sdTide: 'Prestiges give more stardust.', cometGot: '', showerStart: '', showerGot: '', showerEnd: '', showerMiss: '',
  sdNotePu: 'The second window of stardust upgrades: automation and events (surge, anomaly). They work only inside the singularity. Spinning charges the SURGE; when it is ready, click the centre.'});
Object.assign(SP_TX.UA, {surgeReady: 'СПЛЕСК ГОТОВИЙ! Клікни по центру спінера.', surgeOn: 'СПЛЕСК! Пил x{m} на {s} с', anomaly: 'АНОМАЛІЯ! Ця виплата x7',
  pn_sgComet: 'Сила сплеску', pd_sgComet: 'Сплеск дає більше пилу й триває довше.', pd_sdTide: 'Престижі дають більше зоряного пилу.', cometGot: '', showerStart: '', showerGot: '', showerEnd: '', showerMiss: '',
  sdNotePu: 'Друге вікно покращень зоряного пилу: автоматика та події (сплеск, аномалія). Працюють лише всередині сингулярності. Крутіння заряджає СПЛЕСК; коли він готовий, клікни по центру.'});
