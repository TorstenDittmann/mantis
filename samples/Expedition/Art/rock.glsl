// Scanned rock in the light and the weather of the ridge: snow on what faces up, lichen, and dark water stains.
void surface(inout Surface s, SurfaceInput i) {
    vec3 p = i.position;
    float broad = noise2(p.xz * .35 + p.y * .21) * .6 + noise2(p.xy * .9 + p.z * .4) * .4;
    float fine = noise2(p.xy * 7. + p.z * 5.) * .6 + noise2(p.zy * 19. + p.x * 9.) * .4;
    float close = 1. - smoothstep(3., 12., distance(p, cameraPosition()));
    // The scan is as fine as its picture. Another rock's grain goes on below that.
    vec3 w = i.normal * i.normal;
    w /= w.x + w.y + w.z;
    vec4 grit = texture(grain, p.zy / .62) * w.x + texture(grain, p.xz / .62) * w.y + texture(grain, p.xy / .62) * w.z;
    vec3 color = s.baseColor * mix(vec3(.84, .88, .95), vec3(1.14, 1.07, .97), broad) * tone.x * i.instance.rgb;
    color *= mix(1., clamp(dot(grit.rgb, vec3(.33)) / .19, .5, 1.6), .5 * close);
    float stain = smoothstep(.62, .8, noise2(vec2(p.x * 1.3 + p.z, p.y * .16)) * .7 + broad * .3);
    color *= mix(1., .62, stain);
    s.roughness = clamp(s.roughness - stain * .22 + (.5 - grit.a) * .2 * close, .3, 1.);
    float lichen = smoothstep(.64, .74, fine * .55 + broad * .45) * smoothstep(-.2, .5, s.normal.y);
    color = mix(color, vec3(.31, .32, .20) * (.6 + .8 * grit.a), lichen * .5 * tone.z);
    vec3 px = dFdx(p), py = dFdy(p), rx = cross(py, i.normal), ry = cross(i.normal, px);
    float area = dot(px, rx), high = grit.a * .006 * close;
    vec3 tilt = sign(area) * (dFdx(high) * rx + dFdy(high) * ry);
    s.normal = normalize(abs(area) * s.normal - clamp(tilt, -abs(area), abs(area)));
    // Fresh snow stays where the slope and the ledges hold it, a thin dusting with broken edges.
    float up = s.normal.y * .5 + i.normal.y * .5;
    float hold = up - mix(1.35, .52, tone.y) + (fine - .5) * .38 + (broad - .5) * .35 + (.5 - grit.a) * .2;
    float snow = smoothstep(.0, .09, hold);
    color = mix(color, vec3(.74, .79, .86) * (.92 + .1 * fine), snow);
    s.normal = normalize(mix(s.normal, i.normal, snow * .7));
    s.roughness = mix(s.roughness, .8, snow);
    // The scans remember the ground they lay on, which is not this ground.
    s.occlusion = mix(mix(.45, 1., s.occlusion), 1., snow * .7);
    s.baseColor = color;
    s.metallic = 0.;
}
