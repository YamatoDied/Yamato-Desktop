// Sky lanterns  |  Yamato Desktop

vec3 lantern(vec2 q, float px, float heat){
    float w=mix(.62,.8,sat(q.y*.5+.5)), d=max(abs(q.x)-w+.18*pow(sat(q.y-.55),2.)*4.,abs(q.y)-1.);
    float body=cover(d,px), rim=smoothstep(.1,.0,abs(q.y+.94));
    vec3 paper=mix(vec3(2.2,1.2,.42),vec3(1.2,.44,.14),smoothstep(-.9,1.,q.y+.35*q.x*q.x))*heat;
    paper*=.86+.14*smoothstep(.02,.07,abs(abs(q.x)-.33));
    return paper*(1.-.45*rim)*body;
}
void main(){
    vec2 p = (gl_FragCoord.xy - .5*R) / R.y;
    float t = T;
    const float shore=-.17;
    float deep=shore-p.y; bool wet=deep>0.; vec2 q=p;
    if(wet){ q.y=shore+deep*1.03; q.x+=(vn(vec2(p.x*7.,deep*130./(1.+deep*5.)-.5*t))-.5)*(.006+.05*deep); }
    float up=sat((q.y-shore)/.67);
    vec3 c=mix(vec3(.5,.25,.42),vec3(.13,.1,.3),smoothstep(0.,.55,up)); c=mix(c,vec3(.02,.028,.1),smoothstep(.45,1.,up));
    c+=vec3(.3,.13,.09)*exp(-up*9.);
    if(!wet) c+=starField(p*R.y,17.,.26,.65)*smoothstep(.15,.6,up);
    for(int i=0;i<3;i++){
        float f=float(i), e=shore+.135-.047*f+.05*sin(q.x*(2.1+.8*f)+f*2.1)+.035*vn(vec2(q.x*5.,f*3.));
        c=mix(c,mix(vec3(.17,.105,.25),vec3(.035,.03,.085),f*.5),cover(q.y-e,1.5*pxl()));
    }
    for(int k=0;k<3;k++){
        float f=float(k), cell=.12+.085*f, b=.0066+.0088*f; vec2 g=vec2(q.x+.004*t*(.4+f*.3),q.y-.0065*t*(1.+f*.5)), id=floor(g/cell);
        for(int j=0;j<4;j++){
            vec2 n=id+vec2(j&1,j>>1)-step(fract(g/cell),vec2(.5)); vec4 h=hs4(n+f*57.+9.);
            if(h.x>.58) continue;
            vec2 o=(n+.5+.42*(h.yz-.5))*cell+vec2(.008*sin(t*.3+h.w*20.),0.), d=g-o;
            float alive=smoothstep(shore+.015,shore+.12,q.y-d.y), heat=(.8+.2*sin(t*(1.6+h.y)+h.z*30.))*(.55+.45*h.w)*alive;
            if(heat<.01) continue;
            c+=vec3(.95,.36,.1)*heat*(.42*exp(-dot(d,d)/(b*b*20.))+.13*exp(-length(d)/(b*4.)));
            vec3 l=lantern(d/b,1.5*pxl()/b,heat*1.15); c=mix(c,l,sat(l.r*1.3));
        }
    }
    if(wet){
        c*=mix(vec3(.86,.82,.9),vec3(.5,.5,.66),sat(deep*2.6));
        c+=vec3(.34,.17,.1)*exp(-deep*34.)*.5;
        c+=vec3(.55,.24,.1)*pow(vn(vec2(p.x*22.,deep*210./(1.+deep*6.)-.7*t)),7.)*.7;
    }
    gl_FragColor = vec4(ydFinish(c,p),1.);
}
