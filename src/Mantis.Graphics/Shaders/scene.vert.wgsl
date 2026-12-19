struct gl_PerVertex {
    @builtin(position) gl_Position: vec4<f32>,
    gl_PointSize: f32,
    gl_ClipDistance: array<f32, 1>,
    gl_CullDistance: array<f32, 1>,
}

struct Camera {
    viewProjection: mat4x4<f32>,
}

struct VertexOutput {
    @builtin(position) gl_Position: vec4<f32>,
    @location(0) member: vec4<f32>,
    @location(1) member_1: vec2<f32>,
}

var<private> unnamed: gl_PerVertex = gl_PerVertex(vec4<f32>(0f, 0f, 0f, 1f), 1f, array<f32, 1>(), array<f32, 1>());
@group(1) @binding(0)
var<uniform> unnamed_1: Camera;
var<private> model0_1: vec4<f32>;
var<private> model1_1: vec4<f32>;
var<private> model2_1: vec4<f32>;
var<private> model3_1: vec4<f32>;
var<private> position_1: vec3<f32>;
var<private> normal_1: vec3<f32>;
var<private> litColor: vec4<f32>;
var<private> color_1: vec4<f32>;
var<private> tint_1: vec4<f32>;
var<private> texCoord: vec2<f32>;
var<private> uv_1: vec2<f32>;

fn main_1() {
    var light: f32;
    var n: vec3<f32>;

    let _e27 = unnamed_1.viewProjection;
    let _e28 = model0_1;
    let _e29 = model1_1;
    let _e30 = model2_1;
    let _e31 = model3_1;
    let _e54 = position_1;
    unnamed.gl_Position = ((_e27 * mat4x4<f32>(vec4<f32>(_e28.x, _e28.y, _e28.z, _e28.w), vec4<f32>(_e29.x, _e29.y, _e29.z, _e29.w), vec4<f32>(_e30.x, _e30.y, _e30.z, _e30.w), vec4<f32>(_e31.x, _e31.y, _e31.z, _e31.w))) * vec4<f32>(_e54.x, _e54.y, _e54.z, 1f));
    light = 1f;
    let _e61 = normal_1;
    if any((_e61 != vec3<f32>(0f, 0f, 0f))) {
        let _e64 = model0_1;
        let _e65 = model1_1;
        let _e66 = model2_1;
        let _e67 = model3_1;
        let _e88 = mat4x4<f32>(vec4<f32>(_e64.x, _e64.y, _e64.z, _e64.w), vec4<f32>(_e65.x, _e65.y, _e65.z, _e65.w), vec4<f32>(_e66.x, _e66.y, _e66.z, _e66.w), vec4<f32>(_e67.x, _e67.y, _e67.z, _e67.w));
        let _e96 = normal_1;
        n = normalize((mat3x3<f32>(_e88[0].xyz, _e88[1].xyz, _e88[2].xyz) * _e96));
        let _e99 = n;
        light = (0.58f + (0.42f * max(dot(_e99, vec3<f32>(-0.4267896f, 0.8535792f, 0.29875273f)), 0f)));
    }
    let _e104 = color_1;
    let _e105 = tint_1;
    let _e107 = light;
    let _e108 = vec3(_e107);
    litColor = ((_e104 * _e105) * vec4<f32>(_e108.x, _e108.y, _e108.z, 1f));
    let _e114 = uv_1;
    texCoord = _e114;
    return;
}

@vertex
fn main(@location(4) model0_: vec4<f32>, @location(5) model1_: vec4<f32>, @location(6) model2_: vec4<f32>, @location(7) model3_: vec4<f32>, @location(0) position: vec3<f32>, @location(1) normal: vec3<f32>, @location(2) color: vec4<f32>, @location(8) tint: vec4<f32>, @location(3) uv: vec2<f32>) -> VertexOutput {
    model0_1 = model0_;
    model1_1 = model1_;
    model2_1 = model2_;
    model3_1 = model3_;
    position_1 = position;
    normal_1 = normal;
    color_1 = color;
    tint_1 = tint;
    uv_1 = uv;
    main_1();
    let _e22 = unnamed.gl_Position;
    let _e23 = litColor;
    let _e24 = texCoord;
    return VertexOutput(_e22, _e23, _e24);
}
