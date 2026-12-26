#base eye
// A GALAXY IN AN EYE: its arms turn around the black hole of the pupil
#define ANIME
#define IRIS vec3(.36, .30, 1.0)
#define DEEP vec3(1.0, .55, .85)
#define GLOW vec3(.11, .05, .30)
#define WHITE vec3(.075, .060, .16)
#define FIB 0.0
#define RIM .05
#define IRISR .43
#define UP .315
#define LO .235
#define IDLE -.05
#define PUPR .20
float stars(vec2 p, float dense){ vec2 g = p*dense, i = floor(g); vec4 h = hs4(i + 20.0); return smoothstep(.22, .0, length(fract(g) - .2 - .6*h.xy))*step(.80, h.z)*(.45 + .55*sin(T*(1.0 + 2.0*h.w) + h.x*20.0)); }
#define IRISC
vec3 irisc(vec2 q, vec2 qs, float r, float e, vec3 c){
  float a = atan(qs.y, qs.x), arm = .5 + .5*cos(2.0*(a - 3.4*log(r + .12))), cl = fbmN(qs*4.0 + 7.0, 4); arm = pow(arm, 1.6)*(.35 + 1.1*cl); under = .40;
  return mix(vec3(.05, .04, .20), mix(vec3(1.15, .60, .85), vec3(.32, .42, 1.20), smoothstep(.25, .85, r)), arm)*1.10 + vec3(1.1, .85, .70)*exp(-pow((r - .22)/.10, 2.0))*.9 + vec3(1.0)*stars(qs + 3.0, 16.0)*.9;
}
#define WHITEC
vec3 whitec(vec2 p, vec2 q, float r, float s, vec3 c){ float f = fbmN(p*5.0 + 2.0, 4); return vec3(.05, .035, .13) + vec3(.34, .14, .55)*smoothstep(.45, .8, f)*.8 + vec3(.9, .9, 1.1)*stars(p + 1.0, 42.0) + vec3(.22, .16, .60)*exp(-(r - 1.0)*4.0)*.6; }
