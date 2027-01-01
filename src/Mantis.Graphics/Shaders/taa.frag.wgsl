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
    let _e79 = (*c);
    return dot(_e79, vec3<f32>(0.2126f, 0.7152f, 0.0722f));
}

fn fromWeighted_u0028_vf3_u003b(c_1: ptr<function, vec3<f32>>) -> vec3<f32> {
    var param: vec3<f32>;

    let _e80 = (*c_1);
    let _e81 = (*c_1);
    param = _e81;
    let _e82 = luma_u0028_vf3_u003b((&param));
    let _e84 = blend_1[1u];
    return (_e80 / vec3(max((1f - (_e82 * _e84)), 0.0001f)));
}

fn fromYCoCg_u0028_vf3_u003b(c_2: ptr<function, vec3<f32>>) -> vec3<f32> {
    let _e80 = (*c_2)[0u];
    let _e82 = (*c_2)[1u];
    let _e85 = (*c_2)[2u];
    let _e88 = (*c_2)[0u];
    let _e90 = (*c_2)[2u];
    let _e93 = (*c_2)[0u];
    let _e95 = (*c_2)[1u];
    let _e98 = (*c_2)[2u];
    return vec3<f32>(((_e80 + _e82) - _e85), (_e88 + _e90), ((_e93 - _e95) - _e98));
}

fn motionNear_u0028_vi2_u003b_vi2_u003b(p: ptr<function, vec2<i32>>, size: ptr<function, vec2<i32>>) -> vec2<f32> {
    var low: vec2<i32>;
    var high: vec2<i32>;
    var most: vec2<f32>;

    let _e83 = (*p);
    let _e86 = (*size);
    low = (clamp((_e83 - vec2(13i)), vec2<i32>(0i, 0i), (_e86 - vec2(1i))) / vec2(32i));
    let _e92 = (*p);
    let _e95 = (*size);
    high = (clamp((_e92 + vec2(13i)), vec2<i32>(0i, 0i), (_e95 - vec2(1i))) / vec2(32i));
    let _e101 = low;
    let _e102 = textureLoad(motionTilesTexture, _e101, 0i);
    let _e104 = high;
    let _e105 = textureLoad(motionTilesTexture, _e104, 0i);
    let _e109 = low[0u];
    let _e111 = high[1u];
    let _e113 = textureLoad(motionTilesTexture, vec2<i32>(_e109, _e111), 0i);
    let _e116 = high[0u];
    let _e118 = low[1u];
    let _e120 = textureLoad(motionTilesTexture, vec2<i32>(_e116, _e118), 0i);
    most = max(max(_e102.xy, _e105.xy), max(_e113.xy, _e120.xy));
    let _e124 = most;
    return (_e124 * 16f);
}

fn clipToBox_u0028_vf3_u003b_vf3_u003b_vf3_u003b(value: ptr<function, vec3<f32>>, low_1: ptr<function, vec3<f32>>, high_1: ptr<function, vec3<f32>>) -> vec3<f32> {
    var center: vec3<f32>;
    var extent: vec3<f32>;
    var offset: vec3<f32>;
    var units: vec3<f32>;
    var largest: f32;
    var local: vec3<f32>;

    let _e87 = (*high_1);
    let _e88 = (*low_1);
    center = ((_e87 + _e88) * 0.5f);
    let _e91 = (*high_1);
    let _e92 = (*low_1);
    extent = (((_e91 - _e92) * 0.5f) + vec3(0.00001f));
    let _e97 = (*value);
    let _e98 = center;
    offset = (_e97 - _e98);
    let _e100 = offset;
    let _e101 = extent;
    units = abs((_e100 / _e101));
    let _e105 = units[0u];
    let _e107 = units[1u];
    let _e109 = units[2u];
    largest = max(_e105, max(_e107, _e109));
    let _e112 = largest;
    if (_e112 > 1f) {
        let _e114 = center;
        let _e115 = offset;
        let _e116 = largest;
        local = (_e114 + (_e115 / vec3(_e116)));
    } else {
        let _e120 = (*value);
        local = _e120;
    }
    let _e121 = local;
    return _e121;
}

fn toYCoCg_u0028_vf3_u003b(c_3: ptr<function, vec3<f32>>) -> vec3<f32> {
    let _e79 = (*c_3);
    let _e81 = (*c_3);
    let _e83 = (*c_3);
    return vec3<f32>(dot(_e79, vec3<f32>(0.25f, 0.5f, 0.25f)), dot(_e81, vec3<f32>(0.5f, 0f, -0.5f)), dot(_e83, vec3<f32>(-0.25f, 0.5f, -0.25f)));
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

    let _e93 = (*uv);
    let _e94 = (*size_1);
    position = (_e93 * _e94);
    let _e96 = position;
    center_1 = (floor((_e96 - vec2(0.5f))) + vec2(0.5f));
    let _e102 = position;
    let _e103 = center_1;
    f = (_e102 - _e103);
    let _e105 = f;
    let _e106 = f;
    let _e107 = f;
    w0_ = (_e105 * (vec2(-0.5f) + (_e106 * (vec2(1f) - (_e107 * 0.5f)))));
    let _e115 = f;
    let _e116 = f;
    let _e118 = f;
    w1_ = (vec2(1f) + ((_e115 * _e116) * (vec2(-2.5f) + (_e118 * 1.5f))));
    let _e125 = f;
    let _e126 = f;
    let _e127 = f;
    w2_ = (_e125 * (vec2(0.5f) + (_e126 * (vec2(2f) - (_e127 * 1.5f)))));
    let _e135 = f;
    let _e136 = f;
    let _e138 = f;
    w3_ = ((_e135 * _e136) * (vec2(-0.5f) + (_e138 * 0.5f)));
    let _e143 = w1_;
    let _e144 = w2_;
    w12_ = (_e143 + _e144);
    let _e146 = center_1;
    let _e149 = (*size_1);
    t0_ = ((_e146 - vec2(1f)) / _e149);
    let _e151 = center_1;
    let _e154 = (*size_1);
    t3_ = ((_e151 + vec2(2f)) / _e154);
    let _e156 = center_1;
    let _e157 = w2_;
    let _e158 = w12_;
    let _e161 = (*size_1);
    t12_ = ((_e156 + (_e157 / _e158)) / _e161);
    let _e164 = t12_[0u];
    let _e166 = t0_[1u];
    let _e168 = textureSample(historyColorTexture, historyColorSampler, vec2<f32>(_e164, _e166));
    let _e171 = w12_[0u];
    let _e173 = w0_[1u];
    let _e177 = t0_[0u];
    let _e179 = t12_[1u];
    let _e181 = textureSample(historyColorTexture, historyColorSampler, vec2<f32>(_e177, _e179));
    let _e184 = w0_[0u];
    let _e186 = w12_[1u];
    let _e190 = t12_;
    let _e191 = textureSample(historyColorTexture, historyColorSampler, _e190);
    let _e194 = w12_[0u];
    let _e196 = w12_[1u];
    let _e201 = t3_[0u];
    let _e203 = t12_[1u];
    let _e205 = textureSample(historyColorTexture, historyColorSampler, vec2<f32>(_e201, _e203));
    let _e208 = w3_[0u];
    let _e210 = w12_[1u];
    let _e215 = t12_[0u];
    let _e217 = t3_[1u];
    let _e219 = textureSample(historyColorTexture, historyColorSampler, vec2<f32>(_e215, _e217));
    let _e222 = w12_[0u];
    let _e224 = w3_[1u];
    sum = (((((_e168.xyz * (_e171 * _e173)) + (_e181.xyz * (_e184 * _e186))) + (_e191.xyz * (_e194 * _e196))) + (_e205.xyz * (_e208 * _e210))) + (_e219.xyz * (_e222 * _e224)));
    let _e229 = w12_[0u];
    let _e231 = w0_[1u];
    let _e234 = w0_[0u];
    let _e236 = w12_[1u];
    let _e240 = w12_[0u];
    let _e242 = w12_[1u];
    let _e246 = w3_[0u];
    let _e248 = w12_[1u];
    let _e252 = w12_[0u];
    let _e254 = w3_[1u];
    weight = (((((_e229 * _e231) + (_e234 * _e236)) + (_e240 * _e242)) + (_e246 * _e248)) + (_e252 * _e254));
    let _e257 = sum;
    let _e258 = weight;
    return max((_e257 / vec3(_e258)), vec3<f32>(0f, 0f, 0f));
}

fn toWeighted_u0028_vf3_u003b(c_4: ptr<function, vec3<f32>>) -> vec3<f32> {
    var param_1: vec3<f32>;

    let _e80 = (*c_4);
    let _e81 = (*c_4);
    param_1 = _e81;
    let _e82 = luma_u0028_vf3_u003b((&param_1));
    let _e84 = blend_1[1u];
    return (_e80 / vec3((1f + (_e82 * _e84))));
}

fn speed_u0028_vf4_u003b_vf2_u003b(m: ptr<function, vec4<f32>>, pixels: ptr<function, vec2<f32>>) -> f32 {
    var phi_177_: bool;

    let _e80 = (*m);
    let _e82 = (*pixels);
    let _e86 = (*m)[3u];
    let _e90 = (*m)[3u];
    let _e91 = (_e90 > 0f);
    phi_177_ = _e91;
    if _e91 {
        let _e93 = (*m)[3u];
        phi_177_ = (_e93 < 0.75f);
    }
    let _e96 = phi_177_;
    return ((length((_e80.xy * _e82)) * step(0.75f, _e86)) + (select(0f, 1f, _e96) * 4f));
}

fn neighbor_u0028_vi2_u003b_vi2_u003b(p_1: ptr<function, vec2<i32>>, size_2: ptr<function, vec2<i32>>) -> vec3<f32> {
    var param_2: vec3<f32>;
    var param_3: vec3<f32>;

    let _e82 = (*p_1);
    let _e83 = (*size_2);
    let _e87 = textureLoad(sceneColorTexture, clamp(_e82, vec2<i32>(0i, 0i), (_e83 - vec2(1i))), 0i);
    param_2 = max(_e87.xyz, vec3<f32>(0f, 0f, 0f));
    let _e90 = toWeighted_u0028_vf3_u003b((&param_2));
    param_3 = _e90;
    let _e91 = toYCoCg_u0028_vf3_u003b((&param_3));
    return _e91;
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
    var phi_860_: bool;
    var phi_900_: bool;
    var phi_901_: bool;
    var phi_907_: bool;
    var phi_914_: bool;

    let _e127 = (*uv_1);
    let _e128 = (*size_3);
    let _e131 = sampleOffset_1;
    pos = ((_e127 * vec2<f32>(_e128)) + _e131.xy);
    let _e134 = pos;
    p_2 = vec2<i32>(floor(_e134));
    let _e137 = textureDimensions(historyColorTexture, 0i);
    let _e140 = (*size_3);
    grow = (vec2<f32>(vec2<i32>(_e137)) / vec2<f32>(_e140));
    let _e144 = blend_1[2u];
    if (_e144 > 0.5f) {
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
        let _e146 = y;
        if (_e146 <= 1i) {
            x = -1i;
            loop {
                let _e148 = x;
                if (_e148 <= 1i) {
                    let _e150 = p_2;
                    let _e151 = x;
                    let _e152 = y;
                    q = (_e150 + vec2<i32>(_e151, _e152));
                    let _e155 = q;
                    let _e156 = (*size_3);
                    at = clamp(_e155, vec2<i32>(0i, 0i), (_e156 - vec2(1i)));
                    let _e160 = at;
                    param_4 = _e160;
                    let _e161 = (*size_3);
                    param_5 = _e161;
                    let _e162 = neighbor_u0028_vi2_u003b_vi2_u003b((&param_4), (&param_5));
                    c_5 = _e162;
                    let _e163 = lo;
                    let _e164 = c_5;
                    lo = min(_e163, _e164);
                    let _e166 = hi;
                    let _e167 = c_5;
                    hi = max(_e166, _e167);
                    let _e169 = q;
                    let _e173 = pos;
                    delta = ((vec2<f32>(_e169) + vec2(0.5f)) - _e173);
                    let _e175 = delta;
                    let _e176 = delta;
                    t = max(0f, (1f - (dot(_e175, _e176) / 2.25f)));
                    let _e181 = t;
                    let _e182 = t;
                    let _e184 = t;
                    w = ((_e181 * _e182) * _e184);
                    let _e186 = c_5;
                    let _e187 = w;
                    let _e189 = wide;
                    wide = (_e189 + (_e186 * _e187));
                    let _e191 = w;
                    let _e192 = wideWeight;
                    wideWeight = (_e192 + _e191);
                    let _e194 = c_5;
                    let _e195 = c_5;
                    let _e197 = w;
                    let _e199 = squares;
                    squares = (_e199 + ((_e194 * _e195) * _e197));
                    let _e201 = grow;
                    let _e202 = delta;
                    delta = (_e202 * _e201);
                    let _e204 = delta;
                    let _e205 = delta;
                    w = exp((-2f * dot(_e204, _e205)));
                    let _e209 = c_5;
                    let _e210 = w;
                    let _e212 = sharp;
                    sharp = (_e212 + (_e209 * _e210));
                    let _e214 = w;
                    let _e215 = sharpWeight;
                    sharpWeight = (_e215 + _e214);
                    let _e217 = closest;
                    let _e218 = w;
                    closest = max(_e217, _e218);
                    let _e220 = at;
                    let _e221 = textureLoad(motionVectorsTexture, _e220, 0i);
                    m_1 = _e221;
                    let _e223 = m_1[3u];
                    let _e224 = (_e223 > 0f);
                    phi_860_ = _e224;
                    if _e224 {
                        let _e226 = m_1[2u];
                        let _e227 = nearest;
                        phi_860_ = (_e226 > _e227);
                    }
                    let _e230 = phi_860_;
                    if _e230 {
                        let _e231 = m_1;
                        motion = _e231;
                        let _e233 = m_1[2u];
                        nearest = _e233;
                    }
                    continue;
                } else {
                    break;
                }
                continuing {
                    let _e234 = x;
                    x = (_e234 + 1i);
                }
            }
            continue;
        } else {
            break;
        }
        continuing {
            let _e236 = y;
            y = (_e236 + 1i);
        }
    }
    let _e238 = wide;
    let _e239 = wideWeight;
    let _e243 = lo;
    let _e244 = hi;
    now = clamp((_e238 / vec3(max(_e239, 0.0001f))), _e243, _e244);
    let _e246 = (*uv_1);
    let _e247 = motion;
    prev = (_e246 - (_e247.xy * vec2<f32>(0.5f, -0.5f)));
    let _e252 = blend_1[2u];
    let _e253 = (_e252 < 0.5f);
    phi_901_ = _e253;
    if _e253 {
        let _e255 = motion[3u];
        let _e256 = (_e255 == 0f);
        phi_900_ = _e256;
        if !(_e256) {
            let _e259 = motion[3u];
            phi_900_ = (_e259 >= 0.75f);
        }
        let _e262 = phi_900_;
        phi_901_ = _e262;
    }
    let _e264 = phi_901_;
    phi_907_ = _e264;
    if _e264 {
        let _e265 = prev;
        phi_907_ = all((_e265 >= vec2<f32>(0f, 0f)));
    }
    let _e269 = phi_907_;
    phi_914_ = _e269;
    if _e269 {
        let _e270 = prev;
        phi_914_ = all((_e270 < vec2<f32>(1f, 1f)));
    }
    let _e274 = phi_914_;
    if _e274 {
        let _e275 = prev;
        let _e276 = (*size_3);
        origin = vec2<i32>((_e275 * vec2<f32>(_e276)));
        let _e280 = origin;
        let _e281 = textureLoad(previousMotionTexture, _e280, 0i);
        old = _e281;
        let _e282 = motion;
        let _e284 = old;
        let _e287 = (*size_3);
        changed = smoothstep(0.25f, 1.5f, length((((_e282.xy - _e284.xy) * vec2<f32>(_e287)) * 0.5f)));
        trust = 1f;
        let _e294 = old[3u];
        let _e297 = motion[3u];
        if ((_e294 > 0f) != (_e297 > 0f)) {
            changed = 1f;
        }
        let _e300 = changed;
        if (_e300 > 0f) {
            apart = 1f;
            k = 0i;
            loop {
                let _e302 = k;
                if (_e302 < 9i) {
                    let _e304 = origin;
                    let _e305 = k;
                    let _e314 = k;
                    let _e319 = (*size_3);
                    let _e323 = textureLoad(previousMotionTexture, clamp((_e304 + vec2<i32>(((_e305 - (i32(floor((f32(_e305) / f32(3i)))) * 3i)) - 1i), ((_e314 / 3i) - 1i))), vec2<i32>(0i, 0i), (_e319 - vec2(1i))), 0i);
                    m_2 = _e323;
                    let _e324 = apart;
                    let _e326 = m_2[2u];
                    let _e328 = motion[2u];
                    let _e332 = motion[2u];
                    apart = min(_e324, (abs((_e326 - _e328)) / max(_e332, 0.000001f)));
                    continue;
                } else {
                    break;
                }
                continuing {
                    let _e336 = k;
                    k = (_e336 + 1i);
                }
            }
            let _e338 = changed;
            let _e339 = apart;
            trust = (1f - (_e338 * smoothstep(0.03f, 0.12f, _e339)));
        }
        let _e343 = textureDimensions(historyColorTexture, 0i);
        let _e346 = prev;
        param_6 = _e346;
        param_7 = vec2<f32>(vec2<i32>(_e343));
        let _e347 = history_u0028_vf2_u003b_vf2_u003b((&param_6), (&param_7));
        param_8 = _e347;
        let _e348 = toWeighted_u0028_vf3_u003b((&param_8));
        param_9 = _e348;
        let _e349 = toYCoCg_u0028_vf3_u003b((&param_9));
        past = _e349;
        let _e350 = wide;
        let _e351 = wideWeight;
        mean = (_e350 / vec3(max(_e351, 0.0001f)));
        let _e355 = squares;
        let _e356 = wideWeight;
        let _e360 = mean;
        let _e361 = mean;
        spread = (sqrt(max(((_e355 / vec3(max(_e356, 0.0001f))) - (_e360 * _e361)), vec3<f32>(0f, 0f, 0f))) * 2f);
        let _e367 = past;
        let _e368 = mean;
        let _e369 = spread;
        let _e371 = mean;
        let _e372 = spread;
        clipped = clamp(_e367, (_e368 - _e369), (_e371 + _e372));
        let _e376 = blend_1[0u];
        let _e378 = closest;
        fresh = ((1f - _e376) * mix(0.04f, 2.4f, _e378));
        let _e382 = past[0u];
        let _e384 = clipped[0u];
        reactive = smoothstep(0.04f, 0.2f, abs((_e382 - _e384)));
        let _e388 = fresh;
        let _e391 = trust;
        let _e393 = reactive;
        keep = ((clamp((1f - _e388), 0f, 0.98f) * _e391) * (1f - _e393));
        let _e396 = now;
        let _e397 = sharp;
        let _e398 = sharpWeight;
        let _e402 = sharpWeight;
        let _e404 = trust;
        let _e405 = reactive;
        let _e412 = clipped;
        let _e413 = keep;
        now = mix(mix(_e396, (_e397 / vec3(max(_e398, 0.000001f))), vec3((step(0.00001f, _e402) * smoothstep(0.2f, 0.7f, (_e404 * (1f - _e405)))))), _e412, vec3(_e413));
    }
    let _e416 = p_2;
    let _e417 = (*size_3);
    let _e421 = textureLoad(sceneColorTexture, clamp(_e416, vec2<i32>(0i, 0i), (_e417 - vec2(1i))), 0i);
    alpha = _e421.w;
    let _e423 = now;
    param_10 = _e423;
    let _e424 = fromYCoCg_u0028_vf3_u003b((&param_10));
    param_11 = _e424;
    let _e425 = fromWeighted_u0028_vf3_u003b((&param_11));
    let _e426 = max(_e425, vec3<f32>(0f, 0f, 0f));
    let _e427 = alpha;
    return vec4<f32>(_e426.x, _e426.y, _e426.z, _e427);
}

fn speeds_u0028_vi2_u003b_vf2_u003b(p_3: ptr<function, vec2<i32>>, pixels_1: ptr<function, vec2<f32>>) -> vec2<f32> {
    var param_12: vec4<f32>;
    var param_13: vec2<f32>;
    var param_14: vec4<f32>;
    var param_15: vec2<f32>;

    let _e84 = (*p_3);
    let _e85 = textureLoad(motionVectorsTexture, _e84, 0i);
    param_12 = _e85;
    let _e86 = (*pixels_1);
    param_13 = _e86;
    let _e87 = speed_u0028_vf4_u003b_vf2_u003b((&param_12), (&param_13));
    let _e88 = (*p_3);
    let _e89 = textureLoad(previousMotionTexture, _e88, 0i);
    param_14 = _e89;
    let _e90 = (*pixels_1);
    param_15 = _e90;
    let _e91 = speed_u0028_vf4_u003b_vf2_u003b((&param_14), (&param_15));
    return vec2<f32>(_e87, _e91);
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
    var d: vec2<f32>;
    var param_22: vec2<i32>;
    var param_23: vec2<f32>;
    var param_24: vec2<i32>;
    var param_25: vec2<f32>;
    var steps: vec2<f32>;

    let _e101 = textureDimensions(motionVectorsTexture, 0i);
    size_4 = vec2<i32>(_e101);
    let _e103 = (*tile);
    start = (_e103 * vec2(32i));
    let _e106 = start;
    let _e109 = size_4;
    end = min((_e106 + vec2(32i)), _e109);
    most_1 = vec2<f32>(0f, 0f);
    let _e111 = size_4;
    pixels_2 = (vec2<f32>(_e111) * 0.5f);
    let _e115 = start[1u];
    y_1 = _e115;
    loop {
        let _e116 = y_1;
        let _e118 = end[1u];
        if (_e116 < _e118) {
            let _e121 = start[0u];
            x_1 = _e121;
            loop {
                let _e122 = x_1;
                let _e125 = end[0u];
                if ((_e122 + 3i) < _e125) {
                    let _e127 = x_1;
                    let _e128 = y_1;
                    param_16 = vec2<i32>(_e127, _e128);
                    let _e130 = pixels_2;
                    param_17 = _e130;
                    let _e131 = speeds_u0028_vi2_u003b_vf2_u003b((&param_16), (&param_17));
                    a = _e131;
                    let _e132 = x_1;
                    let _e134 = y_1;
                    param_18 = vec2<i32>((_e132 + 1i), _e134);
                    let _e136 = pixels_2;
                    param_19 = _e136;
                    let _e137 = speeds_u0028_vi2_u003b_vf2_u003b((&param_18), (&param_19));
                    b = _e137;
                    let _e138 = x_1;
                    let _e140 = y_1;
                    param_20 = vec2<i32>((_e138 + 2i), _e140);
                    let _e142 = pixels_2;
                    param_21 = _e142;
                    let _e143 = speeds_u0028_vi2_u003b_vf2_u003b((&param_20), (&param_21));
                    c_6 = _e143;
                    let _e144 = x_1;
                    let _e146 = y_1;
                    param_22 = vec2<i32>((_e144 + 3i), _e146);
                    let _e148 = pixels_2;
                    param_23 = _e148;
                    let _e149 = speeds_u0028_vi2_u003b_vf2_u003b((&param_22), (&param_23));
                    d = _e149;
                    let _e150 = most_1;
                    let _e151 = a;
                    let _e152 = b;
                    let _e154 = c_6;
                    let _e155 = d;
                    most_1 = max(_e150, max(max(_e151, _e152), max(_e154, _e155)));
                    continue;
                } else {
                    break;
                }
                continuing {
                    let _e159 = x_1;
                    x_1 = (_e159 + 4i);
                }
            }
            loop {
                let _e161 = x_1;
                let _e163 = end[0u];
                if (_e161 < _e163) {
                    let _e165 = most_1;
                    let _e166 = x_1;
                    let _e167 = y_1;
                    param_24 = vec2<i32>(_e166, _e167);
                    let _e169 = pixels_2;
                    param_25 = _e169;
                    let _e170 = speeds_u0028_vi2_u003b_vf2_u003b((&param_24), (&param_25));
                    most_1 = max(_e165, _e170);
                    continue;
                } else {
                    break;
                }
                continuing {
                    let _e172 = x_1;
                    x_1 = (_e172 + 1i);
                }
            }
            continue;
        } else {
            break;
        }
        continuing {
            let _e174 = y_1;
            y_1 = (_e174 + 1i);
        }
    }
    let _e176 = most_1;
    steps = min((ceil(((_e176 / vec2(16f)) * 255f)) + vec2(0.25f)), vec2(255f));
    let _e185 = steps;
    let _e188 = most_1;
    let _e190 = select(vec2<f32>(0f, 0f), (_e185 / vec2(255f)), (_e188 > vec2<f32>(0f, 0f)));
    return vec4<f32>(_e190.x, _e190.y, 0f, 1f);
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
    var motion_1: vec4<f32>;
    var y_2: i32;
    var x_2: i32;
    var q_1: vec2<i32>;
    var c_7: vec3<f32>;
    var param_29: vec2<i32>;
    var param_30: vec2<i32>;
    var m_3: vec4<f32>;
    var param_31: vec4<f32>;
    var param_32: vec2<f32>;
    var uv_2: vec2<f32>;
    var previous: vec2<f32>;
    var now_1: vec3<f32>;
    var param_33: vec3<f32>;
    var raw: vec3<f32>;
    var param_34: vec2<f32>;
    var param_35: vec2<f32>;
    var param_36: vec3<f32>;
    var param_37: vec3<f32>;
    var outside: vec3<f32>;
    var change: f32;
    var mean_1: vec3<f32>;
    var deviation: vec3<f32>;
    var past_1: vec3<f32>;
    var param_38: vec3<f32>;
    var param_39: vec3<f32>;
    var param_40: vec3<f32>;
    var origin_1: vec2<i32>;
    var around: vec2<f32>;
    var param_41: vec2<i32>;
    var param_42: vec2<i32>;
    var y_3: i32;
    var x_3: i32;
    var m_4: vec4<f32>;
    var param_43: vec4<f32>;
    var param_44: vec2<f32>;
    var ring: i32;
    var radius: f32;
    var k_1: i32;
    var angle: f32;
    var offset_1: vec2<i32>;
    var m_5: vec4<f32>;
    var n: vec4<f32>;
    var result: vec3<f32>;
    var param_45: vec3<f32>;
    var param_46: vec3<f32>;
    var param_47: vec3<f32>;
    var phi_1255_: bool;
    var phi_1297_: bool;
    var phi_1304_: bool;
    var phi_1311_: bool;
    var phi_1414_: bool;
    var phi_1426_: bool;
    var phi_1583_: bool;
    var phi_1599_: bool;

    let _e139 = blend_1[3u];
    if (_e139 > 1.5f) {
        let _e141 = gl_FragCoord_1;
        param_26 = vec2<i32>(_e141.xy);
        let _e144 = motionTile_u0028_vi2_u003b((&param_26));
        pixel = _e144;
        return;
    }
    let _e145 = textureDimensions(sceneColorTexture, 0i);
    size_5 = vec2<i32>(_e145);
    let _e148 = blend_1[3u];
    if (_e148 > 0.5f) {
        let _e150 = texCoord_1;
        param_27 = _e150;
        let _e151 = size_5;
        param_28 = _e151;
        let _e152 = reconstruct_u0028_vf2_u003b_vi2_u003b((&param_27), (&param_28));
        pixel = _e152;
        return;
    }
    let _e153 = gl_FragCoord_1;
    p_4 = vec2<i32>(_e153.xy);
    let _e156 = p_4;
    let _e157 = textureLoad(sceneColorTexture, _e156, 0i);
    current = _e157;
    let _e159 = blend_1[2u];
    if (_e159 > 0.5f) {
        let _e161 = current;
        pixel = _e161;
        return;
    }
    m1_ = vec3<f32>(0f, 0f, 0f);
    m2_ = vec3<f32>(0f, 0f, 0f);
    low_2 = vec3<f32>(1000000000f, 1000000000f, 1000000000f);
    high_2 = vec3<f32>(-1000000000f, -1000000000f, -1000000000f);
    let _e162 = size_5;
    pixels_3 = (vec2<f32>(_e162) * 0.5f);
    moving = 0f;
    nearest_1 = -1f;
    motion_1 = vec4<f32>(0f, 0f, 0f, 0f);
    y_2 = -1i;
    loop {
        let _e165 = y_2;
        if (_e165 <= 1i) {
            x_2 = -1i;
            loop {
                let _e167 = x_2;
                if (_e167 <= 1i) {
                    let _e169 = p_4;
                    let _e170 = x_2;
                    let _e171 = y_2;
                    q_1 = (_e169 + vec2<i32>(_e170, _e171));
                    let _e174 = q_1;
                    param_29 = _e174;
                    let _e175 = size_5;
                    param_30 = _e175;
                    let _e176 = neighbor_u0028_vi2_u003b_vi2_u003b((&param_29), (&param_30));
                    c_7 = _e176;
                    let _e177 = c_7;
                    let _e178 = m1_;
                    m1_ = (_e178 + _e177);
                    let _e180 = c_7;
                    let _e181 = c_7;
                    let _e183 = m2_;
                    m2_ = (_e183 + (_e180 * _e181));
                    let _e185 = low_2;
                    let _e186 = c_7;
                    low_2 = min(_e185, _e186);
                    let _e188 = high_2;
                    let _e189 = c_7;
                    high_2 = max(_e188, _e189);
                    let _e191 = q_1;
                    let _e192 = size_5;
                    let _e196 = textureLoad(motionVectorsTexture, clamp(_e191, vec2<i32>(0i, 0i), (_e192 - vec2(1i))), 0i);
                    m_3 = _e196;
                    let _e197 = moving;
                    let _e198 = m_3;
                    param_31 = _e198;
                    let _e199 = pixels_3;
                    param_32 = _e199;
                    let _e200 = speed_u0028_vf4_u003b_vf2_u003b((&param_31), (&param_32));
                    moving = max(_e197, _e200);
                    let _e203 = m_3[3u];
                    let _e204 = (_e203 > 0f);
                    phi_1255_ = _e204;
                    if _e204 {
                        let _e206 = m_3[2u];
                        let _e207 = nearest_1;
                        phi_1255_ = (_e206 > _e207);
                    }
                    let _e210 = phi_1255_;
                    if _e210 {
                        let _e212 = m_3[2u];
                        nearest_1 = _e212;
                        let _e213 = m_3;
                        motion_1 = _e213;
                    }
                    continue;
                } else {
                    break;
                }
                continuing {
                    let _e214 = x_2;
                    x_2 = (_e214 + 1i);
                }
            }
            continue;
        } else {
            break;
        }
        continuing {
            let _e216 = y_2;
            y_2 = (_e216 + 1i);
        }
    }
    let _e218 = p_4;
    let _e222 = size_5;
    uv_2 = ((vec2<f32>(_e218) + vec2(0.5f)) / vec2<f32>(_e222));
    let _e225 = uv_2;
    let _e226 = motion_1;
    let _e230 = motion_1[3u];
    previous = (_e225 - ((_e226.xy * vec2<f32>(0.5f, -0.5f)) * step(0.75f, _e230)));
    let _e234 = current;
    param_33 = max(_e234.xyz, vec3<f32>(0f, 0f, 0f));
    let _e237 = toWeighted_u0028_vf3_u003b((&param_33));
    now_1 = _e237;
    let _e239 = motion_1[3u];
    let _e240 = (_e239 > 0f);
    phi_1297_ = _e240;
    if _e240 {
        let _e242 = motion_1[3u];
        phi_1297_ = (_e242 < 0.75f);
    }
    let _e245 = phi_1297_;
    phi_1304_ = _e245;
    if !(_e245) {
        let _e247 = previous;
        phi_1304_ = any((_e247 < vec2<f32>(0f, 0f)));
    }
    let _e251 = phi_1304_;
    phi_1311_ = _e251;
    if !(_e251) {
        let _e253 = previous;
        phi_1311_ = any((_e253 > vec2<f32>(1f, 1f)));
    }
    let _e257 = phi_1311_;
    if _e257 {
        let _e258 = current;
        pixel = _e258;
        return;
    }
    let _e259 = size_5;
    let _e261 = previous;
    param_34 = _e261;
    param_35 = vec2<f32>(_e259);
    let _e262 = history_u0028_vf2_u003b_vf2_u003b((&param_34), (&param_35));
    param_36 = _e262;
    let _e263 = toWeighted_u0028_vf3_u003b((&param_36));
    param_37 = _e263;
    let _e264 = toYCoCg_u0028_vf3_u003b((&param_37));
    raw = _e264;
    let _e266 = sampleOffset_1[2u];
    if (_e266 > 0.5f) {
        let _e268 = low_2;
        let _e269 = raw;
        let _e271 = raw;
        let _e272 = high_2;
        outside = max((_e268 - _e269), (_e271 - _e272));
        let _e276 = outside[0u];
        let _e278 = outside[1u];
        let _e280 = outside[2u];
        change = max(_e276, max(_e278, _e280));
        let _e283 = moving;
        let _e284 = change;
        moving = max(_e283, (0.25f * smoothstep(0.04f, 0.2f, _e284)));
    }
    let _e288 = m1_;
    mean_1 = (_e288 / vec3(9f));
    let _e291 = m2_;
    let _e294 = mean_1;
    let _e295 = mean_1;
    deviation = sqrt(max(((_e291 / vec3(9f)) - (_e294 * _e295)), vec3<f32>(0f, 0f, 0f)));
    let _e300 = low_2;
    let _e301 = mean_1;
    let _e302 = deviation;
    low_2 = max(_e300, (_e301 - (_e302 * 1.25f)));
    let _e306 = high_2;
    let _e307 = mean_1;
    let _e308 = deviation;
    high_2 = min(_e306, (_e307 + (_e308 * 1.25f)));
    let _e312 = raw;
    param_38 = _e312;
    let _e313 = low_2;
    param_39 = _e313;
    let _e314 = high_2;
    param_40 = _e314;
    let _e315 = clipToBox_u0028_vf3_u003b_vf3_u003b_vf3_u003b((&param_38), (&param_39), (&param_40));
    past_1 = _e315;
    let _e316 = nearest_1;
    let _e318 = moving;
    let _e320 = ((_e316 < 0.9f) && (_e318 < 0.25f));
    phi_1414_ = _e320;
    if _e320 {
        let _e321 = previous;
        let _e322 = size_5;
        let _e326 = size_5;
        let _e330 = textureLoad(previousMotionTexture, clamp(vec2<i32>((_e321 * vec2<f32>(_e322))), vec2<i32>(0i, 0i), (_e326 - vec2(1i))), 0i);
        phi_1414_ = (_e330.z >= 0.9f);
    }
    let _e334 = phi_1414_;
    if _e334 {
        moving = 1f;
    }
    let _e335 = moving;
    let _e336 = (_e335 < 0.25f);
    phi_1426_ = _e336;
    if _e336 {
        let _e337 = raw;
        let _e338 = past_1;
        phi_1426_ = any((_e337 != _e338));
    }
    let _e342 = phi_1426_;
    if _e342 {
        let _e343 = previous;
        let _e344 = size_5;
        origin_1 = vec2<i32>((_e343 * vec2<f32>(_e344)));
        let _e348 = p_4;
        param_41 = _e348;
        let _e349 = size_5;
        param_42 = _e349;
        let _e350 = motionNear_u0028_vi2_u003b_vi2_u003b((&param_41), (&param_42));
        around = _e350;
        let _e352 = around[1u];
        let _e353 = moving;
        if (_e352 > _e353) {
            y_3 = -1i;
            loop {
                let _e355 = y_3;
                if (_e355 <= 1i) {
                    x_3 = -1i;
                    loop {
                        let _e357 = x_3;
                        if (_e357 <= 1i) {
                            let _e359 = origin_1;
                            let _e360 = x_3;
                            let _e361 = y_3;
                            let _e364 = size_5;
                            let _e368 = textureLoad(previousMotionTexture, clamp((_e359 + vec2<i32>(_e360, _e361)), vec2<i32>(0i, 0i), (_e364 - vec2(1i))), 0i);
                            m_4 = _e368;
                            let _e369 = moving;
                            let _e370 = m_4;
                            param_43 = _e370;
                            let _e371 = pixels_3;
                            param_44 = _e371;
                            let _e372 = speed_u0028_vf4_u003b_vf2_u003b((&param_43), (&param_44));
                            moving = max(_e369, _e372);
                            continue;
                        } else {
                            break;
                        }
                        continuing {
                            let _e374 = x_3;
                            x_3 = (_e374 + 1i);
                        }
                    }
                    continue;
                } else {
                    break;
                }
                continuing {
                    let _e376 = y_3;
                    y_3 = (_e376 + 1i);
                }
            }
        }
        ring = 0i;
        loop {
            let _e378 = ring;
            let _e380 = moving;
            if ((_e378 < 3i) && (_e380 < 0.25f)) {
                let _e383 = ring;
                radius = (3f * f32((1i << u32(_e383))));
                let _e389 = around[0u];
                let _e391 = around[1u];
                let _e393 = radius;
                if (max(_e389, _e391) < (_e393 - 2f)) {
                    break;
                }
                k_1 = 0i;
                loop {
                    let _e396 = k_1;
                    let _e398 = moving;
                    if ((_e396 < 16i) && (_e398 < 0.25f)) {
                        let _e401 = k_1;
                        angle = (f32(_e401) * 0.3926991f);
                        let _e404 = angle;
                        let _e406 = angle;
                        let _e409 = radius;
                        offset_1 = vec2<i32>(round((vec2<f32>(cos(_e404), sin(_e406)) * _e409)));
                        let _e413 = p_4;
                        let _e414 = offset_1;
                        let _e416 = size_5;
                        let _e420 = textureLoad(motionVectorsTexture, clamp((_e413 + _e414), vec2<i32>(0i, 0i), (_e416 - vec2(1i))), 0i);
                        m_5 = _e420;
                        let _e421 = origin_1;
                        let _e422 = offset_1;
                        let _e424 = size_5;
                        let _e428 = textureLoad(previousMotionTexture, clamp((_e421 + _e422), vec2<i32>(0i, 0i), (_e424 - vec2(1i))), 0i);
                        n = _e428;
                        let _e430 = m_5[3u];
                        let _e431 = (_e430 > 0.75f);
                        phi_1583_ = _e431;
                        if _e431 {
                            let _e432 = m_5;
                            let _e434 = pixels_3;
                            let _e437 = radius;
                            phi_1583_ = (length((_e432.xy * _e434)) >= (_e437 - 2f));
                        }
                        let _e441 = phi_1583_;
                        if _e441 {
                            moving = 1f;
                        }
                        let _e443 = n[3u];
                        let _e444 = (_e443 > 0.75f);
                        phi_1599_ = _e444;
                        if _e444 {
                            let _e445 = n;
                            let _e447 = pixels_3;
                            let _e450 = radius;
                            phi_1599_ = (length((_e445.xy * _e447)) >= (_e450 - 2f));
                        }
                        let _e454 = phi_1599_;
                        if _e454 {
                            moving = 1f;
                        }
                        continue;
                    } else {
                        break;
                    }
                    continuing {
                        let _e455 = k_1;
                        k_1 = (_e455 + 1i);
                    }
                }
                continue;
            } else {
                break;
            }
            continuing {
                let _e457 = ring;
                ring = (_e457 + 1i);
            }
        }
    }
    let _e459 = raw;
    let _e460 = past_1;
    let _e461 = moving;
    past_1 = mix(_e459, _e460, vec3(mix(0.5f, 1f, clamp((_e461 / 0.25f), 0f, 1f))));
    let _e467 = now_1;
    param_45 = _e467;
    let _e468 = toYCoCg_u0028_vf3_u003b((&param_45));
    let _e469 = past_1;
    let _e471 = blend_1[0u];
    result = mix(_e468, _e469, vec3(_e471));
    let _e474 = result;
    param_46 = _e474;
    let _e475 = fromYCoCg_u0028_vf3_u003b((&param_46));
    param_47 = _e475;
    let _e476 = fromWeighted_u0028_vf3_u003b((&param_47));
    let _e477 = max(_e476, vec3<f32>(0f, 0f, 0f));
    let _e479 = current[3u];
    pixel = vec4<f32>(_e477.x, _e477.y, _e477.z, _e479);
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
