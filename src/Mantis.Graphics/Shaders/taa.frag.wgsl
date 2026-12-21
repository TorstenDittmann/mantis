var<private> blend_1: vec4<f32>;
@group(2) @binding(0)
var sceneColorTexture: texture_2d<f32>;
@group(2) @binding(1)
var sceneColorSampler: sampler;
@group(2) @binding(2)
var historyColorTexture: texture_2d<f32>;
@group(2) @binding(3)
var historyColorSampler: sampler;
var<private> sampleOffset_1: vec4<f32>;
@group(2) @binding(4)
var motionVectorsTexture: texture_2d<f32>;
@group(2) @binding(5)
var motionVectorsSampler: sampler;
@group(2) @binding(6)
var previousMotionTexture: texture_2d<f32>;
@group(2) @binding(7)
var previousMotionSampler: sampler;
var<private> pixel: vec4<f32>;
var<private> texCoord_1: vec2<f32>;
var<private> gl_FragCoord_1: vec4<f32>;

fn luma_u0028_vf3_u003b(c: ptr<function, vec3<f32>>) -> f32 {
    let _e66 = (*c);
    return dot(_e66, vec3<f32>(0.2126f, 0.7152f, 0.0722f));
}

fn fromWeighted_u0028_vf3_u003b(c_1: ptr<function, vec3<f32>>) -> vec3<f32> {
    var param: vec3<f32>;

    let _e67 = (*c_1);
    let _e68 = (*c_1);
    param = _e68;
    let _e69 = luma_u0028_vf3_u003b((&param));
    let _e71 = blend_1[1u];
    return (_e67 / vec3(max((1f - (_e69 * _e71)), 0.0001f)));
}

fn fromYCoCg_u0028_vf3_u003b(c_2: ptr<function, vec3<f32>>) -> vec3<f32> {
    let _e67 = (*c_2)[0u];
    let _e69 = (*c_2)[1u];
    let _e72 = (*c_2)[2u];
    let _e75 = (*c_2)[0u];
    let _e77 = (*c_2)[2u];
    let _e80 = (*c_2)[0u];
    let _e82 = (*c_2)[1u];
    let _e85 = (*c_2)[2u];
    return vec3<f32>(((_e67 + _e69) - _e72), (_e75 + _e77), ((_e80 - _e82) - _e85));
}

fn clipToBox_u0028_vf3_u003b_vf3_u003b_vf3_u003b(value: ptr<function, vec3<f32>>, low: ptr<function, vec3<f32>>, high: ptr<function, vec3<f32>>) -> vec3<f32> {
    var center: vec3<f32>;
    var extent: vec3<f32>;
    var offset: vec3<f32>;
    var units: vec3<f32>;
    var largest: f32;
    var local: vec3<f32>;

    let _e74 = (*high);
    let _e75 = (*low);
    center = ((_e74 + _e75) * 0.5f);
    let _e78 = (*high);
    let _e79 = (*low);
    extent = (((_e78 - _e79) * 0.5f) + vec3(0.00001f));
    let _e84 = (*value);
    let _e85 = center;
    offset = (_e84 - _e85);
    let _e87 = offset;
    let _e88 = extent;
    units = abs((_e87 / _e88));
    let _e92 = units[0u];
    let _e94 = units[1u];
    let _e96 = units[2u];
    largest = max(_e92, max(_e94, _e96));
    let _e99 = largest;
    if (_e99 > 1f) {
        let _e101 = center;
        let _e102 = offset;
        let _e103 = largest;
        local = (_e101 + (_e102 / vec3(_e103)));
    } else {
        let _e107 = (*value);
        local = _e107;
    }
    let _e108 = local;
    return _e108;
}

fn toYCoCg_u0028_vf3_u003b(c_3: ptr<function, vec3<f32>>) -> vec3<f32> {
    let _e66 = (*c_3);
    let _e68 = (*c_3);
    let _e70 = (*c_3);
    return vec3<f32>(dot(_e66, vec3<f32>(0.25f, 0.5f, 0.25f)), dot(_e68, vec3<f32>(0.5f, 0f, -0.5f)), dot(_e70, vec3<f32>(-0.25f, 0.5f, -0.25f)));
}

fn history_u0028_vf2_u003b_vf2_u003b(uv: ptr<function, vec2<f32>>, size: ptr<function, vec2<f32>>) -> vec3<f32> {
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

    let _e80 = (*uv);
    let _e81 = (*size);
    position = (_e80 * _e81);
    let _e83 = position;
    center_1 = (floor((_e83 - vec2(0.5f))) + vec2(0.5f));
    let _e89 = position;
    let _e90 = center_1;
    f = (_e89 - _e90);
    let _e92 = f;
    let _e93 = f;
    let _e94 = f;
    w0_ = (_e92 * (vec2(-0.5f) + (_e93 * (vec2(1f) - (_e94 * 0.5f)))));
    let _e102 = f;
    let _e103 = f;
    let _e105 = f;
    w1_ = (vec2(1f) + ((_e102 * _e103) * (vec2(-2.5f) + (_e105 * 1.5f))));
    let _e112 = f;
    let _e113 = f;
    let _e114 = f;
    w2_ = (_e112 * (vec2(0.5f) + (_e113 * (vec2(2f) - (_e114 * 1.5f)))));
    let _e122 = f;
    let _e123 = f;
    let _e125 = f;
    w3_ = ((_e122 * _e123) * (vec2(-0.5f) + (_e125 * 0.5f)));
    let _e130 = w1_;
    let _e131 = w2_;
    w12_ = (_e130 + _e131);
    let _e133 = center_1;
    let _e136 = (*size);
    t0_ = ((_e133 - vec2(1f)) / _e136);
    let _e138 = center_1;
    let _e141 = (*size);
    t3_ = ((_e138 + vec2(2f)) / _e141);
    let _e143 = center_1;
    let _e144 = w2_;
    let _e145 = w12_;
    let _e148 = (*size);
    t12_ = ((_e143 + (_e144 / _e145)) / _e148);
    let _e151 = t12_[0u];
    let _e153 = t0_[1u];
    let _e155 = textureSample(historyColorTexture, historyColorSampler, vec2<f32>(_e151, _e153));
    let _e158 = w12_[0u];
    let _e160 = w0_[1u];
    let _e164 = t0_[0u];
    let _e166 = t12_[1u];
    let _e168 = textureSample(historyColorTexture, historyColorSampler, vec2<f32>(_e164, _e166));
    let _e171 = w0_[0u];
    let _e173 = w12_[1u];
    let _e177 = t12_;
    let _e178 = textureSample(historyColorTexture, historyColorSampler, _e177);
    let _e181 = w12_[0u];
    let _e183 = w12_[1u];
    let _e188 = t3_[0u];
    let _e190 = t12_[1u];
    let _e192 = textureSample(historyColorTexture, historyColorSampler, vec2<f32>(_e188, _e190));
    let _e195 = w3_[0u];
    let _e197 = w12_[1u];
    let _e202 = t12_[0u];
    let _e204 = t3_[1u];
    let _e206 = textureSample(historyColorTexture, historyColorSampler, vec2<f32>(_e202, _e204));
    let _e209 = w12_[0u];
    let _e211 = w3_[1u];
    sum = (((((_e155.xyz * (_e158 * _e160)) + (_e168.xyz * (_e171 * _e173))) + (_e178.xyz * (_e181 * _e183))) + (_e192.xyz * (_e195 * _e197))) + (_e206.xyz * (_e209 * _e211)));
    let _e216 = w12_[0u];
    let _e218 = w0_[1u];
    let _e221 = w0_[0u];
    let _e223 = w12_[1u];
    let _e227 = w12_[0u];
    let _e229 = w12_[1u];
    let _e233 = w3_[0u];
    let _e235 = w12_[1u];
    let _e239 = w12_[0u];
    let _e241 = w3_[1u];
    weight = (((((_e216 * _e218) + (_e221 * _e223)) + (_e227 * _e229)) + (_e233 * _e235)) + (_e239 * _e241));
    let _e244 = sum;
    let _e245 = weight;
    return max((_e244 / vec3(_e245)), vec3<f32>(0f, 0f, 0f));
}

fn toWeighted_u0028_vf3_u003b(c_4: ptr<function, vec3<f32>>) -> vec3<f32> {
    var param_1: vec3<f32>;

    let _e67 = (*c_4);
    let _e68 = (*c_4);
    param_1 = _e68;
    let _e69 = luma_u0028_vf3_u003b((&param_1));
    let _e71 = blend_1[1u];
    return (_e67 / vec3((1f + (_e69 * _e71))));
}

fn neighbor_u0028_vi2_u003b_vi2_u003b(p: ptr<function, vec2<i32>>, size_1: ptr<function, vec2<i32>>) -> vec3<f32> {
    var param_2: vec3<f32>;
    var param_3: vec3<f32>;

    let _e69 = (*p);
    let _e70 = (*size_1);
    let _e74 = textureLoad(sceneColorTexture, clamp(_e69, vec2<i32>(0i, 0i), (_e70 - vec2(1i))), 0i);
    param_2 = max(_e74.xyz, vec3<f32>(0f, 0f, 0f));
    let _e77 = toWeighted_u0028_vf3_u003b((&param_2));
    param_3 = _e77;
    let _e78 = toYCoCg_u0028_vf3_u003b((&param_3));
    return _e78;
}

fn reconstruct_u0028_vf2_u003b_vi2_u003b(uv_1: ptr<function, vec2<f32>>, size_2: ptr<function, vec2<i32>>) -> vec4<f32> {
    var pos: vec2<f32>;
    var p_1: vec2<i32>;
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
    var m: vec4<f32>;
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
    var phi_535_: bool;
    var phi_576_: bool;
    var phi_577_: bool;
    var phi_585_: bool;
    var phi_592_: bool;
    var phi_642_: bool;

    let _e104 = (*uv_1);
    let _e105 = (*size_2);
    let _e108 = sampleOffset_1;
    pos = ((_e104 * vec2<f32>(_e105)) + _e108.xy);
    let _e111 = pos;
    p_1 = vec2<i32>(floor(_e111));
    lo = vec3<f32>(1000000000f, 1000000000f, 1000000000f);
    hi = vec3<f32>(-1000000000f, -1000000000f, -1000000000f);
    sum_1 = vec3<f32>(0f, 0f, 0f);
    weight_1 = 0f;
    motion = vec4<f32>(0f, 0f, 0f, 0f);
    nearest = 2f;
    y = -1i;
    loop {
        let _e114 = y;
        if (_e114 <= 1i) {
            x = -1i;
            loop {
                let _e116 = x;
                if (_e116 <= 1i) {
                    let _e118 = p_1;
                    let _e119 = x;
                    let _e120 = y;
                    q = (_e118 + vec2<i32>(_e119, _e120));
                    let _e123 = q;
                    let _e124 = (*size_2);
                    at = clamp(_e123, vec2<i32>(0i, 0i), (_e124 - vec2(1i)));
                    let _e128 = at;
                    param_4 = _e128;
                    let _e129 = (*size_2);
                    param_5 = _e129;
                    let _e130 = neighbor_u0028_vi2_u003b_vi2_u003b((&param_4), (&param_5));
                    c_5 = _e130;
                    let _e131 = lo;
                    let _e132 = c_5;
                    lo = min(_e131, _e132);
                    let _e134 = hi;
                    let _e135 = c_5;
                    hi = max(_e134, _e135);
                    let _e137 = q;
                    let _e141 = pos;
                    delta = ((vec2<f32>(_e137) + vec2(0.5f)) - _e141);
                    let _e143 = delta;
                    let _e144 = delta;
                    d = dot(_e143, _e144);
                    let _e146 = d;
                    t = max(0f, (1f - (_e146 / 2.25f)));
                    let _e150 = t;
                    let _e151 = t;
                    let _e153 = t;
                    w = ((_e150 * _e151) * _e153);
                    let _e155 = c_5;
                    let _e156 = w;
                    let _e158 = sum_1;
                    sum_1 = (_e158 + (_e155 * _e156));
                    let _e160 = w;
                    let _e161 = weight_1;
                    weight_1 = (_e161 + _e160);
                    let _e163 = at;
                    let _e164 = textureLoad(motionVectorsTexture, _e163, 0i);
                    m = _e164;
                    let _e166 = m[3u];
                    let _e167 = (_e166 > 0f);
                    phi_535_ = _e167;
                    if _e167 {
                        let _e169 = m[2u];
                        let _e170 = nearest;
                        phi_535_ = (_e169 < _e170);
                    }
                    let _e173 = phi_535_;
                    if _e173 {
                        let _e174 = m;
                        motion = _e174;
                        let _e176 = m[2u];
                        nearest = _e176;
                    }
                    continue;
                } else {
                    break;
                }
                continuing {
                    let _e177 = x;
                    x = (_e177 + 1i);
                }
            }
            continue;
        } else {
            break;
        }
        continuing {
            let _e179 = y;
            y = (_e179 + 1i);
        }
    }
    let _e181 = sum_1;
    let _e182 = weight_1;
    let _e186 = lo;
    let _e187 = hi;
    now = clamp((_e181 / vec3(max(_e182, 0.0001f))), _e186, _e187);
    let _e189 = (*uv_1);
    let _e190 = motion;
    prev = (_e189 - (_e190.xy * vec2<f32>(0.5f, -0.5f)));
    let _e195 = blend_1[2u];
    let _e196 = (_e195 < 0.5f);
    phi_577_ = _e196;
    if _e196 {
        let _e198 = motion[3u];
        let _e199 = (_e198 == 0f);
        phi_576_ = _e199;
        if !(_e199) {
            let _e202 = motion[3u];
            phi_576_ = (_e202 >= 0.75f);
        }
        let _e205 = phi_576_;
        phi_577_ = _e205;
    }
    let _e207 = phi_577_;
    phi_585_ = _e207;
    if _e207 {
        let _e208 = prev;
        phi_585_ = all((_e208 >= vec2<f32>(0f, 0f)));
    }
    let _e212 = phi_585_;
    phi_592_ = _e212;
    if _e212 {
        let _e213 = prev;
        phi_592_ = all((_e213 < vec2<f32>(1f, 1f)));
    }
    let _e217 = phi_592_;
    if _e217 {
        let _e218 = prev;
        let _e219 = (*size_2);
        let _e223 = textureLoad(previousMotionTexture, vec2<i32>((_e218 * vec2<f32>(_e219))), 0i);
        old = _e223;
        let _e224 = motion;
        let _e226 = old;
        let _e229 = (*size_2);
        mismatch = length((((_e224.xy - _e226.xy) * vec2<f32>(_e229)) * 0.5f));
        let _e234 = mismatch;
        trust = (1f - smoothstep(0.5f, 3f, _e234));
        let _e238 = old[3u];
        let _e241 = motion[3u];
        let _e243 = ((_e238 > 0f) != (_e241 > 0f));
        phi_642_ = _e243;
        if !(_e243) {
            let _e246 = old[2u];
            let _e248 = motion[2u];
            phi_642_ = (abs((_e246 - _e248)) > 0.01f);
        }
        let _e253 = phi_642_;
        if _e253 {
            trust = 0f;
        }
        let _e254 = textureDimensions(historyColorTexture, 0i);
        let _e257 = prev;
        param_6 = _e257;
        param_7 = vec2<f32>(vec2<i32>(_e254));
        let _e258 = history_u0028_vf2_u003b_vf2_u003b((&param_6), (&param_7));
        param_8 = _e258;
        let _e259 = toWeighted_u0028_vf3_u003b((&param_8));
        param_9 = _e259;
        let _e260 = toYCoCg_u0028_vf3_u003b((&param_9));
        past = _e260;
        let _e261 = past;
        let _e262 = lo;
        let _e263 = hi;
        clipped = clamp(_e261, _e262, _e263);
        let _e265 = pos;
        phase = (fract(_e265) - vec2(0.5f));
        let _e270 = blend_1[0u];
        let _e272 = phase;
        let _e273 = phase;
        fresh = ((1f - _e270) * mix(1.4f, 0.65f, smoothstep(0f, 0.38f, dot(_e272, _e273))));
        let _e279 = past[0u];
        let _e281 = clipped[0u];
        reactive = smoothstep(0.04f, 0.2f, abs((_e279 - _e281)));
        let _e285 = now;
        let _e286 = clipped;
        let _e288 = blend_1[0u];
        let _e290 = fresh;
        let _e294 = trust;
        let _e296 = reactive;
        now = mix(_e285, _e286, vec3(((min((_e288 * 1.05f), clamp((1f - _e290), 0f, 0.97f)) * _e294) * (1f - _e296))));
    }
    let _e301 = p_1;
    let _e302 = (*size_2);
    let _e306 = textureLoad(sceneColorTexture, clamp(_e301, vec2<i32>(0i, 0i), (_e302 - vec2(1i))), 0i);
    alpha = _e306.w;
    let _e308 = now;
    param_10 = _e308;
    let _e309 = fromYCoCg_u0028_vf3_u003b((&param_10));
    param_11 = _e309;
    let _e310 = fromWeighted_u0028_vf3_u003b((&param_11));
    let _e311 = max(_e310, vec3<f32>(0f, 0f, 0f));
    let _e312 = alpha;
    return vec4<f32>(_e311.x, _e311.y, _e311.z, _e312);
}

fn main_1() {
    var size_3: vec2<i32>;
    var param_12: vec2<f32>;
    var param_13: vec2<i32>;
    var p_2: vec2<i32>;
    var current: vec4<f32>;
    var m1_: vec3<f32>;
    var m2_: vec3<f32>;
    var low_1: vec3<f32>;
    var high_1: vec3<f32>;
    var pixels: vec2<f32>;
    var moving: f32;
    var nearest_1: f32;
    var closest: vec2<i32>;
    var y_1: i32;
    var x_1: i32;
    var q_1: vec2<i32>;
    var c_6: vec3<f32>;
    var param_14: vec2<i32>;
    var param_15: vec2<i32>;
    var m_1: vec4<f32>;
    var motion_1: vec4<f32>;
    var uv_2: vec2<f32>;
    var previous: vec2<f32>;
    var now_1: vec3<f32>;
    var param_16: vec3<f32>;
    var mean: vec3<f32>;
    var deviation: vec3<f32>;
    var raw: vec3<f32>;
    var param_17: vec2<f32>;
    var param_18: vec2<f32>;
    var param_19: vec3<f32>;
    var param_20: vec3<f32>;
    var past_1: vec3<f32>;
    var param_21: vec3<f32>;
    var param_22: vec3<f32>;
    var param_23: vec3<f32>;
    var origin: vec2<i32>;
    var y_2: i32;
    var x_2: i32;
    var m_2: vec4<f32>;
    var ring: i32;
    var radius: f32;
    var k: i32;
    var angle: f32;
    var offset_1: vec2<i32>;
    var m_3: vec4<f32>;
    var n: vec4<f32>;
    var result: vec3<f32>;
    var param_24: vec3<f32>;
    var param_25: vec3<f32>;
    var param_26: vec3<f32>;
    var phi_859_: bool;
    var phi_874_: bool;
    var phi_927_: bool;
    var phi_934_: bool;
    var phi_941_: bool;
    var phi_1002_: bool;
    var phi_1060_: bool;
    var phi_1152_: bool;
    var phi_1168_: bool;

    let _e116 = textureDimensions(sceneColorTexture, 0i);
    size_3 = vec2<i32>(_e116);
    let _e119 = blend_1[3u];
    if (_e119 > 0.5f) {
        let _e121 = texCoord_1;
        param_12 = _e121;
        let _e122 = size_3;
        param_13 = _e122;
        let _e123 = reconstruct_u0028_vf2_u003b_vi2_u003b((&param_12), (&param_13));
        pixel = _e123;
        return;
    }
    let _e124 = gl_FragCoord_1;
    p_2 = vec2<i32>(_e124.xy);
    let _e127 = p_2;
    let _e128 = textureLoad(sceneColorTexture, _e127, 0i);
    current = _e128;
    let _e130 = blend_1[2u];
    if (_e130 > 0.5f) {
        let _e132 = current;
        pixel = _e132;
        return;
    }
    m1_ = vec3<f32>(0f, 0f, 0f);
    m2_ = vec3<f32>(0f, 0f, 0f);
    low_1 = vec3<f32>(1000000000f, 1000000000f, 1000000000f);
    high_1 = vec3<f32>(-1000000000f, -1000000000f, -1000000000f);
    let _e133 = size_3;
    pixels = (vec2<f32>(_e133) * 0.5f);
    moving = 0f;
    nearest_1 = 2f;
    let _e136 = p_2;
    closest = _e136;
    y_1 = -1i;
    loop {
        let _e137 = y_1;
        if (_e137 <= 1i) {
            x_1 = -1i;
            loop {
                let _e139 = x_1;
                if (_e139 <= 1i) {
                    let _e141 = p_2;
                    let _e142 = x_1;
                    let _e143 = y_1;
                    q_1 = (_e141 + vec2<i32>(_e142, _e143));
                    let _e146 = q_1;
                    param_14 = _e146;
                    let _e147 = size_3;
                    param_15 = _e147;
                    let _e148 = neighbor_u0028_vi2_u003b_vi2_u003b((&param_14), (&param_15));
                    c_6 = _e148;
                    let _e149 = c_6;
                    let _e150 = m1_;
                    m1_ = (_e150 + _e149);
                    let _e152 = c_6;
                    let _e153 = c_6;
                    let _e155 = m2_;
                    m2_ = (_e155 + (_e152 * _e153));
                    let _e157 = low_1;
                    let _e158 = c_6;
                    low_1 = min(_e157, _e158);
                    let _e160 = high_1;
                    let _e161 = c_6;
                    high_1 = max(_e160, _e161);
                    let _e163 = q_1;
                    let _e164 = size_3;
                    let _e168 = textureLoad(motionVectorsTexture, clamp(_e163, vec2<i32>(0i, 0i), (_e164 - vec2(1i))), 0i);
                    m_1 = _e168;
                    let _e169 = moving;
                    let _e170 = m_1;
                    let _e172 = pixels;
                    let _e176 = m_1[3u];
                    let _e180 = m_1[3u];
                    let _e181 = (_e180 > 0f);
                    phi_859_ = _e181;
                    if _e181 {
                        let _e183 = m_1[3u];
                        phi_859_ = (_e183 < 0.75f);
                    }
                    let _e186 = phi_859_;
                    moving = max(_e169, ((length((_e170.xy * _e172)) * step(0.75f, _e176)) + (select(0f, 1f, _e186) * 4f)));
                    let _e192 = m_1[3u];
                    let _e193 = (_e192 > 0f);
                    phi_874_ = _e193;
                    if _e193 {
                        let _e195 = m_1[2u];
                        let _e196 = nearest_1;
                        phi_874_ = (_e195 < _e196);
                    }
                    let _e199 = phi_874_;
                    if _e199 {
                        let _e201 = m_1[2u];
                        nearest_1 = _e201;
                        let _e202 = q_1;
                        let _e203 = size_3;
                        closest = clamp(_e202, vec2<i32>(0i, 0i), (_e203 - vec2(1i)));
                    }
                    continue;
                } else {
                    break;
                }
                continuing {
                    let _e207 = x_1;
                    x_1 = (_e207 + 1i);
                }
            }
            continue;
        } else {
            break;
        }
        continuing {
            let _e209 = y_1;
            y_1 = (_e209 + 1i);
        }
    }
    let _e211 = closest;
    let _e212 = textureLoad(motionVectorsTexture, _e211, 0i);
    motion_1 = _e212;
    let _e213 = p_2;
    let _e217 = size_3;
    uv_2 = ((vec2<f32>(_e213) + vec2(0.5f)) / vec2<f32>(_e217));
    let _e220 = uv_2;
    let _e221 = motion_1;
    let _e225 = motion_1[3u];
    previous = (_e220 - ((_e221.xy * vec2<f32>(0.5f, -0.5f)) * step(0.75f, _e225)));
    let _e229 = current;
    param_16 = max(_e229.xyz, vec3<f32>(0f, 0f, 0f));
    let _e232 = toWeighted_u0028_vf3_u003b((&param_16));
    now_1 = _e232;
    let _e234 = motion_1[3u];
    let _e235 = (_e234 > 0f);
    phi_927_ = _e235;
    if _e235 {
        let _e237 = motion_1[3u];
        phi_927_ = (_e237 < 0.75f);
    }
    let _e240 = phi_927_;
    phi_934_ = _e240;
    if !(_e240) {
        let _e242 = previous;
        phi_934_ = any((_e242 < vec2<f32>(0f, 0f)));
    }
    let _e246 = phi_934_;
    phi_941_ = _e246;
    if !(_e246) {
        let _e248 = previous;
        phi_941_ = any((_e248 > vec2<f32>(1f, 1f)));
    }
    let _e252 = phi_941_;
    if _e252 {
        let _e253 = current;
        pixel = _e253;
        return;
    }
    let _e254 = m1_;
    mean = (_e254 / vec3(9f));
    let _e257 = m2_;
    let _e260 = mean;
    let _e261 = mean;
    deviation = sqrt(max(((_e257 / vec3(9f)) - (_e260 * _e261)), vec3<f32>(0f, 0f, 0f)));
    let _e266 = low_1;
    let _e267 = mean;
    let _e268 = deviation;
    low_1 = max(_e266, (_e267 - (_e268 * 1.25f)));
    let _e272 = high_1;
    let _e273 = mean;
    let _e274 = deviation;
    high_1 = min(_e272, (_e273 + (_e274 * 1.25f)));
    let _e278 = size_3;
    let _e280 = previous;
    param_17 = _e280;
    param_18 = vec2<f32>(_e278);
    let _e281 = history_u0028_vf2_u003b_vf2_u003b((&param_17), (&param_18));
    param_19 = _e281;
    let _e282 = toWeighted_u0028_vf3_u003b((&param_19));
    param_20 = _e282;
    let _e283 = toYCoCg_u0028_vf3_u003b((&param_20));
    raw = _e283;
    let _e284 = raw;
    param_21 = _e284;
    let _e285 = low_1;
    param_22 = _e285;
    let _e286 = high_1;
    param_23 = _e286;
    let _e287 = clipToBox_u0028_vf3_u003b_vf3_u003b_vf3_u003b((&param_21), (&param_22), (&param_23));
    past_1 = _e287;
    let _e288 = moving;
    let _e289 = (_e288 < 0.25f);
    phi_1002_ = _e289;
    if _e289 {
        let _e290 = raw;
        let _e291 = past_1;
        phi_1002_ = any((_e290 != _e291));
    }
    let _e295 = phi_1002_;
    if _e295 {
        let _e296 = previous;
        let _e297 = size_3;
        origin = vec2<i32>((_e296 * vec2<f32>(_e297)));
        y_2 = -1i;
        loop {
            let _e301 = y_2;
            if (_e301 <= 1i) {
                x_2 = -1i;
                loop {
                    let _e303 = x_2;
                    if (_e303 <= 1i) {
                        let _e305 = origin;
                        let _e306 = x_2;
                        let _e307 = y_2;
                        let _e310 = size_3;
                        let _e314 = textureLoad(previousMotionTexture, clamp((_e305 + vec2<i32>(_e306, _e307)), vec2<i32>(0i, 0i), (_e310 - vec2(1i))), 0i);
                        m_2 = _e314;
                        let _e315 = moving;
                        let _e316 = m_2;
                        let _e318 = pixels;
                        let _e322 = m_2[3u];
                        let _e326 = m_2[3u];
                        let _e327 = (_e326 > 0f);
                        phi_1060_ = _e327;
                        if _e327 {
                            let _e329 = m_2[3u];
                            phi_1060_ = (_e329 < 0.75f);
                        }
                        let _e332 = phi_1060_;
                        moving = max(_e315, ((length((_e316.xy * _e318)) * step(0.75f, _e322)) + (select(0f, 1f, _e332) * 4f)));
                        continue;
                    } else {
                        break;
                    }
                    continuing {
                        let _e337 = x_2;
                        x_2 = (_e337 + 1i);
                    }
                }
                continue;
            } else {
                break;
            }
            continuing {
                let _e339 = y_2;
                y_2 = (_e339 + 1i);
            }
        }
        ring = 0i;
        loop {
            let _e341 = ring;
            let _e343 = moving;
            if ((_e341 < 3i) && (_e343 < 0.25f)) {
                let _e346 = ring;
                radius = (3f * f32((1i << u32(_e346))));
                k = 0i;
                loop {
                    let _e351 = k;
                    let _e353 = moving;
                    if ((_e351 < 16i) && (_e353 < 0.25f)) {
                        let _e356 = k;
                        angle = (f32(_e356) * 0.3926991f);
                        let _e359 = angle;
                        let _e361 = angle;
                        let _e364 = radius;
                        offset_1 = vec2<i32>(round((vec2<f32>(cos(_e359), sin(_e361)) * _e364)));
                        let _e368 = p_2;
                        let _e369 = offset_1;
                        let _e371 = size_3;
                        let _e375 = textureLoad(motionVectorsTexture, clamp((_e368 + _e369), vec2<i32>(0i, 0i), (_e371 - vec2(1i))), 0i);
                        m_3 = _e375;
                        let _e376 = origin;
                        let _e377 = offset_1;
                        let _e379 = size_3;
                        let _e383 = textureLoad(previousMotionTexture, clamp((_e376 + _e377), vec2<i32>(0i, 0i), (_e379 - vec2(1i))), 0i);
                        n = _e383;
                        let _e385 = m_3[3u];
                        let _e386 = (_e385 > 0.75f);
                        phi_1152_ = _e386;
                        if _e386 {
                            let _e387 = m_3;
                            let _e389 = pixels;
                            let _e392 = radius;
                            phi_1152_ = (length((_e387.xy * _e389)) >= (_e392 - 2f));
                        }
                        let _e396 = phi_1152_;
                        if _e396 {
                            moving = 1f;
                        }
                        let _e398 = n[3u];
                        let _e399 = (_e398 > 0.75f);
                        phi_1168_ = _e399;
                        if _e399 {
                            let _e400 = n;
                            let _e402 = pixels;
                            let _e405 = radius;
                            phi_1168_ = (length((_e400.xy * _e402)) >= (_e405 - 2f));
                        }
                        let _e409 = phi_1168_;
                        if _e409 {
                            moving = 1f;
                        }
                        continue;
                    } else {
                        break;
                    }
                    continuing {
                        let _e410 = k;
                        k = (_e410 + 1i);
                    }
                }
                continue;
            } else {
                break;
            }
            continuing {
                let _e412 = ring;
                ring = (_e412 + 1i);
            }
        }
    }
    let _e414 = raw;
    let _e415 = past_1;
    let _e416 = moving;
    past_1 = mix(_e414, _e415, vec3(mix(0.5f, 1f, clamp((_e416 / 0.25f), 0f, 1f))));
    let _e422 = now_1;
    param_24 = _e422;
    let _e423 = toYCoCg_u0028_vf3_u003b((&param_24));
    let _e424 = past_1;
    let _e426 = blend_1[0u];
    result = mix(_e423, _e424, vec3(_e426));
    let _e429 = result;
    param_25 = _e429;
    let _e430 = fromYCoCg_u0028_vf3_u003b((&param_25));
    param_26 = _e430;
    let _e431 = fromWeighted_u0028_vf3_u003b((&param_26));
    let _e432 = max(_e431, vec3<f32>(0f, 0f, 0f));
    let _e434 = current[3u];
    pixel = vec4<f32>(_e432.x, _e432.y, _e432.z, _e434);
    return;
}

@fragment
fn main(@location(0) @interpolate(flat) blend: vec4<f32>, @location(2) @interpolate(flat) sampleOffset: vec4<f32>, @location(1) texCoord: vec2<f32>, @builtin(position) gl_FragCoord: vec4<f32>) -> @location(0) vec4<f32> {
    blend_1 = blend;
    sampleOffset_1 = sampleOffset;
    texCoord_1 = texCoord;
    gl_FragCoord_1 = gl_FragCoord;
    main_1();
    let _e9 = pixel;
    return _e9;
}
