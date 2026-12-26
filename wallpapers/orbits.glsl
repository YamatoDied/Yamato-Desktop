// PLANETARIUM: a small solar system seen from the side. The planets run on tilted paths in front of the sun and behind it, each with a trail of light; a belt of stones turns between them.
const float TI = .40;
vec3 planets(vec3 c, vec2 q, float t, bool front){
  for (int i = 0; i < 7; i++) {
    float f = float(i), r = .165 + f*.108 + (i > 3 ? .05 : 0.0), a = t*.30/pow(1.0 + f*.55, 1.2) + f*2.4 + .6; vec2 o = vec2(cos(a), sin(a)*TI)*r;
    if ((o.y < 0.0) != front) continue;
    vec4 h = hs4(vec2(f, 5.0)); float sz = i == 4 ? .047 : i == 5 ? .036 : .013 + .013*h.x; vec2 b = q - o; if (length(b) > sz*4.5) continue;
    vec3 A1 = i == 0 ? vec3(.74, .62, .54) : i == 1 ? vec3(1.0, .74, .42) : i == 2 ? vec3(.22, .52, .98) : i == 3 ? vec3(.96, .40, .22) : i == 4 ? vec3(.90, .68, .50) : i == 5 ? vec3(.95, .84, .60) : vec3(.36, .72, .95);
    vec3 L = normalize(vec3(-cos(a), -sin(a)*TI, sin(a)*.95 + .18)); float rr = length(b);
    float ring = length(rot(.35)*b*vec2(1.0, 3.6)), rm = i == 5 ? smoothstep(1.35, 1.5, ring/sz)*(1.0 - smoothstep(2.25, 2.35, ring/sz))*(.55 + .45*sin(ring/sz*24.0)) : 0.0;
    vec3 rc = vec3(1.0, .82, .58)*(.35 + .55*sat(L.z + .6));
    if ((rot(.35)*b).y > 0.0) c = mix(c, rc, rm*.85);
    if (rr < sz + pxl()*2.0) {
      vec3 n = vec3(b/sz, sqrt(sat(1.0 - rr*rr/(sz*sz)))); vec2 tx = vec2(n.x*1.6 + t*.12, n.y*(i > 3 ? 7.0 : 2.2));
      vec3 skin = A1*(i > 3 ? .70 + .50*fbm3(tx*vec2(.8, 1.6) + f*9.0) : .55 + .80*fbm3(tx*2.4 + f*9.0)); if (i == 2) skin = mix(skin, vec3(.95, .98, 1.0), smoothstep(.52, .70, fbm3(tx*3.0 + 4.0)));
      c = mix(c, skin*(.035 + 1.45*sat(dot(n, L))) + A1*.35*pow(1.0 - n.z, 3.0)*sat(dot(n, L) + .3), cover(rr - sz, 1.4*pxl()));
    }
    if ((rot(.35)*b).y <= 0.0) c = mix(c, rc, rm*.95);
    c += A1*.05*ydHalo(b, sz*2.4);
  }
  return c;
}
void main(){
  vec2 p = (gl_FragCoord.xy - .5*R)/R.y, q = rot(.16)*(p - vec2(.02, .01)); float t = T, l = length(p);
  float n = fbmN(p*1.7 + vec2(t*.006, 4.0), 4), m = fbm3(p*1.1 + 9.0); vec3 c = vec3(.007, .011, .032) + mix(vec3(.05, .10, .34), vec3(.30, .07, .32), m)*pow(n, 2.6)*.95;
  c += starField(gl_FragCoord.xy + vec2(t*.6, 0.0), 17.0, .30, .9) + starField(gl_FragCoord.xy + vec2(t*1.2, 0.0), 43.0, .45, 1.2);
  vec2 e = vec2(q.x, q.y/TI); float re = length(e), an = atan(e.y, e.x), wd = fwidth(re) + 1e-5;
  for (int i = 0; i < 7; i++) {
    float f = float(i), r = .165 + f*.108 + (i > 3 ? .05 : 0.0), a = t*.30/pow(1.0 + f*.55, 1.2) + f*2.4 + .6, line = cover(abs(re - r) - wd*.35, wd), tail = exp(-mod(a - an, TAU)*1.1);
    c += vec3(.34, .52, .90)*line*(.13 + .85*tail);
  }
  float br = (re - .566)/.046; if (abs(br) < 1.0) { vec2 g = vec2(an*62.0 - t*1.15 - floor(re*150.0)*3.7, re*150.0); vec4 h = hs4(floor(g)); c += vec3(.85, .72, .58)*step(.60, h.x)*(1.0 - br*br)*cover(length(fract(g) - .5) - .10 - .24*h.y, .30)*(.25 + .65*h.z); }
  c = planets(c, q, t, false);
  float s = length(q), fl = fbm3(vec2(atan(q.y, q.x)*0.0, 0.0) + q/max(s, 1e-3)*2.6 + vec2(t*.10, -t*.07)); vec3 sun = vec3(1.0, .60, .24);
  c += sun*(.62*exp(-max(s - .07, 0.0)*17.0)*(.55 + .9*fl) + .17*exp(-s*4.2));
  if (s < .075) { vec2 w = q/.075; float g = fbmN(w*2.6 + vec2(t*.10, t*.05), 5); c = mix(c, mix(vec3(1.5, .55, .12), vec3(3.0, 2.1, 1.0), smoothstep(.30, .70, g))*(.72 + .42*sqrt(sat(1.0 - dot(w, w)))), cover(s - .072, 1.5*pxl())); }
  c = planets(c, q, t, true);
  gl_FragColor = vec4(ydFinish(c, p), 1.0);
}
