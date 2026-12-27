// The roots of the hall below the white valley: the bark of an old cedar, but alive. Between its ribs it is thin and warm like skin, and light that falls on it goes a little way in.
//   color  R how much light reaches the place, G how much moss grows there, B 1 where it lies in the weather, alpha 1 on the root and 0 on the earth beside it
//   sap    how bright the sap is, for the whole hall; it runs deep in the cracks
//   flesh  how much of the skin one sees
#define STROKE_ALONG vec2(1.9, .9)
// The earth between them, laid on from the side that it shows most, and grass on it where it lies outside.
vec3 earth(vec3 p, vec3 n, float wide, float clot, float wild, float grown, out float high) {
    vec3 w = abs(n); vec4 c = texture(loamcolor, w.y > max(w.x, w.z) * .8 ? p.xz / 2.4 : vec2(w.x > w.z ? p.z : p.x, -p.y) / 2.4); high = c.a;
    float lum = dot(c.rgb, vec3(.35, .45, .2)), bed = p.y * 1.5 + .7 * noise2(p.xz * .33) + .5 * wide, layer = fract(bed), which = fract(floor(bed) * .618);
    // Inside it is plum and blue, against the red of the roots. In the weather it lies in beds: rose, ochre and mauve.
    vec3 inside = lum * .86 * mix(mix(vec3(.62, .42, .80), vec3(.46, .50, .86), smoothstep(.35, .7, clot)), vec3(.80, .56, .62), .75 * smoothstep(.5, .9, n.y)), beds = lum * mix(mix(vec3(1.70, .78, .52), vec3(1.62, 1.02, .46), smoothstep(.30, .40, which)), vec3(1.30, .82, .74), smoothstep(.62, .72, which)) * mix(.80, 1.1, smoothstep(0., .25, layer));
    // The way down lies open to the sky as far as the first arch.
    vec2 at = p.xz - vec2(-1202.9, 726.1); float sky = max(wild, smoothstep(1.5, -2., dot(at, vec2(.83, .56))) * smoothstep(718.5, 720.5, p.z));
    vec3 color = mix(inside, beds, sky) * mix(.72, 1.24, wide), green = mix(vec3(.150, .172, .078), vec3(.310, .335, .170), .4 * clot + .6 * wide); green = mix(green, vec3(.300, .262, .140), .7 * smoothstep(.55, .85, noise2(p.xz * .21 + 9.)));
    return mix(color, green, wild * smoothstep(.40, .62, grown * smoothstep(.35, .85, n.y) + .80 * (wide - .5) + .20 * (clot - .5)));
}
void surface(inout Surface s, SurfaceInput i) {
    // The colour of the bark comes from a small copy of its picture. Broad bands are enough, the strokes do the rest.
    vec3 p = i.position, n = normalize(i.normal); float wild = i.color.b, root = i.color.a, wide = noise2(vec2(i.uv.x * 1.9 + p.x * .3, i.uv.y * .9 + p.z * .3)), clot = noise2(p.xz * 2.1 + p.y * 1.7); vec4 c = textureGrad(picture, i.uv, dFdx(i.uv) * 9., dFdy(i.uv) * 9.); vec3 color = c.rgb * mix(.64, 1.36, wide);
    // Alive: where a rib has burst one sees what is below it.
    float skin = flesh.x * (1. - wild) * (.35 + .65 * smoothstep(.62, .20, c.a + .55 * (wide - .5))); color = mix(color, vec3(.36, .150, .085) * mix(.75, 1.2, clot), skin * .72);
    // Dead: the sun has bleached the ridges, and moss lies in the shade.
    color = mix(color, vec3(dot(color, vec3(.4, .5, .3))) * vec3(1.42, 1.18, .94), .60 * wild * smoothstep(.45, .80, .5 * c.a + .5 * clot));
    float grown = smoothstep(.46, .66, i.color.g * (.55 + .55 * n.y) + .50 * (clot - .5) + .30 * (.5 - c.a)); color = mix(color, mix(vec3(.045, .066, .017), vec3(.115, .140, .038), wide), grown * .9);
    color *= mix(vec3(1.10, .80, .62), vec3(1.), wild); float rough = mix(mix(.85, .42, skin * .8), .95, grown), light = mix(1., .55 + .45 * smoothstep(.2, .6, c.a), .8);
    // Earth lies against the root, first in its furrows.
    if (root < .999) { float high; vec3 ground = earth(p, n, wide, clot, wild, i.color.g, high); root = smoothstep(.36, .64, root + (c.a - high) * .45 * root * (1. - root) * 4.); color = mix(ground, color, root); rough = mix(.92, rough, root); light = mix(1., light, root); skin *= root; }
    // The sap. It runs in a few strands, and one sees it only where the bark has opened: narrow and hot in the depth, and a little red round it.
    s.emissive = vec3(0.); if (wild < .99 && i.color.a > .01 && i.color.g < .25) {
        float run = i.uv.x + .6 * (noise2(vec2(i.uv.y * .9, 3.)) - .5), off = abs(fract(run) - .5), strand = exp(-off * off * 170.) * smoothstep(.40, .66, noise2(p.xz * .42 + p.y * .37 + floor(run) * 5.3) + .2 * (clot - .5)) * i.color.a * (1. - wild), toward = exp(-distance(p.xz, vec2(-1194., 705.)) / 7.5), hot = strand * smoothstep(.50, .12, c.a) * (.18 + 1.1 * toward);
        s.emissive = (vec3(1.05, .34, .070) * hot + vec3(1.3, .80, .34) * hot * hot * hot + vec3(.30, .070, .014) * strand * (.10 + toward) * .22) * sap.x * 1.5;
    }
    s.baseColor = color; s.roughness = rough; s.metallic = 0.; s.occlusion *= light * i.color.r; s.normal = n; s.specular = mix(.4, mix(.6, .3, grown), root); s.alpha = 1.; s.translucency = vec3(.15, .052, .024) * skin; s.scatter = vec3(.10, .030, .014) * skin;
}
