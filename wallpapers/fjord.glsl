// Mirror lake  |  Yamato Desktop

void main(){
    vec2 uv = gl_FragCoord.xy / R;
    vec2 p = (gl_FragCoord.xy - .5*R) / R.y;
    float t = T;
    float water=-.105;
    vec2 q=vec2(p.x,abs(p.y-water));
    if(p.y<water){
        float ripple=vn(p*vec2(17,350)+vec2(.5*t,1.7*t))*.62+vn(p*vec2(41,140)+vec2(-.7*t,1.1*t))*.38-.5;
        q+=vec2(.075,.026)*ripple*sqrt(q.y);
    }
    vec3 c=mix(vec3(.91,.65,.52),vec3(.07,.24,.36),smoothstep(0.,.56,q.y));
    c+=ydHalo(q-vec2(-.17,.175),.28)*vec3(.42,.22,.13);
    for(int i=0;i<4;i++){
        float f=float(i);
        float h=.15-f*.067+abs(q.x+.14)*(.21+.10*f)+.18*(fbmN(vec2(q.x*4.+f,12.+5.*f),5)-.45);
        float detail=fbm3(q*vec2(62,18)+vec2(q.y*23.,f));
        vec3 rock=mix(vec3(.33,.45,.51),vec3(.019,.108,.129),f/3.);
        float snow=smoothstep(.21,.25,q.y+.12*(detail-.5)-.1*abs(q.x+.14));
        if(i<2) rock=mix(rock,vec3(.97,.86,.78),snow);
        rock+=.1*(detail-.5)+.23*exp(-q.y*12.);
        float forest=i<2?0.:ydPines(q-vec2(0,h),115.-f*15.,f*27.);
        c=mix(c,rock,max(cover(q.y-h,pxl()),forest*step(h,q.y)));
    }
    c+=vec3(.16,.15,.12)*ydWave(q.y-.026,.032)*fbm3(q*vec2(5,56)+vec2(-t*.05,3.));
    for(int i=0;i<2;i++){ float f=float(i); c=mix(c,vec3(.80,.72,.68)*(1.-.25*f),(.62-.16*f)*smoothstep(.38,.80,fbmN(vec2(q.x*(2.4+f)-t*(.055+.03*f)+7.*f,q.y*13.+.03*t),4))*exp(-pow((q.y-.050+.018*f)/.045,2.))); }   // fog drifts along the shore
    if(p.y<water)c=mix(c,vec3(.015,.145,.17),.28+q.y*1.25);
    if(p.y<water){ float gl=vn(vec2(p.x*130.,p.y*420.-t*2.4))*vn(vec2(p.x*60.+5.,p.y*240.+t*1.6)); c+=vec3(1.5,.86,.55)*smoothstep(.40,.62,gl)*exp(-pow((p.x+.17)/(.05+.5*(water-p.y)),2.))*.8; }   // the evening glitters on the water
    else for(int i=0;i<6;i++){ float f=float(i); vec2 o=vec2(mod(.024*t+f*.024+1.05,2.3)-1.15,.27+.012*f*(f-2.5)+.012*sin(.5*t+f)); c=mix(c,vec3(.03,.11,.15),.8*ydBird((p-o)*70.,sin(4.4*t+f*1.7))); }
    float bank=-.44+.35*abs(p.x)-.11*vn(vec2(9.*p.x,12.));
    c=mix(c,vec3(.012,.063,.075),max(cover(p.y-bank,pxl()),ydPines(p-vec2(0,bank),18.,88.)*step(bank,p.y)));
    gl_FragColor = vec4(ydFinish(c,p),1.);
}
