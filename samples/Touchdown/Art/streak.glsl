// A streak from tail to head, always about as wide as the camera can see.
void vertex(inout Vertex v, VertexInput i) {
    vec3 tail = i.transform[1].xyz, eye = i.eye - i.origin; float away = length(eye);
    vec3 side = cross(tail, eye); side = side / max(length(side), 1e-5);
    float wide = max(length(i.transform[0].xyz), away * .0011);
    v.position = i.origin + tail * (.5 - i.local.y) + side * i.local.x * wide;
}
