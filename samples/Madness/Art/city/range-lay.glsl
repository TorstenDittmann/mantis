// A square of the land melts into the next coarser one before that takes its place. The coarser height and normal are in the colour.
void vertex(inout Vertex v, VertexInput i) {
    float cell = i.instance.x, far = cdspan.x * cell / 10., away = distance(v.position, i.eye), t = clamp((away / far - .72) / .25, 0., 1.) * i.instance.y;
    v.position.y += (i.color.r - i.local.y) * t;
    vec3 coarse = vec3(i.color.g, 0., i.color.b); coarse.y = sqrt(max(.01, 1. - dot(coarse.xz, coarse.xz)));
    v.normal = normalize(mix(v.normal, coarse, t));
    v.color = vec4(i.color.a, 0., 0., 1.);
}
