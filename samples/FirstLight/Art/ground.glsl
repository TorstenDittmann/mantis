// Forest floor: a trampled path, leaf litter along the banks and the boot prints.
float fb(vec2 p) {
    float sum = 0., a = .51;
    for (int k = 0; k < 6; k++) { sum += a * noise2(p); p = vec2(1.68 * p.x + 1.23 * p.y, 1.68 * p.y - 1.23 * p.x) + 3.1; a *= .51; }
    return sum;
}
void surface(inout Surface s, SurfaceInput i) {
    // UV1 places the forest floor scan along the trail (mode 0) or the leaf litter scan on
    // the banks (mode 1). Light and colour vary with the same noise as the mesh split.
    vec3 p = i.position;
    vec3 scan = s.baseColor;
    float scanRough = s.roughness;
    vec2 st = p.xz + p.y * vec2(.57, .93);
    float f = fb(st * 2.6);
    float edge = abs(p.x) + .68 * (f - .5) + .26 * (noise2(st * 7.) - .5);
    float trodden = smoothstep(.13, .93, edge + .18 * fb(p.xz * 1.06));
    s.baseColor = pick.x < .5
        ? scan * vec3(.55, .45, .34) * (.63 + .63 * f)
        : scan * vec3(.42, .5, .34) * (.63 + .63 * f);
    float wet = clamp(1.27 - scanRough - .31 * trodden + .38 * noise2(p.xz * 4.), 0., 1.) * .63;
    s.roughness = mix(scanRough, .6, wet * .6);
    s.metallic = 0.;
    float occ = s.occlusion;
    if (distance(p.xz, feet.xy) < 1.16) {
        occ *= .53 + .47 * smoothstep(.15, .69, length(p.xz - feet.xy));
        for (int foot = 0; foot < 2; foot++) {
            vec4 sole = foot == 1 ? right : left;
            vec2 axis = vec2(sin(sole.w), -cos(sole.w));
            vec2 delta = p.xz - sole.xz;
            vec2 shoe = vec2(dot(delta, vec2(-axis.y, axis.x)), dot(delta, axis) - .051);
            shoe /= vec2(.112, .211) + .68 * sole.y;
            occ *= 1. - .91 * exp(-dot(shoe, shoe) * 1.11 - sole.y * 21.);
        }
    }
    s.occlusion = occ;
}
