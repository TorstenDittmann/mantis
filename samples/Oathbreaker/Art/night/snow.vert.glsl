// Falling snow: one mesh of loose flakes in a unit cube, wrapped around the eye so that each flake keeps its place in the world.
// With gust.y at 1 the flakes are dust: they hang under the roofs instead of falling outside.
// Vertex color: size, phase, share, speed. Instance scale is the size of the cube, instance.x the size of its flakes.
void vertex(inout Vertex v, VertexInput i) {
    vec3 size = vec3(length(i.transform[0].xyz), length(i.transform[1].xyz), length(i.transform[2].xyz));
    float pace = (6. + floor(i.color.w * 5.)) / 8., phase = i.color.y * 6.2832, idle = i.time * mix(1., .22, gust.y);
    vec3 gone = vec3(carry.x, -carry.y * pace, carry.z) + vec3(sin(idle * 1.3 + phase), gust.y * sin(idle * .9 + phase * 5.), cos(idle * 1.1 + phase * 3.)) * .16;
    vec3 middle = i.eye + gaze.xyz * size * .42, rel = fract(i.local + (gone - middle) / size) - .5, at = middle + rel * size;
    vec2 q = textureLod(roofs, (at.xz - plot.xy) / plot.zw, 0.).rg; float roof = (floor(q.x * 255. + .5) * 256. + floor(q.y * 255. + .5)) / 65535. * 140. - 40.;
    vec3 to = i.eye - at; float far = max(length(to), 1e-3); vec3 view = to / far, go = vec3(gust.x, -carry.w * pace, gust.z);
    vec3 along = go - view * dot(go, view); float speed = length(along); along = speed > 1e-3 ? along / speed : vec3(0., 1., 0.);
    float real = mix(.0028, .0075, i.color.x * i.color.x) * i.instance.x, wide = max(real, far * .00062), streak = speed * .0052;
    float seen = pow(real / wide, 1.35) * wide / (wide + streak * .55) * smoothstep(.22, .8, far) * (1. - smoothstep(.36, .5, max(abs(rel.x), max(abs(rel.y), abs(rel.z)))));
    float keep = step(i.color.z, gust.w) * abs(gust.y - step(roof, at.y));
    v.position = at + (cross(view, along) * i.uv.x * wide + along * i.uv.y * (wide + streak)) * keep;
    v.normal = view; v.color = vec4(seen * keep, gust.y, 0., 1.);
}
