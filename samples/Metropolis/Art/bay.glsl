// Calm water in the bay. "skyline" is the far shore seen from the bridge: direction across, height up. Waves draw the lights
// out into long streaks.
void surface(inout Surface s, SurfaceInput i) {
    vec2 p = i.position.xz;
    float dist = distance(i.position, cameraPosition()), t = i.time;
    // Many small waves from the south west, each a little turned. Those smaller than a pixel become roughness.
    float gust = noise2(p * .009 + t * .015) * .6 + noise2(p * .031 - t * .02) * .4, lost = 0.;
    vec2 slope = vec2(0.), bent = p + 5. * vec2(noise2(p * .043), noise2(p * .043 + 31.));
    for (int k = 0; k < 11; k++) {
        float n = float(k), wave = .22 * pow(1.47, n), turn = .8 + 1.9 * sin(n * 2.399);
        vec2 way = vec2(cos(turn), sin(turn));
        float keep = 1. - smoothstep(.5, 2.4, wave * dist * .0016 / max(.06, abs(i.view.y) * 2.));
        slope += way * cos(dot(bent, way) * wave + t * sqrt(9.8 * wave) + n * 1.7) * keep;
        lost += 1. - keep;
    }
    float strength = .008 + .02 * gust;
    slope *= strength;
    vec3 n = normalize(vec3(-slope.x, 1., -slope.y));
    s.normal = n;
    s.baseColor = vec3(.008, .017, .021);
    s.roughness = clamp(.08 + lost * strength * .55, .08, .3);
    s.metallic = 0.;
    vec3 r = reflect(-i.view, n);
    float grazing = 1. - max(0., dot(n, i.view)), fresnel = .02 + .98 * grazing * grazing * grazing * grazing * grazing;
    // Average the reflection over the tilt that ripples too small to draw would give it.
    vec3 light = vec3(0.);
    float across = atan(r.x, -r.z) / 6.2831853 + .5, jitter = hash21(floor(gl_FragCoord.xy)) - .5;
    for (int k = 0; k < 12; k++) {
        float up = abs(r.y) + (float(k) + jitter - 3.) * .018 * (1. + 1.4 * gust);
        light += textureLod(skyline, vec2(across + (float(k % 3) - 1.) * .0006, clamp(1. - up / .6, .01, .99)), .8).rgb;
    }
    s.emissive = light / 12. * fresnel * 2.2 * dusk.y * dusk.w;
}
