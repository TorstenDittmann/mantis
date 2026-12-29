// What a knight wears under steel. The vertex color carries the point on the unposed body in metres, UV the light that reaches it.
//   fabric    0 riveted mail, 1 quilted linen, 2 leather, 3 napped wool like that of a cape; then how black the mail is
//   tint    rgb, roughness
float speck(vec2 p) { vec3 q = fract(vec3(p.xyx) * .1031); q += dot(q, q.yzx + 33.33); return fract((q.x + q.y) * q.z); }
float smudge(vec2 p) {
    vec2 c = floor(p), f = fract(p); f = f * f * (3. - 2. * f);
    return mix(mix(speck(c), speck(c + vec2(1, 0)), f.x), mix(speck(c + vec2(0, 1)), speck(c + vec2(1, 1)), f.x), f.y);
}
// Height of four-in-one mail at a point in cells: every ring leans over its neighbours in the next row.
vec2 rings(vec2 p) {
    float best = 0., lit = 0.;
    for (int row = -1; row <= 1; row++) for (int col = -1; col <= 1; col++) {
        float r = floor(p.y) + float(row); vec2 c = vec2(floor(p.x - .5 * mod(r, 2.)) + float(col) + .5 + .5 * mod(r, 2.), r + .5);
        vec2 d = p - c; float ring = 1. - abs(length(d * vec2(1., .82)) - .60) / .155;
        if (ring <= 0.) continue;
        float h = sqrt(ring) * .55 + .45 * (.5 + d.y * (mod(r, 2.) < 1. ? .75 : -.75));
        if (h > best) { best = h; lit = speck(c); }
    }
    return vec2(best, lit);
}
float relief(vec2 q, float sort, out float tone) {
    tone = .5;
    if (sort < .5) { vec2 r = rings(q / .0052); tone = r.y; return r.x * .0016; }
    if (sort < 1.5) {
        // Vertical channels, sewn at every two centimetres, in a coarse weave.
        float x = q.x / .021, seam = abs(fract(x) - .5) * 2.; float pull = smudge(vec2(floor(x) * 7., q.y * 90.));
        tone = smudge(q * 900.); return .0042 * sqrt(max(0., 1. - seam * seam * seam)) + .0012 * pull * (1. - seam) + .00010 * tone;
    }
    if (sort > 2.5) {
        // A twill with ribs of two millimetres, and the nap that has worn off in places.
        float rib = sin((q.x + q.y) * 2600.) * .5 + .5, felt = smudge(q * 150.), nap = smudge(q * vec2(700., 240.));
        tone = (.60 * rib + .40 * nap) * .7 + .3 * felt; return .00014 * rib + .00012 * nap + .0007 * felt;
    }
    float grainy = smudge(q * 620.) * .6 + smudge(q * 1400.) * .4, crease = smudge(q * vec2(40., 95.));
    tone = .6 * smudge(q * 26.) + .4 * grainy; return .00022 * grainy + .0011 * smoothstep(.35, .75, crease);
}
// A vampire that burns: black first, with embers creeping under the black, and then it is eaten away. Gone runs from 0 to 1.
void ashes(inout Surface s, float gone, vec3 p) {
    if (gone <= 0.) return;
    float n = clamp((.62 * noise2(p.xy * 8. + p.z * 5.) + .28 * noise2(p.zy * 29. + p.x * 11.) + .10 * noise2(p.xz * 90. + p.y * 40.) - .16) / .68, 0., 1.);
    float holes = clamp((gone - .3) / .7, 0., 1.) * 1.03, heat = gone * 1.3; if (n < holes) discard;
    float black = 1. - smoothstep(heat - .30, heat, n), rim = exp((holes - n) * 22.) * step(.001, holes), vein = exp(-abs(n - heat * .72) * 70.);
    s.baseColor *= 1. - .93 * black; s.metallic *= 1. - black; s.roughness = mix(s.roughness, .95, black); s.translucency *= 1. - black; s.emissive += vec3(7., 1.15, .07) * (rim + .45 * vein);
}

void surface(inout Surface s, SurfaceInput i) {
    vec3 p = i.color.xyz; float open = clamp(i.uv.x, 0., 1.); vec3 n = normalize(i.normal); if (dot(n, i.view) < 0.) n = -n;
    // Wrap the pattern around the limb it lies on, so that it keeps its size and never swims.
    vec2 axis = p.y < .93 && abs(p.x) < .19 ? vec2(sign(p.x) * .1, 0.) : abs(p.x) > .148 && p.y < 1.47 ? vec2(sign(p.x) * .195, -.01) : vec2(0.);
    float wrap = axis.x == 0. ? .150 : abs(axis.x) > .15 ? .046 : .075;
    vec2 q = vec2(atan(p.x - axis.x, p.z - axis.y) * wrap, p.y);
    vec3 face = abs(normalize(cross(dFdx(p), dFdy(p)) + 1e-14)); if (face.y > .72) q = p.xz;
    if (fabric.x > 2.5) q = vec2(atan(p.x, -p.z) * .165, p.y);
    float tone, other, e = max(.0002, length(fwidth(p)) * .7);
    float h = relief(q, fabric.x, tone), hx = relief(q + vec2(e, 0.), fabric.x, other), hy = relief(q + vec2(0., e), fabric.x, other);
    // Slopes along the pattern, laid into the posed surface through screen derivatives.
    vec3 wx = dFdx(i.position), wy = dFdy(i.position); vec2 qx = dFdx(q), qy = dFdy(q); float det = qx.x * qy.y - qx.y * qy.x;
    // A mail ring or a rib of twill that is smaller than a pixel must lose
    // its contrast as well as its relief or it sparkles with every step.
    float cell = fabric.x < .5 ? .0052 : fabric.x > 2.5 ? .0024 : .004;
    float footprint = max(length(qx), length(qy));
    float fade = 1. - smoothstep(.28, .92, footprint / cell);
    float coarse = fabric.x < 1.5 ? .5 : smudge(q * 26.);
    tone = mix(coarse, tone, fade);
    if (abs(det) > 1e-14) {
        vec3 tu = normalize((wx * qy.y - wy * qx.y) / det + 1e-9), tv = normalize((wy * qx.x - wx * qy.x) / det + 1e-9);
        n = normalize(n - (tu * (hx - h) + tv * (hy - h)) / e * fade * (fabric.x < .5 ? .8 : 1.));
    }
    s.normal = n; s.alpha = 1.;
    if (fabric.x < .5) {
        float up = mix(.55, clamp(h / .0013, 0., 1.), fade);
        s.baseColor = mix(vec3(.012, .010, .009), mix(vec3(.30, .29, .28), vec3(.40, .385, .37), tone) * (1. - fabric.y), up * up); s.metallic = mix(.2, 1., up); s.roughness = mix(.85, .40, up * mix(.7, 1., tone));
        s.occlusion = open * mix(.25, 1., up);
    } else {
        s.baseColor = tint.rgb * mix(.6, 1.35, tone); s.metallic = 0.; s.roughness = tint.a * mix(.9, 1.1, tone); s.occlusion = open;
        // The nap stands off the wool and catches light along every edge.
        if (fabric.x > 2.5) s.baseColor += (s.baseColor * 1.4 + .0025) * pow(1. - clamp(abs(dot(n, i.view)), 0., 1.), 4.);
    }
    ashes(s, 1. - i.instance.w, i.color.xyz);
}
