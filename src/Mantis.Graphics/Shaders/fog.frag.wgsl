struct LocalLighting {
    localLights: array<vec4<f32>, 3>,
    localMatrices: array<mat4x4<f32>, 24>,
    cascadeMatrices: array<mat4x4<f32>, 4>,
    cameraInverse: mat4x4<f32>,
    cameraViewProjection: mat4x4<f32>,
    cascadeSplits: vec4<f32>,
    cascadeTexels: vec4<f32>,
    cascadeDepths: vec4<f32>,
    cascadeView: vec4<f32>,
    cascadeSettings: vec4<f32>,
    cloudLayer: vec4<f32>,
    cloudMotion: vec4<f32>,
    weatherData: array<vec4<f32>, 22>,
    reflectionMatrices: array<mat4x4<f32>, 4>,
    reflectionData: array<vec4<f32>, 12>,
    bakedLight: array<vec4<f32>, 4>,
    skyLight: array<vec4<f32>, 2>,
    hazeColors: array<vec4<f32>, 2>,
    rainMap: array<vec4<f32>, 3>,
}

struct Fog {
    fogMatrices: array<mat4x4<f32>, 2>,
    fogData: array<vec4<f32>, 33>,
}

@group(3) @binding(0)
var<uniform> unnamed: LocalLighting;
@group(2) @binding(4)
var localLightDataTexture: texture_2d<f32>;
@group(2) @binding(5)
var localLightDataSampler: sampler;
@group(3) @binding(1)
var<uniform> unnamed_1: Fog;
@group(2) @binding(2)
var shadowMapTexture: texture_2d<f32>;
@group(2) @binding(3)
var shadowMapSampler: sampler;
@group(2) @binding(0)
var sceneDepthTexture: texture_2d<f32>;
@group(2) @binding(1)
var sceneDepthSampler: sampler;
@group(2) @binding(6)
var marchedTexture: texture_2d<f32>;
@group(2) @binding(7)
var marchedSampler: sampler;
var<private> gl_FragCoord_1: vec4<f32>;
var<private> pixel: vec4<f32>;

fn linearToSrgb_u0028_vf3_u003b(c: ptr<function, vec3<f32>>) -> vec3<f32> {
    let _e147 = (*c);
    (*c) = clamp(_e147, vec3(0f), vec3(1f));
    let _e151 = (*c);
    let _e156 = (*c);
    let _e158 = (*c);
    return select(((pow(_e151, vec3<f32>(0.41666666f, 0.41666666f, 0.41666666f)) * 1.055f) - vec3(0.055f)), (_e156 * 12.92f), (_e158 <= vec3<f32>(0.0031308f, 0.0031308f, 0.0031308f)));
}

fn hash21_u0028_vf2_u003b(p: ptr<function, vec2<f32>>) -> f32 {
    var a: vec3<f32>;

    let _e148 = (*p);
    a = fract((_e148.xyx * vec3<f32>(0.1031f, 0.103f, 0.0973f)));
    let _e152 = a;
    let _e153 = a;
    let _e158 = a;
    a = (_e158 + vec3(dot(_e152, (_e153.yzx + vec3(33.33f)))));
    let _e162 = a[0u];
    let _e164 = a[1u];
    let _e167 = a[2u];
    return fract(((_e162 + _e164) * _e167));
}

fn noise2_u0028_vf2_u003b(p_1: ptr<function, vec2<f32>>) -> f32 {
    var q: vec2<f32>;
    var f: vec2<f32>;
    var param: vec2<f32>;
    var param_1: vec2<f32>;
    var param_2: vec2<f32>;
    var param_3: vec2<f32>;

    let _e153 = (*p_1);
    q = floor(_e153);
    let _e155 = (*p_1);
    f = fract(_e155);
    let _e157 = f;
    let _e158 = f;
    let _e160 = f;
    f = ((_e157 * _e158) * (vec2(3f) - (_e160 * 2f)));
    let _e165 = q;
    param = _e165;
    let _e166 = hash21_u0028_vf2_u003b((&param));
    let _e167 = q;
    param_1 = (_e167 + vec2<f32>(1f, 0f));
    let _e169 = hash21_u0028_vf2_u003b((&param_1));
    let _e171 = f[0u];
    let _e173 = q;
    param_2 = (_e173 + vec2<f32>(0f, 1f));
    let _e175 = hash21_u0028_vf2_u003b((&param_2));
    let _e176 = q;
    param_3 = (_e176 + vec2<f32>(1f, 1f));
    let _e178 = hash21_u0028_vf2_u003b((&param_3));
    let _e180 = f[0u];
    let _e183 = f[1u];
    return mix(mix(_e166, _e169, _e171), mix(_e175, _e178, _e180), _e183);
}

fn cloudCover_u0028_vf2_u003b_f1_u003b_vf4_u003b_vf4_u003b(xz: ptr<function, vec2<f32>>, time: ptr<function, f32>, layer: ptr<function, vec4<f32>>, motion: ptr<function, vec4<f32>>) -> f32 {
    var p_2: vec2<f32>;
    var n: f32;
    var param_4: vec2<f32>;
    var param_5: vec2<f32>;
    var param_6: vec2<f32>;

    let _e155 = (*xz);
    let _e156 = (*motion);
    let _e158 = (*time);
    let _e162 = (*motion)[2u];
    p_2 = ((_e155 - (_e156.xy * _e158)) / vec2(_e162));
    let _e165 = p_2;
    param_4 = _e165;
    let _e166 = noise2_u0028_vf2_u003b((&param_4));
    let _e168 = p_2;
    param_5 = ((_e168 * 2.03f) + vec2(7.1f));
    let _e172 = noise2_u0028_vf2_u003b((&param_5));
    let _e175 = p_2;
    param_6 = ((_e175 * 4.11f) + vec2(2.3f));
    let _e179 = noise2_u0028_vf2_u003b((&param_6));
    n = (((0.5f * _e166) + (0.3f * _e172)) + (0.2f * _e179));
    let _e183 = (*layer)[2u];
    let _e187 = (*layer)[2u];
    let _e190 = n;
    return smoothstep(((1f - _e183) - 0.12f), ((1f - _e187) + 0.12f), _e190);
}

fn cloudShadow_u0028_vf3_u003b_vf3_u003b_f1_u003b_vf4_u003b_vf4_u003b(p_3: ptr<function, vec3<f32>>, l: ptr<function, vec3<f32>>, time_1: ptr<function, f32>, layer_1: ptr<function, vec4<f32>>, motion_1: ptr<function, vec4<f32>>) -> f32 {
    var t: f32;
    var depth: f32;
    var param_7: vec2<f32>;
    var param_8: f32;
    var param_9: vec4<f32>;
    var param_10: vec4<f32>;
    var phi_336_: bool;
    var phi_344_: bool;

    let _e158 = (*layer_1)[1u];
    let _e159 = (_e158 <= 0f);
    phi_336_ = _e159;
    if !(_e159) {
        let _e162 = (*motion_1)[3u];
        phi_336_ = (_e162 <= 0f);
    }
    let _e165 = phi_336_;
    phi_344_ = _e165;
    if !(_e165) {
        let _e168 = (*l)[1u];
        phi_344_ = (_e168 <= 0.01f);
    }
    let _e171 = phi_344_;
    if _e171 {
        return 1f;
    }
    let _e173 = (*layer_1)[0u];
    let _e175 = (*layer_1)[1u];
    let _e179 = (*p_3)[1u];
    let _e182 = (*l)[1u];
    t = (((_e173 + (0.5f * _e175)) - _e179) / _e182);
    let _e184 = t;
    if (_e184 <= 0f) {
        return 1f;
    }
    let _e186 = (*p_3);
    let _e188 = (*l);
    let _e190 = t;
    param_7 = (_e186.xz + (_e188.xz * _e190));
    let _e193 = (*time_1);
    param_8 = _e193;
    let _e194 = (*layer_1);
    param_9 = _e194;
    let _e195 = (*motion_1);
    param_10 = _e195;
    let _e196 = cloudCover_u0028_vf2_u003b_f1_u003b_vf4_u003b_vf4_u003b((&param_7), (&param_8), (&param_9), (&param_10));
    let _e198 = (*layer_1)[3u];
    let _e201 = (*layer_1)[1u];
    let _e205 = (*l)[1u];
    depth = ((((_e196 * _e198) * _e201) * 0.6f) / _e205);
    let _e207 = depth;
    let _e211 = (*motion_1)[3u];
    return mix(1f, exp(-(_e207)), _e211);
}

fn sunShadow_u0028_vf3_u003b(p_4: ptr<function, vec3<f32>>) -> f32 {
    var count: i32;
    var c_1: vec4<f32>;
    var q_1: vec3<f32>;
    var uv: vec2<f32>;
    var depth_1: f32;
    var i: i32;
    var c_2: vec4<f32>;
    var uv_1: vec2<f32>;
    var z: f32;
    var phi_828_: bool;
    var phi_835_: bool;
    var phi_914_: bool;
    var phi_921_: bool;

    let _e158 = unnamed.cascadeView[3u];
    count = i32(_e158);
    let _e160 = count;
    if (_e160 == 0i) {
        let _e164 = unnamed_1.fogMatrices[1i];
        let _e165 = (*p_4);
        c_1 = (_e164 * vec4<f32>(_e165.x, _e165.y, _e165.z, 1f));
        let _e171 = c_1;
        let _e174 = c_1[3u];
        q_1 = (_e171.xyz / vec3(_e174));
        let _e177 = q_1;
        uv = ((_e177.xy * 0.5f) + vec2(0.5f));
        let _e183 = uv[1u];
        uv[1u] = (1f - _e183);
        let _e186 = uv;
        let _e188 = any((_e186 < vec2<f32>(0f, 0f)));
        phi_828_ = _e188;
        if !(_e188) {
            let _e190 = uv;
            phi_828_ = any((_e190 > vec2<f32>(1f, 1f)));
        }
        let _e194 = phi_828_;
        phi_835_ = _e194;
        if !(_e194) {
            let _e197 = q_1[2u];
            phi_835_ = (_e197 > 1f);
        }
        let _e200 = phi_835_;
        if _e200 {
            return 1f;
        }
        let _e202 = q_1[2u];
        let _e204 = uv;
        let _e205 = textureSampleLevel(shadowMapTexture, shadowMapSampler, _e204, 0f);
        return step((_e202 - 0.0015f), _e205.x);
    }
    let _e208 = (*p_4);
    let _e211 = unnamed_1.fogData[0i];
    let _e215 = unnamed.cascadeView;
    depth_1 = dot((_e208 - _e211.xyz), _e215.xyz);
    i = 0i;
    loop {
        let _e218 = i;
        if (_e218 < 4i) {
            let _e220 = i;
            let _e221 = count;
            if (_e220 >= _e221) {
                break;
            }
            let _e223 = depth_1;
            let _e224 = i;
            let _e227 = unnamed.cascadeSplits[_e224];
            if (_e223 > _e227) {
                continue;
            }
            let _e229 = i;
            let _e232 = unnamed.cascadeMatrices[_e229];
            let _e233 = (*p_4);
            c_2 = (_e232 * vec4<f32>(_e233.x, _e233.y, _e233.z, 1f));
            let _e239 = c_2;
            uv_1 = ((_e239.xy * 0.5f) + vec2(0.5f));
            let _e245 = uv_1[1u];
            uv_1[1u] = (1f - _e245);
            let _e248 = uv_1;
            let _e250 = any((_e248 < vec2<f32>(0f, 0f)));
            phi_914_ = _e250;
            if !(_e250) {
                let _e252 = uv_1;
                phi_914_ = any((_e252 > vec2<f32>(1f, 1f)));
            }
            let _e256 = phi_914_;
            phi_921_ = _e256;
            if !(_e256) {
                let _e259 = c_2[2u];
                phi_921_ = (_e259 > 1f);
            }
            let _e262 = phi_921_;
            if _e262 {
                return 1f;
            }
            let _e264 = c_2[2u];
            let _e265 = i;
            let _e268 = unnamed.cascadeTexels[_e265];
            let _e270 = i;
            let _e273 = unnamed.cascadeDepths[_e270];
            z = (_e264 - ((1.5f * _e268) / _e273));
            let _e276 = z;
            let _e277 = i;
            let _e280 = uv_1[0u];
            let _e282 = count;
            let _e286 = uv_1[1u];
            let _e288 = textureSampleLevel(shadowMapTexture, shadowMapSampler, vec2<f32>(((f32(_e277) + _e280) / f32(_e282)), _e286), 0f);
            return step(_e276, _e288.x);
        } else {
            break;
        }
        continuing {
            let _e291 = i;
            i = (_e291 + 1i);
        }
    }
    return 1f;
}

fn phase_u0028_f1_u003b_f1_u003b(g: ptr<function, f32>, c_3: ptr<function, f32>) -> f32 {
    var d: f32;

    let _e149 = (*g);
    let _e150 = (*g);
    let _e153 = (*g);
    let _e155 = (*c_3);
    d = ((1f + (_e149 * _e150)) - ((2f * _e153) * _e155));
    let _e158 = (*g);
    let _e159 = (*g);
    let _e162 = d;
    let _e164 = d;
    return ((1f - (_e158 * _e159)) / ((12.566371f * _e162) * sqrt(_e164)));
}

fn lightTexel_u0028_i1_u003b(index: ptr<function, i32>) -> vec4<f32> {
    let _e147 = (*index);
    let _e149 = (*index);
    let _e153 = textureLoad(localLightDataTexture, vec2<i32>((_e147 & 255i), (_e149 >> u32(8i))), 0i);
    return _e153;
}

fn localScatter_u0028_vf3_u003b_f1_u003b_vi2_u003b_vf3_u003b_f1_u003b(p_5: ptr<function, vec3<f32>>, range: ptr<function, f32>, tile: ptr<function, vec2<i32>>, ray: ptr<function, vec3<f32>>, g_1: ptr<function, f32>) -> vec3<f32> {
    var grid: vec4<f32>;
    var slices: vec4<f32>;
    var slice: i32;
    var local: i32;
    var cluster: i32;
    var ranges: vec4<f32>;
    var param_11: i32;
    var entry: vec2<f32>;
    var local_1: vec2<f32>;
    var first: i32;
    var count_1: i32;
    var sum: vec3<f32>;
    var k: i32;
    var item: i32;
    var i_1: i32;
    var param_12: i32;
    var source: vec4<f32>;
    var param_13: i32;
    var intensity: vec4<f32>;
    var param_14: i32;
    var delta: vec3<f32>;
    var d2_: f32;
    var r2_: f32;
    var toward: vec3<f32>;
    var ratio: f32;
    var cutoff: f32;
    var attenuation: f32;
    var settings: vec4<f32>;
    var param_15: i32;
    var cone: vec4<f32>;
    var param_16: i32;
    var angle: f32;
    var param_17: f32;
    var param_18: f32;

    let _e188 = unnamed.localLights[0i][0u];
    if (_e188 < 0.5f) {
        return vec3<f32>(0f, 0f, 0f);
    }
    let _e192 = unnamed.localLights[1i];
    grid = _e192;
    let _e195 = unnamed.localLights[2i];
    slices = _e195;
    let _e196 = (*range);
    let _e198 = slices[0u];
    if (_e196 <= _e198) {
        local = 0i;
    } else {
        let _e200 = (*range);
        let _e202 = slices[0u];
        let _e206 = slices[1u];
        local = i32(floor((log((_e200 / _e202)) * _e206)));
    }
    let _e210 = local;
    slice = _e210;
    let _e211 = slice;
    let _e213 = grid[2u];
    if (_e211 >= i32(_e213)) {
        return vec3<f32>(0f, 0f, 0f);
    }
    let _e216 = slice;
    let _e218 = grid[1u];
    let _e222 = (*tile)[1u];
    let _e225 = grid[0u];
    let _e229 = (*tile)[0u];
    cluster = ((((_e216 * i32(_e218)) + _e222) * i32(_e225)) + _e229);
    let _e232 = grid[3u];
    let _e234 = cluster;
    param_11 = (i32(_e232) + (_e234 / 2i));
    let _e237 = lightTexel_u0028_i1_u003b((&param_11));
    ranges = _e237;
    let _e238 = cluster;
    if ((_e238 & 1i) == 0i) {
        let _e241 = ranges;
        local_1 = _e241.xy;
    } else {
        let _e243 = ranges;
        local_1 = _e243.zw;
    }
    let _e245 = local_1;
    entry = _e245;
    let _e247 = entry[0u];
    first = i32(_e247);
    let _e250 = entry[1u];
    count_1 = i32(_e250);
    sum = vec3<f32>(0f, 0f, 0f);
    k = 0i;
    loop {
        let _e252 = k;
        let _e253 = count_1;
        if (_e252 < _e253) {
            let _e255 = first;
            let _e256 = k;
            item = (_e255 + _e256);
            let _e259 = slices[2u];
            let _e261 = item;
            param_12 = (i32(_e259) + (_e261 / 4i));
            let _e264 = lightTexel_u0028_i1_u003b((&param_12));
            let _e265 = item;
            let _e266 = (_e265 & 3i);
            i_1 = i32(select(select(select(_e264[0i], _e264[1i], (1i == _e266)), _e264[2i], (2i == _e266)), _e264[3i], (3i == _e266)));
            let _e282 = i_1;
            param_13 = (4i * _e282);
            let _e284 = lightTexel_u0028_i1_u003b((&param_13));
            source = _e284;
            let _e285 = i_1;
            param_14 = ((4i * _e285) + 1i);
            let _e288 = lightTexel_u0028_i1_u003b((&param_14));
            intensity = _e288;
            let _e289 = source;
            let _e291 = (*p_5);
            delta = (_e289.xyz - _e291);
            let _e293 = delta;
            let _e294 = delta;
            d2_ = dot(_e293, _e294);
            let _e297 = source[3u];
            let _e299 = source[3u];
            r2_ = (_e297 * _e299);
            let _e301 = d2_;
            let _e303 = d2_;
            let _e304 = r2_;
            if ((_e301 <= 0.00000000000000000001f) || (_e303 >= _e304)) {
                continue;
            }
            let _e307 = delta;
            let _e308 = d2_;
            toward = (_e307 * inverseSqrt(_e308));
            let _e311 = d2_;
            let _e312 = r2_;
            ratio = (_e311 / _e312);
            let _e314 = ratio;
            let _e315 = ratio;
            cutoff = max(0f, (1f - (_e314 * _e315)));
            let _e319 = cutoff;
            let _e320 = cutoff;
            let _e322 = d2_;
            attenuation = ((_e319 * _e320) / max(_e322, 0.01f));
            let _e325 = i_1;
            param_15 = ((4i * _e325) + 3i);
            let _e328 = lightTexel_u0028_i1_u003b((&param_15));
            settings = _e328;
            let _e330 = intensity[3u];
            if (_e330 > 0.5f) {
                let _e332 = i_1;
                param_16 = ((4i * _e332) + 2i);
                let _e335 = lightTexel_u0028_i1_u003b((&param_16));
                cone = _e335;
                let _e336 = cone;
                let _e338 = toward;
                angle = dot(_e336.xyz, -(_e338));
                let _e341 = angle;
                let _e343 = cone[3u];
                if (_e341 <= _e343) {
                    continue;
                }
                let _e346 = settings[0u];
                let _e348 = cone[3u];
                if (_e346 > _e348) {
                    let _e351 = cone[3u];
                    let _e353 = settings[0u];
                    let _e354 = angle;
                    let _e356 = attenuation;
                    attenuation = (_e356 * smoothstep(_e351, _e353, _e354));
                }
            }
            let _e358 = intensity;
            let _e361 = settings[2u];
            let _e363 = attenuation;
            let _e365 = (*ray);
            let _e366 = toward;
            let _e368 = (*g_1);
            param_17 = _e368;
            param_18 = dot(_e365, _e366);
            let _e369 = phase_u0028_f1_u003b_f1_u003b((&param_17), (&param_18));
            let _e371 = sum;
            sum = (_e371 + (((_e358.xyz * _e361) * _e363) * _e369));
            continue;
        } else {
            break;
        }
        continuing {
            let _e373 = k;
            k = (_e373 + 1i);
        }
    }
    let _e375 = sum;
    return _e375;
}

fn dropLight_u0028_vf3_u003b_f1_u003b_vf3_u003b_vf3_u003b_f1_u003b_vi2_u003b_b1_u003b_f1_u003b(p_6: ptr<function, vec3<f32>>, t_1: ptr<function, f32>, ray_1: ptr<function, vec3<f32>>, l_1: ptr<function, vec3<f32>>, time_2: ptr<function, f32>, tile_1: ptr<function, vec2<i32>>, clouds: ptr<function, bool>, sun: ptr<function, f32>) -> vec3<f32> {
    var sky: vec3<f32>;
    var param_19: vec3<f32>;
    var param_20: f32;
    var param_21: vec2<i32>;
    var param_22: vec3<f32>;
    var param_23: f32;
    var lit: f32;
    var param_24: vec3<f32>;
    var param_25: vec3<f32>;
    var param_26: vec3<f32>;
    var param_27: f32;
    var param_28: vec4<f32>;
    var param_29: vec4<f32>;

    let _e169 = unnamed_1.fogData[5i];
    let _e175 = unnamed.weatherData[1i][2u];
    let _e178 = unnamed.weatherData[3i];
    sky = ((_e169.xyz * 3.1415927f) + (_e178.xyz * _e175));
    let _e185 = unnamed_1.fogData[4i][1u];
    if (_e185 > 0f) {
        let _e190 = unnamed_1.fogData[4i][1u];
        let _e192 = (*p_6);
        param_19 = _e192;
        let _e193 = (*t_1);
        param_20 = _e193;
        let _e194 = (*tile_1);
        param_21 = _e194;
        let _e195 = (*ray_1);
        param_22 = _e195;
        param_23 = 0f;
        let _e196 = localScatter_u0028_vf3_u003b_f1_u003b_vi2_u003b_vf3_u003b_f1_u003b((&param_19), (&param_20), (&param_21), (&param_22), (&param_23));
        let _e198 = sky;
        sky = (_e198 + (_e196 * (_e190 * 4f)));
    }
    let _e201 = (*l_1)[1u];
    lit = (0.5f * max(_e201, 0f));
    let _e204 = lit;
    if (_e204 > 0f) {
        let _e206 = (*p_6);
        param_24 = _e206;
        let _e207 = sunShadow_u0028_vf3_u003b((&param_24));
        let _e208 = lit;
        lit = (_e208 * _e207);
    }
    let _e210 = (*clouds);
    let _e211 = lit;
    if (_e210 && (_e211 > 0f)) {
        let _e214 = (*p_6);
        param_25 = _e214;
        let _e215 = (*l_1);
        param_26 = _e215;
        let _e216 = (*time_2);
        param_27 = _e216;
        let _e219 = unnamed_1.fogData[6i];
        param_28 = _e219;
        let _e222 = unnamed_1.fogData[7i];
        param_29 = _e222;
        let _e223 = cloudShadow_u0028_vf3_u003b_vf3_u003b_f1_u003b_vf4_u003b_vf4_u003b((&param_25), (&param_26), (&param_27), (&param_28), (&param_29));
        let _e224 = lit;
        lit = (_e224 * _e223);
    }
    let _e228 = unnamed.weatherData[20i];
    let _e230 = sky;
    let _e231 = (*sun);
    let _e232 = lit;
    let _e236 = unnamed_1.fogData[32i];
    return (_e228.xyz * (_e230 + (_e236.xyz * (_e231 * _e232))));
}

fn rainHeight_u0028_vi2_u003b_i1_u003b(at: ptr<function, vec2<i32>>, layer_2: ptr<function, i32>) -> f32 {
    var side: i32;

    let _e152 = unnamed.rainMap[2i][1u];
    side = i32(_e152);
    let _e154 = side;
    let _e156 = (*at);
    (*at) = (_e156 & vec2((_e154 - 1i)));
    let _e159 = (*layer_2);
    let _e160 = side;
    let _e166 = (*at)[0u];
    let _e171 = (*at)[1u];
    let _e173 = textureLoad(localLightDataTexture, vec2<i32>(((256i + (_e159 * (_e160 >> u32(2i)))) + (_e166 >> u32(2i))), _e171), 0i);
    let _e175 = (*at)[0u];
    let _e176 = (_e175 & 3i);
    return select(select(select(_e173[0i], _e173[1i], (1i == _e176)), _e173[2i], (2i == _e176)), _e173[3i], (3i == _e176));
}

fn mapCover_u0028_vf3_u003b_vf3_u003b_i1_u003b(p_7: ptr<function, vec3<f32>>, n_1: ptr<function, vec3<f32>>, layer_3: ptr<function, i32>) -> f32 {
    var local_2: f32;
    var window: vec4<f32>;
    var at_1: vec2<f32>;
    var height: f32;
    var first_1: vec2<f32>;
    var inside: vec2<f32>;
    var texel: vec2<i32>;
    var f_1: vec2<f32>;
    var above: vec4<f32>;
    var param_30: vec2<i32>;
    var param_31: i32;
    var param_32: vec2<i32>;
    var param_33: i32;
    var param_34: vec2<i32>;
    var param_35: i32;
    var param_36: vec2<i32>;
    var param_37: i32;
    var covered: vec4<f32>;
    var phi_645_: bool;

    let _e167 = (*layer_3);
    if (_e167 == 0i) {
        let _e172 = unnamed.rainMap[2i][2u];
        local_2 = _e172;
    } else {
        let _e176 = unnamed.rainMap[2i][3u];
        local_2 = _e176;
    }
    let _e177 = local_2;
    if (_e177 < 0.5f) {
        return 0f;
    }
    let _e179 = (*layer_3);
    let _e182 = unnamed.rainMap[_e179];
    window = _e182;
    let _e183 = (*p_7);
    let _e185 = window;
    let _e188 = (*p_7)[1u];
    let _e194 = unnamed.rainMap[2i][0u];
    let _e197 = (*n_1);
    at_1 = ((((_e183.xz + (_e185.zw * _e188)) / vec2(_e194)) + (_e197.xz * 1.5f)) - vec2(0.5f));
    let _e204 = (*p_7)[1u];
    let _e208 = unnamed.rainMap[2i][0u];
    let _e211 = (*n_1)[1u];
    height = (_e204 + ((1.5f * _e208) * _e211));
    let _e214 = at_1;
    first_1 = floor(_e214);
    let _e216 = first_1;
    let _e217 = window;
    inside = (_e216 - _e217.xy);
    let _e220 = inside;
    let _e222 = any((_e220 < vec2<f32>(0f, 0f)));
    phi_645_ = _e222;
    if !(_e222) {
        let _e224 = inside;
        let _e228 = unnamed.rainMap[2i][1u];
        phi_645_ = any((_e224 >= vec2((_e228 - 1f))));
    }
    let _e234 = phi_645_;
    if _e234 {
        return 0f;
    }
    let _e235 = first_1;
    texel = vec2<i32>(_e235);
    let _e237 = at_1;
    let _e238 = first_1;
    f_1 = (_e237 - _e238);
    let _e240 = texel;
    param_30 = _e240;
    let _e241 = (*layer_3);
    param_31 = _e241;
    let _e242 = rainHeight_u0028_vi2_u003b_i1_u003b((&param_30), (&param_31));
    let _e243 = texel;
    param_32 = (_e243 + vec2<i32>(1i, 0i));
    let _e245 = (*layer_3);
    param_33 = _e245;
    let _e246 = rainHeight_u0028_vi2_u003b_i1_u003b((&param_32), (&param_33));
    let _e247 = texel;
    param_34 = (_e247 + vec2<i32>(0i, 1i));
    let _e249 = (*layer_3);
    param_35 = _e249;
    let _e250 = rainHeight_u0028_vi2_u003b_i1_u003b((&param_34), (&param_35));
    let _e251 = texel;
    param_36 = (_e251 + vec2<i32>(1i, 1i));
    let _e253 = (*layer_3);
    param_37 = _e253;
    let _e254 = rainHeight_u0028_vi2_u003b_i1_u003b((&param_36), (&param_37));
    above = vec4<f32>(_e242, _e246, _e250, _e254);
    let _e256 = above;
    let _e257 = height;
    covered = select(vec4<f32>(0f, 0f, 0f, 0f), vec4<f32>(1f, 1f, 1f, 1f), (_e256 > vec4(_e257)));
    let _e262 = covered[0u];
    let _e264 = covered[1u];
    let _e266 = f_1[0u];
    let _e269 = covered[2u];
    let _e271 = covered[3u];
    let _e273 = f_1[0u];
    let _e276 = f_1[1u];
    return mix(mix(_e262, _e264, _e266), mix(_e269, _e271, _e273), _e276);
}

fn shelterCover_u0028_vf3_u003b(p_8: ptr<function, vec3<f32>>) -> f32 {
    var count_2: i32;
    var slant: vec2<f32>;
    var cover: f32;
    var i_2: i32;
    var lo: vec3<f32>;
    var hi: vec3<f32>;
    var h: f32;
    var q_2: vec2<f32>;
    var inside_1: f32;
    var edge: f32;

    let _e160 = unnamed.weatherData[1i][3u];
    count_2 = i32(_e160);
    let _e164 = unnamed.weatherData[2i];
    let _e169 = unnamed.weatherData[3i][3u];
    slant = (_e164.xy / vec2(max(_e169, 0.001f)));
    cover = 0f;
    i_2 = 0i;
    loop {
        let _e173 = i_2;
        if (_e173 < 8i) {
            let _e175 = i_2;
            let _e176 = count_2;
            if (_e175 >= _e176) {
                break;
            }
            let _e178 = i_2;
            let _e183 = unnamed.weatherData[(4i + (2i * _e178))];
            lo = _e183.xyz;
            let _e185 = i_2;
            let _e190 = unnamed.weatherData[(5i + (2i * _e185))];
            hi = _e190.xyz;
            let _e193 = lo[1u];
            let _e195 = (*p_8)[1u];
            h = (_e193 - _e195);
            let _e197 = h;
            if (_e197 < 0f) {
                continue;
            }
            let _e199 = (*p_8);
            let _e201 = slant;
            let _e202 = h;
            q_2 = (_e199.xz - (_e201 * _e202));
            let _e206 = q_2[0u];
            let _e208 = lo[0u];
            let _e211 = hi[0u];
            let _e213 = q_2[0u];
            let _e217 = q_2[1u];
            let _e219 = lo[2u];
            let _e222 = hi[2u];
            let _e224 = q_2[1u];
            inside_1 = min(min((_e206 - _e208), (_e211 - _e213)), min((_e217 - _e219), (_e222 - _e224)));
            let _e228 = h;
            edge = (0.08f + (0.03f * _e228));
            let _e231 = cover;
            let _e232 = edge;
            let _e234 = edge;
            let _e235 = inside_1;
            cover = max(_e231, smoothstep(-(_e232), _e234, _e235));
            continue;
        } else {
            break;
        }
        continuing {
            let _e238 = i_2;
            i_2 = (_e238 + 1i);
        }
    }
    let _e240 = cover;
    return _e240;
}

fn airCover_u0028_vf3_u003b_i1_u003b(p_9: ptr<function, vec3<f32>>, layer_4: ptr<function, i32>) -> f32 {
    var param_38: vec3<f32>;
    var param_39: vec3<f32>;
    var param_40: vec3<f32>;
    var param_41: i32;

    let _e152 = (*p_9);
    param_38 = _e152;
    let _e153 = shelterCover_u0028_vf3_u003b((&param_38));
    let _e154 = (*p_9);
    param_39 = _e154;
    param_40 = vec3<f32>(0f, 1f, 0f);
    let _e155 = (*layer_4);
    param_41 = _e155;
    let _e156 = mapCover_u0028_vf3_u003b_vf3_u003b_i1_u003b((&param_39), (&param_40), (&param_41));
    return max(_e153, _e156);
}

fn precipitation_u0028_vf3_u003b_vf3_u003b_f1_u003b_f1_u003b_vf3_u003b_vi2_u003b_b1_u003b_f1_u003b_f1_u003b_f1_u003b_vf3_u003b(eye: ptr<function, vec3<f32>>, ray_2: ptr<function, vec3<f32>>, dist: ptr<function, f32>, time_3: ptr<function, f32>, l_2: ptr<function, vec3<f32>>, tile_2: ptr<function, vec2<i32>>, clouds_1: ptr<function, bool>, clearing: ptr<function, f32>, limit: ptr<function, f32>, pixelAngle: ptr<function, f32>, glow: ptr<function, vec3<f32>>) -> vec4<f32> {
    var rain: f32;
    var snow: f32;
    var flat2_: f32;
    var flatLength: f32;
    var angle_1: f32;
    var tangent: vec2<f32>;
    var sum_1: vec3<f32>;
    var covered_1: f32;
    var layer_5: i32;
    var radius: f32;
    var t_2: f32;
    var p_10: vec3<f32>;
    var u: f32;
    var seed: f32;
    var seen: f32;
    var around: f32;
    var width: f32;
    var x: f32;
    var column: f32;
    var y: f32;
    var param_42: vec2<f32>;
    var cell: vec2<f32>;
    var param_43: vec2<f32>;
    var real: f32;
    var drawn: f32;
    var across: f32;
    var param_44: vec2<f32>;
    var along: f32;
    var param_45: vec2<f32>;
    var a_1: f32;
    var param_46: vec2<f32>;
    var param_47: vec3<f32>;
    var param_48: i32;
    var param_49: vec3<f32>;
    var param_50: f32;
    var param_51: vec3<f32>;
    var param_52: vec3<f32>;
    var param_53: f32;
    var param_54: vec2<i32>;
    var param_55: bool;
    var param_56: f32;
    var fall: f32;
    var x_1: f32;
    var y_1: f32;
    var cell_1: vec2<f32>;
    var param_57: vec2<f32>;
    var center: vec2<f32>;
    var param_58: vec2<f32>;
    var param_59: vec2<f32>;
    var param_60: vec2<f32>;
    var r: f32;
    var a_2: f32;
    var param_61: vec3<f32>;
    var param_62: i32;
    var param_63: vec3<f32>;
    var param_64: f32;
    var param_65: vec3<f32>;
    var param_66: vec3<f32>;
    var param_67: f32;
    var param_68: vec2<i32>;
    var param_69: bool;
    var param_70: f32;
    var phi_1555_: bool;
    var phi_1702_: bool;

    (*glow) = vec3<f32>(0f, 0f, 0f);
    let _e222 = unnamed.weatherData[21i][0u];
    rain = _e222;
    let _e226 = unnamed.weatherData[21i][1u];
    snow = _e226;
    let _e227 = (*ray_2);
    let _e229 = (*ray_2);
    flat2_ = dot(_e227.xz, _e229.xz);
    let _e232 = rain;
    let _e233 = snow;
    let _e236 = flat2_;
    if (((_e232 + _e233) <= 0f) || (_e236 < 0.0001f)) {
        return vec4<f32>(0f, 0f, 0f, 0f);
    }
    let _e239 = flat2_;
    flatLength = sqrt(_e239);
    let _e242 = (*ray_2)[2u];
    let _e244 = (*ray_2)[0u];
    angle_1 = atan2(_e242, _e244);
    let _e247 = (*ray_2)[2u];
    let _e250 = (*ray_2)[0u];
    let _e252 = flatLength;
    tangent = (vec2<f32>(-(_e247), _e250) / vec2(_e252));
    sum_1 = vec3<f32>(0f, 0f, 0f);
    covered_1 = 0f;
    layer_5 = 0i;
    loop {
        let _e255 = layer_5;
        if (_e255 < 6i) {
            let _e257 = layer_5;
            radius = (1.5f * exp2(f32(_e257)));
            let _e261 = radius;
            let _e262 = flatLength;
            t_2 = (_e261 / _e262);
            let _e264 = t_2;
            let _e265 = (*dist);
            if (_e264 >= _e265) {
                break;
            }
            let _e267 = (*eye);
            let _e268 = (*ray_2);
            let _e269 = t_2;
            p_10 = (_e267 + (_e268 * _e269));
            let _e272 = angle_1;
            let _e273 = radius;
            u = (_e272 * _e273);
            let _e275 = layer_5;
            seed = (f32(_e275) * 13.7f);
            let _e278 = covered_1;
            let _e280 = (*clearing);
            let _e282 = t_2;
            let _e283 = (*limit);
            seen = ((1f - _e278) * pow(max(_e280, 0.000001f), min((_e282 / _e283), 1f)));
            let _e288 = rain;
            if (_e288 > 0f) {
                let _e290 = radius;
                let _e292 = radius;
                around = floor(((6.2831855f * _e290) / (0.09f + (0.02f * _e292))));
                let _e297 = radius;
                let _e299 = around;
                width = ((6.2831855f * _e297) / _e299);
                let _e301 = u;
                let _e303 = p_10[1u];
                let _e306 = unnamed.weatherData[2i];
                let _e308 = tangent;
                let _e313 = width;
                x = ((_e301 + ((_e303 * dot(_e306.xy, _e308)) / 9f)) / _e313);
                let _e315 = x;
                let _e316 = floor(_e315);
                let _e317 = around;
                column = (_e316 - (floor((_e316 / _e317)) * _e317));
                let _e323 = p_10[1u];
                let _e324 = (*time_3);
                let _e328 = column;
                let _e329 = seed;
                param_42 = vec2<f32>(_e328, (_e329 + 5.3f));
                let _e332 = hash21_u0028_vf2_u003b((&param_42));
                y = (((_e323 + (9f * _e324)) / 1.2f) + _e332);
                let _e334 = column;
                let _e335 = y;
                let _e338 = seed;
                cell = (vec2<f32>(_e334, floor(_e335)) + vec2(_e338));
                let _e341 = cell;
                param_43 = _e341;
                let _e342 = hash21_u0028_vf2_u003b((&param_43));
                let _e343 = rain;
                if (_e342 < _e343) {
                    let _e345 = radius;
                    real = (0.0015f + (0.0005f * _e345));
                    let _e348 = real;
                    let _e349 = (*pixelAngle);
                    let _e350 = t_2;
                    let _e353 = width;
                    drawn = min(max(_e348, (_e349 * _e350)), (0.2f * _e353));
                    let _e356 = x;
                    let _e359 = cell;
                    param_44 = (_e359 + vec2(3.1f));
                    let _e362 = hash21_u0028_vf2_u003b((&param_44));
                    let _e366 = width;
                    let _e368 = drawn;
                    across = ((abs(((fract(_e356) - 0.2f) - (0.6f * _e362))) * _e366) / _e368);
                    let _e370 = y;
                    let _e372 = cell;
                    param_45 = (_e372 + vec2(7.7f));
                    let _e375 = hash21_u0028_vf2_u003b((&param_45));
                    along = (((fract(_e370) - (_e375 * 0.5833333f)) * 1.2f) / 0.5f);
                    let _e380 = across;
                    let _e383 = along;
                    let _e385 = along;
                    let _e390 = real;
                    let _e391 = drawn;
                    a_1 = ((max((1f - _e380), 0f) * clamp(((5f * _e383) * (1f - _e385)), 0f, 1f)) * min((_e390 / _e391), 1f));
                    let _e395 = cell;
                    param_46 = (_e395 + vec2(11.9f));
                    let _e398 = hash21_u0028_vf2_u003b((&param_46));
                    let _e401 = radius;
                    let _e403 = (*dist);
                    let _e404 = t_2;
                    let _e408 = a_1;
                    a_1 = (_e408 * ((0.3f * (0.5f + _e398)) * smoothstep(0f, (0.1f * _e401), (_e403 - _e404))));
                    let _e410 = a_1;
                    let _e411 = (_e410 > 0f);
                    phi_1555_ = _e411;
                    if _e411 {
                        let _e412 = p_10;
                        param_47 = _e412;
                        param_48 = 0i;
                        let _e413 = airCover_u0028_vf3_u003b_i1_u003b((&param_47), (&param_48));
                        phi_1555_ = (_e413 <= 0.5f);
                    }
                    let _e416 = phi_1555_;
                    if _e416 {
                        let _e417 = a_1;
                        let _e418 = seen;
                        let _e420 = p_10;
                        param_49 = _e420;
                        let _e421 = t_2;
                        param_50 = _e421;
                        let _e422 = (*ray_2);
                        param_51 = _e422;
                        let _e423 = (*l_2);
                        param_52 = _e423;
                        let _e424 = (*time_3);
                        param_53 = _e424;
                        let _e425 = (*tile_2);
                        param_54 = _e425;
                        let _e426 = (*clouds_1);
                        param_55 = _e426;
                        param_56 = 0.6f;
                        let _e427 = dropLight_u0028_vf3_u003b_f1_u003b_vf3_u003b_vf3_u003b_f1_u003b_vi2_u003b_b1_u003b_f1_u003b((&param_49), (&param_50), (&param_51), (&param_52), (&param_53), (&param_54), (&param_55), (&param_56));
                        let _e429 = (*glow);
                        (*glow) = (_e429 + (_e427 * (_e417 * _e418)));
                    }
                }
            }
            let _e431 = snow;
            let _e433 = layer_5;
            if ((_e431 > 0f) && (_e433 < 4i)) {
                fall = 1.4f;
                let _e436 = u;
                let _e438 = p_10[1u];
                let _e441 = unnamed.weatherData[2i];
                let _e443 = tangent;
                let _e446 = fall;
                x_1 = (_e436 + ((_e438 * dot(_e441.xy, _e443)) / _e446));
                let _e450 = p_10[1u];
                let _e451 = fall;
                let _e452 = (*time_3);
                y_1 = (_e450 + (_e451 * _e452));
                let _e455 = x_1;
                let _e456 = y_1;
                let _e461 = seed;
                cell_1 = ((floor((vec2<f32>(_e455, _e456) / vec2(0.35f))) + vec2(_e461)) + vec2(41f));
                let _e466 = cell_1;
                param_57 = _e466;
                let _e467 = hash21_u0028_vf2_u003b((&param_57));
                let _e468 = snow;
                if (_e467 < _e468) {
                    let _e470 = x_1;
                    let _e471 = y_1;
                    let _e478 = cell_1;
                    param_58 = (_e478 + vec2(1.3f));
                    let _e481 = hash21_u0028_vf2_u003b((&param_58));
                    let _e482 = cell_1;
                    param_59 = (_e482 + vec2(9.1f));
                    let _e485 = hash21_u0028_vf2_u003b((&param_59));
                    center = (((floor((vec2<f32>(_e470, _e471) / vec2(0.35f))) + vec2(0.2f)) + (vec2<f32>(_e481, _e485) * 0.6f)) * 0.35f);
                    let _e490 = (*time_3);
                    let _e492 = cell_1;
                    param_60 = (_e492 + vec2(4.4f));
                    let _e495 = hash21_u0028_vf2_u003b((&param_60));
                    let _e501 = center[0u];
                    center[0u] = (_e501 + (0.06f * sin(((_e490 * 1.7f) + (6.28f * _e495)))));
                    let _e504 = x_1;
                    let _e505 = y_1;
                    let _e507 = center;
                    let _e510 = radius;
                    r = (length((vec2<f32>(_e504, _e505) - _e507)) / (0.012f + (0.004f * _e510)));
                    let _e514 = r;
                    a_2 = ((1f - smoothstep(0.5f, 1f, _e514)) * 0.85f);
                    let _e518 = a_2;
                    let _e519 = (_e518 > 0f);
                    phi_1702_ = _e519;
                    if _e519 {
                        let _e520 = p_10;
                        param_61 = _e520;
                        param_62 = 1i;
                        let _e521 = airCover_u0028_vf3_u003b_i1_u003b((&param_61), (&param_62));
                        phi_1702_ = (_e521 <= 0.5f);
                    }
                    let _e524 = phi_1702_;
                    if _e524 {
                        let _e525 = a_2;
                        let _e526 = covered_1;
                        let _e530 = p_10;
                        param_63 = _e530;
                        let _e531 = t_2;
                        param_64 = _e531;
                        let _e532 = (*ray_2);
                        param_65 = _e532;
                        let _e533 = (*l_2);
                        param_66 = _e533;
                        let _e534 = (*time_3);
                        param_67 = _e534;
                        let _e535 = (*tile_2);
                        param_68 = _e535;
                        let _e536 = (*clouds_1);
                        param_69 = _e536;
                        param_70 = 1f;
                        let _e537 = dropLight_u0028_vf3_u003b_f1_u003b_vf3_u003b_vf3_u003b_f1_u003b_vi2_u003b_b1_u003b_f1_u003b((&param_63), (&param_64), (&param_65), (&param_66), (&param_67), (&param_68), (&param_69), (&param_70));
                        let _e539 = sum_1;
                        sum_1 = (_e539 + (_e537 * ((_e525 * (1f - _e526)) * 0.9f)));
                        let _e541 = a_2;
                        let _e542 = covered_1;
                        let _e545 = covered_1;
                        covered_1 = (_e545 + (_e541 * (1f - _e542)));
                    }
                }
            }
            continue;
        } else {
            break;
        }
        continuing {
            let _e547 = layer_5;
            layer_5 = (_e547 + 1i);
        }
    }
    let _e549 = sum_1;
    let _e550 = covered_1;
    return vec4<f32>(_e549.x, _e549.y, _e549.z, _e550);
}

fn cloudProfile_u0028_f1_u003b(h_1: ptr<function, f32>) -> f32 {
    let _e147 = (*h_1);
    let _e149 = (*h_1);
    return (smoothstep(0f, 0.25f, _e147) * smoothstep(1f, 0.55f, _e149));
}

fn fogDepth_u0028_vf3_u003b_vf3_u003b_f1_u003b(eye_1: ptr<function, vec3<f32>>, ray_3: ptr<function, vec3<f32>>, t_3: ptr<function, f32>) -> f32 {
    var k_1: f32;
    var from_: f32;
    var rise: f32;
    var to: f32;
    var a_3: f32;
    var local_3: f32;
    var b: f32;
    var local_4: f32;

    let _e160 = unnamed_1.fogData[3i][1u];
    k_1 = _e160;
    let _e162 = (*eye_1)[1u];
    let _e166 = unnamed_1.fogData[3i][0u];
    from_ = (_e162 - _e166);
    let _e169 = (*ray_3)[1u];
    let _e170 = (*t_3);
    rise = (_e169 * _e170);
    let _e172 = from_;
    let _e173 = rise;
    to = (_e172 + _e173);
    let _e175 = rise;
    let _e177 = k_1;
    if ((abs(_e175) * _e177) < 0.01f) {
        let _e183 = unnamed_1.fogData[2i][3u];
        let _e184 = k_1;
        let _e186 = from_;
        let _e187 = rise;
        let _e194 = (*t_3);
        return ((_e183 * exp((-(_e184) * max((_e186 + (0.5f * _e187)), 0f)))) * _e194);
    }
    let _e196 = from_;
    if (_e196 > 0f) {
        let _e198 = k_1;
        let _e200 = from_;
        let _e204 = k_1;
        local_3 = ((1f - exp((-(_e198) * _e200))) / _e204);
    } else {
        let _e206 = from_;
        local_3 = _e206;
    }
    let _e207 = local_3;
    a_3 = _e207;
    let _e208 = to;
    if (_e208 > 0f) {
        let _e210 = k_1;
        let _e212 = to;
        let _e216 = k_1;
        local_4 = ((1f - exp((-(_e210) * _e212))) / _e216);
    } else {
        let _e218 = to;
        local_4 = _e218;
    }
    let _e219 = local_4;
    b = _e219;
    let _e223 = unnamed_1.fogData[2i][3u];
    let _e224 = b;
    let _e225 = a_3;
    let _e229 = (*ray_3)[1u];
    return ((_e223 * (_e224 - _e225)) / _e229);
}

fn clipCone_u0028_vf2_u003b_vf3_u003b_vf3_u003b_vf3_u003b_f1_u003b(span: ptr<function, vec2<f32>>, from_1: ptr<function, vec3<f32>>, ray_4: ptr<function, vec3<f32>>, axis: ptr<function, vec3<f32>>, cosine: ptr<function, f32>) -> vec2<f32> {
    var along_1: f32;
    var start: f32;
    var c2_: f32;
    var a_4: f32;
    var b_1: f32;
    var c_4: f32;
    var root: f32;
    var first_2: f32;
    var second: f32;
    var lo_1: f32;
    var hi_1: f32;
    var local_5: vec2<f32>;
    var local_6: vec2<f32>;

    let _e164 = (*axis);
    let _e165 = (*ray_4);
    along_1 = dot(_e164, _e165);
    let _e167 = (*axis);
    let _e168 = (*from_1);
    start = dot(_e167, _e168);
    let _e170 = (*cosine);
    let _e171 = (*cosine);
    c2_ = (_e170 * _e171);
    let _e173 = along_1;
    let _e174 = along_1;
    let _e176 = c2_;
    a_4 = ((_e173 * _e174) - _e176);
    let _e178 = along_1;
    let _e179 = start;
    let _e181 = c2_;
    let _e182 = (*ray_4);
    let _e183 = (*from_1);
    b_1 = ((_e178 * _e179) - (_e181 * dot(_e182, _e183)));
    let _e187 = start;
    let _e188 = start;
    let _e190 = c2_;
    let _e191 = (*from_1);
    let _e192 = (*from_1);
    c_4 = ((_e187 * _e188) - (_e190 * dot(_e191, _e192)));
    let _e196 = a_4;
    if (abs(_e196) < 0.00001f) {
        let _e199 = a_4;
        a_4 = select(0.00001f, -0.00001f, (_e199 < 0f));
    }
    let _e202 = b_1;
    let _e203 = b_1;
    let _e205 = a_4;
    let _e206 = c_4;
    root = ((_e202 * _e203) - (_e205 * _e206));
    let _e209 = root;
    if (_e209 <= 0f) {
        let _e211 = a_4;
        let _e213 = (*span);
        return select(_e213, vec2<f32>(1f, 0f), vec2((_e211 < 0f)));
    }
    let _e216 = root;
    root = sqrt(_e216);
    let _e218 = b_1;
    let _e220 = root;
    let _e222 = a_4;
    first_2 = ((-(_e218) - _e220) / _e222);
    let _e224 = b_1;
    let _e226 = root;
    let _e228 = a_4;
    second = ((-(_e224) + _e226) / _e228);
    let _e230 = first_2;
    let _e231 = second;
    lo_1 = min(_e230, _e231);
    let _e233 = first_2;
    let _e234 = second;
    hi_1 = max(_e233, _e234);
    let _e236 = a_4;
    if (_e236 < 0f) {
        let _e238 = start;
        let _e239 = along_1;
        let _e241 = lo_1;
        let _e242 = hi_1;
        if ((_e238 + ((_e239 * 0.5f) * (_e241 + _e242))) > 0f) {
            let _e248 = (*span)[0u];
            let _e249 = lo_1;
            let _e252 = (*span)[1u];
            let _e253 = hi_1;
            local_5 = vec2<f32>(max(_e248, _e249), min(_e252, _e253));
        } else {
            local_5 = vec2<f32>(1f, 0f);
        }
        let _e256 = local_5;
        return _e256;
    }
    let _e257 = along_1;
    if (_e257 > 0f) {
        let _e260 = (*span)[0u];
        let _e261 = hi_1;
        let _e264 = (*span)[1u];
        local_6 = vec2<f32>(max(_e260, _e261), _e264);
    } else {
        let _e267 = (*span)[0u];
        let _e269 = (*span)[1u];
        let _e270 = lo_1;
        local_6 = vec2<f32>(_e267, min(_e269, _e270));
    }
    let _e273 = local_6;
    return _e273;
}

fn lampGlow_u0028_vf3_u003b_vf3_u003b_f1_u003b_vi2_u003b_f1_u003b_f1_u003b_f1_u003b(eye_2: ptr<function, vec3<f32>>, ray_5: ptr<function, vec3<f32>>, limit_1: ptr<function, f32>, tile_3: ptr<function, vec2<i32>>, rainHaze: ptr<function, f32>, snowHaze: ptr<function, f32>, thinner: ptr<function, f32>) -> vec3<f32> {
    var grid_1: vec4<f32>;
    var slices_1: vec4<f32>;
    var g_2: f32;
    var sum_2: vec3<f32>;
    var slice_1: i32;
    var cluster_1: i32;
    var ranges_1: vec4<f32>;
    var param_71: i32;
    var entry_1: vec2<f32>;
    var local_7: vec2<f32>;
    var first_3: i32;
    var count_3: i32;
    var k_2: i32;
    var item_1: i32;
    var i_3: i32;
    var param_72: i32;
    var source_1: vec4<f32>;
    var param_73: i32;
    var from_2: vec3<f32>;
    var middle: f32;
    var r2_1: f32;
    var near2_: f32;
    var reach: f32;
    var span_1: vec2<f32>;
    var enter: f32;
    var home: i32;
    var local_8: i32;
    var settings_1: vec4<f32>;
    var param_74: i32;
    var intensity_1: vec4<f32>;
    var param_75: i32;
    var cone_1: vec4<f32>;
    var spot: bool;
    var param_76: i32;
    var param_77: vec2<f32>;
    var param_78: vec3<f32>;
    var param_79: vec3<f32>;
    var param_80: vec3<f32>;
    var param_81: f32;
    var h_2: f32;
    var a_5: f32;
    var b_2: f32;
    var total: f32;
    var n_2: i32;
    var x_2: f32;
    var indexable: array<f32, 5>;
    var t_4: f32;
    var d2_1: f32;
    var ratio_1: f32;
    var cosine_1: f32;
    var p_11: vec3<f32>;
    var light: f32;
    var angle_2: f32;
    var local_9: f32;
    var fog: f32;
    var param_82: vec3<f32>;
    var param_83: i32;
    var param_84: vec3<f32>;
    var param_85: i32;
    var indexable_1: array<f32, 5>;
    var param_86: vec3<f32>;
    var param_87: vec3<f32>;
    var param_88: f32;
    var param_89: f32;
    var param_90: f32;
    var phi_2032_: bool;

    let _e220 = unnamed.localLights[1i];
    grid_1 = _e220;
    let _e223 = unnamed.localLights[2i];
    slices_1 = _e223;
    let _e227 = unnamed_1.fogData[3i][2u];
    g_2 = _e227;
    sum_2 = vec3<f32>(0f, 0f, 0f);
    slice_1 = 0i;
    loop {
        let _e228 = slice_1;
        let _e230 = grid_1[2u];
        if (_e228 < i32(_e230)) {
            let _e233 = slice_1;
            let _e234 = (_e233 > 0i);
            phi_2032_ = _e234;
            if _e234 {
                let _e236 = slices_1[0u];
                let _e237 = slice_1;
                let _e240 = slices_1[1u];
                let _e244 = (*limit_1);
                phi_2032_ = ((_e236 * exp((f32(_e237) / _e240))) > _e244);
            }
            let _e247 = phi_2032_;
            if _e247 {
                break;
            }
            let _e248 = slice_1;
            let _e250 = grid_1[1u];
            let _e254 = (*tile_3)[1u];
            let _e257 = grid_1[0u];
            let _e261 = (*tile_3)[0u];
            cluster_1 = ((((_e248 * i32(_e250)) + _e254) * i32(_e257)) + _e261);
            let _e264 = grid_1[3u];
            let _e266 = cluster_1;
            param_71 = (i32(_e264) + (_e266 / 2i));
            let _e269 = lightTexel_u0028_i1_u003b((&param_71));
            ranges_1 = _e269;
            let _e270 = cluster_1;
            if ((_e270 & 1i) == 0i) {
                let _e273 = ranges_1;
                local_7 = _e273.xy;
            } else {
                let _e275 = ranges_1;
                local_7 = _e275.zw;
            }
            let _e277 = local_7;
            entry_1 = _e277;
            let _e279 = entry_1[0u];
            first_3 = i32(_e279);
            let _e282 = entry_1[1u];
            count_3 = i32(_e282);
            k_2 = 0i;
            loop {
                let _e284 = k_2;
                let _e285 = count_3;
                if (_e284 < _e285) {
                    let _e287 = first_3;
                    let _e288 = k_2;
                    item_1 = (_e287 + _e288);
                    let _e291 = slices_1[2u];
                    let _e293 = item_1;
                    param_72 = (i32(_e291) + (_e293 / 4i));
                    let _e296 = lightTexel_u0028_i1_u003b((&param_72));
                    let _e297 = item_1;
                    let _e298 = (_e297 & 3i);
                    i_3 = i32(select(select(select(_e296[0i], _e296[1i], (1i == _e298)), _e296[2i], (2i == _e298)), _e296[3i], (3i == _e298)));
                    let _e314 = i_3;
                    param_73 = (4i * _e314);
                    let _e316 = lightTexel_u0028_i1_u003b((&param_73));
                    source_1 = _e316;
                    let _e317 = (*eye_2);
                    let _e318 = source_1;
                    from_2 = (_e317 - _e318.xyz);
                    let _e321 = from_2;
                    let _e322 = (*ray_5);
                    middle = -(dot(_e321, _e322));
                    let _e326 = source_1[3u];
                    let _e328 = source_1[3u];
                    r2_1 = (_e326 * _e328);
                    let _e330 = from_2;
                    let _e331 = from_2;
                    let _e333 = middle;
                    let _e334 = middle;
                    near2_ = max((dot(_e330, _e331) - (_e333 * _e334)), 0f);
                    let _e338 = near2_;
                    let _e339 = r2_1;
                    if (_e338 >= _e339) {
                        continue;
                    }
                    let _e341 = r2_1;
                    let _e342 = near2_;
                    reach = sqrt((_e341 - _e342));
                    let _e345 = middle;
                    let _e346 = reach;
                    let _e349 = middle;
                    let _e350 = reach;
                    let _e352 = (*limit_1);
                    span_1 = vec2<f32>(max((_e345 - _e346), 0f), min((_e349 + _e350), _e352));
                    let _e356 = span_1[1u];
                    let _e358 = span_1[0u];
                    if (_e356 <= _e358) {
                        continue;
                    }
                    let _e361 = span_1[0u];
                    let _e363 = span_1[1u];
                    enter = mix(_e361, _e363, 0.001f);
                    let _e365 = enter;
                    let _e367 = slices_1[0u];
                    if (_e365 <= _e367) {
                        local_8 = 0i;
                    } else {
                        let _e369 = enter;
                        let _e371 = slices_1[0u];
                        let _e375 = slices_1[1u];
                        local_8 = i32(floor((log((_e369 / _e371)) * _e375)));
                    }
                    let _e379 = local_8;
                    home = _e379;
                    let _e380 = home;
                    let _e381 = slice_1;
                    if (_e380 != _e381) {
                        continue;
                    }
                    let _e383 = i_3;
                    param_74 = ((4i * _e383) + 3i);
                    let _e386 = lightTexel_u0028_i1_u003b((&param_74));
                    settings_1 = _e386;
                    let _e387 = i_3;
                    param_75 = ((4i * _e387) + 1i);
                    let _e390 = lightTexel_u0028_i1_u003b((&param_75));
                    intensity_1 = _e390;
                    cone_1 = vec4<f32>(0f, 0f, 0f, 0f);
                    let _e392 = settings_1[2u];
                    if (_e392 <= 0f) {
                        continue;
                    }
                    let _e395 = intensity_1[3u];
                    spot = (_e395 > 0.5f);
                    let _e397 = spot;
                    if _e397 {
                        let _e398 = i_3;
                        param_76 = ((4i * _e398) + 2i);
                        let _e401 = lightTexel_u0028_i1_u003b((&param_76));
                        cone_1 = _e401;
                        let _e403 = cone_1[3u];
                        if (_e403 > 0f) {
                            let _e405 = span_1;
                            param_77 = _e405;
                            let _e406 = from_2;
                            param_78 = _e406;
                            let _e407 = (*ray_5);
                            param_79 = _e407;
                            let _e408 = cone_1;
                            param_80 = _e408.xyz;
                            let _e411 = cone_1[3u];
                            param_81 = _e411;
                            let _e412 = clipCone_u0028_vf2_u003b_vf3_u003b_vf3_u003b_vf3_u003b_f1_u003b((&param_77), (&param_78), (&param_79), (&param_80), (&param_81));
                            span_1 = _e412;
                        }
                        let _e414 = span_1[1u];
                        let _e416 = span_1[0u];
                        if (_e414 <= _e416) {
                            continue;
                        }
                    }
                    let _e418 = near2_;
                    h_2 = max(sqrt(_e418), 0.1f);
                    let _e422 = span_1[0u];
                    let _e423 = middle;
                    let _e425 = h_2;
                    a_5 = atan(((_e422 - _e423) / _e425));
                    let _e429 = span_1[1u];
                    let _e430 = middle;
                    let _e432 = h_2;
                    b_2 = atan(((_e429 - _e430) / _e432));
                    total = 0f;
                    n_2 = 0i;
                    loop {
                        let _e435 = n_2;
                        if (_e435 < 5i) {
                            let _e437 = h_2;
                            let _e438 = a_5;
                            let _e439 = b_2;
                            let _e442 = b_2;
                            let _e443 = a_5;
                            let _e446 = n_2;
                            indexable = array<f32, 5>(-0.9061798f, -0.5384693f, 0f, 0.5384693f, 0.9061798f);
                            let _e448 = indexable[_e446];
                            x_2 = (_e437 * tan(((0.5f * (_e438 + _e439)) + ((0.5f * (_e442 - _e443)) * _e448))));
                            let _e453 = middle;
                            let _e454 = x_2;
                            t_4 = (_e453 + _e454);
                            let _e456 = near2_;
                            let _e457 = x_2;
                            let _e458 = x_2;
                            d2_1 = max((_e456 + (_e457 * _e458)), 0.00000001f);
                            let _e462 = d2_1;
                            let _e463 = r2_1;
                            ratio_1 = min((_e462 / _e463), 1f);
                            let _e466 = x_2;
                            let _e468 = d2_1;
                            cosine_1 = (-(_e466) * inverseSqrt(_e468));
                            let _e471 = (*eye_2);
                            let _e472 = (*ray_5);
                            let _e473 = t_4;
                            p_11 = (_e471 + (_e472 * _e473));
                            let _e476 = ratio_1;
                            let _e477 = ratio_1;
                            let _e480 = ratio_1;
                            let _e481 = ratio_1;
                            let _e485 = h_2;
                            let _e486 = h_2;
                            let _e488 = x_2;
                            let _e489 = x_2;
                            let _e493 = h_2;
                            let _e494 = d2_1;
                            light = ((((1f - (_e476 * _e477)) * (1f - (_e480 * _e481))) * ((_e485 * _e486) + (_e488 * _e489))) / (_e493 * max(_e494, 0.01f)));
                            let _e498 = spot;
                            if _e498 {
                                let _e499 = cone_1;
                                let _e501 = p_11;
                                let _e502 = source_1;
                                let _e506 = d2_1;
                                angle_2 = (dot(_e499.xyz, (_e501 - _e502.xyz)) * inverseSqrt(_e506));
                                let _e510 = settings_1[0u];
                                let _e512 = cone_1[3u];
                                if (_e510 > _e512) {
                                    let _e515 = cone_1[3u];
                                    let _e517 = settings_1[0u];
                                    let _e518 = angle_2;
                                    local_9 = smoothstep(_e515, _e517, _e518);
                                } else {
                                    let _e521 = cone_1[3u];
                                    let _e522 = angle_2;
                                    local_9 = step(_e521, _e522);
                                }
                                let _e524 = local_9;
                                let _e525 = light;
                                light = (_e525 * _e524);
                            }
                            let _e530 = unnamed_1.fogData[2i][3u];
                            let _e534 = unnamed_1.fogData[3i][1u];
                            let _e537 = p_11[1u];
                            let _e541 = unnamed_1.fogData[3i][0u];
                            fog = (_e530 * exp((-(_e534) * max((_e537 - _e541), 0f))));
                            let _e547 = (*rainHaze);
                            if (_e547 > 0f) {
                                let _e549 = (*rainHaze);
                                let _e550 = p_11;
                                param_82 = _e550;
                                param_83 = 0i;
                                let _e551 = airCover_u0028_vf3_u003b_i1_u003b((&param_82), (&param_83));
                                let _e554 = fog;
                                fog = (_e554 + (_e549 * (1f - _e551)));
                            }
                            let _e556 = (*snowHaze);
                            if (_e556 > 0f) {
                                let _e558 = (*snowHaze);
                                let _e559 = p_11;
                                param_84 = _e559;
                                param_85 = 1i;
                                let _e560 = airCover_u0028_vf3_u003b_i1_u003b((&param_84), (&param_85));
                                let _e563 = fog;
                                fog = (_e563 + (_e558 * (1f - _e560)));
                            }
                            let _e565 = n_2;
                            indexable_1 = array<f32, 5>(0.2369269f, 0.4786287f, 0.5688889f, 0.4786287f, 0.2369269f);
                            let _e567 = indexable_1[_e565];
                            let _e568 = light;
                            let _e570 = fog;
                            let _e572 = (*eye_2);
                            param_86 = _e572;
                            let _e573 = (*ray_5);
                            param_87 = _e573;
                            let _e574 = t_4;
                            param_88 = _e574;
                            let _e575 = fogDepth_u0028_vf3_u003b_vf3_u003b_f1_u003b((&param_86), (&param_87), (&param_88));
                            let _e577 = (*thinner);
                            let _e578 = t_4;
                            let _e583 = g_2;
                            param_89 = _e583;
                            let _e584 = cosine_1;
                            param_90 = _e584;
                            let _e585 = phase_u0028_f1_u003b_f1_u003b((&param_89), (&param_90));
                            let _e587 = total;
                            total = (_e587 + ((((_e567 * _e568) * _e570) * exp((-(_e575) - (_e577 * _e578)))) * _e585));
                            continue;
                        } else {
                            break;
                        }
                        continuing {
                            let _e589 = n_2;
                            n_2 = (_e589 + 1i);
                        }
                    }
                    let _e591 = intensity_1;
                    let _e594 = settings_1[2u];
                    let _e596 = total;
                    let _e599 = b_2;
                    let _e600 = a_5;
                    let _e603 = sum_2;
                    sum_2 = (_e603 + ((((_e591.xyz * _e594) * _e596) * 0.5f) * (_e599 - _e600)));
                    continue;
                } else {
                    break;
                }
                continuing {
                    let _e605 = k_2;
                    k_2 = (_e605 + 1i);
                }
            }
            continue;
        } else {
            break;
        }
        continuing {
            let _e607 = slice_1;
            slice_1 = (_e607 + 1i);
        }
    }
    let _e612 = unnamed_1.fogData[4i][1u];
    let _e615 = unnamed_1.fogData[2i];
    let _e618 = sum_2;
    return ((_e615.xyz * _e612) * _e618);
}

fn march_u0028_vf3_u003b_vf3_u003b_vf3_u003b_f1_u003b_f1_u003b_vi2_u003b_vf3_u003b_f1_u003b(eye_3: ptr<function, vec3<f32>>, ray_6: ptr<function, vec3<f32>>, l_3: ptr<function, vec3<f32>>, limit_2: ptr<function, f32>, offset: ptr<function, f32>, tile_4: ptr<function, vec2<i32>>, scattered: ptr<function, vec3<f32>>, transmittance: ptr<function, f32>) {
    var time_4: f32;
    var g_3: f32;
    var steps: i32;
    var dt: f32;
    var volumes: i32;
    var clouds_2: bool;
    var sunPhase: f32;
    var local_10: f32;
    var param_91: f32;
    var param_92: f32;
    var sunlit: bool;
    var rainHaze_1: f32;
    var snowHaze_1: f32;
    var lamps: bool;
    var direct: bool;
    var covered_2: bool;
    var haze: f32;
    var param_93: vec3<f32>;
    var param_94: vec3<f32>;
    var param_95: f32;
    var param_96: vec3<f32>;
    var param_97: vec3<f32>;
    var param_98: f32;
    var param_99: vec2<i32>;
    var param_100: f32;
    var param_101: f32;
    var param_102: f32;
    var k_3: i32;
    var t_5: f32;
    var p_12: vec3<f32>;
    var fog_1: f32;
    var param_103: vec3<f32>;
    var param_104: i32;
    var param_105: vec3<f32>;
    var param_106: i32;
    var extinction: f32;
    var albedo: vec3<f32>;
    var v: i32;
    var sphere: vec4<f32>;
    var material: vec4<f32>;
    var local_11: vec3<f32>;
    var r2_2: f32;
    var w: vec3<f32>;
    var billow: f32;
    var param_107: vec2<f32>;
    var param_108: vec2<f32>;
    var density: f32;
    var sun_1: f32;
    var local_12: f32;
    var param_109: vec3<f32>;
    var param_110: vec3<f32>;
    var param_111: vec3<f32>;
    var param_112: f32;
    var param_113: vec4<f32>;
    var param_114: vec4<f32>;
    var light_1: vec3<f32>;
    var param_115: vec3<f32>;
    var param_116: f32;
    var param_117: vec2<i32>;
    var param_118: vec3<f32>;
    var param_119: f32;
    var fade: f32;
    var haze_1: f32;
    var local_13: f32;
    var param_120: vec3<f32>;
    var param_121: vec3<f32>;
    var param_122: f32;
    var param_123: vec3<f32>;
    var param_124: vec3<f32>;
    var param_125: f32;
    var param_126: vec2<i32>;
    var param_127: f32;
    var param_128: f32;
    var param_129: f32;
    var phi_2534_: bool;
    var phi_2566_: bool;
    var phi_2584_: bool;
    var phi_2609_: bool;
    var phi_2610_: bool;
    var phi_2796_: bool;

    let _e231 = unnamed_1.fogData[0i][3u];
    time_4 = _e231;
    let _e235 = unnamed_1.fogData[3i][2u];
    g_3 = _e235;
    let _e239 = unnamed_1.fogData[4i][2u];
    steps = max(i32(_e239), 1i);
    let _e242 = (*limit_2);
    let _e243 = steps;
    dt = (_e242 / f32(_e243));
    let _e249 = unnamed_1.fogData[5i][3u];
    volumes = i32(_e249);
    let _e254 = unnamed_1.fogData[6i][1u];
    let _e255 = (_e254 > 0f);
    phi_2534_ = _e255;
    if _e255 {
        let _e259 = unnamed_1.fogData[7i][3u];
        phi_2534_ = (_e259 > 0f);
    }
    let _e262 = phi_2534_;
    clouds_2 = _e262;
    let _e263 = (*l_3);
    let _e264 = (*l_3);
    if (dot(_e263, _e264) > 0f) {
        let _e270 = unnamed_1.fogData[4i][0u];
        local_10 = _e270;
    } else {
        local_10 = 0f;
    }
    let _e271 = local_10;
    let _e273 = (*ray_6);
    let _e274 = (*l_3);
    let _e276 = g_3;
    param_91 = _e276;
    param_92 = dot(_e273, _e274);
    let _e277 = phase_u0028_f1_u003b_f1_u003b((&param_91), (&param_92));
    sunPhase = ((3.1415927f * _e271) * _e277);
    let _e279 = sunPhase;
    let _e280 = (_e279 > 0f);
    phi_2566_ = _e280;
    if _e280 {
        let _e283 = unnamed_1.fogData[32i];
        phi_2566_ = any((_e283.xyz > vec3<f32>(0f, 0f, 0f)));
    }
    let _e288 = phi_2566_;
    sunlit = _e288;
    let _e292 = unnamed.weatherData[0i][3u];
    rainHaze_1 = (0.012f * _e292);
    let _e297 = unnamed.weatherData[2i][2u];
    snowHaze_1 = (0.03f * _e297);
    let _e302 = unnamed_1.fogData[4i][1u];
    let _e303 = (_e302 > 0f);
    phi_2584_ = _e303;
    if _e303 {
        let _e307 = unnamed.localLights[0i][0u];
        phi_2584_ = (_e307 > 0.5f);
    }
    let _e310 = phi_2584_;
    lamps = _e310;
    let _e311 = lamps;
    let _e312 = volumes;
    direct = (_e311 && (_e312 == 0i));
    let _e315 = rainHaze_1;
    let _e316 = snowHaze_1;
    let _e318 = ((_e315 + _e316) > 0f);
    phi_2610_ = _e318;
    if _e318 {
        let _e322 = unnamed.weatherData[1i][3u];
        let _e323 = (_e322 > 0f);
        phi_2609_ = _e323;
        if !(_e323) {
            let _e328 = unnamed.rainMap[2i][2u];
            let _e332 = unnamed.rainMap[2i][3u];
            phi_2609_ = ((_e328 + _e332) > 0.5f);
        }
        let _e336 = phi_2609_;
        phi_2610_ = _e336;
    }
    let _e338 = phi_2610_;
    covered_2 = _e338;
    let _e339 = sunlit;
    let _e341 = volumes;
    let _e344 = covered_2;
    if ((!(_e339) && (_e341 == 0i)) && !(_e344)) {
        let _e347 = rainHaze_1;
        let _e348 = snowHaze_1;
        haze = (_e347 + _e348);
        let _e350 = (*eye_3);
        param_93 = _e350;
        let _e351 = (*ray_6);
        param_94 = _e351;
        let _e352 = (*limit_2);
        param_95 = _e352;
        let _e353 = fogDepth_u0028_vf3_u003b_vf3_u003b_f1_u003b((&param_93), (&param_94), (&param_95));
        let _e355 = haze;
        let _e356 = (*limit_2);
        (*transmittance) = exp((-(_e353) - (_e355 * _e356)));
        let _e362 = unnamed_1.fogData[2i];
        let _e366 = unnamed_1.fogData[5i];
        let _e369 = (*transmittance);
        (*scattered) = ((_e362.xyz * _e366.xyz) * (1f - _e369));
        let _e372 = direct;
        if _e372 {
            let _e373 = (*eye_3);
            param_96 = _e373;
            let _e374 = (*ray_6);
            param_97 = _e374;
            let _e375 = (*limit_2);
            param_98 = _e375;
            let _e376 = (*tile_4);
            param_99 = _e376;
            let _e377 = rainHaze_1;
            param_100 = _e377;
            let _e378 = snowHaze_1;
            param_101 = _e378;
            let _e379 = haze;
            param_102 = _e379;
            let _e380 = lampGlow_u0028_vf3_u003b_vf3_u003b_f1_u003b_vi2_u003b_f1_u003b_f1_u003b_f1_u003b((&param_96), (&param_97), (&param_98), (&param_99), (&param_100), (&param_101), (&param_102));
            let _e381 = (*scattered);
            (*scattered) = (_e381 + _e380);
        }
        return;
    }
    (*scattered) = vec3<f32>(0f, 0f, 0f);
    (*transmittance) = 1f;
    k_3 = 0i;
    loop {
        let _e383 = k_3;
        if (_e383 < 256i) {
            let _e385 = k_3;
            let _e386 = steps;
            if (_e385 >= _e386) {
                break;
            }
            let _e388 = k_3;
            let _e390 = (*offset);
            let _e392 = dt;
            t_5 = ((f32(_e388) + _e390) * _e392);
            let _e394 = (*eye_3);
            let _e395 = (*ray_6);
            let _e396 = t_5;
            p_12 = (_e394 + (_e395 * _e396));
            let _e402 = unnamed_1.fogData[2i][3u];
            let _e406 = unnamed_1.fogData[3i][1u];
            let _e409 = p_12[1u];
            let _e413 = unnamed_1.fogData[3i][0u];
            fog_1 = (_e402 * exp((-(_e406) * max((_e409 - _e413), 0f))));
            let _e419 = rainHaze_1;
            if (_e419 > 0f) {
                let _e421 = rainHaze_1;
                let _e422 = p_12;
                param_103 = _e422;
                param_104 = 0i;
                let _e423 = airCover_u0028_vf3_u003b_i1_u003b((&param_103), (&param_104));
                let _e426 = fog_1;
                fog_1 = (_e426 + (_e421 * (1f - _e423)));
            }
            let _e428 = snowHaze_1;
            if (_e428 > 0f) {
                let _e430 = snowHaze_1;
                let _e431 = p_12;
                param_105 = _e431;
                param_106 = 1i;
                let _e432 = airCover_u0028_vf3_u003b_i1_u003b((&param_105), (&param_106));
                let _e435 = fog_1;
                fog_1 = (_e435 + (_e430 * (1f - _e432)));
            }
            let _e437 = fog_1;
            extinction = _e437;
            let _e440 = unnamed_1.fogData[2i];
            let _e442 = fog_1;
            albedo = (_e440.xyz * _e442);
            v = 0i;
            loop {
                let _e444 = v;
                if (_e444 < 8i) {
                    let _e446 = v;
                    let _e447 = volumes;
                    if (_e446 >= _e447) {
                        break;
                    }
                    let _e449 = v;
                    let _e455 = unnamed_1.fogData[((8i + (3i * _e449)) + 0i)];
                    sphere = _e455;
                    let _e456 = v;
                    let _e462 = unnamed_1.fogData[((8i + (3i * _e456)) + 1i)];
                    material = _e462;
                    let _e463 = p_12;
                    let _e464 = sphere;
                    local_11 = (_e463 - _e464.xyz);
                    let _e467 = local_11;
                    let _e468 = local_11;
                    let _e471 = sphere[3u];
                    let _e473 = sphere[3u];
                    r2_2 = (dot(_e467, _e468) / (_e471 * _e473));
                    let _e476 = r2_2;
                    let _e477 = (_e476 >= 1f);
                    phi_2796_ = _e477;
                    if !(_e477) {
                        let _e480 = material[3u];
                        phi_2796_ = (_e480 <= 0f);
                    }
                    let _e483 = phi_2796_;
                    if _e483 {
                        continue;
                    }
                    let _e484 = local_11;
                    let _e485 = v;
                    let _e491 = unnamed_1.fogData[((8i + (3i * _e485)) + 2i)];
                    let _e493 = time_4;
                    let _e497 = sphere[3u];
                    w = ((_e484 - (_e491.xyz * _e493)) * (3f / _e497));
                    let _e500 = w;
                    param_107 = (_e500.xz + vec2(1.7f));
                    let _e504 = noise2_u0028_vf2_u003b((&param_107));
                    let _e505 = w;
                    param_108 = ((_e505.xy * 1.3f) + vec2(4.1f));
                    let _e510 = noise2_u0028_vf2_u003b((&param_108));
                    billow = (0.5f * (_e504 + _e510));
                    let _e514 = material[3u];
                    let _e515 = r2_2;
                    let _e518 = r2_2;
                    let _e521 = billow;
                    density = (((_e514 * (1f - _e515)) * (1f - _e518)) * (0.3f + (1.4f * _e521)));
                    let _e525 = density;
                    let _e526 = extinction;
                    extinction = (_e526 + _e525);
                    let _e528 = material;
                    let _e530 = density;
                    let _e532 = albedo;
                    albedo = (_e532 + (_e528.xyz * _e530));
                    continue;
                } else {
                    break;
                }
                continuing {
                    let _e534 = v;
                    v = (_e534 + 1i);
                }
            }
            let _e536 = extinction;
            if (_e536 <= 0.0000001f) {
                continue;
            }
            let _e538 = sunlit;
            if _e538 {
                let _e539 = p_12;
                param_109 = _e539;
                let _e540 = sunShadow_u0028_vf3_u003b((&param_109));
                local_12 = _e540;
            } else {
                local_12 = 0f;
            }
            let _e541 = local_12;
            sun_1 = _e541;
            let _e542 = clouds_2;
            let _e543 = sun_1;
            if (_e542 && (_e543 > 0f)) {
                let _e546 = p_12;
                param_110 = _e546;
                let _e547 = (*l_3);
                param_111 = _e547;
                let _e548 = time_4;
                param_112 = _e548;
                let _e551 = unnamed_1.fogData[6i];
                param_113 = _e551;
                let _e554 = unnamed_1.fogData[7i];
                param_114 = _e554;
                let _e555 = cloudShadow_u0028_vf3_u003b_vf3_u003b_f1_u003b_vf4_u003b_vf4_u003b((&param_110), (&param_111), (&param_112), (&param_113), (&param_114));
                let _e556 = sun_1;
                sun_1 = (_e556 * _e555);
            }
            let _e558 = sunPhase;
            let _e559 = sun_1;
            let _e563 = unnamed_1.fogData[32i];
            let _e568 = unnamed_1.fogData[5i];
            light_1 = ((_e563.xyz * (_e558 * _e559)) + _e568.xyz);
            let _e571 = lamps;
            let _e572 = direct;
            if (_e571 && !(_e572)) {
                let _e578 = unnamed_1.fogData[4i][1u];
                let _e579 = p_12;
                param_115 = _e579;
                let _e580 = t_5;
                param_116 = _e580;
                let _e581 = (*tile_4);
                param_117 = _e581;
                let _e582 = (*ray_6);
                param_118 = _e582;
                let _e583 = g_3;
                param_119 = _e583;
                let _e584 = localScatter_u0028_vf3_u003b_f1_u003b_vi2_u003b_vf3_u003b_f1_u003b((&param_115), (&param_116), (&param_117), (&param_118), (&param_119));
                let _e586 = light_1;
                light_1 = (_e586 + (_e584 * _e578));
            }
            let _e588 = extinction;
            let _e590 = dt;
            fade = exp((-(_e588) * _e590));
            let _e593 = (*transmittance);
            let _e594 = albedo;
            let _e596 = light_1;
            let _e598 = fade;
            let _e601 = extinction;
            let _e604 = (*scattered);
            (*scattered) = (_e604 + ((((_e594 * _e593) * _e596) * (1f - _e598)) / vec3(_e601)));
            let _e606 = fade;
            let _e607 = (*transmittance);
            (*transmittance) = (_e607 * _e606);
            continue;
        } else {
            break;
        }
        continuing {
            let _e609 = k_3;
            k_3 = (_e609 + 1i);
        }
    }
    let _e611 = direct;
    if _e611 {
        let _e612 = rainHaze_1;
        let _e613 = snowHaze_1;
        if ((_e612 + _e613) <= 0f) {
            local_13 = 0f;
        } else {
            let _e616 = (*transmittance);
            let _e620 = (*eye_3);
            param_120 = _e620;
            let _e621 = (*ray_6);
            param_121 = _e621;
            let _e622 = (*limit_2);
            param_122 = _e622;
            let _e623 = fogDepth_u0028_vf3_u003b_vf3_u003b_f1_u003b((&param_120), (&param_121), (&param_122));
            let _e626 = (*limit_2);
            local_13 = (max((-(log(max(_e616, 0.00000000000000000001f))) - _e623), 0f) / _e626);
        }
        let _e628 = local_13;
        haze_1 = _e628;
        let _e629 = (*eye_3);
        param_123 = _e629;
        let _e630 = (*ray_6);
        param_124 = _e630;
        let _e631 = (*limit_2);
        param_125 = _e631;
        let _e632 = (*tile_4);
        param_126 = _e632;
        let _e633 = rainHaze_1;
        param_127 = _e633;
        let _e634 = snowHaze_1;
        param_128 = _e634;
        let _e635 = haze_1;
        param_129 = _e635;
        let _e636 = lampGlow_u0028_vf3_u003b_vf3_u003b_f1_u003b_vi2_u003b_f1_u003b_f1_u003b_f1_u003b((&param_123), (&param_124), (&param_125), (&param_126), (&param_127), (&param_128), (&param_129));
        let _e637 = (*scattered);
        (*scattered) = (_e637 + _e636);
    }
    return;
}

fn densest_u0028_vf3_u003b_vf3_u003b_f1_u003b_f1_u003b(eye_4: ptr<function, vec3<f32>>, ray_7: ptr<function, vec3<f32>>, near: ptr<function, f32>, far: ptr<function, f32>) -> f32 {
    var low: f32;
    var sum_3: f32;
    var volumes_1: i32;
    var v_1: i32;
    var sphere_1: vec4<f32>;
    var local_14: vec3<f32>;
    var middle_1: f32;
    var r2_3: f32;
    var inside_2: f32;
    var reach_1: f32;
    var depth_2: f32;
    var phi_3174_: bool;

    let _e162 = (*eye_4)[1u];
    let _e164 = (*ray_7)[1u];
    let _e165 = (*near);
    let _e169 = (*eye_4)[1u];
    let _e171 = (*ray_7)[1u];
    let _e172 = (*far);
    low = min((_e162 + (_e164 * _e165)), (_e169 + (_e171 * _e172)));
    let _e179 = unnamed_1.fogData[2i][3u];
    let _e183 = unnamed_1.fogData[3i][1u];
    let _e185 = low;
    let _e189 = unnamed_1.fogData[3i][0u];
    let _e198 = unnamed.weatherData[0i][3u];
    let _e204 = unnamed.weatherData[2i][2u];
    sum_3 = (((_e179 * exp((-(_e183) * max((_e185 - _e189), 0f)))) + (0.012f * _e198)) + (0.03f * _e204));
    let _e210 = unnamed_1.fogData[5i][3u];
    volumes_1 = i32(_e210);
    v_1 = 0i;
    loop {
        let _e212 = v_1;
        if (_e212 < 8i) {
            let _e214 = v_1;
            let _e215 = volumes_1;
            if (_e214 >= _e215) {
                break;
            }
            let _e217 = v_1;
            let _e223 = unnamed_1.fogData[((8i + (3i * _e217)) + 0i)];
            sphere_1 = _e223;
            let _e224 = sphere_1;
            let _e226 = (*eye_4);
            local_14 = (_e224.xyz - _e226);
            let _e228 = local_14;
            let _e229 = (*ray_7);
            middle_1 = dot(_e228, _e229);
            let _e232 = sphere_1[3u];
            let _e234 = sphere_1[3u];
            r2_3 = (_e232 * _e234);
            let _e236 = r2_3;
            let _e237 = local_14;
            let _e238 = local_14;
            let _e240 = middle_1;
            let _e241 = middle_1;
            inside_2 = (_e236 - (dot(_e237, _e238) - (_e240 * _e241)));
            let _e245 = inside_2;
            if (_e245 <= 0f) {
                continue;
            }
            let _e247 = inside_2;
            reach_1 = sqrt(_e247);
            let _e249 = inside_2;
            let _e250 = r2_3;
            depth_2 = (_e249 / _e250);
            let _e252 = middle_1;
            let _e253 = reach_1;
            let _e255 = (*far);
            let _e256 = ((_e252 - _e253) < _e255);
            phi_3174_ = _e256;
            if _e256 {
                let _e257 = middle_1;
                let _e258 = reach_1;
                let _e260 = (*near);
                phi_3174_ = ((_e257 + _e258) > _e260);
            }
            let _e263 = phi_3174_;
            if _e263 {
                let _e264 = depth_2;
                let _e266 = depth_2;
                let _e268 = v_1;
                let _e275 = unnamed_1.fogData[((8i + (3i * _e268)) + 1i)][3u];
                let _e277 = sum_3;
                sum_3 = (_e277 + (((1.7f * _e264) * _e266) * _e275));
            }
            continue;
        } else {
            break;
        }
        continuing {
            let _e279 = v_1;
            v_1 = (_e279 + 1i);
        }
    }
    let _e281 = sum_3;
    return _e281;
}

fn ndcAt_u0028_vf2_u003b_vi2_u003b(position: ptr<function, vec2<f32>>, size: ptr<function, vec2<i32>>) -> vec2<f32> {
    var ndc: vec2<f32>;

    let _e149 = (*position);
    let _e150 = (*size);
    ndc = (((_e149 / vec2<f32>(_e150)) * 2f) - vec2(1f));
    let _e157 = ndc[1u];
    ndc[1u] = -(_e157);
    let _e160 = ndc;
    return _e160;
}

fn marchedLength_u0028_vi2_u003b_vi2_u003b(texel_1: ptr<function, vec2<i32>>, size_1: ptr<function, vec2<i32>>) -> f32 {
    var hit: vec4<f32>;
    var param_130: vec2<f32>;
    var param_131: vec2<i32>;
    var dist_1: f32;
    var local_15: f32;

    let _e155 = unnamed_1.fogMatrices[0i];
    let _e156 = (*texel_1);
    param_130 = (vec2<f32>(_e156) + vec2(0.5f));
    let _e160 = (*size_1);
    param_131 = _e160;
    let _e161 = ndcAt_u0028_vf2_u003b_vi2_u003b((&param_130), (&param_131));
    let _e162 = (*texel_1);
    let _e163 = textureLoad(sceneDepthTexture, _e162, 0i);
    hit = (_e155 * vec4<f32>(_e161.x, _e161.y, _e163.x, 1f));
    let _e169 = hit;
    let _e172 = hit[3u];
    let _e177 = unnamed_1.fogData[0i];
    dist_1 = length(((_e169.xyz / vec3(_e172)) - _e177.xyz));
    let _e181 = dist_1;
    if (_e181 < 1000000000000000000000000000000f) {
        let _e183 = dist_1;
        let _e187 = unnamed_1.fogData[3i][3u];
        local_15 = min(_e183, _e187);
    } else {
        local_15 = 0f;
    }
    let _e189 = local_15;
    return _e189;
}

fn blendMarched_u0028_vi2_u003b_vi2_u003b_vf3_u003b_vf3_u003b_f1_u003b_vf4_u003b(texel_2: ptr<function, vec2<i32>>, size_2: ptr<function, vec2<i32>>, eye_5: ptr<function, vec3<f32>>, ray_8: ptr<function, vec3<f32>>, limit_3: ptr<function, f32>, fog_2: ptr<function, vec4<f32>>) -> bool {
    var last: vec2<i32>;
    var first_4: vec2<i32>;
    var f_2: vec2<f32>;
    var weights: vec4<f32>;
    var across_1: vec2<i32>;
    var right: vec2<i32>;
    var below: vec2<i32>;
    var ends: vec4<f32>;
    var param_132: vec2<i32>;
    var param_133: vec2<i32>;
    var param_134: vec2<i32>;
    var param_135: vec2<i32>;
    var param_136: vec2<i32>;
    var param_137: vec2<i32>;
    var param_138: vec2<i32>;
    var param_139: vec2<i32>;
    var near_1: f32;
    var far_1: f32;
    var density_1: f32;
    var param_140: vec3<f32>;
    var param_141: vec3<f32>;
    var param_142: f32;
    var param_143: f32;
    var sum_4: f32;
    var phi_3349_: bool;

    let _e176 = (*size_2);
    last = ((_e176 - vec2(1i)) >> vec2<u32>(vec2(1i)));
    let _e182 = (*texel_2);
    first_4 = ((_e182 - vec2(1i)) >> vec2<u32>(vec2(1i)));
    let _e188 = (*texel_2);
    f_2 = (vec2(0.75f) - (vec2<f32>((_e188 & vec2(1i))) * 0.5f));
    let _e196 = f_2[0u];
    let _e199 = f_2[1u];
    let _e203 = f_2[0u];
    let _e205 = f_2[1u];
    let _e209 = f_2[0u];
    let _e212 = f_2[1u];
    let _e215 = f_2[0u];
    let _e217 = f_2[1u];
    weights = vec4<f32>(((1f - _e196) * (1f - _e199)), (_e203 * (1f - _e205)), ((1f - _e209) * _e212), (_e215 * _e217));
    let _e220 = first_4;
    let _e223 = last;
    across_1 = min((_e220 + vec2(1i)), _e223);
    let _e225 = first_4;
    first_4 = max(_e225, vec2<i32>(0i, 0i));
    let _e228 = across_1[0u];
    let _e230 = first_4[1u];
    right = vec2<i32>(_e228, _e230);
    let _e233 = first_4[0u];
    let _e235 = across_1[1u];
    below = vec2<i32>(_e233, _e235);
    let _e237 = first_4;
    param_132 = (vec2(2i) * _e237);
    let _e240 = (*size_2);
    param_133 = _e240;
    let _e241 = marchedLength_u0028_vi2_u003b_vi2_u003b((&param_132), (&param_133));
    let _e242 = right;
    param_134 = (vec2(2i) * _e242);
    let _e245 = (*size_2);
    param_135 = _e245;
    let _e246 = marchedLength_u0028_vi2_u003b_vi2_u003b((&param_134), (&param_135));
    let _e247 = below;
    param_136 = (vec2(2i) * _e247);
    let _e250 = (*size_2);
    param_137 = _e250;
    let _e251 = marchedLength_u0028_vi2_u003b_vi2_u003b((&param_136), (&param_137));
    let _e252 = across_1;
    param_138 = (vec2(2i) * _e252);
    let _e255 = (*size_2);
    param_139 = _e255;
    let _e256 = marchedLength_u0028_vi2_u003b_vi2_u003b((&param_138), (&param_139));
    ends = vec4<f32>(_e241, _e246, _e251, _e256);
    let _e258 = (*limit_3);
    let _e260 = ends[0u];
    let _e262 = ends[1u];
    let _e265 = ends[2u];
    let _e267 = ends[3u];
    near_1 = min(_e258, min(min(_e260, _e262), min(_e265, _e267)));
    let _e271 = (*limit_3);
    let _e273 = ends[0u];
    let _e275 = ends[1u];
    let _e278 = ends[2u];
    let _e280 = ends[3u];
    far_1 = max(_e271, max(max(_e273, _e275), max(_e278, _e280)));
    let _e284 = (*eye_5);
    param_140 = _e284;
    let _e285 = (*ray_8);
    param_141 = _e285;
    let _e286 = near_1;
    param_142 = _e286;
    let _e287 = far_1;
    param_143 = _e287;
    let _e288 = densest_u0028_vf3_u003b_vf3_u003b_f1_u003b_f1_u003b((&param_140), (&param_141), (&param_142), (&param_143));
    density_1 = _e288;
    let _e289 = far_1;
    let _e290 = near_1;
    let _e292 = density_1;
    let _e294 = (((_e289 - _e290) * _e292) > 0.25f);
    phi_3349_ = _e294;
    if !(_e294) {
        let _e296 = weights;
        let _e297 = ends;
        let _e299 = (*limit_3);
        let _e302 = density_1;
        phi_3349_ = ((abs((dot(_e296, _e297) - _e299)) * _e302) > 0.02f);
    }
    let _e306 = phi_3349_;
    if _e306 {
        let _e307 = ends;
        let _e308 = (*limit_3);
        let _e312 = density_1;
        let _e316 = weights;
        weights = (_e316 * select(vec4<f32>(0f, 0f, 0f, 0f), vec4<f32>(1f, 1f, 1f, 1f), ((abs((_e307 - vec4(_e308))) * _e312) <= vec4<f32>(0.02f, 0.02f, 0.02f, 0.02f))));
    }
    let _e318 = weights;
    sum_4 = dot(_e318, vec4<f32>(1f, 1f, 1f, 1f));
    let _e320 = sum_4;
    if (_e320 <= 0f) {
        return false;
    }
    let _e323 = weights[0u];
    let _e324 = first_4;
    let _e325 = textureLoad(marchedTexture, _e324, 0i);
    let _e328 = weights[1u];
    let _e329 = right;
    let _e330 = textureLoad(marchedTexture, _e329, 0i);
    let _e334 = weights[2u];
    let _e335 = below;
    let _e336 = textureLoad(marchedTexture, _e335, 0i);
    let _e340 = weights[3u];
    let _e341 = across_1;
    let _e342 = textureLoad(marchedTexture, _e341, 0i);
    let _e345 = sum_4;
    (*fog_2) = (((((_e325 * _e323) + (_e330 * _e328)) + (_e336 * _e334)) + (_e342 * _e340)) / vec4(_e345));
    return true;
}

fn dither_u0028_vf2_u003b(p_13: ptr<function, vec2<f32>>) -> f32 {
    let _e147 = (*p_13);
    return fract((52.982918f * fract(dot(_e147, vec2<f32>(0.06711056f, 0.00583715f)))));
}

fn unitOr_u0028_vf3_u003b_vf3_u003b(v_2: ptr<function, vec3<f32>>, fallback: ptr<function, vec3<f32>>) -> vec3<f32> {
    var length2_: f32;
    var local_16: vec3<f32>;

    let _e150 = (*v_2);
    let _e151 = (*v_2);
    length2_ = dot(_e150, _e151);
    let _e153 = length2_;
    if (_e153 > 0.00000000000000000001f) {
        let _e155 = (*v_2);
        let _e156 = length2_;
        local_16 = (_e155 * inverseSqrt(_e156));
    } else {
        let _e159 = (*fallback);
        local_16 = _e159;
    }
    let _e160 = local_16;
    return _e160;
}

fn main_1() {
    var size_3: vec2<i32>;
    var texel_3: vec2<i32>;
    var local_17: vec2<i32>;
    var position_1: vec2<f32>;
    var local_18: vec2<f32>;
    var ndc_1: vec2<f32>;
    var param_144: vec2<f32>;
    var param_145: vec2<i32>;
    var d_1: f32;
    var sky_1: bool;
    var hit_1: vec4<f32>;
    var eye_6: vec3<f32>;
    var l_4: vec3<f32>;
    var param_146: vec3<f32>;
    var param_147: vec3<f32>;
    var sunScale: f32;
    var local_19: f32;
    var path: vec3<f32>;
    var dist_2: f32;
    var ray_9: vec3<f32>;
    var time_5: f32;
    var limit_4: f32;
    var steps_1: i32;
    var rows: vec2<f32>;
    var local_20: i32;
    var offset_1: f32;
    var param_148: vec2<f32>;
    var grid_2: vec4<f32>;
    var tile_5: vec2<i32>;
    var clouds_3: bool;
    var blended: vec4<f32>;
    var param_149: vec2<i32>;
    var param_150: vec2<i32>;
    var param_151: vec3<f32>;
    var param_152: vec3<f32>;
    var param_153: f32;
    var param_154: vec4<f32>;
    var scattered_1: vec3<f32>;
    var transmittance_1: f32;
    var param_155: vec3<f32>;
    var param_156: vec3<f32>;
    var param_157: vec3<f32>;
    var param_158: f32;
    var param_159: f32;
    var param_160: vec2<i32>;
    var param_161: vec3<f32>;
    var param_162: f32;
    var clearing_1: f32;
    var lo_2: f32;
    var hi_2: f32;
    var start_1: f32;
    var end: f32;
    var horizon: f32;
    var cloudSteps: i32;
    var ct: f32;
    var cloudPhase: f32;
    var param_163: f32;
    var param_164: f32;
    var cloudLight: vec3<f32>;
    var cloudTransmittance: f32;
    var k_4: i32;
    var p_14: vec3<f32>;
    var h_3: f32;
    var cover_1: f32;
    var param_165: vec2<f32>;
    var param_166: f32;
    var param_167: vec4<f32>;
    var param_168: vec4<f32>;
    var density_2: f32;
    var param_169: f32;
    var above_1: f32;
    var sunlit_1: f32;
    var light_2: vec3<f32>;
    var s: f32;
    var glow_1: vec3<f32>;
    var pixelAngle_1: f32;
    var flakes: vec4<f32>;
    var param_170: vec3<f32>;
    var param_171: vec3<f32>;
    var param_172: f32;
    var param_173: f32;
    var param_174: vec3<f32>;
    var param_175: vec2<i32>;
    var param_176: bool;
    var param_177: f32;
    var param_178: f32;
    var param_179: f32;
    var param_180: vec3<f32>;
    var radiance: vec3<f32>;
    var coverage: f32;
    var display: vec3<f32>;
    var local_21: vec3<f32>;
    var param_181: vec3<f32>;
    var added: vec3<f32>;
    var param_182: vec3<f32>;
    var veil: f32;
    var phi_3537_: bool;
    var phi_3622_: bool;
    var phi_3643_: bool;
    var phi_3697_: bool;

    let _e242 = textureDimensions(sceneDepthTexture, 0i);
    size_3 = vec2<i32>(_e242);
    let _e247 = unnamed_1.fogData[32i][3u];
    if (i32(_e247) == 1i) {
        let _e250 = gl_FragCoord_1;
        local_17 = (vec2(2i) * vec2<i32>(_e250.xy));
    } else {
        let _e255 = gl_FragCoord_1;
        local_17 = vec2<i32>(_e255.xy);
    }
    let _e258 = local_17;
    let _e259 = size_3;
    texel_3 = min(_e258, (_e259 - vec2(1i)));
    let _e266 = unnamed_1.fogData[32i][3u];
    if (i32(_e266) == 1i) {
        let _e269 = texel_3;
        local_18 = (vec2<f32>(_e269) + vec2(1f));
    } else {
        let _e273 = gl_FragCoord_1;
        local_18 = _e273.xy;
    }
    let _e275 = local_18;
    position_1 = _e275;
    let _e276 = position_1;
    param_144 = _e276;
    let _e277 = size_3;
    param_145 = _e277;
    let _e278 = ndcAt_u0028_vf2_u003b_vi2_u003b((&param_144), (&param_145));
    ndc_1 = _e278;
    let _e279 = texel_3;
    let _e280 = textureLoad(sceneDepthTexture, _e279, 0i);
    d_1 = _e280.x;
    let _e282 = d_1;
    sky_1 = (_e282 >= 0.9999998f);
    let _e286 = unnamed_1.fogMatrices[0i];
    let _e287 = ndc_1;
    let _e288 = d_1;
    hit_1 = (_e286 * vec4<f32>(_e287.x, _e287.y, _e288, 1f));
    let _e295 = unnamed_1.fogData[0i];
    eye_6 = _e295.xyz;
    let _e299 = unnamed_1.fogData[1i];
    param_146 = _e299.xyz;
    param_147 = vec3<f32>(0f, 0f, 0f);
    let _e301 = unitOr_u0028_vf3_u003b_vf3_u003b((&param_146), (&param_147));
    l_4 = _e301;
    let _e302 = l_4;
    let _e303 = l_4;
    if (dot(_e302, _e303) > 0f) {
        let _e309 = unnamed_1.fogData[4i][0u];
        local_19 = _e309;
    } else {
        local_19 = 0f;
    }
    let _e310 = local_19;
    sunScale = _e310;
    let _e311 = hit_1;
    let _e314 = hit_1[3u];
    let _e317 = eye_6;
    path = ((_e311.xyz / vec3(_e314)) - _e317);
    let _e319 = path;
    dist_2 = length(_e319);
    let _e321 = dist_2;
    let _e323 = !((_e321 > 0.00001f));
    phi_3537_ = _e323;
    if !(_e323) {
        let _e325 = dist_2;
        phi_3537_ = !((_e325 < 1000000000000000000000000000000f));
    }
    let _e329 = phi_3537_;
    if _e329 {
        pixel = vec4<f32>(0f, 0f, 0f, 1f);
        return;
    }
    let _e330 = path;
    let _e331 = dist_2;
    ray_9 = (_e330 / vec3(_e331));
    let _e337 = unnamed_1.fogData[0i][3u];
    time_5 = _e337;
    let _e338 = dist_2;
    let _e342 = unnamed_1.fogData[3i][3u];
    limit_4 = min(_e338, _e342);
    let _e347 = unnamed_1.fogData[4i][2u];
    steps_1 = max(i32(_e347), 1i);
    let _e350 = gl_FragCoord_1;
    rows = _e350.xy;
    let _e355 = unnamed_1.fogData[32i][3u];
    if (i32(_e355) == 1i) {
        let _e359 = size_3[1u];
        local_20 = ((_e359 + 1i) / 2i);
    } else {
        let _e363 = size_3[1u];
        local_20 = _e363;
    }
    let _e364 = local_20;
    let _e367 = rows[1u];
    rows[1u] = (f32(_e364) - _e367);
    let _e370 = rows;
    param_148 = _e370;
    let _e371 = dither_u0028_vf2_u003b((&param_148));
    let _e375 = unnamed_1.fogData[32i][3u];
    offset_1 = fract((_e371 + fract(_e375)));
    let _e381 = unnamed.localLights[1i];
    grid_2 = _e381;
    let _e382 = ndc_1;
    let _e386 = grid_2;
    let _e390 = grid_2;
    tile_5 = vec2<i32>(clamp(floor((((_e382 * 0.5f) + vec2(0.5f)) * _e386.xy)), vec2<f32>(0f, 0f), max((_e390.xy - vec2(1f)), vec2<f32>(0f, 0f))));
    let _e400 = unnamed_1.fogData[6i][1u];
    let _e401 = (_e400 > 0f);
    phi_3622_ = _e401;
    if _e401 {
        let _e405 = unnamed_1.fogData[7i][3u];
        phi_3622_ = (_e405 > 0f);
    }
    let _e408 = phi_3622_;
    clouds_3 = _e408;
    blended = vec4<f32>(0f, 0f, 0f, 0f);
    let _e412 = unnamed_1.fogData[32i][3u];
    let _e414 = (i32(_e412) == 2i);
    phi_3643_ = _e414;
    if _e414 {
        let _e415 = texel_3;
        param_149 = _e415;
        let _e416 = size_3;
        param_150 = _e416;
        let _e417 = eye_6;
        param_151 = _e417;
        let _e418 = ray_9;
        param_152 = _e418;
        let _e419 = limit_4;
        param_153 = _e419;
        let _e420 = blendMarched_u0028_vi2_u003b_vi2_u003b_vf3_u003b_vf3_u003b_f1_u003b_vf4_u003b((&param_149), (&param_150), (&param_151), (&param_152), (&param_153), (&param_154));
        let _e421 = param_154;
        blended = _e421;
        phi_3643_ = _e420;
    }
    let _e423 = phi_3643_;
    if _e423 {
        let _e424 = blended;
        scattered_1 = _e424.xyz;
        let _e427 = blended[3u];
        transmittance_1 = _e427;
    } else {
        let _e428 = eye_6;
        param_155 = _e428;
        let _e429 = ray_9;
        param_156 = _e429;
        let _e430 = l_4;
        param_157 = _e430;
        let _e431 = limit_4;
        param_158 = _e431;
        let _e432 = offset_1;
        param_159 = _e432;
        let _e433 = tile_5;
        param_160 = _e433;
        march_u0028_vf3_u003b_vf3_u003b_vf3_u003b_f1_u003b_f1_u003b_vi2_u003b_vf3_u003b_f1_u003b((&param_155), (&param_156), (&param_157), (&param_158), (&param_159), (&param_160), (&param_161), (&param_162));
        let _e434 = param_161;
        scattered_1 = _e434;
        let _e435 = param_162;
        transmittance_1 = _e435;
    }
    let _e439 = unnamed_1.fogData[32i][3u];
    if (i32(_e439) == 1i) {
        let _e442 = scattered_1;
        let _e445 = clamp(_e442, vec3(0f), vec3(65504f));
        let _e446 = transmittance_1;
        pixel = vec4<f32>(_e445.x, _e445.y, _e445.z, _e446);
        return;
    }
    let _e451 = transmittance_1;
    clearing_1 = _e451;
    let _e452 = sky_1;
    let _e453 = clouds_3;
    let _e454 = (_e452 && _e453);
    phi_3697_ = _e454;
    if _e454 {
        let _e456 = ray_9[1u];
        phi_3697_ = (_e456 > 0.01f);
    }
    let _e459 = phi_3697_;
    if _e459 {
        let _e463 = unnamed_1.fogData[6i][0u];
        let _e465 = eye_6[1u];
        let _e468 = ray_9[1u];
        lo_2 = ((_e463 - _e465) / _e468);
        let _e473 = unnamed_1.fogData[6i][0u];
        let _e477 = unnamed_1.fogData[6i][1u];
        let _e480 = eye_6[1u];
        let _e483 = ray_9[1u];
        hi_2 = (((_e473 + _e477) - _e480) / _e483);
        let _e485 = lo_2;
        let _e486 = hi_2;
        start_1 = max(min(_e485, _e486), 0f);
        let _e489 = lo_2;
        let _e490 = hi_2;
        let _e492 = start_1;
        let _e496 = unnamed_1.fogData[6i][1u];
        let _e499 = ray_9[1u];
        end = min(max(_e489, _e490), (_e492 + ((4f * _e496) / max(_e499, 0.2f))));
        let _e505 = ray_9[1u];
        horizon = smoothstep(0.01f, 0.12f, _e505);
        let _e507 = end;
        let _e508 = start_1;
        let _e510 = horizon;
        if ((_e507 > _e508) && (_e510 > 0f)) {
            let _e513 = steps_1;
            cloudSteps = max((_e513 / 2i), 4i);
            let _e516 = end;
            let _e517 = start_1;
            let _e519 = cloudSteps;
            ct = ((_e516 - _e517) / f32(_e519));
            let _e522 = sunScale;
            let _e524 = ray_9;
            let _e525 = l_4;
            param_163 = 0.5f;
            param_164 = dot(_e524, _e525);
            let _e527 = phase_u0028_f1_u003b_f1_u003b((&param_163), (&param_164));
            cloudPhase = ((3.1415927f * _e522) * (0.12f + _e527));
            cloudLight = vec3<f32>(0f, 0f, 0f);
            cloudTransmittance = 1f;
            k_4 = 0i;
            loop {
                let _e530 = k_4;
                if (_e530 < 128i) {
                    let _e532 = k_4;
                    let _e533 = cloudSteps;
                    if (_e532 >= _e533) {
                        break;
                    }
                    let _e535 = eye_6;
                    let _e536 = ray_9;
                    let _e537 = start_1;
                    let _e538 = k_4;
                    let _e540 = offset_1;
                    let _e542 = ct;
                    p_14 = (_e535 + (_e536 * (_e537 + ((f32(_e538) + _e540) * _e542))));
                    let _e548 = p_14[1u];
                    let _e552 = unnamed_1.fogData[6i][0u];
                    let _e557 = unnamed_1.fogData[6i][1u];
                    h_3 = ((_e548 - _e552) / _e557);
                    let _e559 = p_14;
                    param_165 = _e559.xz;
                    let _e561 = time_5;
                    param_166 = _e561;
                    let _e564 = unnamed_1.fogData[6i];
                    param_167 = _e564;
                    let _e567 = unnamed_1.fogData[7i];
                    param_168 = _e567;
                    let _e568 = cloudCover_u0028_vf2_u003b_f1_u003b_vf4_u003b_vf4_u003b((&param_165), (&param_166), (&param_167), (&param_168));
                    cover_1 = _e568;
                    let _e569 = horizon;
                    let _e570 = cover_1;
                    let _e572 = h_3;
                    param_169 = _e572;
                    let _e573 = cloudProfile_u0028_f1_u003b((&param_169));
                    let _e578 = unnamed_1.fogData[6i][3u];
                    density_2 = (((_e569 * _e570) * _e573) * _e578);
                    let _e580 = density_2;
                    if (_e580 <= 0.0000001f) {
                        continue;
                    }
                    let _e582 = cover_1;
                    let _e586 = unnamed_1.fogData[6i][3u];
                    let _e591 = unnamed_1.fogData[6i][1u];
                    let _e593 = h_3;
                    let _e599 = l_4[1u];
                    above_1 = (((((_e582 * _e586) * _e591) * max((1f - _e593), 0f)) * 0.6f) / max(_e599, 0.05f));
                    let _e602 = above_1;
                    let _e605 = above_1;
                    let _e611 = l_4[1u];
                    sunlit_1 = (max(exp(-(_e602)), (0.3f * exp((-0.25f * _e605)))) * step(0f, _e611));
                    let _e614 = cloudPhase;
                    let _e615 = sunlit_1;
                    let _e619 = unnamed_1.fogData[32i];
                    let _e624 = unnamed_1.fogData[5i];
                    light_2 = ((_e619.xyz * (_e614 * _e615)) + (_e624.xyz * 3f));
                    let _e628 = density_2;
                    let _e630 = ct;
                    s = exp((-(_e628) * _e630));
                    let _e633 = cloudTransmittance;
                    let _e634 = light_2;
                    let _e636 = s;
                    let _e639 = cloudLight;
                    cloudLight = (_e639 + ((_e634 * _e633) * (1f - _e636)));
                    let _e641 = s;
                    let _e642 = cloudTransmittance;
                    cloudTransmittance = (_e642 * _e641);
                    continue;
                } else {
                    break;
                }
                continuing {
                    let _e644 = k_4;
                    k_4 = (_e644 + 1i);
                }
            }
            let _e646 = transmittance_1;
            let _e647 = cloudLight;
            let _e649 = scattered_1;
            scattered_1 = (_e649 + (_e647 * _e646));
            let _e651 = cloudTransmittance;
            let _e652 = transmittance_1;
            transmittance_1 = (_e652 * _e651);
        }
    }
    glow_1 = vec3<f32>(0f, 0f, 0f);
    let _e657 = unnamed.weatherData[21i][0u];
    let _e661 = unnamed.weatherData[21i][1u];
    if ((_e657 + _e661) > 0f) {
        let _e667 = unnamed_1.fogMatrices[0i][0];
        let _e672 = size_3[0u];
        let _e675 = hit_1[3u];
        let _e677 = dist_2;
        pixelAngle_1 = ((2f * length(_e667.xyz)) / (f32(_e672) * max((abs(_e675) * _e677), 0.00000000000000000001f)));
        let _e682 = eye_6;
        param_170 = _e682;
        let _e683 = ray_9;
        param_171 = _e683;
        let _e684 = dist_2;
        param_172 = _e684;
        let _e685 = time_5;
        param_173 = _e685;
        let _e686 = l_4;
        param_174 = _e686;
        let _e687 = tile_5;
        param_175 = _e687;
        let _e688 = clouds_3;
        param_176 = _e688;
        let _e689 = clearing_1;
        param_177 = _e689;
        let _e690 = limit_4;
        param_178 = _e690;
        let _e691 = pixelAngle_1;
        param_179 = _e691;
        let _e692 = precipitation_u0028_vf3_u003b_vf3_u003b_f1_u003b_f1_u003b_vf3_u003b_vi2_u003b_b1_u003b_f1_u003b_f1_u003b_f1_u003b_vf3_u003b((&param_170), (&param_171), (&param_172), (&param_173), (&param_174), (&param_175), (&param_176), (&param_177), (&param_178), (&param_179), (&param_180));
        let _e693 = param_180;
        glow_1 = _e693;
        flakes = _e692;
        let _e694 = scattered_1;
        let _e696 = flakes[3u];
        let _e699 = flakes;
        scattered_1 = ((_e694 * (1f - _e696)) + _e699.xyz);
        let _e703 = flakes[3u];
        let _e705 = transmittance_1;
        transmittance_1 = (_e705 * (1f - _e703));
        let _e710 = unnamed_1.fogData[1i][3u];
        let _e711 = glow_1;
        glow_1 = (_e711 * _e710);
    }
    let _e713 = scattered_1;
    let _e717 = unnamed_1.fogData[1i][3u];
    radiance = (_e713 * _e717);
    let _e722 = unnamed_1.fogData[4i][3u];
    if (_e722 > 0.5f) {
        let _e724 = radiance;
        let _e725 = glow_1;
        let _e729 = clamp((_e724 + _e725), vec3(0f), vec3(65504f));
        let _e730 = transmittance_1;
        pixel = vec4<f32>(_e729.x, _e729.y, _e729.z, _e730);
        return;
    }
    let _e735 = transmittance_1;
    coverage = (1f - _e735);
    let _e737 = coverage;
    if (_e737 > 0.00001f) {
        let _e739 = radiance;
        let _e740 = coverage;
        param_181 = (_e739 / vec3(_e740));
        let _e743 = linearToSrgb_u0028_vf3_u003b((&param_181));
        let _e744 = coverage;
        local_21 = (_e743 * _e744);
    } else {
        local_21 = vec3<f32>(0f, 0f, 0f);
    }
    let _e746 = local_21;
    display = _e746;
    let _e747 = display;
    let _e748 = offset_1;
    let _e751 = coverage;
    display = max((_e747 + vec3((((_e748 - 0.5f) / 255f) * _e751))), vec3(0f));
    let _e757 = glow_1;
    param_182 = _e757;
    let _e758 = linearToSrgb_u0028_vf3_u003b((&param_182));
    added = (_e758 * 0.5f);
    let _e761 = added[0u];
    let _e763 = added[1u];
    let _e765 = added[2u];
    veil = min(_e761, min(_e763, _e765));
    let _e768 = display;
    let _e769 = veil;
    let _e772 = added;
    let _e773 = ((_e768 * (1f - _e769)) + _e772);
    let _e774 = transmittance_1;
    let _e775 = veil;
    pixel = vec4<f32>(_e773.x, _e773.y, _e773.z, (_e774 * (1f - _e775)));
    return;
}

@fragment
fn main(@builtin(position) gl_FragCoord: vec4<f32>) -> @location(0) vec4<f32> {
    gl_FragCoord_1 = gl_FragCoord;
    main_1();
    let _e3 = pixel;
    return _e3;
}
