// LIQUID CHROME: a slowly flowing surface of liquid metal in a photo studio. It mirrors the studio: long soft light boxes (brighter than
// white, they bloom), a violet and a blue wall; the edges of the swells show thin oily colours (thin film). The cursor swirls the metal,
// the music makes it flow faster and the lights brighter.
float field(vec2 p, vec2 q, float t){
  vec2 r = vec2(fbm3(p + 3.0*q + vec2(1.7, 9.2) + t*.04), fbm3(p + 3.0*q + vec2(8.3, 2.8)));
  return fbm3(p + 3.4*r);
}
// the studio seen from the metal: d.xy = where the reflected ray points (0 = straight back at us, 1 = to the side)
vec3 studio(vec3 d, float k){
  vec2 s = d.xy;
  vec3 c = mix(vec3(.05, .035, .11), vec3(.42, .36, .62), smoothstep(-.7, .9, s.y));    // dark floor, a soft lilac ceiling
  c = mix(c, vec3(.35, .12, .85), exp(-pow((s.x + .75)*2.4, 2.0))*.75);                  // a violet wall on the left
  c = mix(c, vec3(.1, .55, 1.0), exp(-pow((s.x - .8)*2.6, 2.0))*.7);                     // a blue wall on the right
  float box = smoothstep(.09, .06, abs(s.x + .32 + .15*s.y))*smoothstep(-.2, .1, s.y);   // a tall light box
  float box2 = smoothstep(.06, .035, abs(s.y - .62 + .12*s.x))*smoothstep(.75, .45, abs(s.x - .15));   // a long one above
  float box3 = smoothstep(.07, .045, abs(s.x - .45 - .1*s.y))*smoothstep(.0, -.3, s.y)*smoothstep(-.95, -.6, s.y);
  c += vec3(1.0, .97, .94)*(box*3.0 + box2*3.6 + box3*1.6)*k;
  c += vec3(1.0, .45, .75)*smoothstep(.14, .0, abs(s.y + .82))*.6;                       // a pink floor light
  return c;
}
void main(){
  vec2 uv = (gl_FragCoord.xy - .5*R)/R.y, mm = (M - .5)*vec2(R.x/R.y, 1.0);
  float t = T + A.y*.6;   // the bass only nudges the phase: T*(1 + bass) made the whole scene jump by thousands of seconds at every beat
  vec2 d = uv - mm; float sw = exp(-dot(d, d)*6.0)*1.5;
  uv = mm + rot(-sw)*d;                                                     // the cursor swirls the metal around itself
  vec2 p = uv*(1.15 - A.y*.1);
  vec2 q = vec2(fbm3(p + vec2(0.0, t*.06)), fbm3(p + vec2(5.2, 1.3) - t*.045));
  float f = field(p, q, t), e = .003;
  float fx = field(p + vec2(e, 0.0), q, t) - f, fy = field(p + vec2(0.0, e), q, t) - f;
  vec3 n = normalize(vec3(-fx/e*.07, -fy/e*.07, 1.0)), v = vec3(0.0, 0.0, -1.0);
  vec3 r = reflect(v, n); r.xy = r.xy*1.15 + uv*.18;                        // a little perspective: the sides look out to the walls
  vec3 env = studio(r, 1.0 + A.z*.8);
  float cosv = sat(n.z), fr = schlick(cosv, .62);
  vec3 tint = mix(vec3(.82, .8, .9), vec3(1.0), fr);                        // chrome: a cool metal that whitens at a grazing look
  vec3 film = .5 + .5*cos(TAU*(vec3(0.0, .33, .67) + (1.0 - cosv)*2.2 + f*1.5));
  vec3 c = env*tint*fr;
  c = mix(c, c*film*1.6, smoothstep(.25, .75, 1.0 - cosv)*.55);             // oily colours on the steep sides
  c += vec3(.02, .015, .04)*(1.0 - fr);
  c *= .85 + .2*smoothstep(1.3, .2, length(uv));
  c += grain()*.006;
  gl_FragColor = vec4(max(c, 0.0), 1.0);
}
