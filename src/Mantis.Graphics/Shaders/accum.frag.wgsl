struct AccumulationFrame {
    inverseViewProjection: mat4x4<f32>,
    eyeSoft: vec4<f32>,
}

@group(2) @binding(0)
var sceneDepthTexture: texture_2d<f32>;
@group(2) @binding(1)
var sceneDepthSampler: sampler;
var<private> gl_FragCoord_1: vec4<f32>;
var<private> footprint_1: vec2<f32>;
@group(3) @binding(0)
var<uniform> unnamed: AccumulationFrame;
var<private> world_1: vec3<f32>;
var<private> pixel: vec4<f32>;
var<private> value_1: vec4<f32>;

fn main_1() {
    var size: vec2<i32>;
    var texel: vec2<i32>;
    var depth: f32;
    var r: f32;
    var weight: f32;
    var ndc: vec2<f32>;
    var hit: vec4<f32>;
    var behind: f32;

    let _e25 = textureDimensions(sceneDepthTexture, 0i);
    size = vec2<i32>(_e25);
    let _e27 = gl_FragCoord_1;
    let _e30 = size;
    texel = min(vec2<i32>(_e27.xy), (_e30 - vec2(1i)));
    let _e34 = texel;
    let _e35 = textureLoad(sceneDepthTexture, _e34, 0i);
    depth = _e35.x;
    let _e38 = gl_FragCoord_1[2u];
    let _e39 = depth;
    if (_e38 > _e39) {
        discard;
    }
    let _e41 = footprint_1;
    let _e42 = footprint_1;
    r = clamp((1f - dot(_e41, _e42)), 0f, 1f);
    let _e46 = r;
    let _e47 = r;
    weight = (_e46 * _e47);
    let _e51 = unnamed.eyeSoft[3u];
    let _e53 = depth;
    if ((_e51 > 0f) && (_e53 < 1f)) {
        let _e56 = gl_FragCoord_1;
        let _e58 = size;
        ndc = (((_e56.xy / vec2<f32>(_e58)) * 2f) - vec2(1f));
        let _e65 = ndc[1u];
        ndc[1u] = -(_e65);
        let _e69 = unnamed.inverseViewProjection;
        let _e70 = ndc;
        let _e71 = depth;
        hit = (_e69 * vec4<f32>(_e70.x, _e70.y, _e71, 1f));
        let _e76 = hit;
        let _e79 = hit[3u];
        let _e83 = unnamed.eyeSoft;
        let _e86 = world_1;
        let _e88 = unnamed.eyeSoft;
        behind = (distance((_e76.xyz / vec3(_e79)), _e83.xyz) - distance(_e86, _e88.xyz));
        let _e92 = behind;
        let _e95 = unnamed.eyeSoft[3u];
        let _e98 = weight;
        weight = (_e98 * clamp((_e92 / _e95), 0f, 1f));
    }
    let _e100 = value_1;
    let _e101 = weight;
    pixel = (_e100 * _e101);
    return;
}

@fragment
fn main(@builtin(position) gl_FragCoord: vec4<f32>, @location(1) footprint: vec2<f32>, @location(2) world: vec3<f32>, @location(0) value: vec4<f32>) -> @location(0) vec4<f32> {
    gl_FragCoord_1 = gl_FragCoord;
    footprint_1 = footprint;
    world_1 = world;
    value_1 = value;
    main_1();
    let _e9 = pixel;
    return _e9;
}
