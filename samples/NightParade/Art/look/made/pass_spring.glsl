// Noise that is finer than about a hundredth of the picture is left out, so that surfaces keep their large shapes and lose their grain.
float soften(vec2 p) { vec2 w = fwidth(p); return mix(noise2(p), .5, smoothstep(.02, .09, max(w.x, w.y))); }
#define softly(t, u) textureGrad(t, u, dFdx(u) * 14., dFdy(u) * 14.)
// Hot water: nearly black where it is deep, green and milky at its edge, and never quite still. The vertex normal looks sideways, so no snow stays on it.
//   uv  the way it flows, times how fast.  color R how near the edge is, G how much it boils
//   instance w: 1 less how far the night of ice has come, from the end of the street of Yunomori to the pool, as in snow.glsl
float cloud(vec2 p) { return .55 * soften(p) + .3 * soften(p * 2.13 + 7.1) + .15 * soften(p * 4.37 + 2.3); }
float feather(vec2 p) { vec2 q = p + .35 * vec2(soften(p * 1.7), soften(p * 1.7 + 9.)); float a = abs(fract(q.x * 2.3 + .25 * soften(q * 3.)) - .5), b = abs(fract(q.y * 9. + a * 5.) - .5); return smoothstep(.10, .0, a) + smoothstep(.16, .02, b) * smoothstep(.5, .05, a) * .8; }
void detailed(inout Surface s, SurfaceInput i) {
    vec2 p = i.position.xz - i.uv * i.time, slope = vec2(0.); float t = i.time, away = distance(i.position, cameraPosition());
    for (int k = 0; k < 5; k++) { float f = float(k), size = 5. * pow(1.8, f); vec2 way = vec2(cos(f * 2.4 + .6), sin(f * 2.4 + .6)); slope += way * cos(dot(p, way) * size + t * sqrt(9.8 * size) * .3 + 6. * soften(p * 1.7 + f * 3.)) * .013; }
    // The spring comes up in rings that wander.
    for (int k = 0; k < 2; k++) { float f = float(k); vec2 at = i.position.xz - vec2(soften(vec2(f * 7.1, floor(t * .5 + f * .5))) - .5, soften(vec2(floor(t * .5 + f * .5), f * 3.3)) - .5) * 1.4; float r = length(fract(at * .35) - .5) / .35; slope += normalize(fract(at * .35) - .5 + .001) * .06 * i.color.g * sin(r * 40. - t * 9.) * exp(-r * 3.); }
    float calm = 1. / (1. + .010 * away * away), edge = i.color.r, scum = smoothstep(.62, .74, soften(p * 3.1 + 1.) * .6 + soften(p * 11.) * .25 + .30 * edge);
    s.baseColor = mix(vec3(.006, .015, .014), vec3(.055, .095, .080), edge * edge); s.baseColor = mix(s.baseColor, vec3(.20, .23, .21), scum * edge * .5);
    s.normal = normalize(vec3(-slope.x * calm, 1., -slope.y * calm)); s.roughness = .05 + .2 * scum * edge; s.metallic = 0.; s.alpha = 1.; s.occlusion = 1.; s.puddles = 0.; s.specular = 1.;
    // Black ice, with white in it where air has frozen in, and a white line where it still grows.
    float ice = 1. - i.instance.w; if (ice > .001) {
        vec2 g = i.position.xz; float come = ice * 1.12 - clamp((-1439. - g.x) / 60., 0., 1.) - .10 * (cloud(g * 1.6) - .5) - .035 * feather(g * 1.3), over = smoothstep(0., .008, come), rim = over * (1. - smoothstep(.004, .016, come)), fine = 1. - smoothstep(4., 16., away);
        float flower = clamp(feather(g * 1.9) * .6 + feather(g.yx * 3.1 + 4.) * .5, 0., 1.), white = clamp(.25 + .55 * cloud(g * .9 + 3.) + .45 * flower * fine, 0., 1.);
        s.baseColor = mix(s.baseColor, mix(mix(vec3(.020, .040, .050), vec3(.42, .52, .58), white * white), vec3(.80, .85, .90), rim * .6), over); s.roughness = mix(s.roughness, mix(.09, .35, white), over);
        s.normal = normalize(mix(s.normal, normalize(vec3((soften(g * 7.) - .5) * .07, 1., (soften(g * 7. + 5.) - .5) * .07)), over));
    }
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
