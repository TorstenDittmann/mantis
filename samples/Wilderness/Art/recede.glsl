// The far country sinks away below the ground that is really there. It returns under the last trees, so their tops stand
// out of it where the resident forest ends.
void vertex(inout Vertex v, VertexInput i) {
    float away = distance(v.position.xz, i.eye.xz);
    v.position.y -= 90. * (1. - smoothstep(recede.x, recede.y, away));
}
