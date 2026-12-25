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
    let _e73 = (*c);
    return dot(_e73, vec3<f32>(0.2126f, 0.7152f, 0.0722f));
}

fn fromWeighted_u0028_vf3_u003b(c_1: ptr<function, vec3<f32>>) -> vec3<f32> {
    var param: vec3<f32>;

    let _e74 = (*c_1);
    let _e75 = (*c_1);
    param = _e75;
    let _e76 = luma_u0028_vf3_u003b((&param));
    let _e78 = blend_1[1u];
    return (_e74 / vec3(max((1f - (_e76 * _e78)), 0.0001f)));
}

fn fromYCoCg_u0028_vf3_u003b(c_2: ptr<function, vec3<f32>>) -> vec3<f32> {
    let _e74 = (*c_2)[0u];
    let _e76 = (*c_2)[1u];
    let _e79 = (*c_2)[2u];
    let _e82 = (*c_2)[0u];
    let _e84 = (*c_2)[2u];
    let _e87 = (*c_2)[0u];
    let _e89 = (*c_2)[1u];
    let _e92 = (*c_2)[2u];
    return vec3<f32>(((_e74 + _e76) - _e79), (_e82 + _e84), ((_e87 - _e89) - _e92));
}

fn motionNear_u0028_vi2_u003b_vi2_u003b(p: ptr<function, vec2<i32>>, size: ptr<function, vec2<i32>>) -> vec2<f32> {
    var low: vec2<i32>;
    var high: vec2<i32>;
    var most: vec2<f32>;

    let _e77 = (*p);
    let _e80 = (*size);
    low = (clamp((_e77 - vec2(13i)), vec2<i32>(0i, 0i), (_e80 - vec2(1i))) / vec2(32i));
    let _e86 = (*p);
    let _e89 = (*size);
    high = (clamp((_e86 + vec2(13i)), vec2<i32>(0i, 0i), (_e89 - vec2(1i))) / vec2(32i));
    let _e95 = low;
    let _e96 = textureLoad(motionTilesTexture, _e95, 0i);
    let _e98 = high;
    let _e99 = textureLoad(motionTilesTexture, _e98, 0i);
    let _e103 = low[0u];
    let _e105 = high[1u];
    let _e107 = textureLoad(motionTilesTexture, vec2<i32>(_e103, _e105), 0i);
    let _e110 = high[0u];
    let _e112 = low[1u];
    let _e114 = textureLoad(motionTilesTexture, vec2<i32>(_e110, _e112), 0i);
    most = max(max(_e96.xy, _e99.xy), max(_e107.xy, _e114.xy));
    let _e118 = most;
    return (_e118 * 16f);
}

fn clipToBox_u0028_vf3_u003b_vf3_u003b_vf3_u003b(value: ptr<function, vec3<f32>>, low_1: ptr<function, vec3<f32>>, high_1: ptr<function, vec3<f32>>) -> vec3<f32> {
    var center: vec3<f32>;
    var extent: vec3<f32>;
    var offset: vec3<f32>;
    var units: vec3<f32>;
    var largest: f32;
    var local: vec3<f32>;

    let _e81 = (*high_1);
    let _e82 = (*low_1);
    center = ((_e81 + _e82) * 0.5f);
    let _e85 = (*high_1);
    let _e86 = (*low_1);
    extent = (((_e85 - _e86) * 0.5f) + vec3(0.00001f));
    let _e91 = (*value);
    let _e92 = center;
    offset = (_e91 - _e92);
    let _e94 = offset;
    let _e95 = extent;
    units = abs((_e94 / _e95));
    let _e99 = units[0u];
    let _e101 = units[1u];
    let _e103 = units[2u];
    largest = max(_e99, max(_e101, _e103));
    let _e106 = largest;
    if (_e106 > 1f) {
        let _e108 = center;
        let _e109 = offset;
        let _e110 = largest;
        local = (_e108 + (_e109 / vec3(_e110)));
    } else {
        let _e114 = (*value);
        local = _e114;
    }
    let _e115 = local;
    return _e115;
}

fn toYCoCg_u0028_vf3_u003b(c_3: ptr<function, vec3<f32>>) -> vec3<f32> {
    let _e73 = (*c_3);
    let _e75 = (*c_3);
    let _e77 = (*c_3);
    return vec3<f32>(dot(_e73, vec3<f32>(0.25f, 0.5f, 0.25f)), dot(_e75, vec3<f32>(0.5f, 0f, -0.5f)), dot(_e77, vec3<f32>(-0.25f, 0.5f, -0.25f)));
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

    let _e87 = (*uv);
    let _e88 = (*size_1);
    position = (_e87 * _e88);
    let _e90 = position;
    center_1 = (floor((_e90 - vec2(0.5f))) + vec2(0.5f));
    let _e96 = position;
    let _e97 = center_1;
    f = (_e96 - _e97);
    let _e99 = f;
    let _e100 = f;
    let _e101 = f;
    w0_ = (_e99 * (vec2(-0.5f) + (_e100 * (vec2(1f) - (_e101 * 0.5f)))));
    let _e109 = f;
    let _e110 = f;
    let _e112 = f;
    w1_ = (vec2(1f) + ((_e109 * _e110) * (vec2(-2.5f) + (_e112 * 1.5f))));
    let _e119 = f;
    let _e120 = f;
    let _e121 = f;
    w2_ = (_e119 * (vec2(0.5f) + (_e120 * (vec2(2f) - (_e121 * 1.5f)))));
    let _e129 = f;
    let _e130 = f;
    let _e132 = f;
    w3_ = ((_e129 * _e130) * (vec2(-0.5f) + (_e132 * 0.5f)));
    let _e137 = w1_;
    let _e138 = w2_;
    w12_ = (_e137 + _e138);
    let _e140 = center_1;
    let _e143 = (*size_1);
    t0_ = ((_e140 - vec2(1f)) / _e143);
    let _e145 = center_1;
    let _e148 = (*size_1);
    t3_ = ((_e145 + vec2(2f)) / _e148);
    let _e150 = center_1;
    let _e151 = w2_;
    let _e152 = w12_;
    let _e155 = (*size_1);
    t12_ = ((_e150 + (_e151 / _e152)) / _e155);
    let _e158 = t12_[0u];
    let _e160 = t0_[1u];
    let _e162 = textureSample(historyColorTexture, historyColorSampler, vec2<f32>(_e158, _e160));
    let _e165 = w12_[0u];
    let _e167 = w0_[1u];
    let _e171 = t0_[0u];
    let _e173 = t12_[1u];
    let _e175 = textureSample(historyColorTexture, historyColorSampler, vec2<f32>(_e171, _e173));
    let _e178 = w0_[0u];
    let _e180 = w12_[1u];
    let _e184 = t12_;
    let _e185 = textureSample(historyColorTexture, historyColorSampler, _e184);
    let _e188 = w12_[0u];
    let _e190 = w12_[1u];
    let _e195 = t3_[0u];
    let _e197 = t12_[1u];
    let _e199 = textureSample(historyColorTexture, historyColorSampler, vec2<f32>(_e195, _e197));
    let _e202 = w3_[0u];
    let _e204 = w12_[1u];
    let _e209 = t12_[0u];
    let _e211 = t3_[1u];
    let _e213 = textureSample(historyColorTexture, historyColorSampler, vec2<f32>(_e209, _e211));
    let _e216 = w12_[0u];
    let _e218 = w3_[1u];
    sum = (((((_e162.xyz * (_e165 * _e167)) + (_e175.xyz * (_e178 * _e180))) + (_e185.xyz * (_e188 * _e190))) + (_e199.xyz * (_e202 * _e204))) + (_e213.xyz * (_e216 * _e218)));
    let _e223 = w12_[0u];
    let _e225 = w0_[1u];
    let _e228 = w0_[0u];
    let _e230 = w12_[1u];
    let _e234 = w12_[0u];
    let _e236 = w12_[1u];
    let _e240 = w3_[0u];
    let _e242 = w12_[1u];
    let _e246 = w12_[0u];
    let _e248 = w3_[1u];
    weight = (((((_e223 * _e225) + (_e228 * _e230)) + (_e234 * _e236)) + (_e240 * _e242)) + (_e246 * _e248));
    let _e251 = sum;
    let _e252 = weight;
    return max((_e251 / vec3(_e252)), vec3<f32>(0f, 0f, 0f));
}

fn toWeighted_u0028_vf3_u003b(c_4: ptr<function, vec3<f32>>) -> vec3<f32> {
    var param_1: vec3<f32>;

    let _e74 = (*c_4);
    let _e75 = (*c_4);
    param_1 = _e75;
    let _e76 = luma_u0028_vf3_u003b((&param_1));
    let _e78 = blend_1[1u];
    return (_e74 / vec3((1f + (_e76 * _e78))));
}

fn speed_u0028_vf4_u003b_vf2_u003b(m: ptr<function, vec4<f32>>, pixels: ptr<function, vec2<f32>>) -> f32 {
    var phi_172_: bool;

    let _e74 = (*m);
    let _e76 = (*pixels);
    let _e80 = (*m)[3u];
    let _e84 = (*m)[3u];
    let _e85 = (_e84 > 0f);
    phi_172_ = _e85;
    if _e85 {
        let _e87 = (*m)[3u];
        phi_172_ = (_e87 < 0.75f);
    }
    let _e90 = phi_172_;
    return ((length((_e74.xy * _e76)) * step(0.75f, _e80)) + (select(0f, 1f, _e90) * 4f));
}

fn neighbor_u0028_vi2_u003b_vi2_u003b(p_1: ptr<function, vec2<i32>>, size_2: ptr<function, vec2<i32>>) -> vec3<f32> {
    var param_2: vec3<f32>;
    var param_3: vec3<f32>;

    let _e76 = (*p_1);
    let _e77 = (*size_2);
    let _e81 = textureLoad(sceneColorTexture, clamp(_e76, vec2<i32>(0i, 0i), (_e77 - vec2(1i))), 0i);
    param_2 = max(_e81.xyz, vec3<f32>(0f, 0f, 0f));
    let _e84 = toWeighted_u0028_vf3_u003b((&param_2));
    param_3 = _e84;
    let _e85 = toYCoCg_u0028_vf3_u003b((&param_3));
    return _e85;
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

    let _e111 = (*uv_1);
    let _e112 = (*size_3);
    let _e115 = sampleOffset_1;
    pos = ((_e111 * vec2<f32>(_e112)) + _e115.xy);
    let _e118 = pos;
    p_2 = vec2<i32>(floor(_e118));
    lo = vec3<f32>(1000000000f, 1000000000f, 1000000000f);
    hi = vec3<f32>(-1000000000f, -1000000000f, -1000000000f);
    sum_1 = vec3<f32>(0f, 0f, 0f);
    weight_1 = 0f;
    motion = vec4<f32>(0f, 0f, 0f, 0f);
    nearest = -1f;
    y = -1i;
    loop {
        let _e121 = y;
        if (_e121 <= 1i) {
            x = -1i;
            loop {
                let _e123 = x;
                if (_e123 <= 1i) {
                    let _e125 = p_2;
                    let _e126 = x;
                    let _e127 = y;
                    q = (_e125 + vec2<i32>(_e126, _e127));
                    let _e130 = q;
                    let _e131 = (*size_3);
                    at = clamp(_e130, vec2<i32>(0i, 0i), (_e131 - vec2(1i)));
                    let _e135 = at;
                    param_4 = _e135;
                    let _e136 = (*size_3);
                    param_5 = _e136;
                    let _e137 = neighbor_u0028_vi2_u003b_vi2_u003b((&param_4), (&param_5));
                    c_5 = _e137;
                    let _e138 = lo;
                    let _e139 = c_5;
                    lo = min(_e138, _e139);
                    let _e141 = hi;
                    let _e142 = c_5;
                    hi = max(_e141, _e142);
                    let _e144 = q;
                    let _e148 = pos;
                    delta = ((vec2<f32>(_e144) + vec2(0.5f)) - _e148);
                    let _e150 = delta;
                    let _e151 = delta;
                    d = dot(_e150, _e151);
                    let _e153 = d;
                    t = max(0f, (1f - (_e153 / 2.25f)));
                    let _e157 = t;
                    let _e158 = t;
                    let _e160 = t;
                    w = ((_e157 * _e158) * _e160);
                    let _e162 = c_5;
                    let _e163 = w;
                    let _e165 = sum_1;
                    sum_1 = (_e165 + (_e162 * _e163));
                    let _e167 = w;
                    let _e168 = weight_1;
                    weight_1 = (_e168 + _e167);
                    let _e170 = at;
                    let _e171 = textureLoad(motionVectorsTexture, _e170, 0i);
                    m_1 = _e171;
                    let _e173 = m_1[3u];
                    let _e174 = (_e173 > 0f);
                    phi_746_ = _e174;
                    if _e174 {
                        let _e176 = m_1[2u];
                        let _e177 = nearest;
                        phi_746_ = (_e176 > _e177);
                    }
                    let _e180 = phi_746_;
                    if _e180 {
                        let _e181 = m_1;
                        motion = _e181;
                        let _e183 = m_1[2u];
                        nearest = _e183;
                    }
                    continue;
                } else {
                    break;
                }
                continuing {
                    let _e184 = x;
                    x = (_e184 + 1i);
                }
            }
            continue;
        } else {
            break;
        }
        continuing {
            let _e186 = y;
            y = (_e186 + 1i);
        }
    }
    let _e188 = sum_1;
    let _e189 = weight_1;
    let _e193 = lo;
    let _e194 = hi;
    now = clamp((_e188 / vec3(max(_e189, 0.0001f))), _e193, _e194);
    let _e196 = (*uv_1);
    let _e197 = motion;
    prev = (_e196 - (_e197.xy * vec2<f32>(0.5f, -0.5f)));
    let _e202 = blend_1[2u];
    let _e203 = (_e202 < 0.5f);
    phi_787_ = _e203;
    if _e203 {
        let _e205 = motion[3u];
        let _e206 = (_e205 == 0f);
        phi_786_ = _e206;
        if !(_e206) {
            let _e209 = motion[3u];
            phi_786_ = (_e209 >= 0.75f);
        }
        let _e212 = phi_786_;
        phi_787_ = _e212;
    }
    let _e214 = phi_787_;
    phi_793_ = _e214;
    if _e214 {
        let _e215 = prev;
        phi_793_ = all((_e215 >= vec2<f32>(0f, 0f)));
    }
    let _e219 = phi_793_;
    phi_800_ = _e219;
    if _e219 {
        let _e220 = prev;
        phi_800_ = all((_e220 < vec2<f32>(1f, 1f)));
    }
    let _e224 = phi_800_;
    if _e224 {
        let _e225 = prev;
        let _e226 = (*size_3);
        let _e230 = textureLoad(previousMotionTexture, vec2<i32>((_e225 * vec2<f32>(_e226))), 0i);
        old = _e230;
        let _e231 = motion;
        let _e233 = old;
        let _e236 = (*size_3);
        mismatch = length((((_e231.xy - _e233.xy) * vec2<f32>(_e236)) * 0.5f));
        let _e241 = mismatch;
        trust = (1f - smoothstep(0.5f, 3f, _e241));
        let _e245 = old[3u];
        let _e248 = motion[3u];
        let _e250 = ((_e245 > 0f) != (_e248 > 0f));
        phi_848_ = _e250;
        if !(_e250) {
            let _e253 = old[2u];
            let _e255 = motion[2u];
            phi_848_ = (abs((_e253 - _e255)) > 0.01f);
        }
        let _e260 = phi_848_;
        if _e260 {
            trust = 0f;
        }
        let _e261 = textureDimensions(historyColorTexture, 0i);
        let _e264 = prev;
        param_6 = _e264;
        param_7 = vec2<f32>(vec2<i32>(_e261));
        let _e265 = history_u0028_vf2_u003b_vf2_u003b((&param_6), (&param_7));
        param_8 = _e265;
        let _e266 = toWeighted_u0028_vf3_u003b((&param_8));
        param_9 = _e266;
        let _e267 = toYCoCg_u0028_vf3_u003b((&param_9));
        past = _e267;
        let _e268 = past;
        let _e269 = lo;
        let _e270 = hi;
        clipped = clamp(_e268, _e269, _e270);
        let _e272 = pos;
        phase = (fract(_e272) - vec2(0.5f));
        let _e277 = blend_1[0u];
        let _e279 = phase;
        let _e280 = phase;
        fresh = ((1f - _e277) * mix(1.4f, 0.65f, smoothstep(0f, 0.38f, dot(_e279, _e280))));
        let _e286 = past[0u];
        let _e288 = clipped[0u];
        reactive = smoothstep(0.04f, 0.2f, abs((_e286 - _e288)));
        let _e292 = now;
        let _e293 = clipped;
        let _e295 = blend_1[0u];
        let _e297 = fresh;
        let _e301 = trust;
        let _e303 = reactive;
        now = mix(_e292, _e293, vec3(((min((_e295 * 1.05f), clamp((1f - _e297), 0f, 0.97f)) * _e301) * (1f - _e303))));
    }
    let _e308 = p_2;
    let _e309 = (*size_3);
    let _e313 = textureLoad(sceneColorTexture, clamp(_e308, vec2<i32>(0i, 0i), (_e309 - vec2(1i))), 0i);
    alpha = _e313.w;
    let _e315 = now;
    param_10 = _e315;
    let _e316 = fromYCoCg_u0028_vf3_u003b((&param_10));
    param_11 = _e316;
    let _e317 = fromWeighted_u0028_vf3_u003b((&param_11));
    let _e318 = max(_e317, vec3<f32>(0f, 0f, 0f));
    let _e319 = alpha;
    return vec4<f32>(_e318.x, _e318.y, _e318.z, _e319);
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

    let _e86 = textureDimensions(motionVectorsTexture, 0i);
    size_4 = vec2<i32>(_e86);
    let _e88 = (*tile);
    start = (_e88 * vec2(32i));
    let _e91 = start;
    let _e94 = size_4;
    end = min((_e91 + vec2(32i)), _e94);
    most_1 = vec2<f32>(0f, 0f);
    let _e96 = size_4;
    pixels_1 = (vec2<f32>(_e96) * 0.5f);
    let _e100 = start[1u];
    y_1 = _e100;
    loop {
        let _e101 = y_1;
        let _e103 = end[1u];
        if (_e101 < _e103) {
            let _e106 = start[0u];
            x_1 = _e106;
            loop {
                let _e107 = x_1;
                let _e109 = end[0u];
                if (_e107 < _e109) {
                    let _e111 = x_1;
                    let _e112 = y_1;
                    p_3 = vec2<i32>(_e111, _e112);
                    let _e114 = most_1;
                    let _e115 = p_3;
                    let _e116 = textureLoad(motionVectorsTexture, _e115, 0i);
                    param_12 = _e116;
                    let _e117 = pixels_1;
                    param_13 = _e117;
                    let _e118 = speed_u0028_vf4_u003b_vf2_u003b((&param_12), (&param_13));
                    let _e119 = p_3;
                    let _e120 = textureLoad(previousMotionTexture, _e119, 0i);
                    param_14 = _e120;
                    let _e121 = pixels_1;
                    param_15 = _e121;
                    let _e122 = speed_u0028_vf4_u003b_vf2_u003b((&param_14), (&param_15));
                    most_1 = max(_e114, vec2<f32>(_e118, _e122));
                    continue;
                } else {
                    break;
                }
                continuing {
                    let _e125 = x_1;
                    x_1 = (_e125 + 1i);
                }
            }
            continue;
        } else {
            break;
        }
        continuing {
            let _e127 = y_1;
            y_1 = (_e127 + 1i);
        }
    }
    let _e129 = most_1;
    steps = min((ceil(((_e129 / vec2(16f)) * 255f)) + vec2(0.25f)), vec2(255f));
    let _e138 = steps;
    let _e141 = most_1;
    let _e143 = select(vec2<f32>(0f, 0f), (_e138 / vec2(255f)), (_e141 > vec2<f32>(0f, 0f)));
    return vec4<f32>(_e143.x, _e143.y, 0f, 1f);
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
    var phi_1202_: bool;
    var phi_1359_: bool;
    var phi_1375_: bool;

    let _e132 = blend_1[3u];
    if (_e132 > 1.5f) {
        let _e134 = gl_FragCoord_1;
        param_16 = vec2<i32>(_e134.xy);
        let _e137 = motionTile_u0028_vi2_u003b((&param_16));
        pixel = _e137;
        return;
    }
    let _e138 = textureDimensions(sceneColorTexture, 0i);
    size_5 = vec2<i32>(_e138);
    let _e141 = blend_1[3u];
    if (_e141 > 0.5f) {
        let _e143 = texCoord_1;
        param_17 = _e143;
        let _e144 = size_5;
        param_18 = _e144;
        let _e145 = reconstruct_u0028_vf2_u003b_vi2_u003b((&param_17), (&param_18));
        pixel = _e145;
        return;
    }
    let _e146 = gl_FragCoord_1;
    p_4 = vec2<i32>(_e146.xy);
    let _e149 = p_4;
    let _e150 = textureLoad(sceneColorTexture, _e149, 0i);
    current = _e150;
    let _e152 = blend_1[2u];
    if (_e152 > 0.5f) {
        let _e154 = current;
        pixel = _e154;
        return;
    }
    m1_ = vec3<f32>(0f, 0f, 0f);
    m2_ = vec3<f32>(0f, 0f, 0f);
    low_2 = vec3<f32>(1000000000f, 1000000000f, 1000000000f);
    high_2 = vec3<f32>(-1000000000f, -1000000000f, -1000000000f);
    let _e155 = size_5;
    pixels_2 = (vec2<f32>(_e155) * 0.5f);
    moving = 0f;
    nearest_1 = -1f;
    let _e158 = p_4;
    closest = _e158;
    y_2 = -1i;
    loop {
        let _e159 = y_2;
        if (_e159 <= 1i) {
            x_2 = -1i;
            loop {
                let _e161 = x_2;
                if (_e161 <= 1i) {
                    let _e163 = p_4;
                    let _e164 = x_2;
                    let _e165 = y_2;
                    q_1 = (_e163 + vec2<i32>(_e164, _e165));
                    let _e168 = q_1;
                    param_19 = _e168;
                    let _e169 = size_5;
                    param_20 = _e169;
                    let _e170 = neighbor_u0028_vi2_u003b_vi2_u003b((&param_19), (&param_20));
                    c_6 = _e170;
                    let _e171 = c_6;
                    let _e172 = m1_;
                    m1_ = (_e172 + _e171);
                    let _e174 = c_6;
                    let _e175 = c_6;
                    let _e177 = m2_;
                    m2_ = (_e177 + (_e174 * _e175));
                    let _e179 = low_2;
                    let _e180 = c_6;
                    low_2 = min(_e179, _e180);
                    let _e182 = high_2;
                    let _e183 = c_6;
                    high_2 = max(_e182, _e183);
                    let _e185 = q_1;
                    let _e186 = size_5;
                    let _e190 = textureLoad(motionVectorsTexture, clamp(_e185, vec2<i32>(0i, 0i), (_e186 - vec2(1i))), 0i);
                    m_2 = _e190;
                    let _e191 = moving;
                    let _e192 = m_2;
                    param_21 = _e192;
                    let _e193 = pixels_2;
                    param_22 = _e193;
                    let _e194 = speed_u0028_vf4_u003b_vf2_u003b((&param_21), (&param_22));
                    moving = max(_e191, _e194);
                    let _e197 = m_2[3u];
                    let _e198 = (_e197 > 0f);
                    phi_1074_ = _e198;
                    if _e198 {
                        let _e200 = m_2[2u];
                        let _e201 = nearest_1;
                        phi_1074_ = (_e200 > _e201);
                    }
                    let _e204 = phi_1074_;
                    if _e204 {
                        let _e206 = m_2[2u];
                        nearest_1 = _e206;
                        let _e207 = q_1;
                        let _e208 = size_5;
                        closest = clamp(_e207, vec2<i32>(0i, 0i), (_e208 - vec2(1i)));
                    }
                    continue;
                } else {
                    break;
                }
                continuing {
                    let _e212 = x_2;
                    x_2 = (_e212 + 1i);
                }
            }
            continue;
        } else {
            break;
        }
        continuing {
            let _e214 = y_2;
            y_2 = (_e214 + 1i);
        }
    }
    let _e216 = closest;
    let _e217 = textureLoad(motionVectorsTexture, _e216, 0i);
    motion_1 = _e217;
    let _e218 = p_4;
    let _e222 = size_5;
    uv_2 = ((vec2<f32>(_e218) + vec2(0.5f)) / vec2<f32>(_e222));
    let _e225 = uv_2;
    let _e226 = motion_1;
    let _e230 = motion_1[3u];
    previous = (_e225 - ((_e226.xy * vec2<f32>(0.5f, -0.5f)) * step(0.75f, _e230)));
    let _e234 = current;
    param_23 = max(_e234.xyz, vec3<f32>(0f, 0f, 0f));
    let _e237 = toWeighted_u0028_vf3_u003b((&param_23));
    now_1 = _e237;
    let _e239 = motion_1[3u];
    let _e240 = (_e239 > 0f);
    phi_1127_ = _e240;
    if _e240 {
        let _e242 = motion_1[3u];
        phi_1127_ = (_e242 < 0.75f);
    }
    let _e245 = phi_1127_;
    phi_1134_ = _e245;
    if !(_e245) {
        let _e247 = previous;
        phi_1134_ = any((_e247 < vec2<f32>(0f, 0f)));
    }
    let _e251 = phi_1134_;
    phi_1141_ = _e251;
    if !(_e251) {
        let _e253 = previous;
        phi_1141_ = any((_e253 > vec2<f32>(1f, 1f)));
    }
    let _e257 = phi_1141_;
    if _e257 {
        let _e258 = current;
        pixel = _e258;
        return;
    }
    let _e259 = m1_;
    mean = (_e259 / vec3(9f));
    let _e262 = m2_;
    let _e265 = mean;
    let _e266 = mean;
    deviation = sqrt(max(((_e262 / vec3(9f)) - (_e265 * _e266)), vec3<f32>(0f, 0f, 0f)));
    let _e271 = low_2;
    let _e272 = mean;
    let _e273 = deviation;
    low_2 = max(_e271, (_e272 - (_e273 * 1.25f)));
    let _e277 = high_2;
    let _e278 = mean;
    let _e279 = deviation;
    high_2 = min(_e277, (_e278 + (_e279 * 1.25f)));
    let _e283 = size_5;
    let _e285 = previous;
    param_24 = _e285;
    param_25 = vec2<f32>(_e283);
    let _e286 = history_u0028_vf2_u003b_vf2_u003b((&param_24), (&param_25));
    param_26 = _e286;
    let _e287 = toWeighted_u0028_vf3_u003b((&param_26));
    param_27 = _e287;
    let _e288 = toYCoCg_u0028_vf3_u003b((&param_27));
    raw = _e288;
    let _e289 = raw;
    param_28 = _e289;
    let _e290 = low_2;
    param_29 = _e290;
    let _e291 = high_2;
    param_30 = _e291;
    let _e292 = clipToBox_u0028_vf3_u003b_vf3_u003b_vf3_u003b((&param_28), (&param_29), (&param_30));
    past_1 = _e292;
    let _e293 = moving;
    let _e294 = (_e293 < 0.25f);
    phi_1202_ = _e294;
    if _e294 {
        let _e295 = raw;
        let _e296 = past_1;
        phi_1202_ = any((_e295 != _e296));
    }
    let _e300 = phi_1202_;
    if _e300 {
        let _e301 = previous;
        let _e302 = size_5;
        origin = vec2<i32>((_e301 * vec2<f32>(_e302)));
        let _e306 = p_4;
        param_31 = _e306;
        let _e307 = size_5;
        param_32 = _e307;
        let _e308 = motionNear_u0028_vi2_u003b_vi2_u003b((&param_31), (&param_32));
        around = _e308;
        let _e310 = around[1u];
        let _e311 = moving;
        if (_e310 > _e311) {
            y_3 = -1i;
            loop {
                let _e313 = y_3;
                if (_e313 <= 1i) {
                    x_3 = -1i;
                    loop {
                        let _e315 = x_3;
                        if (_e315 <= 1i) {
                            let _e317 = origin;
                            let _e318 = x_3;
                            let _e319 = y_3;
                            let _e322 = size_5;
                            let _e326 = textureLoad(previousMotionTexture, clamp((_e317 + vec2<i32>(_e318, _e319)), vec2<i32>(0i, 0i), (_e322 - vec2(1i))), 0i);
                            m_3 = _e326;
                            let _e327 = moving;
                            let _e328 = m_3;
                            param_33 = _e328;
                            let _e329 = pixels_2;
                            param_34 = _e329;
                            let _e330 = speed_u0028_vf4_u003b_vf2_u003b((&param_33), (&param_34));
                            moving = max(_e327, _e330);
                            continue;
                        } else {
                            break;
                        }
                        continuing {
                            let _e332 = x_3;
                            x_3 = (_e332 + 1i);
                        }
                    }
                    continue;
                } else {
                    break;
                }
                continuing {
                    let _e334 = y_3;
                    y_3 = (_e334 + 1i);
                }
            }
        }
        ring = 0i;
        loop {
            let _e336 = ring;
            let _e338 = moving;
            if ((_e336 < 3i) && (_e338 < 0.25f)) {
                let _e341 = ring;
                radius = (3f * f32((1i << u32(_e341))));
                let _e347 = around[0u];
                let _e349 = around[1u];
                let _e351 = radius;
                if (max(_e347, _e349) < (_e351 - 2f)) {
                    break;
                }
                k = 0i;
                loop {
                    let _e354 = k;
                    let _e356 = moving;
                    if ((_e354 < 16i) && (_e356 < 0.25f)) {
                        let _e359 = k;
                        angle = (f32(_e359) * 0.3926991f);
                        let _e362 = angle;
                        let _e364 = angle;
                        let _e367 = radius;
                        offset_1 = vec2<i32>(round((vec2<f32>(cos(_e362), sin(_e364)) * _e367)));
                        let _e371 = p_4;
                        let _e372 = offset_1;
                        let _e374 = size_5;
                        let _e378 = textureLoad(motionVectorsTexture, clamp((_e371 + _e372), vec2<i32>(0i, 0i), (_e374 - vec2(1i))), 0i);
                        m_4 = _e378;
                        let _e379 = origin;
                        let _e380 = offset_1;
                        let _e382 = size_5;
                        let _e386 = textureLoad(previousMotionTexture, clamp((_e379 + _e380), vec2<i32>(0i, 0i), (_e382 - vec2(1i))), 0i);
                        n = _e386;
                        let _e388 = m_4[3u];
                        let _e389 = (_e388 > 0.75f);
                        phi_1359_ = _e389;
                        if _e389 {
                            let _e390 = m_4;
                            let _e392 = pixels_2;
                            let _e395 = radius;
                            phi_1359_ = (length((_e390.xy * _e392)) >= (_e395 - 2f));
                        }
                        let _e399 = phi_1359_;
                        if _e399 {
                            moving = 1f;
                        }
                        let _e401 = n[3u];
                        let _e402 = (_e401 > 0.75f);
                        phi_1375_ = _e402;
                        if _e402 {
                            let _e403 = n;
                            let _e405 = pixels_2;
                            let _e408 = radius;
                            phi_1375_ = (length((_e403.xy * _e405)) >= (_e408 - 2f));
                        }
                        let _e412 = phi_1375_;
                        if _e412 {
                            moving = 1f;
                        }
                        continue;
                    } else {
                        break;
                    }
                    continuing {
                        let _e413 = k;
                        k = (_e413 + 1i);
                    }
                }
                continue;
            } else {
                break;
            }
            continuing {
                let _e415 = ring;
                ring = (_e415 + 1i);
            }
        }
    }
    let _e417 = raw;
    let _e418 = past_1;
    let _e419 = moving;
    past_1 = mix(_e417, _e418, vec3(mix(0.5f, 1f, clamp((_e419 / 0.25f), 0f, 1f))));
    let _e425 = now_1;
    param_35 = _e425;
    let _e426 = toYCoCg_u0028_vf3_u003b((&param_35));
    let _e427 = past_1;
    let _e429 = blend_1[0u];
    result = mix(_e426, _e427, vec3(_e429));
    let _e432 = result;
    param_36 = _e432;
    let _e433 = fromYCoCg_u0028_vf3_u003b((&param_36));
    param_37 = _e433;
    let _e434 = fromWeighted_u0028_vf3_u003b((&param_37));
    let _e435 = max(_e434, vec3<f32>(0f, 0f, 0f));
    let _e437 = current[3u];
    pixel = vec4<f32>(_e435.x, _e435.y, _e435.z, _e437);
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
