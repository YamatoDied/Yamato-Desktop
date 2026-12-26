#base eye
// SASUKE'S RINNEGAN: the ripples with six commas on them; they whirl after a blink. Black hair over the brow
#define ANIME
#define GLOW vec3(.20, .03, .42)
#define RIM 0.0
#define FIB 0.0
#define SPIN .5
#define IDLE .035
#define UP .255
#define LO .185
vec3 rings(float r, float e, vec3 c){ float w = abs(fract(r/.27 + .5) - .5)*.27; c *= .88 + .22*sin(r*7.0 - T*1.3); return c*(1.0 - .93*fill(w - .017, e)); }
#define MARK
float mark(vec2 q, float r){ return min(r - .10, min(tomoe(fold(q, 3.0), .54, .078), tomoe(fold(-q, 3.0), .81, .088))); }
#define IRISC
vec3 irisc(vec2 q, vec2 qs, float r, float e, vec3 c){ return rings(r, e, vec3(.58, .36, 1.0)*(.66 + .20*smoothstep(1.0, .1, r))); }
#define WHITEC
vec3 whitec(vec2 p, vec2 q, float r, float s, vec3 c){ under = .42; return rings(r, EQ, vec3(.54, .36, .95)*(.24 + .44*smoothstep(1.05, .2, abs(s)))); }
#define OVERC
vec3 overc(vec2 p, vec2 gaze, float open, float in1, vec3 c){
  for (int i = 0; i < 4; i++){ float n = float(i), y = .5 - p.y, end = .50 - .07*n, x = .20 + .19*n - (.30 - .05*n)*y*y*1.3 + .008*sin(T*.6 + n + y*3.0), w = (.070 - .008*n)*(1.0 - smoothstep(.0, end, y))*step(y, end), a = p.x - x;
    if (abs(a) < w){ float h = vn(vec2(a*170.0, y*3.0 + n*7.0)); c = vec3(.22, .22, .42)*smoothstep(.55, .88, h)*(.30 + .70*smoothstep(-1.0, .6, a/w)); under = .22; } }
  return c;
}
