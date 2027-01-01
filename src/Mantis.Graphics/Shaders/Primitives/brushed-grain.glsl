// Adapted from https://vgpu.sh/primitives/brushed-grain and simplex-noise (MIT, see vgpu-LICENSE.txt).
vec4 vgpuGrainSample(vec3 p, vec2 across, uint seed) {
    vec3 cell = floor(p + (p.x + p.y + p.z) / 3.);
    vec3 d0 = p - cell + (cell.x + cell.y + cell.z) / 6.;
    // Rank the coordinates to visit the four corners of the containing tetrahedron.
    vec3 rank = vec3(float(d0.y > d0.x) + float(d0.z > d0.x),
                     float(d0.x >= d0.y) + float(d0.z > d0.y),
                     float(d0.x >= d0.z) + float(d0.y >= d0.z));
    vec3 sum = vec3(0.);
    for (int k = 0; k < 4; ++k) {
        vec3 corner = vec3(lessThan(rank, vec3(float(k))));
        vec3 d = d0 - corner + float(k) / 6.;
        float t = max(.5 - dot(d, d), 0.);
        vec3 g = vgpuLatticeGradient(ivec3(cell) + ivec3(corner), seed);
        float h = dot(g, d);
        sum += t * t * t * vec3(t * g.xy - 8. * h * d.xy, t * h);
    }
    return 76. * vec4(across * sum.x, sum.yz);
}

// Parallel strokes along the supplied direction in local XY.
vec4 vgpuBrushedGrain(vec3 p, vec2 along, vec3 frequency, uint seed) {
    float len = length(along);
    vec2 axis = len > 1e-8 ? along / len : vec2(1., 0.);
    vec2 across = vec2(-axis.y, axis.x);
    vec3 q = vec3(dot(p.xy, across), p.z, dot(p.xy, axis));
    return vgpuGrainSample(q * frequency, across, seed);
}

// Concentric strokes with the radial slope fading to zero at the axis.
vec4 vgpuBrushedGrain(vec3 p, vec3 frequency, uint seed) {
    float r = length(p.xy);
    vec2 across = p.xy * (frequency.x / max(1., r * frequency.x));
    return vgpuGrainSample(vec3(r, p.z, p.y) * frequency, across, seed);
}
