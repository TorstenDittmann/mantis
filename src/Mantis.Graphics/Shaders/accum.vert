#version 450
// Splat RenderPass.Accumulate batches into the accumulation layer. The vertex color times the
// instance color is the value each fragment adds. The UV square spans the soft footprint.
// With VERTEX, a project vertex function follows this template and moves each vertex first. The
// instance color is then its input, not a tint: the value is the vertex color the function leaves.
layout(set = 1, binding = 0, std140) uniform Accumulation {
    mat4 viewProjection;
    // The camera position, then Lighting.EyeTime.W seconds.
    vec4 eyeTime;
};
layout(location = 0) in vec3 position;
layout(location = 1) in vec3 normal;
layout(location = 2) in vec4 color;
layout(location = 3) in vec2 uv;
// WGSL takes matrix attributes as four columns.
layout(location=4) in vec4 model0;
layout(location=5) in vec4 model1;
layout(location=6) in vec4 model2;
layout(location=7) in vec4 model3;
#define model mat4(model0, model1, model2, model3)
layout(location = 8) in vec4 tint;

layout(location = 0) out vec4 value;
layout(location = 1) out vec2 footprint;
layout(location = 2) out vec3 world;

#ifdef VERTEX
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
#endif

void main() {
#ifdef VERTEX
    mat4 m = mantisAffine(model);
    Vertex v = Vertex((m * vec4(position, 1.)).xyz, mantisWorldNormal(m, normal), color);
    vertex(v, VertexInput(position, normal, m[3].xyz, uv, color, tint, eyeTime.w, m, eyeTime.xyz, mantisData(model)));
    vec4 p = vec4(v.position, 1.);
    value = v.color;
#else
    // A row of each System.Numerics matrix arrives as a GLSL column.
    vec4 p = model * vec4(position, 1.0);
    value = color * tint;
#endif
    gl_Position = viewProjection * p;
    // UV (0, 0) to (1, 1) maps to (-1, -1) to (1, 1). The footprint is 1 at the center and 0 on the circle.
    footprint = uv * 2.0 - 1.0;
    world = p.xyz;
}
