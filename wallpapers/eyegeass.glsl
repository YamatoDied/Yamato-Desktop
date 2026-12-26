#base eye
// GEASS: the sign of the king burns on a violet eye. It flares now and then
#define STILL
#define ANIME
#define IRIS vec3(.78, .03, .42)
#define DEEP vec3(.16, .03, .42)
#define GLOW vec3(.40, .015, .22)
#define FIB .55
#define RIM .11
#define PUPR .27
#define IRISTOP
vec3 iristop(vec2 q, vec2 qs, float r, float e, vec3 c){
  vec2 a = vec2(abs(q.x), q.y); const vec2 A = vec2(.33, -.19), B = vec2(.29, -.55), C = vec2(.0, -.79);
  float wing = tri(a, A, vec2(.84, .22), vec2(.305, -.44)), body = max(max(-side(a, vec2(.0, -.27), A), -side(a, A, B)), -side(a, B, C)), d = min(wing, body);
  d = max(d, max(.130 - length(a - vec2(.0, -.43)), min(.060 - a.x, a.y + .43))); float m = fill(d, e*1.5), flare = 1.0 + 1.5*exp(-since*1.8) + .8*tap;
  under = mix(under, .85, m); return c*(1.0 - .60*exp(-max(d, 0.0)*8.0)) + vec3(1.35, .035, .18)*(m*1.0 + .50*exp(-max(d, 0.0)*12.0))*flare;
}
