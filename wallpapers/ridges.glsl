// MISTY RIDGES: seven ranges of mountains one behind another, pale far away and nearly black in front, with mist that drifts through every valley. The sky,
// the sun or the moon and all colours follow the real hour; a wood of pines stands on the nearest range, birds cross the sky.
float hill(float x, float f){ return .165 - .092*f + (.33 - .022*f)*(ridgedN(vec2(x*(.80 + .20*f) + f*7.3, f*5.0 + 2.0), 5) - .42); }
void main(){
  vec2 p = (gl_FragCoord.xy - .5*R)/R.y; float e = sunH(), px = pxl(), day = smoothstep(-.2, .35, e), dusk = exp(-e*e*15.0), night = 1.0 - day, t = T;
  vec3 top = mix(vec3(.010, .022, .080), vec3(.20, .44, .82), day), low = mix(vec3(.12, .20, .42), vec3(.88, .90, .92), day);
  low = mix(low, vec3(1.10, .50, .38), dusk*.85); top = mix(top, vec3(.15, .15, .44), dusk*.6);
  vec3 c = mix(low, top, smoothstep(-.10, .46, p.y));
  vec2 s = p - vec2(.34, mix(.335, .20 + .2*sat(e), day)); float sd = length(s);
  vec3 lamp = mix(vec3(.78, .87, 1.0), mix(vec3(1.0, .58, .32), vec3(1.0, .94, .82), sat(e*3.0)), day);
  c += starField(gl_FragCoord.xy, 7.0, .17, 1.1)*smoothstep(.45, .95, night)*smoothstep(-.02, .3, p.y);
  c = mix(c, lamp*mix(1.0, 4.0, day)*(night > .5 ? .60 + .55*fbm3(s*30.0 + 5.0) : 1.0), cover(sd - .046, px)); c += lamp*(.30*exp(-sd*6.5) + .16*exp(-sd*2.2));
  float veil = fbmN(vec2(p.x*1.3 - t*.012, p.y*7.0 + 3.0), 4); c = mix(c, low*1.05 + lamp*.10, smoothstep(.50, .80, veil)*.42*smoothstep(-.1, .2, p.y));
  for (int i = 0; i < 5; i++) { float f = float(i); vec2 o = vec2(mod(t*.020 + f*.021 + .3, 2.4) - 1.2, .235 + .012*f*(f - 2.0) + .010*sin(t*.4 + f)); c = mix(c, vec3(.03, .04, .08), .8*ydBird((p - o)*74.0, sin(t*4.2 + f*1.7))); }
  vec3 dark = mix(vec3(.006, .012, .030), vec3(.045, .080, .115), day) + vec3(.035, .008, .020)*dusk, haze = mix(low, top, .20);
  for (int i = 0; i < 7; i++) {
    float f = float(i), far = 1.0 - f/6.0, x = p.x + t*.0016*(1.0 + f), h = hill(x, f), d = h - p.y;
    if (i == 6) d = max(d, ydPines(vec2(x, p.y - h), 21.0, 7.0) > .5 && p.y > h ? .002 : -1.0);
    if (d > -px*1.5) {
      float z = 3.1 - .15*f; vec2 u = vec2(x*z - d*1.6 + f*3.0, d*z*1.25 + f*2.0); float side = smoothstep(-.09, .13, ridgedN(u, 5) - ridgedN(u + vec2(.045, -.030), 5));   // the faces towards the light: ribs that run down the slope
      vec3 col = mix(dark, haze, pow(far, 1.25)*.86);
      col += lamp*(.055 + .15*far)*side*exp(-max(d, 0.0)*5.0)*1.35*(i == 6 ? .2 : 1.0);
      col = mix(col, haze*1.04, sat(d*3.4)*far*.75);
      c = mix(c, col, i == 6 ? 1.0 : cover(-d, px*1.2));
    }
    float mist = fbmN(vec2(p.x*2.1 - t*(.016 + .008*f), p.y*7.5 + f*5.0), 4);                      // the mist lies between this range and the next one
    c = mix(c, haze*1.06 + lamp*.05, smoothstep(.30, .72, mist)*exp(-pow((p.y - (.07 - .092*f))/.085, 2.0))*(.95 - .07*f)*(i == 6 ? 0.0 : 1.0));
  }
  c *= 1.0 - .16*smoothstep(.5, 1.1, length(p)); c += grain()*.007;
  gl_FragColor = vec4(max(c, 0.0), 1.0);
}
