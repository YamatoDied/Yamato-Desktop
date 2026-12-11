// AURORA OVER THE FJORD: real curtains of light. Every curtain is a tall wavy wall of light far away; the ray of each pixel finds where it
// meets the wall, so the curtain hangs in perspective: thin rays, bright folds where you look along the wall, green at the bottom edge,
// violet and red high up. Snowy mountains in three depths lit by it, a still lake that mirrors it all. The real time tints the sky at dusk
// and dawn, the mouse moves the mountains (parallax), the music makes the aurora brighter and quicker.
float nightOf(float e){ return max(.82, smoothstep(.15, -.3, e)); }
vec3 skyCol(float y){
  float e = sunH(), night = nightOf(e), dusk = exp(-e*e*18.0);
  vec3 top = mix(vec3(.16, .38, .78), vec3(.003, .006, .022), night), bot = mix(vec3(.55, .75, .95), vec3(.025, .05, .1), night);
  bot = mix(bot, vec3(1.0, .48, .32), dusk*.8); top = mix(top, vec3(.2, .14, .4), dusk*.55);
  return mix(bot, top, pow(sat(y), .55));
}
float wall(float x, float s, float t){ return (vn(vec2(x*.11 + t*.025, s)) - .5)*7.0 + (vn(vec2(x*.37 - t*.04, s + 3.0)) - .5)*1.6; }
vec3 aurora(vec3 rd, float t, float boost){
  vec3 c = vec3(0); if (rd.y < .003) return c;
  vec2 dz = normalize(rd.xz);
  for (int k = 0; k < 5; k++) {
    float fk = float(k), z0 = 4.5 + fk*2.7, s = fk*13.1 + 2.0;
    float tt = z0/rd.z;
    for (int j = 0; j < 3; j++) tt = (z0 + wall(tt*rd.x, s, t))/rd.z;   // where the ray meets this curtain
    float x = tt*rd.x, y = tt*rd.y, base = .75 + (vn(vec2(x*.2, s + 7.0)) - .5)*.5, hg = y - base;
    if (hg < -.15 || hg > 4.0) continue;
    float prof = smoothstep(-.12, .06, hg)*(exp(-max(hg, 0.0)*1.1) + .25*exp(-max(hg, 0.0)*.35));
    float sl = (wall(x + .06, s, t) - wall(x - .06, s, t))/.12;
    float graze = 1.0/(abs(dot(normalize(vec2(-sl, 1.0)), dz)) + .22);   // looking along the wall: a bright fold
    float rays = (.35 + .65*vn(vec2(x*5.0, t*.25 + s)))*(.55 + .45*vn(vec2(x*19.0, t*.6 - s)));
    vec3 col = mix(vec3(.10, 1.0, .45), vec3(.35, .32, 1.0), smoothstep(.5, 2.0, hg));
    col = mix(col, vec3(1.0, .25, .5), smoothstep(1.6, 3.5, hg)*.5);
    c += col*prof*rays*graze*exp(-fk*.22);
  }
  return c*.45*(1.0 + boost*1.4)*smoothstep(.0, .05, rd.y);
}
float ridge(float x, float s, float hb, float r, float amp){ return hb + (ridgedN(vec2(x*s + r, r*1.7), 4) - .45)*amp; }
void main(){
  vec2 uv = gl_FragCoord.xy/R, m = M - .5;
  float asp = R.x/R.y, t = T + A.y*.4, e = sunH(), night = nightOf(e), px = pxl();
  float horizon = .3;
  bool water = uv.y < horizon;
  vec2 q = uv;
  if (water) { float dd = horizon - uv.y; q.y = 2.0*horizon - uv.y; q.x += (vn(vec2(uv.x*30.0, uv.y*260.0 + t*1.5)) - .5)*.005*sat(dd*10.0); q.y += (vn(vec2(uv.x*8.0, uv.y*190.0 - t)) - .5)*.004*sat(dd*10.0); }
  float x = (q.x - .5)*asp;
  vec3 rd = normalize(vec3(x*.85 + m.x*.06, (q.y - horizon)*.85 + .012, 1.0));
  vec3 sky = skyCol((q.y - horizon)/(1.0 - horizon)), c = sky;
  c += starField(vec2(q.x*R.x, q.y*R.y) + m*30.0, 7.0, .14, .85)*night*smoothstep(horizon, horizon + .25, q.y);
  vec3 au = aurora(rd, t, A.y*.8 + A.x*.4)*mix(.2, 1.0, night);
  c += au;
  if (q.y < horizon + .42) {
    vec3 L = normalize(vec3(-.6, .5, .6));                        // the light (the aurora) comes from the upper left
    for (int i = 0; i < 3; i++) {
      float fi = float(i);
      float par = m.x*(.04 + fi*.08), s = 1.3 + fi*.9, hb = horizon + .11 - fi*.045, amp = .2 - fi*.05, r = 3.0 + fi*7.0;
      float X = x + par, h = ridge(X, s, hb, r, amp);
      float a = cover(q.y - h, px*1.2);
      if (a <= 0.0) continue;
      float d = h - q.y;                                          // how deep below the crest
      // the face of the mountain: sharp ridges and gullies running down from the crest, lit from the left; snow on the upper parts
      float slope = (ridge(X - .006, s, hb, r, amp) - ridge(X + .006, s, hb, r, amp))/.012;
      vec2 g = vec2(X*s*10.0 + d*slope*6.0, d*7.0 + r);              // the gullies follow the slope of the crest above them
      float n0 = ridgedN(g, 3), nx = ridgedN(g + vec2(.05, 0), 3);
      float lit = sat(.5 + (n0 - nx)*5.0 + slope*.35);
      float snow = d > .14 ? 0.0 : smoothstep(.05 + .04*fi + n0*.05, .0, d)*smoothstep(.25, .6, n0) + smoothstep(.75, .95, n0)*smoothstep(.12, .03, d)*.6;
      vec3 rock = mix(vec3(.05, .065, .1), vec3(.006, .008, .015), night)*(.5 + .9*lit);
      vec3 sn = mix(vec3(.75, .8, .9), vec3(.14, .17, .24), night)*(.2 + 1.1*lit) + vec3(.04, .3, .18)*night*lit*.5;
      vec3 col = mix(rock, sn, sat(snow)*(1.0 - fi*.3));
      col = mix(col, sky*.9, .35 - fi*.14);                       // far mountains melt into the haze
      c = mix(c, col, a);
    }
  }
  if (water) {
    float dd = horizon - uv.y;
    c *= vec3(.5, .58, .7)*(.85 + .15*smoothstep(0.0, .2, dd));
    c += vec3(.7, .85, 1.0)*pow(vn(vec2(uv.x*70.0, uv.y*700.0 - t*2.0)), 22.0)*.12*(1.0 - night*.5);
    c *= 1.0 - .35*cover(abs(uv.y - horizon) - px*.4, px);         // a thin dark shore line
  }
  c *= .9 + .1*smoothstep(1.2, .3, length(uv - .5));
  gl_FragColor = vec4(max(c, 0.0), 1.0);
}
