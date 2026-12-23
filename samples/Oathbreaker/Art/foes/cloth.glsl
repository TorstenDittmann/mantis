// Linen, sackcloth, wool, straw and rope. The vertex color carries metres across and along the weave, the height on the
// unposed body, and in its last number four times the part's number plus how sharp the fold is. UV holds the light that
// reaches the point and how much blood was painted there.
//   thread  rgb of the yarn, roughness
//   dirt    rgb of the dirt, amount
//   span    tiles of 32 threads per metre, depth of the weave, fuzz, how much the yarn varies
//   look    0 woven, 1 braided straw, 2 loose threads, 3 wool on the hide; along threads and wool the second metre runs from 0 at the root to 1 at the tip;
//           snow that lies on it; how far it is worn through; depth of the creases
const vec4 blood = vec4(.060, .0045, .003, .72);
float hash31(vec3 p) { p = fract(p * .1031); p += dot(p, p.zyx + 31.32); return fract((p.x + p.y) * p.z); }
float noise3(vec3 p) {
    vec3 c = floor(p), f = fract(p); f = f * f * (3. - 2. * f);
    return mix(mix(mix(hash31(c), hash31(c + vec3(1, 0, 0)), f.x), mix(hash31(c + vec3(0, 1, 0)), hash31(c + vec3(1, 1, 0)), f.x), f.y),
               mix(mix(hash31(c + vec3(0, 0, 1)), hash31(c + vec3(1, 0, 1)), f.x), mix(hash31(c + vec3(0, 1, 1)), hash31(c + vec3(1, 1, 1)), f.x), f.y), f.z);
}
float cloud(vec3 p) { return .55 * noise3(p) + .29 * noise3(p * 2.03 + 7.1) + .16 * noise3(p * 4.1 + 3.7); }

// A vampire that burns: black first, with embers creeping under the black, and then it is eaten away. Gone runs from 0 to 1.
void ashes(inout Surface s, float gone, vec3 p) {
    if (gone <= 0.) return;
    float n = clamp((.62 * noise2(p.xy * 8. + p.z * 5.) + .28 * noise2(p.zy * 29. + p.x * 11.) + .10 * noise2(p.xz * 90. + p.y * 40.) - .16) / .68, 0., 1.);
    float holes = clamp((gone - .40) / .60, 0., 1.) * 1.03, heat = gone * 3.; if (n < holes) discard;
    float black = 1. - smoothstep(heat - .32, heat, n), rim = exp((holes - n) * 26.) * step(.001, holes), front = exp(-abs(n - heat + .16) * 24.);
    float grain = noise2(p.xy * 43. + p.z * 31.), crack = smoothstep(.075, .0, abs(grain - .5)) * black * smoothstep(1.1, .3, gone), flake = smoothstep(.52, .78, noise2(p.zy * 61. + p.x * 37.)) * smoothstep(.15, .7, gone);
    s.baseColor = mix(s.baseColor, mix(vec3(.011, .010, .010), vec3(.17, .16, .155), flake), black); s.metallic *= 1. - black; s.roughness = mix(s.roughness, .95, black); s.translucency *= 1. - black;
    s.emissive = s.emissive * (1. - black) + vec3(7., 1.15, .07) * (rim + .75 * front * step(heat, 1.5) + .30 * crack);
}

// Creases that sharpen at their ridge, in metres.
float crease(vec3 q) {
    float a = 1. - 2. * abs(noise3(q * vec3(11., 5., 1.)) - .5), b = 1. - 2. * abs(noise3(q * vec3(27., 15., 1.) + 3.1) - .5), c = 1. - 2. * abs(noise3(q * vec3(38., 64., 1.) + 7.7) - .5);
    return .0052 * a * a * a + .0026 * b * b * b + .0010 * c * c;
}
// Rows of plaited straw. Each row lies on the one below it, and its three strands cross.
float braid(vec2 m) {
    float row = m.y * 78. + .10 * noise2(m * 60.), f = fract(row), side = abs(f - .5) * 2., slant = m.x * 150. + (mod(floor(row), 2.) * 2. - 1.) * side * .8 + floor(row) * .37;
    float strand = abs(fract(slant) - .5) * 2.; return .0016 * (1. - side * side * side) * (.55 + .45 * sqrt(max(0., 1. - strand * strand))) + .0010 * f;
}

void surface(inout Surface s, SurfaceInput i) {
    vec2 m = i.color.xy; float high = i.color.z, part = floor(i.color.w / 4. + .001), bend = i.color.w - part * 4.;
    float open = clamp(i.uv.x, 0., 1.), paint = clamp(i.uv.y, 0., 1.); bool hair = look.x > 1.5, straw = look.x > .5 && !hair;
    vec3 n = normalize(i.normal); if (dot(n, i.view) < 0.) n = -n; float up = n.y;
    vec3 wx = dFdx(i.position), wy = dFdy(i.position); vec2 mx = dFdx(m), my = dFdy(m); float pixel = max(length(mx), length(my));
    vec3 q = vec3(m, part * 3.7); float tip = 0.;
    if (hair) {
        // Fibres lie side by side, wander, stick together and end one after the other.
        // From afar several fibres make one, so that none is finer than a pixel.
        tip = clamp(m.y, 0., 1.); float many = exp2(ceil(max(0., log2(max(abs(mx.x), abs(my.x)) * span.x * 48.)))), x = (m.x * span.x * 32. + 2.2 * noise2(vec2(m.x * 90., tip * 3. + part)) * tip) / many, cell = floor(x), f = fract(x) - .5, own = hash31(vec3(cell, part, 3.)), ends = look.x > 2.5 ? .25 + .75 * own : .10 + .90 * own * own * own;
        if (tip > ends || abs(f) > .5 * (1. - .75 * smoothstep(.35, 1., tip / ends)) + .5 * (1. - smoothstep(.0, look.x > 2.5 ? .25 : .06, tip))) discard;
        q = vec3(m.x, tip * .05, part * 3.7); vec3 color = thread.rgb * (.70 + .60 * own) * (.70 + .45 * tip) * (.8 + .4 * noise3(vec3(cell, tip * 9., part)));
        float stain = smoothstep(.36, .62, paint * .95 + .42 * (noise3(vec3(m.x * 40., tip, part)) - .5)); color = mix(color, dirt.rgb, dirt.a * clamp(.55 * (1. - open) + .5 * (1. - tip) * (own - .3) + .5 * smoothstep(.75, .05, high), 0., 1.)); color = mix(color, blood.rgb, blood.a * stain);
        float white = look.y * smoothstep(.5, .9, up * .8 + .6 * (own - .5) + .3 * tip) * smoothstep(.45, .85, open) * smoothstep(1.0, 1.4, high); color = mix(color, vec3(.60, .65, .72), white);
        s.baseColor = color; s.alpha = 1.; s.metallic = 0.; s.roughness = .72; s.occlusion = mix(1., open, .95); s.translucency = thread.rgb * .45 * (1. - stain);
        vec3 across = cross(wy, n) * mx.x + cross(n, wx) * my.x; s.normal = normalize(n + normalize(across * sign(dot(wx, cross(wy, n))) + 1e-9) * f * 1.1); ashes(s, 1. - i.instance.w, q); return;
    }
    vec2 yarn = m + .0045 * (vec2(noise3(q * 13.), noise3(q * 13. + 5.3)) - .5) + .0012 * (vec2(noise3(q * 70.), noise3(q * 70. + 5.3)) - .5);
    vec4 w = texture(weave, yarn * span.x + part * vec2(.37, .73)), g = texture(weave, m * 2.3 + part * vec2(.17, .43));
    float broad = cloud(q * 7.), fine = cloud(q * 60.);
    float ridge = clamp((bend - .53) * 5., 0., 1.), fold = clamp((.48 - bend) * 5., 0., 1.);
    float strand = noise3(vec3(yarn.x * span.x * 32., yarn.y * 7., part)) + noise3(vec3(yarn.x * 7., yarn.y * span.x * 32., part + 9.)), plait = straw ? braid(m) : 0.;

    vec3 color = thread.rgb * (straw ? .45 + 480. * plait : .80 + .36 * w.b) * (1. - span.w * .5 + span.w * .5 * strand) * (.72 + .56 * broad);
    // Dirt climbs from the hem, sits in the folds and rubs off the ridges.
    float foul = clamp(.95 * (1. - open) + .5 * fold - .35 * ridge + .85 * (g.a - .5) + .85 * smoothstep(.75, .05, high) + .55 * (broad - .5), 0., 1.);
    color = mix(color, dirt.rgb * (.7 + .6 * fine), dirt.a * smoothstep(.12, .95, foul));
    color *= mix(1., .62, (1. - w.b) * (straw ? 0. : .6));
    // Water dried in rings, and sweat.
    float ring = abs(cloud(q * 4.6 + 11.) - .5); color *= 1. - .22 * smoothstep(.030, .0, ring) * (1. - fold);
    float stain = smoothstep(.36, .62, paint * .95 + .42 * (broad - .5) + .20 * (g.a - .5) + .10 * (fine - .5)), rim = stain * (1. - smoothstep(.6, 1., stain));
    color = mix(color, blood.rgb * (.6 + .8 * fine), blood.a * stain); color = mix(color, blood.rgb * .4, .5 * rim);
    float rough = thread.w - .18 * stain * blood.a;
    // Loose fibre catches the light at the edge of the form.
    float edge = pow(1. - clamp(dot(n, i.view), 0., 1.), 3.); color += thread.rgb * edge * span.z * open * (1. - .7 * stain) * .6;

    vec2 slope = ((w.xy * 2. - 1.) * 1.3 + .5 * vec2(noise3(q * 260.) - .5, noise3(q * 260. + 9.) - .5)) * .42 * span.y; float e = .0018;
    if (straw) slope = vec2(braid(m + vec2(.0005, 0.)) - plait, braid(m + vec2(0., .0005)) - plait) / .0005 * smoothstep(.0050, .0015, pixel);
    if (look.w > 0.) { float c = crease(q); slope += clamp(look.w * vec2(crease(q + vec3(e, 0., 0.)) - c, crease(q + vec3(0., e, 0.)) - c) / e, -.75, .75) * smoothstep(.016, .004, pixel); color *= 1. - look.w * .30 * smoothstep(.0030, .0, c); }
    // Where it is worn through, the threads part and show what is under them.
    if (look.z > 0.) {
        float gone = cloud(q * vec3(15., 11., 1.) + 21.) + .16 * (fine - .5) + .10 * ridge - (straw ? 0. : .16 * w.b * smoothstep(.004, .0008, pixel)), hole = smoothstep(1. - look.z, 1.015 - look.z, gone), thin = smoothstep(.90 - look.z, 1. - look.z, gone);
        color *= 1. - .35 * thin; color = mix(color, vec3(.030, .018, .015), hole * .94); slope *= 1. - .8 * hole; open *= 1. - .75 * hole;
    }
    // Snow settles on whatever looks up, and holds on to the rough of the cloth.
    float white = look.y * smoothstep(.56, .80, up * .72 + 1.1 * (cloud(q * 9. + 31.) - .5) + .35 * (fine - .5) - .20 * fold) * smoothstep(.40, .80, open) * smoothstep(1.0, 1.4, high);
    color = mix(color, vec3(.60, .65, .72) * (.9 + .2 * fine), white); rough = mix(rough, .78, white); slope *= 1. - .85 * white;
    s.baseColor = color; s.alpha = 1.; s.metallic = 0.; s.roughness = clamp(rough, .3, 1.); s.occlusion = mix(1., open, .95); s.translucency = thread.rgb * .45 * (1. - stain) * (1. - white);

    vec3 r1 = cross(wy, n), r2 = cross(n, wx); float det = dot(wx, r1);
    vec3 lift = (r1 * dot(slope, mx) + r2 * dot(slope, my)) * sign(det) / max(abs(det), 1e-14);
    float steep = length(lift); lift *= min(1., .9 / max(steep, 1e-6)); s.normal = normalize(n - lift);
    ashes(s, 1. - i.instance.w, vec3(m, part * 3.7));
}
