// The ground of the ridge. The weights hold the shares of scree, broken stones, bedrock and snow. Every picture carries the
// height of its detail in alpha, so snow fills the gaps between the stones first.
vec2 turned(vec2 p) { return vec2(p.x * .8 - p.y * .6, p.x * .6 + p.y * .8); }
#define TILE(map, p, size) mix(texture(map, (p) / size), texture(map, turned(p) / (size * 1.9)), .12 + .3 * far)

void surface(inout Surface s, SurfaceInput i) {
    vec3 p = i.position;
    float away = distance(p, cameraPosition()), far = smoothstep(6., 45., away);
    vec4 share = texture(weights, i.instance.zw + p.xz * i.instance.xy);
    vec4 a = TILE(scree, p.xz, 2.1), b = TILE(stones, p.xz, 1.7), d = TILE(drift, p.xz, 3.1);
    vec3 side = i.normal * i.normal;
    side *= side;
    side /= side.x + side.y + side.z;
    vec4 c = texture(bedrock, p.zy / 2.4) * side.x + texture(bedrock, p.xz / 2.4) * side.y + texture(bedrock, p.xy / 2.4) * side.z;

    float broad = noise2(p.xz * .23) * .55 + noise2(p.xz * .71 + 4.) * .45, fine = noise2(p.xz * 3.1) * .6 + noise2(p.xz * 9.7) * .4;
    // Snow drifts into hollows with a ragged edge.
    float cover = smoothstep(.30, .62, share.w + (broad - .5) * .5 + (fine - .5) * .22);
    vec4 rise = vec4(a.a, b.a, c.a, 0.) * .75 + vec4(share.xyz, 0.);
    rise.w = cover * 2.2 - .1;
    rise *= vec4(step(vec3(.004), share.xyz), step(.01, cover));
    float top = max(max(rise.x, rise.y), max(rise.z, rise.w));
    vec4 blend = max(rise - top + mix(.16, .5, far), 0.);
    blend /= blend.x + blend.y + blend.z + blend.w;

    a.rgb *= mix(vec3(.72, .76, .82), vec3(1.2, 1.1, .95), broad);
    b.rgb *= mix(vec3(.7, .74, .8), vec3(1.12, 1.05, .95), broad);
    c.rgb *= mix(vec3(.62, .64, .68), vec3(1., .96, .9), broad);
    d.rgb = mix(d.rgb, vec3(.76, .8, .87), .55) * mix(.93, 1.03, fine);
    s.baseColor = a.rgb * blend.x + b.rgb * blend.y + c.rgb * blend.z + d.rgb * blend.w;
    // Damp earth around the snow.
    s.baseColor *= mix(1., .62, smoothstep(.05, .5, cover) * (1. - blend.w));

    const float e = .009;
    vec4 at = vec4(texture(scree, p.xz / 2.1).a, texture(stones, p.xz / 1.7).a, 0., texture(drift, p.xz / 3.1).a * .35);
    vec2 x = p.xz + vec2(e, 0.), z = p.xz + vec2(0., e);
    vec4 besideX = vec4(texture(scree, x / 2.1).a, texture(stones, x / 1.7).a, 0., texture(drift, x / 3.1).a * .35);
    vec4 besideZ = vec4(texture(scree, z / 2.1).a, texture(stones, z / 1.7).a, 0., texture(drift, z / 3.1).a * .35);
    vec2 grade = vec2(dot(blend, besideX - at), dot(blend, besideZ - at)) * (1. - far) * 3.;
    s.normal = normalize(i.normal - vec3(grade.x, 0., grade.y));
    float height = dot(blend, vec4(a.a, b.a, c.a, .8));
    s.occlusion *= mix(1., .4 + .6 * height, 1. - .7 * far);
    // Wind crust glitters.
    s.roughness = dot(blend, vec4(.93, .86, .84, .62)) - blend.w * .22 * step(.93, noise2(p.xz * 420.));
    s.metallic = 0.;
}
