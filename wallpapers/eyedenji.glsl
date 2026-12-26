#base eye
// DENJI: his brown eye, and around it the chain of the saw runs. A click pulls the cord
#define ANIME
#define IRIS vec3(1.05, .26, .05)
#define DEEP vec3(.52, .06, .015)
#define GLOW vec3(.60, .075, .010)
#define RIM .015
#define PUPR .27
#define IDLE .42
#define REV 16.0
#define IRISTOP
vec3 iristop(vec2 q, vec2 qs, float r, float e, vec3 c){
  const float n = 18.0; float a = atan(qs.y, qs.x)/TAU*n, i = floor(a), u = a - i - .5, len = TAU*.80/n; vec2 k = vec2(u*len, r - .765);
  c *= 1.0 - .96*smoothstep(.655, .690, r); c += vec3(1.1, .30, .05)*exp(-pow((r - .668)/.014, 2.0))*.8;
  vec2 b = abs(k) - vec2(len*.5 - .012, .034); float link = length(max(b, 0.0)) + min(max(b.x, b.y), 0.0) - .012, hole = length(vec2(abs(k.x) - len*.26, k.y)) - .019;
  float steel = fill(link, e*1.5)*(1.0 - fill(hole, e*1.5)); under = mix(under, .55, steel); c = mix(c, vec3(.80, .52, .36)*(.42 + .75*smoothstep(-.05, .05, k.y))*(mod(i, 2.0) < .5 ? 1.0 : .62), steel);
  float tooth = tri(k, vec2(-len*.52, .040), vec2(len*.40, .040), vec2(len*.50, .205)), m = fill(tooth, e*1.5); under = mix(under, .70, m); return mix(c, mix(vec3(.75, .30, .14), vec3(1.25, 1.0, .80), smoothstep(.06, .20, k.y)), m);
}
