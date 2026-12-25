// A lamp very far away in the dark: a small flame and the damp air around it.
// instance: x how strong, y a number of its own, z 1 for a lamp behind paper, which is paler, burns quietly and has corners
void unlit(inout Unlit u, SurfaceInput i) {
    vec2 p = (i.uv - .5) * 2.; float w = i.instance.z, r = length(p * vec2(1.12, 1.)), beat = mix(.90 + .10 * noise2(vec2(i.time * 6., i.instance.y * 9.)), 1., w);
    vec2 q = abs(p) * vec2(.8, 1.15);
    float flame = smoothstep(.30, .10, mix(r, max(q.x, q.y), w)), air = pow(clamp(1. - r, 0., 1.), 3.);
    u.color = (mix(vec3(1., .34, .05), vec3(1., .55, .20), w) * flame * .55 + vec3(1., .24, .03) * air * .16) * i.instance.x * beat; u.alpha = 1.;
}
