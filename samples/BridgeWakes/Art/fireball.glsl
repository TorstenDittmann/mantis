// Surface turbidity changes as hot gas rolls away from each impact.
// Sample both projections so a side view cannot collapse to a stripe.
void surface(inout Surface s, SurfaceInput i) {
    float t = i.instance.x;
    vec3 d = i.position-i.instance.yzw;
    vec2 p = vec2(d.z-.37*d.x,d.y-.12*d.x);
    p += vec2(i.instance.w*3.31,-t*3.25);
    float drift = noise2(1.57*p+2.*vec2(d.x+t,-t));
    vec2 wind = vec2(drift,noise2(2.03*p.yx+vec2(.38*t,d.x)));
    float w = noise2(3.67*p+2.39*wind);
    float b = noise2(7.23*p+vec2(3.14*w,drift));
    float n = .37*drift+.31*w+.19*b+.13*noise2(17.94*p+vec2(w,b));
    float facing = abs(dot(i.normal,i.view));
    float heat = 1.9*(n-.44)+.32*facing-1.18*t;
    float fire = smoothstep(-.07,.32,heat);
    float white = smoothstep(.21,.65,heat);
    float edge = smoothstep(.41,1.06,facing+1.82*(n-.53));
    s.baseColor = vec3(.042,.029,.023)*(.36+n);
    s.roughness = 1.;
    s.alpha = .86*(1.-smoothstep(.37,.8,t))*edge;
    s.emissive = (1.-smoothstep(.16,.63,t))*(fire*vec3(6.09,.54,.028)+white*vec3(8.,4.7,.78));
}
