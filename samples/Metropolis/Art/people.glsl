// The cloth's own tint is in the vertex color, which the engine has applied to the base map. Hair and lashes have gaps in
// their base map, and their cards are seen from both sides. The whole part of uv.x is the piece of clothing: 0 is skin, 3 hair.
void surface(inout Surface s, SurfaceInput i) {
    float part = floor(i.uv.x);
    s.metallic = 0.;
    s.scatter = part == 0. ? vec3(.45, .17, .09) : vec3(0.);
    if (part == 0.) {
        // Pores and grease, and a little less gleam than plastic.
        float pores = noise2(i.uv * 900.);
        s.roughness = clamp(.5 + .16 * (pores - .5), .3, 1.);
        s.baseColor *= .94 + .12 * pores;
    } else if (part == 3.) {
        float strand = noise2(i.uv * vec2(1400., 90.));
        s.baseColor *= .7 + .6 * strand;
        s.roughness = .48 + .2 * strand;
    } else s.roughness = clamp(s.roughness, .35, 1.);
}
