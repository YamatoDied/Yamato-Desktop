// Helpers for the core's own scenes. Comes after HEAD of app/gl2.js (R T M D A S N, h11 h21 vn fbm fbm3 spec sunH) and before the scene.
// The scenes draw light in screen units, brighter than 1 where it should glow: the core adds the glow (bloom) and bends the bright light to white.
#define PI 3.14159265
#define TAU 6.28318531

uint ydPcg(uint v){ uint s = v*747796405u + 2891336453u; uint w = ((s >> ((s >> 28u) + 4u)) ^ s)*277803737u; return (w >> 22u) ^ w; }
// good random numbers for a grid cell (no sine: the same on every card)
vec4 hs4(vec2 p){ uvec2 q = uvec2(ivec2(floor(p)) + 65536); uint a = ydPcg(q.x + ydPcg(q.y)), b = ydPcg(a), c = ydPcg(b), d = ydPcg(c); return vec4(a, b, c, d)*(1.0/4294967295.0); }
float hs(vec2 p){ return hs4(p).x; }
float hsf(float x){ return float(ydPcg(uint(int(floor(x)) + 65536)))*(1.0/4294967295.0); }

// smooth noise in 3D: two reads of the noise picture
float vn3(vec3 p){ float z = floor(p.z), f = fract(p.z); f = f*f*(3.0 - 2.0*f); vec2 o = vec2(37.0, 17.0); return mix(vn(p.xy + z*o), vn(p.xy + (z + 1.0)*o), f); }
float fbmN(vec2 p, int n){ float v = 0.0, a = .5, s = 0.0; mat2 r = mat2(.8, .6, -.6, .8); for (int i = 0; i < n; i++){ v += a*vn(p); s += a; p = r*p*2.03 + 3.1; a *= .5; } return v/s; }
float ridgedN(vec2 p, int n){ float v = 0.0, a = .5, s = 0.0, w = 1.0; mat2 r = mat2(.8, .6, -.6, .8); for (int i = 0; i < n; i++){ float k = 1.0 - abs(vn(p)*2.0 - 1.0); k *= k; v += a*k*w; w = clamp(k*1.6, 0.0, 1.0); s += a; p = r*p*2.07 + 1.7; a *= .5; } return v/s; }

float sat(float x){ return clamp(x, 0.0, 1.0); }
float pxl(){ return 1.0/R.y; }                                   // one screen pixel in "screen height" units
float cover(float d, float w){ return clamp(.5 - d/w, 0.0, 1.0); }   // how much of a pixel lies inside an edge at distance d (w = one pixel)
float luma(vec3 c){ return dot(c, vec3(.2126, .7152, .0722)); }
float grain(){ return hs(gl_FragCoord.xy + floor(T*24.0)*vec2(17.0, 59.0)) - .5; }   // film grain, a new pattern 24 times a second
float ggx(float nh, float r){ float a = r*r, d = nh*nh*(a*a - 1.0) + 1.0; return a*a/(PI*d*d); }
float schlick(float c, float f0){ return f0 + (1.0 - f0)*pow(1.0 - sat(c), 5.0); }
mat2 rot(float a){ float c = cos(a), s = sin(a); return mat2(c, s, -s, c); }

// STARS: soft round points of different size, colour and brightness. q: position in PIXELS (may be moved for depth), cell: pixels per cell,
// keep: the share of cells that hold a star. Bright stars are drawn brighter than white: the glow makes them shine.
vec3 starField(vec2 q, float cell, float keep, float bright){
  cell *= R.y/1080.0;
  vec2 g = q/cell, i = floor(g); vec4 h = hs4(i + 17.0);
  if (h.x > keep) return vec3(0);
  vec2 o = (.35 + .3*h.yz)*cell; float d = length(q - i*cell - o);
  float mag = pow(h.w, 5.0), size = (.55 + mag*1.05)*R.y/1080.0;
  float tw = .7 + .3*sin(T*(.8 + h.y*2.6) + h.z*40.0);
  vec3 col = mix(vec3(.66, .78, 1.0), vec3(1.0, .80, .58), h.y*h.y); col = mix(vec3(1.0), col, .35 + .6*h.z);
  return col*exp(-d*d/(size*size))*(.28 + 3.2*mag)*tw*bright;
}

// Primitives in units of the screen height. Keep the pixel footprint at thumbnail size.
float ydDisk(vec2 p, float r){ return cover(length(p)-r,1.4*pxl()); }
float ydBox(vec2 p, vec2 halfSize, float r){
    vec2 q = abs(p)-halfSize+r;
    return cover(length(max(q,0.))+min(max(q.x,q.y),0.)-r,1.35*pxl());
}
float ydStroke(vec2 p, vec2 a, vec2 b, float r){
    vec2 v=b-a, d=p-a;
    return cover(length(d-v*sat(dot(v,d)/max(dot(v,v),1e-7)))-r,1.25*pxl());
}
float ydHalo(vec2 p, float size){ return exp(-dot(p,p)/(size*size)); }
float ydWave(float s, float r){ return exp(-abs(s)/r); }
vec3 ydFinish(vec3 color, vec2 p){
    float v = 1. - .13*smoothstep(.18,1.25,length(p));
    return max(vec3(0.), color*v + (hs(gl_FragCoord.xy)-.5)*.017);
}
float ydPines(vec2 p, float density, float seed){
    float id=floor(p.x*density);
    vec2 q=vec2(fract(p.x*density)-.5,p.y*density);
    float h=1.1+hsf(id+seed)*2.5, k=sat(q.y/h);
    float w=(1.-k)*(.23+.24*fract(k*6.+.2*hsf(id)));
    return cover(max(q.y-h,abs(q.x)-w),pxl()*density);
}
float ydBird(vec2 p, float wing){
    p.x=abs(p.x);
    float a=ydStroke(p,vec2(0),vec2(.45,.24*wing+.2),.07);
    return max(a,ydStroke(p,vec2(.45,.24*wing+.2),vec2(1.,.27*wing+.12),.04));
}
