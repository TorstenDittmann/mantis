// Adapted from https://vgpu.sh/primitives/curl-noise and improved-perlin-noise (MIT, see vgpu-LICENSE.txt).
// Differentiate the eight weighted corner contributions. Each contributes both
// the corner gradient and the derivative of its quintic interpolation weight.
vec3 vgpuPerlinGradient(vec3 p, uint seed) {
    ivec3 cell = ivec3(floor(p));
    vec3 f = fract(p);
    vec3 s = f * f * f * (f * (6. * f - 15.) + 10.);
    vec3 ds = 30. * f * f * (f - 1.) * (f - 1.);
    vec3 sum = vec3(0.);
    for (int k = 0; k < 8; ++k) {
        ivec3 corner = ivec3(k & 1, (k >> 1) & 1, k >> 2);
        vec3 c = vec3(corner);
        vec3 g = vgpuLatticeGradient(cell + corner, seed);
        vec3 w = mix(1. - s, s, c);
        vec3 dw = (2. * c - 1.) * ds * w.yzx * w.zxy;
        sum += g * (w.x * w.y * w.z) + dot(g, f - c) * dw;
    }
    return sum;
}

vec3 vgpuCurlNoise(vec3 p, float time, uint seed) {
    vec3 a = vgpuPerlinGradient(p + time * vec3(.31, .17, .47), seed);
    vec3 b = vgpuPerlinGradient(p + time * vec3(-.23, .41, .13), seed + 1u);
    vec3 c = vgpuPerlinGradient(p + time * vec3(.19, -.37, .29), seed + 2u);
    return vec3(c.y - b.z, a.z - c.x, b.x - a.y);
}
