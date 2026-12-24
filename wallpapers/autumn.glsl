// Golden autumn  |  Yamato Desktop

void main(){
    vec2 p = (gl_FragCoord.xy - .5*R) / R.y;
    float t = T;
    vec2 s=p-vec2(.12,.1);
    vec3 c=mix(vec3(.98,.72,.38),vec3(.95,.82,.58),sat(p.y+.5))+vec3(.55,.36,.14)*ydHalo(s,.36);
    for(int i=0;i<5;i++){
        float f=float(i)*1.25, n=f/5., k=9.5-1.35*f, x=p.x*k+f*3.7, id=floor(x);
        float floorY=-.115-.052*f+.02*sin(p.x*(2.6+f)+f*2.);
        vec3 bark=mix(vec3(.74,.46,.27),vec3(.13,.07,.075),pow(n,.8));
        float trunk=0.;
        for(int j=-1;j<=1;j++){ vec4 h=hs4(vec2(id+float(j),f*13.)); if(h.x>.66) continue; float cx=id+float(j)+.5+.6*(h.y-.5)+.32*(h.z-.5)*(p.y-floorY)*k*.35;
            float wide=(.05+.055*h.w)*(1.+.7*exp(-max(p.y-floorY,0.)*26.)); trunk=max(trunk,cover((abs(x-cx)-wide)/k,1.6*pxl())); }
        c=mix(c,bark*(.86+.28*vn(vec2(x*9.,p.y*16.))),trunk*step(floorY-.01,p.y));
        float sway=.006*sin(t*.33+p.x*4.+f), crown=.12+.032*f+.075*sin(p.x*(3.1+.6*f)+f*1.7);
        if(p.y>crown-.34){
        vec2 q=vec2(p.x+sway,p.y)*(7.+1.3*f)+f*19.; float grainy=fbmN(q*4.3,3), leaf=.6*fbmN(q,3)+.4*grainy;
        float full=smoothstep(.0,.085,leaf-.52+1.5*(p.y-crown));
        vec3 tone=mix(vec3(1.12,.72,.23),vec3(.82,.23,.09),sat(.25+.8*vn(vec2(p.x*2.3+f*5.,f*2.))-.25+.3*n));
        tone=mix(tone,tone*.36,n*.72)*(.55+.95*grainy); tone=mix(tone,vec3(1.08,.8,.42),(1.-n)*.42);
        c=mix(c,tone,full*.96);
        }
        float d=p.y-floorY;
        if(d<.01) c=mix(c,mix(vec3(1.,.63,.26),vec3(.36,.13,.06),n)*(.62+.72*fbm3(vec2(p.x*(30.-3.*f),d*(74.-8.*f)+f*7.))),cover(d,2.*pxl()));
        c+=vec3(.46,.29,.12)*exp(-abs(d)*13.)*(1.-n)*.55*fbm3(vec2(p.x*3.+.03*t,p.y*7.+f));
    }
    float beam=atan(p.x-.34,.78-p.y), ray=vn(vec2(beam*15.+.02*t,1.))*vn(vec2(beam*37.-.03*t,5.));   // the sun stands above the leaves
    c+=vec3(.92,.62,.3)*ray*ydHalo((p-vec2(.08,.02))*vec2(1.,.8),.46)*.62;
    for(int i=0;i<22;i++){
        float f=float(i); vec4 h=hs4(vec2(f,5.)); float lap=h.x+t*(.0085+.008*h.y), y=.56-1.12*fract(lap), z=.0065+.0095*h.z*h.z;
        vec2 o=vec2((hsf(floor(lap)+f*17.)-.5)*1.95+.055*sin(t*.42+f*2.)+.05*(0.5-y),y), q=rot(t*(.35+.5*h.w)+f*2.)*(p-o)/z; q.y/=.35+.65*abs(cos(t*(.5+.4*h.y)+f));
        if(dot(q,q)>4.) continue;
        float a=atan(q.y,q.x), e=length(q)-(.52+.42*pow(abs(cos(a*2.5)),1.5));
        vec3 l=mix(vec3(1.15,.62,.14),vec3(.86,.2,.08),h.w)*(.85+.3*sat(q.x+.5));
        c=mix(c,l,cover(e,2.*pxl()/z)*.95);
    }
    gl_FragColor = vec4(ydFinish(c,p),1.);
}
