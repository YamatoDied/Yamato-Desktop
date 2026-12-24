// DOT PULSE: a matrix of round dots like a Nothing phone. The music stands as bars in the middle and spreads up and down; a dot at the top
// of a bar lights only as much as the bar reaches into it, so the bars rise smoothly. Lit dots are a little brighter than white (a soft glow),
// the red dot in the middle beats with the bass. Silence: a slow wave runs through the dots. The dots near the cursor light up.
void main(){
  float cell = floor(max(14.0, R.y/46.0)); vec2 g = gl_FragCoord.xy/cell, id = floor(g), f = (fract(g) - .5)*cell;
  vec2 cells = floor(R/cell), mid = floor(cells*.5), c01 = (id + .5)/cells;
  float xm = abs(id.x - mid.x)/max(mid.x, 1.0);                                  // 0 in the middle, 1 at the edges
  float v = mix(spec(xm), spec(min(xm + 1.0/16.0, 1.0)), .5), quiet = 1.0 - smoothstep(.02, .08, A.x);
  float wave = .5 + .5*sin(c01.x*8.0 - T*1.1 + sin(c01.y*4.0 + T*.45)*1.6);
  float hgt = mix(v*.95 + A.y*.08, wave*.22 + .05, quiet)*mid.y;                 // the bar height in dots
  float yy = abs(id.y - mid.y);
  float on = sat(hgt - yy + .5);
  vec2 md = (M - c01)*vec2(R.x/R.y, 1.0); float near = exp(-dot(md, md)*80.0);
  float lit = max(on, near*.8);
  float r = cell*mix(.17, .34, lit), d = length(f);
  float a = cover(d - r, 1.0);
  vec3 col = mix(vec3(.075), vec3(1.25), lit) + vec3(.4)*on*smoothstep(mid.y*.5, mid.y, yy);   // the tops of high bars flash
  if (id == mid) { r = cell*(.36 + A.y*.1); a = cover(d - r, 1.0); col = vec3(1.0, .12, .12)*(1.2 + A.y*1.5); }
  gl_FragColor = vec4(col*a, 1.0);
}
