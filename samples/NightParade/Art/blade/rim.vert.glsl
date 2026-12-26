// The body once more, moved straight away from the eye until all of it lies behind itself, and then out along its normals across the view. instance.x: how wide the ink is, in metres.
void vertex(inout Vertex v, VertexInput i) {
    vec3 away = normalize(v.position - i.eye), n = normalize(v.normal), side = n - away * dot(n, away); float s = length(side);
    v.position += away * .45 + (s > .05 ? side / s : vec3(0.)) * i.instance.x;
}
