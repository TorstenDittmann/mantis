// Smoke, fire and dust puffs of Mantis.Rendering.ParticleEmitter, drawn as balls of noisy gas rather than flat discs.
// Each pixel finds how much of the ball lies in front of the opaque world, wears the ball away with noise as it ages,
// and lets the engine light what is left. See docs/fire-and-smoke.md.
//
// i.data: spawn seconds, lifetime, seed and heat at ages 0, 1/3, 2/3 and 1 packed as four 6-bit numbers.
// In a PuffField the last number is one heat, plus 64 times the code of the height over the width, 0 for a ball.
// Material factors: metallic is the erosion, roughness the translucency, emissive the light of the hottest gas.
// drift.z: in a PuffField how much the gas looks painted, below zero. drift.w: noise cells across a puff. billow: xyz the slope of tileable noise, w its value.

float puffHeat(float code, float t) {
    uint bits = uint(code);
    vec4 keys = vec4(uvec4(bits, bits >> 6u, bits >> 12u, bits >> 18u) & uvec4(63u)) / 63.;
    return mix(mix(mix(keys.x, keys.y, clamp(t * 3., 0., 1.)), keys.z, clamp(t * 3. - 1., 0., 1.)), keys.w,
        clamp(t * 3. - 2., 0., 1.));
}

float puffSize(vec4 keys, float t) {
    return mix(mix(mix(keys.x, keys.y, clamp(t * 3., 0., 1.)), keys.z, clamp(t * 3. - 1., 0., 1.)), keys.w,
        clamp(t * 3. - 2., 0., 1.));
}

void surface(inout Surface s, SurfaceInput i) {
    float erosion = s.metallic, translucency = s.roughness, opacity = i.color.a;
    vec3 glow = s.emissive, color = opacity > 1e-5 ? clamp(i.color.rgb / opacity, 0., 1.) : vec3(0.);
    s.alpha = 0.;
    s.metallic = 0.;
    s.roughness = 1.;
    s.emissive = vec3(0.);
    vec2 o = vec2(i.uv.x * 2. - 1., 1. - i.uv.y * 2.);
    float r2 = dot(o, o);
    if (r2 >= 1. || opacity <= 0.) return;
    float z = sqrt(1. - r2);
    float age = i.time - i.data.x, t = clamp(age / max(i.data.y, 1e-4), 0., 1.), seed = i.data.z;

    // The ball's frame: v toward the eye, then the quad's right and up, recovered from the rounded vertex normal.
    vec3 v = i.view;
    vec3 radial = i.normal - v * dot(i.normal, v);
    float slope = length(radial), r = sqrt(r2);
    radial = slope > 1e-5 ? radial / slope : normalize(cross(v, vec3(.31, .9, .3)));
    vec3 around = cross(radial, v);
    vec2 turn = r > 1e-5 ? o / r : vec2(1., 0.);
    vec3 right = radial * turn.x - around * turn.y, up = radial * turn.y + around * turn.x;

    // Two samples of tileable noise on the front of the ball. The gas rolls outward and boils as it ages.
    float spin = seed * 6.2832, c = cos(spin), k = sin(spin);
    // Lumps of a flat or tall puff are as large as in a ball that fits inside it, not drawn out with it.
    vec2 w = o;
    if (drift.y < 0. && i.data.w >= 64.) {
        float high = exp2(floor(i.data.w / 64.) / 512. - 4.), steep = v.y * v.y;
        w *= vec2(1., sqrt(high * high * (1. - steep) + steep)) / min(high, 1.);
    }
    vec3 q = vec3(c * w.x - k * w.y, k * w.x + c * w.y, z * .7) * drift.w * .125;
    vec3 shift = vec3(seed * 7.31, seed * 3.77, seed * 5.13 + age * .06);
    vec4 coarse = textureLod(billow, q * (1. - .25 * t) + shift, 0.);
    // Painted gas has large lumps only.
    float painted = max(-drift.z, 0.), noise = coarse.w;
    vec3 bump = (coarse.xyz - .5) * 1.6;
    if (painted < 1.) {
        vec4 fine = textureLod(billow, q * 2.7 + shift.zxy * 1.7 + (coarse.xyz - .5) * .12, 0.);
        noise = mix(coarse.w * .64 + fine.w * .36, noise, painted);
        bump = mix((coarse.xyz - .5) * 1.2 + (fine.xyz - .5) * .8, bump, painted);
    }
    bump.xy = vec2(c * bump.x + k * bump.y, c * bump.y - k * bump.x);

    // Thickness left at this pixel, from 0 at the ragged edge to about 1 through the middle.
    // A puff that stretches along its motion narrows toward its head, like a tongue of flame.
    float taper = clamp(drift.z * 4., 0., 1.) * smoothstep(-.6, 1., o.y) * .8;
    float body = z + (noise - .5) * 2.2 - .12 - erosion * t * 1.1 - taper;
    // The noise alone can reach the rim, where the ball has no thickness. Fade there, or the gas would end in a hard arc.
    float cover = smoothstep(0., .75, body) * smoothstep(0., .6, z);
    // Thin painted gas is a smaller patch, not a fainter one, and every patch ends in an edge.
    if (painted > 0.) {
        float left = z * 1.3 + (noise - .5) * 1.8 - .42 - erosion * t * .6 - .22 * (1. - opacity);
        cover = mix(cover, smoothstep(.02, .18, left) * smoothstep(0., .2, z), painted);
        opacity = mix(opacity, smoothstep(0., .08, opacity) * (.09 + opacity * (.55 + .36 * opacity * opacity)), painted);
    }
    // Only the part of the ball in front of the opaque world counts, so it sinks into walls and floors without a seam.
    float radius = .5 * max(i.instance.w * puffSize(grow, t), 1e-4);
    float range = distance(i.position, cameraPosition());
    float center = range + min(radius, range);
    float front = center - z * radius;
    cover *= clamp((sceneDistance(i.screen) - front) / (2. * z * radius), 0., 1.);
    s.alpha = opacity * cover;
    // The smoke of other puffs shades this one. See SmokeShadows.
    smokeBall = vec4(normalize(i.position - cameraPosition()) * (center - range), radius);

    vec3 n = normalize(right * o.x + up * o.y + v * z - (right * bump.x + up * bump.y + v * bump.z) * .9);
    // Sunlight that reaches this side through the gas, instead of a hard Lambert edge. Thin gas glows against the sun.
    vec3 l = sun.xyz;
    float day = dot(l, l);
    if (day > .5) {
        float facing = dot(n, l), density = mix(2.2, .7, translucency);
        float through = exp(-density * (1. - facing)) * mix(.62, 1., clamp(noise * 1.5, 0., 1.));
        float against = pow(clamp(-dot(v, l), 0., 1.), 6.);
        through = clamp(through + translucency * against * (1. - .8 * cover), .02, 1.);
        // Light, half light and shade, each a plane of its own.
        float tone = through * 3. + (noise - .5) * .8, plane = floor(tone);
        through = mix(through, clamp((plane + smoothstep(.40, .60, tone - plane)) / 3., .06, 1.), painted);
        vec3 side = n - l * facing;
        float across = dot(side, side);
        side = across > 1e-6 ? side * inversesqrt(across) : normalize(cross(l, vec3(.31, .2, .93)));
        // The engine's diffuse term is the cosine to the sun, so this normal hands it exactly that much light.
        n = l * through + side * sqrt(max(0., 1. - through * through));
    }
    // The underside of a painted lump is cool, also when no sun is out.
    float top = smoothstep(-.05, .10, dot(up * o.y + right * o.x, vec3(0., 1., 0.)) + (noise - .5) * 1.6);
    color *= mix(vec3(1.), mix(vec3(.70, .76, .90), vec3(1.), top), painted);
    s.normal = n;
    s.occlusion = mix(mix(.45, 1., clamp(noise * 1.4, 0., 1.)) * mix(1., .7, z * opacity), .85, painted);

    // Burning gas: hottest in the thick middle, through orange to dull red at the edges and in the gaps.
    float heat = drift.y < 0. ? mod(i.data.w, 64.) / 63. : puffHeat(i.data.w, t);
    float hot = clamp(heat * (.45 + .55 * z) + (noise - .5) * 1.5 * heat, 0., 1.);
    vec3 fire = vec3(pow(hot, 2.4), .32 * pow(hot, 3.6), .09 * pow(hot, 5.));
    s.emissive = glow * fire;
    s.baseColor = color * (1. - .85 * clamp(hot * 2., 0., 1.));
}
