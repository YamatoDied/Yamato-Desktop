#base eye
// ISSHIKI: a white-hot heart behind the spokes of a dark wheel
#define ANIME
#define IRIS vec3(1.25, .62, .04)
#define DEEP vec3(1.25, 1.0, .46)
#define GLOW vec3(.50, .20, .01)
#define FIB .18
#define RIM .10
#define SPIN .25
#define IDLE .02
#define MARK
float mark(vec2 q, float r){ vec2 f = fold(rot(TAU/16.0)*q, 8.0); return max(abs(f.y) - .145*f.x - .040, .40 - f.x); }
#define IRISC
vec3 irisc(vec2 q, vec2 qs, float r, float e, vec3 c){ under = .50; return c*.92 + vec3(1.3, .95, .42)*exp(-pow(r/.36, 2.0))*(.85 + .25*vn(q*7.0 - T*.5)); }
