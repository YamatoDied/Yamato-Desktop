// Atelier  |  Yamato Desktop

void main(){
    vec2 uv = gl_FragCoord.xy / R;
    vec2 p = (gl_FragCoord.xy - .5*R) / R.y;
    float t = T;
    vec3 ink=vec3(.068,.16,.22),red=vec3(.89,.27,.18),gold=vec3(.96,.65,.16);
    vec3 c=vec3(.95,.9,.8);
    vec2 q=p-vec2(.21,.01);
    c=mix(c,red,ydDisk(q-vec2(.16,.125)-.022*vec2(cos(.31*t),sin(.27*t)),.226));
    vec2 hd=rot(.55*sin(t*.33))*(q+vec2(.16,-.125)); c=mix(c,ink,ydDisk(hd,.158)*cover(-hd.y,1.4*pxl()));
    c=mix(c,gold,ydDisk(q+vec2(.157,.095)-.030*vec2(sin(.24*t),cos(.35*t)),.158));
    vec2 v=rot(.30*sin(t*.42))*q;
    vec2 hg=rot(-.30*sin(t*.42)+.20*sin(t*.42-.9))*vec2(0,-.25);                                    // the weight hangs down and swings after the arm
    c=mix(c,ink,ydStroke(v,vec2(-.48,0),vec2(.49,0),.005));
    c=mix(c,ink,ydStroke(v,vec2(-.46,0),vec2(-.46,0)+hg,.002));
    c=mix(c,red,ydDisk(v+vec2(.46,0)-hg,.061));
    c=mix(c,ink,ydBox(q-vec2(.165,-.196),vec2(.14,.178),.002));
    float hole=length(q-vec2(.165,-.233));
    c=mix(c,vec3(.95,.9,.8),ydDisk(q-vec2(.165,-.233),.118)*cover(.002-abs(fract(hole*60.-t*.45)-.5)*.008,.002));
    c=mix(c,ink,ydDisk(q-vec2(.16,.125)-.337*vec2(cos(.71+.16*t),sin(.71+.16*t)),.046));
    gl_FragColor = vec4(ydFinish(c,p),1.);
}
