// Vapor and blown snow: a soft card that faces the camera. The instance carries its thickness, how torn it is, a number of its
// own and whether it streams along with the wind.
void surface(inout Surface s, SurfaceInput i) {
    vec2 p = i.uv;
    float own = i.instance.b * 91., torn = i.instance.g, stream = i.instance.a;
    vec2 q = mix(p * 1.7, vec2(p.x * 2.4, p.y * 1.9), stream) + own + vec2(0., -.25) * i.time * torn;
    float a = noise2(q) * .55 + noise2(q * 2.3 + 5.) * .28 + noise2(q * 5.1 + 9.) * .17;
    float r = dot(p, p);
    float body = 1. - smoothstep(.05, 1., r + (a - .5) * .7 * torn);
    float thick = body * body * mix(1., smoothstep(.30, .72, a), torn);
    float near = smoothstep(.25, 1.1, distance(i.position, cameraPosition()));
    s.alpha = clamp(thick * i.instance.r * near, 0., 1.);
    s.baseColor = vec3(.88, .90, .94);
    // Lit from everywhere, most from the side of the sun.
    s.normal = normalize(i.view * .4 + sunward.xyz + vec3(0., .35, 0.) + .5 * vec3(p.x, p.y, 0.));
    s.roughness = 1.;
    s.metallic = 0.;
    s.occlusion = 1.;
}
