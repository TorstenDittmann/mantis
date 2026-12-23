// Stones of the terrace walls make room where a path climbs over the bank.
void vertex(inout Vertex v, VertexInput i) {
    float path = textureLod(lay, i.origin.xz / 144. + .5, 0.).g;
    v.position = i.origin + (v.position - i.origin) * (1. - smoothstep(.3, .55, path));
}
