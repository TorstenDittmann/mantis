// Film grade after tone mapping: white balance from moonlit blue to dawn amber, a warm
// flare around the low sun, a lens vignette and fine grain.
void screen(inout vec3 color, ScreenInput i) {
    vec3 amber = vec3(1., .49, .151);
    vec2 uv = i.uv;
    color *= balance.rgb;
    vec2 toSun = (uv - flare.xy) * vec2(i.size.x / i.size.y, 1.);
    color += amber * flare.z * (.09 * exp(-18. * length(toSun)) + .05 * exp(-4.5 * length(toSun)));
    color *= 1.08 - 1.1 * dot(uv - .5, uv - .5) * balance.w;
    color = pow(max(color, vec3(0.)), vec3(grain.y));
    color += grain.x * (hash21(i.pixel + fract(i.time * 7.13) * 91.7) - .5);
}
