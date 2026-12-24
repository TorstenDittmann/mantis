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
    @builtin(position) @invariant gl_Position: vec4<f32>,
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
var<private> cardPoint: vec3<f32>;
var<private> cardEye: vec4<f32>;
var<private> unnamed_1: gl_PerVertex = gl_PerVertex(vec4<f32>(0f, 0f, 0f, 1f), 1f, array<f32, 1>(), array<f32, 1>());
@group(1) @binding(2)
var<uniform> unnamed_2: MantisWind;
var<private> position_3: vec3<f32>;
var<private> normal_1: vec3<f32>;
var<private> color_1: vec4<f32>;

fn farDepth_u0028_mf44_u003b(m: ptr<function, mat4x4<f32>>) -> f32 {
    var w: vec3<f32>;
    var along: f32;
    var local: f32;

    let _e118 = (*m)[0][3u];
    let _e121 = (*m)[1][3u];
    let _e124 = (*m)[2][3u];
    w = vec3<f32>(_e118, _e121, _e124);
    let _e126 = w;
    let _e127 = w;
    along = dot(_e126, _e127);
    let _e129 = along;
    if (_e129 > 0.000000000001f) {
        let _e133 = (*m)[0][2u];
        let _e136 = (*m)[1][2u];
        let _e139 = (*m)[2][2u];
        let _e141 = w;
        let _e143 = along;
        local = (dot(vec3<f32>(_e133, _e136, _e139), _e141) / _e143);
    } else {
        local = 9f;
    }
    let _e145 = local;
    return _e145;
}

fn mantisWindLoad_u0028_f1_u003b(speed: ptr<function, f32>) -> f32 {
    var x: f32;

    let _e114 = (*speed);
    let _e115 = (*speed);
    x = ((_e114 * _e115) / 100f);
    let _e118 = x;
    let _e120 = x;
    return ((1.3f * _e118) / (1f + (0.3f * _e120)));
}

fn mantisWindHash_u0028_vi2_u003b_u1_u003b(cell: ptr<function, vec2<i32>>, seed: ptr<function, u32>) -> f32 {
    var h: u32;

    let _e115 = (*seed);
    let _e118 = (*cell)[0u];
    let _e123 = (*cell)[1u];
    h = (((_e115 * 2654435761u) ^ (bitcast<u32>(_e118) * 2246822519u)) ^ (bitcast<u32>(_e123) * 3266489917u));
    let _e127 = h;
    let _e130 = h;
    h = (_e130 ^ (_e127 >> u32(16i)));
    let _e132 = h;
    h = (_e132 * 2146121005u);
    let _e134 = h;
    let _e137 = h;
    h = (_e137 ^ (_e134 >> u32(15i)));
    let _e139 = h;
    h = (_e139 * 2221713035u);
    let _e141 = h;
    let _e144 = h;
    h = (_e144 ^ (_e141 >> u32(16i)));
    let _e146 = h;
    return (f32((_e146 >> u32(8i))) / 16777216f);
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

    let _e127 = (*p);
    q = floor(_e127);
    let _e129 = (*p);
    let _e130 = q;
    f = (_e129 - _e130);
    let _e132 = q;
    let _e134 = (*mask);
    a = (vec2<i32>(_e132) & vec2(_e134));
    let _e137 = q;
    let _e141 = (*mask);
    b = ((vec2<i32>(_e137) + vec2(1i)) & vec2(_e141));
    let _e144 = f;
    let _e145 = f;
    let _e147 = f;
    f = ((_e144 * _e145) * (vec2(3f) - (_e147 * 2f)));
    let _e152 = a;
    param = _e152;
    let _e153 = (*seed_1);
    param_1 = _e153;
    let _e154 = mantisWindHash_u0028_vi2_u003b_u1_u003b((&param), (&param_1));
    let _e156 = b[0u];
    let _e158 = a[1u];
    param_2 = vec2<i32>(_e156, _e158);
    let _e160 = (*seed_1);
    param_3 = _e160;
    let _e161 = mantisWindHash_u0028_vi2_u003b_u1_u003b((&param_2), (&param_3));
    let _e163 = f[0u];
    let _e166 = a[0u];
    let _e168 = b[1u];
    param_4 = vec2<i32>(_e166, _e168);
    let _e170 = (*seed_1);
    param_5 = _e170;
    let _e171 = mantisWindHash_u0028_vi2_u003b_u1_u003b((&param_4), (&param_5));
    let _e172 = b;
    param_6 = _e172;
    let _e173 = (*seed_1);
    param_7 = _e173;
    let _e174 = mantisWindHash_u0028_vi2_u003b_u1_u003b((&param_6), (&param_7));
    let _e176 = f[0u];
    let _e179 = f[1u];
    return mix(mix(_e154, _e161, _e163), mix(_e171, _e174, _e176), _e179);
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

    let _e123 = (*position_1);
    let _e125 = (*frame);
    let _e129 = unnamed_2.mantisWind[(_e125 + 1i)];
    let _e132 = (*frame);
    let _e136 = unnamed_2.mantisWind[_e132][3u];
    q_1 = ((_e123.xz - _e129.xy) / vec2(_e136));
    let _e139 = (*frame);
    let _e144 = unnamed_2.mantisWind[(_e139 + 1i)][3u];
    seed_2 = u32(_e144);
    let _e146 = q_1;
    param_8 = _e146;
    param_9 = 63i;
    let _e147 = seed_2;
    param_10 = _e147;
    let _e148 = mantisWindNoise_u0028_vf2_u003b_i1_u003b_u1_u003b((&param_8), (&param_9), (&param_10));
    let _e150 = q_1;
    param_11 = ((_e150 * 2f) + vec2<f32>(17.25f, 5.75f));
    param_12 = 127i;
    let _e153 = seed_2;
    param_13 = _e153;
    let _e154 = mantisWindNoise_u0028_vf2_u003b_i1_u003b_u1_u003b((&param_11), (&param_12), (&param_13));
    n = ((0.65f * _e148) + (0.35f * _e154));
    let _e157 = n;
    return smoothstep(0.2f, 0.8f, _e157);
}

fn mantisWindFrame_u0028_f1_u003b(time: ptr<function, f32>) -> i32 {
    var phi_759_: bool;

    let _e113 = (*time);
    let _e117 = unnamed_2.mantisWind[1i][2u];
    let _e118 = (_e113 != _e117);
    phi_759_ = _e118;
    if _e118 {
        let _e119 = (*time);
        let _e123 = unnamed_2.mantisWind[44i][2u];
        phi_759_ = (_e119 == _e123);
    }
    let _e126 = phi_759_;
    return select(0i, 43i, _e126);
}

fn windAt_u0028_vf3_u003b_f1_u003b(position_2: ptr<function, vec3<f32>>, time_1: ptr<function, f32>) -> vec3<f32> {
    var frame_1: i32;
    var param_14: f32;
    var mean: vec2<f32>;
    var speed_1: f32;
    var param_15: vec3<f32>;
    var param_16: i32;

    let _e120 = (*time_1);
    param_14 = _e120;
    let _e121 = mantisWindFrame_u0028_f1_u003b((&param_14));
    frame_1 = _e121;
    let _e122 = frame_1;
    let _e125 = unnamed_2.mantisWind[_e122];
    mean = _e125.xy;
    let _e127 = mean;
    if all((_e127 == vec2<f32>(0f, 0f))) {
        return vec3<f32>(0f, 0f, 0f);
    }
    let _e130 = frame_1;
    let _e134 = unnamed_2.mantisWind[_e130][2u];
    let _e135 = (*position_2);
    param_15 = _e135;
    let _e136 = frame_1;
    param_16 = _e136;
    let _e137 = mantisWindGust_u0028_vf3_u003b_i1_u003b((&param_15), (&param_16));
    speed_1 = (1f + (_e134 * (_e137 - 0.5f)));
    let _e142 = mean[0u];
    let _e143 = speed_1;
    let _e146 = mean[1u];
    let _e147 = speed_1;
    return vec3<f32>((_e142 * _e143), 0f, (_e146 * _e147));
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
    var phi_1262_: bool;

    let _e152 = (*time_2);
    param_17 = _e152;
    let _e153 = mantisWindFrame_u0028_f1_u003b((&param_17));
    frame_2 = _e153;
    let _e155 = (*v).position;
    let _e156 = (*root);
    stem = (_e155 - _e156);
    let _e159 = (*v).position;
    at = _e159;
    let _e160 = stem;
    reach = length(_e160);
    let _e162 = frame_2;
    let _e165 = unnamed_2.mantisWind[_e162];
    mean_1 = _e165.xy;
    let _e167 = mean_1;
    if all((_e167 == vec2<f32>(0f, 0f))) {
        local_1 = vec3<f32>(0f, 0f, 0f);
    } else {
        let _e171 = mean_1[0u];
        let _e173 = mean_1[1u];
        local_1 = normalize(vec3<f32>(_e171, 0f, _e173));
    }
    let _e176 = local_1;
    along_1 = _e176;
    let _e178 = along_1[2u];
    let _e181 = along_1[0u];
    across = vec3<f32>(-(_e178), 0f, _e181);
    let _e184 = (*root)[0u];
    let _e187 = (*root)[2u];
    phase = (6.2831855f * fract(((_e184 * 0.379f) + (_e187 * 0.617f))));
    bend = vec3<f32>(0f, 0f, 0f);
    let _e193 = (*amount)[0u];
    if (_e193 != 0f) {
        let _e195 = (*root);
        param_18 = _e195;
        let _e196 = (*time_2);
        param_19 = _e196;
        let _e197 = windAt_u0028_vf3_u003b_f1_u003b((&param_18), (&param_19));
        param_20 = length(_e197);
        let _e199 = mantisWindLoad_u0028_f1_u003b((&param_20));
        load = _e199;
        let _e200 = load;
        let _e202 = (*amount)[0u];
        let _e204 = along_1;
        let _e205 = (*time_2);
        let _e206 = (*rate);
        let _e208 = phase;
        let _e214 = across;
        let _e216 = (*time_2);
        let _e217 = (*rate);
        let _e220 = phase;
        bend = (((_e204 * (0.8f + (0.2f * sin(((_e205 * _e206) + _e208))))) + ((_e214 * 0.15f) * sin((((_e216 * _e217) * 0.73f) + (2f * _e220))))) * (_e200 * _e202));
    }
    let _e228 = (*amount)[3u];
    if (_e228 == 0f) {
        local_2 = 0i;
    } else {
        let _e230 = frame_2;
        let _e235 = unnamed_2.mantisWind[(_e230 + 2i)][0u];
        local_2 = i32(_e235);
    }
    let _e237 = local_2;
    contacts = _e237;
    push = vec2<f32>(0f, 0f);
    i = 0i;
    loop {
        let _e238 = i;
        let _e239 = contacts;
        if (_e238 < _e239) {
            let _e241 = frame_2;
            let _e243 = i;
            let _e247 = unnamed_2.mantisWind[((_e241 + 3i) + _e243)];
            contact = _e247;
            let _e248 = at;
            let _e250 = contact;
            away = (_e248.xz - _e250.xz);
            let _e253 = away;
            distance_ = length(_e253);
            let _e255 = distance_;
            let _e257 = contact[3u];
            if (_e255 >= _e257) {
                continue;
            }
            let _e259 = frame_2;
            let _e261 = i;
            let _e264 = i;
            let _e275 = unnamed_2.mantisWind[((_e259 + 35i) + (_e261 / 4i))][(_e264 - (i32(floor((f32(_e264) / f32(4i)))) * 4i))];
            strength = _e275;
            let _e276 = distance_;
            let _e278 = contact[3u];
            near = (1f - smoothstep(0.3f, 1f, (_e276 / _e278)));
            let _e283 = (*root)[1u];
            let _e285 = contact[1u];
            let _e289 = contact[3u];
            let _e293 = near;
            near = (_e293 * (1f - smoothstep(1f, 2f, (abs((_e283 - _e285)) / _e289))));
            let _e295 = away;
            let _e296 = distance_;
            let _e300 = near;
            let _e302 = strength;
            let _e304 = push;
            push = (_e304 + (((_e295 / vec2(max(_e296, 0.001f))) * _e300) * _e302));
            continue;
        } else {
            break;
        }
        continuing {
            let _e306 = i;
            i = (_e306 + 1i);
        }
    }
    let _e308 = push;
    pressed = length(_e308);
    let _e310 = pressed;
    if (_e310 > 1.5f) {
        let _e312 = pressed;
        let _e314 = push;
        push = (_e314 * (1.5f / _e312));
    }
    let _e317 = (*amount)[3u];
    let _e318 = push;
    let _e320 = bend;
    let _e322 = (_e320.xz + (_e318 * _e317));
    bend[0u] = _e322.x;
    bend[2u] = _e322.y;
    let _e327 = bend;
    let _e330 = reach;
    if (any((_e327 != vec3<f32>(0f, 0f, 0f))) && (_e330 > 0.0001f)) {
        let _e333 = stem;
        let _e334 = reach;
        from_ = (_e333 / vec3(_e334));
        let _e337 = stem;
        let _e338 = bend;
        to = normalize((_e337 + _e338));
        let _e341 = from_;
        let _e342 = to;
        axis = cross(_e341, _e342);
        let _e344 = (*root);
        let _e345 = to;
        let _e346 = reach;
        (*v).position = (_e344 + (_e345 * _e346));
        let _e350 = from_;
        let _e351 = to;
        turn = (1f + dot(_e350, _e351));
        let _e354 = turn;
        if (_e354 > 0.001f) {
            let _e356 = axis;
            let _e358 = (*v).normal;
            let _e360 = axis;
            let _e361 = axis;
            let _e363 = (*v).normal;
            let _e366 = turn;
            let _e371 = (*v).normal;
            (*v).normal = (_e371 + (cross(_e356, _e358) + (cross(_e360, cross(_e361, _e363)) / vec3(_e366))));
        }
    }
    let _e375 = (*amount)[1u];
    let _e376 = (_e375 != 0f);
    phi_1262_ = _e376;
    if !(_e376) {
        let _e379 = (*amount)[2u];
        phi_1262_ = (_e379 != 0f);
    }
    let _e382 = phi_1262_;
    if _e382 {
        let _e383 = at;
        param_21 = _e383;
        let _e384 = (*time_2);
        param_22 = _e384;
        let _e385 = windAt_u0028_vf3_u003b_f1_u003b((&param_21), (&param_22));
        param_23 = length(_e385);
        let _e387 = mantisWindLoad_u0028_f1_u003b((&param_23));
        load_1 = _e387;
        let _e388 = (*time_2);
        let _e389 = (*rate);
        let _e392 = phase;
        let _e394 = stem;
        wave = ((((_e388 * _e389) * 2.6f) + _e392) + dot(_e394, vec3<f32>(0.9f, 0.6f, 1.1f)));
        let _e397 = load_1;
        let _e399 = (*amount)[1u];
        let _e401 = along_1;
        let _e402 = wave;
        let _e407 = wave;
        let _e413 = across;
        let _e415 = wave;
        let _e422 = (*v).position;
        (*v).position = (_e422 + ((((_e401 * (0.45f + (0.35f * sin(_e402)))) + vec3<f32>(0f, (0.4f * sin((_e407 * 1.31f))), 0f)) + ((_e413 * 0.3f) * sin((_e415 * 0.83f)))) * (_e397 * _e399)));
        let _e425 = (*time_2);
        let _e426 = (*rate);
        let _e429 = stem;
        flutter = (((_e425 * _e426) * 7f) + dot(_e429, vec3<f32>(13f, 9f, 11f)));
        let _e432 = load_1;
        let _e435 = (*amount)[2u];
        let _e437 = flutter;
        let _e439 = flutter;
        let _e443 = flutter;
        let _e449 = (*v).position;
        (*v).position = (_e449 + (vec3<f32>(sin(_e437), sin(((_e439 * 1.17f) + 2f)), cos((_e443 * 0.91f))) * (min(_e432, 1f) * _e435)));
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

    let _e126 = (*m_1)[1];
    scale = length(_e126.xyz);
    let _e130 = (*local_3)[1u];
    let _e134 = unnamed.impostorSway[1u];
    h_1 = (max(_e130, 0f) / _e134);
    let _e136 = (*m_1);
    let _e137 = (*local_3);
    v_1 = Vertex((_e136 * vec4<f32>(_e137.x, _e137.y, _e137.z, 1f)).xyz, vec3<f32>(0f, 1f, 0f), vec4<f32>(1f, 1f, 1f, 1f));
    let _e147 = unnamed.impostorSway[0u];
    if (_e147 != 0f) {
        let _e149 = scale;
        let _e152 = unnamed.impostorSway[0u];
        let _e154 = h_1;
        let _e156 = h_1;
        let _e161 = unnamed.impostorSway[2u];
        let _e162 = scale;
        let _e165 = v_1;
        param_24 = _e165;
        let _e167 = (*m_1)[3];
        param_25 = _e167.xyz;
        param_26 = vec4<f32>((((_e149 * _e152) * _e154) * _e156), 0f, 0f, 0f);
        param_27 = (_e161 / sqrt(_e162));
        let _e169 = (*time_3);
        param_28 = _e169;
        windBend_u0028_struct_u002d_Vertex_u002d_vf3_u002d_vf3_u002d_vf41_u003b_vf3_u003b_vf4_u003b_f1_u003b_f1_u003b((&param_24), (&param_25), (&param_26), (&param_27), (&param_28));
        let _e170 = param_24;
        v_1 = _e170;
    }
    let _e172 = tint_1[3u];
    if (_e172 > 1f) {
        let _e175 = (*m_1)[3];
        let _e178 = unnamed.eyeTime;
        let _e182 = tint_1[3u];
        local_4 = smoothstep(0f, 0.2f, (1f - (distance(_e175.xyz, _e178.xyz) / _e182)));
    } else {
        local_4 = 1f;
    }
    let _e186 = local_4;
    left = _e186;
    let _e188 = (*m_1)[3];
    let _e191 = v_1.position;
    let _e193 = (*m_1)[3];
    let _e196 = left;
    return (_e188.xyz + ((_e191 - _e193.xyz) * _e196));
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

    let _e126 = (*time_4);
    param_29 = _e126;
    let _e127 = mantisWindFrame_u0028_f1_u003b((&param_29));
    let _e131 = unnamed_2.mantisWind[(_e127 + 2i)];
    season = _e131;
    let _e133 = season[3u];
    if (_e133 == 0f) {
        return vec4<f32>(1f, 0f, 0f, 0.3f);
    }
    let _e136 = season[1u];
    let _e138 = season[2u];
    let _e139 = (*root_1);
    param_30 = vec2<i32>(floor((_e139.xz * 4f)));
    param_31 = 283u;
    let _e144 = mantisWindHash_u0028_vi2_u003b_u1_u003b((&param_30), (&param_31));
    y = (_e136 + (_e138 * ((2f * _e144) - 1f)));
    let _e149 = y;
    let _e151 = y;
    y = (_e151 - floor(_e149));
    let _e153 = y;
    if (_e153 < 0.3f) {
        let _e155 = y;
        local_5 = smoothstep(0.03f, 0.13f, _e155);
    } else {
        let _e157 = y;
        local_5 = (1f - smoothstep(0.6f, 0.73f, _e157));
    }
    let _e160 = local_5;
    leaves = _e160;
    let _e161 = y;
    if (_e161 < 0.3f) {
        let _e163 = y;
        local_6 = (1f - smoothstep(0.95f, 1.03f, (_e163 + 1f)));
    } else {
        let _e167 = y;
        if (_e167 < 0.8f) {
            let _e169 = y;
            local_7 = smoothstep(0.47f, 0.62f, _e169);
        } else {
            let _e171 = y;
            local_7 = (1f - smoothstep(0.95f, 1.03f, _e171));
        }
        let _e174 = local_7;
        local_6 = _e174;
    }
    let _e175 = local_6;
    turned = _e175;
    let _e176 = y;
    if (_e176 < 0.3f) {
        let _e178 = y;
        local_8 = (1f - smoothstep(0.08f, 0.27f, _e178));
    } else {
        let _e181 = y;
        local_8 = select(1f, 0f, (_e181 < 0.9f));
    }
    let _e184 = local_8;
    young = _e184;
    let _e185 = leaves;
    let _e186 = turned;
    let _e187 = young;
    let _e188 = y;
    return vec4<f32>(_e185, _e186, _e187, _e188);
}

fn viewAt_u0028_vf2_u003b_f1_u003b(cell_1: ptr<function, vec2<f32>>, weight: ptr<function, f32>) -> vec4<f32> {
    var a_1: f32;
    var e: f32;
    var local_9: f32;

    let _e118 = (*cell_1)[0u];
    let _e122 = unnamed.impostorShape[1u];
    a_1 = ((_e118 * 6.2831855f) / _e122);
    let _e126 = unnamed.impostorShape[2u];
    if (_e126 > 1f) {
        let _e129 = (*cell_1)[1u];
        let _e132 = unnamed.impostorShape[3u];
        let _e136 = unnamed.impostorShape[2u];
        local_9 = ((_e129 * _e132) / (_e136 - 1f));
    } else {
        local_9 = 0f;
    }
    let _e139 = local_9;
    e = _e139;
    let _e140 = a_1;
    let _e142 = e;
    let _e145 = e;
    let _e147 = a_1;
    let _e149 = e;
    let _e152 = (*weight);
    return vec4<f32>((sin(_e140) * cos(_e142)), sin(_e145), (cos(_e147) * cos(_e149)), _e152);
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
    var param_43: mat4x4<f32>;
    var phi_572_: bool;

    let _e157 = model0_1;
    let _e158 = model1_1;
    let _e159 = model2_1;
    let _e160 = model3_1;
    m_2 = mat4x4<f32>(vec4<f32>(_e157.x, _e157.y, _e157.z, _e157.w), vec4<f32>(_e158.x, _e158.y, _e158.z, _e158.w), vec4<f32>(_e159.x, _e159.y, _e159.z, _e159.w), vec4<f32>(_e160.x, _e160.y, _e160.z, _e160.w));
    let _e182 = m_2;
    let _e192 = unnamed.eyeTime;
    let _e195 = m_2[3];
    let _e200 = unnamed.impostorCenter;
    eye = ((_naga_inverse_3x3_f32(mat3x3<f32>(_e182[0].xyz, _e182[1].xyz, _e182[2].xyz)) * (_e192.xyz - _e195.xyz)) - _e200.xyz);
    let _e203 = eye;
    dist = max(length(_e203), 0.0001f);
    let _e206 = eye;
    let _e207 = dist;
    d = (_e206 / vec3(_e207));
    let _e210 = d;
    flatLength = length(_e210.xz);
    let _e213 = flatLength;
    if (_e213 > 0.00001f) {
        let _e216 = d[0u];
        let _e218 = d[2u];
        local_10 = atan2(_e216, _e218);
    } else {
        local_10 = 0f;
    }
    let _e220 = local_10;
    azimuth = _e220;
    let _e221 = flatLength;
    if (_e221 > 0.00001f) {
        let _e224 = d[2u];
        let _e226 = d[0u];
        let _e229 = flatLength;
        local_11 = (vec3<f32>(_e224, 0f, -(_e226)) / vec3(_e229));
    } else {
        local_11 = vec3<f32>(1f, 0f, 0f);
    }
    let _e232 = local_11;
    right = _e232;
    let _e233 = d;
    let _e234 = right;
    up = cross(_e233, _e234);
    let _e238 = unnamed.impostorCenter[3u];
    wide = _e238;
    let _e241 = unnamed.impostorShape[0u];
    tall = _e241;
    let _e242 = tall;
    let _e243 = flatLength;
    let _e245 = wide;
    let _e247 = d[1u];
    height = ((_e242 * _e243) + (_e245 * abs(_e247)));
    let _e251 = wide;
    let _e252 = flatLength;
    let _e254 = tall;
    let _e256 = d[1u];
    depth = ((_e251 * _e252) + (_e254 * abs(_e256)));
    let _e260 = dist;
    let _e261 = dist;
    let _e262 = depth;
    let _e264 = dist;
    spread = (_e260 / max((_e261 - _e262), (0.2f * _e264)));
    let _e268 = spread;
    let _e269 = right;
    let _e271 = uv_1[0u];
    let _e275 = wide;
    let _e277 = up;
    let _e279 = uv_1[1u];
    let _e283 = height;
    at_1 = ((((_e269 * ((_e271 * 2f) - 1f)) * _e275) + ((_e277 * (1f - (_e279 * 2f))) * _e283)) * _e268);
    let _e288 = unnamed.impostorCenter;
    let _e290 = at_1;
    local_12 = (_e288.xyz + _e290);
    let _e292 = azimuth;
    let _e297 = unnamed.impostorShape[1u];
    column = (fract((_e292 / 6.2831855f)) * _e297);
    let _e301 = unnamed.impostorShape[2u];
    if (_e301 > 1f) {
        let _e304 = d[1u];
        let _e309 = unnamed.impostorShape[3u];
        let _e314 = unnamed.impostorShape[2u];
        local_13 = (clamp((asin(clamp(_e304, -1f, 1f)) / _e309), 0f, 1f) * (_e314 - 1f));
    } else {
        local_13 = 0f;
    }
    let _e317 = local_13;
    row = _e317;
    let _e318 = column;
    let _e320 = row;
    let _e324 = unnamed.impostorShape[2u];
    cell_2 = vec2<f32>(floor(_e318), min(floor(_e320), max((_e324 - 2f), 0f)));
    let _e329 = column;
    let _e330 = row;
    let _e332 = cell_2;
    part = (vec2<f32>(_e329, _e330) - _e332);
    let _e335 = part[0u];
    let _e337 = part[1u];
    upper = ((_e335 + _e337) > 1f);
    let _e340 = upper;
    if _e340 {
        let _e341 = cell_2;
        local_14 = (_e341 + vec2(1f));
    } else {
        let _e344 = cell_2;
        local_14 = _e344;
    }
    let _e345 = local_14;
    a_2 = _e345;
    let _e346 = cell_2;
    b_1 = (_e346 + vec2<f32>(1f, 0f));
    let _e348 = cell_2;
    c = (_e348 + vec2<f32>(0f, 1f));
    let _e350 = upper;
    if _e350 {
        let _e352 = part[0u];
        let _e354 = part[1u];
        let _e358 = part[1u];
        let _e361 = part[0u];
        local_15 = vec3<f32>(((_e352 + _e354) - 1f), (1f - _e358), (1f - _e361));
    } else {
        let _e365 = part[0u];
        let _e368 = part[1u];
        let _e371 = part[0u];
        let _e373 = part[1u];
        local_15 = vec3<f32>(((1f - _e365) - _e368), _e371, _e373);
    }
    let _e375 = local_15;
    weights = _e375;
    let _e376 = weights;
    let _e377 = weights;
    weights = max(((_e376 * _e377) - vec3(0.04f)), vec3(0f));
    let _e384 = weights[0u];
    let _e386 = weights[1u];
    let _e389 = weights[2u];
    let _e391 = weights;
    weights = (_e391 / vec3(((_e384 + _e386) + _e389)));
    let _e395 = weights[1u];
    let _e397 = weights[0u];
    let _e398 = (_e395 > _e397);
    phi_572_ = _e398;
    if _e398 {
        let _e400 = weights[1u];
        let _e402 = weights[2u];
        phi_572_ = (_e400 >= _e402);
    }
    let _e405 = phi_572_;
    if _e405 {
        let _e406 = a_2;
        swap = _e406;
        let _e407 = b_1;
        a_2 = _e407;
        let _e408 = swap;
        b_1 = _e408;
        let _e409 = weights;
        weights = _e409.yxz;
    } else {
        let _e412 = weights[2u];
        let _e414 = weights[0u];
        if (_e412 > _e414) {
            let _e416 = a_2;
            swap_1 = _e416;
            let _e417 = c;
            a_2 = _e417;
            let _e418 = swap_1;
            c = _e418;
            let _e419 = weights;
            weights = _e419.zyx;
        }
    }
    let _e421 = a_2;
    param_32 = _e421;
    let _e423 = weights[0u];
    param_33 = _e423;
    let _e424 = viewAt_u0028_vf2_u003b_f1_u003b((&param_32), (&param_33));
    view0_ = _e424;
    let _e425 = b_1;
    param_34 = _e425;
    let _e427 = weights[1u];
    param_35 = _e427;
    let _e428 = viewAt_u0028_vf2_u003b_f1_u003b((&param_34), (&param_35));
    view1_ = _e428;
    let _e429 = c;
    param_36 = _e429;
    let _e431 = weights[2u];
    param_37 = _e431;
    let _e432 = viewAt_u0028_vf2_u003b_f1_u003b((&param_36), (&param_37));
    view2_ = _e432;
    let _e434 = a_2[0u];
    let _e436 = b_1[0u];
    let _e438 = c[0u];
    let _e439 = vec3<f32>(_e434, _e436, _e438);
    let _e442 = unnamed.impostorShape[1u];
    let _e443 = vec3(_e442);
    let _e447 = (_e439 - (floor((_e439 / _e443)) * _e443));
    viewColumns = vec4<f32>(_e447.x, _e447.y, _e447.z, 0f);
    let _e453 = a_2[1u];
    let _e455 = b_1[1u];
    let _e457 = c[1u];
    viewRows = vec4<f32>(_e453, _e455, _e457, 0f);
    cardAutumn = vec4<f32>(1f, 1f, 1f, 1f);
    let _e461 = unnamed.impostorSeason[3u];
    if (_e461 > 0f) {
        let _e464 = m_2[3];
        param_38 = _e464.xyz;
        let _e468 = unnamed.eyeTime[3u];
        param_39 = _e468;
        let _e469 = seasonAt_u0028_vf3_u003b_f1_u003b((&param_38), (&param_39));
        season_1 = _e469;
        let _e471 = unnamed.impostorSeason;
        let _e472 = _e471.xyz;
        cardAutumn[0u] = _e472.x;
        cardAutumn[1u] = _e472.y;
        cardAutumn[2u] = _e472.z;
        let _e480 = season_1[1u];
        viewColumns[3u] = _e480;
        let _e483 = season_1[2u];
        viewRows[3u] = _e483;
        let _e487 = unnamed.impostorTile[3u];
        if (_e487 > 0f) {
            let _e490 = season_1[0u];
            if (_e490 <= 0.001f) {
                let _e494 = unnamed.impostorShape[2u];
                let _e495 = viewRows;
                let _e498 = (_e495.xyz + vec3(_e494));
                viewRows[0u] = _e498.x;
                viewRows[1u] = _e498.y;
                viewRows[2u] = _e498.z;
            } else {
                let _e506 = season_1[0u];
                let _e510 = unnamed.impostorSeason[3u];
                cardAutumn[3u] = (1f - pow((1f - _e506), _e510));
            }
        }
    }
    let _e514 = at_1;
    cardPoint = _e514;
    let _e515 = eye;
    cardEye = vec4<f32>(_e515.x, _e515.y, _e515.z, 9f);
    let _e520 = m_2;
    param_40 = _e520;
    let _e521 = local_12;
    param_41 = _e521;
    let _e524 = unnamed.eyeTime[3u];
    param_42 = _e524;
    let _e525 = place_u0028_mf44_u003b_vf3_u003b_f1_u003b((&param_40), (&param_41), (&param_42));
    p_1 = _e525;
    let _e527 = unnamed.lightViewProjection;
    let _e528 = p_1;
    unnamed_1.gl_Position = (_e527 * vec4<f32>(_e528.x, _e528.y, _e528.z, 1f));
    let _e536 = unnamed.lightViewProjection;
    param_43 = _e536;
    let _e537 = farDepth_u0028_mf44_u003b((&param_43));
    cardEye[3u] = _e537;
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
    position_3 = position;
    normal_1 = normal;
    color_1 = color;
    main_1();
    let _e28 = view0_;
    let _e29 = view1_;
    let _e30 = view2_;
    let _e31 = viewColumns;
    let _e32 = viewRows;
    let _e33 = cardAutumn;
    let _e34 = cardPoint;
    let _e35 = cardEye;
    let _e36 = unnamed_1.gl_Position;
    return VertexOutput(_e28, _e29, _e30, _e31, _e32, _e33, _e34, _e35, _e36);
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
