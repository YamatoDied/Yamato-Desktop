#base eye
// AQUA HOSHINO: the black star of revenge in a deep blue sky
#define ANIME
#define IRIS vec3(.10, .46, 1.05)
#define DEEP vec3(.03, .10, .36)
#define GLOW vec3(.03, .12, .30)
#define FIB .30
#define RIM .07
#define STAR(q) vec2 f = fold(q.yx, 6.0); float l = mod(floor((atan(q.x, q.y) + TAU/12.0)/(TAU/6.0)) + 6.0, 3.0) < .5 ? .80 : .60, d = abs(f.y) - .170*pow(max(1.0 - f.x/l, 0.0), 1.6);
#define MARK
float mark(vec2 q, float r){ STAR(q) return d; }
#define IRISC
vec3 irisc(vec2 q, vec2 qs, float r, float e, vec3 c){ vec2 g = q*9.0, i = floor(g); vec4 h = hs4(i + 70.0); float s = smoothstep(.20, .0, length(fract(g) - .25 - .5*h.xy))*step(.60, h.z)*(.5 + .5*sin(T*(1.0 + 2.0*h.w) + h.x*20.0)); STAR(q) return c*(.45 + .95*fbmN(q*3.0 + 4.0, 3)) + vec3(.7, 1.0, 1.3)*s*.8 + vec3(.35, .75, 1.25)*exp(-max(d, 0.0)*26.0)*.75; }
