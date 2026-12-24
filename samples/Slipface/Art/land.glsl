// Dunes and mountains beyond the ground that is loaded. Vertex colors hold the shares of sand, mud and snow, and rock is the rest.
void surface(inout Surface s, SurfaceInput i) {
    vec3 p = i.position;
    float away = distance(p, cameraPosition()), fine = 1. - smoothstep(250., 900., away);
    float wide = noise2(p.xz * .021) * .6 + noise2(p.xz * .057 + 3.) * .4, vast = noise2(p.xz * .0021) * .6 + noise2(p.xz * .0065 + 5.) * .4;
    vec3 dune = mix(vec3(.52, .345, .195), vec3(.67, .50, .325), mix(vast, wide, fine));
    vec3 pan = mix(vec3(.27, .21, .155), vec3(.42, .34, .26), wide);
    vec4 share = vec4(i.color.rgb, max(0., 1. - i.color.r - i.color.g - i.color.b));
    float high = smoothstep(110., 260., p.y), steep = 1. - i.normal.y;

    // Scanned rock at two sizes stands in for what the mesh is too coarse to show.
    vec3 w = i.normal * i.normal;
    w /= w.x + w.y + w.z;
    #define WALL(size) (texture(rock, p.zy / size, 1.2) * w.x + texture(rock, p.xz / size, 1.2) * w.y + texture(rock, p.xy / size, 1.2) * w.z)
    vec4 large = WALL(410.), small = WALL(97.);
    float form = large.a * .6 + small.a * .4, bare = clamp(share.w + share.b * .9 + high, 0., 1.);
    vec3 a = dFdx(p), b = dFdy(p), u = cross(b, i.normal), v = cross(i.normal, a);
    float area = dot(a, u), relief = (large.a * 24. + small.a * 5. * (1. - smoothstep(500., 1800., away))) * bare;
    vec3 n = normalize(abs(area) * i.normal - clamp(sign(area) * (dFdx(relief) * u + dFdy(relief) * v), -.7 * abs(area), .7 * abs(area)));
    vec3 strata = mix(vec3(.19, .14, .115), vec3(.37, .28, .21), vast) * mix(large.rgb, small.rgb, .5) * 2. * mix(.7, 1.1, noise2(vec2(p.y * .045 + vast * 3., 2.)));

    // Snow lies on the heights and in the gullies, and slides off what stands out.
    float cover = smoothstep(.42, .62, share.b * .9 + smoothstep(90., 330., p.y) * .85 - (1. - n.y) * .75 - steep * .35 + (.5 - form) * .55);
    vec3 color = dune * share.r + pan * share.g + strata * (share.w + share.b);
    s.baseColor = mix(color, vec3(.74, .79, .87), cover);
    s.normal = normalize(mix(n, i.normal, cover * .45));
    s.roughness = .95;
    s.specular = .4;
    s.occlusion = mix(1., .6 + .4 * form, bare);
    s.metallic = 0.;
    s.alpha = 1.;
}
