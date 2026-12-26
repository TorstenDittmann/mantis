// Noise that is finer than about a hundredth of the picture is left out, so that surfaces keep their large shapes and lose their grain.
float soften(vec2 p) { vec2 w = fwidth(p); return mix(noise2(p), .5, smoothstep(.02, .09, max(w.x, w.y))); }
#define softly(t, u) textureGrad(t, u, dFdx(u) * 14., dFdy(u) * 14.)
// Things that lie on a trail. UV in metres. Vertex color: x what it is made of, y how light or worn it is, z a number of its own, w 1, or 0 in a groove that holds dirt.
//   0 bark, 1 straw, 2 glazed clay, 3 red lacquer, 4 paper, 5 rope, 6 stone, 7 cut wood, 8 charcoal and ink, 9 leaf, 10 cone, 11 bone white lacquer, 12 black lacquer, 13 rice, 14 bronze, 15 hair, 16 black feather, 17 white feather, 18 the red skin on a crane, 19 the winter coat of a hare, 20 the wet skin of a frog
float ridges(vec2 p) { float a = soften(p * vec2(38., 7.)) + .5 * soften(p * vec2(90., 21.) + 3.); return abs(a - .75) * 1.6; }
float relief(vec2 p, float kind, float own) {
    p += own * 7.;
    if (kind < .5) return .012 * smoothstep(.02, .45, ridges(p)) + .002 * soften(p * 240.);
    if (kind < 1.5) return .0006 * soften(p * vec2(900., 40.));
    if (kind < 2.5) return .0012 * soften(p * 34.) + .0002 * soften(p * 400.);
    if (kind < 4.5 && kind > 3.5) return .0009 * soften(p * 60.) + .0003 * soften(p * vec2(700., 90.));
    if (kind < 5.5 && kind > 4.5) return .0012 * abs(sin(p.y * 420. + p.x * 260.)) + .0005 * soften(p * vec2(1200., 90.));
    if (kind < 6.5 && kind > 5.5) return .006 * soften(p * 22.) + .0028 * soften(p * 85.) + .0008 * soften(p * 330.);
    if (kind < 7.5 && kind > 6.5) return .0011 * soften(p * vec2(340., 14.)) + .0004 * soften(p * vec2(900., 40.));
    if (kind > 15.5) return .0004 * soften(vec2((p.y - abs(p.x) * 1.1) * 900., own * 40.));
    if (kind < 9.5 && kind > 8.5) return .0010 * abs(sin(p.y * 260. + abs(p.x) * 420.));
    return .0002 * soften(p * 300.);
}
void detailed(inout Surface s, SurfaceInput i) {
    vec3 px = dFdx(i.position), py = dFdy(i.position); vec2 ux = dFdx(i.uv), uy = dFdy(i.uv), p = i.uv;
    float kind = floor(i.color.x * 20. + .5), age = i.color.y, own = i.color.z, groove = i.color.w, det = ux.x * uy.y - ux.y * uy.x; det = abs(det) < 1e-12 ? 1e-12 : det;
    vec3 across = (px * uy.y - py * ux.y) / det, along = (py * ux.x - px * uy.x) / det, n = normalize(i.normal); if (dot(n, i.view) < 0.) n = -n;
    float e = max(.0006, .6 * max(length(ux), length(uy))), h = relief(p, kind, own); vec2 slope = vec2(relief(p + vec2(e, 0.), kind, own) - h, relief(p + vec2(0., e), kind, own) - h) / e;
    vec3 bend = across * slope.x + along * slope.y; n = normalize(n - bend / max(1., length(bend) * .8) * smoothstep(.012, .002, e));
    vec2 q = p + own * 7.; float fine = soften(q * 420.), mid = soften(q * 60.), wide = soften(q * 11.), rough = .8, metal = 0.; vec3 c = vec3(.2);
    if (kind < .5) { float r = smoothstep(.05, .5, ridges(q)); c = mix(vec3(.022, .015, .012), vec3(.125, .085, .062), r) * (.7 + .6 * wide); c = mix(c, vec3(.070, .085, .045), smoothstep(.62, .8, wide) * r * .7); rough = .92; }
    else if (kind < 1.5) { c = mix(vec3(.20, .135, .050), vec3(.46, .36, .17), age) * (.65 + .7 * soften(q * vec2(30., 9.))); rough = .62; }
    else if (kind < 2.5) { float run = smoothstep(-.012, .012, age - .5 + .16 * (soften(vec2(p.x * 26., own)) - .5)); c = mix(vec3(.18, .105, .065) * (.8 + .4 * fine), vec3(.075, .040, .018) * (.8 + .5 * mid), run); rough = mix(.8, .14, run); }
    else if (kind < 3.5) { c = vec3(.30, .018, .010) * (.75 + .4 * wide); float worn = smoothstep(.55, .75, mid + (1. - age) * .5 - .2); c = mix(c, vec3(.05, .02, .012), worn); rough = mix(.16, .55, worn); }
    else if (kind < 4.5) { c = vec3(.62, .56, .43) * (.8 + .3 * wide) * mix(.75, 1., age); c *= mix(1., .82, smoothstep(.6, .8, mid)); rough = .88; s.translucency = vec3(.25, .20, .12); }
    else if (kind < 5.5) { c = mix(vec3(.22, .16, .085), vec3(.40, .31, .17), age) * (.6 + .7 * soften(q * vec2(500., 60.))); rough = .85; }
    else if (kind < 6.5) { c = mix(vec3(.075, .076, .078), vec3(.20, .195, .185), soften(q * 26.) * .6 + fine * .4); float moss = smoothstep(.35, .75, n.y * .55 + wide * .75 - age * .5); c = mix(c, vec3(.045, .070, .020) * (.6 + .9 * fine), moss); rough = mix(mix(.92, .20, age), .97, moss); c *= mix(1., .45, age); }
    else if (kind < 7.5) { float ring = soften(q * vec2(150., 5.)); c = mix(vec3(.17, .10, .055), vec3(.52, .36, .20), age) * (.6 + .65 * ring); rough = .75; }
    else if (kind < 8.5) { c = vec3(.012); rough = .8; }
    else if (kind < 9.5) { c = mix(vec3(.16, .045, .012), vec3(.42, .17, .03), age) * (.6 + .7 * mid); c = mix(c, vec3(.10, .055, .03), smoothstep(.55, .75, wide)); rough = .7; s.translucency = c * .5; }
    else if (kind < 10.5) { c = mix(vec3(.060, .032, .018), vec3(.27, .16, .085), age) * (.7 + .6 * fine); rough = .8; }
    else if (kind < 11.5) { c = vec3(.58, .53, .44) * (.85 + .2 * wide); float crack = smoothstep(.030, .012, abs(soften(q * 46.) - .5)) * smoothstep(.45, .7, soften(q * 9. + 4.)); c = mix(c, vec3(.13, .09, .06), max(crack * .8, .35 * smoothstep(.62, .8, mid))); rough = .30 + .4 * crack; }
    else if (kind < 12.5) { c = vec3(.014, .010, .009); rough = .14 + .3 * smoothstep(.6, .8, mid); }
    else if (kind < 13.5) { c = vec3(.60, .57, .47); rough = .5; }
    else if (kind < 14.5) { float green = smoothstep(.5, .75, mid + .3 * (1. - age)); c = mix(vec3(.44, .27, .10), vec3(.10, .20, .15), green); metal = 1. - green; rough = mix(.35, .85, green); }
    else if (kind < 15.5) { c = vec3(.10, .075, .060); rough = .45; }
    else if (kind > 19.5) {
        // A frog: green or brown above, each its own, with dark spots and a pale belly, and wet all over.
        float spot = smoothstep(.56, .64, soften(q * 210. + own * 31.)); vec3 back = mix(vec3(.098, .135, .030), vec3(.150, .098, .045), step(.55, own));
        c = mix(mix(back, back * .28, spot) * (.75 + .5 * soften(q * 900.)), vec3(.46, .43, .30), smoothstep(.45, .15, age)); rough = .22 + .2 * soften(q * 1400.); s.translucency = c * .25;
    }
    else if (kind > 18.5) {
        // Winter fur: hairs too fine to see one by one, a warm ground under white tips, and light that comes through at its edge.
        float hair = soften(vec2(q.x * 900. + own * 30., q.y * 110.)), clump = soften(q * 60. + own * 9.);
        c = mix(vec3(.40, .355, .30), vec3(.66, .65, .63), clamp(age * (.55 + .5 * hair) + .25 * clump, 0., 1.)); rough = .95; s.translucency = vec3(.15, .14, .125);
    }
    else if (kind > 17.5) { c = vec3(.42, .030, .018) * (.6 + .7 * soften(q * 900.)); rough = .55; }
    else if (kind > 16.5) {
        // A white feather: barbs that lie close and part here and there, a pale quill, and light that comes through its edge.
        float barb = soften(vec2((p.y - abs(p.x) * 1.1) * 700., own * 40.)), parted = smoothstep(.70, .82, soften(vec2((p.y - abs(p.x) * 1.1) * 60., own * 23.)));
        c = mix(vec3(.42, .39, .34), vec3(.63, .62, .59), age) * (.86 + .14 * barb) * (1. - .22 * parted) - smoothstep(.0014, .0005, abs(p.x)) * .05; rough = .82; s.translucency = vec3(.16, .15, .13);
    }
    else {
        // A black feather: fine barbs that run out from the quill, and a shine of violet and blue-green that goes round with the light.
        float barb = soften(vec2((p.y - abs(p.x) * 1.1) * 900., own * 40.)), quill = smoothstep(.0012, .0004, abs(p.x)), lean = clamp(dot(n, i.view), 0., 1.);
        c = mix(vec3(.0080, .0076, .0082), mix(vec3(.030, .014, .055), vec3(.008, .034, .044), smoothstep(.35, .85, lean + own * .3)), pow(1. - abs(lean - .55), 9.) * .42 * age) * (.65 + .7 * barb) + quill * .012; rough = mix(.62, .30, age) + .12 * barb;
    }
    s.baseColor = c * mix(.30, 1., clamp(groove, 0., 1.)); s.roughness = rough; s.metallic = metal; s.normal = n; s.alpha = 1.; s.occlusion = mix(.4, 1., clamp(groove, 0., 1.));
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
