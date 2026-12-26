// MESH GRADIENT: deep pools of colour drift and fold into each other like coloured silk under a lamp. The colours are averaged, never added, so they stay full.
void main(){
  vec2 p = (gl_FragCoord.xy - .5*R)/R.y, p0 = p; float t = T*.17;
  vec2 w = vec2(fbm3(p*1.05 + vec2(t*.55, 3.0)), fbm3(p*1.05 + vec2(7.0, -t*.45))) - .5; p += w*.95;
  vec2 u = vec2(fbm3(p*1.7 + vec2(-t*.3, 13.0)), fbm3(p*1.7 + vec2(17.0, t*.35))) - .5; p += u*.34;
  vec3 pal[6] = vec3[6](vec3(.16, .07, .62), vec3(.96, .10, .42), vec3(1.0, .40, .13), vec3(.02, .46, .86), vec3(.50, .10, .86), vec3(.03, .70, .66));
  vec3 c = vec3(.05, .03, .22)*.05; float s = .05;
  for (int i = 0; i < 6; i++) {
    float fi = float(i); vec4 h = hs4(vec2(fi, 3.0));
    vec2 q = vec2(cos(fi*1.047 + t*(.5 + .4*h.x))*.72, sin(fi*1.047*2.0 + t*(.45 + .4*h.y) + h.z*3.0)*.40);
    float d = length(p - q), k = exp(-d*d*(4.2 - A.y))*(.75 + .5*h.w); c += pal[i]*k; s += k;
  }
  c /= s;
  float f = fbm3(p*1.55 + vec2(-t*.5, t*.35) + 11.0), g = smoothstep(.22, .74, f);   // the folds: valleys nearly black, crests lit
  c *= .46 + .80*g; c += (c*.9 + .05)*pow(sat(1.0 - abs(f - .66)*9.0), 2.0)*.55;
  c *= 1.0 - .30*smoothstep(.4, 1.1, length(p0)); c += grain()*.007;
  gl_FragColor = vec4(max(c, 0.0), 1.0);
}
