#base eye
// ITACHI: a pinwheel of three bent blades. A deep line runs down from his eye
#define UCHIHA
#define UP .235
#define LO .175
#define TILT .050
#define PEAK -.04
#define MARK
float mark(vec2 q, float r){ return max(fan(q, 3.0, 1.15*r, mix(1.05, .05, pow(smoothstep(.12, .97, r), .55))), .135 - r); }
#define SKINC
vec3 skinc(vec2 p, float d, bool above, float s, vec3 c){
  if (above) return c; float k = -.150 + .10*(p.x + .62)*(p.x + .62) - .46*(p.x + .62), t = smoothstep(-.60, -.48, p.x)*(1.0 - smoothstep(-.24, -.06, p.x));
  float l = (p.y - k)/.015; return c*(1.0 - .92*t*exp(-l*l)) + vec3(.66, .50, .56)*t*exp(-pow(l + 1.7, 2.0));
}
