// Adapted from https://vgpu.sh/primitives/warm-cool-tone-shading (MIT, see vgpu-LICENSE.txt).
// Gooch shading uses the signed dot product, including the side facing away from the light.
vec3 vgpuWarmCoolTone(float nDotL, vec3 baseColor, vec4 settings) {
    vec3 cool = vec3(0., 0., settings.x) + settings.z * baseColor;
    vec3 warm = vec3(settings.yy, 0.) + settings.w * baseColor;
    return mix(cool, warm, .5 + .5 * nDotL);
}

vec3 vgpuWarmCoolTone(float nDotL, vec3 baseColor) {
    return vgpuWarmCoolTone(nDotL, baseColor, vec4(.55, .3, .25, .5));
}
