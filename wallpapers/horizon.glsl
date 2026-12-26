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
        float islands=fbmN(uv2*4.+vec2(t*.030,2.),6);
        float cloud=fbmN(uv2*vec2(6.,9.)+vec2(.052*t,-.010*t),5);
        vec3 body=mix(vec3(.018,.08,.206),vec3(.19,.276,.21),smoothstep(.51,.57,islands));
        body=mix(body,vec3(.88,.93,1.),smoothstep(.45,.76,cloud));
        float light=exp(5.7*d)*ydHalo(q-vec2(-.33,1.49),.87);
        c=body*(.075+light)+vec3(.037,.317,.81)*ydWave(d,.06);
        c+=vec3(1.,.509,.197)*step(.76,hs(uv2*472.+floor(vec2(t*3.54,0.))))*(.75+.35*sin(t*3.+hs(uv2*472.+floor(vec2(t*3.54,0.))+9.)*40.))*smoothstep(.56,.69,islands)*(1.-light)*.67;
    }
    c+=vec3(.16,.63,1.36)*ydWave(d,.004);
    float au=vn3(vec3(atan(q.x,q.y)*26.+t*.10,1.,t*.12)); if(d>0.) c+=mix(vec3(.10,1.,.55),vec3(.55,.25,1.),sat(d*22.))*smoothstep(.45,.9,au)*exp(-d*34.)*(.6+.6*vn(vec2(atan(q.x,q.y)*300.,t*.8)))*smoothstep(.12,.42,p.x)*.55;   // northern lights over the night side
    vec2 sa=p-vec2(mod(t*.022,2.4)-1.2,.17+.05*sin(mod(t*.022,2.4)*1.6)); c+=vec3(.95,.97,1.)*ydHalo(sa,.0022)*(1.4+.8*sin(t*4.));   // a satellite
    c+=vec3(.99,1.23,1.3)*(1.95*ydHalo(s,.039)+.55*ydHalo(s,.159)+.6*ydHalo(s*vec2(.22,3.),.067));
    gl_FragColor = vec4(ydFinish(c,p),1.);
}
