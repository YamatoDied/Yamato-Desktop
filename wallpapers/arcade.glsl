// THROUGH THE ARCHES: a stone passage opens to the sea at sunset. Lanterns swing in the draught, dust floats in the light, the sun glitters on the water and on the steps.
void main(){
  vec2 p = (gl_FragCoord.xy - .5*R)/R.y, q = p - vec2(.15, .02); float t = T, px = pxl();
  vec3 c = mix(vec3(1.25, .66, .34), vec3(.42, .26, .52), smoothstep(-.01, .20, q.y)); c += .16*(fbm3(vec2(q.x*7.0 + t*.03, q.y*60.0)) - .45);
  vec2 s = q - vec2(.018, .036); c += vec3(1.0, .50, .20)*(.75*ydHalo(s, .10)); c = mix(c, vec3(2.6, 1.75, .85), ydDisk(s, .034));
  if (q.y < -.012) {                                                                                                     // the sea
    float y = -.012 - q.y, g = vn(vec2(q.x*150.0/(1.0 + y*20.0), y*520.0 - t*1.7))*vn(vec2(q.x*70.0 + 9.0, y*300.0 + t*1.1));
    c = mix(vec3(.62, .32, .30), vec3(.13, .12, .28), sat(y*9.0)) + vec3(2.4, 1.25, .50)*smoothstep(.30, .55, g)*exp(-pow((q.x - .018)/(.022 + y*.40), 2.0));
  }
  float d = max(q.y + .05, 0.0), an = atan(q.x, d);
  for (int i = 0; i < 6; i++) {
    float k = float(i), sc = pow(1.40, k), rad = .168*sc, edge = length(vec2(q.x, d)) - rad, floorY = -.105*sc + .012;
    if (edge > -px*2.0) {
      float near = k/5.0; vec3 stone = mix(vec3(.62, .27, .19), vec3(.040, .030, .085), pow(near, .55));
      vec2 b = vec2(q.x/sc*15.0, q.y/sc*32.0); b.x += .5*mod(floor(b.y), 2.0); float brick = hs(floor(b) + k*17.0), line = min(min(fract(b.x), 1.0 - fract(b.x))*1.7, min(fract(b.y), 1.0 - fract(b.y)));
      stone *= (.84 + .26*brick)*(.72 + .28*smoothstep(.02, .11, line))*(.90 + .2*vn(q/sc*90.0));
      float trim = 1.0 - smoothstep(.150*rad, .165*rad, edge); vec3 key = mix(vec3(.86, .40, .25), vec3(.085, .055, .130), pow(near, .6))*(.80 + .3*hs(vec2(floor(an*5.7), k)))*(.68 + .32*smoothstep(.03, .10, min(fract(an*5.7), 1.0 - fract(an*5.7))));
      stone = mix(stone, key, trim*step(.001, d)*.85); stone += vec3(.95, .38, .14)*exp(-edge/(.016*sc))*(1.0 - .60*near);     // the light on the inner edge
      c = mix(c, stone, cover(-edge, px*1.4));
    }
    if (i > 0 && i < 5) {                                                                                                  // a lantern under every arch
      float sw = .16*sin(t*(1.25 - .13*k) + k*1.9); vec2 o = q - vec2(0.0, rad - .05), v = rot(-sw)*o, l = v + vec2(0.0, .055*sc); float z = .0125*sc, fl = .86 + .10*sin(t*7.0 + k*3.0) + .08*vn(vec2(t*5.0, k));
      c = mix(c, vec3(.045, .030, .060), max(ydStroke(v, vec2(0), vec2(0, -.045*sc), .0011*sc), ydBox(l, vec2(.74, 1.0)*z, .2*z)));
      c = mix(c, vec3(2.3, 1.20, .42)*fl, ydBox(l, vec2(.50, .72)*z, .25*z)); c += vec3(1.0, .46, .14)*fl*(.26*ydHalo(l, 3.0*z) + .05*ydHalo(l, 8.0*z));
    }
  }
  float st = (-q.y - .128)*21.0;                                                                                          // the steps
  if (st > 0.0) {
    float n = floor(st), w = .172 + n*.047, tread = fract(st), a = cover(abs(q.x) - w, px*1.4), warm = exp(-pow(q.x/(.05 + .021*n), 2.0));
    vec3 sc = mix(vec3(.42, .19, .17), vec3(.045, .032, .080), sat(n/11.0))*(tread < .36 ? 1.55 : .82)*(.88 + .24*vn(vec2(q.x*46.0, n*7.0 + tread*3.0)));
    sc += vec3(1.5, .70, .26)*warm*(tread < .36 ? .95 : .20)*exp(-n*.12)*(.80 + .35*vn(vec2(q.x*60.0, n*3.0 + t*.9)));
    c = mix(c, sc, a);
  }
  for (int i = 0; i < 16; i++) { vec4 h = hs4(vec2(float(i), 71.0)); vec2 o = vec2((h.x - .5)*.9 + .05*sin(t*.23 + h.z*9.0), fract(h.y + t*.011*(.5 + h.w))*.9 - .42); c += vec3(1.0, .62, .30)*.60*ydHalo(q - o, .0022 + .0016*h.w)*(.5 + .5*sin(t*.9 + h.z*20.0)); }
  gl_FragColor = vec4(ydFinish(c, p), 1.0);
}
