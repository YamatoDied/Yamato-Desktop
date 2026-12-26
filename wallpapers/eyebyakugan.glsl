#base eye
// BYAKUGAN: a pale eye without a pupil; the veins at the temple swell with every beat of the heart
#define ANIME
#define IRIS vec3(.74, .72, .90)
#define DEEP vec3(.42, .40, .56)
#define GLOW vec3(.10, .10, .17)
#define FIB .30
#define RIM .035
#define WHITE vec3(.80, .82, .92)
#define UP .295
#define LO .215
#define MARK
float mark(vec2 q, float r){ return 9.0; }
#define IRISC
vec3 irisc(vec2 q, vec2 qs, float r, float e, vec3 c){ under = .50; return c*1.10*(1.0 - .30*fill(abs(r - .36) - .016, e*2.0))*(1.0 - .10*fill(r - .36, e*2.0)); }
#define PLACE
vec4 place(vec2 p){ return vec4(-.200, .0, .86, 0.0); }
#define SKINC
vec3 skinc(vec2 p, float d, bool above, float s, vec3 c){
  float beat = .72 + .28*pow(.5 + .5*sin(T*4.2), 4.0) + .4*A.y, v = 0.0;
  for (int i = 0; i < 6; i++){ float n = float(i), a = -.80 + .32*n; vec2 o = vec2(.64 - .050*abs(n - 2.5), .050 + .058*(n - 2.5)), k = rot(-a)*(p - o); float len = .50 + .12*hsf(n + 3.0), t = k.x/len;
    if (t > 0.0 && t < 1.0){ float w = (.0225*(1.0 - .72*t))*beat, y = k.y - .085*(vn(vec2(k.x*8.0, n*5.0)) - .5)*smoothstep(0.0, .30, t), y2 = k.x > .15 ? y - (k.x - .15)*(hsf(n + 20.0) > .5 ? .42 : -.42) : 9.0; float g = min(abs(y)/w, abs(y2)/(w*.70));
      v = max(v, (1.0 - smoothstep(.0, 2.2, g))); } }
  float h = smoothstep(.28, .90, v), t0 = exp(-length((p - vec2(.92, .02))*vec2(1.0, .85))*2.7); c += vec3(.55, .58, .80)*t0*.50*(.75 + .4*vn(p*vec2(13.0, 21.0))); return c*(1.0 - .85*smoothstep(.0, .25, v)*(1.0 - h)) + vec3(.62, .62, .86)*h*(.12 + 1.0*t0)*(.45 + .55*lamp1);
}
