struct Motion {
    viewProjection: mat4x4<f32>,
    previousViewProjection: mat4x4<f32>,
    jitterTime: vec4<f32>,
    material: vec4<f32>,
    pbrBase: vec4<f32>,
    pbrRegion: vec4<f32>,
    eyes: array<vec4<f32>, 2>,
}

struct gl_PerVertex {
    @builtin(position) gl_Position: vec4<f32>,
    gl_PointSize: f32,
    gl_ClipDistance: array<f32, 1>,
    gl_CullDistance: array<f32, 1>,
}

struct VertexOutput {
    @location(4) member: vec4<f32>,
    @location(5) member_1: vec4<f32>,
    @builtin(position) gl_Position: vec4<f32>,
}

var<private> model0_1: vec4<f32>;
var<private> model1_1: vec4<f32>;
var<private> model2_1: vec4<f32>;
var<private> model3_1: vec4<f32>;
var<private> position_1: vec3<f32>;
var<private> previousModel0_1: vec4<f32>;
var<private> previousModel1_1: vec4<f32>;
var<private> previousModel2_1: vec4<f32>;
var<private> previousModel3_1: vec4<f32>;
var<private> previousPosition_1: vec3<f32>;
@group(1) @binding(0)
var<uniform> unnamed: Motion;
var<private> currentClip: vec4<f32>;
var<private> previousClip: vec4<f32>;
var<private> unnamed_1: gl_PerVertex = gl_PerVertex(vec4<f32>(0f, 0f, 0f, 1f), 1f, array<f32, 1>(), array<f32, 1>());
var<private> normal_1: vec3<f32>;
var<private> color_1: vec4<f32>;
var<private> uv_1: vec2<f32>;
var<private> tint_1: vec4<f32>;

fn sway_u0028_vf3_u003b_f1_u003b(p: ptr<function, vec3<f32>>, time: ptr<function, f32>) -> vec3<f32> {
    var wave: f32;

    let _e42 = (*time);
    let _e44 = (*p);
    let _e49 = (*p)[1u];
    wave = sin((((_e42 * 1.85f) + dot(_e44.xz, vec2<f32>(0.83f, 0.47f))) + (_e49 * 0.61f)));
    let _e53 = wave;
    let _e56 = (*p)[1u];
    let _e61 = (*p);
    let _e63 = (_e61.xz + ((vec2<f32>(0.085f, 0.046f) * _e53) * clamp(((_e56 * 0.18f) + 0.16f), 0f, 1f)));
    (*p)[0u] = _e63.x;
    (*p)[2u] = _e63.y;
    let _e68 = (*p);
    return _e68;
}

fn main_1() {
    var p_1: vec3<f32>;
    var q: vec3<f32>;
    var param: vec3<f32>;
    var param_1: f32;
    var param_2: vec3<f32>;
    var param_3: f32;

    let _e45 = model0_1;
    let _e46 = model1_1;
    let _e47 = model2_1;
    let _e48 = model3_1;
    let _e70 = position_1;
    p_1 = (mat4x4<f32>(vec4<f32>(_e45.x, _e45.y, _e45.z, _e45.w), vec4<f32>(_e46.x, _e46.y, _e46.z, _e46.w), vec4<f32>(_e47.x, _e47.y, _e47.z, _e47.w), vec4<f32>(_e48.x, _e48.y, _e48.z, _e48.w)) * vec4<f32>(_e70.x, _e70.y, _e70.z, 1f)).xyz;
    let _e77 = previousModel0_1;
    let _e78 = previousModel1_1;
    let _e79 = previousModel2_1;
    let _e80 = previousModel3_1;
    let _e102 = previousPosition_1;
    q = (mat4x4<f32>(vec4<f32>(_e77.x, _e77.y, _e77.z, _e77.w), vec4<f32>(_e78.x, _e78.y, _e78.z, _e78.w), vec4<f32>(_e79.x, _e79.y, _e79.z, _e79.w), vec4<f32>(_e80.x, _e80.y, _e80.z, _e80.w)) * vec4<f32>(_e102.x, _e102.y, _e102.z, 1f)).xyz;
    let _e111 = unnamed.material[0u];
    if (_e111 == 1f) {
        let _e113 = p_1;
        param = _e113;
        let _e116 = unnamed.jitterTime[2u];
        param_1 = _e116;
        let _e117 = sway_u0028_vf3_u003b_f1_u003b((&param), (&param_1));
        p_1 = _e117;
        let _e118 = q;
        param_2 = _e118;
        let _e121 = unnamed.jitterTime[3u];
        param_3 = _e121;
        let _e122 = sway_u0028_vf3_u003b_f1_u003b((&param_2), (&param_3));
        q = _e122;
    }
    let _e124 = unnamed.viewProjection;
    let _e125 = p_1;
    currentClip = (_e124 * vec4<f32>(_e125.x, _e125.y, _e125.z, 1f));
    let _e132 = unnamed.previousViewProjection;
    let _e133 = q;
    previousClip = (_e132 * vec4<f32>(_e133.x, _e133.y, _e133.z, 1f));
    let _e141 = unnamed.material[0u];
    if (_e141 == 7f) {
        let _e144 = currentClip[3u];
        currentClip[2u] = _e144;
        let _e147 = previousClip[3u];
        previousClip[2u] = _e147;
    }
    let _e149 = currentClip;
    unnamed_1.gl_Position = _e149;
    let _e152 = unnamed.jitterTime;
    let _e155 = currentClip[3u];
    let _e158 = unnamed_1.gl_Position;
    let _e160 = (_e158.xy + (_e152.xy * _e155));
    unnamed_1.gl_Position[0u] = _e160.x;
    unnamed_1.gl_Position[1u] = _e160.y;
    return;
}

@vertex
fn main(@location(4) model0_: vec4<f32>, @location(5) model1_: vec4<f32>, @location(6) model2_: vec4<f32>, @location(7) model3_: vec4<f32>, @location(0) position: vec3<f32>, @location(10) previousModel0_: vec4<f32>, @location(11) previousModel1_: vec4<f32>, @location(12) previousModel2_: vec4<f32>, @location(13) previousModel3_: vec4<f32>, @location(9) previousPosition: vec3<f32>, @location(1) normal: vec3<f32>, @location(2) color: vec4<f32>, @location(3) uv: vec2<f32>, @location(8) tint: vec4<f32>) -> VertexOutput {
    model0_1 = model0_;
    model1_1 = model1_;
    model2_1 = model2_;
    model3_1 = model3_;
    position_1 = position;
    previousModel0_1 = previousModel0_;
    previousModel1_1 = previousModel1_;
    previousModel2_1 = previousModel2_;
    previousModel3_1 = previousModel3_;
    previousPosition_1 = previousPosition;
    normal_1 = normal;
    color_1 = color;
    uv_1 = uv;
    tint_1 = tint;
    main_1();
    let _e32 = currentClip;
    let _e33 = previousClip;
    let _e34 = unnamed_1.gl_Position;
    return VertexOutput(_e32, _e33, _e34);
}
