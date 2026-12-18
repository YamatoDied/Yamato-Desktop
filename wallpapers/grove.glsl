// Bamboo grove  |  Yamato Desktop

void main(){
    vec2 uv = gl_FragCoord.xy / R;
    vec2 p = (gl_FragCoord.xy - .5*R) / R.y;
    float t = T;
    vec3 c=mix(vec3(.032,.22,.186),vec3(.69,.79,.405),ydHalo(p-vec2(-.14,.28),.60));
    for(int i=0;i<6;i++){
        float f=float(i), s=1.8+(5.-f)*.88;
        float x=(p.x+p.y*.062*cos(f*15.)+.007*sin(t*.43+f)*uv.y)*s+7.*f;
        float id=floor(x), u=fract(x)-.5;
        vec4 r=hs4(vec2(id,f));
        u+=(r.x-.5)*.6;
        float y=fract((p.y+f)*(3.7+r.y)+r.w);
        float radius=.041+.039*r.w+.013*ydWave(y-.47,.026);
        vec3 col=mix(vec3(.24,.476,.27),vec3(.012,.088,.092),f*.20);
        col+=vec3(.074,.115,.033)*ydWave(u-.027,.031)+.092*ydWave(y-.47,.006);
        c=mix(c,col,cover((abs(u)-radius)/s,pxl())*step(.24,r.z));
        vec2 l=rot(.53+.22*sin(t*.72+f))*vec2(u,y-.54);
        float leaf=smoothstep(.0,.07,l.x)*cover((abs(l.y)-.027*sin(sat(l.x/.337)*PI))/s,pxl());
        c=mix(c,col*.85,leaf*step(.24,r.z));
    }
    c+=vec3(.26,.22,.065)*ydHalo(p-vec2(-.16,.33),.4)*(.3+.7*vn(vec2(21.*(p.x-p.y*.57)+t*.055,5.)));
    gl_FragColor = vec4(ydFinish(c,p),1.);
}
