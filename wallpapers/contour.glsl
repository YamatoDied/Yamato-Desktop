// Elevation  |  Yamato Desktop

void main(){
    vec2 uv = gl_FragCoord.xy / R;
    vec2 p = (gl_FragCoord.xy - .5*R) / R.y;
    float t = T;
    vec2 q=rot(-.67)*p;
    float f=fbm3(q*2.+vec2(.019*t,.002*t));
    float v=16.*(f+q.x*.23+.23*sin(5.*q.y+f*7.-.085*t));
    float w=clamp(fwidth(v),.025,.38);
    vec3 c=mix(vec3(.016,.086,.092),vec3(.04,.265,.247),sat(f*1.23));
    float l=abs(fract(v)-.5),d=abs(fract((v+2.)/5.)-.5)*5.;
    c+=vec3(.22,.53,.41)*cover(l-.036,w);
    c=mix(c,vec3(.97,.74,.37),cover(d-.061,w));
    c+=vec3(.32,.21,.1)*ydWave(d,.19);
    gl_FragColor = vec4(ydFinish(c,p),1.);
}
