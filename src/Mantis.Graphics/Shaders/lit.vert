#version 450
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

#ifdef WGPU
// The camera depth prepass and the color passes compile this stage with different defines. The
// opaque pass continues on the prepass depth, so both must compute bit-identical positions.
invariant gl_Position;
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
