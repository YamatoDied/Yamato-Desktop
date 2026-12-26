// SEA OF CLOUDS: above the clouds at sunrise. Seven banks of cumulus roll past one behind another, their round tops lit by the low sun, the hollows violet.
// The colours follow the real hour: gold and rose at dawn and dusk, white and blue by day, silver under the moon.
float puff(vec2 q){ float v = 0.0, a = .5, s = 0.0; for (int i = 0; i < 5; i++) { v += a*abs(vn(q)*2.0 - 1.0); s += a; q = mat2(1.62, 1.22, -1.22, 1.62)*q + 5.3; a *= .52; } return v/s; }
void main(){
  vec2 p = (gl_FragCoord.xy - .5*R)/R.y; float e = sunH(), day = smoothstep(-.15, .4, e), dusk = exp(-e*e*7.0), night = 1.0 - max(day, dusk), t = T, px = pxl();
  vec3 top = mix(vec3(.015, .030, .110), vec3(.10, .34, .78), day), low = mix(vec3(.16, .22, .46), vec3(.70, .86, .98), day);
  top = mix(top, vec3(.18, .17, .50), dusk*.8); low = mix(low, vec3(1.15, .56, .40), dusk*.9);
  vec3 lamp = mix(vec3(.74, .84, 1.0), mix(vec3(1.0, .60, .34), vec3(1.0, .95, .86), sat(e*2.5)), max(day, dusk));
  vec2 s = p - vec2(-.30, .15 + .10*day); float sd = length(s);
  vec3 c = mix(low, top, smoothstep(-.02, .50, p.y));
  c += starField(gl_FragCoord.xy, 7.0, .17, 1.0)*(1.0 - day)*smoothstep(.12, .4, p.y);
  c = mix(c, lamp*mix(1.4, 3.2, max(day, dusk)), cover(sd - .052, px)); c += lamp*(.42*exp(-sd*6.0) + .22*exp(-sd*2.0));
  c += lamp*.10*smoothstep(.52, .78, fbmN(vec2(p.x*1.1 + t*.010, p.y*9.0), 4))*smoothstep(.05, .3, p.y);   // thin high clouds
  vec3 shade = mix(vec3(.050, .070, .170), vec3(.42, .55, .78), day), light = mix(vec3(.34, .43, .68), vec3(1.0, .99, .97), day);
  shade = mix(shade, vec3(.26, .15, .38), dusk*.85); light = mix(light, vec3(1.10, .70, .56), dusk*.9);
  for (int i = 0; i < 7; i++) {
    float f = float(i), far = 1.0 - f/6.0, z = 3.3 - .33*f, x = p.x*z*.62 + t*(.010 + .007*f) + f*3.7;
    float h = .035 - .088*f + (.10 + .030*f)*puff(vec2(x*1.25, f*9.0 + t*.006)), d = h - p.y; if (d < -.01) continue;
    float v = puff(vec2(x*1.9 + p.y*1.1, p.y*(2.6 + z*.8) + f*4.0 - t*.008)), lit = smoothstep(.02, .62, v*1.15 + .30 - d*3.6);
    vec3 col = mix(shade*(.62 + .38*far), light*(.80 + .20*far), lit);
    col += lamp*(.55*exp(-d*70.0) + .16*exp(-d*16.0))*exp(-abs(p.x + .30)*1.5)*(.5 + .5*max(day, dusk));      // the sun behind the crest
    col = mix(col, low*.96, .62*far*far);
    c = mix(c, col, smoothstep(-.0035, .007 + .003*f, d));
  }
  c *= 1.0 - .16*smoothstep(.5, 1.1, length(p)); c += grain()*.006;
  gl_FragColor = vec4(max(c, 0.0), 1.0);
}
