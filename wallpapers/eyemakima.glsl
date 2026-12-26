#base eye
// MAKIMA: rings of gold within rings. A calm look that does not let go
#define ANIME
#define IRIS vec3(1.12, .66, .12)
#define DEEP vec3(1.10, .52, .10)
#define GLOW vec3(.10, .030, .010)
#define FIB .12
#define RIM .06
#define UP .265
#define LO .205
#define TILT .040
#define BLINK 16.0
#define MARK
float mark(vec2 q, float r){ return r - .135; }
#define IRISC
vec3 irisc(vec2 q, vec2 qs, float r, float e, vec3 c){ float w = r > .23 && r < .89 ? abs(fract((r - .34)/.22 + .5 + hold/TAU) - .5)*.22 : 1.0; return c*mix(vec3(1.0), vec3(.42, .10, .06), fill(w - .034, e*1.5)); }
#define OVERC
vec3 overc(vec2 p, vec2 gaze, float open, float in1, vec3 c){
  for (int i = 0; i < 5; i++){ float n = float(i), y = .5 - p.y, end = .98 - .17*n, x = -.66 + .10*n + (.05 + .13*n)*y*y + .008*sin(T*.6 + n + y*3.0), w = (.052 - .004*n)*(1.0 - smoothstep(.1, end, y))*step(y, end), a = p.x - x;
    if (abs(a) < w){ float h = vn(vec2(a*170.0, y*3.0 + n*7.0)); c = vec3(.92, .22, .16)*(.10 + smoothstep(.50, .88, h))*(.35 + .65*smoothstep(-1.0, .6, a/w)); under = .24; } }
  return c;
}
