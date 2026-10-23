'use strict';
/* Yamato Desktop Release 1.1 - the spinner WINDOW (the old interface, back).
   Numbers come from the settings file (/__state) when the window opens and go to the host (/__spwin) about every 2 s,
   after every purchase and when the window closes. Colours + language come from the main page through /__spwin (ui). */

const $ = id => document.getElementById(id);

/* ---------- texts (UA / EN) ---------- */
const TXT = {
  EN: {
    title: '// SPINNER', coins: '{n} COINS', turns: 'TURNS {n}',
    tipIdle: 'TAP CENTER (or hold)', tipSpin: 'FASTER!', tipMax: 'MAX SPEED!', tipCrit: 'LUCKY TURN x5!',
    cog: 'UPGRADES', pinOn: '', pinOff: '',
    laySide: 'Panel: open beside spinner', layDown: 'Panel: open under spinner',
    laySideOn: 'Panel opens beside spinner', layDownOn: 'Panel opens under spinner',
    loading: 'LOADING...', failed: 'Could not load settings.'
  },
  UA: {
    title: '// СПІНЕР', coins: '{n} МОНЕТ', turns: 'ОБЕРТІВ {n}',
    tipIdle: 'НАТИСНИ В ЦЕНТР (або утримуй)', tipSpin: 'ШВИДШЕ!', tipMax: 'МАКС. ШВИДКІСТЬ!', tipCrit: 'ВДАЛИЙ ОБЕРТ ×5!',
    cog: 'ПРОКАЧКА', pinOn: '', pinOff: '',
    laySide: 'Панель: відкривати збоку', layDown: 'Панель: відкривати знизу',
    laySideOn: 'Панель відкривається збоку від спінера', layDownOn: 'Панель відкривається під спінером',
    loading: 'ЗАВАНТАЖЕННЯ...', failed: 'Помилка завантаження.'
  }
};

let lang = 'UA';
const spLangNow = () => lang;
const t = k => (TXT[lang] || TXT.UA)[k] || TXT.UA[k] || k;
const fill = (s, o) => s.replace(/\{(\w+)\}/g, (m, k) => o[k] !== undefined ? o[k] : m);

/* ---------- vibration helper ---------- */
function haptic(ms) {
  try {
    if (window.AndroidBridge && typeof window.AndroidBridge.vibrate === 'function') {
      window.AndroidBridge.vibrate(ms);
    } else if (navigator.vibrate) {
      navigator.vibrate(ms);
    }
  } catch (_) {}
}

/* ---------- data ---------- */
let P = null, loaded = false, dirty = false, pinned = true;

/* ---------- physics ---------- */
let ang = 0, w = 0, raf = 0, last = 0, held = false, heldAt = 0, pointer = null, rev = 0, session = 0, spaceDown = false, motorUntil = 0, critUntil = 0, glideUntil = 0;
const rpm = () => Math.round(w / 6);

function kick() {
  if (!loaded) return;
  haptic(15);
  if (window.AudioFx) AudioFx.pop();
  w = spManualClick(P, w);
  { const V = spSgP(P); if (V.upMotor) motorUntil = performance.now() + spMotorMs(V.upMotor, V); }
  const h = $('spHub'); h.classList.add('kick'); setTimeout(() => h.classList.remove('kick'), 110);
  start();
}

function start() { if (!raf) { last = performance.now(); raf = requestAnimationFrame(frame); } }

let lastHoldHaptic = 0;
function frame(now) {
  raf = 0;
  if (now - last < (spAfkOn(P) ? SP_AFK_FRAME_MS : 15)) { raf = requestAnimationFrame(frame); return; }
  const dt = Math.min(0.05, Math.max(0.001, (now - last) / 1000)); last = now;
  gadgetStep(now, true);
  const motor = now < motorUntil;
  const gliding = now < glideUntil;
  const isCharging = (held && !(P.chA && typeof spChNoHold === 'function' && spChNoHold(P)) && now - heldAt > SP_HOLD_DELAY) || motor || gliding;
  if (held && isCharging && now - lastHoldHaptic > 170) {
    lastHoldHaptic = now;
    haptic(12);
  }
  w = spAdvance(P, w, dt, isCharging);
  spResStep(P, w, dt);
  ang = (ang + spVisW(w) * dt) % 360;
  if (w > 0) {
    rev += w * dt; spRateAdd(now, 0, w * dt / 360);
    if (rev >= 360) {
      const n = Math.floor(rev / 360); rev -= n * 360;
      const e = spEarn(P, n, w);
      spCredit(P, now, e.gain);
      { const nt = spPxTurns(P, n); if (!spSg(P)) { P.turns = Math.min(SP_TURN_CAP, P.turns + nt); P.tot = Math.min(SP_TURN_CAP, (P.tot || 0) + nt); } else P.sgT = Math.min(SP_TURN_CAP, (P.sgT || 0) + nt); }
      dirty = true;
      if (e.crits) {
        haptic(45);
        if (window.AudioFx) AudioFx.crit();
        critUntil = now + 800; const el = $('spinnerWidget'); el.classList.add('crit'); setTimeout(() => el.classList.remove('crit'), 380);
      } else {
        if (window.AudioFx && Math.random() < 0.28) AudioFx.coin();
      }
    }
  }
  draw();
  if (w > session) session = w;
  if (w > 0 || held || motor || gliding) raf = requestAnimationFrame(frame);
  else stopped();
}

function stopped() {
  session = 0; spResReset(); spResDraw(P); spSparkClear();
  push();
}

/* ---------- drawing ---------- */
let coinsShown = -1, turnsShown = -1, popTimer = 0, presAnn = null;
let lastMouse = null;
let dustShown = -1;

function draw() {
  if (P.mouse !== lastMouse) { lastMouse = P.mouse; document.body.classList.toggle('sp-mouse', !!P.mouse); }
  const el = $('spinnerWidget'), g = Math.min(1, w / spMaxW(P)), now = performance.now();
  spVisDraw(el, $('spRod'), ang, w, spMaxW(P), $('spRpm'), $('spMeter'), $('spTip'), spAfkOn(P) ? spx('afkTip') : t(now < critUntil ? 'tipCrit' : g >= .98 ? 'tipMax' : w > 0 ? 'tipSpin' : 'tipIdle'), now);
  spAfkChipDraw(P, el);
  spResDraw(P);
  spSparkFrame(P, w, ang);
  if (P.coins !== coinsShown || spTurnsOf(P) !== turnsShown) renderCoins();
}

function renderCoins() {
  coinsShown = P.coins; turnsShown = spTurnsOf(P); dustShown = P.sd || 0;
  $('spCoins').textContent = spSg(P) ? spx('sdBal', {n: spFmt(dustShown)}) : fill(t('coins'), {n: spFmt(P.coins)});
  $('spTurns').textContent = fill(t('turns'), {n: spAbbr(spTurnsOf(P))});
  const rdy = spCanPrestige(P);
  if (rdy && presAnn === false) toast(spx('presAvail'));
  presAnn = rdy;
  renderRates(performance.now());
  $('spCog').classList.toggle('can', spSg(P) ? (spCanSd(P, 'sg') || spCanSd(P, 'pu') || spCanSd(P, 'hz')) : (spCanBuy(P) || spCanGad(P) || spCanSkin(P) || spCanHy(P) || spCanPx(P) || rdy));
  if (popOpen && !popTimer) popTimer = setTimeout(() => { popTimer = 0; renderPopup(); }, 150);
}

function renderRates(now) {
  const e = $('spRates'); if (!e) return;
  const r = spRates(now), s = spSg(P) ? spx('rates_sg', {d: spRateFmt(r.c), t: spRateFmt(r.n)}) : spx('rates', {c: spRateFmt(r.c), t: spRateFmt(r.n)});
  if (e.textContent !== s) e.textContent = s;
}

function gadgetStep(now, inFrame) {
  if (!loaded) return;
  if (!spHasGad(P)) { spGadgetsReset(); return; }
  const r = spGadgets(P, now); let go = false;
  if (r.coins) { spCredit(P, now, r.coins); dirty = true; }
  if (r.pulse) spPulseFx($('spinnerWidget'), $('spStage'), r.pulse);
  if (r.turns) { const nt = spPxTurns(P, r.turns); if (!spSg(P)) { P.turns = Math.min(SP_TURN_CAP, (P.turns || 0) + nt); P.tot = Math.min(SP_TURN_CAP, (P.tot || 0) + nt); } else P.sgT = Math.min(SP_TURN_CAP, (P.sgT || 0) + nt); spRateAdd(now, 0, r.turns); dirty = true; }
  for (let i = 0; i < r.clicks; i++) { w = spAutoClick(P, w); go = true; }
  if (r.zap) { w = spMaxW(P); go = true; }
  if (r.turbo) { motorUntil = Math.max(motorUntil, now + spTurboMs(spSgP(P).gTurbo, spSgP(P))); go = true; }
  if (go) { const h = $('spHub'); h.classList.add('kick'); setTimeout(() => h.classList.remove('kick'), 90); if (!inFrame) start(); }
}

function tick() {
  if (!loaded) return;
  spMiniDraw(P);
  const now = performance.now();
  if (spAfkOn(P) && !raf) start();
  gadgetStep(now, false); abuRun(now);
  if (spSdTick(P)) { dirty = true; push(); toast(spx('sdOpen')); }
  { const got = spAchScan(P, w); if (got.length) { dirty = true; coinsShown = -1; push(); got.forEach(i => toast(spAchMsg(i))); } }
  if (P.coins !== coinsShown || (P.sd || 0) !== dustShown) renderCoins(); else renderRates(now);
  if (popOpen) renderPopup();
}
setInterval(tick, 250);

let built = -1;
function arms(n) {
  let h = '';
  for (let i = 0; i < n; i++) h += '<b class="sp-arm" style="transform:rotate(' + (360 / n * i).toFixed(2) + 'deg)"><i></i></b>';
  return h;
}

function build() {
  const ty = spTypeNow(P);
  { document.body.classList.toggle('sg-mode', spSg(P)); const sk0 = spSkinNow(P); $('spinnerWidget').dataset.skin = String(sk0); spSkinVars($('spinnerWidget'), sk0); }
  if (built === ty) return; built = ty;
  const html = arms(3);   // Release 1.1: the spinner always has 3 legs
  document.querySelectorAll('.sp-rod').forEach(e => { e.innerHTML = html; });
  $('spinnerWidget').style.setProperty('--th', SP_THICK[ty] || 11);
}

/* ---------- layout preference ---------- */
let layPref = '';
try { layPref = localStorage.getItem('ydSpLay') || ''; } catch (_) {}
const SW_SIDE_MIN = 650;
const layNow = () => (layPref === 'side' || layPref === 'down') ? layPref : (window.innerWidth >= SW_SIDE_MIN ? 'side' : 'down');

function applyLayout() {
  const side = layNow() === 'side';
  document.body.classList.toggle('lay-side', side);
  const b = $('spLay'); if (b) { b.classList.toggle('on', side); b.setAttribute('aria-pressed', String(side)); b.title = t(side ? 'layDown' : 'laySide'); }
  setTimeout(fit, 30);
}

function toggleLayout() {
  layPref = layNow() === 'side' ? 'down' : 'side';
  try { localStorage.setItem('ydSpLay', layPref); } catch (_) {}
  applyLayout(); toast(t(layPref === 'side' ? 'laySideOn' : 'layDownOn'));
}

/* ---------- popup panel ---------- */
let popOpen = false;
function renderPopup() { if (loaded) spuiRender(P); }

function togglePopup(force) {
  popOpen = typeof force === 'boolean' ? force : !popOpen;
  haptic(15);
  const pop = $('spPopup');
  pop.classList.toggle('open', popOpen); pop.setAttribute('aria-hidden', String(!popOpen));
  const dim = $('swPopDim');
  if (dim) dim.classList.toggle('on', popOpen);
  $('spCog').setAttribute('aria-expanded', String(popOpen)); $('spinnerWidget').classList.toggle('pop-on', popOpen);
  document.body.classList.toggle('pop-open', popOpen); setTimeout(fit, 30);
  if (popOpen) { renderPopup(); if (!document.body.classList.contains('lay-side')) setTimeout(() => pop.scrollIntoView({behavior: 'smooth', block: 'nearest'}), 60); }
}

// Hook for Android hardware back button
window.closePopupIfOpen = function() {
  if (popOpen) {
    togglePopup(false);
    return true;
  }
  return false;
};

/* ---------- purchases & actions ---------- */
const SW_ACT = {
  buy: (id, m) => buy(id, m),
  hyBuy: (id, m) => hyBuy(id, m),
  hbuy: (id, m) => hyBuy(id, m),
  sdBuy: (id, m) => sdBuy(id, m),
  sdbuy: (id, m) => sdBuy(id, m),
  pxBuy: (id, m) => pxBuy(id, m),
  pbuy: (id, m) => pxBuy(id, m),
  hzCharge: m => hzChargeAct(m),
  hzcharge: m => hzChargeAct(m),
  hzCollect: () => hzCollectAct(),
  hzcollect: () => hzCollectAct(),
  sdReset: w => sdResetAct(w),
  sdreset: w => sdResetAct(w),
  buyAll: s => buyAll(s),
  buyall: s => buyAll(s),
  afk: () => afkToggle(),
  skin: i => pickSkin(i),
  type: ty => setType(ty),
  pres: () => doPrestige(),
  prestige: () => doPrestige(),
  sg: () => sgMode(),
  sgmode: () => sgMode(),
  mini: (op, a, b) => miniAct(op, a, b),
  theme: i => setTheme(i),
  menu: i => setMenu(i),
  abu: b => abuToggle(b),
  admIn: () => admEnter(),
  admEnter: () => admEnter(),
  admOut: () => admExit(),
  admExit: () => admExit(),
  rerender: () => renderPopup(),
  changed: () => {}
};

function buy(id, mode) {
  const r = spDoBuy(P, id, mode);
  if (!r) { toast(spx(spSg(P) ? 'noDust' : 'noCoins')); return; }
  haptic(20);
  if (window.AudioFx) AudioFx.upgrade();
  dirty = true; renderCoins(); renderPopup(); draw();
  const row = r.u.el && r.u.el.row; if (row) { row.classList.remove('bought'); void row.offsetWidth; row.classList.add('bought'); }
  toast(spx('bought', {n: spx(SP_NAME[id]) + ' ' + spLv(P, r.u)}) + (r.free ? spx('freeBuy') : '')); push();
}

function hyBuy(id, mode) {
  const r = spDoHyBuy(P, id, mode);
  if (!r) { toast(spx('noCoins')); return; }
  haptic(20);
  dirty = true; renderCoins(); renderPopup(); draw();
  const row = r.u.el && r.u.el.row; if (row) { row.classList.remove('bought'); void row.offsetWidth; row.classList.add('bought'); }
  toast(spx('bought', {n: spx('hn_' + id) + ' ' + spHyLv(P.hy, r.u.i)})); push();
}

function sdResetAct(wipe) {
  const r = spSdReset(P, !!wipe); if (!r) return;
  haptic(30);
  dirty = true; dustShown = -1; renderCoins(); renderPopup(); draw();
  toast(r.wipe ? spx('sdRstDoneAll') : spx('sdRstDoneLv', {n: spFmt(r.refund)})); push();
}

function hzChargeAct(mode) {
  const r = spDoHzCharge(P, mode); if (!r) return;
  if (!r.n) { toast(spx(r.full ? 'hzFull' : 'noDust')); return; }
  haptic(20);
  dirty = true; dustShown = -1; renderCoins(); renderPopup(); toast(spx('hzCharged', {n: spFmt(r.n), c: spFmt(r.cost)})); push();
}

function hzCollectAct() {
  const r = spDoHzCollect(P); if (!r) return;
  haptic(35);
  dirty = true; dustShown = -1; renderCoins(); renderPopup(); toast(spx('hzGot', {n: spFmt(r.n)})); push();
}

function sdBuy(id, mode) {
  const r = spDoSdBuy(P, id, mode);
  if (!r) { const u0 = SP_SD[SP_SD_IX[id]]; toast(u0 && spSdLv(P, u0.i) >= u0.cap ? spx('maxed') : spx('noDust')); return; }
  haptic(20);
  dirty = true; renderPopup(); draw();
  toast(spx('bought', {n: spx('pn_' + id) + ' ' + spSdLv(P, r.u.i)})); push();
}

function pxBuy(id, mode) {
  const r = spDoPxBuy(P, id, mode);
  if (!r) { toast(spx('noCoins')); return; }
  haptic(20);
  dirty = true; renderCoins(); renderPopup(); draw();
  const row = r.u.el && r.u.el.row; if (row) { row.classList.remove('bought'); void row.offsetWidth; row.classList.add('bought'); }
  toast(spx('bought', {n: spx('pn_' + id) + ' ' + spPxLv(P.px, r.u.i)})); push();
}

function miniAct(op, a, b) {
  const r = spMiniOp(P, op, a, b);
  if (!r.ok) { toast(spx(r.k)); return; }
  haptic(20);
  dirty = true; renderCoins(); spMiniDraw(P); renderPopup(); draw();
  toast(spx(r.k, r.p)); push();
}

function buyAll(scope) {
  const r = spDoBuyAll(P, scope);
  if (!r) { toast(spx(spSg(P) ? 'noDust' : 'noCoins')); return; }
  haptic(30);
  dirty = true; renderCoins(); renderPopup(); draw();
  r.ids.forEach(id => { const u = SP_UPS.concat(SP_HY).find(x => x.id === id), row = u && u.el && u.el.row; if (row) { row.classList.remove('bought'); void row.offsetWidth; row.classList.add('bought'); } });
  toast(spx('buyAllDone', {n: r.levels, c: spFmt(r.cost)})); push();
}

function afkToggle() {
  spAfkSet(P, !spAfkOn(P)); spResReset(); spGadgetsReset(); held = false; dirty = true;
  haptic(25);
  renderPopup(); draw(); start(); toast(spx(spAfkOn(P) ? 'afkOnMsg' : 'afkOffMsg')); push();
}

function pickSkin(i) {
  const r = spDoSkin(P, i);
  if (r === 'no') { toast(spx('noCoins')); return; }
  if (r === 'same') return;
  haptic(20);
  dirty = true; build(); renderCoins(); renderPopup(); draw();
  toast(spx(r === 'buy' ? 'skinBought' : 'skinSel', {n: spx(SP_SKINS[i].k)})); push();
}

function setType(ty) {
  if (ty === P.type || !SP_LEGS[ty] || ty > spTypeMax(P)) return;
  haptic(20);
  P.type = ty; dirty = true; build(); draw(); renderPopup(); push();
}

function sgMode() {
  const r = spDoSgMode(P); if (!r) return;
  haptic(40);
  w = 0; rev = 0; session = 0; motorUntil = 0; critUntil = 0; built = -1; dirty = true;
  build(); coinsShown = -1; spRateReset(); spGadgetsReset(); spMiniDraw(P); draw(); renderPopup(); spuiTab('up', true);
  toast(spx(r === 2 ? 'sgToastIn' : 'sgToastOut')); push();
}

function doPrestige() {
  const r = spDoPrestige(P, SPX.refund, SPX.pbulk);
  if (!r) return;
  haptic(50);
  w = 0; rev = 0; session = 0; motorUntil = 0; critUntil = 0; built = -1; dirty = true;
  build(); coinsShown = -1; spRateReset(); spGadgetsReset(); draw(); renderPopup();
  toast(spx(r.k > 1 ? 'presDoneK' : 'presDone', {n: r.pres, k: r.k, l: SP_LEGS[P.type]})); push();
  if (r.hy) setTimeout(() => toast(spx('hyOpened')), 2200);
  if (r.px) setTimeout(() => toast(spx('pxOpened')), 2200);
  if (r.mini) setTimeout(() => toast(spx('miniOpened')), 2200);
  if (typeof lbKick === 'function') lbKick();
}

function admEnter() {
  if (!loaded || !spAdminStart(P)) return;
  push(); renderPopup(); toast(spx('admOn'));
}

function admExit() {
  if (!window.ADMIN_SNAP) return;
  spAdminStop(P);
}

function setTheme(i) {
  spSizeSet(P, {th: Math.max(0, Math.min(SP_THEMES.length - 1, i))}); dirty = true;
  spApplyTheme(P, [document.documentElement, document.body]);
  try {
    const th = SP_THEMES[spThemeOf(P)];
    if (th && th.bg && window.AndroidBridge && typeof window.AndroidBridge.setSystemBars === 'function') {
      window.AndroidBridge.setSystemBars(th.bg);
    }
  } catch (_) {}
  renderPopup(); push();
}

function setMenu(i) { spSizeSet(P, {mn: Math.max(0, Math.min(3, i))}); dirty = true; renderPopup(); push(); }

function abuToggle(bit) {
  if (!spAbuUnlocked(P)) { toast(spx('abuLocked', {n: SP_ABU_PRES, v: P.pres || 0})); return; }
  spSizeSet(P, {ab: spAbuOf(P) ^ (1 << bit)}); dirty = true; renderPopup(); draw();
  toast(spx('abuChipN') + ': ' + spx(spAbuOn(P, bit) ? 'abuOn' : 'abuOff')); push();
}

function abuRun(now) {
  if (!spAbuOn(P, 1)) return;
  const got = spAbuStep(P, now); if (!got) return;
  dirty = true; renderCoins(); renderPopup(); draw();
  got.forEach(id => { const u = SP_UPS.find(x => x.id === id), row = u && u.el && u.el.row; if (row) { row.classList.remove('bought'); void row.offsetWidth; row.classList.add('bought'); } });
  push();
}

/* ---------- storage push & load (host) ---------- */
const HH = {'X-YD': '1', 'Content-Type': 'application/json'};
let lastPushed = '';
function packNums(o) {   // the host accepts only {"name":integer,...} (letters+digits names, at most 240 numbers)
  const out = {}; let n = 0;
  for (const k of Object.keys(o || {})) {
    const v = o[k];
    if (typeof v === 'boolean') { out[k] = v ? 1 : 0; n++; continue; }
    if (typeof v !== 'number' || !Number.isFinite(v) || !/^[A-Za-z][A-Za-z0-9]{0,11}$/.test(k)) continue;
    out[k] = Math.max(0, Math.min(9007199254740991, Math.round(v))); if (++n >= 240) break;
  }
  return JSON.stringify(out);
}
function push(closing) {
  if (!loaded) return Promise.resolve();
  dirty = false;
  let raw = '';
  try { raw = packNums(window.ADMIN_SNAP || P); } catch (err) { console.error('pack error', err); return Promise.resolve(); }
  if (raw === lastPushed && !closing) return Promise.resolve();
  lastPushed = raw;
  try { localStorage.setItem('yamato_spinner_state', raw); } catch (_) {}
  try { return fetch('/__spwin', {method: 'POST', headers: HH, body: raw, keepalive: !!closing, cache: 'no-store'}).catch(() => {}); } catch (_) { return Promise.resolve(); }
}
function applyUi(ui) {   // colours, language and the own look of the window (sent by the main page)
  if (!ui || typeof ui !== 'object') return;
  const R = document.documentElement, hex = v => typeof v === 'string' && /^#[0-9a-f]{6}$/i.test(v), rgb = h => [1, 3, 5].map(k => parseInt(h.substr(k, 2), 16));
  if (hex(ui.bg) && hex(ui.text) && hex(ui.accent) && hex(ui.warm)) {
    const bg = rgb(ui.bg), lum = (.2126 * bg[0] + .7152 * bg[1] + .0722 * bg[2]) / 255, pn = hex(ui.panel) ? rgb(ui.panel) : (lum > .55 ? bg.map(v => Math.min(255, v + 4)) : bg.map(v => Math.round(v * .4)));
    ['bg', 'text', 'accent', 'warm'].forEach(k => R.style.setProperty('--' + k, ui[k]));
    R.style.setProperty('--t', rgb(ui.text).join(',')); R.style.setProperty('--a', rgb(ui.accent).join(',')); R.style.setProperty('--p', pn.join(','));
  }
  if (ui.lang === 'EN' || ui.lang === 'UA') { lang = ui.lang; document.documentElement.lang = lang === 'UA' ? 'uk' : 'en'; }
  try { if (typeof window.ydWinApply === 'function') window.ydWinApply(ui.win); } catch (_) {}
}
async function hostGet(path) {
  try { const r = await fetch(path, {headers: {'X-YD': '1'}, cache: 'no-store'}); return r.ok ? await r.json() : null; } catch (_) { return null; }
}

let toastTm = 0;
function toast(s) {
  const e = $('swToast'); e.textContent = s; e.classList.add('show');
  clearTimeout(toastTm); toastTm = setTimeout(() => e.classList.remove('show'), 1800);
}

function fit() {
  const wd = $('spinnerWidget').offsetWidth || 300;
  $('spinnerWidget').style.setProperty('--sps', Math.max(.75, Math.min(1.7, wd / 300)).toFixed(3));
}

function renderAll() {
  if (!P) return;
  $('spTitle').textContent = t('title');
  $('spCogLabel').textContent = t('cog');
  applyLayout();
  build();
  coinsShown = -1;
  spMiniDraw(P);
  draw();
  renderPopup();
}

/* ---------- input wiring ---------- */
function wire() {
  const hub = $('spHub');
  hub.addEventListener('pointerdown', e => {
    if (e.button > 0) return;
    e.preventDefault();
    try { hub.setPointerCapture(e.pointerId); pointer = e.pointerId; } catch (_) {}
    held = true; heldAt = performance.now(); kick();
  });
  const release = e => { if (pointer !== null && e && e.pointerId !== undefined && e.pointerId !== pointer) return; held = spaceDown; pointer = null; };
  ['pointerup', 'pointercancel', 'lostpointercapture'].forEach(ev => hub.addEventListener(ev, release));
  window.addEventListener('blur', () => { held = false; pointer = null; spaceDown = false; });
  hub.addEventListener('keydown', e => { if (e.key === 'Enter') { e.preventDefault(); kick(); } });
  document.addEventListener('keydown', e => {
    if (e.code !== 'Space' || e.repeat || !loaded) return;
    const tg = e.target; if (tg && (tg.tagName === 'BUTTON' || tg.tagName === 'INPUT') && tg !== hub) return;
    e.preventDefault(); spaceDown = true; held = true; heldAt = performance.now(); kick();
  });
  document.addEventListener('keyup', e => { if (e.code === 'Space') { spaceDown = false; if (pointer === null) held = false; } });
  $('spStage').addEventListener('contextmenu', e => e.preventDefault());
  /* Android Edition: circular swipe-to-spin is ALWAYS enabled regardless of P.mouse setting.
     On touch devices, we also allow simultaneous hold-to-charge (hub) + swipe-to-spin (stage). */
  spMouseWire($('spStage'), {
    on: () => loaded,   // always on: mobile users swipe the disc to spin
    ok: () => loaded,
    center: () => { const r = $('spHub').getBoundingClientRect(); return {x: r.left + r.width / 2, y: r.top + r.height / 2}; },
    press: e => {
      held = true;
      heldAt = performance.now();
      kick();
    },
    release: e => {
      held = spaceDown;
    },
    add: d => { w = spMouseGain(P, w, d); start(); },
    end: () => {
      const now = performance.now();
      glideUntil = now + 500;
      const V = spSgP(P);
      if (V.upMotor) motorUntil = Math.max(motorUntil, now + spMotorMs(V.upMotor, V));
      start();
    }
  });
  $('spCog').addEventListener('click', () => togglePopup());
  const dim = $('swPopDim');
  if (dim) dim.addEventListener('click', () => togglePopup(false));
  $('spLay').addEventListener('click', toggleLayout);

  const sndBtn = $('spSnd');
  if (sndBtn && window.AudioFx) {
    const updateSnd = () => {
      const on = AudioFx.isEnabled();
      sndBtn.textContent = on ? '🔊' : '🔇';
      sndBtn.classList.toggle('muted', !on);
    };
    updateSnd();
    sndBtn.onclick = () => {
      const on = AudioFx.toggle();
      updateSnd();
      toast(on ? 'Звук: УВІМКНЕНО 🔊' : 'Звук: ВИМКНЕНО 🔇');
    };
  }

  window.addEventListener('resize', () => { fit(); applyLayout(); });
  window.addEventListener('pagehide', () => push(true));
  document.addEventListener('visibilitychange', () => { if (document.hidden) push(true); });
  setInterval(push, 2000);
}

/* ---------- start ---------- */
async function init() {
  try {
    const [st0, sw] = await Promise.all([hostGet('/__state'), hostGet('/__spwin')]);
    let st = st0 && st0.spinner && typeof st0.spinner === 'object' ? st0.spinner : null;
    if (sw && sw.spinner) st = sw.spinner;   // numbers of an already running session win
    if (!st) { try { st = JSON.parse(localStorage.getItem('yamato_spinner_state') || 'null'); } catch (_) {} }
    lang = (sw && sw.ui && sw.ui.lang === 'EN') ? 'EN' : (st0 && st0.uiLang === 'EN' ? 'EN' : 'UA');
    document.documentElement.lang = lang === 'UA' ? 'uk' : 'en';
    if (sw && sw.ui) applyUi(sw.ui);
    P = spSanitize(st);
    spApplyTheme(P, [document.documentElement, document.body]);
    loaded = true;
    if (typeof lbInit === 'function') {
      lbInit({get: () => P, touch: () => { dirty = true; push(); }, toast: m => toast(m), active: () => true});
    }
    spuiMount($('spPopup'), false, SW_ACT);
    spResMount($('spinnerWidget'));
    spAfkChipMount($('spinnerWidget'));
    SPX.surf = 1;
    spSparkMount($('spStage'));
    wire();
    applyLayout();
    fit();
    renderAll();
    draw();
    $('swLoad').classList.add('hide');
    setTimeout(fit, 300);
    push();
    // colours / language can change in the main page while the window is open
    setInterval(async () => { const j2 = await hostGet('/__spwin'); if (j2 && j2.ui) { const before = lang; applyUi(j2.ui); if (before !== lang) renderAll(); } }, 3000);
  } catch (err) {
    console.error('Init error', err);
    $('swLoad').textContent = t('failed');
  }
}

init();
