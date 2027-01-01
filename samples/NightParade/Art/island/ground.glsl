//+ lib.glsl
//+ white.glsl
//+ snow.glsl
// The floor of the forest, painted: a few colours in areas with an edge, a step or two wide. The brush of Art/look/after.glsl makes the strokes, and what stands or lies on the floor has a shape of its own.
// The weights hold the shares of litter, moss, path and shingle.
void near(inout Surface s, SurfaceInput i, vec4 share, float away) {
    vec3 p = i.position, up_ = normalize(i.normal); float wide = cloud(p.xz * .23), mid = cloud(p.xz * .62 + 11.), fine = cloud(p.xz * 1.7 + 3.);
    // The maples stand in the north. South of the mountain the leaves of the oak lie here, and in the white valley what the cherries have dropped. On the dark mountain nothing turns red: its earth is ash.
    vec2 off = p.xz - vec2(-774., 99.); float south = smoothstep(-40., 40., off.y), white = south * smoothstep(40., -40., off.x) * smoothstep(300., 400., length(off));
    float ash = (1. - smoothstep(.028, .046, max(i.color.r, max(i.color.g, i.color.b)) - min(i.color.r, min(i.color.g, i.color.b)))) * i.color.a;
    // The weight of the path is a ramp up to the middle of the way, so the shader knows where the wheels went. Its edge comes and goes.
    // In the south few walk, and the grass takes back the sides of the way.
    float farm = south * (1. - ash) * smoothstep(260., 320., length(off)), way = share.z / max(1. - share.w, .02), trod = smoothstep(.20 + .20 * farm, .34 + .16 * farm, way + .30 * (mid - .5) + .16 * (fine - .5)), rest = (1. - trod) * (1. - share.w) / max(share.x + share.y, .001); share.xy *= rest; share.z = trod * (1. - share.w);
    float side = (way - .80 + .012 * (cloud(p.xz * .5) - .5)) / .055, rut = exp(-side * side) * smoothstep(.30, .50, cloud(p.xz * .17 + 9.) + .2), damp = smoothstep(.42, .58, cloud(p.xz * .31 + 5.));
    // Moss creeps out of its beds in tongues.
    float creep = smoothstep(.48, .56, mid + .22 * (fine - .5)) * smoothstep(.30, .46, cloud(p.xz * .19 + 2.1)) * .85 * share.x; share.x -= creep; share.y += creep;
    vec4 rise = (vec4(mid, fine, .5, 1. - mid) * .45 + share) * step(.004, share); float top = max(max(rise.x, rise.y), max(rise.z, rise.w)); vec4 blend = max(rise - top + .09, 0.); blend /= blend.x + blend.y + blend.z + blend.w;
    // Litter: old needles are violet brown, what fell last is rust, and in some places it still glows.
    vec3 old = vec3(.062, .036, .036), rust = vec3(.165, .076, .030), glow = vec3(.300, .135, .040);
    old = mix(old, mix(vec3(.060, .050, .034), vec3(.075, .080, .050), white), south); rust = mix(rust, mix(vec3(.135, .092, .036), vec3(.120, .135, .055), white), south); glow = mix(glow, mix(vec3(.225, .165, .060), vec3(.300, .245, .150), white), south);
    vec3 grey = vec3(1.05, .97, .95); old = mix(old, .045 * grey, ash); rust = mix(rust, .080 * grey, ash); glow = mix(glow, .125 * grey, ash);
    vec3 a = mix(mix(old, rust, smoothstep(.40, .48, mid + .35 * (wide - .5))), glow, smoothstep(.56, .62, fine * .55 + wide * .25 + mid * .20)), b = mix(mix(vec3(.034, .066, .030), vec3(.066, .108, .032), smoothstep(.36, .46, fine)), vec3(.115, .155, .042), smoothstep(.56, .64, fine + .3 * (wide - .5))); b = mix(b, vec3(.060, .066, .052), .7 * ash);
    // The way: pale dry earth in the middle, dark and damp where the wheels run, and litter that the wind has left on it.
    vec3 e = mix(vec3(.130, .078, .050), vec3(.255, .170, .098), smoothstep(.36, .60, .5 * wide + .5 * fine)) * (1. - .45 * damp * (.35 + .65 * rut) - .36 * rut) * mix(.40, 1., i.color.a);
    // In a low sun the pale earth would be one flat pink. So stones look out of it, cool against the warm, with a dark foot, few in the ruts and many at the edge, and between the wheels grows something low.
    float knob = cloud(p.xz * 2.7 + 41.) + .055 * smoothstep(.62, .40, way) - .07 * rut, stone = smoothstep(.600, .625, knob); e *= 1. - .42 * smoothstep(.555, .600, knob) * (1. - stone); e = mix(e, mix(vec3(.084, .081, .088), vec3(.170, .160, .156), smoothstep(.62, .68, knob)) * mix(.5, 1., i.color.a), .85 * stone);
    float crown = smoothstep(mix(.87, .795, farm), mix(.94, .845, farm), way + .05 * (fine - .5)) * smoothstep(.40 - .14 * farm, .50 - .14 * farm, mid) * (1. - stone);
    e = mix(e, mix(mix(vec3(.085, .092, .040), vec3(.130, .125, .055), fine), mix(vec3(.062, .100, .034), vec3(.120, .165, .050), smoothstep(.40, .56, fine)), farm), mix(.75, .95, farm) * crown);
    e = mix(e, a, smoothstep(.56, .64, mid + .10 * smoothstep(.87, .96, way) - .2 * rut + .12 * (1. - trod)) * (.75 - .6 * farm * crown));
    // Stones by the stream, and by the sea in belts: small dark ones at the water, larger pale ones the further back it had to throw them.
    float high_ = p.y + 12., beach = max(smoothstep(430., 445., p.z), 1. - smoothstep(-260., -240., p.z)) * step(.004, share.w) * (1. - smoothstep(6., 9., high_)); vec3 d = mix(vec3(.062, .062, .072), vec3(.165, .152, .132), smoothstep(.38, .62, fine));
    if (beach > 0.) { float back = high_ + 1.5 * (cloud(p.xz * .21 + 3.) - .5) + .8 * (mid - .5); vec3 sand = mix(vec3(.105, .104, .110), vec3(.205, .185, .155), smoothstep(.45, 1.0, back)); sand = mix(sand, vec3(.330, .292, .232), smoothstep(1.6, 2.1, back)); d = mix(d, sand * mix(vec3(.80, .82, .90), vec3(1.14, 1.08, 1.), smoothstep(.42, .56, fine)), beach); }
    vec3 c = a * blend.x + b * blend.y + e * blend.z + d * blend.w; float high = dot(blend, vec4(mid, fine, .5 - .2 * rut, .5));
    // Petals lie thick where the wind lets them down.
    if (white > .01) { float drift = smoothstep(.54, .60, cloud(p.xz * .33 + 53.) + .30 * (fine - .5)); c = mix(c, mix(vec3(.52, .37, .42), vec3(.72, .60, .62), smoothstep(.40, .60, fine)), max((.10 + .72 * drift) * (1. - .8 * trod), .85 * trod * max(rut * smoothstep(.40, .47, mid), drift * smoothstep(.62, .48, way))) * white * (1. - smoothstep(.3, .6, share.w))); }
    // From afar the ground is one colour, the same that the far land has. Close by the areas keep the way in which they differ from the floor of the first forest.
    vec3 one = i.color.rgb; float light = dot(c, vec3(.3, .55, .15)); c = mix(c, one * mix(vec3(clamp(light / .075, .5, 1.6)), clamp(c / vec3(.100, .092, .040), .40, 1.5), .36), i.color.a * .75 * (1. - blend.w) * (1. - blend.z));
    // Whatever the sea reaches is dark. Where the last wave ended lies weed, and higher up a line from the last storm that has dried.
    float soaked = 0., shines = 0.;
    if (beach > 0.) {
        float ragged = .20 * (cloud(p.xz * .42 + 2.) - .5) + .10 * (fine - .5), h = high_ + ragged; soaked = beach * blend.w * (1. - smoothstep(.20, .28, h));
        // The wet sand lies in long backs along the water, and in the hollows between them stands the sky.
        shines = soaked * smoothstep(.50, .53, .75 * cloud(vec2(h * 9., (p.x - p.z) * .16) + 23.) + .25 * mid); c *= mix(vec3(1.), mix(vec3(.50, .47, .46), vec3(.62, .84, 1.02), shines), soaked);
        // Every tide has left its edge: pale salt, and above it a dark string of weed that is torn in places. The highest is from the last storm and has dried.
        float dry_ = beach * blend.w * (1. - soaked), bank = h * 2.1 + .55 * (cloud(p.xz * .16 + 31.) - .5); c *= mix(1., mix(.84, 1.10, smoothstep(.44, .56, abs(fract(bank) * 2. - 1.))), .85 * dry_ * (1. - smoothstep(1.7, 2.4, h)));
        for (int k = 0; k < 4; k++) {
            float at = k == 0 ? .40 : k == 1 ? .70 : k == 2 ? .98 : 1.35, own = float(k) * 17., d = h - at - .10 * (cloud(p.xz * .23 + own) - .5), wide_ = k == 3 ? .075 : k == 0 ? .050 : .032;
            float weed = smoothstep(wide_, wide_ * .6, abs(d)) * smoothstep(.43, .50, cloud(p.xz * .85 + own + 15.) * .6 + .4 * cloud(p.xz * .19 + own)), salt = smoothstep(-.17, -.05, d) * smoothstep(.0, -.03, d);
            c = mix(c, c * 1.22 + .012, salt * dry_ * .8); c = mix(c, k == 3 ? vec3(.105, .080, .050) : mix(vec3(.028, .034, .020), vec3(.085, .050, .022), smoothstep(.46, .56, fine)), weed * dry_ * .92);
        }
    }
    // Steep ground has broken: first earth, warm and dark, then rock. By the sea no moss holds on a slope: what one sees from a boat is rock.
    float cliff = smoothstep(430., 445., p.z) * (1. - smoothstep(5., 14., high_)), fall = up_.y - .11 * cliff + .16 * (wide - .5) + .10 * (mid - .5), torn = smoothstep(.86, .82, fall) * (1. - .8 * trod) * (1. - share.w), steep = smoothstep(.765, .725, fall);
    if (torn > 0.) { vec3 soil = mix(mix(vec3(.082, .050, .040), vec3(.190, .115, .064), smoothstep(.40, .56, mid)), .085 * grey, ash); c = mix(c, soil * mix(vec3(.72, .72, .84), vec3(1.12, 1.06, .98), smoothstep(.42, .54, fine)), torn * smoothstep(.40, .50, cloud(p.xz * .47 + 77.) + .9 * (.80 - fall))); }
    if (steep > 0.) {
        vec4 r = broken(p, up_, 1.7, vec3(.150, .142, .138) * mix(.72, 1.12, smoothstep(.40, .60, wide)) * mix(vec3(1.), vec3(.50, .52, .56), ash)); float melt = molten(p); if (melt > 0.) { vec4 v = lava(p, .5, away); r.rgb = mix(r.rgb, v.rgb, melt); }
        // Moss sits where the planes meet and where the rock leans back.
        float green = smoothstep(.58, .63, cloud(vec2(p.x + p.z, p.y * 1.3) * .75) * .7 + mid * .3 + .45 * (up_.y - .62)) * (1. - .85 * melt) * (1. - .8 * cliff); c = mix(c, mix(r.rgb, b, green), steep); high = mix(high, .4 + .4 * r.a, steep);
    }
    // At night the way is the one pale thing on the ground, so that one finds it without a lamp.
    c = mix(c, vec3(dot(c, vec3(.35, .5, .15))) * vec3(.88, 1., 1.22), .45 * night.x) * (1. + night.x * mix(.30, 1.15, blend.z * (1. - torn)));
    s.baseColor = c; raised = high; s.occlusion *= mix(.80, 1., smoothstep(.30, .60, high)); s.roughness = mix(mix(.92, .5, soaked), .16, shines); s.specular = .4; s.metallic = 0.;
}
void surface(inout Surface s, SurfaceInput i) {
    vec3 p = i.position; float away = distance(p, cameraPosition()); vec4 share = texture(weights, i.instance.zw + p.xz * i.instance.xy); float trod = smoothstep(.10, .46, share.z / max(1. - share.w, .02));
    // Needles and blades end where the grass itself ends, here earlier and there later. Beyond that nobody asks for them.
    float gone = clamp((away - 36. + 26. * (cloud(p.xz * .13) - .5) - 14. * trod) / 38., 0., 1.); if (gone < 1.) near(s, i, share, away);
    if (gone > 0.) { Surface t = s; t.occlusion = 1.; vec3 n = normalize(i.normal); distant(t, i.color.rgb, p, n, clamp((1. - trod) * (1. - share.w), 0., 1.)); if (gone < 1.) { t.baseColor = mix(s.baseColor, t.baseColor, gone); t.occlusion = mix(s.occlusion, t.occlusion, gone); t.roughness = mix(s.roughness, t.roughness, gone); t.specular = mix(s.specular, t.specular, gone); t.metallic = 0.; } s = t; }
    s.alpha = 1.;
    // What the sea leaves bare when it goes out: level sand in long pale backs, and between them pools that hold the sky.
    float flat_ = (1. - smoothstep(-.12, .02, p.y + 12.)) * smoothstep(-1.1, -.8, p.y + 12.) * smoothstep(.975, .99, normalize(i.normal).y) * (1. - smoothstep(-260., -240., p.z));
    if (flat_ > 0.) {
        float back = cloud(p.xz * vec2(.12, .30) + 7.), pool = flat_ * smoothstep(.555, .575, back); s.baseColor = mix(s.baseColor, mix(vec3(.088, .080, .092), vec3(.205, .172, .140), smoothstep(.36, .44, back) - .6 * smoothstep(.50, .53, back)), flat_);
        s.baseColor = mix(s.baseColor, vec3(.10, .17, .20), pool); s.roughness = mix(s.roughness, .08, pool); s.normal = normalize(mix(s.normal, vec3(0., 1., 0.), pool)); s.occlusion = mix(s.occlusion, 1., pool);
    }
    // Water runs off a slope. It stands only where the ground is almost level.
    s.puddles *= smoothstep(.975, .997, normalize(i.normal).y);
    // Seen from a distance the grass stands in front of the water between it. Only a trodden way shows it still.
    s.puddles *= 1. - .9 * smoothstep(10., 38., away) * (1. - .7 * trod);
    // Far away the wet bends of the ground are too small to see, and a whole slope would mirror the sky like a pane.
    s.wet *= 1. - .7 * max(1. - smoothstep(.94, .99, normalize(i.normal).y), smoothstep(18., 70., away));
    // Between blades the floor is rough and dark. Only a trodden way or a shore is smooth enough to mirror the sky, or the grass against the sun would be a white hole in the picture.
    float open_ = max(trod, share.w); s.wet *= mix(.30, 1., open_); s.puddles *= open_; s.specular *= mix(.5, 1., open_);
    snowed(s, p, normalize(i.normal), raised, .035 + .0006 * away); snowWay(s, p, share.z / max(1. - share.w, .02));
}
