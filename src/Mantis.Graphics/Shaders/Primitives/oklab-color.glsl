// Adapted from https://vgpu.sh/primitives/oklab-color. Matrices by Bjorn Ottosson (MIT, see vgpu-LICENSE.txt).
vec3 vgpuOklabMix(vec3 a, vec3 b, float t) {
    return vgpuLinearFromOklab(mix(vgpuOklabFromLinear(a), vgpuOklabFromLinear(b), t));
}
