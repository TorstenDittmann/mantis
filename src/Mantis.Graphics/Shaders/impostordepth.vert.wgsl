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
var<private> unnamed_1: gl_PerVertex = gl_PerVertex(vec4<f32>(0f, 0f, 0f, 1f), 1f, array<f32, 1>(), array<f32, 1>());
@group(1) @binding(2)
var<uniform> unnamed_2: MantisWind;
var<private> position_3: vec3<f32>;
var<private> normal_1: vec3<f32>;
var<private> color_1: vec4<f32>;

fn mantisWindLoad_u0028_f1_u003b(speed: ptr<function, f32>) -> f32 {
    var x: f32;

    let _e112 = (*speed);
    let _e113 = (*speed);
    x = ((_e112 * _e113) / 100f);
    let _e116 = x;
    let _e118 = x;
    return ((1.3f * _e116) / (1f + (0.3f * _e118)));
}

fn mantisWindHash_u0028_vi2_u003b_u1_u003b(cell: ptr<function, vec2<i32>>, seed: ptr<function, u32>) -> f32 {
    var h: u32;

    let _e113 = (*seed);
    let _e116 = (*cell)[0u];
    let _e121 = (*cell)[1u];
    h = (((_e113 * 2654435761u) ^ (bitcast<u32>(_e116) * 2246822519u)) ^ (bitcast<u32>(_e121) * 3266489917u));
    let _e125 = h;
    let _e128 = h;
    h = (_e128 ^ (_e125 >> u32(16i)));
    let _e130 = h;
    h = (_e130 * 2146121005u);
    let _e132 = h;
    let _e135 = h;
    h = (_e135 ^ (_e132 >> u32(15i)));
    let _e137 = h;
    h = (_e137 * 2221713035u);
    let _e139 = h;
    let _e142 = h;
    h = (_e142 ^ (_e139 >> u32(16i)));
    let _e144 = h;
    return (f32((_e144 >> u32(8i))) / 16777216f);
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

    let _e125 = (*p);
    q = floor(_e125);
    let _e127 = (*p);
    let _e128 = q;
    f = (_e127 - _e128);
    let _e130 = q;
    let _e132 = (*mask);
    a = (vec2<i32>(_e130) & vec2(_e132));
    let _e135 = q;
    let _e139 = (*mask);
    b = ((vec2<i32>(_e135) + vec2(1i)) & vec2(_e139));
    let _e142 = f;
    let _e143 = f;
    let _e145 = f;
    f = ((_e142 * _e143) * (vec2(3f) - (_e145 * 2f)));
    let _e150 = a;
    param = _e150;
    let _e151 = (*seed_1);
    param_1 = _e151;
    let _e152 = mantisWindHash_u0028_vi2_u003b_u1_u003b((&param), (&param_1));
    let _e154 = b[0u];
    let _e156 = a[1u];
    param_2 = vec2<i32>(_e154, _e156);
    let _e158 = (*seed_1);
    param_3 = _e158;
    let _e159 = mantisWindHash_u0028_vi2_u003b_u1_u003b((&param_2), (&param_3));
    let _e161 = f[0u];
    let _e164 = a[0u];
    let _e166 = b[1u];
    param_4 = vec2<i32>(_e164, _e166);
    let _e168 = (*seed_1);
    param_5 = _e168;
    let _e169 = mantisWindHash_u0028_vi2_u003b_u1_u003b((&param_4), (&param_5));
    let _e170 = b;
    param_6 = _e170;
    let _e171 = (*seed_1);
    param_7 = _e171;
    let _e172 = mantisWindHash_u0028_vi2_u003b_u1_u003b((&param_6), (&param_7));
    let _e174 = f[0u];
    let _e177 = f[1u];
    return mix(mix(_e152, _e159, _e161), mix(_e169, _e172, _e174), _e177);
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

    let _e121 = (*position_1);
    let _e123 = (*frame);
    let _e127 = unnamed_2.mantisWind[(_e123 + 1i)];
    let _e130 = (*frame);
    let _e134 = unnamed_2.mantisWind[_e130][3u];
    q_1 = ((_e121.xz - _e127.xy) / vec2(_e134));
    let _e137 = (*frame);
    let _e142 = unnamed_2.mantisWind[(_e137 + 1i)][3u];
    seed_2 = u32(_e142);
    let _e144 = q_1;
    param_8 = _e144;
    param_9 = 63i;
    let _e145 = seed_2;
    param_10 = _e145;
    let _e146 = mantisWindNoise_u0028_vf2_u003b_i1_u003b_u1_u003b((&param_8), (&param_9), (&param_10));
    let _e148 = q_1;
    param_11 = ((_e148 * 2f) + vec2<f32>(17.25f, 5.75f));
    param_12 = 127i;
    let _e151 = seed_2;
    param_13 = _e151;
    let _e152 = mantisWindNoise_u0028_vf2_u003b_i1_u003b_u1_u003b((&param_11), (&param_12), (&param_13));
    n = ((0.65f * _e146) + (0.35f * _e152));
    let _e155 = n;
    return smoothstep(0.2f, 0.8f, _e155);
}

fn mantisWindFrame_u0028_f1_u003b(time: ptr<function, f32>) -> i32 {
    var phi_712_: bool;

    let _e111 = (*time);
    let _e115 = unnamed_2.mantisWind[1i][2u];
    let _e116 = (_e111 != _e115);
    phi_712_ = _e116;
    if _e116 {
        let _e117 = (*time);
        let _e121 = unnamed_2.mantisWind[44i][2u];
        phi_712_ = (_e117 == _e121);
    }
    let _e124 = phi_712_;
    return select(0i, 43i, _e124);
}

fn windAt_u0028_vf3_u003b_f1_u003b(position_2: ptr<function, vec3<f32>>, time_1: ptr<function, f32>) -> vec3<f32> {
    var frame_1: i32;
    var param_14: f32;
    var mean: vec2<f32>;
    var speed_1: f32;
    var param_15: vec3<f32>;
    var param_16: i32;

    let _e118 = (*time_1);
    param_14 = _e118;
    let _e119 = mantisWindFrame_u0028_f1_u003b((&param_14));
    frame_1 = _e119;
    let _e120 = frame_1;
    let _e123 = unnamed_2.mantisWind[_e120];
    mean = _e123.xy;
    let _e125 = mean;
    if all((_e125 == vec2<f32>(0f, 0f))) {
        return vec3<f32>(0f, 0f, 0f);
    }
    let _e128 = frame_1;
    let _e132 = unnamed_2.mantisWind[_e128][2u];
    let _e133 = (*position_2);
    param_15 = _e133;
    let _e134 = frame_1;
    param_16 = _e134;
    let _e135 = mantisWindGust_u0028_vf3_u003b_i1_u003b((&param_15), (&param_16));
    speed_1 = (1f + (_e132 * (_e135 - 0.5f)));
    let _e140 = mean[0u];
    let _e141 = speed_1;
    let _e144 = mean[1u];
    let _e145 = speed_1;
    return vec3<f32>((_e140 * _e141), 0f, (_e144 * _e145));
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
    var phi_1214_: bool;

    let _e150 = (*time_2);
    param_17 = _e150;
    let _e151 = mantisWindFrame_u0028_f1_u003b((&param_17));
    frame_2 = _e151;
    let _e153 = (*v).position;
    let _e154 = (*root);
    stem = (_e153 - _e154);
    let _e157 = (*v).position;
    at = _e157;
    let _e158 = stem;
    reach = length(_e158);
    let _e160 = frame_2;
    let _e163 = unnamed_2.mantisWind[_e160];
    mean_1 = _e163.xy;
    let _e165 = mean_1;
    if all((_e165 == vec2<f32>(0f, 0f))) {
        local = vec3<f32>(0f, 0f, 0f);
    } else {
        let _e169 = mean_1[0u];
        let _e171 = mean_1[1u];
        local = normalize(vec3<f32>(_e169, 0f, _e171));
    }
    let _e174 = local;
    along = _e174;
    let _e176 = along[2u];
    let _e179 = along[0u];
    across = vec3<f32>(-(_e176), 0f, _e179);
    let _e182 = (*root)[0u];
    let _e185 = (*root)[2u];
    phase = (6.2831855f * fract(((_e182 * 0.379f) + (_e185 * 0.617f))));
    bend = vec3<f32>(0f, 0f, 0f);
    let _e191 = (*amount)[0u];
    if (_e191 != 0f) {
        let _e193 = (*root);
        param_18 = _e193;
        let _e194 = (*time_2);
        param_19 = _e194;
        let _e195 = windAt_u0028_vf3_u003b_f1_u003b((&param_18), (&param_19));
        param_20 = length(_e195);
        let _e197 = mantisWindLoad_u0028_f1_u003b((&param_20));
        load = _e197;
        let _e198 = load;
        let _e200 = (*amount)[0u];
        let _e202 = along;
        let _e203 = (*time_2);
        let _e204 = (*rate);
        let _e206 = phase;
        let _e212 = across;
        let _e214 = (*time_2);
        let _e215 = (*rate);
        let _e218 = phase;
        bend = (((_e202 * (0.8f + (0.2f * sin(((_e203 * _e204) + _e206))))) + ((_e212 * 0.15f) * sin((((_e214 * _e215) * 0.73f) + (2f * _e218))))) * (_e198 * _e200));
    }
    let _e226 = (*amount)[3u];
    if (_e226 == 0f) {
        local_1 = 0i;
    } else {
        let _e228 = frame_2;
        let _e233 = unnamed_2.mantisWind[(_e228 + 2i)][0u];
        local_1 = i32(_e233);
    }
    let _e235 = local_1;
    contacts = _e235;
    push = vec2<f32>(0f, 0f);
    i = 0i;
    loop {
        let _e236 = i;
        let _e237 = contacts;
        if (_e236 < _e237) {
            let _e239 = frame_2;
            let _e241 = i;
            let _e245 = unnamed_2.mantisWind[((_e239 + 3i) + _e241)];
            contact = _e245;
            let _e246 = at;
            let _e248 = contact;
            away = (_e246.xz - _e248.xz);
            let _e251 = away;
            distance_ = length(_e251);
            let _e253 = distance_;
            let _e255 = contact[3u];
            if (_e253 >= _e255) {
                continue;
            }
            let _e257 = frame_2;
            let _e259 = i;
            let _e262 = i;
            let _e273 = unnamed_2.mantisWind[((_e257 + 35i) + (_e259 / 4i))][(_e262 - (i32(floor((f32(_e262) / f32(4i)))) * 4i))];
            strength = _e273;
            let _e274 = distance_;
            let _e276 = contact[3u];
            near = (1f - smoothstep(0.3f, 1f, (_e274 / _e276)));
            let _e281 = (*root)[1u];
            let _e283 = contact[1u];
            let _e287 = contact[3u];
            let _e291 = near;
            near = (_e291 * (1f - smoothstep(1f, 2f, (abs((_e281 - _e283)) / _e287))));
            let _e293 = away;
            let _e294 = distance_;
            let _e298 = near;
            let _e300 = strength;
            let _e302 = push;
            push = (_e302 + (((_e293 / vec2(max(_e294, 0.001f))) * _e298) * _e300));
            continue;
        } else {
            break;
        }
        continuing {
            let _e304 = i;
            i = (_e304 + 1i);
        }
    }
    let _e306 = push;
    pressed = length(_e306);
    let _e308 = pressed;
    if (_e308 > 1.5f) {
        let _e310 = pressed;
        let _e312 = push;
        push = (_e312 * (1.5f / _e310));
    }
    let _e315 = (*amount)[3u];
    let _e316 = push;
    let _e318 = bend;
    let _e320 = (_e318.xz + (_e316 * _e315));
    bend[0u] = _e320.x;
    bend[2u] = _e320.y;
    let _e325 = bend;
    let _e328 = reach;
    if (any((_e325 != vec3<f32>(0f, 0f, 0f))) && (_e328 > 0.0001f)) {
        let _e331 = stem;
        let _e332 = reach;
        from_ = (_e331 / vec3(_e332));
        let _e335 = stem;
        let _e336 = bend;
        to = normalize((_e335 + _e336));
        let _e339 = from_;
        let _e340 = to;
        axis = cross(_e339, _e340);
        let _e342 = (*root);
        let _e343 = to;
        let _e344 = reach;
        (*v).position = (_e342 + (_e343 * _e344));
        let _e348 = from_;
        let _e349 = to;
        turn = (1f + dot(_e348, _e349));
        let _e352 = turn;
        if (_e352 > 0.001f) {
            let _e354 = axis;
            let _e356 = (*v).normal;
            let _e358 = axis;
            let _e359 = axis;
            let _e361 = (*v).normal;
            let _e364 = turn;
            let _e369 = (*v).normal;
            (*v).normal = (_e369 + (cross(_e354, _e356) + (cross(_e358, cross(_e359, _e361)) / vec3(_e364))));
        }
    }
    let _e373 = (*amount)[1u];
    let _e374 = (_e373 != 0f);
    phi_1214_ = _e374;
    if !(_e374) {
        let _e377 = (*amount)[2u];
        phi_1214_ = (_e377 != 0f);
    }
    let _e380 = phi_1214_;
    if _e380 {
        let _e381 = at;
        param_21 = _e381;
        let _e382 = (*time_2);
        param_22 = _e382;
        let _e383 = windAt_u0028_vf3_u003b_f1_u003b((&param_21), (&param_22));
        param_23 = length(_e383);
        let _e385 = mantisWindLoad_u0028_f1_u003b((&param_23));
        load_1 = _e385;
        let _e386 = (*time_2);
        let _e387 = (*rate);
        let _e390 = phase;
        let _e392 = stem;
        wave = ((((_e386 * _e387) * 2.6f) + _e390) + dot(_e392, vec3<f32>(0.9f, 0.6f, 1.1f)));
        let _e395 = load_1;
        let _e397 = (*amount)[1u];
        let _e399 = along;
        let _e400 = wave;
        let _e405 = wave;
        let _e411 = across;
        let _e413 = wave;
        let _e420 = (*v).position;
        (*v).position = (_e420 + ((((_e399 * (0.45f + (0.35f * sin(_e400)))) + vec3<f32>(0f, (0.4f * sin((_e405 * 1.31f))), 0f)) + ((_e411 * 0.3f) * sin((_e413 * 0.83f)))) * (_e395 * _e397)));
        let _e423 = (*time_2);
        let _e424 = (*rate);
        let _e427 = stem;
        flutter = (((_e423 * _e424) * 7f) + dot(_e427, vec3<f32>(13f, 9f, 11f)));
        let _e430 = load_1;
        let _e433 = (*amount)[2u];
        let _e435 = flutter;
        let _e437 = flutter;
        let _e441 = flutter;
        let _e447 = (*v).position;
        (*v).position = (_e447 + (vec3<f32>(sin(_e435), sin(((_e437 * 1.17f) + 2f)), cos((_e441 * 0.91f))) * (min(_e430, 1f) * _e433)));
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

    let _e124 = (*m)[1];
    scale = length(_e124.xyz);
    let _e128 = (*local_2)[1u];
    let _e132 = unnamed.impostorSway[1u];
    h_1 = (max(_e128, 0f) / _e132);
    let _e134 = (*m);
    let _e135 = (*local_2);
    v_1 = Vertex((_e134 * vec4<f32>(_e135.x, _e135.y, _e135.z, 1f)).xyz, vec3<f32>(0f, 1f, 0f), vec4<f32>(1f, 1f, 1f, 1f));
    let _e145 = unnamed.impostorSway[0u];
    if (_e145 != 0f) {
        let _e147 = scale;
        let _e150 = unnamed.impostorSway[0u];
        let _e152 = h_1;
        let _e154 = h_1;
        let _e159 = unnamed.impostorSway[2u];
        let _e160 = scale;
        let _e163 = v_1;
        param_24 = _e163;
        let _e165 = (*m)[3];
        param_25 = _e165.xyz;
        param_26 = vec4<f32>((((_e147 * _e150) * _e152) * _e154), 0f, 0f, 0f);
        param_27 = (_e159 / sqrt(_e160));
        let _e167 = (*time_3);
        param_28 = _e167;
        windBend_u0028_struct_u002d_Vertex_u002d_vf3_u002d_vf3_u002d_vf41_u003b_vf3_u003b_vf4_u003b_f1_u003b_f1_u003b((&param_24), (&param_25), (&param_26), (&param_27), (&param_28));
        let _e168 = param_24;
        v_1 = _e168;
    }
    let _e170 = tint_1[3u];
    if (_e170 > 1f) {
        let _e173 = (*m)[3];
        let _e176 = unnamed.eyeTime;
        let _e180 = tint_1[3u];
        local_3 = smoothstep(0f, 0.2f, (1f - (distance(_e173.xyz, _e176.xyz) / _e180)));
    } else {
        local_3 = 1f;
    }
    let _e184 = local_3;
    left = _e184;
    let _e186 = (*m)[3];
    let _e189 = v_1.position;
    let _e191 = (*m)[3];
    let _e194 = left;
    return (_e186.xyz + ((_e189 - _e191.xyz) * _e194));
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

    let _e124 = (*time_4);
    param_29 = _e124;
    let _e125 = mantisWindFrame_u0028_f1_u003b((&param_29));
    let _e129 = unnamed_2.mantisWind[(_e125 + 2i)];
    season = _e129;
    let _e131 = season[3u];
    if (_e131 == 0f) {
        return vec4<f32>(1f, 0f, 0f, 0.3f);
    }
    let _e134 = season[1u];
    let _e136 = season[2u];
    let _e137 = (*root_1);
    param_30 = vec2<i32>(floor((_e137.xz * 4f)));
    param_31 = 283u;
    let _e142 = mantisWindHash_u0028_vi2_u003b_u1_u003b((&param_30), (&param_31));
    y = (_e134 + (_e136 * ((2f * _e142) - 1f)));
    let _e147 = y;
    let _e149 = y;
    y = (_e149 - floor(_e147));
    let _e151 = y;
    if (_e151 < 0.3f) {
        let _e153 = y;
        local_4 = smoothstep(0.03f, 0.13f, _e153);
    } else {
        let _e155 = y;
        local_4 = (1f - smoothstep(0.6f, 0.73f, _e155));
    }
    let _e158 = local_4;
    leaves = _e158;
    let _e159 = y;
    if (_e159 < 0.3f) {
        let _e161 = y;
        local_5 = (1f - smoothstep(0.95f, 1.03f, (_e161 + 1f)));
    } else {
        let _e165 = y;
        if (_e165 < 0.8f) {
            let _e167 = y;
            local_6 = smoothstep(0.47f, 0.62f, _e167);
        } else {
            let _e169 = y;
            local_6 = (1f - smoothstep(0.95f, 1.03f, _e169));
        }
        let _e172 = local_6;
        local_5 = _e172;
    }
    let _e173 = local_5;
    turned = _e173;
    let _e174 = y;
    if (_e174 < 0.3f) {
        let _e176 = y;
        local_7 = (1f - smoothstep(0.08f, 0.27f, _e176));
    } else {
        let _e179 = y;
        local_7 = select(1f, 0f, (_e179 < 0.9f));
    }
    let _e182 = local_7;
    young = _e182;
    let _e183 = leaves;
    let _e184 = turned;
    let _e185 = young;
    let _e186 = y;
    return vec4<f32>(_e183, _e184, _e185, _e186);
}

fn viewAt_u0028_vf2_u003b_f1_u003b(cell_1: ptr<function, vec2<f32>>, weight: ptr<function, f32>) -> vec4<f32> {
    var a_1: f32;
    var e: f32;
    var local_8: f32;

    let _e116 = (*cell_1)[0u];
    let _e120 = unnamed.impostorShape[1u];
    a_1 = ((_e116 * 6.2831855f) / _e120);
    let _e124 = unnamed.impostorShape[2u];
    if (_e124 > 1f) {
        let _e127 = (*cell_1)[1u];
        let _e130 = unnamed.impostorShape[3u];
        let _e134 = unnamed.impostorShape[2u];
        local_8 = ((_e127 * _e130) / (_e134 - 1f));
    } else {
        local_8 = 0f;
    }
    let _e137 = local_8;
    e = _e137;
    let _e138 = a_1;
    let _e140 = e;
    let _e143 = e;
    let _e145 = a_1;
    let _e147 = e;
    let _e150 = (*weight);
    return vec4<f32>((sin(_e138) * cos(_e140)), sin(_e143), (cos(_e145) * cos(_e147)), _e150);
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

    let _e154 = model0_1;
    let _e155 = model1_1;
    let _e156 = model2_1;
    let _e157 = model3_1;
    m_1 = mat4x4<f32>(vec4<f32>(_e154.x, _e154.y, _e154.z, _e154.w), vec4<f32>(_e155.x, _e155.y, _e155.z, _e155.w), vec4<f32>(_e156.x, _e156.y, _e156.z, _e156.w), vec4<f32>(_e157.x, _e157.y, _e157.z, _e157.w));
    let _e179 = m_1;
    let _e189 = unnamed.eyeTime;
    let _e192 = m_1[3];
    let _e197 = unnamed.impostorCenter;
    eye = ((_naga_inverse_3x3_f32(mat3x3<f32>(_e179[0].xyz, _e179[1].xyz, _e179[2].xyz)) * (_e189.xyz - _e192.xyz)) - _e197.xyz);
    let _e200 = eye;
    dist = max(length(_e200), 0.0001f);
    let _e203 = eye;
    let _e204 = dist;
    d = (_e203 / vec3(_e204));
    let _e207 = d;
    flatLength = length(_e207.xz);
    let _e210 = flatLength;
    if (_e210 > 0.00001f) {
        let _e213 = d[0u];
        let _e215 = d[2u];
        local_9 = atan2(_e213, _e215);
    } else {
        local_9 = 0f;
    }
    let _e217 = local_9;
    azimuth = _e217;
    let _e218 = flatLength;
    if (_e218 > 0.00001f) {
        let _e221 = d[2u];
        let _e223 = d[0u];
        let _e226 = flatLength;
        local_10 = (vec3<f32>(_e221, 0f, -(_e223)) / vec3(_e226));
    } else {
        local_10 = vec3<f32>(1f, 0f, 0f);
    }
    let _e229 = local_10;
    right = _e229;
    let _e230 = d;
    let _e231 = right;
    up = cross(_e230, _e231);
    let _e235 = unnamed.impostorCenter[3u];
    wide = _e235;
    let _e238 = unnamed.impostorShape[0u];
    tall = _e238;
    let _e239 = tall;
    let _e240 = flatLength;
    let _e242 = wide;
    let _e244 = d[1u];
    height = ((_e239 * _e240) + (_e242 * abs(_e244)));
    let _e248 = wide;
    let _e249 = flatLength;
    let _e251 = tall;
    let _e253 = d[1u];
    depth = ((_e248 * _e249) + (_e251 * abs(_e253)));
    let _e257 = dist;
    let _e258 = dist;
    let _e259 = depth;
    let _e261 = dist;
    spread = (_e257 / max((_e258 - _e259), (0.2f * _e261)));
    let _e265 = spread;
    let _e266 = right;
    let _e268 = uv_1[0u];
    let _e272 = wide;
    let _e274 = up;
    let _e276 = uv_1[1u];
    let _e280 = height;
    at_1 = ((((_e266 * ((_e268 * 2f) - 1f)) * _e272) + ((_e274 * (1f - (_e276 * 2f))) * _e280)) * _e265);
    let _e285 = unnamed.impostorCenter;
    let _e287 = at_1;
    local_11 = (_e285.xyz + _e287);
    let _e289 = azimuth;
    let _e294 = unnamed.impostorShape[1u];
    column = (fract((_e289 / 6.2831855f)) * _e294);
    let _e298 = unnamed.impostorShape[2u];
    if (_e298 > 1f) {
        let _e301 = d[1u];
        let _e306 = unnamed.impostorShape[3u];
        let _e311 = unnamed.impostorShape[2u];
        local_12 = (clamp((asin(clamp(_e301, -1f, 1f)) / _e306), 0f, 1f) * (_e311 - 1f));
    } else {
        local_12 = 0f;
    }
    let _e314 = local_12;
    row = _e314;
    let _e315 = column;
    let _e317 = row;
    let _e321 = unnamed.impostorShape[2u];
    cell_2 = vec2<f32>(floor(_e315), min(floor(_e317), max((_e321 - 2f), 0f)));
    let _e326 = column;
    let _e327 = row;
    let _e329 = cell_2;
    part = (vec2<f32>(_e326, _e327) - _e329);
    let _e332 = part[0u];
    let _e334 = part[1u];
    upper = ((_e332 + _e334) > 1f);
    let _e337 = upper;
    if _e337 {
        let _e338 = cell_2;
        local_13 = (_e338 + vec2(1f));
    } else {
        let _e341 = cell_2;
        local_13 = _e341;
    }
    let _e342 = local_13;
    a_2 = _e342;
    let _e343 = cell_2;
    b_1 = (_e343 + vec2<f32>(1f, 0f));
    let _e345 = cell_2;
    c = (_e345 + vec2<f32>(0f, 1f));
    let _e347 = upper;
    if _e347 {
        let _e349 = part[0u];
        let _e351 = part[1u];
        let _e355 = part[1u];
        let _e358 = part[0u];
        local_14 = vec3<f32>(((_e349 + _e351) - 1f), (1f - _e355), (1f - _e358));
    } else {
        let _e362 = part[0u];
        let _e365 = part[1u];
        let _e368 = part[0u];
        let _e370 = part[1u];
        local_14 = vec3<f32>(((1f - _e362) - _e365), _e368, _e370);
    }
    let _e372 = local_14;
    weights = _e372;
    let _e373 = weights;
    let _e374 = weights;
    weights = max(((_e373 * _e374) - vec3(0.04f)), vec3(0f));
    let _e381 = weights[0u];
    let _e383 = weights[1u];
    let _e386 = weights[2u];
    let _e388 = weights;
    weights = (_e388 / vec3(((_e381 + _e383) + _e386)));
    let _e392 = weights[1u];
    let _e394 = weights[0u];
    let _e395 = (_e392 > _e394);
    phi_534_ = _e395;
    if _e395 {
        let _e397 = weights[1u];
        let _e399 = weights[2u];
        phi_534_ = (_e397 >= _e399);
    }
    let _e402 = phi_534_;
    if _e402 {
        let _e403 = a_2;
        swap = _e403;
        let _e404 = b_1;
        a_2 = _e404;
        let _e405 = swap;
        b_1 = _e405;
        let _e406 = weights;
        weights = _e406.yxz;
    } else {
        let _e409 = weights[2u];
        let _e411 = weights[0u];
        if (_e409 > _e411) {
            let _e413 = a_2;
            swap_1 = _e413;
            let _e414 = c;
            a_2 = _e414;
            let _e415 = swap_1;
            c = _e415;
            let _e416 = weights;
            weights = _e416.zyx;
        }
    }
    let _e418 = a_2;
    param_32 = _e418;
    let _e420 = weights[0u];
    param_33 = _e420;
    let _e421 = viewAt_u0028_vf2_u003b_f1_u003b((&param_32), (&param_33));
    view0_ = _e421;
    let _e422 = b_1;
    param_34 = _e422;
    let _e424 = weights[1u];
    param_35 = _e424;
    let _e425 = viewAt_u0028_vf2_u003b_f1_u003b((&param_34), (&param_35));
    view1_ = _e425;
    let _e426 = c;
    param_36 = _e426;
    let _e428 = weights[2u];
    param_37 = _e428;
    let _e429 = viewAt_u0028_vf2_u003b_f1_u003b((&param_36), (&param_37));
    view2_ = _e429;
    let _e431 = a_2[0u];
    let _e433 = b_1[0u];
    let _e435 = c[0u];
    let _e436 = vec3<f32>(_e431, _e433, _e435);
    let _e439 = unnamed.impostorShape[1u];
    let _e440 = vec3(_e439);
    let _e444 = (_e436 - (floor((_e436 / _e440)) * _e440));
    viewColumns = vec4<f32>(_e444.x, _e444.y, _e444.z, 0f);
    let _e450 = a_2[1u];
    let _e452 = b_1[1u];
    let _e454 = c[1u];
    viewRows = vec4<f32>(_e450, _e452, _e454, 0f);
    cardAutumn = vec4<f32>(1f, 1f, 1f, 1f);
    let _e458 = unnamed.impostorSeason[3u];
    if (_e458 > 0f) {
        let _e461 = m_1[3];
        param_38 = _e461.xyz;
        let _e465 = unnamed.eyeTime[3u];
        param_39 = _e465;
        let _e466 = seasonAt_u0028_vf3_u003b_f1_u003b((&param_38), (&param_39));
        season_1 = _e466;
        let _e468 = unnamed.impostorSeason;
        let _e469 = _e468.xyz;
        cardAutumn[0u] = _e469.x;
        cardAutumn[1u] = _e469.y;
        cardAutumn[2u] = _e469.z;
        let _e477 = season_1[1u];
        viewColumns[3u] = _e477;
        let _e480 = season_1[2u];
        viewRows[3u] = _e480;
        let _e484 = unnamed.impostorTile[3u];
        if (_e484 > 0f) {
            let _e487 = season_1[0u];
            if (_e487 <= 0.001f) {
                let _e491 = unnamed.impostorShape[2u];
                let _e492 = viewRows;
                let _e495 = (_e492.xyz + vec3(_e491));
                viewRows[0u] = _e495.x;
                viewRows[1u] = _e495.y;
                viewRows[2u] = _e495.z;
            } else {
                let _e503 = season_1[0u];
                let _e507 = unnamed.impostorSeason[3u];
                cardAutumn[3u] = (1f - pow((1f - _e503), _e507));
            }
        }
    }
    let _e511 = at_1;
    cardPoint = _e511;
    let _e512 = eye;
    cardEye = _e512;
    let _e513 = m_1;
    param_40 = _e513;
    let _e514 = local_11;
    param_41 = _e514;
    let _e517 = unnamed.eyeTime[3u];
    param_42 = _e517;
    let _e518 = place_u0028_mf44_u003b_vf3_u003b_f1_u003b((&param_40), (&param_41), (&param_42));
    p_1 = _e518;
    let _e520 = unnamed.lightViewProjection;
    let _e521 = p_1;
    unnamed_1.gl_Position = (_e520 * vec4<f32>(_e521.x, _e521.y, _e521.z, 1f));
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
