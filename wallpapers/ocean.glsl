// LIVE OCEAN: open sea under a sky that follows the real time of day. The sun crosses the sky (sunrise on the left, sunset on the right),
// at night the moon and the stars. The water is a real surface: waves of many sizes, the sky mirrored in it (Fresnel), a glitter path
// under the sun or the moon, clouds lit from behind. The mouse turns the view a little, the music makes the water sparkle.
vec3 sunDir(){
  float e = sunH(); vec3 d;
  if (e > -.12) d = vec3(sin((D - .5)*1.9), max(e, -.12)*.3 + .015, cos((D - .5)*1.9));
  else d = vec3(sin((fract(D + .5) - .5)*1.5), -e*.24 + .03, cos((fract(D + .5) - .5)*1.5));   // the moon
  return normalize(d);
}
float dayK(){ return smoothstep(-.18, .2, sunH()); }
float duskK(){ float e = sunH(); return exp(-e*e*16.0); }
vec3 lightCol(){ float e = sunH(); return e > -.12 ? mix(vec3(1.0, .42, .14), vec3(1.0, .95, .86), smoothstep(-.02, .45, e))*mix(1.0, 3.2, smoothstep(-.12, .3, e)) : vec3(.62, .72, 1.0)*1.1; }

float clouds(vec3 rd, float t){
  if (rd.y < .01) return 0.0;
  vec2 q = rd.xz/rd.y*.55 + vec2(t*.004, t*.0015);
  float n = fbmN(q*1.3, 5); n = smoothstep(.48, .78, n);
  return n*smoothstep(.01, .12, rd.y);
}
vec3 sky(vec3 rd, vec3 sd, bool full){
  float day = dayK(), dusk = duskK(), y = max(rd.y, 0.0);
  vec3 zen = mix(vec3(.004, .008, .03), vec3(.10, .30, .78), day), hor = mix(vec3(.03, .05, .12), vec3(.62, .78, .96), day);
  zen = mix(zen, vec3(.16, .12, .34), dusk*.55); hor = mix(hor, vec3(1.0, .46, .22), dusk*.85);
  float mu = dot(rd, sd);
  vec3 c = mix(hor, zen, pow(y, .45));
  c += lightCol()*(pow(sat(mu), 6.0)*.22*(day + dusk) + pow(sat(mu), 60.0)*.35)*(.4 + .6*(1.0 - y));    // the light around the sun
  bool moon = sunH() <= -.12;
  float r = acos(clamp(mu, -1.0, 1.0)), rad = moon ? .016 : .011, px = 1.4/R.y;
  float disc = sat((rad - r)/px + .5);
  if (moon) { vec2 mp = (rd.xy - sd.xy)/rad; float cr = vn(mp*3.0 + 7.0)*.6 + vn(mp*7.0)*.4; c += vec3(.92, .95, 1.0)*disc*(1.6 - cr*.7) + vec3(.5, .6, 1.0)*exp(-r*22.0)*.25; }
  else c += lightCol()*disc*7.0;
  if (full) {
    vec3 sq = rd/max(rd.y, .02);
    c += starField(sq.xz*600.0, 7.0, .2, 1.0)*(1.0 - day)*smoothstep(.02, .2, rd.y);
    float cl = clouds(rd, T);
    vec3 cc = mix(hor*.6, vec3(1.0), day*.6) + lightCol()*.25*pow(sat(mu), 4.0)*(1.0 + dusk*2.0);
    cc = mix(cc, vec3(.03, .035, .06) + lightCol()*.05, (1.0 - day)*(1.0 - dusk*.6));
    c = mix(c, cc, cl*.85);
  }
  return c;
}
// the sea surface: a sum of waves going in many directions (height and slope worked out exactly), finer ripples from the noise picture
vec3 waves(vec2 x, float t, float dist){
  float h = 0.0; vec2 g = vec2(0);
  float a = .16, k = .32, ang = .3;
  for (int i = 0; i < 9; i++) {
    vec2 d = vec2(cos(ang), sin(ang)); float w = sqrt(9.8*k), ph = dot(d, x)*k + t*w + float(i)*1.7;
    float fade = exp(-dist*k*.0035);                         // the small waves far away are finer than a pixel: they fade out (no flicker)
    h += a*sin(ph)*fade; g += a*k*cos(ph)*d*fade;
    a *= .72; k *= 1.42; ang += 2.17;
  }
  float e = .07, sc = 1.6, f2 = exp(-dist*.012);
  vec2 q = x*sc + vec2(t*.5, t*.21);
  float n0 = vn(q), nx = vn(q + vec2(e, 0)), ny = vn(q + vec2(0, e));
  vec2 q2 = x*sc*2.7 - vec2(t*.37, t*.6);
  float m0 = vn(q2), mx = vn(q2 + vec2(e, 0)), my = vn(q2 + vec2(0, e));
  g += (vec2(nx - n0, ny - n0)*.45 + vec2(mx - m0, my - m0)*.22)/e*f2*.3;
  return vec3(h, g);
}
void main(){
  vec2 p = (gl_FragCoord.xy - .5*R)/R.y, m = M - .5; float t = T;
  vec3 ro = vec3(0.0, 2.2, 0.0);
  vec3 rd = normalize(vec3(p.x, p.y + .07 + m.y*.03, 1.55)); rd.xz = rot(-m.x*.12)*rd.xz;
  vec3 sd = sunDir(); float day = dayK(), dusk = duskK();
  vec3 c;
  if (rd.y > 0.0) c = sky(rd, sd, true);
  else {
    float dist = -ro.y/rd.y; vec3 pos = ro + rd*dist;
    vec3 w = waves(pos.xz, t, dist);
    vec3 n = normalize(vec3(-w.y, 1.0, -w.z));
    n = normalize(mix(n, vec3(0, 1, 0), sat(dist*.004)));
    vec3 rf = reflect(rd, n); rf.y = abs(rf.y);
    float fr = schlick(dot(-rd, n), .02);
    vec3 refl = sky(rf, sd, false);
    float cl = clouds(rf, T); refl = mix(refl, refl*.7 + lightCol()*.05, cl*.6);
    vec3 deep = mix(vec3(.002, .01, .025), vec3(.01, .08, .16), day), sss = mix(vec3(.0, .04, .06), vec3(.03, .32, .36), day);
    vec3 body = deep + sss*sat(w.x*2.2 + .35)*pow(sat(dot(rd, sd)*.5 + .5), 2.0)*(.4 + .6*day);
    c = mix(body, refl, fr);
    // the glitter path: the sun (or the moon) in every small facet; rougher far away, so the path widens towards the horizon
    vec3 hv = normalize(sd - rd); float rough = .055 + dist*.0009;
    c += lightCol()*ggx(sat(dot(n, hv)), rough)*fr*(.10 + A.z*.12)*(sd.y > 0.0 ? 1.0 : 0.0);
    // haze: the sea melts into the sky at the horizon
    vec3 hz = sky(normalize(vec3(rd.x, .002, rd.z)), sd, false);
    c = mix(c, hz, 1.0 - exp(-dist*.0045));
  }
  c *= .9 + .1*smoothstep(1.1, .2, length(p));
  gl_FragColor = vec4(max(c, 0.0), 1.0);
}
