// The fur of a dog. Vertex color: x and y as in hound.glsl, z a number of the tuft, w the way along it.
vec3 coat(float k, vec2 m) {
    vec3 pale, dark;
    if (k < .5) return mix(mix(vec3(.56, .52, .455), vec3(.25, .105, .040), smoothstep(.40, .46, m.y)), vec3(.030, .024, .021), smoothstep(.54, .60, m.y));
    if (k < 1.5) { pale = vec3(.47, .455, .425); dark = vec3(.115, .110, .108); } else if (k < 2.5) { pale = vec3(.55, .535, .50); dark = vec3(.018, .017, .018); } else if (k < 3.5) { pale = vec3(.50, .39, .26); dark = vec3(.120, .062, .030); }
    else if (k < 4.5) { pale = vec3(.115, .085, .062); dark = vec3(.016, .014, .014); } else { pale = vec3(.58, .53, .44); dark = vec3(.33, .27, .19); }
    return mix(pale, dark, smoothstep(.25, .75, m.x));
}
void surface(inout Surface s, SurfaceInput i) {
    s.alpha = 1.;
    float along = clamp(i.color.w, 0., 1.), dice = i.color.z, shorts = step(1.5, dice); dice -= 2. * shorts; shorts = max(shorts, 1.15 * smoothstep(2.5, 9., distance(i.position, cameraPosition()))); vec3 c = coat(i.instance.x, i.color.xy); float grey = dot(c, vec3(.3, .5, .2));
    // Wool near the skin is dull and shaded, the tips are clear, and single guard hairs are darker.
    c = mix(mix(vec3(grey), c, .75) * mix(.34, .72, shorts), c, smoothstep(.0, .75, along)) * (.78 + .44 * dice); c = mix(c, c * .45, step(.88, dice) * smoothstep(.3, .8, along) * step(.5, i.instance.x));
    float snow = i.instance.z * smoothstep(.35, .95, along) * step(.35, fract(dice * 17.3)); c = mix(c, vec3(.78, .81, .85), snow); c = mix(c, vec3(.11, .006, .004), fract(i.instance.y) * step(.45, fract(dice * 7.7)) * .8);
    s.baseColor = c; s.roughness = mix(.46, .7, snow); s.metallic = 0.; s.occlusion = mix(mix(.35, .75, shorts), 1., smoothstep(0., .6, along));
}
