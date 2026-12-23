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

    let _e119 = (*speed);
    let _e120 = (*speed);
    x = ((_e119 * _e120) / 100f);
    let _e123 = x;
    let _e125 = x;
    return ((1.3f * _e123) / (1f + (0.3f * _e125)));
}

fn mantisWindHash_u0028_vi2_u003b_u1_u003b(cell: ptr<function, vec2<i32>>, seed: ptr<function, u32>) -> f32 {
    var h: u32;

    let _e120 = (*seed);
    let _e123 = (*cell)[0u];
    let _e128 = (*cell)[1u];
    h = (((_e120 * 2654435761u) ^ (bitcast<u32>(_e123) * 2246822519u)) ^ (bitcast<u32>(_e128) * 3266489917u));
    let _e132 = h;
    let _e135 = h;
    h = (_e135 ^ (_e132 >> u32(16i)));
    let _e137 = h;
    h = (_e137 * 2146121005u);
    let _e139 = h;
    let _e142 = h;
    h = (_e142 ^ (_e139 >> u32(15i)));
    let _e144 = h;
    h = (_e144 * 2221713035u);
    let _e146 = h;
    let _e149 = h;
    h = (_e149 ^ (_e146 >> u32(16i)));
    let _e151 = h;
    return (f32((_e151 >> u32(8i))) / 16777216f);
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

    let _e132 = (*p);
    q = floor(_e132);
    let _e134 = (*p);
    let _e135 = q;
    f = (_e134 - _e135);
    let _e137 = q;
    let _e139 = (*mask);
    a = (vec2<i32>(_e137) & vec2(_e139));
    let _e142 = q;
    let _e146 = (*mask);
    b = ((vec2<i32>(_e142) + vec2(1i)) & vec2(_e146));
    let _e149 = f;
    let _e150 = f;
    let _e152 = f;
    f = ((_e149 * _e150) * (vec2(3f) - (_e152 * 2f)));
    let _e157 = a;
    param = _e157;
    let _e158 = (*seed_1);
    param_1 = _e158;
    let _e159 = mantisWindHash_u0028_vi2_u003b_u1_u003b((&param), (&param_1));
    let _e161 = b[0u];
    let _e163 = a[1u];
    param_2 = vec2<i32>(_e161, _e163);
    let _e165 = (*seed_1);
    param_3 = _e165;
    let _e166 = mantisWindHash_u0028_vi2_u003b_u1_u003b((&param_2), (&param_3));
    let _e168 = f[0u];
    let _e171 = a[0u];
    let _e173 = b[1u];
    param_4 = vec2<i32>(_e171, _e173);
    let _e175 = (*seed_1);
    param_5 = _e175;
    let _e176 = mantisWindHash_u0028_vi2_u003b_u1_u003b((&param_4), (&param_5));
    let _e177 = b;
    param_6 = _e177;
    let _e178 = (*seed_1);
    param_7 = _e178;
    let _e179 = mantisWindHash_u0028_vi2_u003b_u1_u003b((&param_6), (&param_7));
    let _e181 = f[0u];
    let _e184 = f[1u];
    return mix(mix(_e159, _e166, _e168), mix(_e176, _e179, _e181), _e184);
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

    let _e128 = (*position_1);
    let _e130 = (*frame);
    let _e134 = unnamed_2.mantisWind[(_e130 + 1i)];
    let _e137 = (*frame);
    let _e141 = unnamed_2.mantisWind[_e137][3u];
    q_1 = ((_e128.xz - _e134.xy) / vec2(_e141));
    let _e144 = (*frame);
    let _e149 = unnamed_2.mantisWind[(_e144 + 1i)][3u];
    seed_2 = u32(_e149);
    let _e151 = q_1;
    param_8 = _e151;
    param_9 = 63i;
    let _e152 = seed_2;
    param_10 = _e152;
    let _e153 = mantisWindNoise_u0028_vf2_u003b_i1_u003b_u1_u003b((&param_8), (&param_9), (&param_10));
    let _e155 = q_1;
    param_11 = ((_e155 * 2f) + vec2<f32>(17.25f, 5.75f));
    param_12 = 127i;
    let _e158 = seed_2;
    param_13 = _e158;
    let _e159 = mantisWindNoise_u0028_vf2_u003b_i1_u003b_u1_u003b((&param_11), (&param_12), (&param_13));
    n = ((0.65f * _e153) + (0.35f * _e159));
    let _e162 = n;
    return smoothstep(0.2f, 0.8f, _e162);
}

fn mantisWindFrame_u0028_f1_u003b(time: ptr<function, f32>) -> i32 {
    var phi_758_: bool;

    let _e118 = (*time);
    let _e122 = unnamed_2.mantisWind[1i][2u];
    let _e123 = (_e118 != _e122);
    phi_758_ = _e123;
    if _e123 {
        let _e124 = (*time);
        let _e128 = unnamed_2.mantisWind[44i][2u];
        phi_758_ = (_e124 == _e128);
    }
    let _e131 = phi_758_;
    return select(0i, 43i, _e131);
}

fn windAt_u0028_vf3_u003b_f1_u003b(position_2: ptr<function, vec3<f32>>, time_1: ptr<function, f32>) -> vec3<f32> {
    var frame_1: i32;
    var param_14: f32;
    var mean: vec2<f32>;
    var speed_1: f32;
    var param_15: vec3<f32>;
    var param_16: i32;

    let _e125 = (*time_1);
    param_14 = _e125;
    let _e126 = mantisWindFrame_u0028_f1_u003b((&param_14));
    frame_1 = _e126;
    let _e127 = frame_1;
    let _e130 = unnamed_2.mantisWind[_e127];
    mean = _e130.xy;
    let _e132 = mean;
    if all((_e132 == vec2<f32>(0f, 0f))) {
        return vec3<f32>(0f, 0f, 0f);
    }
    let _e135 = frame_1;
    let _e139 = unnamed_2.mantisWind[_e135][2u];
    let _e140 = (*position_2);
    param_15 = _e140;
    let _e141 = frame_1;
    param_16 = _e141;
    let _e142 = mantisWindGust_u0028_vf3_u003b_i1_u003b((&param_15), (&param_16));
    speed_1 = (1f + (_e139 * (_e142 - 0.5f)));
    let _e147 = mean[0u];
    let _e148 = speed_1;
    let _e151 = mean[1u];
    let _e152 = speed_1;
    return vec3<f32>((_e147 * _e148), 0f, (_e151 * _e152));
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
    var phi_1261_: bool;

    let _e157 = (*time_2);
    param_17 = _e157;
    let _e158 = mantisWindFrame_u0028_f1_u003b((&param_17));
    frame_2 = _e158;
    let _e160 = (*v).position;
    let _e161 = (*root);
    stem = (_e160 - _e161);
    let _e164 = (*v).position;
    at = _e164;
    let _e165 = stem;
    reach = length(_e165);
    let _e167 = frame_2;
    let _e170 = unnamed_2.mantisWind[_e167];
    mean_1 = _e170.xy;
    let _e172 = mean_1;
    if all((_e172 == vec2<f32>(0f, 0f))) {
        local = vec3<f32>(0f, 0f, 0f);
    } else {
        let _e176 = mean_1[0u];
        let _e178 = mean_1[1u];
        local = normalize(vec3<f32>(_e176, 0f, _e178));
    }
    let _e181 = local;
    along = _e181;
    let _e183 = along[2u];
    let _e186 = along[0u];
    across = vec3<f32>(-(_e183), 0f, _e186);
    let _e189 = (*root)[0u];
    let _e192 = (*root)[2u];
    phase = (6.2831855f * fract(((_e189 * 0.379f) + (_e192 * 0.617f))));
    bend = vec3<f32>(0f, 0f, 0f);
    let _e198 = (*amount)[0u];
    if (_e198 != 0f) {
        let _e200 = (*root);
        param_18 = _e200;
        let _e201 = (*time_2);
        param_19 = _e201;
        let _e202 = windAt_u0028_vf3_u003b_f1_u003b((&param_18), (&param_19));
        param_20 = length(_e202);
        let _e204 = mantisWindLoad_u0028_f1_u003b((&param_20));
        load = _e204;
        let _e205 = load;
        let _e207 = (*amount)[0u];
        let _e209 = along;
        let _e210 = (*time_2);
        let _e211 = (*rate);
        let _e213 = phase;
        let _e219 = across;
        let _e221 = (*time_2);
        let _e222 = (*rate);
        let _e225 = phase;
        bend = (((_e209 * (0.8f + (0.2f * sin(((_e210 * _e211) + _e213))))) + ((_e219 * 0.15f) * sin((((_e221 * _e222) * 0.73f) + (2f * _e225))))) * (_e205 * _e207));
    }
    let _e233 = (*amount)[3u];
    if (_e233 == 0f) {
        local_1 = 0i;
    } else {
        let _e235 = frame_2;
        let _e240 = unnamed_2.mantisWind[(_e235 + 2i)][0u];
        local_1 = i32(_e240);
    }
    let _e242 = local_1;
    contacts = _e242;
    push = vec2<f32>(0f, 0f);
    i = 0i;
    loop {
        let _e243 = i;
        let _e244 = contacts;
        if (_e243 < _e244) {
            let _e246 = frame_2;
            let _e248 = i;
            let _e252 = unnamed_2.mantisWind[((_e246 + 3i) + _e248)];
            contact = _e252;
            let _e253 = at;
            let _e255 = contact;
            away = (_e253.xz - _e255.xz);
            let _e258 = away;
            distance_ = length(_e258);
            let _e260 = distance_;
            let _e262 = contact[3u];
            if (_e260 >= _e262) {
                continue;
            }
            let _e264 = frame_2;
            let _e266 = i;
            let _e269 = i;
            let _e280 = unnamed_2.mantisWind[((_e264 + 35i) + (_e266 / 4i))][(_e269 - (i32(floor((f32(_e269) / f32(4i)))) * 4i))];
            strength = _e280;
            let _e281 = distance_;
            let _e283 = contact[3u];
            near = (1f - smoothstep(0.3f, 1f, (_e281 / _e283)));
            let _e288 = (*root)[1u];
            let _e290 = contact[1u];
            let _e294 = contact[3u];
            let _e298 = near;
            near = (_e298 * (1f - smoothstep(1f, 2f, (abs((_e288 - _e290)) / _e294))));
            let _e300 = away;
            let _e301 = distance_;
            let _e305 = near;
            let _e307 = strength;
            let _e309 = push;
            push = (_e309 + (((_e300 / vec2(max(_e301, 0.001f))) * _e305) * _e307));
            continue;
        } else {
            break;
        }
        continuing {
            let _e311 = i;
            i = (_e311 + 1i);
        }
    }
    let _e313 = push;
    pressed = length(_e313);
    let _e315 = pressed;
    if (_e315 > 1.5f) {
        let _e317 = pressed;
        let _e319 = push;
        push = (_e319 * (1.5f / _e317));
    }
    let _e322 = (*amount)[3u];
    let _e323 = push;
    let _e325 = bend;
    let _e327 = (_e325.xz + (_e323 * _e322));
    bend[0u] = _e327.x;
    bend[2u] = _e327.y;
    let _e332 = bend;
    let _e335 = reach;
    if (any((_e332 != vec3<f32>(0f, 0f, 0f))) && (_e335 > 0.0001f)) {
        let _e338 = stem;
        let _e339 = reach;
        from_ = (_e338 / vec3(_e339));
        let _e342 = stem;
        let _e343 = bend;
        to = normalize((_e342 + _e343));
        let _e346 = from_;
        let _e347 = to;
        axis = cross(_e346, _e347);
        let _e349 = (*root);
        let _e350 = to;
        let _e351 = reach;
        (*v).position = (_e349 + (_e350 * _e351));
        let _e355 = from_;
        let _e356 = to;
        turn = (1f + dot(_e355, _e356));
        let _e359 = turn;
        if (_e359 > 0.001f) {
            let _e361 = axis;
            let _e363 = (*v).normal;
            let _e365 = axis;
            let _e366 = axis;
            let _e368 = (*v).normal;
            let _e371 = turn;
            let _e376 = (*v).normal;
            (*v).normal = (_e376 + (cross(_e361, _e363) + (cross(_e365, cross(_e366, _e368)) / vec3(_e371))));
        }
    }
    let _e380 = (*amount)[1u];
    let _e381 = (_e380 != 0f);
    phi_1261_ = _e381;
    if !(_e381) {
        let _e384 = (*amount)[2u];
        phi_1261_ = (_e384 != 0f);
    }
    let _e387 = phi_1261_;
    if _e387 {
        let _e388 = at;
        param_21 = _e388;
        let _e389 = (*time_2);
        param_22 = _e389;
        let _e390 = windAt_u0028_vf3_u003b_f1_u003b((&param_21), (&param_22));
        param_23 = length(_e390);
        let _e392 = mantisWindLoad_u0028_f1_u003b((&param_23));
        load_1 = _e392;
        let _e393 = (*time_2);
        let _e394 = (*rate);
        let _e397 = phase;
        let _e399 = stem;
        wave = ((((_e393 * _e394) * 2.6f) + _e397) + dot(_e399, vec3<f32>(0.9f, 0.6f, 1.1f)));
        let _e402 = load_1;
        let _e404 = (*amount)[1u];
        let _e406 = along;
        let _e407 = wave;
        let _e412 = wave;
        let _e418 = across;
        let _e420 = wave;
        let _e427 = (*v).position;
        (*v).position = (_e427 + ((((_e406 * (0.45f + (0.35f * sin(_e407)))) + vec3<f32>(0f, (0.4f * sin((_e412 * 1.31f))), 0f)) + ((_e418 * 0.3f) * sin((_e420 * 0.83f)))) * (_e402 * _e404)));
        let _e430 = (*time_2);
        let _e431 = (*rate);
        let _e434 = stem;
        flutter = (((_e430 * _e431) * 7f) + dot(_e434, vec3<f32>(13f, 9f, 11f)));
        let _e437 = load_1;
        let _e440 = (*amount)[2u];
        let _e442 = flutter;
        let _e444 = flutter;
        let _e448 = flutter;
        let _e454 = (*v).position;
        (*v).position = (_e454 + (vec3<f32>(sin(_e442), sin(((_e444 * 1.17f) + 2f)), cos((_e448 * 0.91f))) * (min(_e437, 1f) * _e440)));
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

    let _e131 = (*m)[1];
    scale = length(_e131.xyz);
    let _e135 = (*local_2)[1u];
    let _e139 = unnamed.impostorSway[1u];
    h_1 = (max(_e135, 0f) / _e139);
    let _e141 = (*m);
    let _e142 = (*local_2);
    v_1 = Vertex((_e141 * vec4<f32>(_e142.x, _e142.y, _e142.z, 1f)).xyz, vec3<f32>(0f, 1f, 0f), vec4<f32>(1f, 1f, 1f, 1f));
    let _e152 = unnamed.impostorSway[0u];
    if (_e152 != 0f) {
        let _e154 = scale;
        let _e157 = unnamed.impostorSway[0u];
        let _e159 = h_1;
        let _e161 = h_1;
        let _e166 = unnamed.impostorSway[2u];
        let _e167 = scale;
        let _e170 = v_1;
        param_24 = _e170;
        let _e172 = (*m)[3];
        param_25 = _e172.xyz;
        param_26 = vec4<f32>((((_e154 * _e157) * _e159) * _e161), 0f, 0f, 0f);
        param_27 = (_e166 / sqrt(_e167));
        let _e174 = (*time_3);
        param_28 = _e174;
        windBend_u0028_struct_u002d_Vertex_u002d_vf3_u002d_vf3_u002d_vf41_u003b_vf3_u003b_vf4_u003b_f1_u003b_f1_u003b((&param_24), (&param_25), (&param_26), (&param_27), (&param_28));
        let _e175 = param_24;
        v_1 = _e175;
    }
    let _e177 = tint_1[3u];
    if (_e177 > 1f) {
        let _e180 = (*m)[3];
        let _e183 = unnamed.eyeTime;
        let _e187 = tint_1[3u];
        local_3 = smoothstep(0f, 0.2f, (1f - (distance(_e180.xyz, _e183.xyz) / _e187)));
    } else {
        local_3 = 1f;
    }
    let _e191 = local_3;
    left = _e191;
    let _e193 = (*m)[3];
    let _e196 = v_1.position;
    let _e198 = (*m)[3];
    let _e201 = left;
    return (_e193.xyz + ((_e196 - _e198.xyz) * _e201));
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

    let _e131 = (*time_4);
    param_29 = _e131;
    let _e132 = mantisWindFrame_u0028_f1_u003b((&param_29));
    let _e136 = unnamed_2.mantisWind[(_e132 + 2i)];
    season = _e136;
    let _e138 = season[3u];
    if (_e138 == 0f) {
        return vec4<f32>(1f, 0f, 0f, 0.3f);
    }
    let _e141 = season[1u];
    let _e143 = season[2u];
    let _e144 = (*root_1);
    param_30 = vec2<i32>(floor((_e144.xz * 4f)));
    param_31 = 283u;
    let _e149 = mantisWindHash_u0028_vi2_u003b_u1_u003b((&param_30), (&param_31));
    y = (_e141 + (_e143 * ((2f * _e149) - 1f)));
    let _e154 = y;
    let _e156 = y;
    y = (_e156 - floor(_e154));
    let _e158 = y;
    if (_e158 < 0.3f) {
        let _e160 = y;
        local_4 = smoothstep(0.03f, 0.13f, _e160);
    } else {
        let _e162 = y;
        local_4 = (1f - smoothstep(0.6f, 0.73f, _e162));
    }
    let _e165 = local_4;
    leaves = _e165;
    let _e166 = y;
    if (_e166 < 0.3f) {
        let _e168 = y;
        local_5 = (1f - smoothstep(0.95f, 1.03f, (_e168 + 1f)));
    } else {
        let _e172 = y;
        if (_e172 < 0.8f) {
            let _e174 = y;
            local_6 = smoothstep(0.47f, 0.62f, _e174);
        } else {
            let _e176 = y;
            local_6 = (1f - smoothstep(0.95f, 1.03f, _e176));
        }
        let _e179 = local_6;
        local_5 = _e179;
    }
    let _e180 = local_5;
    turned = _e180;
    let _e181 = y;
    if (_e181 < 0.3f) {
        let _e183 = y;
        local_7 = (1f - smoothstep(0.08f, 0.27f, _e183));
    } else {
        let _e186 = y;
        local_7 = select(1f, 0f, (_e186 < 0.9f));
    }
    let _e189 = local_7;
    young = _e189;
    let _e190 = leaves;
    let _e191 = turned;
    let _e192 = young;
    let _e193 = y;
    return vec4<f32>(_e190, _e191, _e192, _e193);
}

fn viewAt_u0028_vf2_u003b_f1_u003b(cell_1: ptr<function, vec2<f32>>, weight: ptr<function, f32>) -> vec4<f32> {
    var a_1: f32;
    var e: f32;
    var local_8: f32;

    let _e123 = (*cell_1)[0u];
    let _e127 = unnamed.impostorShape[1u];
    a_1 = ((_e123 * 6.2831855f) / _e127);
    let _e131 = unnamed.impostorShape[2u];
    if (_e131 > 1f) {
        let _e134 = (*cell_1)[1u];
        let _e137 = unnamed.impostorShape[3u];
        let _e141 = unnamed.impostorShape[2u];
        local_8 = ((_e134 * _e137) / (_e141 - 1f));
    } else {
        local_8 = 0f;
    }
    let _e144 = local_8;
    e = _e144;
    let _e145 = a_1;
    let _e147 = e;
    let _e150 = e;
    let _e152 = a_1;
    let _e154 = e;
    let _e157 = (*weight);
    return vec4<f32>((sin(_e145) * cos(_e147)), sin(_e150), (cos(_e152) * cos(_e154)), _e157);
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

    let _e161 = model0_1;
    let _e162 = model1_1;
    let _e163 = model2_1;
    let _e164 = model3_1;
    m_1 = mat4x4<f32>(vec4<f32>(_e161.x, _e161.y, _e161.z, _e161.w), vec4<f32>(_e162.x, _e162.y, _e162.z, _e162.w), vec4<f32>(_e163.x, _e163.y, _e163.z, _e163.w), vec4<f32>(_e164.x, _e164.y, _e164.z, _e164.w));
    let _e186 = m_1;
    let _e196 = unnamed.eyeTime;
    let _e199 = m_1[3];
    let _e204 = unnamed.impostorCenter;
    eye = ((_naga_inverse_3x3_f32(mat3x3<f32>(_e186[0].xyz, _e186[1].xyz, _e186[2].xyz)) * (_e196.xyz - _e199.xyz)) - _e204.xyz);
    let _e207 = eye;
    dist = max(length(_e207), 0.0001f);
    let _e210 = eye;
    let _e211 = dist;
    d = (_e210 / vec3(_e211));
    let _e214 = d;
    flatLength = length(_e214.xz);
    let _e217 = flatLength;
    if (_e217 > 0.00001f) {
        let _e220 = d[0u];
        let _e222 = d[2u];
        local_9 = atan2(_e220, _e222);
    } else {
        local_9 = 0f;
    }
    let _e224 = local_9;
    azimuth = _e224;
    let _e225 = flatLength;
    if (_e225 > 0.00001f) {
        let _e228 = d[2u];
        let _e230 = d[0u];
        let _e233 = flatLength;
        local_10 = (vec3<f32>(_e228, 0f, -(_e230)) / vec3(_e233));
    } else {
        local_10 = vec3<f32>(1f, 0f, 0f);
    }
    let _e236 = local_10;
    right = _e236;
    let _e237 = d;
    let _e238 = right;
    up = cross(_e237, _e238);
    let _e242 = unnamed.impostorCenter[3u];
    wide = _e242;
    let _e245 = unnamed.impostorShape[0u];
    tall = _e245;
    let _e246 = tall;
    let _e247 = flatLength;
    let _e249 = wide;
    let _e251 = d[1u];
    height = ((_e246 * _e247) + (_e249 * abs(_e251)));
    let _e255 = wide;
    let _e256 = flatLength;
    let _e258 = tall;
    let _e260 = d[1u];
    depth = ((_e255 * _e256) + (_e258 * abs(_e260)));
    let _e264 = dist;
    let _e265 = dist;
    let _e266 = depth;
    let _e268 = dist;
    spread = (_e264 / max((_e265 - _e266), (0.2f * _e268)));
    let _e272 = spread;
    let _e273 = right;
    let _e275 = uv_1[0u];
    let _e279 = wide;
    let _e281 = up;
    let _e283 = uv_1[1u];
    let _e287 = height;
    at_1 = ((((_e273 * ((_e275 * 2f) - 1f)) * _e279) + ((_e281 * (1f - (_e283 * 2f))) * _e287)) * _e272);
    let _e292 = unnamed.impostorCenter;
    let _e294 = at_1;
    local_11 = (_e292.xyz + _e294);
    let _e296 = azimuth;
    let _e301 = unnamed.impostorShape[1u];
    column = (fract((_e296 / 6.2831855f)) * _e301);
    let _e305 = unnamed.impostorShape[2u];
    if (_e305 > 1f) {
        let _e308 = d[1u];
        let _e313 = unnamed.impostorShape[3u];
        let _e318 = unnamed.impostorShape[2u];
        local_12 = (clamp((asin(clamp(_e308, -1f, 1f)) / _e313), 0f, 1f) * (_e318 - 1f));
    } else {
        local_12 = 0f;
    }
    let _e321 = local_12;
    row = _e321;
    let _e322 = column;
    let _e324 = row;
    let _e328 = unnamed.impostorShape[2u];
    cell_2 = vec2<f32>(floor(_e322), min(floor(_e324), max((_e328 - 2f), 0f)));
    let _e333 = column;
    let _e334 = row;
    let _e336 = cell_2;
    part = (vec2<f32>(_e333, _e334) - _e336);
    let _e339 = part[0u];
    let _e341 = part[1u];
    upper = ((_e339 + _e341) > 1f);
    let _e344 = upper;
    if _e344 {
        let _e345 = cell_2;
        local_13 = (_e345 + vec2(1f));
    } else {
        let _e348 = cell_2;
        local_13 = _e348;
    }
    let _e349 = local_13;
    a_2 = _e349;
    let _e350 = cell_2;
    b_1 = (_e350 + vec2<f32>(1f, 0f));
    let _e352 = cell_2;
    c = (_e352 + vec2<f32>(0f, 1f));
    let _e354 = upper;
    if _e354 {
        let _e356 = part[0u];
        let _e358 = part[1u];
        let _e362 = part[1u];
        let _e365 = part[0u];
        local_14 = vec3<f32>(((_e356 + _e358) - 1f), (1f - _e362), (1f - _e365));
    } else {
        let _e369 = part[0u];
        let _e372 = part[1u];
        let _e375 = part[0u];
        let _e377 = part[1u];
        local_14 = vec3<f32>(((1f - _e369) - _e372), _e375, _e377);
    }
    let _e379 = local_14;
    weights = _e379;
    let _e380 = weights;
    let _e381 = weights;
    weights = max(((_e380 * _e381) - vec3(0.04f)), vec3(0f));
    let _e388 = weights[0u];
    let _e390 = weights[1u];
    let _e393 = weights[2u];
    let _e395 = weights;
    weights = (_e395 / vec3(((_e388 + _e390) + _e393)));
    let _e399 = weights[1u];
    let _e401 = weights[0u];
    let _e402 = (_e399 > _e401);
    phi_534_ = _e402;
    if _e402 {
        let _e404 = weights[1u];
        let _e406 = weights[2u];
        phi_534_ = (_e404 >= _e406);
    }
    let _e409 = phi_534_;
    if _e409 {
        let _e410 = a_2;
        swap = _e410;
        let _e411 = b_1;
        a_2 = _e411;
        let _e412 = swap;
        b_1 = _e412;
        let _e413 = weights;
        weights = _e413.yxz;
    } else {
        let _e416 = weights[2u];
        let _e418 = weights[0u];
        if (_e416 > _e418) {
            let _e420 = a_2;
            swap_1 = _e420;
            let _e421 = c;
            a_2 = _e421;
            let _e422 = swap_1;
            c = _e422;
            let _e423 = weights;
            weights = _e423.zyx;
        }
    }
    let _e425 = a_2;
    param_32 = _e425;
    let _e427 = weights[0u];
    param_33 = _e427;
    let _e428 = viewAt_u0028_vf2_u003b_f1_u003b((&param_32), (&param_33));
    view0_ = _e428;
    let _e429 = b_1;
    param_34 = _e429;
    let _e431 = weights[1u];
    param_35 = _e431;
    let _e432 = viewAt_u0028_vf2_u003b_f1_u003b((&param_34), (&param_35));
    view1_ = _e432;
    let _e433 = c;
    param_36 = _e433;
    let _e435 = weights[2u];
    param_37 = _e435;
    let _e436 = viewAt_u0028_vf2_u003b_f1_u003b((&param_36), (&param_37));
    view2_ = _e436;
    let _e438 = a_2[0u];
    let _e440 = b_1[0u];
    let _e442 = c[0u];
    let _e443 = vec3<f32>(_e438, _e440, _e442);
    let _e446 = unnamed.impostorShape[1u];
    let _e447 = vec3(_e446);
    let _e451 = (_e443 - (floor((_e443 / _e447)) * _e447));
    viewColumns = vec4<f32>(_e451.x, _e451.y, _e451.z, 0f);
    let _e457 = a_2[1u];
    let _e459 = b_1[1u];
    let _e461 = c[1u];
    viewRows = vec4<f32>(_e457, _e459, _e461, 0f);
    cardAutumn = vec4<f32>(1f, 1f, 1f, 1f);
    let _e465 = unnamed.impostorSeason[3u];
    if (_e465 > 0f) {
        let _e468 = m_1[3];
        param_38 = _e468.xyz;
        let _e472 = unnamed.eyeTime[3u];
        param_39 = _e472;
        let _e473 = seasonAt_u0028_vf3_u003b_f1_u003b((&param_38), (&param_39));
        season_1 = _e473;
        let _e475 = unnamed.impostorSeason;
        let _e476 = _e475.xyz;
        cardAutumn[0u] = _e476.x;
        cardAutumn[1u] = _e476.y;
        cardAutumn[2u] = _e476.z;
        let _e484 = season_1[1u];
        viewColumns[3u] = _e484;
        let _e487 = season_1[2u];
        viewRows[3u] = _e487;
        let _e491 = unnamed.impostorTile[3u];
        if (_e491 > 0f) {
            let _e494 = season_1[0u];
            if (_e494 <= 0.001f) {
                let _e498 = unnamed.impostorShape[2u];
                let _e499 = viewRows;
                let _e502 = (_e499.xyz + vec3(_e498));
                viewRows[0u] = _e502.x;
                viewRows[1u] = _e502.y;
                viewRows[2u] = _e502.z;
            } else {
                let _e510 = season_1[0u];
                let _e514 = unnamed.impostorSeason[3u];
                cardAutumn[3u] = (1f - pow((1f - _e510), _e514));
            }
        }
    }
    let _e518 = at_1;
    cardPoint = _e518;
    let _e519 = eye;
    cardEye = _e519;
    let _e520 = m_1;
    param_40 = _e520;
    let _e521 = local_11;
    param_41 = _e521;
    let _e524 = unnamed.eyeTime[3u];
    param_42 = _e524;
    let _e525 = place_u0028_mf44_u003b_vf3_u003b_f1_u003b((&param_40), (&param_41), (&param_42));
    p_1 = _e525;
    let _e526 = tint_1;
    instanceTint = _e526.xyz;
    let _e528 = p_1;
    cardWorld = _e528;
    let _e529 = p_1;
    let _e530 = m_1;
    let _e531 = local_11;
    swayed = (_e529 - (_e530 * vec4<f32>(_e531.x, _e531.y, _e531.z, 1f)).xyz);
    let _e540 = m_1[0];
    let _e541 = _e540.xyz;
    let _e544 = m_1[3][0u];
    turn0_ = vec4<f32>(_e541.x, _e541.y, _e541.z, _e544);
    let _e550 = m_1[1];
    let _e551 = _e550.xyz;
    let _e554 = m_1[3][1u];
    turn1_ = vec4<f32>(_e551.x, _e551.y, _e551.z, _e554);
    let _e560 = m_1[2];
    let _e561 = _e560.xyz;
    let _e564 = m_1[3][2u];
    turn2_ = vec4<f32>(_e561.x, _e561.y, _e561.z, _e564);
    let _e570 = unnamed.viewProjection;
    let _e571 = p_1;
    unnamed_1.gl_Position = (_e570 * vec4<f32>(_e571.x, _e571.y, _e571.z, 1f));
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
