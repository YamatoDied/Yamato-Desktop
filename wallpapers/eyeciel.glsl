#base eye
// CIEL: the seal of his contract with the demon shines in the eye
#define ANIME
#define IRIS vec3(.24, .06, .50)
#define DEEP vec3(.14, .03, .34)
#define GLOW vec3(.30, .06, .55)
#define FIB .35
#define RIM .06
#define IDLE .06
#define SPIN .2
#define REV 2.0
#define MARK
float mark(vec2 q, float r){ return 9.0; }
#define IRISTOP
vec3 iristop(vec2 q, vec2 qs, float r, float e, vec3 c){
  float star = 9.0; for (int i = 0; i < 5; i++){ float a = PI*.5 + TAU/5.0*float(i); star = min(star, abs(dot(qs, vec2(cos(a), sin(a))) - .3090*.60)); } star = max(star - .017, r - .60);
  vec2 f = fold(qs, 18.0); float ring = min(abs(r - .615) - .020, abs(r - .735) - .015), t = (f.x - .765)/.165, ray = max(abs(f.y) - .060*pow(max(1.0 - t, 0.0), 1.4), max(-t, t - 1.0)*.165);
  vec2 g = fold(qs, 30.0); float runes = max(max(abs(r - .675) - .030, abs(g.y) - .012), .0), d = min(min(star, ring), min(ray, runes)), m = fill(d, e*1.5), pulse = .85 + .15*sin(T*1.3) + .5*tap;
  under = mix(under, .85, m); return c + (vec3(1.05, .72, 1.25)*m + vec3(.55, .14, 1.0)*.55*exp(-max(d, 0.0)*15.0))*pulse;
}
