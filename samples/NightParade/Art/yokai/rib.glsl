//= HAND vec4(1.5, 4.2, .5, .16) HOLD .75
// A root in the house of the kappa: only colour, in long strokes that run along it. The UV is metres round it and along it, the color is painted by hand, alpha 1 is for the strokes.
#define STROKE_ALONG vec2(1.)
void surface(inout Surface s, SurfaceInput i) {
    vec3 c = i.color.rgb; float vein = noise2(vec2(i.uv.x * 9., i.uv.y * .8));
    s.baseColor = c * mix(vec3(.60, .58, .66), vec3(1.15, 1.02, .88), smoothstep(.40, .60, vein)); s.normal = normalize(i.normal); s.roughness = .82; s.metallic = 0.; s.specular = .35; s.alpha = 1.;
}
