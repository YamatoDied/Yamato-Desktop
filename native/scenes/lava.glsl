// LAVA LAMP: soft wax in warm liquid, lit by a lamp from below. The wax pools at the bottom, blobs rise, stretch, join and split and sink
// again. The wax lets the light through: thick parts glow from inside, the edges are deeper red, a soft round highlight shows its shape,
// the liquid around it is lit by it. A blob follows the cursor, the music makes the blobs swell.
void main(){
  vec2 uv = (gl_FragCoord.xy - .5*R)/R.y; float asp = R.x/R.y, t = T*.3, px = pxl();
  float f = 0.0; vec2 gr = vec2(0.0);
  for (int i = 0; i < 10; i++) {
    float fi = float(i); vec4 h = hs4(vec2(fi, 9.0));
    float ph = t*(.18 + h.y*.14) + h.z*TAU;
    vec2 c = vec2((h.x - .5)*asp*.8 + sin(t*.5 + fi*2.0)*.08, -cos(ph)*.55);
    float r = (.07 + h.w*.07)*(1.0 + A.y*.3)*(1.0 - .25*abs(sin(ph)));        // smaller while it travels, round when it rests
    vec2 d = (uv - c)*vec2(1.0, .85 + .2*abs(sin(ph)));                         // stretched up and down while it moves
    float d2 = dot(d, d) + 1e-4; f += r*r/d2; gr += -2.0*r*r*d/(d2*d2);
  }
  vec2 md = uv - (M - .5)*vec2(asp, 1.0); float md2 = dot(md, md) + 1e-4; f += .01/md2; gr += -.02*md/(md2*md2);
  float pool = exp((-.5 - uv.y + .02*sin(uv.x*6.0 + t))*10.0)*1.2, cap = exp((uv.y - .52)*14.0)*.7;   // wax resting at the bottom and the top
  f += pool + cap; gr.y += -10.0*pool + 14.0*cap;
  vec3 bg = mix(vec3(.18, .03, .12), vec3(.03, .01, .06), sat(uv.y + .5));
  bg += vec3(1.0, .45, .2)*.35*exp(-length(uv - vec2(0.0, -.62))*2.2);        // the bulb below
  float glow = smoothstep(.2, 1.0, f);
  vec3 c = bg + vec3(1.0, .3, .25)*.3*glow*glow;                              // the liquid lit by the wax
  float g = length(gr), a = cover((1.0 - f)/max(g, 1e-3), px*1.2);            // the edge with the exact pixel width
  if (a > 0.0) {
    vec3 n = normalize(vec3(-gr/max(f, 1.0)*.06, 1.0));
    float thick = 1.0 - exp(-(f - 1.0)*.35);
    vec3 wax = mix(vec3(.6, .03, .1), vec3(1.0, .3, .14), smoothstep(.0, .6, thick));
    wax = mix(wax, vec3(1.0, .62, .3)*1.3, smoothstep(.55, 1.0, thick)*.6);  // the heart glows brighter than white
    wax *= .75 + .35*sat(.5 - uv.y);                                           // lit from below
    float sp = pow(sat(dot(n, normalize(vec3(-.4, .5, 1.0)))), 40.0);
    vec3 w = wax + vec3(1.0, .9, .85)*sp*.9 + vec3(1.0, .4, .3)*pow(1.0 - n.z, 2.0)*.3;
    c = mix(c, w, a);
  }
  c *= .8 + .25*smoothstep(1.2, .2, length(uv*vec2(.8, 1.0)));
  c += grain()*.008;
  gl_FragColor = vec4(max(c, 0.0), 1.0);
}
