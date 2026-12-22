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

fn toUV_u0028_vf2_u003b(ndc: ptr<function, vec2<f32>>) -> vec2<f32> {
    var uv: vec2<f32>;

    let _e102 = (*ndc);
    uv = ((_e102 * 0.5f) + vec2(0.5f));
    let _e107 = uv[1u];
    uv[1u] = (1f - _e107);
    let _e110 = uv;
    return _e110;
}

fn size_u0028_() -> vec2<i32> {
    let _e100 = textureDimensions(sceneDepthTexture, 0i);
    return vec2<i32>(_e100);
}

fn positionAt_u0028_vi2_u003b_f1_u003b(p: ptr<function, vec2<i32>>, depth: ptr<function, f32>) -> vec3<f32> {
    var uv_1: vec2<f32>;
    var ndc_1: vec2<f32>;
    var h: vec4<f32>;

    let _e105 = (*p);
    let _e109 = size_u0028_();
    uv_1 = ((vec2<f32>(_e105) + vec2(0.5f)) / vec2<f32>(_e109));
    let _e112 = uv_1;
    ndc_1 = ((_e112 * 2f) - vec2(1f));
    let _e117 = ndc_1[1u];
    ndc_1[1u] = -(_e117);
    let _e122 = unnamed.occlusionMatrices[1i];
    let _e123 = ndc_1;
    let _e124 = (*depth);
    h = (_e122 * vec4<f32>(_e123.x, _e123.y, _e124, 1f));
    let _e129 = h;
    let _e132 = h[3u];
    return (_e129.xyz / vec3(_e132));
}

fn depthAt_u0028_vi2_u003b(p_1: ptr<function, vec2<i32>>) -> f32 {
    let _e101 = (*p_1);
    let _e102 = size_u0028_();
    let _e106 = textureLoad(sceneDepthTexture, clamp(_e101, vec2<i32>(0i, 0i), (_e102 - vec2(1i))), 0i);
    return _e106.x;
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

    let _e127 = (*p_2);
    let _e129 = (*p_2);
    param = (_e129 - vec2<i32>(1i, 0i));
    let _e131 = depthAt_u0028_vi2_u003b((&param));
    param_1 = (_e127 - vec2<i32>(1i, 0i));
    param_2 = _e131;
    let _e132 = positionAt_u0028_vi2_u003b_f1_u003b((&param_1), (&param_2));
    left = _e132;
    let _e133 = (*p_2);
    let _e135 = (*p_2);
    param_3 = (_e135 + vec2<i32>(1i, 0i));
    let _e137 = depthAt_u0028_vi2_u003b((&param_3));
    param_4 = (_e133 + vec2<i32>(1i, 0i));
    param_5 = _e137;
    let _e138 = positionAt_u0028_vi2_u003b_f1_u003b((&param_4), (&param_5));
    right = _e138;
    let _e139 = (*p_2);
    let _e141 = (*p_2);
    param_6 = (_e141 - vec2<i32>(0i, 1i));
    let _e143 = depthAt_u0028_vi2_u003b((&param_6));
    param_7 = (_e139 - vec2<i32>(0i, 1i));
    param_8 = _e143;
    let _e144 = positionAt_u0028_vi2_u003b_f1_u003b((&param_7), (&param_8));
    down = _e144;
    let _e145 = (*p_2);
    let _e147 = (*p_2);
    param_9 = (_e147 + vec2<i32>(0i, 1i));
    let _e149 = depthAt_u0028_vi2_u003b((&param_9));
    param_10 = (_e145 + vec2<i32>(0i, 1i));
    param_11 = _e149;
    let _e150 = positionAt_u0028_vi2_u003b_f1_u003b((&param_10), (&param_11));
    up = _e150;
    let _e151 = right;
    let _e152 = (*center);
    let _e154 = (*center);
    let _e155 = left;
    if (distance(_e151, _e152) < distance(_e154, _e155)) {
        let _e158 = right;
        let _e159 = (*center);
        local = (_e158 - _e159);
    } else {
        let _e161 = (*center);
        let _e162 = left;
        local = (_e161 - _e162);
    }
    let _e164 = local;
    dx = _e164;
    let _e165 = up;
    let _e166 = (*center);
    let _e168 = (*center);
    let _e169 = down;
    if (distance(_e165, _e166) < distance(_e168, _e169)) {
        let _e172 = up;
        let _e173 = (*center);
        local_1 = (_e172 - _e173);
    } else {
        let _e175 = (*center);
        let _e176 = down;
        local_1 = (_e175 - _e176);
    }
    let _e178 = local_1;
    dy = _e178;
    let _e179 = dx;
    let _e180 = dy;
    n = cross(_e179, _e180);
    let _e182 = n;
    len = length(_e182);
    let _e184 = len;
    if (_e184 > 0.000000000001f) {
        let _e186 = n;
        let _e187 = len;
        local_2 = (_e186 / vec3(_e187));
    } else {
        local_2 = vec3<f32>(0f, 1f, 0f);
    }
    let _e190 = local_2;
    n = _e190;
    let _e191 = n;
    let _e192 = (*eye);
    let _e193 = (*center);
    if (dot(_e191, (_e192 - _e193)) < 0f) {
        let _e197 = n;
        local_3 = -(_e197);
    } else {
        let _e199 = n;
        local_3 = _e199;
    }
    let _e200 = local_3;
    return _e200;
}

fn stride_u0028_() -> i32 {
    let _e103 = unnamed.occlusionData[1i][3u];
    return max(i32(_e103), 1i);
}

fn trace_u0028_vi2_u003b(traced: ptr<function, vec2<i32>>) -> f32 {
    var p_3: vec2<i32>;
    var depth_1: f32;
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

    let _e140 = (*traced);
    let _e141 = stride_u0028_();
    let _e144 = size_u0028_();
    p_3 = min((_e140 * vec2(_e141)), (_e144 - vec2(1i)));
    let _e148 = p_3;
    param_12 = _e148;
    let _e149 = depthAt_u0028_vi2_u003b((&param_12));
    depth_1 = _e149;
    let _e150 = depth_1;
    if (_e150 >= 0.9999998f) {
        return 1f;
    }
    let _e154 = unnamed.occlusionData[1i];
    eye_1 = _e154.xyz;
    let _e156 = p_3;
    param_13 = _e156;
    let _e157 = depth_1;
    param_14 = _e157;
    let _e158 = positionAt_u0028_vi2_u003b_f1_u003b((&param_13), (&param_14));
    center_1 = _e158;
    let _e159 = p_3;
    param_15 = _e159;
    let _e160 = center_1;
    param_16 = _e160;
    let _e161 = eye_1;
    param_17 = _e161;
    let _e162 = reconstructNormal_u0028_vi2_u003b_vf3_u003b_vf3_u003b((&param_15), (&param_16), (&param_17));
    n_1 = _e162;
    let _e164 = (*traced)[0u];
    let _e167 = (*traced)[1u];
    angle = (f32(((_e164 & 3i) + (4i * (_e167 & 3i)))) * 0.3926991f);
    let _e174 = n_1[1u];
    helper = select(vec3<f32>(1f, 0f, 0f), vec3<f32>(0f, 1f, 0f), vec3((abs(_e174) < 0.99f)));
    let _e179 = helper;
    let _e180 = n_1;
    t0_ = normalize(cross(_e179, _e180));
    let _e183 = n_1;
    let _e184 = t0_;
    b0_ = cross(_e183, _e184);
    let _e186 = t0_;
    let _e187 = angle;
    let _e190 = b0_;
    let _e191 = angle;
    t = ((_e186 * cos(_e187)) + (_e190 * sin(_e191)));
    let _e195 = n_1;
    let _e196 = t;
    b = cross(_e195, _e196);
    let _e201 = unnamed.occlusionData[0i][0u];
    radius = _e201;
    let _e205 = unnamed.occlusionData[0i][2u];
    samples = i32(_e205);
    occluded = 0f;
    let _e207 = center_1;
    let _e208 = n_1;
    let _e209 = radius;
    origin = (_e207 + (_e208 * (0.02f * _e209)));
    let _e213 = eye_1;
    let _e214 = origin;
    centerDistance = distance(_e213, _e214);
    i = 0i;
    loop {
        let _e216 = i;
        if (_e216 < 16i) {
            let _e218 = i;
            let _e219 = samples;
            if (_e218 >= _e219) {
                break;
            }
            let _e221 = i;
            indexable = array<vec3<f32>, 16>(vec3<f32>(0.0237f, 0f, 0.1008f), vec3<f32>(0.3022f, 0.1104f, 0.211f), vec3<f32>(-0.1743f, -0.0308f, 0.0631f), vec3<f32>(-0.3897f, -0.2258f, 0.5282f), vec3<f32>(0.0112f, -0.1276f, 0.0302f), vec3<f32>(0.1683f, -0.3597f, 0.344f), vec3<f32>(-0.0634f, 0.2358f, 0.1204f), vec3<f32>(-0.2552f, 0.363f, 0.7727f), vec3<f32>(-0.0672f, 0.0615f, 0.0686f), vec3<f32>(-0.4108f, 0.1696f, 0.0797f), vec3<f32>(0.111f, -0.0706f, 0.1844f), vec3<f32>(0.7099f, -0.1561f, 0.307f), vec3<f32>(0.0672f, 0.0876f, 0.1106f), vec3<f32>(0.174f, 0.5548f, 0.1715f), vec3<f32>(-0.0586f, -0.1128f, 0.2991f), vec3<f32>(-0.1116f, -0.8615f, 0.4953f));
            let _e223 = indexable[_e221];
            k = _e223;
            let _e224 = origin;
            let _e225 = t;
            let _e227 = k[0u];
            let _e229 = b;
            let _e231 = k[1u];
            let _e234 = n_1;
            let _e236 = k[2u];
            let _e239 = radius;
            s = (_e224 + ((((_e225 * _e227) + (_e229 * _e231)) + (_e234 * _e236)) * _e239));
            let _e244 = unnamed.occlusionMatrices[0i];
            let _e245 = s;
            clip = (_e244 * vec4<f32>(_e245.x, _e245.y, _e245.z, 1f));
            let _e252 = clip[3u];
            if (_e252 <= 0f) {
                continue;
            }
            let _e254 = clip;
            let _e257 = clip[3u];
            ndc_2 = (_e254.xyz / vec3(_e257));
            let _e260 = ndc_2;
            if any((abs(_e260.xy) > vec2<f32>(1f, 1f))) {
                continue;
            }
            let _e265 = ndc_2;
            param_18 = _e265.xy;
            let _e267 = toUV_u0028_vf2_u003b((&param_18));
            let _e268 = size_u0028_();
            q = vec2<i32>(floor((_e267 * vec2<f32>(_e268))));
            let _e273 = q;
            param_19 = _e273;
            let _e274 = depthAt_u0028_vi2_u003b((&param_19));
            d = _e274;
            let _e275 = d;
            if (_e275 >= 0.9999998f) {
                continue;
            }
            let _e277 = q;
            param_20 = _e277;
            let _e278 = d;
            param_21 = _e278;
            let _e279 = positionAt_u0028_vi2_u003b_f1_u003b((&param_20), (&param_21));
            surface = _e279;
            let _e280 = eye_1;
            let _e281 = s;
            let _e283 = eye_1;
            let _e284 = surface;
            hidden = (distance(_e280, _e281) - distance(_e283, _e284));
            let _e287 = hidden;
            let _e288 = radius;
            if (_e287 > (0.02f * _e288)) {
                let _e291 = surface;
                let _e292 = center_1;
                range = distance(_e291, _e292);
                let _e294 = range;
                let _e295 = radius;
                if (_e294 <= _e295) {
                    local_4 = 1f;
                } else {
                    let _e297 = range;
                    let _e298 = radius;
                    local_4 = clamp((2f - (_e297 / _e298)), 0f, 1f);
                }
                let _e302 = local_4;
                let _e303 = occluded;
                occluded = (_e303 + _e302);
            }
            continue;
        } else {
            break;
        }
        continuing {
            let _e305 = i;
            i = (_e305 + 1i);
        }
    }
    let _e307 = occluded;
    let _e308 = samples;
    ao = (1f - (_e307 / f32(max(_e308, 1i))));
    let _e316 = unnamed.occlusionData[0i][1u];
    let _e317 = ao;
    return clamp((1f - (_e316 * (1f - _e317))), 0f, 1f);
}

fn blur_u0028_vi2_u003b(p_4: ptr<function, vec2<i32>>) -> f32 {
    var depth_2: f32;
    var param_22: vec2<i32>;
    var unproject: mat4x4<f32>;
    var forward: vec3<f32>;
    var slope: vec2<f32>;
    var start: vec2<f32>;
    var along: vec2<f32>;
    var reference: f32;
    var tolerance: f32;
    var sum: f32;
    var weight: f32;
    var middle: vec2<i32>;
    var last: vec2<i32>;
    var y: i32;
    var x: i32;
    var traced_1: vec2<i32>;
    var q_1: vec2<i32>;
    var d_1: f32;
    var param_23: vec2<i32>;
    var local_5: f32;

    let _e121 = (*p_4);
    param_22 = _e121;
    let _e122 = depthAt_u0028_vi2_u003b((&param_22));
    depth_2 = _e122;
    let _e123 = depth_2;
    if (_e123 >= 0.9999998f) {
        return 1f;
    }
    let _e127 = unnamed.occlusionMatrices[1i];
    unproject = _e127;
    let _e129 = unproject[0];
    let _e132 = unproject[1];
    forward = normalize(cross(_e129.xyz, _e132.xyz));
    let _e136 = forward;
    let _e138 = unproject[2];
    let _e142 = unnamed.occlusionData[1i];
    let _e146 = unproject[2][3u];
    let _e152 = unproject[2][3u];
    slope = vec2<f32>(dot(_e136, (_e138.xyz - (_e142.xyz * _e146))), _e152);
    let _e154 = forward;
    let _e156 = unproject[3];
    let _e160 = unnamed.occlusionData[1i];
    let _e164 = unproject[3][3u];
    let _e170 = unproject[3][3u];
    start = vec2<f32>(dot(_e154, (_e156.xyz - (_e160.xyz * _e164))), _e170);
    let _e172 = start;
    let _e173 = slope;
    let _e174 = depth_2;
    along = (_e172 + (_e173 * _e174));
    let _e178 = along[0u];
    let _e180 = along[1u];
    reference = (_e178 / _e180);
    let _e182 = reference;
    tolerance = ((0.05f * abs(_e182)) + 0.02f);
    sum = 0f;
    weight = 0f;
    let _e186 = (*p_4);
    let _e187 = stride_u0028_();
    let _e191 = stride_u0028_();
    middle = ((_e186 + vec2((_e187 / 2i))) / vec2(_e191));
    let _e194 = textureDimensions(rawOcclusionTexture, 0i);
    last = (vec2<i32>(_e194) - vec2(1i));
    y = -2i;
    loop {
        let _e198 = y;
        if (_e198 < 2i) {
            x = -2i;
            loop {
                let _e200 = x;
                if (_e200 < 2i) {
                    let _e202 = middle;
                    let _e203 = x;
                    let _e204 = y;
                    let _e207 = last;
                    traced_1 = clamp((_e202 + vec2<i32>(_e203, _e204)), vec2<i32>(0i, 0i), _e207);
                    let _e209 = traced_1;
                    let _e210 = stride_u0028_();
                    let _e213 = size_u0028_();
                    q_1 = min((_e209 * vec2(_e210)), (_e213 - vec2(1i)));
                    let _e217 = q_1;
                    param_23 = _e217;
                    let _e218 = depthAt_u0028_vi2_u003b((&param_23));
                    d_1 = _e218;
                    let _e219 = d_1;
                    if (_e219 >= 0.9999998f) {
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
                    let _e236 = traced_1;
                    let _e237 = textureLoad(rawOcclusionTexture, _e236, 0i);
                    let _e239 = sum;
                    sum = (_e239 + _e237.x);
                    let _e241 = weight;
                    weight = (_e241 + 1f);
                    continue;
                } else {
                    break;
                }
                continuing {
                    let _e243 = x;
                    x = (_e243 + 1i);
                }
            }
            continue;
        } else {
            break;
        }
        continuing {
            let _e245 = y;
            y = (_e245 + 1i);
        }
    }
    let _e247 = weight;
    if (_e247 > 0f) {
        let _e249 = sum;
        let _e250 = weight;
        local_5 = (_e249 / _e250);
    } else {
        let _e252 = (*p_4);
        let _e253 = stride_u0028_();
        let _e256 = last;
        let _e258 = textureLoad(rawOcclusionTexture, min((_e252 / vec2(_e253)), _e256), 0i);
        local_5 = _e258.x;
    }
    let _e260 = local_5;
    return _e260;
}

fn main_1() {
    var p_5: vec2<i32>;
    var ao_1: f32;
    var local_6: f32;
    var param_24: vec2<i32>;
    var param_25: vec2<i32>;

    let _e105 = gl_FragCoord_1;
    p_5 = vec2<i32>(_e105.xy);
    let _e111 = unnamed.occlusionData[0i][3u];
    if (_e111 > 0.5f) {
        let _e113 = p_5;
        param_24 = _e113;
        let _e114 = blur_u0028_vi2_u003b((&param_24));
        local_6 = _e114;
    } else {
        let _e115 = p_5;
        param_25 = _e115;
        let _e116 = trace_u0028_vi2_u003b((&param_25));
        local_6 = _e116;
    }
    let _e117 = local_6;
    ao_1 = _e117;
    let _e118 = ao_1;
    pixel = vec4<f32>(_e118, _e118, _e118, 1f);
    return;
}

@fragment
fn main(@builtin(position) gl_FragCoord: vec4<f32>) -> @location(0) vec4<f32> {
    gl_FragCoord_1 = gl_FragCoord;
    main_1();
    let _e3 = pixel;
    return _e3;
}
