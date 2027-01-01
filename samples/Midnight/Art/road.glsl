// Rough aggregate breaks through the puddle at the high points.
void surface(inout Surface s, SurfaceInput i) {
    vec2 p = i.position.xz;
    vec3 texel = texture(asphalt, p / 3.).rgb;
    vec3 rock = texture(relief, p / 3.).rgb;
    float water = noise2(p * .81) + .28 * noise2(p * 4.) + .12 * noise2(p * 22.);
    float pool = smoothstep(.32, .54, water - .25 * rock.z);
    vec2 slope = (rock.xy - .5) * mix(.38, .006, pool);
    // Capillary rings start in a different place and at a different time in each cell.
    vec2 cell = floor(p * 3.);
    float seed = hash21(cell);
    vec2 d = fract(p * 3.) - .25 - .5 * vec2(seed, hash21(cell + 19.));
    float t = fract(seed * 13. + i.time * 1.25);
    float r = length(d);
    float wave = (r - .31 * t) * 119.;
    slope += pool * .081 * sin(wave) * exp(-abs(wave) * .3) * (1. - t) * d / max(r, .001);
    float dash = step(abs(p.y - 5.9), .058) * step(.55, fract((p.x + .9) / 4.));
    s.baseColor = mix(texel * .36, vec3(.59, .36, .09), dash * rock.b) * (1. - .65 * pool);
    s.normal = normalize(vec3(slope.x, 1., slope.y));
    s.roughness = mix(.22 + .23 * rock.z, .045, pool);

    // Oil thins out from the center. Evaluate the spectral integral only in this patch.
    vec2 q = (p - vec2(-.85, 6.65)) / vec2(2.35, 1.);
    float edge = length(q) + .42 * (noise2(p * 1.7) - .5) + .15 * (noise2(p * 7.) - .5);
    float oil = (1. - smoothstep(.73, 1., edge)) * (.48 + .52 * pool) * (1. - dash);
    if (oil > 0.) {
        float nm = 120. + 680. * (1. - edge) + 55. * noise2(11. * p);
        vec3 film = vgpuThinFilmFresnel(dot(i.view, s.normal), nm, 1.62, 1.33);
        vec3 tint = max(vec3(0.), film - min(film.r, min(film.g, film.b)));
        s.baseColor = mix(s.baseColor, film, oil);
        s.metallic = .75 * oil;
        s.roughness = mix(s.roughness, .085, oil);
        s.emissive = tint * (oil * exposure.x * .46);
    }
}
