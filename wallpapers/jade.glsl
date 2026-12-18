// Gilded jade  |  Yamato Desktop

void main(){
    vec2 uv = gl_FragCoord.xy / R;
    vec2 p = (gl_FragCoord.xy - .5*R) / R.y;
    float t = T;
    vec2 q=rot(.65)*p;
    float a=fbm3(q*2.+vec2(.04*t,0.));
    float b=fbm3(q*vec2(2.,5.)+a*2.-vec2(.03*t,0.));
    float v=q.y*2.4+a+1.55*b;
    vec3 c=mix(vec3(.012,.058,.088),vec3(.08,.45,.36),sat(.4+.6*sin(5.*v)+b*.28));
    c+=vec3(.32,.48,.34)*pow(.5+.5*cos(9.*v+.4),6.)*(.18+b);
    float d=abs(fract(v*1.35)-.5);
    c+=vec3(1.1,.74,.37)*(.7+.42*vn(q*28.))*ydWave(d,.014+.012*a);
    c+=vec3(.4,.26,.14)*ydWave(abs(fract(v*5.2)-.5),.019)*b;
    gl_FragColor = vec4(ydFinish(c,p),1.);
}
