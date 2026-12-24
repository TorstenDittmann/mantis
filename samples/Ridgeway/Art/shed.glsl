// A tree that stands still and loses its leaves. It casts the far shadows, which the sun's maps can keep.
void vertex(inout Vertex v, VertexInput i) {
    float order = i.color.r * 1.25 - .25;
    if (order >= 0.) seasonLeaf(v, i, order, cycle.rgb);
}
