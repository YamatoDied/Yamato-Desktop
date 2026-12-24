// Spiral galaxy  |  Yamato Desktop

void main(){
    vec2 p = (gl_FragCoord.xy - .5*R) / R.y;
    float t = T;
    vec2 q=rot(-.42)*(p-vec2(.07,.01)); q.y*=2.05;
    float r=length(q)+1e-4, a=atan(q.y,q.x);
    vec3 c=vec3(.012,.014,.043)+vec3(.05,.028,.1)*pow(fbm3(p*2.4+5.),2.)*1.6;
    c+=starField(p*R.y,15.,.36,.8);
    vec2 w=rot(-.9*log(r)*1.0+.012*t)*q;
    float rough=fbmN(w*9.+3.,5), fine=vn(w*41.);
    float phase=2.*a+3.7*log(r)-.05*t+2.1*(rough-.5);
    float arm=pow(.5+.5*cos(phase),1.7), lane=pow(.5+.5*cos(phase-.95),5.);
    float disk=exp(-r*2.7)*smoothstep(.98,.25,r), core=smoothstep(.05,.24,r);
    vec3 tone=mix(vec3(1.18,.82,.56),vec3(.38,.6,1.32),smoothstep(.05,.42,r));
    vec3 g=tone*disk*(.3+core*1.9*arm*(.3+1.25*rough));
    g*=1.-.5*lane*smoothstep(.035,.14,r)*smoothstep(.35,.62,rough+.12);
    float knots=smoothstep(.72,.95,vn(q*58.+vec2(11.,-.01*t)))*arm*core*disk;
    g+=vec3(1.5,.36,.74)*knots*1.7+vec3(.5,.8,1.5)*smoothstep(.8,.96,fine)*arm*disk*1.1;
    g+=vec3(1.5,1.1,.74)*(1.5*exp(-r/.036)+.52*exp(-r/.105));
    c=c*(1.-sat(1.2*disk))+g;
    c+=starField(p*R.y*1.7+90.,9.,.35*sat(.2+2.*arm*disk),.75)*smoothstep(1.,.2,r);
    gl_FragColor = vec4(ydFinish(c,p),1.);
}
