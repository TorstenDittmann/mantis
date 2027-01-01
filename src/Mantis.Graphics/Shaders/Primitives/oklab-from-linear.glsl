// Adapted from https://vgpu.sh/primitives/oklab-color. Matrices by Bjorn Ottosson (MIT, see vgpu-LICENSE.txt).
vec3 vgpuOklabFromLinear(vec3 rgb) {
    vec3 lms = vec3(dot(vec3(.4122214708, .5363325363, .0514459929), rgb),
                    dot(vec3(.2119034982, .6806995451, .1073969566), rgb),
                    dot(vec3(.0883024619, .2817188376, .6299787005), rgb));
    vec3 r = sign(lms) * pow(abs(lms), vec3(1./3.));
    return vec3(dot(vec3(.2104542553, .7936177850, -.0040720468), r),
                dot(vec3(1.9779984951, -2.4285922050, .4505937099), r),
                dot(vec3(.0259040371, .7827717662, -.8086757660), r));
}
