#base eye
// A TIRED EYE: three in the morning, a heavy lid, red threads, deep shadows below; it nearly falls asleep
#define IRIS vec3(.42, .62, .95)
#define DEEP vec3(.62, .74, .95)
#define WHITE vec3(.90, .80, .80)
#define GLOW vec3(.0)
#define UP .275
#define LO .200
#define TILT -.020
#define REST (.66 + .08*sin(T*.23) - .28*smoothstep(.90, 1.0, sin(T*.19)))
#define BLINK 5.4
#define PUPR .25
#define WHITEC
vec3 whitec(vec2 p, vec2 q, float r, float s, vec3 c){ float a = atan(q.y, q.x), v = abs(vn(vec2(a*7.0, r*2.4)) - .5), v2 = abs(vn(vec2(a*16.0 + 5.0, r*4.0)) - .5), k = (smoothstep(.055, .0, v) + .6*smoothstep(.045, .0, v2))*smoothstep(1.02, 1.7, r); return mix(c, vec3(.85, .06, .08)*(.35 + luma(c)), sat(k)*.85); }
#define SKINC
vec3 skinc(vec2 p, float d, bool above, float s, vec3 c){
  if (above) return c*.9; float bow = max(1.0 - s*s, 0.0), bag = .115*pow(bow, .7), t = d/max(bag, .01), m = smoothstep(1.35, .55, t)*step(abs(s), 1.0); c += vec3(.34, .22, .52)*m*.26*(.75 + .4*vn(p*40.0));
  float f = d - bag; c *= 1.0 - .75*exp(-pow(f/.009, 2.0)); c += vec3(.60, .55, .85)*exp(-pow((f + .020)/.012, 2.0))*.30*bow; float f2 = d - bag*1.45; return c + vec3(.45, .42, .66)*exp(-pow((f2 + .012)/.012, 2.0))*.13*bow;
}
