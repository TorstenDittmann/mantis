// Plants bend with the wind of the scene and yield to what walks through them. Each shrinks before the distance at which it disappears.
//   bend  how far the top moves with trunk, branches, leaves and feet
//   stem  height of the plant and how fast it sways
void vertex(inout Vertex v, VertexInput i) {
    float scale = length(i.transform[1].xyz), h = max(i.local.y, 0.) / stem.x;
    windBend(v, i, scale * bend * vec4(h * h, length(i.local.xz) * h, h, h), stem.y / sqrt(scale));
    // Where a gust passes, leaves turn their pale side up. The wave runs on over the far trees, whose cards do the same.
    if (bend.x > 0.) v.color.rgb *= 1. + .48 * h * (2. * windGust(v.position, i.time) - 1.);
    float left = 1. - distance(i.origin, i.eye) / i.instance.w;
    v.position = i.origin + (v.position - i.origin) * smoothstep(0., .15, left);
}
