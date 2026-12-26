#base eye
// DOMA: the second of the upper moons. All the colours of the rainbow and nothing behind them
#define STILL
#define ANIME
#define IRIS vec3(1.0)
#define DEEP vec3(.8)
#define GLOW vec3(.12, .14, .16)
#define FIB .15
#define RIM .06
#define IRISC
vec3 irisc(vec2 q, vec2 qs, float r, float e, vec3 c){ under = .46; vec2 k = rot(.16*sin(T*.23))*q + .16*(vn(q*2.6 + T*.05) - .5); vec3 h = mix(vec3(1.10, .74, .22), vec3(1.05, .30, .50), smoothstep(.45, -.45, k.y + .35*k.x)); h = mix(h, vec3(.22, .80, .78), smoothstep(-.15, .75, k.x + .30*k.y)); return h*(.50 + .62*luma(c)); }
#define MARK
float mark(vec2 q, float r){ if (r > .90) return 9.0; vec2 u = (q - vec2(0.0, -.02))/.58; float d = 9.0; d = min(d, brush(u, vec2(-0.9, 0.5), vec2(0.88, 0.6), 0.075, 0.08)); d = min(d, brush(u, vec2(-0.64, 0.16), vec2(-0.04, 0.2), 0.075, 0.07)); d = min(d, brush(u, vec2(-0.84, -0.5), vec2(0.12, -0.32), 0.08, 0.06)); d = min(d, brush(u, vec2(0.1, 1), vec2(0.22, 0.16), 0.09, 0.08)); d = min(d, brush(u, vec2(0.22, 0.16), vec2(0.52, -0.54), 0.08, 0.08)); d = min(d, brush(u, vec2(0.52, -0.54), vec2(0.84, -0.86), 0.08, 0.08)); d = min(d, brush(u, vec2(0.84, -0.86), vec2(0.92, -0.46), 0.075, 0.018)); d = min(d, brush(u, vec2(0.48, 0.98), vec2(0.74, 0.78), 0.04, 0.095)); return d*.58; }
