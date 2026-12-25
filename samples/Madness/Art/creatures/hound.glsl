// The skin, eyes, nose and mouth of a dog. Vertex color: x dark of a common coat, y Juno's patches, z what it is, w 0 at the rim of an eye.
//   instance: x the coat (0 is Juno), y how wet with blood below the point and before it how frightened in eighths, z how much snow lies in the fur, w a number of its own
vec3 coat(float k, vec2 m) {
    vec3 pale, dark;
    if (k < .5) return mix(mix(vec3(.56, .52, .455), vec3(.25, .105, .040), smoothstep(.40, .46, m.y)), vec3(.030, .024, .021), smoothstep(.54, .60, m.y));
    if (k < 1.5) { pale = vec3(.47, .455, .425); dark = vec3(.115, .110, .108); } else if (k < 2.5) { pale = vec3(.55, .535, .50); dark = vec3(.018, .017, .018); } else if (k < 3.5) { pale = vec3(.50, .39, .26); dark = vec3(.120, .062, .030); }
    else if (k < 4.5) { pale = vec3(.115, .085, .062); dark = vec3(.016, .014, .014); } else { pale = vec3(.58, .53, .44); dark = vec3(.33, .27, .19); }
    return mix(pale, dark, smoothstep(.25, .75, m.x));
}
void surface(inout Surface s, SurfaceInput i) {
    s.alpha = 1.;
    float dread = floor(i.instance.y) / 8., blood = fract(i.instance.y); float t = floor(i.color.z + .5), k = i.instance.x; vec3 n = normalize(i.normal); if (dot(n, i.view) < 0.) n = -n; vec3 c = coat(k, i.color.xy) * .72; c = mix(vec3(.008, .007, .007), c, clamp(i.color.w, 0., 1.)); float gum = smoothstep(.0, .5, -i.color.x); c = mix(c, vec3(.040, .015, .014), gum); float rough = mix(mix(.35, .85, clamp(i.color.w, 0., 1.)), .28, gum); s.scatter = vec3(0.);
    if (t > 3.5) { c = vec3(.62, .57, .46); rough = .25; }
    else if (t > 2.5) { c = i.color.w > 1.2 ? vec3(.30, .095, .088) : vec3(.055, .020, .019); rough = .28; }
    else if (t > 1.5) {
        // One sees an almond of it between dark lids. x runs to the outer corner, which stands higher. Juno's right eye is pale blue, and so are both of some others.
        vec2 e = i.color.xy * 2. - 1.; vec2 q = vec2(e.x * .966 + e.y * .259, e.y * .966 - e.x * .259); float w = clamp(1. - q.x * q.x / .74, 0., 1.); float open = min((.60 + .08 * dread) * pow(w, .75) - q.y, q.y + .46 * pow(w, .85));
        float r = length(e - vec2(mix(-.10, -.20, dread), mix(.05, .0, dread))) / .60; vec3 iris = k < .5 ? (i.color.w > .5 ? vec3(.26, .44, .55) : vec3(.070, .028, .010)) : i.instance.w > .7 ? vec3(.25, .42, .52) : vec3(.072, .033, .012);
        iris *= (.70 + .7 * noise2(vec2(atan(e.y, e.x) * 9., r * 5.))) * mix(1.25, .55, smoothstep(.45, .95, r)); float wide = mix(.44, .60, dread); c = mix(iris, vec3(.002), 1. - smoothstep(wide - .05, wide + .04, r));
        c = mix(c, mix(vec3(.055, .038, .030), vec3(.20, .165, .145), dread * smoothstep(1.05, 1.25, r)), smoothstep(.92, 1.06, r)); c = mix(c, vec3(.10, .035, .028), smoothstep(-.62, -.74, q.x)); rough = .05;
        float lid = 1. - smoothstep(-.015, .035, open); c = mix(c * smoothstep(-.02, .30, open + .12), vec3(.012, .010, .009), lid); rough = mix(rough, .55, lid);
    }
    else if (t > .5) { c = vec3(.013, .011, .011) * (.7 + .6 * noise2(i.uv * 900.)); rough = .66; if (i.color.w > 1.5) { vec2 e = i.color.xy * 2. - 1.; float hole = smoothstep(1., .55, length((vec2(abs(e.x) - .47 + .25 * e.y, e.y + .12)) / vec2(.20, .34))) + smoothstep(.16, .05, abs(e.y - .02 - .30 * (abs(e.x) - .5))) * smoothstep(.40, .52, abs(e.x)) + smoothstep(.07, .02, abs(e.x)) * smoothstep(.25, -.1, e.y); c = mix(vec3(.016, .013, .013) * (.55 + .8 * noise2(i.uv * 1500.)), vec3(.001), clamp(hole, 0., 1.)); rough = mix(.62, .95, clamp(hole, 0., 1.)); } }
    else { float snow = i.instance.z * smoothstep(-.1, .7, n.y); c = mix(c, vec3(.75, .78, .82), snow); }
    c = mix(c, vec3(.10, .006, .004), t < .5 ? blood * smoothstep(.45, .6, noise2(i.uv * 14.)) : 0.);
    s.baseColor = c; s.roughness = rough; s.metallic = 0.; s.normal = n; bool eye = t > 1.5 && t < 2.5; s.occlusion = eye ? mix(.8, .15, smoothstep(.45, .85, i.color.y)) : 1.; s.specular = eye ? mix(1., .35, smoothstep(.35, .75, i.color.y)) : t > .5 && t < 1.5 ? .45 : 1.; s.alpha = 1.;
}
