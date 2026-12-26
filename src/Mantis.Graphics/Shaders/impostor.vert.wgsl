struct Vertex {
    position: vec3<f32>,
    normal: vec3<f32>,
    color: vec4<f32>,
}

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
    pbrLayers: vec4<f32>,
    impostorCenter: vec4<f32>,
    impostorShape: vec4<f32>,
    impostorTile: vec4<f32>,
    impostorSway: vec4<f32>,
    impostorSeason: vec4<f32>,
}

struct gl_PerVertex {
    @builtin(position) @invariant gl_Position: vec4<f32>,
    gl_PointSize: f32,
    gl_ClipDistance: array<f32, 1>,
    gl_CullDistance: array<f32, 1>,
}

struct MantisWind {
    mantisWind: array<vec4<f32>, 86>,
}

struct VertexOutput {
    @location(8) @interpolate(flat) member: vec4<f32>,
    @location(9) @interpolate(flat) member_1: vec4<f32>,
    @location(10) @interpolate(flat) member_2: vec4<f32>,
    @location(11) @interpolate(flat) member_3: vec4<f32>,
    @location(12) @interpolate(flat) member_4: vec4<f32>,
    @location(14) @interpolate(flat) member_5: vec4<f32>,
    @location(7) @interpolate(flat) member_6: vec4<f32>,
    @location(0) @interpolate(flat) member_7: vec3<f32>,
    @location(1) member_8: vec3<f32>,
    @location(2) member_9: vec3<f32>,
    @location(3) @interpolate(flat) member_10: vec4<f32>,
    @location(4) @interpolate(flat) member_11: vec4<f32>,
    @location(5) @interpolate(flat) member_12: vec4<f32>,
    @builtin(position) @invariant gl_Position: vec4<f32>,
    @location(6) member_13: vec4<f32>,
}

@group(1) @binding(0)
var<uniform> unnamed: Camera;
var<private> tint_1: vec4<f32>;
var<private> model0_1: vec4<f32>;
var<private> model1_1: vec4<f32>;
var<private> model2_1: vec4<f32>;
var<private> model3_1: vec4<f32>;
var<private> uv_1: vec2<f32>;
var<private> view0_: vec4<f32>;
var<private> view1_: vec4<f32>;
var<private> view2_: vec4<f32>;
var<private> viewColumns: vec4<f32>;
var<private> viewRows: vec4<f32>;
var<private> cardAutumn: vec4<f32>;
var<private> cardEye: vec4<f32>;
var<private> instanceTint: vec3<f32>;
var<private> cardWorld: vec3<f32>;
var<private> swayed: vec3<f32>;
var<private> turn0_: vec4<f32>;
var<private> turn1_: vec4<f32>;
var<private> turn2_: vec4<f32>;
var<private> unnamed_1: gl_PerVertex = gl_PerVertex(vec4<f32>(0f, 0f, 0f, 1f), 1f, array<f32, 1>(), array<f32, 1>());
var<private> cardPlace: vec4<f32>;
@group(1) @binding(2)
var<uniform> unnamed_2: MantisWind;
var<private> position_4: vec3<f32>;
var<private> normal_1: vec3<f32>;
var<private> color_1: vec4<f32>;

fn mantisWindHash_u0028_vi2_u003b_u1_u003b(cell: ptr<function, vec2<i32>>, seed: ptr<function, u32>) -> f32 {
    var h: u32;

    let _e123 = (*seed);
    let _e126 = (*cell)[0u];
    let _e131 = (*cell)[1u];
    h = (((_e123 * 2654435761u) ^ (bitcast<u32>(_e126) * 2246822519u)) ^ (bitcast<u32>(_e131) * 3266489917u));
    let _e135 = h;
    let _e138 = h;
    h = (_e138 ^ (_e135 >> u32(16i)));
    let _e140 = h;
    h = (_e140 * 2146121005u);
    let _e142 = h;
    let _e145 = h;
    h = (_e145 ^ (_e142 >> u32(15i)));
    let _e147 = h;
    h = (_e147 * 2221713035u);
    let _e149 = h;
    let _e152 = h;
    h = (_e152 ^ (_e149 >> u32(16i)));
    let _e154 = h;
    return (f32((_e154 >> u32(8i))) / 16777216f);
}

fn mantisWindNoise_u0028_vf2_u003b_i1_u003b_u1_u003b(p: ptr<function, vec2<f32>>, mask: ptr<function, i32>, seed_1: ptr<function, u32>) -> f32 {
    var q: vec2<f32>;
    var f: vec2<f32>;
    var a: vec2<i32>;
    var b: vec2<i32>;
    var param: vec2<i32>;
    var param_1: u32;
    var param_2: vec2<i32>;
    var param_3: u32;
    var param_4: vec2<i32>;
    var param_5: u32;
    var param_6: vec2<i32>;
    var param_7: u32;

    let _e135 = (*p);
    q = floor(_e135);
    let _e137 = (*p);
    let _e138 = q;
    f = (_e137 - _e138);
    let _e140 = q;
    let _e142 = (*mask);
    a = (vec2<i32>(_e140) & vec2(_e142));
    let _e145 = q;
    let _e149 = (*mask);
    b = ((vec2<i32>(_e145) + vec2(1i)) & vec2(_e149));
    let _e152 = f;
    let _e153 = f;
    let _e155 = f;
    f = ((_e152 * _e153) * (vec2(3f) - (_e155 * 2f)));
    let _e160 = a;
    param = _e160;
    let _e161 = (*seed_1);
    param_1 = _e161;
    let _e162 = mantisWindHash_u0028_vi2_u003b_u1_u003b((&param), (&param_1));
    let _e164 = b[0u];
    let _e166 = a[1u];
    param_2 = vec2<i32>(_e164, _e166);
    let _e168 = (*seed_1);
    param_3 = _e168;
    let _e169 = mantisWindHash_u0028_vi2_u003b_u1_u003b((&param_2), (&param_3));
    let _e171 = f[0u];
    let _e174 = a[0u];
    let _e176 = b[1u];
    param_4 = vec2<i32>(_e174, _e176);
    let _e178 = (*seed_1);
    param_5 = _e178;
    let _e179 = mantisWindHash_u0028_vi2_u003b_u1_u003b((&param_4), (&param_5));
    let _e180 = b;
    param_6 = _e180;
    let _e181 = (*seed_1);
    param_7 = _e181;
    let _e182 = mantisWindHash_u0028_vi2_u003b_u1_u003b((&param_6), (&param_7));
    let _e184 = f[0u];
    let _e187 = f[1u];
    return mix(mix(_e162, _e169, _e171), mix(_e179, _e182, _e184), _e187);
}

fn mantisWindGust_u0028_vf3_u003b_i1_u003b(position_1: ptr<function, vec3<f32>>, frame: ptr<function, i32>) -> f32 {
    var q_1: vec2<f32>;
    var seed_2: u32;
    var n: f32;
    var param_8: vec2<f32>;
    var param_9: i32;
    var param_10: u32;
    var param_11: vec2<f32>;
    var param_12: i32;
    var param_13: u32;

    let _e131 = (*position_1);
    let _e133 = (*frame);
    let _e137 = unnamed_2.mantisWind[(_e133 + 1i)];
    let _e140 = (*frame);
    let _e144 = unnamed_2.mantisWind[_e140][3u];
    q_1 = ((_e131.xz - _e137.xy) / vec2(_e144));
    let _e147 = (*frame);
    let _e152 = unnamed_2.mantisWind[(_e147 + 1i)][3u];
    seed_2 = u32(_e152);
    let _e154 = q_1;
    param_8 = _e154;
    param_9 = 63i;
    let _e155 = seed_2;
    param_10 = _e155;
    let _e156 = mantisWindNoise_u0028_vf2_u003b_i1_u003b_u1_u003b((&param_8), (&param_9), (&param_10));
    let _e158 = q_1;
    param_11 = ((_e158 * 2f) + vec2<f32>(17.25f, 5.75f));
    param_12 = 127i;
    let _e161 = seed_2;
    param_13 = _e161;
    let _e162 = mantisWindNoise_u0028_vf2_u003b_i1_u003b_u1_u003b((&param_11), (&param_12), (&param_13));
    n = ((0.65f * _e156) + (0.35f * _e162));
    let _e165 = n;
    return smoothstep(0.2f, 0.8f, _e165);
}

fn mantisWindFrame_u0028_f1_u003b(time: ptr<function, f32>) -> i32 {
    var phi_925_: bool;

    let _e121 = (*time);
    let _e125 = unnamed_2.mantisWind[1i][2u];
    let _e126 = (_e121 != _e125);
    phi_925_ = _e126;
    if _e126 {
        let _e127 = (*time);
        let _e131 = unnamed_2.mantisWind[44i][2u];
        phi_925_ = (_e127 == _e131);
    }
    let _e134 = phi_925_;
    return select(0i, 43i, _e134);
}

fn windGust_u0028_vf3_u003b_f1_u003b(position_2: ptr<function, vec3<f32>>, time_1: ptr<function, f32>) -> f32 {
    var frame_1: i32;
    var param_14: f32;
    var local: f32;
    var param_15: vec3<f32>;
    var param_16: i32;

    let _e127 = (*time_1);
    param_14 = _e127;
    let _e128 = mantisWindFrame_u0028_f1_u003b((&param_14));
    frame_1 = _e128;
    let _e129 = frame_1;
    let _e132 = unnamed_2.mantisWind[_e129];
    if all((_e132.xy == vec2<f32>(0f, 0f))) {
        local = 0.5f;
    } else {
        let _e136 = frame_1;
        let _e140 = unnamed_2.mantisWind[_e136][2u];
        let _e141 = (*position_2);
        param_15 = _e141;
        let _e142 = frame_1;
        param_16 = _e142;
        let _e143 = mantisWindGust_u0028_vf3_u003b_i1_u003b((&param_15), (&param_16));
        local = (0.5f + (_e140 * (_e143 - 0.5f)));
    }
    let _e147 = local;
    return _e147;
}

fn farDepth_u0028_mf44_u003b(m: ptr<function, mat4x4<f32>>) -> f32 {
    var w: vec3<f32>;
    var along: f32;
    var local_1: f32;

    let _e126 = (*m)[0][3u];
    let _e129 = (*m)[1][3u];
    let _e132 = (*m)[2][3u];
    w = vec3<f32>(_e126, _e129, _e132);
    let _e134 = w;
    let _e135 = w;
    along = dot(_e134, _e135);
    let _e137 = along;
    if (_e137 > 0.000000000001f) {
        let _e141 = (*m)[0][2u];
        let _e144 = (*m)[1][2u];
        let _e147 = (*m)[2][2u];
        let _e149 = w;
        let _e151 = along;
        local_1 = (dot(vec3<f32>(_e141, _e144, _e147), _e149) / _e151);
    } else {
        local_1 = 9f;
    }
    let _e153 = local_1;
    return _e153;
}

fn mantisWindLoad_u0028_f1_u003b(speed: ptr<function, f32>) -> f32 {
    var x: f32;

    let _e122 = (*speed);
    let _e123 = (*speed);
    x = ((_e122 * _e123) / 100f);
    let _e126 = x;
    let _e128 = x;
    return ((1.3f * _e126) / (1f + (0.3f * _e128)));
}

fn windAt_u0028_vf3_u003b_f1_u003b(position_3: ptr<function, vec3<f32>>, time_2: ptr<function, f32>) -> vec3<f32> {
    var frame_2: i32;
    var param_17: f32;
    var mean: vec2<f32>;
    var speed_1: f32;
    var param_18: vec3<f32>;
    var param_19: i32;

    let _e128 = (*time_2);
    param_17 = _e128;
    let _e129 = mantisWindFrame_u0028_f1_u003b((&param_17));
    frame_2 = _e129;
    let _e130 = frame_2;
    let _e133 = unnamed_2.mantisWind[_e130];
    mean = _e133.xy;
    let _e135 = mean;
    if all((_e135 == vec2<f32>(0f, 0f))) {
        return vec3<f32>(0f, 0f, 0f);
    }
    let _e138 = frame_2;
    let _e142 = unnamed_2.mantisWind[_e138][2u];
    let _e143 = (*position_3);
    param_18 = _e143;
    let _e144 = frame_2;
    param_19 = _e144;
    let _e145 = mantisWindGust_u0028_vf3_u003b_i1_u003b((&param_18), (&param_19));
    speed_1 = (1f + (_e142 * (_e145 - 0.5f)));
    let _e150 = mean[0u];
    let _e151 = speed_1;
    let _e154 = mean[1u];
    let _e155 = speed_1;
    return vec3<f32>((_e150 * _e151), 0f, (_e154 * _e155));
}

fn windBend_u0028_struct_u002d_Vertex_u002d_vf3_u002d_vf3_u002d_vf41_u003b_vf3_u003b_vf4_u003b_f1_u003b_f1_u003b(v: ptr<function, Vertex>, root: ptr<function, vec3<f32>>, amount: ptr<function, vec4<f32>>, rate: ptr<function, f32>, time_3: ptr<function, f32>) {
    var frame_3: i32;
    var param_20: f32;
    var stem: vec3<f32>;
    var at: vec3<f32>;
    var reach: f32;
    var mean_1: vec2<f32>;
    var along_1: vec3<f32>;
    var local_2: vec3<f32>;
    var across: vec3<f32>;
    var phase: f32;
    var bend: vec3<f32>;
    var load: f32;
    var param_21: vec3<f32>;
    var param_22: f32;
    var param_23: f32;
    var contacts: i32;
    var local_3: i32;
    var push: vec2<f32>;
    var i: i32;
    var contact: vec4<f32>;
    var away: vec2<f32>;
    var distance_: f32;
    var strength: f32;
    var near: f32;
    var pressed: f32;
    var from_: vec3<f32>;
    var to: vec3<f32>;
    var axis: vec3<f32>;
    var turn: f32;
    var load_1: f32;
    var param_24: vec3<f32>;
    var param_25: f32;
    var param_26: f32;
    var wave: f32;
    var flutter: f32;
    var phi_1456_: bool;

    let _e160 = (*time_3);
    param_20 = _e160;
    let _e161 = mantisWindFrame_u0028_f1_u003b((&param_20));
    frame_3 = _e161;
    let _e163 = (*v).position;
    let _e164 = (*root);
    stem = (_e163 - _e164);
    let _e167 = (*v).position;
    at = _e167;
    let _e168 = stem;
    reach = length(_e168);
    let _e170 = frame_3;
    let _e173 = unnamed_2.mantisWind[_e170];
    mean_1 = _e173.xy;
    let _e175 = mean_1;
    if all((_e175 == vec2<f32>(0f, 0f))) {
        local_2 = vec3<f32>(0f, 0f, 0f);
    } else {
        let _e179 = mean_1[0u];
        let _e181 = mean_1[1u];
        local_2 = normalize(vec3<f32>(_e179, 0f, _e181));
    }
    let _e184 = local_2;
    along_1 = _e184;
    let _e186 = along_1[2u];
    let _e189 = along_1[0u];
    across = vec3<f32>(-(_e186), 0f, _e189);
    let _e192 = (*root)[0u];
    let _e195 = (*root)[2u];
    phase = (6.2831855f * fract(((_e192 * 0.379f) + (_e195 * 0.617f))));
    bend = vec3<f32>(0f, 0f, 0f);
    let _e201 = (*amount)[0u];
    if (_e201 != 0f) {
        let _e203 = (*root);
        param_21 = _e203;
        let _e204 = (*time_3);
        param_22 = _e204;
        let _e205 = windAt_u0028_vf3_u003b_f1_u003b((&param_21), (&param_22));
        param_23 = length(_e205);
        let _e207 = mantisWindLoad_u0028_f1_u003b((&param_23));
        load = _e207;
        let _e208 = load;
        let _e210 = (*amount)[0u];
        let _e212 = along_1;
        let _e213 = (*time_3);
        let _e214 = (*rate);
        let _e216 = phase;
        let _e222 = across;
        let _e224 = (*time_3);
        let _e225 = (*rate);
        let _e228 = phase;
        bend = (((_e212 * (0.8f + (0.2f * sin(((_e213 * _e214) + _e216))))) + ((_e222 * 0.15f) * sin((((_e224 * _e225) * 0.73f) + (2f * _e228))))) * (_e208 * _e210));
    }
    let _e236 = (*amount)[3u];
    if (_e236 == 0f) {
        local_3 = 0i;
    } else {
        let _e238 = frame_3;
        let _e243 = unnamed_2.mantisWind[(_e238 + 2i)][0u];
        local_3 = i32(_e243);
    }
    let _e245 = local_3;
    contacts = _e245;
    push = vec2<f32>(0f, 0f);
    i = 0i;
    loop {
        let _e246 = i;
        let _e247 = contacts;
        if (_e246 < _e247) {
            let _e249 = frame_3;
            let _e251 = i;
            let _e255 = unnamed_2.mantisWind[((_e249 + 3i) + _e251)];
            contact = _e255;
            let _e256 = at;
            let _e258 = contact;
            away = (_e256.xz - _e258.xz);
            let _e261 = away;
            distance_ = length(_e261);
            let _e263 = distance_;
            let _e265 = contact[3u];
            if (_e263 >= _e265) {
                continue;
            }
            let _e267 = frame_3;
            let _e269 = i;
            let _e272 = i;
            let _e283 = unnamed_2.mantisWind[((_e267 + 35i) + (_e269 / 4i))][(_e272 - (i32(floor((f32(_e272) / f32(4i)))) * 4i))];
            strength = _e283;
            let _e284 = distance_;
            let _e286 = contact[3u];
            near = (1f - smoothstep(0.3f, 1f, (_e284 / _e286)));
            let _e291 = (*root)[1u];
            let _e293 = contact[1u];
            let _e297 = contact[3u];
            let _e301 = near;
            near = (_e301 * (1f - smoothstep(1f, 2f, (abs((_e291 - _e293)) / _e297))));
            let _e303 = away;
            let _e304 = distance_;
            let _e308 = near;
            let _e310 = strength;
            let _e312 = push;
            push = (_e312 + (((_e303 / vec2(max(_e304, 0.001f))) * _e308) * _e310));
            continue;
        } else {
            break;
        }
        continuing {
            let _e314 = i;
            i = (_e314 + 1i);
        }
    }
    let _e316 = push;
    pressed = length(_e316);
    let _e318 = pressed;
    if (_e318 > 1.5f) {
        let _e320 = pressed;
        let _e322 = push;
        push = (_e322 * (1.5f / _e320));
    }
    let _e325 = (*amount)[3u];
    let _e326 = push;
    let _e328 = bend;
    let _e330 = (_e328.xz + (_e326 * _e325));
    bend[0u] = _e330.x;
    bend[2u] = _e330.y;
    let _e335 = bend;
    let _e338 = reach;
    if (any((_e335 != vec3<f32>(0f, 0f, 0f))) && (_e338 > 0.0001f)) {
        let _e341 = stem;
        let _e342 = reach;
        from_ = (_e341 / vec3(_e342));
        let _e345 = stem;
        let _e346 = bend;
        to = normalize((_e345 + _e346));
        let _e349 = from_;
        let _e350 = to;
        axis = cross(_e349, _e350);
        let _e352 = (*root);
        let _e353 = to;
        let _e354 = reach;
        (*v).position = (_e352 + (_e353 * _e354));
        let _e358 = from_;
        let _e359 = to;
        turn = (1f + dot(_e358, _e359));
        let _e362 = turn;
        if (_e362 > 0.001f) {
            let _e364 = axis;
            let _e366 = (*v).normal;
            let _e368 = axis;
            let _e369 = axis;
            let _e371 = (*v).normal;
            let _e374 = turn;
            let _e379 = (*v).normal;
            (*v).normal = (_e379 + (cross(_e364, _e366) + (cross(_e368, cross(_e369, _e371)) / vec3(_e374))));
        }
    }
    let _e383 = (*amount)[1u];
    let _e384 = (_e383 != 0f);
    phi_1456_ = _e384;
    if !(_e384) {
        let _e387 = (*amount)[2u];
        phi_1456_ = (_e387 != 0f);
    }
    let _e390 = phi_1456_;
    if _e390 {
        let _e391 = at;
        param_24 = _e391;
        let _e392 = (*time_3);
        param_25 = _e392;
        let _e393 = windAt_u0028_vf3_u003b_f1_u003b((&param_24), (&param_25));
        param_26 = length(_e393);
        let _e395 = mantisWindLoad_u0028_f1_u003b((&param_26));
        load_1 = _e395;
        let _e396 = (*time_3);
        let _e397 = (*rate);
        let _e400 = phase;
        let _e402 = stem;
        wave = ((((_e396 * _e397) * 2.6f) + _e400) + dot(_e402, vec3<f32>(0.9f, 0.6f, 1.1f)));
        let _e405 = load_1;
        let _e407 = (*amount)[1u];
        let _e409 = along_1;
        let _e410 = wave;
        let _e415 = wave;
        let _e421 = across;
        let _e423 = wave;
        let _e430 = (*v).position;
        (*v).position = (_e430 + ((((_e409 * (0.45f + (0.35f * sin(_e410)))) + vec3<f32>(0f, (0.4f * sin((_e415 * 1.31f))), 0f)) + ((_e421 * 0.3f) * sin((_e423 * 0.83f)))) * (_e405 * _e407)));
        let _e433 = (*time_3);
        let _e434 = (*rate);
        let _e437 = stem;
        flutter = (((_e433 * _e434) * 7f) + dot(_e437, vec3<f32>(13f, 9f, 11f)));
        let _e440 = load_1;
        let _e443 = (*amount)[2u];
        let _e445 = flutter;
        let _e447 = flutter;
        let _e451 = flutter;
        let _e457 = (*v).position;
        (*v).position = (_e457 + (vec3<f32>(sin(_e445), sin(((_e447 * 1.17f) + 2f)), cos((_e451 * 0.91f))) * (min(_e440, 1f) * _e443)));
    }
    return;
}

fn place_u0028_mf44_u003b_vf3_u003b_f1_u003b(m_1: ptr<function, mat4x4<f32>>, local_4: ptr<function, vec3<f32>>, time_4: ptr<function, f32>) -> vec3<f32> {
    var scale: f32;
    var h_1: f32;
    var v_1: Vertex;
    var param_27: Vertex;
    var param_28: vec3<f32>;
    var param_29: vec4<f32>;
    var param_30: f32;
    var param_31: f32;
    var left: f32;
    var local_5: f32;

    let _e134 = (*m_1)[1];
    scale = length(_e134.xyz);
    let _e138 = (*local_4)[1u];
    let _e142 = unnamed.impostorSway[1u];
    h_1 = (max(_e138, 0f) / _e142);
    let _e144 = (*m_1);
    let _e145 = (*local_4);
    v_1 = Vertex((_e144 * vec4<f32>(_e145.x, _e145.y, _e145.z, 1f)).xyz, vec3<f32>(0f, 1f, 0f), vec4<f32>(1f, 1f, 1f, 1f));
    let _e155 = unnamed.impostorSway[0u];
    if (_e155 != 0f) {
        let _e157 = scale;
        let _e160 = unnamed.impostorSway[0u];
        let _e162 = h_1;
        let _e164 = h_1;
        let _e169 = unnamed.impostorSway[2u];
        let _e170 = scale;
        let _e173 = v_1;
        param_27 = _e173;
        let _e175 = (*m_1)[3];
        param_28 = _e175.xyz;
        param_29 = vec4<f32>((((_e157 * _e160) * _e162) * _e164), 0f, 0f, 0f);
        param_30 = (_e169 / sqrt(_e170));
        let _e177 = (*time_4);
        param_31 = _e177;
        windBend_u0028_struct_u002d_Vertex_u002d_vf3_u002d_vf3_u002d_vf41_u003b_vf3_u003b_vf4_u003b_f1_u003b_f1_u003b((&param_27), (&param_28), (&param_29), (&param_30), (&param_31));
        let _e178 = param_27;
        v_1 = _e178;
    }
    let _e180 = tint_1[3u];
    if (_e180 > 1f) {
        let _e183 = (*m_1)[3];
        let _e186 = unnamed.eyeTime;
        let _e190 = tint_1[3u];
        local_5 = smoothstep(0f, 0.2f, (1f - (distance(_e183.xyz, _e186.xyz) / _e190)));
    } else {
        local_5 = 1f;
    }
    let _e194 = local_5;
    left = _e194;
    let _e196 = (*m_1)[3];
    let _e199 = v_1.position;
    let _e201 = (*m_1)[3];
    let _e204 = left;
    return (_e196.xyz + ((_e199 - _e201.xyz) * _e204));
}

fn seasonAt_u0028_vf3_u003b_f1_u003b(root_1: ptr<function, vec3<f32>>, time_5: ptr<function, f32>) -> vec4<f32> {
    var season: vec4<f32>;
    var param_32: f32;
    var y: f32;
    var param_33: vec2<i32>;
    var param_34: u32;
    var leaves: f32;
    var local_6: f32;
    var turned: f32;
    var local_7: f32;
    var local_8: f32;
    var young: f32;
    var local_9: f32;

    let _e134 = (*time_5);
    param_32 = _e134;
    let _e135 = mantisWindFrame_u0028_f1_u003b((&param_32));
    let _e139 = unnamed_2.mantisWind[(_e135 + 2i)];
    season = _e139;
    let _e141 = season[3u];
    if (_e141 == 0f) {
        return vec4<f32>(1f, 0f, 0f, 0.3f);
    }
    let _e144 = season[1u];
    let _e146 = season[2u];
    let _e147 = (*root_1);
    param_33 = vec2<i32>(floor((_e147.xz * 4f)));
    param_34 = 283u;
    let _e152 = mantisWindHash_u0028_vi2_u003b_u1_u003b((&param_33), (&param_34));
    y = (_e144 + (_e146 * ((2f * _e152) - 1f)));
    let _e157 = y;
    let _e159 = y;
    y = (_e159 - floor(_e157));
    let _e161 = y;
    if (_e161 < 0.3f) {
        let _e163 = y;
        local_6 = smoothstep(0.03f, 0.13f, _e163);
    } else {
        let _e165 = y;
        local_6 = (1f - smoothstep(0.6f, 0.73f, _e165));
    }
    let _e168 = local_6;
    leaves = _e168;
    let _e169 = y;
    if (_e169 < 0.3f) {
        let _e171 = y;
        local_7 = (1f - smoothstep(0.95f, 1.03f, (_e171 + 1f)));
    } else {
        let _e175 = y;
        if (_e175 < 0.8f) {
            let _e177 = y;
            local_8 = smoothstep(0.47f, 0.62f, _e177);
        } else {
            let _e179 = y;
            local_8 = (1f - smoothstep(0.95f, 1.03f, _e179));
        }
        let _e182 = local_8;
        local_7 = _e182;
    }
    let _e183 = local_7;
    turned = _e183;
    let _e184 = y;
    if (_e184 < 0.3f) {
        let _e186 = y;
        local_9 = (1f - smoothstep(0.08f, 0.27f, _e186));
    } else {
        let _e189 = y;
        local_9 = select(1f, 0f, (_e189 < 0.9f));
    }
    let _e192 = local_9;
    young = _e192;
    let _e193 = leaves;
    let _e194 = turned;
    let _e195 = young;
    let _e196 = y;
    return vec4<f32>(_e193, _e194, _e195, _e196);
}

fn viewAt_u0028_vf2_u003b_f1_u003b(cell_1: ptr<function, vec2<f32>>, weight: ptr<function, f32>) -> vec4<f32> {
    var a_1: f32;
    var e: f32;
    var local_10: f32;

    let _e126 = (*cell_1)[0u];
    let _e130 = unnamed.impostorShape[1u];
    a_1 = ((_e126 * 6.2831855f) / _e130);
    let _e134 = unnamed.impostorShape[2u];
    if (_e134 > 1f) {
        let _e137 = (*cell_1)[1u];
        let _e140 = unnamed.impostorShape[3u];
        let _e144 = unnamed.impostorShape[2u];
        local_10 = ((_e137 * _e140) / (_e144 - 1f));
    } else {
        local_10 = 0f;
    }
    let _e147 = local_10;
    e = _e147;
    let _e148 = a_1;
    let _e150 = e;
    let _e153 = e;
    let _e155 = a_1;
    let _e157 = e;
    let _e160 = (*weight);
    return vec4<f32>((sin(_e148) * cos(_e150)), sin(_e153), (cos(_e155) * cos(_e157)), _e160);
}

fn main_1() {
    var m_2: mat4x4<f32>;
    var eye: vec3<f32>;
    var dist: f32;
    var d: vec3<f32>;
    var flatLength: f32;
    var azimuth: f32;
    var local_11: f32;
    var right: vec3<f32>;
    var local_12: vec3<f32>;
    var up: vec3<f32>;
    var wide: f32;
    var tall: f32;
    var height: f32;
    var depth: f32;
    var spread: f32;
    var at_1: vec3<f32>;
    var local_13: vec3<f32>;
    var column: f32;
    var row: f32;
    var local_14: f32;
    var cell_2: vec2<f32>;
    var part: vec2<f32>;
    var upper: bool;
    var a_2: vec2<f32>;
    var local_15: vec2<f32>;
    var b_1: vec2<f32>;
    var c: vec2<f32>;
    var weights: vec3<f32>;
    var local_16: vec3<f32>;
    var swap: vec2<f32>;
    var swap_1: vec2<f32>;
    var param_35: vec2<f32>;
    var param_36: f32;
    var param_37: vec2<f32>;
    var param_38: f32;
    var param_39: vec2<f32>;
    var param_40: f32;
    var season_1: vec4<f32>;
    var param_41: vec3<f32>;
    var param_42: f32;
    var p_1: vec3<f32>;
    var param_43: mat4x4<f32>;
    var param_44: vec3<f32>;
    var param_45: f32;
    var param_46: mat4x4<f32>;
    var gleam: f32;
    var local_17: f32;
    var param_47: vec3<f32>;
    var param_48: f32;
    var fall: f32;
    var lift: f32;
    var scale_1: f32;
    var fits: bool;
    var local_18: f32;
    var phi_577_: bool;
    var phi_889_: bool;

    let _e174 = model0_1;
    let _e175 = model1_1;
    let _e176 = model2_1;
    let _e177 = model3_1;
    m_2 = mat4x4<f32>(vec4<f32>(_e174.x, _e174.y, _e174.z, _e174.w), vec4<f32>(_e175.x, _e175.y, _e175.z, _e175.w), vec4<f32>(_e176.x, _e176.y, _e176.z, _e176.w), vec4<f32>(_e177.x, _e177.y, _e177.z, _e177.w));
    let _e199 = m_2;
    let _e209 = unnamed.eyeTime;
    let _e212 = m_2[3];
    let _e217 = unnamed.impostorCenter;
    eye = ((_naga_inverse_3x3_f32(mat3x3<f32>(_e199[0].xyz, _e199[1].xyz, _e199[2].xyz)) * (_e209.xyz - _e212.xyz)) - _e217.xyz);
    let _e220 = eye;
    dist = max(length(_e220), 0.0001f);
    let _e223 = eye;
    let _e224 = dist;
    d = (_e223 / vec3(_e224));
    let _e227 = d;
    flatLength = length(_e227.xz);
    let _e230 = flatLength;
    if (_e230 > 0.00001f) {
        let _e233 = d[0u];
        let _e235 = d[2u];
        local_11 = atan2(_e233, _e235);
    } else {
        local_11 = 0f;
    }
    let _e237 = local_11;
    azimuth = _e237;
    let _e238 = flatLength;
    if (_e238 > 0.00001f) {
        let _e241 = d[2u];
        let _e243 = d[0u];
        let _e246 = flatLength;
        local_12 = (vec3<f32>(_e241, 0f, -(_e243)) / vec3(_e246));
    } else {
        local_12 = vec3<f32>(1f, 0f, 0f);
    }
    let _e249 = local_12;
    right = _e249;
    let _e250 = d;
    let _e251 = right;
    up = cross(_e250, _e251);
    let _e255 = unnamed.impostorCenter[3u];
    wide = _e255;
    let _e258 = unnamed.impostorShape[0u];
    tall = _e258;
    let _e259 = tall;
    let _e260 = flatLength;
    let _e262 = wide;
    let _e264 = d[1u];
    height = ((_e259 * _e260) + (_e262 * abs(_e264)));
    let _e268 = wide;
    let _e269 = flatLength;
    let _e271 = tall;
    let _e273 = d[1u];
    depth = ((_e268 * _e269) + (_e271 * abs(_e273)));
    let _e277 = dist;
    let _e278 = dist;
    let _e279 = depth;
    let _e281 = dist;
    spread = (_e277 / max((_e278 - _e279), (0.2f * _e281)));
    let _e285 = spread;
    let _e286 = right;
    let _e288 = uv_1[0u];
    let _e292 = wide;
    let _e294 = up;
    let _e296 = uv_1[1u];
    let _e300 = height;
    at_1 = ((((_e286 * ((_e288 * 2f) - 1f)) * _e292) + ((_e294 * (1f - (_e296 * 2f))) * _e300)) * _e285);
    let _e305 = unnamed.impostorCenter;
    let _e307 = at_1;
    local_13 = (_e305.xyz + _e307);
    let _e309 = azimuth;
    let _e314 = unnamed.impostorShape[1u];
    column = (fract((_e309 / 6.2831855f)) * _e314);
    let _e318 = unnamed.impostorShape[2u];
    if (_e318 > 1f) {
        let _e321 = d[1u];
        let _e326 = unnamed.impostorShape[3u];
        let _e331 = unnamed.impostorShape[2u];
        local_14 = (clamp((asin(clamp(_e321, -1f, 1f)) / _e326), 0f, 1f) * (_e331 - 1f));
    } else {
        local_14 = 0f;
    }
    let _e334 = local_14;
    row = _e334;
    let _e335 = column;
    let _e337 = row;
    let _e341 = unnamed.impostorShape[2u];
    cell_2 = vec2<f32>(floor(_e335), min(floor(_e337), max((_e341 - 2f), 0f)));
    let _e346 = column;
    let _e347 = row;
    let _e349 = cell_2;
    part = (vec2<f32>(_e346, _e347) - _e349);
    let _e352 = part[0u];
    let _e354 = part[1u];
    upper = ((_e352 + _e354) > 1f);
    let _e357 = upper;
    if _e357 {
        let _e358 = cell_2;
        local_15 = (_e358 + vec2(1f));
    } else {
        let _e361 = cell_2;
        local_15 = _e361;
    }
    let _e362 = local_15;
    a_2 = _e362;
    let _e363 = cell_2;
    b_1 = (_e363 + vec2<f32>(1f, 0f));
    let _e365 = cell_2;
    c = (_e365 + vec2<f32>(0f, 1f));
    let _e367 = upper;
    if _e367 {
        let _e369 = part[0u];
        let _e371 = part[1u];
        let _e375 = part[1u];
        let _e378 = part[0u];
        local_16 = vec3<f32>(((_e369 + _e371) - 1f), (1f - _e375), (1f - _e378));
    } else {
        let _e382 = part[0u];
        let _e385 = part[1u];
        let _e388 = part[0u];
        let _e390 = part[1u];
        local_16 = vec3<f32>(((1f - _e382) - _e385), _e388, _e390);
    }
    let _e392 = local_16;
    weights = _e392;
    let _e393 = weights;
    let _e394 = weights;
    weights = max(((_e393 * _e394) - vec3(0.04f)), vec3(0f));
    let _e401 = weights[0u];
    let _e403 = weights[1u];
    let _e406 = weights[2u];
    let _e408 = weights;
    weights = (_e408 / vec3(((_e401 + _e403) + _e406)));
    let _e412 = weights[1u];
    let _e414 = weights[0u];
    let _e415 = (_e412 > _e414);
    phi_577_ = _e415;
    if _e415 {
        let _e417 = weights[1u];
        let _e419 = weights[2u];
        phi_577_ = (_e417 >= _e419);
    }
    let _e422 = phi_577_;
    if _e422 {
        let _e423 = a_2;
        swap = _e423;
        let _e424 = b_1;
        a_2 = _e424;
        let _e425 = swap;
        b_1 = _e425;
        let _e426 = weights;
        weights = _e426.yxz;
    } else {
        let _e429 = weights[2u];
        let _e431 = weights[0u];
        if (_e429 > _e431) {
            let _e433 = a_2;
            swap_1 = _e433;
            let _e434 = c;
            a_2 = _e434;
            let _e435 = swap_1;
            c = _e435;
            let _e436 = weights;
            weights = _e436.zyx;
        }
    }
    let _e438 = a_2;
    param_35 = _e438;
    let _e440 = weights[0u];
    param_36 = _e440;
    let _e441 = viewAt_u0028_vf2_u003b_f1_u003b((&param_35), (&param_36));
    view0_ = _e441;
    let _e442 = b_1;
    param_37 = _e442;
    let _e444 = weights[1u];
    param_38 = _e444;
    let _e445 = viewAt_u0028_vf2_u003b_f1_u003b((&param_37), (&param_38));
    view1_ = _e445;
    let _e446 = c;
    param_39 = _e446;
    let _e448 = weights[2u];
    param_40 = _e448;
    let _e449 = viewAt_u0028_vf2_u003b_f1_u003b((&param_39), (&param_40));
    view2_ = _e449;
    let _e451 = a_2[0u];
    let _e453 = b_1[0u];
    let _e455 = c[0u];
    let _e456 = vec3<f32>(_e451, _e453, _e455);
    let _e459 = unnamed.impostorShape[1u];
    let _e460 = vec3(_e459);
    let _e464 = (_e456 - (floor((_e456 / _e460)) * _e460));
    viewColumns = vec4<f32>(_e464.x, _e464.y, _e464.z, 0f);
    let _e470 = a_2[1u];
    let _e472 = b_1[1u];
    let _e474 = c[1u];
    viewRows = vec4<f32>(_e470, _e472, _e474, 0f);
    cardAutumn = vec4<f32>(1f, 1f, 1f, 1f);
    let _e478 = unnamed.impostorSeason[3u];
    if (_e478 > 0f) {
        let _e481 = m_2[3];
        param_41 = _e481.xyz;
        let _e485 = unnamed.eyeTime[3u];
        param_42 = _e485;
        let _e486 = seasonAt_u0028_vf3_u003b_f1_u003b((&param_41), (&param_42));
        season_1 = _e486;
        let _e488 = unnamed.impostorSeason;
        let _e489 = _e488.xyz;
        cardAutumn[0u] = _e489.x;
        cardAutumn[1u] = _e489.y;
        cardAutumn[2u] = _e489.z;
        let _e497 = season_1[1u];
        viewColumns[3u] = _e497;
        let _e500 = season_1[2u];
        viewRows[3u] = _e500;
        let _e504 = unnamed.impostorTile[3u];
        if (_e504 > 0f) {
            let _e507 = season_1[0u];
            if (_e507 <= 0.001f) {
                let _e511 = unnamed.impostorShape[2u];
                let _e512 = viewRows;
                let _e515 = (_e512.xyz + vec3(_e511));
                viewRows[0u] = _e515.x;
                viewRows[1u] = _e515.y;
                viewRows[2u] = _e515.z;
            } else {
                let _e523 = season_1[0u];
                let _e527 = unnamed.impostorSeason[3u];
                cardAutumn[3u] = (1f - pow((1f - _e523), _e527));
            }
        }
    }
    let _e531 = eye;
    cardEye = vec4<f32>(_e531.x, _e531.y, _e531.z, 9f);
    let _e536 = m_2;
    param_43 = _e536;
    let _e537 = local_13;
    param_44 = _e537;
    let _e540 = unnamed.eyeTime[3u];
    param_45 = _e540;
    let _e541 = place_u0028_mf44_u003b_vf3_u003b_f1_u003b((&param_43), (&param_44), (&param_45));
    p_1 = _e541;
    let _e543 = unnamed.viewProjection;
    param_46 = _e543;
    let _e544 = farDepth_u0028_mf44_u003b((&param_46));
    cardEye[3u] = _e544;
    let _e546 = tint_1;
    instanceTint = _e546.xyz;
    let _e550 = unnamed.impostorSway[3u];
    if (_e550 < 0f) {
        let _e554 = unnamed.impostorSway[3u];
        local_17 = (-1f - _e554);
    } else {
        let _e558 = unnamed.impostorSway[3u];
        local_17 = _e558;
    }
    let _e559 = local_17;
    gleam = _e559;
    let _e560 = gleam;
    if (_e560 > 0f) {
        let _e562 = gleam;
        let _e564 = m_2[3];
        param_47 = _e564.xyz;
        let _e568 = unnamed.eyeTime[3u];
        param_48 = _e568;
        let _e569 = windGust_u0028_vf3_u003b_f1_u003b((&param_47), (&param_48));
        let _e574 = instanceTint;
        instanceTint = (_e574 * (1f + (_e562 * ((2f * _e569) - 1f))));
    }
    let _e576 = p_1;
    cardWorld = _e576;
    let _e577 = p_1;
    let _e578 = m_2;
    let _e579 = local_13;
    swayed = (_e577 - (_e578 * vec4<f32>(_e579.x, _e579.y, _e579.z, 1f)).xyz);
    let _e588 = m_2[0];
    let _e589 = _e588.xyz;
    let _e592 = m_2[3][0u];
    turn0_ = vec4<f32>(_e589.x, _e589.y, _e589.z, _e592);
    let _e598 = m_2[1];
    let _e599 = _e598.xyz;
    let _e602 = m_2[3][1u];
    turn1_ = vec4<f32>(_e599.x, _e599.y, _e599.z, _e602);
    let _e608 = m_2[2];
    let _e609 = _e608.xyz;
    let _e612 = m_2[3][2u];
    turn2_ = vec4<f32>(_e609.x, _e609.y, _e609.z, _e612);
    let _e618 = unnamed.viewProjection;
    let _e619 = p_1;
    unnamed_1.gl_Position = (_e618 * vec4<f32>(_e619.x, _e619.y, _e619.z, 1f));
    let _e626 = at_1;
    cardPlace = vec4<f32>(_e626.x, _e626.y, _e626.z, 0f);
    let _e632 = cardEye[3u];
    if (_e632 <= 8f) {
        let _e636 = unnamed_1.gl_Position[2u];
        let _e638 = cardEye[3u];
        let _e641 = unnamed_1.gl_Position[3u];
        fall = (_e636 - (_e638 * _e641));
        let _e644 = depth;
        let _e646 = dist;
        lift = ((1.1f * _e644) / _e646);
        let _e648 = fall;
        cardPlace[3u] = _e648;
        let _e651 = m_2[0];
        let _e655 = m_2[1];
        let _e659 = m_2[2];
        scale_1 = min(length(_e651.xyz), min(length(_e655.xyz), length(_e659.xyz)));
        let _e664 = lift;
        let _e665 = (_e664 < 0.9f);
        phi_889_ = _e665;
        if _e665 {
            let _e666 = lift;
            let _e669 = dist;
            let _e671 = scale_1;
            let _e674 = cardEye[3u];
            let _e677 = fall;
            phi_889_ = ((((((1f - _e666) * 0.3f) * _e669) * _e671) * (1f - _e674)) > _e677);
        }
        let _e680 = phi_889_;
        fits = _e680;
        let _e681 = fits;
        if _e681 {
            let _e683 = cardEye[3u];
            let _e686 = unnamed_1.gl_Position[3u];
            let _e688 = fall;
            let _e689 = lift;
            local_18 = ((_e683 * _e686) + (_e688 / (1f - _e689)));
        } else {
            let _e695 = unnamed_1.gl_Position[3u];
            local_18 = _e695;
        }
        let _e696 = local_18;
        unnamed_1.gl_Position[2u] = _e696;
    }
    return;
}

@vertex
fn main(@location(8) tint: vec4<f32>, @location(4) model0_: vec4<f32>, @location(5) model1_: vec4<f32>, @location(6) model2_: vec4<f32>, @location(7) model3_: vec4<f32>, @location(3) uv: vec2<f32>, @location(0) position: vec3<f32>, @location(1) normal: vec3<f32>, @location(2) color: vec4<f32>) -> VertexOutput {
    tint_1 = tint;
    model0_1 = model0_;
    model1_1 = model1_;
    model2_1 = model2_;
    model3_1 = model3_;
    uv_1 = uv;
    position_4 = position;
    normal_1 = normal;
    color_1 = color;
    main_1();
    let _e34 = view0_;
    let _e35 = view1_;
    let _e36 = view2_;
    let _e37 = viewColumns;
    let _e38 = viewRows;
    let _e39 = cardAutumn;
    let _e40 = cardEye;
    let _e41 = instanceTint;
    let _e42 = cardWorld;
    let _e43 = swayed;
    let _e44 = turn0_;
    let _e45 = turn1_;
    let _e46 = turn2_;
    let _e47 = unnamed_1.gl_Position;
    let _e48 = cardPlace;
    return VertexOutput(_e34, _e35, _e36, _e37, _e38, _e39, _e40, _e41, _e42, _e43, _e44, _e45, _e46, _e47, _e48);
}

fn _naga_inverse_3x3_f32(m: mat3x3<f32>) -> mat3x3<f32> {
    var adj: mat3x3<f32>;

    adj[0][0] =   (m[1][1] * m[2][2] - m[2][1] * m[1][2]);
    adj[1][0] = - (m[1][0] * m[2][2] - m[2][0] * m[1][2]);
    adj[2][0] =   (m[1][0] * m[2][1] - m[2][0] * m[1][1]);
    adj[0][1] = - (m[0][1] * m[2][2] - m[2][1] * m[0][2]);
    adj[1][1] =   (m[0][0] * m[2][2] - m[2][0] * m[0][2]);
    adj[2][1] = - (m[0][0] * m[2][1] - m[2][0] * m[0][1]);
    adj[0][2] =   (m[0][1] * m[1][2] - m[1][1] * m[0][2]);
    adj[1][2] = - (m[0][0] * m[1][2] - m[1][0] * m[0][2]);
    adj[2][2] =   (m[0][0] * m[1][1] - m[1][0] * m[0][1]);

    let det: f32 = (m[0][0] * (m[1][1] * m[2][2] - m[1][2] * m[2][1])
            - m[0][1] * (m[1][0] * m[2][2] - m[1][2] * m[2][0])
            + m[0][2] * (m[1][0] * m[2][1] - m[1][1] * m[2][0]));

    return adj * (1 / det);
}
