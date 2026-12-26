#base eye
// MADARA: three rings bound by dark bands, three bars to the edge. His black hair hangs over the eye
#define UCHIHA
#define GLOW vec3(.50, .012, .03)
#define UP .240
#define LO .165
#define TILT .085
#define MARK
float mark(vec2 q, float r){
  vec2 f = fold(q, 3.0), b = fold(-q, 3.0); float t = along(q, 3.0), o = length(f - vec2(.58, 0.0));
  float d = min(o - .235, abs(r - mix(.70, .60, t)) - mix(.120, .050, t)); d = min(d, max(abs(b.y) - .235, .62 - b.x)); return min(max(d, .150 - o), r - .185);
}
#define OVERC
vec3 overc(vec2 p, vec2 gaze, float open, float in1, vec3 c){
  for (int i = 0; i < 5; i++){ float n = float(i), y = .5 - p.y, x = -.30 - .17*n + .10*sin(n*2.3) + (.16 + .10*n)*y*y*1.6 + .010*sin(T*.6 + n + y*3.0), w = .050*(1.0 - .75*smoothstep(.1, 1.02 - .10*n, y))*step(y, 1.02 - .10*n), k = p.x - x;
    if (abs(k) < w){ float h = vn(vec2(k*190.0, y*3.0 + n*7.0)); c = vec3(.20, .24, .40)*smoothstep(.52, .86, h)*(.35 + .65*smoothstep(-1.0, .6, k/w)); under = .22; } }
  return c;
}
