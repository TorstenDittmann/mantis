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
    @location(7) @interpolate(flat) member_6: vec4<f32>,
    @location(4) member_7: vec4<f32>,
    @location(5) member_8: vec4<f32>,
    @location(0) @interpolate(flat) member_9: vec4<f32>,
    @builtin(position) @invariant gl_Position: vec4<f32>,
    @location(6) member_10: vec4<f32>,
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
var<private> cardEye: vec4<f32>;
var<private> previousModel0_1: vec4<f32>;
var<private> previousModel1_1: vec4<f32>;
var<private> previousModel2_1: vec4<f32>;
var<private> previousModel3_1: vec4<f32>;
var<private> currentClip: vec4<f32>;
var<private> previousClip: vec4<f32>;
var<private> previousEye: vec4<f32>;
var<private> unnamed_1: gl_PerVertex = gl_PerVertex(vec4<f32>(0f, 0f, 0f, 1f), 1f, array<f32, 1>(), array<f32, 1>());
var<private> cardPlace: vec4<f32>;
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

    let _e129 = (*m)[0][3u];
    let _e132 = (*m)[1][3u];
    let _e135 = (*m)[2][3u];
    w = vec3<f32>(_e129, _e132, _e135);
    let _e137 = w;
    let _e138 = w;
    along = dot(_e137, _e138);
    let _e140 = along;
    if (_e140 > 0.000000000001f) {
        let _e144 = (*m)[0][2u];
        let _e147 = (*m)[1][2u];
        let _e150 = (*m)[2][2u];
        let _e152 = w;
        let _e154 = along;
        local = (dot(vec3<f32>(_e144, _e147, _e150), _e152) / _e154);
    } else {
        local = 9f;
    }
    let _e156 = local;
    return _e156;
}

fn mantisWindLoad_u0028_f1_u003b(speed: ptr<function, f32>) -> f32 {
    var x: f32;

    let _e125 = (*speed);
    let _e126 = (*speed);
    x = ((_e125 * _e126) / 100f);
    let _e129 = x;
    let _e131 = x;
    return ((1.3f * _e129) / (1f + (0.3f * _e131)));
}

fn mantisWindHash_u0028_vi2_u003b_u1_u003b(cell: ptr<function, vec2<i32>>, seed: ptr<function, u32>) -> f32 {
    var h: u32;

    let _e126 = (*seed);
    let _e129 = (*cell)[0u];
    let _e134 = (*cell)[1u];
    h = (((_e126 * 2654435761u) ^ (bitcast<u32>(_e129) * 2246822519u)) ^ (bitcast<u32>(_e134) * 3266489917u));
    let _e138 = h;
    let _e141 = h;
    h = (_e141 ^ (_e138 >> u32(16i)));
    let _e143 = h;
    h = (_e143 * 2146121005u);
    let _e145 = h;
    let _e148 = h;
    h = (_e148 ^ (_e145 >> u32(15i)));
    let _e150 = h;
    h = (_e150 * 2221713035u);
    let _e152 = h;
    let _e155 = h;
    h = (_e155 ^ (_e152 >> u32(16i)));
    let _e157 = h;
    return (f32((_e157 >> u32(8i))) / 16777216f);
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

    let _e138 = (*p);
    q = floor(_e138);
    let _e140 = (*p);
    let _e141 = q;
    f = (_e140 - _e141);
    let _e143 = q;
    let _e145 = (*mask);
    a = (vec2<i32>(_e143) & vec2(_e145));
    let _e148 = q;
    let _e152 = (*mask);
    b = ((vec2<i32>(_e148) + vec2(1i)) & vec2(_e152));
    let _e155 = f;
    let _e156 = f;
    let _e158 = f;
    f = ((_e155 * _e156) * (vec2(3f) - (_e158 * 2f)));
    let _e163 = a;
    param = _e163;
    let _e164 = (*seed_1);
    param_1 = _e164;
    let _e165 = mantisWindHash_u0028_vi2_u003b_u1_u003b((&param), (&param_1));
    let _e167 = b[0u];
    let _e169 = a[1u];
    param_2 = vec2<i32>(_e167, _e169);
    let _e171 = (*seed_1);
    param_3 = _e171;
    let _e172 = mantisWindHash_u0028_vi2_u003b_u1_u003b((&param_2), (&param_3));
    let _e174 = f[0u];
    let _e177 = a[0u];
    let _e179 = b[1u];
    param_4 = vec2<i32>(_e177, _e179);
    let _e181 = (*seed_1);
    param_5 = _e181;
    let _e182 = mantisWindHash_u0028_vi2_u003b_u1_u003b((&param_4), (&param_5));
    let _e183 = b;
    param_6 = _e183;
    let _e184 = (*seed_1);
    param_7 = _e184;
    let _e185 = mantisWindHash_u0028_vi2_u003b_u1_u003b((&param_6), (&param_7));
    let _e187 = f[0u];
    let _e190 = f[1u];
    return mix(mix(_e165, _e172, _e174), mix(_e182, _e185, _e187), _e190);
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

    let _e134 = (*position_1);
    let _e136 = (*frame);
    let _e140 = unnamed_2.mantisWind[(_e136 + 1i)];
    let _e143 = (*frame);
    let _e147 = unnamed_2.mantisWind[_e143][3u];
    q_1 = ((_e134.xz - _e140.xy) / vec2(_e147));
    let _e150 = (*frame);
    let _e155 = unnamed_2.mantisWind[(_e150 + 1i)][3u];
    seed_2 = u32(_e155);
    let _e157 = q_1;
    param_8 = _e157;
    param_9 = 63i;
    let _e158 = seed_2;
    param_10 = _e158;
    let _e159 = mantisWindNoise_u0028_vf2_u003b_i1_u003b_u1_u003b((&param_8), (&param_9), (&param_10));
    let _e161 = q_1;
    param_11 = ((_e161 * 2f) + vec2<f32>(17.25f, 5.75f));
    param_12 = 127i;
    let _e164 = seed_2;
    param_13 = _e164;
    let _e165 = mantisWindNoise_u0028_vf2_u003b_i1_u003b_u1_u003b((&param_11), (&param_12), (&param_13));
    n = ((0.65f * _e159) + (0.35f * _e165));
    let _e168 = n;
    return smoothstep(0.2f, 0.8f, _e168);
}

fn mantisWindFrame_u0028_f1_u003b(time: ptr<function, f32>) -> i32 {
    var phi_934_: bool;

    let _e124 = (*time);
    let _e128 = unnamed_2.mantisWind[1i][2u];
    let _e129 = (_e124 != _e128);
    phi_934_ = _e129;
    if _e129 {
        let _e130 = (*time);
        let _e134 = unnamed_2.mantisWind[44i][2u];
        phi_934_ = (_e130 == _e134);
    }
    let _e137 = phi_934_;
    return select(0i, 43i, _e137);
}

fn windAt_u0028_vf3_u003b_f1_u003b(position_2: ptr<function, vec3<f32>>, time_1: ptr<function, f32>) -> vec3<f32> {
    var frame_1: i32;
    var param_14: f32;
    var mean: vec2<f32>;
    var speed_1: f32;
    var param_15: vec3<f32>;
    var param_16: i32;

    let _e131 = (*time_1);
    param_14 = _e131;
    let _e132 = mantisWindFrame_u0028_f1_u003b((&param_14));
    frame_1 = _e132;
    let _e133 = frame_1;
    let _e136 = unnamed_2.mantisWind[_e133];
    mean = _e136.xy;
    let _e138 = mean;
    if all((_e138 == vec2<f32>(0f, 0f))) {
        return vec3<f32>(0f, 0f, 0f);
    }
    let _e141 = frame_1;
    let _e145 = unnamed_2.mantisWind[_e141][2u];
    let _e146 = (*position_2);
    param_15 = _e146;
    let _e147 = frame_1;
    param_16 = _e147;
    let _e148 = mantisWindGust_u0028_vf3_u003b_i1_u003b((&param_15), (&param_16));
    speed_1 = (1f + (_e145 * (_e148 - 0.5f)));
    let _e153 = mean[0u];
    let _e154 = speed_1;
    let _e157 = mean[1u];
    let _e158 = speed_1;
    return vec3<f32>((_e153 * _e154), 0f, (_e157 * _e158));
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
    var phi_1436_: bool;

    let _e163 = (*time_2);
    param_17 = _e163;
    let _e164 = mantisWindFrame_u0028_f1_u003b((&param_17));
    frame_2 = _e164;
    let _e166 = (*v).position;
    let _e167 = (*root);
    stem = (_e166 - _e167);
    let _e170 = (*v).position;
    at = _e170;
    let _e171 = stem;
    reach = length(_e171);
    let _e173 = frame_2;
    let _e176 = unnamed_2.mantisWind[_e173];
    mean_1 = _e176.xy;
    let _e178 = mean_1;
    if all((_e178 == vec2<f32>(0f, 0f))) {
        local_1 = vec3<f32>(0f, 0f, 0f);
    } else {
        let _e182 = mean_1[0u];
        let _e184 = mean_1[1u];
        local_1 = normalize(vec3<f32>(_e182, 0f, _e184));
    }
    let _e187 = local_1;
    along_1 = _e187;
    let _e189 = along_1[2u];
    let _e192 = along_1[0u];
    across = vec3<f32>(-(_e189), 0f, _e192);
    let _e195 = (*root)[0u];
    let _e198 = (*root)[2u];
    phase = (6.2831855f * fract(((_e195 * 0.379f) + (_e198 * 0.617f))));
    bend = vec3<f32>(0f, 0f, 0f);
    let _e204 = (*amount)[0u];
    if (_e204 != 0f) {
        let _e206 = (*root);
        param_18 = _e206;
        let _e207 = (*time_2);
        param_19 = _e207;
        let _e208 = windAt_u0028_vf3_u003b_f1_u003b((&param_18), (&param_19));
        param_20 = length(_e208);
        let _e210 = mantisWindLoad_u0028_f1_u003b((&param_20));
        load = _e210;
        let _e211 = load;
        let _e213 = (*amount)[0u];
        let _e215 = along_1;
        let _e216 = (*time_2);
        let _e217 = (*rate);
        let _e219 = phase;
        let _e225 = across;
        let _e227 = (*time_2);
        let _e228 = (*rate);
        let _e231 = phase;
        bend = (((_e215 * (0.8f + (0.2f * sin(((_e216 * _e217) + _e219))))) + ((_e225 * 0.15f) * sin((((_e227 * _e228) * 0.73f) + (2f * _e231))))) * (_e211 * _e213));
    }
    let _e239 = (*amount)[3u];
    if (_e239 == 0f) {
        local_2 = 0i;
    } else {
        let _e241 = frame_2;
        let _e246 = unnamed_2.mantisWind[(_e241 + 2i)][0u];
        local_2 = i32(_e246);
    }
    let _e248 = local_2;
    contacts = _e248;
    push = vec2<f32>(0f, 0f);
    i = 0i;
    loop {
        let _e249 = i;
        let _e250 = contacts;
        if (_e249 < _e250) {
            let _e252 = frame_2;
            let _e254 = i;
            let _e258 = unnamed_2.mantisWind[((_e252 + 3i) + _e254)];
            contact = _e258;
            let _e259 = at;
            let _e261 = contact;
            away = (_e259.xz - _e261.xz);
            let _e264 = away;
            distance_ = length(_e264);
            let _e266 = distance_;
            let _e268 = contact[3u];
            if (_e266 >= _e268) {
                continue;
            }
            let _e270 = frame_2;
            let _e272 = i;
            let _e275 = i;
            let _e286 = unnamed_2.mantisWind[((_e270 + 35i) + (_e272 / 4i))][(_e275 - (i32(floor((f32(_e275) / f32(4i)))) * 4i))];
            strength = _e286;
            let _e287 = distance_;
            let _e289 = contact[3u];
            near = (1f - smoothstep(0.3f, 1f, (_e287 / _e289)));
            let _e294 = (*root)[1u];
            let _e296 = contact[1u];
            let _e300 = contact[3u];
            let _e304 = near;
            near = (_e304 * (1f - smoothstep(1f, 2f, (abs((_e294 - _e296)) / _e300))));
            let _e306 = away;
            let _e307 = distance_;
            let _e311 = near;
            let _e313 = strength;
            let _e315 = push;
            push = (_e315 + (((_e306 / vec2(max(_e307, 0.001f))) * _e311) * _e313));
            continue;
        } else {
            break;
        }
        continuing {
            let _e317 = i;
            i = (_e317 + 1i);
        }
    }
    let _e319 = push;
    pressed = length(_e319);
    let _e321 = pressed;
    if (_e321 > 1.5f) {
        let _e323 = pressed;
        let _e325 = push;
        push = (_e325 * (1.5f / _e323));
    }
    let _e328 = (*amount)[3u];
    let _e329 = push;
    let _e331 = bend;
    let _e333 = (_e331.xz + (_e329 * _e328));
    bend[0u] = _e333.x;
    bend[2u] = _e333.y;
    let _e338 = bend;
    let _e341 = reach;
    if (any((_e338 != vec3<f32>(0f, 0f, 0f))) && (_e341 > 0.0001f)) {
        let _e344 = stem;
        let _e345 = reach;
        from_ = (_e344 / vec3(_e345));
        let _e348 = stem;
        let _e349 = bend;
        to = normalize((_e348 + _e349));
        let _e352 = from_;
        let _e353 = to;
        axis = cross(_e352, _e353);
        let _e355 = (*root);
        let _e356 = to;
        let _e357 = reach;
        (*v).position = (_e355 + (_e356 * _e357));
        let _e361 = from_;
        let _e362 = to;
        turn = (1f + dot(_e361, _e362));
        let _e365 = turn;
        if (_e365 > 0.001f) {
            let _e367 = axis;
            let _e369 = (*v).normal;
            let _e371 = axis;
            let _e372 = axis;
            let _e374 = (*v).normal;
            let _e377 = turn;
            let _e382 = (*v).normal;
            (*v).normal = (_e382 + (cross(_e367, _e369) + (cross(_e371, cross(_e372, _e374)) / vec3(_e377))));
        }
    }
    let _e386 = (*amount)[1u];
    let _e387 = (_e386 != 0f);
    phi_1436_ = _e387;
    if !(_e387) {
        let _e390 = (*amount)[2u];
        phi_1436_ = (_e390 != 0f);
    }
    let _e393 = phi_1436_;
    if _e393 {
        let _e394 = at;
        param_21 = _e394;
        let _e395 = (*time_2);
        param_22 = _e395;
        let _e396 = windAt_u0028_vf3_u003b_f1_u003b((&param_21), (&param_22));
        param_23 = length(_e396);
        let _e398 = mantisWindLoad_u0028_f1_u003b((&param_23));
        load_1 = _e398;
        let _e399 = (*time_2);
        let _e400 = (*rate);
        let _e403 = phase;
        let _e405 = stem;
        wave = ((((_e399 * _e400) * 2.6f) + _e403) + dot(_e405, vec3<f32>(0.9f, 0.6f, 1.1f)));
        let _e408 = load_1;
        let _e410 = (*amount)[1u];
        let _e412 = along_1;
        let _e413 = wave;
        let _e418 = wave;
        let _e424 = across;
        let _e426 = wave;
        let _e433 = (*v).position;
        (*v).position = (_e433 + ((((_e412 * (0.45f + (0.35f * sin(_e413)))) + vec3<f32>(0f, (0.4f * sin((_e418 * 1.31f))), 0f)) + ((_e424 * 0.3f) * sin((_e426 * 0.83f)))) * (_e408 * _e410)));
        let _e436 = (*time_2);
        let _e437 = (*rate);
        let _e440 = stem;
        flutter = (((_e436 * _e437) * 7f) + dot(_e440, vec3<f32>(13f, 9f, 11f)));
        let _e443 = load_1;
        let _e446 = (*amount)[2u];
        let _e448 = flutter;
        let _e450 = flutter;
        let _e454 = flutter;
        let _e460 = (*v).position;
        (*v).position = (_e460 + (vec3<f32>(sin(_e448), sin(((_e450 * 1.17f) + 2f)), cos((_e454 * 0.91f))) * (min(_e443, 1f) * _e446)));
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

    let _e137 = (*m_1)[1];
    scale = length(_e137.xyz);
    let _e141 = (*local_3)[1u];
    let _e145 = unnamed.impostorSway[1u];
    h_1 = (max(_e141, 0f) / _e145);
    let _e147 = (*m_1);
    let _e148 = (*local_3);
    v_1 = Vertex((_e147 * vec4<f32>(_e148.x, _e148.y, _e148.z, 1f)).xyz, vec3<f32>(0f, 1f, 0f), vec4<f32>(1f, 1f, 1f, 1f));
    let _e158 = unnamed.impostorSway[0u];
    if (_e158 != 0f) {
        let _e160 = scale;
        let _e163 = unnamed.impostorSway[0u];
        let _e165 = h_1;
        let _e167 = h_1;
        let _e172 = unnamed.impostorSway[2u];
        let _e173 = scale;
        let _e176 = v_1;
        param_24 = _e176;
        let _e178 = (*m_1)[3];
        param_25 = _e178.xyz;
        param_26 = vec4<f32>((((_e160 * _e163) * _e165) * _e167), 0f, 0f, 0f);
        param_27 = (_e172 / sqrt(_e173));
        let _e180 = (*time_3);
        param_28 = _e180;
        windBend_u0028_struct_u002d_Vertex_u002d_vf3_u002d_vf3_u002d_vf41_u003b_vf3_u003b_vf4_u003b_f1_u003b_f1_u003b((&param_24), (&param_25), (&param_26), (&param_27), (&param_28));
        let _e181 = param_24;
        v_1 = _e181;
    }
    let _e183 = tint_1[3u];
    if (_e183 > 1f) {
        let _e186 = (*m_1)[3];
        let _e190 = unnamed.eyes[0i];
        let _e194 = tint_1[3u];
        local_4 = smoothstep(0f, 0.2f, (1f - (distance(_e186.xyz, _e190.xyz) / _e194)));
    } else {
        local_4 = 1f;
    }
    let _e198 = local_4;
    left = _e198;
    let _e200 = (*m_1)[3];
    let _e203 = v_1.position;
    let _e205 = (*m_1)[3];
    let _e208 = left;
    return (_e200.xyz + ((_e203 - _e205.xyz) * _e208));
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

    let _e137 = (*time_4);
    param_29 = _e137;
    let _e138 = mantisWindFrame_u0028_f1_u003b((&param_29));
    let _e142 = unnamed_2.mantisWind[(_e138 + 2i)];
    season = _e142;
    let _e144 = season[3u];
    if (_e144 == 0f) {
        return vec4<f32>(1f, 0f, 0f, 0.3f);
    }
    let _e147 = season[1u];
    let _e149 = season[2u];
    let _e150 = (*root_1);
    param_30 = vec2<i32>(floor((_e150.xz * 4f)));
    param_31 = 283u;
    let _e155 = mantisWindHash_u0028_vi2_u003b_u1_u003b((&param_30), (&param_31));
    y = (_e147 + (_e149 * ((2f * _e155) - 1f)));
    let _e160 = y;
    let _e162 = y;
    y = (_e162 - floor(_e160));
    let _e164 = y;
    if (_e164 < 0.3f) {
        let _e166 = y;
        local_5 = smoothstep(0.03f, 0.13f, _e166);
    } else {
        let _e168 = y;
        local_5 = (1f - smoothstep(0.6f, 0.73f, _e168));
    }
    let _e171 = local_5;
    leaves = _e171;
    let _e172 = y;
    if (_e172 < 0.3f) {
        let _e174 = y;
        local_6 = (1f - smoothstep(0.95f, 1.03f, (_e174 + 1f)));
    } else {
        let _e178 = y;
        if (_e178 < 0.8f) {
            let _e180 = y;
            local_7 = smoothstep(0.47f, 0.62f, _e180);
        } else {
            let _e182 = y;
            local_7 = (1f - smoothstep(0.95f, 1.03f, _e182));
        }
        let _e185 = local_7;
        local_6 = _e185;
    }
    let _e186 = local_6;
    turned = _e186;
    let _e187 = y;
    if (_e187 < 0.3f) {
        let _e189 = y;
        local_8 = (1f - smoothstep(0.08f, 0.27f, _e189));
    } else {
        let _e192 = y;
        local_8 = select(1f, 0f, (_e192 < 0.9f));
    }
    let _e195 = local_8;
    young = _e195;
    let _e196 = leaves;
    let _e197 = turned;
    let _e198 = young;
    let _e199 = y;
    return vec4<f32>(_e196, _e197, _e198, _e199);
}

fn viewAt_u0028_vf2_u003b_f1_u003b(cell_1: ptr<function, vec2<f32>>, weight: ptr<function, f32>) -> vec4<f32> {
    var a_1: f32;
    var e: f32;
    var local_9: f32;

    let _e129 = (*cell_1)[0u];
    let _e133 = unnamed.impostorShape[1u];
    a_1 = ((_e129 * 6.2831855f) / _e133);
    let _e137 = unnamed.impostorShape[2u];
    if (_e137 > 1f) {
        let _e140 = (*cell_1)[1u];
        let _e143 = unnamed.impostorShape[3u];
        let _e147 = unnamed.impostorShape[2u];
        local_9 = ((_e140 * _e143) / (_e147 - 1f));
    } else {
        local_9 = 0f;
    }
    let _e150 = local_9;
    e = _e150;
    let _e151 = a_1;
    let _e153 = e;
    let _e156 = e;
    let _e158 = a_1;
    let _e160 = e;
    let _e163 = (*weight);
    return vec4<f32>((sin(_e151) * cos(_e153)), sin(_e156), (cos(_e158) * cos(_e160)), _e163);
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
    var fall: f32;
    var lift: f32;
    var scale_1: f32;
    var fits: bool;
    var local_16: f32;
    var phi_574_: bool;
    var phi_898_: bool;

    let _e177 = model0_1;
    let _e178 = model1_1;
    let _e179 = model2_1;
    let _e180 = model3_1;
    m_2 = mat4x4<f32>(vec4<f32>(_e177.x, _e177.y, _e177.z, _e177.w), vec4<f32>(_e178.x, _e178.y, _e178.z, _e178.w), vec4<f32>(_e179.x, _e179.y, _e179.z, _e179.w), vec4<f32>(_e180.x, _e180.y, _e180.z, _e180.w));
    let _e202 = m_2;
    let _e213 = unnamed.eyes[0i];
    let _e216 = m_2[3];
    let _e221 = unnamed.impostorCenter;
    eye = ((_naga_inverse_3x3_f32(mat3x3<f32>(_e202[0].xyz, _e202[1].xyz, _e202[2].xyz)) * (_e213.xyz - _e216.xyz)) - _e221.xyz);
    let _e224 = eye;
    dist = max(length(_e224), 0.0001f);
    let _e227 = eye;
    let _e228 = dist;
    d = (_e227 / vec3(_e228));
    let _e231 = d;
    flatLength = length(_e231.xz);
    let _e234 = flatLength;
    if (_e234 > 0.00001f) {
        let _e237 = d[0u];
        let _e239 = d[2u];
        local_10 = atan2(_e237, _e239);
    } else {
        local_10 = 0f;
    }
    let _e241 = local_10;
    azimuth = _e241;
    let _e242 = flatLength;
    if (_e242 > 0.00001f) {
        let _e245 = d[2u];
        let _e247 = d[0u];
        let _e250 = flatLength;
        local_11 = (vec3<f32>(_e245, 0f, -(_e247)) / vec3(_e250));
    } else {
        local_11 = vec3<f32>(1f, 0f, 0f);
    }
    let _e253 = local_11;
    right = _e253;
    let _e254 = d;
    let _e255 = right;
    up = cross(_e254, _e255);
    let _e259 = unnamed.impostorCenter[3u];
    wide = _e259;
    let _e262 = unnamed.impostorShape[0u];
    tall = _e262;
    let _e263 = tall;
    let _e264 = flatLength;
    let _e266 = wide;
    let _e268 = d[1u];
    height = ((_e263 * _e264) + (_e266 * abs(_e268)));
    let _e272 = wide;
    let _e273 = flatLength;
    let _e275 = tall;
    let _e277 = d[1u];
    depth = ((_e272 * _e273) + (_e275 * abs(_e277)));
    let _e281 = dist;
    let _e282 = dist;
    let _e283 = depth;
    let _e285 = dist;
    spread = (_e281 / max((_e282 - _e283), (0.2f * _e285)));
    let _e289 = spread;
    let _e290 = right;
    let _e292 = uv_1[0u];
    let _e296 = wide;
    let _e298 = up;
    let _e300 = uv_1[1u];
    let _e304 = height;
    at_1 = ((((_e290 * ((_e292 * 2f) - 1f)) * _e296) + ((_e298 * (1f - (_e300 * 2f))) * _e304)) * _e289);
    let _e309 = unnamed.impostorCenter;
    let _e311 = at_1;
    local_12 = (_e309.xyz + _e311);
    let _e313 = azimuth;
    let _e318 = unnamed.impostorShape[1u];
    column = (fract((_e313 / 6.2831855f)) * _e318);
    let _e322 = unnamed.impostorShape[2u];
    if (_e322 > 1f) {
        let _e325 = d[1u];
        let _e330 = unnamed.impostorShape[3u];
        let _e335 = unnamed.impostorShape[2u];
        local_13 = (clamp((asin(clamp(_e325, -1f, 1f)) / _e330), 0f, 1f) * (_e335 - 1f));
    } else {
        local_13 = 0f;
    }
    let _e338 = local_13;
    row = _e338;
    let _e339 = column;
    let _e341 = row;
    let _e345 = unnamed.impostorShape[2u];
    cell_2 = vec2<f32>(floor(_e339), min(floor(_e341), max((_e345 - 2f), 0f)));
    let _e350 = column;
    let _e351 = row;
    let _e353 = cell_2;
    part = (vec2<f32>(_e350, _e351) - _e353);
    let _e356 = part[0u];
    let _e358 = part[1u];
    upper = ((_e356 + _e358) > 1f);
    let _e361 = upper;
    if _e361 {
        let _e362 = cell_2;
        local_14 = (_e362 + vec2(1f));
    } else {
        let _e365 = cell_2;
        local_14 = _e365;
    }
    let _e366 = local_14;
    a_2 = _e366;
    let _e367 = cell_2;
    b_1 = (_e367 + vec2<f32>(1f, 0f));
    let _e369 = cell_2;
    c = (_e369 + vec2<f32>(0f, 1f));
    let _e371 = upper;
    if _e371 {
        let _e373 = part[0u];
        let _e375 = part[1u];
        let _e379 = part[1u];
        let _e382 = part[0u];
        local_15 = vec3<f32>(((_e373 + _e375) - 1f), (1f - _e379), (1f - _e382));
    } else {
        let _e386 = part[0u];
        let _e389 = part[1u];
        let _e392 = part[0u];
        let _e394 = part[1u];
        local_15 = vec3<f32>(((1f - _e386) - _e389), _e392, _e394);
    }
    let _e396 = local_15;
    weights = _e396;
    let _e397 = weights;
    let _e398 = weights;
    weights = max(((_e397 * _e398) - vec3(0.04f)), vec3(0f));
    let _e405 = weights[0u];
    let _e407 = weights[1u];
    let _e410 = weights[2u];
    let _e412 = weights;
    weights = (_e412 / vec3(((_e405 + _e407) + _e410)));
    let _e416 = weights[1u];
    let _e418 = weights[0u];
    let _e419 = (_e416 > _e418);
    phi_574_ = _e419;
    if _e419 {
        let _e421 = weights[1u];
        let _e423 = weights[2u];
        phi_574_ = (_e421 >= _e423);
    }
    let _e426 = phi_574_;
    if _e426 {
        let _e427 = a_2;
        swap = _e427;
        let _e428 = b_1;
        a_2 = _e428;
        let _e429 = swap;
        b_1 = _e429;
        let _e430 = weights;
        weights = _e430.yxz;
    } else {
        let _e433 = weights[2u];
        let _e435 = weights[0u];
        if (_e433 > _e435) {
            let _e437 = a_2;
            swap_1 = _e437;
            let _e438 = c;
            a_2 = _e438;
            let _e439 = swap_1;
            c = _e439;
            let _e440 = weights;
            weights = _e440.zyx;
        }
    }
    let _e442 = a_2;
    param_32 = _e442;
    let _e444 = weights[0u];
    param_33 = _e444;
    let _e445 = viewAt_u0028_vf2_u003b_f1_u003b((&param_32), (&param_33));
    view0_ = _e445;
    let _e446 = b_1;
    param_34 = _e446;
    let _e448 = weights[1u];
    param_35 = _e448;
    let _e449 = viewAt_u0028_vf2_u003b_f1_u003b((&param_34), (&param_35));
    view1_ = _e449;
    let _e450 = c;
    param_36 = _e450;
    let _e452 = weights[2u];
    param_37 = _e452;
    let _e453 = viewAt_u0028_vf2_u003b_f1_u003b((&param_36), (&param_37));
    view2_ = _e453;
    let _e455 = a_2[0u];
    let _e457 = b_1[0u];
    let _e459 = c[0u];
    let _e460 = vec3<f32>(_e455, _e457, _e459);
    let _e463 = unnamed.impostorShape[1u];
    let _e464 = vec3(_e463);
    let _e468 = (_e460 - (floor((_e460 / _e464)) * _e464));
    viewColumns = vec4<f32>(_e468.x, _e468.y, _e468.z, 0f);
    let _e474 = a_2[1u];
    let _e476 = b_1[1u];
    let _e478 = c[1u];
    viewRows = vec4<f32>(_e474, _e476, _e478, 0f);
    cardAutumn = vec4<f32>(1f, 1f, 1f, 1f);
    let _e482 = unnamed.impostorSeason[3u];
    if (_e482 > 0f) {
        let _e485 = m_2[3];
        param_38 = _e485.xyz;
        let _e489 = unnamed.jitterTime[2u];
        param_39 = _e489;
        let _e490 = seasonAt_u0028_vf3_u003b_f1_u003b((&param_38), (&param_39));
        season_1 = _e490;
        let _e492 = unnamed.impostorSeason;
        let _e493 = _e492.xyz;
        cardAutumn[0u] = _e493.x;
        cardAutumn[1u] = _e493.y;
        cardAutumn[2u] = _e493.z;
        let _e501 = season_1[1u];
        viewColumns[3u] = _e501;
        let _e504 = season_1[2u];
        viewRows[3u] = _e504;
        let _e508 = unnamed.impostorTile[3u];
        if (_e508 > 0f) {
            let _e511 = season_1[0u];
            if (_e511 <= 0.001f) {
                let _e515 = unnamed.impostorShape[2u];
                let _e516 = viewRows;
                let _e519 = (_e516.xyz + vec3(_e515));
                viewRows[0u] = _e519.x;
                viewRows[1u] = _e519.y;
                viewRows[2u] = _e519.z;
            } else {
                let _e527 = season_1[0u];
                let _e531 = unnamed.impostorSeason[3u];
                cardAutumn[3u] = (1f - pow((1f - _e527), _e531));
            }
        }
    }
    let _e535 = eye;
    cardEye = vec4<f32>(_e535.x, _e535.y, _e535.z, 9f);
    let _e540 = m_2;
    param_40 = _e540;
    let _e541 = local_12;
    param_41 = _e541;
    let _e544 = unnamed.jitterTime[2u];
    param_42 = _e544;
    let _e545 = place_u0028_mf44_u003b_vf3_u003b_f1_u003b((&param_40), (&param_41), (&param_42));
    p_1 = _e545;
    let _e546 = previousModel0_1;
    let _e547 = previousModel1_1;
    let _e548 = previousModel2_1;
    let _e549 = previousModel3_1;
    before = mat4x4<f32>(vec4<f32>(_e546.x, _e546.y, _e546.z, _e546.w), vec4<f32>(_e547.x, _e547.y, _e547.z, _e547.w), vec4<f32>(_e548.x, _e548.y, _e548.z, _e548.w), vec4<f32>(_e549.x, _e549.y, _e549.z, _e549.w));
    let _e572 = unnamed.viewProjection;
    let _e573 = p_1;
    currentClip = (_e572 * vec4<f32>(_e573.x, _e573.y, _e573.z, 1f));
    let _e580 = unnamed.previousViewProjection;
    let _e581 = before;
    param_43 = _e581;
    let _e582 = local_12;
    param_44 = _e582;
    let _e585 = unnamed.jitterTime[3u];
    param_45 = _e585;
    let _e586 = place_u0028_mf44_u003b_vf3_u003b_f1_u003b((&param_43), (&param_44), (&param_45));
    previousClip = (_e580 * vec4<f32>(_e586.x, _e586.y, _e586.z, 1f));
    let _e593 = unnamed.previousViewProjection;
    let _e594 = before;
    let _e596 = unnamed.impostorCenter;
    let _e598 = eye;
    let _e599 = (_e596.xyz + _e598);
    previousEye = (_e593 * (_e594 * vec4<f32>(_e599.x, _e599.y, _e599.z, 1f)));
    let _e607 = unnamed.viewProjection;
    param_46 = _e607;
    let _e608 = farDepth_u0028_mf44_u003b((&param_46));
    cardEye[3u] = _e608;
    let _e610 = currentClip;
    unnamed_1.gl_Position = _e610;
    let _e613 = unnamed.jitterTime;
    let _e616 = currentClip[3u];
    let _e619 = unnamed_1.gl_Position;
    let _e621 = (_e619.xy + (_e613.xy * _e616));
    unnamed_1.gl_Position[0u] = _e621.x;
    unnamed_1.gl_Position[1u] = _e621.y;
    let _e630 = unnamed.material[2u];
    if (_e630 > 0f) {
        let _e633 = unnamed.rasterProjection;
        let _e634 = p_1;
        unnamed_1.gl_Position = (_e633 * vec4<f32>(_e634.x, _e634.y, _e634.z, 1f));
    }
    let _e641 = at_1;
    cardPlace = vec4<f32>(_e641.x, _e641.y, _e641.z, 0f);
    let _e647 = cardEye[3u];
    if (_e647 <= 8f) {
        let _e651 = unnamed_1.gl_Position[2u];
        let _e653 = cardEye[3u];
        let _e656 = unnamed_1.gl_Position[3u];
        fall = (_e651 - (_e653 * _e656));
        let _e659 = depth;
        let _e661 = dist;
        lift = ((1.1f * _e659) / _e661);
        let _e663 = fall;
        cardPlace[3u] = _e663;
        let _e666 = m_2[0];
        let _e670 = m_2[1];
        let _e674 = m_2[2];
        scale_1 = min(length(_e666.xyz), min(length(_e670.xyz), length(_e674.xyz)));
        let _e679 = lift;
        let _e680 = (_e679 < 0.9f);
        phi_898_ = _e680;
        if _e680 {
            let _e681 = lift;
            let _e684 = dist;
            let _e686 = scale_1;
            let _e689 = cardEye[3u];
            let _e692 = fall;
            phi_898_ = ((((((1f - _e681) * 0.3f) * _e684) * _e686) * (1f - _e689)) > _e692);
        }
        let _e695 = phi_898_;
        fits = _e695;
        let _e696 = fits;
        if _e696 {
            let _e698 = cardEye[3u];
            let _e701 = unnamed_1.gl_Position[3u];
            let _e703 = fall;
            let _e704 = lift;
            local_16 = ((_e698 * _e701) + (_e703 / (1f - _e704)));
        } else {
            let _e710 = unnamed_1.gl_Position[3u];
            local_16 = _e710;
        }
        let _e711 = local_16;
        unnamed_1.gl_Position[2u] = _e711;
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
    let _e47 = cardEye;
    let _e48 = currentClip;
    let _e49 = previousClip;
    let _e50 = previousEye;
    let _e51 = unnamed_1.gl_Position;
    let _e52 = cardPlace;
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
