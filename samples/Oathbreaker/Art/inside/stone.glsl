// Cut stone. The vertex color carries the point in the stone's own bed in metres and the stone's number, UV how open the
// point lies and how sharp the edge is there, both measured by quarry.cs. Each instance adds
//   i.instance  x seed, y soot, z dust or frost on what faces up, below zero how much feet have polished a floor down its middle, w wet up to one, and above one how far it has cracked,
//              plus ten for every sixteenth of it that fades, while it falls through the player's view
//   tone   rgb of clean stone, roughness
//   worn    x grime in the hollows, y rubbed edges, z depth of the relief, w how much stones differ
//   shaft direction to the light that falls through the chapel's windows, w how much of the glass's color it carries
//   beam  for every surface of the hall: direction to the light behind the rose window, w how far the morning has come
//   panelight  x how much of the moon or the sun shines at all
//   dust   rgb of what settles on top, height in metres below which damp climbs the wall, none at zero
// The color that a pane gives to the light, without its darkness: the bars throw their own shadows. A shine on the stone would wash it out,
// so colored stone is dull.
vec3 stained(vec3 g) { return pow((g + .03) / (max(g.r, max(g.g, g.b)) + .03), vec3(1.7)) * .50 + .03; }
// How much of a pane's color lies here: none from the lead and the stone around it, and none while that light is out or comes another way.
float colored(vec4 g, vec3 to) { return g.a * smoothstep(.04, .14, max(g.r, max(g.g, g.b))) * panelight.x * step(.9995, dot(normalize(sun.xyz), to)); }
float hash1(float n) { return fract(sin(n * 127.1) * 43758.5453); }
// Where snow has come through the hole in the chapel's roof: x and z of its middle, and how far it reaches along both. ChapelSnow.cs says the same.
const vec4 fallen = vec4(2.6, -24., 5.4, 5.2);
void surface(inout Surface s, SurfaceInput i) {
    vec3 p = i.color.xyz + i.instance.x * vec3(3.17, 1.73, 2.39); float stone = floor(i.color.w + .5), seed = stone * 7.3 + i.instance.x * 13.7;
    float open = clamp(i.uv.x, 0., 1.), bend = i.uv.y; bool mortar = stone < .5;
    vec3 n = normalize(i.normal); bool behind = dot(n, i.view) < 0.; if (behind) n = -n;
    float gone = floor(i.instance.w * .1) * .0625, state = i.instance.w - 160. * gone;

    // The same step on the screen, seen on the stone's bed and in the world.
    vec3 wx = dFdx(i.position), wy = dFdy(i.position), bx = dFdx(p), by = dFdy(p);
    vec3 face = abs(normalize(cross(bx, by) + 1e-12)), blend = pow(face, vec3(5.)); blend /= blend.x + blend.y + blend.z;
    vec3 gx = texture(relief, p.zy).rgb, gy = texture(relief, p.xz).rgb, gz = texture(relief, p.xy).rgb;
    vec3 fx = texture(relief, p.yz * 3.7 + .31).rgb, fy = texture(relief, p.zx * 3.7 + .57).rgb, fz = texture(relief, p.yx * 3.7 + .83).rgb;
    vec3 g = gx * blend.x + gy * blend.y + gz * blend.z, f = fx * blend.x + fy * blend.y + fz * blend.z;
    vec3 far = texture(relief, p.zy * .13).bbb * blend.x + texture(relief, p.xz * .13 + .4).bbb * blend.y + texture(relief, p.xy * .13 + .7).bbb * blend.z; float cloud = far.x;
    vec3 slope = vec3(0., gx.gr * 2. - 1.) * blend.x + vec3(gy.r * 2. - 1., 0., gy.g * 2. - 1.) * blend.y + vec3(gz.rg * 2. - 1., 0.) * blend.z;
    slope += .75 * (vec3(0., fx.rg * 2. - 1.) * blend.x + vec3(fy.g * 2. - 1., 0., fy.r * 2. - 1.) * blend.y + vec3(fz.gr * 2. - 1., 0.) * blend.z);

    // Every stone came from another bed of the quarry.
    float own = hash1(seed) - .5, warm = hash1(seed + 3.1) - .5;
    vec3 c = tone.rgb * (1. + worn.w * own) * mix(vec3(.93, .98, 1.07), vec3(1.07, 1., .91), .5 + warm * worn.w * 2.2);
    c *= .74 + .30 * g.b + .16 * f.b; c *= mix(.80, 1.16, smoothstep(.25, .75, cloud));
    float rough = tone.a + .12 * (.5 - g.b), rubbed = smoothstep(.60, .84, bend + .13 * (f.b - .5) + .10 * (cloud - .5));
    if (mortar) { c = tone.rgb * vec3(.80, .78, .74) * (.7 + .4 * f.b); rough = .97; slope *= 1.3; rubbed = 0.; }

    // Grime gathers where hands, rain and brooms never reach, and runs down in streaks.
    float closed = 1. - open, hollow = clamp((.47 - bend) * 4., 0., 1.);
    float grime = worn.x * smoothstep(.18, .85, closed * 1.05 + .55 * hollow + .5 * (cloud - .5) + .35 * (.5 - g.b));
    float streak = textureLod(relief, vec2((i.position.x + i.position.z) * .15 + i.position.y * .004, i.position.y * .022), 3.4).b; grime = max(grime, worn.x * .42 * smoothstep(.50, .74, streak + .5 * (cloud - .5)) * (1. - abs(n.y)));
    c = mix(c, c * vec3(.20, .17, .15), grime); rough = mix(rough, .92, grime);
    c = mix(c, tone.rgb * 1.42, worn.y * rubbed * (1. - .7 * grime)); rough -= .12 * rubbed * worn.y;
    c *= 1. - .80 * clamp(i.instance.y * (.55 + .9 * cloud), 0., 1.);
    float burst = clamp(state - 1., 0., 1.), wet = state > 1. ? 0. : state;
    if (burst > 0.) {
        // Cracks run where slow noise passes through its middle, wide in the center and as fine as a hair at their ends.
        float v = dot(texture(relief, p.zy * .31 + .2).rgb * blend.x + texture(relief, p.xz * .31 + .6).rgb * blend.y + texture(relief, p.xy * .31 + .1).rgb * blend.z, vec3(0., 0., 1.)) - .5, w = cloud - .5;
        float thin = .030 * smoothstep(-.12, .12, w) * burst, line = max(smoothstep(thin, thin * .35, abs(v)), smoothstep(.020, .007, abs(w)) * .8); c *= 1. - .90 * line; rough = mix(rough, .97, line); c = mix(c, tone.rgb * 1.35, .5 * smoothstep(thin * 3., thin, abs(v)) * (1. - line) * burst); slope *= 1. + line;
    }
    // Water darkens stone and fills its pores.
    float damp = clamp(wet + .75 * smoothstep(dust.a, dust.a - 1.7, i.position.y + 1.4 * (cloud - .5)) * step(.01, abs(dust.a)), 0., 1.) * (.6 + .5 * cloud);
    c *= 1. - .52 * damp; rough = mix(rough, .30 + .22 * f.b, damp * .85); slope *= 1. - .45 * damp;
    // Four hundred years of feet walked down the middle of the hall. They wore the stone smooth and left the joints alone.
    float trodden = clamp(-i.instance.z, 0., 1.) * smoothstep(4.6, 1.2, abs(i.position.x) + 3.4 * (cloud - .5)) * smoothstep(.7, .95, n.y) * smoothstep(.35, .60, open) * (1. - .8 * grime); if (mortar) trodden = 0.;
    rough = mix(rough, .28 + .16 * f.b + .10 * g.b, trodden); slope *= 1. - .62 * trodden; c *= 1. + .10 * trodden;
    // Dust lies on ledges, thin at their edges.
    float lying = max(i.instance.z, 0.) * smoothstep(.55, .92, n.y + .16 * (f.b - .5)) * smoothstep(.72, .50, bend); c = mix(c, dust.rgb * (.8 + .3 * f.b), lying); rough = mix(rough, .95, lying); slope *= 1. - .6 * lying;

    // Snow fills the joints first and leaves the worn middle of a slab for last. The gallery keeps it off what stands below.
    float snow = smoothstep(-.10, .45, 1. - length((i.position.xz - fallen.xy) / fallen.zw) + 1.1 * (cloud - .5) + .5 * (f.b - .5) + (mortar ? .22 : .10 * (.5 - open))) * smoothstep(.50, .82, n.y + .2 * (f.b - .5)) * step(-.3, i.position.y) * (i.position.y < 7.4 ? smoothstep(7.2, 6.7, abs(i.position.x)) : 1.);
    c = mix(c, vec3(.62, .67, .74) * (.80 + .3 * f.b), snow * .85); rough = mix(rough, .80, snow); slope *= 1. - .5 * snow;

    // Where the light has come through the rose, it brings the color of the panes along, blurred by the width of the moon over thirty metres.
    if (shaft.w > 0. && shaft.x > .5) {
        // The chapel: narrow windows in its eastern wall, seven metres apart, with splinters of glass in them.
        vec3 to = normalize(shaft.xyz); vec2 hit = i.position.zy + to.zy * ((9.56 - i.position.x) / to.x); float bay = floor((hit.x + 40.) / 7.), x = hit.x + 36.5 - 7. * bay; vec2 side = vec2(x * .604167 + .5, (15.119 - 12.06 - (hit.y - 12.2) * 1.8125) / 10.219);
        vec4 g = vec4(0.); if (all(greaterThan(side, vec2(0.))) && all(lessThan(side, vec2(1.)))) g = bay == 1. || bay == 2. ? textureLod(rose, side, 4.) : textureLod(lancet, side, 4.);
        float w = shaft.w * colored(g, to); c *= mix(vec3(1.), stained(g.rgb), w * step(0., dot(n, to))); rough = mix(rough, .85, w);
    } else if (shaft.w > 0.) {
        vec3 to = normalize(beam.xyz); vec2 hit = i.position.xy + to.xy * ((-100.6 - i.position.z) / to.z); vec2 pane = (hit - vec2(0., 14.)) / 9.2, side = vec2((abs(hit.x) - 11.5) / 3. + .5, (17.119 - hit.y) / 10.219);
        vec4 g = vec4(0.); if (dot(pane, pane) < .245) { g = textureLod(rose, vec2(.5 + pane.x, .5 - pane.y), 4.); g.a *= smoothstep(.245, .225, dot(pane, pane)); } else if (all(greaterThan(side, vec2(0.))) && all(lessThan(side, vec2(1.)))) g = textureLod(lancet, side, 4.6);
        float w = shaft.w * colored(g, to); c *= mix(vec3(1.), stained(g.rgb), w * step(0., dot(n, to))); rough = mix(rough, .85, w);
    }
    s.baseColor = c; s.alpha = gone <= 0. ? 1. : behind ? 0. : 1. - gone; s.metallic = 0.; s.roughness = clamp(rough, .16, .98); s.occlusion = mix(1., open, .95) * (.78 + .22 * smoothstep(.15, .5, g.b));
    slope *= worn.z; vec3 r1 = cross(wy, n), r2 = cross(n, wx); float det = dot(wx, r1);
    vec3 lift = (r1 * dot(slope, bx) + r2 * dot(slope, by)) * sign(det) / max(abs(det), 1e-14);
    float steep = length(lift); lift *= min(1., .9 / max(steep, 1e-6)); s.normal = normalize(n - lift);
}
