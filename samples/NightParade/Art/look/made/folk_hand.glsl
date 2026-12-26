// Noise that is finer than about a hundredth of the picture is left out, so that surfaces keep their large shapes and lose their grain.
float soften(vec2 p) { vec2 w = fwidth(p); return mix(noise2(p), .5, smoothstep(.02, .09, max(w.x, w.y))); }
#define softly(t, u) textureGrad(t, u, dFdx(u) * 14., dFdy(u) * 14.)
// The skin of old hands, and of a throat. Red of the vertex says how open a place is, green is a nail above one half and how red the skin is below it.

vec3 bent(vec3 n, vec3 p, vec2 uv, vec2 slope) {
    vec3 a = dFdx(p), b = dFdy(p);
    vec2 c = dFdx(uv), d = dFdy(uv);
    vec3 u = cross(b, n) * c.x + cross(n, a) * d.x, v = cross(b, n) * c.y + cross(n, a) * d.y;
    float hand = dot(a, cross(b, n)) < 0. ? -1. : 1.;
    return normalize(n - hand * (normalize(u + 1e-12) * slope.x + normalize(v + 1e-12) * slope.y));
}
float cloud(vec2 p) { return .5 * soften(p) + .27 * soften(p * 2.1 + 7.) + .15 * soften(p * 4.3 + 19.) + .08 * soften(p * 8.9 + 31.); }
// Skin is a net of small diamonds, drawn long where it is thin.
float net(vec2 p) {
    p += .35 * vec2(soften(p * .7), soften(p * .7 + 5.));
    vec2 a = vec2(p.x + p.y, p.x - p.y) * .7, f = abs(fract(a + .35 * soften(p * 1.7)) - .5);
    return smoothstep(.0, .16, min(.5 - f.x, .5 - f.y));
}

#ifdef MATERIAL_BARE
float solid(vec3 p) { float z = floor(p.z), t = fract(p.z); return mix(soften(p.xy + z * vec2(17.3, 9.1)), soften(p.xy + (z + 1.) * vec2(17.3, 9.1)), t * t * (3. - 2. * t)); }
float solid2(vec3 p) { return .55 * solid(p) + .30 * solid(p * 2.1 + 7.) + .15 * solid(p * 4.3 + 19.); }
#endif

void detailed(inout Surface s, SurfaceInput i) {
    vec2 uv = i.uv;
    float open = i.color.r, mark = i.color.g, nail = smoothstep(.50, .58, mark), red = (1. - nail) * clamp(mark * 2.2, 0., 1.);
    float near = 1. - smoothstep(.35, 1.4, distance(i.position, cameraPosition()));
    float big = cloud(uv * 38.), mid = cloud(uv * 160.);
#ifdef MATERIAL_BARE
    // Shoulders and a breast, see Bare.cs. They have no plane on which a picture could lie: blue is how far forward a place is, and with it one knows all three numbers.
    vec3 rest = vec3(0., 0., i.color.b - .5); rest.xy = uv - rest.z * vec2(.62, .47);
    big = solid2(rest * 26.); mid = solid2(rest * 120.);
#endif
    vec3 c = tone.rgb * mix(1., .78 + .44 * big, .35 + .65 * tone.w) * (.93 + .14 * mid);
    c = mix(c, vec3(.52, .195, .135), red * mix(.30, .42, smoothstep(.1, .8, tone.w)));
    // Spots from the sun. A throat has seen less of it than a hand, and the fourth number of the tone says so.
    float spot = smoothstep(.62, .68, cloud(uv * 95. + 3.)) * (1. - red);
    c = mix(c, vec3(.235, .118, .060), .55 * spot * tone.w);
    // Veins shine through bluish.
    c = mix(c, vec3(.32, .25, .23), mix(.10, .35, tone.w) * smoothstep(.05, .0, abs(soften(uv * vec2(75., 30.) + 2.) - .5)) * (1. - red));
    // Whoever stands in peat water for fifty years is brown to the knee, with an edge where it mostly stood: what is missing from the last number of the vertex.
    float stain = clamp((1. - i.color.a) * (.80 + .55 * (big - .5)) + .5 * (mid - .5) * i.color.a * (1. - i.color.a) * 4., 0., 1.);
    c = mix(c, vec3(.040, .024, .014) + c * .06, .95 * stain);
    const float e = .00009;
    float h = net(uv * 900.), hx = net((uv + vec2(e, 0.)) * 900.), hy = net((uv + vec2(0., e)) * 900.);
    c *= mix(1., .86 + .14 * h, near);
    vec2 slope = vec2(hx - h, hy - h) * .85 * near * (1. - nail);
    // Nails are ridged, thick and a little yellow, with earth below the edge.
    float ridge = sin(uv.x * 5200.);
    vec3 horn = mix(vec3(.50, .335, .235), vec3(.60, .50, .34), smoothstep(.62, .90, mark));
    horn = mix(horn, vec3(.075, .048, .030), smoothstep(.955, .985, mark) * .8);
    c = mix(c, horn, nail);
    slope += vec2(ridge * .06 * near * nail, 0.);
    c.b += .15 * max(0., c.g - c.b); // the bake is too yellow in the sun
#ifndef MATERIAL_BARE
    // What the work leaves lies in the lines and below the nails: 2 is soot, 3 flour, 4 the dust of the road. See face.glsl.
    float trade = floor(i.instance.z + .001);
    if (trade > 1.5 && trade < 4.5) {
        float much = clamp((trade < 2.5 ? .58 : .36) * smoothstep(.30, .62, cloud(uv * 62. + 3.)) + .34 * (1. - h) * near + .25 * nail + .22 * red, 0., .85) * smoothstep(.0, .3, open);
        c = mix(c, trade < 2.5 ? vec3(.040, .033, .029) : trade < 3.5 ? vec3(.66, .61, .52) : vec3(.25, .175, .115), much);
    }
#endif
    s.baseColor = c * mix(vec3(.80, .67, .61), vec3(1.), smoothstep(0., .75, open));
    s.normal = bent(i.normal, i.position, uv, slope);
    s.roughness = mix(.56 - .10 * red + .10 * (mid - .5), .30, nail);
    s.metallic = 0.; s.snow = 0.; // It melts on them.
    s.occlusion = mix(.12, 1., open) * smoothstep(.02, .45, open);
    s.roughness = mix(.95, s.roughness, smoothstep(.02, .30, open));
#ifdef MATERIAL_BARE
    // Hot water runs off it. Where it stands in drops each one catches the light, and near the surface the skin is under a film.
    float film = smoothstep(.030, .004, rest.y - moist.y + .008 * (solid(rest * 60.) - .5)), run = smoothstep(.52, .70, solid(rest * vec3(70., 11., 70.) + 3.));
    vec2 at = uv * 145., cell = floor(at), off = fract(at) - .5 - .5 * (vec2(soften(cell * 3.17), soften(cell * 5.31 + 9.)) - .5); float size = .10 + .26 * soften(cell * 1.73 + 4.), here = step(.60, soften(cell * 2.41 + 21.)) * near * (1. - film);
    float drop = here * smoothstep(size, size * .55, length(off));
    s.normal = bent(s.normal, i.position, uv, off / max(size, .05) * drop * .8);
    s.baseColor *= mix(1., .80, moist.x * max(film, .35));
    s.roughness = mix(s.roughness, mix(mix(.47, .33, run), .13, max(film, drop)), moist.x * smoothstep(.05, .4, open));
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
