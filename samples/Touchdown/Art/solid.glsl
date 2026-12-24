// Everything that is built: a scan on the front, another on the back and the broken edges, and the weather on top.
// skina and skinb: tint and metres per picture. traits: roughness, metal, relief, layout. wear: grime, bare edges, soak.
void surface(inout Surface s, SurfaceInput i) {
    vec3 q = i.color.xyz;
    int side = int(i.color.w + .5);
    bool turned = traits.w == 1.;
    // Metres on this side of the piece. Fronts continue over the whole wall, so shards show no seams.
    vec2 m = side == 6 ? vec2(atan(q.z, q.x) * length(q.xz), q.y) : side < 2 ? q.zy : side < 4 ? q.xz : q.xy;
    if (side > 3 && side < 6) m += i.data.xy; else m += i.data.w * vec2(7.3, 3.1);
    bool front = side == 4 || side == 6 || skina == skinb;
    vec2 uv = (turned ? m.yx : m) / (front ? skina.w : skinb.w);
    uv.y = -uv.y;
    vec2 dx = dFdx(uv), dy = dFdy(uv);
    vec4 c = front ? textureGrad(fronts, uv, dx, dy) : textureGrad(backs, uv, dx, dy);
    vec3 nr = front ? textureGrad(frontn, uv, dx, dy).rgb : textureGrad(backn, uv, dx, dy).rgb;
    vec3 tint = front ? skina.rgb * i.instance.rgb : skinb.rgb * .72;
    vec4 broad = texture(grunge, m * .11 + i.data.w * 3.), near = texture(grunge, m * .62 + i.data.w);
    vec4 streak = texture(grunge, vec2(m.x * .13, m.y * .045) + .3);

    vec3 base = c.rgb;
    float rough = nr.b * traits.x, metal = traits.y;
    if (traits.w >= 2. && front) {
        // Painted: the scan keeps its shading and gives up its colour. Paint is gone in patches and along edges.
        float grey = dot(c.rgb, vec3(.3, .59, .11));
        float worn = smoothstep(.62, .80, near.r * .55 + broad.r * .5 + .16 * streak.g) * wear.y;
        vec3 paint = traits.w > 2.5 ? vec3(pow(grey, .35) * 1.25) : vec3(.35 + grey);
        vec3 bare = traits.w > 2.5 ? vec3(.20, .095, .045) * (.5 + near.b) : c.rgb;
        base = mix(paint * tint, bare, worn);
        rough = mix(rough * .75, .85, worn);
    } else base *= tint;
    // Each board and shard has its own tone, and long walls fade unevenly.
    base *= (.90 + .2 * fract(i.data.w * 37.7)) * mix(.74, 1.2, broad.r);
    // Bare edges.
    float edge = smoothstep(.78, 1., i.uv.x + .25 * near.r - .12) * wear.y;
    base = mix(base, base * 1.35 + .03, edge * .5);

    // Grime: streaks that run down the wall, splashes near the ground and dirt in the low places of the relief.
    float height = i.data.z + (side > 3 && side < 6 ? q.y : 0.);
    float low = exp(-max(height, 0.) * 1.6) * step(.001, i.data.z + 1.);
    float grime = wear.x * clamp(.55 * smoothstep(.55, .95, streak.g) * (.3 + broad.r) + .8 * low * (.4 + near.r) + .35 * smoothstep(.5, .9, broad.b) + .25 * smoothstep(.6, .2, c.g), 0., 1.);
    base = mix(base, base * vec3(.42, .37, .30) + vec3(.012, .010, .007), grime * .8);
    rough = mix(rough, .92, grime * .5);

    // Slopes of the relief from screen derivatives: no tangents to store, and it works on every side.
    vec3 n = normalize(i.normal);
    vec3 p1 = dFdx(i.position), p2 = dFdy(i.position);
    vec3 a = cross(p2, n), b = cross(n, p1);
    vec3 T = a * dx.x + b * dy.x, B = a * dx.y + b * dy.y;
    float scale = inversesqrt(max(max(dot(T, T), dot(B, B)), 1e-12));
    vec2 slope = (nr.rg * 2. - 1.) * traits.z;
    n = normalize(n + (T * slope.x - B * slope.y) * scale * .9);

    // Rain soaks in and darkens. Level faces hold a film.
    float soak = soaked.x * wear.z, level = clamp(n.y, 0., 1.);
    base *= mix(1., .52, soak * (1. - metal));
    rough = mix(rough, mix(.32, .09, level * smoothstep(.35, .7, near.a)), soaked.x * (.35 + .65 * level) * (.4 + .6 * wear.z));
    s.baseColor = base;
    s.roughness = clamp(rough, .06, 1.);
    s.metallic = metal * (1. - grime * .7);
    s.normal = n;
    s.occlusion *= mix(.55, 1., smoothstep(0., .5, nr.b + c.g)) * mix(1., .75, low);
    s.alpha = 1.;
}
