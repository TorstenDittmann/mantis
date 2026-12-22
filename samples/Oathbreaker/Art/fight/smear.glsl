// The air behind a blade. uv.x runs back in time over one piece, uv.y from the hilt to the tip.
// instance: the age where the piece begins, its brightness there, 0 for the knight and 1 for a foe, its brightness at the old end.
void unlit(inout Unlit u, SurfaceInput i) {
    float age = clamp(i.instance.x + i.uv.x / 12.6, 0., 1.), w = i.uv.y, left = 1. - age;
    // The tip is the fastest part. Its line stays longest, and the sheet below it thins out in streaks.
    float hair = noise2(vec2(w * 46., 3.7)) * .6 + noise2(vec2(w * 121., 9.1 + age * .6)) * .4;
    float sheet = pow(w, 2.2) * smoothstep(.10, .85, hair + .35 * w - .30 * age) * left * left;
    float lip = exp(-pow((w - .965) / mix(.022, .008, age), 2.)) * left;
    float fresh = exp(-age * 9.);
    vec3 steel = mix(vec3(.46, .58, .80), vec3(1., .97, .90), fresh), blood = mix(vec3(.34, .040, .028), vec3(.80, .36, .24), fresh);
    u.color = mix(steel, blood, i.instance.z) * (sheet * .42 + lip * .85 + fresh * pow(w, 1.5) * .20) * mix(i.instance.y, i.instance.w, i.uv.x) * smoothstep(0., .12, w) * smoothstep(1., .985, w);
    u.alpha = 0.;
}
