// Imported models: their own maps, with road dirt, rain and paint of the game's choice. Instance: tint, a: dirt.
// sort.x: 1 car paint, 2 furniture, 3 car glass. sort.y: how wet it gets. sort.z: height of the wheels' foot.
void surface(inout Surface s, SurfaceInput i) {
    bool paint = sort.x == 1., glass = sort.x == 3.;
    vec3 q = i.position * .35;
    vec2 m = abs(i.normal.y) > .6 ? q.xz : q.xy + q.zy;
    vec4 a = texture(grunge, i.data.xy + m), b = texture(grunge, i.data.xy + m * 4.3), c = texture(grunge, i.data.yx + m * 15.);
    vec3 base = s.baseColor * (sort.x == 0. ? vec3(1.) : glass ? vec3(1.) : i.instance.rgb);
    vec3 n = normalize(s.normal);
    float level = clamp(n.y, 0., 1.), upright = 1. - abs(n.y);
    float rough = s.roughness;
    if (paint) {
        // Old paint in the rain: chalky, uneven, scratched, with fine metal in it.
        base *= mix(.80, 1.12, a.g) * mix(.94, 1.06, c.r);
        rough = mix(.34, .52, a.r) + .10 * (c.g - .5);
    }
    // Spray from the road sits low and behind the wheels, and dust settles on what faces up. Rain has washed runs into it.
    float low = exp(-max(i.position.y - .15, 0.) * 2.1);
    float run = smoothstep(.35, .75, texture(grunge, vec2((q.x + q.z) * 5., q.y * .5)).g);
    float dirt = sort.x == 2. ? i.instance.a * .5 * a.r : i.instance.a * (low * (.45 + .9 * a.r) + .20 * smoothstep(.3, .8, a.r) * mix(1., .45, run * upright) + .16 * smoothstep(.45, .85, b.b) + .14 * level * b.r);
    dirt = clamp(dirt, 0., 1.);
    base = mix(base, vec3(.120, .098, .073) * (.6 + .7 * b.r), dirt * (glass ? .55 : .8));
    rough = mix(rough, .88, dirt * (glass ? .5 : 1.));
    s.metallic *= 1. - dirt;
    if (glass) { rough = max(rough, .16); s.alpha = clamp(s.alpha + dirt * .4 + .18 * smoothstep(.55, .8, c.b), 0., .96); }
    // Rain: a thin broken film that darkens, and drops that stand on the sheet.
    float wet = soaked.x * sort.y;
    base *= mix(1., mix(.66, .9, clamp(1. - rough, 0., 1.)), wet);
    float bead = smoothstep(.60, .74, c.a) * wet;
    rough = mix(rough, rough * .82, wet * level);
    rough = mix(rough, .24, bead * (glass ? .8 : .45));
    s.roughness = clamp(rough, .16, 1.);
    s.baseColor = base;
    s.normal = normalize(n + (vec3(c.r, c.g, c.b) - .5) * (.06 + .16 * bead) * (sort.x == 2. ? .3 : 1.));
    s.occlusion *= paint || glass ? .72 : 1.;
}
