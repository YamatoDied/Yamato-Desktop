#base eye
// SHISUI: a throwing star with four points. Green light of his Susanoo
#define UCHIHA
#define SPIN 1.5
#define MARK
float mark(vec2 q, float r){ vec2 a = q; float k = TAU/4.0, t = atan(q.y, q.x); t -= k*floor(t/k); vec2 f = r*vec2(cos(t), sin(t)); const vec2 A = vec2(.93, 0.0), B = vec2(.390, .165), C = vec2(0.0, .93);
  float d = t < .40 ? side(f, A, B) : side(f, B, C) - .020*sin(3.14*sat((f.y - .165)/.76)); return min(max(d, .225 - r), r - .085); }
#define SKINC
vec3 skinc(vec2 p, float d, bool above, float s, vec3 c){ float f = fbmN(vec2(p.x*4.0, p.y*2.2 - T*.50) + 8.0, 4), h = smoothstep(.31 + d*.60, .67 + d*.60, f + .10*A.y); return c + mix(vec3(.01, .40, .17), vec3(.55, 1.0, .75), h*h)*h*.58*smoothstep(.03, .13, d)*smoothstep(-.16, .12, p.y); }
