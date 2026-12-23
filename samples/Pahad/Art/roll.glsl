// The mist rises and sinks a little as it drifts, and falls away where land has opened.
void vertex(inout Vertex v, VertexInput i) {
    v.position.y += sheet.y * .8 * (noise2(v.position.xz * .05 + i.time * .04 + sheet.x) - .5);
}
