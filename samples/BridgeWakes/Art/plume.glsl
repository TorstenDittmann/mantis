// Transparent hot gas carried aft. The instance tracks the same shifts as the motor.
void surface(inout Surface s, SurfaceInput i) {
    float a = 6.283185*i.uv.x;
    float u = i.uv.y;
    vec2 p = vec2(cos(a),sin(a));
    float t = i.time;
    float n = noise2(2.3*p+vec2(7.*u-11.*t,4.*u+1.6*t));
    float m = noise2(p*3.5+vec2(13.*u-18.*t,3.*u-1.4*t));
    float jet = 1.-smoothstep(.01,.205+.31*i.instance.y,u+.08*(n-.4));
    float edge = smoothstep(.02,.43,abs(dot(i.normal,i.view)));
    s.normal = normalize(i.normal+vec3(0.,n-.5,m-.5)*1.6);
    s.baseColor = vec3(1.);
    s.alpha = edge * (.72-.72*smoothstep(.08,.98,u)) * (.34+.58*n+.26*m);
    s.emissive = jet * i.instance.y * (.21+1.24*n) * vec3(16.,3.18,.18);
}
