#base eye
// THE EYES OF A GOD OF DEATH: they see how long you have. The number over the eye runs down
#define ANIME
#define IRIS vec3(1.25, .06, .08)
#define DEEP vec3(1.15, .30, .10)
#define GLOW vec3(.62, .012, .03)
#define FIB .35
#define RIM .05
#define PUPR .15
#define UP .255
#define LO .195
#define TILT .085
#define PLACE
vec4 place(vec2 p){ return vec4(0.0, -.085, .92, 0.0); }
#define IRISC
vec3 irisc(vec2 q, vec2 qs, float r, float e, vec3 c){ return c*(.70 + .45*sin(r*24.0 - T*2.4)) + vec3(1.2, .35, .15)*exp(-pow((r - .22)/.09, 2.0))*.8; }
#define OVERC
vec3 overc(vec2 p, vec2 gaze, float open, float in1, vec3 c){
  vec2 k = (P0 - vec2(-.315, .335))/vec2(.070, .110); int i = int(floor(k.x)); if (k.x < 0.0 || i > 8 || k.y < 0.0 || k.y > 1.0) return c;
  int left = 840759431 - int(T*10.0), n = 0; for (int z = 0; z < 9; z++) { if (z == 8 - i) n = left % 10; left /= 10; } const int Z[10] = int[](26, 27, 48, 49, 50, 51, 52, 53, 54, 55);
  float m = sign57(Z[n], vec2(fract(k.x), 1.0 - k.y), .18), glow = .5 + .5*vn(P0*60.0 + T); under = mix(under, .8, m); return c + vec3(1.3, .08, .10)*m*(.75 + .35*glow);
}
