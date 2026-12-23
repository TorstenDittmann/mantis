// Water in the air. uv.x runs across the fall in meters and uv.y is the time a drop needs from the lip to here, so
// strands speed up on their way down as falling water does.
// color: how near the edge, how far down, meters it falls, one.
void surface(inout Surface s, SurfaceInput i) {
    float edge = i.color.r, down = i.color.g, tall = i.color.b, x = i.uv.x, t = i.uv.y - i.time;
    float broad = noise2(vec2(x * 1.9 + 9., t * 1.7)), mid = noise2(vec2(x * 5.3, t * 3.1)), fine = noise2(vec2(x * 14. + 3., t * 5.5));
    float strand = broad * .3 + mid * .4 + fine * .3;
    float torn = smoothstep(.0, 1.6, down * tall * .5);
    float white = smoothstep(.62 - .34 * torn, .84 - .22 * torn, strand + .12 * edge);
    float body = smoothstep(1.02, .72, edge + .42 * (mid - .5) * (.4 + down));
    float hole = mix(1., smoothstep(.2, .5, strand + .16), torn);
    s.baseColor = mix(vec3(.045, .12, .12), vec3(.78, .85, .88), white) * (.8 + .3 * fine);
    s.normal = normalize(i.normal + vec3(.9, .2, 0.) * (mid - .5) + vec3(-.4, .3, .5) * (fine - .5));
    s.roughness = mix(.09, .55, white);
    s.metallic = 0.;
    s.translucency = vec3(.35, .42, .45) * white;
    s.occlusion = 1.;
    s.alpha = body * mix(.42, .93, white) * hole * smoothstep(0., .16, i.uv.y + .5 * step(.02, down));
}
