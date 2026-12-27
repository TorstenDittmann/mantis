//= HAND vec4(.8, 3.2, .55, .18) HOLD .22
// The skin of somebody who has been in the sea for nine years, painted: wax with an edge to blue shade, black fingers, and weed.
// A vertex keeps the place where it was sculpted: x and z in the UV, y in the alpha of the color. Red is how open it is, green how it bends, blue what the sculptor painted: how much blood ran there, .5 for weed, more for a nail.
//   instance: x which of them it is, y how high above the water the hand is, from 0 to 1
void surface(inout Surface s, SurfaceInput i) {
    vec3 n = normalize(i.normal), p = vec3(i.uv.x, i.color.a - .5, i.uv.y); float open = clamp(i.color.r, 0., 1.), bend = i.color.g * 2. - 1., paint = i.color.b, who = i.instance.x * 3.7;
    s.normal = n; s.alpha = 1.; s.metallic = 0.; s.snow = 0.; s.scatter = vec3(0.); s.translucency = vec3(0.);
    // Two colours of skin with a border. Where blood once was it has gone violet, and toward the tips almost black.
    float patch_ = noise2(vec2(p.x + p.y, p.z) * 21. + who), dark = paint < .47 ? paint / .45 : 0.; vec3 c = mix(vec3(.285, .300, .205), vec3(.120, .125, .185), smoothstep(.50, .56, patch_));
    c = mix(c, vec3(.085, .070, .130), smoothstep(.34, .46, dark + .25 * (patch_ - .5))); c *= mix(1., .45, smoothstep(.12, .24, -bend)); c = mix(c, vec3(.42, .47, .36), .6 * smoothstep(.16, .26, bend));
    if (paint > .47 && paint < .53) c = mix(vec3(.018, .035, .012), vec3(.060, .085, .020), step(.5, patch_)); else if (paint > .53) c = vec3(.030, .026, .034);
    // Above the water it shines wet along one side.
    s.roughness = mix(.45, .25, i.instance.y); s.baseColor = c; s.occlusion = mix(.25, 1., smoothstep(0., .85, open)); s.specular = open;
}
