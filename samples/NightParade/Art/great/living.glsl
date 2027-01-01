// A beast that was let out of its scroll: only ink on paper, and it moves. Whatever body wears this keeps its form and loses its colours.
//= HAND vec4(1.4, 3.6, .8, .22) HOLD .05
//   instance: x 1 the skin of the ape, 2 the kappa, 3 something that is red all over, 4 fur; y how dry the ink is, z and w where its middle is in the world
float cloud(vec2 p) { return .6 * noise2(p) + .4 * noise2(p * 2.3 + 5.1); }
void surface(inout Surface s, SurfaceInput i) {
    vec3 n = normalize(i.normal), v = normalize(i.view), p = i.position - vec3(i.instance.z, 0., i.instance.w); float faces = clamp(abs(dot(n, v)), 0., 1.), up = n.y * .5 + .5;
    // Three washes: bare paper where it is turned to the light, grey, and black in the folds and around the rim. A dry brush leaves streaks between them.
    float grain = cloud(vec2(atan(p.x, p.z) * 5., p.y * 3.4)), streak = noise2(vec2(p.y * 46. + 3. * p.x, (p.x + p.z) * 7.)), light = .62 * up + .48 * faces + .34 * (grain - .5) - .10;
    float pale = smoothstep(.60, .66, light + .10 * (streak - .5)), deep = 1. - smoothstep(.36, .42, light + .16 * (streak - .5));
    vec3 paper = vec3(.60, .54, .41), grey = vec3(.115, .110, .125), black = vec3(.014, .013, .017), c = mix(mix(grey, paper, pale), black, deep);
    // Vermilion only where the painter wanted one to look: the face, the eyes, the tongue.
    float kind = floor(i.instance.x + .5), red = 0.;
    if (kind == 1.) { float what = floor(i.color.z + .5); red = what < .5 ? smoothstep(.40, .60, i.color.x) : what == 2. || what == 5. ? 1. : 0.; if (what == 3.) c = paper; }
    else if (kind == 2.) red = step(3.6, i.color.w) * step(i.color.w, 5.4); else if (kind == 3.) red = 1.;
    c = mix(c, mix(vec3(.52, .045, .018), vec3(.17, .010, .010), deep * .8), red);
    if (i.instance.y > 0. && cloud(vec2(p.x + p.z, p.y) * 9. + 3.) < i.instance.y) discard;
    s.baseColor = c; s.metallic = 0.; s.roughness = .9; s.specular = .2; s.translucency = vec3(0.); s.scatter = vec3(0.); s.alpha = 1.;
}
