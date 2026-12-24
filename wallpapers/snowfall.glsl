// Winter hush  |  Yamato Desktop

void main(){
    vec2 uv = gl_FragCoord.xy / R;
    vec2 p = (gl_FragCoord.xy - .5*R) / R.y;
    float t = T;
    vec3 c=mix(vec3(.59,.71,.79),vec3(.069,.137,.30),smoothstep(-.22,.48,p.y));
    c+=.29*ydHalo(p+vec2(.22,-.12),.41);
    for(int i=0;i<4;i++){
        float f=float(i), hill=-.058-.084*f+.046*sin(p.x*5.+f*1.7);
        vec2 q=p-vec2(.127*f,hill);
        float forest=ydPines(q,60.-f*13.,f*8.)*step(0.,q.y);
        c=mix(c,mix(vec3(.42,.499,.65),vec3(.043,.122,.24),f/3.),max(forest,cover(q.y,pxl())));
    }
    vec2 b=p-vec2(.235,-.264);
    float house=ydBox(b,vec2(.095,.051),.003);
    float roof=max(abs(b.x)*.69+b.y-.113,.039-b.y);
    c=mix(c,vec3(.078,.087,.126),max(house,cover(roof,pxl())));
    c+=.65*vec3(.74,.85,1.)*cover(abs(roof)-.006,pxl())*step(.04,b.y);
    vec2 w=vec2(abs(b.x)-.047,b.y);
    c+=vec3(1.38,.67,.19)*(.7*ydBox(w,vec2(.017,.021),.002)+.37*ydHalo(w,.031));
    c=mix(c,vec3(.64,.734,.85)+.12*sin(uv.y*16.+uv.x*3.),cover(p.y+.355-.063*cos(p.x*3.2+.3),pxl()));
    for(int i=0;i<4;i++){
        float f=float(i);
        vec2 g=(p+vec2(.035*sin(p.y*5.+t*.57)+t*.037,.053*t*(1.+f*.47)))*(26.-6.*f)+f;
        vec4 h=hs4(g);
        c+=vec3(.84,.93,1.)*ydHalo(fract(g)-.28-.44*h.xy,.028+.024*h.z)*h.w;
    }
    gl_FragColor = vec4(ydFinish(c,p),1.);
}
