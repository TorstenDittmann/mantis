// Flashes of light. Instance: kind, age from 0 to 1, seed, strength. The crescent of a parry stays in the plane it is given.
void vertex(inout Vertex v, VertexInput i) {
    if (abs(i.instance.x - 2.) < .5) return;
    vec3 at = i.origin, front = normalize(i.eye - at);
    vec3 side = normalize(vec3(front.z, 0., -front.x) + vec3(1e-4, 0., 0.)), up = cross(front, side);
    float size = length(i.transform[0].xyz), turn = i.instance.x > 2.5 ? 0. : i.instance.z * 6.2832, c = cos(turn), s = sin(turn);
    vec2 q = vec2(c * i.local.x - s * i.local.y, s * i.local.x + c * i.local.y) * size;
    v.position = at + front * .22 + side * q.x + up * q.y;
    v.normal = front;
}
