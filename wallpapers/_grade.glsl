// Post-scene wrapper: applies density zoom (GQ.w), optional two-tone grading (GQ.x/G1/G2), saturation (GQ.y), brightness (GQ.z),
// while preserving HDR light (> 1.0) for Post.Bloom and Post.Resolve's IGN dither.
void main(){
  ydFC = vec4((gl_FragCoord.xy - .5*R) * GQ.w + .5*R, gl_FragCoord.zw);
  sceneMain();
  vec3 c = max(ydOut.rgb, 0.0);
  if (GQ.x > 0.001) {
    float l = dot(c, vec3(.2126, .7152, .0722));
    vec3 duo = mix(G1 * (.15 + l*1.6), mix(G2, vec3(1.0), .2) * max(1.0, l), smoothstep(.3, 1.0, l));
    c = mix(c, duo, GQ.x);
  }
  c = mix(vec3(dot(c, vec3(.2126, .7152, .0722))), c, GQ.y) * GQ.z;
  ydOut = vec4(max(c, 0.0), 1.0);
}
