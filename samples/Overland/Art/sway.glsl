// Bends plants with the scene's wind and away from what walks through them, and shrinks each one before the distance
// at which it disappears, so none pops.
void vertex(inout Vertex v, VertexInput i) {
    float scale = length(i.transform[1].xyz), h = max(i.local.y, 0.) / stem.x;
    // The stem bends more towards its top, and branches more towards their ends.
    vec4 amount = scale * bend * vec4(h * h, length(i.local.xz) * h, h, h);
    windBend(v, i, amount, stem.y / sqrt(scale));
    float left = 1. - distance(i.origin, i.eye) / i.instance.w;
    v.position = i.origin + (v.position - i.origin) * smoothstep(0., .2, left);
}
