// The corners already lie in the world. Only the normal needs care, because the sheet has no thickness.
void vertex(inout Vertex v, VertexInput i) { v.normal = vec3(0., 1., 0.); }
