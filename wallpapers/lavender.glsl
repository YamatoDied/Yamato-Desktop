// Lavender field  |  Yamato Desktop

void main(){
    vec2 p = (gl_FragCoord.xy - .5*R) / R.y;
    float t = T;
    const float hor=.045;
    vec2 s=p-vec2(.27,.172);
    float up=sat((p.y-hor)/.46);
    vec3 c=mix(vec3(1.02,.6,.44),vec3(.62,.42,.68),smoothstep(0.,.5,up));
    c=mix(c,vec3(.27,.27,.56),smoothstep(.42,1.,up));
    c+=vec3(.62,.32,.16)*ydHalo(s,.34)+vec3(.5,.36,.2)*ydHalo(s,.13);
    float veil=smoothstep(.46,.74,fbm3(vec2(p.x*1.7+.012*t,p.y*8.)));
    c=mix(c,vec3(1.06,.66,.6),veil*.42*smoothstep(0.,.25,up));
    c=mix(c,vec3(1.35,1.08,.78),ydDisk(s,.052));
    for(int i=0;i<3;i++){
        float f=float(i), e=hor+.085-.031*f+.034*sin(p.x*(2.3+f)+f*2.4+1.)+.02*vn(vec2(p.x*6.,f*7.));
        vec3 hill=mix(vec3(.68,.43,.62),vec3(.33,.25,.45),f*.5)+vec3(.24,.1,.04)*ydHalo(vec2(s.x,0.),.42);
        c=mix(c,hill,cover(p.y-e,1.5*pxl()));
    }
    float bank=hor+.004+.006*sin(p.x*3.);
    for(int i=0;i<3;i++){
        float f=float(i); vec2 o=p-vec2(-.5+.12*f-.03*f*f,bank); float k=.05-.009*f;
        float crown=length(vec2(o.x*1.12,o.y-k*1.35))-k*(.86+.3*vn(o*46.+f*5.));
        c=mix(c,mix(vec3(.13,.13,.2),vec3(.36,.24,.3),smoothstep(-.6,.9,(o.x+o.y)/k)*.8),max(cover(crown,2.*pxl()),ydStroke(o,vec2(0),vec2(0,k),.0045)));
    }
    if(p.y<bank){
        float d=bank-p.y, z=.135/(d+.012), x=(p.x-.16)*z;
        x+=.05*sin(z*1.3);
        float row=x*2.35, id=floor(row), f=fract(row)-.5, near=smoothstep(4.5,.55,z);
        float sway=.05*sin(t*.55+id*1.7+z*3.)*near;
        float hump=cos((f+sway)*PI), bush=pow(sat(hump),.62);
        vec2 leaf=vec2(row*34.,z*62.);
        float tuft=vn(leaf*vec2(1.,1.3)), bloom=vn(leaf*2.9+7.);
        vec3 soil=mix(vec3(.13,.1,.13),vec3(.25,.27,.2),fbm3(leaf*.34));
        vec3 lav=mix(vec3(.2,.125,.38),vec3(.6,.39,.86),bush*(.42+.62*tuft));
        lav+=vec3(.4,.27,.4)*smoothstep(.5,.95,bloom)*bush*near;
        lav=mix(lav,vec3(.24,.3,.26),(1.-bush)*.55);
        vec3 g=mix(soil,lav,smoothstep(.16,.42,bush+.22*(tuft-.5)));
        float warm=ydHalo(vec2((p.x-.27)*1.1,d*1.3),.44);
        g+=vec3(.5,.22,.1)*warm*(.25+.75*bush)*(.8+.4*f*clamp((.27-p.x)*3.,-1.,1.));
        c=mix(g,vec3(.78,.48,.66)+vec3(.24,.1,.02)*warm,smoothstep(1.2,6.5,z)*.86);
    }
    for(int i=0;i<10;i++){
        float f=float(i); vec2 o=vec2(hsf(f+3.)*1.9-.95+.05*sin(t*.21+f*2.),-.3+.3*hsf(f+31.)+.035*sin(t*.34+f*4.));
        c+=vec3(1.3,.85,.5)*ydHalo(p-o,.0035)*(.5+.5*sin(t*.7+f*3.));
    }
    gl_FragColor = vec4(ydFinish(c,p),1.);
}
