// Noise that is finer than about a hundredth of the picture is left out, so that surfaces keep their large shapes and lose their grain.
float soften(vec2 p) { vec2 w = fwidth(p); return mix(noise2(p), .5, smoothstep(.02, .09, max(w.x, w.y))); }
#define softly(t, u) textureGrad(t, u, dFdx(u) * 14., dFdy(u) * 14.)
// The katana. The blade carries metres from the edge and height in its UV. Everything else keeps the place where it was sculpted: x and z in the UV, y in
// the alpha of the color. Red is how open it is, green how it bends, blue what the sculptor painted.   instance: x blood on the blade, y wet, z how bright the charm on it glows
// One surface for all of it, because every surface of its own costs a slow computer up to a second at the start. Its kind: 0 steel, 1 brass, 2 the iron of the guard, 3 the wrapped grip, 4 lacquer, 5 horn.
float cloud(vec2 p) { return .55 * soften(p) + .3 * soften(p * 2.13 + 7.1) + .15 * soften(p * 4.37 + 2.3); }
float cloud3(vec3 p) { return (cloud(p.xz) + cloud(p.yz + 3.7) + cloud(p.xy + 9.1)) / 3.; }
// Where the clay ended in the fire: gentle waves with a clove here and there, straight at the grip, and turning back at the point.
float temper(float y) { float k = smoothstep(.07, .16, y); return .0062 + k * (.0022 * (soften(vec2(y * 46., 3.)) - .5) + .0030 * pow(soften(vec2(y * 120., 8.)), 2.) * soften(vec2(y * 19., 5.)) * 2. + .0010 * sin(y * 210. + 3. * soften(vec2(y * 30., 1.)))) - .0012 * smoothstep(.80, .86, y); }

void detailed(inout Surface s, SurfaceInput i) {
    s.alpha = 1.;
    vec3 n = normalize(i.normal); float open = clamp(i.color.r, 0., 1.), bend = i.color.g * 2. - 1., paint = i.color.b; vec3 p = vec3(i.uv.x, i.color.a - .5, i.uv.y), color; float rough, facing = clamp(dot(n, i.view), 0., 1.), edge = clamp(bend * 2.2, 0., 1.), hollow = clamp(-bend * 2.4, 0., 1.), broad = cloud3(p * 60.), fine = cloud3(p * 320.); s.metallic = 0.; s.scatter = vec3(0.); vec3 bumped = n;
    if (stuff.x < .5) {
    float d = i.uv.x, y = i.uv.y, line = temper(y), burnished = step(.8, paint), point_ = step(.3, paint) * (1. - burnished);
    // Folded steel: long grain like wood, with a knot now and then.
    float knots = soften(vec2(y * 34., d * 420.)), grain = soften(vec2(y * 120. + 5. * knots, d * 5200. + 16. * knots)), hair = soften(vec2(y * 2600., d * 2600.));
    float hard = smoothstep(line + .0007, line - .0007, d + .0009 * (soften(vec2(y * 900., d * 900.)) - .5)) * (1. - burnished), mist = exp(-abs(d - line) * 900.) * (1. - burnished);
    color = mix(vec3(.262, .254, .246), vec3(.60, .60, .585), hard); color = mix(color, vec3(.33, .34, .36), burnished); color += .12 * mist * hair; color *= 1. - .30 * (1. - hard) * (1. - burnished) * grain;
    rough = mix(.29 + .10 * grain, .46, hard); rough = mix(rough, .16, burnished); rough = mix(rough, .33, point_ * (1. - hard)); rough += .10 * mist * hair; s.metallic = 1.;
    // The very edge catches light, and a few fine scratches run along with the cuts.
    rough = mix(rough, .16, smoothstep(.0009, .0002, d)); float scar = smoothstep(.93, .97, soften(vec2(y * 21. + d * 900., d * 3300. - y * 140.))) * (1. - burnished); rough += .12 * scar;
    bumped = normalize(n + (vec3(soften(vec2(y * 70., d * 260.)), soften(vec2(y * 60. + 4., d * 300.)), soften(vec2(y * 80. + 9., d * 240.))) - .5) * .016);
    // What it mirrors: dark trunks around the horizon, leaves above them with sky between, and the ground.
    vec3 seen = reflect(-i.view, bumped); float round_ = atan(seen.x, seen.z), trunks = smoothstep(.38, .62, soften(vec2(round_ * 17., 2.)) * .7 + soften(vec2(round_ * 43., 5.)) * .3), crowns = smoothstep(.40, .66, soften(vec2(round_ * 15., seen.y * 17.)));
    float wood = seen.y < 0. ? mix(.70, .50, smoothstep(0., -.35, seen.y)) : mix(mix(.34, 1.20, trunks), mix(.32, 1.6, crowns), smoothstep(.12, .38, seen.y)); color *= mix(1., wood, .85 * (1. - .55 * hard) * (1. - .5 * burnished));
    // Under trees the open sky is small, and old steel is a warm grey: it gives back less of the blue above.
    color *= mix(vec3(1.), vec3(.66, .53, .41), smoothstep(-.05, .40, seen.y) * (1. - .45 * hard));
    float blood = clamp(i.instance.x, 0., 1.); if (blood > 0.) { float run = soften(vec2(y * 11., d * 230.)) * .46 + soften(vec2(y * 37., d * 610.)) * .22 + .36 * smoothstep(.12, .80, y), lies = smoothstep(.96 - blood * .74, 1.20 - blood * .74, run + .20 * smoothstep(.012, .0, d)); float thick = smoothstep(1.02 - blood * .74, 1.34 - blood * .74, run + .20 * smoothstep(.012, .0, d) + .10 * soften(vec2(y * 420., d * 700.))); color = mix(color, mix(color * vec3(.42, .030, .022), vec3(.030, .0016, .0014), thick), lies); rough = mix(rough, mix(.30, .12, thick), lies); s.metallic *= 1. - lies * mix(.25, .97, thick); }
    float glow = i.instance.z; s.emissive += glow * vec3(1., .30, .06) * (mist * 1.2 + .25 * hard);
    } else if (stuff.x < 1.5) {
    // Copper with a skin of gold. The gold has gone where a thumb goes.
    float worn = smoothstep(.45, .85, edge * .7 + .35 * (fine - .5) + .4 * broad - .2 * paint), dark = smoothstep(.50, .10, open + .2 * bend + .25 * (broad - .5)); color = mix(vec3(.83, .57, .23), vec3(.62, .30, .17), worn) * mix(.8, 1.05, fine); s.metallic = 1. - .7 * dark; color = mix(color, vec3(.05, .028, .014), dark * .8); rough = .27 + .20 * broad + .25 * dark;
    } else if (stuff.x < 2.5) {
    // Old iron with a brown skin, oiled. Hands and sleeves have polished its rim.
    float rubbed = smoothstep(.35, .95, edge + .5 * (fine - .5)); color = mix(vec3(.052, .040, .034), vec3(.082, .048, .032), broad) * mix(.75, 1.15, fine); color = mix(color, vec3(.33, .31, .29), rubbed * .75) * mix(1., .55, hollow); s.metallic = .55 + .4 * rubbed; rough = mix(.56, .34, rubbed) + .12 * (fine - .5);
    } else if (stuff.x < 3.5) {
    // Silk ribbon, once black, over ray skin. Its threads run along the ribbon.
    float silk = smoothstep(.25, .55, paint), turn = atan(p.z / 1.42, p.x) / 6.2831853, f = turn + .052 * sin(turn * 12.566371), y1 = p.y / .0186, lean = abs(fract(y1 - f) - .5) > abs(fract(y1 + f) - .5) ? 1. : -1.;
    float rib = sin((y1 - lean * f) * 6.2831853 * 11.), weft = soften(vec2(turn * 420., y1 * 60.)), rubbed = clamp(edge * .8 + .55 * (broad - .35), 0., 1.); vec3 ribbon = mix(vec3(.0105, .0115, .0150), vec3(.052, .046, .043), rubbed) * (1. + .30 * rib) * mix(.75, 1.2, weft); 
    float pearl = soften(p.zy * 1500.) * .5 + soften(p.zy * 700. + 4.) * .5; vec3 ray = mix(vec3(.19, .15, .10), vec3(.60, .54, .42), smoothstep(.25, .70, pearl)); color = mix(ray, ribbon, silk) * mix(.35, 1., open); rough = mix(.34, .66, silk); color *= 1. + .5 * silk * pow(1. - facing, 3.); bumped = normalize(n + (vec3(rib) * .08 * silk + (vec3(soften(p.zy * 1500.), soften(p.zy * 1500. + 7.), soften(p.zy * 1500. + 13.)) - .5) * .7 * (1. - silk)));
    } else if (stuff.x < 4.5) {
    // Black lacquer with dust of gold that thins out toward the end, like sparks above a fire.
    float dust = step(.985 - .02 * smoothstep(.6, .1, p.y + .1), hash21(floor(vec2(atan(p.x, p.z) * 60., p.y * 2600.)))) * smoothstep(.45, .05, p.y); color = vec3(.0095, .0080, .0085); rough = .13 + .10 * broad; float worn = smoothstep(.75, .85, cloud3(p * 26.) + .3 * edge); color = mix(color, vec3(.045, .020, .012), worn * .6); rough = mix(rough, .42, worn); color = mix(color, vec3(.80, .55, .22), dust * .9); s.metallic = dust * .9;
    } else {
    float streak = soften(vec2(p.x * 300., p.y * 40.)); color = mix(vec3(.012, .010, .009), vec3(.060, .038, .022), smoothstep(.55, .9, streak)); rough = .28 + .1 * fine;
    }
    float wet = clamp(i.instance.y, 0., 1.); rough = mix(rough, .14, wet * .5);
    s.baseColor = color; s.roughness = clamp(rough, .06, 1.); s.normal = bumped; s.occlusion = mix(.2, 1., smoothstep(0., .85, open)); s.specular = mix(.35, 1., open);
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
