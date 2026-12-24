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
    @location(6) member_6: vec3<f32>,
    @location(7) @interpolate(flat) member_7: vec4<f32>,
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

    let _e119 = (*m)[0][3u];
    let _e122 = (*m)[1][3u];
    let _e125 = (*m)[2][3u];
    w = vec3<f32>(_e119, _e122, _e125);
    let _e127 = w;
    let _e128 = w;
    along = dot(_e127, _e128);
    let _e130 = along;
    if (_e130 > 0.000000000001f) {
        let _e134 = (*m)[0][2u];
        let _e137 = (*m)[1][2u];
        let _e140 = (*m)[2][2u];
        let _e142 = w;
        let _e144 = along;
        local = (dot(vec3<f32>(_e134, _e137, _e140), _e142) / _e144);
    } else {
        local = 9f;
    }
    let _e146 = local;
    return _e146;
}

fn mantisWindLoad_u0028_f1_u003b(speed: ptr<function, f32>) -> f32 {
    var x: f32;

    let _e115 = (*speed);
    let _e116 = (*speed);
    x = ((_e115 * _e116) / 100f);
    let _e119 = x;
    let _e121 = x;
    return ((1.3f * _e119) / (1f + (0.3f * _e121)));
}

fn mantisWindHash_u0028_vi2_u003b_u1_u003b(cell: ptr<function, vec2<i32>>, seed: ptr<function, u32>) -> f32 {
    var h: u32;

    let _e116 = (*seed);
    let _e119 = (*cell)[0u];
    let _e124 = (*cell)[1u];
    h = (((_e116 * 2654435761u) ^ (bitcast<u32>(_e119) * 2246822519u)) ^ (bitcast<u32>(_e124) * 3266489917u));
    let _e128 = h;
    let _e131 = h;
    h = (_e131 ^ (_e128 >> u32(16i)));
    let _e133 = h;
    h = (_e133 * 2146121005u);
    let _e135 = h;
    let _e138 = h;
    h = (_e138 ^ (_e135 >> u32(15i)));
    let _e140 = h;
    h = (_e140 * 2221713035u);
    let _e142 = h;
    let _e145 = h;
    h = (_e145 ^ (_e142 >> u32(16i)));
    let _e147 = h;
    return (f32((_e147 >> u32(8i))) / 16777216f);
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

    let _e128 = (*p);
    q = floor(_e128);
    let _e130 = (*p);
    let _e131 = q;
    f = (_e130 - _e131);
    let _e133 = q;
    let _e135 = (*mask);
    a = (vec2<i32>(_e133) & vec2(_e135));
    let _e138 = q;
    let _e142 = (*mask);
    b = ((vec2<i32>(_e138) + vec2(1i)) & vec2(_e142));
    let _e145 = f;
    let _e146 = f;
    let _e148 = f;
    f = ((_e145 * _e146) * (vec2(3f) - (_e148 * 2f)));
    let _e153 = a;
    param = _e153;
    let _e154 = (*seed_1);
    param_1 = _e154;
    let _e155 = mantisWindHash_u0028_vi2_u003b_u1_u003b((&param), (&param_1));
    let _e157 = b[0u];
    let _e159 = a[1u];
    param_2 = vec2<i32>(_e157, _e159);
    let _e161 = (*seed_1);
    param_3 = _e161;
    let _e162 = mantisWindHash_u0028_vi2_u003b_u1_u003b((&param_2), (&param_3));
    let _e164 = f[0u];
    let _e167 = a[0u];
    let _e169 = b[1u];
    param_4 = vec2<i32>(_e167, _e169);
    let _e171 = (*seed_1);
    param_5 = _e171;
    let _e172 = mantisWindHash_u0028_vi2_u003b_u1_u003b((&param_4), (&param_5));
    let _e173 = b;
    param_6 = _e173;
    let _e174 = (*seed_1);
    param_7 = _e174;
    let _e175 = mantisWindHash_u0028_vi2_u003b_u1_u003b((&param_6), (&param_7));
    let _e177 = f[0u];
    let _e180 = f[1u];
    return mix(mix(_e155, _e162, _e164), mix(_e172, _e175, _e177), _e180);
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

    let _e124 = (*position_1);
    let _e126 = (*frame);
    let _e130 = unnamed_2.mantisWind[(_e126 + 1i)];
    let _e133 = (*frame);
    let _e137 = unnamed_2.mantisWind[_e133][3u];
    q_1 = ((_e124.xz - _e130.xy) / vec2(_e137));
    let _e140 = (*frame);
    let _e145 = unnamed_2.mantisWind[(_e140 + 1i)][3u];
    seed_2 = u32(_e145);
    let _e147 = q_1;
    param_8 = _e147;
    param_9 = 63i;
    let _e148 = seed_2;
    param_10 = _e148;
    let _e149 = mantisWindNoise_u0028_vf2_u003b_i1_u003b_u1_u003b((&param_8), (&param_9), (&param_10));
    let _e151 = q_1;
    param_11 = ((_e151 * 2f) + vec2<f32>(17.25f, 5.75f));
    param_12 = 127i;
    let _e154 = seed_2;
    param_13 = _e154;
    let _e155 = mantisWindNoise_u0028_vf2_u003b_i1_u003b_u1_u003b((&param_11), (&param_12), (&param_13));
    n = ((0.65f * _e149) + (0.35f * _e155));
    let _e158 = n;
    return smoothstep(0.2f, 0.8f, _e158);
}

fn mantisWindFrame_u0028_f1_u003b(time: ptr<function, f32>) -> i32 {
    var phi_759_: bool;

    let _e114 = (*time);
    let _e118 = unnamed_2.mantisWind[1i][2u];
    let _e119 = (_e114 != _e118);
    phi_759_ = _e119;
    if _e119 {
        let _e120 = (*time);
        let _e124 = unnamed_2.mantisWind[44i][2u];
        phi_759_ = (_e120 == _e124);
    }
    let _e127 = phi_759_;
    return select(0i, 43i, _e127);
}

fn windAt_u0028_vf3_u003b_f1_u003b(position_2: ptr<function, vec3<f32>>, time_1: ptr<function, f32>) -> vec3<f32> {
    var frame_1: i32;
    var param_14: f32;
    var mean: vec2<f32>;
    var speed_1: f32;
    var param_15: vec3<f32>;
    var param_16: i32;

    let _e121 = (*time_1);
    param_14 = _e121;
    let _e122 = mantisWindFrame_u0028_f1_u003b((&param_14));
    frame_1 = _e122;
    let _e123 = frame_1;
    let _e126 = unnamed_2.mantisWind[_e123];
    mean = _e126.xy;
    let _e128 = mean;
    if all((_e128 == vec2<f32>(0f, 0f))) {
        return vec3<f32>(0f, 0f, 0f);
    }
    let _e131 = frame_1;
    let _e135 = unnamed_2.mantisWind[_e131][2u];
    let _e136 = (*position_2);
    param_15 = _e136;
    let _e137 = frame_1;
    param_16 = _e137;
    let _e138 = mantisWindGust_u0028_vf3_u003b_i1_u003b((&param_15), (&param_16));
    speed_1 = (1f + (_e135 * (_e138 - 0.5f)));
    let _e143 = mean[0u];
    let _e144 = speed_1;
    let _e147 = mean[1u];
    let _e148 = speed_1;
    return vec3<f32>((_e143 * _e144), 0f, (_e147 * _e148));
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
    var phi_1263_: bool;

    let _e153 = (*time_2);
    param_17 = _e153;
    let _e154 = mantisWindFrame_u0028_f1_u003b((&param_17));
    frame_2 = _e154;
    let _e156 = (*v).position;
    let _e157 = (*root);
    stem = (_e156 - _e157);
    let _e160 = (*v).position;
    at = _e160;
    let _e161 = stem;
    reach = length(_e161);
    let _e163 = frame_2;
    let _e166 = unnamed_2.mantisWind[_e163];
    mean_1 = _e166.xy;
    let _e168 = mean_1;
    if all((_e168 == vec2<f32>(0f, 0f))) {
        local_1 = vec3<f32>(0f, 0f, 0f);
    } else {
        let _e172 = mean_1[0u];
        let _e174 = mean_1[1u];
        local_1 = normalize(vec3<f32>(_e172, 0f, _e174));
    }
    let _e177 = local_1;
    along_1 = _e177;
    let _e179 = along_1[2u];
    let _e182 = along_1[0u];
    across = vec3<f32>(-(_e179), 0f, _e182);
    let _e185 = (*root)[0u];
    let _e188 = (*root)[2u];
    phase = (6.2831855f * fract(((_e185 * 0.379f) + (_e188 * 0.617f))));
    bend = vec3<f32>(0f, 0f, 0f);
    let _e194 = (*amount)[0u];
    if (_e194 != 0f) {
        let _e196 = (*root);
        param_18 = _e196;
        let _e197 = (*time_2);
        param_19 = _e197;
        let _e198 = windAt_u0028_vf3_u003b_f1_u003b((&param_18), (&param_19));
        param_20 = length(_e198);
        let _e200 = mantisWindLoad_u0028_f1_u003b((&param_20));
        load = _e200;
        let _e201 = load;
        let _e203 = (*amount)[0u];
        let _e205 = along_1;
        let _e206 = (*time_2);
        let _e207 = (*rate);
        let _e209 = phase;
        let _e215 = across;
        let _e217 = (*time_2);
        let _e218 = (*rate);
        let _e221 = phase;
        bend = (((_e205 * (0.8f + (0.2f * sin(((_e206 * _e207) + _e209))))) + ((_e215 * 0.15f) * sin((((_e217 * _e218) * 0.73f) + (2f * _e221))))) * (_e201 * _e203));
    }
    let _e229 = (*amount)[3u];
    if (_e229 == 0f) {
        local_2 = 0i;
    } else {
        let _e231 = frame_2;
        let _e236 = unnamed_2.mantisWind[(_e231 + 2i)][0u];
        local_2 = i32(_e236);
    }
    let _e238 = local_2;
    contacts = _e238;
    push = vec2<f32>(0f, 0f);
    i = 0i;
    loop {
        let _e239 = i;
        let _e240 = contacts;
        if (_e239 < _e240) {
            let _e242 = frame_2;
            let _e244 = i;
            let _e248 = unnamed_2.mantisWind[((_e242 + 3i) + _e244)];
            contact = _e248;
            let _e249 = at;
            let _e251 = contact;
            away = (_e249.xz - _e251.xz);
            let _e254 = away;
            distance_ = length(_e254);
            let _e256 = distance_;
            let _e258 = contact[3u];
            if (_e256 >= _e258) {
                continue;
            }
            let _e260 = frame_2;
            let _e262 = i;
            let _e265 = i;
            let _e276 = unnamed_2.mantisWind[((_e260 + 35i) + (_e262 / 4i))][(_e265 - (i32(floor((f32(_e265) / f32(4i)))) * 4i))];
            strength = _e276;
            let _e277 = distance_;
            let _e279 = contact[3u];
            near = (1f - smoothstep(0.3f, 1f, (_e277 / _e279)));
            let _e284 = (*root)[1u];
            let _e286 = contact[1u];
            let _e290 = contact[3u];
            let _e294 = near;
            near = (_e294 * (1f - smoothstep(1f, 2f, (abs((_e284 - _e286)) / _e290))));
            let _e296 = away;
            let _e297 = distance_;
            let _e301 = near;
            let _e303 = strength;
            let _e305 = push;
            push = (_e305 + (((_e296 / vec2(max(_e297, 0.001f))) * _e301) * _e303));
            continue;
        } else {
            break;
        }
        continuing {
            let _e307 = i;
            i = (_e307 + 1i);
        }
    }
    let _e309 = push;
    pressed = length(_e309);
    let _e311 = pressed;
    if (_e311 > 1.5f) {
        let _e313 = pressed;
        let _e315 = push;
        push = (_e315 * (1.5f / _e313));
    }
    let _e318 = (*amount)[3u];
    let _e319 = push;
    let _e321 = bend;
    let _e323 = (_e321.xz + (_e319 * _e318));
    bend[0u] = _e323.x;
    bend[2u] = _e323.y;
    let _e328 = bend;
    let _e331 = reach;
    if (any((_e328 != vec3<f32>(0f, 0f, 0f))) && (_e331 > 0.0001f)) {
        let _e334 = stem;
        let _e335 = reach;
        from_ = (_e334 / vec3(_e335));
        let _e338 = stem;
        let _e339 = bend;
        to = normalize((_e338 + _e339));
        let _e342 = from_;
        let _e343 = to;
        axis = cross(_e342, _e343);
        let _e345 = (*root);
        let _e346 = to;
        let _e347 = reach;
        (*v).position = (_e345 + (_e346 * _e347));
        let _e351 = from_;
        let _e352 = to;
        turn = (1f + dot(_e351, _e352));
        let _e355 = turn;
        if (_e355 > 0.001f) {
            let _e357 = axis;
            let _e359 = (*v).normal;
            let _e361 = axis;
            let _e362 = axis;
            let _e364 = (*v).normal;
            let _e367 = turn;
            let _e372 = (*v).normal;
            (*v).normal = (_e372 + (cross(_e357, _e359) + (cross(_e361, cross(_e362, _e364)) / vec3(_e367))));
        }
    }
    let _e376 = (*amount)[1u];
    let _e377 = (_e376 != 0f);
    phi_1263_ = _e377;
    if !(_e377) {
        let _e380 = (*amount)[2u];
        phi_1263_ = (_e380 != 0f);
    }
    let _e383 = phi_1263_;
    if _e383 {
        let _e384 = at;
        param_21 = _e384;
        let _e385 = (*time_2);
        param_22 = _e385;
        let _e386 = windAt_u0028_vf3_u003b_f1_u003b((&param_21), (&param_22));
        param_23 = length(_e386);
        let _e388 = mantisWindLoad_u0028_f1_u003b((&param_23));
        load_1 = _e388;
        let _e389 = (*time_2);
        let _e390 = (*rate);
        let _e393 = phase;
        let _e395 = stem;
        wave = ((((_e389 * _e390) * 2.6f) + _e393) + dot(_e395, vec3<f32>(0.9f, 0.6f, 1.1f)));
        let _e398 = load_1;
        let _e400 = (*amount)[1u];
        let _e402 = along_1;
        let _e403 = wave;
        let _e408 = wave;
        let _e414 = across;
        let _e416 = wave;
        let _e423 = (*v).position;
        (*v).position = (_e423 + ((((_e402 * (0.45f + (0.35f * sin(_e403)))) + vec3<f32>(0f, (0.4f * sin((_e408 * 1.31f))), 0f)) + ((_e414 * 0.3f) * sin((_e416 * 0.83f)))) * (_e398 * _e400)));
        let _e426 = (*time_2);
        let _e427 = (*rate);
        let _e430 = stem;
        flutter = (((_e426 * _e427) * 7f) + dot(_e430, vec3<f32>(13f, 9f, 11f)));
        let _e433 = load_1;
        let _e436 = (*amount)[2u];
        let _e438 = flutter;
        let _e440 = flutter;
        let _e444 = flutter;
        let _e450 = (*v).position;
        (*v).position = (_e450 + (vec3<f32>(sin(_e438), sin(((_e440 * 1.17f) + 2f)), cos((_e444 * 0.91f))) * (min(_e433, 1f) * _e436)));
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

    let _e127 = (*m_1)[1];
    scale = length(_e127.xyz);
    let _e131 = (*local_3)[1u];
    let _e135 = unnamed.impostorSway[1u];
    h_1 = (max(_e131, 0f) / _e135);
    let _e137 = (*m_1);
    let _e138 = (*local_3);
    v_1 = Vertex((_e137 * vec4<f32>(_e138.x, _e138.y, _e138.z, 1f)).xyz, vec3<f32>(0f, 1f, 0f), vec4<f32>(1f, 1f, 1f, 1f));
    let _e148 = unnamed.impostorSway[0u];
    if (_e148 != 0f) {
        let _e150 = scale;
        let _e153 = unnamed.impostorSway[0u];
        let _e155 = h_1;
        let _e157 = h_1;
        let _e162 = unnamed.impostorSway[2u];
        let _e163 = scale;
        let _e166 = v_1;
        param_24 = _e166;
        let _e168 = (*m_1)[3];
        param_25 = _e168.xyz;
        param_26 = vec4<f32>((((_e150 * _e153) * _e155) * _e157), 0f, 0f, 0f);
        param_27 = (_e162 / sqrt(_e163));
        let _e170 = (*time_3);
        param_28 = _e170;
        windBend_u0028_struct_u002d_Vertex_u002d_vf3_u002d_vf3_u002d_vf41_u003b_vf3_u003b_vf4_u003b_f1_u003b_f1_u003b((&param_24), (&param_25), (&param_26), (&param_27), (&param_28));
        let _e171 = param_24;
        v_1 = _e171;
    }
    let _e173 = tint_1[3u];
    if (_e173 > 1f) {
        let _e176 = (*m_1)[3];
        let _e179 = unnamed.eyeTime;
        let _e183 = tint_1[3u];
        local_4 = smoothstep(0f, 0.2f, (1f - (distance(_e176.xyz, _e179.xyz) / _e183)));
    } else {
        local_4 = 1f;
    }
    let _e187 = local_4;
    left = _e187;
    let _e189 = (*m_1)[3];
    let _e192 = v_1.position;
    let _e194 = (*m_1)[3];
    let _e197 = left;
    return (_e189.xyz + ((_e192 - _e194.xyz) * _e197));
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

    let _e127 = (*time_4);
    param_29 = _e127;
    let _e128 = mantisWindFrame_u0028_f1_u003b((&param_29));
    let _e132 = unnamed_2.mantisWind[(_e128 + 2i)];
    season = _e132;
    let _e134 = season[3u];
    if (_e134 == 0f) {
        return vec4<f32>(1f, 0f, 0f, 0.3f);
    }
    let _e137 = season[1u];
    let _e139 = season[2u];
    let _e140 = (*root_1);
    param_30 = vec2<i32>(floor((_e140.xz * 4f)));
    param_31 = 283u;
    let _e145 = mantisWindHash_u0028_vi2_u003b_u1_u003b((&param_30), (&param_31));
    y = (_e137 + (_e139 * ((2f * _e145) - 1f)));
    let _e150 = y;
    let _e152 = y;
    y = (_e152 - floor(_e150));
    let _e154 = y;
    if (_e154 < 0.3f) {
        let _e156 = y;
        local_5 = smoothstep(0.03f, 0.13f, _e156);
    } else {
        let _e158 = y;
        local_5 = (1f - smoothstep(0.6f, 0.73f, _e158));
    }
    let _e161 = local_5;
    leaves = _e161;
    let _e162 = y;
    if (_e162 < 0.3f) {
        let _e164 = y;
        local_6 = (1f - smoothstep(0.95f, 1.03f, (_e164 + 1f)));
    } else {
        let _e168 = y;
        if (_e168 < 0.8f) {
            let _e170 = y;
            local_7 = smoothstep(0.47f, 0.62f, _e170);
        } else {
            let _e172 = y;
            local_7 = (1f - smoothstep(0.95f, 1.03f, _e172));
        }
        let _e175 = local_7;
        local_6 = _e175;
    }
    let _e176 = local_6;
    turned = _e176;
    let _e177 = y;
    if (_e177 < 0.3f) {
        let _e179 = y;
        local_8 = (1f - smoothstep(0.08f, 0.27f, _e179));
    } else {
        let _e182 = y;
        local_8 = select(1f, 0f, (_e182 < 0.9f));
    }
    let _e185 = local_8;
    young = _e185;
    let _e186 = leaves;
    let _e187 = turned;
    let _e188 = young;
    let _e189 = y;
    return vec4<f32>(_e186, _e187, _e188, _e189);
}

fn viewAt_u0028_vf2_u003b_f1_u003b(cell_1: ptr<function, vec2<f32>>, weight: ptr<function, f32>) -> vec4<f32> {
    var a_1: f32;
    var e: f32;
    var local_9: f32;

    let _e119 = (*cell_1)[0u];
    let _e123 = unnamed.impostorShape[1u];
    a_1 = ((_e119 * 6.2831855f) / _e123);
    let _e127 = unnamed.impostorShape[2u];
    if (_e127 > 1f) {
        let _e130 = (*cell_1)[1u];
        let _e133 = unnamed.impostorShape[3u];
        let _e137 = unnamed.impostorShape[2u];
        local_9 = ((_e130 * _e133) / (_e137 - 1f));
    } else {
        local_9 = 0f;
    }
    let _e140 = local_9;
    e = _e140;
    let _e141 = a_1;
    let _e143 = e;
    let _e146 = e;
    let _e148 = a_1;
    let _e150 = e;
    let _e153 = (*weight);
    return vec4<f32>((sin(_e141) * cos(_e143)), sin(_e146), (cos(_e148) * cos(_e150)), _e153);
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

    let _e158 = model0_1;
    let _e159 = model1_1;
    let _e160 = model2_1;
    let _e161 = model3_1;
    m_2 = mat4x4<f32>(vec4<f32>(_e158.x, _e158.y, _e158.z, _e158.w), vec4<f32>(_e159.x, _e159.y, _e159.z, _e159.w), vec4<f32>(_e160.x, _e160.y, _e160.z, _e160.w), vec4<f32>(_e161.x, _e161.y, _e161.z, _e161.w));
    let _e183 = m_2;
    let _e193 = unnamed.eyeTime;
    let _e196 = m_2[3];
    let _e201 = unnamed.impostorCenter;
    eye = ((_naga_inverse_3x3_f32(mat3x3<f32>(_e183[0].xyz, _e183[1].xyz, _e183[2].xyz)) * (_e193.xyz - _e196.xyz)) - _e201.xyz);
    let _e204 = eye;
    dist = max(length(_e204), 0.0001f);
    let _e207 = eye;
    let _e208 = dist;
    d = (_e207 / vec3(_e208));
    let _e211 = d;
    flatLength = length(_e211.xz);
    let _e214 = flatLength;
    if (_e214 > 0.00001f) {
        let _e217 = d[0u];
        let _e219 = d[2u];
        local_10 = atan2(_e217, _e219);
    } else {
        local_10 = 0f;
    }
    let _e221 = local_10;
    azimuth = _e221;
    let _e222 = flatLength;
    if (_e222 > 0.00001f) {
        let _e225 = d[2u];
        let _e227 = d[0u];
        let _e230 = flatLength;
        local_11 = (vec3<f32>(_e225, 0f, -(_e227)) / vec3(_e230));
    } else {
        local_11 = vec3<f32>(1f, 0f, 0f);
    }
    let _e233 = local_11;
    right = _e233;
    let _e234 = d;
    let _e235 = right;
    up = cross(_e234, _e235);
    let _e239 = unnamed.impostorCenter[3u];
    wide = _e239;
    let _e242 = unnamed.impostorShape[0u];
    tall = _e242;
    let _e243 = tall;
    let _e244 = flatLength;
    let _e246 = wide;
    let _e248 = d[1u];
    height = ((_e243 * _e244) + (_e246 * abs(_e248)));
    let _e252 = wide;
    let _e253 = flatLength;
    let _e255 = tall;
    let _e257 = d[1u];
    depth = ((_e252 * _e253) + (_e255 * abs(_e257)));
    let _e261 = dist;
    let _e262 = dist;
    let _e263 = depth;
    let _e265 = dist;
    spread = (_e261 / max((_e262 - _e263), (0.2f * _e265)));
    let _e269 = spread;
    let _e270 = right;
    let _e272 = uv_1[0u];
    let _e276 = wide;
    let _e278 = up;
    let _e280 = uv_1[1u];
    let _e284 = height;
    at_1 = ((((_e270 * ((_e272 * 2f) - 1f)) * _e276) + ((_e278 * (1f - (_e280 * 2f))) * _e284)) * _e269);
    let _e289 = unnamed.impostorCenter;
    let _e291 = at_1;
    local_12 = (_e289.xyz + _e291);
    let _e293 = azimuth;
    let _e298 = unnamed.impostorShape[1u];
    column = (fract((_e293 / 6.2831855f)) * _e298);
    let _e302 = unnamed.impostorShape[2u];
    if (_e302 > 1f) {
        let _e305 = d[1u];
        let _e310 = unnamed.impostorShape[3u];
        let _e315 = unnamed.impostorShape[2u];
        local_13 = (clamp((asin(clamp(_e305, -1f, 1f)) / _e310), 0f, 1f) * (_e315 - 1f));
    } else {
        local_13 = 0f;
    }
    let _e318 = local_13;
    row = _e318;
    let _e319 = column;
    let _e321 = row;
    let _e325 = unnamed.impostorShape[2u];
    cell_2 = vec2<f32>(floor(_e319), min(floor(_e321), max((_e325 - 2f), 0f)));
    let _e330 = column;
    let _e331 = row;
    let _e333 = cell_2;
    part = (vec2<f32>(_e330, _e331) - _e333);
    let _e336 = part[0u];
    let _e338 = part[1u];
    upper = ((_e336 + _e338) > 1f);
    let _e341 = upper;
    if _e341 {
        let _e342 = cell_2;
        local_14 = (_e342 + vec2(1f));
    } else {
        let _e345 = cell_2;
        local_14 = _e345;
    }
    let _e346 = local_14;
    a_2 = _e346;
    let _e347 = cell_2;
    b_1 = (_e347 + vec2<f32>(1f, 0f));
    let _e349 = cell_2;
    c = (_e349 + vec2<f32>(0f, 1f));
    let _e351 = upper;
    if _e351 {
        let _e353 = part[0u];
        let _e355 = part[1u];
        let _e359 = part[1u];
        let _e362 = part[0u];
        local_15 = vec3<f32>(((_e353 + _e355) - 1f), (1f - _e359), (1f - _e362));
    } else {
        let _e366 = part[0u];
        let _e369 = part[1u];
        let _e372 = part[0u];
        let _e374 = part[1u];
        local_15 = vec3<f32>(((1f - _e366) - _e369), _e372, _e374);
    }
    let _e376 = local_15;
    weights = _e376;
    let _e377 = weights;
    let _e378 = weights;
    weights = max(((_e377 * _e378) - vec3(0.04f)), vec3(0f));
    let _e385 = weights[0u];
    let _e387 = weights[1u];
    let _e390 = weights[2u];
    let _e392 = weights;
    weights = (_e392 / vec3(((_e385 + _e387) + _e390)));
    let _e396 = weights[1u];
    let _e398 = weights[0u];
    let _e399 = (_e396 > _e398);
    phi_572_ = _e399;
    if _e399 {
        let _e401 = weights[1u];
        let _e403 = weights[2u];
        phi_572_ = (_e401 >= _e403);
    }
    let _e406 = phi_572_;
    if _e406 {
        let _e407 = a_2;
        swap = _e407;
        let _e408 = b_1;
        a_2 = _e408;
        let _e409 = swap;
        b_1 = _e409;
        let _e410 = weights;
        weights = _e410.yxz;
    } else {
        let _e413 = weights[2u];
        let _e415 = weights[0u];
        if (_e413 > _e415) {
            let _e417 = a_2;
            swap_1 = _e417;
            let _e418 = c;
            a_2 = _e418;
            let _e419 = swap_1;
            c = _e419;
            let _e420 = weights;
            weights = _e420.zyx;
        }
    }
    let _e422 = a_2;
    param_32 = _e422;
    let _e424 = weights[0u];
    param_33 = _e424;
    let _e425 = viewAt_u0028_vf2_u003b_f1_u003b((&param_32), (&param_33));
    view0_ = _e425;
    let _e426 = b_1;
    param_34 = _e426;
    let _e428 = weights[1u];
    param_35 = _e428;
    let _e429 = viewAt_u0028_vf2_u003b_f1_u003b((&param_34), (&param_35));
    view1_ = _e429;
    let _e430 = c;
    param_36 = _e430;
    let _e432 = weights[2u];
    param_37 = _e432;
    let _e433 = viewAt_u0028_vf2_u003b_f1_u003b((&param_36), (&param_37));
    view2_ = _e433;
    let _e435 = a_2[0u];
    let _e437 = b_1[0u];
    let _e439 = c[0u];
    let _e440 = vec3<f32>(_e435, _e437, _e439);
    let _e443 = unnamed.impostorShape[1u];
    let _e444 = vec3(_e443);
    let _e448 = (_e440 - (floor((_e440 / _e444)) * _e444));
    viewColumns = vec4<f32>(_e448.x, _e448.y, _e448.z, 0f);
    let _e454 = a_2[1u];
    let _e456 = b_1[1u];
    let _e458 = c[1u];
    viewRows = vec4<f32>(_e454, _e456, _e458, 0f);
    cardAutumn = vec4<f32>(1f, 1f, 1f, 1f);
    let _e462 = unnamed.impostorSeason[3u];
    if (_e462 > 0f) {
        let _e465 = m_2[3];
        param_38 = _e465.xyz;
        let _e469 = unnamed.eyeTime[3u];
        param_39 = _e469;
        let _e470 = seasonAt_u0028_vf3_u003b_f1_u003b((&param_38), (&param_39));
        season_1 = _e470;
        let _e472 = unnamed.impostorSeason;
        let _e473 = _e472.xyz;
        cardAutumn[0u] = _e473.x;
        cardAutumn[1u] = _e473.y;
        cardAutumn[2u] = _e473.z;
        let _e481 = season_1[1u];
        viewColumns[3u] = _e481;
        let _e484 = season_1[2u];
        viewRows[3u] = _e484;
        let _e488 = unnamed.impostorTile[3u];
        if (_e488 > 0f) {
            let _e491 = season_1[0u];
            if (_e491 <= 0.001f) {
                let _e495 = unnamed.impostorShape[2u];
                let _e496 = viewRows;
                let _e499 = (_e496.xyz + vec3(_e495));
                viewRows[0u] = _e499.x;
                viewRows[1u] = _e499.y;
                viewRows[2u] = _e499.z;
            } else {
                let _e507 = season_1[0u];
                let _e511 = unnamed.impostorSeason[3u];
                cardAutumn[3u] = (1f - pow((1f - _e507), _e511));
            }
        }
    }
    let _e515 = at_1;
    cardPoint = _e515;
    let _e516 = eye;
    cardEye = vec4<f32>(_e516.x, _e516.y, _e516.z, 9f);
    let _e521 = m_2;
    param_40 = _e521;
    let _e522 = local_12;
    param_41 = _e522;
    let _e525 = unnamed.eyeTime[3u];
    param_42 = _e525;
    let _e526 = place_u0028_mf44_u003b_vf3_u003b_f1_u003b((&param_40), (&param_41), (&param_42));
    p_1 = _e526;
    let _e528 = unnamed.lightViewProjection;
    let _e529 = p_1;
    unnamed_1.gl_Position = (_e528 * vec4<f32>(_e529.x, _e529.y, _e529.z, 1f));
    let _e537 = unnamed.lightViewProjection;
    param_43 = _e537;
    let _e538 = farDepth_u0028_mf44_u003b((&param_43));
    cardEye[3u] = _e538;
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
