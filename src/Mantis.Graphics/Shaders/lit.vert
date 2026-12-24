#version 450
// Older prepared fragments still read the original flat attributes. Keep their two
// built-in vertex programs available until the application next prepares its assets.
#if !defined(WGPU) || defined(LEGACY_DRAW)
#define FLAT_DRAW
#endif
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
#ifdef WGPU
    vec4 pixelToNdc;
    vec4 pbrThin;
    vec4 pbrScatter;
    vec4 pbrFiber;
#endif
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
// Programs that draw a surface or unlit function in color read the batch's second vec4 per instance.
#if !defined(SHADOW) && (defined(CUSTOM) || defined(VERTEX))
#define INSTANCE_DATA
layout(location=10) in vec4 instanceData;
VARY(15) flat out vec4 surfaceData;
#endif
// Baked light: a position in a lightmap chart and the chart's number, or a negative number for none.
#if !defined(SHADOW) && !defined(FLAT_DRAW)
VARY(5) out vec3 lightmapCoord;
#ifdef LIGHTMAP
layout(location=11) in vec3 lightmapUV;
// The number of the instance's first chart, or -1.
layout(location=12) in vec2 lightmapCharts;
#endif
#endif
#ifdef VERTEX
// A project vertex function follows this template, after its parameter macros. It moves world
// positions and normals in the color, shadow, depth and motion programs alike. See docs/surface-shaders.md.
#ifdef WEB
uniform vec4 surfaceParameters[4];
uniform vec4 mantisInputs;
uniform vec4 mantisGlobals[16];
#else
// The same block as the fragment stage: parameters, scene input flags and the project's globals.
layout(set=1, binding=1, std140) uniform SurfaceParameters {
    vec4 surfaceParameters[4];
    vec4 mantisInputs;
    vec4 mantisGlobals[16];
};
#endif
struct Vertex {
    vec3 position;
    vec3 normal;
    vec4 color;
};
struct VertexInput {
    vec3 local;
    vec3 localNormal;
    vec3 origin;
    vec2 uv;
    vec4 color;
    vec4 instance;
    float time;
    mat4 transform;
    vec3 eye;
};
void vertex(inout Vertex v, VertexInput i);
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
// The inverse transpose of the model basis by cofactors, so every program starts from the same normal.
vec3 mantisWorldNormal(mat4 m, vec3 n) {
    mat3 b = mat3(m);
    float d = determinant(b);
    if (dot(n, n) <= .0001 || d == 0.) return vec3(0., 1., 0.);
    return sign(d) * normalize(mat3(cross(b[1], b[2]), cross(b[2], b[0]), cross(b[0], b[1])) * n);
}
// Run the project function on one vertex of one instance at the given seconds, seen from eye.
Vertex mantisVertex(mat4 m, vec3 local, vec3 n, vec4 instance, float time, vec3 eye) {
    Vertex v = Vertex((m * vec4(local, 1.)).xyz, mantisWorldNormal(m, n), color);
    vec3 start = v.normal;
    vertex(v, VertexInput(local, n, m[3].xyz, uv, color, instance, time, m, eye));
    v.normal = dot(v.normal, v.normal) > 1e-8 ? normalize(v.normal) : start;
    return v;
}
#endif
#ifdef MAPPED
layout(location=9) in vec2 uv1;
// The cutout and color passes share these inputs, including instance alpha.
VARY(0) out vec4 albedo;
VARY(1) out vec4 coord;
#if defined(SHADOW) || defined(FLAT_DRAW)
VARY(11) flat out vec4 baseFactor;
#endif
VARY(14) flat out vec4 mapRegion;
#elif !defined(SHADOW)
VARY(0) out vec4 albedo;
VARY(1) out vec2 coord;
#endif
#ifndef SHADOW
VARY(2) out vec3 world;
VARY(3) out vec3 surfaceNormal;
#if defined(FLAT_DRAW) || defined(MAPPED)
VARY(4) out vec3 shadowCoord;
#endif
#if defined(FLAT_DRAW) || defined(CUSTOM) || defined(MAPPED)
VARY(7) flat out vec4 pointSource;
#endif
#ifdef FLAT_DRAW
// Clip x, y and w, then the soft distance of a transparent draw (Batch.SoftDistance).
VARY(10) out vec4 screenPosition;
VARY(5) flat out vec4 camera;
VARY(6) flat out vec4 sun;
VARY(8) flat out vec4 fog;
// The selector and linear output flag. Mapped programs append the index of refraction and thickness,
// others the draw index and debug view of a debug capture.
VARY(9) flat out vec4 surfaceMode;
#ifndef MAPPED
VARY(11) flat out vec4 baseFactor;
#endif
VARY(12) flat out vec4 emissionNormal;
VARY(13) flat out vec4 metalRoughOcclusion;
#ifndef MAPPED
VARY(14) flat out vec4 mapRegion;
#endif
#endif
#endif

#ifdef WGPU
// The camera depth prepass and the color passes compile this stage with different defines. The
// opaque pass continues on the prepass depth, so both must compute bit-identical positions.
invariant gl_Position;
#endif

void main() {
#ifdef VERTEX
    Vertex moved = mantisVertex(model, position, normal, tint, eyeTime.w, eyeTime.xyz);
    vec3 p = moved.position;
    vec4 vertexColor = moved.color;
#else
    vec3 p = (model * vec4(position, 1.)).xyz;
    #define vertexColor color
#endif
#ifdef MAPPED
    // Flag 32: a surface shader reads the instance color as a parameter, so it does not tint.
    bool shaded = (int(pbrRegion.w) & 32) != 0;
    albedo = shaded ? vertexColor : vertexColor * tint;
    coord = vec4(uv, uv1);
#if defined(SHADOW) || defined(FLAT_DRAW)
    baseFactor = pbrBase;
#endif
    mapRegion = pbrRegion;
    // Carry reversed winding per instance, above the material's three flag bits.
    float orientation = determinant(mat3(model));
    if (orientation < 0.) mapRegion.w += 8.;
    // A debug capture adds its view above the six flag bits and the draw index above that.
    mapRegion.w += 64. * material.w + 1024. * material.z;
#elif !defined(VERTEX)
    // Give leaves and meadow grasses the same moving silhouette in both passes.
    if (material.x == 1.) {
        float wave = sin(eyeTime.w * 1.85 + dot(p.xz, vec2(.83,.47)) + p.y*.61);
        p.xz += vec2(.085,.046) * wave * clamp(p.y*.18+.16, 0., 1.);
    }
#endif
#if defined(CUSTOM) && !defined(MAPPED)
    // A shaded sky (selector 12) follows the camera and sits on the far plane, like Surface.Sky.
    if (material.x == 12.) p = eyeTime.xyz + (p - model[3].xyz);
#endif
#ifdef SHADOW
    gl_Position = lightViewProjection * vec4(p, 1.);
#else
    gl_Position = viewProjection * vec4(p, 1.);
#ifndef MAPPED
    if (material.x == 7.) gl_Position.z = gl_Position.w;
#ifdef CUSTOM
    if (material.x == 12.) gl_Position.z = gl_Position.w;
#endif
#endif
    vec3 n = vec3(0.,1.,0.);
#ifdef VERTEX
    n = moved.normal;
#elif defined(MAPPED)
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
#ifndef FLAT_DRAW
#ifdef LIGHTMAP
    lightmapCoord = lightmapCharts.x < 0. ? vec3(0., 0., -1.) : vec3(lightmapUV.xy, lightmapUV.z + lightmapCharts.x);
#else
    lightmapCoord = vec3(0., 0., -1.);
#endif
#endif
#if defined(CUSTOM) && !defined(MAPPED)
    // Surface functions receive the instance color separately as a parameter.
    albedo = vertexColor;
    coord = uv;
#elif !defined(MAPPED)
    albedo = vertexColor * tint;
    coord = uv;
#endif
#ifdef CUSTOM
    pointSource = tint;
#elif defined(MAPPED)
    pointSource = shaded ? tint : flash;
#elif defined(FLAT_DRAW)
    pointSource = flash;
#endif
#ifdef INSTANCE_DATA
    surfaceData = instanceData;
#endif
#ifdef FLAT_DRAW
    screenPosition = vec4(gl_Position.xyw, pbrTransmission.w);
    camera = eyeTime;
    sun = sunExposure;
    fog = haze;
#ifndef MAPPED
    baseFactor = pbrBase;
    mapRegion = pbrRegion;
    surfaceMode = material;
#else
    surfaceMode = vec4(material.xy, pbrTransmission.yz);
#endif
    emissionNormal = pbrEmissionNormal;
    metalRoughOcclusion = pbrFactors;
#ifdef MAPPED
    // Mapped materials have no packed region, so its flag carries the transmission fraction.
    metalRoughOcclusion.w = pbrTransmission.x;
#endif
#endif
#ifdef MAPPED
    // Bias toward the sun on either side of a thin double-sided surface.
    if (dot(n, sunExposure.xyz) < 0.) n = -n;
#endif
#if defined(FLAT_DRAW) || defined(MAPPED)
    shadowCoord = (lightViewProjection * vec4(p + n*.022, 1.)).xyz;
    shadowCoord.xy = shadowCoord.xy * .5 + .5;
#ifndef WEB
    shadowCoord.y = 1. - shadowCoord.y;
#endif
#endif
#endif
#ifdef WEB
    gl_Position.z = 2. * gl_Position.z - gl_Position.w;
#endif
}
