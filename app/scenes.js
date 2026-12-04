/* YD 3.95: SCENES (free animated wallpapers) and real COMETS.
   - SC = the list of scenes. ORDER = the number saved in the settings (state.scene = number + 1, 0 = none): only append new ones.
   - Every scene = colours (the whole desktop follows them) + a base gradient + a few animated layers made by the functions in LY.
     Only transform / opacity are animated, the number of elements is small, html.yd-paused stops everything while the picture sleeps. */
(function () {
'use strict';
const rgbOf = h => { h = String(h || '#fff').replace('#', ''); if (h.length === 3) h = h.split('').map(c => c + c).join(''); const n = parseInt(h, 16) || 0; return [n >> 16 & 255, n >> 8 & 255, n & 255]; };
const rs = (a, b) => a + Math.random() * (b - a);
const pick = a => a[Math.floor(Math.random() * a.length)];
const mk = (cls, parent, css) => { const e = document.createElement('div'); e.className = cls; if (css) e.style.cssText = css; parent.appendChild(e); return e; };
const f1 = v => v.toFixed(1);

/* ---------- 3.96: canvas layers (a small runner: it draws at a reduced size, stops when the picture sleeps / is still / is removed) ---------- */
function cv(c, draw, o) {
  o = o || {}; const cn = document.createElement('canvas'); cn.className = 'sc-cv'; c.appendChild(cn);
  const ctx = cn.getContext('2d'); if (!ctx) return; const S = {}; let last = 0, W = 0, H = 0;
  S.qm = window.ydPf ? ydPf.sceneQ(1.4) : 1.4;   // Release 1.2: from the OPTIMIZATION tab. 3.99: canvas scenes now draw ~40% sharper; if a scene is slow on this PC the factor drops by itself (never below the old size)
  const fit = () => { const k = c._k || 1, w = (c.clientWidth || innerWidth || 1280) * k, h = (c.clientHeight || innerHeight || 720) * k, q = Math.min(1, Math.min(2200, (o.mw || 1100) * S.qm * 1.25) / w), nw = Math.max(160, Math.round(w * q)), nh = Math.max(90, Math.round(h * q)); if (nw !== W || nh !== H) { W = cn.width = nw; H = cn.height = nh; S.s = null; S.cols = null; } };
  const loop = t => {
    if (!cn.isConnected) return;
    const idle = document.hidden || document.documentElement.classList.contains('yd-paused') || c.classList.contains('still') || (S.n > 30 && window.ydPf && ydPf.still()), fps = window.ydPf ? ydPf.sceneFps(o.fps || 30) : (o.fps || 30);
    if (window.ydPf && ydPf.next) ydPf.next(loop, idle ? 4 : fps); else requestAnimationFrame(loop);
    if (idle || t - last < 600 / fps) return;
    const dt = Math.min(.1, (t - last) / 1000); last = t; S.n = (S.n | 0) + 1;   // a wallpaper put on while the picture is frozen still draws its first seconds
    fit(); const t0 = performance.now(); try { draw(ctx, W, H, dt, S, t / 1000); } catch (_) {}
    const ms = performance.now() - t0; S.ema = S.ema === undefined ? ms : S.ema * .94 + ms * .06;
    if (S.ema > 13 && S.qm > 1) { S.qm = Math.max(1, S.qm - .15); S.ema = 0; }
  };
  requestAnimationFrame(loop);
}
/* 3.99: FINISH = a static film grain (kills the banding of dark gradients) + a soft vignette. One div, no animation, no blend mode = almost free. Switch: wfx.fin (wallfx.js), class html.wfx-nofin hides it. */
let GRAIN = '';
function grainUrl() {
  if (GRAIN) return GRAIN;
  try {
    const n = 192, cn = document.createElement('canvas'); cn.width = cn.height = n; const x = cn.getContext('2d'); if (!x) return '';
    const im = x.createImageData(n, n), d = im.data;
    for (let i = 0; i < d.length; i += 4) { const v = Math.random() < .5 ? 0 : 255, a = Math.random() * 15; d[i] = d[i + 1] = d[i + 2] = v; d[i + 3] = a; }
    x.putImageData(im, 0, 0); GRAIN = 'url(' + cn.toDataURL('image/png') + ')';
  } catch (_) { GRAIN = ''; }
  return GRAIN;
}
function finish(box) {
  const g = grainUrl();
  mk('sc-fin', box, 'background:radial-gradient(ellipse at 50% 46%,transparent 52%,rgba(0,0,0,.34) 100%)' + (g ? ',' + g + ' 0 0/192px 192px' : ''));
}
/* 3.96: the colours of the SKY OF THE DAY: [hour, top, bottom, stars 0-1] */
const SKY = [[0, '#050816', '#0b1a44', 1], [4.5, '#0a1034', '#1b2a66', 1], [6, '#3a3a7a', '#ff9a6a', .45], [7.5, '#5a9ae0', '#ffd6a0', .05], [10, '#3a8fe0', '#a8d4ff', 0], [16, '#3a86d8', '#b0d8ff', 0], [18, '#4a5aa8', '#ff9a5a', .05], [19.5, '#2a2260', '#ff6a50', .35], [21, '#0a1034', '#1b2a66', 1], [24, '#050816', '#0b1a44', 1]];
function skyAt(h) {
  let i = 1; while (i < SKY.length - 1 && SKY[i][0] < h) i++;
  const a = SKY[i - 1], b = SKY[i], f = Math.min(1, Math.max(0, (h - a[0]) / (b[0] - a[0]))), mix = (p, q) => { const A = rgbOf(p), B = rgbOf(q); return A.map((v, k) => Math.round(v + (B[k] - v) * f)).join(','); };
  return {top: mix(a[1], b[1]), bot: mix(a[2], b[2]), st: a[3] + (b[3] - a[3]) * f};
}

/* ---------- the layers ---------- */
const LY = {
  stars(c, o) {   // two sets of dots (one box-shadow each) that blink in turns
    const n = o.n || 60, cols = o.cols || ['#ffffff', '#cfd8ff', '#ffe9b0'];
    for (let k = 0; k < 2; k++) {
      const sh = []; for (let i = 0; i < n / 2; i++) sh.push(`${f1(rs(0, 100))}vw ${f1(rs(0, o.h || 100))}vh 0 ${f1(rs(0, 1.1))}px ${pick(cols)}`);
      mk('sc-st', c, `box-shadow:${sh.join(',')};animation:scTw ${(o.t || 4) + k * 2.3}s ease-in-out ${k * 1.3}s infinite alternate`);
    }
  },
  comets(c, o) {   // REAL comets: a bright head and a long tail fly across the screen, now and then
    const n = o.n || 6, W = innerWidth || 1920, H = innerHeight || 1080, cc = rgbOf(o.c || '#bfe6ff').join(',');
    for (let i = 0; i < n; i++) {
      const ang = (o.ang || 152) + rs(-9, 9), rad = ang * Math.PI / 180, L = Math.max(W, H) * rs(.55, .85) * (o.far || 1);
      const sx = rs(.35, 1.05) * W, sy = rs(-.05, .45) * H, len = rs(o.l0 || 160, o.l1 || 320), th = rs(o.t0 || 2.4, o.t1 || 4), dur = rs(o.d0 || 6, o.d1 || 11);
      mk('sc-cm', c, `--x0:${sx | 0}px;--y0:${sy | 0}px;--x1:${(sx + Math.cos(rad) * L) | 0}px;--y1:${(sy + Math.sin(rad) * L) | 0}px;--a:${f1(ang)}deg;--len:${len | 0}px;--th:${f1(th)}px;--cc:${cc};--d:${f1(dur)}s;--dl:${f1(-rs(0, dur))}s`);
    }
  },
  orbs(c, o) {   // soft glowing circles that float (bokeh)
    const cols = o.cols || ['#7aa8ff'];
    for (let i = 0; i < (o.n || 8); i++) {
      const s = rs(o.s0 || 14, o.s1 || 38);
      mk('sc-orb', c, `left:${f1(rs(-5, 95))}%;top:${f1(rs(-5, 95))}%;width:${f1(s)}vmin;height:${f1(s)}vmin;--oc:${rgbOf(pick(cols)).join(',')};--mx:${f1(rs(-9, 9))}vw;--my:${f1(rs(-9, 9))}vh;--d:${f1(rs(9, 20))}s;--dl:${f1(-rs(0, 12))}s;--o0:${o.o0 || .3};--o1:${o.o1 || .75}`);
    }
  },
  parts(c, o) {   // falling (rain, snow, petals) or rising (embers, bubbles, dust) particles
    const k = o.k, cols = o.cols || ['#ffffff'], fall = k === 'rain' || k === 'snow' || k === 'petal';
    for (let i = 0; i < (o.n || 40); i++) {
      let s, d, sx, r0 = 0, r1 = 0, op = rs(.45, .95), extra = '';
      if (k === 'rain') { s = rs(3, 6); d = rs(.7, 1.4); sx = -10; r0 = r1 = 8; extra = `width:1.5px;height:${f1(s)}vh;`; op = rs(.3, .7); }
      else if (k === 'snow') { s = rs(2, 6); d = rs(8, 18); sx = rs(-8, 8); extra = `width:${f1(s)}px;height:${f1(s)}px;`; }
      else if (k === 'petal') { s = rs(7, 12); d = rs(9, 18); sx = rs(-12, 12); r0 = rs(0, 180); r1 = r0 + rs(180, 540); extra = `width:${f1(s)}px;height:${f1(s * .62)}px;`; }
      else if (k === 'bubble') { s = rs(6, 22); d = rs(8, 18); sx = rs(-4, 4); extra = `width:${f1(s)}px;height:${f1(s)}px;`; op = rs(.35, .8); }
      else { s = rs(1.5, 4); d = rs(k === 'dust' ? 12 : 5, k === 'dust' ? 24 : 11); sx = rs(-6, 6); extra = `width:${f1(s)}px;height:${f1(s)}px;`; }
      mk('sc-p sc-' + k, c, `left:${f1(rs(-4, 104))}vw;top:${fall ? '-8vh' : '108vh'};${extra}--cc:${rgbOf(pick(cols)).join(',')};--d:${f1(d)}s;--dl:${f1(-rs(0, 20))}s;--sx:${f1(sx)}vw;--sy:${fall ? 120 : -120}vh;--r0:${f1(r0)}deg;--r1:${f1(r1)}deg;--op:${f1(op)}`);
    }
  },
  flies(c, o) {   // fireflies
    const cols = o.cols || ['#d6ff7a'];
    for (let i = 0; i < (o.n || 18); i++) mk('sc-ff', c, `left:${f1(rs(2, 98))}%;top:${f1(rs(30, 95))}%;--cc:${rgbOf(pick(cols)).join(',')};--mx:${f1(rs(-8, 8))}vw;--my:${f1(rs(-8, 8))}vh;--d:${f1(rs(8, 16))}s;--b:${f1(rs(2, 5))}s;--dl:${f1(-rs(0, 10))}s`);
  },
  aurora(c, o) {   // wide soft bands
    const cols = o.cols || ['#4dffc3', '#78c8ff', '#b78bff'], A = i => rgbOf(cols[i % cols.length]).join(',');
    for (let i = 0; i < (o.n || 2); i++) mk('sc-band', c, `top:${(o.y || -8) + i * 9}%;background:linear-gradient(100deg,transparent 8%,rgba(${A(i)},.34) 30%,rgba(${A(i + 1)},.24) 50%,rgba(${A(i + 2)},.32) 68%,transparent 90%);--d:${14 + i * 6}s;--dl:${-i * 4}s`);
  },
  waves(c, o) {   // slowly turning big blobs: the surface of water
    const cc = rgbOf((o.cols || ['#2a6fb0'])[0]).join(',');
    for (let i = 0; i < (o.n || 3); i++) mk('sc-wave', c, `top:${(o.y || 76) + i * 5}%;background:rgba(${cc},${f1(.13 + i * .06)});--d:${24 + i * 9}s;animation-direction:${i % 2 ? 'reverse' : 'normal'}`);
  },
  ridge(c, o) {   // mountains / dunes: a jagged silhouette
    const pts = ['0% 100%']; let y = rs(35, 65); const n = o.pts || 24, j = o.j || 14;
    for (let i = 0; i <= n; i++) { y = Math.max(10, Math.min(90, y + rs(-j, j))); pts.push(`${f1(i / n * 100)}% ${f1(y)}%`); }
    pts.push('100% 100%');
    mk('sc-rg', c, `height:${o.h || 30}vh;background:linear-gradient(180deg,${o.c1 || '#0c1426'},${o.c2 || '#050913'});clip-path:polygon(${pts.join(',')})`);
  },
  city(c, o) {   // a skyline with small windows that glow
    const pts = ['0% 100%']; let x = 0;
    while (x < 100) { const w = rs(2.2, 5.5), top = 100 - rs(18, 95) * (o.hh || 1); pts.push(`${f1(x)}% ${f1(top)}%`, `${f1(Math.min(100, x + w))}% ${f1(top)}%`); x += w + rs(0, .4); }
    pts.push('100% 100%');
    const cp = `clip-path:polygon(${pts.join(',')})`;
    mk('sc-rg', c, `height:${o.h || 42}vh;background:linear-gradient(180deg,${o.c1 || '#10152b'},${o.c2 || '#070914'});${cp}`);
    mk('sc-lt', c, `height:${o.h || 42}vh;background:radial-gradient(circle,rgba(${rgbOf(o.lc || '#ffd98a').join(',')},.9) 0 1px,transparent 1.6px) 0 0/${o.gx || 13}px ${o.gy || 17}px;${cp}`);
  },
  body(c, o) {   // a sun, a moon or a planet
    const s = o.s || 18, cc = rgbOf(o.c1 || '#fff').join(',');
    mk('sc-bd', c, `left:${o.x}%;top:${o.y}%;width:${s}vmin;height:${s}vmin;margin:${-s / 2}vmin 0 0 ${-s / 2}vmin;background:radial-gradient(circle at 38% 34%,${o.c1},${o.c2} 62%,${o.c3 || o.c2});box-shadow:0 0 ${f1(s * .25)}vmin rgba(${cc},.5),0 0 ${f1(s * .7)}vmin rgba(${cc},.22)`);
  },
  glow(c, o) {   // big breathing colour clouds: o.g = [[x%, y%, size vmin, colour], ...]
    (o.g || []).forEach(g => mk('sc-gl', c, `left:${g[0]}%;top:${g[1]}%;width:${g[2]}vmin;height:${g[2]}vmin;margin:${-g[2] / 2}vmin 0 0 ${-g[2] / 2}vmin;background:radial-gradient(circle,rgba(${rgbOf(g[3]).join(',')},${o.a || .45}),transparent 62%);--d:${f1(rs(8, 16))}s;--dl:${f1(-rs(0, 8))}s`));
  },
  clouds(c, o) {   // clouds drifting across
    const cc = rgbOf(o.c || '#ffffff').join(',');
    for (let i = 0; i < (o.n || 5); i++) mk('sc-cl', c, `top:${f1(rs(o.y0 || 5, o.y1 || 60))}%;width:${f1(rs(30, 60))}vw;height:${f1(rs(8, 18))}vh;background:radial-gradient(ellipse,rgba(${cc},${o.a || .22}),transparent 68%);--d:${f1(rs(60, 140))}s;--dl:${f1(-rs(0, 100))}s`);
  },
  shapes(c, o) {   // outlined squares and circles that turn and float
    const cc = rgbOf(o.c || '#8fb4ff').join(',');
    for (let i = 0; i < (o.n || 12); i++) { const s = rs(24, 110); mk('sc-sh', c, `left:${f1(rs(0, 96))}%;top:${f1(rs(0, 92))}%;width:${f1(s)}px;height:${f1(s)}px;border-radius:${Math.random() < .4 ? '50%' : '0'};border:1px solid rgba(${cc},${f1(rs(.25, .6))});--d:${f1(rs(18, 46))}s;--dl:${f1(-rs(0, 20))}s`); }
  },
  rays(c, o) {   // sunbeams from the top that sway
    mk('sc-rays', c, `background:repeating-conic-gradient(from 168deg at 50% 0%,rgba(${rgbOf(o.c || '#ffe9a8').join(',')},0) 0 3deg,rgba(${rgbOf(o.c || '#ffe9a8').join(',')},${o.a || .16}) 5deg,rgba(${rgbOf(o.c || '#ffe9a8').join(',')},0) 8deg)`);
  },
  grid(c, o) { mk('sc-grid', c, `background-image:linear-gradient(rgba(${rgbOf(o.c || '#4dc9ff').join(',')},.14) 1px,transparent 1px),linear-gradient(90deg,rgba(${rgbOf(o.c || '#4dc9ff').join(',')},.14) 1px,transparent 1px)`); },
  scan(c, o) { mk('sc-scan', c, `background:linear-gradient(180deg,transparent,rgba(${rgbOf(o.c || '#2dff7a').join(',')},.07) 80%,rgba(${rgbOf(o.c || '#2dff7a').join(',')},.15) 98%,transparent)`); },
  flash(c, o) { mk('sc-flash', c, `background:rgba(${rgbOf(o.c || '#cfe0ff').join(',')},.5);--dl:${f1(-rs(0, 5))}s`); },
  warp(c, o) {   // 3.96 HYPERJUMP: a canvas starfield that flies at you
    const n = o.n || 150, col = rgbOf(o.c || '#9fd0ff').join(',');
    cv(c, (x, W, H, dt, S) => {
      if (!S.s) { S.s = []; for (let i = 0; i < n; i++) S.s.push({x: rs(-1, 1), y: rs(-1, 1), z: rs(.05, 1)}); }
      x.clearRect(0, 0, W, H); const cx = W / 2, cy = H / 2, k = Math.max(W, H) * .31, v = o.v || .32;
      for (const p of S.s) {
        const z0 = p.z + v * dt * 3.2; p.z -= v * dt;
        const x1 = cx + p.x / p.z * k, y1 = cy + p.y / p.z * k;
        if (p.z <= .02 || x1 < -40 || x1 > W + 40 || y1 < -40 || y1 > H + 40) { p.x = rs(-1, 1); p.y = rs(-1, 1); p.z = 1; continue; }
        const x0 = cx + p.x / z0 * k, y0 = cy + p.y / z0 * k, a = Math.min(1, (1 - p.z) * 1.7);
        x.strokeStyle = 'rgba(' + col + ',' + a.toFixed(2) + ')'; x.lineWidth = .6 + (1 - p.z) * 2.2; x.beginPath(); x.moveTo(x0, y0); x.lineTo(x1, y1); x.stroke();
      }
    }, {fps: 40});
  },
  constel(c, o) {   // 3.96 CONSTELLATIONS / NEURAL NET: dots that drift and join with thin lines when they are close
    const n = o.n || 56, col = rgbOf(o.c || '#9db4ff').join(','), D = o.d || .17;
    cv(c, (x, W, H, dt, S) => {
      if (!S.s) { S.s = []; for (let i = 0; i < n; i++) S.s.push({x: rs(0, W), y: rs(0, H), vx: rs(-1, 1) * W * .012, vy: rs(-1, 1) * W * .012, r: rs(1, 2.4)}); }
      x.clearRect(0, 0, W, H); const L = W * D, L2 = L * L;
      for (const p of S.s) { p.x += p.vx * dt; p.y += p.vy * dt; if (p.x < 0 || p.x > W) p.vx *= -1; if (p.y < 0 || p.y > H) p.vy *= -1; }
      x.lineWidth = 1;
      for (let i = 0; i < S.s.length; i++) { const a = S.s[i]; for (let j = i + 1; j < S.s.length; j++) { const b = S.s[j], dx = a.x - b.x, dy = a.y - b.y, d2 = dx * dx + dy * dy; if (d2 < L2) { x.strokeStyle = 'rgba(' + col + ',' + (.55 * (1 - d2 / L2)).toFixed(3) + ')'; x.beginPath(); x.moveTo(a.x, a.y); x.lineTo(b.x, b.y); x.stroke(); } } }
      x.fillStyle = 'rgba(' + col + ',.92)'; for (const p of S.s) { x.beginPath(); x.arc(p.x, p.y, p.r, 0, 6.283); x.fill(); }
    }, {fps: 30});
  },
  coderain(c, o) {   // 3.96 CODE RAIN: columns of falling signs with a fading tail
    const col = rgbOf(o.c || '#2dff7a').join(','), CH = 'ｱｲｳｴｵｶｷｸｹｺｻｼｽｾｿﾀﾁﾂﾃﾄ0123456789ABCDEFZ:.=*+-<>';
    cv(c, (x, W, H, dt, S) => {
      const fs = Math.max(11, Math.round(W / 70));
      if (!S.cols) { S.cols = []; for (let i = 0; i < Math.floor(W / fs); i++) S.cols.push({y: rs(-H, H), v: rs(.5, 1.3), g: -1}); x.clearRect(0, 0, W, H); }
      x.globalCompositeOperation = 'destination-out'; x.fillStyle = 'rgba(0,0,0,' + Math.min(.5, dt * 3.4).toFixed(2) + ')'; x.fillRect(0, 0, W, H); x.globalCompositeOperation = 'source-over';
      x.font = fs + 'px monospace';
      S.cols.forEach((cl, i) => {
        cl.y += cl.v * H * .45 * dt; const gy = Math.floor(cl.y / fs) * fs; if (cl.g === gy) return; cl.g = gy;
        if (cl.y > H + fs * 4 && Math.random() > .94) { cl.y = rs(-H * .4, 0); cl.v = rs(.5, 1.3); }
        x.fillStyle = Math.random() < .12 ? 'rgba(' + col + ',.62)' : 'rgba(' + col + ',.5)';   // 1.3.36: no near-white heads and a lower peak: a falling column under a blurred glass widget showed as a white stripe every few seconds x.fillText(CH[Math.floor(Math.random() * CH.length)], i * fs, gy);
      });
    }, {fps: 24});
  },
  sky(c, o) {   // 3.96 SKY OF THE DAY: the colours, the sun, the moon and the stars follow the real time
    const bg = mk('sc-sky', c), stw = mk('sc-sstars', c); LY.stars(stw, {n: 80, h: 70}); LY.clouds(c, {n: 4, y0: 8, y1: 50, c: '#ffffff', a: .16});
    const sun = mk('sc-sun', c), moon = mk('sc-moon', c); LY.ridge(c, {h: 20, c1: '#0b1230', c2: '#04060f'});
    let tm = 0;
    const place = (e, p) => { if (p < 0 || p > 1) { e.style.opacity = 0; return; } e.style.opacity = Math.min(1, Math.min(p, 1 - p) * 8); e.style.left = f1(8 + 84 * p) + '%'; e.style.top = f1(78 - 62 * Math.sin(Math.PI * p)) + '%'; };
    const upd = () => {
      if (tm && !bg.isConnected) { clearInterval(tm); return; }
      const d = new Date(), h = d.getHours() + d.getMinutes() / 60, k = skyAt(h);
      bg.style.background = 'linear-gradient(180deg,rgb(' + k.top + '),rgb(' + k.bot + '))'; stw.style.opacity = k.st.toFixed(2);
      place(sun, (h - 6) / 12); place(moon, ((h + 6) % 24) / 12);
    };
    upd(); tm = setInterval(upd, 20000);
  },
  mesh(c, o) {   // 3.96 MESH: big soft colour blobs that drift and turn into each other
    (o.cols || ['#ff4fb0', '#4d7bff', '#27e0c0', '#ffb347']).forEach(col => { const s = rs(70, 105), cc = rgbOf(col).join(','); mk('sc-mesh', c, `left:${f1(rs(-10, 80))}%;top:${f1(rs(-10, 80))}%;width:${f1(s)}vmin;height:${f1(s)}vmin;background:radial-gradient(circle,rgba(${cc},${o.a || .55}),rgba(${cc},0) 66%);--mx:${f1(rs(-40, 40))}vw;--my:${f1(rs(-40, 40))}vh;--d:${f1(rs(16, 30))}s;--dl:${f1(-rs(0, 20))}s`); });
  },
  drops(c, o) {   // 3.96 drops on a window glass that stop, wait and slide down
    const cols = o.cols || ['#cfe8ff'];
    for (let i = 0; i < (o.n || 28); i++) { const s = rs(7, 20), d = rs(14, 34); mk('sc-drop', c, `left:${f1(rs(1, 98))}%;top:${f1(rs(-5, 85))}%;width:${f1(s * .72)}px;height:${f1(s)}px;--sy:${f1(rs(8, 34))}vh;--d:${f1(d)}s;--dl:${f1(-rs(0, d))}s;--cc:${rgbOf(pick(cols)).join(',')}`); }
  },
  /* ---------- 3.97 LEGENDARY layers (rewards of the challenges, see challenge.js): one canvas each, 30 fps, they sleep like all the others ---------- */
  lgalaxy(c, o) {   // a spiral galaxy: stars in arms that turn at different speeds (the core faster), a warm core, pink star-forming knots
    const N = o.n || 1700, arms = o.arms || 3, tilt = o.tilt === undefined ? -.38 : o.tilt;
    cv(c, (x, W, H, dt, S) => {
      if (!S.s) { S.s = []; for (let i = 0; i < N; i++) { const r = Math.pow(Math.random(), .62), arm = Math.floor(Math.random() * arms); S.s.push({r, th: arm * 6.2832 / arms + r * 5.2 + (Math.random() + Math.random() - 1) * .55 * (.25 + r), sz: rs(.6, 1.9) * (1.15 - r * .5), pk: Math.random() < .06}); } }
      x.clearRect(0, 0, W, H); const cx = W * (o.x || .5), cy = H * (o.y || .5), R = Math.min(W, H * 1.7) * (o.s || .44), u = Math.max(1, R / 520);
      x.save(); x.translate(cx, cy); x.rotate(tilt); x.scale(1, o.f || .46); x.globalCompositeOperation = 'lighter';
      const g = x.createRadialGradient(0, 0, 0, 0, 0, R * .5); g.addColorStop(0, 'rgba(255,236,190,.95)'); g.addColorStop(.18, 'rgba(255,190,120,.45)'); g.addColorStop(.6, 'rgba(120,150,255,.10)'); g.addColorStop(1, 'rgba(60,80,200,0)');
      x.fillStyle = g; x.beginPath(); x.arc(0, 0, R * .5, 0, 6.2832); x.fill();
      for (const p of S.s) {
        p.th += dt * .12 / (.18 + p.r * 1.25); const rr = p.r * R, k = p.r;
        x.fillStyle = p.pk ? 'rgba(255,122,200,.8)' : 'rgba(' + Math.round(255 - k * 150) + ',' + Math.round(215 - k * 90) + ',' + Math.round(150 + k * 105) + ',' + (.35 + (1 - k) * .5).toFixed(2) + ')';
        x.fillRect(Math.cos(p.th) * rr, Math.sin(p.th) * rr, p.sz * u, p.sz * u);
      }
      x.restore();
    }, {fps: 30, mw: 1000});
  },
  lblackhole(c, o) {   // a black hole: a tilted accretion disc (the side that comes to you is brighter), the far side bent over the top, a photon ring
    cv(c, (x, W, H, dt, S) => {
      if (!S.s) { S.s = []; for (let i = 0; i < (o.n || 1100); i++) S.s.push({r: 1.55 + Math.pow(Math.random(), 1.4) * 4.6, a: Math.random() * 6.2832, z: rs(.7, 1.6)}); }
      x.clearRect(0, 0, W, H); const cx = W * .5, cy = H * .5, q = Math.min(W, H * 1.4) * .075, tl = .24;
      for (const p of S.s) p.a += dt * 4.2 / Math.pow(p.r, 1.5);
      const dot = (p, X, Y, k) => {
        const t = (p.r - 1.55) / 4.6, br = (.5 + .5 * Math.cos(p.a - .6)) * (1 - t * .55) + .12;
        x.fillStyle = 'rgba(255,' + Math.round(245 - t * 150) + ',' + Math.round(210 - t * 190) + ',' + Math.min(1, br * k).toFixed(2) + ')'; x.fillRect(X, Y, p.z * (q / 28), p.z * (q / 28));
      };
      x.globalCompositeOperation = 'lighter';
      for (const p of S.s) if (Math.sin(p.a) < 0) { const rr = p.r * q; dot(p, cx + Math.cos(p.a) * rr, cy + Math.sin(p.a) * rr * tl, .55); const ra = q * (1.25 + (p.r - 1.55) * .3); dot(p, cx + Math.cos(p.a) * ra, cy - Math.abs(Math.sin(p.a)) * ra, .9); }
      x.globalCompositeOperation = 'source-over'; x.fillStyle = '#000'; x.beginPath(); x.arc(cx, cy, q * 1.02, 0, 6.2832); x.fill();
      x.globalCompositeOperation = 'lighter';
      for (const p of S.s) if (Math.sin(p.a) >= 0) { const rr = p.r * q; dot(p, cx + Math.cos(p.a) * rr, cy + Math.sin(p.a) * rr * tl, 1); }
      x.strokeStyle = 'rgba(255,170,90,.16)'; x.lineWidth = q * .22; x.beginPath(); x.arc(cx, cy, q * 1.12, 0, 6.2832); x.stroke();
      x.strokeStyle = 'rgba(255,225,170,.8)'; x.lineWidth = Math.max(1.2, q * .04); x.beginPath(); x.arc(cx, cy, q * 1.09, 0, 6.2832); x.stroke();
    }, {fps: 30, mw: 1000});
  },
  lcrystal(c, o) {   // a prism: a white beam splits into a turning rainbow fan, glass shards drift and turn, the colours slowly travel
    cv(c, (x, W, H, dt, S, t) => {
      if (!S.s) { S.s = []; for (let i = 0; i < 16; i++) S.s.push({x: rs(.05, .95), y: rs(.05, .95), r: rs(.05, .2), a: rs(0, 6.28), va: rs(-.14, .14), h: rs(0, 360), n: pick([3, 4, 5, 6]), dx: rs(-.006, .006), dy: rs(-.004, .004)}); }
      x.clearRect(0, 0, W, H); const m = Math.min(W, H), px = W * .42, py = H * .5, hue0 = (t * 18) % 360; x.globalCompositeOperation = 'lighter';
      const wg = x.createLinearGradient(0, py, px, py); wg.addColorStop(0, 'rgba(255,255,255,0)'); wg.addColorStop(1, 'rgba(255,255,255,.75)'); x.strokeStyle = wg; x.lineWidth = m * .01; x.beginPath(); x.moveTo(0, py + H * .08); x.lineTo(px, py); x.stroke();
      for (let k = 0; k < 7; k++) { const ang = -.46 + k * .15 + Math.sin(t * .4) * .08, ex = px + Math.cos(ang) * W, ey = py + Math.sin(ang) * W, hh = (hue0 + k * 51) % 360, g = x.createLinearGradient(px, py, ex, ey); g.addColorStop(0, 'hsla(' + hh + ',100%,70%,.6)'); g.addColorStop(1, 'hsla(' + hh + ',100%,60%,0)'); x.strokeStyle = g; x.lineWidth = m * .014; x.beginPath(); x.moveTo(px, py); x.lineTo(ex, ey); x.stroke(); }
      for (const s of S.s) {
        s.a += s.va * dt; s.x += s.dx * dt; s.y += s.dy * dt; if (s.x < -.1) s.x = 1.1; if (s.x > 1.1) s.x = -.1; if (s.y < -.1) s.y = 1.1; if (s.y > 1.1) s.y = -.1;
        const hh = (s.h + t * 12) % 360; x.beginPath(); for (let i = 0; i <= s.n; i++) { const a = s.a + i * 6.2832 / s.n, X = s.x * W + Math.cos(a) * s.r * m, Y = s.y * H + Math.sin(a) * s.r * m; i ? x.lineTo(X, Y) : x.moveTo(X, Y); }
        x.fillStyle = 'hsla(' + hh + ',80%,70%,.07)'; x.fill(); x.strokeStyle = 'hsla(' + hh + ',90%,80%,.34)'; x.lineWidth = 1.2; x.stroke();
      }
      const pr = m * .13, a0 = t * .15; x.beginPath(); for (let i = 0; i <= 3; i++) { const a = a0 + i * 2.0944 - 1.5708, X = px + Math.cos(a) * pr, Y = py + Math.sin(a) * pr; i ? x.lineTo(X, Y) : x.moveTo(X, Y); }
      x.fillStyle = 'rgba(210,235,255,.14)'; x.fill(); x.strokeStyle = 'rgba(255,255,255,.75)'; x.lineWidth = 1.6; x.stroke();
    }, {fps: 30});
  },
  lzen(c, o) {   // still water: now and then a drop falls, three rings spread and fade
    cv(c, (x, W, H, dt, S) => {
      if (!S.r) { S.r = []; S.n = 0; }
      x.clearRect(0, 0, W, H); S.n -= dt; if (S.n <= 0) { S.n = rs(.5, 1.6); S.r.push({x: rs(.08, .92) * W, y: rs(.58, .95) * H, t: 0, m: rs(.1, .22) * W}); }
      for (let i = S.r.length - 1; i >= 0; i--) {
        const q = S.r[i]; q.t += dt * .42; if (q.t >= 1) { S.r.splice(i, 1); continue; }
        for (let k = 0; k < 3; k++) { const f = q.t - k * .09; if (f <= 0) continue; const rr = q.m * (1 - Math.pow(1 - f, 2)); x.strokeStyle = 'rgba(190,235,255,' + ((1 - f) * .5).toFixed(3) + ')'; x.lineWidth = 1.4; x.beginPath(); x.ellipse(q.x, q.y, Math.max(.5, rr), Math.max(.2, rr * .3), 0, 0, 6.2832); x.stroke(); }
      }
    }, {fps: 30});
  },
  lstorm(c, o) {   // lightning: branching bolts that flicker and light the whole sky
    const bolt = (x0, y0, y1, out, br) => { let px = x0, py = y0; const pts = [[px, py]]; while (py < y1) { py += rs(14, 34); px += rs(-26, 26); pts.push([px, py]); if (br < 2 && Math.random() < .12) bolt(px, py, py + rs(60, 220), out, br + 1); } out.push(pts); };
    cv(c, (x, W, H, dt, S) => {
      if (!S.b) { S.b = []; S.n = rs(1, 3); }
      x.clearRect(0, 0, W, H); S.n -= dt; if (S.n <= 0) { S.n = rs(2.2, 6.5); const pts = []; bolt(rs(.15, .85) * W, -10, rs(.5, .78) * H, pts, 0); S.b.push({p: pts, t: 0}); }
      let fl = 0;
      for (let i = S.b.length - 1; i >= 0; i--) {
        const b = S.b[i]; b.t += dt; if (b.t > .55) { S.b.splice(i, 1); continue; }
        const a = Math.pow(1 - b.t / .55, 1.6) * (Math.sin(b.t * 60) > -.3 ? 1 : .35); fl = Math.max(fl, a);
        for (const ps of [[9, .16], [3.2, .5], [1.3, 1]]) { x.strokeStyle = 'rgba(205,225,255,' + (ps[1] * a).toFixed(3) + ')'; x.lineWidth = ps[0] * (W / 1100); for (const pts of b.p) { x.beginPath(); pts.forEach((q, k) => k ? x.lineTo(q[0], q[1]) : x.moveTo(q[0], q[1])); x.stroke(); } }
      }
      if (fl > .02) { x.fillStyle = 'rgba(190,210,255,' + (fl * .22).toFixed(3) + ')'; x.fillRect(0, 0, W, H); }
    }, {fps: 30});
  },
  lgold(c, o) {   // gold coins that fall and turn (the edge-on ones flash), a warm glow from below
    cv(c, (x, W, H, dt, S) => {
      if (!S.c) { S.c = []; for (let i = 0; i < (o.n || 60); i++) S.c.push({x: Math.random() * W, y: Math.random() * H, v: rs(.05, .16) * H, r: rs(.011, .03) * Math.min(W, H * 1.6), a: Math.random() * 6.28, va: rs(1.2, 3.4), sw: rs(0, 6.28)}); }
      x.clearRect(0, 0, W, H);
      const g = x.createRadialGradient(W / 2, H * 1.05, 0, W / 2, H * 1.05, H * .9); g.addColorStop(0, 'rgba(255,190,70,.38)'); g.addColorStop(1, 'rgba(255,190,70,0)'); x.fillStyle = g; x.fillRect(0, 0, W, H);
      for (const q of S.c) {
        q.y += q.v * dt; q.a += q.va * dt; q.sw += dt * .8; if (q.y > H + q.r * 2) { q.y = -q.r * 2; q.x = Math.random() * W; }
        const cx = q.x + Math.sin(q.sw) * q.r * 1.2, w = Math.abs(Math.cos(q.a)) * q.r, gg = x.createLinearGradient(cx - w - 1, q.y, cx + w + 1, q.y);
        gg.addColorStop(0, '#9a6410'); gg.addColorStop(.45, Math.cos(q.a) > 0 ? '#ffe27a' : '#d9a233'); gg.addColorStop(1, '#8a560c'); x.fillStyle = gg; x.beginPath(); x.ellipse(cx, q.y, Math.max(.6, w), q.r, 0, 0, 6.2832); x.fill(); x.strokeStyle = 'rgba(255,240,170,.7)'; x.lineWidth = 1; x.stroke();
        if (w < q.r * .12) { x.strokeStyle = 'rgba(255,250,220,.9)'; x.lineWidth = 1.2; x.beginPath(); x.moveTo(cx - q.r * 1.6, q.y); x.lineTo(cx + q.r * 1.6, q.y); x.moveTo(cx, q.y - q.r * 1.6); x.lineTo(cx, q.y + q.r * 1.6); x.stroke(); }
      }
    }, {fps: 30});
  },
  lnova(c, o) {   // a supernova in a 15 s loop: a star collapses, a white flash, a shock ring, a pink-blue cloud and 300 sparks fly out
    cv(c, (x, W, H, dt, S, t) => {
      if (!S.q) S.q = {t: 0, d: [], b: 0};
      const Q = S.q; Q.t += dt; const D = 15, p = Q.t / D, cx = W * .5, cy = H * .5, m = Math.max(W, H);
      if (Q.t >= D) { Q.t = 0; Q.d = []; Q.b = 0; }
      x.clearRect(0, 0, W, H); x.globalCompositeOperation = 'lighter';
      if (p < .3) {
        const k = p / .3, r = m * (.03 - .018 * k) * (1 + .12 * Math.sin(t * (6 + k * 30))), g = x.createRadialGradient(cx, cy, 0, cx, cy, r * 6); g.addColorStop(0, 'rgba(255,255,255,1)'); g.addColorStop(.25, 'rgba(160,200,255,.55)'); g.addColorStop(1, 'rgba(80,120,255,0)'); x.fillStyle = g; x.beginPath(); x.arc(cx, cy, r * 6, 0, 6.2832); x.fill();
      } else {
        if (!Q.b) { Q.b = 1; for (let i = 0; i < 300; i++) Q.d.push({a: Math.random() * 6.2832, sp: Math.pow(Math.random(), .5) * m * .5, h: Math.random() < .5 ? rs(320, 360) : rs(190, 230)}); }
        const k = (p - .3) / .7, e = 1 - Math.pow(1 - k, 2.6), R = m * .62 * e;
        if (k < .08) { x.fillStyle = 'rgba(255,255,255,' + ((1 - k / .08) * .85).toFixed(3) + ')'; x.fillRect(0, 0, W, H); }
        x.lineWidth = m * .012 * (1 - k) + 1; x.strokeStyle = 'rgba(200,225,255,' + (.8 * (1 - k)).toFixed(3) + ')'; x.beginPath(); x.arc(cx, cy, R, 0, 6.2832); x.stroke();
        const ng = x.createRadialGradient(cx, cy, R * .2, cx, cy, Math.max(2, R)); ng.addColorStop(0, 'rgba(255,120,200,0)'); ng.addColorStop(.8, 'rgba(255,110,190,' + (.22 * (1 - k)).toFixed(3) + ')'); ng.addColorStop(1, 'rgba(90,140,255,0)'); x.fillStyle = ng; x.beginPath(); x.arc(cx, cy, Math.max(2, R), 0, 6.2832); x.fill();
        for (const d of Q.d) { const rr = d.sp * e; x.fillStyle = 'hsla(' + d.h + ',100%,75%,' + (.9 * (1 - k)).toFixed(3) + ')'; x.fillRect(cx + Math.cos(d.a) * rr, cy + Math.sin(d.a) * rr, 2, 2); }
        const g = x.createRadialGradient(cx, cy, 0, cx, cy, m * .12); g.addColorStop(0, 'rgba(255,255,255,' + (.8 * (1 - k)).toFixed(3) + ')'); g.addColorStop(1, 'rgba(120,160,255,0)'); x.fillStyle = g; x.beginPath(); x.arc(cx, cy, m * .12, 0, 6.2832); x.fill();
      }
    }, {fps: 30});
  },
  lomega(c, o) {   // sacred geometry: eight nested polygons turn in turns, the colours travel, dashed rings and 140 sparks circle around the glowing core
    cv(c, (x, W, H, dt, S, t) => {
      if (!S.p) { S.p = []; for (let i = 0; i < 140; i++) S.p.push({a: Math.random() * 6.2832, r: rs(.18, .52), v: rs(.05, .3) * (Math.random() < .5 ? -1 : 1), s: rs(1, 2.4)}); }
      x.clearRect(0, 0, W, H); x.globalCompositeOperation = 'lighter'; const cx = W / 2, cy = H / 2, m = Math.min(W, H), hu = (t * 14) % 360;
      for (let k = 0; k < 8; k++) {
        const n = 3 + k % 5 + (k > 4 ? 2 : 0), r = m * (.10 + k * .052), rot = t * (.07 + k * .02) * (k % 2 ? -1 : 1);
        x.strokeStyle = 'hsla(' + ((hu + k * 38) % 360) + ',95%,68%,' + (.62 - k * .04).toFixed(2) + ')'; x.lineWidth = 1.4; x.beginPath();
        for (let i = 0; i <= n; i++) { const a = rot + i * 6.2832 / n; i ? x.lineTo(cx + Math.cos(a) * r, cy + Math.sin(a) * r) : x.moveTo(cx + Math.cos(a) * r, cy + Math.sin(a) * r); } x.stroke();
      }
      x.lineWidth = 1.6; for (let k = 0; k < 3; k++) { x.setLineDash([m * .02, m * .03]); x.lineDashOffset = -t * (14 + k * 9) * (k % 2 ? -1 : 1); x.strokeStyle = 'hsla(' + ((hu + 180 + k * 40) % 360) + ',95%,70%,.45)'; x.beginPath(); x.arc(cx, cy, m * (.5 - k * .035), 0, 6.2832); x.stroke(); } x.setLineDash([]);
      const g = x.createRadialGradient(cx, cy, 0, cx, cy, m * .14); g.addColorStop(0, 'rgba(255,255,255,.9)'); g.addColorStop(.3, 'hsla(' + hu + ',100%,70%,.45)'); g.addColorStop(1, 'hsla(' + hu + ',100%,60%,0)'); x.fillStyle = g; x.beginPath(); x.arc(cx, cy, m * .14, 0, 6.2832); x.fill();
      for (const p of S.p) { p.a += p.v * dt; x.fillStyle = 'hsla(' + ((hu + p.r * 400) % 360) + ',100%,78%,.85)'; x.fillRect(cx + Math.cos(p.a) * p.r * m, cy + Math.sin(p.a) * p.r * m * .98, p.s, p.s); }
    }, {fps: 30});
  },
  /* ---------- 3.98: more LEGENDARY layers (coins) and the MYTHIC ones (the best of all) ---------- */
  lwarp(c, o) {   // a jump to hyperspace: 240 stars stretch into long coloured streaks out of the centre, the speed breathes
    cv(c, (x, W, H, dt, S, t) => {
      if (!S.s) { S.s = []; for (let i = 0; i < (o.n || 240); i++) S.s.push({a: Math.random() * 6.2832, z: Math.random() * .98 + .02, h: rs(185, 300), w: rs(.6, 1.6)}); }
      x.clearRect(0, 0, W, H); x.globalCompositeOperation = 'lighter'; x.lineCap = 'round';
      const cx = W / 2, cy = H / 2, m = Math.hypot(W, H) / 2, sp = .55 + .25 * Math.sin(t * .4);
      const g = x.createRadialGradient(cx, cy, 0, cx, cy, m * .35); g.addColorStop(0, 'rgba(200,225,255,.35)'); g.addColorStop(.4, 'rgba(90,120,255,.12)'); g.addColorStop(1, 'rgba(60,40,200,0)'); x.fillStyle = g; x.fillRect(0, 0, W, H);
      for (const p of S.s) {
        p.z -= dt * sp * (.3 + (1 - p.z)); if (p.z < .02) { p.z = 1; p.a = Math.random() * 6.2832; }
        const r1 = m * .03 / p.z, r2 = m * .03 / Math.min(1.2, p.z + sp * .09 * (1.2 - p.z)), ca = Math.cos(p.a), sa = Math.sin(p.a), al = Math.min(1, (1 - p.z) * 1.4);
        x.strokeStyle = 'hsla(' + Math.round(p.h) + ',100%,' + Math.round(62 + 30 * (1 - p.z)) + '%,' + al.toFixed(2) + ')'; x.lineWidth = p.w * (.4 + (1 - p.z) * 2.2);
        x.beginPath(); x.moveTo(cx + ca * r2, cy + sa * r2); x.lineTo(cx + ca * r1, cy + sa * r1); x.stroke();
      }
    }, {fps: 30, mw: 1000});
  },
  laurora(c, o) {   // the northern lights: four tall curtains of light that wave, glow and change brightness along their length
    cv(c, (x, W, H, dt, S, t) => {
      x.clearRect(0, 0, W, H); x.globalCompositeOperation = 'lighter';
      const cols = o.cols || [[80, 255, 170], [90, 160, 255], [190, 100, 255], [60, 255, 230]], step = Math.max(3, Math.round(W / 220));
      cols.forEach((col, k) => {
        const base = H * (.2 + k * .07), amp = H * (.07 + k * .015), h = H * (.38 + k * .04), cs = col.join(',');
        const g = x.createLinearGradient(0, 0, 0, h); g.addColorStop(0, 'rgba(' + cs + ',0)'); g.addColorStop(.16, 'rgba(' + cs + ',.6)'); g.addColorStop(.5, 'rgba(' + cs + ',.18)'); g.addColorStop(1, 'rgba(' + cs + ',0)'); x.fillStyle = g;
        for (let px = 0; px < W; px += step) {
          const u = px / W, y = base + Math.sin(u * 5.1 + t * .23 + k * 1.7) * amp + Math.sin(u * 11 - t * .37 + k) * amp * .35;
          x.globalAlpha = (.3 + .7 * Math.pow(Math.max(0, Math.sin(u * 7.3 + t * .5 + k * 2.1) * .5 + .5), 1.6)) * .8;
          x.save(); x.translate(px, y); x.fillRect(0, 0, step + 1, h); x.restore();
        }
      });
      x.globalAlpha = 1;
    }, {fps: 24, mw: 900});
  },
  lfire(c, o) {   // a fire storm: 160 embers rise and sway, cooling from white-yellow to red, over a flickering glow from below
    const nw = first => ({x: Math.random(), y: first ? Math.random() * 1.1 : 1.05, v: rs(.08, .3), sw: rs(.3, 1.2), ph: Math.random() * 6.28, s: rs(1, 3.2)});
    cv(c, (x, W, H, dt, S, t) => {
      if (!S.e) { S.e = []; for (let i = 0; i < (o.n || 160); i++) S.e.push(nw(true)); }
      x.clearRect(0, 0, W, H); x.globalCompositeOperation = 'lighter';
      const fl = .42 + .1 * Math.sin(t * 3) + .06 * Math.sin(t * 7.3), g = x.createRadialGradient(W / 2, H * 1.05, 0, W / 2, H * 1.05, H * .95);
      g.addColorStop(0, 'rgba(255,150,50,' + fl.toFixed(2) + ')'); g.addColorStop(.4, 'rgba(210,60,10,' + (fl * .5).toFixed(2) + ')'); g.addColorStop(1, 'rgba(90,10,0,0)'); x.fillStyle = g; x.fillRect(0, 0, W, H);
      const u = Math.max(1, W / 900);
      for (let i = 0; i < S.e.length; i++) {
        const e = S.e[i]; e.y -= e.v * dt; e.x += Math.sin(t * e.sw + e.ph) * dt * .03; if (e.y < -.05) S.e[i] = nw(false);
        const k = Math.min(1, Math.max(0, e.y)), al = Math.min(1, e.y * 3 + .1) * (.4 + .6 * k);
        x.fillStyle = 'hsla(' + Math.round(14 + (1 - k) * 36) + ',100%,' + Math.round(48 + (1 - k) * 28) + '%,' + al.toFixed(2) + ')';
        const s = e.s * (.6 + k * .9) * u; x.fillRect(e.x * W, e.y * H, s, s);
      }
    }, {fps: 30, mw: 1000});
  },
  mquasar(c, o) {   // MYTHIC: a quasar: two long jets of light shoot out of a hot tilted disc around a black core with a bright photon ring
    cv(c, (x, W, H, dt, S, t) => {
      if (!S.d) { S.d = []; for (let i = 0; i < 900; i++) S.d.push({r: 1.4 + Math.pow(Math.random(), 1.5) * 4.2, a: Math.random() * 6.2832, z: rs(.6, 1.5)}); S.j = []; for (let i = 0; i < 190; i++) S.j.push({y: Math.random(), s: i % 2 ? -1 : 1, o: rs(-1, 1), v: rs(.12, .38)}); }
      x.clearRect(0, 0, W, H); x.globalCompositeOperation = 'lighter';
      const cx = W / 2, cy = H / 2, q = Math.min(W, H * 1.5) * .06, tl = .22, L = H * .52, pulse = 1 + .06 * Math.sin(t * 2.3);
      x.save(); x.translate(cx, cy); x.rotate(-.18);
      [-1, 1].forEach(sd => {
        const g = x.createLinearGradient(0, 0, 0, sd * L); g.addColorStop(0, 'rgba(190,215,255,.6)'); g.addColorStop(.35, 'rgba(120,110,255,.22)'); g.addColorStop(1, 'rgba(200,80,255,0)');
        x.fillStyle = g; x.beginPath(); x.moveTo(-q * .3, 0); x.lineTo(-q * 2.2, sd * L); x.lineTo(q * 2.2, sd * L); x.lineTo(q * .3, 0); x.closePath(); x.fill();
      });
      for (const p of S.j) {
        p.y += p.v * dt * .35; if (p.y > 1) { p.y = 0; p.o = rs(-1, 1); }
        x.fillStyle = 'hsla(' + Math.round(205 + p.y * 110) + ',100%,78%,' + ((1 - p.y) * .9).toFixed(2) + ')'; x.fillRect(q * (.3 + p.y * 1.9) * p.o, p.s * p.y * L, 2.2, 2.2);
      }
      for (const p of S.d) {
        p.a += dt * 3.6 / Math.pow(p.r, 1.5); const heat = 1 - (p.r - 1.4) / 4.2, k = .5 + .5 * Math.cos(p.a), sz = p.z * (1 + heat) * Math.max(1, q / 36);
        x.fillStyle = 'rgba(255,' + Math.round(140 + heat * 110) + ',' + Math.round(50 + heat * 170) + ',' + (.3 + .65 * heat * k).toFixed(2) + ')'; x.fillRect(Math.cos(p.a) * p.r * q, Math.sin(p.a) * p.r * q * tl, sz, sz);
      }
      x.globalCompositeOperation = 'source-over'; x.fillStyle = 'rgba(0,0,4,.94)'; x.beginPath(); x.arc(0, 0, q * 1.22, 0, 6.2832); x.fill();
      x.globalCompositeOperation = 'lighter'; const rg = x.createRadialGradient(0, 0, q * 1.1, 0, 0, q * 2.6 * pulse); rg.addColorStop(0, 'rgba(255,235,200,.75)'); rg.addColorStop(.25, 'rgba(255,150,90,.25)'); rg.addColorStop(1, 'rgba(120,80,255,0)'); x.fillStyle = rg; x.beginPath(); x.arc(0, 0, q * 2.6 * pulse, 0, 6.2832); x.fill();
      x.restore();
    }, {fps: 30, mw: 1000});
  },
  mmandala(c, o) {   // MYTHIC: a 12-fold living mandala: seven rings of petals turn in turns, the colours travel, three rings of glowing beads circle around
    cv(c, (x, W, H, dt, S, t) => {
      x.clearRect(0, 0, W, H); x.globalCompositeOperation = 'lighter';
      const m = Math.min(W, H), N = 12, hu = (t * 18) % 360; x.save(); x.translate(W / 2, H / 2);
      const cg = x.createRadialGradient(0, 0, 0, 0, 0, m * .26); cg.addColorStop(0, 'rgba(255,255,255,.55)'); cg.addColorStop(.35, 'hsla(' + Math.round(hu) + ',100%,65%,.25)'); cg.addColorStop(1, 'hsla(' + Math.round(hu) + ',100%,55%,0)'); x.fillStyle = cg; x.beginPath(); x.arc(0, 0, m * .26, 0, 6.2832); x.fill();
      for (let L = 0; L < 7; L++) {
        const R = m * (.07 + L * .065), pt = m * (.05 + L * .012), rot = t * (.06 + L * .015) * (L % 2 ? -1 : 1), br = .5 + .5 * Math.sin(t * .7 + L * .9);
        x.strokeStyle = 'hsla(' + Math.round((hu + L * 34) % 360) + ',95%,' + Math.round(58 + br * 14) + '%,' + (.55 - L * .03).toFixed(2) + ')'; x.lineWidth = 1.3;
        for (let i = 0; i < N; i++) {
          x.save(); x.rotate(rot + i * 6.2832 / N); x.translate(R, 0); x.beginPath(); x.moveTo(0, 0);
          x.bezierCurveTo(pt * .6, -pt * .9, pt * 1.6, -pt * .5, pt * 1.9, 0); x.bezierCurveTo(pt * 1.6, pt * .5, pt * .6, pt * .9, 0, 0); x.stroke(); x.restore();
        }
      }
      for (let k = 0; k < 3; k++) {
        const rr = m * (.2 + k * .09), n = 24 + k * 12;
        for (let i = 0; i < n; i++) { const a = t * (.25 + k * .1) * (k % 2 ? -1 : 1) + i * 6.2832 / n; x.fillStyle = 'hsla(' + Math.round((hu + i * 8 + k * 60) % 360) + ',100%,76%,.85)'; x.beginPath(); x.arc(Math.cos(a) * rr, Math.sin(a) * rr, 2 + 1.5 * Math.sin(t * 2 + i), 0, 6.2832); x.fill(); }
      }
      x.restore();
    }, {fps: 30, mw: 1000});
  },
  mtunnel(c, o) {   // MYTHIC: a tunnel through time: 30 twisting hexagon rings fly at you, the colour changes with the depth, sparks stream past
    cv(c, (x, W, H, dt, S, t) => {
      if (!S.p) { S.p = []; for (let i = 0; i < 140; i++) S.p.push({a: Math.random() * 6.2832, z: Math.random() * .95 + .05, h: rs(0, 360)}); }
      x.clearRect(0, 0, W, H); x.globalCompositeOperation = 'lighter'; x.lineJoin = 'round';
      const cx = W / 2, cy = H / 2, m = Math.hypot(W, H) / 2, K = 30, ph = (t * .35) % 1, hu = (t * 20) % 360;
      const g = x.createRadialGradient(cx, cy, 0, cx, cy, m * .3); g.addColorStop(0, 'rgba(255,255,255,.5)'); g.addColorStop(.3, 'hsla(' + Math.round(hu + 200) + ',100%,60%,.22)'); g.addColorStop(1, 'rgba(20,40,160,0)'); x.fillStyle = g; x.fillRect(0, 0, W, H);
      for (let k = K - 1; k >= 0; k--) {
        const z = (k + 1 - ph) / K, r = m * .035 / Math.pow(z, 1.1), al = Math.min(1, z * 25) * Math.pow(Math.max(0, 1 - z), .8) * .9, rot = t * .15 + z * 2.2;
        x.strokeStyle = 'hsla(' + Math.round((hu + z * 260) % 360) + ',100%,66%,' + al.toFixed(2) + ')'; x.lineWidth = Math.min(6, 1 + .05 / z * 1.2); x.beginPath();
        for (let i = 0; i <= 6; i++) { const a = rot + i * 1.0472; i ? x.lineTo(cx + Math.cos(a) * r, cy + Math.sin(a) * r) : x.moveTo(cx + Math.cos(a) * r, cy + Math.sin(a) * r); } x.stroke();
      }
      for (const p of S.p) {
        p.z -= dt * .35 * (.5 + (1 - p.z)); if (p.z < .04) { p.z = 1; p.a = Math.random() * 6.2832; }
        const r = m * .035 / p.z, s = 1 + (1 - p.z) * 2.2; x.fillStyle = 'hsla(' + Math.round((p.h + hu) % 360) + ',100%,80%,' + Math.min(1, (1 - p.z) * 1.3).toFixed(2) + ')'; x.fillRect(cx + Math.cos(p.a) * r, cy + Math.sin(p.a) * r, s, s);
      }
    }, {fps: 30, mw: 1000});
  },
  /* ---------- 3.98b: TEN more wallpapers (6 legendary + 4 mythic, all for COINS) ---------- */
  lsun(c, o) {   // LEGENDARY: a total solar eclipse: a black disc, a huge corona, 72 breathing rays, flaring prominence arcs
    cv(c, (x, W, H, dt, S, t) => {
      x.clearRect(0, 0, W, H); x.globalCompositeOperation = 'lighter';
      const cx = W * .5, cy = H * .5, R = Math.min(W, H) * .2;
      const g = x.createRadialGradient(cx, cy, R * .9, cx, cy, R * 4.4); g.addColorStop(0, 'rgba(255,210,120,.85)'); g.addColorStop(.18, 'rgba(255,140,50,.38)'); g.addColorStop(.5, 'rgba(190,60,20,.13)'); g.addColorStop(1, 'rgba(120,20,0,0)'); x.fillStyle = g; x.fillRect(0, 0, W, H);
      x.lineCap = 'round';
      for (let k = 0; k < 72; k++) {
        const a = k * 6.2832 / 72 + t * .02 * (k % 2 ? 1 : -1), br = .5 + .5 * Math.sin(k * 12.9898 + t * (.3 + (k % 5) * .07)), len = R * (1.2 + 1.8 * br * br);
        const x0 = cx + Math.cos(a) * R, y0 = cy + Math.sin(a) * R, x1 = cx + Math.cos(a) * (R + len), y1 = cy + Math.sin(a) * (R + len);
        const gg = x.createLinearGradient(x0, y0, x1, y1); gg.addColorStop(0, 'rgba(255,225,150,.5)'); gg.addColorStop(1, 'rgba(255,120,40,0)');
        x.strokeStyle = gg; x.lineWidth = Math.max(1, R * (.05 + (k % 3) * .03)); x.beginPath(); x.moveTo(x0, y0); x.lineTo(x1, y1); x.stroke();
      }
      for (let k = 0; k < 7; k++) {
        const a0 = k * .9 + t * .05, ph = Math.sin(t * (.4 + k * .13) + k * 2) * .5 + .5, h = R * (.25 + .45 * ph), a1 = a0 + .28 + ph * .12, am = (a0 + a1) / 2;
        x.strokeStyle = 'rgba(255,' + Math.round(90 + ph * 60) + ',50,' + (.35 + .4 * ph).toFixed(2) + ')'; x.lineWidth = Math.max(1.5, R * .035);
        x.beginPath(); x.moveTo(cx + Math.cos(a0) * R, cy + Math.sin(a0) * R); x.quadraticCurveTo(cx + Math.cos(am) * (R + h * 1.9), cy + Math.sin(am) * (R + h * 1.9), cx + Math.cos(a1) * R, cy + Math.sin(a1) * R); x.stroke();
      }
      x.globalCompositeOperation = 'source-over'; x.fillStyle = '#000'; x.beginPath(); x.arc(cx, cy, R, 0, 6.2832); x.fill();
      x.globalCompositeOperation = 'lighter'; x.strokeStyle = 'rgba(255,235,190,.85)'; x.lineWidth = Math.max(1, R * .02); x.beginPath(); x.arc(cx, cy, R * 1.005, 0, 6.2832); x.stroke();
    }, {fps: 30, mw: 1000});
  },
  lsaturn(c, o) {   // LEGENDARY: a ringed planet with drifting cloud bands, a banded ring with a gap, three moons that pass in front of and behind it
    const BANDS = ['#d9b784', '#c79d62', '#e6cfa0', '#b98a52', '#dcc08c', '#a97b48', '#e2c690', '#c4955a', '#d6b27a', '#b78549', '#e4cc9a', '#c39055'];
    cv(c, (x, W, H, dt, S, t) => {
      x.clearRect(0, 0, W, H);
      const cx = W * .5, cy = H * .52, R = Math.min(W, H) * .2, tilt = -.36, fl = .27;
      const ring = half => {
        x.save(); x.translate(cx, cy); x.rotate(tilt); x.scale(1, fl);
        for (let r = 1.32; r < 2.45; r += .018) {
          if (r > 1.92 && r < 2.0) continue;
          const al = (.12 + .5 * Math.abs(Math.sin(r * 31))) * (r < 1.6 ? .6 : 1) * (r > 2.25 ? .5 : 1);
          x.strokeStyle = 'rgba(' + Math.round(225 - (r - 1.3) * 40) + ',' + Math.round(200 - (r - 1.3) * 45) + ',' + Math.round(150 - (r - 1.3) * 30) + ',' + al.toFixed(2) + ')'; x.lineWidth = Math.max(1, R * .02 / fl * .8);
          x.beginPath(); x.arc(0, 0, R * r, half ? 0 : Math.PI, half ? Math.PI : 6.2832); x.stroke();
        }
        x.restore();
      };
      const moons = [[1.9, .17, 0, 6], [2.6, .11, 2.1, 4], [3.3, .07, 4.2, 5]], mp = (m, sgn) => {
        const a = t * m[1] + m[2]; if ((Math.sin(a) > 0) !== sgn) return;
        const px = Math.cos(a) * R * m[0], py = Math.sin(a) * R * m[0] * fl, c1 = Math.cos(tilt), s1 = Math.sin(tilt), X = cx + px * c1 - py * s1, Y = cy + px * s1 + py * c1, rr = Math.max(2, R * m[3] * .012);
        x.fillStyle = '#cfd6e2'; x.beginPath(); x.arc(X, Y, rr, 0, 6.2832); x.fill();
      };
      ring(false); moons.forEach(m => mp(m, false));
      x.save(); x.beginPath(); x.arc(cx, cy, R, 0, 6.2832); x.clip();
      BANDS.forEach((col, i) => { const y0 = cy - R + i * R * 2 / BANDS.length + Math.sin(t * .1 + i) * R * .02; x.fillStyle = col; x.fillRect(cx - R, y0, R * 2, R * 2 / BANDS.length + 1); });
      const sh = x.createRadialGradient(cx - R * .45, cy - R * .45, R * .1, cx, cy, R * 1.05); sh.addColorStop(0, 'rgba(255,240,210,.18)'); sh.addColorStop(.55, 'rgba(0,0,0,.05)'); sh.addColorStop(1, 'rgba(0,0,0,.85)'); x.fillStyle = sh; x.fillRect(cx - R, cy - R, R * 2, R * 2);
      x.restore();
      ring(true); moons.forEach(m => mp(m, true));
    }, {fps: 24, mw: 1000});
  },
  lsynth(c, o) {   // LEGENDARY: a retro-future sunset: a striped sun, mountains, a neon grid road that flies towards you
    cv(c, (x, W, H, dt, S, t) => {
      x.clearRect(0, 0, W, H); const cx = W / 2, hy = H * .6, R = H * .26;
      let g = x.createLinearGradient(0, hy - R * 2, 0, hy); g.addColorStop(0, '#ffe45a'); g.addColorStop(.5, '#ff6aa8'); g.addColorStop(1, '#b44dff'); x.fillStyle = g; x.beginPath(); x.arc(cx, hy - R * .15, R, 0, 6.2832); x.fill();
      x.globalCompositeOperation = 'destination-out'; x.fillStyle = '#000';
      for (let i = 0; i < 8; i++) { const k = ((i + t * .12) % 8) / 8, y = hy - R * 1.1 + k * R * 1.1, h = R * (.015 + k * .09); x.fillRect(cx - R, y, R * 2, h); }
      x.globalCompositeOperation = 'source-over';
      x.fillStyle = '#12052a'; x.beginPath(); x.moveTo(0, hy);
      for (let i = 0; i <= 40; i++) { const u = i / 40, side = Math.abs(u - .5) * 2, hh = Math.max(0, (side - .3)) * H * .28 * (.6 + .4 * Math.sin(i * 7.3) * Math.sin(i * 2.1)); x.lineTo(u * W, hy - hh); }
      x.lineTo(W, hy); x.closePath(); x.fill();
      g = x.createLinearGradient(0, hy, 0, H); g.addColorStop(0, '#2a0a52'); g.addColorStop(1, '#0a0220'); x.fillStyle = g; x.fillRect(0, hy, W, H - hy);
      x.globalCompositeOperation = 'lighter'; x.lineWidth = Math.max(1, W / 700);
      for (let k = 0; k < 14; k++) { const z = ((k + t * .7) % 14) / 14, y = hy + (H - hy) * z * z; x.strokeStyle = 'rgba(255,70,200,' + (.15 + z * .7).toFixed(2) + ')'; x.beginPath(); x.moveTo(0, y); x.lineTo(W, y); x.stroke(); }
      for (let i = -14; i <= 14; i++) { x.strokeStyle = 'rgba(70,220,255,' + (.55 - Math.abs(i) * .02).toFixed(2) + ')'; x.beginPath(); x.moveTo(cx + i * W * .012, hy); x.lineTo(cx + i * W * .15, H); x.stroke(); }
      g = x.createLinearGradient(0, hy - 6, 0, hy + 12); g.addColorStop(0, 'rgba(255,90,200,0)'); g.addColorStop(.5, 'rgba(255,120,220,.55)'); g.addColorStop(1, 'rgba(255,90,200,0)'); x.fillStyle = g; x.fillRect(0, hy - 6, W, 18);
    }, {fps: 30, mw: 1000});
  },
  lsnow(c, o) {   // LEGENDARY: a blizzard: 420 flakes in three depths, gusts of wind that come and go, drifting fog
    cv(c, (x, W, H, dt, S, t) => {
      if (!S.s) { S.s = []; for (let i = 0; i < (o.n || 420); i++) S.s.push({x: Math.random(), y: Math.random(), z: Math.pow(Math.random(), 1.6), ph: Math.random() * 6.28}); }
      x.clearRect(0, 0, W, H);
      const wind = Math.sin(t * .23) * .5 + Math.sin(t * .61) * .25 + .35, u = Math.max(1, W / 900);
      for (let k = 0; k < 3; k++) { const fx = ((t * (.01 + k * .008) * (wind > 0 ? 1 : -1) + k * .33) % 1 + 1) % 1, g = x.createLinearGradient((fx - .5) * W, 0, (fx + .5) * W, 0); g.addColorStop(0, 'rgba(210,225,245,0)'); g.addColorStop(.5, 'rgba(210,225,245,' + (.07 + Math.abs(wind) * .08).toFixed(2) + ')'); g.addColorStop(1, 'rgba(210,225,245,0)'); x.fillStyle = g; x.fillRect(0, H * (.2 + k * .25), W, H * .4); }
      x.fillStyle = '#fff';
      for (const p of S.s) {
        p.y += dt * (.07 + p.z * .22); p.x += dt * (wind * (.04 + p.z * .22) + Math.sin(t * .8 + p.ph) * .01);
        if (p.y > 1.02) { p.y = -.02; p.x = Math.random(); } if (p.x > 1.02) p.x = -.02; else if (p.x < -.02) p.x = 1.02;
        const s = (.8 + p.z * 3.2) * u; x.globalAlpha = .35 + p.z * .6;
        if (s < 1.6) x.fillRect(p.x * W, p.y * H, s, s); else { x.beginPath(); x.arc(p.x * W, p.y * H, s * .5, 0, 6.2832); x.fill(); }
      }
      x.globalAlpha = 1;
    }, {fps: 30, mw: 1000});
  },
  lplasma(c, o) {   // LEGENDARY: a plasma storm: a 128x72 field of overlapping sine waves, painted in a cycling palette and stretched over the screen
    const PW = 128, PH = 72; let oc = null, ox = null, im = null, lut = null;
    cv(c, (x, W, H, dt, S, t) => {
      if (!oc) { oc = document.createElement('canvas'); oc.width = PW; oc.height = PH; ox = oc.getContext('2d'); im = ox.createImageData(PW, PH); lut = []; for (let i = 0; i < 256; i++) { const a = i / 256 * 6.2832; lut.push([Math.round(.8 * (110 + 110 * Math.sin(a))), Math.round(.8 * (70 + 90 * Math.sin(a + 2.3))), Math.round(.85 * (150 + 100 * Math.sin(a + 4.4)))]); } }
      const d = im.data, tt = t * .55; let p = 0;
      for (let j = 0; j < PH; j++) {
        const v = j / PH * 6;
        for (let i = 0; i < PW; i++) {
          const u = i / PW * 9, s = Math.sin(u + tt) + Math.sin(v * 1.3 - tt * 1.2) + Math.sin((u + v + tt) * .7) + Math.sin(Math.hypot(u - 4.5 + Math.sin(tt * .6) * 2, v * 1.5 - 4.5 + Math.cos(tt * .5) * 2) * 1.1 - tt * 1.5);
          const k = lut[(((s + 4) / 8 * 255) + t * 14 | 0) & 255]; d[p++] = k[0]; d[p++] = k[1]; d[p++] = k[2]; d[p++] = 255;
        }
      }
      ox.putImageData(im, 0, 0); x.imageSmoothingEnabled = true; x.drawImage(oc, 0, 0, W, H);
    }, {fps: 20, mw: 900});
  },
  lnebula(c, o) {   // LEGENDARY: a nebula: warped fractal noise (4 octaves) in purple, magenta, cyan and gold, soft and slow, over the stars
    const PW = 112, PH = 63; let oc = null, ox = null, im = null;
    const hs = (i, j) => { const n = Math.sin(i * 127.1 + j * 311.7) * 43758.5453; return n - Math.floor(n); };
    const vn = (X, Y) => { const i = Math.floor(X), j = Math.floor(Y), fx = X - i, fy = Y - j, sx = fx * fx * (3 - 2 * fx), sy = fy * fy * (3 - 2 * fy), a = hs(i, j), b = hs(i + 1, j), c2 = hs(i, j + 1), d2 = hs(i + 1, j + 1); return a + (b - a) * sx + (c2 - a) * sy + (a - b - c2 + d2) * sx * sy; };
    const fbm = (X, Y) => { let s = 0, a = .5; for (let k = 0; k < 4; k++) { s += a * vn(X, Y); X = X * 2.03 + 7.1; Y = Y * 2.03 + 3.3; a *= .5; } return s; };
    cv(c, (x, W, H, dt, S, t) => {
      if (!oc) { oc = document.createElement('canvas'); oc.width = PW; oc.height = PH; ox = oc.getContext('2d'); im = ox.createImageData(PW, PH); }
      const d = im.data, tt = t * .035; let p = 0;
      for (let j = 0; j < PH; j++) for (let i = 0; i < PW; i++) {
        const X = i / PW * 3.6, Y = j / PH * 2.2, q = fbm(X + tt, Y - tt * .7), n = fbm(X + q * 1.8 - tt * .5, Y + q * 1.8 + tt), al = Math.min(1, Math.max(0, n * 1.7 - .38)), m = Math.min(1, Math.max(0, q * 1.6 - .2));
        d[p++] = Math.round(70 + 185 * m * n * 1.6); d[p++] = Math.round(40 + 150 * Math.max(0, n - .35) * 1.6 + 60 * (1 - m) * n); d[p++] = Math.round(140 + 115 * (1 - m * .5)); d[p++] = Math.round(al * 215);
      }
      ox.putImageData(im, 0, 0); x.clearRect(0, 0, W, H); x.imageSmoothingEnabled = true; x.drawImage(oc, 0, 0, W, H);
    }, {fps: 12, mw: 900});
  },
  mtesseract(c, o) {   // MYTHIC: a tesseract: a 4D cube turns through four dimensions; a second smaller one turns the other way inside it
    const V = []; for (let i = 0; i < 16; i++) V.push([(i & 1) ? 1 : -1, (i & 2) ? 1 : -1, (i & 4) ? 1 : -1, (i & 8) ? 1 : -1]);
    const E = []; for (let i = 0; i < 16; i++) for (let b = 0; b < 4; b++) { const j = i ^ (1 << b); if (j > i) E.push([i, j]); }
    cv(c, (x, W, H, dt, S, t) => {
      x.clearRect(0, 0, W, H); x.globalCompositeOperation = 'lighter'; x.lineCap = 'round';
      const cx = W / 2, cy = H / 2, m = Math.min(W, H) * .17;
      const draw = (sc, dir, h0) => {
        const a = t * .35 * dir, b = t * .23 * dir, e = t * .17 * dir, ca = Math.cos(a), sa = Math.sin(a), cb = Math.cos(b), sb = Math.sin(b), ce = Math.cos(e), se = Math.sin(e);
        const P = V.map(v => {
          let X = v[0], Y = v[1], Z = v[2], Wd = v[3], t1;
          t1 = X * ca - Wd * sa; Wd = X * sa + Wd * ca; X = t1;
          t1 = Y * cb - Z * sb; Z = Y * sb + Z * cb; Y = t1;
          t1 = X * ce - Y * se; Y = X * se + Y * ce; X = t1;
          const k4 = 1 / (2.3 - Wd * .85); X *= k4; Y *= k4; Z *= k4; const k3 = 1 / (2.6 - Z * .8);
          return [cx + X * k3 * m * 2.6 * sc, cy + Y * k3 * m * 2.6 * sc, Wd, k3];
        });
        for (const ed of E) {
          const A = P[ed[0]], B = P[ed[1]], hu = (h0 + (A[2] + B[2]) * 40 + t * 18) % 360, th = Math.max(1, m * .02 * (A[3] + B[3]));
          x.strokeStyle = 'hsla(' + Math.round(hu) + ',100%,62%,.16)'; x.lineWidth = th * 4; x.beginPath(); x.moveTo(A[0], A[1]); x.lineTo(B[0], B[1]); x.stroke();
          x.strokeStyle = 'hsla(' + Math.round(hu) + ',100%,78%,.9)'; x.lineWidth = th; x.stroke();
        }
        for (const p of P) { x.fillStyle = 'hsla(' + Math.round((h0 + p[2] * 40 + t * 18) % 360) + ',100%,85%,.95)'; x.beginPath(); x.arc(p[0], p[1], Math.max(1.5, m * .035 * p[3]), 0, 6.2832); x.fill(); }
      };
      draw(1, 1, 190); draw(.5, -1.4, 310);
    }, {fps: 30, mw: 1000});
  },
  mjulia(c, o) {   // MYTHIC: a Julia set that breathes: the constant of the formula travels round a circle, so the fractal keeps changing shape
    const PW = 176, PH = 99; let oc = null, ox = null, im = null, lut = null;
    cv(c, (x, W, H, dt, S, t) => {
      if (!oc) { oc = document.createElement('canvas'); oc.width = PW; oc.height = PH; ox = oc.getContext('2d'); im = ox.createImageData(PW, PH); lut = []; for (let i = 0; i < 256; i++) { const h = (i / 256 * 360 + 200) % 360, l = .45 + .3 * Math.sin(i / 256 * 6.2832 * 2) * .5 + .15; const a = Math.min(l, 1 - l), f = n => { const k = (n + h / 30) % 12; return Math.round(255 * (l - a * Math.max(-1, Math.min(k - 3, 9 - k, 1)))); }; lut.push([f(0), f(8), f(4)]); } }
      const ang = t * .13, cr = .7885 * Math.cos(ang), ci = .7885 * Math.sin(ang), sy = 1.15 + .08 * Math.sin(t * .11), sxr = sy * PW / PH, d = im.data, MAXI = 38; let p = 0;
      for (let j = 0; j < PH; j++) for (let i = 0; i < PW; i++) {
        let zr = (i / PW - .5) * 2 * sxr, zi = (j / PH - .5) * 2 * sy, n = 0, r2 = 0;
        while (n < MAXI) { const t1 = zr * zr - zi * zi + cr; zi = 2 * zr * zi + ci; zr = t1; r2 = zr * zr + zi * zi; if (r2 > 256) break; n++; }
        if (n >= MAXI) { d[p++] = 6; d[p++] = 4; d[p++] = 20; d[p++] = 70; }
        else { const mu = n + 1 - Math.log2(Math.log2(r2) / 2), k = lut[((mu * 9 + t * 8) | 0) & 255]; d[p++] = k[0]; d[p++] = k[1]; d[p++] = k[2]; d[p++] = 255; }
      }
      ox.putImageData(im, 0, 0); x.imageSmoothingEnabled = true; x.drawImage(oc, 0, 0, W, H);
    }, {fps: 12, mw: 900});
  },
  mflow(c, o) {   // MYTHIC: a field of invisible currents: 900 particles leave long glowing trails that curl through a slowly changing flow
    cv(c, (x, W, H, dt, S, t) => {
      if (!S.s) { S.s = []; for (let i = 0; i < (o.n || 900); i++) S.s.push({x: Math.random(), y: Math.random(), l: Math.random() * 6}); S.f = 0; }
      S.f++; x.globalCompositeOperation = 'destination-out'; x.fillStyle = 'rgba(0,0,0,' + (S.f % 40 === 0 ? .35 : .06) + ')'; x.fillRect(0, 0, W, H);
      x.globalCompositeOperation = 'lighter'; x.lineWidth = Math.max(1, W / 900 * 1.3); const sp = dt * .09;
      for (const p of S.s) {
        const X = p.x * 3.1, Y = p.y * 2.2, a = (Math.sin(X * 1.9 + t * .13) + Math.cos(Y * 2.4 - t * .1) + Math.sin((X + Y) * 2.7 + t * .07)) * 1.05;
        const nx = p.x + Math.cos(a) * sp * .8, ny = p.y + Math.sin(a) * sp * 1.4;
        x.strokeStyle = 'hsla(' + Math.round((200 + a * 40 + p.x * 80 + t * 6) % 360) + ',95%,65%,.55)'; x.beginPath(); x.moveTo(p.x * W, p.y * H); x.lineTo(nx * W, ny * H); x.stroke();
        p.x = nx; p.y = ny; p.l -= dt; if (p.l < 0 || nx < -.02 || nx > 1.02 || ny < -.02 || ny > 1.02) { p.x = Math.random(); p.y = Math.random(); p.l = 3 + Math.random() * 5; }
      }
    }, {fps: 30, mw: 1000});
  },
  mgenesis(c, o) {   // MYTHIC: the birth of a universe (a 22 s loop): a point, a flash, a shock ring, 700 particles of new matter that cool into stars, then it all fades and begins again
    const N = o.n || 700, T = 22;
    cv(c, (x, W, H, dt, S, t) => {
      if (!S.s) { S.s = []; for (let i = 0; i < N; i++) S.s.push({a: Math.random() * 6.2832, v: Math.pow(Math.random(), .6) * .95 + .05, h: Math.random() * 120 + 190, w: Math.random() * 6.28}); }
      x.clearRect(0, 0, W, H); x.globalCompositeOperation = 'lighter';
      const p = (t % T) / T, cx = W / 2, cy = H / 2, m = Math.hypot(W, H) / 2, out = p > .82 ? 1 - (p - .82) / .18 : 1, ss = (a, b, v) => { v = Math.min(1, Math.max(0, (v - a) / (b - a))); return v * v * (3 - 2 * v); };
      if (p < .06) { const k = p / .06, g = x.createRadialGradient(cx, cy, 0, cx, cy, m * .05 * (1 + Math.sin(t * 30) * .2)); g.addColorStop(0, 'rgba(255,255,255,' + (.4 + k * .6).toFixed(2) + ')'); g.addColorStop(1, 'rgba(255,255,255,0)'); x.fillStyle = g; x.fillRect(0, 0, W, H); return; }
      const e = ss(.06, .8, p), fl = Math.max(0, 1 - (p - .06) / .08);
      if (fl > 0) { const g = x.createRadialGradient(cx, cy, 0, cx, cy, m * (.3 + (1 - fl) * .8)); g.addColorStop(0, 'rgba(255,255,255,' + fl.toFixed(2) + ')'); g.addColorStop(.4, 'rgba(255,200,140,' + (fl * .5).toFixed(2) + ')'); g.addColorStop(1, 'rgba(255,120,60,0)'); x.fillStyle = g; x.fillRect(0, 0, W, H); }
      const rr = e * m * 1.25; x.strokeStyle = 'rgba(160,210,255,' + (Math.max(0, .7 - e * .8) * out).toFixed(2) + ')'; x.lineWidth = Math.max(2, m * .012 * (1 - e * .6)); x.beginPath(); x.arc(cx, cy, rr, 0, 6.2832); x.stroke();
      const u = Math.max(1, W / 900);
      for (const q of S.s) {
        const r = e * q.v * m * .95, X = cx + Math.cos(q.a) * r, Y = cy + Math.sin(q.a) * r, cool = ss(.1, .6, p), tw = .6 + .4 * Math.sin(t * 2 + q.w);
        x.strokeStyle = 'hsla(' + Math.round(q.h - (1 - cool) * 150) + ',100%,' + Math.round(62 + (1 - cool) * 25) + '%,' + (Math.min(1, .9 - cool * .35) * out * tw).toFixed(2) + ')'; x.lineWidth = u * (1 + (1 - cool) * 1.4);
        x.beginPath(); x.moveTo(cx + Math.cos(q.a) * r * (1 - .06 * (1 - cool)), cy + Math.sin(q.a) * r * (1 - .06 * (1 - cool))); x.lineTo(X, Y); x.stroke();
      }
    }, {fps: 30, mw: 1000});
  },
  /* ---------- 1.11: NEW SPECTACULAR GENERATORS ---------- */
  gargantua(c, o) {
    cv(c, (x, W, H, dt, S, t) => {
      x.clearRect(0, 0, W, H); const cx = W / 2, cy = H / 2, R = Math.min(W, H) * .22;
      const bg = x.createRadialGradient(cx, cy, R * .5, cx, cy, R * 3.5);
      bg.addColorStop(0, 'rgba(255,180,50,.35)'); bg.addColorStop(.3, 'rgba(255,100,20,.15)'); bg.addColorStop(.7, 'rgba(120,40,200,.06)'); bg.addColorStop(1, 'transparent');
      x.fillStyle = bg; x.fillRect(0, 0, W, H);
      for (let side = -1; side <= 1; side += 2) {
        x.save(); x.translate(cx, cy); x.scale(1, .45 * side);
        const arcG = x.createRadialGradient(0, 0, R * .9, 0, 0, R * 2.2);
        arcG.addColorStop(0, 'rgba(255,240,200,.95)'); arcG.addColorStop(.2, 'rgba(255,160,50,.7)'); arcG.addColorStop(.6, 'rgba(220,60,20,.35)'); arcG.addColorStop(1, 'transparent');
        x.fillStyle = arcG; x.beginPath(); x.arc(0, side * R * .4, R * 2.1, 0, 6.2832); x.fill(); x.restore();
      }
      x.save(); x.translate(cx, cy); x.scale(1, .28); x.rotate(t * .12);
      const ringG = x.createRadialGradient(0, 0, R * 1.05, 0, 0, R * 2.8);
      ringG.addColorStop(0, '#fff'); ringG.addColorStop(.25, 'rgba(255,180,60,.85)'); ringG.addColorStop(.65, 'rgba(255,70,20,.4)'); ringG.addColorStop(1, 'transparent');
      x.fillStyle = ringG; x.beginPath(); x.arc(0, 0, R * 2.8, 0, 6.2832); x.fill(); x.restore();
      x.fillStyle = '#010103'; x.beginPath(); x.arc(cx, cy, R * .96, 0, 6.2832); x.fill();
      x.strokeStyle = 'rgba(255,235,190,.9)'; x.lineWidth = Math.max(1.5, R * .04); x.stroke();
    }, {fps: 30, mw: 1100});
  },
  cybercity(c, o) {
    cv(c, (x, W, H, dt, S, t) => {
      if (!S.cars) { S.cars = []; for (let i = 0; i < 28; i++) S.cars.push({x: rs(0, W), y: rs(H * .4, H * .95), v: rs(80, 260) * (Math.random() < .5 ? 1 : -1), col: pick(['#00f0ff', '#ff0077', '#ffea00', '#00ff88']), len: rs(25, 75)}); }
      x.clearRect(0, 0, W, H);
      for (const car of S.cars) {
        car.x += car.v * dt; if (car.v > 0 && car.x > W + 80) car.x = -80; if (car.v < 0 && car.x < -80) car.x = W + 80;
        x.strokeStyle = car.col; x.lineWidth = rs(1.5, 2.5); x.beginPath();
        x.moveTo(car.x, car.y); x.lineTo(car.x - (car.v > 0 ? 1 : -1) * car.len, car.y); x.stroke();
        x.fillStyle = '#fff'; x.fillRect(car.x - 2, car.y - 1.5, 4, 3);
      }
    }, {fps: 30, mw: 1000});
  },
  biosea(c, o) {
    cv(c, (x, W, H, dt, S, t) => {
      if (!S.j) { S.j = []; for (let i = 0; i < 7; i++) S.j.push({x: rs(W * .1, W * .9), y: rs(H * .2, H * 1.2), s: rs(18, 45), vy: rs(12, 35), ph: rs(0, 6.28), col: pick(['#38e8d8', '#70a5ff', '#ff66cc'])}); }
      x.clearRect(0, 0, W, H);
      for (const j of S.j) {
        j.y -= j.vy * dt; if (j.y < -80) { j.y = H + 80; j.x = rs(W * .1, W * .9); }
        const p = Math.sin(t * 2 + j.ph), r = j.s * (1 + p * .18);
        const g = x.createRadialGradient(j.x, j.y, 0, j.x, j.y, r);
        g.addColorStop(0, '#fff'); g.addColorStop(.4, j.col); g.addColorStop(1, 'transparent');
        x.fillStyle = g; x.beginPath(); x.arc(j.x, j.y, r, 3.14, 0); x.fill();
        x.strokeStyle = j.col; x.lineWidth = 1;
        for (let k = -2; k <= 2; k++) {
          x.beginPath(); x.moveTo(j.x + k * (r * .3), j.y);
          x.quadraticCurveTo(j.x + k * (r * .4) + Math.sin(t * 3 + k) * 12, j.y + r * 1.4, j.x + k * (r * .2), j.y + r * 2.2);
          x.stroke();
        }
      }
    }, {fps: 30, mw: 900});
  },
  matrixpulse(c, o) {
    cv(c, (x, W, H, dt, S, t) => {
      x.fillStyle = 'rgba(2,12,6,.18)'; x.fillRect(0, 0, W, H);
      const cols = 28, step = W / cols;
      x.fillStyle = '#00ff66'; x.font = '12px monospace';
      for (let i = 0; i < cols; i++) {
        const y = ((t * 80 + i * 45) % (H + 100)) - 50;
        const ch = String.fromCharCode(0x30A0 + ((i + (t * 10 | 0)) % 96));
        x.fillText(ch, i * step, y);
      }
    }, {fps: 25, mw: 800});
  },
  cyberhex(c, o) {
    cv(c, (x, W, H, dt, S, t) => {
      x.clearRect(0, 0, W, H); const cx = W / 2, cy = H / 2, r = 36;
      x.strokeStyle = 'rgba(0,208,255,' + (.18 + .08 * Math.sin(t * 2)).toFixed(2) + ')'; x.lineWidth = 1;
      const dx = r * 1.5, dy = r * Math.sqrt(3);
      for (let rx = -cx; rx < cx + r; rx += dx) {
        for (let ry = -cy; ry < cy + r; ry += dy) {
          const off = ((rx / dx | 0) % 2) ? dy / 2 : 0;
          x.beginPath();
          for (let k = 0; k < 6; k++) {
            const a = k * Math.PI / 3, px = cx + rx + r * Math.cos(a), py = cy + ry + off + r * Math.sin(a);
            if (k === 0) x.moveTo(px, py); else x.lineTo(px, py);
          }
          x.closePath(); x.stroke();
        }
      }
    }, {fps: 20, mw: 800});
  },
  sakurashrine(c, o) {
    cv(c, (x, W, H, dt, S, t) => {
      x.clearRect(0, 0, W, H); const cx = W / 2, cy = H * .78;
      // Torii gate silhouette
      x.fillStyle = '#100214';
      x.fillRect(cx - 90, cy - 130, 180, 12); // top beam
      x.fillRect(cx - 105, cy - 146, 210, 14); // curved main beam
      x.fillRect(cx - 70, cy - 130, 16, 130); // left pillar
      x.fillRect(cx + 54, cy - 130, 16, 130); // right pillar
      x.fillRect(cx - 70, cy - 90, 140, 9); // middle lintel
    }, {fps: 15, mw: 800});
  },
  pulsarwave(c, o) {
    cv(c, (x, W, H, dt, S, t) => {
      x.clearRect(0, 0, W, H); const cx = W / 2, cy = H / 2, ang = t * 2.2;
      for (let side = -1; side <= 1; side += 2) {
        x.save(); x.translate(cx, cy); x.rotate(ang + (side === 1 ? 0 : 3.1415));
        const bg = x.createRadialGradient(0, 0, 0, W * .7, 0, W * .5);
        bg.addColorStop(0, 'rgba(255,255,255,.95)'); bg.addColorStop(.15, 'rgba(128,153,255,.6)'); bg.addColorStop(.6, 'rgba(255,85,204,.15)'); bg.addColorStop(1, 'transparent');
        x.fillStyle = bg; x.beginPath(); x.moveTo(0, 0); x.lineTo(W, -35); x.lineTo(W, 35); x.closePath(); x.fill(); x.restore();
      }
      x.fillStyle = '#fff'; x.beginPath(); x.arc(cx, cy, 14, 0, 6.2832); x.fill();
    }, {fps: 30, mw: 900});
  },
  retrosunset(c, o) {
    cv(c, (x, W, H, dt, S, t) => {
      x.clearRect(0, 0, W, H); const cx = W / 2, horizon = H * .68;
      // Sun with horizontal scan cuts
      const r = Math.min(W, H) * .24;
      const g = x.createLinearGradient(0, horizon - r, 0, horizon);
      g.addColorStop(0, '#ffea00'); g.addColorStop(.5, '#ff0077'); g.addColorStop(1, '#6600cc');
      x.fillStyle = g; x.beginPath(); x.arc(cx, horizon, r, 3.1415, 0); x.fill();
      // Cuts
      x.fillStyle = '#120320';
      for (let i = 1; i <= 6; i++) { const y = horizon - i * (r * .12); x.fillRect(cx - r, y, r * 2, i * 2.2); }
      // Perspective grid lines
      x.strokeStyle = 'rgba(255,51,170,.6)'; x.lineWidth = 1.5;
      for (let x0 = -W; x0 <= W * 2; x0 += W * .1) { x.beginPath(); x.moveTo(cx, horizon); x.lineTo(x0, H); x.stroke(); }
      const offset = (t * 40) % 25;
      for (let y0 = horizon; y0 <= H; y0 += 8 + (y0 - horizon) * .18) { x.beginPath(); x.moveTo(0, y0 + offset * ((y0 - horizon) / H)); x.lineTo(W, y0 + offset * ((y0 - horizon) / H)); x.stroke(); }
    }, {fps: 30, mw: 900});
  },
  lofiforest(c, o) {
    cv(c, (x, W, H, dt, S, t) => {
      x.clearRect(0, 0, W, H);
      // Soft drifting bokeh
      if (!S.b) { S.b = []; for (let i = 0; i < 20; i++) S.b.push({x: rs(0, W), y: rs(0, H), r: rs(4, 18), op: rs(.15, .45), vy: rs(8, 22)}); }
      for (const b of S.b) {
        b.y -= b.vy * dt; if (b.y < -20) b.y = H + 20;
        x.fillStyle = 'rgba(255,173,102,' + (b.op * (.6 + .4 * Math.sin(t * 2 + b.x))).toFixed(2) + ')';
        x.beginPath(); x.arc(b.x, b.y, b.r, 0, 6.2832); x.fill();
      }
    }, {fps: 25, mw: 800});
  },
  solarflare(c, o) {
    cv(c, (x, W, H, dt, S, t) => {
      x.clearRect(0, 0, W, H); const cx = W / 2, cy = H * 1.25, R = H * .5;
      // Prominences
      for (let i = 0; i < 6; i++) {
        const a = 3.1415 + (i + 1) * .4 + Math.sin(t * 2 + i) * .08;
        const x1 = cx + Math.cos(a) * R, y1 = cy + Math.sin(a) * R;
        const x2 = cx + Math.cos(a + .2) * (R + 60 + Math.sin(t * 4 + i) * 35), y2 = cy + Math.sin(a + .2) * (R + 60);
        x.strokeStyle = 'rgba(255,102,0,' + (.6 + .3 * Math.sin(t * 3)).toFixed(2) + ')'; x.lineWidth = 6;
        x.beginPath(); x.moveTo(x1, y1); x.quadraticCurveTo(x2, y2, cx + Math.cos(a + .35) * R, cy + Math.sin(a + .35) * R); x.stroke();
      }
    }, {fps: 25, mw: 800});
  },
  aurorafjord(c, o) {
    cv(c, (x, W, H, dt, S, t) => {
      x.clearRect(0, 0, W, H); const waterY = H * .58;
      // Water reflection shimmer
      x.fillStyle = 'rgba(51,255,170,' + (.12 + .06 * Math.sin(t * 2)).toFixed(2) + ')';
      for (let y = waterY; y < H; y += 8) {
        const w = (y - waterY) / (H - waterY) * W * .8;
        x.fillRect(W / 2 - w / 2, y, w, 2);
      }
    }, {fps: 25, mw: 800});
  },
  portal(c, o) {
    cv(c, (x, W, H, dt, S, t) => {
      x.clearRect(0, 0, W, H); const cx = W / 2, cy = H / 2, maxR = Math.min(W, H) * .35;
      for (let r = 20; r < maxR; r += 16) {
        x.save(); x.translate(cx, cy); x.rotate(t * (1 - r / maxR) * 1.5);
        x.strokeStyle = 'hsla(' + Math.round(180 + r * 1.2 + t * 40) + ',100%,65%,' + (1 - r / maxR).toFixed(2) + ')';
        x.lineWidth = 2.5; x.beginPath();
        for (let k = 0; k < 6; k++) {
          const a = k * Math.PI / 3, px = r * Math.cos(a), py = r * Math.sin(a);
          if (k === 0) x.moveTo(px, py); else x.lineTo(px, py);
        }
        x.closePath(); x.stroke(); x.restore();
      }
    }, {fps: 30, mw: 800});
  },
  rainynightcity(c, o) {
    cv(c, (x, W, H, dt, S, t) => {
      x.clearRect(0, 0, W, H);
      // Wet asphalt glow reflection
      const g = x.createLinearGradient(0, H * .65, 0, H);
      g.addColorStop(0, 'transparent'); g.addColorStop(1, 'rgba(255,0,85,.18)');
      x.fillStyle = g; x.fillRect(0, H * .65, W, H * .35);
    }, {fps: 20, mw: 700});
  },
  zenwater(c, o) {
    cv(c, (x, W, H, dt, S, t) => {
      x.clearRect(0, 0, W, H); const cx = W / 2, cy = H / 2;
      for (let i = 0; i < 4; i++) {
        const r = ((t * 28 + i * 90) % 360);
        x.strokeStyle = 'rgba(77,230,176,' + Math.max(0, .5 - r / 360).toFixed(2) + ')';
        x.lineWidth = 1.5; x.beginPath(); x.arc(cx, cy, r, 0, 6.2832); x.stroke();
      }
    }, {fps: 25, mw: 800});
  },
  stargate(c, o) {
    cv(c, (x, W, H, dt, S, t) => {
      x.clearRect(0, 0, W, H); const cx = W / 2, cy = H / 2, R = Math.min(W, H) * .28;
      // Stargate outer ring
      x.strokeStyle = '#4488aa'; x.lineWidth = 14; x.beginPath(); x.arc(cx, cy, R, 0, 6.2832); x.stroke();
      // Chevrons
      x.fillStyle = 'rgba(51,187,238,' + (.6 + .4 * Math.sin(t * 4)).toFixed(2) + ')';
      for (let k = 0; k < 9; k++) {
        const a = k * Math.PI * 2 / 9;
        x.fillRect(cx + Math.cos(a) * R - 5, cy + Math.sin(a) * R - 5, 10, 10);
      }
      // Inner event horizon
      const g = x.createRadialGradient(cx, cy, 0, cx, cy, R - 8);
      g.addColorStop(0, '#fff'); g.addColorStop(.4, 'rgba(51,187,238,.7)'); g.addColorStop(1, 'rgba(8,24,54,.9)');
      x.fillStyle = g; x.beginPath(); x.arc(cx, cy, R - 8, 0, 6.2832); x.fill();
    }, {fps: 30, mw: 800});
  },
  nebulaforge(c, o) {
    cv(c, (x, W, H, dt, S, t) => {
      x.clearRect(0, 0, W, H);
      const cx = W / 2, cy = H / 2;
      const g = x.createRadialGradient(cx + Math.sin(t * .5) * 60, cy, 10, cx, cy, Math.min(W, H) * .55);
      g.addColorStop(0, 'rgba(255,68,170,.45)'); g.addColorStop(.5, 'rgba(68,170,255,.25)'); g.addColorStop(1, 'transparent');
      x.fillStyle = g; x.fillRect(0, 0, W, H);
    }, {fps: 20, mw: 800});
  },
  vig(c) { mk('sc-vig', c); },
  gl(c, o) {   // 2.0: a living scene drawn by the graphics card (gl2.js); without WebGL the base gradient of the scene stays
    if (window.ydGL) ydGL(c, o.k, o);
  }
};
window.YD_LY = LY; window.YD_MK = mk; window.YD_RS = rs; window.YD_RGB = rgbOf;

/* ---------- the scenes: [id, 'UA|EN', [bg, text, accent, warm, panel], base background, layers] ---------- */
const SC = [
  ['comets', 'Комети|Comets', ['#050a1e', '#eaf2ff', '#7dc8ff', '#ffd98a', '#02050f'], 'radial-gradient(ellipse at 50% 120%,#142456,#050a1e 62%)', [['stars', {n: 70, h: 85}], ['comets', {n: 7}]]],
  ['cometstorm', 'Кометопад|Comet storm', ['#0a0618', '#f1eaff', '#b58cff', '#ff9ad5', '#04020c'], 'radial-gradient(ellipse at 30% 0%,#2a1060,#0a0618 65%)', [['stars', {n: 60}], ['glow', {g: [[75, 20, 60, '#8a4dff'], [20, 80, 50, '#ff4fb0']], a: .3}], ['comets', {n: 16, c: '#e2c9ff', d0: 5, d1: 9, l0: 130, l1: 260}]]],
  ['goldcomets', 'Золоті комети|Golden comets', ['#140c04', '#fff4dc', '#ffc04d', '#ff8a3d', '#080402'], 'linear-gradient(180deg,#0b0602,#1c1206 70%,#2a1808)', [['stars', {n: 50, cols: ['#fff3cf', '#ffd27a']}], ['parts', {k: 'dust', n: 20, cols: ['#ffd27a']}], ['comets', {n: 9, c: '#ffd27a', ang: 160}]]],
  ['icecomets', 'Крижані комети|Ice comets', ['#04141f', '#e6fbff', '#5fe0ff', '#b9f3ff', '#020b12'], 'radial-gradient(ellipse at 70% 0%,#0d4b66,#04141f 66%)', [['stars', {n: 56, cols: ['#ffffff', '#bff2ff']}], ['comets', {n: 8, c: '#a8f0ff', ang: 146, l0: 150, l1: 280}]]],
  ['meteors', 'Метеорний дощ|Meteor shower', ['#050818', '#eef3ff', '#9fc2ff', '#ffffff', '#02040c'], 'linear-gradient(180deg,#02030c,#0a1030 75%,#141a42)', [['stars', {n: 90, h: 80}], ['comets', {n: 12, c: '#ffffff', ang: 135, d0: 4, d1: 8, l0: 70, l1: 150}], ['ridge', {h: 22, c1: '#0a0f26', c2: '#04060f'}]]],
  ['starrynight', 'Зоряна ніч|Starry night', ['#070b1f', '#e8ecff', '#9db4ff', '#ffd98a', '#03050f'], 'linear-gradient(180deg,#04061a,#0d1a45 70%,#1a2a60)', [['stars', {n: 110, h: 80}], ['body', {x: 80, y: 20, s: 11, c1: '#fffdf0', c2: '#e8e2c8', c3: '#c9c3a8'}], ['ridge', {h: 30, c1: '#0b1230', c2: '#04060f'}], ['ridge', {h: 18, c1: '#070b20', c2: '#03040a', j: 10}]]],
  ['moonlake', 'Місячне озеро|Moonlit lake', ['#06102a', '#e6efff', '#8fb8ff', '#ffe9b0', '#030812'], 'linear-gradient(180deg,#040a1e,#0b1c46 60%,#0a1a3c 60.1%,#050e24)', [['stars', {n: 80, h: 56}], ['body', {x: 50, y: 24, s: 15, c1: '#fffdf0', c2: '#e6e0c4', c3: '#c8c2a6'}], ['waves', {y: 70, cols: ['#3a68c0'], n: 3}], ['vig', {}]]],
  ['auroramtn', 'Північне сяйво|Northern lights', ['#04101a', '#e6fff6', '#4dffc3', '#b78bff', '#02080f'], 'linear-gradient(180deg,#02070f,#06182a 70%,#0a2236)', [['stars', {n: 70, h: 70}], ['aurora', {n: 3}], ['ridge', {h: 24, c1: '#07141f', c2: '#030a10'}]]],
  ['violetaurora', 'Фіолетове сяйво|Violet aurora', ['#0a0620', '#f1e9ff', '#c58bff', '#59f0d0', '#04020f'], 'linear-gradient(180deg,#05020f,#150a38 75%,#1d0f4a)', [['stars', {n: 60, h: 70}], ['aurora', {n: 3, cols: ['#c58bff', '#59f0d0', '#ff8cd2']}], ['ridge', {h: 20, c1: '#0d0626', c2: '#04010c'}]]],
  ['nebula', 'Туманність|Nebula', ['#0a0720', '#f3ecff', '#ff7ac8', '#7aa8ff', '#05030f'], 'radial-gradient(ellipse at 28% 38%,rgba(255,70,160,.35),transparent 55%),radial-gradient(ellipse at 72% 62%,rgba(70,120,255,.35),transparent 58%),#0a0720', [['stars', {n: 80}], ['glow', {g: [[35, 45, 70, '#ff6ac0'], [65, 55, 70, '#5b8cff']], a: .28}], ['comets', {n: 3}]]],
  ['galaxydust', 'Галактичний пил|Galaxy dust', ['#0b0a24', '#efeaff', '#a58bff', '#ffd1f0', '#05040f'], 'radial-gradient(ellipse at 50% 50%,#1b1650,#0b0a24 62%,#05040f)', [['stars', {n: 90}], ['orbs', {n: 9, cols: ['#8a6bff', '#ff7ac8', '#5bd0ff'], s0: 18, s1: 46, o1: .5}]]],
  ['planet', 'Планета|Planet horizon', ['#050816', '#e9efff', '#6fa8ff', '#ffb36b', '#02040c'], 'linear-gradient(180deg,#02030b,#070d28)', [['stars', {n: 100}], ['body', {x: 50, y: 138, s: 120, c1: '#4a78d8', c2: '#1b2f78', c3: '#0b1540'}], ['comets', {n: 5, c: '#cfe0ff'}]]],
  ['sunsetcity', 'Місто на заході|Sunset city', ['#2a1233', '#fff0e6', '#ff8a5c', '#ffd27a', '#120518'], 'linear-gradient(180deg,#1b0d3a,#5a1f5c 40%,#e0556a 70%,#ffb070)', [['body', {x: 50, y: 66, s: 24, c1: '#fff4c8', c2: '#ffb260', c3: '#ff7a4a'}], ['clouds', {n: 4, y0: 20, y1: 55, c: '#ffb0a0', a: .25}], ['city', {h: 38, c1: '#1a0c26', c2: '#0b0412', lc: '#ffcf80'}]]],
  ['neoncity', 'Неонове місто|Neon city', ['#12081f', '#f3ecff', '#ff2d95', '#37e8ff', '#08030f'], 'linear-gradient(180deg,#0a0418,#241046 70%,#3a1060)', [['stars', {n: 40, h: 50}], ['glow', {g: [[30, 60, 60, '#ff2d95'], [72, 55, 60, '#37e8ff']], a: .3}], ['city', {h: 46, c1: '#150a2c', c2: '#080312', lc: '#37e8ff', hh: 1.1}], ['scan', {c: '#ff2d95'}]]],
  ['cyberrain', 'Кіберзлива|Cyber rain', ['#050c18', '#dcf4ff', '#2dd4ff', '#ff4f9a', '#02060d'], 'linear-gradient(180deg,#03070f,#0a1830)', [['parts', {k: 'rain', n: 44, cols: ['#7ae6ff']}], ['city', {h: 40, c1: '#0a1426', c2: '#04070f', lc: '#2dd4ff'}], ['scan', {c: '#2dd4ff'}]]],
  ['rainynight', 'Дощова ніч|Rainy night', ['#0b1220', '#e2ecf7', '#7aa8d8', '#c9dcf0', '#05080f'], 'linear-gradient(180deg,#070c16,#142036)', [['clouds', {n: 4, y0: 0, y1: 40, c: '#8aa4c8', a: .22}], ['parts', {k: 'rain', n: 42, cols: ['#a9c4e6']}], ['vig', {}]]],
  ['storm', 'Гроза|Thunderstorm', ['#0a0f1a', '#e8eef8', '#9bb8ff', '#ffe27a', '#04070d'], 'linear-gradient(180deg,#05080f,#101a2e)', [['clouds', {n: 4, y0: 0, y1: 45, c: '#6a7fa6', a: .3}], ['flash', {c: '#d8e4ff'}], ['parts', {k: 'rain', n: 42, cols: ['#b9cdee']}], ['vig', {}]]],
  ['snowfall', 'Снігопад|Snowfall', ['#0d1830', '#f2f8ff', '#9fd0ff', '#ffffff', '#060c18'], 'linear-gradient(180deg,#0a1226,#1c3058)', [['parts', {k: 'snow', n: 47, cols: ['#ffffff', '#dff0ff']}], ['vig', {}]]],
  ['winternight', 'Зимова ніч|Winter night', ['#0a1428', '#eef6ff', '#8fc8ff', '#ffe9b0', '#040a16'], 'linear-gradient(180deg,#050c1c,#12264a 75%,#1b3868)', [['stars', {n: 70, h: 65}], ['body', {x: 22, y: 20, s: 9, c1: '#ffffff', c2: '#dce8f6', c3: '#bcd0e8'}], ['parts', {k: 'snow', n: 44}], ['ridge', {h: 24, c1: '#cfe3f6', c2: '#8fb0d6', j: 9}]]],
  ['sakura', 'Сакура|Cherry blossom', ['#2a0f24', '#fff0f6', '#ff7fb5', '#ffd0a0', '#14060f'], 'linear-gradient(180deg,#2a0f2e,#5a1f4a 60%,#8a3a64)', [['glow', {g: [[50, 30, 80, '#ff8fc0']], a: .25}], ['clouds', {n: 3, y0: 10, y1: 50, c: '#ffc0dc', a: .18}], ['parts', {k: 'petal', n: 36, cols: ['#ffb0cf', '#ff8fb8', '#ffd0e2']}]]],
  ['autumn', 'Осінь|Autumn leaves', ['#24120a', '#fff1e0', '#ff9a3c', '#e0452a', '#100803'], 'linear-gradient(180deg,#1c0e08,#4a2410 65%,#7a3a14)', [['rays', {c: '#ffc27a', a: .12}], ['parts', {k: 'petal', n: 34, cols: ['#ff9a3c', '#e0452a', '#ffc233', '#b8501a']}], ['ridge', {h: 18, c1: '#2a1408', c2: '#120804', j: 8}]]],
  ['fireflies', 'Світлячки|Fireflies', ['#06140c', '#e6ffe0', '#9cff5c', '#ffe27a', '#030a06'], 'linear-gradient(180deg,#030a08,#0a2418 80%,#0e3020)', [['stars', {n: 40, h: 40}], ['ridge', {h: 34, c1: '#0a2216', c2: '#040c08', pts: 30}], ['flies', {n: 22}], ['ridge', {h: 16, c1: '#06150c', c2: '#030805', j: 10}]]],
  ['deepsea', 'Глибина|Deep sea', ['#021a2b', '#dff6ff', '#35c8ff', '#7affd9', '#010c15'], 'linear-gradient(180deg,#04456a,#021a2b 55%,#010c15)', [['rays', {c: '#8be8ff', a: .12}], ['parts', {k: 'bubble', n: 26, cols: ['#bff2ff']}], ['glow', {g: [[50, 110, 80, '#35c8ff']], a: .25}]]],
  ['coral', 'Корали|Coral reef', ['#032a36', '#e8fffb', '#ff7a8a', '#ffd86a', '#01141a'], 'linear-gradient(180deg,#0a6a78,#04323e 70%,#021c24)', [['rays', {c: '#bffcf0', a: .1}], ['parts', {k: 'bubble', n: 20, cols: ['#d8fff6']}], ['waves', {y: 82, cols: ['#ff7a8a'], n: 2}], ['orbs', {n: 4, cols: ['#ffd86a', '#ff7a8a'], s0: 10, s1: 22, o1: .35}]]],
  ['oceandawn', 'Океан на світанку|Ocean dawn', ['#1a2a4a', '#fff4e8', '#ffa070', '#ffd27a', '#0a1428'], 'linear-gradient(180deg,#26356a,#c8607a 48%,#ffb070 58%,#1a3a66 58.1%,#0c2244)', [['body', {x: 50, y: 52, s: 16, c1: '#fffbe0', c2: '#ffc070', c3: '#ff9a50'}], ['clouds', {n: 3, y0: 18, y1: 42, c: '#ffc0a0', a: .22}], ['waves', {y: 66, cols: ['#ffa070'], n: 3}]]],
  ['desert', 'Пустеля|Desert dusk', ['#2a1408', '#fff0dc', '#ff9a4a', '#ffd27a', '#120804'], 'linear-gradient(180deg,#2a1450,#8a3a5a 45%,#e8884a 70%,#ffc070)', [['stars', {n: 40, h: 40}], ['body', {x: 72, y: 56, s: 14, c1: '#fff2c0', c2: '#ffb050', c3: '#ff8a3a'}], ['ridge', {h: 26, c1: '#5a2a14', c2: '#2a1208', pts: 12, j: 8}], ['ridge', {h: 15, c1: '#2c1409', c2: '#140803', pts: 14, j: 7}]]],
  ['lava', 'Лава|Lava', ['#240a07', '#fff0e0', '#ff6a2a', '#ffc233', '#0f0302'], 'linear-gradient(180deg,#120403,#2a0c07 60%,#4a1408)', [['glow', {g: [[50, 105, 90, '#ff5a1f']], a: .5}], ['waves', {y: 80, cols: ['#ff5a1f'], n: 3}], ['parts', {k: 'ember', n: 36, cols: ['#ffc233', '#ff8a3a', '#ff5a1f']}]]],
  ['volcano', 'Вулкан|Volcano night', ['#1a0806', '#ffeedd', '#ff7a30', '#ffd04d', '#0a0302'], 'linear-gradient(180deg,#07030a,#220c12 65%,#4a1608)', [['stars', {n: 40, h: 50}], ['glow', {g: [[50, 62, 50, '#ff6a20']], a: .4}], ['parts', {k: 'ember', n: 30, cols: ['#ffd04d', '#ff7a30']}], ['ridge', {h: 36, c1: '#1c0a08', c2: '#080303', pts: 14, j: 18}]]],
  ['golddust', 'Золотий пил|Gold dust', ['#1c1405', '#fff6dc', '#ffcf40', '#ff9d2e', '#0b0702'], 'radial-gradient(ellipse at 30% 20%,#3a2a08,#1c1405 55%,#0b0702)', [['rays', {c: '#ffe08a', a: .12}], ['parts', {k: 'dust', n: 46, cols: ['#ffe27a', '#ffcf40', '#fff3b0']}], ['vig', {}]]],
  ['pastelsky', 'Хмарки|Pastel sky', ['#d4e8fb', '#16324a', '#2f7fd1', '#e0813a', '#eaf4fd'], 'linear-gradient(180deg,#8cc4f4,#cfe6fb 62%,#f6efe0)', [['body', {x: 78, y: 22, s: 13, c1: '#fffbe0', c2: '#ffe48a', c3: '#ffd25a'}], ['clouds', {n: 7, y0: 5, y1: 70, c: '#ffffff', a: .55}]]],
  ['minimal', 'Світлий мінімал|Light minimal', ['#eef1f6', '#1a2230', '#3b6ef0', '#e1792d', '#f7f9fc'], 'linear-gradient(160deg,#f4f6fb,#e4e9f4)', [['orbs', {n: 7, cols: ['#9db8ff', '#ffc9a0', '#b9e8d4'], s0: 20, s1: 50, o0: .25, o1: .5}]]],
  ['candy', 'Цукерки|Candy', ['#2a1040', '#fff0fb', '#ff6fd0', '#7ae8ff', '#12061f'], 'linear-gradient(135deg,#2a1050,#4a1a6a 55%,#2a2a7a)', [['orbs', {n: 9, cols: ['#ff6fd0', '#7ae8ff', '#ffe27a'], s0: 14, s1: 34, o1: .6}], ['shapes', {n: 10, c: '#ffb0f0'}]]],
  ['geometry', 'Геометрія|Geometry', ['#0a1428', '#e6f0ff', '#4d9dff', '#ffb347', '#040a16'], 'linear-gradient(160deg,#08101f,#12264a)', [['grid', {c: '#4d9dff'}], ['shapes', {n: 14, c: '#8fb4ff'}]]],
  ['matrixgrid', 'Сітка|Green grid', ['#04120a', '#d5ffe4', '#2dff7a', '#a6ff00', '#020a05'], 'linear-gradient(180deg,#02080a,#04180e)', [['grid', {c: '#2dff7a'}], ['scan', {c: '#2dff7a'}], ['vig', {}]]],
  ['retrowave', 'Ретровейв|Retrowave', ['#1a0b33', '#ffe9ff', '#ff4fd8', '#37e8ff', '#0b0418'], 'linear-gradient(180deg,#0f0626 0%,#2b0f52 45%,#7a1f6d 66%,#12062a 66.1%)', [['stars', {n: 50, h: 50}], ['body', {x: 50, y: 50, s: 26, c1: '#ffe36b', c2: '#ff7ad9', c3: '#ff4fd8'}], ['grid', {c: '#ff4fd8'}], ['ridge', {h: 18, c1: '#1c0a3a', c2: '#0a0418', j: 16}]]],
  ['sunrays', 'Промені|Sunbeams', ['#1c2a1a', '#fffbe8', '#ffd45a', '#9be86a', '#0a1208'], 'linear-gradient(180deg,#355a38,#1c2a1a 70%)', [['rays', {c: '#ffe9a0', a: .2}], ['parts', {k: 'dust', n: 30, cols: ['#fff3b0']}], ['vig', {}]]],
  ['mistforest', 'Туманний ліс|Misty forest', ['#0c1a14', '#e6f6ec', '#7ad8a8', '#ffe9a0', '#050d09'], 'linear-gradient(180deg,#0a1612,#18382c 70%)', [['ridge', {h: 44, c1: '#12301f', c2: '#0a1a12', pts: 32, j: 12}], ['clouds', {n: 4, y0: 45, y1: 85, c: '#bfe8d4', a: .2}], ['ridge', {h: 26, c1: '#0a2014', c2: '#050d09', pts: 36, j: 12}], ['flies', {n: 8}]]],
  ['midnight', 'Північ|Midnight blue', ['#060a1c', '#e8eeff', '#6f8cff', '#ffc27a', '#03050f'], 'radial-gradient(ellipse at 50% 120%,#101a44,#060a1c 65%)', [['stars', {n: 60}], ['orbs', {n: 5, cols: ['#4d6bff', '#7a4dff'], s0: 24, s1: 50, o1: .35}]]],
  ['rosedusk', 'Рожеві сутінки|Rose dusk', ['#2a1030', '#fff0f6', '#ff7aa8', '#ffc9a0', '#12061a'], 'linear-gradient(180deg,#2a1450,#8a3a78 50%,#ff9aa0 80%)', [['body', {x: 30, y: 62, s: 18, c1: '#fff0d0', c2: '#ffa0a0', c3: '#ff7aa0'}], ['clouds', {n: 4, y0: 15, y1: 60, c: '#ffc0d8', a: .25}], ['ridge', {h: 26, c1: '#3a1448', c2: '#1a0824', pts: 18}]]],
  ['emerald', 'Смарагд|Emerald glow', ['#06150f', '#d8ffec', '#3ee89a', '#ffe27a', '#030a07'], 'linear-gradient(160deg,#04100c,#0a2a1e)', [['glow', {g: [[25, 35, 60, '#2dd48a'], [75, 65, 56, '#1aa0a0']], a: .3}], ['orbs', {n: 6, cols: ['#3ee89a', '#7affd9'], s0: 10, s1: 26, o1: .5}]]],
  ['graphite', 'Графіт|Graphite', ['#0e0f12', '#e7e9ee', '#c9ced8', '#f2c14e', '#07080a'], 'linear-gradient(160deg,#0c0d10,#1a1c22)', [['grid', {c: '#c9ced8'}], ['vig', {}]]],
  ['oceanaurora', 'Сяйво над морем|Aurora sea', ['#04121e', '#e6fff8', '#4dffc3', '#78a8ff', '#02080f'], 'linear-gradient(180deg,#02070f,#08213a 55%,#0a2a48 55.1%,#04121e)', [['stars', {n: 60, h: 50}], ['aurora', {n: 2, y: -6}], ['waves', {y: 72, cols: ['#2a8ad0'], n: 3}]]],
  ['bluehour', 'Блакитна година|Blue hour', ['#0c1a3a', '#eaf2ff', '#7ab4ff', '#ffc9a0', '#050c1c'], 'linear-gradient(180deg,#0a1230,#2a4a8a 60%,#c89a9a)', [['clouds', {n: 5, y0: 20, y1: 65, c: '#9ab8f0', a: .22}], ['stars', {n: 30, h: 35}], ['ridge', {h: 22, c1: '#12204a', c2: '#070d20', pts: 20}]]],
  ['cosmicgold', 'Космічне золото|Cosmic gold', ['#0d0a1a', '#fff4dc', '#ffc04d', '#ff8a8a', '#06040e'], 'radial-gradient(ellipse at 50% 40%,#2a1a40,#0d0a1a 62%)', [['stars', {n: 80, cols: ['#fff3cf', '#ffd27a', '#ffffff']}], ['glow', {g: [[50, 50, 70, '#ffb04d']], a: .22}], ['comets', {n: 5, c: '#ffd27a'}]]],
  /* 3.96: NEW TYPES: a live sky, canvas scenes (hyperjump, constellations, code rain), mesh gradients, rain on glass */
  ['skyday', 'Небо за часом доби|Sky of the day', ['#0c1a3a', '#eaf2ff', '#7ab4ff', '#ffc27a', '#050c1c'], 'linear-gradient(180deg,#0c1840,#0a1030)', [['sky', {}]]],
  ['meshaur', 'Мереживо сяйва|Aurora mesh', ['#071a22', '#e8fff8', '#27e0c0', '#b78bff', '#030d12'], '#071a22', [['mesh', {cols: ['#27e0c0', '#4d7bff', '#b78bff', '#59f0a0']}], ['vig', {}]]],
  ['meshsun', 'Мереживо заходу|Sunset mesh', ['#2a0f2a', '#fff0e6', '#ff7a5c', '#ffd27a', '#12061a'], '#2a0f2a', [['mesh', {cols: ['#ff4fb0', '#ff8a3d', '#ffd27a', '#8a4dff']}], ['vig', {}]]],
  ['meshsea', 'Мереживо глибини|Deep mesh', ['#041a2c', '#e0f6ff', '#35c8ff', '#7affd9', '#020c15'], '#041a2c', [['mesh', {cols: ['#35c8ff', '#2a5cff', '#27e0c0', '#6a4dff']}], ['vig', {}]]],
  ['glassrain', 'Дощ на склі|Rain on glass', ['#0b1220', '#e2ecf7', '#ffb347', '#7ab4ff', '#05080f'], 'linear-gradient(180deg,#070c16,#16233a)', [['orbs', {n: 14, cols: ['#ffb347', '#ff6a8a', '#7ab4ff', '#ffe27a'], s0: 6, s1: 18, o0: .25, o1: .7}], ['drops', {n: 30}], ['vig', {}]]],
  /* 3.97: LEGENDARY wallpapers: the 6th field = the challenge that opens it (11 = all of them); see challenge.js */
  ['lsprint', 'Комета|Comet', ['#03060f', '#eaf6ff', '#7ae8ff', '#ffffff', '#010308'], 'radial-gradient(ellipse at 30% 40%,#0a1a38,#03060f 70%)', [['stars', {n: 110}], ['comets', {n: 8, c: '#7ae8ff'}], ['aurora', {n: 2, cols: ['#7ae8ff', '#6a8bff']}]], 9],
  /* 3.98b: ten more wallpapers, all for COINS (see LG) */
  /* 1.11: 16 NEW ULTRA-AESTHETIC SCENES */
  ['matrixpulse', 'Матриця Код-Хвиля|Matrix wave', ['#020c06', '#d5ffe6', '#00ff66', '#aaff00', '#010603'], 'radial-gradient(ellipse at 50% 80%,#062412,#020c06 70%)', [['matrixpulse', {}], ['vig', {}]]],
  ['cyberhex', 'Кібер-Щит|Hex shield', ['#030a16', '#e0f4ff', '#00d0ff', '#0077ff', '#01050d'], 'radial-gradient(ellipse at 50% 50%,#061e38,#030a16 72%)', [['grid', {c: '#00d0ff'}], ['cyberhex', {}], ['vig', {}]]],
  ['sakurashrine', 'Храм Сакури|Sakura shrine', ['#1a061c', '#fff0f8', '#ff78b8', '#ffdfa0', '#0d020e'], 'linear-gradient(180deg,#18051a,#360c38 50%,#5a164c 75%,#1c051a)', [['body', {x: 50, y: 38, s: 30, c1: '#fff9e8', c2: '#ffd4c0', c3: '#ffa8a0'}], ['sakurashrine', {}], ['parts', {k: 'petal', n: 40, cols: ['#ff99c8', '#ffb3d9', '#ffe6f2']}], ['vig', {}]]],
  ['portal', 'Квантовий портал|Quantum portal', ['#040212', '#eafcff', '#00f0ff', '#aa44ff', '#02010a'], 'radial-gradient(ellipse at 50% 50%,#100a36,#040212 72%)', [['stars', {n: 80}], ['portal', {}], ['vig', {}]]],
  ['zenwater', 'Дзен Водоспад|Zen cascade', ['#051210', '#eafff5', '#4de6b0', '#ffc266', '#020a08'], 'linear-gradient(180deg,#041410,#0a2a22 65%,#04120e)', [['rays', {c: '#80ffd0', a: .14}], ['zenwater', {}], ['parts', {k: 'petal', n: 20, cols: ['#ffb7d0', '#ffd0e0']}], ['vig', {}]]],
  ['stargate', 'Зоряна брама|Stargate', ['#030510', '#e6f7ff', '#33bbee', '#88ddff', '#010208'], 'radial-gradient(ellipse at 50% 50%,#081836,#030510 70%)', [['stars', {n: 100}], ['stargate', {}], ['vig', {}]]],
  ['nebulaforge', 'Зоряна кузня|Nebula forge', ['#0a0418', '#fff0ff', '#ff44aa', '#44aaff', '#05020c'], 'radial-gradient(ellipse at 50% 50%,#200a40,#0a0418 72%)', [['stars', {n: 130, cols: ['#ffffff', '#ffb0e0', '#b0e0ff']}], ['nebulaforge', {}], ['vig', {}]]],
  /* 1.11: new wallpapers */
  ['pinkgalaxy', 'Рожева галактика|Pink galaxy', ['#14061c', '#ffeefa', '#ff6ad5', '#ffb3e6', '#0a0310'], 'radial-gradient(ellipse at 50% 50%,#3a0f48,#14061c 68%)', [['stars',{n:110,cols:['#ffffff','#ffc2ee']}],['glow',{g:[[40,45,70,'#ff4fb0'],[63,58,60,'#8a4dff']],a:.3}],['orbs',{n:8,cols:['#ff6ad5','#a06bff'],s0:20,s1:48,o1:.45}],['comets',{n:3,c:'#ffd0f4'}],['vig',{}]]],
  ['blueplanet', 'Блакитна планета|Blue world', ['#030814', '#e8f3ff', '#4fb0ff', '#9fe0ff', '#01040c'], 'linear-gradient(180deg,#01030a,#06122e)', [['stars',{n:120}],['body',{x:50,y:142,s:135,c1:'#5fb4ff',c2:'#1d58b0',c3:'#08224f'}],['glow',{g:[[50,100,90,'#3fa0ff']],a:.25}],['comets',{n:4,c:'#cfe6ff'}]]],
  ['redplanet', 'Червоний Марс|Red Mars', ['#140805', '#ffece4', '#ff7a4d', '#ffc08a', '#080302'], 'linear-gradient(180deg,#0a0302,#2a0e08)', [['stars',{n:90,h:70}],['body',{x:28,y:138,s:115,c1:'#e8693f',c2:'#9a301a',c3:'#401309'}],['parts',{k:'dust',n:24,cols:['#ff9a66']}],['vig',{}]]],
  ['eclipse', 'Затемнення|Solar eclipse', ['#050304', '#fff3e0', '#ffb84d', '#ffd98a', '#020102'], 'radial-gradient(ellipse at 50% 40%,#2a1a08,#050304 70%)', [['stars',{n:70}],['rays',{c:'#ffcf80',a:.12}],['glow',{g:[[50,42,36,'#ffb84d']],a:.55}],['body',{x:50,y:42,s:15,c1:'#0b0a0a',c2:'#050505',c3:'#000000'}],['vig',{}]]],
  ['twinmoons', 'Два місяці|Twin moons', ['#070b22', '#eaf0ff', '#9db4ff', '#ffe0a8', '#03050f'], 'linear-gradient(180deg,#04061a,#101c4a 75%,#1a2a66)', [['stars',{n:100,h:80}],['body',{x:30,y:28,s:12,c1:'#fffdf0',c2:'#e0dcc6',c3:'#bdb8a0'}],['body',{x:72,y:40,s:7,c1:'#ffd9c0',c2:'#d9a080',c3:'#a06a50'}],['ridge',{h:20,c1:'#0a1232',c2:'#03050f'}]]],
  ['deepspace', 'Глибокий космос|Deep space', ['#010206', '#e8eeff', '#7a9bff', '#ffffff', '#000103'], 'radial-gradient(ellipse at 50% 50%,#070b1c,#010206 75%)', [['stars',{n:190,cols:['#ffffff','#c8d6ff','#ffe9c8']}],['comets',{n:2}]]],
  ['redgiant', 'Червоний гігант|Red giant', ['#120402', '#fff0e8', '#ff6a3a', '#ffb080', '#070101'], 'radial-gradient(ellipse at 70% 35%,#4a1208,#120402 66%)', [['stars',{n:80}],['glow',{g:[[70,35,60,'#ff4a1a']],a:.4}],['body',{x:70,y:35,s:22,c1:'#ffc09a',c2:'#ff5a2a',c3:'#9a1a08'}],['parts',{k:'ember',n:26,cols:['#ff8a4d','#ffcc66']}],['vig',{}]]],
  ['bluenebula', 'Синя туманність|Blue nebula', ['#050a22', '#eaf2ff', '#4d8cff', '#7ae0ff', '#02040f'], 'radial-gradient(ellipse at 35% 40%,rgba(50,110,255,.4),transparent 58%),radial-gradient(ellipse at 70% 65%,rgba(60,220,255,.25),transparent 60%),#050a22', [['stars',{n:100}],['glow',{g:[[34,40,70,'#3d7bff'],[70,64,60,'#35d8ff']],a:.28}],['comets',{n:3,c:'#bfe0ff'}]]],
  ['greennebula', 'Зелена туманність|Green nebula', ['#04140f', '#e8fff4', '#3dffae', '#b6ffd9', '#020a07'], 'radial-gradient(ellipse at 50% 50%,#0a3a2a,#04140f 70%)', [['stars',{n:90}],['glow',{g:[[40,45,70,'#22ffa0'],[66,58,55,'#35c8ff']],a:.25}],['orbs',{n:6,cols:['#3dffae','#35c8ff'],s0:20,s1:44,o1:.4}]]],
  ['cosmicdawn', 'Космічний світанок|Cosmic dawn', ['#0a0820', '#fff1e0', '#ffb066', '#ff7ab0', '#04030e'], 'linear-gradient(180deg,#05040f,#2a1450 60%,#7a2a5a 85%,#ff8a5a)', [['stars',{n:110,h:65}],['body',{x:50,y:128,s:150,c1:'#ffe6b0',c2:'#ff9a5a',c3:'#7a2a50'}],['rays',{c:'#ffb070',a:.14}],['vig',{}]]],
  ['asteroids', 'Астероїдне поле|Asteroid field', ['#070810', '#e8ecf5', '#8fa0c0', '#ffd09a', '#03040a'], 'radial-gradient(ellipse at 50% 60%,#14182a,#070810 70%)', [['stars',{n:110}],['shapes',{n:14,c:'#8a94ac'}],['comets',{n:4,c:'#ffe0b0'}]]],
  ['milkyway', 'Чумацький Шлях|Milky Way', ['#04061a', '#eef2ff', '#a8b8ff', '#ffe2b0', '#02030c'], 'linear-gradient(180deg,#02030c,#0a1030 80%,#141c48)', [['stars',{n:200,h:85,cols:['#ffffff','#cfd8ff','#ffe9c8']}],['glow',{g:[[50,40,90,'#7a8cff'],[30,55,60,'#ff9ad0'],[72,30,55,'#9affd8']],a:.18}],['comets',{n:5,c:'#ffffff',ang:140}],['ridge',{h:18,c1:'#070b22',c2:'#02030a'}]]],
  ['violetstars', 'Фіолетові зорі|Violet stars', ['#0e0624', '#f3eaff', '#b57bff', '#ff9ad5', '#05020f'], 'radial-gradient(ellipse at 50% 100%,#3a1480,#0e0624 66%)', [['stars',{n:130,cols:['#ffffff','#e0c8ff']}],['orbs',{n:7,cols:['#b57bff','#ff7ac8'],s0:16,s1:40,o1:.4}]]],
  ['neonpinkgrid', 'Рожева сітка|Pink grid', ['#12031c', '#ffe8f8', '#ff3fd0', '#34e8ff', '#07010d'], 'linear-gradient(180deg,#07010d,#1c0630 70%,#2a0a44)', [['stars',{n:40,h:50}],['grid',{c:'#ff3fd0'}],['scan',{c:'#ff3fd0'}],['vig',{}]]],
  ['bluegrid', 'Синя сітка|Blue grid', ['#020a1c', '#e6f2ff', '#2d8cff', '#35e8ff', '#01040c'], 'linear-gradient(180deg,#010510,#06173a 70%,#0a2250)', [['stars',{n:40,h:50}],['grid',{c:'#2d8cff'}],['scan',{c:'#35e8ff'}],['vig',{}]]],
  ['vaporwave', 'Вейпорвейв|Vaporwave', ['#1a0430', '#ffeefa', '#ff4fd8', '#35e8ff', '#0a0116'], 'linear-gradient(180deg,#14033a,#4a0a6a 55%,#ff5aa8 56%,#2a0848)', [['stars',{n:50,h:50}],['body',{x:50,y:54,s:26,c1:'#fff0a0',c2:'#ff9ad5',c3:'#ff4fb0'}],['grid',{c:'#ff4fd8'}],['vig',{}]]],
  ['nightdrive', 'Нічна траса|Night drive', ['#0a0618', '#fff0ff', '#ff3fa8', '#35d8ff', '#04020c'], 'linear-gradient(180deg,#0a0420,#220a46 60%,#0a0418)', [['stars',{n:50,h:45}],['city',{h:34,c1:'#150a2c',c2:'#080312',lc:'#ff6ad0'}],['grid',{c:'#35d8ff'}],['vig',{}]]],
  ['cyberdawn', 'Кібер-світанок|Cyber dawn', ['#0a0a24', '#fff0f4', '#ff6a8a', '#4de0ff', '#04040f'], 'linear-gradient(180deg,#0a0a30,#3a1060 55%,#ff6a8a)', [['stars',{n:50,h:45}],['city',{h:42,c1:'#12102e',c2:'#07061a',lc:'#4de0ff',hh:1.1}],['glow',{g:[[50,70,70,'#ff6a8a']],a:.3}],['vig',{}]]],
  ['synthgreen', 'Зелений синтвейв|Green synth', ['#03140a', '#e8fff0', '#2dff7a', '#b8ffd0', '#010a05'], 'linear-gradient(180deg,#010a05,#06281a)', [['grid',{c:'#2dff7a'}],['scan',{c:'#2dff7a'}],['vig',{}]]],
  ['cyberpurple', 'Кібер-фіолет|Cyber purple', ['#0c0420', '#f2e8ff', '#a05dff', '#35e8ff', '#05020f'], '#0c0420', [['mesh',{cols:['#a05dff','#35e8ff','#ff4fd8','#4d6bff']}],['scan',{c:'#a05dff'}],['vig',{}]]],
  ['foggymtn', 'Гори в тумані|Foggy mountains', ['#0e1824', '#eaf2fa', '#8ab4d8', '#ffd9a8', '#060c12'], 'linear-gradient(180deg,#1a2a3c,#3a5470 60%,#7a98b0)', [['clouds',{n:5,y0:10,y1:55,c:'#c8d8e8',a:.25}],['ridge',{h:42,c1:'#34506a',c2:'#1a2c3c',pts:14}],['ridge',{h:30,c1:'#243c52',c2:'#10202e',j:8}],['ridge',{h:16,c1:'#14283a',c2:'#08121c',j:12}]]],
  ['goldenhour', 'Золота година|Golden hour', ['#2a1408', '#fff2dc', '#ffb347', '#ff7a4d', '#120802'], 'linear-gradient(180deg,#3a1c2a,#c8602a 55%,#ffcf80)', [['body',{x:50,y:55,s:20,c1:'#fffbe0',c2:'#ffe08a',c3:'#ffb347'}],['rays',{c:'#ffd27a',a:.16}],['clouds',{n:4,y0:15,y1:50,c:'#ffb090',a:.3}],['ridge',{h:26,c1:'#3a1a14',c2:'#1a0a06'}],['vig',{}]]],
  ['thunder', 'Нічна гроза|Night thunder', ['#060a14', '#e6eeff', '#6a9aff', '#d8e4ff', '#02040a'], 'linear-gradient(180deg,#03060e,#0c1424 70%,#060a14)', [['clouds',{n: 4,y0:0,y1:45,c:'#5a6e94',a:.3}],['flash',{c:'#d8e4ff'}],['parts',{k:'rain',n: 41,cols:['#a9c4e6']}],['ridge',{h:14,c1:'#070c18',c2:'#020408'}],['vig',{}]]],
  ['blizzard', 'Заметіль|Blizzard', ['#0c1622', '#f2f8ff', '#9ad0ff', '#ffffff', '#050a10'], 'linear-gradient(180deg,#0a1420,#2a3c52)', [['clouds',{n: 3,y0:0,y1:60,c:'#b8c8d8',a:.25}],['parts',{k:'snow',n: 45,cols:['#ffffff','#d8ecff']}],['vig',{}]]],
  ['cherryrain', 'Сакура під дощем|Cherry in rain', ['#1a0c18', '#ffeef6', '#ff8ab8', '#ffd0e4', '#0a040a'], 'linear-gradient(180deg,#1a0c20,#3a1838 70%,#241024)', [['clouds',{n: 3,y0:0,y1:40,c:'#8a5a80',a:.25}],['parts',{k:'petal',n: 22,cols:['#ffb7d0','#ff8ab8']}],['parts',{k:'rain',n: 22,cols:['#d8b0d0']}],['vig',{}]]],
  ['seabreeze', 'Морський бриз|Sea breeze', ['#06182a', '#eaf8ff', '#4dc8ff', '#ffe0a8', '#02080f'], 'linear-gradient(180deg,#0a2a4a,#2a7aa8 50%,#0a2a48 50.1%,#04162a)', [['clouds',{n:4,y0:5,y1:40,c:'#e8f4ff',a:.25}],['waves',{y:68,cols:['#2a8ac8','#4dc8ff'],n:4}]]],
  ['tropicsunset', 'Тропічний захід|Tropical sunset', ['#2a0a1a', '#fff0e4', '#ff6a5a', '#ffcf66', '#120408'], 'linear-gradient(180deg,#4a1450,#d8465a 45%,#ffb85a 55%,#2a0a30 55.1%,#14041c)', [['body',{x:50,y:55,s:15,c1:'#fff6c0',c2:'#ffcf66',c3:'#ff8a4d'}],['clouds',{n:4,y0:10,y1:45,c:'#ff8a8a',a:.3}],['waves',{y:70,cols:['#ff8a5a','#c8465a'],n:3}]]],
  ['purplemtn', 'Фіолетові гори|Purple mountains', ['#140a28', '#f2eaff', '#a07aff', '#ffb0d8', '#07030f'], 'linear-gradient(180deg,#1a0c3a,#5a2a7a 60%,#ff8ab0)', [['stars',{n:50,h:40}],['body',{x:70,y:34,s:10,c1:'#fff4e0',c2:'#ffd0b0',c3:'#ffa080'}],['ridge',{h:36,c1:'#3a1a5a',c2:'#1a0a30',pts:12}],['ridge',{h:24,c1:'#2a1048',c2:'#12061e',j:8}],['ridge',{h:12,c1:'#1a0a30',c2:'#080310',j:12}]]],
  ['forestfly', 'Світлячки в лісі|Forest fireflies', ['#04100a', '#eaffe8', '#8aff5a', '#ffe66a', '#020804'], 'linear-gradient(180deg,#02080a,#0a2418 80%,#06140c)', [['stars',{n:40,h:35}],['ridge',{h:30,c1:'#0a2216',c2:'#030a06',pts:20}],['ridge',{h:18,c1:'#06160e',c2:'#020804',j:12}],['flies',{n:34}],['vig',{}]]],
  ['autumnleaves', 'Осіннє листя|Autumn leaves', ['#1a0c04', '#fff0dc', '#ff8a2a', '#ffc24d', '#0a0502'], 'linear-gradient(180deg,#2a1408,#5a2a10 70%,#2a1206)', [['rays',{c:'#ffb050',a:.12}],['parts',{k:'petal',n:36,cols:['#ff8a2a','#d8501a','#ffc24d']}],['vig',{}]]],
  ['icelandaurora', 'Ісландія|Iceland aurora', ['#030c18', '#e6fff8', '#3dffb8', '#7a9aff', '#01050c'], 'linear-gradient(180deg,#02060e,#06182c 75%,#0a2238)', [['stars',{n:100,h:70}],['aurora',{n:4,cols:['#3dffb8','#7a9aff','#c58bff']}],['ridge',{h:22,c1:'#06121c',c2:'#02080e',pts:18}],['vig',{}]]],
  ['dunes', 'Дюни|Dunes', ['#2a1808', '#fff2dc', '#ffb060', '#ffd89a', '#120a02'], 'linear-gradient(180deg,#5a3418,#e8a050 55%,#ffd89a)', [['body',{x:75,y:30,s:11,c1:'#fffbe8',c2:'#ffe8b0',c3:'#ffcf80'}],['ridge',{h:30,c1:'#c8803a',c2:'#6a3a14',pts:8}],['ridge',{h:18,c1:'#a8602a',c2:'#4a2408',j:6}],['parts',{k:'dust',n:18,cols:['#ffd89a']}]]],
  ['canyon', 'Каньйон|Red canyon', ['#240c06', '#fff0e6', '#ff7a4d', '#ffc08a', '#100402'], 'linear-gradient(180deg,#4a1a10,#c8502a 60%,#ffb070)', [['clouds',{n:3,y0:5,y1:35,c:'#ffb090',a:.25}],['ridge',{h:34,c1:'#8a2a14',c2:'#3a1008',pts:9}],['ridge',{h:20,c1:'#5a1a0c',c2:'#240804',j:8}]]],
  ['stormsea', 'Штормове море|Stormy sea', ['#06101a', '#e6f0fa', '#5a9ad0', '#d8e8f8', '#02060a'], 'linear-gradient(180deg,#0a141e,#1a2c3c 50%,#08141e 50.1%,#040a12)', [['clouds',{n: 6,y0:0,y1:48,c:'#506478',a:.34}],['flash',{c:'#d8e8f8'}],['waves',{y:66,cols:['#3a6a98','#5a9ad0'],n:4}],['parts',{k:'rain',n: 37,cols:['#a9c4e6']}]]],
  ['moonrain', 'Дощ під місяцем|Moon rain', ['#08101e', '#e8f0ff', '#8ab0e8', '#ffeec8', '#03060e'], 'linear-gradient(180deg,#050a18,#12203a)', [['body',{x:68,y:24,s:11,c1:'#fffdf0',c2:'#e6e0c4',c3:'#c8c2a6'}],['clouds',{n: 3,y0:10,y1:45,c:'#5a6e94',a:.28}],['parts',{k:'rain',n: 42,cols:['#a9c4e6']}],['vig',{}]]],
  ['pastelwaves', 'Пастельні хвилі|Pastel waves', ['#f2eaff', '#2a1f40', '#a88aff', '#ff9ac8', '#e4d8f8'], 'linear-gradient(180deg,#f6eeff,#ffe4f0 60%,#e0e8ff)', [['waves',{y:62,cols:['#c8b0ff','#ffb8e0','#b0d0ff'],n:4}]]],
  ['softblobs', 'М’які плями|Soft blobs', ['#fff4ec', '#3a2a24', '#ff8a6a', '#ffc08a', '#f8e6da'], 'linear-gradient(135deg,#fff4ec,#ffe0d0)', [['orbs',{n:9,cols:['#ff9a7a','#ffc08a','#ffb0c8'],s0:30,s1:70,o0:.3,o1:.6}]]],
  ['goldwaves', 'Золоті хвилі|Golden waves', ['#140e04', '#fff4dc', '#ffc04d', '#ff9a3d', '#080502'], 'linear-gradient(180deg,#0a0602,#241608)', [['waves',{y:60,cols:['#ffc04d','#c88a2a'],n:4}],['parts',{k:'dust',n:20,cols:['#ffd27a']}],['vig',{}]]],
  ['crimsonmesh', 'Багряне мереживо|Crimson mesh', ['#18040a', '#ffe8ee', '#ff3a5a', '#ff9a6a', '#0a0205'], '#18040a', [['mesh',{cols:['#ff3a5a','#ff7a3d','#8a1a4d','#ffb04d']}],['vig',{}]]],
  ['lavender', 'Лаванда|Lavender', ['#f0eaff', '#2a2048', '#9a7aff', '#ffa8d8', '#e2d8f6'], 'linear-gradient(180deg,#f4eeff,#ddd0ff)', [['orbs',{n:7,cols:['#b89aff','#e0b0ff','#ffc0e8'],s0:30,s1:66,o0:.25,o1:.5}]]],
  ['mintfresh', 'М’ятна свіжість|Fresh mint', ['#e8fff4', '#16382c', '#2dc88a', '#8affd0', '#d4f4e4'], 'linear-gradient(180deg,#eefff8,#c8f4e0)', [['waves',{y:66,cols:['#8af0c8','#4dd8a0'],n:3}],['parts',{k:'bubble',n:16,cols:['#4dd8a0']}]]],
  ['inkblue', 'Синій атрамент|Ink blue', ['#040a1c', '#e6efff', '#4d7bff', '#8ab4ff', '#02050f'], '#040a1c', [['mesh',{cols:['#1a3a9a','#4d7bff','#0a1a50','#2a5cff']}],['vig',{}]]],
  ['neonshapes', 'Неонові фігури|Neon shapes', ['#0a0618', '#f2eaff', '#ff4fd8', '#35e8ff', '#04020c'], 'linear-gradient(180deg,#08041a,#1a0a3a)', [['shapes',{n:14,c:'#ff4fd8'}],['shapes',{n:10,c:'#35e8ff'}],['vig',{}]]],
  ['bubbles', 'Бульбашки|Bubbles', ['#04202a', '#e6fbff', '#4de0ff', '#a8f0ff', '#02101a'], 'linear-gradient(180deg,#04202e,#0a4a5a)', [['rays',{c:'#80f0ff',a:.12}],['parts',{k:'bubble',n:36,cols:['#b8f4ff','#80e8ff']}],['vig',{}]]],
  ['amoled', 'Чорний AMOLED|Pure black', ['#000000', '#e8e8e8', '#8a9bb0', '#ffffff', '#000000'], '#000000', [['stars',{n:30,cols:['#ffffff','#8a9bb0']}]]],
  ['peach', 'Персик|Peach', ['#fff0e8', '#3a241c', '#ff8a5a', '#ffb89a', '#f8dcd0'], 'linear-gradient(180deg,#fff2ea,#ffd4c0)', [['clouds',{n:4,y0:10,y1:60,c:'#ffffff',a:.5}],['orbs',{n:5,cols:['#ffb89a','#ff8a5a'],s0:30,s1:60,o0:.2,o1:.4}]]],
  ['oilspill', 'Нафтова пляма|Oil slick', ['#08061a', '#f2eaff', '#7a5aff', '#35e8c8', '#03020c'], '#08061a', [['mesh',{cols:['#7a5aff','#35e8c8','#ff4fb0','#ffd24d']}],['orbs',{n:6,cols:['#7a5aff','#35e8c8'],s0:30,s1:70,o1:.35}],['vig',{}]]],
  ['matgraphite', 'Графіт|Graphite', ['#14161b', '#e7eaf0', '#8fb4ff', '#ffffff', '#07080b'], 'radial-gradient(ellipse at 50% 0%,#1d2027,#14161b 70%)', [['vig',{}]]],
  ['matmidnight', 'Північ|Midnight', ['#0b111f', '#e6ecfa', '#6aa9ff', '#ffffff', '#07080b'], 'radial-gradient(ellipse at 50% 0%,#131c33,#0b111f 70%)', [['vig',{}]]],
  ['matplum', 'Темна слива|Dark plum', ['#180f1f', '#f0e8f6', '#d58bff', '#ffffff', '#07080b'], 'radial-gradient(ellipse at 50% 0%,#27162f,#180f1f 70%)', [['vig',{}]]],
  ['matforest', 'Темний ліс|Dark forest', ['#0d1914', '#e6f2ec', '#58d6a0', '#ffffff', '#07080b'], 'radial-gradient(ellipse at 50% 0%,#15281f,#0d1914 70%)', [['vig',{}]]],
  ['matwine', 'Бордо|Burgundy', ['#1b0d11', '#f6e9eb', '#ff7a8a', '#ffffff', '#07080b'], 'radial-gradient(ellipse at 50% 0%,#2c1519,#1b0d11 70%)', [['vig',{}]]],
  ['matmocha', 'Мокко|Mocha', ['#1c1713', '#f3ece4', '#e0b184', '#ffffff', '#07080b'], 'radial-gradient(ellipse at 50% 0%,#2a221b,#1c1713 70%)', [['vig',{}]]],
  ['matslate', 'Сланець|Slate', ['#151a21', '#e8eef2', '#7ee0d4', '#ffffff', '#07080b'], 'radial-gradient(ellipse at 50% 0%,#1f2833,#151a21 70%)', [['vig',{}]]],
  ['matnavy', 'Темно-синій|Navy', ['#09132a', '#e4eefb', '#5cc8ff', '#ffffff', '#07080b'], 'radial-gradient(ellipse at 50% 0%,#0f1f40,#09132a 70%)', [['vig',{}]]],
  ['matteal', 'Глибока бірюза|Deep teal', ['#0a191c', '#e4f3f2', '#4fe0d0', '#ffffff', '#07080b'], 'radial-gradient(ellipse at 50% 0%,#10292e,#0a191c 70%)', [['vig',{}]]],
  ['matindigo', 'Індиго|Indigo', ['#110e25', '#ebe8fb', '#9a8cff', '#ffffff', '#07080b'], 'radial-gradient(ellipse at 50% 0%,#1b1642,#110e25 70%)', [['vig',{}]]],
  ['matolive', 'Олива|Olive', ['#14160d', '#eef1e0', '#c3d96a', '#ffffff', '#07080b'], 'radial-gradient(ellipse at 50% 0%,#1f2414,#14160d 70%)', [['vig',{}]]],
  ['matrose', 'Пудрова ніч|Dusty rose night', ['#1b1317', '#f6e9ef', '#ff9ec4', '#ffffff', '#07080b'], 'radial-gradient(ellipse at 50% 0%,#2b1c25,#1b1317 70%)', [['vig',{}]]],
  /* ARENA part 42: 100 light wallpapers (CSS only, no canvas): see extras/arena/ARENA-REPORT.md */
  ['gx1', 'Матова · Нефрит 1|Matte · Jade 1', ['#293e37', '#e7eeea', '#7fb89b', '#d49a79', '#0b1512'], 'linear-gradient(160deg,#293e37,#0b1512)', [['vig', {}]]],
  ['gb1', 'Сяйво · Нефрит 1|Glow · Jade 1', ['#20352a', '#eaf2ec', '#80be97', '#dba17d', '#09150e'], 'linear-gradient(180deg,#101f17,#09150e 85%)', [['glow', {g: [[28, 36, 70, '#80be97'], [72, 64, 62, '#dba17d']], a: 0.26}], ['vig', {}]]],
  ['gm1', 'Мереживо · Індиго 1|Mesh · Indigo 1', ['#2b2940', '#eeeaf7', '#9e98ce', '#da9aa4', '#111022'], '#2b2940', [['mesh', {cols: ['#9e98ce', '#da9aa4', '#d147c2'], a: 0.38}], ['vig', {}]]],
  ['gs1', 'Зоряна · Нефрит 1|Starlit · Jade 1', ['#1b2f3a', '#e8f6f3', '#5fe3c0', '#e59ad8', '#0a161c'], 'linear-gradient(180deg,#0a161c,#1b2f3a 80%)', [['stars', {n: 56, h: 85, cols: ['#ffffff', '#e8f6f3', '#5fe3c0']}], ['glow', {g: [[50, 110, 90, '#5fe3c0']], a: 0.22}]]],
  ['gh1', 'Гори · Жар 1|Ridge · Ember 1', ['#251c1a', '#f6ebe9', '#de6d4d', '#e67366', '#1a0e0b'], 'linear-gradient(180deg,#1a0e0b,#251c1a 70%,#563229)', [['stars', {n: 40, h: 55, cols: ['#ffffff', '#f6ebe9']}], ['body', {x: 82, y: 28, s: 10, c1: '#f6ebe9', c2: '#de6d4d', c3: '#de6d4d'}], ['ridge', {h: 30, c1: '#291814', c2: '#1a0e0b', pts: 18, j: 12}], ['ridge', {h: 17, c1: '#1b110e', c2: '#1a0e0b', pts: 20, j: 9}], ['vig', {}]]],
  ['go1', 'Боке · Ціан 1|Bokeh · Cyan 1', ['#302916', '#f5f0ea', '#55cbed', '#d58879', '#0a0907'], 'radial-gradient(ellipse at 50% 40%,#302916,#0a0907 75%)', [['orbs', {n: 6, cols: ['#55cbed', '#d58879'], s0: 20, s1: 46, o0: 0.2, o1: 0.5}], ['vig', {}]]],
  ['gx2', 'Матова · Синь 2|Matte · Blue 2', ['#edf3e7', '#263716', '#272b89', '#b45322', '#f2f4ee'], 'linear-gradient(160deg,#f2f6ee,#edf3e7)', []],
  ['gb2', 'Сяйво · Лайм 2|Glow · Lime 2', ['#2b2b1a', '#f5f6e7', '#71e946', '#e2b08c', '#15150f'], 'linear-gradient(180deg,#19190d,#15150f 85%)', [['glow', {g: [[28, 36, 70, '#71e946'], [72, 64, 62, '#e2b08c']], a: 0.26}], ['vig', {}]]],
  ['gm2', 'Мереживо · Синь 2|Mesh · Blue 2', ['#2c311d', '#f2f6ea', '#8ba5ee', '#e5b882', '#151611'], '#2c311d', [['mesh', {cols: ['#8ba5ee', '#e5b882', '#ad47d1'], a: 0.38}], ['vig', {}]]],
  ['gs2', 'Зоряна · Маджента 2|Starlit · Magenta 2', ['#25301c', '#f0f5e8', '#ee4de2', '#de9581', '#101909'], 'linear-gradient(180deg,#101909,#25301c 80%)', [['stars', {n: 56, h: 85, cols: ['#ffffff', '#f0f5e8', '#ee4de2']}], ['glow', {g: [[50, 110, 90, '#ee4de2']], a: 0.22}]]],
  ['gh2', 'Гори · Зелень 2|Ridge · Green 2', ['#182217', '#e7f3e5', '#80d47a', '#d9a97d', '#0c160b'], 'linear-gradient(180deg,#0c160b,#182217 70%,#2d5629)', [['stars', {n: 40, h: 55, cols: ['#ffffff', '#e7f3e5']}], ['body', {x: 82, y: 28, s: 10, c1: '#e7f3e5', c2: '#80d47a', c3: '#80d47a'}], ['ridge', {h: 30, c1: '#162914', c2: '#0c160b', pts: 18, j: 12}], ['ridge', {h: 17, c1: '#0f1b0e', c2: '#0c160b', pts: 20, j: 9}], ['vig', {}]]],
  ['go2', 'Боке · Фіалка 2|Bokeh · Violet 2', ['#132114', '#f2f8f1', '#b464f0', '#eaac73', '#0b130c'], 'radial-gradient(ellipse at 50% 40%,#132114,#0b130c 75%)', [['orbs', {n: 6, cols: ['#b464f0', '#eaac73'], s0: 20, s1: 46, o0: 0.2, o1: 0.5}], ['vig', {}]]],
  ['gx3', 'Матова · Зелень 3|Matte · Green 3', ['#264828', '#f0f9ef', '#68df70', '#d99a77', '#0f1b10'], 'linear-gradient(160deg,#264828,#0f1b10)', [['vig', {}]]],
  ['gb3', 'Сяйво · Олива 3|Glow · Olive 3', ['#eee5f3', '#1d1323', '#6c752f', '#a92c1c', '#f0e8f4'], 'linear-gradient(160deg,#f3eef6,#eee5f3)', [['orbs', {n: 6, cols: ['#6c752f', '#a92c1c'], s0: 30, s1: 66, o0: 0.22, o1: 0.5}]]],
  ['gm3', 'Мереживо · Лазур 3|Mesh · Azure 3', ['#1c2b28', '#e5f2ef', '#89acdd', '#dfc185', '#0f1c1a'], '#1c2b28', [['mesh', {cols: ['#89acdd', '#dfc185', '#9847d1'], a: 0.38}], ['vig', {}]]],
  ['gs3', 'Зоряна · Жар 3|Starlit · Ember 3', ['#112a25', '#eff3f2', '#eb926d', '#e98373', '#0c1916'], 'linear-gradient(180deg,#0c1916,#112a25 80%)', [['stars', {n: 56, h: 85, cols: ['#ffffff', '#eff3f2', '#eb926d']}], ['glow', {g: [[50, 110, 90, '#eb926d']], a: 0.22}]]],
  ['gh3', 'Гори · Олива 3|Ridge · Olive 3', ['#202b43', '#e5e9ed', '#c5d968', '#e78b6e', '#0c0e14'], 'linear-gradient(180deg,#0c0e14,#202b43 70%,#293756)', [['stars', {n: 40, h: 55, cols: ['#ffffff', '#e5e9ed']}], ['body', {x: 82, y: 24, s: 10, c1: '#e5e9ed', c2: '#c5d968', c3: '#c5d968'}], ['ridge', {h: 30, c1: '#141b29', c2: '#0c0e14', pts: 18, j: 12}], ['ridge', {h: 17, c1: '#0e121b', c2: '#0c0e14', pts: 20, j: 9}], ['vig', {}]]],
  ['go3', 'Боке · Олива 3|Bokeh · Olive 3', ['#151421', '#efeff4', '#e3ef79', '#e2956b', '#07060e'], 'radial-gradient(ellipse at 50% 40%,#151421,#07060e 75%)', [['orbs', {n: 6, cols: ['#e3ef79', '#e2956b'], s0: 20, s1: 46, o0: 0.2, o1: 0.5}], ['vig', {}]]],
  ['gx4', 'Матова · Лайм 4|Matte · Lime 4', ['#1e1835', '#e1e0ec', '#78e44a', '#e38776', '#110e1b'], 'linear-gradient(160deg,#1e1835,#110e1b)', [['vig', {}]]],
  ['gb4', 'Сяйво · Фіалка 4|Glow · Violet 4', ['#1b1d2d', '#e4e7f4', '#a65bd6', '#de877a', '#0b0d16'], 'linear-gradient(180deg,#0d0f1a,#0b0d16 85%)', [['glow', {g: [[28, 36, 70, '#a65bd6'], [72, 64, 62, '#de877a']], a: 0.26}], ['vig', {}]]],
  ['gm4', 'Мереживо · Золото 4|Mesh · Gold 4', ['#efeee0', '#26280f', '#926a1c', '#9d3a29', '#eeede2'], 'linear-gradient(160deg,#f6f6ee,#efeee0)', [['orbs', {n: 6, cols: ['#926a1c', '#9d3a29'], s0: 30, s1: 66, o0: 0.22, o1: 0.5}]]],
  ['gs4', 'Зоряна · Лайм 4|Starlit · Lime 4', ['#2d1b3b', '#eeeaf0', '#acf275', '#d59e6a', '#0e0a10'], 'linear-gradient(180deg,#0e0a10,#2d1b3b 80%)', [['stars', {n: 56, h: 85, cols: ['#ffffff', '#eeeaf0', '#acf275']}], ['glow', {g: [[50, 110, 90, '#acf275']], a: 0.22}]]],
  ['gh4', 'Гори · Маджента 4|Ridge · Magenta 4', ['#3c2a5b', '#eae6f3', '#d993d0', '#dbb483', '#110c19'], 'linear-gradient(180deg,#110c19,#3c2a5b 70%,#3a2956)', [['stars', {n: 40, h: 55, cols: ['#ffffff', '#eae6f3']}], ['body', {x: 22, y: 24, s: 10, c1: '#eae6f3', c2: '#d993d0', c3: '#d993d0'}], ['ridge', {h: 30, c1: '#1c1429', c2: '#110c19', pts: 18, j: 12}], ['ridge', {h: 17, c1: '#130e1b', c2: '#110c19', pts: 20, j: 9}], ['vig', {}]]],
  ['go4', 'Боке · Маджента 4|Bokeh · Magenta 4', ['#271322', '#f3e2ee', '#d069b5', '#d8837d', '#190a15'], 'radial-gradient(ellipse at 50% 40%,#271322,#190a15 75%)', [['orbs', {n: 6, cols: ['#d069b5', '#d8837d'], s0: 20, s1: 46, o0: 0.2, o1: 0.5}], ['vig', {}]]],
  ['gx5', 'Матова · Зелень 5|Matte · Green 5', ['#433448', '#f6f2f7', '#8ced6f', '#d48371', '#110d13'], 'linear-gradient(160deg,#433448,#110d13)', [['vig', {}]]],
  ['gb5', 'Сяйво · Зелень 5|Glow · Green 5', ['#27191f', '#f7edf2', '#85db8c', '#e89587', '#140d10'], 'linear-gradient(180deg,#170c11,#140d10 85%)', [['glow', {g: [[28, 36, 70, '#85db8c'], [72, 64, 62, '#e89587']], a: 0.26}], ['vig', {}]]],
  ['gm5', 'Мереживо · Троянда 5|Mesh · Rose 5', ['#402d37', '#f4ebef', '#f382ba', '#e1b378', '#170f13'], '#402d37', [['mesh', {cols: ['#f382ba', '#e1b378', '#d18d47'], a: 0.38}], ['vig', {}]]],
  ['gs5', 'Зоряна · Фіалка 5|Starlit · Violet 5', ['#eae9ef', '#171726', '#4c2886', '#bd4b22', '#e9e9f2'], 'linear-gradient(160deg,#f0eef6,#eae9ef)', [['orbs', {n: 6, cols: ['#4c2886', '#bd4b22'], s0: 30, s1: 66, o0: 0.22, o1: 0.5}]]],
  ['gh5', 'Гори · Червоний 5|Ridge · Red 5', ['#361f21', '#f9f0f2', '#e0565e', '#dbbc80', '#130c0d'], 'linear-gradient(180deg,#130c0d,#361f21 70%,#56292d)', [['stars', {n: 40, h: 55, cols: ['#ffffff', '#f9f0f2']}], ['body', {x: 74, y: 28, s: 10, c1: '#f9f0f2', c2: '#e0565e', c3: '#e0565e'}], ['ridge', {h: 30, c1: '#291416', c2: '#130c0d', pts: 18, j: 12}], ['ridge', {h: 17, c1: '#1b0e0f', c2: '#130c0d', pts: 20, j: 9}], ['vig', {}]]],
  ['go5', 'Боке · Лазур 5|Bokeh · Azure 5', ['#2c4154', '#e7edf2', '#73a8d4', '#d99074', '#08121c'], 'radial-gradient(ellipse at 50% 40%,#2c4154,#08121c 75%)', [['orbs', {n: 6, cols: ['#73a8d4', '#d99074'], s0: 20, s1: 46, o0: 0.2, o1: 0.5}], ['vig', {}]]],
  ['gx6', 'Матова · Лазур 6|Matte · Azure 6', ['#17263d', '#e7edf7', '#7da7de', '#d58d73', '#081323'], 'linear-gradient(160deg,#17263d,#081323)', [['vig', {}]]],
  ['gb6', 'Сяйво · Червоний 6|Glow · Red 6', ['#4c3035', '#f4e8e9', '#df8791', '#e1a279', '#1c0d11'], 'linear-gradient(180deg,#2d181b,#1c0d11 85%)', [['glow', {g: [[28, 36, 70, '#df8791'], [72, 64, 62, '#e1a279']], a: 0.26}], ['vig', {}]]],
  ['gm6', 'Мереживо · Нефрит 6|Mesh · Jade 6', ['#1f3d3a', '#eafaf5', '#7ee0c3', '#f0b08a', '#08181a'], '#1f3d3a', [['mesh', {cols: ['#7ee0c3', '#f0b08a', '#4770d1'], a: 0.38}], ['vig', {}]]],
  ['gs6', 'Зоряна · Ціан 6|Starlit · Cyan 6', ['#291c1a', '#f1ebeb', '#5ad4eb', '#e58460', '#0d0a09'], 'linear-gradient(180deg,#0d0a09,#291c1a 80%)', [['stars', {n: 56, h: 85, cols: ['#ffffff', '#f1ebeb', '#5ad4eb']}], ['glow', {g: [[50, 110, 90, '#5ad4eb']], a: 0.22}]]],
  ['gh6', 'Гори · Лазур 6|Ridge · Azure 6', ['#f1e8e8', '#241514', '#2160b3', '#be2f21', '#f7eeed'], 'linear-gradient(160deg,#f6eeee,#f1e8e8)', [['orbs', {n: 6, cols: ['#2160b3', '#be2f21'], s0: 30, s1: 66, o0: 0.22, o1: 0.5}]]],
  ['go6', 'Боке · Жар 6|Bokeh · Ember 6', ['#2b2412', '#f1efdf', '#e58a6d', '#d28370', '#1a160c'], 'radial-gradient(ellipse at 50% 40%,#2b2412,#1a160c 75%)', [['orbs', {n: 6, cols: ['#e58a6d', '#d28370'], s0: 20, s1: 46, o0: 0.2, o1: 0.5}], ['vig', {}]]],
  ['gx7', 'Матова · Золото 7|Matte · Gold 7', ['#583b31', '#f2e5e2', '#e7d28e', '#e16b5e', '#170d0a'], 'linear-gradient(160deg,#583b31,#170d0a)', [['vig', {}]]],
  ['gb7', 'Сяйво · Золото 7|Glow · Gold 7', ['#2a2516', '#ebe9e4', '#d2bf7f', '#dfae8e', '#100e08'], 'linear-gradient(180deg,#19150b,#100e08 85%)', [['glow', {g: [[28, 36, 70, '#d2bf7f'], [72, 64, 62, '#dfae8e']], a: 0.26}], ['vig', {}]]],
  ['gm7', 'Мереживо · Лайм 7|Mesh · Lime 7', ['#1c1f17', '#e8f2dc', '#c2da94', '#e38e6d', '#0e110a'], '#1c1f17', [['mesh', {cols: ['#c2da94', '#e38e6d', '#47d177'], a: 0.38}], ['vig', {}]]],
  ['gs7', 'Зоряна · Золото 7|Starlit · Gold 7', ['#3a4726', '#f2f5ed', '#d6cf9d', '#e39e6e', '#111709'], 'linear-gradient(180deg,#111709,#3a4726 80%)', [['stars', {n: 56, h: 85, cols: ['#ffffff', '#f2f5ed', '#d6cf9d']}], ['glow', {g: [[50, 110, 90, '#d6cf9d']], a: 0.22}]]],
  ['gh7', 'Гори · Зелень 7|Ridge · Green 7', ['#1c3418', '#e7f5e6', '#9de492', '#ec957f', '#070c07'], 'linear-gradient(180deg,#070c07,#1c3418 70%,#305629)', [['stars', {n: 40, h: 55, cols: ['#ffffff', '#e7f5e6']}], ['body', {x: 82, y: 28, s: 10, c1: '#e7f5e6', c2: '#9de492', c3: '#9de492'}], ['ridge', {h: 30, c1: '#172914', c2: '#070c07', pts: 18, j: 12}], ['ridge', {h: 17, c1: '#101b0e', c2: '#070c07', pts: 20, j: 9}], ['vig', {}]]],
  ['go7', 'Боке · Індиго 7|Bokeh · Indigo 7', ['#d8e3ee', '#0f1926', '#282093', '#ab482b', '#ecf0f3'], 'linear-gradient(160deg,#eef2f6,#d8e3ee)', [['orbs', {n: 6, cols: ['#282093', '#ab482b'], s0: 30, s1: 66, o0: 0.22, o1: 0.5}]]],
  ['gx8', 'Матова · Зелень 8|Matte · Green 8', ['#265122', '#e1f2dc', '#71ef63', '#dcbc83', '#0d1c0b'], 'linear-gradient(160deg,#265122,#0d1c0b)', [['vig', {}]]],
  ['gb8', 'Сяйво · Нефрит 8|Glow · Jade 8', ['#204839', '#e2f1eb', '#41ebaa', '#dda98a', '#06130e'], 'linear-gradient(180deg,#0f2a20,#06130e 85%)', [['glow', {g: [[28, 36, 70, '#41ebaa'], [72, 64, 62, '#dda98a']], a: 0.26}], ['vig', {}]]],
  ['gm8', 'Мереживо · Троянда 8|Mesh · Rose 8', ['#1b2e34', '#f2f4f5', '#f07b97', '#dab779', '#0a1113'], '#1b2e34', [['mesh', {cols: ['#f07b97', '#dab779', '#d1b047'], a: 0.38}], ['vig', {}]]],
  ['gs8', 'Зоряна · Ціан 8|Starlit · Cyan 8', ['#1d292e', '#dfeef3', '#84d0f2', '#ddb068', '#0c191e'], 'linear-gradient(180deg,#0c191e,#1d292e 80%)', [['stars', {n: 56, h: 85, cols: ['#ffffff', '#dfeef3', '#84d0f2']}], ['glow', {g: [[50, 110, 90, '#84d0f2']], a: 0.22}]]],
  ['gh8', 'Гори · Золото 8|Ridge · Gold 8', ['#223947', '#e9f0f4', '#e9d554', '#d78266', '#0e1215'], 'linear-gradient(180deg,#0e1215,#223947 70%,#294556)', [['stars', {n: 40, h: 55, cols: ['#ffffff', '#e9f0f4']}], ['body', {x: 82, y: 20, s: 10, c1: '#e9f0f4', c2: '#e9d554', c3: '#e9d554'}], ['ridge', {h: 30, c1: '#142129', c2: '#0e1215', pts: 18, j: 12}], ['ridge', {h: 17, c1: '#0e161b', c2: '#0e1215', pts: 20, j: 9}], ['vig', {}]]],
  ['go8', 'Боке · Ціан 8|Bokeh · Cyan 8', ['#1a1f3f', '#eef1f8', '#65b5e3', '#d3b373', '#080a16'], 'radial-gradient(ellipse at 50% 40%,#1a1f3f,#080a16 75%)', [['orbs', {n: 6, cols: ['#65b5e3', '#d3b373'], s0: 20, s1: 46, o0: 0.2, o1: 0.5}], ['vig', {}]]],
  ['gx9', 'Матова · Червоний 9|Matte · Red 9', ['#eee2e7', '#251018', '#90271d', '#b5472e', '#ede4e8'], 'linear-gradient(160deg,#f6eef2,#eee2e7)', []],
  ['gb9', 'Сяйво · Бурштин 9|Glow · Amber 9', ['#211f41', '#e8e8f0', '#ebac57', '#e07c63', '#070711'], 'linear-gradient(180deg,#100f26,#070711 85%)', [['glow', {g: [[28, 36, 70, '#ebac57'], [72, 64, 62, '#e07c63']], a: 0.26}], ['vig', {}]]],
  ['gm9', 'Мереживо · Олива 9|Mesh · Olive 9', ['#2a1a37', '#efe8f4', '#d5da72', '#e1ab8d', '#16111a'], '#2a1a37', [['mesh', {cols: ['#d5da72', '#e1ab8d', '#47d14e'], a: 0.38}], ['vig', {}]]],
  ['gs9', 'Зоряна · Золото 9|Starlit · Gold 9', ['#291f44', '#edeaf6', '#efd16e', '#e4b16a', '#121018'], 'linear-gradient(180deg,#121018,#291f44 80%)', [['stars', {n: 56, h: 85, cols: ['#ffffff', '#edeaf6', '#efd16e']}], ['glow', {g: [[50, 110, 90, '#efd16e']], a: 0.22}]]],
  ['gh9', 'Гори · Лайм 9|Ridge · Lime 9', ['#241328', '#e9e4ec', '#c8dd9c', '#e09c83', '#100712'], 'linear-gradient(180deg,#100712,#241328 70%,#4e2956)', [['stars', {n: 40, h: 55, cols: ['#ffffff', '#e9e4ec']}], ['body', {x: 74, y: 28, s: 10, c1: '#e9e4ec', c2: '#c8dd9c', c3: '#c8dd9c'}], ['ridge', {h: 30, c1: '#251429', c2: '#100712', pts: 18, j: 12}], ['ridge', {h: 17, c1: '#180e1b', c2: '#100712', pts: 20, j: 9}], ['vig', {}]]],
  ['go9', 'Боке · Маджента 9|Bokeh · Magenta 9', ['#3e1c41', '#efe5f0', '#e654d1', '#e3bf83', '#140f15'], 'radial-gradient(ellipse at 50% 40%,#3e1c41,#140f15 75%)', [['orbs', {n: 6, cols: ['#e654d1', '#e3bf83'], s0: 20, s1: 46, o0: 0.2, o1: 0.5}], ['vig', {}]]],
  ['gx10', 'Матова · Орхідея 10|Matte · Orchid 10', ['#502f59', '#f3eff5', '#e37bdf', '#e8ad61', '#110b12'], 'linear-gradient(160deg,#502f59,#110b12)', [['vig', {}]]],
  ['gb10', 'Сяйво · Троянда 10|Glow · Rose 10', ['#e4f3e5', '#132516', '#b41e5b', '#b74032', '#edf3ee'], 'linear-gradient(160deg,#eef6ef,#e4f3e5)', [['orbs', {n: 6, cols: ['#b41e5b', '#b74032'], s0: 30, s1: 66, o0: 0.22, o1: 0.5}]]],
  ['gm10', 'Мереживо · Червоний 10|Mesh · Red 10', ['#4c233f', '#efe9ee', '#f28c85', '#e7ae74', '#120c10'], '#4c233f', [['mesh', {cols: ['#f28c85', '#e7ae74', '#c8d147'], a: 0.38}], ['vig', {}]]],
  ['gs10', 'Зоряна · Бірюза 10|Starlit · Teal 10', ['#32191c', '#eee3e4', '#93dfd6', '#cf986e', '#181112'], 'linear-gradient(180deg,#181112,#32191c 80%)', [['stars', {n: 56, h: 85, cols: ['#ffffff', '#eee3e4', '#93dfd6']}], ['glow', {g: [[50, 110, 90, '#93dfd6']], a: 0.22}]]],
  ['gh10', 'Гори · Маджента 10|Ridge · Magenta 10', ['#372528', '#f4efef', '#ec49b4', '#d9967c', '#181112'], 'linear-gradient(180deg,#181112,#372528 70%,#562931)', [['stars', {n: 40, h: 55, cols: ['#ffffff', '#f4efef']}], ['body', {x: 82, y: 24, s: 10, c1: '#f4efef', c2: '#ec49b4', c3: '#ec49b4'}], ['ridge', {h: 30, c1: '#291417', c2: '#181112', pts: 18, j: 12}], ['ridge', {h: 17, c1: '#1b0e10', c2: '#181112', pts: 20, j: 9}], ['vig', {}]]],
  ['go10', 'Боке · Троянда 10|Bokeh · Rose 10', ['#432f37', '#f1e8eb', '#cf91a5', '#e4aa81', '#190c11'], 'radial-gradient(ellipse at 50% 40%,#432f37,#190c11 75%)', [['orbs', {n: 6, cols: ['#cf91a5', '#e4aa81'], s0: 20, s1: 46, o0: 0.2, o1: 0.5}], ['vig', {}]]],
  ['gx11', 'Матова · Ціан 11|Matte · Cyan 11', ['#39444c', '#edf2f5', '#8fb8d4', '#d29a80', '#111a20'], 'linear-gradient(160deg,#39444c,#111a20)', [['vig', {}]]],
  ['gb11', 'Сяйво · Лайм 11|Glow · Lime 11', ['#394239', '#eef1eb', '#9caf89', '#d4a07f', '#101610'], 'linear-gradient(180deg,#1d271d,#101610 85%)', [['glow', {g: [[28, 36, 70, '#9caf89'], [72, 64, 62, '#d4a07f']], a: 0.26}], ['vig', {}]]],
  ['gm11', 'Мереживо · Маджента 11|Mesh · Magenta 11', ['#f0dded', '#251323', '#8c1f7a', '#a2622c', '#eddfeb'], 'linear-gradient(160deg,#f6eef5,#f0dded)', [['orbs', {n: 6, cols: ['#8c1f7a', '#a2622c'], s0: 30, s1: 66, o0: 0.22, o1: 0.5}]]],
  ['gs11', 'Зоряна · Троянда 11|Starlit · Rose 11', ['#35201d', '#f2e7e7', '#c97493', '#dcb569', '#100b0a'], 'linear-gradient(180deg,#100b0a,#35201d 80%)', [['stars', {n: 56, h: 85, cols: ['#ffffff', '#f2e7e7', '#c97493']}], ['glow', {g: [[50, 110, 90, '#c97493']], a: 0.22}]]],
  ['gh11', 'Гори · Ціан 11|Ridge · Cyan 11', ['#201d15', '#f4f1e8', '#90c2d3', '#d59867', '#1c180c'], 'linear-gradient(180deg,#1c180c,#201d15 70%,#564a29)', [['stars', {n: 40, h: 55, cols: ['#ffffff', '#f4f1e8']}], ['body', {x: 22, y: 20, s: 10, c1: '#f4f1e8', c2: '#90c2d3', c3: '#90c2d3'}], ['ridge', {h: 30, c1: '#292314', c2: '#1c180c', pts: 18, j: 12}], ['ridge', {h: 17, c1: '#1b170e', c2: '#1c180c', pts: 20, j: 9}], ['vig', {}]]],
  ['go11', 'Боке · Бірюза 11|Bokeh · Teal 11', ['#4f3926', '#f4f1ef', '#6ce2de', '#d08971', '#0c0804'], 'radial-gradient(ellipse at 50% 40%,#4f3926,#0c0804 75%)', [['orbs', {n: 6, cols: ['#6ce2de', '#d08971'], s0: 20, s1: 46, o0: 0.2, o1: 0.5}], ['vig', {}]]],
  ['gx12', 'Матова · Лазур 12|Matte · Azure 12', ['#252414', '#f7f5ed', '#7bbcf4', '#ebbb82', '#12120c'], 'linear-gradient(160deg,#252414,#12120c)', [['vig', {}]]],
  ['gb12', 'Сяйво · Фіалка 12|Glow · Violet 12', ['#2d2a13', '#f0f0ea', '#a580e2', '#e09e71', '#111007'], 'linear-gradient(180deg,#1a1809,#111007 85%)', [['glow', {g: [[28, 36, 70, '#a580e2'], [72, 64, 62, '#e09e71']], a: 0.26}], ['vig', {}]]],
  ['gm12', 'Мереживо · Лайм 12|Mesh · Lime 12', ['#39471e', '#edf3e6', '#b4e25e', '#dcc18f', '#090a07'], '#39471e', [['mesh', {cols: ['#b4e25e', '#dcc18f', '#47d177'], a: 0.38}], ['vig', {}]]],
  ['gs12', 'Зоряна · Лайм 12|Starlit · Lime 12', ['#ebf1e2', '#202612', '#3e8620', '#a93627', '#e9ece4'], 'linear-gradient(160deg,#f3f6ee,#ebf1e2)', [['orbs', {n: 6, cols: ['#3e8620', '#a93627'], s0: 30, s1: 66, o0: 0.22, o1: 0.5}]]],
  ['gh12', 'Гори · Бірюза 12|Ridge · Teal 12', ['#153317', '#e2ebe4', '#8ad1c2', '#e1b08e', '#080b08'], 'linear-gradient(180deg,#080b08,#153317 70%,#29562c)', [['stars', {n: 40, h: 55, cols: ['#ffffff', '#e2ebe4']}], ['body', {x: 74, y: 24, s: 10, c1: '#e2ebe4', c2: '#8ad1c2', c3: '#8ad1c2'}], ['ridge', {h: 30, c1: '#142915', c2: '#080b08', pts: 18, j: 12}], ['ridge', {h: 17, c1: '#0e1b0f', c2: '#080b08', pts: 20, j: 9}], ['vig', {}]]],
  ['go12', 'Боке · Індиго 12|Bokeh · Indigo 12', ['#1e3417', '#e7efe6', '#a999d6', '#eab87f', '#0d150a'], 'radial-gradient(ellipse at 50% 40%,#1e3417,#0d150a 75%)', [['orbs', {n: 6, cols: ['#a999d6', '#eab87f'], s0: 20, s1: 46, o0: 0.2, o1: 0.5}], ['vig', {}]]],
  ['gx13', 'Матова · Бірюза 13|Matte · Teal 13', ['#112316', '#e0f0e2', '#49eae8', '#e79067', '#090e0a'], 'linear-gradient(160deg,#112316,#090e0a)', [['vig', {}]]],
  ['gb13', 'Сяйво · Синь 13|Glow · Blue 13', ['#132c2c', '#f1f5f4', '#7a99ee', '#e78b82', '#0f1c1b'], 'linear-gradient(180deg,#091a1a,#0f1c1b 85%)', [['glow', {g: [[28, 36, 70, '#7a99ee'], [72, 64, 62, '#e78b82']], a: 0.26}], ['vig', {}]]],
  ['gm13', 'Мереживо · Бурштин 13|Mesh · Amber 13', ['#1b3233', '#e7f2f1', '#d8c0a0', '#dea067', '#101516'], '#1b3233', [['mesh', {cols: ['#d8c0a0', '#dea067', '#82d147'], a: 0.38}], ['vig', {}]]],
  ['gs13', 'Зоряна · Лазур 13|Starlit · Azure 13', ['#252b36', '#e4e9ef', '#588def', '#e68c67', '#090c12'], 'linear-gradient(180deg,#090c12,#252b36 80%)', [['stars', {n: 56, h: 85, cols: ['#ffffff', '#e4e9ef', '#588def']}], ['glow', {g: [[50, 110, 90, '#588def']], a: 0.22}]]],
  ['gh13', 'Гори · Лазур 13|Ridge · Azure 13', ['#d9dce9', '#141e37', '#28517e', '#bb3d26', '#eaecf6'], 'linear-gradient(160deg,#eef0f6,#d9dce9)', [['orbs', {n: 6, cols: ['#28517e', '#bb3d26'], s0: 30, s1: 66, o0: 0.22, o1: 0.5}]]],
  ['go13', 'Боке · Бурштин 13|Bokeh · Amber 13', ['#161629', '#f1f2f6', '#f4bb85', '#e28981', '#0a0a11'], 'radial-gradient(ellipse at 50% 40%,#161629,#0a0a11 75%)', [['orbs', {n: 6, cols: ['#f4bb85', '#e28981'], s0: 20, s1: 46, o0: 0.2, o1: 0.5}], ['vig', {}]]],
  ['gx14', 'Матова · Олива 14|Matte · Olive 14', ['#1b1a32', '#e1e0ed', '#e0e750', '#e0bb77', '#121118'], 'linear-gradient(160deg,#1b1a32,#121118)', [['vig', {}]]],
  ['gb14', 'Сяйво · Зелень 14|Glow · Green 14', ['#221329', '#f2ebf4', '#70e484', '#e49881', '#0c060f'], 'linear-gradient(180deg,#130918,#0c060f 85%)', [['glow', {g: [[28, 36, 70, '#70e484'], [72, 64, 62, '#e49881']], a: 0.26}], ['vig', {}]]],
  ['gm14', 'Мереживо · Зелень 14|Mesh · Green 14', ['#33213a', '#eeeaf1', '#9dd9a9', '#d59f78', '#0a050c'], '#33213a', [['mesh', {cols: ['#9dd9a9', '#d59f78', '#47b6d1'], a: 0.38}], ['vig', {}]]],
  ['gs14', 'Зоряна · Орхідея 14|Starlit · Orchid 14', ['#43295d', '#eae4f5', '#ef5bef', '#d4ab78', '#0f0915'], 'linear-gradient(180deg,#0f0915,#43295d 80%)', [['stars', {n: 56, h: 85, cols: ['#ffffff', '#eae4f5', '#ef5bef']}], ['glow', {g: [[50, 110, 90, '#ef5bef']], a: 0.22}]]],
  ['gh14', 'Гори · Маджента 14|Ridge · Magenta 14', ['#2c1531', '#f3ecf3', '#e648b0', '#dc8277', '#170c19'], 'linear-gradient(180deg,#170c19,#2c1531 70%,#4e2956)', [['stars', {n: 40, h: 55, cols: ['#ffffff', '#f3ecf3']}], ['body', {x: 82, y: 20, s: 10, c1: '#f3ecf3', c2: '#e648b0', c3: '#e648b0'}], ['ridge', {h: 30, c1: '#251429', c2: '#170c19', pts: 18, j: 12}], ['ridge', {h: 17, c1: '#180e1b', c2: '#170c19', pts: 20, j: 9}], ['vig', {}]]],
  ['go14', 'Боке · Ціан 14|Bokeh · Cyan 14', ['#f3f0e1', '#232114', '#2b617c', '#a03c24', '#f1efe4'], 'linear-gradient(160deg,#f6f5ee,#f3f0e1)', [['orbs', {n: 6, cols: ['#2b617c', '#a03c24'], s0: 30, s1: 66, o0: 0.22, o1: 0.5}]]],
  ['gx15', 'Матова · Орхідея 15|Matte · Orchid 15', ['#37172a', '#f5f1f3', '#e489ed', '#e38072', '#170f14'], 'linear-gradient(160deg,#37172a,#170f14)', [['vig', {}]]],
  ['gb15', 'Сяйво · Зелень 15|Glow · Green 15', ['#562840', '#f7ebf1', '#6ef26a', '#e8a363', '#0f080c'], 'linear-gradient(180deg,#321323,#0f080c 85%)', [['glow', {g: [[28, 36, 70, '#6ef26a'], [72, 64, 62, '#e8a363']], a: 0.26}], ['vig', {}]]],
  ['gm15', 'Мереживо · Бірюза 15|Mesh · Teal 15', ['#221617', '#f4efef', '#67e9de', '#e1a16f', '#0d0506'], '#221617', [['mesh', {cols: ['#67e9de', '#e1a16f', '#4753d1'], a: 0.38}], ['vig', {}]]],
  ['gs15', 'Зоряна · Маджента 15|Starlit · Magenta 15', ['#3a191b', '#f2e9eb', '#db67a9', '#e6b178', '#181213'], 'linear-gradient(180deg,#181213,#3a191b 80%)', [['stars', {n: 56, h: 85, cols: ['#ffffff', '#f2e9eb', '#db67a9']}], ['glow', {g: [[50, 110, 90, '#db67a9']], a: 0.22}]]],
  ['gh15', 'Гори · Лазур 15|Ridge · Azure 15', ['#11151a', '#e8edf1', '#8ca4b7', '#c78673', '#070a0d'], 'linear-gradient(180deg,#070a0d,#11151a 70%,#293d56)', [['stars', {n: 40, h: 55, cols: ['#ffffff', '#e8edf1']}], ['body', {x: 22, y: 24, s: 10, c1: '#e8edf1', c2: '#8ca4b7', c3: '#8ca4b7'}], ['ridge', {h: 30, c1: '#141d29', c2: '#070a0d', pts: 18, j: 12}], ['ridge', {h: 17, c1: '#0e141b', c2: '#070a0d', pts: 20, j: 9}], ['vig', {}]]],
  ['go15', 'Боке · Ціан 15|Bokeh · Cyan 15', ['#222629', '#eceff0', '#a3afb5', '#c98e78', '#0d1012'], 'radial-gradient(ellipse at 50% 40%,#222629,#0d1012 75%)', [['orbs', {n: 6, cols: ['#a3afb5', '#c98e78'], s0: 20, s1: 46, o0: 0.2, o1: 0.5}], ['vig', {}]]],
  ['gx16', 'Матова · Червоний 16|Matte · Red 16', ['#e0ebf0', '#15212b', '#ac2237', '#c36723', '#eef3f5'], 'linear-gradient(160deg,#eef4f6,#e0ebf0)', []],
  ['gb16', 'Сяйво · Золото 16|Glow · Gold 16', ['#2f2a1e', '#f7f1de', '#e2b94f', '#d98a6a', '#120f08'], 'linear-gradient(180deg,#1c180f,#120f08 85%)', [['glow', {g: [[28, 36, 70, '#e2b94f'], [72, 64, 62, '#d98a6a']], a: 0.26}], ['vig', {}]]],
  ['gm16', 'Мереживо · Нефрит 16|Mesh · Jade 16', ['#3f1e1e', '#f8eced', '#50dc94', '#dda887', '#0b0808'], '#3f1e1e', [['mesh', {cols: ['#50dc94', '#dda887', '#478ed1'], a: 0.38}], ['vig', {}]]],
  ['gs16', 'Зоряна · Лазур 16|Starlit · Azure 16', ['#4c2a25', '#f5f2f2', '#759ad2', '#d4a774', '#1a0e0d'], 'linear-gradient(180deg,#1a0e0d,#4c2a25 80%)', [['stars', {n: 56, h: 85, cols: ['#ffffff', '#f5f2f2', '#759ad2']}], ['glow', {g: [[50, 110, 90, '#759ad2']], a: 0.22}]]],
  ['gh16', 'Гори · Бірюза 16|Ridge · Teal 16', ['#3e3428', '#f5f2ef', '#87cbcd', '#dc8d67', '#100c08'], 'linear-gradient(180deg,#100c08,#3e3428 70%,#564229)', [['stars', {n: 40, h: 55, cols: ['#ffffff', '#f5f2ef']}], ['body', {x: 82, y: 20, s: 10, c1: '#f5f2ef', c2: '#87cbcd', c3: '#87cbcd'}], ['ridge', {h: 30, c1: '#292014', c2: '#100c08', pts: 18, j: 12}], ['ridge', {h: 17, c1: '#1b150e', c2: '#100c08', pts: 20, j: 9}], ['vig', {}]]],
  ['go16', 'Боке · Олива 16|Bokeh · Olive 16', ['#232619', '#f3f4f0', '#d0ef52', '#d79b6d', '#141609'], 'radial-gradient(ellipse at 50% 40%,#232619,#141609 75%)', [['orbs', {n: 6, cols: ['#d0ef52', '#d79b6d'], s0: 20, s1: 46, o0: 0.2, o1: 0.5}], ['vig', {}]]],
  ['gx17', 'Матова · Зелень 17|Matte · Green 17', ['#2e3319', '#eff0e2', '#5ecf59', '#e0aa64', '#191c0d'], 'linear-gradient(160deg,#2e3319,#191c0d)', [['vig', {}]]],
  ['gb17', 'Сяйво · Індиго 17|Glow · Indigo 17', ['#e9e4f2', '#231c33', '#6a4fb3', '#c2587a', '#efeaf6'], 'linear-gradient(160deg,#f1eef6,#e9e4f2)', [['orbs', {n: 6, cols: ['#6a4fb3', '#c2587a'], s0: 30, s1: 66, o0: 0.22, o1: 0.5}]]],
  ['gm17', 'Мереживо · Лайм 17|Mesh · Lime 17', ['#385122', '#f1f3ef', '#bbe891', '#e07b69', '#131c0b'], '#385122', [['mesh', {cols: ['#bbe891', '#e07b69', '#47d18f'], a: 0.38}], ['vig', {}]]],
  ['gs17', 'Зоряна · Орхідея 17|Starlit · Orchid 17', ['#182018', '#ecf6ec', '#d46cd1', '#e26c5b', '#081409'], 'linear-gradient(180deg,#081409,#182018 80%)', [['stars', {n: 56, h: 85, cols: ['#ffffff', '#ecf6ec', '#d46cd1']}], ['glow', {g: [[50, 110, 90, '#d46cd1']], a: 0.22}]]],
  /* 1.5: ART - the 9 best legendary scenes of 1.0-1.2 are back (they draw every frame, so they were cut in 1.3; now opt-in, ranked first, sleep under full-screen apps like all scenes) */
  ['gargantua', 'Ґарґантюа|Gargantua', ['#030206', '#ffeedd', '#ff9a3d', '#ffd9a0', '#010103'], 'radial-gradient(ellipse at 50% 50%,#1a080c,#030206 72%)', [['stars', {n: 110}], ['gargantua', {}], ['vig', {}]]],
  ['lgalaxy', 'Спіральна галактика|Spiral galaxy', ['#05030f', '#f2ecff', '#ffb978', '#8fb4ff', '#02010a'], 'radial-gradient(ellipse at 50% 50%,#150f33,#05030f 70%)', [['stars', {n: 90}], ['lgalaxy', {}]]],
  ['mquasar', 'Квазар|Quasar', ['#04030c', '#f4f0ff', '#8aa8ff', '#ff8ae0', '#010109'], 'radial-gradient(ellipse at 50% 50%,#10103a,#04030c 72%)', [['stars', {n: 150}], ['mquasar', {}], ['vig', {}]]],
  ['mmandala', 'Живa мандала|Living mandala', ['#05030f', '#fff5ff', '#c78bff', '#7affea', '#02010a'], 'radial-gradient(ellipse at 50% 50%,#1c0c40,#05030f 70%)', [['stars', {n: 90}], ['mmandala', {}], ['comets', {n: 3, c: '#c78bff'}], ['vig', {}]]],
  ['mtunnel', 'Тунель часу|Time tunnel', ['#02030a', '#eafcff', '#4de3ff', '#ff6ad8', '#010208'], 'radial-gradient(ellipse at 50% 50%,#08143a,#02030a 70%)', [['mtunnel', {}], ['vig', {}]]],
  ['mflow', 'Ефірні потоки|Aether flow', ['#02060f', '#e6fbff', '#4db8ff', '#ff7ae0', '#01030a'], 'radial-gradient(ellipse at 50% 50%,#08143a,#02060f 72%)', [['mflow', {}], ['vig', {}]]],
  ['lsaturn', 'Сатурн|Saturn', ['#06060f', '#fff6e4', '#e6cfa0', '#ffb96a', '#02020a'], 'radial-gradient(ellipse at 50% 55%,#14122a,#06060f 70%)', [['stars', {n: 130}], ['lsaturn', {}], ['vig', {}]]],
  ['lofiforest', 'Лофай Сутінки|Lo-Fi dusk', ['#140822', '#f6eeff', '#c285ff', '#ffad66', '#090312'], 'linear-gradient(180deg,#140824,#2d1248 50%,#662954 75%,#200c28)', [['stars', {n: 50, h: 50}], ['body', {x: 75, y: 30, s: 12, c1: '#fff2db', c2: '#ffb97a', c3: '#ff8a5c'}], ['lofiforest', {}], ['flies', {n: 14}], ['vig', {}]]],
  ['biosea', 'Біолюмінесценція|Bioluminescent abyss', ['#010c14', '#dcffff', '#26ffdf', '#70a5ff', '#00060a'], 'linear-gradient(180deg,#011522,#010912 60%,#000408)', [['rays', {c: '#38e8d8', a: .12}], ['parts', {k: 'bubble', n: 24, cols: ['#5fffe5']}], ['biosea', {}], ['vig', {}]]],
  // 2.0: LIVING scenes (gl2.js): they follow the mouse, the real time of day and the music
  ['g2aurora', 'Сяйво над фіордом|Aurora fjord', ['#040a18', '#eafff4', '#4dffb0', '#b58cff', '#02060e'], 'linear-gradient(180deg,#020514,#0a1a3a 55%,#04070f)', [['gl', {k: 'aurora', q: .5}]]],
  ['g2liquid', 'Рідкий хром|Liquid chrome', ['#0d0718', '#f6efff', '#c79bff', '#7fd6ff', '#07040e'], 'radial-gradient(ellipse at 40% 40%,#4a2a7a,#120a24 70%)', [['gl', {k: 'liquid', q: .42}]]],
  ['g2synth', 'Нічна траса|Night drive', ['#12041e', '#ffe8f6', '#ff4fb8', '#ffcf5a', '#08020e'], 'linear-gradient(180deg,#1a0430,#f0407f 58%,#0a0012 58.1%,#12002a)', [['gl', {k: 'synth'}]]],
  ['g2nebula', 'Глибока туманність|Deep nebula', ['#03020a', '#f1ecff', '#9a7bff', '#ff9a7a', '#010006'], 'radial-gradient(ellipse at 60% 50%,#2a0f4a,#03020a 70%)', [['gl', {k: 'nebula', q: .48}]]],
  ['g2ocean', 'Океан наживо|Live ocean', ['#06142a', '#f0f7ff', '#ffb070', '#7fc4ff', '#030a16'], 'linear-gradient(180deg,#1c3f7a,#ff9a6a 58%,#0a2444 58.1%,#041226)', [['gl', {k: 'ocean'}]]],
  ['g2dots', 'Крапки під музику|Dot pulse', ['#000000', '#f2f2f2', '#ff2b2b', '#ffffff', '#000000'], 'radial-gradient(circle,#1c1c1c 18%,transparent 20%) 0 0/24px 24px,#000', [['gl', {k: 'dots'}]]],
  ['g2bh', 'Чорна діра|Black hole', ['#020104', '#fff1e0', '#ff9a3d', '#ffd9a0', '#010102'], 'radial-gradient(ellipse at 50% 50%,#3a1a08,#020104 60%)', [['gl', {k: 'blackhole', q: .52}]]],
  ['g2silk', 'Шовк|Silk', ['#12030a', '#ffeef3', '#ff5a8a', '#ffc2a8', '#0a0205'], 'linear-gradient(135deg,#5a0f2a,#1a040d 70%)', [['gl', {k: 'silk'}]]],
  ['g2lava', 'Лава-лампа|Lava lamp', ['#0c020f', '#fff0ea', '#ff5a6a', '#ffb03a', '#060108'], 'radial-gradient(ellipse at 50% 60%,#3a0a2a,#0c020f 70%)', [['gl', {k: 'lava'}]]],
  ['g2rain', 'Дощ на склі|Rain on glass', ['#05060f', '#eef0ff', '#ffa050', '#7aa8ff', '#020309'], 'radial-gradient(ellipse at 60% 40%,#1a1a38,#05060f 70%)', [['gl', {k: 'rain', q: .42}]]],
  // 2.0 stage 3: four more living scenes (append only: the index is saved)
  ['g2glass', 'Кольорове скло|Colour glass', ['#0b0c24', '#f4f2ff', '#ff6fa6', '#6fa8ff', '#05061a'], 'radial-gradient(ellipse at 30% 30%,#3a5cff,#0b0c24 60%),radial-gradient(ellipse at 80% 80%,#ff5c9a,transparent 50%)', [['gl', {k: 'glass', q: .5}]]],
  ['g2dune', 'Дюни|Dunes', ['#120c10', '#fff4e8', '#ffb46a', '#7ab0ff', '#0a0608'], 'linear-gradient(180deg,#3a5a9a,#f0a070 55%,#c27a4a 56%,#5a3220)', [['gl', {k: 'dunes'}]]],
  ['g2bokeh', 'Боке|Bokeh', ['#08060f', '#fff2e6', '#ffb070', '#c58bff', '#040309'], 'radial-gradient(circle at 30% 40%,#5a3a20 0 8%,transparent 9%),radial-gradient(circle at 70% 60%,#4a2a6a 0 10%,transparent 11%),#08060f', [['gl', {k: 'bokeh', q: .36}]]],
  ['g2waves', 'Хвилі|Waves', ['#05050f', '#f2f0ff', '#8a78ff', '#ff7a9a', '#03030a'], 'linear-gradient(180deg,#0a0a1e,#3a2a8a 45%,#ff6a8a 70%,#05050f)', [['gl', {k: 'waves'}]]],
];

/* old comet themes (3.8 / 3.86): the old thin lines were hardly visible, now they fly as real comets */
const FXC = {sgmeteor: {n: 12, c: '#ffffff', ang: 135, d0: 4, d1: 8, l0: 80, l1: 170}, sggalaxy: {n: 5, c: '#cfe0ff'}, sgnebula: {n: 3, c: '#ffd0f0'}, stars: {n: 3, c: '#cfd8ff'}, sgnova: {n: 4, c: '#ffd27a'}};

/* ---------- mount ---------- */
function unmount(host) { if (!host) return; host.querySelectorAll(':scope > .yd-sc').forEach(e => e.remove()); }
function mount(host, i, o) {
  unmount(host); const sc = SC[i]; if (!sc) return null;
  const box = document.createElement('div'); box.className = 'yd-sc'; box.dataset.sc = sc[0]; box.style.background = sc[3]; if (o && o.k) box._k = o.k;   // k: the canvases of a small preview draw only the pixels you see
  host.insertBefore(box, host.firstChild);
  sc[4].forEach(l => { try { LY[l[0]](box, l[1] || {}); } catch (_) {} });
  try { finish(box); } catch (_) {}
  if (o && o.dim) mk('sc-dim', box, 'background:rgba(0,0,0,' + (o.dim / 100) + ')');
  if (o && o.still) box.classList.add('still');
  return box;
}
function mountFx(host, fx) {
  unmount(host); const o = FXC[fx]; if (!o) return;
  const box = document.createElement('div'); box.className = 'yd-sc yd-sc-fx'; host.insertBefore(box, host.firstChild); LY.comets(box, o);
}
let curKey = '';
const scIdx = id => SC.findIndex(s => s[0] === id);
/* 3.97: LEGENDARY scenes (6th field = the challenge number) are locked until the challenge is done (ydChOwn, challenge.js) */
/* 3.98: RARITY. L = legendary (bought for coins OR got for a challenge), M = mythic (the best: a challenge OR a huge pile of coins; 'Heart of Yamato' only for ALL the challenges).
   LG[id] = {t: tier, ch: the challenge that gives it (0 = none), p: the price in coins (0 = not for sale), b: the bit in P.wl (the bought ones)} - change the prices here. */
const LG = {};   // 1.11: no rarity, no prices, no challenge locks: every wallpaper is free
const lgOf = i => (SC[i] && LG[SC[i][0]]) || null;
const wlBit = (P, b) => true;
const scOwned = i => true; // 1.11: all wallpapers 100% unlocked
const scLocked = i => false; // 1.11: no locks or coin prices
// 1.5: the line-up is cut to the best ~40 + the legendary ones; near-duplicates and the 100 generated colour variants (gx/gb/gm/gs/gh/go) are hidden.
// Hidden = not offered in the editor any more; a saved scene that is hidden still shows (the indexes stay, so old saves keep working).
const HIDE15 = ['comets', 'cometstorm', 'goldcomets', 'icecomets', 'galaxydust', 'planet', 'sunsetcity', 'cyberrain', 'snowfall', 'autumn', 'deepsea', 'coral', 'desert', 'volcano', 'golddust', 'pastelsky', 'candy', 'geometry', 'matrixgrid', 'sunrays', 'midnight', 'rosedusk', 'emerald', 'graphite', 'oceanaurora', 'bluehour', 'cosmicgold', 'skyday', 'meshaur', 'meshsea', 'cyberhex', 'portal', 'zenwater', 'stargate', 'nebulaforge', 'redplanet', 'twinmoons', 'redgiant', 'bluenebula', 'greennebula', 'cosmicdawn', 'asteroids', 'violetstars', 'neonpinkgrid', 'bluegrid', 'cyberdawn', 'synthgreen', 'cyberpurple', 'thunder', 'blizzard', 'cherryrain', 'seabreeze', 'purplemtn', 'forestfly', 'autumnleaves', 'icelandaurora', 'canyon', 'moonrain', 'pastelwaves', 'goldwaves', 'crimsonmesh', 'lavender', 'mintfresh', 'inkblue', 'neonshapes', 'bubbles', 'peach', 'matforest', 'matwine', 'matmocha', 'matslate', 'matnavy', 'matteal', 'matindigo', 'matolive', 'matrose', 'gx1', 'gb1', 'gm1', 'gs1', 'gh1', 'go1', 'gx2', 'gb2', 'gm2', 'gs2', 'gh2', 'go2', 'gx3', 'gb3', 'gm3', 'gs3', 'gh3', 'go3', 'gx4', 'gb4', 'gm4', 'gs4', 'gh4', 'go4', 'gx5', 'gb5', 'gm5', 'gs5', 'gh5', 'go5', 'gx6', 'gb6', 'gm6', 'gs6', 'gh6', 'go6', 'gx7', 'gb7', 'gm7', 'gs7', 'gh7', 'go7', 'gx8', 'gb8', 'gm8', 'gs8', 'gh8', 'go8', 'gx9', 'gb9', 'gm9', 'gs9', 'gh9', 'go9', 'gx10', 'gb10', 'gm10', 'gs10', 'gh10', 'go10', 'gx11', 'gb11', 'gm11', 'gs11', 'gh11', 'go11', 'gx12', 'gb12', 'gm12', 'gs12', 'gh12', 'go12', 'gx13', 'gb13', 'gm13', 'gs13', 'gh13', 'go13', 'gx14', 'gb14', 'gm14', 'gs14', 'gh14', 'go14', 'gx15', 'gb15', 'gm15', 'gs15', 'gh15', 'go15', 'gx16', 'gb16', 'gm16', 'gs16', 'gh16', 'go16', 'gx17', 'gb17', 'gm17', 'gs17'];
// 2.0: the heaviest scenes go too (measured cost >= 8 in SC_COST: they made the desktop lag), and Gargantua (the GPU black hole g2bh replaces it)
const HIDE20 = ['meteors', 'rainynight', 'storm', 'winternight', 'glassrain', 'matrixpulse', 'sakurashrine', 'pinkgalaxy', 'milkyway', 'stormsea', 'gargantua', 'g2bh'];   // 2.0: the black hole lagged and was gloomy: out of the picker (the index stays for old saves)
const HIDE = new Set(['lsprint', 'ltycoon', 'lmaster'].concat(HIDE15, HIDE20));   // 1.11: these scenes are hidden (the indexes stay, so old saves still work)
const scFree = () => SC.map((s, i) => i).filter(i => !HIDE.has(SC[i][0]));
window.YD_SC = SC;
window.ydScDef = function () {   // the chosen free scene (the colours of the whole desktop), null if none (a special theme wins over a scene)
  if (typeof state === 'undefined') return null;
  const n = state.scene | 0, s = n > 0 ? SC[n - 1] : null; if (!s || scLocked(n - 1)) return null;
  if (typeof ydDtTheme === 'function' && ydDtTheme()) return null;
  return {pal: {bg: s[2][0], text: s[2][1], accent: s[2][2], warm: s[2][3], panel: s[2][4]}};
};
window.ydScSync = function () {
  if (typeof state !== 'undefined' && state.dtheme) state.dtheme = 0;   // 1.11: special themes are gone   // called by applyPalette: shows the scene / the comets of an old theme (only when something changed)
  const host = document.querySelector('.wallpaper'); if (!host || typeof state === 'undefined') return;
  const th = typeof ydDtTheme === 'function' ? ydDtTheme() : null, n = state.scene | 0;
  const key = (window.ydMyBgOn && ydMyBgOn()) ? '' : (!th && n > 0 && SC[n - 1] && !scLocked(n - 1)) ? 's' + (n - 1) : (th && FXC[th.fx]) ? 'f' + th.fx : '';
  if (key === curKey) return; curKey = key;
  if (!key) { unmount(host); delete document.body.dataset.scene; return; }
  if (key[0] === 's') { mount(host, +key.slice(1)); document.body.dataset.scene = SC[+key.slice(1)][0]; } else { delete document.body.dataset.scene; mountFx(host, key.slice(1)); }
};


/* ---------- css (one place for everything) ---------- */
const css = `
.yd-sc{position:absolute;inset:0;overflow:hidden;pointer-events:none;z-index:-1}
.yd-sc-fx{background:none}
body[data-scene] .wallpaper,body[data-fx] .wallpaper{isolation:isolate}
.yd-sc *{position:absolute;pointer-events:none}
.yd-sc.still *{animation-play-state:paused!important}
.yd-sc:not(.yd-sc-fx){animation:scIn .8s ease-out}
@keyframes scIn{from{opacity:0}to{opacity:1}}
.sc-fin{inset:0;z-index:5}
html.wfx-nofin .sc-fin{display:none}
.sc-cv{image-rendering:auto}
.sc-st{left:0;top:0;width:1px;height:1px;border-radius:50%}
@keyframes scTw{from{opacity:.25}to{opacity:1}}
.sc-cm{left:0;top:0;width:var(--len);height:var(--th);border-radius:99px;opacity:0;transform-origin:100% 50%;background:linear-gradient(90deg,transparent,rgba(var(--cc),.4) 60%,rgb(var(--cc)));animation:scComet var(--d) linear var(--dl) infinite}
.sc-cm::after{content:"";position:absolute;right:calc(var(--th)*-1.5);top:50%;width:calc(var(--th)*7);height:calc(var(--th)*7);margin:calc(var(--th)*-3.5) calc(var(--th)*-1) 0 0;border-radius:50%;background:radial-gradient(circle,#fff 0 15%,rgba(var(--cc),.8) 30%,rgba(var(--cc),.22) 48%,transparent 70%)}
@keyframes scComet{0%{transform:translate(var(--x0),var(--y0)) rotate(var(--a));opacity:0}5%{opacity:1}50%{opacity:1}60%,100%{transform:translate(var(--x1),var(--y1)) rotate(var(--a));opacity:0}}
.sc-orb{border-radius:50%;background:radial-gradient(circle,rgba(var(--oc),.55),rgba(var(--oc),0) 68%);animation:scOrb var(--d) ease-in-out var(--dl) infinite alternate}
@keyframes scOrb{from{transform:translate(0,0) scale(.9);opacity:var(--o0)}to{transform:translate(var(--mx),var(--my)) scale(1.15);opacity:var(--o1)}}
.sc-p{animation:scMove var(--d) linear var(--dl) infinite}
@keyframes scMove{0%{transform:translate(0,0) rotate(var(--r0,0deg));opacity:0}8%{opacity:var(--op,.8)}92%{opacity:var(--op,.8)}100%{transform:translate(var(--sx,0),var(--sy,120vh)) rotate(var(--r1,0deg));opacity:0}}
.sc-rain{background:linear-gradient(180deg,transparent,rgba(var(--cc),.75))}
.sc-snow{border-radius:50%;background:rgba(var(--cc),.9);box-shadow:0 0 5px rgba(var(--cc),.6)}
.sc-petal{border-radius:80% 0 80% 0;background:rgba(var(--cc),.85)}
.sc-ember,.sc-dust{border-radius:50%;background:rgb(var(--cc));box-shadow:0 0 8px 2px rgba(var(--cc),.7)}
.sc-dust{box-shadow:0 0 6px 1px rgba(var(--cc),.6)}
.sc-bubble{border-radius:50%;border:1px solid rgba(var(--cc),.6);background:radial-gradient(circle at 32% 30%,rgba(var(--cc),.5),rgba(var(--cc),.05) 55%)}
.sc-ff{width:4px;height:4px;border-radius:50%;background:rgb(var(--cc));box-shadow:0 0 10px 3px rgba(var(--cc),.7);animation:scWander var(--d) ease-in-out var(--dl) infinite alternate,scBlink var(--b) ease-in-out var(--dl) infinite alternate}
@keyframes scWander{from{transform:translate(0,0)}to{transform:translate(var(--mx),var(--my))}}
@keyframes scBlink{from{opacity:.15}to{opacity:1}}
.sc-band{left:-30%;right:-30%;height:46%;-webkit-mask-image:linear-gradient(180deg,#000 30%,transparent);mask-image:linear-gradient(180deg,#000 30%,transparent);transform-origin:50% 100%;animation:scBand var(--d) ease-in-out var(--dl) infinite alternate}
@keyframes scBand{from{transform:translateX(-6%) skewX(-8deg) scaleY(.85);opacity:.5}to{transform:translateX(6%) skewX(8deg) scaleY(1.15);opacity:1}}
.sc-wave{left:-15vw;width:130vw;height:130vw;border-radius:42%;animation:scSpin var(--d) linear infinite}
@keyframes scSpin{to{transform:rotate(360deg)}}
.sc-rg,.sc-lt{left:0;right:0;bottom:0}
.sc-lt{animation:scTw 5s ease-in-out infinite alternate}
.sc-bd{border-radius:50%;animation:scBreath 12s ease-in-out infinite alternate}
.sc-gl{border-radius:50%;animation:scBreath var(--d) ease-in-out var(--dl) infinite alternate}
@keyframes scBreath{from{transform:scale(1);opacity:.75}to{transform:scale(1.1);opacity:1}}
.sc-cl{left:0;border-radius:50%;animation:scCloud var(--d) linear var(--dl) infinite}
@keyframes scCloud{from{transform:translateX(-65vw)}to{transform:translateX(115vw)}}
.sc-sh{animation:scShape var(--d) ease-in-out var(--dl) infinite alternate}
@keyframes scShape{from{transform:rotate(0deg) translateY(0)}to{transform:rotate(160deg) translateY(-6vh)}}
.sc-rays{left:-10%;top:-5%;width:120%;height:135%;-webkit-mask-image:linear-gradient(180deg,#000,transparent 80%);mask-image:linear-gradient(180deg,#000,transparent 80%);transform-origin:50% 0;animation:scSway 22s ease-in-out infinite alternate}
@keyframes scSway{from{transform:rotate(-5deg)}to{transform:rotate(5deg)}}
.sc-grid{left:0;right:0;top:-48px;bottom:0;background-size:48px 48px;animation:scGrid 6s linear infinite}
@keyframes scGrid{to{transform:translateY(48px)}}
.sc-scan{left:0;right:0;top:-30%;height:30%;animation:scScan 8s linear infinite}
@keyframes scScan{to{transform:translateY(440%)}}
.sc-flash{inset:0;opacity:0;animation:scFlash 9s linear var(--dl) infinite}
@keyframes scFlash{0%,6%,100%{opacity:0}1%{opacity:0}2%{opacity:.55}3%{opacity:.1}4%{opacity:.45}5%{opacity:0}}
.sc-vig{inset:0;background:radial-gradient(ellipse at 50% 50%,transparent 45%,rgba(0,0,0,.45))}
.sc-dim{inset:0}
.sc-cv{left:0;top:0;width:100%;height:100%}
.sc-sky,.sc-sstars{inset:0}
.sc-sstars{transition:opacity 3s}
.sc-sun,.sc-moon{border-radius:50%;opacity:0;transition:opacity 3s}
.sc-sun{width:12vmin;height:12vmin;margin:-6vmin 0 0 -6vmin;background:radial-gradient(circle at 40% 36%,#fffbe0,#ffd25a 60%,#ff9a3a);box-shadow:0 0 6vmin rgba(255,210,100,.6),0 0 16vmin rgba(255,170,60,.28)}
.sc-moon{width:9vmin;height:9vmin;margin:-4.5vmin 0 0 -4.5vmin;background:radial-gradient(circle at 38% 34%,#fffdf0,#e6e0c4 62%,#c8c2a6);box-shadow:0 0 4vmin rgba(255,253,240,.4)}
.sc-mesh{border-radius:50%;animation:scMesh var(--d) ease-in-out var(--dl) infinite alternate}
@keyframes scMesh{from{transform:translate(0,0) scale(.85) rotate(0deg)}to{transform:translate(var(--mx),var(--my)) scale(1.25) rotate(40deg)}}
.sc-drop{border-radius:50% 50% 50% 50%/60% 60% 40% 40%;background:radial-gradient(ellipse at 36% 28%,rgba(255,255,255,.75),rgba(var(--cc),.22) 55%,rgba(var(--cc),.05));box-shadow:inset 0 -2px 3px rgba(0,0,0,.25),0 1px 2px rgba(255,255,255,.18);animation:scDrop var(--d) ease-in var(--dl) infinite}
@keyframes scDrop{0%{transform:translateY(0);opacity:0}8%{opacity:1}50%{transform:translateY(0)}58%{transform:translateY(calc(var(--sy)*.3))}72%{transform:translateY(calc(var(--sy)*.32))}94%{opacity:1}100%{transform:translateY(var(--sy));opacity:0}}
/* the editor (Edit -> STYLE -> COLOURS) */
.sc-grid4{grid-template-columns:repeat(4,1fr)!important;margin-bottom:8px}
.sc-card strong{display:block;white-space:nowrap;overflow:hidden;text-overflow:ellipsis}
.sc-card{position:relative}
.sc-lg{position:absolute;left:6px;top:4px;font-size:13px;line-height:1;text-shadow:0 1px 3px rgba(0,0,0,.8);pointer-events:none}
.sc-card.legend .sc-pv{box-shadow:inset 0 -3px 0 var(--warm),0 0 14px rgba(255,200,90,.45)!important}
.sc-card.locked .sc-pv{filter:grayscale(.75) brightness(.7)}
.sc-card.legend strong{color:var(--warm)}
.sc-card.mythic .sc-pv{box-shadow:inset 0 -3px 0 #ff7ae0,0 0 18px rgba(255,90,220,.65),0 0 32px rgba(120,200,255,.4)!important}
.sc-card.mythic strong{background:linear-gradient(90deg,#ff7ae0,#7ae8ff,#ffe27a);-webkit-background-clip:text;background-clip:text;color:transparent}
.sc-card.locked .sc-pv{filter:saturate(.55) brightness(.8)}
.sc-price{position:absolute;right:5px;top:4px;font-size:9.5px;line-height:1;padding:2px 5px;border-radius:99px;background:rgba(0,0,0,.65);color:var(--warm);pointer-events:none;letter-spacing:.04em}
.sc-sec{grid-column:1/-1;display:flex;flex-direction:column;gap:2px;padding:12px 4px 4px;margin-top:6px;border-top:1px solid rgba(255,255,255,.14)}
.sc-sec b{font-size:12.5px;letter-spacing:.2em;color:var(--warm)}.sc-sec small{font-size:10.5px;opacity:.65}
.sc-sec.myth b{background:linear-gradient(90deg,#ff7ae0,#7ae8ff,#ffe27a);-webkit-background-clip:text;background-clip:text;color:transparent}
.sc-pv-apply:disabled{opacity:.6;cursor:not-allowed}
.sc-fv{position:absolute;right:5px;top:4px;font-size:15px;line-height:1;color:rgba(255,255,255,.45);text-shadow:0 1px 3px rgba(0,0,0,.7);cursor:pointer;padding:2px 3px;opacity:0;transition:opacity .15s,transform .15s}
.sc-card:hover .sc-fv,.sc-fv.on{opacity:1}.sc-fv.on{color:#ffcf40}.sc-fv:hover{transform:scale(1.25)}
.sc-pv{height:58px!important;display:block!important;border-radius:3px;background-size:cover}
.sc-btns{display:flex;flex-wrap:wrap;gap:8px;margin:4px 0 6px}
.sc-b{border:1px solid rgba(255,255,255,.12);background:rgba(255,255,255,.04);color:rgba(235,241,244,.82);padding:8px 13px;font:inherit;font-size:11px;letter-spacing:.08em;cursor:pointer}
.sc-b:hover{background:rgba(255,255,255,.09)}.sc-b.on{border-color:var(--accent);color:var(--accent);background:rgba(var(--a),.14)}
.sw-box{display:grid;gap:10px;margin-bottom:10px}
.sw-box select{background:rgba(255,255,255,.05);color:inherit;border:1px solid rgba(255,255,255,.14);padding:8px 10px;font:inherit;font-size:12px;width:100%}
.sw-box select option{background:#10161d;color:#e7edf2}
.sw-box .pickers{grid-template-columns:repeat(5,1fr);padding-bottom:0}
/* 3.96: live preview of a scene (a real-size copy, scaled down), auto-change */
.sc-prev{margin:2px auto 10px;max-width:400px;border:1px solid rgba(255,255,255,.14);background:#0e141b}
#scPrev{position:sticky;top:-20px;z-index:6;max-width:none;margin:2px 0 10px;padding:8px;display:flex;flex-wrap:wrap;gap:12px;box-shadow:0 8px 18px rgba(0,0,0,.5)}
#scPrev .sc-stage{flex:0 1 300px;width:300px;max-width:100%}
#scPrev .sc-pv-bar{flex:1 1 180px;flex-direction:column;align-items:stretch;justify-content:space-between;padding:2px 0}
#scPrev .sc-pv-info{gap:8px}
#scPrev .sc-pv-info strong{font-size:14px;white-space:normal}
#scPrev .sc-pv-info small{flex-wrap:wrap}
.sc-stage{position:relative;width:100%;overflow:hidden;background:#080c14;contain:paint}
.sc-stage.empty::after{content:attr(data-hint);position:absolute;inset:0;display:grid;place-items:center;text-align:center;padding:12px;font-size:12px;letter-spacing:.06em;color:rgba(235,241,244,.55)}
.sc-vp{position:absolute;left:0;top:0;transform-origin:0 0;isolation:isolate;overflow:hidden;pointer-events:none}
.sc-ov{position:absolute;inset:0;pointer-events:none;overflow:hidden}
.sc-ov>*{position:absolute;pointer-events:none}
.sc-mk-t{left:6%;top:9%;font-weight:700;font-size:3.2em;line-height:1;letter-spacing:.04em;text-shadow:0 2px 12px rgba(0,0,0,.35)}
.sc-mk-l{left:6%;top:calc(9% + 3.7em);width:7em;height:.28em;border-radius:99px}
.sc-mk-d{left:6%;top:calc(9% + 4.3em);font-size:1em;letter-spacing:.14em;opacity:.85;text-shadow:0 1px 6px rgba(0,0,0,.35)}
.sc-mk-p{right:5%;bottom:8%;padding:.5em .8em;border-radius:.5em;font-size:.9em;letter-spacing:.08em;border:1px solid;box-shadow:0 4px 14px rgba(0,0,0,.3)}
.sc-mk-w{left:50%;top:50%;width:46%;height:74%;transform:translate(-50%,-50%);display:grid;place-items:center;box-shadow:0 6px 22px rgba(0,0,0,.35)}
.sc-mk-w i{width:34%;aspect-ratio:1;border-radius:50%;border:.35em solid;border-top-color:transparent}
.sc-pv-bar{display:flex;align-items:center;gap:10px;padding:8px 10px}
.sc-pv-info{flex:1;min-width:0;display:grid;gap:3px}
.sc-pv-info strong{font-size:12px;letter-spacing:.08em;white-space:nowrap;overflow:hidden;text-overflow:ellipsis}
.sc-pv-info small{font-size:10.5px;opacity:.6;display:flex;gap:4px;align-items:center;min-height:12px}
.sc-pv-info small i{width:10px;height:10px;border-radius:50%;border:1px solid rgba(255,255,255,.25);display:inline-block}
.sc-card.prev{outline:2px solid var(--accent);outline-offset:-2px}
.sc-rot{display:flex;flex-wrap:wrap;gap:6px;align-items:center;margin:2px 0 4px}
.sc-rot>span{font-size:11px;opacity:.7;margin-right:4px}
.sc-note{font-size:10.5px;opacity:.55;margin:0 0 10px;line-height:1.4}
.sw-box .sc-prev{margin:0 auto;box-shadow:none;width:100%;max-width:400px}
/* 3.98b: rarity, price badge, special themes */
.sc-price.ok{color:#9cff9c}
.sc-rt{font-style:normal;font-size:9.5px;letter-spacing:.12em;margin-left:8px;padding:2px 6px;border-radius:99px;vertical-align:middle;background:rgba(0,0,0,.45)}
.sc-rt.l{color:#ffcf40;border:1px solid rgba(255,207,64,.5)}
.sc-rt.m{color:#ff9af0;border:1px solid rgba(255,122,224,.6);box-shadow:0 0 8px rgba(255,90,220,.4)}
.dt-rar{position:absolute;left:5px;top:4px;font-size:8.5px;line-height:1;padding:2px 5px;border-radius:99px;background:rgba(0,0,0,.6);letter-spacing:.08em;pointer-events:none}
.dt-card{position:relative}
.dt-card.r0 .dt-rar{color:#aab6c3}.dt-card.r1 .dt-rar{color:#5aaeff}.dt-card.r2 .dt-rar{color:#c58aff}.dt-card.r3 .dt-rar{color:#ffcf40}.dt-card.r4 .dt-rar{color:#ff9af0}
.dt-card.r0{box-shadow:inset 0 -2px 0 #6f7b88}.dt-card.r1{box-shadow:inset 0 -2px 0 #3d8fe6}.dt-card.r2{box-shadow:inset 0 -2px 0 #a35cf0,0 0 10px rgba(163,92,240,.3)}
.dt-card.r3{box-shadow:inset 0 -2px 0 #ffcf40,0 0 14px rgba(255,200,90,.45)}.dt-card.r4{box-shadow:inset 0 -2px 0 #ff7ae0,0 0 18px rgba(255,90,220,.6),0 0 30px rgba(120,200,255,.35)}
.dt-card.prev{outline:2px solid var(--accent);outline-offset:-2px}
.sc-sec.r0 b{color:#aab6c3}.sc-sec.r1 b{color:#5aaeff}.sc-sec.r2 b{color:#c58aff}
#dtPrev{position:sticky;top:-20px;z-index:6;margin:2px 0 10px;padding:8px;display:flex;flex-wrap:wrap;gap:12px;border:1px solid rgba(255,255,255,.14);background:#0e141b;box-shadow:0 8px 18px rgba(0,0,0,.5)}
#dtPrev .sc-stage{flex:0 1 300px;width:300px;max-width:100%}
#dtPrev .sc-pv-bar{flex:1 1 180px;flex-direction:column;align-items:stretch;justify-content:space-between;padding:2px 0}
#dtPrev .sc-pv-info{gap:8px}#dtPrev .sc-pv-info strong{font-size:14px;white-space:normal}
.sc-fr{width:100%;height:100%;border:0;display:block}
`;
const st = document.createElement('style'); st.textContent = css; (document.head || document.documentElement).appendChild(st);

/* ---------- the editor (main page only) ---------- */
const TX = {
  UA: {scLocked: '\uD83D\uDD12 пройди челендж «{n}»', scLockP: '\uD83D\uDD12 {p} монет або челендж «{n}»', scLockC: '\uD83D\uDD12 {p} монет', scBuy: 'КУПИТИ · {p}', scBuySure: 'ТОЧНО? ТИСНИ ЩЕ · {p}', scBought: 'Куплено шпалеру: {n}', scNoCoins: 'Не вистачає монет: треба {p}', scInRun: 'Під час челенджу купувати не можна: заверши його або зупини', scLegH: 'ЛЕГЕНДАРНІ ШПАЛЕРИ', scLegS: 'Живі шпалери рідкості «легендарна». Купуються за монети або дістаються за челенджі.', scMytH: 'МІФІЧНІ ШПАЛЕРИ', scMytS: 'Найвища рідкість, найкращі шпалери гри. За челенджі або за дуже великі гроші.', scLeg: 'ЛЕГЕНДАРНА', scHead: 'ШПАЛЕРИ СТОЛУ', scSub: 'Багато живих шпалер: комети, сяйво, дощ, місто, океан, лава... Усі безкоштовні. Колір усього столу підлаштовується під шпалеру. Натисни ще раз, щоб вимкнути.', scRnd: 'ВИПАДКОВА', scOff: 'БЕЗ ШПАЛЕР'},
  EN: {scLocked: '\uD83D\uDD12 finish the challenge "{n}"', scLockP: '\uD83D\uDD12 {p} coins or the challenge "{n}"', scLockC: '\uD83D\uDD12 {p} coins', scBuy: 'BUY · {p}', scBuySure: 'SURE? TAP AGAIN · {p}', scBought: 'Wallpaper bought: {n}', scNoCoins: 'Not enough coins: you need {p}', scInRun: 'You cannot buy during a challenge: finish or stop it first', scLegH: 'LEGENDARY WALLPAPERS', scLegS: 'Living wallpapers of the legendary rarity. Bought for coins or got for challenges.', scMytH: 'MYTHIC WALLPAPERS', scMytS: 'The highest rarity, the best wallpapers of the game. For challenges or for a huge pile of coins.', scLeg: 'LEGENDARY', scHead: 'DESKTOP SCENES (FREE)', scSub: 'Many living wallpapers: comets, aurora, rain, city, ocean, lava... All free. The colours of the whole desktop follow the scene. Tap again to turn it off.', scRnd: 'RANDOM', scOff: 'NO SCENE'}
};
const T = () => TX[(typeof state !== 'undefined' && state.uiLang === 'EN') ? 'EN' : 'UA'];
const nm = s => s[1].split('|')[(typeof state !== 'undefined' && state.uiLang === 'EN') ? 1 : 0];
const $id = id => document.getElementById(id);
function afterChange() { save(); applyPalette(); if (typeof renderPalettes === 'function') renderPalettes(); if (typeof renderPickers === 'function') renderPickers(); }

Object.assign(TX.UA, {rndT: 'Що змінює «Випадкова»', rnd_sc: 'Шпалера', rnd_th: 'Особливий стиль', rnd_pal: 'Проста палітра', rnd_tpl: 'Шаблон годинника', rnd_fx: 'Ефекти шпалер', rndDone: 'Випадковий вигляд', rndLast: 'Хоча б один пункт має лишатися ввімкненим', rndNote: 'З увімкнених «основ» (шпалера, особливий стиль столу, проста палітра) береться одна випадкова, а шаблон годинника й ефекти (кіно-фініш, паралакс, хвилі від кліку) додаються поверх. Особливі стилі беруться лише з відкритих.'});
Object.assign(TX.EN, {rndT: 'What RANDOM changes', rnd_sc: 'Wallpaper', rnd_th: 'Special style', rnd_pal: 'Plain palette', rnd_tpl: 'Clock template', rnd_fx: 'Wallpaper effects', rndDone: 'Random look', rndLast: 'At least one item must stay on', rndNote: 'One random base is taken from the ticked ones (wallpaper, special desktop style, plain palette); the clock template and the effects (film finish, parallax, click ripples) are added on top. Special styles come only from the unlocked ones.'});
Object.assign(TX.UA, {scDay: 'ШПАЛЕРА ДНЯ', scFavT: 'Улюблена (якщо їх 2+, «Випадкова» й автозміна беруть лише їх)', scPrevHint: 'Обери шпалеру: тут з\u2019явиться живий предпоказ', scApply: 'ЗАСТОСУВАТИ', scUnapply: 'ВИМКНУТИ', scNow: 'Зараз на столі', scTry: 'Попередній перегляд (ще не застосовано)', scRot: 'Автозміна', scRotOff: 'ВИМК.', scMin: 'хв', scRotNote: 'Шпалери самі міняються на випадкову через обраний час. Міняє те саме, що кнопка «Випадкова» (див. вище). Подвійний клік по картці застосовує одразу.'});
Object.assign(TX.EN, {scDay: 'WALLPAPER OF THE DAY', scFavT: 'Favourite (with 2+, RANDOM and the auto-change pick only from them)', scPrevHint: 'Pick a wallpaper: a live preview appears here', scApply: 'APPLY', scUnapply: 'TURN OFF', scNow: 'On the desktop now', scTry: 'Preview (not applied yet)', scRot: 'Auto-change', scRotOff: 'OFF', scMin: 'min', scRotNote: 'The wallpaper switches to a random one after the chosen time. It changes the same things as the RANDOM button (see above). Double-click a card to apply it at once.'});

Object.assign(TX.UA, {
  scG1: ['ЛЕГЕНДАРНІ · ЗА ЧЕЛЕНДЖІ', 'Нагорода за виконаний челендж. За монети не продаються.'],
  scG2: ['ЛЕГЕНДАРНІ · ЗА МОНЕТИ', 'Купуються за монети. Це дуже дорого, ціни ростуть угору по списку.'],
  scG3: ['МІФІЧНІ · ЗА ЧЕЛЕНДЖІ', 'Найважчі челенджі. «Серце Ямато» дається лише за ВСІ челенджі.'],
  scG4: ['МІФІЧНІ · ЗА МОНЕТИ', 'Найвища рідкість і космічні ціни: десятки квінтильйонів монет.'],
  scMyth: 'МІФІЧНА',
  rar: ['ЗВИЧАЙНА', 'РІДКІСНА', 'ЕПІЧНА', 'ЛЕГЕНДАРНА', 'МІФІЧНА'], dtLockTap: 'Тема ще закрита: можна лише подивитись. Умова: ', dtPrevHint: 'Обери тему: тут з\u2019явиться живий предпоказ'
});
Object.assign(TX.EN, {
  scG1: ['LEGENDARY · FOR CHALLENGES', 'The reward of a finished challenge. Not for sale.'],
  scG2: ['LEGENDARY · FOR COINS', 'Bought for coins. Very expensive, the prices go up down the list.'],
  scG3: ['MYTHIC · FOR CHALLENGES', 'The hardest challenges. "Heart of Yamato" needs ALL the challenges.'],
  scG4: ['MYTHIC · FOR COINS', 'The highest rarity and cosmic prices: tens of quintillions of coins.'],
  scMyth: 'MYTHIC',
  rar: ['COMMON', 'RARE', 'EPIC', 'LEGENDARY', 'MYTHIC'], dtLockTap: 'Theme still locked: you can only look. Goal: ', dtPrevHint: 'Pick a theme: a live preview appears here'
});

/* ---------- 3.96: the live PREVIEW: the scene is built at the real screen size and scaled down, so it looks exactly like on the desktop ---------- */
function makePrev(cls) {
  const st = document.createElement('div'); st.className = 'sc-stage empty ' + (cls || '');
  const vp = document.createElement('div'); vp.className = 'sc-vp'; st.appendChild(vp);
  const ov = document.createElement('div'); ov.className = 'sc-ov'; st.appendChild(ov);
  const o = {st, vp, ov, key: null};
  /* it lives only while it is on the screen: closed settings (or another page of them) went on drawing a second full-size wallpaper nobody saw */
  const eo = document.getElementById('editorOverlay'); let held = null, seen = false, args = null;
  const live = () => seen && !(eo && eo.contains(st) && !eo.classList.contains('open'));
  const sync = () => {
    if (live()) { if (held) { const h = held; held = null; o.key = null; o.show(h[0], h[1]); } }
    else if (!held && args) { held = args; unmount(vp); o.key = null; }
  };
  new IntersectionObserver(l => { seen = l[l.length - 1].isIntersecting; sync(); }).observe(st);
  if (eo) new MutationObserver(sync).observe(eo, {attributes: true, attributeFilter: ['class']});
  o.fit = () => {
    const W = Math.max(640, innerWidth || 1920), H = Math.max(360, innerHeight || 1080), w = st.clientWidth || 300;
    st.style.aspectRatio = W + ' / ' + H; vp.style.width = W + 'px'; vp.style.height = H + 'px'; vp.style.transform = 'scale(' + (w / W) + ')'; ov.style.fontSize = Math.max(8, w / 30) + 'px';
  };
  if (typeof ResizeObserver === 'function') new ResizeObserver(o.fit).observe(st); else window.addEventListener('resize', o.fit);
  o.show = (i, opt) => {   // i = 0-based scene, < 0 = nothing; opt: dim, still, mock ('desk' | 'win'), pal, w (the window look)
    opt = opt || {}; args = [i, opt]; if (!live()) { held = args; return; }
    const key = [i, opt.dim | 0, opt.still ? 1 : 0, opt.mock || '', (opt.pal || []).join(), opt.w ? opt.w.r + ',' + opt.w.pa + ',' + opt.w.bd : ''].join('|');
    if (key === o.key) return; o.key = key; o.fit();
    const sc = SC[i], pal = opt.pal || (sc && sc[2]);
    st.setAttribute('data-hint', T().scPrevHint); st.classList.toggle('empty', !sc && !opt.pal);
    st.style.background = !sc && opt.pal ? opt.pal[0] : '';
    if (sc) mount(vp, i, {dim: opt.dim | 0, still: !!opt.still, k: Math.min(1, (st.clientWidth || 300) / Math.max(640, innerWidth || 1920) * 1.25)}); else unmount(vp);
    ov.innerHTML = '';
    if (!pal || !opt.mock) return;
    const add = (cls, css, txt) => { const e = document.createElement('div'); e.className = cls; e.style.cssText = css; if (txt) e.textContent = txt; ov.appendChild(e); return e; };
    if (opt.mock === 'win') {
      const w = opt.w || {}, c = (pal[4] || '#000').replace('#', ''), rgb = [0, 2, 4].map(k => parseInt(c.substr(k, 2), 16) || 0).join(',');
      const bx = add('sc-mk-w', 'background:rgba(' + rgb + ',' + ((w.pa || 90) / 100) + ');border:' + (w.bd || 0) + 'px solid ' + pal[2] + ';border-radius:' + ((w.r || 16) / 2) + 'px'); const ring = document.createElement('i'); ring.style.borderColor = pal[2]; ring.style.borderTopColor = 'transparent'; bx.appendChild(ring);
      add('sc-mk-p', 'right:auto;left:50%;transform:translateX(-50%);bottom:12%;color:' + pal[1] + ';border-color:transparent;background:none;box-shadow:none', '12 345');
    } else {
      const d = new Date(), z = n => (n < 10 ? '0' : '') + n;
      add('sc-mk-t', 'color:' + pal[1], z(d.getHours()) + ':' + z(d.getMinutes()));
      add('sc-mk-l', 'background:' + pal[2]);
      add('sc-mk-d', 'color:' + pal[1], z(d.getDate()) + '.' + z(d.getMonth() + 1) + '.' + d.getFullYear());
      add('sc-mk-p', 'background:' + pal[4] + ';border-color:' + pal[2] + ';color:' + pal[3], 'YAMATO');
    }
  };
  return o;
}
let scPrev = null, scWrap = null, scSel = -2, scHover = -1, scHT = 0, rotLast = Date.now();
function scPrevUpdate() {   // the preview + its name + the button: what is under the mouse, else what was chosen
  if (!scPrev) return; const tx = T(), cur = (state.scene | 0) - 1, idx = scHover >= 0 ? scHover : scSel, sc = SC[idx];
  scPrev.show(idx, {mock: 'desk'});
  const nmEl = scWrap.querySelector('.sc-pv-info strong'), sm = scWrap.querySelector('.sc-pv-info small'), bt = scWrap.querySelector('.sc-pv-apply');
  nmEl.textContent = sc ? nm(sc) : tx.scPrevHint; sm.textContent = '';
  if (sc) { sc[2].forEach(c => { const d = document.createElement('i'); d.style.background = c; sm.appendChild(d); }); const t = document.createElement('span'); t.style.marginLeft = '6px'; t.textContent = idx === cur ? tx.scNow : tx.scTry; sm.appendChild(t); }
  bt.style.display = sc ? '' : 'none'; bt.textContent = idx === cur ? tx.scUnapply : tx.scApply; bt.classList.toggle('on', idx !== cur); bt.disabled = false; bt.dataset.i = idx;
  document.querySelectorAll('#sceneGrid .sc-card').forEach(b => b.classList.toggle('prev', +b.dataset.i === idx));
}

/* 3.96: FAVOURITES (state.scfav = ids): with two or more, RANDOM and the auto-change pick only from them; WALLPAPER OF THE DAY = the same scene for everybody on the same date */
const favIdx = () => (typeof state !== 'undefined' && Array.isArray(state.scfav)) ? state.scfav.map(scIdx).filter(i => i >= 0) : [];
function randScene(cur) { const f = favIdx().filter(i => !scLocked(i)), pool = f.length >= 2 ? f : scFree(); let i, g = 0; do { i = pool[Math.floor(Math.random() * pool.length)]; } while (pool.length > 1 && i === cur && ++g < 30); return i; }
/* 1.2: RANDOM changes the whole look. state.rnd = which parts it may touch. ONE base is drawn from the ticked ones (scene / special style / plain palette), the clock template and the effects are added on top. */
const RND_KEYS = ['sc', 'th', 'pal', 'tpl', 'fx'];
function rndOpts() { const r = (typeof state !== 'undefined' && state.rnd && typeof state.rnd === 'object') ? state.rnd : {}, o = {}; RND_KEYS.forEach(k => o[k] = r[k] === undefined ? ((k === 'sc' || k === 'th') ? 1 : 0) : (r[k] ? 1 : 0)); if (!RND_KEYS.some(k => o[k])) o.sc = 1; return o; }
function ydRandomLook() {
  const o = rndOpts(), rn = n => Math.floor(Math.random() * n), tx = T(), did = [];
  const own = [];
  const bases = []; if (o.sc) bases.push('sc'); if (own.length) bases.push('th'); if (o.pal) bases.push('pal');
  if (!bases.length && !o.tpl && !o.fx) bases.push('sc');
  const base = bases.length ? bases[rn(bases.length)] : '';
  if (base === 'sc') { const i = randScene((state.scene | 0) - 1); scSel = i; scHover = -1; state.scene = i + 1; state.dtheme = 0; did.push(tx.rnd_sc); }
  else if (base === 'pal') { let i, g = 0; do { i = rn(palettes.length); } while (palettes.length > 1 && i === state.palette && ++g < 30); state.palette = i; state.scene = 0; state.dtheme = 0; did.push(tx.rnd_pal); }
  if (o.tpl) { let i, g = 0; do { i = rn(TPL_COUNT); } while (TPL_COUNT > 1 && i === state.tpl && ++g < 30); state.tpl = i; did.push(tx.rnd_tpl); }
  if (o.fx) { state.wfx = Object.assign({}, state.wfx || {}, {fin: rn(2), par: rn(2), rip: rn(2)}); did.push(tx.rnd_fx); }
  afterChange();
  try { if (o.tpl && typeof applyVisual === 'function') { applyVisual(); if (typeof renderTemplates === 'function') renderTemplates(); if (typeof replay === 'function') replay(); } } catch (_) {}
  try { if (o.fx && typeof ydWfxSync === 'function') ydWfxSync(); } catch (_) {}
  try { if (typeof ydScUi === 'function') ydScUi(); } catch (_) {}
  try { if (typeof toast === 'function' && arguments[0] !== true) toast(tx.rndDone + ': ' + did.join(' · ')); } catch (_) {}
}
window.ydRandomLook = ydRandomLook;
function dayScene() { const d = new Date(), n = d.getFullYear() * 372 + (d.getMonth() + 1) * 31 + d.getDate(); const pool = scFree(); return pool[Math.floor(((n * 2654435761) % 4294967296) / 4294967296 * pool.length)]; }   // 3.97: the wallpaper of the day is never a legendary one
window.ydScDay = dayScene;
window.ydScFavToggle = function (id) { if (!Array.isArray(state.scfav)) state.scfav = []; const k = state.scfav.indexOf(id); if (k >= 0) state.scfav.splice(k, 1); else if (state.scfav.length < 80) state.scfav.push(id); save(); };
window.ydSceneList = SC;   // part 44: read-only handle for the test bots (extras/arena/bots.js)
window.ydScSet = function (i) {   // i = 0-based index; the same call again turns it off; i < 0 = off
  if (state.mybg && state.mybg.on) { state.mybg.on = 0; if (window.ydMyBgSync) ydMyBgSync(); }   // part 3: choosing a live scene switches the own background off
  state.scene = (i < 0 || (state.scene | 0) === i + 1) ? 0 : i + 1; state.dtheme = 0; afterChange();
  if (i >= 0 && lgOf(i) && (state.scene | 0) === i + 1 && state.wfx && state.wfx.cnf && typeof ydConfetti === 'function') ydConfetti(40);   // 3.97: a little firework for a legendary one
};
const SC_CAT = {
  gargantua: 'epic', lblackhole: 'epic', lgalaxy: 'epic', mquasar: 'epic', mgenesis: 'epic',
  lnova: 'epic', lsun: 'epic', pulsarwave: 'epic', mtesseract: 'epic', mmandala: 'epic',
  mtunnel: 'epic', lmaster: 'epic', mflow: 'epic', mjulia: 'epic', lomega: 'epic',
  stargate: 'epic', portal: 'epic',
  lsaturn: 'space', lnebula: 'space', nebula: 'space', warp: 'space', lwarp: 'space',
  warpvio: 'space', warpgold: 'space', cosmicgold: 'space', planet: 'space', cometstorm: 'space',
  comets: 'space', goldcomets: 'space', icecomets: 'space', meteors: 'space', starrynight: 'space',
  constel: 'space', skyday: 'space', galaxydust: 'space', solarflare: 'space', nebulaforge: 'space',
  cybercity: 'cyber', lsynth: 'cyber', coderain: 'cyber', coderaincy: 'cyber', coderainred: 'cyber',
  matrixpulse: 'cyber', cyberrain: 'cyber', neoncity: 'cyber', retrowave: 'cyber', retrosunset: 'cyber',
  cyberhex: 'cyber', neural: 'cyber', matrixgrid: 'cyber', geometry: 'cyber', rainynightcity: 'cyber',
  auroramtn: 'nature', laurora: 'nature', violetaurora: 'nature', aurorafjord: 'nature', glassrain: 'nature',
  lstorm: 'nature', storm: 'nature', rainynight: 'nature', sakura: 'nature', sakurashrine: 'nature',
  moonlake: 'nature', fireflies: 'nature', deepsea: 'nature', biosea: 'nature', coral: 'nature',
  oceandawn: 'nature', oceanaurora: 'nature', bluehour: 'nature', mistforest: 'nature', autumn: 'nature',
  lsnow: 'nature', snowfall: 'nature', winternight: 'nature', lfire: 'nature', lava: 'nature',
  volcano: 'nature', desert: 'nature', zenwater: 'nature',
  lplasma: 'abstract', lcrystal: 'abstract', lzen: 'abstract', meshaur: 'abstract', meshsun: 'abstract',
  meshsea: 'abstract', sunsetcity: 'abstract', lgold: 'abstract', ltycoon: 'abstract', golddust: 'abstract',
  sunrays: 'abstract', rosedusk: 'abstract', emerald: 'abstract', midnight: 'abstract', candy: 'abstract',
  minimal: 'abstract', pastelsky: 'abstract', graphite: 'abstract', lofiforest: 'abstract'
};

Object.assign(SC_CAT, {pinkgalaxy: 'space', blueplanet: 'space', redplanet: 'space', eclipse: 'space', twinmoons: 'space', deepspace: 'space', redgiant: 'space', bluenebula: 'space', greennebula: 'space', cosmicdawn: 'space', asteroids: 'space', milkyway: 'space', violetstars: 'space'});
Object.assign(SC_CAT, {neonpinkgrid: 'cyber', bluegrid: 'cyber', vaporwave: 'cyber', hackerred: 'cyber', datastream: 'cyber', nightdrive: 'cyber', cyberdawn: 'cyber', synthgreen: 'cyber', cyberpurple: 'cyber'});
Object.assign(SC_CAT, {foggymtn: 'nature', goldenhour: 'nature', thunder: 'nature', blizzard: 'nature', cherryrain: 'nature', seabreeze: 'nature', tropicsunset: 'nature', purplemtn: 'nature', forestfly: 'nature', autumnleaves: 'nature', monsoon: 'nature', icelandaurora: 'nature', dunes: 'nature', canyon: 'nature', stormsea: 'nature', moonrain: 'nature'});
Object.assign(SC_CAT, {pastelwaves: 'abstract', softblobs: 'abstract', goldwaves: 'abstract', crimsonmesh: 'abstract', lavender: 'abstract', mintfresh: 'abstract', inkblue: 'abstract', neonshapes: 'abstract', bubbles: 'abstract', amoled: 'abstract', peach: 'abstract', oilspill: 'abstract'});
const SC_RANK = {gargantua: 10, mgenesis: 10, mquasar: 10, lblackhole: 10, lgalaxy: 10, stargate: 10, portal: 10, pulsarwave: 10, mtesseract: 10, mtunnel: 9, mmandala: 9, mflow: 9, mjulia: 9, lnova: 9, lsun: 9, nebulaforge: 9, aurorafjord: 9, rainynightcity: 9, cybercity: 9, retrosunset: 9, zenwater: 9, sakurashrine: 9, solarflare: 9, lsaturn: 9, lnebula: 9, biosea: 9, matrixpulse: 9, lwarp: 9, laurora: 9, lfire: 9, lplasma: 9, lsynth: 9, lstorm: 8, lcrystal: 8, lzen: 8, lsnow: 8, cyberhex: 8, sakura: 8, moonlake: 8, auroramtn: 8, oceanaurora: 8, deepsea: 8, volcano: 8, lava: 8, neoncity: 8, planet: 8, cometstorm: 8, lofiforest: 8, starrynight: 8, warp: 8, retrowave: 8, comets: 7, goldcomets: 7, icecomets: 7, meteors: 7, violetaurora: 7, nebula: 7, galaxydust: 7, warpvio: 7, warpgold: 7, cosmicgold: 7, constel: 7, coral: 7, oceandawn: 7, bluehour: 7, fireflies: 7, winternight: 7, autumn: 7, desert: 7, snowfall: 7, storm: 7, rainynight: 7, cyberrain: 7, coderain: 7, coderaincy: 7, coderainred: 7, neural: 7, glassrain: 7, lgold: 7, meshaur: 7, meshsun: 7, meshsea: 7, sunsetcity: 7, skyday: 6, golddust: 6, sunrays: 6, rosedusk: 6, emerald: 6, midnight: 6, geometry: 6, matrixgrid: 6, mistforest: 6, candy: 5, pastelsky: 5, graphite: 5, minimal: 4, pinkgalaxy: 9, blueplanet: 8, redplanet: 8, eclipse: 9, twinmoons: 8, deepspace: 7, redgiant: 8, bluenebula: 7, greennebula: 7, cosmicdawn: 9, asteroids: 6, milkyway: 9, violetstars: 6, neonpinkgrid: 8, bluegrid: 7, vaporwave: 9, hackerred: 8, datastream: 7, nightdrive: 8, cyberdawn: 8, synthgreen: 6, cyberpurple: 7, foggymtn: 8, goldenhour: 9, thunder: 9, blizzard: 8, cherryrain: 8, seabreeze: 7, tropicsunset: 8, purplemtn: 7, forestfly: 8, autumnleaves: 7, monsoon: 8, icelandaurora: 7, dunes: 6, canyon: 7, stormsea: 7, moonrain: 6, pastelwaves: 7, softblobs: 6, goldwaves: 7, crimsonmesh: 6, lavender: 6, mintfresh: 6, inkblue: 7, neonshapes: 7, bubbles: 6, amoled: 5, peach: 5, oilspill: 7};   // 1.11: coolness 1-10 (the grid is sorted by it, the best first); a scene not listed = 5
Object.assign(SC_CAT, {g2aurora: 'live', g2liquid: 'live', g2synth: 'live', g2nebula: 'live', g2ocean: 'live', g2dots: 'live'});   // 2.0: the living scenes (gl2.js)
Object.assign(SC_RANK, {g2aurora: 12, g2liquid: 12, g2synth: 12, g2nebula: 12, g2ocean: 12, g2dots: 11});
Object.assign(SC_CAT, {g2bh: 'live', g2silk: 'live', g2lava: 'live', g2rain: 'live'});
Object.assign(SC_RANK, {g2bh: 13, g2rain: 12, g2silk: 11, g2lava: 11});
Object.assign(SC_CAT, {g2glass: 'live', g2dune: 'live', g2bokeh: 'live', g2waves: 'live'});   // 2.0 stage 3
Object.assign(SC_RANK, {g2glass: 12, g2dune: 12, g2bokeh: 11, g2waves: 11});
Object.assign(SC_CAT, {matgraphite: 'simple', matmidnight: 'simple', matplum: 'simple', matforest: 'simple', matwine: 'simple', matmocha: 'simple', matslate: 'simple', matnavy: 'simple', matteal: 'simple', matindigo: 'simple', matolive: 'simple', matrose: 'simple'});
Object.assign(SC_RANK, {matgraphite: 2, matmidnight: 2, matplum: 2, matforest: 2, matwine: 2, matmocha: 2, matslate: 2, matnavy: 2, matteal: 2, matindigo: 2, matolive: 2, matrose: 2});
Object.assign(SC_CAT, {gx1: 'simple', gb1: 'abstract', gm1: 'abstract', gs1: 'space', gh1: 'nature', go1: 'abstract', gx2: 'simple', gb2: 'abstract', gm2: 'abstract', gs2: 'space', gh2: 'nature', go2: 'abstract', gx3: 'simple', gb3: 'abstract', gm3: 'abstract', gs3: 'space', gh3: 'nature', go3: 'abstract', gx4: 'simple', gb4: 'abstract', gm4: 'abstract', gs4: 'space', gh4: 'nature', go4: 'abstract', gx5: 'simple', gb5: 'abstract', gm5: 'abstract', gs5: 'space', gh5: 'nature', go5: 'abstract', gx6: 'simple', gb6: 'abstract', gm6: 'abstract', gs6: 'space', gh6: 'nature', go6: 'abstract', gx7: 'simple', gb7: 'abstract', gm7: 'abstract', gs7: 'space', gh7: 'nature', go7: 'abstract', gx8: 'simple', gb8: 'abstract', gm8: 'abstract', gs8: 'space', gh8: 'nature', go8: 'abstract', gx9: 'simple', gb9: 'abstract', gm9: 'abstract', gs9: 'space', gh9: 'nature', go9: 'abstract', gx10: 'simple', gb10: 'abstract', gm10: 'abstract', gs10: 'space', gh10: 'nature', go10: 'abstract', gx11: 'simple', gb11: 'abstract', gm11: 'abstract', gs11: 'space', gh11: 'nature', go11: 'abstract', gx12: 'simple', gb12: 'abstract', gm12: 'abstract', gs12: 'space', gh12: 'nature', go12: 'abstract', gx13: 'simple', gb13: 'abstract', gm13: 'abstract', gs13: 'space', gh13: 'nature', go13: 'abstract', gx14: 'simple', gb14: 'abstract', gm14: 'abstract', gs14: 'space', gh14: 'nature', go14: 'abstract', gx15: 'simple', gb15: 'abstract', gm15: 'abstract', gs15: 'space', gh15: 'nature', go15: 'abstract', gx16: 'simple', gb16: 'abstract', gm16: 'abstract', gs16: 'space', gh16: 'nature', go16: 'abstract', gx17: 'simple', gb17: 'abstract', gm17: 'abstract', gs17: 'space'});
Object.assign(SC_RANK, {gx1: 2, gb1: 5, gm1: 6, gs1: 6, gh1: 6, go1: 5, gx2: 2, gb2: 5, gm2: 6, gs2: 6, gh2: 6, go2: 5, gx3: 2, gb3: 5, gm3: 6, gs3: 6, gh3: 6, go3: 5, gx4: 2, gb4: 5, gm4: 6, gs4: 6, gh4: 6, go4: 5, gx5: 2, gb5: 5, gm5: 6, gs5: 6, gh5: 6, go5: 5, gx6: 2, gb6: 5, gm6: 6, gs6: 6, gh6: 6, go6: 5, gx7: 2, gb7: 5, gm7: 6, gs7: 6, gh7: 6, go7: 5, gx8: 2, gb8: 5, gm8: 6, gs8: 6, gh8: 6, go8: 5, gx9: 2, gb9: 5, gm9: 6, gs9: 6, gh9: 6, go9: 5, gx10: 2, gb10: 5, gm10: 6, gs10: 6, gh10: 6, go10: 5, gx11: 2, gb11: 5, gm11: 6, gs11: 6, gh11: 6, go11: 5, gx12: 2, gb12: 5, gm12: 6, gs12: 6, gh12: 6, go12: 5, gx13: 2, gb13: 5, gm13: 6, gs13: 6, gh13: 6, go13: 5, gx14: 2, gb14: 5, gm14: 6, gs14: 6, gh14: 6, go14: 5, gx15: 2, gb15: 5, gm15: 6, gs15: 6, gh15: 6, go15: 5, gx16: 2, gb16: 5, gm16: 6, gs16: 6, gh16: 6, go16: 5, gx17: 2, gb17: 5, gm17: 6, gs17: 6});   // ARENA part 42
const SC_COST = {"comets":6.4,"cometstorm":11.6,"goldcomets":9.3,"icecomets":6.6,"meteors":8.9,"starrynight":3.0,"moonlake":3.8,"auroramtn":3.4,"violetaurora":3.2,"nebula":6.7,"galaxydust":4.9,"planet":6.3,"sunsetcity":2.4,"neoncity":4.2,"cyberrain":6.7,"rainynight":8.2,"storm":9.5,"snowfall":8.6,"winternight":8.3,"sakura":6.1,"autumn":5.4,"fireflies":4.4,"deepsea":5.0,"coral":6.3,"oceandawn":2.8,"desert":2.2,"lava":6.7,"volcano":6.0,"golddust":6.7,"pastelsky":2.5,"minimal":2.4,"candy":4.7,"geometry":2.6,"matrixgrid":1.1,"retrowave":2.5,"sunrays":4.8,"mistforest":2.8,"midnight":3.2,"rosedusk":1.9,"emerald":3.9,"graphite":0.7,"oceanaurora":4.4,"bluehour":2.9,"cosmicgold":6.6,"skyday":1.2,"meshaur":4.6,"meshsun":4.6,"meshsea":4.6,"glassrain":11.1,"lsprint":8.7,"matrixpulse":12.7,"cyberhex":12.3,"sakurashrine":14.9,"portal":17.7,"zenwater":16.8,"stargate":18.8,"nebulaforge":14.7,"pinkgalaxy":10.0,"blueplanet":7.1,"redplanet":5.3,"eclipse":4.1,"twinmoons":3.0,"deepspace":5.8,"redgiant":6.3,"bluenebula":6.9,"greennebula":5.7,"cosmicdawn":3.6,"asteroids":7.7,"milkyway":10.1,"violetstars":4.7,"neonpinkgrid":2.3,"bluegrid":2.3,"vaporwave":2.4,"nightdrive":2.8,"cyberdawn":3.2,"synthgreen":1.1,"cyberpurple":5.0,"foggymtn":2.4,"goldenhour":3.1,"thunder":9.8,"blizzard":12.5,"cherryrain":8.6,"seabreeze":2.7,"tropicsunset":3.1,"purplemtn":2.6,"forestfly":6.1,"autumnleaves":5.5,"icelandaurora":3.9,"dunes":3.2,"canyon":1.5,"stormsea":8.4,"moonrain":7.8,"pastelwaves":1.5,"softblobs":3.1,"goldwaves":4.1,"crimsonmesh":4.6,"lavender":2.4,"mintfresh":3.4,"inkblue":4.6,"neonshapes":3.8,"bubbles":5.5,"amoled":1.1,"peach":3.0,"oilspill":6.7,"matgraphite":0.2,"matmidnight":0.2,"matplum":0.2,"matforest":0.2,"matwine":0.2,"matmocha":0.2,"matslate":0.2,"matnavy":0.2,"matteal":0.2,"matindigo":0.2,"matolive":0.2,"matrose":0.2,"gx1":0.2,"gb1":2.0,"gm1":3.5,"gs1":2.3,"gh1":2.4,"go1":2.3,"gx2":0,"gb2":2.0,"gm2":3.5,"gs2":2.3,"gh2":2.4,"go2":2.3,"gx3":0.2,"gb3":2.1,"gm3":3.5,"gs3":2.3,"gh3":2.4,"go3":2.3,"gx4":0.2,"gb4":2.0,"gm4":2.1,"gs4":2.3,"gh4":2.4,"go4":2.3,"gx5":0.2,"gb5":2.0,"gm5":3.5,"gs5":2.1,"gh5":2.4,"go5":2.3,"gx6":0.2,"gb6":2.0,"gm6":3.5,"gs6":2.3,"gh6":2.1,"go6":2.3,"gx7":0.2,"gb7":2.0,"gm7":3.5,"gs7":2.3,"gh7":2.4,"go7":2.1,"gx8":0.2,"gb8":2.0,"gm8":3.5,"gs8":2.3,"gh8":2.4,"go8":2.3,"gx9":0,"gb9":2.0,"gm9":3.5,"gs9":2.3,"gh9":2.4,"go9":2.3,"gx10":0.2,"gb10":2.1,"gm10":3.5,"gs10":2.3,"gh10":2.4,"go10":2.3,"gx11":0.2,"gb11":2.0,"gm11":2.1,"gs11":2.3,"gh11":2.4,"go11":2.3,"gx12":0.2,"gb12":2.0,"gm12":3.5,"gs12":2.1,"gh12":2.4,"go12":2.3,"gx13":0.2,"gb13":2.0,"gm13":3.5,"gs13":2.3,"gh13":2.1,"go13":2.3,"gx14":0.2,"gb14":2.0,"gm14":3.5,"gs14":2.3,"gh14":2.4,"go14":2.1,"gx15":0.2,"gb15":2.0,"gm15":3.5,"gs15":2.3,"gh15":2.4,"go15":2.3,"gx16":0,"gb16":2.0,"gm16":3.5,"gs16":2.3,"gh16":2.4,"go16":2.3,"gx17":0.2,"gb17":2.1,"gm17":3.5,"gs17":2.3};   // ARENA part 42: estimated cost of every wallpaper (lower = lighter on the PC)
const CAT_LIST = [
  ['all', '🔥 ВСІ · ЗА КРУТІСТЮ|ALL · BY COOLNESS', 'Від найкрутіших до простіших|From the coolest to the simplest'],
  ['live', '✨ 2.0 ЖИВІ|✨ 2.0 LIVING', 'Рухаються за мишкою, живуть за часом доби й музикою|Follow the mouse, the time of day and the music'],
  ['epic', '🏆 ТОП|TOP', 'Найефектніші шпалери|The most spectacular wallpapers'],
  ['space', '🌌 КОСМОС|SPACE', 'Зорі, галактики, планети|Stars, galaxies, planets'],
  ['cyber', '⚡ КІБЕРПАНК|CYBERPUNK', 'Синтвейв, матриця, неон|Synthwave, matrix, neon'],
  ['nature', '🌿 ПРИРОДА|NATURE', 'Аврора, дощ, гори, море|Aurora, rain, mountains, sea'],
  ['abstract', '🎨 АБСТРАКЦІЯ|ABSTRACT', 'Мінімал, пастель, хвилі|Minimal, pastel, waves'],
  ['fav', '★ УЛЮБЛЕНІ|★ FAVOURITES', 'Позначені зірочкою|Marked with a star'],
  ['simple', '🌑 ПРОСТІ МАТОВІ|SIMPLE MATTE', 'Спокійні темні фони без анімацій|Calm dark backgrounds, no animation']
];
let scCurCat = 'all', scSort = 'best';
/* 2.0 stage 3: BEST = looks good AND runs smooth (the user: put first the ones that look good and are stable, not just the flashiest).
   Hand-picked: the living GL scenes (one shader, steady frame time) and the calm classics that look sharp at any size. */
const SC_GOOD = new Set(['g2aurora', 'g2rain', 'g2ocean', 'g2silk', 'g2nebula', 'g2liquid', 'g2synth', 'g2lava', 'g2dots', 'g2glass', 'g2dune', 'g2bokeh', 'g2waves',
  'starrynight', 'moonlake', 'auroramtn', 'neoncity', 'sakura', 'vaporwave', 'eclipse', 'goldenhour', 'retrosunset', 'aurorafjord', 'rainynightcity', 'cybercity', 'lofiforest', 'violetaurora', 'softblobs']);
const scBest = i => { const id = SC[i][0], c = (typeof SC_COST !== 'undefined' && SC_COST[id] !== undefined) ? SC_COST[id] : 6; return (SC_RANK[id] || 5) + (SC_GOOD.has(id) ? 4 : 0) - Math.max(0, c - 7) * .35; };
window.ydScOrder = () => scFree().sort((x, y) => scBest(y) - scBest(x) || x - y);   // 2.0 (panel.js): the visible scenes in the order of the picker, for next / previous
/* ARENA part 42: sort modes of the wallpaper grid (coolness / lightest on the PC / by colour / A-Z) + a favourites filter + a power badge on every card */
const SORTS = [['best', '✨ НАЙКРАЩІ|✨ BEST'], ['cool', '\u2B50 \u041a\u0420\u0423\u0422\u0406\u0421\u0422\u042c|\u2B50 COOLNESS'], ['light', '\u26A1 \u041d\u0410\u0419\u041b\u0415\u0413\u0428\u0406|\u26A1 LIGHTEST'], ['hue', '\uD83C\uDFA8 \u0417\u0410 \u041a\u041e\u041b\u042c\u041e\u0420\u041e\u041c|\uD83C\uDFA8 BY COLOUR'], ['az', '\uD83D\uDD24 \u0410\u2013\u042f|\uD83D\uDD24 A\u2013Z']];
const scCost = id => (typeof SC_COST !== 'undefined' && SC_COST[id] !== undefined) ? SC_COST[id] : 10;
const pwTier = id => { const c = scCost(id); return c <= 4 ? 0 : c <= 9 ? 1 : 2; };   // 0 = ECO, 1 = LOW, 2 = MID
const hueKey = hx => { const n = parseInt(String(hx).replace('#', ''), 16) || 0, r = (n >> 16 & 255) / 255, g = (n >> 8 & 255) / 255, b = (n & 255) / 255, mx = Math.max(r, g, b), mn = Math.min(r, g, b), d = mx - mn; if (d < .08) return 400 + mx; let h = mx === r ? ((g - b) / d) % 6 : mx === g ? (b - r) / d + 2 : (r - g) / d + 4; h *= 60; if (h < 0) h += 360; return h; };

window.ydScUi = function () {
  const g = $id('sceneGrid'); if (!g) return; const tx = T(), cur = state.scene | 0, lang = state.uiLang === 'EN' ? 1 : 0;
  const h = $id('scHead'), sb = $id('scSub'); if (h) h.textContent = tx.scHead; if (sb) sb.textContent = scFree().length + ' ' + (lang ? 'live scenes, the best looking and smoothest first' : 'живих шпалер, найгарніші й найплавніші першими');
  if (scSel === -2) scSel = cur > 0 ? cur - 1 : -1;
  if (!scPrev) {   // live preview above the grid
    scPrev = makePrev('sc-main'); scWrap = document.createElement('div'); scWrap.id = 'scPrev'; scWrap.className = 'sc-prev';
    const bar = document.createElement('div'); bar.className = 'sc-pv-bar'; const info = document.createElement('div'); info.className = 'sc-pv-info'; info.append(document.createElement('strong'), document.createElement('small'));
    const bt = document.createElement('button'); bt.type = 'button'; bt.className = 'sc-b sc-pv-apply'; bt.onclick = () => { const i = +bt.dataset.i; if (i >= 0) { scSel = i; scHover = -1; ydScSet(i); } };
    bar.append(info, bt); scWrap.append(scPrev.st, bar);
  }
  if (!scWrap.isConnected) { const z = document.createElement('div'); z.id = 'scZone'; g.parentNode.insertBefore(z, g); z.append(scWrap, g); }
  if (!g.dataset.h) {
    g.dataset.h = 1; g.addEventListener('pointerleave', () => { clearTimeout(scHT); if (scHover >= 0) { scHover = -1; scPrevUpdate(); } });
  }

  // Category Filter Bar
  let catBar = $id('scCatBar');
  if (!catBar) {
    catBar = document.createElement('div'); catBar.id = 'scCatBar'; catBar.className = 'sc-cat-bar';
    catBar.style.cssText = 'display:flex;flex-wrap:wrap;gap:6px;margin:10px 0 14px;';
    g.parentNode.insertBefore(catBar, g);
  }
  catBar.innerHTML = '';
  CAT_LIST.forEach(([cid, cname]) => {
    const btn = document.createElement('button'); btn.type = 'button';
    btn.className = 'sc-b' + (scCurCat === cid ? ' on' : '');
    btn.textContent = cname.split('|')[lang];
    btn.onclick = () => { scCurCat = cid; ydScUi(); };
    catBar.appendChild(btn);
  });

  let sortBar = $id('scSortBar');
  if (!sortBar) { sortBar = document.createElement('div'); sortBar.id = 'scSortBar'; sortBar.style.cssText = 'display:flex;flex-wrap:wrap;gap:6px;margin:0 0 14px;align-items:center'; g.parentNode.insertBefore(sortBar, g); }
  sortBar.innerHTML = ''; { const l = document.createElement('span'); l.className = 'sc-note'; l.textContent = lang ? 'SORT:' : 'СОРТУВАННЯ:'; sortBar.appendChild(l); }
  SORTS.forEach(([sid, sname]) => { const btn = document.createElement('button'); btn.type = 'button'; btn.className = 'sc-b' + (scSort === sid ? ' on' : ''); btn.textContent = sname.split('|')[lang]; btn.onclick = () => { scSort = sid; ydScUi(); }; sortBar.appendChild(btn); });

  g.innerHTML = '';
  
  // 1.11: one flat grid, the coolest first (SC_RANK); the buttons above only filter it
  const rk = i => (SC_RANK[SC[i][0]] || 5);
  const nmx = i => nm(SC[i]).toLowerCase(), cs = i => scCost(SC[i][0]);
  const CMP = {best: (x, y) => scBest(y) - scBest(x) || x - y, cool: (x, y) => rk(y) - rk(x) || cs(x) - cs(y) || x - y, light: (x, y) => cs(x) - cs(y) || rk(y) - rk(x) || x - y,
    hue: (x, y) => hueKey(SC[x][2][2]) - hueKey(SC[y][2][2]) || rk(y) - rk(x) || x - y, az: (x, y) => nmx(x).localeCompare(nmx(y), lang ? 'en' : 'uk') || x - y};
  const fvs = new Set(Array.isArray(state.scfav) ? state.scfav : []);
  SC.map((s, i) => i).filter(i => !HIDE.has(SC[i][0]) && (scCurCat === 'all' || (scCurCat === 'fav' ? fvs.has(SC[i][0]) : (SC_CAT[SC[i][0]] || 'abstract') === scCurCat)))
    .sort(CMP[scSort] || CMP.cool).forEach(i => {
      const s = SC[i];
      const b = document.createElement('button'); b.type = 'button'; b.className = 'palette-card dt-card sc-card' + (cur === i + 1 && !(typeof ydDtTheme === 'function' && ydDtTheme()) ? ' selected' : '');
      const pv = document.createElement('div'); pv.className = 'palette-preview sc-pv'; pv.style.background = s[3]; pv.style.boxShadow = 'inset 0 -3px 0 ' + s[2][2];
      const sn = document.createElement('strong'); sn.textContent = nm(s); const pw = document.createElement('em'); pw.className = 'sc-pw sc-pw' + pwTier(s[0]); pw.textContent = ['ECO', 'LOW', 'MID'][pwTier(s[0])]; b.append(pv, sn, pw); b.title = nm(s) + ' \u00b7 ' + rk(i) + '/10 \u00b7 ' + (lang ? 'power ' : 'споживання ') + scCost(s[0]);
      b.dataset.i = i;
      const fv = document.createElement('span'); fv.className = 'sc-fv' + (state.scfav && state.scfav.indexOf(s[0]) >= 0 ? ' on' : ''); fv.textContent = '\u2605'; fv.title = tx.scFavT;
      fv.onclick = e => { e.stopPropagation(); ydScFavToggle(s[0]); fv.classList.toggle('on'); }; fv.ondblclick = e => e.stopPropagation(); b.appendChild(fv);
      b.onclick = () => { scSel = i; scHover = -1; scPrevUpdate(); };
      b.ondblclick = () => ydScSet(i);
      b.onpointerenter = e => { if (e.pointerType !== 'mouse') return; clearTimeout(scHT); scHT = setTimeout(() => { scHover = i; scPrevUpdate(); }, 90); };
      g.appendChild(b);
    });

  scPrevUpdate();
  const bx = $id('sceneBtns'); if (bx) {
    bx.innerHTML = '';
    [[tx.scRnd, () => ydRandomLook()], [tx.scDay, () => { const i = dayScene(); scSel = i; scHover = -1; if ((state.scene | 0) !== i + 1) ydScSet(i); else scPrevUpdate(); }], [tx.scOff, () => ydScSet(-1)]].forEach(([l, fn]) => { const b = document.createElement('button'); b.type = 'button'; b.className = 'sc-b'; b.textContent = l; b.onclick = fn; bx.appendChild(b); });
    let rb = $id('sceneRndBox'); if (!rb) { rb = document.createElement('div'); rb.id = 'sceneRndBox'; bx.parentNode.insertBefore(rb, bx.nextSibling); }
    rb.className = 'sc-rot sc-rnd'; rb.innerHTML = ''; const rl = document.createElement('span'); rl.textContent = tx.rndT; rb.appendChild(rl);
    { const ro = rndOpts(); RND_KEYS.forEach(k => { const b = document.createElement('button'); b.type = 'button'; b.className = 'sc-b' + (ro[k] ? ' on' : ''); b.textContent = tx['rnd_' + k];
      b.onclick = () => { const cur = rndOpts(); cur[k] = cur[k] ? 0 : 1; if (!RND_KEYS.some(x => cur[x])) { if (typeof toast === 'function') toast(tx.rndLast); return; } state.rnd = cur; save(); ydScUi(); }; rb.appendChild(b); });
      const rn2 = document.createElement('p'); rn2.className = 'sc-note'; rn2.style.flexBasis = '100%'; rn2.textContent = tx.rndNote; rb.appendChild(rn2); }
    let rot = $id('sceneRot'); if (!rot) { rot = document.createElement('div'); rot.id = 'sceneRot'; bx.parentNode.insertBefore(rot, bx.nextSibling); }
    rot.className = 'sc-rot'; rot.innerHTML = ''; const lb = document.createElement('span'); lb.textContent = tx.scRot; rot.appendChild(lb);
    [0, 1, 5, 15, 30, 60].forEach(n => { const b = document.createElement('button'); b.type = 'button'; b.className = 'sc-b' + ((state.scrot | 0) === n ? ' on' : ''); b.textContent = n ? n + ' ' + tx.scMin : tx.scRotOff; b.onclick = () => { state.scrot = n; rotLast = Date.now(); save(); ydScUi(); }; rot.appendChild(b); });
    let nt = $id('sceneRotNote'); if (!nt) { nt = document.createElement('p'); nt.id = 'sceneRotNote'; nt.className = 'sc-note'; rot.parentNode.insertBefore(nt, rot.nextSibling); }
    nt.textContent = tx.scRotNote;
  }
  if (typeof ydWfxUi === 'function') ydWfxUi();
};
/* 3.96 AUTO-CHANGE: every N minutes (state.scrot) the desktop scene becomes another random one */
setInterval(() => {
  if (typeof state === 'undefined' || !$id('sceneGrid') || document.hidden) return;
  const m = state.scrot | 0; if (!m || Date.now() - rotLast < m * 60000) return; rotLast = Date.now();
  ydRandomLook(true);   // 1.2: the same full random look as the button (a special theme no longer blocks it)
}, 5000);

window.addEventListener('load', () => { try { ydScUi(); } catch (_) {} });
})();
