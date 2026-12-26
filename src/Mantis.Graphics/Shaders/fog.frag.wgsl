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
    let _e291 = (*c);
    (*c) = clamp(_e291, vec3(0f), vec3(1f));
    let _e295 = (*c);
    let _e300 = (*c);
    let _e302 = (*c);
    return select(((pow(_e295, vec3<f32>(0.41666666f, 0.41666666f, 0.41666666f)) * 1.055f) - vec3(0.055f)), (_e300 * 12.92f), (_e302 <= vec3<f32>(0.0031308f, 0.0031308f, 0.0031308f)));
}

fn fogDisplay_u0028_vf3_u003b_f1_u003b(radiance: ptr<function, vec3<f32>>, coverage: ptr<function, f32>) -> vec3<f32> {
    var local: vec3<f32>;
    var param: vec3<f32>;

    let _e294 = (*coverage);
    if (_e294 > 0.00001f) {
        let _e296 = (*radiance);
        let _e297 = (*coverage);
        param = (_e296 / vec3(_e297));
        let _e300 = linearToSrgb_u0028_vf3_u003b((&param));
        let _e301 = (*coverage);
        local = (_e300 * _e301);
    } else {
        local = vec3<f32>(0f, 0f, 0f);
    }
    let _e303 = local;
    return _e303;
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
    var phi_429_: bool;
    var phi_437_: bool;

    let _e305 = (*layer)[1u];
    let _e306 = (_e305 <= 0f);
    phi_429_ = _e306;
    if !(_e306) {
        let _e309 = (*map)[3u];
        phi_429_ = (_e309 <= 0f);
    }
    let _e312 = phi_429_;
    phi_437_ = _e312;
    if !(_e312) {
        let _e315 = (*l)[1u];
        phi_437_ = (_e315 <= 0.01f);
    }
    let _e318 = phi_437_;
    if _e318 {
        return 1f;
    }
    let _e320 = (*p)[1u];
    let _e322 = (*layer)[0u];
    let _e325 = (*layer)[1u];
    h = max(((_e320 - _e322) / _e325), 0f);
    let _e328 = h;
    if (_e328 >= 1f) {
        return 1f;
    }
    let _e330 = (*p);
    let _e332 = (*l);
    let _e335 = (*layer)[0u];
    let _e337 = (*p)[1u];
    let _e340 = (*l)[1u];
    let _e344 = (*layer);
    let _e348 = (*map)[0u];
    at = ((((_e330.xz + (_e332.xz * ((_e335 - _e337) / _e340))) - _e344.zw) * _e348) - vec2(0.5f));
    let _e352 = at;
    side = abs(((_e352 / vec2(127.5f)) - vec2(1f)));
    let _e359 = side[0u];
    let _e361 = side[1u];
    inside = (1f - smoothstep(0.85f, 0.99f, max(_e359, _e361)));
    let _e366 = (*map)[2u];
    light = _e366;
    let _e367 = inside;
    if (_e367 > 0f) {
        let _e369 = at;
        let _e372 = (*map)[1u];
        texel = (vec2<i32>(_e369) + vec2<i32>(i32(_e372), 0i));
        let _e376 = at;
        f = fract(_e376);
        let _e378 = texel;
        let _e379 = textureLoad(localLightDataTexture, _e378, 0i);
        let _e380 = texel;
        let _e382 = textureLoad(localLightDataTexture, (_e380 + vec2<i32>(1i, 0i)), 0i);
        let _e384 = f[0u];
        let _e387 = texel;
        let _e389 = textureLoad(localLightDataTexture, (_e387 + vec2<i32>(0i, 1i)), 0i);
        let _e390 = texel;
        let _e392 = textureLoad(localLightDataTexture, (_e390 + vec2<i32>(1i, 1i)), 0i);
        let _e394 = f[0u];
        let _e398 = f[1u];
        depth = mix(mix(_e379, _e382, vec4(_e384)), mix(_e389, _e392, vec4(_e394)), vec4(_e398));
        let _e401 = h;
        part = i32((4f * _e401));
        let _e404 = light;
        let _e405 = part;
        let _e407 = depth[_e405];
        let _e408 = part;
        if (_e408 < 3i) {
            let _e410 = part;
            let _e413 = depth[(_e410 + 1i)];
            local_1 = _e413;
        } else {
            local_1 = 0f;
        }
        let _e414 = local_1;
        let _e415 = h;
        let _e421 = inside;
        light = mix(_e404, exp(-(mix(_e407, _e414, fract((4f * _e415))))), _e421);
    }
    let _e423 = light;
    let _e425 = (*map)[3u];
    return mix(1f, _e423, _e425);
}

fn smokePass_u0028_vf4_u003b_vf4_u003b_f1_u003b(smokeNear: ptr<function, vec4<f32>>, smokeFar: ptr<function, vec4<f32>>, at_1: ptr<function, f32>) -> f32 {
    var k: i32;
    var before: f32;
    var local_2: f32;
    var local_3: f32;
    var smokeAfter: f32;
    var local_4: f32;

    let _e299 = (*at_1);
    (*at_1) = clamp(_e299, 0f, 8f);
    let _e301 = (*at_1);
    k = min(i32(_e301), 7i);
    let _e304 = k;
    if (_e304 == 0i) {
        local_2 = 0f;
    } else {
        let _e306 = k;
        if (_e306 <= 4i) {
            let _e308 = k;
            let _e311 = (*smokeNear)[(_e308 - 1i)];
            local_3 = _e311;
        } else {
            let _e312 = k;
            let _e315 = (*smokeFar)[(_e312 - 5i)];
            local_3 = _e315;
        }
        let _e316 = local_3;
        local_2 = _e316;
    }
    let _e317 = local_2;
    before = _e317;
    let _e318 = k;
    if (_e318 < 4i) {
        let _e320 = k;
        let _e322 = (*smokeNear)[_e320];
        local_4 = _e322;
    } else {
        let _e323 = k;
        let _e326 = (*smokeFar)[(_e323 - 4i)];
        local_4 = _e326;
    }
    let _e327 = local_4;
    smokeAfter = _e327;
    let _e328 = before;
    let _e329 = smokeAfter;
    let _e330 = (*at_1);
    let _e331 = k;
    return exp(-(mix(_e328, _e329, (_e330 - f32(_e331)))));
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
    var phi_1502_: bool;
    var phi_1541_: bool;
    var phi_1552_: bool;

    phi_1502_ = NO_SMOKE_SHADOWS;
    if !(NO_SMOKE_SHADOWS) {
        let _e312 = unnamed.smokeMap[3i][2u];
        phi_1502_ = (_e312 < 0.5f);
    }
    let _e315 = phi_1502_;
    if _e315 {
        return 1f;
    }
    let _e318 = unnamed.smokeMap[2i];
    let _e319 = (*p_1);
    at_2 = dot(_e318, vec4<f32>(_e319.x, _e319.y, _e319.z, 1f));
    let _e327 = unnamed.smokeMap[0i];
    let _e328 = (*p_1);
    let _e336 = unnamed.smokeMap[1i];
    let _e337 = (*p_1);
    uv = vec2<f32>(dot(_e327, vec4<f32>(_e328.x, _e328.y, _e328.z, 1f)), dot(_e336, vec4<f32>(_e337.x, _e337.y, _e337.z, 1f)));
    let _e344 = at_2;
    let _e345 = (_e344 <= 0f);
    phi_1541_ = _e345;
    if !(_e345) {
        let _e347 = uv;
        phi_1541_ = any((_e347 < vec2<f32>(0f, 0f)));
    }
    let _e351 = phi_1541_;
    phi_1552_ = _e351;
    if !(_e351) {
        let _e353 = uv;
        let _e357 = unnamed.smokeMap[3i][1u];
        phi_1552_ = any((_e353 >= vec2((_e357 - 1f))));
    }
    let _e363 = phi_1552_;
    if _e363 {
        return 1f;
    }
    let _e364 = uv;
    a = vec2<i32>(_e364);
    side_1 = vec2<i32>(2i, 1i);
    let _e369 = unnamed.smokeMap[3i][0u];
    let _e372 = a;
    let _e373 = side_1;
    corner = (vec2<i32>(i32(_e369), 0i) + (_e372 * _e373));
    let _e376 = uv;
    let _e377 = a;
    f_1 = (_e376 - vec2<f32>(_e377));
    smokeNear_1 = vec4<f32>(0f, 0f, 0f, 0f);
    smokeFar_1 = vec4<f32>(0f, 0f, 0f, 0f);
    n = 0i;
    loop {
        let _e380 = n;
        if (_e380 < 4i) {
            let _e382 = n;
            let _e384 = n;
            smokeStep = vec2<i32>((_e382 & 1i), (_e384 >> u32(1i)));
            let _e388 = corner;
            let _e389 = smokeStep;
            let _e390 = side_1;
            texel_1 = (_e388 + (_e389 * _e390));
            let _e394 = smokeStep[0u];
            if (_e394 == 1i) {
                let _e397 = f_1[0u];
                local_5 = _e397;
            } else {
                let _e399 = f_1[0u];
                local_5 = (1f - _e399);
            }
            let _e401 = local_5;
            let _e403 = smokeStep[1u];
            if (_e403 == 1i) {
                let _e406 = f_1[1u];
                local_6 = _e406;
            } else {
                let _e408 = f_1[1u];
                local_6 = (1f - _e408);
            }
            let _e410 = local_6;
            share = (_e401 * _e410);
            let _e412 = share;
            let _e413 = texel_1;
            let _e414 = textureLoad(localLightDataTexture, _e413, 0i);
            let _e416 = smokeNear_1;
            smokeNear_1 = (_e416 + (_e414 * _e412));
            let _e418 = share;
            let _e419 = texel_1;
            let _e421 = textureLoad(localLightDataTexture, (_e419 + vec2<i32>(1i, 0i)), 0i);
            let _e423 = smokeFar_1;
            smokeFar_1 = (_e423 + (_e421 * _e418));
            continue;
        } else {
            break;
        }
        continuing {
            let _e425 = n;
            n = (_e425 + 1i);
        }
    }
    let _e427 = smokeNear_1;
    param_1 = _e427;
    let _e428 = smokeFar_1;
    param_2 = _e428;
    let _e429 = at_2;
    param_3 = _e429;
    let _e430 = smokePass_u0028_vf4_u003b_vf4_u003b_f1_u003b((&param_1), (&param_2), (&param_3));
    return _e430;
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
    var phi_1256_: bool;
    var phi_1263_: bool;
    var phi_1342_: bool;
    var phi_1349_: bool;

    let _e302 = unnamed.cascadeView[3u];
    count = i32(_e302);
    let _e304 = count;
    if (_e304 == 0i) {
        let _e308 = unnamed_1.fogMatrices[1i];
        let _e309 = (*p_2);
        c_1 = (_e308 * vec4<f32>(_e309.x, _e309.y, _e309.z, 1f));
        let _e315 = c_1;
        let _e318 = c_1[3u];
        q = (_e315.xyz / vec3(_e318));
        let _e321 = q;
        uv_1 = ((_e321.xy * 0.5f) + vec2(0.5f));
        let _e327 = uv_1[1u];
        uv_1[1u] = (1f - _e327);
        let _e330 = uv_1;
        let _e332 = any((_e330 < vec2<f32>(0f, 0f)));
        phi_1256_ = _e332;
        if !(_e332) {
            let _e334 = uv_1;
            phi_1256_ = any((_e334 > vec2<f32>(1f, 1f)));
        }
        let _e338 = phi_1256_;
        phi_1263_ = _e338;
        if !(_e338) {
            let _e341 = q[2u];
            phi_1263_ = (_e341 > 1f);
        }
        let _e344 = phi_1263_;
        if _e344 {
            return 1f;
        }
        let _e346 = q[2u];
        let _e348 = uv_1;
        let _e349 = textureSampleLevel(shadowMapTexture, shadowMapSampler, _e348, 0f);
        return step((_e346 - 0.0015f), _e349.x);
    }
    let _e352 = (*p_2);
    let _e355 = unnamed_1.fogData[0i];
    let _e359 = unnamed.cascadeView;
    depth_1 = dot((_e352 - _e355.xyz), _e359.xyz);
    i = 0i;
    loop {
        let _e362 = i;
        if (_e362 < 4i) {
            let _e364 = i;
            let _e365 = count;
            if (_e364 >= _e365) {
                break;
            }
            let _e367 = depth_1;
            let _e368 = i;
            let _e371 = unnamed.cascadeSplits[_e368];
            if (_e367 > _e371) {
                continue;
            }
            let _e373 = i;
            let _e376 = unnamed.cascadeMatrices[_e373];
            let _e377 = (*p_2);
            c_2 = (_e376 * vec4<f32>(_e377.x, _e377.y, _e377.z, 1f));
            let _e383 = c_2;
            uv_2 = ((_e383.xy * 0.5f) + vec2(0.5f));
            let _e389 = uv_2[1u];
            uv_2[1u] = (1f - _e389);
            let _e392 = uv_2;
            let _e394 = any((_e392 < vec2<f32>(0f, 0f)));
            phi_1342_ = _e394;
            if !(_e394) {
                let _e396 = uv_2;
                phi_1342_ = any((_e396 > vec2<f32>(1f, 1f)));
            }
            let _e400 = phi_1342_;
            phi_1349_ = _e400;
            if !(_e400) {
                let _e403 = c_2[2u];
                phi_1349_ = (_e403 > 1f);
            }
            let _e406 = phi_1349_;
            if _e406 {
                return 1f;
            }
            let _e408 = c_2[2u];
            let _e409 = i;
            let _e412 = unnamed.cascadeTexels[_e409];
            let _e414 = i;
            let _e417 = unnamed.cascadeDepths[_e414];
            z = (_e408 - ((1.5f * _e412) / _e417));
            let _e420 = z;
            let _e421 = i;
            let _e424 = uv_2[0u];
            let _e426 = count;
            let _e430 = uv_2[1u];
            let _e432 = textureSampleLevel(shadowMapTexture, shadowMapSampler, vec2<f32>(((f32(_e421) + _e424) / f32(_e426)), _e430), 0f);
            return step(_e420, _e432.x);
        } else {
            break;
        }
        continuing {
            let _e435 = i;
            i = (_e435 + 1i);
        }
    }
    return 1f;
}

fn pointFace_u0028_vf3_u003b(ray: ptr<function, vec3<f32>>) -> i32 {
    var a_1: vec3<f32>;
    var phi_1908_: bool;

    let _e292 = (*ray);
    a_1 = abs(_e292);
    let _e295 = a_1[0u];
    let _e297 = a_1[1u];
    let _e298 = (_e295 >= _e297);
    phi_1908_ = _e298;
    if _e298 {
        let _e300 = a_1[0u];
        let _e302 = a_1[2u];
        phi_1908_ = (_e300 >= _e302);
    }
    let _e305 = phi_1908_;
    if _e305 {
        let _e307 = (*ray)[0u];
        return select(1i, 0i, (_e307 >= 0f));
    }
    let _e311 = a_1[1u];
    let _e313 = a_1[2u];
    if (_e311 >= _e313) {
        let _e316 = (*ray)[1u];
        return select(3i, 2i, (_e316 >= 0f));
    }
    let _e320 = (*ray)[2u];
    return select(5i, 4i, (_e320 >= 0f));
}

fn lightTexel_u0028_i1_u003b(index: ptr<function, i32>) -> vec4<f32> {
    let _e291 = (*index);
    let _e293 = (*index);
    let _e297 = textureLoad(localLightDataTexture, vec2<i32>((_e291 & 255i), (_e293 >> u32(8i))), 0i);
    return _e297;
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
    var phi_1825_: bool;
    var phi_1844_: bool;

    let _e318 = unnamed.localLights[1i][3u];
    let _e320 = (*i_1);
    let _e324 = unnamed.localLights[0i][0u];
    smokeMore = (i32(_e318) + (3i * (_e320 - i32(_e324))));
    let _e329 = (*ray_1);
    let _e331 = smokeMore;
    param_4 = (_e331 + 1i);
    let _e333 = lightTexel_u0028_i1_u003b((&param_4));
    let _e336 = smokeMore;
    param_5 = (_e336 + 2i);
    let _e338 = lightTexel_u0028_i1_u003b((&param_5));
    at_3 = ((length(_e329) - _e333.w) * _e338.w);
    let _e341 = at_3;
    if (_e341 <= 0f) {
        return 1f;
    }
    let _e343 = (*ray_1);
    let _e345 = (*ray_1)[0u];
    let _e348 = (*ray_1)[1u];
    let _e352 = (*ray_1)[2u];
    o = (_e343 / vec3(max(((abs(_e345) + abs(_e348)) + abs(_e352)), 0.000000001f)));
    let _e359 = o[2u];
    if (_e359 >= 0f) {
        let _e361 = o;
        local_7 = _e361.xy;
    } else {
        let _e363 = o;
        let _e369 = o[0u];
        let _e373 = o[1u];
        local_7 = ((vec2(1f) - abs(_e363.yx)) * vec2<f32>(select(-1f, 1f, (_e369 >= 0f)), select(-1f, 1f, (_e373 >= 0f))));
    }
    let _e378 = local_7;
    q_1 = _e378;
    let _e379 = q_1;
    uv_3 = ((((_e379 * 0.5f) + vec2(0.5f)) * 64f) - vec2(0.5f));
    let _e386 = uv_3;
    first = floor(_e386);
    let _e388 = uv_3;
    let _e389 = first;
    f_2 = (_e388 - _e389);
    let _e394 = unnamed.smokeMap[3i][0u];
    let _e396 = (*smokeSlot);
    let _e409 = unnamed.smokeMap[3i][1u];
    let _e411 = (*smokeSlot);
    origin = vec2<i32>((i32(_e394) + (128i * (_e396 - (i32(floor((f32(_e396) / f32(2i)))) * 2i)))), (i32(_e409) + (64i * (_e411 / 2i))));
    smokeNear_2 = vec4<f32>(0f, 0f, 0f, 0f);
    smokeFar_2 = vec4<f32>(0f, 0f, 0f, 0f);
    n_1 = 0i;
    loop {
        let _e416 = n_1;
        if (_e416 < 4i) {
            let _e418 = n_1;
            let _e420 = n_1;
            smokeStep_1 = vec2<i32>((_e418 & 1i), (_e420 >> u32(1i)));
            let _e424 = first;
            let _e426 = smokeStep_1;
            texel_2 = (vec2<i32>(_e424) + _e426);
            let _e429 = smokeStep_1[0u];
            if (_e429 == 1i) {
                let _e432 = f_2[0u];
                local_8 = _e432;
            } else {
                let _e434 = f_2[0u];
                local_8 = (1f - _e434);
            }
            let _e436 = local_8;
            let _e438 = smokeStep_1[1u];
            if (_e438 == 1i) {
                let _e441 = f_2[1u];
                local_9 = _e441;
            } else {
                let _e443 = f_2[1u];
                local_9 = (1f - _e443);
            }
            let _e445 = local_9;
            share_1 = (_e436 * _e445);
            let _e448 = texel_2[0u];
            let _e449 = (_e448 < 0i);
            phi_1825_ = _e449;
            if !(_e449) {
                let _e452 = texel_2[0u];
                phi_1825_ = (_e452 > 63i);
            }
            let _e455 = phi_1825_;
            if _e455 {
                let _e457 = texel_2[0u];
                let _e460 = texel_2[1u];
                texel_2 = vec2<i32>(clamp(_e457, 0i, 63i), (63i - _e460));
            }
            let _e464 = texel_2[1u];
            let _e465 = (_e464 < 0i);
            phi_1844_ = _e465;
            if !(_e465) {
                let _e468 = texel_2[1u];
                phi_1844_ = (_e468 > 63i);
            }
            let _e471 = phi_1844_;
            if _e471 {
                let _e473 = texel_2[0u];
                let _e476 = texel_2[1u];
                texel_2 = vec2<i32>((63i - _e473), clamp(_e476, 0i, 63i));
            }
            let _e479 = origin;
            let _e480 = texel_2;
            texel_2 = (_e479 + (clamp(_e480, vec2<i32>(0i, 0i), vec2<i32>(63i, 63i)) * vec2<i32>(2i, 1i)));
            let _e484 = share_1;
            let _e485 = texel_2;
            let _e486 = textureLoad(localLightDataTexture, _e485, 0i);
            let _e488 = smokeNear_2;
            smokeNear_2 = (_e488 + (_e486 * _e484));
            let _e490 = share_1;
            let _e491 = texel_2;
            let _e493 = textureLoad(localLightDataTexture, (_e491 + vec2<i32>(1i, 0i)), 0i);
            let _e495 = smokeFar_2;
            smokeFar_2 = (_e495 + (_e493 * _e490));
            continue;
        } else {
            break;
        }
        continuing {
            let _e497 = n_1;
            n_1 = (_e497 + 1i);
        }
    }
    let _e499 = smokeNear_2;
    param_6 = _e499;
    let _e500 = smokeFar_2;
    param_7 = _e500;
    let _e501 = at_3;
    param_8 = _e501;
    let _e502 = smokePass_u0028_vf4_u003b_vf4_u003b_f1_u003b((&param_6), (&param_7), (&param_8));
    return _e502;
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
    var phi_1963_: bool;
    var phi_2016_: bool;
    var phi_2116_: bool;
    var phi_2127_: bool;

    let _e321 = (*kind);
    if (abs((_e321 - 0.5f)) > 1f) {
        let _e328 = unnamed.localLights[1i][3u];
        let _e330 = (*i_2);
        let _e334 = unnamed.localLights[0i][0u];
        param_9 = (i32(_e328) + (3i * (_e330 - i32(_e334))));
        let _e339 = lightTexel_u0028_i1_u003b((&param_9));
        local_10 = _e339;
    } else {
        local_10 = vec4<f32>(0f, 0f, 0f, 0f);
    }
    let _e340 = local_10;
    more = _e340;
    phi_1963_ = NO_SMOKE_SHADOWS;
    if !(NO_SMOKE_SHADOWS) {
        let _e343 = more[3u];
        phi_1963_ = (_e343 <= 0.5f);
    }
    let _e346 = phi_1963_;
    if _e346 {
        local_11 = 1f;
    } else {
        let _e348 = more[3u];
        let _e351 = (*p_3);
        let _e352 = (*position);
        let _e354 = (*i_2);
        param_10 = _e354;
        param_11 = (i32(_e348) - 1i);
        param_12 = (_e351 - _e352);
        let _e355 = smokeLamp_u0028_i1_u003b_i1_u003b_vf3_u003b((&param_10), (&param_11), (&param_12));
        local_11 = _e355;
    }
    let _e356 = local_11;
    seen = _e356;
    let _e357 = (*setting);
    if (_e357 <= 0.5f) {
        let _e359 = seen;
        return _e359;
    }
    let _e360 = textureDimensions(localShadowMapTexture, 0i);
    size = vec2<i32>(_e360);
    let _e363 = size[0u];
    edge = (_e363 / 6i);
    let _e365 = (*setting);
    slot = (i32(_e365) - 1i);
    let _e369 = size[1u];
    let _e370 = edge;
    rows = (_e369 / _e370);
    let _e372 = (*kind);
    let _e373 = (_e372 > 0.5f);
    phi_2016_ = _e373;
    if _e373 {
        let _e375 = more[2u];
        phi_2016_ = (_e375 <= 0f);
    }
    let _e378 = phi_2016_;
    if _e378 {
        local_12 = 0i;
    } else {
        let _e379 = (*p_3);
        let _e380 = (*position);
        param_13 = (_e379 - _e380);
        let _e382 = pointFace_u0028_vf3_u003b((&param_13));
        local_12 = _e382;
    }
    let _e383 = local_12;
    face = _e383;
    let _e384 = slot;
    let _e385 = rows;
    let _e387 = face;
    let _e389 = slot;
    let _e390 = rows;
    cell = vec2<i32>(((_e384 / _e385) + _e387), (_e389 - (i32(floor((f32(_e389) / f32(_e390)))) * _e390)));
    let _e402 = unnamed.localLights[0i][0u];
    let _e406 = cell[1u];
    let _e409 = cell[0u];
    at_4 = ((4i * i32(_e402)) + (4i * ((6i * _e406) + _e409)));
    let _e413 = at_4;
    param_14 = _e413;
    let _e414 = lightTexel_u0028_i1_u003b((&param_14));
    let _e415 = at_4;
    param_15 = (_e415 + 1i);
    let _e417 = lightTexel_u0028_i1_u003b((&param_15));
    let _e418 = at_4;
    param_16 = (_e418 + 2i);
    let _e420 = lightTexel_u0028_i1_u003b((&param_16));
    let _e421 = at_4;
    param_17 = (_e421 + 3i);
    let _e423 = lightTexel_u0028_i1_u003b((&param_17));
    let _e445 = (*p_3);
    clip = (mat4x4<f32>(vec4<f32>(_e414.x, _e414.y, _e414.z, _e414.w), vec4<f32>(_e417.x, _e417.y, _e417.z, _e417.w), vec4<f32>(_e420.x, _e420.y, _e420.z, _e420.w), vec4<f32>(_e423.x, _e423.y, _e423.z, _e423.w)) * vec4<f32>(_e445.x, _e445.y, _e445.z, 1f));
    let _e452 = clip[3u];
    if (_e452 <= 0f) {
        let _e454 = seen;
        return _e454;
    }
    let _e455 = clip;
    let _e458 = clip[3u];
    q_2 = (_e455.xyz / vec3(_e458));
    let _e462 = q_2[2u];
    let _e463 = (_e462 < 0f);
    phi_2116_ = _e463;
    if !(_e463) {
        let _e466 = q_2[2u];
        phi_2116_ = (_e466 > 1f);
    }
    let _e469 = phi_2116_;
    phi_2127_ = _e469;
    if !(_e469) {
        let _e471 = q_2;
        phi_2127_ = any((abs(_e471.xy) > vec2<f32>(1.00001f, 1.00001f)));
    }
    let _e477 = phi_2127_;
    if _e477 {
        let _e478 = seen;
        return _e478;
    }
    let _e479 = q_2;
    uv_4 = ((_e479.xy * 0.5f) + vec2(0.5f));
    let _e485 = uv_4[1u];
    uv_4[1u] = (1f - _e485);
    let _e488 = uv_4;
    let _e489 = edge;
    let _e493 = edge;
    texel_3 = clamp(vec2<i32>((_e488 * f32(_e489))), vec2<i32>(0i, 0i), vec2((_e493 - 1i)));
    let _e498 = q_2[2u];
    let _e499 = edge;
    let _e500 = cell;
    let _e503 = texel_3;
    let _e505 = textureLoad(localShadowMapTexture, ((vec2(_e499) * _e500) + _e503), 0i);
    lit = step(_e498, _e505.x);
    let _e508 = seen;
    let _e509 = lit;
    let _e510 = (*setting);
    return (_e508 * mix(_e509, 1f, fract(_e510)));
}

fn phase_u0028_f1_u003b_f1_u003b(g: ptr<function, f32>, c_3: ptr<function, f32>) -> f32 {
    var d: f32;

    let _e293 = (*g);
    let _e294 = (*g);
    let _e297 = (*g);
    let _e299 = (*c_3);
    d = ((1f + (_e293 * _e294)) - ((2f * _e297) * _e299));
    let _e302 = (*g);
    let _e303 = (*g);
    let _e306 = d;
    let _e308 = d;
    return ((1f - (_e302 * _e303)) / ((12.566371f * _e306) * sqrt(_e308)));
}

fn areaPhase_u0028_f1_u003b_vf3_u003b_vf3_u003b(g_1: ptr<function, f32>, ray_2: ptr<function, vec3<f32>>, mean: ptr<function, vec3<f32>>) -> f32 {
    var even: f32;
    var param_18: f32;
    var param_19: f32;

    let _e296 = (*mean);
    even = length(_e296);
    let _e298 = (*g_1);
    let _e299 = even;
    let _e301 = (*ray_2);
    let _e302 = (*mean);
    let _e305 = even;
    param_18 = (_e298 * _e299);
    param_19 = (-(dot(_e301, _e302)) / max(_e305, 0.000001f));
    let _e308 = phase_u0028_f1_u003b_f1_u003b((&param_18), (&param_19));
    return _e308;
}

fn areaEdge_u0028_vf3_u003b_vf3_u003b(a_2: ptr<function, vec3<f32>>, b: ptr<function, vec3<f32>>) -> vec3<f32> {
    var across: vec3<f32>;
    var sine: f32;
    var local_13: vec3<f32>;

    let _e295 = (*a_2);
    let _e296 = (*b);
    across = cross(_e295, _e296);
    let _e298 = across;
    sine = length(_e298);
    let _e300 = sine;
    if (_e300 > 0.0000001f) {
        let _e302 = across;
        let _e303 = sine;
        let _e304 = (*a_2);
        let _e305 = (*b);
        let _e309 = sine;
        local_13 = (_e302 * ((0.5f * atan2(_e303, dot(_e304, _e305))) / _e309));
    } else {
        local_13 = vec3<f32>(0f, 0f, 0f);
    }
    let _e312 = local_13;
    return _e312;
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

    let _e320 = (*axis);
    let _e321 = (*offset);
    ahead = dot(_e320, _e321);
    let _e323 = (*offset);
    let _e324 = (*offset);
    d2_ = dot(_e323, _e324);
    let _e326 = ahead;
    if (_e326 <= 0.00001f) {
        return vec4<f32>(0f, 0f, 0f, 0f);
    }
    let _e328 = (*side_2);
    wide = length(_e328);
    let _e330 = (*rise);
    tall = length(_e330);
    let _e332 = d2_;
    let _e333 = wide;
    let _e334 = wide;
    let _e336 = tall;
    let _e337 = tall;
    if (_e332 > (400f * max((_e333 * _e334), (_e336 * _e337)))) {
        let _e342 = (*offset);
        let _e343 = ahead;
        let _e344 = d2_;
        let _e350 = d2_;
        return (vec4<f32>(_e342.x, _e342.y, _e342.z, (_e343 / _e344)) * inverseSqrt(_e350));
    }
    let _e353 = (*offset);
    let _e354 = (*side_2);
    let _e356 = wide;
    x = (dot(_e353, _e354) / _e356);
    let _e358 = (*offset);
    let _e359 = (*rise);
    let _e361 = tall;
    y = (dot(_e358, _e359) / _e361);
    let _e363 = x;
    let _e364 = wide;
    let _e366 = x;
    let _e367 = wide;
    u = vec2<f32>((_e363 - _e364), (_e366 + _e367));
    let _e370 = y;
    let _e371 = tall;
    let _e373 = y;
    let _e374 = tall;
    v = vec2<f32>((_e370 - _e371), (_e373 + _e374));
    let _e377 = u;
    across_1 = _e377.xyxy;
    let _e379 = v;
    up = _e379.xxyy;
    let _e381 = across_1;
    let _e382 = up;
    let _e384 = ahead;
    let _e385 = across_1;
    let _e386 = across_1;
    let _e388 = up;
    let _e389 = up;
    let _e392 = ahead;
    let _e393 = ahead;
    corner_1 = atan(((_e381 * _e382) / (sqrt((((_e385 * _e386) + (_e388 * _e389)) + vec4((_e392 * _e393)))) * _e384)));
    let _e402 = corner_1[0u];
    let _e404 = corner_1[1u];
    let _e407 = corner_1[2u];
    let _e410 = corner_1[3u];
    angle = max((((_e402 - _e404) - _e407) + _e410), 0.000000001f);
    let _e413 = (*offset);
    let _e414 = (*side_2);
    let _e416 = (*rise);
    a_3 = normalize(((_e413 - _e414) - _e416));
    let _e419 = (*offset);
    let _e420 = (*side_2);
    let _e422 = (*rise);
    b_1 = normalize(((_e419 + _e420) - _e422));
    let _e425 = (*offset);
    let _e426 = (*side_2);
    let _e428 = (*rise);
    c_4 = normalize(((_e425 + _e426) + _e428));
    let _e431 = (*offset);
    let _e432 = (*side_2);
    let _e434 = (*rise);
    d_1 = normalize(((_e431 - _e432) + _e434));
    let _e437 = a_3;
    param_20 = _e437;
    let _e438 = b_1;
    param_21 = _e438;
    let _e439 = areaEdge_u0028_vf3_u003b_vf3_u003b((&param_20), (&param_21));
    let _e440 = b_1;
    param_22 = _e440;
    let _e441 = c_4;
    param_23 = _e441;
    let _e442 = areaEdge_u0028_vf3_u003b_vf3_u003b((&param_22), (&param_23));
    let _e444 = c_4;
    param_24 = _e444;
    let _e445 = d_1;
    param_25 = _e445;
    let _e446 = areaEdge_u0028_vf3_u003b_vf3_u003b((&param_24), (&param_25));
    let _e448 = d_1;
    param_26 = _e448;
    let _e449 = a_3;
    param_27 = _e449;
    let _e450 = areaEdge_u0028_vf3_u003b_vf3_u003b((&param_26), (&param_27));
    flow = (((_e439 + _e442) + _e446) + _e450);
    let _e452 = flow;
    let _e453 = (*axis);
    let _e457 = flow;
    flow = (_e457 * select(1f, -1f, (dot(_e452, _e453) < 0f)));
    let _e459 = flow;
    let _e460 = angle;
    let _e461 = flow;
    let _e465 = (_e459 / vec3(max(_e460, length(_e461))));
    let _e466 = angle;
    let _e467 = (*size_1);
    return vec4<f32>(_e465.x, _e465.y, _e465.z, min((_e466 / _e467), 100f));
}

fn ownFalloff_u0028_i1_u003b_f1_u003b_f1_u003b(i_3: ptr<function, i32>, kind_1: ptr<function, f32>, d2_1: ptr<function, f32>) -> f32 {
    var power: f32;
    var param_28: i32;
    var local_14: f32;

    let _e296 = (*kind_1);
    if (abs((_e296 - 0.5f)) < 1f) {
        return 1f;
    }
    let _e303 = unnamed.localLights[1i][3u];
    let _e305 = (*i_3);
    let _e309 = unnamed.localLights[0i][0u];
    param_28 = (i32(_e303) + (3i * (_e305 - i32(_e309))));
    let _e314 = lightTexel_u0028_i1_u003b((&param_28));
    power = _e314.y;
    let _e316 = power;
    if (_e316 == 0f) {
        local_14 = 1f;
    } else {
        let _e318 = (*d2_1);
        let _e320 = power;
        local_14 = pow(max(_e318, 0.0001f), _e320);
    }
    let _e322 = local_14;
    return _e322;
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
    var phi_2804_: bool;

    let _e359 = unnamed.localLights[0i][0u];
    if (_e359 < 0.5f) {
        return vec3<f32>(0f, 0f, 0f);
    }
    let _e363 = unnamed.localLights[1i];
    grid = _e363;
    let _e366 = unnamed.localLights[2i];
    slices = _e366;
    let _e367 = (*range);
    let _e369 = slices[0u];
    if (_e367 <= _e369) {
        local_15 = 0i;
    } else {
        let _e371 = (*range);
        let _e373 = slices[0u];
        let _e377 = slices[1u];
        local_15 = i32(floor((log((_e371 / _e373)) * _e377)));
    }
    let _e381 = local_15;
    slice = _e381;
    let _e382 = slice;
    let _e384 = grid[2u];
    if (_e382 >= i32(_e384)) {
        return vec3<f32>(0f, 0f, 0f);
    }
    let _e387 = slice;
    let _e389 = grid[1u];
    let _e393 = (*tile)[1u];
    let _e396 = grid[0u];
    let _e400 = (*tile)[0u];
    cluster = ((((_e387 * i32(_e389)) + _e393) * i32(_e396)) + _e400);
    let _e403 = grid[3u];
    let _e405 = cluster;
    param_29 = (i32(_e403) + (_e405 / 2i));
    let _e408 = lightTexel_u0028_i1_u003b((&param_29));
    ranges = _e408;
    let _e409 = cluster;
    if ((_e409 & 1i) == 0i) {
        let _e412 = ranges;
        local_16 = _e412.xy;
    } else {
        let _e414 = ranges;
        local_16 = _e414.zw;
    }
    let _e416 = local_16;
    entry = _e416;
    let _e418 = entry[0u];
    first_1 = i32(_e418);
    let _e421 = entry[1u];
    count_1 = i32(_e421);
    sum = vec3<f32>(0f, 0f, 0f);
    k_1 = 0i;
    loop {
        let _e423 = k_1;
        let _e424 = count_1;
        if (_e423 < _e424) {
            let _e426 = first_1;
            let _e427 = k_1;
            item = (_e426 + _e427);
            let _e430 = slices[2u];
            let _e432 = item;
            param_30 = (i32(_e430) + (_e432 / 4i));
            let _e435 = lightTexel_u0028_i1_u003b((&param_30));
            let _e436 = item;
            let _e437 = (_e436 & 3i);
            i_4 = i32(select(select(select(_e435[0i], _e435[1i], (1i == _e437)), _e435[2i], (2i == _e437)), _e435[3i], (3i == _e437)));
            let _e453 = i_4;
            param_31 = (4i * _e453);
            let _e455 = lightTexel_u0028_i1_u003b((&param_31));
            source = _e455;
            let _e456 = i_4;
            param_32 = ((4i * _e456) + 1i);
            let _e459 = lightTexel_u0028_i1_u003b((&param_32));
            intensity = _e459;
            let _e460 = source;
            let _e462 = (*p_4);
            delta = (_e460.xyz - _e462);
            let _e464 = delta;
            let _e465 = delta;
            d2_2 = dot(_e464, _e465);
            let _e468 = source[3u];
            let _e470 = source[3u];
            r2_ = (_e468 * _e470);
            let _e472 = d2_2;
            let _e474 = d2_2;
            let _e475 = r2_;
            if ((_e472 <= 0.00000000000000000001f) || (_e474 >= _e475)) {
                continue;
            }
            let _e478 = delta;
            let _e479 = d2_2;
            toward = (_e478 * inverseSqrt(_e479));
            scattered = 0f;
            let _e482 = d2_2;
            let _e483 = r2_;
            ratio = (_e482 / _e483);
            let _e485 = ratio;
            let _e486 = ratio;
            cutoff = max(0f, (1f - (_e485 * _e486)));
            let _e490 = cutoff;
            let _e491 = cutoff;
            let _e493 = d2_2;
            let _e496 = i_4;
            param_33 = _e496;
            let _e498 = intensity[3u];
            param_34 = _e498;
            let _e499 = d2_2;
            param_35 = _e499;
            let _e500 = ownFalloff_u0028_i1_u003b_f1_u003b_f1_u003b((&param_33), (&param_34), (&param_35));
            attenuation = (((_e490 * _e491) / max(_e493, 0.01f)) * _e500);
            let _e502 = i_4;
            param_36 = ((4i * _e502) + 3i);
            let _e505 = lightTexel_u0028_i1_u003b((&param_36));
            settings = _e505;
            let _e507 = grid[3u];
            let _e509 = i_4;
            let _e513 = unnamed.localLights[0i][0u];
            more_1 = (i32(_e507) + (3i * (_e509 - i32(_e513))));
            let _e519 = intensity[3u];
            if (_e519 > 1.5f) {
                let _e521 = more_1;
                param_37 = _e521;
                let _e522 = lightTexel_u0028_i1_u003b((&param_37));
                local_17 = _e522.z;
            } else {
                local_17 = 0f;
            }
            let _e524 = local_17;
            size_2 = _e524;
            let _e525 = size_2;
            if (_e525 > 0f) {
                let _e527 = i_4;
                param_38 = ((4i * _e527) + 2i);
                let _e530 = lightTexel_u0028_i1_u003b((&param_38));
                axis_1 = _e530.xyz;
                let _e532 = delta;
                let _e534 = more_1;
                param_39 = (_e534 + 1i);
                let _e536 = lightTexel_u0028_i1_u003b((&param_39));
                let _e537 = more_1;
                param_40 = (_e537 + 2i);
                let _e539 = lightTexel_u0028_i1_u003b((&param_40));
                param_41 = -(_e532);
                let _e540 = axis_1;
                param_42 = _e540;
                param_43 = _e536.xyz;
                param_44 = _e539.xyz;
                let _e543 = size_2;
                param_45 = _e543;
                let _e544 = areaGlow_u0028_vf3_u003b_vf3_u003b_vf3_u003b_vf3_u003b_f1_u003b((&param_41), (&param_42), (&param_43), (&param_44), (&param_45));
                glow = _e544;
                let _e546 = glow[3u];
                if (_e546 <= 0f) {
                    continue;
                }
                let _e548 = d2_2;
                let _e551 = glow[3u];
                let _e553 = attenuation;
                attenuation = (_e553 * (max(_e548, 0.01f) * _e551));
                let _e555 = (*g_2);
                param_46 = _e555;
                let _e556 = (*ray_3);
                param_47 = _e556;
                let _e557 = glow;
                param_48 = _e557.xyz;
                let _e559 = areaPhase_u0028_f1_u003b_vf3_u003b_vf3_u003b((&param_46), (&param_47), (&param_48));
                scattered = _e559;
            } else {
                let _e561 = intensity[3u];
                if (_e561 > 0.5f) {
                    let _e563 = i_4;
                    param_49 = ((4i * _e563) + 2i);
                    let _e566 = lightTexel_u0028_i1_u003b((&param_49));
                    cone = _e566;
                    let _e567 = cone;
                    let _e569 = toward;
                    angle_1 = dot(_e567.xyz, -(_e569));
                    let _e572 = angle_1;
                    let _e574 = cone[3u];
                    if (_e572 <= _e574) {
                        continue;
                    }
                    let _e577 = settings[0u];
                    let _e579 = cone[3u];
                    if (_e577 > _e579) {
                        let _e582 = cone[3u];
                        let _e584 = settings[0u];
                        let _e585 = angle_1;
                        let _e587 = attenuation;
                        attenuation = (_e587 * smoothstep(_e582, _e584, _e585));
                    }
                }
            }
            let _e590 = settings[2u];
            let _e591 = size_2;
            if (_e591 > 0f) {
                let _e593 = scattered;
                local_18 = _e593;
            } else {
                let _e594 = (*ray_3);
                let _e595 = toward;
                let _e597 = (*g_2);
                param_50 = _e597;
                param_51 = dot(_e594, _e595);
                let _e598 = phase_u0028_f1_u003b_f1_u003b((&param_50), (&param_51));
                local_18 = _e598;
            }
            let _e599 = local_18;
            let _e601 = attenuation;
            attenuation = (_e601 * (_e590 * _e599));
            let _e603 = attenuation;
            let _e604 = (_e603 > 0f);
            phi_2804_ = _e604;
            if _e604 {
                let _e606 = settings[1u];
                phi_2804_ = (_e606 > 0.5f);
            }
            let _e609 = phi_2804_;
            if _e609 {
                let _e610 = i_4;
                param_52 = _e610;
                let _e612 = settings[1u];
                param_53 = _e612;
                let _e614 = intensity[3u];
                param_54 = _e614;
                let _e615 = source;
                param_55 = _e615.xyz;
                let _e617 = (*p_4);
                param_56 = _e617;
                let _e618 = lampVisibility_u0028_i1_u003b_f1_u003b_f1_u003b_vf3_u003b_vf3_u003b((&param_52), (&param_53), (&param_54), (&param_55), (&param_56));
                let _e619 = attenuation;
                attenuation = (_e619 * _e618);
            }
            let _e621 = intensity;
            let _e623 = attenuation;
            let _e625 = sum;
            sum = (_e625 + (_e621.xyz * _e623));
            continue;
        } else {
            break;
        }
        continuing {
            let _e627 = k_1;
            k_1 = (_e627 + 1i);
        }
    }
    let _e629 = sum;
    return _e629;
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

    let _e313 = unnamed_1.fogData[5i];
    let _e319 = unnamed.weatherData[1i][2u];
    let _e322 = unnamed.weatherData[3i];
    sky = ((_e313.xyz * 3.1415927f) + (_e322.xyz * _e319));
    let _e329 = unnamed_1.fogData[4i][1u];
    if (_e329 > 0f) {
        let _e334 = unnamed_1.fogData[4i][1u];
        let _e336 = (*p_5);
        param_57 = _e336;
        let _e337 = (*t);
        param_58 = _e337;
        let _e338 = (*tile_1);
        param_59 = _e338;
        let _e339 = (*ray_4);
        param_60 = _e339;
        param_61 = 0f;
        let _e340 = localScatter_u0028_vf3_u003b_f1_u003b_vi2_u003b_vf3_u003b_f1_u003b((&param_57), (&param_58), (&param_59), (&param_60), (&param_61));
        let _e342 = sky;
        sky = (_e342 + (_e340 * (_e334 * 4f)));
    }
    let _e345 = (*l_1)[1u];
    lit_1 = (0.5f * max(_e345, 0f));
    let _e348 = lit_1;
    if (_e348 > 0f) {
        let _e350 = (*p_5);
        param_62 = _e350;
        let _e351 = sunShadow_u0028_vf3_u003b((&param_62));
        let _e352 = (*p_5);
        param_63 = _e352;
        let _e353 = smokeSun_u0028_vf3_u003b((&param_63));
        let _e355 = lit_1;
        lit_1 = (_e355 * (_e351 * _e353));
    }
    let _e357 = (*clouds);
    let _e358 = lit_1;
    if (_e357 && (_e358 > 0f)) {
        let _e361 = (*p_5);
        param_64 = _e361;
        let _e362 = (*l_1);
        param_65 = _e362;
        let _e364 = unnamed.cloudLayer;
        param_66 = _e364;
        let _e366 = unnamed.cloudMap;
        param_67 = _e366;
        let _e367 = cloudShadow_u0028_vf3_u003b_vf3_u003b_vf4_u003b_vf4_u003b((&param_64), (&param_65), (&param_66), (&param_67));
        let _e368 = lit_1;
        lit_1 = (_e368 * _e367);
    }
    let _e372 = unnamed.weatherData[20i];
    let _e374 = sky;
    let _e375 = (*sun);
    let _e376 = lit_1;
    let _e380 = unnamed_1.fogData[48i];
    return (_e372.xyz * (_e374 + (_e380.xyz * (_e375 * _e376))));
}

fn rainHeight_u0028_vi2_u003b_i1_u003b(at_5: ptr<function, vec2<i32>>, layer_1: ptr<function, i32>) -> f32 {
    var side_3: i32;

    let _e296 = unnamed.rainMap[2i][1u];
    side_3 = i32(_e296);
    let _e298 = side_3;
    let _e300 = (*at_5);
    (*at_5) = (_e300 & vec2((_e298 - 1i)));
    let _e303 = (*layer_1);
    let _e304 = side_3;
    let _e310 = (*at_5)[0u];
    let _e315 = (*at_5)[1u];
    let _e317 = textureLoad(localLightDataTexture, vec2<i32>(((256i + (_e303 * (_e304 >> u32(2i)))) + (_e310 >> u32(2i))), _e315), 0i);
    let _e319 = (*at_5)[0u];
    let _e320 = (_e319 & 3i);
    return select(select(select(_e317[0i], _e317[1i], (1i == _e320)), _e317[2i], (2i == _e320)), _e317[3i], (3i == _e320));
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
    var phi_838_: bool;

    let _e311 = (*layer_2);
    if (_e311 == 0i) {
        let _e316 = unnamed.rainMap[2i][2u];
        local_19 = _e316;
    } else {
        let _e320 = unnamed.rainMap[2i][3u];
        local_19 = _e320;
    }
    let _e321 = local_19;
    if (_e321 < 0.5f) {
        return 0f;
    }
    let _e323 = (*layer_2);
    let _e326 = unnamed.rainMap[_e323];
    window = _e326;
    let _e327 = (*p_6);
    let _e329 = window;
    let _e332 = (*p_6)[1u];
    let _e338 = unnamed.rainMap[2i][0u];
    let _e341 = (*n_2);
    at_6 = ((((_e327.xz + (_e329.zw * _e332)) / vec2(_e338)) + (_e341.xz * 1.5f)) - vec2(0.5f));
    let _e348 = (*p_6)[1u];
    let _e352 = unnamed.rainMap[2i][0u];
    let _e355 = (*n_2)[1u];
    height = (_e348 + ((1.5f * _e352) * _e355));
    let _e358 = at_6;
    first_2 = floor(_e358);
    let _e360 = first_2;
    let _e361 = window;
    inside_1 = (_e360 - _e361.xy);
    let _e364 = inside_1;
    let _e366 = any((_e364 < vec2<f32>(0f, 0f)));
    phi_838_ = _e366;
    if !(_e366) {
        let _e368 = inside_1;
        let _e372 = unnamed.rainMap[2i][1u];
        phi_838_ = any((_e368 >= vec2((_e372 - 1f))));
    }
    let _e378 = phi_838_;
    if _e378 {
        return 0f;
    }
    let _e379 = first_2;
    texel_4 = vec2<i32>(_e379);
    let _e381 = at_6;
    let _e382 = first_2;
    f_3 = (_e381 - _e382);
    let _e384 = texel_4;
    param_68 = _e384;
    let _e385 = (*layer_2);
    param_69 = _e385;
    let _e386 = rainHeight_u0028_vi2_u003b_i1_u003b((&param_68), (&param_69));
    let _e387 = texel_4;
    param_70 = (_e387 + vec2<i32>(1i, 0i));
    let _e389 = (*layer_2);
    param_71 = _e389;
    let _e390 = rainHeight_u0028_vi2_u003b_i1_u003b((&param_70), (&param_71));
    let _e391 = texel_4;
    param_72 = (_e391 + vec2<i32>(0i, 1i));
    let _e393 = (*layer_2);
    param_73 = _e393;
    let _e394 = rainHeight_u0028_vi2_u003b_i1_u003b((&param_72), (&param_73));
    let _e395 = texel_4;
    param_74 = (_e395 + vec2<i32>(1i, 1i));
    let _e397 = (*layer_2);
    param_75 = _e397;
    let _e398 = rainHeight_u0028_vi2_u003b_i1_u003b((&param_74), (&param_75));
    above = vec4<f32>(_e386, _e390, _e394, _e398);
    let _e400 = above;
    let _e401 = height;
    covered = select(vec4<f32>(0f, 0f, 0f, 0f), vec4<f32>(1f, 1f, 1f, 1f), (_e400 > vec4(_e401)));
    let _e406 = covered[0u];
    let _e408 = covered[1u];
    let _e410 = f_3[0u];
    let _e413 = covered[2u];
    let _e415 = covered[3u];
    let _e417 = f_3[0u];
    let _e420 = f_3[1u];
    return mix(mix(_e406, _e408, _e410), mix(_e413, _e415, _e417), _e420);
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

    let _e304 = unnamed.weatherData[1i][3u];
    count_2 = i32(_e304);
    let _e308 = unnamed.weatherData[2i];
    let _e313 = unnamed.weatherData[3i][3u];
    slant = (_e308.xy / vec2(max(_e313, 0.001f)));
    cover = 0f;
    i_5 = 0i;
    loop {
        let _e317 = i_5;
        if (_e317 < 8i) {
            let _e319 = i_5;
            let _e320 = count_2;
            if (_e319 >= _e320) {
                break;
            }
            let _e322 = i_5;
            let _e327 = unnamed.weatherData[(4i + (2i * _e322))];
            lo = _e327.xyz;
            let _e329 = i_5;
            let _e334 = unnamed.weatherData[(5i + (2i * _e329))];
            hi = _e334.xyz;
            let _e337 = lo[1u];
            let _e339 = (*p_7)[1u];
            h_1 = (_e337 - _e339);
            let _e341 = h_1;
            if (_e341 < 0f) {
                continue;
            }
            let _e343 = (*p_7);
            let _e345 = slant;
            let _e346 = h_1;
            q_3 = (_e343.xz - (_e345 * _e346));
            let _e350 = q_3[0u];
            let _e352 = lo[0u];
            let _e355 = hi[0u];
            let _e357 = q_3[0u];
            let _e361 = q_3[1u];
            let _e363 = lo[2u];
            let _e366 = hi[2u];
            let _e368 = q_3[1u];
            inside_2 = min(min((_e350 - _e352), (_e355 - _e357)), min((_e361 - _e363), (_e366 - _e368)));
            let _e372 = h_1;
            edge_1 = (0.08f + (0.03f * _e372));
            let _e375 = cover;
            let _e376 = edge_1;
            let _e378 = edge_1;
            let _e379 = inside_2;
            cover = max(_e375, smoothstep(-(_e376), _e378, _e379));
            continue;
        } else {
            break;
        }
        continuing {
            let _e382 = i_5;
            i_5 = (_e382 + 1i);
        }
    }
    let _e384 = cover;
    return _e384;
}

fn airCover_u0028_vf3_u003b_i1_u003b(p_8: ptr<function, vec3<f32>>, layer_3: ptr<function, i32>) -> f32 {
    var param_76: vec3<f32>;
    var param_77: vec3<f32>;
    var param_78: vec3<f32>;
    var param_79: i32;

    let _e296 = (*p_8);
    param_76 = _e296;
    let _e297 = shelterCover_u0028_vf3_u003b((&param_76));
    let _e298 = (*p_8);
    param_77 = _e298;
    param_78 = vec3<f32>(0f, 1f, 0f);
    let _e299 = (*layer_3);
    param_79 = _e299;
    let _e300 = mapCover_u0028_vf3_u003b_vf3_u003b_i1_u003b((&param_77), (&param_78), (&param_79));
    return max(_e297, _e300);
}

fn hash21_u0028_vf2_u003b(p_9: ptr<function, vec2<f32>>) -> f32 {
    var a_4: vec3<f32>;

    let _e292 = (*p_9);
    a_4 = fract((_e292.xyx * vec3<f32>(0.1031f, 0.103f, 0.0973f)));
    let _e296 = a_4;
    let _e297 = a_4;
    let _e302 = a_4;
    a_4 = (_e302 + vec3(dot(_e296, (_e297.yzx + vec3(33.33f)))));
    let _e306 = a_4[0u];
    let _e308 = a_4[1u];
    let _e311 = a_4[2u];
    return fract(((_e306 + _e308) * _e311));
}

fn noise2_u0028_vf2_u003b(p_10: ptr<function, vec2<f32>>) -> f32 {
    var q_4: vec2<f32>;
    var f_4: vec2<f32>;
    var param_80: vec2<f32>;
    var param_81: vec2<f32>;
    var param_82: vec2<f32>;
    var param_83: vec2<f32>;

    let _e297 = (*p_10);
    q_4 = floor(_e297);
    let _e299 = (*p_10);
    f_4 = fract(_e299);
    let _e301 = f_4;
    let _e302 = f_4;
    let _e304 = f_4;
    f_4 = ((_e301 * _e302) * (vec2(3f) - (_e304 * 2f)));
    let _e309 = q_4;
    param_80 = _e309;
    let _e310 = hash21_u0028_vf2_u003b((&param_80));
    let _e311 = q_4;
    param_81 = (_e311 + vec2<f32>(1f, 0f));
    let _e313 = hash21_u0028_vf2_u003b((&param_81));
    let _e315 = f_4[0u];
    let _e317 = q_4;
    param_82 = (_e317 + vec2<f32>(0f, 1f));
    let _e319 = hash21_u0028_vf2_u003b((&param_82));
    let _e320 = q_4;
    param_83 = (_e320 + vec2<f32>(1f, 1f));
    let _e322 = hash21_u0028_vf2_u003b((&param_83));
    let _e324 = f_4[0u];
    let _e327 = f_4[1u];
    return mix(mix(_e310, _e313, _e315), mix(_e319, _e322, _e324), _e327);
}

fn precipitation_u0028_vf3_u003b_vf3_u003b_f1_u003b_f1_u003b_vf3_u003b_vi2_u003b_b1_u003b_f1_u003b_f1_u003b_f1_u003b_vf3_u003b(eye: ptr<function, vec3<f32>>, ray_5: ptr<function, vec3<f32>>, dist: ptr<function, f32>, time_1: ptr<function, f32>, l_2: ptr<function, vec3<f32>>, tile_2: ptr<function, vec2<i32>>, clouds_1: ptr<function, bool>, clearing: ptr<function, f32>, limit: ptr<function, f32>, pixelAngle: ptr<function, f32>, glow_1: ptr<function, vec3<f32>>) -> vec4<f32> {
    var rain: f32;
    var snow: f32;
    var heavy: f32;
    var deep: f32;
    var varied: f32;
    var painted: f32;
    var flat2_: f32;
    var flatLength: f32;
    var angle_2: f32;
    var tangent: vec2<f32>;
    var sum_1: vec3<f32>;
    var covered_1: f32;
    var layers: i32;
    var layer_4: i32;
    var radius: f32;
    var t_1: f32;
    var p_11: vec3<f32>;
    var u_1: f32;
    var seed: f32;
    var lean: f32;
    var turn: f32;
    var seen_1: f32;
    var height_1: f32;
    var off: f32;
    var streak: f32;
    var around: f32;
    var width: f32;
    var x_1: f32;
    var column: f32;
    var y_1: f32;
    var param_84: vec2<f32>;
    var cell_1: vec2<f32>;
    var curtain: f32;
    var group: f32;
    var param_85: vec2<f32>;
    var param_86: vec2<f32>;
    var real: f32;
    var param_87: vec2<f32>;
    var drawn: f32;
    var across_2: f32;
    var param_88: vec2<f32>;
    var long: f32;
    var param_89: vec2<f32>;
    var along: f32;
    var param_90: vec2<f32>;
    var a_5: f32;
    var param_91: vec2<f32>;
    var param_92: vec3<f32>;
    var param_93: i32;
    var param_94: vec3<f32>;
    var param_95: f32;
    var param_96: vec3<f32>;
    var param_97: vec3<f32>;
    var param_98: f32;
    var param_99: vec2<i32>;
    var param_100: bool;
    var param_101: f32;
    var fall: f32;
    var x_2: f32;
    var y_2: f32;
    var grid_1: f32;
    var near: f32;
    var cell_2: vec2<f32>;
    var param_102: vec2<f32>;
    var local_20: f32;
    var param_103: vec2<f32>;
    var center: vec2<f32>;
    var param_104: vec2<f32>;
    var param_105: vec2<f32>;
    var param_106: vec2<f32>;
    var other: f32;
    var param_107: vec2<f32>;
    var size_3: f32;
    var local_21: f32;
    var local_22: f32;
    var aside: vec2<f32>;
    var turned: f32;
    var param_108: vec2<f32>;
    var param_109: vec2<f32>;
    var dab: vec2<f32>;
    var r: f32;
    var a_6: f32;
    var param_110: vec3<f32>;
    var param_111: i32;
    var param_112: vec3<f32>;
    var param_113: f32;
    var param_114: vec3<f32>;
    var param_115: vec3<f32>;
    var param_116: f32;
    var param_117: vec2<i32>;
    var param_118: bool;
    var param_119: f32;
    var phi_4111_: bool;
    var phi_4145_: bool;
    var phi_4450_: bool;

    (*glow_1) = vec3<f32>(0f, 0f, 0f);
    let _e396 = unnamed.weatherData[21i][0u];
    rain = _e396;
    let _e400 = unnamed.weatherData[21i][1u];
    snow = _e400;
    let _e404 = unnamed.weatherData[21i][2u];
    heavy = min((fract(_e404) * 1.001f), 1f);
    let _e411 = unnamed.weatherData[21i][2u];
    deep = (floor(_e411) / 16f);
    let _e417 = unnamed.weatherData[21i][3u];
    varied = (_e417 - (floor((_e417 / 2f)) * 2f));
    let _e425 = unnamed.weatherData[21i][3u];
    painted = (floor((_e425 / 2f)) / 16f);
    let _e429 = (*ray_5);
    let _e431 = (*ray_5);
    flat2_ = dot(_e429.xz, _e431.xz);
    let _e434 = rain;
    let _e435 = snow;
    let _e438 = flat2_;
    if (((_e434 + _e435) <= 0f) || (_e438 < 0.0001f)) {
        return vec4<f32>(0f, 0f, 0f, 0f);
    }
    let _e441 = flat2_;
    flatLength = sqrt(_e441);
    let _e444 = (*ray_5)[2u];
    let _e446 = (*ray_5)[0u];
    angle_2 = atan2(_e444, _e446);
    let _e449 = (*ray_5)[2u];
    let _e452 = (*ray_5)[0u];
    let _e454 = flatLength;
    tangent = (vec2<f32>(-(_e449), _e452) / vec2(_e454));
    sum_1 = vec3<f32>(0f, 0f, 0f);
    covered_1 = 0f;
    let _e457 = painted;
    layers = select(6i, 5i, (_e457 > 0f));
    layer_4 = 0i;
    loop {
        let _e460 = layer_4;
        let _e461 = layers;
        if (_e460 < _e461) {
            let _e463 = layer_4;
            radius = (1.5f * exp2(f32(_e463)));
            let _e467 = radius;
            let _e468 = flatLength;
            t_1 = (_e467 / _e468);
            let _e470 = t_1;
            let _e471 = (*dist);
            if (_e470 >= _e471) {
                break;
            }
            let _e473 = (*eye);
            let _e474 = (*ray_5);
            let _e475 = t_1;
            p_11 = (_e473 + (_e474 * _e475));
            let _e478 = angle_2;
            let _e479 = radius;
            u_1 = (_e478 * _e479);
            let _e481 = layer_4;
            seed = (f32(_e481) * 13.7f);
            let _e485 = p_11[1u];
            let _e487 = (*eye)[1u];
            let _e491 = unnamed.weatherData[2i];
            let _e493 = tangent;
            lean = ((_e485 - _e487) * dot(_e491.xy, _e493));
            let _e497 = p_11[1u];
            let _e499 = (*eye)[1u];
            let _e503 = unnamed.weatherData[2i];
            let _e505 = (*ray_5);
            let _e509 = flatLength;
            let _e510 = radius;
            turn = (((_e497 - _e499) * dot(_e503.xy, _e505.xz)) / (_e509 * _e510));
            let _e513 = covered_1;
            let _e515 = (*clearing);
            let _e517 = t_1;
            let _e518 = (*limit);
            seen_1 = ((1f - _e513) * pow(max(_e515, 0.000001f), min((_e517 / _e518), 1f)));
            let _e523 = rain;
            if (_e523 > 0f) {
                let _e525 = painted;
                height_1 = mix(1.2f, 3.4f, _e525);
                let _e527 = layer_4;
                off = (f32(_e527) / 5f);
                let _e530 = heavy;
                let _e533 = off;
                let _e535 = deep;
                let _e537 = painted;
                streak = mix(mix((0.5f + (0.55f * _e530)), mix(0.24f, 0.85f, _e533), _e535), 2.1f, _e537);
                let _e539 = radius;
                let _e541 = deep;
                let _e543 = radius;
                let _e546 = painted;
                let _e550 = heavy;
                around = floor(((6.2831855f * _e539) / (((0.09f + (mix(0.02f, 0.014f, _e541) * _e543)) * (1f + (2.4f * _e546))) / (1f + (0.8f * _e550)))));
                let _e556 = radius;
                let _e558 = around;
                width = ((6.2831855f * _e556) / _e558);
                let _e560 = u_1;
                let _e561 = lean;
                let _e564 = width;
                x_1 = ((_e560 + (_e561 / 9f)) / _e564);
                let _e566 = x_1;
                let _e567 = floor(_e566);
                let _e568 = around;
                column = (_e567 - (floor((_e567 / _e568)) * _e568));
                let _e574 = p_11[1u];
                let _e575 = (*time_1);
                let _e578 = height_1;
                let _e580 = column;
                let _e581 = seed;
                param_84 = vec2<f32>(_e580, (_e581 + 5.3f));
                let _e584 = hash21_u0028_vf2_u003b((&param_84));
                y_1 = (((_e574 + (9f * _e575)) / _e578) + _e584);
                let _e586 = column;
                let _e587 = y_1;
                let _e590 = seed;
                cell_1 = (vec2<f32>(_e586, floor(_e587)) + vec2(_e590));
                let _e593 = angle_2;
                let _e595 = (*time_1);
                let _e598 = seed;
                let _e603 = angle_2;
                let _e605 = (*time_1);
                let _e608 = seed;
                curtain = ((0.5f + (0.28f * sin((((2f * _e593) + (0.5f * _e595)) + _e598)))) + (0.22f * sin((((5f * _e603) - (0.8f * _e605)) + (2f * _e608)))));
                let _e614 = (*ray_5);
                let _e617 = flatLength;
                let _e620 = (*time_1);
                let _e622 = seed;
                let _e626 = p_11[1u];
                let _e628 = (*time_1);
                let _e631 = seed;
                param_85 = (((_e614.xz * 2.6f) / vec2(_e617)) + vec2<f32>(((0.35f * _e620) + (3f * _e622)), (((0.22f * _e626) + (1.1f * _e628)) + _e631)));
                let _e635 = noise2_u0028_vf2_u003b((&param_85));
                let _e638 = painted;
                group = mix(1f, (2.4f * smoothstep(0.38f, 0.72f, _e635)), _e638);
                let _e640 = cell_1;
                param_86 = _e640;
                let _e641 = hash21_u0028_vf2_u003b((&param_86));
                let _e642 = rain;
                let _e643 = group;
                let _e645 = curtain;
                let _e648 = off;
                let _e651 = deep;
                if (_e641 < ((_e642 * _e643) * mix(1f, mix(0.55f, (0.5f + (0.8f * _e645)), smoothstep(0f, 0.6f, _e648)), _e651))) {
                    let _e655 = radius;
                    let _e658 = heavy;
                    let _e662 = radius;
                    let _e665 = deep;
                    let _e667 = painted;
                    let _e668 = cell_1;
                    param_87 = (_e668 + vec2(17.3f));
                    let _e671 = hash21_u0028_vf2_u003b((&param_87));
                    real = (mix(((0.0015f + (0.0005f * _e655)) * (1f + (0.5f * _e658))), (0.0017f + (0.0006f * _e662)), _e665) * (1f + (_e667 * (1.6f + (3.4f * _e671)))));
                    let _e677 = real;
                    let _e678 = (*pixelAngle);
                    let _e679 = t_1;
                    let _e682 = width;
                    drawn = min(max(_e677, (_e678 * _e679)), (0.2f * _e682));
                    let _e685 = x_1;
                    let _e688 = cell_1;
                    param_88 = (_e688 + vec2(3.1f));
                    let _e691 = hash21_u0028_vf2_u003b((&param_88));
                    let _e695 = width;
                    let _e697 = drawn;
                    across_2 = ((abs(((fract(_e685) - 0.2f) - (0.6f * _e691))) * _e695) / _e697);
                    let _e699 = streak;
                    let _e700 = cell_1;
                    param_89 = (_e700 + vec2(5.9f));
                    let _e703 = hash21_u0028_vf2_u003b((&param_89));
                    let _e706 = deep;
                    long = (_e699 * mix(1f, (0.6f + (0.8f * _e703)), _e706));
                    let _e709 = y_1;
                    let _e711 = cell_1;
                    param_90 = (_e711 + vec2(7.7f));
                    let _e714 = hash21_u0028_vf2_u003b((&param_90));
                    let _e715 = long;
                    let _e716 = height_1;
                    let _e721 = height_1;
                    let _e723 = long;
                    along = (((fract(_e709) - (_e714 * (1f - (_e715 / _e716)))) * _e721) / _e723);
                    let _e725 = across_2;
                    let _e728 = along;
                    let _e730 = along;
                    let _e735 = real;
                    let _e736 = drawn;
                    a_5 = ((max((1f - _e725), 0f) * clamp(((5f * _e728) * (1f - _e730)), 0f, 1f)) * min((_e735 / _e736), 1f));
                    let _e740 = off;
                    let _e743 = deep;
                    let _e746 = cell_1;
                    param_91 = (_e746 + vec2(11.9f));
                    let _e749 = hash21_u0028_vf2_u003b((&param_91));
                    let _e752 = radius;
                    let _e754 = (*dist);
                    let _e755 = t_1;
                    let _e759 = turn;
                    let _e765 = a_5;
                    a_5 = (_e765 * ((((0.3f * mix(1f, mix(2.4f, 0.85f, sqrt(_e740)), _e743)) * (0.5f + _e749)) * smoothstep(0f, (0.1f * _e752), (_e754 - _e755))) * smoothstep(0.1f, 0.4f, abs((1f - (_e759 / 9f))))));
                    let _e767 = a_5;
                    let _e768 = (_e767 > 0f);
                    phi_4111_ = _e768;
                    if _e768 {
                        let _e769 = p_11;
                        param_92 = _e769;
                        param_93 = 0i;
                        let _e770 = airCover_u0028_vf3_u003b_i1_u003b((&param_92), (&param_93));
                        phi_4111_ = (_e770 <= 0.5f);
                    }
                    let _e773 = phi_4111_;
                    if _e773 {
                        let _e774 = a_5;
                        let _e775 = seen_1;
                        let _e777 = p_11;
                        param_94 = _e777;
                        let _e778 = t_1;
                        param_95 = _e778;
                        let _e779 = (*ray_5);
                        param_96 = _e779;
                        let _e780 = (*l_2);
                        param_97 = _e780;
                        let _e781 = (*time_1);
                        param_98 = _e781;
                        let _e782 = (*tile_2);
                        param_99 = _e782;
                        let _e783 = (*clouds_1);
                        param_100 = _e783;
                        param_101 = 0.6f;
                        let _e784 = dropLight_u0028_vf3_u003b_f1_u003b_vf3_u003b_vf3_u003b_f1_u003b_vi2_u003b_b1_u003b_f1_u003b((&param_94), (&param_95), (&param_96), (&param_97), (&param_98), (&param_99), (&param_100), (&param_101));
                        let _e786 = (*glow_1);
                        (*glow_1) = (_e786 + (_e784 * (_e774 * _e775)));
                    }
                }
            }
            let _e788 = snow;
            let _e789 = (_e788 > 0f);
            phi_4145_ = _e789;
            if _e789 {
                let _e790 = layer_4;
                let _e791 = varied;
                phi_4145_ = (_e790 < select(4i, 6i, (_e791 > 0f)));
            }
            let _e796 = phi_4145_;
            if _e796 {
                fall = 1.4f;
                let _e797 = u_1;
                let _e798 = lean;
                let _e799 = fall;
                x_2 = (_e797 + (_e798 / _e799));
                let _e803 = p_11[1u];
                let _e804 = fall;
                let _e805 = (*time_1);
                y_2 = (_e803 + (_e804 * _e805));
                let _e808 = varied;
                let _e809 = y_2;
                let _e811 = (*time_1);
                let _e814 = seed;
                let _e818 = u_1;
                let _e820 = (*time_1);
                let _e823 = seed;
                let _e830 = x_2;
                x_2 = (_e830 + (_e808 * ((0.32f * sin((((0.9f * _e809) - (0.5f * _e811)) + _e814))) + (0.18f * sin((((1.7f * _e818) + (0.8f * _e820)) + (2f * _e823)))))));
                let _e832 = painted;
                let _e834 = radius;
                grid_1 = (0.35f * (1f + ((0.055f * _e832) * _e834)));
                let _e838 = layer_4;
                near = select(0f, 1f, (_e838 < 2i));
                let _e841 = x_2;
                let _e842 = y_2;
                let _e844 = grid_1;
                let _e848 = seed;
                cell_2 = ((floor((vec2<f32>(_e841, _e842) / vec2(_e844))) + vec2(_e848)) + vec2(41f));
                let _e853 = cell_2;
                param_102 = _e853;
                let _e854 = hash21_u0028_vf2_u003b((&param_102));
                let _e855 = snow;
                let _e856 = near;
                if (_e856 > 0f) {
                    local_20 = 0.3f;
                } else {
                    let _e858 = x_2;
                    let _e859 = y_2;
                    let _e861 = radius;
                    let _e866 = seed;
                    param_103 = ((vec2<f32>(_e858, _e859) / vec2((0.7f + (0.28f * _e861)))) + vec2(_e866));
                    let _e869 = noise2_u0028_vf2_u003b((&param_103));
                    local_20 = (2.6f * smoothstep(0.34f, 0.66f, _e869));
                }
                let _e872 = local_20;
                let _e873 = painted;
                if (_e854 < (_e855 * mix(1f, _e872, _e873))) {
                    let _e877 = x_2;
                    let _e878 = y_2;
                    let _e880 = grid_1;
                    let _e886 = cell_2;
                    param_104 = (_e886 + vec2(1.3f));
                    let _e889 = hash21_u0028_vf2_u003b((&param_104));
                    let _e890 = cell_2;
                    param_105 = (_e890 + vec2(9.1f));
                    let _e893 = hash21_u0028_vf2_u003b((&param_105));
                    let _e897 = grid_1;
                    center = (((floor((vec2<f32>(_e877, _e878) / vec2(_e880))) + vec2(0.2f)) + (vec2<f32>(_e889, _e893) * 0.6f)) * _e897);
                    let _e899 = (*time_1);
                    let _e901 = cell_2;
                    param_106 = (_e901 + vec2(4.4f));
                    let _e904 = hash21_u0028_vf2_u003b((&param_106));
                    let _e910 = center[0u];
                    center[0u] = (_e910 + (0.06f * sin(((_e899 * 1.7f) + (6.28f * _e904)))));
                    let _e913 = cell_2;
                    param_107 = (_e913 + vec2(6.2f));
                    let _e916 = hash21_u0028_vf2_u003b((&param_107));
                    other = _e916;
                    let _e917 = radius;
                    let _e920 = other;
                    let _e922 = other;
                    let _e925 = near;
                    let _e928 = varied;
                    let _e931 = varied;
                    let _e933 = (*pixelAngle);
                    let _e935 = t_1;
                    size_3 = max(((0.012f + (0.004f * _e917)) * mix(1f, ((0.3f + ((1.1f * _e920) * _e922)) + (0.35f * _e925)), _e928)), (((0.7f * _e931) * _e933) * _e935));
                    let _e938 = size_3;
                    let _e939 = grid_1;
                    let _e940 = near;
                    if (_e940 > 0f) {
                        local_21 = 0.085f;
                    } else {
                        let _e942 = other;
                        if (_e942 < 0.5f) {
                            local_22 = 0.05f;
                        } else {
                            let _e944 = other;
                            local_22 = select(0.15f, 0.09f, (_e944 < 0.86f));
                        }
                        let _e947 = local_22;
                        local_21 = _e947;
                    }
                    let _e948 = local_21;
                    let _e950 = (*pixelAngle);
                    let _e951 = t_1;
                    let _e954 = painted;
                    size_3 = mix(_e938, max((_e939 * _e948), (_e950 * _e951)), _e954);
                    let _e956 = x_2;
                    let _e957 = y_2;
                    let _e959 = center;
                    aside = (vec2<f32>(_e956, _e957) - _e959);
                    let _e961 = cell_2;
                    param_108 = (_e961 + vec2(3.7f));
                    let _e964 = hash21_u0028_vf2_u003b((&param_108));
                    let _e966 = (*time_1);
                    let _e967 = cell_2;
                    param_109 = (_e967 + vec2(8.8f));
                    let _e970 = hash21_u0028_vf2_u003b((&param_109));
                    turned = ((6.28f * _e964) + (_e966 * (_e970 - 0.5f)));
                    let _e974 = turned;
                    let _e977 = aside[0u];
                    let _e979 = turned;
                    let _e982 = aside[1u];
                    let _e985 = turned;
                    let _e988 = aside[1u];
                    let _e990 = turned;
                    let _e993 = aside[0u];
                    dab = (vec2<f32>(((cos(_e974) * _e977) + (sin(_e979) * _e982)), ((cos(_e985) * _e988) - (sin(_e990) * _e993))) * vec2<f32>(0.72f, 1.35f));
                    let _e998 = aside;
                    let _e999 = dab;
                    let _e1000 = painted;
                    let _e1004 = size_3;
                    r = (length(mix(_e998, _e999, vec2(_e1000))) / _e1004);
                    let _e1006 = near;
                    let _e1009 = varied;
                    let _e1011 = painted;
                    let _e1013 = r;
                    let _e1016 = near;
                    let _e1019 = varied;
                    let _e1021 = painted;
                    let _e1024 = turn;
                    let _e1025 = fall;
                    a_6 = (((1f - smoothstep(mix(mix(0.5f, (0.35f - (0.35f * _e1006)), _e1009), 0.8f, _e1011), 1f, _e1013)) * mix(mix(0.85f, (0.8f - (0.4f * _e1016)), _e1019), 0.9f, _e1021)) * smoothstep(0.1f, 0.4f, abs((1f - (_e1024 / _e1025)))));
                    let _e1031 = a_6;
                    let _e1032 = (_e1031 > 0f);
                    phi_4450_ = _e1032;
                    if _e1032 {
                        let _e1033 = p_11;
                        param_110 = _e1033;
                        param_111 = 1i;
                        let _e1034 = airCover_u0028_vf3_u003b_i1_u003b((&param_110), (&param_111));
                        phi_4450_ = (_e1034 <= 0.5f);
                    }
                    let _e1037 = phi_4450_;
                    if _e1037 {
                        let _e1038 = a_6;
                        let _e1039 = covered_1;
                        let _e1043 = p_11;
                        param_112 = _e1043;
                        let _e1044 = t_1;
                        param_113 = _e1044;
                        let _e1045 = (*ray_5);
                        param_114 = _e1045;
                        let _e1046 = (*l_2);
                        param_115 = _e1046;
                        let _e1047 = (*time_1);
                        param_116 = _e1047;
                        let _e1048 = (*tile_2);
                        param_117 = _e1048;
                        let _e1049 = (*clouds_1);
                        param_118 = _e1049;
                        param_119 = 1f;
                        let _e1050 = dropLight_u0028_vf3_u003b_f1_u003b_vf3_u003b_vf3_u003b_f1_u003b_vi2_u003b_b1_u003b_f1_u003b((&param_112), (&param_113), (&param_114), (&param_115), (&param_116), (&param_117), (&param_118), (&param_119));
                        let _e1052 = sum_1;
                        sum_1 = (_e1052 + (_e1050 * ((_e1038 * (1f - _e1039)) * 0.9f)));
                        let _e1054 = a_6;
                        let _e1055 = covered_1;
                        let _e1058 = covered_1;
                        covered_1 = (_e1058 + (_e1054 * (1f - _e1055)));
                    }
                }
            }
            continue;
        } else {
            break;
        }
        continuing {
            let _e1060 = layer_4;
            layer_4 = (_e1060 + 1i);
        }
    }
    let _e1062 = sum_1;
    let _e1063 = covered_1;
    return vec4<f32>(_e1062.x, _e1062.y, _e1062.z, _e1063);
}

fn cloudDensity_u0028_vf3_u003b_i1_u003b(p_12: ptr<function, vec3<f32>>, detail: ptr<function, i32>) -> vec2<f32> {
    var h_2: f32;
    var q_5: vec3<f32>;
    var field: f32;
    var place: f32;
    var top: f32;
    var y_3: f32;
    var spread: f32;
    var fold: f32;
    var body: f32;
    var left: f32;
    var local_23: f32;
    var density: f32;

    let _e305 = (*p_12)[1u];
    let _e309 = unnamed_1.fogData[6i][0u];
    let _e314 = unnamed_1.fogData[6i][1u];
    h_2 = ((_e305 - _e309) / _e314);
    let _e316 = h_2;
    let _e318 = h_2;
    if ((_e316 <= 0f) || (_e318 >= 1f)) {
        return vec2<f32>(0f, 0f);
    }
    let _e322 = (*p_12)[0u];
    let _e326 = unnamed_1.fogData[7i][0u];
    let _e329 = (*p_12)[1u];
    let _e333 = unnamed_1.fogData[6i][0u];
    let _e336 = (*p_12)[2u];
    let _e340 = unnamed_1.fogData[7i][1u];
    let _e346 = unnamed_1.fogData[7i][2u];
    q_5 = (vec3<f32>((_e322 - _e326), (_e329 - _e333), (_e336 - _e340)) / vec3(_e346));
    let _e349 = q_5;
    let _e351 = (_e349.xz * 0.23f);
    let _e355 = textureSampleLevel(cloudNoiseTexture, cloudNoiseSampler, vec3<f32>(_e351.x, _e351.y, 0.13f), 0f);
    let _e358 = q_5;
    let _e361 = ((mat2x2<f32>(vec2<f32>(0.8f, 0.6f), vec2<f32>(-0.6f, 0.8f)) * _e358.xz) * 0.57f);
    let _e365 = textureSampleLevel(cloudNoiseTexture, cloudNoiseSampler, vec3<f32>(_e361.x, _e361.y, 0.71f), 0f);
    field = ((0.62f * _e355.w) + (0.38f * _e365.w));
    let _e369 = field;
    let _e373 = unnamed_1.fogData[50i][0u];
    let _e378 = unnamed_1.fogData[50i][1u];
    place = clamp(((_e369 - _e373) * _e378), 0f, 1f);
    let _e381 = place;
    if (_e381 <= 0f) {
        return vec2<f32>(0f, 0f);
    }
    let _e383 = place;
    let _e387 = unnamed_1.fogData[49i][0u];
    top = (0.25f + (_e383 * mix(0.25f, 0.75f, _e387)));
    let _e391 = h_2;
    let _e392 = top;
    y_3 = (_e391 / _e392);
    let _e394 = y_3;
    if (_e394 >= 1f) {
        return vec2<f32>(0f, 0f);
    }
    let _e399 = unnamed_1.fogData[49i][0u];
    let _e401 = h_2;
    spread = (smoothstep(0.55f, 1f, _e399) * smoothstep(0.6f, 0.85f, _e401));
    let _e404 = h_2;
    let _e408 = unnamed_1.fogData[49i][0u];
    let _e413 = unnamed_1.fogData[49i][0u];
    let _e415 = q_5;
    let _e417 = (_e415.xz * 0.9f);
    let _e421 = textureSampleLevel(cloudNoiseTexture, cloudNoiseSampler, vec3<f32>(_e417.x, _e417.y, 0.37f), 0f);
    fold = (_e404 - (((0.1f * _e408) * _e413) * _e421.x));
    let _e425 = place;
    let _e427 = spread;
    let _e428 = place;
    let _e431 = y_3;
    let _e432 = y_3;
    let _e439 = unnamed_1.fogData[49i][0u];
    let _e444 = unnamed_1.fogData[49i][0u];
    let _e447 = fold;
    body = ((mix(sqrt(_e425), 1f, (_e427 * _e428)) * (1f - (_e431 * _e432))) * smoothstep(0f, (0.05f + ((0.12f * _e439) * _e444)), _e447));
    let _e450 = body;
    if (_e450 <= 0.05f) {
        return vec2<f32>(0f, 0f);
    }
    let _e455 = unnamed_1.fogData[49i][1u];
    let _e458 = q_5[1u];
    q_5[1u] = (_e458 - (0.1f * _e455));
    let _e461 = body;
    let _e462 = q_5;
    let _e464 = textureSampleLevel(cloudNoiseTexture, cloudNoiseSampler, (_e462 * 0.62f), 0f);
    left = (_e461 - (0.7f * (1f - _e464.x)));
    let _e469 = left;
    if (_e469 <= 0f) {
        return vec2<f32>(0f, 0f);
    }
    let _e471 = (*detail);
    if (_e471 > 0i) {
        let _e473 = (*detail);
        if (_e473 > 1i) {
            let _e475 = q_5;
            let _e477 = textureSampleLevel(cloudNoiseTexture, cloudNoiseSampler, (_e475 * vec3<f32>(2.3f, 2.7f, 2.3f)), 0f);
            local_23 = (1f - _e477.y);
        } else {
            local_23 = 0.45f;
        }
        let _e480 = local_23;
        let _e482 = left;
        left = (_e482 - (0.3f * _e480));
    }
    let _e487 = unnamed_1.fogData[6i][3u];
    let _e488 = left;
    let _e495 = unnamed_1.fogData[49i][0u];
    let _e498 = h_2;
    density = ((_e487 * clamp((7f * _e488), 0f, 1f)) * mix((0.6f - (0.35f * _e495)), 1f, smoothstep(0f, 0.3f, _e498)));
    let _e502 = density;
    let _e507 = unnamed_1.fogData[6i][3u];
    let _e511 = unnamed_1.fogData[6i][1u];
    let _e513 = top;
    let _e514 = h_2;
    let _e517 = place;
    return vec2<f32>(max(_e502, 0f), (((_e507 * _e511) * (_e513 - _e514)) * _e517));
}

fn cloudPhase_u0028_f1_u003b_f1_u003b(g_3: ptr<function, f32>, c_5: ptr<function, f32>) -> f32 {
    var d_2: f32;

    let _e293 = (*g_3);
    let _e294 = (*g_3);
    let _e297 = (*g_3);
    let _e299 = (*c_5);
    d_2 = ((1f + (_e293 * _e294)) - ((2f * _e297) * _e299));
    let _e302 = (*g_3);
    let _e303 = (*g_3);
    let _e306 = d_2;
    let _e308 = d_2;
    return ((1f - (_e302 * _e303)) / ((12.566371f * _e306) * sqrt(_e308)));
}

fn marchClouds_u0028_vf3_u003b_vf3_u003b_vf2_u003b_f1_u003b(eye_1: ptr<function, vec3<f32>>, ray_6: ptr<function, vec3<f32>>, span: ptr<function, vec2<f32>>, offset_1: ptr<function, f32>) -> vec4<f32> {
    var l_3: vec3<f32>;
    var local_24: vec3<f32>;
    var steps: f32;
    var facing: f32;
    var sun_1: vec3<f32>;
    var local_25: vec3<f32>;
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
    var param_120: f32;
    var param_121: f32;
    var param_122: f32;
    var param_123: f32;
    var param_124: f32;
    var param_125: f32;
    var param_126: f32;
    var param_127: f32;
    var k_2: i32;
    var dt: f32;
    var p_13: vec3<f32>;
    var param_128: vec3<f32>;
    var param_129: i32;
    var here: vec2<f32>;
    var param_130: vec3<f32>;
    var param_131: i32;
    var density_1: f32;
    var local_26: i32;
    var depth_2: f32;
    var at_7: f32;
    var stride: f32;
    var n_3: i32;
    var param_132: vec3<f32>;
    var param_133: i32;
    var beam: vec3<f32>;
    var lit_2: vec3<f32>;
    var pass_: f32;
    var share_2: f32;
    var cover_1: f32;
    var away: f32;
    var seen_2: f32;

    let _e343 = unnamed_1.fogData[1i];
    let _e347 = unnamed_1.fogData[1i];
    if (dot(_e343.xyz, _e347.xyz) > 0.000000000001f) {
        let _e353 = unnamed_1.fogData[1i];
        local_24 = normalize(_e353.xyz);
    } else {
        local_24 = vec3<f32>(0f, 0f, 0f);
    }
    let _e356 = local_24;
    l_3 = _e356;
    let _e360 = unnamed_1.fogData[4i][2u];
    steps = floor((24f + (2f * _e360)));
    let _e364 = (*ray_6);
    let _e365 = l_3;
    facing = dot(_e364, _e365);
    let _e368 = l_3[1u];
    if (_e368 > 0f) {
        let _e373 = unnamed_1.fogData[4i][0u];
        let _e377 = unnamed_1.fogData[48i];
        let _e381 = l_3[1u];
        local_25 = ((_e377.xyz * (3.1415927f * _e373)) * smoothstep(0f, 0.02f, _e381));
    } else {
        local_25 = vec3<f32>(0f, 0f, 0f);
    }
    let _e384 = local_25;
    sun_1 = _e384;
    let _e386 = (*span)[1u];
    let _e388 = (*span)[0u];
    reach = (_e386 - _e388);
    let _e391 = (*span)[1u];
    let _e393 = (*span)[0u];
    let _e395 = (*span)[1u];
    ratio_1 = clamp((_e391 / max(_e393, (0.02f * _e395))), 1.01f, 50f);
    let _e401 = (*span)[0u];
    let _e402 = reach;
    let _e403 = ratio_1;
    behind = (_e401 - (_e402 / (_e403 - 1f)));
    let _e407 = ratio_1;
    let _e408 = steps;
    grow = (pow(_e407, (1f / _e408)) - 1f);
    let _e413 = (*span)[0u];
    let _e414 = (*offset_1);
    let _e416 = (*span)[0u];
    let _e417 = behind;
    let _e420 = grow;
    t_2 = (_e413 + ((_e414 * (_e416 - _e417)) * _e420));
    inside_3 = 0i;
    light_1 = vec3<f32>(0f, 0f, 0f);
    clear = 1f;
    far = 0f;
    param_120 = 0.78f;
    let _e423 = facing;
    param_121 = _e423;
    let _e424 = cloudPhase_u0028_f1_u003b_f1_u003b((&param_120), (&param_121));
    param_122 = -0.25f;
    let _e426 = facing;
    param_123 = _e426;
    let _e427 = cloudPhase_u0028_f1_u003b_f1_u003b((&param_122), (&param_123));
    param_124 = 0.4f;
    let _e430 = facing;
    param_125 = _e430;
    let _e431 = cloudPhase_u0028_f1_u003b_f1_u003b((&param_124), (&param_125));
    param_126 = -0.12f;
    let _e433 = facing;
    param_127 = _e433;
    let _e434 = cloudPhase_u0028_f1_u003b_f1_u003b((&param_126), (&param_127));
    round_ = vec3<f32>(((0.68f * _e424) + (0.32f * _e427)), ((0.68f * _e431) + (0.32f * _e434)), 0.07957747f);
    k_2 = 0i;
    loop {
        let _e438 = k_2;
        if (_e438 < 640i) {
            let _e440 = t_2;
            let _e442 = (*span)[1u];
            let _e444 = clear;
            if ((_e440 >= _e442) || (_e444 < 0.01f)) {
                break;
            }
            let _e447 = t_2;
            let _e448 = behind;
            let _e450 = grow;
            dt = ((_e447 - _e448) * _e450);
            let _e452 = (*eye_1);
            let _e453 = (*ray_6);
            let _e454 = t_2;
            p_13 = (_e452 + (_e453 * _e454));
            let _e457 = inside_3;
            if (_e457 == 0i) {
                let _e459 = p_13;
                param_128 = _e459;
                param_129 = 0i;
                let _e460 = cloudDensity_u0028_vf3_u003b_i1_u003b((&param_128), (&param_129));
                if (_e460.x <= 0f) {
                    let _e463 = dt;
                    let _e464 = t_2;
                    t_2 = (_e464 + _e463);
                } else {
                    inside_3 = 8i;
                    let _e466 = t_2;
                    let _e467 = dt;
                    let _e471 = (*span)[0u];
                    let _e472 = (*offset_1);
                    let _e474 = dt;
                    t_2 = max((_e466 - (0.75f * _e467)), (_e471 + ((_e472 * 0.25f) * _e474)));
                }
                continue;
            }
            let _e478 = dt;
            let _e481 = (*span)[1u];
            let _e482 = t_2;
            dt = min((0.25f * _e478), (_e481 - _e482));
            let _e485 = t_2;
            let _e486 = behind;
            let _e489 = grow;
            let _e491 = t_2;
            t_2 = (_e491 + ((0.25f * (_e485 - _e486)) * _e489));
            let _e493 = p_13;
            param_130 = _e493;
            param_131 = 2i;
            let _e494 = cloudDensity_u0028_vf3_u003b_i1_u003b((&param_130), (&param_131));
            here = _e494;
            let _e496 = here[0u];
            density_1 = _e496;
            let _e497 = density_1;
            if (_e497 > 0f) {
                local_26 = 8i;
            } else {
                let _e499 = inside_3;
                local_26 = (_e499 - 1i);
            }
            let _e501 = local_26;
            inside_3 = _e501;
            let _e502 = density_1;
            if (_e502 <= 0f) {
                continue;
            }
            depth_2 = 0f;
            at_7 = 0f;
            let _e507 = unnamed_1.fogData[6i][1u];
            stride = (0.035f * _e507);
            let _e510 = sun_1[0u];
            let _e512 = sun_1[1u];
            let _e515 = sun_1[2u];
            if (((_e510 + _e512) + _e515) > 0f) {
                n_3 = 0i;
                loop {
                    let _e518 = n_3;
                    if (_e518 < 6i) {
                        let _e520 = p_13;
                        let _e521 = l_3;
                        let _e522 = at_7;
                        let _e523 = stride;
                        let _e528 = n_3;
                        param_132 = (_e520 + (_e521 * (_e522 + (0.5f * _e523))));
                        param_133 = select(1i, 2i, (_e528 < 2i));
                        let _e531 = cloudDensity_u0028_vf3_u003b_i1_u003b((&param_132), (&param_133));
                        let _e533 = stride;
                        let _e535 = depth_2;
                        depth_2 = (_e535 + (_e531.x * _e533));
                        let _e537 = stride;
                        let _e538 = at_7;
                        at_7 = (_e538 + _e537);
                        let _e540 = stride;
                        stride = (_e540 * 1.75f);
                        continue;
                    } else {
                        break;
                    }
                    continuing {
                        let _e542 = n_3;
                        n_3 = (_e542 + 1i);
                    }
                }
            }
            let _e544 = depth_2;
            beam = (exp((vec3<f32>(1f, 0.3f, 0.08f) * -(_e544))) * vec3<f32>(0.8f, 0.75f, 0.55f));
            let _e549 = sun_1;
            let _e550 = beam;
            let _e551 = round_;
            lit_2 = (_e549 * dot(_e550, _e551));
            let _e556 = unnamed_1.fogData[5i];
            let _e560 = unnamed_1.fogData[52i];
            let _e564 = here[1u];
            let _e570 = lit_2;
            lit_2 = (_e570 + ((_e556.xyz + _e560.xyz) * (0.3f + (1.2f / (1f + (0.11f * _e564))))));
            let _e572 = density_1;
            let _e574 = dt;
            pass_ = exp((-(_e572) * _e574));
            let _e577 = clear;
            let _e578 = pass_;
            share_2 = (_e577 * (1f - _e578));
            let _e581 = share_2;
            let _e582 = lit_2;
            let _e584 = light_1;
            light_1 = (_e584 + (_e582 * _e581));
            let _e586 = share_2;
            let _e587 = p_13;
            let _e588 = (*eye_1);
            let _e591 = far;
            far = (_e591 + (_e586 * distance(_e587, _e588)));
            let _e593 = pass_;
            let _e594 = clear;
            clear = (_e594 * _e593);
            continue;
        } else {
            break;
        }
        continuing {
            let _e596 = k_2;
            k_2 = (_e596 + 1i);
        }
    }
    let _e598 = clear;
    cover_1 = (1f - _e598);
    let _e600 = cover_1;
    if (_e600 < 0.0001f) {
        return vec4<f32>(0f, 0f, 0f, 1f);
    }
    let _e602 = far;
    let _e603 = cover_1;
    let _e608 = unnamed_1.fogData[49i][2u];
    away = ((_e602 / _e603) / _e608);
    let _e610 = away;
    let _e612 = away;
    let _e615 = away;
    seen_2 = (exp(((-6f * _e610) * _e612)) * (1f - smoothstep(0.75f, 1f, _e615)));
    let _e619 = light_1;
    let _e620 = seen_2;
    let _e621 = (_e619 * _e620);
    let _e622 = cover_1;
    let _e623 = seen_2;
    return vec4<f32>(_e621.x, _e621.y, _e621.z, (1f - (_e622 * _e623)));
}

fn cloudPicture_u0028_vf2_u003b(uv_5: ptr<function, vec2<f32>>) -> vec4<f32> {
    var size_4: vec2<f32>;
    var at_8: vec2<f32>;
    var f_5: vec2<f32>;
    var g_4: vec2<f32>;
    var a_7: vec2<f32>;
    var b_2: vec2<f32>;
    var d_3: vec2<f32>;
    var c_6: vec2<f32>;
    var low: vec2<f32>;
    var high: vec2<f32>;
    var first_3: vec2<f32>;
    var second: vec2<f32>;

    let _e303 = textureDimensions(cloudImageTexture, 0i);
    size_4 = vec2<f32>(vec2<i32>(_e303));
    let _e306 = (*uv_5);
    let _e307 = size_4;
    at_8 = ((_e306 * _e307) - vec2(0.5f));
    let _e311 = at_8;
    f_5 = fract(_e311);
    let _e313 = f_5;
    let _e314 = at_8;
    at_8 = (_e314 - _e313);
    let _e316 = f_5;
    g_4 = (vec2(1f) - _e316);
    let _e319 = g_4;
    let _e320 = g_4;
    let _e322 = g_4;
    a_7 = (((_e319 * _e320) * _e322) / vec2(6f));
    let _e326 = f_5;
    let _e328 = f_5;
    let _e330 = f_5;
    b_2 = (vec2(0.6666667f) - (((_e326 * 0.5f) * _e328) * (vec2(2f) - _e330)));
    let _e336 = f_5;
    let _e337 = f_5;
    let _e339 = f_5;
    d_3 = (((_e336 * _e337) * _e339) / vec2(6f));
    let _e343 = a_7;
    let _e346 = b_2;
    let _e348 = d_3;
    c_6 = (((vec2(1f) - _e343) - _e346) - _e348);
    let _e350 = a_7;
    let _e351 = b_2;
    low = (_e350 + _e351);
    let _e353 = c_6;
    let _e354 = d_3;
    high = (_e353 + _e354);
    let _e356 = at_8;
    let _e359 = b_2;
    let _e360 = low;
    let _e363 = size_4;
    first_3 = (((_e356 - vec2(0.5f)) + (_e359 / _e360)) / _e363);
    let _e365 = at_8;
    let _e368 = d_3;
    let _e369 = high;
    let _e372 = size_4;
    second = (((_e365 + vec2(1.5f)) + (_e368 / _e369)) / _e372);
    let _e375 = low[1u];
    let _e377 = low[0u];
    let _e378 = first_3;
    let _e379 = textureSampleLevel(cloudImageTexture, cloudImageSampler, _e378, 0f);
    let _e382 = high[0u];
    let _e384 = second[0u];
    let _e386 = first_3[1u];
    let _e388 = textureSampleLevel(cloudImageTexture, cloudImageSampler, vec2<f32>(_e384, _e386), 0f);
    let _e393 = high[1u];
    let _e395 = low[0u];
    let _e397 = first_3[0u];
    let _e399 = second[1u];
    let _e401 = textureSampleLevel(cloudImageTexture, cloudImageSampler, vec2<f32>(_e397, _e399), 0f);
    let _e404 = high[0u];
    let _e405 = second;
    let _e406 = textureSampleLevel(cloudImageTexture, cloudImageSampler, _e405, 0f);
    return ((((_e379 * _e377) + (_e388 * _e382)) * _e375) + (((_e401 * _e395) + (_e406 * _e404)) * _e393));
}

fn cloudStrokes_u0028_vf2_u003b_vf3_u003b_vf3_u003b_vf3_u003b(uv_6: ptr<function, vec2<f32>>, ray_7: ptr<function, vec3<f32>>, right: ptr<function, vec3<f32>>, down: ptr<function, vec3<f32>>) -> vec4<f32> {
    var up_1: f32;
    var round_1: f32;
    var best: f32;
    var middle: vec2<f32>;
    var tone: vec4<f32>;
    var pass_1: i32;
    var high_1: f32;
    var row: f32;
    var y_4: i32;
    var line: f32;
    var level: f32;
    var count_3: f32;
    var step_: f32;
    var column_1: f32;
    var x_3: i32;
    var which: f32;
    var cell_3: vec2<f32>;
    var a_8: f32;
    var param_134: vec2<f32>;
    var b_3: f32;
    var param_135: vec2<f32>;
    var order: f32;
    var param_136: vec2<f32>;
    var az: f32;
    var el: f32;
    var to: vec3<f32>;
    var side_4: vec3<f32>;
    var d_4: vec2<f32>;
    var turn_1: f32;
    var param_137: vec2<f32>;
    var cs: f32;
    var sn: f32;
    var end: f32;
    var param_138: vec2<f32>;
    var cloud: vec4<f32>;
    var param_139: vec2<f32>;
    var param_140: vec2<f32>;
    var hair: f32;
    var param_141: vec2<f32>;
    var cover_2: f32;
    var covers: f32;
    var weigh: vec3<f32>;
    var full: f32;
    var shade: f32;
    var phi_7696_: bool;
    var phi_7842_: bool;

    let _e339 = (*ray_7)[1u];
    up_1 = asin(clamp(_e339, -1f, 1f));
    let _e343 = (*ray_7)[2u];
    let _e345 = (*ray_7)[0u];
    round_1 = atan2(_e343, _e345);
    best = -1f;
    let _e347 = (*uv_6);
    middle = _e347;
    tone = vec4<f32>(0f, 0f, 0f, 0f);
    pass_1 = 1i;
    loop {
        let _e348 = pass_1;
        let _e350 = best;
        if ((_e348 >= 0i) && (_e350 < 0f)) {
            let _e356 = unnamed_1.fogData[50i][2u];
            let _e357 = pass_1;
            high_1 = (_e356 * select(1f, 1.7f, (_e357 == 0i)));
            let _e361 = up_1;
            let _e362 = high_1;
            row = floor((_e361 / _e362));
            y_4 = -1i;
            loop {
                let _e365 = y_4;
                if (_e365 <= 1i) {
                    let _e367 = row;
                    let _e368 = y_4;
                    line = (_e367 + f32(_e368));
                    let _e371 = line;
                    let _e373 = high_1;
                    level = ((_e371 + 0.5f) * _e373);
                    let _e375 = level;
                    let _e379 = high_1;
                    count_3 = max(floor(((6.2831855f * max(cos(_e375), 0.02f)) / (1.9f * _e379))), 3f);
                    let _e384 = count_3;
                    step_ = (6.2831855f / _e384);
                    let _e386 = round_1;
                    let _e388 = step_;
                    column_1 = floor(((_e386 + 3.1415927f) / _e388));
                    x_3 = -1i;
                    loop {
                        let _e391 = x_3;
                        if (_e391 <= 1i) {
                            let _e393 = column_1;
                            let _e394 = x_3;
                            let _e396 = (_e393 + f32(_e394));
                            let _e397 = count_3;
                            which = (_e396 - (floor((_e396 / _e397)) * _e397));
                            let _e402 = which;
                            let _e403 = line;
                            let _e404 = pass_1;
                            cell_3 = vec2<f32>(_e402, (_e403 + (173f * f32(_e404))));
                            let _e409 = cell_3;
                            param_134 = (_e409 + vec2(3.7f));
                            let _e412 = hash21_u0028_vf2_u003b((&param_134));
                            a_8 = _e412;
                            let _e413 = cell_3;
                            param_135 = ((_e413 * 1.7f) + vec2(91.3f));
                            let _e417 = hash21_u0028_vf2_u003b((&param_135));
                            b_3 = _e417;
                            let _e418 = cell_3;
                            param_136 = (_e418 + vec2(517.1f));
                            let _e421 = hash21_u0028_vf2_u003b((&param_136));
                            order = _e421;
                            let _e422 = order;
                            let _e423 = best;
                            let _e424 = (_e422 <= _e423);
                            phi_7696_ = _e424;
                            if !(_e424) {
                                let _e426 = pass_1;
                                let _e428 = a_8;
                                phi_7696_ = ((_e426 == 1i) && (_e428 > 0.62f));
                            }
                            let _e432 = phi_7696_;
                            if _e432 {
                                continue;
                            }
                            let _e433 = which;
                            let _e435 = a_8;
                            let _e439 = step_;
                            az = ((((_e433 + 0.5f) + (0.5f * (_e435 - 0.5f))) * _e439) - 3.1415927f);
                            let _e442 = level;
                            let _e443 = b_3;
                            let _e446 = high_1;
                            el = (_e442 + ((0.6f * (_e443 - 0.5f)) * _e446));
                            let _e449 = el;
                            let _e451 = az;
                            let _e454 = el;
                            let _e456 = el;
                            let _e458 = az;
                            let _e462 = (*ray_7);
                            to = (vec3<f32>((cos(_e449) * cos(_e451)), sin(_e454), (cos(_e456) * sin(_e458))) - _e462);
                            let _e465 = (*ray_7)[2u];
                            let _e468 = (*ray_7)[0u];
                            side_4 = normalize((vec3<f32>(-(_e465), 0f, _e468) + vec3<f32>(0.00001f, 0f, 0f)));
                            let _e472 = to;
                            let _e473 = side_4;
                            let _e475 = to;
                            let _e476 = side_4;
                            let _e477 = (*ray_7);
                            d_4 = -(vec2<f32>(dot(_e472, _e473), dot(_e475, cross(_e476, _e477))));
                            let _e482 = cell_3;
                            param_137 = (_e482 + vec2(41f));
                            let _e485 = hash21_u0028_vf2_u003b((&param_137));
                            turn_1 = (2.2f * (_e485 - 0.5f));
                            let _e488 = turn_1;
                            cs = cos(_e488);
                            let _e490 = turn_1;
                            sn = sin(_e490);
                            let _e492 = cs;
                            let _e494 = d_4[0u];
                            let _e496 = sn;
                            let _e498 = d_4[1u];
                            let _e501 = cs;
                            let _e503 = d_4[1u];
                            let _e505 = sn;
                            let _e507 = d_4[0u];
                            let _e511 = high_1;
                            d_4 = (vec2<f32>(((_e492 * _e494) + (_e496 * _e498)), ((_e501 * _e503) - (_e505 * _e507))) / (vec2<f32>(1.75f, 0.8f) * _e511));
                            let _e514 = a_8;
                            let _e518 = d_4[0u];
                            let _e521 = d_4[0u];
                            let _e525 = d_4[1u];
                            d_4[1u] = (_e525 + ((((0.22f * (_e514 - 0.5f)) * _e518) * _e521) * 4f));
                            let _e529 = d_4[1u];
                            let _e531 = a_8;
                            let _e534 = b_3;
                            param_138 = vec2<f32>(((_e529 * 6f) + (_e531 * 40f)), (_e534 * 20f));
                            let _e537 = noise2_u0028_vf2_u003b((&param_138));
                            end = (1f - (0.32f * _e537));
                            let _e541 = d_4[1u];
                            let _e544 = d_4[0u];
                            let _e547 = d_4[0u];
                            let _e550 = (abs(_e541) > (1f - ((0.35f * _e544) * _e547)));
                            phi_7842_ = _e550;
                            if !(_e550) {
                                let _e553 = d_4[0u];
                                let _e555 = end;
                                phi_7842_ = (abs(_e553) > _e555);
                            }
                            let _e558 = phi_7842_;
                            if _e558 {
                                continue;
                            }
                            let _e559 = order;
                            best = _e559;
                            let _e560 = (*uv_6);
                            let _e561 = to;
                            let _e562 = (*right);
                            let _e564 = (*right);
                            let _e565 = (*right);
                            let _e568 = to;
                            let _e569 = (*down);
                            let _e571 = (*down);
                            let _e572 = (*down);
                            middle = (_e560 + vec2<f32>((dot(_e561, _e562) / dot(_e564, _e565)), (dot(_e568, _e569) / dot(_e571, _e572))));
                            let _e577 = a_8;
                            let _e578 = b_3;
                            let _e579 = d_4;
                            tone = vec4<f32>(_e577, _e578, _e579.x, _e579.y);
                            continue;
                        } else {
                            break;
                        }
                        continuing {
                            let _e583 = x_3;
                            x_3 = (_e583 + 1i);
                        }
                    }
                    continue;
                } else {
                    break;
                }
                continuing {
                    let _e585 = y_4;
                    y_4 = (_e585 + 1i);
                }
            }
            continue;
        } else {
            break;
        }
        continuing {
            let _e587 = pass_1;
            pass_1 = (_e587 - 1i);
        }
    }
    let _e589 = middle;
    param_139 = clamp(_e589, vec2<f32>(0f, 0f), vec2<f32>(1f, 1f));
    let _e591 = cloudPicture_u0028_vf2_u003b((&param_139));
    cloud = _e591;
    let _e593 = cloud[3u];
    if (_e593 < 0f) {
        let _e595 = (*uv_6);
        param_140 = _e595;
        let _e596 = cloudPicture_u0028_vf2_u003b((&param_140));
        return _e596;
    }
    let _e597 = best;
    if (_e597 < 0f) {
        let _e599 = cloud;
        return _e599;
    }
    let _e601 = tone[3u];
    let _e604 = tone[0u];
    let _e608 = tone[2u];
    let _e611 = tone[1u];
    param_141 = vec2<f32>(((_e601 * 7f) + (_e604 * 50f)), ((_e608 * 1.4f) + (_e611 * 9f)));
    let _e615 = noise2_u0028_vf2_u003b((&param_141));
    hair = (_e615 - 0.5f);
    let _e618 = cloud[3u];
    cover_2 = (1f - _e618);
    let _e620 = cover_2;
    if (_e620 < 0.001f) {
        return vec4<f32>(0f, 0f, 0f, 1f);
    }
    let _e622 = cover_2;
    covers = smoothstep(0.22f, 0.72f, _e622);
    let _e624 = cloud;
    let _e626 = covers;
    let _e628 = cover_2;
    let _e630 = ((_e624.xyz * _e626) / vec3(_e628));
    let _e631 = covers;
    cloud = vec4<f32>(_e630.x, _e630.y, _e630.z, (1f - _e631));
    weigh = vec3<f32>(0.2126f, 0.7152f, 0.0722f);
    let _e640 = unnamed_1.fogData[4i][0u];
    let _e644 = unnamed_1.fogData[48i];
    let _e649 = unnamed_1.fogData[5i];
    let _e653 = weigh;
    full = dot(((_e644.xyz * (0.55f * _e640)) + (_e649.xyz * 1.2f)), _e653);
    let _e655 = cloud;
    let _e657 = weigh;
    let _e659 = covers;
    let _e660 = full;
    shade = (1f - smoothstep(0.25f, 0.85f, (dot(_e655.xyz, _e657) / max((_e659 * _e660), 0.000001f))));
    let _e666 = shade;
    let _e669 = cloud;
    let _e671 = (_e669.xyz * mix(vec3<f32>(1.04f, 1.01f, 0.97f), vec3<f32>(0.62f, 0.73f, 1f), vec3(_e666)));
    cloud[0u] = _e671.x;
    cloud[1u] = _e671.y;
    cloud[2u] = _e671.z;
    let _e679 = tone[0u];
    let _e683 = hair;
    let _e687 = tone[1u];
    let _e691 = cloud;
    let _e693 = (_e691.xyz * (mix(vec3<f32>(1.05f, 1f, 0.94f), vec3<f32>(0.95f, 1f, 1.06f), vec3(_e687)) * ((1f + (0.16f * (_e679 - 0.5f))) + (0.12f * _e683))));
    cloud[0u] = _e693.x;
    cloud[1u] = _e693.y;
    cloud[2u] = _e693.z;
    let _e700 = cloud;
    return _e700;
}

fn cloudSpan_u0028_vf3_u003b_vf3_u003b(eye_2: ptr<function, vec3<f32>>, ray_8: ptr<function, vec3<f32>>) -> vec2<f32> {
    var low_1: f32;
    var high_2: f32;
    var local_27: vec2<f32>;
    var a_9: f32;
    var b_4: f32;

    let _e300 = unnamed_1.fogData[6i][0u];
    let _e302 = (*eye_2)[1u];
    low_1 = (_e300 - _e302);
    let _e304 = low_1;
    let _e308 = unnamed_1.fogData[6i][1u];
    high_2 = (_e304 + _e308);
    let _e311 = (*ray_8)[1u];
    if (abs(_e311) < 0.00001f) {
        let _e314 = low_1;
        let _e316 = high_2;
        if ((_e314 < 0f) && (_e316 > 0f)) {
            let _e322 = unnamed_1.fogData[49i][2u];
            local_27 = vec2<f32>(0f, _e322);
        } else {
            local_27 = vec2<f32>(0f, 0f);
        }
        let _e324 = local_27;
        return _e324;
    }
    let _e325 = low_1;
    let _e327 = (*ray_8)[1u];
    a_9 = (_e325 / _e327);
    let _e329 = high_2;
    let _e331 = (*ray_8)[1u];
    b_4 = (_e329 / _e331);
    let _e333 = a_9;
    let _e334 = b_4;
    let _e337 = a_9;
    let _e338 = b_4;
    let _e343 = unnamed_1.fogData[49i][2u];
    return vec2<f32>(max(min(_e333, _e334), 0f), min(max(_e337, _e338), _e343));
}

fn turn_u0028_vf4_u003b_vf3_u003b(q_6: ptr<function, vec4<f32>>, v_1: ptr<function, vec3<f32>>) -> vec3<f32> {
    let _e292 = (*v_1);
    let _e293 = (*q_6);
    let _e295 = (*q_6);
    let _e297 = (*v_1);
    let _e300 = (*q_6)[3u];
    let _e301 = (*v_1);
    return (_e292 + (cross(_e293.xyz, (cross(_e295.xyz, _e297) + (_e301 * _e300))) * 2f));
}

fn volumeDensity_u0028_i1_u003b_vf3_u003b_f1_u003b(v_2: ptr<function, i32>, p_14: ptr<function, vec3<f32>>, time_2: ptr<function, f32>) -> f32 {
    var sphere: vec4<f32>;
    var motion: vec4<f32>;
    var box: vec4<f32>;
    var local_28: vec3<f32>;
    var r2_1: f32;
    var density_2: f32;
    var inside_4: vec3<f32>;
    var param_142: vec4<f32>;
    var param_143: vec3<f32>;
    var edge_2: vec3<f32>;
    var w: vec3<f32>;
    var billow: f32;
    var param_144: vec2<f32>;
    var param_145: vec2<f32>;

    let _e307 = (*v_2);
    let _e313 = unnamed_1.fogData[((8i + (5i * _e307)) + 0i)];
    sphere = _e313;
    let _e314 = (*v_2);
    let _e320 = unnamed_1.fogData[((8i + (5i * _e314)) + 2i)];
    motion = _e320;
    let _e321 = (*v_2);
    let _e327 = unnamed_1.fogData[((8i + (5i * _e321)) + 4i)];
    box = _e327;
    let _e328 = (*p_14);
    let _e329 = sphere;
    local_28 = (_e328 - _e329.xyz);
    let _e332 = local_28;
    let _e333 = local_28;
    let _e336 = sphere[3u];
    let _e338 = sphere[3u];
    r2_1 = (dot(_e332, _e333) / (_e336 * _e338));
    let _e341 = (*v_2);
    let _e348 = unnamed_1.fogData[((8i + (5i * _e341)) + 1i)][3u];
    density_2 = _e348;
    let _e349 = r2_1;
    let _e351 = density_2;
    if ((_e349 >= 1f) || (_e351 <= 0f)) {
        return 0f;
    }
    let _e355 = box[0u];
    if (_e355 > 0f) {
        let _e357 = box;
        let _e359 = (*v_2);
        let _e365 = unnamed_1.fogData[((8i + (5i * _e359)) + 3i)];
        param_142 = _e365;
        let _e366 = local_28;
        param_143 = _e366;
        let _e367 = turn_u0028_vf4_u003b_vf3_u003b((&param_142), (&param_143));
        inside_4 = (_e357.xyz - abs(_e367));
        let _e370 = inside_4;
        if any((_e370 <= vec3<f32>(0f, 0f, 0f))) {
            return 0f;
        }
        let _e373 = box;
        let _e376 = box[3u];
        let _e381 = inside_4;
        edge_2 = smoothstep(vec3<f32>(0f, 0f, 0f), max(min(_e373.xyz, vec3(_e376)), vec3(0.000001f)), _e381);
        let _e384 = edge_2[0u];
        let _e386 = edge_2[1u];
        let _e389 = edge_2[2u];
        let _e391 = density_2;
        density_2 = (_e391 * ((_e384 * _e386) * _e389));
    } else {
        let _e393 = r2_1;
        let _e395 = r2_1;
        let _e398 = density_2;
        density_2 = (_e398 * ((1f - _e393) * (1f - _e395)));
    }
    let _e401 = motion[3u];
    if (_e401 > 0f) {
        let _e403 = local_28;
        let _e404 = motion;
        let _e406 = (*time_2);
        let _e410 = sphere[3u];
        w = ((_e403 - (_e404.xyz * _e406)) * (3f / _e410));
        let _e413 = w;
        param_144 = (_e413.xz + vec2(1.7f));
        let _e417 = noise2_u0028_vf2_u003b((&param_144));
        let _e418 = w;
        param_145 = ((_e418.xy * 1.3f) + vec2(4.1f));
        let _e423 = noise2_u0028_vf2_u003b((&param_145));
        billow = (0.5f * (_e417 + _e423));
        let _e426 = billow;
        let _e430 = motion[3u];
        let _e432 = density_2;
        density_2 = (_e432 * mix(1f, (0.3f + (1.4f * _e426)), _e430));
    }
    let _e434 = density_2;
    return _e434;
}

fn hash31_u0028_vf3_u003b(p_15: ptr<function, vec3<f32>>) -> f32 {
    let _e291 = (*p_15);
    (*p_15) = fract((_e291 * vec3<f32>(0.1031f, 0.103f, 0.0973f)));
    let _e294 = (*p_15);
    let _e295 = (*p_15);
    let _e300 = (*p_15);
    (*p_15) = (_e300 + vec3(dot(_e294, (_e295.yzx + vec3(33.33f)))));
    let _e304 = (*p_15)[0u];
    let _e306 = (*p_15)[1u];
    let _e309 = (*p_15)[2u];
    return fract(((_e304 + _e306) * _e309));
}

fn noise3_u0028_vf3_u003b(p_16: ptr<function, vec3<f32>>) -> f32 {
    var q_7: vec3<f32>;
    var f_6: vec3<f32>;
    var low_2: vec4<f32>;
    var param_146: vec3<f32>;
    var param_147: vec3<f32>;
    var param_148: vec3<f32>;
    var param_149: vec3<f32>;
    var high_3: vec4<f32>;
    var param_150: vec3<f32>;
    var param_151: vec3<f32>;
    var param_152: vec3<f32>;
    var param_153: vec3<f32>;
    var c_7: vec4<f32>;

    let _e304 = (*p_16);
    q_7 = floor(_e304);
    let _e306 = (*p_16);
    f_6 = fract(_e306);
    let _e308 = f_6;
    let _e309 = f_6;
    let _e311 = f_6;
    f_6 = ((_e308 * _e309) * (vec3(3f) - (_e311 * 2f)));
    let _e316 = q_7;
    param_146 = _e316;
    let _e317 = hash31_u0028_vf3_u003b((&param_146));
    let _e318 = q_7;
    param_147 = (_e318 + vec3<f32>(1f, 0f, 0f));
    let _e320 = hash31_u0028_vf3_u003b((&param_147));
    let _e321 = q_7;
    param_148 = (_e321 + vec3<f32>(0f, 1f, 0f));
    let _e323 = hash31_u0028_vf3_u003b((&param_148));
    let _e324 = q_7;
    param_149 = (_e324 + vec3<f32>(1f, 1f, 0f));
    let _e326 = hash31_u0028_vf3_u003b((&param_149));
    low_2 = vec4<f32>(_e317, _e320, _e323, _e326);
    let _e328 = q_7;
    param_150 = (_e328 + vec3<f32>(0f, 0f, 1f));
    let _e330 = hash31_u0028_vf3_u003b((&param_150));
    let _e331 = q_7;
    param_151 = (_e331 + vec3<f32>(1f, 0f, 1f));
    let _e333 = hash31_u0028_vf3_u003b((&param_151));
    let _e334 = q_7;
    param_152 = (_e334 + vec3<f32>(0f, 1f, 1f));
    let _e336 = hash31_u0028_vf3_u003b((&param_152));
    let _e337 = q_7;
    param_153 = (_e337 + vec3<f32>(1f, 1f, 1f));
    let _e339 = hash31_u0028_vf3_u003b((&param_153));
    high_3 = vec4<f32>(_e330, _e333, _e336, _e339);
    let _e341 = low_2;
    let _e342 = high_3;
    let _e344 = f_6[2u];
    c_7 = mix(_e341, _e342, vec4(_e344));
    let _e348 = c_7[0u];
    let _e350 = c_7[1u];
    let _e352 = f_6[0u];
    let _e355 = c_7[2u];
    let _e357 = c_7[3u];
    let _e359 = f_6[0u];
    let _e362 = f_6[1u];
    return mix(mix(_e348, _e350, _e352), mix(_e355, _e357, _e359), _e362);
}

fn mistPoint_u0028_vi2_u003b(at_9: ptr<function, vec2<i32>>) -> vec2<f32> {
    var pair: vec4<f32>;
    var local_29: vec2<f32>;

    let _e296 = unnamed_1.fogData[53i][3u];
    let _e299 = (*at_9)[0u];
    let _e304 = (*at_9)[1u];
    let _e306 = textureLoad(localLightDataTexture, vec2<i32>((i32(_e296) + (_e299 >> u32(1i))), _e304), 0i);
    pair = _e306;
    let _e308 = (*at_9)[0u];
    if ((_e308 & 1i) == 0i) {
        let _e311 = pair;
        local_29 = _e311.xy;
    } else {
        let _e313 = pair;
        local_29 = _e313.zw;
    }
    let _e315 = local_29;
    return _e315;
}

fn mistAt_u0028_vf2_u003b(p_17: ptr<function, vec2<f32>>) -> vec2<f32> {
    var at_10: vec2<f32>;
    var last: f32;
    var q_8: vec2<i32>;
    var f_7: vec2<f32>;
    var param_154: vec2<i32>;
    var param_155: vec2<i32>;
    var param_156: vec2<i32>;
    var param_157: vec2<i32>;
    var phi_3167_: bool;

    let _e299 = (*p_17);
    let _e302 = unnamed_1.fogData[53i];
    let _e308 = unnamed_1.fogData[53i][2u];
    at_10 = ((_e299 - _e302.xy) * _e308);
    let _e313 = unnamed_1.fogData[57i][2u];
    last = (_e313 - 1f);
    let _e315 = at_10;
    let _e317 = any((_e315 < vec2<f32>(0f, 0f)));
    phi_3167_ = _e317;
    if !(_e317) {
        let _e319 = at_10;
        let _e320 = last;
        phi_3167_ = any((_e319 >= vec2(_e320)));
    }
    let _e325 = phi_3167_;
    if _e325 {
        return vec2<f32>(0f, 0f);
    }
    let _e326 = at_10;
    q_8 = vec2<i32>(_e326);
    let _e328 = at_10;
    let _e329 = q_8;
    f_7 = (_e328 - vec2<f32>(_e329));
    let _e332 = q_8;
    param_154 = _e332;
    let _e333 = mistPoint_u0028_vi2_u003b((&param_154));
    let _e334 = q_8;
    param_155 = (_e334 + vec2<i32>(1i, 0i));
    let _e336 = mistPoint_u0028_vi2_u003b((&param_155));
    let _e338 = f_7[0u];
    let _e341 = q_8;
    param_156 = (_e341 + vec2<i32>(0i, 1i));
    let _e343 = mistPoint_u0028_vi2_u003b((&param_156));
    let _e344 = q_8;
    param_157 = (_e344 + vec2<i32>(1i, 1i));
    let _e346 = mistPoint_u0028_vi2_u003b((&param_157));
    let _e348 = f_7[0u];
    let _e352 = f_7[1u];
    return mix(mix(_e333, _e336, vec2(_e338)), mix(_e343, _e346, vec2(_e348)), vec2(_e352));
}

fn mistDensity_u0028_vf3_u003b(p_18: ptr<function, vec3<f32>>) -> f32 {
    var here_1: vec2<f32>;
    var param_158: vec2<f32>;
    var soft: f32;
    var uneven: f32;
    var below: f32;
    var density_3: f32;
    var w_1: vec3<f32>;
    var broad: f32;
    var param_159: vec3<f32>;
    var fine: f32;
    var param_160: vec3<f32>;
    var billow_1: f32;
    var wakes: i32;
    var i_6: i32;
    var way: vec4<f32>;
    var size_5: vec4<f32>;
    var along_1: vec2<f32>;
    var from_: vec2<f32>;
    var t_3: f32;
    var off_1: f32;
    var phi_3247_: bool;

    let _e314 = unnamed_1.fogData[54i][2u];
    if (_e314 <= 0f) {
        return 0f;
    }
    let _e316 = (*p_18);
    param_158 = _e316.xz;
    let _e318 = mistAt_u0028_vf2_u003b((&param_158));
    here_1 = _e318;
    let _e322 = unnamed_1.fogData[54i][1u];
    soft = _e322;
    let _e326 = unnamed_1.fogData[54i][3u];
    uneven = _e326;
    let _e328 = here_1[0u];
    let _e332 = unnamed_1.fogData[54i][0u];
    let _e335 = (*p_18)[1u];
    below = ((_e328 + _e332) - _e335);
    let _e338 = here_1[1u];
    let _e339 = (_e338 <= 0f);
    phi_3247_ = _e339;
    if !(_e339) {
        let _e341 = below;
        let _e342 = uneven;
        let _e344 = soft;
        phi_3247_ = (_e341 <= (-(_e342) * _e344));
    }
    let _e348 = phi_3247_;
    if _e348 {
        return 0f;
    }
    let _e352 = unnamed_1.fogData[54i][2u];
    let _e354 = here_1[1u];
    density_3 = (_e352 * _e354);
    let _e356 = uneven;
    if (_e356 > 0f) {
        let _e359 = (*p_18)[0u];
        let _e361 = (*p_18)[1u];
        let _e364 = (*p_18)[2u];
        let _e369 = unnamed_1.fogData[55i][2u];
        let _e374 = unnamed_1.fogData[55i][0u];
        let _e378 = unnamed_1.fogData[55i][3u];
        let _e382 = unnamed_1.fogData[55i][1u];
        w_1 = ((vec3<f32>(_e359, (2.2f * _e361), _e364) * _e369) - vec3<f32>(_e374, _e378, _e382));
        let _e385 = w_1;
        param_159 = _e385;
        let _e386 = noise3_u0028_vf3_u003b((&param_159));
        broad = _e386;
        let _e387 = w_1;
        let _e389 = broad;
        let _e394 = unnamed_1.fogData[55i][3u];
        param_160 = ((_e387 * 2.7f) + vec3<f32>((3.1f + _e389), (0.6f * _e394), 7.7f));
        let _e398 = noise3_u0028_vf3_u003b((&param_160));
        fine = _e398;
        let _e399 = broad;
        let _e401 = fine;
        billow_1 = ((0.65f * _e399) + (0.35f * _e401));
        let _e404 = uneven;
        let _e405 = soft;
        let _e407 = billow_1;
        let _e411 = below;
        below = (_e411 + ((_e404 * _e405) * ((2.4f * _e407) - 1.4f)));
        let _e413 = billow_1;
        let _e416 = uneven;
        let _e418 = density_3;
        density_3 = (_e418 * mix(1f, (smoothstep(0.22f, 0.72f, _e413) * 1.5f), _e416));
    }
    let _e420 = soft;
    let _e421 = below;
    let _e423 = density_3;
    density_3 = (_e423 * smoothstep(0f, _e420, _e421));
    let _e428 = unnamed_1.fogData[57i][3u];
    wakes = i32(_e428);
    i_6 = 0i;
    loop {
        let _e430 = i_6;
        if (_e430 < 6i) {
            let _e432 = i_6;
            let _e433 = wakes;
            if (_e432 >= _e433) {
                break;
            }
            let _e435 = i_6;
            let _e441 = unnamed_1.fogData[((56i + (2i * _e435)) + 0i)];
            way = _e441;
            let _e442 = i_6;
            let _e448 = unnamed_1.fogData[((56i + (2i * _e442)) + 1i)];
            size_5 = _e448;
            let _e449 = way;
            let _e451 = way;
            along_1 = (_e449.zw - _e451.xy);
            let _e454 = (*p_18);
            let _e456 = way;
            from_ = (_e454.xz - _e456.xy);
            let _e459 = from_;
            let _e460 = along_1;
            let _e462 = along_1;
            let _e463 = along_1;
            t_3 = clamp((dot(_e459, _e460) / max(dot(_e462, _e463), 0.000001f)), 0f, 1f);
            let _e468 = from_;
            let _e469 = along_1;
            let _e470 = t_3;
            let _e475 = size_5[0u];
            off_1 = (length((_e468 - (_e469 * _e470))) / _e475);
            let _e478 = size_5[1u];
            let _e479 = t_3;
            let _e483 = off_1;
            let _e488 = density_3;
            density_3 = (_e488 * (1f - ((_e478 * (1f - (0.8f * _e479))) * (1f - smoothstep(0.35f, 1f, _e483)))));
            continue;
        } else {
            break;
        }
        continuing {
            let _e490 = i_6;
            i_6 = (_e490 + 1i);
        }
    }
    let _e492 = density_3;
    return _e492;
}

fn boxPart_u0028_i1_u003b_vf3_u003b_vf3_u003b_f1_u003b(v_3: ptr<function, i32>, eye_3: ptr<function, vec3<f32>>, ray_9: ptr<function, vec3<f32>>, limit_1: ptr<function, f32>) -> vec2<f32> {
    var size_6: vec3<f32>;
    var from_1: vec3<f32>;
    var param_161: vec4<f32>;
    var param_162: vec3<f32>;
    var along_2: vec3<f32>;
    var param_163: vec4<f32>;
    var param_164: vec3<f32>;
    var a_10: vec3<f32>;
    var b_5: vec3<f32>;
    var near_1: vec3<f32>;
    var far_1: vec3<f32>;

    let _e305 = (*v_3);
    let _e311 = unnamed_1.fogData[((8i + (5i * _e305)) + 4i)];
    size_6 = _e311.xyz;
    let _e313 = (*v_3);
    let _e317 = (*eye_3);
    let _e318 = (*v_3);
    let _e324 = unnamed_1.fogData[((8i + (5i * _e318)) + 0i)];
    let _e329 = unnamed_1.fogData[((8i + (5i * _e313)) + 3i)];
    param_161 = _e329;
    param_162 = (_e317 - _e324.xyz);
    let _e330 = turn_u0028_vf4_u003b_vf3_u003b((&param_161), (&param_162));
    from_1 = _e330;
    let _e331 = (*v_3);
    let _e337 = unnamed_1.fogData[((8i + (5i * _e331)) + 3i)];
    param_163 = _e337;
    let _e338 = (*ray_9);
    param_164 = _e338;
    let _e339 = turn_u0028_vf4_u003b_vf3_u003b((&param_163), (&param_164));
    along_2 = _e339;
    let _e340 = along_2;
    let _e341 = along_2;
    along_2 = select(_e340, vec3<f32>(0.000001f, 0.000001f, 0.000001f), (abs(_e341) < vec3<f32>(0.000001f, 0.000001f, 0.000001f)));
    let _e345 = size_6;
    let _e347 = from_1;
    let _e349 = along_2;
    a_10 = ((-(_e345) - _e347) / _e349);
    let _e351 = size_6;
    let _e352 = from_1;
    let _e354 = along_2;
    b_5 = ((_e351 - _e352) / _e354);
    let _e356 = a_10;
    let _e357 = b_5;
    near_1 = min(_e356, _e357);
    let _e359 = a_10;
    let _e360 = b_5;
    far_1 = max(_e359, _e360);
    let _e363 = near_1[0u];
    let _e365 = near_1[1u];
    let _e368 = near_1[2u];
    let _e372 = far_1[0u];
    let _e374 = far_1[1u];
    let _e377 = far_1[2u];
    let _e378 = (*limit_1);
    return vec2<f32>(max(max(_e363, _e365), max(_e368, 0f)), min(min(_e372, _e374), min(_e377, _e378)));
}

fn boxSpan_u0028_vf3_u003b_vf3_u003b_f1_u003b_i1_u003b(eye_4: ptr<function, vec3<f32>>, ray_10: ptr<function, vec3<f32>>, limit_2: ptr<function, f32>, volumes: ptr<function, i32>) -> vec2<f32> {
    var span_1: vec2<f32>;
    var v_4: i32;
    var part_1: vec2<f32>;
    var param_165: i32;
    var param_166: vec3<f32>;
    var param_167: vec3<f32>;
    var param_168: f32;

    let _e301 = (*limit_2);
    span_1 = vec2<f32>(_e301, 0f);
    v_4 = 0i;
    loop {
        let _e303 = v_4;
        if (_e303 < 8i) {
            let _e305 = v_4;
            let _e306 = (*volumes);
            if (_e305 >= _e306) {
                break;
            }
            let _e308 = v_4;
            let _e315 = unnamed_1.fogData[((8i + (5i * _e308)) + 4i)][0u];
            if (_e315 <= 0f) {
                continue;
            }
            let _e317 = v_4;
            param_165 = _e317;
            let _e318 = (*eye_4);
            param_166 = _e318;
            let _e319 = (*ray_10);
            param_167 = _e319;
            let _e320 = (*limit_2);
            param_168 = _e320;
            let _e321 = boxPart_u0028_i1_u003b_vf3_u003b_vf3_u003b_f1_u003b((&param_165), (&param_166), (&param_167), (&param_168));
            part_1 = _e321;
            let _e323 = part_1[1u];
            let _e325 = part_1[0u];
            if (_e323 > _e325) {
                let _e328 = span_1[0u];
                let _e330 = part_1[0u];
                let _e333 = span_1[1u];
                let _e335 = part_1[1u];
                span_1 = vec2<f32>(min(_e328, _e330), max(_e333, _e335));
            }
            continue;
        } else {
            break;
        }
        continuing {
            let _e338 = v_4;
            v_4 = (_e338 + 1i);
        }
    }
    let _e340 = span_1;
    return _e340;
}

fn fogDepth_u0028_vf3_u003b_vf3_u003b_f1_u003b(eye_5: ptr<function, vec3<f32>>, ray_11: ptr<function, vec3<f32>>, t_4: ptr<function, f32>) -> f32 {
    var k_3: f32;
    var from_2: f32;
    var rise_1: f32;
    var to_1: f32;
    var a_11: f32;
    var local_30: f32;
    var b_6: f32;
    var local_31: f32;

    let _e304 = unnamed_1.fogData[3i][1u];
    k_3 = _e304;
    let _e306 = (*eye_5)[1u];
    let _e310 = unnamed_1.fogData[3i][0u];
    from_2 = (_e306 - _e310);
    let _e313 = (*ray_11)[1u];
    let _e314 = (*t_4);
    rise_1 = (_e313 * _e314);
    let _e316 = from_2;
    let _e317 = rise_1;
    to_1 = (_e316 + _e317);
    let _e319 = rise_1;
    let _e321 = k_3;
    if ((abs(_e319) * _e321) < 0.01f) {
        let _e327 = unnamed_1.fogData[2i][3u];
        let _e328 = k_3;
        let _e330 = from_2;
        let _e331 = rise_1;
        let _e338 = (*t_4);
        return ((_e327 * exp((-(_e328) * max((_e330 + (0.5f * _e331)), 0f)))) * _e338);
    }
    let _e340 = from_2;
    if (_e340 > 0f) {
        let _e342 = k_3;
        let _e344 = from_2;
        let _e348 = k_3;
        local_30 = ((1f - exp((-(_e342) * _e344))) / _e348);
    } else {
        let _e350 = from_2;
        local_30 = _e350;
    }
    let _e351 = local_30;
    a_11 = _e351;
    let _e352 = to_1;
    if (_e352 > 0f) {
        let _e354 = k_3;
        let _e356 = to_1;
        let _e360 = k_3;
        local_31 = ((1f - exp((-(_e354) * _e356))) / _e360);
    } else {
        let _e362 = to_1;
        local_31 = _e362;
    }
    let _e363 = local_31;
    b_6 = _e363;
    let _e367 = unnamed_1.fogData[2i][3u];
    let _e368 = b_6;
    let _e369 = a_11;
    let _e373 = (*ray_11)[1u];
    return ((_e367 * (_e368 - _e369)) / _e373);
}

fn areaNearest_u0028_vf3_u003b_vf3_u003b_vf3_u003b_vf3_u003b(from_3: ptr<function, vec3<f32>>, ray_12: ptr<function, vec3<f32>>, side_5: ptr<function, vec3<f32>>, rise_2: ptr<function, vec3<f32>>) -> vec2<f32> {
    var t_5: f32;
    var apart: f32;
    var n_4: i32;
    var p_19: vec3<f32>;
    var q_9: vec3<f32>;

    let _e299 = (*from_3);
    let _e300 = (*ray_12);
    t_5 = -(dot(_e299, _e300));
    apart = 0f;
    n_4 = 0i;
    loop {
        let _e303 = n_4;
        if (_e303 < 3i) {
            let _e305 = (*from_3);
            let _e306 = (*ray_12);
            let _e307 = t_5;
            p_19 = (_e305 + (_e306 * _e307));
            let _e310 = (*side_5);
            let _e311 = p_19;
            let _e312 = (*side_5);
            let _e314 = (*side_5);
            let _e315 = (*side_5);
            let _e320 = (*rise_2);
            let _e321 = p_19;
            let _e322 = (*rise_2);
            let _e324 = (*rise_2);
            let _e325 = (*rise_2);
            q_9 = ((_e310 * clamp((dot(_e311, _e312) / dot(_e314, _e315)), -1f, 1f)) + (_e320 * clamp((dot(_e321, _e322) / dot(_e324, _e325)), -1f, 1f)));
            let _e331 = q_9;
            let _e332 = (*from_3);
            let _e334 = (*ray_12);
            t_5 = dot((_e331 - _e332), _e334);
            let _e336 = (*from_3);
            let _e337 = (*ray_12);
            let _e338 = t_5;
            let _e341 = q_9;
            apart = length(((_e336 + (_e337 * _e338)) - _e341));
            continue;
        } else {
            break;
        }
        continuing {
            let _e344 = n_4;
            n_4 = (_e344 + 1i);
        }
    }
    let _e346 = t_5;
    let _e347 = apart;
    return vec2<f32>(_e346, _e347);
}

fn clipCone_u0028_vf2_u003b_vf3_u003b_vf3_u003b_vf3_u003b_f1_u003b(span_2: ptr<function, vec2<f32>>, from_4: ptr<function, vec3<f32>>, ray_13: ptr<function, vec3<f32>>, axis_2: ptr<function, vec3<f32>>, cosine: ptr<function, f32>) -> vec2<f32> {
    var along_3: f32;
    var start: f32;
    var c2_: f32;
    var a_12: f32;
    var b_7: f32;
    var c_8: f32;
    var root: f32;
    var first_4: f32;
    var second_1: f32;
    var lo_1: f32;
    var hi_1: f32;
    var local_32: vec2<f32>;
    var local_33: vec2<f32>;

    let _e308 = (*axis_2);
    let _e309 = (*ray_13);
    along_3 = dot(_e308, _e309);
    let _e311 = (*axis_2);
    let _e312 = (*from_4);
    start = dot(_e311, _e312);
    let _e314 = (*cosine);
    let _e315 = (*cosine);
    c2_ = (_e314 * _e315);
    let _e317 = along_3;
    let _e318 = along_3;
    let _e320 = c2_;
    a_12 = ((_e317 * _e318) - _e320);
    let _e322 = along_3;
    let _e323 = start;
    let _e325 = c2_;
    let _e326 = (*ray_13);
    let _e327 = (*from_4);
    b_7 = ((_e322 * _e323) - (_e325 * dot(_e326, _e327)));
    let _e331 = start;
    let _e332 = start;
    let _e334 = c2_;
    let _e335 = (*from_4);
    let _e336 = (*from_4);
    c_8 = ((_e331 * _e332) - (_e334 * dot(_e335, _e336)));
    let _e340 = a_12;
    if (abs(_e340) < 0.00001f) {
        let _e343 = a_12;
        a_12 = select(0.00001f, -0.00001f, (_e343 < 0f));
    }
    let _e346 = b_7;
    let _e347 = b_7;
    let _e349 = a_12;
    let _e350 = c_8;
    root = ((_e346 * _e347) - (_e349 * _e350));
    let _e353 = root;
    if (_e353 <= 0f) {
        let _e355 = a_12;
        let _e357 = (*span_2);
        return select(_e357, vec2<f32>(1f, 0f), vec2((_e355 < 0f)));
    }
    let _e360 = root;
    root = sqrt(_e360);
    let _e362 = b_7;
    let _e364 = root;
    let _e366 = a_12;
    first_4 = ((-(_e362) - _e364) / _e366);
    let _e368 = b_7;
    let _e370 = root;
    let _e372 = a_12;
    second_1 = ((-(_e368) + _e370) / _e372);
    let _e374 = first_4;
    let _e375 = second_1;
    lo_1 = min(_e374, _e375);
    let _e377 = first_4;
    let _e378 = second_1;
    hi_1 = max(_e377, _e378);
    let _e380 = a_12;
    if (_e380 < 0f) {
        let _e382 = start;
        let _e383 = along_3;
        let _e385 = lo_1;
        let _e386 = hi_1;
        if ((_e382 + ((_e383 * 0.5f) * (_e385 + _e386))) > 0f) {
            let _e392 = (*span_2)[0u];
            let _e393 = lo_1;
            let _e396 = (*span_2)[1u];
            let _e397 = hi_1;
            local_32 = vec2<f32>(max(_e392, _e393), min(_e396, _e397));
        } else {
            local_32 = vec2<f32>(1f, 0f);
        }
        let _e400 = local_32;
        return _e400;
    }
    let _e401 = along_3;
    if (_e401 > 0f) {
        let _e404 = (*span_2)[0u];
        let _e405 = hi_1;
        let _e408 = (*span_2)[1u];
        local_33 = vec2<f32>(max(_e404, _e405), _e408);
    } else {
        let _e411 = (*span_2)[0u];
        let _e413 = (*span_2)[1u];
        let _e414 = lo_1;
        local_33 = vec2<f32>(_e411, min(_e413, _e414));
    }
    let _e417 = local_33;
    return _e417;
}

fn lampGlow_u0028_vf3_u003b_vf3_u003b_f1_u003b_f1_u003b_vi2_u003b_f1_u003b_f1_u003b_vf2_u003b_vf4_u003b_vf4_u003b(eye_6: ptr<function, vec3<f32>>, ray_14: ptr<function, vec3<f32>>, limit_3: ptr<function, f32>, offset_2: ptr<function, f32>, tile_3: ptr<function, vec2<i32>>, rainHaze: ptr<function, f32>, snowHaze: ptr<function, f32>, cover_3: ptr<function, vec2<f32>>, early: ptr<function, vec4<f32>>, late: ptr<function, vec4<f32>>) -> vec3<f32> {
    var grid_2: vec4<f32>;
    var slices_1: vec4<f32>;
    var g_5: f32;
    var k_4: f32;
    var low_3: f32;
    var below_1: f32;
    var local_34: f32;
    var sum_2: vec3<f32>;
    var taps: i32;
    var few: bool;
    var slice_1: i32;
    var local_35: i32;
    var first_5: i32;
    var count_4: i32;
    var cluster_1: i32;
    var ranges_1: vec4<f32>;
    var param_169: i32;
    var entry_1: vec2<f32>;
    var local_36: vec2<f32>;
    var m: i32;
    var item_1: i32;
    var i_7: i32;
    var local_37: i32;
    var param_170: i32;
    var source_1: vec4<f32>;
    var param_171: i32;
    var from_5: vec3<f32>;
    var middle_1: f32;
    var r2_2: f32;
    var near2_: f32;
    var reach_1: f32;
    var span_3: vec2<f32>;
    var enter: f32;
    var home: i32;
    var local_38: i32;
    var settings_1: vec4<f32>;
    var param_172: i32;
    var intensity_1: vec4<f32>;
    var param_173: i32;
    var cone_1: vec4<f32>;
    var spot: bool;
    var moreAt: i32;
    var more_2: vec4<f32>;
    var local_39: vec4<f32>;
    var param_174: i32;
    var own: f32;
    var area: bool;
    var side_6: vec3<f32>;
    var rise_3: vec3<f32>;
    var param_175: i32;
    var param_176: vec2<f32>;
    var param_177: vec3<f32>;
    var param_178: vec3<f32>;
    var param_179: vec3<f32>;
    var param_180: f32;
    var h_3: f32;
    var shift: f32;
    var along_4: f32;
    var plane: f32;
    var param_181: i32;
    var param_182: i32;
    var nearest: vec2<f32>;
    var param_183: vec3<f32>;
    var param_184: vec3<f32>;
    var param_185: vec3<f32>;
    var param_186: vec3<f32>;
    var a_13: f32;
    var b_8: f32;
    var center_1: f32;
    var sides: vec2<f32>;
    var total: f32;
    var whole: f32;
    var lit_3: f32;
    var smoothTaps: i32;
    var nearest_1: f32;
    var reaches: f32;
    var last_1: i32;
    var local_40: i32;
    var n_5: i32;
    var place_1: f32;
    var local_41: f32;
    var local_42: f32;
    var local_43: f32;
    var local_44: f32;
    var x_4: f32;
    var t_6: f32;
    var y_5: f32;
    var d2_3: f32;
    var ratio_2: f32;
    var cosine_1: f32;
    var glow_2: vec4<f32>;
    var p_20: vec3<f32>;
    var light_2: f32;
    var param_187: vec3<f32>;
    var param_188: vec3<f32>;
    var param_189: vec3<f32>;
    var param_190: vec3<f32>;
    var param_191: f32;
    var angle_3: f32;
    var local_45: f32;
    var high_4: f32;
    var thin: f32;
    var fog: f32;
    var depth_3: f32;
    var local_46: f32;
    var param_192: vec3<f32>;
    var param_193: vec3<f32>;
    var param_194: f32;
    var local_47: f32;
    var open: bool;
    var local_48: f32;
    var param_195: vec3<f32>;
    var param_196: i32;
    var local_49: f32;
    var param_197: vec3<f32>;
    var param_198: i32;
    var param_199: vec3<f32>;
    var eighth: f32;
    var part_2: i32;
    var before_1: f32;
    var local_50: f32;
    var local_51: f32;
    var after: f32;
    var local_52: f32;
    var thicker: f32;
    var local_53: f32;
    var param_200: f32;
    var param_201: vec3<f32>;
    var param_202: vec3<f32>;
    var param_203: f32;
    var param_204: f32;
    var local_54: f32;
    var indexable: array<f32, 5>;
    var param_205: i32;
    var param_206: f32;
    var param_207: f32;
    var param_208: vec3<f32>;
    var param_209: vec3<f32>;
    var phi_4830_: bool;
    var phi_5065_: bool;
    var phi_5571_: bool;

    let _e440 = unnamed.localLights[1i];
    grid_2 = _e440;
    let _e443 = unnamed.localLights[2i];
    slices_1 = _e443;
    let _e447 = unnamed_1.fogData[3i][2u];
    g_5 = _e447;
    let _e451 = unnamed_1.fogData[3i][1u];
    k_4 = _e451;
    let _e453 = (*eye_6)[1u];
    let _e457 = unnamed_1.fogData[3i][0u];
    low_3 = (_e453 - _e457);
    let _e459 = low_3;
    if (_e459 > 0f) {
        let _e461 = k_4;
        let _e463 = low_3;
        let _e467 = k_4;
        local_34 = ((1f - exp((-(_e461) * _e463))) / _e467);
    } else {
        let _e469 = low_3;
        local_34 = _e469;
    }
    let _e470 = local_34;
    below_1 = _e470;
    sum_2 = vec3<f32>(0f, 0f, 0f);
    let _e474 = unnamed_1.fogData[4i][2u];
    taps = clamp((4i + (i32(_e474) / 2i)), 8i, 40i);
    let _e482 = unnamed.localLights[0i][0u];
    few = (_e482 < 64.5f);
    slice_1 = 0i;
    loop {
        let _e484 = slice_1;
        let _e485 = few;
        if _e485 {
            local_35 = 1i;
        } else {
            let _e487 = grid_2[2u];
            local_35 = i32(_e487);
        }
        let _e489 = local_35;
        if (_e484 < _e489) {
            first_5 = 0i;
            let _e494 = unnamed.localLights[0i][0u];
            count_4 = i32(_e494);
            let _e496 = few;
            if !(_e496) {
                let _e498 = slice_1;
                let _e499 = (_e498 > 0i);
                phi_4830_ = _e499;
                if _e499 {
                    let _e501 = slices_1[0u];
                    let _e502 = slice_1;
                    let _e505 = slices_1[1u];
                    let _e509 = (*limit_3);
                    phi_4830_ = ((_e501 * exp((f32(_e502) / _e505))) > _e509);
                }
                let _e512 = phi_4830_;
                if _e512 {
                    break;
                }
                let _e513 = slice_1;
                let _e515 = grid_2[1u];
                let _e519 = (*tile_3)[1u];
                let _e522 = grid_2[0u];
                let _e526 = (*tile_3)[0u];
                cluster_1 = ((((_e513 * i32(_e515)) + _e519) * i32(_e522)) + _e526);
                let _e529 = grid_2[3u];
                let _e531 = cluster_1;
                param_169 = (i32(_e529) + (_e531 / 2i));
                let _e534 = lightTexel_u0028_i1_u003b((&param_169));
                ranges_1 = _e534;
                let _e535 = cluster_1;
                if ((_e535 & 1i) == 0i) {
                    let _e538 = ranges_1;
                    local_36 = _e538.xy;
                } else {
                    let _e540 = ranges_1;
                    local_36 = _e540.zw;
                }
                let _e542 = local_36;
                entry_1 = _e542;
                let _e544 = entry_1[0u];
                first_5 = i32(_e544);
                let _e547 = entry_1[1u];
                count_4 = i32(_e547);
            }
            m = 0i;
            loop {
                let _e549 = m;
                let _e550 = count_4;
                if (_e549 < _e550) {
                    let _e552 = first_5;
                    let _e553 = m;
                    item_1 = (_e552 + _e553);
                    let _e555 = few;
                    if _e555 {
                        let _e556 = item_1;
                        local_37 = _e556;
                    } else {
                        let _e558 = slices_1[2u];
                        let _e560 = item_1;
                        param_170 = (i32(_e558) + (_e560 / 4i));
                        let _e563 = lightTexel_u0028_i1_u003b((&param_170));
                        let _e564 = item_1;
                        let _e565 = (_e564 & 3i);
                        local_37 = i32(select(select(select(_e563[0i], _e563[1i], (1i == _e565)), _e563[2i], (2i == _e565)), _e563[3i], (3i == _e565)));
                    }
                    let _e581 = local_37;
                    i_7 = _e581;
                    let _e582 = i_7;
                    param_171 = (4i * _e582);
                    let _e584 = lightTexel_u0028_i1_u003b((&param_171));
                    source_1 = _e584;
                    let _e585 = (*eye_6);
                    let _e586 = source_1;
                    from_5 = (_e585 - _e586.xyz);
                    let _e589 = from_5;
                    let _e590 = (*ray_14);
                    middle_1 = -(dot(_e589, _e590));
                    let _e594 = source_1[3u];
                    let _e596 = source_1[3u];
                    r2_2 = (_e594 * _e596);
                    let _e598 = from_5;
                    let _e599 = from_5;
                    let _e601 = middle_1;
                    let _e602 = middle_1;
                    near2_ = max((dot(_e598, _e599) - (_e601 * _e602)), 0f);
                    let _e606 = near2_;
                    let _e607 = r2_2;
                    if (_e606 >= _e607) {
                        continue;
                    }
                    let _e609 = r2_2;
                    let _e610 = near2_;
                    reach_1 = sqrt((_e609 - _e610));
                    let _e613 = middle_1;
                    let _e614 = reach_1;
                    let _e617 = middle_1;
                    let _e618 = reach_1;
                    let _e620 = (*limit_3);
                    span_3 = vec2<f32>(max((_e613 - _e614), 0f), min((_e617 + _e618), _e620));
                    let _e624 = span_3[1u];
                    let _e626 = span_3[0u];
                    if (_e624 <= _e626) {
                        continue;
                    }
                    let _e628 = few;
                    if !(_e628) {
                        let _e631 = span_3[0u];
                        let _e633 = span_3[1u];
                        enter = mix(_e631, _e633, 0.001f);
                        let _e635 = enter;
                        let _e637 = slices_1[0u];
                        if (_e635 <= _e637) {
                            local_38 = 0i;
                        } else {
                            let _e639 = enter;
                            let _e641 = slices_1[0u];
                            let _e645 = slices_1[1u];
                            local_38 = i32(floor((log((_e639 / _e641)) * _e645)));
                        }
                        let _e649 = local_38;
                        home = _e649;
                        let _e650 = home;
                        let _e651 = slice_1;
                        if (_e650 != _e651) {
                            continue;
                        }
                    }
                    let _e653 = i_7;
                    param_172 = ((4i * _e653) + 3i);
                    let _e656 = lightTexel_u0028_i1_u003b((&param_172));
                    settings_1 = _e656;
                    let _e657 = i_7;
                    param_173 = ((4i * _e657) + 1i);
                    let _e660 = lightTexel_u0028_i1_u003b((&param_173));
                    intensity_1 = _e660;
                    cone_1 = vec4<f32>(0f, 0f, 0f, 0f);
                    let _e662 = settings_1[2u];
                    if (_e662 <= 0f) {
                        continue;
                    }
                    let _e665 = intensity_1[3u];
                    spot = (_e665 > 0.5f);
                    let _e668 = grid_2[3u];
                    let _e670 = i_7;
                    let _e674 = unnamed.localLights[0i][0u];
                    moreAt = (i32(_e668) + (3i * (_e670 - i32(_e674))));
                    let _e680 = intensity_1[3u];
                    if (abs((_e680 - 0.5f)) > 1f) {
                        let _e684 = moreAt;
                        param_174 = _e684;
                        let _e685 = lightTexel_u0028_i1_u003b((&param_174));
                        local_39 = _e685;
                    } else {
                        local_39 = vec4<f32>(0f, 0f, 0f, 0f);
                    }
                    let _e686 = local_39;
                    more_2 = _e686;
                    let _e688 = more_2[1u];
                    own = _e688;
                    let _e689 = spot;
                    phi_5065_ = _e689;
                    if _e689 {
                        let _e691 = more_2[2u];
                        phi_5065_ = (_e691 > 0f);
                    }
                    let _e694 = phi_5065_;
                    area = _e694;
                    side_6 = vec3<f32>(0f, 0f, 0f);
                    rise_3 = vec3<f32>(0f, 0f, 0f);
                    let _e695 = spot;
                    if _e695 {
                        let _e696 = i_7;
                        param_175 = ((4i * _e696) + 2i);
                        let _e699 = lightTexel_u0028_i1_u003b((&param_175));
                        cone_1 = _e699;
                        let _e701 = cone_1[3u];
                        if (_e701 > 0f) {
                            let _e703 = span_3;
                            param_176 = _e703;
                            let _e704 = from_5;
                            param_177 = _e704;
                            let _e705 = (*ray_14);
                            param_178 = _e705;
                            let _e706 = cone_1;
                            param_179 = _e706.xyz;
                            let _e709 = cone_1[3u];
                            param_180 = _e709;
                            let _e710 = clipCone_u0028_vf2_u003b_vf3_u003b_vf3_u003b_vf3_u003b_f1_u003b((&param_176), (&param_177), (&param_178), (&param_179), (&param_180));
                            span_3 = _e710;
                        }
                        let _e712 = span_3[1u];
                        let _e714 = span_3[0u];
                        if (_e712 <= _e714) {
                            continue;
                        }
                    }
                    let _e716 = near2_;
                    h_3 = max(sqrt(_e716), 0.1f);
                    shift = 0f;
                    let _e719 = area;
                    if _e719 {
                        let _e720 = cone_1;
                        let _e722 = (*ray_14);
                        along_4 = dot(_e720.xyz, _e722);
                        let _e724 = cone_1;
                        let _e726 = from_5;
                        plane = -(dot(_e724.xyz, _e726));
                        let _e729 = along_4;
                        if (abs(_e729) < 0.00001f) {
                            let _e732 = plane;
                            if (_e732 > 0f) {
                                continue;
                            }
                        } else {
                            let _e734 = along_4;
                            if (_e734 > 0f) {
                                let _e737 = span_3[0u];
                                let _e738 = plane;
                                let _e739 = along_4;
                                span_3[0u] = max(_e737, (_e738 / _e739));
                            } else {
                                let _e744 = span_3[1u];
                                let _e745 = plane;
                                let _e746 = along_4;
                                span_3[1u] = min(_e744, (_e745 / _e746));
                            }
                        }
                        let _e751 = span_3[1u];
                        let _e753 = span_3[0u];
                        if (_e751 <= _e753) {
                            continue;
                        }
                        let _e755 = moreAt;
                        param_181 = (_e755 + 1i);
                        let _e757 = lightTexel_u0028_i1_u003b((&param_181));
                        side_6 = _e757.xyz;
                        let _e759 = moreAt;
                        param_182 = (_e759 + 2i);
                        let _e761 = lightTexel_u0028_i1_u003b((&param_182));
                        rise_3 = _e761.xyz;
                        let _e763 = from_5;
                        param_183 = _e763;
                        let _e764 = (*ray_14);
                        param_184 = _e764;
                        let _e765 = side_6;
                        param_185 = _e765;
                        let _e766 = rise_3;
                        param_186 = _e766;
                        let _e767 = areaNearest_u0028_vf3_u003b_vf3_u003b_vf3_u003b_vf3_u003b((&param_183), (&param_184), (&param_185), (&param_186));
                        nearest = _e767;
                        let _e769 = nearest[0u];
                        let _e770 = middle_1;
                        shift = (_e769 - _e770);
                        let _e773 = nearest[0u];
                        middle_1 = _e773;
                        let _e775 = nearest[1u];
                        let _e776 = side_6;
                        let _e778 = rise_3;
                        h_3 = max(max(_e775, min(length(_e776), length(_e778))), 0.1f);
                    }
                    let _e784 = span_3[0u];
                    let _e785 = middle_1;
                    let _e787 = h_3;
                    a_13 = atan(((_e784 - _e785) / _e787));
                    let _e791 = span_3[1u];
                    let _e792 = middle_1;
                    let _e794 = h_3;
                    b_8 = atan(((_e791 - _e792) / _e794));
                    let _e797 = a_13;
                    let _e798 = b_8;
                    center_1 = tan((0.5f * (_e797 + _e798)));
                    let _e802 = b_8;
                    let _e803 = a_13;
                    sides = tan((vec2<f32>(0.5384693f, 0.9061798f) * (0.5f * (_e802 - _e803))));
                    total = 0f;
                    whole = 0f;
                    lit_3 = 0f;
                    let _e811 = unnamed_1.fogData[54i][2u];
                    smoothTaps = select(5i, 14i, (_e811 > 0f));
                    nearest_1 = 0f;
                    reaches = 0f;
                    let _e814 = smoothTaps;
                    if (_e814 > 5i) {
                        let _e817 = span_3[0u];
                        let _e818 = middle_1;
                        let _e820 = h_3;
                        nearest_1 = asinh(((_e817 - _e818) / _e820));
                        let _e824 = span_3[1u];
                        let _e825 = middle_1;
                        let _e827 = h_3;
                        let _e830 = nearest_1;
                        reaches = (asinh(((_e824 - _e825) / _e827)) - _e830);
                    }
                    let _e833 = settings_1[1u];
                    if (_e833 > 0.5f) {
                        let _e835 = smoothTaps;
                        let _e836 = taps;
                        local_40 = (_e835 + _e836);
                    } else {
                        let _e838 = smoothTaps;
                        local_40 = _e838;
                    }
                    let _e839 = local_40;
                    last_1 = _e839;
                    n_5 = 0i;
                    loop {
                        let _e840 = n_5;
                        let _e841 = last_1;
                        if (_e840 < _e841) {
                            let _e843 = n_5;
                            if (_e843 == 2i) {
                                local_41 = 0f;
                            } else {
                                let _e845 = n_5;
                                if (_e845 == 0i) {
                                    let _e848 = sides[1u];
                                    local_42 = -(_e848);
                                } else {
                                    let _e850 = n_5;
                                    if (_e850 == 1i) {
                                        let _e853 = sides[0u];
                                        local_43 = -(_e853);
                                    } else {
                                        let _e855 = n_5;
                                        if (_e855 == 3i) {
                                            let _e858 = sides[0u];
                                            local_44 = _e858;
                                        } else {
                                            let _e860 = sides[1u];
                                            local_44 = _e860;
                                        }
                                        let _e861 = local_44;
                                        local_43 = _e861;
                                    }
                                    let _e862 = local_43;
                                    local_42 = _e862;
                                }
                                let _e863 = local_42;
                                local_41 = _e863;
                            }
                            let _e864 = local_41;
                            place_1 = _e864;
                            let _e865 = n_5;
                            let _e866 = smoothTaps;
                            if (_e865 >= _e866) {
                                let _e868 = b_8;
                                let _e869 = a_13;
                                let _e871 = n_5;
                                let _e872 = smoothTaps;
                                let _e875 = (*offset_2);
                                let _e877 = taps;
                                place_1 = tan(((_e868 - _e869) * (((f32((_e871 - _e872)) + _e875) / f32(_e877)) - 0.5f)));
                            }
                            let _e883 = h_3;
                            let _e884 = center_1;
                            let _e885 = place_1;
                            let _e888 = center_1;
                            let _e889 = place_1;
                            x_4 = ((_e883 * (_e884 + _e885)) / (1f - (_e888 * _e889)));
                            let _e893 = smoothTaps;
                            let _e895 = n_5;
                            let _e896 = smoothTaps;
                            if ((_e893 > 5i) && (_e895 < _e896)) {
                                let _e899 = h_3;
                                let _e900 = nearest_1;
                                let _e901 = reaches;
                                let _e902 = n_5;
                                let _e904 = (*offset_2);
                                let _e907 = smoothTaps;
                                x_4 = (_e899 * sinh((_e900 + ((_e901 * (f32(_e902) + _e904)) / f32(_e907)))));
                            }
                            let _e913 = middle_1;
                            let _e914 = x_4;
                            t_6 = (_e913 + _e914);
                            let _e916 = x_4;
                            let _e917 = shift;
                            y_5 = (_e916 + _e917);
                            let _e919 = near2_;
                            let _e920 = y_5;
                            let _e921 = y_5;
                            d2_3 = max((_e919 + (_e920 * _e921)), 0.00000001f);
                            let _e925 = d2_3;
                            let _e926 = r2_2;
                            ratio_2 = min((_e925 / _e926), 1f);
                            let _e929 = y_5;
                            let _e931 = d2_3;
                            cosine_1 = (-(_e929) * inverseSqrt(_e931));
                            glow_2 = vec4<f32>(0f, 0f, 0f, 0f);
                            let _e934 = (*eye_6);
                            let _e935 = (*ray_14);
                            let _e936 = t_6;
                            p_20 = (_e934 + (_e935 * _e936));
                            let _e939 = ratio_2;
                            let _e940 = ratio_2;
                            let _e943 = ratio_2;
                            let _e944 = ratio_2;
                            let _e948 = h_3;
                            let _e949 = h_3;
                            let _e951 = x_4;
                            let _e952 = x_4;
                            let _e956 = h_3;
                            let _e957 = d2_3;
                            light_2 = ((((1f - (_e939 * _e940)) * (1f - (_e943 * _e944))) * ((_e948 * _e949) + (_e951 * _e952))) / (_e956 * max(_e957, 0.01f)));
                            let _e961 = own;
                            if (_e961 != 0f) {
                                let _e963 = d2_3;
                                let _e965 = own;
                                let _e967 = light_2;
                                light_2 = (_e967 * pow(max(_e963, 0.0001f), _e965));
                            }
                            let _e969 = area;
                            if _e969 {
                                let _e970 = p_20;
                                let _e971 = source_1;
                                param_187 = (_e970 - _e971.xyz);
                                let _e974 = cone_1;
                                param_188 = _e974.xyz;
                                let _e976 = side_6;
                                param_189 = _e976;
                                let _e977 = rise_3;
                                param_190 = _e977;
                                let _e979 = more_2[2u];
                                param_191 = _e979;
                                let _e980 = areaGlow_u0028_vf3_u003b_vf3_u003b_vf3_u003b_vf3_u003b_f1_u003b((&param_187), (&param_188), (&param_189), (&param_190), (&param_191));
                                glow_2 = _e980;
                                let _e981 = d2_3;
                                let _e984 = glow_2[3u];
                                let _e986 = light_2;
                                light_2 = (_e986 * (max(_e981, 0.01f) * _e984));
                            } else {
                                let _e988 = spot;
                                if _e988 {
                                    let _e989 = cone_1;
                                    let _e991 = p_20;
                                    let _e992 = source_1;
                                    let _e996 = d2_3;
                                    angle_3 = (dot(_e989.xyz, (_e991 - _e992.xyz)) * inverseSqrt(_e996));
                                    let _e1000 = settings_1[0u];
                                    let _e1002 = cone_1[3u];
                                    if (_e1000 > _e1002) {
                                        let _e1005 = cone_1[3u];
                                        let _e1007 = settings_1[0u];
                                        let _e1008 = angle_3;
                                        local_45 = smoothstep(_e1005, _e1007, _e1008);
                                    } else {
                                        let _e1011 = cone_1[3u];
                                        let _e1012 = angle_3;
                                        local_45 = step(_e1011, _e1012);
                                    }
                                    let _e1014 = local_45;
                                    let _e1015 = light_2;
                                    light_2 = (_e1015 * _e1014);
                                }
                            }
                            let _e1018 = p_20[1u];
                            let _e1022 = unnamed_1.fogData[3i][0u];
                            high_4 = (_e1018 - _e1022);
                            let _e1024 = k_4;
                            let _e1026 = high_4;
                            thin = exp((-(_e1024) * max(_e1026, 0f)));
                            let _e1033 = unnamed_1.fogData[2i][3u];
                            let _e1034 = thin;
                            fog = (_e1033 * _e1034);
                            let _e1036 = high_4;
                            let _e1037 = low_3;
                            let _e1040 = k_4;
                            if ((abs((_e1036 - _e1037)) * _e1040) < 0.01f) {
                                let _e1043 = (*eye_6);
                                param_192 = _e1043;
                                let _e1044 = (*ray_14);
                                param_193 = _e1044;
                                let _e1045 = t_6;
                                param_194 = _e1045;
                                let _e1046 = fogDepth_u0028_vf3_u003b_vf3_u003b_f1_u003b((&param_192), (&param_193), (&param_194));
                                local_46 = _e1046;
                            } else {
                                let _e1050 = unnamed_1.fogData[2i][3u];
                                let _e1051 = high_4;
                                if (_e1051 > 0f) {
                                    let _e1053 = thin;
                                    let _e1055 = k_4;
                                    local_47 = ((1f - _e1053) / _e1055);
                                } else {
                                    let _e1057 = high_4;
                                    local_47 = _e1057;
                                }
                                let _e1058 = local_47;
                                let _e1059 = below_1;
                                let _e1063 = (*ray_14)[1u];
                                local_46 = ((_e1050 * (_e1058 - _e1059)) / _e1063);
                            }
                            let _e1065 = local_46;
                            depth_3 = _e1065;
                            let _e1066 = t_6;
                            let _e1068 = (*cover_3)[0u];
                            let _e1069 = (_e1066 < _e1068);
                            phi_5571_ = _e1069;
                            if !(_e1069) {
                                let _e1071 = t_6;
                                let _e1073 = (*cover_3)[1u];
                                phi_5571_ = (_e1071 > _e1073);
                            }
                            let _e1076 = phi_5571_;
                            open = _e1076;
                            let _e1077 = (*rainHaze);
                            if (_e1077 > 0f) {
                                let _e1079 = open;
                                if _e1079 {
                                    let _e1080 = (*rainHaze);
                                    local_48 = _e1080;
                                } else {
                                    let _e1081 = (*rainHaze);
                                    let _e1082 = p_20;
                                    param_195 = _e1082;
                                    param_196 = 0i;
                                    let _e1083 = airCover_u0028_vf3_u003b_i1_u003b((&param_195), (&param_196));
                                    local_48 = (_e1081 * (1f - _e1083));
                                }
                                let _e1086 = local_48;
                                let _e1087 = fog;
                                fog = (_e1087 + _e1086);
                            }
                            let _e1089 = (*snowHaze);
                            if (_e1089 > 0f) {
                                let _e1091 = open;
                                if _e1091 {
                                    let _e1092 = (*snowHaze);
                                    local_49 = _e1092;
                                } else {
                                    let _e1093 = (*snowHaze);
                                    let _e1094 = p_20;
                                    param_197 = _e1094;
                                    param_198 = 1i;
                                    let _e1095 = airCover_u0028_vf3_u003b_i1_u003b((&param_197), (&param_198));
                                    local_49 = (_e1093 * (1f - _e1095));
                                }
                                let _e1098 = local_49;
                                let _e1099 = fog;
                                fog = (_e1099 + _e1098);
                            }
                            let _e1101 = p_20;
                            param_199 = _e1101;
                            let _e1102 = mistDensity_u0028_vf3_u003b((&param_199));
                            let _e1103 = fog;
                            fog = (_e1103 + _e1102);
                            let _e1105 = t_6;
                            let _e1107 = (*limit_3);
                            eighth = clamp(((8f * _e1105) / _e1107), 0f, 7.999f);
                            let _e1110 = eighth;
                            part_2 = i32(_e1110);
                            let _e1112 = part_2;
                            if (_e1112 == 0i) {
                                local_50 = 0f;
                            } else {
                                let _e1114 = part_2;
                                if (_e1114 <= 4i) {
                                    let _e1116 = part_2;
                                    let _e1119 = (*early)[(_e1116 - 1i)];
                                    local_51 = _e1119;
                                } else {
                                    let _e1120 = part_2;
                                    let _e1123 = (*late)[(_e1120 - 5i)];
                                    local_51 = _e1123;
                                }
                                let _e1124 = local_51;
                                local_50 = _e1124;
                            }
                            let _e1125 = local_50;
                            before_1 = _e1125;
                            let _e1126 = part_2;
                            if (_e1126 < 4i) {
                                let _e1128 = part_2;
                                let _e1130 = (*early)[_e1128];
                                local_52 = _e1130;
                            } else {
                                let _e1131 = part_2;
                                let _e1134 = (*late)[(_e1131 - 4i)];
                                local_52 = _e1134;
                            }
                            let _e1135 = local_52;
                            after = _e1135;
                            let _e1136 = before_1;
                            let _e1137 = after;
                            let _e1138 = eighth;
                            thicker = mix(_e1136, _e1137, fract(_e1138));
                            let _e1141 = fog;
                            let _e1142 = depth_3;
                            let _e1144 = thicker;
                            let _e1148 = area;
                            if _e1148 {
                                let _e1149 = g_5;
                                param_200 = _e1149;
                                let _e1150 = (*ray_14);
                                param_201 = _e1150;
                                let _e1151 = glow_2;
                                param_202 = _e1151.xyz;
                                let _e1153 = areaPhase_u0028_f1_u003b_vf3_u003b_vf3_u003b((&param_200), (&param_201), (&param_202));
                                local_53 = _e1153;
                            } else {
                                let _e1154 = g_5;
                                param_203 = _e1154;
                                let _e1155 = cosine_1;
                                param_204 = _e1155;
                                let _e1156 = phase_u0028_f1_u003b_f1_u003b((&param_203), (&param_204));
                                local_53 = _e1156;
                            }
                            let _e1157 = local_53;
                            let _e1159 = light_2;
                            light_2 = (_e1159 * ((_e1141 * exp((-(_e1142) - _e1144))) * _e1157));
                            let _e1161 = n_5;
                            let _e1162 = smoothTaps;
                            if (_e1161 < _e1162) {
                                let _e1164 = smoothTaps;
                                if (_e1164 > 5i) {
                                    let _e1166 = light_2;
                                    let _e1168 = h_3;
                                    let _e1170 = h_3;
                                    let _e1171 = h_3;
                                    let _e1173 = x_4;
                                    let _e1174 = x_4;
                                    let _e1179 = reaches;
                                    let _e1181 = smoothTaps;
                                    let _e1183 = b_8;
                                    let _e1184 = a_13;
                                    local_54 = (((((2f * _e1166) * _e1168) * inverseSqrt(((_e1170 * _e1171) + (_e1173 * _e1174)))) * _e1179) / (f32(_e1181) * (_e1183 - _e1184)));
                                } else {
                                    let _e1188 = n_5;
                                    indexable = array<f32, 5>(0.2369269f, 0.4786287f, 0.5688889f, 0.4786287f, 0.2369269f);
                                    let _e1190 = indexable[_e1188];
                                    let _e1191 = light_2;
                                    local_54 = (_e1190 * _e1191);
                                }
                                let _e1193 = local_54;
                                let _e1194 = total;
                                total = (_e1194 + _e1193);
                            } else {
                                let _e1196 = light_2;
                                if (_e1196 > 0f) {
                                    let _e1198 = light_2;
                                    let _e1199 = whole;
                                    whole = (_e1199 + _e1198);
                                    let _e1201 = light_2;
                                    let _e1202 = i_7;
                                    param_205 = _e1202;
                                    let _e1204 = settings_1[1u];
                                    param_206 = _e1204;
                                    let _e1206 = intensity_1[3u];
                                    param_207 = _e1206;
                                    let _e1207 = source_1;
                                    param_208 = _e1207.xyz;
                                    let _e1209 = p_20;
                                    param_209 = _e1209;
                                    let _e1210 = lampVisibility_u0028_i1_u003b_f1_u003b_f1_u003b_vf3_u003b_vf3_u003b((&param_205), (&param_206), (&param_207), (&param_208), (&param_209));
                                    let _e1212 = lit_3;
                                    lit_3 = (_e1212 + (_e1201 * _e1210));
                                }
                            }
                            continue;
                        } else {
                            break;
                        }
                        continuing {
                            let _e1214 = n_5;
                            n_5 = (_e1214 + 1i);
                        }
                    }
                    let _e1216 = whole;
                    if (_e1216 > 0f) {
                        let _e1218 = lit_3;
                        let _e1219 = whole;
                        let _e1221 = total;
                        total = (_e1221 * (_e1218 / _e1219));
                    }
                    let _e1223 = intensity_1;
                    let _e1226 = settings_1[2u];
                    let _e1228 = total;
                    let _e1231 = b_8;
                    let _e1232 = a_13;
                    let _e1235 = sum_2;
                    sum_2 = (_e1235 + ((((_e1223.xyz * _e1226) * _e1228) * 0.5f) * (_e1231 - _e1232)));
                    continue;
                } else {
                    break;
                }
                continuing {
                    let _e1237 = m;
                    m = (_e1237 + 1i);
                }
            }
            continue;
        } else {
            break;
        }
        continuing {
            let _e1239 = slice_1;
            slice_1 = (_e1239 + 1i);
        }
    }
    let _e1244 = unnamed_1.fogData[4i][1u];
    let _e1247 = unnamed_1.fogData[2i];
    let _e1250 = sum_2;
    return ((_e1247.xyz * _e1244) * _e1250);
}

fn coverSpan_u0028_vf3_u003b_vf3_u003b_f1_u003b(eye_7: ptr<function, vec3<f32>>, ray_15: ptr<function, vec3<f32>>, limit_4: ptr<function, f32>) -> vec2<f32> {
    var count_5: i32;
    var slant_1: vec2<f32>;
    var span_4: vec2<f32>;
    var i_8: i32;
    var lo_2: vec3<f32>;
    var hi_2: vec3<f32>;
    var h_4: f32;
    var edge_3: f32;
    var wider: f32;
    var q_10: vec2<f32>;
    var turn_2: vec2<f32>;
    var at_11: vec4<f32>;
    var by: vec4<f32>;
    var part_3: vec2<f32>;
    var local_55: vec2<f32>;
    var k_5: i32;
    var local_56: vec2<f32>;

    let _e313 = unnamed.rainMap[2i][2u];
    let _e317 = unnamed.rainMap[2i][3u];
    if ((_e313 + _e317) > 0.5f) {
        let _e320 = (*limit_4);
        return vec2<f32>(0f, _e320);
    }
    let _e325 = unnamed.weatherData[1i][3u];
    count_5 = i32(_e325);
    let _e329 = unnamed.weatherData[2i];
    let _e334 = unnamed.weatherData[3i][3u];
    slant_1 = (_e329.xy / vec2(max(_e334, 0.001f)));
    let _e338 = (*limit_4);
    span_4 = vec2<f32>(_e338, 0f);
    i_8 = 0i;
    loop {
        let _e340 = i_8;
        if (_e340 < 8i) {
            let _e342 = i_8;
            let _e343 = count_5;
            if (_e342 >= _e343) {
                break;
            }
            let _e345 = i_8;
            let _e350 = unnamed.weatherData[(4i + (2i * _e345))];
            lo_2 = _e350.xyz;
            let _e352 = i_8;
            let _e357 = unnamed.weatherData[(5i + (2i * _e352))];
            hi_2 = _e357.xyz;
            let _e360 = lo_2[1u];
            let _e362 = (*eye_7)[1u];
            h_4 = (_e360 - _e362);
            let _e364 = h_4;
            edge_3 = (0.081f + (0.03f * _e364));
            let _e368 = (*ray_15)[1u];
            wider = (-0.03f * _e368);
            let _e370 = (*eye_7);
            let _e372 = slant_1;
            let _e373 = h_4;
            q_10 = (_e370.xz - (_e372 * _e373));
            let _e376 = (*ray_15);
            let _e378 = slant_1;
            let _e380 = (*ray_15)[1u];
            turn_2 = (_e376.xz + (_e378 * _e380));
            let _e383 = q_10;
            let _e384 = lo_2;
            let _e386 = (_e383 - _e384.xz);
            let _e387 = hi_2;
            let _e389 = q_10;
            let _e390 = (_e387.xz - _e389);
            let _e396 = edge_3;
            at_11 = (vec4<f32>(_e386.x, _e386.y, _e390.x, _e390.y) + vec4(_e396));
            let _e399 = turn_2;
            let _e400 = turn_2;
            let _e401 = -(_e400);
            let _e407 = wider;
            by = (vec4<f32>(_e399.x, _e399.y, _e401.x, _e401.y) + vec4(_e407));
            let _e410 = (*limit_4);
            part_3 = vec2<f32>(0f, _e410);
            let _e413 = (*ray_15)[1u];
            if (abs(_e413) > 0.000001f) {
                let _e417 = (*ray_15)[1u];
                if (_e417 > 0f) {
                    let _e419 = (*limit_4);
                    let _e420 = h_4;
                    let _e422 = (*ray_15)[1u];
                    local_55 = vec2<f32>(0f, min(_e419, (_e420 / _e422)));
                } else {
                    let _e426 = h_4;
                    let _e428 = (*ray_15)[1u];
                    let _e431 = (*limit_4);
                    local_55 = vec2<f32>(max(0f, (_e426 / _e428)), _e431);
                }
                let _e433 = local_55;
                part_3 = _e433;
            } else {
                let _e434 = h_4;
                if (_e434 < 0f) {
                    continue;
                }
            }
            k_5 = 0i;
            loop {
                let _e436 = k_5;
                if (_e436 < 4i) {
                    let _e438 = k_5;
                    let _e440 = by[_e438];
                    if (abs(_e440) > 0.000001f) {
                        let _e443 = k_5;
                        let _e445 = by[_e443];
                        if (_e445 > 0f) {
                            let _e448 = part_3[0u];
                            let _e449 = k_5;
                            let _e451 = at_11[_e449];
                            let _e453 = k_5;
                            let _e455 = by[_e453];
                            let _e459 = part_3[1u];
                            local_56 = vec2<f32>(max(_e448, (-(_e451) / _e455)), _e459);
                        } else {
                            let _e462 = part_3[0u];
                            let _e464 = part_3[1u];
                            let _e465 = k_5;
                            let _e467 = at_11[_e465];
                            let _e469 = k_5;
                            let _e471 = by[_e469];
                            local_56 = vec2<f32>(_e462, min(_e464, (-(_e467) / _e471)));
                        }
                        let _e475 = local_56;
                        part_3 = _e475;
                    } else {
                        let _e476 = k_5;
                        let _e478 = at_11[_e476];
                        if (_e478 < 0f) {
                            part_3[1u] = 0f;
                        }
                    }
                    continue;
                } else {
                    break;
                }
                continuing {
                    let _e481 = k_5;
                    k_5 = (_e481 + 1i);
                }
            }
            let _e484 = part_3[1u];
            let _e486 = part_3[0u];
            if (_e484 > _e486) {
                let _e489 = span_4[0u];
                let _e491 = part_3[0u];
                let _e494 = span_4[1u];
                let _e496 = part_3[1u];
                span_4 = vec2<f32>(min(_e489, _e491), max(_e494, _e496));
            }
            continue;
        } else {
            break;
        }
        continuing {
            let _e499 = i_8;
            i_8 = (_e499 + 1i);
        }
    }
    let _e501 = span_4;
    return _e501;
}

fn march_u0028_vf3_u003b_vf3_u003b_vf3_u003b_f1_u003b_i1_u003b_f1_u003b_vi2_u003b_vf3_u003b_f1_u003b(eye_8: ptr<function, vec3<f32>>, ray_16: ptr<function, vec3<f32>>, l_4: ptr<function, vec3<f32>>, limit_5: ptr<function, f32>, steps_1: ptr<function, i32>, offset_3: ptr<function, f32>, tile_4: ptr<function, vec2<i32>>, scattered_1: ptr<function, vec3<f32>>, transmittance: ptr<function, f32>) {
    var time_3: f32;
    var g_6: f32;
    var volumes_1: i32;
    var clouds_2: bool;
    var sunPhase: f32;
    var local_57: f32;
    var param_210: f32;
    var param_211: f32;
    var sunlit: bool;
    var rainHaze_1: f32;
    var snowHaze_1: f32;
    var lamps: bool;
    var halos: bool;
    var cover_4: vec2<f32>;
    var local_58: vec2<f32>;
    var param_212: vec3<f32>;
    var param_213: vec3<f32>;
    var param_214: f32;
    var haze: f32;
    var param_215: vec3<f32>;
    var param_216: vec3<f32>;
    var param_217: f32;
    var param_218: vec3<f32>;
    var param_219: vec3<f32>;
    var param_220: f32;
    var param_221: f32;
    var param_222: vec2<i32>;
    var param_223: f32;
    var param_224: f32;
    var param_225: vec2<f32>;
    var param_226: vec4<f32>;
    var param_227: vec4<f32>;
    var span_5: vec2<f32>;
    var param_228: vec3<f32>;
    var param_229: vec3<f32>;
    var param_230: f32;
    var param_231: i32;
    var even_1: f32;
    var crossed: f32;
    var extra: f32;
    var sparse: f32;
    var dense: f32;
    var local_59: f32;
    var enter_1: f32;
    var local_60: f32;
    var leave: f32;
    var early_1: vec4<f32>;
    var late_1: vec4<f32>;
    var thicker_1: f32;
    var k_6: i32;
    var share_3: f32;
    var t_7: f32;
    var dt_1: f32;
    var within: bool;
    var local_61: f32;
    var p_21: vec3<f32>;
    var fog_1: f32;
    var base: f32;
    var open_1: bool;
    var local_62: f32;
    var param_232: vec3<f32>;
    var param_233: i32;
    var local_63: f32;
    var param_234: vec3<f32>;
    var param_235: i32;
    var param_236: vec3<f32>;
    var extinction: f32;
    var smoke: vec3<f32>;
    var v_5: i32;
    var density_4: f32;
    var param_237: i32;
    var param_238: vec3<f32>;
    var param_239: f32;
    var material: vec4<f32>;
    var sun_2: f32;
    var local_64: f32;
    var param_240: vec3<f32>;
    var param_241: vec3<f32>;
    var param_242: vec3<f32>;
    var param_243: vec3<f32>;
    var param_244: vec4<f32>;
    var param_245: vec4<f32>;
    var light_3: vec3<f32>;
    var source_2: vec3<f32>;
    var param_246: vec3<f32>;
    var param_247: f32;
    var param_248: vec2<i32>;
    var param_249: vec3<f32>;
    var param_250: f32;
    var fade: f32;
    var passed: vec4<f32>;
    var param_251: vec3<f32>;
    var param_252: vec3<f32>;
    var param_253: f32;
    var param_254: f32;
    var param_255: vec2<i32>;
    var param_256: f32;
    var param_257: f32;
    var param_258: vec2<f32>;
    var param_259: vec4<f32>;
    var param_260: vec4<f32>;
    var phi_5833_: bool;
    var phi_5865_: bool;
    var phi_5883_: bool;
    var phi_5898_: bool;
    var phi_5928_: bool;
    var phi_5936_: bool;
    var phi_6191_: bool;
    var phi_6356_: bool;

    let _e403 = unnamed_1.fogData[0i][3u];
    time_3 = _e403;
    let _e407 = unnamed_1.fogData[3i][2u];
    g_6 = _e407;
    let _e411 = unnamed_1.fogData[5i][3u];
    volumes_1 = i32(_e411);
    let _e416 = unnamed_1.fogData[6i][1u];
    let _e417 = (_e416 > 0f);
    phi_5833_ = _e417;
    if _e417 {
        let _e421 = unnamed_1.fogData[7i][3u];
        phi_5833_ = (_e421 > 0f);
    }
    let _e424 = phi_5833_;
    clouds_2 = _e424;
    let _e425 = (*l_4);
    let _e426 = (*l_4);
    if (dot(_e425, _e426) > 0f) {
        let _e432 = unnamed_1.fogData[4i][0u];
        local_57 = _e432;
    } else {
        local_57 = 0f;
    }
    let _e433 = local_57;
    let _e435 = (*ray_16);
    let _e436 = (*l_4);
    let _e438 = g_6;
    param_210 = _e438;
    param_211 = dot(_e435, _e436);
    let _e439 = phase_u0028_f1_u003b_f1_u003b((&param_210), (&param_211));
    sunPhase = ((3.1415927f * _e433) * _e439);
    let _e441 = sunPhase;
    let _e442 = (_e441 > 0f);
    phi_5865_ = _e442;
    if _e442 {
        let _e445 = unnamed_1.fogData[48i];
        phi_5865_ = any((_e445.xyz > vec3<f32>(0f, 0f, 0f)));
    }
    let _e450 = phi_5865_;
    sunlit = _e450;
    let _e454 = unnamed.weatherData[0i][3u];
    rainHaze_1 = (0.012f * _e454);
    let _e459 = unnamed.weatherData[2i][2u];
    snowHaze_1 = (0.03f * _e459);
    let _e464 = unnamed_1.fogData[4i][1u];
    let _e465 = (_e464 > 0f);
    phi_5883_ = _e465;
    if _e465 {
        let _e469 = unnamed.localLights[0i][0u];
        phi_5883_ = (_e469 > 0.5f);
    }
    let _e472 = phi_5883_;
    lamps = _e472;
    let _e473 = lamps;
    phi_5898_ = _e473;
    if _e473 {
        let _e477 = unnamed_1.fogData[2i][3u];
        let _e478 = rainHaze_1;
        let _e480 = snowHaze_1;
        let _e485 = unnamed_1.fogData[54i][2u];
        phi_5898_ = ((((_e477 + _e478) + _e480) + _e485) > 0f);
    }
    let _e489 = phi_5898_;
    halos = _e489;
    let _e490 = rainHaze_1;
    let _e491 = snowHaze_1;
    if ((_e490 + _e491) > 0f) {
        let _e494 = (*eye_8);
        param_212 = _e494;
        let _e495 = (*ray_16);
        param_213 = _e495;
        let _e496 = (*limit_5);
        param_214 = _e496;
        let _e497 = coverSpan_u0028_vf3_u003b_vf3_u003b_f1_u003b((&param_212), (&param_213), (&param_214));
        local_58 = _e497;
    } else {
        let _e498 = (*limit_5);
        local_58 = vec2<f32>(_e498, 0f);
    }
    let _e500 = local_58;
    cover_4 = _e500;
    let _e501 = sunlit;
    let _e503 = volumes_1;
    let _e505 = (!(_e501) && (_e503 == 0i));
    phi_5928_ = _e505;
    if _e505 {
        let _e509 = unnamed_1.fogData[54i][2u];
        phi_5928_ = (_e509 <= 0f);
    }
    let _e512 = phi_5928_;
    phi_5936_ = _e512;
    if _e512 {
        let _e514 = cover_4[1u];
        let _e516 = cover_4[0u];
        phi_5936_ = (_e514 <= _e516);
    }
    let _e519 = phi_5936_;
    if _e519 {
        let _e520 = rainHaze_1;
        let _e521 = snowHaze_1;
        haze = (_e520 + _e521);
        let _e523 = (*eye_8);
        param_215 = _e523;
        let _e524 = (*ray_16);
        param_216 = _e524;
        let _e525 = (*limit_5);
        param_217 = _e525;
        let _e526 = fogDepth_u0028_vf3_u003b_vf3_u003b_f1_u003b((&param_215), (&param_216), (&param_217));
        let _e528 = haze;
        let _e529 = (*limit_5);
        (*transmittance) = exp((-(_e526) - (_e528 * _e529)));
        let _e535 = unnamed_1.fogData[2i];
        let _e539 = unnamed_1.fogData[5i];
        let _e542 = (*transmittance);
        (*scattered_1) = ((_e535.xyz * _e539.xyz) * (1f - _e542));
        let _e545 = halos;
        if _e545 {
            let _e546 = haze;
            let _e547 = (*limit_5);
            let _e550 = haze;
            let _e551 = (*limit_5);
            let _e554 = (*eye_8);
            param_218 = _e554;
            let _e555 = (*ray_16);
            param_219 = _e555;
            let _e556 = (*limit_5);
            param_220 = _e556;
            let _e557 = (*offset_3);
            param_221 = _e557;
            let _e558 = (*tile_4);
            param_222 = _e558;
            let _e559 = rainHaze_1;
            param_223 = _e559;
            let _e560 = snowHaze_1;
            param_224 = _e560;
            let _e561 = cover_4;
            param_225 = _e561;
            param_226 = (vec4<f32>(0.125f, 0.25f, 0.375f, 0.5f) * (_e546 * _e547));
            param_227 = (vec4<f32>(0.625f, 0.75f, 0.875f, 1f) * (_e550 * _e551));
            let _e562 = lampGlow_u0028_vf3_u003b_vf3_u003b_f1_u003b_f1_u003b_vi2_u003b_f1_u003b_f1_u003b_vf2_u003b_vf4_u003b_vf4_u003b((&param_218), (&param_219), (&param_220), (&param_221), (&param_222), (&param_223), (&param_224), (&param_225), (&param_226), (&param_227));
            let _e563 = (*scattered_1);
            (*scattered_1) = (_e563 + _e562);
        }
        return;
    }
    let _e565 = (*eye_8);
    param_228 = _e565;
    let _e566 = (*ray_16);
    param_229 = _e566;
    let _e567 = (*limit_5);
    param_230 = _e567;
    let _e568 = volumes_1;
    param_231 = _e568;
    let _e569 = boxSpan_u0028_vf3_u003b_vf3_u003b_f1_u003b_i1_u003b((&param_228), (&param_229), (&param_230), (&param_231));
    span_5 = _e569;
    let _e570 = (*limit_5);
    let _e571 = (*steps_1);
    even_1 = (_e570 / f32(_e571));
    let _e575 = span_5[1u];
    let _e577 = span_5[0u];
    crossed = max((_e575 - _e577), 0f);
    let _e580 = crossed;
    let _e581 = (*limit_5);
    let _e585 = crossed;
    let _e587 = crossed;
    let _e588 = even_1;
    extra = (((0.5f * (1f - (_e580 / _e581))) * _e585) / (_e587 + _e588));
    let _e591 = extra;
    let _e593 = (*limit_5);
    sparse = ((1f - _e591) / _e593);
    let _e595 = crossed;
    if (_e595 > 0f) {
        let _e597 = sparse;
        let _e598 = extra;
        let _e599 = crossed;
        local_59 = (_e597 + (_e598 / _e599));
    } else {
        let _e602 = sparse;
        local_59 = _e602;
    }
    let _e603 = local_59;
    dense = _e603;
    let _e604 = crossed;
    if (_e604 > 0f) {
        let _e607 = span_5[0u];
        let _e608 = sparse;
        local_60 = (_e607 * _e608);
    } else {
        local_60 = 2f;
    }
    let _e610 = local_60;
    enter_1 = _e610;
    let _e611 = enter_1;
    let _e612 = crossed;
    let _e613 = dense;
    leave = (_e611 + (_e612 * _e613));
    (*scattered_1) = vec3<f32>(0f, 0f, 0f);
    (*transmittance) = 1f;
    early_1 = vec4<f32>(0f, 0f, 0f, 0f);
    late_1 = vec4<f32>(0f, 0f, 0f, 0f);
    thicker_1 = 0f;
    k_6 = 0i;
    loop {
        let _e616 = k_6;
        if (_e616 < 256i) {
            let _e618 = k_6;
            let _e619 = (*steps_1);
            if (_e618 >= _e619) {
                break;
            }
            let _e621 = k_6;
            let _e623 = (*offset_3);
            let _e625 = (*steps_1);
            share_3 = ((f32(_e621) + _e623) / f32(_e625));
            let _e628 = share_3;
            let _e629 = sparse;
            t_7 = (_e628 / _e629);
            let _e631 = even_1;
            dt_1 = _e631;
            let _e632 = extra;
            if (_e632 > 0f) {
                let _e634 = share_3;
                let _e635 = enter_1;
                let _e637 = share_3;
                let _e638 = leave;
                within = ((_e634 >= _e635) && (_e637 < _e638));
                let _e641 = share_3;
                let _e642 = enter_1;
                if (_e641 >= _e642) {
                    let _e644 = within;
                    if _e644 {
                        let _e646 = span_5[0u];
                        let _e647 = share_3;
                        let _e648 = enter_1;
                        let _e650 = dense;
                        local_61 = (_e646 + ((_e647 - _e648) / _e650));
                    } else {
                        let _e654 = span_5[1u];
                        let _e655 = share_3;
                        let _e656 = leave;
                        let _e658 = sparse;
                        local_61 = (_e654 + ((_e655 - _e656) / _e658));
                    }
                    let _e661 = local_61;
                    t_7 = _e661;
                }
                let _e662 = (*steps_1);
                let _e664 = within;
                let _e665 = dense;
                let _e666 = sparse;
                dt_1 = (1f / (f32(_e662) * select(_e666, _e665, _e664)));
            }
            let _e670 = (*eye_8);
            let _e671 = (*ray_16);
            let _e672 = t_7;
            p_21 = (_e670 + (_e671 * _e672));
            let _e678 = unnamed_1.fogData[2i][3u];
            let _e682 = unnamed_1.fogData[3i][1u];
            let _e685 = p_21[1u];
            let _e689 = unnamed_1.fogData[3i][0u];
            fog_1 = (_e678 * exp((-(_e682) * max((_e685 - _e689), 0f))));
            let _e695 = fog_1;
            base = _e695;
            let _e696 = t_7;
            let _e698 = cover_4[0u];
            let _e699 = (_e696 < _e698);
            phi_6191_ = _e699;
            if !(_e699) {
                let _e701 = t_7;
                let _e703 = cover_4[1u];
                phi_6191_ = (_e701 > _e703);
            }
            let _e706 = phi_6191_;
            open_1 = _e706;
            let _e707 = rainHaze_1;
            if (_e707 > 0f) {
                let _e709 = open_1;
                if _e709 {
                    let _e710 = rainHaze_1;
                    local_62 = _e710;
                } else {
                    let _e711 = rainHaze_1;
                    let _e712 = p_21;
                    param_232 = _e712;
                    param_233 = 0i;
                    let _e713 = airCover_u0028_vf3_u003b_i1_u003b((&param_232), (&param_233));
                    local_62 = (_e711 * (1f - _e713));
                }
                let _e716 = local_62;
                let _e717 = fog_1;
                fog_1 = (_e717 + _e716);
            }
            let _e719 = snowHaze_1;
            if (_e719 > 0f) {
                let _e721 = open_1;
                if _e721 {
                    let _e722 = snowHaze_1;
                    local_63 = _e722;
                } else {
                    let _e723 = snowHaze_1;
                    let _e724 = p_21;
                    param_234 = _e724;
                    param_235 = 1i;
                    let _e725 = airCover_u0028_vf3_u003b_i1_u003b((&param_234), (&param_235));
                    local_63 = (_e723 * (1f - _e725));
                }
                let _e728 = local_63;
                let _e729 = fog_1;
                fog_1 = (_e729 + _e728);
            }
            let _e731 = p_21;
            param_236 = _e731;
            let _e732 = mistDensity_u0028_vf3_u003b((&param_236));
            let _e733 = fog_1;
            fog_1 = (_e733 + _e732);
            let _e735 = fog_1;
            extinction = _e735;
            smoke = vec3<f32>(0f, 0f, 0f);
            v_5 = 0i;
            loop {
                let _e736 = v_5;
                if (_e736 < 8i) {
                    let _e738 = v_5;
                    let _e739 = volumes_1;
                    if (_e738 >= _e739) {
                        break;
                    }
                    let _e741 = v_5;
                    param_237 = _e741;
                    let _e742 = p_21;
                    param_238 = _e742;
                    let _e743 = time_3;
                    param_239 = _e743;
                    let _e744 = volumeDensity_u0028_i1_u003b_vf3_u003b_f1_u003b((&param_237), (&param_238), (&param_239));
                    density_4 = _e744;
                    let _e745 = density_4;
                    if (_e745 <= 0f) {
                        continue;
                    }
                    let _e747 = v_5;
                    let _e753 = unnamed_1.fogData[((8i + (5i * _e747)) + 1i)];
                    material = _e753;
                    let _e754 = density_4;
                    let _e755 = extinction;
                    extinction = (_e755 + _e754);
                    let _e757 = material;
                    let _e759 = density_4;
                    let _e761 = smoke;
                    smoke = (_e761 + (_e757.xyz * _e759));
                    continue;
                } else {
                    break;
                }
                continuing {
                    let _e763 = v_5;
                    v_5 = (_e763 + 1i);
                }
            }
            let _e765 = extinction;
            if (_e765 <= 0.0000001f) {
                continue;
            }
            let _e767 = sunlit;
            if _e767 {
                let _e768 = p_21;
                param_240 = _e768;
                let _e769 = sunShadow_u0028_vf3_u003b((&param_240));
                local_64 = _e769;
            } else {
                local_64 = 0f;
            }
            let _e770 = local_64;
            sun_2 = _e770;
            let _e771 = sun_2;
            if (_e771 > 0f) {
                let _e773 = p_21;
                param_241 = _e773;
                let _e774 = smokeSun_u0028_vf3_u003b((&param_241));
                let _e775 = sun_2;
                sun_2 = (_e775 * _e774);
            }
            let _e777 = clouds_2;
            let _e778 = sun_2;
            if (_e777 && (_e778 > 0f)) {
                let _e781 = p_21;
                param_242 = _e781;
                let _e782 = (*l_4);
                param_243 = _e782;
                let _e784 = unnamed.cloudLayer;
                param_244 = _e784;
                let _e786 = unnamed.cloudMap;
                param_245 = _e786;
                let _e787 = cloudShadow_u0028_vf3_u003b_vf3_u003b_vf4_u003b_vf4_u003b((&param_242), (&param_243), (&param_244), (&param_245));
                let _e788 = sun_2;
                sun_2 = (_e788 * _e787);
            }
            let _e790 = sunPhase;
            let _e791 = sun_2;
            let _e795 = unnamed_1.fogData[48i];
            let _e800 = unnamed_1.fogData[5i];
            light_3 = ((_e795.xyz * (_e790 * _e791)) + _e800.xyz);
            let _e805 = unnamed_1.fogData[2i];
            let _e807 = fog_1;
            let _e809 = smoke;
            let _e811 = light_3;
            source_2 = (((_e805.xyz * _e807) + _e809) * _e811);
            let _e813 = lamps;
            phi_6356_ = _e813;
            if _e813 {
                let _e814 = smoke;
                phi_6356_ = any((_e814 > vec3<f32>(0f, 0f, 0f)));
            }
            let _e818 = phi_6356_;
            if _e818 {
                let _e819 = smoke;
                let _e823 = unnamed_1.fogData[4i][1u];
                let _e825 = p_21;
                param_246 = _e825;
                let _e826 = t_7;
                param_247 = _e826;
                let _e827 = (*tile_4);
                param_248 = _e827;
                let _e828 = (*ray_16);
                param_249 = _e828;
                let _e829 = g_6;
                param_250 = _e829;
                let _e830 = localScatter_u0028_vf3_u003b_f1_u003b_vi2_u003b_vf3_u003b_f1_u003b((&param_246), (&param_247), (&param_248), (&param_249), (&param_250));
                let _e832 = source_2;
                source_2 = (_e832 + ((_e819 * _e823) * _e830));
            }
            let _e834 = extinction;
            let _e836 = dt_1;
            fade = exp((-(_e834) * _e836));
            let _e839 = (*transmittance);
            let _e840 = source_2;
            let _e842 = fade;
            let _e845 = extinction;
            let _e848 = (*scattered_1);
            (*scattered_1) = (_e848 + (((_e840 * _e839) * (1f - _e842)) / vec3(_e845)));
            let _e850 = fade;
            let _e851 = (*transmittance);
            (*transmittance) = (_e851 * _e850);
            let _e853 = extinction;
            let _e854 = base;
            let _e856 = dt_1;
            let _e858 = thicker_1;
            thicker_1 = (_e858 + ((_e853 - _e854) * _e856));
            let _e860 = t_7;
            let _e861 = dt_1;
            passed = vec4((_e860 + (0.5f * _e861)));
            let _e865 = early_1;
            let _e866 = thicker_1;
            let _e868 = (*limit_5);
            let _e870 = passed;
            early_1 = select(_e865, vec4(_e866), ((vec4<f32>(0.125f, 0.25f, 0.375f, 0.5f) * _e868) >= _e870));
            let _e873 = late_1;
            let _e874 = thicker_1;
            let _e876 = (*limit_5);
            let _e878 = passed;
            late_1 = select(_e873, vec4(_e874), ((vec4<f32>(0.625f, 0.75f, 0.875f, 2f) * _e876) >= _e878));
            continue;
        } else {
            break;
        }
        continuing {
            let _e881 = k_6;
            k_6 = (_e881 + 1i);
        }
    }
    let _e883 = halos;
    if _e883 {
        let _e884 = (*eye_8);
        param_251 = _e884;
        let _e885 = (*ray_16);
        param_252 = _e885;
        let _e886 = (*limit_5);
        param_253 = _e886;
        let _e887 = (*offset_3);
        param_254 = _e887;
        let _e888 = (*tile_4);
        param_255 = _e888;
        let _e889 = rainHaze_1;
        param_256 = _e889;
        let _e890 = snowHaze_1;
        param_257 = _e890;
        let _e891 = cover_4;
        param_258 = _e891;
        let _e892 = early_1;
        param_259 = _e892;
        let _e893 = late_1;
        param_260 = _e893;
        let _e894 = lampGlow_u0028_vf3_u003b_vf3_u003b_f1_u003b_f1_u003b_vi2_u003b_f1_u003b_f1_u003b_vf2_u003b_vf4_u003b_vf4_u003b((&param_251), (&param_252), (&param_253), (&param_254), (&param_255), (&param_256), (&param_257), (&param_258), (&param_259), (&param_260));
        let _e895 = (*scattered_1);
        (*scattered_1) = (_e895 + _e894);
    }
    return;
}

fn sameBoxes_u0028_vf3_u003b_vf3_u003b_f1_u003b_vf4_u003b(eye_9: ptr<function, vec3<f32>>, ray_17: ptr<function, vec3<f32>>, limit_6: ptr<function, f32>, other_1: ptr<function, vec4<f32>>) -> bool {
    var volumes_2: i32;
    var v_6: i32;
    var a_14: vec2<f32>;
    var param_261: i32;
    var param_262: vec3<f32>;
    var param_263: vec3<f32>;
    var param_264: f32;
    var b_9: vec2<f32>;
    var param_265: i32;
    var param_266: vec3<f32>;
    var param_267: vec3<f32>;
    var param_268: f32;
    var phi_6599_: bool;
    var phi_6616_: bool;

    let _e309 = unnamed_1.fogData[5i][3u];
    volumes_2 = i32(_e309);
    v_6 = 0i;
    loop {
        let _e311 = v_6;
        if (_e311 < 8i) {
            let _e313 = v_6;
            let _e314 = volumes_2;
            if (_e313 >= _e314) {
                break;
            }
            let _e316 = v_6;
            let _e323 = unnamed_1.fogData[((8i + (5i * _e316)) + 4i)][0u];
            if (_e323 <= 0f) {
                continue;
            }
            let _e325 = v_6;
            param_261 = _e325;
            let _e326 = (*eye_9);
            param_262 = _e326;
            let _e327 = (*ray_17);
            param_263 = _e327;
            let _e328 = (*limit_6);
            param_264 = _e328;
            let _e329 = boxPart_u0028_i1_u003b_vf3_u003b_vf3_u003b_f1_u003b((&param_261), (&param_262), (&param_263), (&param_264));
            a_14 = _e329;
            let _e330 = v_6;
            param_265 = _e330;
            let _e331 = (*eye_9);
            param_266 = _e331;
            let _e332 = (*other_1);
            param_267 = _e332.xyz;
            let _e335 = (*other_1)[3u];
            param_268 = _e335;
            let _e336 = boxPart_u0028_i1_u003b_vf3_u003b_vf3_u003b_f1_u003b((&param_265), (&param_266), (&param_267), (&param_268));
            b_9 = _e336;
            let _e338 = a_14[1u];
            let _e340 = a_14[0u];
            let _e341 = (_e338 <= _e340);
            phi_6599_ = _e341;
            if _e341 {
                let _e343 = b_9[1u];
                let _e345 = b_9[0u];
                phi_6599_ = (_e343 <= _e345);
            }
            let _e348 = phi_6599_;
            if _e348 {
                continue;
            }
            let _e350 = a_14[1u];
            let _e352 = a_14[0u];
            let _e353 = (_e350 <= _e352);
            phi_6616_ = _e353;
            if !(_e353) {
                let _e356 = b_9[1u];
                let _e358 = b_9[0u];
                phi_6616_ = (_e356 <= _e358);
            }
            let _e361 = phi_6616_;
            if _e361 {
                return false;
            }
            let _e363 = a_14[0u];
            let _e365 = b_9[0u];
            let _e369 = a_14[1u];
            let _e371 = b_9[1u];
            let _e375 = v_6;
            let _e382 = unnamed_1.fogData[((8i + (5i * _e375)) + 1i)][3u];
            if ((max(abs((_e363 - _e365)), abs((_e369 - _e371))) * _e382) > 0.05f) {
                return false;
            }
            continue;
        } else {
            break;
        }
        continuing {
            let _e385 = v_6;
            v_6 = (_e385 + 1i);
        }
    }
    return true;
}

fn densest_u0028_vf3_u003b_vf3_u003b_f1_u003b_f1_u003b(eye_10: ptr<function, vec3<f32>>, ray_18: ptr<function, vec3<f32>>, near_2: ptr<function, f32>, far_2: ptr<function, f32>) -> f32 {
    var low_4: f32;
    var sum_3: f32;
    var k_7: i32;
    var p_22: vec3<f32>;
    var here_2: vec2<f32>;
    var param_269: vec2<f32>;
    var volumes_3: i32;
    var v_7: i32;
    var part_4: vec2<f32>;
    var param_270: i32;
    var param_271: vec3<f32>;
    var param_272: vec3<f32>;
    var param_273: f32;
    var sphere_1: vec4<f32>;
    var local_65: vec3<f32>;
    var middle_2: f32;
    var r2_3: f32;
    var inside_5: f32;
    var reach_2: f32;
    var depth_4: f32;
    var phi_6736_: bool;
    var phi_6858_: bool;

    let _e315 = (*eye_10)[1u];
    let _e317 = (*ray_18)[1u];
    let _e318 = (*near_2);
    let _e322 = (*eye_10)[1u];
    let _e324 = (*ray_18)[1u];
    let _e325 = (*far_2);
    low_4 = min((_e315 + (_e317 * _e318)), (_e322 + (_e324 * _e325)));
    let _e332 = unnamed_1.fogData[2i][3u];
    let _e336 = unnamed_1.fogData[3i][1u];
    let _e338 = low_4;
    let _e342 = unnamed_1.fogData[3i][0u];
    let _e351 = unnamed.weatherData[0i][3u];
    let _e357 = unnamed.weatherData[2i][2u];
    sum_3 = (((_e332 * exp((-(_e336) * max((_e338 - _e342), 0f)))) + (0.012f * _e351)) + (0.03f * _e357));
    let _e363 = unnamed_1.fogData[54i][2u];
    if (_e363 > 0f) {
        k_7 = 0i;
        loop {
            let _e365 = k_7;
            if (_e365 < 3i) {
                let _e367 = (*eye_10);
                let _e368 = (*ray_18);
                let _e369 = (*near_2);
                let _e370 = (*far_2);
                let _e371 = k_7;
                p_22 = (_e367 + (_e368 * mix(_e369, _e370, (0.5f * f32(_e371)))));
                let _e377 = p_22;
                param_269 = _e377.xz;
                let _e379 = mistAt_u0028_vf2_u003b((&param_269));
                here_2 = _e379;
                let _e381 = here_2[1u];
                let _e382 = (_e381 > 0f);
                phi_6736_ = _e382;
                if _e382 {
                    let _e384 = p_22[1u];
                    let _e386 = here_2[0u];
                    let _e390 = unnamed_1.fogData[54i][0u];
                    let _e395 = unnamed_1.fogData[54i][3u];
                    let _e399 = unnamed_1.fogData[54i][1u];
                    phi_6736_ = (_e384 < ((_e386 + _e390) + (_e395 * _e399)));
                }
                let _e404 = phi_6736_;
                if _e404 {
                    let _e408 = unnamed_1.fogData[54i][2u];
                    let _e409 = sum_3;
                    sum_3 = (_e409 + _e408);
                    break;
                }
                continue;
            } else {
                break;
            }
            continuing {
                let _e411 = k_7;
                k_7 = (_e411 + 1i);
            }
        }
    }
    let _e416 = unnamed_1.fogData[5i][3u];
    volumes_3 = i32(_e416);
    v_7 = 0i;
    loop {
        let _e418 = v_7;
        if (_e418 < 8i) {
            let _e420 = v_7;
            let _e421 = volumes_3;
            if (_e420 >= _e421) {
                break;
            }
            let _e423 = v_7;
            let _e430 = unnamed_1.fogData[((8i + (5i * _e423)) + 4i)][0u];
            if (_e430 > 0f) {
                let _e432 = v_7;
                param_270 = _e432;
                let _e433 = (*eye_10);
                param_271 = _e433;
                let _e434 = (*ray_18);
                param_272 = _e434;
                let _e435 = (*far_2);
                param_273 = _e435;
                let _e436 = boxPart_u0028_i1_u003b_vf3_u003b_vf3_u003b_f1_u003b((&param_270), (&param_271), (&param_272), (&param_273));
                part_4 = _e436;
                let _e438 = part_4[1u];
                let _e440 = part_4[0u];
                let _e441 = (*near_2);
                if (_e438 > max(_e440, _e441)) {
                    let _e444 = v_7;
                    let _e451 = unnamed_1.fogData[((8i + (5i * _e444)) + 1i)][3u];
                    let _e453 = sum_3;
                    sum_3 = (_e453 + (1.7f * _e451));
                }
                continue;
            }
            let _e455 = v_7;
            let _e461 = unnamed_1.fogData[((8i + (5i * _e455)) + 0i)];
            sphere_1 = _e461;
            let _e462 = sphere_1;
            let _e464 = (*eye_10);
            local_65 = (_e462.xyz - _e464);
            let _e466 = local_65;
            let _e467 = (*ray_18);
            middle_2 = dot(_e466, _e467);
            let _e470 = sphere_1[3u];
            let _e472 = sphere_1[3u];
            r2_3 = (_e470 * _e472);
            let _e474 = r2_3;
            let _e475 = local_65;
            let _e476 = local_65;
            let _e478 = middle_2;
            let _e479 = middle_2;
            inside_5 = (_e474 - (dot(_e475, _e476) - (_e478 * _e479)));
            let _e483 = inside_5;
            if (_e483 <= 0f) {
                continue;
            }
            let _e485 = inside_5;
            reach_2 = sqrt(_e485);
            let _e487 = inside_5;
            let _e488 = r2_3;
            depth_4 = (_e487 / _e488);
            let _e490 = middle_2;
            let _e491 = reach_2;
            let _e493 = (*far_2);
            let _e494 = ((_e490 - _e491) < _e493);
            phi_6858_ = _e494;
            if _e494 {
                let _e495 = middle_2;
                let _e496 = reach_2;
                let _e498 = (*near_2);
                phi_6858_ = ((_e495 + _e496) > _e498);
            }
            let _e501 = phi_6858_;
            if _e501 {
                let _e502 = depth_4;
                let _e504 = depth_4;
                let _e506 = v_7;
                let _e513 = unnamed_1.fogData[((8i + (5i * _e506)) + 1i)][3u];
                let _e515 = sum_3;
                sum_3 = (_e515 + (((1.7f * _e502) * _e504) * _e513));
            }
            continue;
        } else {
            break;
        }
        continuing {
            let _e517 = v_7;
            v_7 = (_e517 + 1i);
        }
    }
    let _e519 = sum_3;
    return _e519;
}

fn ndcAt_u0028_vf2_u003b_vi2_u003b(position_1: ptr<function, vec2<f32>>, size_7: ptr<function, vec2<i32>>) -> vec2<f32> {
    var ndc: vec2<f32>;

    let _e293 = (*position_1);
    let _e294 = (*size_7);
    ndc = (((_e293 / vec2<f32>(_e294)) * 2f) - vec2(1f));
    let _e301 = ndc[1u];
    ndc[1u] = -(_e301);
    let _e304 = ndc;
    return _e304;
}

fn marchedRay_u0028_vi2_u003b_vi2_u003b(at_12: ptr<function, vec2<i32>>, size_8: ptr<function, vec2<i32>>) -> vec4<f32> {
    var texel_5: vec2<i32>;
    var hit: vec4<f32>;
    var param_274: vec2<f32>;
    var param_275: vec2<i32>;
    var path: vec3<f32>;
    var dist_1: f32;
    var local_66: vec4<f32>;

    let _e299 = (*at_12);
    texel_5 = (vec2(2i) * _e299);
    let _e304 = unnamed_1.fogMatrices[0i];
    let _e305 = texel_5;
    param_274 = (vec2<f32>(_e305) + vec2(1f));
    let _e309 = (*size_8);
    param_275 = _e309;
    let _e310 = ndcAt_u0028_vf2_u003b_vi2_u003b((&param_274), (&param_275));
    let _e311 = texel_5;
    let _e312 = textureLoad(sceneDepthTexture, _e311, 0i);
    hit = (_e304 * vec4<f32>(_e310.x, _e310.y, _e312.x, 1f));
    let _e318 = hit;
    let _e321 = hit[3u];
    let _e326 = unnamed_1.fogData[0i];
    path = ((_e318.xyz / vec3(_e321)) - _e326.xyz);
    let _e329 = path;
    dist_1 = length(_e329);
    let _e331 = dist_1;
    let _e333 = dist_1;
    if ((_e331 > 0.00001f) && (_e333 < 1000000000000000000000000000000f)) {
        let _e336 = path;
        let _e337 = dist_1;
        let _e339 = (_e336 / vec3(_e337));
        let _e340 = dist_1;
        let _e344 = unnamed_1.fogData[3i][3u];
        local_66 = vec4<f32>(_e339.x, _e339.y, _e339.z, min(_e340, _e344));
    } else {
        local_66 = vec4<f32>(0f, 0f, 0f, 0f);
    }
    let _e350 = local_66;
    return _e350;
}

fn spline_u0028_f1_u003b(f_8: ptr<function, f32>) -> vec4<f32> {
    var g_7: f32;
    var f2_: f32;
    var g2_: f32;

    let _e294 = (*f_8);
    g_7 = (1f - _e294);
    let _e296 = (*f_8);
    let _e297 = (*f_8);
    f2_ = (_e296 * _e297);
    let _e299 = g_7;
    let _e300 = g_7;
    g2_ = (_e299 * _e300);
    let _e302 = g2_;
    let _e303 = g_7;
    let _e305 = f2_;
    let _e307 = (*f_8);
    let _e311 = g2_;
    let _e313 = g_7;
    let _e317 = f2_;
    let _e318 = (*f_8);
    return (vec4<f32>((_e302 * _e303), (4f - ((3f * _e305) * (2f - _e307))), (4f - ((3f * _e311) * (2f - _e313))), (_e317 * _e318)) / vec4(6f));
}

fn blendWide_u0028_vi2_u003b_vi2_u003b_vf3_u003b_vf3_u003b_f1_u003b_vf4_u003b(texel_6: ptr<function, vec2<i32>>, size_9: ptr<function, vec2<i32>>, eye_11: ptr<function, vec3<f32>>, ray_19: ptr<function, vec3<f32>>, limit_7: ptr<function, f32>, fog_2: ptr<function, vec4<f32>>) -> bool {
    var last_2: vec2<i32>;
    var first_6: vec2<i32>;
    var f_9: vec2<f32>;
    var across_3: vec4<f32>;
    var param_276: f32;
    var down_1: vec4<f32>;
    var param_277: f32;
    var sum_4: vec4<f32>;
    var total_1: f32;
    var mean_1: f32;
    var near_3: f32;
    var far_3: f32;
    var i_9: i32;
    var ends: array<f32, 16>;
    var param_278: vec2<i32>;
    var param_279: vec2<i32>;
    var density_5: f32;
    var param_280: vec3<f32>;
    var param_281: vec3<f32>;
    var param_282: f32;
    var param_283: f32;
    var whole_1: bool;
    var i_10: i32;
    var weight: f32;
    var marchedFog: vec4<f32>;
    var phi_7035_: bool;
    var phi_7088_: bool;

    let _e321 = (*size_9);
    last_2 = ((_e321 - vec2(1i)) >> vec2<u32>(vec2(1i)));
    let _e327 = (*texel_6);
    first_6 = (((_e327 - vec2(1i)) >> vec2<u32>(vec2(1i))) - vec2(1i));
    let _e335 = (*texel_6);
    f_9 = (vec2(0.75f) - (vec2<f32>((_e335 & vec2(1i))) * 0.5f));
    let _e343 = f_9[0u];
    param_276 = _e343;
    let _e344 = spline_u0028_f1_u003b((&param_276));
    across_3 = _e344;
    let _e346 = f_9[1u];
    param_277 = _e346;
    let _e347 = spline_u0028_f1_u003b((&param_277));
    down_1 = _e347;
    sum_4 = vec4<f32>(0f, 0f, 0f, 0f);
    total_1 = 0f;
    mean_1 = 0f;
    let _e348 = (*limit_7);
    near_3 = _e348;
    let _e349 = (*limit_7);
    far_3 = _e349;
    i_9 = 0i;
    loop {
        let _e350 = i_9;
        if (_e350 < 16i) {
            let _e352 = i_9;
            let _e353 = first_6;
            let _e354 = i_9;
            let _e356 = i_9;
            let _e361 = last_2;
            param_278 = clamp((_e353 + vec2<i32>((_e354 & 3i), (_e356 >> u32(2i)))), vec2<i32>(0i, 0i), _e361);
            let _e363 = (*size_9);
            param_279 = _e363;
            let _e364 = marchedRay_u0028_vi2_u003b_vi2_u003b((&param_278), (&param_279));
            ends[_e352] = _e364.w;
            let _e367 = near_3;
            let _e368 = i_9;
            let _e370 = ends[_e368];
            near_3 = min(_e367, _e370);
            let _e372 = far_3;
            let _e373 = i_9;
            let _e375 = ends[_e373];
            far_3 = max(_e372, _e375);
            let _e377 = i_9;
            let _e380 = across_3[(_e377 & 3i)];
            let _e381 = i_9;
            let _e385 = down_1[(_e381 >> u32(2i))];
            let _e387 = i_9;
            let _e389 = ends[_e387];
            let _e391 = mean_1;
            mean_1 = (_e391 + ((_e380 * _e385) * _e389));
            continue;
        } else {
            break;
        }
        continuing {
            let _e393 = i_9;
            i_9 = (_e393 + 1i);
        }
    }
    let _e395 = (*eye_11);
    param_280 = _e395;
    let _e396 = (*ray_19);
    param_281 = _e396;
    let _e397 = near_3;
    param_282 = _e397;
    let _e398 = far_3;
    param_283 = _e398;
    let _e399 = densest_u0028_vf3_u003b_vf3_u003b_f1_u003b_f1_u003b((&param_280), (&param_281), (&param_282), (&param_283));
    density_5 = _e399;
    let _e400 = far_3;
    let _e401 = near_3;
    let _e403 = density_5;
    let _e405 = (((_e400 - _e401) * _e403) < 0.25f);
    phi_7035_ = _e405;
    if _e405 {
        let _e406 = mean_1;
        let _e407 = (*limit_7);
        let _e410 = density_5;
        phi_7035_ = ((abs((_e406 - _e407)) * _e410) < 0.02f);
    }
    let _e414 = phi_7035_;
    whole_1 = _e414;
    i_10 = 0i;
    loop {
        let _e415 = i_10;
        if (_e415 < 16i) {
            let _e417 = i_10;
            let _e420 = across_3[(_e417 & 3i)];
            let _e421 = i_10;
            let _e425 = down_1[(_e421 >> u32(2i))];
            weight = (_e420 * _e425);
            let _e427 = first_6;
            let _e428 = i_10;
            let _e430 = i_10;
            let _e435 = last_2;
            let _e437 = textureLoad(marchedTexture, clamp((_e427 + vec2<i32>((_e428 & 3i), (_e430 >> u32(2i)))), vec2<i32>(0i, 0i), _e435), 0i);
            marchedFog = _e437;
            let _e438 = whole_1;
            let _e439 = !(_e438);
            phi_7088_ = _e439;
            if _e439 {
                let _e440 = i_10;
                let _e442 = ends[_e440];
                let _e443 = (*limit_7);
                let _e446 = density_5;
                let _e449 = marchedFog[3u];
                phi_7088_ = (((abs((_e442 - _e443)) * _e446) * _e449) > 0.035f);
            }
            let _e453 = phi_7088_;
            if _e453 {
                continue;
            }
            let _e454 = weight;
            let _e455 = marchedFog;
            let _e457 = sum_4;
            sum_4 = (_e457 + (_e455 * _e454));
            let _e459 = weight;
            let _e460 = total_1;
            total_1 = (_e460 + _e459);
            continue;
        } else {
            break;
        }
        continuing {
            let _e462 = i_10;
            i_10 = (_e462 + 1i);
        }
    }
    let _e464 = sum_4;
    let _e465 = total_1;
    (*fog_2) = (_e464 / vec4(max(_e465, 0.00001f)));
    let _e469 = total_1;
    return (_e469 > 0.15f);
}

fn blendMarched_u0028_vi2_u003b_vi2_u003b_vf3_u003b_vf3_u003b_f1_u003b_vf4_u003b(texel_7: ptr<function, vec2<i32>>, size_10: ptr<function, vec2<i32>>, eye_12: ptr<function, vec3<f32>>, ray_20: ptr<function, vec3<f32>>, limit_8: ptr<function, f32>, fog_3: ptr<function, vec4<f32>>) -> bool {
    var param_284: vec2<i32>;
    var param_285: vec2<i32>;
    var param_286: vec3<f32>;
    var param_287: vec3<f32>;
    var param_288: f32;
    var param_289: vec4<f32>;
    var last_3: vec2<i32>;
    var first_7: vec2<i32>;
    var f_10: vec2<f32>;
    var weights: vec4<f32>;
    var across_4: vec2<i32>;
    var right_1: vec2<i32>;
    var below_2: vec2<i32>;
    var a_15: vec4<f32>;
    var param_290: vec2<i32>;
    var param_291: vec2<i32>;
    var b_10: vec4<f32>;
    var param_292: vec2<i32>;
    var param_293: vec2<i32>;
    var c_9: vec4<f32>;
    var param_294: vec2<i32>;
    var param_295: vec2<i32>;
    var d_5: vec4<f32>;
    var param_296: vec2<i32>;
    var param_297: vec2<i32>;
    var ends_1: vec4<f32>;
    var near_4: f32;
    var far_4: f32;
    var density_6: f32;
    var param_298: vec3<f32>;
    var param_299: vec3<f32>;
    var param_300: f32;
    var param_301: f32;
    var param_302: vec3<f32>;
    var param_303: vec3<f32>;
    var param_304: f32;
    var param_305: vec4<f32>;
    var param_306: vec3<f32>;
    var param_307: vec3<f32>;
    var param_308: f32;
    var param_309: vec4<f32>;
    var param_310: vec3<f32>;
    var param_311: vec3<f32>;
    var param_312: f32;
    var param_313: vec4<f32>;
    var param_314: vec3<f32>;
    var param_315: vec3<f32>;
    var param_316: f32;
    var param_317: vec4<f32>;
    var sum_5: f32;
    var phi_7129_: bool;
    var phi_7289_: bool;

    let _e349 = unnamed_1.fogData[5i][3u];
    let _e350 = (_e349 <= 0f);
    phi_7129_ = _e350;
    if _e350 {
        let _e351 = (*texel_7);
        param_284 = _e351;
        let _e352 = (*size_10);
        param_285 = _e352;
        let _e353 = (*eye_12);
        param_286 = _e353;
        let _e354 = (*ray_20);
        param_287 = _e354;
        let _e355 = (*limit_8);
        param_288 = _e355;
        let _e356 = blendWide_u0028_vi2_u003b_vi2_u003b_vf3_u003b_vf3_u003b_f1_u003b_vf4_u003b((&param_284), (&param_285), (&param_286), (&param_287), (&param_288), (&param_289));
        let _e357 = param_289;
        (*fog_3) = _e357;
        phi_7129_ = _e356;
    }
    let _e359 = phi_7129_;
    if _e359 {
        return true;
    }
    let _e360 = (*size_10);
    last_3 = ((_e360 - vec2(1i)) >> vec2<u32>(vec2(1i)));
    let _e366 = (*texel_7);
    first_7 = ((_e366 - vec2(1i)) >> vec2<u32>(vec2(1i)));
    let _e372 = (*texel_7);
    f_10 = (vec2(0.75f) - (vec2<f32>((_e372 & vec2(1i))) * 0.5f));
    let _e380 = f_10[0u];
    let _e383 = f_10[1u];
    let _e387 = f_10[0u];
    let _e389 = f_10[1u];
    let _e393 = f_10[0u];
    let _e396 = f_10[1u];
    let _e399 = f_10[0u];
    let _e401 = f_10[1u];
    weights = vec4<f32>(((1f - _e380) * (1f - _e383)), (_e387 * (1f - _e389)), ((1f - _e393) * _e396), (_e399 * _e401));
    let _e404 = first_7;
    let _e407 = last_3;
    across_4 = min((_e404 + vec2(1i)), _e407);
    let _e409 = first_7;
    first_7 = max(_e409, vec2<i32>(0i, 0i));
    let _e412 = across_4[0u];
    let _e414 = first_7[1u];
    right_1 = vec2<i32>(_e412, _e414);
    let _e417 = first_7[0u];
    let _e419 = across_4[1u];
    below_2 = vec2<i32>(_e417, _e419);
    let _e421 = first_7;
    param_290 = _e421;
    let _e422 = (*size_10);
    param_291 = _e422;
    let _e423 = marchedRay_u0028_vi2_u003b_vi2_u003b((&param_290), (&param_291));
    a_15 = _e423;
    let _e424 = right_1;
    param_292 = _e424;
    let _e425 = (*size_10);
    param_293 = _e425;
    let _e426 = marchedRay_u0028_vi2_u003b_vi2_u003b((&param_292), (&param_293));
    b_10 = _e426;
    let _e427 = below_2;
    param_294 = _e427;
    let _e428 = (*size_10);
    param_295 = _e428;
    let _e429 = marchedRay_u0028_vi2_u003b_vi2_u003b((&param_294), (&param_295));
    c_9 = _e429;
    let _e430 = across_4;
    param_296 = _e430;
    let _e431 = (*size_10);
    param_297 = _e431;
    let _e432 = marchedRay_u0028_vi2_u003b_vi2_u003b((&param_296), (&param_297));
    d_5 = _e432;
    let _e434 = a_15[3u];
    let _e436 = b_10[3u];
    let _e438 = c_9[3u];
    let _e440 = d_5[3u];
    ends_1 = vec4<f32>(_e434, _e436, _e438, _e440);
    let _e442 = (*limit_8);
    let _e444 = ends_1[0u];
    let _e446 = ends_1[1u];
    let _e449 = ends_1[2u];
    let _e451 = ends_1[3u];
    near_4 = min(_e442, min(min(_e444, _e446), min(_e449, _e451)));
    let _e455 = (*limit_8);
    let _e457 = ends_1[0u];
    let _e459 = ends_1[1u];
    let _e462 = ends_1[2u];
    let _e464 = ends_1[3u];
    far_4 = max(_e455, max(max(_e457, _e459), max(_e462, _e464)));
    let _e468 = (*eye_12);
    param_298 = _e468;
    let _e469 = (*ray_20);
    param_299 = _e469;
    let _e470 = near_4;
    param_300 = _e470;
    let _e471 = far_4;
    param_301 = _e471;
    let _e472 = densest_u0028_vf3_u003b_vf3_u003b_f1_u003b_f1_u003b((&param_298), (&param_299), (&param_300), (&param_301));
    density_6 = _e472;
    let _e473 = far_4;
    let _e474 = near_4;
    let _e476 = density_6;
    let _e478 = (((_e473 - _e474) * _e476) > 0.25f);
    phi_7289_ = _e478;
    if !(_e478) {
        let _e480 = weights;
        let _e481 = ends_1;
        let _e483 = (*limit_8);
        let _e486 = density_6;
        phi_7289_ = ((abs((dot(_e480, _e481) - _e483)) * _e486) > 0.02f);
    }
    let _e490 = phi_7289_;
    if _e490 {
        let _e491 = ends_1;
        let _e492 = (*limit_8);
        let _e496 = density_6;
        let _e500 = weights;
        weights = (_e500 * select(vec4<f32>(0f, 0f, 0f, 0f), vec4<f32>(1f, 1f, 1f, 1f), ((abs((_e491 - vec4(_e492))) * _e496) <= vec4<f32>(0.02f, 0.02f, 0.02f, 0.02f))));
    }
    let _e505 = unnamed_1.fogData[5i][3u];
    if (_e505 > 0f) {
        let _e507 = (*eye_12);
        param_302 = _e507;
        let _e508 = (*ray_20);
        param_303 = _e508;
        let _e509 = (*limit_8);
        param_304 = _e509;
        let _e510 = a_15;
        param_305 = _e510;
        let _e511 = sameBoxes_u0028_vf3_u003b_vf3_u003b_f1_u003b_vf4_u003b((&param_302), (&param_303), (&param_304), (&param_305));
        let _e513 = (*eye_12);
        param_306 = _e513;
        let _e514 = (*ray_20);
        param_307 = _e514;
        let _e515 = (*limit_8);
        param_308 = _e515;
        let _e516 = b_10;
        param_309 = _e516;
        let _e517 = sameBoxes_u0028_vf3_u003b_vf3_u003b_f1_u003b_vf4_u003b((&param_306), (&param_307), (&param_308), (&param_309));
        let _e519 = (*eye_12);
        param_310 = _e519;
        let _e520 = (*ray_20);
        param_311 = _e520;
        let _e521 = (*limit_8);
        param_312 = _e521;
        let _e522 = c_9;
        param_313 = _e522;
        let _e523 = sameBoxes_u0028_vf3_u003b_vf3_u003b_f1_u003b_vf4_u003b((&param_310), (&param_311), (&param_312), (&param_313));
        let _e525 = (*eye_12);
        param_314 = _e525;
        let _e526 = (*ray_20);
        param_315 = _e526;
        let _e527 = (*limit_8);
        param_316 = _e527;
        let _e528 = d_5;
        param_317 = _e528;
        let _e529 = sameBoxes_u0028_vf3_u003b_vf3_u003b_f1_u003b_vf4_u003b((&param_314), (&param_315), (&param_316), (&param_317));
        let _e532 = weights;
        weights = (_e532 * vec4<f32>(select(0f, 1f, _e511), select(0f, 1f, _e517), select(0f, 1f, _e523), select(0f, 1f, _e529)));
    }
    let _e534 = weights;
    sum_5 = dot(_e534, vec4<f32>(1f, 1f, 1f, 1f));
    let _e536 = sum_5;
    if (_e536 <= 0f) {
        return false;
    }
    let _e539 = weights[0u];
    let _e540 = first_7;
    let _e541 = textureLoad(marchedTexture, _e540, 0i);
    let _e544 = weights[1u];
    let _e545 = right_1;
    let _e546 = textureLoad(marchedTexture, _e545, 0i);
    let _e550 = weights[2u];
    let _e551 = below_2;
    let _e552 = textureLoad(marchedTexture, _e551, 0i);
    let _e556 = weights[3u];
    let _e557 = across_4;
    let _e558 = textureLoad(marchedTexture, _e557, 0i);
    let _e561 = sum_5;
    (*fog_3) = (((((_e541 * _e539) + (_e546 * _e544)) + (_e552 * _e550)) + (_e558 * _e556)) / vec4(_e561));
    return true;
}

fn dither_u0028_vf2_u003b(p_23: ptr<function, vec2<f32>>) -> f32 {
    let _e291 = (*p_23);
    return fract((52.982918f * fract(dot(_e291, vec2<f32>(0.06711056f, 0.00583715f)))));
}

fn unitOr_u0028_vf3_u003b_vf3_u003b(v_8: ptr<function, vec3<f32>>, fallback: ptr<function, vec3<f32>>) -> vec3<f32> {
    var length2_: f32;
    var local_67: vec3<f32>;

    let _e294 = (*v_8);
    let _e295 = (*v_8);
    length2_ = dot(_e294, _e295);
    let _e297 = length2_;
    if (_e297 > 0.00000000000000000001f) {
        let _e299 = (*v_8);
        let _e300 = length2_;
        local_67 = (_e299 * inverseSqrt(_e300));
    } else {
        let _e303 = (*fallback);
        local_67 = _e303;
    }
    let _e304 = local_67;
    return _e304;
}

fn main_1() {
    var size_11: vec2<i32>;
    var texel_8: vec2<i32>;
    var local_68: vec2<i32>;
    var position_2: vec2<f32>;
    var local_69: vec2<f32>;
    var ndc_1: vec2<f32>;
    var param_318: vec2<f32>;
    var param_319: vec2<i32>;
    var d_6: f32;
    var sky_1: bool;
    var hit_1: vec4<f32>;
    var eye_13: vec3<f32>;
    var l_5: vec3<f32>;
    var param_320: vec3<f32>;
    var param_321: vec3<f32>;
    var sunScale: f32;
    var local_70: f32;
    var path_1: vec3<f32>;
    var dist_2: f32;
    var ray_21: vec3<f32>;
    var time_4: f32;
    var limit_9: f32;
    var steps_2: i32;
    var rows_1: vec2<f32>;
    var local_71: i32;
    var offset_4: f32;
    var param_322: vec2<f32>;
    var grid_3: vec4<f32>;
    var tile_5: vec2<i32>;
    var clouds_3: bool;
    var blended: vec4<f32>;
    var param_323: vec2<i32>;
    var param_324: vec2<i32>;
    var param_325: vec3<f32>;
    var param_326: vec3<f32>;
    var param_327: f32;
    var param_328: vec4<f32>;
    var scattered_2: vec3<f32>;
    var transmittance_1: f32;
    var param_329: vec3<f32>;
    var param_330: vec3<f32>;
    var param_331: vec3<f32>;
    var param_332: f32;
    var param_333: i32;
    var param_334: f32;
    var param_335: vec2<i32>;
    var param_336: vec3<f32>;
    var param_337: f32;
    var clearing_1: f32;
    var smoke_1: vec4<f32>;
    var air: vec4<f32>;
    var smokeAt: f32;
    var layered: vec4<f32>;
    var weight_1: f32;
    var param_338: vec3<f32>;
    var param_339: vec3<f32>;
    var param_340: vec3<f32>;
    var param_341: f32;
    var param_342: i32;
    var param_343: f32;
    var param_344: vec2<i32>;
    var param_345: vec3<f32>;
    var param_346: f32;
    var layer_5: bool;
    var span_6: vec2<f32>;
    var param_347: vec3<f32>;
    var param_348: vec3<f32>;
    var cloud_1: vec4<f32>;
    var uv_7: vec2<f32>;
    var right_2: vec4<f32>;
    var param_349: vec2<f32>;
    var param_350: vec2<i32>;
    var down_2: vec4<f32>;
    var param_351: vec2<f32>;
    var param_352: vec2<i32>;
    var param_353: vec2<f32>;
    var param_354: vec3<f32>;
    var param_355: vec3<f32>;
    var param_356: vec3<f32>;
    var param_357: vec2<f32>;
    var param_358: vec3<f32>;
    var param_359: vec3<f32>;
    var param_360: vec2<f32>;
    var param_361: f32;
    var glow_3: vec3<f32>;
    var pixelAngle_1: f32;
    var flakes: vec4<f32>;
    var param_362: vec3<f32>;
    var param_363: vec3<f32>;
    var param_364: f32;
    var param_365: f32;
    var param_366: vec3<f32>;
    var param_367: vec2<i32>;
    var param_368: bool;
    var param_369: f32;
    var param_370: f32;
    var param_371: f32;
    var param_372: vec3<f32>;
    var radiance_1: vec3<f32>;
    var nearer: vec3<f32>;
    var open_2: f32;
    var coverage_1: f32;
    var display: vec3<f32>;
    var param_373: vec3<f32>;
    var param_374: f32;
    var param_375: vec3<f32>;
    var param_376: f32;
    var added: vec3<f32>;
    var param_377: vec3<f32>;
    var veil: f32;
    var phi_8143_: bool;
    var phi_8227_: bool;
    var phi_8248_: bool;
    var phi_8334_: bool;
    var phi_8450_: bool;
    var phi_8451_: bool;

    let _e400 = textureDimensions(sceneDepthTexture, 0i);
    size_11 = vec2<i32>(_e400);
    let _e405 = unnamed_1.fogData[52i][3u];
    if (i32(_e405) == 1i) {
        let _e408 = gl_FragCoord_1;
        local_68 = (vec2(2i) * vec2<i32>(_e408.xy));
    } else {
        let _e413 = gl_FragCoord_1;
        local_68 = vec2<i32>(_e413.xy);
    }
    let _e416 = local_68;
    let _e417 = size_11;
    texel_8 = min(_e416, (_e417 - vec2(1i)));
    let _e424 = unnamed_1.fogData[52i][3u];
    if (i32(_e424) == 1i) {
        let _e427 = texel_8;
        local_69 = (vec2<f32>(_e427) + vec2(1f));
    } else {
        let _e431 = gl_FragCoord_1;
        local_69 = _e431.xy;
    }
    let _e433 = local_69;
    position_2 = _e433;
    let _e434 = position_2;
    param_318 = _e434;
    let _e435 = size_11;
    param_319 = _e435;
    let _e436 = ndcAt_u0028_vf2_u003b_vi2_u003b((&param_318), (&param_319));
    ndc_1 = _e436;
    let _e437 = texel_8;
    let _e438 = textureLoad(sceneDepthTexture, _e437, 0i);
    d_6 = _e438.x;
    let _e440 = d_6;
    sky_1 = (_e440 <= 0f);
    let _e444 = unnamed_1.fogMatrices[0i];
    let _e445 = ndc_1;
    let _e446 = d_6;
    hit_1 = (_e444 * vec4<f32>(_e445.x, _e445.y, _e446, 1f));
    let _e453 = unnamed_1.fogData[0i];
    eye_13 = _e453.xyz;
    let _e457 = unnamed_1.fogData[1i];
    param_320 = _e457.xyz;
    param_321 = vec3<f32>(0f, 0f, 0f);
    let _e459 = unitOr_u0028_vf3_u003b_vf3_u003b((&param_320), (&param_321));
    l_5 = _e459;
    let _e460 = l_5;
    let _e461 = l_5;
    if (dot(_e460, _e461) > 0f) {
        let _e467 = unnamed_1.fogData[4i][0u];
        local_70 = _e467;
    } else {
        local_70 = 0f;
    }
    let _e468 = local_70;
    sunScale = _e468;
    let _e469 = hit_1;
    let _e472 = hit_1[3u];
    let _e475 = eye_13;
    path_1 = ((_e469.xyz / vec3(_e472)) - _e475);
    let _e477 = path_1;
    dist_2 = length(_e477);
    let _e479 = dist_2;
    let _e481 = !((_e479 > 0.00001f));
    phi_8143_ = _e481;
    if !(_e481) {
        let _e483 = dist_2;
        phi_8143_ = !((_e483 < 1000000000000000000000000000000f));
    }
    let _e487 = phi_8143_;
    if _e487 {
        pixel = vec4<f32>(0f, 0f, 0f, 1f);
        return;
    }
    let _e488 = path_1;
    let _e489 = dist_2;
    ray_21 = (_e488 / vec3(_e489));
    let _e495 = unnamed_1.fogData[0i][3u];
    time_4 = _e495;
    let _e496 = dist_2;
    let _e500 = unnamed_1.fogData[3i][3u];
    limit_9 = min(_e496, _e500);
    let _e505 = unnamed_1.fogData[4i][2u];
    steps_2 = max(i32(_e505), 1i);
    let _e508 = gl_FragCoord_1;
    rows_1 = _e508.xy;
    let _e513 = unnamed_1.fogData[52i][3u];
    if (i32(_e513) == 1i) {
        let _e517 = size_11[1u];
        local_71 = ((_e517 + 1i) / 2i);
    } else {
        let _e521 = size_11[1u];
        local_71 = _e521;
    }
    let _e522 = local_71;
    let _e525 = rows_1[1u];
    rows_1[1u] = (f32(_e522) - _e525);
    let _e528 = rows_1;
    param_322 = _e528;
    let _e529 = dither_u0028_vf2_u003b((&param_322));
    let _e533 = unnamed_1.fogData[52i][3u];
    offset_4 = fract((_e529 + fract(_e533)));
    let _e539 = unnamed.localLights[1i];
    grid_3 = _e539;
    let _e540 = ndc_1;
    let _e544 = grid_3;
    let _e548 = grid_3;
    tile_5 = vec2<i32>(clamp(floor((((_e540 * 0.5f) + vec2(0.5f)) * _e544.xy)), vec2<f32>(0f, 0f), max((_e548.xy - vec2(1f)), vec2<f32>(0f, 0f))));
    let _e558 = unnamed_1.fogData[6i][1u];
    let _e559 = (_e558 > 0f);
    phi_8227_ = _e559;
    if _e559 {
        let _e563 = unnamed_1.fogData[7i][3u];
        phi_8227_ = (_e563 > 0f);
    }
    let _e566 = phi_8227_;
    clouds_3 = _e566;
    blended = vec4<f32>(0f, 0f, 0f, 0f);
    let _e570 = unnamed_1.fogData[52i][3u];
    let _e572 = (i32(_e570) == 2i);
    phi_8248_ = _e572;
    if _e572 {
        let _e573 = texel_8;
        param_323 = _e573;
        let _e574 = size_11;
        param_324 = _e574;
        let _e575 = eye_13;
        param_325 = _e575;
        let _e576 = ray_21;
        param_326 = _e576;
        let _e577 = limit_9;
        param_327 = _e577;
        let _e578 = blendMarched_u0028_vi2_u003b_vi2_u003b_vf3_u003b_vf3_u003b_f1_u003b_vf4_u003b((&param_323), (&param_324), (&param_325), (&param_326), (&param_327), (&param_328));
        let _e579 = param_328;
        blended = _e579;
        phi_8248_ = _e578;
    }
    let _e581 = phi_8248_;
    if _e581 {
        let _e582 = blended;
        scattered_2 = _e582.xyz;
        let _e585 = blended[3u];
        transmittance_1 = _e585;
    } else {
        let _e586 = eye_13;
        param_329 = _e586;
        let _e587 = ray_21;
        param_330 = _e587;
        let _e588 = l_5;
        param_331 = _e588;
        let _e589 = limit_9;
        param_332 = _e589;
        let _e590 = steps_2;
        param_333 = _e590;
        let _e591 = offset_4;
        param_334 = _e591;
        let _e592 = tile_5;
        param_335 = _e592;
        march_u0028_vf3_u003b_vf3_u003b_vf3_u003b_f1_u003b_i1_u003b_f1_u003b_vi2_u003b_vf3_u003b_f1_u003b((&param_329), (&param_330), (&param_331), (&param_332), (&param_333), (&param_334), (&param_335), (&param_336), (&param_337));
        let _e593 = param_336;
        scattered_2 = _e593;
        let _e594 = param_337;
        transmittance_1 = _e594;
    }
    let _e598 = unnamed_1.fogData[52i][3u];
    if (i32(_e598) == 1i) {
        let _e601 = scattered_2;
        let _e604 = clamp(_e601, vec3(0f), vec3(65504f));
        let _e605 = transmittance_1;
        pixel = vec4<f32>(_e604.x, _e604.y, _e604.z, _e605);
        return;
    }
    let _e610 = transmittance_1;
    clearing_1 = _e610;
    smoke_1 = vec4<f32>(0f, 0f, 0f, 0f);
    air = vec4<f32>(0f, 0f, 0f, 1f);
    let _e611 = dist_2;
    smokeAt = _e611;
    let _e615 = unnamed_1.fogData[48i][3u];
    if (i32(_e615) > 0i) {
        let _e618 = texel_8;
        let _e619 = textureLoad(resolvedSmokeTexture, _e618, 0i);
        smoke_1 = _e619;
        let _e621 = smoke_1[3u];
        smoke_1[3u] = clamp(_e621, 0f, 1f);
        let _e624 = scattered_2;
        let _e625 = transmittance_1;
        air = vec4<f32>(_e624.x, _e624.y, _e624.z, _e625);
        let _e631 = smoke_1[3u];
        let _e632 = (_e631 > 0f);
        phi_8334_ = _e632;
        if !(_e632) {
            let _e634 = smoke_1;
            phi_8334_ = any((_e634.xyz > vec3<f32>(0f, 0f, 0f)));
        }
        let _e639 = phi_8334_;
        if _e639 {
            let _e640 = texel_8;
            let _e641 = textureLoad(accumulationLayerTexture, _e640, 0i);
            layered = _e641;
            let _e645 = unnamed_1.fogData[48i][3u];
            let _e650 = layered[((i32(_e645) - 1i) / 4i)];
            weight_1 = _e650;
            let _e651 = weight_1;
            if (_e651 > 0.0001f) {
                let _e656 = unnamed_1.fogData[48i][3u];
                let _e661 = layered[((i32(_e656) - 1i) & 3i)];
                let _e662 = weight_1;
                let _e664 = dist_2;
                smokeAt = clamp((_e661 / _e662), 0.001f, _e664);
            }
            let _e666 = smokeAt;
            let _e667 = limit_9;
            if (_e666 < _e667) {
                let _e669 = steps_2;
                let _e672 = eye_13;
                param_338 = _e672;
                let _e673 = ray_21;
                param_339 = _e673;
                let _e674 = l_5;
                param_340 = _e674;
                let _e675 = smokeAt;
                param_341 = _e675;
                param_342 = clamp((_e669 / 3i), 1i, 16i);
                let _e676 = offset_4;
                param_343 = _e676;
                let _e677 = tile_5;
                param_344 = _e677;
                march_u0028_vf3_u003b_vf3_u003b_vf3_u003b_f1_u003b_i1_u003b_f1_u003b_vi2_u003b_vf3_u003b_f1_u003b((&param_338), (&param_339), (&param_340), (&param_341), (&param_342), (&param_343), (&param_344), (&param_345), (&param_346));
                let _e678 = param_345;
                air[0u] = _e678.x;
                air[1u] = _e678.y;
                air[2u] = _e678.z;
                let _e685 = param_346;
                air[3u] = _e685;
            }
        }
    }
    let _e690 = unnamed_1.fogData[6i][1u];
    layer_5 = (_e690 > 0f);
    if NO_CLOUD_SHADOWS {
        layer_5 = false;
    }
    let _e692 = layer_5;
    if _e692 {
        let _e693 = eye_13;
        param_347 = _e693;
        let _e694 = ray_21;
        param_348 = _e694;
        let _e695 = cloudSpan_u0028_vf3_u003b_vf3_u003b((&param_347), (&param_348));
        span_6 = _e695;
        let _e696 = sky_1;
        if !(_e696) {
            let _e699 = span_6[1u];
            let _e700 = dist_2;
            span_6[1u] = min(_e699, _e700);
        }
        let _e704 = span_6[1u];
        let _e706 = span_6[0u];
        if (_e704 > _e706) {
            cloud_1 = vec4<f32>(0f, 0f, 0f, -1f);
            let _e711 = unnamed_1.fogData[49i][3u];
            let _e712 = (_e711 > 0.5f);
            phi_8451_ = _e712;
            if _e712 {
                let _e713 = sky_1;
                phi_8450_ = _e713;
                if !(_e713) {
                    let _e715 = dist_2;
                    let _e717 = span_6[1u];
                    phi_8450_ = (_e715 > _e717);
                }
                let _e720 = phi_8450_;
                phi_8451_ = _e720;
            }
            let _e722 = phi_8451_;
            if _e722 {
                let _e723 = gl_FragCoord_1;
                let _e725 = size_11;
                uv_7 = (_e723.xy / vec2<f32>(_e725));
                let _e731 = unnamed_1.fogData[50i][2u];
                if (_e731 > 0f) {
                    let _e735 = unnamed_1.fogMatrices[0i];
                    let _e736 = gl_FragCoord_1;
                    param_349 = (_e736.xy + vec2<f32>(1f, 0f));
                    let _e739 = size_11;
                    param_350 = _e739;
                    let _e740 = ndcAt_u0028_vf2_u003b_vi2_u003b((&param_349), (&param_350));
                    let _e741 = d_6;
                    right_2 = (_e735 * vec4<f32>(_e740.x, _e740.y, _e741, 1f));
                    let _e748 = unnamed_1.fogMatrices[0i];
                    let _e749 = gl_FragCoord_1;
                    param_351 = (_e749.xy + vec2<f32>(0f, 1f));
                    let _e752 = size_11;
                    param_352 = _e752;
                    let _e753 = ndcAt_u0028_vf2_u003b_vi2_u003b((&param_351), (&param_352));
                    let _e754 = d_6;
                    down_2 = (_e748 * vec4<f32>(_e753.x, _e753.y, _e754, 1f));
                    let _e759 = right_2;
                    let _e762 = right_2[3u];
                    let _e765 = eye_13;
                    let _e768 = ray_21;
                    let _e771 = size_11[0u];
                    let _e774 = down_2;
                    let _e777 = down_2[3u];
                    let _e780 = eye_13;
                    let _e783 = ray_21;
                    let _e786 = size_11[1u];
                    let _e789 = uv_7;
                    param_353 = _e789;
                    let _e790 = ray_21;
                    param_354 = _e790;
                    param_355 = ((normalize(((_e759.xyz / vec3(_e762)) - _e765)) - _e768) * f32(_e771));
                    param_356 = ((normalize(((_e774.xyz / vec3(_e777)) - _e780)) - _e783) * f32(_e786));
                    let _e791 = cloudStrokes_u0028_vf2_u003b_vf3_u003b_vf3_u003b_vf3_u003b((&param_353), (&param_354), (&param_355), (&param_356));
                    cloud_1 = _e791;
                } else {
                    let _e792 = uv_7;
                    param_357 = _e792;
                    let _e793 = cloudPicture_u0028_vf2_u003b((&param_357));
                    cloud_1 = _e793;
                }
            }
            let _e795 = cloud_1[3u];
            if (_e795 < 0f) {
                let _e797 = eye_13;
                param_358 = _e797;
                let _e798 = ray_21;
                param_359 = _e798;
                let _e799 = span_6;
                param_360 = _e799;
                let _e800 = offset_4;
                param_361 = _e800;
                let _e801 = marchClouds_u0028_vf3_u003b_vf3_u003b_vf2_u003b_f1_u003b((&param_358), (&param_359), (&param_360), (&param_361));
                cloud_1 = _e801;
            }
            let _e802 = transmittance_1;
            let _e803 = cloud_1;
            let _e806 = scattered_2;
            scattered_2 = (_e806 + (_e803.xyz * _e802));
            let _e809 = cloud_1[3u];
            let _e810 = transmittance_1;
            transmittance_1 = (_e810 * _e809);
            let _e812 = smokeAt;
            let _e814 = span_6[1u];
            if (_e812 > _e814) {
                let _e816 = air;
                let _e819 = air[3u];
                let _e820 = cloud_1;
                let _e823 = (_e816.xyz + (_e820.xyz * _e819));
                let _e825 = air[3u];
                let _e827 = cloud_1[3u];
                air = vec4<f32>(_e823.x, _e823.y, _e823.z, (_e825 * _e827));
            }
        }
    }
    glow_3 = vec3<f32>(0f, 0f, 0f);
    let _e836 = unnamed.weatherData[21i][0u];
    let _e840 = unnamed.weatherData[21i][1u];
    if ((_e836 + _e840) > 0f) {
        let _e846 = unnamed_1.fogMatrices[0i][0];
        let _e851 = size_11[0u];
        let _e854 = hit_1[3u];
        let _e856 = dist_2;
        pixelAngle_1 = ((2f * length(_e846.xyz)) / (f32(_e851) * max((abs(_e854) * _e856), 0.00000000000000000001f)));
        let _e861 = eye_13;
        param_362 = _e861;
        let _e862 = ray_21;
        param_363 = _e862;
        let _e863 = dist_2;
        param_364 = _e863;
        let _e864 = time_4;
        param_365 = _e864;
        let _e865 = l_5;
        param_366 = _e865;
        let _e866 = tile_5;
        param_367 = _e866;
        let _e867 = clouds_3;
        param_368 = _e867;
        let _e868 = clearing_1;
        param_369 = _e868;
        let _e869 = limit_9;
        param_370 = _e869;
        let _e870 = pixelAngle_1;
        param_371 = _e870;
        let _e871 = precipitation_u0028_vf3_u003b_vf3_u003b_f1_u003b_f1_u003b_vf3_u003b_vi2_u003b_b1_u003b_f1_u003b_f1_u003b_f1_u003b_vf3_u003b((&param_362), (&param_363), (&param_364), (&param_365), (&param_366), (&param_367), (&param_368), (&param_369), (&param_370), (&param_371), (&param_372));
        let _e872 = param_372;
        glow_3 = _e872;
        flakes = _e871;
        let _e873 = scattered_2;
        let _e875 = flakes[3u];
        let _e878 = flakes;
        scattered_2 = ((_e873 * (1f - _e875)) + _e878.xyz);
        let _e882 = flakes[3u];
        let _e884 = transmittance_1;
        transmittance_1 = (_e884 * (1f - _e882));
        let _e886 = air;
        let _e889 = flakes[3u];
        let _e892 = flakes;
        let _e894 = ((_e886.xyz * (1f - _e889)) + _e892.xyz);
        let _e896 = air[3u];
        let _e898 = flakes[3u];
        air = vec4<f32>(_e894.x, _e894.y, _e894.z, (_e896 * (1f - _e898)));
        let _e908 = unnamed_1.fogData[1i][3u];
        let _e909 = glow_3;
        glow_3 = (_e909 * _e908);
    }
    let _e911 = scattered_2;
    let _e915 = unnamed_1.fogData[1i][3u];
    radiance_1 = (_e911 * _e915);
    let _e917 = air;
    let _e922 = unnamed_1.fogData[1i][3u];
    nearer = (_e917.xyz * _e922);
    let _e925 = smoke_1[3u];
    open_2 = (1f - _e925);
    let _e930 = unnamed_1.fogData[4i][3u];
    if (_e930 > 0.5f) {
        let _e932 = radiance_1;
        let _e933 = open_2;
        let _e935 = nearer;
        let _e937 = smoke_1[3u];
        let _e940 = smoke_1;
        let _e943 = air[3u];
        let _e946 = glow_3;
        let _e950 = clamp(((((_e932 * _e933) + (_e935 * _e937)) + (_e940.xyz * _e943)) + _e946), vec3(0f), vec3(65504f));
        let _e951 = transmittance_1;
        let _e952 = open_2;
        pixel = vec4<f32>(_e950.x, _e950.y, _e950.z, (_e951 * _e952));
        return;
    }
    let _e958 = transmittance_1;
    coverage_1 = (1f - _e958);
    let _e960 = radiance_1;
    param_373 = _e960;
    let _e961 = coverage_1;
    param_374 = _e961;
    let _e962 = fogDisplay_u0028_vf3_u003b_f1_u003b((&param_373), (&param_374));
    display = _e962;
    let _e963 = display;
    let _e964 = offset_4;
    let _e967 = coverage_1;
    display = max((_e963 + vec3((((_e964 - 0.5f) / 255f) * _e967))), vec3(0f));
    let _e976 = unnamed_1.fogData[48i][3u];
    if (i32(_e976) > 0i) {
        let _e979 = display;
        let _e980 = open_2;
        let _e983 = air[3u];
        let _e985 = nearer;
        param_375 = _e985;
        param_376 = (1f - _e983);
        let _e986 = fogDisplay_u0028_vf3_u003b_f1_u003b((&param_375), (&param_376));
        let _e988 = smoke_1[3u];
        let _e991 = smoke_1;
        let _e994 = air[3u];
        display = (((_e979 * _e980) + (_e986 * _e988)) + (_e991.xyz * _e994));
    }
    let _e997 = glow_3;
    param_377 = _e997;
    let _e998 = linearToSrgb_u0028_vf3_u003b((&param_377));
    added = (_e998 * 0.5f);
    let _e1001 = added[0u];
    let _e1003 = added[1u];
    let _e1005 = added[2u];
    veil = min(_e1001, min(_e1003, _e1005));
    let _e1008 = display;
    let _e1009 = veil;
    let _e1012 = added;
    let _e1013 = ((_e1008 * (1f - _e1009)) + _e1012);
    let _e1014 = transmittance_1;
    let _e1015 = open_2;
    let _e1017 = veil;
    pixel = vec4<f32>(_e1013.x, _e1013.y, _e1013.z, ((_e1014 * _e1015) * (1f - _e1017)));
    return;
}

@fragment
fn main(@builtin(position) gl_FragCoord: vec4<f32>) -> @location(0) vec4<f32> {
    gl_FragCoord_1 = gl_FragCoord;
    main_1();
    let _e3 = pixel;
    return _e3;
}
