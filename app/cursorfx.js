'use strict';
/* YD 4.1 - cursorfx.js (loaded after widgets2.js): effect that follows the mouse + effect on click. Settings: WIDGETS tab -> CURSOR EFFECTS (state.cx).
   One transparent canvas over the desktop; the loop runs only while something is visible, so an idle desktop costs nothing. */
(function () {
  if (typeof state === 'undefined' || typeof SECONDARY === 'undefined' || SECONDARY) return;
  const cv = document.createElement('canvas'); cv.id = 'cfxCanvas'; document.body.append(cv);
  const g = cv.getContext('2d'); let W = 0, H = 0;
  let dpr = 1;   // 1.2 part 8.1: the canvas follows the screen scale (max 1.5) so round shapes are not blocky on 125-150% Windows scaling
  const fit = () => { dpr = Math.min(window.devicePixelRatio || 1, 1.5); W = innerWidth; H = innerHeight; cv.width = Math.round(W * dpr); cv.height = Math.round(H * dpr); g.setTransform(dpr, 0, 0, dpr, 0, 0); };
  fit(); addEventListener('resize', fit);
  const P = [], R = []; let trail = [], mx = -1, my = -1, px = -1, py = -1, fx = 0, fy = 0, last = 0, raf = 0, lastSpawn = 0, idleUntil = 0, hv = 0, lx = 0, ly = 0, m0x = 0, m0y = 0, lastMove = 0, dk = 0, acc = ['115,168,212', 0];
  const rnd = (a, b) => a + Math.random() * (b - a), X = () => state.cx;
  const hex2 = h => { const n = parseInt(h.slice(1), 16); return (n >> 16) + ',' + ((n >> 8) & 255) + ',' + (n & 255); };
  function hsl(h) { const f = n => { const k = (n + h / 30) % 12; return Math.round(255 * (.5 - .5 * Math.max(-1, Math.min(k - 3, 9 - k, 1)))); }; return f(0) + ',' + f(8) + ',' + f(4); }
  function color() {
    const c = X(); if (c.col === 2) return hsl((performance.now() / 6 + Math.random() * 40) % 360); if (c.col === 3) return hex2(c.hex);
    const now = performance.now(); if (now - acc[1] > 1500) {
      acc[1] = now; const cs = getComputedStyle(document.documentElement);
      if (c.col === 1) acc[2] = cs.getPropertyValue('--t').trim(); else { g.fillStyle = '#73a8d4'; g.fillStyle = cs.getPropertyValue('--accent').trim() || '#73a8d4'; const f = g.fillStyle; acc[2] = f[0] === '#' ? hex2(f) : (f.match(/\d+/g) || [115, 168, 212]).slice(0, 3).join(','); }
    }
    return acc[2] || acc[0];
  }
  cv.style.display = 'none';
  const kick = () => { if (!raf && !document.hidden) { cv.style.display = ''; last = performance.now(); raf = requestAnimationFrame(loop); } };
  function add(p) { if (P.length >= 1200) P.shift(); P.push(p); }
  function star(x, y, r, rot) { g.beginPath(); for (let i = 0; i < 8; i++) { const a = rot + i * Math.PI / 4, rr = i % 2 ? r * .32 : r; g.lineTo(x + Math.cos(a) * rr, y + Math.sin(a) * rr); } g.closePath(); }

  /* 1.2: continuous smooth curve with dense sampling */
  function curve(x, y, step) {
    const out = []; if (!hv) { hv = 1; lx = x; ly = y; m0x = x; m0y = y; return out; }
    const m1x = (lx + x) / 2, m1y = (ly + y) / 2, len = Math.hypot(lx - m0x, ly - m0y) + Math.hypot(m1x - lx, m1y - ly), n = Math.min(100, Math.max(1, Math.ceil(len / step)));
    for (let i = 1; i <= n; i++) { const t = i / n, u = 1 - t, a = u * u, b = 2 * u * t, c = t * t; out.push(a * m0x + b * lx + c * m1x, a * m0y + b * ly + c * m1y); }
    m0x = m1x; m0y = m1y; lx = x; ly = y; return out;
  }

  /* ---------- spawning ---------- */
  function onMove(e) {
    const c = X(); mx = e.clientX; my = e.clientY; if (!c.cur) { px = mx; py = my; return; }
    if (mx < 0 || my < 0) { hv = 0; px = -1; py = -1; return; }
    const now = performance.now(), sz = c.sz / 100, am = c.am / 100;
    if (px < 0) { px = mx; py = my; fx = mx; fy = my; hv = 0; }
    if (now - lastMove > 600 || Math.hypot(mx - px, my - py) > 600) hv = 0; lastMove = now;
    if (c.cur === 1 || c.cur === 3) {   // trail / comet: all points the mouse really passed (coalesced events) joined by a smooth curve
      const ev = e.getCoalescedEvents ? e.getCoalescedEvents() : null, list = ev && ev.length ? ev : [e], col = color();
      for (let k = 0; k < list.length; k++) {
        const pts = curve(list[k].clientX, list[k].clientY, c.cur === 1 ? Math.max(3, 4 * sz) : 5);
        for (let i = 0; i < pts.length; i += 2) {
          if (c.cur === 1) add({t: 'd', x: pts[i], y: pts[i + 1], s: 7 * sz, v: 0, w: 0, age: 0, life: 420 * am, c: col, al: .8});
          else { trail.push({x: pts[i], y: pts[i + 1], t: now, c: col}); if (++dk % 2 === 0) add({t: 'd', x: pts[i] + rnd(-1.5, 1.5), y: pts[i + 1] + rnd(-1.5, 1.5), s: rnd(3, 6) * sz, v: 0, w: 0, age: 0, life: 650 * am, c: col, al: .55}); }
        }
      }
      if (trail.length > 500) trail.splice(0, trail.length - 500);
    }
    else if (c.cur === 2 && now - lastSpawn > 28) { lastSpawn = now; for (let i = 0; i < 2; i++) add({t: 's', x: mx + rnd(-6, 6), y: my + rnd(-6, 6), s: rnd(4, 9) * sz, v: rnd(-.35, .35), w: rnd(.15, .7), r: rnd(0, 6), vr: rnd(-.12, .12), age: 0, life: rnd(500, 900) * am, c: color(), al: 1}); }
    else if (c.cur === 5 && now - lastSpawn > 45) { lastSpawn = now; add({t: 'b', x: mx + rnd(-8, 8), y: my + rnd(-4, 8), s: rnd(3, 10) * sz, v: rnd(-.25, .25), w: -rnd(.3, .9), age: 0, life: 900 * am, c: color(), al: .85}); }
    px = mx; py = my; idleUntil = now + 1500; kick();
  }
  function onClick(e) {
    const c = X(); if (!c.clk) return; const sz = c.sz / 100, am = c.am / 100, x = e.clientX, y = e.clientY, k = c.clk;
    if (k === 1 || k === 4) { R.push({x, y, r0: 4 * sz, r1: 62 * sz, w: 3 * sz, age: 0, life: 560 * am, c: color()}); if (k === 4) { R.push({x, y, r0: 2 * sz, r1: 100 * sz, w: 2 * sz, age: -110, life: 700 * am, c: color()}); R.push({x, y, r0: 0, r1: 26 * sz, w: 0, age: 0, life: 260 * am, c: color(), fill: 1}); } }
    if (k === 2) R.push({x, y, r0: 0, r1: 34 * sz, w: 0, age: 0, life: 300 * am, c: color(), fill: 1});   // soft flash under the burst
    if (k === 2 || k === 3 || k === 5) { const n = k === 5 ? 28 : k === 3 ? 8 : 16;
      for (let i = 0; i < n; i++) { const a = k === 3 ? i / n * 6.283 : rnd(0, 6.283), sp = rnd(1.4, k === 5 ? 5 : 3.6) * sz;
        add(k === 2 ? {t: 'd', x, y, s: rnd(3, 6) * sz, v: Math.cos(a) * sp, w: Math.sin(a) * sp, f: .94, age: 0, life: rnd(400, 700) * am, c: color(), al: .9}
          : k === 3 ? {t: 's', x, y, s: rnd(6, 11) * sz, v: Math.cos(a) * sp, w: Math.sin(a) * sp, f: .95, r: 0, vr: rnd(-.15, .15), age: 0, life: rnd(550, 850) * am, c: color(), al: 1}
          : {t: 'c', x, y, s: rnd(3, 6) * sz, v: Math.cos(a) * sp, w: Math.sin(a) * sp - 2, f: .97, g: .09, r: rnd(0, 6), vr: rnd(-.3, .3), age: 0, life: rnd(800, 1300) * am, c: color(), al: 1}); } }
    kick();
  }

  /* ---------- drawing ---------- */
  function loop(now) {
    raf = 0; const dt = Math.min(50, now - last), k = dt / 16; last = now; const c = X(), sz = c.sz / 100;
    g.clearRect(0, 0, W, H); g.globalCompositeOperation = 'lighter'; let busy = false;
    if (c.cur === 3) { const life = 520 * c.am / 100; while (trail.length && now - trail[0].t > life) trail.shift(); if (trail.length > 1) { busy = true; g.lineCap = 'round'; g.lineJoin = 'round';
      for (let pass = 0; pass < 2; pass++) for (let i = 1; i < trail.length; i++) {   // pass 0: wide soft glow, pass 1: bright thin core; the ribbon is smooth (midpoint curves) and tapers to nothing
        const a = 1 - (now - trail[i].t) / life; if (a <= 0) continue;
        const p0 = trail[i - 1], p1 = trail[i], p2 = trail[Math.min(trail.length - 1, i + 1)], ax = (p0.x + p1.x) / 2, ay = (p0.y + p1.y) / 2, bx = (p1.x + p2.x) / 2, by = (p1.y + p2.y) / 2, e = a * a * (3 - 2 * a);
        g.strokeStyle = 'rgba(' + p1.c + ',' + (pass ? e * .95 : e * .15).toFixed(3) + ')'; g.lineWidth = Math.max(.4, (pass ? 3.2 : 13) * sz * e);
        g.beginPath(); g.moveTo(ax, ay); g.quadraticCurveTo(p1.x, p1.y, bx, by); g.stroke(); }
      const h = trail[trail.length - 1], ha = Math.max(0, 1 - (now - h.t) / life), r = 15 * sz; if (ha > 0) { const gr = g.createRadialGradient(h.x, h.y, 0, h.x, h.y, r); gr.addColorStop(0, 'rgba(255,255,255,' + (ha * .9).toFixed(3) + ')'); gr.addColorStop(.25, 'rgba(' + h.c + ',' + (ha * .6).toFixed(3) + ')'); gr.addColorStop(1, 'rgba(' + h.c + ',0)'); g.fillStyle = gr; g.fillRect(h.x - r, h.y - r, r * 2, r * 2); } } }
    if ((c.cur === 4 || c.cur === 6) && mx >= 0) { fx += (mx - fx) * Math.min(1, .2 * k); fy += (my - fy) * Math.min(1, .2 * k); const col = color();
      if (c.cur === 4) { g.strokeStyle = 'rgba(' + col + ',.75)'; g.lineWidth = 2 * sz; g.beginPath(); g.arc(fx, fy, 18 * sz, 0, 6.283); g.stroke(); g.fillStyle = 'rgba(' + col + ',.9)'; g.beginPath(); g.arc(mx, my, 3 * sz, 0, 6.283); g.fill(); }
      else { const gr = g.createRadialGradient(fx, fy, 0, fx, fy, 70 * sz); gr.addColorStop(0, 'rgba(' + col + ',.42)'); gr.addColorStop(1, 'rgba(' + col + ',0)'); g.fillStyle = gr; g.fillRect(fx - 70 * sz, fy - 70 * sz, 140 * sz, 140 * sz); }
      if (now < idleUntil || Math.hypot(mx - fx, my - fy) > .5) busy = true; }
    for (let i = P.length - 1; i >= 0; i--) {
      const p = P[i]; p.age += dt; if (p.age >= p.life) { P.splice(i, 1); continue; }
      const a = 1 - p.age / p.life; if (p.f) { p.v *= Math.pow(p.f, k); p.w *= Math.pow(p.f, k); } if (p.g) p.w += p.g * k; p.x += p.v * k; p.y += p.w * k; if (p.vr) p.r += p.vr * k;
      const col = 'rgba(' + p.c + ',', al = a * p.al;
      if (p.t === 'd') { g.fillStyle = col + (al * .22).toFixed(3) + ')'; g.beginPath(); g.arc(p.x, p.y, p.s * a * 1.9, 0, 6.283); g.fill(); g.fillStyle = col + al.toFixed(3) + ')'; g.beginPath(); g.arc(p.x, p.y, Math.max(.4, p.s * a * .6), 0, 6.283); g.fill(); }
      else if (p.t === 's') { g.fillStyle = col + al.toFixed(3) + ')'; star(p.x, p.y, p.s * (.5 + a * .5), p.r); g.fill(); }
      else if (p.t === 'b') { g.strokeStyle = col + al.toFixed(3) + ')'; g.lineWidth = 1.4; g.beginPath(); g.arc(p.x, p.y, p.s, 0, 6.283); g.stroke(); }
      else if (p.t === 'c') { g.save(); g.translate(p.x, p.y); g.rotate(p.r); g.fillStyle = col + al.toFixed(3) + ')'; g.fillRect(-p.s, -p.s * .5, p.s * 2, p.s); g.restore(); }
    }
    for (let i = R.length - 1; i >= 0; i--) {
      const q = R[i]; q.age += dt; if (q.age >= q.life) { R.splice(i, 1); continue; } if (q.age < 0) continue;
      const t = q.age / q.life, e = 1 - Math.pow(1 - t, 3), r = q.r0 + (q.r1 - q.r0) * e, a = 1 - t;
      if (q.fill) { g.fillStyle = 'rgba(' + q.c + ',' + (a * .5).toFixed(3) + ')'; g.beginPath(); g.arc(q.x, q.y, r, 0, 6.283); g.fill(); }
      else { g.strokeStyle = 'rgba(' + q.c + ',' + (a * .9).toFixed(3) + ')'; g.lineWidth = Math.max(.4, q.w * a); g.beginPath(); g.arc(q.x, q.y, r, 0, 6.283); g.stroke(); }
    }
    g.globalCompositeOperation = 'source-over';
    if (P.length || R.length || busy) { raf = requestAnimationFrame(loop); } else { g.clearRect(0, 0, W, H); cv.style.display = 'none'; }
  }
  document.addEventListener('pointermove', onMove, {capture: true, passive: true});
  document.addEventListener('pointerdown', onClick, {capture: true, passive: true});
  document.addEventListener('visibilitychange', () => { if (document.hidden) { P.length = R.length = 0; trail = []; hv = 0; } });
  window.cfxApply = () => { P.length = R.length = 0; trail = []; px = -1; hv = 0; if (!X().cur) { g.clearRect(0, 0, W, H); } };
})();
