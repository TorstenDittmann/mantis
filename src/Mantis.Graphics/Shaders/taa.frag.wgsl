var<private> blend_1: vec4<f32>;
@group(2) @binding(0)
var sceneColorTexture: texture_2d<f32>;
@group(2) @binding(1)
var sceneColorSampler: sampler;
@group(2) @binding(2)
var historyColorTexture: texture_2d<f32>;
@group(2) @binding(3)
var historyColorSampler: sampler;
var<private> gl_FragCoord_1: vec4<f32>;
var<private> pixel: vec4<f32>;
@group(2) @binding(4)
var motionVectorsTexture: texture_2d<f32>;
@group(2) @binding(5)
var motionVectorsSampler: sampler;
@group(2) @binding(6)
var previousMotionTexture: texture_2d<f32>;
@group(2) @binding(7)
var previousMotionSampler: sampler;
var<private> texCoord_1: vec2<f32>;

fn luma_u0028_vf3_u003b(c: ptr<function, vec3<f32>>) -> f32 {
    let _e55 = (*c);
    return dot(_e55, vec3<f32>(0.2126f, 0.7152f, 0.0722f));
}

fn fromWeighted_u0028_vf3_u003b(c_1: ptr<function, vec3<f32>>) -> vec3<f32> {
    var param: vec3<f32>;

    let _e56 = (*c_1);
    let _e57 = (*c_1);
    param = _e57;
    let _e58 = luma_u0028_vf3_u003b((&param));
    let _e60 = blend_1[1u];
    return (_e56 / vec3(max((1f - (_e58 * _e60)), 0.0001f)));
}

fn fromYCoCg_u0028_vf3_u003b(c_2: ptr<function, vec3<f32>>) -> vec3<f32> {
    let _e56 = (*c_2)[0u];
    let _e58 = (*c_2)[1u];
    let _e61 = (*c_2)[2u];
    let _e64 = (*c_2)[0u];
    let _e66 = (*c_2)[2u];
    let _e69 = (*c_2)[0u];
    let _e71 = (*c_2)[1u];
    let _e74 = (*c_2)[2u];
    return vec3<f32>(((_e56 + _e58) - _e61), (_e64 + _e66), ((_e69 - _e71) - _e74));
}

fn clipToBox_u0028_vf3_u003b_vf3_u003b_vf3_u003b(value: ptr<function, vec3<f32>>, low: ptr<function, vec3<f32>>, high: ptr<function, vec3<f32>>) -> vec3<f32> {
    var center: vec3<f32>;
    var extent: vec3<f32>;
    var offset: vec3<f32>;
    var units: vec3<f32>;
    var largest: f32;
    var local: vec3<f32>;

    let _e63 = (*high);
    let _e64 = (*low);
    center = ((_e63 + _e64) * 0.5f);
    let _e67 = (*high);
    let _e68 = (*low);
    extent = (((_e67 - _e68) * 0.5f) + vec3(0.00001f));
    let _e73 = (*value);
    let _e74 = center;
    offset = (_e73 - _e74);
    let _e76 = offset;
    let _e77 = extent;
    units = abs((_e76 / _e77));
    let _e81 = units[0u];
    let _e83 = units[1u];
    let _e85 = units[2u];
    largest = max(_e81, max(_e83, _e85));
    let _e88 = largest;
    if (_e88 > 1f) {
        let _e90 = center;
        let _e91 = offset;
        let _e92 = largest;
        local = (_e90 + (_e91 / vec3(_e92)));
    } else {
        let _e96 = (*value);
        local = _e96;
    }
    let _e97 = local;
    return _e97;
}

fn toYCoCg_u0028_vf3_u003b(c_3: ptr<function, vec3<f32>>) -> vec3<f32> {
    let _e55 = (*c_3);
    let _e57 = (*c_3);
    let _e59 = (*c_3);
    return vec3<f32>(dot(_e55, vec3<f32>(0.25f, 0.5f, 0.25f)), dot(_e57, vec3<f32>(0.5f, 0f, -0.5f)), dot(_e59, vec3<f32>(-0.25f, 0.5f, -0.25f)));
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

    let _e69 = (*uv);
    let _e70 = (*size);
    position = (_e69 * _e70);
    let _e72 = position;
    center_1 = (floor((_e72 - vec2(0.5f))) + vec2(0.5f));
    let _e78 = position;
    let _e79 = center_1;
    f = (_e78 - _e79);
    let _e81 = f;
    let _e82 = f;
    let _e83 = f;
    w0_ = (_e81 * (vec2(-0.5f) + (_e82 * (vec2(1f) - (_e83 * 0.5f)))));
    let _e91 = f;
    let _e92 = f;
    let _e94 = f;
    w1_ = (vec2(1f) + ((_e91 * _e92) * (vec2(-2.5f) + (_e94 * 1.5f))));
    let _e101 = f;
    let _e102 = f;
    let _e103 = f;
    w2_ = (_e101 * (vec2(0.5f) + (_e102 * (vec2(2f) - (_e103 * 1.5f)))));
    let _e111 = f;
    let _e112 = f;
    let _e114 = f;
    w3_ = ((_e111 * _e112) * (vec2(-0.5f) + (_e114 * 0.5f)));
    let _e119 = w1_;
    let _e120 = w2_;
    w12_ = (_e119 + _e120);
    let _e122 = center_1;
    let _e125 = (*size);
    t0_ = ((_e122 - vec2(1f)) / _e125);
    let _e127 = center_1;
    let _e130 = (*size);
    t3_ = ((_e127 + vec2(2f)) / _e130);
    let _e132 = center_1;
    let _e133 = w2_;
    let _e134 = w12_;
    let _e137 = (*size);
    t12_ = ((_e132 + (_e133 / _e134)) / _e137);
    let _e140 = t12_[0u];
    let _e142 = t0_[1u];
    let _e144 = textureSample(historyColorTexture, historyColorSampler, vec2<f32>(_e140, _e142));
    let _e147 = w12_[0u];
    let _e149 = w0_[1u];
    let _e153 = t0_[0u];
    let _e155 = t12_[1u];
    let _e157 = textureSample(historyColorTexture, historyColorSampler, vec2<f32>(_e153, _e155));
    let _e160 = w0_[0u];
    let _e162 = w12_[1u];
    let _e166 = t12_;
    let _e167 = textureSample(historyColorTexture, historyColorSampler, _e166);
    let _e170 = w12_[0u];
    let _e172 = w12_[1u];
    let _e177 = t3_[0u];
    let _e179 = t12_[1u];
    let _e181 = textureSample(historyColorTexture, historyColorSampler, vec2<f32>(_e177, _e179));
    let _e184 = w3_[0u];
    let _e186 = w12_[1u];
    let _e191 = t12_[0u];
    let _e193 = t3_[1u];
    let _e195 = textureSample(historyColorTexture, historyColorSampler, vec2<f32>(_e191, _e193));
    let _e198 = w12_[0u];
    let _e200 = w3_[1u];
    sum = (((((_e144.xyz * (_e147 * _e149)) + (_e157.xyz * (_e160 * _e162))) + (_e167.xyz * (_e170 * _e172))) + (_e181.xyz * (_e184 * _e186))) + (_e195.xyz * (_e198 * _e200)));
    let _e205 = w12_[0u];
    let _e207 = w0_[1u];
    let _e210 = w0_[0u];
    let _e212 = w12_[1u];
    let _e216 = w12_[0u];
    let _e218 = w12_[1u];
    let _e222 = w3_[0u];
    let _e224 = w12_[1u];
    let _e228 = w12_[0u];
    let _e230 = w3_[1u];
    weight = (((((_e205 * _e207) + (_e210 * _e212)) + (_e216 * _e218)) + (_e222 * _e224)) + (_e228 * _e230));
    let _e233 = sum;
    let _e234 = weight;
    return max((_e233 / vec3(_e234)), vec3<f32>(0f, 0f, 0f));
}

fn toWeighted_u0028_vf3_u003b(c_4: ptr<function, vec3<f32>>) -> vec3<f32> {
    var param_1: vec3<f32>;

    let _e56 = (*c_4);
    let _e57 = (*c_4);
    param_1 = _e57;
    let _e58 = luma_u0028_vf3_u003b((&param_1));
    let _e60 = blend_1[1u];
    return (_e56 / vec3((1f + (_e58 * _e60))));
}

fn neighbor_u0028_vi2_u003b_vi2_u003b(p: ptr<function, vec2<i32>>, size_1: ptr<function, vec2<i32>>) -> vec3<f32> {
    var param_2: vec3<f32>;
    var param_3: vec3<f32>;

    let _e58 = (*p);
    let _e59 = (*size_1);
    let _e63 = textureLoad(sceneColorTexture, clamp(_e58, vec2<i32>(0i, 0i), (_e59 - vec2(1i))), 0i);
    param_2 = max(_e63.xyz, vec3<f32>(0f, 0f, 0f));
    let _e66 = toWeighted_u0028_vf3_u003b((&param_2));
    param_3 = _e66;
    let _e67 = toYCoCg_u0028_vf3_u003b((&param_3));
    return _e67;
}

fn main_1() {
    var size_2: vec2<i32>;
    var p_1: vec2<i32>;
    var current: vec4<f32>;
    var m1_: vec3<f32>;
    var m2_: vec3<f32>;
    var low_1: vec3<f32>;
    var high_1: vec3<f32>;
    var pixels: vec2<f32>;
    var moving: f32;
    var nearest: f32;
    var closest: vec2<i32>;
    var y: i32;
    var x: i32;
    var q: vec2<i32>;
    var c_5: vec3<f32>;
    var param_4: vec2<i32>;
    var param_5: vec2<i32>;
    var m: vec4<f32>;
    var motion: vec4<f32>;
    var uv_1: vec2<f32>;
    var previous: vec2<f32>;
    var now: vec3<f32>;
    var param_6: vec3<f32>;
    var mean: vec3<f32>;
    var deviation: vec3<f32>;
    var raw: vec3<f32>;
    var param_7: vec2<f32>;
    var param_8: vec2<f32>;
    var param_9: vec3<f32>;
    var param_10: vec3<f32>;
    var past: vec3<f32>;
    var param_11: vec3<f32>;
    var param_12: vec3<f32>;
    var param_13: vec3<f32>;
    var origin: vec2<i32>;
    var ring: i32;
    var radius: f32;
    var k: i32;
    var angle: f32;
    var offset_1: vec2<i32>;
    var m_1: vec4<f32>;
    var n: vec4<f32>;
    var y_1: i32;
    var x_1: i32;
    var m_2: vec4<f32>;
    var result: vec3<f32>;
    var param_14: vec3<f32>;
    var param_15: vec3<f32>;
    var param_16: vec3<f32>;
    var phi_534_: bool;
    var phi_549_: bool;
    var phi_603_: bool;
    var phi_612_: bool;
    var phi_620_: bool;
    var phi_758_: bool;
    var phi_774_: bool;
    var phi_830_: bool;

    let _e103 = textureDimensions(sceneColorTexture, 0i);
    size_2 = vec2<i32>(_e103);
    let _e105 = gl_FragCoord_1;
    p_1 = vec2<i32>(_e105.xy);
    let _e108 = p_1;
    let _e109 = textureLoad(sceneColorTexture, _e108, 0i);
    current = _e109;
    let _e111 = blend_1[2u];
    if (_e111 > 0.5f) {
        let _e113 = current;
        pixel = _e113;
        return;
    }
    m1_ = vec3<f32>(0f, 0f, 0f);
    m2_ = vec3<f32>(0f, 0f, 0f);
    low_1 = vec3<f32>(1000000000f, 1000000000f, 1000000000f);
    high_1 = vec3<f32>(-1000000000f, -1000000000f, -1000000000f);
    let _e114 = size_2;
    pixels = (vec2<f32>(_e114) * 0.5f);
    moving = 0f;
    nearest = 2f;
    let _e117 = p_1;
    closest = _e117;
    y = -1i;
    loop {
        let _e118 = y;
        if (_e118 <= 1i) {
            x = -1i;
            loop {
                let _e120 = x;
                if (_e120 <= 1i) {
                    let _e122 = p_1;
                    let _e123 = x;
                    let _e124 = y;
                    q = (_e122 + vec2<i32>(_e123, _e124));
                    let _e127 = q;
                    param_4 = _e127;
                    let _e128 = size_2;
                    param_5 = _e128;
                    let _e129 = neighbor_u0028_vi2_u003b_vi2_u003b((&param_4), (&param_5));
                    c_5 = _e129;
                    let _e130 = c_5;
                    let _e131 = m1_;
                    m1_ = (_e131 + _e130);
                    let _e133 = c_5;
                    let _e134 = c_5;
                    let _e136 = m2_;
                    m2_ = (_e136 + (_e133 * _e134));
                    let _e138 = low_1;
                    let _e139 = c_5;
                    low_1 = min(_e138, _e139);
                    let _e141 = high_1;
                    let _e142 = c_5;
                    high_1 = max(_e141, _e142);
                    let _e144 = q;
                    let _e145 = size_2;
                    let _e149 = textureLoad(motionVectorsTexture, clamp(_e144, vec2<i32>(0i, 0i), (_e145 - vec2(1i))), 0i);
                    m = _e149;
                    let _e150 = moving;
                    let _e151 = m;
                    let _e153 = pixels;
                    let _e157 = m[3u];
                    let _e161 = m[3u];
                    let _e162 = (_e161 > 0f);
                    phi_534_ = _e162;
                    if _e162 {
                        let _e164 = m[3u];
                        phi_534_ = (_e164 < 0.75f);
                    }
                    let _e167 = phi_534_;
                    moving = max(_e150, ((length((_e151.xy * _e153)) * step(0.75f, _e157)) + (select(0f, 1f, _e167) * 4f)));
                    let _e173 = m[3u];
                    let _e174 = (_e173 > 0f);
                    phi_549_ = _e174;
                    if _e174 {
                        let _e176 = m[2u];
                        let _e177 = nearest;
                        phi_549_ = (_e176 < _e177);
                    }
                    let _e180 = phi_549_;
                    if _e180 {
                        let _e182 = m[2u];
                        nearest = _e182;
                        let _e183 = q;
                        let _e184 = size_2;
                        closest = clamp(_e183, vec2<i32>(0i, 0i), (_e184 - vec2(1i)));
                    }
                    continue;
                } else {
                    break;
                }
                continuing {
                    let _e188 = x;
                    x = (_e188 + 1i);
                }
            }
            continue;
        } else {
            break;
        }
        continuing {
            let _e190 = y;
            y = (_e190 + 1i);
        }
    }
    let _e192 = closest;
    let _e193 = textureLoad(motionVectorsTexture, _e192, 0i);
    motion = _e193;
    let _e194 = p_1;
    let _e198 = size_2;
    uv_1 = ((vec2<f32>(_e194) + vec2(0.5f)) / vec2<f32>(_e198));
    let _e201 = uv_1;
    let _e202 = motion;
    let _e206 = motion[3u];
    previous = (_e201 - ((_e202.xy * vec2<f32>(0.5f, -0.5f)) * step(0.75f, _e206)));
    let _e210 = current;
    param_6 = max(_e210.xyz, vec3<f32>(0f, 0f, 0f));
    let _e213 = toWeighted_u0028_vf3_u003b((&param_6));
    now = _e213;
    let _e215 = motion[3u];
    let _e216 = (_e215 > 0f);
    phi_603_ = _e216;
    if _e216 {
        let _e218 = motion[3u];
        phi_603_ = (_e218 < 0.75f);
    }
    let _e221 = phi_603_;
    phi_612_ = _e221;
    if !(_e221) {
        let _e223 = previous;
        phi_612_ = any((_e223 < vec2<f32>(0f, 0f)));
    }
    let _e227 = phi_612_;
    phi_620_ = _e227;
    if !(_e227) {
        let _e229 = previous;
        phi_620_ = any((_e229 > vec2<f32>(1f, 1f)));
    }
    let _e233 = phi_620_;
    if _e233 {
        let _e234 = current;
        pixel = _e234;
        return;
    }
    let _e235 = m1_;
    mean = (_e235 / vec3(9f));
    let _e238 = m2_;
    let _e241 = mean;
    let _e242 = mean;
    deviation = sqrt(max(((_e238 / vec3(9f)) - (_e241 * _e242)), vec3<f32>(0f, 0f, 0f)));
    let _e247 = low_1;
    let _e248 = mean;
    let _e249 = deviation;
    low_1 = max(_e247, (_e248 - (_e249 * 1.25f)));
    let _e253 = high_1;
    let _e254 = mean;
    let _e255 = deviation;
    high_1 = min(_e253, (_e254 + (_e255 * 1.25f)));
    let _e259 = size_2;
    let _e261 = previous;
    param_7 = _e261;
    param_8 = vec2<f32>(_e259);
    let _e262 = history_u0028_vf2_u003b_vf2_u003b((&param_7), (&param_8));
    param_9 = _e262;
    let _e263 = toWeighted_u0028_vf3_u003b((&param_9));
    param_10 = _e263;
    let _e264 = toYCoCg_u0028_vf3_u003b((&param_10));
    raw = _e264;
    let _e265 = raw;
    param_11 = _e265;
    let _e266 = low_1;
    param_12 = _e266;
    let _e267 = high_1;
    param_13 = _e267;
    let _e268 = clipToBox_u0028_vf3_u003b_vf3_u003b_vf3_u003b((&param_11), (&param_12), (&param_13));
    past = _e268;
    let _e269 = previous;
    let _e270 = size_2;
    origin = vec2<i32>((_e269 * vec2<f32>(_e270)));
    ring = 0i;
    loop {
        let _e274 = ring;
        if (_e274 < 3i) {
            let _e276 = ring;
            radius = (3f * f32((1i << u32(_e276))));
            k = 0i;
            loop {
                let _e281 = k;
                if (_e281 < 16i) {
                    let _e283 = k;
                    angle = (f32(_e283) * 0.3926991f);
                    let _e286 = angle;
                    let _e288 = angle;
                    let _e291 = radius;
                    offset_1 = vec2<i32>(round((vec2<f32>(cos(_e286), sin(_e288)) * _e291)));
                    let _e295 = p_1;
                    let _e296 = offset_1;
                    let _e298 = size_2;
                    let _e302 = textureLoad(motionVectorsTexture, clamp((_e295 + _e296), vec2<i32>(0i, 0i), (_e298 - vec2(1i))), 0i);
                    m_1 = _e302;
                    let _e303 = origin;
                    let _e304 = offset_1;
                    let _e306 = size_2;
                    let _e310 = textureLoad(previousMotionTexture, clamp((_e303 + _e304), vec2<i32>(0i, 0i), (_e306 - vec2(1i))), 0i);
                    n = _e310;
                    let _e312 = m_1[3u];
                    let _e313 = (_e312 > 0.75f);
                    phi_758_ = _e313;
                    if _e313 {
                        let _e314 = m_1;
                        let _e316 = pixels;
                        let _e319 = radius;
                        phi_758_ = (length((_e314.xy * _e316)) >= (_e319 - 2f));
                    }
                    let _e323 = phi_758_;
                    if _e323 {
                        moving = 1f;
                    }
                    let _e325 = n[3u];
                    let _e326 = (_e325 > 0.75f);
                    phi_774_ = _e326;
                    if _e326 {
                        let _e327 = n;
                        let _e329 = pixels;
                        let _e332 = radius;
                        phi_774_ = (length((_e327.xy * _e329)) >= (_e332 - 2f));
                    }
                    let _e336 = phi_774_;
                    if _e336 {
                        moving = 1f;
                    }
                    continue;
                } else {
                    break;
                }
                continuing {
                    let _e337 = k;
                    k = (_e337 + 1i);
                }
            }
            continue;
        } else {
            break;
        }
        continuing {
            let _e339 = ring;
            ring = (_e339 + 1i);
        }
    }
    y_1 = -1i;
    loop {
        let _e341 = y_1;
        if (_e341 <= 1i) {
            x_1 = -1i;
            loop {
                let _e343 = x_1;
                if (_e343 <= 1i) {
                    let _e345 = origin;
                    let _e346 = x_1;
                    let _e347 = y_1;
                    let _e350 = size_2;
                    let _e354 = textureLoad(previousMotionTexture, clamp((_e345 + vec2<i32>(_e346, _e347)), vec2<i32>(0i, 0i), (_e350 - vec2(1i))), 0i);
                    m_2 = _e354;
                    let _e355 = moving;
                    let _e356 = m_2;
                    let _e358 = pixels;
                    let _e362 = m_2[3u];
                    let _e366 = m_2[3u];
                    let _e367 = (_e366 > 0f);
                    phi_830_ = _e367;
                    if _e367 {
                        let _e369 = m_2[3u];
                        phi_830_ = (_e369 < 0.75f);
                    }
                    let _e372 = phi_830_;
                    moving = max(_e355, ((length((_e356.xy * _e358)) * step(0.75f, _e362)) + (select(0f, 1f, _e372) * 4f)));
                    continue;
                } else {
                    break;
                }
                continuing {
                    let _e377 = x_1;
                    x_1 = (_e377 + 1i);
                }
            }
            continue;
        } else {
            break;
        }
        continuing {
            let _e379 = y_1;
            y_1 = (_e379 + 1i);
        }
    }
    let _e381 = raw;
    let _e382 = past;
    let _e383 = moving;
    past = mix(_e381, _e382, vec3(mix(0.5f, 1f, clamp((_e383 * 4f), 0f, 1f))));
    let _e389 = now;
    param_14 = _e389;
    let _e390 = toYCoCg_u0028_vf3_u003b((&param_14));
    let _e391 = past;
    let _e393 = blend_1[0u];
    result = mix(_e390, _e391, vec3(_e393));
    let _e396 = result;
    param_15 = _e396;
    let _e397 = fromYCoCg_u0028_vf3_u003b((&param_15));
    param_16 = _e397;
    let _e398 = fromWeighted_u0028_vf3_u003b((&param_16));
    let _e399 = max(_e398, vec3<f32>(0f, 0f, 0f));
    let _e401 = current[3u];
    pixel = vec4<f32>(_e399.x, _e399.y, _e399.z, _e401);
    return;
}

@fragment
fn main(@location(0) @interpolate(flat) blend: vec4<f32>, @builtin(position) gl_FragCoord: vec4<f32>, @location(1) texCoord: vec2<f32>) -> @location(0) vec4<f32> {
    blend_1 = blend;
    gl_FragCoord_1 = gl_FragCoord;
    texCoord_1 = texCoord;
    main_1();
    let _e7 = pixel;
    return _e7;
}
