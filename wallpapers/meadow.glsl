// Summer meadow  |  Yamato Desktop

void main(){
    vec2 p = (gl_FragCoord.xy - .5*R) / R.y;
    float t = T;
    float up=sat((p.y+.1)/.6);
    vec3 c=mix(vec3(.68,.88,.96),vec3(.17,.48,.86),pow(up,.8));
    vec2 sun=p-vec2(-.55,.4); c+=vec3(.5,.42,.24)*ydHalo(sun,.42);
    for(int i=0;i<2;i++){
        float f=float(i); vec2 q=vec2(p.x*(1.5-.45*f)+t*(.0045+.004*f)+f*4.7,(p.y-.05-.055*f)*(2.6-.5*f));
        float base=fbmN(q*1.9,6), top=fbmN(q*1.9+vec2(-.05,.1),6);
        float room=smoothstep(-.05,.18,q.y)*(1.-smoothstep(.62,1.15,q.y));
        float d=smoothstep(.53,.66,base+.1*room-.05);
        vec3 cloud=mix(vec3(.62,.74,.88),vec3(1.12,1.1,1.05),sat(.62+4.6*(base-top)));
        c=mix(c,cloud,d*room*(.72+.26*f));
    }
    for(int i=0;i<4;i++){
        float f=float(i), e=-.02-.085*f+(.06+.012*f)*sin(p.x*(1.9+.35*f)+f*2.2+.5)+.018*vn(vec2(p.x*3.4+f*5.,f));
        float d=p.y-e;
        if(i<3){ float k=(150.-34.*f); vec2 w=vec2(p.x,d); float wood=smoothstep(.45,.7,vn(vec2(p.x*7.+f*13.,f*3.)));
            float tree=cover(d-(.004+.019*sqrt(vn(vec2(p.x*k*.7,f*9.)))+.004*vn(vec2(p.x*k*3.,f*9.)))*wood*(1.+.4*f),2.*pxl());
            c=mix(c,mix(vec3(.36,.62,.58),vec3(.09,.32,.17),f*.45),tree*step(0.,d)); }
        vec3 near=mix(vec3(.55,.8,.52),vec3(.23,.58,.17),f*.33);
        near+=.13*vec3(.9,.8,.2)*(vn(vec2(p.x*9.-.06*t,d*34.+f*9.))-.4);
        float wind=smoothstep(.45,.8,vn(vec2(p.x*3.5-.22*t,d*9.+f*4.)));
        near=near*(1.-.55*sat(-d*2.6))+vec3(.22,.24,.05)*wind*(.35+.2*f)+vec3(.3,.3,.1)*ydWave(d,.02)*.5;
        float shade=smoothstep(.5,.72,vn(vec2(p.x*1.3-.012*t+f*2.,f*1.7))); near*=1.-.2*shade;
        c=mix(c,near,cover(d,1.4*pxl()));
    }
    for(int i=0;i<4;i++){
        float f=float(i), k=54.-9.*f, base=-.40-.032*f;
        float wind=.017*sin(t*.62+p.x*4.+f)+.005*sin(t*1.7+p.x*9.), gx=p.x-wind*pow(max(p.y-base+.02,0.)/.1,2.);   // the wind moves the whole row, so no blade leaves its place
        for(int j=-1;j<=1;j++){
            float id=floor(gx*k)+float(j); vec4 h=hs4(vec2(id,f*17.+3.));
            float x0=(id+.5+.5*(h.x-.5))/k, tall=(.055+.07*h.y)*(1.+.3*f), y=(p.y-base+.02)/tall;
            if(y>1.22) continue;
            float bend=.2*(h.z-.5)*tall;
            float x=gx-x0-bend*y*y, thick=.0026+.0008*f;
            vec3 blade=mix(vec3(.07,.28,.08),vec3(.45,.76,.2),sat(y))*(.82+.4*h.w);
            c=mix(c,blade,step(y,1.)*cover(abs(x)-thick*(1.-.8*sat(y)),1.4*pxl()));
            if(h.w>.62){
                vec2 o=vec2(p.x-wind*pow(tall/.1,2.)-x0-bend,p.y-base+.02-tall); float an=atan(o.y,o.x), rr=length(o), petal=.0072+.0024*f;
                vec3 tint=h.w>.88?vec3(.98,.3,.27):h.w>.75?vec3(1.02,.99,.95):vec3(.62,.5,1.02);
                c=mix(c,tint*(.72+.4*sat(rr/petal)),cover(rr-petal*(.74+.26*cos(an*6.)),1.5*pxl()));
                c=mix(c,vec3(1.1,.78,.18),cover(rr-petal*.3,1.5*pxl()));
            }
        }
    }
    gl_FragColor = vec4(ydFinish(c,p),1.);
}
