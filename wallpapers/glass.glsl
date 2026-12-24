// COLOUR GLASS: a slow mesh gradient (the kind new phones ship with) and three wide ribbons of clear glass floating over it. A ribbon bends
// what lies behind it (more at its rounded edges, the colours split a little), a thin light runs along its edges, it throws a soft shadow.
// The cursor pushes the colours, the music warms them.
vec3 mesh(vec2 p, float t){
  vec2 m = (M - .5)*.35;
  float n1 = fbm3(p*.8 + vec2(t, -t*.7) + m), n2 = fbm3(p*1.15 - vec2(t*.8, t*.35) + n1*1.8), n3 = fbm3(p*1.6 + n2*2.1 + t*.6);
  vec3 c = mix(vec3(.02, .025, .14), vec3(.14, .40, 1.0), smoothstep(.2, .82, n1));
  c = mix(c, vec3(1.0, .26, .55), smoothstep(.40, .90, n2)*.92);
  c = mix(c, vec3(1.0, .68, .36), smoothstep(.56, .98, n3)*.6);
  c = mix(c, vec3(.55, .30, 1.0), smoothstep(.5, .9, n1*n2*1.9)*.35);
  return c;
}
// a ribbon: its middle line y = f(x), width w. Returns x: across the ribbon (-1..1), y: distance to its edge (screen heights)
vec2 ribbon(vec2 p, float k, float t){
  float y0 = (k - 1.0)*.36 + .12*sin(p.x*(.9 + k*.25) + t*.5 + k*2.1) + .06*sin(p.x*2.1 - t*.35 + k);
  float dy = .12*(.9 + k*.25)*cos(p.x*(.9 + k*.25) + t*.5 + k*2.1) + .06*2.1*cos(p.x*2.1 - t*.35 + k);
  float w = .085 + .02*sin(p.x*.7 + k*3.0 + t*.2);
  float d = (p.y - y0)/sqrt(1.0 + dy*dy);                   // distance across the ribbon, not just up
  return vec2(d/w, w - abs(d));
}
void main(){
  vec2 uv = gl_FragCoord.xy/R, p = (gl_FragCoord.xy - .5*R)/R.y; float t = T*.035, px = pxl();
  vec3 c = mesh(p, t);
  for (int i = 0; i < 3; i++) {
    float k = float(i);
    vec2 sh = ribbon(p + vec2(.012, .02), k, T*.05);          // the shadow under the ribbon, a little lower right
    c *= 1.0 - .22*smoothstep(-.05, .02, sh.y);
    vec2 r = ribbon(p, k, T*.05);
    float a = cover(-r.y, px);
    if (a <= 0.0) continue;
    float s = clamp(r.x, -1.0, 1.0), z = sqrt(max(1.0 - s*s, 0.0));
    vec3 n = normalize(vec3(0.0, s, z*1.4));                 // a rounded glass bar
    vec2 off = -n.y*vec2(.03, .16)*(1.0 + .5*(1.0 - z));
    vec3 g = mesh(p + off, t);
    float disp = (g.r - g.b) * .045; g.r += disp; g.b -= disp;
    g = g*1.12 + .015;                                       // clear glass: a little brighter than what is around
    vec3 L = normalize(vec3(-.3, .7, .65));
    float spec = pow(sat(dot(n, normalize(L + vec3(0, 0, 1)))), 70.0), fr = pow(1.0 - z, 3.0);
    g += vec3(1.0, .97, .93)*spec*(.35 + luma(g)) + vec3(.8, .85, 1.0)*fr*.22;
    g += vec3(1.0)*.12*exp(-r.y*r.y/(px*px*2.0));             // a thin bright edge
    c = mix(c, g, a);
  }
  c *= .8 + .2*smoothstep(1.25, .2, length(uv - .5));
  c *= 1.0 + A.x*.25;
  c += grain()*.014;
  gl_FragColor = vec4(max(c, 0.0), 1.0);
}
