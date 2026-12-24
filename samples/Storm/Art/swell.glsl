// Moves a grid of water with the waves of Sea.cs. Keep the two in step: python Art/water.py waves writes both tables.
// Each wave is a wave vector, an amplitude and a phase. Water moves in circles, so crests are sharp and troughs are wide.
const int WAVES = 20;
const vec4 SWELL[WAVES] = vec4[WAVES](
// waves
    vec4(-0.018461, -0.002979, 2.500, 6.1633), vec4(-0.021121, 0.002119, 3.600, 1.2850), vec4(-0.024349, -0.000487, 3.900, 3.4792), vec4(-0.027132, 0.006067, 3.000, 3.0387),
    vec4(0.010774, -0.028694, 1.800, 2.2197), vec4(-0.036119, 0.012777, 1.500, 3.7171), vec4(-0.046585, 0.005331, 1.150, 1.4784), vec4(-0.057104, -0.001345, 0.950, 5.0404),
    vec4(-0.066406, 0.021542, 0.780, 5.4496), vec4(-0.067357, -0.053584, 0.630, 0.8090), vec4(-0.033253, 0.101170, 0.510, 2.9347), vec4(-0.130510, -0.010088, 0.420, 1.7414),
    vec4(-0.137825, 0.083425, 0.340, 0.5222), vec4(-0.198277, -0.021749, 0.275, 5.6294), vec4(-0.235154, -0.073587, 0.225, 2.7014), vec4(-0.278899, 0.108331, 0.186, 0.9280),
    vec4(-0.288672, 0.223860, 0.152, 4.2309), vec4(-0.442921, -0.072398, 0.124, 1.2706), vec4(-0.547045, -0.067200, 0.100, 5.6639), vec4(-0.576484, 0.352303, 0.082, 1.3644)
// end
);
const float PI2 = 6.2831853;
// How long ago the water is looked at to see whether it has broken since, and how much of that foam is left.
const float AGO[4] = float[4](0., 1.3, 3., 5.4);
const float LEFT[4] = float[4](1., .8, .52, .27);

// What the ship does to the sea, from Swash.cs: how much higher the water stands, how that changes along X and Z, and how white it is.
vec4 swashAt(vec2 at, vec4 field) {
    ivec2 size = textureSize(swash, 0);
    vec2 cell = (at - field.xy) * field.z - .5;
    float rim = min(min(cell.x, cell.y), min(float(size.x) - 1. - cell.x, float(size.y) - 1. - cell.y));
    if (field.w <= 0. || rim < 2.) return vec4(0.);
    ivec2 first = ivec2(floor(cell));
    vec2 f = fract(cell), f2 = f * f, f3 = f2 * f;
    // Smooth curves through the cells, so that the light on the water shows no squares.
    vec4 x = vec4(1. - 3. * f.x + 3. * f2.x - f3.x, 4. - 6. * f2.x + 3. * f3.x, 1. + 3. * f.x + 3. * f2.x - 3. * f3.x, f3.x) / 6.;
    vec4 z = vec4(1. - 3. * f.y + 3. * f2.y - f3.y, 4. - 6. * f2.y + 3. * f3.y, 1. + 3. * f.y + 3. * f2.y - 3. * f3.y, f3.y) / 6.;
    vec4 dx = vec4(-1. + 2. * f.x - f2.x, -4. * f.x + 3. * f2.x, 1. + 2. * f.x - 3. * f2.x, f2.x) / 2.;
    vec4 dz = vec4(-1. + 2. * f.y - f2.y, -4. * f.y + 3. * f2.y, 1. + 2. * f.y - 3. * f2.y, f2.y) / 2.;
    vec4 sum = vec4(0.);
    for (int b = 0; b < 4; b++)
        for (int a = 0; a < 4; a++) {
            vec4 texel = texelFetch(swash, first + ivec2(a - 1, b - 1), 0);
            float high = (texel.r * 65280. + texel.g * 255.) / 2048. - 16.;
            sum += vec4(high * x[a] * z[b], high * dx[a] * z[b], high * x[a] * dz[b], texel.b * x[a] * z[b]);
        }
    return vec4(sum.x, sum.yz * field.z, sum.w * 1.2) * smoothstep(2., 14., rim);
}

void vertex(inout Vertex v, VertexInput i) {
    // Tiles double in size with the distance. Every other vertex slides onto its neighbor before the next size begins.
    vec2 at = v.position.xz;
    if (i.instance.x < 0.) {
        // Not the sea, but what a wave leaves in the walkway beside the captain. It slops about and drains.
        vec2 off = at - hull.xy, aboard = vec2(dot(off, hull.zw), dot(off, vec2(-hull.w, hull.z)));
        if (wash.w > 0.) {
            // On the open hatches it runs from the starboard rail to port, first as a wall of foam that gets slower and lower, and then as a film that drains.
            float front = 14.5 - 26. * (1. - exp(-wash.z * .70)), behind = aboard.y - front, high = hulltop.x + hulltop.y * aboard.x + hulltop.z * aboard.y + 2.5;
            float lumps = .72 + .28 * sin(aboard.x * 1.1 + 3. * sin(aboard.y * .7 + wash.z)) * sin(aboard.y * 1.6 + i.time * 1.9);
            float wall = 1.55 * smoothstep(-1.4, .5, behind) * exp(-max(behind, 0.) / 3.6) * smoothstep(-13.4, -11., aboard.y) * lumps;
            float film = .16 * smoothstep(-.5, 1.5, behind) * exp(-max(wash.z - 2.2, 0.) * .75) * (.7 + .3 * sin(aboard.x * 2.3 + i.time * 1.1) * sin(aboard.y * 1.9 + i.time * .8));
            float all = (wall * exp(-max(wash.z - 1.2, 0.) * 1.3) + film) * smoothstep(17., 13., abs(aboard.x - wash.x));
            // The hatches end before the raised deck and at both sides. Water falls over their edges, and none of it hangs in the air behind them.
            vec2 low = vec2(43.85, aboard.x < 57.5 ? -12.5 : -10.), brink = clamp(aboard, low, vec2(71.15, -low.y)), over = aboard - brink;
            float past = length(over), drop = min(max(past - .7, 0.) * 4., 2.45);
            bool dry = all < .03 || aboard.x > 57. && aboard.x < 58. && abs(aboard.y) > 9.1;
            brink += (dry ? -.2 : .08) * sign(over);
            v.position = vec3(hull.x + hull.z * brink.x - hull.w * brink.y, high + (dry ? -2.7 : all - drop), hull.y + hull.w * brink.x + hull.z * brink.y);
            v.normal = normalize(vec3(.12 * cos(aboard.x * 2.3 + i.time * 1.1) + sign(over.x) * drop, 1., sign(over.y) * drop + .3 * smoothstep(-1.4, .5, behind) - .3 * smoothstep(.5, 3., behind)));
            v.color = vec4(clamp(.22 + .75 * smoothstep(-1.4, .2, behind) * exp(-max(behind, 0.) / 5.) + .2 * drop, 0., 1.), 0., 0., 0.);
            return;
        }
        float place = (aboard.x - wash.x) / 24., deck = hulltop.x + hulltop.y * aboard.x + hulltop.z * aboard.y, across = aboard.y * wash.y;
        float edge = smoothstep(11.0, 12.2, across) * smoothstep(15.95, 15.5, across);
        float film = wash.z * exp(-place * place) * edge * (.80 + .20 * sin(aboard.x * .9 + i.time * .6) + .12 * sin(aboard.x * 2.3 + aboard.y * 1.9 + i.time * 1.1) + .10 * sin(aboard.x * 4.1 - aboard.y * 3.3 + i.time * 1.7));
        v.position = vec3(at.x, deck + (film > .03 ? film : -1.), at.y);
        v.normal = normalize(vec3(.10 * cos(aboard.x * 2.3 + i.time * 1.1), 1., .10 * sin(aboard.x * 1.7 + i.time * .8)));
        v.color = vec4(.24 + .16 * sin(aboard.x * 1.7 + i.time * .6), 0., 0., 0.);
        return;
    }
    float cells = i.instance.x;
    float away = distance(at, i.eye.xz);
    float slide = clamp((away - i.instance.y) / (i.instance.z - i.instance.y), 0., 1.);
    vec2 odd = fract(i.local.xz * cells * .5 + .001) * 2.;
    at -= step(.5, odd) * i.instance.w * slide;

    float calm = sea.x * mix(1., sea.w, smoothstep(sea.y, sea.z, at.x));
    // Waves that the grid cannot carry fade out.
    float gap = max(i.instance.w * (1. + slide), away * .008);
    vec3 moved = vec3(0.);
    vec2 slope = vec2(0.);
    // Squeeze of the water along X, along Z and across, now and at the times above.
    vec3 squeeze[4] = vec3[4](vec3(0.), vec3(0.), vec3(0.), vec3(0.));
    for (int w = 0; w < WAVES; w++) {
        vec4 wave = SWELL[w];
        float k = length(wave.xy);
        float speed = sqrt(9.81 * k);
        float a = wave.z * calm;
        float fade = smoothstep(2.2, 5., PI2 / (k * gap));
        vec2 d = wave.xy / k;
        float now = dot(wave.xy, at) - speed * i.time + wave.w;
        float s = sin(now), c = cos(now);
        moved += fade * a * vec3(-d.x * s, c, -d.y * s);
        slope -= fade * a * wave.xy * s;
        vec3 dd = a * k * vec3(d.x * d.x, d.y * d.y, d.x * d.y);
        squeeze[0] += dd * c;
        for (int t = 1; t < 4; t++) squeeze[t] += dd * cos(now + speed * AGO[t]);
    }
    // Walls of water break only at their crests. Their faces stay dark.
    vec3 torn[4] = squeeze;
    for (int r = 0; r < 2; r++) {
        vec4 way = r == 0 ? rogue : rogue2, where = r == 0 ? roguewhere : rogue2where;
        if (way.w <= 0.) continue;
        float k = way.z, speed = sqrt(9.81 / k);
        float along = dot(way.xy, at) - where.x, across = dot(vec2(-way.y, way.x), at) - where.y;
        float side = exp(-across * across * where.w);
        for (int t = 0; t < 4; t++) {
            float l = along + speed * AGO[t];
            float a = way.w * calm * side * exp(-l * l * where.z);
            float s = sin(k * l), c = cos(k * l);
            if (t == 0) {
                moved += a * vec3(-way.x * s, c, -way.y * s);
                slope -= a * way.xy * (k * s + 2. * l * where.z * c);
            }
            vec3 dd = a * k * vec3(way.x * way.x, way.y * way.y, way.x * way.y);
            float crest = c * c;
            if (t == 0) squeeze[0] += dd * c;
            if (c > 0.) torn[t] += dd * .82 * crest * crest;
        }
    }
    float broken = 0.;
    for (int t = 0; t < 4; t++) {
        float open = (1. - torn[t].x) * (1. - torn[t].y) - torn[t].z * torn[t].z;
        broken = max(broken, LEFT[t] * clamp((.66 - open) * 2.4, 0., 1.));
    }
    v.position = vec3(at.x, 0., at.y) + moved;
    vec3 sideways = vec3(1. - squeeze[0].x, slope.x, -squeeze[0].z), onward = vec3(-squeeze[0].z, slope.y, 1. - squeeze[0].y);
    v.normal = cross(onward, sideways);
    if (v.normal.y < .05) v.normal = vec3(-slope.x, 1., -slope.y);
    vec4 thrown = swashAt(v.position.xz, i.data);
    float bare = v.position.y;
    if (thrown.w > .01) {
        // Water that has been thrown up is torn into lumps, and its crest leans to the steep side.
        float lumps = textureLod(foam, v.position.xz / 23. + i.time * .012, 1.).a * .65 + textureLod(foam, v.position.zx / 9.7 - i.time * .02, 1.).a * .35 - .5;
        thrown.x += lumps * 2.6 * smoothstep(.25, .9, thrown.w) * smoothstep(90., 30., away * .5);
        v.position.xz += thrown.yz * 2.2;
    }
    v.position.y += thrown.x;
    v.normal = normalize(v.normal) - vec3(thrown.y, 0., thrown.z) * max(normalize(v.normal).y, .3);
    // The ship pushes the sea out of the way. Inside its outline the water stays under the deck. Where a wave stands
    // higher than the deck it runs over it, and gets shallower toward the middle.
    vec2 off = v.position.xz - hull.xy;
    vec2 aboard = vec2(dot(off, hull.zw), dot(off, vec2(-hull.w, hull.z)));
    float bow = clamp((aboard.x - 40.) / 62., 0., 1.);
    float side = 15.2 * pow(max(1. - pow(bow, 2.2), 0.), .8) - abs(aboard.y);
    if (hulltop.w > 0. && side > 0. && aboard.x > -103. && aboard.x < 101.) {
        float deck = hulltop.x + hulltop.y * aboard.x + hulltop.z * aboard.y + 3.2 * smoothstep(76.2, 77.2, aboard.x);
        // Only a wave that is high enough by itself comes aboard, not the water that the hull throws up.
        float over = bare - deck;
        over += aboard.x > 77. ? thrown.x * smoothstep(0., 1.5, over) : min(thrown.x, 0.);
        if (hulltop.w > 1.5 && aboard.x < 77.) over = min(over, 0.);
        float run = clamp(over, 0., aboard.x > 77. ? 3.5 : 1.3) * exp(-side * (aboard.x > 77. ? .10 : .85));
        // A crest that is much higher than the bow buries it.
        if (aboard.x > 77.) run = mix(run, over, smoothstep(2.2, 5.5, over));
        v.position.y = min(v.position.y, deck + mix(-2.5, run, smoothstep(.2, 1.1, over)));
        v.normal = mix(vec3(0., 1., 0.), normalize(v.normal), .3);
        broken = max(broken, over > 0. ? .50 : 0.);
    }
    else if (hulltop.w > 0. && side > -44. && thrown.x > 0.) {
        // At the bow the rail is higher, and a wave that buries it is thrown aside in full.
        float fore = smoothstep(75., 78., aboard.x), low = hulltop.x + hulltop.y * aboard.x + hulltop.z * aboard.y - 1.1 - .5 * side + 4.2 * fore + 24. * smoothstep(-90., -106., aboard.x);
        float brim = max(bare + thrown.x * fore * smoothstep(-1., 2., bare - low), low);
        float spare = clamp(.5 + .5 * (v.position.y - brim) / 1.2, 0., 1.);
        v.position.y = max(bare, mix(v.position.y, brim, spare) - 1.2 * spare * (1. - spare));
    }
    if (hulltop.w > 0. && side <= 0. && side > (hulltop.w > 1.5 ? -44. : -14.)) {
        // A wave that stands over the rail leans on the ship like a hill, not like a wall: what is higher is in the air by now.
        // Where the deck stays free, the hill starts below the rail.
        vec2 lean = hulltop.w > 1.5 ? vec2(-2.6, .24) : vec2(.7, .62);
        float hill = hulltop.x + hulltop.y * aboard.x + hulltop.z * aboard.y + lean.x - lean.y * side + 24. * (smoothstep(64., 80., aboard.x) + smoothstep(-90., -106., aboard.x));
        float much = smoothstep(-1.6, 1.6, v.position.y - hill), way = aboard.y < 0. ? -1. : 1.;
        v.position.y = mix(v.position.y, hill, much) - 1.6 * much * (1. - much) * .6;
        v.normal = normalize(mix(normalize(v.normal), normalize(vec3(lean.y * hull.w * way, 1., -lean.y * hull.z * way)), much * .8));
    }
    if (hulltop.w > 0.) {
        // A wave that stands over the rail is white where it breaks on it.
        float rail = v.position.y - hulltop.x - hulltop.y * aboard.x - hulltop.z * aboard.y;
        broken = max(broken, .52 * smoothstep(-1.2, .8, rail) * smoothstep(-7., -.5, side) * step(side, .5) * smoothstep(-104., -96., aboard.x) * smoothstep(104., 98., aboard.x));
    }
    v.color = vec4(broken, moved);
}
