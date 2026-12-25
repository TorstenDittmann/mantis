// Scanned walls. uv is in metres, measure.x repeats of the scan in a metre, measure.y the depth of its relief, measure.z how much
// metal, measure.w dirt. The vertex color paints the wall.
void surface(inout Surface s, SurfaceInput i) {
    vec3 n = normalize(i.normal);
    bool wall = abs(n.y) < .5;
    vec3 across = wall ? normalize(cross(vec3(0., 1., 0.), n)) : vec3(1., 0., 0.), up = cross(n, across);
    vec2 at = i.uv * measure.x;
    vec3 base = texture(picture, at).rgb, d = texture(relief, at).rgb, broad = texture(picture, at * .11 + .37).rgb;
    float along = dot(i.position, across), high = i.position.y, seed = fract(dot(i.color.rgb, vec3(3.1, 7.7, 5.3)));
    base *= .72 + .28 * dot(broad, vec3(.333)) / max(.04, dot(base, vec3(.333))) * .8;
    base *= i.color.rgb;
    float rough = d.b, cloud = noise2(vec2(along, high) * .31 + seed * 40.), patches = noise2(vec2(along, high) * 1.7), fine = noise2(vec2(along, high) * 13.);
    if (wall) {
        // Rain draws soot down from every ledge, and the street throws mud against the foot.
        float run = noise2(vec2(along * 6.1 + seed * 9., high * .13)) * noise2(vec2(along * 1.3, high * .5 + seed * 7.));
        float streak = smoothstep(.2, .55, run) * (.4 + .6 * cloud), foot = 1. - smoothstep(0., 1.1 + 1.2 * cloud, high);
        float dirt = clamp(.7 * streak + .6 * foot * (.5 + patches) + .25 * smoothstep(.6, .9, patches), 0., 1.) * measure.w;
        base = mix(base, base * vec3(.38, .34, .3) + vec3(.01, .009, .007), dirt);
        base *= .9 + .2 * fine;
        rough = mix(rough, .86, dirt * .6);
    } else base *= .55 + .45 * patches;
    vec2 slope = (d.xy * 2. - 1.) * measure.y * (1. - smoothstep(18., 70., distance(i.position, cameraPosition())));
    s.normal = normalize(n + across * slope.x + up * slope.y);
    s.baseColor = base;
    // Traced reflections flicker on small upright faces, so a wall mirrors only the sky.
    s.roughness = clamp(rough, .34, 1.);
    s.metallic = measure.z;
    s.occlusion = i.color.a;
}
