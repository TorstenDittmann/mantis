// Wind for project vertex functions. Preparation puts this file before a vertex function that names windAt,
// windBend or windFlag, so other functions keep their programs. GpuHost fills the block from Scene.Wind and Scene.PlantContacts.
// This frame's 43 vectors come first, then the previous frame's, which the motion pass asks for by its time.
layout(set=1, binding=2, std140) uniform MantisWind {
    vec4 mantisWind[86];
};
int mantisWindFrame(float time) {
    return time != mantisWind[1].z && time == mantisWind[44].z ? 43 : 0;
}
// Integer lattice noise, equal to WindField on the CPU.
float mantisWindHash(ivec2 cell, uint seed) {
    uint h = seed * 0x9E3779B1u ^ uint(cell.x) * 0x85EBCA77u ^ uint(cell.y) * 0xC2B2AE3Du;
    h ^= h >> 16;
    h *= 0x7FEB352Du;
    h ^= h >> 15;
    h *= 0x846CA68Bu;
    h ^= h >> 16;
    return float(h >> 8) / 16777216.;
}
float mantisWindNoise(vec2 p, int mask, uint seed) {
    vec2 q = floor(p), f = p - q;
    ivec2 a = ivec2(q) & mask, b = (ivec2(q) + 1) & mask;
    f = f * f * (3. - 2. * f);
    return mix(mix(mantisWindHash(a, seed), mantisWindHash(ivec2(b.x, a.y), seed), f.x),
               mix(mantisWindHash(ivec2(a.x, b.y), seed), mantisWindHash(b, seed), f.x), f.y);
}
float mantisWindGust(vec3 position, int frame) {
    vec2 q = (position.xz - mantisWind[frame + 1].xy) / mantisWind[frame].w;
    uint seed = uint(mantisWind[frame + 1].w);
    float n = .65 * mantisWindNoise(q, 63, seed) + .35 * mantisWindNoise(2. * q + vec2(17.25, 5.75), 127, seed);
    return smoothstep(.2, .8, n);
}
// Wind velocity at a world position in units per second, gusts included.
vec3 windAt(vec3 position, float time) {
    int frame = mantisWindFrame(time);
    vec2 mean = mantisWind[frame].xy;
    if (mean == vec2(0.)) return vec3(0.);
    float speed = 1. + mantisWind[frame].z * (mantisWindGust(position, frame) - .5);
    return vec3(mean.x * speed, 0., mean.y * speed);
}
// The gust at a world position, from 0 in a lull to 1 at its peak, equal to WindField.Gust. Calm air gives .5, so that what
// a gust does to a color leaves a scene without wind as it is.
float windGust(vec3 position, float time) {
    int frame = mantisWindFrame(time);
    return mantisWind[frame].xy == vec2(0.) ? .5 : .5 + mantisWind[frame].z * (mantisWindGust(position, frame) - .5);
}
// WindField.Load: 1 at 10 units per second.
float mantisWindLoad(float speed) {
    float x = speed * speed / 100.;
    return 1.3 * x / (1. + .3 * x);
}
// Bend a plant that stands at root. amount holds how far this vertex moves, in world units, in a wind of 10 units per
// second: with the trunk, with its branch, as a fluttering leaf, and under a full contact. rate is the trunk's sway in
// radians per second. The result depends on the position alone, so vertices that share a place stay together.
void windBend(inout Vertex v, vec3 root, vec4 amount, float rate, float time) {
    int frame = mantisWindFrame(time);
    vec3 stem = v.position - root, at = v.position;
    float reach = length(stem);
    vec2 mean = mantisWind[frame].xy;
    vec3 along = mean == vec2(0.) ? vec3(0.) : normalize(vec3(mean.x, 0., mean.y));
    vec3 across = vec3(-along.z, 0., along.x);
    float phase = 6.2831853 * fract(root.x * .379 + root.z * .617);
    vec3 bend = vec3(0.);
    if (amount.x != 0.) {
        float load = mantisWindLoad(length(windAt(root, time)));
        bend = load * amount.x * (along * (.8 + .2 * sin(time * rate + phase)) + across * .15 * sin(time * rate * .73 + 2. * phase));
    }
    int contacts = amount.w == 0. ? 0 : int(mantisWind[frame + 2].x);
    vec2 push = vec2(0.);
    for (int i = 0; i < contacts; i++) {
        vec4 contact = mantisWind[frame + 3 + i];
        vec2 away = at.xz - contact.xz;
        float distance = length(away);
        if (distance >= contact.w) continue;
        float strength = mantisWind[frame + 35 + i / 4][i % 4];
        float near = 1. - smoothstep(.3, 1., distance / contact.w);
        near *= 1. - smoothstep(1., 2., abs(root.y - contact.y) / contact.w);
        push += away / max(distance, .001) * near * strength;
    }
    // Where contacts overlap they press no harder than a blast.
    float pressed = length(push);
    if (pressed > 1.5) push *= 1.5 / pressed;
    bend.xz += amount.w * push;
    if (bend != vec3(0.) && reach > .0001) {
        // Turn the stem instead of stretching it, and the normal with it.
        vec3 from = stem / reach, to = normalize(stem + bend), axis = cross(from, to);
        v.position = root + to * reach;
        float turn = 1. + dot(from, to);
        if (turn > .001) v.normal += cross(axis, v.normal) + cross(axis, cross(axis, v.normal)) / turn;
    }
    if (amount.y != 0. || amount.z != 0.) {
        float load = mantisWindLoad(length(windAt(at, time)));
        float wave = time * rate * 2.6 + phase + dot(stem, vec3(.9, .6, 1.1));
        v.position += load * amount.y * (along * (.45 + .35 * sin(wave)) + vec3(0., .4 * sin(wave * 1.31), 0.)
            + across * .3 * sin(wave * .83));
        float flutter = time * rate * 7. + dot(stem, vec3(13., 9., 11.));
        v.position += min(load, 1.) * amount.z * vec3(sin(flutter), sin(flutter * 1.17 + 2.), cos(flutter * .91));
    }
}
void windBend(inout Vertex v, VertexInput i, vec4 amount, float rate) {
    windBend(v, i.origin, amount, rate, i.time);
}
// A flag without simulation, equal to WindField.Flag. The mesh is a sheet with its pole at local X = 0 and its top at
// Y = 0, as ClothMesh.Sheet lays it out, and the instance places the top of the pole. The instance's turn and scale do
// not matter. rate is in waves per second.
void windFlag(inout Vertex v, VertexInput i, float rate) {
    int frame = mantisWindFrame(i.time);
    vec2 wind = mantisWind[frame].xy;
    float mean = length(wind), fly = i.local.x;
    vec3 along = mean > 0. ? vec3(wind.x, 0., wind.y) / mean : vec3(1., 0., 0.);
    vec3 side = vec3(-along.z, 0., along.x);
    float speed = mean * (1. + mantisWind[frame].z * (mantisWindGust(i.origin, frame) - .5));
    float lift = max(speed * speed / (12. + speed * speed), .08);
    vec3 stream = normalize(vec3(along.x * lift, lift - 1., along.z * lift));
    float phase = 2. * fract(.45 * fly - rate * i.time + .15 * i.local.y + .37 * i.origin.x + .61 * i.origin.z) - 1.;
    float wave = 4. * phase * (1. - abs(phase)), slope = 8. * (1. - 2. * abs(phase));
    float wide = .4 * lift * (1.4 - lift), swing = wide * fly / (1. + fly);
    vec3 outward = stream + side * (wide / ((1. + fly) * (1. + fly)) * wave + swing * slope * .45);
    vec3 normal = normalize(cross(outward, vec3(0., 1., 0.) + side * swing * slope * .15));
    v.position = i.origin + vec3(0., i.local.y, 0.) + stream * fly + side * swing * wave + normal * i.local.z;
    v.normal = i.localNormal.z < 0. ? -normal : normal;
}
