// Cloth and leather of the climber. The weave holds light and dark around a middle gray and the tint gives the color. Vertex
// colors carry how open a place is to the sky, where mud and stone dust gather, and where edges wear.

vec3 bent(vec3 n, vec3 p, vec2 uv, vec2 slope) {
    vec3 a = dFdx(p), b = dFdy(p);
    vec2 c = dFdx(uv), d = dFdy(uv);
    vec3 u = cross(b, n) * c.x + cross(n, a) * d.x, v = cross(b, n) * c.y + cross(n, a) * d.y;
    float size = inversesqrt(max(max(dot(u, u), dot(v, v)), 1e-20));
    return normalize(n + (u * slope.x - v * slope.y) * size);
}

void surface(inout Surface s, SurfaceInput i) {
    vec2 p = i.uv * look.x;
    vec3 thread = texture(weave, p).rgb / .32, form = texture(relief, p).rgb;
    // From afar the ribs of the hat and the stitches run together.
    float blur = smoothstep(.0012, .0045, max(length(dFdx(i.position)), length(dFdy(i.position))));
    form.rg = mix(form.rg, vec2(.5), blur);
    form.b = mix(form.b, .55, blur);
    vec3 normal = i.normal;
    if (wear.w > 0.) {
        vec3 beside = normalize(cross(vec3(0., 1., 0.), i.normal) + vec3(1e-4, 0., 0.));
        normal = normalize(normal + beside * (i.color.a * 2. - 1.) * blur);
    }
    float open = mix(i.color.r, max(i.color.r, .8), blur * wear.w), mud = i.color.g, edge = i.color.b * (1. - blur * wear.w);
    vec2 q = i.uv * look.w;
    float broad = noise2(q * 7.) * .5 + noise2(q * 19. + 3.) * .3 + noise2(q * 53.) * .2;
    float fine = noise2(q * 170.) * .6 + noise2(q * 410.) * .4;

    vec3 color = tint.rgb;
#ifdef MATERIAL_PAINTED
    vec2 at = i.uv, across = dFdx(i.uv), down = dFdy(i.uv);
    // A flag has its emblem on both sides, and neither shows it mirrored.
    if (wear.w < 0. && dot(cross(dFdx(i.position), dFdy(i.position)), i.view) * (across.x * down.y - across.y * down.x) > 0.) {
        at.x = 1. - at.x; across.x = -across.x; down.x = -down.x;
    }
    color = textureGrad(paint, at, across, down).rgb * tint.rgb;
#endif
    // Dyes fade unevenly, and threads that stand out have lost more.
    color *= mix(.74, 1.2, broad) * mix(vec3(1.), thread, tint.w);
    color *= mix(.62, 1.08, form.b);
    float worn = smoothstep(.16, .5, edge + (fine - .5) * .3) * wear.x;
    color = mix(color, color * 1.35 + vec3(.05, .042, .032), worn);
    // Dust lies on what sticks out, and mud fills the weave.
    float soiled = smoothstep(.32, .78, mud * .8 + (broad - .5) * .9 + (fine - .5) * .35) * soil.w;
    vec3 dust = soil.rgb * mix(.75, 1.2, fine);
    color = mix(color, dust, soiled * .72);
    // Damp and shade in the folds.
    color *= mix(.55, 1., open);
    float facing = clamp(dot(normal, i.view), 0., 1.);
    // Loose fibers catch the light at the outline.
    color *= 1. + wear.y * pow(1. - facing, 3.);
    s.baseColor = color;
    s.roughness = clamp(look.z + (fine - .5) * .14 + soiled * .2 - worn * wear.z + (form.b - .5) * .1, .2, 1.);
    s.metallic = 0.;
    s.occlusion = mix(.3, 1., open) * mix(.65, 1., form.b);
    s.alpha = 1.;
    s.normal = bent(normal, i.position, i.uv, (form.rg * 2. - 1.) * look.y);
}
