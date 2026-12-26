#base eye
// RINNE SHARINGAN: the third eye on the forehead. It opens upright, red, with ripples and nine commas
#define LASH 0.0
#define UCHIHA
#define GLOW vec3(.75, .02, .035)
#define RIM 0.0
#define SPIN .667
#define UP .270
#define LO .270
#define TILT 0.0
#define PEAK 0.0
#define UPOW .86
#define LPOW .86
#define W .58
#define LINE .020
#define PLACE
vec4 place(vec2 p){ roll = PI*.5; return vec4(0.0, 0.0, .84, 0.0); }
vec3 rings(float r, float e, vec3 c){ float w = abs(fract(r/.27 + .5) - .5)*.27; c *= .88 + .25*sin(r*7.0 - T*1.6); return c*(1.0 - .93*fill(w - .017, e)); }
#define MARK
float mark(vec2 q, float r){ return min(min(r - .09, tomoe(fold(q, 3.0), .27, .050)), min(tomoe(fold(-q, 3.0), .54, .068), tomoe(fold(rot(.5)*q, 3.0), .81, .082))); }
#define IRISC
vec3 irisc(vec2 q, vec2 qs, float r, float e, vec3 c){ return rings(r, e, vec3(1.15, .05, .06)*(.70 + .25*smoothstep(1.0, .1, r))); }
#define WHITEC
vec3 whitec(vec2 p, vec2 q, float r, float s, vec3 c){ under = .42; return rings(r, EQ, vec3(1.0, .05, .06)*(.26 + .48*smoothstep(1.05, .2, abs(s)))); }
#define SKINC
vec3 skinc(vec2 p, float d, bool above, float s, vec3 c){ float a = atan(p.y, p.x), v = abs(vn(vec2(a*7.0, d*5.0 + 3.0)) - .5), k = smoothstep(.045, .0, v)*smoothstep(.02, .06, d)*exp(-d*7.0); return c*(1.0 - .8*k) + vec3(1.0, .05, .07)*k*.55*(.6 + .4*sin(T*1.7 - d*16.0)); }
