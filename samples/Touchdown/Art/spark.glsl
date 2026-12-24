// Burning metal: white at first, then orange, then red.
void unlit(inout Unlit u, SurfaceInput i) {
    float heat = i.instance.x, across = 1. - abs(i.uv.x * 2. - 1.), along = 1. - i.uv.y;
    vec3 c = mix(vec3(1., .22, .03), vec3(1., .78, .42), clamp(heat, 0., 1.));
    u.color = c * heat * heat * 34. * across * (.15 + .85 * along);
    u.alpha = 1.;
}
