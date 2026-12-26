#base eye
// THE SIX EYES OF GOJO: a sky caught in ice, white lashes; behind it the endless void
#define ANIME
#define IRIS vec3(.34, .84, 1.25)
#define DEEP vec3(.03, .30, 1.05)
#define GLOW vec3(.03, .20, .46)
#define INK vec3(.72, .88, 1.0)
#define FIB .20
#define RIM .05
#define UP .310
#define LO .225
#define PUPR .20
#define WHITE vec3(.80, .92, 1.0)
#define LASHC vec3(.20, .27, .34)
#define LASHN .046
#define LASH .150
#define LINE .020
#define IRISC
vec3 irisc(vec2 q, vec2 qs, float r, float e, vec3 c){
  float a = atan(q.y, q.x), n = floor(a/TAU*26.0), z = hsf(n + 40.0), f = abs(fract(a/TAU*26.0) - .5)*2.0, shard = smoothstep(.95, .55, f + .7*smoothstep(.55 + .35*z, .98, r))*smoothstep(.22 + .20*z, .50, r);
  float cloud = fbmN(q*2.4 + vec2(T*.02, 3.0), 4); return c*(.60 + .75*cloud) + vec3(.62, .92, 1.10)*(shard*.55*(.4 + z) + smoothstep(.52, .80, cloud)*.55);
}
#define SKINC
vec3 skinc(vec2 p, float d, bool above, float s, vec3 c){ vec2 g = p*46.0, i = floor(g); vec4 h = hs4(i + 50.0); float st = smoothstep(.20, .0, length(fract(g) - .2 - .6*h.xy))*step(.90, h.z)*(.5 + .5*sin(T*(1.0 + 2.0*h.w) + h.x*20.0)), f = fbmN(p*2.6 + vec2(T*.015, 0.0), 4); return c + (vec3(.75, .92, 1.0)*st*1.4 + vec3(.05, .16, .46)*smoothstep(.42, .80, f)*.65)*smoothstep(.10, .24, d); }
