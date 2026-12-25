// Hot water: nearly black where it is deep, green and milky at its edge, and never quite still. The vertex normal looks sideways, so no snow stays on it.
//   uv  the way it flows, times how fast.  color R how near the edge is, G how much it boils
void surface(inout Surface s, SurfaceInput i) {
    vec2 p = i.position.xz - i.uv * i.time, slope = vec2(0.); float t = i.time, away = distance(i.position, cameraPosition());
    for (int k = 0; k < 5; k++) { float f = float(k), size = 5. * pow(1.8, f); vec2 way = vec2(cos(f * 2.4 + .6), sin(f * 2.4 + .6)); slope += way * cos(dot(p, way) * size + t * sqrt(9.8 * size) * .3 + 6. * noise2(p * 1.7 + f * 3.)) * .013; }
    // The spring comes up in rings that wander.
    for (int k = 0; k < 2; k++) { float f = float(k); vec2 at = i.position.xz - vec2(noise2(vec2(f * 7.1, floor(t * .5 + f * .5))) - .5, noise2(vec2(floor(t * .5 + f * .5), f * 3.3)) - .5) * 1.4; float r = length(fract(at * .35) - .5) / .35; slope += normalize(fract(at * .35) - .5 + .001) * .06 * i.color.g * sin(r * 40. - t * 9.) * exp(-r * 3.); }
    float calm = 1. / (1. + .010 * away * away), edge = i.color.r, scum = smoothstep(.62, .74, noise2(p * 3.1 + 1.) * .6 + noise2(p * 11.) * .25 + .30 * edge);
    s.baseColor = mix(vec3(.006, .015, .014), vec3(.055, .095, .080), edge * edge); s.baseColor = mix(s.baseColor, vec3(.20, .23, .21), scum * edge * .5);
    s.normal = normalize(vec3(-slope.x * calm, 1., -slope.y * calm)); s.roughness = .05 + .2 * scum * edge; s.metallic = 0.; s.alpha = 1.; s.occlusion = 1.; s.puddles = 0.; s.specular = 1.;
}
