// Cards that face the camera.
void vertex(inout Vertex v, VertexInput i) {
    float size = length(i.transform[0].xyz);
    vec3 n = normalize(i.eye - i.origin + vec3(0., 1e-4, 0.)), x = normalize(cross(vec3(0., 1., 0.), n)), y = cross(n, x);
    v.position = i.origin + (x * i.local.x + y * i.local.y) * size * 2.;
    v.normal = n;
}
