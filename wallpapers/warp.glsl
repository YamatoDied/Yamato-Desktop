// STAR FLIGHT: a flight through a field of stars. Four layers of stars come from the centre and grow while they pass (each fades in and out),
// a faint nebula glows behind, the bass makes the flight faster, the cursor leans the course a little.
void main(){
  vec2 uv = (gl_FragCoord.xy - .5*R)/R.y; vec2 lean = (M - .5)*.12;
  vec3 c = vec3(.004, .006, .02);
  c += vec3(.16, .07, .32)*pow(fbm3(uv*1.6 + vec2(T*.01, -T*.008) + 3.0), 2.2)*1.1;
  c += vec3(.04, .12, .28)*pow(fbm3(uv*2.4 - vec2(T*.012, T*.006) + 11.0), 2.6)*.9;
  float speed = .06*(1.0 + A.y*1.6);
  for (int i = 0; i < 4; i++) {
    float fi = float(i), s = fract(T*speed + fi*.25);                       // the life of the layer: 0 far, 1 close
    float zoom = mix(2.6, .32, s*s);
    vec2 q = (gl_FragCoord.xy - .5*R)*zoom + (.5 + lean*s)*R + fi*vec2(137.0, 91.0);
    c += starField(q, 38.0, .42, 1.0)*sin(s*PI);
  }
  c *= .85 + .15*smoothstep(1.3, .2, length(uv));
  c += grain()*.006;
  gl_FragColor = vec4(max(c, 0.0), 1.0);
}
