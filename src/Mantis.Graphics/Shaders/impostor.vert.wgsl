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
    @location(7) @interpolate(flat) member_7: vec3<f32>,
    @location(0) @interpolate(flat) member_8: vec3<f32>,
    @location(1) member_9: vec3<f32>,
    @location(2) member_10: vec3<f32>,
    @location(3) @interpolate(flat) member_11: vec4<f32>,
    @location(4) @interpolate(flat) member_12: vec4<f32>,
    @location(5) @interpolate(flat) member_13: vec4<f32>,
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
var<private> cardEye: vec3<f32>;
var<private> instanceTint: vec3<f32>;
var<private> cardWorld: vec3<f32>;
var<private> swayed: vec3<f32>;
var<private> turn0_: vec4<f32>;
var<private> turn1_: vec4<f32>;
var<private> turn2_: vec4<f32>;
var<private> unnamed_1: gl_PerVertex = gl_PerVertex(vec4<f32>(0f, 0f, 0f, 1f), 1f, array<f32, 1>(), array<f32, 1>());
@group(1) @binding(2)
var<uniform> unnamed_2: MantisWind;
var<private> position_3: vec3<f32>;
var<private> normal_1: vec3<f32>;
var<private> color_1: vec4<f32>;

fn mantisWindLoad_u0028_f1_u003b(speed: ptr<function, f32>) -> f32 {
    var x: f32;

    let _e118 = (*speed);
    let _e119 = (*speed);
    x = ((_e118 * _e119) / 100f);
    let _e122 = x;
    let _e124 = x;
    return ((1.3f * _e122) / (1f + (0.3f * _e124)));
}

fn mantisWindHash_u0028_vi2_u003b_u1_u003b(cell: ptr<function, vec2<i32>>, seed: ptr<function, u32>) -> f32 {
    var h: u32;

    let _e119 = (*seed);
    let _e122 = (*cell)[0u];
    let _e127 = (*cell)[1u];
    h = (((_e119 * 2654435761u) ^ (bitcast<u32>(_e122) * 2246822519u)) ^ (bitcast<u32>(_e127) * 3266489917u));
    let _e131 = h;
    let _e134 = h;
    h = (_e134 ^ (_e131 >> u32(16i)));
    let _e136 = h;
    h = (_e136 * 2146121005u);
    let _e138 = h;
    let _e141 = h;
    h = (_e141 ^ (_e138 >> u32(15i)));
    let _e143 = h;
    h = (_e143 * 2221713035u);
    let _e145 = h;
    let _e148 = h;
    h = (_e148 ^ (_e145 >> u32(16i)));
    let _e150 = h;
    return (f32((_e150 >> u32(8i))) / 16777216f);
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

    let _e131 = (*p);
    q = floor(_e131);
    let _e133 = (*p);
    let _e134 = q;
    f = (_e133 - _e134);
    let _e136 = q;
    let _e138 = (*mask);
    a = (vec2<i32>(_e136) & vec2(_e138));
    let _e141 = q;
    let _e145 = (*mask);
    b = ((vec2<i32>(_e141) + vec2(1i)) & vec2(_e145));
    let _e148 = f;
    let _e149 = f;
    let _e151 = f;
    f = ((_e148 * _e149) * (vec2(3f) - (_e151 * 2f)));
    let _e156 = a;
    param = _e156;
    let _e157 = (*seed_1);
    param_1 = _e157;
    let _e158 = mantisWindHash_u0028_vi2_u003b_u1_u003b((&param), (&param_1));
    let _e160 = b[0u];
    let _e162 = a[1u];
    param_2 = vec2<i32>(_e160, _e162);
    let _e164 = (*seed_1);
    param_3 = _e164;
    let _e165 = mantisWindHash_u0028_vi2_u003b_u1_u003b((&param_2), (&param_3));
    let _e167 = f[0u];
    let _e170 = a[0u];
    let _e172 = b[1u];
    param_4 = vec2<i32>(_e170, _e172);
    let _e174 = (*seed_1);
    param_5 = _e174;
    let _e175 = mantisWindHash_u0028_vi2_u003b_u1_u003b((&param_4), (&param_5));
    let _e176 = b;
    param_6 = _e176;
    let _e177 = (*seed_1);
    param_7 = _e177;
    let _e178 = mantisWindHash_u0028_vi2_u003b_u1_u003b((&param_6), (&param_7));
    let _e180 = f[0u];
    let _e183 = f[1u];
    return mix(mix(_e158, _e165, _e167), mix(_e175, _e178, _e180), _e183);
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

    let _e127 = (*position_1);
    let _e129 = (*frame);
    let _e133 = unnamed_2.mantisWind[(_e129 + 1i)];
    let _e136 = (*frame);
    let _e140 = unnamed_2.mantisWind[_e136][3u];
    q_1 = ((_e127.xz - _e133.xy) / vec2(_e140));
    let _e143 = (*frame);
    let _e148 = unnamed_2.mantisWind[(_e143 + 1i)][3u];
    seed_2 = u32(_e148);
    let _e150 = q_1;
    param_8 = _e150;
    param_9 = 63i;
    let _e151 = seed_2;
    param_10 = _e151;
    let _e152 = mantisWindNoise_u0028_vf2_u003b_i1_u003b_u1_u003b((&param_8), (&param_9), (&param_10));
    let _e154 = q_1;
    param_11 = ((_e154 * 2f) + vec2<f32>(17.25f, 5.75f));
    param_12 = 127i;
    let _e157 = seed_2;
    param_13 = _e157;
    let _e158 = mantisWindNoise_u0028_vf2_u003b_i1_u003b_u1_u003b((&param_11), (&param_12), (&param_13));
    n = ((0.65f * _e152) + (0.35f * _e158));
    let _e161 = n;
    return smoothstep(0.2f, 0.8f, _e161);
}

fn mantisWindFrame_u0028_f1_u003b(time: ptr<function, f32>) -> i32 {
    var phi_758_: bool;

    let _e117 = (*time);
    let _e121 = unnamed_2.mantisWind[1i][2u];
    let _e122 = (_e117 != _e121);
    phi_758_ = _e122;
    if _e122 {
        let _e123 = (*time);
        let _e127 = unnamed_2.mantisWind[44i][2u];
        phi_758_ = (_e123 == _e127);
    }
    let _e130 = phi_758_;
    return select(0i, 43i, _e130);
}

fn windAt_u0028_vf3_u003b_f1_u003b(position_2: ptr<function, vec3<f32>>, time_1: ptr<function, f32>) -> vec3<f32> {
    var frame_1: i32;
    var param_14: f32;
    var mean: vec2<f32>;
    var speed_1: f32;
    var param_15: vec3<f32>;
    var param_16: i32;

    let _e124 = (*time_1);
    param_14 = _e124;
    let _e125 = mantisWindFrame_u0028_f1_u003b((&param_14));
    frame_1 = _e125;
    let _e126 = frame_1;
    let _e129 = unnamed_2.mantisWind[_e126];
    mean = _e129.xy;
    let _e131 = mean;
    if all((_e131 == vec2<f32>(0f, 0f))) {
        return vec3<f32>(0f, 0f, 0f);
    }
    let _e134 = frame_1;
    let _e138 = unnamed_2.mantisWind[_e134][2u];
    let _e139 = (*position_2);
    param_15 = _e139;
    let _e140 = frame_1;
    param_16 = _e140;
    let _e141 = mantisWindGust_u0028_vf3_u003b_i1_u003b((&param_15), (&param_16));
    speed_1 = (1f + (_e138 * (_e141 - 0.5f)));
    let _e146 = mean[0u];
    let _e147 = speed_1;
    let _e150 = mean[1u];
    let _e151 = speed_1;
    return vec3<f32>((_e146 * _e147), 0f, (_e150 * _e151));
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
    var phi_1260_: bool;

    let _e156 = (*time_2);
    param_17 = _e156;
    let _e157 = mantisWindFrame_u0028_f1_u003b((&param_17));
    frame_2 = _e157;
    let _e159 = (*v).position;
    let _e160 = (*root);
    stem = (_e159 - _e160);
    let _e163 = (*v).position;
    at = _e163;
    let _e164 = stem;
    reach = length(_e164);
    let _e166 = frame_2;
    let _e169 = unnamed_2.mantisWind[_e166];
    mean_1 = _e169.xy;
    let _e171 = mean_1;
    if all((_e171 == vec2<f32>(0f, 0f))) {
        local = vec3<f32>(0f, 0f, 0f);
    } else {
        let _e175 = mean_1[0u];
        let _e177 = mean_1[1u];
        local = normalize(vec3<f32>(_e175, 0f, _e177));
    }
    let _e180 = local;
    along = _e180;
    let _e182 = along[2u];
    let _e185 = along[0u];
    across = vec3<f32>(-(_e182), 0f, _e185);
    let _e188 = (*root)[0u];
    let _e191 = (*root)[2u];
    phase = (6.2831855f * fract(((_e188 * 0.379f) + (_e191 * 0.617f))));
    bend = vec3<f32>(0f, 0f, 0f);
    let _e197 = (*amount)[0u];
    if (_e197 != 0f) {
        let _e199 = (*root);
        param_18 = _e199;
        let _e200 = (*time_2);
        param_19 = _e200;
        let _e201 = windAt_u0028_vf3_u003b_f1_u003b((&param_18), (&param_19));
        param_20 = length(_e201);
        let _e203 = mantisWindLoad_u0028_f1_u003b((&param_20));
        load = _e203;
        let _e204 = load;
        let _e206 = (*amount)[0u];
        let _e208 = along;
        let _e209 = (*time_2);
        let _e210 = (*rate);
        let _e212 = phase;
        let _e218 = across;
        let _e220 = (*time_2);
        let _e221 = (*rate);
        let _e224 = phase;
        bend = (((_e208 * (0.8f + (0.2f * sin(((_e209 * _e210) + _e212))))) + ((_e218 * 0.15f) * sin((((_e220 * _e221) * 0.73f) + (2f * _e224))))) * (_e204 * _e206));
    }
    let _e232 = (*amount)[3u];
    if (_e232 == 0f) {
        local_1 = 0i;
    } else {
        let _e234 = frame_2;
        let _e239 = unnamed_2.mantisWind[(_e234 + 2i)][0u];
        local_1 = i32(_e239);
    }
    let _e241 = local_1;
    contacts = _e241;
    push = vec2<f32>(0f, 0f);
    i = 0i;
    loop {
        let _e242 = i;
        let _e243 = contacts;
        if (_e242 < _e243) {
            let _e245 = frame_2;
            let _e247 = i;
            let _e251 = unnamed_2.mantisWind[((_e245 + 3i) + _e247)];
            contact = _e251;
            let _e252 = at;
            let _e254 = contact;
            away = (_e252.xz - _e254.xz);
            let _e257 = away;
            distance_ = length(_e257);
            let _e259 = distance_;
            let _e261 = contact[3u];
            if (_e259 >= _e261) {
                continue;
            }
            let _e263 = frame_2;
            let _e265 = i;
            let _e268 = i;
            let _e279 = unnamed_2.mantisWind[((_e263 + 35i) + (_e265 / 4i))][(_e268 - (i32(floor((f32(_e268) / f32(4i)))) * 4i))];
            strength = _e279;
            let _e280 = distance_;
            let _e282 = contact[3u];
            near = (1f - smoothstep(0.3f, 1f, (_e280 / _e282)));
            let _e287 = (*root)[1u];
            let _e289 = contact[1u];
            let _e293 = contact[3u];
            let _e297 = near;
            near = (_e297 * (1f - smoothstep(1f, 2f, (abs((_e287 - _e289)) / _e293))));
            let _e299 = away;
            let _e300 = distance_;
            let _e304 = near;
            let _e306 = strength;
            let _e308 = push;
            push = (_e308 + (((_e299 / vec2(max(_e300, 0.001f))) * _e304) * _e306));
            continue;
        } else {
            break;
        }
        continuing {
            let _e310 = i;
            i = (_e310 + 1i);
        }
    }
    let _e312 = push;
    pressed = length(_e312);
    let _e314 = pressed;
    if (_e314 > 1.5f) {
        let _e316 = pressed;
        let _e318 = push;
        push = (_e318 * (1.5f / _e316));
    }
    let _e321 = (*amount)[3u];
    let _e322 = push;
    let _e324 = bend;
    let _e326 = (_e324.xz + (_e322 * _e321));
    bend[0u] = _e326.x;
    bend[2u] = _e326.y;
    let _e331 = bend;
    let _e334 = reach;
    if (any((_e331 != vec3<f32>(0f, 0f, 0f))) && (_e334 > 0.0001f)) {
        let _e337 = stem;
        let _e338 = reach;
        from_ = (_e337 / vec3(_e338));
        let _e341 = stem;
        let _e342 = bend;
        to = normalize((_e341 + _e342));
        let _e345 = from_;
        let _e346 = to;
        axis = cross(_e345, _e346);
        let _e348 = (*root);
        let _e349 = to;
        let _e350 = reach;
        (*v).position = (_e348 + (_e349 * _e350));
        let _e354 = from_;
        let _e355 = to;
        turn = (1f + dot(_e354, _e355));
        let _e358 = turn;
        if (_e358 > 0.001f) {
            let _e360 = axis;
            let _e362 = (*v).normal;
            let _e364 = axis;
            let _e365 = axis;
            let _e367 = (*v).normal;
            let _e370 = turn;
            let _e375 = (*v).normal;
            (*v).normal = (_e375 + (cross(_e360, _e362) + (cross(_e364, cross(_e365, _e367)) / vec3(_e370))));
        }
    }
    let _e379 = (*amount)[1u];
    let _e380 = (_e379 != 0f);
    phi_1260_ = _e380;
    if !(_e380) {
        let _e383 = (*amount)[2u];
        phi_1260_ = (_e383 != 0f);
    }
    let _e386 = phi_1260_;
    if _e386 {
        let _e387 = at;
        param_21 = _e387;
        let _e388 = (*time_2);
        param_22 = _e388;
        let _e389 = windAt_u0028_vf3_u003b_f1_u003b((&param_21), (&param_22));
        param_23 = length(_e389);
        let _e391 = mantisWindLoad_u0028_f1_u003b((&param_23));
        load_1 = _e391;
        let _e392 = (*time_2);
        let _e393 = (*rate);
        let _e396 = phase;
        let _e398 = stem;
        wave = ((((_e392 * _e393) * 2.6f) + _e396) + dot(_e398, vec3<f32>(0.9f, 0.6f, 1.1f)));
        let _e401 = load_1;
        let _e403 = (*amount)[1u];
        let _e405 = along;
        let _e406 = wave;
        let _e411 = wave;
        let _e417 = across;
        let _e419 = wave;
        let _e426 = (*v).position;
        (*v).position = (_e426 + ((((_e405 * (0.45f + (0.35f * sin(_e406)))) + vec3<f32>(0f, (0.4f * sin((_e411 * 1.31f))), 0f)) + ((_e417 * 0.3f) * sin((_e419 * 0.83f)))) * (_e401 * _e403)));
        let _e429 = (*time_2);
        let _e430 = (*rate);
        let _e433 = stem;
        flutter = (((_e429 * _e430) * 7f) + dot(_e433, vec3<f32>(13f, 9f, 11f)));
        let _e436 = load_1;
        let _e439 = (*amount)[2u];
        let _e441 = flutter;
        let _e443 = flutter;
        let _e447 = flutter;
        let _e453 = (*v).position;
        (*v).position = (_e453 + (vec3<f32>(sin(_e441), sin(((_e443 * 1.17f) + 2f)), cos((_e447 * 0.91f))) * (min(_e436, 1f) * _e439)));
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

    let _e130 = (*m)[1];
    scale = length(_e130.xyz);
    let _e134 = (*local_2)[1u];
    let _e138 = unnamed.impostorSway[1u];
    h_1 = (max(_e134, 0f) / _e138);
    let _e140 = (*m);
    let _e141 = (*local_2);
    v_1 = Vertex((_e140 * vec4<f32>(_e141.x, _e141.y, _e141.z, 1f)).xyz, vec3<f32>(0f, 1f, 0f), vec4<f32>(1f, 1f, 1f, 1f));
    let _e151 = unnamed.impostorSway[0u];
    if (_e151 != 0f) {
        let _e153 = scale;
        let _e156 = unnamed.impostorSway[0u];
        let _e158 = h_1;
        let _e160 = h_1;
        let _e165 = unnamed.impostorSway[2u];
        let _e166 = scale;
        let _e169 = v_1;
        param_24 = _e169;
        let _e171 = (*m)[3];
        param_25 = _e171.xyz;
        param_26 = vec4<f32>((((_e153 * _e156) * _e158) * _e160), 0f, 0f, 0f);
        param_27 = (_e165 / sqrt(_e166));
        let _e173 = (*time_3);
        param_28 = _e173;
        windBend_u0028_struct_u002d_Vertex_u002d_vf3_u002d_vf3_u002d_vf41_u003b_vf3_u003b_vf4_u003b_f1_u003b_f1_u003b((&param_24), (&param_25), (&param_26), (&param_27), (&param_28));
        let _e174 = param_24;
        v_1 = _e174;
    }
    let _e176 = tint_1[3u];
    if (_e176 > 1f) {
        let _e179 = (*m)[3];
        let _e182 = unnamed.eyeTime;
        let _e186 = tint_1[3u];
        local_3 = smoothstep(0f, 0.2f, (1f - (distance(_e179.xyz, _e182.xyz) / _e186)));
    } else {
        local_3 = 1f;
    }
    let _e190 = local_3;
    left = _e190;
    let _e192 = (*m)[3];
    let _e195 = v_1.position;
    let _e197 = (*m)[3];
    let _e200 = left;
    return (_e192.xyz + ((_e195 - _e197.xyz) * _e200));
}

fn seasonAt_u0028_vf3_u003b_f1_u003b(root_1: ptr<function, vec3<f32>>, time_4: ptr<function, f32>) -> vec4<f32> {
    var season: vec4<f32>;
    var param_29: f32;
    var y: f32;
    var param_30: vec2<i32>;
    var param_31: u32;
    var leaves: f32;
    var local_4: f32;
    var turned: f32;
    var local_5: f32;
    var local_6: f32;
    var young: f32;
    var local_7: f32;

    let _e130 = (*time_4);
    param_29 = _e130;
    let _e131 = mantisWindFrame_u0028_f1_u003b((&param_29));
    let _e135 = unnamed_2.mantisWind[(_e131 + 2i)];
    season = _e135;
    let _e137 = season[3u];
    if (_e137 == 0f) {
        return vec4<f32>(1f, 0f, 0f, 0.3f);
    }
    let _e140 = season[1u];
    let _e142 = season[2u];
    let _e143 = (*root_1);
    param_30 = vec2<i32>(floor((_e143.xz * 4f)));
    param_31 = 283u;
    let _e148 = mantisWindHash_u0028_vi2_u003b_u1_u003b((&param_30), (&param_31));
    y = (_e140 + (_e142 * ((2f * _e148) - 1f)));
    let _e153 = y;
    let _e155 = y;
    y = (_e155 - floor(_e153));
    let _e157 = y;
    if (_e157 < 0.3f) {
        let _e159 = y;
        local_4 = smoothstep(0.03f, 0.13f, _e159);
    } else {
        let _e161 = y;
        local_4 = (1f - smoothstep(0.6f, 0.73f, _e161));
    }
    let _e164 = local_4;
    leaves = _e164;
    let _e165 = y;
    if (_e165 < 0.3f) {
        let _e167 = y;
        local_5 = (1f - smoothstep(0.95f, 1.03f, (_e167 + 1f)));
    } else {
        let _e171 = y;
        if (_e171 < 0.8f) {
            let _e173 = y;
            local_6 = smoothstep(0.47f, 0.62f, _e173);
        } else {
            let _e175 = y;
            local_6 = (1f - smoothstep(0.95f, 1.03f, _e175));
        }
        let _e178 = local_6;
        local_5 = _e178;
    }
    let _e179 = local_5;
    turned = _e179;
    let _e180 = y;
    if (_e180 < 0.3f) {
        let _e182 = y;
        local_7 = (1f - smoothstep(0.08f, 0.27f, _e182));
    } else {
        let _e185 = y;
        local_7 = select(1f, 0f, (_e185 < 0.9f));
    }
    let _e188 = local_7;
    young = _e188;
    let _e189 = leaves;
    let _e190 = turned;
    let _e191 = young;
    let _e192 = y;
    return vec4<f32>(_e189, _e190, _e191, _e192);
}

fn viewAt_u0028_vf2_u003b_f1_u003b(cell_1: ptr<function, vec2<f32>>, weight: ptr<function, f32>) -> vec4<f32> {
    var a_1: f32;
    var e: f32;
    var local_8: f32;

    let _e122 = (*cell_1)[0u];
    let _e126 = unnamed.impostorShape[1u];
    a_1 = ((_e122 * 6.2831855f) / _e126);
    let _e130 = unnamed.impostorShape[2u];
    if (_e130 > 1f) {
        let _e133 = (*cell_1)[1u];
        let _e136 = unnamed.impostorShape[3u];
        let _e140 = unnamed.impostorShape[2u];
        local_8 = ((_e133 * _e136) / (_e140 - 1f));
    } else {
        local_8 = 0f;
    }
    let _e143 = local_8;
    e = _e143;
    let _e144 = a_1;
    let _e146 = e;
    let _e149 = e;
    let _e151 = a_1;
    let _e153 = e;
    let _e156 = (*weight);
    return vec4<f32>((sin(_e144) * cos(_e146)), sin(_e149), (cos(_e151) * cos(_e153)), _e156);
}

fn main_1() {
    var m_1: mat4x4<f32>;
    var eye: vec3<f32>;
    var dist: f32;
    var d: vec3<f32>;
    var flatLength: f32;
    var azimuth: f32;
    var local_9: f32;
    var right: vec3<f32>;
    var local_10: vec3<f32>;
    var up: vec3<f32>;
    var wide: f32;
    var tall: f32;
    var height: f32;
    var depth: f32;
    var spread: f32;
    var at_1: vec3<f32>;
    var local_11: vec3<f32>;
    var column: f32;
    var row: f32;
    var local_12: f32;
    var cell_2: vec2<f32>;
    var part: vec2<f32>;
    var upper: bool;
    var a_2: vec2<f32>;
    var local_13: vec2<f32>;
    var b_1: vec2<f32>;
    var c: vec2<f32>;
    var weights: vec3<f32>;
    var local_14: vec3<f32>;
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
    var phi_534_: bool;

    let _e160 = model0_1;
    let _e161 = model1_1;
    let _e162 = model2_1;
    let _e163 = model3_1;
    m_1 = mat4x4<f32>(vec4<f32>(_e160.x, _e160.y, _e160.z, _e160.w), vec4<f32>(_e161.x, _e161.y, _e161.z, _e161.w), vec4<f32>(_e162.x, _e162.y, _e162.z, _e162.w), vec4<f32>(_e163.x, _e163.y, _e163.z, _e163.w));
    let _e185 = m_1;
    let _e195 = unnamed.eyeTime;
    let _e198 = m_1[3];
    let _e203 = unnamed.impostorCenter;
    eye = ((_naga_inverse_3x3_f32(mat3x3<f32>(_e185[0].xyz, _e185[1].xyz, _e185[2].xyz)) * (_e195.xyz - _e198.xyz)) - _e203.xyz);
    let _e206 = eye;
    dist = max(length(_e206), 0.0001f);
    let _e209 = eye;
    let _e210 = dist;
    d = (_e209 / vec3(_e210));
    let _e213 = d;
    flatLength = length(_e213.xz);
    let _e216 = flatLength;
    if (_e216 > 0.00001f) {
        let _e219 = d[0u];
        let _e221 = d[2u];
        local_9 = atan2(_e219, _e221);
    } else {
        local_9 = 0f;
    }
    let _e223 = local_9;
    azimuth = _e223;
    let _e224 = flatLength;
    if (_e224 > 0.00001f) {
        let _e227 = d[2u];
        let _e229 = d[0u];
        let _e232 = flatLength;
        local_10 = (vec3<f32>(_e227, 0f, -(_e229)) / vec3(_e232));
    } else {
        local_10 = vec3<f32>(1f, 0f, 0f);
    }
    let _e235 = local_10;
    right = _e235;
    let _e236 = d;
    let _e237 = right;
    up = cross(_e236, _e237);
    let _e241 = unnamed.impostorCenter[3u];
    wide = _e241;
    let _e244 = unnamed.impostorShape[0u];
    tall = _e244;
    let _e245 = tall;
    let _e246 = flatLength;
    let _e248 = wide;
    let _e250 = d[1u];
    height = ((_e245 * _e246) + (_e248 * abs(_e250)));
    let _e254 = wide;
    let _e255 = flatLength;
    let _e257 = tall;
    let _e259 = d[1u];
    depth = ((_e254 * _e255) + (_e257 * abs(_e259)));
    let _e263 = dist;
    let _e264 = dist;
    let _e265 = depth;
    let _e267 = dist;
    spread = (_e263 / max((_e264 - _e265), (0.2f * _e267)));
    let _e271 = spread;
    let _e272 = right;
    let _e274 = uv_1[0u];
    let _e278 = wide;
    let _e280 = up;
    let _e282 = uv_1[1u];
    let _e286 = height;
    at_1 = ((((_e272 * ((_e274 * 2f) - 1f)) * _e278) + ((_e280 * (1f - (_e282 * 2f))) * _e286)) * _e271);
    let _e291 = unnamed.impostorCenter;
    let _e293 = at_1;
    local_11 = (_e291.xyz + _e293);
    let _e295 = azimuth;
    let _e300 = unnamed.impostorShape[1u];
    column = (fract((_e295 / 6.2831855f)) * _e300);
    let _e304 = unnamed.impostorShape[2u];
    if (_e304 > 1f) {
        let _e307 = d[1u];
        let _e312 = unnamed.impostorShape[3u];
        let _e317 = unnamed.impostorShape[2u];
        local_12 = (clamp((asin(clamp(_e307, -1f, 1f)) / _e312), 0f, 1f) * (_e317 - 1f));
    } else {
        local_12 = 0f;
    }
    let _e320 = local_12;
    row = _e320;
    let _e321 = column;
    let _e323 = row;
    let _e327 = unnamed.impostorShape[2u];
    cell_2 = vec2<f32>(floor(_e321), min(floor(_e323), max((_e327 - 2f), 0f)));
    let _e332 = column;
    let _e333 = row;
    let _e335 = cell_2;
    part = (vec2<f32>(_e332, _e333) - _e335);
    let _e338 = part[0u];
    let _e340 = part[1u];
    upper = ((_e338 + _e340) > 1f);
    let _e343 = upper;
    if _e343 {
        let _e344 = cell_2;
        local_13 = (_e344 + vec2(1f));
    } else {
        let _e347 = cell_2;
        local_13 = _e347;
    }
    let _e348 = local_13;
    a_2 = _e348;
    let _e349 = cell_2;
    b_1 = (_e349 + vec2<f32>(1f, 0f));
    let _e351 = cell_2;
    c = (_e351 + vec2<f32>(0f, 1f));
    let _e353 = upper;
    if _e353 {
        let _e355 = part[0u];
        let _e357 = part[1u];
        let _e361 = part[1u];
        let _e364 = part[0u];
        local_14 = vec3<f32>(((_e355 + _e357) - 1f), (1f - _e361), (1f - _e364));
    } else {
        let _e368 = part[0u];
        let _e371 = part[1u];
        let _e374 = part[0u];
        let _e376 = part[1u];
        local_14 = vec3<f32>(((1f - _e368) - _e371), _e374, _e376);
    }
    let _e378 = local_14;
    weights = _e378;
    let _e379 = weights;
    let _e380 = weights;
    weights = max(((_e379 * _e380) - vec3(0.04f)), vec3(0f));
    let _e387 = weights[0u];
    let _e389 = weights[1u];
    let _e392 = weights[2u];
    let _e394 = weights;
    weights = (_e394 / vec3(((_e387 + _e389) + _e392)));
    let _e398 = weights[1u];
    let _e400 = weights[0u];
    let _e401 = (_e398 > _e400);
    phi_534_ = _e401;
    if _e401 {
        let _e403 = weights[1u];
        let _e405 = weights[2u];
        phi_534_ = (_e403 >= _e405);
    }
    let _e408 = phi_534_;
    if _e408 {
        let _e409 = a_2;
        swap = _e409;
        let _e410 = b_1;
        a_2 = _e410;
        let _e411 = swap;
        b_1 = _e411;
        let _e412 = weights;
        weights = _e412.yxz;
    } else {
        let _e415 = weights[2u];
        let _e417 = weights[0u];
        if (_e415 > _e417) {
            let _e419 = a_2;
            swap_1 = _e419;
            let _e420 = c;
            a_2 = _e420;
            let _e421 = swap_1;
            c = _e421;
            let _e422 = weights;
            weights = _e422.zyx;
        }
    }
    let _e424 = a_2;
    param_32 = _e424;
    let _e426 = weights[0u];
    param_33 = _e426;
    let _e427 = viewAt_u0028_vf2_u003b_f1_u003b((&param_32), (&param_33));
    view0_ = _e427;
    let _e428 = b_1;
    param_34 = _e428;
    let _e430 = weights[1u];
    param_35 = _e430;
    let _e431 = viewAt_u0028_vf2_u003b_f1_u003b((&param_34), (&param_35));
    view1_ = _e431;
    let _e432 = c;
    param_36 = _e432;
    let _e434 = weights[2u];
    param_37 = _e434;
    let _e435 = viewAt_u0028_vf2_u003b_f1_u003b((&param_36), (&param_37));
    view2_ = _e435;
    let _e437 = a_2[0u];
    let _e439 = b_1[0u];
    let _e441 = c[0u];
    let _e442 = vec3<f32>(_e437, _e439, _e441);
    let _e445 = unnamed.impostorShape[1u];
    let _e446 = vec3(_e445);
    let _e450 = (_e442 - (floor((_e442 / _e446)) * _e446));
    viewColumns = vec4<f32>(_e450.x, _e450.y, _e450.z, 0f);
    let _e456 = a_2[1u];
    let _e458 = b_1[1u];
    let _e460 = c[1u];
    viewRows = vec4<f32>(_e456, _e458, _e460, 0f);
    cardAutumn = vec4<f32>(1f, 1f, 1f, 1f);
    let _e464 = unnamed.impostorSeason[3u];
    if (_e464 > 0f) {
        let _e467 = m_1[3];
        param_38 = _e467.xyz;
        let _e471 = unnamed.eyeTime[3u];
        param_39 = _e471;
        let _e472 = seasonAt_u0028_vf3_u003b_f1_u003b((&param_38), (&param_39));
        season_1 = _e472;
        let _e474 = unnamed.impostorSeason;
        let _e475 = _e474.xyz;
        cardAutumn[0u] = _e475.x;
        cardAutumn[1u] = _e475.y;
        cardAutumn[2u] = _e475.z;
        let _e483 = season_1[1u];
        viewColumns[3u] = _e483;
        let _e486 = season_1[2u];
        viewRows[3u] = _e486;
        let _e490 = unnamed.impostorTile[3u];
        if (_e490 > 0f) {
            let _e493 = season_1[0u];
            if (_e493 <= 0.001f) {
                let _e497 = unnamed.impostorShape[2u];
                let _e498 = viewRows;
                let _e501 = (_e498.xyz + vec3(_e497));
                viewRows[0u] = _e501.x;
                viewRows[1u] = _e501.y;
                viewRows[2u] = _e501.z;
            } else {
                let _e509 = season_1[0u];
                let _e513 = unnamed.impostorSeason[3u];
                cardAutumn[3u] = (1f - pow((1f - _e509), _e513));
            }
        }
    }
    let _e517 = at_1;
    cardPoint = _e517;
    let _e518 = eye;
    cardEye = _e518;
    let _e519 = m_1;
    param_40 = _e519;
    let _e520 = local_11;
    param_41 = _e520;
    let _e523 = unnamed.eyeTime[3u];
    param_42 = _e523;
    let _e524 = place_u0028_mf44_u003b_vf3_u003b_f1_u003b((&param_40), (&param_41), (&param_42));
    p_1 = _e524;
    let _e525 = tint_1;
    instanceTint = _e525.xyz;
    let _e527 = p_1;
    cardWorld = _e527;
    let _e528 = p_1;
    let _e529 = m_1;
    let _e530 = local_11;
    swayed = (_e528 - (_e529 * vec4<f32>(_e530.x, _e530.y, _e530.z, 1f)).xyz);
    let _e539 = m_1[0];
    let _e540 = _e539.xyz;
    let _e543 = m_1[3][0u];
    turn0_ = vec4<f32>(_e540.x, _e540.y, _e540.z, _e543);
    let _e549 = m_1[1];
    let _e550 = _e549.xyz;
    let _e553 = m_1[3][1u];
    turn1_ = vec4<f32>(_e550.x, _e550.y, _e550.z, _e553);
    let _e559 = m_1[2];
    let _e560 = _e559.xyz;
    let _e563 = m_1[3][2u];
    turn2_ = vec4<f32>(_e560.x, _e560.y, _e560.z, _e563);
    let _e569 = unnamed.viewProjection;
    let _e570 = p_1;
    unnamed_1.gl_Position = (_e569 * vec4<f32>(_e570.x, _e570.y, _e570.z, 1f));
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
    let _e34 = view0_;
    let _e35 = view1_;
    let _e36 = view2_;
    let _e37 = viewColumns;
    let _e38 = viewRows;
    let _e39 = cardAutumn;
    let _e40 = cardPoint;
    let _e41 = cardEye;
    let _e42 = instanceTint;
    let _e43 = cardWorld;
    let _e44 = swayed;
    let _e45 = turn0_;
    let _e46 = turn1_;
    let _e47 = turn2_;
    let _e48 = unnamed_1.gl_Position;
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
