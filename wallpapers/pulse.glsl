// Frequency  |  Yamato Desktop

void main(){
    vec2 uv = gl_FragCoord.xy / R;
    vec2 p = (gl_FragCoord.xy - .5*R) / R.y;
    float t = T;
    vec3 c=vec3(.024,.031,.086);
    for(int i=0;i<3;i++){
        float k=float(i);
        vec2 q=rot(.25-.28*k)*p;
        float x=q.x*4.5+.74*k-.24*t;
        float y=q.y-.145*sin(x)-.04*cos(1.7*x+.23*t)+.06*(k-1.);
        float span=.024+.195*pow(.5+.5*sin(3.4*q.x+.19*t+k*1.8),2.);
        float s=y/span;
        float w=pxl()*16./span;
        float line=1.-smoothstep(.03,.05+min(.44,w),abs(fract(s*13.)-.5));
        vec3 color=.55+.45*cos(vec3(2.,4.,5.)+q.x*3.4+k*.94);
        c+=color*(.14*ydWave(y,span)+(.19+.48*abs(s))*line*sat((1.-abs(s))*10.));
    }
    gl_FragColor = vec4(ydFinish(c,p),1.);
}
