// MISTY RIDGES: six ranges of mountains one behind another, the far ones pale and lost in the haze, the near ones dark. The sky and the light follow
// the real hour (day, dusk, night with stars), a sun or a moon stands over the ridges, a thin mist lies in every valley, the cursor moves the ranges (parallax).
void main(){
  vec2 uv = gl_FragCoord.xy/R; float asp = R.x/R.y, e = sunH(), px = pxl(), day = smoothstep(-.2, .35, e), dusk = exp(-e*e*12.0), night = 1.0 - day;
  vec3 top = mix(vec3(.01, .015, .05), vec3(.28, .46, .82), day), bot = mix(vec3(.08, .07, .17), vec3(.85, .78, .8), day);
  bot = mix(bot, vec3(1.0, .52, .34), dusk*.8); top = mix(top, vec3(.2, .15, .4), dusk*.4);
  vec3 c = mix(bot, top, pow(sat(uv.y*1.15), .8));
  vec2 sp = vec2(.66, .5 + .2*clamp(e, -.2, 1.0)); float sd = length((uv - sp)*vec2(asp, 1.0));
  vec3 lamp = mix(vec3(.75, .85, 1.0), mix(vec3(1.0, .6, .3), vec3(1.0, .93, .8), sat(e*3.0)), day);
  c += lamp*(cover(sd - .03, px)*mix(1.4, 5.0, day) + .35*exp(-sd*5.0));
  c += starField(gl_FragCoord.xy, 6.0, .15, 1.0)*smoothstep(.45, .95, night)*smoothstep(.4, .8, uv.y);
  vec3 haze = mix(bot, top, .35);
  for (int i = 0; i < 6; i++) {
    float fi = float(i), depth = 1.0 - fi/5.0;                               // 1 = far, 0 = near
    float x = (uv.x - .5)*asp*(1.0 + fi*.25) + T*.003*(1.0 + fi*2.0) + fi*7.3 + (M.x - .5)*.05*(fi + 1.0);
    float h = .6 - fi*.085 + (ridgedN(vec2(x*1.5, fi*5.0), 4) - .4)*.24;
    float a = cover(uv.y - h, px*1.2);
    if (a <= 0.0) continue;
    vec3 rock = mix(vec3(.01, .014, .035), vec3(.1, .12, .2), day) + vec3(.08, .03, .0)*dusk;
    vec3 col = mix(rock, haze, depth*.82);
    float mist = fbm3(vec2(x*2.0, uv.y*6.0 + fi*3.0 + T*.02));
    col = mix(col, haze, mist*.3*(1.0 - sat((h - uv.y)*4.0)));                // mist near the crest of every range
    c = mix(c, col, a);
  }
  c *= .9 + .1*smoothstep(1.3, .3, length(uv - .5)*1.5);
  c += grain()*.007;
  gl_FragColor = vec4(max(c, 0.0), 1.0);
}
