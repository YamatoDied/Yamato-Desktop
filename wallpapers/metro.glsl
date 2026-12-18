// After midnight  |  Yamato Desktop

void main(){
    vec2 uv = gl_FragCoord.xy / R;
    vec2 p = (gl_FragCoord.xy - .5*R) / R.y;
    float t = T;
    float horizon=-.237, y=abs(p.y-horizon), water=max(0.,horizon-p.y);
    float wave=vn(p*vec2(11.,322.)+vec2(t*.3,-t*.41));
    float x=p.x+water*.25*(wave-.5);
    vec3 c=mix(vec3(.75,.206,.344),vec3(.012,.035,.118),smoothstep(.095,.69,y));
    c+=.19*ydHalo(vec2(x-.22,y-.39),.29);
    c+=.72*ydDisk(vec2(x-.22,y-.39),.087);
    for(int i=0;i<4;i++){
        float f=float(i), zoom=22.-4.*f;
        float id=floor(x*zoom+f), u=fract(x*zoom+f)-.5;
        vec4 r=hs4(vec2(id,3.+f));
        float roof=.041+r.x*r.x*(.47-.095*f)+.032*(3.-f);
        float d=max((abs(u)-.46)/zoom,y-roof);
        vec3 shadow=mix(vec3(.218,.116,.26),vec3(.01,.027,.076),f/3.);
        vec2 g=vec2(u*7.,y*66.);
        float lit=step(.55,hs(floor(g)+id*34.+f));
        vec3 lamp=mix(vec3(1.4,.49,.24),vec3(.12,.84,1.2),r.w);
        shadow+=lamp*(lit*ydBox(fract(g)-.5,vec2(.30,.176),0.)*(.16+.58*r.z));
        shadow+=lamp*step(.77,r.y)*ydWave(abs(u)-.414,.042)*.95;
        c=mix(c,shadow,cover(d,pxl()));
        c+=vec3(1.55,.09,.1)*ydHalo(vec2(u/zoom,y-roof),.0023)*(.6+.4*sin(t*2.7+r.x*9.));
    }
    if(water>0.)c=mix(c*(.4+wave),vec3(.008,.036,.093),.20+water*1.9);
    c+=vec3(.24,.11,.18)*ydWave(y,.01);
    gl_FragColor = vec4(ydFinish(c,p),1.);
}
