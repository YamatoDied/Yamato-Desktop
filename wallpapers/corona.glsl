// Total eclipse  |  Yamato Desktop

void main(){
    vec2 uv = gl_FragCoord.xy / R;
    vec2 p = (gl_FragCoord.xy - .5*R) / R.y;
    float t = T;
    vec2 q=p-vec2(.0,.03);
    float r=length(q), a=atan(q.y,q.x+.00001);
    vec2 n=vec2(cos(a),sin(a));
    float fleck=fbm3(n*15.+vec2(3.*r,.086*t))+.3*vn(n*78.+.07*t);
    float d=r-.194;
    vec3 fire=vec3(1.63,.555,.127);
    vec3 c=vec3(.027,.018,.042)+.42*starField(p*R.y,16.,.24,.72);
    c+=fire*(ydWave(d,.018)+.59*ydWave(d,.118)*fleck*fleck+.32*ydWave(d,.29)*fleck);
    c+=vec3(2.,1.48,.66)*ydWave(d,.0035);
    c=mix(c,vec3(.012,.01,.023),cover(d+.0009,pxl()));
    vec2 spark=q-.195*vec2(cos(.085*t),sin(.085*t));
    c+=vec3(1.9,1.54,1.)*(ydHalo(spark,.027)+.29*ydHalo(spark*vec2(.15,2.),.022));
    gl_FragColor = vec4(ydFinish(c,p),1.);
}
