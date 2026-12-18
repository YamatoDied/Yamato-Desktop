// Deep in the pines  |  Yamato Desktop

void main(){
    vec2 uv = gl_FragCoord.xy / R;
    vec2 p = (gl_FragCoord.xy - .5*R) / R.y;
    float t = T;
    vec3 c=mix(vec3(.168,.296,.34),vec3(.57,.73,.71),uv.y);
    vec2 lamp=p-vec2(.19,.26);
    c+=vec3(.31,.21,.10)*ydHalo(lamp,.35)+.27*ydDisk(lamp,.065);
    for(int i=0;i<7;i++){
        float f=float(i), w=112.*pow(.68,f);
        float edge=.142-.124*f+.109*sin(3.4*p.x+f*1.7)+.115*vn(vec2(p.x*5.,f));
        vec2 q=vec2(p.x+.002*sin(.57*t+p.x*11.+f)*smoothstep(edge,edge+.2,p.y),p.y-edge);
        float mask=max(cover(q.y,pxl()*2.),ydPines(q,w,23.*f)*step(0.,q.y));
        vec3 wood=mix(vec3(.34,.53,.55),vec3(.012,.059,.088),f*.16);
        float mist=fbm3(vec2(p.x*4.+.039*t,p.y*14.+5.*f));
        wood+=.135*mist*(1.-f*.12);
        c=mix(c,wood,mask);
        c+=vec3(.27,.32,.32)*ydWave(q.y-.018,.095)*mist*(1.-f*.127);
    }
    c+=.08*smoothstep(.45,.8,vn(vec2((p.x-.45*p.y)*19.+.08*t,2.)))*ydHalo(lamp,.57);
    gl_FragColor = vec4(ydFinish(c,p),1.);
}
