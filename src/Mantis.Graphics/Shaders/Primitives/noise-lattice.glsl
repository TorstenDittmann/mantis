// Common gradient table for https://vgpu.sh/primitives/improved-perlin-noise and simplex-noise.
// PCG RXS-M-XS from https://vgpu.sh/primitives/pcg-hash, used under MIT (see vgpu-LICENSE.txt).
// Copyright 2014-2019 Melissa O'Neill <oneill@pcg-random.org>, and the PCG Project contributors.
uint vgpuPcg(uint v) {
    uint state = v * 747796405u + 2891336453u;
    uint word = ((state >> ((state >> 28u) + 4u)) ^ state) * 277803737u;
    return (word >> 22u) ^ word;
}

vec3 vgpuLatticeGradient(ivec3 cell, uint seed) {
    uvec3 c = uvec3(cell);
    uint h = vgpuPcg(vgpuPcg(vgpuPcg(c.x + vgpuPcg(seed)) + c.y) + c.z) & 15u;
    // Perlin's twelve edge directions followed by four padding entries.
    float a = (h & 1u) == 0u ? 1. : -1.;
    float b = (h & 2u) == 0u ? 1. : -1.;
    if (h < 4u || h == 12u || h == 13u) return vec3(a, b, 0.);
    if (h < 8u) return vec3(a, 0., b);
    if (h >= 14u) return vec3(0., -1., a);
    return vec3(0., a, b);
}
