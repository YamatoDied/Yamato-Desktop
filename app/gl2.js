/* Yamato 2.0 - LIVING SCENES on the graphics card (WebGL).
   A scene is one fragment shader that draws the whole screen. Every scene gets the same inputs:
     R  the size of the picture in pixels          T  seconds since the scene started
     M  the mouse, smoothed (0..1, y up)           D  the real time of day (0 = midnight, .5 = noon)
     A  the music: loudness, bass, mid, high (0..1, smoothed; all 0 in silence or without the program)
     S  the spectrum: a 16 x 1 texture, low notes on the left (read with spec(x), x 0..1)
   The picture is drawn smaller than the screen and stretched (quality from the OPTIMIZATION tab, lowered by itself on a slow PC),
   it stops when the wallpaper sleeps (game, full screen, html.yd-paused) and gives the graphics card back when the scene is closed.
   scenes.js uses it through the layer ['gl', {k: 'name'}]. */
(function () {
'use strict';

const HEAD = `precision highp float;
uniform vec2 R; uniform float T; uniform vec2 M; uniform float D; uniform vec4 A; uniform sampler2D S;
float h11(float p){ return fract(sin(p*127.1)*43758.5453); }
float h21(vec2 p){ p = fract(p*vec2(123.34, 456.21)); p += dot(p, p+45.32); return fract(p.x*p.y); }
float vn(vec2 p){ vec2 i = floor(p), f = fract(p); f = f*f*(3.0-2.0*f);
  return mix(mix(h21(i), h21(i+vec2(1,0)), f.x), mix(h21(i+vec2(0,1)), h21(i+vec2(1,1)), f.x), f.y); }
float fbm(vec2 p){ float v = 0.0, a = .5; mat2 r = mat2(.8,.6,-.6,.8); for(int i=0;i<5;i++){ v += a*vn(p); p = r*p*2.03+3.1; a *= .5; } return v; }
float spec(float x){ return texture2D(S, vec2(clamp(x,0.0,1.0)*.9375+.03125, .5)).r; }
float sunH(){ return -cos(D*6.28318); }   // -1 midnight, 0 sunrise / sunset, 1 noon
`;

/* ---------------------------------------------------------------- the scenes ---------------------------------------------------------------- */
const SH = {};

/* AURORA OVER THE FJORD: curtains of light over dark mountains and a still lake. The sky follows the real time of day, the mouse moves the mountains
   (parallax), the music makes the aurora brighter and faster. */
SH.aurora = `
float nightOf(float e){ return max(.82, smoothstep(.15, -.3, e)); }   // an aurora needs the night: the real time only tints it (dawn / dusk colours near the horizon)
vec3 skyCol(float y){
  float e = sunH(), night = nightOf(e), dusk = exp(-e*e*18.0);
  vec3 top = mix(vec3(.16,.38,.78), vec3(.010,.018,.06), night), bot = mix(vec3(.55,.75,.95), vec3(.03,.06,.16), night);
  bot = mix(bot, vec3(1.0,.48,.32), dusk*.85); top = mix(top, vec3(.22,.16,.42), dusk*.6);
  return mix(bot, top, pow(clamp(y,0.0,1.0), .7));
}
float ridge(float x, float s, float h, float r){ return h + (fbm(vec2(x*s + r, r)) - .5)*.32 + (vn(vec2(x*s*4.0, r))-.5)*.05; }
vec3 aur(vec2 uv, float t, float boost){
  vec3 c = vec3(0);
  for(int i=0;i<4;i++){
    float fi = float(i), y0 = .58 + fi*.075 + (fbm(vec2(uv.x*1.3 + fi*7.0, t*.05 + fi)) - .5)*.22;
    float d = uv.y - y0, band = exp(-d*d/(.0018 + fi*.0012)) * (d > 0.0 ? 1.0 : 1.6);
    float rays = .45 + .55*fbm(vec2(uv.x*26.0 + fi*3.0, t*.25 + fi));
    float hang = smoothstep(0.0, .22, d + .12) * exp(-max(d,0.0)*9.0);
    vec3 col = mix(vec3(.15,1.0,.55), vec3(.55,.25,1.0), clamp(d*6.0 + .4 + fi*.18, 0.0, 1.0));
    c += col * (band*.9 + hang*.6) * rays * (.55 - fi*.08);
  }
  return c * (1.0 + boost*1.6);
}
void main(){
  vec2 uv = gl_FragCoord.xy / R, m = (M - .5);
  float asp = R.x / R.y, t = T, e = sunH(), night = nightOf(e);
  float horizon = .34;
  bool water = uv.y < horizon;
  vec2 q = uv; if (water) { q.y = 2.0*horizon - uv.y; q.x += (vn(vec2(uv.x*40.0, uv.y*300.0 + t*2.0)) - .5)*.006*(horizon - uv.y)*8.0; }
  vec3 c = skyCol((q.y - horizon) / (1.0 - horizon));
  vec2 st = q * vec2(asp, 1.0) * 220.0 + m*8.0; float s = h21(floor(st)); float tw = .6 + .4*sin(t*2.0 + s*40.0);
  c += vec3(.9,.95,1.0) * step(.9975, s) * tw * night * smoothstep(horizon, 1.0, q.y);
  c += aur(vec2(q.x*asp*.5 + m.x*.04, q.y + m.y*.02), t, A.y*.8 + A.x*.4) * mix(.25, 1.0, night);
  float r1 = ridge(q.x*asp + m.x*.05, 1.1, horizon + .17, 1.0), r2 = ridge(q.x*asp + m.x*.12, 1.7, horizon + .09, 7.0), r3 = ridge(q.x*asp + m.x*.22, 2.6, horizon + .035, 13.0);
  vec3 mtn = mix(vec3(.10,.14,.24), vec3(.012,.018,.035), night);
  if (q.y < r1) c = mix(c, mtn*1.15 + c*.25, .92);
  if (q.y < r2) c = mix(c, mtn*.8, .95);
  if (q.y < r3) c = mtn*.45;
  if (water) { c *= vec3(.55,.62,.75); c += vec3(.8,.9,1.0)*pow(vn(vec2(uv.x*90.0, uv.y*900.0 - t*3.0)), 18.0)*.25*(1.0 - night*.4); }
  c = pow(c, vec3(.92));
  gl_FragColor = vec4(c, 1.0);
}`;

/* LIQUID CHROME: a slow iridescent liquid. The cursor stirs it, the bass makes it breathe. */
SH.liquid = `
vec3 pal(float t){ return .5 + .5*cos(6.28318*(vec3(.95,1.0,1.05)*t + vec3(.0,.18,.36))); }
float field(vec2 p, float t){
  vec2 q = vec2(fbm(p + vec2(0, t*.07)), fbm(p + vec2(5.2, 1.3) - t*.05));
  vec2 r = vec2(fbm(p + 3.2*q + vec2(1.7, 9.2) + t*.04), fbm(p + 3.2*q + vec2(8.3, 2.8)));
  return fbm(p + 3.6*r);
}
void main(){
  vec2 uv = (gl_FragCoord.xy - .5*R) / R.y, mm = (M - .5) * vec2(R.x/R.y, 1.0);
  float t = T * (1.0 + A.y*.6);
  vec2 d = uv - mm; float k = exp(-dot(d,d)*7.0);
  float a = k * 1.6; uv = mm + mat2(cos(a), -sin(a), sin(a), cos(a)) * d;   // the cursor swirls the liquid around itself
  vec2 p = uv * (1.25 - A.y*.12);
  float f = field(p, t), e = .0035;
  float fx = field(p + vec2(e,0), t) - f, fy = field(p + vec2(0,e), t) - f;
  vec3 n = normalize(vec3(-fx/e*.06, -fy/e*.06, 1.0)), L = normalize(vec3(-.4, .6, .7));
  // three inks only: deep violet, ice blue and hot pink (the old cosine palette drifted into brown)
  vec3 base = mix(vec3(.16,.07,.40), vec3(.35,.78,1.0), smoothstep(.3, .65, f));
  base = mix(base, vec3(1.0,.38,.88), smoothstep(.45, .8, fbm(p*1.7 + f*2.0 + t*.03)) * .85);
  float dif = clamp(dot(n, L), 0.0, 1.0), sp = pow(clamp(dot(reflect(-L, n), vec3(0,0,1)), 0.0, 1.0), 40.0);
  float rim = clamp((1.0 - n.z)*6.0, 0.0, 1.0);
  vec3 c = base*(.3 + .7*dif) + vec3(1.0,.97,1.0)*sp*(.8 + A.z*.8) + mix(vec3(.4,.8,1.0), vec3(1.0,.5,.9), f)*rim*.35;
  c *= .85 + .3*smoothstep(1.2, .1, length(uv));
  gl_FragColor = vec4(pow(c, vec3(1.1)), 1.0);
}`;

/* NIGHT DRIVE: a synthwave sun over neon mountains, the grid races towards you. Faster and brighter with the bass, the mouse steers. */
SH.synth = `
void main(){
  vec2 uv = gl_FragCoord.xy / R, m = M - .5; float asp = R.x/R.y, t = T;
  float hz = .42 + m.y*.03; vec2 p = vec2((uv.x - .5)*asp + m.x*.15, uv.y - hz);
  vec3 c;
  if (p.y > 0.0) {
    c = mix(vec3(.98,.32,.55), vec3(.10,.02,.22), pow(p.y/(1.0-hz), .55));
    vec2 st = vec2(uv.x*asp, uv.y)*180.0; float s = h21(floor(st)); c += step(.996, s)*smoothstep(.15, .6, p.y)*(.6 + .4*sin(t*3.0 + s*50.0));
    vec2 sp = p - vec2(m.x*.05, .2); float r = length(sp), R0 = .2 + A.y*.012;
    if (r < R0) {
      float cut = step(.5, fract((sp.y + t*.02) * 26.0)) + step(.06, sp.y);
      vec3 sun = mix(vec3(1.0,.2,.55), vec3(1.0,.88,.3), clamp(sp.y/R0*.5 + .55, 0.0, 1.0));
      c = mix(c, sun, min(1.0, cut));
    }
    c += vec3(1.0,.35,.6)*.35*exp(-max(r - R0, 0.0)*7.0);
    float mt = .06 + (fbm(vec2(p.x*2.2 + 3.0, 1.0)) - .4)*.22 + (vn(vec2(p.x*9.0, 2.0))-.5)*.03;
    if (p.y < mt) { c = vec3(.07,.01,.14); float edge = smoothstep(.012, 0.0, abs(p.y - mt)); c += vec3(.95,.3,1.0)*edge*(1.2 + A.y); }
  } else {
    float z = .35 / (-p.y + .002), x = p.x * z;
    float spd = t*(1.2 + A.y*2.5);
    vec2 g = abs(fract(vec2(x, z + spd)) - .5) / fwidthHack(z);
    float line = 1.0 - min(min(g.x, g.y), 1.0);
    c = vec3(.04,0.0,.1) + vec3(1.0,.2,.85)*line*exp(-z*.06)*(1.0 + A.x*1.5);
    c += vec3(.9,.2,.7)*.25*exp(p.y*14.0);
  }
  c += vec3(1.0,.4,.8)*.1*exp(-abs(uv.y - hz)*40.0);
  gl_FragColor = vec4(c, 1.0);
}`;
SH.synth = SH.synth.replace('fwidthHack(z)', '(0.03*z + 0.04)');

/* DEEP NEBULA: glowing gas clouds in three depths and stars that move with the mouse; the high notes make the stars sparkle. */
SH.nebula = `
vec3 stars(vec2 uv, float sc, float th){
  vec2 g = uv*sc, i = floor(g), f = fract(g) - .5; float h = h21(i);
  if (h < th) return vec3(0);
  vec2 o = vec2(h21(i+3.1), h21(i+7.7)) - .5; float d = length(f - o*.6);
  float tw = .7 + .3*sin(T*(1.5 + h*3.0) + h*60.0) + A.w*.8*h11(h*9.0 + floor(T*6.0));
  vec3 col = mix(vec3(.7,.8,1.0), vec3(1.0,.85,.7), h11(h*13.0));
  return col * smoothstep(.06, 0.0, d) * tw * (h - th) / (1.0 - th) * 2.0;
}
void main(){
  vec2 uv = (gl_FragCoord.xy - .5*R)/R.y, m = M - .5; float t = T*.02;
  vec2 p = uv*1.3 + m*.08;
  float n1 = fbm(p*1.3 + vec2(t, -t*.6)), n2 = fbm(p*2.6 + n1*1.8 - vec2(t*.7, 0)), n3 = fbm(p*5.0 + n2*2.2);
  vec3 c = vec3(.006,.006,.02);
  c += vec3(.38,.08,.55) * pow(n1, 2.6) * 2.2;
  c += vec3(.05,.35,.75) * pow(n2, 3.0) * 2.4;
  c += vec3(1.0,.45,.35) * pow(n2*n3, 3.2) * 4.0;
  c -= vec3(.12) * smoothstep(.55, .8, n3) * smoothstep(.3, .6, n1);   // dark dust lanes
  c *= 1.0 + A.y*.5;
  c += stars(uv + m*.02, 40.0, .93)*.6 + stars(uv + m*.05, 22.0, .95) + stars(uv + m*.1, 11.0, .975)*1.4;
  float core = exp(-length(uv - vec2(.25,.05) - m*.05)*3.0); c += vec3(1.0,.8,.95)*core*.25*(1.0 + A.x);
  gl_FragColor = vec4(pow(max(c, 0.0), vec3(.9)), 1.0);
}`;

/* OCEAN: the sun moves across the sky with the real time (sunrise, noon, sunset, moonlit night); the waves glitter, the mouse turns the view. */
SH.ocean = `
void main(){
  vec2 uv = gl_FragCoord.xy/R, m = M - .5; float asp = R.x/R.y, t = T, e = sunH();
  float hz = .4 + m.y*.03, day = smoothstep(-.25, .25, e), dusk = exp(-e*e*14.0);
  float sx = .5 + (D - .5)*1.6 - m.x*.2;   // the sun (or the moon at night) walks from left to right during the day
  float sy = hz + .04 + max(e, -.2)*.45; if (e < 0.0) { sx = .5 + (fract(D + .5) - .5)*1.4 - m.x*.2; sy = hz + .1 + (-e)*.35; }
  vec2 sp = vec2((uv.x - sx)*asp, uv.y - sy);
  vec3 top = mix(vec3(.01,.02,.07), vec3(.18,.42,.85), day), low = mix(vec3(.05,.08,.2), vec3(.62,.8,.98), day);
  low = mix(low, vec3(1.0,.5,.25), dusk*.9); top = mix(top, vec3(.25,.18,.45), dusk*.5);
  vec3 sunC = e > 0.0 ? mix(vec3(1.0,.55,.2), vec3(1.0,.97,.88), smoothstep(0.0, .5, e)) : vec3(.85,.9,1.0);
  vec3 c;
  if (uv.y > hz) {
    c = mix(low, top, pow((uv.y - hz)/(1.0 - hz), .6));
    float r = length(sp); c += sunC * (smoothstep(.055, .045, r)*1.5 + exp(-r*7.0)*.45 + exp(-r*28.0)*.4);
    float cl = fbm(vec2(uv.x*asp*2.0 + t*.01, uv.y*6.0)); c = mix(c, mix(c*1.15, sunC, .25*day + .3*dusk), smoothstep(.55, .8, cl)*.6*smoothstep(hz, hz + .3, uv.y));
    vec2 st = vec2(uv.x*asp, uv.y)*200.0; c += step(.997, h21(floor(st)))*(1.0 - day)*smoothstep(hz + .1, hz + .4, uv.y);
  } else {
    float z = .2/(hz - uv.y + .003), x = (uv.x - .5)*asp*z;
    float w = 0.0; w += sin(x*1.2 + z*1.6 - t*1.1)*.5; w += sin(x*2.7 - z*2.1 + t*.9)*.3; w += vn(vec2(x*4.0, z*3.0 - t*.6))*.6;
    // deep water, lighter towards the horizon; a narrow glitter path under the sun (small sparkles, not white blobs)
    vec3 deep = mix(vec3(.01,.03,.08), vec3(.03,.18,.34), day), far = mix(low*.45, low*.75, day);
    vec3 water = mix(deep, deep*1.6 + vec3(0,.03,.05), smoothstep(-.6, 1.0, w*.5));
    c = mix(water, far, exp(-(hz - uv.y)*18.0));
    float path = exp(-pow((uv.x - sx)*asp*2.2, 2.0)*(1.0 + z*.08));
    float glit = pow(vn(vec2(x*26.0, z*22.0 - t*1.8)), 14.0) * (2.5 + A.z*5.0);
    c += sunC * path * (glit + .06) * (day*.8 + dusk*1.2 + (1.0 - day)*.3);
  }
  gl_FragColor = vec4(c, 1.0);
}`;

/* DOT PULSE: a black screen of round dots in the Nothing spirit. The dots light up with the spectrum (low notes in the middle), one red dot keeps the beat,
   the dots near the cursor wake up. In silence a slow wave walks over them. */
SH.dots = `
void main(){
  float cell = max(14.0, R.y/48.0); vec2 g = gl_FragCoord.xy/cell, id = floor(g), f = fract(g) - .5;
  vec2 cells = floor(R/cell); vec2 c01 = (id + .5)/cells;
  float xm = abs(c01.x - .5)*2.0;                 // 0 in the middle, 1 at the edges
  float v = spec(xm), quiet = 1.0 - smoothstep(.02, .08, A.x);
  float wave = .5 + .5*sin(c01.x*9.0 - T*1.2 + sin(c01.y*5.0 + T*.5)*1.5);
  float hgt = mix(v*.9 + A.y*.1, wave*.22 + .05, quiet);
  float yy = abs(c01.y - .5)*2.0;
  float on = smoothstep(hgt + .02, hgt - .02, yy);
  vec2 md = (M - c01)*vec2(R.x/R.y, 1.0); float near = exp(-dot(md, md)*60.0);
  float lit = max(on, near*.85);
  float r = mix(.16, .36, lit);
  float dotA = smoothstep(r + .04, r - .04, length(f));
  vec3 col = mix(vec3(.11), vec3(.96), lit);
  bool red = id.x == floor(cells.x*.5) && id.y == floor(cells.y*.5);
  if (red) { col = vec3(1.0,.17,.17); dotA = smoothstep(.36 + A.y*.1 + .04, .36 + A.y*.1 - .04, length(f)); }
  gl_FragColor = vec4(col*dotA, 1.0);
}`;

const VERT = 'attribute vec2 p; void main(){ gl_Position = vec4(p, 0.0, 1.0); }';

/* ---------------------------------------------------------------- the music (only while a scene needs it) ---------------------------------------------------------------- */
const AU = {users: 0, lv: 0, b: 0, m: 0, h: 0, s: new Float32Array(16), t: new Float32Array(16), busy: false, errs: 0, timer: 0};
function auPoll() {
  AU.timer = 0;
  if (!AU.users) return;
  const host = typeof HOST !== 'undefined' && HOST;
  if (host && !AU.busy && !document.hidden && !document.documentElement.classList.contains('yd-paused')) {
    AU.busy = true;
    fetch('/__audio', {headers: {'X-YD': '1'}, cache: 'no-store'}).then(r => r.ok ? r.json() : null).then(j => {
      if (!j || !Array.isArray(j.s)) { AU.errs++; return; }
      AU.errs = 0; for (let i = 0; i < 16; i++) AU.t[i] = Math.max(0, Math.min(1, (j.s[i] || 0) / 100));
      AU.tl = (j.lv || 0) / 100; AU.tb = (j.b || 0) / 100; AU.tm = (j.m || 0) / 100; AU.th = (j.h || 0) / 100;
    }).catch(() => { AU.errs++; }).then(() => { AU.busy = false; });
  }
  AU.timer = setTimeout(auPoll, !host ? 4000 : AU.errs > 5 ? 3000 : 70);
}
function auStep(dt) {   // fast up, slow down: punchy but not nervous
  const k = (cur, tgt) => cur + (tgt - cur) * Math.min(1, dt * (tgt > cur ? 18 : 5));
  AU.lv = k(AU.lv, AU.tl || 0); AU.b = k(AU.b, AU.tb || 0); AU.m = k(AU.m, AU.tm || 0); AU.h = k(AU.h, AU.th || 0);
  for (let i = 0; i < 16; i++) AU.s[i] = k(AU.s[i], AU.t[i]);
}

/* ---------------------------------------------------------------- the mouse ---------------------------------------------------------------- */
const MS = {x: .5, y: .5, tx: .5, ty: .5, at: 0};
addEventListener('mousemove', e => { MS.tx = e.clientX / Math.max(1, innerWidth); MS.ty = 1 - e.clientY / Math.max(1, innerHeight); MS.at = performance.now(); }, {passive: true});

/* ---------------------------------------------------------------- the runner ---------------------------------------------------------------- */
function compile(gl, type, src) { const s = gl.createShader(type); gl.shaderSource(s, src); gl.compileShader(s); if (!gl.getShaderParameter(s, gl.COMPILE_STATUS)) { const e = gl.getShaderInfoLog(s); gl.deleteShader(s); throw new Error(e); } return s; }
function ydGL(box, key, o) {
  o = o || {};
  const src = SH[key]; if (!src) return false;
  const cn = document.createElement('canvas'); cn.className = 'sc-webgl'; cn.style.cssText = 'position:absolute;inset:0;width:100%;height:100%;display:block';   // not "sc-gl": that is the round, breathing glow layer of scenes.js
  box.appendChild(cn);
  const gl = cn.getContext('webgl', {antialias: false, depth: false, stencil: false, alpha: false, premultipliedAlpha: false, preserveDrawingBuffer: false, powerPreference: 'low-power'});
  if (!gl) { cn.remove(); return false; }
  let prog;
  try {
    prog = gl.createProgram();
    gl.attachShader(prog, compile(gl, gl.VERTEX_SHADER, VERT)); gl.attachShader(prog, compile(gl, gl.FRAGMENT_SHADER, HEAD + src));
    gl.linkProgram(prog); if (!gl.getProgramParameter(prog, gl.LINK_STATUS)) throw new Error(gl.getProgramInfoLog(prog));
  } catch (e) { if (window.ydLog) ydLog('gl scene ' + key + ': ' + e.message); cn.remove(); return false; }
  gl.useProgram(prog);
  const buf = gl.createBuffer(); gl.bindBuffer(gl.ARRAY_BUFFER, buf); gl.bufferData(gl.ARRAY_BUFFER, new Float32Array([-1, -1, 3, -1, -1, 3]), gl.STATIC_DRAW);
  const ap = gl.getAttribLocation(prog, 'p'); gl.enableVertexAttribArray(ap); gl.vertexAttribPointer(ap, 2, gl.FLOAT, false, 0, 0);
  const U = {}; ['R', 'T', 'M', 'D', 'A', 'S'].forEach(n => U[n] = gl.getUniformLocation(prog, n));
  const tex = gl.createTexture(); gl.bindTexture(gl.TEXTURE_2D, tex);
  gl.texParameteri(gl.TEXTURE_2D, gl.TEXTURE_MIN_FILTER, gl.LINEAR); gl.texParameteri(gl.TEXTURE_2D, gl.TEXTURE_MAG_FILTER, gl.LINEAR);
  gl.texParameteri(gl.TEXTURE_2D, gl.TEXTURE_WRAP_S, gl.CLAMP_TO_EDGE); gl.texParameteri(gl.TEXTURE_2D, gl.TEXTURE_WRAP_T, gl.CLAMP_TO_EDGE);
  const specBytes = new Uint8Array(16);
  gl.texImage2D(gl.TEXTURE_2D, 0, gl.LUMINANCE, 16, 1, 0, gl.LUMINANCE, gl.UNSIGNED_BYTE, specBytes);
  gl.uniform1i(U.S, 0);

  const audio = o.audio !== false; if (audio) { AU.users++; if (!AU.timer) auPoll(); }
  let q = Math.min(1, (o.q || .6) * (window.ydPf && ydPf.sceneQ ? ydPf.sceneQ(1) : 1)), W = 0, H = 0, last = 0, t0 = performance.now(), ema = 0, dead = false;
  const fit = () => {
    const w = box.clientWidth || innerWidth || 1280, h = box.clientHeight || innerHeight || 720, cap = Math.min(1, 1920 / w);
    const nw = Math.max(64, Math.round(w * q * cap)), nh = Math.max(36, Math.round(h * q * cap));
    if (nw !== W || nh !== H) { W = cn.width = nw; H = cn.height = nh; gl.viewport(0, 0, W, H); }
  };
  const stop = () => {
    if (dead) return; dead = true; if (audio) AU.users = Math.max(0, AU.users - 1);
    try { const lc = gl.getExtension('WEBGL_lose_context'); if (lc) lc.loseContext(); } catch (_) {}
  };
  cn.addEventListener('webglcontextlost', e => { e.preventDefault(); stop(); });
  const frame = now => {
    if (dead) return;
    if (!cn.isConnected) { stop(); return; }
    requestAnimationFrame(frame);
    if (document.hidden || document.documentElement.classList.contains('yd-paused') || box.classList.contains('still') || (window.ydPf && ydPf.still && ydPf.still())) { last = 0; return; }
    const fps = window.ydPf && ydPf.sceneFps ? ydPf.sceneFps(o.fps || 60) : (o.fps || 60);
    if (last && now - last < 1000 / fps - 2) return;
    const dt = last ? Math.min(.1, (now - last) / 1000) : 1 / 60; last = now;
    // the mouse: follows softly; after 6 s without a move it drifts by itself so the picture never freezes
    if (now - MS.at > 6000) { const k = now / 1000; MS.tx = .5 + Math.sin(k * .13) * .18; MS.ty = .5 + Math.sin(k * .09 + 1) * .1; }
    MS.x += (MS.tx - MS.x) * Math.min(1, dt * 2.5); MS.y += (MS.ty - MS.y) * Math.min(1, dt * 2.5);
    if (audio) { auStep(dt); for (let i = 0; i < 16; i++) specBytes[i] = Math.round(AU.s[i] * 255); gl.bindTexture(gl.TEXTURE_2D, tex); gl.texSubImage2D(gl.TEXTURE_2D, 0, 0, 0, 16, 1, gl.LUMINANCE, gl.UNSIGNED_BYTE, specBytes); }
    fit();
    const d = new Date(), day = (o.hour !== undefined ? o.hour : d.getHours() + d.getMinutes() / 60 + d.getSeconds() / 3600) / 24;
    gl.uniform2f(U.R, W, H); gl.uniform1f(U.T, (now - t0) / 1000); gl.uniform2f(U.M, MS.x, MS.y); gl.uniform1f(U.D, day);
    gl.uniform4f(U.A, AU.lv, AU.b, AU.m, AU.h);
    const a = performance.now(); gl.drawArrays(gl.TRIANGLES, 0, 3);
    // a slow PC: the picture gets a little smaller by itself (measured with a finish, ~every 2 s)
    if ((frame.n = (frame.n || 0) + 1) % 120 === 0) { gl.finish(); const ms = performance.now() - a; ema = ema ? ema * .7 + ms * .3 : ms; if (ema > 9 && q > .35) { q = Math.max(.35, q - .08); ema = 0; } }
  };
  requestAnimationFrame(frame);
  return true;
}
window.ydGL = ydGL;
window.ydGLKeys = Object.keys(SH);
})();
