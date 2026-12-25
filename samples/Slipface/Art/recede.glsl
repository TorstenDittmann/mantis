// The far country sinks away below the ground that is really there.
void vertex(inout Vertex v, VertexInput i) {
    float away = distance(v.position.xz, heart.xz);
    v.position.y -= 40. * (1. - smoothstep(recede.x, recede.y, away));
}
