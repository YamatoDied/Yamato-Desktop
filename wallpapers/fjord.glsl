// Mirror lake  |  Yamato Desktop

void main(){
    vec2 uv = gl_FragCoord.xy / R;
    vec2 p = (gl_FragCoord.xy - .5*R) / R.y;
    float t = T;
    float water=-.105;
    vec2 q=vec2(p.x,abs(p.y-water));
    if(p.y<water){
        float ripple=vn(p*vec2(17,350)+vec2(.16*t,.39*t))-.5;
        q+=vec2(.045,.016)*ripple*sqrt(q.y);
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
    if(p.y<water)c=mix(c,vec3(.015,.145,.17),.28+q.y*1.25);
    float bank=-.44+.35*abs(p.x)-.11*vn(vec2(9.*p.x,12.));
    c=mix(c,vec3(.012,.063,.075),max(cover(p.y-bank,pxl()),ydPines(p-vec2(0,bank),18.,88.)*step(bank,p.y)));
    gl_FragColor = vec4(ydFinish(c,p),1.);
}
