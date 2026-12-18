// Zen garden  |  Yamato Desktop

void main(){
    vec2 uv = gl_FragCoord.xy / R;
    vec2 p = (gl_FragCoord.xy - .5*R) / R.y;
    float t = T;
    vec2 q=rot(-.42)*p*vec2(1.,1.23);
    float d=abs(q.y+.08*sin(q.x*4.));
    vec3 c=vec3(.744,.673,.569);
    float rings=0.;
    for(int i=0;i<3;i++){
        float f=float(i);
        vec2 b=q-vec2(.155+.21*cos(2.25*f),.105+.23*sin(2.25*f));
        rings+=exp(-9.*length(b));
    }
    float path=log(max(1.e-7,rings))/9.-.02*sin(q.y*11.);
    c*=.895+.09*sin(path*246.+.21*sin(t*.24))+.025*sin(path*492.)+.07*vn(p*159.);
    for(int i=0;i<3;i++){
        float f=float(i);
        vec2 b=rot(f*1.4)*(q-vec2(.155+.21*cos(2.25*f),.105+.23*sin(2.25*f)));
        b/=vec2(.121-.02*f,.084-.011*f);
        float r=length(b)+.04*(vn(b*6.)-.5);
        c*=1.-.65*ydHalo(b-vec2(.25,-.28),1.);
        vec3 rock=mix(vec3(.047,.068,.071),vec3(.34,.39,.41),sat(.46+.29*b.y-.35*b.x))+.07*(fbm3(b*9.)-.5);
        c=mix(c,rock,1.-smoothstep(.95,1.,r));
    }
    c*=.79+.29*fbm3(p*3.+vec2(.034*t,.008*t));
    gl_FragColor = vec4(ydFinish(c,p),1.);
}
