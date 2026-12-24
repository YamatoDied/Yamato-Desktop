// BOKEH: city lights far out of focus, as a real lens draws them: round discs with a brighter rim and a thin colour fringe, cut into
// "cat's eyes" towards the corners of the frame (the lens barrel hides a part), in four depths that drift apart when the mouse moves.
// The near ones are big and dim, the far ones small and bright (they bloom). The music makes each light breathe on its own band.
vec3 disc(vec2 p, vec2 c, float r, vec3 col, float px){
  vec2 d = p - c; float l = length(d);
  if (l > r*1.25) return vec3(0);
  vec2 ce = c*r*.22;                                                         // cat's eye: a second disc shifted to the middle
  float l2 = length(p - c + ce), soft = max(px*1.5, r*.04);
  float a = cover(l - r, soft)*cover(l2 - r*1.04, soft);
  float rim = smoothstep(r*.55, r, l);
  vec3 fr = vec3(cover(l - r*1.012, soft), 1.0, cover(l - r*.988, soft)); // red reaches a little further, blue a little less
  float tex = .93 + .07*vn(d/r*3.0 + c*20.0);                                // a faint pattern of the glass
  return col*a*fr*(.55 + .7*rim*rim)*tex;
}
void main(){
  vec2 uv = (gl_FragCoord.xy - .5*R)/R.y, m = M - .5; float asp = R.x/R.y, px = pxl(), t = T;
  vec3 c = mix(vec3(.012, .008, .03), vec3(.05, .022, .07), gl_FragCoord.y/R.y);
  c += vec3(.5, .2, .4)*.06*fbm3(uv*1.5 + t*.01) + vec3(.9, .45, .2)*.05*exp(-pow(uv.y + .55, 2.0)*5.0);
  for (int l = 3; l >= 0; l--) {                                            // far to near
    float fl = float(l), cell = .11 + fl*.09, r0 = .03 + fl*.04;
    vec2 q = uv + m*(.015 + fl*.05) + vec2(t*.004*(fl + 1.0), sin(t*.03 + fl)*.02);
    vec2 g = q/cell, id0 = floor(g);
    bool big = l >= 2; int nk = big ? 9 : 4;                                 // big discs reach over: the eight cells around; small ones: the nearest four
    for (int k = 0; k < nk; k++) {
      vec2 id = big ? id0 + vec2(k % 3, k / 3) - 1.0 : id0 + vec2(k & 1, k >> 1) - step(fract(g), vec2(.5));
      vec4 h = hs4(id + fl*57.0);
      if (h.x > .5) continue;
      float r = r0*(.6 + .6*h.y);
      vec2 cpos = (id + .5 + (h.zw - .5)*.6)*cell + vec2(sin(t*.07*(.5 + h.z) + h.w*20.0), cos(t*.06*(.5 + h.w) + h.z*20.0))*cell*.15;
      vec3 col = .55 + .45*cos(TAU*(h.w*.45 + vec3(0.0, .33, .67)));
      col = mix(col, vec3(1.0, .72, .42), .4 + .2*h.y);
      float b = mix(2.2, .35, fl/3.0)*(1.0 + spec(h.z)*1.5)*(.8 + .2*sin(t*.4 + h.x*30.0));
      c += disc(q, cpos, r, col*b, px)*(1.0 - fl*.08);
    }
  }
  c *= 1.0 - .35*length(uv*vec2(.8/asp*1.78, .8));
  c += grain()*.012;
  gl_FragColor = vec4(max(c, 0.0), 1.0);
}
