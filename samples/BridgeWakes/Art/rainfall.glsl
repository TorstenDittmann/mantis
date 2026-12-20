// The geometry gives each streak a world position, motion and occlusion.
// Taper the ends of the exposure and scatter more light near street lamps.
void surface(inout Surface s, SurfaceInput i) {
    vec2 p = 2.*i.uv-1.;
    float shape = exp(-p.x*p.x*3.8)*(1.-smoothstep(.11,1.,abs(p.y)));
    s.alpha = shape*i.instance.w;
    s.baseColor = vec3(.014,.025,.042);
    s.metallic = 0.;
    s.roughness = .49;
    s.emissive = i.instance.rgb*(1.-.21*p.y);
}
