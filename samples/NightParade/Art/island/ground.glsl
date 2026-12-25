//+ lib.glsl
// The floor of the forest. The weights hold the shares of litter, moss, path and shingle. Each picture carries its height in alpha, so stones stand out of what lies between them.
vec2 turned(vec2 p) { return vec2(p.x * .8 - p.y * .6, p.x * .6 + p.y * .8); }
// A second, turned and larger copy takes over with distance and hides that a picture repeats. A macro, because a function cannot take a texture on every backend.
#define TILE(map, p, size) mix(texture(map, (p) / size), texture(map, turned(p) / (size * 3.7)), .22 + .5 * far)
void surface(inout Surface s, SurfaceInput i) {
    vec3 p = i.position; float away = distance(p, cameraPosition()), far = smoothstep(6., 45., away); vec4 share = texture(weights, i.instance.zw + p.xz * i.instance.xy);
    vec4 a = TILE(litter, p.xz, 1.25), b = TILE(mossy, p.xz, 1.1), d = TILE(shingle, p.xz, 1.8); float wide = cloud(p.xz * .23), fine = cloud(p.xz * 3.1);
    // The weight of the path is a ramp up to the middle of the way, so the shader knows where the wheels went. The edge frays where needles and moss lie high.
    float way = share.z / max(1. - share.w, .02), grain = mix(.5 * (noise2(p.xz * 34.) + noise2(p.xz * 91.)), .5, far), damp = smoothstep(.35, .70, cloud(p.xz * .31 + 5.));
    float trod = smoothstep(.10, .46, way + .34 * (cloud(p.xz * .8) - .5) + .16 * (fine - .5) - .22 * (a.a - .4)), rest = (1. - trod) * (1. - share.w) / max(share.x + share.y, .001); share.xy *= rest; share.z = trod * (1. - share.w);
    float side = (way - .80 + .012 * (cloud(p.xz * .5) - .5)) / .050, rut = exp(-side * side) * smoothstep(.15, .45, cloud(p.xz * .17 + 9.) + .2), ridge = smoothstep(.87, .96, way);
    float pebble = smoothstep(.62, .78, d.a) * smoothstep(.50, .72, cloud(p.xz * 1.9 + 3.)) * (1. - rut), wet = damp * (.35 + .65 * rut);
    // Water stands only in the bottom of a rut, and grit breaks it into short pieces. Everything around it is damp and dull.
    float film = exp(-3. * side * side) * smoothstep(.40, .56, cloud(p.xz * 1.7 + 17.)) * smoothstep(.32, .52, cloud(p.xz * 6.3 + 29.));
    // Moss creeps out of its beds in small tongues, and climbs where the litter lies low.
    float creep = smoothstep(.42, .60, cloud(p.xz * 1.15 + 3.7) + .20 * (fine - .5) - .30 * (a.a - .4)) * smoothstep(.26, .50, cloud(p.xz * .19 + 2.1)); creep *= .85 * share.x; share.x -= creep; share.y += creep;
    vec4 e = vec4(mix(vec3(.138, .086, .048), vec3(.240, .166, .102), .45 * wide + .55 * grain) * (.82 + .36 * fine), .38 + .22 * grain - .20 * rut); e.rgb = mix(e.rgb, d.rgb * vec3(1., .92, .80), .8 * pebble); e.a += .25 * pebble; e.rgb *= (1. - .52 * wet) * mix(.40, 1., i.color.a);
    // What the wind has blown on it, most of all between the wheels and at the edges.
    e = mix(e, vec4(a.rgb * .85, a.a), smoothstep(.52, .80, a.a + .5 * (wide - .5) + .22 * ridge - .3 * rut + .2 * (1. - trod)) * .75);
    vec4 rise = (vec4(a.a, b.a * .9 + .1, e.a, d.a) * .6 + share) * step(.004, share); float top = max(max(rise.x, rise.y), max(rise.z, rise.w)); vec4 blend = max(rise - top + mix(.16, .5, far), 0.); blend /= blend.x + blend.y + blend.z + blend.w;
    a.rgb = mix(vec3(dot(a.rgb, vec3(.35, .5, .15))) * vec3(1.35, .98, .66), a.rgb, .55); a.rgb *= mix(vec3(.95, .90, .86), vec3(1.75, 1.55, 1.35), wide); // What fell this year is rust, what fell before it is black earth, and the wind sorts both.
    float fresh = smoothstep(.42, .66, cloud(p.xz * .62 + 11.)), humus = smoothstep(.56, .74, cloud(p.xz * .47 + 23.)); a.rgb *= mix(vec3(1.), vec3(1.28, 1.05, .84), fresh) * (1. - .22 * humus * (1. - fresh));
    b.rgb *= mix(vec3(.62, .72, .55), vec3(1.10, 1.05, .72), fine);
    s.baseColor = a.rgb * blend.x + b.rgb * blend.y + e.rgb * blend.z + d.rgb * blend.w;
    float high = dot(blend, vec4(a.a, b.a, .55 + e.a, d.a));
    // The slope of the heights bends the light. A few steps beside the place are smoother than the difference between two pixels.
    if (far < .99) {
        const float q = .0045; vec2 x = vec2(q, 0.), z = vec2(0., q);
        vec3 at = vec3(texture(litter, p.xz / 1.25).a, texture(mossy, p.xz / 1.1).a, texture(shingle, p.xz / 1.8).a), ax = vec3(texture(litter, (p.xz + x) / 1.25).a, texture(mossy, (p.xz + x) / 1.1).a, texture(shingle, (p.xz + x) / 1.8).a), az = vec3(texture(litter, (p.xz + z) / 1.25).a, texture(mossy, (p.xz + z) / 1.1).a, texture(shingle, (p.xz + z) / 1.8).a);
        vec3 deep = vec3(.013 * (blend.x + .3 * blend.z), .028 * blend.y, .045 * blend.w) / q; vec2 dent = vec2(0.);
        if (way > .6) {
            vec2 st = i.instance.zw + p.xz * i.instance.xy; const float r = .30; vec4 sx = texture(weights, st + vec2(r, 0.) * i.instance.xy), sz = texture(weights, st + vec2(0., r) * i.instance.xy);
            dent = .055 * 2. * side / .050 * rut * vec2(sx.z - way, sz.z - way) / r;
        }
        s.normal = normalize(i.normal - (1. - far) * vec3(dot(ax - at, deep) + dent.x * blend.z, 0., dot(az - at, deep) + dent.y * blend.z));
    }
    // Steep ground is bare rock, with moss in its hollows.
    float steep = smoothstep(.80, .66, i.normal.y + .20 * (wide - .5) + .10 * (fine - .5));
    if (steep > 0.) {
        vec3 w = abs(i.normal); w.y *= .4; w /= w.x + w.y + w.z; vec4 r = texture(rock, p.zy / 3.4) * w.x + texture(rock, p.xz / 3.4) * w.y + texture(rock, p.xy / 3.4) * w.z; r.rgb *= vec3(.80, .72, .60) * mix(.55, 1.2, cloud(vec2(p.x + p.z, p.y * .35) * .35));
        steep = clamp(steep + (r.a - high) * steep * (1. - steep) * 3., 0., 1.); s.baseColor = mix(s.baseColor, mix(r.rgb, b.rgb * .8, smoothstep(.45, .7, fine * .6 + (1. - r.a) * .5)), steep); high = mix(high, r.a, steep);
    }
    // From afar the ground is one colour, the same that the far land has, and another season colours it from close by.
    vec3 one = i.color.rgb; float light = dot(s.baseColor, vec3(.3, .55, .15));
    s.baseColor = mix(s.baseColor, one * clamp(light / .06, .45, 1.4), i.color.a * .8 * (1. - blend.w) * (1. - blend.z)); if (away > 90.) s.baseColor = mix(s.baseColor, distant(one, p, normalize(i.normal), SIDES(rock, p, i.normal, 19.), SIDES(rock, p, i.normal, 83.)), smoothstep(90., 185., away));
    s.occlusion *= mix(mix(.35, 1., high), .8, far); s.roughness = dot(blend, vec4(.88, .96, mix(.93, .40, smoothstep(.1, .6, wet) * film), .55)); s.specular = mix(.4, 1., blend.w); s.metallic = 0.; s.alpha = 1.;
    // Water runs off a slope. It stands only where the ground is almost level.
    s.puddles *= smoothstep(.975, .997, normalize(i.normal).y);
    // Seen from a distance the grass stands in front of the water between it. Only a trodden way shows it still.
    s.puddles *= 1. - .9 * smoothstep(10., 38., away) * (1. - .7 * trod);
    // Far away the wet bends of the ground are too small to see, and a whole slope would mirror the sky like a pane.
    s.wet *= 1. - .7 * max(1. - smoothstep(.94, .99, normalize(i.normal).y), smoothstep(18., 70., away));
}
