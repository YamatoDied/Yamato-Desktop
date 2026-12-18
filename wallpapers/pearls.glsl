// Soap bubbles  |  Yamato Desktop

void main(){
    vec2 uv = gl_FragCoord.xy / R;
    vec2 p = (gl_FragCoord.xy - .5*R) / R.y;
    float t = T;
    vec3 c=mix(vec3(.035,.03,.13),vec3(.13,.055,.23),uv.y);
    c+=vec3(.04,.25,.34)*ydHalo(p+vec2(.62,.38),.58);
    for(int i=0;i<12;i++){
        float k=float(i),r=.035+.19*pow(hsf(k+12.),2.);
        vec2 a=vec2(1.64*(hsf(k+6.)-.5)+.038*sin(.17*t+k),1.58*(fract(hsf(k+24.)+.009*t*(1.+2.*r))-.5));
        if (length(p-a)>r+pxl()) continue;
        vec2 v=(p-a)/r;
        float z=sqrt(max(0.,1.-dot(v,v)));
        vec3 u=vec3(v,z);
        vec3 iris=.52+.45*cos(vec3(0.,2.,4.)+z*9.+4.*v.y+.22*t);
        float rim=pow(1.-z,2.);
        vec3 color=c*(.84+.25*z)+iris*(.09+.9*rim+.38*ydWave(z-.37,.07));
        color+=vec3(1.,.9,1.)*(1.3*pow(sat(dot(u,vec3(-.53,.64,.55))),69.)+.54*ydHalo(v-vec2(.48,-.62),.16));
        c=mix(c,color,ydDisk(p-a,r));
    }
    gl_FragColor = vec4(ydFinish(c,p),1.);
}
