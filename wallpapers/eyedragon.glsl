#base eye
// THE EYE OF A DRAGON: gold in green scales, the light of its fire runs over them
#define STILL
#define LASH 0.0
#define IRIS vec3(1.25, .36, .03)
#define DEEP vec3(1.25, .88, .12)
#define GLOW vec3(.26, .10, .0)
#define WHITE vec3(.44, .15, .03)
#define FIB .95
#define IRISR .44
#define RIM .07
#define W .67
#define UP .285
#define LO .205
#define UPOW .80
#define TILT .105
#define LINE .045
#define MARK
float mark(vec2 q, float r){ float w = .09 + .26*near, b = (.80*.80 - w*w)/(2.0*w); return max(length(q - vec2(b, 0.0)), length(q + vec2(b, 0.0))) - b - w; }
#define SKINC
vec3 skinc(vec2 p, float d, bool above, float s, vec3 c){
  float dirn = above ? 1.0 : -1.0; vec2 g = vec2(p.x + .10*p.y, (p.y*dirn + .30*p.x*p.x))*8.2; vec3 k3 = vec3(0.0); float row0 = ceil((g.y - .64)/.5); under = .36;
  for (int i = 0; i < 3; i++){ float row = row0 + float(i), sh = .5*mod(row, 2.0), col = floor(g.x - sh + .5); vec2 k = g - vec2(col + sh, row*.5); float t = length(k*vec2(1.0, .92))/.60;
    if (t < 1.0){ vec4 h = hs4(vec2(col, row) + (above ? 50.0 : 90.0)); float l = (.16 + .84*smoothstep(-.35, .55, k.y))*(.70 + .45*h.x)*smoothstep(1.0, .90, t); l *= 1.0 - .35*exp(-pow(k.x/.035, 2.0)); k3 = mix(vec3(.03, .42, .24), vec3(.36, .98, .46), sat(h.y*.6 + k.y*.6))*l + vec3(.8, 1.0, .75)*exp(-pow((t - .86)/.035, 2.0))*smoothstep(.1, .5, k.y)*.30; break; } }
  float lit = exp(-d*2.7); return k3*(lit*.95 + .035)*smoothstep(.045, .085, d) + vec3(1.0, .42, .05)*luma(k3)*(1.1*exp(-d*9.0) + .30*smoothstep(.6, 1.0, sin(p.x*3.0 + p.y*2.0 - T*.8))*lit);
}
