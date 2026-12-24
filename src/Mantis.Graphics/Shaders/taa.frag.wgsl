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
    let _e68 = (*c);
    return dot(_e68, vec3<f32>(0.2126f, 0.7152f, 0.0722f));
}

fn fromWeighted_u0028_vf3_u003b(c_1: ptr<function, vec3<f32>>) -> vec3<f32> {
    var param: vec3<f32>;

    let _e69 = (*c_1);
    let _e70 = (*c_1);
    param = _e70;
    let _e71 = luma_u0028_vf3_u003b((&param));
    let _e73 = blend_1[1u];
    return (_e69 / vec3(max((1f - (_e71 * _e73)), 0.0001f)));
}

fn fromYCoCg_u0028_vf3_u003b(c_2: ptr<function, vec3<f32>>) -> vec3<f32> {
    let _e69 = (*c_2)[0u];
    let _e71 = (*c_2)[1u];
    let _e74 = (*c_2)[2u];
    let _e77 = (*c_2)[0u];
    let _e79 = (*c_2)[2u];
    let _e82 = (*c_2)[0u];
    let _e84 = (*c_2)[1u];
    let _e87 = (*c_2)[2u];
    return vec3<f32>(((_e69 + _e71) - _e74), (_e77 + _e79), ((_e82 - _e84) - _e87));
}

fn clipToBox_u0028_vf3_u003b_vf3_u003b_vf3_u003b(value: ptr<function, vec3<f32>>, low: ptr<function, vec3<f32>>, high: ptr<function, vec3<f32>>) -> vec3<f32> {
    var center: vec3<f32>;
    var extent: vec3<f32>;
    var offset: vec3<f32>;
    var units: vec3<f32>;
    var largest: f32;
    var local: vec3<f32>;

    let _e76 = (*high);
    let _e77 = (*low);
    center = ((_e76 + _e77) * 0.5f);
    let _e80 = (*high);
    let _e81 = (*low);
    extent = (((_e80 - _e81) * 0.5f) + vec3(0.00001f));
    let _e86 = (*value);
    let _e87 = center;
    offset = (_e86 - _e87);
    let _e89 = offset;
    let _e90 = extent;
    units = abs((_e89 / _e90));
    let _e94 = units[0u];
    let _e96 = units[1u];
    let _e98 = units[2u];
    largest = max(_e94, max(_e96, _e98));
    let _e101 = largest;
    if (_e101 > 1f) {
        let _e103 = center;
        let _e104 = offset;
        let _e105 = largest;
        local = (_e103 + (_e104 / vec3(_e105)));
    } else {
        let _e109 = (*value);
        local = _e109;
    }
    let _e110 = local;
    return _e110;
}

fn toYCoCg_u0028_vf3_u003b(c_3: ptr<function, vec3<f32>>) -> vec3<f32> {
    let _e68 = (*c_3);
    let _e70 = (*c_3);
    let _e72 = (*c_3);
    return vec3<f32>(dot(_e68, vec3<f32>(0.25f, 0.5f, 0.25f)), dot(_e70, vec3<f32>(0.5f, 0f, -0.5f)), dot(_e72, vec3<f32>(-0.25f, 0.5f, -0.25f)));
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

    let _e82 = (*uv);
    let _e83 = (*size);
    position = (_e82 * _e83);
    let _e85 = position;
    center_1 = (floor((_e85 - vec2(0.5f))) + vec2(0.5f));
    let _e91 = position;
    let _e92 = center_1;
    f = (_e91 - _e92);
    let _e94 = f;
    let _e95 = f;
    let _e96 = f;
    w0_ = (_e94 * (vec2(-0.5f) + (_e95 * (vec2(1f) - (_e96 * 0.5f)))));
    let _e104 = f;
    let _e105 = f;
    let _e107 = f;
    w1_ = (vec2(1f) + ((_e104 * _e105) * (vec2(-2.5f) + (_e107 * 1.5f))));
    let _e114 = f;
    let _e115 = f;
    let _e116 = f;
    w2_ = (_e114 * (vec2(0.5f) + (_e115 * (vec2(2f) - (_e116 * 1.5f)))));
    let _e124 = f;
    let _e125 = f;
    let _e127 = f;
    w3_ = ((_e124 * _e125) * (vec2(-0.5f) + (_e127 * 0.5f)));
    let _e132 = w1_;
    let _e133 = w2_;
    w12_ = (_e132 + _e133);
    let _e135 = center_1;
    let _e138 = (*size);
    t0_ = ((_e135 - vec2(1f)) / _e138);
    let _e140 = center_1;
    let _e143 = (*size);
    t3_ = ((_e140 + vec2(2f)) / _e143);
    let _e145 = center_1;
    let _e146 = w2_;
    let _e147 = w12_;
    let _e150 = (*size);
    t12_ = ((_e145 + (_e146 / _e147)) / _e150);
    let _e153 = t12_[0u];
    let _e155 = t0_[1u];
    let _e157 = textureSample(historyColorTexture, historyColorSampler, vec2<f32>(_e153, _e155));
    let _e160 = w12_[0u];
    let _e162 = w0_[1u];
    let _e166 = t0_[0u];
    let _e168 = t12_[1u];
    let _e170 = textureSample(historyColorTexture, historyColorSampler, vec2<f32>(_e166, _e168));
    let _e173 = w0_[0u];
    let _e175 = w12_[1u];
    let _e179 = t12_;
    let _e180 = textureSample(historyColorTexture, historyColorSampler, _e179);
    let _e183 = w12_[0u];
    let _e185 = w12_[1u];
    let _e190 = t3_[0u];
    let _e192 = t12_[1u];
    let _e194 = textureSample(historyColorTexture, historyColorSampler, vec2<f32>(_e190, _e192));
    let _e197 = w3_[0u];
    let _e199 = w12_[1u];
    let _e204 = t12_[0u];
    let _e206 = t3_[1u];
    let _e208 = textureSample(historyColorTexture, historyColorSampler, vec2<f32>(_e204, _e206));
    let _e211 = w12_[0u];
    let _e213 = w3_[1u];
    sum = (((((_e157.xyz * (_e160 * _e162)) + (_e170.xyz * (_e173 * _e175))) + (_e180.xyz * (_e183 * _e185))) + (_e194.xyz * (_e197 * _e199))) + (_e208.xyz * (_e211 * _e213)));
    let _e218 = w12_[0u];
    let _e220 = w0_[1u];
    let _e223 = w0_[0u];
    let _e225 = w12_[1u];
    let _e229 = w12_[0u];
    let _e231 = w12_[1u];
    let _e235 = w3_[0u];
    let _e237 = w12_[1u];
    let _e241 = w12_[0u];
    let _e243 = w3_[1u];
    weight = (((((_e218 * _e220) + (_e223 * _e225)) + (_e229 * _e231)) + (_e235 * _e237)) + (_e241 * _e243));
    let _e246 = sum;
    let _e247 = weight;
    return max((_e246 / vec3(_e247)), vec3<f32>(0f, 0f, 0f));
}

fn toWeighted_u0028_vf3_u003b(c_4: ptr<function, vec3<f32>>) -> vec3<f32> {
    var param_1: vec3<f32>;

    let _e69 = (*c_4);
    let _e70 = (*c_4);
    param_1 = _e70;
    let _e71 = luma_u0028_vf3_u003b((&param_1));
    let _e73 = blend_1[1u];
    return (_e69 / vec3((1f + (_e71 * _e73))));
}

fn neighbor_u0028_vi2_u003b_vi2_u003b(p: ptr<function, vec2<i32>>, size_1: ptr<function, vec2<i32>>) -> vec3<f32> {
    var param_2: vec3<f32>;
    var param_3: vec3<f32>;

    let _e71 = (*p);
    let _e72 = (*size_1);
    let _e76 = textureLoad(sceneColorTexture, clamp(_e71, vec2<i32>(0i, 0i), (_e72 - vec2(1i))), 0i);
    param_2 = max(_e76.xyz, vec3<f32>(0f, 0f, 0f));
    let _e79 = toWeighted_u0028_vf3_u003b((&param_2));
    param_3 = _e79;
    let _e80 = toYCoCg_u0028_vf3_u003b((&param_3));
    return _e80;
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

    let _e106 = (*uv_1);
    let _e107 = (*size_2);
    let _e110 = sampleOffset_1;
    pos = ((_e106 * vec2<f32>(_e107)) + _e110.xy);
    let _e113 = pos;
    p_1 = vec2<i32>(floor(_e113));
    lo = vec3<f32>(1000000000f, 1000000000f, 1000000000f);
    hi = vec3<f32>(-1000000000f, -1000000000f, -1000000000f);
    sum_1 = vec3<f32>(0f, 0f, 0f);
    weight_1 = 0f;
    motion = vec4<f32>(0f, 0f, 0f, 0f);
    nearest = -1f;
    y = -1i;
    loop {
        let _e116 = y;
        if (_e116 <= 1i) {
            x = -1i;
            loop {
                let _e118 = x;
                if (_e118 <= 1i) {
                    let _e120 = p_1;
                    let _e121 = x;
                    let _e122 = y;
                    q = (_e120 + vec2<i32>(_e121, _e122));
                    let _e125 = q;
                    let _e126 = (*size_2);
                    at = clamp(_e125, vec2<i32>(0i, 0i), (_e126 - vec2(1i)));
                    let _e130 = at;
                    param_4 = _e130;
                    let _e131 = (*size_2);
                    param_5 = _e131;
                    let _e132 = neighbor_u0028_vi2_u003b_vi2_u003b((&param_4), (&param_5));
                    c_5 = _e132;
                    let _e133 = lo;
                    let _e134 = c_5;
                    lo = min(_e133, _e134);
                    let _e136 = hi;
                    let _e137 = c_5;
                    hi = max(_e136, _e137);
                    let _e139 = q;
                    let _e143 = pos;
                    delta = ((vec2<f32>(_e139) + vec2(0.5f)) - _e143);
                    let _e145 = delta;
                    let _e146 = delta;
                    d = dot(_e145, _e146);
                    let _e148 = d;
                    t = max(0f, (1f - (_e148 / 2.25f)));
                    let _e152 = t;
                    let _e153 = t;
                    let _e155 = t;
                    w = ((_e152 * _e153) * _e155);
                    let _e157 = c_5;
                    let _e158 = w;
                    let _e160 = sum_1;
                    sum_1 = (_e160 + (_e157 * _e158));
                    let _e162 = w;
                    let _e163 = weight_1;
                    weight_1 = (_e163 + _e162);
                    let _e165 = at;
                    let _e166 = textureLoad(motionVectorsTexture, _e165, 0i);
                    m = _e166;
                    let _e168 = m[3u];
                    let _e169 = (_e168 > 0f);
                    phi_536_ = _e169;
                    if _e169 {
                        let _e171 = m[2u];
                        let _e172 = nearest;
                        phi_536_ = (_e171 > _e172);
                    }
                    let _e175 = phi_536_;
                    if _e175 {
                        let _e176 = m;
                        motion = _e176;
                        let _e178 = m[2u];
                        nearest = _e178;
                    }
                    continue;
                } else {
                    break;
                }
                continuing {
                    let _e179 = x;
                    x = (_e179 + 1i);
                }
            }
            continue;
        } else {
            break;
        }
        continuing {
            let _e181 = y;
            y = (_e181 + 1i);
        }
    }
    let _e183 = sum_1;
    let _e184 = weight_1;
    let _e188 = lo;
    let _e189 = hi;
    now = clamp((_e183 / vec3(max(_e184, 0.0001f))), _e188, _e189);
    let _e191 = (*uv_1);
    let _e192 = motion;
    prev = (_e191 - (_e192.xy * vec2<f32>(0.5f, -0.5f)));
    let _e197 = blend_1[2u];
    let _e198 = (_e197 < 0.5f);
    phi_578_ = _e198;
    if _e198 {
        let _e200 = motion[3u];
        let _e201 = (_e200 == 0f);
        phi_577_ = _e201;
        if !(_e201) {
            let _e204 = motion[3u];
            phi_577_ = (_e204 >= 0.75f);
        }
        let _e207 = phi_577_;
        phi_578_ = _e207;
    }
    let _e209 = phi_578_;
    phi_586_ = _e209;
    if _e209 {
        let _e210 = prev;
        phi_586_ = all((_e210 >= vec2<f32>(0f, 0f)));
    }
    let _e214 = phi_586_;
    phi_593_ = _e214;
    if _e214 {
        let _e215 = prev;
        phi_593_ = all((_e215 < vec2<f32>(1f, 1f)));
    }
    let _e219 = phi_593_;
    if _e219 {
        let _e220 = prev;
        let _e221 = (*size_2);
        let _e225 = textureLoad(previousMotionTexture, vec2<i32>((_e220 * vec2<f32>(_e221))), 0i);
        old = _e225;
        let _e226 = motion;
        let _e228 = old;
        let _e231 = (*size_2);
        mismatch = length((((_e226.xy - _e228.xy) * vec2<f32>(_e231)) * 0.5f));
        let _e236 = mismatch;
        trust = (1f - smoothstep(0.5f, 3f, _e236));
        let _e240 = old[3u];
        let _e243 = motion[3u];
        let _e245 = ((_e240 > 0f) != (_e243 > 0f));
        phi_643_ = _e245;
        if !(_e245) {
            let _e248 = old[2u];
            let _e250 = motion[2u];
            phi_643_ = (abs((_e248 - _e250)) > 0.01f);
        }
        let _e255 = phi_643_;
        if _e255 {
            trust = 0f;
        }
        let _e256 = textureDimensions(historyColorTexture, 0i);
        let _e259 = prev;
        param_6 = _e259;
        param_7 = vec2<f32>(vec2<i32>(_e256));
        let _e260 = history_u0028_vf2_u003b_vf2_u003b((&param_6), (&param_7));
        param_8 = _e260;
        let _e261 = toWeighted_u0028_vf3_u003b((&param_8));
        param_9 = _e261;
        let _e262 = toYCoCg_u0028_vf3_u003b((&param_9));
        past = _e262;
        let _e263 = past;
        let _e264 = lo;
        let _e265 = hi;
        clipped = clamp(_e263, _e264, _e265);
        let _e267 = pos;
        phase = (fract(_e267) - vec2(0.5f));
        let _e272 = blend_1[0u];
        let _e274 = phase;
        let _e275 = phase;
        fresh = ((1f - _e272) * mix(1.4f, 0.65f, smoothstep(0f, 0.38f, dot(_e274, _e275))));
        let _e281 = past[0u];
        let _e283 = clipped[0u];
        reactive = smoothstep(0.04f, 0.2f, abs((_e281 - _e283)));
        let _e287 = now;
        let _e288 = clipped;
        let _e290 = blend_1[0u];
        let _e292 = fresh;
        let _e296 = trust;
        let _e298 = reactive;
        now = mix(_e287, _e288, vec3(((min((_e290 * 1.05f), clamp((1f - _e292), 0f, 0.97f)) * _e296) * (1f - _e298))));
    }
    let _e303 = p_1;
    let _e304 = (*size_2);
    let _e308 = textureLoad(sceneColorTexture, clamp(_e303, vec2<i32>(0i, 0i), (_e304 - vec2(1i))), 0i);
    alpha = _e308.w;
    let _e310 = now;
    param_10 = _e310;
    let _e311 = fromYCoCg_u0028_vf3_u003b((&param_10));
    param_11 = _e311;
    let _e312 = fromWeighted_u0028_vf3_u003b((&param_11));
    let _e313 = max(_e312, vec3<f32>(0f, 0f, 0f));
    let _e314 = alpha;
    return vec4<f32>(_e313.x, _e313.y, _e313.z, _e314);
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
    var phi_1018_: bool;
    var phi_1030_: bool;
    var phi_1088_: bool;
    var phi_1180_: bool;
    var phi_1196_: bool;

    let _e118 = textureDimensions(sceneColorTexture, 0i);
    size_3 = vec2<i32>(_e118);
    let _e121 = blend_1[3u];
    if (_e121 > 0.5f) {
        let _e123 = texCoord_1;
        param_12 = _e123;
        let _e124 = size_3;
        param_13 = _e124;
        let _e125 = reconstruct_u0028_vf2_u003b_vi2_u003b((&param_12), (&param_13));
        pixel = _e125;
        return;
    }
    let _e126 = gl_FragCoord_1;
    p_2 = vec2<i32>(_e126.xy);
    let _e129 = p_2;
    let _e130 = textureLoad(sceneColorTexture, _e129, 0i);
    current = _e130;
    let _e132 = blend_1[2u];
    if (_e132 > 0.5f) {
        let _e134 = current;
        pixel = _e134;
        return;
    }
    m1_ = vec3<f32>(0f, 0f, 0f);
    m2_ = vec3<f32>(0f, 0f, 0f);
    low_1 = vec3<f32>(1000000000f, 1000000000f, 1000000000f);
    high_1 = vec3<f32>(-1000000000f, -1000000000f, -1000000000f);
    let _e135 = size_3;
    pixels = (vec2<f32>(_e135) * 0.5f);
    moving = 0f;
    nearest_1 = -1f;
    let _e138 = p_2;
    closest = _e138;
    y_1 = -1i;
    loop {
        let _e139 = y_1;
        if (_e139 <= 1i) {
            x_1 = -1i;
            loop {
                let _e141 = x_1;
                if (_e141 <= 1i) {
                    let _e143 = p_2;
                    let _e144 = x_1;
                    let _e145 = y_1;
                    q_1 = (_e143 + vec2<i32>(_e144, _e145));
                    let _e148 = q_1;
                    param_14 = _e148;
                    let _e149 = size_3;
                    param_15 = _e149;
                    let _e150 = neighbor_u0028_vi2_u003b_vi2_u003b((&param_14), (&param_15));
                    c_6 = _e150;
                    let _e151 = c_6;
                    let _e152 = m1_;
                    m1_ = (_e152 + _e151);
                    let _e154 = c_6;
                    let _e155 = c_6;
                    let _e157 = m2_;
                    m2_ = (_e157 + (_e154 * _e155));
                    let _e159 = low_1;
                    let _e160 = c_6;
                    low_1 = min(_e159, _e160);
                    let _e162 = high_1;
                    let _e163 = c_6;
                    high_1 = max(_e162, _e163);
                    let _e165 = q_1;
                    let _e166 = size_3;
                    let _e170 = textureLoad(motionVectorsTexture, clamp(_e165, vec2<i32>(0i, 0i), (_e166 - vec2(1i))), 0i);
                    m_1 = _e170;
                    let _e171 = moving;
                    let _e172 = m_1;
                    let _e174 = pixels;
                    let _e178 = m_1[3u];
                    let _e182 = m_1[3u];
                    let _e183 = (_e182 > 0f);
                    phi_860_ = _e183;
                    if _e183 {
                        let _e185 = m_1[3u];
                        phi_860_ = (_e185 < 0.75f);
                    }
                    let _e188 = phi_860_;
                    moving = max(_e171, ((length((_e172.xy * _e174)) * step(0.75f, _e178)) + (select(0f, 1f, _e188) * 4f)));
                    let _e194 = m_1[3u];
                    let _e195 = (_e194 > 0f);
                    phi_875_ = _e195;
                    if _e195 {
                        let _e197 = m_1[2u];
                        let _e198 = nearest_1;
                        phi_875_ = (_e197 > _e198);
                    }
                    let _e201 = phi_875_;
                    if _e201 {
                        let _e203 = m_1[2u];
                        nearest_1 = _e203;
                        let _e204 = q_1;
                        let _e205 = size_3;
                        closest = clamp(_e204, vec2<i32>(0i, 0i), (_e205 - vec2(1i)));
                    }
                    continue;
                } else {
                    break;
                }
                continuing {
                    let _e209 = x_1;
                    x_1 = (_e209 + 1i);
                }
            }
            continue;
        } else {
            break;
        }
        continuing {
            let _e211 = y_1;
            y_1 = (_e211 + 1i);
        }
    }
    let _e213 = closest;
    let _e214 = textureLoad(motionVectorsTexture, _e213, 0i);
    motion_1 = _e214;
    let _e215 = p_2;
    let _e219 = size_3;
    uv_2 = ((vec2<f32>(_e215) + vec2(0.5f)) / vec2<f32>(_e219));
    let _e222 = uv_2;
    let _e223 = motion_1;
    let _e227 = motion_1[3u];
    previous = (_e222 - ((_e223.xy * vec2<f32>(0.5f, -0.5f)) * step(0.75f, _e227)));
    let _e231 = current;
    param_16 = max(_e231.xyz, vec3<f32>(0f, 0f, 0f));
    let _e234 = toWeighted_u0028_vf3_u003b((&param_16));
    now_1 = _e234;
    let _e236 = motion_1[3u];
    let _e237 = (_e236 > 0f);
    phi_928_ = _e237;
    if _e237 {
        let _e239 = motion_1[3u];
        phi_928_ = (_e239 < 0.75f);
    }
    let _e242 = phi_928_;
    phi_935_ = _e242;
    if !(_e242) {
        let _e244 = previous;
        phi_935_ = any((_e244 < vec2<f32>(0f, 0f)));
    }
    let _e248 = phi_935_;
    phi_942_ = _e248;
    if !(_e248) {
        let _e250 = previous;
        phi_942_ = any((_e250 > vec2<f32>(1f, 1f)));
    }
    let _e254 = phi_942_;
    if _e254 {
        let _e255 = current;
        pixel = _e255;
        return;
    }
    let _e256 = m1_;
    mean = (_e256 / vec3(9f));
    let _e259 = m2_;
    let _e262 = mean;
    let _e263 = mean;
    deviation = sqrt(max(((_e259 / vec3(9f)) - (_e262 * _e263)), vec3<f32>(0f, 0f, 0f)));
    let _e268 = low_1;
    let _e269 = mean;
    let _e270 = deviation;
    low_1 = max(_e268, (_e269 - (_e270 * 1.25f)));
    let _e274 = high_1;
    let _e275 = mean;
    let _e276 = deviation;
    high_1 = min(_e274, (_e275 + (_e276 * 1.25f)));
    let _e280 = size_3;
    let _e282 = previous;
    param_17 = _e282;
    param_18 = vec2<f32>(_e280);
    let _e283 = history_u0028_vf2_u003b_vf2_u003b((&param_17), (&param_18));
    param_19 = _e283;
    let _e284 = toWeighted_u0028_vf3_u003b((&param_19));
    param_20 = _e284;
    let _e285 = toYCoCg_u0028_vf3_u003b((&param_20));
    raw = _e285;
    let _e286 = raw;
    param_21 = _e286;
    let _e287 = low_1;
    param_22 = _e287;
    let _e288 = high_1;
    param_23 = _e288;
    let _e289 = clipToBox_u0028_vf3_u003b_vf3_u003b_vf3_u003b((&param_21), (&param_22), (&param_23));
    past_1 = _e289;
    let _e290 = nearest_1;
    let _e292 = moving;
    let _e294 = ((_e290 < 0.9f) && (_e292 < 0.25f));
    phi_1018_ = _e294;
    if _e294 {
        let _e295 = previous;
        let _e296 = size_3;
        let _e300 = size_3;
        let _e304 = textureLoad(previousMotionTexture, clamp(vec2<i32>((_e295 * vec2<f32>(_e296))), vec2<i32>(0i, 0i), (_e300 - vec2(1i))), 0i);
        phi_1018_ = (_e304.z >= 0.9f);
    }
    let _e308 = phi_1018_;
    if _e308 {
        moving = 1f;
    }
    let _e309 = moving;
    let _e310 = (_e309 < 0.25f);
    phi_1030_ = _e310;
    if _e310 {
        let _e311 = raw;
        let _e312 = past_1;
        phi_1030_ = any((_e311 != _e312));
    }
    let _e316 = phi_1030_;
    if _e316 {
        let _e317 = previous;
        let _e318 = size_3;
        origin = vec2<i32>((_e317 * vec2<f32>(_e318)));
        y_2 = -1i;
        loop {
            let _e322 = y_2;
            if (_e322 <= 1i) {
                x_2 = -1i;
                loop {
                    let _e324 = x_2;
                    if (_e324 <= 1i) {
                        let _e326 = origin;
                        let _e327 = x_2;
                        let _e328 = y_2;
                        let _e331 = size_3;
                        let _e335 = textureLoad(previousMotionTexture, clamp((_e326 + vec2<i32>(_e327, _e328)), vec2<i32>(0i, 0i), (_e331 - vec2(1i))), 0i);
                        m_2 = _e335;
                        let _e336 = moving;
                        let _e337 = m_2;
                        let _e339 = pixels;
                        let _e343 = m_2[3u];
                        let _e347 = m_2[3u];
                        let _e348 = (_e347 > 0f);
                        phi_1088_ = _e348;
                        if _e348 {
                            let _e350 = m_2[3u];
                            phi_1088_ = (_e350 < 0.75f);
                        }
                        let _e353 = phi_1088_;
                        moving = max(_e336, ((length((_e337.xy * _e339)) * step(0.75f, _e343)) + (select(0f, 1f, _e353) * 4f)));
                        continue;
                    } else {
                        break;
                    }
                    continuing {
                        let _e358 = x_2;
                        x_2 = (_e358 + 1i);
                    }
                }
                continue;
            } else {
                break;
            }
            continuing {
                let _e360 = y_2;
                y_2 = (_e360 + 1i);
            }
        }
        ring = 0i;
        loop {
            let _e362 = ring;
            let _e364 = moving;
            if ((_e362 < 3i) && (_e364 < 0.25f)) {
                let _e367 = ring;
                radius = (3f * f32((1i << u32(_e367))));
                k = 0i;
                loop {
                    let _e372 = k;
                    let _e374 = moving;
                    if ((_e372 < 16i) && (_e374 < 0.25f)) {
                        let _e377 = k;
                        angle = (f32(_e377) * 0.3926991f);
                        let _e380 = angle;
                        let _e382 = angle;
                        let _e385 = radius;
                        offset_1 = vec2<i32>(round((vec2<f32>(cos(_e380), sin(_e382)) * _e385)));
                        let _e389 = p_2;
                        let _e390 = offset_1;
                        let _e392 = size_3;
                        let _e396 = textureLoad(motionVectorsTexture, clamp((_e389 + _e390), vec2<i32>(0i, 0i), (_e392 - vec2(1i))), 0i);
                        m_3 = _e396;
                        let _e397 = origin;
                        let _e398 = offset_1;
                        let _e400 = size_3;
                        let _e404 = textureLoad(previousMotionTexture, clamp((_e397 + _e398), vec2<i32>(0i, 0i), (_e400 - vec2(1i))), 0i);
                        n = _e404;
                        let _e406 = m_3[3u];
                        let _e407 = (_e406 > 0.75f);
                        phi_1180_ = _e407;
                        if _e407 {
                            let _e408 = m_3;
                            let _e410 = pixels;
                            let _e413 = radius;
                            phi_1180_ = (length((_e408.xy * _e410)) >= (_e413 - 2f));
                        }
                        let _e417 = phi_1180_;
                        if _e417 {
                            moving = 1f;
                        }
                        let _e419 = n[3u];
                        let _e420 = (_e419 > 0.75f);
                        phi_1196_ = _e420;
                        if _e420 {
                            let _e421 = n;
                            let _e423 = pixels;
                            let _e426 = radius;
                            phi_1196_ = (length((_e421.xy * _e423)) >= (_e426 - 2f));
                        }
                        let _e430 = phi_1196_;
                        if _e430 {
                            moving = 1f;
                        }
                        continue;
                    } else {
                        break;
                    }
                    continuing {
                        let _e431 = k;
                        k = (_e431 + 1i);
                    }
                }
                continue;
            } else {
                break;
            }
            continuing {
                let _e433 = ring;
                ring = (_e433 + 1i);
            }
        }
    }
    let _e435 = raw;
    let _e436 = past_1;
    let _e437 = moving;
    past_1 = mix(_e435, _e436, vec3(mix(0.5f, 1f, clamp((_e437 / 0.25f), 0f, 1f))));
    let _e443 = now_1;
    param_24 = _e443;
    let _e444 = toYCoCg_u0028_vf3_u003b((&param_24));
    let _e445 = past_1;
    let _e447 = blend_1[0u];
    result = mix(_e444, _e445, vec3(_e447));
    let _e450 = result;
    param_25 = _e450;
    let _e451 = fromYCoCg_u0028_vf3_u003b((&param_25));
    param_26 = _e451;
    let _e452 = fromWeighted_u0028_vf3_u003b((&param_26));
    let _e453 = max(_e452, vec3<f32>(0f, 0f, 0f));
    let _e455 = current[3u];
    pixel = vec4<f32>(_e453.x, _e453.y, _e453.z, _e455);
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
