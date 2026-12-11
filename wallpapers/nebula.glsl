// DEEP NEBULA: glowing gas in four depths around a young star cluster. The far layers glow blue-green (oxygen), the near ones red and pink
// (hydrogen); dark dust lanes lie in front and their edges are lit by the cluster. The gas near the cluster is thicker and brighter,
// the cluster's stars are brighter than white (they bloom) with thin cross spikes. The mouse moves the depths apart, the music lights the core.
float warp(vec2 q, float t, int n){
  vec2 w = vec2(fbmN(q + vec2(0.0, t), 4), fbmN(q + vec2(5.2, 1.3) - t, 4));
  return fbmN(q + 2.4*w, n);
}
vec3 star(vec2 d, float b, vec3 col, float px){
  float l2 = dot(d, d), s = px*1.3;
  vec3 c = col*b*exp(-l2/(s*s));
  c += col*b*.05*s/(sqrt(l2) + s*.5);                                       // a soft halo
  float k = 70.0/sqrt(b);
  float sp = exp(-abs(d.y)/(px*.55))*exp(-abs(d.x)*k) + exp(-abs(d.x)/(px*.55))*exp(-abs(d.y)*k);
  return c + col*b*sp*.3*smoothstep(2.5, 5.0, b);                           // the cross spikes, only on the bright ones
}
void main(){
  vec2 p = (gl_FragCoord.xy - .5*R)/R.y, m = M - .5; float t = T*.01, px = pxl();
  vec2 core = vec2(.3, .07) + m*.05;
  float r = length((p - core)*vec2(1.0, 1.25)), lit = exp(-r*2.4), boost = 1.0 + A.y*.9 + A.x*.4;
  vec3 c = vec3(.002, .003, .009) + vec3(.012, .016, .045)*exp(-r*1.1);
  c += starField(gl_FragCoord.xy + m*12.0, 4.5, .28, .5);                   // far stars behind everything
  for (int i = 0; i < 4; i++) {                                             // back to front
    float fi = float(i);
    vec2 q = p*(1.25 + fi*.2) + m*(.03 + fi*.05) + vec2(fi*4.1, -fi*2.3);
    float d = warp(q*1.25, t*(1.0 + fi*.35), 6);
    float dens = smoothstep(.34, .92, d)*(.3 + 1.6*exp(-r*1.3));
    vec3 em = i < 2 ? mix(vec3(.06, .26, .75), vec3(.15, .75, .8), smoothstep(.45, .85, d))
                    : mix(vec3(.85, .1, .32), vec3(1.0, .5, .32), smoothstep(.5, .9, d));
    c = c*(1.0 - dens*.25) + em*dens*(.18 + 2.0*lit)*.55*boost;
    if (i >= 2) {                                                           // dust in front: dark, with a lit rim towards the cluster
      float du = smoothstep(.52, .8, warp(q*2.0 + 7.0, t*.8, 5))*(1.0 - lit*.5);
      c *= 1.0 - du*.88;
      c += vec3(1.0, .5, .3)*du*(1.0 - du)*4.0*lit*.35*boost;
    }
  }
  c += starField(gl_FragCoord.xy*1.3 + m*40.0 + 99.0, 9.0, .12, 1.0);      // near stars in front of the gas
  for (int k = 0; k < 9; k++) {                                             // the cluster
    vec4 h = hs4(vec2(float(k), 3.0));
    vec2 sp = core + (h.xy - .5)*vec2(.22, .16)*(.4 + h.z);
    vec3 col = mix(vec3(.75, .85, 1.0), vec3(1.0, .9, .8), h.w);
    c += star(p - sp, (1.2 + 5.0*h.z*h.z)*(1.0 + A.x*.6), col, px);
  }
  c += vec3(1.0, .82, .9)*exp(-r*6.0)*.25*boost;
  c *= .85 + .15*smoothstep(1.3, .2, length(p));
  c += grain()*.006;
  gl_FragColor = vec4(max(c, 0.0), 1.0);
}
