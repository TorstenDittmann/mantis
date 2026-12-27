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
    @builtin(position) @invariant gl_Position: vec4<f32>,
    @location(6) member_7: vec4<f32>,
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
var<private> unnamed_1: gl_PerVertex = gl_PerVertex(vec4<f32>(0f, 0f, 0f, 1f), 1f, array<f32, 1>(), array<f32, 1>());
var<private> cardPlace: vec4<f32>;
@group(1) @binding(2)
var<uniform> unnamed_2: MantisWind;
var<private> position_3: vec3<f32>;
var<private> normal_1: vec3<f32>;
var<private> color_1: vec4<f32>;

fn farDepth_u0028_mf44_u003b(m: ptr<function, mat4x4<f32>>) -> f32 {
    var w: vec3<f32>;
    var along: f32;
    var local: f32;

    let _e120 = (*m)[0][3u];
    let _e123 = (*m)[1][3u];
    let _e126 = (*m)[2][3u];
    w = vec3<f32>(_e120, _e123, _e126);
    let _e128 = w;
    let _e129 = w;
    along = dot(_e128, _e129);
    let _e131 = along;
    if (_e131 > 0.000000000001f) {
        let _e135 = (*m)[0][2u];
        let _e138 = (*m)[1][2u];
        let _e141 = (*m)[2][2u];
        let _e143 = w;
        let _e145 = along;
        local = (dot(vec3<f32>(_e135, _e138, _e141), _e143) / _e145);
    } else {
        local = 9f;
    }
    let _e147 = local;
    return _e147;
}

fn mantisWindLoad_u0028_f1_u003b(speed: ptr<function, f32>) -> f32 {
    var x: f32;

    let _e116 = (*speed);
    let _e117 = (*speed);
    x = ((_e116 * _e117) / 100f);
    let _e120 = x;
    let _e122 = x;
    return ((1.3f * _e120) / (1f + (0.3f * _e122)));
}

fn mantisWindHash_u0028_vi2_u003b_u1_u003b(cell: ptr<function, vec2<i32>>, seed: ptr<function, u32>) -> f32 {
    var h: u32;

    let _e117 = (*seed);
    let _e120 = (*cell)[0u];
    let _e125 = (*cell)[1u];
    h = (((_e117 * 2654435761u) ^ (bitcast<u32>(_e120) * 2246822519u)) ^ (bitcast<u32>(_e125) * 3266489917u));
    let _e129 = h;
    let _e132 = h;
    h = (_e132 ^ (_e129 >> u32(16i)));
    let _e134 = h;
    h = (_e134 * 2146121005u);
    let _e136 = h;
    let _e139 = h;
    h = (_e139 ^ (_e136 >> u32(15i)));
    let _e141 = h;
    h = (_e141 * 2221713035u);
    let _e143 = h;
    let _e146 = h;
    h = (_e146 ^ (_e143 >> u32(16i)));
    let _e148 = h;
    return (f32((_e148 >> u32(8i))) / 16777216f);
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

    let _e129 = (*p);
    q = floor(_e129);
    let _e131 = (*p);
    let _e132 = q;
    f = (_e131 - _e132);
    let _e134 = q;
    let _e136 = (*mask);
    a = (vec2<i32>(_e134) & vec2(_e136));
    let _e139 = q;
    let _e143 = (*mask);
    b = ((vec2<i32>(_e139) + vec2(1i)) & vec2(_e143));
    let _e146 = f;
    let _e147 = f;
    let _e149 = f;
    f = ((_e146 * _e147) * (vec2(3f) - (_e149 * 2f)));
    let _e154 = a;
    param = _e154;
    let _e155 = (*seed_1);
    param_1 = _e155;
    let _e156 = mantisWindHash_u0028_vi2_u003b_u1_u003b((&param), (&param_1));
    let _e158 = b[0u];
    let _e160 = a[1u];
    param_2 = vec2<i32>(_e158, _e160);
    let _e162 = (*seed_1);
    param_3 = _e162;
    let _e163 = mantisWindHash_u0028_vi2_u003b_u1_u003b((&param_2), (&param_3));
    let _e165 = f[0u];
    let _e168 = a[0u];
    let _e170 = b[1u];
    param_4 = vec2<i32>(_e168, _e170);
    let _e172 = (*seed_1);
    param_5 = _e172;
    let _e173 = mantisWindHash_u0028_vi2_u003b_u1_u003b((&param_4), (&param_5));
    let _e174 = b;
    param_6 = _e174;
    let _e175 = (*seed_1);
    param_7 = _e175;
    let _e176 = mantisWindHash_u0028_vi2_u003b_u1_u003b((&param_6), (&param_7));
    let _e178 = f[0u];
    let _e181 = f[1u];
    return mix(mix(_e156, _e163, _e165), mix(_e173, _e176, _e178), _e181);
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

    let _e125 = (*position_1);
    let _e127 = (*frame);
    let _e131 = unnamed_2.mantisWind[(_e127 + 1i)];
    let _e134 = (*frame);
    let _e138 = unnamed_2.mantisWind[_e134][3u];
    q_1 = ((_e125.xz - _e131.xy) / vec2(_e138));
    let _e141 = (*frame);
    let _e146 = unnamed_2.mantisWind[(_e141 + 1i)][3u];
    seed_2 = u32(_e146);
    let _e148 = q_1;
    param_8 = _e148;
    param_9 = 63i;
    let _e149 = seed_2;
    param_10 = _e149;
    let _e150 = mantisWindNoise_u0028_vf2_u003b_i1_u003b_u1_u003b((&param_8), (&param_9), (&param_10));
    let _e152 = q_1;
    param_11 = ((_e152 * 2f) + vec2<f32>(17.25f, 5.75f));
    param_12 = 127i;
    let _e155 = seed_2;
    param_13 = _e155;
    let _e156 = mantisWindNoise_u0028_vf2_u003b_i1_u003b_u1_u003b((&param_11), (&param_12), (&param_13));
    n = ((0.65f * _e150) + (0.35f * _e156));
    let _e159 = n;
    return smoothstep(0.2f, 0.8f, _e159);
}

fn mantisWindFrame_u0028_f1_u003b(time: ptr<function, f32>) -> i32 {
    var phi_840_: bool;

    let _e115 = (*time);
    let _e119 = unnamed_2.mantisWind[1i][2u];
    let _e120 = (_e115 != _e119);
    phi_840_ = _e120;
    if _e120 {
        let _e121 = (*time);
        let _e125 = unnamed_2.mantisWind[44i][2u];
        phi_840_ = (_e121 == _e125);
    }
    let _e128 = phi_840_;
    return select(0i, 43i, _e128);
}

fn windAt_u0028_vf3_u003b_f1_u003b(position_2: ptr<function, vec3<f32>>, time_1: ptr<function, f32>) -> vec3<f32> {
    var frame_1: i32;
    var param_14: f32;
    var mean: vec2<f32>;
    var speed_1: f32;
    var param_15: vec3<f32>;
    var param_16: i32;

    let _e122 = (*time_1);
    param_14 = _e122;
    let _e123 = mantisWindFrame_u0028_f1_u003b((&param_14));
    frame_1 = _e123;
    let _e124 = frame_1;
    let _e127 = unnamed_2.mantisWind[_e124];
    mean = _e127.xy;
    let _e129 = mean;
    if all((_e129 == vec2<f32>(0f, 0f))) {
        return vec3<f32>(0f, 0f, 0f);
    }
    let _e132 = frame_1;
    let _e136 = unnamed_2.mantisWind[_e132][2u];
    let _e137 = (*position_2);
    param_15 = _e137;
    let _e138 = frame_1;
    param_16 = _e138;
    let _e139 = mantisWindGust_u0028_vf3_u003b_i1_u003b((&param_15), (&param_16));
    speed_1 = (1f + (_e136 * (_e139 - 0.5f)));
    let _e144 = mean[0u];
    let _e145 = speed_1;
    let _e148 = mean[1u];
    let _e149 = speed_1;
    return vec3<f32>((_e144 * _e145), 0f, (_e148 * _e149));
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
    var phi_1343_: bool;

    let _e154 = (*time_2);
    param_17 = _e154;
    let _e155 = mantisWindFrame_u0028_f1_u003b((&param_17));
    frame_2 = _e155;
    let _e157 = (*v).position;
    let _e158 = (*root);
    stem = (_e157 - _e158);
    let _e161 = (*v).position;
    at = _e161;
    let _e162 = stem;
    reach = length(_e162);
    let _e164 = frame_2;
    let _e167 = unnamed_2.mantisWind[_e164];
    mean_1 = _e167.xy;
    let _e169 = mean_1;
    if all((_e169 == vec2<f32>(0f, 0f))) {
        local_1 = vec3<f32>(0f, 0f, 0f);
    } else {
        let _e173 = mean_1[0u];
        let _e175 = mean_1[1u];
        local_1 = normalize(vec3<f32>(_e173, 0f, _e175));
    }
    let _e178 = local_1;
    along_1 = _e178;
    let _e180 = along_1[2u];
    let _e183 = along_1[0u];
    across = vec3<f32>(-(_e180), 0f, _e183);
    let _e186 = (*root)[0u];
    let _e189 = (*root)[2u];
    phase = (6.2831855f * fract(((_e186 * 0.379f) + (_e189 * 0.617f))));
    bend = vec3<f32>(0f, 0f, 0f);
    let _e195 = (*amount)[0u];
    if (_e195 != 0f) {
        let _e197 = (*root);
        param_18 = _e197;
        let _e198 = (*time_2);
        param_19 = _e198;
        let _e199 = windAt_u0028_vf3_u003b_f1_u003b((&param_18), (&param_19));
        param_20 = length(_e199);
        let _e201 = mantisWindLoad_u0028_f1_u003b((&param_20));
        load = _e201;
        let _e202 = load;
        let _e204 = (*amount)[0u];
        let _e206 = along_1;
        let _e207 = (*time_2);
        let _e208 = (*rate);
        let _e210 = phase;
        let _e216 = across;
        let _e218 = (*time_2);
        let _e219 = (*rate);
        let _e222 = phase;
        bend = (((_e206 * (0.8f + (0.2f * sin(((_e207 * _e208) + _e210))))) + ((_e216 * 0.15f) * sin((((_e218 * _e219) * 0.73f) + (2f * _e222))))) * (_e202 * _e204));
    }
    let _e230 = (*amount)[3u];
    if (_e230 == 0f) {
        local_2 = 0i;
    } else {
        let _e232 = frame_2;
        let _e237 = unnamed_2.mantisWind[(_e232 + 2i)][0u];
        local_2 = i32(_e237);
    }
    let _e239 = local_2;
    contacts = _e239;
    push = vec2<f32>(0f, 0f);
    i = 0i;
    loop {
        let _e240 = i;
        let _e241 = contacts;
        if (_e240 < _e241) {
            let _e243 = frame_2;
            let _e245 = i;
            let _e249 = unnamed_2.mantisWind[((_e243 + 3i) + _e245)];
            contact = _e249;
            let _e250 = at;
            let _e252 = contact;
            away = (_e250.xz - _e252.xz);
            let _e255 = away;
            distance_ = length(_e255);
            let _e257 = distance_;
            let _e259 = contact[3u];
            if (_e257 >= _e259) {
                continue;
            }
            let _e261 = frame_2;
            let _e263 = i;
            let _e266 = i;
            let _e277 = unnamed_2.mantisWind[((_e261 + 35i) + (_e263 / 4i))][(_e266 - (i32(floor((f32(_e266) / f32(4i)))) * 4i))];
            strength = _e277;
            let _e278 = distance_;
            let _e280 = contact[3u];
            near = (1f - smoothstep(0.3f, 1f, (_e278 / _e280)));
            let _e285 = (*root)[1u];
            let _e287 = contact[1u];
            let _e291 = contact[3u];
            let _e295 = near;
            near = (_e295 * (1f - smoothstep(1f, 2f, (abs((_e285 - _e287)) / _e291))));
            let _e297 = away;
            let _e298 = distance_;
            let _e302 = near;
            let _e304 = strength;
            let _e306 = push;
            push = (_e306 + (((_e297 / vec2(max(_e298, 0.001f))) * _e302) * _e304));
            continue;
        } else {
            break;
        }
        continuing {
            let _e308 = i;
            i = (_e308 + 1i);
        }
    }
    let _e310 = push;
    pressed = length(_e310);
    let _e312 = pressed;
    if (_e312 > 1.5f) {
        let _e314 = pressed;
        let _e316 = push;
        push = (_e316 * (1.5f / _e314));
    }
    let _e319 = (*amount)[3u];
    let _e320 = push;
    let _e322 = bend;
    let _e324 = (_e322.xz + (_e320 * _e319));
    bend[0u] = _e324.x;
    bend[2u] = _e324.y;
    let _e329 = bend;
    let _e332 = reach;
    if (any((_e329 != vec3<f32>(0f, 0f, 0f))) && (_e332 > 0.0001f)) {
        let _e335 = stem;
        let _e336 = reach;
        from_ = (_e335 / vec3(_e336));
        let _e339 = stem;
        let _e340 = bend;
        to = normalize((_e339 + _e340));
        let _e343 = from_;
        let _e344 = to;
        axis = cross(_e343, _e344);
        let _e346 = (*root);
        let _e347 = to;
        let _e348 = reach;
        (*v).position = (_e346 + (_e347 * _e348));
        let _e352 = from_;
        let _e353 = to;
        turn = (1f + dot(_e352, _e353));
        let _e356 = turn;
        if (_e356 > 0.001f) {
            let _e358 = axis;
            let _e360 = (*v).normal;
            let _e362 = axis;
            let _e363 = axis;
            let _e365 = (*v).normal;
            let _e368 = turn;
            let _e373 = (*v).normal;
            (*v).normal = (_e373 + (cross(_e358, _e360) + (cross(_e362, cross(_e363, _e365)) / vec3(_e368))));
        }
    }
    let _e377 = (*amount)[1u];
    let _e378 = (_e377 != 0f);
    phi_1343_ = _e378;
    if !(_e378) {
        let _e381 = (*amount)[2u];
        phi_1343_ = (_e381 != 0f);
    }
    let _e384 = phi_1343_;
    if _e384 {
        let _e385 = at;
        param_21 = _e385;
        let _e386 = (*time_2);
        param_22 = _e386;
        let _e387 = windAt_u0028_vf3_u003b_f1_u003b((&param_21), (&param_22));
        param_23 = length(_e387);
        let _e389 = mantisWindLoad_u0028_f1_u003b((&param_23));
        load_1 = _e389;
        let _e390 = (*time_2);
        let _e391 = (*rate);
        let _e394 = phase;
        let _e396 = stem;
        wave = ((((_e390 * _e391) * 2.6f) + _e394) + dot(_e396, vec3<f32>(0.9f, 0.6f, 1.1f)));
        let _e399 = load_1;
        let _e401 = (*amount)[1u];
        let _e403 = along_1;
        let _e404 = wave;
        let _e409 = wave;
        let _e415 = across;
        let _e417 = wave;
        let _e424 = (*v).position;
        (*v).position = (_e424 + ((((_e403 * (0.45f + (0.35f * sin(_e404)))) + vec3<f32>(0f, (0.4f * sin((_e409 * 1.31f))), 0f)) + ((_e415 * 0.3f) * sin((_e417 * 0.83f)))) * (_e399 * _e401)));
        let _e427 = (*time_2);
        let _e428 = (*rate);
        let _e431 = stem;
        flutter = (((_e427 * _e428) * 7f) + dot(_e431, vec3<f32>(13f, 9f, 11f)));
        let _e434 = load_1;
        let _e437 = (*amount)[2u];
        let _e439 = flutter;
        let _e441 = flutter;
        let _e445 = flutter;
        let _e451 = (*v).position;
        (*v).position = (_e451 + (vec3<f32>(sin(_e439), sin(((_e441 * 1.17f) + 2f)), cos((_e445 * 0.91f))) * (min(_e434, 1f) * _e437)));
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

    let _e128 = (*m_1)[1];
    scale = length(_e128.xyz);
    let _e132 = (*local_3)[1u];
    let _e136 = unnamed.impostorSway[1u];
    h_1 = (max(_e132, 0f) / _e136);
    let _e138 = (*m_1);
    let _e139 = (*local_3);
    v_1 = Vertex((_e138 * vec4<f32>(_e139.x, _e139.y, _e139.z, 1f)).xyz, vec3<f32>(0f, 1f, 0f), vec4<f32>(1f, 1f, 1f, 1f));
    let _e149 = unnamed.impostorSway[0u];
    if (_e149 != 0f) {
        let _e151 = scale;
        let _e154 = unnamed.impostorSway[0u];
        let _e156 = h_1;
        let _e158 = h_1;
        let _e163 = unnamed.impostorSway[2u];
        let _e164 = scale;
        let _e167 = v_1;
        param_24 = _e167;
        let _e169 = (*m_1)[3];
        param_25 = _e169.xyz;
        param_26 = vec4<f32>((((_e151 * _e154) * _e156) * _e158), 0f, 0f, 0f);
        param_27 = (_e163 / sqrt(_e164));
        let _e171 = (*time_3);
        param_28 = _e171;
        windBend_u0028_struct_u002d_Vertex_u002d_vf3_u002d_vf3_u002d_vf41_u003b_vf3_u003b_vf4_u003b_f1_u003b_f1_u003b((&param_24), (&param_25), (&param_26), (&param_27), (&param_28));
        let _e172 = param_24;
        v_1 = _e172;
    }
    let _e174 = tint_1[3u];
    if (_e174 > 1f) {
        let _e177 = (*m_1)[3];
        let _e180 = unnamed.eyeTime;
        let _e184 = tint_1[3u];
        local_4 = smoothstep(0f, 0.2f, (1f - (distance(_e177.xyz, _e180.xyz) / _e184)));
    } else {
        local_4 = 1f;
    }
    let _e188 = local_4;
    left = _e188;
    let _e190 = (*m_1)[3];
    let _e193 = v_1.position;
    let _e195 = (*m_1)[3];
    let _e198 = left;
    return (_e190.xyz + ((_e193 - _e195.xyz) * _e198));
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

    let _e128 = (*time_4);
    param_29 = _e128;
    let _e129 = mantisWindFrame_u0028_f1_u003b((&param_29));
    let _e133 = unnamed_2.mantisWind[(_e129 + 2i)];
    season = _e133;
    let _e135 = season[3u];
    if (_e135 == 0f) {
        return vec4<f32>(1f, 0f, 0f, 0.3f);
    }
    let _e138 = season[1u];
    let _e140 = season[2u];
    let _e141 = (*root_1);
    param_30 = vec2<i32>(floor((_e141.xz * 4f)));
    param_31 = 283u;
    let _e146 = mantisWindHash_u0028_vi2_u003b_u1_u003b((&param_30), (&param_31));
    y = (_e138 + (_e140 * ((2f * _e146) - 1f)));
    let _e151 = y;
    let _e153 = y;
    y = (_e153 - floor(_e151));
    let _e155 = y;
    if (_e155 < 0.3f) {
        let _e157 = y;
        local_5 = smoothstep(0.03f, 0.13f, _e157);
    } else {
        let _e159 = y;
        local_5 = (1f - smoothstep(0.6f, 0.73f, _e159));
    }
    let _e162 = local_5;
    leaves = _e162;
    let _e163 = y;
    if (_e163 < 0.3f) {
        let _e165 = y;
        local_6 = (1f - smoothstep(0.95f, 1.03f, (_e165 + 1f)));
    } else {
        let _e169 = y;
        if (_e169 < 0.8f) {
            let _e171 = y;
            local_7 = smoothstep(0.47f, 0.62f, _e171);
        } else {
            let _e173 = y;
            local_7 = (1f - smoothstep(0.95f, 1.03f, _e173));
        }
        let _e176 = local_7;
        local_6 = _e176;
    }
    let _e177 = local_6;
    turned = _e177;
    let _e178 = y;
    if (_e178 < 0.3f) {
        let _e180 = y;
        local_8 = (1f - smoothstep(0.08f, 0.27f, _e180));
    } else {
        let _e183 = y;
        local_8 = select(1f, 0f, (_e183 < 0.9f));
    }
    let _e186 = local_8;
    young = _e186;
    let _e187 = leaves;
    let _e188 = turned;
    let _e189 = young;
    let _e190 = y;
    return vec4<f32>(_e187, _e188, _e189, _e190);
}

fn viewAt_u0028_vf2_u003b_f1_u003b(cell_1: ptr<function, vec2<f32>>, weight: ptr<function, f32>) -> vec4<f32> {
    var a_1: f32;
    var e: f32;
    var local_9: f32;

    let _e120 = (*cell_1)[0u];
    let _e124 = unnamed.impostorShape[1u];
    a_1 = ((_e120 * 6.2831855f) / _e124);
    let _e128 = unnamed.impostorShape[2u];
    if (_e128 > 1f) {
        let _e131 = (*cell_1)[1u];
        let _e134 = unnamed.impostorShape[3u];
        let _e138 = unnamed.impostorShape[2u];
        local_9 = ((_e131 * _e134) / (_e138 - 1f));
    } else {
        local_9 = 0f;
    }
    let _e141 = local_9;
    e = _e141;
    let _e142 = a_1;
    let _e144 = e;
    let _e147 = e;
    let _e149 = a_1;
    let _e151 = e;
    let _e154 = (*weight);
    return vec4<f32>((sin(_e142) * cos(_e144)), sin(_e147), (cos(_e149) * cos(_e151)), _e154);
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
    var fall: f32;
    var lift: f32;
    var scale_1: f32;
    var fits: bool;
    var local_16: f32;
    var phi_572_: bool;
    var phi_804_: bool;

    let _e164 = model0_1;
    let _e165 = model1_1;
    let _e166 = model2_1;
    let _e167 = model3_1;
    m_2 = mat4x4<f32>(vec4<f32>(_e164.x, _e164.y, _e164.z, _e164.w), vec4<f32>(_e165.x, _e165.y, _e165.z, _e165.w), vec4<f32>(_e166.x, _e166.y, _e166.z, _e166.w), vec4<f32>(_e167.x, _e167.y, _e167.z, _e167.w));
    let _e189 = m_2;
    let _e199 = unnamed.eyeTime;
    let _e202 = m_2[3];
    let _e207 = unnamed.impostorCenter;
    eye = ((_naga_inverse_3x3_f32(mat3x3<f32>(_e189[0].xyz, _e189[1].xyz, _e189[2].xyz)) * (_e199.xyz - _e202.xyz)) - _e207.xyz);
    let _e210 = eye;
    dist = max(length(_e210), 0.0001f);
    let _e213 = eye;
    let _e214 = dist;
    d = (_e213 / vec3(_e214));
    let _e217 = d;
    flatLength = length(_e217.xz);
    let _e220 = flatLength;
    if (_e220 > 0.00001f) {
        let _e223 = d[0u];
        let _e225 = d[2u];
        local_10 = atan2(_e223, _e225);
    } else {
        local_10 = 0f;
    }
    let _e227 = local_10;
    azimuth = _e227;
    let _e228 = flatLength;
    if (_e228 > 0.00001f) {
        let _e231 = d[2u];
        let _e233 = d[0u];
        let _e236 = flatLength;
        local_11 = (vec3<f32>(_e231, 0f, -(_e233)) / vec3(_e236));
    } else {
        local_11 = vec3<f32>(1f, 0f, 0f);
    }
    let _e239 = local_11;
    right = _e239;
    let _e240 = d;
    let _e241 = right;
    up = cross(_e240, _e241);
    let _e245 = unnamed.impostorCenter[3u];
    wide = _e245;
    let _e248 = unnamed.impostorShape[0u];
    tall = _e248;
    let _e249 = tall;
    let _e250 = flatLength;
    let _e252 = wide;
    let _e254 = d[1u];
    height = ((_e249 * _e250) + (_e252 * abs(_e254)));
    let _e258 = wide;
    let _e259 = flatLength;
    let _e261 = tall;
    let _e263 = d[1u];
    depth = ((_e258 * _e259) + (_e261 * abs(_e263)));
    let _e267 = dist;
    let _e268 = dist;
    let _e269 = depth;
    let _e271 = dist;
    spread = (_e267 / max((_e268 - _e269), (0.2f * _e271)));
    let _e275 = spread;
    let _e276 = right;
    let _e278 = uv_1[0u];
    let _e282 = wide;
    let _e284 = up;
    let _e286 = uv_1[1u];
    let _e290 = height;
    at_1 = ((((_e276 * ((_e278 * 2f) - 1f)) * _e282) + ((_e284 * (1f - (_e286 * 2f))) * _e290)) * _e275);
    let _e295 = unnamed.impostorCenter;
    let _e297 = at_1;
    local_12 = (_e295.xyz + _e297);
    let _e299 = azimuth;
    let _e304 = unnamed.impostorShape[1u];
    column = (fract((_e299 / 6.2831855f)) * _e304);
    let _e308 = unnamed.impostorShape[2u];
    if (_e308 > 1f) {
        let _e311 = d[1u];
        let _e316 = unnamed.impostorShape[3u];
        let _e321 = unnamed.impostorShape[2u];
        local_13 = (clamp((asin(clamp(_e311, -1f, 1f)) / _e316), 0f, 1f) * (_e321 - 1f));
    } else {
        local_13 = 0f;
    }
    let _e324 = local_13;
    row = _e324;
    let _e325 = column;
    let _e327 = row;
    let _e331 = unnamed.impostorShape[2u];
    cell_2 = vec2<f32>(floor(_e325), min(floor(_e327), max((_e331 - 2f), 0f)));
    let _e336 = column;
    let _e337 = row;
    let _e339 = cell_2;
    part = (vec2<f32>(_e336, _e337) - _e339);
    let _e342 = part[0u];
    let _e344 = part[1u];
    upper = ((_e342 + _e344) > 1f);
    let _e347 = upper;
    if _e347 {
        let _e348 = cell_2;
        local_14 = (_e348 + vec2(1f));
    } else {
        let _e351 = cell_2;
        local_14 = _e351;
    }
    let _e352 = local_14;
    a_2 = _e352;
    let _e353 = cell_2;
    b_1 = (_e353 + vec2<f32>(1f, 0f));
    let _e355 = cell_2;
    c = (_e355 + vec2<f32>(0f, 1f));
    let _e357 = upper;
    if _e357 {
        let _e359 = part[0u];
        let _e361 = part[1u];
        let _e365 = part[1u];
        let _e368 = part[0u];
        local_15 = vec3<f32>(((_e359 + _e361) - 1f), (1f - _e365), (1f - _e368));
    } else {
        let _e372 = part[0u];
        let _e375 = part[1u];
        let _e378 = part[0u];
        let _e380 = part[1u];
        local_15 = vec3<f32>(((1f - _e372) - _e375), _e378, _e380);
    }
    let _e382 = local_15;
    weights = _e382;
    let _e383 = weights;
    let _e384 = weights;
    weights = max(((_e383 * _e384) - vec3(0.04f)), vec3(0f));
    let _e391 = weights[0u];
    let _e393 = weights[1u];
    let _e396 = weights[2u];
    let _e398 = weights;
    weights = (_e398 / vec3(((_e391 + _e393) + _e396)));
    let _e402 = weights[1u];
    let _e404 = weights[0u];
    let _e405 = (_e402 > _e404);
    phi_572_ = _e405;
    if _e405 {
        let _e407 = weights[1u];
        let _e409 = weights[2u];
        phi_572_ = (_e407 >= _e409);
    }
    let _e412 = phi_572_;
    if _e412 {
        let _e413 = a_2;
        swap = _e413;
        let _e414 = b_1;
        a_2 = _e414;
        let _e415 = swap;
        b_1 = _e415;
        let _e416 = weights;
        weights = _e416.yxz;
    } else {
        let _e419 = weights[2u];
        let _e421 = weights[0u];
        if (_e419 > _e421) {
            let _e423 = a_2;
            swap_1 = _e423;
            let _e424 = c;
            a_2 = _e424;
            let _e425 = swap_1;
            c = _e425;
            let _e426 = weights;
            weights = _e426.zyx;
        }
    }
    let _e428 = a_2;
    param_32 = _e428;
    let _e430 = weights[0u];
    param_33 = _e430;
    let _e431 = viewAt_u0028_vf2_u003b_f1_u003b((&param_32), (&param_33));
    view0_ = _e431;
    let _e432 = b_1;
    param_34 = _e432;
    let _e434 = weights[1u];
    param_35 = _e434;
    let _e435 = viewAt_u0028_vf2_u003b_f1_u003b((&param_34), (&param_35));
    view1_ = _e435;
    let _e436 = c;
    param_36 = _e436;
    let _e438 = weights[2u];
    param_37 = _e438;
    let _e439 = viewAt_u0028_vf2_u003b_f1_u003b((&param_36), (&param_37));
    view2_ = _e439;
    let _e441 = a_2[0u];
    let _e443 = b_1[0u];
    let _e445 = c[0u];
    let _e446 = vec3<f32>(_e441, _e443, _e445);
    let _e449 = unnamed.impostorShape[1u];
    let _e450 = vec3(_e449);
    let _e454 = (_e446 - (floor((_e446 / _e450)) * _e450));
    viewColumns = vec4<f32>(_e454.x, _e454.y, _e454.z, 0f);
    let _e460 = a_2[1u];
    let _e462 = b_1[1u];
    let _e464 = c[1u];
    viewRows = vec4<f32>(_e460, _e462, _e464, 0f);
    cardAutumn = vec4<f32>(1f, 1f, 1f, 1f);
    let _e468 = unnamed.impostorSeason[3u];
    if (_e468 > 0f) {
        let _e471 = m_2[3];
        param_38 = _e471.xyz;
        let _e475 = unnamed.eyeTime[3u];
        param_39 = _e475;
        let _e476 = seasonAt_u0028_vf3_u003b_f1_u003b((&param_38), (&param_39));
        season_1 = _e476;
        let _e478 = unnamed.impostorSeason;
        let _e479 = _e478.xyz;
        cardAutumn[0u] = _e479.x;
        cardAutumn[1u] = _e479.y;
        cardAutumn[2u] = _e479.z;
        let _e487 = season_1[1u];
        viewColumns[3u] = _e487;
        let _e490 = season_1[2u];
        viewRows[3u] = _e490;
        let _e494 = unnamed.impostorTile[3u];
        if (_e494 > 0f) {
            let _e497 = season_1[0u];
            if (_e497 <= 0.001f) {
                let _e501 = unnamed.impostorShape[2u];
                let _e502 = viewRows;
                let _e505 = (_e502.xyz + vec3(_e501));
                viewRows[0u] = _e505.x;
                viewRows[1u] = _e505.y;
                viewRows[2u] = _e505.z;
            } else {
                let _e513 = season_1[0u];
                let _e517 = unnamed.impostorSeason[3u];
                cardAutumn[3u] = (1f - pow((1f - _e513), _e517));
            }
        }
    }
    let _e521 = eye;
    cardEye = vec4<f32>(_e521.x, _e521.y, _e521.z, 9f);
    let _e526 = m_2;
    param_40 = _e526;
    let _e527 = local_12;
    param_41 = _e527;
    let _e530 = unnamed.eyeTime[3u];
    param_42 = _e530;
    let _e531 = place_u0028_mf44_u003b_vf3_u003b_f1_u003b((&param_40), (&param_41), (&param_42));
    p_1 = _e531;
    let _e533 = unnamed.lightViewProjection;
    let _e534 = p_1;
    unnamed_1.gl_Position = (_e533 * vec4<f32>(_e534.x, _e534.y, _e534.z, 1f));
    let _e542 = unnamed.lightViewProjection;
    param_43 = _e542;
    let _e543 = farDepth_u0028_mf44_u003b((&param_43));
    cardEye[3u] = _e543;
    let _e545 = at_1;
    cardPlace = vec4<f32>(_e545.x, _e545.y, _e545.z, 0f);
    let _e551 = cardEye[3u];
    if (_e551 <= 8f) {
        let _e555 = unnamed_1.gl_Position[2u];
        let _e557 = cardEye[3u];
        let _e560 = unnamed_1.gl_Position[3u];
        fall = (_e555 - (_e557 * _e560));
        let _e563 = depth;
        let _e565 = dist;
        lift = ((1.1f * _e563) / _e565);
        let _e567 = fall;
        cardPlace[3u] = _e567;
        let _e570 = m_2[0];
        let _e574 = m_2[1];
        let _e578 = m_2[2];
        scale_1 = min(length(_e570.xyz), min(length(_e574.xyz), length(_e578.xyz)));
        let _e583 = lift;
        let _e584 = (_e583 < 0.9f);
        phi_804_ = _e584;
        if _e584 {
            let _e585 = lift;
            let _e588 = dist;
            let _e590 = scale_1;
            let _e593 = cardEye[3u];
            let _e596 = fall;
            phi_804_ = ((((((1f - _e585) * 0.3f) * _e588) * _e590) * (1f - _e593)) > _e596);
        }
        let _e599 = phi_804_;
        fits = _e599;
        let _e600 = fits;
        if _e600 {
            let _e602 = cardEye[3u];
            let _e605 = unnamed_1.gl_Position[3u];
            let _e607 = fall;
            let _e608 = lift;
            local_16 = ((_e602 * _e605) + (_e607 / (1f - _e608)));
        } else {
            let _e614 = unnamed_1.gl_Position[3u];
            local_16 = _e614;
        }
        let _e615 = local_16;
        unnamed_1.gl_Position[2u] = _e615;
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
    let _e34 = cardEye;
    let _e35 = unnamed_1.gl_Position;
    let _e36 = cardPlace;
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
