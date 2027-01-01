// Adapted from https://vgpu.sh/primitives/blackbody-color (MIT, see vgpu-LICENSE.txt).
// Planck fit in linear Rec. 709, at unit luminance.
vec3 vgpuBlackbodyColor(float kelvin) {
    float u = 1000. / clamp(kelvin, 700., 20000.);
    float r = .655894 + u * (1.34422 + u * (9.5436 + u * (-14.415 + u * (11.3349 + u * (-5.14356 + .992025 * u)))));
    float g = .964125 + u * (.72932 + u * (-4.62897 + u * (5.01236 + u * (-2.4297 + .479234 * u))));
    float b = 2.43773 + u * (-12.4403 + u * (24.9247 + u * (-25.2037 + u * (12.7431 - 2.55854 * u))));
    return max(vec3(r, g, b), vec3(0.));
}

float vgpuBlackbodyStops(float kelvin) {
    float u = 1000. / clamp(kelvin, 250., 20000.);
    float p = 25.6924464 * u;
    return 37.3067 + u * (-1.16775 + u * (2.73713 - .371935 * u)) - p * 1.44269504 - log2(1. - exp(-p));
}

vec3 vgpuBlackbodyColor(float kelvin, float reference) {
    return vgpuBlackbodyColor(kelvin) * exp2(vgpuBlackbodyStops(kelvin) - vgpuBlackbodyStops(reference));
}
