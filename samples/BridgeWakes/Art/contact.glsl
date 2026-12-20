// Diffuse contact under the chassis and a tighter tire print. The footprint
// is expressed in the vehicle's local coordinates and stays on the road.
void surface(inout Surface s, SurfaceInput i) {
    vec2 p = abs(i.uv*2.-1.);
    float f = dot(p*p,p*p);
    s.alpha = i.instance.x*(1.-smoothstep(.06,1.,f));
    s.baseColor = vec3(.001,.002,.004);
    s.roughness = 1.;
    s.metallic = 0.;
}
