// The sky of DaySky: scattered light from the tables it computes on the CPU, the sun and moon discs, stars and
// an overcast layer. DaySky.Frame.Radiance repeats everything but the discs and stars in C#. Keep them in step.
//
// Tables stack four blocks: Rayleigh and multiple scattering of the sun, its haze, then the same for the moon.
// Columns run from the body's azimuth to the opposite one and rows from the horizon up, denser near the horizon.
// Two RGBA8 images hold the high and the low byte of each value.
vec3 skyTexel(ivec2 at) {
    return (texelFetch(skyHigh, at, 0).rgb * 256. + texelFetch(skyLow, at, 0).rgb) * (255. / 65535.);
}

vec3 skyTable(vec3 d, vec3 body, float block) {
    const vec2 size = vec2(32., 48.);
    vec2 a = d.xz, b = body.xz;
    float lengths = sqrt(dot(a, a) * dot(b, b));
    float turn = lengths > 1e-7 ? acos(clamp(dot(a, b) / lengths, -1., 1.)) / 3.14159265 : .5;
    float up = sqrt(asin(clamp(d.y, 0., 1.)) / 1.57079633);
    // Blend the four texels here. Samplers may round a filtered byte to eight bits, which shows as bands.
    vec2 place = vec2(turn, up) * (size - 1.), corner = min(floor(place), size - 2.), f = place - corner;
    ivec2 at = ivec2(corner) + ivec2(0, int(block) * 48);
    return mix(mix(skyTexel(at), skyTexel(at + ivec2(1, 0)), f.x),
        mix(skyTexel(at + ivec2(0, 1)), skyTexel(at + ivec2(1, 1)), f.x), f.y);
}

vec3 skyScatter(vec3 d, vec3 body, float block, float scale) {
    if (scale <= 0.) return vec3(0.);
    // Henyey-Greenstein with g = 0.8, relative to an even spread.
    float b = 1.64 - 1.6 * dot(d, body);
    return scale * (skyTable(d, body, block) + skyTable(d, body, block + 1.) * (.36 / (b * sqrt(b))));
}

// One star per cell of a cube around the viewer, at a fixed place on the celestial sphere.
float skyStars(vec3 d, float pixelSize) {
    vec3 a = abs(d);
    float axis = max(a.x, max(a.y, a.z));
    vec2 st = a.x == axis ? d.yz : a.y == axis ? d.zx : d.xy;
    float face = a.x == axis ? 0. : a.y == axis ? 2. : 4.;
    if (d.x + d.y + d.z < 0.) face += 1.;
    st = st / axis * 48.;
    vec2 cell = floor(st);
    float seed = hash21(cell + face * 131.);
    if (seed > .4) return 0.;
    vec2 at = .2 + .6 * vec2(hash21(cell + 17.3 + face * 71.), hash21(cell + 41.9 + face * 37.));
    // A star keeps its light when it is smaller than a pixel. A width of two pixels survives temporal anti-aliasing.
    float radius = max(.05, 1.2 * pixelSize * 48.);
    vec2 offset = st - cell - at;
    float magnitude = hash21(cell + 5.1 + face * 13.);
    return (.06 + pow(magnitude, 12.)) * min(1., .01 / (radius * radius)) * exp(-2. * dot(offset, offset) / (radius * radius));
}

// Noise over the celestial sphere, without a seam.
float skyNoise(vec3 q, float scale) {
    return (noise2(q.xy * scale + 3.) + noise2(q.yz * scale + 17.) + noise2(q.zx * scale + 31.)) / 3.;
}

// The Milky Way: a band of light along its own equator, brightest toward its middle, with dark dust in front of it.
vec3 skyBand(vec3 q) {
    const vec3 pole = vec3(-.8676, -.1982, .4560), middle = vec3(-.0550, -.8734, -.4839);
    float up = dot(q, pole), toward = smoothstep(-.7, 1., dot(q, middle));
    if (abs(up) > .5) return vec3(0.);
    float coarse = skyNoise(q, 5.) - .5, ragged = skyNoise(q, 13.) - .5, fine = skyNoise(q, 34.) - .5;
    float wide = mix(.10, .19, toward), off = (up + .10 * coarse + .05 * ragged) / wide;
    float light = exp(-off * off) * mix(.22, 1., toward * toward) * clamp(1. + 2.6 * ragged + 2. * fine, .15, 2.2);
    // Dust lies along the middle of the band and splits it.
    float lane = abs(up - .015 + .16 * coarse + .11 * ragged + .04 * fine) / .055;
    light *= mix(1., .16 + .84 * smoothstep(.25, 1.25, lane), .35 + .65 * toward);
    return light * mix(vec3(.72, .84, 1.), vec3(1., .88, .74), toward * exp(-off * off) * .8);
}

void unlit(inout Unlit u, SurfaceInput i) {
    vec3 d = -i.view;
    float pixelSize = max(length(dFdx(d)), length(dFdy(d)));
    // Below the horizon, the last row of the sky fades into the ground's color.
    vec3 seen = normalize(vec3(d.x, max(d.y, 0.), d.z) + vec3(0., 1e-5, 0.));
    vec3 c = skyScatter(seen, sunAxis.xyz, 0., sunAxis.w) + skyScatter(seen, moonAxis.xyz, 2., moonAxis.w)
        + vec3(.0002, .00028, .0005) * (1.6667 - seen.y);
    float clear = 1. - overcast.w;
    c = mix(c, overcast.rgb * (1. + 2. * seen.y) / 3., overcast.w);
    c = mix(c, i.instance.rgb, smoothstep(0., .2, -d.y));

    float open = clear * smoothstep(-.0035, .0035, d.y);
    // Chords from the center of each disc keep their precision where a cosine would not.
    vec3 off = d - moonAxis.xyz;
    float edge = length(off) / discs.x;
    float cover = 1. - smoothstep(1. - .5 * pixelSize / discs.x, 1. + .5 * pixelSize / discs.x, edge);
    if (cover > 0. && i.instance.w > 0.) {
        // The sun lights the moon's sphere, which gives it its phase.
        vec3 across = off / discs.x;
        across -= moonAxis.xyz * dot(across, moonAxis.xyz);
        vec3 n = across - moonAxis.xyz * sqrt(max(0., 1. - dot(across, across)));
        float seas = .75 + .25 * smoothstep(.35, .65, noise2(across.xy * 2.3 + across.z + 7.));
        c += open * cover * i.instance.w * seas * (.01 + smoothstep(-.05, .3, dot(n, sunAxis.xyz)));
    }
    if (discs.y > 0.) {
        vec3 q = i.data.xyz, fixedSky = d + 2. * cross(q, cross(q, d) + sqrt(max(0., 1. - dot(q, q))) * d);
        c += open * (1. - cover) * discs.y * smoothstep(0., .25, d.y) * skyStars(fixedSky, pixelSize);
        if (i.data.w > 0.) c += open * (1. - cover) * discs.y * i.data.w * .13 * smoothstep(0., .3, d.y) * skyBand(fixedSky);
    }
    if (u.alpha > 0.) {
        // Light bends at least 22 degrees in a crystal of ice: the ring is sharp and reddish inside and fades outward.
        float ring = (2. * asin(min(1., .5 * length(off))) - .384) / .035;
        vec3 bent = smoothstep(vec3(-.55, -.35, -.15), vec3(.05, .25, .45), vec3(ring)) * exp(-max(ring, 0.) * vec3(1.1, 1., .9));
        c += open * u.alpha * smoothstep(0., .1, d.y) * bent;
    }
    float sunEdge = length(d - sunAxis.xyz) / discs.z;
    float feather = .5 * pixelSize / discs.z;
    float sunCover = 1. - smoothstep(1. - feather, 1. + feather, sunEdge);
    c += open * sunCover * discs.w * (.4 + .6 * sqrt(max(0., 1. - sunEdge * sunEdge))) * u.color;
    u.color = c;
    u.alpha = 1.;
}
