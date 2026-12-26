#base eye
// SASUKE: three crossed petals, a star with six points. Purple light around it
#define UCHIHA
#define GLOW vec3(.42, .010, .10)
#define MARK
float petals(vec2 q){ float o = 9.0, l = 9.0; for (int i = 0; i < 3; i++){ vec2 k = rot(float(i)*TAU/6.0)*q; float d = max(length(k - vec2(0, 1.10)), length(k + vec2(0, 1.10))) - 1.44; o = min(o, d); l = min(l, abs(d) - .016); } return min(-o, l); }
float mark(vec2 q, float r){ return min(petals(q), r - .135); }
