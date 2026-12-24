// A lightning channel: a white core in a violet glow.
void unlit(inout Unlit u, SurfaceInput i) {
    float x = abs(i.uv.x * 2. - 1.);
    float glow = smoothstep(.16, .06, x) * 26. + exp(-x * 7.) * 1.6 * (1. - x);
    u.color = mix(vec3(.62, .66, 1.), vec3(1.), smoothstep(.2, .05, x)) * glow * i.instance.x * bolt.w;
    u.alpha = 1.;
}
