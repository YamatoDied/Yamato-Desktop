// Shared uniform declarations and noise/audio/solar helpers for all Yamato Desktop 2.0 OpenGL 3.3 scenes.
uniform vec2 R; uniform float T; uniform vec2 M; uniform float D; uniform vec4 A; uniform sampler2D S; uniform sampler2D N;
uniform vec3 G1; uniform vec3 G2; uniform vec4 GQ; uniform vec3 TAP;   // TAP: x how strongly a click still works, 0..1, y all clicks together (Scenes.Tap), z how far a held button has turned the iris (Scenes.Turn); GQ: x tint amount, y saturation, z brightness, w zoom (density)
vec4 ydFC;

float h11(float p){ return fract(sin(p*127.1)*43758.5453); }
float h21(vec2 p){ p = fract(p*vec2(123.34, 456.21)); p += dot(p, p+45.32); return fract(p.x*p.y); }
float vn(vec2 p){
  vec2 i = floor(p), f = fract(p); f = f*f*(3.0 - 2.0*f);
  vec4 c = texture(N, (i + .5)/256.0);
  return mix(mix(c.x, c.y, f.x), mix(c.z, c.w, f.x), f.y);
}
float fbm(vec2 p){ float v = 0.0, a = .5; mat2 r = mat2(.8, .6, -.6, .8); for(int i = 0; i < 5; i++){ v += a*vn(p); p = r*p*2.03 + 3.1; a *= .5; } return v; }
float fbm3(vec2 p){ float v = 0.0, a = .5; mat2 r = mat2(.8, .6, -.6, .8); for(int i = 0; i < 3; i++){ v += a*vn(p); p = r*p*2.03 + 3.1; a *= .5; } return v*1.107; }
float spec(float x){ return texture(S, vec2(clamp(x, 0.0, 1.0)*.9375 + .03125, .5)).r; }
float sunH(){ return -cos(D*6.28318); }
