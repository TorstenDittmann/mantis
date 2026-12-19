struct gl_PerVertex {
    @builtin(position) gl_Position: vec4<f32>,
    gl_PointSize: f32,
    gl_ClipDistance: array<f32, 1>,
    gl_CullDistance: array<f32, 1>,
}

struct Accumulation {
    viewProjection: mat4x4<f32>,
    eyeTime: vec4<f32>,
}

struct VertexOutput {
    @location(0) member: vec4<f32>,
    @builtin(position) gl_Position: vec4<f32>,
    @location(1) member_1: vec2<f32>,
    @location(2) member_2: vec3<f32>,
}

var<private> model0_1: vec4<f32>;
var<private> model1_1: vec4<f32>;
var<private> model2_1: vec4<f32>;
var<private> model3_1: vec4<f32>;
var<private> position_1: vec3<f32>;
var<private> value: vec4<f32>;
var<private> color_1: vec4<f32>;
var<private> tint_1: vec4<f32>;
var<private> unnamed: gl_PerVertex = gl_PerVertex(vec4<f32>(0f, 0f, 0f, 1f), 1f, array<f32, 1>(), array<f32, 1>());
@group(1) @binding(0)
var<uniform> unnamed_1: Accumulation;
var<private> footprint: vec2<f32>;
var<private> uv_1: vec2<f32>;
var<private> world: vec3<f32>;
var<private> normal_1: vec3<f32>;

fn main_1() {
    var p: vec4<f32>;

    let _e20 = model0_1;
    let _e21 = model1_1;
    let _e22 = model2_1;
    let _e23 = model3_1;
    let _e45 = position_1;
    p = (mat4x4<f32>(vec4<f32>(_e20.x, _e20.y, _e20.z, _e20.w), vec4<f32>(_e21.x, _e21.y, _e21.z, _e21.w), vec4<f32>(_e22.x, _e22.y, _e22.z, _e22.w), vec4<f32>(_e23.x, _e23.y, _e23.z, _e23.w)) * vec4<f32>(_e45.x, _e45.y, _e45.z, 1f));
    let _e51 = color_1;
    let _e52 = tint_1;
    value = (_e51 * _e52);
    let _e55 = unnamed_1.viewProjection;
    let _e56 = p;
    unnamed.gl_Position = (_e55 * _e56);
    let _e59 = uv_1;
    footprint = ((_e59 * 2f) - vec2(1f));
    let _e63 = p;
    world = _e63.xyz;
    return;
}

@vertex
fn main(@location(4) model0_: vec4<f32>, @location(5) model1_: vec4<f32>, @location(6) model2_: vec4<f32>, @location(7) model3_: vec4<f32>, @location(0) position: vec3<f32>, @location(2) color: vec4<f32>, @location(8) tint: vec4<f32>, @location(3) uv: vec2<f32>, @location(1) normal: vec3<f32>) -> VertexOutput {
    model0_1 = model0_;
    model1_1 = model1_;
    model2_1 = model2_;
    model3_1 = model3_;
    position_1 = position;
    color_1 = color;
    tint_1 = tint;
    uv_1 = uv;
    normal_1 = normal;
    main_1();
    let _e23 = value;
    let _e24 = unnamed.gl_Position;
    let _e25 = footprint;
    let _e26 = world;
    return VertexOutput(_e23, _e24, _e25, _e26);
}
