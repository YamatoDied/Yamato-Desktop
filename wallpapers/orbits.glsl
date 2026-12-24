// Orbital  |  Yamato Desktop

void main(){
    vec2 uv = gl_FragCoord.xy / R;
    vec2 p = (gl_FragCoord.xy - .5*R) / R.y;
    float t = T;
    vec3 c=vec3(.01,.019,.047)+.079*vec3(.66,.62,1.)*ydHalo(p,.6);
    c+=starField(p*R.y,18.,.27,.66);
    vec2 q=p-vec2(-.036,.012);
    for(int i=0;i<7;i++){
        float f=float(i), r=.116+f*.076, a=t*.069/(1.+.61*f)+f*3.73;
        float d=abs(length(q)-r);
        vec2 b=q-r*vec2(cos(a),sin(a));
        float size=.008+.024*hsf(f+5.);
        c+=vec3(.27,.51,.8)*ydWave(d,max(.00055,pxl()*.57))*.58;
        vec3 color=.56+.40*cos(vec3(.2,1.6,3.6)+f*3.);
        c+=color*ydHalo(b,size*2.3)*.19;
        vec3 n=vec3(b/size,sqrt(sat(1.-dot(b,b)/(size*size))));
        c=mix(c,color*(.12+sat(dot(n,vec3(-cos(a),-sin(a),.26)))),ydDisk(b,size));
    }
    c+=vec3(1.27,.79,.39)*(1.46*ydDisk(q,.062)+.64*ydHalo(q,.107)+.16*ydHalo(q,.236));
    gl_FragColor = vec4(ydFinish(c,p),1.);
}
