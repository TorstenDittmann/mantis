// Screen interface program. Each instance is one glyph, image or rounded panel on a unit quad.
// Hand-written WGSL; Hud and Mantis.Rendering.UiQuad fill the instance fields.
//   model0: the quad's corners in clip space (left, top, right, bottom)
//   model1: glyph or image texture rectangle (u0, v0, u1, v1), or a panel's half size, corner radius
//           and border width in logical units. A panel's quad reaches one unit past its box on each
//           side (Hud.PanelBleed), so its antialiased edge lies inside the triangles.
//   model2: x = -1 for a distance-field glyph, -2 for an image, otherwise a panel's border color.
//           A glyph keeps its distance range in texels in y, a weight offset in texels in z and a
//           slant in clip units of x per clip unit of y in w.
//   Lines and arcs keep logical units and the interface's width and height in model2.zw:
//           -8 - flags: a segment from model0.xy to model0.zw. model1 holds the points before and after it,
//           and model2.y half its width. Flags: 1 = a segment comes before, 2 = one comes after, 4 = flat ends.
//           -16, -17, -18: a ring, an arc with flat ends and an arc with round ends. model0 is the center,
//           radius and half width, model1 the direction of the arc's middle and of its end seen from there.
//   Polygons use clip space and offsets that move a corner's edges outward by one pixel:
//           -20: the soft edge between model0.xy and model0.zw with their offsets in model1.
//           below -50: a triangle of model0.xy, model0.zw and model1.xy. Its offsets are model1.zw,
//           model2.xy with 100 taken from x, and model2.zw.
//   model3: the clip rectangle in clip space (left, top, right, bottom)
//   tint:   fill or text color, straight alpha
// The interface has no depth, so GpuHost keeps the target's size in pixels in the third column.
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
    @location(7) @interpolate(flat) place: vec4<f32>,
}

@group(1) @binding(0)
var<uniform> camera: Camera;

// Every triangle and edge that shares a corner moves it here, so they meet without a gap.
fn polygonCorner(at: vec2<f32>, offset: vec2<f32>, pixels: f32, viewport: vec2<f32>) -> vec2<f32> {
    return at + offset * pixels * vec2<f32>(2.0, -2.0) / viewport;
}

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
    let viewport = camera.viewProjection[2].xy;
    let kind = model2.x;
    var place = vec4<f32>(0.0);
    var extra = model2;
    var local = vec2<f32>(0.0);
    if (kind <= -50.0) {
        var at = model0.xy;
        var offset = model1.zw;
        if (corner.x > 0.5 && corner.y < 0.5) {
            at = model0.zw;
            offset = vec2<f32>(kind + 100.0, model2.y);
        } else if (corner.y > 0.5) {
            at = model1.xy;
            offset = model2.zw;
        }
        p = polygonCorner(at, offset, -0.5, viewport);
        local.x = 1.0;
        extra = vec4<f32>(-20.0, 0.0, 0.0, 0.0);
    } else if (kind == -20.0) {
        let first = corner.x < 0.5;
        p = polygonCorner(select(model0.zw, model0.xy, first), select(model1.zw, model1.xy, first), corner.y - 0.5, viewport);
        local.x = 1.0 - corner.y;
    } else if (kind <= -8.0) {
        let size = model2.zw;
        let pixel = size.y / viewport.y;
        if (kind <= -16.0) {
            local = model0.xy + (corner * 2.0 - vec2<f32>(1.0)) * (model0.z + model0.w + pixel);
            extra.y = model0.w;
        } else {
            let line = model0.zw - model0.xy;
            let span = length(line);
            let along = select(vec2<f32>(1.0, 0.0), line / max(span, 1e-20), span > 0.0);
            let reach = model2.y + pixel;
            local = mix(model0.xy - along * reach, model0.zw + along * reach, corner.x)
                + vec2<f32>(-along.y, along.x) * (corner.y * 2.0 - 1.0) * reach;
        }
        place = model0;
        extra = vec4<f32>(kind, extra.y, size / viewport);
        p = vec2<f32>(local.x / size.x * 2.0 - 1.0, 1.0 - local.y / size.y * 2.0);
    }
    var out: VertexOutput;
    out.position = camera.viewProjection * vec4<f32>(p, 0.0, 1.0);
    out.color = tint * color;
    out.uv = mix(model1.xy, model1.zw, corner);
    let bleed = select(0.0, 1.0, model2.x >= 0.0);
    out.local = select((corner - vec2<f32>(0.5)) * 2.0 * (model1.xy + vec2<f32>(bleed)), local, kind <= -8.0);
    out.shape = model1;
    out.extra = extra;
    out.place = place;
    out.screen = p;
    out.clip = model3;
    return out;
}
