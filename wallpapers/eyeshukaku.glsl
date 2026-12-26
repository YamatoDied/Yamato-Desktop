#base eye
// SHUKAKU: a black star of four points and four dots in the gold of the desert
#define ANIME
#define IRIS vec3(1.0, .66, .10)
#define DEEP vec3(.95, .56, .06)
#define GLOW vec3(.32, .17, .01)
#define FIB .30
#define RIM .08
#define MARK
float mark(vec2 q, float r){ vec2 a = abs(q); float s = .58*.58, d = 1.0 - length(a - vec2(.80))/.8246; vec2 f = fold(rot(PI*.25)*q, 4.0); return min(max(d*.8, max(a.x, a.y) - .62), length(f - vec2(.67, 0.0)) - .062); }
#define IRISC
vec3 irisc(vec2 q, vec2 qs, float r, float e, vec3 c){ return c*(1.0 - .45*fill(abs(r - .80) - .010, e)); }
#define OUTC
vec3 outc(vec2 q, vec2 d, float r, float f, vec3 c){ vec2 g = q*22.0 + vec2(T*1.2, sin(T*.4 + q.x*3.0)*.8), i = floor(g); vec4 h = hs4(i + 60.0); float s = smoothstep(.42, .05, length(fract(g) - .3 - .4*h.xy))*step(.72 + .25*min(f, 1.0), h.z); return c + vec3(1.0, .62, .18)*s*exp(-f*2.0)*.60; }
