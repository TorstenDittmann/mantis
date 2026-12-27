// Find what a pixel of an impostor's card shows. Follows the fragment programs that draw one: impostorAt blends the
// three views chosen in impostor.vert. Each view is a drawing along parallel lines, so its depth says where the line
// from the eye meets the mesh, and the views agree on one point instead of showing it three times.
layout(location=6) in vec4 cardPlace;
#define cardPoint cardPlace.xyz
layout(location=7) flat in vec4 cardEye;
layout(location=8) flat in vec4 view0;
layout(location=9) flat in vec4 view1;
layout(location=10) flat in vec4 view2;
layout(location=11) flat in vec4 viewColumns;
layout(location=12) flat in vec4 viewRows;
// The color of turned leaves and the share of the crown that leaves still cover.
layout(location=14) flat in vec4 cardAutumn;
struct ImpostorPoint {
    vec3 color;
    float alpha;
    vec3 normal;
    // Occlusion, roughness, metallic and how thin the surface is.
    vec4 material;
    float reach;
};
vec2 impostorTexel(vec2 at, vec2 cell, float lod) {
    // Stay half a texel of the coarser level inside the tile.
    vec2 inset = .5 * exp2(ceil(lod)) / impostorTile.xy;
    return (cell + clamp(at, inset, 1. - inset)) / vec2(impostorShape.y, impostorShape.z * (1. + impostorTile.w));
}
// The place in the order of falling, as LeafOrder gives it to a mesh, of the leaves around a point of the tree.
float impostorOrder(vec3 p) {
    ivec3 cell = ivec3(floor(p * impostorTile.x / (6. * impostorCenter.w))) + 512;
    uint h = uint(cell.x) * 0x9E3779B1u ^ uint(cell.y) * 0x85EBCA77u ^ uint(cell.z) * 0xC2B2AE3Du;
    h = (h ^ h >> 15) * 0x7FEB352Du;
    h = (h ^ h >> 14) * 0x846CA68Bu;
    return float((h ^ h >> 16) >> 8) / 16777216.;
}
#ifdef IMPOSTOR
float snowShare;
#endif
void impostorView(vec4 view, vec2 cell, vec3 toward, float lod, inout ImpostorPoint sum) {
    if (view.w <= 0.) return;
    vec3 d = view.xyz, right = normalize(vec3(d.z, 0., -d.x)), up = cross(d, right);
    float level = length(d.xz), wide = impostorCenter.w, tall = impostorShape.x;
    vec2 size = vec2(wide, tall * level + wide * d.y);
    float deep = wide * level + tall * d.y;
    float lean = max(dot(toward, d), .3);
    vec2 at = vec2(dot(cardPoint, right), dot(cardPoint, up)), along = vec2(dot(toward, right), dot(toward, up));
    // One step along the ray suffices, because the views lie close together.
    vec2 uv = vec2(.5, .5) + vec2(.5, -.5) * at / size;
    float depth = textureLod(impostorSurface, impostorTexel(uv, cell, lod), lod).b * 2. - 1.;
    float reach = (depth * deep - dot(cardPoint, d)) / lean;
    uv = vec2(.5, .5) + vec2(.5, -.5) * (at + along * reach) / size;
    if (any(lessThan(uv, vec2(0.))) || any(greaterThan(uv, vec2(1.)))) return;
    vec2 place = uv;
    uv = impostorTexel(uv, cell, lod);
    vec4 base = textureLod(impostorColor, uv, lod);
    float order = 0.;
    if ((cardAutumn.a < 1. || viewColumns.w > 0.) && base.a > 0.) order = impostorOrder(cardPoint + toward * reach);
    if (cardAutumn.a < 1. && base.a > 0. && order * .998 + .001 >= cardAutumn.a) {
        // These leaves have fallen. Show what the same view has behind them.
        uv = impostorTexel(place, cell + vec2(0., impostorShape.z), lod);
        base = textureLod(impostorColor, uv, lod);
    }
    float weight = view.w * base.a;
    if (weight <= 0.) return;
    sum.alpha += weight;
    sum.reach += weight * reach;
#ifdef IMPOSTOR
    vec4 shape = textureLod(impostorSurface, uv, lod);
    vec2 tilt = shape.rg * 2. - 1.;
    // With a share of the snow, that follows the materials. The rest of the number is the highlight that the card lacks.
    vec2 part = impostorSway.w >= 2. ? vec2(1., .5) : vec2(1.);
    vec4 rough = textureLod(impostorMaterial, uv * part, max(lod - 1., 0.));
    if (impostorSway.w >= 2. && WEATHER_OPEN.z + WEATHER_COVER.y > 0.)
        snowShare += weight * (textureLod(impostorMaterial, uv * part + vec2(0., .5), max(lod - 1., 0.)).r - 1.);
    if (viewColumns.w + viewRows.w > 0.) {
        // Equal to seasonTint in season.glsl.
        float turned = clamp(viewColumns.w * 1.6 - .6 * (1. - order), 0., 1.);
        vec3 leaf = mix(mix(vec3(1.), vec3(1.45, 1.3, .7), viewRows.w), cardAutumn.rgb, turned);
        base.rgb *= mix(vec3(1.), leaf, rough.a);
    }
    sum.color += weight * base.rgb;
    sum.normal += weight * (right * tilt.x + up * tilt.y + d * sqrt(max(0., 1. - dot(tilt, tilt))));
    sum.material += weight * vec4(rough.rgb, shape.a);
#endif
}
// Depth of the card where it stands. impostor.vert draws it nearer. compile.sh puts this in place of gl_FragCoord.z in
// the programs that this file follows.
float cardDepth() { return cardEye.w > 8. ? gl_FragCoord.z : cardEye.w + cardPlace.w * gl_FragCoord.w; }
// How far from the card towards the eye the point of this pixel lies. 0 is the card and 1 the eye.
float cardLift;
float impostorLift() { return cardLift; }
float impostorDepth(float lift) {
    // Depth is far + near / w, and w shrinks evenly on the way to the eye.
    return cardEye.w > 8. ? gl_FragCoord.z : clamp(cardEye.w + cardPlace.w * gl_FragCoord.w / (1. - lift), 0., 1.);
}
// A depth that no point of this pixel is nearer than, found without reading a view. No view shows a point nearer than
// the front of its drawing, and impostorAt takes an average of them.
float impostorFront() {
    vec3 ray = cardEye.xyz - cardPoint;
    float range = length(ray), reach = -1e9;
    for (int i = 0; i < 3; i++) {
        vec4 view = i == 0 ? view0 : i == 1 ? view1 : view2;
        if (view.w <= 0.) continue;
        float deep = impostorCenter.w * length(view.xz) + impostorShape.x * view.y;
        reach = max(reach, (deep - dot(cardPoint, view.xyz)) / max(dot(ray / range, view.xyz), .3));
    }
    // The rest is for rounding.
    return min(impostorDepth(min(reach / range, .95)) * 1.0001, 1.);
}
// Returns the coverage. The point is relative to the center of the box, before the instance's transform. Writes the
// depth of that point, so that neighbors meet where their leaves do and not along the line where their cards cross.
float impostorAt(out vec3 color, out vec3 normal, out vec4 material, out vec3 point) {
#ifdef IMPOSTOR
    // A program that writes its depth is tested after it ran. So look here for what the depth prepass found, or every
    // tree behind a hill or another tree lights all its pixels.
    float nearest = reflectionData[3].z > .5 ? texelFetch(sceneDepth, ivec2(gl_FragCoord.xy), 0).r : 0.;
    if (impostorFront() < nearest) discard;
#endif
    vec2 texels = .5 * impostorTile.xy / vec2(impostorCenter.w, impostorShape.x);
    vec3 dx = dFdx(cardPoint), dy = dFdy(cardPoint);
    // Averages of leaves look flat, so stay half a level finer than a photograph would.
    float lod = clamp(.5 * log2(max(max(dot(dx, dx), dot(dy, dy)), 1e-12)) + log2(max(texels.x, texels.y)) - .5, 0., impostorTile.z);
    vec3 ray = cardEye.xyz - cardPoint;
    float range = length(ray);
    vec3 toward = ray / range;
#ifdef IMPOSTOR
    snowShare = 0.;
    keptSpecular = 1. - (impostorSway.w - (impostorSway.w >= 2. ? 2. : 0.));
#endif
    ImpostorPoint sum = ImpostorPoint(vec3(0.), 0., vec3(0.), vec4(0.), 0.);
    impostorView(view0, vec2(viewColumns.x, viewRows.x), toward, lod, sum);
    // Half a pixel's coverage draws it. Stop when the other views cannot make up for what is missing.
    if (sum.alpha + view1.w + view2.w >= .49) impostorView(view1, vec2(viewColumns.y, viewRows.y), toward, lod, sum);
    if (sum.alpha + view2.w >= .49) impostorView(view2, vec2(viewColumns.z, viewRows.z), toward, lod, sum);
    float share = 1. / max(sum.alpha, .001);
    color = sum.color * share;
#ifdef IMPOSTOR
    keptSnow = clamp(1. + snowShare * share, 0., 1.);
#endif
    normal = sum.normal;
    material = sum.material * share;
    point = cardPoint + toward * (sum.reach * share);
    cardLift = min(sum.reach * share / range, .95);
    gl_FragDepth = impostorDepth(cardLift);
#ifdef IMPOSTOR
    // The camera depth holds the same point. Rounding in another program must not hide it.
    gl_FragDepth = min(gl_FragDepth * 1.000001, 1.);
    if (gl_FragDepth < nearest) discard;
#endif
    // EarlyDepth in Pipeline.cs relies on it.
    gl_FragDepth = min(gl_FragDepth, gl_FragCoord.z);
    return sum.alpha;
}
