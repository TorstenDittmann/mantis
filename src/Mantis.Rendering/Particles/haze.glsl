// Heat haze of Mantis.Rendering.ParticleEmitter. Rising hot air bends the opaque world behind it. The bend and the
// coverage both fall to zero at the rim of a puff, so no edge shows. See docs/fire-and-smoke.md.
//
// i.data: spawn seconds, lifetime, seed and the largest bend as a fraction of the puff's size on screen.
// drift.w: noise cells across a puff. billow: xyz the slope of tileable noise, w its value.
void unlit(inout Unlit u, SurfaceInput i) {
    vec2 o = vec2(i.uv.x * 2. - 1., 1. - i.uv.y * 2.);
    float rim = clamp(1. - dot(o, o), 0., 1.), opacity = i.color.a;
    float mask = rim * rim * opacity;
    u.alpha = 0.;
    if (mask <= 0.) return;
    float age = i.time - i.data.x, seed = i.data.z;
    vec3 q = vec3(o * drift.w * .125, 0.) + vec3(seed * 7.31, seed * 3.77 - age * .35, seed * 5.13 + age * .22);
    vec2 wave = textureLod(billow, q, 0.).xy - .5 + .5 * (textureLod(billow, q * 2.3 + .37, 0.).xy - .5);
    float range = distance(i.position, cameraPosition());
    vec2 bend = wave * mask * i.data.w * i.instance.w / max(range, 1e-3);
    // Never pull something that stands in front of the haze into it.
    if (sceneDistance(i.screen + bend) < range) bend = vec2(0.);
    u.color = sceneColor(i.screen + bend);
    u.alpha = smoothstep(0., .3, mask);
}
