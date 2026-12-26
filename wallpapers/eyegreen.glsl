#base eye
// THE EYE OF THE TERMINAL: green light, columns of signs fall behind it
#define IRIS vec3(.16, 1.15, .40)
#define DEEP vec3(.60, 1.15, .50)
#define GLOW vec3(.0, .11, .03)
#define INK vec3(.18, 1.0, .42)
#define WHITE vec3(.34, .92, .50)
#define SKINC
vec3 skinc(vec2 p, float d, bool above, float s, vec3 c){ float x = floor(P0.x*90.0), h = hsf(x + 200.0), y = fract(P0.y*.9 + T*(.05 + .11*h) + h*7.0), tail = pow(y, 5.0)*step(.35, hsf(x + 31.0)); return c + vec3(.10, .95, .32)*tail*.55*smoothstep(.05, .22, d) + vec3(.7, 1.1, .8)*smoothstep(.985, 1.0, y)*step(.35, hsf(x + 31.0))*.6*smoothstep(.05, .22, d); }
