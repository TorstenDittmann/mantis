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
    impostorCenter: vec4<f32>,
    impostorShape: vec4<f32>,
    impostorTile: vec4<f32>,
    impostorSway: vec4<f32>,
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
    @location(11) @interpolate(flat) member_3: vec3<f32>,
    @location(12) @interpolate(flat) member_4: vec3<f32>,
    @location(6) member_5: vec3<f32>,
    @location(7) @interpolate(flat) member_6: vec3<f32>,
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
var<private> viewColumns: vec3<f32>;
var<private> viewRows: vec3<f32>;
var<private> cardPoint: vec3<f32>;
var<private> cardEye: vec3<f32>;
var<private> unnamed_1: gl_PerVertex = gl_PerVertex(vec4<f32>(0f, 0f, 0f, 1f), 1f, array<f32, 1>(), array<f32, 1>());
@group(1) @binding(2)
var<uniform> unnamed_2: MantisWind;
var<private> position_3: vec3<f32>;
var<private> normal_1: vec3<f32>;
var<private> color_1: vec4<f32>;

fn mantisWindLoad_u0028_f1_u003b(speed: ptr<function, f32>) -> f32 {
    var x: f32;

    let _e96 = (*speed);
    let _e97 = (*speed);
    x = ((_e96 * _e97) / 100f);
    let _e100 = x;
    let _e102 = x;
    return ((1.3f * _e100) / (1f + (0.3f * _e102)));
}

fn mantisWindHash_u0028_vi2_u003b_u1_u003b(cell: ptr<function, vec2<i32>>, seed: ptr<function, u32>) -> f32 {
    var h: u32;

    let _e97 = (*seed);
    let _e100 = (*cell)[0u];
    let _e105 = (*cell)[1u];
    h = (((_e97 * 2654435761u) ^ (bitcast<u32>(_e100) * 2246822519u)) ^ (bitcast<u32>(_e105) * 3266489917u));
    let _e109 = h;
    let _e112 = h;
    h = (_e112 ^ (_e109 >> u32(16i)));
    let _e114 = h;
    h = (_e114 * 2146121005u);
    let _e116 = h;
    let _e119 = h;
    h = (_e119 ^ (_e116 >> u32(15i)));
    let _e121 = h;
    h = (_e121 * 2221713035u);
    let _e123 = h;
    let _e126 = h;
    h = (_e126 ^ (_e123 >> u32(16i)));
    let _e128 = h;
    return (f32((_e128 >> u32(8i))) / 16777216f);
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

    let _e109 = (*p);
    q = floor(_e109);
    let _e111 = (*p);
    let _e112 = q;
    f = (_e111 - _e112);
    let _e114 = q;
    let _e116 = (*mask);
    a = (vec2<i32>(_e114) & vec2(_e116));
    let _e119 = q;
    let _e123 = (*mask);
    b = ((vec2<i32>(_e119) + vec2(1i)) & vec2(_e123));
    let _e126 = f;
    let _e127 = f;
    let _e129 = f;
    f = ((_e126 * _e127) * (vec2(3f) - (_e129 * 2f)));
    let _e134 = a;
    param = _e134;
    let _e135 = (*seed_1);
    param_1 = _e135;
    let _e136 = mantisWindHash_u0028_vi2_u003b_u1_u003b((&param), (&param_1));
    let _e138 = b[0u];
    let _e140 = a[1u];
    param_2 = vec2<i32>(_e138, _e140);
    let _e142 = (*seed_1);
    param_3 = _e142;
    let _e143 = mantisWindHash_u0028_vi2_u003b_u1_u003b((&param_2), (&param_3));
    let _e145 = f[0u];
    let _e148 = a[0u];
    let _e150 = b[1u];
    param_4 = vec2<i32>(_e148, _e150);
    let _e152 = (*seed_1);
    param_5 = _e152;
    let _e153 = mantisWindHash_u0028_vi2_u003b_u1_u003b((&param_4), (&param_5));
    let _e154 = b;
    param_6 = _e154;
    let _e155 = (*seed_1);
    param_7 = _e155;
    let _e156 = mantisWindHash_u0028_vi2_u003b_u1_u003b((&param_6), (&param_7));
    let _e158 = f[0u];
    let _e161 = f[1u];
    return mix(mix(_e136, _e143, _e145), mix(_e153, _e156, _e158), _e161);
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

    let _e105 = (*position_1);
    let _e107 = (*frame);
    let _e111 = unnamed_2.mantisWind[(_e107 + 1i)];
    let _e114 = (*frame);
    let _e118 = unnamed_2.mantisWind[_e114][3u];
    q_1 = ((_e105.xz - _e111.xy) / vec2(_e118));
    let _e121 = (*frame);
    let _e126 = unnamed_2.mantisWind[(_e121 + 1i)][3u];
    seed_2 = u32(_e126);
    let _e128 = q_1;
    param_8 = _e128;
    param_9 = 63i;
    let _e129 = seed_2;
    param_10 = _e129;
    let _e130 = mantisWindNoise_u0028_vf2_u003b_i1_u003b_u1_u003b((&param_8), (&param_9), (&param_10));
    let _e132 = q_1;
    param_11 = ((_e132 * 2f) + vec2<f32>(17.25f, 5.75f));
    param_12 = 127i;
    let _e135 = seed_2;
    param_13 = _e135;
    let _e136 = mantisWindNoise_u0028_vf2_u003b_i1_u003b_u1_u003b((&param_11), (&param_12), (&param_13));
    n = ((0.65f * _e130) + (0.35f * _e136));
    let _e139 = n;
    return smoothstep(0.2f, 0.8f, _e139);
}

fn mantisWindFrame_u0028_f1_u003b(time: ptr<function, f32>) -> i32 {
    var phi_638_: bool;

    let _e95 = (*time);
    let _e99 = unnamed_2.mantisWind[1i][2u];
    let _e100 = (_e95 != _e99);
    phi_638_ = _e100;
    if _e100 {
        let _e101 = (*time);
        let _e105 = unnamed_2.mantisWind[44i][2u];
        phi_638_ = (_e101 == _e105);
    }
    let _e108 = phi_638_;
    return select(0i, 43i, _e108);
}

fn windAt_u0028_vf3_u003b_f1_u003b(position_2: ptr<function, vec3<f32>>, time_1: ptr<function, f32>) -> vec3<f32> {
    var frame_1: i32;
    var param_14: f32;
    var mean: vec2<f32>;
    var speed_1: f32;
    var param_15: vec3<f32>;
    var param_16: i32;

    let _e102 = (*time_1);
    param_14 = _e102;
    let _e103 = mantisWindFrame_u0028_f1_u003b((&param_14));
    frame_1 = _e103;
    let _e104 = frame_1;
    let _e107 = unnamed_2.mantisWind[_e104];
    mean = _e107.xy;
    let _e109 = mean;
    if all((_e109 == vec2<f32>(0f, 0f))) {
        return vec3<f32>(0f, 0f, 0f);
    }
    let _e112 = frame_1;
    let _e116 = unnamed_2.mantisWind[_e112][2u];
    let _e117 = (*position_2);
    param_15 = _e117;
    let _e118 = frame_1;
    param_16 = _e118;
    let _e119 = mantisWindGust_u0028_vf3_u003b_i1_u003b((&param_15), (&param_16));
    speed_1 = (1f + (_e116 * (_e119 - 0.5f)));
    let _e124 = mean[0u];
    let _e125 = speed_1;
    let _e128 = mean[1u];
    let _e129 = speed_1;
    return vec3<f32>((_e124 * _e125), 0f, (_e128 * _e129));
}

fn windBend_u0028_struct_u002d_Vertex_u002d_vf3_u002d_vf3_u002d_vf41_u003b_vf3_u003b_vf4_u003b_f1_u003b_f1_u003b(v: ptr<function, Vertex>, root: ptr<function, vec3<f32>>, amount: ptr<function, vec4<f32>>, rate: ptr<function, f32>, time_2: ptr<function, f32>) {
    var frame_2: i32;
    var param_17: f32;
    var stem: vec3<f32>;
    var at: vec3<f32>;
    var reach: f32;
    var mean_1: vec2<f32>;
    var along: vec3<f32>;
    var local: vec3<f32>;
    var across: vec3<f32>;
    var phase: f32;
    var bend: vec3<f32>;
    var load: f32;
    var param_18: vec3<f32>;
    var param_19: f32;
    var param_20: f32;
    var contacts: i32;
    var local_1: i32;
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
    var phi_1142_: bool;

    let _e134 = (*time_2);
    param_17 = _e134;
    let _e135 = mantisWindFrame_u0028_f1_u003b((&param_17));
    frame_2 = _e135;
    let _e137 = (*v).position;
    let _e138 = (*root);
    stem = (_e137 - _e138);
    let _e141 = (*v).position;
    at = _e141;
    let _e142 = stem;
    reach = length(_e142);
    let _e144 = frame_2;
    let _e147 = unnamed_2.mantisWind[_e144];
    mean_1 = _e147.xy;
    let _e149 = mean_1;
    if all((_e149 == vec2<f32>(0f, 0f))) {
        local = vec3<f32>(0f, 0f, 0f);
    } else {
        let _e153 = mean_1[0u];
        let _e155 = mean_1[1u];
        local = normalize(vec3<f32>(_e153, 0f, _e155));
    }
    let _e158 = local;
    along = _e158;
    let _e160 = along[2u];
    let _e163 = along[0u];
    across = vec3<f32>(-(_e160), 0f, _e163);
    let _e166 = (*root)[0u];
    let _e169 = (*root)[2u];
    phase = (6.2831855f * fract(((_e166 * 0.379f) + (_e169 * 0.617f))));
    bend = vec3<f32>(0f, 0f, 0f);
    let _e175 = (*amount)[0u];
    if (_e175 != 0f) {
        let _e177 = (*root);
        param_18 = _e177;
        let _e178 = (*time_2);
        param_19 = _e178;
        let _e179 = windAt_u0028_vf3_u003b_f1_u003b((&param_18), (&param_19));
        param_20 = length(_e179);
        let _e181 = mantisWindLoad_u0028_f1_u003b((&param_20));
        load = _e181;
        let _e182 = load;
        let _e184 = (*amount)[0u];
        let _e186 = along;
        let _e187 = (*time_2);
        let _e188 = (*rate);
        let _e190 = phase;
        let _e196 = across;
        let _e198 = (*time_2);
        let _e199 = (*rate);
        let _e202 = phase;
        bend = (((_e186 * (0.8f + (0.2f * sin(((_e187 * _e188) + _e190))))) + ((_e196 * 0.15f) * sin((((_e198 * _e199) * 0.73f) + (2f * _e202))))) * (_e182 * _e184));
    }
    let _e210 = (*amount)[3u];
    if (_e210 == 0f) {
        local_1 = 0i;
    } else {
        let _e212 = frame_2;
        let _e217 = unnamed_2.mantisWind[(_e212 + 2i)][0u];
        local_1 = i32(_e217);
    }
    let _e219 = local_1;
    contacts = _e219;
    push = vec2<f32>(0f, 0f);
    i = 0i;
    loop {
        let _e220 = i;
        let _e221 = contacts;
        if (_e220 < _e221) {
            let _e223 = frame_2;
            let _e225 = i;
            let _e229 = unnamed_2.mantisWind[((_e223 + 3i) + _e225)];
            contact = _e229;
            let _e230 = at;
            let _e232 = contact;
            away = (_e230.xz - _e232.xz);
            let _e235 = away;
            distance_ = length(_e235);
            let _e237 = distance_;
            let _e239 = contact[3u];
            if (_e237 >= _e239) {
                continue;
            }
            let _e241 = frame_2;
            let _e243 = i;
            let _e246 = i;
            let _e257 = unnamed_2.mantisWind[((_e241 + 35i) + (_e243 / 4i))][(_e246 - (i32(floor((f32(_e246) / f32(4i)))) * 4i))];
            strength = _e257;
            let _e258 = distance_;
            let _e260 = contact[3u];
            near = (1f - smoothstep(0.3f, 1f, (_e258 / _e260)));
            let _e265 = (*root)[1u];
            let _e267 = contact[1u];
            let _e271 = contact[3u];
            let _e275 = near;
            near = (_e275 * (1f - smoothstep(1f, 2f, (abs((_e265 - _e267)) / _e271))));
            let _e277 = away;
            let _e278 = distance_;
            let _e282 = near;
            let _e284 = strength;
            let _e286 = push;
            push = (_e286 + (((_e277 / vec2(max(_e278, 0.001f))) * _e282) * _e284));
            continue;
        } else {
            break;
        }
        continuing {
            let _e288 = i;
            i = (_e288 + 1i);
        }
    }
    let _e290 = push;
    pressed = length(_e290);
    let _e292 = pressed;
    if (_e292 > 1.5f) {
        let _e294 = pressed;
        let _e296 = push;
        push = (_e296 * (1.5f / _e294));
    }
    let _e299 = (*amount)[3u];
    let _e300 = push;
    let _e302 = bend;
    let _e304 = (_e302.xz + (_e300 * _e299));
    bend[0u] = _e304.x;
    bend[2u] = _e304.y;
    let _e309 = bend;
    let _e312 = reach;
    if (any((_e309 != vec3<f32>(0f, 0f, 0f))) && (_e312 > 0.0001f)) {
        let _e315 = stem;
        let _e316 = reach;
        from_ = (_e315 / vec3(_e316));
        let _e319 = stem;
        let _e320 = bend;
        to = normalize((_e319 + _e320));
        let _e323 = from_;
        let _e324 = to;
        axis = cross(_e323, _e324);
        let _e326 = (*root);
        let _e327 = to;
        let _e328 = reach;
        (*v).position = (_e326 + (_e327 * _e328));
        let _e332 = from_;
        let _e333 = to;
        turn = (1f + dot(_e332, _e333));
        let _e336 = turn;
        if (_e336 > 0.001f) {
            let _e338 = axis;
            let _e340 = (*v).normal;
            let _e342 = axis;
            let _e343 = axis;
            let _e345 = (*v).normal;
            let _e348 = turn;
            let _e353 = (*v).normal;
            (*v).normal = (_e353 + (cross(_e338, _e340) + (cross(_e342, cross(_e343, _e345)) / vec3(_e348))));
        }
    }
    let _e357 = (*amount)[1u];
    let _e358 = (_e357 != 0f);
    phi_1142_ = _e358;
    if !(_e358) {
        let _e361 = (*amount)[2u];
        phi_1142_ = (_e361 != 0f);
    }
    let _e364 = phi_1142_;
    if _e364 {
        let _e365 = at;
        param_21 = _e365;
        let _e366 = (*time_2);
        param_22 = _e366;
        let _e367 = windAt_u0028_vf3_u003b_f1_u003b((&param_21), (&param_22));
        param_23 = length(_e367);
        let _e369 = mantisWindLoad_u0028_f1_u003b((&param_23));
        load_1 = _e369;
        let _e370 = (*time_2);
        let _e371 = (*rate);
        let _e374 = phase;
        let _e376 = stem;
        wave = ((((_e370 * _e371) * 2.6f) + _e374) + dot(_e376, vec3<f32>(0.9f, 0.6f, 1.1f)));
        let _e379 = load_1;
        let _e381 = (*amount)[1u];
        let _e383 = along;
        let _e384 = wave;
        let _e389 = wave;
        let _e395 = across;
        let _e397 = wave;
        let _e404 = (*v).position;
        (*v).position = (_e404 + ((((_e383 * (0.45f + (0.35f * sin(_e384)))) + vec3<f32>(0f, (0.4f * sin((_e389 * 1.31f))), 0f)) + ((_e395 * 0.3f) * sin((_e397 * 0.83f)))) * (_e379 * _e381)));
        let _e407 = (*time_2);
        let _e408 = (*rate);
        let _e411 = stem;
        flutter = (((_e407 * _e408) * 7f) + dot(_e411, vec3<f32>(13f, 9f, 11f)));
        let _e414 = load_1;
        let _e417 = (*amount)[2u];
        let _e419 = flutter;
        let _e421 = flutter;
        let _e425 = flutter;
        let _e431 = (*v).position;
        (*v).position = (_e431 + (vec3<f32>(sin(_e419), sin(((_e421 * 1.17f) + 2f)), cos((_e425 * 0.91f))) * (min(_e414, 1f) * _e417)));
    }
    return;
}

fn place_u0028_mf44_u003b_vf3_u003b_f1_u003b(m: ptr<function, mat4x4<f32>>, local_2: ptr<function, vec3<f32>>, time_3: ptr<function, f32>) -> vec3<f32> {
    var scale: f32;
    var h_1: f32;
    var v_1: Vertex;
    var param_24: Vertex;
    var param_25: vec3<f32>;
    var param_26: vec4<f32>;
    var param_27: f32;
    var param_28: f32;
    var left: f32;
    var local_3: f32;

    let _e108 = (*m)[1];
    scale = length(_e108.xyz);
    let _e112 = (*local_2)[1u];
    let _e116 = unnamed.impostorSway[1u];
    h_1 = (max(_e112, 0f) / _e116);
    let _e118 = (*m);
    let _e119 = (*local_2);
    v_1 = Vertex((_e118 * vec4<f32>(_e119.x, _e119.y, _e119.z, 1f)).xyz, vec3<f32>(0f, 1f, 0f), vec4<f32>(1f, 1f, 1f, 1f));
    let _e129 = unnamed.impostorSway[0u];
    if (_e129 != 0f) {
        let _e131 = scale;
        let _e134 = unnamed.impostorSway[0u];
        let _e136 = h_1;
        let _e138 = h_1;
        let _e143 = unnamed.impostorSway[2u];
        let _e144 = scale;
        let _e147 = v_1;
        param_24 = _e147;
        let _e149 = (*m)[3];
        param_25 = _e149.xyz;
        param_26 = vec4<f32>((((_e131 * _e134) * _e136) * _e138), 0f, 0f, 0f);
        param_27 = (_e143 / sqrt(_e144));
        let _e151 = (*time_3);
        param_28 = _e151;
        windBend_u0028_struct_u002d_Vertex_u002d_vf3_u002d_vf3_u002d_vf41_u003b_vf3_u003b_vf4_u003b_f1_u003b_f1_u003b((&param_24), (&param_25), (&param_26), (&param_27), (&param_28));
        let _e152 = param_24;
        v_1 = _e152;
    }
    let _e154 = tint_1[3u];
    if (_e154 > 1f) {
        let _e157 = (*m)[3];
        let _e160 = unnamed.eyeTime;
        let _e164 = tint_1[3u];
        local_3 = smoothstep(0f, 0.2f, (1f - (distance(_e157.xyz, _e160.xyz) / _e164)));
    } else {
        local_3 = 1f;
    }
    let _e168 = local_3;
    left = _e168;
    let _e170 = (*m)[3];
    let _e173 = v_1.position;
    let _e175 = (*m)[3];
    let _e178 = left;
    return (_e170.xyz + ((_e173 - _e175.xyz) * _e178));
}

fn viewAt_u0028_vf2_u003b_f1_u003b(cell_1: ptr<function, vec2<f32>>, weight: ptr<function, f32>) -> vec4<f32> {
    var a_1: f32;
    var e: f32;
    var local_4: f32;

    let _e100 = (*cell_1)[0u];
    let _e104 = unnamed.impostorShape[1u];
    a_1 = ((_e100 * 6.2831855f) / _e104);
    let _e108 = unnamed.impostorShape[2u];
    if (_e108 > 1f) {
        let _e111 = (*cell_1)[1u];
        let _e114 = unnamed.impostorShape[3u];
        let _e118 = unnamed.impostorShape[2u];
        local_4 = ((_e111 * _e114) / (_e118 - 1f));
    } else {
        local_4 = 0f;
    }
    let _e121 = local_4;
    e = _e121;
    let _e122 = a_1;
    let _e124 = e;
    let _e127 = e;
    let _e129 = a_1;
    let _e131 = e;
    let _e134 = (*weight);
    return vec4<f32>((sin(_e122) * cos(_e124)), sin(_e127), (cos(_e129) * cos(_e131)), _e134);
}

fn main_1() {
    var m_1: mat4x4<f32>;
    var eye: vec3<f32>;
    var dist: f32;
    var d: vec3<f32>;
    var flatLength: f32;
    var azimuth: f32;
    var local_5: f32;
    var right: vec3<f32>;
    var local_6: vec3<f32>;
    var up: vec3<f32>;
    var wide: f32;
    var tall: f32;
    var height: f32;
    var depth: f32;
    var spread: f32;
    var at_1: vec3<f32>;
    var local_7: vec3<f32>;
    var column: f32;
    var row: f32;
    var local_8: f32;
    var cell_2: vec2<f32>;
    var part: vec2<f32>;
    var upper: bool;
    var a_2: vec2<f32>;
    var local_9: vec2<f32>;
    var b_1: vec2<f32>;
    var c: vec2<f32>;
    var weights: vec3<f32>;
    var local_10: vec3<f32>;
    var swap: vec2<f32>;
    var swap_1: vec2<f32>;
    var param_29: vec2<f32>;
    var param_30: f32;
    var param_31: vec2<f32>;
    var param_32: f32;
    var param_33: vec2<f32>;
    var param_34: f32;
    var p_1: vec3<f32>;
    var param_35: mat4x4<f32>;
    var param_36: vec3<f32>;
    var param_37: f32;
    var phi_529_: bool;

    let _e135 = model0_1;
    let _e136 = model1_1;
    let _e137 = model2_1;
    let _e138 = model3_1;
    m_1 = mat4x4<f32>(vec4<f32>(_e135.x, _e135.y, _e135.z, _e135.w), vec4<f32>(_e136.x, _e136.y, _e136.z, _e136.w), vec4<f32>(_e137.x, _e137.y, _e137.z, _e137.w), vec4<f32>(_e138.x, _e138.y, _e138.z, _e138.w));
    let _e160 = m_1;
    let _e170 = unnamed.eyeTime;
    let _e173 = m_1[3];
    let _e178 = unnamed.impostorCenter;
    eye = ((_naga_inverse_3x3_f32(mat3x3<f32>(_e160[0].xyz, _e160[1].xyz, _e160[2].xyz)) * (_e170.xyz - _e173.xyz)) - _e178.xyz);
    let _e181 = eye;
    dist = max(length(_e181), 0.0001f);
    let _e184 = eye;
    let _e185 = dist;
    d = (_e184 / vec3(_e185));
    let _e188 = d;
    flatLength = length(_e188.xz);
    let _e191 = flatLength;
    if (_e191 > 0.00001f) {
        let _e194 = d[0u];
        let _e196 = d[2u];
        local_5 = atan2(_e194, _e196);
    } else {
        local_5 = 0f;
    }
    let _e198 = local_5;
    azimuth = _e198;
    let _e199 = flatLength;
    if (_e199 > 0.00001f) {
        let _e202 = d[2u];
        let _e204 = d[0u];
        let _e207 = flatLength;
        local_6 = (vec3<f32>(_e202, 0f, -(_e204)) / vec3(_e207));
    } else {
        local_6 = vec3<f32>(1f, 0f, 0f);
    }
    let _e210 = local_6;
    right = _e210;
    let _e211 = d;
    let _e212 = right;
    up = cross(_e211, _e212);
    let _e216 = unnamed.impostorCenter[3u];
    wide = _e216;
    let _e219 = unnamed.impostorShape[0u];
    tall = _e219;
    let _e220 = tall;
    let _e221 = flatLength;
    let _e223 = wide;
    let _e225 = d[1u];
    height = ((_e220 * _e221) + (_e223 * abs(_e225)));
    let _e229 = wide;
    let _e230 = flatLength;
    let _e232 = tall;
    let _e234 = d[1u];
    depth = ((_e229 * _e230) + (_e232 * abs(_e234)));
    let _e238 = dist;
    let _e239 = dist;
    let _e240 = depth;
    let _e242 = dist;
    spread = (_e238 / max((_e239 - _e240), (0.2f * _e242)));
    let _e246 = spread;
    let _e247 = right;
    let _e249 = uv_1[0u];
    let _e253 = wide;
    let _e255 = up;
    let _e257 = uv_1[1u];
    let _e261 = height;
    at_1 = ((((_e247 * ((_e249 * 2f) - 1f)) * _e253) + ((_e255 * (1f - (_e257 * 2f))) * _e261)) * _e246);
    let _e266 = unnamed.impostorCenter;
    let _e268 = at_1;
    local_7 = (_e266.xyz + _e268);
    let _e270 = azimuth;
    let _e275 = unnamed.impostorShape[1u];
    column = (fract((_e270 / 6.2831855f)) * _e275);
    let _e279 = unnamed.impostorShape[2u];
    if (_e279 > 1f) {
        let _e282 = d[1u];
        let _e287 = unnamed.impostorShape[3u];
        let _e292 = unnamed.impostorShape[2u];
        local_8 = (clamp((asin(clamp(_e282, -1f, 1f)) / _e287), 0f, 1f) * (_e292 - 1f));
    } else {
        local_8 = 0f;
    }
    let _e295 = local_8;
    row = _e295;
    let _e296 = column;
    let _e298 = row;
    let _e302 = unnamed.impostorShape[2u];
    cell_2 = vec2<f32>(floor(_e296), min(floor(_e298), max((_e302 - 2f), 0f)));
    let _e307 = column;
    let _e308 = row;
    let _e310 = cell_2;
    part = (vec2<f32>(_e307, _e308) - _e310);
    let _e313 = part[0u];
    let _e315 = part[1u];
    upper = ((_e313 + _e315) > 1f);
    let _e318 = upper;
    if _e318 {
        let _e319 = cell_2;
        local_9 = (_e319 + vec2(1f));
    } else {
        let _e322 = cell_2;
        local_9 = _e322;
    }
    let _e323 = local_9;
    a_2 = _e323;
    let _e324 = cell_2;
    b_1 = (_e324 + vec2<f32>(1f, 0f));
    let _e326 = cell_2;
    c = (_e326 + vec2<f32>(0f, 1f));
    let _e328 = upper;
    if _e328 {
        let _e330 = part[0u];
        let _e332 = part[1u];
        let _e336 = part[1u];
        let _e339 = part[0u];
        local_10 = vec3<f32>(((_e330 + _e332) - 1f), (1f - _e336), (1f - _e339));
    } else {
        let _e343 = part[0u];
        let _e346 = part[1u];
        let _e349 = part[0u];
        let _e351 = part[1u];
        local_10 = vec3<f32>(((1f - _e343) - _e346), _e349, _e351);
    }
    let _e353 = local_10;
    weights = _e353;
    let _e354 = weights;
    let _e355 = weights;
    weights = max(((_e354 * _e355) - vec3(0.04f)), vec3(0f));
    let _e362 = weights[0u];
    let _e364 = weights[1u];
    let _e367 = weights[2u];
    let _e369 = weights;
    weights = (_e369 / vec3(((_e362 + _e364) + _e367)));
    let _e373 = weights[1u];
    let _e375 = weights[0u];
    let _e376 = (_e373 > _e375);
    phi_529_ = _e376;
    if _e376 {
        let _e378 = weights[1u];
        let _e380 = weights[2u];
        phi_529_ = (_e378 >= _e380);
    }
    let _e383 = phi_529_;
    if _e383 {
        let _e384 = a_2;
        swap = _e384;
        let _e385 = b_1;
        a_2 = _e385;
        let _e386 = swap;
        b_1 = _e386;
        let _e387 = weights;
        weights = _e387.yxz;
    } else {
        let _e390 = weights[2u];
        let _e392 = weights[0u];
        if (_e390 > _e392) {
            let _e394 = a_2;
            swap_1 = _e394;
            let _e395 = c;
            a_2 = _e395;
            let _e396 = swap_1;
            c = _e396;
            let _e397 = weights;
            weights = _e397.zyx;
        }
    }
    let _e399 = a_2;
    param_29 = _e399;
    let _e401 = weights[0u];
    param_30 = _e401;
    let _e402 = viewAt_u0028_vf2_u003b_f1_u003b((&param_29), (&param_30));
    view0_ = _e402;
    let _e403 = b_1;
    param_31 = _e403;
    let _e405 = weights[1u];
    param_32 = _e405;
    let _e406 = viewAt_u0028_vf2_u003b_f1_u003b((&param_31), (&param_32));
    view1_ = _e406;
    let _e407 = c;
    param_33 = _e407;
    let _e409 = weights[2u];
    param_34 = _e409;
    let _e410 = viewAt_u0028_vf2_u003b_f1_u003b((&param_33), (&param_34));
    view2_ = _e410;
    let _e412 = a_2[0u];
    let _e414 = b_1[0u];
    let _e416 = c[0u];
    let _e417 = vec3<f32>(_e412, _e414, _e416);
    let _e420 = unnamed.impostorShape[1u];
    let _e421 = vec3(_e420);
    viewColumns = (_e417 - (floor((_e417 / _e421)) * _e421));
    let _e427 = a_2[1u];
    let _e429 = b_1[1u];
    let _e431 = c[1u];
    viewRows = vec3<f32>(_e427, _e429, _e431);
    let _e433 = at_1;
    cardPoint = _e433;
    let _e434 = eye;
    cardEye = _e434;
    let _e435 = m_1;
    param_35 = _e435;
    let _e436 = local_7;
    param_36 = _e436;
    let _e439 = unnamed.eyeTime[3u];
    param_37 = _e439;
    let _e440 = place_u0028_mf44_u003b_vf3_u003b_f1_u003b((&param_35), (&param_36), (&param_37));
    p_1 = _e440;
    let _e442 = unnamed.lightViewProjection;
    let _e443 = p_1;
    unnamed_1.gl_Position = (_e442 * vec4<f32>(_e443.x, _e443.y, _e443.z, 1f));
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
    let _e27 = view0_;
    let _e28 = view1_;
    let _e29 = view2_;
    let _e30 = viewColumns;
    let _e31 = viewRows;
    let _e32 = cardPoint;
    let _e33 = cardEye;
    let _e34 = unnamed_1.gl_Position;
    return VertexOutput(_e27, _e28, _e29, _e30, _e31, _e32, _e33, _e34);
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
