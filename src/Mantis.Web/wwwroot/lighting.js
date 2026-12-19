// Generated from Mantis.Graphics/Shaders by compile.sh. Edit the GLSL sources.
export const litVertex = `#version 300 es
#define WEB
#ifdef WEB
precision highp float;
#define VARY(n)
uniform mat4 viewProjection;
uniform mat4 lightViewProjection;
uniform vec4 eyeTime;
uniform vec4 sunExposure;
uniform vec4 flash;
uniform vec4 haze;
uniform vec4 material;
uniform vec4 pbrBase;
uniform vec4 pbrEmissionNormal;
uniform vec4 pbrFactors;
uniform vec4 pbrRegion;
uniform vec4 pbrTransmission;
#else
#define VARY(n) layout(location=n)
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
    // Mapped transmission fraction, index of refraction and thickness.
    vec4 pbrTransmission;
};
#endif
layout(location=0) in vec3 position;
layout(location=1) in vec3 normal;
layout(location=2) in vec4 color;
layout(location=3) in vec2 uv;
#ifdef WGPU
// WGSL takes matrix attributes as four columns.
layout(location=4) in vec4 model0;
layout(location=5) in vec4 model1;
layout(location=6) in vec4 model2;
layout(location=7) in vec4 model3;
#define model mat4(model0, model1, model2, model3)
#else
layout(location=4) in mat4 model;
#endif
layout(location=8) in vec4 tint;
#ifdef MAPPED
layout(location=9) in vec2 uv1;
// The cutout and color passes share these inputs, including instance alpha.
VARY(0) out vec4 albedo;
VARY(1) out vec4 coord;
VARY(11) flat out vec4 baseFactor;
VARY(14) flat out vec4 mapRegion;
#elif !defined(SHADOW)
VARY(0) out vec4 albedo;
VARY(1) out vec2 coord;
#endif
#ifndef SHADOW
VARY(2) out vec3 world;
VARY(3) out vec3 surfaceNormal;
VARY(4) out vec3 shadowCoord;
VARY(5) flat out vec4 camera;
VARY(6) flat out vec4 sun;
VARY(7) flat out vec4 pointSource;
VARY(8) flat out vec4 fog;
// The selector and linear output flag. Mapped programs append the index of refraction and thickness,
// others the draw index and debug view of a debug capture.
VARY(9) flat out vec4 surfaceMode;
// Clip x, y and w, then the soft distance of a transparent draw (Batch.SoftDistance).
VARY(10) out vec4 screenPosition;
#ifndef MAPPED
VARY(11) flat out vec4 baseFactor;
#endif
VARY(12) flat out vec4 emissionNormal;
VARY(13) flat out vec4 metalRoughOcclusion;
#ifndef MAPPED
VARY(14) flat out vec4 mapRegion;
#endif
#endif

void main() {
    vec3 p = (model * vec4(position, 1.)).xyz;
#ifdef MAPPED
    // Flag 32: a surface shader reads the instance color as a parameter, so it does not tint.
    bool shaded = (int(pbrRegion.w) & 32) != 0;
    albedo = shaded ? color : color * tint;
    coord = vec4(uv, uv1);
    baseFactor = pbrBase;
    mapRegion = pbrRegion;
    // Carry reversed winding per instance, above the material's three flag bits.
    float orientation = determinant(mat3(model));
    if (orientation < 0.) mapRegion.w += 8.;
    // A debug capture adds its view above the six flag bits and the draw index above that.
    mapRegion.w += 64. * material.w + 1024. * material.z;
#else
    // Give leaves and meadow grasses the same moving silhouette in both passes.
    if (material.x == 1.) {
        float wave = sin(eyeTime.w * 1.85 + dot(p.xz, vec2(.83,.47)) + p.y*.61);
        p.xz += vec2(.085,.046) * wave * clamp(p.y*.18+.16, 0., 1.);
    }
#endif
#ifdef SHADOW
    gl_Position = lightViewProjection * vec4(p, 1.);
#else
    gl_Position = viewProjection * vec4(p, 1.);
#ifndef MAPPED
    if (material.x == 7.) gl_Position.z = gl_Position.w;
#endif
    vec3 n = vec3(0.,1.,0.);
#ifdef MAPPED
    // Composing nonuniform node scales with rotations can shear the basis.
    if (orientation != 0. && dot(normal, normal) > .0001)
        n = normalize(transpose(inverse(mat3(model))) * normal);
#else
    // Inverse-transpose of an orthogonal basis with independent axis scales.
    if (dot(normal,normal) > .0001) {
        mat3 m = mat3(model);
        vec3 lengths = vec3(dot(m[0],m[0]), dot(m[1],m[1]), dot(m[2],m[2]));
        n = normalize(m * (normal / max(lengths,vec3(.0000001))));
    }
#endif
    world = p;
    surfaceNormal = n;
#ifdef CUSTOM
    // Surface functions receive the instance color separately as a parameter.
    albedo = color;
    coord = uv;
#elif !defined(MAPPED)
    albedo = color * tint;
    coord = uv;
#endif
#ifdef MAPPED
    surfaceMode = vec4(material.xy, pbrTransmission.yz);
#else
    surfaceMode = material;
#endif
    camera = eyeTime;
    sun = sunExposure;
#ifdef CUSTOM
    pointSource = tint;
#elif defined(MAPPED)
    pointSource = shaded ? tint : flash;
#else
    pointSource = flash;
#endif
    fog = haze;
    // The fourth transmission component is free in every program and carries the soft distance.
    screenPosition = vec4(gl_Position.xyw, pbrTransmission.w);
#ifndef MAPPED
    baseFactor = pbrBase;
#endif
    emissionNormal = pbrEmissionNormal;
    metalRoughOcclusion = pbrFactors;
#ifdef MAPPED
    // Mapped materials have no packed region, so its flag carries the transmission fraction.
    metalRoughOcclusion.w = pbrTransmission.x;
    // Bias toward the sun on either side of a thin double-sided surface.
    if (dot(n, sunExposure.xyz) < 0.) n = -n;
#else
    mapRegion = pbrRegion;
#endif
    shadowCoord = (lightViewProjection * vec4(p + n*.022, 1.)).xyz;
    shadowCoord.xy = shadowCoord.xy * .5 + .5;
#ifndef WEB
    shadowCoord.y = 1. - shadowCoord.y;
#endif
#endif
#ifdef WEB
    gl_Position.z = 2. * gl_Position.z - gl_Position.w;
#endif
}
`;
export const litFragment = `#version 300 es
#define WEB
#ifdef WEB
precision highp float;
precision highp int;
precision highp sampler2D;
#define VARY(n)
#define SAMPLER(n)
#else
#define VARY(n) layout(location=n)
#define SAMPLER(n) layout(set=2, binding=n)
#endif

#ifdef MAPPED
SAMPLER(0) uniform sampler2D baseMap;
VARY(0) in vec4 albedo;
VARY(1) in vec4 coord;
VARY(11) flat in vec4 baseFactor;
VARY(14) flat in vec4 mapRegion;

// X selects present maps. Y selects UV1 independently for each map.
const int BASE = 1, NORMAL = 2, METAL_ROUGH = 4, OCCLUSION = 8, EMISSIVE = 16;
bool hasMap(int bit) { return (int(mapRegion.x) & bit) != 0; }
vec2 mapUV(int bit) { return (int(mapRegion.y) & bit) != 0 ? coord.zw : coord.xy; }

// Both passes use the same coverage. The shader handles winding because a
// single draw can contain instances with either sign of the model determinant.
bool backFace() { return gl_FrontFacing == ((int(mapRegion.w) & 8) != 0); }
vec4 mappedBase() {
    vec4 base = baseFactor * albedo;
    if (hasMap(BASE)) base *= texture(baseMap, mapUV(BASE));
    int flags = int(mapRegion.w), mode = flags & 3;
    if ((flags & 4) == 0 && backFace()) discard;
    if (mode == 1 && base.a < mapRegion.z) discard;
    if (mode != 2) base.a = 1.;
    return base;
}
#else
SAMPLER(0) uniform sampler2D atlas;
#endif

#ifdef SHADOW
void main() { mappedBase(); }
#else
SAMPLER(1) uniform sampler2D shadowMap;
SAMPLER(2) uniform sampler2D localShadowMap;
SAMPLER(3) uniform sampler2D environmentMap;
// RGBA32F light records, cluster ranges and light indices. See LocalLightBuffer.
SAMPLER(4) uniform sampler2D localLightData;
#ifdef MAPPED
SAMPLER(5) uniform sampler2D normalMap;
SAMPLER(6) uniform sampler2D metalRoughMap;
SAMPLER(7) uniform sampler2D occlusionMap;
SAMPLER(8) uniform sampler2D emissiveMap;
// Camera depth of shadow casters for contact shadows. Follows the material maps.
SAMPLER(9) uniform sampler2D sceneDepth;
// Resolved copy of the opaque world for transmissive materials. A stand-in when absent.
SAMPLER(10) uniform sampler2D refractionColor;
// Blurred ambient occlusion, then the previous frame's world color and camera depth for
// screen-space reflections. Stand-ins when absent. ReflectionBuffer flags say what to read.
SAMPLER(11) uniform sampler2D ambientOcclusion;
SAMPLER(12) uniform sampler2D reflectionHistory;
SAMPLER(13) uniform sampler2D previousDepth;
#else
SAMPLER(5) uniform sampler2D sceneDepth;
SAMPLER(6) uniform sampler2D ambientOcclusion;
SAMPLER(7) uniform sampler2D reflectionHistory;
SAMPLER(8) uniform sampler2D previousDepth;
#endif
// [0] light count and environment, [1] cluster grid and range start, [2] slice scale and index start.
#ifdef WEB
uniform vec4 localLights[3];
uniform mat4 localMatrices[24];
uniform mat4 cascadeMatrices[4];
uniform mat4 cameraInverse;
uniform mat4 cameraViewProjection;
uniform vec4 cascadeSplits;
uniform vec4 cascadeTexels;
uniform vec4 cascadeDepths;
uniform vec4 cascadeView;
uniform vec4 cascadeSettings;
uniform vec4 cloudLayer;
uniform vec4 cloudMotion;
uniform vec4 weatherData[20];
uniform mat4 reflectionMatrices[4];
uniform vec4 reflectionData[12];
#else
// Matches LocalLightBuffer, CascadeBuffer, the clouds of AtmosphereBuffer and WeatherBuffer. Cascade
// fields are zero without SunShadows, cloud fields without Atmosphere.Clouds and weather without Weather.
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
    vec4 cloudMotion;
    vec4 weatherData[20];
    // Matches ReflectionBuffer: this frame's camera and inverse, the previous frame's camera and
    // inverse, then reflection settings, history, probe header, pass flags and two vectors per probe.
    mat4 reflectionMatrices[4];
    vec4 reflectionData[12];
};
#endif
#ifndef MAPPED
VARY(0) in vec4 albedo;
VARY(1) in vec2 coord;
#endif
VARY(2) in vec3 world;
VARY(3) in vec3 surfaceNormal;
VARY(4) in vec3 shadowCoord;
VARY(5) flat in vec4 camera;
VARY(6) flat in vec4 sun;
VARY(7) flat in vec4 pointSource;
VARY(8) flat in vec4 fog;
// Selector and linear output flag, then the index of refraction and thickness for mapped programs,
// or the draw index and debug view of a debug capture for others.
VARY(9) flat in vec4 surfaceMode;
// Clip x, y and w, then the soft distance of a transparent draw.
VARY(10) in vec4 screenPosition;
#ifndef MAPPED
VARY(11) flat in vec4 baseFactor;
#endif
VARY(12) flat in vec4 emissionNormal;
VARY(13) flat in vec4 metalRoughOcclusion;
#ifndef MAPPED
VARY(14) flat in vec4 mapRegion;
#endif
layout(location=0) out vec4 pixel;

#ifdef CUSTOM
// A prepared surface function follows this template. Parameters come from the
// material instance. The flash varying carries the raw instance color instead.
#ifdef WEB
uniform vec4 surfaceParameters[4];
#else
layout(set=3, binding=1, std140) uniform SurfaceParameters { vec4 surfaceParameters[4]; };
#endif
struct SurfaceInput {
    vec3 position;
    vec3 normal;
    vec3 view;
    vec2 uv;
    vec2 uv1;
    vec4 color;
    vec4 instance;
    float time;
};
struct Surface {
    vec3 baseColor;
    float alpha;
    vec3 normal;
    float metallic;
    float roughness;
    float occlusion;
    vec3 emissive;
};
void surface(inout Surface s, SurfaceInput i);
#endif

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

float visibility(vec3 p) {
    vec2 edge = min(p.xy, 1.-p.xy);
    float fade = smoothstep(.0,.065,min(edge.x,edge.y));
    if (fade == 0. || p.z < 0. || p.z > 1.) return 1.;
    vec2 d = .78 / vec2(textureSize(shadowMap,0));
    // Four rotated depth tests and a central tap. The vertex offset follows the normal.
    float z = p.z - .00024;
    float v = step(z, texture(shadowMap,p.xy).r);
    vec2 a = d*vec2(.53,1.23), b = d*vec2(1.23,-.53);
    v += step(z,texture(shadowMap,p.xy+a).r) + step(z,texture(shadowMap,p.xy-a).r);
    v += step(z,texture(shadowMap,p.xy+b).r) + step(z,texture(shadowMap,p.xy-b).r);
    return mix(1.,v*.2,fade);
}

// Cascaded sun shadows. The atlas holds one square tile per cascade from left to right.
// Twelve fixed Poisson taps keep the pattern locked to shadow texels, so a texel-snapped
// map produces the same penumbra while the camera moves.
const vec2 poisson[12] = vec2[12](
    vec2(-.326,-.406), vec2(-.840,-.074), vec2(-.696,.457), vec2(-.203,.621),
    vec2(.962,-.195), vec2(.473,-.480), vec2(.519,.767), vec2(.185,-.893),
    vec2(.507,.064), vec2(.896,.412), vec2(-.322,-.933), vec2(-.792,-.598));

// The receiver's world-space screen derivatives give its depth slope in each map. Each tap
// compares against the receiver plane at its own offset, so wide filters on tilted or grazing
// surfaces do not self-shadow, and no large bias detaches shadows from thin casters.
float cascadeVisibility(int i, vec3 p, vec3 n, vec3 dpdx, vec3 dpdy) {
    float texel = cascadeTexels[i];
    float count = cascadeView.w;
    float size = float(textureSize(shadowMap, 0).y);
    float radius = max(cascadeSettings.y / (texel * size), 1.5 / size);
    mat4 m = cascadeMatrices[i];
    vec4 c = m * vec4(p + n * (1.4 * texel), 1.);
    vec3 ex = (m * vec4(dpdx, 0.)).xyz, ey = (m * vec4(dpdy, 0.)).xyz;
    vec2 ux = .5 * ex.xy, uy = .5 * ey.xy;
    vec2 uv = c.xy * .5 + .5;
#ifndef WEB
    uv.y = 1. - uv.y;
    ux.y = -ux.y;
    uy.y = -uy.y;
#endif
    float det = ux.x * uy.y - ux.y * uy.x;
    vec2 slope = abs(det) > 1e-14 ? vec2(ex.z * uy.y - ey.z * ux.y, ey.z * ux.x - ex.z * uy.x) / det : vec2(0.);
    // Limit the plane to four filter radii of depth in world units at grazing angles.
    float limit = 4. * radius * texel * size / cascadeDepths[i];
    float z = c.z - .6 * texel / cascadeDepths[i] - min(length(slope) / size, limit);
    vec2 lo = vec2(.5 / size), hi = vec2(1.) - lo;
    float v = 0.;
    for (int k = 0; k < 12; k++) {
        vec2 offset = poisson[k] * radius;
        vec2 q = clamp(uv + offset, lo, hi);
        float plane = z + clamp(dot(slope, offset), -limit, limit);
        v += step(plane, textureLod(shadowMap, vec2((float(i) + q.x) / count, q.y), 0.).r);
    }
    return v / 12.;
}

float cascadedVisibility(vec3 p, vec3 n, vec3 dpdx, vec3 dpdy) {
    float depth = dot(p - camera.xyz, cascadeView.xyz);
    int count = int(cascadeView.w);
    float previous = cascadeSettings.w;
    for (int i = 0; i < 4; i++) {
        if (i >= count) break;
        float split = cascadeSplits[i];
        if (depth <= split) {
            float v = cascadeVisibility(i, p, n, dpdx, dpdy);
            float band = (split - previous) * cascadeSettings.x;
            float f = band > 0. ? smoothstep(split - band, split, depth) : 0.;
            if (f > 0.) v = mix(v, i + 1 < count ? cascadeVisibility(i + 1, p, n, dpdx, dpdy) : 1., f);
            return v;
        }
        previous = split;
    }
    return 1.;
}

// March toward the sun through the camera depth of shadow casters. This restores the
// occlusion that depth and normal biases remove where objects touch other surfaces.
float contactShadow(vec3 p, vec3 n, vec3 l) {
    float reach = cascadeSettings.z;
    if (reach <= 0. || dot(n, l) <= 0.) return 1.;
    vec3 start = p + n * (.02 * reach);
    for (int k = 1; k <= 8; k++) {
        vec3 q = start + l * (reach * float(k) / 8.);
        vec4 clip = cameraViewProjection * vec4(q, 1.);
        if (clip.w <= 0.) break;
        vec3 ndc = clip.xyz / clip.w;
        if (any(greaterThan(abs(ndc.xy), vec2(1.))) || ndc.z < 0. || ndc.z > 1.) break;
        vec2 uv = ndc.xy * .5 + .5;
#ifndef WEB
        uv.y = 1. - uv.y;
#endif
        float d = textureLod(sceneDepth, uv, 0.).r;
        if (d >= ndc.z) continue;
        vec4 hit = cameraInverse * vec4(ndc.xy, d, 1.);
        hit.xyz /= hit.w;
        // Accept occluders in front of the ray by less than the ray's length.
        float gap = distance(camera.xyz, q) - distance(camera.xyz, hit.xyz);
        if (gap > .01 * reach && gap < reach) return float(k - 1) / 8.;
    }
    return 1.;
}

// Fade a soft transparent draw where it approaches the opaque surface behind it. The camera depth
// prepass holds every opaque surface while any batch sets a soft distance.
float softEdge() {
    float reach = screenPosition.w;
    if (reach <= 0.) return 1.;
    vec2 ndc = screenPosition.xy / screenPosition.z;
    vec2 uv = ndc * .5 + .5;
#ifndef WEB
    uv.y = 1. - uv.y;
#endif
    float d = textureLod(sceneDepth, uv, 0.).r;
    if (d >= 1.) return 1.;
    vec4 hit = cameraInverse * vec4(ndc, d, 1.);
    hit.xyz /= hit.w;
    // Both points lie on this pixel's view ray, perspective or orthographic.
    vec3 behind = hit.xyz - world;
    float gap = dot(behind, world - camera.xyz) > 0. ? length(behind) : 0.;
    return smoothstep(0., reach, gap);
}

// Shared with fog.frag: cloud cover over the ground plane and the sun's transmittance through it.
float cloudCover(vec2 xz, float time, vec4 layer, vec4 motion) {
    vec2 p = (xz - motion.xy * time) / motion.z;
    float n = .5 * noise2(p) + .3 * noise2(p * 2.03 + 7.1) + .2 * noise2(p * 4.11 + 2.3);
    return smoothstep(1. - layer.z - .12, 1. - layer.z + .12, n);
}
float cloudShadow(vec3 p, vec3 l, float time, vec4 layer, vec4 motion) {
    if (layer.y <= 0. || motion.w <= 0. || l.y <= .01) return 1.;
    float t = (layer.x + .5 * layer.y - p.y) / l.y;
    if (t <= 0.) return 1.;
    float depth = cloudCover(p.xz + l.xz * t, time, layer, motion) * layer.w * layer.y * .6 / l.y;
    return mix(1., exp(-depth), motion.w);
}

// Take the derivatives before any alpha test discards a pixel of the quad.
float sunVisibility(vec3 n, vec3 dpdx, vec3 dpdy) {
    float clouds = cloudShadow(world, normalize(sun.xyz), camera.w, cloudLayer, cloudMotion);
    if (cascadeView.w < .5) return visibility(shadowCoord) * clouds;
    vec3 l = normalize(sun.xyz);
    // Bias toward the sun on either side of a thin double-sided surface.
    vec3 b = dot(n, l) < 0. ? -n : n;
    return cascadedVisibility(world, b, dpdx, dpdy) * contactShadow(world, b, l) * clouds;
}

// Weather, shared with fog.frag: open wetness, puddles, open snow and rain; sheltered wetness,
// sheltered snow, lightning and shelter count; wind, falling snow and puddle size; flash color and
// fall speed; then the corners of each shelter box.
#define WEATHER_OPEN weatherData[0]
#define WEATHER_COVER weatherData[1]
#define WEATHER_WIND weatherData[2]
#define WEATHER_FLASH weatherData[3]

// From 0 in open air to 1 below a shelter. Follow the slanted path of a drop up to each box.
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

// Expanding rings from raindrops on standing water: one drop per cell per second, at a seeded
// place and time. Returns the horizontal slope of the water surface.
vec2 ripples(vec2 xz, float time) {
    vec2 slope = vec2(0.);
    for (int layer = 0; layer < 2; layer++) {
        vec2 p = xz * 3.1 + vec2(float(layer) * 17.3, float(layer) * 7.9);
        vec2 cell = floor(p);
        float seed = hash21(cell + float(layer) * 31.);
        vec2 center = cell + .25 + .5 * vec2(seed, hash21(cell + 5.7));
        float age = fract(time * 1.1 + seed * 7.3);
        vec2 d = p - center;
        float r = length(d);
        float ring = r - age * .45;
        float wave = sin(ring * 42.) * exp(-ring * ring * 160.) * (1. - age);
        slope += r > 1e-4 ? d / r * wave : vec2(0.);
    }
    return slope * .5;
}

// Wet surfaces darken porous bases, gain gloss and pool into puddles on flat ground. Snow
// settles on upward faces. Lightning arrives as a flash of light from the sky.
void applyWeather(inout vec3 base, inout float metallic, inout float roughness, inout float ao, inout vec3 n,
                  vec3 geometric) {
    float cover = shelterCover(world);
    float wet = mix(WEATHER_OPEN.x, WEATHER_COVER.x, cover);
    float snow = mix(WEATHER_OPEN.z, WEATHER_COVER.y, cover);
    float puddles = WEATHER_OPEN.y * (1. - cover);
    float rain = WEATHER_OPEN.w * (1. - cover);
    float up = clamp(geometric.y, 0., 1.);
    vec2 xz = world.xz / max(WEATHER_WIND.w, .001);
    float pattern = .62 * noise2(xz) + .26 * noise2(xz * 2.7 + 3.1) + .12 * noise2(xz * 7.3 + 1.7);
    if (wet > 0.) {
        // Walls collect less water than the ground. Porous dielectrics darken, all surfaces gloss.
        float w = wet * (.45 + .55 * up) * (.85 + .3 * pattern);
        w = clamp(w, 0., 1.);
        base *= 1. - .5 * w * (1. - metallic);
        roughness = mix(roughness, min(roughness, .12), w);
    }
    if (puddles > 0. && up > .9) {
        // Fill the lowest parts of the noise first. The edge stays soft so puddles grow smoothly.
        float water = smoothstep(1. - puddles - .04, 1. - puddles + .04, 1. - pattern) * smoothstep(.9, .97, up);
        base *= 1. - .35 * water * (1. - metallic);
        metallic = mix(metallic, 0., water);
        roughness = mix(roughness, .02, water);
        ao = mix(ao, 1., water);
        vec2 slope = rain > 0. ? rain * ripples(world.xz, camera.w) : vec2(0.);
        n = normalize(mix(n, normalize(vec3(-slope.x, 1., -slope.y)), water));
    }
    if (snow > 0.) {
        float lying = smoothstep(.35, .8, up) * smoothstep(1. - snow - .1, 1. - snow + .1, 1. - .5 * pattern
            - .5 * noise2(world.xz * 9.1));
        base = mix(base, vec3(.88, .9, .93), lying);
        metallic = mix(metallic, 0., lying);
        roughness = mix(roughness, .7, lying);
        ao = mix(ao, 1., lying);
        n = normalize(mix(n, geometric, lying));
    }
}

// Lightning lights everything from the sky, more on upward faces. Shelters block most of it.
vec3 lightningLight(vec3 base, float metallic, float ao, vec3 n) {
    float flash = WEATHER_COVER.z;
    if (flash <= 0.) return vec3(0.);
    float open = 1. - .75 * shelterCover(world);
    return flash * open * WEATHER_FLASH.rgb * base * (1. - metallic) * ao * (.35 + .65 * max(n.y, 0.));
}

const vec3 gold = vec3(1.,.725,.386);
vec3 sky(vec3 dir, float light) {
    float up = max(dir.y,0.);
    vec3 c = mix(fog.rgb, vec3(.23,.53,.74),smoothstep(0.,.54,up));
    c = mix(c,vec3(.105,.275,.52),smoothstep(.46,1.,up));
    float halo = pow(light,9.);
    c += vec3(.39,.205,.035)*halo;
    // A slowly moving cloud sheet with warm edges and cooler undersides.
    vec2 st = dir.xz * (1.65/(up+.085)) + vec2(camera.w*.009,0.);
    float cloud = .55*noise2(st) + .29*noise2(st*2.15) + .16*noise2(st*5.2);
    float cover = smoothstep(.48,.72,cloud)*smoothstep(.015,.19,up);
    vec3 cloudTint = mix(vec3(1.,.904,.766), vec3(.606,.655,.733), smoothstep(.54,.75,cloud));
    c = mix(c, cloudTint+halo*vec3(.28,.152,.025),cover*.85);
    c += gold*(pow(light,74.)*.55 + .62*pow(light,580.));
    return c + vec3(2.) * smoothstep(.99965,.99978,light);
}

// Shoulder rolloff in display space. Keep chroma in the highlights.
vec3 grade(vec3 c, vec2 ndc) {
    c *= sun.w;
    vec3 toe = max(vec3(0.), c-.68);
    c = min(c,vec3(.68)) + .34*toe/(toe+.34);
    c = (c - .43) * 1.105 + .43;
    c = mix(vec3(dot(c,vec3(.24,.67,.09))), c, 1.11);
    c += vec3(.012,.021,.046)*(1.-smoothstep(.0,.52,c.b));
    return c*(1.-.105*dot(ndc,ndc));
}

vec3 srgbToLinear(vec3 c) {
    return mix(pow((c + .055) / 1.055, vec3(2.4)), c / 12.92, lessThanEqual(c, vec3(.04045)));
}

vec3 linearToSrgb(vec3 c) {
    c = clamp(c, 0., 1.);
    return mix(1.055 * pow(c, vec3(1. / 2.4)) - .055, 12.92 * c, lessThanEqual(c, vec3(.0031308)));
}

vec3 unitOr(vec3 v, vec3 fallback) {
    float length2 = dot(v, v);
    return length2 > 1e-20 ? v * inversesqrt(length2) : fallback;
}

// Each shadow slot owns one atlas row. Point lights use +X, -X, +Y, -Y, +Z, -Z.
int pointFace(vec3 ray) {
    vec3 a = abs(ray);
    if (a.x >= a.y && a.x >= a.z) return ray.x >= 0. ? 0 : 1;
    if (a.y >= a.z) return ray.y >= 0. ? 2 : 3;
    return ray.z >= 0. ? 4 : 5;
}

vec4 lightTexel(int index) {
    return texelFetch(localLightData, ivec2(index & 255, index >> 8), 0);
}

float localVisibility(int slot, bool spot, vec3 position, vec3 l, float distanceToLight, float outerCos) {
    vec2 size = vec2(textureSize(localShadowMap, 0));
    vec2 tile = size / vec2(6., 4.);
    // Bias in world units proportional to a projected texel. A constant depth
    // offset can detach shadows far from the light under perspective projection.
    float footprint = 2. * distanceToLight / tile.x;
    if (spot) footprint *= min(1., sqrt(max(0., 1. - outerCos * outerCos)) / max(.001, outerCos));
    vec3 normal = unitOr(surfaceNormal, vec3(0., 1., 0.));
    float nl = dot(normal, l);
    if (nl < 0.) normal = -normal;
    vec3 receiver = world + footprint * (normal * sqrt(max(0., 1. - nl * nl)) + .125 * l);
    int face = spot ? 0 : pointFace(receiver - position);
    vec4 clip = localMatrices[6 * slot + face] * vec4(receiver, 1.);
    if (clip.w <= 0.) return 1.;
    vec3 p = clip.xyz / clip.w;
    if (p.z < 0. || p.z > 1. || any(greaterThan(abs(p.xy), vec2(1.00001)))) return 1.;
    vec2 uv = .5 * p.xy + .5;
#ifndef WEB
    uv.y = 1. - uv.y;
#endif
    // Bilinear PCF on four nearest depth taps. Clamp each tap to this face
    // before adding the tile origin so adjacent lights cannot leak across edges.
    vec2 texel = uv * tile - .5;
    vec2 first = floor(texel) + .5;
    vec2 origin = tile * vec2(float(face), float(slot));
    vec2 lo = (origin + clamp(first, vec2(.5), tile - .5)) / size;
    vec2 hi = (origin + clamp(first + 1., vec2(.5), tile - .5)) / size;
    vec2 f = fract(texel);
    float z = p.z - .0000005;
    float a = step(z, textureLod(localShadowMap, lo, 0.).r);
    float b = step(z, textureLod(localShadowMap, vec2(hi.x, lo.y), 0.).r);
    float c = step(z, textureLod(localShadowMap, vec2(lo.x, hi.y), 0.).r);
    float d = step(z, textureLod(localShadowMap, hi, 0.).r);
    return mix(mix(a, b, f.x), mix(c, d, f.x), f.y);
}

// Debug captures replace the shaded color with one channel. Values match Mantis.Rendering.DebugView.
// Mapped programs carry the view and draw index above the material flags. See docs/render-debug.md.
const int DEBUG_ALBEDO = 1, DEBUG_NORMALS = 2, DEBUG_ROUGHNESS = 3, DEBUG_DEPTH = 4, DEBUG_IDS = 5,
    DEBUG_DIRECT = 6, DEBUG_INDIRECT = 7, DEBUG_REFLECTIONS = 8, DEBUG_SHADOWS = 9;
int debugView() {
#ifdef MAPPED
    return (int(mapRegion.w) >> 6) & 15;
#else
    return int(surfaceMode.w);
#endif
}

int debugDraw() {
#ifdef MAPPED
    return int(mapRegion.w) >> 10;
#else
    return int(surfaceMode.z);
#endif
}

// Each channel is written to an RGBA8 target, so the stored bytes are exact. Lighting terms are
// linear and leave in sRGB. Overdraw adds four steps per fragment through additive blending.
vec4 debugPixel(int view, vec3 base, vec3 n, float roughness, vec3 direct, vec3 indirect, vec3 reflection,
    float shadow) {
    vec3 c = vec3(0.);
    if (view == DEBUG_ALBEDO) c = linearToSrgb(base);
    else if (view == DEBUG_NORMALS) c = clamp(.5 * n + .5, 0., 1.);
    else if (view == DEBUG_ROUGHNESS) c = vec3(roughness);
    else if (view == DEBUG_DEPTH) c = vec3(clamp(1. - log2(1. + distance(world, camera.xyz)) / log2(1025.), 0., 1.));
    else if (view == DEBUG_IDS) {
        uint id = uint(debugDraw() + 1) * 0x9E3779u & 0xFFFFFFu;
        c = vec3(float(id >> 16), float((id >> 8) & 255u), float(id & 255u)) / 255.;
    }
    else if (view == DEBUG_DIRECT) c = linearToSrgb(direct);
    else if (view == DEBUG_INDIRECT) c = linearToSrgb(indirect);
    else if (view == DEBUG_REFLECTIONS) c = linearToSrgb(reflection);
    else if (view == DEBUG_SHADOWS) c = vec3(shadow);
    else return vec4(vec3(4. / 255.), 0.);
    return vec4(c, 1.);
}

vec3 mappedNormal(vec3 n, vec3 sampleRGB) {
    vec3 dx = dFdx(world), dy = dFdy(world);
#ifdef MAPPED
    vec2 normalUV = mapUV(NORMAL);
    vec2 uvX = dFdx(normalUV), uvY = dFdy(normalUV);
#else
    vec2 uvX = dFdx(coord), uvY = dFdy(coord);
#endif
    float det = uvX.x * uvY.y - uvX.y * uvY.x;
    if (det * det <= 1e-10 * dot(uvX, uvX) * dot(uvY, uvY)) return n;

    // Positive U and positive V in world space. Only the sign of the reciprocal
    // determinant matters after normalization. Preserve handedness at mirrored UVs.
    vec3 du = (dx * uvY.y - dy * uvX.y) * sign(det);
    vec3 dv = (dy * uvX.x - dx * uvY.x) * sign(det);
    vec3 tangent = du - n * dot(n, du);
    if (dot(tangent, tangent) <= 1e-10 * dot(du, du)) return n;
    tangent = normalize(tangent);
    vec3 bitangent = cross(n, tangent);
    float handedness = dot(bitangent, dv);
    if (handedness * handedness <= 1e-10 * dot(dv, dv)) return n;
    vec3 local = 2. * sampleRGB - 1.;
    local.xy *= emissionNormal.w;
    return unitOr(tangent * local.x + bitangent * sign(handedness) * local.y + n * local.z, n);
}

// Metallic-roughness BRDF from the glTF Sample Viewer model. Perceptual roughness
// maps to GGX alpha. The height-correlated Smith term already includes 1/(4 NoL NoV).
vec3 directBrdf(vec3 base, float metallic, float roughness, vec3 n, vec3 v, vec3 l) {
    const float pi = 3.141592653589793;
    vec3 h = unitOr(v + l, n);
    float nl = clamp(dot(n, l), 0., 1.);
    float nv = clamp(dot(n, v), 0., 1.);
    float nh = clamp(dot(n, h), 0., 1.);
    float vh = clamp(dot(v, h), 0., 1.);
    float alpha = roughness * roughness;
    float a2 = alpha * alpha;
    float f = (1. - nh * nh) + a2 * nh * nh;
    float distribution = a2 / (pi * f * f);
    float smith = nl * sqrt(nv * nv * (1. - a2) + a2) + nv * sqrt(nl * nl * (1. - a2) + a2);
    float specular = smith > 0. ? distribution * (.5 / smith) : 0.;
    float schlick = pow(1. - vh, 5.);
    vec3 dielectric = mix(base / pi, vec3(specular), .04 + .96 * schlick);
    vec3 metal = mix(base, vec3(1.), schlick) * specular;
    return pi * nl * mix(dielectric, metal, metallic);
}

// The HDR atlas has six face columns and eight rows. In tile units, [0,1]
// spans the inner image edges. Bilinear taps at those edges blend with the
// one-pixel gutter baked from the neighboring face (clamped for the BRDF LUT).
vec2 innerTile(vec2 uv, float pitch) {
    return (1. + uv * (pitch - 2.)) / pitch;
}

// Face and position of a direction in one tile of the environment atlas, in tile units.
vec2 cubeFace(vec3 d, float pitch) {
    int face = pointFace(d);
    vec2 st;
    if (face < 2) st = vec2(face == 0 ? -d.z : d.z, -d.y) / abs(d.x);
    else if (face < 4) st = vec2(d.x, face == 2 ? d.z : -d.z) / abs(d.y);
    else st = vec2(face == 4 ? d.x : -d.x, -d.y) / abs(d.z);
    return vec2(float(face), 0.) + innerTile(.5 * st + .5, pitch);
}

vec2 environmentFace(vec3 direction, float pitch) {
    // Inverse Y rotation takes a world direction into the environment frame.
    float c = localLights[0].z, s = localLights[0].w;
    return cubeFace(vec3(c * direction.x - s * direction.z, direction.y,
                         s * direction.x + c * direction.z), pitch);
}

// Reflection probes follow the scene environment in the atlas, eight rows each. Their maps are
// not rotated. See ReflectionProbe.Weight and ReflectionProbe.Project.
#define PROBE_COUNT int(reflectionData[2].x)
#define ATLAS_LAYERS max(reflectionData[2].y, 1.)
float probeWeight(int i, vec3 p) {
    vec4 shape = reflectionData[4 + 2 * i], size = reflectionData[5 + 2 * i];
    vec3 inside = size.xyz - abs(p - shape.xyz);
    float margin = min(inside.x, min(inside.y, inside.z));
    if (margin <= 0.) return 0.;
    return shape.w > 0. ? min(margin / shape.w, 1.) : 1.;
}
vec3 probeDirection(int i, vec3 p, vec3 r) {
    vec3 center = reflectionData[4 + 2 * i].xyz, extents = reflectionData[5 + 2 * i].xyz;
    vec3 low = center - extents - p, high = center + extents - p;
    float t = 1e30;
    for (int axis = 0; axis < 3; axis++)
        if (abs(r[axis]) >= 1e-6) t = min(t, max(low[axis] / r[axis], high[axis] / r[axis]));
    return t < 1e29 ? p + r * max(t, 0.) - center : r;
}

// Prefiltered radiance of one atlas layer at a roughness, and its irradiance / pi.
vec3 layerSpecular(vec2 face, float layer, float roughness, vec2 grid) {
    float row = roughness * 5.;
    vec2 lo = face + vec2(0., floor(row) + 8. * layer);
    vec2 hi = face + vec2(0., ceil(row) + 8. * layer);
    return mix(textureLod(environmentMap, lo / grid, 0.).rgb, textureLod(environmentMap, hi / grid, 0.).rgb, fract(row));
}
vec3 layerDiffuse(vec2 face, float layer, vec2 grid) {
    return textureLod(environmentMap, (face + vec2(0., 6. + 8. * layer)) / grid, 0.).rgb;
}

vec2 historyUV(vec3 ndc) {
    vec2 uv = ndc.xy * .5 + .5;
#ifndef WEB
    uv.y = 1. - uv.y;
#endif
    return uv;
}

// Screen-space reflection: march the mirror ray through this frame's camera depth, refine the
// crossing, then read the previous frame's world where the hit was. Returns linear radiance
// before exposure and a confidence. Zero confidence means the probes and environment decide:
// the ray left the screen, found nothing or hit a surface that was hidden in the previous frame.
vec4 screenReflection(vec3 n, vec3 v, float roughness) {
    vec4 settings = reflectionData[0], history = reflectionData[1];
    if (reflectionData[3].y < .5 || history.z < .5 || roughness >= history.x || settings.x <= 0.) return vec4(0.);
    vec3 r = reflect(-v, n);
    float reach = settings.y, thickness = settings.w;
    int steps = int(settings.z);
    float eyeDistance = distance(camera.xyz, world);
    vec3 start = world + n * max(.01, .002 * eyeDistance);
    float last = 0., found = -1.;
    for (int k = 1; k <= 64; k++) {
        if (k > steps) break;
        // Quadratic spacing keeps short contacts precise and still reaches far.
        float f = float(k) / float(steps), t = reach * f * f;
        vec3 q = start + r * t;
        vec4 clip = reflectionMatrices[0] * vec4(q, 1.);
        if (clip.w <= 0.) break;
        vec3 ndc = clip.xyz / clip.w;
        if (any(greaterThan(abs(ndc.xy), vec2(1.))) || ndc.z > 1.) break;
        float d = textureLod(sceneDepth, historyUV(ndc), 0.).r;
        if (d < 1. && d < ndc.z) {
            vec4 h = reflectionMatrices[1] * vec4(ndc.xy, d, 1.);
            float gap = distance(camera.xyz, q) - distance(camera.xyz, h.xyz / h.w);
            if (gap < thickness + (t - last)) {
                found = t;
                break;
            }
        }
        last = t;
    }
    if (found < 0.) return vec4(0.);
    // Bisect between the last point in front of the surface and the first behind it.
    float lo = last, hi = found;
    for (int k = 0; k < 6; k++) {
        float mid = .5 * (lo + hi);
        vec4 clip = reflectionMatrices[0] * vec4(start + r * mid, 1.);
        vec3 ndc = clip.xyz / clip.w;
        float d = textureLod(sceneDepth, historyUV(ndc), 0.).r;
        if (d < ndc.z) hi = mid; else lo = mid;
    }
    vec4 clip = reflectionMatrices[0] * vec4(start + r * hi, 1.);
    vec3 ndc = clip.xyz / clip.w;
    vec2 uv = historyUV(ndc);
    float d = textureLod(sceneDepth, uv, 0.).r;
    if (d >= 1.) return vec4(0.);
    vec4 h = reflectionMatrices[1] * vec4(ndc.xy, d, 1.);
    vec3 hit = h.xyz / h.w;

    // Reproject the hit. The previous frame's depth there must be the same surface, or the hit
    // was hidden then (disocclusion) and its color in the history belongs to something else.
    vec4 before = reflectionMatrices[2] * vec4(hit, 1.);
    if (before.w <= 0.) return vec4(0.);
    vec3 previous = before.xyz / before.w;
    if (any(greaterThan(abs(previous.xy), vec2(1.)))) return vec4(0.);
    vec2 back = historyUV(previous);
    float pd = textureLod(previousDepth, back, 0.).r;
    if (pd >= 1.) return vec4(0.);
    vec4 ph = reflectionMatrices[3] * vec4(previous.xy, pd, 1.);
    float tolerance = max(.5 * thickness, .02 * distance(camera.xyz, hit));
    if (distance(ph.xyz / ph.w, hit) > tolerance) return vec4(0.);

    // Glossy surfaces average a footprint that grows with roughness and ray length.
    vec2 size = vec2(textureSize(reflectionHistory, 0));
    vec2 limit = 1. - .5 / size;
    vec3 c = textureLod(reflectionHistory, clamp(back, .5 / size, limit), 0.).rgb;
    float spread = min(roughness * roughness * hi / max(distance(camera.xyz, hit), .1), .05);
    if (spread * size.y >= 1.) {
        vec2 o = vec2(spread * size.y / size.x, spread);
        c += textureLod(reflectionHistory, clamp(back + o, .5 / size, limit), 0.).rgb;
        c += textureLod(reflectionHistory, clamp(back - o, .5 / size, limit), 0.).rgb;
        c += textureLod(reflectionHistory, clamp(back + vec2(o.x, -o.y), .5 / size, limit), 0.).rgb;
        c += textureLod(reflectionHistory, clamp(back + vec2(-o.x, o.y), .5 / size, limit), 0.).rgb;
        c *= .2;
    }
    if (surfaceMode.y < .5) c = srgbToLinear(c);
    // The history holds exposed light. Undo the exposure so the BRDF can weight it like probes.
    c /= max(sun.w, 1e-6);

    // Fade toward the screen edges, the end of the ray, the roughness limit and rays toward the eye.
    vec2 edge = min(min(uv, 1. - uv), min(back, 1. - back));
    float confidence = smoothstep(0., .06, min(edge.x, edge.y));
    confidence *= 1. - smoothstep(.75, 1., hi / reach);
    confidence *= 1. - smoothstep(.7 * history.x, history.x, roughness);
    confidence *= 1. - smoothstep(.55, .9, dot(r, v));
    return vec4(max(c, vec3(0.)), confidence * settings.x);
}

// Blurred occlusion of the opaque pass at this pixel, or one when the pass does not read it.
float screenOcclusion() {
    if (reflectionData[3].x < .5) return 1.;
    return texelFetch(ambientOcclusion, ivec2(gl_FragCoord.xy), 0).r;
}

vec3 indirectLight(vec3 base, float metallic, float roughness, float ao, vec3 n, vec3 v, out vec3 reflection) {
    float intensity = localLights[0].y;
    reflection = vec3(0.);
    vec4 traced = screenReflection(n, v, roughness);
    ao *= screenOcclusion();
    if (intensity < 0.) {
        vec3 ambient = .12 * base * (1. - metallic);
        if (traced.a > 0.) {
            // Without an environment LUT, use an analytic fit of the split-sum terms.
            float nv = clamp(dot(n, v), 0., 1.);
            vec4 c0 = vec4(-1., -.0275, -.572, .022), c1 = vec4(1., .0425, 1.04, -.04);
            vec4 q = roughness * c0 + c1;
            float a004 = min(q.x * q.x, exp2(-9.28 * nv)) * q.x + q.y;
            vec2 ab = vec2(-1.04, 1.04) * a004 + q.zw;
            reflection = traced.rgb * traced.a * (mix(vec3(.04), base, metallic) * ab.x + ab.y) * ao;
        }
        return ambient * ao + reflection;
    }

    const float faces = 6.;
    float layers = ATLAS_LAYERS;
    vec2 grid = vec2(faces, 8. * layers);
    float pitch = float(textureSize(environmentMap, 0).x) / faces;
    vec3 r = reflect(-v, n);
    // Probes take their weight from what earlier probes left. The scene environment fills the rest.
    vec3 prefiltered = vec3(0.), irradianceOverPi = vec3(0.);
    float rest = 1.;
    int probes = PROBE_COUNT;
    for (int i = 0; i < 4; i++) {
        if (i >= probes || rest <= 0.) break;
        float w = min(probeWeight(i, world), rest);
        if (w <= 0.) continue;
        float scale = w * reflectionData[5 + 2 * i].w;
        prefiltered += scale * layerSpecular(cubeFace(probeDirection(i, world, r), pitch), float(i + 1), roughness, grid);
        irradianceOverPi += scale * layerDiffuse(cubeFace(n, pitch), float(i + 1), grid);
        rest -= w;
    }
    if (rest > 0.) {
        prefiltered += rest * intensity * layerSpecular(environmentFace(r, pitch), 0., roughness, grid);
        irradianceOverPi += rest * intensity * layerDiffuse(environmentFace(n, pitch), 0., grid);
    }
    prefiltered = mix(prefiltered, traced.rgb, traced.a);

    // Split sum: F = F0 * A + B from the (NdotV, roughness) LUT.
    // F weights the reflection, leaving (1 - F) for dielectric diffuse.
    vec2 lut = innerTile(vec2(clamp(dot(n, v), 0., 1.), roughness), pitch);
    vec2 ab = textureLod(environmentMap, (lut + vec2(0., 7.)) / grid, 0.).rg;
    vec3 f0 = mix(vec3(.04), base, metallic);
    vec3 f = f0 * ab.x + ab.y;
    reflection = ao * prefiltered * f;
    return reflection + ao * irradianceOverPi * base * (1. - metallic) * (1. - f);
}

// Haze color along a view ray. With a sun, it shades from a sky blue away from
// the sun to the haze color toward it. A zero sun direction means no sun, so the
// haze keeps its own color, such as a dark indoor or night fog.
vec3 hazeColor(float light) {
    float away = dot(sun.xyz, sun.xyz) > 1e-20 ? .74 * (1. - pow(light, 4.)) : 0.;
    return mix(fog.rgb, vec3(.53,.645,.728), away);
}

// Legacy extinction and in-scattering, so physical and legacy surfaces fade
// together. Haze stores display colors, so decode them before blending light.
vec3 applyHaze(vec3 c) {
    if (fog.w <= 0.) return c;
    vec3 path = world - camera.xyz;
    float dist = length(path);
    float light = max(0., dot(path / max(dist, .001), sun.xyz));
    float air = 1. - exp(-fog.w * max(0., dist - 3.) * (.86 + .14 * clamp(1. - world.y * .05, 0., 1.)));
    vec3 airColor = hazeColor(light);
    airColor += gold * (.42 * pow(light, 38.) + .29 * pow(light, 7.));
    return mix(c, srgbToLinear(airColor), air);
}

#ifdef MAPPED
// The opaque world behind a transmissive surface, decoded to linear light after exposure.
// The view ray bends at the entry face and leaves after the material's thickness. The
// shader samples the copy where that exitClip point projects, so a thin wall leaves the image
// in place. Rough surfaces average a wider footprint. Glass drawn earlier in the
// transparent pass is not part of the copy.
vec3 transmittedLight(vec3 n, vec3 v, float roughness) {
    vec2 size = vec2(textureSize(refractionColor, 0));
    vec2 uv = gl_FragCoord.xy / size;
    if (surfaceMode.w > 0.) {
        vec3 ray = refract(-v, n, 1. / max(surfaceMode.z, 1.));
        vec4 entry = cameraViewProjection * vec4(world, 1.);
        vec4 exitClip = cameraViewProjection * vec4(world + ray * surfaceMode.w, 1.);
        if (entry.w > 0. && exitClip.w > 0.) {
            vec2 screenShift = .5 * (exitClip.xy / exitClip.w - entry.xy / entry.w);
#ifndef WEB
            screenShift.y = -screenShift.y;
#endif
            uv += screenShift;
        }
    }
    vec2 limit = 1. - .5 / size;
    vec3 c = texture(refractionColor, clamp(uv, .5 / size, limit)).rgb;
    float blurTexels = roughness * roughness * .02 * size.y;
    if (blurTexels >= 1.) {
        vec2 step = blurTexels / size;
        c += texture(refractionColor, clamp(uv + vec2(step.x, step.y), .5 / size, limit)).rgb;
        c += texture(refractionColor, clamp(uv + vec2(-step.x, step.y), .5 / size, limit)).rgb;
        c += texture(refractionColor, clamp(uv + vec2(step.x, -step.y), .5 / size, limit)).rgb;
        c += texture(refractionColor, clamp(uv - step, .5 / size, limit)).rgb;
        c *= .2;
    }
    return surfaceMode.y > .5 ? c : srgbToLinear(c);
}
#endif

vec4 physicalColor() {
#ifndef MAPPED
    vec4 base = baseFactor * albedo;
#endif
    vec3 emission = emissionNormal.rgb;
    vec3 orm = vec3(1.);
    vec3 n = unitOr(surfaceNormal, vec3(0., 1., 0.));
    vec3 dpdx = dFdx(world), dpdy = dFdy(world);
#ifdef MAPPED
    // Hardware decodes sRGB for base and emissive. Derive the tangent frame
    // and sample all maps before applying the alpha test at cutout edges.
    if (hasMap(NORMAL)) {
        vec3 encoded = texture(normalMap, mapUV(NORMAL)).rgb;
        // Prepared normal maps store tangent X and Y. Rebuild Z on the unit hemisphere.
        if ((int(mapRegion.w) & 16) != 0) {
            vec2 xy = 2. * encoded.xy - 1.;
            encoded.z = .5 + .5 * sqrt(max(0., 1. - dot(xy, xy)));
        }
        n = mappedNormal(n, encoded);
    }
    if (hasMap(METAL_ROUGH)) orm.gb = texture(metalRoughMap, mapUV(METAL_ROUGH)).gb;
    if (hasMap(OCCLUSION)) orm.r = texture(occlusionMap, mapUV(OCCLUSION)).r;
    if (hasMap(EMISSIVE)) emission *= texture(emissiveMap, mapUV(EMISSIVE)).rgb;
    vec4 base = mappedBase();
    if (backFace()) n = -n;
#else
    if (metalRoughOcclusion.w > .5) {
        // One atlas region with four equal quadrants. Stay inside the edge texel centers.
        vec2 tile = mapRegion.zw * .5;
        vec2 edge = .5 / vec2(textureSize(atlas, 0));
        vec2 uv = mapRegion.xy + clamp(coord * tile, edge, max(edge, tile - edge));
        vec4 colorMap = texture(atlas, uv);
        base *= vec4(srgbToLinear(colorMap.rgb), colorMap.a);
        n = mappedNormal(n, texture(atlas, uv + vec2(tile.x, 0.)).rgb);
        orm = texture(atlas, uv + vec2(0., tile.y)).rgb;
        emission *= srgbToLinear(texture(atlas, uv + tile).rgb);
    }
#endif
#ifdef CUSTOM
    // Start from the factors and maps, then let the project rewrite any channel.
    Surface s = Surface(base.rgb, base.a, n, clamp(metalRoughOcclusion.x * orm.b, 0., 1.),
        clamp(metalRoughOcclusion.y * orm.g, 0., 1.), mix(1., orm.r, metalRoughOcclusion.z), emission);
    vec3 geometric = unitOr(surfaceNormal, vec3(0., 1., 0.));
#ifdef MAPPED
    vec2 uv0 = coord.xy, uv1 = coord.zw;
#else
    vec2 uv0 = coord, uv1 = coord;
#endif
    surface(s, SurfaceInput(world, geometric, unitOr(camera.xyz - world, geometric), uv0, uv1, albedo,
        pointSource, camera.w));
    base = vec4(clamp(s.baseColor, 0., 1.), clamp(s.alpha, 0., 1.));
    n = unitOr(s.normal, n);
    emission = max(s.emissive, vec3(0.));
    float metallic = clamp(s.metallic, 0., 1.);
    float roughness = clamp(s.roughness, .045, 1.);
    float ao = clamp(s.occlusion, 0., 1.);
#else
    float metallic = clamp(metalRoughOcclusion.x * orm.b, 0., 1.);
    float roughness = clamp(metalRoughOcclusion.y * orm.g, .045, 1.);
    float ao = mix(1., orm.r, metalRoughOcclusion.z);
#endif
    if (WEATHER_COVER.w > 0. || dot(WEATHER_OPEN, WEATHER_OPEN) + WEATHER_COVER.x + WEATHER_COVER.y > 0.) {
        vec3 b = base.rgb;
        applyWeather(b, metallic, roughness, ao, n, unitOr(surfaceNormal, vec3(0., 1., 0.)));
        base.rgb = b;
    }
#ifdef MAPPED
    // Transmission replaces the dielectric diffuse term. The host flags frames with an opaque copy.
    float transmittedFraction = localLights[2].w > .5 ? clamp(metalRoughOcclusion.w, 0., 1.) * (1. - metallic) : 0.;
    vec3 shadedBase = base.rgb * (1. - transmittedFraction);
#else
    vec3 shadedBase = base.rgb;
#endif
    vec3 v = unitOr(camera.xyz - world, n);
    vec3 l = unitOr(sun.xyz, vec3(0.));
    float shadow = sunVisibility(unitOr(surfaceNormal, n), dpdx, dpdy);
    vec3 direct = directBrdf(shadedBase, metallic, roughness, n, v, l) * shadow;
    // Clustered forward shading. The host lists the lights that can reach each
    // screen tile and distance slice, so the loop visits only nearby sources.
    int first = 0, count = 0;
    if (localLights[0].x > .5) {
        vec4 grid = localLights[1], slices = localLights[2];
        vec2 ndc = screenPosition.xy / screenPosition.z;
        ivec2 tile = ivec2(clamp(floor((.5 * ndc + .5) * grid.xy), vec2(0.), grid.xy - 1.));
        float range = length(world - camera.xyz);
        int slice = range <= slices.x ? 0 : int(floor(log(range / slices.x) * slices.y));
        if (slice < int(grid.z)) {
            int cluster = (slice * int(grid.y) + tile.y) * int(grid.x) + tile.x;
            vec4 ranges = lightTexel(int(grid.w) + cluster / 2);
            vec2 entry = (cluster & 1) == 0 ? ranges.xy : ranges.zw;
            first = int(entry.x);
            count = int(entry.y);
        }
    }
    for (int k = 0; k < count; k++) {
        int item = first + k;
        int i = int(lightTexel(int(localLights[2].z) + item / 4)[item & 3]);
        int offset = 4 * i;
        vec4 source = lightTexel(offset);
        vec4 intensity = lightTexel(offset + 1);
        if (!any(greaterThan(intensity.rgb, vec3(0.)))) continue;
        vec3 delta = source.xyz - world;
        float d2 = dot(delta, delta), r2 = source.w * source.w;
        if (d2 <= 1e-20 || d2 >= r2) continue;
        vec3 toward = delta * inversesqrt(d2);
        if (dot(n, toward) <= 0.) continue;
        float ratio = d2 / r2;
        float cutoff = max(0., 1. - ratio * ratio);
        float attenuation = cutoff * cutoff / max(d2, .0001);
        bool spot = intensity.w > .5;
        vec4 cone = lightTexel(offset + 2);
        vec4 settings = lightTexel(offset + 3);
        if (spot) {
            float angle = dot(cone.xyz, -toward);
            if (angle <= cone.w) continue;
            if (settings.x > cone.w) attenuation *= smoothstep(cone.w, settings.x, angle);
        }
        if (settings.y > .5) attenuation *= localVisibility(int(settings.y) - 1, spot, source.xyz, toward, sqrt(d2), cone.w);
        // directBrdf includes the sun's pi radiance. Local intensity is in linear units.
        direct += directBrdf(shadedBase, metallic, roughness, n, v, toward)
                  * intensity.rgb * (attenuation / 3.141592653589793);
    }
    vec3 reflection;
    vec3 ambient = indirectLight(shadedBase, metallic, roughness, ao, n, v, reflection);
    // A lightning flash lights the surface directly, so the debug passes count it with the sun.
    vec3 flash = lightningLight(shadedBase, metallic, ao, n);
    int view = debugView();
    if (view != 0)
        return debugPixel(view, base.rgb, n, roughness, (direct + flash) * sun.w, (ambient - reflection) * sun.w,
            reflection * sun.w, shadow);
    ambient += flash;
    vec3 radiance = applyHaze(direct + ambient + emission) * sun.w;
#ifdef MAPPED
    if (transmittedFraction > 0.) {
        // Light fresnelLoss at the surface does not pass through it.
        float fresnelLoss = .04 + .96 * pow(1. - clamp(dot(n, v), 0., 1.), 5.);
        radiance += transmittedLight(n, v, roughness) * base.rgb * (transmittedFraction * (1. - fresnelLoss));
    }
#endif
    // Keep highlights in linear light through the FP16 world pass. Post handles display encoding.
    if (surfaceMode.y > .5) return vec4(clamp(radiance, 0., 65504.), base.a);
    return vec4(linearToSrgb(radiance), base.a);
}

void main() {
#if defined(MAPPED) || defined(CUSTOM)
    pixel = physicalColor();
    // Debug captures report the surface itself, without the soft fade.
    if (debugView() == 0) pixel.a *= softEdge();
#else
    float kind = surfaceMode.x;
    if (kind == 8.) {
        pixel = physicalColor();
        if (debugView() == 0) pixel.a *= softEdge();
        return;
    }
    vec3 path = world-camera.xyz;
    float dist = max(.001,length(path));
    vec3 ray = path/dist;
    float light = max(0.,dot(ray,sun.xyz));
    vec2 ndc = screenPosition.xy/screenPosition.z;
    int view = debugView();
    if (kind == 7.) {
        // The sky has no surface to inspect. It still names its draw and counts as overdraw.
        pixel = view == 0 ? vec4(grade(sky(ray,light),ndc),1.)
            : view == DEBUG_IDS || view > DEBUG_SHADOWS ? debugPixel(view, vec3(0.), vec3(0.), 1., vec3(0.), vec3(0.), vec3(0.), 1.)
            : vec4(0., 0., 0., 1.);
        return;
    }
    vec4 base = albedo * texture(atlas,coord);
    vec3 n = normalize(surfaceNormal);
    vec3 h = normalize(sun.xyz-ray);
    vec3 rgb = base.rgb;
    float shadow = sunVisibility(n, dFdx(world), dFdy(world));
    float daylight = max(0.,dot(n,sun.xyz));
    if (view != 0) {
        // Legacy surfaces shade in display space. Report their base color, the sun and sky terms of the
        // default surface and no reflections.
        vec3 skyTerm = mix(vec3(.35,.30,.34),vec3(.67,.774,.924),.5+.5*n.y);
        pixel = debugPixel(view, srgbToLinear(rgb), n, 1., srgbToLinear(clamp(rgb * vec3(1.04,.66,.314) * daylight * shadow, 0., 1.)),
            srgbToLinear(clamp(rgb * skyTerm, 0., 1.)), vec3(0.), shadow);
        return;
    }
    float time = camera.w;
    vec2 plane = world.xz + vec2(.371,1.033)*world.y;
    float detail = hash21(floor(plane*24.))-.5;
    float mottling = noise2(plane*2.4)-.5;
    float local = 1. + .094*detail + .115*mottling;
    float flashDist = length(world - pointSource.xyz);
    float heat = pointSource.w / (1.+flashDist*flashDist*.11);
    vec3 c;
    if (kind == 2.) {
        // Moving wave normals, sky reflection, broken sun glitter and darker river depths.
        vec2 p = world.xz;
        float wave = noise2(p*vec2(1.9,9.) + vec2(time*.55,time*.87));
        float swell = sin(p.y*5.+p.x*2.1+time*2.4);
        vec3 wn = normalize(vec3(.07*swell+.14*(wave-.5),1.,.21*(wave-.5)+.038*swell));
        vec3 r = reflect(ray,wn);
        float fresnel = .14+.78*pow(1.-clamp(dot(wn,-ray),0.,1.),3.);
        float glint = pow(max(dot(r,sun.xyz),0.),138.);
        c = mix(rgb*(.63+wave*.17),mix(fog.rgb,vec3(.25,.49,.61),clamp(r.y*1.9,0.,1.)),fresnel);
        c = c*(.55+.45*shadow) + (glint*2.1+.22*pow(light,9.))*gold*shadow;
    } else if (kind == 3.) {
        c = rgb * 1.63 + vec3(.07,.044,.008);
    } else if (kind == 5.) {
        c = rgb*(.76+.24*shadow)+gold*heat*.93;
    } else {
        if (kind == 6.) local += .13*(noise2(plane*vec2(3.,29.))-.5);
        vec3 ambient = mix(vec3(.35,.30,.34),vec3(.67,.774,.924),.5+.5*n.y);
        ambient *= .84+.16*smoothstep(0.,1.3,world.y);
        vec3 direct = vec3(1.04,.66,.314)*daylight;
        if (kind == 1.) {
            direct += gold*.35*pow(light,3.5);
            ambient *= vec3(.94,1.04,.9);
        }
        // Soft sky wrap keeps faces and gear readable under awnings.
        ambient += vec3(.122,.114,.106) * max(dot(-ray,n),0.) * (1.-smoothstep(1.,8.,dist));
        c = rgb * (ambient + shadow*direct)*local;
        if (kind == 4. && n.y>.8) {
            float wet = smoothstep(.31,.64,noise2(world.xz*.54)+mottling*.16);
            float sheen = pow(1.-min(1.,abs(dot(n,ray))),3.);
            c *= 1.-.23*wet;
            c += wet * vec3(.23,.273,.292)*sheen*(.75+detail*.32);
            c += gold * shadow * pow(max(dot(n,h)+.022*mottling,0.),74.)*(.10+.64*wet);
        }
        c += heat * (rgb+vec3(.22)) * vec3(1.45,.57,.12);
        c += vec3(.26,.146,.07)*shadow*pow(max(1.-abs(dot(ray,n)),0.),3.)*light;
    }
    float air = 1.-exp(-fog.w*max(0.,dist-3.)*(.86+.14*clamp(1.-world.y*.05,.0,1.)));
    vec3 airColor = hazeColor(light);
    c = mix(c,airColor,air);
    c += gold*(.42*pow(light,38.)+.29*pow(light,7.))*(air+.055);
    pixel = vec4(grade(c,ndc),base.a*softEdge());
#endif
}
#endif
`;
export const shadowFragment = `#version 300 es
#define WEB
#ifdef WEB
precision highp float;
#endif
void main() { }
`;
export const postFragment = `#version 300 es
#define WEB
// Grade the world into the screen or a view texture. WebGL builds this program from the same
// source. A project screen function follows the template when CUSTOM is defined.
#ifdef WEB
precision highp float;
precision highp int;
uniform highp sampler2D sceneColor;
uniform vec4 postTint;
uniform vec4 postLens;
uniform highp sampler2D bloomColor;
uniform highp sampler2D exposureMap;
// Bloom intensity, then 1 to read the automatic exposure from exposureMap.
uniform vec4 postGlow;
uniform vec4 postGrade[4];
#define colorScale postTint
#define lens postLens
#define glowAmount postGlow.x
#define autoExposure postGlow.y
#define grade postGrade
#else
layout(set = 2, binding = 0) uniform sampler2D sceneColor;
// Half-resolution glow in exposed linear light. Read only when the bloom intensity is positive.
layout(set = 2, binding = 1) uniform sampler2D bloomColor;
layout(location = 0) flat in vec4 colorScale;
layout(location = 1) in vec2 texCoord;
// Pixel size (negative for a row count), scanline and vignette amounts, then 1 to write
// linear values to an sRGB view texture.
layout(location = 2) flat in vec4 lens;
// Automatic exposure in stops at texel (0, 0). Read only when glow.y is 1.
layout(set = 2, binding = 2) uniform sampler2D exposureMap;
// Bloom intensity, then 1 to read the automatic exposure.
layout(location = 3) flat in vec4 glow;
// Color grading: white balance and contrast, lift and saturation, gamma and an active flag, gain.
#ifdef WGPU
// WGSL varyings cannot be arrays.
layout(location = 4) flat in vec4 grade0;
layout(location = 5) flat in vec4 grade1;
layout(location = 6) flat in vec4 grade2;
layout(location = 7) flat in vec4 grade3;
#define grade vec4[4](grade0, grade1, grade2, grade3)
#else
layout(location = 4) flat in vec4 grade[4];
#endif
#define glowAmount glow.x
#define autoExposure glow.y
#endif
layout(location = 0) out vec4 pixel;

#ifdef CUSTOM
// Parameters come from the ScreenEffect. screenFrame holds Lens.Time.
#ifdef WEB
uniform vec4 screenParameters[8];
uniform vec4 screenFrame;
#else
layout(set = 3, binding = 0, std140) uniform ScreenParameters { vec4 screenParameters[8]; vec4 screenFrame; };
#endif
struct ScreenInput {
    vec2 uv;
    vec2 pixel;
    vec2 size;
    vec2 block;
    float blockSize;
    float time;
};
void screen(inout vec3 color, ScreenInput i);
#endif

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
// Ordered dither threshold in [0, 1) for a 4x4 Bayer matrix.
float bayer4(vec2 p) {
    ivec2 q = ivec2(mod(floor(p), 4.));
    int b = ((q.x ^ q.y) & 1) * 8 + (q.y & 1) * 4 + (((q.x ^ q.y) >> 1) & 1) * 2 + ((q.y >> 1) & 1);
    return (float(b) + .5) / 16.;
}

vec3 linearToSrgb(vec3 c) {
    c = clamp(c, 0., 1.);
    return mix(1.055 * pow(c, vec3(1. / 2.4)) - .055, 12.92 * c, lessThanEqual(c, vec3(.0031308)));
}

vec3 srgbToLinear(vec3 c) {
    c = clamp(c, 0., 1.);
    return mix(pow((c + .055) / 1.055, vec3(2.4)), c / 12.92, lessThanEqual(c, vec3(.04045)));
}

// Read the world at a pixel counted from the top left.
vec4 mantisTexel(ivec2 p) {
#ifdef WEB
    // WebGL framebuffers start at the bottom row.
    return texelFetch(sceneColor, ivec2(p.x, textureSize(sceneColor, 0).y - 1 - p.y), 0);
#else
    return texelFetch(sceneColor, p, 0);
#endif
}

// Glow at uv, counted from the top left.
vec3 mantisBloom(vec2 uv) {
#ifdef WEB
    uv.y = 1. - uv.y;
#endif
    return texture(bloomColor, uv).rgb;
}

// Exposure multiplier, bloom, white balance, contrast and saturation, fitted ACES curve, lift,
// gain and gamma, linear tint, then one display transfer. uv locates the pixel for bloom, counted
// from the top left. See docs/post-effects.md#color-grading.
vec3 mantisGrade(vec3 original, vec2 uv) {
    if (colorScale.w > 0.) {
        float exposure = colorScale.w;
        if (autoExposure > 0.) exposure *= exp2(texelFetch(exposureMap, ivec2(0), 0).x);
        vec3 x = max(original, vec3(0.)) * exposure;
        if (glowAmount > 0.) x += mantisBloom(uv) * glowAmount;
        bool graded = grade[2].w > 0.;
        if (graded) {
            x *= grade[0].rgb;
            x = .18 * pow(max(x, vec3(1e-10)) / .18, vec3(grade[0].w));
            float l = dot(x, vec3(.2126, .7152, .0722));
            x = max(vec3(l) + (x - vec3(l)) * grade[1].w, vec3(0.));
        }
        vec3 mapped = clamp(x * (2.51 * x + .03) / (x * (2.43 * x + .59) + .14), 0., 1.);
        if (graded) {
            mapped = clamp(mapped * grade[3].rgb + grade[1].rgb * (1. - mapped), 0., 1.);
            mapped = pow(mapped, 1. / grade[2].rgb);
        }
        return linearToSrgb(mapped * colorScale.rgb);
    }
    return original * colorScale.rgb;
}

// Graded display color of the world at uv, counted from the top left. Nearest texel.
vec3 screenColor(vec2 uv) {
    ivec2 size = textureSize(sceneColor, 0);
    ivec2 p = clamp(ivec2(floor(uv * vec2(size))), ivec2(0), size - 1);
    return mantisGrade(mantisTexel(p).rgb, (vec2(p) + .5) / vec2(size));
}

void main() {
    // Source and target share a size. Count pixels from the top left on every backend.
    ivec2 size = textureSize(sceneColor, 0);
#ifdef WEB
    // A view texture stores its top row first, like an uploaded image. The canvas starts at the bottom.
    ivec2 frag = ivec2(gl_FragCoord.xy);
    ivec2 position = ivec2(frag.x, lens.w > 0. ? frag.y : size.y - 1 - frag.y);
#else
    ivec2 position = min(ivec2(texCoord * vec2(size)), size - 1);
#endif
    float blockSize = lens.x < 0. ? max(float(size.y) / -lens.x, 1.) : max(lens.x, 1.);
    // Pixel centers never land on a block edge, so a fractional block size has no rounding ties.
    vec2 block = floor((vec2(position) + .5) / blockSize);
    ivec2 source = min(ivec2((block + .5) * blockSize), size - 1);
    vec4 original = mantisTexel(source);
    // Glow follows the lens blocks, so pixelated frames bloom in whole blocks.
    vec3 rgb = mantisGrade(original.rgb, (vec2(source) + .5) / vec2(size));
    if ((int(block.y) & 1) == 1) rgb *= 1. - lens.y;
    vec2 offset = (vec2(position) + .5) / vec2(size) - .5;
    rgb *= 1. - lens.z * min(2. * dot(offset, offset), 1.);
#ifdef CUSTOM
    ScreenInput i;
    i.uv = (vec2(source) + .5) / vec2(size);
    i.pixel = vec2(position) + .5;
    i.size = vec2(size);
    i.block = block;
    i.blockSize = blockSize;
    i.time = screenFrame.x;
    screen(rgb, i);
#endif
    pixel = vec4(lens.w > 0. ? srgbToLinear(rgb) : rgb, original.a);
}
`;
export const fogVertex = `#version 300 es
#define WEB
#ifdef WEB
precision highp float;
#define VERTEX gl_VertexID
#else
#define VERTEX gl_VertexIndex
#endif

void main() {
    // One oversized triangle covering the viewport. The fragment shader works from gl_FragCoord.
    vec2 p = vec2(VERTEX & 2, (VERTEX << 1) & 2);
    gl_Position = vec4(p * 2. - 1., 0., 1.);
}
`;
export const fogFragment = `#version 300 es
#define WEB
#ifdef WEB
precision highp float;
precision highp int;
precision highp sampler2D;
#define SAMPLER(n)
#else
#define SAMPLER(n) layout(set=2, binding=n)
#endif

// Volumetric fog, smoke, light shafts and clouds. One full-screen triangle marches each view ray
// from the eye to the camera depth prepass, then blends over the world: dst * alpha + rgb.
SAMPLER(0) uniform sampler2D sceneDepth;
SAMPLER(1) uniform sampler2D shadowMap;
// RGBA32F light records, cluster ranges and light indices. See LocalLightBuffer.
SAMPLER(2) uniform sampler2D localLightData;
#ifdef WEB
uniform vec4 localLights[3];
uniform mat4 cascadeMatrices[4];
uniform vec4 cascadeSplits;
uniform vec4 cascadeTexels;
uniform vec4 cascadeDepths;
uniform vec4 cascadeView;
uniform mat4 fogMatrices[2];
uniform vec4 fogData[32];
uniform vec4 weatherData[20];
#else
// The same block as lit.frag. Its cloud fields are skipped here.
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
    vec4 cloudMotion;
    vec4 weatherData[20];
};
// Matches AtmosphereBuffer.
layout(set=3, binding=1, std140) uniform Fog {
    mat4 fogMatrices[2];
    vec4 fogData[32];
};
#endif
layout(location=0) out vec4 pixel;

// fogMatrices: inverse camera, single sun map. fogData: eye and time, sun and exposure,
// albedo and density, height, falloff, anisotropy and distance, sun scale, local scale,
// steps and linear output, ambient and volume count, cloud layer, cloud motion, then
// center and radius, albedo and density, drift for each volume.
#define EYE fogData[0]
#define SUN fogData[1]
#define FOG_COLOR fogData[2]
#define FOG_SHAPE fogData[3]
#define FOG_LIGHT fogData[4]
#define AMBIENT fogData[5]
#define CLOUD_LAYER fogData[6]
#define CLOUD_MOTION fogData[7]
const float pi = 3.141592653589793;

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

// Shared with lit.frag: cloud cover over the ground plane and the sun's transmittance through it.
float cloudCover(vec2 xz, float time, vec4 layer, vec4 motion) {
    vec2 p = (xz - motion.xy * time) / motion.z;
    float n = .5 * noise2(p) + .3 * noise2(p * 2.03 + 7.1) + .2 * noise2(p * 4.11 + 2.3);
    return smoothstep(1. - layer.z - .12, 1. - layer.z + .12, n);
}
float cloudProfile(float h) { return smoothstep(0., .25, h) * smoothstep(1., .55, h); }
float cloudShadow(vec3 p, vec3 l, float time, vec4 layer, vec4 motion) {
    if (layer.y <= 0. || motion.w <= 0. || l.y <= .01) return 1.;
    float t = (layer.x + .5 * layer.y - p.y) / l.y;
    if (t <= 0.) return 1.;
    float depth = cloudCover(p.xz + l.xz * t, time, layer, motion) * layer.w * layer.y * .6 / l.y;
    return mix(1., exp(-depth), motion.w);
}

// Weather, shared with lit.frag. See WeatherBuffer.
#define WEATHER_OPEN weatherData[0]
#define WEATHER_COVER weatherData[1]
#define WEATHER_WIND weatherData[2]
#define WEATHER_FLASH weatherData[3]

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

// Falling rain and snow on four cylinders around the eye, nearest first. Each cylinder carries a
// world-locked sheet of streaks or flakes that falls and slants with the wind, so turning the camera
// does not move them. A layer stops at the camera depth and under shelters. Sky holds the light
// arriving from all around and sunlit the direct sun. Returns the light the drops send toward the
// eye and their coverage.
vec4 precipitation(vec3 eye, vec3 ray, float dist, float time, vec3 sky, vec3 sunlit) {
    float rain = WEATHER_OPEN.w, snow = WEATHER_WIND.z;
    float flat2 = dot(ray.xz, ray.xz);
    if (rain + snow <= 0. || flat2 < 1e-4) return vec4(0.);
    float flatLength = sqrt(flat2);
    float angle = atan(ray.z, ray.x);
    vec2 tangent = vec2(-ray.z, ray.x) / flatLength;
    vec3 sum = vec3(0.);
    float covered = 0.;
    for (int layer = 0; layer < 4; layer++) {
        float radius = 1.5 * exp2(float(layer));
        float t = radius / flatLength;
        if (t >= dist) break;
        vec3 p = eye + ray * t;
        if (shelterCover(p) > .5) continue;
        float u = angle * radius, seed = float(layer) * 13.7;
        // Rain: thin streaks a quarter unit apart, as long as the distance a drop falls in a frame.
        if (rain > 0.) {
            float fall = 9.;
            float x = u + p.y * dot(WEATHER_WIND.xy, tangent) / fall;
            float y = p.y + fall * time;
            vec2 cell = floor(vec2(x / .25, y / 2.5)) + seed;
            float h = hash21(cell);
            if (h < rain) {
                float cx = (floor(x / .25) + .2 + .6 * hash21(cell + 3.1)) * .25;
                float cy = (floor(y / 2.5) + hash21(cell + 7.7) * .5) * 2.5;
                float across = abs(x - cx) / (.004 + .002 * radius);
                float along = (y - cy) / .55;
                float a = (1. - smoothstep(.4, 1., across)) * step(0., along) * step(along, 1.) * .4;
                sum += a * (1. - covered) * (.8 * sky + .5 * sunlit);
                covered += a * (1. - covered);
            }
        }
        // Snow: soft flakes a third of a unit apart that drift and sway as they fall.
        if (snow > 0.) {
            float fall = 1.4;
            float x = u + p.y * dot(WEATHER_WIND.xy, tangent) / fall;
            float y = p.y + fall * time;
            vec2 cell = floor(vec2(x, y) / .35) + seed + 41.;
            if (hash21(cell) < snow) {
                vec2 center = (floor(vec2(x, y) / .35) + .2 + .6 * vec2(hash21(cell + 1.3), hash21(cell + 9.1))) * .35;
                center.x += .06 * sin(time * 1.7 + 6.28 * hash21(cell + 4.4));
                float r = length(vec2(x, y) - center) / (.012 + .004 * radius);
                float a = (1. - smoothstep(.5, 1., r)) * .85;
                sum += a * (1. - covered) * .9 * (sky + sunlit);
                covered += a * (1. - covered);
            }
        }
    }
    return vec4(sum, covered);
}

float phase(float g, float c) {
    float d = 1. + g * g - 2. * g * c;
    return (1. - g * g) / (4. * pi * d * sqrt(d));
}

// Screen-locked interleaved gradient noise. A still camera sees the same sample offsets every
// frame, so the march never flickers, and neighbors cover the gaps between steps.
float dither(vec2 p) { return fract(52.9829189 * fract(dot(p, vec2(.06711056, .00583715)))); }

float sunShadow(vec3 p) {
    int count = int(cascadeView.w);
    if (count == 0) {
        vec4 c = fogMatrices[1] * vec4(p, 1.);
        vec3 q = c.xyz / c.w;
        vec2 uv = q.xy * .5 + .5;
#ifndef WEB
        uv.y = 1. - uv.y;
#endif
        if (any(lessThan(uv, vec2(0.))) || any(greaterThan(uv, vec2(1.))) || q.z > 1.) return 1.;
        return step(q.z - .0015, textureLod(shadowMap, uv, 0.).r);
    }
    float depth = dot(p - EYE.xyz, cascadeView.xyz);
    for (int i = 0; i < 4; i++) {
        if (i >= count) break;
        if (depth > cascadeSplits[i]) continue;
        vec4 c = cascadeMatrices[i] * vec4(p, 1.);
        vec2 uv = c.xy * .5 + .5;
#ifndef WEB
        uv.y = 1. - uv.y;
#endif
        if (any(lessThan(uv, vec2(0.))) || any(greaterThan(uv, vec2(1.))) || c.z > 1.) return 1.;
        float z = c.z - 1.5 * cascadeTexels[i] / cascadeDepths[i];
        return step(z, textureLod(shadowMap, vec2((float(i) + uv.x) / float(count), uv.y), 0.).r);
    }
    return 1.;
}

vec4 lightTexel(int index) {
    return texelFetch(localLightData, ivec2(index & 255, index >> 8), 0);
}

// Unshadowed local lights listed for this pixel's tile and the sample's distance slice.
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
        float ratio = d2 / r2;
        float cutoff = max(0., 1. - ratio * ratio);
        float attenuation = cutoff * cutoff / max(d2, .01);
        if (intensity.w > .5) {
            vec4 cone = lightTexel(4 * i + 2);
            float outer = lightTexel(4 * i + 3).x;
            float angle = dot(cone.xyz, -toward);
            if (angle <= cone.w) continue;
            if (outer > cone.w) attenuation *= smoothstep(cone.w, outer, angle);
        }
        sum += intensity.rgb * attenuation * phase(g, dot(ray, toward));
    }
    return sum;
}

vec3 linearToSrgb(vec3 c) {
    c = clamp(c, 0., 1.);
    return mix(1.055 * pow(c, vec3(1. / 2.4)) - .055, 12.92 * c, lessThanEqual(c, vec3(.0031308)));
}

void main() {
    ivec2 size = textureSize(sceneDepth, 0);
    ivec2 texel = min(ivec2(gl_FragCoord.xy), size - 1);
    vec2 ndc = (gl_FragCoord.xy / vec2(size)) * 2. - 1.;
#ifndef WEB
    ndc.y = -ndc.y;
#endif
    float d = texelFetch(sceneDepth, texel, 0).r;
    bool sky = d >= 1.;
    vec4 hit = fogMatrices[0] * vec4(ndc, d, 1.);
    vec3 eye = EYE.xyz, l = normalize(SUN.xyz);
    vec3 path = hit.xyz / hit.w - eye;
    float dist = length(path);
    if (!(dist > 1e-5) || !(dist < 1e30)) {
        pixel = vec4(0., 0., 0., 1.);
        return;
    }
    vec3 ray = path / dist;
    float time = EYE.w, g = FOG_SHAPE.z;
    float limit = min(dist, FOG_SHAPE.w);
    int steps = max(int(FOG_LIGHT.z), 1);
    // Count rows from the bottom on both hosts so SDL and WebGL march the same offsets.
    vec2 rows = gl_FragCoord.xy;
#ifndef WEB
    rows.y = float(size.y) - rows.y;
#endif
    float dt = limit / float(steps), offset = dither(rows);
    vec4 grid = localLights[1];
    ivec2 tile = ivec2(clamp(floor((.5 * ndc + .5) * grid.xy), vec2(0.), max(grid.xy - 1., vec2(0.))));
    int volumes = int(AMBIENT.w);
    bool clouds = CLOUD_LAYER.y > 0. && CLOUD_MOTION.w > 0.;
    float sunPhase = pi * FOG_LIGHT.x * phase(g, dot(ray, l));
    float haze = .012 * WEATHER_OPEN.w + .03 * WEATHER_WIND.z;
    vec3 scattered = vec3(0.);
    float transmittance = 1.;
    for (int k = 0; k < 256; k++) {
        if (k >= steps) break;
        float t = (float(k) + offset) * dt;
        vec3 p = eye + ray * t;
        float fog = FOG_COLOR.w * exp(-FOG_SHAPE.y * max(p.y - FOG_SHAPE.x, 0.));
        // Falling rain and snow thicken the air outside shelters.
        if (haze > 0.) fog += haze * (1. - shelterCover(p));
        float extinction = fog;
        vec3 albedo = FOG_COLOR.rgb * fog;
        for (int v = 0; v < 8; v++) {
            if (v >= volumes) break;
            vec4 sphere = fogData[8 + 3 * v], material = fogData[9 + 3 * v];
            vec3 local = p - sphere.xyz;
            float r2 = dot(local, local) / (sphere.w * sphere.w);
            if (r2 >= 1. || material.w <= 0.) continue;
            // Two crossed noise planes give billows that drift with the volume's wind.
            vec3 w = (local - fogData[10 + 3 * v].xyz * time) * (3. / sphere.w);
            float billow = .5 * (noise2(w.xz + 1.7) + noise2(w.xy * 1.3 + 4.1));
            float density = material.w * (1. - r2) * (1. - r2) * (.3 + 1.4 * billow);
            extinction += density;
            albedo += material.rgb * density;
        }
        if (extinction <= 1e-7) continue;
        float sun = sunShadow(p);
        if (clouds && sun > 0.) sun *= cloudShadow(p, l, time, CLOUD_LAYER, CLOUD_MOTION);
        vec3 light = vec3(sunPhase * sun) + AMBIENT.rgb;
        if (FOG_LIGHT.y > 0.) light += FOG_LIGHT.y * localScatter(p, t, tile, ray, g);
        float fade = exp(-extinction * dt);
        // Integrate constant in-scattering over the step against its own extinction.
        scattered += transmittance * albedo * light * (1. - fade) / extinction;
        transmittance *= fade;
    }
    if (sky && clouds && ray.y > .01) {
        // March the cloud slab behind the fog, fading toward the horizon.
        float lo = (CLOUD_LAYER.x - eye.y) / ray.y, hi = (CLOUD_LAYER.x + CLOUD_LAYER.y - eye.y) / ray.y;
        float start = max(min(lo, hi), 0.), end = min(max(lo, hi), start + 4. * CLOUD_LAYER.y / max(ray.y, .2));
        float horizon = smoothstep(.01, .12, ray.y);
        if (end > start && horizon > 0.) {
            int cloudSteps = max(steps / 2, 4);
            float ct = (end - start) / float(cloudSteps);
            float cloudPhase = pi * FOG_LIGHT.x * (.12 + phase(.5, dot(ray, l)));
            vec3 cloudLight = vec3(0.);
            float cloudTransmittance = 1.;
            for (int k = 0; k < 128; k++) {
                if (k >= cloudSteps) break;
                vec3 p = eye + ray * (start + (float(k) + offset) * ct);
                float h = (p.y - CLOUD_LAYER.x) / CLOUD_LAYER.y;
                float cover = cloudCover(p.xz, time, CLOUD_LAYER, CLOUD_MOTION);
                float density = horizon * cover * cloudProfile(h) * CLOUD_LAYER.w;
                if (density <= 1e-7) continue;
                // Sunlight crosses the rest of the slab above this sample. Keep some light to
                // stand in for multiple scattering inside thick clouds.
                float above = cover * CLOUD_LAYER.w * CLOUD_LAYER.y * max(1. - h, 0.) * .6 / max(l.y, .05);
                float sunlit = max(exp(-above), .3 * exp(-.25 * above)) * step(0., l.y);
                vec3 light = vec3(cloudPhase * sunlit) + 3. * AMBIENT.rgb;
                float s = exp(-density * ct);
                cloudLight += cloudTransmittance * light * (1. - s);
                cloudTransmittance *= s;
            }
            scattered += transmittance * cloudLight;
            transmittance *= cloudTransmittance;
        }
    }
    // Drops in front of the fog catch sky light, sunlight, the nearest lamps and lightning.
    if (WEATHER_OPEN.w + WEATHER_WIND.z > 0.) {
        float reach = min(dist, 3.);
        vec3 near = eye + ray * reach;
        vec3 sky = pi * AMBIENT.rgb + WEATHER_COVER.z * WEATHER_FLASH.rgb;
        vec3 sunlit = vec3(.5 * sunShadow(near) * max(l.y, 0.));
        if (clouds) sunlit *= cloudShadow(near, l, time, CLOUD_LAYER, CLOUD_MOTION);
        if (FOG_LIGHT.y > 0.) sky += FOG_LIGHT.y * 4. * localScatter(near, reach, tile, ray, 0.);
        vec4 drops = precipitation(eye, ray, dist, time, sky, sunlit);
        scattered = scattered * (1. - drops.a) + drops.rgb;
        transmittance *= 1. - drops.a;
    }
    vec3 radiance = scattered * SUN.w;
    if (FOG_LIGHT.w > .5) {
        pixel = vec4(clamp(radiance, 0., 65504.), transmittance);
        return;
    }
    // Display-encoded worlds blend fog as a display color with coverage 1 - transmittance,
    // like the legacy haze, so a fogged pixel keeps its brightness ordering.
    // Half a code value of the same dither breaks up 8-bit bands in smooth fog gradients.
    float coverage = 1. - transmittance;
    vec3 display = coverage > 1e-5 ? linearToSrgb(radiance / coverage) * coverage : vec3(0.);
    pixel = vec4(max(display + (offset - .5) / 255. * coverage, 0.), transmittance);
}
`;
export const motionVertex = `#version 300 es
#define WEB
// Motion of opaque surfaces since the previous frame. The rasterized position uses this frame's
// jittered camera, so coverage and depth match the color pass. The motion itself compares the
// unjittered cameras. MAPPED adds the base color inputs that alpha-masked cutouts need.
#ifdef WEB
precision highp float;
#define VARY(n)
uniform mat4 viewProjection;
uniform mat4 previousViewProjection;
uniform vec4 jitterTime;
uniform vec4 material;
uniform vec4 pbrBase;
uniform vec4 pbrRegion;
#else
#define VARY(n) layout(location=n)
layout(set=1, binding=0, std140) uniform Motion {
    // This frame's camera without jitter, and the previous frame's.
    mat4 viewProjection;
    mat4 previousViewProjection;
    // Jitter in normalized device coordinates, then this frame's and the previous frame's seconds.
    vec4 jitterTime;
    // Surface selector, then 1 when the mesh carries surface maps.
    vec4 material;
    vec4 pbrBase;
    vec4 pbrRegion;
};
#endif
layout(location=0) in vec3 position;
layout(location=1) in vec3 normal;
layout(location=2) in vec4 color;
layout(location=3) in vec2 uv;
#ifdef WGPU
// WGSL takes matrix attributes as four columns.
layout(location=4) in vec4 model0;
layout(location=5) in vec4 model1;
layout(location=6) in vec4 model2;
layout(location=7) in vec4 model3;
#define model mat4(model0, model1, model2, model3)
#else
layout(location=4) in mat4 model;
#endif
layout(location=8) in vec4 tint;
layout(location=9) in vec3 previousPosition;
#ifdef WGPU
layout(location=10) in vec4 previousModel0;
layout(location=11) in vec4 previousModel1;
layout(location=12) in vec4 previousModel2;
layout(location=13) in vec4 previousModel3;
#define previousModel mat4(previousModel0, previousModel1, previousModel2, previousModel3)
#else
layout(location=10) in mat4 previousModel;
#endif
#ifdef MAPPED
layout(location=14) in vec2 uv1;
VARY(0) out vec4 albedo;
VARY(1) out vec4 coord;
VARY(2) flat out vec4 baseFactor;
VARY(3) flat out vec4 mapRegion;
#endif
VARY(4) out vec4 currentClip;
VARY(5) out vec4 previousClip;

// Foliage moves in the vertex stage of the color pass. Repeat it at both times.
vec3 sway(vec3 p, float time) {
    float wave = sin(time * 1.85 + dot(p.xz, vec2(.83,.47)) + p.y*.61);
    p.xz += vec2(.085,.046) * wave * clamp(p.y*.18+.16, 0., 1.);
    return p;
}

void main() {
    vec3 p = (model * vec4(position, 1.)).xyz;
    vec3 q = (previousModel * vec4(previousPosition, 1.)).xyz;
    if (material.x == 1.) {
        p = sway(p, jitterTime.z);
        q = sway(q, jitterTime.w);
    }
    currentClip = viewProjection * vec4(p, 1.);
    previousClip = previousViewProjection * vec4(q, 1.);
    // The sky sits on the far plane, like in the color pass.
    if (material.x == 7.) {
        currentClip.z = currentClip.w;
        previousClip.z = previousClip.w;
    }
    gl_Position = currentClip;
    gl_Position.xy += jitterTime.xy * currentClip.w;
#ifdef MAPPED
    bool shaded = (int(pbrRegion.w) & 32) != 0;
    albedo = shaded ? color : color * tint;
    coord = vec4(uv, uv1);
    baseFactor = pbrBase;
    mapRegion = pbrRegion;
    if (determinant(mat3(model)) < 0.) mapRegion.w += 8.;
#endif
#ifdef WEB
    gl_Position.z = 2. * gl_Position.z - gl_Position.w;
#endif
}
`;
export const motionFragment = `#version 300 es
#define WEB
// Write the motion of this pixel in normalized device coordinates since the previous frame,
// the window depth of the surface, and one to mark covered pixels. Uncovered pixels keep zero.
// Masked cutouts discard the same pixels as the color pass, so a leaf's holes keep the motion
// of what lies behind them.
#ifdef WEB
precision highp float;
precision highp int;
precision highp sampler2D;
#define VARY(n)
#define SAMPLER(n)
#else
#define VARY(n) layout(location=n)
#define SAMPLER(n) layout(set=2, binding=n)
#endif
#ifdef MAPPED
SAMPLER(0) uniform sampler2D baseMap;
VARY(0) in vec4 albedo;
VARY(1) in vec4 coord;
VARY(2) flat in vec4 baseFactor;
VARY(3) flat in vec4 mapRegion;
#endif
VARY(4) in vec4 currentClip;
VARY(5) in vec4 previousClip;
layout(location=0) out vec4 motion;

void main() {
#ifdef MAPPED
    // Match mappedBase in lit.frag: base map presence, UV channel, culling and the mask cutoff.
    int flags = int(mapRegion.w), mode = flags & 3;
    bool back = gl_FrontFacing == ((flags & 8) != 0);
    if ((flags & 4) == 0 && back) discard;
    if (mode == 1) {
        float alpha = baseFactor.a * albedo.a;
        if ((int(mapRegion.x) & 1) != 0)
            alpha *= texture(baseMap, (int(mapRegion.y) & 1) != 0 ? coord.zw : coord.xy).a;
        if (alpha < mapRegion.z) discard;
    }
#endif
    vec2 current = currentClip.xy / currentClip.w;
    vec2 previous = previousClip.xy / max(previousClip.w, 1e-6);
    // A point that was behind the previous camera has no history. Half marks it for rejection.
    motion = previousClip.w > 1e-6 ? vec4(current - previous, gl_FragCoord.z, 1.) : vec4(0., 0., gl_FragCoord.z, .5);
}
`;
export const temporalFragment = `#version 300 es
#define WEB
// Temporal anti-aliasing resolve. Blend this frame's jittered world with the history reprojected
// along the motion vectors. The history is clipped to the 3x3 neighborhood of the new frame, so
// moving objects leave no trail and newly revealed surfaces take the new color. Bright pixels
// are weighted down before blending, so highlights do not flicker. WebGL builds this program from
// the same source with the post vertex stage of webgl.js.
#ifdef WEB
precision highp float;
precision highp int;
uniform highp sampler2D sceneColor;
uniform highp sampler2D historyColor;
uniform highp sampler2D motionVectors;
uniform highp sampler2D previousMotion;
// Feedback, exposure for the brightness weight, 1 on a history reset, unused.
uniform vec4 temporalBlend;
#define blend temporalBlend
// WebGL textures start at the bottom row, like normalized device coordinates.
const float rowDirection = .5;
#else
layout(set = 2, binding = 0) uniform sampler2D sceneColor;
layout(set = 2, binding = 1) uniform sampler2D historyColor;
layout(set = 2, binding = 2) uniform sampler2D motionVectors;
// The previous frame's motion vectors, to recognize history that belonged to another surface.
layout(set = 2, binding = 3) uniform sampler2D previousMotion;
layout(location = 0) flat in vec4 blend;
layout(location = 1) in vec2 texCoord;
// SDL textures start at the top row. Positive Y in normalized device coordinates points up.
const float rowDirection = -.5;
#endif
layout(location = 0) out vec4 pixel;
// Share of the clipped history in a pixel that does not move.
#define STILL_CLIP .5

float luma(vec3 c) { return dot(c, vec3(.2126, .7152, .0722)); }
// Compress bright values before comparing and blending. Invert with fromWeighted.
vec3 toWeighted(vec3 c) { return c / (1. + luma(c) * blend.y); }
vec3 fromWeighted(vec3 c) { return c / max(1. - luma(c) * blend.y, 1e-4); }
vec3 toYCoCg(vec3 c) {
    return vec3(dot(c, vec3(.25, .5, .25)), dot(c, vec3(.5, 0., -.5)), dot(c, vec3(-.25, .5, -.25)));
}
vec3 fromYCoCg(vec3 c) { return vec3(c.x + c.y - c.z, c.x + c.z, c.x - c.y - c.z); }

vec3 neighbor(ivec2 p, ivec2 size) {
    return toYCoCg(toWeighted(max(texelFetch(sceneColor, clamp(p, ivec2(0), size - 1), 0).rgb, vec3(0.))));
}

// Catmull-Rom history from five bilinear taps. Sharper than a single bilinear sample.
vec3 history(vec2 uv, vec2 size) {
    vec2 position = uv * size;
    vec2 center = floor(position - .5) + .5;
    vec2 f = position - center;
    vec2 w0 = f * (-.5 + f * (1. - .5 * f));
    vec2 w1 = 1. + f * f * (-2.5 + 1.5 * f);
    vec2 w2 = f * (.5 + f * (2. - 1.5 * f));
    vec2 w3 = f * f * (-.5 + .5 * f);
    vec2 w12 = w1 + w2;
    vec2 t0 = (center - 1.) / size, t3 = (center + 2.) / size;
    vec2 t12 = (center + w2 / w12) / size;
    vec3 sum = texture(historyColor, vec2(t12.x, t0.y)).rgb * (w12.x * w0.y)
             + texture(historyColor, vec2(t0.x, t12.y)).rgb * (w0.x * w12.y)
             + texture(historyColor, t12).rgb * (w12.x * w12.y)
             + texture(historyColor, vec2(t3.x, t12.y)).rgb * (w3.x * w12.y)
             + texture(historyColor, vec2(t12.x, t3.y)).rgb * (w12.x * w3.y);
    float weight = w12.x * w0.y + w0.x * w12.y + w12.x * w12.y + w3.x * w12.y + w12.x * w3.y;
    return max(sum / weight, vec3(0.));
}

// Move the history toward the neighborhood mean until it lies inside the box.
vec3 clipToBox(vec3 value, vec3 low, vec3 high) {
    vec3 center = .5 * (high + low), extent = .5 * (high - low) + 1e-5;
    vec3 offset = value - center;
    vec3 units = abs(offset / extent);
    float largest = max(units.x, max(units.y, units.z));
    return largest > 1. ? center + offset / largest : value;
}

void main() {
    ivec2 size = textureSize(sceneColor, 0);
    ivec2 p = ivec2(gl_FragCoord.xy);
    vec4 current = texelFetch(sceneColor, p, 0);
    // A reset frame shows the new frame alone, exactly as it would look without TAA.
    if (blend.z > .5) {
        pixel = current;
        return;
    }
    vec3 m1 = vec3(0.), m2 = vec3(0.), low = vec3(1e9), high = vec3(-1e9);
    vec2 pixels = vec2(size) * .5;
    // The fastest motion around the pixel, counting a coverage change as motion.
    float moving = 0.;
    float nearest = 2.;
    ivec2 closest = p;
    for (int y = -1; y <= 1; y++)
        for (int x = -1; x <= 1; x++) {
            ivec2 q = p + ivec2(x, y);
            vec3 c = neighbor(q, size);
            m1 += c;
            m2 += c * c;
            low = min(low, c);
            high = max(high, c);
            // Take the motion of the nearest surface around the pixel, so edges move with the object.
            vec4 m = texelFetch(motionVectors, clamp(q, ivec2(0), size - 1), 0);
            moving = max(moving, length(m.xy * pixels) * step(.75, m.w) + float(m.w > 0. && m.w < .75) * 4.);
            if (m.w > 0. && m.z < nearest) {
                nearest = m.z;
                closest = clamp(q, ivec2(0), size - 1);
            }
        }
    vec4 motion = texelFetch(motionVectors, closest, 0);
    vec2 uv = (vec2(p) + .5) / vec2(size);
    vec2 previous = uv - motion.xy * vec2(.5, rowDirection) * step(.75, motion.w);
    vec3 now = toWeighted(max(current.rgb, vec3(0.)));
    if (motion.w > 0. && motion.w < .75 || any(lessThan(previous, vec2(0.))) || any(greaterThan(previous, vec2(1.)))) {
        pixel = current;
        return;
    }
    // Clip to the variance box, limited to the actual range of the neighborhood.
    vec3 mean = m1 / 9., deviation = sqrt(max(m2 / 9. - mean * mean, vec3(0.)));
    low = max(low, mean - deviation * 1.25);
    high = min(high, mean + deviation * 1.25);
    vec3 raw = toYCoCg(toWeighted(history(previous, vec2(size))));
    vec3 past = clipToBox(raw, low, high);
    // A pixel in a still neighborhood keeps part of its unclipped history, so features thinner
    // than a pixel, which only some jitter offsets cover, do not vanish. A quarter pixel of motion
    // nearby clips fully, in this frame or around the history's place in the previous frame, so
    // the wall a moving box uncovers takes its own color at once. A surface up to 12 pixels away
    // that moved at least as far as its distance, in this frame or the previous one, may have
    // uncovered this pixel recently.
    ivec2 origin = ivec2(previous * vec2(size));
    for (int ring = 0; ring < 3; ring++) {
        float radius = 3. * float(1 << ring);
        for (int k = 0; k < 16; k++) {
            float angle = float(k) * .3926991;
            ivec2 offset = ivec2(round(vec2(cos(angle), sin(angle)) * radius));
            vec4 m = texelFetch(motionVectors, clamp(p + offset, ivec2(0), size - 1), 0);
            vec4 n = texelFetch(previousMotion, clamp(origin + offset, ivec2(0), size - 1), 0);
            if (m.w > .75 && length(m.xy * pixels) >= radius - 2.) moving = 1.;
            if (n.w > .75 && length(n.xy * pixels) >= radius - 2.) moving = 1.;
        }
    }
    for (int y = -1; y <= 1; y++)
        for (int x = -1; x <= 1; x++) {
            vec4 m = texelFetch(previousMotion, clamp(origin + ivec2(x, y), ivec2(0), size - 1), 0);
            moving = max(moving, length(m.xy * pixels) * step(.75, m.w) + float(m.w > 0. && m.w < .75) * 4.);
        }
    past = mix(raw, past, mix(STILL_CLIP, 1., clamp(moving * 4., 0., 1.)));
    vec3 result = mix(toYCoCg(now), past, blend.x);
    pixel = vec4(max(fromWeighted(fromYCoCg(result)), vec3(0.)), current.a);
}
`;
export const effectsFragment = `#version 300 es
#define WEB
// Post effects that run in exposed linear light before bloom and the tone curve: exposure
// metering and adaptation, depth of field and motion blur. WebGL builds this program from the
// same source with the post vertex stage of webgl.js. Every step counts pixels from the top left,
// so SDL (top row first) and WebGL (bottom row first) gather the same texels.
#ifdef WEB
precision highp float;
precision highp int;
precision highp sampler2D;
uniform highp sampler2D effectSource;
uniform highp sampler2D effectAux;
uniform highp sampler2D effectExtra;
uniform vec4 effectMode;
uniform vec4 effectData[3];
uniform vec4 effectTaps[48];
#else
layout(set = 2, binding = 0) uniform sampler2D effectSource;
layout(set = 2, binding = 1) uniform sampler2D effectAux;
layout(set = 2, binding = 2) uniform sampler2D effectExtra;
layout(set = 3, binding = 0, std140) uniform Effect {
    // Step, then step-specific values. See each step below and Mantis.Rendering.PostEffects.
    vec4 effectMode;
    vec4 effectData[3];
    // Depth of field taps: integer offset with Y down, then the tap's radius.
    vec4 effectTaps[48];
};
#endif
layout(location = 0) out vec4 pixel;

const vec3 LUMA = vec3(.2126, .7152, .0722);
#define METER_BLOCK 16
#define MIN_LOG -10.
#define MAX_LOG 14.
#define FOCUS_TAPS 48
#define BLUR_TILE 32
#define BLUR_TAPS 16

// This fragment in pixels from the top left of a target with this height.
ivec2 topDown(int height) {
    ivec2 p = ivec2(gl_FragCoord.xy);
#ifdef WEB
    p.y = height - 1 - p.y;
#endif
    return p;
}

// Read a texel counted from the top left. A macro, because WGSL cannot pass a combined sampler.
ivec2 fetchCoord(ivec2 p, ivec2 size) {
    p = clamp(p, ivec2(0), size - 1);
#ifdef WEB
    p.y = size.y - 1 - p.y;
#endif
    return p;
}
#define fetch(map, p) texelFetch(map, fetchCoord(p, textureSize(map, 0)), 0)

// Step 0: the mean log2 luminance of a 16 x 16 block of the world, and the block's share of
// covered pixels. The target is the world size divided by 16, rounded up.
vec4 meterBlock() {
    ivec2 size = textureSize(effectSource, 0);
    ivec2 block = topDown(int(effectMode.y)) * METER_BLOCK;
    float sum = 0., count = 0.;
    for (int y = 0; y < METER_BLOCK; y++)
        for (int x = 0; x < METER_BLOCK; x++) {
            ivec2 p = block + ivec2(x, y);
            if (p.x >= size.x || p.y >= size.y) continue;
            float l = dot(max(fetch(effectSource, p).rgb, vec3(0.)), LUMA);
            sum += clamp(log2(max(l, 1e-30)), MIN_LOG, MAX_LOG);
            count += 1.;
        }
    return vec4(count > 0. ? sum / count : 0., count / float(METER_BLOCK * METER_BLOCK), 0., 1.);
}

// Step 1, into a 1 x 1 target: average the blocks in effectAux, pick the exposure that maps the
// mean to middle gray and move the previous exposure in effectExtra toward it.
// effectData[0]: lowest and highest stops, light and dark adaptation per second.
// effectData[1]: time step in seconds, 1 to jump to the target.
vec4 adapt() {
    ivec2 blocks = textureSize(effectAux, 0);
    float sum = 0., weight = 0.;
    for (int y = 0; y < blocks.y; y++)
        for (int x = 0; x < blocks.x; x++) {
            vec4 m = texelFetch(effectAux, ivec2(x, y), 0);
            sum += m.x * m.y;
            weight += m.y;
        }
    float mean = sum / max(weight, 1e-6);
    vec4 range = effectData[0];
    float target = clamp(log2(.18) - mean, range.x, range.y);
    float previous = texelFetch(effectExtra, ivec2(0), 0).x;
    float adapted = target;
    if (effectData[1].y < .5) {
        float rate = target > previous ? range.w : range.z;
        adapted = previous + (target - previous) * (1. - exp(-effectData[1].x * rate));
    }
    return vec4(adapted, target, mean, 1.);
}

// View depth of a pixel from the camera depth prepass in effectAux. effectData[1] holds the
// reciprocal-depth row of the inverse view-projection. Background reads as infinitely far.
float viewDepth(ivec2 p, ivec2 size) {
    float d = fetch(effectAux, p).r;
    if (d >= 1.) return 1e30;
    vec2 ndc = vec2((float(p.x) + .5) / float(size.x) * 2. - 1., 1. - (float(p.y) + .5) / float(size.y) * 2.);
    float w = dot(effectData[1], vec4(ndc, d, 1.));
    return w > 0. ? 1. / w : 1e30;
}

// Circle of confusion in pixels. effectData[0]: focus distance, focus range, radius in pixels.
float confusion(float depth) {
    vec4 focus = effectData[0];
    if (depth >= 1e29) return focus.z;
    return focus.z * min(max(abs(depth - focus.x) - focus.y, 0.) / max(depth, 1e-4), 1.);
}

// Step 2: depth of field as a single gather over a Vogel disk (after Gustafsson's "Bokeh depth of
// field in a single pass"). A tap counts where its own blur reaches this pixel. Taps behind this
// pixel may not spread farther than twice its blur, so sharp foreground edges stay sharp.
vec4 focus() {
    ivec2 size = textureSize(effectSource, 0);
    ivec2 p = topDown(size.y);
    float depth = viewDepth(p, size), blur = confusion(depth);
    vec4 center = fetch(effectSource, p);
    vec3 color = center.rgb;
    float total = 1., soft = max(.5, effectData[0].z / 16.);
    for (int i = 0; i < FOCUS_TAPS; i++) {
        vec4 tap = effectTaps[i];
        ivec2 q = clamp(p + ivec2(tap.xy), ivec2(0), size - 1);
        float d = viewDepth(q, size), b = confusion(d);
        if (d > depth) b = min(b, 2. * blur);
        float m = smoothstep(tap.z - soft, tap.z + soft, b);
        color += mix(color / total, fetch(effectSource, q).rgb, m);
        total += 1.;
    }
    return vec4(color / total, center.a);
}

// Half of the blur streak of a pixel in pixels, Y down, from its motion vector. effectData[0]:
// shutter fraction, longest half streak in pixels. Pixels without history do not move.
vec2 streak(vec4 motion, ivec2 size) {
    if (motion.w < .75) return vec2(0.);
    vec2 v = motion.xy * vec2(.5 * float(size.x), -.5 * float(size.y)) * (.5 * effectData[0].x);
    float l = length(v);
    return l > effectData[0].y ? v * (effectData[0].y / l) : v;
}

// Step 3: the longest streak in each 32 x 32 tile of the motion vectors in effectAux.
vec4 blurTile() {
    ivec2 size = textureSize(effectAux, 0);
    ivec2 tile = topDown(int(effectMode.y)) * BLUR_TILE;
    vec2 best = vec2(0.);
    float longest = 0.;
    for (int y = 0; y < BLUR_TILE; y++)
        for (int x = 0; x < BLUR_TILE; x++) {
            ivec2 p = tile + ivec2(x, y);
            if (p.x >= size.x || p.y >= size.y) continue;
            vec2 v = streak(fetch(effectAux, p), size);
            float l = dot(v, v);
            if (l > longest) {
                longest = l;
                best = v;
            }
        }
    return vec4(best, 0., 1.);
}

float cone(float gap, float speed) { return clamp(1. - gap / speed, 0., 1.); }
float cylinder(float gap, float speed) { return 1. - smoothstep(.95 * speed, 1.05 * speed, gap); }

// Step 4: gather along the longest streak of the neighboring tiles in effectExtra (McGuire et al.,
// "A reconstruction filter for plausible motion blur"). Nearer taps smear over this pixel when their
// own streak reaches it. Farther taps show through where this pixel's streak uncovers them.
vec4 blurGather() {
    ivec2 size = textureSize(effectSource, 0);
    ivec2 p = topDown(size.y);
    ivec2 tile = p / BLUR_TILE;
    vec2 dominant = vec2(0.);
    for (int y = -1; y <= 1; y++)
        for (int x = -1; x <= 1; x++) {
            ivec2 t = tile + ivec2(x, y);
            if (any(lessThan(t, ivec2(0))) || any(greaterThanEqual(t, textureSize(effectExtra, 0)))) continue;
            vec2 v = fetch(effectExtra, t).xy;
            if (dot(v, v) > dot(dominant, dominant)) dominant = v;
        }
    vec4 center = fetch(effectSource, p);
    float reach = length(dominant);
    if (reach < .5) return center;
    vec4 motion = fetch(effectAux, p);
    float speed = max(length(streak(motion, size)), .5);
    float depth = motion.w > 0. ? motion.z : 1.;
    float total = 1. / speed;
    vec3 sum = center.rgb * total;
    for (int i = 0; i < BLUR_TAPS; i++) {
        float t = -1. + (2. * float(i) + 1.) / float(BLUR_TAPS);
        ivec2 q = clamp(p + ivec2(floor(dominant * t + .5)), ivec2(0), size - 1);
        vec4 m = fetch(effectAux, q);
        float s = max(length(streak(m, size)), .5);
        float d = m.w > 0. ? m.z : 1.;
        float gap = abs(t) * reach;
        float front = d < depth ? 1. : 0., back = d > depth ? 1. : 0.;
        float w = front * cone(gap, s) + back * cone(gap, speed)
            + cylinder(gap, s) * cylinder(gap, speed) * 2.;
        sum += fetch(effectSource, q).rgb * w;
        total += w;
    }
    return vec4(sum / total, center.a);
}

void main() {
    int mode = int(effectMode.x);
    if (mode == 0) pixel = meterBlock();
    else if (mode == 1) pixel = adapt();
    else if (mode == 2) pixel = focus();
    else if (mode == 3) pixel = blurTile();
    else pixel = blurGather();
}
`;
export const occlusionFragment = `#version 300 es
#define WEB
// Screen-space ambient occlusion. The first draw tests points in a hemisphere around each pixel
// of the camera depth prepass. The second averages a 4 x 4 block of the result, which removes the
// rotation pattern, and skips neighbors at a different distance, so edges stay sharp. The lit
// shaders multiply indirect light by the blurred value. WebGL builds this program from the same
// source with the post vertex stage of webgl.js.
#ifdef WEB
precision highp float;
precision highp int;
uniform highp sampler2D sceneDepth;
uniform highp sampler2D rawOcclusion;
uniform mat4 occlusionMatrices[2];
uniform vec4 occlusionData[2];
#else
layout(set = 2, binding = 0) uniform sampler2D sceneDepth;
layout(set = 2, binding = 1) uniform sampler2D rawOcclusion;
// Matches ReflectionBuffer.Occlusion: camera and inverse, radius, intensity, samples and mode, then the eye.
layout(set = 3, binding = 0, std140) uniform Occlusion {
    mat4 occlusionMatrices[2];
    vec4 occlusionData[2];
};
#endif
layout(location = 0) out vec4 pixel;

const float pi = 3.141592653589793;
// A hemisphere around +Z. Short offsets come first, so eight samples still cover the range.
const vec3 kernel[16] = vec3[16](
    vec3(0.0237, 0.0000, 0.1008),
    vec3(0.3022, 0.1104, 0.2110),
    vec3(-0.1743, -0.0308, 0.0631),
    vec3(-0.3897, -0.2258, 0.5282),
    vec3(0.0112, -0.1276, 0.0302),
    vec3(0.1683, -0.3597, 0.3440),
    vec3(-0.0634, 0.2358, 0.1204),
    vec3(-0.2552, 0.3630, 0.7727),
    vec3(-0.0672, 0.0615, 0.0686),
    vec3(-0.4108, 0.1696, 0.0797),
    vec3(0.1110, -0.0706, 0.1844),
    vec3(0.7099, -0.1561, 0.3070),
    vec3(0.0672, 0.0876, 0.1106),
    vec3(0.1740, 0.5548, 0.1715),
    vec3(-0.0586, -0.1128, 0.2991),
    vec3(-0.1116, -0.8615, 0.4953));

ivec2 size() { return textureSize(sceneDepth, 0); }

// Texture coordinates of a point in normalized device coordinates. SDL rows start at the top.
vec2 toUV(vec2 ndc) {
    vec2 uv = ndc * .5 + .5;
#ifndef WEB
    uv.y = 1. - uv.y;
#endif
    return uv;
}

vec3 positionAt(ivec2 p, float depth) {
    vec2 uv = (vec2(p) + .5) / vec2(size());
    vec2 ndc = uv * 2. - 1.;
#ifndef WEB
    ndc.y = -ndc.y;
#endif
    vec4 h = occlusionMatrices[1] * vec4(ndc, depth, 1.);
    return h.xyz / h.w;
}

float depthAt(ivec2 p) { return texelFetch(sceneDepth, clamp(p, ivec2(0), size() - 1), 0).r; }

// The neighbor in each direction with the smaller step keeps silhouettes from bending the normal.
vec3 reconstructNormal(ivec2 p, vec3 center, vec3 eye) {
    vec3 left = positionAt(p - ivec2(1, 0), depthAt(p - ivec2(1, 0)));
    vec3 right = positionAt(p + ivec2(1, 0), depthAt(p + ivec2(1, 0)));
    vec3 down = positionAt(p - ivec2(0, 1), depthAt(p - ivec2(0, 1)));
    vec3 up = positionAt(p + ivec2(0, 1), depthAt(p + ivec2(0, 1)));
    vec3 dx = distance(right, center) < distance(center, left) ? right - center : center - left;
    vec3 dy = distance(up, center) < distance(center, down) ? up - center : center - down;
    vec3 n = cross(dx, dy);
    float len = length(n);
    n = len > 1e-12 ? n / len : vec3(0., 1., 0.);
    return dot(n, eye - center) < 0. ? -n : n;
}

float trace(ivec2 p) {
    float depth = depthAt(p);
    if (depth >= 1.) return 1.;
    vec3 eye = occlusionData[1].xyz;
    vec3 center = positionAt(p, depth);
    vec3 n = reconstructNormal(p, center, eye);
    // Sixteen rotations in a 4 x 4 block. The blur pass averages exactly one block.
    float angle = float((p.x & 3) + 4 * (p.y & 3)) * (2. * pi / 16.);
    vec3 helper = abs(n.y) < .99 ? vec3(0., 1., 0.) : vec3(1., 0., 0.);
    vec3 t0 = normalize(cross(helper, n));
    vec3 b0 = cross(n, t0);
    vec3 t = t0 * cos(angle) + b0 * sin(angle);
    vec3 b = cross(n, t);
    float radius = occlusionData[0].x;
    int samples = int(occlusionData[0].z);
    float occluded = 0.;
    // Start just off the surface, so a flat floor never occludes itself.
    vec3 origin = center + n * (.02 * radius);
    float centerDistance = distance(eye, origin);
    for (int i = 0; i < 16; i++) {
        if (i >= samples) break;
        vec3 k = kernel[i];
        vec3 s = origin + (t * k.x + b * k.y + n * k.z) * radius;
        vec4 clip = occlusionMatrices[0] * vec4(s, 1.);
        if (clip.w <= 0.) continue;
        vec3 ndc = clip.xyz / clip.w;
        if (any(greaterThan(abs(ndc.xy), vec2(1.)))) continue;
        ivec2 q = ivec2(floor(toUV(ndc.xy) * vec2(size())));
        float d = depthAt(q);
        if (d >= 1.) continue;
        vec3 surface = positionAt(q, d);
        // The stored surface hides the sample from the eye. Distant occluders fade out.
        float hidden = distance(eye, s) - distance(eye, surface);
        if (hidden > .02 * radius) {
            float range = distance(surface, center);
            occluded += range <= radius ? 1. : clamp(2. - range / radius, 0., 1.);
        }
    }
    float ao = 1. - occluded / float(max(samples, 1));
    return clamp(1. - occlusionData[0].y * (1. - ao), 0., 1.);
}

float blur(ivec2 p) {
    float depth = depthAt(p);
    if (depth >= 1.) return 1.;
    vec3 eye = occlusionData[1].xyz;
    float reference = distance(eye, positionAt(p, depth));
    float sum = 0., weight = 0.;
    for (int y = -2; y < 2; y++)
        for (int x = -2; x < 2; x++) {
            ivec2 q = clamp(p + ivec2(x, y), ivec2(0), size() - 1);
            float d = depthAt(q);
            if (d >= 1.) continue;
            float range = distance(eye, positionAt(q, d));
            if (abs(range - reference) > .05 * reference + .02) continue;
            sum += texelFetch(rawOcclusion, q, 0).r;
            weight += 1.;
        }
    return weight > 0. ? sum / weight : texelFetch(rawOcclusion, p, 0).r;
}

void main() {
    ivec2 p = ivec2(gl_FragCoord.xy);
    float ao = occlusionData[0].w > .5 ? blur(p) : trace(p);
    pixel = vec4(ao, ao, ao, 1.);
}
`;
export const shadowVertex = litVertex.replace("#define WEB", "#define WEB\n#define SHADOW");
export const mappedVertex = litVertex.replace("#define WEB", "#define WEB\n#define MAPPED");
export const mappedFragment = litFragment.replace("#define WEB", "#define WEB\n#define MAPPED");
export const mappedMotionVertex = motionVertex.replace("#define WEB", "#define WEB\n#define MAPPED");
export const mappedMotionFragment = motionFragment.replace("#define WEB", "#define WEB\n#define MAPPED");
export const cutoutVertex = mappedVertex.replace("#define MAPPED", "#define MAPPED\n#define SHADOW");
export const cutoutFragment = mappedFragment.replace("#define MAPPED", "#define MAPPED\n#define SHADOW");
// Prepared surface functions follow this template. See docs/surface-shaders.md.
export const customVertex = litVertex.replace("#define WEB", "#define WEB\n#define CUSTOM");
export const customFragment = litFragment.replace("#define WEB", "#define WEB\n#define CUSTOM");
// A surface function on a mesh with SurfaceMaps starts from the sampled maps.
export const mappedCustomFragment = mappedFragment.replace("#define MAPPED", "#define MAPPED\n#define CUSTOM");
// Prepared screen functions follow this template. See docs/screen-shaders.md.
export const screenFragment = postFragment.replace("#define WEB", "#define WEB\n#define CUSTOM");
