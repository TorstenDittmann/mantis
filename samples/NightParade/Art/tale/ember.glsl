// A lamp very far away in the dark: a small flame and the damp air around it.   instance: x how strong, y a number of its own
void unlit(inout Unlit u, SurfaceInput i) {
    vec2 p = (i.uv - .5) * 2.; float r = length(p * vec2(1.12, 1.)), beat = .90 + .10 * noise2(vec2(i.time * 6., i.instance.y * 9.));
    float flame = smoothstep(.30, .10, r), air = pow(clamp(1. - r, 0., 1.), 3.);
    u.color = (vec3(1., .34, .05) * flame * .55 + vec3(1., .24, .03) * air * .16) * i.instance.x * beat; u.alpha = 1.;
}
