#base eye
// A SCRATCHED EYE: four claws went over it. The wounds glow with every beat
#define IRIS vec3(.80, .86, .98)
#define DEEP vec3(.42, .46, .56)
#define GLOW vec3(.05, .0, .004)
#define PUPR .28
#define OVERC
vec3 overc(vec2 p, vec2 gaze, float open, float in1, vec3 c){
  float beat = .70 + .30*pow(.5 + .5*sin(T*3.2), 3.0) + .5*A.y;
  for (int i = 0; i < 4; i++){ float n = float(i); vec2 a = vec2(.02 + .165*n, .43 - .03*n*n*.6), b = vec2(-.36 + .165*n, -.36 + .05*abs(n - 1.0)); float k = cut(p, a, b, .045, .0235 - .002*n, n);
    c *= smoothstep(.9, 1.9, k)*.65 + .35; if (k < 1.0){ float deep = smoothstep(1.0, .25, k); c = mix(vec3(1.0, .30, .28)*.55, vec3(.22, .0, .008) + vec3(1.25, .03, .05)*smoothstep(.55, .0, k)*beat, deep); under = .5; } }
  for (int i = 0; i < 3; i++){ float n = float(i), t = fract(T*.10 + n*.37), x = -.335 + .165*n + .004; float y0 = -.355, len = .12*smoothstep(0.0, .5, t), w = .0052*(1.0 - smoothstep(.75, 1.0, t)); vec2 k = p - vec2(x, y0 - len); float d = min(max(abs(p.x - x) - w*.7, max(p.y - y0 - .02, y0 - len - p.y)), length(k) - w*1.7); if (d < 0.0){ c = vec3(.95, .03, .05); under = .6; } }
  return c;
}
