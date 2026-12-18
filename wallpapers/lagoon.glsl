// Lagoon  |  Yamato Desktop

void main(){
    vec2 uv = gl_FragCoord.xy / R;
    vec2 p = (gl_FragCoord.xy - .5*R) / R.y;
    float t = T;
    vec2 q=p*3.6;
    float a=.14*t;
    vec3 c=mix(vec3(.025,.19,.39),vec3(.055,.76,.75),sat(uv.y*.77+uv.x*.35));
    for(int i=0;i<4;i++){
        q=rot(.89)*q+vec2(.64*sin(2.*q.y+a),.58*sin(1.8*q.x-.73*a));
        float d=abs(cos(q.x*3.+a)+cos(q.y*3.-a));
        c+=vec3(.27,.38,.32)*ydWave(d,.11)*(.44+.4*uv.y);
        a+=1.25;
    }
    c+=vec3(.25,.26,.21)*ydHalo(p-vec2(.55,.5),.49);
    c+=vec3(.06,.1,.11)*(fbm3(p*4.+t*.026)-.48);
    gl_FragColor = vec4(ydFinish(c,p),1.);
}
