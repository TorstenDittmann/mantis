struct Vertex {
    position: vec3<f32>,
    normal: vec3<f32>,
    color: vec4<f32>,
}

struct Motion {
    viewProjection: mat4x4<f32>,
    previousViewProjection: mat4x4<f32>,
    jitterTime: vec4<f32>,
    material: vec4<f32>,
    pbrBase: vec4<f32>,
    pbrRegion: vec4<f32>,
    eyes: array<vec4<f32>, 2>,
    rasterProjection: mat4x4<f32>,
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
    @location(6) member_6: vec3<f32>,
    @location(7) @interpolate(flat) member_7: vec4<f32>,
    @location(4) member_8: vec4<f32>,
    @location(5) member_9: vec4<f32>,
    @location(0) @interpolate(flat) member_10: vec4<f32>,
    @builtin(position) @invariant gl_Position: vec4<f32>,
}

@group(1) @binding(0)
var<uniform> unnamed: Motion;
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
var<private> cardPoint: vec3<f32>;
var<private> cardEye: vec4<f32>;
var<private> previousModel0_1: vec4<f32>;
var<private> previousModel1_1: vec4<f32>;
var<private> previousModel2_1: vec4<f32>;
var<private> previousModel3_1: vec4<f32>;
var<private> currentClip: vec4<f32>;
var<private> previousClip: vec4<f32>;
var<private> previousEye: vec4<f32>;
var<private> unnamed_1: gl_PerVertex = gl_PerVertex(vec4<f32>(0f, 0f, 0f, 1f), 1f, array<f32, 1>(), array<f32, 1>());
@group(1) @binding(2)
var<uniform> unnamed_2: MantisWind;
var<private> position_3: vec3<f32>;
var<private> normal_1: vec3<f32>;
var<private> color_1: vec4<f32>;
var<private> previousPosition_1: vec3<f32>;

fn farDepth_u0028_mf44_u003b(m: ptr<function, mat4x4<f32>>) -> f32 {
    var w: vec3<f32>;
    var along: f32;
    var local: f32;

    let _e128 = (*m)[0][3u];
    let _e131 = (*m)[1][3u];
    let _e134 = (*m)[2][3u];
    w = vec3<f32>(_e128, _e131, _e134);
    let _e136 = w;
    let _e137 = w;
    along = dot(_e136, _e137);
    let _e139 = along;
    if (_e139 > 0.000000000001f) {
        let _e143 = (*m)[0][2u];
        let _e146 = (*m)[1][2u];
        let _e149 = (*m)[2][2u];
        let _e151 = w;
        let _e153 = along;
        local = (dot(vec3<f32>(_e143, _e146, _e149), _e151) / _e153);
    } else {
        local = 9f;
    }
    let _e155 = local;
    return _e155;
}

fn mantisWindLoad_u0028_f1_u003b(speed: ptr<function, f32>) -> f32 {
    var x: f32;

    let _e124 = (*speed);
    let _e125 = (*speed);
    x = ((_e124 * _e125) / 100f);
    let _e128 = x;
    let _e130 = x;
    return ((1.3f * _e128) / (1f + (0.3f * _e130)));
}

fn mantisWindHash_u0028_vi2_u003b_u1_u003b(cell: ptr<function, vec2<i32>>, seed: ptr<function, u32>) -> f32 {
    var h: u32;

    let _e125 = (*seed);
    let _e128 = (*cell)[0u];
    let _e133 = (*cell)[1u];
    h = (((_e125 * 2654435761u) ^ (bitcast<u32>(_e128) * 2246822519u)) ^ (bitcast<u32>(_e133) * 3266489917u));
    let _e137 = h;
    let _e140 = h;
    h = (_e140 ^ (_e137 >> u32(16i)));
    let _e142 = h;
    h = (_e142 * 2146121005u);
    let _e144 = h;
    let _e147 = h;
    h = (_e147 ^ (_e144 >> u32(15i)));
    let _e149 = h;
    h = (_e149 * 2221713035u);
    let _e151 = h;
    let _e154 = h;
    h = (_e154 ^ (_e151 >> u32(16i)));
    let _e156 = h;
    return (f32((_e156 >> u32(8i))) / 16777216f);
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

    let _e137 = (*p);
    q = floor(_e137);
    let _e139 = (*p);
    let _e140 = q;
    f = (_e139 - _e140);
    let _e142 = q;
    let _e144 = (*mask);
    a = (vec2<i32>(_e142) & vec2(_e144));
    let _e147 = q;
    let _e151 = (*mask);
    b = ((vec2<i32>(_e147) + vec2(1i)) & vec2(_e151));
    let _e154 = f;
    let _e155 = f;
    let _e157 = f;
    f = ((_e154 * _e155) * (vec2(3f) - (_e157 * 2f)));
    let _e162 = a;
    param = _e162;
    let _e163 = (*seed_1);
    param_1 = _e163;
    let _e164 = mantisWindHash_u0028_vi2_u003b_u1_u003b((&param), (&param_1));
    let _e166 = b[0u];
    let _e168 = a[1u];
    param_2 = vec2<i32>(_e166, _e168);
    let _e170 = (*seed_1);
    param_3 = _e170;
    let _e171 = mantisWindHash_u0028_vi2_u003b_u1_u003b((&param_2), (&param_3));
    let _e173 = f[0u];
    let _e176 = a[0u];
    let _e178 = b[1u];
    param_4 = vec2<i32>(_e176, _e178);
    let _e180 = (*seed_1);
    param_5 = _e180;
    let _e181 = mantisWindHash_u0028_vi2_u003b_u1_u003b((&param_4), (&param_5));
    let _e182 = b;
    param_6 = _e182;
    let _e183 = (*seed_1);
    param_7 = _e183;
    let _e184 = mantisWindHash_u0028_vi2_u003b_u1_u003b((&param_6), (&param_7));
    let _e186 = f[0u];
    let _e189 = f[1u];
    return mix(mix(_e164, _e171, _e173), mix(_e181, _e184, _e186), _e189);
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

    let _e133 = (*position_1);
    let _e135 = (*frame);
    let _e139 = unnamed_2.mantisWind[(_e135 + 1i)];
    let _e142 = (*frame);
    let _e146 = unnamed_2.mantisWind[_e142][3u];
    q_1 = ((_e133.xz - _e139.xy) / vec2(_e146));
    let _e149 = (*frame);
    let _e154 = unnamed_2.mantisWind[(_e149 + 1i)][3u];
    seed_2 = u32(_e154);
    let _e156 = q_1;
    param_8 = _e156;
    param_9 = 63i;
    let _e157 = seed_2;
    param_10 = _e157;
    let _e158 = mantisWindNoise_u0028_vf2_u003b_i1_u003b_u1_u003b((&param_8), (&param_9), (&param_10));
    let _e160 = q_1;
    param_11 = ((_e160 * 2f) + vec2<f32>(17.25f, 5.75f));
    param_12 = 127i;
    let _e163 = seed_2;
    param_13 = _e163;
    let _e164 = mantisWindNoise_u0028_vf2_u003b_i1_u003b_u1_u003b((&param_11), (&param_12), (&param_13));
    n = ((0.65f * _e158) + (0.35f * _e164));
    let _e167 = n;
    return smoothstep(0.2f, 0.8f, _e167);
}

fn mantisWindFrame_u0028_f1_u003b(time: ptr<function, f32>) -> i32 {
    var phi_853_: bool;

    let _e123 = (*time);
    let _e127 = unnamed_2.mantisWind[1i][2u];
    let _e128 = (_e123 != _e127);
    phi_853_ = _e128;
    if _e128 {
        let _e129 = (*time);
        let _e133 = unnamed_2.mantisWind[44i][2u];
        phi_853_ = (_e129 == _e133);
    }
    let _e136 = phi_853_;
    return select(0i, 43i, _e136);
}

fn windAt_u0028_vf3_u003b_f1_u003b(position_2: ptr<function, vec3<f32>>, time_1: ptr<function, f32>) -> vec3<f32> {
    var frame_1: i32;
    var param_14: f32;
    var mean: vec2<f32>;
    var speed_1: f32;
    var param_15: vec3<f32>;
    var param_16: i32;

    let _e130 = (*time_1);
    param_14 = _e130;
    let _e131 = mantisWindFrame_u0028_f1_u003b((&param_14));
    frame_1 = _e131;
    let _e132 = frame_1;
    let _e135 = unnamed_2.mantisWind[_e132];
    mean = _e135.xy;
    let _e137 = mean;
    if all((_e137 == vec2<f32>(0f, 0f))) {
        return vec3<f32>(0f, 0f, 0f);
    }
    let _e140 = frame_1;
    let _e144 = unnamed_2.mantisWind[_e140][2u];
    let _e145 = (*position_2);
    param_15 = _e145;
    let _e146 = frame_1;
    param_16 = _e146;
    let _e147 = mantisWindGust_u0028_vf3_u003b_i1_u003b((&param_15), (&param_16));
    speed_1 = (1f + (_e144 * (_e147 - 0.5f)));
    let _e152 = mean[0u];
    let _e153 = speed_1;
    let _e156 = mean[1u];
    let _e157 = speed_1;
    return vec3<f32>((_e152 * _e153), 0f, (_e156 * _e157));
}

fn windBend_u0028_struct_u002d_Vertex_u002d_vf3_u002d_vf3_u002d_vf41_u003b_vf3_u003b_vf4_u003b_f1_u003b_f1_u003b(v: ptr<function, Vertex>, root: ptr<function, vec3<f32>>, amount: ptr<function, vec4<f32>>, rate: ptr<function, f32>, time_2: ptr<function, f32>) {
    var frame_2: i32;
    var param_17: f32;
    var stem: vec3<f32>;
    var at: vec3<f32>;
    var reach: f32;
    var mean_1: vec2<f32>;
    var along_1: vec3<f32>;
    var local_1: vec3<f32>;
    var across: vec3<f32>;
    var phase: f32;
    var bend: vec3<f32>;
    var load: f32;
    var param_18: vec3<f32>;
    var param_19: f32;
    var param_20: f32;
    var contacts: i32;
    var local_2: i32;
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
    var param_21: vec3<f32>;
    var param_22: f32;
    var param_23: f32;
    var wave: f32;
    var flutter: f32;
    var phi_1356_: bool;

    let _e162 = (*time_2);
    param_17 = _e162;
    let _e163 = mantisWindFrame_u0028_f1_u003b((&param_17));
    frame_2 = _e163;
    let _e165 = (*v).position;
    let _e166 = (*root);
    stem = (_e165 - _e166);
    let _e169 = (*v).position;
    at = _e169;
    let _e170 = stem;
    reach = length(_e170);
    let _e172 = frame_2;
    let _e175 = unnamed_2.mantisWind[_e172];
    mean_1 = _e175.xy;
    let _e177 = mean_1;
    if all((_e177 == vec2<f32>(0f, 0f))) {
        local_1 = vec3<f32>(0f, 0f, 0f);
    } else {
        let _e181 = mean_1[0u];
        let _e183 = mean_1[1u];
        local_1 = normalize(vec3<f32>(_e181, 0f, _e183));
    }
    let _e186 = local_1;
    along_1 = _e186;
    let _e188 = along_1[2u];
    let _e191 = along_1[0u];
    across = vec3<f32>(-(_e188), 0f, _e191);
    let _e194 = (*root)[0u];
    let _e197 = (*root)[2u];
    phase = (6.2831855f * fract(((_e194 * 0.379f) + (_e197 * 0.617f))));
    bend = vec3<f32>(0f, 0f, 0f);
    let _e203 = (*amount)[0u];
    if (_e203 != 0f) {
        let _e205 = (*root);
        param_18 = _e205;
        let _e206 = (*time_2);
        param_19 = _e206;
        let _e207 = windAt_u0028_vf3_u003b_f1_u003b((&param_18), (&param_19));
        param_20 = length(_e207);
        let _e209 = mantisWindLoad_u0028_f1_u003b((&param_20));
        load = _e209;
        let _e210 = load;
        let _e212 = (*amount)[0u];
        let _e214 = along_1;
        let _e215 = (*time_2);
        let _e216 = (*rate);
        let _e218 = phase;
        let _e224 = across;
        let _e226 = (*time_2);
        let _e227 = (*rate);
        let _e230 = phase;
        bend = (((_e214 * (0.8f + (0.2f * sin(((_e215 * _e216) + _e218))))) + ((_e224 * 0.15f) * sin((((_e226 * _e227) * 0.73f) + (2f * _e230))))) * (_e210 * _e212));
    }
    let _e238 = (*amount)[3u];
    if (_e238 == 0f) {
        local_2 = 0i;
    } else {
        let _e240 = frame_2;
        let _e245 = unnamed_2.mantisWind[(_e240 + 2i)][0u];
        local_2 = i32(_e245);
    }
    let _e247 = local_2;
    contacts = _e247;
    push = vec2<f32>(0f, 0f);
    i = 0i;
    loop {
        let _e248 = i;
        let _e249 = contacts;
        if (_e248 < _e249) {
            let _e251 = frame_2;
            let _e253 = i;
            let _e257 = unnamed_2.mantisWind[((_e251 + 3i) + _e253)];
            contact = _e257;
            let _e258 = at;
            let _e260 = contact;
            away = (_e258.xz - _e260.xz);
            let _e263 = away;
            distance_ = length(_e263);
            let _e265 = distance_;
            let _e267 = contact[3u];
            if (_e265 >= _e267) {
                continue;
            }
            let _e269 = frame_2;
            let _e271 = i;
            let _e274 = i;
            let _e285 = unnamed_2.mantisWind[((_e269 + 35i) + (_e271 / 4i))][(_e274 - (i32(floor((f32(_e274) / f32(4i)))) * 4i))];
            strength = _e285;
            let _e286 = distance_;
            let _e288 = contact[3u];
            near = (1f - smoothstep(0.3f, 1f, (_e286 / _e288)));
            let _e293 = (*root)[1u];
            let _e295 = contact[1u];
            let _e299 = contact[3u];
            let _e303 = near;
            near = (_e303 * (1f - smoothstep(1f, 2f, (abs((_e293 - _e295)) / _e299))));
            let _e305 = away;
            let _e306 = distance_;
            let _e310 = near;
            let _e312 = strength;
            let _e314 = push;
            push = (_e314 + (((_e305 / vec2(max(_e306, 0.001f))) * _e310) * _e312));
            continue;
        } else {
            break;
        }
        continuing {
            let _e316 = i;
            i = (_e316 + 1i);
        }
    }
    let _e318 = push;
    pressed = length(_e318);
    let _e320 = pressed;
    if (_e320 > 1.5f) {
        let _e322 = pressed;
        let _e324 = push;
        push = (_e324 * (1.5f / _e322));
    }
    let _e327 = (*amount)[3u];
    let _e328 = push;
    let _e330 = bend;
    let _e332 = (_e330.xz + (_e328 * _e327));
    bend[0u] = _e332.x;
    bend[2u] = _e332.y;
    let _e337 = bend;
    let _e340 = reach;
    if (any((_e337 != vec3<f32>(0f, 0f, 0f))) && (_e340 > 0.0001f)) {
        let _e343 = stem;
        let _e344 = reach;
        from_ = (_e343 / vec3(_e344));
        let _e347 = stem;
        let _e348 = bend;
        to = normalize((_e347 + _e348));
        let _e351 = from_;
        let _e352 = to;
        axis = cross(_e351, _e352);
        let _e354 = (*root);
        let _e355 = to;
        let _e356 = reach;
        (*v).position = (_e354 + (_e355 * _e356));
        let _e360 = from_;
        let _e361 = to;
        turn = (1f + dot(_e360, _e361));
        let _e364 = turn;
        if (_e364 > 0.001f) {
            let _e366 = axis;
            let _e368 = (*v).normal;
            let _e370 = axis;
            let _e371 = axis;
            let _e373 = (*v).normal;
            let _e376 = turn;
            let _e381 = (*v).normal;
            (*v).normal = (_e381 + (cross(_e366, _e368) + (cross(_e370, cross(_e371, _e373)) / vec3(_e376))));
        }
    }
    let _e385 = (*amount)[1u];
    let _e386 = (_e385 != 0f);
    phi_1356_ = _e386;
    if !(_e386) {
        let _e389 = (*amount)[2u];
        phi_1356_ = (_e389 != 0f);
    }
    let _e392 = phi_1356_;
    if _e392 {
        let _e393 = at;
        param_21 = _e393;
        let _e394 = (*time_2);
        param_22 = _e394;
        let _e395 = windAt_u0028_vf3_u003b_f1_u003b((&param_21), (&param_22));
        param_23 = length(_e395);
        let _e397 = mantisWindLoad_u0028_f1_u003b((&param_23));
        load_1 = _e397;
        let _e398 = (*time_2);
        let _e399 = (*rate);
        let _e402 = phase;
        let _e404 = stem;
        wave = ((((_e398 * _e399) * 2.6f) + _e402) + dot(_e404, vec3<f32>(0.9f, 0.6f, 1.1f)));
        let _e407 = load_1;
        let _e409 = (*amount)[1u];
        let _e411 = along_1;
        let _e412 = wave;
        let _e417 = wave;
        let _e423 = across;
        let _e425 = wave;
        let _e432 = (*v).position;
        (*v).position = (_e432 + ((((_e411 * (0.45f + (0.35f * sin(_e412)))) + vec3<f32>(0f, (0.4f * sin((_e417 * 1.31f))), 0f)) + ((_e423 * 0.3f) * sin((_e425 * 0.83f)))) * (_e407 * _e409)));
        let _e435 = (*time_2);
        let _e436 = (*rate);
        let _e439 = stem;
        flutter = (((_e435 * _e436) * 7f) + dot(_e439, vec3<f32>(13f, 9f, 11f)));
        let _e442 = load_1;
        let _e445 = (*amount)[2u];
        let _e447 = flutter;
        let _e449 = flutter;
        let _e453 = flutter;
        let _e459 = (*v).position;
        (*v).position = (_e459 + (vec3<f32>(sin(_e447), sin(((_e449 * 1.17f) + 2f)), cos((_e453 * 0.91f))) * (min(_e442, 1f) * _e445)));
    }
    return;
}

fn place_u0028_mf44_u003b_vf3_u003b_f1_u003b(m_1: ptr<function, mat4x4<f32>>, local_3: ptr<function, vec3<f32>>, time_3: ptr<function, f32>) -> vec3<f32> {
    var scale: f32;
    var h_1: f32;
    var v_1: Vertex;
    var param_24: Vertex;
    var param_25: vec3<f32>;
    var param_26: vec4<f32>;
    var param_27: f32;
    var param_28: f32;
    var left: f32;
    var local_4: f32;

    let _e136 = (*m_1)[1];
    scale = length(_e136.xyz);
    let _e140 = (*local_3)[1u];
    let _e144 = unnamed.impostorSway[1u];
    h_1 = (max(_e140, 0f) / _e144);
    let _e146 = (*m_1);
    let _e147 = (*local_3);
    v_1 = Vertex((_e146 * vec4<f32>(_e147.x, _e147.y, _e147.z, 1f)).xyz, vec3<f32>(0f, 1f, 0f), vec4<f32>(1f, 1f, 1f, 1f));
    let _e157 = unnamed.impostorSway[0u];
    if (_e157 != 0f) {
        let _e159 = scale;
        let _e162 = unnamed.impostorSway[0u];
        let _e164 = h_1;
        let _e166 = h_1;
        let _e171 = unnamed.impostorSway[2u];
        let _e172 = scale;
        let _e175 = v_1;
        param_24 = _e175;
        let _e177 = (*m_1)[3];
        param_25 = _e177.xyz;
        param_26 = vec4<f32>((((_e159 * _e162) * _e164) * _e166), 0f, 0f, 0f);
        param_27 = (_e171 / sqrt(_e172));
        let _e179 = (*time_3);
        param_28 = _e179;
        windBend_u0028_struct_u002d_Vertex_u002d_vf3_u002d_vf3_u002d_vf41_u003b_vf3_u003b_vf4_u003b_f1_u003b_f1_u003b((&param_24), (&param_25), (&param_26), (&param_27), (&param_28));
        let _e180 = param_24;
        v_1 = _e180;
    }
    let _e182 = tint_1[3u];
    if (_e182 > 1f) {
        let _e185 = (*m_1)[3];
        let _e189 = unnamed.eyes[0i];
        let _e193 = tint_1[3u];
        local_4 = smoothstep(0f, 0.2f, (1f - (distance(_e185.xyz, _e189.xyz) / _e193)));
    } else {
        local_4 = 1f;
    }
    let _e197 = local_4;
    left = _e197;
    let _e199 = (*m_1)[3];
    let _e202 = v_1.position;
    let _e204 = (*m_1)[3];
    let _e207 = left;
    return (_e199.xyz + ((_e202 - _e204.xyz) * _e207));
}

fn seasonAt_u0028_vf3_u003b_f1_u003b(root_1: ptr<function, vec3<f32>>, time_4: ptr<function, f32>) -> vec4<f32> {
    var season: vec4<f32>;
    var param_29: f32;
    var y: f32;
    var param_30: vec2<i32>;
    var param_31: u32;
    var leaves: f32;
    var local_5: f32;
    var turned: f32;
    var local_6: f32;
    var local_7: f32;
    var young: f32;
    var local_8: f32;

    let _e136 = (*time_4);
    param_29 = _e136;
    let _e137 = mantisWindFrame_u0028_f1_u003b((&param_29));
    let _e141 = unnamed_2.mantisWind[(_e137 + 2i)];
    season = _e141;
    let _e143 = season[3u];
    if (_e143 == 0f) {
        return vec4<f32>(1f, 0f, 0f, 0.3f);
    }
    let _e146 = season[1u];
    let _e148 = season[2u];
    let _e149 = (*root_1);
    param_30 = vec2<i32>(floor((_e149.xz * 4f)));
    param_31 = 283u;
    let _e154 = mantisWindHash_u0028_vi2_u003b_u1_u003b((&param_30), (&param_31));
    y = (_e146 + (_e148 * ((2f * _e154) - 1f)));
    let _e159 = y;
    let _e161 = y;
    y = (_e161 - floor(_e159));
    let _e163 = y;
    if (_e163 < 0.3f) {
        let _e165 = y;
        local_5 = smoothstep(0.03f, 0.13f, _e165);
    } else {
        let _e167 = y;
        local_5 = (1f - smoothstep(0.6f, 0.73f, _e167));
    }
    let _e170 = local_5;
    leaves = _e170;
    let _e171 = y;
    if (_e171 < 0.3f) {
        let _e173 = y;
        local_6 = (1f - smoothstep(0.95f, 1.03f, (_e173 + 1f)));
    } else {
        let _e177 = y;
        if (_e177 < 0.8f) {
            let _e179 = y;
            local_7 = smoothstep(0.47f, 0.62f, _e179);
        } else {
            let _e181 = y;
            local_7 = (1f - smoothstep(0.95f, 1.03f, _e181));
        }
        let _e184 = local_7;
        local_6 = _e184;
    }
    let _e185 = local_6;
    turned = _e185;
    let _e186 = y;
    if (_e186 < 0.3f) {
        let _e188 = y;
        local_8 = (1f - smoothstep(0.08f, 0.27f, _e188));
    } else {
        let _e191 = y;
        local_8 = select(1f, 0f, (_e191 < 0.9f));
    }
    let _e194 = local_8;
    young = _e194;
    let _e195 = leaves;
    let _e196 = turned;
    let _e197 = young;
    let _e198 = y;
    return vec4<f32>(_e195, _e196, _e197, _e198);
}

fn viewAt_u0028_vf2_u003b_f1_u003b(cell_1: ptr<function, vec2<f32>>, weight: ptr<function, f32>) -> vec4<f32> {
    var a_1: f32;
    var e: f32;
    var local_9: f32;

    let _e128 = (*cell_1)[0u];
    let _e132 = unnamed.impostorShape[1u];
    a_1 = ((_e128 * 6.2831855f) / _e132);
    let _e136 = unnamed.impostorShape[2u];
    if (_e136 > 1f) {
        let _e139 = (*cell_1)[1u];
        let _e142 = unnamed.impostorShape[3u];
        let _e146 = unnamed.impostorShape[2u];
        local_9 = ((_e139 * _e142) / (_e146 - 1f));
    } else {
        local_9 = 0f;
    }
    let _e149 = local_9;
    e = _e149;
    let _e150 = a_1;
    let _e152 = e;
    let _e155 = e;
    let _e157 = a_1;
    let _e159 = e;
    let _e162 = (*weight);
    return vec4<f32>((sin(_e150) * cos(_e152)), sin(_e155), (cos(_e157) * cos(_e159)), _e162);
}

fn main_1() {
    var m_2: mat4x4<f32>;
    var eye: vec3<f32>;
    var dist: f32;
    var d: vec3<f32>;
    var flatLength: f32;
    var azimuth: f32;
    var local_10: f32;
    var right: vec3<f32>;
    var local_11: vec3<f32>;
    var up: vec3<f32>;
    var wide: f32;
    var tall: f32;
    var height: f32;
    var depth: f32;
    var spread: f32;
    var at_1: vec3<f32>;
    var local_12: vec3<f32>;
    var column: f32;
    var row: f32;
    var local_13: f32;
    var cell_2: vec2<f32>;
    var part: vec2<f32>;
    var upper: bool;
    var a_2: vec2<f32>;
    var local_14: vec2<f32>;
    var b_1: vec2<f32>;
    var c: vec2<f32>;
    var weights: vec3<f32>;
    var local_15: vec3<f32>;
    var swap: vec2<f32>;
    var swap_1: vec2<f32>;
    var param_32: vec2<f32>;
    var param_33: f32;
    var param_34: vec2<f32>;
    var param_35: f32;
    var param_36: vec2<f32>;
    var param_37: f32;
    var season_1: vec4<f32>;
    var param_38: vec3<f32>;
    var param_39: f32;
    var p_1: vec3<f32>;
    var param_40: mat4x4<f32>;
    var param_41: vec3<f32>;
    var param_42: f32;
    var before: mat4x4<f32>;
    var param_43: mat4x4<f32>;
    var param_44: vec3<f32>;
    var param_45: f32;
    var param_46: mat4x4<f32>;
    var phi_574_: bool;

    let _e171 = model0_1;
    let _e172 = model1_1;
    let _e173 = model2_1;
    let _e174 = model3_1;
    m_2 = mat4x4<f32>(vec4<f32>(_e171.x, _e171.y, _e171.z, _e171.w), vec4<f32>(_e172.x, _e172.y, _e172.z, _e172.w), vec4<f32>(_e173.x, _e173.y, _e173.z, _e173.w), vec4<f32>(_e174.x, _e174.y, _e174.z, _e174.w));
    let _e196 = m_2;
    let _e207 = unnamed.eyes[0i];
    let _e210 = m_2[3];
    let _e215 = unnamed.impostorCenter;
    eye = ((_naga_inverse_3x3_f32(mat3x3<f32>(_e196[0].xyz, _e196[1].xyz, _e196[2].xyz)) * (_e207.xyz - _e210.xyz)) - _e215.xyz);
    let _e218 = eye;
    dist = max(length(_e218), 0.0001f);
    let _e221 = eye;
    let _e222 = dist;
    d = (_e221 / vec3(_e222));
    let _e225 = d;
    flatLength = length(_e225.xz);
    let _e228 = flatLength;
    if (_e228 > 0.00001f) {
        let _e231 = d[0u];
        let _e233 = d[2u];
        local_10 = atan2(_e231, _e233);
    } else {
        local_10 = 0f;
    }
    let _e235 = local_10;
    azimuth = _e235;
    let _e236 = flatLength;
    if (_e236 > 0.00001f) {
        let _e239 = d[2u];
        let _e241 = d[0u];
        let _e244 = flatLength;
        local_11 = (vec3<f32>(_e239, 0f, -(_e241)) / vec3(_e244));
    } else {
        local_11 = vec3<f32>(1f, 0f, 0f);
    }
    let _e247 = local_11;
    right = _e247;
    let _e248 = d;
    let _e249 = right;
    up = cross(_e248, _e249);
    let _e253 = unnamed.impostorCenter[3u];
    wide = _e253;
    let _e256 = unnamed.impostorShape[0u];
    tall = _e256;
    let _e257 = tall;
    let _e258 = flatLength;
    let _e260 = wide;
    let _e262 = d[1u];
    height = ((_e257 * _e258) + (_e260 * abs(_e262)));
    let _e266 = wide;
    let _e267 = flatLength;
    let _e269 = tall;
    let _e271 = d[1u];
    depth = ((_e266 * _e267) + (_e269 * abs(_e271)));
    let _e275 = dist;
    let _e276 = dist;
    let _e277 = depth;
    let _e279 = dist;
    spread = (_e275 / max((_e276 - _e277), (0.2f * _e279)));
    let _e283 = spread;
    let _e284 = right;
    let _e286 = uv_1[0u];
    let _e290 = wide;
    let _e292 = up;
    let _e294 = uv_1[1u];
    let _e298 = height;
    at_1 = ((((_e284 * ((_e286 * 2f) - 1f)) * _e290) + ((_e292 * (1f - (_e294 * 2f))) * _e298)) * _e283);
    let _e303 = unnamed.impostorCenter;
    let _e305 = at_1;
    local_12 = (_e303.xyz + _e305);
    let _e307 = azimuth;
    let _e312 = unnamed.impostorShape[1u];
    column = (fract((_e307 / 6.2831855f)) * _e312);
    let _e316 = unnamed.impostorShape[2u];
    if (_e316 > 1f) {
        let _e319 = d[1u];
        let _e324 = unnamed.impostorShape[3u];
        let _e329 = unnamed.impostorShape[2u];
        local_13 = (clamp((asin(clamp(_e319, -1f, 1f)) / _e324), 0f, 1f) * (_e329 - 1f));
    } else {
        local_13 = 0f;
    }
    let _e332 = local_13;
    row = _e332;
    let _e333 = column;
    let _e335 = row;
    let _e339 = unnamed.impostorShape[2u];
    cell_2 = vec2<f32>(floor(_e333), min(floor(_e335), max((_e339 - 2f), 0f)));
    let _e344 = column;
    let _e345 = row;
    let _e347 = cell_2;
    part = (vec2<f32>(_e344, _e345) - _e347);
    let _e350 = part[0u];
    let _e352 = part[1u];
    upper = ((_e350 + _e352) > 1f);
    let _e355 = upper;
    if _e355 {
        let _e356 = cell_2;
        local_14 = (_e356 + vec2(1f));
    } else {
        let _e359 = cell_2;
        local_14 = _e359;
    }
    let _e360 = local_14;
    a_2 = _e360;
    let _e361 = cell_2;
    b_1 = (_e361 + vec2<f32>(1f, 0f));
    let _e363 = cell_2;
    c = (_e363 + vec2<f32>(0f, 1f));
    let _e365 = upper;
    if _e365 {
        let _e367 = part[0u];
        let _e369 = part[1u];
        let _e373 = part[1u];
        let _e376 = part[0u];
        local_15 = vec3<f32>(((_e367 + _e369) - 1f), (1f - _e373), (1f - _e376));
    } else {
        let _e380 = part[0u];
        let _e383 = part[1u];
        let _e386 = part[0u];
        let _e388 = part[1u];
        local_15 = vec3<f32>(((1f - _e380) - _e383), _e386, _e388);
    }
    let _e390 = local_15;
    weights = _e390;
    let _e391 = weights;
    let _e392 = weights;
    weights = max(((_e391 * _e392) - vec3(0.04f)), vec3(0f));
    let _e399 = weights[0u];
    let _e401 = weights[1u];
    let _e404 = weights[2u];
    let _e406 = weights;
    weights = (_e406 / vec3(((_e399 + _e401) + _e404)));
    let _e410 = weights[1u];
    let _e412 = weights[0u];
    let _e413 = (_e410 > _e412);
    phi_574_ = _e413;
    if _e413 {
        let _e415 = weights[1u];
        let _e417 = weights[2u];
        phi_574_ = (_e415 >= _e417);
    }
    let _e420 = phi_574_;
    if _e420 {
        let _e421 = a_2;
        swap = _e421;
        let _e422 = b_1;
        a_2 = _e422;
        let _e423 = swap;
        b_1 = _e423;
        let _e424 = weights;
        weights = _e424.yxz;
    } else {
        let _e427 = weights[2u];
        let _e429 = weights[0u];
        if (_e427 > _e429) {
            let _e431 = a_2;
            swap_1 = _e431;
            let _e432 = c;
            a_2 = _e432;
            let _e433 = swap_1;
            c = _e433;
            let _e434 = weights;
            weights = _e434.zyx;
        }
    }
    let _e436 = a_2;
    param_32 = _e436;
    let _e438 = weights[0u];
    param_33 = _e438;
    let _e439 = viewAt_u0028_vf2_u003b_f1_u003b((&param_32), (&param_33));
    view0_ = _e439;
    let _e440 = b_1;
    param_34 = _e440;
    let _e442 = weights[1u];
    param_35 = _e442;
    let _e443 = viewAt_u0028_vf2_u003b_f1_u003b((&param_34), (&param_35));
    view1_ = _e443;
    let _e444 = c;
    param_36 = _e444;
    let _e446 = weights[2u];
    param_37 = _e446;
    let _e447 = viewAt_u0028_vf2_u003b_f1_u003b((&param_36), (&param_37));
    view2_ = _e447;
    let _e449 = a_2[0u];
    let _e451 = b_1[0u];
    let _e453 = c[0u];
    let _e454 = vec3<f32>(_e449, _e451, _e453);
    let _e457 = unnamed.impostorShape[1u];
    let _e458 = vec3(_e457);
    let _e462 = (_e454 - (floor((_e454 / _e458)) * _e458));
    viewColumns = vec4<f32>(_e462.x, _e462.y, _e462.z, 0f);
    let _e468 = a_2[1u];
    let _e470 = b_1[1u];
    let _e472 = c[1u];
    viewRows = vec4<f32>(_e468, _e470, _e472, 0f);
    cardAutumn = vec4<f32>(1f, 1f, 1f, 1f);
    let _e476 = unnamed.impostorSeason[3u];
    if (_e476 > 0f) {
        let _e479 = m_2[3];
        param_38 = _e479.xyz;
        let _e483 = unnamed.jitterTime[2u];
        param_39 = _e483;
        let _e484 = seasonAt_u0028_vf3_u003b_f1_u003b((&param_38), (&param_39));
        season_1 = _e484;
        let _e486 = unnamed.impostorSeason;
        let _e487 = _e486.xyz;
        cardAutumn[0u] = _e487.x;
        cardAutumn[1u] = _e487.y;
        cardAutumn[2u] = _e487.z;
        let _e495 = season_1[1u];
        viewColumns[3u] = _e495;
        let _e498 = season_1[2u];
        viewRows[3u] = _e498;
        let _e502 = unnamed.impostorTile[3u];
        if (_e502 > 0f) {
            let _e505 = season_1[0u];
            if (_e505 <= 0.001f) {
                let _e509 = unnamed.impostorShape[2u];
                let _e510 = viewRows;
                let _e513 = (_e510.xyz + vec3(_e509));
                viewRows[0u] = _e513.x;
                viewRows[1u] = _e513.y;
                viewRows[2u] = _e513.z;
            } else {
                let _e521 = season_1[0u];
                let _e525 = unnamed.impostorSeason[3u];
                cardAutumn[3u] = (1f - pow((1f - _e521), _e525));
            }
        }
    }
    let _e529 = at_1;
    cardPoint = _e529;
    let _e530 = eye;
    cardEye = vec4<f32>(_e530.x, _e530.y, _e530.z, 9f);
    let _e535 = m_2;
    param_40 = _e535;
    let _e536 = local_12;
    param_41 = _e536;
    let _e539 = unnamed.jitterTime[2u];
    param_42 = _e539;
    let _e540 = place_u0028_mf44_u003b_vf3_u003b_f1_u003b((&param_40), (&param_41), (&param_42));
    p_1 = _e540;
    let _e541 = previousModel0_1;
    let _e542 = previousModel1_1;
    let _e543 = previousModel2_1;
    let _e544 = previousModel3_1;
    before = mat4x4<f32>(vec4<f32>(_e541.x, _e541.y, _e541.z, _e541.w), vec4<f32>(_e542.x, _e542.y, _e542.z, _e542.w), vec4<f32>(_e543.x, _e543.y, _e543.z, _e543.w), vec4<f32>(_e544.x, _e544.y, _e544.z, _e544.w));
    let _e567 = unnamed.viewProjection;
    let _e568 = p_1;
    currentClip = (_e567 * vec4<f32>(_e568.x, _e568.y, _e568.z, 1f));
    let _e575 = unnamed.previousViewProjection;
    let _e576 = before;
    param_43 = _e576;
    let _e577 = local_12;
    param_44 = _e577;
    let _e580 = unnamed.jitterTime[3u];
    param_45 = _e580;
    let _e581 = place_u0028_mf44_u003b_vf3_u003b_f1_u003b((&param_43), (&param_44), (&param_45));
    previousClip = (_e575 * vec4<f32>(_e581.x, _e581.y, _e581.z, 1f));
    let _e588 = unnamed.previousViewProjection;
    let _e589 = before;
    let _e591 = unnamed.impostorCenter;
    let _e593 = eye;
    let _e594 = (_e591.xyz + _e593);
    previousEye = (_e588 * (_e589 * vec4<f32>(_e594.x, _e594.y, _e594.z, 1f)));
    let _e602 = unnamed.viewProjection;
    param_46 = _e602;
    let _e603 = farDepth_u0028_mf44_u003b((&param_46));
    cardEye[3u] = _e603;
    let _e605 = currentClip;
    unnamed_1.gl_Position = _e605;
    let _e608 = unnamed.jitterTime;
    let _e611 = currentClip[3u];
    let _e614 = unnamed_1.gl_Position;
    let _e616 = (_e614.xy + (_e608.xy * _e611));
    unnamed_1.gl_Position[0u] = _e616.x;
    unnamed_1.gl_Position[1u] = _e616.y;
    let _e625 = unnamed.material[2u];
    if (_e625 > 0f) {
        let _e628 = unnamed.rasterProjection;
        let _e629 = p_1;
        unnamed_1.gl_Position = (_e628 * vec4<f32>(_e629.x, _e629.y, _e629.z, 1f));
    }
    return;
}

@vertex
fn main(@location(8) tint: vec4<f32>, @location(4) model0_: vec4<f32>, @location(5) model1_: vec4<f32>, @location(6) model2_: vec4<f32>, @location(7) model3_: vec4<f32>, @location(3) uv: vec2<f32>, @location(10) previousModel0_: vec4<f32>, @location(11) previousModel1_: vec4<f32>, @location(12) previousModel2_: vec4<f32>, @location(13) previousModel3_: vec4<f32>, @location(0) position: vec3<f32>, @location(1) normal: vec3<f32>, @location(2) color: vec4<f32>, @location(9) previousPosition: vec3<f32>) -> VertexOutput {
    tint_1 = tint;
    model0_1 = model0_;
    model1_1 = model1_;
    model2_1 = model2_;
    model3_1 = model3_;
    uv_1 = uv;
    previousModel0_1 = previousModel0_;
    previousModel1_1 = previousModel1_;
    previousModel2_1 = previousModel2_;
    previousModel3_1 = previousModel3_;
    position_3 = position;
    normal_1 = normal;
    color_1 = color;
    previousPosition_1 = previousPosition;
    main_1();
    let _e41 = view0_;
    let _e42 = view1_;
    let _e43 = view2_;
    let _e44 = viewColumns;
    let _e45 = viewRows;
    let _e46 = cardAutumn;
    let _e47 = cardPoint;
    let _e48 = cardEye;
    let _e49 = currentClip;
    let _e50 = previousClip;
    let _e51 = previousEye;
    let _e52 = unnamed_1.gl_Position;
    return VertexOutput(_e41, _e42, _e43, _e44, _e45, _e46, _e47, _e48, _e49, _e50, _e51, _e52);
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
