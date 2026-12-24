// SUNRISE CLOUDS: a wide sky with soft clouds drifting; the low sun lights them from the side (warm edges, cool shadows) and the sky takes the
// colour of the real hour. The cursor only moves the clouds a little, the music makes the light breathe.
void main(){
  vec2 uv = gl_FragCoord.xy/R; float asp = R.x/R.y, e = sunH(), day = smoothstep(-.2, .35, e), dusk = exp(-e*e*10.0), px = pxl();
  vec3 top = mix(vec3(.02, .03, .1), vec3(.2, .36, .78), day), bot = mix(vec3(.1, .08, .2), vec3(.7, .82, .95), day);
  bot = mix(bot, vec3(1.0, .5, .3), dusk*.9); top = mix(top, vec3(.25, .18, .45), dusk*.5);
  vec3 c = mix(bot, top, pow(sat(uv.y*1.3 + .05), .75));
  vec2 sp = vec2(.3 + .4*D, .22 + .3*clamp(e, -.2, 1.0)); float sd = length((uv - sp)*vec2(asp, 1.0));
  vec3 lamp = mix(vec3(.8, .9, 1.0), mix(vec3(1.0, .6, .3), vec3(1.0, .93, .8), sat(e*3.0)), day);
  c += lamp*(cover(sd - .035, px)*mix(1.2, 5.0, day) + .45*exp(-sd*4.0));
  vec2 p = vec2((uv.x - .5)*asp*1.3 + (M.x - .5)*.1, uv.y*2.4) + vec2(T*.006, 0.0);
  float d = fbmN(p*1.5, 5), dl = fbmN(p*1.5 + normalize((sp - uv)*vec2(asp, 1.0) + 1e-4)*.09, 5);   // the density, and the density a step towards the sun
  float cl = smoothstep(.48, .78, d)*smoothstep(.0, .35, uv.y + .15);
  float lit = sat((d - dl)*7.0 + .5);                                                                     // thinner towards the sun = lit
  vec3 shade = mix(vec3(.24, .2, .38), vec3(.5, .55, .72), day), light = mix(vec3(.9, .7, .6), vec3(1.0, .9, .78), day)*(1.1 + A.x*.4 + dusk*.4);
  vec3 cc = mix(shade, light, lit); cc += lamp*.35*pow(lit, 3.0)*dusk;
  c = mix(c, cc, cl*.92);
  c *= .92 + .08*smoothstep(1.3, .3, length(uv - .5)*1.5);
  c += grain()*.007;
  gl_FragColor = vec4(max(c, 0.0), 1.0);
}
