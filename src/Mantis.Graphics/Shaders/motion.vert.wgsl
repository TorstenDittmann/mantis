struct Motion {
    viewProjection: mat4x4<f32>,
    previousViewProjection: mat4x4<f32>,
    jitterTime: vec4<f32>,
    material: vec4<f32>,
    pbrBase: vec4<f32>,
    pbrRegion: vec4<f32>,
    eyes: array<vec4<f32>, 2>,
    rasterProjection: mat4x4<f32>,
}

struct gl_PerVertex {
    @builtin(position) @invariant gl_Position: vec4<f32>,
    gl_PointSize: f32,
    gl_ClipDistance: array<f32, 1>,
    gl_CullDistance: array<f32, 1>,
}

struct VertexOutput {
    @location(4) member: vec4<f32>,
    @location(5) member_1: vec4<f32>,
    @builtin(position) @invariant gl_Position: vec4<f32>,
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

    let _e43 = (*time);
    let _e45 = (*p);
    let _e50 = (*p)[1u];
    wave = sin((((_e43 * 1.85f) + dot(_e45.xz, vec2<f32>(0.83f, 0.47f))) + (_e50 * 0.61f)));
    let _e54 = wave;
    let _e57 = (*p)[1u];
    let _e62 = (*p);
    let _e64 = (_e62.xz + ((vec2<f32>(0.085f, 0.046f) * _e54) * clamp(((_e57 * 0.18f) + 0.16f), 0f, 1f)));
    (*p)[0u] = _e64.x;
    (*p)[2u] = _e64.y;
    let _e69 = (*p);
    return _e69;
}

fn main_1() {
    var p_1: vec3<f32>;
    var q: vec3<f32>;
    var param: vec3<f32>;
    var param_1: f32;
    var param_2: vec3<f32>;
    var param_3: f32;

    let _e46 = model0_1;
    let _e47 = model1_1;
    let _e48 = model2_1;
    let _e49 = model3_1;
    let _e71 = position_1;
    p_1 = (mat4x4<f32>(vec4<f32>(_e46.x, _e46.y, _e46.z, _e46.w), vec4<f32>(_e47.x, _e47.y, _e47.z, _e47.w), vec4<f32>(_e48.x, _e48.y, _e48.z, _e48.w), vec4<f32>(_e49.x, _e49.y, _e49.z, _e49.w)) * vec4<f32>(_e71.x, _e71.y, _e71.z, 1f)).xyz;
    let _e78 = previousModel0_1;
    let _e79 = previousModel1_1;
    let _e80 = previousModel2_1;
    let _e81 = previousModel3_1;
    let _e103 = previousPosition_1;
    q = (mat4x4<f32>(vec4<f32>(_e78.x, _e78.y, _e78.z, _e78.w), vec4<f32>(_e79.x, _e79.y, _e79.z, _e79.w), vec4<f32>(_e80.x, _e80.y, _e80.z, _e80.w), vec4<f32>(_e81.x, _e81.y, _e81.z, _e81.w)) * vec4<f32>(_e103.x, _e103.y, _e103.z, 1f)).xyz;
    let _e112 = unnamed.material[0u];
    if (_e112 == 1f) {
        let _e114 = p_1;
        param = _e114;
        let _e117 = unnamed.jitterTime[2u];
        param_1 = _e117;
        let _e118 = sway_u0028_vf3_u003b_f1_u003b((&param), (&param_1));
        p_1 = _e118;
        let _e119 = q;
        param_2 = _e119;
        let _e122 = unnamed.jitterTime[3u];
        param_3 = _e122;
        let _e123 = sway_u0028_vf3_u003b_f1_u003b((&param_2), (&param_3));
        q = _e123;
    }
    let _e125 = unnamed.viewProjection;
    let _e126 = p_1;
    currentClip = (_e125 * vec4<f32>(_e126.x, _e126.y, _e126.z, 1f));
    let _e133 = unnamed.previousViewProjection;
    let _e134 = q;
    previousClip = (_e133 * vec4<f32>(_e134.x, _e134.y, _e134.z, 1f));
    let _e142 = unnamed.material[0u];
    if (_e142 == 7f) {
        let _e145 = currentClip[3u];
        currentClip[2u] = _e145;
        let _e148 = previousClip[3u];
        previousClip[2u] = _e148;
    }
    let _e150 = currentClip;
    unnamed_1.gl_Position = _e150;
    let _e153 = unnamed.jitterTime;
    let _e156 = currentClip[3u];
    let _e159 = unnamed_1.gl_Position;
    let _e161 = (_e159.xy + (_e153.xy * _e156));
    unnamed_1.gl_Position[0u] = _e161.x;
    unnamed_1.gl_Position[1u] = _e161.y;
    let _e170 = unnamed.material[2u];
    if (_e170 > 0f) {
        let _e173 = unnamed.rasterProjection;
        let _e174 = p_1;
        unnamed_1.gl_Position = (_e173 * vec4<f32>(_e174.x, _e174.y, _e174.z, 1f));
    }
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
