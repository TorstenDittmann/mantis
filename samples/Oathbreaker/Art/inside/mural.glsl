// A painting on lime plaster that is four hundred years old. The vertex color carries where a point lies on the wall in metres, UV how open it is and
// how close to a broken edge. The picture's alpha is one half on paint, more on gold, and less where a blade has scratched through it.
//   i.instance  x seed, y soot
//   extent  metres that the picture covers along the wall and upward, z the height at which it begins, w where it starts along the wall. It climbs with the stairs
//   tone   rgb the paint is multiplied by, roughness
float climbed(float x) { return clamp((x + 2.5) / 3., 0., 2.); }
void surface(inout Surface s, SurfaceInput i) {
    vec3 n = normalize(i.normal); if (dot(n, i.view) < 0.) n = -n; float open = clamp(i.uv.x, 0., 1.), rim = clamp(i.uv.y * 2. - 1., 0., 1.);
    vec2 m = i.color.xy, dx = dFdx(m), dy = dFdy(m); float up = m.y - climbed(m.x) - extent.z; vec2 uv = vec2((m.x - extent.w) / extent.x, 1. - up / extent.y), home = m + i.instance.x * vec2(5.3, 2.9);
    vec3 wall = textureGrad(relief, home * .625, dx * .625, dy * .625).rgb, fine = textureGrad(relief, home.yx * 2.1 + .37, dx.yx * 2.1, dy.yx * 2.1).rgb;
    float cloud = textureGrad(relief, home * .11 + .2, dx * .11, dy * .11).b, patches = textureGrad(relief, home * .29 + .6, dx * .29, dy * .29).b;
    vec4 paint = texture(picture, uv); float gold = clamp(paint.a * 2. - 1., 0., 1.), cut = clamp(1. - paint.a * 2., 0., 1.);
    // Where paint has let go the bare lime shows: along cracks, in scabs, and in whole clouds.
    float worn = .50 * wall.b + .28 * fine.b + .42 * (patches - .5) + .30 * (cloud - .5), gone = smoothstep(.23, .19, worn), thin = smoothstep(.46, .24, worn) * .5;
    float damp = smoothstep(.55, .0, up + .9 * (cloud - .5)), salt = exp(-pow((up - .42 + 1.0 * (cloud - .5)) * 9., 2.)) * smoothstep(.35, .6, fine.b); gone = max(gone, .5 * smoothstep(.50, .75, damp * (.55 + .8 * (1. - fine.b))));
    vec3 lime = vec3(.40, .355, .28) * (.62 + .50 * fine.b) * (.80 + .4 * cloud), c = paint.rgb * tone.rgb; c = mix(c, vec3(dot(c, vec3(.3, .6, .1))) * vec3(1.06, 1., .90), .16); c *= .66 + .30 * fine.b + .32 * wall.b;
    float bare = clamp(max(gone, thin * (1. - .5 * gold)), 0., 1.) * (1. - cut); c = mix(c, lime, bare); c = mix(c, lime * 1.25, smoothstep(.35, .9, rim)); c = mix(c, vec3(.55, .53, .48), .5 * salt);
    c *= 1. - .35 * damp; c *= 1. - .85 * clamp(i.instance.y * (.4 + 1.2 * patches) + .25 * smoothstep(3.2, 4.9, up + climbed(m.x) + 2. * (cloud - .5)), 0., .8);
    float leaf = gold * (1. - bare) * smoothstep(.30, .42, worn);
    s.baseColor = c; s.alpha = 1.; s.metallic = leaf * .75; s.roughness = clamp(mix(tone.a - .30 * damp, .42, leaf), .3, .98); s.occlusion = mix(1., open, .9) * (.8 + .2 * smoothstep(.1, .5, wall.b));
    // The relief of the trowel, the step from paint to lime, and the grooves of the blade.
    float e = .0035; vec2 groove = vec2(texture(picture, uv + vec2(e / extent.x, 0.)).a - texture(picture, uv - vec2(e / extent.x, 0.)).a, texture(picture, uv - vec2(0., e / extent.y)).a - texture(picture, uv + vec2(0., e / extent.y)).a) * step(paint.a, .56);
    vec2 slope = (wall.rg * 2. - 1.) * .9 + (fine.gr * 2. - 1.) * .45 + clamp(groove * 1.6, -.9, .9);
    vec3 wx = dFdx(i.position), wy = dFdy(i.position), r1 = cross(wy, n), r2 = cross(n, wx); float det = dot(wx, r1);
    vec3 lift = (r1 * dot(slope, dx) + r2 * dot(slope, dy)) * sign(det) / max(abs(det), 1e-14); float steep = length(lift); lift *= min(1., .9 / max(steep, 1e-6)); s.normal = normalize(n - lift);
}
