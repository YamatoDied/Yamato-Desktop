// Paper cuts  |  Yamato Desktop

void main(){
    vec2 uv = gl_FragCoord.xy / R;
    vec2 p = (gl_FragCoord.xy - .5*R) / R.y;
    float t = T;
    vec2 q=rot(-.49)*p;
    vec3 c=vec3(.99,.86,.7);
    for(int i=0;i<9;i++){
        float k=float(i)/8.;
        float d=q.y-.51+1.07*k+.16*cos(4.2*q.x-3.*k+t*.07)+.086*sin(q.x*7.+k*5.+.17*t);
        vec3 layer=mix(vec3(1.,.69,.46),vec3(.83,.21,.27),k*1.3);
        layer=mix(layer,vec3(.085,.13,.29),smoothstep(.38,1.,k));
        c*=1.-.35*ydWave(d,.03);
        c=mix(c,layer*(.94+.13*ydWave(d,.003)+.05*sin(q.x*3.+k)),cover(d,pxl()*1.4));
    }
    gl_FragColor = vec4(ydFinish(c,p),1.);
}
