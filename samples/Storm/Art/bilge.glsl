// The dark water in the hold, with ripples from the pictures that the sea uses. Art/slosh.glsl gives it its height.
void surface(inout Surface s, SurfaceInput i) {
    vec2 p = i.color.xy;
    vec4 a = texture(chop, vec3(p / 5.3 + vec2(.0, i.time * .02), i.time / 5.)), b = texture(chop, vec3(p.yx / 1.9, i.time / 3.1));
    vec2 slope = (a.xy - .5) * 1.1 + (b.xy - .5) * .55;
    vec3 along = normalize(vec3(hull.z, 0., hull.w)), aside = vec3(-along.z, 0., along.x);
    s.normal = normalize(i.normal - along * slope.x - aside * slope.y);
    // Oil and rust swim on it, and foam rides on the surge.
    vec4 f = texture(foam, p / 3.1 + slope * .02), g = texture(foam, p / 11. + vec2(i.time * .01, 0.));
    float white = smoothstep(1.02 - i.color.z, 1.30 - i.color.z, f.r * .7 + f.g * .5) * smoothstep(.02, .3, i.color.z) + .16 * smoothstep(.62, .9, f.r * g.a * 1.6);
    s.baseColor = mix(vec3(.010, .012, .010), vec3(.50, .47, .42), clamp(white, 0., 1.) * .8);
    s.roughness = mix(.05, .55, clamp(white, 0., 1.));
    s.metallic = 0.;
}
