#base eye
// KURAMA: the fox behind the bars of the seal. The nearer you come, the wider the pupil
#define STILL
#define LASH 0.0
#define IRIS vec3(1.20, .20, .03)
#define DEEP vec3(1.15, .42, .06)
#define GLOW vec3(.42, .085, .005)
#define INK vec3(1.0, .42, .12)
#define FIB .55
#define RIM .03
#define UP .300
#define LO .195
#define TILT .125
#define UPOW .80
#define LINE .060
#define HARD 0.0
#define MARK
float mark(vec2 q, float r){ float b = 3.4 - .13 - .11*near; return max(length(q - vec2(b, 0.0)), length(q + vec2(b, 0.0))) - 3.4; }
#define WHITEC
vec3 whitec(vec2 p, vec2 q, float r, float s, vec3 c){ under = .40; return vec3(1.05, .17, .03)*(.20 + .62*smoothstep(1.0, .25, abs(s)))*(.75 + .45*vn(q*vec2(3.0, 9.0))); }
#define SKINC
vec3 skinc(vec2 p, float d, bool above, float s, vec3 c){ vec2 k = (p - vec2(-.25, 0.0))*vec2(.8, 1.0); float r = length(k), a = atan(k.y, k.x), h = vn(vec2(a*26.0 + 3.0*vn(p*5.0), r*5.0)), h2 = vn(vec2(a*60.0, r*9.0 + 4.0)); return vec3(1.0, .30, .05)*(.10 + .90*smoothstep(.35, .85, h*.65 + h2*.40))*(.62*exp(-d*5.0) + .10)*smoothstep(.04, .11, d); }
#define OVERC
vec3 overc(vec2 p, vec2 gaze, float open, float in1, vec3 c){
  float bx = fract(P0.x/.54) - .5, x = abs(bx)*.54, w = .040; c *= .45 + .55*smoothstep(w, w + .05, x);
  if (x < w){ float k = bx*.54/w; c = vec3(.20, .055, .02)*pow(max(1.0 - k*k, 0.0), .5)*(.30 + .5*vn(P0*vec2(90.0, 5.0))) + vec3(.80, .20, .02)*smoothstep(.70, 1.0, abs(k))*.35*exp(-abs(P0.y)*3.0); under = .30; }
  return c;
}
