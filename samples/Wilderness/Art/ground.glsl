// The floor of the valley. The weights hold the shares of fir needles, moss, rock and trail. Every picture carries the
// height of its detail in alpha, so moss gives way to the tips of the stones first.

// A second, turned and larger copy takes over with distance and hides that a picture repeats.
// A macro, because a function cannot take a texture on every backend.
vec2 turned(vec2 p) { return vec2(p.x * .8 - p.y * .6, p.x * .6 + p.y * .8); }
#define TILE(map, p, size) mix(texture(map, (p) / size), texture(map, turned(p) / (size * 4.7)), .25 + .5 * far)

void surface(inout Surface s, SurfaceInput i) {
    vec3 p = i.position;
    float away = distance(p, cameraPosition()), far = smoothstep(8., 60., away);
    vec4 share = texture(weights, i.instance.zw + p.xz * i.instance.xy);

    vec4 a = TILE(needles, p.xz, 2.3);
    vec4 b = TILE(moss, p.xz, 2.9);
    vec4 d = TILE(gravel, p.xz, 2.1);
    // Project rock from the sides too, because a picture from above stretches on a steep slope.
    vec3 side = i.normal * i.normal;
    side *= side;
    side *= side;
    side /= side.x + side.y + side.z;
    vec4 c = texture(rock, p.zy / 2.6) * side.x + texture(rock, p.xz / 2.6) * side.y + texture(rock, p.xy / 2.6) * side.z;

    float patches = noise2(p.xz * .19) * .55 + noise2(p.xz * .043) * .45;
    // Moss creeps over the needles in patches.
    float creep = smoothstep(.4, .62, noise2(p.xz * .55) * .5 + noise2(p.xz * .17 + 9.) * .5) * .8;
    share.y += share.x * creep;
    share.x *= 1. - creep;

    // Within a transition the ground whose detail stands higher wins.
    vec4 rise = vec4(a.a, b.a, c.a, d.a) * .7 + share;
    rise *= step(.004, share);
    float top = max(max(rise.x, rise.y), max(rise.z, rise.w));
    vec4 blend = max(rise - top + mix(.22, .6, far), 0.);
    blend /= blend.x + blend.y + blend.z + blend.w;

    a.rgb *= mix(vec3(.8, .74, .66), vec3(1.15, 1.02, .86), patches);
    b.rgb *= mix(vec3(.62, .78, .42), vec3(.95, 1., .6), patches);
    c.rgb *= mix(vec3(.42, .43, .42), vec3(.72, .7, .66), patches);
    d.rgb *= vec3(.8, .74, .66);
    s.baseColor = a.rgb * blend.x + b.rgb * blend.y + c.rgb * blend.z + d.rgb * blend.w;

    // The slope of the detail height stands in for a normal map. Two more samples of each picture give smoother light than
    // the difference between two pixels.
    float height = dot(blend, vec4(a.a, b.a, c.a, d.a));
    const float e = .011;
    vec4 besideX = vec4(texture(needles, (p.xz + vec2(e, 0.)) / 2.3).a, texture(moss, (p.xz + vec2(e, 0.)) / 2.9).a, 0., texture(gravel, (p.xz + vec2(e, 0.)) / 2.1).a);
    vec4 besideZ = vec4(texture(needles, (p.xz + vec2(0., e)) / 2.3).a, texture(moss, (p.xz + vec2(0., e)) / 2.9).a, 0., texture(gravel, (p.xz + vec2(0., e)) / 2.1).a);
    vec4 at = vec4(texture(needles, p.xz / 2.3).a, texture(moss, p.xz / 2.9).a, 0., texture(gravel, p.xz / 2.1).a);
    vec2 grade = vec2(dot(blend, besideX - at), dot(blend, besideZ - at)) * (1. - far) * 1.7;
    s.normal = normalize(i.normal - vec3(grade.x, 0., grade.y));

    s.occlusion *= mix(1., .45 + .55 * height, 1. - .7 * far);
    s.roughness = dot(blend, vec4(.93, .97, .82, .9));
    s.metallic = 0.;
}
