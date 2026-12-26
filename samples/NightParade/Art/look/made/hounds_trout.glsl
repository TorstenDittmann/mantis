// Noise that is finer than about a hundredth of the picture is left out, so that surfaces keep their large shapes and lose their grain.
float soften(vec2 p) { vec2 w = fwidth(p); return mix(noise2(p), .5, smoothstep(.02, .09, max(w.x, w.y))); }
#define softly(t, u) textureGrad(t, u, dFdx(u) * 14., dFdy(u) * 14.)
// A trout of mountain streams. UV along the body and from belly to back. Vertex color x: 0 skin, .5 fin, 1 eye.
void detailed(inout Surface s, SurfaceInput i) {
    float own = i.instance.w; vec2 p = i.uv; vec3 n = normalize(i.normal); if (dot(n, i.view) < 0.) n = -n; vec3 c; float rough = .28;
    if (i.color.x > .75) {
        float r = i.color.y; c = r < .55 ? vec3(.004) : mix(vec3(.42, .27, .06), vec3(.03, .025, .02), smoothstep(.72, .95, r)); rough = .06; s.metallic = 0.;
    } else if (i.color.x > .25) {
        float ray = abs(sin(p.x * 3.1416)); c = mix(vec3(.10, .080, .042), vec3(.24, .16, .075), i.color.y) * (.55 + .6 * ray); c = mix(c, vec3(.36, .28, .18), smoothstep(.86, .97, i.color.y) * .5) * .62; rough = .4; s.translucency = c * .6; s.metallic = 0.;
    } else {
        float len = p.x, up = p.y; vec2 q = vec2(len * 20.5, up * 6.) + own * 13.;
        // Back, flank and belly run into each other without a line.
        float back = smoothstep(.60, .93, up + .06 * (soften(q * 2.3) - .5)), belly = smoothstep(.33, .10, up);
        c = mix(vec3(.30, .27, .20), vec3(.022, .023, .012), back); c = mix(c, vec3(.60, .57, .50), belly);
        // Nine blue-grey ovals on the flank, that every trout of these mountains keeps for life.
        float k = (len - .20) / .083 + .3 * own, id = floor(k), f = fract(k) - .5; float oval = length(vec2(f / .30, (up - .50 - .03 * sin(id * 7. + own * 20.)) / (.20 + .05 * sin(id * 3.1)))); float marks = smoothstep(1.15, .75, oval) * step(.19, len) * step(len, .95); c = mix(c, vec3(.075, .090, .105), marks * .72);
        c = mix(c, vec3(.46, .17, .11), .38 * exp(-pow((up - .47) / .045, 2.)) * smoothstep(.2, .35, len));
        // Black freckles on the back, orange ones low on the flank.
        vec2 g = vec2(len * 46., up * 15.) + own * 31.; vec2 cell = floor(g); float h = soften(cell * 7.31 + 3.7), hx = soften(cell * 3.17 + 9.1), hy = soften(cell * 5.93 + 1.3); float dot_ = smoothstep(.27, .17, length(fract(g) - .5 - .45 * (vec2(hx, hy) - .5)));
        c = mix(c, vec3(.012, .011, .010), dot_ * step(.42, h) * smoothstep(.56, .68, up) * .9); c = mix(c, vec3(.55, .20, .04), dot_ * step(.55, h) * smoothstep(.34, .40, up) * smoothstep(.56, .50, up) * step(.2, len) * .75);
        // Scales too fine to count, and the edge of the gill.
        float net = length(fwidth(p)); float scale = (.5 + .5 * sin(len * 700. + sin(up * 170.) * 1.5)) * smoothstep(.004, .001, net); c *= 1. + .16 * (scale - .5);
        float gill = len - .185 - .05 * (.25 - pow(up - .48, 2.) * 1.6); c *= 1. - .6 * exp(-gill * gill / .00002) * smoothstep(.15, .25, up) * smoothstep(.85, .7, up); if (gill < 0.) c = mix(c, vec3(.20, .16, .085), .35 * (1. - belly));
        float mouth = up - .43 + len * .9; c *= 1. - .75 * exp(-mouth * mouth / .0006) * step(len, .075);
        c *= .85; s.metallic = .45 * (1. - back) * (1. - belly * .5) * step(0., gill) * (1. - marks * .5); rough = mix(.24, .34, back);
    }
    s.baseColor = c; s.roughness = rough; s.normal = n; s.alpha = 1.;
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
