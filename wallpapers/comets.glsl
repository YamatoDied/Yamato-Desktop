// Meteor shower  |  Yamato Desktop

void main(){
    vec2 uv = gl_FragCoord.xy / R;
    vec2 p = (gl_FragCoord.xy - .5*R) / R.y;
    float t = T;
    vec3 c=mix(vec3(.046,.03,.17),vec3(.144,.397,.608),sat(1.-uv.y));
    float cloud=fbmN(rot(.72)*p*vec2(2.,7.)+.034*t,5);
    c+=vec3(.317,.105,.357)*cloud*cloud*1.25; float band=exp(-pow(dot(rot(.55)*(p-vec2(0.,.12)),vec2(0.,1.))/.13,2.)); c+=vec3(.30,.34,.62)*band*fbmN(rot(.55)*p*vec2(3.,7.)+vec2(.008*t,9.),5)*.75;
    vec2 sk=rot(-t*.0045)*(p+vec2(.1,.7)); c+=starField(sk*R.y,8.,.19+.12*band,.70)+starField(sk*R.y,33.,.42,1.2);   // the sky turns
    for(int i=0;i<9;i++){
        float f=float(i);
        float lap=t*(.10+.03*hsf(f*5.))+f*.171, a=fract(lap), k=smoothstep(.0,.06,a)*(1.-smoothstep(.20,.40,a))*(.55+.9*hsf(f+floor(lap)*13.)); f+=floor(lap)*17.;
        vec2 q=rot(-.57)*(p-vec2(hsf(f*3.)*1.45-.23,.48-.45*hsf(f*7.)) )+vec2(a*2.1,0.);
        c+=vec3(.77,.92,1.21)*k*(ydWave(q.y,.0019)*exp(-abs(q.x)*5.5)*1.5*smoothstep(-.006,.0,q.x)+1.55*ydHalo(q,.0038));
    }
    float slope=-.37+.12*sin(p.x*4.)+.13*(fbm3(vec2(6.*p.x,7.))-.44);
    c=mix(c,vec3(.018,.024,.072),cover(p.y-slope,pxl()));
    gl_FragColor = vec4(ydFinish(c,p),1.);
}
