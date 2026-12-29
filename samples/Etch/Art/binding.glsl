// A local cube supplies UVs on both faces of the board and on the page block.
// instance.x chooses walnut, paper, leather, binding, ribbon or pen.
void surface(inout Surface s, SurfaceInput i) {
    vec2 p = i.position.xy;
    vec2 uv = i.uv;
    vec2 q = uv * vec2(9.6, 6.6);
    float kind = i.instance.x;
    float speck = noise2(q * 84.);
    float tooth = noise2(q * 28.);
    float grain = noise2(q * 4.);
    float wear = .79 + .24 * speck + .17 * tooth + .08 * grain;
    float dist = min(min(q.x, 9.6 - q.x), min(q.y, 6.6 - q.y));
    float edge = 1. - smoothstep(0., .07, dist);
    s.roughness = .77;
    vec3 base;
    if (kind == 0.) {
        float warp = .12 * noise2(p * vec2(.6, 2.)) + .11 * sin(.79 * p.x + 1.3 * p.y);
        vec2 wood = vec2(p.x * .86, (p.y + warp) * 19.);
        float cut = noise2(wood) + .35 * noise2(wood * 4.) + .18 * noise2(wood * 12.);
        float slab = fract((p.y + .22) * .32);
        float crack = smoothstep(.001, .007, min(slab, 1. - slab));
        base = vec3(.072, .026, .011) * (.44 + .59 * cut) * (.54 + .46 * crack);
        float d = length(max(abs(p) - vec2(4.78, 3.28), vec2(0)));
        base *= .3 + .7 * smoothstep(0., .66, d);
        s.roughness = .77;
        s.emissive = .17 * base;
    } else if (kind == 1.) {
        vec3 stock = vec3(.88, .68, .42) * wear;
        if (abs(i.normal.z) < .6) {
            float layer = noise2(vec2(i.position.z * 173., dot(p, vec2(.57))));
            base = vec3(.56, .33, .13) * (.38 + .84 * layer);
            s.emissive = base * .47;
        } else {
            float aging = .84 + .16 * smoothstep(.0, .46, dist + .08 * grain);
            vec3 printColor = texture(plate, uv).rgb;
            base = stock * aging * mix(vec3(.015), vec3(1.), printColor);
            base *= .49 + .51 * smoothstep(0., .65, q.x);
            s.emissive = base * .13;
        }
    } else if (kind == 2.) {
        float foil = texture(tooling, uv).r;
        float spine = abs(q.x - .47);
        float groove = smoothstep(0., .045, spine);
        vec3 hide = vec3(.012, .069, .061) * wear * (.84 + .21 * grain);
        hide += vec3(.09, .045, .018) * edge * tooth;
        float glint = .54 + .64 * pow(abs(sin(4.8 * i.view.x + 1.4 * i.view.y + .18 * grain)), 2.);
        vec3 gold = vec3(1., .57, .183) * glint * wear;
        if (i.color.b < .25) {
            // Inside endpaper, with a repeating lozenge stamp.
            vec2 tile = abs(fract(q * 2.) - .5);
            float lattice = 1. - smoothstep(.005, .035, abs(tile.x + tile.y - .5));
            base = mix(hide, gold, .28 * lattice + .16 * (1. - smoothstep(.05, .11, length(tile))));
        } else if (i.color.r < .25) {
            base = .62 * hide;
        } else {
            // Gilded corner protectors, each set with a small dark pin.
            vec2 corner = min(q, vec2(9.6, 6.6) - q);
            float cap = 1. - smoothstep(.49, .51, corner.x + corner.y);
            foil = max(foil, cap * smoothstep(.026, .042, length(corner - .146)));
            foil = max(foil, 1. - smoothstep(.008, .022, abs(spine - .097)));
            base = mix(hide * (.5 + .5 * groove), gold, foil);
            s.emissive = gold * foil * .32;
            s.roughness = .61 - .27 * foil;
        }
    } else if (kind == 3.) {
        base = vec3(.018, .062, .052) * wear;
        s.emissive = base * .28;
    } else if (kind == 4.) {
        base = vec3(.47, .018, .009) * wear;
        s.emissive = base * .21;
    } else {
        base = i.color.rgb;
        s.roughness = .28;
        s.emissive = base * .19;
    }
    s.baseColor = base;
}
