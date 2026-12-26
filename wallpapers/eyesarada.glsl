#base eye
// SARADA: a dark sun with eight rays
#define UCHIHA
#define UP .300
#define LO .215
#define UPOW .50
#define MARK
float mark(vec2 q, float r){ vec2 f = fold(q, 8.0); return min(max(.545 - f.x, abs(f.y) - .215*(.91 - f.x)/.365), r - .20); }
