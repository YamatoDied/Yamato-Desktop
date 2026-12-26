// CRYSTALS: the inside of a geode. Every facet is a small mirror with its own tilt; a light wanders round, so facets flash up one after another and go dark again.
void main(){
  vec2 uv = (gl_FragCoord.xy - .5*R)/R.y, p = uv*4.3 + vec2(T*.018, T*.008), i = floor(p), f = fract(p); float d1 = 9.0, d2 = 9.0; vec2 cell = i, at = vec2(0);
  for (int y = -1; y <= 1; y++) for (int x = -1; x <= 1; x++) {
    vec2 g = vec2(float(x), float(y)); vec4 h = hs4(i + g); vec2 r = g + .5 + .40*sin(T*.13*(.4 + h.zw) + h.xy*TAU) - f; float d = dot(r, r);
    if (d < d1) { d2 = d1; d1 = d; cell = i + g; at = r; } else if (d < d2) d2 = d;
  }
  float edge = sqrt(d2) - sqrt(d1); vec4 h = hs4(cell + 40.0), k = hs4(cell + 91.0);
  float a = atan(at.y, at.x) + h.w*TAU, side = floor(a/TAU*(4.0 + floor(k.x*3.0))); vec4 s = hs4(cell*7.0 + side + 5.0);   // each stone is cut into four to six faces
  vec3 n = normalize(vec3((s.xy - .5)*1.7 + (h.xy - .5)*.6, 1.0)), L = normalize(vec3(1.15*cos(T*.31), .9*sin(T*.23), .85)), V = vec3(0, 0, 1);
  float dif = sat(dot(n, L)), sp = pow(sat(dot(reflect(-L, n), V)), 26.0), glow = smoothstep(1.35, .1, length(uv - .62*L.xy));
  vec3 col = mix(vec3(.05, .10, .55), vec3(.46, .08, .72), smoothstep(.15, .6, h.x)); col = mix(col, vec3(.95, .16, .55), smoothstep(.62, .92, h.x)); col = mix(col, vec3(.05, .62, .85), step(.86, k.y)*.8);
  vec3 c = col*(.07 + 1.25*pow(dif, 2.4)*(.35 + .65*glow))*(1.0 - .45*sqrt(d1)) + mix(col, vec3(1.0), .72)*sp*1.5*(.35 + glow);
  c += col*.35*pow(sat(1.0 - sqrt(d1)*1.5), 3.0)*(.5 + .5*sin(T*.5 + h.z*TAU));                                              // light deep in the stone
  float seam = 1.0 - smoothstep(.0, .035, edge); c = mix(c, c*.25, 1.0 - smoothstep(.03, .10, edge)); c += mix(col, vec3(.8, .9, 1.0), .6)*seam*(.12 + .75*glow*dif)*(1.0 + A.y*1.6);
  c *= 1.0 - .34*smoothstep(.4, 1.15, length(uv)); c += grain()*.007;
  gl_FragColor = vec4(max(c, 0.0), 1.0);
}
