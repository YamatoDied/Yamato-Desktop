#base eye
// JOGAN: a cold white disc that glows by itself
#define ANIME
#define IRIS vec3(.56, .92, 1.10)
#define DEEP vec3(.46, .84, 1.05)
#define GLOW vec3(.05, .36, .62)
#define FIB .22
#define WHITE vec3(.10, .26, .46)
#define WLIGHT 1.5
#define RIM .05
#define MARK
float mark(vec2 q, float r){ return 9.0; }
#define IRISC
vec3 irisc(vec2 q, vec2 qs, float r, float e, vec3 c){ under = .50; float l = .62 + .70*luma(c); vec3 o = mix(vec3(.10, .40, .72), vec3(.62, .98, 1.12), smoothstep(1.02, .50, r))*l, i = mix(vec3(.70, 1.0, 1.12), vec3(.14, .46, .78), smoothstep(.0, .42, r))*(.70 + .35*vn(q*6.0 + T*.12)); return mix(o, i, fill(r - .42, e*2.0))*(1.0 - .60*fill(abs(r - .43) - .014, e*2.0)); }
