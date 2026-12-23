// A tree that stands still and loses its leaves. It casts the far shadows, which the sun's maps can keep.
void vertex(inout Vertex v, VertexInput i) {
    if (i.uv.x >= 0.) seasonLeaf(v, i, i.uv.x, cycle.rgb);
}
