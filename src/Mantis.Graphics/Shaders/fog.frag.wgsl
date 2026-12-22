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
    fogData: array<vec4<f32>, 49>,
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
    let _e157 = (*c);
    (*c) = clamp(_e157, vec3(0f), vec3(1f));
    let _e161 = (*c);
    let _e166 = (*c);
    let _e168 = (*c);
    return select(((pow(_e161, vec3<f32>(0.41666666f, 0.41666666f, 0.41666666f)) * 1.055f) - vec3(0.055f)), (_e166 * 12.92f), (_e168 <= vec3<f32>(0.0031308f, 0.0031308f, 0.0031308f)));
}

fn hash21_u0028_vf2_u003b(p: ptr<function, vec2<f32>>) -> f32 {
    var a: vec3<f32>;

    let _e158 = (*p);
    a = fract((_e158.xyx * vec3<f32>(0.1031f, 0.103f, 0.0973f)));
    let _e162 = a;
    let _e163 = a;
    let _e168 = a;
    a = (_e168 + vec3(dot(_e162, (_e163.yzx + vec3(33.33f)))));
    let _e172 = a[0u];
    let _e174 = a[1u];
    let _e177 = a[2u];
    return fract(((_e172 + _e174) * _e177));
}

fn noise2_u0028_vf2_u003b(p_1: ptr<function, vec2<f32>>) -> f32 {
    var q: vec2<f32>;
    var f: vec2<f32>;
    var param: vec2<f32>;
    var param_1: vec2<f32>;
    var param_2: vec2<f32>;
    var param_3: vec2<f32>;

    let _e163 = (*p_1);
    q = floor(_e163);
    let _e165 = (*p_1);
    f = fract(_e165);
    let _e167 = f;
    let _e168 = f;
    let _e170 = f;
    f = ((_e167 * _e168) * (vec2(3f) - (_e170 * 2f)));
    let _e175 = q;
    param = _e175;
    let _e176 = hash21_u0028_vf2_u003b((&param));
    let _e177 = q;
    param_1 = (_e177 + vec2<f32>(1f, 0f));
    let _e179 = hash21_u0028_vf2_u003b((&param_1));
    let _e181 = f[0u];
    let _e183 = q;
    param_2 = (_e183 + vec2<f32>(0f, 1f));
    let _e185 = hash21_u0028_vf2_u003b((&param_2));
    let _e186 = q;
    param_3 = (_e186 + vec2<f32>(1f, 1f));
    let _e188 = hash21_u0028_vf2_u003b((&param_3));
    let _e190 = f[0u];
    let _e193 = f[1u];
    return mix(mix(_e176, _e179, _e181), mix(_e185, _e188, _e190), _e193);
}

fn cloudCover_u0028_vf2_u003b_f1_u003b_vf4_u003b_vf4_u003b(xz: ptr<function, vec2<f32>>, time: ptr<function, f32>, layer: ptr<function, vec4<f32>>, motion: ptr<function, vec4<f32>>) -> f32 {
    var p_2: vec2<f32>;
    var n: f32;
    var param_4: vec2<f32>;
    var param_5: vec2<f32>;
    var param_6: vec2<f32>;

    let _e165 = (*xz);
    let _e166 = (*motion);
    let _e168 = (*time);
    let _e172 = (*motion)[2u];
    p_2 = ((_e165 - (_e166.xy * _e168)) / vec2(_e172));
    let _e175 = p_2;
    param_4 = _e175;
    let _e176 = noise2_u0028_vf2_u003b((&param_4));
    let _e178 = p_2;
    param_5 = ((_e178 * 2.03f) + vec2(7.1f));
    let _e182 = noise2_u0028_vf2_u003b((&param_5));
    let _e185 = p_2;
    param_6 = ((_e185 * 4.11f) + vec2(2.3f));
    let _e189 = noise2_u0028_vf2_u003b((&param_6));
    n = (((0.5f * _e176) + (0.3f * _e182)) + (0.2f * _e189));
    let _e193 = (*layer)[2u];
    let _e197 = (*layer)[2u];
    let _e200 = n;
    return smoothstep(((1f - _e193) - 0.12f), ((1f - _e197) + 0.12f), _e200);
}

fn cloudShadow_u0028_vf3_u003b_vf3_u003b_f1_u003b_vf4_u003b_vf4_u003b(p_3: ptr<function, vec3<f32>>, l: ptr<function, vec3<f32>>, time_1: ptr<function, f32>, layer_1: ptr<function, vec4<f32>>, motion_1: ptr<function, vec4<f32>>) -> f32 {
    var t: f32;
    var depth: f32;
    var param_7: vec2<f32>;
    var param_8: f32;
    var param_9: vec4<f32>;
    var param_10: vec4<f32>;
    var phi_369_: bool;
    var phi_377_: bool;

    let _e168 = (*layer_1)[1u];
    let _e169 = (_e168 <= 0f);
    phi_369_ = _e169;
    if !(_e169) {
        let _e172 = (*motion_1)[3u];
        phi_369_ = (_e172 <= 0f);
    }
    let _e175 = phi_369_;
    phi_377_ = _e175;
    if !(_e175) {
        let _e178 = (*l)[1u];
        phi_377_ = (_e178 <= 0.01f);
    }
    let _e181 = phi_377_;
    if _e181 {
        return 1f;
    }
    let _e183 = (*layer_1)[0u];
    let _e185 = (*layer_1)[1u];
    let _e189 = (*p_3)[1u];
    let _e192 = (*l)[1u];
    t = (((_e183 + (0.5f * _e185)) - _e189) / _e192);
    let _e194 = t;
    if (_e194 <= 0f) {
        return 1f;
    }
    let _e196 = (*p_3);
    let _e198 = (*l);
    let _e200 = t;
    param_7 = (_e196.xz + (_e198.xz * _e200));
    let _e203 = (*time_1);
    param_8 = _e203;
    let _e204 = (*layer_1);
    param_9 = _e204;
    let _e205 = (*motion_1);
    param_10 = _e205;
    let _e206 = cloudCover_u0028_vf2_u003b_f1_u003b_vf4_u003b_vf4_u003b((&param_7), (&param_8), (&param_9), (&param_10));
    let _e208 = (*layer_1)[3u];
    let _e211 = (*layer_1)[1u];
    let _e215 = (*l)[1u];
    depth = ((((_e206 * _e208) * _e211) * 0.6f) / _e215);
    let _e217 = depth;
    let _e221 = (*motion_1)[3u];
    return mix(1f, exp(-(_e217)), _e221);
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
    var phi_861_: bool;
    var phi_868_: bool;
    var phi_947_: bool;
    var phi_954_: bool;

    let _e168 = unnamed.cascadeView[3u];
    count = i32(_e168);
    let _e170 = count;
    if (_e170 == 0i) {
        let _e174 = unnamed_1.fogMatrices[1i];
        let _e175 = (*p_4);
        c_1 = (_e174 * vec4<f32>(_e175.x, _e175.y, _e175.z, 1f));
        let _e181 = c_1;
        let _e184 = c_1[3u];
        q_1 = (_e181.xyz / vec3(_e184));
        let _e187 = q_1;
        uv = ((_e187.xy * 0.5f) + vec2(0.5f));
        let _e193 = uv[1u];
        uv[1u] = (1f - _e193);
        let _e196 = uv;
        let _e198 = any((_e196 < vec2<f32>(0f, 0f)));
        phi_861_ = _e198;
        if !(_e198) {
            let _e200 = uv;
            phi_861_ = any((_e200 > vec2<f32>(1f, 1f)));
        }
        let _e204 = phi_861_;
        phi_868_ = _e204;
        if !(_e204) {
            let _e207 = q_1[2u];
            phi_868_ = (_e207 > 1f);
        }
        let _e210 = phi_868_;
        if _e210 {
            return 1f;
        }
        let _e212 = q_1[2u];
        let _e214 = uv;
        let _e215 = textureSampleLevel(shadowMapTexture, shadowMapSampler, _e214, 0f);
        return step((_e212 - 0.0015f), _e215.x);
    }
    let _e218 = (*p_4);
    let _e221 = unnamed_1.fogData[0i];
    let _e225 = unnamed.cascadeView;
    depth_1 = dot((_e218 - _e221.xyz), _e225.xyz);
    i = 0i;
    loop {
        let _e228 = i;
        if (_e228 < 4i) {
            let _e230 = i;
            let _e231 = count;
            if (_e230 >= _e231) {
                break;
            }
            let _e233 = depth_1;
            let _e234 = i;
            let _e237 = unnamed.cascadeSplits[_e234];
            if (_e233 > _e237) {
                continue;
            }
            let _e239 = i;
            let _e242 = unnamed.cascadeMatrices[_e239];
            let _e243 = (*p_4);
            c_2 = (_e242 * vec4<f32>(_e243.x, _e243.y, _e243.z, 1f));
            let _e249 = c_2;
            uv_1 = ((_e249.xy * 0.5f) + vec2(0.5f));
            let _e255 = uv_1[1u];
            uv_1[1u] = (1f - _e255);
            let _e258 = uv_1;
            let _e260 = any((_e258 < vec2<f32>(0f, 0f)));
            phi_947_ = _e260;
            if !(_e260) {
                let _e262 = uv_1;
                phi_947_ = any((_e262 > vec2<f32>(1f, 1f)));
            }
            let _e266 = phi_947_;
            phi_954_ = _e266;
            if !(_e266) {
                let _e269 = c_2[2u];
                phi_954_ = (_e269 > 1f);
            }
            let _e272 = phi_954_;
            if _e272 {
                return 1f;
            }
            let _e274 = c_2[2u];
            let _e275 = i;
            let _e278 = unnamed.cascadeTexels[_e275];
            let _e280 = i;
            let _e283 = unnamed.cascadeDepths[_e280];
            z = (_e274 - ((1.5f * _e278) / _e283));
            let _e286 = z;
            let _e287 = i;
            let _e290 = uv_1[0u];
            let _e292 = count;
            let _e296 = uv_1[1u];
            let _e298 = textureSampleLevel(shadowMapTexture, shadowMapSampler, vec2<f32>(((f32(_e287) + _e290) / f32(_e292)), _e296), 0f);
            return step(_e286, _e298.x);
        } else {
            break;
        }
        continuing {
            let _e301 = i;
            i = (_e301 + 1i);
        }
    }
    return 1f;
}

fn phase_u0028_f1_u003b_f1_u003b(g: ptr<function, f32>, c_3: ptr<function, f32>) -> f32 {
    var d: f32;

    let _e159 = (*g);
    let _e160 = (*g);
    let _e163 = (*g);
    let _e165 = (*c_3);
    d = ((1f + (_e159 * _e160)) - ((2f * _e163) * _e165));
    let _e168 = (*g);
    let _e169 = (*g);
    let _e172 = d;
    let _e174 = d;
    return ((1f - (_e168 * _e169)) / ((12.566371f * _e172) * sqrt(_e174)));
}

fn lightTexel_u0028_i1_u003b(index: ptr<function, i32>) -> vec4<f32> {
    let _e157 = (*index);
    let _e159 = (*index);
    let _e163 = textureLoad(localLightDataTexture, vec2<i32>((_e157 & 255i), (_e159 >> u32(8i))), 0i);
    return _e163;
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

    let _e198 = unnamed.localLights[0i][0u];
    if (_e198 < 0.5f) {
        return vec3<f32>(0f, 0f, 0f);
    }
    let _e202 = unnamed.localLights[1i];
    grid = _e202;
    let _e205 = unnamed.localLights[2i];
    slices = _e205;
    let _e206 = (*range);
    let _e208 = slices[0u];
    if (_e206 <= _e208) {
        local = 0i;
    } else {
        let _e210 = (*range);
        let _e212 = slices[0u];
        let _e216 = slices[1u];
        local = i32(floor((log((_e210 / _e212)) * _e216)));
    }
    let _e220 = local;
    slice = _e220;
    let _e221 = slice;
    let _e223 = grid[2u];
    if (_e221 >= i32(_e223)) {
        return vec3<f32>(0f, 0f, 0f);
    }
    let _e226 = slice;
    let _e228 = grid[1u];
    let _e232 = (*tile)[1u];
    let _e235 = grid[0u];
    let _e239 = (*tile)[0u];
    cluster = ((((_e226 * i32(_e228)) + _e232) * i32(_e235)) + _e239);
    let _e242 = grid[3u];
    let _e244 = cluster;
    param_11 = (i32(_e242) + (_e244 / 2i));
    let _e247 = lightTexel_u0028_i1_u003b((&param_11));
    ranges = _e247;
    let _e248 = cluster;
    if ((_e248 & 1i) == 0i) {
        let _e251 = ranges;
        local_1 = _e251.xy;
    } else {
        let _e253 = ranges;
        local_1 = _e253.zw;
    }
    let _e255 = local_1;
    entry = _e255;
    let _e257 = entry[0u];
    first = i32(_e257);
    let _e260 = entry[1u];
    count_1 = i32(_e260);
    sum = vec3<f32>(0f, 0f, 0f);
    k = 0i;
    loop {
        let _e262 = k;
        let _e263 = count_1;
        if (_e262 < _e263) {
            let _e265 = first;
            let _e266 = k;
            item = (_e265 + _e266);
            let _e269 = slices[2u];
            let _e271 = item;
            param_12 = (i32(_e269) + (_e271 / 4i));
            let _e274 = lightTexel_u0028_i1_u003b((&param_12));
            let _e275 = item;
            let _e276 = (_e275 & 3i);
            i_1 = i32(select(select(select(_e274[0i], _e274[1i], (1i == _e276)), _e274[2i], (2i == _e276)), _e274[3i], (3i == _e276)));
            let _e292 = i_1;
            param_13 = (4i * _e292);
            let _e294 = lightTexel_u0028_i1_u003b((&param_13));
            source = _e294;
            let _e295 = i_1;
            param_14 = ((4i * _e295) + 1i);
            let _e298 = lightTexel_u0028_i1_u003b((&param_14));
            intensity = _e298;
            let _e299 = source;
            let _e301 = (*p_5);
            delta = (_e299.xyz - _e301);
            let _e303 = delta;
            let _e304 = delta;
            d2_ = dot(_e303, _e304);
            let _e307 = source[3u];
            let _e309 = source[3u];
            r2_ = (_e307 * _e309);
            let _e311 = d2_;
            let _e313 = d2_;
            let _e314 = r2_;
            if ((_e311 <= 0.00000000000000000001f) || (_e313 >= _e314)) {
                continue;
            }
            let _e317 = delta;
            let _e318 = d2_;
            toward = (_e317 * inverseSqrt(_e318));
            let _e321 = d2_;
            let _e322 = r2_;
            ratio = (_e321 / _e322);
            let _e324 = ratio;
            let _e325 = ratio;
            cutoff = max(0f, (1f - (_e324 * _e325)));
            let _e329 = cutoff;
            let _e330 = cutoff;
            let _e332 = d2_;
            attenuation = ((_e329 * _e330) / max(_e332, 0.01f));
            let _e335 = i_1;
            param_15 = ((4i * _e335) + 3i);
            let _e338 = lightTexel_u0028_i1_u003b((&param_15));
            settings = _e338;
            let _e340 = intensity[3u];
            if (_e340 > 0.5f) {
                let _e342 = i_1;
                param_16 = ((4i * _e342) + 2i);
                let _e345 = lightTexel_u0028_i1_u003b((&param_16));
                cone = _e345;
                let _e346 = cone;
                let _e348 = toward;
                angle = dot(_e346.xyz, -(_e348));
                let _e351 = angle;
                let _e353 = cone[3u];
                if (_e351 <= _e353) {
                    continue;
                }
                let _e356 = settings[0u];
                let _e358 = cone[3u];
                if (_e356 > _e358) {
                    let _e361 = cone[3u];
                    let _e363 = settings[0u];
                    let _e364 = angle;
                    let _e366 = attenuation;
                    attenuation = (_e366 * smoothstep(_e361, _e363, _e364));
                }
            }
            let _e368 = intensity;
            let _e371 = settings[2u];
            let _e373 = attenuation;
            let _e375 = (*ray);
            let _e376 = toward;
            let _e378 = (*g_1);
            param_17 = _e378;
            param_18 = dot(_e375, _e376);
            let _e379 = phase_u0028_f1_u003b_f1_u003b((&param_17), (&param_18));
            let _e381 = sum;
            sum = (_e381 + (((_e368.xyz * _e371) * _e373) * _e379));
            continue;
        } else {
            break;
        }
        continuing {
            let _e383 = k;
            k = (_e383 + 1i);
        }
    }
    let _e385 = sum;
    return _e385;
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

    let _e179 = unnamed_1.fogData[5i];
    let _e185 = unnamed.weatherData[1i][2u];
    let _e188 = unnamed.weatherData[3i];
    sky = ((_e179.xyz * 3.1415927f) + (_e188.xyz * _e185));
    let _e195 = unnamed_1.fogData[4i][1u];
    if (_e195 > 0f) {
        let _e200 = unnamed_1.fogData[4i][1u];
        let _e202 = (*p_6);
        param_19 = _e202;
        let _e203 = (*t_1);
        param_20 = _e203;
        let _e204 = (*tile_1);
        param_21 = _e204;
        let _e205 = (*ray_1);
        param_22 = _e205;
        param_23 = 0f;
        let _e206 = localScatter_u0028_vf3_u003b_f1_u003b_vi2_u003b_vf3_u003b_f1_u003b((&param_19), (&param_20), (&param_21), (&param_22), (&param_23));
        let _e208 = sky;
        sky = (_e208 + (_e206 * (_e200 * 4f)));
    }
    let _e211 = (*l_1)[1u];
    lit = (0.5f * max(_e211, 0f));
    let _e214 = lit;
    if (_e214 > 0f) {
        let _e216 = (*p_6);
        param_24 = _e216;
        let _e217 = sunShadow_u0028_vf3_u003b((&param_24));
        let _e218 = lit;
        lit = (_e218 * _e217);
    }
    let _e220 = (*clouds);
    let _e221 = lit;
    if (_e220 && (_e221 > 0f)) {
        let _e224 = (*p_6);
        param_25 = _e224;
        let _e225 = (*l_1);
        param_26 = _e225;
        let _e226 = (*time_2);
        param_27 = _e226;
        let _e229 = unnamed_1.fogData[6i];
        param_28 = _e229;
        let _e232 = unnamed_1.fogData[7i];
        param_29 = _e232;
        let _e233 = cloudShadow_u0028_vf3_u003b_vf3_u003b_f1_u003b_vf4_u003b_vf4_u003b((&param_25), (&param_26), (&param_27), (&param_28), (&param_29));
        let _e234 = lit;
        lit = (_e234 * _e233);
    }
    let _e238 = unnamed.weatherData[20i];
    let _e240 = sky;
    let _e241 = (*sun);
    let _e242 = lit;
    let _e246 = unnamed_1.fogData[48i];
    return (_e238.xyz * (_e240 + (_e246.xyz * (_e241 * _e242))));
}

fn rainHeight_u0028_vi2_u003b_i1_u003b(at: ptr<function, vec2<i32>>, layer_2: ptr<function, i32>) -> f32 {
    var side: i32;

    let _e162 = unnamed.rainMap[2i][1u];
    side = i32(_e162);
    let _e164 = side;
    let _e166 = (*at);
    (*at) = (_e166 & vec2((_e164 - 1i)));
    let _e169 = (*layer_2);
    let _e170 = side;
    let _e176 = (*at)[0u];
    let _e181 = (*at)[1u];
    let _e183 = textureLoad(localLightDataTexture, vec2<i32>(((256i + (_e169 * (_e170 >> u32(2i)))) + (_e176 >> u32(2i))), _e181), 0i);
    let _e185 = (*at)[0u];
    let _e186 = (_e185 & 3i);
    return select(select(select(_e183[0i], _e183[1i], (1i == _e186)), _e183[2i], (2i == _e186)), _e183[3i], (3i == _e186));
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
    var phi_678_: bool;

    let _e177 = (*layer_3);
    if (_e177 == 0i) {
        let _e182 = unnamed.rainMap[2i][2u];
        local_2 = _e182;
    } else {
        let _e186 = unnamed.rainMap[2i][3u];
        local_2 = _e186;
    }
    let _e187 = local_2;
    if (_e187 < 0.5f) {
        return 0f;
    }
    let _e189 = (*layer_3);
    let _e192 = unnamed.rainMap[_e189];
    window = _e192;
    let _e193 = (*p_7);
    let _e195 = window;
    let _e198 = (*p_7)[1u];
    let _e204 = unnamed.rainMap[2i][0u];
    let _e207 = (*n_1);
    at_1 = ((((_e193.xz + (_e195.zw * _e198)) / vec2(_e204)) + (_e207.xz * 1.5f)) - vec2(0.5f));
    let _e214 = (*p_7)[1u];
    let _e218 = unnamed.rainMap[2i][0u];
    let _e221 = (*n_1)[1u];
    height = (_e214 + ((1.5f * _e218) * _e221));
    let _e224 = at_1;
    first_1 = floor(_e224);
    let _e226 = first_1;
    let _e227 = window;
    inside = (_e226 - _e227.xy);
    let _e230 = inside;
    let _e232 = any((_e230 < vec2<f32>(0f, 0f)));
    phi_678_ = _e232;
    if !(_e232) {
        let _e234 = inside;
        let _e238 = unnamed.rainMap[2i][1u];
        phi_678_ = any((_e234 >= vec2((_e238 - 1f))));
    }
    let _e244 = phi_678_;
    if _e244 {
        return 0f;
    }
    let _e245 = first_1;
    texel = vec2<i32>(_e245);
    let _e247 = at_1;
    let _e248 = first_1;
    f_1 = (_e247 - _e248);
    let _e250 = texel;
    param_30 = _e250;
    let _e251 = (*layer_3);
    param_31 = _e251;
    let _e252 = rainHeight_u0028_vi2_u003b_i1_u003b((&param_30), (&param_31));
    let _e253 = texel;
    param_32 = (_e253 + vec2<i32>(1i, 0i));
    let _e255 = (*layer_3);
    param_33 = _e255;
    let _e256 = rainHeight_u0028_vi2_u003b_i1_u003b((&param_32), (&param_33));
    let _e257 = texel;
    param_34 = (_e257 + vec2<i32>(0i, 1i));
    let _e259 = (*layer_3);
    param_35 = _e259;
    let _e260 = rainHeight_u0028_vi2_u003b_i1_u003b((&param_34), (&param_35));
    let _e261 = texel;
    param_36 = (_e261 + vec2<i32>(1i, 1i));
    let _e263 = (*layer_3);
    param_37 = _e263;
    let _e264 = rainHeight_u0028_vi2_u003b_i1_u003b((&param_36), (&param_37));
    above = vec4<f32>(_e252, _e256, _e260, _e264);
    let _e266 = above;
    let _e267 = height;
    covered = select(vec4<f32>(0f, 0f, 0f, 0f), vec4<f32>(1f, 1f, 1f, 1f), (_e266 > vec4(_e267)));
    let _e272 = covered[0u];
    let _e274 = covered[1u];
    let _e276 = f_1[0u];
    let _e279 = covered[2u];
    let _e281 = covered[3u];
    let _e283 = f_1[0u];
    let _e286 = f_1[1u];
    return mix(mix(_e272, _e274, _e276), mix(_e279, _e281, _e283), _e286);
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

    let _e170 = unnamed.weatherData[1i][3u];
    count_2 = i32(_e170);
    let _e174 = unnamed.weatherData[2i];
    let _e179 = unnamed.weatherData[3i][3u];
    slant = (_e174.xy / vec2(max(_e179, 0.001f)));
    cover = 0f;
    i_2 = 0i;
    loop {
        let _e183 = i_2;
        if (_e183 < 8i) {
            let _e185 = i_2;
            let _e186 = count_2;
            if (_e185 >= _e186) {
                break;
            }
            let _e188 = i_2;
            let _e193 = unnamed.weatherData[(4i + (2i * _e188))];
            lo = _e193.xyz;
            let _e195 = i_2;
            let _e200 = unnamed.weatherData[(5i + (2i * _e195))];
            hi = _e200.xyz;
            let _e203 = lo[1u];
            let _e205 = (*p_8)[1u];
            h = (_e203 - _e205);
            let _e207 = h;
            if (_e207 < 0f) {
                continue;
            }
            let _e209 = (*p_8);
            let _e211 = slant;
            let _e212 = h;
            q_2 = (_e209.xz - (_e211 * _e212));
            let _e216 = q_2[0u];
            let _e218 = lo[0u];
            let _e221 = hi[0u];
            let _e223 = q_2[0u];
            let _e227 = q_2[1u];
            let _e229 = lo[2u];
            let _e232 = hi[2u];
            let _e234 = q_2[1u];
            inside_1 = min(min((_e216 - _e218), (_e221 - _e223)), min((_e227 - _e229), (_e232 - _e234)));
            let _e238 = h;
            edge = (0.08f + (0.03f * _e238));
            let _e241 = cover;
            let _e242 = edge;
            let _e244 = edge;
            let _e245 = inside_1;
            cover = max(_e241, smoothstep(-(_e242), _e244, _e245));
            continue;
        } else {
            break;
        }
        continuing {
            let _e248 = i_2;
            i_2 = (_e248 + 1i);
        }
    }
    let _e250 = cover;
    return _e250;
}

fn airCover_u0028_vf3_u003b_i1_u003b(p_9: ptr<function, vec3<f32>>, layer_4: ptr<function, i32>) -> f32 {
    var param_38: vec3<f32>;
    var param_39: vec3<f32>;
    var param_40: vec3<f32>;
    var param_41: i32;

    let _e162 = (*p_9);
    param_38 = _e162;
    let _e163 = shelterCover_u0028_vf3_u003b((&param_38));
    let _e164 = (*p_9);
    param_39 = _e164;
    param_40 = vec3<f32>(0f, 1f, 0f);
    let _e165 = (*layer_4);
    param_41 = _e165;
    let _e166 = mapCover_u0028_vf3_u003b_vf3_u003b_i1_u003b((&param_39), (&param_40), (&param_41));
    return max(_e163, _e166);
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
    var phi_1906_: bool;
    var phi_2050_: bool;

    (*glow) = vec3<f32>(0f, 0f, 0f);
    let _e232 = unnamed.weatherData[21i][0u];
    rain = _e232;
    let _e236 = unnamed.weatherData[21i][1u];
    snow = _e236;
    let _e237 = (*ray_2);
    let _e239 = (*ray_2);
    flat2_ = dot(_e237.xz, _e239.xz);
    let _e242 = rain;
    let _e243 = snow;
    let _e246 = flat2_;
    if (((_e242 + _e243) <= 0f) || (_e246 < 0.0001f)) {
        return vec4<f32>(0f, 0f, 0f, 0f);
    }
    let _e249 = flat2_;
    flatLength = sqrt(_e249);
    let _e252 = (*ray_2)[2u];
    let _e254 = (*ray_2)[0u];
    angle_1 = atan2(_e252, _e254);
    let _e257 = (*ray_2)[2u];
    let _e260 = (*ray_2)[0u];
    let _e262 = flatLength;
    tangent = (vec2<f32>(-(_e257), _e260) / vec2(_e262));
    sum_1 = vec3<f32>(0f, 0f, 0f);
    covered_1 = 0f;
    layer_5 = 0i;
    loop {
        let _e265 = layer_5;
        if (_e265 < 6i) {
            let _e267 = layer_5;
            radius = (1.5f * exp2(f32(_e267)));
            let _e271 = radius;
            let _e272 = flatLength;
            t_2 = (_e271 / _e272);
            let _e274 = t_2;
            let _e275 = (*dist);
            if (_e274 >= _e275) {
                break;
            }
            let _e277 = (*eye);
            let _e278 = (*ray_2);
            let _e279 = t_2;
            p_10 = (_e277 + (_e278 * _e279));
            let _e282 = angle_1;
            let _e283 = radius;
            u = (_e282 * _e283);
            let _e285 = layer_5;
            seed = (f32(_e285) * 13.7f);
            let _e288 = covered_1;
            let _e290 = (*clearing);
            let _e292 = t_2;
            let _e293 = (*limit);
            seen = ((1f - _e288) * pow(max(_e290, 0.000001f), min((_e292 / _e293), 1f)));
            let _e298 = rain;
            if (_e298 > 0f) {
                let _e300 = radius;
                let _e302 = radius;
                around = floor(((6.2831855f * _e300) / (0.09f + (0.02f * _e302))));
                let _e307 = radius;
                let _e309 = around;
                width = ((6.2831855f * _e307) / _e309);
                let _e311 = u;
                let _e313 = p_10[1u];
                let _e316 = unnamed.weatherData[2i];
                let _e318 = tangent;
                let _e323 = width;
                x = ((_e311 + ((_e313 * dot(_e316.xy, _e318)) / 9f)) / _e323);
                let _e325 = x;
                let _e326 = floor(_e325);
                let _e327 = around;
                column = (_e326 - (floor((_e326 / _e327)) * _e327));
                let _e333 = p_10[1u];
                let _e334 = (*time_3);
                let _e338 = column;
                let _e339 = seed;
                param_42 = vec2<f32>(_e338, (_e339 + 5.3f));
                let _e342 = hash21_u0028_vf2_u003b((&param_42));
                y = (((_e333 + (9f * _e334)) / 1.2f) + _e342);
                let _e344 = column;
                let _e345 = y;
                let _e348 = seed;
                cell = (vec2<f32>(_e344, floor(_e345)) + vec2(_e348));
                let _e351 = cell;
                param_43 = _e351;
                let _e352 = hash21_u0028_vf2_u003b((&param_43));
                let _e353 = rain;
                if (_e352 < _e353) {
                    let _e355 = radius;
                    real = (0.0015f + (0.0005f * _e355));
                    let _e358 = real;
                    let _e359 = (*pixelAngle);
                    let _e360 = t_2;
                    let _e363 = width;
                    drawn = min(max(_e358, (_e359 * _e360)), (0.2f * _e363));
                    let _e366 = x;
                    let _e369 = cell;
                    param_44 = (_e369 + vec2(3.1f));
                    let _e372 = hash21_u0028_vf2_u003b((&param_44));
                    let _e376 = width;
                    let _e378 = drawn;
                    across = ((abs(((fract(_e366) - 0.2f) - (0.6f * _e372))) * _e376) / _e378);
                    let _e380 = y;
                    let _e382 = cell;
                    param_45 = (_e382 + vec2(7.7f));
                    let _e385 = hash21_u0028_vf2_u003b((&param_45));
                    along = (((fract(_e380) - (_e385 * 0.5833333f)) * 1.2f) / 0.5f);
                    let _e390 = across;
                    let _e393 = along;
                    let _e395 = along;
                    let _e400 = real;
                    let _e401 = drawn;
                    a_1 = ((max((1f - _e390), 0f) * clamp(((5f * _e393) * (1f - _e395)), 0f, 1f)) * min((_e400 / _e401), 1f));
                    let _e405 = cell;
                    param_46 = (_e405 + vec2(11.9f));
                    let _e408 = hash21_u0028_vf2_u003b((&param_46));
                    let _e411 = radius;
                    let _e413 = (*dist);
                    let _e414 = t_2;
                    let _e418 = a_1;
                    a_1 = (_e418 * ((0.3f * (0.5f + _e408)) * smoothstep(0f, (0.1f * _e411), (_e413 - _e414))));
                    let _e420 = a_1;
                    let _e421 = (_e420 > 0f);
                    phi_1906_ = _e421;
                    if _e421 {
                        let _e422 = p_10;
                        param_47 = _e422;
                        param_48 = 0i;
                        let _e423 = airCover_u0028_vf3_u003b_i1_u003b((&param_47), (&param_48));
                        phi_1906_ = (_e423 <= 0.5f);
                    }
                    let _e426 = phi_1906_;
                    if _e426 {
                        let _e427 = a_1;
                        let _e428 = seen;
                        let _e430 = p_10;
                        param_49 = _e430;
                        let _e431 = t_2;
                        param_50 = _e431;
                        let _e432 = (*ray_2);
                        param_51 = _e432;
                        let _e433 = (*l_2);
                        param_52 = _e433;
                        let _e434 = (*time_3);
                        param_53 = _e434;
                        let _e435 = (*tile_2);
                        param_54 = _e435;
                        let _e436 = (*clouds_1);
                        param_55 = _e436;
                        param_56 = 0.6f;
                        let _e437 = dropLight_u0028_vf3_u003b_f1_u003b_vf3_u003b_vf3_u003b_f1_u003b_vi2_u003b_b1_u003b_f1_u003b((&param_49), (&param_50), (&param_51), (&param_52), (&param_53), (&param_54), (&param_55), (&param_56));
                        let _e439 = (*glow);
                        (*glow) = (_e439 + (_e437 * (_e427 * _e428)));
                    }
                }
            }
            let _e441 = snow;
            let _e443 = layer_5;
            if ((_e441 > 0f) && (_e443 < 4i)) {
                fall = 1.4f;
                let _e446 = u;
                let _e448 = p_10[1u];
                let _e451 = unnamed.weatherData[2i];
                let _e453 = tangent;
                let _e456 = fall;
                x_1 = (_e446 + ((_e448 * dot(_e451.xy, _e453)) / _e456));
                let _e460 = p_10[1u];
                let _e461 = fall;
                let _e462 = (*time_3);
                y_1 = (_e460 + (_e461 * _e462));
                let _e465 = x_1;
                let _e466 = y_1;
                let _e471 = seed;
                cell_1 = ((floor((vec2<f32>(_e465, _e466) / vec2(0.35f))) + vec2(_e471)) + vec2(41f));
                let _e476 = cell_1;
                param_57 = _e476;
                let _e477 = hash21_u0028_vf2_u003b((&param_57));
                let _e478 = snow;
                if (_e477 < _e478) {
                    let _e480 = x_1;
                    let _e481 = y_1;
                    let _e488 = cell_1;
                    param_58 = (_e488 + vec2(1.3f));
                    let _e491 = hash21_u0028_vf2_u003b((&param_58));
                    let _e492 = cell_1;
                    param_59 = (_e492 + vec2(9.1f));
                    let _e495 = hash21_u0028_vf2_u003b((&param_59));
                    center = (((floor((vec2<f32>(_e480, _e481) / vec2(0.35f))) + vec2(0.2f)) + (vec2<f32>(_e491, _e495) * 0.6f)) * 0.35f);
                    let _e500 = (*time_3);
                    let _e502 = cell_1;
                    param_60 = (_e502 + vec2(4.4f));
                    let _e505 = hash21_u0028_vf2_u003b((&param_60));
                    let _e511 = center[0u];
                    center[0u] = (_e511 + (0.06f * sin(((_e500 * 1.7f) + (6.28f * _e505)))));
                    let _e514 = x_1;
                    let _e515 = y_1;
                    let _e517 = center;
                    let _e520 = radius;
                    r = (length((vec2<f32>(_e514, _e515) - _e517)) / (0.012f + (0.004f * _e520)));
                    let _e524 = r;
                    a_2 = ((1f - smoothstep(0.5f, 1f, _e524)) * 0.85f);
                    let _e528 = a_2;
                    let _e529 = (_e528 > 0f);
                    phi_2050_ = _e529;
                    if _e529 {
                        let _e530 = p_10;
                        param_61 = _e530;
                        param_62 = 1i;
                        let _e531 = airCover_u0028_vf3_u003b_i1_u003b((&param_61), (&param_62));
                        phi_2050_ = (_e531 <= 0.5f);
                    }
                    let _e534 = phi_2050_;
                    if _e534 {
                        let _e535 = a_2;
                        let _e536 = covered_1;
                        let _e540 = p_10;
                        param_63 = _e540;
                        let _e541 = t_2;
                        param_64 = _e541;
                        let _e542 = (*ray_2);
                        param_65 = _e542;
                        let _e543 = (*l_2);
                        param_66 = _e543;
                        let _e544 = (*time_3);
                        param_67 = _e544;
                        let _e545 = (*tile_2);
                        param_68 = _e545;
                        let _e546 = (*clouds_1);
                        param_69 = _e546;
                        param_70 = 1f;
                        let _e547 = dropLight_u0028_vf3_u003b_f1_u003b_vf3_u003b_vf3_u003b_f1_u003b_vi2_u003b_b1_u003b_f1_u003b((&param_63), (&param_64), (&param_65), (&param_66), (&param_67), (&param_68), (&param_69), (&param_70));
                        let _e549 = sum_1;
                        sum_1 = (_e549 + (_e547 * ((_e535 * (1f - _e536)) * 0.9f)));
                        let _e551 = a_2;
                        let _e552 = covered_1;
                        let _e555 = covered_1;
                        covered_1 = (_e555 + (_e551 * (1f - _e552)));
                    }
                }
            }
            continue;
        } else {
            break;
        }
        continuing {
            let _e557 = layer_5;
            layer_5 = (_e557 + 1i);
        }
    }
    let _e559 = sum_1;
    let _e560 = covered_1;
    return vec4<f32>(_e559.x, _e559.y, _e559.z, _e560);
}

fn cloudProfile_u0028_f1_u003b(h_1: ptr<function, f32>) -> f32 {
    let _e157 = (*h_1);
    let _e159 = (*h_1);
    return (smoothstep(0f, 0.25f, _e157) * smoothstep(1f, 0.55f, _e159));
}

fn turn_u0028_vf4_u003b_vf3_u003b(q_3: ptr<function, vec4<f32>>, v: ptr<function, vec3<f32>>) -> vec3<f32> {
    let _e158 = (*v);
    let _e159 = (*q_3);
    let _e161 = (*q_3);
    let _e163 = (*v);
    let _e166 = (*q_3)[3u];
    let _e167 = (*v);
    return (_e158 + (cross(_e159.xyz, (cross(_e161.xyz, _e163) + (_e167 * _e166))) * 2f));
}

fn volumeDensity_u0028_i1_u003b_vf3_u003b_f1_u003b(v_1: ptr<function, i32>, p_11: ptr<function, vec3<f32>>, time_4: ptr<function, f32>) -> f32 {
    var sphere: vec4<f32>;
    var motion_2: vec4<f32>;
    var box: vec4<f32>;
    var local_3: vec3<f32>;
    var r2_1: f32;
    var density: f32;
    var inside_2: vec3<f32>;
    var param_71: vec4<f32>;
    var param_72: vec3<f32>;
    var edge_1: vec3<f32>;
    var w: vec3<f32>;
    var billow: f32;
    var param_73: vec2<f32>;
    var param_74: vec2<f32>;

    let _e173 = (*v_1);
    let _e179 = unnamed_1.fogData[((8i + (5i * _e173)) + 0i)];
    sphere = _e179;
    let _e180 = (*v_1);
    let _e186 = unnamed_1.fogData[((8i + (5i * _e180)) + 2i)];
    motion_2 = _e186;
    let _e187 = (*v_1);
    let _e193 = unnamed_1.fogData[((8i + (5i * _e187)) + 4i)];
    box = _e193;
    let _e194 = (*p_11);
    let _e195 = sphere;
    local_3 = (_e194 - _e195.xyz);
    let _e198 = local_3;
    let _e199 = local_3;
    let _e202 = sphere[3u];
    let _e204 = sphere[3u];
    r2_1 = (dot(_e198, _e199) / (_e202 * _e204));
    let _e207 = (*v_1);
    let _e214 = unnamed_1.fogData[((8i + (5i * _e207)) + 1i)][3u];
    density = _e214;
    let _e215 = r2_1;
    let _e217 = density;
    if ((_e215 >= 1f) || (_e217 <= 0f)) {
        return 0f;
    }
    let _e221 = box[0u];
    if (_e221 > 0f) {
        let _e223 = box;
        let _e225 = (*v_1);
        let _e231 = unnamed_1.fogData[((8i + (5i * _e225)) + 3i)];
        param_71 = _e231;
        let _e232 = local_3;
        param_72 = _e232;
        let _e233 = turn_u0028_vf4_u003b_vf3_u003b((&param_71), (&param_72));
        inside_2 = (_e223.xyz - abs(_e233));
        let _e236 = inside_2;
        if any((_e236 <= vec3<f32>(0f, 0f, 0f))) {
            return 0f;
        }
        let _e239 = box;
        let _e242 = box[3u];
        let _e247 = inside_2;
        edge_1 = smoothstep(vec3<f32>(0f, 0f, 0f), max(min(_e239.xyz, vec3(_e242)), vec3(0.000001f)), _e247);
        let _e250 = edge_1[0u];
        let _e252 = edge_1[1u];
        let _e255 = edge_1[2u];
        let _e257 = density;
        density = (_e257 * ((_e250 * _e252) * _e255));
    } else {
        let _e259 = r2_1;
        let _e261 = r2_1;
        let _e264 = density;
        density = (_e264 * ((1f - _e259) * (1f - _e261)));
    }
    let _e267 = motion_2[3u];
    if (_e267 > 0f) {
        let _e269 = local_3;
        let _e270 = motion_2;
        let _e272 = (*time_4);
        let _e276 = sphere[3u];
        w = ((_e269 - (_e270.xyz * _e272)) * (3f / _e276));
        let _e279 = w;
        param_73 = (_e279.xz + vec2(1.7f));
        let _e283 = noise2_u0028_vf2_u003b((&param_73));
        let _e284 = w;
        param_74 = ((_e284.xy * 1.3f) + vec2(4.1f));
        let _e289 = noise2_u0028_vf2_u003b((&param_74));
        billow = (0.5f * (_e283 + _e289));
        let _e292 = billow;
        let _e296 = motion_2[3u];
        let _e298 = density;
        density = (_e298 * mix(1f, (0.3f + (1.4f * _e292)), _e296));
    }
    let _e300 = density;
    return _e300;
}

fn boxPart_u0028_i1_u003b_vf3_u003b_vf3_u003b_f1_u003b(v_2: ptr<function, i32>, eye_1: ptr<function, vec3<f32>>, ray_3: ptr<function, vec3<f32>>, limit_1: ptr<function, f32>) -> vec2<f32> {
    var size: vec3<f32>;
    var from_: vec3<f32>;
    var param_75: vec4<f32>;
    var param_76: vec3<f32>;
    var along_1: vec3<f32>;
    var param_77: vec4<f32>;
    var param_78: vec3<f32>;
    var a_3: vec3<f32>;
    var b: vec3<f32>;
    var near: vec3<f32>;
    var far: vec3<f32>;

    let _e171 = (*v_2);
    let _e177 = unnamed_1.fogData[((8i + (5i * _e171)) + 4i)];
    size = _e177.xyz;
    let _e179 = (*v_2);
    let _e183 = (*eye_1);
    let _e184 = (*v_2);
    let _e190 = unnamed_1.fogData[((8i + (5i * _e184)) + 0i)];
    let _e195 = unnamed_1.fogData[((8i + (5i * _e179)) + 3i)];
    param_75 = _e195;
    param_76 = (_e183 - _e190.xyz);
    let _e196 = turn_u0028_vf4_u003b_vf3_u003b((&param_75), (&param_76));
    from_ = _e196;
    let _e197 = (*v_2);
    let _e203 = unnamed_1.fogData[((8i + (5i * _e197)) + 3i)];
    param_77 = _e203;
    let _e204 = (*ray_3);
    param_78 = _e204;
    let _e205 = turn_u0028_vf4_u003b_vf3_u003b((&param_77), (&param_78));
    along_1 = _e205;
    let _e206 = along_1;
    let _e207 = along_1;
    along_1 = select(_e206, vec3<f32>(0.000001f, 0.000001f, 0.000001f), (abs(_e207) < vec3<f32>(0.000001f, 0.000001f, 0.000001f)));
    let _e211 = size;
    let _e213 = from_;
    let _e215 = along_1;
    a_3 = ((-(_e211) - _e213) / _e215);
    let _e217 = size;
    let _e218 = from_;
    let _e220 = along_1;
    b = ((_e217 - _e218) / _e220);
    let _e222 = a_3;
    let _e223 = b;
    near = min(_e222, _e223);
    let _e225 = a_3;
    let _e226 = b;
    far = max(_e225, _e226);
    let _e229 = near[0u];
    let _e231 = near[1u];
    let _e234 = near[2u];
    let _e238 = far[0u];
    let _e240 = far[1u];
    let _e243 = far[2u];
    let _e244 = (*limit_1);
    return vec2<f32>(max(max(_e229, _e231), max(_e234, 0f)), min(min(_e238, _e240), min(_e243, _e244)));
}

fn boxSpan_u0028_vf3_u003b_vf3_u003b_f1_u003b_i1_u003b(eye_2: ptr<function, vec3<f32>>, ray_4: ptr<function, vec3<f32>>, limit_2: ptr<function, f32>, volumes: ptr<function, i32>) -> vec2<f32> {
    var span: vec2<f32>;
    var v_3: i32;
    var part: vec2<f32>;
    var param_79: i32;
    var param_80: vec3<f32>;
    var param_81: vec3<f32>;
    var param_82: f32;

    let _e167 = (*limit_2);
    span = vec2<f32>(_e167, 0f);
    v_3 = 0i;
    loop {
        let _e169 = v_3;
        if (_e169 < 8i) {
            let _e171 = v_3;
            let _e172 = (*volumes);
            if (_e171 >= _e172) {
                break;
            }
            let _e174 = v_3;
            let _e181 = unnamed_1.fogData[((8i + (5i * _e174)) + 4i)][0u];
            if (_e181 <= 0f) {
                continue;
            }
            let _e183 = v_3;
            param_79 = _e183;
            let _e184 = (*eye_2);
            param_80 = _e184;
            let _e185 = (*ray_4);
            param_81 = _e185;
            let _e186 = (*limit_2);
            param_82 = _e186;
            let _e187 = boxPart_u0028_i1_u003b_vf3_u003b_vf3_u003b_f1_u003b((&param_79), (&param_80), (&param_81), (&param_82));
            part = _e187;
            let _e189 = part[1u];
            let _e191 = part[0u];
            if (_e189 > _e191) {
                let _e194 = span[0u];
                let _e196 = part[0u];
                let _e199 = span[1u];
                let _e201 = part[1u];
                span = vec2<f32>(min(_e194, _e196), max(_e199, _e201));
            }
            continue;
        } else {
            break;
        }
        continuing {
            let _e204 = v_3;
            v_3 = (_e204 + 1i);
        }
    }
    let _e206 = span;
    return _e206;
}

fn fogDepth_u0028_vf3_u003b_vf3_u003b_f1_u003b(eye_3: ptr<function, vec3<f32>>, ray_5: ptr<function, vec3<f32>>, t_3: ptr<function, f32>) -> f32 {
    var k_1: f32;
    var from_1: f32;
    var rise: f32;
    var to: f32;
    var a_4: f32;
    var local_4: f32;
    var b_1: f32;
    var local_5: f32;

    let _e170 = unnamed_1.fogData[3i][1u];
    k_1 = _e170;
    let _e172 = (*eye_3)[1u];
    let _e176 = unnamed_1.fogData[3i][0u];
    from_1 = (_e172 - _e176);
    let _e179 = (*ray_5)[1u];
    let _e180 = (*t_3);
    rise = (_e179 * _e180);
    let _e182 = from_1;
    let _e183 = rise;
    to = (_e182 + _e183);
    let _e185 = rise;
    let _e187 = k_1;
    if ((abs(_e185) * _e187) < 0.01f) {
        let _e193 = unnamed_1.fogData[2i][3u];
        let _e194 = k_1;
        let _e196 = from_1;
        let _e197 = rise;
        let _e204 = (*t_3);
        return ((_e193 * exp((-(_e194) * max((_e196 + (0.5f * _e197)), 0f)))) * _e204);
    }
    let _e206 = from_1;
    if (_e206 > 0f) {
        let _e208 = k_1;
        let _e210 = from_1;
        let _e214 = k_1;
        local_4 = ((1f - exp((-(_e208) * _e210))) / _e214);
    } else {
        let _e216 = from_1;
        local_4 = _e216;
    }
    let _e217 = local_4;
    a_4 = _e217;
    let _e218 = to;
    if (_e218 > 0f) {
        let _e220 = k_1;
        let _e222 = to;
        let _e226 = k_1;
        local_5 = ((1f - exp((-(_e220) * _e222))) / _e226);
    } else {
        let _e228 = to;
        local_5 = _e228;
    }
    let _e229 = local_5;
    b_1 = _e229;
    let _e233 = unnamed_1.fogData[2i][3u];
    let _e234 = b_1;
    let _e235 = a_4;
    let _e239 = (*ray_5)[1u];
    return ((_e233 * (_e234 - _e235)) / _e239);
}

fn clipCone_u0028_vf2_u003b_vf3_u003b_vf3_u003b_vf3_u003b_f1_u003b(span_1: ptr<function, vec2<f32>>, from_2: ptr<function, vec3<f32>>, ray_6: ptr<function, vec3<f32>>, axis: ptr<function, vec3<f32>>, cosine: ptr<function, f32>) -> vec2<f32> {
    var along_2: f32;
    var start: f32;
    var c2_: f32;
    var a_5: f32;
    var b_2: f32;
    var c_4: f32;
    var root: f32;
    var first_2: f32;
    var second: f32;
    var lo_1: f32;
    var hi_1: f32;
    var local_6: vec2<f32>;
    var local_7: vec2<f32>;

    let _e174 = (*axis);
    let _e175 = (*ray_6);
    along_2 = dot(_e174, _e175);
    let _e177 = (*axis);
    let _e178 = (*from_2);
    start = dot(_e177, _e178);
    let _e180 = (*cosine);
    let _e181 = (*cosine);
    c2_ = (_e180 * _e181);
    let _e183 = along_2;
    let _e184 = along_2;
    let _e186 = c2_;
    a_5 = ((_e183 * _e184) - _e186);
    let _e188 = along_2;
    let _e189 = start;
    let _e191 = c2_;
    let _e192 = (*ray_6);
    let _e193 = (*from_2);
    b_2 = ((_e188 * _e189) - (_e191 * dot(_e192, _e193)));
    let _e197 = start;
    let _e198 = start;
    let _e200 = c2_;
    let _e201 = (*from_2);
    let _e202 = (*from_2);
    c_4 = ((_e197 * _e198) - (_e200 * dot(_e201, _e202)));
    let _e206 = a_5;
    if (abs(_e206) < 0.00001f) {
        let _e209 = a_5;
        a_5 = select(0.00001f, -0.00001f, (_e209 < 0f));
    }
    let _e212 = b_2;
    let _e213 = b_2;
    let _e215 = a_5;
    let _e216 = c_4;
    root = ((_e212 * _e213) - (_e215 * _e216));
    let _e219 = root;
    if (_e219 <= 0f) {
        let _e221 = a_5;
        let _e223 = (*span_1);
        return select(_e223, vec2<f32>(1f, 0f), vec2((_e221 < 0f)));
    }
    let _e226 = root;
    root = sqrt(_e226);
    let _e228 = b_2;
    let _e230 = root;
    let _e232 = a_5;
    first_2 = ((-(_e228) - _e230) / _e232);
    let _e234 = b_2;
    let _e236 = root;
    let _e238 = a_5;
    second = ((-(_e234) + _e236) / _e238);
    let _e240 = first_2;
    let _e241 = second;
    lo_1 = min(_e240, _e241);
    let _e243 = first_2;
    let _e244 = second;
    hi_1 = max(_e243, _e244);
    let _e246 = a_5;
    if (_e246 < 0f) {
        let _e248 = start;
        let _e249 = along_2;
        let _e251 = lo_1;
        let _e252 = hi_1;
        if ((_e248 + ((_e249 * 0.5f) * (_e251 + _e252))) > 0f) {
            let _e258 = (*span_1)[0u];
            let _e259 = lo_1;
            let _e262 = (*span_1)[1u];
            let _e263 = hi_1;
            local_6 = vec2<f32>(max(_e258, _e259), min(_e262, _e263));
        } else {
            local_6 = vec2<f32>(1f, 0f);
        }
        let _e266 = local_6;
        return _e266;
    }
    let _e267 = along_2;
    if (_e267 > 0f) {
        let _e270 = (*span_1)[0u];
        let _e271 = hi_1;
        let _e274 = (*span_1)[1u];
        local_7 = vec2<f32>(max(_e270, _e271), _e274);
    } else {
        let _e277 = (*span_1)[0u];
        let _e279 = (*span_1)[1u];
        let _e280 = lo_1;
        local_7 = vec2<f32>(_e277, min(_e279, _e280));
    }
    let _e283 = local_7;
    return _e283;
}

fn lampGlow_u0028_vf3_u003b_vf3_u003b_f1_u003b_vi2_u003b_f1_u003b_f1_u003b_vf4_u003b_vf4_u003b(eye_4: ptr<function, vec3<f32>>, ray_7: ptr<function, vec3<f32>>, limit_3: ptr<function, f32>, tile_3: ptr<function, vec2<i32>>, rainHaze: ptr<function, f32>, snowHaze: ptr<function, f32>, early: ptr<function, vec4<f32>>, late: ptr<function, vec4<f32>>) -> vec3<f32> {
    var grid_1: vec4<f32>;
    var slices_1: vec4<f32>;
    var g_2: f32;
    var sum_2: vec3<f32>;
    var slice_1: i32;
    var cluster_1: i32;
    var ranges_1: vec4<f32>;
    var param_83: i32;
    var entry_1: vec2<f32>;
    var local_8: vec2<f32>;
    var first_3: i32;
    var count_3: i32;
    var k_2: i32;
    var item_1: i32;
    var i_3: i32;
    var param_84: i32;
    var source_1: vec4<f32>;
    var param_85: i32;
    var from_3: vec3<f32>;
    var middle: f32;
    var r2_2: f32;
    var near2_: f32;
    var reach: f32;
    var span_2: vec2<f32>;
    var enter: f32;
    var home: i32;
    var local_9: i32;
    var settings_1: vec4<f32>;
    var param_86: i32;
    var intensity_1: vec4<f32>;
    var param_87: i32;
    var cone_1: vec4<f32>;
    var spot: bool;
    var param_88: i32;
    var param_89: vec2<f32>;
    var param_90: vec3<f32>;
    var param_91: vec3<f32>;
    var param_92: vec3<f32>;
    var param_93: f32;
    var h_2: f32;
    var a_6: f32;
    var b_3: f32;
    var total: f32;
    var n_2: i32;
    var x_2: f32;
    var indexable: array<f32, 5>;
    var t_4: f32;
    var d2_1: f32;
    var ratio_1: f32;
    var cosine_1: f32;
    var p_12: vec3<f32>;
    var light: f32;
    var angle_2: f32;
    var local_10: f32;
    var fog: f32;
    var param_94: vec3<f32>;
    var param_95: i32;
    var param_96: vec3<f32>;
    var param_97: i32;
    var eighth: f32;
    var part_1: i32;
    var before: f32;
    var local_11: f32;
    var local_12: f32;
    var after: f32;
    var local_13: f32;
    var thicker: f32;
    var indexable_1: array<f32, 5>;
    var param_98: vec3<f32>;
    var param_99: vec3<f32>;
    var param_100: f32;
    var param_101: f32;
    var param_102: f32;
    var phi_2379_: bool;

    let _e239 = unnamed.localLights[1i];
    grid_1 = _e239;
    let _e242 = unnamed.localLights[2i];
    slices_1 = _e242;
    let _e246 = unnamed_1.fogData[3i][2u];
    g_2 = _e246;
    sum_2 = vec3<f32>(0f, 0f, 0f);
    slice_1 = 0i;
    loop {
        let _e247 = slice_1;
        let _e249 = grid_1[2u];
        if (_e247 < i32(_e249)) {
            let _e252 = slice_1;
            let _e253 = (_e252 > 0i);
            phi_2379_ = _e253;
            if _e253 {
                let _e255 = slices_1[0u];
                let _e256 = slice_1;
                let _e259 = slices_1[1u];
                let _e263 = (*limit_3);
                phi_2379_ = ((_e255 * exp((f32(_e256) / _e259))) > _e263);
            }
            let _e266 = phi_2379_;
            if _e266 {
                break;
            }
            let _e267 = slice_1;
            let _e269 = grid_1[1u];
            let _e273 = (*tile_3)[1u];
            let _e276 = grid_1[0u];
            let _e280 = (*tile_3)[0u];
            cluster_1 = ((((_e267 * i32(_e269)) + _e273) * i32(_e276)) + _e280);
            let _e283 = grid_1[3u];
            let _e285 = cluster_1;
            param_83 = (i32(_e283) + (_e285 / 2i));
            let _e288 = lightTexel_u0028_i1_u003b((&param_83));
            ranges_1 = _e288;
            let _e289 = cluster_1;
            if ((_e289 & 1i) == 0i) {
                let _e292 = ranges_1;
                local_8 = _e292.xy;
            } else {
                let _e294 = ranges_1;
                local_8 = _e294.zw;
            }
            let _e296 = local_8;
            entry_1 = _e296;
            let _e298 = entry_1[0u];
            first_3 = i32(_e298);
            let _e301 = entry_1[1u];
            count_3 = i32(_e301);
            k_2 = 0i;
            loop {
                let _e303 = k_2;
                let _e304 = count_3;
                if (_e303 < _e304) {
                    let _e306 = first_3;
                    let _e307 = k_2;
                    item_1 = (_e306 + _e307);
                    let _e310 = slices_1[2u];
                    let _e312 = item_1;
                    param_84 = (i32(_e310) + (_e312 / 4i));
                    let _e315 = lightTexel_u0028_i1_u003b((&param_84));
                    let _e316 = item_1;
                    let _e317 = (_e316 & 3i);
                    i_3 = i32(select(select(select(_e315[0i], _e315[1i], (1i == _e317)), _e315[2i], (2i == _e317)), _e315[3i], (3i == _e317)));
                    let _e333 = i_3;
                    param_85 = (4i * _e333);
                    let _e335 = lightTexel_u0028_i1_u003b((&param_85));
                    source_1 = _e335;
                    let _e336 = (*eye_4);
                    let _e337 = source_1;
                    from_3 = (_e336 - _e337.xyz);
                    let _e340 = from_3;
                    let _e341 = (*ray_7);
                    middle = -(dot(_e340, _e341));
                    let _e345 = source_1[3u];
                    let _e347 = source_1[3u];
                    r2_2 = (_e345 * _e347);
                    let _e349 = from_3;
                    let _e350 = from_3;
                    let _e352 = middle;
                    let _e353 = middle;
                    near2_ = max((dot(_e349, _e350) - (_e352 * _e353)), 0f);
                    let _e357 = near2_;
                    let _e358 = r2_2;
                    if (_e357 >= _e358) {
                        continue;
                    }
                    let _e360 = r2_2;
                    let _e361 = near2_;
                    reach = sqrt((_e360 - _e361));
                    let _e364 = middle;
                    let _e365 = reach;
                    let _e368 = middle;
                    let _e369 = reach;
                    let _e371 = (*limit_3);
                    span_2 = vec2<f32>(max((_e364 - _e365), 0f), min((_e368 + _e369), _e371));
                    let _e375 = span_2[1u];
                    let _e377 = span_2[0u];
                    if (_e375 <= _e377) {
                        continue;
                    }
                    let _e380 = span_2[0u];
                    let _e382 = span_2[1u];
                    enter = mix(_e380, _e382, 0.001f);
                    let _e384 = enter;
                    let _e386 = slices_1[0u];
                    if (_e384 <= _e386) {
                        local_9 = 0i;
                    } else {
                        let _e388 = enter;
                        let _e390 = slices_1[0u];
                        let _e394 = slices_1[1u];
                        local_9 = i32(floor((log((_e388 / _e390)) * _e394)));
                    }
                    let _e398 = local_9;
                    home = _e398;
                    let _e399 = home;
                    let _e400 = slice_1;
                    if (_e399 != _e400) {
                        continue;
                    }
                    let _e402 = i_3;
                    param_86 = ((4i * _e402) + 3i);
                    let _e405 = lightTexel_u0028_i1_u003b((&param_86));
                    settings_1 = _e405;
                    let _e406 = i_3;
                    param_87 = ((4i * _e406) + 1i);
                    let _e409 = lightTexel_u0028_i1_u003b((&param_87));
                    intensity_1 = _e409;
                    cone_1 = vec4<f32>(0f, 0f, 0f, 0f);
                    let _e411 = settings_1[2u];
                    if (_e411 <= 0f) {
                        continue;
                    }
                    let _e414 = intensity_1[3u];
                    spot = (_e414 > 0.5f);
                    let _e416 = spot;
                    if _e416 {
                        let _e417 = i_3;
                        param_88 = ((4i * _e417) + 2i);
                        let _e420 = lightTexel_u0028_i1_u003b((&param_88));
                        cone_1 = _e420;
                        let _e422 = cone_1[3u];
                        if (_e422 > 0f) {
                            let _e424 = span_2;
                            param_89 = _e424;
                            let _e425 = from_3;
                            param_90 = _e425;
                            let _e426 = (*ray_7);
                            param_91 = _e426;
                            let _e427 = cone_1;
                            param_92 = _e427.xyz;
                            let _e430 = cone_1[3u];
                            param_93 = _e430;
                            let _e431 = clipCone_u0028_vf2_u003b_vf3_u003b_vf3_u003b_vf3_u003b_f1_u003b((&param_89), (&param_90), (&param_91), (&param_92), (&param_93));
                            span_2 = _e431;
                        }
                        let _e433 = span_2[1u];
                        let _e435 = span_2[0u];
                        if (_e433 <= _e435) {
                            continue;
                        }
                    }
                    let _e437 = near2_;
                    h_2 = max(sqrt(_e437), 0.1f);
                    let _e441 = span_2[0u];
                    let _e442 = middle;
                    let _e444 = h_2;
                    a_6 = atan(((_e441 - _e442) / _e444));
                    let _e448 = span_2[1u];
                    let _e449 = middle;
                    let _e451 = h_2;
                    b_3 = atan(((_e448 - _e449) / _e451));
                    total = 0f;
                    n_2 = 0i;
                    loop {
                        let _e454 = n_2;
                        if (_e454 < 5i) {
                            let _e456 = h_2;
                            let _e457 = a_6;
                            let _e458 = b_3;
                            let _e461 = b_3;
                            let _e462 = a_6;
                            let _e465 = n_2;
                            indexable = array<f32, 5>(-0.9061798f, -0.5384693f, 0f, 0.5384693f, 0.9061798f);
                            let _e467 = indexable[_e465];
                            x_2 = (_e456 * tan(((0.5f * (_e457 + _e458)) + ((0.5f * (_e461 - _e462)) * _e467))));
                            let _e472 = middle;
                            let _e473 = x_2;
                            t_4 = (_e472 + _e473);
                            let _e475 = near2_;
                            let _e476 = x_2;
                            let _e477 = x_2;
                            d2_1 = max((_e475 + (_e476 * _e477)), 0.00000001f);
                            let _e481 = d2_1;
                            let _e482 = r2_2;
                            ratio_1 = min((_e481 / _e482), 1f);
                            let _e485 = x_2;
                            let _e487 = d2_1;
                            cosine_1 = (-(_e485) * inverseSqrt(_e487));
                            let _e490 = (*eye_4);
                            let _e491 = (*ray_7);
                            let _e492 = t_4;
                            p_12 = (_e490 + (_e491 * _e492));
                            let _e495 = ratio_1;
                            let _e496 = ratio_1;
                            let _e499 = ratio_1;
                            let _e500 = ratio_1;
                            let _e504 = h_2;
                            let _e505 = h_2;
                            let _e507 = x_2;
                            let _e508 = x_2;
                            let _e512 = h_2;
                            let _e513 = d2_1;
                            light = ((((1f - (_e495 * _e496)) * (1f - (_e499 * _e500))) * ((_e504 * _e505) + (_e507 * _e508))) / (_e512 * max(_e513, 0.01f)));
                            let _e517 = spot;
                            if _e517 {
                                let _e518 = cone_1;
                                let _e520 = p_12;
                                let _e521 = source_1;
                                let _e525 = d2_1;
                                angle_2 = (dot(_e518.xyz, (_e520 - _e521.xyz)) * inverseSqrt(_e525));
                                let _e529 = settings_1[0u];
                                let _e531 = cone_1[3u];
                                if (_e529 > _e531) {
                                    let _e534 = cone_1[3u];
                                    let _e536 = settings_1[0u];
                                    let _e537 = angle_2;
                                    local_10 = smoothstep(_e534, _e536, _e537);
                                } else {
                                    let _e540 = cone_1[3u];
                                    let _e541 = angle_2;
                                    local_10 = step(_e540, _e541);
                                }
                                let _e543 = local_10;
                                let _e544 = light;
                                light = (_e544 * _e543);
                            }
                            let _e549 = unnamed_1.fogData[2i][3u];
                            let _e553 = unnamed_1.fogData[3i][1u];
                            let _e556 = p_12[1u];
                            let _e560 = unnamed_1.fogData[3i][0u];
                            fog = (_e549 * exp((-(_e553) * max((_e556 - _e560), 0f))));
                            let _e566 = (*rainHaze);
                            if (_e566 > 0f) {
                                let _e568 = (*rainHaze);
                                let _e569 = p_12;
                                param_94 = _e569;
                                param_95 = 0i;
                                let _e570 = airCover_u0028_vf3_u003b_i1_u003b((&param_94), (&param_95));
                                let _e573 = fog;
                                fog = (_e573 + (_e568 * (1f - _e570)));
                            }
                            let _e575 = (*snowHaze);
                            if (_e575 > 0f) {
                                let _e577 = (*snowHaze);
                                let _e578 = p_12;
                                param_96 = _e578;
                                param_97 = 1i;
                                let _e579 = airCover_u0028_vf3_u003b_i1_u003b((&param_96), (&param_97));
                                let _e582 = fog;
                                fog = (_e582 + (_e577 * (1f - _e579)));
                            }
                            let _e584 = t_4;
                            let _e586 = (*limit_3);
                            eighth = clamp(((8f * _e584) / _e586), 0f, 7.999f);
                            let _e589 = eighth;
                            part_1 = i32(_e589);
                            let _e591 = part_1;
                            if (_e591 == 0i) {
                                local_11 = 0f;
                            } else {
                                let _e593 = part_1;
                                if (_e593 <= 4i) {
                                    let _e595 = part_1;
                                    let _e598 = (*early)[(_e595 - 1i)];
                                    local_12 = _e598;
                                } else {
                                    let _e599 = part_1;
                                    let _e602 = (*late)[(_e599 - 5i)];
                                    local_12 = _e602;
                                }
                                let _e603 = local_12;
                                local_11 = _e603;
                            }
                            let _e604 = local_11;
                            before = _e604;
                            let _e605 = part_1;
                            if (_e605 < 4i) {
                                let _e607 = part_1;
                                let _e609 = (*early)[_e607];
                                local_13 = _e609;
                            } else {
                                let _e610 = part_1;
                                let _e613 = (*late)[(_e610 - 4i)];
                                local_13 = _e613;
                            }
                            let _e614 = local_13;
                            after = _e614;
                            let _e615 = before;
                            let _e616 = after;
                            let _e617 = eighth;
                            thicker = mix(_e615, _e616, fract(_e617));
                            let _e620 = n_2;
                            indexable_1 = array<f32, 5>(0.2369269f, 0.4786287f, 0.5688889f, 0.4786287f, 0.2369269f);
                            let _e622 = indexable_1[_e620];
                            let _e623 = light;
                            let _e625 = fog;
                            let _e627 = (*eye_4);
                            param_98 = _e627;
                            let _e628 = (*ray_7);
                            param_99 = _e628;
                            let _e629 = t_4;
                            param_100 = _e629;
                            let _e630 = fogDepth_u0028_vf3_u003b_vf3_u003b_f1_u003b((&param_98), (&param_99), (&param_100));
                            let _e632 = thicker;
                            let _e636 = g_2;
                            param_101 = _e636;
                            let _e637 = cosine_1;
                            param_102 = _e637;
                            let _e638 = phase_u0028_f1_u003b_f1_u003b((&param_101), (&param_102));
                            let _e640 = total;
                            total = (_e640 + ((((_e622 * _e623) * _e625) * exp((-(_e630) - _e632))) * _e638));
                            continue;
                        } else {
                            break;
                        }
                        continuing {
                            let _e642 = n_2;
                            n_2 = (_e642 + 1i);
                        }
                    }
                    let _e644 = intensity_1;
                    let _e647 = settings_1[2u];
                    let _e649 = total;
                    let _e652 = b_3;
                    let _e653 = a_6;
                    let _e656 = sum_2;
                    sum_2 = (_e656 + ((((_e644.xyz * _e647) * _e649) * 0.5f) * (_e652 - _e653)));
                    continue;
                } else {
                    break;
                }
                continuing {
                    let _e658 = k_2;
                    k_2 = (_e658 + 1i);
                }
            }
            continue;
        } else {
            break;
        }
        continuing {
            let _e660 = slice_1;
            slice_1 = (_e660 + 1i);
        }
    }
    let _e665 = unnamed_1.fogData[4i][1u];
    let _e668 = unnamed_1.fogData[2i];
    let _e671 = sum_2;
    return ((_e668.xyz * _e665) * _e671);
}

fn march_u0028_vf3_u003b_vf3_u003b_vf3_u003b_f1_u003b_f1_u003b_vi2_u003b_vf3_u003b_f1_u003b(eye_5: ptr<function, vec3<f32>>, ray_8: ptr<function, vec3<f32>>, l_3: ptr<function, vec3<f32>>, limit_4: ptr<function, f32>, offset: ptr<function, f32>, tile_4: ptr<function, vec2<i32>>, scattered: ptr<function, vec3<f32>>, transmittance: ptr<function, f32>) {
    var time_5: f32;
    var g_3: f32;
    var steps: i32;
    var volumes_1: i32;
    var clouds_2: bool;
    var sunPhase: f32;
    var local_14: f32;
    var param_103: f32;
    var param_104: f32;
    var sunlit: bool;
    var rainHaze_1: f32;
    var snowHaze_1: f32;
    var lamps: bool;
    var halos: bool;
    var covered_2: bool;
    var haze: f32;
    var param_105: vec3<f32>;
    var param_106: vec3<f32>;
    var param_107: f32;
    var param_108: vec3<f32>;
    var param_109: vec3<f32>;
    var param_110: f32;
    var param_111: vec2<i32>;
    var param_112: f32;
    var param_113: f32;
    var param_114: vec4<f32>;
    var param_115: vec4<f32>;
    var span_3: vec2<f32>;
    var param_116: vec3<f32>;
    var param_117: vec3<f32>;
    var param_118: f32;
    var param_119: i32;
    var even: f32;
    var crossed: f32;
    var extra: f32;
    var sparse: f32;
    var dense: f32;
    var local_15: f32;
    var enter_1: f32;
    var local_16: f32;
    var leave: f32;
    var early_1: vec4<f32>;
    var late_1: vec4<f32>;
    var thicker_1: f32;
    var k_3: i32;
    var share: f32;
    var t_5: f32;
    var dt: f32;
    var within: bool;
    var local_17: f32;
    var p_13: vec3<f32>;
    var fog_1: f32;
    var base: f32;
    var param_120: vec3<f32>;
    var param_121: i32;
    var param_122: vec3<f32>;
    var param_123: i32;
    var extinction: f32;
    var smoke: vec3<f32>;
    var v_4: i32;
    var density_1: f32;
    var param_124: i32;
    var param_125: vec3<f32>;
    var param_126: f32;
    var material: vec4<f32>;
    var sun_1: f32;
    var local_18: f32;
    var param_127: vec3<f32>;
    var param_128: vec3<f32>;
    var param_129: vec3<f32>;
    var param_130: f32;
    var param_131: vec4<f32>;
    var param_132: vec4<f32>;
    var light_1: vec3<f32>;
    var source_2: vec3<f32>;
    var param_133: vec3<f32>;
    var param_134: f32;
    var param_135: vec2<i32>;
    var param_136: vec3<f32>;
    var param_137: f32;
    var fade: f32;
    var passed: vec4<f32>;
    var param_138: vec3<f32>;
    var param_139: vec3<f32>;
    var param_140: f32;
    var param_141: vec2<i32>;
    var param_142: f32;
    var param_143: f32;
    var param_144: vec4<f32>;
    var param_145: vec4<f32>;
    var phi_2929_: bool;
    var phi_2961_: bool;
    var phi_2979_: bool;
    var phi_2991_: bool;
    var phi_3011_: bool;
    var phi_3012_: bool;
    var phi_3397_: bool;

    let _e257 = unnamed_1.fogData[0i][3u];
    time_5 = _e257;
    let _e261 = unnamed_1.fogData[3i][2u];
    g_3 = _e261;
    let _e265 = unnamed_1.fogData[4i][2u];
    steps = max(i32(_e265), 1i);
    let _e271 = unnamed_1.fogData[5i][3u];
    volumes_1 = i32(_e271);
    let _e276 = unnamed_1.fogData[6i][1u];
    let _e277 = (_e276 > 0f);
    phi_2929_ = _e277;
    if _e277 {
        let _e281 = unnamed_1.fogData[7i][3u];
        phi_2929_ = (_e281 > 0f);
    }
    let _e284 = phi_2929_;
    clouds_2 = _e284;
    let _e285 = (*l_3);
    let _e286 = (*l_3);
    if (dot(_e285, _e286) > 0f) {
        let _e292 = unnamed_1.fogData[4i][0u];
        local_14 = _e292;
    } else {
        local_14 = 0f;
    }
    let _e293 = local_14;
    let _e295 = (*ray_8);
    let _e296 = (*l_3);
    let _e298 = g_3;
    param_103 = _e298;
    param_104 = dot(_e295, _e296);
    let _e299 = phase_u0028_f1_u003b_f1_u003b((&param_103), (&param_104));
    sunPhase = ((3.1415927f * _e293) * _e299);
    let _e301 = sunPhase;
    let _e302 = (_e301 > 0f);
    phi_2961_ = _e302;
    if _e302 {
        let _e305 = unnamed_1.fogData[48i];
        phi_2961_ = any((_e305.xyz > vec3<f32>(0f, 0f, 0f)));
    }
    let _e310 = phi_2961_;
    sunlit = _e310;
    let _e314 = unnamed.weatherData[0i][3u];
    rainHaze_1 = (0.012f * _e314);
    let _e319 = unnamed.weatherData[2i][2u];
    snowHaze_1 = (0.03f * _e319);
    let _e324 = unnamed_1.fogData[4i][1u];
    let _e325 = (_e324 > 0f);
    phi_2979_ = _e325;
    if _e325 {
        let _e329 = unnamed.localLights[0i][0u];
        phi_2979_ = (_e329 > 0.5f);
    }
    let _e332 = phi_2979_;
    lamps = _e332;
    let _e333 = lamps;
    phi_2991_ = _e333;
    if _e333 {
        let _e337 = unnamed_1.fogData[2i][3u];
        let _e338 = rainHaze_1;
        let _e340 = snowHaze_1;
        phi_2991_ = (((_e337 + _e338) + _e340) > 0f);
    }
    let _e344 = phi_2991_;
    halos = _e344;
    let _e345 = rainHaze_1;
    let _e346 = snowHaze_1;
    let _e348 = ((_e345 + _e346) > 0f);
    phi_3012_ = _e348;
    if _e348 {
        let _e352 = unnamed.weatherData[1i][3u];
        let _e353 = (_e352 > 0f);
        phi_3011_ = _e353;
        if !(_e353) {
            let _e358 = unnamed.rainMap[2i][2u];
            let _e362 = unnamed.rainMap[2i][3u];
            phi_3011_ = ((_e358 + _e362) > 0.5f);
        }
        let _e366 = phi_3011_;
        phi_3012_ = _e366;
    }
    let _e368 = phi_3012_;
    covered_2 = _e368;
    let _e369 = sunlit;
    let _e371 = volumes_1;
    let _e374 = covered_2;
    if ((!(_e369) && (_e371 == 0i)) && !(_e374)) {
        let _e377 = rainHaze_1;
        let _e378 = snowHaze_1;
        haze = (_e377 + _e378);
        let _e380 = (*eye_5);
        param_105 = _e380;
        let _e381 = (*ray_8);
        param_106 = _e381;
        let _e382 = (*limit_4);
        param_107 = _e382;
        let _e383 = fogDepth_u0028_vf3_u003b_vf3_u003b_f1_u003b((&param_105), (&param_106), (&param_107));
        let _e385 = haze;
        let _e386 = (*limit_4);
        (*transmittance) = exp((-(_e383) - (_e385 * _e386)));
        let _e392 = unnamed_1.fogData[2i];
        let _e396 = unnamed_1.fogData[5i];
        let _e399 = (*transmittance);
        (*scattered) = ((_e392.xyz * _e396.xyz) * (1f - _e399));
        let _e402 = halos;
        if _e402 {
            let _e403 = haze;
            let _e404 = (*limit_4);
            let _e407 = haze;
            let _e408 = (*limit_4);
            let _e411 = (*eye_5);
            param_108 = _e411;
            let _e412 = (*ray_8);
            param_109 = _e412;
            let _e413 = (*limit_4);
            param_110 = _e413;
            let _e414 = (*tile_4);
            param_111 = _e414;
            let _e415 = rainHaze_1;
            param_112 = _e415;
            let _e416 = snowHaze_1;
            param_113 = _e416;
            param_114 = (vec4<f32>(0.125f, 0.25f, 0.375f, 0.5f) * (_e403 * _e404));
            param_115 = (vec4<f32>(0.625f, 0.75f, 0.875f, 1f) * (_e407 * _e408));
            let _e417 = lampGlow_u0028_vf3_u003b_vf3_u003b_f1_u003b_vi2_u003b_f1_u003b_f1_u003b_vf4_u003b_vf4_u003b((&param_108), (&param_109), (&param_110), (&param_111), (&param_112), (&param_113), (&param_114), (&param_115));
            let _e418 = (*scattered);
            (*scattered) = (_e418 + _e417);
        }
        return;
    }
    let _e420 = (*eye_5);
    param_116 = _e420;
    let _e421 = (*ray_8);
    param_117 = _e421;
    let _e422 = (*limit_4);
    param_118 = _e422;
    let _e423 = volumes_1;
    param_119 = _e423;
    let _e424 = boxSpan_u0028_vf3_u003b_vf3_u003b_f1_u003b_i1_u003b((&param_116), (&param_117), (&param_118), (&param_119));
    span_3 = _e424;
    let _e425 = (*limit_4);
    let _e426 = steps;
    even = (_e425 / f32(_e426));
    let _e430 = span_3[1u];
    let _e432 = span_3[0u];
    crossed = max((_e430 - _e432), 0f);
    let _e435 = crossed;
    let _e436 = (*limit_4);
    let _e440 = crossed;
    let _e442 = crossed;
    let _e443 = even;
    extra = (((0.5f * (1f - (_e435 / _e436))) * _e440) / (_e442 + _e443));
    let _e446 = extra;
    let _e448 = (*limit_4);
    sparse = ((1f - _e446) / _e448);
    let _e450 = crossed;
    if (_e450 > 0f) {
        let _e452 = sparse;
        let _e453 = extra;
        let _e454 = crossed;
        local_15 = (_e452 + (_e453 / _e454));
    } else {
        let _e457 = sparse;
        local_15 = _e457;
    }
    let _e458 = local_15;
    dense = _e458;
    let _e459 = crossed;
    if (_e459 > 0f) {
        let _e462 = span_3[0u];
        let _e463 = sparse;
        local_16 = (_e462 * _e463);
    } else {
        local_16 = 2f;
    }
    let _e465 = local_16;
    enter_1 = _e465;
    let _e466 = enter_1;
    let _e467 = crossed;
    let _e468 = dense;
    leave = (_e466 + (_e467 * _e468));
    (*scattered) = vec3<f32>(0f, 0f, 0f);
    (*transmittance) = 1f;
    early_1 = vec4<f32>(0f, 0f, 0f, 0f);
    late_1 = vec4<f32>(0f, 0f, 0f, 0f);
    thicker_1 = 0f;
    k_3 = 0i;
    loop {
        let _e471 = k_3;
        if (_e471 < 256i) {
            let _e473 = k_3;
            let _e474 = steps;
            if (_e473 >= _e474) {
                break;
            }
            let _e476 = k_3;
            let _e478 = (*offset);
            let _e480 = steps;
            share = ((f32(_e476) + _e478) / f32(_e480));
            let _e483 = share;
            let _e484 = sparse;
            t_5 = (_e483 / _e484);
            let _e486 = even;
            dt = _e486;
            let _e487 = extra;
            if (_e487 > 0f) {
                let _e489 = share;
                let _e490 = enter_1;
                let _e492 = share;
                let _e493 = leave;
                within = ((_e489 >= _e490) && (_e492 < _e493));
                let _e496 = share;
                let _e497 = enter_1;
                if (_e496 >= _e497) {
                    let _e499 = within;
                    if _e499 {
                        let _e501 = span_3[0u];
                        let _e502 = share;
                        let _e503 = enter_1;
                        let _e505 = dense;
                        local_17 = (_e501 + ((_e502 - _e503) / _e505));
                    } else {
                        let _e509 = span_3[1u];
                        let _e510 = share;
                        let _e511 = leave;
                        let _e513 = sparse;
                        local_17 = (_e509 + ((_e510 - _e511) / _e513));
                    }
                    let _e516 = local_17;
                    t_5 = _e516;
                }
                let _e517 = steps;
                let _e519 = within;
                let _e520 = dense;
                let _e521 = sparse;
                dt = (1f / (f32(_e517) * select(_e521, _e520, _e519)));
            }
            let _e525 = (*eye_5);
            let _e526 = (*ray_8);
            let _e527 = t_5;
            p_13 = (_e525 + (_e526 * _e527));
            let _e533 = unnamed_1.fogData[2i][3u];
            let _e537 = unnamed_1.fogData[3i][1u];
            let _e540 = p_13[1u];
            let _e544 = unnamed_1.fogData[3i][0u];
            fog_1 = (_e533 * exp((-(_e537) * max((_e540 - _e544), 0f))));
            let _e550 = fog_1;
            base = _e550;
            let _e551 = rainHaze_1;
            if (_e551 > 0f) {
                let _e553 = rainHaze_1;
                let _e554 = p_13;
                param_120 = _e554;
                param_121 = 0i;
                let _e555 = airCover_u0028_vf3_u003b_i1_u003b((&param_120), (&param_121));
                let _e558 = fog_1;
                fog_1 = (_e558 + (_e553 * (1f - _e555)));
            }
            let _e560 = snowHaze_1;
            if (_e560 > 0f) {
                let _e562 = snowHaze_1;
                let _e563 = p_13;
                param_122 = _e563;
                param_123 = 1i;
                let _e564 = airCover_u0028_vf3_u003b_i1_u003b((&param_122), (&param_123));
                let _e567 = fog_1;
                fog_1 = (_e567 + (_e562 * (1f - _e564)));
            }
            let _e569 = fog_1;
            extinction = _e569;
            smoke = vec3<f32>(0f, 0f, 0f);
            v_4 = 0i;
            loop {
                let _e570 = v_4;
                if (_e570 < 8i) {
                    let _e572 = v_4;
                    let _e573 = volumes_1;
                    if (_e572 >= _e573) {
                        break;
                    }
                    let _e575 = v_4;
                    param_124 = _e575;
                    let _e576 = p_13;
                    param_125 = _e576;
                    let _e577 = time_5;
                    param_126 = _e577;
                    let _e578 = volumeDensity_u0028_i1_u003b_vf3_u003b_f1_u003b((&param_124), (&param_125), (&param_126));
                    density_1 = _e578;
                    let _e579 = density_1;
                    if (_e579 <= 0f) {
                        continue;
                    }
                    let _e581 = v_4;
                    let _e587 = unnamed_1.fogData[((8i + (5i * _e581)) + 1i)];
                    material = _e587;
                    let _e588 = density_1;
                    let _e589 = extinction;
                    extinction = (_e589 + _e588);
                    let _e591 = material;
                    let _e593 = density_1;
                    let _e595 = smoke;
                    smoke = (_e595 + (_e591.xyz * _e593));
                    continue;
                } else {
                    break;
                }
                continuing {
                    let _e597 = v_4;
                    v_4 = (_e597 + 1i);
                }
            }
            let _e599 = extinction;
            if (_e599 <= 0.0000001f) {
                continue;
            }
            let _e601 = sunlit;
            if _e601 {
                let _e602 = p_13;
                param_127 = _e602;
                let _e603 = sunShadow_u0028_vf3_u003b((&param_127));
                local_18 = _e603;
            } else {
                local_18 = 0f;
            }
            let _e604 = local_18;
            sun_1 = _e604;
            let _e605 = clouds_2;
            let _e606 = sun_1;
            if (_e605 && (_e606 > 0f)) {
                let _e609 = p_13;
                param_128 = _e609;
                let _e610 = (*l_3);
                param_129 = _e610;
                let _e611 = time_5;
                param_130 = _e611;
                let _e614 = unnamed_1.fogData[6i];
                param_131 = _e614;
                let _e617 = unnamed_1.fogData[7i];
                param_132 = _e617;
                let _e618 = cloudShadow_u0028_vf3_u003b_vf3_u003b_f1_u003b_vf4_u003b_vf4_u003b((&param_128), (&param_129), (&param_130), (&param_131), (&param_132));
                let _e619 = sun_1;
                sun_1 = (_e619 * _e618);
            }
            let _e621 = sunPhase;
            let _e622 = sun_1;
            let _e626 = unnamed_1.fogData[48i];
            let _e631 = unnamed_1.fogData[5i];
            light_1 = ((_e626.xyz * (_e621 * _e622)) + _e631.xyz);
            let _e636 = unnamed_1.fogData[2i];
            let _e638 = fog_1;
            let _e640 = smoke;
            let _e642 = light_1;
            source_2 = (((_e636.xyz * _e638) + _e640) * _e642);
            let _e644 = lamps;
            phi_3397_ = _e644;
            if _e644 {
                let _e645 = smoke;
                phi_3397_ = any((_e645 > vec3<f32>(0f, 0f, 0f)));
            }
            let _e649 = phi_3397_;
            if _e649 {
                let _e650 = smoke;
                let _e654 = unnamed_1.fogData[4i][1u];
                let _e656 = p_13;
                param_133 = _e656;
                let _e657 = t_5;
                param_134 = _e657;
                let _e658 = (*tile_4);
                param_135 = _e658;
                let _e659 = (*ray_8);
                param_136 = _e659;
                let _e660 = g_3;
                param_137 = _e660;
                let _e661 = localScatter_u0028_vf3_u003b_f1_u003b_vi2_u003b_vf3_u003b_f1_u003b((&param_133), (&param_134), (&param_135), (&param_136), (&param_137));
                let _e663 = source_2;
                source_2 = (_e663 + ((_e650 * _e654) * _e661));
            }
            let _e665 = extinction;
            let _e667 = dt;
            fade = exp((-(_e665) * _e667));
            let _e670 = (*transmittance);
            let _e671 = source_2;
            let _e673 = fade;
            let _e676 = extinction;
            let _e679 = (*scattered);
            (*scattered) = (_e679 + (((_e671 * _e670) * (1f - _e673)) / vec3(_e676)));
            let _e681 = fade;
            let _e682 = (*transmittance);
            (*transmittance) = (_e682 * _e681);
            let _e684 = extinction;
            let _e685 = base;
            let _e687 = dt;
            let _e689 = thicker_1;
            thicker_1 = (_e689 + ((_e684 - _e685) * _e687));
            let _e691 = t_5;
            let _e692 = dt;
            passed = vec4((_e691 + (0.5f * _e692)));
            let _e696 = early_1;
            let _e697 = thicker_1;
            let _e699 = (*limit_4);
            let _e701 = passed;
            early_1 = select(_e696, vec4(_e697), ((vec4<f32>(0.125f, 0.25f, 0.375f, 0.5f) * _e699) >= _e701));
            let _e704 = late_1;
            let _e705 = thicker_1;
            let _e707 = (*limit_4);
            let _e709 = passed;
            late_1 = select(_e704, vec4(_e705), ((vec4<f32>(0.625f, 0.75f, 0.875f, 2f) * _e707) >= _e709));
            continue;
        } else {
            break;
        }
        continuing {
            let _e712 = k_3;
            k_3 = (_e712 + 1i);
        }
    }
    let _e714 = halos;
    if _e714 {
        let _e715 = (*eye_5);
        param_138 = _e715;
        let _e716 = (*ray_8);
        param_139 = _e716;
        let _e717 = (*limit_4);
        param_140 = _e717;
        let _e718 = (*tile_4);
        param_141 = _e718;
        let _e719 = rainHaze_1;
        param_142 = _e719;
        let _e720 = snowHaze_1;
        param_143 = _e720;
        let _e721 = early_1;
        param_144 = _e721;
        let _e722 = late_1;
        param_145 = _e722;
        let _e723 = lampGlow_u0028_vf3_u003b_vf3_u003b_f1_u003b_vi2_u003b_f1_u003b_f1_u003b_vf4_u003b_vf4_u003b((&param_138), (&param_139), (&param_140), (&param_141), (&param_142), (&param_143), (&param_144), (&param_145));
        let _e724 = (*scattered);
        (*scattered) = (_e724 + _e723);
    }
    return;
}

fn sameBoxes_u0028_vf3_u003b_vf3_u003b_f1_u003b_vf4_u003b(eye_6: ptr<function, vec3<f32>>, ray_9: ptr<function, vec3<f32>>, limit_5: ptr<function, f32>, other: ptr<function, vec4<f32>>) -> bool {
    var volumes_2: i32;
    var v_5: i32;
    var a_7: vec2<f32>;
    var param_146: i32;
    var param_147: vec3<f32>;
    var param_148: vec3<f32>;
    var param_149: f32;
    var b_4: vec2<f32>;
    var param_150: i32;
    var param_151: vec3<f32>;
    var param_152: vec3<f32>;
    var param_153: f32;
    var phi_3636_: bool;
    var phi_3653_: bool;

    let _e175 = unnamed_1.fogData[5i][3u];
    volumes_2 = i32(_e175);
    v_5 = 0i;
    loop {
        let _e177 = v_5;
        if (_e177 < 8i) {
            let _e179 = v_5;
            let _e180 = volumes_2;
            if (_e179 >= _e180) {
                break;
            }
            let _e182 = v_5;
            let _e189 = unnamed_1.fogData[((8i + (5i * _e182)) + 4i)][0u];
            if (_e189 <= 0f) {
                continue;
            }
            let _e191 = v_5;
            param_146 = _e191;
            let _e192 = (*eye_6);
            param_147 = _e192;
            let _e193 = (*ray_9);
            param_148 = _e193;
            let _e194 = (*limit_5);
            param_149 = _e194;
            let _e195 = boxPart_u0028_i1_u003b_vf3_u003b_vf3_u003b_f1_u003b((&param_146), (&param_147), (&param_148), (&param_149));
            a_7 = _e195;
            let _e196 = v_5;
            param_150 = _e196;
            let _e197 = (*eye_6);
            param_151 = _e197;
            let _e198 = (*other);
            param_152 = _e198.xyz;
            let _e201 = (*other)[3u];
            param_153 = _e201;
            let _e202 = boxPart_u0028_i1_u003b_vf3_u003b_vf3_u003b_f1_u003b((&param_150), (&param_151), (&param_152), (&param_153));
            b_4 = _e202;
            let _e204 = a_7[1u];
            let _e206 = a_7[0u];
            let _e207 = (_e204 <= _e206);
            phi_3636_ = _e207;
            if _e207 {
                let _e209 = b_4[1u];
                let _e211 = b_4[0u];
                phi_3636_ = (_e209 <= _e211);
            }
            let _e214 = phi_3636_;
            if _e214 {
                continue;
            }
            let _e216 = a_7[1u];
            let _e218 = a_7[0u];
            let _e219 = (_e216 <= _e218);
            phi_3653_ = _e219;
            if !(_e219) {
                let _e222 = b_4[1u];
                let _e224 = b_4[0u];
                phi_3653_ = (_e222 <= _e224);
            }
            let _e227 = phi_3653_;
            if _e227 {
                return false;
            }
            let _e229 = a_7[0u];
            let _e231 = b_4[0u];
            let _e235 = a_7[1u];
            let _e237 = b_4[1u];
            let _e241 = v_5;
            let _e248 = unnamed_1.fogData[((8i + (5i * _e241)) + 1i)][3u];
            if ((max(abs((_e229 - _e231)), abs((_e235 - _e237))) * _e248) > 0.05f) {
                return false;
            }
            continue;
        } else {
            break;
        }
        continuing {
            let _e251 = v_5;
            v_5 = (_e251 + 1i);
        }
    }
    return true;
}

fn densest_u0028_vf3_u003b_vf3_u003b_f1_u003b_f1_u003b(eye_7: ptr<function, vec3<f32>>, ray_10: ptr<function, vec3<f32>>, near_1: ptr<function, f32>, far_1: ptr<function, f32>) -> f32 {
    var low: f32;
    var sum_3: f32;
    var volumes_3: i32;
    var v_6: i32;
    var part_2: vec2<f32>;
    var param_154: i32;
    var param_155: vec3<f32>;
    var param_156: vec3<f32>;
    var param_157: f32;
    var sphere_1: vec4<f32>;
    var local_19: vec3<f32>;
    var middle_1: f32;
    var r2_3: f32;
    var inside_3: f32;
    var reach_1: f32;
    var depth_2: f32;
    var phi_3838_: bool;

    let _e177 = (*eye_7)[1u];
    let _e179 = (*ray_10)[1u];
    let _e180 = (*near_1);
    let _e184 = (*eye_7)[1u];
    let _e186 = (*ray_10)[1u];
    let _e187 = (*far_1);
    low = min((_e177 + (_e179 * _e180)), (_e184 + (_e186 * _e187)));
    let _e194 = unnamed_1.fogData[2i][3u];
    let _e198 = unnamed_1.fogData[3i][1u];
    let _e200 = low;
    let _e204 = unnamed_1.fogData[3i][0u];
    let _e213 = unnamed.weatherData[0i][3u];
    let _e219 = unnamed.weatherData[2i][2u];
    sum_3 = (((_e194 * exp((-(_e198) * max((_e200 - _e204), 0f)))) + (0.012f * _e213)) + (0.03f * _e219));
    let _e225 = unnamed_1.fogData[5i][3u];
    volumes_3 = i32(_e225);
    v_6 = 0i;
    loop {
        let _e227 = v_6;
        if (_e227 < 8i) {
            let _e229 = v_6;
            let _e230 = volumes_3;
            if (_e229 >= _e230) {
                break;
            }
            let _e232 = v_6;
            let _e239 = unnamed_1.fogData[((8i + (5i * _e232)) + 4i)][0u];
            if (_e239 > 0f) {
                let _e241 = v_6;
                param_154 = _e241;
                let _e242 = (*eye_7);
                param_155 = _e242;
                let _e243 = (*ray_10);
                param_156 = _e243;
                let _e244 = (*far_1);
                param_157 = _e244;
                let _e245 = boxPart_u0028_i1_u003b_vf3_u003b_vf3_u003b_f1_u003b((&param_154), (&param_155), (&param_156), (&param_157));
                part_2 = _e245;
                let _e247 = part_2[1u];
                let _e249 = part_2[0u];
                let _e250 = (*near_1);
                if (_e247 > max(_e249, _e250)) {
                    let _e253 = v_6;
                    let _e260 = unnamed_1.fogData[((8i + (5i * _e253)) + 1i)][3u];
                    let _e262 = sum_3;
                    sum_3 = (_e262 + (1.7f * _e260));
                }
                continue;
            }
            let _e264 = v_6;
            let _e270 = unnamed_1.fogData[((8i + (5i * _e264)) + 0i)];
            sphere_1 = _e270;
            let _e271 = sphere_1;
            let _e273 = (*eye_7);
            local_19 = (_e271.xyz - _e273);
            let _e275 = local_19;
            let _e276 = (*ray_10);
            middle_1 = dot(_e275, _e276);
            let _e279 = sphere_1[3u];
            let _e281 = sphere_1[3u];
            r2_3 = (_e279 * _e281);
            let _e283 = r2_3;
            let _e284 = local_19;
            let _e285 = local_19;
            let _e287 = middle_1;
            let _e288 = middle_1;
            inside_3 = (_e283 - (dot(_e284, _e285) - (_e287 * _e288)));
            let _e292 = inside_3;
            if (_e292 <= 0f) {
                continue;
            }
            let _e294 = inside_3;
            reach_1 = sqrt(_e294);
            let _e296 = inside_3;
            let _e297 = r2_3;
            depth_2 = (_e296 / _e297);
            let _e299 = middle_1;
            let _e300 = reach_1;
            let _e302 = (*far_1);
            let _e303 = ((_e299 - _e300) < _e302);
            phi_3838_ = _e303;
            if _e303 {
                let _e304 = middle_1;
                let _e305 = reach_1;
                let _e307 = (*near_1);
                phi_3838_ = ((_e304 + _e305) > _e307);
            }
            let _e310 = phi_3838_;
            if _e310 {
                let _e311 = depth_2;
                let _e313 = depth_2;
                let _e315 = v_6;
                let _e322 = unnamed_1.fogData[((8i + (5i * _e315)) + 1i)][3u];
                let _e324 = sum_3;
                sum_3 = (_e324 + (((1.7f * _e311) * _e313) * _e322));
            }
            continue;
        } else {
            break;
        }
        continuing {
            let _e326 = v_6;
            v_6 = (_e326 + 1i);
        }
    }
    let _e328 = sum_3;
    return _e328;
}

fn ndcAt_u0028_vf2_u003b_vi2_u003b(position: ptr<function, vec2<f32>>, size_1: ptr<function, vec2<i32>>) -> vec2<f32> {
    var ndc: vec2<f32>;

    let _e159 = (*position);
    let _e160 = (*size_1);
    ndc = (((_e159 / vec2<f32>(_e160)) * 2f) - vec2(1f));
    let _e167 = ndc[1u];
    ndc[1u] = -(_e167);
    let _e170 = ndc;
    return _e170;
}

fn marchedRay_u0028_vi2_u003b_vi2_u003b(at_2: ptr<function, vec2<i32>>, size_2: ptr<function, vec2<i32>>) -> vec4<f32> {
    var texel_1: vec2<i32>;
    var hit: vec4<f32>;
    var param_158: vec2<f32>;
    var param_159: vec2<i32>;
    var path: vec3<f32>;
    var dist_1: f32;
    var local_20: vec4<f32>;

    let _e165 = (*at_2);
    texel_1 = (vec2(2i) * _e165);
    let _e170 = unnamed_1.fogMatrices[0i];
    let _e171 = texel_1;
    param_158 = (vec2<f32>(_e171) + vec2(1f));
    let _e175 = (*size_2);
    param_159 = _e175;
    let _e176 = ndcAt_u0028_vf2_u003b_vi2_u003b((&param_158), (&param_159));
    let _e177 = texel_1;
    let _e178 = textureLoad(sceneDepthTexture, _e177, 0i);
    hit = (_e170 * vec4<f32>(_e176.x, _e176.y, _e178.x, 1f));
    let _e184 = hit;
    let _e187 = hit[3u];
    let _e192 = unnamed_1.fogData[0i];
    path = ((_e184.xyz / vec3(_e187)) - _e192.xyz);
    let _e195 = path;
    dist_1 = length(_e195);
    let _e197 = dist_1;
    let _e199 = dist_1;
    if ((_e197 > 0.00001f) && (_e199 < 1000000000000000000000000000000f)) {
        let _e202 = path;
        let _e203 = dist_1;
        let _e205 = (_e202 / vec3(_e203));
        let _e206 = dist_1;
        let _e210 = unnamed_1.fogData[3i][3u];
        local_20 = vec4<f32>(_e205.x, _e205.y, _e205.z, min(_e206, _e210));
    } else {
        local_20 = vec4<f32>(0f, 0f, 0f, 0f);
    }
    let _e216 = local_20;
    return _e216;
}

fn blendMarched_u0028_vi2_u003b_vi2_u003b_vf3_u003b_vf3_u003b_f1_u003b_vf4_u003b(texel_2: ptr<function, vec2<i32>>, size_3: ptr<function, vec2<i32>>, eye_8: ptr<function, vec3<f32>>, ray_11: ptr<function, vec3<f32>>, limit_6: ptr<function, f32>, fog_2: ptr<function, vec4<f32>>) -> bool {
    var last: vec2<i32>;
    var first_4: vec2<i32>;
    var f_2: vec2<f32>;
    var weights: vec4<f32>;
    var across_1: vec2<i32>;
    var right: vec2<i32>;
    var below: vec2<i32>;
    var a_8: vec4<f32>;
    var param_160: vec2<i32>;
    var param_161: vec2<i32>;
    var b_5: vec4<f32>;
    var param_162: vec2<i32>;
    var param_163: vec2<i32>;
    var c_5: vec4<f32>;
    var param_164: vec2<i32>;
    var param_165: vec2<i32>;
    var d_1: vec4<f32>;
    var param_166: vec2<i32>;
    var param_167: vec2<i32>;
    var ends: vec4<f32>;
    var near_2: f32;
    var far_2: f32;
    var density_2: f32;
    var param_168: vec3<f32>;
    var param_169: vec3<f32>;
    var param_170: f32;
    var param_171: f32;
    var param_172: vec3<f32>;
    var param_173: vec3<f32>;
    var param_174: f32;
    var param_175: vec4<f32>;
    var param_176: vec3<f32>;
    var param_177: vec3<f32>;
    var param_178: f32;
    var param_179: vec4<f32>;
    var param_180: vec3<f32>;
    var param_181: vec3<f32>;
    var param_182: f32;
    var param_183: vec4<f32>;
    var param_184: vec3<f32>;
    var param_185: vec3<f32>;
    var param_186: f32;
    var param_187: vec4<f32>;
    var sum_4: f32;
    var phi_4016_: bool;

    let _e206 = (*size_3);
    last = ((_e206 - vec2(1i)) >> vec2<u32>(vec2(1i)));
    let _e212 = (*texel_2);
    first_4 = ((_e212 - vec2(1i)) >> vec2<u32>(vec2(1i)));
    let _e218 = (*texel_2);
    f_2 = (vec2(0.75f) - (vec2<f32>((_e218 & vec2(1i))) * 0.5f));
    let _e226 = f_2[0u];
    let _e229 = f_2[1u];
    let _e233 = f_2[0u];
    let _e235 = f_2[1u];
    let _e239 = f_2[0u];
    let _e242 = f_2[1u];
    let _e245 = f_2[0u];
    let _e247 = f_2[1u];
    weights = vec4<f32>(((1f - _e226) * (1f - _e229)), (_e233 * (1f - _e235)), ((1f - _e239) * _e242), (_e245 * _e247));
    let _e250 = first_4;
    let _e253 = last;
    across_1 = min((_e250 + vec2(1i)), _e253);
    let _e255 = first_4;
    first_4 = max(_e255, vec2<i32>(0i, 0i));
    let _e258 = across_1[0u];
    let _e260 = first_4[1u];
    right = vec2<i32>(_e258, _e260);
    let _e263 = first_4[0u];
    let _e265 = across_1[1u];
    below = vec2<i32>(_e263, _e265);
    let _e267 = first_4;
    param_160 = _e267;
    let _e268 = (*size_3);
    param_161 = _e268;
    let _e269 = marchedRay_u0028_vi2_u003b_vi2_u003b((&param_160), (&param_161));
    a_8 = _e269;
    let _e270 = right;
    param_162 = _e270;
    let _e271 = (*size_3);
    param_163 = _e271;
    let _e272 = marchedRay_u0028_vi2_u003b_vi2_u003b((&param_162), (&param_163));
    b_5 = _e272;
    let _e273 = below;
    param_164 = _e273;
    let _e274 = (*size_3);
    param_165 = _e274;
    let _e275 = marchedRay_u0028_vi2_u003b_vi2_u003b((&param_164), (&param_165));
    c_5 = _e275;
    let _e276 = across_1;
    param_166 = _e276;
    let _e277 = (*size_3);
    param_167 = _e277;
    let _e278 = marchedRay_u0028_vi2_u003b_vi2_u003b((&param_166), (&param_167));
    d_1 = _e278;
    let _e280 = a_8[3u];
    let _e282 = b_5[3u];
    let _e284 = c_5[3u];
    let _e286 = d_1[3u];
    ends = vec4<f32>(_e280, _e282, _e284, _e286);
    let _e288 = (*limit_6);
    let _e290 = ends[0u];
    let _e292 = ends[1u];
    let _e295 = ends[2u];
    let _e297 = ends[3u];
    near_2 = min(_e288, min(min(_e290, _e292), min(_e295, _e297)));
    let _e301 = (*limit_6);
    let _e303 = ends[0u];
    let _e305 = ends[1u];
    let _e308 = ends[2u];
    let _e310 = ends[3u];
    far_2 = max(_e301, max(max(_e303, _e305), max(_e308, _e310)));
    let _e314 = (*eye_8);
    param_168 = _e314;
    let _e315 = (*ray_11);
    param_169 = _e315;
    let _e316 = near_2;
    param_170 = _e316;
    let _e317 = far_2;
    param_171 = _e317;
    let _e318 = densest_u0028_vf3_u003b_vf3_u003b_f1_u003b_f1_u003b((&param_168), (&param_169), (&param_170), (&param_171));
    density_2 = _e318;
    let _e319 = far_2;
    let _e320 = near_2;
    let _e322 = density_2;
    let _e324 = (((_e319 - _e320) * _e322) > 0.25f);
    phi_4016_ = _e324;
    if !(_e324) {
        let _e326 = weights;
        let _e327 = ends;
        let _e329 = (*limit_6);
        let _e332 = density_2;
        phi_4016_ = ((abs((dot(_e326, _e327) - _e329)) * _e332) > 0.02f);
    }
    let _e336 = phi_4016_;
    if _e336 {
        let _e337 = ends;
        let _e338 = (*limit_6);
        let _e342 = density_2;
        let _e346 = weights;
        weights = (_e346 * select(vec4<f32>(0f, 0f, 0f, 0f), vec4<f32>(1f, 1f, 1f, 1f), ((abs((_e337 - vec4(_e338))) * _e342) <= vec4<f32>(0.02f, 0.02f, 0.02f, 0.02f))));
    }
    let _e351 = unnamed_1.fogData[5i][3u];
    if (_e351 > 0f) {
        let _e353 = (*eye_8);
        param_172 = _e353;
        let _e354 = (*ray_11);
        param_173 = _e354;
        let _e355 = (*limit_6);
        param_174 = _e355;
        let _e356 = a_8;
        param_175 = _e356;
        let _e357 = sameBoxes_u0028_vf3_u003b_vf3_u003b_f1_u003b_vf4_u003b((&param_172), (&param_173), (&param_174), (&param_175));
        let _e359 = (*eye_8);
        param_176 = _e359;
        let _e360 = (*ray_11);
        param_177 = _e360;
        let _e361 = (*limit_6);
        param_178 = _e361;
        let _e362 = b_5;
        param_179 = _e362;
        let _e363 = sameBoxes_u0028_vf3_u003b_vf3_u003b_f1_u003b_vf4_u003b((&param_176), (&param_177), (&param_178), (&param_179));
        let _e365 = (*eye_8);
        param_180 = _e365;
        let _e366 = (*ray_11);
        param_181 = _e366;
        let _e367 = (*limit_6);
        param_182 = _e367;
        let _e368 = c_5;
        param_183 = _e368;
        let _e369 = sameBoxes_u0028_vf3_u003b_vf3_u003b_f1_u003b_vf4_u003b((&param_180), (&param_181), (&param_182), (&param_183));
        let _e371 = (*eye_8);
        param_184 = _e371;
        let _e372 = (*ray_11);
        param_185 = _e372;
        let _e373 = (*limit_6);
        param_186 = _e373;
        let _e374 = d_1;
        param_187 = _e374;
        let _e375 = sameBoxes_u0028_vf3_u003b_vf3_u003b_f1_u003b_vf4_u003b((&param_184), (&param_185), (&param_186), (&param_187));
        let _e378 = weights;
        weights = (_e378 * vec4<f32>(select(0f, 1f, _e357), select(0f, 1f, _e363), select(0f, 1f, _e369), select(0f, 1f, _e375)));
    }
    let _e380 = weights;
    sum_4 = dot(_e380, vec4<f32>(1f, 1f, 1f, 1f));
    let _e382 = sum_4;
    if (_e382 <= 0f) {
        return false;
    }
    let _e385 = weights[0u];
    let _e386 = first_4;
    let _e387 = textureLoad(marchedTexture, _e386, 0i);
    let _e390 = weights[1u];
    let _e391 = right;
    let _e392 = textureLoad(marchedTexture, _e391, 0i);
    let _e396 = weights[2u];
    let _e397 = below;
    let _e398 = textureLoad(marchedTexture, _e397, 0i);
    let _e402 = weights[3u];
    let _e403 = across_1;
    let _e404 = textureLoad(marchedTexture, _e403, 0i);
    let _e407 = sum_4;
    (*fog_2) = (((((_e387 * _e385) + (_e392 * _e390)) + (_e398 * _e396)) + (_e404 * _e402)) / vec4(_e407));
    return true;
}

fn dither_u0028_vf2_u003b(p_14: ptr<function, vec2<f32>>) -> f32 {
    let _e157 = (*p_14);
    return fract((52.982918f * fract(dot(_e157, vec2<f32>(0.06711056f, 0.00583715f)))));
}

fn unitOr_u0028_vf3_u003b_vf3_u003b(v_7: ptr<function, vec3<f32>>, fallback: ptr<function, vec3<f32>>) -> vec3<f32> {
    var length2_: f32;
    var local_21: vec3<f32>;

    let _e160 = (*v_7);
    let _e161 = (*v_7);
    length2_ = dot(_e160, _e161);
    let _e163 = length2_;
    if (_e163 > 0.00000000000000000001f) {
        let _e165 = (*v_7);
        let _e166 = length2_;
        local_21 = (_e165 * inverseSqrt(_e166));
    } else {
        let _e169 = (*fallback);
        local_21 = _e169;
    }
    let _e170 = local_21;
    return _e170;
}

fn main_1() {
    var size_4: vec2<i32>;
    var texel_3: vec2<i32>;
    var local_22: vec2<i32>;
    var position_1: vec2<f32>;
    var local_23: vec2<f32>;
    var ndc_1: vec2<f32>;
    var param_188: vec2<f32>;
    var param_189: vec2<i32>;
    var d_2: f32;
    var sky_1: bool;
    var hit_1: vec4<f32>;
    var eye_9: vec3<f32>;
    var l_4: vec3<f32>;
    var param_190: vec3<f32>;
    var param_191: vec3<f32>;
    var sunScale: f32;
    var local_24: f32;
    var path_1: vec3<f32>;
    var dist_2: f32;
    var ray_12: vec3<f32>;
    var time_6: f32;
    var limit_7: f32;
    var steps_1: i32;
    var rows: vec2<f32>;
    var local_25: i32;
    var offset_1: f32;
    var param_192: vec2<f32>;
    var grid_2: vec4<f32>;
    var tile_5: vec2<i32>;
    var clouds_3: bool;
    var blended: vec4<f32>;
    var param_193: vec2<i32>;
    var param_194: vec2<i32>;
    var param_195: vec3<f32>;
    var param_196: vec3<f32>;
    var param_197: f32;
    var param_198: vec4<f32>;
    var scattered_1: vec3<f32>;
    var transmittance_1: f32;
    var param_199: vec3<f32>;
    var param_200: vec3<f32>;
    var param_201: vec3<f32>;
    var param_202: f32;
    var param_203: f32;
    var param_204: vec2<i32>;
    var param_205: vec3<f32>;
    var param_206: f32;
    var clearing_1: f32;
    var lo_2: f32;
    var hi_2: f32;
    var start_1: f32;
    var end: f32;
    var horizon: f32;
    var cloudSteps: i32;
    var ct: f32;
    var cloudPhase: f32;
    var param_207: f32;
    var param_208: f32;
    var cloudLight: vec3<f32>;
    var cloudTransmittance: f32;
    var k_4: i32;
    var p_15: vec3<f32>;
    var h_3: f32;
    var cover_1: f32;
    var param_209: vec2<f32>;
    var param_210: f32;
    var param_211: vec4<f32>;
    var param_212: vec4<f32>;
    var density_3: f32;
    var param_213: f32;
    var above_1: f32;
    var sunlit_1: f32;
    var light_2: vec3<f32>;
    var s: f32;
    var glow_1: vec3<f32>;
    var pixelAngle_1: f32;
    var flakes: vec4<f32>;
    var param_214: vec3<f32>;
    var param_215: vec3<f32>;
    var param_216: f32;
    var param_217: f32;
    var param_218: vec3<f32>;
    var param_219: vec2<i32>;
    var param_220: bool;
    var param_221: f32;
    var param_222: f32;
    var param_223: f32;
    var param_224: vec3<f32>;
    var radiance: vec3<f32>;
    var coverage: f32;
    var display: vec3<f32>;
    var local_26: vec3<f32>;
    var param_225: vec3<f32>;
    var added: vec3<f32>;
    var param_226: vec3<f32>;
    var veil: f32;
    var phi_4250_: bool;
    var phi_4335_: bool;
    var phi_4356_: bool;
    var phi_4410_: bool;

    let _e252 = textureDimensions(sceneDepthTexture, 0i);
    size_4 = vec2<i32>(_e252);
    let _e257 = unnamed_1.fogData[48i][3u];
    if (i32(_e257) == 1i) {
        let _e260 = gl_FragCoord_1;
        local_22 = (vec2(2i) * vec2<i32>(_e260.xy));
    } else {
        let _e265 = gl_FragCoord_1;
        local_22 = vec2<i32>(_e265.xy);
    }
    let _e268 = local_22;
    let _e269 = size_4;
    texel_3 = min(_e268, (_e269 - vec2(1i)));
    let _e276 = unnamed_1.fogData[48i][3u];
    if (i32(_e276) == 1i) {
        let _e279 = texel_3;
        local_23 = (vec2<f32>(_e279) + vec2(1f));
    } else {
        let _e283 = gl_FragCoord_1;
        local_23 = _e283.xy;
    }
    let _e285 = local_23;
    position_1 = _e285;
    let _e286 = position_1;
    param_188 = _e286;
    let _e287 = size_4;
    param_189 = _e287;
    let _e288 = ndcAt_u0028_vf2_u003b_vi2_u003b((&param_188), (&param_189));
    ndc_1 = _e288;
    let _e289 = texel_3;
    let _e290 = textureLoad(sceneDepthTexture, _e289, 0i);
    d_2 = _e290.x;
    let _e292 = d_2;
    sky_1 = (_e292 >= 0.9999998f);
    let _e296 = unnamed_1.fogMatrices[0i];
    let _e297 = ndc_1;
    let _e298 = d_2;
    hit_1 = (_e296 * vec4<f32>(_e297.x, _e297.y, _e298, 1f));
    let _e305 = unnamed_1.fogData[0i];
    eye_9 = _e305.xyz;
    let _e309 = unnamed_1.fogData[1i];
    param_190 = _e309.xyz;
    param_191 = vec3<f32>(0f, 0f, 0f);
    let _e311 = unitOr_u0028_vf3_u003b_vf3_u003b((&param_190), (&param_191));
    l_4 = _e311;
    let _e312 = l_4;
    let _e313 = l_4;
    if (dot(_e312, _e313) > 0f) {
        let _e319 = unnamed_1.fogData[4i][0u];
        local_24 = _e319;
    } else {
        local_24 = 0f;
    }
    let _e320 = local_24;
    sunScale = _e320;
    let _e321 = hit_1;
    let _e324 = hit_1[3u];
    let _e327 = eye_9;
    path_1 = ((_e321.xyz / vec3(_e324)) - _e327);
    let _e329 = path_1;
    dist_2 = length(_e329);
    let _e331 = dist_2;
    let _e333 = !((_e331 > 0.00001f));
    phi_4250_ = _e333;
    if !(_e333) {
        let _e335 = dist_2;
        phi_4250_ = !((_e335 < 1000000000000000000000000000000f));
    }
    let _e339 = phi_4250_;
    if _e339 {
        pixel = vec4<f32>(0f, 0f, 0f, 1f);
        return;
    }
    let _e340 = path_1;
    let _e341 = dist_2;
    ray_12 = (_e340 / vec3(_e341));
    let _e347 = unnamed_1.fogData[0i][3u];
    time_6 = _e347;
    let _e348 = dist_2;
    let _e352 = unnamed_1.fogData[3i][3u];
    limit_7 = min(_e348, _e352);
    let _e357 = unnamed_1.fogData[4i][2u];
    steps_1 = max(i32(_e357), 1i);
    let _e360 = gl_FragCoord_1;
    rows = _e360.xy;
    let _e365 = unnamed_1.fogData[48i][3u];
    if (i32(_e365) == 1i) {
        let _e369 = size_4[1u];
        local_25 = ((_e369 + 1i) / 2i);
    } else {
        let _e373 = size_4[1u];
        local_25 = _e373;
    }
    let _e374 = local_25;
    let _e377 = rows[1u];
    rows[1u] = (f32(_e374) - _e377);
    let _e380 = rows;
    param_192 = _e380;
    let _e381 = dither_u0028_vf2_u003b((&param_192));
    let _e385 = unnamed_1.fogData[48i][3u];
    offset_1 = fract((_e381 + fract(_e385)));
    let _e391 = unnamed.localLights[1i];
    grid_2 = _e391;
    let _e392 = ndc_1;
    let _e396 = grid_2;
    let _e400 = grid_2;
    tile_5 = vec2<i32>(clamp(floor((((_e392 * 0.5f) + vec2(0.5f)) * _e396.xy)), vec2<f32>(0f, 0f), max((_e400.xy - vec2(1f)), vec2<f32>(0f, 0f))));
    let _e410 = unnamed_1.fogData[6i][1u];
    let _e411 = (_e410 > 0f);
    phi_4335_ = _e411;
    if _e411 {
        let _e415 = unnamed_1.fogData[7i][3u];
        phi_4335_ = (_e415 > 0f);
    }
    let _e418 = phi_4335_;
    clouds_3 = _e418;
    blended = vec4<f32>(0f, 0f, 0f, 0f);
    let _e422 = unnamed_1.fogData[48i][3u];
    let _e424 = (i32(_e422) == 2i);
    phi_4356_ = _e424;
    if _e424 {
        let _e425 = texel_3;
        param_193 = _e425;
        let _e426 = size_4;
        param_194 = _e426;
        let _e427 = eye_9;
        param_195 = _e427;
        let _e428 = ray_12;
        param_196 = _e428;
        let _e429 = limit_7;
        param_197 = _e429;
        let _e430 = blendMarched_u0028_vi2_u003b_vi2_u003b_vf3_u003b_vf3_u003b_f1_u003b_vf4_u003b((&param_193), (&param_194), (&param_195), (&param_196), (&param_197), (&param_198));
        let _e431 = param_198;
        blended = _e431;
        phi_4356_ = _e430;
    }
    let _e433 = phi_4356_;
    if _e433 {
        let _e434 = blended;
        scattered_1 = _e434.xyz;
        let _e437 = blended[3u];
        transmittance_1 = _e437;
    } else {
        let _e438 = eye_9;
        param_199 = _e438;
        let _e439 = ray_12;
        param_200 = _e439;
        let _e440 = l_4;
        param_201 = _e440;
        let _e441 = limit_7;
        param_202 = _e441;
        let _e442 = offset_1;
        param_203 = _e442;
        let _e443 = tile_5;
        param_204 = _e443;
        march_u0028_vf3_u003b_vf3_u003b_vf3_u003b_f1_u003b_f1_u003b_vi2_u003b_vf3_u003b_f1_u003b((&param_199), (&param_200), (&param_201), (&param_202), (&param_203), (&param_204), (&param_205), (&param_206));
        let _e444 = param_205;
        scattered_1 = _e444;
        let _e445 = param_206;
        transmittance_1 = _e445;
    }
    let _e449 = unnamed_1.fogData[48i][3u];
    if (i32(_e449) == 1i) {
        let _e452 = scattered_1;
        let _e455 = clamp(_e452, vec3(0f), vec3(65504f));
        let _e456 = transmittance_1;
        pixel = vec4<f32>(_e455.x, _e455.y, _e455.z, _e456);
        return;
    }
    let _e461 = transmittance_1;
    clearing_1 = _e461;
    let _e462 = sky_1;
    let _e463 = clouds_3;
    let _e464 = (_e462 && _e463);
    phi_4410_ = _e464;
    if _e464 {
        let _e466 = ray_12[1u];
        phi_4410_ = (_e466 > 0.01f);
    }
    let _e469 = phi_4410_;
    if _e469 {
        let _e473 = unnamed_1.fogData[6i][0u];
        let _e475 = eye_9[1u];
        let _e478 = ray_12[1u];
        lo_2 = ((_e473 - _e475) / _e478);
        let _e483 = unnamed_1.fogData[6i][0u];
        let _e487 = unnamed_1.fogData[6i][1u];
        let _e490 = eye_9[1u];
        let _e493 = ray_12[1u];
        hi_2 = (((_e483 + _e487) - _e490) / _e493);
        let _e495 = lo_2;
        let _e496 = hi_2;
        start_1 = max(min(_e495, _e496), 0f);
        let _e499 = lo_2;
        let _e500 = hi_2;
        let _e502 = start_1;
        let _e506 = unnamed_1.fogData[6i][1u];
        let _e509 = ray_12[1u];
        end = min(max(_e499, _e500), (_e502 + ((4f * _e506) / max(_e509, 0.2f))));
        let _e515 = ray_12[1u];
        horizon = smoothstep(0.01f, 0.12f, _e515);
        let _e517 = end;
        let _e518 = start_1;
        let _e520 = horizon;
        if ((_e517 > _e518) && (_e520 > 0f)) {
            let _e523 = steps_1;
            cloudSteps = max((_e523 / 2i), 4i);
            let _e526 = end;
            let _e527 = start_1;
            let _e529 = cloudSteps;
            ct = ((_e526 - _e527) / f32(_e529));
            let _e532 = sunScale;
            let _e534 = ray_12;
            let _e535 = l_4;
            param_207 = 0.5f;
            param_208 = dot(_e534, _e535);
            let _e537 = phase_u0028_f1_u003b_f1_u003b((&param_207), (&param_208));
            cloudPhase = ((3.1415927f * _e532) * (0.12f + _e537));
            cloudLight = vec3<f32>(0f, 0f, 0f);
            cloudTransmittance = 1f;
            k_4 = 0i;
            loop {
                let _e540 = k_4;
                if (_e540 < 128i) {
                    let _e542 = k_4;
                    let _e543 = cloudSteps;
                    if (_e542 >= _e543) {
                        break;
                    }
                    let _e545 = eye_9;
                    let _e546 = ray_12;
                    let _e547 = start_1;
                    let _e548 = k_4;
                    let _e550 = offset_1;
                    let _e552 = ct;
                    p_15 = (_e545 + (_e546 * (_e547 + ((f32(_e548) + _e550) * _e552))));
                    let _e558 = p_15[1u];
                    let _e562 = unnamed_1.fogData[6i][0u];
                    let _e567 = unnamed_1.fogData[6i][1u];
                    h_3 = ((_e558 - _e562) / _e567);
                    let _e569 = p_15;
                    param_209 = _e569.xz;
                    let _e571 = time_6;
                    param_210 = _e571;
                    let _e574 = unnamed_1.fogData[6i];
                    param_211 = _e574;
                    let _e577 = unnamed_1.fogData[7i];
                    param_212 = _e577;
                    let _e578 = cloudCover_u0028_vf2_u003b_f1_u003b_vf4_u003b_vf4_u003b((&param_209), (&param_210), (&param_211), (&param_212));
                    cover_1 = _e578;
                    let _e579 = horizon;
                    let _e580 = cover_1;
                    let _e582 = h_3;
                    param_213 = _e582;
                    let _e583 = cloudProfile_u0028_f1_u003b((&param_213));
                    let _e588 = unnamed_1.fogData[6i][3u];
                    density_3 = (((_e579 * _e580) * _e583) * _e588);
                    let _e590 = density_3;
                    if (_e590 <= 0.0000001f) {
                        continue;
                    }
                    let _e592 = cover_1;
                    let _e596 = unnamed_1.fogData[6i][3u];
                    let _e601 = unnamed_1.fogData[6i][1u];
                    let _e603 = h_3;
                    let _e609 = l_4[1u];
                    above_1 = (((((_e592 * _e596) * _e601) * max((1f - _e603), 0f)) * 0.6f) / max(_e609, 0.05f));
                    let _e612 = above_1;
                    let _e615 = above_1;
                    let _e621 = l_4[1u];
                    sunlit_1 = (max(exp(-(_e612)), (0.3f * exp((-0.25f * _e615)))) * step(0f, _e621));
                    let _e624 = cloudPhase;
                    let _e625 = sunlit_1;
                    let _e629 = unnamed_1.fogData[48i];
                    let _e634 = unnamed_1.fogData[5i];
                    light_2 = ((_e629.xyz * (_e624 * _e625)) + (_e634.xyz * 3f));
                    let _e638 = density_3;
                    let _e640 = ct;
                    s = exp((-(_e638) * _e640));
                    let _e643 = cloudTransmittance;
                    let _e644 = light_2;
                    let _e646 = s;
                    let _e649 = cloudLight;
                    cloudLight = (_e649 + ((_e644 * _e643) * (1f - _e646)));
                    let _e651 = s;
                    let _e652 = cloudTransmittance;
                    cloudTransmittance = (_e652 * _e651);
                    continue;
                } else {
                    break;
                }
                continuing {
                    let _e654 = k_4;
                    k_4 = (_e654 + 1i);
                }
            }
            let _e656 = transmittance_1;
            let _e657 = cloudLight;
            let _e659 = scattered_1;
            scattered_1 = (_e659 + (_e657 * _e656));
            let _e661 = cloudTransmittance;
            let _e662 = transmittance_1;
            transmittance_1 = (_e662 * _e661);
        }
    }
    glow_1 = vec3<f32>(0f, 0f, 0f);
    let _e667 = unnamed.weatherData[21i][0u];
    let _e671 = unnamed.weatherData[21i][1u];
    if ((_e667 + _e671) > 0f) {
        let _e677 = unnamed_1.fogMatrices[0i][0];
        let _e682 = size_4[0u];
        let _e685 = hit_1[3u];
        let _e687 = dist_2;
        pixelAngle_1 = ((2f * length(_e677.xyz)) / (f32(_e682) * max((abs(_e685) * _e687), 0.00000000000000000001f)));
        let _e692 = eye_9;
        param_214 = _e692;
        let _e693 = ray_12;
        param_215 = _e693;
        let _e694 = dist_2;
        param_216 = _e694;
        let _e695 = time_6;
        param_217 = _e695;
        let _e696 = l_4;
        param_218 = _e696;
        let _e697 = tile_5;
        param_219 = _e697;
        let _e698 = clouds_3;
        param_220 = _e698;
        let _e699 = clearing_1;
        param_221 = _e699;
        let _e700 = limit_7;
        param_222 = _e700;
        let _e701 = pixelAngle_1;
        param_223 = _e701;
        let _e702 = precipitation_u0028_vf3_u003b_vf3_u003b_f1_u003b_f1_u003b_vf3_u003b_vi2_u003b_b1_u003b_f1_u003b_f1_u003b_f1_u003b_vf3_u003b((&param_214), (&param_215), (&param_216), (&param_217), (&param_218), (&param_219), (&param_220), (&param_221), (&param_222), (&param_223), (&param_224));
        let _e703 = param_224;
        glow_1 = _e703;
        flakes = _e702;
        let _e704 = scattered_1;
        let _e706 = flakes[3u];
        let _e709 = flakes;
        scattered_1 = ((_e704 * (1f - _e706)) + _e709.xyz);
        let _e713 = flakes[3u];
        let _e715 = transmittance_1;
        transmittance_1 = (_e715 * (1f - _e713));
        let _e720 = unnamed_1.fogData[1i][3u];
        let _e721 = glow_1;
        glow_1 = (_e721 * _e720);
    }
    let _e723 = scattered_1;
    let _e727 = unnamed_1.fogData[1i][3u];
    radiance = (_e723 * _e727);
    let _e732 = unnamed_1.fogData[4i][3u];
    if (_e732 > 0.5f) {
        let _e734 = radiance;
        let _e735 = glow_1;
        let _e739 = clamp((_e734 + _e735), vec3(0f), vec3(65504f));
        let _e740 = transmittance_1;
        pixel = vec4<f32>(_e739.x, _e739.y, _e739.z, _e740);
        return;
    }
    let _e745 = transmittance_1;
    coverage = (1f - _e745);
    let _e747 = coverage;
    if (_e747 > 0.00001f) {
        let _e749 = radiance;
        let _e750 = coverage;
        param_225 = (_e749 / vec3(_e750));
        let _e753 = linearToSrgb_u0028_vf3_u003b((&param_225));
        let _e754 = coverage;
        local_26 = (_e753 * _e754);
    } else {
        local_26 = vec3<f32>(0f, 0f, 0f);
    }
    let _e756 = local_26;
    display = _e756;
    let _e757 = display;
    let _e758 = offset_1;
    let _e761 = coverage;
    display = max((_e757 + vec3((((_e758 - 0.5f) / 255f) * _e761))), vec3(0f));
    let _e767 = glow_1;
    param_226 = _e767;
    let _e768 = linearToSrgb_u0028_vf3_u003b((&param_226));
    added = (_e768 * 0.5f);
    let _e771 = added[0u];
    let _e773 = added[1u];
    let _e775 = added[2u];
    veil = min(_e771, min(_e773, _e775));
    let _e778 = display;
    let _e779 = veil;
    let _e782 = added;
    let _e783 = ((_e778 * (1f - _e779)) + _e782);
    let _e784 = transmittance_1;
    let _e785 = veil;
    pixel = vec4<f32>(_e783.x, _e783.y, _e783.z, (_e784 * (1f - _e785)));
    return;
}

@fragment
fn main(@builtin(position) gl_FragCoord: vec4<f32>) -> @location(0) vec4<f32> {
    gl_FragCoord_1 = gl_FragCoord;
    main_1();
    let _e3 = pixel;
    return _e3;
}
