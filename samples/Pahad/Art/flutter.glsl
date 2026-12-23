// Cloth on a string. uv.y says how freely a corner moves.
void vertex(inout Vertex v, VertexInput i) {
    if (floor(i.uv.x) != 5.) return;
    float free = clamp(i.uv.y, 0., 1.);
    vec3 wind = windAt(v.position, i.time) + vec3(.001, 0., 0.);
    float speed = length(wind);
    float wave = sin(i.time * 6.5 + dot(v.position, vec3(2.9, 1.7, 2.3))) * .5 + .5;
    float lift = clamp(speed * .11, 0., 1.) * free * (.55 + .45 * wave);
    v.position += wind / speed * lift * .24 + vec3(0., lift * .11, 0.);
}
