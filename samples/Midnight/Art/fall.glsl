// Each drop completes an integer number of falls in twelve seconds.
void vertex(inout Vertex v, VertexInput i) {
    float y = fract(i.instance.x - i.time * i.instance.y / 12.) * 9.;
    v.position += vec3(-.14 * y, y, 0.);
}
