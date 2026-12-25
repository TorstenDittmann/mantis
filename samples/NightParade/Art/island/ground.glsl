//+ lib.glsl
// The floor of the forest. The weights hold the shares of litter, moss, path and shingle. Each picture carries its height in alpha, so stones stand out of what lies between them.
vec2 turned(vec2 p) { return vec2(p.x * .8 - p.y * .6, p.x * .6 + p.y * .8); }
// A second, turned and larger copy takes over with distance and hides that a picture repeats. A macro, because a function cannot take a texture on every backend.
#define TILE(map, p, size) mix(texture(map, (p) / size), texture(map, turned(p) / (size * 3.7)), .22 + .5 * far)
void surface(inout Surface s, SurfaceInput i) {
    vec3 p = i.position; float away = distance(p, cameraPosition()), far = smoothstep(6., 45., away); vec4 share = texture(weights, i.instance.zw + p.xz * i.instance.xy);
    vec4 a = TILE(litter, p.xz, 1.25), b = TILE(mossy, p.xz, 1.1), d = TILE(shingle, p.xz, 1.8); float wide = cloud(p.xz * .23), fine = cloud(p.xz * 3.1);
    // The path is trodden earth with what the wind has blown on it.
    float crumbs = .5 * (texture(shingle, p.zx / 1.3).a + texture(shingle, turned(p.xz) / 3.1).a); vec4 e = vec4(mix(vec3(.150, .108, .074), vec3(.235, .176, .122), .5 * fine + .5 * wide) * (.70 + .5 * crumbs), .30 + .25 * crumbs); e = mix(e, vec4(a.rgb * .8, a.a), smoothstep(.55, .85, a.a + .5 * (wide - .5)) * .8);
    vec4 rise = (vec4(a.a, b.a * .9 + .1, e.a, d.a) * .6 + share) * step(.004, share); float top = max(max(rise.x, rise.y), max(rise.z, rise.w)); vec4 blend = max(rise - top + mix(.16, .5, far), 0.); blend /= blend.x + blend.y + blend.z + blend.w;
    a.rgb *= mix(vec3(.62, .60, .60), vec3(1.15, 1.05, .95), wide); b.rgb *= mix(vec3(.45, .52, .42), vec3(.82, .76, .55), fine);
    s.baseColor = a.rgb * blend.x + b.rgb * blend.y + e.rgb * blend.z + d.rgb * blend.w;
    float high = dot(blend, vec4(a.a, b.a, .55 + e.a, d.a));
    // The slope of the heights bends the light. A few steps beside the place are smoother than the difference between two pixels.
    if (far < .99) {
        const float q = .0045; vec2 x = vec2(q, 0.), z = vec2(0., q);
        vec3 at = vec3(texture(litter, p.xz / 1.25).a, texture(mossy, p.xz / 1.1).a, texture(shingle, p.xz / 1.8).a), ax = vec3(texture(litter, (p.xz + x) / 1.25).a, texture(mossy, (p.xz + x) / 1.1).a, texture(shingle, (p.xz + x) / 1.8).a), az = vec3(texture(litter, (p.xz + z) / 1.25).a, texture(mossy, (p.xz + z) / 1.1).a, texture(shingle, (p.xz + z) / 1.8).a);
        vec3 deep = vec3(.022 * (blend.x + .3 * blend.z), .028 * blend.y, .045 * blend.w) / q; s.normal = normalize(i.normal - (1. - far) * vec3(dot(ax - at, deep), 0., dot(az - at, deep)));
    }
    // Steep ground is bare rock, with moss in its hollows.
    float steep = smoothstep(.80, .66, i.normal.y + .20 * (wide - .5) + .10 * (fine - .5));
    if (steep > 0.) {
        vec3 w = abs(i.normal); w.y *= .4; w /= w.x + w.y + w.z; vec4 r = texture(rock, p.zy / 3.4) * w.x + texture(rock, p.xz / 3.4) * w.y + texture(rock, p.xy / 3.4) * w.z; r.rgb *= vec3(.80, .72, .60) * mix(.55, 1.2, cloud(vec2(p.x + p.z, p.y * .35) * .35));
        steep = clamp(steep + (r.a - high) * steep * (1. - steep) * 3., 0., 1.); s.baseColor = mix(s.baseColor, mix(r.rgb, b.rgb * .8, smoothstep(.45, .7, fine * .6 + (1. - r.a) * .5)), steep); high = mix(high, r.a, steep);
    }
    // From afar the ground is one colour, the same that the far land has, and another season colours it from close by.
    vec3 one = i.color.rgb; float light = dot(s.baseColor, vec3(.3, .55, .15));
    s.baseColor = mix(s.baseColor, one * clamp(light / .06, .35, 1.8), i.color.a * .8 * (1. - blend.w) * (1. - blend.z)); if (away > 90.) s.baseColor = mix(s.baseColor, distant(one, p, normalize(i.normal), SIDES(rock, p, i.normal, 19.), SIDES(rock, p, i.normal, 83.)), smoothstep(90., 185., away));
    s.occlusion *= mix(mix(.35, 1., high), .8, far); s.roughness = dot(blend, vec4(.88, .96, .92, .55)); s.specular = mix(.4, 1., blend.w); s.metallic = 0.; s.alpha = 1.;
}
