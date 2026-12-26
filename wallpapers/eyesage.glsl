#base eye
// SAGE MODE: the golden eye of a toad with a level pupil, orange paint on the lids
#define STILL
#define ANIME
#define IRIS vec3(1.15, .80, .10)
#define DEEP vec3(1.05, .56, .03)
#define GLOW vec3(.10, .035, .0)
#define FIB .30
#define RIM .065
#define UP .300
#define LO .215
#define MARK
float mark(vec2 q, float r){ vec2 d = abs(q) - vec2(.44, .075); return length(max(d, 0.0)) + min(max(d.x, d.y), 0.0) - .055 - .03*near; }
#define SKINC
vec3 skinc(vec2 p, float d, bool above, float s, vec3 c){ float w = (above ? .060 + .055*smoothstep(-.5, .9, s) : .034 + .030*smoothstep(-.6, .9, s)), m = fill(d - w, .004)*(1.0 - smoothstep(1.10, 1.22, abs(s))); under = .3; return mix(c, vec3(1.0, .27, .02)*(.62 - .30*d/w)*(.85 + .3*vn(p*60.0)), m); }
