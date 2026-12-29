// Adapted from https://vgpu.sh/primitives/oklab-color. Matrices by Bjorn Ottosson (MIT, see vgpu-LICENSE.txt).
vec3 vgpuLinearFromOklab(vec3 lab) {
    vec3 r = vec3(dot(vec3(1., .3963377774, .2158037573), lab),
                  dot(vec3(1., -.1055613458, -.0638541728), lab),
                  dot(vec3(1., -.0894841775, -1.2914855480), lab));
    vec3 lms = r * r * r;
    return vec3(dot(vec3(4.0767416621, -3.3077115913, .2309699292), lms),
                dot(vec3(-1.2684380046, 2.6097574011, -.3413193965), lms),
                dot(vec3(-.0041960863, -.7034186147, 1.7076147010), lms));
}
