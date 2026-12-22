// A flame is a sheet that turns around its own axis to face the eye and leans with the air. Instance scale is width and height.
void vertex(inout Vertex v, VertexInput i) {
    vec3 at = i.origin; float wide = length(i.transform[0].xyz), tall = length(i.transform[1].xyz);
    vec3 away = i.eye - at; float flat_ = max(length(away.xz), 1e-3);
    vec3 side = vec3(away.z, 0., -away.x) / flat_, front = vec3(away.x, 0., away.z) / flat_;
    // From above, tip the sheet back so that it does not vanish.
    float down = clamp(away.y / max(length(away), 1e-3), -.9, .9); vec3 up = normalize(vec3(0., 1., 0.) - front * down * .85);
    float h = i.local.y, sway = noise2(vec2(i.time * 1.9 + i.instance.x * 37., i.instance.x * 11.)) - .5;
    float gust = noise2(vec2(i.time * .7 + i.instance.x * 5., 3.)) - .5;
    vec3 lean = vec3(sway * .22 + gust * .14, 0., gust * .20) * tall * h * h + vec3(i.transform[2].x, 0., i.transform[2].z) * h * h;
    v.position = at + side * i.local.x * wide + up * h * tall + lean;
    v.normal = front;
}
