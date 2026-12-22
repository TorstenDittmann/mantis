// Bats. Instance: seed, kind (0 circles its roost, 1 bursts out of it), start in seconds, scale. The origin is the roost.
vec3 batPath(vec3 roost, vec4 bat, float time) {
    float a = bat.x * 6.2832, k = fract(bat.x * 17.31), m = fract(bat.x * 91.7);
    if (bat.y < .5) {
        float speed = .32 + .30 * k, t = time * speed + a * 3.; float reach = 7. + 15. * m;
        vec3 p = vec3(cos(t) * reach, sin(t * 1.7 + a) * 2.6 + 6. * k - 2., sin(t) * reach * (.6 + .4 * k));
        return roost + p + vec3(sin(time * 2.1 + a * 5.), sin(time * 2.9 + a * 9.), cos(time * 2.4 + a * 7.)) * .55;
    }
    float t = max(time - bat.z - m * .45, 0.), out_ = t * (3.2 + 3. * k) + t * t * 1.1; float turn = a + t * (1.6 * k - .8) * 1.6;
    return roost + vec3(cos(turn) * out_, (.4 + 1.4 * m) * t + t * t * .8 + sin(t * 7. + a * 5.) * .22, sin(turn) * out_)
        + vec3(cos(a * 3.), sin(a * 7.) * 1.4, sin(a * 3.)) * .35;
}

void vertex(inout Vertex v, VertexInput i) {
    vec4 bat = i.instance; vec3 at = batPath(i.origin, bat, i.time), next = batPath(i.origin, bat, i.time + .04), last = batPath(i.origin, bat, i.time - .04);
    vec3 go = next - last; float moving = length(go); go = moving > 1e-4 ? go / moving : vec3(0., 0., 1.);
    vec3 bend = next + last - 2. * at, side = normalize(cross(vec3(0., 1., 0.), go) + vec3(1e-4, 0., 0.));
    float bank = clamp(dot(bend, side) * 260., -1.1, 1.1); vec3 up = cross(go, side); vec3 tip = normalize(up + side * bank); side = normalize(cross(tip, go)); up = cross(go, side);
    float beat = i.time * (17. + 9. * fract(bat.x * 7.7)) + bat.x * 60., reach = abs(i.local.x), where_ = i.local.x < 0. ? -1. : 1.;
    float inner = sin(beat) * .85 + .12, outer = sin(beat - 1.1) * 1.05 - .1, elbow = .46;
    vec2 wing = vec2(cos(inner), sin(inner)) * min(reach, elbow) + vec2(cos(inner + outer * .6), sin(inner + outer * .6)) * max(reach - elbow, 0.);
    float alive = bat.y < .5 ? 1. : smoothstep(0., .16, i.time - bat.z - fract(bat.x * 91.7) * .45) * smoothstep(4.6, 3.2, i.time - bat.z);
    float size = bat.w * alive;
    v.position = at + (side * wing.x * where_ + up * (wing.y + i.local.y) + go * i.local.z) * size;
    v.normal = normalize(up * cos(inner) - side * where_ * sin(inner));
}
