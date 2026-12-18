// Lunar dunes  |  Yamato Desktop

void main(){
    vec2 uv = gl_FragCoord.xy / R;
    vec2 p = (gl_FragCoord.xy - .5*R) / R.y;
    float t = T;
    vec2 q=p-vec2(-.24,.105);
    vec3 c=mix(vec3(.569,.318,.558),vec3(.036,.045,.17),smoothstep(-.19,.52,p.y));
    c+=.7*starField(p*R.y,13.,.23,.68);
    float m=ydDisk(q,.184);
    c+=vec3(.16,.12,.27)*ydHalo(q,.31);
    float edge=smoothstep(.169,.178,length(q-vec2(.077,.046)));
    c=mix(c,vec3(.36,.247,.46)+vec3(.73,.60,.48)*edge+.079*fbm3(q*16.+.01*t),m);
    for(int i=0;i<6;i++){
        float f=float(i);
        float h=-.148-.065*f+.065*sin(4.*p.x+f*1.1+.049*t)+.056*cos(p.x*3.57-f);
        float d=p.y-h;
        vec3 col=mix(vec3(.493,.32,.637),vec3(.021,.025,.111),.2*f);
        col+=vec3(.28,.12,.18)*ydWave(d,.026)*(.5+.5*sin(p.x*4.+f));
        c=mix(c,col,cover(d,pxl()));
    }
    gl_FragColor = vec4(ydFinish(c,p),1.);
}
