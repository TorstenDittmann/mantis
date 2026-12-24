// A crystal that is lit from its root. UV runs around it and from the root to the tip, and vertex red differs for each prism.
// The instance has the color of its light, and how far it is cracked in alpha.
//   core  strength of the light, of the edge, and of the flaws inside
void surface(inout Surface s, SurfaceInput i) {
    vec3 v = normalize(i.view), n = normalize(i.normal);
    float facing = clamp(abs(dot(n, v)), 0., 1.), rim = 1. - facing;
    vec3 tint = i.instance.rgb;
    // What the eye meets behind the face, bent as glass bends it.
    vec3 bent = refract(-v, n, .66), q = i.position + bent * .22, deep = i.position + bent * .5;
    float veil = noise2(q.xy * 3.1 + q.z * 2.) * .6 + noise2(deep.zy * 6.3 + deep.x * 4. + 3.) * .4;
    // Flat flaws lie inside, across the prism. They flash when the eye moves.
    float flaw = abs(fract(dot(deep, vec3(1.3, 2.1, .9)) + i.color.r * 7.) - .5), cloudy = smoothstep(.35, .75, noise2(deep.xz * 7. + deep.y * 5.));
    float sheet = smoothstep(.10, .0, flaw) * cloudy * smoothstep(.2, .8, facing);
    float up = i.uv.y, root = mix(1., .06, smoothstep(0., .85, up));
    float edge = min(fract(i.uv.x * 6.), 1. - fract(i.uv.x * 6.));
    float ridge = smoothstep(.09, .0, edge);
    float crack = i.instance.a, web = abs(noise2(i.position.xy * 9. + i.position.z * 7.) + noise2(i.position.zy * 8. + i.position.x * 6.) - 1.);
    float broken = crack * smoothstep(.10, .0, web);
    float breath = .9 + .1 * sin(i.time * .8 + i.position.x + i.position.z);
    vec3 pale = mix(tint, vec3(1.), .45), dark = tint * tint;
    s.baseColor = mix(tint, vec3(1.), .1) * .22;
    s.metallic = 0.;
    s.roughness = mix(.07, .5, broken);
    s.normal = normalize(n + .06 * (vec3(noise2(i.position.yz * 11.), noise2(i.position.zx * 11.), noise2(i.position.xy * 11.)) - .5));
    s.emissive = breath * (mix(dark, tint, root) * core.x * (.05 + root * (.25 + 1.1 * veil * veil)) * (.45 + .55 * facing)
        + pale * core.y * (pow(rim, 3.) * .35 + ridge * .22 * (.3 + root)) + pale * core.z * sheet * (.10 + .5 * root) + pale * broken * 4.);
    s.occlusion = 1.;
    s.alpha = 1.;
}
