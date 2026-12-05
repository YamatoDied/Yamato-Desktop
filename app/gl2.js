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
uniform vec2 R; uniform float T; uniform vec2 M; uniform float D; uniform vec4 A; uniform sampler2D S; uniform sampler2D N;
float h11(float p){ return fract(sin(p*127.1)*43758.5453); }
float h21(vec2 p){ p = fract(p*vec2(123.34, 456.21)); p += dot(p, p+45.32); return fract(p.x*p.y); }
float vn(vec2 p){ vec2 i = floor(p), f = fract(p); f = f*f*(3.0-2.0*f);   // the four corners come from ONE read of a ready texture (four hashes per call were most of the cost of a scene)
  vec4 c = texture2D(N, (i + .5)/256.0); return mix(mix(c.x, c.y, f.x), mix(c.z, c.w, f.x), f.y); }
float fbm(vec2 p){ float v = 0.0, a = .5; mat2 r = mat2(.8,.6,-.6,.8); for(int i=0;i<5;i++){ v += a*vn(p); p = r*p*2.03+3.1; a *= .5; } return v; }
float fbm3(vec2 p){ float v = 0.0, a = .5; mat2 r = mat2(.8,.6,-.6,.8); for(int i=0;i<3;i++){ v += a*vn(p); p = r*p*2.03+3.1; a *= .5; } return v*1.107; }   // for slow, soft shapes: the fine octaves are not seen there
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
float ridge(float x, float s, float h, float r){ return h + (fbm3(vec2(x*s + r, r)) - .5)*.32 + (vn(vec2(x*s*4.0, r))-.5)*.05; }
vec3 aur(vec2 uv, float t, float boost){
  vec3 c = vec3(0);
  for(int i=0;i<4;i++){
    float fi = float(i); if (uv.y < .35 + fi*.075) continue;   // below the lowest place of this curtain: no noise is read at all
    float y0 = .58 + fi*.075 + (fbm3(vec2(uv.x*1.3 + fi*7.0, t*.05 + fi)) - .5)*.22;
    float d = uv.y - y0; if (d < -.12 || d > .42) continue;   // nothing of this curtain here
    float band = exp(-d*d/(.0018 + fi*.0012)) * (d > 0.0 ? 1.0 : 1.6);
    float rays = .45 + .55*fbm3(vec2(uv.x*26.0 + fi*3.0, t*.25 + fi));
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
  if (q.y < horizon + .36) {
  float r1 = ridge(q.x*asp + m.x*.05, 1.1, horizon + .17, 1.0), r2 = ridge(q.x*asp + m.x*.12, 1.7, horizon + .09, 7.0), r3 = ridge(q.x*asp + m.x*.22, 2.6, horizon + .035, 13.0);
  vec3 mtn = mix(vec3(.10,.14,.24), vec3(.012,.018,.035), night);
  if (q.y < r1) c = mix(c, mtn*1.15 + c*.25, .92);
  if (q.y < r2) c = mix(c, mtn*.8, .95);
  if (q.y < r3) c = mtn*.45;
  }
  if (water) { c *= vec3(.55,.62,.75); c += vec3(.8,.9,1.0)*pow(vn(vec2(uv.x*90.0, uv.y*900.0 - t*3.0)), 18.0)*.25*(1.0 - night*.4); }
  c = pow(c, vec3(.92));
  gl_FragColor = vec4(c, 1.0);
}`;

/* LIQUID CHROME: a slow iridescent liquid. The cursor stirs it, the bass makes it breathe. */
SH.liquid = `
vec3 pal(float t){ return .5 + .5*cos(6.28318*(vec3(.95,1.0,1.05)*t + vec3(.0,.18,.36))); }
float field(vec2 p, vec2 q, float t){   // q (the slow outer warp) is the same for the three close points of the normal: half of the noise reads are gone
  vec2 r = vec2(fbm3(p + 3.2*q + vec2(1.7, 9.2) + t*.04), fbm3(p + 3.2*q + vec2(8.3, 2.8)));
  return fbm3(p + 3.6*r);
}
void main(){
  vec2 uv = (gl_FragCoord.xy - .5*R) / R.y, mm = (M - .5) * vec2(R.x/R.y, 1.0);
  float t = T * (1.0 + A.y*.6);
  vec2 d = uv - mm; float k = exp(-dot(d,d)*7.0);
  float a = k * 1.6; uv = mm + mat2(cos(a), -sin(a), sin(a), cos(a)) * d;   // the cursor swirls the liquid around itself
  vec2 p = uv * (1.25 - A.y*.12);
  vec2 q = vec2(fbm3(p + vec2(0, t*.07)), fbm3(p + vec2(5.2, 1.3) - t*.05));
  float f = field(p, q, t), e = .0035;
  float fx = field(p + vec2(e,0), q, t) - f, fy = field(p + vec2(0,e), q, t) - f;
  vec3 n = normalize(vec3(-fx/e*.06, -fy/e*.06, 1.0)), L = normalize(vec3(-.4, .6, .7));
  // three inks only: deep violet, ice blue and hot pink (the old cosine palette drifted into brown)
  vec3 base = mix(vec3(.16,.07,.40), vec3(.35,.78,1.0), smoothstep(.3, .65, f));
  base = mix(base, vec3(1.0,.38,.88), smoothstep(.45, .8, fbm3(p*1.7 + f*2.0 + t*.03)) * .85);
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

/* BLACK HOLE: a spinning accretion disk seen almost edge-on, the far half of the disk bent up and over the hole by gravity, a thin photon ring,
   stars behind it pulled around the edge (gravitational lensing). The near side of the disk is brighter (it comes towards you). Bass heats the disk. */
SH.blackhole = `
vec3 sky(vec2 p){
  vec3 c = vec3(.004,.004,.012) + vec3(.06,.03,.1)*pow(fbm(p*1.4 + 3.0), 3.0)*1.6;
  vec2 g = p*90.0; float h = h21(floor(g)); vec2 f = fract(g) - .5;
  c += vec3(.9,.92,1.0)*step(.985, h)*smoothstep(.12, 0.0, length(f))*(.6 + .4*sin(T*2.0 + h*90.0));
  return c;
}
float disk(float r, float a, float rin, float rout, float t){
  if (r < rin || r > rout) return 0.0;
  float x = (r - rin)/(rout - rin);
  float bands = .55 + .45*fbm(vec2(r*9.0, a*2.0 - t*1.5/r));
  return pow(1.0 - x, 1.6) * smoothstep(0.0, .06, x) * bands;
}
void main(){
  vec2 m = (M - .5)*.12;
  vec2 p = (gl_FragCoord.xy - .5*R)/R.y - m*.4;
  float r = length(p), rh = .13, heat = 1.0 + A.y*.9;
  // lensing: the background is seen through a bent ray
  vec2 lp = p - normalize(p) * (rh*rh*1.6)/max(r, .001);
  vec3 c = sky(lp + m);
  // the far half of the disk, bent over the top and under the bottom of the hole
  float ring = disk(r, atan(p.y, p.x), rh*1.45, rh*3.4, T);
  float top = smoothstep(-.02, .1, p.y/r + .25);
  c += vec3(1.0,.62,.28)*ring*1.3*heat*(.35 + .65*top);
  // photon ring
  c += vec3(1.0,.85,.6)*exp(-abs(r - rh*1.12)*95.0)*1.2;
  // the hole
  c *= smoothstep(rh*.98, rh*1.06, r);
  // the near disk (tilted ellipse): drawn over the hole on the lower half
  float tilt = .17 + m.y*.4;
  vec2 d = vec2(p.x, p.y/tilt); float dr = length(d), da = atan(d.y, d.x);
  float front = disk(dr, da, rh*1.6, rh*5.2, T);
  float doppler = .55 + .9*smoothstep(.4, -.6, d.x/max(dr,.001));   // the side moving towards you is brighter
  vec3 dc = mix(vec3(1.0,.45,.12), vec3(1.0,.95,.85), front)*front*doppler*heat*1.6;
  float behind = step(0.0, d.y) * (1.0 - smoothstep(rh*.95, rh*1.1, r));   // the far part of this ellipse is hidden by the hole
  c = c + dc*(1.0 - behind);
  c += vec3(1.0,.5,.2)*.05/(r*12.0 + .4)*heat;   // warm glow around
  gl_FragColor = vec4(pow(c, vec3(.9)), 1.0);
}`;

/* SILK: a sheet of silk in slow wind. The light follows the mouse, the folds shine like satin; the music makes the wind stronger. */
SH.silk = `
float hgt(vec2 p, float t){
  p.x += sin(p.y*1.2 + t*.35)*.55;
  return sin(p.x*2.0 + t*.45)*.5 + sin(p.x*1.25 - p.y*1.6 + t*.3)*.38 + sin((p.x + p.y)*3.2 + t*.55)*.14 + (vn(p*.6 + t*.04) - .5)*.25;   // smooth noise only: silk has no grain
}
void main(){
  vec2 uv = (gl_FragCoord.xy - .5*R)/R.y; float t = T*(1.0 + A.y*.8);
  vec2 p = uv*2.2; float e = .02;
  float h = hgt(p, t), hx = hgt(p + vec2(e,0), t) - h, hy = hgt(p + vec2(0,e), t) - h;
  vec3 n = normalize(vec3(-hx/e*.28, -hy/e*.28, 1.0));
  vec3 L = normalize(vec3((M.x - .5)*2.0, (M.y - .5)*2.0 + .4, .8)), V = vec3(0,0,1), H = normalize(L + V);
  float dif = clamp(dot(n, L), 0.0, 1.0), sp = pow(clamp(dot(n, H), 0.0, 1.0), 60.0), sheen = pow(1.0 - clamp(dot(n, V), 0.0, 1.0), 2.0);
  vec3 base = mix(vec3(.10,.02,.06), vec3(.55,.08,.22), smoothstep(-.8, .9, h));
  base = mix(base, vec3(.85,.45,.35), smoothstep(.5, 1.1, h)*.5);
  vec3 c = base*(.3 + .7*dif) + vec3(1.0,.85,.75)*sp*.55 + vec3(.9,.4,.6)*sheen*.3;
  c *= .8 + .35*smoothstep(1.4, .2, length(uv));
  gl_FragColor = vec4(c, 1.0);
}`;

/* LAVA LAMP: glowing wax that melts, rises, joins and splits. One drop follows the cursor; the bass makes the drops swell. */
SH.lava = `
void main(){
  vec2 uv = (gl_FragCoord.xy - .5*R)/R.y; float asp = R.x/R.y, t = T*.35;
  float f = 0.0;
  for (int i = 0; i < 9; i++) {
    float fi = float(i);
    vec2 c = vec2((h11(fi*3.1) - .5)*asp*.85 + sin(t*.7 + fi*2.0)*.12, sin(t*(.45 + h11(fi)*.4) + fi*1.7)*.62);
    float r = (.07 + h11(fi*7.7)*.09)*(1.0 + A.y*.35);
    vec2 d = uv - c; f += r*r/dot(d, d);
  }
  vec2 md = uv - (M - .5)*vec2(asp, 1.0); f += .012/dot(md, md);   // the drop under the cursor
  vec3 bg = mix(vec3(.05,.01,.09), vec3(.16,.03,.14), gl_FragCoord.y/R.y);
  float edge = smoothstep(.95, 1.05, f);
  vec3 wax = mix(vec3(1.0,.25,.35), vec3(1.0,.62,.2), clamp((f - 1.0)*.35, 0.0, 1.0));
  wax = mix(wax, vec3(1.0,.9,.7), smoothstep(2.6, 5.0, f)*.6);
  float rim = smoothstep(1.05, 1.0, f)*edge;
  vec3 c = bg + vec3(1.0,.3,.5)*.35*smoothstep(.25, 1.0, f)*(1.0 - edge);   // the glow around the wax
  c = mix(c, wax, edge) + vec3(1.0,.7,.6)*rim*.4;
  c += vec3(.9,.4,.7)*.06*(1.0 - length(uv)*.6);
  gl_FragColor = vec4(c, 1.0);
}`;

/* RAIN ON GLASS: a city at night, out of focus behind a window; drops slide down the glass and bend the lights behind them. */
SH.rain = `
vec3 bokeh(vec2 uv){
  vec3 c = mix(vec3(.02,.03,.07), vec3(.07,.05,.12), uv.y + .5);
  for (int i = 0; i < 22; i++) {
    float fi = float(i);
    vec4 h = fract(fi*vec4(.6180, .7549, .5698, .4142) + vec4(.13, .37, .71, .05));   // even spread without a hash
    vec2 pos = vec2((h.x - .5)*2.0, (h.y - .5)*1.1 - .1);
    float rad = .04 + h.z*.09, d = length(uv - pos);
    if (d > rad*2.5) continue;   // too far from this light to see it
    vec3 col = h.w < .45 ? vec3(1.0,.55,.2) : h.w < .7 ? vec3(1.0,.25,.3) : h.w < .9 ? vec3(.3,.55,1.0) : vec3(.95,.95,1.0);
    float flick = .8 + .2*sin(T*(1.0 + h.x*3.0) + fi);
    c += col*smoothstep(rad, rad*.75, d)*.35*flick + col*exp(-d/rad*2.5)*.08;
  }
  return c;
}
vec3 drops(vec2 uv, float t, float sc, float seed){   // round drops sitting on the glass, now and then one slides a little; xy = how a drop bends the light, z = the drop
  vec2 g = uv*sc; vec2 id = floor(g); vec2 st = fract(g) - .5;
  float n = h21(id + seed);
  if (n < .35) return vec3(0);                                 // not every cell has a drop
  float slide = pow(fract(t*.07 + n*5.0), 6.0)*.5;             // still most of the time, then a short slide down
  vec2 c = vec2(h21(id + seed + 3.1) - .5, h21(id + seed + 7.3) - .5)*.5 - vec2(0, slide);
  float r = .12 + h21(id + seed + 9.9)*.16;
  vec2 o = st - c; float d = length(o*vec2(1.0, .9));
  float m = smoothstep(r, r*.8, d);
  return vec3(-o/r*m, m);                                      // a lens: the light behind is turned upside down inside the drop
}
float streaks(vec2 uv, float t){   // thin rain lines falling in front of the city
  vec2 g = vec2(uv.x*90.0, uv.y*3.0 + t*5.0); vec2 id = floor(g); float n = h21(vec2(id.x, 0.0));
  float y = fract(g.y + n*10.0);
  return smoothstep(.06, 0.0, abs(fract(g.x) - .5))*smoothstep(.0, .2, y)*smoothstep(.45, .2, y)*step(.85, n);
}
void main(){
  vec2 uv = (gl_FragCoord.xy - .5*R)/R.y; float t = T;
  vec3 d1 = drops(uv, t, 7.0, 1.0), d2 = drops(uv + .37, t*1.1, 13.0, 7.0);
  vec2 off = d1.xy*.09 + d2.xy*.05;
  vec2 par = (M - .5)*.05;
  vec3 c = bokeh(uv + off + par);
  float wet = max(d1.z, d2.z);
  c = mix(c*.8, c*1.3 + .015, wet);   // the glass itself is a little dark and misty, the drops are clear and brighter
  c += vec3(.75,.8,1.0)*streaks(uv, t)*.18*(1.0 + A.y);
  c += vec3(.6,.7,1.0)*.03*(1.0 - smoothstep(0.0, .8, length(uv)));
  gl_FragColor = vec4(c, 1.0);
}`;

/* ---------------- 2.0 stage 3: four new living scenes (calm, sharp, steady frame time) ---------------- */
/* GLASS: a soft mesh gradient that flows like coloured glass (the kind of wallpaper new phones and Macs ship with) */
SH.glass = `
void main(){
  vec2 uv = gl_FragCoord.xy / R, p = uv * vec2(R.x/R.y, 1.0), m = (M - .5) * .35;
  float t = T * .05;
  float n1 = fbm(p*1.1 + vec2(t, -t*.7) + m), n2 = fbm(p*1.5 - vec2(t*.8, t*.35) + n1*1.6), n3 = fbm(p*2.1 + n2*2.0 + t*.6);
  vec3 c = mix(vec3(.06,.07,.26), vec3(.26,.56,1.0), smoothstep(.25, .78, n1));
  c = mix(c, vec3(.96,.36,.62), smoothstep(.42, .86, n2) * .85);
  c = mix(c, vec3(1.0,.74,.44), smoothstep(.58, .95, n3) * .45);
  float r = abs(sin((p.x*1.2 + p.y*.7 + n2*.9)*5.0 + t*1.6));
  c += pow(1.0 - r, 9.0) * .035 * smoothstep(.3, .8, n2);   // soft glassy ridges
  c *= .8 + .2*smoothstep(1.15, .15, length(uv - .5));
  c *= 1.0 + A.x*.22;
  gl_FragColor = vec4(c, 1.0);
}`;
/* DUNES: desert dunes under a sky that follows the real time of day (sun by day, stars at night), the mouse moves the layers */
SH.dunes = `
void main(){
  vec2 uv = gl_FragCoord.xy / R, m = M - .5; float asp = R.x / R.y, e = sunH(), day = smoothstep(-.25, .35, e), dusk = exp(-e*e*14.0);
  vec3 skyT = mix(vec3(.015,.025,.08), vec3(.22,.48,.88), day), skyB = mix(vec3(.08,.07,.18), vec3(.78,.86,.98), day);
  skyB = mix(skyB, vec3(1.0,.55,.34), dusk*.8);
  vec3 c = mix(skyB, skyT, pow(clamp(uv.y, 0.0, 1.0), .75));
  vec2 sp = vec2(.72, .3 + .45*clamp(e, -.3, 1.0)); float d = length((uv - sp) * vec2(asp, 1.0));
  c += mix(vec3(.85,.88,1.0), vec3(1.0,.86,.62), day) * (smoothstep(.034, .03, d) + .22*exp(-d*7.0));
  float st = h21(floor(uv * vec2(asp, 1.0) * 320.0)); c += step(.9975, st) * (1.0 - day) * (.6 + .4*sin(T*2.0 + st*50.0));
  for (int i = 0; i < 4; i++) {
    float fi = float(i); if (uv.y > .52 - fi*.1) continue;   // above every crest of this dune
    float f = 1.4 + fi*.75, ph = fi*2.1 + m.x*(.15 + fi*.22) + T*.006*(fi + 1.0);
    float h = .44 - fi*.1 + .055*sin(uv.x*asp*f + ph) + .035*(fbm(vec2(uv.x*asp*(1.1 + fi*.6), fi*3.0)) - .5);
    if (uv.y < h) {
      float sh = .5 + .5*sin(uv.x*asp*f + ph + 1.25 + (h - uv.y)*6.0);
      vec3 sand = mix(vec3(.5,.28,.16), vec3(.97,.71,.43), sh);
      sand += .05*sin((uv.x*asp*60.0 + uv.y*140.0)*(1.0 + fi*.4)) * (fi/3.0);   // ripples on the near dunes
      sand = mix(sand*vec3(.3,.32,.55), sand, day*.88 + .12);   // moonlit sand at night sand = mix(sand, sand*vec3(1.12,.78,.66), dusk*.5);
      c = mix(sand * (1.0 - fi*.05), skyB, .32 - fi*.1);
    }
  }
  gl_FragColor = vec4(c, 1.0);
}`;
/* BOKEH: soft out-of-focus lights drifting slowly; they brighten with the music */
SH.bokeh = `
void main(){
  vec2 uv = (gl_FragCoord.xy - .5*R) / R.y; float asp = R.x / R.y;
  vec3 c = mix(vec3(.015,.012,.04), vec3(.07,.035,.11), gl_FragCoord.y / R.y);
  for (int i = 0; i < 30; i++) {
    float fi = float(i);
    vec4 h = fract(fi*vec4(.6180, .7549, .5698, .4142) + vec4(.21, .53, .11, .67));   // even spread without a hash
    vec2 p = vec2((h.x - .5) * asp, h.y - .5);
    p += vec2(sin(T*.045*(.5 + h.z) + fi), cos(T*.04*(.5 + h.w) + fi*1.3)) * .14 + (M - .5) * (.04 + h.w*.12);
    float r = .03 + h.z*.085, d = length(uv - p);
    if (d > r*1.03) continue;   // outside this light
    vec3 col = .55 + .45*cos(6.28318*(h.w*.4 + vec3(0.0, .33, .67)));
    col = mix(col, vec3(1.0,.74,.46), .35);
    float disc = smoothstep(r, r*.9, d), rim = smoothstep(r*.82, r, d) * smoothstep(r*1.03, r*.97, d);
    c += col * (disc*.2 + rim*.12) * (1.0 + spec(h.y)*1.4);
  }
  c *= 1.0 - .3*length(uv*.8);
  gl_FragColor = vec4(c, 1.0);
}`;
/* WAVES: calm layered waves of colour, like a phone's lock screen; the music lifts them a little */
SH.waves = `
void main(){
  vec2 uv = gl_FragCoord.xy / R; float asp = R.x / R.y; vec2 m = M - .5;
  vec3 c = mix(vec3(.02,.02,.05), vec3(.07,.07,.17), uv.y);
  for (int i = 0; i < 6; i++) {
    float fi = float(i);
    float y = .8 - fi*.12 + .05*sin(uv.x*asp*(1.15 + fi*.22) + T*(.12 + fi*.025) + fi*1.7) + .025*sin(uv.x*asp*2.6 - T*.09 + fi) + m.y*.02*fi + spec(fi/6.0)*.035;
    vec3 col = mix(vec3(.4,.32,.98), vec3(1.0,.46,.58), fi/5.0); col = mix(col, vec3(.3,.84,.96), smoothstep(3.0, 5.0, fi)*.55);
    float a = smoothstep(y + .0025, y - .0025, uv.y), edge = exp(-abs(uv.y - y)*110.0);
    c = mix(c, col*(.32 + .07*fi)*(1.0 - clamp(y - uv.y, 0.0, 1.0)*1.1), a*.88);
    c += col*edge*.16;
  }
  gl_FragColor = vec4(c, 1.0);
}`;

/* ---------------- 2.0 stage 3: every scene can be TUNED (wp2.js) and follows the widget style ----------------
   The scene's own main() becomes sceneMain(); a small main() around it zooms the picture (density), then grades the colour:
   a two-colour tint (G1 -> G2 by brightness), saturation, brightness, and a tiny dither so smooth skies have no bands. */
const GRADE = `
uniform vec3 G1; uniform vec3 G2; uniform vec4 GQ;   // GQ: x tint amount, y saturation, z brightness, w zoom (density)
vec4 ydFC;
`;
const GRADE_MAIN = `
void main(){
  ydFC = vec4((gl_FragCoord.xy - .5*R) * GQ.w + .5*R, gl_FragCoord.zw);
  sceneMain();
  vec3 c = max(gl_FragColor.rgb, 0.0); float l = dot(c, vec3(.2126, .7152, .0722));
  vec3 duo = mix(G1 * (.15 + l*1.6), mix(G2, vec3(1.0), .2), smoothstep(.3, 1.0, l));
  c = mix(c, duo, GQ.x);
  c = mix(vec3(dot(c, vec3(.2126, .7152, .0722))), c, GQ.y) * GQ.z;
  c += (h21(gl_FragCoord.xy + fract(T)) - .5) / 255.0;
  gl_FragColor = vec4(c, 1.0);
}`;
const wrap = src => GRADE + src.replace(/gl_FragCoord/g, 'ydFC').replace(/void\s+main\s*\(\s*\)/, 'void sceneMain()') + GRADE_MAIN;
/* the noise texture: every texel holds the random values of its own corner and of the three next to it */
let NOISE = null;
function noise() {
  if (NOISE) return NOISE;
  const n = 256, v = new Uint8Array(n * n), o = new Uint8Array(n * n * 4); let s = 20260;
  for (let i = 0; i < v.length; i++) { s = (s * 1664525 + 1013904223) >>> 0; v[i] = s >>> 24; }
  for (let y = 0, k = 0; y < n; y++) for (let x = 0; x < n; x++) { const x1 = (x + 1) % n, y1 = (y + 1) % n; o[k++] = v[y * n + x]; o[k++] = v[y * n + x1]; o[k++] = v[y1 * n + x]; o[k++] = v[y1 * n + x1]; }
  return NOISE = o;
}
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
  const gl = cn.getContext('webgl', {antialias: false, depth: false, stencil: false, alpha: false, premultipliedAlpha: false, preserveDrawingBuffer: false, powerPreference: 'high-performance', desynchronized: true});
  if (!gl) { cn.remove(); return false; }
  let prog;
  try {
    prog = gl.createProgram();
    gl.attachShader(prog, compile(gl, gl.VERTEX_SHADER, VERT)); gl.attachShader(prog, compile(gl, gl.FRAGMENT_SHADER, HEAD + wrap(src)));
    gl.linkProgram(prog); if (!gl.getProgramParameter(prog, gl.LINK_STATUS)) throw new Error(gl.getProgramInfoLog(prog));
  } catch (e) { if (window.ydLog) ydLog('gl scene ' + key + ': ' + e.message); cn.remove(); return false; }
  gl.useProgram(prog);
  const buf = gl.createBuffer(); gl.bindBuffer(gl.ARRAY_BUFFER, buf); gl.bufferData(gl.ARRAY_BUFFER, new Float32Array([-1, -1, 3, -1, -1, 3]), gl.STATIC_DRAW);
  const ap = gl.getAttribLocation(prog, 'p'); gl.enableVertexAttribArray(ap); gl.vertexAttribPointer(ap, 2, gl.FLOAT, false, 0, 0);
  const U = {}; ['R', 'T', 'M', 'D', 'A', 'S', 'G1', 'G2', 'GQ'].forEach(n => U[n] = gl.getUniformLocation(prog, n));
  const sid = o.sid || (box.dataset && box.dataset.sc) || ((box.closest && box.closest('[data-sc]')) || {dataset: {}}).dataset.sc || key;
  let tt = 0;   // the scene's own clock: it runs at the speed chosen in wp2.js
  const tex = gl.createTexture(); gl.bindTexture(gl.TEXTURE_2D, tex);
  gl.texParameteri(gl.TEXTURE_2D, gl.TEXTURE_MIN_FILTER, gl.LINEAR); gl.texParameteri(gl.TEXTURE_2D, gl.TEXTURE_MAG_FILTER, gl.LINEAR);
  gl.texParameteri(gl.TEXTURE_2D, gl.TEXTURE_WRAP_S, gl.CLAMP_TO_EDGE); gl.texParameteri(gl.TEXTURE_2D, gl.TEXTURE_WRAP_T, gl.CLAMP_TO_EDGE);
  const specBytes = new Uint8Array(16);
  gl.texImage2D(gl.TEXTURE_2D, 0, gl.LUMINANCE, 16, 1, 0, gl.LUMINANCE, gl.UNSIGNED_BYTE, specBytes);
  gl.uniform1i(U.S, 0);
  gl.activeTexture(gl.TEXTURE1); gl.bindTexture(gl.TEXTURE_2D, gl.createTexture());
  gl.texParameteri(gl.TEXTURE_2D, gl.TEXTURE_MIN_FILTER, gl.NEAREST); gl.texParameteri(gl.TEXTURE_2D, gl.TEXTURE_MAG_FILTER, gl.NEAREST);
  gl.texImage2D(gl.TEXTURE_2D, 0, gl.RGBA, 256, 256, 0, gl.RGBA, gl.UNSIGNED_BYTE, noise()); gl.uniform1i(gl.getUniformLocation(prog, 'N'), 1);
  gl.activeTexture(gl.TEXTURE0);

  const audio = o.audio !== false; if (audio) { AU.users++; if (!AU.timer) auPoll(); }
  // the size is counted in DEVICE pixels, at most 2.07 MP (1920 x 1080). The real GPU time decides the rest (see "quality" below).
  // an extra monitor draws a lighter picture (two big shaders at once were the lag): ~1.6 MP at most and 0.75 of the quality
  const SEC2 = typeof EXTRA !== 'undefined' && EXTRA, MPX = SEC2 ? 1600000 : 2073600;
  const qTop = Math.min(1, (o.q ? o.q * 1.5 : .9) * (window.ydPf && ydPf.sceneQ ? ydPf.sceneQ(1) : 1) * (SEC2 ? .75 : 1));
  let q = qTop, W = 0, H = 0, last = 0, ema = 0, dead = false;
  const fit = () => {
    const dpr = Math.min(2, window.devicePixelRatio || 1) * (box._k || 1), w   /* _k: a small live preview (scenes.js) */ = (box.clientWidth || innerWidth || 1280) * dpr, h = (box.clientHeight || innerHeight || 720) * dpr, cap = Math.min(1, Math.sqrt(MPX / (w * h)));
    const nw = Math.max(64, Math.round(w * q * cap)), nh = Math.max(36, Math.round(h * q * cap));
    if (nw !== W || nh !== H) { W = cn.width = nw; H = cn.height = nh; gl.viewport(0, 0, W, H); }
  };
  const stop = () => {
    if (dead) return; dead = true; if (audio) AU.users = Math.max(0, AU.users - 1);
    try { const lc = gl.getExtension('WEBGL_lose_context'); if (lc) lc.loseContext(); } catch (_) {}
  };
  cn.addEventListener('webglcontextlost', e => { e.preventDefault(); stop(); });
  /* QUALITY: the graphics card itself says how long a frame took (a timer query, read later: nothing waits for it; the old gl.finish() stopped the page for a frame every 2 s).
     Without the extension the time between the frames is used. The size moves in small steps, at most once in 2 s, to keep a frame under a quarter of its time. */
  const tq = gl.getExtension('EXT_disjoint_timer_query'); let qo = null, qWait = false, ms = 0, qAt = 0, n = 0;
  const quality = (now, gap, fps) => {
    n++;
    if (tq) {
      if (qWait) {
        if (tq.getQueryObjectEXT(qo, tq.QUERY_RESULT_AVAILABLE_EXT)) { qWait = false; if (!gl.getParameter(tq.GPU_DISJOINT_EXT)) ms = tq.getQueryObjectEXT(qo, tq.QUERY_RESULT_EXT) / 1e6; else ms = 0; }
        else return;
      } else return;
    } else ms = gap > 1600 / fps ? gap / 3 : 1;   // frames come late = too slow
    if (ms <= 0) return;
    ema = ema ? ema * .75 + ms * .25 : ms; ms = 0;
    if (now - qAt < 2000 || n < 30) return;
    const want = 250 / fps, k = Math.sqrt(want / ema);
    const nq = k < .95 ? Math.max(.35, q * Math.max(.85, k)) : k > 1.2 ? Math.min(qTop, q * 1.05) : q;
    if (Math.abs(nq - q) > .01) { q = nq; ema = 0; qAt = now; }
  };
  let spOld = -1, spAt = -1e4;
  const frame = now => {
    if (dead) return;
    if (!cn.isConnected) { stop(); return; }
    const idle = document.hidden || document.documentElement.classList.contains('yd-paused') || box.classList.contains('still'), still = !!(window.ydPf && ydPf.still && ydPf.still());   // still: the time stands, one frame a second shows a changed colour or size
    const fps = still ? 1 : window.ydPf && ydPf.sceneFps ? ydPf.sceneFps(o.fps || 60) : (o.fps || 60);
    if (window.ydPf && ydPf.next) ydPf.next(frame, idle ? 4 : fps); else requestAnimationFrame(frame);
    if (idle) { last = 0; return; }
    if (last && now - last < 600 / fps) return;
    const gap = last ? now - last : 0, dt = still ? 0 : last ? Math.min(.1, gap / 1000) : 1 / 60; last = now;
    // the mouse: follows softly; after 6 s without a move it drifts by itself so the picture never freezes
    { const k = Date.now() / 1000 % 14400;   // the user's wish: never follows the cursor, drifts by itself (the clock: the same on every monitor)
      MS.tx = .5 + Math.sin(k * .31) * .22 + Math.sin(k * .113) * .08; MS.ty = .5 + Math.sin(k * .23 + 1) * .14; }
    MS.x += (MS.tx - MS.x) * Math.min(1, dt * 2.5); MS.y += (MS.ty - MS.y) * Math.min(1, dt * 2.5);
    if (audio) { auStep(dt); for (let i = 0; i < 16; i++) specBytes[i] = Math.round(AU.s[i] * 255); gl.bindTexture(gl.TEXTURE_2D, tex); gl.texSubImage2D(gl.TEXTURE_2D, 0, 0, 0, 16, 1, gl.LUMINANCE, gl.UNSIGNED_BYTE, specBytes); }
    fit();
    const d = new Date(), day = (o.hour !== undefined ? o.hour : d.getHours() + d.getMinutes() / 60 + d.getSeconds() / 3600) / 24;
    const tw = window.ydGlTweak ? ydGlTweak(sid, key) : null, sp = (tw ? tw.sp : 1) * 1.6; tt += dt * sp;   // 1.6 = the base pace, as Scenes.Pace in the core
    if (sp !== spOld) { spOld = sp; spAt = now; }
    if (!still && now - spAt > 1500 && window.ydSyncOn && ydSyncOn()) { const e = Date.now() / 1000 % 14400 * sp - tt; tt += Math.abs(e) > 2 ? e : e * Math.min(1, dt); }   // in step with the other monitors
    gl.uniform3f(U.G1, tw ? tw.g1[0] : 1, tw ? tw.g1[1] : 1, tw ? tw.g1[2] : 1); gl.uniform3f(U.G2, tw ? tw.g2[0] : 1, tw ? tw.g2[1] : 1, tw ? tw.g2[2] : 1);
    gl.uniform4f(U.GQ, tw ? tw.ta : 0, tw ? tw.sat : 1, tw ? tw.br : 1, tw ? tw.zm : 1);
    gl.uniform2f(U.R, W, H); gl.uniform1f(U.T, tt); gl.uniform2f(U.M, MS.x, MS.y); gl.uniform1f(U.D, day);
    gl.uniform4f(U.A, AU.lv, AU.b, AU.m, AU.h);
    const probe = tq && !qWait && n % 8 === 0;
    if (probe) { if (!qo) qo = tq.createQueryEXT(); tq.beginQueryEXT(tq.TIME_ELAPSED_EXT, qo); }
    gl.drawArrays(gl.TRIANGLES, 0, 3);
    if (window.ydGlTap && !box._k) { const f = window.ydGlTap; window.ydGlTap = null; f(cn); }   // clk3.js reads the brightness under the clock
    if (probe) { tq.endQueryEXT(tq.TIME_ELAPSED_EXT); qWait = true; }
    if (!still) quality(now, gap, fps);
  };
  requestAnimationFrame(frame);
  return true;
}
window.ydGL = ydGL;
window.ydGLKeys = Object.keys(SH);
})();
