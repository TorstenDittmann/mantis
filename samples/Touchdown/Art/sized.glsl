// Unit meshes grow to their size in metres here. The colour carries the place on the piece and its side to the surface.
void vertex(inout Vertex v, VertexInput i) {
    vec3 size = vec3(length(i.transform[0].xyz), length(i.transform[1].xyz), length(i.transform[2].xyz));
    v.color = vec4(i.local * size, i.color.w);
}
