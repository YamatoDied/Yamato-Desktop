// THE EYE OF CODE: an eye on black, made of lines of source code. The picture is sharp to the pixel; the letters are the light in it, so it reads from afar
// and shows its code from close by. The eyeball is a real ball: the iris turns to the cursor (M; only the scenes with Scenes.Def.Follow get it). A click on the desktop
// (TAP) makes the pupil shrink. No light spot on it and no thorns for lashes: the owner does not want them.
//
// THE OTHER EYES are files that begin with "#base eye". Their text comes in at the line "KIND" below: after the tools, before the usual values. A kind sets
// other values (#define IRIS ..., #define UP ...) and may bring its own parts, each one switched on by its name:
//   UCHIHA, ANIME                                                              the usual values of a sharingan, of a drawn eye
//   MARK    float mark(vec2 q, float r)                                        the black sign on the iris: a distance, below zero is ink (r = 1 at the edge)
//   IRISC   vec3 irisc(vec2 q, vec2 qs, float r, float e, vec3 c)              the colour of the iris (qs turns with "spin", e = one pixel)
//   IRISTOP vec3 iristop(vec2 q, vec2 qs, float r, float e, vec3 c)            light on top of the iris and its sign
//   OUTC    vec3 outc(vec2 q, vec2 d, float r, float f, vec3 c)                the white of the eye, seen from the iris: d the direction, f how far from it
//   WHITEC  vec3 whitec(vec2 p, vec2 q, float r, float s, vec3 c)              the white of the eye
//   SKINC   vec3 skinc(vec2 p, float d, bool above, float s, vec3 c)           the skin, d = how far from the lid
//   OVERC   vec3 overc(vec2 p, vec2 gaze, float open, float in1, vec3 c)       in front of it all; in1 = how deep between the lids
//   OWNLIDS float upper(float s), lower(float s)                               the bow of the lids, s = -1..1 from corner to corner
//   STILL                                                                      a slit, a letter: the sign stays upright while a held button turns the iris around it
//   PLACE   vec4 place(vec2 p)                                                 many eyes: the middle, the size and the number of the eye this point belongs to
// tables with a start value, not constants: as constants they were copied for every point, the picture took three times as long
// glyph order:  .':-~=+*/|\ <>(){}[]ivxczo01ltrjsnfuyekhapqdbwm23456789%&$@#;,!?_"^g
uniform uint FNT[136] = uint[](
  0u, 0u, 0u, 6336u, 4228u, 0u, 6336u, 198u, 1015808u, 0u, 690176u, 8u,
  31744u, 31u, 1020032u, 132u, 480384u, 149u, 139776u, 34u, 135300u, 4228u, 133152u, 520u,
  34952u, 8322u, 532610u, 2184u, 67720u, 8322u, 270466u, 2184u, 69768u, 8324u, 266370u, 2180u,
  67662u, 14402u, 270606u, 14600u, 137220u, 14468u, 574464u, 4433u, 345088u, 17732u, 47104u, 14881u,
  293888u, 31812u, 571392u, 14897u, 714286u, 14899u, 135364u, 14468u, 135302u, 14468u, 72770u, 12866u,
  635904u, 1057u, 274440u, 6440u, 47104u, 15886u, 635904u, 17969u, 232012u, 2114u, 574464u, 23345u,
  574464u, 14878u, 571392u, 14399u, 173089u, 9379u, 635937u, 17969u, 538624u, 31294u, 572416u, 1071u,
  841728u, 16926u, 842256u, 31281u, 635937u, 15921u, 574464u, 10933u, 699392u, 17973u, 279086u, 31812u,
  266527u, 14896u, 305544u, 8479u, 539711u, 14896u, 492620u, 14897u, 139807u, 2114u, 476718u, 14897u,
  1001006u, 6416u, 139875u, 25378u, 70950u, 22837u, 464836u, 4596u, 737838u, 15029u, 359754u, 10591u,
  6336u, 2182u, 0u, 2182u, 135300u, 4100u, 279086u, 4100u, 0u, 31744u, 10570u, 0u,
  17732u, 0u, 587776u, 14878u);
uniform uint TXT[128] = uint[](
  1976341u, 103097381u, 2958625u, 237315109u, 538845975u, 1007623705u, 471082797u, 757599781u, 254092840u, 623125776u,
  421075969u, 422448678u, 254091299u, 150999356u, 134744072u, 591880u, 336470548u, 220535851u, 253362483u, 623125776u,
  556281089u, 236856619u, 538188065u, 253562405u, 621886479u, 270868508u, 19211301u, 471603490u, 604908825u, 1007624985u,
  134807569u, 591880u, 539040023u, 504627229u, 503717908u, 239280404u, 791740698u, 739516989u, 52438302u, 1007629110u,
  338240297u, 102629660u, 236327982u, 1026556186u, 1026687258u, 538978348u, 15375u, 0u, 236853538u, 1909012u,
  1008338452u, 672926740u, 539305760u, 556080129u, 1009196355u, 252118804u, 656418844u, 18027538u, 723592492u, 722738190u,
  436741121u, 1007629569u, 134744320u, 591880u, 672734242u, 103481373u, 1126245660u, 688793373u, 405291780u, 507252517u,
  505617701u, 371523617u, 721686057u, 436808456u, 254745345u, 1125391368u, 638721319u, 151010323u, 134744072u, 591880u,
  674113572u, 721492253u, 489037861u, 756033817u, 689708072u, 505751848u, 606421251u, 574374181u, 421272601u, 505217837u,
  742139171u, 639702044u, 488843267u, 1129497u, 134744073u, 591880u, 571744547u, 3022361u, 790045973u, 588852736u,
  423372064u, 352328995u, 3217189u, 421271831u, 420822046u, 771762964u, 237048872u, 421269519u, 252585497u, 150999356u,
  134744072u, 591880u, 1905731u, 774773015u, 67116308u, 339804206u, 622854173u, 603988005u, 1010901785u, 1905731u,
  656417577u, 622600252u, 437135653u, 674053135u, 252585254u, 420022588u, 134807590u, 591880u);
float dotAt(int g, ivec2 q){
  if (q.x < 0 || q.y < 0 || q.x > 4 || q.y > 6) return 0.0;
  uint w = q.y < 4 ? FNT[g*2] : FNT[g*2 + 1]; int b = q.x + 5*(q.y < 4 ? q.y : q.y - 4);
  return float((w >> uint(b)) & 1u);
}
float sign57(int g, vec2 u, float soft){                            // the 5x7 sign in its 6x10 field: point on point at 1080, joined softly when it is larger
  vec2 q = u*vec2(6.0, 10.0) - vec2(1.5, 2.5) + .001; ivec2 i = ivec2(floor(q)); vec2 f = q - floor(q);
  float a = mix(mix(dotAt(g, i), dotAt(g, i + ivec2(1, 0)), f.x), mix(dotAt(g, i + ivec2(0, 1)), dotAt(g, i + ivec2(1, 1)), f.x), f.y);
  return smoothstep(.5 - soft, .5 + soft, a);
}
int code(int line, int n){ n = (n % 64 + 64) % 64; return int((TXT[line*16 + n/4] >> uint(8*(n % 4))) & 255u); }

float near;                                 // 1: the cursor is right at the eye, 0: far away
float tap;                                  // a click on the desktop: 0..1, the pupil shrinks and lets go again (App.Click)
vec2 upright;                               // the iris before "hold" turns it
float hold;                                 // the button stays down: how far the iris has turned, radians; it ends on a whole turn (App.StepEye)
float seed = 0.0, flip = 1.0, roll = 0.0;   // of many eyes: its number, mirrored, turned
float under = .22;                          // how much light lies under the letters, 1: a solid colour
float spin, since, blinks;                  // the turn of the pattern, seconds since the last blink, how many there were
float lamp1 = 1.0;                          // the light on the skin: now and then it nearly goes out, then only the iris is seen
float PX, EQ;                               // one pixel, in heights of the screen and in radii of the iris
vec2 P0;                                    // the point on the screen, from its middle
float upper(float s);
float lower(float s);
#define BALL .62

// tools: distances, below zero is inside
float fill(float d, float e){ return smoothstep(e, -e, d); }
float seg(vec2 p, vec2 a, vec2 b){ vec2 v = b - a, d = p - a; return length(d - v*sat(dot(v, d)/max(dot(v, v), 1e-7))); }
float side(vec2 p, vec2 a, vec2 b){ vec2 v = b - a, d = p - a; return (v.y*d.x - v.x*d.y)/length(v); }          // above zero on the right hand of the way a -> b
float brush(vec2 p, vec2 a, vec2 b, float wa, float wb){ vec2 v = b - a, d = p - a; float t = sat(dot(v, d)/dot(v, v)); return length(d - v*t) - mix(wa, wb, t); }   // a stroke that grows thinner or thicker
float tri(vec2 p, vec2 a, vec2 b, vec2 c){ float s = sign((b.x - a.x)*(c.y - a.y) - (b.y - a.y)*(c.x - a.x)); return max(max(s*side(p, a, b), s*side(p, b, c)), s*side(p, c, a)); }
vec2 fold(vec2 q, float n){ float k = TAU/n, a = atan(q.y, q.x); a -= k*floor(a/k + .5); return length(q)*vec2(cos(a), sin(a)); }   // n equal parts, each one around the x axis
float fan(vec2 q, float n, float turn, float wide){ float k = TAU/n, a = atan(q.y, q.x) - turn; a -= k*floor(a/k + .5); return (abs(a) - wide)*length(q); }   // n blades; turn and wide may depend on the radius
float along(vec2 q, float n){ float k = TAU/n; return fract(atan(q.y, q.x)/k); }                                 // 0..1 from one of n points to the next
float tomoe(vec2 q, float ring, float a){                                                                          // the comma of the sharingan, on the x axis
  vec2 d = vec2(q.x - ring, -q.y), c = d - vec2(0.0, a*1.35); float t = atan(c.x, -c.y)/2.05, tail = abs(length(c) - a*1.35) - a*pow(max(1.0 - t, 0.0), .80);
  return min(length(d) - a, t < 0.0 || t > 1.0 ? 9.0 : tail);
}
float cut(vec2 p, vec2 a, vec2 b, float bend, float wide, float n){                                               // a scratch from a to b: 0 in its middle, 1 at the torn edge
  vec2 v = b - a, d = p - a; float len = length(v); v /= len; float t = dot(d, v)/len; if (t <= 0.0 || t >= 1.0) return 9.0;
  float arch = 4.0*t*(1.0 - t), s = dot(d, vec2(-v.y, v.x)) - bend*arch - (vn(vec2(t*9.0 + n*7.3, n*3.1)) - .5)*.024;
  return min(abs(s)/max(wide*pow(arch, .6)*(.75 + .5*vn(vec2(t*21.0, n*5.7))), 1e-4), 9.0);
}

//KIND

#ifdef UCHIHA                       // what all the sharingan have in common
#ifndef DEEP
#define DEEP vec3(.56, .0, .014)
#endif
#ifndef IRIS
#define IRIS vec3(1.18, .035, .050)
#endif
#ifndef GLOW
#define GLOW vec3(.55, .012, .02)
#endif
#ifndef FIB
#define FIB .22
#endif
#ifndef RIM
#define RIM .075
#endif
#ifndef SPIN
#define SPIN 1.0
#endif
#ifndef IDLE
#define IDLE .05
#endif
#ifndef REV
#define REV 4.0
#endif
#define ANIME
#endif
#ifdef ANIME                        // the drawn eye: a sharp lid with a heavy line, no lashes, a hard shadow
#ifndef UP
#define UP .275
#endif
#ifndef LO
#define LO .190
#endif
#ifndef UPOW
#define UPOW .74
#endif
#ifndef LPOW
#define LPOW .80
#endif
#ifndef TILT
#define TILT .062
#endif
#ifndef PEAK
#define PEAK -.02
#endif
#ifndef LASH
#define LASH 0.0
#endif
#ifndef LINE
#define LINE .026
#endif
#ifndef HARD
#define HARD 1.0
#endif
#endif

#ifndef INK
#define INK vec3(.80, .86, 1.0)     // the light on the skin
#endif
#ifndef WHITE
#define WHITE vec3(.84, .87, .93)   // the white of the eye
#endif
#ifndef WLIGHT
#define WLIGHT 1.0                  // and how much light it gets
#endif
#ifndef IRIS
#define IRIS vec3(1.0)              // the iris at its edge and near the pupil
#endif
#ifndef DEEP
#define DEEP (IRIS*.55)
#endif
#ifndef GLOW
#define GLOW vec3(0.0)              // light that the iris throws around
#endif
#ifndef FIB
#define FIB 1.0                     // 1: the fibres of a real iris, 0: a painted one
#endif
#ifndef RIM
#define RIM .11                     // the dark ring at the edge of the iris
#endif
#ifndef SPIN
#define SPIN 0.0                    // turns of the pattern after a blink
#endif
#ifndef IDLE
#define IDLE 0.0                    // and all the time, per second
#endif
#ifndef REV
#define REV 0.0                     // and after a click
#endif
#ifndef W
#define W .72                       // half the width of the eye, in heights of the screen
#endif
#ifndef UP
#define UP .290                     // the height of the lids
#endif
#ifndef LO
#define LO .205
#endif
#ifndef UPOW
#define UPOW .72                    // .5 round, 1 pointed
#endif
#ifndef LPOW
#define LPOW .86
#endif
#ifndef TILT
#define TILT .035                   // how much higher the outer corner is
#endif
#ifndef PEAK
#define PEAK .10                    // where the top of the bow lies
#endif
#ifndef REST
#define REST 1.0                    // how far it is open between two blinks
#endif
#ifndef BLINK
#define BLINK 8.6
#endif
#ifndef GAZE
#define GAZE 1.0
#endif
#ifndef IRISR
#define IRISR .385                  // the iris and the pupil in it
#endif
#ifndef PUPR
#define PUPR .32
#endif
#ifndef LASHN
#define LASHN .026                  // from lash to lash, their length, the line at their root
#endif
#ifndef LASH
#define LASH .150
#endif
#ifndef LINE
#define LINE .013
#endif
#ifndef LASHC
#define LASHC vec3(0.0)
#endif
#ifndef HARD
#define HARD 0.0                    // 1: the shadow of the lid has a hard edge
#endif
#ifndef SKIN
#define SKIN 1.0
#endif

#ifndef OWNLIDS
float upper(float s){ float k = s + PEAK*(1.0 - s*s); return UP*pow(max(1.0 - k*k, 0.0), UPOW) + TILT*s; }
float lower(float s){ float k = s - PEAK*.8*(1.0 - s*s); return -LO*pow(max(1.0 - k*k, 0.0), LPOW) + TILT*s; }
#endif

vec3 fibres(vec2 q, float r, float pr){                            // a real iris: threads, pits, the frill around the pupil
  vec2 d = q/max(r, 1e-4); float warp = .35*vn(d*4.0 + r*2.0), f1 = vn(d*(17.0 + warp*3.0) + r*1.1 + 40.0), f2 = vn(d*41.0 - r*1.7 + 90.0), pit = vn(d*6.0 + vec2(r*4.5, 7.0));
  float l = .20 + 1.05*smoothstep(.28, .78, f1*.62 + f2*.38); l *= .55 + .62*smoothstep(.22, .66, pit);
  float frill = pr + .16 + .10*vn(d*7.0 + 20.0); l += .50*exp(-pow((r - frill)/.045, 2.0))*(.4 + .9*f2); l *= 1.0 - .55*smoothstep(frill, pr, r)*(1.0 - f2);
  return vec3(l, f1, f2);
}

// the colour at p
vec3 eye(vec2 p, vec2 gaze, float open){
  float s = p.x/W, sc = clamp(s, -1.0, 1.0), bow = 1.0 - sc*sc, e = PX*1.1, lid = gaze.y*.10;
  float up = upper(sc) + lid*bow, lo = lower(sc) + lid*.40*bow, top = mix(lo, up, open), in1 = abs(s) < 1.0 ? min(top - p.y, p.y - lo) : -.001 - (abs(s) - 1.0)*W;
  vec3 c = vec3(0.0), ball = vec3(0.0); float cover = smoothstep(-e, e, in1);
  if (cover > 0.0){
    vec3 n = vec3(p/BALL, 0.0); n.z = sqrt(max(1.0 - dot(n.xy, n.xy), 0.0));
    vec3 g = normalize(vec3(gaze, sqrt(max(1.0 - dot(gaze, gaze), .05)))), x = normalize(cross(vec3(0, 1, 0), g)), y = cross(g, x);
    vec2 q = vec2(dot(n, x), dot(n, y))/(IRISR); float r = length(q), eq = 1.2*PX/(BALL*(IRISR)); EQ = eq; if (dot(n, g) < 0.0) r = 9.0; float wet = smoothstep(1.0, 1.10, r);
    float fall = top - p.y, shade = smoothstep(-.02, .24, fall)*mix(1.0, .30 + .70*smoothstep(.046, .056, fall + .010*sin(p.x*9.0)), HARD);   // the shadow of the upper lid
    shade *= .55 + .45*smoothstep(0.0, .045, p.y - lo);
    if (r > 1.0 - eq){
      float edge = smoothstep(1.0, .30, abs(s)), vein = ridgedN(vec2(p.x*7.0, p.y*13.0) + 7.0, 3);
      c = WHITE*(WLIGHT)*(.015 + .40*edge*edge)*(.70 + .30*n.z)*(.72 + .45*vn(p*vec2(9.0, 15.0)))*lamp1; c *= mix(vec3(1.0), vec3(1.0, .30, .28), .80*smoothstep(.50, .84, vein)*smoothstep(.12, .60, abs(s)));
      c += GLOW*.50*exp(-(r - 1.0)*3.4); under = .26;
#ifdef WHITEC
      c = whitec(p, q, r, s, c);
#endif
#ifdef OUTC
      c = outc(q, q/max(r, 1e-4), r, max(r - 1.0, 0.0), c);
#endif
      c *= shade*(.30 + .70*smoothstep(1.02, .20, abs(s))); ball = c;
    }
    if (r < 1.0 + eq){
      upright = q*(1.0 + .85*tap*(1.0 - min(r, 1.0))); vec2 k = rot(hold)*upright; float z = length(k), pr = (PUPR + .05*near + .02*sin(T*.31) + .08*A.y)*(1.0 - .25*tap); vec3 f = fibres(k, z, pr); vec2 qs = rot(spin)*k, sg = qs, tp = k;
#ifdef STILL
      sg = tp = upright;
#endif
      float flat1 = .40 + .72*smoothstep(.55, -.95, q.y) + .22*(f.y - .5);
      c = mix(DEEP, IRIS, smoothstep(.10, .82, z))*mix(flat1, f.x, FIB); under = .42;
      c += IRIS*.42*smoothstep(.25, .95, dot(q/max(r, 1e-3), normalize(vec2(.45, -1.0))))*smoothstep(.40, .70, r)*(1.0 - smoothstep(.78, .95, r));   // light that goes through to the other side
#ifdef IRISC
      c = irisc(k, qs, z, eq, c);
#endif
      c *= 1.0 - .96*smoothstep(1.0 - (RIM)*1.35, 1.0 - (RIM)*.75, r);
#ifdef MARK
      c *= 1.0 - fill(mark(sg, z), eq);
#else
      c *= smoothstep(pr - .012, pr + .025, z);
#endif
#ifdef IRISTOP
      c = iristop(tp, sg, z, eq, c);
#endif
      c *= (.34 + .66*shade)*(1.0 + .7*A.y + .30*tap);
      ball = mix(c, ball, smoothstep(1.0 - eq, 1.0 + eq, r));
    }
    ball += (WHITE*.10*lamp1 + GLOW*.35)*smoothstep(.012, .004, p.y - lo)*smoothstep(.0, .3, bow)*SKIN*wet;                                  // the wet edge of the lower lid
    c = ball;
  }
  if (cover < 1.0){
    // the skin: only light falls on it, and only the letters show it. The lashes are dark in front of it
    bool above = p.y > (top + lo)*.5; float d = -in1, dy = above ? p.y - top : lo - p.y, rest = above ? max(p.y - max(up, top), 0.0) : dy, tone = .72 + .55*vn(p*vec2(13.0, 21.0)), out1 = max(abs(s) - 1.0, 0.0)*W;
    d = length(vec2(max(dy, 0.0), out1)); float ends = 1.0 - smoothstep(.70, 1.22, abs(s)), l = (.66*exp(-d*13.0) + .11*exp(-d*4.6))*ends;
    if (above){ float f = p.y - (up + .062 + .026*bow); l *= 1.0 - .85*exp(-pow((f + .008)/.0085, 2.0))*(1.0 - smoothstep(.75, 1.0, abs(s))); l += .50*exp(-pow((f - .008)/.0075, 2.0))*(1.0 - smoothstep(.55, .98, abs(s))); l *= 1.0 - .35*smoothstep(0.0, .06, up - p.y); }
    else { float f = d - .052 - .018*bow; l *= .70; l *= 1.0 - .55*exp(-pow(f/.010, 2.0)); l += .10*exp(-pow((f - .016)/.012, 2.0))*ends; }
    vec3 k = INK*l*tone*SKIN*.40*lamp1; k += GLOW*(.75*exp(-d*12.0) + .035*exp(-d*3.2))*(.8 + .2*sin(T*.7) + A.y);
    float u2 = .10;
#ifdef SKINC
    k = skinc(p, d, above, s, k);
#endif
    k *= .85*(.10 + .90*exp(-max(d - .03, 0.0)*3.6));      // what is far from the eye is black
    if (!above) k *= smoothstep(.003, .017, d);             // a dark seam: no letter of the lid hangs over the iris
    // the lashes: a fine row that leans to the outside
    float dir = above ? 1.0 : -1.0, h = max(dy, 0.0), x0 = p.x - h*(s*1.05 + .10)*(1.0 + h*2.5), s0 = clamp(x0/W, -1.0, 1.0), cell = above ? LASHN : LASHN*1.25, id = floor(x0/cell), ph = fract(x0/cell); vec4 hh = hs4(vec2(id, above ? 3.0 : 4.0));
    float grow = (above ? LASH*(.45 + .75*smoothstep(-.7, .75, s0)) : LASH*.34*smoothstep(-.3, .5, s0))*(.62 + .55*hh.x)*(1.0 - smoothstep(.93, 1.0, abs(s0))), line = (above ? LINE*(.45 + .90*smoothstep(-.8, .8, s0)) : LINE*.30)*(1.0 - .7*smoothstep(.90, 1.06, abs(s)));
    float thorn = 1.0 - abs(ph - .5)*2.0, len = grow*pow(sat((thorn - .38)/.62), .55);
    float ink = fill(h - max(line, len), e*1.5)*step(abs(s0), 1.0)*(1.0 - smoothstep(.0, .035, out1));
    k = mix(k, LASHC*(1.0 - .5*h/max(grow, .01)), ink*(above ? 1.0 : .85)); u2 = mix(u2, .30, ink);
    c = mix(k, ball, cover); under = mix(u2, under, cover);
  }
#ifdef OVERC
  c = overc(p, gaze, open, in1, c);
#endif
  return max(c, 0.0);
}

void main(){
  float big = R.y/1080.0; vec2 cell = max(floor(vec2(6.0, 10.0)*big + .3), vec2(2.0, 3.0)), px = gl_FragCoord.xy - floor(R*.5);
  vec2 id = floor(px/cell), u = px/cell - id; u.y = 1.0 - u.y; vec4 h = hs4(id + 300.0);
  float fit = max(1.0, 1.62*R.y/R.x)/R.y;                            // a narrow or upright screen: the whole eye still fits
  vec2 p = px*fit; P0 = p; PX = fit; vec2 to = (M - .5)*R*fit; tap = clamp(TAP.x, 0.0, 2.0); hold = TAP.z;
#ifdef PLACE
  vec4 at = place(p); p = (p - at.xy)/at.z; to -= at.xy; seed = at.w; PX /= at.z;
#endif
  near = exp(-dot(to, to)*4.0); p = rot(roll)*p; to = rot(roll)*to; p.x *= flip; to.x *= flip;

  // where it looks: to the cursor, like a ball a little behind the glass; now and then a small quick jump
  to *= 1.25; vec2 gaze = GAZE*to/sqrt(1.0 + 2.6*dot(to, to))*vec2(.92, to.y < 0.0 ? .50 : .62);
  float jt = floor(T*.55 + seed*3.0); gaze += (vec2(hsf(jt), hsf(jt + 70.0)) - .5)*.022;
  float bt = T/(BLINK) + seed*.37, bk = floor(bt), bf = (bt - bk)*(BLINK), twice = step(.80, hsf(bk + 11.0 + seed*13.0));
  float shut = smoothstep(.0, .12, bf)*(1.0 - smoothstep(.17, .75, bf)); shut = max(shut, twice*smoothstep(.55, .66, bf)*(1.0 - smoothstep(.70, .95, bf)));
  since = bf < .15 ? bf + (BLINK) - .15 : bf - .15; blinks = bf < .15 ? bk - 1.0 : bk;
  spin = TAU*(SPIN)*exp(-since*1.5) + T*(IDLE) + (REV)*TAP.y;

  float fl = floor(T*.09), ft = T*.09 - fl; lamp1 = 1.0 - .85*step(.55, hsf(fl + 61.0))*smoothstep(.0, .05, ft)*(1.0 - smoothstep(.16, .30, ft)); gaze += .0035*vec2(sin(T*31.0), sin(T*37.0))*near;
  vec3 c = eye(p, gaze, (1.0 - shut)*(REST)*(.90 + .10*near));

  // the code: every row runs at its own pace, the neighbours to the other side; single signs jump by themselves
  float row = id.y; vec4 rh = hs4(vec2(row, 77.0)); float run = floor(T*(.35 + 1.1*rh.y) + rh.z*64.0)*(rh.x > .5 ? 1.0 : -1.0);
  int g = code(int(rh.w*7.999), int(id.x + run)); float hop = floor(T*(.3 + h.y*.9) + h.z*9.0); vec4 j = hs4(id + vec2(hop*31.0, 11.0));
  if (g == 0) g = j.x < .5 ? 4 : 6; if (j.x > .86) g = 26 + int(j.y*1.99); if (j.z < .8*smoothstep(.45, 1.15, luma(c))) g = 59 - int(j.y*4.99);
  float m = cell.x < 4.5 ? .42 + .22*(h.x - .5) : sign57(g, u, clamp(1.5/cell.x*3.0, .12, .5));
  c *= under + (1.62 - under*.55)*m*(.84 + .32*h.w);
  gl_FragColor = vec4(c, 1.0);
}