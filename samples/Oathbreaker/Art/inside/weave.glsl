// The lord's velvet: a woven picture on a carpet or a banner that is four hundred years old. The vertex color carries where a point lies on the
// piece in metres, UV how open it is and how close to a frayed edge.
//   i.instance  x seed, y metres that the picture is moved along, z dust, w ash and water
//   extent  metres that the picture covers across and along, z one when the cloth lies on the ground, w how threadbare it is
//   tone   rgb the picture is multiplied by, roughness of the pile
//   shaft  w how much of the rose window's color the light carries, whose direction is in beam
float grain(vec2 p, vec2 dx, vec2 dy) { return .62 * textureGrad(relief, p * .9, dx * .9, dy * .9).b + .38 * textureGrad(relief, p * 3.1 + .4, dx * 3.1, dy * 3.1).b; }
vec3 stained(vec3 g) { return pow((g + .03) / (max(g.r, max(g.g, g.b)) + .03), vec3(1.7)) * .50 + .03; }
void surface(inout Surface s, SurfaceInput i) {
    vec3 p = i.color.xyz, n = normalize(i.normal); if (dot(n, i.view) < 0.) n = -n; float open = clamp(i.uv.x, 0., 1.), rim = clamp(i.uv.y * 2. - 1., 0., 1.), lies = extent.z;
    vec2 m = vec2(p.x, lies > .5 ? p.y - p.z + i.instance.y : -p.y), uv = vec2(m.x / extent.x + .5, m.y / extent.y + (lies > .5 ? .5 : 0.)); vec2 dx = dFdx(m), dy = dFdy(m), home = m * .13 + i.instance.x * vec2(3.1, 1.7);
    vec4 woven = texture(picture, uv); vec3 t = textureGrad(relief, m * 4., dx * 4., dy * 4.).rgb; float cloud = grain(home, dx * .13, dy * .13), fine = grain(home * 5.3 + .2, dx * .7, dy * .7);
    // Boots have walked down the middle. There, on the folds and along every tear only the bare threads are left.
    float walked = lies * smoothstep(1.05, .25, abs(p.x) + .5 * (cloud - .5)), bare = clamp(extent.w * smoothstep(.52, .80, cloud * .55 + fine * .45 + .20 * walked + .30 * rim), 0., .92);
    vec3 pile = woven.rgb * tone.rgb * (.50 + .75 * t.b) * (.72 + .55 * fine), warp = vec3(.115, .078, .055) * (.45 + 1.0 * t.b); float gold = woven.a * (1. - .75 * bare) * smoothstep(.16, .42, cloud + .3 * fine);
    vec3 c = mix(pile, warp, bare); float facing = clamp(dot(n, i.view), 0., 1.); c += woven.rgb * tone.rgb * pow(1. - facing, 3.) * .55 * (1. - gold) * (1. - bare);
    // Smoke has blackened it from the hem up, water has left rings, and dust lies on whatever faces up.
    float dirt = clamp(.55 * smoothstep(.45, .85, 1. - open + .6 * (cloud - .4)) + .55 * walked * smoothstep(.35, .7, fine) + i.instance.w * smoothstep(.35, .75, cloud), 0., .85); c *= 1. - .70 * dirt; gold *= 1. - .6 * dirt;
    float lying = i.instance.z * smoothstep(.55, .95, n.y) * (.35 + .65 * smoothstep(.3, .7, 1. - cloud)) * (1. - .5 * walked); c = mix(c, vec3(.20, .185, .17), .42 * lying); gold *= 1. - .6 * lying;
    float rough = mix(tone.a, .40, gold), light = 1.;
    if (shaft.w > 0.) {
        vec3 to = normalize(beam.xyz); vec2 hit = i.position.xy + to.xy * ((-100.6 - i.position.z) / to.z), pane = (hit - vec2(0., 14.)) / 9.2;
        if (dot(pane, pane) < .245) { vec4 g = textureLod(rose, vec2(.5 + pane.x, .5 - pane.y), 4.); c *= mix(vec3(1.), stained(g.rgb) * 1.6, shaft.w * g.a * panelight.x * step(.9995, dot(normalize(sun.xyz), to)) * smoothstep(.245, .225, dot(pane, pane)) * step(0., dot(n, to))); }
    }
    c *= 1. + .7 * gold;
    s.baseColor = c; s.alpha = 1.; s.metallic = gold * .4; s.roughness = clamp(rough + .1 * dirt, .3, .98); s.occlusion = mix(1., open, .9);
    vec3 wx = dFdx(i.position), wy = dFdy(i.position), r1 = cross(wy, n), r2 = cross(n, wx); float det = dot(wx, r1); vec2 slope = (t.rg * 2. - 1.) * .55 * (1. - .5 * lying);
    vec3 lift = (r1 * dot(slope, dx) + r2 * dot(slope, dy)) * sign(det) / max(abs(det), 1e-14); float steep = length(lift); lift *= min(1., .7 / max(steep, 1e-6)); s.normal = normalize(n - lift);
}
