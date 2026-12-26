#base eye
// THE TITAN: a green light deep in the skull, bare muscle runs around it
#define LASH 0.0
#define IRIS vec3(.24, 1.25, .66)
#define DEEP vec3(.12, .80, .40)
#define GLOW vec3(.02, .34, .16)
#define FIB .60
#define UP .230
#define LO .165
#define TILT .100
#define LINE .055
#define PUPR .16
#define WHITE vec3(.34, .56, .44)
#define SKINC
vec3 skinc(vec2 p, float d, bool above, float s, vec3 c){
  vec2 k = p*vec2(.62, 1.08); float r = length(k) + .018*sin(atan(k.y, k.x)*5.0 + 1.0), a = atan(k.y, k.x), band = r*13.0 + .55*vn(vec2(a*2.0, 3.0)), id = floor(band), f = fract(band), thread = vn(vec2(a*2.2 + id*3.7, r*150.0)), thin = vn(vec2(a*5.0 + id, r*330.0));
  float body = pow(max(4.0*f*(1.0 - f), 0.0), .55)*(.60 + .45*hsf(id + 5.0)), l = body*(.42 + .75*thread)*(.80 + .35*thin), side1 = .55 + .55*smoothstep(-.4, .5, p.y - .25*p.x); under = .30;
  return (mix(vec3(.62, .05, .04), vec3(1.10, .62, .46), smoothstep(.50, .95, l))*l*side1*exp(-max(d - .08, 0.0)*1.5) + vec3(.9, .75, .62)*.22*smoothstep(.72, .80, vn(vec2(a*3.0 + 9.0, r*24.0)))*body)*smoothstep(.040, .15, d) + GLOW*exp(-d*9.0)*1.1;
}
