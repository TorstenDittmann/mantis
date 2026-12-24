// Lifts the layers of a falling sheet off each other and lets them billow with the water that falls.
void vertex(inout Vertex v, VertexInput i) {
    float torn = clamp(i.color.y / (.8 + 6. * i.color.x), 0., 2.5) * .4, layer = i.instance.x;
    vec2 q = vec2(i.uv.x + layer * 3.71, i.uv.y + layer * 1.375);
    vec2 lump = textureLod(grain, vec2(q.x * .19, q.y * .625), 2.).rg - .5;
    v.position += v.normal * (lump.x * (.1 + .4 * torn) + layer * (.06 + .16 * torn)) * min(torn * 5., 1.);
}
