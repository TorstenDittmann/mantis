// A print is flat and the ground is not. Moving it along the line of sight keeps its place on the screen and puts it in front.
void vertex(inout Vertex v, VertexInput i) {
    v.position += (i.eye - v.position) * .012;
}
