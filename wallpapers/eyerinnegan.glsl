#base eye
// RINNEGAN: ripples on still water. The rings run over the whole eye, a wave goes through them
#define ANIME
#define IRIS vec3(.66, .56, .92)
#define GLOW vec3(.13, .08, .30)
#define RIM 0.0
#define FIB 0.0
#define UP .285
#define LO .205
vec3 rings(float r, float e, vec3 c){ float w = abs(fract(r/.285 + .5 + hold/TAU) - .5)*.285; c *= .82 + .30*sin(r*7.0 - T*1.3); c *= 1.0 - .93*fill(w - .024, e); return c; }
#define MARK
float mark(vec2 q, float r){ return r - .095; }
#define IRISC
vec3 irisc(vec2 q, vec2 qs, float r, float e, vec3 c){ return rings(r, e, vec3(.66, .56, .92)*(.62 + .20*smoothstep(1.0, .1, r))); }
#define WHITEC
vec3 whitec(vec2 p, vec2 q, float r, float s, vec3 c){ under = .42; return rings(r, EQ, vec3(.62, .54, .88)*(.24 + .42*smoothstep(1.05, .2, abs(s)))); }
