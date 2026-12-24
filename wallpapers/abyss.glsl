// Bioluminescence  |  Yamato Desktop

void main(){
    vec2 uv = gl_FragCoord.xy / R;
    vec2 p = (gl_FragCoord.xy - .5*R) / R.y;
    float t = T;
    vec3 c=mix(vec3(.013,.022,.102),vec3(.015,.388,.48),pow(sat(uv.y),3.));
    c+=vec3(.028,.16,.18)*vn(vec2((p.x-.29*p.y)*15.+t*.14,2.))*uv.y*uv.y;
    for(int j=0;j<3;j++){
        float f=float(j), time=t*.68+f*7.;
        vec2 pos=vec2(.22-.52*sin(f*2.)+.032*sin(time*.32),.11-.14*f+.063*sin(time*.49));
        vec2 q=rot(.19*sin(time*.39)+.24*f)*(p-pos)*(1.+f*.75);
        q.x*=1.+.07*sin(time*2.);
        vec3 a=mix(vec3(.12,1.,1.25),vec3(.9,.5,1.2),.45*f);
        float r=length(q*vec2(1.,1.25));
        float bell=max(r-.117,-q.y-.012-.005*cos(128.*q.x));
        c+=a*(.096*ydHalo(q,.17)+.43*ydWave(bell,.008)+cover(bell,pxl())*(.16+.086*cos(119.*q.x)));
        for(int i=0;i<9;i++){
            float n=float(i)-4.;
            float x=q.x-.016*n-.018*sin(28.*q.y+time+n*.42)*sin(q.y*12.);
            c+=a*ydWave(x,.0027)*(1.-smoothstep(-.06,.014,q.y))*smoothstep(-.384+.13*hsf(n),.016,q.y)*.69;
        }
    }
    vec2 g=(p-vec2(.012*sin(t*.18),t*.013))*23.;
    c+=vec3(.29,.69,.83)*ydHalo(fract(g)-.22-.56*hs4(g).yz,.037)*hs(g);
    gl_FragColor = vec4(ydFinish(c,p),1.);
}
