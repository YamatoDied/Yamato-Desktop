// RAIN ON GLASS: a window at night, the city behind it out of focus (soft lights, brighter than white, they bloom). The glass is misted;
// fine drops sit on it, now and then a big drop runs down in jerks and leaves a clear wet path with small drops in it. Every drop is a tiny
// lens: inside it the city is sharp and upside down. The mouse moves the city a little (depth), the music makes the lights pulse.
vec3 city(vec2 p, float sharp){
  vec3 c = mix(vec3(.150, .062, .070), vec3(.022, .042, .125), sat(p.y*.9 + .55));
  c += vec3(1.0, .46, .16)*.22*exp(-pow(p.y + .45, 2.0)*6.0);                 // the orange glow of the streets below
  for (int l = 0; l < 3; l++) {
    float fl = float(l), cell = .2 - fl*.05;
    vec2 g = p/cell + vec2(fl*7.3, fl*3.1), id0 = floor(g);
    for (int k = 0; k < 4; k++) {                                           // this cell and the three next to the nearest corner
      vec2 id = id0 + vec2(k & 1, k >> 1) - step(fract(g), vec2(.5)); vec4 h = hs4(id + fl*31.0);
      if (h.x > (.56 - fl*.09)*mix(.16, 1.0, smoothstep(.34, -.12, (id.y + .5 - fl*3.1)*cell))) continue;   // most lights stand low, over the street
      vec2 o = .5 + (h.yz - .5)*.5; float dd = length(g - id - o)*cell;
      float rad = mix(cell*(.4 - .05*fl)*(.7 + .5*h.z), cell*.035, sharp);
      if (dd > rad*2.5) continue;
      vec3 col = h.w < .45 ? vec3(1.0, .55, .2) : h.w < .62 ? vec3(1.0, .18, .2) : h.w < .82 ? vec3(.3, .6, 1.0) : vec3(1.0, .92, .85);
      float fl2 = .85 + .15*sin(T*(.6 + h.y*2.0) + h.z*30.0) + spec(h.y)*.5;
      float disc = smoothstep(rad, rad*mix(.60, .2, sharp), dd);
      c += col*(disc*mix(.62, 2.4, sharp)*(.45 + h.z)*mix(.78 + .35*smoothstep(rad*.55, rad*.95, dd), 1.0, sharp) + .07*exp(-dd/rad*2.0))*fl2;
    }
  }
  return c;
}
// fine drops in a grid: xy = how the drop bends the light, z = the drop
vec3 drops(vec2 uv, float sc, float seed, float t){
  vec2 g = uv*sc, id = floor(g), st = fract(g) - .5; vec4 h = hs4(id + seed);
  if (h.x < .35) return vec3(0);
  float life = sat(sin(t*.05*(.5 + h.y) + h.z*TAU)*3.0);                  // they come and go slowly (the mist gathers again)
  float r = (.12 + h.w*.16)*life;
  if (r < .02) return vec3(0);
  vec2 o = st - (h.yz - .5)*.5; float d = length(o*vec2(1.0, 1.15)), m = smoothstep(r, r*.8, d);
  return vec3(-o/r*m, m);
}
// the running drops: one in every column; xy = bend, z = drop, w = the clear wet path above it
vec4 runners(vec2 uv, float t, float seed){
  const float cw = .16; float cx = floor(uv.x/cw); vec4 h = hs4(vec2(cx, seed));
  float ph = t*(.12 + h.x*.15) + h.y*7.0;
  float jerk = floor(ph) + smoothstep(.0, .4, fract(ph));                 // stop, run, stop
  float y = .8 - fract(jerk*.11 + h.z)*2.2;                                // from the top to below the screen, then again
  float x0 = (cx + .5 + (h.w - .5)*.5)*cw, r = .016 + h.w*.012;
  float xw = x0 + .01*sin(uv.y*21.0 + h.x*20.0) + .004*sin(uv.y*57.0 + h.y*9.0);
  vec2 o = vec2(uv.x - xw, (uv.y - y)*.8);
  float m = smoothstep(r, r*.8, length(o));
  float above = uv.y - y, path = smoothstep(r*.8, r*.45, abs(uv.x - xw))*step(0.0, above)*exp(-above*1.2);
  float rows = 34.0, ry = floor(uv.y*rows + h.x*9.0);                      // small drops left in the path
  vec2 so = vec2(uv.x - xw - (hsf(ry + cx*13.0) - .5)*r*.6, (fract(uv.y*rows + h.x*9.0) - .5)/rows);
  float sr = r*(.2 + .25*hsf(ry*1.7 + cx)), sm = smoothstep(sr, sr*.75, length(so))*step(.45, hsf(ry + cx*7.0))*step(.02, above);
  float lens = max(m, sm);
  vec2 bend = m > sm ? -o/r*m : -so/max(sr, 1e-3)*sm;
  return vec4(bend, lens, path);
}
void main(){
  vec2 uv = (gl_FragCoord.xy - .5*R)/R.y, par = (M - .5)*.05; float t = T;
  vec3 d1 = drops(uv, 24.0, 1.0, t), d2 = drops(uv + .37, 47.0, 7.0, t*1.3);
  vec4 r1 = runners(uv, t, 3.0), r2 = runners(uv + vec2(.08, .4), t*1.17, 11.0);
  float wet = max(r1.w, r2.w);
  d1 *= 1.0 - wet; d2 *= 1.0 - wet;                                         // the running drop took the fine ones with it
  vec2 bend = d1.xy*.6 + d2.xy*.35 + r1.xy + r2.xy;
  float lens = max(max(d1.z, d2.z), max(r1.z, r2.z));
  vec3 blur = city(uv + par, 0.0);
  vec3 mist = blur*.74 + vec3(.050, .060, .088);
  vec3 c = mix(mist, blur*1.05, wet*.85);                                   // the path is clear glass
  if (lens > .005) {
    vec3 sharp = city(uv - bend*.09 + par, .55);                              // inside a drop: a sharper city, turned over
    c = mix(c, sharp*1.35 + mist*.55 + vec3(.020, .026, .040), lens);
  }
  c += vec3(.85, .92, 1.0)*.62*lens*smoothstep(.45, .95, bend.y)*smoothstep(.4, .9, length(bend));   // the light caught at the lower edge
  c *= 1.0 - .20*lens*smoothstep(.7, 1.0, length(bend));                    // a dark outline (the edge bends light away)
  c *= .82 + .22*smoothstep(1.3, .2, length(uv));
  c += grain()*.01;
  gl_FragColor = vec4(max(c, 0.0), 1.0);
}
