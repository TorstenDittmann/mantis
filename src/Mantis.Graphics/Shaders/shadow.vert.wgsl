struct Camera {
    viewProjection: mat4x4<f32>,
    lightViewProjection: mat4x4<f32>,
    eyeTime: vec4<f32>,
    sunExposure: vec4<f32>,
    flash: vec4<f32>,
    haze: vec4<f32>,
    material: vec4<f32>,
    pbrBase: vec4<f32>,
    pbrEmissionNormal: vec4<f32>,
    pbrFactors: vec4<f32>,
    pbrRegion: vec4<f32>,
    pbrTransmission: vec4<f32>,
    pixelToNdc: vec4<f32>,
    pbrThin: vec4<f32>,
    pbrScatter: vec4<f32>,
    pbrFiber: vec4<f32>,
}

struct gl_PerVertex {
    @builtin(position) @invariant gl_Position: vec4<f32>,
    gl_PointSize: f32,
    gl_ClipDistance: array<f32, 1>,
    gl_CullDistance: array<f32, 1>,
}

var<private> model0_1: vec4<f32>;
var<private> model1_1: vec4<f32>;
var<private> model2_1: vec4<f32>;
var<private> model3_1: vec4<f32>;
var<private> position_1: vec3<f32>;
@group(1) @binding(0)
var<uniform> unnamed: Camera;
var<private> unnamed_1: gl_PerVertex = gl_PerVertex(vec4<f32>(0f, 0f, 0f, 1f), 1f, array<f32, 1>(), array<f32, 1>());
var<private> normal_1: vec3<f32>;
var<private> color_1: vec4<f32>;
var<private> uv_1: vec2<f32>;
var<private> tint_1: vec4<f32>;

fn main_1() {
    var p: vec3<f32>;
    var wave: f32;

    let _e33 = model0_1;
    let _e34 = model1_1;
    let _e35 = model2_1;
    let _e36 = model3_1;
    let _e58 = position_1;
    p = (mat4x4<f32>(vec4<f32>(_e33.x, _e33.y, _e33.z, _e33.w), vec4<f32>(_e34.x, _e34.y, _e34.z, _e34.w), vec4<f32>(_e35.x, _e35.y, _e35.z, _e35.w), vec4<f32>(_e36.x, _e36.y, _e36.z, _e36.w)) * vec4<f32>(_e58.x, _e58.y, _e58.z, 1f)).xyz;
    let _e67 = unnamed.material[0u];
    if (_e67 == 1f) {
        let _e71 = unnamed.eyeTime[3u];
        let _e73 = p;
        let _e78 = p[1u];
        wave = sin((((_e71 * 1.85f) + dot(_e73.xz, vec2<f32>(0.83f, 0.47f))) + (_e78 * 0.61f)));
        let _e82 = wave;
        let _e85 = p[1u];
        let _e90 = p;
        let _e92 = (_e90.xz + ((vec2<f32>(0.085f, 0.046f) * _e82) * clamp(((_e85 * 0.18f) + 0.16f), 0f, 1f)));
        p[0u] = _e92.x;
        p[2u] = _e92.y;
    }
    let _e98 = unnamed.lightViewProjection;
    let _e99 = p;
    unnamed_1.gl_Position = (_e98 * vec4<f32>(_e99.x, _e99.y, _e99.z, 1f));
    return;
}

@vertex
fn main(@location(4) model0_: vec4<f32>, @location(5) model1_: vec4<f32>, @location(6) model2_: vec4<f32>, @location(7) model3_: vec4<f32>, @location(0) position: vec3<f32>, @location(1) normal: vec3<f32>, @location(2) color: vec4<f32>, @location(3) uv: vec2<f32>, @location(8) tint: vec4<f32>) -> @builtin(position) @invariant vec4<f32> {
    model0_1 = model0_;
    model1_1 = model1_;
    model2_1 = model2_;
    model3_1 = model3_;
    position_1 = position;
    normal_1 = normal;
    color_1 = color;
    uv_1 = uv;
    tint_1 = tint;
    main_1();
    let _e20 = unnamed_1.gl_Position;
    return _e20;
}
