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

    let _e113 = (*speed);
    let _e114 = (*speed);
    x = ((_e113 * _e114) / 100f);
    let _e117 = x;
    let _e119 = x;
    return ((1.3f * _e117) / (1f + (0.3f * _e119)));
}

fn mantisWindHash_u0028_vi2_u003b_u1_u003b(cell: ptr<function, vec2<i32>>, seed: ptr<function, u32>) -> f32 {
    var h: u32;

    let _e114 = (*seed);
    let _e117 = (*cell)[0u];
    let _e122 = (*cell)[1u];
    h = (((_e114 * 2654435761u) ^ (bitcast<u32>(_e117) * 2246822519u)) ^ (bitcast<u32>(_e122) * 3266489917u));
    let _e126 = h;
    let _e129 = h;
    h = (_e129 ^ (_e126 >> u32(16i)));
    let _e131 = h;
    h = (_e131 * 2146121005u);
    let _e133 = h;
    let _e136 = h;
    h = (_e136 ^ (_e133 >> u32(15i)));
    let _e138 = h;
    h = (_e138 * 2221713035u);
    let _e140 = h;
    let _e143 = h;
    h = (_e143 ^ (_e140 >> u32(16i)));
    let _e145 = h;
    return (f32((_e145 >> u32(8i))) / 16777216f);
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

    let _e126 = (*p);
    q = floor(_e126);
    let _e128 = (*p);
    let _e129 = q;
    f = (_e128 - _e129);
    let _e131 = q;
    let _e133 = (*mask);
    a = (vec2<i32>(_e131) & vec2(_e133));
    let _e136 = q;
    let _e140 = (*mask);
    b = ((vec2<i32>(_e136) + vec2(1i)) & vec2(_e140));
    let _e143 = f;
    let _e144 = f;
    let _e146 = f;
    f = ((_e143 * _e144) * (vec2(3f) - (_e146 * 2f)));
    let _e151 = a;
    param = _e151;
    let _e152 = (*seed_1);
    param_1 = _e152;
    let _e153 = mantisWindHash_u0028_vi2_u003b_u1_u003b((&param), (&param_1));
    let _e155 = b[0u];
    let _e157 = a[1u];
    param_2 = vec2<i32>(_e155, _e157);
    let _e159 = (*seed_1);
    param_3 = _e159;
    let _e160 = mantisWindHash_u0028_vi2_u003b_u1_u003b((&param_2), (&param_3));
    let _e162 = f[0u];
    let _e165 = a[0u];
    let _e167 = b[1u];
    param_4 = vec2<i32>(_e165, _e167);
    let _e169 = (*seed_1);
    param_5 = _e169;
    let _e170 = mantisWindHash_u0028_vi2_u003b_u1_u003b((&param_4), (&param_5));
    let _e171 = b;
    param_6 = _e171;
    let _e172 = (*seed_1);
    param_7 = _e172;
    let _e173 = mantisWindHash_u0028_vi2_u003b_u1_u003b((&param_6), (&param_7));
    let _e175 = f[0u];
    let _e178 = f[1u];
    return mix(mix(_e153, _e160, _e162), mix(_e170, _e173, _e175), _e178);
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

    let _e122 = (*position_1);
    let _e124 = (*frame);
    let _e128 = unnamed_2.mantisWind[(_e124 + 1i)];
    let _e131 = (*frame);
    let _e135 = unnamed_2.mantisWind[_e131][3u];
    q_1 = ((_e122.xz - _e128.xy) / vec2(_e135));
    let _e138 = (*frame);
    let _e143 = unnamed_2.mantisWind[(_e138 + 1i)][3u];
    seed_2 = u32(_e143);
    let _e145 = q_1;
    param_8 = _e145;
    param_9 = 63i;
    let _e146 = seed_2;
    param_10 = _e146;
    let _e147 = mantisWindNoise_u0028_vf2_u003b_i1_u003b_u1_u003b((&param_8), (&param_9), (&param_10));
    let _e149 = q_1;
    param_11 = ((_e149 * 2f) + vec2<f32>(17.25f, 5.75f));
    param_12 = 127i;
    let _e152 = seed_2;
    param_13 = _e152;
    let _e153 = mantisWindNoise_u0028_vf2_u003b_i1_u003b_u1_u003b((&param_11), (&param_12), (&param_13));
    n = ((0.65f * _e147) + (0.35f * _e153));
    let _e156 = n;
    return smoothstep(0.2f, 0.8f, _e156);
}

fn mantisWindFrame_u0028_f1_u003b(time: ptr<function, f32>) -> i32 {
    var phi_712_: bool;

    let _e112 = (*time);
    let _e116 = unnamed_2.mantisWind[1i][2u];
    let _e117 = (_e112 != _e116);
    phi_712_ = _e117;
    if _e117 {
        let _e118 = (*time);
        let _e122 = unnamed_2.mantisWind[44i][2u];
        phi_712_ = (_e118 == _e122);
    }
    let _e125 = phi_712_;
    return select(0i, 43i, _e125);
}

fn windAt_u0028_vf3_u003b_f1_u003b(position_2: ptr<function, vec3<f32>>, time_1: ptr<function, f32>) -> vec3<f32> {
    var frame_1: i32;
    var param_14: f32;
    var mean: vec2<f32>;
    var speed_1: f32;
    var param_15: vec3<f32>;
    var param_16: i32;

    let _e119 = (*time_1);
    param_14 = _e119;
    let _e120 = mantisWindFrame_u0028_f1_u003b((&param_14));
    frame_1 = _e120;
    let _e121 = frame_1;
    let _e124 = unnamed_2.mantisWind[_e121];
    mean = _e124.xy;
    let _e126 = mean;
    if all((_e126 == vec2<f32>(0f, 0f))) {
        return vec3<f32>(0f, 0f, 0f);
    }
    let _e129 = frame_1;
    let _e133 = unnamed_2.mantisWind[_e129][2u];
    let _e134 = (*position_2);
    param_15 = _e134;
    let _e135 = frame_1;
    param_16 = _e135;
    let _e136 = mantisWindGust_u0028_vf3_u003b_i1_u003b((&param_15), (&param_16));
    speed_1 = (1f + (_e133 * (_e136 - 0.5f)));
    let _e141 = mean[0u];
    let _e142 = speed_1;
    let _e145 = mean[1u];
    let _e146 = speed_1;
    return vec3<f32>((_e141 * _e142), 0f, (_e145 * _e146));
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
    var phi_1215_: bool;

    let _e151 = (*time_2);
    param_17 = _e151;
    let _e152 = mantisWindFrame_u0028_f1_u003b((&param_17));
    frame_2 = _e152;
    let _e154 = (*v).position;
    let _e155 = (*root);
    stem = (_e154 - _e155);
    let _e158 = (*v).position;
    at = _e158;
    let _e159 = stem;
    reach = length(_e159);
    let _e161 = frame_2;
    let _e164 = unnamed_2.mantisWind[_e161];
    mean_1 = _e164.xy;
    let _e166 = mean_1;
    if all((_e166 == vec2<f32>(0f, 0f))) {
        local = vec3<f32>(0f, 0f, 0f);
    } else {
        let _e170 = mean_1[0u];
        let _e172 = mean_1[1u];
        local = normalize(vec3<f32>(_e170, 0f, _e172));
    }
    let _e175 = local;
    along = _e175;
    let _e177 = along[2u];
    let _e180 = along[0u];
    across = vec3<f32>(-(_e177), 0f, _e180);
    let _e183 = (*root)[0u];
    let _e186 = (*root)[2u];
    phase = (6.2831855f * fract(((_e183 * 0.379f) + (_e186 * 0.617f))));
    bend = vec3<f32>(0f, 0f, 0f);
    let _e192 = (*amount)[0u];
    if (_e192 != 0f) {
        let _e194 = (*root);
        param_18 = _e194;
        let _e195 = (*time_2);
        param_19 = _e195;
        let _e196 = windAt_u0028_vf3_u003b_f1_u003b((&param_18), (&param_19));
        param_20 = length(_e196);
        let _e198 = mantisWindLoad_u0028_f1_u003b((&param_20));
        load = _e198;
        let _e199 = load;
        let _e201 = (*amount)[0u];
        let _e203 = along;
        let _e204 = (*time_2);
        let _e205 = (*rate);
        let _e207 = phase;
        let _e213 = across;
        let _e215 = (*time_2);
        let _e216 = (*rate);
        let _e219 = phase;
        bend = (((_e203 * (0.8f + (0.2f * sin(((_e204 * _e205) + _e207))))) + ((_e213 * 0.15f) * sin((((_e215 * _e216) * 0.73f) + (2f * _e219))))) * (_e199 * _e201));
    }
    let _e227 = (*amount)[3u];
    if (_e227 == 0f) {
        local_1 = 0i;
    } else {
        let _e229 = frame_2;
        let _e234 = unnamed_2.mantisWind[(_e229 + 2i)][0u];
        local_1 = i32(_e234);
    }
    let _e236 = local_1;
    contacts = _e236;
    push = vec2<f32>(0f, 0f);
    i = 0i;
    loop {
        let _e237 = i;
        let _e238 = contacts;
        if (_e237 < _e238) {
            let _e240 = frame_2;
            let _e242 = i;
            let _e246 = unnamed_2.mantisWind[((_e240 + 3i) + _e242)];
            contact = _e246;
            let _e247 = at;
            let _e249 = contact;
            away = (_e247.xz - _e249.xz);
            let _e252 = away;
            distance_ = length(_e252);
            let _e254 = distance_;
            let _e256 = contact[3u];
            if (_e254 >= _e256) {
                continue;
            }
            let _e258 = frame_2;
            let _e260 = i;
            let _e263 = i;
            let _e274 = unnamed_2.mantisWind[((_e258 + 35i) + (_e260 / 4i))][(_e263 - (i32(floor((f32(_e263) / f32(4i)))) * 4i))];
            strength = _e274;
            let _e275 = distance_;
            let _e277 = contact[3u];
            near = (1f - smoothstep(0.3f, 1f, (_e275 / _e277)));
            let _e282 = (*root)[1u];
            let _e284 = contact[1u];
            let _e288 = contact[3u];
            let _e292 = near;
            near = (_e292 * (1f - smoothstep(1f, 2f, (abs((_e282 - _e284)) / _e288))));
            let _e294 = away;
            let _e295 = distance_;
            let _e299 = near;
            let _e301 = strength;
            let _e303 = push;
            push = (_e303 + (((_e294 / vec2(max(_e295, 0.001f))) * _e299) * _e301));
            continue;
        } else {
            break;
        }
        continuing {
            let _e305 = i;
            i = (_e305 + 1i);
        }
    }
    let _e307 = push;
    pressed = length(_e307);
    let _e309 = pressed;
    if (_e309 > 1.5f) {
        let _e311 = pressed;
        let _e313 = push;
        push = (_e313 * (1.5f / _e311));
    }
    let _e316 = (*amount)[3u];
    let _e317 = push;
    let _e319 = bend;
    let _e321 = (_e319.xz + (_e317 * _e316));
    bend[0u] = _e321.x;
    bend[2u] = _e321.y;
    let _e326 = bend;
    let _e329 = reach;
    if (any((_e326 != vec3<f32>(0f, 0f, 0f))) && (_e329 > 0.0001f)) {
        let _e332 = stem;
        let _e333 = reach;
        from_ = (_e332 / vec3(_e333));
        let _e336 = stem;
        let _e337 = bend;
        to = normalize((_e336 + _e337));
        let _e340 = from_;
        let _e341 = to;
        axis = cross(_e340, _e341);
        let _e343 = (*root);
        let _e344 = to;
        let _e345 = reach;
        (*v).position = (_e343 + (_e344 * _e345));
        let _e349 = from_;
        let _e350 = to;
        turn = (1f + dot(_e349, _e350));
        let _e353 = turn;
        if (_e353 > 0.001f) {
            let _e355 = axis;
            let _e357 = (*v).normal;
            let _e359 = axis;
            let _e360 = axis;
            let _e362 = (*v).normal;
            let _e365 = turn;
            let _e370 = (*v).normal;
            (*v).normal = (_e370 + (cross(_e355, _e357) + (cross(_e359, cross(_e360, _e362)) / vec3(_e365))));
        }
    }
    let _e374 = (*amount)[1u];
    let _e375 = (_e374 != 0f);
    phi_1215_ = _e375;
    if !(_e375) {
        let _e378 = (*amount)[2u];
        phi_1215_ = (_e378 != 0f);
    }
    let _e381 = phi_1215_;
    if _e381 {
        let _e382 = at;
        param_21 = _e382;
        let _e383 = (*time_2);
        param_22 = _e383;
        let _e384 = windAt_u0028_vf3_u003b_f1_u003b((&param_21), (&param_22));
        param_23 = length(_e384);
        let _e386 = mantisWindLoad_u0028_f1_u003b((&param_23));
        load_1 = _e386;
        let _e387 = (*time_2);
        let _e388 = (*rate);
        let _e391 = phase;
        let _e393 = stem;
        wave = ((((_e387 * _e388) * 2.6f) + _e391) + dot(_e393, vec3<f32>(0.9f, 0.6f, 1.1f)));
        let _e396 = load_1;
        let _e398 = (*amount)[1u];
        let _e400 = along;
        let _e401 = wave;
        let _e406 = wave;
        let _e412 = across;
        let _e414 = wave;
        let _e421 = (*v).position;
        (*v).position = (_e421 + ((((_e400 * (0.45f + (0.35f * sin(_e401)))) + vec3<f32>(0f, (0.4f * sin((_e406 * 1.31f))), 0f)) + ((_e412 * 0.3f) * sin((_e414 * 0.83f)))) * (_e396 * _e398)));
        let _e424 = (*time_2);
        let _e425 = (*rate);
        let _e428 = stem;
        flutter = (((_e424 * _e425) * 7f) + dot(_e428, vec3<f32>(13f, 9f, 11f)));
        let _e431 = load_1;
        let _e434 = (*amount)[2u];
        let _e436 = flutter;
        let _e438 = flutter;
        let _e442 = flutter;
        let _e448 = (*v).position;
        (*v).position = (_e448 + (vec3<f32>(sin(_e436), sin(((_e438 * 1.17f) + 2f)), cos((_e442 * 0.91f))) * (min(_e431, 1f) * _e434)));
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

    let _e125 = (*m)[1];
    scale = length(_e125.xyz);
    let _e129 = (*local_2)[1u];
    let _e133 = unnamed.impostorSway[1u];
    h_1 = (max(_e129, 0f) / _e133);
    let _e135 = (*m);
    let _e136 = (*local_2);
    v_1 = Vertex((_e135 * vec4<f32>(_e136.x, _e136.y, _e136.z, 1f)).xyz, vec3<f32>(0f, 1f, 0f), vec4<f32>(1f, 1f, 1f, 1f));
    let _e146 = unnamed.impostorSway[0u];
    if (_e146 != 0f) {
        let _e148 = scale;
        let _e151 = unnamed.impostorSway[0u];
        let _e153 = h_1;
        let _e155 = h_1;
        let _e160 = unnamed.impostorSway[2u];
        let _e161 = scale;
        let _e164 = v_1;
        param_24 = _e164;
        let _e166 = (*m)[3];
        param_25 = _e166.xyz;
        param_26 = vec4<f32>((((_e148 * _e151) * _e153) * _e155), 0f, 0f, 0f);
        param_27 = (_e160 / sqrt(_e161));
        let _e168 = (*time_3);
        param_28 = _e168;
        windBend_u0028_struct_u002d_Vertex_u002d_vf3_u002d_vf3_u002d_vf41_u003b_vf3_u003b_vf4_u003b_f1_u003b_f1_u003b((&param_24), (&param_25), (&param_26), (&param_27), (&param_28));
        let _e169 = param_24;
        v_1 = _e169;
    }
    let _e171 = tint_1[3u];
    if (_e171 > 1f) {
        let _e174 = (*m)[3];
        let _e177 = unnamed.eyeTime;
        let _e181 = tint_1[3u];
        local_3 = smoothstep(0f, 0.2f, (1f - (distance(_e174.xyz, _e177.xyz) / _e181)));
    } else {
        local_3 = 1f;
    }
    let _e185 = local_3;
    left = _e185;
    let _e187 = (*m)[3];
    let _e190 = v_1.position;
    let _e192 = (*m)[3];
    let _e195 = left;
    return (_e187.xyz + ((_e190 - _e192.xyz) * _e195));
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

    let _e125 = (*time_4);
    param_29 = _e125;
    let _e126 = mantisWindFrame_u0028_f1_u003b((&param_29));
    let _e130 = unnamed_2.mantisWind[(_e126 + 2i)];
    season = _e130;
    let _e132 = season[3u];
    if (_e132 == 0f) {
        return vec4<f32>(1f, 0f, 0f, 0.3f);
    }
    let _e135 = season[1u];
    let _e137 = season[2u];
    let _e138 = (*root_1);
    param_30 = vec2<i32>(floor((_e138.xz * 4f)));
    param_31 = 283u;
    let _e143 = mantisWindHash_u0028_vi2_u003b_u1_u003b((&param_30), (&param_31));
    y = (_e135 + (_e137 * ((2f * _e143) - 1f)));
    let _e148 = y;
    let _e150 = y;
    y = (_e150 - floor(_e148));
    let _e152 = y;
    if (_e152 < 0.3f) {
        let _e154 = y;
        local_4 = smoothstep(0.03f, 0.13f, _e154);
    } else {
        let _e156 = y;
        local_4 = (1f - smoothstep(0.6f, 0.73f, _e156));
    }
    let _e159 = local_4;
    leaves = _e159;
    let _e160 = y;
    if (_e160 < 0.3f) {
        let _e162 = y;
        local_5 = (1f - smoothstep(0.95f, 1.03f, (_e162 + 1f)));
    } else {
        let _e166 = y;
        if (_e166 < 0.8f) {
            let _e168 = y;
            local_6 = smoothstep(0.47f, 0.62f, _e168);
        } else {
            let _e170 = y;
            local_6 = (1f - smoothstep(0.95f, 1.03f, _e170));
        }
        let _e173 = local_6;
        local_5 = _e173;
    }
    let _e174 = local_5;
    turned = _e174;
    let _e175 = y;
    if (_e175 < 0.3f) {
        let _e177 = y;
        local_7 = (1f - smoothstep(0.08f, 0.27f, _e177));
    } else {
        let _e180 = y;
        local_7 = select(1f, 0f, (_e180 < 0.9f));
    }
    let _e183 = local_7;
    young = _e183;
    let _e184 = leaves;
    let _e185 = turned;
    let _e186 = young;
    let _e187 = y;
    return vec4<f32>(_e184, _e185, _e186, _e187);
}

fn viewAt_u0028_vf2_u003b_f1_u003b(cell_1: ptr<function, vec2<f32>>, weight: ptr<function, f32>) -> vec4<f32> {
    var a_1: f32;
    var e: f32;
    var local_8: f32;

    let _e117 = (*cell_1)[0u];
    let _e121 = unnamed.impostorShape[1u];
    a_1 = ((_e117 * 6.2831855f) / _e121);
    let _e125 = unnamed.impostorShape[2u];
    if (_e125 > 1f) {
        let _e128 = (*cell_1)[1u];
        let _e131 = unnamed.impostorShape[3u];
        let _e135 = unnamed.impostorShape[2u];
        local_8 = ((_e128 * _e131) / (_e135 - 1f));
    } else {
        local_8 = 0f;
    }
    let _e138 = local_8;
    e = _e138;
    let _e139 = a_1;
    let _e141 = e;
    let _e144 = e;
    let _e146 = a_1;
    let _e148 = e;
    let _e151 = (*weight);
    return vec4<f32>((sin(_e139) * cos(_e141)), sin(_e144), (cos(_e146) * cos(_e148)), _e151);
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

    let _e155 = model0_1;
    let _e156 = model1_1;
    let _e157 = model2_1;
    let _e158 = model3_1;
    m_1 = mat4x4<f32>(vec4<f32>(_e155.x, _e155.y, _e155.z, _e155.w), vec4<f32>(_e156.x, _e156.y, _e156.z, _e156.w), vec4<f32>(_e157.x, _e157.y, _e157.z, _e157.w), vec4<f32>(_e158.x, _e158.y, _e158.z, _e158.w));
    let _e180 = m_1;
    let _e190 = unnamed.eyeTime;
    let _e193 = m_1[3];
    let _e198 = unnamed.impostorCenter;
    eye = ((_naga_inverse_3x3_f32(mat3x3<f32>(_e180[0].xyz, _e180[1].xyz, _e180[2].xyz)) * (_e190.xyz - _e193.xyz)) - _e198.xyz);
    let _e201 = eye;
    dist = max(length(_e201), 0.0001f);
    let _e204 = eye;
    let _e205 = dist;
    d = (_e204 / vec3(_e205));
    let _e208 = d;
    flatLength = length(_e208.xz);
    let _e211 = flatLength;
    if (_e211 > 0.00001f) {
        let _e214 = d[0u];
        let _e216 = d[2u];
        local_9 = atan2(_e214, _e216);
    } else {
        local_9 = 0f;
    }
    let _e218 = local_9;
    azimuth = _e218;
    let _e219 = flatLength;
    if (_e219 > 0.00001f) {
        let _e222 = d[2u];
        let _e224 = d[0u];
        let _e227 = flatLength;
        local_10 = (vec3<f32>(_e222, 0f, -(_e224)) / vec3(_e227));
    } else {
        local_10 = vec3<f32>(1f, 0f, 0f);
    }
    let _e230 = local_10;
    right = _e230;
    let _e231 = d;
    let _e232 = right;
    up = cross(_e231, _e232);
    let _e236 = unnamed.impostorCenter[3u];
    wide = _e236;
    let _e239 = unnamed.impostorShape[0u];
    tall = _e239;
    let _e240 = tall;
    let _e241 = flatLength;
    let _e243 = wide;
    let _e245 = d[1u];
    height = ((_e240 * _e241) + (_e243 * abs(_e245)));
    let _e249 = wide;
    let _e250 = flatLength;
    let _e252 = tall;
    let _e254 = d[1u];
    depth = ((_e249 * _e250) + (_e252 * abs(_e254)));
    let _e258 = dist;
    let _e259 = dist;
    let _e260 = depth;
    let _e262 = dist;
    spread = (_e258 / max((_e259 - _e260), (0.2f * _e262)));
    let _e266 = spread;
    let _e267 = right;
    let _e269 = uv_1[0u];
    let _e273 = wide;
    let _e275 = up;
    let _e277 = uv_1[1u];
    let _e281 = height;
    at_1 = ((((_e267 * ((_e269 * 2f) - 1f)) * _e273) + ((_e275 * (1f - (_e277 * 2f))) * _e281)) * _e266);
    let _e286 = unnamed.impostorCenter;
    let _e288 = at_1;
    local_11 = (_e286.xyz + _e288);
    let _e290 = azimuth;
    let _e295 = unnamed.impostorShape[1u];
    column = (fract((_e290 / 6.2831855f)) * _e295);
    let _e299 = unnamed.impostorShape[2u];
    if (_e299 > 1f) {
        let _e302 = d[1u];
        let _e307 = unnamed.impostorShape[3u];
        let _e312 = unnamed.impostorShape[2u];
        local_12 = (clamp((asin(clamp(_e302, -1f, 1f)) / _e307), 0f, 1f) * (_e312 - 1f));
    } else {
        local_12 = 0f;
    }
    let _e315 = local_12;
    row = _e315;
    let _e316 = column;
    let _e318 = row;
    let _e322 = unnamed.impostorShape[2u];
    cell_2 = vec2<f32>(floor(_e316), min(floor(_e318), max((_e322 - 2f), 0f)));
    let _e327 = column;
    let _e328 = row;
    let _e330 = cell_2;
    part = (vec2<f32>(_e327, _e328) - _e330);
    let _e333 = part[0u];
    let _e335 = part[1u];
    upper = ((_e333 + _e335) > 1f);
    let _e338 = upper;
    if _e338 {
        let _e339 = cell_2;
        local_13 = (_e339 + vec2(1f));
    } else {
        let _e342 = cell_2;
        local_13 = _e342;
    }
    let _e343 = local_13;
    a_2 = _e343;
    let _e344 = cell_2;
    b_1 = (_e344 + vec2<f32>(1f, 0f));
    let _e346 = cell_2;
    c = (_e346 + vec2<f32>(0f, 1f));
    let _e348 = upper;
    if _e348 {
        let _e350 = part[0u];
        let _e352 = part[1u];
        let _e356 = part[1u];
        let _e359 = part[0u];
        local_14 = vec3<f32>(((_e350 + _e352) - 1f), (1f - _e356), (1f - _e359));
    } else {
        let _e363 = part[0u];
        let _e366 = part[1u];
        let _e369 = part[0u];
        let _e371 = part[1u];
        local_14 = vec3<f32>(((1f - _e363) - _e366), _e369, _e371);
    }
    let _e373 = local_14;
    weights = _e373;
    let _e374 = weights;
    let _e375 = weights;
    weights = max(((_e374 * _e375) - vec3(0.04f)), vec3(0f));
    let _e382 = weights[0u];
    let _e384 = weights[1u];
    let _e387 = weights[2u];
    let _e389 = weights;
    weights = (_e389 / vec3(((_e382 + _e384) + _e387)));
    let _e393 = weights[1u];
    let _e395 = weights[0u];
    let _e396 = (_e393 > _e395);
    phi_534_ = _e396;
    if _e396 {
        let _e398 = weights[1u];
        let _e400 = weights[2u];
        phi_534_ = (_e398 >= _e400);
    }
    let _e403 = phi_534_;
    if _e403 {
        let _e404 = a_2;
        swap = _e404;
        let _e405 = b_1;
        a_2 = _e405;
        let _e406 = swap;
        b_1 = _e406;
        let _e407 = weights;
        weights = _e407.yxz;
    } else {
        let _e410 = weights[2u];
        let _e412 = weights[0u];
        if (_e410 > _e412) {
            let _e414 = a_2;
            swap_1 = _e414;
            let _e415 = c;
            a_2 = _e415;
            let _e416 = swap_1;
            c = _e416;
            let _e417 = weights;
            weights = _e417.zyx;
        }
    }
    let _e419 = a_2;
    param_32 = _e419;
    let _e421 = weights[0u];
    param_33 = _e421;
    let _e422 = viewAt_u0028_vf2_u003b_f1_u003b((&param_32), (&param_33));
    view0_ = _e422;
    let _e423 = b_1;
    param_34 = _e423;
    let _e425 = weights[1u];
    param_35 = _e425;
    let _e426 = viewAt_u0028_vf2_u003b_f1_u003b((&param_34), (&param_35));
    view1_ = _e426;
    let _e427 = c;
    param_36 = _e427;
    let _e429 = weights[2u];
    param_37 = _e429;
    let _e430 = viewAt_u0028_vf2_u003b_f1_u003b((&param_36), (&param_37));
    view2_ = _e430;
    let _e432 = a_2[0u];
    let _e434 = b_1[0u];
    let _e436 = c[0u];
    let _e437 = vec3<f32>(_e432, _e434, _e436);
    let _e440 = unnamed.impostorShape[1u];
    let _e441 = vec3(_e440);
    let _e445 = (_e437 - (floor((_e437 / _e441)) * _e441));
    viewColumns = vec4<f32>(_e445.x, _e445.y, _e445.z, 0f);
    let _e451 = a_2[1u];
    let _e453 = b_1[1u];
    let _e455 = c[1u];
    viewRows = vec4<f32>(_e451, _e453, _e455, 0f);
    cardAutumn = vec4<f32>(1f, 1f, 1f, 1f);
    let _e459 = unnamed.impostorSeason[3u];
    if (_e459 > 0f) {
        let _e462 = m_1[3];
        param_38 = _e462.xyz;
        let _e466 = unnamed.eyeTime[3u];
        param_39 = _e466;
        let _e467 = seasonAt_u0028_vf3_u003b_f1_u003b((&param_38), (&param_39));
        season_1 = _e467;
        let _e469 = unnamed.impostorSeason;
        let _e470 = _e469.xyz;
        cardAutumn[0u] = _e470.x;
        cardAutumn[1u] = _e470.y;
        cardAutumn[2u] = _e470.z;
        let _e478 = season_1[1u];
        viewColumns[3u] = _e478;
        let _e481 = season_1[2u];
        viewRows[3u] = _e481;
        let _e485 = unnamed.impostorTile[3u];
        if (_e485 > 0f) {
            let _e488 = season_1[0u];
            if (_e488 <= 0.001f) {
                let _e492 = unnamed.impostorShape[2u];
                let _e493 = viewRows;
                let _e496 = (_e493.xyz + vec3(_e492));
                viewRows[0u] = _e496.x;
                viewRows[1u] = _e496.y;
                viewRows[2u] = _e496.z;
            } else {
                let _e504 = season_1[0u];
                let _e508 = unnamed.impostorSeason[3u];
                cardAutumn[3u] = (1f - pow((1f - _e504), _e508));
            }
        }
    }
    let _e512 = at_1;
    cardPoint = _e512;
    let _e513 = eye;
    cardEye = _e513;
    let _e514 = m_1;
    param_40 = _e514;
    let _e515 = local_11;
    param_41 = _e515;
    let _e518 = unnamed.eyeTime[3u];
    param_42 = _e518;
    let _e519 = place_u0028_mf44_u003b_vf3_u003b_f1_u003b((&param_40), (&param_41), (&param_42));
    p_1 = _e519;
    let _e521 = unnamed.lightViewProjection;
    let _e522 = p_1;
    unnamed_1.gl_Position = (_e521 * vec4<f32>(_e522.x, _e522.y, _e522.z, 1f));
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
