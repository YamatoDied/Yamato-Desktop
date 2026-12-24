// Midnight satin  |  Yamato Desktop

void main(){
    vec2 uv = gl_FragCoord.xy / R;
    vec2 p = (gl_FragCoord.xy - .5*R) / R.y;
    float t = T;
    vec2 q=rot(.6)*p;
    float y=q.y+.18*sin(3.2*q.x+.12*t)+.16*cos(q.x*5.1-1.7*q.y-.095*t);
    float s=1.4*sin(y*5.+.13*t)+2.4*y+.6*q.x;
    vec3 c=mix(vec3(.025,.043,.124),vec3(.051,.21,.42),.5+.5*sin(s*3.));
    float l=abs(fract(s*.79)-.5);
    c+=vec3(.14,.37,.57)*ydWave(l,.13);
    c+=vec3(.51,.68,1.)*ydWave(l,.018)*(.57+.43*sin(7.*q.x+4.*s));
    c+=vec3(.37,.16,.35)*pow(.5+.5*cos(s*6.-q.x*3.),3.);
    gl_FragColor = vec4(ydFinish(c,p),1.);
}
