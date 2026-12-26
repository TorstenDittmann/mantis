// Noise that is finer than about a hundredth of the picture is left out, so that surfaces keep their large shapes and lose their grain.
float soften(vec2 p) { vec2 w = fwidth(p); return mix(noise2(p), .5, smoothstep(.02, .09, max(w.x, w.y))); }
#define softly(t, u) textureGrad(t, u, dFdx(u) * 14., dFdy(u) * 14.)
// A crack in the ice under the snow of a road. Nobody sees it before it opens. Then one looks down between two walls of old blue ice, year upon year, to where there is no light.
//   UV: metres along it, and metres from its middle
//   instance: x where along it it is open, y how far, z w the direction across it on the ground
void detailed(inout Surface s, SurfaceInput i) {
    float along = i.uv.x - i.instance.x, open = i.instance.y; float reach = 2.7 * open, taper = sqrt(max(0., 1. - pow(along / max(reach, .01), 2.)));
    float bend = .34 * (soften(vec2(i.uv.x * .55, 3.)) - .5) + .10 * (soften(vec2(i.uv.x * 2.3, 9.)) - .5), a = i.uv.y - bend, rough = .10 * (soften(vec2(i.uv.x * 3.1, step(0., a) * 7.)) - .5) + .04 * (soften(vec2(i.uv.x * 11., step(0., a) * 5.)) - .5), wide = (.62 + rough) * taper;
    s.metallic = 0.; s.snow = 0.; s.puddles = 0.; float in_ = wide - abs(a); if (abs(along) > reach || in_ < -.16) { s.alpha = 0.; return; }
    if (in_ < 0.) { // The lip: snow that has slid and is about to.
        float lip = smoothstep(-.16, 0., in_), lumps = soften(i.uv * vec2(9., 14.)); s.baseColor = mix(vec3(.80, .85, .92), vec3(.42, .53, .64), lip * lip); s.roughness = .75; s.alpha = smoothstep(.15, .75, lip + .5 * (lumps - .5)) * .9; s.normal = normalize(vec3(i.instance.z, 0., i.instance.w) * -sign(a) * lip * .9 + vec3(0., 1., 0.)); return;
    }
    vec3 ray = -i.view; float side = dot(ray.xz, i.instance.zw), down = max(-ray.y, .02); vec2 dir = vec2(i.instance.w, -i.instance.z); float far = (side > 0. ? wide - a : wide + a) / max(abs(side), .004), depth = far * down, at = i.uv.x + dot(ray.xz, dir) * far;
    // The walls lean toward each other, so that even from straight above there is an end to it.
    depth = min(depth, 7.); float year = soften(vec2(at * .35, depth * 5.5 + .5 * soften(vec2(at * 1.3, depth)))), fine = soften(vec2(at * 4., depth * 17.)), light = exp(-depth * 2.7);
    vec3 ice = mix(vec3(.022, .105, .175), vec3(.16, .34, .44), smoothstep(.35, .75, year) * .7 + .25 * fine); ice = mix(ice, vec3(.70, .78, .86), smoothstep(.34, .0, depth + .25 * (fine - .5)));
    s.baseColor = ice * light; s.roughness = mix(.28, .9, exp(-depth * 3.)); s.occlusion = light; s.alpha = 1.; vec3 wall = vec3(-sign(side) * i.instance.z, .15, -sign(side) * i.instance.w); s.normal = normalize(wall + .35 * vec3(year - .5, fine - .5, year - fine));
    // A little of the sky comes through the ice itself.
    s.emissive = vec3(.0016, .0065, .010) * exp(-depth * .8) * (.5 + year);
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
