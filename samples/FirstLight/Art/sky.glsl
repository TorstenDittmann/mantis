// Dawn sky behind the gorge: gradient, drifting cloud bank, sun glow and three
// receding ridgelines. Drawn as emission on a dome that follows the camera.
float fb(vec2 p) {
    float sum = 0., a = .51;
    for (int i = 0; i < 6; i++) { sum += a * noise2(p); p = vec2(1.68 * p.x + 1.23 * p.y, 1.68 * p.y - 1.23 * p.x) + 3.1; a *= .51; }
    return sum;
}

void surface(inout Surface s, SurfaceInput i) {
    vec3 d = -i.view;
    vec3 toSun = normalize(sun.xyz);
    float warm = tone.x, t = i.time;
    vec3 amber = vec3(1., .49, .151), blue = vec3(.17, .48, .84);
    float h = max(.001, d.y), r = distance(d, toSun);
    vec3 col = mix(vec3(.07, .166, .26), vec3(1.07, .396, .085), warm);
    col = mix(col, mix(vec3(.019, .064, .13), vec3(.024, .087, .172), warm), 1. - exp(-3.98 * h));
    vec2 cloud = d.xz / (h + .035) * vec2(.81, 1.31) + t * .006;
    float edge = fb(cloud + fb(cloud * .63) * 1.56);
    vec3 clouds = mix(vec3(.058, .097, .14), vec3(.47, .195, .122), warm) * (.45 + fb(cloud * 4.));
    clouds += amber * warm * 3. * exp(-9. * r) * smoothstep(.62, .47, edge);
    col = mix(col, clouds, smoothstep(.47, .69, edge) * smoothstep(0., .18, h));
    col += mix(blue, amber, warm) * (.37 * exp(-5. * r) + smoothstep(.8, .97, warm) *
        (1.18 * exp(-11. * r) + 3. * exp(-40. * r) + vec3(5., 7., 9.) * smoothstep(.037, .033, r)));
    for (int j = 0; j < 3; j++) {
        float az = atan(d.x, -d.z), fj = float(j);
        float crest = (.026 + .27 * smoothstep(.04, .74, abs(az))) * (.39 + fb(vec2(az * 6., fj * 19.8)))
            + .087 * fb(vec2(az * 26., fj * 51.2)) - .047 * fj;
        if (d.y < crest)
            col = mix(col, mix(vec3(.033, .088, .15), vec3(.205, .1, .073), warm) * (.66 + .68 * fb(vec2(az * 41., d.y * 13.))),
                (.37 + .21 * fj) * smoothstep(0., .003, crest - d.y));
    }
    s.baseColor = vec3(0.);
    s.metallic = 0.;
    s.roughness = 1.;
    s.occlusion = 0.;
    s.emissive = col * tone.y;
}
