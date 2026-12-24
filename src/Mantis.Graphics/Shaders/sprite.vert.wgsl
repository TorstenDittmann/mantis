// Sprites, tiles and shapes of a Canvas2D. Each instance is a parallelogram with a part of an image. Hand-written WGSL.
// Mantis.Rendering.Canvas2D fills the fields:
//   place: the corner of the image's first texel in texels of the target, then the way along the image's rows
//   axis: the way down the image's columns, how much light counts, and the flash, plus 2 to add to what is behind
//   source: the part of the image in texels: left, top, right, bottom
//   tint: display color and opacity
struct Canvas {
    // Size of the target, pixels of it per unit of an instance, and whether there is a light map.
    size: vec4<f32>,
    offset: vec4<f32>,
}

struct VertexOutput {
    @builtin(position) position: vec4<f32>,
    @location(0) texel: vec2<f32>,
    @location(1) @interpolate(flat) inside: vec4<f32>,
    @location(2) @interpolate(flat) tint: vec4<f32>,
    @location(3) @interpolate(flat) look: vec4<f32>,
}

@group(1) @binding(0)
var<uniform> canvas: Canvas;

@vertex
fn main(@builtin(vertex_index) index: u32, @location(0) place: vec4<f32>, @location(1) axis: vec4<f32>,
        @location(2) source: vec4<f32>, @location(3) tint: vec4<f32>) -> VertexOutput {
    let corner = vec2<f32>(f32(index == 1u || index == 2u || index == 4u), f32(index == 2u || index >= 4u));
    let at = (place.xy + place.zw * corner.x + axis.xy * corner.y) * canvas.size.z + canvas.offset.xy;
    var out: VertexOutput;
    out.position = vec4<f32>(at / canvas.size.xy * vec2<f32>(2.0, -2.0) + vec2<f32>(-1.0, 1.0), 0.0, 1.0);
    out.texel = mix(source.xy, source.zw, corner);
    // Never read a neighbor in the image, not even with soft sampling.
    out.inside = vec4<f32>(source.xy + 0.5, source.zw - 0.5);
    out.tint = tint;
    let add = step(2.0, axis.w);
    out.look = vec4<f32>(axis.z * canvas.size.w, axis.w - 2.0 * add, add, 0.0);
    return out;
}
