// Screen interface program: distance-field glyphs, images and rounded panels with borders. See ui.vert.wgsl.
@group(2) @binding(0)
var uiTexture: texture_2d<f32>;
@group(2) @binding(1)
var uiSampler: sampler;

@fragment
fn main(@location(0) color: vec4<f32>, @location(1) uv: vec2<f32>, @location(2) local: vec2<f32>,
        @location(3) @interpolate(flat) shape: vec4<f32>, @location(4) @interpolate(flat) extra: vec4<f32>,
        @location(5) screen: vec2<f32>, @location(6) @interpolate(flat) clip: vec4<f32>) -> @location(0) vec4<f32> {
    // Sample and take derivatives in uniform control flow, then choose the result.
    let texel = textureSample(uiTexture, uiSampler, uv);
    let size = vec2<f32>(textureDimensions(uiTexture));
    let texels = fwidth(uv * size);
    let unitsPerPixel = fwidth(local);

    // Glyph: texels per screen pixel set the edge width at any size.
    let pixelsPerTexel = 1.0 / max(0.5 * (texels.x + texels.y), 1e-5);
    let distance = (texel.r - 0.5) * extra.y + extra.z;
    let glyph = vec4<f32>(color.rgb, color.a * clamp(distance * pixelsPerTexel + 0.5, 0.0, 1.0));

    // Panel: a rounded box's signed distance, negative inside, in logical units.
    let half = shape.xy;
    let radius = min(shape.z, min(half.x, half.y));
    let q = abs(local) - half + vec2<f32>(radius);
    let edge = length(max(q, vec2<f32>(0.0))) + min(max(q.x, q.y), 0.0) - radius;
    let pixel = max(0.7071 * length(unitsPerPixel), 1e-5);
    let fill = clamp(0.5 - edge / pixel, 0.0, 1.0);
    let border = select(0.0, clamp(0.5 + (edge + shape.w) / pixel, 0.0, 1.0), shape.w > 0.0);
    let mixed = mix(color, extra, border);
    let panel = vec4<f32>(mixed.rgb, mixed.a * fill);

    var result = panel;
    if (extra.x == -1.0) {
        result = glyph;
    } else if (extra.x == -2.0) {
        result = texel * color;
    }
    // Clip rectangle, top above bottom in clip space.
    let inside = screen.x >= clip.x && screen.x <= clip.z && screen.y <= clip.y && screen.y >= clip.w;
    return vec4<f32>(result.rgb, select(0.0, result.a, inside));
}
