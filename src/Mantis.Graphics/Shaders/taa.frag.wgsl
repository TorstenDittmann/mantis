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
    var phi_172_: bool;

    let _e77 = (*m);
    let _e79 = (*pixels);
    let _e83 = (*m)[3u];
    let _e87 = (*m)[3u];
    let _e88 = (_e87 > 0f);
    phi_172_ = _e88;
    if _e88 {
        let _e90 = (*m)[3u];
        phi_172_ = (_e90 < 0.75f);
    }
    let _e93 = phi_172_;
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
    var grow: vec2<f32>;
    var lo: vec3<f32>;
    var hi: vec3<f32>;
    var wide: vec3<f32>;
    var sharp: vec3<f32>;
    var wideWeight: f32;
    var sharpWeight: f32;
    var closest: f32;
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
    var t: f32;
    var w: f32;
    var m_1: vec4<f32>;
    var now: vec3<f32>;
    var prev: vec2<f32>;
    var origin: vec2<i32>;
    var old: vec4<f32>;
    var changed: f32;
    var trust: f32;
    var apart: f32;
    var k: i32;
    var m_2: vec4<f32>;
    var past: vec3<f32>;
    var param_6: vec2<f32>;
    var param_7: vec2<f32>;
    var param_8: vec3<f32>;
    var param_9: vec3<f32>;
    var clipped: vec3<f32>;
    var fresh: f32;
    var reactive: f32;
    var keep: f32;
    var alpha: f32;
    var param_10: vec3<f32>;
    var param_11: vec3<f32>;
    var phi_783_: bool;
    var phi_823_: bool;
    var phi_824_: bool;
    var phi_830_: bool;
    var phi_837_: bool;

    let _e121 = (*uv_1);
    let _e122 = (*size_3);
    let _e125 = sampleOffset_1;
    pos = ((_e121 * vec2<f32>(_e122)) + _e125.xy);
    let _e128 = pos;
    p_2 = vec2<i32>(floor(_e128));
    let _e131 = textureDimensions(historyColorTexture, 0i);
    let _e134 = (*size_3);
    grow = (vec2<f32>(vec2<i32>(_e131)) / vec2<f32>(_e134));
    let _e138 = blend_1[2u];
    if (_e138 > 0.5f) {
        grow = vec2<f32>(2f, 2f);
    }
    lo = vec3<f32>(1000000000f, 1000000000f, 1000000000f);
    hi = vec3<f32>(-1000000000f, -1000000000f, -1000000000f);
    wide = vec3<f32>(0f, 0f, 0f);
    sharp = vec3<f32>(0f, 0f, 0f);
    wideWeight = 0f;
    sharpWeight = 0f;
    closest = 0f;
    motion = vec4<f32>(0f, 0f, 0f, 0f);
    nearest = -1f;
    y = -1i;
    loop {
        let _e140 = y;
        if (_e140 <= 1i) {
            x = -1i;
            loop {
                let _e142 = x;
                if (_e142 <= 1i) {
                    let _e144 = p_2;
                    let _e145 = x;
                    let _e146 = y;
                    q = (_e144 + vec2<i32>(_e145, _e146));
                    let _e149 = q;
                    let _e150 = (*size_3);
                    at = clamp(_e149, vec2<i32>(0i, 0i), (_e150 - vec2(1i)));
                    let _e154 = at;
                    param_4 = _e154;
                    let _e155 = (*size_3);
                    param_5 = _e155;
                    let _e156 = neighbor_u0028_vi2_u003b_vi2_u003b((&param_4), (&param_5));
                    c_5 = _e156;
                    let _e157 = lo;
                    let _e158 = c_5;
                    lo = min(_e157, _e158);
                    let _e160 = hi;
                    let _e161 = c_5;
                    hi = max(_e160, _e161);
                    let _e163 = q;
                    let _e167 = pos;
                    delta = ((vec2<f32>(_e163) + vec2(0.5f)) - _e167);
                    let _e169 = delta;
                    let _e170 = delta;
                    t = max(0f, (1f - (dot(_e169, _e170) / 2.25f)));
                    let _e175 = t;
                    let _e176 = t;
                    let _e178 = t;
                    w = ((_e175 * _e176) * _e178);
                    let _e180 = c_5;
                    let _e181 = w;
                    let _e183 = wide;
                    wide = (_e183 + (_e180 * _e181));
                    let _e185 = w;
                    let _e186 = wideWeight;
                    wideWeight = (_e186 + _e185);
                    let _e188 = grow;
                    let _e189 = delta;
                    delta = (_e189 * _e188);
                    let _e191 = delta;
                    let _e192 = delta;
                    w = exp((-2f * dot(_e191, _e192)));
                    let _e196 = c_5;
                    let _e197 = w;
                    let _e199 = sharp;
                    sharp = (_e199 + (_e196 * _e197));
                    let _e201 = w;
                    let _e202 = sharpWeight;
                    sharpWeight = (_e202 + _e201);
                    let _e204 = closest;
                    let _e205 = w;
                    closest = max(_e204, _e205);
                    let _e207 = at;
                    let _e208 = textureLoad(motionVectorsTexture, _e207, 0i);
                    m_1 = _e208;
                    let _e210 = m_1[3u];
                    let _e211 = (_e210 > 0f);
                    phi_783_ = _e211;
                    if _e211 {
                        let _e213 = m_1[2u];
                        let _e214 = nearest;
                        phi_783_ = (_e213 > _e214);
                    }
                    let _e217 = phi_783_;
                    if _e217 {
                        let _e218 = m_1;
                        motion = _e218;
                        let _e220 = m_1[2u];
                        nearest = _e220;
                    }
                    continue;
                } else {
                    break;
                }
                continuing {
                    let _e221 = x;
                    x = (_e221 + 1i);
                }
            }
            continue;
        } else {
            break;
        }
        continuing {
            let _e223 = y;
            y = (_e223 + 1i);
        }
    }
    let _e225 = wide;
    let _e226 = wideWeight;
    let _e230 = lo;
    let _e231 = hi;
    now = clamp((_e225 / vec3(max(_e226, 0.0001f))), _e230, _e231);
    let _e233 = (*uv_1);
    let _e234 = motion;
    prev = (_e233 - (_e234.xy * vec2<f32>(0.5f, -0.5f)));
    let _e239 = blend_1[2u];
    let _e240 = (_e239 < 0.5f);
    phi_824_ = _e240;
    if _e240 {
        let _e242 = motion[3u];
        let _e243 = (_e242 == 0f);
        phi_823_ = _e243;
        if !(_e243) {
            let _e246 = motion[3u];
            phi_823_ = (_e246 >= 0.75f);
        }
        let _e249 = phi_823_;
        phi_824_ = _e249;
    }
    let _e251 = phi_824_;
    phi_830_ = _e251;
    if _e251 {
        let _e252 = prev;
        phi_830_ = all((_e252 >= vec2<f32>(0f, 0f)));
    }
    let _e256 = phi_830_;
    phi_837_ = _e256;
    if _e256 {
        let _e257 = prev;
        phi_837_ = all((_e257 < vec2<f32>(1f, 1f)));
    }
    let _e261 = phi_837_;
    if _e261 {
        let _e262 = prev;
        let _e263 = (*size_3);
        origin = vec2<i32>((_e262 * vec2<f32>(_e263)));
        let _e267 = origin;
        let _e268 = textureLoad(previousMotionTexture, _e267, 0i);
        old = _e268;
        let _e269 = motion;
        let _e271 = old;
        let _e274 = (*size_3);
        changed = smoothstep(0.25f, 1.5f, length((((_e269.xy - _e271.xy) * vec2<f32>(_e274)) * 0.5f)));
        trust = 1f;
        let _e281 = old[3u];
        let _e284 = motion[3u];
        if ((_e281 > 0f) != (_e284 > 0f)) {
            changed = 1f;
        }
        let _e287 = changed;
        if (_e287 > 0f) {
            apart = 1f;
            k = 0i;
            loop {
                let _e289 = k;
                if (_e289 < 9i) {
                    let _e291 = origin;
                    let _e292 = k;
                    let _e301 = k;
                    let _e306 = (*size_3);
                    let _e310 = textureLoad(previousMotionTexture, clamp((_e291 + vec2<i32>(((_e292 - (i32(floor((f32(_e292) / f32(3i)))) * 3i)) - 1i), ((_e301 / 3i) - 1i))), vec2<i32>(0i, 0i), (_e306 - vec2(1i))), 0i);
                    m_2 = _e310;
                    let _e311 = apart;
                    let _e313 = m_2[2u];
                    let _e315 = motion[2u];
                    let _e319 = motion[2u];
                    apart = min(_e311, (abs((_e313 - _e315)) / max(_e319, 0.000001f)));
                    continue;
                } else {
                    break;
                }
                continuing {
                    let _e323 = k;
                    k = (_e323 + 1i);
                }
            }
            let _e325 = changed;
            let _e326 = apart;
            trust = (1f - (_e325 * smoothstep(0.03f, 0.12f, _e326)));
        }
        let _e330 = textureDimensions(historyColorTexture, 0i);
        let _e333 = prev;
        param_6 = _e333;
        param_7 = vec2<f32>(vec2<i32>(_e330));
        let _e334 = history_u0028_vf2_u003b_vf2_u003b((&param_6), (&param_7));
        param_8 = _e334;
        let _e335 = toWeighted_u0028_vf3_u003b((&param_8));
        param_9 = _e335;
        let _e336 = toYCoCg_u0028_vf3_u003b((&param_9));
        past = _e336;
        let _e337 = past;
        let _e338 = lo;
        let _e339 = hi;
        clipped = clamp(_e337, _e338, _e339);
        let _e342 = blend_1[0u];
        let _e344 = closest;
        fresh = ((1f - _e342) * mix(0.04f, 2.4f, _e344));
        let _e348 = past[0u];
        let _e350 = clipped[0u];
        reactive = smoothstep(0.04f, 0.2f, abs((_e348 - _e350)));
        let _e354 = fresh;
        let _e357 = trust;
        let _e359 = reactive;
        keep = ((clamp((1f - _e354), 0f, 0.98f) * _e357) * (1f - _e359));
        let _e362 = now;
        let _e363 = sharp;
        let _e364 = sharpWeight;
        let _e368 = sharpWeight;
        let _e370 = trust;
        let _e372 = reactive;
        let _e377 = clipped;
        let _e378 = keep;
        now = mix(mix(_e362, (_e363 / vec3(max(_e364, 0.000001f))), vec3(((step(0.00001f, _e368) * _e370) * (1f - _e372)))), _e377, vec3(_e378));
    }
    let _e381 = p_2;
    let _e382 = (*size_3);
    let _e386 = textureLoad(sceneColorTexture, clamp(_e381, vec2<i32>(0i, 0i), (_e382 - vec2(1i))), 0i);
    alpha = _e386.w;
    let _e388 = now;
    param_10 = _e388;
    let _e389 = fromYCoCg_u0028_vf3_u003b((&param_10));
    param_11 = _e389;
    let _e390 = fromWeighted_u0028_vf3_u003b((&param_11));
    let _e391 = max(_e390, vec3<f32>(0f, 0f, 0f));
    let _e392 = alpha;
    return vec4<f32>(_e391.x, _e391.y, _e391.z, _e392);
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

    let _e89 = textureDimensions(motionVectorsTexture, 0i);
    size_4 = vec2<i32>(_e89);
    let _e91 = (*tile);
    start = (_e91 * vec2(32i));
    let _e94 = start;
    let _e97 = size_4;
    end = min((_e94 + vec2(32i)), _e97);
    most_1 = vec2<f32>(0f, 0f);
    let _e99 = size_4;
    pixels_1 = (vec2<f32>(_e99) * 0.5f);
    let _e103 = start[1u];
    y_1 = _e103;
    loop {
        let _e104 = y_1;
        let _e106 = end[1u];
        if (_e104 < _e106) {
            let _e109 = start[0u];
            x_1 = _e109;
            loop {
                let _e110 = x_1;
                let _e112 = end[0u];
                if (_e110 < _e112) {
                    let _e114 = x_1;
                    let _e115 = y_1;
                    p_3 = vec2<i32>(_e114, _e115);
                    let _e117 = most_1;
                    let _e118 = p_3;
                    let _e119 = textureLoad(motionVectorsTexture, _e118, 0i);
                    param_12 = _e119;
                    let _e120 = pixels_1;
                    param_13 = _e120;
                    let _e121 = speed_u0028_vf4_u003b_vf2_u003b((&param_12), (&param_13));
                    let _e122 = p_3;
                    let _e123 = textureLoad(previousMotionTexture, _e122, 0i);
                    param_14 = _e123;
                    let _e124 = pixels_1;
                    param_15 = _e124;
                    let _e125 = speed_u0028_vf4_u003b_vf2_u003b((&param_14), (&param_15));
                    most_1 = max(_e117, vec2<f32>(_e121, _e125));
                    continue;
                } else {
                    break;
                }
                continuing {
                    let _e128 = x_1;
                    x_1 = (_e128 + 1i);
                }
            }
            continue;
        } else {
            break;
        }
        continuing {
            let _e130 = y_1;
            y_1 = (_e130 + 1i);
        }
    }
    let _e132 = most_1;
    steps = min((ceil(((_e132 / vec2(16f)) * 255f)) + vec2(0.25f)), vec2(255f));
    let _e141 = steps;
    let _e144 = most_1;
    let _e146 = select(vec2<f32>(0f, 0f), (_e141 / vec2(255f)), (_e144 > vec2<f32>(0f, 0f)));
    return vec4<f32>(_e146.x, _e146.y, 0f, 1f);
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
    var closest_1: vec2<i32>;
    var y_2: i32;
    var x_2: i32;
    var q_1: vec2<i32>;
    var c_6: vec3<f32>;
    var param_19: vec2<i32>;
    var param_20: vec2<i32>;
    var m_3: vec4<f32>;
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
    var origin_1: vec2<i32>;
    var around: vec2<f32>;
    var param_31: vec2<i32>;
    var param_32: vec2<i32>;
    var y_3: i32;
    var x_3: i32;
    var m_4: vec4<f32>;
    var param_33: vec4<f32>;
    var param_34: vec2<f32>;
    var ring: i32;
    var radius: f32;
    var k_1: i32;
    var angle: f32;
    var offset_1: vec2<i32>;
    var m_5: vec4<f32>;
    var n: vec4<f32>;
    var result: vec3<f32>;
    var param_35: vec3<f32>;
    var param_36: vec3<f32>;
    var param_37: vec3<f32>;
    var phi_1155_: bool;
    var phi_1208_: bool;
    var phi_1215_: bool;
    var phi_1222_: bool;
    var phi_1298_: bool;
    var phi_1310_: bool;
    var phi_1467_: bool;
    var phi_1483_: bool;

    let _e135 = blend_1[3u];
    if (_e135 > 1.5f) {
        let _e137 = gl_FragCoord_1;
        param_16 = vec2<i32>(_e137.xy);
        let _e140 = motionTile_u0028_vi2_u003b((&param_16));
        pixel = _e140;
        return;
    }
    let _e141 = textureDimensions(sceneColorTexture, 0i);
    size_5 = vec2<i32>(_e141);
    let _e144 = blend_1[3u];
    if (_e144 > 0.5f) {
        let _e146 = texCoord_1;
        param_17 = _e146;
        let _e147 = size_5;
        param_18 = _e147;
        let _e148 = reconstruct_u0028_vf2_u003b_vi2_u003b((&param_17), (&param_18));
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
    pixels_2 = (vec2<f32>(_e158) * 0.5f);
    moving = 0f;
    nearest_1 = -1f;
    let _e161 = p_4;
    closest_1 = _e161;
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
                    param_19 = _e171;
                    let _e172 = size_5;
                    param_20 = _e172;
                    let _e173 = neighbor_u0028_vi2_u003b_vi2_u003b((&param_19), (&param_20));
                    c_6 = _e173;
                    let _e174 = c_6;
                    let _e175 = m1_;
                    m1_ = (_e175 + _e174);
                    let _e177 = c_6;
                    let _e178 = c_6;
                    let _e180 = m2_;
                    m2_ = (_e180 + (_e177 * _e178));
                    let _e182 = low_2;
                    let _e183 = c_6;
                    low_2 = min(_e182, _e183);
                    let _e185 = high_2;
                    let _e186 = c_6;
                    high_2 = max(_e185, _e186);
                    let _e188 = q_1;
                    let _e189 = size_5;
                    let _e193 = textureLoad(motionVectorsTexture, clamp(_e188, vec2<i32>(0i, 0i), (_e189 - vec2(1i))), 0i);
                    m_3 = _e193;
                    let _e194 = moving;
                    let _e195 = m_3;
                    param_21 = _e195;
                    let _e196 = pixels_2;
                    param_22 = _e196;
                    let _e197 = speed_u0028_vf4_u003b_vf2_u003b((&param_21), (&param_22));
                    moving = max(_e194, _e197);
                    let _e200 = m_3[3u];
                    let _e201 = (_e200 > 0f);
                    phi_1155_ = _e201;
                    if _e201 {
                        let _e203 = m_3[2u];
                        let _e204 = nearest_1;
                        phi_1155_ = (_e203 > _e204);
                    }
                    let _e207 = phi_1155_;
                    if _e207 {
                        let _e209 = m_3[2u];
                        nearest_1 = _e209;
                        let _e210 = q_1;
                        let _e211 = size_5;
                        closest_1 = clamp(_e210, vec2<i32>(0i, 0i), (_e211 - vec2(1i)));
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
    let _e219 = closest_1;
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
    param_23 = max(_e237.xyz, vec3<f32>(0f, 0f, 0f));
    let _e240 = toWeighted_u0028_vf3_u003b((&param_23));
    now_1 = _e240;
    let _e242 = motion_1[3u];
    let _e243 = (_e242 > 0f);
    phi_1208_ = _e243;
    if _e243 {
        let _e245 = motion_1[3u];
        phi_1208_ = (_e245 < 0.75f);
    }
    let _e248 = phi_1208_;
    phi_1215_ = _e248;
    if !(_e248) {
        let _e250 = previous;
        phi_1215_ = any((_e250 < vec2<f32>(0f, 0f)));
    }
    let _e254 = phi_1215_;
    phi_1222_ = _e254;
    if !(_e254) {
        let _e256 = previous;
        phi_1222_ = any((_e256 > vec2<f32>(1f, 1f)));
    }
    let _e260 = phi_1222_;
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
    param_24 = _e288;
    param_25 = vec2<f32>(_e286);
    let _e289 = history_u0028_vf2_u003b_vf2_u003b((&param_24), (&param_25));
    param_26 = _e289;
    let _e290 = toWeighted_u0028_vf3_u003b((&param_26));
    param_27 = _e290;
    let _e291 = toYCoCg_u0028_vf3_u003b((&param_27));
    raw = _e291;
    let _e292 = raw;
    param_28 = _e292;
    let _e293 = low_2;
    param_29 = _e293;
    let _e294 = high_2;
    param_30 = _e294;
    let _e295 = clipToBox_u0028_vf3_u003b_vf3_u003b_vf3_u003b((&param_28), (&param_29), (&param_30));
    past_1 = _e295;
    let _e296 = nearest_1;
    let _e298 = moving;
    let _e300 = ((_e296 < 0.9f) && (_e298 < 0.25f));
    phi_1298_ = _e300;
    if _e300 {
        let _e301 = previous;
        let _e302 = size_5;
        let _e306 = size_5;
        let _e310 = textureLoad(previousMotionTexture, clamp(vec2<i32>((_e301 * vec2<f32>(_e302))), vec2<i32>(0i, 0i), (_e306 - vec2(1i))), 0i);
        phi_1298_ = (_e310.z >= 0.9f);
    }
    let _e314 = phi_1298_;
    if _e314 {
        moving = 1f;
    }
    let _e315 = moving;
    let _e316 = (_e315 < 0.25f);
    phi_1310_ = _e316;
    if _e316 {
        let _e317 = raw;
        let _e318 = past_1;
        phi_1310_ = any((_e317 != _e318));
    }
    let _e322 = phi_1310_;
    if _e322 {
        let _e323 = previous;
        let _e324 = size_5;
        origin_1 = vec2<i32>((_e323 * vec2<f32>(_e324)));
        let _e328 = p_4;
        param_31 = _e328;
        let _e329 = size_5;
        param_32 = _e329;
        let _e330 = motionNear_u0028_vi2_u003b_vi2_u003b((&param_31), (&param_32));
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
                            let _e339 = origin_1;
                            let _e340 = x_3;
                            let _e341 = y_3;
                            let _e344 = size_5;
                            let _e348 = textureLoad(previousMotionTexture, clamp((_e339 + vec2<i32>(_e340, _e341)), vec2<i32>(0i, 0i), (_e344 - vec2(1i))), 0i);
                            m_4 = _e348;
                            let _e349 = moving;
                            let _e350 = m_4;
                            param_33 = _e350;
                            let _e351 = pixels_2;
                            param_34 = _e351;
                            let _e352 = speed_u0028_vf4_u003b_vf2_u003b((&param_33), (&param_34));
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
                k_1 = 0i;
                loop {
                    let _e376 = k_1;
                    let _e378 = moving;
                    if ((_e376 < 16i) && (_e378 < 0.25f)) {
                        let _e381 = k_1;
                        angle = (f32(_e381) * 0.3926991f);
                        let _e384 = angle;
                        let _e386 = angle;
                        let _e389 = radius;
                        offset_1 = vec2<i32>(round((vec2<f32>(cos(_e384), sin(_e386)) * _e389)));
                        let _e393 = p_4;
                        let _e394 = offset_1;
                        let _e396 = size_5;
                        let _e400 = textureLoad(motionVectorsTexture, clamp((_e393 + _e394), vec2<i32>(0i, 0i), (_e396 - vec2(1i))), 0i);
                        m_5 = _e400;
                        let _e401 = origin_1;
                        let _e402 = offset_1;
                        let _e404 = size_5;
                        let _e408 = textureLoad(previousMotionTexture, clamp((_e401 + _e402), vec2<i32>(0i, 0i), (_e404 - vec2(1i))), 0i);
                        n = _e408;
                        let _e410 = m_5[3u];
                        let _e411 = (_e410 > 0.75f);
                        phi_1467_ = _e411;
                        if _e411 {
                            let _e412 = m_5;
                            let _e414 = pixels_2;
                            let _e417 = radius;
                            phi_1467_ = (length((_e412.xy * _e414)) >= (_e417 - 2f));
                        }
                        let _e421 = phi_1467_;
                        if _e421 {
                            moving = 1f;
                        }
                        let _e423 = n[3u];
                        let _e424 = (_e423 > 0.75f);
                        phi_1483_ = _e424;
                        if _e424 {
                            let _e425 = n;
                            let _e427 = pixels_2;
                            let _e430 = radius;
                            phi_1483_ = (length((_e425.xy * _e427)) >= (_e430 - 2f));
                        }
                        let _e434 = phi_1483_;
                        if _e434 {
                            moving = 1f;
                        }
                        continue;
                    } else {
                        break;
                    }
                    continuing {
                        let _e435 = k_1;
                        k_1 = (_e435 + 1i);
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
    param_35 = _e447;
    let _e448 = toYCoCg_u0028_vf3_u003b((&param_35));
    let _e449 = past_1;
    let _e451 = blend_1[0u];
    result = mix(_e448, _e449, vec3(_e451));
    let _e454 = result;
    param_36 = _e454;
    let _e455 = fromYCoCg_u0028_vf3_u003b((&param_36));
    param_37 = _e455;
    let _e456 = fromWeighted_u0028_vf3_u003b((&param_37));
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
