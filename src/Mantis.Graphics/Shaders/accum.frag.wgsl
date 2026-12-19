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

    let _e26 = textureDimensions(sceneDepthTexture, 0i);
    size = vec2<i32>(_e26);
    let _e28 = gl_FragCoord_1;
    let _e31 = size;
    texel = min(vec2<i32>(_e28.xy), (_e31 - vec2(1i)));
    let _e35 = texel;
    let _e36 = textureLoad(sceneDepthTexture, _e35, 0i);
    depth = _e36.x;
    let _e39 = gl_FragCoord_1[2u];
    let _e40 = depth;
    if (_e39 > _e40) {
        discard;
    }
    let _e42 = footprint_1;
    let _e43 = footprint_1;
    r = clamp((1f - dot(_e42, _e43)), 0f, 1f);
    let _e47 = r;
    let _e48 = r;
    weight = (_e47 * _e48);
    let _e52 = unnamed.eyeSoft[3u];
    let _e54 = depth;
    if ((_e52 > 0f) && (_e54 < 0.9999998f)) {
        let _e57 = gl_FragCoord_1;
        let _e59 = size;
        ndc = (((_e57.xy / vec2<f32>(_e59)) * 2f) - vec2(1f));
        let _e66 = ndc[1u];
        ndc[1u] = -(_e66);
        let _e70 = unnamed.inverseViewProjection;
        let _e71 = ndc;
        let _e72 = depth;
        hit = (_e70 * vec4<f32>(_e71.x, _e71.y, _e72, 1f));
        let _e77 = hit;
        let _e80 = hit[3u];
        let _e84 = unnamed.eyeSoft;
        let _e87 = world_1;
        let _e89 = unnamed.eyeSoft;
        behind = (distance((_e77.xyz / vec3(_e80)), _e84.xyz) - distance(_e87, _e89.xyz));
        let _e93 = behind;
        let _e96 = unnamed.eyeSoft[3u];
        let _e99 = weight;
        weight = (_e99 * clamp((_e93 / _e96), 0f, 1f));
    }
    let _e101 = value_1;
    let _e102 = weight;
    pixel = (_e101 * _e102);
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
