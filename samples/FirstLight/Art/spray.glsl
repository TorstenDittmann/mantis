// A soft disc that faces the camera: an airborne water parcel, or a glowing pollen mote.
// The instance colour carries opacity, aeration and brightness.
void surface(inout Surface s, SurfaceInput i) {
    vec2 d = i.uv * 2. - 1.;
    // Soft across the streak, softer still toward its ends.
    float r = clamp(1. - d.x * d.x, 0., 1.) * clamp(1. - d.y * d.y, 0., 1.);
    vec4 c = i.instance;
    s.alpha = clamp(r * r * r * c.x, 0., 1.);
    // Clear water is a deep blue-grey; aerated water turns to pale foam, as in the original film.
    vec3 dense = mix(vec3(.2, .33, .42), vec3(.62, .76, .84), c.y);
    s.baseColor = dense * tint.w;
    s.metallic = 0.;
    s.roughness = .6;
    s.normal = normalize(i.view + vec3(d, 0.) * .3);
    s.emissive = (dense * shine.x + tint.rgb) * c.z;
}
