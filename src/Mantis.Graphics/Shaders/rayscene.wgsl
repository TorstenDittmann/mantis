
// What RayTracing.cs binds for programs that trace. The group number is filled in as the text loads.
struct RayFrame {
    inverse: mat4x4f, before: mat4x4f,
    sun: vec4f, light: vec4f, eye: vec4f,
    size: vec4f,
    forward: vec4f, forwardBefore: vec4f,
    mean: vec4f,
}
@group(GROUP) @binding(0) var<storage, read> rtFrame: RayFrame;
@group(GROUP) @binding(1) var rtScene: acceleration_structure;
@group(GROUP) @binding(2) var<storage, read> rtTriangles: array<vec4u>;
@group(GROUP) @binding(3) var<storage, read> rtObjects: array<vec4u>;
@group(GROUP) @binding(4) var rtShadow: texture_2d<f32>;
