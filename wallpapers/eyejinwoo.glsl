#base eye
// SUNG JINWOO: the monarch of shadows. The eye burns with a cold light and dark smoke of it rises over the lid
#define ANIME
#define IRIS vec3(.62, .60, 1.45)
#define DEEP vec3(.16, .10, .95)
#define GLOW vec3(.22, .16, .95)
#define WLIGHT 0.45
#define FIB .70
#define RIM .03
#define PUPR .17
#define IRISC
vec3 irisc(vec2 q, vec2 qs, float r, float e, vec3 c){ under = .46; return c*1.05 + vec3(.40, .62, 1.30)*exp(-pow((r - .20)/.13, 2.0))*(.75 + .25*sin(T*1.9)) + vec3(.25, .20, .80)*.35*fbmN(q*3.0 - vec2(0.0, T*.4), 3); }
#define OVERC
vec3 overc(vec2 p, vec2 gaze, float open, float in1, vec3 c){
  float n = fbmN(vec2(p.x*2.6 - T*.10 + .8*fbmN(p*3.0 + vec2(0.0, -T*.12), 3), p.y*2.2 - T*.20), 4);
  float f = in1 > 0.0 ? 0.0 : smoothstep(.36, .82, n)*exp(-pow((p.x - .30)/.52, 2.0) - pow((p.y - .32)/.20, 2.0));
  return c + mix(vec3(.10, .05, .52), vec3(.26, .30, .95), f)*f*(.85 + .5*tap);
}
