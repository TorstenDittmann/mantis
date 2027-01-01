// The light of the tower of Amagaura, painted: as it lies on the water, and as it goes through the damp air over the bay.   uv: -1 to 1 across it, and 0 to 1 along the beam
// instance: x how strong, y the light of all, z the seconds, w 0 for the water and 1 for the air
void unlit(inout Unlit u, SurfaceInput i) {
    float t = i.instance.z; vec2 p = i.uv; vec3 deep = vec3(.62, .24, .07), warm = vec3(1.0, .56, .20), pale = vec3(1.0, .86, .52);
    if (i.instance.w < .5) {
        // Waves push whole strokes of it to one side, more so toward its edge.
        float row = floor(p.y * 15. + .6 * sin(p.x * 4. + t * .3)), push = sin(row * 2.4 + t * 1.1) * .5 + sin(row * 5.1 - t * .7) * .5; p.x += push * (.04 + .10 * p.y * p.y);
        float far = length(p) + .03 * sin(9. * atan(p.y, p.x) + t * .4), thin = max(fwidth(far), .02), gaps = smoothstep(-.55, -.35, sin(row * 3.7 + t * .5 + p.x * 3.));
        float edge = smoothstep(.98 + thin, .98 - thin, far) * gaps, body = smoothstep(.74 + thin, .74 - thin, far), heart = smoothstep(.40 + thin, .40 - thin, far);
        u.color = (deep * .34 * edge + warm * .42 * body * mix(.75, 1., gaps) + pale * .50 * heart) * i.instance.y; u.alpha = i.instance.x; return;
    }
    // It is narrow at the lamp and wide at the water, thick in the middle, and drops that drift through it make it uneven.
    float wide = mix(.10, 1., p.y), across = abs(p.x) / wide, soft = 1. - smoothstep(.25, 1., across), core = 1. - smoothstep(.0, .42, across);
    float drift = .82 + .18 * sin(p.y * 23. - t * .5 + sin(p.x * 9. + t * .3) * 1.4), out_ = smoothstep(.02, .10, p.y) * (1. - smoothstep(.72, 1., p.y));
    u.color = mix(deep, pale, core * .65) * (soft * .7 + core * .5) * drift * out_ * mix(1., .35, p.y) * i.instance.y; u.alpha = i.instance.x;
}
