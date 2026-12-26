#base eye
// SASUKE, ETERNAL: his star with the blades of his brother in it. The purple fire of Susanoo burns behind the eye
#define UCHIHA
#define GLOW vec3(.40, .010, .16)
#define MARK
float petals(vec2 q){ float o = 9.0, l = 9.0; for (int i = 0; i < 3; i++){ vec2 k = rot(float(i)*TAU/6.0)*q; float d = max(length(k - vec2(0, 1.10)), length(k + vec2(0, 1.10))) - 1.44; o = min(o, d); l = min(l, abs(d) - .016); } return min(-o, l); }
float mark(vec2 q, float r){ vec2 f = fold(q.yx, 3.0); return max(min(petals(q), abs(f.y) - .21*pow(max(1.0 - f.x/.76, 0.0), .80)), .135 - r); }
#define SKINC
vec3 skinc(vec2 p, float d, bool above, float s, vec3 c){
  float f = fbmN(vec2(p.x*4.0, p.y*2.2 - T*.55) + 3.0, 4), h = smoothstep(.30 + d*.60, .66 + d*.60, f + .10*A.y); return c + mix(vec3(.26, .03, .62), vec3(.85, .55, 1.0), h*h)*h*.70*smoothstep(.03, .13, d)*smoothstep(-.16, .12, p.y);
}
