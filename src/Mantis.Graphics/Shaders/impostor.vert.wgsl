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
var<private> position_4: vec3<f32>;
var<private> normal_1: vec3<f32>;
var<private> color_1: vec4<f32>;

fn mantisWindHash_u0028_vi2_u003b_u1_u003b(cell: ptr<function, vec2<i32>>, seed: ptr<function, u32>) -> f32 {
    var h: u32;

    let _e122 = (*seed);
    let _e125 = (*cell)[0u];
    let _e130 = (*cell)[1u];
    h = (((_e122 * 2654435761u) ^ (bitcast<u32>(_e125) * 2246822519u)) ^ (bitcast<u32>(_e130) * 3266489917u));
    let _e134 = h;
    let _e137 = h;
    h = (_e137 ^ (_e134 >> u32(16i)));
    let _e139 = h;
    h = (_e139 * 2146121005u);
    let _e141 = h;
    let _e144 = h;
    h = (_e144 ^ (_e141 >> u32(15i)));
    let _e146 = h;
    h = (_e146 * 2221713035u);
    let _e148 = h;
    let _e151 = h;
    h = (_e151 ^ (_e148 >> u32(16i)));
    let _e153 = h;
    return (f32((_e153 >> u32(8i))) / 16777216f);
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

    let _e134 = (*p);
    q = floor(_e134);
    let _e136 = (*p);
    let _e137 = q;
    f = (_e136 - _e137);
    let _e139 = q;
    let _e141 = (*mask);
    a = (vec2<i32>(_e139) & vec2(_e141));
    let _e144 = q;
    let _e148 = (*mask);
    b = ((vec2<i32>(_e144) + vec2(1i)) & vec2(_e148));
    let _e151 = f;
    let _e152 = f;
    let _e154 = f;
    f = ((_e151 * _e152) * (vec2(3f) - (_e154 * 2f)));
    let _e159 = a;
    param = _e159;
    let _e160 = (*seed_1);
    param_1 = _e160;
    let _e161 = mantisWindHash_u0028_vi2_u003b_u1_u003b((&param), (&param_1));
    let _e163 = b[0u];
    let _e165 = a[1u];
    param_2 = vec2<i32>(_e163, _e165);
    let _e167 = (*seed_1);
    param_3 = _e167;
    let _e168 = mantisWindHash_u0028_vi2_u003b_u1_u003b((&param_2), (&param_3));
    let _e170 = f[0u];
    let _e173 = a[0u];
    let _e175 = b[1u];
    param_4 = vec2<i32>(_e173, _e175);
    let _e177 = (*seed_1);
    param_5 = _e177;
    let _e178 = mantisWindHash_u0028_vi2_u003b_u1_u003b((&param_4), (&param_5));
    let _e179 = b;
    param_6 = _e179;
    let _e180 = (*seed_1);
    param_7 = _e180;
    let _e181 = mantisWindHash_u0028_vi2_u003b_u1_u003b((&param_6), (&param_7));
    let _e183 = f[0u];
    let _e186 = f[1u];
    return mix(mix(_e161, _e168, _e170), mix(_e178, _e181, _e183), _e186);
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

    let _e130 = (*position_1);
    let _e132 = (*frame);
    let _e136 = unnamed_2.mantisWind[(_e132 + 1i)];
    let _e139 = (*frame);
    let _e143 = unnamed_2.mantisWind[_e139][3u];
    q_1 = ((_e130.xz - _e136.xy) / vec2(_e143));
    let _e146 = (*frame);
    let _e151 = unnamed_2.mantisWind[(_e146 + 1i)][3u];
    seed_2 = u32(_e151);
    let _e153 = q_1;
    param_8 = _e153;
    param_9 = 63i;
    let _e154 = seed_2;
    param_10 = _e154;
    let _e155 = mantisWindNoise_u0028_vf2_u003b_i1_u003b_u1_u003b((&param_8), (&param_9), (&param_10));
    let _e157 = q_1;
    param_11 = ((_e157 * 2f) + vec2<f32>(17.25f, 5.75f));
    param_12 = 127i;
    let _e160 = seed_2;
    param_13 = _e160;
    let _e161 = mantisWindNoise_u0028_vf2_u003b_i1_u003b_u1_u003b((&param_11), (&param_12), (&param_13));
    n = ((0.65f * _e155) + (0.35f * _e161));
    let _e164 = n;
    return smoothstep(0.2f, 0.8f, _e164);
}

fn mantisWindFrame_u0028_f1_u003b(time: ptr<function, f32>) -> i32 {
    var phi_831_: bool;

    let _e120 = (*time);
    let _e124 = unnamed_2.mantisWind[1i][2u];
    let _e125 = (_e120 != _e124);
    phi_831_ = _e125;
    if _e125 {
        let _e126 = (*time);
        let _e130 = unnamed_2.mantisWind[44i][2u];
        phi_831_ = (_e126 == _e130);
    }
    let _e133 = phi_831_;
    return select(0i, 43i, _e133);
}

fn windGust_u0028_vf3_u003b_f1_u003b(position_2: ptr<function, vec3<f32>>, time_1: ptr<function, f32>) -> f32 {
    var frame_1: i32;
    var param_14: f32;
    var local: f32;
    var param_15: vec3<f32>;
    var param_16: i32;

    let _e126 = (*time_1);
    param_14 = _e126;
    let _e127 = mantisWindFrame_u0028_f1_u003b((&param_14));
    frame_1 = _e127;
    let _e128 = frame_1;
    let _e131 = unnamed_2.mantisWind[_e128];
    if all((_e131.xy == vec2<f32>(0f, 0f))) {
        local = 0.5f;
    } else {
        let _e135 = frame_1;
        let _e139 = unnamed_2.mantisWind[_e135][2u];
        let _e140 = (*position_2);
        param_15 = _e140;
        let _e141 = frame_1;
        param_16 = _e141;
        let _e142 = mantisWindGust_u0028_vf3_u003b_i1_u003b((&param_15), (&param_16));
        local = (0.5f + (_e139 * (_e142 - 0.5f)));
    }
    let _e146 = local;
    return _e146;
}

fn farDepth_u0028_mf44_u003b(m: ptr<function, mat4x4<f32>>) -> f32 {
    var w: vec3<f32>;
    var along: f32;
    var local_1: f32;

    let _e125 = (*m)[0][3u];
    let _e128 = (*m)[1][3u];
    let _e131 = (*m)[2][3u];
    w = vec3<f32>(_e125, _e128, _e131);
    let _e133 = w;
    let _e134 = w;
    along = dot(_e133, _e134);
    let _e136 = along;
    if (_e136 > 0.000000000001f) {
        let _e140 = (*m)[0][2u];
        let _e143 = (*m)[1][2u];
        let _e146 = (*m)[2][2u];
        let _e148 = w;
        let _e150 = along;
        local_1 = (dot(vec3<f32>(_e140, _e143, _e146), _e148) / _e150);
    } else {
        local_1 = 9f;
    }
    let _e152 = local_1;
    return _e152;
}

fn mantisWindLoad_u0028_f1_u003b(speed: ptr<function, f32>) -> f32 {
    var x: f32;

    let _e121 = (*speed);
    let _e122 = (*speed);
    x = ((_e121 * _e122) / 100f);
    let _e125 = x;
    let _e127 = x;
    return ((1.3f * _e125) / (1f + (0.3f * _e127)));
}

fn windAt_u0028_vf3_u003b_f1_u003b(position_3: ptr<function, vec3<f32>>, time_2: ptr<function, f32>) -> vec3<f32> {
    var frame_2: i32;
    var param_17: f32;
    var mean: vec2<f32>;
    var speed_1: f32;
    var param_18: vec3<f32>;
    var param_19: i32;

    let _e127 = (*time_2);
    param_17 = _e127;
    let _e128 = mantisWindFrame_u0028_f1_u003b((&param_17));
    frame_2 = _e128;
    let _e129 = frame_2;
    let _e132 = unnamed_2.mantisWind[_e129];
    mean = _e132.xy;
    let _e134 = mean;
    if all((_e134 == vec2<f32>(0f, 0f))) {
        return vec3<f32>(0f, 0f, 0f);
    }
    let _e137 = frame_2;
    let _e141 = unnamed_2.mantisWind[_e137][2u];
    let _e142 = (*position_3);
    param_18 = _e142;
    let _e143 = frame_2;
    param_19 = _e143;
    let _e144 = mantisWindGust_u0028_vf3_u003b_i1_u003b((&param_18), (&param_19));
    speed_1 = (1f + (_e141 * (_e144 - 0.5f)));
    let _e149 = mean[0u];
    let _e150 = speed_1;
    let _e153 = mean[1u];
    let _e154 = speed_1;
    return vec3<f32>((_e149 * _e150), 0f, (_e153 * _e154));
}

fn windBend_u0028_struct_u002d_Vertex_u002d_vf3_u002d_vf3_u002d_vf41_u003b_vf3_u003b_vf4_u003b_f1_u003b_f1_u003b(v: ptr<function, Vertex>, root: ptr<function, vec3<f32>>, amount: ptr<function, vec4<f32>>, rate: ptr<function, f32>, time_3: ptr<function, f32>) {
    var frame_3: i32;
    var param_20: f32;
    var stem: vec3<f32>;
    var at: vec3<f32>;
    var reach: f32;
    var mean_1: vec2<f32>;
    var along_1: vec3<f32>;
    var local_2: vec3<f32>;
    var across: vec3<f32>;
    var phase: f32;
    var bend: vec3<f32>;
    var load: f32;
    var param_21: vec3<f32>;
    var param_22: f32;
    var param_23: f32;
    var contacts: i32;
    var local_3: i32;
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
    var param_24: vec3<f32>;
    var param_25: f32;
    var param_26: f32;
    var wave: f32;
    var flutter: f32;
    var phi_1363_: bool;

    let _e159 = (*time_3);
    param_20 = _e159;
    let _e160 = mantisWindFrame_u0028_f1_u003b((&param_20));
    frame_3 = _e160;
    let _e162 = (*v).position;
    let _e163 = (*root);
    stem = (_e162 - _e163);
    let _e166 = (*v).position;
    at = _e166;
    let _e167 = stem;
    reach = length(_e167);
    let _e169 = frame_3;
    let _e172 = unnamed_2.mantisWind[_e169];
    mean_1 = _e172.xy;
    let _e174 = mean_1;
    if all((_e174 == vec2<f32>(0f, 0f))) {
        local_2 = vec3<f32>(0f, 0f, 0f);
    } else {
        let _e178 = mean_1[0u];
        let _e180 = mean_1[1u];
        local_2 = normalize(vec3<f32>(_e178, 0f, _e180));
    }
    let _e183 = local_2;
    along_1 = _e183;
    let _e185 = along_1[2u];
    let _e188 = along_1[0u];
    across = vec3<f32>(-(_e185), 0f, _e188);
    let _e191 = (*root)[0u];
    let _e194 = (*root)[2u];
    phase = (6.2831855f * fract(((_e191 * 0.379f) + (_e194 * 0.617f))));
    bend = vec3<f32>(0f, 0f, 0f);
    let _e200 = (*amount)[0u];
    if (_e200 != 0f) {
        let _e202 = (*root);
        param_21 = _e202;
        let _e203 = (*time_3);
        param_22 = _e203;
        let _e204 = windAt_u0028_vf3_u003b_f1_u003b((&param_21), (&param_22));
        param_23 = length(_e204);
        let _e206 = mantisWindLoad_u0028_f1_u003b((&param_23));
        load = _e206;
        let _e207 = load;
        let _e209 = (*amount)[0u];
        let _e211 = along_1;
        let _e212 = (*time_3);
        let _e213 = (*rate);
        let _e215 = phase;
        let _e221 = across;
        let _e223 = (*time_3);
        let _e224 = (*rate);
        let _e227 = phase;
        bend = (((_e211 * (0.8f + (0.2f * sin(((_e212 * _e213) + _e215))))) + ((_e221 * 0.15f) * sin((((_e223 * _e224) * 0.73f) + (2f * _e227))))) * (_e207 * _e209));
    }
    let _e235 = (*amount)[3u];
    if (_e235 == 0f) {
        local_3 = 0i;
    } else {
        let _e237 = frame_3;
        let _e242 = unnamed_2.mantisWind[(_e237 + 2i)][0u];
        local_3 = i32(_e242);
    }
    let _e244 = local_3;
    contacts = _e244;
    push = vec2<f32>(0f, 0f);
    i = 0i;
    loop {
        let _e245 = i;
        let _e246 = contacts;
        if (_e245 < _e246) {
            let _e248 = frame_3;
            let _e250 = i;
            let _e254 = unnamed_2.mantisWind[((_e248 + 3i) + _e250)];
            contact = _e254;
            let _e255 = at;
            let _e257 = contact;
            away = (_e255.xz - _e257.xz);
            let _e260 = away;
            distance_ = length(_e260);
            let _e262 = distance_;
            let _e264 = contact[3u];
            if (_e262 >= _e264) {
                continue;
            }
            let _e266 = frame_3;
            let _e268 = i;
            let _e271 = i;
            let _e282 = unnamed_2.mantisWind[((_e266 + 35i) + (_e268 / 4i))][(_e271 - (i32(floor((f32(_e271) / f32(4i)))) * 4i))];
            strength = _e282;
            let _e283 = distance_;
            let _e285 = contact[3u];
            near = (1f - smoothstep(0.3f, 1f, (_e283 / _e285)));
            let _e290 = (*root)[1u];
            let _e292 = contact[1u];
            let _e296 = contact[3u];
            let _e300 = near;
            near = (_e300 * (1f - smoothstep(1f, 2f, (abs((_e290 - _e292)) / _e296))));
            let _e302 = away;
            let _e303 = distance_;
            let _e307 = near;
            let _e309 = strength;
            let _e311 = push;
            push = (_e311 + (((_e302 / vec2(max(_e303, 0.001f))) * _e307) * _e309));
            continue;
        } else {
            break;
        }
        continuing {
            let _e313 = i;
            i = (_e313 + 1i);
        }
    }
    let _e315 = push;
    pressed = length(_e315);
    let _e317 = pressed;
    if (_e317 > 1.5f) {
        let _e319 = pressed;
        let _e321 = push;
        push = (_e321 * (1.5f / _e319));
    }
    let _e324 = (*amount)[3u];
    let _e325 = push;
    let _e327 = bend;
    let _e329 = (_e327.xz + (_e325 * _e324));
    bend[0u] = _e329.x;
    bend[2u] = _e329.y;
    let _e334 = bend;
    let _e337 = reach;
    if (any((_e334 != vec3<f32>(0f, 0f, 0f))) && (_e337 > 0.0001f)) {
        let _e340 = stem;
        let _e341 = reach;
        from_ = (_e340 / vec3(_e341));
        let _e344 = stem;
        let _e345 = bend;
        to = normalize((_e344 + _e345));
        let _e348 = from_;
        let _e349 = to;
        axis = cross(_e348, _e349);
        let _e351 = (*root);
        let _e352 = to;
        let _e353 = reach;
        (*v).position = (_e351 + (_e352 * _e353));
        let _e357 = from_;
        let _e358 = to;
        turn = (1f + dot(_e357, _e358));
        let _e361 = turn;
        if (_e361 > 0.001f) {
            let _e363 = axis;
            let _e365 = (*v).normal;
            let _e367 = axis;
            let _e368 = axis;
            let _e370 = (*v).normal;
            let _e373 = turn;
            let _e378 = (*v).normal;
            (*v).normal = (_e378 + (cross(_e363, _e365) + (cross(_e367, cross(_e368, _e370)) / vec3(_e373))));
        }
    }
    let _e382 = (*amount)[1u];
    let _e383 = (_e382 != 0f);
    phi_1363_ = _e383;
    if !(_e383) {
        let _e386 = (*amount)[2u];
        phi_1363_ = (_e386 != 0f);
    }
    let _e389 = phi_1363_;
    if _e389 {
        let _e390 = at;
        param_24 = _e390;
        let _e391 = (*time_3);
        param_25 = _e391;
        let _e392 = windAt_u0028_vf3_u003b_f1_u003b((&param_24), (&param_25));
        param_26 = length(_e392);
        let _e394 = mantisWindLoad_u0028_f1_u003b((&param_26));
        load_1 = _e394;
        let _e395 = (*time_3);
        let _e396 = (*rate);
        let _e399 = phase;
        let _e401 = stem;
        wave = ((((_e395 * _e396) * 2.6f) + _e399) + dot(_e401, vec3<f32>(0.9f, 0.6f, 1.1f)));
        let _e404 = load_1;
        let _e406 = (*amount)[1u];
        let _e408 = along_1;
        let _e409 = wave;
        let _e414 = wave;
        let _e420 = across;
        let _e422 = wave;
        let _e429 = (*v).position;
        (*v).position = (_e429 + ((((_e408 * (0.45f + (0.35f * sin(_e409)))) + vec3<f32>(0f, (0.4f * sin((_e414 * 1.31f))), 0f)) + ((_e420 * 0.3f) * sin((_e422 * 0.83f)))) * (_e404 * _e406)));
        let _e432 = (*time_3);
        let _e433 = (*rate);
        let _e436 = stem;
        flutter = (((_e432 * _e433) * 7f) + dot(_e436, vec3<f32>(13f, 9f, 11f)));
        let _e439 = load_1;
        let _e442 = (*amount)[2u];
        let _e444 = flutter;
        let _e446 = flutter;
        let _e450 = flutter;
        let _e456 = (*v).position;
        (*v).position = (_e456 + (vec3<f32>(sin(_e444), sin(((_e446 * 1.17f) + 2f)), cos((_e450 * 0.91f))) * (min(_e439, 1f) * _e442)));
    }
    return;
}

fn place_u0028_mf44_u003b_vf3_u003b_f1_u003b(m_1: ptr<function, mat4x4<f32>>, local_4: ptr<function, vec3<f32>>, time_4: ptr<function, f32>) -> vec3<f32> {
    var scale: f32;
    var h_1: f32;
    var v_1: Vertex;
    var param_27: Vertex;
    var param_28: vec3<f32>;
    var param_29: vec4<f32>;
    var param_30: f32;
    var param_31: f32;
    var left: f32;
    var local_5: f32;

    let _e133 = (*m_1)[1];
    scale = length(_e133.xyz);
    let _e137 = (*local_4)[1u];
    let _e141 = unnamed.impostorSway[1u];
    h_1 = (max(_e137, 0f) / _e141);
    let _e143 = (*m_1);
    let _e144 = (*local_4);
    v_1 = Vertex((_e143 * vec4<f32>(_e144.x, _e144.y, _e144.z, 1f)).xyz, vec3<f32>(0f, 1f, 0f), vec4<f32>(1f, 1f, 1f, 1f));
    let _e154 = unnamed.impostorSway[0u];
    if (_e154 != 0f) {
        let _e156 = scale;
        let _e159 = unnamed.impostorSway[0u];
        let _e161 = h_1;
        let _e163 = h_1;
        let _e168 = unnamed.impostorSway[2u];
        let _e169 = scale;
        let _e172 = v_1;
        param_27 = _e172;
        let _e174 = (*m_1)[3];
        param_28 = _e174.xyz;
        param_29 = vec4<f32>((((_e156 * _e159) * _e161) * _e163), 0f, 0f, 0f);
        param_30 = (_e168 / sqrt(_e169));
        let _e176 = (*time_4);
        param_31 = _e176;
        windBend_u0028_struct_u002d_Vertex_u002d_vf3_u002d_vf3_u002d_vf41_u003b_vf3_u003b_vf4_u003b_f1_u003b_f1_u003b((&param_27), (&param_28), (&param_29), (&param_30), (&param_31));
        let _e177 = param_27;
        v_1 = _e177;
    }
    let _e179 = tint_1[3u];
    if (_e179 > 1f) {
        let _e182 = (*m_1)[3];
        let _e185 = unnamed.eyeTime;
        let _e189 = tint_1[3u];
        local_5 = smoothstep(0f, 0.2f, (1f - (distance(_e182.xyz, _e185.xyz) / _e189)));
    } else {
        local_5 = 1f;
    }
    let _e193 = local_5;
    left = _e193;
    let _e195 = (*m_1)[3];
    let _e198 = v_1.position;
    let _e200 = (*m_1)[3];
    let _e203 = left;
    return (_e195.xyz + ((_e198 - _e200.xyz) * _e203));
}

fn seasonAt_u0028_vf3_u003b_f1_u003b(root_1: ptr<function, vec3<f32>>, time_5: ptr<function, f32>) -> vec4<f32> {
    var season: vec4<f32>;
    var param_32: f32;
    var y: f32;
    var param_33: vec2<i32>;
    var param_34: u32;
    var leaves: f32;
    var local_6: f32;
    var turned: f32;
    var local_7: f32;
    var local_8: f32;
    var young: f32;
    var local_9: f32;

    let _e133 = (*time_5);
    param_32 = _e133;
    let _e134 = mantisWindFrame_u0028_f1_u003b((&param_32));
    let _e138 = unnamed_2.mantisWind[(_e134 + 2i)];
    season = _e138;
    let _e140 = season[3u];
    if (_e140 == 0f) {
        return vec4<f32>(1f, 0f, 0f, 0.3f);
    }
    let _e143 = season[1u];
    let _e145 = season[2u];
    let _e146 = (*root_1);
    param_33 = vec2<i32>(floor((_e146.xz * 4f)));
    param_34 = 283u;
    let _e151 = mantisWindHash_u0028_vi2_u003b_u1_u003b((&param_33), (&param_34));
    y = (_e143 + (_e145 * ((2f * _e151) - 1f)));
    let _e156 = y;
    let _e158 = y;
    y = (_e158 - floor(_e156));
    let _e160 = y;
    if (_e160 < 0.3f) {
        let _e162 = y;
        local_6 = smoothstep(0.03f, 0.13f, _e162);
    } else {
        let _e164 = y;
        local_6 = (1f - smoothstep(0.6f, 0.73f, _e164));
    }
    let _e167 = local_6;
    leaves = _e167;
    let _e168 = y;
    if (_e168 < 0.3f) {
        let _e170 = y;
        local_7 = (1f - smoothstep(0.95f, 1.03f, (_e170 + 1f)));
    } else {
        let _e174 = y;
        if (_e174 < 0.8f) {
            let _e176 = y;
            local_8 = smoothstep(0.47f, 0.62f, _e176);
        } else {
            let _e178 = y;
            local_8 = (1f - smoothstep(0.95f, 1.03f, _e178));
        }
        let _e181 = local_8;
        local_7 = _e181;
    }
    let _e182 = local_7;
    turned = _e182;
    let _e183 = y;
    if (_e183 < 0.3f) {
        let _e185 = y;
        local_9 = (1f - smoothstep(0.08f, 0.27f, _e185));
    } else {
        let _e188 = y;
        local_9 = select(1f, 0f, (_e188 < 0.9f));
    }
    let _e191 = local_9;
    young = _e191;
    let _e192 = leaves;
    let _e193 = turned;
    let _e194 = young;
    let _e195 = y;
    return vec4<f32>(_e192, _e193, _e194, _e195);
}

fn viewAt_u0028_vf2_u003b_f1_u003b(cell_1: ptr<function, vec2<f32>>, weight: ptr<function, f32>) -> vec4<f32> {
    var a_1: f32;
    var e: f32;
    var local_10: f32;

    let _e125 = (*cell_1)[0u];
    let _e129 = unnamed.impostorShape[1u];
    a_1 = ((_e125 * 6.2831855f) / _e129);
    let _e133 = unnamed.impostorShape[2u];
    if (_e133 > 1f) {
        let _e136 = (*cell_1)[1u];
        let _e139 = unnamed.impostorShape[3u];
        let _e143 = unnamed.impostorShape[2u];
        local_10 = ((_e136 * _e139) / (_e143 - 1f));
    } else {
        local_10 = 0f;
    }
    let _e146 = local_10;
    e = _e146;
    let _e147 = a_1;
    let _e149 = e;
    let _e152 = e;
    let _e154 = a_1;
    let _e156 = e;
    let _e159 = (*weight);
    return vec4<f32>((sin(_e147) * cos(_e149)), sin(_e152), (cos(_e154) * cos(_e156)), _e159);
}

fn main_1() {
    var m_2: mat4x4<f32>;
    var eye: vec3<f32>;
    var dist: f32;
    var d: vec3<f32>;
    var flatLength: f32;
    var azimuth: f32;
    var local_11: f32;
    var right: vec3<f32>;
    var local_12: vec3<f32>;
    var up: vec3<f32>;
    var wide: f32;
    var tall: f32;
    var height: f32;
    var depth: f32;
    var spread: f32;
    var at_1: vec3<f32>;
    var local_13: vec3<f32>;
    var column: f32;
    var row: f32;
    var local_14: f32;
    var cell_2: vec2<f32>;
    var part: vec2<f32>;
    var upper: bool;
    var a_2: vec2<f32>;
    var local_15: vec2<f32>;
    var b_1: vec2<f32>;
    var c: vec2<f32>;
    var weights: vec3<f32>;
    var local_16: vec3<f32>;
    var swap: vec2<f32>;
    var swap_1: vec2<f32>;
    var param_35: vec2<f32>;
    var param_36: f32;
    var param_37: vec2<f32>;
    var param_38: f32;
    var param_39: vec2<f32>;
    var param_40: f32;
    var season_1: vec4<f32>;
    var param_41: vec3<f32>;
    var param_42: f32;
    var p_1: vec3<f32>;
    var param_43: mat4x4<f32>;
    var param_44: vec3<f32>;
    var param_45: f32;
    var param_46: mat4x4<f32>;
    var param_47: vec3<f32>;
    var param_48: f32;
    var phi_577_: bool;

    let _e166 = model0_1;
    let _e167 = model1_1;
    let _e168 = model2_1;
    let _e169 = model3_1;
    m_2 = mat4x4<f32>(vec4<f32>(_e166.x, _e166.y, _e166.z, _e166.w), vec4<f32>(_e167.x, _e167.y, _e167.z, _e167.w), vec4<f32>(_e168.x, _e168.y, _e168.z, _e168.w), vec4<f32>(_e169.x, _e169.y, _e169.z, _e169.w));
    let _e191 = m_2;
    let _e201 = unnamed.eyeTime;
    let _e204 = m_2[3];
    let _e209 = unnamed.impostorCenter;
    eye = ((_naga_inverse_3x3_f32(mat3x3<f32>(_e191[0].xyz, _e191[1].xyz, _e191[2].xyz)) * (_e201.xyz - _e204.xyz)) - _e209.xyz);
    let _e212 = eye;
    dist = max(length(_e212), 0.0001f);
    let _e215 = eye;
    let _e216 = dist;
    d = (_e215 / vec3(_e216));
    let _e219 = d;
    flatLength = length(_e219.xz);
    let _e222 = flatLength;
    if (_e222 > 0.00001f) {
        let _e225 = d[0u];
        let _e227 = d[2u];
        local_11 = atan2(_e225, _e227);
    } else {
        local_11 = 0f;
    }
    let _e229 = local_11;
    azimuth = _e229;
    let _e230 = flatLength;
    if (_e230 > 0.00001f) {
        let _e233 = d[2u];
        let _e235 = d[0u];
        let _e238 = flatLength;
        local_12 = (vec3<f32>(_e233, 0f, -(_e235)) / vec3(_e238));
    } else {
        local_12 = vec3<f32>(1f, 0f, 0f);
    }
    let _e241 = local_12;
    right = _e241;
    let _e242 = d;
    let _e243 = right;
    up = cross(_e242, _e243);
    let _e247 = unnamed.impostorCenter[3u];
    wide = _e247;
    let _e250 = unnamed.impostorShape[0u];
    tall = _e250;
    let _e251 = tall;
    let _e252 = flatLength;
    let _e254 = wide;
    let _e256 = d[1u];
    height = ((_e251 * _e252) + (_e254 * abs(_e256)));
    let _e260 = wide;
    let _e261 = flatLength;
    let _e263 = tall;
    let _e265 = d[1u];
    depth = ((_e260 * _e261) + (_e263 * abs(_e265)));
    let _e269 = dist;
    let _e270 = dist;
    let _e271 = depth;
    let _e273 = dist;
    spread = (_e269 / max((_e270 - _e271), (0.2f * _e273)));
    let _e277 = spread;
    let _e278 = right;
    let _e280 = uv_1[0u];
    let _e284 = wide;
    let _e286 = up;
    let _e288 = uv_1[1u];
    let _e292 = height;
    at_1 = ((((_e278 * ((_e280 * 2f) - 1f)) * _e284) + ((_e286 * (1f - (_e288 * 2f))) * _e292)) * _e277);
    let _e297 = unnamed.impostorCenter;
    let _e299 = at_1;
    local_13 = (_e297.xyz + _e299);
    let _e301 = azimuth;
    let _e306 = unnamed.impostorShape[1u];
    column = (fract((_e301 / 6.2831855f)) * _e306);
    let _e310 = unnamed.impostorShape[2u];
    if (_e310 > 1f) {
        let _e313 = d[1u];
        let _e318 = unnamed.impostorShape[3u];
        let _e323 = unnamed.impostorShape[2u];
        local_14 = (clamp((asin(clamp(_e313, -1f, 1f)) / _e318), 0f, 1f) * (_e323 - 1f));
    } else {
        local_14 = 0f;
    }
    let _e326 = local_14;
    row = _e326;
    let _e327 = column;
    let _e329 = row;
    let _e333 = unnamed.impostorShape[2u];
    cell_2 = vec2<f32>(floor(_e327), min(floor(_e329), max((_e333 - 2f), 0f)));
    let _e338 = column;
    let _e339 = row;
    let _e341 = cell_2;
    part = (vec2<f32>(_e338, _e339) - _e341);
    let _e344 = part[0u];
    let _e346 = part[1u];
    upper = ((_e344 + _e346) > 1f);
    let _e349 = upper;
    if _e349 {
        let _e350 = cell_2;
        local_15 = (_e350 + vec2(1f));
    } else {
        let _e353 = cell_2;
        local_15 = _e353;
    }
    let _e354 = local_15;
    a_2 = _e354;
    let _e355 = cell_2;
    b_1 = (_e355 + vec2<f32>(1f, 0f));
    let _e357 = cell_2;
    c = (_e357 + vec2<f32>(0f, 1f));
    let _e359 = upper;
    if _e359 {
        let _e361 = part[0u];
        let _e363 = part[1u];
        let _e367 = part[1u];
        let _e370 = part[0u];
        local_16 = vec3<f32>(((_e361 + _e363) - 1f), (1f - _e367), (1f - _e370));
    } else {
        let _e374 = part[0u];
        let _e377 = part[1u];
        let _e380 = part[0u];
        let _e382 = part[1u];
        local_16 = vec3<f32>(((1f - _e374) - _e377), _e380, _e382);
    }
    let _e384 = local_16;
    weights = _e384;
    let _e385 = weights;
    let _e386 = weights;
    weights = max(((_e385 * _e386) - vec3(0.04f)), vec3(0f));
    let _e393 = weights[0u];
    let _e395 = weights[1u];
    let _e398 = weights[2u];
    let _e400 = weights;
    weights = (_e400 / vec3(((_e393 + _e395) + _e398)));
    let _e404 = weights[1u];
    let _e406 = weights[0u];
    let _e407 = (_e404 > _e406);
    phi_577_ = _e407;
    if _e407 {
        let _e409 = weights[1u];
        let _e411 = weights[2u];
        phi_577_ = (_e409 >= _e411);
    }
    let _e414 = phi_577_;
    if _e414 {
        let _e415 = a_2;
        swap = _e415;
        let _e416 = b_1;
        a_2 = _e416;
        let _e417 = swap;
        b_1 = _e417;
        let _e418 = weights;
        weights = _e418.yxz;
    } else {
        let _e421 = weights[2u];
        let _e423 = weights[0u];
        if (_e421 > _e423) {
            let _e425 = a_2;
            swap_1 = _e425;
            let _e426 = c;
            a_2 = _e426;
            let _e427 = swap_1;
            c = _e427;
            let _e428 = weights;
            weights = _e428.zyx;
        }
    }
    let _e430 = a_2;
    param_35 = _e430;
    let _e432 = weights[0u];
    param_36 = _e432;
    let _e433 = viewAt_u0028_vf2_u003b_f1_u003b((&param_35), (&param_36));
    view0_ = _e433;
    let _e434 = b_1;
    param_37 = _e434;
    let _e436 = weights[1u];
    param_38 = _e436;
    let _e437 = viewAt_u0028_vf2_u003b_f1_u003b((&param_37), (&param_38));
    view1_ = _e437;
    let _e438 = c;
    param_39 = _e438;
    let _e440 = weights[2u];
    param_40 = _e440;
    let _e441 = viewAt_u0028_vf2_u003b_f1_u003b((&param_39), (&param_40));
    view2_ = _e441;
    let _e443 = a_2[0u];
    let _e445 = b_1[0u];
    let _e447 = c[0u];
    let _e448 = vec3<f32>(_e443, _e445, _e447);
    let _e451 = unnamed.impostorShape[1u];
    let _e452 = vec3(_e451);
    let _e456 = (_e448 - (floor((_e448 / _e452)) * _e452));
    viewColumns = vec4<f32>(_e456.x, _e456.y, _e456.z, 0f);
    let _e462 = a_2[1u];
    let _e464 = b_1[1u];
    let _e466 = c[1u];
    viewRows = vec4<f32>(_e462, _e464, _e466, 0f);
    cardAutumn = vec4<f32>(1f, 1f, 1f, 1f);
    let _e470 = unnamed.impostorSeason[3u];
    if (_e470 > 0f) {
        let _e473 = m_2[3];
        param_41 = _e473.xyz;
        let _e477 = unnamed.eyeTime[3u];
        param_42 = _e477;
        let _e478 = seasonAt_u0028_vf3_u003b_f1_u003b((&param_41), (&param_42));
        season_1 = _e478;
        let _e480 = unnamed.impostorSeason;
        let _e481 = _e480.xyz;
        cardAutumn[0u] = _e481.x;
        cardAutumn[1u] = _e481.y;
        cardAutumn[2u] = _e481.z;
        let _e489 = season_1[1u];
        viewColumns[3u] = _e489;
        let _e492 = season_1[2u];
        viewRows[3u] = _e492;
        let _e496 = unnamed.impostorTile[3u];
        if (_e496 > 0f) {
            let _e499 = season_1[0u];
            if (_e499 <= 0.001f) {
                let _e503 = unnamed.impostorShape[2u];
                let _e504 = viewRows;
                let _e507 = (_e504.xyz + vec3(_e503));
                viewRows[0u] = _e507.x;
                viewRows[1u] = _e507.y;
                viewRows[2u] = _e507.z;
            } else {
                let _e515 = season_1[0u];
                let _e519 = unnamed.impostorSeason[3u];
                cardAutumn[3u] = (1f - pow((1f - _e515), _e519));
            }
        }
    }
    let _e523 = at_1;
    cardPoint = _e523;
    let _e524 = eye;
    cardEye = vec4<f32>(_e524.x, _e524.y, _e524.z, 9f);
    let _e529 = m_2;
    param_43 = _e529;
    let _e530 = local_13;
    param_44 = _e530;
    let _e533 = unnamed.eyeTime[3u];
    param_45 = _e533;
    let _e534 = place_u0028_mf44_u003b_vf3_u003b_f1_u003b((&param_43), (&param_44), (&param_45));
    p_1 = _e534;
    let _e536 = unnamed.viewProjection;
    param_46 = _e536;
    let _e537 = farDepth_u0028_mf44_u003b((&param_46));
    cardEye[3u] = _e537;
    let _e539 = tint_1;
    instanceTint = _e539.xyz;
    let _e543 = unnamed.impostorSway[3u];
    if (_e543 > 0f) {
        let _e547 = unnamed.impostorSway[3u];
        let _e549 = m_2[3];
        param_47 = _e549.xyz;
        let _e553 = unnamed.eyeTime[3u];
        param_48 = _e553;
        let _e554 = windGust_u0028_vf3_u003b_f1_u003b((&param_47), (&param_48));
        let _e559 = instanceTint;
        instanceTint = (_e559 * (1f + (_e547 * ((2f * _e554) - 1f))));
    }
    let _e561 = p_1;
    cardWorld = _e561;
    let _e562 = p_1;
    let _e563 = m_2;
    let _e564 = local_13;
    swayed = (_e562 - (_e563 * vec4<f32>(_e564.x, _e564.y, _e564.z, 1f)).xyz);
    let _e573 = m_2[0];
    let _e574 = _e573.xyz;
    let _e577 = m_2[3][0u];
    turn0_ = vec4<f32>(_e574.x, _e574.y, _e574.z, _e577);
    let _e583 = m_2[1];
    let _e584 = _e583.xyz;
    let _e587 = m_2[3][1u];
    turn1_ = vec4<f32>(_e584.x, _e584.y, _e584.z, _e587);
    let _e593 = m_2[2];
    let _e594 = _e593.xyz;
    let _e597 = m_2[3][2u];
    turn2_ = vec4<f32>(_e594.x, _e594.y, _e594.z, _e597);
    let _e603 = unnamed.viewProjection;
    let _e604 = p_1;
    unnamed_1.gl_Position = (_e603 * vec4<f32>(_e604.x, _e604.y, _e604.z, 1f));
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
    position_4 = position;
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
