// Meteor shower  |  Yamato Desktop

void main(){
    vec2 uv = gl_FragCoord.xy / R;
    vec2 p = (gl_FragCoord.xy - .5*R) / R.y;
    float t = T;
    vec3 c=mix(vec3(.046,.03,.17),vec3(.144,.397,.608),sat(1.-uv.y));
    float cloud=fbmN(rot(.72)*p*vec2(2.,7.)+.011*t,5);
    c+=vec3(.317,.105,.357)*cloud*cloud;
    c+=starField(p*R.y,8.,.19,.64)+starField(p*R.y,33.,.42,1.);
    for(int i=0;i<6;i++){
        float f=float(i);
        float a=fract(t*.076+f*.171), k=smoothstep(.0,.12,a)*(1.-smoothstep(.27,.47,a));
        vec2 q=rot(-.57)*(p-vec2(hsf(f*3.)*1.45-.23,.48-.45*hsf(f*7.)) )+vec2(a*2.1,0.);
        c+=vec3(.77,.92,1.21)*k*(ydWave(q.y,.0015)*exp(-abs(q.x)*7.)*smoothstep(-.006,.0,q.x)+1.55*ydHalo(q,.0038));
    }
    float slope=-.37+.12*sin(p.x*4.)+.13*(fbm3(vec2(6.*p.x,7.))-.44);
    c=mix(c,vec3(.018,.024,.072),cover(p.y-slope,pxl()));
    gl_FragColor = vec4(ydFinish(c,p),1.);
}
