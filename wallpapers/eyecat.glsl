#base eye
// THE EYE OF A CAT: a slit that opens wide when the cursor comes close
#define STILL
#define LASH 0.0
#define IRIS vec3(.62, 1.10, .16)
#define DEEP vec3(1.15, .72, .10)
#define GLOW vec3(.05, .09, .01)
#define INK vec3(1.0, .86, .66)
#define WHITE vec3(.30, .34, .16)
#define IRISR .47
#define RIM .06
#define W .66
#define UP .320
#define LO .265
#define UPOW .60
#define LPOW .62
#define TILT .085
#define LINE .034
#define MARK
float mark(vec2 q, float r){ float w = .10 + .42*near, b = (.80*.80 - w*w)/(2.0*w); return max(length(q - vec2(b, 0.0)), length(q + vec2(b, 0.0))) - b - w; }
#define SKINC
vec3 skinc(vec2 p, float d, bool above, float s, vec3 c){ vec2 k = p - vec2(-.35, -.05); float r = length(k), a = atan(k.y, k.x), h = vn(vec2(a*30.0 + 3.0*vn(p*6.0), r*6.0)), h2 = vn(vec2(a*75.0, r*11.0 + 4.0)), st = smoothstep(.45, .75, vn(vec2(a*5.0 + 2.0, r*3.0))); under = .16; return mix(vec3(.62, .46, .30), vec3(1.0, .88, .70), h2)*(.10 + .95*smoothstep(.36, .82, h*.62 + h2*.42))*(1.0 - .75*st)*(.58*exp(-d*4.2) + .05)*smoothstep(.035, .10, d); }
