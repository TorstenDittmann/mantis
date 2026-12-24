// Lamps of a Canvas2D, added into its light map. Each instance is a square around one lamp:
//   place: the center in texels of the target, the radius and the falloff
//   color: display color times energy, and how far light reaches into a solid as a part of the radius
//   spot: the way it points, and the cosines at the edge of the cone and where it is fully lit
//   shadow: its row in the shadow map or -1, its size as a part of the radius, and the number of steps
struct Canvas {
    size: vec4<f32>,
    // The target's corner in the world, so the dither pattern stays with the art.
    offset: vec4<f32>,
}

struct VertexOutput {
    @builtin(position) position: vec4<f32>,
    @location(0) @interpolate(flat) place: vec4<f32>,
    @location(1) @interpolate(flat) color: vec4<f32>,
    @location(2) @interpolate(flat) spot: vec4<f32>,
    @location(3) @interpolate(flat) shadow: vec4<f32>,
    @location(4) @interpolate(flat) origin: vec2<f32>,
}

@group(1) @binding(0)
var<uniform> canvas: Canvas;

@vertex
fn main(@builtin(vertex_index) index: u32, @location(0) place: vec4<f32>, @location(1) color: vec4<f32>,
        @location(2) spot: vec4<f32>, @location(3) shadow: vec4<f32>) -> VertexOutput {
    let corner = vec2<f32>(f32(index == 1u || index == 2u || index == 4u), f32(index == 2u || index >= 4u));
    let at = place.xy + (corner * 2.0 - 1.0) * place.z;
    var out: VertexOutput;
    out.position = vec4<f32>(at / canvas.size.xy * vec2<f32>(2.0, -2.0) + vec2<f32>(-1.0, 1.0), 0.0, 1.0);
    out.place = place;
    out.color = color;
    out.spot = spot;
    out.shadow = shadow;
    out.origin = canvas.offset.xy;
    return out;
}
