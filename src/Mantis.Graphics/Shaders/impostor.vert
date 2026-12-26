#version 450
// The card of an impostor: a few quads that turn towards the eye and show a mesh as Impostor.Bake drew it from the
// nearest directions. impostor.glsl picks the pixels. SHADOW is the camera depth, MOTION the motion vectors, and the
// plain program the color pass. All place the card alike. wind.glsl and season.glsl follow this file.
#ifdef MOTION
layout(set=1, binding=0, std140) uniform Motion {
    mat4 viewProjection;
    mat4 previousViewProjection;
    vec4 jitterTime;
    vec4 material;
    vec4 pbrBase;
    vec4 pbrRegion;
    vec4 eyes[2];
    mat4 rasterProjection;
    vec4 impostorCenter;
    vec4 impostorShape;
    vec4 impostorTile;
    vec4 impostorSway;
    vec4 impostorSeason;
};
#define EYE eyes[0].xyz
#define TIME jitterTime.z
#else
layout(set=1, binding=0, std140) uniform Camera {
    mat4 viewProjection;
    mat4 lightViewProjection;
    vec4 eyeTime;
    vec4 sunExposure;
    vec4 flash;
    vec4 haze;
    vec4 material;
    vec4 pbrBase;
    vec4 pbrEmissionNormal;
    vec4 pbrFactors;
    vec4 pbrRegion;
    vec4 pbrTransmission;
    vec4 pixelToNdc;
    vec4 pbrThin;
    vec4 pbrScatter;
    vec4 pbrFiber;
    vec4 pbrLayers;
    // Center of the baked box, then half the width of a tile.
    vec4 impostorCenter;
    // Half the height of the box, columns, rows and the highest elevation in radians.
    vec4 impostorShape;
    // Texels per tile, the coarsest level that keeps tiles apart, and 1 if the views without leaves follow the others.
    vec4 impostorTile;
    // How far the top moves in a wind of 10 units per second, its height, the sway in radians per second, and how much a gust
    // lightens it: -1 minus that where the materials bring a share of the snow.
    vec4 impostorSway;
    // The color of turned leaves relative to summer, then how many leaves lie behind each other, or 0 without a season.
    vec4 impostorSeason;
};
#define EYE eyeTime.xyz
#define TIME eyeTime.w
#endif
layout(location=0) in vec3 position;
layout(location=1) in vec3 normal;
layout(location=2) in vec4 color;
layout(location=3) in vec2 uv;
layout(location=4) in vec4 model0;
layout(location=5) in vec4 model1;
layout(location=6) in vec4 model2;
layout(location=7) in vec4 model3;
layout(location=8) in vec4 tint;
#ifdef MOTION
layout(location=9) in vec3 previousPosition;
layout(location=10) in vec4 previousModel0;
layout(location=11) in vec4 previousModel1;
layout(location=12) in vec4 previousModel2;
layout(location=13) in vec4 previousModel3;
layout(location=4) out vec4 currentClip;
layout(location=5) out vec4 previousClip;
// Where the last camera saw the eye of this one, to move a point along the ray to it.
layout(location=0) flat out vec4 previousEye;
#elif !defined(SHADOW)
layout(location=0) flat out vec3 instanceTint;
layout(location=1) out vec3 cardWorld;
layout(location=2) out vec3 swayed;
layout(location=3) flat out vec4 turn0;
layout(location=4) flat out vec4 turn1;
layout(location=5) flat out vec4 turn2;
#endif
// A point of the card and the eye around the center of the box, before the instance's transform. Behind the point, how
// the depth of the card falls with its distance: depth is cardEye.w + cardPlace.w / w.
layout(location=6) out vec4 cardPlace;
// Behind the eye, the depth that points far away approach, or 9 for a camera with parallel rays.
layout(location=7) flat out vec4 cardEye;
// The direction and the weight of the three nearest views, then their columns and rows.
layout(location=8) flat out vec4 view0;
layout(location=9) flat out vec4 view1;
layout(location=10) flat out vec4 view2;
// Behind the columns, how far the leaves have turned, and behind the rows, how young they are.
layout(location=11) flat out vec4 viewColumns;
layout(location=12) flat out vec4 viewRows;
// The color of turned leaves and the share of the crown that leaves still cover. Location 13 is free for Dissolve.cs.
layout(location=14) flat out vec4 cardAutumn;

struct Vertex {
    vec3 position;
    vec3 normal;
    vec4 color;
};
struct VertexInput {
    vec3 local;
    vec3 localNormal;
    vec3 origin;
    float time;
};
void windBend(inout Vertex v, vec3 root, vec4 amount, float rate, float time);
float windGust(vec3 position, float time);
vec4 seasonAt(vec3 root, float time);

vec3 place(mat4 m, vec3 local, float time) {
    float scale = length(m[1].xyz), h = max(local.y, 0.) / impostorSway.y;
    Vertex v = Vertex((m * vec4(local, 1.)).xyz, vec3(0., 1., 0.), vec4(1.));
    if (impostorSway.x != 0.) windBend(v, m[3].xyz, vec4(scale * impostorSway.x * h * h, 0., 0., 0.), impostorSway.z / sqrt(scale), time);
    // Shrink before the distance at which TerrainFoliage lets the instance disappear.
    float left = tint.a > 1. ? smoothstep(0., .2, 1. - distance(m[3].xyz, EYE) / tint.a) : 1.;
    return m[3].xyz + (v.position - m[3].xyz) * left;
}
vec4 viewAt(vec2 cell, float weight) {
    float a = cell.x * 6.2831853 / impostorShape.y;
    float e = impostorShape.z > 1. ? cell.y * impostorShape.w / (impostorShape.z - 1.) : 0.;
    return vec4(sin(a) * cos(e), sin(e), cos(a) * cos(e), weight);
}

// Clip depth is far * w + near for every point, so the axis along which w grows gives far.
float farDepth(mat4 m) {
    vec3 w = vec3(m[0].w, m[1].w, m[2].w);
    float along = dot(w, w);
    return along > 1e-12 ? dot(vec3(m[0].z, m[1].z, m[2].z), w) / along : 9.;
}

invariant gl_Position;

void main() {
    mat4 m = mat4(model0, model1, model2, model3);
    vec3 eye = inverse(mat3(m)) * (EYE - m[3].xyz) - impostorCenter.xyz;
    float dist = max(length(eye), .0001);
    vec3 d = eye / dist;
    float flatLength = length(d.xz);
    float azimuth = flatLength > .00001 ? atan(d.x, d.z) : 0.;
    vec3 right = flatLength > .00001 ? vec3(d.z, 0., -d.x) / flatLength : vec3(1., 0., 0.);
    vec3 up = cross(d, right);
    float wide = impostorCenter.w, tall = impostorShape.x;
    float height = tall * flatLength + wide * abs(d.y), depth = wide * flatLength + tall * abs(d.y);
    // Parts nearer than the center reach further out on the card.
    float spread = dist / max(dist - depth, .2 * dist);
    vec3 at = spread * (right * (uv.x * 2. - 1.) * wide + up * (1. - uv.y * 2.) * height);
    vec3 local = impostorCenter.xyz + at;

    // The three corners around this direction in the grid of views.
    float column = fract(azimuth / 6.2831853) * impostorShape.y;
    float row = impostorShape.z > 1. ? clamp(asin(clamp(d.y, -1., 1.)) / impostorShape.w, 0., 1.) * (impostorShape.z - 1.) : 0.;
    vec2 cell = vec2(floor(column), min(floor(row), max(impostorShape.z - 2., 0.)));
    vec2 part = vec2(column, row) - cell;
    bool upper = part.x + part.y > 1.;
    vec2 a = upper ? cell + 1. : cell, b = cell + vec2(1., 0.), c = cell + vec2(0., 1.);
    vec3 weights = upper ? vec3(part.x + part.y - 1., 1. - part.y, 1. - part.x) : vec3(1. - part.x - part.y, part.x, part.y);
    // Favor the nearest view, because an average of three closes the gaps between leaves, and leave out far ones.
    weights = max(weights * weights - .04, 0.);
    weights /= weights.x + weights.y + weights.z;
    // The heaviest view first, so that a pixel it leaves empty needs no other.
    if (weights.y > weights.x && weights.y >= weights.z) {
        vec2 swap = a; a = b; b = swap;
        weights = weights.yxz;
    } else if (weights.z > weights.x) {
        vec2 swap = a; a = c; c = swap;
        weights = weights.zyx;
    }
    view0 = viewAt(a, weights.x);
    view1 = viewAt(b, weights.y);
    view2 = viewAt(c, weights.z);
    viewColumns = vec4(mod(vec3(a.x, b.x, c.x), impostorShape.y), 0.);
    viewRows = vec4(a.y, b.y, c.y, 0.);
    cardAutumn = vec4(1.);
    if (impostorSeason.w > 0.) {
        vec4 season = seasonAt(m[3].xyz, TIME);
        cardAutumn.rgb = impostorSeason.rgb;
        viewColumns.w = season.y;
        viewRows.w = season.z;
        if (impostorTile.w > 0.) {
            // A bare tree reads only the views without leaves.
            if (season.x <= .001) viewRows.xyz += impostorShape.z;
            // Where a leaf has fallen, one behind it may still hang.
            else cardAutumn.a = 1. - pow(1. - season.x, impostorSeason.w);
        }
    }
    cardEye = vec4(eye, 9.);

    vec3 p = place(m, local, TIME);
#ifdef MOTION
    mat4 before = mat4(previousModel0, previousModel1, previousModel2, previousModel3);
    currentClip = viewProjection * vec4(p, 1.);
    previousClip = previousViewProjection * vec4(place(before, local, jitterTime.w), 1.);
    previousEye = previousViewProjection * (before * vec4(impostorCenter.xyz + eye, 1.));
    cardEye.w = farDepth(viewProjection);
    gl_Position = currentClip;
    gl_Position.xy += jitterTime.xy * currentClip.w;
    if (material.z > 0.) gl_Position = rasterProjection * vec4(p, 1.);
#elif defined(SHADOW)
    gl_Position = lightViewProjection * vec4(p, 1.);
    cardEye.w = farDepth(lightViewProjection);
#else
    cardEye.w = farDepth(viewProjection);
    // Leaves show their pale side where a gust passes, so it crosses a far wood as a wave.
    instanceTint = tint.rgb;
    float gleam = impostorSway.w < 0. ? -1. - impostorSway.w : impostorSway.w;
    if (gleam > 0.) instanceTint *= 1. + gleam * (2. * windGust(m[3].xyz, TIME) - 1.);
    cardWorld = p;
    // The rest of the instance's transform, for the point that a pixel finds behind or before the card.
    swayed = p - (m * vec4(local, 1.)).xyz;
    turn0 = vec4(m[0].xyz, m[3].x);
    turn1 = vec4(m[1].xyz, m[3].y);
    turn2 = vec4(m[2].xyz, m[3].z);
    gl_Position = viewProjection * vec4(p, 1.);
#endif
    // The pixels write how deep the leaves they show lie. The card itself takes a depth in front of them all, so that
    // the GPU can drop what stands behind a hill before it runs the fragment program.
    cardPlace = vec4(at, 0.);
    if (cardEye.w <= 8.) {
        float fall = gl_Position.z - cardEye.w * gl_Position.w, lift = 1.1 * depth / dist;
        cardPlace.w = fall;
        // Every pixel of the card must stay behind the near plane there. At the edge of the view its distance along the
        // camera's axis can be a third of its true one. A card too close for that takes the nearest depth there is.
        float scale = min(length(m[0].xyz), min(length(m[1].xyz), length(m[2].xyz)));
        bool fits = lift < .9 && (1. - lift) * .3 * dist * scale * (1. - cardEye.w) > fall;
        gl_Position.z = fits ? cardEye.w * gl_Position.w + fall / (1. - lift) : gl_Position.w;
    }
}
