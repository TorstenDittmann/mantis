#version 450
#define SAMPLER(n) layout(set=2, binding=n)

// Volumetric fog, smoke, light shafts and clouds. One full-screen triangle marches each view ray
// from the eye to the camera depth prepass, then blends over the world: dst * alpha + rgb.
SAMPLER(0) uniform sampler2D sceneDepth;
SAMPLER(1) uniform sampler2D shadowMap;
// RGBA32F light records, cluster ranges and light indices. See LocalLightBuffer.
SAMPLER(2) uniform sampler2D localLightData;
// Scattered light and transmittance of one ray for each 2x2 pixels, for the blend pass.
SAMPLER(3) uniform sampler2D marched;
SAMPLER(4) uniform sampler2D localShadowMap;
// The clouds at a lower resolution and the noise that shapes them, for the pixels which that picture leaves out.
SAMPLER(5) uniform sampler2D cloudImage;
SAMPLER(6) uniform sampler3D cloudNoise;
// What a resolve function drew, premultiplied, and the accumulation layer that says how far away it is. See SMOKE_LAYER.
SAMPLER(7) uniform sampler2D resolvedSmoke;
SAMPLER(8) uniform sampler2D accumulationLayer;
// The same block as lit.frag. This program skips the fields it does not name below.
layout(set=3, binding=0, std140) uniform LocalLighting {
    vec4 localLights[3];
    mat4 localMatrices[24];
    mat4 cascadeMatrices[4];
    mat4 cameraInverse;
    mat4 cameraViewProjection;
    vec4 cascadeSplits;
    vec4 cascadeTexels;
    vec4 cascadeDepths;
    vec4 cascadeView;
    vec4 cascadeSettings;
    vec4 cloudLayer;
    vec4 cloudMap;
    vec4 weatherData[22];
    mat4 reflectionMatrices[4];
    vec4 reflectionData[12];
    vec4 bakedLight[4];
    vec4 skyLight[2];
    vec4 hazeColors[2];
    vec4 rainMap[3];
    vec4 smokeMap[4];
};
// Matches AtmosphereBuffer.
layout(set=3, binding=1, std140) uniform Fog {
    mat4 fogMatrices[2];
    vec4 fogData[68];
};
layout(location=0) out vec4 pixel;

// fogMatrices: inverse camera, single sun map. fogData: eye and time, sun and exposure,
// albedo and density, height, falloff, anisotropy and distance, sun scale, local scale,
// steps and linear output, ambient and volume count, cloud layer, cloud motion, then
// five vectors for each volume: center and bounding radius, albedo and density, drift and
// billows, inverse rotation, half extents and softness. Scene.SunLight comes last, then the pass.
#define EYE fogData[0]
#define SUN fogData[1]
#define FOG_COLOR fogData[2]
#define FOG_SHAPE fogData[3]
#define FOG_LIGHT fogData[4]
#define AMBIENT fogData[5]
#define CLOUD_LAYER fogData[6]
#define CLOUD_MOTION fogData[7]
#define VOLUME(v, field) fogData[8 + 5 * (v) + (field)]
#define SUN_LIGHT fogData[48].rgb
// Zero, or one plus the channel of weight times distance plus four times the channel of weight.
#define SMOKE_LAYER int(fogData[48].w)
// 0 marches and blends every pixel, 1 marches one ray for each 2x2 pixels, 2 blends those over the world.
#define PASS int(fogData[52].w)
// Moves the first sample of every ray while temporal anti-aliasing averages frames, in eighths of a step.
#define PHASE fract(fogData[52].w)
// How clouds grow, how far they traveled and how far they reach, then where they stand, and lightning.
#define CLOUD_SHAPE fogData[49]
#define CLOUD_FIELD fogData[50]
#define FOG_SELECTION int(fogData[50].w)
#define CLOUD_FLASH fogData[52]
// Mist on the ground: the corner of its map, points per unit and first column, then rise, softness, density and billows,
// then travel, billows per unit and churn. Each wake has two vectors, see AtmosphereBuffer.MistOffset.
#define MIST_FIELD fogData[53]
#define MIST_SHAPE fogData[54]
#define MIST_MOTION fogData[55]
#define MIST_WAKE(w, field) fogData[56 + 2 * (w) + (field)]
layout(constant_id=2) const bool NO_CLOUD_SHADOWS = false;
layout(constant_id=13) const bool NO_SMOKE_SHADOWS = false;
layout(constant_id=17) const bool NO_LAMP_PATTERNS = false;
const float pi = 3.141592653589793;
// The camera's depth runs from 1 at the near plane to 0 at the far one, where the sky stays.
const float SKY_DEPTH = 0.;
// Share of the light around it that a streak sends toward the eye at its full width.
const float STREAK = .3;

float hash21(vec2 p) {
    vec3 a = fract(vec3(p.xyx) * vec3(.1031,.1030,.0973));
    a += dot(a, a.yzx + 33.33);
    return fract((a.x + a.y) * a.z);
}
float noise2(vec2 p) {
    vec2 q = floor(p), f = fract(p);
    f = f*f*(3.-2.*f);
    return mix(mix(hash21(q),hash21(q+vec2(1,0)),f.x),
               mix(hash21(q+vec2(0,1)),hash21(q+vec2(1,1)),f.x),f.y);
}

// Shared with lit.frag: the sun's light that passes the clouds on its way to a point. clouds.frag sums the optical depth
// along the light above four heights of the layer. The map lies on the base of the layer, beside the light records.
// The layer holds its base, its thickness and the corner of the map, and the map its texels per unit, its first
// column, the light that passes beyond its edge and the strength of the shadow.
float cloudShadow(vec3 p, vec3 l, vec4 layer, vec4 map) {
    if (layer.y <= 0. || map.w <= 0. || l.y <= .01) return 1.;
    float h = max((p.y - layer.x) / layer.y, 0.);
    if (h >= 1.) return 1.;
    vec2 at = (p.xz + l.xz * ((layer.x - p.y) / l.y) - layer.zw) * map.x - .5;
    vec2 side = abs(at / 127.5 - 1.);
    float inside = 1. - smoothstep(.85, .99, max(side.x, side.y));
    float light = map.z;
    if (inside > 0.) {
        ivec2 texel = ivec2(at) + ivec2(int(map.y), 0);
        vec2 f = fract(at);
        vec4 depth = mix(mix(texelFetch(localLightData, texel, 0), texelFetch(localLightData, texel + ivec2(1, 0), 0), f.x),
            mix(texelFetch(localLightData, texel + ivec2(0, 1), 0), texelFetch(localLightData, texel + ivec2(1, 1), 0), f.x), f.y);
        int part = int(4. * h);
        light = mix(light, exp(-mix(depth[part], part < 3 ? depth[part + 1] : 0., fract(4. * h))), inside);
    }
    return mix(1., light, map.w);
}

// Weather, shared with lit.frag. See WeatherBuffer.
#define WEATHER_OPEN weatherData[0]
#define WEATHER_COVER weatherData[1]
#define WEATHER_WIND weatherData[2]
#define WEATHER_FLASH weatherData[3]
#define WEATHER_DROPS weatherData[20]
#define WEATHER_DRAWN weatherData[21]
#define WEATHER_MAP rainMap[2]

float shelterCover(vec3 p) {
    int count = int(WEATHER_COVER.w);
    vec2 slant = WEATHER_WIND.xy / max(WEATHER_FLASH.w, .001);
    float cover = 0.;
    for (int i = 0; i < 8; i++) {
        if (i >= count) break;
        vec3 lo = weatherData[4 + 2 * i].xyz, hi = weatherData[5 + 2 * i].xyz;
        float h = lo.y - p.y;
        if (h < 0.) continue;
        vec2 q = p.xz - slant * h;
        float inside = min(min(q.x - lo.x, hi.x - q.x), min(q.y - lo.z, hi.z - q.y));
        float edge = .08 + .03 * h;
        cover = max(cover, smoothstep(-edge, edge, inside));
    }
    return cover;
}

// Heights of the scene along falling rain (0) or snow (1). See Mantis.Rendering.RainMap, whose Cover must agree.
// Four neighbors along x share a texel, in the columns to the right of the light records.
float rainHeight(ivec2 at, int layer) {
    int side = int(WEATHER_MAP.y);
    at &= side - 1;
    return texelFetch(localLightData, ivec2(256 + layer * (side >> 2) + (at.x >> 2), at.y), 0)[at.x & 3];
}

float mapCover(vec3 p, vec3 n, int layer) {
    if ((layer == 0 ? WEATHER_MAP.z : WEATHER_MAP.w) < .5) return 0.;
    vec4 window = rainMap[layer];
    // Raise the point along the drop's path and move it sideways, so a slope does not shelter itself.
    vec2 at = (p.xz + window.zw * p.y) / WEATHER_MAP.x + 1.5 * n.xz - .5;
    float height = p.y + 1.5 * WEATHER_MAP.x * n.y;
    vec2 first = floor(at), inside = first - window.xy;
    if (any(lessThan(inside, vec2(0.))) || any(greaterThanEqual(inside, vec2(WEATHER_MAP.y - 1.)))) return 0.;
    ivec2 texel = ivec2(first);
    vec2 f = at - first;
    vec4 above = vec4(rainHeight(texel, layer), rainHeight(texel + ivec2(1, 0), layer),
        rainHeight(texel + ivec2(0, 1), layer), rainHeight(texel + ivec2(1, 1), layer));
    vec4 covered = vec4(greaterThan(above, vec4(height)));
    return mix(mix(covered.x, covered.y, f.x), mix(covered.z, covered.w, f.x), f.y);
}
// A point in the air, for falling rain (0) or snow (1).
float airCover(vec3 p, int layer) {
    return max(shelterCover(p), mapCover(p, vec3(0., 1., 0.), layer));
}
// The part of a ray outside which airCover is 0. Nothing is covered where the end comes before the start.
vec2 coverSpan(vec3 eye, vec3 ray, float limit) {
    if (WEATHER_MAP.z + WEATHER_MAP.w > .5) return vec2(0., limit);
    int count = int(WEATHER_COVER.w);
    vec2 slant = WEATHER_WIND.xy / max(WEATHER_FLASH.w, .001), span = vec2(limit, 0.);
    for (int i = 0; i < 8; i++) {
        if (i >= count) break;
        vec3 lo = weatherData[4 + 2 * i].xyz, hi = weatherData[5 + 2 * i].xyz;
        // Every edge in shelterCover moves evenly along the ray: at + by * t is above 0 inside it.
        float h = lo.y - eye.y, edge = .081 + .03 * h, wider = -.03 * ray.y;
        vec2 q = eye.xz - slant * h, turn = ray.xz + slant * ray.y;
        vec4 at = vec4(q - lo.xz, hi.xz - q) + edge, by = vec4(turn, -turn) + wider;
        vec2 part = vec2(0., limit);
        if (abs(ray.y) > 1e-6) part = ray.y > 0. ? vec2(0., min(limit, h / ray.y)) : vec2(max(0., h / ray.y), limit);
        else if (h < 0.) continue;
        for (int k = 0; k < 4; k++) {
            if (abs(by[k]) > 1e-6) part = by[k] > 0. ? vec2(max(part.x, -at[k] / by[k]), part.y) : vec2(part.x, min(part.y, -at[k] / by[k]));
            else if (at[k] < 0.) part.y = 0.;
        }
        if (part.y > part.x) span = vec2(min(span.x, part.x), max(span.y, part.y));
    }
    return span;
}

vec3 unitOr(vec3 v, vec3 fallback) {
    float length2 = dot(v, v);
    return length2 > 1e-20 ? v * inversesqrt(length2) : fallback;
}

float phase(float g, float c) {
    float d = 1. + g * g - 2. * g * c;
    return (1. - g * g) / (4. * pi * d * sqrt(d));
}

// Screen-locked interleaved gradient noise. A still camera sees the same sample offsets every
// frame, so the march never flickers, and neighbors cover the gaps between steps. PHASE moves
// them only where temporal anti-aliasing averages the frames.
float dither(vec2 p) { return fract(52.9829189 * fract(dot(p, vec2(.06711056, .00583715)))); }

float sunShadow(vec3 p) {
    int count = int(cascadeView.w);
    if (count == 0) {
        vec4 c = fogMatrices[1] * vec4(p, 1.);
        vec3 q = c.xyz / c.w;
        vec2 uv = q.xy * .5 + .5;
        uv.y = 1. - uv.y;
        if (any(lessThan(uv, vec2(0.))) || any(greaterThan(uv, vec2(1.))) || q.z > 1.) return 1.;
        return step(q.z - .0015, textureLod(shadowMap, uv, 0.).r);
    }
    float depth = dot(p - EYE.xyz, cascadeView.xyz);
    for (int i = 0; i < 4; i++) {
        if (i >= count) break;
        if (depth > cascadeSplits[i]) continue;
        vec4 c = cascadeMatrices[i] * vec4(p, 1.);
        vec2 uv = c.xy * .5 + .5;
        uv.y = 1. - uv.y;
        if (any(lessThan(uv, vec2(0.))) || any(greaterThan(uv, vec2(1.))) || c.z > 1.) return 1.;
        float z = c.z - 1.5 * cascadeTexels[i] / cascadeDepths[i];
        return step(z, textureLod(shadowMap, vec2((float(i) + uv.x) / float(count), uv.y), 0.).r);
    }
    return 1.;
}

vec4 lightTexel(int index) {
    return texelFetch(localLightData, ivec2(index & 255, index >> 8), 0);
}

// What LocalLight.Falloff changes at a squared distance. Lights with their own keep it ahead of the cluster ranges.
float ownFalloff(int i, float kind, float d2) {
    if (abs(kind - .5) < 1.) return 1.;
    float power = lightTexel(int(localLights[1].w) + 3 * (i - int(localLights[0].x))).y;
    return power == 0. ? 1. : pow(max(d2, .0001), power);
}

// Shared by lit.frag and fog.frag: how much light passes the smoke on its way to a point. Mantis.Rendering.SmokeShadowBuffer
// sums the optical depth of every puff along the light up to eight planes, and keeps the eight sums of a texel in two
// neighboring texels of localLightData.
float smokePass(vec4 smokeNear, vec4 smokeFar, float at) {
    at = clamp(at, 0., 8.);
    int k = min(int(at), 7);
    float before = k == 0 ? 0. : k <= 4 ? smokeNear[k - 1] : smokeFar[k - 5];
    float smokeAfter = k < 4 ? smokeNear[k] : smokeFar[k - 4];
    return exp(-mix(before, smokeAfter, at - float(k)));
}
float smokeSun(vec3 p) {
    if (NO_SMOKE_SHADOWS || smokeMap[3].z < .5) return 1.;
    float at = dot(smokeMap[2], vec4(p, 1.));
    vec2 uv = vec2(dot(smokeMap[0], vec4(p, 1.)), dot(smokeMap[1], vec4(p, 1.)));
    // The outermost texels are empty.
    if (at <= 0. || any(lessThan(uv, vec2(0.))) || any(greaterThanEqual(uv, vec2(smokeMap[3].y - 1.)))) return 1.;
    ivec2 a = ivec2(uv), side = ivec2(2, 1), corner = ivec2(int(smokeMap[3].x), 0) + a * side;
    vec2 f = uv - vec2(a);
    vec4 smokeNear = vec4(0.), smokeFar = vec4(0.);
    for (int n = 0; n < 4; n++) {
        ivec2 smokeStep = ivec2(n & 1, n >> 1), texel = corner + smokeStep * side;
        float share = (smokeStep.x == 1 ? f.x : 1. - f.x) * (smokeStep.y == 1 ? f.y : 1. - f.y);
        smokeNear += share * texelFetch(localLightData, texel, 0);
        smokeFar += share * texelFetch(localLightData, texel + ivec2(1, 0), 0);
    }
    return smokePass(smokeNear, smokeFar, at);
}
// The smoke around a lamp, on an octahedron of 64 x 64 directions. The planes are spheres around the lamp, and the lamp's
// other two extra texels say where the first one lies and how many fit into one unit.
float smokeLamp(int i, int smokeSlot, vec3 ray) {
    int smokeMore = int(localLights[1].w) + 3 * (i - int(localLights[0].x));
    float at = (length(ray) - lightTexel(smokeMore + 1).w) * lightTexel(smokeMore + 2).w;
    if (at <= 0.) return 1.;
    vec3 o = ray / max(abs(ray.x) + abs(ray.y) + abs(ray.z), 1e-9);
    vec2 q = o.z >= 0. ? o.xy : (1. - abs(o.yx)) * vec2(o.x >= 0. ? 1. : -1., o.y >= 0. ? 1. : -1.);
    vec2 uv = (.5 * q + .5) * 64. - .5, first = floor(uv), f = uv - first;
    ivec2 origin = ivec2(int(smokeMap[3].x) + 128 * (smokeSlot % 2), int(smokeMap[3].y) + 64 * (smokeSlot / 2));
    vec4 smokeNear = vec4(0.), smokeFar = vec4(0.);
    for (int n = 0; n < 4; n++) {
        ivec2 smokeStep = ivec2(n & 1, n >> 1), texel = ivec2(first) + smokeStep;
        float share = (smokeStep.x == 1 ? f.x : 1. - f.x) * (smokeStep.y == 1 ? f.y : 1. - f.y);
        // Past an edge of the octahedron the map continues on the same edge, mirrored.
        if (texel.x < 0 || texel.x > 63) texel = ivec2(clamp(texel.x, 0, 63), 63 - texel.y);
        if (texel.y < 0 || texel.y > 63) texel = ivec2(63 - texel.x, clamp(texel.y, 0, 63));
        texel = origin + clamp(texel, ivec2(0), ivec2(63)) * ivec2(2, 1);
        smokeNear += share * texelFetch(localLightData, texel, 0);
        smokeFar += share * texelFetch(localLightData, texel + ivec2(1, 0), 0);
    }
    return smokePass(smokeNear, smokeFar, at);
}

// Shared with lit.frag: point lights use +X, -X, +Y, -Y, +Z, -Z.
int pointFace(vec3 ray) {
    vec3 a = abs(ray);
    if (a.x >= a.y && a.x >= a.z) return ray.x >= 0. ? 0 : 1;
    if (a.y >= a.z) return ray.y >= 0. ? 2 : 3;
    return ray.z >= 0. ? 4 : 5;
}

// The part of a lamp's light that reaches a point in the air: its shadow map, then the smoke on the way. The setting
// holds the light's place in the atlas and the faded part of its shadow, see localVisibility in lit.frag. One tap does,
// because the samples along a ray blur the edge.
float lampVisibility(int i, float setting, float kind, vec3 position, vec3 p) {
    vec4 more = abs(kind - .5) > 1. ? lightTexel(int(localLights[1].w) + 3 * (i - int(localLights[0].x))) : vec4(0.);
    float seen = NO_SMOKE_SHADOWS || more.w <= .5 ? 1. : smokeLamp(i, int(more.w) - 1, p - position);
    if (setting <= .5) return seen;
    ivec2 size = textureSize(localShadowMap, 0);
    int edge = size.x / 6, slot = int(setting) - 1, rows = size.y / edge;
    // Area lights have the six faces of a point light.
    int face = kind > .5 && more.z <= 0. ? 0 : pointFace(p - position);
    ivec2 cell = ivec2(slot / rows + face, slot % rows);
    int at = 4 * int(localLights[0].x) + 4 * (6 * cell.y + cell.x);
    vec4 clip = mat4(lightTexel(at), lightTexel(at + 1), lightTexel(at + 2), lightTexel(at + 3)) * vec4(p, 1.);
    if (clip.w <= 0.) return seen;
    vec3 q = clip.xyz / clip.w;
    if (q.z < 0. || q.z > 1. || any(greaterThan(abs(q.xy), vec2(1.00001)))) return seen;
    vec2 uv = .5 * q.xy + .5;
    uv.y = 1. - uv.y;
    ivec2 texel = clamp(ivec2(uv * float(edge)), ivec2(0), ivec2(edge - 1));
    float lit = step(q.z, texelFetch(localShadowMap, edge * cell + texel, 0).r);
    return seen * mix(lit, 1., fract(setting));
}

// Half the angle between two directions, along the normal of the plane through them.
vec3 areaEdge(vec3 a, vec3 b) {
    vec3 across = cross(a, b);
    float sine = length(across);
    return sine > 1e-7 ? across * (.5 * atan(sine, dot(a, b)) / sine) : vec3(0.);
}

// The light of an area light at a point in the air. The offset leads from its middle to the point, and the half sides have
// the lengths that the rectangle has.
// xyz: the mean of the directions that the light travels in. It is shorter the more they differ.
// w: the light for one unit of intensity, without its range: the solid angle of the rectangle over its area. Far away that
// is the cosine over the squared distance. In front of a wide one it stays even instead of growing toward the middle.
vec4 areaGlow(vec3 offset, vec3 axis, vec3 side, vec3 rise, float size) {
    float ahead = dot(axis, offset), d2 = dot(offset, offset);
    if (ahead <= 1e-5) return vec4(0.);
    float wide = length(side), tall = length(rise);
    // From twenty times its size it is as good as a point, and the angles below would lose their digits.
    if (d2 > 400. * max(wide * wide, tall * tall)) return vec4(offset, ahead / d2) * inversesqrt(d2);
    float x = dot(offset, side) / wide, y = dot(offset, rise) / tall;
    vec2 u = vec2(x - wide, x + wide), v = vec2(y - tall, y + tall);
    vec4 across = u.xyxy, up = v.xxyy;
    vec4 corner = atan(across * up / (ahead * sqrt(across * across + up * up + ahead * ahead)));
    float angle = max(corner.x - corner.y - corner.z + corner.w, 1e-9);
    vec3 a = normalize(offset - side - rise), b = normalize(offset + side - rise);
    vec3 c = normalize(offset + side + rise), d = normalize(offset - side + rise);
    vec3 flow = areaEdge(a, b) + areaEdge(b, c) + areaEdge(c, d) + areaEdge(d, a);
    flow *= dot(flow, axis) < 0. ? -1. : 1.;
    return vec4(flow / max(angle, length(flow)), min(angle / size, 100.));
}

// What air scatters toward the eye of light that comes from many directions, by their mean.
float areaPhase(float g, vec3 ray, vec3 mean) {
    float even = length(mean);
    return phase(g * even, -dot(ray, mean) / max(even, 1e-6));
}

// The place on a ray that lies nearest to the rectangle of an area light, then its distance from it.
vec2 areaNearest(vec3 from, vec3 ray, vec3 side, vec3 rise) {
    float t = -dot(from, ray), apart = 0.;
    for (int n = 0; n < 3; n++) {
        vec3 p = from + ray * t;
        vec3 q = side * clamp(dot(p, side) / dot(side, side), -1., 1.) + rise * clamp(dot(p, rise) / dot(rise, rise), -1., 1.);
        t = dot(q - from, ray);
        apart = length(from + ray * t - q);
    }
    return vec2(t, apart);
}

// Shared with lit.frag. One version of a lamp's pattern at a place from 0 to 1. Each texel holds four neighbors. See LampPattern.Tile.
vec3 patternLevel(ivec2 patternCorner, vec2 patternSpot, int patternMip, bool patternPlain) {
    int patternCount = 256 >> patternMip;
    vec2 patternAt = clamp(patternSpot, 0., 1.) * float(patternCount - 1) + .5;
    ivec2 patternEntry = min(ivec2(patternAt), ivec2(patternCount - 1));
    vec2 patternPart = patternAt - vec2(patternEntry);
    if (patternMip > 0) patternEntry += ivec2(256, 256 - (512 >> patternMip));
    vec4 patternFour = texelFetch(localLightData, patternCorner + patternEntry, 0);
    vec4 patternShare = vec4((1. - patternPart.x) * (1. - patternPart.y), patternPart.x * (1. - patternPart.y),
        (1. - patternPart.x) * patternPart.y, patternPart.x * patternPart.y);
    if (patternPlain) return vec3(dot(patternFour, patternShare));
    // The root of each color takes eight of 24 bits.
    vec4 patternRed = floor(patternFour / 65536.);
    vec4 patternGreen = floor((patternFour - 65536. * patternRed) / 256.);
    vec4 patternBlue = patternFour - 65536. * patternRed - 256. * patternGreen;
    return vec3(dot(patternRed * patternRed, patternShare), dot(patternGreen * patternGreen, patternShare),
        dot(patternBlue * patternBlue, patternShare)) / 65025.;
}

// The part of each color that a lamp with a pattern sends along a ray. dx and dy tell how far the ray's end moves over a
// pixel, so a pattern far away takes a smaller version instead of flickering.
vec3 lampPattern(int patternRecord, vec3 patternAxis, vec3 ray, vec3 dx, vec3 dy) {
    vec3 patternRight = lightTexel(patternRecord + 1).xyz;
    vec3 patternPlace = lightTexel(patternRecord + 2).xyz;
    vec3 patternRise = cross(patternRight, patternAxis);
    vec2 patternFlat = vec2(dot(ray, patternRight), dot(ray, patternRise));
    vec2 patternX = vec2(dot(dx, patternRight), dot(dx, patternRise));
    vec2 patternY = vec2(dot(dy, patternRight), dot(dy, patternRise));
    float patternAhead = dot(ray, patternAxis);
    vec2 patternSpot;
    float patternBlur;
    int patternKind = int(patternPlace.z);
    if ((patternKind & 1) == 0) {
        if (patternAhead <= 1e-5) return vec3(0.);
        patternFlat /= patternAhead;
        patternSpot = .5 + .5 * vec2(patternFlat.x, -patternFlat.y);
        patternX = .5 * (patternX - patternFlat * dot(dx, patternAxis)) / patternAhead;
        patternY = .5 * (patternY - patternFlat * dot(dy, patternAxis)) / patternAhead;
        patternBlur = max(dot(patternX, patternX), dot(patternY, patternY));
    } else {
        // Turns around the axis, and down from the side behind the lamp.
        float patternFar = max(length(ray), 1e-5), patternOut = length(patternFlat);
        patternSpot = vec2(patternOut > 1e-6 * patternFar ? fract(atan(patternFlat.x, patternFlat.y) / 6.283185307179586) : 0.,
            acos(clamp(-patternAhead / patternFar, -1., 1.)) / 3.141592653589793);
        vec3 patternLine = ray / patternFar;
        dx -= patternLine * dot(dx, patternLine);
        dy -= patternLine * dot(dy, patternLine);
        float patternTurn = 3.141592653589793 * patternFar * clamp(2. * patternOut / patternFar, .5, 1.);
        patternBlur = max(dot(dx, dx), dot(dy, dy)) / (patternTurn * patternTurn);
    }
    float patternMip = clamp(.5 * log2(max(patternBlur * 65025., 1.)), 0., 7.);
    int patternSharp = int(patternMip);
    float patternMix = patternMip - float(patternSharp);
    ivec2 patternCorner = ivec2(patternPlace.xy);
    bool patternPlain = (patternKind & 2) != 0;
    vec3 patternLight = patternLevel(patternCorner, patternSpot, patternSharp, patternPlain);
    if (patternMix > 0. && patternSharp < 7)
        patternLight = mix(patternLight, patternLevel(patternCorner, patternSpot, patternSharp + 1, patternPlain), patternMix);
    return patternLight;
}

// How far apart the samples of a ray lie, which blurs the patterns of lamps as much.
float airStep = 0.;

// Local lights listed for this pixel's tile and the sample's distance slice.
vec3 localScatter(vec3 p, float range, ivec2 tile, vec3 ray, float g) {
    if (localLights[0].x < .5) return vec3(0.);
    vec4 grid = localLights[1], slices = localLights[2];
    int slice = range <= slices.x ? 0 : int(floor(log(range / slices.x) * slices.y));
    if (slice >= int(grid.z)) return vec3(0.);
    int cluster = (slice * int(grid.y) + tile.y) * int(grid.x) + tile.x;
    vec4 ranges = lightTexel(int(grid.w) + cluster / 2);
    vec2 entry = (cluster & 1) == 0 ? ranges.xy : ranges.zw;
    int first = int(entry.x), count = int(entry.y);
    vec3 sum = vec3(0.);
    for (int k = 0; k < count; k++) {
        int item = first + k;
        int i = int(lightTexel(int(slices.z) + item / 4)[item & 3]);
        vec4 source = lightTexel(4 * i);
        vec4 intensity = lightTexel(4 * i + 1);
        vec3 delta = source.xyz - p;
        float d2 = dot(delta, delta), r2 = source.w * source.w;
        if (d2 <= 1e-20 || d2 >= r2) continue;
        vec3 toward = delta * inversesqrt(d2);
        float scattered = 0.;
        float ratio = d2 / r2;
        float cutoff = max(0., 1. - ratio * ratio);
        float attenuation = cutoff * cutoff / max(d2, .01) * ownFalloff(i, intensity.w, d2);
        // The cosine of the inner cone, then LocalLight.Scatter in z.
        vec4 settings = lightTexel(4 * i + 3);
        int more = int(grid.w) + 3 * (i - int(localLights[0].x));
        float size = intensity.w > 1.5 ? lightTexel(more).z : 0.;
        if (size > 0.) {
            vec3 axis = lightTexel(4 * i + 2).xyz;
            vec4 glow = areaGlow(-delta, axis, lightTexel(more + 1).xyz, lightTexel(more + 2).xyz, size);
            if (glow.w <= 0.) continue;
            attenuation *= max(d2, .01) * glow.w;
            scattered = areaPhase(g, ray, glow.xyz);
        } else if (intensity.w > .5) {
            vec4 cone = lightTexel(4 * i + 2);
            float angle = dot(cone.xyz, -toward);
            if (angle <= cone.w) continue;
            if (settings.x > cone.w) attenuation *= smoothstep(cone.w, settings.x, angle);
        }
        bool patterned = abs(intensity.w - .5) > 1.;
        if (NO_LAMP_PATTERNS) patterned = false;
        if (patterned) patterned = lightTexel(more).z < 0.;
        if (patterned) intensity.rgb *= lampPattern(more, lightTexel(4 * i + 2).xyz, -delta, ray * (.5 * airStep), vec3(0.));
        attenuation *= settings.z * (size > 0. ? scattered : phase(g, dot(ray, toward)));
        if (attenuation > 0. && settings.y > .5) attenuation *= lampVisibility(i, settings.y, intensity.w, source.xyz, p);
        sum += intensity.rgb * attenuation;
    }
    return sum;
}

vec3 turn(vec4 q, vec3 v) { return v + 2. * cross(q.xyz, cross(q.xyz, v) + q.w * v); }

// Extinction of one volume at a point. Exactly zero outside a sphere's radius or a box's faces.
float volumeDensity(int v, vec3 p, float time) {
    vec4 sphere = VOLUME(v, 0), motion = VOLUME(v, 2), box = VOLUME(v, 4);
    vec3 local = p - sphere.xyz;
    float r2 = dot(local, local) / (sphere.w * sphere.w), density = VOLUME(v, 1).w;
    if (r2 >= 1. || density <= 0.) return 0.;
    if (box.x > 0.) {
        vec3 inside = box.xyz - abs(turn(VOLUME(v, 3), local));
        if (any(lessThanEqual(inside, vec3(0.)))) return 0.;
        vec3 edge = smoothstep(vec3(0.), max(min(box.xyz, box.w), 1e-6), inside);
        density *= edge.x * edge.y * edge.z;
    } else density *= (1. - r2) * (1. - r2);
    if (motion.w > 0.) {
        // Two crossed noise planes give billows that drift with the volume's wind.
        vec3 w = (local - motion.xyz * time) * (3. / sphere.w);
        float billow = .5 * (noise2(w.xz + 1.7) + noise2(w.xy * 1.3 + 4.1));
        density *= mix(1., .3 + 1.4 * billow, motion.w);
    }
    return density;
}

// Even noise from the blue of the cloud noise, which holds a random number for each cell. It repeats after 64 of them.
float noise3(vec3 p) {
    vec3 q = floor(p), f = p - q;
    return textureLod(cloudNoise, (q + f * f * (3. - 2. * f) + .5) / 64., 0.).b;
}

// Height of the mist's surface and its amount. Two neighbors along x share a texel. GroundMist.At must agree.
vec2 mistPoint(ivec2 at) {
    vec4 pair = texelFetch(localLightData, ivec2(int(MIST_FIELD.w) + (at.x >> 1), at.y), 0);
    return (at.x & 1) == 0 ? pair.xy : pair.zw;
}
vec2 mistAt(vec2 p) {
    vec2 at = (p - MIST_FIELD.xy) * MIST_FIELD.z;
    float last = MIST_WAKE(0, 1).z - 1.;
    if (any(lessThan(at, vec2(0.))) || any(greaterThanEqual(at, vec2(last)))) return vec2(0.);
    ivec2 q = ivec2(at);
    vec2 f = at - vec2(q);
    return mix(mix(mistPoint(q), mistPoint(q + ivec2(1, 0)), f.x), mix(mistPoint(q + ivec2(0, 1)), mistPoint(q + ivec2(1, 1)), f.x), f.y);
}

// Extinction of the mist at a point. Billows lift and lower its surface and tear holes into it. Bodies push it aside.
float mistDensity(vec3 p) {
    if (MIST_SHAPE.z <= 0.) return 0.;
    vec2 here = mistAt(p.xz);
    float soft = MIST_SHAPE.y, uneven = MIST_SHAPE.w, below = here.x + MIST_SHAPE.x - p.y;
    if (here.y <= 0. || below <= -uneven * soft) return 0.;
    float density = MIST_SHAPE.z * here.y;
    if (uneven > 0.) {
        // The billows lie flat, as cold air does.
        vec3 w = vec3(p.x, 2.2 * p.y, p.z) * MIST_MOTION.z - vec3(MIST_MOTION.x, MIST_MOTION.w, MIST_MOTION.y);
        float broad = noise3(w), fine = noise3(w * 2.7 + vec3(3.1 + broad, .6 * MIST_MOTION.w, 7.7));
        float billow = .65 * broad + .35 * fine;
        below += uneven * soft * (2.4 * billow - 1.4);
        density *= mix(1., smoothstep(.22, .72, billow) * 1.5, uneven);
    }
    density *= smoothstep(0., soft, below);
    int wakes = int(MIST_WAKE(0, 1).w);
    for (int i = 0; i < 6; i++) {
        if (i >= wakes) break;
        vec4 way = MIST_WAKE(i, 0), size = MIST_WAKE(i, 1);
        vec2 along = way.zw - way.xy, from = p.xz - way.xy;
        float t = clamp(dot(from, along) / max(dot(along, along), 1e-6), 0., 1.);
        // It closes again behind the body.
        float off = length(from - along * t) / size.x;
        density *= 1. - size.y * (1. - .8 * t) * (1. - smoothstep(.35, 1., off));
    }
    return density;
}

// The part of a view ray inside one box, up to a limit. The end lies before the start for a miss.
vec2 boxPart(int v, vec3 eye, vec3 ray, float limit) {
    vec3 size = VOLUME(v, 4).xyz;
    vec3 from = turn(VOLUME(v, 3), eye - VOLUME(v, 0).xyz), along = turn(VOLUME(v, 3), ray);
    along = mix(along, vec3(1e-6), lessThan(abs(along), vec3(1e-6)));
    vec3 a = (-size - from) / along, b = (size - from) / along;
    vec3 near = min(a, b), far = max(a, b);
    return vec2(max(max(near.x, near.y), max(near.z, 0.)), min(min(far.x, far.y), min(far.z, limit)));
}

// The part of a view ray from the first box it enters to the last one it leaves, up to a limit.
vec2 boxSpan(vec3 eye, vec3 ray, float limit, int volumes) {
    vec2 span = vec2(limit, 0.);
    for (int v = 0; v < 8; v++) {
        if (v >= volumes) break;
        if (VOLUME(v, 4).x <= 0.) continue;
        vec2 part = boxPart(v, eye, ray, limit);
        if (part.y > part.x) span = vec2(min(span.x, part.x), max(span.y, part.y));
    }
    return span;
}

// Light on a drop: the sky from all around with lightning, the sun and the lamps at its place.
vec3 dropLight(vec3 p, float t, vec3 ray, vec3 l, float time, ivec2 tile, bool clouds, float sun) {
    vec3 sky = pi * AMBIENT.rgb + WEATHER_COVER.z * WEATHER_FLASH.rgb;
    if (FOG_LIGHT.y > 0.) sky += FOG_LIGHT.y * 4. * localScatter(p, t, tile, ray, 0.);
    float lit = .5 * max(l.y, 0.);
    if (lit > 0.) lit *= sunShadow(p) * smokeSun(p);
    if (clouds && lit > 0.) lit *= cloudShadow(p, l, cloudLayer, cloudMap);
    return WEATHER_DROPS.rgb * (sky + sun * lit * SUN_LIGHT);
}

// Falling rain and snow on cylinders around the eye, nearest first: rain on six from 1.5 to 48 units,
// snow on the first four. Each carries a sheet of streaks or flakes that falls and slants with the
// wind, so turning the camera does not move them. A layer stops at the camera depth and under
// shelters. Clearing is the fog's transmittance over limit units and pixelAngle the width of a pixel
// at one unit. Water lets the picture through, so streaks only add light, while flakes cover it.
// Deep rain has few short clear streaks before the eye and many faint ones behind them, in curtains that the wind drives by.
// Painted weather has a few long strokes and flakes in three sizes, and leaves out the farthest cylinder.
// Returns the light of the flakes and their coverage. Glow gets the light of the streaks.
vec4 precipitation(vec3 eye, vec3 ray, float dist, float time, vec3 l, ivec2 tile, bool clouds,
                   float clearing, float limit, float pixelAngle, out vec3 glow) {
    glow = vec3(0.);
    float rain = WEATHER_DRAWN.x, snow = WEATHER_DRAWN.y, heavy = min(fract(WEATHER_DRAWN.z) * 1.001, 1.), deep = floor(WEATHER_DRAWN.z) / 16., varied = mod(WEATHER_DRAWN.w, 2.), painted = floor(WEATHER_DRAWN.w / 2.) / 16.;
    float flat2 = dot(ray.xz, ray.xz);
    if (rain + snow <= 0. || flat2 < 1e-4) return vec4(0.);
    float flatLength = sqrt(flat2);
    float angle = atan(ray.z, ray.x);
    vec2 tangent = vec2(-ray.z, ray.x) / flatLength;
    vec3 sum = vec3(0.);
    float covered = 0.;
    int layers = painted > 0. ? 5 : 6;
    for (int layer = 0; layer < layers; layer++) {
        float radius = 1.5 * exp2(float(layer));
        float t = radius / flatLength;
        if (t >= dist) break;
        vec3 p = eye + ray * t;
        float u = angle * radius, seed = float(layer) * 13.7;
        // The wind leans the sheet around the eye's height. Leaning it around the ground would twist it further with
        // every unit that the eye is above it, until streaks lie flat as arcs.
        float lean = (p.y - eye.y) * dot(WEATHER_WIND.xy, tangent);
        // Where drops come straight at the eye, or leave it, the sheet turns over. Nothing is drawn in that direction.
        float turn = (p.y - eye.y) * dot(WEATHER_WIND.xy, ray.xz) / (flatLength * radius);
        float seen = (1. - covered) * pow(max(clearing, 1e-6), min(t / limit, 1.));
        // Rain: one thin streak per cell. Cells widen with distance, and a whole number of them goes
        // around the cylinder so that the sheet has no seam.
        if (rain > 0.) {
            const float fall = 9.;
            float height = mix(1.2, 3.4, painted);
            float off = float(layer) / 5.;
            float streak = mix(mix(.5 + .55 * heavy, mix(.24, .85, off), deep), 2.1, painted);
            float around = floor(2. * pi * radius / ((.09 + mix(.02, .014, deep) * radius) * (1. + 2.4 * painted) / (1. + .8 * heavy)));
            float width = 2. * pi * radius / around;
            float x = (u + lean / fall) / width;
            float column = mod(floor(x), around);
            float y = (p.y + fall * time) / height + hash21(vec2(column, seed + 5.3));
            vec2 cell = vec2(column, floor(y)) + seed;
            float curtain = .5 + .28 * sin(2. * angle + .5 * time + seed) + .22 * sin(5. * angle - .8 * time + 2. * seed);
            // Painted rain is a few long strokes, in groups with open air between them.
            float group = mix(1., 2.4 * smoothstep(.38, .72, noise2(2.6 * ray.xz / flatLength + vec2(.35 * time + 3. * seed, .22 * p.y + 1.1 * time + seed))), painted);
            if (hash21(cell) < rain * group * mix(1., mix(.55, .5 + .8 * curtain, smoothstep(0., .6, off)), deep)) {
                // A streak never gets narrower than the pixels can show. It fades by as much instead.
                float real = mix((.0015 + .0005 * radius) * (1. + .5 * heavy), .0017 + .0006 * radius, deep) * (1. + painted * (1.6 + 3.4 * hash21(cell + 17.3)));
                float drawn = min(max(real, pixelAngle * t), .2 * width);
                float across = abs(fract(x) - .2 - .6 * hash21(cell + 3.1)) * width / drawn;
                float long_ = streak * mix(1., .6 + .8 * hash21(cell + 5.9), deep);
                float along = (fract(y) - hash21(cell + 7.7) * (1. - long_ / height)) * height / long_;
                float a = max(1. - across, 0.) * clamp(5. * along * (1. - along), 0., 1.) * min(real / drawn, 1.);
                // Sheets fade out before a surface behind them, so they leave no line on the ground.
                a *= STREAK * mix(1., mix(2.4, .85, sqrt(off)), deep) * (.5 + hash21(cell + 11.9)) * smoothstep(0., .1 * radius, dist - t)
                    * smoothstep(.1, .4, abs(1. - turn / fall));
                if (a > 0. && airCover(p, 0) <= .5)
                    glow += a * seen * dropLight(p, t, ray, l, time, tile, clouds, .6);
            }
        }
        // Snow: soft flakes a third of a unit apart that drift and sway as they fall.
        if (snow > 0. && layer < (varied > 0. ? 6 : 4)) {
            float fall = 1.4;
            float x = u + lean / fall;
            float y = p.y + fall * time;
            // Eddies carry whole swarms aside.
            x += varied * (.32 * sin(.9 * y - .5 * time + seed) + .18 * sin(1.7 * u + .8 * time + 2. * seed));
            // Painted flakes stand further apart with distance, so that the far ones are dabs too and not dust.
            float grid = .35 * (1. + .055 * painted * radius), near = layer < 2 ? 1. : 0.;
            vec2 cell = floor(vec2(x, y) / grid) + seed + 41.;
            if (hash21(cell) < snow * mix(1., near > 0. ? .3 : 2.6 * smoothstep(.34, .66, noise2(vec2(x, y) / (.7 + .28 * radius) + seed)), painted)) {
                vec2 center = (floor(vec2(x, y) / grid) + .2 + .6 * vec2(hash21(cell + 1.3), hash21(cell + 9.1))) * grid;
                center.x += .06 * sin(time * 1.7 + 6.28 * hash21(cell + 4.4));
                // Most are small and a few large. Those before the eyes are out of focus.
                float other = hash21(cell + 6.2);
                float size = max((.012 + .004 * radius) * mix(1., .3 + 1.1 * other * other + .35 * near, varied), .7 * varied * pixelAngle * t);
                // A painted flake is a short dab of the brush, turned as it falls, in one of three sizes.
                size = mix(size, max(grid * (near > 0. ? .085 : other < .5 ? .05 : other < .86 ? .09 : .15), pixelAngle * t), painted);
                vec2 aside = vec2(x, y) - center;
                float turned = 6.28 * hash21(cell + 3.7) + time * (hash21(cell + 8.8) - .5);
                vec2 dab = vec2(cos(turned) * aside.x + sin(turned) * aside.y, cos(turned) * aside.y - sin(turned) * aside.x) * vec2(.72, 1.35);
                float r = length(mix(aside, dab, painted)) / size;
                float a = (1. - smoothstep(mix(mix(.5, .35 - .35 * near, varied), .8, painted), 1., r)) * mix(mix(.85, .8 - .4 * near, varied), .9, painted) * smoothstep(.1, .4, abs(1. - turn / fall));
                if (a > 0. && airCover(p, 1) <= .5) {
                    sum += a * (1. - covered) * .9 * dropLight(p, t, ray, l, time, tile, clouds, 1.);
                    covered += a * (1. - covered);
                }
            }
        }
    }
    return vec4(sum, covered);
}

vec3 linearToSrgb(vec3 c) {
    c = clamp(c, 0., 1.);
    return mix(1.055 * pow(c, vec3(1. / 2.4)) - .055, 12.92 * c, lessThanEqual(c, vec3(.0031308)));
}

// Extinction of the height fog summed from the eye over t units.
float fogDepth(vec3 eye, vec3 ray, float t) {
    float k = FOG_SHAPE.y, from = eye.y - FOG_SHAPE.x, rise = ray.y * t, to = from + rise;
    // The difference below loses its digits on a level ray, where the middle stands for the whole.
    if (abs(rise) * k < .01) return FOG_COLOR.w * exp(-k * max(from + .5 * rise, 0.)) * t;
    float a = from > 0. ? (1. - exp(-k * from)) / k : from;
    float b = to > 0. ? (1. - exp(-k * to)) / k : to;
    return FOG_COLOR.w * (b - a) / ray.y;
}

// The part of a ray inside a cone from a light. Nothing is left where the end comes before the start.
vec2 clipCone(vec2 span, vec3 from, vec3 ray, vec3 axis, float cosine) {
    float along = dot(axis, ray), start = dot(axis, from), c2 = cosine * cosine;
    float a = along * along - c2, b = along * start - c2 * dot(ray, from), c = start * start - c2 * dot(from, from);
    if (abs(a) < 1e-5) a = a < 0. ? -1e-5 : 1e-5;
    float root = b * b - a * c;
    if (root <= 0.) return a < 0. ? vec2(1., 0.) : span;
    root = sqrt(root);
    float first = (-b - root) / a, second = (-b + root) / a;
    float lo = min(first, second), hi = max(first, second);
    if (a < 0.) return start + along * .5 * (lo + hi) > 0. ? vec2(max(span.x, lo), min(span.y, hi)) : vec2(1., 0.);
    return along > 0. ? vec2(max(span.x, hi), span.y) : vec2(span.x, min(span.y, lo));
}

// Light that the lamps of this tile scatter toward the eye over limit units. Each lamp is summed over the angle
// at which it sees the ray, where inverse-square light is even, so five samples do and leave no pattern.
// The hazes are the extinction of rain and snow in the open. Early and late hold what haze and volumes add to the
// extinction from the eye to each eighth of the ray.
// Shadows have edges that five samples would miss. A lamp with a shadow takes more, spread evenly over the same angle
// and moved by the offset, and only for the lit share of its light. So a lamp that nothing blocks stays smooth.
vec3 lampGlow(vec3 eye, vec3 ray, float limit, float offset, ivec2 tile, float rainHaze, float snowHaze, vec2 cover, vec4 early, vec4 late) {
    const float at[5] = float[5](-.9061798, -.5384693, 0., .5384693, .9061798);
    vec4 grid = localLights[1], slices = localLights[2];
    float g = FOG_SHAPE.z;
    // The eye's end of fogDepth is the same for every sample, and the other end uses the density there.
    float k = FOG_SHAPE.y, low = eye.y - FOG_SHAPE.x;
    float below = low > 0. ? (1. - exp(-k * low)) / k : low;
    vec3 sum = vec3(0.);
    int taps = clamp(4 + int(FOG_LIGHT.z) / 2, 8, 40);
    // A complete dense grid can use one bit per lamp in this tile, in ascending light order.
    // Each texel holds four exact 24-bit integers. Only truncated or sparse grids visit slices.
    bool clustered = FOG_SELECTION == 0, masked = FOG_SELECTION > 1;
    int lights = int(localLights[0].x);
    int lists = clustered ? int(grid.z) : masked ? (lights + 23) / 24 : 1;
    for (int slice = 0; slice < lists; slice++) {
        int first = 0, count = lights;
        int mask = 0;
        if (masked) {
            int address = ((slice / 4) * int(grid.y) + tile.y) * int(grid.x) + tile.x;
            mask = int(lightTexel(FOG_SELECTION + address)[slice & 3]);
            count = bitCount(mask);
        } else if (clustered) {
            if (slice > 0 && slices.x * exp(float(slice) / slices.y) > limit) break;
            int cluster = (slice * int(grid.y) + tile.y) * int(grid.x) + tile.x;
            vec4 ranges = lightTexel(int(grid.w) + cluster / 2);
            vec2 entry = (cluster & 1) == 0 ? ranges.xy : ranges.zw;
            first = int(entry.x);
            count = int(entry.y);
        }
        for (int m = 0; m < count; m++) {
            int item = first + m;
            int i = item;
            if (masked) {
                i = 24 * slice + findLSB(mask);
                mask &= mask - 1;
            } else if (clustered) i = int(lightTexel(int(slices.z) + item / 4)[item & 3]);
            vec4 source = lightTexel(4 * i);
            vec3 from = eye - source.xyz;
            float middle = -dot(from, ray), r2 = source.w * source.w;
            float near2 = max(dot(from, from) - middle * middle, 0.);
            if (near2 >= r2) continue;
            float reach = sqrt(r2 - near2);
            vec2 span = vec2(max(middle - reach, 0.), min(middle + reach, limit));
            if (span.y <= span.x) continue;
            // A lamp is listed in every slice it reaches. Count it where the ray enters its range.
            if (clustered) {
                float enter = mix(span.x, span.y, .001);
                int home = enter <= slices.x ? 0 : int(floor(log(enter / slices.x) * slices.y));
                if (home != slice) continue;
            }
            vec4 settings = lightTexel(4 * i + 3), intensity = lightTexel(4 * i + 1), cone = vec4(0.);
            if (settings.z <= 0.) continue;
            bool spot = intensity.w > .5;
            int moreAt = int(grid.w) + 3 * (i - int(localLights[0].x));
            vec4 more = abs(intensity.w - .5) > 1. ? lightTexel(moreAt) : vec4(0.);
            float own = more.y;
            bool area = spot && more.z > 0., patterned = more.z < 0.;
            if (NO_LAMP_PATTERNS) patterned = false;
            vec3 side = vec3(0.), rise = vec3(0.);
            if (patterned) cone = lightTexel(4 * i + 2);
            if (spot) {
                cone = lightTexel(4 * i + 2);
                if (cone.w > 0.) span = clipCone(span, from, ray, cone.xyz, cone.w);
                if (span.y <= span.x) continue;
            }
            // Light stops growing within .1 units of a lamp.
            float h = max(sqrt(near2), .1), shift = 0.;
            if (area) {
                // Only the half of the air that it faces is lit.
                float along = dot(cone.xyz, ray), plane = -dot(cone.xyz, from);
                if (abs(along) < 1e-5) { if (plane > 0.) continue; }
                else if (along > 0.) span.x = max(span.x, plane / along);
                else span.y = min(span.y, plane / along);
                if (span.y <= span.x) continue;
                side = lightTexel(moreAt + 1).xyz;
                rise = lightTexel(moreAt + 2).xyz;
                // Samples gather where the ray passes the rectangle, and as close as its light changes there.
                vec2 nearest = areaNearest(from, ray, side, rise);
                shift = nearest.x - middle;
                middle = nearest.x;
                h = max(max(nearest.y, min(length(side), length(rise))), .1);
            }
            float a = atan((span.x - middle) / h), b = atan((span.y - middle) / h);
            // The samples lie in pairs around the middle, so the sum rule for tangents needs three of them, not five.
            float center = tan(.5 * (a + b));
            vec2 sides = tan(.5 * (b - a) * vec2(at[3], at[4]));
            float total = 0., whole = 0., lit = 0.;
            vec3 colored = vec3(0.);
            // Mist can be thin at the lamp and thick a little further on, where a body parts it or its surface ends. Five
            // samples lie so close to the lamp that they would miss that, so mist takes more, spread over all distances.
            int smoothTaps = MIST_SHAPE.z > 0. ? 14 : 5;
            float nearest = 0., reaches = 0.;
            if (smoothTaps > 5) {
                nearest = asinh((span.x - middle) / h);
                reaches = asinh((span.y - middle) / h) - nearest;
            }
            // Those are enough to find the edges of shadows and patterns too.
            bool shadowed = settings.y > .5 || patterned, both = shadowed && smoothTaps > 5;
            int last = shadowed && !both ? smoothTaps + taps : smoothTaps;
            for (int n = 0; n < last; n++) {
                float place = n == 2 ? 0. : n == 0 ? -sides.y : n == 1 ? -sides.x : n == 3 ? sides.x : sides.y;
                if (n >= smoothTaps) place = tan((b - a) * ((float(n - smoothTaps) + offset) / float(taps) - .5));
                float x = h * (center + place) / (1. - center * place);
                if (smoothTaps > 5 && n < smoothTaps) x = h * sinh(nearest + reaches * (float(n) + offset) / float(smoothTaps));
                float t = middle + x, y = x + shift;
                float d2 = max(near2 + y * y, 1e-8), ratio = min(d2 / r2, 1.), cosine = -y * inversesqrt(d2);
                vec4 glow = vec4(0.);
                vec3 p = eye + ray * t;
                float light = (1. - ratio * ratio) * (1. - ratio * ratio) * (h * h + x * x) / (h * max(d2, .01));
                if (own != 0.) light *= pow(max(d2, .0001), own);
                if (area) {
                    glow = areaGlow(p - source.xyz, cone.xyz, side, rise, more.z);
                    light *= max(d2, .01) * glow.w;
                } else if (spot) {
                    float angle = dot(cone.xyz, p - source.xyz) * inversesqrt(d2);
                    light *= settings.x > cone.w ? smoothstep(cone.w, settings.x, angle) : step(cone.w, angle);
                }
                if (light <= 0.) continue;
                float high = p.y - FOG_SHAPE.x, thin = exp(-k * max(high, 0.)), fog = FOG_COLOR.w * thin;
                float depth = abs(high - low) * k < .01 ? fogDepth(eye, ray, t)
                    : FOG_COLOR.w * ((high > 0. ? (1. - thin) / k : high) - below) / ray.y;
                bool open = t < cover.x || t > cover.y;
                if (rainHaze > 0.) fog += open ? rainHaze : rainHaze * (1. - airCover(p, 0));
                if (snowHaze > 0.) fog += open ? snowHaze : snowHaze * (1. - airCover(p, 1));
                fog += mistDensity(p);
                float eighth = clamp(8. * t / limit, 0., 7.999);
                int part = int(eighth);
                float before = part == 0 ? 0. : part <= 4 ? early[part - 1] : late[part - 5];
                float after = part < 4 ? early[part] : late[part - 4];
                float thicker = mix(before, after, fract(eighth));
                light *= fog * exp(-depth - thicker) * (area ? areaPhase(g, ray, glow.xyz) : phase(g, cosine));
                vec3 passed = vec3(1.);
                if (patterned) {
                    float apart = smoothTaps > 5 ? reaches / float(smoothTaps) * sqrt(h * h + x * x) : (b - a) / float(taps) * (h * h + x * x) / h;
                    if (smoothTaps > 5 || n >= smoothTaps) passed = lampPattern(moreAt, cone.xyz, p - source.xyz, ray * (.5 * apart), vec3(0.));
                }
                if (smoothTaps > 5) {
                    if (both && light > 0.) light *= lampVisibility(i, settings.y, intensity.w, source.xyz, p);
                    light *= 2. * h * inversesqrt(h * h + x * x) * reaches / (float(smoothTaps) * (b - a));
                    total += light;
                    colored += light * passed;
                } else if (n < smoothTaps) {
                    // The five quadrature weights are symmetric about the middle sample.
                    total += (n == 2 ? .5688889 : n == 1 || n == 3 ? .4786287 : .2369269) * light;
                } else {
                    whole += light;
                    light *= lampVisibility(i, settings.y, intensity.w, source.xyz, p);
                    lit += light;
                    colored += light * passed;
                }
            }
            if (patterned) intensity.rgb *= colored / max(smoothTaps > 5 ? total : lit, 1e-20);
            if (whole > 0.) total *= lit / whole;
            sum += intensity.rgb * settings.z * total * .5 * (b - a);
        }
    }
    return FOG_LIGHT.y * FOG_COLOR.rgb * sum;
}

// Marches the fog and the volumes over limit units from the eye. Neighbors differ in offset, which hides the steps.
void march(vec3 eye, vec3 ray, vec3 l, float limit, int steps, float offset, ivec2 tile,
           out vec3 scattered, out float transmittance) {
    float time = EYE.w, g = FOG_SHAPE.z;
    int volumes = int(AMBIENT.w);
    bool clouds = CLOUD_LAYER.y > 0. && CLOUD_MOTION.w > 0.;
    float sunPhase = pi * (dot(l, l) > 0. ? FOG_LIGHT.x : 0.) * phase(g, dot(ray, l));
    bool sunlit = sunPhase > 0. && any(greaterThan(SUN_LIGHT, vec3(0.)));
    float rainHaze = .012 * WEATHER_OPEN.w, snowHaze = .03 * WEATHER_WIND.z;
    bool lamps = FOG_LIGHT.y > 0. && localLights[0].x > .5, halos = lamps && FOG_COLOR.w + rainHaze + snowHaze + MIST_SHAPE.z > 0.;
    vec2 cover = rainHaze + snowHaze > 0. ? coverSpan(eye, ray, limit) : vec2(limit, 0.);
    if (!sunlit && volumes == 0 && MIST_SHAPE.z <= 0. && cover.y <= cover.x) {
        // Sky light in even fog needs no steps.
        float haze = rainHaze + snowHaze;
        transmittance = exp(-fogDepth(eye, ray, limit) - haze * limit);
        scattered = FOG_COLOR.rgb * AMBIENT.rgb * (1. - transmittance);
        if (halos) scattered += lampGlow(eye, ray, limit, offset, tile, rainHaze, snowHaze, cover,
            haze * limit * vec4(.125, .25, .375, .5), haze * limit * vec4(.625, .75, .875, 1.));
        return;
    }
    // A room is short next to the whole path. Up to half the samples go where the ray crosses boxes, fewer for a
    // crossing shorter than a step, so the picture changes smoothly as the span opens. Without boxes all steps are equal.
    vec2 span = boxSpan(eye, ray, limit, volumes);
    float even = limit / float(steps), crossed = max(span.y - span.x, 0.);
    float extra = .5 * (1. - crossed / limit) * crossed / (crossed + even);
    // Samples per unit outside and inside the span, as shares of the total, and the shares used up at its ends.
    float sparse = (1. - extra) / limit, dense = crossed > 0. ? sparse + extra / crossed : sparse;
    float enter = crossed > 0. ? span.x * sparse : 2., leave = enter + crossed * dense;
    scattered = vec3(0.);
    transmittance = 1.;
    // Extinction beside the height fog, summed from the eye to each eighth of the ray.
    vec4 early = vec4(0.), late = vec4(0.);
    float thicker = 0.;
    for (int k = 0; k < 256; k++) {
        if (k >= steps) break;
        float share = (float(k) + offset) / float(steps), t = share / sparse, dt = even;
        if (extra > 0.) {
            bool within = share >= enter && share < leave;
            if (share >= enter) t = within ? span.x + (share - enter) / dense : span.y + (share - leave) / sparse;
            dt = 1. / (float(steps) * (within ? dense : sparse));
        }
        airStep = dt;
        vec3 p = eye + ray * t;
        float fog = FOG_COLOR.w * exp(-FOG_SHAPE.y * max(p.y - FOG_SHAPE.x, 0.));
        float base = fog;
        // Falling rain and snow thicken the air outside shelters.
        bool open = t < cover.x || t > cover.y;
        if (rainHaze > 0.) fog += open ? rainHaze : rainHaze * (1. - airCover(p, 0));
        if (snowHaze > 0.) fog += open ? snowHaze : snowHaze * (1. - airCover(p, 1));
        fog += mistDensity(p);
        float extinction = fog;
        vec3 smoke = vec3(0.);
        for (int v = 0; v < 8; v++) {
            if (v >= volumes) break;
            float density = volumeDensity(v, p, time);
            if (density <= 0.) continue;
            vec4 material = VOLUME(v, 1);
            extinction += density;
            smoke += material.rgb * density;
        }
        if (extinction <= 1e-7) continue;
        float sun = sunlit ? sunShadow(p) : 0.;
        if (sun > 0.) sun *= smokeSun(p);
        if (clouds && sun > 0.) sun *= cloudShadow(p, l, cloudLayer, cloudMap);
        vec3 light = sunPhase * sun * SUN_LIGHT + AMBIENT.rgb;
        vec3 source = (FOG_COLOR.rgb * fog + smoke) * light;
        // Lamps light the volumes here. Their glow in the fog itself comes from lampGlow.
        if (lamps && any(greaterThan(smoke, vec3(0.)))) source += smoke * FOG_LIGHT.y * localScatter(p, t, tile, ray, g);
        float fade = exp(-extinction * dt);
        // Integrate constant in-scattering over the step against its own extinction.
        scattered += transmittance * source * (1. - fade) / extinction;
        transmittance *= fade;
        thicker += (extinction - base) * dt;
        vec4 passed = vec4(t + .5 * dt);
        early = mix(early, vec4(thicker), greaterThanEqual(limit * vec4(.125, .25, .375, .5), passed));
        late = mix(late, vec4(thicker), greaterThanEqual(limit * vec4(.625, .75, .875, 2.), passed));
    }
    if (halos) scattered += lampGlow(eye, ray, limit, offset, tile, rainHaze, snowHaze, cover, early, late);
}

vec2 ndcAt(vec2 position, ivec2 size) {
    vec2 ndc = position / vec2(size) * 2. - 1.;
    ndc.y = -ndc.y;
    return ndc;
}

// The direction and length of one of the rays that stand for 2 x 2 pixels, as the first pass marched it.
vec4 marchedRay(ivec2 at, ivec2 size) {
    ivec2 texel = 2 * at;
    vec4 hit = fogMatrices[0] * vec4(ndcAt(vec2(texel) + 1., size), texelFetch(sceneDepth, texel, 0).r, 1.);
    vec3 path = hit.xyz / hit.w - EYE.xyz;
    float dist = length(path);
    return dist > 1e-5 && dist < 1e30 ? vec4(path / dist, min(dist, FOG_SHAPE.w)) : vec4(0.);
}

// Boxes have sharp faces. Two rays share their fog only when they cross the same boxes over nearly the same length.
bool sameBoxes(vec3 eye, vec3 ray, float limit, vec4 other) {
    int volumes = int(AMBIENT.w);
    for (int v = 0; v < 8; v++) {
        if (v >= volumes) break;
        if (VOLUME(v, 4).x <= 0.) continue;
        vec2 a = boxPart(v, eye, ray, limit), b = boxPart(v, eye, other.xyz, other.w);
        if (a.y <= a.x && b.y <= b.x) continue;
        if (a.y <= a.x || b.y <= b.x) return false;
        if (max(abs(a.x - b.x), abs(a.y - b.y)) * VOLUME(v, 1).w > .05) return false;
    }
    return true;
}

// Largest extinction that the fog and the volumes can have between two distances on a ray.
float densest(vec3 eye, vec3 ray, float near, float far) {
    float low = min(eye.y + ray.y * near, eye.y + ray.y * far);
    float sum = FOG_COLOR.w * exp(-FOG_SHAPE.y * max(low - FOG_SHAPE.x, 0.)) + .012 * WEATHER_OPEN.w + .03 * WEATHER_WIND.z;
    if (MIST_SHAPE.z > 0.)
        for (int k = 0; k < 3; k++) {
            vec3 p = eye + ray * mix(near, far, .5 * float(k));
            vec2 here = mistAt(p.xz);
            if (here.y > 0. && p.y < here.x + MIST_SHAPE.x + MIST_SHAPE.w * MIST_SHAPE.y) { sum += MIST_SHAPE.z; break; }
        }
    int volumes = int(AMBIENT.w);
    for (int v = 0; v < 8; v++) {
        if (v >= volumes) break;
        if (VOLUME(v, 4).x > 0.) {
            vec2 part = boxPart(v, eye, ray, far);
            if (part.y > max(part.x, near)) sum += 1.7 * VOLUME(v, 1).w;
            continue;
        }
        vec4 sphere = VOLUME(v, 0);
        vec3 local = sphere.xyz - eye;
        float middle = dot(local, ray), r2 = sphere.w * sphere.w;
        float inside = r2 - (dot(local, local) - middle * middle);
        if (inside <= 0.) continue;
        float reach = sqrt(inside), depth = inside / r2;
        if (middle - reach < far && middle + reach > near) sum += 1.7 * depth * depth * VOLUME(v, 1).w;
    }
    return sum;
}

// Four weights of a cubic B-spline.
vec4 spline(float f) {
    float g = 1. - f, f2 = f * f, g2 = g * g;
    return vec4(g2 * g, 4. - 3. * f2 * (2. - f), 4. - 3. * g2 * (2. - g), f2 * f) / 6.;
}

// The same from 4 x 4 marched pixels. The noise repeats after about as many, so its pattern disappears where the steps are
// long. False where too little of them ends at the distance of the pixel.
bool blendWide(ivec2 texel, ivec2 size, vec3 eye, vec3 ray, float limit, out vec4 fog) {
    ivec2 last = (size - 1) >> 1, first = ((texel - 1) >> 1) - 1;
    vec2 f = .75 - .5 * vec2(texel & 1);
    vec4 across = spline(f.x), down = spline(f.y), sum = vec4(0.);
    float ends[16], total = 0., mean = 0., near = limit, far = limit;
    // Constant indices let the GPU issue independent reads without dynamically indexing
    // a private array for each pixel. Accumulate both passes in the same row order.
#define ROW(TAP,Y) TAP(0,Y) TAP(1,Y) TAP(2,Y) TAP(3,Y)
#define READ_END(X,Y) { \
        float endAt = marchedRay(clamp(first + ivec2(X, Y), ivec2(0), last), size).w; \
        ends[4 * Y + X] = endAt; \
        near = min(near, endAt); \
        far = max(far, endAt); \
        mean += across[X] * down[Y] * endAt; \
    }
    ROW(READ_END,0) ROW(READ_END,1) ROW(READ_END,2) ROW(READ_END,3)
#undef READ_END
    float density = densest(eye, ray, near, far);
    bool whole = (far - near) * density < .25 && abs(mean - limit) * density < .02;
    // Thick fog in front hides what the other length adds.
#define BLEND(X,Y) { \
        float weight = across[X] * down[Y]; \
        vec4 marchedFog = texelFetch(marched, clamp(first + ivec2(X, Y), ivec2(0), last), 0); \
        if (whole || abs(ends[4 * Y + X] - limit) * density * marchedFog.a <= .035) { \
            sum += weight * marchedFog; \
            total += weight; \
        } \
    }
    ROW(BLEND,0) ROW(BLEND,1) ROW(BLEND,2) ROW(BLEND,3)
#undef BLEND
#undef ROW
    fog = sum / max(total, 1e-5);
    return total > .15;
}

// The fog of a pixel from the marched pixels around it. Pixels that end at another distance count only when
// little fog lies between the two ends. False when none is left, as on a leaf thinner than two pixels.
bool blendMarched(ivec2 texel, ivec2 size, vec3 eye, vec3 ray, float limit, out vec4 fog) {
    const float tolerance = .02;
    if (AMBIENT.w <= 0. && blendWide(texel, size, eye, ray, limit, fog)) return true;
    ivec2 last = (size - 1) >> 1, first = (texel - 1) >> 1;
    // Rays pass between four pixels, so every pixel lies a quarter of the way from its nearest ray to the next.
    vec2 f = .75 - .5 * vec2(texel & 1);
    vec4 weights = vec4((1. - f.x) * (1. - f.y), f.x * (1. - f.y), (1. - f.x) * f.y, f.x * f.y);
    ivec2 across = min(first + 1, last);
    first = max(first, ivec2(0));
    ivec2 right = ivec2(across.x, first.y), below = ivec2(first.x, across.y);
    vec4 a = marchedRay(first, size), b = marchedRay(right, size), c = marchedRay(below, size), d = marchedRay(across, size);
    vec4 ends = vec4(a.w, b.w, c.w, d.w);
    float near = min(limit, min(min(ends.x, ends.y), min(ends.z, ends.w)));
    float far = max(limit, max(max(ends.x, ends.y), max(ends.z, ends.w)));
    float density = densest(eye, ray, near, far);
    // On a slope the ends differ but their mean fits.
    if ((far - near) * density > .25 || abs(dot(weights, ends) - limit) * density > tolerance)
        weights *= vec4(lessThanEqual(abs(ends - limit) * density, vec4(tolerance)));
    if (AMBIENT.w > 0.) weights *= vec4(sameBoxes(eye, ray, limit, a), sameBoxes(eye, ray, limit, b),
        sameBoxes(eye, ray, limit, c), sameBoxes(eye, ray, limit, d));
    float sum = dot(weights, vec4(1.));
    if (sum <= 0.) return false;
    fog = (weights.x * texelFetch(marched, first, 0) + weights.y * texelFetch(marched, right, 0)
        + weights.z * texelFetch(marched, below, 0) + weights.w * texelFetch(marched, across, 0)) / sum;
    return true;
}

// Fog as a display color with its coverage.
vec3 fogDisplay(vec3 radiance, float coverage) {
    return coverage > 1e-5 ? linearToSrgb(radiance / coverage) * coverage : vec3(0.);
}

vec2 cloudSpan(vec3 eye, vec3 ray);
vec4 marchClouds(vec3 eye, vec3 ray, vec2 span, float offset);

// The clouds of a pixel from four blended taps, which stand for a cubic B-spline over 4 x 4 rays. It evens out the
// noise between their steps.
vec4 cloudPicture(vec2 uv) {
    vec2 size = vec2(textureSize(cloudImage, 0)), at = uv * size - .5, f = fract(at);
    at -= f;
    vec2 g = 1. - f, a = g * g * g / 6., b = 2. / 3. - .5 * f * f * (2. - f), d = f * f * f / 6., c = 1. - a - b - d;
    vec2 low = a + b, high = c + d, first = (at - .5 + b / low) / size, second = (at + 1.5 + d / high) / size;
    return low.y * (low.x * textureLod(cloudImage, first, 0.) + high.x * textureLod(cloudImage, vec2(second.x, first.y), 0.))
        + high.y * (low.x * textureLod(cloudImage, vec2(first.x, second.y), 0.) + high.x * textureLod(cloudImage, second, 0.));
}

// Clouds as brush strokes, CLOUD_FIELD.z radians wide. A stroke lies on the sky and takes the cloud at its middle, so
// its edge is the edge of the brush. Rows of strokes go round the sky, each with a whole number of them.
vec4 cloudStrokes(vec2 uv, vec3 ray, vec3 right, vec3 down) {
    float up = asin(clamp(ray.y, -1., 1.)), round = atan(ray.z, ray.x), best = -1.;
    vec2 middle = uv;
    vec4 tone = vec4(0.);
    // A narrow brush lies over a wide one and leaves some of it open, so most points need only the first of the two.
    for (int pass = 1; pass >= 0 && best < 0.; pass--) {
        float high = CLOUD_FIELD.z * (pass == 0 ? 1.7 : 1.), row = floor(up / high);
        for (int y = -1; y <= 1; y++) {
            float line = row + float(y), level = (line + .5) * high;
            float count = max(floor(6.2831853 * max(cos(level), .02) / (1.9 * high)), 3.), step_ = 6.2831853 / count;
            float column = floor((round + 3.14159265) / step_);
            for (int x = -1; x <= 1; x++) {
                float which = mod(column + float(x), count);
                vec2 cell = vec2(which, line + 173. * float(pass));
                float a = hash21(cell + 3.7), b = hash21(cell * 1.7 + 91.3), order = hash21(cell + 517.1);
                if (order <= best || pass == 1 && a > .62) continue;
                float az = (which + .5 + .5 * (a - .5)) * step_ - 3.14159265, el = level + .6 * (b - .5) * high;
                vec3 to = vec3(cos(el) * cos(az), sin(el), cos(el) * sin(az)) - ray;
                vec3 side = normalize(vec3(-ray.z, 0., ray.x) + vec3(1e-5, 0., 0.));
                vec2 d = -vec2(dot(to, side), dot(to, cross(side, ray)));
                float turn = 2.2 * (hash21(cell + 41.) - .5), cs = cos(turn), sn = sin(turn);
                d = vec2(cs * d.x + sn * d.y, cs * d.y - sn * d.x) / (high * vec2(1.75, .8));
                // Both ends run out in single bristles, and the sides are a little bent.
                d.y += .22 * (a - .5) * d.x * d.x * 4.;
                float end = 1. - .32 * noise2(vec2(d.y * 6. + a * 40., b * 20.));
                if (abs(d.y) > 1. - .35 * d.x * d.x || abs(d.x) > end) continue;
                best = order;
                middle = uv + vec2(dot(to, right) / dot(right, right), dot(to, down) / dot(down, down));
                tone = vec4(a, b, d);
            }
        }
    }
    vec4 cloud = cloudPicture(clamp(middle, vec2(0.), vec2(1.)));
    if (cloud.a < 0.) return cloudPicture(uv);
    if (best < 0.) return cloud;
    // The colour differs from stroke to stroke, and single hairs of the brush show in it.
    float hair = noise2(vec2(tone.w * 7. + tone.x * 50., tone.z * 1.4 + tone.y * 9.)) - .5;
    float cover = 1. - cloud.a;
    if (cover < 1e-3) return vec4(0., 0., 0., 1.);
    // Paint covers what lies behind it or it does not, so the soft rim of a cloud becomes single strokes.
    float covers = smoothstep(.22, .72, cover);
    cloud = vec4(cloud.rgb * covers / cover, 1. - covers);
    // Shade turns blue, light keeps the color of the sun. Between them lies the light of a cloud in full sun.
    vec3 weigh = vec3(.2126, .7152, .0722);
    float full = dot(.55 * FOG_LIGHT.x * SUN_LIGHT + 1.2 * AMBIENT.rgb, weigh);
    float shade = 1. - smoothstep(.25, .85, dot(cloud.rgb, weigh) / max(covers * full, 1e-6));
    cloud.rgb *= mix(vec3(1.04, 1.01, .97), vec3(.62, .73, 1.0), shade);
    cloud.rgb *= (1. + .16 * (tone.x - .5) + .12 * hair) * mix(vec3(1.05, 1., .94), vec3(.95, 1., 1.06), tone.y);
    return cloud;
}

void main() {
    ivec2 size = textureSize(sceneDepth, 0);
    // A pixel of the smaller image covers four. Its ray passes between them and ends at the depth of the first.
    ivec2 texel = min(PASS == 1 ? 2 * ivec2(gl_FragCoord.xy) : ivec2(gl_FragCoord.xy), size - 1);
    vec2 position = PASS == 1 ? vec2(texel) + 1. : gl_FragCoord.xy;
    vec2 ndc = ndcAt(position, size);
    float d = texelFetch(sceneDepth, texel, 0).r;
    bool sky = d <= SKY_DEPTH;
    vec4 hit = fogMatrices[0] * vec4(ndc, d, 1.);
    vec3 eye = EYE.xyz, l = unitOr(SUN.xyz, vec3(0.));
    // Indoor scenes may have no sun. A zero direction then scatters no sunlight.
    float sunScale = dot(l, l) > 0. ? FOG_LIGHT.x : 0.;
    vec3 path = hit.xyz / hit.w - eye;
    float dist = length(path);
    if (!(dist > 1e-5) || !(dist < 1e30)) {
        pixel = vec4(0., 0., 0., 1.);
        return;
    }
    vec3 ray = path / dist;
    float time = EYE.w;
    float limit = min(dist, FOG_SHAPE.w);
    int steps = max(int(FOG_LIGHT.z), 1);
    // Count rows from the bottom.
    // The smaller image counts its own pixels, because the noise only covers the steps between direct neighbors.
    vec2 rows = gl_FragCoord.xy;
    rows.y = float(PASS == 1 ? (size.y + 1) / 2 : size.y) - rows.y;
    float offset = fract(dither(rows) + PHASE);
    vec4 grid = localLights[1];
    ivec2 tile = ivec2(clamp(floor((.5 * ndc + .5) * grid.xy), vec2(0.), max(grid.xy - 1., vec2(0.))));
    bool clouds = CLOUD_LAYER.y > 0. && CLOUD_MOTION.w > 0.;
    vec3 scattered;
    float transmittance;
    vec4 blended = vec4(0.);
    if (PASS == 2 && blendMarched(texel, size, eye, ray, limit, blended)) {
        scattered = blended.rgb;
        transmittance = blended.a;
    } else {
        march(eye, ray, l, limit, steps, offset, tile, scattered, transmittance);
    }
    if (PASS == 1) {
        pixel = vec4(clamp(scattered, 0., 65504.), transmittance);
        return;
    }
    float clearing = transmittance;
    // Smoke that a resolve function drew has less air in front of it than the surface behind it, and needs its own fog.
    vec4 smoke = vec4(0.), air = vec4(0., 0., 0., 1.);
    float smokeAt = dist;
    if (SMOKE_LAYER > 0) {
        smoke = texelFetch(resolvedSmoke, texel, 0);
        smoke.a = clamp(smoke.a, 0., 1.);
        air = vec4(scattered, transmittance);
        if (smoke.a > 0. || any(greaterThan(smoke.rgb, vec3(0.)))) {
            vec4 layered = texelFetch(accumulationLayer, texel, 0);
            float weight = layered[(SMOKE_LAYER - 1) / 4];
            if (weight > 1e-4) smokeAt = clamp(layered[(SMOKE_LAYER - 1) & 3] / weight, 1e-3, dist);
            // The way is shorter and the smoke soft, so fewer steps do.
            if (smokeAt < limit) march(eye, ray, l, smokeAt, clamp(steps / 3, 1, 16), offset, tile, air.rgb, air.a);
        }
    }
    bool layer = CLOUD_LAYER.y > 0.;
    if (NO_CLOUD_SHADOWS) layer = false;
    if (layer) {
        vec2 span = cloudSpan(eye, ray);
        if (!sky) span.y = min(span.y, dist);
        if (span.y > span.x) {
            vec4 cloud = vec4(0., 0., 0., -1.);
            // A pixel that sees through the whole layer can share the smaller picture. Mountains inside a cloud cannot.
            if (CLOUD_SHAPE.w > .5 && (sky || dist > span.y)) {
                vec2 uv = gl_FragCoord.xy / vec2(size);
                if (CLOUD_FIELD.z > 0.) {
                    vec4 right = fogMatrices[0] * vec4(ndcAt(gl_FragCoord.xy + vec2(1., 0.), size), d, 1.);
                    vec4 down = fogMatrices[0] * vec4(ndcAt(gl_FragCoord.xy + vec2(0., 1.), size), d, 1.);
                    cloud = cloudStrokes(uv, ray, (normalize(right.xyz / right.w - eye) - ray) * float(size.x),
                        (normalize(down.xyz / down.w - eye) - ray) * float(size.y));
                } else cloud = cloudPicture(uv);
            }
            if (cloud.a < 0.) cloud = marchClouds(eye, ray, span, offset);
            scattered += transmittance * cloud.rgb;
            transmittance *= cloud.a;
            if (smokeAt > span.y) air = vec4(air.rgb + air.a * cloud.rgb, air.a * cloud.a);
        }
    }
    // Drops in front of the fog catch sky light, sunlight, nearby lamps and lightning.
    vec3 glow = vec3(0.);
    if (WEATHER_DRAWN.x + WEATHER_DRAWN.y > 0.) {
        // The step to the next pixel in x at the surface, scaled back to one unit from the eye.
        float pixelAngle = 2. * length(fogMatrices[0][0].xyz) / (float(size.x) * max(abs(hit.w) * dist, 1e-20));
        vec4 flakes = precipitation(eye, ray, dist, time, l, tile, clouds, clearing, limit, pixelAngle, glow);
        scattered = scattered * (1. - flakes.a) + flakes.rgb;
        transmittance *= 1. - flakes.a;
        air = vec4(air.rgb * (1. - flakes.a) + flakes.rgb, air.a * (1. - flakes.a));
        glow *= SUN.w;
    }
    vec3 radiance = scattered * SUN.w, nearer = air.rgb * SUN.w;
    // The world shows through what the smoke leaves open. The smoke covers the fog behind it as well.
    float open = 1. - smoke.a;
    if (FOG_LIGHT.w > .5) {
        pixel = vec4(clamp(radiance * open + nearer * smoke.a + smoke.rgb * air.a + glow, 0., 65504.), transmittance * open);
        return;
    }
    // Display-encoded worlds blend fog as a display color with coverage 1 - transmittance,
    // like the legacy haze, so a fogged pixel keeps its brightness ordering.
    // Half a code value of the same dither breaks up 8-bit bands in smooth fog gradients.
    float coverage = 1. - transmittance;
    vec3 display = fogDisplay(radiance, coverage);
    display = max(display + (offset - .5) / 255. * coverage, 0.);
    if (SMOKE_LAYER > 0) display = display * open + fogDisplay(nearer, 1. - air.a) * smoke.a + smoke.rgb * air.a;
    // Streaks add light in linear color. Stand in for that with a screen blend, which never darkens
    // what is behind them. Half the encoded value suits middle tones.
    vec3 added = .5 * linearToSrgb(glow);
    float veil = min(added.r, min(added.g, added.b));
    pixel = vec4(display * (1. - veil) + added, transmittance * open * (1. - veil));
}
