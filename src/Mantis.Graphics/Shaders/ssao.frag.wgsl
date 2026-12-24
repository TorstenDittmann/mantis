struct Occlusion {
    occlusionMatrices: array<mat4x4<f32>, 2>,
    occlusionData: array<vec4<f32>, 2>,
}

@group(2) @binding(0)
var sceneDepthTexture: texture_2d<f32>;
@group(2) @binding(1)
var sceneDepthSampler: sampler;
@group(3) @binding(0)
var<uniform> unnamed: Occlusion;
@group(2) @binding(2)
var rawOcclusionTexture: texture_2d<f32>;
@group(2) @binding(3)
var rawOcclusionSampler: sampler;
var<private> gl_FragCoord_1: vec4<f32>;
var<private> pixel: vec4<f32>;

fn packDepth_u0028_f1_u003b(depth: ptr<function, f32>) -> vec3<f32> {
    var bits: f32;
    var high: f32;
    var rest: f32;
    var middle: f32;

    let _e110 = (*depth);
    bits = floor(((sqrt(_e110) * 16777215f) + 0.5f));
    let _e115 = bits;
    high = floor((_e115 / 65536f));
    let _e118 = bits;
    let _e119 = high;
    rest = (_e118 - (_e119 * 65536f));
    let _e122 = rest;
    middle = floor((_e122 / 256f));
    let _e125 = high;
    let _e126 = middle;
    let _e127 = rest;
    let _e128 = middle;
    return (vec3<f32>(_e125, _e126, (_e127 - (_e128 * 256f))) / vec3(255f));
}

fn toUV_u0028_vf2_u003b(ndc: ptr<function, vec2<f32>>) -> vec2<f32> {
    var uv: vec2<f32>;

    let _e107 = (*ndc);
    uv = ((_e107 * 0.5f) + vec2(0.5f));
    let _e112 = uv[1u];
    uv[1u] = (1f - _e112);
    let _e115 = uv;
    return _e115;
}

fn size_u0028_() -> vec2<i32> {
    let _e105 = textureDimensions(sceneDepthTexture, 0i);
    return vec2<i32>(_e105);
}

fn positionAt_u0028_vi2_u003b_f1_u003b(p: ptr<function, vec2<i32>>, depth_1: ptr<function, f32>) -> vec3<f32> {
    var uv_1: vec2<f32>;
    var ndc_1: vec2<f32>;
    var h: vec4<f32>;

    let _e110 = (*p);
    let _e114 = size_u0028_();
    uv_1 = ((vec2<f32>(_e110) + vec2(0.5f)) / vec2<f32>(_e114));
    let _e117 = uv_1;
    ndc_1 = ((_e117 * 2f) - vec2(1f));
    let _e122 = ndc_1[1u];
    ndc_1[1u] = -(_e122);
    let _e127 = unnamed.occlusionMatrices[1i];
    let _e128 = ndc_1;
    let _e129 = (*depth_1);
    h = (_e127 * vec4<f32>(_e128.x, _e128.y, _e129, 1f));
    let _e134 = h;
    let _e137 = h[3u];
    return (_e134.xyz / vec3(_e137));
}

fn depthAt_u0028_vi2_u003b(p_1: ptr<function, vec2<i32>>) -> f32 {
    let _e106 = (*p_1);
    let _e107 = size_u0028_();
    let _e111 = textureLoad(sceneDepthTexture, clamp(_e106, vec2<i32>(0i, 0i), (_e107 - vec2(1i))), 0i);
    return _e111.x;
}

fn reconstructNormal_u0028_vi2_u003b_vf3_u003b_vf3_u003b(p_2: ptr<function, vec2<i32>>, center: ptr<function, vec3<f32>>, eye: ptr<function, vec3<f32>>) -> vec3<f32> {
    var left: vec3<f32>;
    var param: vec2<i32>;
    var param_1: vec2<i32>;
    var param_2: f32;
    var right: vec3<f32>;
    var param_3: vec2<i32>;
    var param_4: vec2<i32>;
    var param_5: f32;
    var down: vec3<f32>;
    var param_6: vec2<i32>;
    var param_7: vec2<i32>;
    var param_8: f32;
    var up: vec3<f32>;
    var param_9: vec2<i32>;
    var param_10: vec2<i32>;
    var param_11: f32;
    var dx: vec3<f32>;
    var local: vec3<f32>;
    var dy: vec3<f32>;
    var local_1: vec3<f32>;
    var n: vec3<f32>;
    var len: f32;
    var local_2: vec3<f32>;
    var local_3: vec3<f32>;

    let _e132 = (*p_2);
    let _e134 = (*p_2);
    param = (_e134 - vec2<i32>(1i, 0i));
    let _e136 = depthAt_u0028_vi2_u003b((&param));
    param_1 = (_e132 - vec2<i32>(1i, 0i));
    param_2 = _e136;
    let _e137 = positionAt_u0028_vi2_u003b_f1_u003b((&param_1), (&param_2));
    left = _e137;
    let _e138 = (*p_2);
    let _e140 = (*p_2);
    param_3 = (_e140 + vec2<i32>(1i, 0i));
    let _e142 = depthAt_u0028_vi2_u003b((&param_3));
    param_4 = (_e138 + vec2<i32>(1i, 0i));
    param_5 = _e142;
    let _e143 = positionAt_u0028_vi2_u003b_f1_u003b((&param_4), (&param_5));
    right = _e143;
    let _e144 = (*p_2);
    let _e146 = (*p_2);
    param_6 = (_e146 - vec2<i32>(0i, 1i));
    let _e148 = depthAt_u0028_vi2_u003b((&param_6));
    param_7 = (_e144 - vec2<i32>(0i, 1i));
    param_8 = _e148;
    let _e149 = positionAt_u0028_vi2_u003b_f1_u003b((&param_7), (&param_8));
    down = _e149;
    let _e150 = (*p_2);
    let _e152 = (*p_2);
    param_9 = (_e152 + vec2<i32>(0i, 1i));
    let _e154 = depthAt_u0028_vi2_u003b((&param_9));
    param_10 = (_e150 + vec2<i32>(0i, 1i));
    param_11 = _e154;
    let _e155 = positionAt_u0028_vi2_u003b_f1_u003b((&param_10), (&param_11));
    up = _e155;
    let _e156 = right;
    let _e157 = (*center);
    let _e159 = (*center);
    let _e160 = left;
    if (distance(_e156, _e157) < distance(_e159, _e160)) {
        let _e163 = right;
        let _e164 = (*center);
        local = (_e163 - _e164);
    } else {
        let _e166 = (*center);
        let _e167 = left;
        local = (_e166 - _e167);
    }
    let _e169 = local;
    dx = _e169;
    let _e170 = up;
    let _e171 = (*center);
    let _e173 = (*center);
    let _e174 = down;
    if (distance(_e170, _e171) < distance(_e173, _e174)) {
        let _e177 = up;
        let _e178 = (*center);
        local_1 = (_e177 - _e178);
    } else {
        let _e180 = (*center);
        let _e181 = down;
        local_1 = (_e180 - _e181);
    }
    let _e183 = local_1;
    dy = _e183;
    let _e184 = dx;
    let _e185 = dy;
    n = cross(_e184, _e185);
    let _e187 = n;
    len = length(_e187);
    let _e189 = len;
    if (_e189 > 0.000000000001f) {
        let _e191 = n;
        let _e192 = len;
        local_2 = (_e191 / vec3(_e192));
    } else {
        local_2 = vec3<f32>(0f, 1f, 0f);
    }
    let _e195 = local_2;
    n = _e195;
    let _e196 = n;
    let _e197 = (*eye);
    let _e198 = (*center);
    if (dot(_e196, (_e197 - _e198)) < 0f) {
        let _e202 = n;
        local_3 = -(_e202);
    } else {
        let _e204 = n;
        local_3 = _e204;
    }
    let _e205 = local_3;
    return _e205;
}

fn stride_u0028_() -> i32 {
    let _e108 = unnamed.occlusionData[1i][3u];
    return max(i32(_e108), 1i);
}

fn trace_u0028_vi2_u003b(traced: ptr<function, vec2<i32>>) -> vec4<f32> {
    var p_3: vec2<i32>;
    var depth_2: f32;
    var param_12: vec2<i32>;
    var eye_1: vec3<f32>;
    var center_1: vec3<f32>;
    var param_13: vec2<i32>;
    var param_14: f32;
    var n_1: vec3<f32>;
    var param_15: vec2<i32>;
    var param_16: vec3<f32>;
    var param_17: vec3<f32>;
    var angle: f32;
    var helper: vec3<f32>;
    var t0_: vec3<f32>;
    var b0_: vec3<f32>;
    var t: vec3<f32>;
    var b: vec3<f32>;
    var radius: f32;
    var samples: i32;
    var occluded: f32;
    var origin: vec3<f32>;
    var centerDistance: f32;
    var i: i32;
    var k: vec3<f32>;
    var indexable: array<vec3<f32>, 16>;
    var s: vec3<f32>;
    var clip: vec4<f32>;
    var ndc_2: vec3<f32>;
    var q: vec2<i32>;
    var param_18: vec2<f32>;
    var d: f32;
    var param_19: vec2<i32>;
    var surface: vec3<f32>;
    var param_20: vec2<i32>;
    var param_21: f32;
    var hidden: f32;
    var range: f32;
    var local_4: f32;
    var ao: f32;
    var param_22: f32;

    let _e146 = (*traced);
    let _e147 = stride_u0028_();
    let _e150 = size_u0028_();
    p_3 = min((_e146 * vec2(_e147)), (_e150 - vec2(1i)));
    let _e154 = p_3;
    param_12 = _e154;
    let _e155 = depthAt_u0028_vi2_u003b((&param_12));
    depth_2 = _e155;
    let _e156 = depth_2;
    if (_e156 <= 0f) {
        return vec4<f32>(1f, 0f, 0f, 0f);
    }
    let _e160 = unnamed.occlusionData[1i];
    eye_1 = _e160.xyz;
    let _e162 = p_3;
    param_13 = _e162;
    let _e163 = depth_2;
    param_14 = _e163;
    let _e164 = positionAt_u0028_vi2_u003b_f1_u003b((&param_13), (&param_14));
    center_1 = _e164;
    let _e165 = p_3;
    param_15 = _e165;
    let _e166 = center_1;
    param_16 = _e166;
    let _e167 = eye_1;
    param_17 = _e167;
    let _e168 = reconstructNormal_u0028_vi2_u003b_vf3_u003b_vf3_u003b((&param_15), (&param_16), (&param_17));
    n_1 = _e168;
    let _e170 = (*traced)[0u];
    let _e173 = (*traced)[1u];
    angle = (f32(((_e170 & 3i) + (4i * (_e173 & 3i)))) * 0.3926991f);
    let _e180 = n_1[1u];
    helper = select(vec3<f32>(1f, 0f, 0f), vec3<f32>(0f, 1f, 0f), vec3((abs(_e180) < 0.99f)));
    let _e185 = helper;
    let _e186 = n_1;
    t0_ = normalize(cross(_e185, _e186));
    let _e189 = n_1;
    let _e190 = t0_;
    b0_ = cross(_e189, _e190);
    let _e192 = t0_;
    let _e193 = angle;
    let _e196 = b0_;
    let _e197 = angle;
    t = ((_e192 * cos(_e193)) + (_e196 * sin(_e197)));
    let _e201 = n_1;
    let _e202 = t;
    b = cross(_e201, _e202);
    let _e207 = unnamed.occlusionData[0i][0u];
    radius = _e207;
    let _e211 = unnamed.occlusionData[0i][2u];
    samples = i32(_e211);
    occluded = 0f;
    let _e213 = center_1;
    let _e214 = n_1;
    let _e215 = radius;
    origin = (_e213 + (_e214 * (0.02f * _e215)));
    let _e219 = eye_1;
    let _e220 = origin;
    centerDistance = distance(_e219, _e220);
    i = 0i;
    loop {
        let _e222 = i;
        if (_e222 < 16i) {
            let _e224 = i;
            let _e225 = samples;
            if (_e224 >= _e225) {
                break;
            }
            let _e227 = i;
            indexable = array<vec3<f32>, 16>(vec3<f32>(0.0237f, 0f, 0.1008f), vec3<f32>(0.3022f, 0.1104f, 0.211f), vec3<f32>(-0.1743f, -0.0308f, 0.0631f), vec3<f32>(-0.3897f, -0.2258f, 0.5282f), vec3<f32>(0.0112f, -0.1276f, 0.0302f), vec3<f32>(0.1683f, -0.3597f, 0.344f), vec3<f32>(-0.0634f, 0.2358f, 0.1204f), vec3<f32>(-0.2552f, 0.363f, 0.7727f), vec3<f32>(-0.0672f, 0.0615f, 0.0686f), vec3<f32>(-0.4108f, 0.1696f, 0.0797f), vec3<f32>(0.111f, -0.0706f, 0.1844f), vec3<f32>(0.7099f, -0.1561f, 0.307f), vec3<f32>(0.0672f, 0.0876f, 0.1106f), vec3<f32>(0.174f, 0.5548f, 0.1715f), vec3<f32>(-0.0586f, -0.1128f, 0.2991f), vec3<f32>(-0.1116f, -0.8615f, 0.4953f));
            let _e229 = indexable[_e227];
            k = _e229;
            let _e230 = origin;
            let _e231 = t;
            let _e233 = k[0u];
            let _e235 = b;
            let _e237 = k[1u];
            let _e240 = n_1;
            let _e242 = k[2u];
            let _e245 = radius;
            s = (_e230 + ((((_e231 * _e233) + (_e235 * _e237)) + (_e240 * _e242)) * _e245));
            let _e250 = unnamed.occlusionMatrices[0i];
            let _e251 = s;
            clip = (_e250 * vec4<f32>(_e251.x, _e251.y, _e251.z, 1f));
            let _e258 = clip[3u];
            if (_e258 <= 0f) {
                continue;
            }
            let _e260 = clip;
            let _e263 = clip[3u];
            ndc_2 = (_e260.xyz / vec3(_e263));
            let _e266 = ndc_2;
            if any((abs(_e266.xy) > vec2<f32>(1f, 1f))) {
                continue;
            }
            let _e271 = ndc_2;
            param_18 = _e271.xy;
            let _e273 = toUV_u0028_vf2_u003b((&param_18));
            let _e274 = size_u0028_();
            q = vec2<i32>(floor((_e273 * vec2<f32>(_e274))));
            let _e279 = q;
            param_19 = _e279;
            let _e280 = depthAt_u0028_vi2_u003b((&param_19));
            d = _e280;
            let _e281 = d;
            if (_e281 <= 0f) {
                continue;
            }
            let _e283 = q;
            param_20 = _e283;
            let _e284 = d;
            param_21 = _e284;
            let _e285 = positionAt_u0028_vi2_u003b_f1_u003b((&param_20), (&param_21));
            surface = _e285;
            let _e286 = eye_1;
            let _e287 = s;
            let _e289 = eye_1;
            let _e290 = surface;
            hidden = (distance(_e286, _e287) - distance(_e289, _e290));
            let _e293 = hidden;
            let _e294 = radius;
            if (_e293 > (0.02f * _e294)) {
                let _e297 = surface;
                let _e298 = center_1;
                range = distance(_e297, _e298);
                let _e300 = range;
                let _e301 = radius;
                if (_e300 <= _e301) {
                    local_4 = 1f;
                } else {
                    let _e303 = range;
                    let _e304 = radius;
                    local_4 = clamp((2f - (_e303 / _e304)), 0f, 1f);
                }
                let _e308 = local_4;
                let _e309 = occluded;
                occluded = (_e309 + _e308);
            }
            continue;
        } else {
            break;
        }
        continuing {
            let _e311 = i;
            i = (_e311 + 1i);
        }
    }
    let _e313 = occluded;
    let _e314 = samples;
    ao = (1f - (_e313 / f32(max(_e314, 1i))));
    let _e322 = unnamed.occlusionData[0i][1u];
    let _e323 = ao;
    let _e328 = depth_2;
    param_22 = _e328;
    let _e329 = packDepth_u0028_f1_u003b((&param_22));
    return vec4<f32>(clamp((1f - (_e322 * (1f - _e323))), 0f, 1f), _e329.x, _e329.y, _e329.z);
}

fn unpackDepth_u0028_vf3_u003b(v: ptr<function, vec3<f32>>) -> f32 {
    var root: f32;

    let _e107 = (*v);
    root = (dot(floor(((_e107 * 255f) + vec3(0.5f))), vec3<f32>(65536f, 256f, 1f)) / 16777215f);
    let _e114 = root;
    let _e115 = root;
    return (_e114 * _e115);
}

fn blur_u0028_vi2_u003b(p_4: ptr<function, vec2<i32>>) -> f32 {
    var depth_3: f32;
    var param_23: vec2<i32>;
    var unproject: mat4x4<f32>;
    var forward: vec3<f32>;
    var slope: vec2<f32>;
    var start: vec2<f32>;
    var along: vec2<f32>;
    var reference: f32;
    var tolerance: f32;
    var sum: f32;
    var weight: f32;
    var middle_1: vec2<i32>;
    var last: vec2<i32>;
    var y: i32;
    var x: i32;
    var traced_1: vec2<i32>;
    var raw: vec4<f32>;
    var d_1: f32;
    var param_24: vec3<f32>;
    var local_5: f32;

    let _e126 = (*p_4);
    param_23 = _e126;
    let _e127 = depthAt_u0028_vi2_u003b((&param_23));
    depth_3 = _e127;
    let _e128 = depth_3;
    if (_e128 <= 0f) {
        return 1f;
    }
    let _e132 = unnamed.occlusionMatrices[1i];
    unproject = _e132;
    let _e134 = unproject[0];
    let _e137 = unproject[1];
    forward = normalize(cross(_e134.xyz, _e137.xyz));
    let _e141 = forward;
    let _e143 = unproject[2];
    let _e147 = unnamed.occlusionData[1i];
    let _e151 = unproject[2][3u];
    let _e157 = unproject[2][3u];
    slope = vec2<f32>(dot(_e141, (_e143.xyz - (_e147.xyz * _e151))), _e157);
    let _e159 = forward;
    let _e161 = unproject[3];
    let _e165 = unnamed.occlusionData[1i];
    let _e169 = unproject[3][3u];
    let _e175 = unproject[3][3u];
    start = vec2<f32>(dot(_e159, (_e161.xyz - (_e165.xyz * _e169))), _e175);
    let _e177 = start;
    let _e178 = slope;
    let _e179 = depth_3;
    along = (_e177 + (_e178 * _e179));
    let _e183 = along[0u];
    let _e185 = along[1u];
    reference = (_e183 / _e185);
    let _e187 = reference;
    tolerance = ((0.05f * abs(_e187)) + 0.02f);
    sum = 0f;
    weight = 0f;
    let _e191 = (*p_4);
    let _e192 = stride_u0028_();
    let _e196 = stride_u0028_();
    middle_1 = ((_e191 + vec2((_e192 / 2i))) / vec2(_e196));
    let _e199 = textureDimensions(rawOcclusionTexture, 0i);
    last = (vec2<i32>(_e199) - vec2(1i));
    y = -2i;
    loop {
        let _e203 = y;
        if (_e203 < 2i) {
            x = -2i;
            loop {
                let _e205 = x;
                if (_e205 < 2i) {
                    let _e207 = middle_1;
                    let _e208 = x;
                    let _e209 = y;
                    let _e212 = last;
                    traced_1 = clamp((_e207 + vec2<i32>(_e208, _e209)), vec2<i32>(0i, 0i), _e212);
                    let _e214 = traced_1;
                    let _e215 = textureLoad(rawOcclusionTexture, _e214, 0i);
                    raw = _e215;
                    let _e216 = raw;
                    param_24 = _e216.yzw;
                    let _e218 = unpackDepth_u0028_vf3_u003b((&param_24));
                    d_1 = _e218;
                    let _e219 = d_1;
                    if (_e219 <= 0f) {
                        continue;
                    }
                    let _e221 = start;
                    let _e222 = slope;
                    let _e223 = d_1;
                    along = (_e221 + (_e222 * _e223));
                    let _e227 = along[0u];
                    let _e229 = along[1u];
                    let _e231 = reference;
                    let _e234 = tolerance;
                    if (abs(((_e227 / _e229) - _e231)) > _e234) {
                        continue;
                    }
                    let _e237 = raw[0u];
                    let _e238 = sum;
                    sum = (_e238 + _e237);
                    let _e240 = weight;
                    weight = (_e240 + 1f);
                    continue;
                } else {
                    break;
                }
                continuing {
                    let _e242 = x;
                    x = (_e242 + 1i);
                }
            }
            continue;
        } else {
            break;
        }
        continuing {
            let _e244 = y;
            y = (_e244 + 1i);
        }
    }
    let _e246 = weight;
    if (_e246 > 0f) {
        let _e248 = sum;
        let _e249 = weight;
        local_5 = (_e248 / _e249);
    } else {
        let _e251 = (*p_4);
        let _e252 = stride_u0028_();
        let _e255 = last;
        let _e257 = textureLoad(rawOcclusionTexture, min((_e251 / vec2(_e252)), _e255), 0i);
        local_5 = _e257.x;
    }
    let _e259 = local_5;
    return _e259;
}

fn main_1() {
    var p_5: vec2<i32>;
    var local_6: vec4<f32>;
    var param_25: vec2<i32>;
    var param_26: vec2<i32>;

    let _e109 = gl_FragCoord_1;
    p_5 = vec2<i32>(_e109.xy);
    let _e115 = unnamed.occlusionData[0i][3u];
    if (_e115 > 0.5f) {
        let _e117 = p_5;
        param_25 = _e117;
        let _e118 = blur_u0028_vi2_u003b((&param_25));
        let _e119 = vec3(_e118);
        local_6 = vec4<f32>(_e119.x, _e119.y, _e119.z, 1f);
    } else {
        let _e124 = p_5;
        param_26 = _e124;
        let _e125 = trace_u0028_vi2_u003b((&param_26));
        local_6 = _e125;
    }
    let _e126 = local_6;
    pixel = _e126;
    return;
}

@fragment
fn main(@builtin(position) gl_FragCoord: vec4<f32>) -> @location(0) vec4<f32> {
    gl_FragCoord_1 = gl_FragCoord;
    main_1();
    let _e3 = pixel;
    return _e3;
}
