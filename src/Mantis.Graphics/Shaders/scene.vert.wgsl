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
    var m: mat3x3<f32>;
    var lengths: vec3<f32>;
    var n: vec3<f32>;

    let _e33 = unnamed_1.viewProjection;
    let _e34 = model0_1;
    let _e35 = model1_1;
    let _e36 = model2_1;
    let _e37 = model3_1;
    let _e60 = position_1;
    unnamed.gl_Position = ((_e33 * mat4x4<f32>(vec4<f32>(_e34.x, _e34.y, _e34.z, _e34.w), vec4<f32>(_e35.x, _e35.y, _e35.z, _e35.w), vec4<f32>(_e36.x, _e36.y, _e36.z, _e36.w), vec4<f32>(_e37.x, _e37.y, _e37.z, _e37.w))) * vec4<f32>(_e60.x, _e60.y, _e60.z, 1f));
    light = 1f;
    let _e67 = normal_1;
    if any((_e67 != vec3<f32>(0f, 0f, 0f))) {
        let _e70 = model0_1;
        let _e71 = model1_1;
        let _e72 = model2_1;
        let _e73 = model3_1;
        let _e94 = mat4x4<f32>(vec4<f32>(_e70.x, _e70.y, _e70.z, _e70.w), vec4<f32>(_e71.x, _e71.y, _e71.z, _e71.w), vec4<f32>(_e72.x, _e72.y, _e72.z, _e72.w), vec4<f32>(_e73.x, _e73.y, _e73.z, _e73.w));
        m = mat3x3<f32>(_e94[0].xyz, _e94[1].xyz, _e94[2].xyz);
        let _e103 = m[0];
        let _e105 = m[0];
        let _e108 = m[1];
        let _e110 = m[1];
        let _e113 = m[2];
        let _e115 = m[2];
        lengths = vec3<f32>(dot(_e103, _e105), dot(_e108, _e110), dot(_e113, _e115));
        let _e118 = m;
        let _e119 = normal_1;
        let _e120 = lengths;
        n = normalize((_e118 * (_e119 / max(_e120, vec3<f32>(0.0000001f, 0.0000001f, 0.0000001f)))));
        let _e125 = n;
        light = (0.58f + (0.42f * max(dot(_e125, vec3<f32>(-0.4267896f, 0.8535792f, 0.29875273f)), 0f)));
    }
    let _e130 = color_1;
    let _e131 = tint_1;
    let _e133 = light;
    let _e134 = vec3(_e133);
    litColor = ((_e130 * _e131) * vec4<f32>(_e134.x, _e134.y, _e134.z, 1f));
    let _e140 = uv_1;
    texCoord = _e140;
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
