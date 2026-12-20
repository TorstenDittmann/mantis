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

    let _e52 = (*time);
    let _e54 = (*p);
    let _e59 = (*p)[1u];
    wave = sin((((_e52 * 1.85f) + dot(_e54.xz, vec2<f32>(0.83f, 0.47f))) + (_e59 * 0.61f)));
    let _e63 = wave;
    let _e66 = (*p)[1u];
    let _e71 = (*p);
    let _e73 = (_e71.xz + ((vec2<f32>(0.085f, 0.046f) * _e63) * clamp(((_e66 * 0.18f) + 0.16f), 0f, 1f)));
    (*p)[0u] = _e73.x;
    (*p)[2u] = _e73.y;
    let _e78 = (*p);
    return _e78;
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

    let _e57 = model0_1;
    let _e58 = model1_1;
    let _e59 = model2_1;
    let _e60 = model3_1;
    let _e82 = position_1;
    p_1 = (mat4x4<f32>(vec4<f32>(_e57.x, _e57.y, _e57.z, _e57.w), vec4<f32>(_e58.x, _e58.y, _e58.z, _e58.w), vec4<f32>(_e59.x, _e59.y, _e59.z, _e59.w), vec4<f32>(_e60.x, _e60.y, _e60.z, _e60.w)) * vec4<f32>(_e82.x, _e82.y, _e82.z, 1f)).xyz;
    let _e89 = previousModel0_1;
    let _e90 = previousModel1_1;
    let _e91 = previousModel2_1;
    let _e92 = previousModel3_1;
    let _e114 = previousPosition_1;
    q = (mat4x4<f32>(vec4<f32>(_e89.x, _e89.y, _e89.z, _e89.w), vec4<f32>(_e90.x, _e90.y, _e90.z, _e90.w), vec4<f32>(_e91.x, _e91.y, _e91.z, _e91.w), vec4<f32>(_e92.x, _e92.y, _e92.z, _e92.w)) * vec4<f32>(_e114.x, _e114.y, _e114.z, 1f)).xyz;
    let _e123 = unnamed.material[0u];
    if (_e123 == 1f) {
        let _e125 = p_1;
        param = _e125;
        let _e128 = unnamed.jitterTime[2u];
        param_1 = _e128;
        let _e129 = sway_u0028_vf3_u003b_f1_u003b((&param), (&param_1));
        p_1 = _e129;
        let _e130 = q;
        param_2 = _e130;
        let _e133 = unnamed.jitterTime[3u];
        param_3 = _e133;
        let _e134 = sway_u0028_vf3_u003b_f1_u003b((&param_2), (&param_3));
        q = _e134;
    }
    let _e136 = unnamed.viewProjection;
    let _e137 = p_1;
    currentClip = (_e136 * vec4<f32>(_e137.x, _e137.y, _e137.z, 1f));
    let _e144 = unnamed.previousViewProjection;
    let _e145 = q;
    previousClip = (_e144 * vec4<f32>(_e145.x, _e145.y, _e145.z, 1f));
    let _e153 = unnamed.material[0u];
    if (_e153 == 7f) {
        let _e156 = currentClip[3u];
        currentClip[2u] = _e156;
        let _e159 = previousClip[3u];
        previousClip[2u] = _e159;
    }
    let _e161 = currentClip;
    unnamed_1.gl_Position = _e161;
    let _e164 = unnamed.jitterTime;
    let _e167 = currentClip[3u];
    let _e170 = unnamed_1.gl_Position;
    let _e172 = (_e170.xy + (_e164.xy * _e167));
    unnamed_1.gl_Position[0u] = _e172.x;
    unnamed_1.gl_Position[1u] = _e172.y;
    let _e181 = unnamed.material[2u];
    if (_e181 > 0f) {
        let _e184 = unnamed.rasterProjection;
        let _e185 = p_1;
        unnamed_1.gl_Position = (_e184 * vec4<f32>(_e185.x, _e185.y, _e185.z, 1f));
    }
    let _e194 = unnamed.pbrRegion[3u];
    shaded = ((i32(_e194) & 32i) != 0i);
    let _e198 = shaded;
    if _e198 {
        let _e199 = color_1;
        local = _e199;
    } else {
        let _e200 = color_1;
        let _e201 = tint_1;
        local = (_e200 * _e201);
    }
    let _e203 = local;
    albedo = _e203;
    let _e204 = uv_1;
    let _e205 = uv1_1;
    coord = vec4<f32>(_e204.x, _e204.y, _e205.x, _e205.y);
    let _e212 = unnamed.pbrBase;
    baseFactor = _e212;
    let _e214 = unnamed.pbrRegion;
    mapRegion = _e214;
    let _e215 = model0_1;
    let _e216 = model1_1;
    let _e217 = model2_1;
    let _e218 = model3_1;
    let _e239 = mat4x4<f32>(vec4<f32>(_e215.x, _e215.y, _e215.z, _e215.w), vec4<f32>(_e216.x, _e216.y, _e216.z, _e216.w), vec4<f32>(_e217.x, _e217.y, _e217.z, _e217.w), vec4<f32>(_e218.x, _e218.y, _e218.z, _e218.w));
    if (determinant(mat3x3<f32>(_e239[0].xyz, _e239[1].xyz, _e239[2].xyz)) < 0f) {
        let _e250 = mapRegion[3u];
        mapRegion[3u] = (_e250 + 8f);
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
