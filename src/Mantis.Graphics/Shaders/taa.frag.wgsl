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
    let _e77 = (*c);
    return dot(_e77, vec3<f32>(0.2126f, 0.7152f, 0.0722f));
}

fn fromWeighted_u0028_vf3_u003b(c_1: ptr<function, vec3<f32>>) -> vec3<f32> {
    var param: vec3<f32>;

    let _e78 = (*c_1);
    let _e79 = (*c_1);
    param = _e79;
    let _e80 = luma_u0028_vf3_u003b((&param));
    let _e82 = blend_1[1u];
    return (_e78 / vec3(max((1f - (_e80 * _e82)), 0.0001f)));
}

fn fromYCoCg_u0028_vf3_u003b(c_2: ptr<function, vec3<f32>>) -> vec3<f32> {
    let _e78 = (*c_2)[0u];
    let _e80 = (*c_2)[1u];
    let _e83 = (*c_2)[2u];
    let _e86 = (*c_2)[0u];
    let _e88 = (*c_2)[2u];
    let _e91 = (*c_2)[0u];
    let _e93 = (*c_2)[1u];
    let _e96 = (*c_2)[2u];
    return vec3<f32>(((_e78 + _e80) - _e83), (_e86 + _e88), ((_e91 - _e93) - _e96));
}

fn motionNear_u0028_vi2_u003b_vi2_u003b(p: ptr<function, vec2<i32>>, size: ptr<function, vec2<i32>>) -> vec2<f32> {
    var low: vec2<i32>;
    var high: vec2<i32>;
    var most: vec2<f32>;

    let _e81 = (*p);
    let _e84 = (*size);
    low = (clamp((_e81 - vec2(13i)), vec2<i32>(0i, 0i), (_e84 - vec2(1i))) / vec2(32i));
    let _e90 = (*p);
    let _e93 = (*size);
    high = (clamp((_e90 + vec2(13i)), vec2<i32>(0i, 0i), (_e93 - vec2(1i))) / vec2(32i));
    let _e99 = low;
    let _e100 = textureLoad(motionTilesTexture, _e99, 0i);
    let _e102 = high;
    let _e103 = textureLoad(motionTilesTexture, _e102, 0i);
    let _e107 = low[0u];
    let _e109 = high[1u];
    let _e111 = textureLoad(motionTilesTexture, vec2<i32>(_e107, _e109), 0i);
    let _e114 = high[0u];
    let _e116 = low[1u];
    let _e118 = textureLoad(motionTilesTexture, vec2<i32>(_e114, _e116), 0i);
    most = max(max(_e100.xy, _e103.xy), max(_e111.xy, _e118.xy));
    let _e122 = most;
    return (_e122 * 16f);
}

fn clipToBox_u0028_vf3_u003b_vf3_u003b_vf3_u003b(value: ptr<function, vec3<f32>>, low_1: ptr<function, vec3<f32>>, high_1: ptr<function, vec3<f32>>) -> vec3<f32> {
    var center: vec3<f32>;
    var extent: vec3<f32>;
    var offset: vec3<f32>;
    var units: vec3<f32>;
    var largest: f32;
    var local: vec3<f32>;

    let _e85 = (*high_1);
    let _e86 = (*low_1);
    center = ((_e85 + _e86) * 0.5f);
    let _e89 = (*high_1);
    let _e90 = (*low_1);
    extent = (((_e89 - _e90) * 0.5f) + vec3(0.00001f));
    let _e95 = (*value);
    let _e96 = center;
    offset = (_e95 - _e96);
    let _e98 = offset;
    let _e99 = extent;
    units = abs((_e98 / _e99));
    let _e103 = units[0u];
    let _e105 = units[1u];
    let _e107 = units[2u];
    largest = max(_e103, max(_e105, _e107));
    let _e110 = largest;
    if (_e110 > 1f) {
        let _e112 = center;
        let _e113 = offset;
        let _e114 = largest;
        local = (_e112 + (_e113 / vec3(_e114)));
    } else {
        let _e118 = (*value);
        local = _e118;
    }
    let _e119 = local;
    return _e119;
}

fn toYCoCg_u0028_vf3_u003b(c_3: ptr<function, vec3<f32>>) -> vec3<f32> {
    let _e77 = (*c_3);
    let _e79 = (*c_3);
    let _e81 = (*c_3);
    return vec3<f32>(dot(_e77, vec3<f32>(0.25f, 0.5f, 0.25f)), dot(_e79, vec3<f32>(0.5f, 0f, -0.5f)), dot(_e81, vec3<f32>(-0.25f, 0.5f, -0.25f)));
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

    let _e91 = (*uv);
    let _e92 = (*size_1);
    position = (_e91 * _e92);
    let _e94 = position;
    center_1 = (floor((_e94 - vec2(0.5f))) + vec2(0.5f));
    let _e100 = position;
    let _e101 = center_1;
    f = (_e100 - _e101);
    let _e103 = f;
    let _e104 = f;
    let _e105 = f;
    w0_ = (_e103 * (vec2(-0.5f) + (_e104 * (vec2(1f) - (_e105 * 0.5f)))));
    let _e113 = f;
    let _e114 = f;
    let _e116 = f;
    w1_ = (vec2(1f) + ((_e113 * _e114) * (vec2(-2.5f) + (_e116 * 1.5f))));
    let _e123 = f;
    let _e124 = f;
    let _e125 = f;
    w2_ = (_e123 * (vec2(0.5f) + (_e124 * (vec2(2f) - (_e125 * 1.5f)))));
    let _e133 = f;
    let _e134 = f;
    let _e136 = f;
    w3_ = ((_e133 * _e134) * (vec2(-0.5f) + (_e136 * 0.5f)));
    let _e141 = w1_;
    let _e142 = w2_;
    w12_ = (_e141 + _e142);
    let _e144 = center_1;
    let _e147 = (*size_1);
    t0_ = ((_e144 - vec2(1f)) / _e147);
    let _e149 = center_1;
    let _e152 = (*size_1);
    t3_ = ((_e149 + vec2(2f)) / _e152);
    let _e154 = center_1;
    let _e155 = w2_;
    let _e156 = w12_;
    let _e159 = (*size_1);
    t12_ = ((_e154 + (_e155 / _e156)) / _e159);
    let _e162 = t12_[0u];
    let _e164 = t0_[1u];
    let _e166 = textureSample(historyColorTexture, historyColorSampler, vec2<f32>(_e162, _e164));
    let _e169 = w12_[0u];
    let _e171 = w0_[1u];
    let _e175 = t0_[0u];
    let _e177 = t12_[1u];
    let _e179 = textureSample(historyColorTexture, historyColorSampler, vec2<f32>(_e175, _e177));
    let _e182 = w0_[0u];
    let _e184 = w12_[1u];
    let _e188 = t12_;
    let _e189 = textureSample(historyColorTexture, historyColorSampler, _e188);
    let _e192 = w12_[0u];
    let _e194 = w12_[1u];
    let _e199 = t3_[0u];
    let _e201 = t12_[1u];
    let _e203 = textureSample(historyColorTexture, historyColorSampler, vec2<f32>(_e199, _e201));
    let _e206 = w3_[0u];
    let _e208 = w12_[1u];
    let _e213 = t12_[0u];
    let _e215 = t3_[1u];
    let _e217 = textureSample(historyColorTexture, historyColorSampler, vec2<f32>(_e213, _e215));
    let _e220 = w12_[0u];
    let _e222 = w3_[1u];
    sum = (((((_e166.xyz * (_e169 * _e171)) + (_e179.xyz * (_e182 * _e184))) + (_e189.xyz * (_e192 * _e194))) + (_e203.xyz * (_e206 * _e208))) + (_e217.xyz * (_e220 * _e222)));
    let _e227 = w12_[0u];
    let _e229 = w0_[1u];
    let _e232 = w0_[0u];
    let _e234 = w12_[1u];
    let _e238 = w12_[0u];
    let _e240 = w12_[1u];
    let _e244 = w3_[0u];
    let _e246 = w12_[1u];
    let _e250 = w12_[0u];
    let _e252 = w3_[1u];
    weight = (((((_e227 * _e229) + (_e232 * _e234)) + (_e238 * _e240)) + (_e244 * _e246)) + (_e250 * _e252));
    let _e255 = sum;
    let _e256 = weight;
    return max((_e255 / vec3(_e256)), vec3<f32>(0f, 0f, 0f));
}

fn toWeighted_u0028_vf3_u003b(c_4: ptr<function, vec3<f32>>) -> vec3<f32> {
    var param_1: vec3<f32>;

    let _e78 = (*c_4);
    let _e79 = (*c_4);
    param_1 = _e79;
    let _e80 = luma_u0028_vf3_u003b((&param_1));
    let _e82 = blend_1[1u];
    return (_e78 / vec3((1f + (_e80 * _e82))));
}

fn speed_u0028_vf4_u003b_vf2_u003b(m: ptr<function, vec4<f32>>, pixels: ptr<function, vec2<f32>>) -> f32 {
    var phi_172_: bool;

    let _e78 = (*m);
    let _e80 = (*pixels);
    let _e84 = (*m)[3u];
    let _e88 = (*m)[3u];
    let _e89 = (_e88 > 0f);
    phi_172_ = _e89;
    if _e89 {
        let _e91 = (*m)[3u];
        phi_172_ = (_e91 < 0.75f);
    }
    let _e94 = phi_172_;
    return ((length((_e78.xy * _e80)) * step(0.75f, _e84)) + (select(0f, 1f, _e94) * 4f));
}

fn neighbor_u0028_vi2_u003b_vi2_u003b(p_1: ptr<function, vec2<i32>>, size_2: ptr<function, vec2<i32>>) -> vec3<f32> {
    var param_2: vec3<f32>;
    var param_3: vec3<f32>;

    let _e80 = (*p_1);
    let _e81 = (*size_2);
    let _e85 = textureLoad(sceneColorTexture, clamp(_e80, vec2<i32>(0i, 0i), (_e81 - vec2(1i))), 0i);
    param_2 = max(_e85.xyz, vec3<f32>(0f, 0f, 0f));
    let _e88 = toWeighted_u0028_vf3_u003b((&param_2));
    param_3 = _e88;
    let _e89 = toYCoCg_u0028_vf3_u003b((&param_3));
    return _e89;
}

fn reconstruct_u0028_vf2_u003b_vi2_u003b(uv_1: ptr<function, vec2<f32>>, size_3: ptr<function, vec2<i32>>) -> vec4<f32> {
    var pos: vec2<f32>;
    var p_2: vec2<i32>;
    var grow: vec2<f32>;
    var lo: vec3<f32>;
    var hi: vec3<f32>;
    var wide: vec3<f32>;
    var sharp: vec3<f32>;
    var squares: vec3<f32>;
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
    var mean: vec3<f32>;
    var spread: vec3<f32>;
    var clipped: vec3<f32>;
    var fresh: f32;
    var reactive: f32;
    var keep: f32;
    var alpha: f32;
    var param_10: vec3<f32>;
    var param_11: vec3<f32>;
    var phi_791_: bool;
    var phi_831_: bool;
    var phi_832_: bool;
    var phi_838_: bool;
    var phi_845_: bool;

    let _e125 = (*uv_1);
    let _e126 = (*size_3);
    let _e129 = sampleOffset_1;
    pos = ((_e125 * vec2<f32>(_e126)) + _e129.xy);
    let _e132 = pos;
    p_2 = vec2<i32>(floor(_e132));
    let _e135 = textureDimensions(historyColorTexture, 0i);
    let _e138 = (*size_3);
    grow = (vec2<f32>(vec2<i32>(_e135)) / vec2<f32>(_e138));
    let _e142 = blend_1[2u];
    if (_e142 > 0.5f) {
        grow = vec2<f32>(2f, 2f);
    }
    lo = vec3<f32>(1000000000f, 1000000000f, 1000000000f);
    hi = vec3<f32>(-1000000000f, -1000000000f, -1000000000f);
    wide = vec3<f32>(0f, 0f, 0f);
    sharp = vec3<f32>(0f, 0f, 0f);
    squares = vec3<f32>(0f, 0f, 0f);
    wideWeight = 0f;
    sharpWeight = 0f;
    closest = 0f;
    motion = vec4<f32>(0f, 0f, 0f, 0f);
    nearest = -1f;
    y = -1i;
    loop {
        let _e144 = y;
        if (_e144 <= 1i) {
            x = -1i;
            loop {
                let _e146 = x;
                if (_e146 <= 1i) {
                    let _e148 = p_2;
                    let _e149 = x;
                    let _e150 = y;
                    q = (_e148 + vec2<i32>(_e149, _e150));
                    let _e153 = q;
                    let _e154 = (*size_3);
                    at = clamp(_e153, vec2<i32>(0i, 0i), (_e154 - vec2(1i)));
                    let _e158 = at;
                    param_4 = _e158;
                    let _e159 = (*size_3);
                    param_5 = _e159;
                    let _e160 = neighbor_u0028_vi2_u003b_vi2_u003b((&param_4), (&param_5));
                    c_5 = _e160;
                    let _e161 = lo;
                    let _e162 = c_5;
                    lo = min(_e161, _e162);
                    let _e164 = hi;
                    let _e165 = c_5;
                    hi = max(_e164, _e165);
                    let _e167 = q;
                    let _e171 = pos;
                    delta = ((vec2<f32>(_e167) + vec2(0.5f)) - _e171);
                    let _e173 = delta;
                    let _e174 = delta;
                    t = max(0f, (1f - (dot(_e173, _e174) / 2.25f)));
                    let _e179 = t;
                    let _e180 = t;
                    let _e182 = t;
                    w = ((_e179 * _e180) * _e182);
                    let _e184 = c_5;
                    let _e185 = w;
                    let _e187 = wide;
                    wide = (_e187 + (_e184 * _e185));
                    let _e189 = w;
                    let _e190 = wideWeight;
                    wideWeight = (_e190 + _e189);
                    let _e192 = c_5;
                    let _e193 = c_5;
                    let _e195 = w;
                    let _e197 = squares;
                    squares = (_e197 + ((_e192 * _e193) * _e195));
                    let _e199 = grow;
                    let _e200 = delta;
                    delta = (_e200 * _e199);
                    let _e202 = delta;
                    let _e203 = delta;
                    w = exp((-2f * dot(_e202, _e203)));
                    let _e207 = c_5;
                    let _e208 = w;
                    let _e210 = sharp;
                    sharp = (_e210 + (_e207 * _e208));
                    let _e212 = w;
                    let _e213 = sharpWeight;
                    sharpWeight = (_e213 + _e212);
                    let _e215 = closest;
                    let _e216 = w;
                    closest = max(_e215, _e216);
                    let _e218 = at;
                    let _e219 = textureLoad(motionVectorsTexture, _e218, 0i);
                    m_1 = _e219;
                    let _e221 = m_1[3u];
                    let _e222 = (_e221 > 0f);
                    phi_791_ = _e222;
                    if _e222 {
                        let _e224 = m_1[2u];
                        let _e225 = nearest;
                        phi_791_ = (_e224 > _e225);
                    }
                    let _e228 = phi_791_;
                    if _e228 {
                        let _e229 = m_1;
                        motion = _e229;
                        let _e231 = m_1[2u];
                        nearest = _e231;
                    }
                    continue;
                } else {
                    break;
                }
                continuing {
                    let _e232 = x;
                    x = (_e232 + 1i);
                }
            }
            continue;
        } else {
            break;
        }
        continuing {
            let _e234 = y;
            y = (_e234 + 1i);
        }
    }
    let _e236 = wide;
    let _e237 = wideWeight;
    let _e241 = lo;
    let _e242 = hi;
    now = clamp((_e236 / vec3(max(_e237, 0.0001f))), _e241, _e242);
    let _e244 = (*uv_1);
    let _e245 = motion;
    prev = (_e244 - (_e245.xy * vec2<f32>(0.5f, -0.5f)));
    let _e250 = blend_1[2u];
    let _e251 = (_e250 < 0.5f);
    phi_832_ = _e251;
    if _e251 {
        let _e253 = motion[3u];
        let _e254 = (_e253 == 0f);
        phi_831_ = _e254;
        if !(_e254) {
            let _e257 = motion[3u];
            phi_831_ = (_e257 >= 0.75f);
        }
        let _e260 = phi_831_;
        phi_832_ = _e260;
    }
    let _e262 = phi_832_;
    phi_838_ = _e262;
    if _e262 {
        let _e263 = prev;
        phi_838_ = all((_e263 >= vec2<f32>(0f, 0f)));
    }
    let _e267 = phi_838_;
    phi_845_ = _e267;
    if _e267 {
        let _e268 = prev;
        phi_845_ = all((_e268 < vec2<f32>(1f, 1f)));
    }
    let _e272 = phi_845_;
    if _e272 {
        let _e273 = prev;
        let _e274 = (*size_3);
        origin = vec2<i32>((_e273 * vec2<f32>(_e274)));
        let _e278 = origin;
        let _e279 = textureLoad(previousMotionTexture, _e278, 0i);
        old = _e279;
        let _e280 = motion;
        let _e282 = old;
        let _e285 = (*size_3);
        changed = smoothstep(0.25f, 1.5f, length((((_e280.xy - _e282.xy) * vec2<f32>(_e285)) * 0.5f)));
        trust = 1f;
        let _e292 = old[3u];
        let _e295 = motion[3u];
        if ((_e292 > 0f) != (_e295 > 0f)) {
            changed = 1f;
        }
        let _e298 = changed;
        if (_e298 > 0f) {
            apart = 1f;
            k = 0i;
            loop {
                let _e300 = k;
                if (_e300 < 9i) {
                    let _e302 = origin;
                    let _e303 = k;
                    let _e312 = k;
                    let _e317 = (*size_3);
                    let _e321 = textureLoad(previousMotionTexture, clamp((_e302 + vec2<i32>(((_e303 - (i32(floor((f32(_e303) / f32(3i)))) * 3i)) - 1i), ((_e312 / 3i) - 1i))), vec2<i32>(0i, 0i), (_e317 - vec2(1i))), 0i);
                    m_2 = _e321;
                    let _e322 = apart;
                    let _e324 = m_2[2u];
                    let _e326 = motion[2u];
                    let _e330 = motion[2u];
                    apart = min(_e322, (abs((_e324 - _e326)) / max(_e330, 0.000001f)));
                    continue;
                } else {
                    break;
                }
                continuing {
                    let _e334 = k;
                    k = (_e334 + 1i);
                }
            }
            let _e336 = changed;
            let _e337 = apart;
            trust = (1f - (_e336 * smoothstep(0.03f, 0.12f, _e337)));
        }
        let _e341 = textureDimensions(historyColorTexture, 0i);
        let _e344 = prev;
        param_6 = _e344;
        param_7 = vec2<f32>(vec2<i32>(_e341));
        let _e345 = history_u0028_vf2_u003b_vf2_u003b((&param_6), (&param_7));
        param_8 = _e345;
        let _e346 = toWeighted_u0028_vf3_u003b((&param_8));
        param_9 = _e346;
        let _e347 = toYCoCg_u0028_vf3_u003b((&param_9));
        past = _e347;
        let _e348 = wide;
        let _e349 = wideWeight;
        mean = (_e348 / vec3(max(_e349, 0.0001f)));
        let _e353 = squares;
        let _e354 = wideWeight;
        let _e358 = mean;
        let _e359 = mean;
        spread = (sqrt(max(((_e353 / vec3(max(_e354, 0.0001f))) - (_e358 * _e359)), vec3<f32>(0f, 0f, 0f))) * 2f);
        let _e365 = past;
        let _e366 = mean;
        let _e367 = spread;
        let _e369 = mean;
        let _e370 = spread;
        clipped = clamp(_e365, (_e366 - _e367), (_e369 + _e370));
        let _e374 = blend_1[0u];
        let _e376 = closest;
        fresh = ((1f - _e374) * mix(0.04f, 2.4f, _e376));
        let _e380 = past[0u];
        let _e382 = clipped[0u];
        reactive = smoothstep(0.04f, 0.2f, abs((_e380 - _e382)));
        let _e386 = fresh;
        let _e389 = trust;
        let _e391 = reactive;
        keep = ((clamp((1f - _e386), 0f, 0.98f) * _e389) * (1f - _e391));
        let _e394 = now;
        let _e395 = sharp;
        let _e396 = sharpWeight;
        let _e400 = sharpWeight;
        let _e402 = trust;
        let _e403 = reactive;
        let _e410 = clipped;
        let _e411 = keep;
        now = mix(mix(_e394, (_e395 / vec3(max(_e396, 0.000001f))), vec3((step(0.00001f, _e400) * smoothstep(0.2f, 0.7f, (_e402 * (1f - _e403)))))), _e410, vec3(_e411));
    }
    let _e414 = p_2;
    let _e415 = (*size_3);
    let _e419 = textureLoad(sceneColorTexture, clamp(_e414, vec2<i32>(0i, 0i), (_e415 - vec2(1i))), 0i);
    alpha = _e419.w;
    let _e421 = now;
    param_10 = _e421;
    let _e422 = fromYCoCg_u0028_vf3_u003b((&param_10));
    param_11 = _e422;
    let _e423 = fromWeighted_u0028_vf3_u003b((&param_11));
    let _e424 = max(_e423, vec3<f32>(0f, 0f, 0f));
    let _e425 = alpha;
    return vec4<f32>(_e424.x, _e424.y, _e424.z, _e425);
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

    let _e90 = textureDimensions(motionVectorsTexture, 0i);
    size_4 = vec2<i32>(_e90);
    let _e92 = (*tile);
    start = (_e92 * vec2(32i));
    let _e95 = start;
    let _e98 = size_4;
    end = min((_e95 + vec2(32i)), _e98);
    most_1 = vec2<f32>(0f, 0f);
    let _e100 = size_4;
    pixels_1 = (vec2<f32>(_e100) * 0.5f);
    let _e104 = start[1u];
    y_1 = _e104;
    loop {
        let _e105 = y_1;
        let _e107 = end[1u];
        if (_e105 < _e107) {
            let _e110 = start[0u];
            x_1 = _e110;
            loop {
                let _e111 = x_1;
                let _e113 = end[0u];
                if (_e111 < _e113) {
                    let _e115 = x_1;
                    let _e116 = y_1;
                    p_3 = vec2<i32>(_e115, _e116);
                    let _e118 = most_1;
                    let _e119 = p_3;
                    let _e120 = textureLoad(motionVectorsTexture, _e119, 0i);
                    param_12 = _e120;
                    let _e121 = pixels_1;
                    param_13 = _e121;
                    let _e122 = speed_u0028_vf4_u003b_vf2_u003b((&param_12), (&param_13));
                    let _e123 = p_3;
                    let _e124 = textureLoad(previousMotionTexture, _e123, 0i);
                    param_14 = _e124;
                    let _e125 = pixels_1;
                    param_15 = _e125;
                    let _e126 = speed_u0028_vf4_u003b_vf2_u003b((&param_14), (&param_15));
                    most_1 = max(_e118, vec2<f32>(_e122, _e126));
                    continue;
                } else {
                    break;
                }
                continuing {
                    let _e129 = x_1;
                    x_1 = (_e129 + 1i);
                }
            }
            continue;
        } else {
            break;
        }
        continuing {
            let _e131 = y_1;
            y_1 = (_e131 + 1i);
        }
    }
    let _e133 = most_1;
    steps = min((ceil(((_e133 / vec2(16f)) * 255f)) + vec2(0.25f)), vec2(255f));
    let _e142 = steps;
    let _e145 = most_1;
    let _e147 = select(vec2<f32>(0f, 0f), (_e142 / vec2(255f)), (_e145 > vec2<f32>(0f, 0f)));
    return vec4<f32>(_e147.x, _e147.y, 0f, 1f);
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
    var mean_1: vec3<f32>;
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
    var phi_1188_: bool;
    var phi_1241_: bool;
    var phi_1248_: bool;
    var phi_1255_: bool;
    var phi_1331_: bool;
    var phi_1343_: bool;
    var phi_1500_: bool;
    var phi_1516_: bool;

    let _e136 = blend_1[3u];
    if (_e136 > 1.5f) {
        let _e138 = gl_FragCoord_1;
        param_16 = vec2<i32>(_e138.xy);
        let _e141 = motionTile_u0028_vi2_u003b((&param_16));
        pixel = _e141;
        return;
    }
    let _e142 = textureDimensions(sceneColorTexture, 0i);
    size_5 = vec2<i32>(_e142);
    let _e145 = blend_1[3u];
    if (_e145 > 0.5f) {
        let _e147 = texCoord_1;
        param_17 = _e147;
        let _e148 = size_5;
        param_18 = _e148;
        let _e149 = reconstruct_u0028_vf2_u003b_vi2_u003b((&param_17), (&param_18));
        pixel = _e149;
        return;
    }
    let _e150 = gl_FragCoord_1;
    p_4 = vec2<i32>(_e150.xy);
    let _e153 = p_4;
    let _e154 = textureLoad(sceneColorTexture, _e153, 0i);
    current = _e154;
    let _e156 = blend_1[2u];
    if (_e156 > 0.5f) {
        let _e158 = current;
        pixel = _e158;
        return;
    }
    m1_ = vec3<f32>(0f, 0f, 0f);
    m2_ = vec3<f32>(0f, 0f, 0f);
    low_2 = vec3<f32>(1000000000f, 1000000000f, 1000000000f);
    high_2 = vec3<f32>(-1000000000f, -1000000000f, -1000000000f);
    let _e159 = size_5;
    pixels_2 = (vec2<f32>(_e159) * 0.5f);
    moving = 0f;
    nearest_1 = -1f;
    let _e162 = p_4;
    closest_1 = _e162;
    y_2 = -1i;
    loop {
        let _e163 = y_2;
        if (_e163 <= 1i) {
            x_2 = -1i;
            loop {
                let _e165 = x_2;
                if (_e165 <= 1i) {
                    let _e167 = p_4;
                    let _e168 = x_2;
                    let _e169 = y_2;
                    q_1 = (_e167 + vec2<i32>(_e168, _e169));
                    let _e172 = q_1;
                    param_19 = _e172;
                    let _e173 = size_5;
                    param_20 = _e173;
                    let _e174 = neighbor_u0028_vi2_u003b_vi2_u003b((&param_19), (&param_20));
                    c_6 = _e174;
                    let _e175 = c_6;
                    let _e176 = m1_;
                    m1_ = (_e176 + _e175);
                    let _e178 = c_6;
                    let _e179 = c_6;
                    let _e181 = m2_;
                    m2_ = (_e181 + (_e178 * _e179));
                    let _e183 = low_2;
                    let _e184 = c_6;
                    low_2 = min(_e183, _e184);
                    let _e186 = high_2;
                    let _e187 = c_6;
                    high_2 = max(_e186, _e187);
                    let _e189 = q_1;
                    let _e190 = size_5;
                    let _e194 = textureLoad(motionVectorsTexture, clamp(_e189, vec2<i32>(0i, 0i), (_e190 - vec2(1i))), 0i);
                    m_3 = _e194;
                    let _e195 = moving;
                    let _e196 = m_3;
                    param_21 = _e196;
                    let _e197 = pixels_2;
                    param_22 = _e197;
                    let _e198 = speed_u0028_vf4_u003b_vf2_u003b((&param_21), (&param_22));
                    moving = max(_e195, _e198);
                    let _e201 = m_3[3u];
                    let _e202 = (_e201 > 0f);
                    phi_1188_ = _e202;
                    if _e202 {
                        let _e204 = m_3[2u];
                        let _e205 = nearest_1;
                        phi_1188_ = (_e204 > _e205);
                    }
                    let _e208 = phi_1188_;
                    if _e208 {
                        let _e210 = m_3[2u];
                        nearest_1 = _e210;
                        let _e211 = q_1;
                        let _e212 = size_5;
                        closest_1 = clamp(_e211, vec2<i32>(0i, 0i), (_e212 - vec2(1i)));
                    }
                    continue;
                } else {
                    break;
                }
                continuing {
                    let _e216 = x_2;
                    x_2 = (_e216 + 1i);
                }
            }
            continue;
        } else {
            break;
        }
        continuing {
            let _e218 = y_2;
            y_2 = (_e218 + 1i);
        }
    }
    let _e220 = closest_1;
    let _e221 = textureLoad(motionVectorsTexture, _e220, 0i);
    motion_1 = _e221;
    let _e222 = p_4;
    let _e226 = size_5;
    uv_2 = ((vec2<f32>(_e222) + vec2(0.5f)) / vec2<f32>(_e226));
    let _e229 = uv_2;
    let _e230 = motion_1;
    let _e234 = motion_1[3u];
    previous = (_e229 - ((_e230.xy * vec2<f32>(0.5f, -0.5f)) * step(0.75f, _e234)));
    let _e238 = current;
    param_23 = max(_e238.xyz, vec3<f32>(0f, 0f, 0f));
    let _e241 = toWeighted_u0028_vf3_u003b((&param_23));
    now_1 = _e241;
    let _e243 = motion_1[3u];
    let _e244 = (_e243 > 0f);
    phi_1241_ = _e244;
    if _e244 {
        let _e246 = motion_1[3u];
        phi_1241_ = (_e246 < 0.75f);
    }
    let _e249 = phi_1241_;
    phi_1248_ = _e249;
    if !(_e249) {
        let _e251 = previous;
        phi_1248_ = any((_e251 < vec2<f32>(0f, 0f)));
    }
    let _e255 = phi_1248_;
    phi_1255_ = _e255;
    if !(_e255) {
        let _e257 = previous;
        phi_1255_ = any((_e257 > vec2<f32>(1f, 1f)));
    }
    let _e261 = phi_1255_;
    if _e261 {
        let _e262 = current;
        pixel = _e262;
        return;
    }
    let _e263 = m1_;
    mean_1 = (_e263 / vec3(9f));
    let _e266 = m2_;
    let _e269 = mean_1;
    let _e270 = mean_1;
    deviation = sqrt(max(((_e266 / vec3(9f)) - (_e269 * _e270)), vec3<f32>(0f, 0f, 0f)));
    let _e275 = low_2;
    let _e276 = mean_1;
    let _e277 = deviation;
    low_2 = max(_e275, (_e276 - (_e277 * 1.25f)));
    let _e281 = high_2;
    let _e282 = mean_1;
    let _e283 = deviation;
    high_2 = min(_e281, (_e282 + (_e283 * 1.25f)));
    let _e287 = size_5;
    let _e289 = previous;
    param_24 = _e289;
    param_25 = vec2<f32>(_e287);
    let _e290 = history_u0028_vf2_u003b_vf2_u003b((&param_24), (&param_25));
    param_26 = _e290;
    let _e291 = toWeighted_u0028_vf3_u003b((&param_26));
    param_27 = _e291;
    let _e292 = toYCoCg_u0028_vf3_u003b((&param_27));
    raw = _e292;
    let _e293 = raw;
    param_28 = _e293;
    let _e294 = low_2;
    param_29 = _e294;
    let _e295 = high_2;
    param_30 = _e295;
    let _e296 = clipToBox_u0028_vf3_u003b_vf3_u003b_vf3_u003b((&param_28), (&param_29), (&param_30));
    past_1 = _e296;
    let _e297 = nearest_1;
    let _e299 = moving;
    let _e301 = ((_e297 < 0.9f) && (_e299 < 0.25f));
    phi_1331_ = _e301;
    if _e301 {
        let _e302 = previous;
        let _e303 = size_5;
        let _e307 = size_5;
        let _e311 = textureLoad(previousMotionTexture, clamp(vec2<i32>((_e302 * vec2<f32>(_e303))), vec2<i32>(0i, 0i), (_e307 - vec2(1i))), 0i);
        phi_1331_ = (_e311.z >= 0.9f);
    }
    let _e315 = phi_1331_;
    if _e315 {
        moving = 1f;
    }
    let _e316 = moving;
    let _e317 = (_e316 < 0.25f);
    phi_1343_ = _e317;
    if _e317 {
        let _e318 = raw;
        let _e319 = past_1;
        phi_1343_ = any((_e318 != _e319));
    }
    let _e323 = phi_1343_;
    if _e323 {
        let _e324 = previous;
        let _e325 = size_5;
        origin_1 = vec2<i32>((_e324 * vec2<f32>(_e325)));
        let _e329 = p_4;
        param_31 = _e329;
        let _e330 = size_5;
        param_32 = _e330;
        let _e331 = motionNear_u0028_vi2_u003b_vi2_u003b((&param_31), (&param_32));
        around = _e331;
        let _e333 = around[1u];
        let _e334 = moving;
        if (_e333 > _e334) {
            y_3 = -1i;
            loop {
                let _e336 = y_3;
                if (_e336 <= 1i) {
                    x_3 = -1i;
                    loop {
                        let _e338 = x_3;
                        if (_e338 <= 1i) {
                            let _e340 = origin_1;
                            let _e341 = x_3;
                            let _e342 = y_3;
                            let _e345 = size_5;
                            let _e349 = textureLoad(previousMotionTexture, clamp((_e340 + vec2<i32>(_e341, _e342)), vec2<i32>(0i, 0i), (_e345 - vec2(1i))), 0i);
                            m_4 = _e349;
                            let _e350 = moving;
                            let _e351 = m_4;
                            param_33 = _e351;
                            let _e352 = pixels_2;
                            param_34 = _e352;
                            let _e353 = speed_u0028_vf4_u003b_vf2_u003b((&param_33), (&param_34));
                            moving = max(_e350, _e353);
                            continue;
                        } else {
                            break;
                        }
                        continuing {
                            let _e355 = x_3;
                            x_3 = (_e355 + 1i);
                        }
                    }
                    continue;
                } else {
                    break;
                }
                continuing {
                    let _e357 = y_3;
                    y_3 = (_e357 + 1i);
                }
            }
        }
        ring = 0i;
        loop {
            let _e359 = ring;
            let _e361 = moving;
            if ((_e359 < 3i) && (_e361 < 0.25f)) {
                let _e364 = ring;
                radius = (3f * f32((1i << u32(_e364))));
                let _e370 = around[0u];
                let _e372 = around[1u];
                let _e374 = radius;
                if (max(_e370, _e372) < (_e374 - 2f)) {
                    break;
                }
                k_1 = 0i;
                loop {
                    let _e377 = k_1;
                    let _e379 = moving;
                    if ((_e377 < 16i) && (_e379 < 0.25f)) {
                        let _e382 = k_1;
                        angle = (f32(_e382) * 0.3926991f);
                        let _e385 = angle;
                        let _e387 = angle;
                        let _e390 = radius;
                        offset_1 = vec2<i32>(round((vec2<f32>(cos(_e385), sin(_e387)) * _e390)));
                        let _e394 = p_4;
                        let _e395 = offset_1;
                        let _e397 = size_5;
                        let _e401 = textureLoad(motionVectorsTexture, clamp((_e394 + _e395), vec2<i32>(0i, 0i), (_e397 - vec2(1i))), 0i);
                        m_5 = _e401;
                        let _e402 = origin_1;
                        let _e403 = offset_1;
                        let _e405 = size_5;
                        let _e409 = textureLoad(previousMotionTexture, clamp((_e402 + _e403), vec2<i32>(0i, 0i), (_e405 - vec2(1i))), 0i);
                        n = _e409;
                        let _e411 = m_5[3u];
                        let _e412 = (_e411 > 0.75f);
                        phi_1500_ = _e412;
                        if _e412 {
                            let _e413 = m_5;
                            let _e415 = pixels_2;
                            let _e418 = radius;
                            phi_1500_ = (length((_e413.xy * _e415)) >= (_e418 - 2f));
                        }
                        let _e422 = phi_1500_;
                        if _e422 {
                            moving = 1f;
                        }
                        let _e424 = n[3u];
                        let _e425 = (_e424 > 0.75f);
                        phi_1516_ = _e425;
                        if _e425 {
                            let _e426 = n;
                            let _e428 = pixels_2;
                            let _e431 = radius;
                            phi_1516_ = (length((_e426.xy * _e428)) >= (_e431 - 2f));
                        }
                        let _e435 = phi_1516_;
                        if _e435 {
                            moving = 1f;
                        }
                        continue;
                    } else {
                        break;
                    }
                    continuing {
                        let _e436 = k_1;
                        k_1 = (_e436 + 1i);
                    }
                }
                continue;
            } else {
                break;
            }
            continuing {
                let _e438 = ring;
                ring = (_e438 + 1i);
            }
        }
    }
    let _e440 = raw;
    let _e441 = past_1;
    let _e442 = moving;
    past_1 = mix(_e440, _e441, vec3(mix(0.5f, 1f, clamp((_e442 / 0.25f), 0f, 1f))));
    let _e448 = now_1;
    param_35 = _e448;
    let _e449 = toYCoCg_u0028_vf3_u003b((&param_35));
    let _e450 = past_1;
    let _e452 = blend_1[0u];
    result = mix(_e449, _e450, vec3(_e452));
    let _e455 = result;
    param_36 = _e455;
    let _e456 = fromYCoCg_u0028_vf3_u003b((&param_36));
    param_37 = _e456;
    let _e457 = fromWeighted_u0028_vf3_u003b((&param_37));
    let _e458 = max(_e457, vec3<f32>(0f, 0f, 0f));
    let _e460 = current[3u];
    pixel = vec4<f32>(_e458.x, _e458.y, _e458.z, _e460);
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
