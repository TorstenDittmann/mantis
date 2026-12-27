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
    let _e76 = (*c);
    return dot(_e76, vec3<f32>(0.2126f, 0.7152f, 0.0722f));
}

fn fromWeighted_u0028_vf3_u003b(c_1: ptr<function, vec3<f32>>) -> vec3<f32> {
    var param: vec3<f32>;

    let _e77 = (*c_1);
    let _e78 = (*c_1);
    param = _e78;
    let _e79 = luma_u0028_vf3_u003b((&param));
    let _e81 = blend_1[1u];
    return (_e77 / vec3(max((1f - (_e79 * _e81)), 0.0001f)));
}

fn fromYCoCg_u0028_vf3_u003b(c_2: ptr<function, vec3<f32>>) -> vec3<f32> {
    let _e77 = (*c_2)[0u];
    let _e79 = (*c_2)[1u];
    let _e82 = (*c_2)[2u];
    let _e85 = (*c_2)[0u];
    let _e87 = (*c_2)[2u];
    let _e90 = (*c_2)[0u];
    let _e92 = (*c_2)[1u];
    let _e95 = (*c_2)[2u];
    return vec3<f32>(((_e77 + _e79) - _e82), (_e85 + _e87), ((_e90 - _e92) - _e95));
}

fn motionNear_u0028_vi2_u003b_vi2_u003b(p: ptr<function, vec2<i32>>, size: ptr<function, vec2<i32>>) -> vec2<f32> {
    var low: vec2<i32>;
    var high: vec2<i32>;
    var most: vec2<f32>;

    let _e80 = (*p);
    let _e83 = (*size);
    low = (clamp((_e80 - vec2(13i)), vec2<i32>(0i, 0i), (_e83 - vec2(1i))) / vec2(32i));
    let _e89 = (*p);
    let _e92 = (*size);
    high = (clamp((_e89 + vec2(13i)), vec2<i32>(0i, 0i), (_e92 - vec2(1i))) / vec2(32i));
    let _e98 = low;
    let _e99 = textureLoad(motionTilesTexture, _e98, 0i);
    let _e101 = high;
    let _e102 = textureLoad(motionTilesTexture, _e101, 0i);
    let _e106 = low[0u];
    let _e108 = high[1u];
    let _e110 = textureLoad(motionTilesTexture, vec2<i32>(_e106, _e108), 0i);
    let _e113 = high[0u];
    let _e115 = low[1u];
    let _e117 = textureLoad(motionTilesTexture, vec2<i32>(_e113, _e115), 0i);
    most = max(max(_e99.xy, _e102.xy), max(_e110.xy, _e117.xy));
    let _e121 = most;
    return (_e121 * 16f);
}

fn clipToBox_u0028_vf3_u003b_vf3_u003b_vf3_u003b(value: ptr<function, vec3<f32>>, low_1: ptr<function, vec3<f32>>, high_1: ptr<function, vec3<f32>>) -> vec3<f32> {
    var center: vec3<f32>;
    var extent: vec3<f32>;
    var offset: vec3<f32>;
    var units: vec3<f32>;
    var largest: f32;
    var local: vec3<f32>;

    let _e84 = (*high_1);
    let _e85 = (*low_1);
    center = ((_e84 + _e85) * 0.5f);
    let _e88 = (*high_1);
    let _e89 = (*low_1);
    extent = (((_e88 - _e89) * 0.5f) + vec3(0.00001f));
    let _e94 = (*value);
    let _e95 = center;
    offset = (_e94 - _e95);
    let _e97 = offset;
    let _e98 = extent;
    units = abs((_e97 / _e98));
    let _e102 = units[0u];
    let _e104 = units[1u];
    let _e106 = units[2u];
    largest = max(_e102, max(_e104, _e106));
    let _e109 = largest;
    if (_e109 > 1f) {
        let _e111 = center;
        let _e112 = offset;
        let _e113 = largest;
        local = (_e111 + (_e112 / vec3(_e113)));
    } else {
        let _e117 = (*value);
        local = _e117;
    }
    let _e118 = local;
    return _e118;
}

fn toYCoCg_u0028_vf3_u003b(c_3: ptr<function, vec3<f32>>) -> vec3<f32> {
    let _e76 = (*c_3);
    let _e78 = (*c_3);
    let _e80 = (*c_3);
    return vec3<f32>(dot(_e76, vec3<f32>(0.25f, 0.5f, 0.25f)), dot(_e78, vec3<f32>(0.5f, 0f, -0.5f)), dot(_e80, vec3<f32>(-0.25f, 0.5f, -0.25f)));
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

    let _e90 = (*uv);
    let _e91 = (*size_1);
    position = (_e90 * _e91);
    let _e93 = position;
    center_1 = (floor((_e93 - vec2(0.5f))) + vec2(0.5f));
    let _e99 = position;
    let _e100 = center_1;
    f = (_e99 - _e100);
    let _e102 = f;
    let _e103 = f;
    let _e104 = f;
    w0_ = (_e102 * (vec2(-0.5f) + (_e103 * (vec2(1f) - (_e104 * 0.5f)))));
    let _e112 = f;
    let _e113 = f;
    let _e115 = f;
    w1_ = (vec2(1f) + ((_e112 * _e113) * (vec2(-2.5f) + (_e115 * 1.5f))));
    let _e122 = f;
    let _e123 = f;
    let _e124 = f;
    w2_ = (_e122 * (vec2(0.5f) + (_e123 * (vec2(2f) - (_e124 * 1.5f)))));
    let _e132 = f;
    let _e133 = f;
    let _e135 = f;
    w3_ = ((_e132 * _e133) * (vec2(-0.5f) + (_e135 * 0.5f)));
    let _e140 = w1_;
    let _e141 = w2_;
    w12_ = (_e140 + _e141);
    let _e143 = center_1;
    let _e146 = (*size_1);
    t0_ = ((_e143 - vec2(1f)) / _e146);
    let _e148 = center_1;
    let _e151 = (*size_1);
    t3_ = ((_e148 + vec2(2f)) / _e151);
    let _e153 = center_1;
    let _e154 = w2_;
    let _e155 = w12_;
    let _e158 = (*size_1);
    t12_ = ((_e153 + (_e154 / _e155)) / _e158);
    let _e161 = t12_[0u];
    let _e163 = t0_[1u];
    let _e165 = textureSample(historyColorTexture, historyColorSampler, vec2<f32>(_e161, _e163));
    let _e168 = w12_[0u];
    let _e170 = w0_[1u];
    let _e174 = t0_[0u];
    let _e176 = t12_[1u];
    let _e178 = textureSample(historyColorTexture, historyColorSampler, vec2<f32>(_e174, _e176));
    let _e181 = w0_[0u];
    let _e183 = w12_[1u];
    let _e187 = t12_;
    let _e188 = textureSample(historyColorTexture, historyColorSampler, _e187);
    let _e191 = w12_[0u];
    let _e193 = w12_[1u];
    let _e198 = t3_[0u];
    let _e200 = t12_[1u];
    let _e202 = textureSample(historyColorTexture, historyColorSampler, vec2<f32>(_e198, _e200));
    let _e205 = w3_[0u];
    let _e207 = w12_[1u];
    let _e212 = t12_[0u];
    let _e214 = t3_[1u];
    let _e216 = textureSample(historyColorTexture, historyColorSampler, vec2<f32>(_e212, _e214));
    let _e219 = w12_[0u];
    let _e221 = w3_[1u];
    sum = (((((_e165.xyz * (_e168 * _e170)) + (_e178.xyz * (_e181 * _e183))) + (_e188.xyz * (_e191 * _e193))) + (_e202.xyz * (_e205 * _e207))) + (_e216.xyz * (_e219 * _e221)));
    let _e226 = w12_[0u];
    let _e228 = w0_[1u];
    let _e231 = w0_[0u];
    let _e233 = w12_[1u];
    let _e237 = w12_[0u];
    let _e239 = w12_[1u];
    let _e243 = w3_[0u];
    let _e245 = w12_[1u];
    let _e249 = w12_[0u];
    let _e251 = w3_[1u];
    weight = (((((_e226 * _e228) + (_e231 * _e233)) + (_e237 * _e239)) + (_e243 * _e245)) + (_e249 * _e251));
    let _e254 = sum;
    let _e255 = weight;
    return max((_e254 / vec3(_e255)), vec3<f32>(0f, 0f, 0f));
}

fn toWeighted_u0028_vf3_u003b(c_4: ptr<function, vec3<f32>>) -> vec3<f32> {
    var param_1: vec3<f32>;

    let _e77 = (*c_4);
    let _e78 = (*c_4);
    param_1 = _e78;
    let _e79 = luma_u0028_vf3_u003b((&param_1));
    let _e81 = blend_1[1u];
    return (_e77 / vec3((1f + (_e79 * _e81))));
}

fn speed_u0028_vf4_u003b_vf2_u003b(m: ptr<function, vec4<f32>>, pixels: ptr<function, vec2<f32>>) -> f32 {
    var phi_177_: bool;

    let _e77 = (*m);
    let _e79 = (*pixels);
    let _e83 = (*m)[3u];
    let _e87 = (*m)[3u];
    let _e88 = (_e87 > 0f);
    phi_177_ = _e88;
    if _e88 {
        let _e90 = (*m)[3u];
        phi_177_ = (_e90 < 0.75f);
    }
    let _e93 = phi_177_;
    return ((length((_e77.xy * _e79)) * step(0.75f, _e83)) + (select(0f, 1f, _e93) * 4f));
}

fn neighbor_u0028_vi2_u003b_vi2_u003b(p_1: ptr<function, vec2<i32>>, size_2: ptr<function, vec2<i32>>) -> vec3<f32> {
    var param_2: vec3<f32>;
    var param_3: vec3<f32>;

    let _e79 = (*p_1);
    let _e80 = (*size_2);
    let _e84 = textureLoad(sceneColorTexture, clamp(_e79, vec2<i32>(0i, 0i), (_e80 - vec2(1i))), 0i);
    param_2 = max(_e84.xyz, vec3<f32>(0f, 0f, 0f));
    let _e87 = toWeighted_u0028_vf3_u003b((&param_2));
    param_3 = _e87;
    let _e88 = toYCoCg_u0028_vf3_u003b((&param_3));
    return _e88;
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
    var phi_815_: bool;
    var phi_855_: bool;
    var phi_856_: bool;
    var phi_862_: bool;
    var phi_869_: bool;
    var phi_917_: bool;

    let _e114 = (*uv_1);
    let _e115 = (*size_3);
    let _e118 = sampleOffset_1;
    pos = ((_e114 * vec2<f32>(_e115)) + _e118.xy);
    let _e121 = pos;
    p_2 = vec2<i32>(floor(_e121));
    lo = vec3<f32>(1000000000f, 1000000000f, 1000000000f);
    hi = vec3<f32>(-1000000000f, -1000000000f, -1000000000f);
    sum_1 = vec3<f32>(0f, 0f, 0f);
    weight_1 = 0f;
    motion = vec4<f32>(0f, 0f, 0f, 0f);
    nearest = -1f;
    y = -1i;
    loop {
        let _e124 = y;
        if (_e124 <= 1i) {
            x = -1i;
            loop {
                let _e126 = x;
                if (_e126 <= 1i) {
                    let _e128 = p_2;
                    let _e129 = x;
                    let _e130 = y;
                    q = (_e128 + vec2<i32>(_e129, _e130));
                    let _e133 = q;
                    let _e134 = (*size_3);
                    at = clamp(_e133, vec2<i32>(0i, 0i), (_e134 - vec2(1i)));
                    let _e138 = at;
                    param_4 = _e138;
                    let _e139 = (*size_3);
                    param_5 = _e139;
                    let _e140 = neighbor_u0028_vi2_u003b_vi2_u003b((&param_4), (&param_5));
                    c_5 = _e140;
                    let _e141 = lo;
                    let _e142 = c_5;
                    lo = min(_e141, _e142);
                    let _e144 = hi;
                    let _e145 = c_5;
                    hi = max(_e144, _e145);
                    let _e147 = q;
                    let _e151 = pos;
                    delta = ((vec2<f32>(_e147) + vec2(0.5f)) - _e151);
                    let _e153 = delta;
                    let _e154 = delta;
                    d = dot(_e153, _e154);
                    let _e156 = d;
                    t = max(0f, (1f - (_e156 / 2.25f)));
                    let _e160 = t;
                    let _e161 = t;
                    let _e163 = t;
                    w = ((_e160 * _e161) * _e163);
                    let _e165 = c_5;
                    let _e166 = w;
                    let _e168 = sum_1;
                    sum_1 = (_e168 + (_e165 * _e166));
                    let _e170 = w;
                    let _e171 = weight_1;
                    weight_1 = (_e171 + _e170);
                    let _e173 = at;
                    let _e174 = textureLoad(motionVectorsTexture, _e173, 0i);
                    m_1 = _e174;
                    let _e176 = m_1[3u];
                    let _e177 = (_e176 > 0f);
                    phi_815_ = _e177;
                    if _e177 {
                        let _e179 = m_1[2u];
                        let _e180 = nearest;
                        phi_815_ = (_e179 > _e180);
                    }
                    let _e183 = phi_815_;
                    if _e183 {
                        let _e184 = m_1;
                        motion = _e184;
                        let _e186 = m_1[2u];
                        nearest = _e186;
                    }
                    continue;
                } else {
                    break;
                }
                continuing {
                    let _e187 = x;
                    x = (_e187 + 1i);
                }
            }
            continue;
        } else {
            break;
        }
        continuing {
            let _e189 = y;
            y = (_e189 + 1i);
        }
    }
    let _e191 = sum_1;
    let _e192 = weight_1;
    let _e196 = lo;
    let _e197 = hi;
    now = clamp((_e191 / vec3(max(_e192, 0.0001f))), _e196, _e197);
    let _e199 = (*uv_1);
    let _e200 = motion;
    prev = (_e199 - (_e200.xy * vec2<f32>(0.5f, -0.5f)));
    let _e205 = blend_1[2u];
    let _e206 = (_e205 < 0.5f);
    phi_856_ = _e206;
    if _e206 {
        let _e208 = motion[3u];
        let _e209 = (_e208 == 0f);
        phi_855_ = _e209;
        if !(_e209) {
            let _e212 = motion[3u];
            phi_855_ = (_e212 >= 0.75f);
        }
        let _e215 = phi_855_;
        phi_856_ = _e215;
    }
    let _e217 = phi_856_;
    phi_862_ = _e217;
    if _e217 {
        let _e218 = prev;
        phi_862_ = all((_e218 >= vec2<f32>(0f, 0f)));
    }
    let _e222 = phi_862_;
    phi_869_ = _e222;
    if _e222 {
        let _e223 = prev;
        phi_869_ = all((_e223 < vec2<f32>(1f, 1f)));
    }
    let _e227 = phi_869_;
    if _e227 {
        let _e228 = prev;
        let _e229 = (*size_3);
        let _e233 = textureLoad(previousMotionTexture, vec2<i32>((_e228 * vec2<f32>(_e229))), 0i);
        old = _e233;
        let _e234 = motion;
        let _e236 = old;
        let _e239 = (*size_3);
        mismatch = length((((_e234.xy - _e236.xy) * vec2<f32>(_e239)) * 0.5f));
        let _e244 = mismatch;
        trust = (1f - smoothstep(0.5f, 3f, _e244));
        let _e248 = old[3u];
        let _e251 = motion[3u];
        let _e253 = ((_e248 > 0f) != (_e251 > 0f));
        phi_917_ = _e253;
        if !(_e253) {
            let _e256 = old[2u];
            let _e258 = motion[2u];
            phi_917_ = (abs((_e256 - _e258)) > 0.01f);
        }
        let _e263 = phi_917_;
        if _e263 {
            trust = 0f;
        }
        let _e264 = textureDimensions(historyColorTexture, 0i);
        let _e267 = prev;
        param_6 = _e267;
        param_7 = vec2<f32>(vec2<i32>(_e264));
        let _e268 = history_u0028_vf2_u003b_vf2_u003b((&param_6), (&param_7));
        param_8 = _e268;
        let _e269 = toWeighted_u0028_vf3_u003b((&param_8));
        param_9 = _e269;
        let _e270 = toYCoCg_u0028_vf3_u003b((&param_9));
        past = _e270;
        let _e271 = past;
        let _e272 = lo;
        let _e273 = hi;
        clipped = clamp(_e271, _e272, _e273);
        let _e275 = pos;
        phase = (fract(_e275) - vec2(0.5f));
        let _e280 = blend_1[0u];
        let _e282 = phase;
        let _e283 = phase;
        fresh = ((1f - _e280) * mix(1.4f, 0.65f, smoothstep(0f, 0.38f, dot(_e282, _e283))));
        let _e289 = past[0u];
        let _e291 = clipped[0u];
        reactive = smoothstep(0.04f, 0.2f, abs((_e289 - _e291)));
        let _e295 = now;
        let _e296 = clipped;
        let _e298 = blend_1[0u];
        let _e300 = fresh;
        let _e304 = trust;
        let _e306 = reactive;
        now = mix(_e295, _e296, vec3(((min((_e298 * 1.05f), clamp((1f - _e300), 0f, 0.97f)) * _e304) * (1f - _e306))));
    }
    let _e311 = p_2;
    let _e312 = (*size_3);
    let _e316 = textureLoad(sceneColorTexture, clamp(_e311, vec2<i32>(0i, 0i), (_e312 - vec2(1i))), 0i);
    alpha = _e316.w;
    let _e318 = now;
    param_10 = _e318;
    let _e319 = fromYCoCg_u0028_vf3_u003b((&param_10));
    param_11 = _e319;
    let _e320 = fromWeighted_u0028_vf3_u003b((&param_11));
    let _e321 = max(_e320, vec3<f32>(0f, 0f, 0f));
    let _e322 = alpha;
    return vec4<f32>(_e321.x, _e321.y, _e321.z, _e322);
}

fn speeds_u0028_vi2_u003b_vf2_u003b(p_3: ptr<function, vec2<i32>>, pixels_1: ptr<function, vec2<f32>>) -> vec2<f32> {
    var param_12: vec4<f32>;
    var param_13: vec2<f32>;
    var param_14: vec4<f32>;
    var param_15: vec2<f32>;

    let _e81 = (*p_3);
    let _e82 = textureLoad(motionVectorsTexture, _e81, 0i);
    param_12 = _e82;
    let _e83 = (*pixels_1);
    param_13 = _e83;
    let _e84 = speed_u0028_vf4_u003b_vf2_u003b((&param_12), (&param_13));
    let _e85 = (*p_3);
    let _e86 = textureLoad(previousMotionTexture, _e85, 0i);
    param_14 = _e86;
    let _e87 = (*pixels_1);
    param_15 = _e87;
    let _e88 = speed_u0028_vf4_u003b_vf2_u003b((&param_14), (&param_15));
    return vec2<f32>(_e84, _e88);
}

fn motionTile_u0028_vi2_u003b(tile: ptr<function, vec2<i32>>) -> vec4<f32> {
    var size_4: vec2<i32>;
    var start: vec2<i32>;
    var end: vec2<i32>;
    var most_1: vec2<f32>;
    var pixels_2: vec2<f32>;
    var y_1: i32;
    var x_1: i32;
    var a: vec2<f32>;
    var param_16: vec2<i32>;
    var param_17: vec2<f32>;
    var b: vec2<f32>;
    var param_18: vec2<i32>;
    var param_19: vec2<f32>;
    var c_6: vec2<f32>;
    var param_20: vec2<i32>;
    var param_21: vec2<f32>;
    var d_1: vec2<f32>;
    var param_22: vec2<i32>;
    var param_23: vec2<f32>;
    var param_24: vec2<i32>;
    var param_25: vec2<f32>;
    var steps: vec2<f32>;

    let _e98 = textureDimensions(motionVectorsTexture, 0i);
    size_4 = vec2<i32>(_e98);
    let _e100 = (*tile);
    start = (_e100 * vec2(32i));
    let _e103 = start;
    let _e106 = size_4;
    end = min((_e103 + vec2(32i)), _e106);
    most_1 = vec2<f32>(0f, 0f);
    let _e108 = size_4;
    pixels_2 = (vec2<f32>(_e108) * 0.5f);
    let _e112 = start[1u];
    y_1 = _e112;
    loop {
        let _e113 = y_1;
        let _e115 = end[1u];
        if (_e113 < _e115) {
            let _e118 = start[0u];
            x_1 = _e118;
            loop {
                let _e119 = x_1;
                let _e122 = end[0u];
                if ((_e119 + 3i) < _e122) {
                    let _e124 = x_1;
                    let _e125 = y_1;
                    param_16 = vec2<i32>(_e124, _e125);
                    let _e127 = pixels_2;
                    param_17 = _e127;
                    let _e128 = speeds_u0028_vi2_u003b_vf2_u003b((&param_16), (&param_17));
                    a = _e128;
                    let _e129 = x_1;
                    let _e131 = y_1;
                    param_18 = vec2<i32>((_e129 + 1i), _e131);
                    let _e133 = pixels_2;
                    param_19 = _e133;
                    let _e134 = speeds_u0028_vi2_u003b_vf2_u003b((&param_18), (&param_19));
                    b = _e134;
                    let _e135 = x_1;
                    let _e137 = y_1;
                    param_20 = vec2<i32>((_e135 + 2i), _e137);
                    let _e139 = pixels_2;
                    param_21 = _e139;
                    let _e140 = speeds_u0028_vi2_u003b_vf2_u003b((&param_20), (&param_21));
                    c_6 = _e140;
                    let _e141 = x_1;
                    let _e143 = y_1;
                    param_22 = vec2<i32>((_e141 + 3i), _e143);
                    let _e145 = pixels_2;
                    param_23 = _e145;
                    let _e146 = speeds_u0028_vi2_u003b_vf2_u003b((&param_22), (&param_23));
                    d_1 = _e146;
                    let _e147 = most_1;
                    let _e148 = a;
                    let _e149 = b;
                    let _e151 = c_6;
                    let _e152 = d_1;
                    most_1 = max(_e147, max(max(_e148, _e149), max(_e151, _e152)));
                    continue;
                } else {
                    break;
                }
                continuing {
                    let _e156 = x_1;
                    x_1 = (_e156 + 4i);
                }
            }
            loop {
                let _e158 = x_1;
                let _e160 = end[0u];
                if (_e158 < _e160) {
                    let _e162 = most_1;
                    let _e163 = x_1;
                    let _e164 = y_1;
                    param_24 = vec2<i32>(_e163, _e164);
                    let _e166 = pixels_2;
                    param_25 = _e166;
                    let _e167 = speeds_u0028_vi2_u003b_vf2_u003b((&param_24), (&param_25));
                    most_1 = max(_e162, _e167);
                    continue;
                } else {
                    break;
                }
                continuing {
                    let _e169 = x_1;
                    x_1 = (_e169 + 1i);
                }
            }
            continue;
        } else {
            break;
        }
        continuing {
            let _e171 = y_1;
            y_1 = (_e171 + 1i);
        }
    }
    let _e173 = most_1;
    steps = min((ceil(((_e173 / vec2(16f)) * 255f)) + vec2(0.25f)), vec2(255f));
    let _e182 = steps;
    let _e185 = most_1;
    let _e187 = select(vec2<f32>(0f, 0f), (_e182 / vec2(255f)), (_e185 > vec2<f32>(0f, 0f)));
    return vec4<f32>(_e187.x, _e187.y, 0f, 1f);
}

fn main_1() {
    var param_26: vec2<i32>;
    var size_5: vec2<i32>;
    var param_27: vec2<f32>;
    var param_28: vec2<i32>;
    var p_4: vec2<i32>;
    var current: vec4<f32>;
    var m1_: vec3<f32>;
    var m2_: vec3<f32>;
    var low_2: vec3<f32>;
    var high_2: vec3<f32>;
    var pixels_3: vec2<f32>;
    var moving: f32;
    var nearest_1: f32;
    var closest: vec2<i32>;
    var y_2: i32;
    var x_2: i32;
    var q_1: vec2<i32>;
    var c_7: vec3<f32>;
    var param_29: vec2<i32>;
    var param_30: vec2<i32>;
    var m_2: vec4<f32>;
    var param_31: vec4<f32>;
    var param_32: vec2<f32>;
    var motion_1: vec4<f32>;
    var uv_2: vec2<f32>;
    var previous: vec2<f32>;
    var now_1: vec3<f32>;
    var param_33: vec3<f32>;
    var mean: vec3<f32>;
    var deviation: vec3<f32>;
    var raw: vec3<f32>;
    var param_34: vec2<f32>;
    var param_35: vec2<f32>;
    var param_36: vec3<f32>;
    var param_37: vec3<f32>;
    var past_1: vec3<f32>;
    var param_38: vec3<f32>;
    var param_39: vec3<f32>;
    var param_40: vec3<f32>;
    var origin: vec2<i32>;
    var around: vec2<f32>;
    var param_41: vec2<i32>;
    var param_42: vec2<i32>;
    var y_3: i32;
    var x_3: i32;
    var m_3: vec4<f32>;
    var param_43: vec4<f32>;
    var param_44: vec2<f32>;
    var ring: i32;
    var radius: f32;
    var k: i32;
    var angle: f32;
    var offset_1: vec2<i32>;
    var m_4: vec4<f32>;
    var n: vec4<f32>;
    var result: vec3<f32>;
    var param_45: vec3<f32>;
    var param_46: vec3<f32>;
    var param_47: vec3<f32>;
    var phi_1143_: bool;
    var phi_1196_: bool;
    var phi_1203_: bool;
    var phi_1210_: bool;
    var phi_1286_: bool;
    var phi_1298_: bool;
    var phi_1454_: bool;
    var phi_1470_: bool;

    let _e135 = blend_1[3u];
    if (_e135 > 1.5f) {
        let _e137 = gl_FragCoord_1;
        param_26 = vec2<i32>(_e137.xy);
        let _e140 = motionTile_u0028_vi2_u003b((&param_26));
        pixel = _e140;
        return;
    }
    let _e141 = textureDimensions(sceneColorTexture, 0i);
    size_5 = vec2<i32>(_e141);
    let _e144 = blend_1[3u];
    if (_e144 > 0.5f) {
        let _e146 = texCoord_1;
        param_27 = _e146;
        let _e147 = size_5;
        param_28 = _e147;
        let _e148 = reconstruct_u0028_vf2_u003b_vi2_u003b((&param_27), (&param_28));
        pixel = _e148;
        return;
    }
    let _e149 = gl_FragCoord_1;
    p_4 = vec2<i32>(_e149.xy);
    let _e152 = p_4;
    let _e153 = textureLoad(sceneColorTexture, _e152, 0i);
    current = _e153;
    let _e155 = blend_1[2u];
    if (_e155 > 0.5f) {
        let _e157 = current;
        pixel = _e157;
        return;
    }
    m1_ = vec3<f32>(0f, 0f, 0f);
    m2_ = vec3<f32>(0f, 0f, 0f);
    low_2 = vec3<f32>(1000000000f, 1000000000f, 1000000000f);
    high_2 = vec3<f32>(-1000000000f, -1000000000f, -1000000000f);
    let _e158 = size_5;
    pixels_3 = (vec2<f32>(_e158) * 0.5f);
    moving = 0f;
    nearest_1 = -1f;
    let _e161 = p_4;
    closest = _e161;
    y_2 = -1i;
    loop {
        let _e162 = y_2;
        if (_e162 <= 1i) {
            x_2 = -1i;
            loop {
                let _e164 = x_2;
                if (_e164 <= 1i) {
                    let _e166 = p_4;
                    let _e167 = x_2;
                    let _e168 = y_2;
                    q_1 = (_e166 + vec2<i32>(_e167, _e168));
                    let _e171 = q_1;
                    param_29 = _e171;
                    let _e172 = size_5;
                    param_30 = _e172;
                    let _e173 = neighbor_u0028_vi2_u003b_vi2_u003b((&param_29), (&param_30));
                    c_7 = _e173;
                    let _e174 = c_7;
                    let _e175 = m1_;
                    m1_ = (_e175 + _e174);
                    let _e177 = c_7;
                    let _e178 = c_7;
                    let _e180 = m2_;
                    m2_ = (_e180 + (_e177 * _e178));
                    let _e182 = low_2;
                    let _e183 = c_7;
                    low_2 = min(_e182, _e183);
                    let _e185 = high_2;
                    let _e186 = c_7;
                    high_2 = max(_e185, _e186);
                    let _e188 = q_1;
                    let _e189 = size_5;
                    let _e193 = textureLoad(motionVectorsTexture, clamp(_e188, vec2<i32>(0i, 0i), (_e189 - vec2(1i))), 0i);
                    m_2 = _e193;
                    let _e194 = moving;
                    let _e195 = m_2;
                    param_31 = _e195;
                    let _e196 = pixels_3;
                    param_32 = _e196;
                    let _e197 = speed_u0028_vf4_u003b_vf2_u003b((&param_31), (&param_32));
                    moving = max(_e194, _e197);
                    let _e200 = m_2[3u];
                    let _e201 = (_e200 > 0f);
                    phi_1143_ = _e201;
                    if _e201 {
                        let _e203 = m_2[2u];
                        let _e204 = nearest_1;
                        phi_1143_ = (_e203 > _e204);
                    }
                    let _e207 = phi_1143_;
                    if _e207 {
                        let _e209 = m_2[2u];
                        nearest_1 = _e209;
                        let _e210 = q_1;
                        let _e211 = size_5;
                        closest = clamp(_e210, vec2<i32>(0i, 0i), (_e211 - vec2(1i)));
                    }
                    continue;
                } else {
                    break;
                }
                continuing {
                    let _e215 = x_2;
                    x_2 = (_e215 + 1i);
                }
            }
            continue;
        } else {
            break;
        }
        continuing {
            let _e217 = y_2;
            y_2 = (_e217 + 1i);
        }
    }
    let _e219 = closest;
    let _e220 = textureLoad(motionVectorsTexture, _e219, 0i);
    motion_1 = _e220;
    let _e221 = p_4;
    let _e225 = size_5;
    uv_2 = ((vec2<f32>(_e221) + vec2(0.5f)) / vec2<f32>(_e225));
    let _e228 = uv_2;
    let _e229 = motion_1;
    let _e233 = motion_1[3u];
    previous = (_e228 - ((_e229.xy * vec2<f32>(0.5f, -0.5f)) * step(0.75f, _e233)));
    let _e237 = current;
    param_33 = max(_e237.xyz, vec3<f32>(0f, 0f, 0f));
    let _e240 = toWeighted_u0028_vf3_u003b((&param_33));
    now_1 = _e240;
    let _e242 = motion_1[3u];
    let _e243 = (_e242 > 0f);
    phi_1196_ = _e243;
    if _e243 {
        let _e245 = motion_1[3u];
        phi_1196_ = (_e245 < 0.75f);
    }
    let _e248 = phi_1196_;
    phi_1203_ = _e248;
    if !(_e248) {
        let _e250 = previous;
        phi_1203_ = any((_e250 < vec2<f32>(0f, 0f)));
    }
    let _e254 = phi_1203_;
    phi_1210_ = _e254;
    if !(_e254) {
        let _e256 = previous;
        phi_1210_ = any((_e256 > vec2<f32>(1f, 1f)));
    }
    let _e260 = phi_1210_;
    if _e260 {
        let _e261 = current;
        pixel = _e261;
        return;
    }
    let _e262 = m1_;
    mean = (_e262 / vec3(9f));
    let _e265 = m2_;
    let _e268 = mean;
    let _e269 = mean;
    deviation = sqrt(max(((_e265 / vec3(9f)) - (_e268 * _e269)), vec3<f32>(0f, 0f, 0f)));
    let _e274 = low_2;
    let _e275 = mean;
    let _e276 = deviation;
    low_2 = max(_e274, (_e275 - (_e276 * 1.25f)));
    let _e280 = high_2;
    let _e281 = mean;
    let _e282 = deviation;
    high_2 = min(_e280, (_e281 + (_e282 * 1.25f)));
    let _e286 = size_5;
    let _e288 = previous;
    param_34 = _e288;
    param_35 = vec2<f32>(_e286);
    let _e289 = history_u0028_vf2_u003b_vf2_u003b((&param_34), (&param_35));
    param_36 = _e289;
    let _e290 = toWeighted_u0028_vf3_u003b((&param_36));
    param_37 = _e290;
    let _e291 = toYCoCg_u0028_vf3_u003b((&param_37));
    raw = _e291;
    let _e292 = raw;
    param_38 = _e292;
    let _e293 = low_2;
    param_39 = _e293;
    let _e294 = high_2;
    param_40 = _e294;
    let _e295 = clipToBox_u0028_vf3_u003b_vf3_u003b_vf3_u003b((&param_38), (&param_39), (&param_40));
    past_1 = _e295;
    let _e296 = nearest_1;
    let _e298 = moving;
    let _e300 = ((_e296 < 0.9f) && (_e298 < 0.25f));
    phi_1286_ = _e300;
    if _e300 {
        let _e301 = previous;
        let _e302 = size_5;
        let _e306 = size_5;
        let _e310 = textureLoad(previousMotionTexture, clamp(vec2<i32>((_e301 * vec2<f32>(_e302))), vec2<i32>(0i, 0i), (_e306 - vec2(1i))), 0i);
        phi_1286_ = (_e310.z >= 0.9f);
    }
    let _e314 = phi_1286_;
    if _e314 {
        moving = 1f;
    }
    let _e315 = moving;
    let _e316 = (_e315 < 0.25f);
    phi_1298_ = _e316;
    if _e316 {
        let _e317 = raw;
        let _e318 = past_1;
        phi_1298_ = any((_e317 != _e318));
    }
    let _e322 = phi_1298_;
    if _e322 {
        let _e323 = previous;
        let _e324 = size_5;
        origin = vec2<i32>((_e323 * vec2<f32>(_e324)));
        let _e328 = p_4;
        param_41 = _e328;
        let _e329 = size_5;
        param_42 = _e329;
        let _e330 = motionNear_u0028_vi2_u003b_vi2_u003b((&param_41), (&param_42));
        around = _e330;
        let _e332 = around[1u];
        let _e333 = moving;
        if (_e332 > _e333) {
            y_3 = -1i;
            loop {
                let _e335 = y_3;
                if (_e335 <= 1i) {
                    x_3 = -1i;
                    loop {
                        let _e337 = x_3;
                        if (_e337 <= 1i) {
                            let _e339 = origin;
                            let _e340 = x_3;
                            let _e341 = y_3;
                            let _e344 = size_5;
                            let _e348 = textureLoad(previousMotionTexture, clamp((_e339 + vec2<i32>(_e340, _e341)), vec2<i32>(0i, 0i), (_e344 - vec2(1i))), 0i);
                            m_3 = _e348;
                            let _e349 = moving;
                            let _e350 = m_3;
                            param_43 = _e350;
                            let _e351 = pixels_3;
                            param_44 = _e351;
                            let _e352 = speed_u0028_vf4_u003b_vf2_u003b((&param_43), (&param_44));
                            moving = max(_e349, _e352);
                            continue;
                        } else {
                            break;
                        }
                        continuing {
                            let _e354 = x_3;
                            x_3 = (_e354 + 1i);
                        }
                    }
                    continue;
                } else {
                    break;
                }
                continuing {
                    let _e356 = y_3;
                    y_3 = (_e356 + 1i);
                }
            }
        }
        ring = 0i;
        loop {
            let _e358 = ring;
            let _e360 = moving;
            if ((_e358 < 3i) && (_e360 < 0.25f)) {
                let _e363 = ring;
                radius = (3f * f32((1i << u32(_e363))));
                let _e369 = around[0u];
                let _e371 = around[1u];
                let _e373 = radius;
                if (max(_e369, _e371) < (_e373 - 2f)) {
                    break;
                }
                k = 0i;
                loop {
                    let _e376 = k;
                    let _e378 = moving;
                    if ((_e376 < 16i) && (_e378 < 0.25f)) {
                        let _e381 = k;
                        angle = (f32(_e381) * 0.3926991f);
                        let _e384 = angle;
                        let _e386 = angle;
                        let _e389 = radius;
                        offset_1 = vec2<i32>(round((vec2<f32>(cos(_e384), sin(_e386)) * _e389)));
                        let _e393 = p_4;
                        let _e394 = offset_1;
                        let _e396 = size_5;
                        let _e400 = textureLoad(motionVectorsTexture, clamp((_e393 + _e394), vec2<i32>(0i, 0i), (_e396 - vec2(1i))), 0i);
                        m_4 = _e400;
                        let _e401 = origin;
                        let _e402 = offset_1;
                        let _e404 = size_5;
                        let _e408 = textureLoad(previousMotionTexture, clamp((_e401 + _e402), vec2<i32>(0i, 0i), (_e404 - vec2(1i))), 0i);
                        n = _e408;
                        let _e410 = m_4[3u];
                        let _e411 = (_e410 > 0.75f);
                        phi_1454_ = _e411;
                        if _e411 {
                            let _e412 = m_4;
                            let _e414 = pixels_3;
                            let _e417 = radius;
                            phi_1454_ = (length((_e412.xy * _e414)) >= (_e417 - 2f));
                        }
                        let _e421 = phi_1454_;
                        if _e421 {
                            moving = 1f;
                        }
                        let _e423 = n[3u];
                        let _e424 = (_e423 > 0.75f);
                        phi_1470_ = _e424;
                        if _e424 {
                            let _e425 = n;
                            let _e427 = pixels_3;
                            let _e430 = radius;
                            phi_1470_ = (length((_e425.xy * _e427)) >= (_e430 - 2f));
                        }
                        let _e434 = phi_1470_;
                        if _e434 {
                            moving = 1f;
                        }
                        continue;
                    } else {
                        break;
                    }
                    continuing {
                        let _e435 = k;
                        k = (_e435 + 1i);
                    }
                }
                continue;
            } else {
                break;
            }
            continuing {
                let _e437 = ring;
                ring = (_e437 + 1i);
            }
        }
    }
    let _e439 = raw;
    let _e440 = past_1;
    let _e441 = moving;
    past_1 = mix(_e439, _e440, vec3(mix(0.5f, 1f, clamp((_e441 / 0.25f), 0f, 1f))));
    let _e447 = now_1;
    param_45 = _e447;
    let _e448 = toYCoCg_u0028_vf3_u003b((&param_45));
    let _e449 = past_1;
    let _e451 = blend_1[0u];
    result = mix(_e448, _e449, vec3(_e451));
    let _e454 = result;
    param_46 = _e454;
    let _e455 = fromYCoCg_u0028_vf3_u003b((&param_46));
    param_47 = _e455;
    let _e456 = fromWeighted_u0028_vf3_u003b((&param_47));
    let _e457 = max(_e456, vec3<f32>(0f, 0f, 0f));
    let _e459 = current[3u];
    pixel = vec4<f32>(_e457.x, _e457.y, _e457.z, _e459);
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
