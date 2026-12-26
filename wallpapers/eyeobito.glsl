#base eye
// OBITO: the orange mask, all its folds run into the one hole; the eye glows in it
#define LASH 0.0
#define UCHIHA
#define GLOW vec3(.60, .02, .01)
#define OWNLIDS
#define W .40
float upper(float s){ return .245*sqrt(max(1.0 - s*s, 0.0)); }
float lower(float s){ return -.215*sqrt(max(1.0 - s*s, 0.0)); }
#define LINE .012
#define IRISR .335
#define WHITE vec3(.62, .60, .62)
#define MARK
float mark(vec2 q, float r){ vec2 f = fold(q, 3.0); float t = along(q, 3.0); return max(min(abs(f.y) - .30*(1.0 - f.x/.97), abs(r - mix(.79, .62, t)) - .13*pow(1.0 - t, .75)), .175 - r); }
#define SKINC
vec3 skinc(vec2 p, float d, bool above, float s, vec3 c){
  float r = length(p*vec2(.62, 1.05)), a = atan(p.y*1.05, p.x*.62), w = a*7.0 + 5.2*log(r + .10), n = abs(fract(w/TAU*1.0) - .5)*2.0, l = .30 + .70*smoothstep(.02, .55, n); l *= 1.0 - .75*smoothstep(.16, .0, n);
  l *= smoothstep(.0, .11, d)*(.40 + .75*smoothstep(1.0, .25, length(p - vec2(-.25, .35)))); under = .30; return vec3(1.0, .30, .05)*l*.60 + vec3(.55, .02, .01)*exp(-d*13.0);
}
