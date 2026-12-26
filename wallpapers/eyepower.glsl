#base eye
// POWER: the eye of a fiend, a cross where the pupil should be
#define ANIME
#define IRIS vec3(1.20, .74, .06)
#define DEEP vec3(1.20, .34, .03)
#define GLOW vec3(.28, .10, .01)
#define FIB .35
#define RIM .085
#define MARK
float mark(vec2 q, float r){ vec2 a = abs(q); float m = min(a.x, a.y), l = max(a.x, a.y); return min(max(m - .105*(1.0 - .45*l/.62), l - .62), abs(r - .62) - .026); }
