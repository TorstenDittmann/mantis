#version 450
// Motion of opaque surfaces since the previous frame. The rasterized position uses this frame's
// jittered camera, so coverage and depth match the color pass. The motion itself compares the
// unjittered cameras. MAPPED adds the base color inputs that alpha-masked cutouts need.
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
    // This frame's and the previous frame's camera positions, for a vertex function.
    vec4 eyes[2];
    // Match the camera prepass exactly, including the CPU-computed jitter.
    mat4 rasterProjection;
};
layout(location=0) in vec3 position;
layout(location=1) in vec3 normal;
layout(location=2) in vec4 color;
layout(location=3) in vec2 uv;
// WGSL takes matrix attributes as four columns.
layout(location=4) in vec4 model0;
layout(location=5) in vec4 model1;
layout(location=6) in vec4 model2;
layout(location=7) in vec4 model3;
#define model mat4(model0, model1, model2, model3)
layout(location=8) in vec4 tint;
layout(location=9) in vec3 previousPosition;
layout(location=10) in vec4 previousModel0;
layout(location=11) in vec4 previousModel1;
layout(location=12) in vec4 previousModel2;
layout(location=13) in vec4 previousModel3;
#define previousModel mat4(previousModel0, previousModel1, previousModel2, previousModel3)
#ifdef VERTEX
// The previous frame's instance color, for a vertex function that reads it.
layout(location=15) in vec4 previousTint;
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

#ifdef VERTEX
// A project vertex function follows this template. It runs twice, at this frame's and the previous frame's
// transform and seconds. See docs/surface-shaders.md.
layout(set=1, binding=1, std140) uniform SurfaceParameters {
    vec4 surfaceParameters[4];
    vec4 mantisInputs;
    vec4 mantisGlobals[16];
};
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
    vec4 data;
};
void vertex(inout Vertex v, VertexInput i);
#ifdef DATA
// The host writes Batch.Data into the last row of each transform, which an affine one leaves free, so that a function
// reads it in every pass without another input. mantisInputs.z tells whether the batch has any.
vec4 mantisData(mat4 m) {
    return mantisInputs.z > .5 ? vec4(m[0].w, m[1].w, m[2].w, m[3].w) : vec4(0.);
}
mat4 mantisAffine(mat4 m) {
    return mantisInputs.z > .5 ? mat4(vec4(m[0].xyz, 0.), vec4(m[1].xyz, 0.), vec4(m[2].xyz, 0.), vec4(m[3].xyz, 1.)) : m;
}
#else
#define mantisData(m) vec4(0.)
#define mantisAffine(m) m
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
// The inverse transpose of the model basis by cofactors, so every program starts from the same normal.
vec3 mantisWorldNormal(mat4 m, vec3 n) {
    mat3 b = mat3(m);
    float d = determinant(b);
    if (dot(n, n) <= .0001 || d == 0.) return vec3(0., 1., 0.);
    return sign(d) * normalize(mat3(cross(b[1], b[2]), cross(b[2], b[0]), cross(b[0], b[1])) * n);
}
// Run the project function on one vertex of one instance at the given seconds, seen from eye.
Vertex mantisVertex(mat4 placed, vec3 local, vec3 n, vec4 instance, float time, vec3 eye) {
    mat4 m = mantisAffine(placed);
    Vertex v = Vertex((m * vec4(local, 1.)).xyz, mantisWorldNormal(m, n), color);
    vec3 start = v.normal;
    vertex(v, VertexInput(local, n, m[3].xyz, uv, color, instance, time, m, eye, mantisData(placed)));
    v.normal = dot(v.normal, v.normal) > 1e-8 ? normalize(v.normal) : start;
    return v;
}
#endif
// Foliage moves in the vertex stage of the color pass. Repeat it at both times.
vec3 sway(vec3 p, float time) {
    float wave = sin(time * 1.85 + dot(p.xz, vec2(.83,.47)) + p.y*.61);
    p.xz += vec2(.085,.046) * wave * clamp(p.y*.18+.16, 0., 1.);
    return p;
}

// When motion also supplies camera depth, positions must match opaque rasterization.
invariant gl_Position;
void main() {
    vec3 p = (model * vec4(position, 1.)).xyz;
    vec3 q = (previousModel * vec4(previousPosition, 1.)).xyz;
#ifdef VERTEX
    Vertex moved = mantisVertex(model, position, normal, tint, jitterTime.z, eyes[0].xyz);
    p = moved.position;
    q = mantisVertex(previousModel, previousPosition, normal, previousTint, jitterTime.w, eyes[1].xyz).position;
    vec4 vertexColor = moved.color;
#else
    #define vertexColor color
    if (material.x == 1.) {
        p = sway(p, jitterTime.z);
        q = sway(q, jitterTime.w);
    }
#endif
    currentClip = viewProjection * vec4(p, 1.);
    previousClip = previousViewProjection * vec4(q, 1.);
    // The sky sits on the far plane, like in the color pass.
    if (material.x == 7.) {
        currentClip.z = currentClip.w;
        previousClip.z = previousClip.w;
    }
    gl_Position = currentClip;
    gl_Position.xy += jitterTime.xy * currentClip.w;
    if (material.z > 0.) gl_Position = rasterProjection * vec4(p, 1.);
#ifdef MAPPED
    bool shaded = (int(pbrRegion.w) & 32) != 0;
    albedo = shaded ? vertexColor : vertexColor * tint;
    coord = vec4(uv, uv1);
    baseFactor = pbrBase;
    mapRegion = pbrRegion;
    if (determinant(mat3(model)) < 0.) mapRegion.w += 8.;
#endif
}
