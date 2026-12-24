// Window glass in front of a real room: a thin dirty sheet that mirrors the street only at a flat angle.
// Instance: light, power that it survives, hue, and 2 for a shop. Homes have blinds or curtains in some windows.
void surface(inout Surface s, SurfaceInput i) {
    vec3 n = normalize(i.normal); if (dot(n, i.view) < 0.) n = -n;
    vec3 across = normalize(cross(vec3(0., 1., 0.), n) + 1e-5);
    vec2 at = i.color.xy + i.data.xy;
    vec4 dirt = texture(grunge, at * .37 + i.data.w), run = texture(grunge, vec2(at.x * .9, at.y * .08));
    float film = smoothstep(.45, .95, dirt.r) * .5 + smoothstep(.5, .9, run.g) * .4;
    float flat_ = 1. - abs(dot(n, i.view)), fresnel = .04 + .96 * flat_ * flat_ * flat_ * flat_ * flat_;
    float seed = fract(i.data.w * 7.31), lit = i.instance.x * soaked.w * step(fract(seed * 13.7), i.instance.y);
    vec3 warm = mix(vec3(1., .74, .46), vec3(.86, .94, 1.), i.instance.z);
    s.baseColor = mix(s.baseColor, vec3(.10, .09, .07), film * .6);
    s.roughness = .07 + film * .35; s.metallic = 0.;
    s.alpha = clamp(.07 + fresnel * .8 + film * .22, 0., .9);
    s.emissive = vec3(0.);
    if (i.instance.a < 1.5) {
        float drawn = fract(seed * 5.3), fold = sin(at.x * 34. + 2. * sin(at.x * 9.));
        float side = abs(fract(at.x * .55 + seed) - .5) * 2., curtain = drawn < .4 ? smoothstep(.62, .66, side) : 0.;
        float blind = drawn > .7 ? step(1. - (drawn - .7) * 2.4, fract(at.y * .42)) : 0., cloth = max(curtain, blind);
        vec3 stuffs = mix(vec3(.42, .39, .33), vec3(.30, .33, .36), fract(seed * 3.7)) * (.80 + .20 * (curtain > 0. ? fold : sin(at.y * 120.)));
        s.baseColor = mix(s.baseColor, stuffs, cloth); s.roughness = mix(s.roughness, .85, cloth); s.alpha = mix(s.alpha, .97, cloth);
        s.emissive = warm * lit * mix(.02, .16, cloth) * mix(vec3(1.), stuffs * 2., cloth);
    }
    s.normal = normalize(n + across * (noise2(at * 1.7 + i.data.w * 9.) - .5) * .035 + vec3(0., 1., 0.) * (noise2(at * 1.3 + 4.) - .5) * .03);
}
