#base eye
// INDRA: an endless spiral, it draws you in
#define UCHIHA
#define IDLE .55
#define SPIN 0.0
#define GLOW vec3(.42, .010, .14)
#define MARK
float mark(vec2 q, float r){ float k = .235, s = r/k - atan(q.y, q.x)/TAU, d = abs(fract(s) - .5)*k; return min(d - .034 - .012*r, r - .07); }
