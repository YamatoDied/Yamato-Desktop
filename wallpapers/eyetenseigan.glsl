#base eye
// TENSEIGAN: a flower of light opens in the blue
#define ANIME
#define IRIS vec3(.05, .50, .80)
#define DEEP vec3(.02, .22, .42)
#define GLOW vec3(.02, .28, .46)
#define FIB .25
#define RIM .05
#define IDLE .05
#define SPIN .5
float petal(vec2 q, float n, float from, float to, float w){ vec2 f = fold(q, n); float t = (f.x - from)/(to - from); return t < 0.0 || t > 1.0 ? .2 : abs(f.y + .035*sin(t*5.0)) - w*pow(sin(3.1416*pow(t, .62)), .8); }
#define MARK
float mark(vec2 q, float r){ return 9.0; }
#define IRISTOP
vec3 iristop(vec2 q, vec2 qs, float r, float e, vec3 c){
  float a = petal(qs, 12.0, .20, .92, .105), b = petal(rot(TAU/24.0)*qs, 12.0, .28, .80, .075), m = max(fill(a, e*3.0), .75*fill(b, e*3.0)); under = mix(under, .60, m);
  c = mix(c, mix(vec3(1.05, 1.05, .72), vec3(.30, .88, 1.0), smoothstep(.35, .95, r))*(.80 + .4*vn(qs*9.0)), m); return mix(c, vec3(.02, .20, .30), fill(r - .19, e*2.0));
}
