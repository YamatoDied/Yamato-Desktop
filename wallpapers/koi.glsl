// Koi pond  |  Yamato Desktop

float fish(vec2 q, float beat, out vec2 b){
    q.y-=.105*sin(q.x*2.5+beat)*smoothstep(.75,-1.2,q.x); b=q;
    float w=.235*sqrt(sat((1.-q.x)*1.9))*smoothstep(-1.12,.5,q.x)*1.06+.02;
    float d=max(abs(q.y)-w,abs(q.x)-1.);
    return d;
}
void main(){
    vec2 p = (gl_FragCoord.xy - .5*R) / R.y;
    float t = T;
    vec2 wob=vec2(vn(p*5.+.13*t),vn(p*5.+vec2(7.,-.11*t)))-.5, w=p+.012*wob;
    float bed=fbmN(w*3.2+4.,5);
    vec3 c=mix(vec3(.012,.12,.145),vec3(.045,.31,.3),bed*.9+.25*(p.y+.2));
    c+=vec3(.02,.1,.08)*smoothstep(.55,.8,vn(w*11.))*.5;
    vec2 z=w*4.2; float ca=0.; for(int i=0;i<3;i++){ z+=vec2(cos(.21*t+z.y*1.25+float(i)),sin(.17*t+z.x*1.35)); ca+=pow(1.-abs(sin(z.x+z.y*.6)),7.); }
    c+=vec3(.12,.34,.27)*ca*.24;
    for(int i=0;i<7;i++){
        float f=float(i); vec4 h=hs4(vec2(f,23.)); float s=.075+.045*h.x, v=(.033+.018*h.y)*(h.z>.5?1.:-1.), a=t*v+f*2.1;
        vec2 rad=vec2(.36+.42*h.w,.14+.2*h.y), mid=vec2(.45*(h.x-.5),.16*(h.z-.5));
        vec2 o=mid+vec2(cos(a)*rad.x,sin(a+.5*sin(a*.7+f))*rad.y), a2=vec2(a+.06*sign(v),0.), o2=mid+vec2(cos(a2.x)*rad.x,sin(a2.x+.5*sin(a2.x*.7+f))*rad.y), dir=normalize(o2-o);
        mat2 m=mat2(dir.x,-dir.y,dir.y,dir.x); vec2 q=m*(w-o)/s, b; float px=2.*pxl()/s;
        if(dot(q,q)>4.5) continue;
        vec2 qs=m*(w-o-vec2(.012,-.024))/s, bs; float beat=-t*(1.15+.5*h.x)+f*2.;
        c*=1.-.42*cover(fish(qs,beat,bs),.28);
        float d=fish(q,beat,b), y=abs(b.y);
        float tail=max(abs(y-.15*sat((-b.x-.86)*2.3))-.15*sat((-b.x-.8)*2.6)*(1.-sat((-b.x-1.35)*2.8)),max(b.x+.86,-1.72-b.x));
        vec2 g=vec2(b.x-.34,y-.2); g=rot(.75)*g; float fin=length(g*vec2(1.,2.4)-vec2(-.17,0.))-.17;
        vec2 g2=vec2(b.x+.36,y-.13); g2=rot(.6)*g2; float fin2=length(g2*vec2(1.,2.6)-vec2(-.1,0.))-.1;
        vec3 white=vec3(.97,.93,.88), red=h.w<.4?vec3(1.05,.31,.09):h.w<.7?vec3(1.06,.56,.12):vec3(.9,.16,.1);
        float patch_=smoothstep(.47,.54,vn(b*vec2(2.3,2.9)+f*7.+3.)), ink=h.y>.6?smoothstep(.66,.71,vn(b*vec2(4.,5.)+f*3.)):0.;
        vec3 body=mix(white,red,h.x>.84?1.:patch_); body=mix(body,vec3(.09,.09,.12),ink);
        body*=.62+.42*sqrt(sat(1.-y/.24)); body+=.2*smoothstep(.05,.0,abs(b.y-.03))*smoothstep(-.7,.4,b.x)+.06*vn(b*vec2(26.,30.));
        vec3 finc=mix(mix(white,red,.3),c,.42)*(.92+.14*sin((b.x*.35+y*1.9)*60.));
        c=mix(c,finc,.72*max(cover(tail,px*1.4),max(cover(fin,px*1.4),cover(fin2,px*1.4))));
        c=mix(c,body,cover(d,px));
        c=mix(c,vec3(.03),cover(length(vec2(b.x-.74,y-.125))-.034,px));
    }
    c=mix(c,vec3(.03,.24,.25),.13);
    for(int i=0;i<4;i++){
        float f=float(i), a=fract(t*.021*(1.+.2*f)+f*.27); vec2 o=vec2(hsf(floor(t*.021*(1.+.2*f)+f*.27)+f*7.)*1.6-.8,hsf(floor(t*.021*(1.+.2*f)+f*.27)+f*13.+5.)*.8-.4);
        float r=length(p-o); c+=vec3(.3,.5,.46)*(1.-a)*(1.-a)*(exp(-pow((r-a*.2)/.0035,2.))+.5*exp(-pow((r-a*.14)/.003,2.)))*.6;
    }
    for(int i=0;i<11;i++){
        float f=float(i); vec4 h=hs4(vec2(f,71.)); float rr=.05+.055*h.x; bool left=(i&1)==0;
        vec2 o=(left?vec2(-.83,.3):vec2(.8,-.33))+vec2((h.y-.5)*.62,(h.z-.5)*.36)+.004*vec2(sin(t*.2+f),cos(t*.17+f*2.)), q=p-o;
        float r=length(q); if(r>rr*1.6) { continue; }
        float an=atan(q.y,q.x)-h.w*TAU+.02*sin(t*.15+f), slit=abs(mod(an+PI,TAU)-PI);
        vec2 sq=q-vec2(.008,-.013); c*=1.-.34*cover(length(sq)-rr,.02);
        float edge=max(length(q)-rr*(1.+.02*sin(an*9.)),(.17-slit)*r);
        vec3 pad=mix(vec3(.09,.36,.17),vec3(.32,.62,.25),.35+.5*h.y+.35*(q.y-q.x)/rr);
        pad*=.88+.16*smoothstep(.0,.12,abs(fract(an*2.228)-.5)*2.*r/rr); pad+=vec3(.12,.18,.06)*smoothstep(.86,.99,r/rr);
        c=mix(c,pad,cover(edge,1.5*pxl()));
    }
    for(int i=0;i<2;i++){
        vec2 q=p-(i==0?vec2(-.735,.262):vec2(.665,-.29)); float s=i==0?.062:.048, r=length(q)/s, an=atan(q.y,q.x);
        if(r>1.4) continue;
        c*=1.-.28*cover(length(q-vec2(.006,-.01))/s-.92,.25);
        for(int j=0;j<4;j++){
            float f=float(j), len=1.-.2*f, k=8.-f, pa=abs(fract(an*k/TAU+f*.37)-.5)*2., e=r-len*(1.-.42*pow(pa,2.4));
            vec3 petal=mix(vec3(.93,.36,.6),vec3(1.06,.86,.93),sat(r/len*.9-.08*f))*(.86+.14*(1.-pa))*(1.-.18*smoothstep(-.12,.0,e));
            c=mix(c,petal,cover(e,1.5*pxl()/s));
        }
        c=mix(c,vec3(1.12,.8,.24)*(.8+.3*vn(q/s*19.)),cover(r-.19,1.5*pxl()/s));
    }
    gl_FragColor = vec4(ydFinish(c,p),1.);
}
