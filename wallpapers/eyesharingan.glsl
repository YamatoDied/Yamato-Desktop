#base eye
// SHARINGAN: three commas on a ring. They whirl after every blink and come to rest
#define UCHIHA
#define MARK
float mark(vec2 q, float r){ return min(tomoe(fold(q, 3.0), .60, .135), r - .165); }
vec3 irisc(vec2 q, vec2 qs, float r, float e, vec3 c){ return c*(1.0 - .55*fill(abs(r - .60) - .011, e)); }
#define IRISC
