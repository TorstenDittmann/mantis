// Grass gives way to paths, houses, fields and water, and bends with the gusts that run over the hill.
void vertex(inout Vertex v, VertexInput i) {
    float open = 1. - smoothstep(.12, .5, textureLod(lay, i.origin.xz / 144. + .5, 0.).a);
    float left = smoothstep(0., .25, 1. - distance(i.origin, i.eye) / i.instance.w);
    float h = max(i.local.y, 0.) / .5;
    windBend(v, i, vec4(.55 * h * h, 0., .02 * h, 0.), 3.1);
    v.position = i.origin + (v.position - i.origin) * open * left;
}
