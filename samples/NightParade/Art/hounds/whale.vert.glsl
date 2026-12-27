// The tail goes up and down, and a slow wave runs to it from the shoulders. instance: x phase, y how strongly, z how the back arches, w flesh.
void vertex(inout Vertex v, VertexInput i) {
    float s = clamp((i.local.z + 7.1) / 14.4, 0., 1.), size = length(i.transform[1].xyz); vec3 up = i.transform[1].xyz / size, along = i.transform[2].xyz / size;
    // Flesh grows out of the backbone, from the tail to the lips.
    if (i.color.x < .12 && i.instance.w < .995) {
        float late = clamp((7. - i.local.z) / 14., 0., 1.), grown = smoothstep(late * .7, late * .7 + .3, i.instance.w); vec3 core = vec3(0., mix(.45, .25, s), i.local.z);
        vec3 in_ = (i.local - core) * (1. - grown); v.position -= mat3(i.transform) * in_;
    }
    float a = i.instance.x - s * 3.4, back = i.local.z + 2., wide = (.05 + 1.25 * s * s * s) * i.instance.y;
    float off = wide * sin(a) - i.instance.z * .045 * back * back, slope = (3.75 * s * s * i.instance.y * sin(a) - wide * 3.4 * cos(a)) / 14.4 - i.instance.z * .09 * back;
    // The paddles rise and sink a little.
    float arm = smoothstep(1.5, 2.7, abs(i.local.x)) * step(i.local.z, 1.); off += arm * .16 * sin(i.instance.x * .5 + 1.);
    v.position += up * (off * size); v.position -= along * (slope * i.local.y * size * .8); float n = dot(v.normal, up); v.normal = normalize(v.normal - along * (slope * n));
}
