// WAVES: seven sheets of coloured glass, one in front of the other, with soft wavy top edges. Every sheet throws a soft shadow on the one
// behind it, its top edge catches the light (a thin bright line), the colour goes deeper further down a sheet. The waves drift slowly,
// the music lifts each sheet by its own band, the mouse tilts them a little.
float edgeY(float x, float fi, float t){
  return .86 - fi*.105 + .055*sin(x*(1.05 + fi*.19) + t*(.11 + fi*.02) + fi*1.7) + .022*sin(x*2.4 - t*.08 + fi*2.3)
       + .01*sin(x*5.1 + t*.13 + fi) + spec(fi/7.0)*.03;
}
void main(){
  vec2 uv = gl_FragCoord.xy/R, m = M - .5; float asp = R.x/R.y, x = (uv.x - .5)*asp, px = pxl(), t = T;
  vec3 c = mix(vec3(.012, .012, .035), vec3(.05, .045, .12), uv.y);
  c += vec3(.25, .2, .6)*.12*exp(-length((uv - vec2(.7, .95))*vec2(asp, 1.0))*2.0);      // a faint light far behind
  for (int i = 0; i < 7; i++) {
    float fi = float(i), k = fi/6.0;
    float y = edgeY(x + m.x*.06*fi, fi, t) + m.y*.012*fi;
    float d = uv.y - y;                                                                  // > 0 above the edge
    c *= 1.0 - .45*exp(-max(d, 0.0)*34.0)*step(0.0, d);                                  // the shadow on the sheet behind
    float a = cover(d, px*1.2);
    if (a <= 0.0) continue;
    vec3 col = mix(vec3(.32, .22, .95), vec3(1.0, .35, .55), smoothstep(.0, .65, k));
    col = mix(col, vec3(1.0, .66, .42), smoothstep(.55, 1.0, k)*.7);
    float dep = sat(-d*2.2);
    vec3 sh = col*mix(.62, .12, pow(dep, .7))*(.55 + .25*k);
    float slope = (edgeY(x + .01, fi, t) - edgeY(x - .01, fi, t))/.02;
    sh += col*.18*sat(.5 - slope*.8)*exp(d*18.0);                                         // light on the parts of the edge facing up-left
    sh += mix(col, vec3(1.0), .55)*1.3*exp(-d*d/(px*px*2.2));                             // the bright rim (blooms a little)
    c = mix(c, sh, a);
  }
  c *= .88 + .12*smoothstep(1.2, .3, length(uv - .5));
  c += grain()*.008;
  gl_FragColor = vec4(max(c, 0.0), 1.0);
}
