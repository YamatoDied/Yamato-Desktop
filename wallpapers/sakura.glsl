// Kyoto in April  |  Yamato Desktop
float blossom(vec2 q){
    float a=atan(q.y,q.x+.00001);
    return 1.-smoothstep(-.055,.055,length(q)-.7-.2*cos(5.*a)+.10*pow(abs(cos(2.5*a)),14.));
}
void main(){
    vec2 uv = gl_FragCoord.xy / R;
    vec2 p = (gl_FragCoord.xy - .5*R) / R.y;
    float t = T;
    vec3 c=mix(vec3(.99,.78,.77),vec3(.315,.205,.42),smoothstep(-.36,.55,p.y));
    vec2 s=p-vec2(.28,.049);
    c+=vec3(.33,.22,.17)*ydHalo(s,.33)+vec3(.58,.41,.24)*ydDisk(s,.156);
    for(int i=0;i<4;i++){
        float f=float(i);
        float y=-.18-f*.082+.17*abs(p.x-.26)+.155*(fbm3(vec2(2.6*p.x,4.1*f))-.44);
        c=mix(c,mix(vec3(.72,.48,.58),vec3(.117,.069,.19),.30*f),cover(p.y-y,pxl()));
    }
    for(int i=0;i<3;i++){
        float f=float(i), x=p.x+.8, end=.76-.13*f;
        float y=.20+.15*f+(.28-.45*f)*x+.036*sin(10.*x+f);
        float d=p.y-y;
        if(x<end){
            c=mix(c,vec3(.137,.068,.135),cover(abs(d)-(.019*(end-x)+.001),pxl()));
            for(int j=0;j<2;j++){
                vec2 g=vec2(p.x,p.y+.005*sin(t*.43+p.x*4.))*(22.+float(j)*10.)+f+float(j)*.51;
                vec4 h=hs4(floor(g)+f*16.);
                vec2 b=(fract(g)-.5-(h.xy-.5)*.3)/(.22+.21*h.w);
                float petal=blossom(rot(h.z*6.+.1*sin(t))*b)*(1.-smoothstep(.02,.16,abs(d)+.085*h.x));
                c=mix(c,mix(vec3(.87,.31,.56),vec3(1.,.91,.89),h.z),petal);
            }
        }
    }
    for(int i=0;i<3;i++){
        float f=float(i);
        vec2 g=(p+vec2(-.046*t+.05*sin(p.y*5.+.4*t+f),.048*t))*(4.+f*2.)+12.*f;
        vec4 h=hs4(g);
        vec2 b=rot(t*.6+h.x*8.)*(fract(g)-.25-.5*h.yz);
        c=mix(c,vec3(1.,.81,.89),.9*(1.-smoothstep(.026,.04,length(b*vec2(1.,2.))))*step(.44,h.w));
    }
    gl_FragColor = vec4(ydFinish(c,p),1.);
}
