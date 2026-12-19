// A soft disc that faces the camera: an airborne water parcel, or a glowing pollen mote.
// The instance colour carries opacity, aeration and brightness.
void surface(inout Surface s, SurfaceInput i) {
    vec2 d = i.uv * 2. - 1.;
    float r = clamp(1. - dot(d, d), 0., 1.);
    vec4 c = i.instance;
    s.alpha = clamp(r * r * c.x, 0., 1.);
    vec3 dense = mix(vec3(.42, .55, .6), vec3(.78, .88, .92), c.y);
    s.baseColor = dense * tint.w;
    s.metallic = 0.;
    s.roughness = .6;
    s.normal = normalize(i.view + vec3(d, 0.) * .3);
    s.emissive = (dense * shine.x + tint.rgb) * c.z;
}
