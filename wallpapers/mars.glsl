// Red planet  |  Yamato Desktop

float land(vec3 s){
    float v=0.,a=.5;
    for(int i=0;i<5;i++){ v+=a*vn3(s); s=s.yzx*2.07+vec3(1.7,4.1,2.9); a*=.5; }
    return v;
}
void main(){
    vec2 p = (gl_FragCoord.xy - .5*R) / R.y;
    float t = T;
    const float size=.335;
    vec2 q=p-vec2(.17,-.015);
    vec3 sun=normalize(vec3(-.74,.42,.44));
    float r=length(q), side=sat(.55+.62*dot(q/max(r,1e-4),normalize(sun.xy)));
    vec3 c=vec3(.017,.013,.036)+vec3(.13,.05,.075)*pow(fbm3(p*2.1+vec2(.008*t,3.)),2.);
    c+=starField(p*R.y+vec2(t*.6,0.),16.,.3,.85);
    c+=vec3(1.05,.42,.2)*exp(-max(r-size,0.)/.026)*side*.62+vec3(.42,.13,.07)*exp(-max(r-size,0.)/.11)*side*.42;
    if(r<size){
        vec3 n=vec3(q/size,sqrt(sat(1.-r*r/(size*size))));
        vec3 g=n, l=sun; g.xy=rot(.36)*g.xy; l.xy=rot(.36)*l.xy;
        mat2 turn=rot(.0105*t+1.9);
        vec3 s=g; s.xz=turn*s.xz; vec3 ls=l; ls.xz=turn*ls.xz;
        float h=land(s*2.3+7.), big=vn3(s*1.45+vec3(3.,9.,1.));
        float slope=(h-land((s+ls*.028)*2.3+7.))*9.;
        vec3 ground=mix(vec3(.36,.115,.062),vec3(.93,.43,.21),smoothstep(.28,.66,h+.35*(big-.5)));
        ground=mix(ground,vec3(1.08,.67,.42),smoothstep(.58,.8,h)*.75);
        ground=mix(ground,vec3(.2,.082,.07),smoothstep(.54,.78,big+.4*(h-.5))*.72);
        float lon=atan(s.x,s.z), rift=s.y+.13-.045*sin(lon*4.)-.09*(h-.5);
        ground*=1.-.66*exp(-rift*rift/.00042)*smoothstep(-.1,.35,sin(lon+.7));
        float ice=smoothstep(.875,.915,abs(s.y)+.11*(h-.48));
        ground=mix(ground,vec3(.98,.93,.9),ice);
        float day=dot(g,l), lit=smoothstep(-.1,.72,day+.42*slope*(1.-.5*ice));
        float dust=smoothstep(.52,.78,fbm3(vec2(lon*2.4+.02*t,s.y*7.)))*.24;
        c=mix(ground,vec3(1.02,.6,.38),dust)*(lit*1.24+.026);
        c+=vec3(1.,.47,.27)*pow(1.-n.z,3.1)*smoothstep(-.3,.6,day)*.78;
        c=mix(c,c*vec3(1.1,.62,.5),exp(-day*day/.022)*.55);
    }
    for(int i=0;i<2;i++){
        float f=float(i), a=t*(.013+.011*f)+.9+f*2.6, b=.034-.015*f;
        vec2 o=vec2(.17,-.015)+rot(.26)*vec2(cos(a)*(.62-.1*f),sin(a)*(.15-.03*f)), m=p-o;
        if(sin(a)>0.&&length(o-vec2(.17,-.015))<size) continue;
        float mr=length(m);
        if(mr<b*1.1){
            vec3 n=vec3(m/b,sqrt(sat(1.-mr*mr/(b*b))));
            vec3 rock=mix(vec3(.34,.29,.29),vec3(.8,.72,.67),vn(m/b*2.6+f*9.))*(.05+1.05*smoothstep(-.05,.8,dot(n,sun)));
            c=mix(c,rock,cover(mr-b,1.5*pxl()));
        }
    }
    gl_FragColor = vec4(ydFinish(c,p),1.);
}
