// CRYSTALS: a field of glass facets (cells of a Voronoi pattern) that slowly slide and turn; every facet has its own colour between blue and
// magenta and its own brightness, the seams between them are thin bright lines (brighter than white: they glow). The music makes the seams flash.
void main(){
  vec2 uv = (gl_FragCoord.xy - .5*R)/R.y; vec2 p = uv*5.0 + vec2(T*.03, T*.012) + (M - .5)*.4;
  vec2 i = floor(p), f = fract(p); float d1 = 8.0, d2 = 8.0; vec2 cell = i;
  for (int y = -1; y <= 1; y++) for (int x = -1; x <= 1; x++) {
    vec2 g = vec2(float(x), float(y)); vec4 h = hs4(i + g);
    vec2 o = .5 + .42*sin(T*.25*(.4 + h.zw) + h.xy*TAU), r = g + o - f; float d = dot(r, r);
    if (d < d1) { d2 = d1; d1 = d; cell = i + g; } else if (d < d2) d2 = d;
  }
  float edge = sqrt(d2) - sqrt(d1); vec4 hc = hs4(cell + 40.0);
  vec3 col = mix(vec3(.08, .18, .62), vec3(.9, .24, .7), hc.x)*(.3 + .55*hc.y);
  col += vec3(.2, .3, .6)*.2*(1.0 - sqrt(d1))*hc.z;                          // a facet is lighter at its heart
  vec3 c = col + vec3(.55, .75, 1.0)*(1.0 - smoothstep(.0, .05, edge))*(1.0 + A.y*1.8);
  c *= .85 + .15*smoothstep(1.3, .2, length(uv));
  c += grain()*.007;
  gl_FragColor = vec4(max(c, 0.0), 1.0);
}
