// The sign over the teacher's hut: strokes of smoke, and lights in it.   uv: -1 to 1
// instance: x how much of it there is, y how bright the sky is, z 2 for a light and behind the point a number of its own, w how far up it is, and 1 more by night
void unlit(inout Unlit u, SurfaceInput i) {
    float dice = fract(i.instance.z), up = fract(i.instance.w), dark = step(1., i.instance.w), a = atan(i.uv.y, i.uv.x), far = length(i.uv);
    if (i.instance.z >= 2.) {
        // A paper light: a small drop with a glow of two steps around it.
        float edge = .40 + .05 * sin(2. * a + dice * 40.), soft = max(fwidth(far), .03), core = smoothstep(edge + soft, edge - soft, far);
        u.color = mix(vec3(1., .30, .05) * 20., vec3(1., .50, .13) * 52., core) * i.instance.y; u.alpha = i.instance.x * max(core, .34 * smoothstep(1., .55, far)); return;
    }
    // A stroke of the brush with a rough edge. The side toward the light is paler, and by night the lowest are lit by the hearth.
    float off = far * (1. + .13 * sin(3. * a + dice * 70.) + .09 * sin(5. * a + dice * 130.) + .05 * sin(11. * a + dice * 210.)), soft = max(fwidth(off), .05), side = smoothstep(-.35, .35, i.uv.x + .5 * i.uv.y + .5 * (dice - .5));
    vec3 day = mix(vec3(.50, .54, .92), vec3(1.30, 1.24, 1.26), side), late = mix(vec3(1.6, 2.0, 3.1), vec3(3.6, 4.2, 5.6), side) + vec3(9., 3.6, 1.) * exp(-up * 7.);
    u.color = mix(day, late, dark) * i.instance.y; u.alpha = i.instance.x * .74 * smoothstep(.80 + soft, .80 - soft, off);
}
