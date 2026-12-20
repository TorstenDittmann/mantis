// Screen interface program. Each instance is one glyph, image or rounded panel on a unit quad.
// Hand-written WGSL; Hud and Mantis.Rendering.UiQuad fill the instance fields.
//   model0: the quad's corners in clip space (left, top, right, bottom)
//   model1: glyph or image texture rectangle (u0, v0, u1, v1), or a panel's half size, corner radius
//           and border width in logical units. A panel's quad reaches one unit past its box on each
//           side (Hud.PanelBleed), so its antialiased edge lies inside the triangles.
//   model2: x = -1 for a distance-field glyph, -2 for an image, otherwise a panel's border color.
//           A glyph keeps its distance range in texels in y, a weight offset in texels in z and a
//           slant in clip units of x per clip unit of y in w.
//   model3: the clip rectangle in clip space (left, top, right, bottom)
//   tint:   fill or text color, straight alpha
struct Camera {
    viewProjection: mat4x4<f32>,
}

struct VertexOutput {
    @builtin(position) position: vec4<f32>,
    @location(0) color: vec4<f32>,
    @location(1) uv: vec2<f32>,
    @location(2) local: vec2<f32>,
    @location(3) @interpolate(flat) shape: vec4<f32>,
    @location(4) @interpolate(flat) extra: vec4<f32>,
    @location(5) screen: vec2<f32>,
    @location(6) @interpolate(flat) clip: vec4<f32>,
}

@group(1) @binding(0)
var<uniform> camera: Camera;

@vertex
fn main(@location(0) position: vec3<f32>, @location(1) normal: vec3<f32>, @location(2) color: vec4<f32>,
        @location(3) uv: vec2<f32>, @location(4) model0: vec4<f32>, @location(5) model1: vec4<f32>,
        @location(6) model2: vec4<f32>, @location(7) model3: vec4<f32>, @location(8) tint: vec4<f32>) -> VertexOutput {
    let corner = position.xy;
    var p = mix(model0.xy, model0.zw, corner);
    if (model2.x == -1.0) {
        // Slant around the quad's bottom edge.
        p.x += model2.w * (1.0 - corner.y) * (model0.y - model0.w);
    }
    var out: VertexOutput;
    out.position = camera.viewProjection * vec4<f32>(p, 0.0, 1.0);
    out.color = tint * color;
    out.uv = mix(model1.xy, model1.zw, corner);
    let bleed = select(0.0, 1.0, model2.x >= 0.0);
    out.local = (corner - vec2<f32>(0.5)) * 2.0 * (model1.xy + vec2<f32>(bleed));
    out.shape = model1;
    out.extra = model2;
    out.screen = p;
    out.clip = model3;
    return out;
}
