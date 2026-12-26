// One mesh of loose flakes in a unit cube, wrapped around the eye so that each flake keeps its place in the world. mote.x is 1 for dust, mote.z how much brighter a flake is, mote.y how many metres around the eye stay free, for whoever sits behind glass.
// Vertex color: size, phase, share, pace. Instance scale is the size of the cube, instance.x the size of its flakes.
void vertex(inout Vertex v, VertexInput i) {
    vec3 size = vec3(length(i.transform[0].xyz), length(i.transform[1].xyz), length(i.transform[2].xyz)); float pace = (6. + floor(i.color.w * 5.)) / 8., phase = i.color.y * 6.2832, idle = i.time * mix(1., .22, mote.x);
    vec3 gone = vec3(carry.x, -carry.y * pace, carry.z) + vec3(sin(idle * 1.3 + phase), .4 * sin(idle * .9 + phase * 5.), cos(idle * 1.1 + phase * 3.)) * .16;
    vec3 middle = i.eye + gaze.xyz * size * .42, rel = fract(i.local + (gone - middle) / size) - .5, at = middle + rel * size;
    vec3 to = i.eye - at; float far = max(length(to), 1e-3); vec3 view = to / far, go = vec3(gust.x, -carry.w * pace, gust.z); vec3 along = go - view * dot(go, view); float speed = length(along); along = speed > 1e-3 ? along / speed : vec3(0., 1., 0.);
    float real = mix(.0024, .0070, i.color.x * i.color.x) * i.instance.x, wide = max(real, far * .00062), streak = speed * .0046;
    float seen = pow(real / wide, 1.35) * wide / (wide + streak * mix(.22, .11, gust.w)) * smoothstep(.30 + mote.y, mix(2.4, .9, mote.x) + mote.y, far) * (1. - smoothstep(.36, .5, max(abs(rel.x), max(abs(rel.y), abs(rel.z)))));
    // Straight into the wind only a third of them is left, or it would look like a flight through stars.
    float axis = abs(dot(view, normalize(vec3(gust.x, 0., gust.z) + vec3(1e-4)))), some = gust.w * mix(1., .30, smoothstep(.62, .94, axis) * smoothstep(8., 20., length(gust.xz)));
    // By the light of a torch dust shows only in its beam. mote.w is how much that holds.
    seen *= mix(1., mix(.04, 1., smoothstep(.84, .97, -dot(view, gaze.xyz))), mote.w);
    float keep = step(i.color.z, some); seen *= clamp((some - i.color.z) * 14., 0., 1.); v.position = at + (cross(view, along) * i.uv.x * wide + along * i.uv.y * (wide + streak)) * keep; v.normal = view; v.color = vec4(seen * keep, mote.x, mote.z, 1.);
}
