// A face of our own, see Skin.cs. The facts hold the slope along both ways of the picture, and the roughness. The vertex's red says how open a place is, green how
// thickly hair grows there.

vec3 bent(vec3 n, vec3 p, vec2 uv, vec2 slope) {
    vec3 a = dFdx(p), b = dFdy(p);
    vec2 c = dFdx(uv), d = dFdy(uv);
    vec3 u = cross(b, n) * c.x + cross(n, a) * d.x, v = cross(b, n) * c.y + cross(n, a) * d.y;
    float hand = dot(a, cross(b, n)) < 0. ? -1. : 1.;
    return normalize(n - hand * (normalize(u + 1e-12) * slope.x + normalize(v + 1e-12) * slope.y));
}

void surface(inout Surface s, SurfaceInput i) {
    s.snow = 0.; // Skin is warm. Hers is not, but on a face it would only look like dirt.
    vec3 color = texture(portrait, i.uv).rgb, shape = texture(facts, i.uv).rgb;
    float open = i.color.r, hair = i.color.g;
    // Below the chin the picture turns a corner, and nothing may be read from the slope there.
    float corner = smoothstep(.016, .004, abs(i.uv.y - .711));
    open = max(open, .7 * max(corner, smoothstep(.705, .725, i.uv.y)));
    color *= look.rgb;
    // The neck ends in the collar bones without a line: its last centimetre takes on the colour of the throat below.
    color = mix(color, flesh.rgb, smoothstep(.785, .838, i.uv.y + .02 * (noise2(i.uv * 900.) - .5)));
    color.b += .33 * max(0., color.g - color.b); // the bake is too yellow in the sun
    // The throat lies in the shadow of the chin, where skin looks more orange than it is.
    color *= mix(vec3(1.), vec3(.99, 1.08, 1.17), smoothstep(.66, .74, i.uv.y));
    // The head below the hair is dark with roots.
    // Single roots, where the hair is parted.
    float root = smoothstep(.55, .35, length(fract(i.uv * vec2(420., 330.) + .4 * noise2(i.uv * 900.)) - .5) * 1.3);
    color = mix(color, scalp.rgb, scalp.w * clamp(smoothstep(.12, .72, hair + .16 * (noise2(i.uv * vec2(700., 160.)) - .5)) + .6 * root * smoothstep(.05, .2, hair), 0., 1.));
    float near = 1. - smoothstep(.3, 1.1, distance(i.position, cameraPosition()));
    const float e = .00022;
    float h = noise2(i.uv * 2100.) + .5 * noise2(i.uv * 4300. + 3.);
    vec2 tiny = vec2(noise2((i.uv + vec2(e, 0.)) * 2100.) + .5 * noise2((i.uv + vec2(e, 0.)) * 4300. + 3.) - h, noise2((i.uv + vec2(0., e)) * 2100.) + .5 * noise2((i.uv + vec2(0., e)) * 4300. + 3.) - h);
    s.normal = bent(i.normal, i.position, i.uv, (shape.rg - .5) * 2. * look.w * (1. - corner) + tiny * .10 * near);
    // Deep in the folds light has been red several times.
    s.baseColor = color * mix(vec3(.84, .73, .68), vec3(1.), smoothstep(.0, .75, open)) * mix(.06, 1., smoothstep(.02, .30, open));
    s.roughness = clamp(shape.b + .05 * h - .03 + hair * .2, .14, 1.);
    // Steam settles on a face, most on brow, nose and cheeks.
    s.roughness = mix(s.roughness, .33 + .16 * noise2(i.uv * 60.), moist.x * smoothstep(.2, .7, open) * (1. - .7 * hair));
    // Whoever has burnt for a long time: soot that has eaten into the skin, thin where the bone is, and cracks in which it is still a little warm.
    if (moist.z > 0.) {
        float n = (noise2(i.uv * 11.) + .5 * noise2(i.uv * 29.) + .25 * noise2(i.uv * 71.)) / 1.75, thick = smoothstep(.34, .60, n + .22 * (1. - open));
        float a = abs(noise2(i.uv * 13. + 1.8 * noise2(i.uv * 7.)) - .5), b = abs(noise2(i.uv * 27. + 9. + 1.5 * noise2(i.uv * 15.)) - .5), crack = max(smoothstep(.020, .004, a), .6 * smoothstep(.024, .006, b)) * smoothstep(.30, .55, n);
        s.baseColor = mix(s.baseColor * vec3(.62, .56, .54), vec3(.020, .016, .014) * (1. + .8 * h), moist.z * (.30 + .62 * thick)) * (1. - .85 * crack);
        s.roughness = mix(s.roughness, .82, .8 * thick); s.emissive += moist.w * crack * thick * vec3(1., .10, .012);
    }
    s.metallic = 0.;
    // Behind the teeth it is dark: no sky shines there.
    float deep = smoothstep(.22, .04, open);
    s.roughness = mix(s.roughness, 1., deep);
    s.occlusion = mix(.12, 1., open) * (1. - deep);
}
