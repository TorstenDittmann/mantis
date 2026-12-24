// Bends a plant around its root with the wind of the scene.
void vertex(inout Vertex v, VertexInput i) {
    float scale = length(i.transform[1].xyz), h = max(i.local.y, 0.) / stem.x;
    windBend(v, i, scale * bend * vec4(h * h, length(i.local.xz) * h, h, h), stem.y / sqrt(scale));
}
