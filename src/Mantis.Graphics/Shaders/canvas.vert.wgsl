// The finished picture of a Canvas2D on its way to the window. See canvas.frag.wgsl.
struct Place {
    // The part of the window that shows it.
    area: vec4<f32>,
    // Window pixels of the target before the visible part, window pixels per texel, and 1 to sample softly.
    view: vec4<f32>,
    // Around that part. No opacity leaves the window as it is.
    bars: vec4<f32>,
}

struct VertexOutput {
    @builtin(position) position: vec4<f32>,
    @location(0) @interpolate(flat) area: vec4<f32>,
    @location(1) @interpolate(flat) view: vec4<f32>,
    @location(2) @interpolate(flat) bars: vec4<f32>,
}

@group(1) @binding(0)
var<uniform> place: Place;

@vertex
fn main(@builtin(vertex_index) index: u32) -> VertexOutput {
    var out: VertexOutput;
    out.position = vec4<f32>(f32(index == 1u) * 4.0 - 1.0, f32(index == 2u) * 4.0 - 1.0, 0.0, 1.0);
    out.area = place.area;
    out.view = place.view;
    out.bars = place.bars;
    return out;
}
