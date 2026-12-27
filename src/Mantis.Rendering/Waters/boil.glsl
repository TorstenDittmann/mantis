// Foam that a waterfall drives over the pool. It lies on the drawn surface.
//   uv  distance to the foot in units of the reach, and the strength
//   normal  direction away from the foot in X and Z
float foam(vec2 p) {
    vec2 swirl = (texture(grain, p * .09).rg - .5) * .4;
    return .55 * texture(grain, p * .37 + swirl).b + .45 * texture(grain, vec2(-p.y, p.x) * .97 - swirl).b;
}

void surface(inout Surface s, SurfaceInput i) {
    float seconds = i.time + crest.w, r = i.uv.x, strength = i.uv.y;
    vec2 p = i.position.xz, away = i.normal.xz / max(i.normal.y, .1), turn = (texture(grain, p * .16).rg - .5) * 1.8;
    vec2 flow = (away + turn) * strength * (.6 / (.6 + r * r));
    float t = seconds * .45 + noise2(p * .4) * .6, one = fract(t), two = fract(t + .5), share = abs(one * 2. - 1.);
    vec2 a = p - flow * one * 1.6, b = p - flow * two * 1.6 + 5.7;
    float cover = clamp(strength * 1.1, 0., 1.) * (1.1 * exp(-r * r * .7) + .34 * exp(-r * .7)) * smoothstep(4., 2.2, r);
    float pattern = mix(foam(a), foam(b), share);
    float white = smoothstep(1. - cover, 1.28 - cover * .85, pattern + .1) * smoothstep(.02, .2, cover);
    vec2 bump = mix(texture(grain, a * .8).rg, texture(grain, b * .8).rg, share) - .5;
    s.baseColor = vec3(.62, .67, .69) * (.75 + .35 * pattern);
    s.normal = normalize(vec3(bump.x * .9, 1., bump.y * .9));
    s.roughness = .8;
    s.metallic = 0.;
    s.emissive = vec3(0.);
    s.alpha = clamp(white * (finish.y > 1.5 ? finish.y - 2. : finish.y), 0., 1.) * .95;
}
