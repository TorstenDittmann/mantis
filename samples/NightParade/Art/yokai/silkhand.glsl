//= HAND vec4(.7, 3., .4, .12) HOLD .25
// The hands of the lady of the silk house, painted. They have not seen the sun: ivory, rose at the knuckles, and nails that are a little too long. The vertices are those of drowned.glsl.
void surface(inout Surface s, SurfaceInput i) {
    float open = clamp(i.color.r, 0., 1.), bend = i.color.g * 2. - 1., paint = i.color.b; s.normal = normalize(i.normal); s.alpha = 1.; s.metallic = 0.; s.snow = 0.; s.scatter = vec3(0.); s.translucency = vec3(0.);
    vec3 c = mix(vec3(.50, .39, .31), vec3(.56, .28, .22), .75 * smoothstep(.14, .24, bend)); c = mix(c, vec3(.27, .13, .16), smoothstep(.14, .28, -bend)); if (paint > .55) c = vec3(.20, .035, .040);
    s.baseColor = c; s.roughness = .5; s.occlusion = mix(.3, 1., smoothstep(0., .85, open)); s.specular = .5 + .5 * open;
}
