// Atelier  |  Yamato Desktop

void main(){
    vec2 uv = gl_FragCoord.xy / R;
    vec2 p = (gl_FragCoord.xy - .5*R) / R.y;
    float t = T;
    vec3 ink=vec3(.068,.16,.22),red=vec3(.89,.27,.18),gold=vec3(.96,.65,.16);
    vec3 c=vec3(.95,.9,.8);
    vec2 q=p-vec2(.21,.01);
    c=mix(c,red,ydDisk(q-vec2(.16,.125),.226));
    c=mix(c,ink,ydDisk(q+vec2(.16,-.125),.158)*step(.125,q.y));
    c=mix(c,gold,ydDisk(q+vec2(.157,.095),.158));
    vec2 v=rot(.24*sin(t*.26))*q;
    c=mix(c,ink,ydStroke(v,vec2(-.48,0),vec2(.49,0),.005));
    c=mix(c,ink,ydStroke(v,vec2(-.46,0),vec2(-.46,-.25),.002));
    c=mix(c,red,ydDisk(v+vec2(.46,.25),.061));
    c=mix(c,ink,ydBox(q-vec2(.165,-.196),vec2(.14,.178),.002));
    float hole=length(q-vec2(.165,-.233));
    c=mix(c,vec3(.95,.9,.8),ydDisk(q-vec2(.165,-.233),.118)*cover(.002-abs(fract(hole*60.)-.5)*.008,.002));
    c=mix(c,ink,ydDisk(q-vec2(.416,.346),.046));
    gl_FragColor = vec4(ydFinish(c,p),1.);
}
