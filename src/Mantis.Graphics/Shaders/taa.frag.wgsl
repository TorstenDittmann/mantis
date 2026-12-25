var<private> blend_1: vec4<f32>;
@group(2) @binding(4)
var motionVectorsTexture: texture_2d<f32>;
@group(2) @binding(5)
var motionVectorsSampler: sampler;
@group(2) @binding(6)
var previousMotionTexture: texture_2d<f32>;
@group(2) @binding(7)
var previousMotionSampler: sampler;
@group(2) @binding(8)
var motionTilesTexture: texture_2d<f32>;
@group(2) @binding(9)
var motionTilesSampler: sampler;
@group(2) @binding(0)
var sceneColorTexture: texture_2d<f32>;
@group(2) @binding(1)
var sceneColorSampler: sampler;
@group(2) @binding(2)
var historyColorTexture: texture_2d<f32>;
@group(2) @binding(3)
var historyColorSampler: sampler;
var<private> sampleOffset_1: vec4<f32>;
var<private> pixel: vec4<f32>;
var<private> gl_FragCoord_1: vec4<f32>;
var<private> texCoord_1: vec2<f32>;

fn luma_u0028_vf3_u003b(c: ptr<function, vec3<f32>>) -> f32 {
    let _e74 = (*c);
    return dot(_e74, vec3<f32>(0.2126f, 0.7152f, 0.0722f));
}

fn fromWeighted_u0028_vf3_u003b(c_1: ptr<function, vec3<f32>>) -> vec3<f32> {
    var param: vec3<f32>;

    let _e75 = (*c_1);
    let _e76 = (*c_1);
    param = _e76;
    let _e77 = luma_u0028_vf3_u003b((&param));
    let _e79 = blend_1[1u];
    return (_e75 / vec3(max((1f - (_e77 * _e79)), 0.0001f)));
}

fn fromYCoCg_u0028_vf3_u003b(c_2: ptr<function, vec3<f32>>) -> vec3<f32> {
    let _e75 = (*c_2)[0u];
    let _e77 = (*c_2)[1u];
    let _e80 = (*c_2)[2u];
    let _e83 = (*c_2)[0u];
    let _e85 = (*c_2)[2u];
    let _e88 = (*c_2)[0u];
    let _e90 = (*c_2)[1u];
    let _e93 = (*c_2)[2u];
    return vec3<f32>(((_e75 + _e77) - _e80), (_e83 + _e85), ((_e88 - _e90) - _e93));
}

fn motionNear_u0028_vi2_u003b_vi2_u003b(p: ptr<function, vec2<i32>>, size: ptr<function, vec2<i32>>) -> vec2<f32> {
    var low: vec2<i32>;
    var high: vec2<i32>;
    var most: vec2<f32>;

    let _e78 = (*p);
    let _e81 = (*size);
    low = (clamp((_e78 - vec2(13i)), vec2<i32>(0i, 0i), (_e81 - vec2(1i))) / vec2(32i));
    let _e87 = (*p);
    let _e90 = (*size);
    high = (clamp((_e87 + vec2(13i)), vec2<i32>(0i, 0i), (_e90 - vec2(1i))) / vec2(32i));
    let _e96 = low;
    let _e97 = textureLoad(motionTilesTexture, _e96, 0i);
    let _e99 = high;
    let _e100 = textureLoad(motionTilesTexture, _e99, 0i);
    let _e104 = low[0u];
    let _e106 = high[1u];
    let _e108 = textureLoad(motionTilesTexture, vec2<i32>(_e104, _e106), 0i);
    let _e111 = high[0u];
    let _e113 = low[1u];
    let _e115 = textureLoad(motionTilesTexture, vec2<i32>(_e111, _e113), 0i);
    most = max(max(_e97.xy, _e100.xy), max(_e108.xy, _e115.xy));
    let _e119 = most;
    return (_e119 * 16f);
}

fn clipToBox_u0028_vf3_u003b_vf3_u003b_vf3_u003b(value: ptr<function, vec3<f32>>, low_1: ptr<function, vec3<f32>>, high_1: ptr<function, vec3<f32>>) -> vec3<f32> {
    var center: vec3<f32>;
    var extent: vec3<f32>;
    var offset: vec3<f32>;
    var units: vec3<f32>;
    var largest: f32;
    var local: vec3<f32>;

    let _e82 = (*high_1);
    let _e83 = (*low_1);
    center = ((_e82 + _e83) * 0.5f);
    let _e86 = (*high_1);
    let _e87 = (*low_1);
    extent = (((_e86 - _e87) * 0.5f) + vec3(0.00001f));
    let _e92 = (*value);
    let _e93 = center;
    offset = (_e92 - _e93);
    let _e95 = offset;
    let _e96 = extent;
    units = abs((_e95 / _e96));
    let _e100 = units[0u];
    let _e102 = units[1u];
    let _e104 = units[2u];
    largest = max(_e100, max(_e102, _e104));
    let _e107 = largest;
    if (_e107 > 1f) {
        let _e109 = center;
        let _e110 = offset;
        let _e111 = largest;
        local = (_e109 + (_e110 / vec3(_e111)));
    } else {
        let _e115 = (*value);
        local = _e115;
    }
    let _e116 = local;
    return _e116;
}

fn toYCoCg_u0028_vf3_u003b(c_3: ptr<function, vec3<f32>>) -> vec3<f32> {
    let _e74 = (*c_3);
    let _e76 = (*c_3);
    let _e78 = (*c_3);
    return vec3<f32>(dot(_e74, vec3<f32>(0.25f, 0.5f, 0.25f)), dot(_e76, vec3<f32>(0.5f, 0f, -0.5f)), dot(_e78, vec3<f32>(-0.25f, 0.5f, -0.25f)));
}

fn history_u0028_vf2_u003b_vf2_u003b(uv: ptr<function, vec2<f32>>, size_1: ptr<function, vec2<f32>>) -> vec3<f32> {
    var position: vec2<f32>;
    var center_1: vec2<f32>;
    var f: vec2<f32>;
    var w0_: vec2<f32>;
    var w1_: vec2<f32>;
    var w2_: vec2<f32>;
    var w3_: vec2<f32>;
    var w12_: vec2<f32>;
    var t0_: vec2<f32>;
    var t3_: vec2<f32>;
    var t12_: vec2<f32>;
    var sum: vec3<f32>;
    var weight: f32;

    let _e88 = (*uv);
    let _e89 = (*size_1);
    position = (_e88 * _e89);
    let _e91 = position;
    center_1 = (floor((_e91 - vec2(0.5f))) + vec2(0.5f));
    let _e97 = position;
    let _e98 = center_1;
    f = (_e97 - _e98);
    let _e100 = f;
    let _e101 = f;
    let _e102 = f;
    w0_ = (_e100 * (vec2(-0.5f) + (_e101 * (vec2(1f) - (_e102 * 0.5f)))));
    let _e110 = f;
    let _e111 = f;
    let _e113 = f;
    w1_ = (vec2(1f) + ((_e110 * _e111) * (vec2(-2.5f) + (_e113 * 1.5f))));
    let _e120 = f;
    let _e121 = f;
    let _e122 = f;
    w2_ = (_e120 * (vec2(0.5f) + (_e121 * (vec2(2f) - (_e122 * 1.5f)))));
    let _e130 = f;
    let _e131 = f;
    let _e133 = f;
    w3_ = ((_e130 * _e131) * (vec2(-0.5f) + (_e133 * 0.5f)));
    let _e138 = w1_;
    let _e139 = w2_;
    w12_ = (_e138 + _e139);
    let _e141 = center_1;
    let _e144 = (*size_1);
    t0_ = ((_e141 - vec2(1f)) / _e144);
    let _e146 = center_1;
    let _e149 = (*size_1);
    t3_ = ((_e146 + vec2(2f)) / _e149);
    let _e151 = center_1;
    let _e152 = w2_;
    let _e153 = w12_;
    let _e156 = (*size_1);
    t12_ = ((_e151 + (_e152 / _e153)) / _e156);
    let _e159 = t12_[0u];
    let _e161 = t0_[1u];
    let _e163 = textureSample(historyColorTexture, historyColorSampler, vec2<f32>(_e159, _e161));
    let _e166 = w12_[0u];
    let _e168 = w0_[1u];
    let _e172 = t0_[0u];
    let _e174 = t12_[1u];
    let _e176 = textureSample(historyColorTexture, historyColorSampler, vec2<f32>(_e172, _e174));
    let _e179 = w0_[0u];
    let _e181 = w12_[1u];
    let _e185 = t12_;
    let _e186 = textureSample(historyColorTexture, historyColorSampler, _e185);
    let _e189 = w12_[0u];
    let _e191 = w12_[1u];
    let _e196 = t3_[0u];
    let _e198 = t12_[1u];
    let _e200 = textureSample(historyColorTexture, historyColorSampler, vec2<f32>(_e196, _e198));
    let _e203 = w3_[0u];
    let _e205 = w12_[1u];
    let _e210 = t12_[0u];
    let _e212 = t3_[1u];
    let _e214 = textureSample(historyColorTexture, historyColorSampler, vec2<f32>(_e210, _e212));
    let _e217 = w12_[0u];
    let _e219 = w3_[1u];
    sum = (((((_e163.xyz * (_e166 * _e168)) + (_e176.xyz * (_e179 * _e181))) + (_e186.xyz * (_e189 * _e191))) + (_e200.xyz * (_e203 * _e205))) + (_e214.xyz * (_e217 * _e219)));
    let _e224 = w12_[0u];
    let _e226 = w0_[1u];
    let _e229 = w0_[0u];
    let _e231 = w12_[1u];
    let _e235 = w12_[0u];
    let _e237 = w12_[1u];
    let _e241 = w3_[0u];
    let _e243 = w12_[1u];
    let _e247 = w12_[0u];
    let _e249 = w3_[1u];
    weight = (((((_e224 * _e226) + (_e229 * _e231)) + (_e235 * _e237)) + (_e241 * _e243)) + (_e247 * _e249));
    let _e252 = sum;
    let _e253 = weight;
    return max((_e252 / vec3(_e253)), vec3<f32>(0f, 0f, 0f));
}

fn toWeighted_u0028_vf3_u003b(c_4: ptr<function, vec3<f32>>) -> vec3<f32> {
    var param_1: vec3<f32>;

    let _e75 = (*c_4);
    let _e76 = (*c_4);
    param_1 = _e76;
    let _e77 = luma_u0028_vf3_u003b((&param_1));
    let _e79 = blend_1[1u];
    return (_e75 / vec3((1f + (_e77 * _e79))));
}

fn speed_u0028_vf4_u003b_vf2_u003b(m: ptr<function, vec4<f32>>, pixels: ptr<function, vec2<f32>>) -> f32 {
    var phi_172_: bool;

    let _e75 = (*m);
    let _e77 = (*pixels);
    let _e81 = (*m)[3u];
    let _e85 = (*m)[3u];
    let _e86 = (_e85 > 0f);
    phi_172_ = _e86;
    if _e86 {
        let _e88 = (*m)[3u];
        phi_172_ = (_e88 < 0.75f);
    }
    let _e91 = phi_172_;
    return ((length((_e75.xy * _e77)) * step(0.75f, _e81)) + (select(0f, 1f, _e91) * 4f));
}

fn neighbor_u0028_vi2_u003b_vi2_u003b(p_1: ptr<function, vec2<i32>>, size_2: ptr<function, vec2<i32>>) -> vec3<f32> {
    var param_2: vec3<f32>;
    var param_3: vec3<f32>;

    let _e77 = (*p_1);
    let _e78 = (*size_2);
    let _e82 = textureLoad(sceneColorTexture, clamp(_e77, vec2<i32>(0i, 0i), (_e78 - vec2(1i))), 0i);
    param_2 = max(_e82.xyz, vec3<f32>(0f, 0f, 0f));
    let _e85 = toWeighted_u0028_vf3_u003b((&param_2));
    param_3 = _e85;
    let _e86 = toYCoCg_u0028_vf3_u003b((&param_3));
    return _e86;
}

fn reconstruct_u0028_vf2_u003b_vi2_u003b(uv_1: ptr<function, vec2<f32>>, size_3: ptr<function, vec2<i32>>) -> vec4<f32> {
    var pos: vec2<f32>;
    var p_2: vec2<i32>;
    var lo: vec3<f32>;
    var hi: vec3<f32>;
    var sum_1: vec3<f32>;
    var weight_1: f32;
    var motion: vec4<f32>;
    var nearest: f32;
    var y: i32;
    var x: i32;
    var q: vec2<i32>;
    var at: vec2<i32>;
    var c_5: vec3<f32>;
    var param_4: vec2<i32>;
    var param_5: vec2<i32>;
    var delta: vec2<f32>;
    var d: f32;
    var t: f32;
    var w: f32;
    var m_1: vec4<f32>;
    var now: vec3<f32>;
    var prev: vec2<f32>;
    var old: vec4<f32>;
    var mismatch: f32;
    var trust: f32;
    var past: vec3<f32>;
    var param_6: vec2<f32>;
    var param_7: vec2<f32>;
    var param_8: vec3<f32>;
    var param_9: vec3<f32>;
    var clipped: vec3<f32>;
    var phase: vec2<f32>;
    var fresh: f32;
    var reactive: f32;
    var alpha: f32;
    var param_10: vec3<f32>;
    var param_11: vec3<f32>;
    var phi_746_: bool;
    var phi_786_: bool;
    var phi_787_: bool;
    var phi_793_: bool;
    var phi_800_: bool;
    var phi_848_: bool;

    let _e112 = (*uv_1);
    let _e113 = (*size_3);
    let _e116 = sampleOffset_1;
    pos = ((_e112 * vec2<f32>(_e113)) + _e116.xy);
    let _e119 = pos;
    p_2 = vec2<i32>(floor(_e119));
    lo = vec3<f32>(1000000000f, 1000000000f, 1000000000f);
    hi = vec3<f32>(-1000000000f, -1000000000f, -1000000000f);
    sum_1 = vec3<f32>(0f, 0f, 0f);
    weight_1 = 0f;
    motion = vec4<f32>(0f, 0f, 0f, 0f);
    nearest = -1f;
    y = -1i;
    loop {
        let _e122 = y;
        if (_e122 <= 1i) {
            x = -1i;
            loop {
                let _e124 = x;
                if (_e124 <= 1i) {
                    let _e126 = p_2;
                    let _e127 = x;
                    let _e128 = y;
                    q = (_e126 + vec2<i32>(_e127, _e128));
                    let _e131 = q;
                    let _e132 = (*size_3);
                    at = clamp(_e131, vec2<i32>(0i, 0i), (_e132 - vec2(1i)));
                    let _e136 = at;
                    param_4 = _e136;
                    let _e137 = (*size_3);
                    param_5 = _e137;
                    let _e138 = neighbor_u0028_vi2_u003b_vi2_u003b((&param_4), (&param_5));
                    c_5 = _e138;
                    let _e139 = lo;
                    let _e140 = c_5;
                    lo = min(_e139, _e140);
                    let _e142 = hi;
                    let _e143 = c_5;
                    hi = max(_e142, _e143);
                    let _e145 = q;
                    let _e149 = pos;
                    delta = ((vec2<f32>(_e145) + vec2(0.5f)) - _e149);
                    let _e151 = delta;
                    let _e152 = delta;
                    d = dot(_e151, _e152);
                    let _e154 = d;
                    t = max(0f, (1f - (_e154 / 2.25f)));
                    let _e158 = t;
                    let _e159 = t;
                    let _e161 = t;
                    w = ((_e158 * _e159) * _e161);
                    let _e163 = c_5;
                    let _e164 = w;
                    let _e166 = sum_1;
                    sum_1 = (_e166 + (_e163 * _e164));
                    let _e168 = w;
                    let _e169 = weight_1;
                    weight_1 = (_e169 + _e168);
                    let _e171 = at;
                    let _e172 = textureLoad(motionVectorsTexture, _e171, 0i);
                    m_1 = _e172;
                    let _e174 = m_1[3u];
                    let _e175 = (_e174 > 0f);
                    phi_746_ = _e175;
                    if _e175 {
                        let _e177 = m_1[2u];
                        let _e178 = nearest;
                        phi_746_ = (_e177 > _e178);
                    }
                    let _e181 = phi_746_;
                    if _e181 {
                        let _e182 = m_1;
                        motion = _e182;
                        let _e184 = m_1[2u];
                        nearest = _e184;
                    }
                    continue;
                } else {
                    break;
                }
                continuing {
                    let _e185 = x;
                    x = (_e185 + 1i);
                }
            }
            continue;
        } else {
            break;
        }
        continuing {
            let _e187 = y;
            y = (_e187 + 1i);
        }
    }
    let _e189 = sum_1;
    let _e190 = weight_1;
    let _e194 = lo;
    let _e195 = hi;
    now = clamp((_e189 / vec3(max(_e190, 0.0001f))), _e194, _e195);
    let _e197 = (*uv_1);
    let _e198 = motion;
    prev = (_e197 - (_e198.xy * vec2<f32>(0.5f, -0.5f)));
    let _e203 = blend_1[2u];
    let _e204 = (_e203 < 0.5f);
    phi_787_ = _e204;
    if _e204 {
        let _e206 = motion[3u];
        let _e207 = (_e206 == 0f);
        phi_786_ = _e207;
        if !(_e207) {
            let _e210 = motion[3u];
            phi_786_ = (_e210 >= 0.75f);
        }
        let _e213 = phi_786_;
        phi_787_ = _e213;
    }
    let _e215 = phi_787_;
    phi_793_ = _e215;
    if _e215 {
        let _e216 = prev;
        phi_793_ = all((_e216 >= vec2<f32>(0f, 0f)));
    }
    let _e220 = phi_793_;
    phi_800_ = _e220;
    if _e220 {
        let _e221 = prev;
        phi_800_ = all((_e221 < vec2<f32>(1f, 1f)));
    }
    let _e225 = phi_800_;
    if _e225 {
        let _e226 = prev;
        let _e227 = (*size_3);
        let _e231 = textureLoad(previousMotionTexture, vec2<i32>((_e226 * vec2<f32>(_e227))), 0i);
        old = _e231;
        let _e232 = motion;
        let _e234 = old;
        let _e237 = (*size_3);
        mismatch = length((((_e232.xy - _e234.xy) * vec2<f32>(_e237)) * 0.5f));
        let _e242 = mismatch;
        trust = (1f - smoothstep(0.5f, 3f, _e242));
        let _e246 = old[3u];
        let _e249 = motion[3u];
        let _e251 = ((_e246 > 0f) != (_e249 > 0f));
        phi_848_ = _e251;
        if !(_e251) {
            let _e254 = old[2u];
            let _e256 = motion[2u];
            phi_848_ = (abs((_e254 - _e256)) > 0.01f);
        }
        let _e261 = phi_848_;
        if _e261 {
            trust = 0f;
        }
        let _e262 = textureDimensions(historyColorTexture, 0i);
        let _e265 = prev;
        param_6 = _e265;
        param_7 = vec2<f32>(vec2<i32>(_e262));
        let _e266 = history_u0028_vf2_u003b_vf2_u003b((&param_6), (&param_7));
        param_8 = _e266;
        let _e267 = toWeighted_u0028_vf3_u003b((&param_8));
        param_9 = _e267;
        let _e268 = toYCoCg_u0028_vf3_u003b((&param_9));
        past = _e268;
        let _e269 = past;
        let _e270 = lo;
        let _e271 = hi;
        clipped = clamp(_e269, _e270, _e271);
        let _e273 = pos;
        phase = (fract(_e273) - vec2(0.5f));
        let _e278 = blend_1[0u];
        let _e280 = phase;
        let _e281 = phase;
        fresh = ((1f - _e278) * mix(1.4f, 0.65f, smoothstep(0f, 0.38f, dot(_e280, _e281))));
        let _e287 = past[0u];
        let _e289 = clipped[0u];
        reactive = smoothstep(0.04f, 0.2f, abs((_e287 - _e289)));
        let _e293 = now;
        let _e294 = clipped;
        let _e296 = blend_1[0u];
        let _e298 = fresh;
        let _e302 = trust;
        let _e304 = reactive;
        now = mix(_e293, _e294, vec3(((min((_e296 * 1.05f), clamp((1f - _e298), 0f, 0.97f)) * _e302) * (1f - _e304))));
    }
    let _e309 = p_2;
    let _e310 = (*size_3);
    let _e314 = textureLoad(sceneColorTexture, clamp(_e309, vec2<i32>(0i, 0i), (_e310 - vec2(1i))), 0i);
    alpha = _e314.w;
    let _e316 = now;
    param_10 = _e316;
    let _e317 = fromYCoCg_u0028_vf3_u003b((&param_10));
    param_11 = _e317;
    let _e318 = fromWeighted_u0028_vf3_u003b((&param_11));
    let _e319 = max(_e318, vec3<f32>(0f, 0f, 0f));
    let _e320 = alpha;
    return vec4<f32>(_e319.x, _e319.y, _e319.z, _e320);
}

fn motionTile_u0028_vi2_u003b(tile: ptr<function, vec2<i32>>) -> vec4<f32> {
    var size_4: vec2<i32>;
    var start: vec2<i32>;
    var end: vec2<i32>;
    var most_1: vec2<f32>;
    var pixels_1: vec2<f32>;
    var y_1: i32;
    var x_1: i32;
    var p_3: vec2<i32>;
    var param_12: vec4<f32>;
    var param_13: vec2<f32>;
    var param_14: vec4<f32>;
    var param_15: vec2<f32>;
    var steps: vec2<f32>;

    let _e87 = textureDimensions(motionVectorsTexture, 0i);
    size_4 = vec2<i32>(_e87);
    let _e89 = (*tile);
    start = (_e89 * vec2(32i));
    let _e92 = start;
    let _e95 = size_4;
    end = min((_e92 + vec2(32i)), _e95);
    most_1 = vec2<f32>(0f, 0f);
    let _e97 = size_4;
    pixels_1 = (vec2<f32>(_e97) * 0.5f);
    let _e101 = start[1u];
    y_1 = _e101;
    loop {
        let _e102 = y_1;
        let _e104 = end[1u];
        if (_e102 < _e104) {
            let _e107 = start[0u];
            x_1 = _e107;
            loop {
                let _e108 = x_1;
                let _e110 = end[0u];
                if (_e108 < _e110) {
                    let _e112 = x_1;
                    let _e113 = y_1;
                    p_3 = vec2<i32>(_e112, _e113);
                    let _e115 = most_1;
                    let _e116 = p_3;
                    let _e117 = textureLoad(motionVectorsTexture, _e116, 0i);
                    param_12 = _e117;
                    let _e118 = pixels_1;
                    param_13 = _e118;
                    let _e119 = speed_u0028_vf4_u003b_vf2_u003b((&param_12), (&param_13));
                    let _e120 = p_3;
                    let _e121 = textureLoad(previousMotionTexture, _e120, 0i);
                    param_14 = _e121;
                    let _e122 = pixels_1;
                    param_15 = _e122;
                    let _e123 = speed_u0028_vf4_u003b_vf2_u003b((&param_14), (&param_15));
                    most_1 = max(_e115, vec2<f32>(_e119, _e123));
                    continue;
                } else {
                    break;
                }
                continuing {
                    let _e126 = x_1;
                    x_1 = (_e126 + 1i);
                }
            }
            continue;
        } else {
            break;
        }
        continuing {
            let _e128 = y_1;
            y_1 = (_e128 + 1i);
        }
    }
    let _e130 = most_1;
    steps = min((ceil(((_e130 / vec2(16f)) * 255f)) + vec2(0.25f)), vec2(255f));
    let _e139 = steps;
    let _e142 = most_1;
    let _e144 = select(vec2<f32>(0f, 0f), (_e139 / vec2(255f)), (_e142 > vec2<f32>(0f, 0f)));
    return vec4<f32>(_e144.x, _e144.y, 0f, 1f);
}

fn main_1() {
    var param_16: vec2<i32>;
    var size_5: vec2<i32>;
    var param_17: vec2<f32>;
    var param_18: vec2<i32>;
    var p_4: vec2<i32>;
    var current: vec4<f32>;
    var m1_: vec3<f32>;
    var m2_: vec3<f32>;
    var low_2: vec3<f32>;
    var high_2: vec3<f32>;
    var pixels_2: vec2<f32>;
    var moving: f32;
    var nearest_1: f32;
    var closest: vec2<i32>;
    var y_2: i32;
    var x_2: i32;
    var q_1: vec2<i32>;
    var c_6: vec3<f32>;
    var param_19: vec2<i32>;
    var param_20: vec2<i32>;
    var m_2: vec4<f32>;
    var param_21: vec4<f32>;
    var param_22: vec2<f32>;
    var motion_1: vec4<f32>;
    var uv_2: vec2<f32>;
    var previous: vec2<f32>;
    var now_1: vec3<f32>;
    var param_23: vec3<f32>;
    var mean: vec3<f32>;
    var deviation: vec3<f32>;
    var raw: vec3<f32>;
    var param_24: vec2<f32>;
    var param_25: vec2<f32>;
    var param_26: vec3<f32>;
    var param_27: vec3<f32>;
    var past_1: vec3<f32>;
    var param_28: vec3<f32>;
    var param_29: vec3<f32>;
    var param_30: vec3<f32>;
    var origin: vec2<i32>;
    var around: vec2<f32>;
    var param_31: vec2<i32>;
    var param_32: vec2<i32>;
    var y_3: i32;
    var x_3: i32;
    var m_3: vec4<f32>;
    var param_33: vec4<f32>;
    var param_34: vec2<f32>;
    var ring: i32;
    var radius: f32;
    var k: i32;
    var angle: f32;
    var offset_1: vec2<i32>;
    var m_4: vec4<f32>;
    var n: vec4<f32>;
    var result: vec3<f32>;
    var param_35: vec3<f32>;
    var param_36: vec3<f32>;
    var param_37: vec3<f32>;
    var phi_1074_: bool;
    var phi_1127_: bool;
    var phi_1134_: bool;
    var phi_1141_: bool;
    var phi_1217_: bool;
    var phi_1229_: bool;
    var phi_1386_: bool;
    var phi_1402_: bool;

    let _e133 = blend_1[3u];
    if (_e133 > 1.5f) {
        let _e135 = gl_FragCoord_1;
        param_16 = vec2<i32>(_e135.xy);
        let _e138 = motionTile_u0028_vi2_u003b((&param_16));
        pixel = _e138;
        return;
    }
    let _e139 = textureDimensions(sceneColorTexture, 0i);
    size_5 = vec2<i32>(_e139);
    let _e142 = blend_1[3u];
    if (_e142 > 0.5f) {
        let _e144 = texCoord_1;
        param_17 = _e144;
        let _e145 = size_5;
        param_18 = _e145;
        let _e146 = reconstruct_u0028_vf2_u003b_vi2_u003b((&param_17), (&param_18));
        pixel = _e146;
        return;
    }
    let _e147 = gl_FragCoord_1;
    p_4 = vec2<i32>(_e147.xy);
    let _e150 = p_4;
    let _e151 = textureLoad(sceneColorTexture, _e150, 0i);
    current = _e151;
    let _e153 = blend_1[2u];
    if (_e153 > 0.5f) {
        let _e155 = current;
        pixel = _e155;
        return;
    }
    m1_ = vec3<f32>(0f, 0f, 0f);
    m2_ = vec3<f32>(0f, 0f, 0f);
    low_2 = vec3<f32>(1000000000f, 1000000000f, 1000000000f);
    high_2 = vec3<f32>(-1000000000f, -1000000000f, -1000000000f);
    let _e156 = size_5;
    pixels_2 = (vec2<f32>(_e156) * 0.5f);
    moving = 0f;
    nearest_1 = -1f;
    let _e159 = p_4;
    closest = _e159;
    y_2 = -1i;
    loop {
        let _e160 = y_2;
        if (_e160 <= 1i) {
            x_2 = -1i;
            loop {
                let _e162 = x_2;
                if (_e162 <= 1i) {
                    let _e164 = p_4;
                    let _e165 = x_2;
                    let _e166 = y_2;
                    q_1 = (_e164 + vec2<i32>(_e165, _e166));
                    let _e169 = q_1;
                    param_19 = _e169;
                    let _e170 = size_5;
                    param_20 = _e170;
                    let _e171 = neighbor_u0028_vi2_u003b_vi2_u003b((&param_19), (&param_20));
                    c_6 = _e171;
                    let _e172 = c_6;
                    let _e173 = m1_;
                    m1_ = (_e173 + _e172);
                    let _e175 = c_6;
                    let _e176 = c_6;
                    let _e178 = m2_;
                    m2_ = (_e178 + (_e175 * _e176));
                    let _e180 = low_2;
                    let _e181 = c_6;
                    low_2 = min(_e180, _e181);
                    let _e183 = high_2;
                    let _e184 = c_6;
                    high_2 = max(_e183, _e184);
                    let _e186 = q_1;
                    let _e187 = size_5;
                    let _e191 = textureLoad(motionVectorsTexture, clamp(_e186, vec2<i32>(0i, 0i), (_e187 - vec2(1i))), 0i);
                    m_2 = _e191;
                    let _e192 = moving;
                    let _e193 = m_2;
                    param_21 = _e193;
                    let _e194 = pixels_2;
                    param_22 = _e194;
                    let _e195 = speed_u0028_vf4_u003b_vf2_u003b((&param_21), (&param_22));
                    moving = max(_e192, _e195);
                    let _e198 = m_2[3u];
                    let _e199 = (_e198 > 0f);
                    phi_1074_ = _e199;
                    if _e199 {
                        let _e201 = m_2[2u];
                        let _e202 = nearest_1;
                        phi_1074_ = (_e201 > _e202);
                    }
                    let _e205 = phi_1074_;
                    if _e205 {
                        let _e207 = m_2[2u];
                        nearest_1 = _e207;
                        let _e208 = q_1;
                        let _e209 = size_5;
                        closest = clamp(_e208, vec2<i32>(0i, 0i), (_e209 - vec2(1i)));
                    }
                    continue;
                } else {
                    break;
                }
                continuing {
                    let _e213 = x_2;
                    x_2 = (_e213 + 1i);
                }
            }
            continue;
        } else {
            break;
        }
        continuing {
            let _e215 = y_2;
            y_2 = (_e215 + 1i);
        }
    }
    let _e217 = closest;
    let _e218 = textureLoad(motionVectorsTexture, _e217, 0i);
    motion_1 = _e218;
    let _e219 = p_4;
    let _e223 = size_5;
    uv_2 = ((vec2<f32>(_e219) + vec2(0.5f)) / vec2<f32>(_e223));
    let _e226 = uv_2;
    let _e227 = motion_1;
    let _e231 = motion_1[3u];
    previous = (_e226 - ((_e227.xy * vec2<f32>(0.5f, -0.5f)) * step(0.75f, _e231)));
    let _e235 = current;
    param_23 = max(_e235.xyz, vec3<f32>(0f, 0f, 0f));
    let _e238 = toWeighted_u0028_vf3_u003b((&param_23));
    now_1 = _e238;
    let _e240 = motion_1[3u];
    let _e241 = (_e240 > 0f);
    phi_1127_ = _e241;
    if _e241 {
        let _e243 = motion_1[3u];
        phi_1127_ = (_e243 < 0.75f);
    }
    let _e246 = phi_1127_;
    phi_1134_ = _e246;
    if !(_e246) {
        let _e248 = previous;
        phi_1134_ = any((_e248 < vec2<f32>(0f, 0f)));
    }
    let _e252 = phi_1134_;
    phi_1141_ = _e252;
    if !(_e252) {
        let _e254 = previous;
        phi_1141_ = any((_e254 > vec2<f32>(1f, 1f)));
    }
    let _e258 = phi_1141_;
    if _e258 {
        let _e259 = current;
        pixel = _e259;
        return;
    }
    let _e260 = m1_;
    mean = (_e260 / vec3(9f));
    let _e263 = m2_;
    let _e266 = mean;
    let _e267 = mean;
    deviation = sqrt(max(((_e263 / vec3(9f)) - (_e266 * _e267)), vec3<f32>(0f, 0f, 0f)));
    let _e272 = low_2;
    let _e273 = mean;
    let _e274 = deviation;
    low_2 = max(_e272, (_e273 - (_e274 * 1.25f)));
    let _e278 = high_2;
    let _e279 = mean;
    let _e280 = deviation;
    high_2 = min(_e278, (_e279 + (_e280 * 1.25f)));
    let _e284 = size_5;
    let _e286 = previous;
    param_24 = _e286;
    param_25 = vec2<f32>(_e284);
    let _e287 = history_u0028_vf2_u003b_vf2_u003b((&param_24), (&param_25));
    param_26 = _e287;
    let _e288 = toWeighted_u0028_vf3_u003b((&param_26));
    param_27 = _e288;
    let _e289 = toYCoCg_u0028_vf3_u003b((&param_27));
    raw = _e289;
    let _e290 = raw;
    param_28 = _e290;
    let _e291 = low_2;
    param_29 = _e291;
    let _e292 = high_2;
    param_30 = _e292;
    let _e293 = clipToBox_u0028_vf3_u003b_vf3_u003b_vf3_u003b((&param_28), (&param_29), (&param_30));
    past_1 = _e293;
    let _e294 = nearest_1;
    let _e296 = moving;
    let _e298 = ((_e294 < 0.9f) && (_e296 < 0.25f));
    phi_1217_ = _e298;
    if _e298 {
        let _e299 = previous;
        let _e300 = size_5;
        let _e304 = size_5;
        let _e308 = textureLoad(previousMotionTexture, clamp(vec2<i32>((_e299 * vec2<f32>(_e300))), vec2<i32>(0i, 0i), (_e304 - vec2(1i))), 0i);
        phi_1217_ = (_e308.z >= 0.9f);
    }
    let _e312 = phi_1217_;
    if _e312 {
        moving = 1f;
    }
    let _e313 = moving;
    let _e314 = (_e313 < 0.25f);
    phi_1229_ = _e314;
    if _e314 {
        let _e315 = raw;
        let _e316 = past_1;
        phi_1229_ = any((_e315 != _e316));
    }
    let _e320 = phi_1229_;
    if _e320 {
        let _e321 = previous;
        let _e322 = size_5;
        origin = vec2<i32>((_e321 * vec2<f32>(_e322)));
        let _e326 = p_4;
        param_31 = _e326;
        let _e327 = size_5;
        param_32 = _e327;
        let _e328 = motionNear_u0028_vi2_u003b_vi2_u003b((&param_31), (&param_32));
        around = _e328;
        let _e330 = around[1u];
        let _e331 = moving;
        if (_e330 > _e331) {
            y_3 = -1i;
            loop {
                let _e333 = y_3;
                if (_e333 <= 1i) {
                    x_3 = -1i;
                    loop {
                        let _e335 = x_3;
                        if (_e335 <= 1i) {
                            let _e337 = origin;
                            let _e338 = x_3;
                            let _e339 = y_3;
                            let _e342 = size_5;
                            let _e346 = textureLoad(previousMotionTexture, clamp((_e337 + vec2<i32>(_e338, _e339)), vec2<i32>(0i, 0i), (_e342 - vec2(1i))), 0i);
                            m_3 = _e346;
                            let _e347 = moving;
                            let _e348 = m_3;
                            param_33 = _e348;
                            let _e349 = pixels_2;
                            param_34 = _e349;
                            let _e350 = speed_u0028_vf4_u003b_vf2_u003b((&param_33), (&param_34));
                            moving = max(_e347, _e350);
                            continue;
                        } else {
                            break;
                        }
                        continuing {
                            let _e352 = x_3;
                            x_3 = (_e352 + 1i);
                        }
                    }
                    continue;
                } else {
                    break;
                }
                continuing {
                    let _e354 = y_3;
                    y_3 = (_e354 + 1i);
                }
            }
        }
        ring = 0i;
        loop {
            let _e356 = ring;
            let _e358 = moving;
            if ((_e356 < 3i) && (_e358 < 0.25f)) {
                let _e361 = ring;
                radius = (3f * f32((1i << u32(_e361))));
                let _e367 = around[0u];
                let _e369 = around[1u];
                let _e371 = radius;
                if (max(_e367, _e369) < (_e371 - 2f)) {
                    break;
                }
                k = 0i;
                loop {
                    let _e374 = k;
                    let _e376 = moving;
                    if ((_e374 < 16i) && (_e376 < 0.25f)) {
                        let _e379 = k;
                        angle = (f32(_e379) * 0.3926991f);
                        let _e382 = angle;
                        let _e384 = angle;
                        let _e387 = radius;
                        offset_1 = vec2<i32>(round((vec2<f32>(cos(_e382), sin(_e384)) * _e387)));
                        let _e391 = p_4;
                        let _e392 = offset_1;
                        let _e394 = size_5;
                        let _e398 = textureLoad(motionVectorsTexture, clamp((_e391 + _e392), vec2<i32>(0i, 0i), (_e394 - vec2(1i))), 0i);
                        m_4 = _e398;
                        let _e399 = origin;
                        let _e400 = offset_1;
                        let _e402 = size_5;
                        let _e406 = textureLoad(previousMotionTexture, clamp((_e399 + _e400), vec2<i32>(0i, 0i), (_e402 - vec2(1i))), 0i);
                        n = _e406;
                        let _e408 = m_4[3u];
                        let _e409 = (_e408 > 0.75f);
                        phi_1386_ = _e409;
                        if _e409 {
                            let _e410 = m_4;
                            let _e412 = pixels_2;
                            let _e415 = radius;
                            phi_1386_ = (length((_e410.xy * _e412)) >= (_e415 - 2f));
                        }
                        let _e419 = phi_1386_;
                        if _e419 {
                            moving = 1f;
                        }
                        let _e421 = n[3u];
                        let _e422 = (_e421 > 0.75f);
                        phi_1402_ = _e422;
                        if _e422 {
                            let _e423 = n;
                            let _e425 = pixels_2;
                            let _e428 = radius;
                            phi_1402_ = (length((_e423.xy * _e425)) >= (_e428 - 2f));
                        }
                        let _e432 = phi_1402_;
                        if _e432 {
                            moving = 1f;
                        }
                        continue;
                    } else {
                        break;
                    }
                    continuing {
                        let _e433 = k;
                        k = (_e433 + 1i);
                    }
                }
                continue;
            } else {
                break;
            }
            continuing {
                let _e435 = ring;
                ring = (_e435 + 1i);
            }
        }
    }
    let _e437 = raw;
    let _e438 = past_1;
    let _e439 = moving;
    past_1 = mix(_e437, _e438, vec3(mix(0.5f, 1f, clamp((_e439 / 0.25f), 0f, 1f))));
    let _e445 = now_1;
    param_35 = _e445;
    let _e446 = toYCoCg_u0028_vf3_u003b((&param_35));
    let _e447 = past_1;
    let _e449 = blend_1[0u];
    result = mix(_e446, _e447, vec3(_e449));
    let _e452 = result;
    param_36 = _e452;
    let _e453 = fromYCoCg_u0028_vf3_u003b((&param_36));
    param_37 = _e453;
    let _e454 = fromWeighted_u0028_vf3_u003b((&param_37));
    let _e455 = max(_e454, vec3<f32>(0f, 0f, 0f));
    let _e457 = current[3u];
    pixel = vec4<f32>(_e455.x, _e455.y, _e455.z, _e457);
    return;
}

@fragment
fn main(@location(0) @interpolate(flat) blend: vec4<f32>, @location(2) @interpolate(flat) sampleOffset: vec4<f32>, @builtin(position) gl_FragCoord: vec4<f32>, @location(1) texCoord: vec2<f32>) -> @location(0) vec4<f32> {
    blend_1 = blend;
    sampleOffset_1 = sampleOffset;
    gl_FragCoord_1 = gl_FragCoord;
    texCoord_1 = texCoord;
    main_1();
    let _e9 = pixel;
    return _e9;
}
