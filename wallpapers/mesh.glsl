// MESH GRADIENT: soft pools of colour drift slowly and bend into each other, like the wallpaper of a phone. A slow noise folds the picture,
// the music makes the pools swell and glow a little brighter than white.
void main(){
  vec2 uv = gl_FragCoord.xy/R; float asp = R.x/R.y, t = T*.1;
  vec2 p = (uv - .5)*vec2(asp, 1.0);
  vec2 w = vec2(fbm3(p*1.4 + vec2(t, 0.0)), fbm3(p*1.4 + vec2(0.0, t) + 5.2)) - .5;
  p += w*.85 + (M - .5)*.06;                                                  // the folds; the cursor only leans the picture a little
  vec3 pal[5] = vec3[5](vec3(1.0, .28, .45), vec3(.35, .45, 1.0), vec3(.15, .85, .75), vec3(1.0, .7, .25), vec3(.65, .3, 1.0));
  vec3 c = vec3(.03, .03, .08);
  for (int i = 0; i < 5; i++) {
    float fi = float(i); vec4 h = hs4(vec2(fi, 3.0));
    vec2 q = vec2(sin(t*(.7 + h.x) + fi*1.9)*.62, cos(t*(.6 + h.y) + fi*2.4)*.34);
    float d = length(p - q), k = exp(-d*d*(2.4 - A.y*.5));
    c += pal[i]*k*(.9 + A.x*.6);
  }
  c = 1.0 - exp(-c*1.5);                                                      // soft shoulder: the pools never burn out flat
  c *= .86 + .14*smoothstep(1.3, .2, length(uv - .5)*1.6);
  c += grain()*.008;
  gl_FragColor = vec4(max(c, 0.0), 1.0);
}
