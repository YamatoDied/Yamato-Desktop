// SILK: a sheet of silk lying in soft folds that slowly drift. Silk shines along its threads, so the highlight is a long soft streak
// across each fold (an anisotropic light, Kajiya-Kay), two colours of it like real dyed silk; deep folds get less light. The mouse is the lamp,
// the music makes the folds move a little faster.
const vec2 DIR = vec2(.876, .482);                                          // the folds run across this direction
float fold(vec2 p, float t){
  vec2 q = p + .22*vec2(sin(p.y*1.3 + t*.21), sin(p.x*.9 - t*.17));
  float u = dot(q, DIR), v = dot(q, vec2(-DIR.y, DIR.x));
  float h = sin(u*2.3 + sin(v*1.05 + t*.3)*1.4 + t*.24)*.55
          + sin(u*4.1 - v*.8 + t*.33 + 1.7)*.2
          + sin(u*7.7 + v*1.5 - t*.19 + 4.0)*.06;
  return h + (fbm3(q*.65 + t*.03) - .5)*.45;
}
void main(){
  vec2 uv = gl_FragCoord.xy/R, p = (gl_FragCoord.xy - .5*R)/R.y*2.1; float t = T*(.9 + A.y*.7), e = .004;
  float h = fold(p, t), hx = fold(p + vec2(e, 0.0), t) - h, hy = fold(p + vec2(0.0, e), t) - h;
  vec3 n = normalize(vec3(-hx/e*.45, -hy/e*.45, 1.0));
  vec3 L = normalize(vec3((M.x - .5)*1.6 - .45, (M.y - .5)*1.6 + .6, .55)), V = vec3(0.0, 0.0, 1.0), H = normalize(L + V);
  vec3 thr = normalize(vec3(-DIR.y, DIR.x, 0.0)); thr = normalize(thr - n*dot(n, thr));   // the threads run along the folds
  vec3 bit = cross(n, thr);
  // Ward's stretched highlight: wide along the threads, narrow across them -> long streaks over every fold
  float hn = max(dot(H, n), .05), ht = dot(H, thr), hb = dot(H, bit);
  float s1 = exp(-((ht*ht)/(.5*.5) + (hb*hb)/(.09*.09))/(hn*hn));
  float s2 = exp(-((ht*ht)/(.7*.7) + (hb*hb)/(.22*.22))/(hn*hn));
  float dif = sat(dot(n, L)*.7 + .3), ao = smoothstep(-1.1, .6, h);
  vec3 deep = vec3(.06, .004, .02), base = vec3(.55, .04, .17), warm = vec3(1.0, .45, .38);
  vec3 c = mix(deep, base, dif*ao) ;
  c = mix(c, base*1.25 + warm*.08, smoothstep(.3, 1.0, h)*.4*dif);
  c += vec3(1.0, .66, .64)*s1*1.5*ao + vec3(.95, .22, .42)*s2*.45*ao;                    // the long silky shine (bright ones bloom)
  c += vec3(.5, .2, .45)*pow(1.0 - n.z, 2.0)*.5;                                          // a cool sheen on the steep sides
  c *= .78 + .3*smoothstep(1.35, .25, length(uv - .5)*1.6);
  c += grain()*.006;
  gl_FragColor = vec4(max(c, 0.0), 1.0);
}
