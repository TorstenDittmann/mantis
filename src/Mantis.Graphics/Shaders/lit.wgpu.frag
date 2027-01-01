#version 450
#define VARY(n) layout(location=n)
#define SAMPLER(n) layout(set=2, binding=n)

#ifndef SHADOW
// The same binding as Camera in lit.vert. These values are constant across the
// draw, so the rasterizer need not carry them through every transformed vertex.
layout(set=1, binding=0, std140) uniform MantisDraw {
    mat4 drawViewProjection;
    mat4 drawLightProjection;
    vec4 camera;
    vec4 sun;
    vec4 drawFlash;
    vec4 fog;
    vec4 drawMaterial;
    vec4 baseFactor;
    vec4 emissionNormal;
    vec4 drawFactors;
    vec4 drawRegion;
    vec4 drawTransmission;
    vec4 pixelToNdc;
    // Light that passes through a thin surface relative to its base color, then how deep it reaches into a crown.
    vec4 drawThin;
    // Share of each color that travels under skin, and how far. Then hair: the light it passes on from behind,
    // the lean of its scales, how deep light reaches into it, and 1 or 2 for strands along V or along the normal.
    vec4 drawScatter;
    vec4 drawFiber;
    // The layers of the draw, for LocalLight.Layers, 1 for Batch.FirstPerson, and 1 without Batch.ReceiveSunShadow.
    vec4 drawLayers;
#ifdef IMPOSTOR
    vec4 impostorCenter;
    vec4 impostorShape;
    vec4 impostorTile;
    vec4 impostorSway;
#endif
};
vec4 surfaceMode;
vec4 metalRoughOcclusion;
#ifndef MAPPED
vec4 mapRegion;
#endif
#endif

#ifdef MAPPED
layout(set=2, binding=0) uniform texture2D baseMapTexture; layout(set=2, binding=1) uniform sampler baseMapSampler;
#define baseMap sampler2D(baseMapTexture, baseMapSampler)
VARY(0) in vec4 albedo;
VARY(1) in vec4 coord;
#ifdef SHADOW
VARY(11) flat in vec4 baseFactor;
#endif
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
layout(set=2, binding=0) uniform texture2D atlasTexture; layout(set=2, binding=1) uniform sampler atlasSampler;
#define atlas sampler2D(atlasTexture, atlasSampler)
#endif

#ifdef SHADOW
void main() { mappedBase(); }
#else
layout(set=2, binding=2) uniform texture2D shadowMapTexture; layout(set=2, binding=3) uniform sampler shadowMapSampler;
#define shadowMap sampler2D(shadowMapTexture, shadowMapSampler)
layout(set=2, binding=4) uniform texture2D localShadowMapTexture; layout(set=2, binding=5) uniform sampler localShadowMapSampler;
#define localShadowMap sampler2D(localShadowMapTexture, localShadowMapSampler)
layout(set=2, binding=6) uniform texture2D environmentMapTexture; layout(set=2, binding=7) uniform sampler environmentMapSampler;
#define environmentMap sampler2D(environmentMapTexture, environmentMapSampler)
// RGBA32F light records, cluster ranges and light indices. See LocalLightBuffer.
layout(set=2, binding=8) uniform texture2D localLightDataTexture; layout(set=2, binding=9) uniform sampler localLightDataSampler;
#define localLightData sampler2D(localLightDataTexture, localLightDataSampler)
#ifdef MAPPED
layout(set=2, binding=10) uniform texture2D normalMapTexture; layout(set=2, binding=11) uniform sampler normalMapSampler;
#define normalMap sampler2D(normalMapTexture, normalMapSampler)
layout(set=2, binding=12) uniform texture2D metalRoughMapTexture; layout(set=2, binding=13) uniform sampler metalRoughMapSampler;
#define metalRoughMap sampler2D(metalRoughMapTexture, metalRoughMapSampler)
layout(set=2, binding=14) uniform texture2D occlusionMapTexture; layout(set=2, binding=15) uniform sampler occlusionMapSampler;
#define occlusionMap sampler2D(occlusionMapTexture, occlusionMapSampler)
layout(set=2, binding=16) uniform texture2D emissiveMapTexture; layout(set=2, binding=17) uniform sampler emissiveMapSampler;
#define emissiveMap sampler2D(emissiveMapTexture, emissiveMapSampler)
// Camera depth of shadow casters for contact shadows. Follows the material maps.
layout(set=2, binding=18) uniform texture2D sceneDepthTexture; layout(set=2, binding=19) uniform sampler sceneDepthSampler;
#define sceneDepth sampler2D(sceneDepthTexture, sceneDepthSampler)
// Resolved copy of the opaque world for transmissive materials. A stand-in when absent.
layout(set=2, binding=20) uniform texture2D refractionColorTexture; layout(set=2, binding=21) uniform sampler refractionColorSampler;
#define refractionColor sampler2D(refractionColorTexture, refractionColorSampler)
// Blurred ambient occlusion, then the previous frame's world color and camera depth for
// screen-space reflections. Stand-ins when absent. ReflectionBuffer flags say what to read.
layout(set=2, binding=22) uniform texture2D ambientOcclusionTexture; layout(set=2, binding=23) uniform sampler ambientOcclusionSampler;
#define ambientOcclusion sampler2D(ambientOcclusionTexture, ambientOcclusionSampler)
layout(set=2, binding=24) uniform texture2D reflectionHistoryTexture; layout(set=2, binding=25) uniform sampler reflectionHistorySampler;
#define reflectionHistory sampler2D(reflectionHistoryTexture, reflectionHistorySampler)
layout(set=2, binding=26) uniform texture2D previousDepthTexture; layout(set=2, binding=27) uniform sampler previousDepthSampler;
#define previousDepth sampler2D(previousDepthTexture, previousDepthSampler)
#else
layout(set=2, binding=10) uniform texture2D sceneDepthTexture; layout(set=2, binding=11) uniform sampler sceneDepthSampler;
#define sceneDepth sampler2D(sceneDepthTexture, sceneDepthSampler)
layout(set=2, binding=12) uniform texture2D ambientOcclusionTexture; layout(set=2, binding=13) uniform sampler ambientOcclusionSampler;
#define ambientOcclusion sampler2D(ambientOcclusionTexture, ambientOcclusionSampler)
layout(set=2, binding=14) uniform texture2D reflectionHistoryTexture; layout(set=2, binding=15) uniform sampler reflectionHistorySampler;
#define reflectionHistory sampler2D(reflectionHistoryTexture, reflectionHistorySampler)
layout(set=2, binding=16) uniform texture2D previousDepthTexture; layout(set=2, binding=17) uniform sampler previousDepthSampler;
#define previousDepth sampler2D(previousDepthTexture, previousDepthSampler)
#ifdef IMPOSTOR
layout(set=2, binding=18) uniform texture2D impostorColorTexture; layout(set=2, binding=19) uniform sampler impostorColorSampler;
#define impostorColor sampler2D(impostorColorTexture, impostorColorSampler)
layout(set=2, binding=20) uniform texture2D impostorSurfaceTexture; layout(set=2, binding=21) uniform sampler impostorSurfaceSampler;
#define impostorSurface sampler2D(impostorSurfaceTexture, impostorSurfaceSampler)
layout(set=2, binding=22) uniform texture2D impostorMaterialTexture; layout(set=2, binding=23) uniform sampler impostorMaterialSampler;
#define impostorMaterial sampler2D(impostorMaterialTexture, impostorMaterialSampler)
#endif
#ifdef CUSTOM
// The opaque world copy, for surface and unlit functions that call sceneColor. A stand-in when absent.
// Slots 10 to 13 hold the material's own textures, which the prepared body declares.
layout(set=2, binding=18) uniform texture2D refractionColorTexture; layout(set=2, binding=19) uniform sampler refractionColorSampler;
#define refractionColor sampler2D(refractionColorTexture, refractionColorSampler)
#endif
#endif
#ifdef CUSTOM
// Two textures every material can read through names the project declares as globals.
layout(set=2, binding=28) uniform texture2D mantisGlobalTexture0Texture; layout(set=2, binding=29) uniform sampler mantisGlobalTexture0Sampler;
#define mantisGlobalTexture0 sampler2D(mantisGlobalTexture0Texture, mantisGlobalTexture0Sampler)
layout(set=2, binding=30) uniform texture2D mantisGlobalTexture1Texture; layout(set=2, binding=31) uniform sampler mantisGlobalTexture1Sampler;
#define mantisGlobalTexture1 sampler2D(mantisGlobalTexture1Texture, mantisGlobalTexture1Sampler)
#endif
// [0] light count and environment, [1] cluster grid and range start, [2] slice scale and index start.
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
    vec4 cloudMap;
    vec4 weatherData[22];
    // Matches ReflectionBuffer: this frame's camera and inverse, the previous frame's camera and
    // inverse, then reflection settings, history, probe header, pass flags and two vectors per probe.
    mat4 reflectionMatrices[4];
    vec4 reflectionData[12];
    // Matches BakedLight.Write: origin and size of the lightmap in the environment atlas, probe grid corner and
    // first probe row, probe spacing and chart table row, then probe counts and the environment's tile pitch.
    vec4 bakedLight[4];
    // Scene.SunLight with the specular antialiasing switch, then Scene.BakedLightTint.
    vec4 skyLight[2];
    // Scene.HazeAway, with what EnvironmentLighting.Reflections takes away, and Scene.HazeGlow.
    vec4 hazeColors[2];
    // Matches WeatherBuffer.Heights: first texel and slant of the rain and of the snow heights, then their spacing,
    // texels per side and which of the two are drawn.
    vec4 rainMap[3];
    // Matches SmokeShadowBuffer: the sun's smoke map as three rows that give column, row and depth in slices, then its
    // first column in localLightData, texels per side and whether the sun has one.
    vec4 smokeMap[4];
    // Matches WeatherBuffer.Snow: first texel, spacing and texels per side of the tracks in snow, then the snow renewed
    // so far, their first column in localLightData, the thickness of a full cover and whether there are tracks.
    vec4 snowTracks[2];
    // Matches LiveReflection.Write: the number of live reflections, then for each its center and blend, its extents and
    // intensity, and its first texel in the environment atlas, size and 1 for the mirror of a floor. The last three
    // turn a point into its place in the camera's picture.
    vec4 liveProbes[16];
};
#ifdef IMPOSTOR
// impostor.vert places a card, and impostor.glsl finds the mesh behind each of its pixels.
VARY(0) flat in vec3 instanceTint;
VARY(1) in vec3 cardWorld;
VARY(2) in vec3 swayed;
VARY(3) flat in vec4 turn0;
VARY(4) flat in vec4 turn1;
VARY(5) flat in vec4 turn2;
float impostorAt(out vec3 color, out vec3 normal, out vec4 material, out vec3 point);
vec4 albedo;
vec2 coord;
vec3 world, surfaceNormal;
vec4 bakedMaterial;
#else
#ifndef MAPPED
VARY(0) in vec4 albedo;
VARY(1) in vec2 coord;
#endif
VARY(2) in vec3 world;
VARY(3) in vec3 surfaceNormal;
#endif
#ifdef MAPPED
VARY(4) in vec3 shadowCoord;
#endif
#if defined(CUSTOM) || defined(MAPPED)
VARY(7) flat in vec4 pointSource;
#else
#define pointSource drawFlash
#endif
vec4 screenPosition;
#ifdef IMPOSTOR
#define lightmapCoord vec3(0., 0., -1.)
#else
// A position in a lightmap chart and the chart's number, or a negative number for none.
VARY(5) in vec3 lightmapCoord;
#endif
#ifdef CUSTOM
// The batch's second vec4 per instance, Batch.Data, or zero.
VARY(15) flat in vec4 surfaceData;
#endif
layout(location=0) out vec4 pixel;

#ifdef CUSTOM
// A prepared surface function follows this template. Parameters come from the
// material instance. The flash varying carries the raw instance color instead.
// mantisInputs says which scene inputs this pass provides: x the camera depth, y the opaque color.
// In z, vertex functions learn that the batch has data.
// mantisGlobals holds the values the game sets once per frame, named by the project's globals.
layout(set=3, binding=1, std140) uniform SurfaceParameters {
    vec4 surfaceParameters[4];
    vec4 mantisInputs;
    vec4 mantisGlobals[16];
};
struct SurfaceInput {
    vec3 position;
    vec3 normal;
    vec3 view;
    vec2 uv;
    vec2 uv1;
    vec4 color;
    vec4 instance;
    float time;
    vec2 screen;
    vec4 data;
};
struct Surface {
    vec3 baseColor;
    float alpha;
    vec3 normal;
    float metallic;
    float roughness;
    float occlusion;
    vec3 emissive;
    vec3 translucency;
    vec3 scatter;
    vec3 strand;
    float specular;
    float puddles;
    float snow;
    float wet;
    float clearCoat;
    float clearCoatRoughness;
};
#ifdef UNLIT
// An unlit function sets the color in linear light and its coverage. The engine applies exposure,
// optional haze and the material's blend. No sun, shadows, local lights, environment or weather.
struct Unlit {
    vec3 color;
    float alpha;
};
void unlit(inout Unlit u, SurfaceInput i);
#else
void surface(inout Surface s, SurfaceInput i);
#endif
#endif

// Feature switches. Each defaults to false, which keeps every runtime check. A host that knows a
// pipeline never draws with a feature sets its constant to true, and the code drops out. Software
// rasterizers such as SwiftShader and lavapipe pay for every branch they keep, taken or not.
// Read each constant on its own: naga does not translate operations on specialization constants.
#define FEATURE(id, name) layout(constant_id=id) const bool name = false;
FEATURE(0, NO_CASCADES)
FEATURE(1, NO_CONTACT_SHADOWS)
FEATURE(2, NO_CLOUD_SHADOWS)
FEATURE(3, NO_WEATHER)
FEATURE(4, NO_LOCAL_LIGHTS)
FEATURE(5, NO_SCREEN_REFLECTIONS)
FEATURE(6, NO_SCREEN_OCCLUSION)
FEATURE(7, NO_PROBES)
FEATURE(8, NO_TRANSMISSION)
FEATURE(9, NO_DEBUG_VIEWS)
FEATURE(10, NO_BAKED_LIGHT)
FEATURE(13, NO_SMOKE_SHADOWS)
FEATURE(14, NO_LIVE_REFLECTIONS)
FEATURE(15, NO_SPECULAR_ANTIALIASING)
FEATURE(17, NO_LAMP_PATTERNS)
// These follow the material instead of the pass.
FEATURE(11, NO_SCATTER)
FEATURE(12, NO_FIBER)
FEATURE(16, NO_CLEAR_COAT)

// Skin and hair let light in, so whatever stands a short way in front of them dims the light instead of blocking it.
// The distance after which about a third is left, in world units, or 0 for a surface that light does not enter.
float lightDepth = 0.;
bool entersSurface() {
    if (NO_SCATTER) {
        if (NO_FIBER) return false;
    }
    return lightDepth > 0.;
}
// Moves the point that shadows are tested at, clear of the surface's own curve.
vec3 shadowOffset = vec3(0.);
// A ball of gas asks for the smoke in front of it, not for its own: from the point to the middle of the ball along the
// view, then the ball's radius toward the light. Zero for other surfaces.
vec4 smokeBall = vec4(0.);
// What passes an occluder that stands this far in front of the point.
float pastOccluder(float gap) {
    return gap <= 0. ? 1. : exp(-gap / max(lightDepth, 1e-6));
}

// The camera's depth runs from 1 at the near plane to 0 at the far one, where the sky stays.
const float SKY_DEPTH = 0.;

// Surface.specular: the share of the white highlight that a surface which is not metal keeps.
#ifdef CUSTOM
float keptSpecular = 1.;
// Surface.puddles: the share of the standing water that weather puts here.
float keptPuddles = 1.;
// Surface.snow: the share of the snow cover that weather puts here.
float keptSnow = 1.;
// Surface.wet: the share of the wetness that weather puts here.
float keptWet = 1.;
#else
const float keptWet = 1.;
const float keptSpecular = 1.;
const float keptSnow = 1.;
#ifdef IMPOSTOR
// Leaves let water run off. Their average can look as level as the ground.
const float keptPuddles = 0.;
#else
const float keptPuddles = 1.;
#endif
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

// How far the receiver at depth z lies behind the stored depth of the sun map, whose range spans some world units.
float sunTap(float z, vec2 uv, float range) {
    float d = texture(shadowMap, uv).r;
    return entersSurface() ? pastOccluder((z - d) * range) : step(z, d);
}
float visibility(vec3 p) {
    vec2 edge = min(p.xy, 1.-p.xy);
    float fade = smoothstep(.0,.065,min(edge.x,edge.y));
    if (fade == 0. || p.z < 0. || p.z > 1.) return 1.;
    vec2 d = .78 / vec2(textureSize(shadowMap,0));
    // Four rotated depth tests and a central tap. The vertex offset follows the normal.
    float z = p.z - .00024;
    float range = 0.;
    range = 1. / max(length(vec3(drawLightProjection[0].z, drawLightProjection[1].z, drawLightProjection[2].z)), 1e-6);
    float v = sunTap(z, p.xy, range);
    vec2 a = d*vec2(.53,1.23), b = d*vec2(1.23,-.53);
    v += sunTap(z, p.xy + a, range) + sunTap(z, p.xy - a, range);
    v += sunTap(z, p.xy + b, range) + sunTap(z, p.xy - b, range);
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
    uv.y = 1. - uv.y;
    ux.y = -ux.y;
    uy.y = -uy.y;
    float det = ux.x * uy.y - ux.y * uy.x;
    vec2 slope = abs(det) > 1e-14 ? vec2(ex.z * uy.y - ey.z * ux.y, ey.z * ux.x - ex.z * uy.x) / det : vec2(0.);
    // Limit the plane to four filter radii of depth in world units at grazing angles.
    float limit = 4. * radius * texel * size / cascadeDepths[i];
    float z = c.z - .6 * texel / cascadeDepths[i] - min(length(slope) / size, limit);
    vec2 lo = vec2(.5 / size), hi = vec2(1.) - lo;
    // Each comparison is independent. Constant indices keep the Poisson
    // disk out of dynamically indexed private storage on the GPU.
    float v = 0.;
    bool lightEnters = entersSurface();
#define SUN_TAP(K) { \
    vec2 offset = poisson[K] * radius; \
    vec2 q = clamp(uv + offset, lo, hi); \
    float plane = z + clamp(dot(slope, offset), -limit, limit); \
    float d = textureLod(shadowMap, vec2((float(i) + q.x) / count, q.y), 0.).r; \
    v += lightEnters ? pastOccluder((plane - d) * cascadeDepths[i]) : step(plane, d); \
}
    SUN_TAP(0) SUN_TAP(1) SUN_TAP(2) SUN_TAP(3)
    SUN_TAP(4) SUN_TAP(5) SUN_TAP(6) SUN_TAP(7)
    SUN_TAP(8) SUN_TAP(9) SUN_TAP(10) SUN_TAP(11)
#undef SUN_TAP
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
float contactShadow(vec3 p, vec3 n, vec3 l, vec3 dpdx, vec3 dpdy, vec2 depthSlope) {
    float reach = cascadeSettings.z;
    // Leaves and cloth this close to a translucent surface let the light pass, on either side of it. Overlapping leaf cards
    // would otherwise draw black edges on each other.
    if (drawThin.w >= reach) return 1.;
    // Batch.FirstPerson draws hold their own depth, and the world behind them does not touch them.
    if (NO_CONTACT_SHADOWS || reach <= 0. || drawLayers.y > .5 || dot(n, l) <= 0.) return 1.;
    // A short ray can stay inside the receiver's own depth texel for every tap.
    // Fade by projected length so that only resolvable contacts supplement the sun map.
    vec2 size = vec2(textureSize(sceneDepth, 0));
    vec4 origin = cameraViewProjection * vec4(p, 1.);
    vec4 delta = cameraViewProjection * vec4(l * reach, 0.);
    vec4 end = origin + delta;
    if (origin.w <= 0. || end.w <= 0.) return 1.;
    vec2 screen = origin.xy / origin.w;
    float pixels = length((end.xy / end.w - screen) * (.5 * size));
    if (pixels <= 1.) return 1.;
    float weight = smoothstep(1., 4., pixels);
    // Depth belongs to the sampled pixel centre. Comparing it at the continuous
    // ray coordinate makes a tilted receiver look like its own occluder.
    vec3 plane = cross(dpdx, dpdy);
    float area = dot(plane, plane);
    plane = area > 1e-20 ? plane * inversesqrt(area) : n;
    if (dot(plane, l) < 0.) plane = -plane;
    // The depth prepass and the colour pass can rasterize clipped triangles
    // at slightly different precision. Ignore relief smaller than a tenth of a pixel.
    float clearance = max(.01 * reach, .1 * min(length(dpdx), length(dpdy)));
    vec4 start = origin + cameraViewProjection * vec4(plane * (.02 * reach), 0.);
    for (int k = 1; k <= 8; k++) {
        float t = float(k) / 8.;
        if (t * reach <= drawThin.w) continue;
        vec4 clip = start + delta * t;
        if (clip.w <= 0.) break;
        vec3 ndc = clip.xyz / clip.w;
        if (any(greaterThan(abs(ndc.xy), vec2(1.))) || ndc.z < 0. || ndc.z > 1.) break;
        vec2 uv = (floor(clamp((ndc.xy * .5 + .5) * size, vec2(0.), size - 1.)) + .5) / size;
        vec2 center = uv * 2. - 1.;
        uv.y = 1. - uv.y;
        float d = textureLod(sceneDepth, uv, 0.).r;
        if (d <= ndc.z) continue;
        // The hands of a first-person view hang before the world and do not touch it. neardepth.frag.wgsl marks their depth.
        if (drawLayers.w > .5 && (floatBitsToUint(d) & 1u) != 0u) continue;
        // Rasterized depth is affine over a triangle even after clipping. Reject
        // its own samples before unprojection can magnify depth rounding errors.
        vec2 offset = uv * size - gl_FragCoord.xy;
        float expected = gl_FragCoord.z + dot(depthSlope, offset);
        if (abs(d - expected) <= (1.e-7 + 2.e-6 * gl_FragCoord.z) * (1. + abs(offset.x) + abs(offset.y))) continue;
        vec4 hit = cameraInverse * vec4(center, d, 1.);
        hit.xyz /= hit.w;
        if (dot(hit.xyz - p, plane) <= clearance) continue;
        // Accept occluders in front of the ray by less than the ray's length.
        vec3 q = p + (plane * .02 + l * t) * reach;
        float gap = distance(camera.xyz, q) - distance(camera.xyz, hit.xyz);
        if (gap > .01 * reach && gap < reach) return mix(1., float(k - 1) / 8., weight);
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
    uv.y = 1. - uv.y;
    float d = textureLod(sceneDepth, uv, 0.).r;
    if (d <= SKY_DEPTH) return 1.;
    vec4 hit = cameraInverse * vec4(ndc, d, 1.);
    hit.xyz /= hit.w;
    // Both points lie on this pixel's view ray, perspective or orthographic.
    vec3 behind = hit.xyz - world;
    float gap = dot(behind, world - camera.xyz) > 0. ? length(behind) : 0.;
    return smoothstep(0., reach, gap);
}

// Shared with fog.frag: the sun's light that passes the clouds on its way to a point. clouds.frag sums the optical depth
// along the light above four heights of the layer. The map lies on the base of the layer, beside the light records.
// The layer holds its base, its thickness and the corner of the map, and the map its texels per unit, its first
// column, the light that passes beyond its edge and the strength of the shadow.
float cloudShadow(vec3 p, vec3 l, vec4 layer, vec4 map) {
    if (NO_CLOUD_SHADOWS || layer.y <= 0. || map.w <= 0. || l.y <= .01) return 1.;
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

vec3 unitOr(vec3 v, vec3 fallback) {
    float length2 = dot(v, v);
    return length2 > 1e-20 ? v * inversesqrt(length2) : fallback;
}

vec4 lightTexel(int index) {
    return texelFetch(localLightData, ivec2(index & 255, index >> 8), 0);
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

// Take the derivatives before any alpha test discards a pixel of the quad. Light that passes through leaves
// starts a distance closer to the sun, so that the front of a crown does not shade its whole back.
float sunVisibility(vec3 n, vec3 dpdx, vec3 dpdy, vec2 depthSlope, float through) {
    // Zero without a sun, where clouds cast no shadow.
    vec3 l = unitOr(sun.xyz, vec3(0.));
    float clouds = cloudShadow(world, l, cloudLayer, cloudMap);
    clouds *= smokeSun(world + smokeBall.xyz + smokeBall.w * l);
    if (drawLayers.z > .5) return clouds;
    if (NO_CASCADES || cascadeView.w < .5) {
#ifndef MAPPED
        // Only a single sun map uses this projection. Mapped vertices keep their
        // per-vertex normal flip for two-sided bias.
        vec3 shadowCoord = (drawLightProjection * vec4(world + surfaceNormal * .022, 1.)).xyz;
        shadowCoord.xy = shadowCoord.xy * vec2(.5, -.5) + .5;
#endif
        // The vertex offset in shadowCoord can be wider than a face or a lock of hair, so start from the point itself.
        if (entersSurface())
            return visibility((drawLightProjection * vec4(world + shadowOffset, 1.)).xyz * vec3(.5, -.5, 1.) + vec3(.5, .5, 0.)) * clouds;
        if (through > 0.) return visibility(shadowCoord + (drawLightProjection * vec4(l * through, 0.)).xyz * vec3(.5, -.5, 1.)) * clouds;
        return visibility(shadowCoord) * clouds;
    }
    // Bias toward the sun on either side of a thin double-sided surface.
    vec3 b = dot(n, l) < 0. ? -n : n;
    // Occluders dim light by their distance here, which contact shadows do not know.
    bool lightEnters = entersSurface();
    if (lightEnters) return cascadedVisibility(world + shadowOffset, l, dpdx, dpdy) * clouds;
    if (through > 0.) return cascadedVisibility(world + l * through, b, dpdx, dpdy) * clouds;
#ifdef IMPOSTOR
    // The camera depth holds the card instead of the leaves, so it says nothing about contact.
    return cascadedVisibility(world, b, dpdx, dpdy) * clouds;
#endif
    // Nothing can darken a pixel that the map already shades completely, so it need not march.
    float mapped = cascadedVisibility(world, b, dpdx, dpdy);
    return mapped > 0. ? mapped * contactShadow(world, b, l, dpdx, dpdy, depthSlope) * clouds : 0.;
}

// Weather, shared with fog.frag: open wetness, puddles, open snow and rain; sheltered wetness,
// sheltered snow, lightning and shelter count; wind, falling snow and puddle size; flash color and
// fall speed; the corners of each shelter box; then drop color and ripples, drawn streaks and flakes.
#define WEATHER_OPEN weatherData[0]
#define WEATHER_COVER weatherData[1]
#define WEATHER_WIND weatherData[2]
#define WEATHER_FLASH weatherData[3]
#define WEATHER_RIPPLES weatherData[20].w
#define WEATHER_MAP rainMap[2]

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

// Tracks in lying snow at a point: how the pressed depth changes along x and z, in full covers per world unit, and the
// depth from 0 to 1. See Mantis.Rendering.SnowTracks. Each texel holds the renewed snow at which its track is gone and
// the height of its ground, two texels side by side in one of localLightData. Nine of them give smooth walls.
vec3 snowTrack(vec3 p) {
    float side = snowTracks[0].w;
    vec2 at = p.xz / snowTracks[0].z, inside = at - snowTracks[0].xy;
    vec2 border = min(inside, side - inside);
    if (min(border.x, border.y) < 2.) return vec3(0.);
    vec2 center = floor(at), f = at - center;
    // Quadratic B-spline weights and their slopes.
    vec3 wx = vec3(.5 * (1. - f.x) * (1. - f.x), .5 + f.x - f.x * f.x, .5 * f.x * f.x);
    vec3 wz = vec3(.5 * (1. - f.y) * (1. - f.y), .5 + f.y - f.y * f.y, .5 * f.y * f.y);
    vec3 dx = vec3(f.x - 1., 1. - 2. * f.x, f.x), dz = vec3(f.y - 1., 1. - 2. * f.y, f.y);
    ivec2 first = ivec2(center) - 1;
    vec3 track = vec3(0.);
    for (int z = 0; z < 3; z++)
        for (int x = 0; x < 3; x++) {
            ivec2 texel = first + ivec2(x, z) & int(side) - 1;
            vec4 pair = texelFetch(localLightData, ivec2(int(snowTracks[1].y) + (texel.x >> 1), texel.y), 0);
            vec2 level = (texel.x & 1) == 0 ? pair.xy : pair.zw;
            if (abs(level.y - p.y) > .6) continue;
            track += max(level.x - snowTracks[1].x, 0.) * vec3(dx[x] * wz[z], wx[x] * dz[z], wx[x] * wz[z]);
        }
    track.xy /= snowTracks[0].z;
    return track * smoothstep(2., .1 * side, min(border.x, border.y));
}

// Share of this pixel under snow, which light does not pass through.
float snowCover = 0.;

// Wet surfaces darken porous bases, gain gloss and pool into puddles on flat ground. Snow
// settles on upward faces. Lightning arrives as a flash of light from the sky.
void applyWeather(inout vec3 base, inout float metallic, inout float roughness, inout float ao, inout vec3 n,
                  vec3 geometric) {
    float boxes = shelterCover(world), cover = boxes;
    // Only water asks what keeps the rain off.
    if (WEATHER_OPEN.x + WEATHER_COVER.x + WEATHER_OPEN.y + WEATHER_RIPPLES > 0.)
        cover = max(boxes, mapCover(world, geometric, 0));
    float wet = mix(WEATHER_OPEN.x, WEATHER_COVER.x, cover) * keptWet;
    float up = clamp(geometric.y, 0., 1.);
#ifdef IMPOSTOR
    // The average of many leaves faces up less than the leaves that catch the snow.
    float level = smoothstep(.1, .7, up);
#else
    float level = smoothstep(.35, .8, up);
#endif
    // Scales the tracks too, so they leave no dents where no snow lies.
    level *= keptSnow;
    float snow = 0.;
    // Walls hold none, so they look nothing up.
    if (level > 0. && WEATHER_OPEN.z + WEATHER_COVER.y > 0.)
        snow = mix(WEATHER_OPEN.z, WEATHER_COVER.y, max(boxes, mapCover(world, geometric, 1)));
    float puddles = keptPuddles > 0. ? WEATHER_OPEN.y * (1. - cover) : 0.;
    float rings = WEATHER_RIPPLES * (1. - cover);
    // Dry walls and ground below a roof need no pattern.
    if (max(max(wet, snow), puddles) <= 0.) return;
    vec2 xz = world.xz / max(WEATHER_WIND.w, .001);
    float pattern = .62 * noise2(xz) + .26 * noise2(xz * 2.7 + 3.1) + .12 * noise2(xz * 7.3 + 1.7);
    if (wet > 0.) {
        // Walls collect less water than the ground. Porous dielectrics darken, all surfaces gloss.
        float w = wet * (.45 + .55 * up) * (.85 + .3 * pattern);
        w = clamp(w, 0., 1.);
        base *= 1. - .5 * w * (1. - metallic);
        roughness = mix(roughness, min(roughness, .12), w);
#ifdef CUSTOM
        // Water on a dull surface shines all the same.
        keptSpecular = mix(keptSpecular, 1., w);
#endif
    }
    if (puddles > 0. && up > .9) {
        // Fill the lowest parts of the noise first. The edge stays soft so puddles grow smoothly.
        float water = smoothstep(1. - puddles - .04, 1. - puddles + .04, 1. - pattern) * smoothstep(.9, .97, up) * keptPuddles;
        base *= 1. - .35 * water * (1. - metallic);
        metallic = mix(metallic, 0., water);
        roughness = mix(roughness, .02, water);
#ifdef CUSTOM
        keptSpecular = mix(keptSpecular, 1., water);
#endif
        ao = mix(ao, 1., water);
        vec2 slope = rings > 0. ? rings * ripples(world.xz, camera.w) : vec2(0.);
        n = normalize(mix(n, normalize(vec3(-slope.x, 1., -slope.y)), water));
    }
    if (snow > 0.) {
        vec3 track = snowTracks[1].w > .5 ? snowTrack(world) : vec3(0.);
        float thickness = snow * snowTracks[1].z;
        // A deep track shows the ground. A shallower one leaves pressed snow.
        snow *= 1. - smoothstep(.75, 1., track.z);
        float lying = level * smoothstep(1. - snow - .1, 1. - snow + .1, 1. - .5 * pattern
            - .5 * noise2(world.xz * 9.1)) * keptSnow;
        snowCover = lying;
        base = mix(base, vec3(.88, .9, .93) * (1. - .2 * track.z), lying);
        metallic = mix(metallic, 0., lying);
        roughness = mix(roughness, .7, lying);
#ifdef CUSTOM
        keptSpecular = mix(keptSpecular, 1., lying);
#endif
        ao = mix(ao, 1., lying) * (1. - .45 * track.z * level);
        n = normalize(mix(n, geometric, lying) + level * thickness * vec3(track.x, 0., track.y));
    }
}

// Lightning lights everything from the sky, more on upward faces. Shelters block most of it.
vec3 lightningLight(vec3 base, float metallic, float ao, vec3 n) {
    float flash = WEATHER_COVER.z;
    if (NO_WEATHER || flash <= 0.) return vec3(0.);
    float cover = max(shelterCover(world), mapCover(world, unitOr(surfaceNormal, vec3(0., 1., 0.)), 0));
    float open = 1. - .75 * cover;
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

#ifdef CUSTOM
// This pixel's position on the screen, from 0 to 1, counted from the top left.
vec2 mantisScreen() {
    vec2 uv = screenPosition.xy / screenPosition.z * .5 + .5;
    uv.y = 1. - uv.y;
    return uv;
}

// The camera position in world space.
vec3 cameraPosition() { return camera.xyz; }

// How much of the rain, or of the snow, something above keeps off a point in the air: 0 in the open, 1 below cover.
// Reads the scene's RainMap and shelters like the engine's own drops, for functions that draw their own.
float rainShelter(vec3 p) { return max(shelterCover(p), mapCover(p, vec3(0., 1., 0.), 0)); }
float snowShelter(vec3 p) { return max(shelterCover(p), mapCover(p, vec3(0., 1., 0.), 1)); }

// Distance from the camera to the nearest opaque surface at a screen position, or 1e9 for the sky and
// when this pass has no camera depth. Compare with distance(i.position, cameraPosition()) for soft intersections.
float sceneDistance(vec2 uv) {
    if (mantisInputs.x < .5) return 1e9;
    float d = textureLod(sceneDepth, clamp(uv, 0., 1.), 0.).r;
    if (d <= SKY_DEPTH) return 1e9;
    vec2 ndc = vec2(uv.x * 2. - 1., 1. - uv.y * 2.);
    vec4 hit = cameraInverse * vec4(ndc, d, 1.);
    return distance(hit.xyz / hit.w, camera.xyz);
}

// The opaque world at a screen position in linear light, before exposure, or black when this pass has
// no copy. Writing it back from an unlit function reproduces the pixel.
vec3 sceneColor(vec2 uv) {
    if (mantisInputs.y < .5) return vec3(0.);
    vec2 size = vec2(textureSize(refractionColor, 0));
    vec3 c = textureLod(refractionColor, clamp(uv, .5 / size, 1. - .5 / size), 0.).rgb;
    return (surfaceMode.y > .5 ? c : srgbToLinear(c)) / max(sun.w, 1e-6);
}
#endif

// A shadowed point light owns one row of the atlas, a spotlight one tile. Point lights use +X, -X, +Y, -Y, +Z, -Z.
int pointFace(vec3 ray) {
    vec3 a = abs(ray);
    if (a.x >= a.y && a.x >= a.z) return ray.x >= 0. ? 0 : 1;
    if (a.y >= a.z) return ray.y >= 0. ? 2 : 3;
    return ray.z >= 0. ? 4 : 5;
}

// The projection of one tile of the shadow atlas. The matrices follow the light records.
mat4 localShadowMatrix(int tile) {
    int at = 4 * int(localLights[0].x) + 4 * tile;
    return mat4(lightTexel(at), lightTexel(at + 1), lightTexel(at + 2), lightTexel(at + 3));
}

// The setting holds the slot plus one and, as its fraction, how much of the shadow has faded away. Slot n starts
// in row n % rows and column n / rows, so a slot below the row count begins a row. See LocalShadowSlots.
float localVisibility(float setting, bool spot, vec3 position, vec3 l, float distanceToLight, float shadowSpread) {
    vec2 size = vec2(textureSize(localShadowMap, 0));
    vec2 tile = vec2(size.x / 6.);
    int slot = int(setting) - 1, rows = int(size.y / tile.y + .5);
    // Bias in world units proportional to a projected texel. A constant depth
    // offset can detach shadows far from the light under perspective projection.
    float footprint = 2. * distanceToLight / tile.x;
    footprint *= shadowSpread;
    vec3 normal = unitOr(surfaceNormal, vec3(0., 1., 0.));
    float nl = dot(normal, l);
    if (nl < 0.) normal = -normal;
    // A floor that faces the lamp can still be tilted against the map. The coarse texels of a wide cone show that.
    float towardLight = shadowSpread > 1. ? .5 : .125;
    vec3 receiver = world + shadowOffset + footprint * (normal * sqrt(max(0., 1. - nl * nl)) + towardLight * l);
    int face = spot ? 0 : pointFace(receiver - position);
    ivec2 cell = ivec2(slot / rows + face, slot % rows);
    vec4 clip = localShadowMatrix(6 * cell.y + cell.x) * vec4(receiver, 1.);
    if (clip.w <= 0.) return 1.;
    vec3 p = clip.xyz / clip.w;
    if (p.z < 0. || p.z > 1. || any(greaterThan(abs(p.xy), vec2(1.00001)))) return 1.;
    vec2 uv = .5 * p.xy + .5;
    uv.y = 1. - uv.y;
    // Bilinear PCF on four nearest depth taps. Clamp each tap to this face
    // before adding the tile origin so adjacent lights cannot leak across edges.
    vec2 texel = uv * tile - .5;
    vec2 first = floor(texel) + .5;
    vec2 origin = tile * vec2(cell);
    vec2 lo = (origin + clamp(first, vec2(.5), tile - .5)) / size;
    vec2 hi = (origin + clamp(first + 1., vec2(.5), tile - .5)) / size;
    vec2 f = fract(texel);
    float z = p.z - .0000005;
    vec4 storedDepth = vec4(textureLod(localShadowMap, lo, 0.).r, textureLod(localShadowMap, vec2(hi.x, lo.y), 0.).r,
        textureLod(localShadowMap, vec2(lo.x, hi.y), 0.).r, textureLod(localShadowMap, hi, 0.).r);
    bool lightEnters = entersSurface();
    float a, b, c, d;
    if (lightEnters) {
        // Depth is near * far / range - far over w in a perspective map, so w follows from any stored depth.
        mat4 m = localShadowMatrix(6 * cell.y + cell.x);
        vec3 alongZ = vec3(m[0].z, m[1].z, m[2].z), alongW = vec3(m[0].w, m[1].w, m[2].w);
        float slope = dot(alongZ, alongW) / dot(alongW, alongW), start = m[3].z - slope * m[3].w;
        vec4 gap = clip.w - start / min(storedDepth - slope, vec4(-1e-9));
        a = pastOccluder(gap.x);
        b = pastOccluder(gap.y);
        c = pastOccluder(gap.z);
        d = pastOccluder(gap.w);
    } else {
        a = step(z, storedDepth.x);
        b = step(z, storedDepth.y);
        c = step(z, storedDepth.z);
        d = step(z, storedDepth.w);
    }
    return mix(mix(mix(a, b, f.x), mix(c, d, f.x), f.y), 1., fract(setting));
}

// Area lights. The light over a rectangle that arrives at a point, summed along its edges as the solid angle times the
// mean direction. The rectangle is areaCenter away, and its half sides are areaSide and areaRise.
vec3 areaEdge(vec3 a, vec3 b) {
    vec3 areaPerp = cross(a, b);
    float areaSine = length(areaPerp);
    return areaPerp * (areaSine > 1e-4 ? atan(areaSine, dot(a, b)) / areaSine : 1.);
}
vec3 areaIrradiance(vec3 areaCenter, vec3 areaSide, vec3 areaRise) {
    vec3 a = normalize(areaCenter - areaSide - areaRise), b = normalize(areaCenter + areaSide - areaRise);
    vec3 c = normalize(areaCenter + areaSide + areaRise), d = normalize(areaCenter - areaSide + areaRise);
    vec3 total = .5 * (areaEdge(a, b) + areaEdge(b, c) + areaEdge(c, d) + areaEdge(d, a));
    return dot(total, areaCenter) < 0. ? -total : total;
}

// The cosine that a surface receives from a light of the given share of the hemisphere around a direction, with the part
// below the horizon left out. This is the exact cosine for a sphere (Lagarde and de Rousiers 2014), and equal to the
// upright one while the whole sphere stands above the horizon.
float areaAboveHorizon(float upright, float areaShare) {
    areaShare = clamp(areaShare, 1e-6, .9999);
    if (upright * upright > areaShare) return max(upright, 0.);
    float areaSlope = sqrt(max(1. - upright * upright, 1e-6)), areaCot = sqrt(1. / areaShare - 1.);
    float areaCut = clamp(-areaCot * upright / areaSlope, -1., 1.), areaChord = areaSlope * sqrt(1. - areaCut * areaCut);
    float areaSum = (upright * acos(areaCut) - areaCot * areaChord) * areaShare + atan(areaChord, areaCot);
    return max(0., areaSum / (3.141592653589793 * areaShare));
}

// The highlight of an area light, for directBrdf's scale and a source of solidAngle. The lobe around the mirrored view
// is a cosine lobe that is squeezed to the width of the GGX one, 2 a across the plane of view and 2 a cos in it. The
// corners stretched by the same amount then show how much of the lobe the rectangle fills (Heitz et al. 2016 fit
// this transform for a table). The ratio of the two lobes at the point nearest to the mirrored view corrects the rest.
// A mirror shows the light at its own brightness, and a small light looks like a point. Rough surfaces have no such lobe
// and take the light at that nearest point.
vec3 areaHighlight(vec3 base, float metallic, float roughness, float highlight, vec3 n, vec3 v, vec3 areaCenter,
    vec3 areaSide, vec3 areaRise, vec3 areaFacing, float solidAngle) {
    vec3 areaMirror = reflect(-v, n);
    float slant = dot(areaMirror, areaFacing), areaAhead = dot(areaCenter, areaFacing);
    // A ray that misses the plane ends far away on it.
    float reach = slant < -1e-4 ? areaAhead / slant : 1e4 * length(areaCenter);
    vec3 areaPoint = areaMirror * reach - areaCenter;
    vec3 nearest = areaCenter + areaSide * clamp(dot(areaPoint, areaSide) / dot(areaSide, areaSide), -1., 1.)
        + areaRise * clamp(dot(areaPoint, areaRise) / dot(areaRise, areaRise), -1., 1.);
    vec3 l = normalize(nearest), h = unitOr(v + l, n);
    float nl = clamp(dot(n, l), 0., 1.), nv = clamp(dot(n, v), 0., 1.);
    float nh = clamp(dot(n, h), 0., 1.), vh = clamp(dot(v, h), 0., 1.);
    float a2 = roughness * roughness * roughness * roughness;
    float f = (1. - nh * nh) + a2 * nh * nh;
    float smith = nl * sqrt(nv * nv * (1. - a2) + a2) + nv * sqrt(nl * nl * (1. - a2) + a2);
    if (smith <= 0.) return vec3(0.);
    float areaLobe = a2 / (3.141592653589793 * f * f) * (.5 / smith) * nl;
    float areaFilled = 1. - exp(-min(areaLobe * solidAngle, 50.)), areaRough = smoothstep(.65, .9, roughness);
    if (areaRough < 1.) {
        vec3 areaAcross = unitOr(cross(v, n), abs(n.x) < .9 ? normalize(cross(n, vec3(1., 0., 0.))) : normalize(cross(n, vec3(0., 1., 0.))));
        float areaWide = 2. * roughness * roughness, areaNarrow = areaWide * max(nv, .05);
        // Rows are the axes of the lobe.
        mat3 areaSqueeze = transpose(mat3(areaAcross / areaWide, cross(areaAcross, areaMirror) / areaNarrow, areaMirror));
        vec3 areaGathered = areaIrradiance(areaSqueeze * areaCenter, areaSqueeze * areaSide, areaSqueeze * areaRise);
        float areaShare = length(areaGathered);
        vec3 areaToward = areaSqueeze * l;
        float areaSpread = dot(areaToward, areaToward);
        float areaDensity = max(areaToward.z, 0.) / (3.141592653589793 * areaWide * areaNarrow * areaSpread * areaSpread);
        float areaInLobe = areaShare > 1e-9 ? areaShare / 3.141592653589793 * areaAboveHorizon(areaGathered.z / areaShare, areaShare / 3.141592653589793)
            * min(areaLobe / max(areaDensity, 1e-9), 1.5) : 0.;
        areaFilled = mix(areaInLobe, areaFilled, areaRough);
    }
    float schlick = pow(1. - vh, 5.);
    vec3 areaFresnel = mix(vec3(keptSpecular * (.04 + .96 * schlick)), mix(base, vec3(1.), schlick), metallic);
    return areaFresnel * (highlight * areaFilled * 3.141592653589793 / max(solidAngle, 1e-9));
}

// Debug captures replace the shaded color with one channel. Values match Mantis.Rendering.DebugView.
// Mapped programs carry the view and draw index above the material flags. See docs/render-debug.md.
const int DEBUG_ALBEDO = 1, DEBUG_NORMALS = 2, DEBUG_ROUGHNESS = 3, DEBUG_DEPTH = 4, DEBUG_IDS = 5,
    DEBUG_DIRECT = 6, DEBUG_INDIRECT = 7, DEBUG_REFLECTIONS = 8, DEBUG_SHADOWS = 9, DEBUG_PROBES = 12;
int debugView() {
    if (NO_DEBUG_VIEWS) return 0;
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

vec4 bakedTexel(int x, int y);

// The light of the nearest probe alone, as it falls on a white surface. Magenta marks a probe inside a wall.
vec3 nearestProbe(vec3 n) {
    ivec3 count = ivec3(bakedLight[3].xyz);
    if (NO_BAKED_LIGHT || bakedLight[0].z < .5 || count.x < 1) return vec3(0.);
    vec3 cell = (world - bakedLight[1].xyz) / bakedLight[2].xyz, last = vec3(count - 1);
    vec3 beyond = max(-cell, cell - last);
    if (max(beyond.x, max(beyond.y, beyond.z)) >= 1.) return vec3(0.);
    ivec3 at = ivec3(clamp(floor(cell + .5), vec3(0.), last));
    int columns = int(bakedLight[0].z) / 8, index = (at.z * count.y + at.y) * count.x + at.x;
    int x = index % columns * 8, y = int(bakedLight[1].w) + index / columns * 9;
    if (bakedTexel(x + 3, y).x < .5) return vec3(1., 0., 1.);
    vec4 across = vec4(1., n);
    vec3 light = vec3(dot(bakedTexel(x, y), across), dot(bakedTexel(x + 1, y), across), dot(bakedTexel(x + 2, y), across));
    return linearToSrgb(max(light, vec3(0.)) * skyLight[1].rgb * sun.w);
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
    else if (view == DEBUG_PROBES) c = nearestProbe(n);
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

// The direction of increasing V in the world.
vec3 strandAxis(vec3 dpdx, vec3 dpdy) {
#ifdef MAPPED
    vec2 uvX = dFdx(coord.xy), uvY = dFdy(coord.xy);
#else
    vec2 uvX = dFdx(coord), uvY = dFdy(coord);
#endif
    float det = uvX.x * uvY.y - uvX.y * uvY.x;
    return unitOr((dpdy * uvX.x - dpdx * uvY.x) * (det < 0. ? -1. : 1.), vec3(0., 1., 0.));
}

// Shared with fog.frag. One version of a lamp's pattern at a place from 0 to 1. Each texel holds four neighbors. See LampPattern.Tile.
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

// Metallic-roughness BRDF from the glTF Sample Viewer model. a2 is the squared GGX alpha
// shared by all direct lights. The height-correlated Smith term already includes 1/(4 NoL NoV).
// Highlight scales the specular lobe alone. The sun uses one, a local light its own scale.
vec3 directBrdf(vec3 base, float metallic, float a2, float highlight, vec3 n, vec3 v, vec3 l) {
    const float pi = 3.141592653589793;
    vec3 h = unitOr(v + l, n);
    float nl = clamp(dot(n, l), 0., 1.);
    float nv = clamp(dot(n, v), 0., 1.);
    float nh = clamp(dot(n, h), 0., 1.);
    float vh = clamp(dot(v, h), 0., 1.);
    float f = (1. - nh * nh) + a2 * nh * nh;
    float distribution = a2 / (pi * f * f);
    float smith = nl * sqrt(nv * nv * (1. - a2) + a2) + nv * sqrt(nl * nl * (1. - a2) + a2);
    float specular = smith > 0. ? highlight * distribution * (.5 / smith) : 0.;
    float schlick = pow(1. - vh, 5.);
    vec3 dielectric = mix(base / pi, vec3(specular), keptSpecular * (.04 + .96 * schlick));
    vec3 metal = mix(base, vec3(1.), schlick) * specular;
    return pi * nl * mix(dielectric, metal, metallic);
}

// What a clear coat lets through to the paint and back out, for light from l. The rest stays in its own reflection.
float throughCoat(float coatShare, vec3 n, vec3 v, vec3 l) {
    return mix(1., (.96 - .96 * pow(1. - clamp(dot(n, v), 0., 1.), 5.)) * (.96 - .96 * pow(1. - clamp(dot(n, l), 0., 1.), 5.)), coatShare);
}

// The coat's own highlight. Its base color is black, so only the white reflection of a surface that is not metal is left.
vec3 coatLight(float a2, float highlight, vec3 n, vec3 v, vec3 l) {
    vec3 coatHalf = unitOr(v + l, n);
    float nl = clamp(dot(n, l), 0., 1.), nv = clamp(dot(n, v), 0., 1.), nh = clamp(dot(n, coatHalf), 0., 1.);
    float coatFall = (1. - nh * nh) + a2 * nh * nh;
    float smith = nl * sqrt(nv * nv * (1. - a2) + a2) + nv * sqrt(nl * nl * (1. - a2) + a2);
    if (smith <= 0.) return vec3(0.);
    return vec3(nl * highlight * a2 / (coatFall * coatFall) * (.5 / smith) * (.04 + .96 * pow(1. - clamp(dot(v, coatHalf), 0., 1.), 5.)));
}

// Light on skin. A share of each color comes back out some way from where it entered, so it wraps around the edge of
// the lit side and follows the smooth shape below the pores. Returns no more than arrives. The rest is directBrdf's.
vec3 skinLight(vec3 base, float a2, float highlight, vec3 scatter, vec3 n, vec3 smoothNormal, vec3 v, vec3 l) {
    vec3 h = unitOr(v + l, n);
    vec3 facing = mix(vec3(dot(n, l)), vec3(dot(smoothNormal, l)), min(2. * scatter, vec3(1.)));
    vec3 wrapLight = clamp((facing + scatter) / (1. + scatter), 0., 1.);
    vec3 wrapDiffuse = pow(max(wrapLight, vec3(1e-5)), 1. + scatter) * (2. + scatter) / (2. + 2. * scatter);
    float fresnel = keptSpecular * (.04 + .96 * pow(1. - clamp(dot(v, h), 0., 1.), 5.));
    return base * (1. - fresnel) * wrapDiffuse + directBrdf(vec3(0.), 0., a2, highlight, n, v, l);
}

// Shadows on skin turn red at the edge, because red light travels furthest below it.
vec3 skinShadow(float shadow, vec3 scatter) {
    float mostScatter = max(scatter.r, max(scatter.g, scatter.b));
    return pow(vec3(max(shadow, 1e-5)), clamp(mostScatter / max(scatter, vec3(1e-3)), 1., 3.));
}

// Light on a strand of hair, after Marschner et al. 2003 with the fits of Karis 2016. Three paths leave a strand: the
// white highlight of its surface, light straight through, which glows when the source stands behind, and a colored
// second highlight from the far wall. Scales lean toward the root and pull the two highlights apart. The last term is
// light that many strands have passed on. Radiance for a source of irradiance pi, like directBrdf.
float strandLobe(float width, float offset) {
    return .3989423 / width * exp(-.5 * offset * offset / (width * width));
}
vec3 strandLight(vec3 base, float roughness, float highlight, vec3 t, vec3 v, vec3 l, float shadow) {
    highlight *= keptSpecular;
    float sinL = clamp(dot(t, l), -1., 1.), sinV = clamp(dot(t, v), -1., 1.);
    float cosD = cos(.5 * abs(asin(sinV) - asin(sinL)));
    vec3 lAcross = l - sinL * t, vAcross = v - sinV * t;
    float cosPhi = dot(lAcross, vAcross) * inversesqrt(dot(lAcross, lAcross) * dot(vAcross, vAcross) + 1e-6);
    float cosHalf = sqrt(clamp(.5 + .5 * cosPhi, 0., 1.));
    float width = max(roughness * roughness, .03), scaleLean = drawFiber.y, sinSum = sinL + sinV;
    float grazeWeight = pow(1. - sqrt(clamp(.5 + .5 * dot(v, l), 0., 1.)), 5.);
    vec3 hairPigment = clamp(base, vec3(.001), vec3(1.));

    vec3 light = vec3(highlight * strandLobe(width, sinSum + 2. * scaleLean) * .25 * cosHalf * (.0465 + .9535 * grazeWeight));
    float bentIndex = 1.19 / cosD + .36 * cosD;
    float h = (1. + (.6 - .8 * cosPhi) / bentIndex) * cosHalf;
    float passIn = 1. - (.0465 + .9535 * pow(1. - cosD * sqrt(clamp(1. - h * h, 0., 1.)), 5.));
    vec3 passOnce = pow(hairPigment, vec3(.5 * sqrt(clamp(1. - h * h / (bentIndex * bentIndex), 0., 1.)) / cosD));
    light += drawFiber.x * strandLobe(.5 * width, sinSum - scaleLean) * exp(-3.65 * cosPhi - 3.98) * passIn * passIn * passOnce;
    float edge = 1. - (.0465 + .9535 * pow(1. - .5 * cosD, 5.));
    light += highlight * strandLobe(2. * width, sinSum - 4. * scaleLean) * exp(17. * cosPhi - 16.78) * edge * edge * (1. - edge)
        * pow(hairPigment, vec3(.8 / cosD));

    // Light among the strands lost more of the paler color the deeper it went.
    vec3 facing = unitOr(vAcross, v);
    float wrapLight = clamp((dot(facing, l) + 1.) * .25, 0., 1.);
    float pigmentLuma = max(dot(hairPigment, vec3(.2126, .7152, .0722)), .001);
    light += sqrt(hairPigment) * wrapLight / 3.1415927 * pow(hairPigment / pigmentLuma, vec3(1. - shadow));
    return 3.1415927 * max(light, vec3(0.));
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
    uv.y = 1. - uv.y;
    return uv;
}

// Screen-space reflection: march the mirror ray through this frame's camera depth, refine the
// crossing, then read the previous frame's world where the hit was. Returns linear radiance
// before exposure and a confidence. Zero confidence means the probes and environment decide:
// the ray left the screen, found nothing or hit a surface that was hidden in the previous frame.
vec4 screenReflection(vec3 n, vec3 v, float roughness) {
    vec4 settings = reflectionData[0], history = reflectionData[1];
    if (NO_SCREEN_REFLECTIONS || reflectionData[3].y < .5 || history.z < .5 || roughness >= history.x || settings.x <= 0.) return vec4(0.);
    vec3 r = reflect(-v, n);
    // Rough surfaces and rays toward the eye fade out. Skip the march where nothing would remain.
    float fade = (1. - smoothstep(.7 * history.x, history.x, roughness)) * (1. - smoothstep(.55, .9, dot(r, v)));
    if (fade <= 0.) return vec4(0.);
    float reach = settings.y, thickness = settings.w;
    int steps = int(settings.z);
    float eyeDistance = distance(camera.xyz, world);
    vec3 start = world + n * max(.01, .002 * eyeDistance);
    // The ray is a line in clip space too, so a step costs one multiply and add instead of a matrix.
    vec4 origin = reflectionMatrices[0] * vec4(start, 1.), along = reflectionMatrices[0] * vec4(r, 0.);
    // Steps may differ by pixel and frame, for temporal anti-aliasing to average.
    float early = history.y < 0. ? 0. : fract(52.9829189 * fract(dot(gl_FragCoord.xy + 5.588238 * history.y, vec2(.06711056, .00583715))));
    float last = 0., found = -1.;
    for (int k = 1; k <= 64; k++) {
        if (k > steps) break;
        // Quadratic spacing keeps short contacts precise and still reaches far.
        float f = (float(k) - early) / float(steps), t = reach * f * f;
        vec4 clip = origin + along * t;
        if (clip.w <= 0.) break;
        vec3 ndc = clip.xyz / clip.w;
        if (any(greaterThan(abs(ndc.xy), vec2(1.))) || ndc.z < 0.) break;
        float d = textureLod(sceneDepth, historyUV(ndc), 0.).r;
        if (d > SKY_DEPTH && d > ndc.z) {
            vec4 h = reflectionMatrices[1] * vec4(ndc.xy, d, 1.);
            float gap = distance(camera.xyz, start + r * t) - distance(camera.xyz, h.xyz / h.w);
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
        vec4 clip = origin + along * mid;
        vec3 ndc = clip.xyz / clip.w;
        float d = textureLod(sceneDepth, historyUV(ndc), 0.).r;
        if (d > ndc.z) hi = mid; else lo = mid;
    }
    vec4 clip = origin + along * hi;
    vec3 ndc = clip.xyz / clip.w;
    vec2 uv = historyUV(ndc);
    float d = textureLod(sceneDepth, uv, 0.).r;
    if (d <= SKY_DEPTH) return vec4(0.);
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
    if (pd <= SKY_DEPTH) return vec4(0.);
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

    // Fade toward the screen edges and the end of the ray too.
    vec2 edge = min(min(uv, 1. - uv), min(back, 1. - back));
    float confidence = fade * smoothstep(0., .06, min(edge.x, edge.y));
    confidence *= 1. - smoothstep(.75, 1., hi / reach);
    return vec4(max(c, vec3(0.)), confidence * settings.x);
}

// Blurred occlusion of the opaque pass at this pixel, or one when the pass does not read it.
float screenOcclusion() {
    if (NO_SCREEN_OCCLUSION || reflectionData[3].x < .5) return 1.;
    return texelFetch(ambientOcclusion, ivec2(gl_FragCoord.xy), 0).r;
}

// Baked indirect light. LightBaker writes the layout, and BakedLight packs it beside the environment.
vec4 bakedTexel(int x, int y) {
    return texelFetch(environmentMap, ivec2(bakedLight[0].xy) + ivec2(x, y), 0);
}

// Irradiance / pi from this surface's lightmap. The stored direction bends it toward a normal map.
vec3 lightmapLight(vec3 n) {
    int chart = int(lightmapCoord.z + .5), width = int(bakedLight[0].z);
    vec4 place = bakedTexel(chart % width, int(bakedLight[2].w) + chart / width);
    // Texel centers sit on the chart's edges, so charts that share an edge agree along it.
    vec2 at = bakedLight[0].xy + place.xy + .5 + clamp(lightmapCoord.xy, vec2(0.), vec2(1.)) * (place.zw - 1.);
    vec2 size = vec2(textureSize(environmentMap, 0));
    vec3 light = textureLod(environmentMap, at / size, 0.).rgb;
    vec3 from = textureLod(environmentMap, (at + vec2(0., bakedLight[0].w)) / size, 0.).xyz;
    float flatLight = 1. + max(dot(from, unitOr(surfaceNormal, n)), 0.);
    return light * clamp((1. + dot(from, n)) / flatLight, 0., 2.);
}

vec2 octahedral(vec3 d) {
    vec3 a = abs(d);
    vec2 p = d.xy / (a.x + a.y + a.z);
    if (d.z < 0.) p = (1. - abs(p.yx)) * vec2(p.x >= 0. ? 1. : -1., p.y >= 0. ? 1. : -1.);
    return p * .5 + .5;
}

// Irradiance / pi from the eight probes around a point, and how far the grid applies. Each probe knows its
// mean distance to surfaces, so one behind a wall counts for almost nothing.
vec4 probeLight(vec3 n, vec3 v) {
    ivec3 count = ivec3(bakedLight[3].xyz);
    if (count.x < 1) return vec4(0.);
    vec3 spacing = bakedLight[2].xyz, last = vec3(count - 1);
    vec3 cell = (world - bakedLight[1].xyz) / spacing;
    vec3 beyond = max(max(-cell, cell - last), vec3(0.));
    // Keep the outermost probes for half a cell past the volume, then fade to the environment.
    float inside = min(2. - 2. * max(beyond.x, max(beyond.y, beyond.z)), 1.);
    if (inside <= 0.) return vec4(0.);
    // Test visibility from a point in front of the surface, clear of its own distances.
    float nearest = min(spacing.x, min(spacing.y, spacing.z));
    vec3 from = world + (.6 * n + .4 * v) * .25 * nearest;
    ivec3 low = ivec3(clamp(floor(cell), vec3(0.), last));
    vec3 part = clamp(cell - vec3(low), vec3(0.), vec3(1.));
    // LightBaker and LiveLight double the block width from 64. The enclosing
    // environment atlas need not be a power of two, but this block always is.
    int columns = int(bakedLight[0].z) / 8;
    int rowShift = findMSB(columns);
    vec4 across = vec4(1., n);
    vec3 light = vec3(0.);
    float total = 0.;
    for (int i = 0; i < 8; i++) {
        ivec3 corner = ivec3(i & 1, (i >> 1) & 1, i >> 2);
        vec3 share = mix(1. - part, part, vec3(corner));
        float weight = share.x * share.y * share.z;
        if (weight < 1e-4) continue;
        ivec3 at = min(low + corner, count - 1);
        int index = (at.z * count.y + at.y) * count.x + at.x;
        int x = (index & (columns - 1)) * 8, y = int(bakedLight[1].w) + (index >> rowShift) * 9;
        vec3 probe = bakedLight[1].xyz + vec3(at) * spacing;
        // Prefer probes in front of the surface.
        float facing = .5 * dot(unitOr(probe - world, n), n) + .5;
        weight *= facing * facing + .05;
        vec3 away = from - probe;
        float range = length(away);
        vec2 tile = vec2(float(x), float(y + 1)) + 1. + octahedral(unitOr(away, n)) * 6.;
        vec2 moments = textureLod(environmentMap, (bakedLight[0].xy + tile) / vec2(textureSize(environmentMap, 0)), 0.).rg;
        if (range > moments.x) {
            float variance = abs(moments.y - moments.x * moments.x), past = range - moments.x;
            float seen = variance / max(variance + past * past, 1e-8);
            weight *= max(seen * seen * seen, 1e-4);
        }
        // Both bakers clear the whole distance tile of a probe inside a wall.
        // Only a zero mean needs the flag: a valid probe can also see zero.
        if (moments.x == 0.) {
            if (bakedTexel(x + 3, y).x < .5) weight *= 1e-3;
        }
        light += weight * max(vec3(dot(bakedTexel(x, y), across), dot(bakedTexel(x + 1, y), across),
            dot(bakedTexel(x + 2, y), across)), vec3(0.));
        total += weight;
    }
    return vec4(light / max(total, 1e-12), inside);
}

// Baked irradiance / pi and its share against the environment.
vec4 bakedIrradiance(vec3 n, vec3 v) {
    if (NO_BAKED_LIGHT || bakedLight[0].z < .5) return vec4(0.);
    return vec4(skyLight[1].rgb, 1.) * (lightmapCoord.z > -.5 ? vec4(lightmapLight(n), 1.) : probeLight(n, v));
}

// Live reflections. Each step of .2 in roughness has a picture of its own, up to half the size of the one before.
vec4 liveTexel(vec4 area, vec3 d, int level) {
    float side = area.z, firstRow = 0.;
    for (int i = 0; i < level; i++) {
        firstRow += side + 2.;
        side = max(.5 * side, 8.);
    }
    vec2 at = cubeFace(d, side + 2.) * (side + 2.);
    return textureLod(environmentMap, (area.xy + vec2(at.x, at.y + firstRow)) / vec2(textureSize(environmentMap, 0)), 0.);
}

// The same for the mirror of a floor, which has one picture. The spot runs from -1 to 1, right and up.
vec4 mirrorTexel(vec4 area, vec2 spot, int level) {
    float side = area.z * exp2(-float(level)), firstRow = 2. * (area.z - side + float(level));
    vec2 at = clamp(vec2(.5, -.5) * spot + .5, 0., 1.) * side + 1.;
    return textureLod(environmentMap, (area.xy + vec2(at.x, at.y + firstRow)) / vec2(textureSize(environmentMap, 0)), 0.);
}

// How much of the reflection here comes from the mirror of a floor, which knows more than the picture on the screen.
float mirrorShare = 0.;

// Radiance weighted by how far the live reflections apply here. The mirror ray is followed through the distances
// that the probe saw, so a car is reflected where it stands and not on the walls of a box.
vec4 liveReflection(vec3 n, vec3 r, float roughness) {
    vec4 liveSum = vec4(0.);
    if (NO_LIVE_REFLECTIONS) return liveSum;
    int count = int(liveProbes[0].x);
    for (int i = 0; i < 4; i++) {
        if (i >= count || liveSum.a >= 1.) break;
        vec4 shape = liveProbes[1 + 3 * i], size = liveProbes[2 + 3 * i], area = liveProbes[3 + 3 * i];
        vec3 inside = size.xyz - abs(world - shape.xyz);
        // The box of a floor is thin, so it blends to its sides only.
        float margin = min(inside.x, inside.z);
        if (area.w < .5) margin = min(margin, inside.y);
        if (min(margin, inside.y) <= 0.) continue;
        float w = min(shape.w > 0. ? min(margin / shape.w, 1.) : 1., 1. - liveSum.a);
        if (area.w > .5) {
            // Only what faces up reflects it.
            w *= smoothstep(.9, .97, n.y);
            if (w <= 0.) continue;
            float eyeDepth = dot(liveProbes[15], vec4(world, 1.)), eyeDistance = distance(camera.xyz, world), rayRun = 0.;
            vec2 spot = vec2(dot(liveProbes[13], vec4(world, 1.)), dot(liveProbes[14], vec4(world, 1.))) / eyeDepth;
            // On a floor without waves the picture lies right here. Where the surface tilts, the distance of what is
            // reflected tells how far beside.
            for (int k = 0; k < 2; k++) {
                rayRun = clamp(eyeDistance * (1. / max(mirrorTexel(area, spot, 0).a * eyeDepth, 1e-4) - 1.), 0., 500.);
                vec4 seenAt = vec4(world + rayRun * r, 1.);
                seenAt.y = 2. * world.y - seenAt.y;
                spot = vec2(dot(liveProbes[13], seenAt), dot(liveProbes[14], seenAt)) / max(dot(liveProbes[15], seenAt), 1e-3);
            }
            // How many texels the surface spreads the light over, seen from here. The first blurred picture spreads it
            // over 1.8 and each further one over twice as many. Between two, squares of widths add up.
            // The least roughness that surfaces get stands for a polished one, which spreads nothing.
            float spread = .5 * area.z * max(roughness * roughness - .002025, 0.) * rayRun / (eyeDistance + rayRun) * length(liveProbes[14].xyz) / 1.8;
            float level = spread < 1. ? spread * spread : min(1. + log2(spread), log2(area.z) - 3.);
            if (level > 1.) level = floor(level) + (exp2(2. * fract(level)) - 1.) / 3.;
            vec3 light = mix(mirrorTexel(area, spot, int(floor(level))).rgb, mirrorTexel(area, spot, int(ceil(level))).rgb, fract(level));
            liveSum += vec4(light * size.w, 1.) * w;
            mirrorShare += w;
            continue;
        }
        vec3 from = world - shape.xyz;
        vec3 start = from + n * (.02 + .01 * length(from));
        // Seen from the probe, the ray runs along an arc from its start to its direction. Steps are at most 1/14 along
        // that arc, however far away things are, and shorter where the ray comes close to what the probe sees. Otherwise
        // a ray could enter a car just below its roof and be past it at the next step.
        float away = length(start);
        vec3 side = start / away, across = r - dot(r, side) * side;
        float rayBend = length(across), rayArc = atan(rayBend, dot(r, side));
        across /= max(rayBend, 1e-4);
        // The start can be hidden from the probe. Wait until the ray comes out from behind what hides it.
        bool open = away * liveTexel(area, side, 0).a < 1.04, rayHidden = !open;
        float last = 0., hit = -1., texel = 3. / area.z;
        // Where the ray went behind something, how far behind it, and how far that is from the probe.
        float edge = 0., gap = 1e30, edgeFar = 0., rayRun = 0.;
        vec3 at = r;
        float angle = 0., stride = .0125;
        for (int k = 0; k < 56; k++) {
            if (last >= rayArc) break;
            angle = min(last + max(stride, (rayArc - last) / float(56 - k)), rayArc);
            vec3 d = cos(angle) * side + sin(angle) * across;
            // How far the ray is from the probe here, over how far the probe sees.
            float rayFar = away * rayBend / max(sin(rayArc - angle), 1e-5);
            float reach = rayFar * liveTexel(area, d, 0).a;
            stride = reach > 1.02 ? .036 : clamp(.36 * (1. - reach), .0125, .0714);
            if (reach <= 1.02) {
                open = true;
                rayHidden = false;
                at = d;
            } else if (open) {
                float lo = last, hi = angle;
                for (int b = 0; b < 5; b++) {
                    float mid = .5 * (lo + hi);
                    d = cos(mid) * side + sin(mid) * across;
                    if (away * rayBend * liveTexel(area, d, 0).a > sin(rayArc - mid)) hi = mid; else lo = mid;
                }
                float beyond = liveTexel(area, cos(hi + texel) * side + sin(hi + texel) * across, 0).a;
                rayRun = away * sin(hi) / max(sin(rayArc - hi), 1e-5);
                at = cos(hi - texel) * side + sin(hi - texel) * across;
                float before = liveTexel(area, at, 0).a;
                bool jump = before <= .85 * beyond;
                if (!jump && before < .97 * beyond) {
                    // A face in front of a car close behind it is a small jump. On a surface seen at an angle, the distance
                    // changes as much on both sides.
                    float further = liveTexel(area, cos(hi + 2. * texel) * side + sin(hi + 2. * texel) * across, 0).a;
                    float earlier = liveTexel(area, cos(hi - 2. * texel) * side + sin(hi - 2. * texel) * across, 0).a;
                    jump = beyond - before > 3. * max(abs(further - beyond), abs(before - earlier));
                }
                if (!jump) {
                    at = cos(hi) * side + sin(hi) * across;
                    hit = rayRun;
                    break;
                }
                // With a jump the ray goes behind an edge.
                open = false;
                edge = hi;
                edgeFar = 1. / max(beyond, 1e-4);
                gap = away * rayBend / max(sin(rayArc - hi), 1e-5) - edgeFar;
            }
            // Things are about as deep as they are wide. A ray that stays closer than that runs into the hidden side, and
            // others show what is beside the edge.
            if (!open && gap < min(.7 * (angle - edge) * edgeFar, 1.)) {
                at = cos(edge + texel) * side + sin(edge + texel) * across;
                hit = rayRun;
                break;
            }
            last = angle;
        }
        // Nothing sharp is known about a ray that the probe never saw, or that ends behind something. Otherwise the
        // same cone covers more of the picture for something near the probe and far from the surface.
        float coneWidth = rayHidden || !open && hit < 0. ? max(roughness, .5) : roughness;
        if (hit >= 0.) coneWidth = min(roughness * sqrt(min(hit * liveTexel(area, at, 0).a, 4.)), 1.);
        float level = 5. * coneWidth;
        vec3 light = mix(liveTexel(area, at, int(floor(level))).rgb, liveTexel(area, at, int(ceil(level))).rgb, fract(level));
        liveSum += vec4(light * size.w, 1.) * w;
    }
    return liveSum;
}

vec3 indirectLight(vec3 base, float metallic, float roughness, float ao, vec3 n, vec3 v, out vec3 reflection) {
    float intensity = localLights[0].y;
    reflection = vec3(0.);
    vec4 traced = screenReflection(n, v, roughness);
    ao *= screenOcclusion();
    vec4 baked = bakedIrradiance(n, v);
    if (intensity < 0.) {
        vec3 ambient = mix(vec3(.12), baked.rgb, baked.a) * base * (1. - metallic);
        if (traced.a > 0.) {
            // Without an environment LUT, use an analytic fit of the split-sum terms.
            float nv = clamp(dot(n, v), 0., 1.);
            vec4 c0 = vec4(-1., -.0275, -.572, .022), c1 = vec4(1., .0425, 1.04, -.04);
            vec4 q = roughness * c0 + c1;
            float a004 = min(q.x * q.x, exp2(-9.28 * nv)) * q.x + q.y;
            vec2 ab = vec2(-1.04, 1.04) * a004 + q.zw;
            reflection = traced.rgb * traced.a * (mix(vec3(.04 * keptSpecular), base, metallic) * ab.x + ab.y * mix(keptSpecular, 1., metallic)) * ao;
        }
        return ambient * ao + reflection;
    }

    const float faces = 6.;
    float layers = ATLAS_LAYERS;
    vec2 grid = vec2(faces, 8. * layers);
    float pitch = float(textureSize(environmentMap, 0).x) / faces;
    // Baked light shares the texture, so its size no longer tells the environment's.
    if (bakedLight[3].w > 0.) {
        pitch = bakedLight[3].w;
        grid = vec2(textureSize(environmentMap, 0)) / pitch;
    }
    vec3 r = reflect(-v, n);
    // Probes take their weight from what earlier probes left. The scene environment fills the rest.
    vec3 prefiltered = vec3(0.), irradianceOverPi = vec3(0.);
    float rest = 1.;
    int probes = PROBE_COUNT;
    if (NO_PROBES) probes = 0;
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
        prefiltered += rest * intensity * (1. - hazeColors[0].w) * layerSpecular(environmentFace(r, pitch), 0., roughness, grid);
        irradianceOverPi += rest * intensity * layerDiffuse(environmentFace(n, pitch), 0., grid);
    }
    if (baked.a > 0.) {
        // The environment does not know about walls. Where the bake is darker, so are its reflections.
        const vec3 luminance = vec3(.2126, .7152, .0722);
        float dark = min(1., dot(baked.rgb, luminance) / max(dot(irradianceOverPi, luminance), 1e-4));
        prefiltered *= mix(1., dark, baked.a);
        irradianceOverPi = mix(irradianceOverPi, baked.rgb, baked.a);
    }
    vec4 liveLight = liveReflection(n, r, roughness);
    traced.a *= 1. - mirrorShare;
    prefiltered = mix(prefiltered * (1. - liveLight.a) + liveLight.rgb, traced.rgb, traced.a);

    // Split sum: F = F0 * A + B from the (NdotV, roughness) LUT.
    // F weights the reflection, leaving (1 - F) for dielectric diffuse.
    vec2 lut = innerTile(vec2(clamp(dot(n, v), 0., 1.), roughness), pitch);
    vec2 ab = textureLod(environmentMap, (lut + vec2(0., 7.)) / grid, 0.).rg;
    vec3 f0 = mix(vec3(.04 * keptSpecular), base, metallic);
    vec3 f = f0 * ab.x + ab.y * mix(keptSpecular, 1., metallic);
    reflection = ao * prefiltered * f;
    return reflection + ao * irradianceOverPi * base * (1. - metallic) * (1. - f);
}

// Haze color along a view ray. With a sun, it shades from Scene.HazeAway, a sky blue by
// default, to the haze color toward the sun. A zero sun direction means no sun, so the
// haze keeps its own color, such as a dark indoor or night fog.
vec3 hazeColor(float light) {
    float away = dot(sun.xyz, sun.xyz) > 1e-20 ? .74 * (1. - pow(light, 4.)) : 0.;
    return mix(fog.rgb, hazeColors[0].rgb, away);
}

// The glow that Scene.HazeGlow adds to the haze around the sun.
vec3 hazeGlow(float light) {
    return hazeColors[1].rgb * (.42 * pow(light, 38.) + .29 * pow(light, 7.));
}

// Legacy extinction and in-scattering, so physical and legacy surfaces fade
// together. Haze stores display colors, so decode them before blending light.
vec3 applyHaze(vec3 c) {
    if (fog.w <= 0.) return c;
    vec3 path = world - camera.xyz;
    float dist = length(path);
    float light = max(0., dot(path / max(dist, .001), sun.xyz));
    float air = 1. - exp(-fog.w * max(0., dist - 3.) * (.86 + .14 * clamp(1. - world.y * .05, 0., 1.)));
    vec3 airColor = hazeColor(light) + hazeGlow(light);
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
            screenShift.y = -screenShift.y;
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

#ifdef UNLIT
// Unlit programs read the fog switch and blend from the metallic and roughness factors they ignore:
// 0 mixes or replaces, 1 adds and 2 is premultiplied.
int unlitBlend() { return int(metalRoughOcclusion.y + .5); }

vec4 unlitColor() {
#ifdef MAPPED
    vec4 base = mappedBase();
    vec2 uv0 = coord.xy, uv1 = coord.zw;
#else
    vec4 base = baseFactor * albedo;
    if (metalRoughOcclusion.w > .5) {
        // The color quadrant of a packed region, as in physicalColor.
        vec2 tile = mapRegion.zw * .5;
        vec2 edge = .5 / vec2(textureSize(atlas, 0));
        vec4 colorMap = texture(atlas, mapRegion.xy + clamp(coord * tile, edge, max(edge, tile - edge)));
        base *= vec4(srgbToLinear(colorMap.rgb), colorMap.a);
    }
    vec2 uv0 = coord, uv1 = coord;
#endif
    vec3 geometric = unitOr(surfaceNormal, vec3(0., 1., 0.));
    Unlit u = Unlit(base.rgb, base.a);
    unlit(u, SurfaceInput(world, geometric, unitOr(camera.xyz - world, geometric), uv0, uv1, albedo,
        pointSource, camera.w, mantisScreen(), surfaceData));
    vec3 c = max(u.color, vec3(0.));
    float a = clamp(u.alpha, 0., 1.);
    int view = debugView();
    if (view != 0)
        return debugPixel(view, clamp(c, 0., 1.), geometric, 1., c * sun.w, vec3(0.), vec3(0.), 1.);
    int blend = unlitBlend();
    // Mixed colors fade into the haze like lit surfaces. Added light fades toward nothing, and
    // premultiplied coverage brings its own share of haze.
    if (metalRoughOcclusion.x > .5 && fog.w > 0.) {
        vec3 path = world - camera.xyz;
        float dist = length(path);
        float light = max(0., dot(path / max(dist, .001), sun.xyz));
        float air = 1. - exp(-fog.w * max(0., dist - 3.) * (.86 + .14 * clamp(1. - world.y * .05, 0., 1.)));
        vec3 airColor = srgbToLinear(hazeColor(light) + hazeGlow(light));
        c = blend == 0 ? mix(c, airColor, air) : blend == 2 ? c * (1. - air) + airColor * (a * air) : c * (1. - air);
    }
    c *= sun.w;
    if (surfaceMode.y > .5) return vec4(clamp(c, 0., 65504.), a);
    return vec4(linearToSrgb(c), a);
}
#else
vec4 physicalColor() {
#ifndef MAPPED
    vec4 base = baseFactor * albedo;
#endif
    vec3 emission = emissionNormal.rgb;
    vec3 orm = vec3(1.);
    vec3 n = unitOr(surfaceNormal, vec3(0., 1., 0.));
#ifdef IMPOSTOR
    // Neighboring pixels may show different leaves. The card itself is smooth.
    vec3 dpdx = dFdx(cardWorld), dpdy = dFdy(cardWorld);
#else
    vec3 dpdx = dFdx(world), dpdy = dFdy(world);
#endif
    vec2 depthSlope = vec2(dFdx(gl_FragCoord.z), dFdy(gl_FragCoord.z));
    vec3 pixelX = dpdx, pixelY = dpdy;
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
#ifdef IMPOSTOR
    orm = bakedMaterial.rgb;
#else
    // Before the alpha test, estimate how far the normal turns over half a pixel (RMS of both axes).
    // Cap the minimum GGX alpha at .2 so a sharp normal discontinuity cannot erase the highlight.
    bool filterGloss = skyLight[0].w > .5;
    if (NO_SPECULAR_ANTIALIASING) filterGloss = false;
    float minAlphaSquared = 0.;
    if (filterGloss) {
        vec3 dx = dFdx(n), dy = dFdy(n);
        minAlphaSquared = min(.04, .125 * (dot(dx, dx) + dot(dy, dy)));
    }
    float minCoatSquared = 0.;
    bool filterCoat = filterGloss;
    if (NO_CLEAR_COAT) filterCoat = false;
    if (filterCoat) {
        vec3 coatShape = unitOr(surfaceNormal, n);
        vec3 dx = dFdx(coatShape), dy = dFdy(coatShape);
        minCoatSquared = min(.04, .125 * (dot(dx, dx) + dot(dy, dy)));
    }
#endif
#ifdef MAPPED
    vec4 base = mappedBase();
    if (backFace()) n = -n;
#endif
    // Strands run along V, or stand up along the normal of a fur shell.
    vec3 strand = vec3(0.);
    bool isStrand = drawFiber.w > .5;
    if (NO_FIBER) isStrand = false;
    if (isStrand) strand = drawFiber.w > 1.5 ? unitOr(surfaceNormal, vec3(0., 1., 0.)) : strandAxis(dpdx, dpdy);
    vec3 scatter = drawScatter.rgb;
#ifdef CUSTOM
    // Start from the factors and maps, then let the project rewrite any channel.
    Surface s = Surface(base.rgb, base.a, n, clamp(metalRoughOcclusion.x * orm.b, 0., 1.),
        clamp(metalRoughOcclusion.y * orm.g, 0., 1.), mix(1., orm.r, metalRoughOcclusion.z), emission, drawThin.rgb,
        drawScatter.rgb, strand, 1., 1., 1., 1., max(-drawFiber.w, 0.) * drawFiber.x, drawFiber.y);
    vec3 geometric = unitOr(surfaceNormal, vec3(0., 1., 0.));
#ifdef MAPPED
    vec2 uv0 = coord.xy, uv1 = coord.zw;
#else
    vec2 uv0 = coord, uv1 = coord;
#endif
    surface(s, SurfaceInput(world, geometric, unitOr(camera.xyz - world, geometric), uv0, uv1, albedo,
        pointSource, camera.w, mantisScreen(), surfaceData));
    base = vec4(clamp(s.baseColor, 0., 1.), clamp(s.alpha, 0., 1.));
    n = unitOr(s.normal, n);
    emission = max(s.emissive, vec3(0.));
    float metallic = clamp(s.metallic, 0., 1.);
    float roughness = clamp(s.roughness, .045, 1.);
    float ao = clamp(s.occlusion, 0., 1.);
    vec3 thin = clamp(s.translucency, 0., 1.);
    scatter = clamp(s.scatter, 0., 1.);
    strand = unitOr(s.strand, vec3(0., 1., 0.));
    keptSpecular = clamp(s.specular, 0., 1.);
    keptPuddles = clamp(s.puddles, 0., 1.);
    keptSnow = clamp(s.snow, 0., 1.);
    keptWet = clamp(s.wet, 0., 1.);
    float coatShare = clamp(s.clearCoat, 0., 1.), coatLobe = clamp(s.clearCoatRoughness, .045, 1.);
#else
    float metallic = clamp(metalRoughOcclusion.x * orm.b, 0., 1.);
    float roughness = clamp(metalRoughOcclusion.y * orm.g, .045, 1.);
    float ao = mix(1., orm.r, metalRoughOcclusion.z);
    vec3 thin = drawThin.rgb;
    float coatShare = drawFiber.x, coatLobe = clamp(drawFiber.y, .045, 1.);
#ifdef IMPOSTOR
    thin *= bakedMaterial.a;
#endif
#endif
    bool weather = WEATHER_COVER.w > 0. || dot(WEATHER_OPEN, WEATHER_OPEN) + WEATHER_COVER.x + WEATHER_COVER.y > 0.;
    if (NO_WEATHER) weather = false;
    if (weather) {
        vec3 b = base.rgb;
        applyWeather(b, metallic, roughness, ao, n, unitOr(surfaceNormal, vec3(0., 1., 0.)));
        base.rgb = b;
    }
    float alpha = roughness * roughness;
    float a2 = alpha * alpha;
#ifndef IMPOSTOR
    if (filterGloss) a2 = max(a2, minAlphaSquared);
#endif
#ifdef MAPPED
    // Transmission replaces the dielectric diffuse term. The host flags frames with an opaque copy.
    float transmittedFraction = localLights[2].w > .5 ? clamp(metalRoughOcclusion.w, 0., 1.) * (1. - metallic) : 0.;
    if (NO_TRANSMISSION) transmittedFraction = 0.;
    vec3 shadedBase = base.rgb * (1. - transmittedFraction);
#else
    vec3 shadedBase = base.rgb;
#endif
    scatter *= (1. - metallic) * (1. - snowCover);
    bool isSoft = drawScatter.w > 0. && any(greaterThan(scatter, vec3(0.)));
    if (NO_SCATTER) isSoft = false;
    vec3 smoothNormal = unitOr(surfaceNormal, n);
#ifdef MAPPED
    if (backFace()) smoothNormal = -smoothNormal;
#endif
    // A clear coat is smooth, so it keeps the shape of the mesh while the normal map shapes the paint below it. Snow
    // covers it, and rain already makes the paint glossy.
    bool isCoated = drawFiber.w < -.5 && coatShare > 0. && snowCover < 1.;
    if (NO_CLEAR_COAT) isCoated = false;
    float coatA2 = 1.;
    if (isCoated) {
        coatShare *= 1. - snowCover;
        coatA2 = coatLobe * coatLobe * coatLobe * coatLobe;
#ifndef IMPOSTOR
        if (filterGloss) coatA2 = max(coatA2, minCoatSquared);
#endif
    }
    if (snowCover > .5) isStrand = false;
    if (isSoft) {
        lightDepth = drawScatter.w;
        shadowOffset = smoothNormal * drawScatter.w;
        // The plane of a facet that the light only grazes says little about the round skin around it, and its edge would
        // show in the shadow. Keep the steps across the light, and give them the depth of the smooth surface, none where
        // it turns away.
        vec3 toSun = unitOr(sun.xyz, vec3(0.));
        float slant = dot(smoothNormal, toSun), lean = slant / (slant * slant + .03);
        dpdx -= toSun * dot(dpdx, toSun);
        dpdy -= toSun * dot(dpdy, toSun);
        dpdx -= toSun * dot(dpdx, smoothNormal) * lean;
        dpdy -= toSun * dot(dpdy, smoothNormal) * lean;
    }
    if (isStrand) {
        isSoft = false;
        lightDepth = drawFiber.z;
        shadowOffset = vec3(0.);
        // The slope of one strand says nothing about its neighbors in the shadow map.
        dpdx = dpdy = vec3(0.);
    }
    // A thin surface also lights its far side. The two sides never return more light than arrived.
    thin *= (1. - metallic) * (1. - snowCover);
    bool translucent = any(greaterThan(thin, vec3(0.)));
    shadedBase /= max(vec3(1.), shadedBase * (1. + thin));
    vec3 farBase = shadedBase * thin;
    vec3 v = unitOr(camera.xyz - world, n);
    vec3 l = unitOr(sun.xyz, vec3(0.));
    // Strands reflect around themselves, so their own side toward the eye stands for their surface.
    if (isStrand) n = drawFiber.w > 1.5 ? unitOr(strand + .5 * v, strand) : unitOr(v - strand * dot(v, strand), n);
    // Use the final material/weather normal for the BRDF gate, and the
    // original geometric normal for the receiver bias. Keep full visibility
    // in the shadows debug view and uniform flow for implicit single-map LOD.
    float shadow = 1.;
    vec3 direct = vec3(0.);
    if (NO_CASCADES || cascadeView.w < .5 || dot(n, l) > 0. || translucent || isSoft || isStrand || isCoated && dot(smoothNormal, l) > 0.
        || debugView() == DEBUG_SHADOWS) {
        shadow = sunVisibility(unitOr(surfaceNormal, n), dpdx, dpdy, depthSlope, translucent && dot(n, l) < 0. ? drawThin.w : 0.);
        if (shadow > 0.) {
            if (isStrand) direct = strandLight(shadedBase, roughness, 1., strand, v, l, shadow);
            else if (isSoft) direct = skinLight(shadedBase, a2, 1., scatter, n, smoothNormal, v, l)
                * (skinShadow(shadow, scatter) / shadow);
            else direct = directBrdf(shadedBase, metallic, a2, 1., n, v, l);
            if (translucent) direct += farBase * (.96 * max(-dot(n, l), 0.));
            if (isCoated) direct = direct * throughCoat(coatShare, smoothNormal, v, l) + coatShare * coatLight(coatA2, 1., smoothNormal, v, l);
            direct *= skyLight[0].rgb * shadow;
        }
    }
    // Clustered forward shading. The host lists the lights that can reach each
    // screen tile and distance slice, so the loop visits only nearby sources.
    int first = 0, count = 0;
    bool clustered = localLights[0].x > .5;
    if (NO_LOCAL_LIGHTS) clustered = false;
    if (clustered) {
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
        // Lights with layers, a falloff or a surface of their own keep three more texels ahead of the cluster ranges.
        bool spot = intensity.w > .5, isArea = false, isPatterned = false;
        int moreAt = 0;
        vec4 lampMore = vec4(0.), areaSide = vec4(0.), areaRise = vec4(0.);
        if (abs(intensity.w - .5) > 1.) {
            moreAt = int(localLights[1].w) + 3 * (i - int(localLights[0].x));
            lampMore = lightTexel(moreAt);
            if ((int(lampMore.x) & int(drawLayers.x)) == 0) continue;
            isArea = lampMore.z > 0.;
            isPatterned = lampMore.z < 0.;
            if (isArea) {
                spot = false;
                areaSide = lightTexel(moreAt + 1);
                areaRise = lightTexel(moreAt + 2);
            }
        }
        bool litThrough = translucent || isSoft || isStrand;
        if (dot(n, toward) <= 0. && !litThrough && !isArea && !(isCoated && dot(smoothNormal, toward) > 0.)) continue;
        float ratio = d2 / r2;
        float cutoff = max(0., 1. - ratio * ratio);
        float attenuation = cutoff * cutoff / max(d2, .0001);
        if (lampMore.y != 0.) attenuation *= pow(max(d2, .0001), lampMore.y);
        vec4 cone = lightTexel(offset + 2);
        vec4 settings = lightTexel(offset + 3);
        float shadowSpread = 1.;
        if (spot) {
            float angle = dot(cone.xyz, -toward);
            if (angle <= cone.w) continue;
            if (settings.x > cone.w) attenuation *= smoothstep(cone.w, settings.x, angle);
            // The shadow map spans the cone, so its texels grow with the tangent. Past 45 degrees the depth along the
            // axis is much less than the distance near the edge.
            shadowSpread = sqrt(max(0., 1. - cone.w * cone.w)) / max(.001, cone.w);
            if (shadowSpread > 1.) shadowSpread = max(1., shadowSpread * angle);
        }
        if (NO_LAMP_PATTERNS) isPatterned = false;
        if (isPatterned) {
            intensity.rgb *= lampPattern(moreAt, cone.xyz, -delta, pixelX, pixelY);
            if (!any(greaterThan(intensity.rgb, vec3(0.)))) continue;
        }
        float seen = 1.;
        if (settings.y > .5) seen = localVisibility(settings.y, spot, source.xyz, toward, sqrt(d2), shadowSpread);
        // A lamp with smoke in its reach keeps more texels too, and the last of the first one names its smoke map.
        seen *= NO_SMOKE_SHADOWS || lampMore.w <= .5 ? 1. : smokeLamp(i, int(lampMore.w) - 1, world + smokeBall.xyz + smokeBall.w * toward - source.xyz);
        attenuation *= seen;
        vec3 lampHighlight = vec3(0.), coatReflected = vec3(0.);
        if (isArea) {
            // It shines to one side.
            if (dot(cone.xyz, toward) >= 0.) continue;
            vec3 areaArriving = areaIrradiance(delta, areaSide.xyz, areaRise.xyz);
            float solidAngle = length(areaArriving);
            if (solidAngle <= 1e-9) continue;
            toward = areaArriving / solidAngle;
            attenuation *= max(d2, .0001) * solidAngle / lampMore.z;
            if (isCoated) coatReflected = areaHighlight(vec3(0.), 0., coatLobe, settings.w, smoothNormal, v, delta, areaSide.xyz,
                areaRise.xyz, cone.xyz, solidAngle);
            float areaUpright = dot(n, toward);
            if (!litThrough) {
                // Part of a large light stands below the horizon of the surface, and the rest still reaches it.
                float areaRisen = areaAboveHorizon(areaUpright, solidAngle / 3.141592653589793);
                lampHighlight = areaHighlight(shadedBase, metallic, roughness, settings.w, n, v, delta, areaSide.xyz,
                    areaRise.xyz, cone.xyz, solidAngle);
                vec3 areaLeaning = toward - n * areaUpright;
                float areaTilt = length(areaLeaning);
                if (areaTilt > 1e-5) toward = n * areaRisen + areaLeaning * (sqrt(max(0., 1. - areaRisen * areaRisen)) / areaTilt);
                settings.w = 0.;
            }
        }
        // directBrdf includes the sun's pi radiance. Local intensity is in linear units.
        vec3 reflected;
        if (isStrand) reflected = strandLight(shadedBase, roughness, settings.w, strand, v, toward, seen);
        else if (isSoft) reflected = skinLight(shadedBase, a2, settings.w, scatter, n, smoothNormal, v, toward)
            * (skinShadow(seen, scatter) / max(seen, 1e-5));
        else reflected = directBrdf(shadedBase, metallic, a2, settings.w, n, v, toward);
        reflected += lampHighlight;
        if (translucent) reflected += farBase * (.96 * max(-dot(n, toward), 0.));
        if (isCoated) {
            if (!isArea) coatReflected = coatLight(coatA2, settings.w, smoothNormal, v, toward);
            reflected = reflected * throughCoat(coatShare, smoothNormal, v, toward) + coatShare * coatReflected;
        }
        direct += reflected * intensity.rgb * (attenuation / 3.141592653589793);
    }
    vec3 reflection;
    // Many strands at all angles average what one would mirror.
    vec3 ambient = indirectLight(shadedBase, metallic, isStrand ? max(roughness, .8) : roughness, ao, n, v, reflection);
    if (translucent) {
        // The diffuse light that arrives on the far side.
        vec3 mirrored;
        vec3 behind = indirectLight(farBase, 0., 1., ao, -n, v, mirrored);
        ambient += behind - mirrored;
    }
    if (isCoated) {
        // The coat returns a part of the light on its way in and another on its way out. Light that the paint spreads
        // arrives from all sides, where the reflection of a smooth coat averages .0857.
        float coatFresnel = .04 + .96 * pow(1. - clamp(dot(smoothNormal, v), 0., 1.), 5.);
        vec3 spread = (ambient - reflection) * mix(1., (1. - coatFresnel) * .9143, coatShare);
        reflection *= mix(1., (1. - coatFresnel) * (1. - coatFresnel), coatShare);
        emission *= 1. - coatShare * coatFresnel;
#ifdef CUSTOM
        float paintSpecular = keptSpecular;
        keptSpecular = 1.;
#endif
        vec3 coatMirror;
        // With a black base it returns the reflection alone.
        indirectLight(vec3(0.), 0., coatLobe, ao, smoothNormal, v, coatMirror);
#ifdef CUSTOM
        keptSpecular = paintSpecular;
#endif
        reflection += coatShare * coatMirror;
        ambient = spread + reflection;
    }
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
        float fresnelLoss = keptSpecular * (.04 + .96 * pow(1. - clamp(dot(n, v), 0., 1.), 5.));
        if (isCoated) fresnelLoss = 1. - (1. - fresnelLoss) * (1. - coatShare * (.04 + .96 * pow(1. - clamp(dot(smoothNormal, v), 0., 1.), 5.)));
        radiance += transmittedLight(n, v, roughness) * base.rgb * (transmittedFraction * (1. - fresnelLoss));
    }
#endif
    // Keep highlights in linear light through the FP16 world pass. Post handles display encoding.
    if (surfaceMode.y > .5) return vec4(clamp(radiance, 0., 65504.), base.a);
    return vec4(linearToSrgb(radiance), base.a);
}
#endif

void main() {
    // The fragment position already identifies the pixel in this camera's target.
    screenPosition = vec4(gl_FragCoord.xy * pixelToNdc.xy + pixelToNdc.zw, 1., drawTransmission.w);
#ifdef MAPPED
    surfaceMode = vec4(drawMaterial.xy, drawTransmission.yz);
    metalRoughOcclusion = vec4(drawFactors.xyz, drawTransmission.x);
#else
    surfaceMode = drawMaterial;
    metalRoughOcclusion = drawFactors;
    mapRegion = drawRegion;
#endif
#ifdef UNLIT
    pixel = unlitColor();
    if (debugView() == 0) {
        // A premultiplied color fades with its coverage.
        float edge = softEdge();
        pixel.a *= edge;
        if (unlitBlend() == 2) pixel.rgb *= edge;
    }
#elif defined(MAPPED) || defined(CUSTOM) || defined(IMPOSTOR)
#ifdef IMPOSTOR
    vec3 local, facing;
    // The depth prepass keeps pixels from .5. Never leave out one of those here.
    if (impostorAt(albedo.rgb, facing, bakedMaterial, local) < .49) discard;
    albedo = vec4(albedo.rgb * instanceTint, 1.);
    mat3 turn = mat3(turn0.xyz, turn1.xyz, turn2.xyz);
    world = vec3(turn0.w, turn1.w, turn2.w) + turn * (impostorCenter.xyz + local) + swayed;
    vec3 lengths = vec3(dot(turn[0], turn[0]), dot(turn[1], turn[1]), dot(turn[2], turn[2]));
    surfaceNormal = unitOr(turn * (facing / max(lengths, vec3(.0000001))), vec3(0., 1., 0.));
#endif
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
            : view == DEBUG_IDS || view > DEBUG_SHADOWS && view != DEBUG_PROBES ? debugPixel(view, vec3(0.), vec3(0.), 1., vec3(0.), vec3(0.), vec3(0.), 1.)
            : vec4(0., 0., 0., 1.);
        return;
    }
    vec4 base = albedo * texture(atlas,coord);
    vec3 n = normalize(surfaceNormal);
    vec3 h = normalize(sun.xyz-ray);
    vec3 rgb = base.rgb;
    float shadow = sunVisibility(n, dFdx(world), dFdy(world), vec2(dFdx(gl_FragCoord.z), dFdy(gl_FragCoord.z)), 0.);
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
    c += hazeGlow(light)*(air+.055);
    pixel = vec4(grade(c,ndc),base.a*softEdge());
#endif
}
#endif
