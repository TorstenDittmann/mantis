// Cloth that moves slowly in the water. The vertex color's w says how freely it hangs. instance: x how much water it stands in, y a number of its own, z how full it is, w how far it leans away from the beat.
void vertex(inout Vertex v, VertexInput i) {
    float size = length(i.transform[1].xyz), t = i.time, own = i.instance.y * 19., loose = i.color.w * i.instance.x; vec3 side = i.transform[0].xyz / size, ahead = i.transform[2].xyz / size; vec3 n = normalize(v.normal);
    float a = i.local.y * 9. - t * 1.5 + own, b = i.local.x * 8. + i.local.z * 6. + t * 1.1 + own * 1.7;
    v.position += size * loose * (n * (.013 * sin(a) + .011 * sin(b)) + side * .020 * sin(t * .8 + own + i.local.y * 2.5) + ahead * .015 * sin(t * .6 + own * 2.3 + i.local.y * 2.));
    v.position += ahead * (size * i.instance.w * i.local.y * i.local.y); v.normal = normalize(n - vec3(0., 1., 0.) * (loose * .11 * cos(a)) - side * (loose * .085 * cos(b)));
}
