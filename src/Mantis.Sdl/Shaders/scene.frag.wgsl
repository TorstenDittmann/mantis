var<private> pixel: vec4<f32>;
@group(2) @binding(0)
var atlasTexture: texture_2d<f32>;
@group(2) @binding(1)
var atlasSampler: sampler;
var<private> texCoord_1: vec2<f32>;
var<private> litColor_1: vec4<f32>;

fn main_1() {
    let _e7 = texCoord_1;
    let _e8 = textureSample(atlasTexture, atlasSampler, _e7);
    let _e9 = litColor_1;
    pixel = (_e8 * _e9);
    let _e12 = pixel[3u];
    if (_e12 < 0.01f) {
        discard;
    }
    return;
}

@fragment
fn main(@location(1) texCoord: vec2<f32>, @location(0) litColor: vec4<f32>) -> @location(0) vec4<f32> {
    texCoord_1 = texCoord;
    litColor_1 = litColor;
    main_1();
    let _e5 = pixel;
    return _e5;
}
