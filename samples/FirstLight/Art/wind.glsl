// Grass, rushes and sorrel bend from the root with the gusts, as the original Metal vertex shader
// did. The displacement grows with the blade's own height, so it shears the instance along its up
// axis. Normals keep their rest direction. sway.x picks the motion: 1 for the meadow grasses,
// 2 for sorrel, 0 for none.
void vertex(inout Vertex v, VertexInput i) {
    vec3 o = i.origin;
    float t = i.time;
    vec3 d = vec3(0.);
    if (sway.x == 1.) {
        float g = t * 1.45 + o.x * .8 + o.z * .35;
        d = vec3(.114 * sin(g) + .048 * cos(t * 3.1 + o.z * 3.), .042 * sin(g * 2.), .052 * cos(g))
            * length(i.transform[1].xyz);
    } else if (sway.x == 2.) {
        d = vec3(.0155 * sin(t * 1.98 + o.z), 0., 0.);
    }
    v.position += i.local.y * d;
}
