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
var<private> position_3: vec3<f32>;
var<private> normal_1: vec3<f32>;
var<private> color_1: vec4<f32>;

fn farDepth_u0028_mf44_u003b(m: ptr<function, mat4x4<f32>>) -> f32 {
    var w: vec3<f32>;
    var along: f32;
    var local: f32;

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
        local = (dot(vec3<f32>(_e140, _e143, _e146), _e148) / _e150);
    } else {
        local = 9f;
    }
    let _e152 = local;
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
    var phi_805_: bool;

    let _e120 = (*time);
    let _e124 = unnamed_2.mantisWind[1i][2u];
    let _e125 = (_e120 != _e124);
    phi_805_ = _e125;
    if _e125 {
        let _e126 = (*time);
        let _e130 = unnamed_2.mantisWind[44i][2u];
        phi_805_ = (_e126 == _e130);
    }
    let _e133 = phi_805_;
    return select(0i, 43i, _e133);
}

fn windAt_u0028_vf3_u003b_f1_u003b(position_2: ptr<function, vec3<f32>>, time_1: ptr<function, f32>) -> vec3<f32> {
    var frame_1: i32;
    var param_14: f32;
    var mean: vec2<f32>;
    var speed_1: f32;
    var param_15: vec3<f32>;
    var param_16: i32;

    let _e127 = (*time_1);
    param_14 = _e127;
    let _e128 = mantisWindFrame_u0028_f1_u003b((&param_14));
    frame_1 = _e128;
    let _e129 = frame_1;
    let _e132 = unnamed_2.mantisWind[_e129];
    mean = _e132.xy;
    let _e134 = mean;
    if all((_e134 == vec2<f32>(0f, 0f))) {
        return vec3<f32>(0f, 0f, 0f);
    }
    let _e137 = frame_1;
    let _e141 = unnamed_2.mantisWind[_e137][2u];
    let _e142 = (*position_2);
    param_15 = _e142;
    let _e143 = frame_1;
    param_16 = _e143;
    let _e144 = mantisWindGust_u0028_vf3_u003b_i1_u003b((&param_15), (&param_16));
    speed_1 = (1f + (_e141 * (_e144 - 0.5f)));
    let _e149 = mean[0u];
    let _e150 = speed_1;
    let _e153 = mean[1u];
    let _e154 = speed_1;
    return vec3<f32>((_e149 * _e150), 0f, (_e153 * _e154));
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
    var phi_1309_: bool;

    let _e159 = (*time_2);
    param_17 = _e159;
    let _e160 = mantisWindFrame_u0028_f1_u003b((&param_17));
    frame_2 = _e160;
    let _e162 = (*v).position;
    let _e163 = (*root);
    stem = (_e162 - _e163);
    let _e166 = (*v).position;
    at = _e166;
    let _e167 = stem;
    reach = length(_e167);
    let _e169 = frame_2;
    let _e172 = unnamed_2.mantisWind[_e169];
    mean_1 = _e172.xy;
    let _e174 = mean_1;
    if all((_e174 == vec2<f32>(0f, 0f))) {
        local_1 = vec3<f32>(0f, 0f, 0f);
    } else {
        let _e178 = mean_1[0u];
        let _e180 = mean_1[1u];
        local_1 = normalize(vec3<f32>(_e178, 0f, _e180));
    }
    let _e183 = local_1;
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
        param_18 = _e202;
        let _e203 = (*time_2);
        param_19 = _e203;
        let _e204 = windAt_u0028_vf3_u003b_f1_u003b((&param_18), (&param_19));
        param_20 = length(_e204);
        let _e206 = mantisWindLoad_u0028_f1_u003b((&param_20));
        load = _e206;
        let _e207 = load;
        let _e209 = (*amount)[0u];
        let _e211 = along_1;
        let _e212 = (*time_2);
        let _e213 = (*rate);
        let _e215 = phase;
        let _e221 = across;
        let _e223 = (*time_2);
        let _e224 = (*rate);
        let _e227 = phase;
        bend = (((_e211 * (0.8f + (0.2f * sin(((_e212 * _e213) + _e215))))) + ((_e221 * 0.15f) * sin((((_e223 * _e224) * 0.73f) + (2f * _e227))))) * (_e207 * _e209));
    }
    let _e235 = (*amount)[3u];
    if (_e235 == 0f) {
        local_2 = 0i;
    } else {
        let _e237 = frame_2;
        let _e242 = unnamed_2.mantisWind[(_e237 + 2i)][0u];
        local_2 = i32(_e242);
    }
    let _e244 = local_2;
    contacts = _e244;
    push = vec2<f32>(0f, 0f);
    i = 0i;
    loop {
        let _e245 = i;
        let _e246 = contacts;
        if (_e245 < _e246) {
            let _e248 = frame_2;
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
            let _e266 = frame_2;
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
    phi_1309_ = _e383;
    if !(_e383) {
        let _e386 = (*amount)[2u];
        phi_1309_ = (_e386 != 0f);
    }
    let _e389 = phi_1309_;
    if _e389 {
        let _e390 = at;
        param_21 = _e390;
        let _e391 = (*time_2);
        param_22 = _e391;
        let _e392 = windAt_u0028_vf3_u003b_f1_u003b((&param_21), (&param_22));
        param_23 = length(_e392);
        let _e394 = mantisWindLoad_u0028_f1_u003b((&param_23));
        load_1 = _e394;
        let _e395 = (*time_2);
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
        let _e432 = (*time_2);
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

    let _e133 = (*m_1)[1];
    scale = length(_e133.xyz);
    let _e137 = (*local_3)[1u];
    let _e141 = unnamed.impostorSway[1u];
    h_1 = (max(_e137, 0f) / _e141);
    let _e143 = (*m_1);
    let _e144 = (*local_3);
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
        param_24 = _e172;
        let _e174 = (*m_1)[3];
        param_25 = _e174.xyz;
        param_26 = vec4<f32>((((_e156 * _e159) * _e161) * _e163), 0f, 0f, 0f);
        param_27 = (_e168 / sqrt(_e169));
        let _e176 = (*time_3);
        param_28 = _e176;
        windBend_u0028_struct_u002d_Vertex_u002d_vf3_u002d_vf3_u002d_vf41_u003b_vf3_u003b_vf4_u003b_f1_u003b_f1_u003b((&param_24), (&param_25), (&param_26), (&param_27), (&param_28));
        let _e177 = param_24;
        v_1 = _e177;
    }
    let _e179 = tint_1[3u];
    if (_e179 > 1f) {
        let _e182 = (*m_1)[3];
        let _e185 = unnamed.eyeTime;
        let _e189 = tint_1[3u];
        local_4 = smoothstep(0f, 0.2f, (1f - (distance(_e182.xyz, _e185.xyz) / _e189)));
    } else {
        local_4 = 1f;
    }
    let _e193 = local_4;
    left = _e193;
    let _e195 = (*m_1)[3];
    let _e198 = v_1.position;
    let _e200 = (*m_1)[3];
    let _e203 = left;
    return (_e195.xyz + ((_e198 - _e200.xyz) * _e203));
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

    let _e133 = (*time_4);
    param_29 = _e133;
    let _e134 = mantisWindFrame_u0028_f1_u003b((&param_29));
    let _e138 = unnamed_2.mantisWind[(_e134 + 2i)];
    season = _e138;
    let _e140 = season[3u];
    if (_e140 == 0f) {
        return vec4<f32>(1f, 0f, 0f, 0.3f);
    }
    let _e143 = season[1u];
    let _e145 = season[2u];
    let _e146 = (*root_1);
    param_30 = vec2<i32>(floor((_e146.xz * 4f)));
    param_31 = 283u;
    let _e151 = mantisWindHash_u0028_vi2_u003b_u1_u003b((&param_30), (&param_31));
    y = (_e143 + (_e145 * ((2f * _e151) - 1f)));
    let _e156 = y;
    let _e158 = y;
    y = (_e158 - floor(_e156));
    let _e160 = y;
    if (_e160 < 0.3f) {
        let _e162 = y;
        local_5 = smoothstep(0.03f, 0.13f, _e162);
    } else {
        let _e164 = y;
        local_5 = (1f - smoothstep(0.6f, 0.73f, _e164));
    }
    let _e167 = local_5;
    leaves = _e167;
    let _e168 = y;
    if (_e168 < 0.3f) {
        let _e170 = y;
        local_6 = (1f - smoothstep(0.95f, 1.03f, (_e170 + 1f)));
    } else {
        let _e174 = y;
        if (_e174 < 0.8f) {
            let _e176 = y;
            local_7 = smoothstep(0.47f, 0.62f, _e176);
        } else {
            let _e178 = y;
            local_7 = (1f - smoothstep(0.95f, 1.03f, _e178));
        }
        let _e181 = local_7;
        local_6 = _e181;
    }
    let _e182 = local_6;
    turned = _e182;
    let _e183 = y;
    if (_e183 < 0.3f) {
        let _e185 = y;
        local_8 = (1f - smoothstep(0.08f, 0.27f, _e185));
    } else {
        let _e188 = y;
        local_8 = select(1f, 0f, (_e188 < 0.9f));
    }
    let _e191 = local_8;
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
    var local_9: f32;

    let _e125 = (*cell_1)[0u];
    let _e129 = unnamed.impostorShape[1u];
    a_1 = ((_e125 * 6.2831855f) / _e129);
    let _e133 = unnamed.impostorShape[2u];
    if (_e133 > 1f) {
        let _e136 = (*cell_1)[1u];
        let _e139 = unnamed.impostorShape[3u];
        let _e143 = unnamed.impostorShape[2u];
        local_9 = ((_e136 * _e139) / (_e143 - 1f));
    } else {
        local_9 = 0f;
    }
    let _e146 = local_9;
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

    let _e164 = model0_1;
    let _e165 = model1_1;
    let _e166 = model2_1;
    let _e167 = model3_1;
    m_2 = mat4x4<f32>(vec4<f32>(_e164.x, _e164.y, _e164.z, _e164.w), vec4<f32>(_e165.x, _e165.y, _e165.z, _e165.w), vec4<f32>(_e166.x, _e166.y, _e166.z, _e166.w), vec4<f32>(_e167.x, _e167.y, _e167.z, _e167.w));
    let _e189 = m_2;
    let _e199 = unnamed.eyeTime;
    let _e202 = m_2[3];
    let _e207 = unnamed.impostorCenter;
    eye = ((_naga_inverse_3x3_f32(mat3x3<f32>(_e189[0].xyz, _e189[1].xyz, _e189[2].xyz)) * (_e199.xyz - _e202.xyz)) - _e207.xyz);
    let _e210 = eye;
    dist = max(length(_e210), 0.0001f);
    let _e213 = eye;
    let _e214 = dist;
    d = (_e213 / vec3(_e214));
    let _e217 = d;
    flatLength = length(_e217.xz);
    let _e220 = flatLength;
    if (_e220 > 0.00001f) {
        let _e223 = d[0u];
        let _e225 = d[2u];
        local_10 = atan2(_e223, _e225);
    } else {
        local_10 = 0f;
    }
    let _e227 = local_10;
    azimuth = _e227;
    let _e228 = flatLength;
    if (_e228 > 0.00001f) {
        let _e231 = d[2u];
        let _e233 = d[0u];
        let _e236 = flatLength;
        local_11 = (vec3<f32>(_e231, 0f, -(_e233)) / vec3(_e236));
    } else {
        local_11 = vec3<f32>(1f, 0f, 0f);
    }
    let _e239 = local_11;
    right = _e239;
    let _e240 = d;
    let _e241 = right;
    up = cross(_e240, _e241);
    let _e245 = unnamed.impostorCenter[3u];
    wide = _e245;
    let _e248 = unnamed.impostorShape[0u];
    tall = _e248;
    let _e249 = tall;
    let _e250 = flatLength;
    let _e252 = wide;
    let _e254 = d[1u];
    height = ((_e249 * _e250) + (_e252 * abs(_e254)));
    let _e258 = wide;
    let _e259 = flatLength;
    let _e261 = tall;
    let _e263 = d[1u];
    depth = ((_e258 * _e259) + (_e261 * abs(_e263)));
    let _e267 = dist;
    let _e268 = dist;
    let _e269 = depth;
    let _e271 = dist;
    spread = (_e267 / max((_e268 - _e269), (0.2f * _e271)));
    let _e275 = spread;
    let _e276 = right;
    let _e278 = uv_1[0u];
    let _e282 = wide;
    let _e284 = up;
    let _e286 = uv_1[1u];
    let _e290 = height;
    at_1 = ((((_e276 * ((_e278 * 2f) - 1f)) * _e282) + ((_e284 * (1f - (_e286 * 2f))) * _e290)) * _e275);
    let _e295 = unnamed.impostorCenter;
    let _e297 = at_1;
    local_12 = (_e295.xyz + _e297);
    let _e299 = azimuth;
    let _e304 = unnamed.impostorShape[1u];
    column = (fract((_e299 / 6.2831855f)) * _e304);
    let _e308 = unnamed.impostorShape[2u];
    if (_e308 > 1f) {
        let _e311 = d[1u];
        let _e316 = unnamed.impostorShape[3u];
        let _e321 = unnamed.impostorShape[2u];
        local_13 = (clamp((asin(clamp(_e311, -1f, 1f)) / _e316), 0f, 1f) * (_e321 - 1f));
    } else {
        local_13 = 0f;
    }
    let _e324 = local_13;
    row = _e324;
    let _e325 = column;
    let _e327 = row;
    let _e331 = unnamed.impostorShape[2u];
    cell_2 = vec2<f32>(floor(_e325), min(floor(_e327), max((_e331 - 2f), 0f)));
    let _e336 = column;
    let _e337 = row;
    let _e339 = cell_2;
    part = (vec2<f32>(_e336, _e337) - _e339);
    let _e342 = part[0u];
    let _e344 = part[1u];
    upper = ((_e342 + _e344) > 1f);
    let _e347 = upper;
    if _e347 {
        let _e348 = cell_2;
        local_14 = (_e348 + vec2(1f));
    } else {
        let _e351 = cell_2;
        local_14 = _e351;
    }
    let _e352 = local_14;
    a_2 = _e352;
    let _e353 = cell_2;
    b_1 = (_e353 + vec2<f32>(1f, 0f));
    let _e355 = cell_2;
    c = (_e355 + vec2<f32>(0f, 1f));
    let _e357 = upper;
    if _e357 {
        let _e359 = part[0u];
        let _e361 = part[1u];
        let _e365 = part[1u];
        let _e368 = part[0u];
        local_15 = vec3<f32>(((_e359 + _e361) - 1f), (1f - _e365), (1f - _e368));
    } else {
        let _e372 = part[0u];
        let _e375 = part[1u];
        let _e378 = part[0u];
        let _e380 = part[1u];
        local_15 = vec3<f32>(((1f - _e372) - _e375), _e378, _e380);
    }
    let _e382 = local_15;
    weights = _e382;
    let _e383 = weights;
    let _e384 = weights;
    weights = max(((_e383 * _e384) - vec3(0.04f)), vec3(0f));
    let _e391 = weights[0u];
    let _e393 = weights[1u];
    let _e396 = weights[2u];
    let _e398 = weights;
    weights = (_e398 / vec3(((_e391 + _e393) + _e396)));
    let _e402 = weights[1u];
    let _e404 = weights[0u];
    let _e405 = (_e402 > _e404);
    phi_572_ = _e405;
    if _e405 {
        let _e407 = weights[1u];
        let _e409 = weights[2u];
        phi_572_ = (_e407 >= _e409);
    }
    let _e412 = phi_572_;
    if _e412 {
        let _e413 = a_2;
        swap = _e413;
        let _e414 = b_1;
        a_2 = _e414;
        let _e415 = swap;
        b_1 = _e415;
        let _e416 = weights;
        weights = _e416.yxz;
    } else {
        let _e419 = weights[2u];
        let _e421 = weights[0u];
        if (_e419 > _e421) {
            let _e423 = a_2;
            swap_1 = _e423;
            let _e424 = c;
            a_2 = _e424;
            let _e425 = swap_1;
            c = _e425;
            let _e426 = weights;
            weights = _e426.zyx;
        }
    }
    let _e428 = a_2;
    param_32 = _e428;
    let _e430 = weights[0u];
    param_33 = _e430;
    let _e431 = viewAt_u0028_vf2_u003b_f1_u003b((&param_32), (&param_33));
    view0_ = _e431;
    let _e432 = b_1;
    param_34 = _e432;
    let _e434 = weights[1u];
    param_35 = _e434;
    let _e435 = viewAt_u0028_vf2_u003b_f1_u003b((&param_34), (&param_35));
    view1_ = _e435;
    let _e436 = c;
    param_36 = _e436;
    let _e438 = weights[2u];
    param_37 = _e438;
    let _e439 = viewAt_u0028_vf2_u003b_f1_u003b((&param_36), (&param_37));
    view2_ = _e439;
    let _e441 = a_2[0u];
    let _e443 = b_1[0u];
    let _e445 = c[0u];
    let _e446 = vec3<f32>(_e441, _e443, _e445);
    let _e449 = unnamed.impostorShape[1u];
    let _e450 = vec3(_e449);
    let _e454 = (_e446 - (floor((_e446 / _e450)) * _e450));
    viewColumns = vec4<f32>(_e454.x, _e454.y, _e454.z, 0f);
    let _e460 = a_2[1u];
    let _e462 = b_1[1u];
    let _e464 = c[1u];
    viewRows = vec4<f32>(_e460, _e462, _e464, 0f);
    cardAutumn = vec4<f32>(1f, 1f, 1f, 1f);
    let _e468 = unnamed.impostorSeason[3u];
    if (_e468 > 0f) {
        let _e471 = m_2[3];
        param_38 = _e471.xyz;
        let _e475 = unnamed.eyeTime[3u];
        param_39 = _e475;
        let _e476 = seasonAt_u0028_vf3_u003b_f1_u003b((&param_38), (&param_39));
        season_1 = _e476;
        let _e478 = unnamed.impostorSeason;
        let _e479 = _e478.xyz;
        cardAutumn[0u] = _e479.x;
        cardAutumn[1u] = _e479.y;
        cardAutumn[2u] = _e479.z;
        let _e487 = season_1[1u];
        viewColumns[3u] = _e487;
        let _e490 = season_1[2u];
        viewRows[3u] = _e490;
        let _e494 = unnamed.impostorTile[3u];
        if (_e494 > 0f) {
            let _e497 = season_1[0u];
            if (_e497 <= 0.001f) {
                let _e501 = unnamed.impostorShape[2u];
                let _e502 = viewRows;
                let _e505 = (_e502.xyz + vec3(_e501));
                viewRows[0u] = _e505.x;
                viewRows[1u] = _e505.y;
                viewRows[2u] = _e505.z;
            } else {
                let _e513 = season_1[0u];
                let _e517 = unnamed.impostorSeason[3u];
                cardAutumn[3u] = (1f - pow((1f - _e513), _e517));
            }
        }
    }
    let _e521 = at_1;
    cardPoint = _e521;
    let _e522 = eye;
    cardEye = vec4<f32>(_e522.x, _e522.y, _e522.z, 9f);
    let _e527 = m_2;
    param_40 = _e527;
    let _e528 = local_12;
    param_41 = _e528;
    let _e531 = unnamed.eyeTime[3u];
    param_42 = _e531;
    let _e532 = place_u0028_mf44_u003b_vf3_u003b_f1_u003b((&param_40), (&param_41), (&param_42));
    p_1 = _e532;
    let _e534 = unnamed.viewProjection;
    param_43 = _e534;
    let _e535 = farDepth_u0028_mf44_u003b((&param_43));
    cardEye[3u] = _e535;
    let _e537 = tint_1;
    instanceTint = _e537.xyz;
    let _e539 = p_1;
    cardWorld = _e539;
    let _e540 = p_1;
    let _e541 = m_2;
    let _e542 = local_12;
    swayed = (_e540 - (_e541 * vec4<f32>(_e542.x, _e542.y, _e542.z, 1f)).xyz);
    let _e551 = m_2[0];
    let _e552 = _e551.xyz;
    let _e555 = m_2[3][0u];
    turn0_ = vec4<f32>(_e552.x, _e552.y, _e552.z, _e555);
    let _e561 = m_2[1];
    let _e562 = _e561.xyz;
    let _e565 = m_2[3][1u];
    turn1_ = vec4<f32>(_e562.x, _e562.y, _e562.z, _e565);
    let _e571 = m_2[2];
    let _e572 = _e571.xyz;
    let _e575 = m_2[3][2u];
    turn2_ = vec4<f32>(_e572.x, _e572.y, _e572.z, _e575);
    let _e581 = unnamed.viewProjection;
    let _e582 = p_1;
    unnamed_1.gl_Position = (_e581 * vec4<f32>(_e582.x, _e582.y, _e582.z, 1f));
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
