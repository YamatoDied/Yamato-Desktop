#base eye
// THE SHARINGAN AWAKENS: with every blink one step further: a dark eye, one comma, two, three, then the pinwheel
#define UCHIHA
#define BLINK 7.0
#define MARK
float mark(vec2 q, float r){
  float n = mod(blinks, 5.0), d = r - (n > 3.5 ? .10 : .165);
  if (n > .5 && n < 1.5) d = min(d, tomoe(q, .60, .135));
  else if (n > 1.5 && n < 2.5) d = min(d, tomoe(fold(q, 2.0), .60, .135));
  else if (n > 2.5 && n < 3.5) d = min(d, tomoe(fold(q, 3.0), .60, .135));
  else if (n > 3.5) d = max(fan(q, 3.0, 1.15*r, mix(1.05, .05, pow(smoothstep(.12, .97, r), .55))), .13 - r);
  return d;
}
#define IRISC
vec3 irisc(vec2 q, vec2 qs, float r, float e, vec3 c){ float n = mod(blinks, 5.0); if (n < .5) return vec3(luma(c)*1.1)*vec3(.62, .62, .72); return n > 3.5 ? c : c*(1.0 - .55*fill(abs(r - .60) - .011, e)); }
#define SKINC
vec3 skinc(vec2 p, float d, bool above, float s, vec3 c){ return mod(blinks, 5.0) < .5 ? vec3(luma(c)) : c + vec3(.9, .02, .03)*exp(-since*2.2)*exp(-d*5.0); }
