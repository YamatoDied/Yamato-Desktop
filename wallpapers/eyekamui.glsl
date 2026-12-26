#base eye
// KAKASHI: the blades of Kamui and the scar across the eye. It stays shut for a moment longer
#define UCHIHA
#define INK vec3(.70, .80, 1.0)
#define UP .245
#define LO .180
#define MARK
float mark(vec2 q, float r){ vec2 f = fold(q, 3.0); float t = along(q, 3.0); return max(min(abs(f.y) - .30*(1.0 - f.x/.97), abs(r - mix(.79, .62, t)) - .13*pow(1.0 - t, .75)), .175 - r); }
#define OVERC
vec3 overc(vec2 p, vec2 gaze, float open, float in1, vec3 c){
  float x = .085 + .035*sin(p.y*4.0 + .5) + .010*(vn(vec2(p.y*22.0, 4.0)) - .5), w = .024*(1.0 - smoothstep(.30, .47, abs(p.y + .02)))*(.75 + .5*vn(vec2(p.y*30.0, 9.0))), k = abs(p.x - x);
  if (in1 > 0.0 && open > .4) return c; if (w > .001 && k < w){ under = .35; return mix(vec3(.80, .62, .62), vec3(.20, .03, .05), smoothstep(.70, .15, k/w)); } return c*(w > .001 ? .35 + .65*smoothstep(w, w*2.1, k) : 1.0);
}
