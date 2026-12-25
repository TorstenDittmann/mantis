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
    let _e80 = (*c);
    return dot(_e80, vec3<f32>(0.2126f, 0.7152f, 0.0722f));
}

fn fromWeighted_u0028_vf3_u003b(c_1: ptr<function, vec3<f32>>) -> vec3<f32> {
    var param: vec3<f32>;

    let _e81 = (*c_1);
    let _e82 = (*c_1);
    param = _e82;
    let _e83 = luma_u0028_vf3_u003b((&param));
    let _e85 = blend_1[1u];
    return (_e81 / vec3(max((1f - (_e83 * _e85)), 0.0001f)));
}

fn fromYCoCg_u0028_vf3_u003b(c_2: ptr<function, vec3<f32>>) -> vec3<f32> {
    let _e81 = (*c_2)[0u];
    let _e83 = (*c_2)[1u];
    let _e86 = (*c_2)[2u];
    let _e89 = (*c_2)[0u];
    let _e91 = (*c_2)[2u];
    let _e94 = (*c_2)[0u];
    let _e96 = (*c_2)[1u];
    let _e99 = (*c_2)[2u];
    return vec3<f32>(((_e81 + _e83) - _e86), (_e89 + _e91), ((_e94 - _e96) - _e99));
}

fn motionNear_u0028_vi2_u003b_vi2_u003b(p: ptr<function, vec2<i32>>, size: ptr<function, vec2<i32>>) -> vec2<f32> {
    var low: vec2<i32>;
    var high: vec2<i32>;
    var most: vec2<f32>;

    let _e84 = (*p);
    let _e87 = (*size);
    low = (clamp((_e84 - vec2(13i)), vec2<i32>(0i, 0i), (_e87 - vec2(1i))) / vec2(32i));
    let _e93 = (*p);
    let _e96 = (*size);
    high = (clamp((_e93 + vec2(13i)), vec2<i32>(0i, 0i), (_e96 - vec2(1i))) / vec2(32i));
    let _e102 = low;
    let _e103 = textureLoad(motionTilesTexture, _e102, 0i);
    let _e105 = high;
    let _e106 = textureLoad(motionTilesTexture, _e105, 0i);
    let _e110 = low[0u];
    let _e112 = high[1u];
    let _e114 = textureLoad(motionTilesTexture, vec2<i32>(_e110, _e112), 0i);
    let _e117 = high[0u];
    let _e119 = low[1u];
    let _e121 = textureLoad(motionTilesTexture, vec2<i32>(_e117, _e119), 0i);
    most = max(max(_e103.xy, _e106.xy), max(_e114.xy, _e121.xy));
    let _e125 = most;
    return (_e125 * 16f);
}

fn clipToBox_u0028_vf3_u003b_vf3_u003b_vf3_u003b(value: ptr<function, vec3<f32>>, low_1: ptr<function, vec3<f32>>, high_1: ptr<function, vec3<f32>>) -> vec3<f32> {
    var center: vec3<f32>;
    var extent: vec3<f32>;
    var offset: vec3<f32>;
    var units: vec3<f32>;
    var largest: f32;
    var local: vec3<f32>;

    let _e88 = (*high_1);
    let _e89 = (*low_1);
    center = ((_e88 + _e89) * 0.5f);
    let _e92 = (*high_1);
    let _e93 = (*low_1);
    extent = (((_e92 - _e93) * 0.5f) + vec3(0.00001f));
    let _e98 = (*value);
    let _e99 = center;
    offset = (_e98 - _e99);
    let _e101 = offset;
    let _e102 = extent;
    units = abs((_e101 / _e102));
    let _e106 = units[0u];
    let _e108 = units[1u];
    let _e110 = units[2u];
    largest = max(_e106, max(_e108, _e110));
    let _e113 = largest;
    if (_e113 > 1f) {
        let _e115 = center;
        let _e116 = offset;
        let _e117 = largest;
        local = (_e115 + (_e116 / vec3(_e117)));
    } else {
        let _e121 = (*value);
        local = _e121;
    }
    let _e122 = local;
    return _e122;
}

fn toYCoCg_u0028_vf3_u003b(c_3: ptr<function, vec3<f32>>) -> vec3<f32> {
    let _e80 = (*c_3);
    let _e82 = (*c_3);
    let _e84 = (*c_3);
    return vec3<f32>(dot(_e80, vec3<f32>(0.25f, 0.5f, 0.25f)), dot(_e82, vec3<f32>(0.5f, 0f, -0.5f)), dot(_e84, vec3<f32>(-0.25f, 0.5f, -0.25f)));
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

    let _e94 = (*uv);
    let _e95 = (*size_1);
    position = (_e94 * _e95);
    let _e97 = position;
    center_1 = (floor((_e97 - vec2(0.5f))) + vec2(0.5f));
    let _e103 = position;
    let _e104 = center_1;
    f = (_e103 - _e104);
    let _e106 = f;
    let _e107 = f;
    let _e108 = f;
    w0_ = (_e106 * (vec2(-0.5f) + (_e107 * (vec2(1f) - (_e108 * 0.5f)))));
    let _e116 = f;
    let _e117 = f;
    let _e119 = f;
    w1_ = (vec2(1f) + ((_e116 * _e117) * (vec2(-2.5f) + (_e119 * 1.5f))));
    let _e126 = f;
    let _e127 = f;
    let _e128 = f;
    w2_ = (_e126 * (vec2(0.5f) + (_e127 * (vec2(2f) - (_e128 * 1.5f)))));
    let _e136 = f;
    let _e137 = f;
    let _e139 = f;
    w3_ = ((_e136 * _e137) * (vec2(-0.5f) + (_e139 * 0.5f)));
    let _e144 = w1_;
    let _e145 = w2_;
    w12_ = (_e144 + _e145);
    let _e147 = center_1;
    let _e150 = (*size_1);
    t0_ = ((_e147 - vec2(1f)) / _e150);
    let _e152 = center_1;
    let _e155 = (*size_1);
    t3_ = ((_e152 + vec2(2f)) / _e155);
    let _e157 = center_1;
    let _e158 = w2_;
    let _e159 = w12_;
    let _e162 = (*size_1);
    t12_ = ((_e157 + (_e158 / _e159)) / _e162);
    let _e165 = t12_[0u];
    let _e167 = t0_[1u];
    let _e169 = textureSample(historyColorTexture, historyColorSampler, vec2<f32>(_e165, _e167));
    let _e172 = w12_[0u];
    let _e174 = w0_[1u];
    let _e178 = t0_[0u];
    let _e180 = t12_[1u];
    let _e182 = textureSample(historyColorTexture, historyColorSampler, vec2<f32>(_e178, _e180));
    let _e185 = w0_[0u];
    let _e187 = w12_[1u];
    let _e191 = t12_;
    let _e192 = textureSample(historyColorTexture, historyColorSampler, _e191);
    let _e195 = w12_[0u];
    let _e197 = w12_[1u];
    let _e202 = t3_[0u];
    let _e204 = t12_[1u];
    let _e206 = textureSample(historyColorTexture, historyColorSampler, vec2<f32>(_e202, _e204));
    let _e209 = w3_[0u];
    let _e211 = w12_[1u];
    let _e216 = t12_[0u];
    let _e218 = t3_[1u];
    let _e220 = textureSample(historyColorTexture, historyColorSampler, vec2<f32>(_e216, _e218));
    let _e223 = w12_[0u];
    let _e225 = w3_[1u];
    sum = (((((_e169.xyz * (_e172 * _e174)) + (_e182.xyz * (_e185 * _e187))) + (_e192.xyz * (_e195 * _e197))) + (_e206.xyz * (_e209 * _e211))) + (_e220.xyz * (_e223 * _e225)));
    let _e230 = w12_[0u];
    let _e232 = w0_[1u];
    let _e235 = w0_[0u];
    let _e237 = w12_[1u];
    let _e241 = w12_[0u];
    let _e243 = w12_[1u];
    let _e247 = w3_[0u];
    let _e249 = w12_[1u];
    let _e253 = w12_[0u];
    let _e255 = w3_[1u];
    weight = (((((_e230 * _e232) + (_e235 * _e237)) + (_e241 * _e243)) + (_e247 * _e249)) + (_e253 * _e255));
    let _e258 = sum;
    let _e259 = weight;
    return max((_e258 / vec3(_e259)), vec3<f32>(0f, 0f, 0f));
}

fn toWeighted_u0028_vf3_u003b(c_4: ptr<function, vec3<f32>>) -> vec3<f32> {
    var param_1: vec3<f32>;

    let _e81 = (*c_4);
    let _e82 = (*c_4);
    param_1 = _e82;
    let _e83 = luma_u0028_vf3_u003b((&param_1));
    let _e85 = blend_1[1u];
    return (_e81 / vec3((1f + (_e83 * _e85))));
}

fn speed_u0028_vf4_u003b_vf2_u003b(m: ptr<function, vec4<f32>>, pixels: ptr<function, vec2<f32>>) -> f32 {
    var phi_172_: bool;

    let _e81 = (*m);
    let _e83 = (*pixels);
    let _e87 = (*m)[3u];
    let _e91 = (*m)[3u];
    let _e92 = (_e91 > 0f);
    phi_172_ = _e92;
    if _e92 {
        let _e94 = (*m)[3u];
        phi_172_ = (_e94 < 0.75f);
    }
    let _e97 = phi_172_;
    return ((length((_e81.xy * _e83)) * step(0.75f, _e87)) + (select(0f, 1f, _e97) * 4f));
}

fn neighbor_u0028_vi2_u003b_vi2_u003b(p_1: ptr<function, vec2<i32>>, size_2: ptr<function, vec2<i32>>) -> vec3<f32> {
    var param_2: vec3<f32>;
    var param_3: vec3<f32>;

    let _e83 = (*p_1);
    let _e84 = (*size_2);
    let _e88 = textureLoad(sceneColorTexture, clamp(_e83, vec2<i32>(0i, 0i), (_e84 - vec2(1i))), 0i);
    param_2 = max(_e88.xyz, vec3<f32>(0f, 0f, 0f));
    let _e91 = toWeighted_u0028_vf3_u003b((&param_2));
    param_3 = _e91;
    let _e92 = toYCoCg_u0028_vf3_u003b((&param_3));
    return _e92;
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
    var mismatch: f32;
    var apart: f32;
    var k: i32;
    var m_2: vec4<f32>;
    var local_1: i32;
    var local_2: i32;
    var trust: f32;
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
    var phi_961_: bool;
    var phi_962_: bool;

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
                    let _e194 = grow;
                    let _e195 = delta;
                    delta = (_e195 * _e194);
                    let _e197 = delta;
                    let _e198 = delta;
                    w = exp((-2f * dot(_e197, _e198)));
                    let _e202 = c_5;
                    let _e203 = w;
                    let _e205 = sharp;
                    sharp = (_e205 + (_e202 * _e203));
                    let _e207 = w;
                    let _e208 = sharpWeight;
                    sharpWeight = (_e208 + _e207);
                    let _e210 = closest;
                    let _e211 = w;
                    closest = max(_e210, _e211);
                    let _e213 = at;
                    let _e214 = textureLoad(motionVectorsTexture, _e213, 0i);
                    m_1 = _e214;
                    let _e216 = m_1[3u];
                    let _e217 = (_e216 > 0f);
                    phi_783_ = _e217;
                    if _e217 {
                        let _e219 = m_1[2u];
                        let _e220 = nearest;
                        phi_783_ = (_e219 > _e220);
                    }
                    let _e223 = phi_783_;
                    if _e223 {
                        let _e224 = m_1;
                        motion = _e224;
                        let _e226 = m_1[2u];
                        nearest = _e226;
                    }
                    continue;
                } else {
                    break;
                }
                continuing {
                    let _e227 = x;
                    x = (_e227 + 1i);
                }
            }
            continue;
        } else {
            break;
        }
        continuing {
            let _e229 = y;
            y = (_e229 + 1i);
        }
    }
    let _e231 = wide;
    let _e232 = wideWeight;
    let _e236 = lo;
    let _e237 = hi;
    now = clamp((_e231 / vec3(max(_e232, 0.0001f))), _e236, _e237);
    let _e239 = (*uv_1);
    let _e240 = motion;
    prev = (_e239 - (_e240.xy * vec2<f32>(0.5f, -0.5f)));
    let _e245 = blend_1[2u];
    let _e246 = (_e245 < 0.5f);
    phi_824_ = _e246;
    if _e246 {
        let _e248 = motion[3u];
        let _e249 = (_e248 == 0f);
        phi_823_ = _e249;
        if !(_e249) {
            let _e252 = motion[3u];
            phi_823_ = (_e252 >= 0.75f);
        }
        let _e255 = phi_823_;
        phi_824_ = _e255;
    }
    let _e257 = phi_824_;
    phi_830_ = _e257;
    if _e257 {
        let _e258 = prev;
        phi_830_ = all((_e258 >= vec2<f32>(0f, 0f)));
    }
    let _e262 = phi_830_;
    phi_837_ = _e262;
    if _e262 {
        let _e263 = prev;
        phi_837_ = all((_e263 < vec2<f32>(1f, 1f)));
    }
    let _e267 = phi_837_;
    if _e267 {
        let _e268 = prev;
        let _e269 = (*size_3);
        origin = vec2<i32>((_e268 * vec2<f32>(_e269)));
        let _e273 = origin;
        let _e274 = textureLoad(previousMotionTexture, _e273, 0i);
        old = _e274;
        let _e275 = motion;
        let _e277 = old;
        let _e280 = (*size_3);
        mismatch = length((((_e275.xy - _e277.xy) * vec2<f32>(_e280)) * 0.5f));
        apart = 1f;
        let _e285 = mismatch;
        if (_e285 > 0.5f) {
            k = 0i;
            loop {
                let _e287 = k;
                if (_e287 < 5i) {
                    let _e289 = origin;
                    let _e290 = k;
                    if (_e290 == 1i) {
                        local_1 = 1i;
                    } else {
                        let _e292 = k;
                        local_1 = select(0i, -1i, (_e292 == 2i));
                    }
                    let _e295 = local_1;
                    let _e296 = k;
                    if (_e296 == 3i) {
                        local_2 = 1i;
                    } else {
                        let _e298 = k;
                        local_2 = select(0i, -1i, (_e298 == 4i));
                    }
                    let _e301 = local_2;
                    let _e304 = (*size_3);
                    let _e308 = textureLoad(previousMotionTexture, clamp((_e289 + vec2<i32>(_e295, _e301)), vec2<i32>(0i, 0i), (_e304 - vec2(1i))), 0i);
                    m_2 = _e308;
                    let _e309 = apart;
                    let _e311 = m_2[2u];
                    let _e313 = motion[2u];
                    let _e317 = motion[2u];
                    apart = min(_e309, (abs((_e311 - _e313)) / max(_e317, 0.000001f)));
                    continue;
                } else {
                    break;
                }
                continuing {
                    let _e321 = k;
                    k = (_e321 + 1i);
                }
            }
        }
        let _e323 = mismatch;
        let _e325 = apart;
        trust = (1f - (smoothstep(0.5f, 3f, _e323) * smoothstep(0.03f, 0.12f, _e325)));
        let _e329 = mismatch;
        let _e330 = (_e329 <= 0.5f);
        phi_962_ = _e330;
        if _e330 {
            let _e332 = old[3u];
            let _e335 = motion[3u];
            let _e337 = ((_e332 > 0f) != (_e335 > 0f));
            phi_961_ = _e337;
            if !(_e337) {
                let _e340 = old[2u];
                let _e342 = motion[2u];
                phi_961_ = (abs((_e340 - _e342)) > 0.01f);
            }
            let _e347 = phi_961_;
            phi_962_ = _e347;
        }
        let _e349 = phi_962_;
        if _e349 {
            trust = 0f;
        }
        let _e350 = textureDimensions(historyColorTexture, 0i);
        let _e353 = prev;
        param_6 = _e353;
        param_7 = vec2<f32>(vec2<i32>(_e350));
        let _e354 = history_u0028_vf2_u003b_vf2_u003b((&param_6), (&param_7));
        param_8 = _e354;
        let _e355 = toWeighted_u0028_vf3_u003b((&param_8));
        param_9 = _e355;
        let _e356 = toYCoCg_u0028_vf3_u003b((&param_9));
        past = _e356;
        let _e357 = past;
        let _e358 = lo;
        let _e359 = hi;
        clipped = clamp(_e357, _e358, _e359);
        let _e362 = blend_1[0u];
        let _e364 = closest;
        fresh = ((1f - _e362) * mix(0.3f, 2.2f, _e364));
        let _e368 = past[0u];
        let _e370 = clipped[0u];
        reactive = smoothstep(0.04f, 0.2f, abs((_e368 - _e370)));
        let _e374 = fresh;
        let _e377 = trust;
        let _e379 = reactive;
        keep = ((clamp((1f - _e374), 0f, 0.98f) * _e377) * (1f - _e379));
        let _e382 = now;
        let _e383 = sharp;
        let _e384 = sharpWeight;
        let _e388 = sharpWeight;
        let _e390 = trust;
        let _e392 = reactive;
        let _e397 = clipped;
        let _e398 = keep;
        now = mix(mix(_e382, (_e383 / vec3(max(_e384, 0.000001f))), vec3(((step(0.00001f, _e388) * _e390) * (1f - _e392)))), _e397, vec3(_e398));
    }
    let _e401 = p_2;
    let _e402 = (*size_3);
    let _e406 = textureLoad(sceneColorTexture, clamp(_e401, vec2<i32>(0i, 0i), (_e402 - vec2(1i))), 0i);
    alpha = _e406.w;
    let _e408 = now;
    param_10 = _e408;
    let _e409 = fromYCoCg_u0028_vf3_u003b((&param_10));
    param_11 = _e409;
    let _e410 = fromWeighted_u0028_vf3_u003b((&param_11));
    let _e411 = max(_e410, vec3<f32>(0f, 0f, 0f));
    let _e412 = alpha;
    return vec4<f32>(_e411.x, _e411.y, _e411.z, _e412);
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

    let _e93 = textureDimensions(motionVectorsTexture, 0i);
    size_4 = vec2<i32>(_e93);
    let _e95 = (*tile);
    start = (_e95 * vec2(32i));
    let _e98 = start;
    let _e101 = size_4;
    end = min((_e98 + vec2(32i)), _e101);
    most_1 = vec2<f32>(0f, 0f);
    let _e103 = size_4;
    pixels_1 = (vec2<f32>(_e103) * 0.5f);
    let _e107 = start[1u];
    y_1 = _e107;
    loop {
        let _e108 = y_1;
        let _e110 = end[1u];
        if (_e108 < _e110) {
            let _e113 = start[0u];
            x_1 = _e113;
            loop {
                let _e114 = x_1;
                let _e116 = end[0u];
                if (_e114 < _e116) {
                    let _e118 = x_1;
                    let _e119 = y_1;
                    p_3 = vec2<i32>(_e118, _e119);
                    let _e121 = most_1;
                    let _e122 = p_3;
                    let _e123 = textureLoad(motionVectorsTexture, _e122, 0i);
                    param_12 = _e123;
                    let _e124 = pixels_1;
                    param_13 = _e124;
                    let _e125 = speed_u0028_vf4_u003b_vf2_u003b((&param_12), (&param_13));
                    let _e126 = p_3;
                    let _e127 = textureLoad(previousMotionTexture, _e126, 0i);
                    param_14 = _e127;
                    let _e128 = pixels_1;
                    param_15 = _e128;
                    let _e129 = speed_u0028_vf4_u003b_vf2_u003b((&param_14), (&param_15));
                    most_1 = max(_e121, vec2<f32>(_e125, _e129));
                    continue;
                } else {
                    break;
                }
                continuing {
                    let _e132 = x_1;
                    x_1 = (_e132 + 1i);
                }
            }
            continue;
        } else {
            break;
        }
        continuing {
            let _e134 = y_1;
            y_1 = (_e134 + 1i);
        }
    }
    let _e136 = most_1;
    steps = min((ceil(((_e136 / vec2(16f)) * 255f)) + vec2(0.25f)), vec2(255f));
    let _e145 = steps;
    let _e148 = most_1;
    let _e150 = select(vec2<f32>(0f, 0f), (_e145 / vec2(255f)), (_e148 > vec2<f32>(0f, 0f)));
    return vec4<f32>(_e150.x, _e150.y, 0f, 1f);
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
    var phi_1190_: bool;
    var phi_1243_: bool;
    var phi_1250_: bool;
    var phi_1257_: bool;
    var phi_1333_: bool;
    var phi_1345_: bool;
    var phi_1501_: bool;
    var phi_1517_: bool;

    let _e139 = blend_1[3u];
    if (_e139 > 1.5f) {
        let _e141 = gl_FragCoord_1;
        param_16 = vec2<i32>(_e141.xy);
        let _e144 = motionTile_u0028_vi2_u003b((&param_16));
        pixel = _e144;
        return;
    }
    let _e145 = textureDimensions(sceneColorTexture, 0i);
    size_5 = vec2<i32>(_e145);
    let _e148 = blend_1[3u];
    if (_e148 > 0.5f) {
        let _e150 = texCoord_1;
        param_17 = _e150;
        let _e151 = size_5;
        param_18 = _e151;
        let _e152 = reconstruct_u0028_vf2_u003b_vi2_u003b((&param_17), (&param_18));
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
    pixels_2 = (vec2<f32>(_e162) * 0.5f);
    moving = 0f;
    nearest_1 = -1f;
    let _e165 = p_4;
    closest_1 = _e165;
    y_2 = -1i;
    loop {
        let _e166 = y_2;
        if (_e166 <= 1i) {
            x_2 = -1i;
            loop {
                let _e168 = x_2;
                if (_e168 <= 1i) {
                    let _e170 = p_4;
                    let _e171 = x_2;
                    let _e172 = y_2;
                    q_1 = (_e170 + vec2<i32>(_e171, _e172));
                    let _e175 = q_1;
                    param_19 = _e175;
                    let _e176 = size_5;
                    param_20 = _e176;
                    let _e177 = neighbor_u0028_vi2_u003b_vi2_u003b((&param_19), (&param_20));
                    c_6 = _e177;
                    let _e178 = c_6;
                    let _e179 = m1_;
                    m1_ = (_e179 + _e178);
                    let _e181 = c_6;
                    let _e182 = c_6;
                    let _e184 = m2_;
                    m2_ = (_e184 + (_e181 * _e182));
                    let _e186 = low_2;
                    let _e187 = c_6;
                    low_2 = min(_e186, _e187);
                    let _e189 = high_2;
                    let _e190 = c_6;
                    high_2 = max(_e189, _e190);
                    let _e192 = q_1;
                    let _e193 = size_5;
                    let _e197 = textureLoad(motionVectorsTexture, clamp(_e192, vec2<i32>(0i, 0i), (_e193 - vec2(1i))), 0i);
                    m_3 = _e197;
                    let _e198 = moving;
                    let _e199 = m_3;
                    param_21 = _e199;
                    let _e200 = pixels_2;
                    param_22 = _e200;
                    let _e201 = speed_u0028_vf4_u003b_vf2_u003b((&param_21), (&param_22));
                    moving = max(_e198, _e201);
                    let _e204 = m_3[3u];
                    let _e205 = (_e204 > 0f);
                    phi_1190_ = _e205;
                    if _e205 {
                        let _e207 = m_3[2u];
                        let _e208 = nearest_1;
                        phi_1190_ = (_e207 > _e208);
                    }
                    let _e211 = phi_1190_;
                    if _e211 {
                        let _e213 = m_3[2u];
                        nearest_1 = _e213;
                        let _e214 = q_1;
                        let _e215 = size_5;
                        closest_1 = clamp(_e214, vec2<i32>(0i, 0i), (_e215 - vec2(1i)));
                    }
                    continue;
                } else {
                    break;
                }
                continuing {
                    let _e219 = x_2;
                    x_2 = (_e219 + 1i);
                }
            }
            continue;
        } else {
            break;
        }
        continuing {
            let _e221 = y_2;
            y_2 = (_e221 + 1i);
        }
    }
    let _e223 = closest_1;
    let _e224 = textureLoad(motionVectorsTexture, _e223, 0i);
    motion_1 = _e224;
    let _e225 = p_4;
    let _e229 = size_5;
    uv_2 = ((vec2<f32>(_e225) + vec2(0.5f)) / vec2<f32>(_e229));
    let _e232 = uv_2;
    let _e233 = motion_1;
    let _e237 = motion_1[3u];
    previous = (_e232 - ((_e233.xy * vec2<f32>(0.5f, -0.5f)) * step(0.75f, _e237)));
    let _e241 = current;
    param_23 = max(_e241.xyz, vec3<f32>(0f, 0f, 0f));
    let _e244 = toWeighted_u0028_vf3_u003b((&param_23));
    now_1 = _e244;
    let _e246 = motion_1[3u];
    let _e247 = (_e246 > 0f);
    phi_1243_ = _e247;
    if _e247 {
        let _e249 = motion_1[3u];
        phi_1243_ = (_e249 < 0.75f);
    }
    let _e252 = phi_1243_;
    phi_1250_ = _e252;
    if !(_e252) {
        let _e254 = previous;
        phi_1250_ = any((_e254 < vec2<f32>(0f, 0f)));
    }
    let _e258 = phi_1250_;
    phi_1257_ = _e258;
    if !(_e258) {
        let _e260 = previous;
        phi_1257_ = any((_e260 > vec2<f32>(1f, 1f)));
    }
    let _e264 = phi_1257_;
    if _e264 {
        let _e265 = current;
        pixel = _e265;
        return;
    }
    let _e266 = m1_;
    mean = (_e266 / vec3(9f));
    let _e269 = m2_;
    let _e272 = mean;
    let _e273 = mean;
    deviation = sqrt(max(((_e269 / vec3(9f)) - (_e272 * _e273)), vec3<f32>(0f, 0f, 0f)));
    let _e278 = low_2;
    let _e279 = mean;
    let _e280 = deviation;
    low_2 = max(_e278, (_e279 - (_e280 * 1.25f)));
    let _e284 = high_2;
    let _e285 = mean;
    let _e286 = deviation;
    high_2 = min(_e284, (_e285 + (_e286 * 1.25f)));
    let _e290 = size_5;
    let _e292 = previous;
    param_24 = _e292;
    param_25 = vec2<f32>(_e290);
    let _e293 = history_u0028_vf2_u003b_vf2_u003b((&param_24), (&param_25));
    param_26 = _e293;
    let _e294 = toWeighted_u0028_vf3_u003b((&param_26));
    param_27 = _e294;
    let _e295 = toYCoCg_u0028_vf3_u003b((&param_27));
    raw = _e295;
    let _e296 = raw;
    param_28 = _e296;
    let _e297 = low_2;
    param_29 = _e297;
    let _e298 = high_2;
    param_30 = _e298;
    let _e299 = clipToBox_u0028_vf3_u003b_vf3_u003b_vf3_u003b((&param_28), (&param_29), (&param_30));
    past_1 = _e299;
    let _e300 = nearest_1;
    let _e302 = moving;
    let _e304 = ((_e300 < 0.9f) && (_e302 < 0.25f));
    phi_1333_ = _e304;
    if _e304 {
        let _e305 = previous;
        let _e306 = size_5;
        let _e310 = size_5;
        let _e314 = textureLoad(previousMotionTexture, clamp(vec2<i32>((_e305 * vec2<f32>(_e306))), vec2<i32>(0i, 0i), (_e310 - vec2(1i))), 0i);
        phi_1333_ = (_e314.z >= 0.9f);
    }
    let _e318 = phi_1333_;
    if _e318 {
        moving = 1f;
    }
    let _e319 = moving;
    let _e320 = (_e319 < 0.25f);
    phi_1345_ = _e320;
    if _e320 {
        let _e321 = raw;
        let _e322 = past_1;
        phi_1345_ = any((_e321 != _e322));
    }
    let _e326 = phi_1345_;
    if _e326 {
        let _e327 = previous;
        let _e328 = size_5;
        origin_1 = vec2<i32>((_e327 * vec2<f32>(_e328)));
        let _e332 = p_4;
        param_31 = _e332;
        let _e333 = size_5;
        param_32 = _e333;
        let _e334 = motionNear_u0028_vi2_u003b_vi2_u003b((&param_31), (&param_32));
        around = _e334;
        let _e336 = around[1u];
        let _e337 = moving;
        if (_e336 > _e337) {
            y_3 = -1i;
            loop {
                let _e339 = y_3;
                if (_e339 <= 1i) {
                    x_3 = -1i;
                    loop {
                        let _e341 = x_3;
                        if (_e341 <= 1i) {
                            let _e343 = origin_1;
                            let _e344 = x_3;
                            let _e345 = y_3;
                            let _e348 = size_5;
                            let _e352 = textureLoad(previousMotionTexture, clamp((_e343 + vec2<i32>(_e344, _e345)), vec2<i32>(0i, 0i), (_e348 - vec2(1i))), 0i);
                            m_4 = _e352;
                            let _e353 = moving;
                            let _e354 = m_4;
                            param_33 = _e354;
                            let _e355 = pixels_2;
                            param_34 = _e355;
                            let _e356 = speed_u0028_vf4_u003b_vf2_u003b((&param_33), (&param_34));
                            moving = max(_e353, _e356);
                            continue;
                        } else {
                            break;
                        }
                        continuing {
                            let _e358 = x_3;
                            x_3 = (_e358 + 1i);
                        }
                    }
                    continue;
                } else {
                    break;
                }
                continuing {
                    let _e360 = y_3;
                    y_3 = (_e360 + 1i);
                }
            }
        }
        ring = 0i;
        loop {
            let _e362 = ring;
            let _e364 = moving;
            if ((_e362 < 3i) && (_e364 < 0.25f)) {
                let _e367 = ring;
                radius = (3f * f32((1i << u32(_e367))));
                let _e373 = around[0u];
                let _e375 = around[1u];
                let _e377 = radius;
                if (max(_e373, _e375) < (_e377 - 2f)) {
                    break;
                }
                k_1 = 0i;
                loop {
                    let _e380 = k_1;
                    let _e382 = moving;
                    if ((_e380 < 16i) && (_e382 < 0.25f)) {
                        let _e385 = k_1;
                        angle = (f32(_e385) * 0.3926991f);
                        let _e388 = angle;
                        let _e390 = angle;
                        let _e393 = radius;
                        offset_1 = vec2<i32>(round((vec2<f32>(cos(_e388), sin(_e390)) * _e393)));
                        let _e397 = p_4;
                        let _e398 = offset_1;
                        let _e400 = size_5;
                        let _e404 = textureLoad(motionVectorsTexture, clamp((_e397 + _e398), vec2<i32>(0i, 0i), (_e400 - vec2(1i))), 0i);
                        m_5 = _e404;
                        let _e405 = origin_1;
                        let _e406 = offset_1;
                        let _e408 = size_5;
                        let _e412 = textureLoad(previousMotionTexture, clamp((_e405 + _e406), vec2<i32>(0i, 0i), (_e408 - vec2(1i))), 0i);
                        n = _e412;
                        let _e414 = m_5[3u];
                        let _e415 = (_e414 > 0.75f);
                        phi_1501_ = _e415;
                        if _e415 {
                            let _e416 = m_5;
                            let _e418 = pixels_2;
                            let _e421 = radius;
                            phi_1501_ = (length((_e416.xy * _e418)) >= (_e421 - 2f));
                        }
                        let _e425 = phi_1501_;
                        if _e425 {
                            moving = 1f;
                        }
                        let _e427 = n[3u];
                        let _e428 = (_e427 > 0.75f);
                        phi_1517_ = _e428;
                        if _e428 {
                            let _e429 = n;
                            let _e431 = pixels_2;
                            let _e434 = radius;
                            phi_1517_ = (length((_e429.xy * _e431)) >= (_e434 - 2f));
                        }
                        let _e438 = phi_1517_;
                        if _e438 {
                            moving = 1f;
                        }
                        continue;
                    } else {
                        break;
                    }
                    continuing {
                        let _e439 = k_1;
                        k_1 = (_e439 + 1i);
                    }
                }
                continue;
            } else {
                break;
            }
            continuing {
                let _e441 = ring;
                ring = (_e441 + 1i);
            }
        }
    }
    let _e443 = raw;
    let _e444 = past_1;
    let _e445 = moving;
    past_1 = mix(_e443, _e444, vec3(mix(0.5f, 1f, clamp((_e445 / 0.25f), 0f, 1f))));
    let _e451 = now_1;
    param_35 = _e451;
    let _e452 = toYCoCg_u0028_vf3_u003b((&param_35));
    let _e453 = past_1;
    let _e455 = blend_1[0u];
    result = mix(_e452, _e453, vec3(_e455));
    let _e458 = result;
    param_36 = _e458;
    let _e459 = fromYCoCg_u0028_vf3_u003b((&param_36));
    param_37 = _e459;
    let _e460 = fromWeighted_u0028_vf3_u003b((&param_37));
    let _e461 = max(_e460, vec3<f32>(0f, 0f, 0f));
    let _e463 = current[3u];
    pixel = vec4<f32>(_e461.x, _e461.y, _e461.z, _e463);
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
