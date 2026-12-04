'use strict';
const MX_LEVEL = 3;   // 3.47 = 1 (bars, rounded, LED), 3.48 = 2 (+ wave, line, glow, beat flash), 3.49 = 3 (+ ring, sparks, ready styles)
/* Yamato Desktop YD 3.41 - MUSIC REACTION (things on the desktop light up with the sound the computer plays).
   Loaded last (uses state, save, SECONDARY, HOST, $, t, i18n, applyTranslations from the other files).
   - The standalone program (YamatoDesktop.exe) listens to the sound that goes to the speakers (WASAPI loopback, see AudioTap in YamatoHost.cs) and answers
     /__audio with the loudness, bass / mid / high and 16 frequency bars (0..100). Nothing is recorded; it is not the microphone.
   - This file asks for the numbers ~20 times a second while the effects are on, smooths them and drives the effects:
       BARS    a row of bars along the bottom edge        EDGE   the screen edges glow
       PANELS  panels, timer and daily widgets glow       CLOCK  the analog clock and the digital clock glow
   - Every effect and the colour (theme / rainbow) and the sensitivity are set in Edit -> LAYOUT -> MUSIC (state.music, see sanitizeMusic in script.js).
   - When everything is off the program is not asked at all and it stops listening by itself after ~20 s. Needs the new exe (run Build.bat once). */

Object.assign(i18n.EN, {
  mxTitle: 'MUSIC', mxText: 'Things on the desktop light up with the sound your computer plays (any player, YouTube, Spotify ...). Only the loudness and the frequencies are read: nothing is recorded or sent anywhere, the microphone is not used.',
  mxOnLabel: 'React to music', mxOnSub: 'Master switch. Off = the program does not listen at all.',
  mxBarsLabel: 'Spectrum at the bottom', mxBarsSub: 'A row of bars along the lower edge of the screen.',
  mxEdgeLabel: 'Glowing screen edges', mxEdgeSub: 'The edges of the screen pulse with the beat.',
  mxPanelsLabel: 'Panels and widgets', mxPanelsSub: 'Notes, AI, progress, system, timer and daily tasks glow.',
  mxClockLabel: 'Clocks', mxClockSub: 'The analog clock and the digital clock glow.',
 
  mxColorLabel: 'COLOUR', mxColTheme: 'THEME', mxColRainbow: 'RAINBOW', mxSensLabel: 'SENSITIVITY',
  mxLookTitle: 'LOOK OF THE SPECTRUM', mxStyleLabel: 'STYLE', mxStBars: 'BARS', mxStRound: 'ROUND', mxStLed: 'LED', mxStWave: 'WAVE', mxStLine: 'LINE', mxStRing: 'RING',
  mxColCustom: 'CUSTOM', mxColGrad: 'GRADIENT', mxHueLabel: 'HUE', mxCountLabel: 'BAR COUNT', mxHeightLabel: 'HEIGHT', mxPosLabel: 'POSITION', mxPosBottom: 'BOTTOM', mxPosTop: 'TOP', mxPosMid: 'MIDDLE',
  mxMirLabel: 'Mirror from the centre', mxMirSub: 'Low sounds in the middle, high sounds at the edges.', mxGapLabel: 'GAP', mxOpLabel: 'OPACITY', mxSmoothLabel: 'SMOOTHNESS',
  mxPeakLabel: 'Falling caps', mxPeakSub: 'A small dash stays above each bar and slowly falls.', mxGlowLabel: 'GLOW', mxBeatLabel: 'Flash on the beat', mxBeatSub: 'The spectrum flares up on every bass hit.',
  mxSparkLabel: 'Sparks on the beat', mxSparkSub: 'Small sparks fly off the bars on every bass hit.',
  mxPresetLabel: 'READY STYLES', mxPrClassic: 'CLASSIC', mxPrNeon: 'NEON', mxPrWave: 'WAVE', mxPrRing: 'RING', mxPrLed: 'LED', mxReset: 'RESET THE LOOK',
  mxStOff: 'Off.', mxStNoHost: 'Music works only in the standalone program (YamatoDesktop.exe).',
  mxStNoAnswer: 'The program does not answer. It is an old exe: run Build.bat once to rebuild it.',
  mxStWait: 'Starting to listen...', mxStSilent: 'Listening: silence. Play some music.', mxStPlay: 'Listening: music is playing.',
  mxStMeter: 'Only the loudness is available (this sound device does not allow the full analysis).',
  mxHint: 'Uses the sound that goes to your default speakers / headphones. If you switch the output device, it follows in a few seconds.'
});
Object.assign(i18n.UA, {
  mxTitle: 'МУЗИКА', mxText: 'Елементи на робочому столі світяться в такт звуку, який грає комп’ютер (будь-який плеєр, YouTube, Spotify ...). Читається лише гучність і частоти: нічого не записується й нікуди не надсилається, мікрофон не використовується.',
  mxOnLabel: 'Реагувати на музику', mxOnSub: 'Головний вимикач. Вимкнено = програма взагалі не слухає.',
  mxBarsLabel: 'Спектр унизу', mxBarsSub: 'Ряд смужок уздовж нижнього краю екрана.',
  mxEdgeLabel: 'Світіння країв екрана', mxEdgeSub: 'Краї екрана пульсують у такт.',
  mxPanelsLabel: 'Панелі й віджети', mxPanelsSub: 'Нотатки, ШІ, прогрес, система, таймер і щоденні задачі світяться.',
  mxClockLabel: 'Годинники', mxClockSub: 'Аналоговий і цифровий годинники світяться.',
 
  mxColorLabel: 'КОЛІР', mxColTheme: 'ТЕМА', mxColRainbow: 'ВЕСЕЛКА', mxSensLabel: 'ЧУТЛИВІСТЬ',
  mxLookTitle: 'ВИГЛЯД СПЕКТРА', mxStyleLabel: 'СТИЛЬ', mxStBars: 'СТОВПЧИКИ', mxStRound: 'ЗАКРУГЛЕНІ', mxStLed: 'LED', mxStWave: 'ХВИЛЯ', mxStLine: 'ЛІНІЯ', mxStRing: 'КІЛЬЦЕ',
  mxColCustom: 'СВІЙ', mxColGrad: 'ГРАДІЄНТ', mxHueLabel: 'ВІДТІНОК', mxCountLabel: 'КІЛЬКІСТЬ СМУЖОК', mxHeightLabel: 'ВИСОТА', mxPosLabel: 'ПОЛОЖЕННЯ', mxPosBottom: 'УНИЗУ', mxPosTop: 'ВГОРІ', mxPosMid: 'ПО ЦЕНТРУ',
  mxMirLabel: 'Дзеркально від центру', mxMirSub: 'Низькі звуки посередині, високі - по краях.', mxGapLabel: 'ПРОМІЖОК', mxOpLabel: 'НЕПРОЗОРІСТЬ', mxSmoothLabel: 'ПЛАВНІСТЬ',
  mxPeakLabel: 'Падаючі ковпачки', mxPeakSub: 'Над кожною смужкою тримається риска й повільно падає.', mxGlowLabel: 'СВІТІННЯ', mxBeatLabel: 'Спалах на біт', mxBeatSub: 'Спектр спалахує на кожен удар баса.',
  mxSparkLabel: 'Іскри на біт', mxSparkSub: 'На кожен удар баса зі смужок злітають іскри.',
  mxPresetLabel: 'ГОТОВІ СТИЛІ', mxPrClassic: 'КЛАСИКА', mxPrNeon: 'НЕОН', mxPrWave: 'ХВИЛЯ', mxPrRing: 'КІЛЬЦЕ', mxPrLed: 'LED', mxReset: 'СКИНУТИ ВИГЛЯД',
  mxStOff: 'Вимкнено.', mxStNoHost: 'Музика працює лише в окремій програмі (YamatoDesktop.exe).',
  mxStNoAnswer: 'Програма не відповідає. Це старий exe: один раз запусти Build.bat, щоб перезібрати його.',
  mxStWait: 'Починаю слухати...', mxStSilent: 'Слухаю: тиша. Увімкни музику.', mxStPlay: 'Слухаю: грає музика.',
  mxStMeter: 'Доступна лише гучність (цей звуковий пристрій не дозволяє повного аналізу).',
  mxHint: 'Береться звук, який іде на твої колонки / навушники за замовчуванням. Якщо змінити пристрій виводу, програма підхопить його за кілька секунд.'
});

const MX_FX = [['mxBarsT', 'bars'], ['mxEdgeT', 'edge'], ['mxPanelsT', 'panels'], ['mxClockT', 'clock']];
const MX_N = 16, MX_FPS_MS = 33,   // 3.71: ~30 frames a second (was 50)
  MX_POLL_MS = 60, MX_MAXSTYLE = [2, 4, 5][MX_LEVEL - 1];
const MX = {lv: 0, b: 0, m: 0, h: 0, pulse: 0, beat: false, avgB: 0, prevB: 0, tb: new Array(MX_N).fill(0), tl: 0, tbass: 0, tmid: 0, thigh: 0,
  vis: [], pk: [], hold: [], cols: [], sparks: [], clk: null, clkAt: 0, fxAt: 0, pan: null, panAt: 0, tcs: '', tca: null, hk: -1, ha: null,
  mode: 0, blank: false, errs: 0, got: false, play: false, rest: true, polling: false, last: 0, rgb: '115,168,212', rgbAt: 0, sig: {}, cvs: null, ctx: null, edge: null, W: 0, H: 0, dpr: 1, ecv: null, ectx: null, ev: new Array(MX_N).fill(0), ew: 0, eh: 0, ekick: 0, eflash: 0, glowS: 0};

const mxCfg = () => state.music || MX_DEF;
const mxAny = () => { const M = mxCfg(); return (!!M.on && MX_FX.some(x => M[x[1]] !== false)) || (typeof w2MusicWanted === 'function' && w2MusicWanted()); };
const mxActive = () => HOST && mxAny() && !document.hidden;
const mxClamp = v => v < 0 ? 0 : v > 1 ? 1 : v;
const mxStyle = () => Math.min(MX_MAXSTYLE, mxCfg().style | 0);

/* ---------- colours ---------- */
function mxHsl(h, s, l) {
  h = ((h % 360) + 360) % 360 / 360;
  const f = (p, q, x) => { if (x < 0) x += 1; if (x > 1) x -= 1; return x < 1 / 6 ? p + (q - p) * 6 * x : x < .5 ? q : x < 2 / 3 ? p + (q - p) * (2 / 3 - x) * 6 : p; };
  const q = l < .5 ? l * (1 + s) : l + s - l * s, p = 2 * l - q;
  return [Math.round(f(p, q, h + 1 / 3) * 255), Math.round(f(p, q, h) * 255), Math.round(f(p, q, h - 1 / 3) * 255)];
}
function mxThemeRgb(now) {
  if (now - MX.rgbAt > 1500) { MX.rgbAt = now; const v = getComputedStyle(document.documentElement).getPropertyValue('--a').trim(); if (/^\d+,\s*\d+,\s*\d+$/.test(v)) MX.rgb = v.replace(/\s+/g, ''); }
  return MX.rgb;
}
/* the colour of the glow of panels / clocks / edges: follows the chosen colour mode (theme, rainbow, own hue, gradient = own hue) */
function mxMainRgb(now) {
  const M = mxCfg();
  if (M.col === 1) return mxHsl(Math.round(now / 45 / 8) * 8, .85, .62).join(',');   // rainbow: the hue moves in steps, so the glow is not repainted on every frame
  if (M.col >= 2) return mxHsl(M.hue, .85, .62).join(',');
  return mxThemeRgb(now);
}
/* one colour per bar: d = 0..1 along the spectrum (low -> high) */
function mxBarColor(i, n, d, now) {
  const M = mxCfg();
  if (M.col === 1) return mxHsl(now / 45 + d * 280, .85, .62);
  if (M.col === 2) { if (MX.hk !== M.hue) { MX.hk = M.hue; MX.ha = mxHsl(M.hue, .85, .62); } return MX.ha; }
  if (M.col === 3) return mxHsl(M.hue + d * 150, .85, .62);
  const r = mxThemeRgb(now); if (MX.tcs !== r) { MX.tcs = r; MX.tca = r.split(',').map(Number); }   // 3.71: no new array per bar per frame
  return MX.tca;
}

/* ---------- asking the program ---------- */
function mxFetch() {
  if (MX.polling) return; MX.polling = true;
  const ac = typeof AbortController === 'function' ? new AbortController() : null, to = setTimeout(() => { if (ac) ac.abort(); }, 1500);
  fetch('/__audio', {headers: {'X-YD': '1'}, cache: 'no-store', signal: ac ? ac.signal : undefined}).then(r => r.ok ? r.json() : null).then(j => {
    clearTimeout(to);
    if (!j || !Array.isArray(j.s) || j.s.length !== MX_N) { MX.errs++; return; }
    MX.errs = 0; MX.mode = j.mode | 0;
    const sharp = (state.music && state.music.vm === 1);   // part 23: SHARP mode stretches the dynamics: the bass hits reach the top, quiet parts stay low
    for (let i = 0; i < MX_N; i++) { const raw = mxClamp((j.s[i] || 0) / 100); MX.tb[i] = sharp ? mxClamp(Math.pow(raw, 1.5) * (i < 3 ? 1.9 : i < 6 ? 1.5 : 1.25)) : raw; }
    MX.tl = mxClamp((j.lv || 0) / 100); MX.tbass = sharp ? mxClamp(Math.pow(mxClamp((j.b || 0) / 100), 1.4) * 1.8) : mxClamp((j.b || 0) / 100); MX.tmid = mxClamp((j.m || 0) / 100); MX.thigh = mxClamp((j.h || 0) / 100);
    MX.play = MX.tl > .02; MX.got = true;
  }).catch(() => { clearTimeout(to); MX.errs++; }).then(() => { MX.polling = false; });
}
function mxPollLoop() {
  if (mxActive()) mxFetch();
  setTimeout(mxPollLoop, !mxActive() ? 700 : MX.errs > 5 ? 4000 : (window.ydPf ? ydPf.audioMs(MX_POLL_MS) : MX_POLL_MS));   // 3.71: 16 questions a second (was 28)
}

/* ---------- the canvas ---------- */
function mxDom() {
  if (MX.cvs) return;
  const wp = $('wallpaper'); if (!wp) return;
  MX.cvs = document.createElement('canvas'); MX.cvs.id = 'mxBars'; MX.cvs.className = 'mx-bars'; MX.cvs.setAttribute('aria-hidden', 'true'); wp.appendChild(MX.cvs);
  MX.ctx = MX.cvs.getContext('2d');
  MX.ecv = document.createElement('canvas'); MX.ecv.id = 'mxEdgeC'; MX.ecv.className = 'mx-edgec'; MX.ecv.setAttribute('aria-hidden', 'true'); wp.appendChild(MX.ecv); MX.ectx = MX.ecv.getContext('2d');
  MX.edge = document.createElement('div'); MX.edge.id = 'mxEdge'; MX.edge.className = 'mx-edge'; MX.edge.setAttribute('aria-hidden', 'true'); wp.appendChild(MX.edge);
}
/* size and place of the canvas: a strip (bottom / top / middle) or - for the ring - the whole screen */
function mxSize() {
  const M = mxCfg(), st = mxStyle(), ring = st === 5, W = innerWidth, full = innerHeight;
  let dpr = Math.min(ring ? 1 : (window.ydPf ? ydPf.dprCap(1.25) : 1.25), window.devicePixelRatio || 1); dpr = Math.min(dpr, (ring ? 1100 : 2000) / W);   // 3.71: a lighter canvas (the ring is drawn small and stretched, a strip is never more than 2000 px wide)
  const pos = ring ? 3 : M.pos | 0, H = ring ? full : Math.min(full, Math.max(80, Math.round(full * M.hgt / 100 * (pos === 2 ? 2 : 1))));
  const sig = W + 'x' + H + '@' + dpr + 'p' + pos;
  if (sig === MX.sig.size) return; MX.sig.size = sig;
  MX.W = W; MX.H = H; MX.dpr = dpr; MX.pos = pos;
  const c = MX.cvs, S = c.style;
  c.width = Math.round(W * dpr); c.height = Math.round(H * dpr); S.height = H + 'px';
  S.top = pos === 1 || pos === 3 ? '0' : pos === 2 ? '50%' : 'auto'; S.bottom = pos === 0 ? '0' : 'auto'; S.transform = pos === 2 ? 'translateY(-50%)' : '';
}

/* ---------- smoothing: one value per bar, rises quickly, falls slowly, optional falling caps ---------- */
function mxSample(arr, p) {   // smooth curve (Catmull-Rom) through the 16 bands the program sends
  const n = arr.length - 1; p = p < 0 ? 0 : p > n ? n : p;
  const i = Math.floor(p), f = p - i, a = arr[Math.max(0, i - 1)], b = arr[i], c = arr[Math.min(n, i + 1)], d = arr[Math.min(n, i + 2)];
  return mxClamp(b + .5 * f * (c - a + f * (2 * a - 5 * b + 4 * c - d + f * (3 * (b - c) + d - a))));
}
function mxUpdateVis(live, g, dt) {
  const M = mxCfg(), N = M.n | 0 || 48, sm = (M.smooth | 0) / 100, k = dt / 32;
  if (MX.vis.length !== N) { MX.vis = new Array(N).fill(0); MX.pk = new Array(N).fill(0); MX.hold = new Array(N).fill(0); }
  const sh = M.vm === 1, att = sh ? 1 - Math.pow(.04, k) : 1 - Math.pow(1 - (.55 - .3 * sm), k), rel = sh ? Math.pow(.58 + .2 * sm, k) : Math.pow(.86 + .12 * sm, k), v = MX.vis, pk = MX.pk, hd = MX.hold;
  let any = false;
  for (let i = 0; i < N; i++) {
    const d = M.mir ? Math.abs(i - (N - 1) / 2) / ((N - 1) / 2) : i / (N - 1);   // 0 = lowest sound, 1 = highest
    const t = live ? mxClamp(mxSample(MX.tb, d * (MX_N - 1)) * g) : 0;
    v[i] = t > v[i] ? v[i] + (t - v[i]) * att : v[i] * rel;
    if (v[i] < .004) v[i] = 0; else any = true;
    if (v[i] >= pk[i]) { pk[i] = v[i]; hd[i] = 260; }
    else if (hd[i] > 0) hd[i] -= dt;
    else { pk[i] -= .0011 * dt * (.6 + pk[i]); if (pk[i] < v[i]) pk[i] = v[i]; }
  }
  return any;
}

/* ---------- drawing ---------- */
const mxRgba = (c, a) => `rgba(${c[0]},${c[1]},${c[2]},${a.toFixed(3)})`;
function mxSparks(c, dt, now) {
  const P = MX.sparks, k = dt / 1000;
  for (let i = P.length - 1; i >= 0; i--) {
    const p = P[i]; p.life -= dt; if (p.life <= 0) { P.splice(i, 1); continue; }
    p.x += p.vx * k; p.y += p.vy * k; p.vy *= .985;
    const a = Math.min(1, p.life / p.max * 1.4);
    c.fillStyle = mxRgba(p.c, a * .9); c.beginPath(); c.arc(p.x, p.y, p.r * (.4 + .6 * a), 0, 6.2832); c.fill();
  }
}
function mxSpawn(x, y, dx, dy, col) {
  if (MX.sparks.length > 60) return;   // 3.71: was 110
  const sp = 30 + Math.random() * 90;
  MX.sparks.push({x, y, vx: dx * sp * .5 + (Math.random() - .5) * 40, vy: dy * sp, life: 500 + Math.random() * 600, max: 1100, r: 1.2 + Math.random() * 2.2, c: col});
}
/* where the ring is drawn: around the analog clock when it is on screen, else the middle of the screen */
function mxRingBox(now) {
  if (now - MX.clkAt > 600) {
    MX.clkAt = now; const el = document.querySelector('.analog-clock'), r = el && el.getBoundingClientRect();
    MX.clk = r && r.width > 40 && r.height > 40 && r.right > 0 && r.bottom > 0 && r.left < innerWidth ? {x: r.left + r.width / 2, y: r.top + r.height / 2, r: Math.min(r.width, r.height) / 2} : null;
  }
  return MX.clk || {x: MX.W / 2, y: MX.H / 2, r: Math.min(MX.W, MX.H) * .16};
}
function mxDraw(now, on, dt) {
  const c = MX.ctx; if (!c) return;
  mxSize();
  c.setTransform(MX.dpr, 0, 0, MX.dpr, 0, 0); c.clearRect(0, 0, MX.W, MX.H);
  if (!on) return;
  const M = mxCfg(), st = mxStyle(), N = MX.vis.length, v = MX.vis, W = MX.W, H = MX.H, pos = MX.pos;
  const glow = MX_LEVEL >= 2 ? (M.glow | 0) * .26 : 0, flash = MX_LEVEL >= 2 && M.beat ? MX.pulse : 0, A = Math.min(1, M.op / 100 + flash * .18);
  const cols = MX.cols; cols.length = N;
  for (let i = 0; i < N; i++) { const d = M.mir ? Math.abs(i - (N - 1) / 2) / ((N - 1) / 2) : i / (N - 1); cols[i] = mxBarColor(i, N, d, now); }
  const main = cols[Math.floor(N / 2)] || [115, 168, 212];
  c.lineJoin = 'round'; c.lineCap = 'round';

  if (st === 5) {   // ----- RING -----
    const box = mxRingBox(now), cx = box.x, cy = box.y, edge = Math.min(cx, cy, W - cx, H - cy) - 8;
    const r0 = Math.min(box.r * 1.12 + 4, edge * .8), len = Math.max(10, Math.min(edge - r0, Math.min(W, H) * M.hgt / 100)), lw = Math.max(1.5, Math.min(14, 2 * Math.PI * r0 / N * (1 - M.gap / 100)));
    if (flash > .02) { const g = c.createRadialGradient(cx, cy, r0 * .6, cx, cy, r0 + len); g.addColorStop(0, mxRgba(main, flash * .20)); g.addColorStop(1, mxRgba(main, 0)); c.fillStyle = g; c.beginPath(); c.arc(cx, cy, r0 + len, 0, 6.2832); c.fill(); }
    c.lineWidth = 1.5; c.strokeStyle = mxRgba(main, .25 * A + MX.pulse * .2); c.beginPath(); c.arc(cx, cy, r0 - 3, 0, 6.2832); c.stroke();
    c.lineWidth = lw;
    for (let i = 0; i < N; i++) {
      const ang = -Math.PI / 2 + (M.mir ? (i / N * 2 - 1) * Math.PI : i / N * 2 * Math.PI), co = Math.cos(ang), si = Math.sin(ang), h = 2 + Math.pow(v[i], 1.15) * len;
      c.strokeStyle = mxRgba(cols[i], A);
      c.beginPath(); c.moveTo(cx + co * r0, cy + si * r0); c.lineTo(cx + co * (r0 + h), cy + si * (r0 + h));
      if (glow) { c.lineWidth = lw + glow * .45; c.globalAlpha = .16; c.stroke(); c.lineWidth = lw; c.globalAlpha = 1; }   // 3.71: the glow is one wider, faint line (shadowBlur was the heaviest thing here)
      c.stroke();
      if (M.peak && MX.pk[i] > v[i] + .03) { const pr = r0 + 6 + Math.pow(MX.pk[i], 1.15) * len; c.shadowBlur = 0; c.strokeStyle = mxRgba(cols[i], A); c.lineWidth = Math.max(1.5, lw * .5); c.beginPath(); c.moveTo(cx + co * pr, cy + si * pr); c.lineTo(cx + co * (pr + 2), cy + si * (pr + 2)); c.stroke(); c.lineWidth = lw; }
      if (MX_LEVEL >= 3 && M.spark && MX.beat && v[i] > .55 && Math.random() < .25) mxSpawn(cx + co * (r0 + h), cy + si * (r0 + h), co, si, cols[i]);
    }
    c.shadowBlur = 0;
    if (MX_LEVEL >= 3 && M.spark) mxSparks(c, dt, now);
    return;
  }

  // ----- strip styles: everything is drawn "upwards from a baseline"; the top strip is flipped, the middle one is drawn twice -----
  const passes = pos === 2 ? [[H / 2, 1], [H / 2, -1]] : pos === 1 ? [[H, -1, true]] : [[H, 1]];
  const maxLen = (pos === 2 ? H / 2 : H) - 6, slot = W / N, bw = Math.max(1.5, slot * (1 - M.gap / 100));
  const H2 = (i) => Math.max(2, Math.pow(v[i], 1.15) * maxLen);
  for (const ps of passes) {
    const base = ps[0], dir = ps[1];
    c.save();
    if (pos === 1) { c.translate(0, H); c.scale(1, -1); } else if (dir < 0) { c.translate(0, H); c.scale(1, -1); }
    // flash: a soft light on the baseline
    if (flash > .02) { const g = c.createLinearGradient(0, base - maxLen * .7, 0, base); g.addColorStop(0, mxRgba(main, 0)); g.addColorStop(1, mxRgba(main, flash * .22)); c.fillStyle = g; c.fillRect(0, base - maxLen * .7, W, maxLen * .7); }
    if (st === 3 || st === 4) {   // ----- WAVE / LINE -----
      const pts = []; for (let i = 0; i < N; i++) pts.push([i / (N - 1) * W, base - H2(i)]);
      const path = () => { c.beginPath(); c.moveTo(pts[0][0], pts[0][1]); for (let i = 1; i < N - 1; i++) c.quadraticCurveTo(pts[i][0], pts[i][1], (pts[i][0] + pts[i + 1][0]) / 2, (pts[i][1] + pts[i + 1][1]) / 2); c.lineTo(pts[N - 1][0], pts[N - 1][1]); };
      const hg = c.createLinearGradient(0, 0, W, 0); for (let s = 0; s <= 12; s++) { const ix = Math.round(s / 12 * (N - 1)); hg.addColorStop(s / 12, mxRgba(cols[ix], 1)); }
      if (st === 3) {
        path(); c.lineTo(W, base); c.lineTo(0, base); c.closePath(); c.globalAlpha = .34 * A; c.fillStyle = hg; c.fill(); c.globalAlpha = 1;
      }
      if (st === 4) { path(); c.lineWidth = 1.5; c.globalAlpha = .35 * A; c.strokeStyle = hg; c.save(); c.translate(0, 7); c.stroke(); c.restore(); c.globalAlpha = 1; }
      if (glow) { path(); c.lineWidth = (st === 4 ? 3.2 : 2.4) + glow * .4; c.globalAlpha = .16 * A; c.strokeStyle = hg; c.stroke(); c.globalAlpha = 1; }   // 3.71: a cheap glow
      path(); c.lineWidth = st === 4 ? 3.2 : 2.4; c.globalAlpha = A; c.strokeStyle = hg; c.stroke(); c.globalAlpha = 1;
    } else {   // ----- BARS / ROUND / LED -----
      const segH = Math.max(4, Math.min(10, maxLen / 18)), segStep = segH + 2, segs = Math.max(1, Math.floor(maxLen / segStep));
      for (let i = 0; i < N; i++) {
        const col = cols[i], h = H2(i), x = i * slot + (slot - bw) / 2, y = base - h;
        if (glow && h > 3) { const ge = Math.min(8, glow * .3); c.fillStyle = mxRgba(col, A * .13); c.fillRect(x - ge, y - ge, bw + ge * 2, h + ge); }   // 3.71: a cheap glow (a wider faint bar instead of shadowBlur)
        if (st === 2) {
          const lit = Math.ceil(v[i] * segs);
          for (let s = 0; s < lit; s++) { const hot = s / segs; c.fillStyle = mxRgba(hot > .8 ? [255, Math.round(255 - (hot - .8) * 5 * 120), 90] : col, A * (.55 + .45 * (s === lit - 1 ? 1 : .8))); c.fillRect(x, base - (s + 1) * segStep + 2, bw, segH); }
        } else {
          const g = c.createLinearGradient(0, y, 0, base); g.addColorStop(0, mxRgba(col, A)); g.addColorStop(1, mxRgba(col, A * .2)); c.fillStyle = g; c.beginPath();
          if (c.roundRect) c.roundRect(x, y, bw, h, st === 1 ? bw / 2 : Math.min(4, bw / 2)); else c.rect(x, y, bw, h);
          c.fill();
        }
        if (M.peak) { const pk = Math.pow(MX.pk[i], 1.15) * maxLen; if (pk > h + 3) { c.shadowBlur = 0; c.fillStyle = mxRgba(col, Math.min(1, A + .1)); if (st === 1 && c.roundRect) { c.beginPath(); c.roundRect(x, base - pk - 5, bw, 3, 1.5); c.fill(); } else c.fillRect(x, base - pk - 5, bw, 3); } }
      }
      c.shadowBlur = 0;
    }
    c.restore();
  }
  if (MX_LEVEL >= 3 && M.spark) {
    if (MX.beat) for (let i = 0; i < N; i++) if (v[i] > .5 && Math.random() < .28) {
      const dirs = pos === 2 ? (Math.random() < .5 ? 1 : -1) : 1, yy = pos === 1 ? H2(i) : pos === 2 ? H / 2 - dirs * H2(i) : H - H2(i);
      mxSpawn(i * slot + slot / 2, yy, 0, pos === 1 ? 1 : -dirs, cols[i]);
    }
    mxSparks(c, dt, now);
  }
}

/* ---------- 4.0: GLOWING SCREEN EDGES - every edge is a row of light strips that grow inwards exactly with the loudness of its part of the spectrum
   bottom + top: the whole spectrum (bass in the middle, highs to the corners); left + right: bass-heavy pulse; a hit of the bass flares the corners and the edge lines.
   The canvas is drawn at half size and stretched, so the glow is soft and cheap. */
/* ---------- 4.7: SCREEN EDGES - six looks (Edit -> MUSIC -> EDGES OF THE SCREEN, with a live preview).
   Every look is first drawn as white light on a spare canvas; then the colour flows over it (a conic gradient around the screen, slowly turning),
   so there are no seams or stripes. All looks: fast attack on the bass, adjustable fade. */
function mxEdgeNew() { return {eb: 0, kick: 0, lo: 0, pos: 0, v: new Array(MX_N).fill(0), wv: [], hit: [0, 0, 0, 0]}; }
MX.E = mxEdgeNew();
/* part 24: the edges were redone again. No more squares: everything is soft round light (elliptical radial gradients that overlap into one smooth glow).
   The attack is instant (a bass hit jumps at once), the fall is smooth. On every strong bass hit a big soft "geyser" of light shoots far into the screen from ONE side
   (mostly the bottom, sometimes left / right / top), and then melts away. Looks: BEAMS (narrow soft beams), GLOW (wide soft light), RINGS (glow + a ring that rolls out of the hit). */
function mxEdgeStep(E, M, tb, tbass, beat, g, dt, live) {
  const sh = M.vm === 1, k = dt / 32, fade = (M.efade == null ? 70 : M.efade) / 100;
  const q = (M.eshp == null ? 60 : M.eshp) / 100, thr = .32 - .28 * ((M.ethr == null ? 50 : M.ethr) / 100);   // part 24c: q = how sharp the launch is (0..1), thr = how strong a hit must be to shoot a geyser
  const rel = Math.pow(sh ? .46 + fade * .24 : .8 + fade * .12, k), ai = 1 - Math.pow(sh ? .02 : .2 - .19 * q, k);   // the rise is (almost) instant in both modes, only the fall differs
  if (!E.hit) E.hit = [0, 0, 0, 0];
  let any = false, sum = 0;
  for (let i = 0; i < MX_N; i++) { const t = live ? Math.pow(mxClamp(tb[i] * g * 1.5), 1.6) : 0; E.v[i] = t > E.v[i] ? E.v[i] + (t - E.v[i]) * ai : E.v[i] * rel; if (E.v[i] < .008) E.v[i] = 0; else any = true; sum += E.v[i]; }
  const bt = live ? Math.pow(mxClamp(Math.max((tb[0] + tb[1] * .8 + tb[2] * .5) / 2.3, mxClamp(tbass) * .95) * g * 1.6), 2) : 0;   // part 24b: squared: a calm track gives almost nothing, a heavy one reaches 1
  E.eb = bt > E.eb ? E.eb + (bt - E.eb) * ai : E.eb * rel; if (E.eb < .015) E.eb = 0; else any = true;
  const hd = Math.pow(sh ? .5 : .66, k); for (let i = 0; i < 4; i++) { E.hit[i] *= hd; if (E.hit[i] < .02) E.hit[i] = 0; else any = true; }
  const s = mxClamp((E.eb - thr) / .5);   // how hard the hit is: calm music stays under the threshold and gets NO geyser
  if (beat && live && s > .1) {
    const r = Math.random(), side = r < .55 ? 0 : r < .7 ? 2 : r < .85 ? 3 : 1;   // where the geyser goes: 55% from the bottom
    E.wv.push({p: 0, s, q, side, x: side < 2 ? .2 + Math.random() * .6 : .25 + Math.random() * .5});
    if (E.wv.length > 4) E.wv.shift();
    E.hit[side] = Math.max(E.hit[side], s); E.hit[0] = Math.max(E.hit[0], s * .7); E.kick = Math.max(E.kick, s);
  } else E.kick *= Math.pow(sh ? .42 : .6, k);
  if (E.kick < .02) E.kick = 0;
  for (let i = E.wv.length - 1; i >= 0; i--) { E.wv[i].p += dt / ((sh ? 620 : 880) * (1.2 - .45 * (E.wv[i].q == null ? .6 : E.wv[i].q))); if (E.wv[i].p >= 1) E.wv.splice(i, 1); }
  E.lo += (sum / MX_N - E.lo) * .12; if (E.lo < .01) E.lo = 0;
  E.pos = (E.pos + dt * (.00003 + E.lo * .0003)) % 1;
  return any || E.kick > 0 || E.wv.length > 0;
}
function mxEdgeUpdate(live, g, dt) { return mxEdgeStep(MX.E, mxCfg(), MX.tb, MX.tbass, MX.beat, g, dt, live); }
function mxEdgeCol(M, x, now) {   // x 0..1 along the edge -> [r, g, b]
  const ec = M.ecol | 0;
  if (ec === 0) { const r = mxThemeRgb(now); if (MX.tcs !== r) { MX.tcs = r; MX.tca = r.split(',').map(Number); } return MX.tca; }
  if (ec === 1) return mxHsl(now / 45 + x * 200, .9, .6);
  const R = ec === 2 ? [0, 55] : ec === 3 ? [165, 225] : ec === 4 ? [280, 335] : [(M.ehue || 0) - 35, (M.ehue || 0) + 35], f = .5 - .5 * Math.cos(x * 6.2832);
  return mxHsl(R[0] + (R[1] - R[0]) * f, .9, ec === 3 ? .66 : .6);
}
function mxEdgeRender(c, W, H, now, E, M) {
  const st = Math.min(2, M.est | 0), eb = Math.min(1, E.eb);
  if (eb < .015 && !E.wv.length && E.kick < .02) return;
  const hg = (M.ehgt == null ? 100 : M.ehgt) / 100, A = Math.min(1, (M.eop || 100) / 100) * Math.min(1.5, (M.eint || 100) / 100), m0 = Math.min(W, H), dm = (M.edep || 100) / 100, bf = (M.ebas == null ? 70 : M.ebas) / 100, v = E.v, hit = E.hit || [0, 0, 0, 0];
  const e = Math.min(1, eb * 1.1 + E.kick * .25), sp = m => mxSample(v, m * (MX_N - 1)), mir = t => Math.abs(t - .5) * 2, hump = (m, w) => Math.exp(-Math.pow(m / w, 2) * 2.2);
  const rgba = (q, a) => 'rgba(' + q[0] + ',' + q[1] + ',' + q[2] + ',' + Math.max(0, Math.min(1, a)).toFixed(3) + ')';
  const cs = (x, a) => rgba(mxEdgeCol(M, x, now), a);
  const cw = (x, a) => { const q = mxEdgeCol(M, x, now); return rgba([Math.round(q[0] + (255 - q[0]) * .55), Math.round(q[1] + (255 - q[1]) * .55), Math.round(q[2] + (255 - q[2]) * .55)], a); };   // the hot white-ish core
  const lvl = (t, side) => { const m = mir(t); return Math.min(1.15, side ? e * (.55 + .45 * sp(t)) : bf * hump(m, .8) * e + (1 - bf) * sp(m) * 1.05 + sp(m) * .22); };
  // one soft blob of light: an ellipse (rx along the edge, ry into the screen) with a gaussian-like falloff; half of it is off-screen, so the light sits ON the edge
  const ROT = [0, Math.PI, Math.PI / 2, -Math.PI / 2], AT = [[0, 1], [.16, .64], [.38, .3], [.66, .09], [1, 0]];
  const blob = (kind, bx, by, rx, ry, col, a) => {
    if (a < .01 || ry < 1 || rx < 1) return;
    c.save(); c.translate(bx, by); c.rotate(ROT[kind]); c.scale(rx, ry);
    const gr = c.createRadialGradient(0, 0, 0, 0, 0, 1); AT.forEach(q => gr.addColorStop(q[0], col(a * q[1])));
    c.fillStyle = gr; c.fillRect(-1, -1, 2, 2); c.restore();
  };
  const at = (kind, t) => kind === 0 ? [t * W, H] : kind === 1 ? [t * W, 0] : kind === 2 ? [0, t * H] : [W, t * H];
  c.globalCompositeOperation = 'lighter';
  // the four edges: [length, depth, kind 0 bottom 1 top 2 left 3 right]
  const EDGES = [[W, m0 * .27 * dm * hg, 0], [W, m0 * .2 * dm * hg, 1], [H, m0 * .2 * dm * hg, 2], [H, m0 * .2 * dm * hg, 3]];
  const beams = st === 0, rxM = beams ? 1.15 : 2.2, ryM = beams ? 1.3 : 1;
  EDGES.forEach(q => {
    const len = q[0], D = q[1], kind = q[2], side = kind > 1, N = beams ? (side ? 22 : 44) : (side ? 12 : 22), slot = len / N, hb = 1 + hit[kind] * 1.6;   // a hit on this side lifts the whole edge
    for (let i = 0; i <= N; i++) {
      const t = i / N, l = lvl(t, side); if (l < .03) continue;
      const pt = at(kind, t);
      blob(kind, pt[0], pt[1], slot * rxM, D * (.05 + l * .85) * hb * ryM, x => cs(t, x), A * (.4 + .6 * l) * .4);
    }
  });
  // the geysers: instant rise, then a smooth fall
  E.wv.forEach(w => {
    const p = w.p, wq = w.q == null ? .6 : w.q, rise = Math.min(1, p / (.11 - .08 * wq)), f = (1 - Math.pow(1 - rise, 3)) * Math.pow(1 - p, 1.7), kind = w.side, len = kind < 2 ? W : H, pt = at(kind, w.x);
    const reach = (kind === 0 ? H * .8 : kind === 1 ? H * .5 : W * .42) * (.75 + .25 * Math.min(2, dm)) * hg;
    const ry = Math.min(reach * (.12 + .88 * Math.pow(w.s, 1.15)) * (w.s > .85 ? 1.15 : 1) * f, (kind < 2 ? H : W) * 1.05), rx = len * (.05 + .035 * w.s) * (1 + p * .6) * (1.1 - .45 * wq);   // a sharp launch is a narrow tall tongue
    blob(kind, pt[0], pt[1], rx * 2.6, ry * .72, x => cs(w.x, x), A * .6 * f);   // wide soft body
    blob(kind, pt[0], pt[1], rx * .8, ry, x => cw(w.x, x), A * .85 * f);        // narrow hot core, shoots the highest
    if (st === 2) {   // RINGS: a soft ring rolls out of the hit
      const R = m0 * .08 + p * len * .45, a = A * .55 * Math.pow(1 - p, 1.6) * w.s;
      if (a > .01) { const gr = c.createRadialGradient(pt[0], pt[1], R * .55, pt[0], pt[1], R); gr.addColorStop(0, cs(w.x, 0)); gr.addColorStop(.8, cs(w.x, a)); gr.addColorStop(1, cs(w.x, 0)); c.fillStyle = gr; c.fillRect(pt[0] - R, pt[1] - R, R * 2, R * 2); }
    }
  });
  const glowAt = (x, y, r, a, col) => { const gr = c.createRadialGradient(x, y, 0, x, y, r); gr.addColorStop(0, cs(col, a)); gr.addColorStop(.4, cs(col, a * .35)); gr.addColorStop(1, cs(col, 0)); c.fillStyle = gr; c.fillRect(x - r, y - r, r * 2, r * 2); };
  if (M.ecor !== 0) { const cf = Math.max(E.kick * .75, e * .3); if (cf > .06) { const r = m0 * (.16 + .26 * cf) * dm; [[0, 0, 0], [W, 0, .33], [0, H, .66], [W, H, 1]].forEach(q => glowAt(q[0], q[1], r, A * cf * .6, q[2])); } }
  if (M.elin !== 0) { const lw = 1 + e * 1.6; c.fillStyle = cs(.5, A * (.02 + e * .32)); c.fillRect(0, 0, W, lw); c.fillRect(0, H - lw, W, lw); c.fillRect(0, 0, lw, H); c.fillRect(W - lw, 0, lw, H); }
  c.globalCompositeOperation = 'source-over';
}
function mxEdgeDraw(now, on) {
  const c = MX.ectx, cv = MX.ecv; if (!c) return;
  const sc = Math.min(1, 1920 / Math.max(1, innerWidth)) * (window.ydPf ? ydPf.edgeScale() : 1), W = Math.max(2, Math.round(innerWidth * sc)), H = Math.max(2, Math.round(innerHeight * sc));   // Release 1.2: edge canvas resolution (100 / 50 / 25 %)
  if (cv.width !== W || cv.height !== H) { cv.width = W; cv.height = H; }
  c.clearRect(0, 0, W, H); if (!on) return;
  mxEdgeRender(c, W, H, now, MX.E, mxCfg());
}
/* live preview in the settings: a fake 120 bpm beat drives the same engine */
const MXPV = {E: null, last: 0, bi: -1};
function mxPvFrame() {
  const cv = $('mxPv'); if (!cv || !$('editorOverlay').classList.contains('open') || !cv.offsetParent) return;   // Release 1.2: editor closed -> no layout work 25 times a second
  const M = mxCfg(); if (!MXPV.E) MXPV.E = mxEdgeNew();
  const now = performance.now(), dt = Math.min(100, MXPV.last ? now - MXPV.last : 40); MXPV.last = now;
  const bi = Math.floor(now / 520), ph = (now % 520) / 520, kick = Math.pow(1 - ph, 2.6), beat = bi !== MXPV.bi; MXPV.bi = bi;
  const tb = []; for (let i = 0; i < MX_N; i++) tb[i] = mxClamp(kick * (i < 3 ? 1 : i < 7 ? .55 : .28) * (i % 2 ? .9 : 1) + .12 * (.5 + .5 * Math.sin(now / 260 + i * .9)));
  mxEdgeStep(MXPV.E, M, tb, kick, beat, 1, dt, true);
  const c = cv.getContext('2d'), W = cv.width, H = cv.height;
  c.globalCompositeOperation = 'source-over'; c.fillStyle = '#0b1118'; c.fillRect(0, 0, W, H);
  c.fillStyle = 'rgba(255,255,255,.045)'; c.fillRect(W * .12, H * .2, W * .3, H * .55); c.fillRect(W * .58, H * .2, W * .3, H * .55);
  mxEdgeRender(c, W, H, now, MXPV.E, M);
}
/* sets a style only when its rounded value changed (a repaint only when you can see a difference) */
function mxSet(key, q, fn) { if (MX.sig[key] === q) return; MX.sig[key] = q; fn(q); }
function mxFx(glow, rgb, now) {
  const M = mxCfg(), q = Math.round(glow * 12) * 2;   // 3.71: 12 glow steps (was 24): the big shadows are repainted less often
  const key = rgb + '|' + q;   // the colour changes slowly in rainbow mode: the effects follow it, but only a few times a second
  if (MX.edge) mxSet('edge', 'off', () => { MX.edge.style.opacity = '0'; });   // 4.0: the old soft glow is replaced by the edge canvas
  const box = (el, k, s, on) => {
    if (!el) return;
    if (on && q >= 4) mxSet(k + (el.id || el.className), key + s, () => { el.style.boxShadow = `0 0 ${Math.round(6 + q * s * 0.8)}px rgba(${rgb},${(q / 24 * .5).toFixed(2)}), inset 0 0 ${Math.round(q * s * 0.25)}px rgba(${rgb},${(q / 24 * .14).toFixed(2)})`; el.style.borderColor = `rgba(${rgb},${(.10 + q / 24 * .5).toFixed(2)})`; });
    else mxSet(k + (el.id || el.className), 'off', () => { el.style.boxShadow = ''; el.style.borderColor = ''; });
  };
  if (now - MX.panAt > 2000 || !MX.pan) { MX.panAt = now; MX.pan = Array.from(document.querySelectorAll('.panel, .timer-widget, .daily-widget, .calculator-widget, .pct-widget, .mw-widget, .weather-widget')).filter(el => !el.closest('.editor-overlay')); }   // 3.71: the list is looked up every 2 s, not every frame; Part 6: exclude editor panels
  MX.pan.forEach((el, i) => box(el, 'p' + i, 1.1, M.panels !== false));
  const ring = document.querySelector('.analog-clock'), ck = $('clock');
  if (ring) { if (M.clock !== false && q > 0) mxSet('ring', key, () => { ring.style.boxShadow = `0 0 ${Math.round(34 + q * 2.2)}px rgba(${rgb},${(.18 + q / 24 * .6).toFixed(2)}), inset 0 0 45px rgba(0,0,0,.1)`; ring.style.borderColor = `rgba(${rgb},${(.55 + q / 24 * .4).toFixed(2)})`; }); else mxSet('ring', 'off', () => { ring.style.boxShadow = ''; ring.style.borderColor = ''; }); }
  if (ck) { if (M.clock !== false && q > 0) mxSet('ck', key, () => { ck.style.textShadow = `0 0 ${Math.round(q * 1.3)}px rgba(${rgb},${(q / 24 * .9).toFixed(2)})`; }); else mxSet('ck', 'off', () => { ck.style.textShadow = ''; }); }
}
function mxFrame(ts) {
  if (MX.rest || MX.blank) setTimeout(() => requestAnimationFrame(mxFrame), MX.rest ? 200 : 100); else if (window.ydPf && ydPf.next) ydPf.next(mxFrame, Math.min(60, 1000 / (ydPf.fpsMs(MX_FPS_MS) + 3))); else requestAnimationFrame(mxFrame);   // part 39: resting = 5 wake-ups a second, not 60
  if (ts - MX.last < (window.ydPf ? ydPf.fpsMs(MX_FPS_MS) : MX_FPS_MS) * .6) return;   // Release 1.2: FPS cap from the OPTIMIZATION tab (lower on the extra monitor)
  const dt = Math.min(100, MX.last ? ts - MX.last : 32); MX.last = ts;
  const M = mxCfg(), listen = mxActive(), active = listen && !!M.on;   // Release 1.2 part 3: the master switch really turns every effect off (the player still listens for its own little bars: that is `listen`, not `active`)
  if (!active && MX.rest) return;
  mxDom(); if (!MX.cvs) return;
  const now = Date.now(), g = Math.max(.15, Math.min(3, (M.gain || 60) / 100)), live = active && MX.got;
  const anyBar0 = mxUpdateVis(live, g, dt), k = dt / 32;
  const tB = live ? mxClamp(MX.tbass * g) : 0, tM = live ? mxClamp(MX.tmid * g) : 0, tH = live ? mxClamp(MX.thigh * g) : 0;
  const shp = M.vm === 1; MX.b = tB > MX.b ? MX.b + (tB - MX.b) * (1 - Math.pow(shp ? .1 : .5, k)) : MX.b * Math.pow(shp ? .78 : .94, k); MX.m = tM > MX.m ? MX.m + (tM - MX.m) * (1 - Math.pow(.65, k)) : MX.m * Math.pow(.95, k); MX.h = tH > MX.h ? MX.h + (tH - MX.h) * (1 - Math.pow(.65, k)) : MX.h * Math.pow(.95, k);
  // a beat = the bass jumps above its recent average
  MX.avgB = MX.avgB * Math.pow(.94, k) + tB * (1 - Math.pow(.94, k));
  MX.beat = false;
  if (tB > MX.avgB * 1.2 + .06 && tB > MX.prevB + .015 && MX.pulse < .7) { MX.pulse = 1; MX.beat = true; }
  MX.prevB = tB; MX.pulse *= Math.pow(shp ? .78 : .9, k);
  const glow = mxClamp((.55 * MX.b + .3 * MX.m + .15 * MX.h) * .85 + MX.pulse * .25);
  MX.glowS += (glow - MX.glowS) * (shp ? 0.5 : 0.18);   // Part 6: smoothed glow for panels — pleasanter, less twitchy
  const edgeOn = active && M.edge !== false, anyEdge = mxEdgeUpdate(edgeOn && live, g, dt), anyBar = anyBar0 || anyEdge;
  const rgb = mxMainRgb(now), quiet = !anyBar && glow < .004 && !MX.sparks.length;
  if (!(quiet && MX.blank)) { mxDraw(now, active && M.bars !== false && !quiet, dt); mxEdgeDraw(now, edgeOn && !quiet);   /* silence = an empty canvas: before, the last frame (a dashed line of 2 px bars) stayed at the bottom for ever */ if (now - MX.fxAt > (window.ydPf ? ydPf.fxMs(70) : 70) || quiet) { MX.fxAt = now; mxFx(active ? MX.glowS : 0, rgb, now); } }   // 3.71: the glow of panels / clocks / edges is updated ~14 times a second
  MX.blank = quiet;
  if (!active && quiet) { MX.rest = true; mxFx(0, rgb, now); mxDraw(now, false, dt); mxEdgeDraw(now, false); MX.ecv.style.display = 'none'; MX.sig = {}; MX.glowS = 0; MX.cvs.style.display = 'none'; return; }
  MX.rest = false; const dsp = quiet ? 'none' : ''; if (MX.cvs.style.display !== dsp) MX.cvs.style.display = MX.ecv.style.display = dsp;   // two empty full-screen layers still cost the graphics card every frame
}

/* ---------- the editor card (Edit -> LAYOUT -> MUSIC) ---------- */
/* the look settings are built from this list (3.47): k = key in state.music, lv = the first version that has it, show = when the row is useful */
const MX_UI = [
  {k: 'vm', t: 'seg', l: 'mxVmLabel', o: ['mxVm0', 'mxVm1']},
  {k: 'style', t: 'seg', l: 'mxStyleLabel', o: ['mxStBars', 'mxStRound', 'mxStLed', 'mxStWave', 'mxStLine', 'mxStRing'].slice(0, MX_MAXSTYLE + 1)},
  {k: 'col', t: 'seg', l: 'mxColorLabel', o: ['mxColTheme', 'mxColRainbow', 'mxColCustom', 'mxColGrad']},
  {k: 'hue', t: 'range', l: 'mxHueLabel', min: 0, max: 360, step: 5, f: v => v + '°', show: M => M.col >= 2},
  {k: 'n', t: 'range', l: 'mxCountLabel', min: 16, max: 96, step: 8, f: v => v},
  {k: 'hgt', t: 'range', l: 'mxHeightLabel', min: 10, max: 60, step: 5, f: v => v + '%'},
  {k: 'pos', t: 'seg', l: 'mxPosLabel', o: ['mxPosBottom', 'mxPosTop', 'mxPosMid'], show: M => Math.min(MX_MAXSTYLE, M.style) !== 5},
  {k: 'mir', t: 'sw', l: 'mxMirLabel', s: 'mxMirSub'},
  {k: 'gap', t: 'range', l: 'mxGapLabel', min: 0, max: 80, step: 5, f: v => v + '%', show: M => [0, 1, 2, 5].includes(Math.min(MX_MAXSTYLE, M.style))},
  {k: 'op', t: 'range', l: 'mxOpLabel', min: 30, max: 100, step: 5, f: v => v + '%'},
  {k: 'smooth', t: 'range', l: 'mxSmoothLabel', min: 0, max: 100, step: 5, f: v => v + '%'},
  {k: 'peak', t: 'sw', l: 'mxPeakLabel', s: 'mxPeakSub', show: M => Math.min(MX_MAXSTYLE, M.style) < 3 || Math.min(MX_MAXSTYLE, M.style) === 5},
  {k: 'glow', t: 'range', l: 'mxGlowLabel', min: 0, max: 100, step: 5, f: v => v + '%', lv: 2},
  {k: 'beat', t: 'sw', l: 'mxBeatLabel', s: 'mxBeatSub', lv: 2},
  {k: 'spark', t: 'sw', l: 'mxSparkLabel', s: 'mxSparkSub', lv: 3}
];
const MX_PRESETS = [
  ['mxPrClassic', {style: 0, n: 48, hgt: 20, pos: 0, mir: 0, col: 0, op: 92, gap: 40, peak: 1, smooth: 50, glow: 0, beat: 1, spark: 0}],
  ['mxPrNeon', {style: 1, n: 40, hgt: 25, pos: 0, mir: 1, col: 3, hue: 290, op: 100, gap: 35, peak: 1, smooth: 45, glow: 70, beat: 1, spark: 1}],
  ['mxPrWave', {style: 3, n: 64, hgt: 30, pos: 0, mir: 0, col: 3, hue: 180, op: 90, smooth: 60, glow: 40, beat: 1, spark: 0}],
  ['mxPrRing', {style: 5, n: 72, hgt: 22, mir: 1, col: 1, op: 100, gap: 50, peak: 1, smooth: 40, glow: 50, beat: 1, spark: 1}],
  ['mxPrLed', {style: 2, n: 32, hgt: 30, pos: 0, mir: 0, col: 3, hue: 110, op: 100, gap: 30, peak: 1, smooth: 35, glow: 20, beat: 0, spark: 0}]
];

Object.assign(i18n.UA, {
  mxEp1: 'СПОКІЙНО', mxEp2: 'УДАР', mxEp3: 'ШАЛЕНО', mxEp4: 'ВОГОНЬ', mxEp5: 'ЛІД', mxEp6: 'НЕОН-КЛУБ', mxEp7: 'КОМЕТИ', mxEp8: 'КОСМОС', mxEp9: 'ПУЛЬС', mxEp10: 'ЛАЗЕР', mxEp11: 'ГОРИ', mxEp12: 'МОРОЗ',
  mxEcolLabel: 'КОЛІР', mxEc0: 'ТЕМА', mxEc1: 'ВЕСЕЛКА', mxEc2: 'ВОГОНЬ', mxEc3: 'ЛІД', mxEc4: 'НЕОН', mxEc5: 'СВІЙ', mxEopLabel: 'ПРОЗОРІСТЬ', mxEblLabel: 'М’яке гало (bloom)', mxEblSub: 'Додаткове розмите сяйво навколо світла. Вимкни, якщо ПК гальмує.',
  mxBotTitle: 'СПЕКТР УНИЗУ', mxBotCardSub: 'Ряд смужок уздовж нижнього краю екрана: вигляд, колір, висота. Окремо від світіння країв.', mxEdgeTitle: 'КРАЇ ЕКРАНА', mxEpreLabel: 'ПРЕСЕТИ', mxEpreCalm: 'СПОКІЙНО', mxEprePunch: 'УДАР', mxEpreWild: 'ШАЛЕНО',
  mxEstLabel: 'ВИГЛЯД', mxEsStrips: 'ПРОМЕНІ', mxEsGlow: 'СВІТІННЯ', mxVmLabel: 'РЕЖИМ ВІЗУАЛІЗАЦІЇ', mxVm0: 'ПЛАВНЕ', mxVm1: 'РІЗКЕ', mxEsAurora: 'СЯЙВО', mxEsBreath: 'ДИХАННЯ', mxEsSpec: 'СПЕКТР', mxEsRipple: 'КІЛЬЦЯ', mxEsCorner: 'КУТИ', mxEsComet: 'КОМЕТИ',
  mxEintLabel: 'ЯСКРАВІСТЬ', mxEbasLabel: 'БАС ↔ ВЕСЬ СПЕКТР', mxEfadeLabel: 'ШВИДКІСТЬ ЗГАСАННЯ', mxEdepLabel: 'ГЛИБИНА СВІТІННЯ',
  mxEp13: 'ДУЖЕ РІЗКО', mxEhgtLabel: 'ВИСОТА СМУЖОК', mxEhgtSub: 'Наскільки високо підлітають смужки світла. Більше = майже на весь екран.', mxEshpLabel: 'РІЗКІСТЬ ПІДЛЬОТУ', mxEshpSub: 'Праворуч: смужка вистрілює миттєво, вузька й висока. Ліворуч: м’яко й повільно.', mxEthrLabel: 'ЧУТЛИВІСТЬ ДО УДАРУ', mxEthrSub: 'Праворуч: смужки стрибають навіть на слабкий удар. Ліворуч: тільки на дуже сильний.', mxEintSub: 'Яскравість світла.', mxEadv: 'ДОДАТКОВО (для тонкого налаштування)', mxEreset: 'СКИНУТИ КРАЇ ДО СТАНДАРТУ', mxEdgeCardSub: 'Світло по краях екрана танцює під музику. Спершу обери пресет, далі підкрути ВИСОТУ, РІЗКІСТЬ і ЧУТЛИВІСТЬ.',
  mxEcorLabel: 'Спалахи в кутах', mxEcorSub: 'На сильний удар у кутах спалахує світло.', mxElinLabel: 'Тонка лінія по краю', mxElinSub: 'Ледь помітна лінія по краю екрана, яка яскравішає з басом.'
});
Object.assign(i18n.EN, {
  mxEp1: 'CALM', mxEp2: 'PUNCH', mxEp3: 'WILD', mxEp4: 'FIRE', mxEp5: 'ICE', mxEp6: 'NEON CLUB', mxEp7: 'COMETS', mxEp8: 'COSMOS', mxEp9: 'PULSE', mxEp10: 'LASER', mxEp11: 'MOUNTAINS', mxEp12: 'FROST',
  mxEcolLabel: 'COLOUR', mxEc0: 'THEME', mxEc1: 'RAINBOW', mxEc2: 'FIRE', mxEc3: 'ICE', mxEc4: 'NEON', mxEc5: 'OWN', mxEopLabel: 'OPACITY', mxEblLabel: 'Soft halo (bloom)', mxEblSub: 'An extra blurred glow around the light. Turn off if the PC struggles.',
  mxBotTitle: 'SPECTRUM AT THE BOTTOM', mxBotCardSub: 'A row of bars along the lower edge of the screen: look, colour, height. Separate from the glowing edges.', mxEdgeTitle: 'SCREEN EDGES', mxEpreLabel: 'QUICK', mxEpreCalm: 'CALM', mxEprePunch: 'PUNCH', mxEpreWild: 'WILD',
  mxEstLabel: 'LOOK', mxEsStrips: 'BEAMS', mxEsGlow: 'GLOW', mxVmLabel: 'VISUALIZATION MODE', mxVm0: 'SMOOTH', mxVm1: 'SHARP', mxEsAurora: 'AURORA', mxEsBreath: 'BREATH', mxEsSpec: 'SPECTRUM', mxEsRipple: 'RINGS', mxEsCorner: 'CORNERS', mxEsComet: 'COMETS',
  mxEintLabel: 'BRIGHTNESS', mxEbasLabel: 'BASS ↔ FULL SPECTRUM', mxEfadeLabel: 'FADE SPEED', mxEdepLabel: 'GLOW DEPTH',
  mxEp13: 'VERY SHARP', mxEhgtLabel: 'STRIP HEIGHT', mxEhgtSub: 'How high the light strips shoot. More = almost the whole screen.', mxEshpLabel: 'LAUNCH SHARPNESS', mxEshpSub: 'Right: a strip fires instantly, narrow and tall. Left: soft and slow.', mxEthrLabel: 'HIT SENSITIVITY', mxEthrSub: 'Right: strips jump even on a weak beat. Left: only on a very strong one.', mxEintSub: 'How bright the light is.', mxEadv: 'MORE (fine tuning)', mxEreset: 'RESET EDGES TO DEFAULT', mxEdgeCardSub: 'Light along the screen edges dances to the music. Pick a preset first, then adjust HEIGHT, SHARPNESS and SENSITIVITY.',
  mxEcorLabel: 'Corner flares', mxEcorSub: 'A strong beat flashes light in the corners.', mxElinLabel: 'Thin edge line', mxElinSub: 'A faint line along the screen edge that brightens with the bass.'
});
const MX_ES = ['mxEsStrips', 'mxEsGlow', 'mxEsRipple'];
const MX_EPRE = [
  ['mxEp1', {est: 0, ecol: 0, eop: 80, eint: 70, efade: 40, edep: 80, ebas: 80}],
  ['mxEp2', {est: 1, ecol: 0, eop: 100, eint: 110, efade: 85, edep: 100, ebas: 90}],
  ['mxEp3', {est: 0, ecol: 1, eop: 100, eint: 140, efade: 70, edep: 160, ebas: 30}],
  ['mxEp4', {est: 0, ecol: 2, eop: 100, eint: 120, efade: 75, edep: 120, ebas: 60}],
  ['mxEp5', {est: 2, ecol: 3, eop: 100, eint: 100, efade: 50, edep: 110, ebas: 70}],
  ['mxEp6', {est: 1, ecol: 4, eop: 100, eint: 130, efade: 80, edep: 130, ebas: 40}],
  ['mxEp7', {est: 2, ecol: 1, eop: 100, eint: 120, efade: 60, edep: 100, ebas: 70}],
  ['mxEp8', {est: 0, ecol: 5, ehue: 260, eop: 90, eint: 90, efade: 35, edep: 150, ebas: 50}],
  ['mxEp9', {est: 1, ecol: 4, eop: 100, eint: 150, efade: 92, edep: 140, ebas: 95}],
  ['mxEp10', {est: 2, ecol: 5, ehue: 130, eop: 100, eint: 130, efade: 80, edep: 100, ebas: 70}],
  ['mxEp11', {est: 0, ecol: 1, eop: 100, eint: 110, efade: 65, edep: 140, ebas: 20}],
  ['mxEp12', {est: 1, ecol: 3, eop: 85, eint: 100, efade: 55, edep: 120, ebas: 60}]
  ,['mxEp13', {est: 0, ecol: 0, eop: 100, eint: 130, efade: 40, edep: 100, ebas: 70, ehgt: 190, eshp: 100, ethr: 70}]
].map(p => [p[0], Object.assign({ecor: 1, elin: 1, ebl: 1, ehue: 200, ehgt: 100, eshp: 60, ethr: 50}, p[1])]);
const mxEon = M => M.edge !== false;
MX_UI.push(
  {k: 'est', g: 'edge', t: 'seg', l: 'mxEstLabel', o: MX_ES},
  {k: 'ehgt', g: 'edge', t: 'range', l: 'mxEhgtLabel', s: 'mxEhgtSub', min: 30, max: 250, step: 10, f: v => v + '%'},
  {k: 'eshp', g: 'edge', t: 'range', l: 'mxEshpLabel', s: 'mxEshpSub', min: 0, max: 100, step: 5, f: v => v + '%'},
  {k: 'ethr', g: 'edge', t: 'range', l: 'mxEthrLabel', s: 'mxEthrSub', min: 0, max: 100, step: 5, f: v => v + '%'},
  {k: 'eint', g: 'edge', t: 'range', l: 'mxEintLabel', s: 'mxEintSub', min: 20, max: 150, step: 5, f: v => v + '%'},
  {k: 'ecol', g: 'edge', t: 'seg', l: 'mxEcolLabel', o: ['mxEc0', 'mxEc1', 'mxEc2', 'mxEc3', 'mxEc4', 'mxEc5']},
  {k: 'ehue', g: 'edge', t: 'range', l: 'mxHueLabel', min: 0, max: 360, step: 5, f: v => v + '°', show: M => M.ecol === 5},
  {k: 'eop', g: 'edge', adv: 1, t: 'range', l: 'mxEopLabel', min: 10, max: 100, step: 5, f: v => v + '%'},
  {k: 'efade', g: 'edge', adv: 1, t: 'range', l: 'mxEfadeLabel', min: 0, max: 100, step: 5, f: v => v + '%'},
  {k: 'ebas', g: 'edge', adv: 1, t: 'range', l: 'mxEbasLabel', min: 0, max: 100, step: 5, f: v => v + '%', show: M => (M.est | 0) <= 2 || M.est === 4},
  {k: 'edep', g: 'edge', adv: 1, t: 'range', l: 'mxEdepLabel', min: 40, max: 200, step: 10, f: v => v + '%'},
  {k: 'ecor', g: 'edge', adv: 1, t: 'sw', l: 'mxEcorLabel', s: 'mxEcorSub'},
  {k: 'elin', g: 'edge', adv: 1, t: 'sw', l: 'mxElinLabel', s: 'mxElinSub'}
);
function mxBuildLook() {
  const host = $('mxCustom'); if (!host || host.dataset.built) return; host.dataset.built = '1';
  const mk = u => {
    if (u.t === 'seg') return `<div class="ex-field mx-row" data-k="${u.k}"><span data-i18n="${u.l}"></span><div class="seg tw-seg mx-seg">${u.o.map((o, i) => `<button class="mini-btn" type="button" data-v="${i}" data-i18n="${o}"></button>`).join('')}</div></div>`;
    if (u.t === 'range') return `<label class="ex-field mx-row" data-k="${u.k}"><span><span data-i18n="${u.l}"></span> &middot; <span class="mx-val"></span></span><input class="tw-range" type="range" min="${u.min}" max="${u.max}" step="${u.step}">${u.s ? `<small class="mx-hint" data-i18n="${u.s}"></small>` : ''}</label>`;
    return `<div class="switch-row mx-row" data-k="${u.k}"><div class="switch-text"><b data-i18n="${u.l}"></b><small data-i18n="${u.s}"></small></div><button class="switch" type="button" role="switch" aria-checked="false"><i></i></button></div>`;
  };
  const rows = MX_UI.filter(u => !u.g && (u.lv || 1) <= MX_LEVEL).map(mk), erows = MX_UI.filter(u => u.g === 'edge' && !u.adv).map(mk), arows = MX_UI.filter(u => u.g === 'edge' && u.adv).map(mk);
  const pre = MX_LEVEL >= 3 ? `<div class="ex-field mx-row"><span data-i18n="mxPresetLabel"></span><div class="seg tw-seg mx-seg">${MX_PRESETS.map((p, i) => `<button class="mini-btn" type="button" data-pre="${i}" data-i18n="${p[0]}"></button>`).join('')}</div></div>` : '';
  host.innerHTML = `<div class="card-title sp" data-i18n="mxLookTitle"></div>${pre}${rows.join('')}<button class="wide-btn" type="button" data-reset="1" data-i18n="mxReset"></button>`;
  const eh = $('mxEdgeHost');
  if (eh) eh.innerHTML = `<div id="mxEdgeBox"><canvas id="mxPv" class="mx-pv" width="384" height="216"></canvas><div class="ex-field mx-row"><span data-i18n="mxEpreLabel"></span><div class="seg tw-seg mx-seg">${MX_EPRE.map((p, i) => `<button class="mini-btn" type="button" data-epre="${i}" data-i18n="${p[0]}"></button>`).join('')}</div></div>${erows.join('')}<details class="mx-adv"><summary data-i18n="mxEadv"></summary>${arows.join('')}</details><button class="wide-btn" type="button" data-ereset="1" data-i18n="mxEreset"></button></div>`;
  const wire = host => {
  host.addEventListener('click', e => {
    const b = e.target.closest('button'); if (!b) return;
    if (b.dataset.pre !== undefined) { mxChange(M => { Object.assign(M, MX_DEF, MX_PRESETS[+b.dataset.pre][1]); }); return; }
    if (b.dataset.epre !== undefined) { mxChange(M => { Object.assign(M, MX_EPRE[+b.dataset.epre][1]); }); return; }
    if (b.dataset.reset) { mxChange(M => { Object.assign(M, MX_DEF); }); return; }
    if (b.dataset.ereset) { mxChange(M => { MX_UI.filter(u => u.g === 'edge').forEach(u => { M[u.k] = MX_DEF[u.k]; }); }); return; }
    const row = b.closest('.mx-row'); if (!row || !row.dataset.k) return;
    if (b.dataset.v !== undefined) mxChange(M => { M[row.dataset.k] = +b.dataset.v; });
    else if (b.classList.contains('switch')) mxChange(M => { M[row.dataset.k] = M[row.dataset.k] ? 0 : 1; });
  });
  host.addEventListener('input', e => { const inp = e.target, row = inp.closest('.mx-row'); if (row && inp.type === 'range') mxChange(M => { M[row.dataset.k] = Number(inp.value); }); });
  };
  wire(host); if (eh) wire(eh);
}
function mxRenderEditor() {
  if (!$('mxOnT')) return;
  mxBuildLook();
  const M = mxCfg(), sw = (id, on) => { const b = $(id); b.classList.toggle('on', !!on); b.setAttribute('aria-checked', String(!!on)); };
  sw('mxOnT', M.on); const ebx = $('mxEdgeBox'); if (ebx) ebx.style.display = mxEon(M) ? '' : 'none';
  MX_FX.forEach(x => sw(x[0], M[x[1]] !== false));
  document.querySelectorAll('#mxCustom .mx-row[data-k], #mxEdgeHost .mx-row[data-k]').forEach(row => {
    const u = MX_UI.find(x => x.k === row.dataset.k); if (!u) return;
    row.style.display = (u.g !== 'edge' || mxEon(M)) && (!u.show || u.show(M)) ? '' : 'none';
    const val = M[u.k];
    if (u.t === 'seg') row.querySelectorAll('button').forEach((b, i) => b.classList.toggle('active', (u.k === 'style' ? Math.min(MX_MAXSTYLE, val) : val) === i));
    else if (u.t === 'range') { const inp = row.querySelector('input'); if (document.activeElement !== inp) inp.value = val; row.querySelector('.mx-val').textContent = u.f(val); }
    else { const b = row.querySelector('.switch'); b.classList.toggle('on', !!val); b.setAttribute('aria-checked', String(!!val)); }
  });
  if (document.activeElement !== $('mxSens')) $('mxSens').value = M.gain || 60;
  $('mxSensVal').textContent = (M.gain || 60) + '%';
  let st = t('mxStPlay');
  if (!HOST) st = t('mxStNoHost'); else if (!M.on) st = t('mxStOff'); else if (MX.errs > 3) st = t('mxStNoAnswer');
  else if (!MX.got) st = t('mxStWait'); else if (MX.mode === 2) st = t('mxStMeter'); else if (!MX.play) st = t('mxStSilent');
  const el = $('mxStatus'); if (el.textContent !== st) el.textContent = st;
}
function mxChange(fn) { if (SECONDARY) return; fn(state.music); sanitizeMusic(state); save(); mxRenderEditor(); MX.rest = false; MX.sig = {}; MX.sparks.length = 0; }
function mxWire() {
  $('mxOnT').onclick = () => mxChange(M => { M.on = !M.on; });
  MX_FX.forEach(x => { $(x[0]).onclick = () => mxChange(M => { M[x[1]] = M[x[1]] === false; }); });
  $('mxSens').addEventListener('input', () => mxChange(M => { M.gain = Math.min(250, Math.max(20, Math.round(Number($('mxSens').value) / 5) * 5 || 60)); }));
}

(function mxInit() {
  mxBuildLook();
  mxWire();
  new MutationObserver(() => { if ($('editorOverlay').classList.contains('open')) mxRenderEditor(); }).observe($('editorOverlay'), {attributes: true, attributeFilter: ['class']});
  document.querySelectorAll('.editor-tab').forEach(b => b.addEventListener('click', () => setTimeout(mxRenderEditor, 0)));
  const orig = applyTranslations;   // language switch: rebuild the texts of the card too
  applyTranslations = function () { orig(); mxRenderEditor(); };   // eslint-disable-line no-global-assign
  applyTranslations();
  setInterval(() => { if ($('editorOverlay').classList.contains('open')) mxRenderEditor(); }, 1000);   // the status line follows what the program hears
  (function mxPvLoop() { setTimeout(mxPvLoop, $('editorOverlay').classList.contains('open') ? 40 : 400); mxPvFrame(); })();   // part 39: 40 ms only while the editor is open
  if (HOST) { mxPollLoop(); requestAnimationFrame(mxFrame); }
})();
