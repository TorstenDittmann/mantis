// Plants lean with the wind of the vortex: the trunk a little, twigs a lot, and every leaf shivers.
void vertex(inout Vertex v, VertexInput i) {
    vec2 q = i.origin.xz - vortex.xy; float r = length(q) + .1;
    float speed = storm.z * 2. * r * storm.x / (r * r + storm.x * storm.x);
    vec2 wind = (vec2(q.y, -q.x) / r * .86 - q / r * .5) * speed;
    float scale = length(i.transform[1].xyz), h = i.local.y * scale, tall = max(sway.x, .1);
    float k = clamp(h / tall, 0., 1.5), t = i.time;
    float gust = .78 + .22 * sin(t * 1.7 + dot(i.origin.xz, vec2(.05, .07))) + .14 * sin(t * 4.3 + i.origin.x * .3);
    float lean = min(speed * speed * gust * sway.y, sway.z);
    vec2 dir = wind / max(length(wind), .1);
    float out1 = length(i.local.xz) * scale;
    float a = lean * k;
    v.position.xz += dir * sin(a) * h * .8;
    v.position.y -= (1. - cos(a)) * h * .85;
    // Twigs stream away downwind, more on the outside of the crown.
    float phase = dot(i.local, vec3(1.7, 2.3, 1.9)) * 2.;
    float flutter = sin(t * 11. + phase) * .5 + sin(t * 17.3 + phase * 2.1) * .35 + sin(t * 5.1 + phase * .4) * .6;
    v.position.xz += dir * out1 * lean * .55 * (1. + .12 * flutter);
    v.position += vec3(dir.y, .7, -dir.x) * flutter * sway.w * min(speed / 45., 1.4) * k;
}
