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
    float sway=.10*sin(t*.55)+.05*sin(t*1.3), lf=fbmN(p*vec2(6.,8.)+vec2(sway*2.6+.03*t,sway),3)*.62+vn(rot(.7)*p*17.+vec2(sway*6.,-sway*4.))*.38;
    c*=1.-.27*smoothstep(.42,.66,lf)*smoothstep(.40,.60,fbm3(p*1.3+vec2(.02*t,4.)));          // the shadow of a tree in the wind
    for(int i=0;i<9;i++){                                                                   // leaves of a maple fall and turn
        float f=float(i); vec4 h=hs4(vec2(f,23.)); float lap=t*(.020+.012*h.w)+h.y, a=fract(lap); h=hs4(vec2(f,floor(lap)+31.));
        vec2 o=vec2((h.x-.5)*2.1+.09*sin(t*.8+h.z*9.)+.30*a,.66-1.32*a); float z=.014+.010*h.z, up=.022+.020*sin(t*1.1+f);
        if(dot(p-o,p-o)>.0085) continue;
        for(int j=0;j<2;j++){ vec2 b=rot(t*(.7+h.w)+f*2.)*(p-o+(j==0?vec2(-up,up):vec2(0))); b.y/=.45+.40*abs(sin(t*1.4+f)); float an=atan(b.y,b.x), l=length(b)/z, e=.62+.38*abs(cos(an*2.5)); float m=1.-smoothstep(e-.10,e+.04,l); c=j==0?c*(1.-.34*m):mix(c,mix(vec3(.80,.17,.07),vec3(.96,.52,.12),h.w)*(.75+.45*l),m); }
    }
    gl_FragColor = vec4(ydFinish(c,p),1.);
}
