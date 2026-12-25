// Ice that has grown drop by drop: clear at the tip, white inside, with rings where it stopped for a night, and cracks that catch the light.
//   color R how white it is, G how fast water runs down over it, or is all there is
// The noise is asked at turned and bent places, because a grid of squares shows in anything as smooth as ice.
float cloud(vec2 p) { p = vec2(.80 * p.x - .60 * p.y, .60 * p.x + .80 * p.y); p += .45 * vec2(noise2(p * 1.3 + 4.), noise2(p.yx * 1.3 + 11.)); return .52 * noise2(p) + .28 * noise2(p.yx * 2.17 + 7.1) + .20 * noise2(p * 4.63 + 2.3); }
void surface(inout Surface s, SurfaceInput i) {
    vec3 p = i.position, n = normalize(i.normal), side = normalize(vec3(n.z, 0., -n.x) + 1e-5); float along = dot(vec2(p.x, p.z), normalize(vec2(.83, .56))) + .4 * dot(n.xz, vec2(.56, -.83)), runs = i.color.g, y = p.y + runs * 5.5 * i.time, close = 1. - smoothstep(4., 18., distance(p, cameraPosition()));
    float deep = cloud(vec2(along * 5., p.y * 1.1)), grown = cloud(vec2(along * 15., y * 2.6 + 9.)), ring = cloud(vec2(p.y * 21., along * 1.7)), milk = clamp(i.color.r * (.25 + 1.0 * deep + .45 * (grown - .5)), 0., 1.), rim = pow(1. - abs(dot(n, i.view)), 2.5);
    float crack = (1. - smoothstep(.0, .022, abs(noise2(vec2(along * 2.3 + p.y * .9, p.y * .55 + 31.)) - .5))) * smoothstep(.45, .7, deep) * close * (1. - runs) * i.color.r;
    s.baseColor = mix(vec3(.10, .19, .24), vec3(.72, .80, .86), clamp(milk + .45 * rim + .22 * crack, 0., 1.)); s.normal = normalize(n + vec3(0., (ring - .5) * .45 * (1. - runs), 0.) + side * (grown - .5) * (.35 + .5 * runs) * close); s.roughness = mix(.05, .36, milk); s.metallic = 0.; s.alpha = 1.;
    s.translucency = vec3(.42, .56, .64) * (1. - .5 * milk); s.specular = 1.; if (runs > 0.) s.snow = 0.;
}
