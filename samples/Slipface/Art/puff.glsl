// Sand in the air, blown snow, breath of the engine and smoke of the stove: a soft card that faces the camera. The instance carries its
// thickness, how torn it is, a number of its own and whether it streams along with the wind. The data holds its color, and 1 for a clod.
void surface(inout Surface s, SurfaceInput i) {
    vec2 p = i.uv;
    float own = i.instance.b * 91., torn = i.instance.g, stream = i.instance.a, r = dot(p, p);
    vec2 q = mix(p * 1.5, vec2(p.x * 2.4, p.y * 1.9), stream) + own + vec2(0., -.2) * i.time * torn;
    float a = noise2(q) * .52 + noise2(q * 2.3 + 5.) * .28 + noise2(q * 5.1 + 9.) * .20;
    float body = 1. - smoothstep(.05, 1., r + (a - .5) * .8 * torn);
    float thick = body * body * mix(1., smoothstep(.28, .70, a), torn);
    float near = smoothstep(.4, 2.2, distance(i.position, cameraPosition()));
    s.alpha = clamp(thick * i.instance.r * near, 0., 1.);
    s.alpha = mix(s.alpha, step(r + (a - .5) * .9, .62) * near, i.data.a);
    s.baseColor = i.data.rgb * .72 * mix(1., .8 + .4 * a, torn);
    // Lit from everywhere, most from the side of the sun.
    s.normal = normalize(i.view * .4 + sunward.xyz * 1.1 + vec3(0., .3, 0.) + .4 * vec3(p.x, p.y, 0.));
    s.roughness = 1.;
    s.specular = 0.;
    s.metallic = 0.;
    s.occlusion = 1.;
}
