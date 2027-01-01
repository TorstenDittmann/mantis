// The Metropolis packs the taxi's paint in RGB565 and the part number in UV.
void surface(inout Surface s, SurfaceInput i) {
    float kind = floor(i.uv.x * .25), rgb = floor(i.uv.y * 65536. + .5);
    vec3 base = vec3(floor(rgb / 2048.) / 31., mod(floor(rgb / 32.), 64.) / 63., mod(rgb, 32.) / 31.);
    base *= base;
    if (kind == 1.) {
        base = vec3(.94, .27, .008);
        vec3 p = i.color.xyz;
        if (abs(p.x) > .78 && abs(p.y - .76) < .075 && abs(p.z) < 1.84) {
            float check = mod(floor(p.y / .075) + floor(p.z / .075), 2.);
            base = vec3(mix(.008, .86, check));
        }
    }
    if (kind == 2.) {
        vec3 r = reflect(-i.view, i.normal);
        float bar = smoothstep(.95, 1., cos(12. * r.x + 2. * i.color.z));
        base = vec3(.006, .011, .019);
        s.emissive = vec3(.025, .088, .15) * (exposure.x * bar);
    }
    s.baseColor = base * (.35 + .65 * i.uv1.x);
    s.occlusion = i.uv1.x;
    s.roughness = kind == 2. ? .09 : max(.18, fract(i.uv.x) * .74);
    s.metallic = mod(floor(i.uv.x), 4.) / 3.;
    if (kind == 3.) s.emissive = vgpuBlackbodyColor(5100.) * (8. * exposure.x);
    if (kind == 4.) s.emissive = vec3(4., .024, .008) * exposure.x;
    if (kind == 6.) s.emissive = base * (3. * exposure.x);
}
