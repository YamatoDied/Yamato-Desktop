// Balloons at dawn  |  Yamato Desktop

void main(){
    vec2 p = (gl_FragCoord.xy - .5*R) / R.y;
    float t = T;
    float up=sat((p.y+.25)/.75);
    vec3 c=mix(vec3(1.05,.74,.56),vec3(.94,.6,.62),smoothstep(0.,.35,up));
    c=mix(c,vec3(.44,.5,.77),smoothstep(.3,1.,up));
    vec2 s=p-vec2(-.42,-.03); c+=vec3(.55,.34,.16)*ydHalo(s,.4); c=mix(c,vec3(1.4,1.14,.84),ydDisk(s,.062));
    float veil=smoothstep(.48,.76,fbm3(vec2(p.x*1.4-.01*t,p.y*7.+3.))); c=mix(c,vec3(1.08,.8,.74),veil*.36);
    for(int i=0;i<4;i++){
        float f=float(i), k=2.6+.9*f, id=floor(p.x*k+f*.37);
        float e=-.105-.092*f+.045*sin(p.x*(2.+f)+f*1.9);
        for(int j=-1;j<=1;j++){ vec4 h=hs4(vec2(id+float(j),f*11.+2.)); float x=abs(p.x*k+f*.37-id-float(j)-.5-.4*(h.x-.5)); if(h.y>.36) e=max(e,-.17-.09*f+(.13+.11*h.z)*(1.-pow(sat(x*(1.7+h.w)),.72))); }
        e+=.007*vn(vec2(p.x*46.,f*5.));
        float d=p.y-e;
        vec3 rock=mix(vec3(.86,.58,.58),vec3(.3,.2,.32),f*.33);
        rock+=vec3(.26,.13,.06)*ydHalo(vec2(p.x+.42,0.),.5)*(1.-.2*f)-.06*vn(vec2(p.x*30.,p.y*60.));
        c=mix(c,rock,cover(d,1.4*pxl()));
        float mist=fbm3(vec2(p.x*2.6+.034*t*(1.+f),p.y*9.+f*4.));
        c=mix(c,vec3(1.03,.75,.69),sat(exp(-max(p.y-e+.09,0.)*13.)*mist*(.95-.17*f))*step(d,.12));
    }
    for(int i=0;i<5;i++){ float f=float(i); vec2 o=vec2(mod(.028*t+f*.026+.4,2.3)-1.15,.05+.013*f*(f-2.)+.012*sin(.5*t+f)); c=mix(c,vec3(.36,.24,.36),.8*ydBird((p-o)*72.,sin(4.7*t+f*1.8))); }
    for(int i=0;i<8;i++){
        float f=float(i); vec4 h=hs4(vec2(f,41.)); float b=.024+.013*f*f*.17+.012*h.x;
        float lap=fract(h.y+t*.0034*(.6+h.z)+f*.137);
        vec2 o=vec2((fract(f*.618+.19)-.5)*1.62+.035*sin(t*.17+f*2.),mix(-.3,.62,lap)+.008*sin(t*.23+f)), q=(p-o)/b;
        if(abs(q.x)>1.3||q.y>1.3||q.y<-2.3) continue;
        float px=1.5*pxl()/b, cut=q.y>-.35?length(q)-1.:max(abs(q.x)-mix(.937,.26,sat((-.35-q.y)/.95)),-1.3-q.y);
        float nx=clamp(q.x/max(q.y>-.35?sqrt(max(1.-q.y*q.y,.02)):mix(.937,.26,sat((-.35-q.y)/.95)),.05),-1.,1.), gore=asin(nx)*2.55+.5;
        vec3 A1=h.w<.25?vec3(.93,.29,.25):h.w<.5?vec3(.98,.66,.24):h.w<.75?vec3(.29,.55,.75):vec3(.62,.36,.66), B1=h.z>.5?vec3(1.02,.92,.8):A1*.55+vec3(.36,.22,.2);
        float strip=smoothstep(.46,.54,abs(fract(gore*.5)*2.-1.)), belt=smoothstep(.04,.0,abs(q.y+.02)-.1);
        vec3 skin=mix(A1,B1,h.x>.45?strip:max(belt,strip*step(.52,q.y)));
        skin*=.58+.52*sat(.55-.62*q.x+.22*q.y); skin+=vec3(.4,.2,.08)*pow(sat(-q.x*.8+.15),2.);
        float burn=smoothstep(.93,1.,sin(t*.31+f*2.4)); skin+=vec3(.9,.45,.12)*burn*exp(-dot(q-vec2(0,-1.),q-vec2(0,-1.))*1.3);
        float far=sat((.075-b)*15.); vec3 air=mix(vec3(.98,.68,.62),vec3(.6,.57,.76),up); 
        float cord=max(cover(abs(abs(q.x)-mix(.16,.25,sat((q.y+1.75)/.45)))-.018,px),0.)*step(-1.76,q.y)*step(q.y,-1.28);
        c=mix(c,mix(vec3(.24,.16,.18),air,far*.6),cord*.8);
        c=mix(c,mix(vec3(.38,.22,.15)*(.8+.4*sat(-q.x*3.+.5)),air,far*.55),cover(max(abs(q.x)-.17,abs(q.y+1.89)-.15),px));
        c=mix(c,mix(skin,air,far*.5),cover(cut,px));
    }
    gl_FragColor = vec4(ydFinish(c,p),1.);
}
