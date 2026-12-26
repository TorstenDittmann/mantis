//+ lib.glsl
//+ snow.glsl
// The land beyond the close one.
void surface(inout Surface s, SurfaceInput i) {
    vec3 p = i.position, n = normalize(i.normal); distant(s, i.color.rgb, p, n, 1., SIDES(rock, p, n, 19.), texture(rock, p.xz / 83.).rgb);
    // Snow far away under the moon is as bright as a wall under a lamp, and draws the eye from the village. At night it gives half its light back.
    float snow = smoothstep(.30, .50, min(i.color.r, i.color.b)); s.baseColor *= 1. - .5 * snow * night.x;
    s.alpha = 1.;
    // Water runs off a slope, and from here the grass hides what stands between it.
    s.puddles *= .1 * smoothstep(.975, .997, normalize(i.normal).y);
    s.wet *= .3;
    snowed(s, p, n, raised, .12);
}
