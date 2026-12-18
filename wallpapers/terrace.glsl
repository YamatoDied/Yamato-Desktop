// Tea hills  |  Yamato Desktop

void main(){
    vec2 uv = gl_FragCoord.xy / R;
    vec2 p = (gl_FragCoord.xy - .5*R) / R.y;
    float t = T;
    vec3 c=mix(vec3(1.,.79,.53),vec3(.38,.67,.73),smoothstep(-.1,.53,p.y));
    vec2 sun=p-vec2(-.28,.236);
    c+=ydHalo(sun,.22)*vec3(.32,.21,.13)+ydDisk(sun,.059)*vec3(.45,.36,.24);
    for(int i=0;i<9;i++){
        float f=float(i), k=f*.125;
        float h=.087-.064*f+.069*sin(4.5*p.x+f*1.8)+.04*cos(8.*p.x-3.*f)+.014*vn(vec2(16.*p.x,f));
        float d=h-p.y;
        vec3 col=mix(vec3(.73,.78,.56),vec3(.025,.166,.158),sqrt(k));
        col+=vec3(.32,.27,.12)*exp(-abs(d)*15.)*(.55+.45*sin(8.*p.x+f));
        float beds=sin(150.*d+2.*sin(9.*p.x+f));
        col+=vec3(.064,.073,.02)*smoothstep(.25,.96,beds)*k;
        col+=.042*vn(vec2(119.*p.x-t*.26,121.*p.y));
        c=mix(c,col,cover(-d,pxl()*1.35));
        c+=.04*ydWave(d,.018)*fbm3(p*vec2(4,26)+vec2(.07*t,f));
    }
    c+=.06*(fbm3(p*vec2(2.,12.)+vec2(t*.025,2.))-.5);
    gl_FragColor = vec4(ydFinish(c,p),1.);
}
