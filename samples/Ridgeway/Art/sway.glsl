// Bends plants in the wind and shrinks each one before the distance at which it disappears, so none pops.
void vertex(inout Vertex v, VertexInput i) {
    float gust = sin(i.time * 1.3 + i.origin.x * .21 + i.origin.z * .17) * .6 + sin(i.time * 3.1 + i.origin.x * 1.7 + i.origin.z) * .4;
    float height = v.position.y - i.origin.y;
    v.position.xz += wind.xy * gust * min(height * height * wind.z, 1.);
    float left = 1. - distance(i.origin, i.eye) / i.instance.w;
    v.position = i.origin + (v.position - i.origin) * smoothstep(0., .2, left);
}
