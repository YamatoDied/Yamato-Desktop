// Beacon  |  Yamato Desktop

void main(){
    vec2 uv = gl_FragCoord.xy / R;
    vec2 p = (gl_FragCoord.xy - .5*R) / R.y;
    float t = T;
    vec3 c=mix(vec3(.76,.395,.36),vec3(.037,.064,.21),smoothstep(-.12,.47,p.y));
    c+=.12*fbm3(p*vec2(2.,15.)-vec2(t*.018,0.));
    c+=starField(p*R.y,15.,.19,.49)*smoothstep(.01,.42,p.y);
    float water=-.18;
    vec2 b=p-vec2(.32,.128);
    float angle=atan(b.y,-b.x+.00001);
    float sweep=.065+.19*sin(t*.295);
    c+=vec3(1.,.73,.31)*ydWave(angle-sweep,.047)*exp(-length(b)*2.6);
    if(p.y<water){
        float d=water-p.y, w=vn(vec2(p.x*14.,50.*log(.04+d)+.51*t));
        c=mix(vec3(.27,.227,.33),vec3(.026,.06,.14),sqrt(d*2.96))+.062*w;
        c+=vec3(.96,.54,.19)*smoothstep(.59,.91,w)*ydWave(p.x-.258,.15);
    }
    float y=-.205+.26*smoothstep(.04,.69,p.x)+.09*(fbm3(p*vec2(12,19))-.47);
    c=mix(c,vec3(.022,.038,.086),cover(p.y-y,pxl()));
    float h=ydBox(b+vec2(0,.127),vec2(.020+max(-b.y,0.)*.047,.104),.001);
    vec3 tower=mix(vec3(.8,.61,.53),vec3(.25,.21,.29),smoothstep(-.018,.016,b.x));
    if(abs(b.y+.103)<.022)tower*=vec3(.81,.21,.25);
    c=mix(c,tower,h);
    float top=max(ydBox(b+vec2(0,.02),vec2(.036,.006),0.),ydBox(b,vec2(.022,.017),0.));
    top=max(top,cover(max(abs(b.x)+1.42*(b.y-.018)-.033,.017-b.y),pxl()));
    c=mix(c,vec3(.054,.054,.105),top);
    c+=vec3(1.4,.92,.42)*(ydBox(b,vec2(.015,.009),0.)+.62*ydHalo(b,.052));
    gl_FragColor = vec4(ydFinish(c,p),1.);
}
