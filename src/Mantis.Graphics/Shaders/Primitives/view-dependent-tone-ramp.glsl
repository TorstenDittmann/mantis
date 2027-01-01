// Adapted from https://vgpu.sh/primitives/view-dependent-tone-ramp (MIT).
// Move the cuts themselves, so a moving light gives a single shadow edge.
float vgpuToneRamp(float x, float detail, vec3 lowCuts, vec4 low, vec3 highCuts, vec4 high, float width) {
    float d = clamp(detail, 0., 1.);
    return vgpuBandedDiffuse(x, mix(lowCuts, highCuts, d), mix(low, high, d), width);
}

#ifndef VERTEX
float vgpuToneRamp(float x, float detail, vec3 lowCuts, vec4 low, vec3 highCuts, vec4 high) {
    return vgpuToneRamp(x, detail, lowCuts, low, highCuts, high, length(vec2(dFdx(x), dFdy(x))));
}
#endif
