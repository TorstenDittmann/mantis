// The surface of the sea or, with RIVER, of a river, from above and from below. What lies beneath comes from the
// opaque world behind it. The engine adds the reflection, the sun and the haze.

// White water where coverage is high. The pattern holds an even spread of values, so coverage is the drawn share.
float foamAt(vec2 p, float coverage, float seconds) {
    if (coverage <= .01) return 0.;
    vec2 swirl = (texture(grain, p * .07 + seconds * .01).rg - .5) * .5;
    float pattern = .55 * texture(grain, p * .31 + swirl).b + .45 * texture(grain, vec2(-p.y, p.x) * .83 - swirl).b;
    return smoothstep(1. - coverage, 1.25 - coverage * .9, pattern + .12) * smoothstep(.01, .15, coverage);
}

// A painted surface is covered by dabs, wider than long. Each has one slope, one tone and one share of foam. See WaterLook.Painted.
bool painted() { return finish.y > 1.5; }
struct Dab { vec2 middle; float one, two, over; };
Dab dabOf(vec2 p, float size) {
    Dab r = Dab(p, .5, .5, -1.);
    vec2 cells = vec2(1.7, .8) * size, c = floor(p / cells - .5);
    for (int y = 0; y < 2; y++) for (int x = 0; x < 2; x++) {
        vec2 cell = c + vec2(float(x), float(y));
        float a = hash21(cell + 3.7), b = hash21(cell * 1.7 + 91.3), order = hash21(cell + 517.1);
        vec2 m = (cell + .5 + (vec2(a, b) - .5) * .5) * cells, d = (p - m) / cells;
        // The ends run out in bristles.
        float end = .80 - .22 * noise2(vec2(d.y * 7. + a * 40., b * 20.)) - .5 * d.y * d.y;
        if (abs(d.y) < .70 && abs(d.x) < end && order > r.over) r = Dab(m, a, b, order);
    }
    return r;
}
// Dabs are about as large on the picture wherever they lie: their size doubles with the distance, dab by dab.
Dab paintAt(vec2 p, float size) {
    float steps = log2(size), whole = floor(steps);
    Dab r = dabOf(p, exp2(whole + 1.));
    if (r.one > (steps - whole) * 1.1 || r.over < 0.) { r = dabOf(p + 7.3, exp2(whole)); r.middle -= 7.3; }
    return r;
}

vec2 slopeAt(vec2 uv) { return texture(grain, uv).rg * 2. - 1.; }

void surface(inout Surface s, SurfaceInput i) {
    vec3 p = i.position, ray = -i.view, absorb = emissionNormal.rgb;
    float seconds = i.time + crest.w, dist = distance(p, camera.xyz);
    // The side of the triangle that faces the camera, whatever the shading normal says.
    vec3 face = cross(dFdx(p), dFdy(p));
    face *= sign(face.y);
    bool above = dot(face, i.view) > 0.;
    float footprint = dist * .0011 / max(abs(ray.y), .06);

#ifndef MATERIAL_RIVER
    float swell = max(seaway.w, 0.);
    // A lake that pours over a lip ends there. See lipCut in waves.glsl.
    if (lipCut(p.xz)) discard;
    // Ground hides the water beyond a shore. A lake in the hills has to end there by itself, see WaterBed.Basin.
    float rest = crest.z - bedHeight(p.xz);
    if (rest < -.5 - 3. * swell) discard;
#endif
    vec3 n;
    vec2 small, fine = vec2(0.);
    float rough = .045, white, blur = 0., level;
    float near = 1. / (1. + footprint * 1.5);
    // How far the middle of the dab lies from the pixel, and its two dice.
    vec2 off = vec2(0.);
    Dab dab = Dab(vec2(0.), .5, .5, 0.);
    float broad = dist * clamp(.0105 / max(abs(ray.y), .01), .038, .065);
#ifdef MATERIAL_RIVER
    // Two copies of the pattern flow for a while and swap while the other is invisible.
    vec2 flow = i.color.xy;
    float speed = length(flow), t = seconds * .55 + noise2(p.xz * .3) * .5;
    float one = fract(t), two = fract(t + .5), share = abs(one * 2. - 1.);
    vec2 a = p.xz - flow * one * 1.8, b = p.xz - flow * two * 1.8 + 7.3;
    small = vec2(0.);
    if (!painted()) small = mix(slopeAt(a * .37) + .7 * slopeAt(a.yx * 1.13), slopeAt(b * .37) + .7 * slopeAt(b.yx * 1.13), share);
    small *= .06 + .11 * min(speed, 3.) + .35 * i.color.z;
    n = i.normal;
    level = p.y;
    float churn = mix(foamAt(a, i.color.z * .75, 0.), foamAt(b, i.color.z * .75, 0.), share);
    // Streaks that the current draws out.
    vec2 along = speed > .01 ? flow / speed : vec2(1., 0.);
    vec2 streak = vec2(dot(p.xz, along) * .09 - seconds * speed * .09, dot(p.xz, vec2(-along.y, along.x)) * .8);
    white = max(churn, smoothstep(.6, 1., texture(grain, streak).b) * smoothstep(1., 3., speed) * .22);
#else
    // Painted water looks at the waves only once, in the middle of its dab.
    Sea sea;
    level = crest.z;
    vec2 wind = seaway.w > 0. ? seaway.xy * seconds : vec2(0.);
    float strength = clamp(swell * 1.4 + .15, .15, .8);
    small = vec2(0.);
    if (!painted()) {
        sea = waves(i.color.xy, seconds, max(footprint, .02));
        small = slopeAt(p.xz * .21 + wind * .06) + slopeAt(p.zx * .57 - wind.yx * .11) + .6 * slopeAt(p.xz * 1.63 + wind * .23);
        small *= .16 * strength;
        // Gusts roughen the water in patches. The ripples fade before they are smaller than a pixel. See WaterLook.Ripple.
        float fresh = (1. - baseFactor.a) * (1. - smoothstep(.012, .07, footprint));
        if (fresh > 0.) {
            vec2 go = seaway.w > 0. ? seaway.xy : vec2(1., 0.), across = vec2(-go.y, go.x), q = vec2(dot(p.xz, go), dot(p.xz, across));
            float gust = smoothstep(.25, .75, noise2(q * vec2(.11, .19) - vec2(seconds * .16, 0.)));
            // Crests lie across the wind, so the pattern is stretched that way.
            vec2 ripples = slopeAt(q * vec2(.95, .55) - vec2(seconds * .34, 0.)) + .8 * slopeAt(q * vec2(2.7, 1.6) + vec2(-seconds * .62, .3)) + .55 * slopeAt(q.yx * vec2(5.1, 6.3) + vec2(0., -seconds * .9));
            fine = (go * ripples.x * 1.3 + across * ripples.y * .7) * fresh * mix(.13, .30, gust);
            small += fine;
        }
    }
#endif
    if (painted()) {
        vec2 drift = vec2(0.);
#ifdef MATERIAL_RIVER
        // The dabs go with the water, and are drawn out along it.
        vec2 lead = speed > .01 ? flow / speed : vec2(1., 0.), from = p.xz;
        bool late = hash21(floor(p.xz * 2.)) > share;
        drift = flow * (late ? one : two) * 1.8 + (late ? vec2(0.) : vec2(-7.3));
#else
        vec2 lead = seaway.w > 0. ? vec2(-seaway.y, seaway.x) : vec2(1., 0.), from = i.color.xy;
        if (seaway.w > 0.) drift = seaway.xy * seconds * .10;
#endif
        vec2 q = from - drift;
        dab = paintAt(vec2(dot(q, lead), dot(q, vec2(-lead.y, lead.x))), broad);
        off = lead * dab.middle.x + vec2(-lead.y, lead.x) * dab.middle.y - q;
        off *= min(1., 40. / max(length(off), 1e-3));
#ifdef MATERIAL_RIVER
        small = (vec2(dab.one, dab.two) - .5) * (.16 + .14 * min(speed, 2.) + .5 * i.color.z);
#else
        sea = waves(from + off, seconds, max(footprint, .02));
        // Gusts lie on the water as darker, rougher patches.
        float gusty = smoothstep(.35, .70, noise2((from + off) * .045 + seconds * .02));
        small = (vec2(dab.one, dab.two) - .5) * mix(.055, .17, gusty) * (.6 + strength);
#endif
        rough = .10;
    }
#ifndef MATERIAL_RIVER
    n = seaNormal(sea);
    blur = sea.blur;
    // Crests turn white where the sideways motion squeezes the surface.
    float squeeze = sea.stretch.x * sea.stretch.z - sea.stretch.y * sea.stretch.y;
    white = foamAt(p.xz + off - wind * .1, smoothstep(.62, .12, squeeze) * smoothstep(.15, .5, swell * crest.x) * near, seconds);
#endif
    vec4 rings = rippleAt(p.xz + off, i.instance);
    small -= rings.xy;
    white = max(white, foamAt(p.xz, rings.z * .72, seconds));
    n = normalize(n + vec3(small.x, 0., small.y) * near);
    blur += dot(small, small) * (1. - near) * .3;
    rough = sqrt(sqrt(rough * rough * rough * rough + min(blur, .25) * .35));

    // What the pixel shows without the bend of the surface.
    vec3 hit = sceneAt(i.screen, ray);
    float reach = distance(hit, camera.xyz) - dist;

    if (!above) {
        // From below: a bright window overhead shows the world above, and a mirror of the dark water surrounds it.
        n = -n;
        if (dot(n, i.view) < .02) n = normalize(n + i.view * (.02 - dot(n, i.view)));
        vec3 through = refract(ray, n, 1.33);
        float open = dot(through, through) > .5 ? 1. : 0.;
        float c = open > 0. ? abs(dot(through, n)) : 0.;
        float mirror = open > 0. ? .02 + .98 * pow(1. - c, 5.) : 1.;
        // The mirror shows the ground below, through as much water again.
        vec3 bounce = reflect(ray, n);
        bounce.y = min(bounce.y, -.04);
#ifdef MATERIAL_RIVER
        float fall = 1.5;
#else
        float fall = finish.x > 0. ? max(rest, .2) : 50.;
#endif
        float down = fall / -bounce.y;
        vec3 clear = exp(-(absorb + finish.w) * min(down, 60.));
        vec3 deep = .3 * mediumLight() * exp(-absorb * fall) * causticAt(p + bounce * min(down, 60.), level, seconds, 2. * (dist + down)) * clear
            + mediumColor(0., bounce, 12.) * (1. - clear) * 1.25;
        vec3 outside = sceneColor(clamp(i.screen + n.xz * .12, .002, .998));
        vec3 light = mix(outside, deep, mirror);
        light = mix(light, mediumLight() * .5, white * .6);
        float start = max(level - camera.y, 0.);
        vec3 left = exp(-(absorb + finish.w) * dist);
        s.emissive = withoutHaze(light * left + mediumColor(start, ray, dist) * (1. - left), dist, ray, p.y);
        s.baseColor = vec3(0.);
        s.roughness = 1.;
        s.occlusion = 0.;
        s.normal = n;
        // Far away only the water itself is left, which the view from below has already drawn.
        s.alpha = smoothstep(.01, .12, max(left.x, max(left.y, left.z)));
        return;
    }

    if (dot(n, i.view) < .02) n = normalize(n + i.view * (.02 - dot(n, i.view)));
    // Bend the view of what lies below, unless something in front of the water is there.
    // Ripples are too small to shift it far.
    vec2 bend = (n.xz - fine * near * .75) * clamp(reach, 0., 1.5) * .22 / max(dist * .35, 1.);
    vec2 uv = clamp(i.screen + bend, .002, .998);
    if (sceneDistance(uv) < dist) uv = i.screen;
    vec3 below = sceneAt(uv, ray);
    float path = max(distance(below, camera.xyz) - dist, 0.);
    float shallow = max(p.y - hit.y, 0.);

    // Foam at the shore and around whatever stands in the water. Lines run up a beach with the waves.
    float shore = smoothstep(.22, .0, shallow) * .5;
#ifndef MATERIAL_RIVER
    if (finish.x > 0. && seaway.w > 0.) {
        float beach = smoothstep(2.4 * seaway.w + .5, .1, rest);
        float line = sin(6.2831853 * (rest / (seaway.w * 1.6 + .2) + seconds * .16) + 2.5 * noise2(p.xz * .22));
        shore = max(shore, beach * (.12 + .75 * smoothstep(.35, 1., line)));
    }
#endif
    if (painted()) {
        // Foam is laid on in dabs of its own, smaller ones, with hard edges.
        Dab dot_ = paintAt(p.xz * vec2(1., 1.3), broad * .45);
        vec2 at = dot_.middle / vec2(1., 1.3);
        white = max(white, foamAt(at, clamp(shore * 1.25, 0., 1.), seconds));
        white = smoothstep(.30, .42, white + .12 * (dot_.one - .5)) * (.82 + .18 * dot_.two);
    } else white = max(white, foamAt(p.xz + small * .3, clamp(shore, 0., 1.), seconds));
    white = clamp(white * (painted() ? finish.y - 2. : finish.y), 0., 1.);

    vec3 left = exp(-(absorb + finish.w) * path);
    float solid = 1. - dot(left, vec3(1. / 3.));
    float facing = clamp(dot(n, i.view), 0., 1.), mirror = .02 + .98 * pow(1. - facing, 5.);
    vec3 ground = withoutHaze(sceneColor(uv), dist, ray, p.y) * causticAt(below, level, seconds, dist + path) * left;
    // Thin crests glow when the sun stands behind them.
    vec3 glow = vec3(0.);
#ifndef MATERIAL_RIVER
    float behind = pow(max(dot(ray, unitOr(vec3(sun.x, 0., sun.z), vec3(0.))), 0.), 4.);
    glow = baseFactor.rgb * skyLight[0].rgb * behind * clamp(i.color.z / max(swell * 2., .05), 0., 1.) * 1.6;
#endif
    s.emissive = (ground + glow * solid) * (1. - mirror) * (1. - white);
    if (localLights[0].y < 0.) {
        // Without an environment the sky is as bright as the haze, and darker overhead.
        vec3 up = reflect(ray, n);
        s.emissive += mirror * (1. - white) * srgbToLinear(hazeColor(max(dot(up, sun.xyz), 0.))) * mix(1., .55, clamp(up.y, 0., 1.));
    }
    // The engine lights this part like a matte surface, which is how cloudy water looks from above.
    s.baseColor = mix(baseFactor.rgb * (1. - left), vec3(.62, .67, .69), white);
    s.normal = normalize(mix(n, vec3(0., 1., 0.), white * .5));
    s.roughness = mix(rough, .75, white);
    if (painted()) {
        // Two colours that lie beside each other, a deep one and a lighter, greener one.
        // Dabs of one colour lie together: on one side of the waves, and in patches where there are none.
        vec2 spot = p.xz + off;
#ifdef MATERIAL_RIVER
        float side = 0., lifted = 0., swell = 0.;
#else
        float side = -dot(n.xz, seaway.xy) * step(0., seaway.w), lifted = swell > 0. ? sea.offset.y / (swell * 2.) : 0.;
#endif
        float patch_ = .55 * noise2(spot * .31 + seconds * .03) + .45 * noise2(spot * .085 - seconds * .015);
        float light = smoothstep(.44, .56, patch_ + .30 * (dab.two - .5) + min(swell * 5., 1.) * (3.2 * side + .30 * lifted));
        vec3 tone = mix(vec3(.70, .84, 1.10), vec3(1.12, 1.14, 1.02), light);
        s.baseColor = mix(s.baseColor * tone + solid * mix(vec3(.004, .012, .040), vec3(.014, .050, .058), light), s.baseColor, white);
        s.emissive *= mix(tone, vec3(1.), white);
        // And the light: few dabs, on the tops, in the colour of the sky.
        float top = smoothstep(.88, .96, dab.one) * light * smoothstep(.40, .62, patch_ + .35 * lifted) * (1. - white) * near * smoothstep(.45, .12, abs(ray.y));
        s.emissive += top * skyLight[0].rgb * .10;
#ifndef MATERIAL_RIVER
        // Under a low sun or moon one band of light runs from the horizon to the eye, laid in few long strokes.
        vec2 toward = unitOr(vec3(sun.x, 0., sun.z), vec3(1., 0., 0.)).xz, beside = vec2(-toward.y, toward.x), here = p.xz - camera.xz;
        float low = smoothstep(.70, .35, sun.y) * step(.01, sun.y), ahead = dot(here, toward);
        // Water without waves has no crests that break the band, so a few strokes of it lie everywhere and come and go.
        bool still = seaway.w <= 0.;
        if (low > 0. && (still || ahead > 0. && abs(dot(here, beside)) < .34 * ahead)) {
            const float thin = 2.1;
            Dab line = paintAt(vec2(dot(p.xz, beside), dot(p.xz, toward) * thin), broad * 1.7);
            vec2 at = vec2(line.middle.x - dot(camera.xz, beside), line.middle.y / thin - dot(camera.xz, toward));
            float band = at.y > 0. ? smoothstep(.24, .02, abs(at.x) / max(at.y, .5)) : 0.;
            if (still) band = max(band, .34 * smoothstep(-.25, .75, at.y / max(length(at), .5)) * smoothstep(.42, .72, noise2(line.middle * vec2(.35, .55) + seconds * .22)));
            s.emissive += step(line.one, band * .78) * (.45 + .55 * band) * (.6 + .6 * line.two) * low * (1. - white) * skyLight[0].rgb * .40;
        }
#endif
    }
    s.metallic = 0.;
    s.occlusion = 1.;
#ifndef MATERIAL_RIVER
    if (painted() && seaway.w <= 0.) {
        // Under a low sun or moon a painter shows what stands around still water in it, far more than a real pond does from above.
        float shown = (1. - white) * near * smoothstep(.62, .35, sun.y);
        s.emissive += s.baseColor * mediumLight() * shown * .92;
        s.baseColor = mix(s.baseColor, vec3(.04 + .40 * (1. - facing)), shown);
        s.metallic = .92 * shown;
    }
#endif
    // The last centimetres thin out, so the waterline has no hard edge.
    s.alpha = smoothstep(0., mix(.02, .06, baseFactor.a), max(shallow, path * .3));
    // From under water, a ray can leave through one wave and meet the top of the next. Little of that is left far away.
    if (camera.y < level - max(seaway.w, 0.)) s.alpha *= exp(-(absorb.z + finish.w) * dist * 2.);
#ifdef MATERIAL_RIVER
    // A river ends under the sea.
    s.alpha *= smoothstep(-.03, .2, p.y - crest.z);
#endif
}
