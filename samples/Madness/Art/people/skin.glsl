// A face in the cold. Red is shade, green where cold reddens the skin, blue where a beard grows. The instance's w is the frost.

vec3 bent(vec3 n, vec3 p, vec2 uv, vec2 slope) {
    vec3 a = dFdx(p), b = dFdy(p);
    vec2 c = dFdx(uv), d = dFdy(uv);
    vec3 u = cross(b, n) * c.x + cross(n, a) * d.x, v = cross(b, n) * c.y + cross(n, a) * d.y;
    float size = inversesqrt(max(max(dot(u, u), dot(v, v)), 1e-20));
    return normalize(n + (u * slope.x - v * slope.y) * size);
}

float pores(vec2 p) { return noise2(p * 1500.) * .55 + noise2(p * 3100. + 7.) * .3 + noise2(p * 640. + 3.) * .35; }
float grey(vec2 p) { return dot(texture(portrait, p).rgb, vec3(.33)); }

void surface(inout Surface s, SurfaceInput i) {
    // The picture holds only the part of the sheet with the head.
    vec2 p = (i.uv - vec2(.63574, .16992)) / vec2(.36426, .68604);
    vec3 color = texture(portrait, p).rgb;
    float open = i.color.r, cold = i.color.g, stubble = i.color.b;
    float lips = smoothstep(.36, .52, (color.r - color.g) / max(color.r, .01) - .18);
    // Weeks of wind: red on nose, cheeks and ears, grey elsewhere.
    float patchy = noise2(i.uv * 60.) * .6 + noise2(i.uv * 170.) * .4;
    color = mix(color, color * vec3(1.05, .60, .55), cold * look.w * (.55 + .8 * patchy));
    color *= look.rgb * mix(.60, 1., open);
    // Hair that was shaved some days ago.
    float dots = smoothstep(.38, .75, noise2(i.uv * 2300.) * .6 + noise2(i.uv * 900.) * .4);
    color = mix(color, beard.rgb, stubble * beard.w * mix(.45, .95, dots) * (1. - lips));
    float scalp = clamp((1. - i.color.a) * 1.3 - .45 * noise2(i.uv * 140.), 0., 1.);
    color = mix(color, beard.rgb * mix(.7, 1.2, noise2(i.uv * vec2(900., 260.))), scalp * .92);
    const float e = .00016, f = .0014;
    float h = pores(i.uv), g = grey(p);
    vec2 slope = vec2(pores(i.uv + vec2(e, 0.)) - h, pores(i.uv + vec2(0., e)) - h) * .9;
    vec2 crease = vec2(grey(p + vec2(f, 0.)) - g, grey(p + vec2(0., f)) - g) * 9.;
    float near = 1. - smoothstep(.8, 3.5, distance(i.position, cameraPosition()));
    s.normal = bent(i.normal, i.position, i.uv, -(slope * mix(.55, .3, lips) + crease) * near);
    float rough = mix(.52 + .10 * (noise2(i.uv * 210.) - .5) - .06 * cold, .38, lips) + .06 * h;
    // Rime in the stubble, on brow and cheekbones.
    float rime = i.instance.w * smoothstep(.55, .95, dots * .5 + patchy * .5 + stubble * .35 + max(0., i.normal.y) * .2) * (stubble * .8 + .12);
    s.baseColor = mix(color, vec3(.80, .84, .88), rime);
    s.roughness = mix(rough, .8, rime);
    s.metallic = 0.;
    s.occlusion = mix(.4, 1., open);
}
