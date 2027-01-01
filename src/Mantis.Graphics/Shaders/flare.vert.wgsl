// Lens flares over the finished world. Each instance is one part of the flare of one light, on a quad of its own.
// Hand-written WGSL. Mantis.Rendering.LensFlares fills the fields:
//   source: the position of the light and its radius. For the sun its direction and the radius, negated.
//   color: linear color, then the place on the line through the middle of the picture
//   shape: half the width and height in picture heights, the kind plus eight times the number of the light, the rays of a star
struct Frame {
    // Without the jitter of temporal anti-aliasing.
    viewProjection: mat4x4<f32>,
    // Size of the picture, the scale for the color, and 1 to multiply by the automatic exposure.
    picture: vec4<f32>,
}

struct VertexOutput {
    @builtin(position) position: vec4<f32>,
    @location(0) @interpolate(flat) color: vec3<f32>,
    @location(1) @interpolate(flat) shape: vec2<f32>,
    @location(2) @interpolate(linear) at: vec2<f32>,
}

@group(0) @binding(0) var cover: texture_2d<f32>;
@group(0) @binding(1) var coverSampler: sampler;
@group(0) @binding(2) var exposureMap: texture_2d<f32>;
@group(0) @binding(3) var exposureSampler: sampler;
@group(1) @binding(0) var<uniform> frame: Frame;

@vertex
fn main(@builtin(vertex_index) index: u32, @location(0) source: vec4<f32>, @location(1) color: vec4<f32>,
        @location(2) shape: vec4<f32>) -> VertexOutput {
    let corner = vec2<f32>(f32(index == 1u || index == 2u || index == 4u), f32(index == 2u || index >= 4u)) * 2.0 - 1.0;
    let kind = i32(shape.z);
    var out: VertexOutput;
    out.position = vec4<f32>(2.0, 2.0, 2.0, 1.0);
    out.color = vec3<f32>(0.0);
    out.shape = vec2<f32>(f32(kind & 7), shape.w);
    out.at = corner;
    let clip = frame.viewProjection * vec4<f32>(source.xyz, f32(source.w > 0.0));
    if (clip.w <= 1e-4) { return out; }
    let ndc = clip.xy / clip.w;
    let size = frame.picture.xy;
    // A light fades out toward the edge of the picture, because nobody knows what covers it outside.
    let edge = (1.0 - abs(ndc)) * 0.5 * size / size.y;
    var light = smoothstep(0.0, 0.05, min(edge.x, edge.y)) * textureLoad(cover, vec2<i32>(kind >> 3u, 0), 0).r;
    if (light <= 0.0) { return out; }
    light *= frame.picture.z;
    if (frame.picture.w > 0.5) { light *= exp2(textureLoad(exposureMap, vec2<i32>(0), 0).x); }
    out.color = min(color.rgb * light, vec3<f32>(256.0));
    out.position = vec4<f32>(ndc * (1.0 - color.w) + corner * shape.xy * vec2<f32>(2.0 * size.y / size.x, 2.0), 0.0, 1.0);
    return out;
}
