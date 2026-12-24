// Unit meshes grow to their size in metres here. The colour carries the place on the piece and its side to the surface.
// A negative alpha bends the piece along its height, as wind bends a sheet of metal.
void vertex(inout Vertex v, VertexInput i) {
    vec3 size = vec3(length(i.transform[0].xyz), length(i.transform[1].xyz), length(i.transform[2].xyz));
    v.color = vec4(i.local * size, i.color.w);
    float curl = clamp(-i.instance.a, 0., 1.);
    if (curl > .001) {
        vec3 y = i.transform[1].xyz / size.y, z = i.transform[2].xyz / size.z;
        float m = i.local.y * size.y, k = curl * 2.6 / size.y * (1. + .5 * sin(i.local.x * 5.)), a = m * k;
        float up = abs(k) > 1e-4 ? sin(a) / k : m, out1 = abs(k) > 1e-4 ? (1. - cos(a)) / k : 0.;
        v.position += y * (up - m) + z * out1;
        v.normal = normalize(v.normal * cos(a) - y * sin(a) * sign(dot(v.normal, z)));
    }
}
