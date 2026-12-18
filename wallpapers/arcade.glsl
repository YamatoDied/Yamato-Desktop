// Through the arches  |  Yamato Desktop

void main(){
    vec2 uv = gl_FragCoord.xy / R;
    vec2 p = (gl_FragCoord.xy - .5*R) / R.y;
    float t = T;
    vec2 q=p-vec2(.21+.025*sin(.11*t),.03);
    vec3 c=mix(vec3(.996,.69,.41),vec3(.41,.23,.39),smoothstep(0.,.48,q.y));
    c+=vec3(.5,.49,.3)*ydDisk(q-vec2(.035,.105),.073);
    float d=max(q.y+.04,0.);
    for(int i=0;i<5;i++){
        float k=float(i);
        float edge=length(vec2(q.x,d))-.135*pow(1.51,k);
        vec3 stone=mix(vec3(.86,.37,.22),vec3(.126,.091,.24),k*.25);
        stone*=.69+.4*smoothstep(-.18,.22,q.x)+.3*ydWave(edge,.013);
        c=mix(c,stone,cover(-edge,pxl()*1.5));
    }
    float stairs=floor((-q.y-.117)*26.);
    float a=max(q.y+.117,abs(q.x)-.144-stairs*.042);
    c=mix(c,vec3(.69,.32,.27)*(.6+.38*step(.68,fract(-q.y*26.-.117*26.))+.14*sin(q.x*6.)),cover(a,pxl()));
    gl_FragColor = vec4(ydFinish(c,p),1.);
}
