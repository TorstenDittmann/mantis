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
    let _e67 = (*c);
    return dot(_e67, vec3<f32>(0.2126f, 0.7152f, 0.0722f));
}

fn fromWeighted_u0028_vf3_u003b(c_1: ptr<function, vec3<f32>>) -> vec3<f32> {
    var param: vec3<f32>;

    let _e68 = (*c_1);
    let _e69 = (*c_1);
    param = _e69;
    let _e70 = luma_u0028_vf3_u003b((&param));
    let _e72 = blend_1[1u];
    return (_e68 / vec3(max((1f - (_e70 * _e72)), 0.0001f)));
}

fn fromYCoCg_u0028_vf3_u003b(c_2: ptr<function, vec3<f32>>) -> vec3<f32> {
    let _e68 = (*c_2)[0u];
    let _e70 = (*c_2)[1u];
    let _e73 = (*c_2)[2u];
    let _e76 = (*c_2)[0u];
    let _e78 = (*c_2)[2u];
    let _e81 = (*c_2)[0u];
    let _e83 = (*c_2)[1u];
    let _e86 = (*c_2)[2u];
    return vec3<f32>(((_e68 + _e70) - _e73), (_e76 + _e78), ((_e81 - _e83) - _e86));
}

fn clipToBox_u0028_vf3_u003b_vf3_u003b_vf3_u003b(value: ptr<function, vec3<f32>>, low: ptr<function, vec3<f32>>, high: ptr<function, vec3<f32>>) -> vec3<f32> {
    var center: vec3<f32>;
    var extent: vec3<f32>;
    var offset: vec3<f32>;
    var units: vec3<f32>;
    var largest: f32;
    var local: vec3<f32>;

    let _e75 = (*high);
    let _e76 = (*low);
    center = ((_e75 + _e76) * 0.5f);
    let _e79 = (*high);
    let _e80 = (*low);
    extent = (((_e79 - _e80) * 0.5f) + vec3(0.00001f));
    let _e85 = (*value);
    let _e86 = center;
    offset = (_e85 - _e86);
    let _e88 = offset;
    let _e89 = extent;
    units = abs((_e88 / _e89));
    let _e93 = units[0u];
    let _e95 = units[1u];
    let _e97 = units[2u];
    largest = max(_e93, max(_e95, _e97));
    let _e100 = largest;
    if (_e100 > 1f) {
        let _e102 = center;
        let _e103 = offset;
        let _e104 = largest;
        local = (_e102 + (_e103 / vec3(_e104)));
    } else {
        let _e108 = (*value);
        local = _e108;
    }
    let _e109 = local;
    return _e109;
}

fn toYCoCg_u0028_vf3_u003b(c_3: ptr<function, vec3<f32>>) -> vec3<f32> {
    let _e67 = (*c_3);
    let _e69 = (*c_3);
    let _e71 = (*c_3);
    return vec3<f32>(dot(_e67, vec3<f32>(0.25f, 0.5f, 0.25f)), dot(_e69, vec3<f32>(0.5f, 0f, -0.5f)), dot(_e71, vec3<f32>(-0.25f, 0.5f, -0.25f)));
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

    let _e81 = (*uv);
    let _e82 = (*size);
    position = (_e81 * _e82);
    let _e84 = position;
    center_1 = (floor((_e84 - vec2(0.5f))) + vec2(0.5f));
    let _e90 = position;
    let _e91 = center_1;
    f = (_e90 - _e91);
    let _e93 = f;
    let _e94 = f;
    let _e95 = f;
    w0_ = (_e93 * (vec2(-0.5f) + (_e94 * (vec2(1f) - (_e95 * 0.5f)))));
    let _e103 = f;
    let _e104 = f;
    let _e106 = f;
    w1_ = (vec2(1f) + ((_e103 * _e104) * (vec2(-2.5f) + (_e106 * 1.5f))));
    let _e113 = f;
    let _e114 = f;
    let _e115 = f;
    w2_ = (_e113 * (vec2(0.5f) + (_e114 * (vec2(2f) - (_e115 * 1.5f)))));
    let _e123 = f;
    let _e124 = f;
    let _e126 = f;
    w3_ = ((_e123 * _e124) * (vec2(-0.5f) + (_e126 * 0.5f)));
    let _e131 = w1_;
    let _e132 = w2_;
    w12_ = (_e131 + _e132);
    let _e134 = center_1;
    let _e137 = (*size);
    t0_ = ((_e134 - vec2(1f)) / _e137);
    let _e139 = center_1;
    let _e142 = (*size);
    t3_ = ((_e139 + vec2(2f)) / _e142);
    let _e144 = center_1;
    let _e145 = w2_;
    let _e146 = w12_;
    let _e149 = (*size);
    t12_ = ((_e144 + (_e145 / _e146)) / _e149);
    let _e152 = t12_[0u];
    let _e154 = t0_[1u];
    let _e156 = textureSample(historyColorTexture, historyColorSampler, vec2<f32>(_e152, _e154));
    let _e159 = w12_[0u];
    let _e161 = w0_[1u];
    let _e165 = t0_[0u];
    let _e167 = t12_[1u];
    let _e169 = textureSample(historyColorTexture, historyColorSampler, vec2<f32>(_e165, _e167));
    let _e172 = w0_[0u];
    let _e174 = w12_[1u];
    let _e178 = t12_;
    let _e179 = textureSample(historyColorTexture, historyColorSampler, _e178);
    let _e182 = w12_[0u];
    let _e184 = w12_[1u];
    let _e189 = t3_[0u];
    let _e191 = t12_[1u];
    let _e193 = textureSample(historyColorTexture, historyColorSampler, vec2<f32>(_e189, _e191));
    let _e196 = w3_[0u];
    let _e198 = w12_[1u];
    let _e203 = t12_[0u];
    let _e205 = t3_[1u];
    let _e207 = textureSample(historyColorTexture, historyColorSampler, vec2<f32>(_e203, _e205));
    let _e210 = w12_[0u];
    let _e212 = w3_[1u];
    sum = (((((_e156.xyz * (_e159 * _e161)) + (_e169.xyz * (_e172 * _e174))) + (_e179.xyz * (_e182 * _e184))) + (_e193.xyz * (_e196 * _e198))) + (_e207.xyz * (_e210 * _e212)));
    let _e217 = w12_[0u];
    let _e219 = w0_[1u];
    let _e222 = w0_[0u];
    let _e224 = w12_[1u];
    let _e228 = w12_[0u];
    let _e230 = w12_[1u];
    let _e234 = w3_[0u];
    let _e236 = w12_[1u];
    let _e240 = w12_[0u];
    let _e242 = w3_[1u];
    weight = (((((_e217 * _e219) + (_e222 * _e224)) + (_e228 * _e230)) + (_e234 * _e236)) + (_e240 * _e242));
    let _e245 = sum;
    let _e246 = weight;
    return max((_e245 / vec3(_e246)), vec3<f32>(0f, 0f, 0f));
}

fn toWeighted_u0028_vf3_u003b(c_4: ptr<function, vec3<f32>>) -> vec3<f32> {
    var param_1: vec3<f32>;

    let _e68 = (*c_4);
    let _e69 = (*c_4);
    param_1 = _e69;
    let _e70 = luma_u0028_vf3_u003b((&param_1));
    let _e72 = blend_1[1u];
    return (_e68 / vec3((1f + (_e70 * _e72))));
}

fn neighbor_u0028_vi2_u003b_vi2_u003b(p: ptr<function, vec2<i32>>, size_1: ptr<function, vec2<i32>>) -> vec3<f32> {
    var param_2: vec3<f32>;
    var param_3: vec3<f32>;

    let _e70 = (*p);
    let _e71 = (*size_1);
    let _e75 = textureLoad(sceneColorTexture, clamp(_e70, vec2<i32>(0i, 0i), (_e71 - vec2(1i))), 0i);
    param_2 = max(_e75.xyz, vec3<f32>(0f, 0f, 0f));
    let _e78 = toWeighted_u0028_vf3_u003b((&param_2));
    param_3 = _e78;
    let _e79 = toYCoCg_u0028_vf3_u003b((&param_3));
    return _e79;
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
    var phi_536_: bool;
    var phi_577_: bool;
    var phi_578_: bool;
    var phi_586_: bool;
    var phi_593_: bool;
    var phi_643_: bool;

    let _e105 = (*uv_1);
    let _e106 = (*size_2);
    let _e109 = sampleOffset_1;
    pos = ((_e105 * vec2<f32>(_e106)) + _e109.xy);
    let _e112 = pos;
    p_1 = vec2<i32>(floor(_e112));
    lo = vec3<f32>(1000000000f, 1000000000f, 1000000000f);
    hi = vec3<f32>(-1000000000f, -1000000000f, -1000000000f);
    sum_1 = vec3<f32>(0f, 0f, 0f);
    weight_1 = 0f;
    motion = vec4<f32>(0f, 0f, 0f, 0f);
    nearest = -1f;
    y = -1i;
    loop {
        let _e115 = y;
        if (_e115 <= 1i) {
            x = -1i;
            loop {
                let _e117 = x;
                if (_e117 <= 1i) {
                    let _e119 = p_1;
                    let _e120 = x;
                    let _e121 = y;
                    q = (_e119 + vec2<i32>(_e120, _e121));
                    let _e124 = q;
                    let _e125 = (*size_2);
                    at = clamp(_e124, vec2<i32>(0i, 0i), (_e125 - vec2(1i)));
                    let _e129 = at;
                    param_4 = _e129;
                    let _e130 = (*size_2);
                    param_5 = _e130;
                    let _e131 = neighbor_u0028_vi2_u003b_vi2_u003b((&param_4), (&param_5));
                    c_5 = _e131;
                    let _e132 = lo;
                    let _e133 = c_5;
                    lo = min(_e132, _e133);
                    let _e135 = hi;
                    let _e136 = c_5;
                    hi = max(_e135, _e136);
                    let _e138 = q;
                    let _e142 = pos;
                    delta = ((vec2<f32>(_e138) + vec2(0.5f)) - _e142);
                    let _e144 = delta;
                    let _e145 = delta;
                    d = dot(_e144, _e145);
                    let _e147 = d;
                    t = max(0f, (1f - (_e147 / 2.25f)));
                    let _e151 = t;
                    let _e152 = t;
                    let _e154 = t;
                    w = ((_e151 * _e152) * _e154);
                    let _e156 = c_5;
                    let _e157 = w;
                    let _e159 = sum_1;
                    sum_1 = (_e159 + (_e156 * _e157));
                    let _e161 = w;
                    let _e162 = weight_1;
                    weight_1 = (_e162 + _e161);
                    let _e164 = at;
                    let _e165 = textureLoad(motionVectorsTexture, _e164, 0i);
                    m = _e165;
                    let _e167 = m[3u];
                    let _e168 = (_e167 > 0f);
                    phi_536_ = _e168;
                    if _e168 {
                        let _e170 = m[2u];
                        let _e171 = nearest;
                        phi_536_ = (_e170 > _e171);
                    }
                    let _e174 = phi_536_;
                    if _e174 {
                        let _e175 = m;
                        motion = _e175;
                        let _e177 = m[2u];
                        nearest = _e177;
                    }
                    continue;
                } else {
                    break;
                }
                continuing {
                    let _e178 = x;
                    x = (_e178 + 1i);
                }
            }
            continue;
        } else {
            break;
        }
        continuing {
            let _e180 = y;
            y = (_e180 + 1i);
        }
    }
    let _e182 = sum_1;
    let _e183 = weight_1;
    let _e187 = lo;
    let _e188 = hi;
    now = clamp((_e182 / vec3(max(_e183, 0.0001f))), _e187, _e188);
    let _e190 = (*uv_1);
    let _e191 = motion;
    prev = (_e190 - (_e191.xy * vec2<f32>(0.5f, -0.5f)));
    let _e196 = blend_1[2u];
    let _e197 = (_e196 < 0.5f);
    phi_578_ = _e197;
    if _e197 {
        let _e199 = motion[3u];
        let _e200 = (_e199 == 0f);
        phi_577_ = _e200;
        if !(_e200) {
            let _e203 = motion[3u];
            phi_577_ = (_e203 >= 0.75f);
        }
        let _e206 = phi_577_;
        phi_578_ = _e206;
    }
    let _e208 = phi_578_;
    phi_586_ = _e208;
    if _e208 {
        let _e209 = prev;
        phi_586_ = all((_e209 >= vec2<f32>(0f, 0f)));
    }
    let _e213 = phi_586_;
    phi_593_ = _e213;
    if _e213 {
        let _e214 = prev;
        phi_593_ = all((_e214 < vec2<f32>(1f, 1f)));
    }
    let _e218 = phi_593_;
    if _e218 {
        let _e219 = prev;
        let _e220 = (*size_2);
        let _e224 = textureLoad(previousMotionTexture, vec2<i32>((_e219 * vec2<f32>(_e220))), 0i);
        old = _e224;
        let _e225 = motion;
        let _e227 = old;
        let _e230 = (*size_2);
        mismatch = length((((_e225.xy - _e227.xy) * vec2<f32>(_e230)) * 0.5f));
        let _e235 = mismatch;
        trust = (1f - smoothstep(0.5f, 3f, _e235));
        let _e239 = old[3u];
        let _e242 = motion[3u];
        let _e244 = ((_e239 > 0f) != (_e242 > 0f));
        phi_643_ = _e244;
        if !(_e244) {
            let _e247 = old[2u];
            let _e249 = motion[2u];
            phi_643_ = (abs((_e247 - _e249)) > 0.01f);
        }
        let _e254 = phi_643_;
        if _e254 {
            trust = 0f;
        }
        let _e255 = textureDimensions(historyColorTexture, 0i);
        let _e258 = prev;
        param_6 = _e258;
        param_7 = vec2<f32>(vec2<i32>(_e255));
        let _e259 = history_u0028_vf2_u003b_vf2_u003b((&param_6), (&param_7));
        param_8 = _e259;
        let _e260 = toWeighted_u0028_vf3_u003b((&param_8));
        param_9 = _e260;
        let _e261 = toYCoCg_u0028_vf3_u003b((&param_9));
        past = _e261;
        let _e262 = past;
        let _e263 = lo;
        let _e264 = hi;
        clipped = clamp(_e262, _e263, _e264);
        let _e266 = pos;
        phase = (fract(_e266) - vec2(0.5f));
        let _e271 = blend_1[0u];
        let _e273 = phase;
        let _e274 = phase;
        fresh = ((1f - _e271) * mix(1.4f, 0.65f, smoothstep(0f, 0.38f, dot(_e273, _e274))));
        let _e280 = past[0u];
        let _e282 = clipped[0u];
        reactive = smoothstep(0.04f, 0.2f, abs((_e280 - _e282)));
        let _e286 = now;
        let _e287 = clipped;
        let _e289 = blend_1[0u];
        let _e291 = fresh;
        let _e295 = trust;
        let _e297 = reactive;
        now = mix(_e286, _e287, vec3(((min((_e289 * 1.05f), clamp((1f - _e291), 0f, 0.97f)) * _e295) * (1f - _e297))));
    }
    let _e302 = p_1;
    let _e303 = (*size_2);
    let _e307 = textureLoad(sceneColorTexture, clamp(_e302, vec2<i32>(0i, 0i), (_e303 - vec2(1i))), 0i);
    alpha = _e307.w;
    let _e309 = now;
    param_10 = _e309;
    let _e310 = fromYCoCg_u0028_vf3_u003b((&param_10));
    param_11 = _e310;
    let _e311 = fromWeighted_u0028_vf3_u003b((&param_11));
    let _e312 = max(_e311, vec3<f32>(0f, 0f, 0f));
    let _e313 = alpha;
    return vec4<f32>(_e312.x, _e312.y, _e312.z, _e313);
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
    var phi_860_: bool;
    var phi_875_: bool;
    var phi_928_: bool;
    var phi_935_: bool;
    var phi_942_: bool;
    var phi_1003_: bool;
    var phi_1061_: bool;
    var phi_1153_: bool;
    var phi_1169_: bool;

    let _e117 = textureDimensions(sceneColorTexture, 0i);
    size_3 = vec2<i32>(_e117);
    let _e120 = blend_1[3u];
    if (_e120 > 0.5f) {
        let _e122 = texCoord_1;
        param_12 = _e122;
        let _e123 = size_3;
        param_13 = _e123;
        let _e124 = reconstruct_u0028_vf2_u003b_vi2_u003b((&param_12), (&param_13));
        pixel = _e124;
        return;
    }
    let _e125 = gl_FragCoord_1;
    p_2 = vec2<i32>(_e125.xy);
    let _e128 = p_2;
    let _e129 = textureLoad(sceneColorTexture, _e128, 0i);
    current = _e129;
    let _e131 = blend_1[2u];
    if (_e131 > 0.5f) {
        let _e133 = current;
        pixel = _e133;
        return;
    }
    m1_ = vec3<f32>(0f, 0f, 0f);
    m2_ = vec3<f32>(0f, 0f, 0f);
    low_1 = vec3<f32>(1000000000f, 1000000000f, 1000000000f);
    high_1 = vec3<f32>(-1000000000f, -1000000000f, -1000000000f);
    let _e134 = size_3;
    pixels = (vec2<f32>(_e134) * 0.5f);
    moving = 0f;
    nearest_1 = -1f;
    let _e137 = p_2;
    closest = _e137;
    y_1 = -1i;
    loop {
        let _e138 = y_1;
        if (_e138 <= 1i) {
            x_1 = -1i;
            loop {
                let _e140 = x_1;
                if (_e140 <= 1i) {
                    let _e142 = p_2;
                    let _e143 = x_1;
                    let _e144 = y_1;
                    q_1 = (_e142 + vec2<i32>(_e143, _e144));
                    let _e147 = q_1;
                    param_14 = _e147;
                    let _e148 = size_3;
                    param_15 = _e148;
                    let _e149 = neighbor_u0028_vi2_u003b_vi2_u003b((&param_14), (&param_15));
                    c_6 = _e149;
                    let _e150 = c_6;
                    let _e151 = m1_;
                    m1_ = (_e151 + _e150);
                    let _e153 = c_6;
                    let _e154 = c_6;
                    let _e156 = m2_;
                    m2_ = (_e156 + (_e153 * _e154));
                    let _e158 = low_1;
                    let _e159 = c_6;
                    low_1 = min(_e158, _e159);
                    let _e161 = high_1;
                    let _e162 = c_6;
                    high_1 = max(_e161, _e162);
                    let _e164 = q_1;
                    let _e165 = size_3;
                    let _e169 = textureLoad(motionVectorsTexture, clamp(_e164, vec2<i32>(0i, 0i), (_e165 - vec2(1i))), 0i);
                    m_1 = _e169;
                    let _e170 = moving;
                    let _e171 = m_1;
                    let _e173 = pixels;
                    let _e177 = m_1[3u];
                    let _e181 = m_1[3u];
                    let _e182 = (_e181 > 0f);
                    phi_860_ = _e182;
                    if _e182 {
                        let _e184 = m_1[3u];
                        phi_860_ = (_e184 < 0.75f);
                    }
                    let _e187 = phi_860_;
                    moving = max(_e170, ((length((_e171.xy * _e173)) * step(0.75f, _e177)) + (select(0f, 1f, _e187) * 4f)));
                    let _e193 = m_1[3u];
                    let _e194 = (_e193 > 0f);
                    phi_875_ = _e194;
                    if _e194 {
                        let _e196 = m_1[2u];
                        let _e197 = nearest_1;
                        phi_875_ = (_e196 > _e197);
                    }
                    let _e200 = phi_875_;
                    if _e200 {
                        let _e202 = m_1[2u];
                        nearest_1 = _e202;
                        let _e203 = q_1;
                        let _e204 = size_3;
                        closest = clamp(_e203, vec2<i32>(0i, 0i), (_e204 - vec2(1i)));
                    }
                    continue;
                } else {
                    break;
                }
                continuing {
                    let _e208 = x_1;
                    x_1 = (_e208 + 1i);
                }
            }
            continue;
        } else {
            break;
        }
        continuing {
            let _e210 = y_1;
            y_1 = (_e210 + 1i);
        }
    }
    let _e212 = closest;
    let _e213 = textureLoad(motionVectorsTexture, _e212, 0i);
    motion_1 = _e213;
    let _e214 = p_2;
    let _e218 = size_3;
    uv_2 = ((vec2<f32>(_e214) + vec2(0.5f)) / vec2<f32>(_e218));
    let _e221 = uv_2;
    let _e222 = motion_1;
    let _e226 = motion_1[3u];
    previous = (_e221 - ((_e222.xy * vec2<f32>(0.5f, -0.5f)) * step(0.75f, _e226)));
    let _e230 = current;
    param_16 = max(_e230.xyz, vec3<f32>(0f, 0f, 0f));
    let _e233 = toWeighted_u0028_vf3_u003b((&param_16));
    now_1 = _e233;
    let _e235 = motion_1[3u];
    let _e236 = (_e235 > 0f);
    phi_928_ = _e236;
    if _e236 {
        let _e238 = motion_1[3u];
        phi_928_ = (_e238 < 0.75f);
    }
    let _e241 = phi_928_;
    phi_935_ = _e241;
    if !(_e241) {
        let _e243 = previous;
        phi_935_ = any((_e243 < vec2<f32>(0f, 0f)));
    }
    let _e247 = phi_935_;
    phi_942_ = _e247;
    if !(_e247) {
        let _e249 = previous;
        phi_942_ = any((_e249 > vec2<f32>(1f, 1f)));
    }
    let _e253 = phi_942_;
    if _e253 {
        let _e254 = current;
        pixel = _e254;
        return;
    }
    let _e255 = m1_;
    mean = (_e255 / vec3(9f));
    let _e258 = m2_;
    let _e261 = mean;
    let _e262 = mean;
    deviation = sqrt(max(((_e258 / vec3(9f)) - (_e261 * _e262)), vec3<f32>(0f, 0f, 0f)));
    let _e267 = low_1;
    let _e268 = mean;
    let _e269 = deviation;
    low_1 = max(_e267, (_e268 - (_e269 * 1.25f)));
    let _e273 = high_1;
    let _e274 = mean;
    let _e275 = deviation;
    high_1 = min(_e273, (_e274 + (_e275 * 1.25f)));
    let _e279 = size_3;
    let _e281 = previous;
    param_17 = _e281;
    param_18 = vec2<f32>(_e279);
    let _e282 = history_u0028_vf2_u003b_vf2_u003b((&param_17), (&param_18));
    param_19 = _e282;
    let _e283 = toWeighted_u0028_vf3_u003b((&param_19));
    param_20 = _e283;
    let _e284 = toYCoCg_u0028_vf3_u003b((&param_20));
    raw = _e284;
    let _e285 = raw;
    param_21 = _e285;
    let _e286 = low_1;
    param_22 = _e286;
    let _e287 = high_1;
    param_23 = _e287;
    let _e288 = clipToBox_u0028_vf3_u003b_vf3_u003b_vf3_u003b((&param_21), (&param_22), (&param_23));
    past_1 = _e288;
    let _e289 = moving;
    let _e290 = (_e289 < 0.25f);
    phi_1003_ = _e290;
    if _e290 {
        let _e291 = raw;
        let _e292 = past_1;
        phi_1003_ = any((_e291 != _e292));
    }
    let _e296 = phi_1003_;
    if _e296 {
        let _e297 = previous;
        let _e298 = size_3;
        origin = vec2<i32>((_e297 * vec2<f32>(_e298)));
        y_2 = -1i;
        loop {
            let _e302 = y_2;
            if (_e302 <= 1i) {
                x_2 = -1i;
                loop {
                    let _e304 = x_2;
                    if (_e304 <= 1i) {
                        let _e306 = origin;
                        let _e307 = x_2;
                        let _e308 = y_2;
                        let _e311 = size_3;
                        let _e315 = textureLoad(previousMotionTexture, clamp((_e306 + vec2<i32>(_e307, _e308)), vec2<i32>(0i, 0i), (_e311 - vec2(1i))), 0i);
                        m_2 = _e315;
                        let _e316 = moving;
                        let _e317 = m_2;
                        let _e319 = pixels;
                        let _e323 = m_2[3u];
                        let _e327 = m_2[3u];
                        let _e328 = (_e327 > 0f);
                        phi_1061_ = _e328;
                        if _e328 {
                            let _e330 = m_2[3u];
                            phi_1061_ = (_e330 < 0.75f);
                        }
                        let _e333 = phi_1061_;
                        moving = max(_e316, ((length((_e317.xy * _e319)) * step(0.75f, _e323)) + (select(0f, 1f, _e333) * 4f)));
                        continue;
                    } else {
                        break;
                    }
                    continuing {
                        let _e338 = x_2;
                        x_2 = (_e338 + 1i);
                    }
                }
                continue;
            } else {
                break;
            }
            continuing {
                let _e340 = y_2;
                y_2 = (_e340 + 1i);
            }
        }
        ring = 0i;
        loop {
            let _e342 = ring;
            let _e344 = moving;
            if ((_e342 < 3i) && (_e344 < 0.25f)) {
                let _e347 = ring;
                radius = (3f * f32((1i << u32(_e347))));
                k = 0i;
                loop {
                    let _e352 = k;
                    let _e354 = moving;
                    if ((_e352 < 16i) && (_e354 < 0.25f)) {
                        let _e357 = k;
                        angle = (f32(_e357) * 0.3926991f);
                        let _e360 = angle;
                        let _e362 = angle;
                        let _e365 = radius;
                        offset_1 = vec2<i32>(round((vec2<f32>(cos(_e360), sin(_e362)) * _e365)));
                        let _e369 = p_2;
                        let _e370 = offset_1;
                        let _e372 = size_3;
                        let _e376 = textureLoad(motionVectorsTexture, clamp((_e369 + _e370), vec2<i32>(0i, 0i), (_e372 - vec2(1i))), 0i);
                        m_3 = _e376;
                        let _e377 = origin;
                        let _e378 = offset_1;
                        let _e380 = size_3;
                        let _e384 = textureLoad(previousMotionTexture, clamp((_e377 + _e378), vec2<i32>(0i, 0i), (_e380 - vec2(1i))), 0i);
                        n = _e384;
                        let _e386 = m_3[3u];
                        let _e387 = (_e386 > 0.75f);
                        phi_1153_ = _e387;
                        if _e387 {
                            let _e388 = m_3;
                            let _e390 = pixels;
                            let _e393 = radius;
                            phi_1153_ = (length((_e388.xy * _e390)) >= (_e393 - 2f));
                        }
                        let _e397 = phi_1153_;
                        if _e397 {
                            moving = 1f;
                        }
                        let _e399 = n[3u];
                        let _e400 = (_e399 > 0.75f);
                        phi_1169_ = _e400;
                        if _e400 {
                            let _e401 = n;
                            let _e403 = pixels;
                            let _e406 = radius;
                            phi_1169_ = (length((_e401.xy * _e403)) >= (_e406 - 2f));
                        }
                        let _e410 = phi_1169_;
                        if _e410 {
                            moving = 1f;
                        }
                        continue;
                    } else {
                        break;
                    }
                    continuing {
                        let _e411 = k;
                        k = (_e411 + 1i);
                    }
                }
                continue;
            } else {
                break;
            }
            continuing {
                let _e413 = ring;
                ring = (_e413 + 1i);
            }
        }
    }
    let _e415 = raw;
    let _e416 = past_1;
    let _e417 = moving;
    past_1 = mix(_e415, _e416, vec3(mix(0.5f, 1f, clamp((_e417 / 0.25f), 0f, 1f))));
    let _e423 = now_1;
    param_24 = _e423;
    let _e424 = toYCoCg_u0028_vf3_u003b((&param_24));
    let _e425 = past_1;
    let _e427 = blend_1[0u];
    result = mix(_e424, _e425, vec3(_e427));
    let _e430 = result;
    param_25 = _e430;
    let _e431 = fromYCoCg_u0028_vf3_u003b((&param_25));
    param_26 = _e431;
    let _e432 = fromWeighted_u0028_vf3_u003b((&param_26));
    let _e433 = max(_e432, vec3<f32>(0f, 0f, 0f));
    let _e435 = current[3u];
    pixel = vec4<f32>(_e433.x, _e433.y, _e433.z, _e435);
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
