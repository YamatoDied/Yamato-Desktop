// BOKEH: city lights far out of focus, as a good lens draws them: soft full discs with a quiet brighter rim, near ones big and dim, far ones small and bright.
// They drift past at different speeds and glow one after another; the music makes them breathe.
void main(){
  vec2 uv = (gl_FragCoord.xy - .5*R)/R.y; float t = T, px = pxl();
  vec3 c = mix(vec3(.050, .018, .050), vec3(.008, .012, .045), smoothstep(-.5, .35, uv.y));
  c += vec3(.95, .42, .14)*.16*exp(-pow((uv.y + .42)/.20, 2.0))*(.6 + .8*fbm3(vec2(uv.x*2.0 + t*.02, 3.0))) + vec3(.10, .16, .48)*.22*fbm3(uv*1.6 + vec2(t*.015, 9.0));
  for (int l = 0; l < 4; l++) {                                               // far to near
    float fl = float(l), cell = .10 + fl*.105, r0 = .020 + fl*.036; vec2 q = uv + vec2(t*.0065*(fl + 1.0), .012*sin(t*.10 + fl*2.0)), g = q/cell, id0 = floor(g);
    float street = l < 2 ? smoothstep(.34, -.10, uv.y) : 1.0; if (street <= 0.0) continue;
    for (int k = 0; k < 9; k++) {
      vec2 id = id0 + vec2(k % 3, k / 3) - 1.0; vec4 h = hs4(id + fl*57.0), w = hs4(id*3.0 + fl*11.0 + 5.0); if (h.x > .46 - fl*.05) continue;
      float r = r0*(.70 + .55*h.y); vec2 o = (id + .5 + (h.zw - .5)*.75)*cell + vec2(sin(t*.16*(.5 + h.z) + h.w*20.0), cos(t*.13*(.5 + h.w) + h.z*20.0))*cell*.10, d = q - o; float len = length(d); if (len > r*1.3) continue;
      vec3 col = w.x < .46 ? vec3(1.0, .56, .20) : w.x < .64 ? vec3(1.0, .26, .30) : w.x < .84 ? vec3(.22, .58, 1.0) : vec3(1.0, .86, .72);
      float soft = max(px*1.5, r*(.05 + .05*fl)), a = 1.0 - smoothstep(r - soft, r + soft*.6, len), cat = 1.0 - smoothstep(r - soft, r + soft, length(d + uv*r*.30));
      float b = mix(1.55, .20, sqrt(fl/3.0))*(1.0 + spec(h.z)*1.4)*(.62 + .38*sin(t*(.35 + .5*w.y) + h.x*30.0));
      c += col*b*a*mix(1.0, cat, .85)*(.80 + .32*smoothstep(r*.62, r*.96, len))*street;
    }
  }
  c *= 1.0 - .30*smoothstep(.35, 1.1, length(uv)); c += grain()*.009;
  gl_FragColor = vec4(max(c, 0.0), 1.0);
}
