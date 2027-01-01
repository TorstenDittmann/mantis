// See sprite.vert.wgsl. Colors multiply as display values, like in the programs that draw such art, and leave
// premultiplied, so one blend state mixes and adds.
@group(2) @binding(0)
var image: texture_2d<f32>;
@group(2) @binding(1)
var imageSampler: sampler;
@group(2) @binding(2)
var lightMap: texture_2d<f32>;
@group(2) @binding(3)
var lightSampler: sampler;

@fragment
fn main(@builtin(position) position: vec4<f32>, @location(0) texel: vec2<f32>, @location(1) @interpolate(flat) inside: vec4<f32>,
        @location(2) @interpolate(flat) tint: vec4<f32>, @location(3) @interpolate(flat) look: vec4<f32>) -> @location(0) vec4<f32> {
    let at = clamp(texel, inside.xy, inside.zw) / vec2<f32>(textureDimensions(image));
    let texture = textureSampleLevel(image, imageSampler, at, 0.0);
    let alpha = texture.a * tint.a;
    if (alpha <= 0.0) { discard; }
    // A lit sprite draws into a target the size of its light map. Screen sprites and
    // canvases without lighting have a zero light factor and a single white texel.
    var light = vec3<f32>(1.0);
    if (look.x != 0.0) {
        light = textureLoad(lightMap, vec2<i32>(position.xy), 0).rgb;
    }
    let color = mix(texture.rgb, vec3<f32>(1.0), look.y) * tint.rgb * mix(vec3<f32>(1.0), light, look.x);
    return vec4<f32>(clamp(color, vec3<f32>(0.0), vec3<f32>(1.0)) * alpha, alpha * (1.0 - look.z));
}
