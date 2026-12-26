#base eye
// AKAZA: the third of the upper moons. The rank in the gold, the white of the eye is cracked ice
#define STILL
#define ANIME
#define IRIS vec3(1.20, .80, .10)
#define DEEP vec3(1.15, .56, .06)
#define GLOW vec3(.05, .16, .26)
#define WHITE vec3(.40, .78, 1.10)
#define WLIGHT 1.3
#define FIB .22
#define RIM .06
#define OUTC
vec3 outc(vec2 q, vec2 d, float r, float f, vec3 c){ vec2 g = q*vec2(2.6, 3.2) + 4.0, i = floor(g); float a = 9.0, b = 9.0; for (int y = -1; y <= 1; y++) for (int x = -1; x <= 1; x++){ vec2 o = vec2(x, y); vec4 h = hs4(i + o + 90.0); float l = length(o + h.xy - fract(g)); if (l < a){ b = a; a = l; } else b = min(b, l); } return c*(1.0 - .92*smoothstep(.10, .02, b - a)); }
#define MARK
float mark(vec2 q, float r){ if (r > .90) return 9.0; vec2 u = (q - vec2(0.0, -.02))/.60; float d = 9.0; d = min(d, brush(u, vec2(0.04, 1), vec2(-0.34, 0.58), 0.085, 0.05)); d = min(d, brush(u, vec2(-0.34, 0.58), vec2(0.38, 0.64), 0.05, 0.07)); d = min(d, brush(u, vec2(0.22, 0.84), vec2(0.5, 0.52), 0.04, 0.1)); d = min(d, brush(u, vec2(-0.92, 0.33), vec2(0.92, 0.39), 0.07, 0.08)); d = min(d, brush(u, vec2(0.02, 0.62), vec2(-0.22, 0.1), 0.085, 0.07)); d = min(d, brush(u, vec2(-0.22, 0.1), vec2(-0.94, -0.24), 0.07, 0.018)); d = min(d, brush(u, vec2(0.1, 0.36), vec2(0.44, 0.02), 0.05, 0.085)); d = min(d, brush(u, vec2(0.44, 0.02), vec2(0.98, -0.2), 0.085, 0.105)); d = min(d, brush(u, vec2(0.24, 0.08), vec2(-0.34, -0.22), 0.08, 0.02)); d = min(d, brush(u, vec2(0.38, -0.16), vec2(-0.42, -0.58), 0.085, 0.02)); d = min(d, brush(u, vec2(0.58, -0.42), vec2(-0.5, -0.98), 0.095, 0.02)); return d*.60; }
