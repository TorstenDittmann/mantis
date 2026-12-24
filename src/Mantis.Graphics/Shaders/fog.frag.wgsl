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
    cloudMap: vec4<f32>,
    weatherData: array<vec4<f32>, 22>,
    reflectionMatrices: array<mat4x4<f32>, 4>,
    reflectionData: array<vec4<f32>, 12>,
    bakedLight: array<vec4<f32>, 4>,
    skyLight: array<vec4<f32>, 2>,
    hazeColors: array<vec4<f32>, 2>,
    rainMap: array<vec4<f32>, 3>,
    smokeMap: array<vec4<f32>, 4>,
}

struct Fog {
    fogMatrices: array<mat4x4<f32>, 2>,
    fogData: array<vec4<f32>, 68>,
}

@id(13) override NO_SMOKE_SHADOWS: bool = false;
@id(2) override NO_CLOUD_SHADOWS: bool = false;

@group(2) @binding(4)
var localLightDataTexture: texture_2d<f32>;
@group(2) @binding(5)
var localLightDataSampler: sampler;
@group(3) @binding(0)
var<uniform> unnamed: LocalLighting;
@group(3) @binding(1)
var<uniform> unnamed_1: Fog;
@group(2) @binding(2)
var shadowMapTexture: texture_2d<f32>;
@group(2) @binding(3)
var shadowMapSampler: sampler;
@group(2) @binding(8)
var localShadowMapTexture: texture_2d<f32>;
@group(2) @binding(9)
var localShadowMapSampler: sampler;
@group(2) @binding(0)
var sceneDepthTexture: texture_2d<f32>;
@group(2) @binding(1)
var sceneDepthSampler: sampler;
@group(2) @binding(6)
var marchedTexture: texture_2d<f32>;
@group(2) @binding(7)
var marchedSampler: sampler;
@group(2) @binding(10)
var cloudImageTexture: texture_2d<f32>;
@group(2) @binding(11)
var cloudImageSampler: sampler;
var<private> gl_FragCoord_1: vec4<f32>;
var<private> pixel: vec4<f32>;
@group(2) @binding(14)
var resolvedSmokeTexture: texture_2d<f32>;
@group(2) @binding(15)
var resolvedSmokeSampler: sampler;
@group(2) @binding(16)
var accumulationLayerTexture: texture_2d<f32>;
@group(2) @binding(17)
var accumulationLayerSampler: sampler;
@group(2) @binding(12)
var cloudNoiseTexture: texture_3d<f32>;
@group(2) @binding(13)
var cloudNoiseSampler: sampler;

fn linearToSrgb_u0028_vf3_u003b(c: ptr<function, vec3<f32>>) -> vec3<f32> {
    let _e242 = (*c);
    (*c) = clamp(_e242, vec3(0f), vec3(1f));
    let _e246 = (*c);
    let _e251 = (*c);
    let _e253 = (*c);
    return select(((pow(_e246, vec3<f32>(0.41666666f, 0.41666666f, 0.41666666f)) * 1.055f) - vec3(0.055f)), (_e251 * 12.92f), (_e253 <= vec3<f32>(0.0031308f, 0.0031308f, 0.0031308f)));
}

fn fogDisplay_u0028_vf3_u003b_f1_u003b(radiance: ptr<function, vec3<f32>>, coverage: ptr<function, f32>) -> vec3<f32> {
    var local: vec3<f32>;
    var param: vec3<f32>;

    let _e245 = (*coverage);
    if (_e245 > 0.00001f) {
        let _e247 = (*radiance);
        let _e248 = (*coverage);
        param = (_e247 / vec3(_e248));
        let _e251 = linearToSrgb_u0028_vf3_u003b((&param));
        let _e252 = (*coverage);
        local = (_e251 * _e252);
    } else {
        local = vec3<f32>(0f, 0f, 0f);
    }
    let _e254 = local;
    return _e254;
}

fn cloudShadow_u0028_vf3_u003b_vf3_u003b_vf4_u003b_vf4_u003b(p: ptr<function, vec3<f32>>, l: ptr<function, vec3<f32>>, layer: ptr<function, vec4<f32>>, map: ptr<function, vec4<f32>>) -> f32 {
    var h: f32;
    var at: vec2<f32>;
    var side: vec2<f32>;
    var inside: f32;
    var light: f32;
    var texel: vec2<i32>;
    var f: vec2<f32>;
    var depth: vec4<f32>;
    var part: i32;
    var local_1: f32;
    var phi_422_: bool;
    var phi_430_: bool;

    let _e256 = (*layer)[1u];
    let _e257 = (_e256 <= 0f);
    phi_422_ = _e257;
    if !(_e257) {
        let _e260 = (*map)[3u];
        phi_422_ = (_e260 <= 0f);
    }
    let _e263 = phi_422_;
    phi_430_ = _e263;
    if !(_e263) {
        let _e266 = (*l)[1u];
        phi_430_ = (_e266 <= 0.01f);
    }
    let _e269 = phi_430_;
    if _e269 {
        return 1f;
    }
    let _e271 = (*p)[1u];
    let _e273 = (*layer)[0u];
    let _e276 = (*layer)[1u];
    h = max(((_e271 - _e273) / _e276), 0f);
    let _e279 = h;
    if (_e279 >= 1f) {
        return 1f;
    }
    let _e281 = (*p);
    let _e283 = (*l);
    let _e286 = (*layer)[0u];
    let _e288 = (*p)[1u];
    let _e291 = (*l)[1u];
    let _e295 = (*layer);
    let _e299 = (*map)[0u];
    at = ((((_e281.xz + (_e283.xz * ((_e286 - _e288) / _e291))) - _e295.zw) * _e299) - vec2(0.5f));
    let _e303 = at;
    side = abs(((_e303 / vec2(127.5f)) - vec2(1f)));
    let _e310 = side[0u];
    let _e312 = side[1u];
    inside = (1f - smoothstep(0.85f, 0.99f, max(_e310, _e312)));
    let _e317 = (*map)[2u];
    light = _e317;
    let _e318 = inside;
    if (_e318 > 0f) {
        let _e320 = at;
        let _e323 = (*map)[1u];
        texel = (vec2<i32>(_e320) + vec2<i32>(i32(_e323), 0i));
        let _e327 = at;
        f = fract(_e327);
        let _e329 = texel;
        let _e330 = textureLoad(localLightDataTexture, _e329, 0i);
        let _e331 = texel;
        let _e333 = textureLoad(localLightDataTexture, (_e331 + vec2<i32>(1i, 0i)), 0i);
        let _e335 = f[0u];
        let _e338 = texel;
        let _e340 = textureLoad(localLightDataTexture, (_e338 + vec2<i32>(0i, 1i)), 0i);
        let _e341 = texel;
        let _e343 = textureLoad(localLightDataTexture, (_e341 + vec2<i32>(1i, 1i)), 0i);
        let _e345 = f[0u];
        let _e349 = f[1u];
        depth = mix(mix(_e330, _e333, vec4(_e335)), mix(_e340, _e343, vec4(_e345)), vec4(_e349));
        let _e352 = h;
        part = i32((4f * _e352));
        let _e355 = light;
        let _e356 = part;
        let _e358 = depth[_e356];
        let _e359 = part;
        if (_e359 < 3i) {
            let _e361 = part;
            let _e364 = depth[(_e361 + 1i)];
            local_1 = _e364;
        } else {
            local_1 = 0f;
        }
        let _e365 = local_1;
        let _e366 = h;
        let _e372 = inside;
        light = mix(_e355, exp(-(mix(_e358, _e365, fract((4f * _e366))))), _e372);
    }
    let _e374 = light;
    let _e376 = (*map)[3u];
    return mix(1f, _e374, _e376);
}

fn smokePass_u0028_vf4_u003b_vf4_u003b_f1_u003b(smokeNear: ptr<function, vec4<f32>>, smokeFar: ptr<function, vec4<f32>>, at_1: ptr<function, f32>) -> f32 {
    var k: i32;
    var before: f32;
    var local_2: f32;
    var local_3: f32;
    var smokeAfter: f32;
    var local_4: f32;

    let _e250 = (*at_1);
    (*at_1) = clamp(_e250, 0f, 8f);
    let _e252 = (*at_1);
    k = min(i32(_e252), 7i);
    let _e255 = k;
    if (_e255 == 0i) {
        local_2 = 0f;
    } else {
        let _e257 = k;
        if (_e257 <= 4i) {
            let _e259 = k;
            let _e262 = (*smokeNear)[(_e259 - 1i)];
            local_3 = _e262;
        } else {
            let _e263 = k;
            let _e266 = (*smokeFar)[(_e263 - 5i)];
            local_3 = _e266;
        }
        let _e267 = local_3;
        local_2 = _e267;
    }
    let _e268 = local_2;
    before = _e268;
    let _e269 = k;
    if (_e269 < 4i) {
        let _e271 = k;
        let _e273 = (*smokeNear)[_e271];
        local_4 = _e273;
    } else {
        let _e274 = k;
        let _e277 = (*smokeFar)[(_e274 - 4i)];
        local_4 = _e277;
    }
    let _e278 = local_4;
    smokeAfter = _e278;
    let _e279 = before;
    let _e280 = smokeAfter;
    let _e281 = (*at_1);
    let _e282 = k;
    return exp(-(mix(_e279, _e280, (_e281 - f32(_e282)))));
}

fn smokeSun_u0028_vf3_u003b(p_1: ptr<function, vec3<f32>>) -> f32 {
    var at_2: f32;
    var uv: vec2<f32>;
    var a: vec2<i32>;
    var side_1: vec2<i32>;
    var corner: vec2<i32>;
    var f_1: vec2<f32>;
    var smokeNear_1: vec4<f32>;
    var smokeFar_1: vec4<f32>;
    var n: i32;
    var smokeStep: vec2<i32>;
    var texel_1: vec2<i32>;
    var share: f32;
    var local_5: f32;
    var local_6: f32;
    var param_1: vec4<f32>;
    var param_2: vec4<f32>;
    var param_3: f32;
    var phi_1495_: bool;
    var phi_1534_: bool;
    var phi_1545_: bool;

    phi_1495_ = NO_SMOKE_SHADOWS;
    if !(NO_SMOKE_SHADOWS) {
        let _e263 = unnamed.smokeMap[3i][2u];
        phi_1495_ = (_e263 < 0.5f);
    }
    let _e266 = phi_1495_;
    if _e266 {
        return 1f;
    }
    let _e269 = unnamed.smokeMap[2i];
    let _e270 = (*p_1);
    at_2 = dot(_e269, vec4<f32>(_e270.x, _e270.y, _e270.z, 1f));
    let _e278 = unnamed.smokeMap[0i];
    let _e279 = (*p_1);
    let _e287 = unnamed.smokeMap[1i];
    let _e288 = (*p_1);
    uv = vec2<f32>(dot(_e278, vec4<f32>(_e279.x, _e279.y, _e279.z, 1f)), dot(_e287, vec4<f32>(_e288.x, _e288.y, _e288.z, 1f)));
    let _e295 = at_2;
    let _e296 = (_e295 <= 0f);
    phi_1534_ = _e296;
    if !(_e296) {
        let _e298 = uv;
        phi_1534_ = any((_e298 < vec2<f32>(0f, 0f)));
    }
    let _e302 = phi_1534_;
    phi_1545_ = _e302;
    if !(_e302) {
        let _e304 = uv;
        let _e308 = unnamed.smokeMap[3i][1u];
        phi_1545_ = any((_e304 >= vec2((_e308 - 1f))));
    }
    let _e314 = phi_1545_;
    if _e314 {
        return 1f;
    }
    let _e315 = uv;
    a = vec2<i32>(_e315);
    side_1 = vec2<i32>(2i, 1i);
    let _e320 = unnamed.smokeMap[3i][0u];
    let _e323 = a;
    let _e324 = side_1;
    corner = (vec2<i32>(i32(_e320), 0i) + (_e323 * _e324));
    let _e327 = uv;
    let _e328 = a;
    f_1 = (_e327 - vec2<f32>(_e328));
    smokeNear_1 = vec4<f32>(0f, 0f, 0f, 0f);
    smokeFar_1 = vec4<f32>(0f, 0f, 0f, 0f);
    n = 0i;
    loop {
        let _e331 = n;
        if (_e331 < 4i) {
            let _e333 = n;
            let _e335 = n;
            smokeStep = vec2<i32>((_e333 & 1i), (_e335 >> u32(1i)));
            let _e339 = corner;
            let _e340 = smokeStep;
            let _e341 = side_1;
            texel_1 = (_e339 + (_e340 * _e341));
            let _e345 = smokeStep[0u];
            if (_e345 == 1i) {
                let _e348 = f_1[0u];
                local_5 = _e348;
            } else {
                let _e350 = f_1[0u];
                local_5 = (1f - _e350);
            }
            let _e352 = local_5;
            let _e354 = smokeStep[1u];
            if (_e354 == 1i) {
                let _e357 = f_1[1u];
                local_6 = _e357;
            } else {
                let _e359 = f_1[1u];
                local_6 = (1f - _e359);
            }
            let _e361 = local_6;
            share = (_e352 * _e361);
            let _e363 = share;
            let _e364 = texel_1;
            let _e365 = textureLoad(localLightDataTexture, _e364, 0i);
            let _e367 = smokeNear_1;
            smokeNear_1 = (_e367 + (_e365 * _e363));
            let _e369 = share;
            let _e370 = texel_1;
            let _e372 = textureLoad(localLightDataTexture, (_e370 + vec2<i32>(1i, 0i)), 0i);
            let _e374 = smokeFar_1;
            smokeFar_1 = (_e374 + (_e372 * _e369));
            continue;
        } else {
            break;
        }
        continuing {
            let _e376 = n;
            n = (_e376 + 1i);
        }
    }
    let _e378 = smokeNear_1;
    param_1 = _e378;
    let _e379 = smokeFar_1;
    param_2 = _e379;
    let _e380 = at_2;
    param_3 = _e380;
    let _e381 = smokePass_u0028_vf4_u003b_vf4_u003b_f1_u003b((&param_1), (&param_2), (&param_3));
    return _e381;
}

fn sunShadow_u0028_vf3_u003b(p_2: ptr<function, vec3<f32>>) -> f32 {
    var count: i32;
    var c_1: vec4<f32>;
    var q: vec3<f32>;
    var uv_1: vec2<f32>;
    var depth_1: f32;
    var i: i32;
    var c_2: vec4<f32>;
    var uv_2: vec2<f32>;
    var z: f32;
    var phi_1249_: bool;
    var phi_1256_: bool;
    var phi_1335_: bool;
    var phi_1342_: bool;

    let _e253 = unnamed.cascadeView[3u];
    count = i32(_e253);
    let _e255 = count;
    if (_e255 == 0i) {
        let _e259 = unnamed_1.fogMatrices[1i];
        let _e260 = (*p_2);
        c_1 = (_e259 * vec4<f32>(_e260.x, _e260.y, _e260.z, 1f));
        let _e266 = c_1;
        let _e269 = c_1[3u];
        q = (_e266.xyz / vec3(_e269));
        let _e272 = q;
        uv_1 = ((_e272.xy * 0.5f) + vec2(0.5f));
        let _e278 = uv_1[1u];
        uv_1[1u] = (1f - _e278);
        let _e281 = uv_1;
        let _e283 = any((_e281 < vec2<f32>(0f, 0f)));
        phi_1249_ = _e283;
        if !(_e283) {
            let _e285 = uv_1;
            phi_1249_ = any((_e285 > vec2<f32>(1f, 1f)));
        }
        let _e289 = phi_1249_;
        phi_1256_ = _e289;
        if !(_e289) {
            let _e292 = q[2u];
            phi_1256_ = (_e292 > 1f);
        }
        let _e295 = phi_1256_;
        if _e295 {
            return 1f;
        }
        let _e297 = q[2u];
        let _e299 = uv_1;
        let _e300 = textureSampleLevel(shadowMapTexture, shadowMapSampler, _e299, 0f);
        return step((_e297 - 0.0015f), _e300.x);
    }
    let _e303 = (*p_2);
    let _e306 = unnamed_1.fogData[0i];
    let _e310 = unnamed.cascadeView;
    depth_1 = dot((_e303 - _e306.xyz), _e310.xyz);
    i = 0i;
    loop {
        let _e313 = i;
        if (_e313 < 4i) {
            let _e315 = i;
            let _e316 = count;
            if (_e315 >= _e316) {
                break;
            }
            let _e318 = depth_1;
            let _e319 = i;
            let _e322 = unnamed.cascadeSplits[_e319];
            if (_e318 > _e322) {
                continue;
            }
            let _e324 = i;
            let _e327 = unnamed.cascadeMatrices[_e324];
            let _e328 = (*p_2);
            c_2 = (_e327 * vec4<f32>(_e328.x, _e328.y, _e328.z, 1f));
            let _e334 = c_2;
            uv_2 = ((_e334.xy * 0.5f) + vec2(0.5f));
            let _e340 = uv_2[1u];
            uv_2[1u] = (1f - _e340);
            let _e343 = uv_2;
            let _e345 = any((_e343 < vec2<f32>(0f, 0f)));
            phi_1335_ = _e345;
            if !(_e345) {
                let _e347 = uv_2;
                phi_1335_ = any((_e347 > vec2<f32>(1f, 1f)));
            }
            let _e351 = phi_1335_;
            phi_1342_ = _e351;
            if !(_e351) {
                let _e354 = c_2[2u];
                phi_1342_ = (_e354 > 1f);
            }
            let _e357 = phi_1342_;
            if _e357 {
                return 1f;
            }
            let _e359 = c_2[2u];
            let _e360 = i;
            let _e363 = unnamed.cascadeTexels[_e360];
            let _e365 = i;
            let _e368 = unnamed.cascadeDepths[_e365];
            z = (_e359 - ((1.5f * _e363) / _e368));
            let _e371 = z;
            let _e372 = i;
            let _e375 = uv_2[0u];
            let _e377 = count;
            let _e381 = uv_2[1u];
            let _e383 = textureSampleLevel(shadowMapTexture, shadowMapSampler, vec2<f32>(((f32(_e372) + _e375) / f32(_e377)), _e381), 0f);
            return step(_e371, _e383.x);
        } else {
            break;
        }
        continuing {
            let _e386 = i;
            i = (_e386 + 1i);
        }
    }
    return 1f;
}

fn pointFace_u0028_vf3_u003b(ray: ptr<function, vec3<f32>>) -> i32 {
    var a_1: vec3<f32>;
    var phi_1901_: bool;

    let _e243 = (*ray);
    a_1 = abs(_e243);
    let _e246 = a_1[0u];
    let _e248 = a_1[1u];
    let _e249 = (_e246 >= _e248);
    phi_1901_ = _e249;
    if _e249 {
        let _e251 = a_1[0u];
        let _e253 = a_1[2u];
        phi_1901_ = (_e251 >= _e253);
    }
    let _e256 = phi_1901_;
    if _e256 {
        let _e258 = (*ray)[0u];
        return select(1i, 0i, (_e258 >= 0f));
    }
    let _e262 = a_1[1u];
    let _e264 = a_1[2u];
    if (_e262 >= _e264) {
        let _e267 = (*ray)[1u];
        return select(3i, 2i, (_e267 >= 0f));
    }
    let _e271 = (*ray)[2u];
    return select(5i, 4i, (_e271 >= 0f));
}

fn lightTexel_u0028_i1_u003b(index: ptr<function, i32>) -> vec4<f32> {
    let _e242 = (*index);
    let _e244 = (*index);
    let _e248 = textureLoad(localLightDataTexture, vec2<i32>((_e242 & 255i), (_e244 >> u32(8i))), 0i);
    return _e248;
}

fn smokeLamp_u0028_i1_u003b_i1_u003b_vf3_u003b(i_1: ptr<function, i32>, smokeSlot: ptr<function, i32>, ray_1: ptr<function, vec3<f32>>) -> f32 {
    var smokeMore: i32;
    var at_3: f32;
    var param_4: i32;
    var param_5: i32;
    var o: vec3<f32>;
    var q_1: vec2<f32>;
    var local_7: vec2<f32>;
    var uv_3: vec2<f32>;
    var first: vec2<f32>;
    var f_2: vec2<f32>;
    var origin: vec2<i32>;
    var smokeNear_2: vec4<f32>;
    var smokeFar_2: vec4<f32>;
    var n_1: i32;
    var smokeStep_1: vec2<i32>;
    var texel_2: vec2<i32>;
    var share_1: f32;
    var local_8: f32;
    var local_9: f32;
    var param_6: vec4<f32>;
    var param_7: vec4<f32>;
    var param_8: f32;
    var phi_1818_: bool;
    var phi_1837_: bool;

    let _e269 = unnamed.localLights[1i][3u];
    let _e271 = (*i_1);
    let _e275 = unnamed.localLights[0i][0u];
    smokeMore = (i32(_e269) + (3i * (_e271 - i32(_e275))));
    let _e280 = (*ray_1);
    let _e282 = smokeMore;
    param_4 = (_e282 + 1i);
    let _e284 = lightTexel_u0028_i1_u003b((&param_4));
    let _e287 = smokeMore;
    param_5 = (_e287 + 2i);
    let _e289 = lightTexel_u0028_i1_u003b((&param_5));
    at_3 = ((length(_e280) - _e284.w) * _e289.w);
    let _e292 = at_3;
    if (_e292 <= 0f) {
        return 1f;
    }
    let _e294 = (*ray_1);
    let _e296 = (*ray_1)[0u];
    let _e299 = (*ray_1)[1u];
    let _e303 = (*ray_1)[2u];
    o = (_e294 / vec3(max(((abs(_e296) + abs(_e299)) + abs(_e303)), 0.000000001f)));
    let _e310 = o[2u];
    if (_e310 >= 0f) {
        let _e312 = o;
        local_7 = _e312.xy;
    } else {
        let _e314 = o;
        let _e320 = o[0u];
        let _e324 = o[1u];
        local_7 = ((vec2(1f) - abs(_e314.yx)) * vec2<f32>(select(-1f, 1f, (_e320 >= 0f)), select(-1f, 1f, (_e324 >= 0f))));
    }
    let _e329 = local_7;
    q_1 = _e329;
    let _e330 = q_1;
    uv_3 = ((((_e330 * 0.5f) + vec2(0.5f)) * 64f) - vec2(0.5f));
    let _e337 = uv_3;
    first = floor(_e337);
    let _e339 = uv_3;
    let _e340 = first;
    f_2 = (_e339 - _e340);
    let _e345 = unnamed.smokeMap[3i][0u];
    let _e347 = (*smokeSlot);
    let _e360 = unnamed.smokeMap[3i][1u];
    let _e362 = (*smokeSlot);
    origin = vec2<i32>((i32(_e345) + (128i * (_e347 - (i32(floor((f32(_e347) / f32(2i)))) * 2i)))), (i32(_e360) + (64i * (_e362 / 2i))));
    smokeNear_2 = vec4<f32>(0f, 0f, 0f, 0f);
    smokeFar_2 = vec4<f32>(0f, 0f, 0f, 0f);
    n_1 = 0i;
    loop {
        let _e367 = n_1;
        if (_e367 < 4i) {
            let _e369 = n_1;
            let _e371 = n_1;
            smokeStep_1 = vec2<i32>((_e369 & 1i), (_e371 >> u32(1i)));
            let _e375 = first;
            let _e377 = smokeStep_1;
            texel_2 = (vec2<i32>(_e375) + _e377);
            let _e380 = smokeStep_1[0u];
            if (_e380 == 1i) {
                let _e383 = f_2[0u];
                local_8 = _e383;
            } else {
                let _e385 = f_2[0u];
                local_8 = (1f - _e385);
            }
            let _e387 = local_8;
            let _e389 = smokeStep_1[1u];
            if (_e389 == 1i) {
                let _e392 = f_2[1u];
                local_9 = _e392;
            } else {
                let _e394 = f_2[1u];
                local_9 = (1f - _e394);
            }
            let _e396 = local_9;
            share_1 = (_e387 * _e396);
            let _e399 = texel_2[0u];
            let _e400 = (_e399 < 0i);
            phi_1818_ = _e400;
            if !(_e400) {
                let _e403 = texel_2[0u];
                phi_1818_ = (_e403 > 63i);
            }
            let _e406 = phi_1818_;
            if _e406 {
                let _e408 = texel_2[0u];
                let _e411 = texel_2[1u];
                texel_2 = vec2<i32>(clamp(_e408, 0i, 63i), (63i - _e411));
            }
            let _e415 = texel_2[1u];
            let _e416 = (_e415 < 0i);
            phi_1837_ = _e416;
            if !(_e416) {
                let _e419 = texel_2[1u];
                phi_1837_ = (_e419 > 63i);
            }
            let _e422 = phi_1837_;
            if _e422 {
                let _e424 = texel_2[0u];
                let _e427 = texel_2[1u];
                texel_2 = vec2<i32>((63i - _e424), clamp(_e427, 0i, 63i));
            }
            let _e430 = origin;
            let _e431 = texel_2;
            texel_2 = (_e430 + (clamp(_e431, vec2<i32>(0i, 0i), vec2<i32>(63i, 63i)) * vec2<i32>(2i, 1i)));
            let _e435 = share_1;
            let _e436 = texel_2;
            let _e437 = textureLoad(localLightDataTexture, _e436, 0i);
            let _e439 = smokeNear_2;
            smokeNear_2 = (_e439 + (_e437 * _e435));
            let _e441 = share_1;
            let _e442 = texel_2;
            let _e444 = textureLoad(localLightDataTexture, (_e442 + vec2<i32>(1i, 0i)), 0i);
            let _e446 = smokeFar_2;
            smokeFar_2 = (_e446 + (_e444 * _e441));
            continue;
        } else {
            break;
        }
        continuing {
            let _e448 = n_1;
            n_1 = (_e448 + 1i);
        }
    }
    let _e450 = smokeNear_2;
    param_6 = _e450;
    let _e451 = smokeFar_2;
    param_7 = _e451;
    let _e452 = at_3;
    param_8 = _e452;
    let _e453 = smokePass_u0028_vf4_u003b_vf4_u003b_f1_u003b((&param_6), (&param_7), (&param_8));
    return _e453;
}

fn lampVisibility_u0028_i1_u003b_f1_u003b_f1_u003b_vf3_u003b_vf3_u003b(i_2: ptr<function, i32>, setting: ptr<function, f32>, kind: ptr<function, f32>, position: ptr<function, vec3<f32>>, p_3: ptr<function, vec3<f32>>) -> f32 {
    var more: vec4<f32>;
    var local_10: vec4<f32>;
    var param_9: i32;
    var seen: f32;
    var local_11: f32;
    var param_10: i32;
    var param_11: i32;
    var param_12: vec3<f32>;
    var size: vec2<i32>;
    var edge: i32;
    var slot: i32;
    var rows: i32;
    var face: i32;
    var local_12: i32;
    var param_13: vec3<f32>;
    var cell: vec2<i32>;
    var at_4: i32;
    var clip: vec4<f32>;
    var param_14: i32;
    var param_15: i32;
    var param_16: i32;
    var param_17: i32;
    var q_2: vec3<f32>;
    var uv_4: vec2<f32>;
    var texel_3: vec2<i32>;
    var lit: f32;
    var phi_1956_: bool;
    var phi_2009_: bool;
    var phi_2109_: bool;
    var phi_2120_: bool;

    let _e272 = (*kind);
    if (abs((_e272 - 0.5f)) > 1f) {
        let _e279 = unnamed.localLights[1i][3u];
        let _e281 = (*i_2);
        let _e285 = unnamed.localLights[0i][0u];
        param_9 = (i32(_e279) + (3i * (_e281 - i32(_e285))));
        let _e290 = lightTexel_u0028_i1_u003b((&param_9));
        local_10 = _e290;
    } else {
        local_10 = vec4<f32>(0f, 0f, 0f, 0f);
    }
    let _e291 = local_10;
    more = _e291;
    phi_1956_ = NO_SMOKE_SHADOWS;
    if !(NO_SMOKE_SHADOWS) {
        let _e294 = more[3u];
        phi_1956_ = (_e294 <= 0.5f);
    }
    let _e297 = phi_1956_;
    if _e297 {
        local_11 = 1f;
    } else {
        let _e299 = more[3u];
        let _e302 = (*p_3);
        let _e303 = (*position);
        let _e305 = (*i_2);
        param_10 = _e305;
        param_11 = (i32(_e299) - 1i);
        param_12 = (_e302 - _e303);
        let _e306 = smokeLamp_u0028_i1_u003b_i1_u003b_vf3_u003b((&param_10), (&param_11), (&param_12));
        local_11 = _e306;
    }
    let _e307 = local_11;
    seen = _e307;
    let _e308 = (*setting);
    if (_e308 <= 0.5f) {
        let _e310 = seen;
        return _e310;
    }
    let _e311 = textureDimensions(localShadowMapTexture, 0i);
    size = vec2<i32>(_e311);
    let _e314 = size[0u];
    edge = (_e314 / 6i);
    let _e316 = (*setting);
    slot = (i32(_e316) - 1i);
    let _e320 = size[1u];
    let _e321 = edge;
    rows = (_e320 / _e321);
    let _e323 = (*kind);
    let _e324 = (_e323 > 0.5f);
    phi_2009_ = _e324;
    if _e324 {
        let _e326 = more[2u];
        phi_2009_ = (_e326 <= 0f);
    }
    let _e329 = phi_2009_;
    if _e329 {
        local_12 = 0i;
    } else {
        let _e330 = (*p_3);
        let _e331 = (*position);
        param_13 = (_e330 - _e331);
        let _e333 = pointFace_u0028_vf3_u003b((&param_13));
        local_12 = _e333;
    }
    let _e334 = local_12;
    face = _e334;
    let _e335 = slot;
    let _e336 = rows;
    let _e338 = face;
    let _e340 = slot;
    let _e341 = rows;
    cell = vec2<i32>(((_e335 / _e336) + _e338), (_e340 - (i32(floor((f32(_e340) / f32(_e341)))) * _e341)));
    let _e353 = unnamed.localLights[0i][0u];
    let _e357 = cell[1u];
    let _e360 = cell[0u];
    at_4 = ((4i * i32(_e353)) + (4i * ((6i * _e357) + _e360)));
    let _e364 = at_4;
    param_14 = _e364;
    let _e365 = lightTexel_u0028_i1_u003b((&param_14));
    let _e366 = at_4;
    param_15 = (_e366 + 1i);
    let _e368 = lightTexel_u0028_i1_u003b((&param_15));
    let _e369 = at_4;
    param_16 = (_e369 + 2i);
    let _e371 = lightTexel_u0028_i1_u003b((&param_16));
    let _e372 = at_4;
    param_17 = (_e372 + 3i);
    let _e374 = lightTexel_u0028_i1_u003b((&param_17));
    let _e396 = (*p_3);
    clip = (mat4x4<f32>(vec4<f32>(_e365.x, _e365.y, _e365.z, _e365.w), vec4<f32>(_e368.x, _e368.y, _e368.z, _e368.w), vec4<f32>(_e371.x, _e371.y, _e371.z, _e371.w), vec4<f32>(_e374.x, _e374.y, _e374.z, _e374.w)) * vec4<f32>(_e396.x, _e396.y, _e396.z, 1f));
    let _e403 = clip[3u];
    if (_e403 <= 0f) {
        let _e405 = seen;
        return _e405;
    }
    let _e406 = clip;
    let _e409 = clip[3u];
    q_2 = (_e406.xyz / vec3(_e409));
    let _e413 = q_2[2u];
    let _e414 = (_e413 < 0f);
    phi_2109_ = _e414;
    if !(_e414) {
        let _e417 = q_2[2u];
        phi_2109_ = (_e417 > 1f);
    }
    let _e420 = phi_2109_;
    phi_2120_ = _e420;
    if !(_e420) {
        let _e422 = q_2;
        phi_2120_ = any((abs(_e422.xy) > vec2<f32>(1.00001f, 1.00001f)));
    }
    let _e428 = phi_2120_;
    if _e428 {
        let _e429 = seen;
        return _e429;
    }
    let _e430 = q_2;
    uv_4 = ((_e430.xy * 0.5f) + vec2(0.5f));
    let _e436 = uv_4[1u];
    uv_4[1u] = (1f - _e436);
    let _e439 = uv_4;
    let _e440 = edge;
    let _e444 = edge;
    texel_3 = clamp(vec2<i32>((_e439 * f32(_e440))), vec2<i32>(0i, 0i), vec2((_e444 - 1i)));
    let _e449 = q_2[2u];
    let _e450 = edge;
    let _e451 = cell;
    let _e454 = texel_3;
    let _e456 = textureLoad(localShadowMapTexture, ((vec2(_e450) * _e451) + _e454), 0i);
    lit = step(_e449, _e456.x);
    let _e459 = seen;
    let _e460 = lit;
    let _e461 = (*setting);
    return (_e459 * mix(_e460, 1f, fract(_e461)));
}

fn phase_u0028_f1_u003b_f1_u003b(g: ptr<function, f32>, c_3: ptr<function, f32>) -> f32 {
    var d: f32;

    let _e244 = (*g);
    let _e245 = (*g);
    let _e248 = (*g);
    let _e250 = (*c_3);
    d = ((1f + (_e244 * _e245)) - ((2f * _e248) * _e250));
    let _e253 = (*g);
    let _e254 = (*g);
    let _e257 = d;
    let _e259 = d;
    return ((1f - (_e253 * _e254)) / ((12.566371f * _e257) * sqrt(_e259)));
}

fn areaPhase_u0028_f1_u003b_vf3_u003b_vf3_u003b(g_1: ptr<function, f32>, ray_2: ptr<function, vec3<f32>>, mean: ptr<function, vec3<f32>>) -> f32 {
    var even: f32;
    var param_18: f32;
    var param_19: f32;

    let _e247 = (*mean);
    even = length(_e247);
    let _e249 = (*g_1);
    let _e250 = even;
    let _e252 = (*ray_2);
    let _e253 = (*mean);
    let _e256 = even;
    param_18 = (_e249 * _e250);
    param_19 = (-(dot(_e252, _e253)) / max(_e256, 0.000001f));
    let _e259 = phase_u0028_f1_u003b_f1_u003b((&param_18), (&param_19));
    return _e259;
}

fn areaEdge_u0028_vf3_u003b_vf3_u003b(a_2: ptr<function, vec3<f32>>, b: ptr<function, vec3<f32>>) -> vec3<f32> {
    var across: vec3<f32>;
    var sine: f32;
    var local_13: vec3<f32>;

    let _e246 = (*a_2);
    let _e247 = (*b);
    across = cross(_e246, _e247);
    let _e249 = across;
    sine = length(_e249);
    let _e251 = sine;
    if (_e251 > 0.0000001f) {
        let _e253 = across;
        let _e254 = sine;
        let _e255 = (*a_2);
        let _e256 = (*b);
        let _e260 = sine;
        local_13 = (_e253 * ((0.5f * atan2(_e254, dot(_e255, _e256))) / _e260));
    } else {
        local_13 = vec3<f32>(0f, 0f, 0f);
    }
    let _e263 = local_13;
    return _e263;
}

fn areaGlow_u0028_vf3_u003b_vf3_u003b_vf3_u003b_vf3_u003b_f1_u003b(offset: ptr<function, vec3<f32>>, axis: ptr<function, vec3<f32>>, side_2: ptr<function, vec3<f32>>, rise: ptr<function, vec3<f32>>, size_1: ptr<function, f32>) -> vec4<f32> {
    var ahead: f32;
    var d2_: f32;
    var wide: f32;
    var tall: f32;
    var x: f32;
    var y: f32;
    var u: vec2<f32>;
    var v: vec2<f32>;
    var across_1: vec4<f32>;
    var up: vec4<f32>;
    var corner_1: vec4<f32>;
    var angle: f32;
    var a_3: vec3<f32>;
    var b_1: vec3<f32>;
    var c_4: vec3<f32>;
    var d_1: vec3<f32>;
    var flow: vec3<f32>;
    var param_20: vec3<f32>;
    var param_21: vec3<f32>;
    var param_22: vec3<f32>;
    var param_23: vec3<f32>;
    var param_24: vec3<f32>;
    var param_25: vec3<f32>;
    var param_26: vec3<f32>;
    var param_27: vec3<f32>;

    let _e271 = (*axis);
    let _e272 = (*offset);
    ahead = dot(_e271, _e272);
    let _e274 = (*offset);
    let _e275 = (*offset);
    d2_ = dot(_e274, _e275);
    let _e277 = ahead;
    if (_e277 <= 0.00001f) {
        return vec4<f32>(0f, 0f, 0f, 0f);
    }
    let _e279 = (*side_2);
    wide = length(_e279);
    let _e281 = (*rise);
    tall = length(_e281);
    let _e283 = d2_;
    let _e284 = wide;
    let _e285 = wide;
    let _e287 = tall;
    let _e288 = tall;
    if (_e283 > (400f * max((_e284 * _e285), (_e287 * _e288)))) {
        let _e293 = (*offset);
        let _e294 = ahead;
        let _e295 = d2_;
        let _e301 = d2_;
        return (vec4<f32>(_e293.x, _e293.y, _e293.z, (_e294 / _e295)) * inverseSqrt(_e301));
    }
    let _e304 = (*offset);
    let _e305 = (*side_2);
    let _e307 = wide;
    x = (dot(_e304, _e305) / _e307);
    let _e309 = (*offset);
    let _e310 = (*rise);
    let _e312 = tall;
    y = (dot(_e309, _e310) / _e312);
    let _e314 = x;
    let _e315 = wide;
    let _e317 = x;
    let _e318 = wide;
    u = vec2<f32>((_e314 - _e315), (_e317 + _e318));
    let _e321 = y;
    let _e322 = tall;
    let _e324 = y;
    let _e325 = tall;
    v = vec2<f32>((_e321 - _e322), (_e324 + _e325));
    let _e328 = u;
    across_1 = _e328.xyxy;
    let _e330 = v;
    up = _e330.xxyy;
    let _e332 = across_1;
    let _e333 = up;
    let _e335 = ahead;
    let _e336 = across_1;
    let _e337 = across_1;
    let _e339 = up;
    let _e340 = up;
    let _e343 = ahead;
    let _e344 = ahead;
    corner_1 = atan(((_e332 * _e333) / (sqrt((((_e336 * _e337) + (_e339 * _e340)) + vec4((_e343 * _e344)))) * _e335)));
    let _e353 = corner_1[0u];
    let _e355 = corner_1[1u];
    let _e358 = corner_1[2u];
    let _e361 = corner_1[3u];
    angle = max((((_e353 - _e355) - _e358) + _e361), 0.000000001f);
    let _e364 = (*offset);
    let _e365 = (*side_2);
    let _e367 = (*rise);
    a_3 = normalize(((_e364 - _e365) - _e367));
    let _e370 = (*offset);
    let _e371 = (*side_2);
    let _e373 = (*rise);
    b_1 = normalize(((_e370 + _e371) - _e373));
    let _e376 = (*offset);
    let _e377 = (*side_2);
    let _e379 = (*rise);
    c_4 = normalize(((_e376 + _e377) + _e379));
    let _e382 = (*offset);
    let _e383 = (*side_2);
    let _e385 = (*rise);
    d_1 = normalize(((_e382 - _e383) + _e385));
    let _e388 = a_3;
    param_20 = _e388;
    let _e389 = b_1;
    param_21 = _e389;
    let _e390 = areaEdge_u0028_vf3_u003b_vf3_u003b((&param_20), (&param_21));
    let _e391 = b_1;
    param_22 = _e391;
    let _e392 = c_4;
    param_23 = _e392;
    let _e393 = areaEdge_u0028_vf3_u003b_vf3_u003b((&param_22), (&param_23));
    let _e395 = c_4;
    param_24 = _e395;
    let _e396 = d_1;
    param_25 = _e396;
    let _e397 = areaEdge_u0028_vf3_u003b_vf3_u003b((&param_24), (&param_25));
    let _e399 = d_1;
    param_26 = _e399;
    let _e400 = a_3;
    param_27 = _e400;
    let _e401 = areaEdge_u0028_vf3_u003b_vf3_u003b((&param_26), (&param_27));
    flow = (((_e390 + _e393) + _e397) + _e401);
    let _e403 = flow;
    let _e404 = (*axis);
    let _e408 = flow;
    flow = (_e408 * select(1f, -1f, (dot(_e403, _e404) < 0f)));
    let _e410 = flow;
    let _e411 = angle;
    let _e412 = flow;
    let _e416 = (_e410 / vec3(max(_e411, length(_e412))));
    let _e417 = angle;
    let _e418 = (*size_1);
    return vec4<f32>(_e416.x, _e416.y, _e416.z, min((_e417 / _e418), 100f));
}

fn ownFalloff_u0028_i1_u003b_f1_u003b_f1_u003b(i_3: ptr<function, i32>, kind_1: ptr<function, f32>, d2_1: ptr<function, f32>) -> f32 {
    var power: f32;
    var param_28: i32;
    var local_14: f32;

    let _e247 = (*kind_1);
    if (abs((_e247 - 0.5f)) < 1f) {
        return 1f;
    }
    let _e254 = unnamed.localLights[1i][3u];
    let _e256 = (*i_3);
    let _e260 = unnamed.localLights[0i][0u];
    param_28 = (i32(_e254) + (3i * (_e256 - i32(_e260))));
    let _e265 = lightTexel_u0028_i1_u003b((&param_28));
    power = _e265.y;
    let _e267 = power;
    if (_e267 == 0f) {
        local_14 = 1f;
    } else {
        let _e269 = (*d2_1);
        let _e271 = power;
        local_14 = pow(max(_e269, 0.0001f), _e271);
    }
    let _e273 = local_14;
    return _e273;
}

fn localScatter_u0028_vf3_u003b_f1_u003b_vi2_u003b_vf3_u003b_f1_u003b(p_4: ptr<function, vec3<f32>>, range: ptr<function, f32>, tile: ptr<function, vec2<i32>>, ray_3: ptr<function, vec3<f32>>, g_2: ptr<function, f32>) -> vec3<f32> {
    var grid: vec4<f32>;
    var slices: vec4<f32>;
    var slice: i32;
    var local_15: i32;
    var cluster: i32;
    var ranges: vec4<f32>;
    var param_29: i32;
    var entry: vec2<f32>;
    var local_16: vec2<f32>;
    var first_1: i32;
    var count_1: i32;
    var sum: vec3<f32>;
    var k_1: i32;
    var item: i32;
    var i_4: i32;
    var param_30: i32;
    var source: vec4<f32>;
    var param_31: i32;
    var intensity: vec4<f32>;
    var param_32: i32;
    var delta: vec3<f32>;
    var d2_2: f32;
    var r2_: f32;
    var toward: vec3<f32>;
    var scattered: f32;
    var ratio: f32;
    var cutoff: f32;
    var attenuation: f32;
    var param_33: i32;
    var param_34: f32;
    var param_35: f32;
    var settings: vec4<f32>;
    var param_36: i32;
    var more_1: i32;
    var size_2: f32;
    var local_17: f32;
    var param_37: i32;
    var axis_1: vec3<f32>;
    var param_38: i32;
    var glow: vec4<f32>;
    var param_39: i32;
    var param_40: i32;
    var param_41: vec3<f32>;
    var param_42: vec3<f32>;
    var param_43: vec3<f32>;
    var param_44: vec3<f32>;
    var param_45: f32;
    var param_46: f32;
    var param_47: vec3<f32>;
    var param_48: vec3<f32>;
    var cone: vec4<f32>;
    var param_49: i32;
    var angle_1: f32;
    var local_18: f32;
    var param_50: f32;
    var param_51: f32;
    var param_52: i32;
    var param_53: f32;
    var param_54: f32;
    var param_55: vec3<f32>;
    var param_56: vec3<f32>;
    var phi_2797_: bool;

    let _e310 = unnamed.localLights[0i][0u];
    if (_e310 < 0.5f) {
        return vec3<f32>(0f, 0f, 0f);
    }
    let _e314 = unnamed.localLights[1i];
    grid = _e314;
    let _e317 = unnamed.localLights[2i];
    slices = _e317;
    let _e318 = (*range);
    let _e320 = slices[0u];
    if (_e318 <= _e320) {
        local_15 = 0i;
    } else {
        let _e322 = (*range);
        let _e324 = slices[0u];
        let _e328 = slices[1u];
        local_15 = i32(floor((log((_e322 / _e324)) * _e328)));
    }
    let _e332 = local_15;
    slice = _e332;
    let _e333 = slice;
    let _e335 = grid[2u];
    if (_e333 >= i32(_e335)) {
        return vec3<f32>(0f, 0f, 0f);
    }
    let _e338 = slice;
    let _e340 = grid[1u];
    let _e344 = (*tile)[1u];
    let _e347 = grid[0u];
    let _e351 = (*tile)[0u];
    cluster = ((((_e338 * i32(_e340)) + _e344) * i32(_e347)) + _e351);
    let _e354 = grid[3u];
    let _e356 = cluster;
    param_29 = (i32(_e354) + (_e356 / 2i));
    let _e359 = lightTexel_u0028_i1_u003b((&param_29));
    ranges = _e359;
    let _e360 = cluster;
    if ((_e360 & 1i) == 0i) {
        let _e363 = ranges;
        local_16 = _e363.xy;
    } else {
        let _e365 = ranges;
        local_16 = _e365.zw;
    }
    let _e367 = local_16;
    entry = _e367;
    let _e369 = entry[0u];
    first_1 = i32(_e369);
    let _e372 = entry[1u];
    count_1 = i32(_e372);
    sum = vec3<f32>(0f, 0f, 0f);
    k_1 = 0i;
    loop {
        let _e374 = k_1;
        let _e375 = count_1;
        if (_e374 < _e375) {
            let _e377 = first_1;
            let _e378 = k_1;
            item = (_e377 + _e378);
            let _e381 = slices[2u];
            let _e383 = item;
            param_30 = (i32(_e381) + (_e383 / 4i));
            let _e386 = lightTexel_u0028_i1_u003b((&param_30));
            let _e387 = item;
            let _e388 = (_e387 & 3i);
            i_4 = i32(select(select(select(_e386[0i], _e386[1i], (1i == _e388)), _e386[2i], (2i == _e388)), _e386[3i], (3i == _e388)));
            let _e404 = i_4;
            param_31 = (4i * _e404);
            let _e406 = lightTexel_u0028_i1_u003b((&param_31));
            source = _e406;
            let _e407 = i_4;
            param_32 = ((4i * _e407) + 1i);
            let _e410 = lightTexel_u0028_i1_u003b((&param_32));
            intensity = _e410;
            let _e411 = source;
            let _e413 = (*p_4);
            delta = (_e411.xyz - _e413);
            let _e415 = delta;
            let _e416 = delta;
            d2_2 = dot(_e415, _e416);
            let _e419 = source[3u];
            let _e421 = source[3u];
            r2_ = (_e419 * _e421);
            let _e423 = d2_2;
            let _e425 = d2_2;
            let _e426 = r2_;
            if ((_e423 <= 0.00000000000000000001f) || (_e425 >= _e426)) {
                continue;
            }
            let _e429 = delta;
            let _e430 = d2_2;
            toward = (_e429 * inverseSqrt(_e430));
            scattered = 0f;
            let _e433 = d2_2;
            let _e434 = r2_;
            ratio = (_e433 / _e434);
            let _e436 = ratio;
            let _e437 = ratio;
            cutoff = max(0f, (1f - (_e436 * _e437)));
            let _e441 = cutoff;
            let _e442 = cutoff;
            let _e444 = d2_2;
            let _e447 = i_4;
            param_33 = _e447;
            let _e449 = intensity[3u];
            param_34 = _e449;
            let _e450 = d2_2;
            param_35 = _e450;
            let _e451 = ownFalloff_u0028_i1_u003b_f1_u003b_f1_u003b((&param_33), (&param_34), (&param_35));
            attenuation = (((_e441 * _e442) / max(_e444, 0.01f)) * _e451);
            let _e453 = i_4;
            param_36 = ((4i * _e453) + 3i);
            let _e456 = lightTexel_u0028_i1_u003b((&param_36));
            settings = _e456;
            let _e458 = grid[3u];
            let _e460 = i_4;
            let _e464 = unnamed.localLights[0i][0u];
            more_1 = (i32(_e458) + (3i * (_e460 - i32(_e464))));
            let _e470 = intensity[3u];
            if (_e470 > 1.5f) {
                let _e472 = more_1;
                param_37 = _e472;
                let _e473 = lightTexel_u0028_i1_u003b((&param_37));
                local_17 = _e473.z;
            } else {
                local_17 = 0f;
            }
            let _e475 = local_17;
            size_2 = _e475;
            let _e476 = size_2;
            if (_e476 > 0f) {
                let _e478 = i_4;
                param_38 = ((4i * _e478) + 2i);
                let _e481 = lightTexel_u0028_i1_u003b((&param_38));
                axis_1 = _e481.xyz;
                let _e483 = delta;
                let _e485 = more_1;
                param_39 = (_e485 + 1i);
                let _e487 = lightTexel_u0028_i1_u003b((&param_39));
                let _e488 = more_1;
                param_40 = (_e488 + 2i);
                let _e490 = lightTexel_u0028_i1_u003b((&param_40));
                param_41 = -(_e483);
                let _e491 = axis_1;
                param_42 = _e491;
                param_43 = _e487.xyz;
                param_44 = _e490.xyz;
                let _e494 = size_2;
                param_45 = _e494;
                let _e495 = areaGlow_u0028_vf3_u003b_vf3_u003b_vf3_u003b_vf3_u003b_f1_u003b((&param_41), (&param_42), (&param_43), (&param_44), (&param_45));
                glow = _e495;
                let _e497 = glow[3u];
                if (_e497 <= 0f) {
                    continue;
                }
                let _e499 = d2_2;
                let _e502 = glow[3u];
                let _e504 = attenuation;
                attenuation = (_e504 * (max(_e499, 0.01f) * _e502));
                let _e506 = (*g_2);
                param_46 = _e506;
                let _e507 = (*ray_3);
                param_47 = _e507;
                let _e508 = glow;
                param_48 = _e508.xyz;
                let _e510 = areaPhase_u0028_f1_u003b_vf3_u003b_vf3_u003b((&param_46), (&param_47), (&param_48));
                scattered = _e510;
            } else {
                let _e512 = intensity[3u];
                if (_e512 > 0.5f) {
                    let _e514 = i_4;
                    param_49 = ((4i * _e514) + 2i);
                    let _e517 = lightTexel_u0028_i1_u003b((&param_49));
                    cone = _e517;
                    let _e518 = cone;
                    let _e520 = toward;
                    angle_1 = dot(_e518.xyz, -(_e520));
                    let _e523 = angle_1;
                    let _e525 = cone[3u];
                    if (_e523 <= _e525) {
                        continue;
                    }
                    let _e528 = settings[0u];
                    let _e530 = cone[3u];
                    if (_e528 > _e530) {
                        let _e533 = cone[3u];
                        let _e535 = settings[0u];
                        let _e536 = angle_1;
                        let _e538 = attenuation;
                        attenuation = (_e538 * smoothstep(_e533, _e535, _e536));
                    }
                }
            }
            let _e541 = settings[2u];
            let _e542 = size_2;
            if (_e542 > 0f) {
                let _e544 = scattered;
                local_18 = _e544;
            } else {
                let _e545 = (*ray_3);
                let _e546 = toward;
                let _e548 = (*g_2);
                param_50 = _e548;
                param_51 = dot(_e545, _e546);
                let _e549 = phase_u0028_f1_u003b_f1_u003b((&param_50), (&param_51));
                local_18 = _e549;
            }
            let _e550 = local_18;
            let _e552 = attenuation;
            attenuation = (_e552 * (_e541 * _e550));
            let _e554 = attenuation;
            let _e555 = (_e554 > 0f);
            phi_2797_ = _e555;
            if _e555 {
                let _e557 = settings[1u];
                phi_2797_ = (_e557 > 0.5f);
            }
            let _e560 = phi_2797_;
            if _e560 {
                let _e561 = i_4;
                param_52 = _e561;
                let _e563 = settings[1u];
                param_53 = _e563;
                let _e565 = intensity[3u];
                param_54 = _e565;
                let _e566 = source;
                param_55 = _e566.xyz;
                let _e568 = (*p_4);
                param_56 = _e568;
                let _e569 = lampVisibility_u0028_i1_u003b_f1_u003b_f1_u003b_vf3_u003b_vf3_u003b((&param_52), (&param_53), (&param_54), (&param_55), (&param_56));
                let _e570 = attenuation;
                attenuation = (_e570 * _e569);
            }
            let _e572 = intensity;
            let _e574 = attenuation;
            let _e576 = sum;
            sum = (_e576 + (_e572.xyz * _e574));
            continue;
        } else {
            break;
        }
        continuing {
            let _e578 = k_1;
            k_1 = (_e578 + 1i);
        }
    }
    let _e580 = sum;
    return _e580;
}

fn dropLight_u0028_vf3_u003b_f1_u003b_vf3_u003b_vf3_u003b_f1_u003b_vi2_u003b_b1_u003b_f1_u003b(p_5: ptr<function, vec3<f32>>, t: ptr<function, f32>, ray_4: ptr<function, vec3<f32>>, l_1: ptr<function, vec3<f32>>, time: ptr<function, f32>, tile_1: ptr<function, vec2<i32>>, clouds: ptr<function, bool>, sun: ptr<function, f32>) -> vec3<f32> {
    var sky: vec3<f32>;
    var param_57: vec3<f32>;
    var param_58: f32;
    var param_59: vec2<i32>;
    var param_60: vec3<f32>;
    var param_61: f32;
    var lit_1: f32;
    var param_62: vec3<f32>;
    var param_63: vec3<f32>;
    var param_64: vec3<f32>;
    var param_65: vec3<f32>;
    var param_66: vec4<f32>;
    var param_67: vec4<f32>;

    let _e264 = unnamed_1.fogData[5i];
    let _e270 = unnamed.weatherData[1i][2u];
    let _e273 = unnamed.weatherData[3i];
    sky = ((_e264.xyz * 3.1415927f) + (_e273.xyz * _e270));
    let _e280 = unnamed_1.fogData[4i][1u];
    if (_e280 > 0f) {
        let _e285 = unnamed_1.fogData[4i][1u];
        let _e287 = (*p_5);
        param_57 = _e287;
        let _e288 = (*t);
        param_58 = _e288;
        let _e289 = (*tile_1);
        param_59 = _e289;
        let _e290 = (*ray_4);
        param_60 = _e290;
        param_61 = 0f;
        let _e291 = localScatter_u0028_vf3_u003b_f1_u003b_vi2_u003b_vf3_u003b_f1_u003b((&param_57), (&param_58), (&param_59), (&param_60), (&param_61));
        let _e293 = sky;
        sky = (_e293 + (_e291 * (_e285 * 4f)));
    }
    let _e296 = (*l_1)[1u];
    lit_1 = (0.5f * max(_e296, 0f));
    let _e299 = lit_1;
    if (_e299 > 0f) {
        let _e301 = (*p_5);
        param_62 = _e301;
        let _e302 = sunShadow_u0028_vf3_u003b((&param_62));
        let _e303 = (*p_5);
        param_63 = _e303;
        let _e304 = smokeSun_u0028_vf3_u003b((&param_63));
        let _e306 = lit_1;
        lit_1 = (_e306 * (_e302 * _e304));
    }
    let _e308 = (*clouds);
    let _e309 = lit_1;
    if (_e308 && (_e309 > 0f)) {
        let _e312 = (*p_5);
        param_64 = _e312;
        let _e313 = (*l_1);
        param_65 = _e313;
        let _e315 = unnamed.cloudLayer;
        param_66 = _e315;
        let _e317 = unnamed.cloudMap;
        param_67 = _e317;
        let _e318 = cloudShadow_u0028_vf3_u003b_vf3_u003b_vf4_u003b_vf4_u003b((&param_64), (&param_65), (&param_66), (&param_67));
        let _e319 = lit_1;
        lit_1 = (_e319 * _e318);
    }
    let _e323 = unnamed.weatherData[20i];
    let _e325 = sky;
    let _e326 = (*sun);
    let _e327 = lit_1;
    let _e331 = unnamed_1.fogData[48i];
    return (_e323.xyz * (_e325 + (_e331.xyz * (_e326 * _e327))));
}

fn rainHeight_u0028_vi2_u003b_i1_u003b(at_5: ptr<function, vec2<i32>>, layer_1: ptr<function, i32>) -> f32 {
    var side_3: i32;

    let _e247 = unnamed.rainMap[2i][1u];
    side_3 = i32(_e247);
    let _e249 = side_3;
    let _e251 = (*at_5);
    (*at_5) = (_e251 & vec2((_e249 - 1i)));
    let _e254 = (*layer_1);
    let _e255 = side_3;
    let _e261 = (*at_5)[0u];
    let _e266 = (*at_5)[1u];
    let _e268 = textureLoad(localLightDataTexture, vec2<i32>(((256i + (_e254 * (_e255 >> u32(2i)))) + (_e261 >> u32(2i))), _e266), 0i);
    let _e270 = (*at_5)[0u];
    let _e271 = (_e270 & 3i);
    return select(select(select(_e268[0i], _e268[1i], (1i == _e271)), _e268[2i], (2i == _e271)), _e268[3i], (3i == _e271));
}

fn mapCover_u0028_vf3_u003b_vf3_u003b_i1_u003b(p_6: ptr<function, vec3<f32>>, n_2: ptr<function, vec3<f32>>, layer_2: ptr<function, i32>) -> f32 {
    var local_19: f32;
    var window: vec4<f32>;
    var at_6: vec2<f32>;
    var height: f32;
    var first_2: vec2<f32>;
    var inside_1: vec2<f32>;
    var texel_4: vec2<i32>;
    var f_3: vec2<f32>;
    var above: vec4<f32>;
    var param_68: vec2<i32>;
    var param_69: i32;
    var param_70: vec2<i32>;
    var param_71: i32;
    var param_72: vec2<i32>;
    var param_73: i32;
    var param_74: vec2<i32>;
    var param_75: i32;
    var covered: vec4<f32>;
    var phi_831_: bool;

    let _e262 = (*layer_2);
    if (_e262 == 0i) {
        let _e267 = unnamed.rainMap[2i][2u];
        local_19 = _e267;
    } else {
        let _e271 = unnamed.rainMap[2i][3u];
        local_19 = _e271;
    }
    let _e272 = local_19;
    if (_e272 < 0.5f) {
        return 0f;
    }
    let _e274 = (*layer_2);
    let _e277 = unnamed.rainMap[_e274];
    window = _e277;
    let _e278 = (*p_6);
    let _e280 = window;
    let _e283 = (*p_6)[1u];
    let _e289 = unnamed.rainMap[2i][0u];
    let _e292 = (*n_2);
    at_6 = ((((_e278.xz + (_e280.zw * _e283)) / vec2(_e289)) + (_e292.xz * 1.5f)) - vec2(0.5f));
    let _e299 = (*p_6)[1u];
    let _e303 = unnamed.rainMap[2i][0u];
    let _e306 = (*n_2)[1u];
    height = (_e299 + ((1.5f * _e303) * _e306));
    let _e309 = at_6;
    first_2 = floor(_e309);
    let _e311 = first_2;
    let _e312 = window;
    inside_1 = (_e311 - _e312.xy);
    let _e315 = inside_1;
    let _e317 = any((_e315 < vec2<f32>(0f, 0f)));
    phi_831_ = _e317;
    if !(_e317) {
        let _e319 = inside_1;
        let _e323 = unnamed.rainMap[2i][1u];
        phi_831_ = any((_e319 >= vec2((_e323 - 1f))));
    }
    let _e329 = phi_831_;
    if _e329 {
        return 0f;
    }
    let _e330 = first_2;
    texel_4 = vec2<i32>(_e330);
    let _e332 = at_6;
    let _e333 = first_2;
    f_3 = (_e332 - _e333);
    let _e335 = texel_4;
    param_68 = _e335;
    let _e336 = (*layer_2);
    param_69 = _e336;
    let _e337 = rainHeight_u0028_vi2_u003b_i1_u003b((&param_68), (&param_69));
    let _e338 = texel_4;
    param_70 = (_e338 + vec2<i32>(1i, 0i));
    let _e340 = (*layer_2);
    param_71 = _e340;
    let _e341 = rainHeight_u0028_vi2_u003b_i1_u003b((&param_70), (&param_71));
    let _e342 = texel_4;
    param_72 = (_e342 + vec2<i32>(0i, 1i));
    let _e344 = (*layer_2);
    param_73 = _e344;
    let _e345 = rainHeight_u0028_vi2_u003b_i1_u003b((&param_72), (&param_73));
    let _e346 = texel_4;
    param_74 = (_e346 + vec2<i32>(1i, 1i));
    let _e348 = (*layer_2);
    param_75 = _e348;
    let _e349 = rainHeight_u0028_vi2_u003b_i1_u003b((&param_74), (&param_75));
    above = vec4<f32>(_e337, _e341, _e345, _e349);
    let _e351 = above;
    let _e352 = height;
    covered = select(vec4<f32>(0f, 0f, 0f, 0f), vec4<f32>(1f, 1f, 1f, 1f), (_e351 > vec4(_e352)));
    let _e357 = covered[0u];
    let _e359 = covered[1u];
    let _e361 = f_3[0u];
    let _e364 = covered[2u];
    let _e366 = covered[3u];
    let _e368 = f_3[0u];
    let _e371 = f_3[1u];
    return mix(mix(_e357, _e359, _e361), mix(_e364, _e366, _e368), _e371);
}

fn shelterCover_u0028_vf3_u003b(p_7: ptr<function, vec3<f32>>) -> f32 {
    var count_2: i32;
    var slant: vec2<f32>;
    var cover: f32;
    var i_5: i32;
    var lo: vec3<f32>;
    var hi: vec3<f32>;
    var h_1: f32;
    var q_3: vec2<f32>;
    var inside_2: f32;
    var edge_1: f32;

    let _e255 = unnamed.weatherData[1i][3u];
    count_2 = i32(_e255);
    let _e259 = unnamed.weatherData[2i];
    let _e264 = unnamed.weatherData[3i][3u];
    slant = (_e259.xy / vec2(max(_e264, 0.001f)));
    cover = 0f;
    i_5 = 0i;
    loop {
        let _e268 = i_5;
        if (_e268 < 8i) {
            let _e270 = i_5;
            let _e271 = count_2;
            if (_e270 >= _e271) {
                break;
            }
            let _e273 = i_5;
            let _e278 = unnamed.weatherData[(4i + (2i * _e273))];
            lo = _e278.xyz;
            let _e280 = i_5;
            let _e285 = unnamed.weatherData[(5i + (2i * _e280))];
            hi = _e285.xyz;
            let _e288 = lo[1u];
            let _e290 = (*p_7)[1u];
            h_1 = (_e288 - _e290);
            let _e292 = h_1;
            if (_e292 < 0f) {
                continue;
            }
            let _e294 = (*p_7);
            let _e296 = slant;
            let _e297 = h_1;
            q_3 = (_e294.xz - (_e296 * _e297));
            let _e301 = q_3[0u];
            let _e303 = lo[0u];
            let _e306 = hi[0u];
            let _e308 = q_3[0u];
            let _e312 = q_3[1u];
            let _e314 = lo[2u];
            let _e317 = hi[2u];
            let _e319 = q_3[1u];
            inside_2 = min(min((_e301 - _e303), (_e306 - _e308)), min((_e312 - _e314), (_e317 - _e319)));
            let _e323 = h_1;
            edge_1 = (0.08f + (0.03f * _e323));
            let _e326 = cover;
            let _e327 = edge_1;
            let _e329 = edge_1;
            let _e330 = inside_2;
            cover = max(_e326, smoothstep(-(_e327), _e329, _e330));
            continue;
        } else {
            break;
        }
        continuing {
            let _e333 = i_5;
            i_5 = (_e333 + 1i);
        }
    }
    let _e335 = cover;
    return _e335;
}

fn airCover_u0028_vf3_u003b_i1_u003b(p_8: ptr<function, vec3<f32>>, layer_3: ptr<function, i32>) -> f32 {
    var param_76: vec3<f32>;
    var param_77: vec3<f32>;
    var param_78: vec3<f32>;
    var param_79: i32;

    let _e247 = (*p_8);
    param_76 = _e247;
    let _e248 = shelterCover_u0028_vf3_u003b((&param_76));
    let _e249 = (*p_8);
    param_77 = _e249;
    param_78 = vec3<f32>(0f, 1f, 0f);
    let _e250 = (*layer_3);
    param_79 = _e250;
    let _e251 = mapCover_u0028_vf3_u003b_vf3_u003b_i1_u003b((&param_77), (&param_78), (&param_79));
    return max(_e248, _e251);
}

fn hash21_u0028_vf2_u003b(p_9: ptr<function, vec2<f32>>) -> f32 {
    var a_4: vec3<f32>;

    let _e243 = (*p_9);
    a_4 = fract((_e243.xyx * vec3<f32>(0.1031f, 0.103f, 0.0973f)));
    let _e247 = a_4;
    let _e248 = a_4;
    let _e253 = a_4;
    a_4 = (_e253 + vec3(dot(_e247, (_e248.yzx + vec3(33.33f)))));
    let _e257 = a_4[0u];
    let _e259 = a_4[1u];
    let _e262 = a_4[2u];
    return fract(((_e257 + _e259) * _e262));
}

fn precipitation_u0028_vf3_u003b_vf3_u003b_f1_u003b_f1_u003b_vf3_u003b_vi2_u003b_b1_u003b_f1_u003b_f1_u003b_f1_u003b_vf3_u003b(eye: ptr<function, vec3<f32>>, ray_5: ptr<function, vec3<f32>>, dist: ptr<function, f32>, time_1: ptr<function, f32>, l_2: ptr<function, vec3<f32>>, tile_2: ptr<function, vec2<i32>>, clouds_1: ptr<function, bool>, clearing: ptr<function, f32>, limit: ptr<function, f32>, pixelAngle: ptr<function, f32>, glow_1: ptr<function, vec3<f32>>) -> vec4<f32> {
    var rain: f32;
    var snow: f32;
    var flat2_: f32;
    var flatLength: f32;
    var angle_2: f32;
    var tangent: vec2<f32>;
    var sum_1: vec3<f32>;
    var covered_1: f32;
    var layer_4: i32;
    var radius: f32;
    var t_1: f32;
    var p_10: vec3<f32>;
    var u_1: f32;
    var seed: f32;
    var lean: f32;
    var turn: f32;
    var seen_1: f32;
    var around: f32;
    var width: f32;
    var x_1: f32;
    var column: f32;
    var y_1: f32;
    var param_80: vec2<f32>;
    var cell_1: vec2<f32>;
    var param_81: vec2<f32>;
    var real: f32;
    var drawn: f32;
    var across_2: f32;
    var param_82: vec2<f32>;
    var along: f32;
    var param_83: vec2<f32>;
    var a_5: f32;
    var param_84: vec2<f32>;
    var param_85: vec3<f32>;
    var param_86: i32;
    var param_87: vec3<f32>;
    var param_88: f32;
    var param_89: vec3<f32>;
    var param_90: vec3<f32>;
    var param_91: f32;
    var param_92: vec2<i32>;
    var param_93: bool;
    var param_94: f32;
    var fall: f32;
    var x_2: f32;
    var y_2: f32;
    var cell_2: vec2<f32>;
    var param_95: vec2<f32>;
    var center: vec2<f32>;
    var param_96: vec2<f32>;
    var param_97: vec2<f32>;
    var param_98: vec2<f32>;
    var r: f32;
    var a_6: f32;
    var param_99: vec3<f32>;
    var param_100: i32;
    var param_101: vec3<f32>;
    var param_102: f32;
    var param_103: vec3<f32>;
    var param_104: vec3<f32>;
    var param_105: f32;
    var param_106: vec2<i32>;
    var param_107: bool;
    var param_108: f32;
    var phi_3930_: bool;
    var phi_4072_: bool;

    (*glow_1) = vec3<f32>(0f, 0f, 0f);
    let _e319 = unnamed.weatherData[21i][0u];
    rain = _e319;
    let _e323 = unnamed.weatherData[21i][1u];
    snow = _e323;
    let _e324 = (*ray_5);
    let _e326 = (*ray_5);
    flat2_ = dot(_e324.xz, _e326.xz);
    let _e329 = rain;
    let _e330 = snow;
    let _e333 = flat2_;
    if (((_e329 + _e330) <= 0f) || (_e333 < 0.0001f)) {
        return vec4<f32>(0f, 0f, 0f, 0f);
    }
    let _e336 = flat2_;
    flatLength = sqrt(_e336);
    let _e339 = (*ray_5)[2u];
    let _e341 = (*ray_5)[0u];
    angle_2 = atan2(_e339, _e341);
    let _e344 = (*ray_5)[2u];
    let _e347 = (*ray_5)[0u];
    let _e349 = flatLength;
    tangent = (vec2<f32>(-(_e344), _e347) / vec2(_e349));
    sum_1 = vec3<f32>(0f, 0f, 0f);
    covered_1 = 0f;
    layer_4 = 0i;
    loop {
        let _e352 = layer_4;
        if (_e352 < 6i) {
            let _e354 = layer_4;
            radius = (1.5f * exp2(f32(_e354)));
            let _e358 = radius;
            let _e359 = flatLength;
            t_1 = (_e358 / _e359);
            let _e361 = t_1;
            let _e362 = (*dist);
            if (_e361 >= _e362) {
                break;
            }
            let _e364 = (*eye);
            let _e365 = (*ray_5);
            let _e366 = t_1;
            p_10 = (_e364 + (_e365 * _e366));
            let _e369 = angle_2;
            let _e370 = radius;
            u_1 = (_e369 * _e370);
            let _e372 = layer_4;
            seed = (f32(_e372) * 13.7f);
            let _e376 = p_10[1u];
            let _e378 = (*eye)[1u];
            let _e382 = unnamed.weatherData[2i];
            let _e384 = tangent;
            lean = ((_e376 - _e378) * dot(_e382.xy, _e384));
            let _e388 = p_10[1u];
            let _e390 = (*eye)[1u];
            let _e394 = unnamed.weatherData[2i];
            let _e396 = (*ray_5);
            let _e400 = flatLength;
            let _e401 = radius;
            turn = (((_e388 - _e390) * dot(_e394.xy, _e396.xz)) / (_e400 * _e401));
            let _e404 = covered_1;
            let _e406 = (*clearing);
            let _e408 = t_1;
            let _e409 = (*limit);
            seen_1 = ((1f - _e404) * pow(max(_e406, 0.000001f), min((_e408 / _e409), 1f)));
            let _e414 = rain;
            if (_e414 > 0f) {
                let _e416 = radius;
                let _e418 = radius;
                around = floor(((6.2831855f * _e416) / (0.09f + (0.02f * _e418))));
                let _e423 = radius;
                let _e425 = around;
                width = ((6.2831855f * _e423) / _e425);
                let _e427 = u_1;
                let _e428 = lean;
                let _e431 = width;
                x_1 = ((_e427 + (_e428 / 9f)) / _e431);
                let _e433 = x_1;
                let _e434 = floor(_e433);
                let _e435 = around;
                column = (_e434 - (floor((_e434 / _e435)) * _e435));
                let _e441 = p_10[1u];
                let _e442 = (*time_1);
                let _e446 = column;
                let _e447 = seed;
                param_80 = vec2<f32>(_e446, (_e447 + 5.3f));
                let _e450 = hash21_u0028_vf2_u003b((&param_80));
                y_1 = (((_e441 + (9f * _e442)) / 1.2f) + _e450);
                let _e452 = column;
                let _e453 = y_1;
                let _e456 = seed;
                cell_1 = (vec2<f32>(_e452, floor(_e453)) + vec2(_e456));
                let _e459 = cell_1;
                param_81 = _e459;
                let _e460 = hash21_u0028_vf2_u003b((&param_81));
                let _e461 = rain;
                if (_e460 < _e461) {
                    let _e463 = radius;
                    real = (0.0015f + (0.0005f * _e463));
                    let _e466 = real;
                    let _e467 = (*pixelAngle);
                    let _e468 = t_1;
                    let _e471 = width;
                    drawn = min(max(_e466, (_e467 * _e468)), (0.2f * _e471));
                    let _e474 = x_1;
                    let _e477 = cell_1;
                    param_82 = (_e477 + vec2(3.1f));
                    let _e480 = hash21_u0028_vf2_u003b((&param_82));
                    let _e484 = width;
                    let _e486 = drawn;
                    across_2 = ((abs(((fract(_e474) - 0.2f) - (0.6f * _e480))) * _e484) / _e486);
                    let _e488 = y_1;
                    let _e490 = cell_1;
                    param_83 = (_e490 + vec2(7.7f));
                    let _e493 = hash21_u0028_vf2_u003b((&param_83));
                    along = (((fract(_e488) - (_e493 * 0.5833333f)) * 1.2f) / 0.5f);
                    let _e498 = across_2;
                    let _e501 = along;
                    let _e503 = along;
                    let _e508 = real;
                    let _e509 = drawn;
                    a_5 = ((max((1f - _e498), 0f) * clamp(((5f * _e501) * (1f - _e503)), 0f, 1f)) * min((_e508 / _e509), 1f));
                    let _e513 = cell_1;
                    param_84 = (_e513 + vec2(11.9f));
                    let _e516 = hash21_u0028_vf2_u003b((&param_84));
                    let _e519 = radius;
                    let _e521 = (*dist);
                    let _e522 = t_1;
                    let _e526 = turn;
                    let _e532 = a_5;
                    a_5 = (_e532 * (((0.3f * (0.5f + _e516)) * smoothstep(0f, (0.1f * _e519), (_e521 - _e522))) * smoothstep(0.1f, 0.4f, abs((1f - (_e526 / 9f))))));
                    let _e534 = a_5;
                    let _e535 = (_e534 > 0f);
                    phi_3930_ = _e535;
                    if _e535 {
                        let _e536 = p_10;
                        param_85 = _e536;
                        param_86 = 0i;
                        let _e537 = airCover_u0028_vf3_u003b_i1_u003b((&param_85), (&param_86));
                        phi_3930_ = (_e537 <= 0.5f);
                    }
                    let _e540 = phi_3930_;
                    if _e540 {
                        let _e541 = a_5;
                        let _e542 = seen_1;
                        let _e544 = p_10;
                        param_87 = _e544;
                        let _e545 = t_1;
                        param_88 = _e545;
                        let _e546 = (*ray_5);
                        param_89 = _e546;
                        let _e547 = (*l_2);
                        param_90 = _e547;
                        let _e548 = (*time_1);
                        param_91 = _e548;
                        let _e549 = (*tile_2);
                        param_92 = _e549;
                        let _e550 = (*clouds_1);
                        param_93 = _e550;
                        param_94 = 0.6f;
                        let _e551 = dropLight_u0028_vf3_u003b_f1_u003b_vf3_u003b_vf3_u003b_f1_u003b_vi2_u003b_b1_u003b_f1_u003b((&param_87), (&param_88), (&param_89), (&param_90), (&param_91), (&param_92), (&param_93), (&param_94));
                        let _e553 = (*glow_1);
                        (*glow_1) = (_e553 + (_e551 * (_e541 * _e542)));
                    }
                }
            }
            let _e555 = snow;
            let _e557 = layer_4;
            if ((_e555 > 0f) && (_e557 < 4i)) {
                fall = 1.4f;
                let _e560 = u_1;
                let _e561 = lean;
                let _e562 = fall;
                x_2 = (_e560 + (_e561 / _e562));
                let _e566 = p_10[1u];
                let _e567 = fall;
                let _e568 = (*time_1);
                y_2 = (_e566 + (_e567 * _e568));
                let _e571 = x_2;
                let _e572 = y_2;
                let _e577 = seed;
                cell_2 = ((floor((vec2<f32>(_e571, _e572) / vec2(0.35f))) + vec2(_e577)) + vec2(41f));
                let _e582 = cell_2;
                param_95 = _e582;
                let _e583 = hash21_u0028_vf2_u003b((&param_95));
                let _e584 = snow;
                if (_e583 < _e584) {
                    let _e586 = x_2;
                    let _e587 = y_2;
                    let _e594 = cell_2;
                    param_96 = (_e594 + vec2(1.3f));
                    let _e597 = hash21_u0028_vf2_u003b((&param_96));
                    let _e598 = cell_2;
                    param_97 = (_e598 + vec2(9.1f));
                    let _e601 = hash21_u0028_vf2_u003b((&param_97));
                    center = (((floor((vec2<f32>(_e586, _e587) / vec2(0.35f))) + vec2(0.2f)) + (vec2<f32>(_e597, _e601) * 0.6f)) * 0.35f);
                    let _e606 = (*time_1);
                    let _e608 = cell_2;
                    param_98 = (_e608 + vec2(4.4f));
                    let _e611 = hash21_u0028_vf2_u003b((&param_98));
                    let _e617 = center[0u];
                    center[0u] = (_e617 + (0.06f * sin(((_e606 * 1.7f) + (6.28f * _e611)))));
                    let _e620 = x_2;
                    let _e621 = y_2;
                    let _e623 = center;
                    let _e626 = radius;
                    r = (length((vec2<f32>(_e620, _e621) - _e623)) / (0.012f + (0.004f * _e626)));
                    let _e630 = r;
                    let _e634 = turn;
                    let _e635 = fall;
                    a_6 = (((1f - smoothstep(0.5f, 1f, _e630)) * 0.85f) * smoothstep(0.1f, 0.4f, abs((1f - (_e634 / _e635)))));
                    let _e641 = a_6;
                    let _e642 = (_e641 > 0f);
                    phi_4072_ = _e642;
                    if _e642 {
                        let _e643 = p_10;
                        param_99 = _e643;
                        param_100 = 1i;
                        let _e644 = airCover_u0028_vf3_u003b_i1_u003b((&param_99), (&param_100));
                        phi_4072_ = (_e644 <= 0.5f);
                    }
                    let _e647 = phi_4072_;
                    if _e647 {
                        let _e648 = a_6;
                        let _e649 = covered_1;
                        let _e653 = p_10;
                        param_101 = _e653;
                        let _e654 = t_1;
                        param_102 = _e654;
                        let _e655 = (*ray_5);
                        param_103 = _e655;
                        let _e656 = (*l_2);
                        param_104 = _e656;
                        let _e657 = (*time_1);
                        param_105 = _e657;
                        let _e658 = (*tile_2);
                        param_106 = _e658;
                        let _e659 = (*clouds_1);
                        param_107 = _e659;
                        param_108 = 1f;
                        let _e660 = dropLight_u0028_vf3_u003b_f1_u003b_vf3_u003b_vf3_u003b_f1_u003b_vi2_u003b_b1_u003b_f1_u003b((&param_101), (&param_102), (&param_103), (&param_104), (&param_105), (&param_106), (&param_107), (&param_108));
                        let _e662 = sum_1;
                        sum_1 = (_e662 + (_e660 * ((_e648 * (1f - _e649)) * 0.9f)));
                        let _e664 = a_6;
                        let _e665 = covered_1;
                        let _e668 = covered_1;
                        covered_1 = (_e668 + (_e664 * (1f - _e665)));
                    }
                }
            }
            continue;
        } else {
            break;
        }
        continuing {
            let _e670 = layer_4;
            layer_4 = (_e670 + 1i);
        }
    }
    let _e672 = sum_1;
    let _e673 = covered_1;
    return vec4<f32>(_e672.x, _e672.y, _e672.z, _e673);
}

fn cloudDensity_u0028_vf3_u003b_i1_u003b(p_11: ptr<function, vec3<f32>>, detail: ptr<function, i32>) -> vec2<f32> {
    var h_2: f32;
    var q_4: vec3<f32>;
    var field: f32;
    var place: f32;
    var top: f32;
    var y_3: f32;
    var spread: f32;
    var fold: f32;
    var body: f32;
    var left: f32;
    var local_20: f32;
    var density: f32;

    let _e256 = (*p_11)[1u];
    let _e260 = unnamed_1.fogData[6i][0u];
    let _e265 = unnamed_1.fogData[6i][1u];
    h_2 = ((_e256 - _e260) / _e265);
    let _e267 = h_2;
    let _e269 = h_2;
    if ((_e267 <= 0f) || (_e269 >= 1f)) {
        return vec2<f32>(0f, 0f);
    }
    let _e273 = (*p_11)[0u];
    let _e277 = unnamed_1.fogData[7i][0u];
    let _e280 = (*p_11)[1u];
    let _e284 = unnamed_1.fogData[6i][0u];
    let _e287 = (*p_11)[2u];
    let _e291 = unnamed_1.fogData[7i][1u];
    let _e297 = unnamed_1.fogData[7i][2u];
    q_4 = (vec3<f32>((_e273 - _e277), (_e280 - _e284), (_e287 - _e291)) / vec3(_e297));
    let _e300 = q_4;
    let _e302 = (_e300.xz * 0.23f);
    let _e306 = textureSampleLevel(cloudNoiseTexture, cloudNoiseSampler, vec3<f32>(_e302.x, _e302.y, 0.13f), 0f);
    let _e309 = q_4;
    let _e312 = ((mat2x2<f32>(vec2<f32>(0.8f, 0.6f), vec2<f32>(-0.6f, 0.8f)) * _e309.xz) * 0.57f);
    let _e316 = textureSampleLevel(cloudNoiseTexture, cloudNoiseSampler, vec3<f32>(_e312.x, _e312.y, 0.71f), 0f);
    field = ((0.62f * _e306.w) + (0.38f * _e316.w));
    let _e320 = field;
    let _e324 = unnamed_1.fogData[50i][0u];
    let _e329 = unnamed_1.fogData[50i][1u];
    place = clamp(((_e320 - _e324) * _e329), 0f, 1f);
    let _e332 = place;
    if (_e332 <= 0f) {
        return vec2<f32>(0f, 0f);
    }
    let _e334 = place;
    let _e338 = unnamed_1.fogData[49i][0u];
    top = (0.25f + (_e334 * mix(0.25f, 0.75f, _e338)));
    let _e342 = h_2;
    let _e343 = top;
    y_3 = (_e342 / _e343);
    let _e345 = y_3;
    if (_e345 >= 1f) {
        return vec2<f32>(0f, 0f);
    }
    let _e350 = unnamed_1.fogData[49i][0u];
    let _e352 = h_2;
    spread = (smoothstep(0.55f, 1f, _e350) * smoothstep(0.6f, 0.85f, _e352));
    let _e355 = h_2;
    let _e359 = unnamed_1.fogData[49i][0u];
    let _e364 = unnamed_1.fogData[49i][0u];
    let _e366 = q_4;
    let _e368 = (_e366.xz * 0.9f);
    let _e372 = textureSampleLevel(cloudNoiseTexture, cloudNoiseSampler, vec3<f32>(_e368.x, _e368.y, 0.37f), 0f);
    fold = (_e355 - (((0.1f * _e359) * _e364) * _e372.x));
    let _e376 = place;
    let _e378 = spread;
    let _e379 = place;
    let _e382 = y_3;
    let _e383 = y_3;
    let _e390 = unnamed_1.fogData[49i][0u];
    let _e395 = unnamed_1.fogData[49i][0u];
    let _e398 = fold;
    body = ((mix(sqrt(_e376), 1f, (_e378 * _e379)) * (1f - (_e382 * _e383))) * smoothstep(0f, (0.05f + ((0.12f * _e390) * _e395)), _e398));
    let _e401 = body;
    if (_e401 <= 0.05f) {
        return vec2<f32>(0f, 0f);
    }
    let _e406 = unnamed_1.fogData[49i][1u];
    let _e409 = q_4[1u];
    q_4[1u] = (_e409 - (0.1f * _e406));
    let _e412 = body;
    let _e413 = q_4;
    let _e415 = textureSampleLevel(cloudNoiseTexture, cloudNoiseSampler, (_e413 * 0.62f), 0f);
    left = (_e412 - (0.7f * (1f - _e415.x)));
    let _e420 = left;
    if (_e420 <= 0f) {
        return vec2<f32>(0f, 0f);
    }
    let _e422 = (*detail);
    if (_e422 > 0i) {
        let _e424 = (*detail);
        if (_e424 > 1i) {
            let _e426 = q_4;
            let _e428 = textureSampleLevel(cloudNoiseTexture, cloudNoiseSampler, (_e426 * vec3<f32>(2.3f, 2.7f, 2.3f)), 0f);
            local_20 = (1f - _e428.y);
        } else {
            local_20 = 0.45f;
        }
        let _e431 = local_20;
        let _e433 = left;
        left = (_e433 - (0.3f * _e431));
    }
    let _e438 = unnamed_1.fogData[6i][3u];
    let _e439 = left;
    let _e446 = unnamed_1.fogData[49i][0u];
    let _e449 = h_2;
    density = ((_e438 * clamp((7f * _e439), 0f, 1f)) * mix((0.6f - (0.35f * _e446)), 1f, smoothstep(0f, 0.3f, _e449)));
    let _e453 = density;
    let _e458 = unnamed_1.fogData[6i][3u];
    let _e462 = unnamed_1.fogData[6i][1u];
    let _e464 = top;
    let _e465 = h_2;
    let _e468 = place;
    return vec2<f32>(max(_e453, 0f), (((_e458 * _e462) * (_e464 - _e465)) * _e468));
}

fn cloudPhase_u0028_f1_u003b_f1_u003b(g_3: ptr<function, f32>, c_5: ptr<function, f32>) -> f32 {
    var d_2: f32;

    let _e244 = (*g_3);
    let _e245 = (*g_3);
    let _e248 = (*g_3);
    let _e250 = (*c_5);
    d_2 = ((1f + (_e244 * _e245)) - ((2f * _e248) * _e250));
    let _e253 = (*g_3);
    let _e254 = (*g_3);
    let _e257 = d_2;
    let _e259 = d_2;
    return ((1f - (_e253 * _e254)) / ((12.566371f * _e257) * sqrt(_e259)));
}

fn marchClouds_u0028_vf3_u003b_vf3_u003b_vf2_u003b_f1_u003b(eye_1: ptr<function, vec3<f32>>, ray_6: ptr<function, vec3<f32>>, span: ptr<function, vec2<f32>>, offset_1: ptr<function, f32>) -> vec4<f32> {
    var l_3: vec3<f32>;
    var local_21: vec3<f32>;
    var steps: f32;
    var facing: f32;
    var sun_1: vec3<f32>;
    var local_22: vec3<f32>;
    var reach: f32;
    var ratio_1: f32;
    var behind: f32;
    var grow: f32;
    var t_2: f32;
    var inside_3: i32;
    var light_1: vec3<f32>;
    var clear: f32;
    var far: f32;
    var round_: vec3<f32>;
    var param_109: f32;
    var param_110: f32;
    var param_111: f32;
    var param_112: f32;
    var param_113: f32;
    var param_114: f32;
    var param_115: f32;
    var param_116: f32;
    var k_2: i32;
    var dt: f32;
    var p_12: vec3<f32>;
    var param_117: vec3<f32>;
    var param_118: i32;
    var here: vec2<f32>;
    var param_119: vec3<f32>;
    var param_120: i32;
    var density_1: f32;
    var local_23: i32;
    var depth_2: f32;
    var at_7: f32;
    var stride: f32;
    var n_3: i32;
    var param_121: vec3<f32>;
    var param_122: i32;
    var beam: vec3<f32>;
    var lit_2: vec3<f32>;
    var pass_: f32;
    var share_2: f32;
    var cover_1: f32;
    var away: f32;
    var seen_2: f32;

    let _e294 = unnamed_1.fogData[1i];
    let _e298 = unnamed_1.fogData[1i];
    if (dot(_e294.xyz, _e298.xyz) > 0.000000000001f) {
        let _e304 = unnamed_1.fogData[1i];
        local_21 = normalize(_e304.xyz);
    } else {
        local_21 = vec3<f32>(0f, 0f, 0f);
    }
    let _e307 = local_21;
    l_3 = _e307;
    let _e311 = unnamed_1.fogData[4i][2u];
    steps = floor((24f + (2f * _e311)));
    let _e315 = (*ray_6);
    let _e316 = l_3;
    facing = dot(_e315, _e316);
    let _e319 = l_3[1u];
    if (_e319 > 0f) {
        let _e324 = unnamed_1.fogData[4i][0u];
        let _e328 = unnamed_1.fogData[48i];
        let _e332 = l_3[1u];
        local_22 = ((_e328.xyz * (3.1415927f * _e324)) * smoothstep(0f, 0.02f, _e332));
    } else {
        local_22 = vec3<f32>(0f, 0f, 0f);
    }
    let _e335 = local_22;
    sun_1 = _e335;
    let _e337 = (*span)[1u];
    let _e339 = (*span)[0u];
    reach = (_e337 - _e339);
    let _e342 = (*span)[1u];
    let _e344 = (*span)[0u];
    let _e346 = (*span)[1u];
    ratio_1 = clamp((_e342 / max(_e344, (0.02f * _e346))), 1.01f, 50f);
    let _e352 = (*span)[0u];
    let _e353 = reach;
    let _e354 = ratio_1;
    behind = (_e352 - (_e353 / (_e354 - 1f)));
    let _e358 = ratio_1;
    let _e359 = steps;
    grow = (pow(_e358, (1f / _e359)) - 1f);
    let _e364 = (*span)[0u];
    let _e365 = (*offset_1);
    let _e367 = (*span)[0u];
    let _e368 = behind;
    let _e371 = grow;
    t_2 = (_e364 + ((_e365 * (_e367 - _e368)) * _e371));
    inside_3 = 0i;
    light_1 = vec3<f32>(0f, 0f, 0f);
    clear = 1f;
    far = 0f;
    param_109 = 0.78f;
    let _e374 = facing;
    param_110 = _e374;
    let _e375 = cloudPhase_u0028_f1_u003b_f1_u003b((&param_109), (&param_110));
    param_111 = -0.25f;
    let _e377 = facing;
    param_112 = _e377;
    let _e378 = cloudPhase_u0028_f1_u003b_f1_u003b((&param_111), (&param_112));
    param_113 = 0.4f;
    let _e381 = facing;
    param_114 = _e381;
    let _e382 = cloudPhase_u0028_f1_u003b_f1_u003b((&param_113), (&param_114));
    param_115 = -0.12f;
    let _e384 = facing;
    param_116 = _e384;
    let _e385 = cloudPhase_u0028_f1_u003b_f1_u003b((&param_115), (&param_116));
    round_ = vec3<f32>(((0.68f * _e375) + (0.32f * _e378)), ((0.68f * _e382) + (0.32f * _e385)), 0.07957747f);
    k_2 = 0i;
    loop {
        let _e389 = k_2;
        if (_e389 < 640i) {
            let _e391 = t_2;
            let _e393 = (*span)[1u];
            let _e395 = clear;
            if ((_e391 >= _e393) || (_e395 < 0.01f)) {
                break;
            }
            let _e398 = t_2;
            let _e399 = behind;
            let _e401 = grow;
            dt = ((_e398 - _e399) * _e401);
            let _e403 = (*eye_1);
            let _e404 = (*ray_6);
            let _e405 = t_2;
            p_12 = (_e403 + (_e404 * _e405));
            let _e408 = inside_3;
            if (_e408 == 0i) {
                let _e410 = p_12;
                param_117 = _e410;
                param_118 = 0i;
                let _e411 = cloudDensity_u0028_vf3_u003b_i1_u003b((&param_117), (&param_118));
                if (_e411.x <= 0f) {
                    let _e414 = dt;
                    let _e415 = t_2;
                    t_2 = (_e415 + _e414);
                } else {
                    inside_3 = 8i;
                    let _e417 = t_2;
                    let _e418 = dt;
                    let _e422 = (*span)[0u];
                    let _e423 = (*offset_1);
                    let _e425 = dt;
                    t_2 = max((_e417 - (0.75f * _e418)), (_e422 + ((_e423 * 0.25f) * _e425)));
                }
                continue;
            }
            let _e429 = dt;
            let _e432 = (*span)[1u];
            let _e433 = t_2;
            dt = min((0.25f * _e429), (_e432 - _e433));
            let _e436 = t_2;
            let _e437 = behind;
            let _e440 = grow;
            let _e442 = t_2;
            t_2 = (_e442 + ((0.25f * (_e436 - _e437)) * _e440));
            let _e444 = p_12;
            param_119 = _e444;
            param_120 = 2i;
            let _e445 = cloudDensity_u0028_vf3_u003b_i1_u003b((&param_119), (&param_120));
            here = _e445;
            let _e447 = here[0u];
            density_1 = _e447;
            let _e448 = density_1;
            if (_e448 > 0f) {
                local_23 = 8i;
            } else {
                let _e450 = inside_3;
                local_23 = (_e450 - 1i);
            }
            let _e452 = local_23;
            inside_3 = _e452;
            let _e453 = density_1;
            if (_e453 <= 0f) {
                continue;
            }
            depth_2 = 0f;
            at_7 = 0f;
            let _e458 = unnamed_1.fogData[6i][1u];
            stride = (0.035f * _e458);
            let _e461 = sun_1[0u];
            let _e463 = sun_1[1u];
            let _e466 = sun_1[2u];
            if (((_e461 + _e463) + _e466) > 0f) {
                n_3 = 0i;
                loop {
                    let _e469 = n_3;
                    if (_e469 < 6i) {
                        let _e471 = p_12;
                        let _e472 = l_3;
                        let _e473 = at_7;
                        let _e474 = stride;
                        let _e479 = n_3;
                        param_121 = (_e471 + (_e472 * (_e473 + (0.5f * _e474))));
                        param_122 = select(1i, 2i, (_e479 < 2i));
                        let _e482 = cloudDensity_u0028_vf3_u003b_i1_u003b((&param_121), (&param_122));
                        let _e484 = stride;
                        let _e486 = depth_2;
                        depth_2 = (_e486 + (_e482.x * _e484));
                        let _e488 = stride;
                        let _e489 = at_7;
                        at_7 = (_e489 + _e488);
                        let _e491 = stride;
                        stride = (_e491 * 1.75f);
                        continue;
                    } else {
                        break;
                    }
                    continuing {
                        let _e493 = n_3;
                        n_3 = (_e493 + 1i);
                    }
                }
            }
            let _e495 = depth_2;
            beam = (exp((vec3<f32>(1f, 0.3f, 0.08f) * -(_e495))) * vec3<f32>(0.8f, 0.75f, 0.55f));
            let _e500 = sun_1;
            let _e501 = beam;
            let _e502 = round_;
            lit_2 = (_e500 * dot(_e501, _e502));
            let _e507 = unnamed_1.fogData[5i];
            let _e511 = unnamed_1.fogData[52i];
            let _e515 = here[1u];
            let _e521 = lit_2;
            lit_2 = (_e521 + ((_e507.xyz + _e511.xyz) * (0.3f + (1.2f / (1f + (0.11f * _e515))))));
            let _e523 = density_1;
            let _e525 = dt;
            pass_ = exp((-(_e523) * _e525));
            let _e528 = clear;
            let _e529 = pass_;
            share_2 = (_e528 * (1f - _e529));
            let _e532 = share_2;
            let _e533 = lit_2;
            let _e535 = light_1;
            light_1 = (_e535 + (_e533 * _e532));
            let _e537 = share_2;
            let _e538 = p_12;
            let _e539 = (*eye_1);
            let _e542 = far;
            far = (_e542 + (_e537 * distance(_e538, _e539)));
            let _e544 = pass_;
            let _e545 = clear;
            clear = (_e545 * _e544);
            continue;
        } else {
            break;
        }
        continuing {
            let _e547 = k_2;
            k_2 = (_e547 + 1i);
        }
    }
    let _e549 = clear;
    cover_1 = (1f - _e549);
    let _e551 = cover_1;
    if (_e551 < 0.0001f) {
        return vec4<f32>(0f, 0f, 0f, 1f);
    }
    let _e553 = far;
    let _e554 = cover_1;
    let _e559 = unnamed_1.fogData[49i][2u];
    away = ((_e553 / _e554) / _e559);
    let _e561 = away;
    let _e563 = away;
    let _e566 = away;
    seen_2 = (exp(((-6f * _e561) * _e563)) * (1f - smoothstep(0.75f, 1f, _e566)));
    let _e570 = light_1;
    let _e571 = seen_2;
    let _e572 = (_e570 * _e571);
    let _e573 = cover_1;
    let _e574 = seen_2;
    return vec4<f32>(_e572.x, _e572.y, _e572.z, (1f - (_e573 * _e574)));
}

fn cloudPicture_u0028_vf2_u003b(uv_5: ptr<function, vec2<f32>>) -> vec4<f32> {
    var size_3: vec2<f32>;
    var at_8: vec2<f32>;
    var f_4: vec2<f32>;
    var g_4: vec2<f32>;
    var a_7: vec2<f32>;
    var b_2: vec2<f32>;
    var d_3: vec2<f32>;
    var c_6: vec2<f32>;
    var low: vec2<f32>;
    var high: vec2<f32>;
    var first_3: vec2<f32>;
    var second: vec2<f32>;

    let _e254 = textureDimensions(cloudImageTexture, 0i);
    size_3 = vec2<f32>(vec2<i32>(_e254));
    let _e257 = (*uv_5);
    let _e258 = size_3;
    at_8 = ((_e257 * _e258) - vec2(0.5f));
    let _e262 = at_8;
    f_4 = fract(_e262);
    let _e264 = f_4;
    let _e265 = at_8;
    at_8 = (_e265 - _e264);
    let _e267 = f_4;
    g_4 = (vec2(1f) - _e267);
    let _e270 = g_4;
    let _e271 = g_4;
    let _e273 = g_4;
    a_7 = (((_e270 * _e271) * _e273) / vec2(6f));
    let _e277 = f_4;
    let _e279 = f_4;
    let _e281 = f_4;
    b_2 = (vec2(0.6666667f) - (((_e277 * 0.5f) * _e279) * (vec2(2f) - _e281)));
    let _e287 = f_4;
    let _e288 = f_4;
    let _e290 = f_4;
    d_3 = (((_e287 * _e288) * _e290) / vec2(6f));
    let _e294 = a_7;
    let _e297 = b_2;
    let _e299 = d_3;
    c_6 = (((vec2(1f) - _e294) - _e297) - _e299);
    let _e301 = a_7;
    let _e302 = b_2;
    low = (_e301 + _e302);
    let _e304 = c_6;
    let _e305 = d_3;
    high = (_e304 + _e305);
    let _e307 = at_8;
    let _e310 = b_2;
    let _e311 = low;
    let _e314 = size_3;
    first_3 = (((_e307 - vec2(0.5f)) + (_e310 / _e311)) / _e314);
    let _e316 = at_8;
    let _e319 = d_3;
    let _e320 = high;
    let _e323 = size_3;
    second = (((_e316 + vec2(1.5f)) + (_e319 / _e320)) / _e323);
    let _e326 = low[1u];
    let _e328 = low[0u];
    let _e329 = first_3;
    let _e330 = textureSampleLevel(cloudImageTexture, cloudImageSampler, _e329, 0f);
    let _e333 = high[0u];
    let _e335 = second[0u];
    let _e337 = first_3[1u];
    let _e339 = textureSampleLevel(cloudImageTexture, cloudImageSampler, vec2<f32>(_e335, _e337), 0f);
    let _e344 = high[1u];
    let _e346 = low[0u];
    let _e348 = first_3[0u];
    let _e350 = second[1u];
    let _e352 = textureSampleLevel(cloudImageTexture, cloudImageSampler, vec2<f32>(_e348, _e350), 0f);
    let _e355 = high[0u];
    let _e356 = second;
    let _e357 = textureSampleLevel(cloudImageTexture, cloudImageSampler, _e356, 0f);
    return ((((_e330 * _e328) + (_e339 * _e333)) * _e326) + (((_e352 * _e346) + (_e357 * _e355)) * _e344));
}

fn cloudSpan_u0028_vf3_u003b_vf3_u003b(eye_2: ptr<function, vec3<f32>>, ray_7: ptr<function, vec3<f32>>) -> vec2<f32> {
    var low_1: f32;
    var high_1: f32;
    var local_24: vec2<f32>;
    var a_8: f32;
    var b_3: f32;

    let _e251 = unnamed_1.fogData[6i][0u];
    let _e253 = (*eye_2)[1u];
    low_1 = (_e251 - _e253);
    let _e255 = low_1;
    let _e259 = unnamed_1.fogData[6i][1u];
    high_1 = (_e255 + _e259);
    let _e262 = (*ray_7)[1u];
    if (abs(_e262) < 0.00001f) {
        let _e265 = low_1;
        let _e267 = high_1;
        if ((_e265 < 0f) && (_e267 > 0f)) {
            let _e273 = unnamed_1.fogData[49i][2u];
            local_24 = vec2<f32>(0f, _e273);
        } else {
            local_24 = vec2<f32>(0f, 0f);
        }
        let _e275 = local_24;
        return _e275;
    }
    let _e276 = low_1;
    let _e278 = (*ray_7)[1u];
    a_8 = (_e276 / _e278);
    let _e280 = high_1;
    let _e282 = (*ray_7)[1u];
    b_3 = (_e280 / _e282);
    let _e284 = a_8;
    let _e285 = b_3;
    let _e288 = a_8;
    let _e289 = b_3;
    let _e294 = unnamed_1.fogData[49i][2u];
    return vec2<f32>(max(min(_e284, _e285), 0f), min(max(_e288, _e289), _e294));
}

fn noise2_u0028_vf2_u003b(p_13: ptr<function, vec2<f32>>) -> f32 {
    var q_5: vec2<f32>;
    var f_5: vec2<f32>;
    var param_123: vec2<f32>;
    var param_124: vec2<f32>;
    var param_125: vec2<f32>;
    var param_126: vec2<f32>;

    let _e248 = (*p_13);
    q_5 = floor(_e248);
    let _e250 = (*p_13);
    f_5 = fract(_e250);
    let _e252 = f_5;
    let _e253 = f_5;
    let _e255 = f_5;
    f_5 = ((_e252 * _e253) * (vec2(3f) - (_e255 * 2f)));
    let _e260 = q_5;
    param_123 = _e260;
    let _e261 = hash21_u0028_vf2_u003b((&param_123));
    let _e262 = q_5;
    param_124 = (_e262 + vec2<f32>(1f, 0f));
    let _e264 = hash21_u0028_vf2_u003b((&param_124));
    let _e266 = f_5[0u];
    let _e268 = q_5;
    param_125 = (_e268 + vec2<f32>(0f, 1f));
    let _e270 = hash21_u0028_vf2_u003b((&param_125));
    let _e271 = q_5;
    param_126 = (_e271 + vec2<f32>(1f, 1f));
    let _e273 = hash21_u0028_vf2_u003b((&param_126));
    let _e275 = f_5[0u];
    let _e278 = f_5[1u];
    return mix(mix(_e261, _e264, _e266), mix(_e270, _e273, _e275), _e278);
}

fn turn_u0028_vf4_u003b_vf3_u003b(q_6: ptr<function, vec4<f32>>, v_1: ptr<function, vec3<f32>>) -> vec3<f32> {
    let _e243 = (*v_1);
    let _e244 = (*q_6);
    let _e246 = (*q_6);
    let _e248 = (*v_1);
    let _e251 = (*q_6)[3u];
    let _e252 = (*v_1);
    return (_e243 + (cross(_e244.xyz, (cross(_e246.xyz, _e248) + (_e252 * _e251))) * 2f));
}

fn volumeDensity_u0028_i1_u003b_vf3_u003b_f1_u003b(v_2: ptr<function, i32>, p_14: ptr<function, vec3<f32>>, time_2: ptr<function, f32>) -> f32 {
    var sphere: vec4<f32>;
    var motion: vec4<f32>;
    var box: vec4<f32>;
    var local_25: vec3<f32>;
    var r2_1: f32;
    var density_2: f32;
    var inside_4: vec3<f32>;
    var param_127: vec4<f32>;
    var param_128: vec3<f32>;
    var edge_2: vec3<f32>;
    var w: vec3<f32>;
    var billow: f32;
    var param_129: vec2<f32>;
    var param_130: vec2<f32>;

    let _e258 = (*v_2);
    let _e264 = unnamed_1.fogData[((8i + (5i * _e258)) + 0i)];
    sphere = _e264;
    let _e265 = (*v_2);
    let _e271 = unnamed_1.fogData[((8i + (5i * _e265)) + 2i)];
    motion = _e271;
    let _e272 = (*v_2);
    let _e278 = unnamed_1.fogData[((8i + (5i * _e272)) + 4i)];
    box = _e278;
    let _e279 = (*p_14);
    let _e280 = sphere;
    local_25 = (_e279 - _e280.xyz);
    let _e283 = local_25;
    let _e284 = local_25;
    let _e287 = sphere[3u];
    let _e289 = sphere[3u];
    r2_1 = (dot(_e283, _e284) / (_e287 * _e289));
    let _e292 = (*v_2);
    let _e299 = unnamed_1.fogData[((8i + (5i * _e292)) + 1i)][3u];
    density_2 = _e299;
    let _e300 = r2_1;
    let _e302 = density_2;
    if ((_e300 >= 1f) || (_e302 <= 0f)) {
        return 0f;
    }
    let _e306 = box[0u];
    if (_e306 > 0f) {
        let _e308 = box;
        let _e310 = (*v_2);
        let _e316 = unnamed_1.fogData[((8i + (5i * _e310)) + 3i)];
        param_127 = _e316;
        let _e317 = local_25;
        param_128 = _e317;
        let _e318 = turn_u0028_vf4_u003b_vf3_u003b((&param_127), (&param_128));
        inside_4 = (_e308.xyz - abs(_e318));
        let _e321 = inside_4;
        if any((_e321 <= vec3<f32>(0f, 0f, 0f))) {
            return 0f;
        }
        let _e324 = box;
        let _e327 = box[3u];
        let _e332 = inside_4;
        edge_2 = smoothstep(vec3<f32>(0f, 0f, 0f), max(min(_e324.xyz, vec3(_e327)), vec3(0.000001f)), _e332);
        let _e335 = edge_2[0u];
        let _e337 = edge_2[1u];
        let _e340 = edge_2[2u];
        let _e342 = density_2;
        density_2 = (_e342 * ((_e335 * _e337) * _e340));
    } else {
        let _e344 = r2_1;
        let _e346 = r2_1;
        let _e349 = density_2;
        density_2 = (_e349 * ((1f - _e344) * (1f - _e346)));
    }
    let _e352 = motion[3u];
    if (_e352 > 0f) {
        let _e354 = local_25;
        let _e355 = motion;
        let _e357 = (*time_2);
        let _e361 = sphere[3u];
        w = ((_e354 - (_e355.xyz * _e357)) * (3f / _e361));
        let _e364 = w;
        param_129 = (_e364.xz + vec2(1.7f));
        let _e368 = noise2_u0028_vf2_u003b((&param_129));
        let _e369 = w;
        param_130 = ((_e369.xy * 1.3f) + vec2(4.1f));
        let _e374 = noise2_u0028_vf2_u003b((&param_130));
        billow = (0.5f * (_e368 + _e374));
        let _e377 = billow;
        let _e381 = motion[3u];
        let _e383 = density_2;
        density_2 = (_e383 * mix(1f, (0.3f + (1.4f * _e377)), _e381));
    }
    let _e385 = density_2;
    return _e385;
}

fn hash31_u0028_vf3_u003b(p_15: ptr<function, vec3<f32>>) -> f32 {
    let _e242 = (*p_15);
    (*p_15) = fract((_e242 * vec3<f32>(0.1031f, 0.103f, 0.0973f)));
    let _e245 = (*p_15);
    let _e246 = (*p_15);
    let _e251 = (*p_15);
    (*p_15) = (_e251 + vec3(dot(_e245, (_e246.yzx + vec3(33.33f)))));
    let _e255 = (*p_15)[0u];
    let _e257 = (*p_15)[1u];
    let _e260 = (*p_15)[2u];
    return fract(((_e255 + _e257) * _e260));
}

fn noise3_u0028_vf3_u003b(p_16: ptr<function, vec3<f32>>) -> f32 {
    var q_7: vec3<f32>;
    var f_6: vec3<f32>;
    var low_2: vec4<f32>;
    var param_131: vec3<f32>;
    var param_132: vec3<f32>;
    var param_133: vec3<f32>;
    var param_134: vec3<f32>;
    var high_2: vec4<f32>;
    var param_135: vec3<f32>;
    var param_136: vec3<f32>;
    var param_137: vec3<f32>;
    var param_138: vec3<f32>;
    var c_7: vec4<f32>;

    let _e255 = (*p_16);
    q_7 = floor(_e255);
    let _e257 = (*p_16);
    f_6 = fract(_e257);
    let _e259 = f_6;
    let _e260 = f_6;
    let _e262 = f_6;
    f_6 = ((_e259 * _e260) * (vec3(3f) - (_e262 * 2f)));
    let _e267 = q_7;
    param_131 = _e267;
    let _e268 = hash31_u0028_vf3_u003b((&param_131));
    let _e269 = q_7;
    param_132 = (_e269 + vec3<f32>(1f, 0f, 0f));
    let _e271 = hash31_u0028_vf3_u003b((&param_132));
    let _e272 = q_7;
    param_133 = (_e272 + vec3<f32>(0f, 1f, 0f));
    let _e274 = hash31_u0028_vf3_u003b((&param_133));
    let _e275 = q_7;
    param_134 = (_e275 + vec3<f32>(1f, 1f, 0f));
    let _e277 = hash31_u0028_vf3_u003b((&param_134));
    low_2 = vec4<f32>(_e268, _e271, _e274, _e277);
    let _e279 = q_7;
    param_135 = (_e279 + vec3<f32>(0f, 0f, 1f));
    let _e281 = hash31_u0028_vf3_u003b((&param_135));
    let _e282 = q_7;
    param_136 = (_e282 + vec3<f32>(1f, 0f, 1f));
    let _e284 = hash31_u0028_vf3_u003b((&param_136));
    let _e285 = q_7;
    param_137 = (_e285 + vec3<f32>(0f, 1f, 1f));
    let _e287 = hash31_u0028_vf3_u003b((&param_137));
    let _e288 = q_7;
    param_138 = (_e288 + vec3<f32>(1f, 1f, 1f));
    let _e290 = hash31_u0028_vf3_u003b((&param_138));
    high_2 = vec4<f32>(_e281, _e284, _e287, _e290);
    let _e292 = low_2;
    let _e293 = high_2;
    let _e295 = f_6[2u];
    c_7 = mix(_e292, _e293, vec4(_e295));
    let _e299 = c_7[0u];
    let _e301 = c_7[1u];
    let _e303 = f_6[0u];
    let _e306 = c_7[2u];
    let _e308 = c_7[3u];
    let _e310 = f_6[0u];
    let _e313 = f_6[1u];
    return mix(mix(_e299, _e301, _e303), mix(_e306, _e308, _e310), _e313);
}

fn mistPoint_u0028_vi2_u003b(at_9: ptr<function, vec2<i32>>) -> vec2<f32> {
    var pair: vec4<f32>;
    var local_26: vec2<f32>;

    let _e247 = unnamed_1.fogData[53i][3u];
    let _e250 = (*at_9)[0u];
    let _e255 = (*at_9)[1u];
    let _e257 = textureLoad(localLightDataTexture, vec2<i32>((i32(_e247) + (_e250 >> u32(1i))), _e255), 0i);
    pair = _e257;
    let _e259 = (*at_9)[0u];
    if ((_e259 & 1i) == 0i) {
        let _e262 = pair;
        local_26 = _e262.xy;
    } else {
        let _e264 = pair;
        local_26 = _e264.zw;
    }
    let _e266 = local_26;
    return _e266;
}

fn mistAt_u0028_vf2_u003b(p_17: ptr<function, vec2<f32>>) -> vec2<f32> {
    var at_10: vec2<f32>;
    var last: f32;
    var q_8: vec2<i32>;
    var f_7: vec2<f32>;
    var param_139: vec2<i32>;
    var param_140: vec2<i32>;
    var param_141: vec2<i32>;
    var param_142: vec2<i32>;
    var phi_3160_: bool;

    let _e250 = (*p_17);
    let _e253 = unnamed_1.fogData[53i];
    let _e259 = unnamed_1.fogData[53i][2u];
    at_10 = ((_e250 - _e253.xy) * _e259);
    let _e264 = unnamed_1.fogData[57i][2u];
    last = (_e264 - 1f);
    let _e266 = at_10;
    let _e268 = any((_e266 < vec2<f32>(0f, 0f)));
    phi_3160_ = _e268;
    if !(_e268) {
        let _e270 = at_10;
        let _e271 = last;
        phi_3160_ = any((_e270 >= vec2(_e271)));
    }
    let _e276 = phi_3160_;
    if _e276 {
        return vec2<f32>(0f, 0f);
    }
    let _e277 = at_10;
    q_8 = vec2<i32>(_e277);
    let _e279 = at_10;
    let _e280 = q_8;
    f_7 = (_e279 - vec2<f32>(_e280));
    let _e283 = q_8;
    param_139 = _e283;
    let _e284 = mistPoint_u0028_vi2_u003b((&param_139));
    let _e285 = q_8;
    param_140 = (_e285 + vec2<i32>(1i, 0i));
    let _e287 = mistPoint_u0028_vi2_u003b((&param_140));
    let _e289 = f_7[0u];
    let _e292 = q_8;
    param_141 = (_e292 + vec2<i32>(0i, 1i));
    let _e294 = mistPoint_u0028_vi2_u003b((&param_141));
    let _e295 = q_8;
    param_142 = (_e295 + vec2<i32>(1i, 1i));
    let _e297 = mistPoint_u0028_vi2_u003b((&param_142));
    let _e299 = f_7[0u];
    let _e303 = f_7[1u];
    return mix(mix(_e284, _e287, vec2(_e289)), mix(_e294, _e297, vec2(_e299)), vec2(_e303));
}

fn mistDensity_u0028_vf3_u003b(p_18: ptr<function, vec3<f32>>) -> f32 {
    var here_1: vec2<f32>;
    var param_143: vec2<f32>;
    var soft: f32;
    var uneven: f32;
    var below: f32;
    var density_3: f32;
    var w_1: vec3<f32>;
    var broad: f32;
    var param_144: vec3<f32>;
    var fine: f32;
    var param_145: vec3<f32>;
    var billow_1: f32;
    var wakes: i32;
    var i_6: i32;
    var way: vec4<f32>;
    var size_4: vec4<f32>;
    var along_1: vec2<f32>;
    var from_: vec2<f32>;
    var t_3: f32;
    var off: f32;
    var phi_3240_: bool;

    let _e265 = unnamed_1.fogData[54i][2u];
    if (_e265 <= 0f) {
        return 0f;
    }
    let _e267 = (*p_18);
    param_143 = _e267.xz;
    let _e269 = mistAt_u0028_vf2_u003b((&param_143));
    here_1 = _e269;
    let _e273 = unnamed_1.fogData[54i][1u];
    soft = _e273;
    let _e277 = unnamed_1.fogData[54i][3u];
    uneven = _e277;
    let _e279 = here_1[0u];
    let _e283 = unnamed_1.fogData[54i][0u];
    let _e286 = (*p_18)[1u];
    below = ((_e279 + _e283) - _e286);
    let _e289 = here_1[1u];
    let _e290 = (_e289 <= 0f);
    phi_3240_ = _e290;
    if !(_e290) {
        let _e292 = below;
        let _e293 = uneven;
        let _e295 = soft;
        phi_3240_ = (_e292 <= (-(_e293) * _e295));
    }
    let _e299 = phi_3240_;
    if _e299 {
        return 0f;
    }
    let _e303 = unnamed_1.fogData[54i][2u];
    let _e305 = here_1[1u];
    density_3 = (_e303 * _e305);
    let _e307 = uneven;
    if (_e307 > 0f) {
        let _e310 = (*p_18)[0u];
        let _e312 = (*p_18)[1u];
        let _e315 = (*p_18)[2u];
        let _e320 = unnamed_1.fogData[55i][2u];
        let _e325 = unnamed_1.fogData[55i][0u];
        let _e329 = unnamed_1.fogData[55i][3u];
        let _e333 = unnamed_1.fogData[55i][1u];
        w_1 = ((vec3<f32>(_e310, (2.2f * _e312), _e315) * _e320) - vec3<f32>(_e325, _e329, _e333));
        let _e336 = w_1;
        param_144 = _e336;
        let _e337 = noise3_u0028_vf3_u003b((&param_144));
        broad = _e337;
        let _e338 = w_1;
        let _e340 = broad;
        let _e345 = unnamed_1.fogData[55i][3u];
        param_145 = ((_e338 * 2.7f) + vec3<f32>((3.1f + _e340), (0.6f * _e345), 7.7f));
        let _e349 = noise3_u0028_vf3_u003b((&param_145));
        fine = _e349;
        let _e350 = broad;
        let _e352 = fine;
        billow_1 = ((0.65f * _e350) + (0.35f * _e352));
        let _e355 = uneven;
        let _e356 = soft;
        let _e358 = billow_1;
        let _e362 = below;
        below = (_e362 + ((_e355 * _e356) * ((2.4f * _e358) - 1.4f)));
        let _e364 = billow_1;
        let _e367 = uneven;
        let _e369 = density_3;
        density_3 = (_e369 * mix(1f, (smoothstep(0.22f, 0.72f, _e364) * 1.5f), _e367));
    }
    let _e371 = soft;
    let _e372 = below;
    let _e374 = density_3;
    density_3 = (_e374 * smoothstep(0f, _e371, _e372));
    let _e379 = unnamed_1.fogData[57i][3u];
    wakes = i32(_e379);
    i_6 = 0i;
    loop {
        let _e381 = i_6;
        if (_e381 < 6i) {
            let _e383 = i_6;
            let _e384 = wakes;
            if (_e383 >= _e384) {
                break;
            }
            let _e386 = i_6;
            let _e392 = unnamed_1.fogData[((56i + (2i * _e386)) + 0i)];
            way = _e392;
            let _e393 = i_6;
            let _e399 = unnamed_1.fogData[((56i + (2i * _e393)) + 1i)];
            size_4 = _e399;
            let _e400 = way;
            let _e402 = way;
            along_1 = (_e400.zw - _e402.xy);
            let _e405 = (*p_18);
            let _e407 = way;
            from_ = (_e405.xz - _e407.xy);
            let _e410 = from_;
            let _e411 = along_1;
            let _e413 = along_1;
            let _e414 = along_1;
            t_3 = clamp((dot(_e410, _e411) / max(dot(_e413, _e414), 0.000001f)), 0f, 1f);
            let _e419 = from_;
            let _e420 = along_1;
            let _e421 = t_3;
            let _e426 = size_4[0u];
            off = (length((_e419 - (_e420 * _e421))) / _e426);
            let _e429 = size_4[1u];
            let _e430 = t_3;
            let _e434 = off;
            let _e439 = density_3;
            density_3 = (_e439 * (1f - ((_e429 * (1f - (0.8f * _e430))) * (1f - smoothstep(0.35f, 1f, _e434)))));
            continue;
        } else {
            break;
        }
        continuing {
            let _e441 = i_6;
            i_6 = (_e441 + 1i);
        }
    }
    let _e443 = density_3;
    return _e443;
}

fn boxPart_u0028_i1_u003b_vf3_u003b_vf3_u003b_f1_u003b(v_3: ptr<function, i32>, eye_3: ptr<function, vec3<f32>>, ray_8: ptr<function, vec3<f32>>, limit_1: ptr<function, f32>) -> vec2<f32> {
    var size_5: vec3<f32>;
    var from_1: vec3<f32>;
    var param_146: vec4<f32>;
    var param_147: vec3<f32>;
    var along_2: vec3<f32>;
    var param_148: vec4<f32>;
    var param_149: vec3<f32>;
    var a_9: vec3<f32>;
    var b_4: vec3<f32>;
    var near: vec3<f32>;
    var far_1: vec3<f32>;

    let _e256 = (*v_3);
    let _e262 = unnamed_1.fogData[((8i + (5i * _e256)) + 4i)];
    size_5 = _e262.xyz;
    let _e264 = (*v_3);
    let _e268 = (*eye_3);
    let _e269 = (*v_3);
    let _e275 = unnamed_1.fogData[((8i + (5i * _e269)) + 0i)];
    let _e280 = unnamed_1.fogData[((8i + (5i * _e264)) + 3i)];
    param_146 = _e280;
    param_147 = (_e268 - _e275.xyz);
    let _e281 = turn_u0028_vf4_u003b_vf3_u003b((&param_146), (&param_147));
    from_1 = _e281;
    let _e282 = (*v_3);
    let _e288 = unnamed_1.fogData[((8i + (5i * _e282)) + 3i)];
    param_148 = _e288;
    let _e289 = (*ray_8);
    param_149 = _e289;
    let _e290 = turn_u0028_vf4_u003b_vf3_u003b((&param_148), (&param_149));
    along_2 = _e290;
    let _e291 = along_2;
    let _e292 = along_2;
    along_2 = select(_e291, vec3<f32>(0.000001f, 0.000001f, 0.000001f), (abs(_e292) < vec3<f32>(0.000001f, 0.000001f, 0.000001f)));
    let _e296 = size_5;
    let _e298 = from_1;
    let _e300 = along_2;
    a_9 = ((-(_e296) - _e298) / _e300);
    let _e302 = size_5;
    let _e303 = from_1;
    let _e305 = along_2;
    b_4 = ((_e302 - _e303) / _e305);
    let _e307 = a_9;
    let _e308 = b_4;
    near = min(_e307, _e308);
    let _e310 = a_9;
    let _e311 = b_4;
    far_1 = max(_e310, _e311);
    let _e314 = near[0u];
    let _e316 = near[1u];
    let _e319 = near[2u];
    let _e323 = far_1[0u];
    let _e325 = far_1[1u];
    let _e328 = far_1[2u];
    let _e329 = (*limit_1);
    return vec2<f32>(max(max(_e314, _e316), max(_e319, 0f)), min(min(_e323, _e325), min(_e328, _e329)));
}

fn boxSpan_u0028_vf3_u003b_vf3_u003b_f1_u003b_i1_u003b(eye_4: ptr<function, vec3<f32>>, ray_9: ptr<function, vec3<f32>>, limit_2: ptr<function, f32>, volumes: ptr<function, i32>) -> vec2<f32> {
    var span_1: vec2<f32>;
    var v_4: i32;
    var part_1: vec2<f32>;
    var param_150: i32;
    var param_151: vec3<f32>;
    var param_152: vec3<f32>;
    var param_153: f32;

    let _e252 = (*limit_2);
    span_1 = vec2<f32>(_e252, 0f);
    v_4 = 0i;
    loop {
        let _e254 = v_4;
        if (_e254 < 8i) {
            let _e256 = v_4;
            let _e257 = (*volumes);
            if (_e256 >= _e257) {
                break;
            }
            let _e259 = v_4;
            let _e266 = unnamed_1.fogData[((8i + (5i * _e259)) + 4i)][0u];
            if (_e266 <= 0f) {
                continue;
            }
            let _e268 = v_4;
            param_150 = _e268;
            let _e269 = (*eye_4);
            param_151 = _e269;
            let _e270 = (*ray_9);
            param_152 = _e270;
            let _e271 = (*limit_2);
            param_153 = _e271;
            let _e272 = boxPart_u0028_i1_u003b_vf3_u003b_vf3_u003b_f1_u003b((&param_150), (&param_151), (&param_152), (&param_153));
            part_1 = _e272;
            let _e274 = part_1[1u];
            let _e276 = part_1[0u];
            if (_e274 > _e276) {
                let _e279 = span_1[0u];
                let _e281 = part_1[0u];
                let _e284 = span_1[1u];
                let _e286 = part_1[1u];
                span_1 = vec2<f32>(min(_e279, _e281), max(_e284, _e286));
            }
            continue;
        } else {
            break;
        }
        continuing {
            let _e289 = v_4;
            v_4 = (_e289 + 1i);
        }
    }
    let _e291 = span_1;
    return _e291;
}

fn fogDepth_u0028_vf3_u003b_vf3_u003b_f1_u003b(eye_5: ptr<function, vec3<f32>>, ray_10: ptr<function, vec3<f32>>, t_4: ptr<function, f32>) -> f32 {
    var k_3: f32;
    var from_2: f32;
    var rise_1: f32;
    var to: f32;
    var a_10: f32;
    var local_27: f32;
    var b_5: f32;
    var local_28: f32;

    let _e255 = unnamed_1.fogData[3i][1u];
    k_3 = _e255;
    let _e257 = (*eye_5)[1u];
    let _e261 = unnamed_1.fogData[3i][0u];
    from_2 = (_e257 - _e261);
    let _e264 = (*ray_10)[1u];
    let _e265 = (*t_4);
    rise_1 = (_e264 * _e265);
    let _e267 = from_2;
    let _e268 = rise_1;
    to = (_e267 + _e268);
    let _e270 = rise_1;
    let _e272 = k_3;
    if ((abs(_e270) * _e272) < 0.01f) {
        let _e278 = unnamed_1.fogData[2i][3u];
        let _e279 = k_3;
        let _e281 = from_2;
        let _e282 = rise_1;
        let _e289 = (*t_4);
        return ((_e278 * exp((-(_e279) * max((_e281 + (0.5f * _e282)), 0f)))) * _e289);
    }
    let _e291 = from_2;
    if (_e291 > 0f) {
        let _e293 = k_3;
        let _e295 = from_2;
        let _e299 = k_3;
        local_27 = ((1f - exp((-(_e293) * _e295))) / _e299);
    } else {
        let _e301 = from_2;
        local_27 = _e301;
    }
    let _e302 = local_27;
    a_10 = _e302;
    let _e303 = to;
    if (_e303 > 0f) {
        let _e305 = k_3;
        let _e307 = to;
        let _e311 = k_3;
        local_28 = ((1f - exp((-(_e305) * _e307))) / _e311);
    } else {
        let _e313 = to;
        local_28 = _e313;
    }
    let _e314 = local_28;
    b_5 = _e314;
    let _e318 = unnamed_1.fogData[2i][3u];
    let _e319 = b_5;
    let _e320 = a_10;
    let _e324 = (*ray_10)[1u];
    return ((_e318 * (_e319 - _e320)) / _e324);
}

fn areaNearest_u0028_vf3_u003b_vf3_u003b_vf3_u003b_vf3_u003b(from_3: ptr<function, vec3<f32>>, ray_11: ptr<function, vec3<f32>>, side_4: ptr<function, vec3<f32>>, rise_2: ptr<function, vec3<f32>>) -> vec2<f32> {
    var t_5: f32;
    var apart: f32;
    var n_4: i32;
    var p_19: vec3<f32>;
    var q_9: vec3<f32>;

    let _e250 = (*from_3);
    let _e251 = (*ray_11);
    t_5 = -(dot(_e250, _e251));
    apart = 0f;
    n_4 = 0i;
    loop {
        let _e254 = n_4;
        if (_e254 < 3i) {
            let _e256 = (*from_3);
            let _e257 = (*ray_11);
            let _e258 = t_5;
            p_19 = (_e256 + (_e257 * _e258));
            let _e261 = (*side_4);
            let _e262 = p_19;
            let _e263 = (*side_4);
            let _e265 = (*side_4);
            let _e266 = (*side_4);
            let _e271 = (*rise_2);
            let _e272 = p_19;
            let _e273 = (*rise_2);
            let _e275 = (*rise_2);
            let _e276 = (*rise_2);
            q_9 = ((_e261 * clamp((dot(_e262, _e263) / dot(_e265, _e266)), -1f, 1f)) + (_e271 * clamp((dot(_e272, _e273) / dot(_e275, _e276)), -1f, 1f)));
            let _e282 = q_9;
            let _e283 = (*from_3);
            let _e285 = (*ray_11);
            t_5 = dot((_e282 - _e283), _e285);
            let _e287 = (*from_3);
            let _e288 = (*ray_11);
            let _e289 = t_5;
            let _e292 = q_9;
            apart = length(((_e287 + (_e288 * _e289)) - _e292));
            continue;
        } else {
            break;
        }
        continuing {
            let _e295 = n_4;
            n_4 = (_e295 + 1i);
        }
    }
    let _e297 = t_5;
    let _e298 = apart;
    return vec2<f32>(_e297, _e298);
}

fn clipCone_u0028_vf2_u003b_vf3_u003b_vf3_u003b_vf3_u003b_f1_u003b(span_2: ptr<function, vec2<f32>>, from_4: ptr<function, vec3<f32>>, ray_12: ptr<function, vec3<f32>>, axis_2: ptr<function, vec3<f32>>, cosine: ptr<function, f32>) -> vec2<f32> {
    var along_3: f32;
    var start: f32;
    var c2_: f32;
    var a_11: f32;
    var b_6: f32;
    var c_8: f32;
    var root: f32;
    var first_4: f32;
    var second_1: f32;
    var lo_1: f32;
    var hi_1: f32;
    var local_29: vec2<f32>;
    var local_30: vec2<f32>;

    let _e259 = (*axis_2);
    let _e260 = (*ray_12);
    along_3 = dot(_e259, _e260);
    let _e262 = (*axis_2);
    let _e263 = (*from_4);
    start = dot(_e262, _e263);
    let _e265 = (*cosine);
    let _e266 = (*cosine);
    c2_ = (_e265 * _e266);
    let _e268 = along_3;
    let _e269 = along_3;
    let _e271 = c2_;
    a_11 = ((_e268 * _e269) - _e271);
    let _e273 = along_3;
    let _e274 = start;
    let _e276 = c2_;
    let _e277 = (*ray_12);
    let _e278 = (*from_4);
    b_6 = ((_e273 * _e274) - (_e276 * dot(_e277, _e278)));
    let _e282 = start;
    let _e283 = start;
    let _e285 = c2_;
    let _e286 = (*from_4);
    let _e287 = (*from_4);
    c_8 = ((_e282 * _e283) - (_e285 * dot(_e286, _e287)));
    let _e291 = a_11;
    if (abs(_e291) < 0.00001f) {
        let _e294 = a_11;
        a_11 = select(0.00001f, -0.00001f, (_e294 < 0f));
    }
    let _e297 = b_6;
    let _e298 = b_6;
    let _e300 = a_11;
    let _e301 = c_8;
    root = ((_e297 * _e298) - (_e300 * _e301));
    let _e304 = root;
    if (_e304 <= 0f) {
        let _e306 = a_11;
        let _e308 = (*span_2);
        return select(_e308, vec2<f32>(1f, 0f), vec2((_e306 < 0f)));
    }
    let _e311 = root;
    root = sqrt(_e311);
    let _e313 = b_6;
    let _e315 = root;
    let _e317 = a_11;
    first_4 = ((-(_e313) - _e315) / _e317);
    let _e319 = b_6;
    let _e321 = root;
    let _e323 = a_11;
    second_1 = ((-(_e319) + _e321) / _e323);
    let _e325 = first_4;
    let _e326 = second_1;
    lo_1 = min(_e325, _e326);
    let _e328 = first_4;
    let _e329 = second_1;
    hi_1 = max(_e328, _e329);
    let _e331 = a_11;
    if (_e331 < 0f) {
        let _e333 = start;
        let _e334 = along_3;
        let _e336 = lo_1;
        let _e337 = hi_1;
        if ((_e333 + ((_e334 * 0.5f) * (_e336 + _e337))) > 0f) {
            let _e343 = (*span_2)[0u];
            let _e344 = lo_1;
            let _e347 = (*span_2)[1u];
            let _e348 = hi_1;
            local_29 = vec2<f32>(max(_e343, _e344), min(_e347, _e348));
        } else {
            local_29 = vec2<f32>(1f, 0f);
        }
        let _e351 = local_29;
        return _e351;
    }
    let _e352 = along_3;
    if (_e352 > 0f) {
        let _e355 = (*span_2)[0u];
        let _e356 = hi_1;
        let _e359 = (*span_2)[1u];
        local_30 = vec2<f32>(max(_e355, _e356), _e359);
    } else {
        let _e362 = (*span_2)[0u];
        let _e364 = (*span_2)[1u];
        let _e365 = lo_1;
        local_30 = vec2<f32>(_e362, min(_e364, _e365));
    }
    let _e368 = local_30;
    return _e368;
}

fn lampGlow_u0028_vf3_u003b_vf3_u003b_f1_u003b_f1_u003b_vi2_u003b_f1_u003b_f1_u003b_vf2_u003b_vf4_u003b_vf4_u003b(eye_6: ptr<function, vec3<f32>>, ray_13: ptr<function, vec3<f32>>, limit_3: ptr<function, f32>, offset_2: ptr<function, f32>, tile_3: ptr<function, vec2<i32>>, rainHaze: ptr<function, f32>, snowHaze: ptr<function, f32>, cover_2: ptr<function, vec2<f32>>, early: ptr<function, vec4<f32>>, late: ptr<function, vec4<f32>>) -> vec3<f32> {
    var grid_1: vec4<f32>;
    var slices_1: vec4<f32>;
    var g_5: f32;
    var k_4: f32;
    var low_3: f32;
    var below_1: f32;
    var local_31: f32;
    var sum_2: vec3<f32>;
    var taps: i32;
    var few: bool;
    var slice_1: i32;
    var local_32: i32;
    var first_5: i32;
    var count_3: i32;
    var cluster_1: i32;
    var ranges_1: vec4<f32>;
    var param_154: i32;
    var entry_1: vec2<f32>;
    var local_33: vec2<f32>;
    var m: i32;
    var item_1: i32;
    var i_7: i32;
    var local_34: i32;
    var param_155: i32;
    var source_1: vec4<f32>;
    var param_156: i32;
    var from_5: vec3<f32>;
    var middle: f32;
    var r2_2: f32;
    var near2_: f32;
    var reach_1: f32;
    var span_3: vec2<f32>;
    var enter: f32;
    var home: i32;
    var local_35: i32;
    var settings_1: vec4<f32>;
    var param_157: i32;
    var intensity_1: vec4<f32>;
    var param_158: i32;
    var cone_1: vec4<f32>;
    var spot: bool;
    var moreAt: i32;
    var more_2: vec4<f32>;
    var local_36: vec4<f32>;
    var param_159: i32;
    var own: f32;
    var area: bool;
    var side_5: vec3<f32>;
    var rise_3: vec3<f32>;
    var param_160: i32;
    var param_161: vec2<f32>;
    var param_162: vec3<f32>;
    var param_163: vec3<f32>;
    var param_164: vec3<f32>;
    var param_165: f32;
    var h_3: f32;
    var shift: f32;
    var along_4: f32;
    var plane: f32;
    var param_166: i32;
    var param_167: i32;
    var nearest: vec2<f32>;
    var param_168: vec3<f32>;
    var param_169: vec3<f32>;
    var param_170: vec3<f32>;
    var param_171: vec3<f32>;
    var a_12: f32;
    var b_7: f32;
    var center_1: f32;
    var sides: vec2<f32>;
    var total: f32;
    var whole: f32;
    var lit_3: f32;
    var last_1: i32;
    var local_37: i32;
    var n_5: i32;
    var place_1: f32;
    var local_38: f32;
    var local_39: f32;
    var local_40: f32;
    var local_41: f32;
    var x_3: f32;
    var t_6: f32;
    var y_4: f32;
    var d2_3: f32;
    var ratio_2: f32;
    var cosine_1: f32;
    var glow_2: vec4<f32>;
    var p_20: vec3<f32>;
    var light_2: f32;
    var param_172: vec3<f32>;
    var param_173: vec3<f32>;
    var param_174: vec3<f32>;
    var param_175: vec3<f32>;
    var param_176: f32;
    var angle_3: f32;
    var local_42: f32;
    var high_3: f32;
    var thin: f32;
    var fog: f32;
    var depth_3: f32;
    var local_43: f32;
    var param_177: vec3<f32>;
    var param_178: vec3<f32>;
    var param_179: f32;
    var local_44: f32;
    var open: bool;
    var local_45: f32;
    var param_180: vec3<f32>;
    var param_181: i32;
    var local_46: f32;
    var param_182: vec3<f32>;
    var param_183: i32;
    var param_184: vec3<f32>;
    var eighth: f32;
    var part_2: i32;
    var before_1: f32;
    var local_47: f32;
    var local_48: f32;
    var after: f32;
    var local_49: f32;
    var thicker: f32;
    var local_50: f32;
    var param_185: f32;
    var param_186: vec3<f32>;
    var param_187: vec3<f32>;
    var param_188: f32;
    var param_189: f32;
    var indexable: array<f32, 5>;
    var param_190: i32;
    var param_191: f32;
    var param_192: f32;
    var param_193: vec3<f32>;
    var param_194: vec3<f32>;
    var phi_4454_: bool;
    var phi_4689_: bool;
    var phi_5141_: bool;

    let _e387 = unnamed.localLights[1i];
    grid_1 = _e387;
    let _e390 = unnamed.localLights[2i];
    slices_1 = _e390;
    let _e394 = unnamed_1.fogData[3i][2u];
    g_5 = _e394;
    let _e398 = unnamed_1.fogData[3i][1u];
    k_4 = _e398;
    let _e400 = (*eye_6)[1u];
    let _e404 = unnamed_1.fogData[3i][0u];
    low_3 = (_e400 - _e404);
    let _e406 = low_3;
    if (_e406 > 0f) {
        let _e408 = k_4;
        let _e410 = low_3;
        let _e414 = k_4;
        local_31 = ((1f - exp((-(_e408) * _e410))) / _e414);
    } else {
        let _e416 = low_3;
        local_31 = _e416;
    }
    let _e417 = local_31;
    below_1 = _e417;
    sum_2 = vec3<f32>(0f, 0f, 0f);
    let _e421 = unnamed_1.fogData[4i][2u];
    taps = clamp((4i + (i32(_e421) / 2i)), 8i, 40i);
    let _e429 = unnamed.localLights[0i][0u];
    few = (_e429 < 64.5f);
    slice_1 = 0i;
    loop {
        let _e431 = slice_1;
        let _e432 = few;
        if _e432 {
            local_32 = 1i;
        } else {
            let _e434 = grid_1[2u];
            local_32 = i32(_e434);
        }
        let _e436 = local_32;
        if (_e431 < _e436) {
            first_5 = 0i;
            let _e441 = unnamed.localLights[0i][0u];
            count_3 = i32(_e441);
            let _e443 = few;
            if !(_e443) {
                let _e445 = slice_1;
                let _e446 = (_e445 > 0i);
                phi_4454_ = _e446;
                if _e446 {
                    let _e448 = slices_1[0u];
                    let _e449 = slice_1;
                    let _e452 = slices_1[1u];
                    let _e456 = (*limit_3);
                    phi_4454_ = ((_e448 * exp((f32(_e449) / _e452))) > _e456);
                }
                let _e459 = phi_4454_;
                if _e459 {
                    break;
                }
                let _e460 = slice_1;
                let _e462 = grid_1[1u];
                let _e466 = (*tile_3)[1u];
                let _e469 = grid_1[0u];
                let _e473 = (*tile_3)[0u];
                cluster_1 = ((((_e460 * i32(_e462)) + _e466) * i32(_e469)) + _e473);
                let _e476 = grid_1[3u];
                let _e478 = cluster_1;
                param_154 = (i32(_e476) + (_e478 / 2i));
                let _e481 = lightTexel_u0028_i1_u003b((&param_154));
                ranges_1 = _e481;
                let _e482 = cluster_1;
                if ((_e482 & 1i) == 0i) {
                    let _e485 = ranges_1;
                    local_33 = _e485.xy;
                } else {
                    let _e487 = ranges_1;
                    local_33 = _e487.zw;
                }
                let _e489 = local_33;
                entry_1 = _e489;
                let _e491 = entry_1[0u];
                first_5 = i32(_e491);
                let _e494 = entry_1[1u];
                count_3 = i32(_e494);
            }
            m = 0i;
            loop {
                let _e496 = m;
                let _e497 = count_3;
                if (_e496 < _e497) {
                    let _e499 = first_5;
                    let _e500 = m;
                    item_1 = (_e499 + _e500);
                    let _e502 = few;
                    if _e502 {
                        let _e503 = item_1;
                        local_34 = _e503;
                    } else {
                        let _e505 = slices_1[2u];
                        let _e507 = item_1;
                        param_155 = (i32(_e505) + (_e507 / 4i));
                        let _e510 = lightTexel_u0028_i1_u003b((&param_155));
                        let _e511 = item_1;
                        let _e512 = (_e511 & 3i);
                        local_34 = i32(select(select(select(_e510[0i], _e510[1i], (1i == _e512)), _e510[2i], (2i == _e512)), _e510[3i], (3i == _e512)));
                    }
                    let _e528 = local_34;
                    i_7 = _e528;
                    let _e529 = i_7;
                    param_156 = (4i * _e529);
                    let _e531 = lightTexel_u0028_i1_u003b((&param_156));
                    source_1 = _e531;
                    let _e532 = (*eye_6);
                    let _e533 = source_1;
                    from_5 = (_e532 - _e533.xyz);
                    let _e536 = from_5;
                    let _e537 = (*ray_13);
                    middle = -(dot(_e536, _e537));
                    let _e541 = source_1[3u];
                    let _e543 = source_1[3u];
                    r2_2 = (_e541 * _e543);
                    let _e545 = from_5;
                    let _e546 = from_5;
                    let _e548 = middle;
                    let _e549 = middle;
                    near2_ = max((dot(_e545, _e546) - (_e548 * _e549)), 0f);
                    let _e553 = near2_;
                    let _e554 = r2_2;
                    if (_e553 >= _e554) {
                        continue;
                    }
                    let _e556 = r2_2;
                    let _e557 = near2_;
                    reach_1 = sqrt((_e556 - _e557));
                    let _e560 = middle;
                    let _e561 = reach_1;
                    let _e564 = middle;
                    let _e565 = reach_1;
                    let _e567 = (*limit_3);
                    span_3 = vec2<f32>(max((_e560 - _e561), 0f), min((_e564 + _e565), _e567));
                    let _e571 = span_3[1u];
                    let _e573 = span_3[0u];
                    if (_e571 <= _e573) {
                        continue;
                    }
                    let _e575 = few;
                    if !(_e575) {
                        let _e578 = span_3[0u];
                        let _e580 = span_3[1u];
                        enter = mix(_e578, _e580, 0.001f);
                        let _e582 = enter;
                        let _e584 = slices_1[0u];
                        if (_e582 <= _e584) {
                            local_35 = 0i;
                        } else {
                            let _e586 = enter;
                            let _e588 = slices_1[0u];
                            let _e592 = slices_1[1u];
                            local_35 = i32(floor((log((_e586 / _e588)) * _e592)));
                        }
                        let _e596 = local_35;
                        home = _e596;
                        let _e597 = home;
                        let _e598 = slice_1;
                        if (_e597 != _e598) {
                            continue;
                        }
                    }
                    let _e600 = i_7;
                    param_157 = ((4i * _e600) + 3i);
                    let _e603 = lightTexel_u0028_i1_u003b((&param_157));
                    settings_1 = _e603;
                    let _e604 = i_7;
                    param_158 = ((4i * _e604) + 1i);
                    let _e607 = lightTexel_u0028_i1_u003b((&param_158));
                    intensity_1 = _e607;
                    cone_1 = vec4<f32>(0f, 0f, 0f, 0f);
                    let _e609 = settings_1[2u];
                    if (_e609 <= 0f) {
                        continue;
                    }
                    let _e612 = intensity_1[3u];
                    spot = (_e612 > 0.5f);
                    let _e615 = grid_1[3u];
                    let _e617 = i_7;
                    let _e621 = unnamed.localLights[0i][0u];
                    moreAt = (i32(_e615) + (3i * (_e617 - i32(_e621))));
                    let _e627 = intensity_1[3u];
                    if (abs((_e627 - 0.5f)) > 1f) {
                        let _e631 = moreAt;
                        param_159 = _e631;
                        let _e632 = lightTexel_u0028_i1_u003b((&param_159));
                        local_36 = _e632;
                    } else {
                        local_36 = vec4<f32>(0f, 0f, 0f, 0f);
                    }
                    let _e633 = local_36;
                    more_2 = _e633;
                    let _e635 = more_2[1u];
                    own = _e635;
                    let _e636 = spot;
                    phi_4689_ = _e636;
                    if _e636 {
                        let _e638 = more_2[2u];
                        phi_4689_ = (_e638 > 0f);
                    }
                    let _e641 = phi_4689_;
                    area = _e641;
                    side_5 = vec3<f32>(0f, 0f, 0f);
                    rise_3 = vec3<f32>(0f, 0f, 0f);
                    let _e642 = spot;
                    if _e642 {
                        let _e643 = i_7;
                        param_160 = ((4i * _e643) + 2i);
                        let _e646 = lightTexel_u0028_i1_u003b((&param_160));
                        cone_1 = _e646;
                        let _e648 = cone_1[3u];
                        if (_e648 > 0f) {
                            let _e650 = span_3;
                            param_161 = _e650;
                            let _e651 = from_5;
                            param_162 = _e651;
                            let _e652 = (*ray_13);
                            param_163 = _e652;
                            let _e653 = cone_1;
                            param_164 = _e653.xyz;
                            let _e656 = cone_1[3u];
                            param_165 = _e656;
                            let _e657 = clipCone_u0028_vf2_u003b_vf3_u003b_vf3_u003b_vf3_u003b_f1_u003b((&param_161), (&param_162), (&param_163), (&param_164), (&param_165));
                            span_3 = _e657;
                        }
                        let _e659 = span_3[1u];
                        let _e661 = span_3[0u];
                        if (_e659 <= _e661) {
                            continue;
                        }
                    }
                    let _e663 = near2_;
                    h_3 = max(sqrt(_e663), 0.1f);
                    shift = 0f;
                    let _e666 = area;
                    if _e666 {
                        let _e667 = cone_1;
                        let _e669 = (*ray_13);
                        along_4 = dot(_e667.xyz, _e669);
                        let _e671 = cone_1;
                        let _e673 = from_5;
                        plane = -(dot(_e671.xyz, _e673));
                        let _e676 = along_4;
                        if (abs(_e676) < 0.00001f) {
                            let _e679 = plane;
                            if (_e679 > 0f) {
                                continue;
                            }
                        } else {
                            let _e681 = along_4;
                            if (_e681 > 0f) {
                                let _e684 = span_3[0u];
                                let _e685 = plane;
                                let _e686 = along_4;
                                span_3[0u] = max(_e684, (_e685 / _e686));
                            } else {
                                let _e691 = span_3[1u];
                                let _e692 = plane;
                                let _e693 = along_4;
                                span_3[1u] = min(_e691, (_e692 / _e693));
                            }
                        }
                        let _e698 = span_3[1u];
                        let _e700 = span_3[0u];
                        if (_e698 <= _e700) {
                            continue;
                        }
                        let _e702 = moreAt;
                        param_166 = (_e702 + 1i);
                        let _e704 = lightTexel_u0028_i1_u003b((&param_166));
                        side_5 = _e704.xyz;
                        let _e706 = moreAt;
                        param_167 = (_e706 + 2i);
                        let _e708 = lightTexel_u0028_i1_u003b((&param_167));
                        rise_3 = _e708.xyz;
                        let _e710 = from_5;
                        param_168 = _e710;
                        let _e711 = (*ray_13);
                        param_169 = _e711;
                        let _e712 = side_5;
                        param_170 = _e712;
                        let _e713 = rise_3;
                        param_171 = _e713;
                        let _e714 = areaNearest_u0028_vf3_u003b_vf3_u003b_vf3_u003b_vf3_u003b((&param_168), (&param_169), (&param_170), (&param_171));
                        nearest = _e714;
                        let _e716 = nearest[0u];
                        let _e717 = middle;
                        shift = (_e716 - _e717);
                        let _e720 = nearest[0u];
                        middle = _e720;
                        let _e722 = nearest[1u];
                        let _e723 = side_5;
                        let _e725 = rise_3;
                        h_3 = max(max(_e722, min(length(_e723), length(_e725))), 0.1f);
                    }
                    let _e731 = span_3[0u];
                    let _e732 = middle;
                    let _e734 = h_3;
                    a_12 = atan(((_e731 - _e732) / _e734));
                    let _e738 = span_3[1u];
                    let _e739 = middle;
                    let _e741 = h_3;
                    b_7 = atan(((_e738 - _e739) / _e741));
                    let _e744 = a_12;
                    let _e745 = b_7;
                    center_1 = tan((0.5f * (_e744 + _e745)));
                    let _e749 = b_7;
                    let _e750 = a_12;
                    sides = tan((vec2<f32>(0.5384693f, 0.9061798f) * (0.5f * (_e749 - _e750))));
                    total = 0f;
                    whole = 0f;
                    lit_3 = 0f;
                    let _e756 = settings_1[1u];
                    if (_e756 > 0.5f) {
                        let _e758 = taps;
                        local_37 = (5i + _e758);
                    } else {
                        local_37 = 5i;
                    }
                    let _e760 = local_37;
                    last_1 = _e760;
                    n_5 = 0i;
                    loop {
                        let _e761 = n_5;
                        let _e762 = last_1;
                        if (_e761 < _e762) {
                            let _e764 = n_5;
                            if (_e764 == 2i) {
                                local_38 = 0f;
                            } else {
                                let _e766 = n_5;
                                if (_e766 == 0i) {
                                    let _e769 = sides[1u];
                                    local_39 = -(_e769);
                                } else {
                                    let _e771 = n_5;
                                    if (_e771 == 1i) {
                                        let _e774 = sides[0u];
                                        local_40 = -(_e774);
                                    } else {
                                        let _e776 = n_5;
                                        if (_e776 == 3i) {
                                            let _e779 = sides[0u];
                                            local_41 = _e779;
                                        } else {
                                            let _e781 = sides[1u];
                                            local_41 = _e781;
                                        }
                                        let _e782 = local_41;
                                        local_40 = _e782;
                                    }
                                    let _e783 = local_40;
                                    local_39 = _e783;
                                }
                                let _e784 = local_39;
                                local_38 = _e784;
                            }
                            let _e785 = local_38;
                            place_1 = _e785;
                            let _e786 = n_5;
                            if (_e786 >= 5i) {
                                let _e788 = b_7;
                                let _e789 = a_12;
                                let _e791 = n_5;
                                let _e794 = (*offset_2);
                                let _e796 = taps;
                                place_1 = tan(((_e788 - _e789) * (((f32((_e791 - 5i)) + _e794) / f32(_e796)) - 0.5f)));
                            }
                            let _e802 = h_3;
                            let _e803 = center_1;
                            let _e804 = place_1;
                            let _e807 = center_1;
                            let _e808 = place_1;
                            x_3 = ((_e802 * (_e803 + _e804)) / (1f - (_e807 * _e808)));
                            let _e812 = middle;
                            let _e813 = x_3;
                            t_6 = (_e812 + _e813);
                            let _e815 = x_3;
                            let _e816 = shift;
                            y_4 = (_e815 + _e816);
                            let _e818 = near2_;
                            let _e819 = y_4;
                            let _e820 = y_4;
                            d2_3 = max((_e818 + (_e819 * _e820)), 0.00000001f);
                            let _e824 = d2_3;
                            let _e825 = r2_2;
                            ratio_2 = min((_e824 / _e825), 1f);
                            let _e828 = y_4;
                            let _e830 = d2_3;
                            cosine_1 = (-(_e828) * inverseSqrt(_e830));
                            glow_2 = vec4<f32>(0f, 0f, 0f, 0f);
                            let _e833 = (*eye_6);
                            let _e834 = (*ray_13);
                            let _e835 = t_6;
                            p_20 = (_e833 + (_e834 * _e835));
                            let _e838 = ratio_2;
                            let _e839 = ratio_2;
                            let _e842 = ratio_2;
                            let _e843 = ratio_2;
                            let _e847 = h_3;
                            let _e848 = h_3;
                            let _e850 = x_3;
                            let _e851 = x_3;
                            let _e855 = h_3;
                            let _e856 = d2_3;
                            light_2 = ((((1f - (_e838 * _e839)) * (1f - (_e842 * _e843))) * ((_e847 * _e848) + (_e850 * _e851))) / (_e855 * max(_e856, 0.01f)));
                            let _e860 = own;
                            if (_e860 != 0f) {
                                let _e862 = d2_3;
                                let _e864 = own;
                                let _e866 = light_2;
                                light_2 = (_e866 * pow(max(_e862, 0.0001f), _e864));
                            }
                            let _e868 = area;
                            if _e868 {
                                let _e869 = p_20;
                                let _e870 = source_1;
                                param_172 = (_e869 - _e870.xyz);
                                let _e873 = cone_1;
                                param_173 = _e873.xyz;
                                let _e875 = side_5;
                                param_174 = _e875;
                                let _e876 = rise_3;
                                param_175 = _e876;
                                let _e878 = more_2[2u];
                                param_176 = _e878;
                                let _e879 = areaGlow_u0028_vf3_u003b_vf3_u003b_vf3_u003b_vf3_u003b_f1_u003b((&param_172), (&param_173), (&param_174), (&param_175), (&param_176));
                                glow_2 = _e879;
                                let _e880 = d2_3;
                                let _e883 = glow_2[3u];
                                let _e885 = light_2;
                                light_2 = (_e885 * (max(_e880, 0.01f) * _e883));
                            } else {
                                let _e887 = spot;
                                if _e887 {
                                    let _e888 = cone_1;
                                    let _e890 = p_20;
                                    let _e891 = source_1;
                                    let _e895 = d2_3;
                                    angle_3 = (dot(_e888.xyz, (_e890 - _e891.xyz)) * inverseSqrt(_e895));
                                    let _e899 = settings_1[0u];
                                    let _e901 = cone_1[3u];
                                    if (_e899 > _e901) {
                                        let _e904 = cone_1[3u];
                                        let _e906 = settings_1[0u];
                                        let _e907 = angle_3;
                                        local_42 = smoothstep(_e904, _e906, _e907);
                                    } else {
                                        let _e910 = cone_1[3u];
                                        let _e911 = angle_3;
                                        local_42 = step(_e910, _e911);
                                    }
                                    let _e913 = local_42;
                                    let _e914 = light_2;
                                    light_2 = (_e914 * _e913);
                                }
                            }
                            let _e917 = p_20[1u];
                            let _e921 = unnamed_1.fogData[3i][0u];
                            high_3 = (_e917 - _e921);
                            let _e923 = k_4;
                            let _e925 = high_3;
                            thin = exp((-(_e923) * max(_e925, 0f)));
                            let _e932 = unnamed_1.fogData[2i][3u];
                            let _e933 = thin;
                            fog = (_e932 * _e933);
                            let _e935 = high_3;
                            let _e936 = low_3;
                            let _e939 = k_4;
                            if ((abs((_e935 - _e936)) * _e939) < 0.01f) {
                                let _e942 = (*eye_6);
                                param_177 = _e942;
                                let _e943 = (*ray_13);
                                param_178 = _e943;
                                let _e944 = t_6;
                                param_179 = _e944;
                                let _e945 = fogDepth_u0028_vf3_u003b_vf3_u003b_f1_u003b((&param_177), (&param_178), (&param_179));
                                local_43 = _e945;
                            } else {
                                let _e949 = unnamed_1.fogData[2i][3u];
                                let _e950 = high_3;
                                if (_e950 > 0f) {
                                    let _e952 = thin;
                                    let _e954 = k_4;
                                    local_44 = ((1f - _e952) / _e954);
                                } else {
                                    let _e956 = high_3;
                                    local_44 = _e956;
                                }
                                let _e957 = local_44;
                                let _e958 = below_1;
                                let _e962 = (*ray_13)[1u];
                                local_43 = ((_e949 * (_e957 - _e958)) / _e962);
                            }
                            let _e964 = local_43;
                            depth_3 = _e964;
                            let _e965 = t_6;
                            let _e967 = (*cover_2)[0u];
                            let _e968 = (_e965 < _e967);
                            phi_5141_ = _e968;
                            if !(_e968) {
                                let _e970 = t_6;
                                let _e972 = (*cover_2)[1u];
                                phi_5141_ = (_e970 > _e972);
                            }
                            let _e975 = phi_5141_;
                            open = _e975;
                            let _e976 = (*rainHaze);
                            if (_e976 > 0f) {
                                let _e978 = open;
                                if _e978 {
                                    let _e979 = (*rainHaze);
                                    local_45 = _e979;
                                } else {
                                    let _e980 = (*rainHaze);
                                    let _e981 = p_20;
                                    param_180 = _e981;
                                    param_181 = 0i;
                                    let _e982 = airCover_u0028_vf3_u003b_i1_u003b((&param_180), (&param_181));
                                    local_45 = (_e980 * (1f - _e982));
                                }
                                let _e985 = local_45;
                                let _e986 = fog;
                                fog = (_e986 + _e985);
                            }
                            let _e988 = (*snowHaze);
                            if (_e988 > 0f) {
                                let _e990 = open;
                                if _e990 {
                                    let _e991 = (*snowHaze);
                                    local_46 = _e991;
                                } else {
                                    let _e992 = (*snowHaze);
                                    let _e993 = p_20;
                                    param_182 = _e993;
                                    param_183 = 1i;
                                    let _e994 = airCover_u0028_vf3_u003b_i1_u003b((&param_182), (&param_183));
                                    local_46 = (_e992 * (1f - _e994));
                                }
                                let _e997 = local_46;
                                let _e998 = fog;
                                fog = (_e998 + _e997);
                            }
                            let _e1000 = p_20;
                            param_184 = _e1000;
                            let _e1001 = mistDensity_u0028_vf3_u003b((&param_184));
                            let _e1002 = fog;
                            fog = (_e1002 + _e1001);
                            let _e1004 = t_6;
                            let _e1006 = (*limit_3);
                            eighth = clamp(((8f * _e1004) / _e1006), 0f, 7.999f);
                            let _e1009 = eighth;
                            part_2 = i32(_e1009);
                            let _e1011 = part_2;
                            if (_e1011 == 0i) {
                                local_47 = 0f;
                            } else {
                                let _e1013 = part_2;
                                if (_e1013 <= 4i) {
                                    let _e1015 = part_2;
                                    let _e1018 = (*early)[(_e1015 - 1i)];
                                    local_48 = _e1018;
                                } else {
                                    let _e1019 = part_2;
                                    let _e1022 = (*late)[(_e1019 - 5i)];
                                    local_48 = _e1022;
                                }
                                let _e1023 = local_48;
                                local_47 = _e1023;
                            }
                            let _e1024 = local_47;
                            before_1 = _e1024;
                            let _e1025 = part_2;
                            if (_e1025 < 4i) {
                                let _e1027 = part_2;
                                let _e1029 = (*early)[_e1027];
                                local_49 = _e1029;
                            } else {
                                let _e1030 = part_2;
                                let _e1033 = (*late)[(_e1030 - 4i)];
                                local_49 = _e1033;
                            }
                            let _e1034 = local_49;
                            after = _e1034;
                            let _e1035 = before_1;
                            let _e1036 = after;
                            let _e1037 = eighth;
                            thicker = mix(_e1035, _e1036, fract(_e1037));
                            let _e1040 = fog;
                            let _e1041 = depth_3;
                            let _e1043 = thicker;
                            let _e1047 = area;
                            if _e1047 {
                                let _e1048 = g_5;
                                param_185 = _e1048;
                                let _e1049 = (*ray_13);
                                param_186 = _e1049;
                                let _e1050 = glow_2;
                                param_187 = _e1050.xyz;
                                let _e1052 = areaPhase_u0028_f1_u003b_vf3_u003b_vf3_u003b((&param_185), (&param_186), (&param_187));
                                local_50 = _e1052;
                            } else {
                                let _e1053 = g_5;
                                param_188 = _e1053;
                                let _e1054 = cosine_1;
                                param_189 = _e1054;
                                let _e1055 = phase_u0028_f1_u003b_f1_u003b((&param_188), (&param_189));
                                local_50 = _e1055;
                            }
                            let _e1056 = local_50;
                            let _e1058 = light_2;
                            light_2 = (_e1058 * ((_e1040 * exp((-(_e1041) - _e1043))) * _e1056));
                            let _e1060 = n_5;
                            if (_e1060 < 5i) {
                                let _e1062 = n_5;
                                indexable = array<f32, 5>(0.2369269f, 0.4786287f, 0.5688889f, 0.4786287f, 0.2369269f);
                                let _e1064 = indexable[_e1062];
                                let _e1065 = light_2;
                                let _e1067 = total;
                                total = (_e1067 + (_e1064 * _e1065));
                            } else {
                                let _e1069 = light_2;
                                if (_e1069 > 0f) {
                                    let _e1071 = light_2;
                                    let _e1072 = whole;
                                    whole = (_e1072 + _e1071);
                                    let _e1074 = light_2;
                                    let _e1075 = i_7;
                                    param_190 = _e1075;
                                    let _e1077 = settings_1[1u];
                                    param_191 = _e1077;
                                    let _e1079 = intensity_1[3u];
                                    param_192 = _e1079;
                                    let _e1080 = source_1;
                                    param_193 = _e1080.xyz;
                                    let _e1082 = p_20;
                                    param_194 = _e1082;
                                    let _e1083 = lampVisibility_u0028_i1_u003b_f1_u003b_f1_u003b_vf3_u003b_vf3_u003b((&param_190), (&param_191), (&param_192), (&param_193), (&param_194));
                                    let _e1085 = lit_3;
                                    lit_3 = (_e1085 + (_e1074 * _e1083));
                                }
                            }
                            continue;
                        } else {
                            break;
                        }
                        continuing {
                            let _e1087 = n_5;
                            n_5 = (_e1087 + 1i);
                        }
                    }
                    let _e1089 = whole;
                    if (_e1089 > 0f) {
                        let _e1091 = lit_3;
                        let _e1092 = whole;
                        let _e1094 = total;
                        total = (_e1094 * (_e1091 / _e1092));
                    }
                    let _e1096 = intensity_1;
                    let _e1099 = settings_1[2u];
                    let _e1101 = total;
                    let _e1104 = b_7;
                    let _e1105 = a_12;
                    let _e1108 = sum_2;
                    sum_2 = (_e1108 + ((((_e1096.xyz * _e1099) * _e1101) * 0.5f) * (_e1104 - _e1105)));
                    continue;
                } else {
                    break;
                }
                continuing {
                    let _e1110 = m;
                    m = (_e1110 + 1i);
                }
            }
            continue;
        } else {
            break;
        }
        continuing {
            let _e1112 = slice_1;
            slice_1 = (_e1112 + 1i);
        }
    }
    let _e1117 = unnamed_1.fogData[4i][1u];
    let _e1120 = unnamed_1.fogData[2i];
    let _e1123 = sum_2;
    return ((_e1120.xyz * _e1117) * _e1123);
}

fn coverSpan_u0028_vf3_u003b_vf3_u003b_f1_u003b(eye_7: ptr<function, vec3<f32>>, ray_14: ptr<function, vec3<f32>>, limit_4: ptr<function, f32>) -> vec2<f32> {
    var count_4: i32;
    var slant_1: vec2<f32>;
    var span_4: vec2<f32>;
    var i_8: i32;
    var lo_2: vec3<f32>;
    var hi_2: vec3<f32>;
    var h_4: f32;
    var edge_3: f32;
    var wider: f32;
    var q_10: vec2<f32>;
    var turn_1: vec2<f32>;
    var at_11: vec4<f32>;
    var by: vec4<f32>;
    var part_3: vec2<f32>;
    var local_51: vec2<f32>;
    var k_5: i32;
    var local_52: vec2<f32>;

    let _e264 = unnamed.rainMap[2i][2u];
    let _e268 = unnamed.rainMap[2i][3u];
    if ((_e264 + _e268) > 0.5f) {
        let _e271 = (*limit_4);
        return vec2<f32>(0f, _e271);
    }
    let _e276 = unnamed.weatherData[1i][3u];
    count_4 = i32(_e276);
    let _e280 = unnamed.weatherData[2i];
    let _e285 = unnamed.weatherData[3i][3u];
    slant_1 = (_e280.xy / vec2(max(_e285, 0.001f)));
    let _e289 = (*limit_4);
    span_4 = vec2<f32>(_e289, 0f);
    i_8 = 0i;
    loop {
        let _e291 = i_8;
        if (_e291 < 8i) {
            let _e293 = i_8;
            let _e294 = count_4;
            if (_e293 >= _e294) {
                break;
            }
            let _e296 = i_8;
            let _e301 = unnamed.weatherData[(4i + (2i * _e296))];
            lo_2 = _e301.xyz;
            let _e303 = i_8;
            let _e308 = unnamed.weatherData[(5i + (2i * _e303))];
            hi_2 = _e308.xyz;
            let _e311 = lo_2[1u];
            let _e313 = (*eye_7)[1u];
            h_4 = (_e311 - _e313);
            let _e315 = h_4;
            edge_3 = (0.081f + (0.03f * _e315));
            let _e319 = (*ray_14)[1u];
            wider = (-0.03f * _e319);
            let _e321 = (*eye_7);
            let _e323 = slant_1;
            let _e324 = h_4;
            q_10 = (_e321.xz - (_e323 * _e324));
            let _e327 = (*ray_14);
            let _e329 = slant_1;
            let _e331 = (*ray_14)[1u];
            turn_1 = (_e327.xz + (_e329 * _e331));
            let _e334 = q_10;
            let _e335 = lo_2;
            let _e337 = (_e334 - _e335.xz);
            let _e338 = hi_2;
            let _e340 = q_10;
            let _e341 = (_e338.xz - _e340);
            let _e347 = edge_3;
            at_11 = (vec4<f32>(_e337.x, _e337.y, _e341.x, _e341.y) + vec4(_e347));
            let _e350 = turn_1;
            let _e351 = turn_1;
            let _e352 = -(_e351);
            let _e358 = wider;
            by = (vec4<f32>(_e350.x, _e350.y, _e352.x, _e352.y) + vec4(_e358));
            let _e361 = (*limit_4);
            part_3 = vec2<f32>(0f, _e361);
            let _e364 = (*ray_14)[1u];
            if (abs(_e364) > 0.000001f) {
                let _e368 = (*ray_14)[1u];
                if (_e368 > 0f) {
                    let _e370 = (*limit_4);
                    let _e371 = h_4;
                    let _e373 = (*ray_14)[1u];
                    local_51 = vec2<f32>(0f, min(_e370, (_e371 / _e373)));
                } else {
                    let _e377 = h_4;
                    let _e379 = (*ray_14)[1u];
                    let _e382 = (*limit_4);
                    local_51 = vec2<f32>(max(0f, (_e377 / _e379)), _e382);
                }
                let _e384 = local_51;
                part_3 = _e384;
            } else {
                let _e385 = h_4;
                if (_e385 < 0f) {
                    continue;
                }
            }
            k_5 = 0i;
            loop {
                let _e387 = k_5;
                if (_e387 < 4i) {
                    let _e389 = k_5;
                    let _e391 = by[_e389];
                    if (abs(_e391) > 0.000001f) {
                        let _e394 = k_5;
                        let _e396 = by[_e394];
                        if (_e396 > 0f) {
                            let _e399 = part_3[0u];
                            let _e400 = k_5;
                            let _e402 = at_11[_e400];
                            let _e404 = k_5;
                            let _e406 = by[_e404];
                            let _e410 = part_3[1u];
                            local_52 = vec2<f32>(max(_e399, (-(_e402) / _e406)), _e410);
                        } else {
                            let _e413 = part_3[0u];
                            let _e415 = part_3[1u];
                            let _e416 = k_5;
                            let _e418 = at_11[_e416];
                            let _e420 = k_5;
                            let _e422 = by[_e420];
                            local_52 = vec2<f32>(_e413, min(_e415, (-(_e418) / _e422)));
                        }
                        let _e426 = local_52;
                        part_3 = _e426;
                    } else {
                        let _e427 = k_5;
                        let _e429 = at_11[_e427];
                        if (_e429 < 0f) {
                            part_3[1u] = 0f;
                        }
                    }
                    continue;
                } else {
                    break;
                }
                continuing {
                    let _e432 = k_5;
                    k_5 = (_e432 + 1i);
                }
            }
            let _e435 = part_3[1u];
            let _e437 = part_3[0u];
            if (_e435 > _e437) {
                let _e440 = span_4[0u];
                let _e442 = part_3[0u];
                let _e445 = span_4[1u];
                let _e447 = part_3[1u];
                span_4 = vec2<f32>(min(_e440, _e442), max(_e445, _e447));
            }
            continue;
        } else {
            break;
        }
        continuing {
            let _e450 = i_8;
            i_8 = (_e450 + 1i);
        }
    }
    let _e452 = span_4;
    return _e452;
}

fn march_u0028_vf3_u003b_vf3_u003b_vf3_u003b_f1_u003b_i1_u003b_f1_u003b_vi2_u003b_vf3_u003b_f1_u003b(eye_8: ptr<function, vec3<f32>>, ray_15: ptr<function, vec3<f32>>, l_4: ptr<function, vec3<f32>>, limit_5: ptr<function, f32>, steps_1: ptr<function, i32>, offset_3: ptr<function, f32>, tile_4: ptr<function, vec2<i32>>, scattered_1: ptr<function, vec3<f32>>, transmittance: ptr<function, f32>) {
    var time_3: f32;
    var g_6: f32;
    var volumes_1: i32;
    var clouds_2: bool;
    var sunPhase: f32;
    var local_53: f32;
    var param_195: f32;
    var param_196: f32;
    var sunlit: bool;
    var rainHaze_1: f32;
    var snowHaze_1: f32;
    var lamps: bool;
    var halos: bool;
    var cover_3: vec2<f32>;
    var local_54: vec2<f32>;
    var param_197: vec3<f32>;
    var param_198: vec3<f32>;
    var param_199: f32;
    var haze: f32;
    var param_200: vec3<f32>;
    var param_201: vec3<f32>;
    var param_202: f32;
    var param_203: vec3<f32>;
    var param_204: vec3<f32>;
    var param_205: f32;
    var param_206: f32;
    var param_207: vec2<i32>;
    var param_208: f32;
    var param_209: f32;
    var param_210: vec2<f32>;
    var param_211: vec4<f32>;
    var param_212: vec4<f32>;
    var span_5: vec2<f32>;
    var param_213: vec3<f32>;
    var param_214: vec3<f32>;
    var param_215: f32;
    var param_216: i32;
    var even_1: f32;
    var crossed: f32;
    var extra: f32;
    var sparse: f32;
    var dense: f32;
    var local_55: f32;
    var enter_1: f32;
    var local_56: f32;
    var leave: f32;
    var early_1: vec4<f32>;
    var late_1: vec4<f32>;
    var thicker_1: f32;
    var k_6: i32;
    var share_3: f32;
    var t_7: f32;
    var dt_1: f32;
    var within: bool;
    var local_57: f32;
    var p_21: vec3<f32>;
    var fog_1: f32;
    var base: f32;
    var open_1: bool;
    var local_58: f32;
    var param_217: vec3<f32>;
    var param_218: i32;
    var local_59: f32;
    var param_219: vec3<f32>;
    var param_220: i32;
    var param_221: vec3<f32>;
    var extinction: f32;
    var smoke: vec3<f32>;
    var v_5: i32;
    var density_4: f32;
    var param_222: i32;
    var param_223: vec3<f32>;
    var param_224: f32;
    var material: vec4<f32>;
    var sun_2: f32;
    var local_60: f32;
    var param_225: vec3<f32>;
    var param_226: vec3<f32>;
    var param_227: vec3<f32>;
    var param_228: vec3<f32>;
    var param_229: vec4<f32>;
    var param_230: vec4<f32>;
    var light_3: vec3<f32>;
    var source_2: vec3<f32>;
    var param_231: vec3<f32>;
    var param_232: f32;
    var param_233: vec2<i32>;
    var param_234: vec3<f32>;
    var param_235: f32;
    var fade: f32;
    var passed: vec4<f32>;
    var param_236: vec3<f32>;
    var param_237: vec3<f32>;
    var param_238: f32;
    var param_239: f32;
    var param_240: vec2<i32>;
    var param_241: f32;
    var param_242: f32;
    var param_243: vec2<f32>;
    var param_244: vec4<f32>;
    var param_245: vec4<f32>;
    var phi_5373_: bool;
    var phi_5405_: bool;
    var phi_5423_: bool;
    var phi_5438_: bool;
    var phi_5468_: bool;
    var phi_5476_: bool;
    var phi_5731_: bool;
    var phi_5896_: bool;

    let _e354 = unnamed_1.fogData[0i][3u];
    time_3 = _e354;
    let _e358 = unnamed_1.fogData[3i][2u];
    g_6 = _e358;
    let _e362 = unnamed_1.fogData[5i][3u];
    volumes_1 = i32(_e362);
    let _e367 = unnamed_1.fogData[6i][1u];
    let _e368 = (_e367 > 0f);
    phi_5373_ = _e368;
    if _e368 {
        let _e372 = unnamed_1.fogData[7i][3u];
        phi_5373_ = (_e372 > 0f);
    }
    let _e375 = phi_5373_;
    clouds_2 = _e375;
    let _e376 = (*l_4);
    let _e377 = (*l_4);
    if (dot(_e376, _e377) > 0f) {
        let _e383 = unnamed_1.fogData[4i][0u];
        local_53 = _e383;
    } else {
        local_53 = 0f;
    }
    let _e384 = local_53;
    let _e386 = (*ray_15);
    let _e387 = (*l_4);
    let _e389 = g_6;
    param_195 = _e389;
    param_196 = dot(_e386, _e387);
    let _e390 = phase_u0028_f1_u003b_f1_u003b((&param_195), (&param_196));
    sunPhase = ((3.1415927f * _e384) * _e390);
    let _e392 = sunPhase;
    let _e393 = (_e392 > 0f);
    phi_5405_ = _e393;
    if _e393 {
        let _e396 = unnamed_1.fogData[48i];
        phi_5405_ = any((_e396.xyz > vec3<f32>(0f, 0f, 0f)));
    }
    let _e401 = phi_5405_;
    sunlit = _e401;
    let _e405 = unnamed.weatherData[0i][3u];
    rainHaze_1 = (0.012f * _e405);
    let _e410 = unnamed.weatherData[2i][2u];
    snowHaze_1 = (0.03f * _e410);
    let _e415 = unnamed_1.fogData[4i][1u];
    let _e416 = (_e415 > 0f);
    phi_5423_ = _e416;
    if _e416 {
        let _e420 = unnamed.localLights[0i][0u];
        phi_5423_ = (_e420 > 0.5f);
    }
    let _e423 = phi_5423_;
    lamps = _e423;
    let _e424 = lamps;
    phi_5438_ = _e424;
    if _e424 {
        let _e428 = unnamed_1.fogData[2i][3u];
        let _e429 = rainHaze_1;
        let _e431 = snowHaze_1;
        let _e436 = unnamed_1.fogData[54i][2u];
        phi_5438_ = ((((_e428 + _e429) + _e431) + _e436) > 0f);
    }
    let _e440 = phi_5438_;
    halos = _e440;
    let _e441 = rainHaze_1;
    let _e442 = snowHaze_1;
    if ((_e441 + _e442) > 0f) {
        let _e445 = (*eye_8);
        param_197 = _e445;
        let _e446 = (*ray_15);
        param_198 = _e446;
        let _e447 = (*limit_5);
        param_199 = _e447;
        let _e448 = coverSpan_u0028_vf3_u003b_vf3_u003b_f1_u003b((&param_197), (&param_198), (&param_199));
        local_54 = _e448;
    } else {
        let _e449 = (*limit_5);
        local_54 = vec2<f32>(_e449, 0f);
    }
    let _e451 = local_54;
    cover_3 = _e451;
    let _e452 = sunlit;
    let _e454 = volumes_1;
    let _e456 = (!(_e452) && (_e454 == 0i));
    phi_5468_ = _e456;
    if _e456 {
        let _e460 = unnamed_1.fogData[54i][2u];
        phi_5468_ = (_e460 <= 0f);
    }
    let _e463 = phi_5468_;
    phi_5476_ = _e463;
    if _e463 {
        let _e465 = cover_3[1u];
        let _e467 = cover_3[0u];
        phi_5476_ = (_e465 <= _e467);
    }
    let _e470 = phi_5476_;
    if _e470 {
        let _e471 = rainHaze_1;
        let _e472 = snowHaze_1;
        haze = (_e471 + _e472);
        let _e474 = (*eye_8);
        param_200 = _e474;
        let _e475 = (*ray_15);
        param_201 = _e475;
        let _e476 = (*limit_5);
        param_202 = _e476;
        let _e477 = fogDepth_u0028_vf3_u003b_vf3_u003b_f1_u003b((&param_200), (&param_201), (&param_202));
        let _e479 = haze;
        let _e480 = (*limit_5);
        (*transmittance) = exp((-(_e477) - (_e479 * _e480)));
        let _e486 = unnamed_1.fogData[2i];
        let _e490 = unnamed_1.fogData[5i];
        let _e493 = (*transmittance);
        (*scattered_1) = ((_e486.xyz * _e490.xyz) * (1f - _e493));
        let _e496 = halos;
        if _e496 {
            let _e497 = haze;
            let _e498 = (*limit_5);
            let _e501 = haze;
            let _e502 = (*limit_5);
            let _e505 = (*eye_8);
            param_203 = _e505;
            let _e506 = (*ray_15);
            param_204 = _e506;
            let _e507 = (*limit_5);
            param_205 = _e507;
            let _e508 = (*offset_3);
            param_206 = _e508;
            let _e509 = (*tile_4);
            param_207 = _e509;
            let _e510 = rainHaze_1;
            param_208 = _e510;
            let _e511 = snowHaze_1;
            param_209 = _e511;
            let _e512 = cover_3;
            param_210 = _e512;
            param_211 = (vec4<f32>(0.125f, 0.25f, 0.375f, 0.5f) * (_e497 * _e498));
            param_212 = (vec4<f32>(0.625f, 0.75f, 0.875f, 1f) * (_e501 * _e502));
            let _e513 = lampGlow_u0028_vf3_u003b_vf3_u003b_f1_u003b_f1_u003b_vi2_u003b_f1_u003b_f1_u003b_vf2_u003b_vf4_u003b_vf4_u003b((&param_203), (&param_204), (&param_205), (&param_206), (&param_207), (&param_208), (&param_209), (&param_210), (&param_211), (&param_212));
            let _e514 = (*scattered_1);
            (*scattered_1) = (_e514 + _e513);
        }
        return;
    }
    let _e516 = (*eye_8);
    param_213 = _e516;
    let _e517 = (*ray_15);
    param_214 = _e517;
    let _e518 = (*limit_5);
    param_215 = _e518;
    let _e519 = volumes_1;
    param_216 = _e519;
    let _e520 = boxSpan_u0028_vf3_u003b_vf3_u003b_f1_u003b_i1_u003b((&param_213), (&param_214), (&param_215), (&param_216));
    span_5 = _e520;
    let _e521 = (*limit_5);
    let _e522 = (*steps_1);
    even_1 = (_e521 / f32(_e522));
    let _e526 = span_5[1u];
    let _e528 = span_5[0u];
    crossed = max((_e526 - _e528), 0f);
    let _e531 = crossed;
    let _e532 = (*limit_5);
    let _e536 = crossed;
    let _e538 = crossed;
    let _e539 = even_1;
    extra = (((0.5f * (1f - (_e531 / _e532))) * _e536) / (_e538 + _e539));
    let _e542 = extra;
    let _e544 = (*limit_5);
    sparse = ((1f - _e542) / _e544);
    let _e546 = crossed;
    if (_e546 > 0f) {
        let _e548 = sparse;
        let _e549 = extra;
        let _e550 = crossed;
        local_55 = (_e548 + (_e549 / _e550));
    } else {
        let _e553 = sparse;
        local_55 = _e553;
    }
    let _e554 = local_55;
    dense = _e554;
    let _e555 = crossed;
    if (_e555 > 0f) {
        let _e558 = span_5[0u];
        let _e559 = sparse;
        local_56 = (_e558 * _e559);
    } else {
        local_56 = 2f;
    }
    let _e561 = local_56;
    enter_1 = _e561;
    let _e562 = enter_1;
    let _e563 = crossed;
    let _e564 = dense;
    leave = (_e562 + (_e563 * _e564));
    (*scattered_1) = vec3<f32>(0f, 0f, 0f);
    (*transmittance) = 1f;
    early_1 = vec4<f32>(0f, 0f, 0f, 0f);
    late_1 = vec4<f32>(0f, 0f, 0f, 0f);
    thicker_1 = 0f;
    k_6 = 0i;
    loop {
        let _e567 = k_6;
        if (_e567 < 256i) {
            let _e569 = k_6;
            let _e570 = (*steps_1);
            if (_e569 >= _e570) {
                break;
            }
            let _e572 = k_6;
            let _e574 = (*offset_3);
            let _e576 = (*steps_1);
            share_3 = ((f32(_e572) + _e574) / f32(_e576));
            let _e579 = share_3;
            let _e580 = sparse;
            t_7 = (_e579 / _e580);
            let _e582 = even_1;
            dt_1 = _e582;
            let _e583 = extra;
            if (_e583 > 0f) {
                let _e585 = share_3;
                let _e586 = enter_1;
                let _e588 = share_3;
                let _e589 = leave;
                within = ((_e585 >= _e586) && (_e588 < _e589));
                let _e592 = share_3;
                let _e593 = enter_1;
                if (_e592 >= _e593) {
                    let _e595 = within;
                    if _e595 {
                        let _e597 = span_5[0u];
                        let _e598 = share_3;
                        let _e599 = enter_1;
                        let _e601 = dense;
                        local_57 = (_e597 + ((_e598 - _e599) / _e601));
                    } else {
                        let _e605 = span_5[1u];
                        let _e606 = share_3;
                        let _e607 = leave;
                        let _e609 = sparse;
                        local_57 = (_e605 + ((_e606 - _e607) / _e609));
                    }
                    let _e612 = local_57;
                    t_7 = _e612;
                }
                let _e613 = (*steps_1);
                let _e615 = within;
                let _e616 = dense;
                let _e617 = sparse;
                dt_1 = (1f / (f32(_e613) * select(_e617, _e616, _e615)));
            }
            let _e621 = (*eye_8);
            let _e622 = (*ray_15);
            let _e623 = t_7;
            p_21 = (_e621 + (_e622 * _e623));
            let _e629 = unnamed_1.fogData[2i][3u];
            let _e633 = unnamed_1.fogData[3i][1u];
            let _e636 = p_21[1u];
            let _e640 = unnamed_1.fogData[3i][0u];
            fog_1 = (_e629 * exp((-(_e633) * max((_e636 - _e640), 0f))));
            let _e646 = fog_1;
            base = _e646;
            let _e647 = t_7;
            let _e649 = cover_3[0u];
            let _e650 = (_e647 < _e649);
            phi_5731_ = _e650;
            if !(_e650) {
                let _e652 = t_7;
                let _e654 = cover_3[1u];
                phi_5731_ = (_e652 > _e654);
            }
            let _e657 = phi_5731_;
            open_1 = _e657;
            let _e658 = rainHaze_1;
            if (_e658 > 0f) {
                let _e660 = open_1;
                if _e660 {
                    let _e661 = rainHaze_1;
                    local_58 = _e661;
                } else {
                    let _e662 = rainHaze_1;
                    let _e663 = p_21;
                    param_217 = _e663;
                    param_218 = 0i;
                    let _e664 = airCover_u0028_vf3_u003b_i1_u003b((&param_217), (&param_218));
                    local_58 = (_e662 * (1f - _e664));
                }
                let _e667 = local_58;
                let _e668 = fog_1;
                fog_1 = (_e668 + _e667);
            }
            let _e670 = snowHaze_1;
            if (_e670 > 0f) {
                let _e672 = open_1;
                if _e672 {
                    let _e673 = snowHaze_1;
                    local_59 = _e673;
                } else {
                    let _e674 = snowHaze_1;
                    let _e675 = p_21;
                    param_219 = _e675;
                    param_220 = 1i;
                    let _e676 = airCover_u0028_vf3_u003b_i1_u003b((&param_219), (&param_220));
                    local_59 = (_e674 * (1f - _e676));
                }
                let _e679 = local_59;
                let _e680 = fog_1;
                fog_1 = (_e680 + _e679);
            }
            let _e682 = p_21;
            param_221 = _e682;
            let _e683 = mistDensity_u0028_vf3_u003b((&param_221));
            let _e684 = fog_1;
            fog_1 = (_e684 + _e683);
            let _e686 = fog_1;
            extinction = _e686;
            smoke = vec3<f32>(0f, 0f, 0f);
            v_5 = 0i;
            loop {
                let _e687 = v_5;
                if (_e687 < 8i) {
                    let _e689 = v_5;
                    let _e690 = volumes_1;
                    if (_e689 >= _e690) {
                        break;
                    }
                    let _e692 = v_5;
                    param_222 = _e692;
                    let _e693 = p_21;
                    param_223 = _e693;
                    let _e694 = time_3;
                    param_224 = _e694;
                    let _e695 = volumeDensity_u0028_i1_u003b_vf3_u003b_f1_u003b((&param_222), (&param_223), (&param_224));
                    density_4 = _e695;
                    let _e696 = density_4;
                    if (_e696 <= 0f) {
                        continue;
                    }
                    let _e698 = v_5;
                    let _e704 = unnamed_1.fogData[((8i + (5i * _e698)) + 1i)];
                    material = _e704;
                    let _e705 = density_4;
                    let _e706 = extinction;
                    extinction = (_e706 + _e705);
                    let _e708 = material;
                    let _e710 = density_4;
                    let _e712 = smoke;
                    smoke = (_e712 + (_e708.xyz * _e710));
                    continue;
                } else {
                    break;
                }
                continuing {
                    let _e714 = v_5;
                    v_5 = (_e714 + 1i);
                }
            }
            let _e716 = extinction;
            if (_e716 <= 0.0000001f) {
                continue;
            }
            let _e718 = sunlit;
            if _e718 {
                let _e719 = p_21;
                param_225 = _e719;
                let _e720 = sunShadow_u0028_vf3_u003b((&param_225));
                local_60 = _e720;
            } else {
                local_60 = 0f;
            }
            let _e721 = local_60;
            sun_2 = _e721;
            let _e722 = sun_2;
            if (_e722 > 0f) {
                let _e724 = p_21;
                param_226 = _e724;
                let _e725 = smokeSun_u0028_vf3_u003b((&param_226));
                let _e726 = sun_2;
                sun_2 = (_e726 * _e725);
            }
            let _e728 = clouds_2;
            let _e729 = sun_2;
            if (_e728 && (_e729 > 0f)) {
                let _e732 = p_21;
                param_227 = _e732;
                let _e733 = (*l_4);
                param_228 = _e733;
                let _e735 = unnamed.cloudLayer;
                param_229 = _e735;
                let _e737 = unnamed.cloudMap;
                param_230 = _e737;
                let _e738 = cloudShadow_u0028_vf3_u003b_vf3_u003b_vf4_u003b_vf4_u003b((&param_227), (&param_228), (&param_229), (&param_230));
                let _e739 = sun_2;
                sun_2 = (_e739 * _e738);
            }
            let _e741 = sunPhase;
            let _e742 = sun_2;
            let _e746 = unnamed_1.fogData[48i];
            let _e751 = unnamed_1.fogData[5i];
            light_3 = ((_e746.xyz * (_e741 * _e742)) + _e751.xyz);
            let _e756 = unnamed_1.fogData[2i];
            let _e758 = fog_1;
            let _e760 = smoke;
            let _e762 = light_3;
            source_2 = (((_e756.xyz * _e758) + _e760) * _e762);
            let _e764 = lamps;
            phi_5896_ = _e764;
            if _e764 {
                let _e765 = smoke;
                phi_5896_ = any((_e765 > vec3<f32>(0f, 0f, 0f)));
            }
            let _e769 = phi_5896_;
            if _e769 {
                let _e770 = smoke;
                let _e774 = unnamed_1.fogData[4i][1u];
                let _e776 = p_21;
                param_231 = _e776;
                let _e777 = t_7;
                param_232 = _e777;
                let _e778 = (*tile_4);
                param_233 = _e778;
                let _e779 = (*ray_15);
                param_234 = _e779;
                let _e780 = g_6;
                param_235 = _e780;
                let _e781 = localScatter_u0028_vf3_u003b_f1_u003b_vi2_u003b_vf3_u003b_f1_u003b((&param_231), (&param_232), (&param_233), (&param_234), (&param_235));
                let _e783 = source_2;
                source_2 = (_e783 + ((_e770 * _e774) * _e781));
            }
            let _e785 = extinction;
            let _e787 = dt_1;
            fade = exp((-(_e785) * _e787));
            let _e790 = (*transmittance);
            let _e791 = source_2;
            let _e793 = fade;
            let _e796 = extinction;
            let _e799 = (*scattered_1);
            (*scattered_1) = (_e799 + (((_e791 * _e790) * (1f - _e793)) / vec3(_e796)));
            let _e801 = fade;
            let _e802 = (*transmittance);
            (*transmittance) = (_e802 * _e801);
            let _e804 = extinction;
            let _e805 = base;
            let _e807 = dt_1;
            let _e809 = thicker_1;
            thicker_1 = (_e809 + ((_e804 - _e805) * _e807));
            let _e811 = t_7;
            let _e812 = dt_1;
            passed = vec4((_e811 + (0.5f * _e812)));
            let _e816 = early_1;
            let _e817 = thicker_1;
            let _e819 = (*limit_5);
            let _e821 = passed;
            early_1 = select(_e816, vec4(_e817), ((vec4<f32>(0.125f, 0.25f, 0.375f, 0.5f) * _e819) >= _e821));
            let _e824 = late_1;
            let _e825 = thicker_1;
            let _e827 = (*limit_5);
            let _e829 = passed;
            late_1 = select(_e824, vec4(_e825), ((vec4<f32>(0.625f, 0.75f, 0.875f, 2f) * _e827) >= _e829));
            continue;
        } else {
            break;
        }
        continuing {
            let _e832 = k_6;
            k_6 = (_e832 + 1i);
        }
    }
    let _e834 = halos;
    if _e834 {
        let _e835 = (*eye_8);
        param_236 = _e835;
        let _e836 = (*ray_15);
        param_237 = _e836;
        let _e837 = (*limit_5);
        param_238 = _e837;
        let _e838 = (*offset_3);
        param_239 = _e838;
        let _e839 = (*tile_4);
        param_240 = _e839;
        let _e840 = rainHaze_1;
        param_241 = _e840;
        let _e841 = snowHaze_1;
        param_242 = _e841;
        let _e842 = cover_3;
        param_243 = _e842;
        let _e843 = early_1;
        param_244 = _e843;
        let _e844 = late_1;
        param_245 = _e844;
        let _e845 = lampGlow_u0028_vf3_u003b_vf3_u003b_f1_u003b_f1_u003b_vi2_u003b_f1_u003b_f1_u003b_vf2_u003b_vf4_u003b_vf4_u003b((&param_236), (&param_237), (&param_238), (&param_239), (&param_240), (&param_241), (&param_242), (&param_243), (&param_244), (&param_245));
        let _e846 = (*scattered_1);
        (*scattered_1) = (_e846 + _e845);
    }
    return;
}

fn sameBoxes_u0028_vf3_u003b_vf3_u003b_f1_u003b_vf4_u003b(eye_9: ptr<function, vec3<f32>>, ray_16: ptr<function, vec3<f32>>, limit_6: ptr<function, f32>, other: ptr<function, vec4<f32>>) -> bool {
    var volumes_2: i32;
    var v_6: i32;
    var a_13: vec2<f32>;
    var param_246: i32;
    var param_247: vec3<f32>;
    var param_248: vec3<f32>;
    var param_249: f32;
    var b_8: vec2<f32>;
    var param_250: i32;
    var param_251: vec3<f32>;
    var param_252: vec3<f32>;
    var param_253: f32;
    var phi_6139_: bool;
    var phi_6156_: bool;

    let _e260 = unnamed_1.fogData[5i][3u];
    volumes_2 = i32(_e260);
    v_6 = 0i;
    loop {
        let _e262 = v_6;
        if (_e262 < 8i) {
            let _e264 = v_6;
            let _e265 = volumes_2;
            if (_e264 >= _e265) {
                break;
            }
            let _e267 = v_6;
            let _e274 = unnamed_1.fogData[((8i + (5i * _e267)) + 4i)][0u];
            if (_e274 <= 0f) {
                continue;
            }
            let _e276 = v_6;
            param_246 = _e276;
            let _e277 = (*eye_9);
            param_247 = _e277;
            let _e278 = (*ray_16);
            param_248 = _e278;
            let _e279 = (*limit_6);
            param_249 = _e279;
            let _e280 = boxPart_u0028_i1_u003b_vf3_u003b_vf3_u003b_f1_u003b((&param_246), (&param_247), (&param_248), (&param_249));
            a_13 = _e280;
            let _e281 = v_6;
            param_250 = _e281;
            let _e282 = (*eye_9);
            param_251 = _e282;
            let _e283 = (*other);
            param_252 = _e283.xyz;
            let _e286 = (*other)[3u];
            param_253 = _e286;
            let _e287 = boxPart_u0028_i1_u003b_vf3_u003b_vf3_u003b_f1_u003b((&param_250), (&param_251), (&param_252), (&param_253));
            b_8 = _e287;
            let _e289 = a_13[1u];
            let _e291 = a_13[0u];
            let _e292 = (_e289 <= _e291);
            phi_6139_ = _e292;
            if _e292 {
                let _e294 = b_8[1u];
                let _e296 = b_8[0u];
                phi_6139_ = (_e294 <= _e296);
            }
            let _e299 = phi_6139_;
            if _e299 {
                continue;
            }
            let _e301 = a_13[1u];
            let _e303 = a_13[0u];
            let _e304 = (_e301 <= _e303);
            phi_6156_ = _e304;
            if !(_e304) {
                let _e307 = b_8[1u];
                let _e309 = b_8[0u];
                phi_6156_ = (_e307 <= _e309);
            }
            let _e312 = phi_6156_;
            if _e312 {
                return false;
            }
            let _e314 = a_13[0u];
            let _e316 = b_8[0u];
            let _e320 = a_13[1u];
            let _e322 = b_8[1u];
            let _e326 = v_6;
            let _e333 = unnamed_1.fogData[((8i + (5i * _e326)) + 1i)][3u];
            if ((max(abs((_e314 - _e316)), abs((_e320 - _e322))) * _e333) > 0.05f) {
                return false;
            }
            continue;
        } else {
            break;
        }
        continuing {
            let _e336 = v_6;
            v_6 = (_e336 + 1i);
        }
    }
    return true;
}

fn densest_u0028_vf3_u003b_vf3_u003b_f1_u003b_f1_u003b(eye_10: ptr<function, vec3<f32>>, ray_17: ptr<function, vec3<f32>>, near_1: ptr<function, f32>, far_2: ptr<function, f32>) -> f32 {
    var low_4: f32;
    var sum_3: f32;
    var k_7: i32;
    var p_22: vec3<f32>;
    var here_2: vec2<f32>;
    var param_254: vec2<f32>;
    var volumes_3: i32;
    var v_7: i32;
    var part_4: vec2<f32>;
    var param_255: i32;
    var param_256: vec3<f32>;
    var param_257: vec3<f32>;
    var param_258: f32;
    var sphere_1: vec4<f32>;
    var local_61: vec3<f32>;
    var middle_1: f32;
    var r2_3: f32;
    var inside_5: f32;
    var reach_2: f32;
    var depth_4: f32;
    var phi_6277_: bool;
    var phi_6399_: bool;

    let _e266 = (*eye_10)[1u];
    let _e268 = (*ray_17)[1u];
    let _e269 = (*near_1);
    let _e273 = (*eye_10)[1u];
    let _e275 = (*ray_17)[1u];
    let _e276 = (*far_2);
    low_4 = min((_e266 + (_e268 * _e269)), (_e273 + (_e275 * _e276)));
    let _e283 = unnamed_1.fogData[2i][3u];
    let _e287 = unnamed_1.fogData[3i][1u];
    let _e289 = low_4;
    let _e293 = unnamed_1.fogData[3i][0u];
    let _e302 = unnamed.weatherData[0i][3u];
    let _e308 = unnamed.weatherData[2i][2u];
    sum_3 = (((_e283 * exp((-(_e287) * max((_e289 - _e293), 0f)))) + (0.012f * _e302)) + (0.03f * _e308));
    let _e314 = unnamed_1.fogData[54i][2u];
    if (_e314 > 0f) {
        k_7 = 0i;
        loop {
            let _e316 = k_7;
            if (_e316 < 3i) {
                let _e318 = (*eye_10);
                let _e319 = (*ray_17);
                let _e320 = (*near_1);
                let _e321 = (*far_2);
                let _e322 = k_7;
                p_22 = (_e318 + (_e319 * mix(_e320, _e321, (0.5f * f32(_e322)))));
                let _e328 = p_22;
                param_254 = _e328.xz;
                let _e330 = mistAt_u0028_vf2_u003b((&param_254));
                here_2 = _e330;
                let _e332 = here_2[1u];
                let _e333 = (_e332 > 0f);
                phi_6277_ = _e333;
                if _e333 {
                    let _e335 = p_22[1u];
                    let _e337 = here_2[0u];
                    let _e341 = unnamed_1.fogData[54i][0u];
                    let _e346 = unnamed_1.fogData[54i][3u];
                    let _e350 = unnamed_1.fogData[54i][1u];
                    phi_6277_ = (_e335 < ((_e337 + _e341) + (_e346 * _e350)));
                }
                let _e355 = phi_6277_;
                if _e355 {
                    let _e359 = unnamed_1.fogData[54i][2u];
                    let _e360 = sum_3;
                    sum_3 = (_e360 + _e359);
                    break;
                }
                continue;
            } else {
                break;
            }
            continuing {
                let _e362 = k_7;
                k_7 = (_e362 + 1i);
            }
        }
    }
    let _e367 = unnamed_1.fogData[5i][3u];
    volumes_3 = i32(_e367);
    v_7 = 0i;
    loop {
        let _e369 = v_7;
        if (_e369 < 8i) {
            let _e371 = v_7;
            let _e372 = volumes_3;
            if (_e371 >= _e372) {
                break;
            }
            let _e374 = v_7;
            let _e381 = unnamed_1.fogData[((8i + (5i * _e374)) + 4i)][0u];
            if (_e381 > 0f) {
                let _e383 = v_7;
                param_255 = _e383;
                let _e384 = (*eye_10);
                param_256 = _e384;
                let _e385 = (*ray_17);
                param_257 = _e385;
                let _e386 = (*far_2);
                param_258 = _e386;
                let _e387 = boxPart_u0028_i1_u003b_vf3_u003b_vf3_u003b_f1_u003b((&param_255), (&param_256), (&param_257), (&param_258));
                part_4 = _e387;
                let _e389 = part_4[1u];
                let _e391 = part_4[0u];
                let _e392 = (*near_1);
                if (_e389 > max(_e391, _e392)) {
                    let _e395 = v_7;
                    let _e402 = unnamed_1.fogData[((8i + (5i * _e395)) + 1i)][3u];
                    let _e404 = sum_3;
                    sum_3 = (_e404 + (1.7f * _e402));
                }
                continue;
            }
            let _e406 = v_7;
            let _e412 = unnamed_1.fogData[((8i + (5i * _e406)) + 0i)];
            sphere_1 = _e412;
            let _e413 = sphere_1;
            let _e415 = (*eye_10);
            local_61 = (_e413.xyz - _e415);
            let _e417 = local_61;
            let _e418 = (*ray_17);
            middle_1 = dot(_e417, _e418);
            let _e421 = sphere_1[3u];
            let _e423 = sphere_1[3u];
            r2_3 = (_e421 * _e423);
            let _e425 = r2_3;
            let _e426 = local_61;
            let _e427 = local_61;
            let _e429 = middle_1;
            let _e430 = middle_1;
            inside_5 = (_e425 - (dot(_e426, _e427) - (_e429 * _e430)));
            let _e434 = inside_5;
            if (_e434 <= 0f) {
                continue;
            }
            let _e436 = inside_5;
            reach_2 = sqrt(_e436);
            let _e438 = inside_5;
            let _e439 = r2_3;
            depth_4 = (_e438 / _e439);
            let _e441 = middle_1;
            let _e442 = reach_2;
            let _e444 = (*far_2);
            let _e445 = ((_e441 - _e442) < _e444);
            phi_6399_ = _e445;
            if _e445 {
                let _e446 = middle_1;
                let _e447 = reach_2;
                let _e449 = (*near_1);
                phi_6399_ = ((_e446 + _e447) > _e449);
            }
            let _e452 = phi_6399_;
            if _e452 {
                let _e453 = depth_4;
                let _e455 = depth_4;
                let _e457 = v_7;
                let _e464 = unnamed_1.fogData[((8i + (5i * _e457)) + 1i)][3u];
                let _e466 = sum_3;
                sum_3 = (_e466 + (((1.7f * _e453) * _e455) * _e464));
            }
            continue;
        } else {
            break;
        }
        continuing {
            let _e468 = v_7;
            v_7 = (_e468 + 1i);
        }
    }
    let _e470 = sum_3;
    return _e470;
}

fn ndcAt_u0028_vf2_u003b_vi2_u003b(position_1: ptr<function, vec2<f32>>, size_6: ptr<function, vec2<i32>>) -> vec2<f32> {
    var ndc: vec2<f32>;

    let _e244 = (*position_1);
    let _e245 = (*size_6);
    ndc = (((_e244 / vec2<f32>(_e245)) * 2f) - vec2(1f));
    let _e252 = ndc[1u];
    ndc[1u] = -(_e252);
    let _e255 = ndc;
    return _e255;
}

fn marchedRay_u0028_vi2_u003b_vi2_u003b(at_12: ptr<function, vec2<i32>>, size_7: ptr<function, vec2<i32>>) -> vec4<f32> {
    var texel_5: vec2<i32>;
    var hit: vec4<f32>;
    var param_259: vec2<f32>;
    var param_260: vec2<i32>;
    var path: vec3<f32>;
    var dist_1: f32;
    var local_62: vec4<f32>;

    let _e250 = (*at_12);
    texel_5 = (vec2(2i) * _e250);
    let _e255 = unnamed_1.fogMatrices[0i];
    let _e256 = texel_5;
    param_259 = (vec2<f32>(_e256) + vec2(1f));
    let _e260 = (*size_7);
    param_260 = _e260;
    let _e261 = ndcAt_u0028_vf2_u003b_vi2_u003b((&param_259), (&param_260));
    let _e262 = texel_5;
    let _e263 = textureLoad(sceneDepthTexture, _e262, 0i);
    hit = (_e255 * vec4<f32>(_e261.x, _e261.y, _e263.x, 1f));
    let _e269 = hit;
    let _e272 = hit[3u];
    let _e277 = unnamed_1.fogData[0i];
    path = ((_e269.xyz / vec3(_e272)) - _e277.xyz);
    let _e280 = path;
    dist_1 = length(_e280);
    let _e282 = dist_1;
    let _e284 = dist_1;
    if ((_e282 > 0.00001f) && (_e284 < 1000000000000000000000000000000f)) {
        let _e287 = path;
        let _e288 = dist_1;
        let _e290 = (_e287 / vec3(_e288));
        let _e291 = dist_1;
        let _e295 = unnamed_1.fogData[3i][3u];
        local_62 = vec4<f32>(_e290.x, _e290.y, _e290.z, min(_e291, _e295));
    } else {
        local_62 = vec4<f32>(0f, 0f, 0f, 0f);
    }
    let _e301 = local_62;
    return _e301;
}

fn spline_u0028_f1_u003b(f_8: ptr<function, f32>) -> vec4<f32> {
    var g_7: f32;
    var f2_: f32;
    var g2_: f32;

    let _e245 = (*f_8);
    g_7 = (1f - _e245);
    let _e247 = (*f_8);
    let _e248 = (*f_8);
    f2_ = (_e247 * _e248);
    let _e250 = g_7;
    let _e251 = g_7;
    g2_ = (_e250 * _e251);
    let _e253 = g2_;
    let _e254 = g_7;
    let _e256 = f2_;
    let _e258 = (*f_8);
    let _e262 = g2_;
    let _e264 = g_7;
    let _e268 = f2_;
    let _e269 = (*f_8);
    return (vec4<f32>((_e253 * _e254), (4f - ((3f * _e256) * (2f - _e258))), (4f - ((3f * _e262) * (2f - _e264))), (_e268 * _e269)) / vec4(6f));
}

fn blendWide_u0028_vi2_u003b_vi2_u003b_vf3_u003b_vf3_u003b_f1_u003b_vf4_u003b(texel_6: ptr<function, vec2<i32>>, size_8: ptr<function, vec2<i32>>, eye_11: ptr<function, vec3<f32>>, ray_18: ptr<function, vec3<f32>>, limit_7: ptr<function, f32>, fog_2: ptr<function, vec4<f32>>) -> bool {
    var last_2: vec2<i32>;
    var first_6: vec2<i32>;
    var f_9: vec2<f32>;
    var across_3: vec4<f32>;
    var param_261: f32;
    var down: vec4<f32>;
    var param_262: f32;
    var sum_4: vec4<f32>;
    var total_1: f32;
    var mean_1: f32;
    var near_2: f32;
    var far_3: f32;
    var i_9: i32;
    var ends: array<f32, 16>;
    var param_263: vec2<i32>;
    var param_264: vec2<i32>;
    var density_5: f32;
    var param_265: vec3<f32>;
    var param_266: vec3<f32>;
    var param_267: f32;
    var param_268: f32;
    var whole_1: bool;
    var i_10: i32;
    var weight: f32;
    var marchedFog: vec4<f32>;
    var phi_6576_: bool;
    var phi_6629_: bool;

    let _e272 = (*size_8);
    last_2 = ((_e272 - vec2(1i)) >> vec2<u32>(vec2(1i)));
    let _e278 = (*texel_6);
    first_6 = (((_e278 - vec2(1i)) >> vec2<u32>(vec2(1i))) - vec2(1i));
    let _e286 = (*texel_6);
    f_9 = (vec2(0.75f) - (vec2<f32>((_e286 & vec2(1i))) * 0.5f));
    let _e294 = f_9[0u];
    param_261 = _e294;
    let _e295 = spline_u0028_f1_u003b((&param_261));
    across_3 = _e295;
    let _e297 = f_9[1u];
    param_262 = _e297;
    let _e298 = spline_u0028_f1_u003b((&param_262));
    down = _e298;
    sum_4 = vec4<f32>(0f, 0f, 0f, 0f);
    total_1 = 0f;
    mean_1 = 0f;
    let _e299 = (*limit_7);
    near_2 = _e299;
    let _e300 = (*limit_7);
    far_3 = _e300;
    i_9 = 0i;
    loop {
        let _e301 = i_9;
        if (_e301 < 16i) {
            let _e303 = i_9;
            let _e304 = first_6;
            let _e305 = i_9;
            let _e307 = i_9;
            let _e312 = last_2;
            param_263 = clamp((_e304 + vec2<i32>((_e305 & 3i), (_e307 >> u32(2i)))), vec2<i32>(0i, 0i), _e312);
            let _e314 = (*size_8);
            param_264 = _e314;
            let _e315 = marchedRay_u0028_vi2_u003b_vi2_u003b((&param_263), (&param_264));
            ends[_e303] = _e315.w;
            let _e318 = near_2;
            let _e319 = i_9;
            let _e321 = ends[_e319];
            near_2 = min(_e318, _e321);
            let _e323 = far_3;
            let _e324 = i_9;
            let _e326 = ends[_e324];
            far_3 = max(_e323, _e326);
            let _e328 = i_9;
            let _e331 = across_3[(_e328 & 3i)];
            let _e332 = i_9;
            let _e336 = down[(_e332 >> u32(2i))];
            let _e338 = i_9;
            let _e340 = ends[_e338];
            let _e342 = mean_1;
            mean_1 = (_e342 + ((_e331 * _e336) * _e340));
            continue;
        } else {
            break;
        }
        continuing {
            let _e344 = i_9;
            i_9 = (_e344 + 1i);
        }
    }
    let _e346 = (*eye_11);
    param_265 = _e346;
    let _e347 = (*ray_18);
    param_266 = _e347;
    let _e348 = near_2;
    param_267 = _e348;
    let _e349 = far_3;
    param_268 = _e349;
    let _e350 = densest_u0028_vf3_u003b_vf3_u003b_f1_u003b_f1_u003b((&param_265), (&param_266), (&param_267), (&param_268));
    density_5 = _e350;
    let _e351 = far_3;
    let _e352 = near_2;
    let _e354 = density_5;
    let _e356 = (((_e351 - _e352) * _e354) < 0.25f);
    phi_6576_ = _e356;
    if _e356 {
        let _e357 = mean_1;
        let _e358 = (*limit_7);
        let _e361 = density_5;
        phi_6576_ = ((abs((_e357 - _e358)) * _e361) < 0.02f);
    }
    let _e365 = phi_6576_;
    whole_1 = _e365;
    i_10 = 0i;
    loop {
        let _e366 = i_10;
        if (_e366 < 16i) {
            let _e368 = i_10;
            let _e371 = across_3[(_e368 & 3i)];
            let _e372 = i_10;
            let _e376 = down[(_e372 >> u32(2i))];
            weight = (_e371 * _e376);
            let _e378 = first_6;
            let _e379 = i_10;
            let _e381 = i_10;
            let _e386 = last_2;
            let _e388 = textureLoad(marchedTexture, clamp((_e378 + vec2<i32>((_e379 & 3i), (_e381 >> u32(2i)))), vec2<i32>(0i, 0i), _e386), 0i);
            marchedFog = _e388;
            let _e389 = whole_1;
            let _e390 = !(_e389);
            phi_6629_ = _e390;
            if _e390 {
                let _e391 = i_10;
                let _e393 = ends[_e391];
                let _e394 = (*limit_7);
                let _e397 = density_5;
                let _e400 = marchedFog[3u];
                phi_6629_ = (((abs((_e393 - _e394)) * _e397) * _e400) > 0.035f);
            }
            let _e404 = phi_6629_;
            if _e404 {
                continue;
            }
            let _e405 = weight;
            let _e406 = marchedFog;
            let _e408 = sum_4;
            sum_4 = (_e408 + (_e406 * _e405));
            let _e410 = weight;
            let _e411 = total_1;
            total_1 = (_e411 + _e410);
            continue;
        } else {
            break;
        }
        continuing {
            let _e413 = i_10;
            i_10 = (_e413 + 1i);
        }
    }
    let _e415 = sum_4;
    let _e416 = total_1;
    (*fog_2) = (_e415 / vec4(max(_e416, 0.00001f)));
    let _e420 = total_1;
    return (_e420 > 0.15f);
}

fn blendMarched_u0028_vi2_u003b_vi2_u003b_vf3_u003b_vf3_u003b_f1_u003b_vf4_u003b(texel_7: ptr<function, vec2<i32>>, size_9: ptr<function, vec2<i32>>, eye_12: ptr<function, vec3<f32>>, ray_19: ptr<function, vec3<f32>>, limit_8: ptr<function, f32>, fog_3: ptr<function, vec4<f32>>) -> bool {
    var param_269: vec2<i32>;
    var param_270: vec2<i32>;
    var param_271: vec3<f32>;
    var param_272: vec3<f32>;
    var param_273: f32;
    var param_274: vec4<f32>;
    var last_3: vec2<i32>;
    var first_7: vec2<i32>;
    var f_10: vec2<f32>;
    var weights: vec4<f32>;
    var across_4: vec2<i32>;
    var right: vec2<i32>;
    var below_2: vec2<i32>;
    var a_14: vec4<f32>;
    var param_275: vec2<i32>;
    var param_276: vec2<i32>;
    var b_9: vec4<f32>;
    var param_277: vec2<i32>;
    var param_278: vec2<i32>;
    var c_9: vec4<f32>;
    var param_279: vec2<i32>;
    var param_280: vec2<i32>;
    var d_4: vec4<f32>;
    var param_281: vec2<i32>;
    var param_282: vec2<i32>;
    var ends_1: vec4<f32>;
    var near_3: f32;
    var far_4: f32;
    var density_6: f32;
    var param_283: vec3<f32>;
    var param_284: vec3<f32>;
    var param_285: f32;
    var param_286: f32;
    var param_287: vec3<f32>;
    var param_288: vec3<f32>;
    var param_289: f32;
    var param_290: vec4<f32>;
    var param_291: vec3<f32>;
    var param_292: vec3<f32>;
    var param_293: f32;
    var param_294: vec4<f32>;
    var param_295: vec3<f32>;
    var param_296: vec3<f32>;
    var param_297: f32;
    var param_298: vec4<f32>;
    var param_299: vec3<f32>;
    var param_300: vec3<f32>;
    var param_301: f32;
    var param_302: vec4<f32>;
    var sum_5: f32;
    var phi_6671_: bool;
    var phi_6831_: bool;

    let _e300 = unnamed_1.fogData[5i][3u];
    let _e301 = (_e300 <= 0f);
    phi_6671_ = _e301;
    if _e301 {
        let _e302 = (*texel_7);
        param_269 = _e302;
        let _e303 = (*size_9);
        param_270 = _e303;
        let _e304 = (*eye_12);
        param_271 = _e304;
        let _e305 = (*ray_19);
        param_272 = _e305;
        let _e306 = (*limit_8);
        param_273 = _e306;
        let _e307 = blendWide_u0028_vi2_u003b_vi2_u003b_vf3_u003b_vf3_u003b_f1_u003b_vf4_u003b((&param_269), (&param_270), (&param_271), (&param_272), (&param_273), (&param_274));
        let _e308 = param_274;
        (*fog_3) = _e308;
        phi_6671_ = _e307;
    }
    let _e310 = phi_6671_;
    if _e310 {
        return true;
    }
    let _e311 = (*size_9);
    last_3 = ((_e311 - vec2(1i)) >> vec2<u32>(vec2(1i)));
    let _e317 = (*texel_7);
    first_7 = ((_e317 - vec2(1i)) >> vec2<u32>(vec2(1i)));
    let _e323 = (*texel_7);
    f_10 = (vec2(0.75f) - (vec2<f32>((_e323 & vec2(1i))) * 0.5f));
    let _e331 = f_10[0u];
    let _e334 = f_10[1u];
    let _e338 = f_10[0u];
    let _e340 = f_10[1u];
    let _e344 = f_10[0u];
    let _e347 = f_10[1u];
    let _e350 = f_10[0u];
    let _e352 = f_10[1u];
    weights = vec4<f32>(((1f - _e331) * (1f - _e334)), (_e338 * (1f - _e340)), ((1f - _e344) * _e347), (_e350 * _e352));
    let _e355 = first_7;
    let _e358 = last_3;
    across_4 = min((_e355 + vec2(1i)), _e358);
    let _e360 = first_7;
    first_7 = max(_e360, vec2<i32>(0i, 0i));
    let _e363 = across_4[0u];
    let _e365 = first_7[1u];
    right = vec2<i32>(_e363, _e365);
    let _e368 = first_7[0u];
    let _e370 = across_4[1u];
    below_2 = vec2<i32>(_e368, _e370);
    let _e372 = first_7;
    param_275 = _e372;
    let _e373 = (*size_9);
    param_276 = _e373;
    let _e374 = marchedRay_u0028_vi2_u003b_vi2_u003b((&param_275), (&param_276));
    a_14 = _e374;
    let _e375 = right;
    param_277 = _e375;
    let _e376 = (*size_9);
    param_278 = _e376;
    let _e377 = marchedRay_u0028_vi2_u003b_vi2_u003b((&param_277), (&param_278));
    b_9 = _e377;
    let _e378 = below_2;
    param_279 = _e378;
    let _e379 = (*size_9);
    param_280 = _e379;
    let _e380 = marchedRay_u0028_vi2_u003b_vi2_u003b((&param_279), (&param_280));
    c_9 = _e380;
    let _e381 = across_4;
    param_281 = _e381;
    let _e382 = (*size_9);
    param_282 = _e382;
    let _e383 = marchedRay_u0028_vi2_u003b_vi2_u003b((&param_281), (&param_282));
    d_4 = _e383;
    let _e385 = a_14[3u];
    let _e387 = b_9[3u];
    let _e389 = c_9[3u];
    let _e391 = d_4[3u];
    ends_1 = vec4<f32>(_e385, _e387, _e389, _e391);
    let _e393 = (*limit_8);
    let _e395 = ends_1[0u];
    let _e397 = ends_1[1u];
    let _e400 = ends_1[2u];
    let _e402 = ends_1[3u];
    near_3 = min(_e393, min(min(_e395, _e397), min(_e400, _e402)));
    let _e406 = (*limit_8);
    let _e408 = ends_1[0u];
    let _e410 = ends_1[1u];
    let _e413 = ends_1[2u];
    let _e415 = ends_1[3u];
    far_4 = max(_e406, max(max(_e408, _e410), max(_e413, _e415)));
    let _e419 = (*eye_12);
    param_283 = _e419;
    let _e420 = (*ray_19);
    param_284 = _e420;
    let _e421 = near_3;
    param_285 = _e421;
    let _e422 = far_4;
    param_286 = _e422;
    let _e423 = densest_u0028_vf3_u003b_vf3_u003b_f1_u003b_f1_u003b((&param_283), (&param_284), (&param_285), (&param_286));
    density_6 = _e423;
    let _e424 = far_4;
    let _e425 = near_3;
    let _e427 = density_6;
    let _e429 = (((_e424 - _e425) * _e427) > 0.25f);
    phi_6831_ = _e429;
    if !(_e429) {
        let _e431 = weights;
        let _e432 = ends_1;
        let _e434 = (*limit_8);
        let _e437 = density_6;
        phi_6831_ = ((abs((dot(_e431, _e432) - _e434)) * _e437) > 0.02f);
    }
    let _e441 = phi_6831_;
    if _e441 {
        let _e442 = ends_1;
        let _e443 = (*limit_8);
        let _e447 = density_6;
        let _e451 = weights;
        weights = (_e451 * select(vec4<f32>(0f, 0f, 0f, 0f), vec4<f32>(1f, 1f, 1f, 1f), ((abs((_e442 - vec4(_e443))) * _e447) <= vec4<f32>(0.02f, 0.02f, 0.02f, 0.02f))));
    }
    let _e456 = unnamed_1.fogData[5i][3u];
    if (_e456 > 0f) {
        let _e458 = (*eye_12);
        param_287 = _e458;
        let _e459 = (*ray_19);
        param_288 = _e459;
        let _e460 = (*limit_8);
        param_289 = _e460;
        let _e461 = a_14;
        param_290 = _e461;
        let _e462 = sameBoxes_u0028_vf3_u003b_vf3_u003b_f1_u003b_vf4_u003b((&param_287), (&param_288), (&param_289), (&param_290));
        let _e464 = (*eye_12);
        param_291 = _e464;
        let _e465 = (*ray_19);
        param_292 = _e465;
        let _e466 = (*limit_8);
        param_293 = _e466;
        let _e467 = b_9;
        param_294 = _e467;
        let _e468 = sameBoxes_u0028_vf3_u003b_vf3_u003b_f1_u003b_vf4_u003b((&param_291), (&param_292), (&param_293), (&param_294));
        let _e470 = (*eye_12);
        param_295 = _e470;
        let _e471 = (*ray_19);
        param_296 = _e471;
        let _e472 = (*limit_8);
        param_297 = _e472;
        let _e473 = c_9;
        param_298 = _e473;
        let _e474 = sameBoxes_u0028_vf3_u003b_vf3_u003b_f1_u003b_vf4_u003b((&param_295), (&param_296), (&param_297), (&param_298));
        let _e476 = (*eye_12);
        param_299 = _e476;
        let _e477 = (*ray_19);
        param_300 = _e477;
        let _e478 = (*limit_8);
        param_301 = _e478;
        let _e479 = d_4;
        param_302 = _e479;
        let _e480 = sameBoxes_u0028_vf3_u003b_vf3_u003b_f1_u003b_vf4_u003b((&param_299), (&param_300), (&param_301), (&param_302));
        let _e483 = weights;
        weights = (_e483 * vec4<f32>(select(0f, 1f, _e462), select(0f, 1f, _e468), select(0f, 1f, _e474), select(0f, 1f, _e480)));
    }
    let _e485 = weights;
    sum_5 = dot(_e485, vec4<f32>(1f, 1f, 1f, 1f));
    let _e487 = sum_5;
    if (_e487 <= 0f) {
        return false;
    }
    let _e490 = weights[0u];
    let _e491 = first_7;
    let _e492 = textureLoad(marchedTexture, _e491, 0i);
    let _e495 = weights[1u];
    let _e496 = right;
    let _e497 = textureLoad(marchedTexture, _e496, 0i);
    let _e501 = weights[2u];
    let _e502 = below_2;
    let _e503 = textureLoad(marchedTexture, _e502, 0i);
    let _e507 = weights[3u];
    let _e508 = across_4;
    let _e509 = textureLoad(marchedTexture, _e508, 0i);
    let _e512 = sum_5;
    (*fog_3) = (((((_e492 * _e490) + (_e497 * _e495)) + (_e503 * _e501)) + (_e509 * _e507)) / vec4(_e512));
    return true;
}

fn dither_u0028_vf2_u003b(p_23: ptr<function, vec2<f32>>) -> f32 {
    let _e242 = (*p_23);
    return fract((52.982918f * fract(dot(_e242, vec2<f32>(0.06711056f, 0.00583715f)))));
}

fn unitOr_u0028_vf3_u003b_vf3_u003b(v_8: ptr<function, vec3<f32>>, fallback: ptr<function, vec3<f32>>) -> vec3<f32> {
    var length2_: f32;
    var local_63: vec3<f32>;

    let _e245 = (*v_8);
    let _e246 = (*v_8);
    length2_ = dot(_e245, _e246);
    let _e248 = length2_;
    if (_e248 > 0.00000000000000000001f) {
        let _e250 = (*v_8);
        let _e251 = length2_;
        local_63 = (_e250 * inverseSqrt(_e251));
    } else {
        let _e254 = (*fallback);
        local_63 = _e254;
    }
    let _e255 = local_63;
    return _e255;
}

fn main_1() {
    var size_10: vec2<i32>;
    var texel_8: vec2<i32>;
    var local_64: vec2<i32>;
    var position_2: vec2<f32>;
    var local_65: vec2<f32>;
    var ndc_1: vec2<f32>;
    var param_303: vec2<f32>;
    var param_304: vec2<i32>;
    var d_5: f32;
    var sky_1: bool;
    var hit_1: vec4<f32>;
    var eye_13: vec3<f32>;
    var l_5: vec3<f32>;
    var param_305: vec3<f32>;
    var param_306: vec3<f32>;
    var sunScale: f32;
    var local_66: f32;
    var path_1: vec3<f32>;
    var dist_2: f32;
    var ray_20: vec3<f32>;
    var time_4: f32;
    var limit_9: f32;
    var steps_2: i32;
    var rows_1: vec2<f32>;
    var local_67: i32;
    var offset_4: f32;
    var param_307: vec2<f32>;
    var grid_2: vec4<f32>;
    var tile_5: vec2<i32>;
    var clouds_3: bool;
    var blended: vec4<f32>;
    var param_308: vec2<i32>;
    var param_309: vec2<i32>;
    var param_310: vec3<f32>;
    var param_311: vec3<f32>;
    var param_312: f32;
    var param_313: vec4<f32>;
    var scattered_2: vec3<f32>;
    var transmittance_1: f32;
    var param_314: vec3<f32>;
    var param_315: vec3<f32>;
    var param_316: vec3<f32>;
    var param_317: f32;
    var param_318: i32;
    var param_319: f32;
    var param_320: vec2<i32>;
    var param_321: vec3<f32>;
    var param_322: f32;
    var clearing_1: f32;
    var smoke_1: vec4<f32>;
    var air: vec4<f32>;
    var smokeAt: f32;
    var layered: vec4<f32>;
    var weight_1: f32;
    var param_323: vec3<f32>;
    var param_324: vec3<f32>;
    var param_325: vec3<f32>;
    var param_326: f32;
    var param_327: i32;
    var param_328: f32;
    var param_329: vec2<i32>;
    var param_330: vec3<f32>;
    var param_331: f32;
    var layer_5: bool;
    var span_6: vec2<f32>;
    var param_332: vec3<f32>;
    var param_333: vec3<f32>;
    var cloud: vec4<f32>;
    var param_334: vec2<f32>;
    var param_335: vec3<f32>;
    var param_336: vec3<f32>;
    var param_337: vec2<f32>;
    var param_338: f32;
    var glow_3: vec3<f32>;
    var pixelAngle_1: f32;
    var flakes: vec4<f32>;
    var param_339: vec3<f32>;
    var param_340: vec3<f32>;
    var param_341: f32;
    var param_342: f32;
    var param_343: vec3<f32>;
    var param_344: vec2<i32>;
    var param_345: bool;
    var param_346: f32;
    var param_347: f32;
    var param_348: f32;
    var param_349: vec3<f32>;
    var radiance_1: vec3<f32>;
    var nearer: vec3<f32>;
    var open_2: f32;
    var coverage_1: f32;
    var display: vec3<f32>;
    var param_350: vec3<f32>;
    var param_351: f32;
    var param_352: vec3<f32>;
    var param_353: f32;
    var added: vec3<f32>;
    var param_354: vec3<f32>;
    var veil: f32;
    var phi_7220_: bool;
    var phi_7305_: bool;
    var phi_7326_: bool;
    var phi_7412_: bool;
    var phi_7528_: bool;
    var phi_7529_: bool;

    let _e340 = textureDimensions(sceneDepthTexture, 0i);
    size_10 = vec2<i32>(_e340);
    let _e345 = unnamed_1.fogData[52i][3u];
    if (i32(_e345) == 1i) {
        let _e348 = gl_FragCoord_1;
        local_64 = (vec2(2i) * vec2<i32>(_e348.xy));
    } else {
        let _e353 = gl_FragCoord_1;
        local_64 = vec2<i32>(_e353.xy);
    }
    let _e356 = local_64;
    let _e357 = size_10;
    texel_8 = min(_e356, (_e357 - vec2(1i)));
    let _e364 = unnamed_1.fogData[52i][3u];
    if (i32(_e364) == 1i) {
        let _e367 = texel_8;
        local_65 = (vec2<f32>(_e367) + vec2(1f));
    } else {
        let _e371 = gl_FragCoord_1;
        local_65 = _e371.xy;
    }
    let _e373 = local_65;
    position_2 = _e373;
    let _e374 = position_2;
    param_303 = _e374;
    let _e375 = size_10;
    param_304 = _e375;
    let _e376 = ndcAt_u0028_vf2_u003b_vi2_u003b((&param_303), (&param_304));
    ndc_1 = _e376;
    let _e377 = texel_8;
    let _e378 = textureLoad(sceneDepthTexture, _e377, 0i);
    d_5 = _e378.x;
    let _e380 = d_5;
    sky_1 = (_e380 <= 0f);
    let _e384 = unnamed_1.fogMatrices[0i];
    let _e385 = ndc_1;
    let _e386 = d_5;
    hit_1 = (_e384 * vec4<f32>(_e385.x, _e385.y, _e386, 1f));
    let _e393 = unnamed_1.fogData[0i];
    eye_13 = _e393.xyz;
    let _e397 = unnamed_1.fogData[1i];
    param_305 = _e397.xyz;
    param_306 = vec3<f32>(0f, 0f, 0f);
    let _e399 = unitOr_u0028_vf3_u003b_vf3_u003b((&param_305), (&param_306));
    l_5 = _e399;
    let _e400 = l_5;
    let _e401 = l_5;
    if (dot(_e400, _e401) > 0f) {
        let _e407 = unnamed_1.fogData[4i][0u];
        local_66 = _e407;
    } else {
        local_66 = 0f;
    }
    let _e408 = local_66;
    sunScale = _e408;
    let _e409 = hit_1;
    let _e412 = hit_1[3u];
    let _e415 = eye_13;
    path_1 = ((_e409.xyz / vec3(_e412)) - _e415);
    let _e417 = path_1;
    dist_2 = length(_e417);
    let _e419 = dist_2;
    let _e421 = !((_e419 > 0.00001f));
    phi_7220_ = _e421;
    if !(_e421) {
        let _e423 = dist_2;
        phi_7220_ = !((_e423 < 1000000000000000000000000000000f));
    }
    let _e427 = phi_7220_;
    if _e427 {
        pixel = vec4<f32>(0f, 0f, 0f, 1f);
        return;
    }
    let _e428 = path_1;
    let _e429 = dist_2;
    ray_20 = (_e428 / vec3(_e429));
    let _e435 = unnamed_1.fogData[0i][3u];
    time_4 = _e435;
    let _e436 = dist_2;
    let _e440 = unnamed_1.fogData[3i][3u];
    limit_9 = min(_e436, _e440);
    let _e445 = unnamed_1.fogData[4i][2u];
    steps_2 = max(i32(_e445), 1i);
    let _e448 = gl_FragCoord_1;
    rows_1 = _e448.xy;
    let _e453 = unnamed_1.fogData[52i][3u];
    if (i32(_e453) == 1i) {
        let _e457 = size_10[1u];
        local_67 = ((_e457 + 1i) / 2i);
    } else {
        let _e461 = size_10[1u];
        local_67 = _e461;
    }
    let _e462 = local_67;
    let _e465 = rows_1[1u];
    rows_1[1u] = (f32(_e462) - _e465);
    let _e468 = rows_1;
    param_307 = _e468;
    let _e469 = dither_u0028_vf2_u003b((&param_307));
    let _e473 = unnamed_1.fogData[52i][3u];
    offset_4 = fract((_e469 + fract(_e473)));
    let _e479 = unnamed.localLights[1i];
    grid_2 = _e479;
    let _e480 = ndc_1;
    let _e484 = grid_2;
    let _e488 = grid_2;
    tile_5 = vec2<i32>(clamp(floor((((_e480 * 0.5f) + vec2(0.5f)) * _e484.xy)), vec2<f32>(0f, 0f), max((_e488.xy - vec2(1f)), vec2<f32>(0f, 0f))));
    let _e498 = unnamed_1.fogData[6i][1u];
    let _e499 = (_e498 > 0f);
    phi_7305_ = _e499;
    if _e499 {
        let _e503 = unnamed_1.fogData[7i][3u];
        phi_7305_ = (_e503 > 0f);
    }
    let _e506 = phi_7305_;
    clouds_3 = _e506;
    blended = vec4<f32>(0f, 0f, 0f, 0f);
    let _e510 = unnamed_1.fogData[52i][3u];
    let _e512 = (i32(_e510) == 2i);
    phi_7326_ = _e512;
    if _e512 {
        let _e513 = texel_8;
        param_308 = _e513;
        let _e514 = size_10;
        param_309 = _e514;
        let _e515 = eye_13;
        param_310 = _e515;
        let _e516 = ray_20;
        param_311 = _e516;
        let _e517 = limit_9;
        param_312 = _e517;
        let _e518 = blendMarched_u0028_vi2_u003b_vi2_u003b_vf3_u003b_vf3_u003b_f1_u003b_vf4_u003b((&param_308), (&param_309), (&param_310), (&param_311), (&param_312), (&param_313));
        let _e519 = param_313;
        blended = _e519;
        phi_7326_ = _e518;
    }
    let _e521 = phi_7326_;
    if _e521 {
        let _e522 = blended;
        scattered_2 = _e522.xyz;
        let _e525 = blended[3u];
        transmittance_1 = _e525;
    } else {
        let _e526 = eye_13;
        param_314 = _e526;
        let _e527 = ray_20;
        param_315 = _e527;
        let _e528 = l_5;
        param_316 = _e528;
        let _e529 = limit_9;
        param_317 = _e529;
        let _e530 = steps_2;
        param_318 = _e530;
        let _e531 = offset_4;
        param_319 = _e531;
        let _e532 = tile_5;
        param_320 = _e532;
        march_u0028_vf3_u003b_vf3_u003b_vf3_u003b_f1_u003b_i1_u003b_f1_u003b_vi2_u003b_vf3_u003b_f1_u003b((&param_314), (&param_315), (&param_316), (&param_317), (&param_318), (&param_319), (&param_320), (&param_321), (&param_322));
        let _e533 = param_321;
        scattered_2 = _e533;
        let _e534 = param_322;
        transmittance_1 = _e534;
    }
    let _e538 = unnamed_1.fogData[52i][3u];
    if (i32(_e538) == 1i) {
        let _e541 = scattered_2;
        let _e544 = clamp(_e541, vec3(0f), vec3(65504f));
        let _e545 = transmittance_1;
        pixel = vec4<f32>(_e544.x, _e544.y, _e544.z, _e545);
        return;
    }
    let _e550 = transmittance_1;
    clearing_1 = _e550;
    smoke_1 = vec4<f32>(0f, 0f, 0f, 0f);
    air = vec4<f32>(0f, 0f, 0f, 1f);
    let _e551 = dist_2;
    smokeAt = _e551;
    let _e555 = unnamed_1.fogData[48i][3u];
    if (i32(_e555) > 0i) {
        let _e558 = texel_8;
        let _e559 = textureLoad(resolvedSmokeTexture, _e558, 0i);
        smoke_1 = _e559;
        let _e561 = smoke_1[3u];
        smoke_1[3u] = clamp(_e561, 0f, 1f);
        let _e564 = scattered_2;
        let _e565 = transmittance_1;
        air = vec4<f32>(_e564.x, _e564.y, _e564.z, _e565);
        let _e571 = smoke_1[3u];
        let _e572 = (_e571 > 0f);
        phi_7412_ = _e572;
        if !(_e572) {
            let _e574 = smoke_1;
            phi_7412_ = any((_e574.xyz > vec3<f32>(0f, 0f, 0f)));
        }
        let _e579 = phi_7412_;
        if _e579 {
            let _e580 = texel_8;
            let _e581 = textureLoad(accumulationLayerTexture, _e580, 0i);
            layered = _e581;
            let _e585 = unnamed_1.fogData[48i][3u];
            let _e590 = layered[((i32(_e585) - 1i) / 4i)];
            weight_1 = _e590;
            let _e591 = weight_1;
            if (_e591 > 0.0001f) {
                let _e596 = unnamed_1.fogData[48i][3u];
                let _e601 = layered[((i32(_e596) - 1i) & 3i)];
                let _e602 = weight_1;
                let _e604 = dist_2;
                smokeAt = clamp((_e601 / _e602), 0.001f, _e604);
            }
            let _e606 = smokeAt;
            let _e607 = limit_9;
            if (_e606 < _e607) {
                let _e609 = steps_2;
                let _e612 = eye_13;
                param_323 = _e612;
                let _e613 = ray_20;
                param_324 = _e613;
                let _e614 = l_5;
                param_325 = _e614;
                let _e615 = smokeAt;
                param_326 = _e615;
                param_327 = clamp((_e609 / 3i), 1i, 16i);
                let _e616 = offset_4;
                param_328 = _e616;
                let _e617 = tile_5;
                param_329 = _e617;
                march_u0028_vf3_u003b_vf3_u003b_vf3_u003b_f1_u003b_i1_u003b_f1_u003b_vi2_u003b_vf3_u003b_f1_u003b((&param_323), (&param_324), (&param_325), (&param_326), (&param_327), (&param_328), (&param_329), (&param_330), (&param_331));
                let _e618 = param_330;
                air[0u] = _e618.x;
                air[1u] = _e618.y;
                air[2u] = _e618.z;
                let _e625 = param_331;
                air[3u] = _e625;
            }
        }
    }
    let _e630 = unnamed_1.fogData[6i][1u];
    layer_5 = (_e630 > 0f);
    if NO_CLOUD_SHADOWS {
        layer_5 = false;
    }
    let _e632 = layer_5;
    if _e632 {
        let _e633 = eye_13;
        param_332 = _e633;
        let _e634 = ray_20;
        param_333 = _e634;
        let _e635 = cloudSpan_u0028_vf3_u003b_vf3_u003b((&param_332), (&param_333));
        span_6 = _e635;
        let _e636 = sky_1;
        if !(_e636) {
            let _e639 = span_6[1u];
            let _e640 = dist_2;
            span_6[1u] = min(_e639, _e640);
        }
        let _e644 = span_6[1u];
        let _e646 = span_6[0u];
        if (_e644 > _e646) {
            cloud = vec4<f32>(0f, 0f, 0f, -1f);
            let _e651 = unnamed_1.fogData[49i][3u];
            let _e652 = (_e651 > 0.5f);
            phi_7529_ = _e652;
            if _e652 {
                let _e653 = sky_1;
                phi_7528_ = _e653;
                if !(_e653) {
                    let _e655 = dist_2;
                    let _e657 = span_6[1u];
                    phi_7528_ = (_e655 > _e657);
                }
                let _e660 = phi_7528_;
                phi_7529_ = _e660;
            }
            let _e662 = phi_7529_;
            if _e662 {
                let _e663 = gl_FragCoord_1;
                let _e665 = size_10;
                param_334 = (_e663.xy / vec2<f32>(_e665));
                let _e668 = cloudPicture_u0028_vf2_u003b((&param_334));
                cloud = _e668;
            }
            let _e670 = cloud[3u];
            if (_e670 < 0f) {
                let _e672 = eye_13;
                param_335 = _e672;
                let _e673 = ray_20;
                param_336 = _e673;
                let _e674 = span_6;
                param_337 = _e674;
                let _e675 = offset_4;
                param_338 = _e675;
                let _e676 = marchClouds_u0028_vf3_u003b_vf3_u003b_vf2_u003b_f1_u003b((&param_335), (&param_336), (&param_337), (&param_338));
                cloud = _e676;
            }
            let _e677 = transmittance_1;
            let _e678 = cloud;
            let _e681 = scattered_2;
            scattered_2 = (_e681 + (_e678.xyz * _e677));
            let _e684 = cloud[3u];
            let _e685 = transmittance_1;
            transmittance_1 = (_e685 * _e684);
            let _e687 = smokeAt;
            let _e689 = span_6[1u];
            if (_e687 > _e689) {
                let _e691 = air;
                let _e694 = air[3u];
                let _e695 = cloud;
                let _e698 = (_e691.xyz + (_e695.xyz * _e694));
                let _e700 = air[3u];
                let _e702 = cloud[3u];
                air = vec4<f32>(_e698.x, _e698.y, _e698.z, (_e700 * _e702));
            }
        }
    }
    glow_3 = vec3<f32>(0f, 0f, 0f);
    let _e711 = unnamed.weatherData[21i][0u];
    let _e715 = unnamed.weatherData[21i][1u];
    if ((_e711 + _e715) > 0f) {
        let _e721 = unnamed_1.fogMatrices[0i][0];
        let _e726 = size_10[0u];
        let _e729 = hit_1[3u];
        let _e731 = dist_2;
        pixelAngle_1 = ((2f * length(_e721.xyz)) / (f32(_e726) * max((abs(_e729) * _e731), 0.00000000000000000001f)));
        let _e736 = eye_13;
        param_339 = _e736;
        let _e737 = ray_20;
        param_340 = _e737;
        let _e738 = dist_2;
        param_341 = _e738;
        let _e739 = time_4;
        param_342 = _e739;
        let _e740 = l_5;
        param_343 = _e740;
        let _e741 = tile_5;
        param_344 = _e741;
        let _e742 = clouds_3;
        param_345 = _e742;
        let _e743 = clearing_1;
        param_346 = _e743;
        let _e744 = limit_9;
        param_347 = _e744;
        let _e745 = pixelAngle_1;
        param_348 = _e745;
        let _e746 = precipitation_u0028_vf3_u003b_vf3_u003b_f1_u003b_f1_u003b_vf3_u003b_vi2_u003b_b1_u003b_f1_u003b_f1_u003b_f1_u003b_vf3_u003b((&param_339), (&param_340), (&param_341), (&param_342), (&param_343), (&param_344), (&param_345), (&param_346), (&param_347), (&param_348), (&param_349));
        let _e747 = param_349;
        glow_3 = _e747;
        flakes = _e746;
        let _e748 = scattered_2;
        let _e750 = flakes[3u];
        let _e753 = flakes;
        scattered_2 = ((_e748 * (1f - _e750)) + _e753.xyz);
        let _e757 = flakes[3u];
        let _e759 = transmittance_1;
        transmittance_1 = (_e759 * (1f - _e757));
        let _e761 = air;
        let _e764 = flakes[3u];
        let _e767 = flakes;
        let _e769 = ((_e761.xyz * (1f - _e764)) + _e767.xyz);
        let _e771 = air[3u];
        let _e773 = flakes[3u];
        air = vec4<f32>(_e769.x, _e769.y, _e769.z, (_e771 * (1f - _e773)));
        let _e783 = unnamed_1.fogData[1i][3u];
        let _e784 = glow_3;
        glow_3 = (_e784 * _e783);
    }
    let _e786 = scattered_2;
    let _e790 = unnamed_1.fogData[1i][3u];
    radiance_1 = (_e786 * _e790);
    let _e792 = air;
    let _e797 = unnamed_1.fogData[1i][3u];
    nearer = (_e792.xyz * _e797);
    let _e800 = smoke_1[3u];
    open_2 = (1f - _e800);
    let _e805 = unnamed_1.fogData[4i][3u];
    if (_e805 > 0.5f) {
        let _e807 = radiance_1;
        let _e808 = open_2;
        let _e810 = nearer;
        let _e812 = smoke_1[3u];
        let _e815 = smoke_1;
        let _e818 = air[3u];
        let _e821 = glow_3;
        let _e825 = clamp(((((_e807 * _e808) + (_e810 * _e812)) + (_e815.xyz * _e818)) + _e821), vec3(0f), vec3(65504f));
        let _e826 = transmittance_1;
        let _e827 = open_2;
        pixel = vec4<f32>(_e825.x, _e825.y, _e825.z, (_e826 * _e827));
        return;
    }
    let _e833 = transmittance_1;
    coverage_1 = (1f - _e833);
    let _e835 = radiance_1;
    param_350 = _e835;
    let _e836 = coverage_1;
    param_351 = _e836;
    let _e837 = fogDisplay_u0028_vf3_u003b_f1_u003b((&param_350), (&param_351));
    display = _e837;
    let _e838 = display;
    let _e839 = offset_4;
    let _e842 = coverage_1;
    display = max((_e838 + vec3((((_e839 - 0.5f) / 255f) * _e842))), vec3(0f));
    let _e851 = unnamed_1.fogData[48i][3u];
    if (i32(_e851) > 0i) {
        let _e854 = display;
        let _e855 = open_2;
        let _e858 = air[3u];
        let _e860 = nearer;
        param_352 = _e860;
        param_353 = (1f - _e858);
        let _e861 = fogDisplay_u0028_vf3_u003b_f1_u003b((&param_352), (&param_353));
        let _e863 = smoke_1[3u];
        let _e866 = smoke_1;
        let _e869 = air[3u];
        display = (((_e854 * _e855) + (_e861 * _e863)) + (_e866.xyz * _e869));
    }
    let _e872 = glow_3;
    param_354 = _e872;
    let _e873 = linearToSrgb_u0028_vf3_u003b((&param_354));
    added = (_e873 * 0.5f);
    let _e876 = added[0u];
    let _e878 = added[1u];
    let _e880 = added[2u];
    veil = min(_e876, min(_e878, _e880));
    let _e883 = display;
    let _e884 = veil;
    let _e887 = added;
    let _e888 = ((_e883 * (1f - _e884)) + _e887);
    let _e889 = transmittance_1;
    let _e890 = open_2;
    let _e892 = veil;
    pixel = vec4<f32>(_e888.x, _e888.y, _e888.z, ((_e889 * _e890) * (1f - _e892)));
    return;
}

@fragment
fn main(@builtin(position) gl_FragCoord: vec4<f32>) -> @location(0) vec4<f32> {
    gl_FragCoord_1 = gl_FragCoord;
    main_1();
    let _e3 = pixel;
    return _e3;
}
