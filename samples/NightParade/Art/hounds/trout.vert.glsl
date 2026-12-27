// A wave runs down the body, small at the head and wide at the tail. instance: x phase, y how strongly it beats, z how it bends into a turn, w a number of its own.
void vertex(inout Vertex v, VertexInput i) {
    float s = clamp((i.local.z + .105) / .25, 0., 1.), size = length(i.transform[0].xyz); vec3 side = i.transform[0].xyz / size, along = i.transform[2].xyz / size;
    float wide = (.003 + .030 * s * s) * i.instance.y, a = i.instance.x - s * 5.2, back = s - .3;
    float off = wide * sin(a) + i.instance.z * .07 * back * back, slope = (.060 * s * i.instance.y * sin(a) - wide * 5.2 * cos(a) + i.instance.z * .14 * back) / .25;
    // The fins at the breast paddle slowly.
    float fin = step(.4, i.color.x) * step(i.color.x, .6) * i.color.y * smoothstep(.012, .02, abs(i.local.x)); v.position.y += size * fin * .006 * sin(i.instance.x * .5 + sign(i.local.x));
    v.position += side * (off * size); float n = dot(v.normal, side); v.normal = normalize(v.normal - along * (slope * n));
}
