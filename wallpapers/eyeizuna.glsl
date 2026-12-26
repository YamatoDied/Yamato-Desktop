#base eye
// IZUNA: a dark disc with three bars
#define UCHIHA
#define UP .262
#define MARK
float mark(vec2 q, float r){ vec2 f = fold(q.yx, 3.0); return max(min(r - .60, max(abs(f.y) - .215, -f.x)), .125 - r); }
