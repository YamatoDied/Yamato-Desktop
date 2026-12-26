#base eye
// THE EYE OF A GHOUL: black where it should be white, a red iris that burns, dark veins crawl out of it
#define ANIME
#define IRIS vec3(1.25, .03, .06)
#define DEEP vec3(.72, .0, .02)
#define GLOW vec3(.58, .008, .025)
#define FIB .45
#define RIM .05
#define PUPR .26
#define UP .300
#define LO .210
#define WHITEC
vec3 whitec(vec2 p, vec2 q, float r, float s, vec3 c){ float a = atan(q.y, q.x), v = abs(vn(vec2(a*6.0, r*2.6)) - .5), v2 = abs(vn(vec2(a*13.0 + 5.0, r*4.0)) - .5); under = .30; return vec3(.045, .010, .018) + vec3(1.0, .02, .04)*(exp(-(r - 1.0)*5.0)*.55 + (smoothstep(.050, .0, v) + .6*smoothstep(.045, .0, v2))*exp(-(r - 1.0)*1.3)*.70); }
#define SKINC
vec3 skinc(vec2 p, float d, bool above, float s, vec3 c){ float a = atan(p.y*1.7, p.x), u = a*4.2 + 1.5*vn(p*5.0) + .45*vn(p*15.0 + 7.0), id = floor(u), x = abs(fract(u) - .5)*(.10 + .22*length(p)), reach = .10 + .20*hsf(id + 3.0) + .02*sin(T*.5 + id), t = d/reach, w = .0105*(1.0 - t), k = t < 1.0 ? smoothstep(w, w*.35, x) : 0.0, e1 = t < 1.0 ? exp(-max(x - w*.6, 0.0)*150.0)*(1.0 - t) : 0.0; return c*(1.0 - .96*k) + vec3(.80, .01, .03)*e1*(1.0 - k)*.42; }
