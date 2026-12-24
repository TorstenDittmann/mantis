void vertex(inout Vertex v, VertexInput i) {
    vec3 to = normalize(i.eye - i.origin), right = normalize(cross(vec3(0., 1., 0.), to)), up = cross(to, right);
    v.position = i.origin + right * i.local.x * length(i.transform[0].xyz) + up * i.local.y * length(i.transform[1].xyz);
    v.normal = to;
}
