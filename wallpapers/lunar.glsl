// Lunar dunes  |  Yamato Desktop

void main(){
    vec2 uv = gl_FragCoord.xy / R;
    vec2 p = (gl_FragCoord.xy - .5*R) / R.y;
    float t = T;
    vec2 q=p-vec2(-.24,.105);
    vec3 c=mix(vec3(.569,.318,.558),vec3(.036,.045,.17),smoothstep(-.19,.52,p.y));
    c+=.7*starField(p*R.y,13.,.23,.68);
    { float lap=t*.13, a=fract(lap); vec4 h=hs4(vec2(floor(lap),5.)); vec2 g=rot(-.50)*(p-vec2(h.x*1.3-.35,.44-.16*h.y))+vec2(a*3.2,0.); c+=vec3(1.,.86,.98)*1.7*smoothstep(0.,.05,a)*(1.-smoothstep(.16,.34,a))*(ydWave(g.y,.0017)*exp(-abs(g.x)*6.)*smoothstep(-.005,0.,g.x)+ydHalo(g,.004)); }
    float m=ydDisk(q,.184);
    c+=vec3(.16,.12,.27)*ydHalo(q,.31)*(1.+.18*sin(t*.5));
    float edge=smoothstep(.169,.178,length(q-vec2(.077,.046)));
    c=mix(c,vec3(.36,.247,.46)+vec3(.73,.60,.48)*edge+.079*fbm3(q*16.+.01*t),m);
    c=mix(c,vec3(.56,.36,.60),.40*smoothstep(.50,.80,fbmN(vec2(p.x*1.5-t*.028,p.y*9.),4))*smoothstep(-.15,.05,p.y)*smoothstep(.38,.10,p.y));
    for(int i=0;i<6;i++){
        float f=float(i);
        float h=-.148-.065*f+.065*sin(4.*p.x+f*1.1+.075*t)+.056*cos(p.x*3.57-f);
        float d=p.y-h;
        vec3 col=mix(vec3(.493,.32,.637),vec3(.021,.025,.111),.2*f);
        col+=vec3(.28,.12,.18)*ydWave(d,.026)*(.5+.5*sin(p.x*4.+f));
        float rip=sin(-d*320./(1.+f*.5)+3.*sin(p.x*9.+f)+1.2*vn(vec2(p.x*30.,f))); col*=1.+.055*rip*exp(d*9.);
        c=mix(c,col,cover(d,pxl()));
        c+=vec3(.78,.56,.80)*.30*smoothstep(.50,.85,vn(vec2(p.x*9.-t*(.75+.1*f),d*70.+f*7.)))*exp(-abs(d-.006)*85.)*smoothstep(.35,.7,vn(vec2(p.x*2.-t*.12,f*4.)));   // the wind takes the sand off the crests
    }
    gl_FragColor = vec4(ydFinish(c,p),1.);
}
