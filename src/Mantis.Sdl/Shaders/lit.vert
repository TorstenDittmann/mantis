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
};
#endif
layout(location=0) in vec3 position;
layout(location=1) in vec3 normal;
layout(location=2) in vec4 color;
layout(location=3) in vec2 uv;
layout(location=4) in mat4 model;
layout(location=8) in vec4 tint;
#ifndef SHADOW
VARY(0) out vec4 albedo;
VARY(1) out vec2 coord;
VARY(2) out vec3 world;
VARY(3) out vec3 surfaceNormal;
VARY(4) out vec3 shadowCoord;
VARY(5) flat out vec4 camera;
VARY(6) flat out vec4 sun;
VARY(7) flat out vec4 pointSource;
VARY(8) flat out vec4 fog;
VARY(9) flat out vec2 surfaceMode;
VARY(10) out vec3 screenPosition;
VARY(11) flat out vec4 baseFactor;
VARY(12) flat out vec4 emissionNormal;
VARY(13) flat out vec4 metalRoughOcclusion;
VARY(14) flat out vec4 mapRegion;
#endif

void main() {
    vec3 p = (model * vec4(position, 1.)).xyz;
    // Give leaves and meadow grasses the same moving silhouette in both passes.
    if (material.x == 1.) {
        float wave = sin(eyeTime.w * 1.85 + dot(p.xz, vec2(.83,.47)) + p.y*.61);
        p.xz += vec2(.085,.046) * wave * clamp(p.y*.18+.16, 0., 1.);
    }
#ifdef SHADOW
    gl_Position = lightViewProjection * vec4(p, 1.);
#else
    gl_Position = viewProjection * vec4(p, 1.);
    if (material.x == 7.) gl_Position.z = gl_Position.w;
    vec3 n = vec3(0.,1.,0.);
    // Inverse-transpose of an orthogonal basis with independent axis scales.
    if (dot(normal,normal) > .0001) {
        mat3 m = mat3(model);
        vec3 lengths = vec3(dot(m[0],m[0]), dot(m[1],m[1]), dot(m[2],m[2]));
        n = normalize(m * (normal / max(lengths,vec3(.0000001))));
    }
    world = p;
    surfaceNormal = n;
    albedo = color * tint;
    coord = uv;
    surfaceMode = material.xy;
    camera = eyeTime;
    sun = sunExposure;
    pointSource = flash;
    fog = haze;
    screenPosition = gl_Position.xyw;
    baseFactor = pbrBase;
    emissionNormal = pbrEmissionNormal;
    metalRoughOcclusion = pbrFactors;
    mapRegion = pbrRegion;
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
