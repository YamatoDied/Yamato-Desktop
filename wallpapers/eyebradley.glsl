#base eye
// KING BRADLEY: the ultimate eye. The dragon that bites its tail, a star with six points in it
#define ANIME
#define IRIS vec3(.24, .012, .014)
#define DEEP vec3(.13, .004, .006)
#define GLOW vec3(.42, .015, .018)
#define FIB .40
#define RIM .05
#define MARK
float mark(vec2 q, float r){ return 9.0; }
#define IRISTOP
vec3 iristop(vec2 q, vec2 qs, float r, float e, vec3 c){
  float star = 9.0; for (int i = 0; i < 6; i++){ float a = PI/6.0 + PI/3.0*float(i); star = min(star, abs(dot(q, vec2(cos(a), sin(a))) - .205)); } star = max(star - .024, r - .425);
  float a = atan(q.y, q.x)/TAU - .42, t = fract(-a), w = mix(.098, .030, smoothstep(.25, .97, t)), body = abs(r - .665) - w; if (t > .985) body = max(body, .02);   // from the head all the way around to the thin tail
  vec2 h = rot(-.42*TAU)*q - vec2(.665, .0); float head = max(length(h*vec2(1.0, .72)) - .118, -tri(h, vec2(.0, .012), vec2(-.055, .17), vec2(.055, .17))), eye1 = length(h - vec2(.045, -.01)) - .020;
  vec2 f = rot(TAU/40.0)*q; f = fold(f, 20.0); float crest = t < .36 && t > .03 ? max(abs(f.y + .55*(f.x - .74)) - .048*(1.0 - (f.x - .74)/.17), .72 - f.x) : 9.0, d = min(min(star, body), min(max(head, -eye1), crest)), m = fill(d, e*1.5), pulse = .92 + .08*sin(T*1.7) + .5*tap;
  under = mix(under, .75, m); return c + (vec3(1.25, .045, .045)*m + vec3(.75, .02, .02)*.36*exp(-max(d, 0.0)*15.0))*pulse;
}
