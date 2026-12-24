// The ground of the ridge. The weights hold the shares of scree, broken stones, bedrock and snow. Every picture carries the
// height of its detail in alpha, so snow fills the gaps between the stones first.
vec2 turned(vec2 p) { return vec2(p.x * .8 - p.y * .6, p.x * .6 + p.y * .8); }
#define TILE(map, p, size) mix(texture(map, (p) / size), texture(map, turned(p) / (size * 1.9)), .12 + .3 * far)

void surface(inout Surface s, SurfaceInput i) {
    vec3 p = i.position;
    float away = distance(p, cameraPosition()), far = smoothstep(8., 50., away);
    vec4 share = texture(weights, i.instance.zw + p.xz * i.instance.xy);
    vec4 a = TILE(scree, p.xz, 2.1), b = TILE(stones, p.xz, 1.7), d = TILE(drift, p.xz, 2.6);
    vec3 side = i.normal * i.normal;
    side *= side;
    side /= side.x + side.y + side.z;
    vec4 c = texture(grain, p.zy / 2.4) * side.x + texture(grain, p.xz / 2.4) * side.y + texture(grain, p.xy / 2.4) * side.z;

    float broad = noise2(p.xz * .23) * .55 + noise2(p.xz * .71 + 4.) * .45, fine = noise2(p.xz * 3.1) * .6 + noise2(p.xz * 9.7) * .4;
    // Snow drifts into hollows with a ragged edge.
    float cover = smoothstep(.30, .62, share.w + (broad - .5) * .5 + (fine - .5) * .22);
    vec4 rise = vec4(a.a, b.a, c.a, 0.) * .75 + vec4(share.xyz, 0.);
    rise.w = cover * 2.2 - .1;
    rise *= vec4(step(vec3(.004), share.xyz), step(.01, cover));
    float top = max(max(rise.x, rise.y), max(rise.z, rise.w));
    vec4 blend = max(rise - top + mix(.12, .5, far), 0.);
    blend /= blend.x + blend.y + blend.z + blend.w;

    a.rgb *= mix(vec3(1.15, 1.2, 1.28), vec3(1.9, 1.78, 1.6), broad);
    b.rgb *= mix(vec3(1., 1.05, 1.12), vec3(1.6, 1.52, 1.4), broad);
    c.rgb *= mix(vec3(.72, .74, .78), vec3(1.05, 1., .94), broad);
    d.rgb = mix(d.rgb, vec3(.76, .8, .87), .5) * mix(.94, 1.02, fine);

    // The wind has carved the snow into low steps that point away from it. They run along X, where it comes from.
    vec2 q = vec2(p.x * .55 + noise2(p.xz * .7) * 1.3, p.z * 2.3 + noise2(p.xz * .5 + 9.) * 2.);
    float still = smoothstep(.55, .95, blend.w);
    const float w = .03;
#define CARVED(o) (abs(noise2(q + (o) * vec2(.55, 2.3)) - .5) * .11 + noise2((q + (o) * vec2(.55, 2.3)) * vec2(2.7, 2.3)) * .022)
    float carved = CARVED(vec2(0.));
    vec2 steps = vec2(CARVED(vec2(w, 0.)) - carved, CARVED(vec2(0., w)) - carved) / w * still * (1. - .6 * far);

    s.baseColor = a.rgb * blend.x + b.rgb * blend.y + c.rgb * blend.z + d.rgb * blend.w * mix(.90, 1.04, smoothstep(.01, .07, carved));
    // Loose snow streams over the ground in long, low threads.
    vec2 f = vec2(p.x * .55 - blown.x * .55, p.z * 2.6 - blown.z * .9 + noise2(p.xz * .4) * 3.);
    float threads = smoothstep(.56, .86, noise2(f) * .6 + noise2(f * vec2(2.1, 2.7) + 7.) * .4) * smoothstep(.40, .62, noise2(p.xz * .16 - blown.xz * .13));
    threads *= mix(.6, 1., smoothstep(.12, .6, share.w + (broad - .5) * .6)) * blown.w * smoothstep(1.2, 4., away);
    s.baseColor = mix(s.baseColor, vec3(.80, .84, .91), threads * .8);
    // Damp earth around the snow.
    s.baseColor *= mix(1., .62, smoothstep(.05, .5, cover) * (1. - blend.w));

    const float e = .005;
    vec4 at = vec4(texture(scree, p.xz / 2.1).a, texture(stones, p.xz / 1.7).a, texture(grain, p.xz / 2.4).a * .5, texture(drift, p.xz / 2.6).a * .42);
    vec2 x = p.xz + vec2(e, 0.), z = p.xz + vec2(0., e);
    vec4 besideX = vec4(texture(scree, x / 2.1).a, texture(stones, x / 1.7).a, texture(grain, x / 2.4).a * .5, texture(drift, x / 2.6).a * .42);
    vec4 besideZ = vec4(texture(scree, z / 2.1).a, texture(stones, z / 1.7).a, texture(grain, z / 2.4).a * .5, texture(drift, z / 2.6).a * .42);
    vec2 grade = clamp(vec2(dot(blend, besideX - at), dot(blend, besideZ - at)) / e * .075, -1.6, 1.6) * (1. - far);
    // Grains of snow.
    float near = 1. - smoothstep(1., 5., away);
    vec2 g = p.xz * 310.;
    float speck = noise2(g);
    grade += (vec2(noise2(g + vec2(1.1, 0.)), noise2(g + vec2(0., 1.1))) - speck) * .28 * near * blend.w;
    s.normal = normalize(i.normal - vec3(grade.x + steps.x, 0., grade.y + steps.y) * (1. - .7 * threads));
    float height = dot(blend, vec4(a.a, b.a, c.a, .85));
    s.occlusion *= mix(1., .35 + .65 * height, 1. - .7 * far);
    // Wind crust glitters.
    s.roughness = dot(blend, vec4(.93, .86, .84, .66)) - blend.w * .30 * step(.94, noise2(p.xz * 420.)) * (1. - smoothstep(2., 14., away));
    s.metallic = 0.;
}
