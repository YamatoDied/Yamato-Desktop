// BLACK HOLE: light rays are really traced through the bent space around the hole (the exact photon orbit of a Schwarzschild hole),
// so the far half of the accretion disk shows over the top and under the bottom, a thin photon ring hugs the shadow, the stars behind
// are pulled around the edge. The disk turns faster inside (Kepler), the side that comes towards you is brighter and whiter (Doppler).
// The mouse tilts the view, the bass heats the disk.
const float RIN = 2.6, ROUT = 11.0;
vec3 bg(vec3 d){
  vec2 sp = vec2(atan(d.z, d.x), asin(clamp(d.y, -1.0, 1.0)));
  vec3 c = vec3(.0015, .0015, .004);
  float band = exp(-pow((d.y + d.x*.35)*2.4, 2.0));                // a faint milky way
  c += vec3(.05, .035, .07)*band*fbmN(sp*vec2(3.0, 6.0), 4)*1.6;
  c += starField(sp*900.0, 7.0, .12, .9);
  return c;
}
vec3 disk(vec3 p, float t, float heat){
  float r = length(p.xz); if (r < RIN || r > ROUT) return vec3(0);
  float x = (r - RIN)/(ROUT - RIN);
  float a = atan(p.z, p.x);
  // two copies of the swirl, each restarted in turn: the stripes never wind up into a blur, however long it runs
  float om = 2.6/pow(r, 1.5), P = 40.0, f = fract(t/P);
  vec2 u1 = vec2(log(r)*7.0, (a + om*f*P)*2.0), u2 = vec2(log(r)*7.0 + 3.3, (a + om*fract(f + .5)*P)*2.0);
  float n1 = fbmN(u1 + .6*vec2(vn(u1*.7), vn(u1*.7 + 4.0)), 5), n2 = fbmN(u2 + .6*vec2(vn(u2*.7), vn(u2*.7 + 4.0)), 5);
  float n = mix(n1, n2, abs(f*2.0 - 1.0));
#ifdef BLAZE
  // the blazing variant: a disk so hot it burns white, wide and bright (the light spills into a glow)
  float tmp = pow(RIN/r, .75)*pow(max(1.0 - sqrt(RIN/r), .0), .25)*3.2;
  float I = tmp*(.45 + 1.1*n*n)*smoothstep(0.0, .05, x)*smoothstep(1.0, .55, x);
  vec3 col = mix(vec3(1.0, .32, .08), vec3(1.0, .72, .42), sat(tmp*1.1));
  col = mix(col, vec3(.9, .92, 1.0), sat(tmp*1.4 - .6));
  return col*I*heat;
#else
  float tmp = pow(RIN/r, .75)*pow(max(1.0 - sqrt(RIN/r), .0), .25)*2.4;   // the temperature: hottest a little outside the inner edge
  float I = tmp*(.25 + 1.5*n*n)*smoothstep(0.0, .04, x)*smoothstep(1.0, .45, x);
  vec3 col = mix(vec3(.9, .18, .03), vec3(1.0, .55, .2), sat(tmp*1.2));
  col = mix(col, vec3(1.0, .86, .66), sat(tmp*1.6 - .9));
  return col*I*heat*.55;
#endif
}
void main(){
  vec2 p = (gl_FragCoord.xy - .5*R)/R.y, m = M - .5;
  float incl = .11 + m.y*.12, yaw = m.x*.35, heat = 1.0 + A.y*.8;
  vec3 ro = vec3(0.0, sin(incl), -cos(incl))*24.0; ro.xz = rot(yaw)*ro.xz;
  vec3 fw = normalize(-ro), rt = normalize(cross(vec3(0, 1, 0), fw)), up = cross(fw, rt);
  vec3 rd = normalize(fw*1.9 + rt*p.x + up*p.y);
  vec3 pos = ro, vel = rd; vec3 c = vec3(0); float alpha = 0.0;
  float h2 = dot(cross(pos, vel), cross(pos, vel));
  bool hole = false;
  for (int i = 0; i < 160; i++) {
    float r2 = dot(pos, pos), r = sqrt(r2);
    if (r < 1.0) { hole = true; break; }
    if (r > 30.0 && dot(pos, vel) > 0.0) break;
    float dt = clamp(.09*(r - .7), .03, 1.6);
    vec3 acc = -1.5*h2*pos/(r2*r2*r);
    vec3 np = pos + vel*dt; vel += acc*dt;
    if (pos.y*np.y < 0.0) {                                     // the ray goes through the disk plane
      vec3 hit = mix(pos, np, pos.y/(pos.y - np.y));
      vec3 e = disk(hit, T, heat);
      if (e != vec3(0)) {
        float rh = length(hit.xz); vec3 v = normalize(vec3(-hit.z, 0.0, hit.x))*sqrt(.5/rh);
        float g = 1.0/(1.0 - dot(v, -normalize(vel))*1.15);      // towards you: brighter and bluer
#ifdef BLAZE
        e *= pow(g, 3.0); e = mix(e, vec3(luma(e))*vec3(.85, .9, 1.0), sat(g - 1.2)*.5);
        float a = sat(luma(e)*.9)*.92;
#else
        g = clamp(g, .55, 1.6); e *= g*g*g; e = mix(e, vec3(luma(e))*vec3(1.0, .93, .85), sat(g - 1.25)*.4);
        float a = sat(luma(e)*1.4)*.9;
#endif
        c += (1.0 - alpha)*e; alpha += (1.0 - alpha)*a;
      }
    }
    pos = np;
  }
  if (!hole) c += (1.0 - alpha)*bg(normalize(vel));
  c *= .92 + .08*smoothstep(1.2, .2, length(p));
  gl_FragColor = vec4(max(c, 0.0), 1.0);
}
