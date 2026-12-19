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
    @location(0) member_2: vec4<f32>,
    @location(1) member_3: vec4<f32>,
    @location(2) @interpolate(flat) member_4: vec4<f32>,
    @location(3) @interpolate(flat) member_5: vec4<f32>,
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
var<private> albedo: vec4<f32>;
var<private> color_1: vec4<f32>;
var<private> tint_1: vec4<f32>;
var<private> coord: vec4<f32>;
var<private> uv_1: vec2<f32>;
var<private> uv1_1: vec2<f32>;
var<private> baseFactor: vec4<f32>;
var<private> mapRegion: vec4<f32>;
var<private> normal_1: vec3<f32>;

fn sway_u0028_vf3_u003b_f1_u003b(p: ptr<function, vec3<f32>>, time: ptr<function, f32>) -> vec3<f32> {
    var wave: f32;

    let _e51 = (*time);
    let _e53 = (*p);
    let _e58 = (*p)[1u];
    wave = sin((((_e51 * 1.85f) + dot(_e53.xz, vec2<f32>(0.83f, 0.47f))) + (_e58 * 0.61f)));
    let _e62 = wave;
    let _e65 = (*p)[1u];
    let _e70 = (*p);
    let _e72 = (_e70.xz + ((vec2<f32>(0.085f, 0.046f) * _e62) * clamp(((_e65 * 0.18f) + 0.16f), 0f, 1f)));
    (*p)[0u] = _e72.x;
    (*p)[2u] = _e72.y;
    let _e77 = (*p);
    return _e77;
}

fn main_1() {
    var p_1: vec3<f32>;
    var q: vec3<f32>;
    var param: vec3<f32>;
    var param_1: f32;
    var param_2: vec3<f32>;
    var param_3: f32;
    var shaded: bool;
    var local: vec4<f32>;

    let _e56 = model0_1;
    let _e57 = model1_1;
    let _e58 = model2_1;
    let _e59 = model3_1;
    let _e81 = position_1;
    p_1 = (mat4x4<f32>(vec4<f32>(_e56.x, _e56.y, _e56.z, _e56.w), vec4<f32>(_e57.x, _e57.y, _e57.z, _e57.w), vec4<f32>(_e58.x, _e58.y, _e58.z, _e58.w), vec4<f32>(_e59.x, _e59.y, _e59.z, _e59.w)) * vec4<f32>(_e81.x, _e81.y, _e81.z, 1f)).xyz;
    let _e88 = previousModel0_1;
    let _e89 = previousModel1_1;
    let _e90 = previousModel2_1;
    let _e91 = previousModel3_1;
    let _e113 = previousPosition_1;
    q = (mat4x4<f32>(vec4<f32>(_e88.x, _e88.y, _e88.z, _e88.w), vec4<f32>(_e89.x, _e89.y, _e89.z, _e89.w), vec4<f32>(_e90.x, _e90.y, _e90.z, _e90.w), vec4<f32>(_e91.x, _e91.y, _e91.z, _e91.w)) * vec4<f32>(_e113.x, _e113.y, _e113.z, 1f)).xyz;
    let _e122 = unnamed.material[0u];
    if (_e122 == 1f) {
        let _e124 = p_1;
        param = _e124;
        let _e127 = unnamed.jitterTime[2u];
        param_1 = _e127;
        let _e128 = sway_u0028_vf3_u003b_f1_u003b((&param), (&param_1));
        p_1 = _e128;
        let _e129 = q;
        param_2 = _e129;
        let _e132 = unnamed.jitterTime[3u];
        param_3 = _e132;
        let _e133 = sway_u0028_vf3_u003b_f1_u003b((&param_2), (&param_3));
        q = _e133;
    }
    let _e135 = unnamed.viewProjection;
    let _e136 = p_1;
    currentClip = (_e135 * vec4<f32>(_e136.x, _e136.y, _e136.z, 1f));
    let _e143 = unnamed.previousViewProjection;
    let _e144 = q;
    previousClip = (_e143 * vec4<f32>(_e144.x, _e144.y, _e144.z, 1f));
    let _e152 = unnamed.material[0u];
    if (_e152 == 7f) {
        let _e155 = currentClip[3u];
        currentClip[2u] = _e155;
        let _e158 = previousClip[3u];
        previousClip[2u] = _e158;
    }
    let _e160 = currentClip;
    unnamed_1.gl_Position = _e160;
    let _e163 = unnamed.jitterTime;
    let _e166 = currentClip[3u];
    let _e169 = unnamed_1.gl_Position;
    let _e171 = (_e169.xy + (_e163.xy * _e166));
    unnamed_1.gl_Position[0u] = _e171.x;
    unnamed_1.gl_Position[1u] = _e171.y;
    let _e180 = unnamed.pbrRegion[3u];
    shaded = ((i32(_e180) & 32i) != 0i);
    let _e184 = shaded;
    if _e184 {
        let _e185 = color_1;
        local = _e185;
    } else {
        let _e186 = color_1;
        let _e187 = tint_1;
        local = (_e186 * _e187);
    }
    let _e189 = local;
    albedo = _e189;
    let _e190 = uv_1;
    let _e191 = uv1_1;
    coord = vec4<f32>(_e190.x, _e190.y, _e191.x, _e191.y);
    let _e198 = unnamed.pbrBase;
    baseFactor = _e198;
    let _e200 = unnamed.pbrRegion;
    mapRegion = _e200;
    let _e201 = model0_1;
    let _e202 = model1_1;
    let _e203 = model2_1;
    let _e204 = model3_1;
    let _e225 = mat4x4<f32>(vec4<f32>(_e201.x, _e201.y, _e201.z, _e201.w), vec4<f32>(_e202.x, _e202.y, _e202.z, _e202.w), vec4<f32>(_e203.x, _e203.y, _e203.z, _e203.w), vec4<f32>(_e204.x, _e204.y, _e204.z, _e204.w));
    if (determinant(mat3x3<f32>(_e225[0].xyz, _e225[1].xyz, _e225[2].xyz)) < 0f) {
        let _e236 = mapRegion[3u];
        mapRegion[3u] = (_e236 + 8f);
    }
    return;
}

@vertex
fn main(@location(4) model0_: vec4<f32>, @location(5) model1_: vec4<f32>, @location(6) model2_: vec4<f32>, @location(7) model3_: vec4<f32>, @location(0) position: vec3<f32>, @location(10) previousModel0_: vec4<f32>, @location(11) previousModel1_: vec4<f32>, @location(12) previousModel2_: vec4<f32>, @location(13) previousModel3_: vec4<f32>, @location(9) previousPosition: vec3<f32>, @location(2) color: vec4<f32>, @location(8) tint: vec4<f32>, @location(3) uv: vec2<f32>, @location(14) uv1_: vec2<f32>, @location(1) normal: vec3<f32>) -> VertexOutput {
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
    color_1 = color;
    tint_1 = tint;
    uv_1 = uv;
    uv1_1 = uv1_;
    normal_1 = normal;
    main_1();
    let _e38 = currentClip;
    let _e39 = previousClip;
    let _e40 = unnamed_1.gl_Position;
    let _e41 = albedo;
    let _e42 = coord;
    let _e43 = baseFactor;
    let _e44 = mapRegion;
    return VertexOutput(_e38, _e39, _e40, _e41, _e42, _e43, _e44);
}
