// The glass of the planes. UV runs from 0 to 1 over each pane, and the vertex color says how wide and high it is in metres (r, g) and whether it is one of the pilot's (b).
//   frost   how far it has crept in from the edges, breath on it, scratches by ice, light in it
float cloud(vec2 p) { return .5 * noise2(p) + .3 * noise2(p * 2.1 + 7.1) + .2 * noise2(p * 4.4 + 2.3); }
float fern(vec2 p) { float a = noise2(p * 3. + 2. * noise2(p * 1.3)), b = abs(noise2(p * 13. + 6. * a) - .5) * 2., c = abs(noise2(p * 34. + 9. * a) - .5) * 2.; return clamp(1. - .75 * b - .45 * c + .2 * a, 0., 1.); }
void surface(inout Surface s, SurfaceInput i) {
    vec2 q = i.uv, m = i.color.rg * 2.; vec2 at = q * m; float edge = min(min(q.x, 1. - q.x) * m.x, min(q.y, 1. - q.y) * m.y), low = q.y * m.y;
    float grown = frost.x * .42, reach = edge + .05 * (cloud(at * 9.) - .5) + .10 * (cloud(at * 3.) - .5) + .10 * low, ice = smoothstep(grown, grown * .35 - .012, reach); float leaf = fern(at * 2.6 + i.color.b * 7.);
    float white = ice * mix(.45, 1., leaf) + smoothstep(grown * 1.5 + .02, grown * .8, reach) * leaf * leaf * .55 * step(.01, frost.x);
    float mist = frost.y * i.color.b * smoothstep(.36, .05, length((q - vec2(.42, .40)) * m)) * (.7 + .3 * cloud(at * 14.));
    float scratch = frost.z * smoothstep(.985, 1., noise2(vec2(at.x * 260. + at.y * 90., at.y * 9.))) * .35, dust = .02 + .05 * cloud(at * 5.) * (1. - edge);
    float cover = clamp(white * .93 + mist * .55 + scratch + dust, 0., 1.);
    s.baseColor = mix(vec3(.55, .60, .62), vec3(.86, .90, .95), clamp(white + mist, 0., 1.)); s.roughness = mix(.05, .75, clamp(white * 1.4 + mist, 0., 1.)); s.metallic = 0.; s.translucency = vec3(.75, .82, .9) * clamp(white + mist, 0., 1.);
    float slope = max(1. - abs(dot(normalize(i.normal), i.view)), 0.); s.alpha = clamp(cover + .10 * slope * slope * slope, 0., 1.); s.normal = normalize(i.normal);
}
