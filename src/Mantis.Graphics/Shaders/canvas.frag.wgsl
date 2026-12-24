// Every texel of the canvas covers the same whole number of window pixels, so no edge can blur or open.
@group(2) @binding(0)
var picture: texture_2d<f32>;
@group(2) @binding(1)
var pictureSampler: sampler;

@fragment
fn main(@builtin(position) position: vec4<f32>, @location(0) @interpolate(flat) area: vec4<f32>,
        @location(1) @interpolate(flat) view: vec4<f32>, @location(2) @interpolate(flat) bars: vec4<f32>) -> @location(0) vec4<f32> {
    let at = position.xy - area.xy;
    if (at.x < 0.0 || at.y < 0.0 || at.x >= area.z || at.y >= area.w) { return bars; }
    let size = vec2<f32>(textureDimensions(picture));
    if (view.w == 0.0) {
        let texel = vec2<i32>((floor(at) + floor(view.xy)) / view.z);
        return textureLoad(picture, min(texel, vec2<i32>(size) - 1), 0);
    }
    // A window below the size of the view. Four soft samples cover the texels of a pixel down to a quarter of the size.
    let step = 0.25 / view.z;
    let middle = at / view.z;
    var sum = vec4<f32>(0.0);
    for (var i = 0; i < 4; i++) {
        let corner = vec2<f32>(f32(i & 1), f32(i >> 1)) * 2.0 - 1.0;
        sum += textureSampleLevel(picture, pictureSampler, (middle + corner * step) / size, 0.0);
    }
    return sum / 4.0;
}
