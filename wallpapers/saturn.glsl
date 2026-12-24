// Saturn  |  Yamato Desktop

void main(){
    vec2 uv = gl_FragCoord.xy / R;
    vec2 p = (gl_FragCoord.xy - .5*R) / R.y;
    float t = T;
    vec2 q=p-vec2(-.145,.009);
    vec3 c=vec3(.019,.023,.075)+vec3(.083,.054,.133)*fbm3(p*3.+.02*t);
    c+=starField(p*R.y,17.,.34,.82);
    float radius=.248;
    float r=length(q);
    c+=vec3(.28,.154,.054)*ydWave(r-radius,.03);
    vec2 g=rot(-.29)*q;
    float ring=length(g*vec2(1.,5.6));
    vec3 band=mix(vec3(.365,.25,.246),vec3(1.14,.898,.604),vn(vec2(ring*153.,7.)));
    band*=.63+.36*vn(vec2(ring*392.,21.));
    float mask=smoothstep(.306,.333,ring)*(1.-smoothstep(.534,.543,ring));
    mask*=.1+.9*smoothstep(.001,.006,abs(ring-.438));
    mask*=.16+.84*smoothstep(.0,.003,abs(ring-.384));
    if(g.y>0.) c=mix(c,band,mask);
    if(r<radius){
        vec3 n=vec3(g/radius,sqrt(sat(1.-r*r/(radius*radius))));
        float z=n.y+.16*n.z+.028*fbm3(vec2(n.x*5.+t*.035,n.y*17.));
        vec3 body=mix(vec3(.57,.333,.211),vec3(1.1,.866,.631),.6*vn(vec2(0.,z*11.))+.4*vn(vec2(12.,z*66.)));
        float light=sat(dot(n,normalize(vec3(-.6,.69,.2))));
        light*=1.-.67*(1.-smoothstep(.034,.059,abs(z+.248)));
        c=body*light+.12*vec3(.38,.37,.65)+vec3(.446,.239,.12)*pow(1.-n.z,4.);
    }
    if(g.y<=0.) c=mix(c,band*(.42+.58*smoothstep(-.053,.013,-g.x)),mask);
    gl_FragColor = vec4(ydFinish(c,p),1.);
}
