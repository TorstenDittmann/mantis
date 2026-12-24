// Frames, rails, ducts and cloth without a picture of their own. plain is metal, roughness, dirt and light of its own.
void surface(inout Surface s, SurfaceInput i) {
    vec3 n = normalize(i.normal);
    vec2 p = abs(n.y) > .5 ? i.position.xz : vec2(i.position.x + i.position.z, i.position.y);
    float fine = noise2(p * vec2(31., 27.)), cloud = noise2(p * 2.3), run = noise2(vec2(p.x * 17., p.y * .7));
    float dirt = clamp(.55 * run * cloud + .35 * smoothstep(.5, .9, cloud), 0., 1.) * plain.z;
    vec3 base = i.color.rgb * (.86 + .28 * fine);
    s.baseColor = mix(base, base * vec3(.4, .33, .27) + vec3(.012, .009, .006), dirt);
    s.metallic = plain.x * (1. - dirt * .8);
    s.roughness = clamp(plain.y + .25 * dirt + .1 * (fine - .5), .34, 1.);
    s.emissive = i.color.rgb * plain.w * dusk.w;
}
