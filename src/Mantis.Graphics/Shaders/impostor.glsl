// Find what a pixel of an impostor's card shows. Follows the fragment programs that draw one: impostorAt blends the
// three views chosen in impostor.vert. Each view is a drawing along parallel lines, so its depth says where the line
// from the eye meets the mesh, and the views agree on one point instead of showing it three times.
layout(location=6) in vec3 cardPoint;
layout(location=7) flat in vec3 cardEye;
layout(location=8) flat in vec4 view0;
layout(location=9) flat in vec4 view1;
layout(location=10) flat in vec4 view2;
layout(location=11) flat in vec3 viewColumns;
layout(location=12) flat in vec3 viewRows;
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
    return (cell + clamp(at, inset, 1. - inset)) / impostorShape.yz;
}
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
    uv = impostorTexel(uv, cell, lod);
    vec4 base = textureLod(impostorColor, uv, lod);
    float weight = view.w * base.a;
    if (weight <= 0.) return;
    sum.alpha += weight;
#ifdef IMPOSTOR
    vec4 shape = textureLod(impostorSurface, uv, lod);
    vec2 tilt = shape.rg * 2. - 1.;
    sum.color += weight * base.rgb;
    sum.normal += weight * (right * tilt.x + up * tilt.y + d * sqrt(max(0., 1. - dot(tilt, tilt))));
    sum.material += weight * vec4(textureLod(impostorMaterial, uv, max(lod - 1., 0.)).rgb, shape.a);
    sum.reach += weight * reach;
#endif
}
// Returns the coverage. The point is relative to the center of the box, before the instance's transform.
float impostorAt(out vec3 color, out vec3 normal, out vec4 material, out vec3 point) {
    vec2 texels = .5 * impostorTile.xy / vec2(impostorCenter.w, impostorShape.x);
    vec3 dx = dFdx(cardPoint), dy = dFdy(cardPoint);
    // Averages of leaves look flat, so stay half a level finer than a photograph would.
    float lod = clamp(.5 * log2(max(max(dot(dx, dx), dot(dy, dy)), 1e-12)) + log2(max(texels.x, texels.y)) - .5, 0., impostorTile.z);
    vec3 toward = normalize(cardEye - cardPoint);
    ImpostorPoint sum = ImpostorPoint(vec3(0.), 0., vec3(0.), vec4(0.), 0.);
    impostorView(view0, vec2(viewColumns.x, viewRows.x), toward, lod, sum);
    // Half a pixel's coverage draws it. Stop when the other views cannot make up for what is missing.
    if (sum.alpha + view1.w + view2.w >= .49) impostorView(view1, vec2(viewColumns.y, viewRows.y), toward, lod, sum);
    if (sum.alpha + view2.w >= .49) impostorView(view2, vec2(viewColumns.z, viewRows.z), toward, lod, sum);
    float share = 1. / max(sum.alpha, .001);
    color = sum.color * share;
    normal = sum.normal;
    material = sum.material * share;
    point = cardPoint + toward * (sum.reach * share);
    return sum.alpha;
}
