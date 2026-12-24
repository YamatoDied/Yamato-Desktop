// Prismatic tiles  |  Yamato Desktop

void main(){
    vec2 uv = gl_FragCoord.xy / R;
    vec2 p = (gl_FragCoord.xy - .5*R) / R.y;
    float t = T;
    vec2 q=rot(.39)*p*6.;
    q.x+=q.y*.5;
    vec2 g=floor(q),v=fract(q);
    float top=step(1.,v.x+v.y);
    float key=hs(g+top*37.);
    float h=.5+.5*sin(.23*t+3.*p.x+5.*p.y+key*1.7);
    vec3 c=mix(vec3(.17,.19,.48),vec3(.66,.43,.85),h);
    c=mix(c,vec3(.93,.52,.58),sat((p.x-p.y)*.89+.24+.24*h));
    c=mix(c,vec3(.1,.65,.81),sat(.55-p.x-h*.55));
    c*=.73+.31*key+.11*top+.08*v.y;
    float d=min(min(min(v.x,v.y),min(1.-v.x,1.-v.y)),abs(1.-v.x-v.y));
    c+=vec3(.154,.122,.18)*ydWave(d,.017);
    gl_FragColor = vec4(ydFinish(c,p),1.);
}
