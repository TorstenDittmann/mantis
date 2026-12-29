// Kit.Pane packs the panorama, seed and room dimensions into the vertex color.
// Project all the panes of a shop into one box so mullions never split the image.
void surface(inout Surface s, SurfaceInput i) {
    vec3 right = normalize(cross(vec3(0., 1., 0.), i.normal));
    vec2 size = vec2(floor(i.color.b) / 20., fract(i.color.b) * 10.);
    vec2 slope = -vec2(dot(i.view, right), i.view.y) / (max(.005, dot(i.view, i.normal)) * size);
    float id = floor(i.color.r * 32.), seed = fract(i.color.g);
    bool shop = i.color.g >= 1.5;
    float depth = shop ? 6. : 4.;
    VgpuInteriorHit hit = vgpuInteriorMapping(clamp(i.uv / size, 0., 1.), slope, depth);
    vec3 ray = vec3(hit.position.xy * size, hit.position.z) - vec3(size.x * .5, 1.55, depth * .38);
    ray = normalize(ray);
    vec2 uv = vec2(atan(ray.x, ray.z) / 6.2831853 + .5, acos(clamp(ray.y, -1., 1.)) / 3.1415927);
    vec2 cell = vec2(mod(id, 2.), floor(id * .5));
    vec3 inside = textureLod(rooms, (cell + clamp(uv, .005, .995)) / vec2(2., 8.), .6).rgb;
    float lit = shop ? 1. : step(.38, seed);
    float shade = mix(.012, shop ? (i.color.g > 2.25 && id == 1. ? .42 : .095) : .37, lit);
    vec3 light = inside * vgpuBlackbodyColor(shop ? 4850. : 2400. + 4100. * seed);
    if (!shop && i.uv.y > 1.25 + seed) {
        float blind = vgpuStripeMask(i.uv.y * 11., .72, .12);
        light = mix(light, vec3(.17, .11, .055), blind);
    }
    float streaks = noise2(i.uv * vec2(50., 2.)) * noise2(i.uv * 5.);
    s.emissive = exposure.x * shade * light * (.88 + .3 * streaks);
    s.baseColor = vec3(.008, .013, .022) + .022 * streaks;
    s.roughness = .16 + .12 * streaks;
}
