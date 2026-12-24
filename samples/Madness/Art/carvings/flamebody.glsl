// The leaves of a flame lick upward, and the wind lays them down.
void vertex(inout Vertex v, VertexInput i) {
    float up = max(i.local.y, 0.), t = i.time * 1.0 + i.instance.z * 9., k = i.color.r * 40.; vec3 p = i.local; float size = length(mat3(i.transform)[1]);
    p.y *= .55 + .45 * i.instance.x + .22 * sin(t * 7.3 + k) * up; p.x += up * up * (.10 * sin(t * 5.1 + k) + i.instance.y * 1.1); p.z += up * up * .10 * sin(t * 6.3 + k * 1.7); p.y -= up * abs(i.instance.y) * .35;
    v.position = i.origin + p * size;
}
