// Tea hills  |  Yamato Desktop

void main(){
    vec2 uv = gl_FragCoord.xy / R;
    vec2 p = (gl_FragCoord.xy - .5*R) / R.y;
    float t = T;
    vec3 c=mix(vec3(1.,.79,.53),vec3(.38,.67,.73),smoothstep(-.1,.53,p.y));
    vec2 sun=p-vec2(-.28,.236);
    c+=ydHalo(sun,.22)*vec3(.32,.21,.13)+ydDisk(sun,.059)*vec3(.45,.36,.24);
    float rays=smoothstep(.42,.85,vn(vec2(atan(sun.x,-sun.y)*7.+.05*t,3.)));
    c+=vec3(.20,.13,.06)*rays*exp(-length(sun)*2.6);
    for(int i=0;i<5;i++){ float f=float(i); vec2 o=vec2(mod(.03*t+f*.026+.9,2.4)-1.2,.30+.013*f*(f-2.)+.012*sin(.5*t+f)); c=mix(c,vec3(.12,.25,.28),.75*ydBird((p-o)*66.,sin(4.6*t+f*1.9))); }
    for(int i=0;i<9;i++){
        float f=float(i), k=f*.125;
        float h=.087-.064*f+.069*sin(4.5*p.x+f*1.8)+.04*cos(8.*p.x-3.*f)+.014*vn(vec2(16.*p.x,f));
        float d=h-p.y;
        vec3 col=mix(vec3(.73,.78,.56),vec3(.025,.166,.158),sqrt(k));
        col+=vec3(.32,.27,.12)*exp(-abs(d)*15.)*(.55+.45*sin(8.*p.x+f));
        float beds=sin(150.*d+2.*sin(9.*p.x+f));
        col+=vec3(.064,.073,.02)*smoothstep(.25,.96,beds)*k;
        col+=.042*vn(vec2(119.*p.x-t*.26,121.*p.y));
        float gust=smoothstep(.40,.78,vn(vec2(p.x*2.3-t*.34+f*.7,p.y*3.+f)))*(.45+.55*vn(vec2(p.x*34.-t*2.2,p.y*80.+f)));
        col+=vec3(.17,.19,.075)*gust*(.35+k); col*=1.-.30*smoothstep(.50,.74,vn(vec2(p.x*1.25-t*.045+3.,p.y*1.7+f*.25)));   // the wind runs over the bushes, shadows of clouds after it
        c=mix(c,col,cover(-d,pxl()*1.35));
        c+=.04*ydWave(d,.018)*fbm3(p*vec2(4,26)+vec2(.07*t,f));
        c=mix(c,vec3(.93,.90,.76),.42*(1.-k)*smoothstep(.42,.80,fbm3(vec2(p.x*2.2-.055*t+f*3.,p.y*9.)))*exp(-pow((p.y-h+.045)/.045,2.)));
    }
    c+=.06*(fbm3(p*vec2(2.,12.)+vec2(t*.025,2.))-.5);
    gl_FragColor = vec4(ydFinish(c,p),1.);
}
