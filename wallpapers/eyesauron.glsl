#base eye
// THE EYE OF SAURON: a slit in a wheel of fire, wide awake, it does not blink
#define STILL
#define LASH 0.0
#define IRIS vec3(1.3, .52, .06)
#define DEEP vec3(1.3, .78, .20)
#define GLOW vec3(.55, .13, .01)
#define FIB .5
#define RIM 0.0
#define W .66
#define UP .250
#define LO .250
#define TILT 0.0
#define PEAK 0.0
#define UPOW .92
#define LPOW .92
#define LINE 0.0
#define BLINK 14000.0
float fire(vec2 p, float sp){ float a = atan(p.y, p.x), r = length(p); return fbmN(vec2(cos(a), sin(a))*3.2*(.6 + r) - vec2(0.0, T*sp) + vec2(r*2.0 - T*sp*.8, 5.0), 5); }
#define MARK
float mark(vec2 q, float r){ float b = 5.2 - .13 - .07*near; return max(length(q - vec2(b, 0.0)), length(q + vec2(b, 0.0))) - 5.2; }
vec3 burn(float f){ return mix(vec3(.55, .03, .0), vec3(1.3, .46, .04), smoothstep(.25, .60, f)) + vec3(.45, .55, .30)*smoothstep(.58, .80, f); }
#define IRISC
vec3 irisc(vec2 q, vec2 qs, float r, float e, vec3 c){ under = .5; float f = hold == 0.0 ? fire(q*.55, .35) : mix(fire(q*.55, .35), fire(upright*.55, .35), smoothstep(.62, .98, r)); return burn(f + .16*(1.0 - r))*(.10 + .85*smoothstep(.02, .30, abs(upright.x)))*(.55 + .45*smoothstep(1.0, .3, r)); }
#define WHITEC
vec3 whitec(vec2 p, vec2 q, float r, float s, vec3 c){ under = .45; return burn(fire(q*.55, .35) - .02 - .20*(r - 1.0))*.62*exp(-(r - 1.0)*1.15)*smoothstep(1.0, .45, abs(s)); }
#define SKINC
vec3 skinc(vec2 p, float d, bool above, float s, vec3 c){ float a = atan(p.y*1.3, p.x), f = fire(p*vec2(1.0, 1.35), .60) + .18*A.y, tongue = vn(vec2(a*11.0 + 1.6*vn(p*6.0 - vec2(0.0, T*.9)), d*3.0 - T*1.1)), h = f*.55 + tongue*.55 - d*3.6; under = .12; return burn(h*.95)*smoothstep(.26, .72, h)*.72*smoothstep(.0, .03, d) + GLOW*exp(-d*7.0)*.22; }
