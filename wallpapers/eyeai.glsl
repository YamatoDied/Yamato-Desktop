#base eye
// AI HOSHINO: the star in the eye of the idol
#define ANIME
#define IRIS vec3(.95, .20, .85)
#define DEEP vec3(.30, .05, .55)
#define GLOW vec3(.36, .06, .34)
#define FIB .30
#define RIM .07
#define MARK
float mark(vec2 q, float r){ return 9.0; }
#define IRISC
vec3 irisc(vec2 q, vec2 qs, float r, float e, vec3 c){ vec2 g = q*9.0, i = floor(g); vec4 h = hs4(i + 30.0); float s = smoothstep(.20, .0, length(fract(g) - .25 - .5*h.xy))*step(.66, h.z)*(.5 + .5*sin(T*(1.0 + 2.0*h.w) + h.x*20.0)); return c*(.55 + .75*fbmN(q*3.0 + 4.0, 3)) + vec3(1.2, .8, 1.3)*s*.8; }
#define IRISTOP
vec3 iristop(vec2 q, vec2 qs, float r, float e, vec3 c){ vec2 f = fold(q.yx, 6.0); float l = mod(floor((atan(q.x, q.y) + TAU/12.0)/(TAU/6.0)) + 6.0, 3.0) < .5 ? .72 : .54, d = abs(f.y) - .150*pow(max(1.0 - f.x/l, 0.0), 1.7), m = fill(d, e*2.0); under = mix(under, .9, m); return c*(1.0 - .5*exp(-max(d, 0.0)*9.0)) + (vec3(1.25, 1.05, 1.25)*m + vec3(1.0, .35, .95)*.45*exp(-max(d, 0.0)*14.0))*(1.0 + .4*tap); }
