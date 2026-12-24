// Rain in a box that travels with the camera. Each drop falls and drifts with the wind of the storm.
void vertex(inout Vertex v, VertexInput i) {
    vec3 box = vec3(15., 9., 15.);
    vec2 q = i.eye.xz - vortex.xy; float r = length(q) + .1, speed = storm.z * 2. * r * storm.x / (r * r + storm.x * storm.x) * .62;
    vec3 fall = vec3(0., -8.5, 0.); fall.xz = (vec2(q.y, -q.x) * .86 - q * .4) / r * speed;
    vec3 p = i.instance.xyz * box * 2. + fall * (i.time + i.instance.w * 3.);
    p = mod(p - i.eye + box, box * 2.) - box + i.eye;
    vec3 tail = fall * .016, eye = i.eye - p; vec3 side = cross(tail, eye); side /= max(length(side), 1e-5);
    float away = length(eye);
    v.position = p - tail * (i.local.y + .5) + side * i.local.x * max(.0035, away * .0009);
}
