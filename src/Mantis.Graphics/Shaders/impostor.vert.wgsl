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
var<private> cardEye: vec4<f32>;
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

fn farDepth_u0028_mf44_u003b(m: ptr<function, mat4x4<f32>>) -> f32 {
    var w: vec3<f32>;
    var along: f32;
    var local: f32;

    let _e124 = (*m)[0][3u];
    let _e127 = (*m)[1][3u];
    let _e130 = (*m)[2][3u];
    w = vec3<f32>(_e124, _e127, _e130);
    let _e132 = w;
    let _e133 = w;
    along = dot(_e132, _e133);
    let _e135 = along;
    if (_e135 > 0.000000000001f) {
        let _e139 = (*m)[0][2u];
        let _e142 = (*m)[1][2u];
        let _e145 = (*m)[2][2u];
        let _e147 = w;
        let _e149 = along;
        local = (dot(vec3<f32>(_e139, _e142, _e145), _e147) / _e149);
    } else {
        local = 9f;
    }
    let _e151 = local;
    return _e151;
}

fn mantisWindLoad_u0028_f1_u003b(speed: ptr<function, f32>) -> f32 {
    var x: f32;

    let _e120 = (*speed);
    let _e121 = (*speed);
    x = ((_e120 * _e121) / 100f);
    let _e124 = x;
    let _e126 = x;
    return ((1.3f * _e124) / (1f + (0.3f * _e126)));
}

fn mantisWindHash_u0028_vi2_u003b_u1_u003b(cell: ptr<function, vec2<i32>>, seed: ptr<function, u32>) -> f32 {
    var h: u32;

    let _e121 = (*seed);
    let _e124 = (*cell)[0u];
    let _e129 = (*cell)[1u];
    h = (((_e121 * 2654435761u) ^ (bitcast<u32>(_e124) * 2246822519u)) ^ (bitcast<u32>(_e129) * 3266489917u));
    let _e133 = h;
    let _e136 = h;
    h = (_e136 ^ (_e133 >> u32(16i)));
    let _e138 = h;
    h = (_e138 * 2146121005u);
    let _e140 = h;
    let _e143 = h;
    h = (_e143 ^ (_e140 >> u32(15i)));
    let _e145 = h;
    h = (_e145 * 2221713035u);
    let _e147 = h;
    let _e150 = h;
    h = (_e150 ^ (_e147 >> u32(16i)));
    let _e152 = h;
    return (f32((_e152 >> u32(8i))) / 16777216f);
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

    let _e133 = (*p);
    q = floor(_e133);
    let _e135 = (*p);
    let _e136 = q;
    f = (_e135 - _e136);
    let _e138 = q;
    let _e140 = (*mask);
    a = (vec2<i32>(_e138) & vec2(_e140));
    let _e143 = q;
    let _e147 = (*mask);
    b = ((vec2<i32>(_e143) + vec2(1i)) & vec2(_e147));
    let _e150 = f;
    let _e151 = f;
    let _e153 = f;
    f = ((_e150 * _e151) * (vec2(3f) - (_e153 * 2f)));
    let _e158 = a;
    param = _e158;
    let _e159 = (*seed_1);
    param_1 = _e159;
    let _e160 = mantisWindHash_u0028_vi2_u003b_u1_u003b((&param), (&param_1));
    let _e162 = b[0u];
    let _e164 = a[1u];
    param_2 = vec2<i32>(_e162, _e164);
    let _e166 = (*seed_1);
    param_3 = _e166;
    let _e167 = mantisWindHash_u0028_vi2_u003b_u1_u003b((&param_2), (&param_3));
    let _e169 = f[0u];
    let _e172 = a[0u];
    let _e174 = b[1u];
    param_4 = vec2<i32>(_e172, _e174);
    let _e176 = (*seed_1);
    param_5 = _e176;
    let _e177 = mantisWindHash_u0028_vi2_u003b_u1_u003b((&param_4), (&param_5));
    let _e178 = b;
    param_6 = _e178;
    let _e179 = (*seed_1);
    param_7 = _e179;
    let _e180 = mantisWindHash_u0028_vi2_u003b_u1_u003b((&param_6), (&param_7));
    let _e182 = f[0u];
    let _e185 = f[1u];
    return mix(mix(_e160, _e167, _e169), mix(_e177, _e180, _e182), _e185);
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

    let _e129 = (*position_1);
    let _e131 = (*frame);
    let _e135 = unnamed_2.mantisWind[(_e131 + 1i)];
    let _e138 = (*frame);
    let _e142 = unnamed_2.mantisWind[_e138][3u];
    q_1 = ((_e129.xz - _e135.xy) / vec2(_e142));
    let _e145 = (*frame);
    let _e150 = unnamed_2.mantisWind[(_e145 + 1i)][3u];
    seed_2 = u32(_e150);
    let _e152 = q_1;
    param_8 = _e152;
    param_9 = 63i;
    let _e153 = seed_2;
    param_10 = _e153;
    let _e154 = mantisWindNoise_u0028_vf2_u003b_i1_u003b_u1_u003b((&param_8), (&param_9), (&param_10));
    let _e156 = q_1;
    param_11 = ((_e156 * 2f) + vec2<f32>(17.25f, 5.75f));
    param_12 = 127i;
    let _e159 = seed_2;
    param_13 = _e159;
    let _e160 = mantisWindNoise_u0028_vf2_u003b_i1_u003b_u1_u003b((&param_11), (&param_12), (&param_13));
    n = ((0.65f * _e154) + (0.35f * _e160));
    let _e163 = n;
    return smoothstep(0.2f, 0.8f, _e163);
}

fn mantisWindFrame_u0028_f1_u003b(time: ptr<function, f32>) -> i32 {
    var phi_805_: bool;

    let _e119 = (*time);
    let _e123 = unnamed_2.mantisWind[1i][2u];
    let _e124 = (_e119 != _e123);
    phi_805_ = _e124;
    if _e124 {
        let _e125 = (*time);
        let _e129 = unnamed_2.mantisWind[44i][2u];
        phi_805_ = (_e125 == _e129);
    }
    let _e132 = phi_805_;
    return select(0i, 43i, _e132);
}

fn windAt_u0028_vf3_u003b_f1_u003b(position_2: ptr<function, vec3<f32>>, time_1: ptr<function, f32>) -> vec3<f32> {
    var frame_1: i32;
    var param_14: f32;
    var mean: vec2<f32>;
    var speed_1: f32;
    var param_15: vec3<f32>;
    var param_16: i32;

    let _e126 = (*time_1);
    param_14 = _e126;
    let _e127 = mantisWindFrame_u0028_f1_u003b((&param_14));
    frame_1 = _e127;
    let _e128 = frame_1;
    let _e131 = unnamed_2.mantisWind[_e128];
    mean = _e131.xy;
    let _e133 = mean;
    if all((_e133 == vec2<f32>(0f, 0f))) {
        return vec3<f32>(0f, 0f, 0f);
    }
    let _e136 = frame_1;
    let _e140 = unnamed_2.mantisWind[_e136][2u];
    let _e141 = (*position_2);
    param_15 = _e141;
    let _e142 = frame_1;
    param_16 = _e142;
    let _e143 = mantisWindGust_u0028_vf3_u003b_i1_u003b((&param_15), (&param_16));
    speed_1 = (1f + (_e140 * (_e143 - 0.5f)));
    let _e148 = mean[0u];
    let _e149 = speed_1;
    let _e152 = mean[1u];
    let _e153 = speed_1;
    return vec3<f32>((_e148 * _e149), 0f, (_e152 * _e153));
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
    var phi_1308_: bool;

    let _e158 = (*time_2);
    param_17 = _e158;
    let _e159 = mantisWindFrame_u0028_f1_u003b((&param_17));
    frame_2 = _e159;
    let _e161 = (*v).position;
    let _e162 = (*root);
    stem = (_e161 - _e162);
    let _e165 = (*v).position;
    at = _e165;
    let _e166 = stem;
    reach = length(_e166);
    let _e168 = frame_2;
    let _e171 = unnamed_2.mantisWind[_e168];
    mean_1 = _e171.xy;
    let _e173 = mean_1;
    if all((_e173 == vec2<f32>(0f, 0f))) {
        local_1 = vec3<f32>(0f, 0f, 0f);
    } else {
        let _e177 = mean_1[0u];
        let _e179 = mean_1[1u];
        local_1 = normalize(vec3<f32>(_e177, 0f, _e179));
    }
    let _e182 = local_1;
    along_1 = _e182;
    let _e184 = along_1[2u];
    let _e187 = along_1[0u];
    across = vec3<f32>(-(_e184), 0f, _e187);
    let _e190 = (*root)[0u];
    let _e193 = (*root)[2u];
    phase = (6.2831855f * fract(((_e190 * 0.379f) + (_e193 * 0.617f))));
    bend = vec3<f32>(0f, 0f, 0f);
    let _e199 = (*amount)[0u];
    if (_e199 != 0f) {
        let _e201 = (*root);
        param_18 = _e201;
        let _e202 = (*time_2);
        param_19 = _e202;
        let _e203 = windAt_u0028_vf3_u003b_f1_u003b((&param_18), (&param_19));
        param_20 = length(_e203);
        let _e205 = mantisWindLoad_u0028_f1_u003b((&param_20));
        load = _e205;
        let _e206 = load;
        let _e208 = (*amount)[0u];
        let _e210 = along_1;
        let _e211 = (*time_2);
        let _e212 = (*rate);
        let _e214 = phase;
        let _e220 = across;
        let _e222 = (*time_2);
        let _e223 = (*rate);
        let _e226 = phase;
        bend = (((_e210 * (0.8f + (0.2f * sin(((_e211 * _e212) + _e214))))) + ((_e220 * 0.15f) * sin((((_e222 * _e223) * 0.73f) + (2f * _e226))))) * (_e206 * _e208));
    }
    let _e234 = (*amount)[3u];
    if (_e234 == 0f) {
        local_2 = 0i;
    } else {
        let _e236 = frame_2;
        let _e241 = unnamed_2.mantisWind[(_e236 + 2i)][0u];
        local_2 = i32(_e241);
    }
    let _e243 = local_2;
    contacts = _e243;
    push = vec2<f32>(0f, 0f);
    i = 0i;
    loop {
        let _e244 = i;
        let _e245 = contacts;
        if (_e244 < _e245) {
            let _e247 = frame_2;
            let _e249 = i;
            let _e253 = unnamed_2.mantisWind[((_e247 + 3i) + _e249)];
            contact = _e253;
            let _e254 = at;
            let _e256 = contact;
            away = (_e254.xz - _e256.xz);
            let _e259 = away;
            distance_ = length(_e259);
            let _e261 = distance_;
            let _e263 = contact[3u];
            if (_e261 >= _e263) {
                continue;
            }
            let _e265 = frame_2;
            let _e267 = i;
            let _e270 = i;
            let _e281 = unnamed_2.mantisWind[((_e265 + 35i) + (_e267 / 4i))][(_e270 - (i32(floor((f32(_e270) / f32(4i)))) * 4i))];
            strength = _e281;
            let _e282 = distance_;
            let _e284 = contact[3u];
            near = (1f - smoothstep(0.3f, 1f, (_e282 / _e284)));
            let _e289 = (*root)[1u];
            let _e291 = contact[1u];
            let _e295 = contact[3u];
            let _e299 = near;
            near = (_e299 * (1f - smoothstep(1f, 2f, (abs((_e289 - _e291)) / _e295))));
            let _e301 = away;
            let _e302 = distance_;
            let _e306 = near;
            let _e308 = strength;
            let _e310 = push;
            push = (_e310 + (((_e301 / vec2(max(_e302, 0.001f))) * _e306) * _e308));
            continue;
        } else {
            break;
        }
        continuing {
            let _e312 = i;
            i = (_e312 + 1i);
        }
    }
    let _e314 = push;
    pressed = length(_e314);
    let _e316 = pressed;
    if (_e316 > 1.5f) {
        let _e318 = pressed;
        let _e320 = push;
        push = (_e320 * (1.5f / _e318));
    }
    let _e323 = (*amount)[3u];
    let _e324 = push;
    let _e326 = bend;
    let _e328 = (_e326.xz + (_e324 * _e323));
    bend[0u] = _e328.x;
    bend[2u] = _e328.y;
    let _e333 = bend;
    let _e336 = reach;
    if (any((_e333 != vec3<f32>(0f, 0f, 0f))) && (_e336 > 0.0001f)) {
        let _e339 = stem;
        let _e340 = reach;
        from_ = (_e339 / vec3(_e340));
        let _e343 = stem;
        let _e344 = bend;
        to = normalize((_e343 + _e344));
        let _e347 = from_;
        let _e348 = to;
        axis = cross(_e347, _e348);
        let _e350 = (*root);
        let _e351 = to;
        let _e352 = reach;
        (*v).position = (_e350 + (_e351 * _e352));
        let _e356 = from_;
        let _e357 = to;
        turn = (1f + dot(_e356, _e357));
        let _e360 = turn;
        if (_e360 > 0.001f) {
            let _e362 = axis;
            let _e364 = (*v).normal;
            let _e366 = axis;
            let _e367 = axis;
            let _e369 = (*v).normal;
            let _e372 = turn;
            let _e377 = (*v).normal;
            (*v).normal = (_e377 + (cross(_e362, _e364) + (cross(_e366, cross(_e367, _e369)) / vec3(_e372))));
        }
    }
    let _e381 = (*amount)[1u];
    let _e382 = (_e381 != 0f);
    phi_1308_ = _e382;
    if !(_e382) {
        let _e385 = (*amount)[2u];
        phi_1308_ = (_e385 != 0f);
    }
    let _e388 = phi_1308_;
    if _e388 {
        let _e389 = at;
        param_21 = _e389;
        let _e390 = (*time_2);
        param_22 = _e390;
        let _e391 = windAt_u0028_vf3_u003b_f1_u003b((&param_21), (&param_22));
        param_23 = length(_e391);
        let _e393 = mantisWindLoad_u0028_f1_u003b((&param_23));
        load_1 = _e393;
        let _e394 = (*time_2);
        let _e395 = (*rate);
        let _e398 = phase;
        let _e400 = stem;
        wave = ((((_e394 * _e395) * 2.6f) + _e398) + dot(_e400, vec3<f32>(0.9f, 0.6f, 1.1f)));
        let _e403 = load_1;
        let _e405 = (*amount)[1u];
        let _e407 = along_1;
        let _e408 = wave;
        let _e413 = wave;
        let _e419 = across;
        let _e421 = wave;
        let _e428 = (*v).position;
        (*v).position = (_e428 + ((((_e407 * (0.45f + (0.35f * sin(_e408)))) + vec3<f32>(0f, (0.4f * sin((_e413 * 1.31f))), 0f)) + ((_e419 * 0.3f) * sin((_e421 * 0.83f)))) * (_e403 * _e405)));
        let _e431 = (*time_2);
        let _e432 = (*rate);
        let _e435 = stem;
        flutter = (((_e431 * _e432) * 7f) + dot(_e435, vec3<f32>(13f, 9f, 11f)));
        let _e438 = load_1;
        let _e441 = (*amount)[2u];
        let _e443 = flutter;
        let _e445 = flutter;
        let _e449 = flutter;
        let _e455 = (*v).position;
        (*v).position = (_e455 + (vec3<f32>(sin(_e443), sin(((_e445 * 1.17f) + 2f)), cos((_e449 * 0.91f))) * (min(_e438, 1f) * _e441)));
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

    let _e132 = (*m_1)[1];
    scale = length(_e132.xyz);
    let _e136 = (*local_3)[1u];
    let _e140 = unnamed.impostorSway[1u];
    h_1 = (max(_e136, 0f) / _e140);
    let _e142 = (*m_1);
    let _e143 = (*local_3);
    v_1 = Vertex((_e142 * vec4<f32>(_e143.x, _e143.y, _e143.z, 1f)).xyz, vec3<f32>(0f, 1f, 0f), vec4<f32>(1f, 1f, 1f, 1f));
    let _e153 = unnamed.impostorSway[0u];
    if (_e153 != 0f) {
        let _e155 = scale;
        let _e158 = unnamed.impostorSway[0u];
        let _e160 = h_1;
        let _e162 = h_1;
        let _e167 = unnamed.impostorSway[2u];
        let _e168 = scale;
        let _e171 = v_1;
        param_24 = _e171;
        let _e173 = (*m_1)[3];
        param_25 = _e173.xyz;
        param_26 = vec4<f32>((((_e155 * _e158) * _e160) * _e162), 0f, 0f, 0f);
        param_27 = (_e167 / sqrt(_e168));
        let _e175 = (*time_3);
        param_28 = _e175;
        windBend_u0028_struct_u002d_Vertex_u002d_vf3_u002d_vf3_u002d_vf41_u003b_vf3_u003b_vf4_u003b_f1_u003b_f1_u003b((&param_24), (&param_25), (&param_26), (&param_27), (&param_28));
        let _e176 = param_24;
        v_1 = _e176;
    }
    let _e178 = tint_1[3u];
    if (_e178 > 1f) {
        let _e181 = (*m_1)[3];
        let _e184 = unnamed.eyeTime;
        let _e188 = tint_1[3u];
        local_4 = smoothstep(0f, 0.2f, (1f - (distance(_e181.xyz, _e184.xyz) / _e188)));
    } else {
        local_4 = 1f;
    }
    let _e192 = local_4;
    left = _e192;
    let _e194 = (*m_1)[3];
    let _e197 = v_1.position;
    let _e199 = (*m_1)[3];
    let _e202 = left;
    return (_e194.xyz + ((_e197 - _e199.xyz) * _e202));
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

    let _e132 = (*time_4);
    param_29 = _e132;
    let _e133 = mantisWindFrame_u0028_f1_u003b((&param_29));
    let _e137 = unnamed_2.mantisWind[(_e133 + 2i)];
    season = _e137;
    let _e139 = season[3u];
    if (_e139 == 0f) {
        return vec4<f32>(1f, 0f, 0f, 0.3f);
    }
    let _e142 = season[1u];
    let _e144 = season[2u];
    let _e145 = (*root_1);
    param_30 = vec2<i32>(floor((_e145.xz * 4f)));
    param_31 = 283u;
    let _e150 = mantisWindHash_u0028_vi2_u003b_u1_u003b((&param_30), (&param_31));
    y = (_e142 + (_e144 * ((2f * _e150) - 1f)));
    let _e155 = y;
    let _e157 = y;
    y = (_e157 - floor(_e155));
    let _e159 = y;
    if (_e159 < 0.3f) {
        let _e161 = y;
        local_5 = smoothstep(0.03f, 0.13f, _e161);
    } else {
        let _e163 = y;
        local_5 = (1f - smoothstep(0.6f, 0.73f, _e163));
    }
    let _e166 = local_5;
    leaves = _e166;
    let _e167 = y;
    if (_e167 < 0.3f) {
        let _e169 = y;
        local_6 = (1f - smoothstep(0.95f, 1.03f, (_e169 + 1f)));
    } else {
        let _e173 = y;
        if (_e173 < 0.8f) {
            let _e175 = y;
            local_7 = smoothstep(0.47f, 0.62f, _e175);
        } else {
            let _e177 = y;
            local_7 = (1f - smoothstep(0.95f, 1.03f, _e177));
        }
        let _e180 = local_7;
        local_6 = _e180;
    }
    let _e181 = local_6;
    turned = _e181;
    let _e182 = y;
    if (_e182 < 0.3f) {
        let _e184 = y;
        local_8 = (1f - smoothstep(0.08f, 0.27f, _e184));
    } else {
        let _e187 = y;
        local_8 = select(1f, 0f, (_e187 < 0.9f));
    }
    let _e190 = local_8;
    young = _e190;
    let _e191 = leaves;
    let _e192 = turned;
    let _e193 = young;
    let _e194 = y;
    return vec4<f32>(_e191, _e192, _e193, _e194);
}

fn viewAt_u0028_vf2_u003b_f1_u003b(cell_1: ptr<function, vec2<f32>>, weight: ptr<function, f32>) -> vec4<f32> {
    var a_1: f32;
    var e: f32;
    var local_9: f32;

    let _e124 = (*cell_1)[0u];
    let _e128 = unnamed.impostorShape[1u];
    a_1 = ((_e124 * 6.2831855f) / _e128);
    let _e132 = unnamed.impostorShape[2u];
    if (_e132 > 1f) {
        let _e135 = (*cell_1)[1u];
        let _e138 = unnamed.impostorShape[3u];
        let _e142 = unnamed.impostorShape[2u];
        local_9 = ((_e135 * _e138) / (_e142 - 1f));
    } else {
        local_9 = 0f;
    }
    let _e145 = local_9;
    e = _e145;
    let _e146 = a_1;
    let _e148 = e;
    let _e151 = e;
    let _e153 = a_1;
    let _e155 = e;
    let _e158 = (*weight);
    return vec4<f32>((sin(_e146) * cos(_e148)), sin(_e151), (cos(_e153) * cos(_e155)), _e158);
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

    let _e163 = model0_1;
    let _e164 = model1_1;
    let _e165 = model2_1;
    let _e166 = model3_1;
    m_2 = mat4x4<f32>(vec4<f32>(_e163.x, _e163.y, _e163.z, _e163.w), vec4<f32>(_e164.x, _e164.y, _e164.z, _e164.w), vec4<f32>(_e165.x, _e165.y, _e165.z, _e165.w), vec4<f32>(_e166.x, _e166.y, _e166.z, _e166.w));
    let _e188 = m_2;
    let _e198 = unnamed.eyeTime;
    let _e201 = m_2[3];
    let _e206 = unnamed.impostorCenter;
    eye = ((_naga_inverse_3x3_f32(mat3x3<f32>(_e188[0].xyz, _e188[1].xyz, _e188[2].xyz)) * (_e198.xyz - _e201.xyz)) - _e206.xyz);
    let _e209 = eye;
    dist = max(length(_e209), 0.0001f);
    let _e212 = eye;
    let _e213 = dist;
    d = (_e212 / vec3(_e213));
    let _e216 = d;
    flatLength = length(_e216.xz);
    let _e219 = flatLength;
    if (_e219 > 0.00001f) {
        let _e222 = d[0u];
        let _e224 = d[2u];
        local_10 = atan2(_e222, _e224);
    } else {
        local_10 = 0f;
    }
    let _e226 = local_10;
    azimuth = _e226;
    let _e227 = flatLength;
    if (_e227 > 0.00001f) {
        let _e230 = d[2u];
        let _e232 = d[0u];
        let _e235 = flatLength;
        local_11 = (vec3<f32>(_e230, 0f, -(_e232)) / vec3(_e235));
    } else {
        local_11 = vec3<f32>(1f, 0f, 0f);
    }
    let _e238 = local_11;
    right = _e238;
    let _e239 = d;
    let _e240 = right;
    up = cross(_e239, _e240);
    let _e244 = unnamed.impostorCenter[3u];
    wide = _e244;
    let _e247 = unnamed.impostorShape[0u];
    tall = _e247;
    let _e248 = tall;
    let _e249 = flatLength;
    let _e251 = wide;
    let _e253 = d[1u];
    height = ((_e248 * _e249) + (_e251 * abs(_e253)));
    let _e257 = wide;
    let _e258 = flatLength;
    let _e260 = tall;
    let _e262 = d[1u];
    depth = ((_e257 * _e258) + (_e260 * abs(_e262)));
    let _e266 = dist;
    let _e267 = dist;
    let _e268 = depth;
    let _e270 = dist;
    spread = (_e266 / max((_e267 - _e268), (0.2f * _e270)));
    let _e274 = spread;
    let _e275 = right;
    let _e277 = uv_1[0u];
    let _e281 = wide;
    let _e283 = up;
    let _e285 = uv_1[1u];
    let _e289 = height;
    at_1 = ((((_e275 * ((_e277 * 2f) - 1f)) * _e281) + ((_e283 * (1f - (_e285 * 2f))) * _e289)) * _e274);
    let _e294 = unnamed.impostorCenter;
    let _e296 = at_1;
    local_12 = (_e294.xyz + _e296);
    let _e298 = azimuth;
    let _e303 = unnamed.impostorShape[1u];
    column = (fract((_e298 / 6.2831855f)) * _e303);
    let _e307 = unnamed.impostorShape[2u];
    if (_e307 > 1f) {
        let _e310 = d[1u];
        let _e315 = unnamed.impostorShape[3u];
        let _e320 = unnamed.impostorShape[2u];
        local_13 = (clamp((asin(clamp(_e310, -1f, 1f)) / _e315), 0f, 1f) * (_e320 - 1f));
    } else {
        local_13 = 0f;
    }
    let _e323 = local_13;
    row = _e323;
    let _e324 = column;
    let _e326 = row;
    let _e330 = unnamed.impostorShape[2u];
    cell_2 = vec2<f32>(floor(_e324), min(floor(_e326), max((_e330 - 2f), 0f)));
    let _e335 = column;
    let _e336 = row;
    let _e338 = cell_2;
    part = (vec2<f32>(_e335, _e336) - _e338);
    let _e341 = part[0u];
    let _e343 = part[1u];
    upper = ((_e341 + _e343) > 1f);
    let _e346 = upper;
    if _e346 {
        let _e347 = cell_2;
        local_14 = (_e347 + vec2(1f));
    } else {
        let _e350 = cell_2;
        local_14 = _e350;
    }
    let _e351 = local_14;
    a_2 = _e351;
    let _e352 = cell_2;
    b_1 = (_e352 + vec2<f32>(1f, 0f));
    let _e354 = cell_2;
    c = (_e354 + vec2<f32>(0f, 1f));
    let _e356 = upper;
    if _e356 {
        let _e358 = part[0u];
        let _e360 = part[1u];
        let _e364 = part[1u];
        let _e367 = part[0u];
        local_15 = vec3<f32>(((_e358 + _e360) - 1f), (1f - _e364), (1f - _e367));
    } else {
        let _e371 = part[0u];
        let _e374 = part[1u];
        let _e377 = part[0u];
        let _e379 = part[1u];
        local_15 = vec3<f32>(((1f - _e371) - _e374), _e377, _e379);
    }
    let _e381 = local_15;
    weights = _e381;
    let _e382 = weights;
    let _e383 = weights;
    weights = max(((_e382 * _e383) - vec3(0.04f)), vec3(0f));
    let _e390 = weights[0u];
    let _e392 = weights[1u];
    let _e395 = weights[2u];
    let _e397 = weights;
    weights = (_e397 / vec3(((_e390 + _e392) + _e395)));
    let _e401 = weights[1u];
    let _e403 = weights[0u];
    let _e404 = (_e401 > _e403);
    phi_572_ = _e404;
    if _e404 {
        let _e406 = weights[1u];
        let _e408 = weights[2u];
        phi_572_ = (_e406 >= _e408);
    }
    let _e411 = phi_572_;
    if _e411 {
        let _e412 = a_2;
        swap = _e412;
        let _e413 = b_1;
        a_2 = _e413;
        let _e414 = swap;
        b_1 = _e414;
        let _e415 = weights;
        weights = _e415.yxz;
    } else {
        let _e418 = weights[2u];
        let _e420 = weights[0u];
        if (_e418 > _e420) {
            let _e422 = a_2;
            swap_1 = _e422;
            let _e423 = c;
            a_2 = _e423;
            let _e424 = swap_1;
            c = _e424;
            let _e425 = weights;
            weights = _e425.zyx;
        }
    }
    let _e427 = a_2;
    param_32 = _e427;
    let _e429 = weights[0u];
    param_33 = _e429;
    let _e430 = viewAt_u0028_vf2_u003b_f1_u003b((&param_32), (&param_33));
    view0_ = _e430;
    let _e431 = b_1;
    param_34 = _e431;
    let _e433 = weights[1u];
    param_35 = _e433;
    let _e434 = viewAt_u0028_vf2_u003b_f1_u003b((&param_34), (&param_35));
    view1_ = _e434;
    let _e435 = c;
    param_36 = _e435;
    let _e437 = weights[2u];
    param_37 = _e437;
    let _e438 = viewAt_u0028_vf2_u003b_f1_u003b((&param_36), (&param_37));
    view2_ = _e438;
    let _e440 = a_2[0u];
    let _e442 = b_1[0u];
    let _e444 = c[0u];
    let _e445 = vec3<f32>(_e440, _e442, _e444);
    let _e448 = unnamed.impostorShape[1u];
    let _e449 = vec3(_e448);
    let _e453 = (_e445 - (floor((_e445 / _e449)) * _e449));
    viewColumns = vec4<f32>(_e453.x, _e453.y, _e453.z, 0f);
    let _e459 = a_2[1u];
    let _e461 = b_1[1u];
    let _e463 = c[1u];
    viewRows = vec4<f32>(_e459, _e461, _e463, 0f);
    cardAutumn = vec4<f32>(1f, 1f, 1f, 1f);
    let _e467 = unnamed.impostorSeason[3u];
    if (_e467 > 0f) {
        let _e470 = m_2[3];
        param_38 = _e470.xyz;
        let _e474 = unnamed.eyeTime[3u];
        param_39 = _e474;
        let _e475 = seasonAt_u0028_vf3_u003b_f1_u003b((&param_38), (&param_39));
        season_1 = _e475;
        let _e477 = unnamed.impostorSeason;
        let _e478 = _e477.xyz;
        cardAutumn[0u] = _e478.x;
        cardAutumn[1u] = _e478.y;
        cardAutumn[2u] = _e478.z;
        let _e486 = season_1[1u];
        viewColumns[3u] = _e486;
        let _e489 = season_1[2u];
        viewRows[3u] = _e489;
        let _e493 = unnamed.impostorTile[3u];
        if (_e493 > 0f) {
            let _e496 = season_1[0u];
            if (_e496 <= 0.001f) {
                let _e500 = unnamed.impostorShape[2u];
                let _e501 = viewRows;
                let _e504 = (_e501.xyz + vec3(_e500));
                viewRows[0u] = _e504.x;
                viewRows[1u] = _e504.y;
                viewRows[2u] = _e504.z;
            } else {
                let _e512 = season_1[0u];
                let _e516 = unnamed.impostorSeason[3u];
                cardAutumn[3u] = (1f - pow((1f - _e512), _e516));
            }
        }
    }
    let _e520 = at_1;
    cardPoint = _e520;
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
    let _e533 = unnamed.viewProjection;
    param_43 = _e533;
    let _e534 = farDepth_u0028_mf44_u003b((&param_43));
    cardEye[3u] = _e534;
    let _e536 = tint_1;
    instanceTint = _e536.xyz;
    let _e538 = p_1;
    cardWorld = _e538;
    let _e539 = p_1;
    let _e540 = m_2;
    let _e541 = local_12;
    swayed = (_e539 - (_e540 * vec4<f32>(_e541.x, _e541.y, _e541.z, 1f)).xyz);
    let _e550 = m_2[0];
    let _e551 = _e550.xyz;
    let _e554 = m_2[3][0u];
    turn0_ = vec4<f32>(_e551.x, _e551.y, _e551.z, _e554);
    let _e560 = m_2[1];
    let _e561 = _e560.xyz;
    let _e564 = m_2[3][1u];
    turn1_ = vec4<f32>(_e561.x, _e561.y, _e561.z, _e564);
    let _e570 = m_2[2];
    let _e571 = _e570.xyz;
    let _e574 = m_2[3][2u];
    turn2_ = vec4<f32>(_e571.x, _e571.y, _e571.z, _e574);
    let _e580 = unnamed.viewProjection;
    let _e581 = p_1;
    unnamed_1.gl_Position = (_e580 * vec4<f32>(_e581.x, _e581.y, _e581.z, 1f));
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
