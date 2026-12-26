#base eye
// KOKUSHIBO: the first of the upper moons. His rank stands in the gold, the white of the eye is blood
#define STILL
#define ANIME
#define IRIS vec3(1.20, .78, .08)
#define DEEP vec3(1.15, .50, .04)
#define GLOW vec3(.42, .03, .01)
#define WHITE vec3(1.0, .035, .04)
#define WLIGHT 1.35
#define FIB .35
#define RIM .06
#define MARK
float mark(vec2 q, float r){ if (r > .90) return 9.0; vec2 u = (q - vec2(0.0, -.02))/.56; float d = 9.0; d = min(d, brush(u, vec2(-0.8, 0.64), vec2(0.82, 0.7), 0.085, 0.075)); d = min(d, brush(u, vec2(0, 1), vec2(0, 0.3), 0.095, 0.08)); d = min(d, brush(u, vec2(-0.48, 0.28), vec2(0.5, 0.32), 0.08, 0.075)); d = min(d, brush(u, vec2(-0.82, 0.06), vec2(-0.88, -0.24), 0.09, 0.04)); d = min(d, brush(u, vec2(-0.82, 0.04), vec2(0.84, 0.08), 0.075, 0.08)); d = min(d, brush(u, vec2(0.84, 0.08), vec2(0.7, -0.22), 0.095, 0.025)); d = min(d, brush(u, vec2(0.44, -0.14), vec2(-0.28, -0.36), 0.04, 0.085)); d = min(d, brush(u, vec2(-0.34, -0.06), vec2(-0.34, -0.7), 0.095, 0.085)); d = min(d, brush(u, vec2(-0.34, -0.7), vec2(-0.16, -0.88), 0.085, 0.085)); d = min(d, brush(u, vec2(-0.16, -0.88), vec2(0.52, -0.87), 0.085, 0.09)); d = min(d, brush(u, vec2(0.52, -0.87), vec2(0.72, -0.76), 0.09, 0.08)); d = min(d, brush(u, vec2(0.72, -0.76), vec2(0.76, -0.5), 0.07, 0.02)); return d*.56; }
