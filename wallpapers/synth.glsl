// NIGHT DRIVE: a road into a neon sunset. A striped sun brighter than white (it blooms) sinks behind two rows of mountains with glowing
// rims; the ground is a glowing grid that runs towards you, a road with dashed lines in the middle. Thin lines are drawn with the exact
// pixel width at every depth (no flicker far away). The mouse moves the view a little, the bass flashes the grid and speeds the drive.
float mtn(float x, float s, float a){ return (ridgedN(vec2(x*s + 3.0, s*7.0), 5) - .35)*a; }
void main(){
  vec2 uv = gl_FragCoord.xy/R, m = M - .5; float asp = R.x/R.y, px = pxl(), t = T;
  float hz = .4 + m.y*.02; vec2 p = vec2((uv.x - .5)*asp + m.x*.12, uv.y - hz);
  vec3 c;
  if (p.y > 0.0) {
    float y = p.y/(1.0 - hz);
    c = mix(vec3(1.0, .3, .45), vec3(.28, .06, .4), pow(sat(y*1.6), .6));
    c = mix(c, vec3(.02, .01, .07), smoothstep(.35, 1.0, y));
    c += starField(gl_FragCoord.xy, 7.0, .2, .8)*smoothstep(.3, .7, y);
    vec2 sp = p - vec2(m.x*.04, .2); float r = length(sp), R0 = .19 + A.y*.01;
    float bp = (sp.y + t*.006)*34.0, gap = sat((.04 - sp.y)/R0)*.75;          // the cuts get wider lower down and slowly sink
    float bands = cover(fract(bp) - gap, px*34.0)*step(.001, gap);
    float sun = cover(r - R0, px)*(1.0 - bands);
    vec3 sc = mix(vec3(1.0, .15, .5), vec3(1.0, .85, .3), sat(sp.y/R0*.55 + .5));
    c = mix(c, sc*2.4, sun);
    c += vec3(1.0, .3, .55)*.5*exp(-max(r - R0, 0.0)*5.5)*(1.0 - sun);
    for (int i = 1; i >= 0; i--) {
      float fi = float(i), x = p.x*(1.0 - fi*.25) + m.x*.05*(1.0 - fi);
      float h = .02 + fi*.03 + mtn(x, 1.6 + fi*1.1, .22 - fi*.07);
      float a = cover(p.y - h, px);
      vec3 mc = mix(vec3(.05, .01, .1), vec3(.12, .03, .2), fi);
      float rim = exp(-abs(p.y - h)/(px*1.4));
      c = mix(c, mc + vec3(.6, .2, .9)*.25*exp(-(h - p.y)*25.0)*(1.0 - fi*.5), a);
      c += vec3(1.0, .35, 1.0)*rim*(1.2 - fi*.6)*(1.0 + A.y);
    }
  } else {
    float z = .3/(-p.y + .0015), x = p.x*z, spd = t*(1.6 + A.y*2.5);
    vec2 gp = vec2(x, z + spd);
    vec2 fw = fwidth(gp);
    vec2 gl = abs(fract(gp) - .5);
    float lx = cover(.5 - gl.x - fw.x*.6, fw.x*.6 + 1e-4), lz = cover(.5 - gl.y - fw.y*.6, fw.y*.6 + 1e-4);
    float line = max(lx, lz), fade = exp(-z*.045);
    float road = step(abs(x), 1.2), shoulder = cover(abs(abs(x) - 1.2) - fw.x*.6, fw.x*.8 + 1e-4);
    float dash = cover(abs(x) - fw.x*.8, fw.x*.6 + 1e-4)*step(.5, fract((z + spd)*.25));
    c = vec3(.025, .0, .06);
    c = mix(c, vec3(.02, .015, .035), road);
    c += vec3(1.0, .18, .85)*line*(1.0 - road)*fade*(1.4 + A.x*2.0);
    c += vec3(.4, .9, 1.0)*shoulder*fade*1.8 + vec3(1.0, .85, .4)*dash*fade*1.5;
    c += vec3(1.0, .25, .6)*.3*exp(p.y*18.0);
    c += vec3(1.0, .5, .5)*.18*exp(-abs(x)*2.0)*exp(p.y*6.0)*road;          // the sun on the wet road
  }
  c += vec3(1.0, .4, .8)*.14*exp(-abs(uv.y - hz)*60.0);
  c += grain()*.01;
  gl_FragColor = vec4(max(c, 0.0), 1.0);
}
