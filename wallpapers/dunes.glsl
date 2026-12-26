// DUNES: a desert in five depths under the real sky of the hour. Every dune has a knife-sharp crest; the side towards the sun is warm and
// bright with fine wind ripples, the other side is in cool shadow that takes the colour of the sky. Far dunes fade into the haze. Day: a sun
// brighter than white (it blooms), heat shimmer near the horizon; dusk: orange light from the side; night: moon, stars, blue sand.
vec3 skyAt(float y, float e, out float day){
  day = smoothstep(-.22, .3, e); float dusk = exp(-e*e*14.0);
  vec3 top = mix(vec3(.010, .022, .080), vec3(.16, .4, .85), day), bot = mix(vec3(.10, .15, .33), vec3(.72, .84, .97), day);
  bot = mix(bot, vec3(1.0, .5, .28), dusk*.85); top = mix(top, vec3(.22, .16, .42), dusk*.4);
  return mix(bot, top, pow(sat(y), .7));
}
float crest(float x, float fi){                                            // the height of a dune: a slanted wave with a sharp top
  float f = 1.3 + fi*.55, u = x*f + fi*2.1;
  float s = sin(u + .55*sin(u));
  return (.055 - fi*.006)*s - .012*abs(cos(u*.5 + fi)) + .02*(fbm3(vec2(x*(.9 + fi*.4), fi*3.0)) - .5);
}
void main(){
  vec2 uv = gl_FragCoord.xy/R, m = M - .5; float asp = R.x/R.y, X = (uv.x - .5)*asp, e = sunH(), day, px = pxl(), t = T;
  vec3 sky = skyAt(uv.y*1.4 - .4, e, day), c = sky;
  float dusk = exp(-e*e*14.0), night = 1.0 - day;
  vec2 sp = vec2(.25 + .25*D, .3 + .48*clamp(e, -.3, 1.0));                // the sun (day) or the moon (night, across the sky)
  sp = mix(sp, vec2(.72, .62), smoothstep(.4, .6, night));                 // the sun sets, the moon takes its place
  float sd = length((uv - sp)*vec2(asp, 1.0));
  vec3 sunC = mix(vec3(.85, .9, 1.0)*1.6, mix(vec3(1.0, .55, .25), vec3(1.0, .93, .8), sat(e*3.0))*7.0, day);
  c += sunC*cover(sd - .028, px);
  c += sunC*.03*exp(-sd*6.0)*(1.0 + day*2.0) + vec3(1.0, .6, .3)*dusk*.15*exp(-sd*3.0);
  c += starField(gl_FragCoord.xy, 6.0, .15, 1.0)*smoothstep(.5, .95, night)*smoothstep(.35, .7, uv.y);
  c += vec3(.30, .36, .66)*night*exp(-pow(dot(vec2(X + .1, uv.y - .86), vec2(.45, .89))/.11, 2.0))*pow(fbmN(vec2(X*3.0 + 2.0, uv.y*5.0), 5), 2.0)*1.5;   // the Milky Way
  float sx = sign(sp.x - .5 + .001);                                        // the side the light comes from
  vec3 lightC = mix(vec3(.25, .32, .55)*.55, mix(vec3(1.0, .6, .35), vec3(1.05, .88, .66), sat(e*2.5)), day);
  for (int i = 0; i < 5; i++) {
    float fi = float(i);
    float x = X*(1.0 + fi*.15) + m.x*(.03 + fi*.05) + t*.0055*(fi + 1.0);
    float base = .5 - fi*.1, h = base + crest(x, fi);
    if (fi < 1.0) h += (vn(vec2(x*40.0, t*2.0)) - .5)*.0016*day;            // heat shimmer far away
    float d = h - uv.y;                                                      // depth below the crest
    float a = cover(-d, px*1.1);
    if (d < -.05) continue;
    float f = 1.3 + fi*.55, u = x*f + fi*2.1;
    // which way the face looks: the knife edge runs from every crest down the slope in a curve, a little wavy like real sand
    float bend = (sqrt(max(d, 0.0) + 1e-6)*5.5 + d*3.0)*(1.0 - fi*.12) + (fbm3(vec2(x*2.5 + fi*5.0, d*9.0)) - .5)*2.2;
    float side = sin(u + .55*sin(u) + 1.57 + sx*bend);
    float lit = smoothstep(-.05 - d*.3, .05 + d*.3, -side*sx + .15);
    vec3 sand = mix(vec3(.62, .38, .22), vec3(1.0, .74, .48), sat(.5 - .5*side*sx));
    float rip = sin((x*95.0 + d*240.0 + vn(vec2(x*9.0, d*20.0 + fi))*6.0)*(1.0 + fi*.25))*.5 + .5;
    vec3 litC = sand*lightC*(1.0 + .08*(rip - .5)*(4.0 - fi)/4.0)*(1.1 - fi*.06)*(.86 + .14*exp(-d*8.0));
    vec3 shC = sand*mix(sky*.6, vec3(.18, .14, .2), .3)*(.6 + .1*rip);
    litC = mix(litC, vec3(.40, .50, .80)*luma(sand)*.86*(1.0 + .06*(rip - .5)), night);   // moonlight takes the colour out of the sand
    shC = mix(shC, vec3(.030, .046, .125)*(.8 + .2*rip), night);
    vec3 col = mix(shC, litC, lit) + vec3(1.0, .8, .6)*.06*exp(-d*90.0)*day; // a fine light on the crest
    col = mix(col, sky*.95, (.42 - fi*.1)*mix(1.0, .6, night));             // haze
    c = mix(c, col, a);
    c += mix(vec3(.42, .52, .85), vec3(1.0, .80, .56), day)*.34*smoothstep(.48, .86, vn(vec2(x*8.0 - t*(.70 + .12*fi), d*85.0 + fi*5.0)))*exp(-abs(d + .004)*95.0)*smoothstep(.34, .66, vn(vec2(x*1.8 - t*.10, fi*3.0)));   // the wind blows sand off the crest
  }
  c *= .9 + .1*smoothstep(1.2, .3, length(uv - .5));
  c += grain()*.007;
  gl_FragColor = vec4(max(c, 0.0), 1.0);
}
