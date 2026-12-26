// Noise that is finer than about a hundredth of the picture is left out, so that surfaces keep their large shapes and lose their grain.
float soften(vec2 p) { vec2 w = fwidth(p); return mix(noise2(p), .5, smoothstep(.02, .09, max(w.x, w.y))); }
#define softly(t, u) textureGrad(t, u, dFdx(u) * 14., dFdy(u) * 14.)
// Winter fur, tawny grey on the back and pale round the face. The map cuts out the hairs and varies them. Vertex color: x from dark (.1) to pale (1), y a number of the lock, z how deep it lies, w the way along it.
//   instance.x: how wet it is. Wet hair is dark, shines and hangs together in spikes.
void detailed(inout Surface s, SurfaceInput i) {
    float one = clamp(s.baseColor.r / i.color.x, 0., 1.), along = clamp(i.color.w, 0., 1.), dice = i.color.y, tone = (i.color.x - .1) / .9, deep = fract(i.color.z) / .9, wet = clamp(i.instance.x, 0., 1.);
    vec3 dark = mix(vec3(.050, .035, .024), vec3(.110, .078, .052), one), tawny = mix(vec3(.115, .084, .055), vec3(.265, .200, .138), one), pale = mix(vec3(.235, .195, .148), vec3(.53, .465, .375), one);
    vec3 c = tone < .45 ? mix(dark, tawny, tone / .45) : mix(tawny, pale, (tone - .45) / .55);
    // The wool below is grey and dark, the tips are bleached by the sun on the snow.
    c *= mix(vec3(.52, .49, .47), vec3(1.10, 1.06, 1.0), smoothstep(.05, .75, along)) * (.80 + .36 * dice) * mix(.42, 1.06, deep);
    c = mix(c, c * c * 1.1 + c * .22, wet);
    s.baseColor = c; s.roughness = mix(mix(.62, .54, tone), .24, wet); s.metallic = 0.; s.specular = mix(mix(.20, .45, tone), 1., wet); s.occlusion = mix(.35, 1., smoothstep(0., .55, along)) * mix(.55, 1., deep); s.snow *= .45 * (1. - wet) * smoothstep(.35, .95, along);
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
