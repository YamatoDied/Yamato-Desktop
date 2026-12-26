// STAR FLIGHT: hyperspace. Stars come out of the far centre, stretch into streaks and fly past; round them turn the coloured walls of a nebula.
void main(){
  vec2 uv = (gl_FragCoord.xy - .5*R)/R.y - vec2(.10, .04); float r = length(uv) + 1e-4, t = T; vec2 dir = uv/r;
  vec3 w = vec3(dir*1.5, log(r)*1.15 - t*.13);                               // noise on a cone: it has no seam and flies towards the eye
  float n = vn3(w)*.52 + vn3(w*2.1 + 4.0)*.30 + vn3(w*4.3 + 9.0)*.18, m = vn3(w*1.25 + 21.0);
  vec3 neb = mix(vec3(.06, .20, .85), vec3(.70, .10, .62), smoothstep(.32, .66, m)); neb = mix(neb, vec3(1.0, .42, .30), smoothstep(.66, .88, m)*.7);
  vec3 c = vec3(.004, .006, .020) + neb*pow(smoothstep(.34, .84, n), 1.6)*(.22 + .9*smoothstep(.04, .75, r));
  c *= 1.0 - .72*smoothstep(.50, .74, vn3(w*2.6 + 33.0));                      // dark dust in front of it
  c += vec3(.62, .74, 1.0)*(.95*exp(-r*r*160.0) + .30*exp(-r*7.0)) + vec3(.30, .24, .95)*.20*exp(-r*2.4);
  for (int i = 0; i < 8; i++) {
    float fi = float(i), z = fract(t*.075 + fi*.125), sc = 15.0*(1.0 - z) + .45;   // a plane of stars comes nearer: its cells grow
    vec2 q = uv*sc + vec2(fi*17.3 + 5.0, fi*9.1), id = floor(q); vec4 h = hs4(id + fi*41.0 + floor(t*.075 + fi*.125)*7.0);
    if (h.x > .62) continue;
    vec2 d = fract(q) - .5 - (h.yz - .5)*.36; float al = dot(d, dir), ac = dot(d, vec2(-dir.y, dir.x));
    float len = min(.31, .012 + .62*r*(.35 + z)), wd = sc*pxl()*(.75 + 1.1*h.w*h.w) + .0012, k = smoothstep(0.0, .22, z)*smoothstep(1.0, .93, z);
    float body = exp(-ac*ac/(wd*wd))*smoothstep(len, 0.0, abs(al));
    vec3 col = mix(vec3(.62, .76, 1.0), vec3(1.0, .82, .66), h.w*h.w);
    c += col*body*k*(.35 + 2.3*z)*(1.0 + A.y);
  }
  c *= 1.0 - .22*smoothstep(.5, 1.2, r); c += grain()*.006;
  gl_FragColor = vec4(max(c, 0.0), 1.0);
}
