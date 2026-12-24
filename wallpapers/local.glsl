// Last train  |  Yamato Desktop

void main(){
    vec2 uv = gl_FragCoord.xy / R;
    vec2 p = (gl_FragCoord.xy - .5*R) / R.y;
    float t = T;
    vec3 c=mix(vec3(1.,.53,.33),vec3(.183,.136,.437),smoothstep(-.171,.46,p.y));
    c+=vec3(.71,.49,.21)*ydDisk(p+vec2(.27,-.081),.116);
    c+=.14*(fbm3(p*vec2(3.,26.)+vec2(.016*t,2.))-.5);
    for(int i=0;i<5;i++){
        float f=float(i), top=-.058-.079*f+.112*sin(4.*p.x+1.8*f)+.07*fbm3(vec2(p.x*9.,f));
        c=mix(c,mix(vec3(.71,.293,.297),vec3(.045,.039,.102),f*.25),cover(p.y-top,pxl()));
    }
    float x=mod(p.x,.27)-.135, y=p.y+.105;
    float arch=max(y+.032,min(.114-length(vec2(x,y+.17)),.114-abs(x)));
    if(y<-.17)arch=.114-abs(x);
    vec3 iron=vec3(.052,.047,.111);
    c=mix(c,iron,max(cover(arch,pxl()),ydBox(vec2(0,y+.02),vec2(1.,.017),0.)));
    float wagon=mod(p.x+.084*t+1.6,3.2)-1.6;
    vec2 q=vec2(mod(wagon,.16)-.08,y-.023);
    if(abs(wagon)<.48){
        c=mix(c,iron,ydBox(q,vec2(.079,.024),.008));
        float win=ydBox(vec2(mod(q.x,.023)-.0115,q.y-.002),vec2(.008,.006),.001);
        c+=vec3(1.34,.715,.292)*win*step(abs(q.x),.066);
    }
    float wire=min(abs(y-.119+.195*x*x),max(abs(abs(x)-.131)-.002,abs(y-.063)-.065));
    c=mix(c,iron,cover(wire-.0011,pxl()));
    c+=vec3(1.4,.85,.43)*ydHalo(vec2(wagon+.48,y-.011),.012);
    gl_FragColor = vec4(ydFinish(c,p),1.);
}
