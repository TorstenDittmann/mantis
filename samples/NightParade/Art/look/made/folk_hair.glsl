// Noise that is finer than about a hundredth of the picture is left out, so that surfaces keep their large shapes and lose their grain.
float soften(vec2 p) { vec2 w = fwidth(p); return mix(noise2(p), .5, smoothstep(.02, .09, max(w.x, w.y))); }
#define softly(t, u) textureGrad(t, u, dFdx(u) * 14., dFdy(u) * 14.)
// Single hairs. Red is a number for the hair, and along runs from the root to the tip. She has gone grey one hair at a time.
#ifdef MATERIAL_LOCK
float hash1(float n) { return fract(sin(n * 91.3458) * 47453.5453); }
float wide_(float x) { return 1. - smoothstep(.25, .9, length(vec2(dFdx(x), dFdy(x))) * 34.); }
#endif
void detailed(inout Surface s, SurfaceInput i) {
    float one = i.color.r, along = i.uv.y;
#ifdef MATERIAL_LOCK
    // The cap below the locks: dark, dull, and closed.
    if (i.color.b > .5) {
        s.baseColor = tone.rgb * .26;
        s.roughness = .95;
        s.occlusion = .35;
        s.specular = 0.;
        return;
    }
    // A lock of many hairs. They cross a little on their way, and each has a round side to the light.
    const float Hairs = 34.;
    float lock_ = one * 311., x = i.uv.x + .035 * sin(along * 9. + lock_) * along + .012 * sin(along * 31. + lock_ * 3.);
    float cell = floor(x * Hairs), mine = hash1(cell + lock_), at = fract(x * Hairs) * 2. - 1.;
    // The edge is ragged, the end thins out, and at the root the first hairs come one by one.
    float edge = min(i.uv.x, 1. - i.uv.x) * 2.;
    float full = smoothstep(.0, .55, edge + .25 * (mine - .5)) * smoothstep(1.02, .86, along + .12 * mine) * smoothstep(-.01, .035, along - .03 * mine);
    // A veil is a few hairs with nothing between them.
    bool veil = i.color.b > .1; float calm = step(.02, i.color.b);
    // Across a room a hair is thinner than a dot of the picture, so there a lock is one calm piece.
    float fine = 1. - smoothstep(.22, .75, length(vec2(dFdx(x), dFdy(x))) * Hairs);
    // Where no hair is painted one looks at the dark below. A hole would not do: the first pass for depth does not know it, and the sky would shine through.
    float gap = smoothstep(-.02, .10, mix(.40, mine * .92 + .06 * abs(at), fine) - full);
    s.alpha = 1.;
    if (veil) s.alpha = smoothstep(.30, .55, mine) * mix(.45, smoothstep(.85, .45, abs(at)), wide_(x)) * smoothstep(.0, .30, edge) * smoothstep(1., .80, along + .15 * hash1(cell * 5.3 + lock_)) * smoothstep(.0, .12, along - .12 * hash1(cell * 7.7 + lock_));
    if (veil) gap = 0.;
    float plate = fract(one * 5.3);
    one = fract(mine * 7.31 + one);
    vec3 a = dFdx(i.position), b = dFdy(i.position);
    vec2 c0 = dFdx(i.uv), d0 = dFdy(i.uv);
    vec3 across = cross(b, i.normal) * c0.x + cross(i.normal, a) * d0.x;
    float wide = 1. - smoothstep(.25, .9, length(vec2(c0.x, d0.x)) * Hairs);
    vec3 n = dot(i.normal, cameraPosition() - i.position) < 0. ? -i.normal : i.normal;
    float hand = dot(a, cross(b, i.normal)) < 0. ? -1. : 1.;
    s.normal = normalize(n + hand * normalize(across + 1e-12) * (at * .55 * wide * fine + .25 * fine * (hash1(cell * 1.7 + lock_) - .5)));
#endif
    // From a few steps on a head of hair is one shape with one light on it, and no lock is seen for itself.
    float whole = smoothstep(1.2, 3.6, distance(i.position, cameraPosition()));
    float own = mix(.58, 1.05, fract(one * 7.7));
#ifdef MATERIAL_LOCK
    // Where single hairs are finer than the picture one sees their mean, and never a lock in one colour of its own.
    own = mix(.80 + .10 * (plate - .5), own, fine);
#endif
    // Dark at the root, brown along its body.
    vec3 c = tone.rgb * vec3(1.30, .94, .66) * mix(own, .72, .85 * whole) * mix(.42, 1., smoothstep(.0, .30, along));
    // Grey comes in bands, thicker at the temples, and no hair is all the way white or black.
    float old = smoothstep(.95, 1.25, fract(one * 57.3) * .75 + i.color.g * .55 + grey.w - .1) * .9;
    float mean = .62 * smoothstep(.55, 1.6, i.color.g * .55 + grey.w + .5);
#ifdef MATERIAL_LOCK
    old = mix(mean * (.66 + .34 * plate), old, .85 * fine);
#endif
    old = mix(old, mean, .7 * whole);
    old *= mix(1., .45, smoothstep(.1, .8, along) * step(.5, fract(one * 13.1)));
    c = mix(c, grey.rgb * vec3(1.16, 1.0, .80) * mix(.7, 1.25, fract(one * 31.1)), old); // the sky alone makes grey hair blue enough
    s.baseColor = c;
    s.roughness = tone.w + .1 * old;
#ifdef MATERIAL_LOCK
    // Between the hairs it is dark.
    s.baseColor *= mix(.75, 1. - .45 * at * at, wide);
    s.baseColor *= mix(.62, 1., fine);
    s.occlusion = mix(.6, mix(.55, 1., mine), fine);
    // The edge of a lock lies under its neighbour, and no sky shines there.
    // And each lock is three thin ones, that cross a little.
    float third = fract(i.uv.x * 3. + .22 * sin(along * 7. + lock_) + .1 * sin(along * 17. + lock_ * 2.));
    float rim = .6 * max(.55 * smoothstep(.60, 1., abs(third * 2. - 1.)), .35 * smoothstep(.70, 1., abs(i.uv.x * 2. - 1.)));
    rim *= 1. - .85 * whole; gap *= 1. - .8 * whole;
    rim *= 1. - .75 * calm; gap *= 1. - .6 * calm;
    if (veil) { rim = 0.; s.occlusion = .85; s.specular *= .7; s.baseColor *= 1.0 * mix(.75, 1.25, hash1(cell * 2.3 + lock_)); }
    else s.baseColor *= 1. + .25 * calm;
    s.occlusion *= 1. - .55 * rim;
    s.baseColor *= 1. - .35 * rim;
    // Many hairs at many angles leave little of the white that one hair would throw back.
    s.specular = mix(.20, .34, fine) * (1. - rim);
    s.roughness = min(1., s.roughness + .12 + .22 * (1. - fine) + .25 * rim);
    // Black hair has a band of cold light round the crown.
    // It lies across the hairs where they turn from the eye to the light above, and so it wanders along them when the head turns.
    vec3 way = cross(b, i.normal) * c0.y + cross(i.normal, a) * d0.y, up = normalize(normalize(cameraPosition() - i.position) + vec3(.25, 1.1, .1));
    float lies = dot(normalize(way + 1e-12), up) + .07 * sin(lock_ * 2.) + .05 * (third - .5);
    float black = 1. - smoothstep(.03, .10, tone.g);
    s.baseColor += mix(vec3(.030, .027, .024), vec3(.044, .030, .020), black) * exp(-lies * lies * 26.) * (1. - rim) * mix(1., .6, whole);
    s.baseColor *= 1. - .72 * gap;
    s.occlusion *= 1. - .6 * gap;
    s.specular *= 1. - gap;
#endif
}

// The last word on every surface.
void surface(inout Surface s, SurfaceInput i) {
    vec3 shape = normalize(i.normal);
    detailed(s, i);
    if (dot(s.normal, s.normal) > 0.) s.normal = normalize(mix(shape, normalize(s.normal), .35));
    s.roughness = mix(s.roughness, max(s.roughness, .72), 1. - s.metallic);
    s.specular *= .5;
    float l = dot(s.baseColor, vec3(.3, .55, .15));
    s.baseColor = clamp(mix(vec3(l), s.baseColor, 1.18), 0., 1.);
}
