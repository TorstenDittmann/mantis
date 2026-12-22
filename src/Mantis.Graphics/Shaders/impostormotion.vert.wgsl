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
    @location(4) member_7: vec4<f32>,
    @location(5) member_8: vec4<f32>,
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
var<private> viewColumns: vec3<f32>;
var<private> viewRows: vec3<f32>;
var<private> cardPoint: vec3<f32>;
var<private> cardEye: vec3<f32>;
var<private> previousModel0_1: vec4<f32>;
var<private> previousModel1_1: vec4<f32>;
var<private> previousModel2_1: vec4<f32>;
var<private> previousModel3_1: vec4<f32>;
var<private> currentClip: vec4<f32>;
var<private> previousClip: vec4<f32>;
var<private> unnamed_1: gl_PerVertex = gl_PerVertex(vec4<f32>(0f, 0f, 0f, 1f), 1f, array<f32, 1>(), array<f32, 1>());
@group(1) @binding(2)
var<uniform> unnamed_2: MantisWind;
var<private> position_3: vec3<f32>;
var<private> normal_1: vec3<f32>;
var<private> color_1: vec4<f32>;
var<private> previousPosition_1: vec3<f32>;

fn mantisWindLoad_u0028_f1_u003b(speed: ptr<function, f32>) -> f32 {
    var x: f32;

    let _e105 = (*speed);
    let _e106 = (*speed);
    x = ((_e105 * _e106) / 100f);
    let _e109 = x;
    let _e111 = x;
    return ((1.3f * _e109) / (1f + (0.3f * _e111)));
}

fn mantisWindHash_u0028_vi2_u003b_u1_u003b(cell: ptr<function, vec2<i32>>, seed: ptr<function, u32>) -> f32 {
    var h: u32;

    let _e106 = (*seed);
    let _e109 = (*cell)[0u];
    let _e114 = (*cell)[1u];
    h = (((_e106 * 2654435761u) ^ (bitcast<u32>(_e109) * 2246822519u)) ^ (bitcast<u32>(_e114) * 3266489917u));
    let _e118 = h;
    let _e121 = h;
    h = (_e121 ^ (_e118 >> u32(16i)));
    let _e123 = h;
    h = (_e123 * 2146121005u);
    let _e125 = h;
    let _e128 = h;
    h = (_e128 ^ (_e125 >> u32(15i)));
    let _e130 = h;
    h = (_e130 * 2221713035u);
    let _e132 = h;
    let _e135 = h;
    h = (_e135 ^ (_e132 >> u32(16i)));
    let _e137 = h;
    return (f32((_e137 >> u32(8i))) / 16777216f);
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

    let _e118 = (*p);
    q = floor(_e118);
    let _e120 = (*p);
    let _e121 = q;
    f = (_e120 - _e121);
    let _e123 = q;
    let _e125 = (*mask);
    a = (vec2<i32>(_e123) & vec2(_e125));
    let _e128 = q;
    let _e132 = (*mask);
    b = ((vec2<i32>(_e128) + vec2(1i)) & vec2(_e132));
    let _e135 = f;
    let _e136 = f;
    let _e138 = f;
    f = ((_e135 * _e136) * (vec2(3f) - (_e138 * 2f)));
    let _e143 = a;
    param = _e143;
    let _e144 = (*seed_1);
    param_1 = _e144;
    let _e145 = mantisWindHash_u0028_vi2_u003b_u1_u003b((&param), (&param_1));
    let _e147 = b[0u];
    let _e149 = a[1u];
    param_2 = vec2<i32>(_e147, _e149);
    let _e151 = (*seed_1);
    param_3 = _e151;
    let _e152 = mantisWindHash_u0028_vi2_u003b_u1_u003b((&param_2), (&param_3));
    let _e154 = f[0u];
    let _e157 = a[0u];
    let _e159 = b[1u];
    param_4 = vec2<i32>(_e157, _e159);
    let _e161 = (*seed_1);
    param_5 = _e161;
    let _e162 = mantisWindHash_u0028_vi2_u003b_u1_u003b((&param_4), (&param_5));
    let _e163 = b;
    param_6 = _e163;
    let _e164 = (*seed_1);
    param_7 = _e164;
    let _e165 = mantisWindHash_u0028_vi2_u003b_u1_u003b((&param_6), (&param_7));
    let _e167 = f[0u];
    let _e170 = f[1u];
    return mix(mix(_e145, _e152, _e154), mix(_e162, _e165, _e167), _e170);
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

    let _e114 = (*position_1);
    let _e116 = (*frame);
    let _e120 = unnamed_2.mantisWind[(_e116 + 1i)];
    let _e123 = (*frame);
    let _e127 = unnamed_2.mantisWind[_e123][3u];
    q_1 = ((_e114.xz - _e120.xy) / vec2(_e127));
    let _e130 = (*frame);
    let _e135 = unnamed_2.mantisWind[(_e130 + 1i)][3u];
    seed_2 = u32(_e135);
    let _e137 = q_1;
    param_8 = _e137;
    param_9 = 63i;
    let _e138 = seed_2;
    param_10 = _e138;
    let _e139 = mantisWindNoise_u0028_vf2_u003b_i1_u003b_u1_u003b((&param_8), (&param_9), (&param_10));
    let _e141 = q_1;
    param_11 = ((_e141 * 2f) + vec2<f32>(17.25f, 5.75f));
    param_12 = 127i;
    let _e144 = seed_2;
    param_13 = _e144;
    let _e145 = mantisWindNoise_u0028_vf2_u003b_i1_u003b_u1_u003b((&param_11), (&param_12), (&param_13));
    n = ((0.65f * _e139) + (0.35f * _e145));
    let _e148 = n;
    return smoothstep(0.2f, 0.8f, _e148);
}

fn mantisWindFrame_u0028_f1_u003b(time: ptr<function, f32>) -> i32 {
    var phi_718_: bool;

    let _e104 = (*time);
    let _e108 = unnamed_2.mantisWind[1i][2u];
    let _e109 = (_e104 != _e108);
    phi_718_ = _e109;
    if _e109 {
        let _e110 = (*time);
        let _e114 = unnamed_2.mantisWind[44i][2u];
        phi_718_ = (_e110 == _e114);
    }
    let _e117 = phi_718_;
    return select(0i, 43i, _e117);
}

fn windAt_u0028_vf3_u003b_f1_u003b(position_2: ptr<function, vec3<f32>>, time_1: ptr<function, f32>) -> vec3<f32> {
    var frame_1: i32;
    var param_14: f32;
    var mean: vec2<f32>;
    var speed_1: f32;
    var param_15: vec3<f32>;
    var param_16: i32;

    let _e111 = (*time_1);
    param_14 = _e111;
    let _e112 = mantisWindFrame_u0028_f1_u003b((&param_14));
    frame_1 = _e112;
    let _e113 = frame_1;
    let _e116 = unnamed_2.mantisWind[_e113];
    mean = _e116.xy;
    let _e118 = mean;
    if all((_e118 == vec2<f32>(0f, 0f))) {
        return vec3<f32>(0f, 0f, 0f);
    }
    let _e121 = frame_1;
    let _e125 = unnamed_2.mantisWind[_e121][2u];
    let _e126 = (*position_2);
    param_15 = _e126;
    let _e127 = frame_1;
    param_16 = _e127;
    let _e128 = mantisWindGust_u0028_vf3_u003b_i1_u003b((&param_15), (&param_16));
    speed_1 = (1f + (_e125 * (_e128 - 0.5f)));
    let _e133 = mean[0u];
    let _e134 = speed_1;
    let _e137 = mean[1u];
    let _e138 = speed_1;
    return vec3<f32>((_e133 * _e134), 0f, (_e137 * _e138));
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
    var phi_1222_: bool;

    let _e143 = (*time_2);
    param_17 = _e143;
    let _e144 = mantisWindFrame_u0028_f1_u003b((&param_17));
    frame_2 = _e144;
    let _e146 = (*v).position;
    let _e147 = (*root);
    stem = (_e146 - _e147);
    let _e150 = (*v).position;
    at = _e150;
    let _e151 = stem;
    reach = length(_e151);
    let _e153 = frame_2;
    let _e156 = unnamed_2.mantisWind[_e153];
    mean_1 = _e156.xy;
    let _e158 = mean_1;
    if all((_e158 == vec2<f32>(0f, 0f))) {
        local = vec3<f32>(0f, 0f, 0f);
    } else {
        let _e162 = mean_1[0u];
        let _e164 = mean_1[1u];
        local = normalize(vec3<f32>(_e162, 0f, _e164));
    }
    let _e167 = local;
    along = _e167;
    let _e169 = along[2u];
    let _e172 = along[0u];
    across = vec3<f32>(-(_e169), 0f, _e172);
    let _e175 = (*root)[0u];
    let _e178 = (*root)[2u];
    phase = (6.2831855f * fract(((_e175 * 0.379f) + (_e178 * 0.617f))));
    bend = vec3<f32>(0f, 0f, 0f);
    let _e184 = (*amount)[0u];
    if (_e184 != 0f) {
        let _e186 = (*root);
        param_18 = _e186;
        let _e187 = (*time_2);
        param_19 = _e187;
        let _e188 = windAt_u0028_vf3_u003b_f1_u003b((&param_18), (&param_19));
        param_20 = length(_e188);
        let _e190 = mantisWindLoad_u0028_f1_u003b((&param_20));
        load = _e190;
        let _e191 = load;
        let _e193 = (*amount)[0u];
        let _e195 = along;
        let _e196 = (*time_2);
        let _e197 = (*rate);
        let _e199 = phase;
        let _e205 = across;
        let _e207 = (*time_2);
        let _e208 = (*rate);
        let _e211 = phase;
        bend = (((_e195 * (0.8f + (0.2f * sin(((_e196 * _e197) + _e199))))) + ((_e205 * 0.15f) * sin((((_e207 * _e208) * 0.73f) + (2f * _e211))))) * (_e191 * _e193));
    }
    let _e219 = (*amount)[3u];
    if (_e219 == 0f) {
        local_1 = 0i;
    } else {
        let _e221 = frame_2;
        let _e226 = unnamed_2.mantisWind[(_e221 + 2i)][0u];
        local_1 = i32(_e226);
    }
    let _e228 = local_1;
    contacts = _e228;
    push = vec2<f32>(0f, 0f);
    i = 0i;
    loop {
        let _e229 = i;
        let _e230 = contacts;
        if (_e229 < _e230) {
            let _e232 = frame_2;
            let _e234 = i;
            let _e238 = unnamed_2.mantisWind[((_e232 + 3i) + _e234)];
            contact = _e238;
            let _e239 = at;
            let _e241 = contact;
            away = (_e239.xz - _e241.xz);
            let _e244 = away;
            distance_ = length(_e244);
            let _e246 = distance_;
            let _e248 = contact[3u];
            if (_e246 >= _e248) {
                continue;
            }
            let _e250 = frame_2;
            let _e252 = i;
            let _e255 = i;
            let _e266 = unnamed_2.mantisWind[((_e250 + 35i) + (_e252 / 4i))][(_e255 - (i32(floor((f32(_e255) / f32(4i)))) * 4i))];
            strength = _e266;
            let _e267 = distance_;
            let _e269 = contact[3u];
            near = (1f - smoothstep(0.3f, 1f, (_e267 / _e269)));
            let _e274 = (*root)[1u];
            let _e276 = contact[1u];
            let _e280 = contact[3u];
            let _e284 = near;
            near = (_e284 * (1f - smoothstep(1f, 2f, (abs((_e274 - _e276)) / _e280))));
            let _e286 = away;
            let _e287 = distance_;
            let _e291 = near;
            let _e293 = strength;
            let _e295 = push;
            push = (_e295 + (((_e286 / vec2(max(_e287, 0.001f))) * _e291) * _e293));
            continue;
        } else {
            break;
        }
        continuing {
            let _e297 = i;
            i = (_e297 + 1i);
        }
    }
    let _e299 = push;
    pressed = length(_e299);
    let _e301 = pressed;
    if (_e301 > 1.5f) {
        let _e303 = pressed;
        let _e305 = push;
        push = (_e305 * (1.5f / _e303));
    }
    let _e308 = (*amount)[3u];
    let _e309 = push;
    let _e311 = bend;
    let _e313 = (_e311.xz + (_e309 * _e308));
    bend[0u] = _e313.x;
    bend[2u] = _e313.y;
    let _e318 = bend;
    let _e321 = reach;
    if (any((_e318 != vec3<f32>(0f, 0f, 0f))) && (_e321 > 0.0001f)) {
        let _e324 = stem;
        let _e325 = reach;
        from_ = (_e324 / vec3(_e325));
        let _e328 = stem;
        let _e329 = bend;
        to = normalize((_e328 + _e329));
        let _e332 = from_;
        let _e333 = to;
        axis = cross(_e332, _e333);
        let _e335 = (*root);
        let _e336 = to;
        let _e337 = reach;
        (*v).position = (_e335 + (_e336 * _e337));
        let _e341 = from_;
        let _e342 = to;
        turn = (1f + dot(_e341, _e342));
        let _e345 = turn;
        if (_e345 > 0.001f) {
            let _e347 = axis;
            let _e349 = (*v).normal;
            let _e351 = axis;
            let _e352 = axis;
            let _e354 = (*v).normal;
            let _e357 = turn;
            let _e362 = (*v).normal;
            (*v).normal = (_e362 + (cross(_e347, _e349) + (cross(_e351, cross(_e352, _e354)) / vec3(_e357))));
        }
    }
    let _e366 = (*amount)[1u];
    let _e367 = (_e366 != 0f);
    phi_1222_ = _e367;
    if !(_e367) {
        let _e370 = (*amount)[2u];
        phi_1222_ = (_e370 != 0f);
    }
    let _e373 = phi_1222_;
    if _e373 {
        let _e374 = at;
        param_21 = _e374;
        let _e375 = (*time_2);
        param_22 = _e375;
        let _e376 = windAt_u0028_vf3_u003b_f1_u003b((&param_21), (&param_22));
        param_23 = length(_e376);
        let _e378 = mantisWindLoad_u0028_f1_u003b((&param_23));
        load_1 = _e378;
        let _e379 = (*time_2);
        let _e380 = (*rate);
        let _e383 = phase;
        let _e385 = stem;
        wave = ((((_e379 * _e380) * 2.6f) + _e383) + dot(_e385, vec3<f32>(0.9f, 0.6f, 1.1f)));
        let _e388 = load_1;
        let _e390 = (*amount)[1u];
        let _e392 = along;
        let _e393 = wave;
        let _e398 = wave;
        let _e404 = across;
        let _e406 = wave;
        let _e413 = (*v).position;
        (*v).position = (_e413 + ((((_e392 * (0.45f + (0.35f * sin(_e393)))) + vec3<f32>(0f, (0.4f * sin((_e398 * 1.31f))), 0f)) + ((_e404 * 0.3f) * sin((_e406 * 0.83f)))) * (_e388 * _e390)));
        let _e416 = (*time_2);
        let _e417 = (*rate);
        let _e420 = stem;
        flutter = (((_e416 * _e417) * 7f) + dot(_e420, vec3<f32>(13f, 9f, 11f)));
        let _e423 = load_1;
        let _e426 = (*amount)[2u];
        let _e428 = flutter;
        let _e430 = flutter;
        let _e434 = flutter;
        let _e440 = (*v).position;
        (*v).position = (_e440 + (vec3<f32>(sin(_e428), sin(((_e430 * 1.17f) + 2f)), cos((_e434 * 0.91f))) * (min(_e423, 1f) * _e426)));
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

    let _e117 = (*m)[1];
    scale = length(_e117.xyz);
    let _e121 = (*local_2)[1u];
    let _e125 = unnamed.impostorSway[1u];
    h_1 = (max(_e121, 0f) / _e125);
    let _e127 = (*m);
    let _e128 = (*local_2);
    v_1 = Vertex((_e127 * vec4<f32>(_e128.x, _e128.y, _e128.z, 1f)).xyz, vec3<f32>(0f, 1f, 0f), vec4<f32>(1f, 1f, 1f, 1f));
    let _e138 = unnamed.impostorSway[0u];
    if (_e138 != 0f) {
        let _e140 = scale;
        let _e143 = unnamed.impostorSway[0u];
        let _e145 = h_1;
        let _e147 = h_1;
        let _e152 = unnamed.impostorSway[2u];
        let _e153 = scale;
        let _e156 = v_1;
        param_24 = _e156;
        let _e158 = (*m)[3];
        param_25 = _e158.xyz;
        param_26 = vec4<f32>((((_e140 * _e143) * _e145) * _e147), 0f, 0f, 0f);
        param_27 = (_e152 / sqrt(_e153));
        let _e160 = (*time_3);
        param_28 = _e160;
        windBend_u0028_struct_u002d_Vertex_u002d_vf3_u002d_vf3_u002d_vf41_u003b_vf3_u003b_vf4_u003b_f1_u003b_f1_u003b((&param_24), (&param_25), (&param_26), (&param_27), (&param_28));
        let _e161 = param_24;
        v_1 = _e161;
    }
    let _e163 = tint_1[3u];
    if (_e163 > 1f) {
        let _e166 = (*m)[3];
        let _e170 = unnamed.eyes[0i];
        let _e174 = tint_1[3u];
        local_3 = smoothstep(0f, 0.2f, (1f - (distance(_e166.xyz, _e170.xyz) / _e174)));
    } else {
        local_3 = 1f;
    }
    let _e178 = local_3;
    left = _e178;
    let _e180 = (*m)[3];
    let _e183 = v_1.position;
    let _e185 = (*m)[3];
    let _e188 = left;
    return (_e180.xyz + ((_e183 - _e185.xyz) * _e188));
}

fn viewAt_u0028_vf2_u003b_f1_u003b(cell_1: ptr<function, vec2<f32>>, weight: ptr<function, f32>) -> vec4<f32> {
    var a_1: f32;
    var e: f32;
    var local_4: f32;

    let _e109 = (*cell_1)[0u];
    let _e113 = unnamed.impostorShape[1u];
    a_1 = ((_e109 * 6.2831855f) / _e113);
    let _e117 = unnamed.impostorShape[2u];
    if (_e117 > 1f) {
        let _e120 = (*cell_1)[1u];
        let _e123 = unnamed.impostorShape[3u];
        let _e127 = unnamed.impostorShape[2u];
        local_4 = ((_e120 * _e123) / (_e127 - 1f));
    } else {
        local_4 = 0f;
    }
    let _e130 = local_4;
    e = _e130;
    let _e131 = a_1;
    let _e133 = e;
    let _e136 = e;
    let _e138 = a_1;
    let _e140 = e;
    let _e143 = (*weight);
    return vec4<f32>((sin(_e131) * cos(_e133)), sin(_e136), (cos(_e138) * cos(_e140)), _e143);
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
    var before: mat4x4<f32>;
    var param_38: mat4x4<f32>;
    var param_39: vec3<f32>;
    var param_40: f32;
    var phi_530_: bool;

    let _e148 = model0_1;
    let _e149 = model1_1;
    let _e150 = model2_1;
    let _e151 = model3_1;
    m_1 = mat4x4<f32>(vec4<f32>(_e148.x, _e148.y, _e148.z, _e148.w), vec4<f32>(_e149.x, _e149.y, _e149.z, _e149.w), vec4<f32>(_e150.x, _e150.y, _e150.z, _e150.w), vec4<f32>(_e151.x, _e151.y, _e151.z, _e151.w));
    let _e173 = m_1;
    let _e184 = unnamed.eyes[0i];
    let _e187 = m_1[3];
    let _e192 = unnamed.impostorCenter;
    eye = ((_naga_inverse_3x3_f32(mat3x3<f32>(_e173[0].xyz, _e173[1].xyz, _e173[2].xyz)) * (_e184.xyz - _e187.xyz)) - _e192.xyz);
    let _e195 = eye;
    dist = max(length(_e195), 0.0001f);
    let _e198 = eye;
    let _e199 = dist;
    d = (_e198 / vec3(_e199));
    let _e202 = d;
    flatLength = length(_e202.xz);
    let _e205 = flatLength;
    if (_e205 > 0.00001f) {
        let _e208 = d[0u];
        let _e210 = d[2u];
        local_5 = atan2(_e208, _e210);
    } else {
        local_5 = 0f;
    }
    let _e212 = local_5;
    azimuth = _e212;
    let _e213 = flatLength;
    if (_e213 > 0.00001f) {
        let _e216 = d[2u];
        let _e218 = d[0u];
        let _e221 = flatLength;
        local_6 = (vec3<f32>(_e216, 0f, -(_e218)) / vec3(_e221));
    } else {
        local_6 = vec3<f32>(1f, 0f, 0f);
    }
    let _e224 = local_6;
    right = _e224;
    let _e225 = d;
    let _e226 = right;
    up = cross(_e225, _e226);
    let _e230 = unnamed.impostorCenter[3u];
    wide = _e230;
    let _e233 = unnamed.impostorShape[0u];
    tall = _e233;
    let _e234 = tall;
    let _e235 = flatLength;
    let _e237 = wide;
    let _e239 = d[1u];
    height = ((_e234 * _e235) + (_e237 * abs(_e239)));
    let _e243 = wide;
    let _e244 = flatLength;
    let _e246 = tall;
    let _e248 = d[1u];
    depth = ((_e243 * _e244) + (_e246 * abs(_e248)));
    let _e252 = dist;
    let _e253 = dist;
    let _e254 = depth;
    let _e256 = dist;
    spread = (_e252 / max((_e253 - _e254), (0.2f * _e256)));
    let _e260 = spread;
    let _e261 = right;
    let _e263 = uv_1[0u];
    let _e267 = wide;
    let _e269 = up;
    let _e271 = uv_1[1u];
    let _e275 = height;
    at_1 = ((((_e261 * ((_e263 * 2f) - 1f)) * _e267) + ((_e269 * (1f - (_e271 * 2f))) * _e275)) * _e260);
    let _e280 = unnamed.impostorCenter;
    let _e282 = at_1;
    local_7 = (_e280.xyz + _e282);
    let _e284 = azimuth;
    let _e289 = unnamed.impostorShape[1u];
    column = (fract((_e284 / 6.2831855f)) * _e289);
    let _e293 = unnamed.impostorShape[2u];
    if (_e293 > 1f) {
        let _e296 = d[1u];
        let _e301 = unnamed.impostorShape[3u];
        let _e306 = unnamed.impostorShape[2u];
        local_8 = (clamp((asin(clamp(_e296, -1f, 1f)) / _e301), 0f, 1f) * (_e306 - 1f));
    } else {
        local_8 = 0f;
    }
    let _e309 = local_8;
    row = _e309;
    let _e310 = column;
    let _e312 = row;
    let _e316 = unnamed.impostorShape[2u];
    cell_2 = vec2<f32>(floor(_e310), min(floor(_e312), max((_e316 - 2f), 0f)));
    let _e321 = column;
    let _e322 = row;
    let _e324 = cell_2;
    part = (vec2<f32>(_e321, _e322) - _e324);
    let _e327 = part[0u];
    let _e329 = part[1u];
    upper = ((_e327 + _e329) > 1f);
    let _e332 = upper;
    if _e332 {
        let _e333 = cell_2;
        local_9 = (_e333 + vec2(1f));
    } else {
        let _e336 = cell_2;
        local_9 = _e336;
    }
    let _e337 = local_9;
    a_2 = _e337;
    let _e338 = cell_2;
    b_1 = (_e338 + vec2<f32>(1f, 0f));
    let _e340 = cell_2;
    c = (_e340 + vec2<f32>(0f, 1f));
    let _e342 = upper;
    if _e342 {
        let _e344 = part[0u];
        let _e346 = part[1u];
        let _e350 = part[1u];
        let _e353 = part[0u];
        local_10 = vec3<f32>(((_e344 + _e346) - 1f), (1f - _e350), (1f - _e353));
    } else {
        let _e357 = part[0u];
        let _e360 = part[1u];
        let _e363 = part[0u];
        let _e365 = part[1u];
        local_10 = vec3<f32>(((1f - _e357) - _e360), _e363, _e365);
    }
    let _e367 = local_10;
    weights = _e367;
    let _e368 = weights;
    let _e369 = weights;
    weights = max(((_e368 * _e369) - vec3(0.04f)), vec3(0f));
    let _e376 = weights[0u];
    let _e378 = weights[1u];
    let _e381 = weights[2u];
    let _e383 = weights;
    weights = (_e383 / vec3(((_e376 + _e378) + _e381)));
    let _e387 = weights[1u];
    let _e389 = weights[0u];
    let _e390 = (_e387 > _e389);
    phi_530_ = _e390;
    if _e390 {
        let _e392 = weights[1u];
        let _e394 = weights[2u];
        phi_530_ = (_e392 >= _e394);
    }
    let _e397 = phi_530_;
    if _e397 {
        let _e398 = a_2;
        swap = _e398;
        let _e399 = b_1;
        a_2 = _e399;
        let _e400 = swap;
        b_1 = _e400;
        let _e401 = weights;
        weights = _e401.yxz;
    } else {
        let _e404 = weights[2u];
        let _e406 = weights[0u];
        if (_e404 > _e406) {
            let _e408 = a_2;
            swap_1 = _e408;
            let _e409 = c;
            a_2 = _e409;
            let _e410 = swap_1;
            c = _e410;
            let _e411 = weights;
            weights = _e411.zyx;
        }
    }
    let _e413 = a_2;
    param_29 = _e413;
    let _e415 = weights[0u];
    param_30 = _e415;
    let _e416 = viewAt_u0028_vf2_u003b_f1_u003b((&param_29), (&param_30));
    view0_ = _e416;
    let _e417 = b_1;
    param_31 = _e417;
    let _e419 = weights[1u];
    param_32 = _e419;
    let _e420 = viewAt_u0028_vf2_u003b_f1_u003b((&param_31), (&param_32));
    view1_ = _e420;
    let _e421 = c;
    param_33 = _e421;
    let _e423 = weights[2u];
    param_34 = _e423;
    let _e424 = viewAt_u0028_vf2_u003b_f1_u003b((&param_33), (&param_34));
    view2_ = _e424;
    let _e426 = a_2[0u];
    let _e428 = b_1[0u];
    let _e430 = c[0u];
    let _e431 = vec3<f32>(_e426, _e428, _e430);
    let _e434 = unnamed.impostorShape[1u];
    let _e435 = vec3(_e434);
    viewColumns = (_e431 - (floor((_e431 / _e435)) * _e435));
    let _e441 = a_2[1u];
    let _e443 = b_1[1u];
    let _e445 = c[1u];
    viewRows = vec3<f32>(_e441, _e443, _e445);
    let _e447 = at_1;
    cardPoint = _e447;
    let _e448 = eye;
    cardEye = _e448;
    let _e449 = m_1;
    param_35 = _e449;
    let _e450 = local_7;
    param_36 = _e450;
    let _e453 = unnamed.jitterTime[2u];
    param_37 = _e453;
    let _e454 = place_u0028_mf44_u003b_vf3_u003b_f1_u003b((&param_35), (&param_36), (&param_37));
    p_1 = _e454;
    let _e455 = previousModel0_1;
    let _e456 = previousModel1_1;
    let _e457 = previousModel2_1;
    let _e458 = previousModel3_1;
    before = mat4x4<f32>(vec4<f32>(_e455.x, _e455.y, _e455.z, _e455.w), vec4<f32>(_e456.x, _e456.y, _e456.z, _e456.w), vec4<f32>(_e457.x, _e457.y, _e457.z, _e457.w), vec4<f32>(_e458.x, _e458.y, _e458.z, _e458.w));
    let _e481 = unnamed.viewProjection;
    let _e482 = p_1;
    currentClip = (_e481 * vec4<f32>(_e482.x, _e482.y, _e482.z, 1f));
    let _e489 = unnamed.previousViewProjection;
    let _e490 = before;
    param_38 = _e490;
    let _e491 = local_7;
    param_39 = _e491;
    let _e494 = unnamed.jitterTime[3u];
    param_40 = _e494;
    let _e495 = place_u0028_mf44_u003b_vf3_u003b_f1_u003b((&param_38), (&param_39), (&param_40));
    previousClip = (_e489 * vec4<f32>(_e495.x, _e495.y, _e495.z, 1f));
    let _e501 = currentClip;
    unnamed_1.gl_Position = _e501;
    let _e504 = unnamed.jitterTime;
    let _e507 = currentClip[3u];
    let _e510 = unnamed_1.gl_Position;
    let _e512 = (_e510.xy + (_e504.xy * _e507));
    unnamed_1.gl_Position[0u] = _e512.x;
    unnamed_1.gl_Position[1u] = _e512.y;
    let _e521 = unnamed.material[2u];
    if (_e521 > 0f) {
        let _e524 = unnamed.rasterProjection;
        let _e525 = p_1;
        unnamed_1.gl_Position = (_e524 * vec4<f32>(_e525.x, _e525.y, _e525.z, 1f));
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
    let _e39 = view0_;
    let _e40 = view1_;
    let _e41 = view2_;
    let _e42 = viewColumns;
    let _e43 = viewRows;
    let _e44 = cardPoint;
    let _e45 = cardEye;
    let _e46 = currentClip;
    let _e47 = previousClip;
    let _e48 = unnamed_1.gl_Position;
    return VertexOutput(_e39, _e40, _e41, _e42, _e43, _e44, _e45, _e46, _e47, _e48);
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
