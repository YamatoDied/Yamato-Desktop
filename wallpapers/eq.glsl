// EQUALIZER: tall bars of light stand on the bottom edge and move with the music, the bass in the middle and the highs towards the corners.
// The tips glow brighter than white, a soft reflection lies under the floor line, a dark room with a glow that beats with the bass.
// Silence: the bars breathe slowly.
void main(){
  vec2 uv = gl_FragCoord.xy/R; float n = 56.0, cx = uv.x*n, id = floor(cx), fx = fract(cx);
  float xm = abs((id + .5)/n - .5)*2.0, quiet = 1.0 - smoothstep(.02, .08, A.x);
  float v = mix(spec(xm), .12 + .07*sin(T*1.1 + id*.45), quiet);
  float floorY = .2, hgt = .03 + v*.62;
  vec3 bg = vec3(.02, .018, .045) + vec3(.28, .08, .2)*exp(-length((uv - vec2(.5, floorY))*vec2(1.0, 1.6))*2.4)*(.35 + A.y*.9);
  vec3 cA = vec3(1.0, .22, .42), cB = vec3(.3, .5, 1.0), col = mix(cA, cB, xm);
  float w = abs(fx - .5)*R.x/n, bw = R.x/n*.34;                              // distance from the bar axis in pixels, half width of a bar
  float side = cover(w - bw, 1.0), up = uv.y - floorY;
  vec3 c = bg;
  if (up >= 0.0) { float k = smoothstep(hgt, hgt - 3.0/R.y, up); c += col*side*k*(.55 + 1.35*smoothstep(0.0, hgt, up)); }
  else { float dn = -up, k = smoothstep(hgt*.55, 0.0, dn); c += col*side*k*.28; }   // the reflection: shorter and dimmer
  c += vec3(1.0)*.4*cover(abs(up) - 1.0/R.y, 1.0)*.5;                          // the floor line
  c *= .9 + .1*smoothstep(1.3, .2, length(uv - .5)*1.5);
  c += grain()*.007;
  gl_FragColor = vec4(max(c, 0.0), 1.0);
}
