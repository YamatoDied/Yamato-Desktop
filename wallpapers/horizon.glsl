// Blue planet  |  Yamato Desktop

void main(){
    vec2 uv = gl_FragCoord.xy / R;
    vec2 p = (gl_FragCoord.xy - .5*R) / R.y;
    float t = T;
    vec2 q=p+vec2(.075,1.61);
    float r=length(q), d=r-1.59;
    vec3 c=vec3(.008,.013,.046)+starField(p*R.y,18.,.21,.8);
    vec2 s=p-vec2(-.27,-.028);
    c+=vec3(.09,.39,.98)*ydWave(d,.032)*.77;
    if(d<0.){
        vec2 uv2=vec2(q.x,sqrt(-d)*2.7);
        float islands=fbmN(uv2*4.+vec2(t*.009,2.),6);
        float cloud=fbmN(uv2*vec2(6.,9.)+vec2(.016*t,-.005*t),5);
        vec3 body=mix(vec3(.018,.08,.206),vec3(.19,.276,.21),smoothstep(.51,.57,islands));
        body=mix(body,vec3(.88,.93,1.),smoothstep(.45,.76,cloud));
        float light=exp(5.7*d)*ydHalo(q-vec2(-.33,1.49),.87);
        c=body*(.075+light)+vec3(.037,.317,.81)*ydWave(d,.06);
        c+=vec3(1.,.509,.197)*step(.76,hs(uv2*472.))*smoothstep(.56,.69,islands)*(1.-light)*.67;
    }
    c+=vec3(.16,.63,1.36)*ydWave(d,.004);
    c+=vec3(.99,1.23,1.3)*(1.95*ydHalo(s,.039)+.55*ydHalo(s,.159)+.6*ydHalo(s*vec2(.22,3.),.067));
    gl_FragColor = vec4(ydFinish(c,p),1.);
}
