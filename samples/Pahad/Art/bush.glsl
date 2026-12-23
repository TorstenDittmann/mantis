// Bushes and ferns give way to whatever the village builds, and nod in the wind.
void vertex(inout Vertex v, VertexInput i) {
    float open = 1. - smoothstep(.12, .5, textureLod(lay, i.origin.xz / 144. + .5, 0.).a);
    float h = max(i.local.y, 0.);
    windBend(v, i, vec4(.22 * h * h, 0., .025 * h, 0.), 2.6);
    v.position = i.origin + (v.position - i.origin) * open;
}
