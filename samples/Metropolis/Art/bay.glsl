// Calm water in the bay. "skyline" is the far shore seen from the bridge: direction across, height up, light in color and
// how much of the sky it hides in alpha. Ripples draw the lights out into long streaks.
void surface(inout Surface s, SurfaceInput i) {
    vec2 p = i.position.xz;
    float dist = distance(i.position, cameraPosition()), t = i.time;
    vec2 slope = vec2(0.);
    float size = 1.;
    for (int k = 0; k < 5; k++) {
        float scale = .035 * pow(2.6, float(k)), keep = 1. - smoothstep(.15, .6, scale * dist * .004);
        vec2 way = vec2(cos(float(k) * 2.1 + .4), sin(float(k) * 2.1 + .4)), at = p * scale + way * t * (.16 + .13 * float(k));
        float e = .12, c = noise2(at);
        slope += keep * size * vec2(noise2(at + vec2(e, 0.)) - c, noise2(at + vec2(0., e)) - c) / e;
        size *= .8;
    }
    float gust = noise2(p * .011 + t * .02);
    slope *= .018 + .055 * gust;
    vec3 n = normalize(vec3(-slope.x, 1., -slope.y));
    s.normal = n;
    s.baseColor = vec3(.012, .022, .026);
    s.roughness = .07 + .1 * smoothstep(100., 900., dist) + .05 * gust;
    s.metallic = 0.;
    vec3 r = reflect(-i.view, n);
    float grazing = 1. - max(0., dot(n, i.view)), fresnel = .02 + .98 * grazing * grazing * grazing * grazing * grazing;
    // Average the reflection over the tilt that ripples too small to draw would give it.
    vec3 light = vec3(0.);
    for (int k = 0; k < 7; k++) {
        float up = abs(r.y) + (float(k) - 2.) * .022 * (1. + 2. * gust);
        light += textureLod(skyline, vec2(atan(r.x, -r.z) / 6.2831853 + .5, clamp(1. - up / .6, .01, .99)), 0.).rgb;
    }
    s.emissive = light / 7. * fresnel * 1.6 * dusk.y * dusk.w;
}
