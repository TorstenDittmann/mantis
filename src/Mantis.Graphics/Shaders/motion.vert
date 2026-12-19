#version 450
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
