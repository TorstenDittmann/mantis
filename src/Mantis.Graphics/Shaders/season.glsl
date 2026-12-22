// Seasons for project vertex functions and for the cards of impostors. Follows wind.glsl, whose block also holds the
// season: behind the number of contacts come the part of the year, the spread and 1, or zeros without Scene.Season.
// Matches Mantis.Core.Season and PlantSeason.
// impostor.glsl repeats the color.
const vec3 mantisYoungLeaf = vec3(1.45, 1.3, .7);
// For the plant that stands at root: the share of its leaves, how far they have turned, how young they are, and its own
// part of the year since the first day of spring.
vec4 seasonAt(vec3 root, float time) {
    vec4 season = mantisWind[mantisWindFrame(time) + 2];
    if (season.w == 0.) return vec4(1., 0., 0., .3);
    float y = season.y + season.z * (2. * mantisWindHash(ivec2(floor(root.xz * 4.)), 283u) - 1.);
    y -= floor(y);
    float leaves = y < .3 ? smoothstep(.03, .13, y) : 1. - smoothstep(.6, .73, y);
    float turned = y < .3 ? 1. - smoothstep(.95, 1.03, y + 1.) : y < .8 ? smoothstep(.47, .62, y) : 1. - smoothstep(.95, 1.03, y);
    float young = y < .3 ? 1. - smoothstep(.08, .27, y) : y < .9 ? 0. : 1.;
    return vec4(leaves, turned, young, y);
}
// What to multiply the color of a summer leaf by. Leaves that fall first, with an order near 1, also turn first.
vec3 seasonTint(vec4 season, float order, vec3 autumn) {
    float turned = clamp(season.y * 1.6 - .6 * clamp(1. - order, 0., 1.), 0., 1.);
    return mix(mix(vec3(1.), mantisYoungLeaf, season.z), autumn, turned);
}
// Color a leaf and take it away once it has fallen. order is its place from 0 to 1, equal for all its vertices. Leaves
// with a high order fall first and sprout last, and those with a negative one never fall. Call it after windBend.
void seasonLeaf(inout Vertex v, vec3 root, float order, vec3 autumn, float time) {
    vec4 season = seasonAt(root, time);
    v.color.rgb *= seasonTint(season, order, autumn);
    if (order >= 0. && order * .998 + .001 >= season.x) v.position = root;
}
void seasonLeaf(inout Vertex v, VertexInput i, float order, vec3 autumn) {
    seasonLeaf(v, i.origin, order, autumn, i.time);
}
