// Mist that lies on a flat floor and parts around whoever wades through it. Drawn on the far side of a box and walked through ray by ray.
// Each body is where it stands and where it stood a moment ago: x, z, x, z.
float mistWake(vec2 p, vec4 body) {
    vec2 ab = body.zw - body.xy, q = p - body.xy; float t = clamp(dot(q, ab) / max(dot(ab, ab), 1e-4), 0., 1.), e = length(q - ab * t);
    return smoothstep(.12, .95 - .35 * t, e) + .55 * exp(-pow((e - 1.05) * 3.2, 2.)) * (1. - t);
}
float mistAt(vec3 p, float time, vec4 a, vec4 b) {
    float up = (p.y - bed.x) / bed.y; vec2 q = p.xz * bed.w;
    float slow = noise2(q + vec2(time * .05, time * .021)), fine = noise2(q * 2.7 + vec2(-time * .09, time * .06) + slow * 1.6 + up * .8), wisp = noise2(q * 7.1 + vec2(time * .13, up * 2.3) + fine * 1.4);
    float bank = slow * .55 + fine * .32 + wisp * .13;
    vec2 edge = plot.zw - abs(p.xz - plot.xy); float rim = smoothstep(0., 1.6, min(edge.x, edge.y));
    float deep = smoothstep(up * .95 - .05, up * .95 + .42, bank) * exp(-max(up, 0.) * 1.6);
    return deep * rim * mistWake(p.xz, hero) * mistWake(p.xz, a) * mistWake(p.xz, b);
}
void unlit(inout Unlit u, SurfaceInput i) {
    vec3 from = cameraPosition(), way = -i.view; float far = min(distance(i.position, from), sceneDistance(i.screen)), top = bed.x + bed.y;
    float near = 0.; if (from.y > top) near = way.y < -1e-4 ? (top - from.y) / way.y : far; else if (way.y > 1e-4) far = min(far, (top - from.y) / way.y);
    far = min(far, near + 26.); float light = 0., clear = 1., leap = max(far - near, 0.) / 11.;
    if (leap <= 0.) { u.alpha = 0.; u.color = vec3(0.); return; }
    float jump = fract(52.9829189 * fract(dot(floor(i.screen * vec2(1920., 1080.)), vec2(.06711056, .00583715))));
    for (int k = 0; k < 11; k++) {
        vec3 p = from + way * (near + (float(k) + jump) * leap); float thick = mistAt(p, i.time, i.instance, i.data) * bed.z;
        float lost = exp(-thick * leap), glow = .62 + .38 * clamp((p.y - bed.x) / bed.y * 1.6, 0., 1.);
        light += clear * (1. - lost) * glow; clear *= lost;
    }
    // It takes the color of the light around it from the floor below.
    vec3 tint = tone.rgb + min(sceneColor(i.screen), vec3(1.5)) * tone.w;
    u.color = tint * light; u.alpha = 1. - clear;
}
