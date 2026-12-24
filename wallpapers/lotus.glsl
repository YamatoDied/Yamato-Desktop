// Crystal bloom  |  Yamato Desktop

void main(){
    vec2 uv = gl_FragCoord.xy / R;
    vec2 p = (gl_FragCoord.xy - .5*R) / R.y;
    float t = T;
    float r=length(p),a=atan(p.y,p.x);
    vec3 c=vec3(.085,.026,.126)+vec3(.28,.045,.096)*ydWave(r,.45);
    for(int i=0;i<6;i++){
        float k=float(i);
        float theta=a+.29*k+.09*sin(.17*t+k*.63);
        float b=mod(theta+PI/7.,TAU/7.)-PI/7.;
        vec2 v=r*vec2(cos(b),sin(b));
        float f=.52-k*.075;
        float d=length((v-vec2(.53*f,0))*vec2(1.,2.62))-.46*f;
        vec3 color=mix(vec3(.28,.07,.45),vec3(1.,.41,.47),k/5.);
        c=mix(c,color*(.47+.63*v.x/f),.77*cover(d,pxl()));
        c+=vec3(.56,.32,.23)*(ydWave(d,.003)+.28*ydWave(d,.024));
    }
    c+=vec3(1.,.69,.27)*ydWave(r,.039);
    gl_FragColor = vec4(ydFinish(c,p),1.);
}
