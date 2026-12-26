// Saturn  |  Yamato Desktop

void main(){
    vec2 uv = gl_FragCoord.xy / R;
    vec2 p = (gl_FragCoord.xy - .5*R) / R.y;
    float t = T;
    vec2 q=p-vec2(-.145,.009);
    vec3 c=vec3(.019,.023,.075)+vec3(.083,.054,.133)*fbm3(p*3.+.02*t);
    c+=starField(p*R.y+vec2(1.1*t,0.),17.,.34,.82)+starField(p*R.y+vec2(2.*t,0.),47.,.4,1.2);
    float radius=.248;
    float r=length(q);
    c+=vec3(.28,.154,.054)*ydWave(r-radius,.03);
    vec2 g=rot(-.29)*q;
    float ring=length(g*vec2(1.,5.6));
    vec3 band=mix(vec3(.365,.25,.246),vec3(1.14,.898,.604),vn(vec2(ring*153.,7.)));
    band*=.63+.36*vn(vec2(ring*392.,21.));
    vec2 u=rot(-.21*t)*normalize(g*vec2(1.,5.6)+1.e-5); float mv=vn(u*9.+vec2(floor(ring*46.)*3.7,ring*4.)); band*=.70+.62*mv; band+=vec3(1.,.86,.62)*.9*smoothstep(.80,.97,vn(u*46.+floor(ring*120.)*5.3));   // the ice in the rings goes round and glitters
    float mask=smoothstep(.306,.333,ring)*(1.-smoothstep(.534,.543,ring));
    mask*=.1+.9*smoothstep(.001,.006,abs(ring-.438));
    mask*=.16+.84*smoothstep(.0,.003,abs(ring-.384));
    if(g.y>0.) c=mix(c,band,mask);
    if(r<radius){
        vec3 n=vec3(g/radius,sqrt(sat(1.-r*r/(radius*radius))));
        float lon=asin(clamp(n.x/sqrt(max(1.-n.y*n.y,.03)),-1.,1.))+t*.11, z=n.y+.16*n.z+.034*fbm3(vec2(lon*3.2,n.y*17.));
        vec3 body=mix(vec3(.57,.333,.211),vec3(1.1,.866,.631),.6*vn(vec2(0.,z*11.))+.4*vn(vec2(12.,z*66.)));
        body*=.86+.30*fbm3(vec2(lon*2.4,n.y*11.+4.)); vec2 st=vec2(mod(lon,3.6)-1.8,(n.y-.33)*3.4); body=mix(body,vec3(1.22,1.02,.82),.75*exp(-dot(st,st)*26.));   // storms drift round the planet
        float light=sat(dot(n,normalize(vec3(-.6,.69,.2))));
        light*=1.-.67*(1.-smoothstep(.034,.059,abs(z+.248)));
        c=body*light+.12*vec3(.38,.37,.65)+vec3(.446,.239,.12)*pow(1.-n.z,4.);
    }
    if(g.y<=0.) c=mix(c,band*(.42+.58*smoothstep(-.053,.013,-g.x)),mask);
    for(int i=0;i<3;i++){ float f=float(i), a=t*(.085-.02*f)+f*2.3+.9, l=.46+.13*f; vec2 m=rot(.29)*vec2(cos(a)*l,sin(a)*l/5.6); float z=.0085+.004*hsf(f+3.); if(sin(a)>0.&&length(m)<radius) continue; vec3 mn=vec3((q-m)/z,0.); mn.z=sqrt(sat(1.-dot(mn.xy,mn.xy))); c=mix(c,vec3(.95,.88,.80)*(.05+1.1*sat(dot(mn,normalize(vec3(-.6,.69,.35))))),cover(length(q-m)-z,1.4*pxl())); }
    gl_FragColor = vec4(ydFinish(c,p),1.);
}
