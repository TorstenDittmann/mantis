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
    @location(0) @interpolate(flat) member_7: vec3<f32>,
    @location(1) member_8: vec3<f32>,
    @location(2) member_9: vec3<f32>,
    @location(3) @interpolate(flat) member_10: vec4<f32>,
    @location(4) @interpolate(flat) member_11: vec4<f32>,
    @location(5) @interpolate(flat) member_12: vec4<f32>,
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

    let _e102 = (*speed);
    let _e103 = (*speed);
    x = ((_e102 * _e103) / 100f);
    let _e106 = x;
    let _e108 = x;
    return ((1.3f * _e106) / (1f + (0.3f * _e108)));
}

fn mantisWindHash_u0028_vi2_u003b_u1_u003b(cell: ptr<function, vec2<i32>>, seed: ptr<function, u32>) -> f32 {
    var h: u32;

    let _e103 = (*seed);
    let _e106 = (*cell)[0u];
    let _e111 = (*cell)[1u];
    h = (((_e103 * 2654435761u) ^ (bitcast<u32>(_e106) * 2246822519u)) ^ (bitcast<u32>(_e111) * 3266489917u));
    let _e115 = h;
    let _e118 = h;
    h = (_e118 ^ (_e115 >> u32(16i)));
    let _e120 = h;
    h = (_e120 * 2146121005u);
    let _e122 = h;
    let _e125 = h;
    h = (_e125 ^ (_e122 >> u32(15i)));
    let _e127 = h;
    h = (_e127 * 2221713035u);
    let _e129 = h;
    let _e132 = h;
    h = (_e132 ^ (_e129 >> u32(16i)));
    let _e134 = h;
    return (f32((_e134 >> u32(8i))) / 16777216f);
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

    let _e115 = (*p);
    q = floor(_e115);
    let _e117 = (*p);
    let _e118 = q;
    f = (_e117 - _e118);
    let _e120 = q;
    let _e122 = (*mask);
    a = (vec2<i32>(_e120) & vec2(_e122));
    let _e125 = q;
    let _e129 = (*mask);
    b = ((vec2<i32>(_e125) + vec2(1i)) & vec2(_e129));
    let _e132 = f;
    let _e133 = f;
    let _e135 = f;
    f = ((_e132 * _e133) * (vec2(3f) - (_e135 * 2f)));
    let _e140 = a;
    param = _e140;
    let _e141 = (*seed_1);
    param_1 = _e141;
    let _e142 = mantisWindHash_u0028_vi2_u003b_u1_u003b((&param), (&param_1));
    let _e144 = b[0u];
    let _e146 = a[1u];
    param_2 = vec2<i32>(_e144, _e146);
    let _e148 = (*seed_1);
    param_3 = _e148;
    let _e149 = mantisWindHash_u0028_vi2_u003b_u1_u003b((&param_2), (&param_3));
    let _e151 = f[0u];
    let _e154 = a[0u];
    let _e156 = b[1u];
    param_4 = vec2<i32>(_e154, _e156);
    let _e158 = (*seed_1);
    param_5 = _e158;
    let _e159 = mantisWindHash_u0028_vi2_u003b_u1_u003b((&param_4), (&param_5));
    let _e160 = b;
    param_6 = _e160;
    let _e161 = (*seed_1);
    param_7 = _e161;
    let _e162 = mantisWindHash_u0028_vi2_u003b_u1_u003b((&param_6), (&param_7));
    let _e164 = f[0u];
    let _e167 = f[1u];
    return mix(mix(_e142, _e149, _e151), mix(_e159, _e162, _e164), _e167);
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

    let _e111 = (*position_1);
    let _e113 = (*frame);
    let _e117 = unnamed_2.mantisWind[(_e113 + 1i)];
    let _e120 = (*frame);
    let _e124 = unnamed_2.mantisWind[_e120][3u];
    q_1 = ((_e111.xz - _e117.xy) / vec2(_e124));
    let _e127 = (*frame);
    let _e132 = unnamed_2.mantisWind[(_e127 + 1i)][3u];
    seed_2 = u32(_e132);
    let _e134 = q_1;
    param_8 = _e134;
    param_9 = 63i;
    let _e135 = seed_2;
    param_10 = _e135;
    let _e136 = mantisWindNoise_u0028_vf2_u003b_i1_u003b_u1_u003b((&param_8), (&param_9), (&param_10));
    let _e138 = q_1;
    param_11 = ((_e138 * 2f) + vec2<f32>(17.25f, 5.75f));
    param_12 = 127i;
    let _e141 = seed_2;
    param_13 = _e141;
    let _e142 = mantisWindNoise_u0028_vf2_u003b_i1_u003b_u1_u003b((&param_11), (&param_12), (&param_13));
    n = ((0.65f * _e136) + (0.35f * _e142));
    let _e145 = n;
    return smoothstep(0.2f, 0.8f, _e145);
}

fn mantisWindFrame_u0028_f1_u003b(time: ptr<function, f32>) -> i32 {
    var phi_684_: bool;

    let _e101 = (*time);
    let _e105 = unnamed_2.mantisWind[1i][2u];
    let _e106 = (_e101 != _e105);
    phi_684_ = _e106;
    if _e106 {
        let _e107 = (*time);
        let _e111 = unnamed_2.mantisWind[44i][2u];
        phi_684_ = (_e107 == _e111);
    }
    let _e114 = phi_684_;
    return select(0i, 43i, _e114);
}

fn windAt_u0028_vf3_u003b_f1_u003b(position_2: ptr<function, vec3<f32>>, time_1: ptr<function, f32>) -> vec3<f32> {
    var frame_1: i32;
    var param_14: f32;
    var mean: vec2<f32>;
    var speed_1: f32;
    var param_15: vec3<f32>;
    var param_16: i32;

    let _e108 = (*time_1);
    param_14 = _e108;
    let _e109 = mantisWindFrame_u0028_f1_u003b((&param_14));
    frame_1 = _e109;
    let _e110 = frame_1;
    let _e113 = unnamed_2.mantisWind[_e110];
    mean = _e113.xy;
    let _e115 = mean;
    if all((_e115 == vec2<f32>(0f, 0f))) {
        return vec3<f32>(0f, 0f, 0f);
    }
    let _e118 = frame_1;
    let _e122 = unnamed_2.mantisWind[_e118][2u];
    let _e123 = (*position_2);
    param_15 = _e123;
    let _e124 = frame_1;
    param_16 = _e124;
    let _e125 = mantisWindGust_u0028_vf3_u003b_i1_u003b((&param_15), (&param_16));
    speed_1 = (1f + (_e122 * (_e125 - 0.5f)));
    let _e130 = mean[0u];
    let _e131 = speed_1;
    let _e134 = mean[1u];
    let _e135 = speed_1;
    return vec3<f32>((_e130 * _e131), 0f, (_e134 * _e135));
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
    var phi_1188_: bool;

    let _e140 = (*time_2);
    param_17 = _e140;
    let _e141 = mantisWindFrame_u0028_f1_u003b((&param_17));
    frame_2 = _e141;
    let _e143 = (*v).position;
    let _e144 = (*root);
    stem = (_e143 - _e144);
    let _e147 = (*v).position;
    at = _e147;
    let _e148 = stem;
    reach = length(_e148);
    let _e150 = frame_2;
    let _e153 = unnamed_2.mantisWind[_e150];
    mean_1 = _e153.xy;
    let _e155 = mean_1;
    if all((_e155 == vec2<f32>(0f, 0f))) {
        local = vec3<f32>(0f, 0f, 0f);
    } else {
        let _e159 = mean_1[0u];
        let _e161 = mean_1[1u];
        local = normalize(vec3<f32>(_e159, 0f, _e161));
    }
    let _e164 = local;
    along = _e164;
    let _e166 = along[2u];
    let _e169 = along[0u];
    across = vec3<f32>(-(_e166), 0f, _e169);
    let _e172 = (*root)[0u];
    let _e175 = (*root)[2u];
    phase = (6.2831855f * fract(((_e172 * 0.379f) + (_e175 * 0.617f))));
    bend = vec3<f32>(0f, 0f, 0f);
    let _e181 = (*amount)[0u];
    if (_e181 != 0f) {
        let _e183 = (*root);
        param_18 = _e183;
        let _e184 = (*time_2);
        param_19 = _e184;
        let _e185 = windAt_u0028_vf3_u003b_f1_u003b((&param_18), (&param_19));
        param_20 = length(_e185);
        let _e187 = mantisWindLoad_u0028_f1_u003b((&param_20));
        load = _e187;
        let _e188 = load;
        let _e190 = (*amount)[0u];
        let _e192 = along;
        let _e193 = (*time_2);
        let _e194 = (*rate);
        let _e196 = phase;
        let _e202 = across;
        let _e204 = (*time_2);
        let _e205 = (*rate);
        let _e208 = phase;
        bend = (((_e192 * (0.8f + (0.2f * sin(((_e193 * _e194) + _e196))))) + ((_e202 * 0.15f) * sin((((_e204 * _e205) * 0.73f) + (2f * _e208))))) * (_e188 * _e190));
    }
    let _e216 = (*amount)[3u];
    if (_e216 == 0f) {
        local_1 = 0i;
    } else {
        let _e218 = frame_2;
        let _e223 = unnamed_2.mantisWind[(_e218 + 2i)][0u];
        local_1 = i32(_e223);
    }
    let _e225 = local_1;
    contacts = _e225;
    push = vec2<f32>(0f, 0f);
    i = 0i;
    loop {
        let _e226 = i;
        let _e227 = contacts;
        if (_e226 < _e227) {
            let _e229 = frame_2;
            let _e231 = i;
            let _e235 = unnamed_2.mantisWind[((_e229 + 3i) + _e231)];
            contact = _e235;
            let _e236 = at;
            let _e238 = contact;
            away = (_e236.xz - _e238.xz);
            let _e241 = away;
            distance_ = length(_e241);
            let _e243 = distance_;
            let _e245 = contact[3u];
            if (_e243 >= _e245) {
                continue;
            }
            let _e247 = frame_2;
            let _e249 = i;
            let _e252 = i;
            let _e263 = unnamed_2.mantisWind[((_e247 + 35i) + (_e249 / 4i))][(_e252 - (i32(floor((f32(_e252) / f32(4i)))) * 4i))];
            strength = _e263;
            let _e264 = distance_;
            let _e266 = contact[3u];
            near = (1f - smoothstep(0.3f, 1f, (_e264 / _e266)));
            let _e271 = (*root)[1u];
            let _e273 = contact[1u];
            let _e277 = contact[3u];
            let _e281 = near;
            near = (_e281 * (1f - smoothstep(1f, 2f, (abs((_e271 - _e273)) / _e277))));
            let _e283 = away;
            let _e284 = distance_;
            let _e288 = near;
            let _e290 = strength;
            let _e292 = push;
            push = (_e292 + (((_e283 / vec2(max(_e284, 0.001f))) * _e288) * _e290));
            continue;
        } else {
            break;
        }
        continuing {
            let _e294 = i;
            i = (_e294 + 1i);
        }
    }
    let _e296 = push;
    pressed = length(_e296);
    let _e298 = pressed;
    if (_e298 > 1.5f) {
        let _e300 = pressed;
        let _e302 = push;
        push = (_e302 * (1.5f / _e300));
    }
    let _e305 = (*amount)[3u];
    let _e306 = push;
    let _e308 = bend;
    let _e310 = (_e308.xz + (_e306 * _e305));
    bend[0u] = _e310.x;
    bend[2u] = _e310.y;
    let _e315 = bend;
    let _e318 = reach;
    if (any((_e315 != vec3<f32>(0f, 0f, 0f))) && (_e318 > 0.0001f)) {
        let _e321 = stem;
        let _e322 = reach;
        from_ = (_e321 / vec3(_e322));
        let _e325 = stem;
        let _e326 = bend;
        to = normalize((_e325 + _e326));
        let _e329 = from_;
        let _e330 = to;
        axis = cross(_e329, _e330);
        let _e332 = (*root);
        let _e333 = to;
        let _e334 = reach;
        (*v).position = (_e332 + (_e333 * _e334));
        let _e338 = from_;
        let _e339 = to;
        turn = (1f + dot(_e338, _e339));
        let _e342 = turn;
        if (_e342 > 0.001f) {
            let _e344 = axis;
            let _e346 = (*v).normal;
            let _e348 = axis;
            let _e349 = axis;
            let _e351 = (*v).normal;
            let _e354 = turn;
            let _e359 = (*v).normal;
            (*v).normal = (_e359 + (cross(_e344, _e346) + (cross(_e348, cross(_e349, _e351)) / vec3(_e354))));
        }
    }
    let _e363 = (*amount)[1u];
    let _e364 = (_e363 != 0f);
    phi_1188_ = _e364;
    if !(_e364) {
        let _e367 = (*amount)[2u];
        phi_1188_ = (_e367 != 0f);
    }
    let _e370 = phi_1188_;
    if _e370 {
        let _e371 = at;
        param_21 = _e371;
        let _e372 = (*time_2);
        param_22 = _e372;
        let _e373 = windAt_u0028_vf3_u003b_f1_u003b((&param_21), (&param_22));
        param_23 = length(_e373);
        let _e375 = mantisWindLoad_u0028_f1_u003b((&param_23));
        load_1 = _e375;
        let _e376 = (*time_2);
        let _e377 = (*rate);
        let _e380 = phase;
        let _e382 = stem;
        wave = ((((_e376 * _e377) * 2.6f) + _e380) + dot(_e382, vec3<f32>(0.9f, 0.6f, 1.1f)));
        let _e385 = load_1;
        let _e387 = (*amount)[1u];
        let _e389 = along;
        let _e390 = wave;
        let _e395 = wave;
        let _e401 = across;
        let _e403 = wave;
        let _e410 = (*v).position;
        (*v).position = (_e410 + ((((_e389 * (0.45f + (0.35f * sin(_e390)))) + vec3<f32>(0f, (0.4f * sin((_e395 * 1.31f))), 0f)) + ((_e401 * 0.3f) * sin((_e403 * 0.83f)))) * (_e385 * _e387)));
        let _e413 = (*time_2);
        let _e414 = (*rate);
        let _e417 = stem;
        flutter = (((_e413 * _e414) * 7f) + dot(_e417, vec3<f32>(13f, 9f, 11f)));
        let _e420 = load_1;
        let _e423 = (*amount)[2u];
        let _e425 = flutter;
        let _e427 = flutter;
        let _e431 = flutter;
        let _e437 = (*v).position;
        (*v).position = (_e437 + (vec3<f32>(sin(_e425), sin(((_e427 * 1.17f) + 2f)), cos((_e431 * 0.91f))) * (min(_e420, 1f) * _e423)));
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

    let _e114 = (*m)[1];
    scale = length(_e114.xyz);
    let _e118 = (*local_2)[1u];
    let _e122 = unnamed.impostorSway[1u];
    h_1 = (max(_e118, 0f) / _e122);
    let _e124 = (*m);
    let _e125 = (*local_2);
    v_1 = Vertex((_e124 * vec4<f32>(_e125.x, _e125.y, _e125.z, 1f)).xyz, vec3<f32>(0f, 1f, 0f), vec4<f32>(1f, 1f, 1f, 1f));
    let _e135 = unnamed.impostorSway[0u];
    if (_e135 != 0f) {
        let _e137 = scale;
        let _e140 = unnamed.impostorSway[0u];
        let _e142 = h_1;
        let _e144 = h_1;
        let _e149 = unnamed.impostorSway[2u];
        let _e150 = scale;
        let _e153 = v_1;
        param_24 = _e153;
        let _e155 = (*m)[3];
        param_25 = _e155.xyz;
        param_26 = vec4<f32>((((_e137 * _e140) * _e142) * _e144), 0f, 0f, 0f);
        param_27 = (_e149 / sqrt(_e150));
        let _e157 = (*time_3);
        param_28 = _e157;
        windBend_u0028_struct_u002d_Vertex_u002d_vf3_u002d_vf3_u002d_vf41_u003b_vf3_u003b_vf4_u003b_f1_u003b_f1_u003b((&param_24), (&param_25), (&param_26), (&param_27), (&param_28));
        let _e158 = param_24;
        v_1 = _e158;
    }
    let _e160 = tint_1[3u];
    if (_e160 > 1f) {
        let _e163 = (*m)[3];
        let _e166 = unnamed.eyeTime;
        let _e170 = tint_1[3u];
        local_3 = smoothstep(0f, 0.2f, (1f - (distance(_e163.xyz, _e166.xyz) / _e170)));
    } else {
        local_3 = 1f;
    }
    let _e174 = local_3;
    left = _e174;
    let _e176 = (*m)[3];
    let _e179 = v_1.position;
    let _e181 = (*m)[3];
    let _e184 = left;
    return (_e176.xyz + ((_e179 - _e181.xyz) * _e184));
}

fn viewAt_u0028_vf2_u003b_f1_u003b(cell_1: ptr<function, vec2<f32>>, weight: ptr<function, f32>) -> vec4<f32> {
    var a_1: f32;
    var e: f32;
    var local_4: f32;

    let _e106 = (*cell_1)[0u];
    let _e110 = unnamed.impostorShape[1u];
    a_1 = ((_e106 * 6.2831855f) / _e110);
    let _e114 = unnamed.impostorShape[2u];
    if (_e114 > 1f) {
        let _e117 = (*cell_1)[1u];
        let _e120 = unnamed.impostorShape[3u];
        let _e124 = unnamed.impostorShape[2u];
        local_4 = ((_e117 * _e120) / (_e124 - 1f));
    } else {
        local_4 = 0f;
    }
    let _e127 = local_4;
    e = _e127;
    let _e128 = a_1;
    let _e130 = e;
    let _e133 = e;
    let _e135 = a_1;
    let _e137 = e;
    let _e140 = (*weight);
    return vec4<f32>((sin(_e128) * cos(_e130)), sin(_e133), (cos(_e135) * cos(_e137)), _e140);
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

    let _e141 = model0_1;
    let _e142 = model1_1;
    let _e143 = model2_1;
    let _e144 = model3_1;
    m_1 = mat4x4<f32>(vec4<f32>(_e141.x, _e141.y, _e141.z, _e141.w), vec4<f32>(_e142.x, _e142.y, _e142.z, _e142.w), vec4<f32>(_e143.x, _e143.y, _e143.z, _e143.w), vec4<f32>(_e144.x, _e144.y, _e144.z, _e144.w));
    let _e166 = m_1;
    let _e176 = unnamed.eyeTime;
    let _e179 = m_1[3];
    let _e184 = unnamed.impostorCenter;
    eye = ((_naga_inverse_3x3_f32(mat3x3<f32>(_e166[0].xyz, _e166[1].xyz, _e166[2].xyz)) * (_e176.xyz - _e179.xyz)) - _e184.xyz);
    let _e187 = eye;
    dist = max(length(_e187), 0.0001f);
    let _e190 = eye;
    let _e191 = dist;
    d = (_e190 / vec3(_e191));
    let _e194 = d;
    flatLength = length(_e194.xz);
    let _e197 = flatLength;
    if (_e197 > 0.00001f) {
        let _e200 = d[0u];
        let _e202 = d[2u];
        local_5 = atan2(_e200, _e202);
    } else {
        local_5 = 0f;
    }
    let _e204 = local_5;
    azimuth = _e204;
    let _e205 = flatLength;
    if (_e205 > 0.00001f) {
        let _e208 = d[2u];
        let _e210 = d[0u];
        let _e213 = flatLength;
        local_6 = (vec3<f32>(_e208, 0f, -(_e210)) / vec3(_e213));
    } else {
        local_6 = vec3<f32>(1f, 0f, 0f);
    }
    let _e216 = local_6;
    right = _e216;
    let _e217 = d;
    let _e218 = right;
    up = cross(_e217, _e218);
    let _e222 = unnamed.impostorCenter[3u];
    wide = _e222;
    let _e225 = unnamed.impostorShape[0u];
    tall = _e225;
    let _e226 = tall;
    let _e227 = flatLength;
    let _e229 = wide;
    let _e231 = d[1u];
    height = ((_e226 * _e227) + (_e229 * abs(_e231)));
    let _e235 = wide;
    let _e236 = flatLength;
    let _e238 = tall;
    let _e240 = d[1u];
    depth = ((_e235 * _e236) + (_e238 * abs(_e240)));
    let _e244 = dist;
    let _e245 = dist;
    let _e246 = depth;
    let _e248 = dist;
    spread = (_e244 / max((_e245 - _e246), (0.2f * _e248)));
    let _e252 = spread;
    let _e253 = right;
    let _e255 = uv_1[0u];
    let _e259 = wide;
    let _e261 = up;
    let _e263 = uv_1[1u];
    let _e267 = height;
    at_1 = ((((_e253 * ((_e255 * 2f) - 1f)) * _e259) + ((_e261 * (1f - (_e263 * 2f))) * _e267)) * _e252);
    let _e272 = unnamed.impostorCenter;
    let _e274 = at_1;
    local_7 = (_e272.xyz + _e274);
    let _e276 = azimuth;
    let _e281 = unnamed.impostorShape[1u];
    column = (fract((_e276 / 6.2831855f)) * _e281);
    let _e285 = unnamed.impostorShape[2u];
    if (_e285 > 1f) {
        let _e288 = d[1u];
        let _e293 = unnamed.impostorShape[3u];
        let _e298 = unnamed.impostorShape[2u];
        local_8 = (clamp((asin(clamp(_e288, -1f, 1f)) / _e293), 0f, 1f) * (_e298 - 1f));
    } else {
        local_8 = 0f;
    }
    let _e301 = local_8;
    row = _e301;
    let _e302 = column;
    let _e304 = row;
    let _e308 = unnamed.impostorShape[2u];
    cell_2 = vec2<f32>(floor(_e302), min(floor(_e304), max((_e308 - 2f), 0f)));
    let _e313 = column;
    let _e314 = row;
    let _e316 = cell_2;
    part = (vec2<f32>(_e313, _e314) - _e316);
    let _e319 = part[0u];
    let _e321 = part[1u];
    upper = ((_e319 + _e321) > 1f);
    let _e324 = upper;
    if _e324 {
        let _e325 = cell_2;
        local_9 = (_e325 + vec2(1f));
    } else {
        let _e328 = cell_2;
        local_9 = _e328;
    }
    let _e329 = local_9;
    a_2 = _e329;
    let _e330 = cell_2;
    b_1 = (_e330 + vec2<f32>(1f, 0f));
    let _e332 = cell_2;
    c = (_e332 + vec2<f32>(0f, 1f));
    let _e334 = upper;
    if _e334 {
        let _e336 = part[0u];
        let _e338 = part[1u];
        let _e342 = part[1u];
        let _e345 = part[0u];
        local_10 = vec3<f32>(((_e336 + _e338) - 1f), (1f - _e342), (1f - _e345));
    } else {
        let _e349 = part[0u];
        let _e352 = part[1u];
        let _e355 = part[0u];
        let _e357 = part[1u];
        local_10 = vec3<f32>(((1f - _e349) - _e352), _e355, _e357);
    }
    let _e359 = local_10;
    weights = _e359;
    let _e360 = weights;
    let _e361 = weights;
    weights = max(((_e360 * _e361) - vec3(0.04f)), vec3(0f));
    let _e368 = weights[0u];
    let _e370 = weights[1u];
    let _e373 = weights[2u];
    let _e375 = weights;
    weights = (_e375 / vec3(((_e368 + _e370) + _e373)));
    let _e379 = weights[1u];
    let _e381 = weights[0u];
    let _e382 = (_e379 > _e381);
    phi_529_ = _e382;
    if _e382 {
        let _e384 = weights[1u];
        let _e386 = weights[2u];
        phi_529_ = (_e384 >= _e386);
    }
    let _e389 = phi_529_;
    if _e389 {
        let _e390 = a_2;
        swap = _e390;
        let _e391 = b_1;
        a_2 = _e391;
        let _e392 = swap;
        b_1 = _e392;
        let _e393 = weights;
        weights = _e393.yxz;
    } else {
        let _e396 = weights[2u];
        let _e398 = weights[0u];
        if (_e396 > _e398) {
            let _e400 = a_2;
            swap_1 = _e400;
            let _e401 = c;
            a_2 = _e401;
            let _e402 = swap_1;
            c = _e402;
            let _e403 = weights;
            weights = _e403.zyx;
        }
    }
    let _e405 = a_2;
    param_29 = _e405;
    let _e407 = weights[0u];
    param_30 = _e407;
    let _e408 = viewAt_u0028_vf2_u003b_f1_u003b((&param_29), (&param_30));
    view0_ = _e408;
    let _e409 = b_1;
    param_31 = _e409;
    let _e411 = weights[1u];
    param_32 = _e411;
    let _e412 = viewAt_u0028_vf2_u003b_f1_u003b((&param_31), (&param_32));
    view1_ = _e412;
    let _e413 = c;
    param_33 = _e413;
    let _e415 = weights[2u];
    param_34 = _e415;
    let _e416 = viewAt_u0028_vf2_u003b_f1_u003b((&param_33), (&param_34));
    view2_ = _e416;
    let _e418 = a_2[0u];
    let _e420 = b_1[0u];
    let _e422 = c[0u];
    let _e423 = vec3<f32>(_e418, _e420, _e422);
    let _e426 = unnamed.impostorShape[1u];
    let _e427 = vec3(_e426);
    viewColumns = (_e423 - (floor((_e423 / _e427)) * _e427));
    let _e433 = a_2[1u];
    let _e435 = b_1[1u];
    let _e437 = c[1u];
    viewRows = vec3<f32>(_e433, _e435, _e437);
    let _e439 = at_1;
    cardPoint = _e439;
    let _e440 = eye;
    cardEye = _e440;
    let _e441 = m_1;
    param_35 = _e441;
    let _e442 = local_7;
    param_36 = _e442;
    let _e445 = unnamed.eyeTime[3u];
    param_37 = _e445;
    let _e446 = place_u0028_mf44_u003b_vf3_u003b_f1_u003b((&param_35), (&param_36), (&param_37));
    p_1 = _e446;
    let _e447 = tint_1;
    instanceTint = _e447.xyz;
    let _e449 = p_1;
    cardWorld = _e449;
    let _e450 = p_1;
    let _e451 = m_1;
    let _e452 = local_7;
    swayed = (_e450 - (_e451 * vec4<f32>(_e452.x, _e452.y, _e452.z, 1f)).xyz);
    let _e461 = m_1[0];
    let _e462 = _e461.xyz;
    let _e465 = m_1[3][0u];
    turn0_ = vec4<f32>(_e462.x, _e462.y, _e462.z, _e465);
    let _e471 = m_1[1];
    let _e472 = _e471.xyz;
    let _e475 = m_1[3][1u];
    turn1_ = vec4<f32>(_e472.x, _e472.y, _e472.z, _e475);
    let _e481 = m_1[2];
    let _e482 = _e481.xyz;
    let _e485 = m_1[3][2u];
    turn2_ = vec4<f32>(_e482.x, _e482.y, _e482.z, _e485);
    let _e491 = unnamed.viewProjection;
    let _e492 = p_1;
    unnamed_1.gl_Position = (_e491 * vec4<f32>(_e492.x, _e492.y, _e492.z, 1f));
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
    let _e33 = view0_;
    let _e34 = view1_;
    let _e35 = view2_;
    let _e36 = viewColumns;
    let _e37 = viewRows;
    let _e38 = cardPoint;
    let _e39 = cardEye;
    let _e40 = instanceTint;
    let _e41 = cardWorld;
    let _e42 = swayed;
    let _e43 = turn0_;
    let _e44 = turn1_;
    let _e45 = turn2_;
    let _e46 = unnamed_1.gl_Position;
    return VertexOutput(_e33, _e34, _e35, _e36, _e37, _e38, _e39, _e40, _e41, _e42, _e43, _e44, _e45, _e46);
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
