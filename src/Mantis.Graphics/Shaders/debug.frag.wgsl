// Debug shapes: soft-edged lines and dots, and letters of the pixel font. See debug.vert.wgsl.
@group(2) @binding(0)
var worldDepth: texture_2d<f32>;
@group(2) @binding(1)
var worldSampler: sampler;

fn segmentDistance(p: vec2<f32>, a: vec2<f32>, b: vec2<f32>) -> f32 {
    let line = b - a;
    let t = clamp(dot(p - a, line) / max(dot(line, line), 1e-8), 0.0, 1.0);
    return length(p - a - line * t);
}

@fragment
fn main(@builtin(position) position: vec4<f32>, @location(0) @interpolate(flat) color: vec4<f32>,
        @location(1) @interpolate(flat) ends: vec4<f32>, @location(2) @interpolate(flat) shape: vec4<f32>,
        @location(3) @interpolate(flat) extra: vec4<f32>, @location(4) @interpolate(linear) depth: f32) -> @location(0) vec4<f32> {
    let size = vec2<f32>(textureDimensions(worldDepth));
    let texel = vec2<i32>(position.xy / shape.zw * size);
    let world = textureLoad(worldDepth, texel, 0).r;
    // A collider often lies exactly on the surface it stands for. A few thousandths of the distance to the eye keep
    // its lines in front, and the width of a pixel covers a surface that slopes within it. One minus the depth
    // shrinks with that distance.
    let bias = (1.0 - depth) * (0.003 + 1.0 / shape.w) + 1e-6;
    var alpha = color.a * select(shape.y, 1.0, depth - bias <= world);
    if (shape.x > 0.0) {
        alpha *= clamp(shape.x + 0.5 - segmentDistance(position.xy, ends.xy, ends.zw), 0.0, 1.0);
    } else if (shape.x < -1.5) {
        let dot = vec2<i32>(floor((position.xy - ends.xy) / ends.z));
        let column = clamp(dot.x, 0, 4);
        let bits = select(i32(extra.w) >> u32(7 * max(column - 3, 0)), i32(extra.z) >> u32(7 * min(column, 2)), column < 3);
        alpha *= f32((bits >> u32(clamp(dot.y, 0, 6))) & 1);
    }
    if (alpha <= 0.0) { discard; }
    return vec4<f32>(color.rgb, alpha);
}
