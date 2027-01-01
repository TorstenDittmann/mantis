// Adapted from https://vgpu.sh/primitives/tonal-art-map-hatching (MIT).
float vgpuTonalHatching(float darkness, vec3 lightInk, vec3 darkInk) {
    float x = 6. * clamp(darkness, 0., 1.);
    vec3 lo = max(vec3(0.), 1. - abs(x - vec3(1., 2., 3.)));
    vec3 hi = max(vec3(0.), 1. - abs(x - vec3(4., 5., 6.)));
    return 1. - dot(lightInk, lo) - dot(darkInk, hi);
}
