// Bends trees and rice with the scene's wind. Trunk and crown share the amounts, so they stay together.
void vertex(inout Vertex v, VertexInput i) {
    float scale = length(i.transform[1].xyz), h = max(i.local.y, 0.) / stem.x;
    windBend(v, i, scale * bend * vec4(h * h, length(i.local.xz) * h / stem.x, h, h), stem.y / sqrt(scale));
}
