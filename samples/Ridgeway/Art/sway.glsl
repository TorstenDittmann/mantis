// Bends plants with the scene's wind and away from what walks through them, takes them through the year, and shrinks
// each one before the distance at which it disappears, so none pops.
//
// uv.x is the place of a leaf in the order of falling. It is negative on wood, stems and whatever never falls. stem.z
// says what the season does, and cycle holds the numbers for it:
// 0 nothing
// 1 leaves turn to the color in cycle and fall. With cycle.w they also make way for the sight of the courier.
// 2 grass turns to the color in cycle, grows in spring and lies down under the snow by the share in cycle.w
// 3 blossom, flowers and fallen leaves come from cycle.x to cycle.y and go from cycle.z to cycle.w, in parts of the year
void vertex(inout Vertex v, VertexInput i) {
    float scale = length(i.transform[1].xyz), h = max(i.local.y, 0.) / stem.x;
    // The stem bends more towards its top, and branches more towards their ends.
    vec4 amount = scale * bend * vec4(h * h, length(i.local.xz) * h, h, h);
    windBend(v, i, amount, stem.y / sqrt(scale));
    if (stem.z > 2.5) {
        float year = seasonAt(i.origin, i.time).w;
        if (year < cycle.x) year += 1.;
        float share = smoothstep(cycle.x, cycle.y, year) * (1. - smoothstep(cycle.z, cycle.w, year));
        // Fallen leaves lie below the snow, and are still there when it melts.
        if (bend.x == 0.) share *= 1. - smoothstep(.5, .95, turf.w);
        if (i.uv.x < 0.) v.position = mix(i.origin, v.position, share);
        else if (i.uv.x * .98 + .01 >= share) v.position = i.origin;
    } else if (stem.z > 1.5) {
        vec4 season = seasonAt(i.origin, i.time);
        v.color.rgb *= seasonTint(season, -1., cycle.rgb);
        float tall = season.w < .3 ? mix(.6, 1., smoothstep(.04, .24, season.w)) : mix(1., .6, smoothstep(.62, .8, season.w));
        v.position.y = i.origin.y + (v.position.y - i.origin.y) * tall * (1. - cycle.w * turf.w);
    } else if (stem.z > .5 && i.uv.x >= 0.) {
        seasonLeaf(v, i, i.uv.x, cycle.rgb);
        if (cycle.w > 0.) {
            // How near the line of sight to the courier passes the middle of the crown.
            vec3 crown = i.origin + vec3(0., .62 * stem.x * scale, 0.) - i.eye, way = sight.xyz - i.eye;
            float along = clamp(dot(crown, way) / dot(way, way), 0., 1.);
            float open = (1. - smoothstep(2.4 * scale, 4.8 * scale, distance(crown, way * along))) * (1. - smoothstep(.93, 1., along));
            if (i.uv.x < open * .93) v.position = i.origin;
        }
    }
    float left = 1. - distance(i.origin, i.eye) / i.instance.w;
    v.position = i.origin + (v.position - i.origin) * smoothstep(0., .2, left);
}
