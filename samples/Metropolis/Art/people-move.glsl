// Poses one of thousands. "bones" holds the joint matrices of every frame of every clip, one frame per row. A joint
// takes six texels: for x, y and z the high and then the low bytes of four numbers from -2 to 2. The bodies stand side by
// side in it, 64 joints wide. color.x packs three joints, color.yz their weights and color.w the body. The whole part of uv.x is the piece of clothing.
// instance.x packs two rows, y blends between them, z is a seed and w says what the person carries.
vec4 boneColumn(int bone, int axis, int row) {
    vec4 high = texelFetch(bones, ivec2(bone * 6 + axis * 2, row), 0), low = texelFetch(bones, ivec2(bone * 6 + axis * 2 + 1, row), 0);
    return (high * 65280. + low * 255.) / 65535. * 4. - 2.;
}

vec3 dye(int part, float seed) {
    float a = hash21(vec2(seed, float(part))), b = hash21(vec2(float(part) + 7., seed)), c = hash21(vec2(seed + 3.1, float(part) * 2.3));
    if (part == 1 || part == 2) {
        // Cloth: mostly muted, now and then a bright coat.
        float strong = part == 1 ? smoothstep(.45, 1., c) * .75 : c * .3;
        vec3 hue = clamp(abs(fract(vec3(b, b + .333, b + .667)) * 6. - 3.) - 1., 0., 1.);
        return mix(vec3(1.), mix(vec3(.55), vec3(1.35), hue), strong) * (.55 + 1.7 * a * a);
    }
    if (part == 3) return mix(vec3(.6), mix(vec3(1.25, .95, .7), vec3(1.7, 1.65, 1.6), step(.8, b)), a * a);
    if (part == 4) return vec3(.55 + .7 * a);
    if (part == 6) return mix(vec3(.5), vec3(1.3, .9, .75), a) * (.6 + .8 * b);
    return mix(vec3(.74, .66, .6), vec3(1.06, 1.04, 1.02), a);
}

void vertex(inout Vertex v, VertexInput i) {
    int part = int(floor(i.uv.x)), carried = int(i.instance.w + .5);
    v.color = vec4(dye(part, i.instance.z), 1.);
    if (part == 5 && carried % 2 == 0 || part == 6 && carried < 2) {
        v.position = i.origin;
        return;
    }
    int joints = int(i.color.x + .5), rows = int(i.instance.x + .5);
    ivec3 bone = ivec3(joints % 64, (joints / 64) % 64, joints / 4096) + 64 * int(i.color.w + .5);
    vec3 weight = vec3(i.color.yz, max(0., 1. - i.color.y - i.color.z));
    int first = rows % 1024, second = rows / 1024;
    vec4 x = vec4(0.), y = vec4(0.), z = vec4(0.);
    for (int pass = 0; pass < 2; pass++) {
        float share = pass == 0 ? 1. - i.instance.y : i.instance.y;
        int row = pass == 0 ? first : second;
        if (share <= 0.) continue;
        for (int k = 0; k < 3; k++) {
            float w = share * (k == 0 ? weight.x : k == 1 ? weight.y : weight.z);
            if (w <= 0.) continue;
            int b = k == 0 ? bone.x : k == 1 ? bone.y : bone.z;
            x += w * boneColumn(b, 0, row);
            y += w * boneColumn(b, 1, row);
            z += w * boneColumn(b, 2, row);
        }
    }
    vec4 p = vec4(i.local, 1.), n = vec4(i.localNormal, 0.);
    v.position = (i.transform * vec4(dot(x, p), dot(y, p), dot(z, p), 1.)).xyz;
    v.normal = mat3(i.transform) * vec3(dot(x, n), dot(y, n), dot(z, n));
}
