// Adapted from https://vgpu.sh/primitives/banded-diffuse-ramp (MIT, see vgpu-LICENSE.txt).
// Integrate each brightness change over the pixel, even when several cuts fall inside it.
float vgpuBandedDiffuse(float x, vec3 cuts, vec4 tones, float width) {
    vec3 d = clamp(x, 0., 1.) - cuts;
    vec3 coverage = step(vec3(0.), d);
    if (width > 0.) coverage = clamp(.5 + d / width, 0., 1.);
    return tones.x + dot(coverage, tones.yzw - tones.xyz);
}

#ifndef VERTEX
float vgpuBandedDiffuse(float x, vec3 cuts, vec4 tones) {
    return vgpuBandedDiffuse(x, cuts, tones, length(vec2(dFdx(x), dFdy(x))));
}
#endif
