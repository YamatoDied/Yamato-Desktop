// Gate of the sun  |  Yamato Desktop
float gate(vec2 p){
    float x=abs(p.x), y=p.y;
    float feet=ydBox(vec2(x-.096+.025*y,y-.134),vec2(.011,.14),.001);
    feet=max(feet,ydBox(vec2(x-.095,y-.018),vec2(.014,.023),.002));
    float beam=ydBox(vec2(p.x,y-.195),vec2(.147,.006),.001);
    float arch=ydBox(vec2(p.x,y-.246-.76*x*x),vec2(.161,.012),.002);
    arch=max(arch,ydBox(vec2(p.x,y-.259-.76*x*x),vec2(.175,.005),.002));
    return max(max(feet,beam),max(arch,ydBox(p-vec2(0,.222),vec2(.012,.024),.002)));
}
void main(){
    vec2 uv = gl_FragCoord.xy / R;
    vec2 p = (gl_FragCoord.xy - .5*R) / R.y;
    float t = T;
    float water=-.148, depth=max(0.,water-p.y);
    vec2 q=vec2(p.x,abs(p.y-water));
    float ripple=vn(p*vec2(22,280)+vec2(t*.32,t*.46));
    q.x+=depth*(ripple-.5)*.24;
    q.y+=depth*(vn(p*vec2(9,170)-t*.18)-.5)*.14;
    vec2 s=q-vec2(.17,.225);
    vec3 c=mix(vec3(1.,.57,.32),vec3(.22,.09,.25),smoothstep(.03,.64,q.y));
    c+=vec3(.28,.10,.035)*ydHalo(s,.36);
    c+=.09*(fbm3(q*vec2(2.,22.)+vec2(.03*t,3.))-.5);
    c=mix(c,vec3(1.5,1.12,.72),ydDisk(s,.128));
    for(int i=0;i<5;i++){
        float f=float(i), h=.013+(.29-f*.038)*abs(q.x-.17)+.11*(fbm3(vec2(q.x*3.+f*6.,f*2.))-.36)-.016*f;
        c=mix(c,mix(vec3(.71,.30,.29),vec3(.075,.056,.14),f*.24),cover(q.y-h,pxl()*1.7));
    }
    c=mix(c,vec3(.085,.033,.082),gate(q-vec2(.17,0.)));
    if(depth>0.){
        c=mix(c,vec3(.07,.04,.14),.23+depth*1.18);
        c+=vec3(1.,.66,.29)*smoothstep(.65,.91,ripple)*ydWave(q.x-.17,.094+depth*.16);
    }
    for(int i=0;i<4;i++){
        float f=float(i);
        vec2 b=vec2(-.11+.13*sin(.08*t)+f*.042,.27+sin(.4*t+f)*.015+.025*f);
        c=mix(c,vec3(.12,.058,.11),ydBird((p-b)/(.013+.002*f),.8+.55*sin(t*2.6+f)));
    }
    gl_FragColor = vec4(ydFinish(c,p),1.);
}
