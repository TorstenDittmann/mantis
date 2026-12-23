// The skin of the face. Vertex colors carry shade and where the cold reddens it.

vec3 bent(vec3 n, vec3 p, vec2 uv, vec2 slope) {
    vec3 a = dFdx(p), b = dFdy(p);
    vec2 c = dFdx(uv), d = dFdy(uv);
    vec3 u = cross(b, n) * c.x + cross(n, a) * d.x, v = cross(b, n) * c.y + cross(n, a) * d.y;
    float size = inversesqrt(max(max(dot(u, u), dot(v, v)), 1e-20));
    return normalize(n + (u * slope.x - v * slope.y) * size);
}

float pores(vec2 p) { return noise2(p * 1500.) * .55 + noise2(p * 3100. + 7.) * .3 + noise2(p * 640. + 3.) * .35; }

void surface(inout Surface s, SurfaceInput i) {
    // The picture holds only the part of the sheet with the head.
    vec2 p = (i.uv - vec2(.63574, .16992)) / vec2(.36426, .68604);
    vec3 color = texture(portrait, p).rgb;
    // Freckles stay, but the light of a photograph does not.
    float gray = dot(color, vec3(.33));
    color = mix(color, vec3(.46, .29, .215) * (.45 + .55 * gray / .30), .5);
    float open = i.color.r, cold = i.color.g;
    float lips = smoothstep(.36, .52, (color.r - color.g) / max(color.r, .01) - .18);
    color = mix(color, color * vec3(1.02, .66, .62), cold * .26 * (.7 + .6 * noise2(i.uv * 60.)));
    color *= look.rgb * mix(.72, 1., open);
    const float e = .00016;
    float h = pores(i.uv);
    vec2 slope = vec2(pores(i.uv + vec2(e, 0.)) - h, pores(i.uv + vec2(0., e)) - h);
    float near = 1. - smoothstep(.8, 3., distance(i.position, cameraPosition()));
    s.normal = bent(i.normal, i.position, i.uv, -slope * mix(.55, .3, lips) * near);
    s.baseColor = color;
    // Oil on nose and brow, a dry frosted cheek, and damp lips.
    s.roughness = mix(.50 + .10 * (noise2(i.uv * 210.) - .5) - .07 * cold, .34, lips) + .06 * h;
    s.metallic = 0.;
    s.occlusion = mix(.45, 1., open);
}
