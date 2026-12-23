// Scanned rock in the light and the weather of the ridge: snow on what faces up, lichen, and dark water stains.
void surface(inout Surface s, SurfaceInput i) {
    vec3 p = i.position;
    float broad = noise2(p.xz * .35 + p.y * .21) * .6 + noise2(p.xy * .9 + p.z * .4) * .4;
    float fine = noise2(p.xy * 7. + p.z * 5.) * .6 + noise2(p.zy * 19. + p.x * 9.) * .4;
    float close = 1. - smoothstep(3., 14., distance(p, cameraPosition()));
    // The scan is as fine as its picture. Grain goes on below that.
    vec3 q = p * 240.;
    float grain = noise2(q.xy + q.z * .7) * .5 + noise2(q.zy * 2.1) * .5;
    vec3 color = s.baseColor * mix(vec3(.82, .86, .94), vec3(1.16, 1.08, .96), broad) * tone.x;
    color *= 1. + (grain - .5) * .5 * close;
    float stain = smoothstep(.62, .8, noise2(vec2(p.x * 1.3 + p.z, p.y * .16)) * .7 + broad * .3);
    color *= mix(1., .58, stain);
    s.roughness = clamp(s.roughness - stain * .22 + (grain - .5) * .15 * close, .3, 1.);
    float lichen = smoothstep(.64, .74, fine * .55 + broad * .45) * smoothstep(-.2, .5, s.normal.y);
    color = mix(color, vec3(.30, .31, .20) * (.7 + .6 * fine), lichen * .55 * tone.z);
    // Fresh snow stays where the slope and the ledges hold it, a thin dusting with broken edges.
    float up = s.normal.y * .55 + i.normal.y * .45;
    float hold = up - mix(1.35, .52, tone.y) + (fine - .5) * .38 + (broad - .5) * .35;
    float snow = smoothstep(.0, .09, hold);
    color = mix(color, vec3(.74, .79, .86) * (.92 + .1 * fine), snow);
    s.normal = normalize(mix(s.normal, i.normal, snow * .7));
    s.roughness = mix(s.roughness, .8, snow);
    s.occlusion = mix(s.occlusion, 1., snow * .7);
    s.baseColor = color;
    s.metallic = 0.;
}
