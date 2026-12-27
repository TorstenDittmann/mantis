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
@group(2) @binding(12)
var cloudNoiseTexture: texture_3d<f32>;
@group(2) @binding(13)
var cloudNoiseSampler: sampler;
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

fn linearToSrgb_u0028_vf3_u003b(c: ptr<function, vec3<f32>>) -> vec3<f32> {
    let _e296 = (*c);
    (*c) = clamp(_e296, vec3(0f), vec3(1f));
    let _e300 = (*c);
    let _e305 = (*c);
    let _e307 = (*c);
    return select(((pow(_e300, vec3<f32>(0.41666666f, 0.41666666f, 0.41666666f)) * 1.055f) - vec3(0.055f)), (_e305 * 12.92f), (_e307 <= vec3<f32>(0.0031308f, 0.0031308f, 0.0031308f)));
}

fn fogDisplay_u0028_vf3_u003b_f1_u003b(radiance: ptr<function, vec3<f32>>, coverage: ptr<function, f32>) -> vec3<f32> {
    var local: vec3<f32>;
    var param: vec3<f32>;

    let _e299 = (*coverage);
    if (_e299 > 0.00001f) {
        let _e301 = (*radiance);
        let _e302 = (*coverage);
        param = (_e301 / vec3(_e302));
        let _e305 = linearToSrgb_u0028_vf3_u003b((&param));
        let _e306 = (*coverage);
        local = (_e305 * _e306);
    } else {
        local = vec3<f32>(0f, 0f, 0f);
    }
    let _e308 = local;
    return _e308;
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
    var phi_426_: bool;
    var phi_434_: bool;

    let _e310 = (*layer)[1u];
    let _e311 = (_e310 <= 0f);
    phi_426_ = _e311;
    if !(_e311) {
        let _e314 = (*map)[3u];
        phi_426_ = (_e314 <= 0f);
    }
    let _e317 = phi_426_;
    phi_434_ = _e317;
    if !(_e317) {
        let _e320 = (*l)[1u];
        phi_434_ = (_e320 <= 0.01f);
    }
    let _e323 = phi_434_;
    if _e323 {
        return 1f;
    }
    let _e325 = (*p)[1u];
    let _e327 = (*layer)[0u];
    let _e330 = (*layer)[1u];
    h = max(((_e325 - _e327) / _e330), 0f);
    let _e333 = h;
    if (_e333 >= 1f) {
        return 1f;
    }
    let _e335 = (*p);
    let _e337 = (*l);
    let _e340 = (*layer)[0u];
    let _e342 = (*p)[1u];
    let _e345 = (*l)[1u];
    let _e349 = (*layer);
    let _e353 = (*map)[0u];
    at = ((((_e335.xz + (_e337.xz * ((_e340 - _e342) / _e345))) - _e349.zw) * _e353) - vec2(0.5f));
    let _e357 = at;
    side = abs(((_e357 / vec2(127.5f)) - vec2(1f)));
    let _e364 = side[0u];
    let _e366 = side[1u];
    inside = (1f - smoothstep(0.85f, 0.99f, max(_e364, _e366)));
    let _e371 = (*map)[2u];
    light = _e371;
    let _e372 = inside;
    if (_e372 > 0f) {
        let _e374 = at;
        let _e377 = (*map)[1u];
        texel = (vec2<i32>(_e374) + vec2<i32>(i32(_e377), 0i));
        let _e381 = at;
        f = fract(_e381);
        let _e383 = texel;
        let _e384 = textureLoad(localLightDataTexture, _e383, 0i);
        let _e385 = texel;
        let _e387 = textureLoad(localLightDataTexture, (_e385 + vec2<i32>(1i, 0i)), 0i);
        let _e389 = f[0u];
        let _e392 = texel;
        let _e394 = textureLoad(localLightDataTexture, (_e392 + vec2<i32>(0i, 1i)), 0i);
        let _e395 = texel;
        let _e397 = textureLoad(localLightDataTexture, (_e395 + vec2<i32>(1i, 1i)), 0i);
        let _e399 = f[0u];
        let _e403 = f[1u];
        depth = mix(mix(_e384, _e387, vec4(_e389)), mix(_e394, _e397, vec4(_e399)), vec4(_e403));
        let _e406 = h;
        part = i32((4f * _e406));
        let _e409 = light;
        let _e410 = part;
        let _e412 = depth[_e410];
        let _e413 = part;
        if (_e413 < 3i) {
            let _e415 = part;
            let _e418 = depth[(_e415 + 1i)];
            local_1 = _e418;
        } else {
            local_1 = 0f;
        }
        let _e419 = local_1;
        let _e420 = h;
        let _e426 = inside;
        light = mix(_e409, exp(-(mix(_e412, _e419, fract((4f * _e420))))), _e426);
    }
    let _e428 = light;
    let _e430 = (*map)[3u];
    return mix(1f, _e428, _e430);
}

fn smokePass_u0028_vf4_u003b_vf4_u003b_f1_u003b(smokeNear: ptr<function, vec4<f32>>, smokeFar: ptr<function, vec4<f32>>, at_1: ptr<function, f32>) -> f32 {
    var k: i32;
    var before: f32;
    var local_2: f32;
    var local_3: f32;
    var smokeAfter: f32;
    var local_4: f32;

    let _e304 = (*at_1);
    (*at_1) = clamp(_e304, 0f, 8f);
    let _e306 = (*at_1);
    k = min(i32(_e306), 7i);
    let _e309 = k;
    if (_e309 == 0i) {
        local_2 = 0f;
    } else {
        let _e311 = k;
        if (_e311 <= 4i) {
            let _e313 = k;
            let _e316 = (*smokeNear)[(_e313 - 1i)];
            local_3 = _e316;
        } else {
            let _e317 = k;
            let _e320 = (*smokeFar)[(_e317 - 5i)];
            local_3 = _e320;
        }
        let _e321 = local_3;
        local_2 = _e321;
    }
    let _e322 = local_2;
    before = _e322;
    let _e323 = k;
    if (_e323 < 4i) {
        let _e325 = k;
        let _e327 = (*smokeNear)[_e325];
        local_4 = _e327;
    } else {
        let _e328 = k;
        let _e331 = (*smokeFar)[(_e328 - 4i)];
        local_4 = _e331;
    }
    let _e332 = local_4;
    smokeAfter = _e332;
    let _e333 = before;
    let _e334 = smokeAfter;
    let _e335 = (*at_1);
    let _e336 = k;
    return exp(-(mix(_e333, _e334, (_e335 - f32(_e336)))));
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
    var phi_1499_: bool;
    var phi_1538_: bool;
    var phi_1549_: bool;

    phi_1499_ = NO_SMOKE_SHADOWS;
    if !(NO_SMOKE_SHADOWS) {
        let _e317 = unnamed.smokeMap[3i][2u];
        phi_1499_ = (_e317 < 0.5f);
    }
    let _e320 = phi_1499_;
    if _e320 {
        return 1f;
    }
    let _e323 = unnamed.smokeMap[2i];
    let _e324 = (*p_1);
    at_2 = dot(_e323, vec4<f32>(_e324.x, _e324.y, _e324.z, 1f));
    let _e332 = unnamed.smokeMap[0i];
    let _e333 = (*p_1);
    let _e341 = unnamed.smokeMap[1i];
    let _e342 = (*p_1);
    uv = vec2<f32>(dot(_e332, vec4<f32>(_e333.x, _e333.y, _e333.z, 1f)), dot(_e341, vec4<f32>(_e342.x, _e342.y, _e342.z, 1f)));
    let _e349 = at_2;
    let _e350 = (_e349 <= 0f);
    phi_1538_ = _e350;
    if !(_e350) {
        let _e352 = uv;
        phi_1538_ = any((_e352 < vec2<f32>(0f, 0f)));
    }
    let _e356 = phi_1538_;
    phi_1549_ = _e356;
    if !(_e356) {
        let _e358 = uv;
        let _e362 = unnamed.smokeMap[3i][1u];
        phi_1549_ = any((_e358 >= vec2((_e362 - 1f))));
    }
    let _e368 = phi_1549_;
    if _e368 {
        return 1f;
    }
    let _e369 = uv;
    a = vec2<i32>(_e369);
    side_1 = vec2<i32>(2i, 1i);
    let _e374 = unnamed.smokeMap[3i][0u];
    let _e377 = a;
    let _e378 = side_1;
    corner = (vec2<i32>(i32(_e374), 0i) + (_e377 * _e378));
    let _e381 = uv;
    let _e382 = a;
    f_1 = (_e381 - vec2<f32>(_e382));
    smokeNear_1 = vec4<f32>(0f, 0f, 0f, 0f);
    smokeFar_1 = vec4<f32>(0f, 0f, 0f, 0f);
    n = 0i;
    loop {
        let _e385 = n;
        if (_e385 < 4i) {
            let _e387 = n;
            let _e389 = n;
            smokeStep = vec2<i32>((_e387 & 1i), (_e389 >> u32(1i)));
            let _e393 = corner;
            let _e394 = smokeStep;
            let _e395 = side_1;
            texel_1 = (_e393 + (_e394 * _e395));
            let _e399 = smokeStep[0u];
            if (_e399 == 1i) {
                let _e402 = f_1[0u];
                local_5 = _e402;
            } else {
                let _e404 = f_1[0u];
                local_5 = (1f - _e404);
            }
            let _e406 = local_5;
            let _e408 = smokeStep[1u];
            if (_e408 == 1i) {
                let _e411 = f_1[1u];
                local_6 = _e411;
            } else {
                let _e413 = f_1[1u];
                local_6 = (1f - _e413);
            }
            let _e415 = local_6;
            share = (_e406 * _e415);
            let _e417 = share;
            let _e418 = texel_1;
            let _e419 = textureLoad(localLightDataTexture, _e418, 0i);
            let _e421 = smokeNear_1;
            smokeNear_1 = (_e421 + (_e419 * _e417));
            let _e423 = share;
            let _e424 = texel_1;
            let _e426 = textureLoad(localLightDataTexture, (_e424 + vec2<i32>(1i, 0i)), 0i);
            let _e428 = smokeFar_1;
            smokeFar_1 = (_e428 + (_e426 * _e423));
            continue;
        } else {
            break;
        }
        continuing {
            let _e430 = n;
            n = (_e430 + 1i);
        }
    }
    let _e432 = smokeNear_1;
    param_1 = _e432;
    let _e433 = smokeFar_1;
    param_2 = _e433;
    let _e434 = at_2;
    param_3 = _e434;
    let _e435 = smokePass_u0028_vf4_u003b_vf4_u003b_f1_u003b((&param_1), (&param_2), (&param_3));
    return _e435;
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
    var phi_1253_: bool;
    var phi_1260_: bool;
    var phi_1339_: bool;
    var phi_1346_: bool;

    let _e307 = unnamed.cascadeView[3u];
    count = i32(_e307);
    let _e309 = count;
    if (_e309 == 0i) {
        let _e313 = unnamed_1.fogMatrices[1i];
        let _e314 = (*p_2);
        c_1 = (_e313 * vec4<f32>(_e314.x, _e314.y, _e314.z, 1f));
        let _e320 = c_1;
        let _e323 = c_1[3u];
        q = (_e320.xyz / vec3(_e323));
        let _e326 = q;
        uv_1 = ((_e326.xy * 0.5f) + vec2(0.5f));
        let _e332 = uv_1[1u];
        uv_1[1u] = (1f - _e332);
        let _e335 = uv_1;
        let _e337 = any((_e335 < vec2<f32>(0f, 0f)));
        phi_1253_ = _e337;
        if !(_e337) {
            let _e339 = uv_1;
            phi_1253_ = any((_e339 > vec2<f32>(1f, 1f)));
        }
        let _e343 = phi_1253_;
        phi_1260_ = _e343;
        if !(_e343) {
            let _e346 = q[2u];
            phi_1260_ = (_e346 > 1f);
        }
        let _e349 = phi_1260_;
        if _e349 {
            return 1f;
        }
        let _e351 = q[2u];
        let _e353 = uv_1;
        let _e354 = textureSampleLevel(shadowMapTexture, shadowMapSampler, _e353, 0f);
        return step((_e351 - 0.0015f), _e354.x);
    }
    let _e357 = (*p_2);
    let _e360 = unnamed_1.fogData[0i];
    let _e364 = unnamed.cascadeView;
    depth_1 = dot((_e357 - _e360.xyz), _e364.xyz);
    i = 0i;
    loop {
        let _e367 = i;
        if (_e367 < 4i) {
            let _e369 = i;
            let _e370 = count;
            if (_e369 >= _e370) {
                break;
            }
            let _e372 = depth_1;
            let _e373 = i;
            let _e376 = unnamed.cascadeSplits[_e373];
            if (_e372 > _e376) {
                continue;
            }
            let _e378 = i;
            let _e381 = unnamed.cascadeMatrices[_e378];
            let _e382 = (*p_2);
            c_2 = (_e381 * vec4<f32>(_e382.x, _e382.y, _e382.z, 1f));
            let _e388 = c_2;
            uv_2 = ((_e388.xy * 0.5f) + vec2(0.5f));
            let _e394 = uv_2[1u];
            uv_2[1u] = (1f - _e394);
            let _e397 = uv_2;
            let _e399 = any((_e397 < vec2<f32>(0f, 0f)));
            phi_1339_ = _e399;
            if !(_e399) {
                let _e401 = uv_2;
                phi_1339_ = any((_e401 > vec2<f32>(1f, 1f)));
            }
            let _e405 = phi_1339_;
            phi_1346_ = _e405;
            if !(_e405) {
                let _e408 = c_2[2u];
                phi_1346_ = (_e408 > 1f);
            }
            let _e411 = phi_1346_;
            if _e411 {
                return 1f;
            }
            let _e413 = c_2[2u];
            let _e414 = i;
            let _e417 = unnamed.cascadeTexels[_e414];
            let _e419 = i;
            let _e422 = unnamed.cascadeDepths[_e419];
            z = (_e413 - ((1.5f * _e417) / _e422));
            let _e425 = z;
            let _e426 = i;
            let _e429 = uv_2[0u];
            let _e431 = count;
            let _e435 = uv_2[1u];
            let _e437 = textureSampleLevel(shadowMapTexture, shadowMapSampler, vec2<f32>(((f32(_e426) + _e429) / f32(_e431)), _e435), 0f);
            return step(_e425, _e437.x);
        } else {
            break;
        }
        continuing {
            let _e440 = i;
            i = (_e440 + 1i);
        }
    }
    return 1f;
}

fn pointFace_u0028_vf3_u003b(ray: ptr<function, vec3<f32>>) -> i32 {
    var a_1: vec3<f32>;
    var phi_1905_: bool;

    let _e297 = (*ray);
    a_1 = abs(_e297);
    let _e300 = a_1[0u];
    let _e302 = a_1[1u];
    let _e303 = (_e300 >= _e302);
    phi_1905_ = _e303;
    if _e303 {
        let _e305 = a_1[0u];
        let _e307 = a_1[2u];
        phi_1905_ = (_e305 >= _e307);
    }
    let _e310 = phi_1905_;
    if _e310 {
        let _e312 = (*ray)[0u];
        return select(1i, 0i, (_e312 >= 0f));
    }
    let _e316 = a_1[1u];
    let _e318 = a_1[2u];
    if (_e316 >= _e318) {
        let _e321 = (*ray)[1u];
        return select(3i, 2i, (_e321 >= 0f));
    }
    let _e325 = (*ray)[2u];
    return select(5i, 4i, (_e325 >= 0f));
}

fn lightTexel_u0028_i1_u003b(index: ptr<function, i32>) -> vec4<f32> {
    let _e296 = (*index);
    let _e298 = (*index);
    let _e302 = textureLoad(localLightDataTexture, vec2<i32>((_e296 & 255i), (_e298 >> u32(8i))), 0i);
    return _e302;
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
    var phi_1822_: bool;
    var phi_1841_: bool;

    let _e323 = unnamed.localLights[1i][3u];
    let _e325 = (*i_1);
    let _e329 = unnamed.localLights[0i][0u];
    smokeMore = (i32(_e323) + (3i * (_e325 - i32(_e329))));
    let _e334 = (*ray_1);
    let _e336 = smokeMore;
    param_4 = (_e336 + 1i);
    let _e338 = lightTexel_u0028_i1_u003b((&param_4));
    let _e341 = smokeMore;
    param_5 = (_e341 + 2i);
    let _e343 = lightTexel_u0028_i1_u003b((&param_5));
    at_3 = ((length(_e334) - _e338.w) * _e343.w);
    let _e346 = at_3;
    if (_e346 <= 0f) {
        return 1f;
    }
    let _e348 = (*ray_1);
    let _e350 = (*ray_1)[0u];
    let _e353 = (*ray_1)[1u];
    let _e357 = (*ray_1)[2u];
    o = (_e348 / vec3(max(((abs(_e350) + abs(_e353)) + abs(_e357)), 0.000000001f)));
    let _e364 = o[2u];
    if (_e364 >= 0f) {
        let _e366 = o;
        local_7 = _e366.xy;
    } else {
        let _e368 = o;
        let _e374 = o[0u];
        let _e378 = o[1u];
        local_7 = ((vec2(1f) - abs(_e368.yx)) * vec2<f32>(select(-1f, 1f, (_e374 >= 0f)), select(-1f, 1f, (_e378 >= 0f))));
    }
    let _e383 = local_7;
    q_1 = _e383;
    let _e384 = q_1;
    uv_3 = ((((_e384 * 0.5f) + vec2(0.5f)) * 64f) - vec2(0.5f));
    let _e391 = uv_3;
    first = floor(_e391);
    let _e393 = uv_3;
    let _e394 = first;
    f_2 = (_e393 - _e394);
    let _e399 = unnamed.smokeMap[3i][0u];
    let _e401 = (*smokeSlot);
    let _e414 = unnamed.smokeMap[3i][1u];
    let _e416 = (*smokeSlot);
    origin = vec2<i32>((i32(_e399) + (128i * (_e401 - (i32(floor((f32(_e401) / f32(2i)))) * 2i)))), (i32(_e414) + (64i * (_e416 / 2i))));
    smokeNear_2 = vec4<f32>(0f, 0f, 0f, 0f);
    smokeFar_2 = vec4<f32>(0f, 0f, 0f, 0f);
    n_1 = 0i;
    loop {
        let _e421 = n_1;
        if (_e421 < 4i) {
            let _e423 = n_1;
            let _e425 = n_1;
            smokeStep_1 = vec2<i32>((_e423 & 1i), (_e425 >> u32(1i)));
            let _e429 = first;
            let _e431 = smokeStep_1;
            texel_2 = (vec2<i32>(_e429) + _e431);
            let _e434 = smokeStep_1[0u];
            if (_e434 == 1i) {
                let _e437 = f_2[0u];
                local_8 = _e437;
            } else {
                let _e439 = f_2[0u];
                local_8 = (1f - _e439);
            }
            let _e441 = local_8;
            let _e443 = smokeStep_1[1u];
            if (_e443 == 1i) {
                let _e446 = f_2[1u];
                local_9 = _e446;
            } else {
                let _e448 = f_2[1u];
                local_9 = (1f - _e448);
            }
            let _e450 = local_9;
            share_1 = (_e441 * _e450);
            let _e453 = texel_2[0u];
            let _e454 = (_e453 < 0i);
            phi_1822_ = _e454;
            if !(_e454) {
                let _e457 = texel_2[0u];
                phi_1822_ = (_e457 > 63i);
            }
            let _e460 = phi_1822_;
            if _e460 {
                let _e462 = texel_2[0u];
                let _e465 = texel_2[1u];
                texel_2 = vec2<i32>(clamp(_e462, 0i, 63i), (63i - _e465));
            }
            let _e469 = texel_2[1u];
            let _e470 = (_e469 < 0i);
            phi_1841_ = _e470;
            if !(_e470) {
                let _e473 = texel_2[1u];
                phi_1841_ = (_e473 > 63i);
            }
            let _e476 = phi_1841_;
            if _e476 {
                let _e478 = texel_2[0u];
                let _e481 = texel_2[1u];
                texel_2 = vec2<i32>((63i - _e478), clamp(_e481, 0i, 63i));
            }
            let _e484 = origin;
            let _e485 = texel_2;
            texel_2 = (_e484 + (clamp(_e485, vec2<i32>(0i, 0i), vec2<i32>(63i, 63i)) * vec2<i32>(2i, 1i)));
            let _e489 = share_1;
            let _e490 = texel_2;
            let _e491 = textureLoad(localLightDataTexture, _e490, 0i);
            let _e493 = smokeNear_2;
            smokeNear_2 = (_e493 + (_e491 * _e489));
            let _e495 = share_1;
            let _e496 = texel_2;
            let _e498 = textureLoad(localLightDataTexture, (_e496 + vec2<i32>(1i, 0i)), 0i);
            let _e500 = smokeFar_2;
            smokeFar_2 = (_e500 + (_e498 * _e495));
            continue;
        } else {
            break;
        }
        continuing {
            let _e502 = n_1;
            n_1 = (_e502 + 1i);
        }
    }
    let _e504 = smokeNear_2;
    param_6 = _e504;
    let _e505 = smokeFar_2;
    param_7 = _e505;
    let _e506 = at_3;
    param_8 = _e506;
    let _e507 = smokePass_u0028_vf4_u003b_vf4_u003b_f1_u003b((&param_6), (&param_7), (&param_8));
    return _e507;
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
    var phi_1960_: bool;
    var phi_2013_: bool;
    var phi_2113_: bool;
    var phi_2124_: bool;

    let _e326 = (*kind);
    if (abs((_e326 - 0.5f)) > 1f) {
        let _e333 = unnamed.localLights[1i][3u];
        let _e335 = (*i_2);
        let _e339 = unnamed.localLights[0i][0u];
        param_9 = (i32(_e333) + (3i * (_e335 - i32(_e339))));
        let _e344 = lightTexel_u0028_i1_u003b((&param_9));
        local_10 = _e344;
    } else {
        local_10 = vec4<f32>(0f, 0f, 0f, 0f);
    }
    let _e345 = local_10;
    more = _e345;
    phi_1960_ = NO_SMOKE_SHADOWS;
    if !(NO_SMOKE_SHADOWS) {
        let _e348 = more[3u];
        phi_1960_ = (_e348 <= 0.5f);
    }
    let _e351 = phi_1960_;
    if _e351 {
        local_11 = 1f;
    } else {
        let _e353 = more[3u];
        let _e356 = (*p_3);
        let _e357 = (*position);
        let _e359 = (*i_2);
        param_10 = _e359;
        param_11 = (i32(_e353) - 1i);
        param_12 = (_e356 - _e357);
        let _e360 = smokeLamp_u0028_i1_u003b_i1_u003b_vf3_u003b((&param_10), (&param_11), (&param_12));
        local_11 = _e360;
    }
    let _e361 = local_11;
    seen = _e361;
    let _e362 = (*setting);
    if (_e362 <= 0.5f) {
        let _e364 = seen;
        return _e364;
    }
    let _e365 = textureDimensions(localShadowMapTexture, 0i);
    size = vec2<i32>(_e365);
    let _e368 = size[0u];
    edge = (_e368 / 6i);
    let _e370 = (*setting);
    slot = (i32(_e370) - 1i);
    let _e374 = size[1u];
    let _e375 = edge;
    rows = (_e374 / _e375);
    let _e377 = (*kind);
    let _e378 = (_e377 > 0.5f);
    phi_2013_ = _e378;
    if _e378 {
        let _e380 = more[2u];
        phi_2013_ = (_e380 <= 0f);
    }
    let _e383 = phi_2013_;
    if _e383 {
        local_12 = 0i;
    } else {
        let _e384 = (*p_3);
        let _e385 = (*position);
        param_13 = (_e384 - _e385);
        let _e387 = pointFace_u0028_vf3_u003b((&param_13));
        local_12 = _e387;
    }
    let _e388 = local_12;
    face = _e388;
    let _e389 = slot;
    let _e390 = rows;
    let _e392 = face;
    let _e394 = slot;
    let _e395 = rows;
    cell = vec2<i32>(((_e389 / _e390) + _e392), (_e394 - (i32(floor((f32(_e394) / f32(_e395)))) * _e395)));
    let _e407 = unnamed.localLights[0i][0u];
    let _e411 = cell[1u];
    let _e414 = cell[0u];
    at_4 = ((4i * i32(_e407)) + (4i * ((6i * _e411) + _e414)));
    let _e418 = at_4;
    param_14 = _e418;
    let _e419 = lightTexel_u0028_i1_u003b((&param_14));
    let _e420 = at_4;
    param_15 = (_e420 + 1i);
    let _e422 = lightTexel_u0028_i1_u003b((&param_15));
    let _e423 = at_4;
    param_16 = (_e423 + 2i);
    let _e425 = lightTexel_u0028_i1_u003b((&param_16));
    let _e426 = at_4;
    param_17 = (_e426 + 3i);
    let _e428 = lightTexel_u0028_i1_u003b((&param_17));
    let _e450 = (*p_3);
    clip = (mat4x4<f32>(vec4<f32>(_e419.x, _e419.y, _e419.z, _e419.w), vec4<f32>(_e422.x, _e422.y, _e422.z, _e422.w), vec4<f32>(_e425.x, _e425.y, _e425.z, _e425.w), vec4<f32>(_e428.x, _e428.y, _e428.z, _e428.w)) * vec4<f32>(_e450.x, _e450.y, _e450.z, 1f));
    let _e457 = clip[3u];
    if (_e457 <= 0f) {
        let _e459 = seen;
        return _e459;
    }
    let _e460 = clip;
    let _e463 = clip[3u];
    q_2 = (_e460.xyz / vec3(_e463));
    let _e467 = q_2[2u];
    let _e468 = (_e467 < 0f);
    phi_2113_ = _e468;
    if !(_e468) {
        let _e471 = q_2[2u];
        phi_2113_ = (_e471 > 1f);
    }
    let _e474 = phi_2113_;
    phi_2124_ = _e474;
    if !(_e474) {
        let _e476 = q_2;
        phi_2124_ = any((abs(_e476.xy) > vec2<f32>(1.00001f, 1.00001f)));
    }
    let _e482 = phi_2124_;
    if _e482 {
        let _e483 = seen;
        return _e483;
    }
    let _e484 = q_2;
    uv_4 = ((_e484.xy * 0.5f) + vec2(0.5f));
    let _e490 = uv_4[1u];
    uv_4[1u] = (1f - _e490);
    let _e493 = uv_4;
    let _e494 = edge;
    let _e498 = edge;
    texel_3 = clamp(vec2<i32>((_e493 * f32(_e494))), vec2<i32>(0i, 0i), vec2((_e498 - 1i)));
    let _e503 = q_2[2u];
    let _e504 = edge;
    let _e505 = cell;
    let _e508 = texel_3;
    let _e510 = textureLoad(localShadowMapTexture, ((vec2(_e504) * _e505) + _e508), 0i);
    lit = step(_e503, _e510.x);
    let _e513 = seen;
    let _e514 = lit;
    let _e515 = (*setting);
    return (_e513 * mix(_e514, 1f, fract(_e515)));
}

fn phase_u0028_f1_u003b_f1_u003b(g: ptr<function, f32>, c_3: ptr<function, f32>) -> f32 {
    var d: f32;

    let _e298 = (*g);
    let _e299 = (*g);
    let _e302 = (*g);
    let _e304 = (*c_3);
    d = ((1f + (_e298 * _e299)) - ((2f * _e302) * _e304));
    let _e307 = (*g);
    let _e308 = (*g);
    let _e311 = d;
    let _e313 = d;
    return ((1f - (_e307 * _e308)) / ((12.566371f * _e311) * sqrt(_e313)));
}

fn areaPhase_u0028_f1_u003b_vf3_u003b_vf3_u003b(g_1: ptr<function, f32>, ray_2: ptr<function, vec3<f32>>, mean: ptr<function, vec3<f32>>) -> f32 {
    var even: f32;
    var param_18: f32;
    var param_19: f32;

    let _e301 = (*mean);
    even = length(_e301);
    let _e303 = (*g_1);
    let _e304 = even;
    let _e306 = (*ray_2);
    let _e307 = (*mean);
    let _e310 = even;
    param_18 = (_e303 * _e304);
    param_19 = (-(dot(_e306, _e307)) / max(_e310, 0.000001f));
    let _e313 = phase_u0028_f1_u003b_f1_u003b((&param_18), (&param_19));
    return _e313;
}

fn areaEdge_u0028_vf3_u003b_vf3_u003b(a_2: ptr<function, vec3<f32>>, b: ptr<function, vec3<f32>>) -> vec3<f32> {
    var across: vec3<f32>;
    var sine: f32;
    var local_13: vec3<f32>;

    let _e300 = (*a_2);
    let _e301 = (*b);
    across = cross(_e300, _e301);
    let _e303 = across;
    sine = length(_e303);
    let _e305 = sine;
    if (_e305 > 0.0000001f) {
        let _e307 = across;
        let _e308 = sine;
        let _e309 = (*a_2);
        let _e310 = (*b);
        let _e314 = sine;
        local_13 = (_e307 * ((0.5f * atan2(_e308, dot(_e309, _e310))) / _e314));
    } else {
        local_13 = vec3<f32>(0f, 0f, 0f);
    }
    let _e317 = local_13;
    return _e317;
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

    let _e325 = (*axis);
    let _e326 = (*offset);
    ahead = dot(_e325, _e326);
    let _e328 = (*offset);
    let _e329 = (*offset);
    d2_ = dot(_e328, _e329);
    let _e331 = ahead;
    if (_e331 <= 0.00001f) {
        return vec4<f32>(0f, 0f, 0f, 0f);
    }
    let _e333 = (*side_2);
    wide = length(_e333);
    let _e335 = (*rise);
    tall = length(_e335);
    let _e337 = d2_;
    let _e338 = wide;
    let _e339 = wide;
    let _e341 = tall;
    let _e342 = tall;
    if (_e337 > (400f * max((_e338 * _e339), (_e341 * _e342)))) {
        let _e347 = (*offset);
        let _e348 = ahead;
        let _e349 = d2_;
        let _e355 = d2_;
        return (vec4<f32>(_e347.x, _e347.y, _e347.z, (_e348 / _e349)) * inverseSqrt(_e355));
    }
    let _e358 = (*offset);
    let _e359 = (*side_2);
    let _e361 = wide;
    x = (dot(_e358, _e359) / _e361);
    let _e363 = (*offset);
    let _e364 = (*rise);
    let _e366 = tall;
    y = (dot(_e363, _e364) / _e366);
    let _e368 = x;
    let _e369 = wide;
    let _e371 = x;
    let _e372 = wide;
    u = vec2<f32>((_e368 - _e369), (_e371 + _e372));
    let _e375 = y;
    let _e376 = tall;
    let _e378 = y;
    let _e379 = tall;
    v = vec2<f32>((_e375 - _e376), (_e378 + _e379));
    let _e382 = u;
    across_1 = _e382.xyxy;
    let _e384 = v;
    up = _e384.xxyy;
    let _e386 = across_1;
    let _e387 = up;
    let _e389 = ahead;
    let _e390 = across_1;
    let _e391 = across_1;
    let _e393 = up;
    let _e394 = up;
    let _e397 = ahead;
    let _e398 = ahead;
    corner_1 = atan(((_e386 * _e387) / (sqrt((((_e390 * _e391) + (_e393 * _e394)) + vec4((_e397 * _e398)))) * _e389)));
    let _e407 = corner_1[0u];
    let _e409 = corner_1[1u];
    let _e412 = corner_1[2u];
    let _e415 = corner_1[3u];
    angle = max((((_e407 - _e409) - _e412) + _e415), 0.000000001f);
    let _e418 = (*offset);
    let _e419 = (*side_2);
    let _e421 = (*rise);
    a_3 = normalize(((_e418 - _e419) - _e421));
    let _e424 = (*offset);
    let _e425 = (*side_2);
    let _e427 = (*rise);
    b_1 = normalize(((_e424 + _e425) - _e427));
    let _e430 = (*offset);
    let _e431 = (*side_2);
    let _e433 = (*rise);
    c_4 = normalize(((_e430 + _e431) + _e433));
    let _e436 = (*offset);
    let _e437 = (*side_2);
    let _e439 = (*rise);
    d_1 = normalize(((_e436 - _e437) + _e439));
    let _e442 = a_3;
    param_20 = _e442;
    let _e443 = b_1;
    param_21 = _e443;
    let _e444 = areaEdge_u0028_vf3_u003b_vf3_u003b((&param_20), (&param_21));
    let _e445 = b_1;
    param_22 = _e445;
    let _e446 = c_4;
    param_23 = _e446;
    let _e447 = areaEdge_u0028_vf3_u003b_vf3_u003b((&param_22), (&param_23));
    let _e449 = c_4;
    param_24 = _e449;
    let _e450 = d_1;
    param_25 = _e450;
    let _e451 = areaEdge_u0028_vf3_u003b_vf3_u003b((&param_24), (&param_25));
    let _e453 = d_1;
    param_26 = _e453;
    let _e454 = a_3;
    param_27 = _e454;
    let _e455 = areaEdge_u0028_vf3_u003b_vf3_u003b((&param_26), (&param_27));
    flow = (((_e444 + _e447) + _e451) + _e455);
    let _e457 = flow;
    let _e458 = (*axis);
    let _e462 = flow;
    flow = (_e462 * select(1f, -1f, (dot(_e457, _e458) < 0f)));
    let _e464 = flow;
    let _e465 = angle;
    let _e466 = flow;
    let _e470 = (_e464 / vec3(max(_e465, length(_e466))));
    let _e471 = angle;
    let _e472 = (*size_1);
    return vec4<f32>(_e470.x, _e470.y, _e470.z, min((_e471 / _e472), 100f));
}

fn ownFalloff_u0028_i1_u003b_f1_u003b_f1_u003b(i_3: ptr<function, i32>, kind_1: ptr<function, f32>, d2_1: ptr<function, f32>) -> f32 {
    var power: f32;
    var param_28: i32;
    var local_14: f32;

    let _e301 = (*kind_1);
    if (abs((_e301 - 0.5f)) < 1f) {
        return 1f;
    }
    let _e308 = unnamed.localLights[1i][3u];
    let _e310 = (*i_3);
    let _e314 = unnamed.localLights[0i][0u];
    param_28 = (i32(_e308) + (3i * (_e310 - i32(_e314))));
    let _e319 = lightTexel_u0028_i1_u003b((&param_28));
    power = _e319.y;
    let _e321 = power;
    if (_e321 == 0f) {
        local_14 = 1f;
    } else {
        let _e323 = (*d2_1);
        let _e325 = power;
        local_14 = pow(max(_e323, 0.0001f), _e325);
    }
    let _e327 = local_14;
    return _e327;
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
    var phi_2801_: bool;

    let _e364 = unnamed.localLights[0i][0u];
    if (_e364 < 0.5f) {
        return vec3<f32>(0f, 0f, 0f);
    }
    let _e368 = unnamed.localLights[1i];
    grid = _e368;
    let _e371 = unnamed.localLights[2i];
    slices = _e371;
    let _e372 = (*range);
    let _e374 = slices[0u];
    if (_e372 <= _e374) {
        local_15 = 0i;
    } else {
        let _e376 = (*range);
        let _e378 = slices[0u];
        let _e382 = slices[1u];
        local_15 = i32(floor((log((_e376 / _e378)) * _e382)));
    }
    let _e386 = local_15;
    slice = _e386;
    let _e387 = slice;
    let _e389 = grid[2u];
    if (_e387 >= i32(_e389)) {
        return vec3<f32>(0f, 0f, 0f);
    }
    let _e392 = slice;
    let _e394 = grid[1u];
    let _e398 = (*tile)[1u];
    let _e401 = grid[0u];
    let _e405 = (*tile)[0u];
    cluster = ((((_e392 * i32(_e394)) + _e398) * i32(_e401)) + _e405);
    let _e408 = grid[3u];
    let _e410 = cluster;
    param_29 = (i32(_e408) + (_e410 / 2i));
    let _e413 = lightTexel_u0028_i1_u003b((&param_29));
    ranges = _e413;
    let _e414 = cluster;
    if ((_e414 & 1i) == 0i) {
        let _e417 = ranges;
        local_16 = _e417.xy;
    } else {
        let _e419 = ranges;
        local_16 = _e419.zw;
    }
    let _e421 = local_16;
    entry = _e421;
    let _e423 = entry[0u];
    first_1 = i32(_e423);
    let _e426 = entry[1u];
    count_1 = i32(_e426);
    sum = vec3<f32>(0f, 0f, 0f);
    k_1 = 0i;
    loop {
        let _e428 = k_1;
        let _e429 = count_1;
        if (_e428 < _e429) {
            let _e431 = first_1;
            let _e432 = k_1;
            item = (_e431 + _e432);
            let _e435 = slices[2u];
            let _e437 = item;
            param_30 = (i32(_e435) + (_e437 / 4i));
            let _e440 = lightTexel_u0028_i1_u003b((&param_30));
            let _e441 = item;
            let _e442 = (_e441 & 3i);
            i_4 = i32(select(select(select(_e440[0i], _e440[1i], (1i == _e442)), _e440[2i], (2i == _e442)), _e440[3i], (3i == _e442)));
            let _e458 = i_4;
            param_31 = (4i * _e458);
            let _e460 = lightTexel_u0028_i1_u003b((&param_31));
            source = _e460;
            let _e461 = i_4;
            param_32 = ((4i * _e461) + 1i);
            let _e464 = lightTexel_u0028_i1_u003b((&param_32));
            intensity = _e464;
            let _e465 = source;
            let _e467 = (*p_4);
            delta = (_e465.xyz - _e467);
            let _e469 = delta;
            let _e470 = delta;
            d2_2 = dot(_e469, _e470);
            let _e473 = source[3u];
            let _e475 = source[3u];
            r2_ = (_e473 * _e475);
            let _e477 = d2_2;
            let _e479 = d2_2;
            let _e480 = r2_;
            if ((_e477 <= 0.00000000000000000001f) || (_e479 >= _e480)) {
                continue;
            }
            let _e483 = delta;
            let _e484 = d2_2;
            toward = (_e483 * inverseSqrt(_e484));
            scattered = 0f;
            let _e487 = d2_2;
            let _e488 = r2_;
            ratio = (_e487 / _e488);
            let _e490 = ratio;
            let _e491 = ratio;
            cutoff = max(0f, (1f - (_e490 * _e491)));
            let _e495 = cutoff;
            let _e496 = cutoff;
            let _e498 = d2_2;
            let _e501 = i_4;
            param_33 = _e501;
            let _e503 = intensity[3u];
            param_34 = _e503;
            let _e504 = d2_2;
            param_35 = _e504;
            let _e505 = ownFalloff_u0028_i1_u003b_f1_u003b_f1_u003b((&param_33), (&param_34), (&param_35));
            attenuation = (((_e495 * _e496) / max(_e498, 0.01f)) * _e505);
            let _e507 = i_4;
            param_36 = ((4i * _e507) + 3i);
            let _e510 = lightTexel_u0028_i1_u003b((&param_36));
            settings = _e510;
            let _e512 = grid[3u];
            let _e514 = i_4;
            let _e518 = unnamed.localLights[0i][0u];
            more_1 = (i32(_e512) + (3i * (_e514 - i32(_e518))));
            let _e524 = intensity[3u];
            if (_e524 > 1.5f) {
                let _e526 = more_1;
                param_37 = _e526;
                let _e527 = lightTexel_u0028_i1_u003b((&param_37));
                local_17 = _e527.z;
            } else {
                local_17 = 0f;
            }
            let _e529 = local_17;
            size_2 = _e529;
            let _e530 = size_2;
            if (_e530 > 0f) {
                let _e532 = i_4;
                param_38 = ((4i * _e532) + 2i);
                let _e535 = lightTexel_u0028_i1_u003b((&param_38));
                axis_1 = _e535.xyz;
                let _e537 = delta;
                let _e539 = more_1;
                param_39 = (_e539 + 1i);
                let _e541 = lightTexel_u0028_i1_u003b((&param_39));
                let _e542 = more_1;
                param_40 = (_e542 + 2i);
                let _e544 = lightTexel_u0028_i1_u003b((&param_40));
                param_41 = -(_e537);
                let _e545 = axis_1;
                param_42 = _e545;
                param_43 = _e541.xyz;
                param_44 = _e544.xyz;
                let _e548 = size_2;
                param_45 = _e548;
                let _e549 = areaGlow_u0028_vf3_u003b_vf3_u003b_vf3_u003b_vf3_u003b_f1_u003b((&param_41), (&param_42), (&param_43), (&param_44), (&param_45));
                glow = _e549;
                let _e551 = glow[3u];
                if (_e551 <= 0f) {
                    continue;
                }
                let _e553 = d2_2;
                let _e556 = glow[3u];
                let _e558 = attenuation;
                attenuation = (_e558 * (max(_e553, 0.01f) * _e556));
                let _e560 = (*g_2);
                param_46 = _e560;
                let _e561 = (*ray_3);
                param_47 = _e561;
                let _e562 = glow;
                param_48 = _e562.xyz;
                let _e564 = areaPhase_u0028_f1_u003b_vf3_u003b_vf3_u003b((&param_46), (&param_47), (&param_48));
                scattered = _e564;
            } else {
                let _e566 = intensity[3u];
                if (_e566 > 0.5f) {
                    let _e568 = i_4;
                    param_49 = ((4i * _e568) + 2i);
                    let _e571 = lightTexel_u0028_i1_u003b((&param_49));
                    cone = _e571;
                    let _e572 = cone;
                    let _e574 = toward;
                    angle_1 = dot(_e572.xyz, -(_e574));
                    let _e577 = angle_1;
                    let _e579 = cone[3u];
                    if (_e577 <= _e579) {
                        continue;
                    }
                    let _e582 = settings[0u];
                    let _e584 = cone[3u];
                    if (_e582 > _e584) {
                        let _e587 = cone[3u];
                        let _e589 = settings[0u];
                        let _e590 = angle_1;
                        let _e592 = attenuation;
                        attenuation = (_e592 * smoothstep(_e587, _e589, _e590));
                    }
                }
            }
            let _e595 = settings[2u];
            let _e596 = size_2;
            if (_e596 > 0f) {
                let _e598 = scattered;
                local_18 = _e598;
            } else {
                let _e599 = (*ray_3);
                let _e600 = toward;
                let _e602 = (*g_2);
                param_50 = _e602;
                param_51 = dot(_e599, _e600);
                let _e603 = phase_u0028_f1_u003b_f1_u003b((&param_50), (&param_51));
                local_18 = _e603;
            }
            let _e604 = local_18;
            let _e606 = attenuation;
            attenuation = (_e606 * (_e595 * _e604));
            let _e608 = attenuation;
            let _e609 = (_e608 > 0f);
            phi_2801_ = _e609;
            if _e609 {
                let _e611 = settings[1u];
                phi_2801_ = (_e611 > 0.5f);
            }
            let _e614 = phi_2801_;
            if _e614 {
                let _e615 = i_4;
                param_52 = _e615;
                let _e617 = settings[1u];
                param_53 = _e617;
                let _e619 = intensity[3u];
                param_54 = _e619;
                let _e620 = source;
                param_55 = _e620.xyz;
                let _e622 = (*p_4);
                param_56 = _e622;
                let _e623 = lampVisibility_u0028_i1_u003b_f1_u003b_f1_u003b_vf3_u003b_vf3_u003b((&param_52), (&param_53), (&param_54), (&param_55), (&param_56));
                let _e624 = attenuation;
                attenuation = (_e624 * _e623);
            }
            let _e626 = intensity;
            let _e628 = attenuation;
            let _e630 = sum;
            sum = (_e630 + (_e626.xyz * _e628));
            continue;
        } else {
            break;
        }
        continuing {
            let _e632 = k_1;
            k_1 = (_e632 + 1i);
        }
    }
    let _e634 = sum;
    return _e634;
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

    let _e318 = unnamed_1.fogData[5i];
    let _e324 = unnamed.weatherData[1i][2u];
    let _e327 = unnamed.weatherData[3i];
    sky = ((_e318.xyz * 3.1415927f) + (_e327.xyz * _e324));
    let _e334 = unnamed_1.fogData[4i][1u];
    if (_e334 > 0f) {
        let _e339 = unnamed_1.fogData[4i][1u];
        let _e341 = (*p_5);
        param_57 = _e341;
        let _e342 = (*t);
        param_58 = _e342;
        let _e343 = (*tile_1);
        param_59 = _e343;
        let _e344 = (*ray_4);
        param_60 = _e344;
        param_61 = 0f;
        let _e345 = localScatter_u0028_vf3_u003b_f1_u003b_vi2_u003b_vf3_u003b_f1_u003b((&param_57), (&param_58), (&param_59), (&param_60), (&param_61));
        let _e347 = sky;
        sky = (_e347 + (_e345 * (_e339 * 4f)));
    }
    let _e350 = (*l_1)[1u];
    lit_1 = (0.5f * max(_e350, 0f));
    let _e353 = lit_1;
    if (_e353 > 0f) {
        let _e355 = (*p_5);
        param_62 = _e355;
        let _e356 = sunShadow_u0028_vf3_u003b((&param_62));
        let _e357 = (*p_5);
        param_63 = _e357;
        let _e358 = smokeSun_u0028_vf3_u003b((&param_63));
        let _e360 = lit_1;
        lit_1 = (_e360 * (_e356 * _e358));
    }
    let _e362 = (*clouds);
    let _e363 = lit_1;
    if (_e362 && (_e363 > 0f)) {
        let _e366 = (*p_5);
        param_64 = _e366;
        let _e367 = (*l_1);
        param_65 = _e367;
        let _e369 = unnamed.cloudLayer;
        param_66 = _e369;
        let _e371 = unnamed.cloudMap;
        param_67 = _e371;
        let _e372 = cloudShadow_u0028_vf3_u003b_vf3_u003b_vf4_u003b_vf4_u003b((&param_64), (&param_65), (&param_66), (&param_67));
        let _e373 = lit_1;
        lit_1 = (_e373 * _e372);
    }
    let _e377 = unnamed.weatherData[20i];
    let _e379 = sky;
    let _e380 = (*sun);
    let _e381 = lit_1;
    let _e385 = unnamed_1.fogData[48i];
    return (_e377.xyz * (_e379 + (_e385.xyz * (_e380 * _e381))));
}

fn rainHeight_u0028_vi2_u003b_i1_u003b(at_5: ptr<function, vec2<i32>>, layer_1: ptr<function, i32>) -> f32 {
    var side_3: i32;

    let _e301 = unnamed.rainMap[2i][1u];
    side_3 = i32(_e301);
    let _e303 = side_3;
    let _e305 = (*at_5);
    (*at_5) = (_e305 & vec2((_e303 - 1i)));
    let _e308 = (*layer_1);
    let _e309 = side_3;
    let _e315 = (*at_5)[0u];
    let _e320 = (*at_5)[1u];
    let _e322 = textureLoad(localLightDataTexture, vec2<i32>(((256i + (_e308 * (_e309 >> u32(2i)))) + (_e315 >> u32(2i))), _e320), 0i);
    let _e324 = (*at_5)[0u];
    let _e325 = (_e324 & 3i);
    return select(select(select(_e322[0i], _e322[1i], (1i == _e325)), _e322[2i], (2i == _e325)), _e322[3i], (3i == _e325));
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
    var phi_835_: bool;

    let _e316 = (*layer_2);
    if (_e316 == 0i) {
        let _e321 = unnamed.rainMap[2i][2u];
        local_19 = _e321;
    } else {
        let _e325 = unnamed.rainMap[2i][3u];
        local_19 = _e325;
    }
    let _e326 = local_19;
    if (_e326 < 0.5f) {
        return 0f;
    }
    let _e328 = (*layer_2);
    let _e331 = unnamed.rainMap[_e328];
    window = _e331;
    let _e332 = (*p_6);
    let _e334 = window;
    let _e337 = (*p_6)[1u];
    let _e343 = unnamed.rainMap[2i][0u];
    let _e346 = (*n_2);
    at_6 = ((((_e332.xz + (_e334.zw * _e337)) / vec2(_e343)) + (_e346.xz * 1.5f)) - vec2(0.5f));
    let _e353 = (*p_6)[1u];
    let _e357 = unnamed.rainMap[2i][0u];
    let _e360 = (*n_2)[1u];
    height = (_e353 + ((1.5f * _e357) * _e360));
    let _e363 = at_6;
    first_2 = floor(_e363);
    let _e365 = first_2;
    let _e366 = window;
    inside_1 = (_e365 - _e366.xy);
    let _e369 = inside_1;
    let _e371 = any((_e369 < vec2<f32>(0f, 0f)));
    phi_835_ = _e371;
    if !(_e371) {
        let _e373 = inside_1;
        let _e377 = unnamed.rainMap[2i][1u];
        phi_835_ = any((_e373 >= vec2((_e377 - 1f))));
    }
    let _e383 = phi_835_;
    if _e383 {
        return 0f;
    }
    let _e384 = first_2;
    texel_4 = vec2<i32>(_e384);
    let _e386 = at_6;
    let _e387 = first_2;
    f_3 = (_e386 - _e387);
    let _e389 = texel_4;
    param_68 = _e389;
    let _e390 = (*layer_2);
    param_69 = _e390;
    let _e391 = rainHeight_u0028_vi2_u003b_i1_u003b((&param_68), (&param_69));
    let _e392 = texel_4;
    param_70 = (_e392 + vec2<i32>(1i, 0i));
    let _e394 = (*layer_2);
    param_71 = _e394;
    let _e395 = rainHeight_u0028_vi2_u003b_i1_u003b((&param_70), (&param_71));
    let _e396 = texel_4;
    param_72 = (_e396 + vec2<i32>(0i, 1i));
    let _e398 = (*layer_2);
    param_73 = _e398;
    let _e399 = rainHeight_u0028_vi2_u003b_i1_u003b((&param_72), (&param_73));
    let _e400 = texel_4;
    param_74 = (_e400 + vec2<i32>(1i, 1i));
    let _e402 = (*layer_2);
    param_75 = _e402;
    let _e403 = rainHeight_u0028_vi2_u003b_i1_u003b((&param_74), (&param_75));
    above = vec4<f32>(_e391, _e395, _e399, _e403);
    let _e405 = above;
    let _e406 = height;
    covered = select(vec4<f32>(0f, 0f, 0f, 0f), vec4<f32>(1f, 1f, 1f, 1f), (_e405 > vec4(_e406)));
    let _e411 = covered[0u];
    let _e413 = covered[1u];
    let _e415 = f_3[0u];
    let _e418 = covered[2u];
    let _e420 = covered[3u];
    let _e422 = f_3[0u];
    let _e425 = f_3[1u];
    return mix(mix(_e411, _e413, _e415), mix(_e418, _e420, _e422), _e425);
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

    let _e309 = unnamed.weatherData[1i][3u];
    count_2 = i32(_e309);
    let _e313 = unnamed.weatherData[2i];
    let _e318 = unnamed.weatherData[3i][3u];
    slant = (_e313.xy / vec2(max(_e318, 0.001f)));
    cover = 0f;
    i_5 = 0i;
    loop {
        let _e322 = i_5;
        if (_e322 < 8i) {
            let _e324 = i_5;
            let _e325 = count_2;
            if (_e324 >= _e325) {
                break;
            }
            let _e327 = i_5;
            let _e332 = unnamed.weatherData[(4i + (2i * _e327))];
            lo = _e332.xyz;
            let _e334 = i_5;
            let _e339 = unnamed.weatherData[(5i + (2i * _e334))];
            hi = _e339.xyz;
            let _e342 = lo[1u];
            let _e344 = (*p_7)[1u];
            h_1 = (_e342 - _e344);
            let _e346 = h_1;
            if (_e346 < 0f) {
                continue;
            }
            let _e348 = (*p_7);
            let _e350 = slant;
            let _e351 = h_1;
            q_3 = (_e348.xz - (_e350 * _e351));
            let _e355 = q_3[0u];
            let _e357 = lo[0u];
            let _e360 = hi[0u];
            let _e362 = q_3[0u];
            let _e366 = q_3[1u];
            let _e368 = lo[2u];
            let _e371 = hi[2u];
            let _e373 = q_3[1u];
            inside_2 = min(min((_e355 - _e357), (_e360 - _e362)), min((_e366 - _e368), (_e371 - _e373)));
            let _e377 = h_1;
            edge_1 = (0.08f + (0.03f * _e377));
            let _e380 = cover;
            let _e381 = edge_1;
            let _e383 = edge_1;
            let _e384 = inside_2;
            cover = max(_e380, smoothstep(-(_e381), _e383, _e384));
            continue;
        } else {
            break;
        }
        continuing {
            let _e387 = i_5;
            i_5 = (_e387 + 1i);
        }
    }
    let _e389 = cover;
    return _e389;
}

fn airCover_u0028_vf3_u003b_i1_u003b(p_8: ptr<function, vec3<f32>>, layer_3: ptr<function, i32>) -> f32 {
    var param_76: vec3<f32>;
    var param_77: vec3<f32>;
    var param_78: vec3<f32>;
    var param_79: i32;

    let _e301 = (*p_8);
    param_76 = _e301;
    let _e302 = shelterCover_u0028_vf3_u003b((&param_76));
    let _e303 = (*p_8);
    param_77 = _e303;
    param_78 = vec3<f32>(0f, 1f, 0f);
    let _e304 = (*layer_3);
    param_79 = _e304;
    let _e305 = mapCover_u0028_vf3_u003b_vf3_u003b_i1_u003b((&param_77), (&param_78), (&param_79));
    return max(_e302, _e305);
}

fn hash21_u0028_vf2_u003b(p_9: ptr<function, vec2<f32>>) -> f32 {
    var a_4: vec3<f32>;

    let _e297 = (*p_9);
    a_4 = fract((_e297.xyx * vec3<f32>(0.1031f, 0.103f, 0.0973f)));
    let _e301 = a_4;
    let _e302 = a_4;
    let _e307 = a_4;
    a_4 = (_e307 + vec3(dot(_e301, (_e302.yzx + vec3(33.33f)))));
    let _e311 = a_4[0u];
    let _e313 = a_4[1u];
    let _e316 = a_4[2u];
    return fract(((_e311 + _e313) * _e316));
}

fn noise2_u0028_vf2_u003b(p_10: ptr<function, vec2<f32>>) -> f32 {
    var q_4: vec2<f32>;
    var f_4: vec2<f32>;
    var param_80: vec2<f32>;
    var param_81: vec2<f32>;
    var param_82: vec2<f32>;
    var param_83: vec2<f32>;

    let _e302 = (*p_10);
    q_4 = floor(_e302);
    let _e304 = (*p_10);
    f_4 = fract(_e304);
    let _e306 = f_4;
    let _e307 = f_4;
    let _e309 = f_4;
    f_4 = ((_e306 * _e307) * (vec2(3f) - (_e309 * 2f)));
    let _e314 = q_4;
    param_80 = _e314;
    let _e315 = hash21_u0028_vf2_u003b((&param_80));
    let _e316 = q_4;
    param_81 = (_e316 + vec2<f32>(1f, 0f));
    let _e318 = hash21_u0028_vf2_u003b((&param_81));
    let _e320 = f_4[0u];
    let _e322 = q_4;
    param_82 = (_e322 + vec2<f32>(0f, 1f));
    let _e324 = hash21_u0028_vf2_u003b((&param_82));
    let _e325 = q_4;
    param_83 = (_e325 + vec2<f32>(1f, 1f));
    let _e327 = hash21_u0028_vf2_u003b((&param_83));
    let _e329 = f_4[0u];
    let _e332 = f_4[1u];
    return mix(mix(_e315, _e318, _e320), mix(_e324, _e327, _e329), _e332);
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
    var phi_4037_: bool;
    var phi_4071_: bool;
    var phi_4376_: bool;

    (*glow_1) = vec3<f32>(0f, 0f, 0f);
    let _e401 = unnamed.weatherData[21i][0u];
    rain = _e401;
    let _e405 = unnamed.weatherData[21i][1u];
    snow = _e405;
    let _e409 = unnamed.weatherData[21i][2u];
    heavy = min((fract(_e409) * 1.001f), 1f);
    let _e416 = unnamed.weatherData[21i][2u];
    deep = (floor(_e416) / 16f);
    let _e422 = unnamed.weatherData[21i][3u];
    varied = (_e422 - (floor((_e422 / 2f)) * 2f));
    let _e430 = unnamed.weatherData[21i][3u];
    painted = (floor((_e430 / 2f)) / 16f);
    let _e434 = (*ray_5);
    let _e436 = (*ray_5);
    flat2_ = dot(_e434.xz, _e436.xz);
    let _e439 = rain;
    let _e440 = snow;
    let _e443 = flat2_;
    if (((_e439 + _e440) <= 0f) || (_e443 < 0.0001f)) {
        return vec4<f32>(0f, 0f, 0f, 0f);
    }
    let _e446 = flat2_;
    flatLength = sqrt(_e446);
    let _e449 = (*ray_5)[2u];
    let _e451 = (*ray_5)[0u];
    angle_2 = atan2(_e449, _e451);
    let _e454 = (*ray_5)[2u];
    let _e457 = (*ray_5)[0u];
    let _e459 = flatLength;
    tangent = (vec2<f32>(-(_e454), _e457) / vec2(_e459));
    sum_1 = vec3<f32>(0f, 0f, 0f);
    covered_1 = 0f;
    let _e462 = painted;
    layers = select(6i, 5i, (_e462 > 0f));
    layer_4 = 0i;
    loop {
        let _e465 = layer_4;
        let _e466 = layers;
        if (_e465 < _e466) {
            let _e468 = layer_4;
            radius = (1.5f * exp2(f32(_e468)));
            let _e472 = radius;
            let _e473 = flatLength;
            t_1 = (_e472 / _e473);
            let _e475 = t_1;
            let _e476 = (*dist);
            if (_e475 >= _e476) {
                break;
            }
            let _e478 = (*eye);
            let _e479 = (*ray_5);
            let _e480 = t_1;
            p_11 = (_e478 + (_e479 * _e480));
            let _e483 = angle_2;
            let _e484 = radius;
            u_1 = (_e483 * _e484);
            let _e486 = layer_4;
            seed = (f32(_e486) * 13.7f);
            let _e490 = p_11[1u];
            let _e492 = (*eye)[1u];
            let _e496 = unnamed.weatherData[2i];
            let _e498 = tangent;
            lean = ((_e490 - _e492) * dot(_e496.xy, _e498));
            let _e502 = p_11[1u];
            let _e504 = (*eye)[1u];
            let _e508 = unnamed.weatherData[2i];
            let _e510 = (*ray_5);
            let _e514 = flatLength;
            let _e515 = radius;
            turn = (((_e502 - _e504) * dot(_e508.xy, _e510.xz)) / (_e514 * _e515));
            let _e518 = covered_1;
            let _e520 = (*clearing);
            let _e522 = t_1;
            let _e523 = (*limit);
            seen_1 = ((1f - _e518) * pow(max(_e520, 0.000001f), min((_e522 / _e523), 1f)));
            let _e528 = rain;
            if (_e528 > 0f) {
                let _e530 = painted;
                height_1 = mix(1.2f, 3.4f, _e530);
                let _e532 = layer_4;
                off = (f32(_e532) / 5f);
                let _e535 = heavy;
                let _e538 = off;
                let _e540 = deep;
                let _e542 = painted;
                streak = mix(mix((0.5f + (0.55f * _e535)), mix(0.24f, 0.85f, _e538), _e540), 2.1f, _e542);
                let _e544 = radius;
                let _e546 = deep;
                let _e548 = radius;
                let _e551 = painted;
                let _e555 = heavy;
                around = floor(((6.2831855f * _e544) / (((0.09f + (mix(0.02f, 0.014f, _e546) * _e548)) * (1f + (2.4f * _e551))) / (1f + (0.8f * _e555)))));
                let _e561 = radius;
                let _e563 = around;
                width = ((6.2831855f * _e561) / _e563);
                let _e565 = u_1;
                let _e566 = lean;
                let _e569 = width;
                x_1 = ((_e565 + (_e566 / 9f)) / _e569);
                let _e571 = x_1;
                let _e572 = floor(_e571);
                let _e573 = around;
                column = (_e572 - (floor((_e572 / _e573)) * _e573));
                let _e579 = p_11[1u];
                let _e580 = (*time_1);
                let _e583 = height_1;
                let _e585 = column;
                let _e586 = seed;
                param_84 = vec2<f32>(_e585, (_e586 + 5.3f));
                let _e589 = hash21_u0028_vf2_u003b((&param_84));
                y_1 = (((_e579 + (9f * _e580)) / _e583) + _e589);
                let _e591 = column;
                let _e592 = y_1;
                let _e595 = seed;
                cell_1 = (vec2<f32>(_e591, floor(_e592)) + vec2(_e595));
                let _e598 = angle_2;
                let _e600 = (*time_1);
                let _e603 = seed;
                let _e608 = angle_2;
                let _e610 = (*time_1);
                let _e613 = seed;
                curtain = ((0.5f + (0.28f * sin((((2f * _e598) + (0.5f * _e600)) + _e603)))) + (0.22f * sin((((5f * _e608) - (0.8f * _e610)) + (2f * _e613)))));
                let _e619 = (*ray_5);
                let _e622 = flatLength;
                let _e625 = (*time_1);
                let _e627 = seed;
                let _e631 = p_11[1u];
                let _e633 = (*time_1);
                let _e636 = seed;
                param_85 = (((_e619.xz * 2.6f) / vec2(_e622)) + vec2<f32>(((0.35f * _e625) + (3f * _e627)), (((0.22f * _e631) + (1.1f * _e633)) + _e636)));
                let _e640 = noise2_u0028_vf2_u003b((&param_85));
                let _e643 = painted;
                group = mix(1f, (2.4f * smoothstep(0.38f, 0.72f, _e640)), _e643);
                let _e645 = cell_1;
                param_86 = _e645;
                let _e646 = hash21_u0028_vf2_u003b((&param_86));
                let _e647 = rain;
                let _e648 = group;
                let _e650 = curtain;
                let _e653 = off;
                let _e656 = deep;
                if (_e646 < ((_e647 * _e648) * mix(1f, mix(0.55f, (0.5f + (0.8f * _e650)), smoothstep(0f, 0.6f, _e653)), _e656))) {
                    let _e660 = radius;
                    let _e663 = heavy;
                    let _e667 = radius;
                    let _e670 = deep;
                    let _e672 = painted;
                    let _e673 = cell_1;
                    param_87 = (_e673 + vec2(17.3f));
                    let _e676 = hash21_u0028_vf2_u003b((&param_87));
                    real = (mix(((0.0015f + (0.0005f * _e660)) * (1f + (0.5f * _e663))), (0.0017f + (0.0006f * _e667)), _e670) * (1f + (_e672 * (1.6f + (3.4f * _e676)))));
                    let _e682 = real;
                    let _e683 = (*pixelAngle);
                    let _e684 = t_1;
                    let _e687 = width;
                    drawn = min(max(_e682, (_e683 * _e684)), (0.2f * _e687));
                    let _e690 = x_1;
                    let _e693 = cell_1;
                    param_88 = (_e693 + vec2(3.1f));
                    let _e696 = hash21_u0028_vf2_u003b((&param_88));
                    let _e700 = width;
                    let _e702 = drawn;
                    across_2 = ((abs(((fract(_e690) - 0.2f) - (0.6f * _e696))) * _e700) / _e702);
                    let _e704 = streak;
                    let _e705 = cell_1;
                    param_89 = (_e705 + vec2(5.9f));
                    let _e708 = hash21_u0028_vf2_u003b((&param_89));
                    let _e711 = deep;
                    long = (_e704 * mix(1f, (0.6f + (0.8f * _e708)), _e711));
                    let _e714 = y_1;
                    let _e716 = cell_1;
                    param_90 = (_e716 + vec2(7.7f));
                    let _e719 = hash21_u0028_vf2_u003b((&param_90));
                    let _e720 = long;
                    let _e721 = height_1;
                    let _e726 = height_1;
                    let _e728 = long;
                    along = (((fract(_e714) - (_e719 * (1f - (_e720 / _e721)))) * _e726) / _e728);
                    let _e730 = across_2;
                    let _e733 = along;
                    let _e735 = along;
                    let _e740 = real;
                    let _e741 = drawn;
                    a_5 = ((max((1f - _e730), 0f) * clamp(((5f * _e733) * (1f - _e735)), 0f, 1f)) * min((_e740 / _e741), 1f));
                    let _e745 = off;
                    let _e748 = deep;
                    let _e751 = cell_1;
                    param_91 = (_e751 + vec2(11.9f));
                    let _e754 = hash21_u0028_vf2_u003b((&param_91));
                    let _e757 = radius;
                    let _e759 = (*dist);
                    let _e760 = t_1;
                    let _e764 = turn;
                    let _e770 = a_5;
                    a_5 = (_e770 * ((((0.3f * mix(1f, mix(2.4f, 0.85f, sqrt(_e745)), _e748)) * (0.5f + _e754)) * smoothstep(0f, (0.1f * _e757), (_e759 - _e760))) * smoothstep(0.1f, 0.4f, abs((1f - (_e764 / 9f))))));
                    let _e772 = a_5;
                    let _e773 = (_e772 > 0f);
                    phi_4037_ = _e773;
                    if _e773 {
                        let _e774 = p_11;
                        param_92 = _e774;
                        param_93 = 0i;
                        let _e775 = airCover_u0028_vf3_u003b_i1_u003b((&param_92), (&param_93));
                        phi_4037_ = (_e775 <= 0.5f);
                    }
                    let _e778 = phi_4037_;
                    if _e778 {
                        let _e779 = a_5;
                        let _e780 = seen_1;
                        let _e782 = p_11;
                        param_94 = _e782;
                        let _e783 = t_1;
                        param_95 = _e783;
                        let _e784 = (*ray_5);
                        param_96 = _e784;
                        let _e785 = (*l_2);
                        param_97 = _e785;
                        let _e786 = (*time_1);
                        param_98 = _e786;
                        let _e787 = (*tile_2);
                        param_99 = _e787;
                        let _e788 = (*clouds_1);
                        param_100 = _e788;
                        param_101 = 0.6f;
                        let _e789 = dropLight_u0028_vf3_u003b_f1_u003b_vf3_u003b_vf3_u003b_f1_u003b_vi2_u003b_b1_u003b_f1_u003b((&param_94), (&param_95), (&param_96), (&param_97), (&param_98), (&param_99), (&param_100), (&param_101));
                        let _e791 = (*glow_1);
                        (*glow_1) = (_e791 + (_e789 * (_e779 * _e780)));
                    }
                }
            }
            let _e793 = snow;
            let _e794 = (_e793 > 0f);
            phi_4071_ = _e794;
            if _e794 {
                let _e795 = layer_4;
                let _e796 = varied;
                phi_4071_ = (_e795 < select(4i, 6i, (_e796 > 0f)));
            }
            let _e801 = phi_4071_;
            if _e801 {
                fall = 1.4f;
                let _e802 = u_1;
                let _e803 = lean;
                let _e804 = fall;
                x_2 = (_e802 + (_e803 / _e804));
                let _e808 = p_11[1u];
                let _e809 = fall;
                let _e810 = (*time_1);
                y_2 = (_e808 + (_e809 * _e810));
                let _e813 = varied;
                let _e814 = y_2;
                let _e816 = (*time_1);
                let _e819 = seed;
                let _e823 = u_1;
                let _e825 = (*time_1);
                let _e828 = seed;
                let _e835 = x_2;
                x_2 = (_e835 + (_e813 * ((0.32f * sin((((0.9f * _e814) - (0.5f * _e816)) + _e819))) + (0.18f * sin((((1.7f * _e823) + (0.8f * _e825)) + (2f * _e828)))))));
                let _e837 = painted;
                let _e839 = radius;
                grid_1 = (0.35f * (1f + ((0.055f * _e837) * _e839)));
                let _e843 = layer_4;
                near = select(0f, 1f, (_e843 < 2i));
                let _e846 = x_2;
                let _e847 = y_2;
                let _e849 = grid_1;
                let _e853 = seed;
                cell_2 = ((floor((vec2<f32>(_e846, _e847) / vec2(_e849))) + vec2(_e853)) + vec2(41f));
                let _e858 = cell_2;
                param_102 = _e858;
                let _e859 = hash21_u0028_vf2_u003b((&param_102));
                let _e860 = snow;
                let _e861 = near;
                if (_e861 > 0f) {
                    local_20 = 0.3f;
                } else {
                    let _e863 = x_2;
                    let _e864 = y_2;
                    let _e866 = radius;
                    let _e871 = seed;
                    param_103 = ((vec2<f32>(_e863, _e864) / vec2((0.7f + (0.28f * _e866)))) + vec2(_e871));
                    let _e874 = noise2_u0028_vf2_u003b((&param_103));
                    local_20 = (2.6f * smoothstep(0.34f, 0.66f, _e874));
                }
                let _e877 = local_20;
                let _e878 = painted;
                if (_e859 < (_e860 * mix(1f, _e877, _e878))) {
                    let _e882 = x_2;
                    let _e883 = y_2;
                    let _e885 = grid_1;
                    let _e891 = cell_2;
                    param_104 = (_e891 + vec2(1.3f));
                    let _e894 = hash21_u0028_vf2_u003b((&param_104));
                    let _e895 = cell_2;
                    param_105 = (_e895 + vec2(9.1f));
                    let _e898 = hash21_u0028_vf2_u003b((&param_105));
                    let _e902 = grid_1;
                    center = (((floor((vec2<f32>(_e882, _e883) / vec2(_e885))) + vec2(0.2f)) + (vec2<f32>(_e894, _e898) * 0.6f)) * _e902);
                    let _e904 = (*time_1);
                    let _e906 = cell_2;
                    param_106 = (_e906 + vec2(4.4f));
                    let _e909 = hash21_u0028_vf2_u003b((&param_106));
                    let _e915 = center[0u];
                    center[0u] = (_e915 + (0.06f * sin(((_e904 * 1.7f) + (6.28f * _e909)))));
                    let _e918 = cell_2;
                    param_107 = (_e918 + vec2(6.2f));
                    let _e921 = hash21_u0028_vf2_u003b((&param_107));
                    other = _e921;
                    let _e922 = radius;
                    let _e925 = other;
                    let _e927 = other;
                    let _e930 = near;
                    let _e933 = varied;
                    let _e936 = varied;
                    let _e938 = (*pixelAngle);
                    let _e940 = t_1;
                    size_3 = max(((0.012f + (0.004f * _e922)) * mix(1f, ((0.3f + ((1.1f * _e925) * _e927)) + (0.35f * _e930)), _e933)), (((0.7f * _e936) * _e938) * _e940));
                    let _e943 = size_3;
                    let _e944 = grid_1;
                    let _e945 = near;
                    if (_e945 > 0f) {
                        local_21 = 0.085f;
                    } else {
                        let _e947 = other;
                        if (_e947 < 0.5f) {
                            local_22 = 0.05f;
                        } else {
                            let _e949 = other;
                            local_22 = select(0.15f, 0.09f, (_e949 < 0.86f));
                        }
                        let _e952 = local_22;
                        local_21 = _e952;
                    }
                    let _e953 = local_21;
                    let _e955 = (*pixelAngle);
                    let _e956 = t_1;
                    let _e959 = painted;
                    size_3 = mix(_e943, max((_e944 * _e953), (_e955 * _e956)), _e959);
                    let _e961 = x_2;
                    let _e962 = y_2;
                    let _e964 = center;
                    aside = (vec2<f32>(_e961, _e962) - _e964);
                    let _e966 = cell_2;
                    param_108 = (_e966 + vec2(3.7f));
                    let _e969 = hash21_u0028_vf2_u003b((&param_108));
                    let _e971 = (*time_1);
                    let _e972 = cell_2;
                    param_109 = (_e972 + vec2(8.8f));
                    let _e975 = hash21_u0028_vf2_u003b((&param_109));
                    turned = ((6.28f * _e969) + (_e971 * (_e975 - 0.5f)));
                    let _e979 = turned;
                    let _e982 = aside[0u];
                    let _e984 = turned;
                    let _e987 = aside[1u];
                    let _e990 = turned;
                    let _e993 = aside[1u];
                    let _e995 = turned;
                    let _e998 = aside[0u];
                    dab = (vec2<f32>(((cos(_e979) * _e982) + (sin(_e984) * _e987)), ((cos(_e990) * _e993) - (sin(_e995) * _e998))) * vec2<f32>(0.72f, 1.35f));
                    let _e1003 = aside;
                    let _e1004 = dab;
                    let _e1005 = painted;
                    let _e1009 = size_3;
                    r = (length(mix(_e1003, _e1004, vec2(_e1005))) / _e1009);
                    let _e1011 = near;
                    let _e1014 = varied;
                    let _e1016 = painted;
                    let _e1018 = r;
                    let _e1021 = near;
                    let _e1024 = varied;
                    let _e1026 = painted;
                    let _e1029 = turn;
                    let _e1030 = fall;
                    a_6 = (((1f - smoothstep(mix(mix(0.5f, (0.35f - (0.35f * _e1011)), _e1014), 0.8f, _e1016), 1f, _e1018)) * mix(mix(0.85f, (0.8f - (0.4f * _e1021)), _e1024), 0.9f, _e1026)) * smoothstep(0.1f, 0.4f, abs((1f - (_e1029 / _e1030)))));
                    let _e1036 = a_6;
                    let _e1037 = (_e1036 > 0f);
                    phi_4376_ = _e1037;
                    if _e1037 {
                        let _e1038 = p_11;
                        param_110 = _e1038;
                        param_111 = 1i;
                        let _e1039 = airCover_u0028_vf3_u003b_i1_u003b((&param_110), (&param_111));
                        phi_4376_ = (_e1039 <= 0.5f);
                    }
                    let _e1042 = phi_4376_;
                    if _e1042 {
                        let _e1043 = a_6;
                        let _e1044 = covered_1;
                        let _e1048 = p_11;
                        param_112 = _e1048;
                        let _e1049 = t_1;
                        param_113 = _e1049;
                        let _e1050 = (*ray_5);
                        param_114 = _e1050;
                        let _e1051 = (*l_2);
                        param_115 = _e1051;
                        let _e1052 = (*time_1);
                        param_116 = _e1052;
                        let _e1053 = (*tile_2);
                        param_117 = _e1053;
                        let _e1054 = (*clouds_1);
                        param_118 = _e1054;
                        param_119 = 1f;
                        let _e1055 = dropLight_u0028_vf3_u003b_f1_u003b_vf3_u003b_vf3_u003b_f1_u003b_vi2_u003b_b1_u003b_f1_u003b((&param_112), (&param_113), (&param_114), (&param_115), (&param_116), (&param_117), (&param_118), (&param_119));
                        let _e1057 = sum_1;
                        sum_1 = (_e1057 + (_e1055 * ((_e1043 * (1f - _e1044)) * 0.9f)));
                        let _e1059 = a_6;
                        let _e1060 = covered_1;
                        let _e1063 = covered_1;
                        covered_1 = (_e1063 + (_e1059 * (1f - _e1060)));
                    }
                }
            }
            continue;
        } else {
            break;
        }
        continuing {
            let _e1065 = layer_4;
            layer_4 = (_e1065 + 1i);
        }
    }
    let _e1067 = sum_1;
    let _e1068 = covered_1;
    return vec4<f32>(_e1067.x, _e1067.y, _e1067.z, _e1068);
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

    let _e310 = (*p_12)[1u];
    let _e314 = unnamed_1.fogData[6i][0u];
    let _e319 = unnamed_1.fogData[6i][1u];
    h_2 = ((_e310 - _e314) / _e319);
    let _e321 = h_2;
    let _e323 = h_2;
    if ((_e321 <= 0f) || (_e323 >= 1f)) {
        return vec2<f32>(0f, 0f);
    }
    let _e327 = (*p_12)[0u];
    let _e331 = unnamed_1.fogData[7i][0u];
    let _e334 = (*p_12)[1u];
    let _e338 = unnamed_1.fogData[6i][0u];
    let _e341 = (*p_12)[2u];
    let _e345 = unnamed_1.fogData[7i][1u];
    let _e351 = unnamed_1.fogData[7i][2u];
    q_5 = (vec3<f32>((_e327 - _e331), (_e334 - _e338), (_e341 - _e345)) / vec3(_e351));
    let _e354 = q_5;
    let _e356 = (_e354.xz * 0.23f);
    let _e360 = textureSampleLevel(cloudNoiseTexture, cloudNoiseSampler, vec3<f32>(_e356.x, _e356.y, 0.13f), 0f);
    let _e363 = q_5;
    let _e366 = ((mat2x2<f32>(vec2<f32>(0.8f, 0.6f), vec2<f32>(-0.6f, 0.8f)) * _e363.xz) * 0.57f);
    let _e370 = textureSampleLevel(cloudNoiseTexture, cloudNoiseSampler, vec3<f32>(_e366.x, _e366.y, 0.71f), 0f);
    field = ((0.62f * _e360.w) + (0.38f * _e370.w));
    let _e374 = field;
    let _e378 = unnamed_1.fogData[50i][0u];
    let _e383 = unnamed_1.fogData[50i][1u];
    place = clamp(((_e374 - _e378) * _e383), 0f, 1f);
    let _e386 = place;
    if (_e386 <= 0f) {
        return vec2<f32>(0f, 0f);
    }
    let _e388 = place;
    let _e392 = unnamed_1.fogData[49i][0u];
    top = (0.25f + (_e388 * mix(0.25f, 0.75f, _e392)));
    let _e396 = h_2;
    let _e397 = top;
    y_3 = (_e396 / _e397);
    let _e399 = y_3;
    if (_e399 >= 1f) {
        return vec2<f32>(0f, 0f);
    }
    let _e404 = unnamed_1.fogData[49i][0u];
    let _e406 = h_2;
    spread = (smoothstep(0.55f, 1f, _e404) * smoothstep(0.6f, 0.85f, _e406));
    let _e409 = h_2;
    let _e413 = unnamed_1.fogData[49i][0u];
    let _e418 = unnamed_1.fogData[49i][0u];
    let _e420 = q_5;
    let _e422 = (_e420.xz * 0.9f);
    let _e426 = textureSampleLevel(cloudNoiseTexture, cloudNoiseSampler, vec3<f32>(_e422.x, _e422.y, 0.37f), 0f);
    fold = (_e409 - (((0.1f * _e413) * _e418) * _e426.x));
    let _e430 = place;
    let _e432 = spread;
    let _e433 = place;
    let _e436 = y_3;
    let _e437 = y_3;
    let _e444 = unnamed_1.fogData[49i][0u];
    let _e449 = unnamed_1.fogData[49i][0u];
    let _e452 = fold;
    body = ((mix(sqrt(_e430), 1f, (_e432 * _e433)) * (1f - (_e436 * _e437))) * smoothstep(0f, (0.05f + ((0.12f * _e444) * _e449)), _e452));
    let _e455 = body;
    if (_e455 <= 0.05f) {
        return vec2<f32>(0f, 0f);
    }
    let _e460 = unnamed_1.fogData[49i][1u];
    let _e463 = q_5[1u];
    q_5[1u] = (_e463 - (0.1f * _e460));
    let _e466 = body;
    let _e467 = q_5;
    let _e469 = textureSampleLevel(cloudNoiseTexture, cloudNoiseSampler, (_e467 * 0.62f), 0f);
    left = (_e466 - (0.7f * (1f - _e469.x)));
    let _e474 = left;
    if (_e474 <= 0f) {
        return vec2<f32>(0f, 0f);
    }
    let _e476 = (*detail);
    if (_e476 > 0i) {
        let _e478 = (*detail);
        if (_e478 > 1i) {
            let _e480 = q_5;
            let _e482 = textureSampleLevel(cloudNoiseTexture, cloudNoiseSampler, (_e480 * vec3<f32>(2.3f, 2.7f, 2.3f)), 0f);
            local_23 = (1f - _e482.y);
        } else {
            local_23 = 0.45f;
        }
        let _e485 = local_23;
        let _e487 = left;
        left = (_e487 - (0.3f * _e485));
    }
    let _e492 = unnamed_1.fogData[6i][3u];
    let _e493 = left;
    let _e500 = unnamed_1.fogData[49i][0u];
    let _e503 = h_2;
    density = ((_e492 * clamp((7f * _e493), 0f, 1f)) * mix((0.6f - (0.35f * _e500)), 1f, smoothstep(0f, 0.3f, _e503)));
    let _e507 = density;
    let _e512 = unnamed_1.fogData[6i][3u];
    let _e516 = unnamed_1.fogData[6i][1u];
    let _e518 = top;
    let _e519 = h_2;
    let _e522 = place;
    return vec2<f32>(max(_e507, 0f), (((_e512 * _e516) * (_e518 - _e519)) * _e522));
}

fn cloudPhase_u0028_f1_u003b_f1_u003b(g_3: ptr<function, f32>, c_5: ptr<function, f32>) -> f32 {
    var d_2: f32;

    let _e298 = (*g_3);
    let _e299 = (*g_3);
    let _e302 = (*g_3);
    let _e304 = (*c_5);
    d_2 = ((1f + (_e298 * _e299)) - ((2f * _e302) * _e304));
    let _e307 = (*g_3);
    let _e308 = (*g_3);
    let _e311 = d_2;
    let _e313 = d_2;
    return ((1f - (_e307 * _e308)) / ((12.566371f * _e311) * sqrt(_e313)));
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

    let _e348 = unnamed_1.fogData[1i];
    let _e352 = unnamed_1.fogData[1i];
    if (dot(_e348.xyz, _e352.xyz) > 0.000000000001f) {
        let _e358 = unnamed_1.fogData[1i];
        local_24 = normalize(_e358.xyz);
    } else {
        local_24 = vec3<f32>(0f, 0f, 0f);
    }
    let _e361 = local_24;
    l_3 = _e361;
    let _e365 = unnamed_1.fogData[4i][2u];
    steps = floor((24f + (2f * _e365)));
    let _e369 = (*ray_6);
    let _e370 = l_3;
    facing = dot(_e369, _e370);
    let _e373 = l_3[1u];
    if (_e373 > 0f) {
        let _e378 = unnamed_1.fogData[4i][0u];
        let _e382 = unnamed_1.fogData[48i];
        let _e386 = l_3[1u];
        local_25 = ((_e382.xyz * (3.1415927f * _e378)) * smoothstep(0f, 0.02f, _e386));
    } else {
        local_25 = vec3<f32>(0f, 0f, 0f);
    }
    let _e389 = local_25;
    sun_1 = _e389;
    let _e391 = (*span)[1u];
    let _e393 = (*span)[0u];
    reach = (_e391 - _e393);
    let _e396 = (*span)[1u];
    let _e398 = (*span)[0u];
    let _e400 = (*span)[1u];
    ratio_1 = clamp((_e396 / max(_e398, (0.02f * _e400))), 1.01f, 50f);
    let _e406 = (*span)[0u];
    let _e407 = reach;
    let _e408 = ratio_1;
    behind = (_e406 - (_e407 / (_e408 - 1f)));
    let _e412 = ratio_1;
    let _e413 = steps;
    grow = (pow(_e412, (1f / _e413)) - 1f);
    let _e418 = (*span)[0u];
    let _e419 = (*offset_1);
    let _e421 = (*span)[0u];
    let _e422 = behind;
    let _e425 = grow;
    t_2 = (_e418 + ((_e419 * (_e421 - _e422)) * _e425));
    inside_3 = 0i;
    light_1 = vec3<f32>(0f, 0f, 0f);
    clear = 1f;
    far = 0f;
    param_120 = 0.78f;
    let _e428 = facing;
    param_121 = _e428;
    let _e429 = cloudPhase_u0028_f1_u003b_f1_u003b((&param_120), (&param_121));
    param_122 = -0.25f;
    let _e431 = facing;
    param_123 = _e431;
    let _e432 = cloudPhase_u0028_f1_u003b_f1_u003b((&param_122), (&param_123));
    param_124 = 0.4f;
    let _e435 = facing;
    param_125 = _e435;
    let _e436 = cloudPhase_u0028_f1_u003b_f1_u003b((&param_124), (&param_125));
    param_126 = -0.12f;
    let _e438 = facing;
    param_127 = _e438;
    let _e439 = cloudPhase_u0028_f1_u003b_f1_u003b((&param_126), (&param_127));
    round_ = vec3<f32>(((0.68f * _e429) + (0.32f * _e432)), ((0.68f * _e436) + (0.32f * _e439)), 0.07957747f);
    k_2 = 0i;
    loop {
        let _e443 = k_2;
        if (_e443 < 640i) {
            let _e445 = t_2;
            let _e447 = (*span)[1u];
            let _e449 = clear;
            if ((_e445 >= _e447) || (_e449 < 0.01f)) {
                break;
            }
            let _e452 = t_2;
            let _e453 = behind;
            let _e455 = grow;
            dt = ((_e452 - _e453) * _e455);
            let _e457 = (*eye_1);
            let _e458 = (*ray_6);
            let _e459 = t_2;
            p_13 = (_e457 + (_e458 * _e459));
            let _e462 = inside_3;
            if (_e462 == 0i) {
                let _e464 = p_13;
                param_128 = _e464;
                param_129 = 0i;
                let _e465 = cloudDensity_u0028_vf3_u003b_i1_u003b((&param_128), (&param_129));
                if (_e465.x <= 0f) {
                    let _e468 = dt;
                    let _e469 = t_2;
                    t_2 = (_e469 + _e468);
                } else {
                    inside_3 = 8i;
                    let _e471 = t_2;
                    let _e472 = dt;
                    let _e476 = (*span)[0u];
                    let _e477 = (*offset_1);
                    let _e479 = dt;
                    t_2 = max((_e471 - (0.75f * _e472)), (_e476 + ((_e477 * 0.25f) * _e479)));
                }
                continue;
            }
            let _e483 = dt;
            let _e486 = (*span)[1u];
            let _e487 = t_2;
            dt = min((0.25f * _e483), (_e486 - _e487));
            let _e490 = t_2;
            let _e491 = behind;
            let _e494 = grow;
            let _e496 = t_2;
            t_2 = (_e496 + ((0.25f * (_e490 - _e491)) * _e494));
            let _e498 = p_13;
            param_130 = _e498;
            param_131 = 2i;
            let _e499 = cloudDensity_u0028_vf3_u003b_i1_u003b((&param_130), (&param_131));
            here = _e499;
            let _e501 = here[0u];
            density_1 = _e501;
            let _e502 = density_1;
            if (_e502 > 0f) {
                local_26 = 8i;
            } else {
                let _e504 = inside_3;
                local_26 = (_e504 - 1i);
            }
            let _e506 = local_26;
            inside_3 = _e506;
            let _e507 = density_1;
            if (_e507 <= 0f) {
                continue;
            }
            depth_2 = 0f;
            at_7 = 0f;
            let _e512 = unnamed_1.fogData[6i][1u];
            stride = (0.035f * _e512);
            let _e515 = sun_1[0u];
            let _e517 = sun_1[1u];
            let _e520 = sun_1[2u];
            if (((_e515 + _e517) + _e520) > 0f) {
                n_3 = 0i;
                loop {
                    let _e523 = n_3;
                    if (_e523 < 6i) {
                        let _e525 = p_13;
                        let _e526 = l_3;
                        let _e527 = at_7;
                        let _e528 = stride;
                        let _e533 = n_3;
                        param_132 = (_e525 + (_e526 * (_e527 + (0.5f * _e528))));
                        param_133 = select(1i, 2i, (_e533 < 2i));
                        let _e536 = cloudDensity_u0028_vf3_u003b_i1_u003b((&param_132), (&param_133));
                        let _e538 = stride;
                        let _e540 = depth_2;
                        depth_2 = (_e540 + (_e536.x * _e538));
                        let _e542 = stride;
                        let _e543 = at_7;
                        at_7 = (_e543 + _e542);
                        let _e545 = stride;
                        stride = (_e545 * 1.75f);
                        continue;
                    } else {
                        break;
                    }
                    continuing {
                        let _e547 = n_3;
                        n_3 = (_e547 + 1i);
                    }
                }
            }
            let _e549 = depth_2;
            beam = (exp((vec3<f32>(1f, 0.3f, 0.08f) * -(_e549))) * vec3<f32>(0.8f, 0.75f, 0.55f));
            let _e554 = sun_1;
            let _e555 = beam;
            let _e556 = round_;
            lit_2 = (_e554 * dot(_e555, _e556));
            let _e561 = unnamed_1.fogData[5i];
            let _e565 = unnamed_1.fogData[52i];
            let _e569 = here[1u];
            let _e575 = lit_2;
            lit_2 = (_e575 + ((_e561.xyz + _e565.xyz) * (0.3f + (1.2f / (1f + (0.11f * _e569))))));
            let _e577 = density_1;
            let _e579 = dt;
            pass_ = exp((-(_e577) * _e579));
            let _e582 = clear;
            let _e583 = pass_;
            share_2 = (_e582 * (1f - _e583));
            let _e586 = share_2;
            let _e587 = lit_2;
            let _e589 = light_1;
            light_1 = (_e589 + (_e587 * _e586));
            let _e591 = share_2;
            let _e592 = p_13;
            let _e593 = (*eye_1);
            let _e596 = far;
            far = (_e596 + (_e591 * distance(_e592, _e593)));
            let _e598 = pass_;
            let _e599 = clear;
            clear = (_e599 * _e598);
            continue;
        } else {
            break;
        }
        continuing {
            let _e601 = k_2;
            k_2 = (_e601 + 1i);
        }
    }
    let _e603 = clear;
    cover_1 = (1f - _e603);
    let _e605 = cover_1;
    if (_e605 < 0.0001f) {
        return vec4<f32>(0f, 0f, 0f, 1f);
    }
    let _e607 = far;
    let _e608 = cover_1;
    let _e613 = unnamed_1.fogData[49i][2u];
    away = ((_e607 / _e608) / _e613);
    let _e615 = away;
    let _e617 = away;
    let _e620 = away;
    seen_2 = (exp(((-6f * _e615) * _e617)) * (1f - smoothstep(0.75f, 1f, _e620)));
    let _e624 = light_1;
    let _e625 = seen_2;
    let _e626 = (_e624 * _e625);
    let _e627 = cover_1;
    let _e628 = seen_2;
    return vec4<f32>(_e626.x, _e626.y, _e626.z, (1f - (_e627 * _e628)));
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

    let _e308 = textureDimensions(cloudImageTexture, 0i);
    size_4 = vec2<f32>(vec2<i32>(_e308));
    let _e311 = (*uv_5);
    let _e312 = size_4;
    at_8 = ((_e311 * _e312) - vec2(0.5f));
    let _e316 = at_8;
    f_5 = fract(_e316);
    let _e318 = f_5;
    let _e319 = at_8;
    at_8 = (_e319 - _e318);
    let _e321 = f_5;
    g_4 = (vec2(1f) - _e321);
    let _e324 = g_4;
    let _e325 = g_4;
    let _e327 = g_4;
    a_7 = (((_e324 * _e325) * _e327) / vec2(6f));
    let _e331 = f_5;
    let _e333 = f_5;
    let _e335 = f_5;
    b_2 = (vec2(0.6666667f) - (((_e331 * 0.5f) * _e333) * (vec2(2f) - _e335)));
    let _e341 = f_5;
    let _e342 = f_5;
    let _e344 = f_5;
    d_3 = (((_e341 * _e342) * _e344) / vec2(6f));
    let _e348 = a_7;
    let _e351 = b_2;
    let _e353 = d_3;
    c_6 = (((vec2(1f) - _e348) - _e351) - _e353);
    let _e355 = a_7;
    let _e356 = b_2;
    low = (_e355 + _e356);
    let _e358 = c_6;
    let _e359 = d_3;
    high = (_e358 + _e359);
    let _e361 = at_8;
    let _e364 = b_2;
    let _e365 = low;
    let _e368 = size_4;
    first_3 = (((_e361 - vec2(0.5f)) + (_e364 / _e365)) / _e368);
    let _e370 = at_8;
    let _e373 = d_3;
    let _e374 = high;
    let _e377 = size_4;
    second = (((_e370 + vec2(1.5f)) + (_e373 / _e374)) / _e377);
    let _e380 = low[1u];
    let _e382 = low[0u];
    let _e383 = first_3;
    let _e384 = textureSampleLevel(cloudImageTexture, cloudImageSampler, _e383, 0f);
    let _e387 = high[0u];
    let _e389 = second[0u];
    let _e391 = first_3[1u];
    let _e393 = textureSampleLevel(cloudImageTexture, cloudImageSampler, vec2<f32>(_e389, _e391), 0f);
    let _e398 = high[1u];
    let _e400 = low[0u];
    let _e402 = first_3[0u];
    let _e404 = second[1u];
    let _e406 = textureSampleLevel(cloudImageTexture, cloudImageSampler, vec2<f32>(_e402, _e404), 0f);
    let _e409 = high[0u];
    let _e410 = second;
    let _e411 = textureSampleLevel(cloudImageTexture, cloudImageSampler, _e410, 0f);
    return ((((_e384 * _e382) + (_e393 * _e387)) * _e380) + (((_e406 * _e400) + (_e411 * _e409)) * _e398));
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
    var phi_8662_: bool;
    var phi_8808_: bool;

    let _e344 = (*ray_7)[1u];
    up_1 = asin(clamp(_e344, -1f, 1f));
    let _e348 = (*ray_7)[2u];
    let _e350 = (*ray_7)[0u];
    round_1 = atan2(_e348, _e350);
    best = -1f;
    let _e352 = (*uv_6);
    middle = _e352;
    tone = vec4<f32>(0f, 0f, 0f, 0f);
    pass_1 = 1i;
    loop {
        let _e353 = pass_1;
        let _e355 = best;
        if ((_e353 >= 0i) && (_e355 < 0f)) {
            let _e361 = unnamed_1.fogData[50i][2u];
            let _e362 = pass_1;
            high_1 = (_e361 * select(1f, 1.7f, (_e362 == 0i)));
            let _e366 = up_1;
            let _e367 = high_1;
            row = floor((_e366 / _e367));
            y_4 = -1i;
            loop {
                let _e370 = y_4;
                if (_e370 <= 1i) {
                    let _e372 = row;
                    let _e373 = y_4;
                    line = (_e372 + f32(_e373));
                    let _e376 = line;
                    let _e378 = high_1;
                    level = ((_e376 + 0.5f) * _e378);
                    let _e380 = level;
                    let _e384 = high_1;
                    count_3 = max(floor(((6.2831855f * max(cos(_e380), 0.02f)) / (1.9f * _e384))), 3f);
                    let _e389 = count_3;
                    step_ = (6.2831855f / _e389);
                    let _e391 = round_1;
                    let _e393 = step_;
                    column_1 = floor(((_e391 + 3.1415927f) / _e393));
                    x_3 = -1i;
                    loop {
                        let _e396 = x_3;
                        if (_e396 <= 1i) {
                            let _e398 = column_1;
                            let _e399 = x_3;
                            let _e401 = (_e398 + f32(_e399));
                            let _e402 = count_3;
                            which = (_e401 - (floor((_e401 / _e402)) * _e402));
                            let _e407 = which;
                            let _e408 = line;
                            let _e409 = pass_1;
                            cell_3 = vec2<f32>(_e407, (_e408 + (173f * f32(_e409))));
                            let _e414 = cell_3;
                            param_134 = (_e414 + vec2(3.7f));
                            let _e417 = hash21_u0028_vf2_u003b((&param_134));
                            a_8 = _e417;
                            let _e418 = cell_3;
                            param_135 = ((_e418 * 1.7f) + vec2(91.3f));
                            let _e422 = hash21_u0028_vf2_u003b((&param_135));
                            b_3 = _e422;
                            let _e423 = cell_3;
                            param_136 = (_e423 + vec2(517.1f));
                            let _e426 = hash21_u0028_vf2_u003b((&param_136));
                            order = _e426;
                            let _e427 = order;
                            let _e428 = best;
                            let _e429 = (_e427 <= _e428);
                            phi_8662_ = _e429;
                            if !(_e429) {
                                let _e431 = pass_1;
                                let _e433 = a_8;
                                phi_8662_ = ((_e431 == 1i) && (_e433 > 0.62f));
                            }
                            let _e437 = phi_8662_;
                            if _e437 {
                                continue;
                            }
                            let _e438 = which;
                            let _e440 = a_8;
                            let _e444 = step_;
                            az = ((((_e438 + 0.5f) + (0.5f * (_e440 - 0.5f))) * _e444) - 3.1415927f);
                            let _e447 = level;
                            let _e448 = b_3;
                            let _e451 = high_1;
                            el = (_e447 + ((0.6f * (_e448 - 0.5f)) * _e451));
                            let _e454 = el;
                            let _e456 = az;
                            let _e459 = el;
                            let _e461 = el;
                            let _e463 = az;
                            let _e467 = (*ray_7);
                            to = (vec3<f32>((cos(_e454) * cos(_e456)), sin(_e459), (cos(_e461) * sin(_e463))) - _e467);
                            let _e470 = (*ray_7)[2u];
                            let _e473 = (*ray_7)[0u];
                            side_4 = normalize((vec3<f32>(-(_e470), 0f, _e473) + vec3<f32>(0.00001f, 0f, 0f)));
                            let _e477 = to;
                            let _e478 = side_4;
                            let _e480 = to;
                            let _e481 = side_4;
                            let _e482 = (*ray_7);
                            d_4 = -(vec2<f32>(dot(_e477, _e478), dot(_e480, cross(_e481, _e482))));
                            let _e487 = cell_3;
                            param_137 = (_e487 + vec2(41f));
                            let _e490 = hash21_u0028_vf2_u003b((&param_137));
                            turn_1 = (2.2f * (_e490 - 0.5f));
                            let _e493 = turn_1;
                            cs = cos(_e493);
                            let _e495 = turn_1;
                            sn = sin(_e495);
                            let _e497 = cs;
                            let _e499 = d_4[0u];
                            let _e501 = sn;
                            let _e503 = d_4[1u];
                            let _e506 = cs;
                            let _e508 = d_4[1u];
                            let _e510 = sn;
                            let _e512 = d_4[0u];
                            let _e516 = high_1;
                            d_4 = (vec2<f32>(((_e497 * _e499) + (_e501 * _e503)), ((_e506 * _e508) - (_e510 * _e512))) / (vec2<f32>(1.75f, 0.8f) * _e516));
                            let _e519 = a_8;
                            let _e523 = d_4[0u];
                            let _e526 = d_4[0u];
                            let _e530 = d_4[1u];
                            d_4[1u] = (_e530 + ((((0.22f * (_e519 - 0.5f)) * _e523) * _e526) * 4f));
                            let _e534 = d_4[1u];
                            let _e536 = a_8;
                            let _e539 = b_3;
                            param_138 = vec2<f32>(((_e534 * 6f) + (_e536 * 40f)), (_e539 * 20f));
                            let _e542 = noise2_u0028_vf2_u003b((&param_138));
                            end = (1f - (0.32f * _e542));
                            let _e546 = d_4[1u];
                            let _e549 = d_4[0u];
                            let _e552 = d_4[0u];
                            let _e555 = (abs(_e546) > (1f - ((0.35f * _e549) * _e552)));
                            phi_8808_ = _e555;
                            if !(_e555) {
                                let _e558 = d_4[0u];
                                let _e560 = end;
                                phi_8808_ = (abs(_e558) > _e560);
                            }
                            let _e563 = phi_8808_;
                            if _e563 {
                                continue;
                            }
                            let _e564 = order;
                            best = _e564;
                            let _e565 = (*uv_6);
                            let _e566 = to;
                            let _e567 = (*right);
                            let _e569 = (*right);
                            let _e570 = (*right);
                            let _e573 = to;
                            let _e574 = (*down);
                            let _e576 = (*down);
                            let _e577 = (*down);
                            middle = (_e565 + vec2<f32>((dot(_e566, _e567) / dot(_e569, _e570)), (dot(_e573, _e574) / dot(_e576, _e577))));
                            let _e582 = a_8;
                            let _e583 = b_3;
                            let _e584 = d_4;
                            tone = vec4<f32>(_e582, _e583, _e584.x, _e584.y);
                            continue;
                        } else {
                            break;
                        }
                        continuing {
                            let _e588 = x_3;
                            x_3 = (_e588 + 1i);
                        }
                    }
                    continue;
                } else {
                    break;
                }
                continuing {
                    let _e590 = y_4;
                    y_4 = (_e590 + 1i);
                }
            }
            continue;
        } else {
            break;
        }
        continuing {
            let _e592 = pass_1;
            pass_1 = (_e592 - 1i);
        }
    }
    let _e594 = middle;
    param_139 = clamp(_e594, vec2<f32>(0f, 0f), vec2<f32>(1f, 1f));
    let _e596 = cloudPicture_u0028_vf2_u003b((&param_139));
    cloud = _e596;
    let _e598 = cloud[3u];
    if (_e598 < 0f) {
        let _e600 = (*uv_6);
        param_140 = _e600;
        let _e601 = cloudPicture_u0028_vf2_u003b((&param_140));
        return _e601;
    }
    let _e602 = best;
    if (_e602 < 0f) {
        let _e604 = cloud;
        return _e604;
    }
    let _e606 = tone[3u];
    let _e609 = tone[0u];
    let _e613 = tone[2u];
    let _e616 = tone[1u];
    param_141 = vec2<f32>(((_e606 * 7f) + (_e609 * 50f)), ((_e613 * 1.4f) + (_e616 * 9f)));
    let _e620 = noise2_u0028_vf2_u003b((&param_141));
    hair = (_e620 - 0.5f);
    let _e623 = cloud[3u];
    cover_2 = (1f - _e623);
    let _e625 = cover_2;
    if (_e625 < 0.001f) {
        return vec4<f32>(0f, 0f, 0f, 1f);
    }
    let _e627 = cover_2;
    covers = smoothstep(0.22f, 0.72f, _e627);
    let _e629 = cloud;
    let _e631 = covers;
    let _e633 = cover_2;
    let _e635 = ((_e629.xyz * _e631) / vec3(_e633));
    let _e636 = covers;
    cloud = vec4<f32>(_e635.x, _e635.y, _e635.z, (1f - _e636));
    weigh = vec3<f32>(0.2126f, 0.7152f, 0.0722f);
    let _e645 = unnamed_1.fogData[4i][0u];
    let _e649 = unnamed_1.fogData[48i];
    let _e654 = unnamed_1.fogData[5i];
    let _e658 = weigh;
    full = dot(((_e649.xyz * (0.55f * _e645)) + (_e654.xyz * 1.2f)), _e658);
    let _e660 = cloud;
    let _e662 = weigh;
    let _e664 = covers;
    let _e665 = full;
    shade = (1f - smoothstep(0.25f, 0.85f, (dot(_e660.xyz, _e662) / max((_e664 * _e665), 0.000001f))));
    let _e671 = shade;
    let _e674 = cloud;
    let _e676 = (_e674.xyz * mix(vec3<f32>(1.04f, 1.01f, 0.97f), vec3<f32>(0.62f, 0.73f, 1f), vec3(_e671)));
    cloud[0u] = _e676.x;
    cloud[1u] = _e676.y;
    cloud[2u] = _e676.z;
    let _e684 = tone[0u];
    let _e688 = hair;
    let _e692 = tone[1u];
    let _e696 = cloud;
    let _e698 = (_e696.xyz * (mix(vec3<f32>(1.05f, 1f, 0.94f), vec3<f32>(0.95f, 1f, 1.06f), vec3(_e692)) * ((1f + (0.16f * (_e684 - 0.5f))) + (0.12f * _e688))));
    cloud[0u] = _e698.x;
    cloud[1u] = _e698.y;
    cloud[2u] = _e698.z;
    let _e705 = cloud;
    return _e705;
}

fn cloudSpan_u0028_vf3_u003b_vf3_u003b(eye_2: ptr<function, vec3<f32>>, ray_8: ptr<function, vec3<f32>>) -> vec2<f32> {
    var low_1: f32;
    var high_2: f32;
    var local_27: vec2<f32>;
    var a_9: f32;
    var b_4: f32;

    let _e305 = unnamed_1.fogData[6i][0u];
    let _e307 = (*eye_2)[1u];
    low_1 = (_e305 - _e307);
    let _e309 = low_1;
    let _e313 = unnamed_1.fogData[6i][1u];
    high_2 = (_e309 + _e313);
    let _e316 = (*ray_8)[1u];
    if (abs(_e316) < 0.00001f) {
        let _e319 = low_1;
        let _e321 = high_2;
        if ((_e319 < 0f) && (_e321 > 0f)) {
            let _e327 = unnamed_1.fogData[49i][2u];
            local_27 = vec2<f32>(0f, _e327);
        } else {
            local_27 = vec2<f32>(0f, 0f);
        }
        let _e329 = local_27;
        return _e329;
    }
    let _e330 = low_1;
    let _e332 = (*ray_8)[1u];
    a_9 = (_e330 / _e332);
    let _e334 = high_2;
    let _e336 = (*ray_8)[1u];
    b_4 = (_e334 / _e336);
    let _e338 = a_9;
    let _e339 = b_4;
    let _e342 = a_9;
    let _e343 = b_4;
    let _e348 = unnamed_1.fogData[49i][2u];
    return vec2<f32>(max(min(_e338, _e339), 0f), min(max(_e342, _e343), _e348));
}

fn turn_u0028_vf4_u003b_vf3_u003b(q_6: ptr<function, vec4<f32>>, v_1: ptr<function, vec3<f32>>) -> vec3<f32> {
    let _e297 = (*v_1);
    let _e298 = (*q_6);
    let _e300 = (*q_6);
    let _e302 = (*v_1);
    let _e305 = (*q_6)[3u];
    let _e306 = (*v_1);
    return (_e297 + (cross(_e298.xyz, (cross(_e300.xyz, _e302) + (_e306 * _e305))) * 2f));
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

    let _e312 = (*v_2);
    let _e318 = unnamed_1.fogData[((8i + (5i * _e312)) + 0i)];
    sphere = _e318;
    let _e319 = (*v_2);
    let _e325 = unnamed_1.fogData[((8i + (5i * _e319)) + 2i)];
    motion = _e325;
    let _e326 = (*v_2);
    let _e332 = unnamed_1.fogData[((8i + (5i * _e326)) + 4i)];
    box = _e332;
    let _e333 = (*p_14);
    let _e334 = sphere;
    local_28 = (_e333 - _e334.xyz);
    let _e337 = local_28;
    let _e338 = local_28;
    let _e341 = sphere[3u];
    let _e343 = sphere[3u];
    r2_1 = (dot(_e337, _e338) / (_e341 * _e343));
    let _e346 = (*v_2);
    let _e353 = unnamed_1.fogData[((8i + (5i * _e346)) + 1i)][3u];
    density_2 = _e353;
    let _e354 = r2_1;
    let _e356 = density_2;
    if ((_e354 >= 1f) || (_e356 <= 0f)) {
        return 0f;
    }
    let _e360 = box[0u];
    if (_e360 > 0f) {
        let _e362 = box;
        let _e364 = (*v_2);
        let _e370 = unnamed_1.fogData[((8i + (5i * _e364)) + 3i)];
        param_142 = _e370;
        let _e371 = local_28;
        param_143 = _e371;
        let _e372 = turn_u0028_vf4_u003b_vf3_u003b((&param_142), (&param_143));
        inside_4 = (_e362.xyz - abs(_e372));
        let _e375 = inside_4;
        if any((_e375 <= vec3<f32>(0f, 0f, 0f))) {
            return 0f;
        }
        let _e378 = box;
        let _e381 = box[3u];
        let _e386 = inside_4;
        edge_2 = smoothstep(vec3<f32>(0f, 0f, 0f), max(min(_e378.xyz, vec3(_e381)), vec3(0.000001f)), _e386);
        let _e389 = edge_2[0u];
        let _e391 = edge_2[1u];
        let _e394 = edge_2[2u];
        let _e396 = density_2;
        density_2 = (_e396 * ((_e389 * _e391) * _e394));
    } else {
        let _e398 = r2_1;
        let _e400 = r2_1;
        let _e403 = density_2;
        density_2 = (_e403 * ((1f - _e398) * (1f - _e400)));
    }
    let _e406 = motion[3u];
    if (_e406 > 0f) {
        let _e408 = local_28;
        let _e409 = motion;
        let _e411 = (*time_2);
        let _e415 = sphere[3u];
        w = ((_e408 - (_e409.xyz * _e411)) * (3f / _e415));
        let _e418 = w;
        param_144 = (_e418.xz + vec2(1.7f));
        let _e422 = noise2_u0028_vf2_u003b((&param_144));
        let _e423 = w;
        param_145 = ((_e423.xy * 1.3f) + vec2(4.1f));
        let _e428 = noise2_u0028_vf2_u003b((&param_145));
        billow = (0.5f * (_e422 + _e428));
        let _e431 = billow;
        let _e435 = motion[3u];
        let _e437 = density_2;
        density_2 = (_e437 * mix(1f, (0.3f + (1.4f * _e431)), _e435));
    }
    let _e439 = density_2;
    return _e439;
}

fn noise3_u0028_vf3_u003b(p_15: ptr<function, vec3<f32>>) -> f32 {
    var q_7: vec3<f32>;
    var f_6: vec3<f32>;

    let _e298 = (*p_15);
    q_7 = floor(_e298);
    let _e300 = (*p_15);
    let _e301 = q_7;
    f_6 = (_e300 - _e301);
    let _e303 = q_7;
    let _e304 = f_6;
    let _e305 = f_6;
    let _e307 = f_6;
    let _e317 = textureSampleLevel(cloudNoiseTexture, cloudNoiseSampler, (((_e303 + ((_e304 * _e305) * (vec3(3f) - (_e307 * 2f)))) + vec3(0.5f)) / vec3(64f)), 0f);
    return _e317.z;
}

fn mistPoint_u0028_vi2_u003b(at_9: ptr<function, vec2<i32>>) -> vec2<f32> {
    var pair: vec4<f32>;
    var local_29: vec2<f32>;

    let _e301 = unnamed_1.fogData[53i][3u];
    let _e304 = (*at_9)[0u];
    let _e309 = (*at_9)[1u];
    let _e311 = textureLoad(localLightDataTexture, vec2<i32>((i32(_e301) + (_e304 >> u32(1i))), _e309), 0i);
    pair = _e311;
    let _e313 = (*at_9)[0u];
    if ((_e313 & 1i) == 0i) {
        let _e316 = pair;
        local_29 = _e316.xy;
    } else {
        let _e318 = pair;
        local_29 = _e318.zw;
    }
    let _e320 = local_29;
    return _e320;
}

fn mistAt_u0028_vf2_u003b(p_16: ptr<function, vec2<f32>>) -> vec2<f32> {
    var at_10: vec2<f32>;
    var last: f32;
    var q_8: vec2<i32>;
    var f_7: vec2<f32>;
    var param_146: vec2<i32>;
    var param_147: vec2<i32>;
    var param_148: vec2<i32>;
    var param_149: vec2<i32>;
    var phi_3093_: bool;

    let _e304 = (*p_16);
    let _e307 = unnamed_1.fogData[53i];
    let _e313 = unnamed_1.fogData[53i][2u];
    at_10 = ((_e304 - _e307.xy) * _e313);
    let _e318 = unnamed_1.fogData[57i][2u];
    last = (_e318 - 1f);
    let _e320 = at_10;
    let _e322 = any((_e320 < vec2<f32>(0f, 0f)));
    phi_3093_ = _e322;
    if !(_e322) {
        let _e324 = at_10;
        let _e325 = last;
        phi_3093_ = any((_e324 >= vec2(_e325)));
    }
    let _e330 = phi_3093_;
    if _e330 {
        return vec2<f32>(0f, 0f);
    }
    let _e331 = at_10;
    q_8 = vec2<i32>(_e331);
    let _e333 = at_10;
    let _e334 = q_8;
    f_7 = (_e333 - vec2<f32>(_e334));
    let _e337 = q_8;
    param_146 = _e337;
    let _e338 = mistPoint_u0028_vi2_u003b((&param_146));
    let _e339 = q_8;
    param_147 = (_e339 + vec2<i32>(1i, 0i));
    let _e341 = mistPoint_u0028_vi2_u003b((&param_147));
    let _e343 = f_7[0u];
    let _e346 = q_8;
    param_148 = (_e346 + vec2<i32>(0i, 1i));
    let _e348 = mistPoint_u0028_vi2_u003b((&param_148));
    let _e349 = q_8;
    param_149 = (_e349 + vec2<i32>(1i, 1i));
    let _e351 = mistPoint_u0028_vi2_u003b((&param_149));
    let _e353 = f_7[0u];
    let _e357 = f_7[1u];
    return mix(mix(_e338, _e341, vec2(_e343)), mix(_e348, _e351, vec2(_e353)), vec2(_e357));
}

fn mistDensity_u0028_vf3_u003b(p_17: ptr<function, vec3<f32>>) -> f32 {
    var here_1: vec2<f32>;
    var param_150: vec2<f32>;
    var soft: f32;
    var uneven: f32;
    var below: f32;
    var density_3: f32;
    var w_1: vec3<f32>;
    var broad: f32;
    var param_151: vec3<f32>;
    var fine: f32;
    var param_152: vec3<f32>;
    var billow_1: f32;
    var wakes: i32;
    var i_6: i32;
    var way: vec4<f32>;
    var size_5: vec4<f32>;
    var along_1: vec2<f32>;
    var from_: vec2<f32>;
    var t_3: f32;
    var off_1: f32;
    var phi_3173_: bool;

    let _e319 = unnamed_1.fogData[54i][2u];
    if (_e319 <= 0f) {
        return 0f;
    }
    let _e321 = (*p_17);
    param_150 = _e321.xz;
    let _e323 = mistAt_u0028_vf2_u003b((&param_150));
    here_1 = _e323;
    let _e327 = unnamed_1.fogData[54i][1u];
    soft = _e327;
    let _e331 = unnamed_1.fogData[54i][3u];
    uneven = _e331;
    let _e333 = here_1[0u];
    let _e337 = unnamed_1.fogData[54i][0u];
    let _e340 = (*p_17)[1u];
    below = ((_e333 + _e337) - _e340);
    let _e343 = here_1[1u];
    let _e344 = (_e343 <= 0f);
    phi_3173_ = _e344;
    if !(_e344) {
        let _e346 = below;
        let _e347 = uneven;
        let _e349 = soft;
        phi_3173_ = (_e346 <= (-(_e347) * _e349));
    }
    let _e353 = phi_3173_;
    if _e353 {
        return 0f;
    }
    let _e357 = unnamed_1.fogData[54i][2u];
    let _e359 = here_1[1u];
    density_3 = (_e357 * _e359);
    let _e361 = uneven;
    if (_e361 > 0f) {
        let _e364 = (*p_17)[0u];
        let _e366 = (*p_17)[1u];
        let _e369 = (*p_17)[2u];
        let _e374 = unnamed_1.fogData[55i][2u];
        let _e379 = unnamed_1.fogData[55i][0u];
        let _e383 = unnamed_1.fogData[55i][3u];
        let _e387 = unnamed_1.fogData[55i][1u];
        w_1 = ((vec3<f32>(_e364, (2.2f * _e366), _e369) * _e374) - vec3<f32>(_e379, _e383, _e387));
        let _e390 = w_1;
        param_151 = _e390;
        let _e391 = noise3_u0028_vf3_u003b((&param_151));
        broad = _e391;
        let _e392 = w_1;
        let _e394 = broad;
        let _e399 = unnamed_1.fogData[55i][3u];
        param_152 = ((_e392 * 2.7f) + vec3<f32>((3.1f + _e394), (0.6f * _e399), 7.7f));
        let _e403 = noise3_u0028_vf3_u003b((&param_152));
        fine = _e403;
        let _e404 = broad;
        let _e406 = fine;
        billow_1 = ((0.65f * _e404) + (0.35f * _e406));
        let _e409 = uneven;
        let _e410 = soft;
        let _e412 = billow_1;
        let _e416 = below;
        below = (_e416 + ((_e409 * _e410) * ((2.4f * _e412) - 1.4f)));
        let _e418 = billow_1;
        let _e421 = uneven;
        let _e423 = density_3;
        density_3 = (_e423 * mix(1f, (smoothstep(0.22f, 0.72f, _e418) * 1.5f), _e421));
    }
    let _e425 = soft;
    let _e426 = below;
    let _e428 = density_3;
    density_3 = (_e428 * smoothstep(0f, _e425, _e426));
    let _e433 = unnamed_1.fogData[57i][3u];
    wakes = i32(_e433);
    i_6 = 0i;
    loop {
        let _e435 = i_6;
        if (_e435 < 6i) {
            let _e437 = i_6;
            let _e438 = wakes;
            if (_e437 >= _e438) {
                break;
            }
            let _e440 = i_6;
            let _e446 = unnamed_1.fogData[((56i + (2i * _e440)) + 0i)];
            way = _e446;
            let _e447 = i_6;
            let _e453 = unnamed_1.fogData[((56i + (2i * _e447)) + 1i)];
            size_5 = _e453;
            let _e454 = way;
            let _e456 = way;
            along_1 = (_e454.zw - _e456.xy);
            let _e459 = (*p_17);
            let _e461 = way;
            from_ = (_e459.xz - _e461.xy);
            let _e464 = from_;
            let _e465 = along_1;
            let _e467 = along_1;
            let _e468 = along_1;
            t_3 = clamp((dot(_e464, _e465) / max(dot(_e467, _e468), 0.000001f)), 0f, 1f);
            let _e473 = from_;
            let _e474 = along_1;
            let _e475 = t_3;
            let _e480 = size_5[0u];
            off_1 = (length((_e473 - (_e474 * _e475))) / _e480);
            let _e483 = size_5[1u];
            let _e484 = t_3;
            let _e488 = off_1;
            let _e493 = density_3;
            density_3 = (_e493 * (1f - ((_e483 * (1f - (0.8f * _e484))) * (1f - smoothstep(0.35f, 1f, _e488)))));
            continue;
        } else {
            break;
        }
        continuing {
            let _e495 = i_6;
            i_6 = (_e495 + 1i);
        }
    }
    let _e497 = density_3;
    return _e497;
}

fn boxPart_u0028_i1_u003b_vf3_u003b_vf3_u003b_f1_u003b(v_3: ptr<function, i32>, eye_3: ptr<function, vec3<f32>>, ray_9: ptr<function, vec3<f32>>, limit_1: ptr<function, f32>) -> vec2<f32> {
    var size_6: vec3<f32>;
    var from_1: vec3<f32>;
    var param_153: vec4<f32>;
    var param_154: vec3<f32>;
    var along_2: vec3<f32>;
    var param_155: vec4<f32>;
    var param_156: vec3<f32>;
    var a_10: vec3<f32>;
    var b_5: vec3<f32>;
    var near_1: vec3<f32>;
    var far_1: vec3<f32>;

    let _e310 = (*v_3);
    let _e316 = unnamed_1.fogData[((8i + (5i * _e310)) + 4i)];
    size_6 = _e316.xyz;
    let _e318 = (*v_3);
    let _e322 = (*eye_3);
    let _e323 = (*v_3);
    let _e329 = unnamed_1.fogData[((8i + (5i * _e323)) + 0i)];
    let _e334 = unnamed_1.fogData[((8i + (5i * _e318)) + 3i)];
    param_153 = _e334;
    param_154 = (_e322 - _e329.xyz);
    let _e335 = turn_u0028_vf4_u003b_vf3_u003b((&param_153), (&param_154));
    from_1 = _e335;
    let _e336 = (*v_3);
    let _e342 = unnamed_1.fogData[((8i + (5i * _e336)) + 3i)];
    param_155 = _e342;
    let _e343 = (*ray_9);
    param_156 = _e343;
    let _e344 = turn_u0028_vf4_u003b_vf3_u003b((&param_155), (&param_156));
    along_2 = _e344;
    let _e345 = along_2;
    let _e346 = along_2;
    along_2 = select(_e345, vec3<f32>(0.000001f, 0.000001f, 0.000001f), (abs(_e346) < vec3<f32>(0.000001f, 0.000001f, 0.000001f)));
    let _e350 = size_6;
    let _e352 = from_1;
    let _e354 = along_2;
    a_10 = ((-(_e350) - _e352) / _e354);
    let _e356 = size_6;
    let _e357 = from_1;
    let _e359 = along_2;
    b_5 = ((_e356 - _e357) / _e359);
    let _e361 = a_10;
    let _e362 = b_5;
    near_1 = min(_e361, _e362);
    let _e364 = a_10;
    let _e365 = b_5;
    far_1 = max(_e364, _e365);
    let _e368 = near_1[0u];
    let _e370 = near_1[1u];
    let _e373 = near_1[2u];
    let _e377 = far_1[0u];
    let _e379 = far_1[1u];
    let _e382 = far_1[2u];
    let _e383 = (*limit_1);
    return vec2<f32>(max(max(_e368, _e370), max(_e373, 0f)), min(min(_e377, _e379), min(_e382, _e383)));
}

fn boxSpan_u0028_vf3_u003b_vf3_u003b_f1_u003b_i1_u003b(eye_4: ptr<function, vec3<f32>>, ray_10: ptr<function, vec3<f32>>, limit_2: ptr<function, f32>, volumes: ptr<function, i32>) -> vec2<f32> {
    var span_1: vec2<f32>;
    var v_4: i32;
    var part_1: vec2<f32>;
    var param_157: i32;
    var param_158: vec3<f32>;
    var param_159: vec3<f32>;
    var param_160: f32;

    let _e306 = (*limit_2);
    span_1 = vec2<f32>(_e306, 0f);
    v_4 = 0i;
    loop {
        let _e308 = v_4;
        if (_e308 < 8i) {
            let _e310 = v_4;
            let _e311 = (*volumes);
            if (_e310 >= _e311) {
                break;
            }
            let _e313 = v_4;
            let _e320 = unnamed_1.fogData[((8i + (5i * _e313)) + 4i)][0u];
            if (_e320 <= 0f) {
                continue;
            }
            let _e322 = v_4;
            param_157 = _e322;
            let _e323 = (*eye_4);
            param_158 = _e323;
            let _e324 = (*ray_10);
            param_159 = _e324;
            let _e325 = (*limit_2);
            param_160 = _e325;
            let _e326 = boxPart_u0028_i1_u003b_vf3_u003b_vf3_u003b_f1_u003b((&param_157), (&param_158), (&param_159), (&param_160));
            part_1 = _e326;
            let _e328 = part_1[1u];
            let _e330 = part_1[0u];
            if (_e328 > _e330) {
                let _e333 = span_1[0u];
                let _e335 = part_1[0u];
                let _e338 = span_1[1u];
                let _e340 = part_1[1u];
                span_1 = vec2<f32>(min(_e333, _e335), max(_e338, _e340));
            }
            continue;
        } else {
            break;
        }
        continuing {
            let _e343 = v_4;
            v_4 = (_e343 + 1i);
        }
    }
    let _e345 = span_1;
    return _e345;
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

    let _e309 = unnamed_1.fogData[3i][1u];
    k_3 = _e309;
    let _e311 = (*eye_5)[1u];
    let _e315 = unnamed_1.fogData[3i][0u];
    from_2 = (_e311 - _e315);
    let _e318 = (*ray_11)[1u];
    let _e319 = (*t_4);
    rise_1 = (_e318 * _e319);
    let _e321 = from_2;
    let _e322 = rise_1;
    to_1 = (_e321 + _e322);
    let _e324 = rise_1;
    let _e326 = k_3;
    if ((abs(_e324) * _e326) < 0.01f) {
        let _e332 = unnamed_1.fogData[2i][3u];
        let _e333 = k_3;
        let _e335 = from_2;
        let _e336 = rise_1;
        let _e343 = (*t_4);
        return ((_e332 * exp((-(_e333) * max((_e335 + (0.5f * _e336)), 0f)))) * _e343);
    }
    let _e345 = from_2;
    if (_e345 > 0f) {
        let _e347 = k_3;
        let _e349 = from_2;
        let _e353 = k_3;
        local_30 = ((1f - exp((-(_e347) * _e349))) / _e353);
    } else {
        let _e355 = from_2;
        local_30 = _e355;
    }
    let _e356 = local_30;
    a_11 = _e356;
    let _e357 = to_1;
    if (_e357 > 0f) {
        let _e359 = k_3;
        let _e361 = to_1;
        let _e365 = k_3;
        local_31 = ((1f - exp((-(_e359) * _e361))) / _e365);
    } else {
        let _e367 = to_1;
        local_31 = _e367;
    }
    let _e368 = local_31;
    b_6 = _e368;
    let _e372 = unnamed_1.fogData[2i][3u];
    let _e373 = b_6;
    let _e374 = a_11;
    let _e378 = (*ray_11)[1u];
    return ((_e372 * (_e373 - _e374)) / _e378);
}

fn areaNearest_u0028_vf3_u003b_vf3_u003b_vf3_u003b_vf3_u003b(from_3: ptr<function, vec3<f32>>, ray_12: ptr<function, vec3<f32>>, side_5: ptr<function, vec3<f32>>, rise_2: ptr<function, vec3<f32>>) -> vec2<f32> {
    var t_5: f32;
    var apart: f32;
    var n_4: i32;
    var p_18: vec3<f32>;
    var q_9: vec3<f32>;

    let _e304 = (*from_3);
    let _e305 = (*ray_12);
    t_5 = -(dot(_e304, _e305));
    apart = 0f;
    n_4 = 0i;
    loop {
        let _e308 = n_4;
        if (_e308 < 3i) {
            let _e310 = (*from_3);
            let _e311 = (*ray_12);
            let _e312 = t_5;
            p_18 = (_e310 + (_e311 * _e312));
            let _e315 = (*side_5);
            let _e316 = p_18;
            let _e317 = (*side_5);
            let _e319 = (*side_5);
            let _e320 = (*side_5);
            let _e325 = (*rise_2);
            let _e326 = p_18;
            let _e327 = (*rise_2);
            let _e329 = (*rise_2);
            let _e330 = (*rise_2);
            q_9 = ((_e315 * clamp((dot(_e316, _e317) / dot(_e319, _e320)), -1f, 1f)) + (_e325 * clamp((dot(_e326, _e327) / dot(_e329, _e330)), -1f, 1f)));
            let _e336 = q_9;
            let _e337 = (*from_3);
            let _e339 = (*ray_12);
            t_5 = dot((_e336 - _e337), _e339);
            let _e341 = (*from_3);
            let _e342 = (*ray_12);
            let _e343 = t_5;
            let _e346 = q_9;
            apart = length(((_e341 + (_e342 * _e343)) - _e346));
            continue;
        } else {
            break;
        }
        continuing {
            let _e349 = n_4;
            n_4 = (_e349 + 1i);
        }
    }
    let _e351 = t_5;
    let _e352 = apart;
    return vec2<f32>(_e351, _e352);
}

fn clipCone_u0028_vf2_u003b_vf3_u003b_vf3_u003b_vf3_u003b_f1_u003b(span_2: ptr<function, vec2<f32>>, from_4: ptr<function, vec3<f32>>, ray_13: ptr<function, vec3<f32>>, axis_2: ptr<function, vec3<f32>>, cosine: ptr<function, f32>) -> vec2<f32> {
    var along_3: f32;
    var start: f32;
    var c2_: f32;
    var a_12: f32;
    var b_7: f32;
    var c_7: f32;
    var root: f32;
    var first_4: f32;
    var second_1: f32;
    var lo_1: f32;
    var hi_1: f32;
    var local_32: vec2<f32>;
    var local_33: vec2<f32>;

    let _e313 = (*axis_2);
    let _e314 = (*ray_13);
    along_3 = dot(_e313, _e314);
    let _e316 = (*axis_2);
    let _e317 = (*from_4);
    start = dot(_e316, _e317);
    let _e319 = (*cosine);
    let _e320 = (*cosine);
    c2_ = (_e319 * _e320);
    let _e322 = along_3;
    let _e323 = along_3;
    let _e325 = c2_;
    a_12 = ((_e322 * _e323) - _e325);
    let _e327 = along_3;
    let _e328 = start;
    let _e330 = c2_;
    let _e331 = (*ray_13);
    let _e332 = (*from_4);
    b_7 = ((_e327 * _e328) - (_e330 * dot(_e331, _e332)));
    let _e336 = start;
    let _e337 = start;
    let _e339 = c2_;
    let _e340 = (*from_4);
    let _e341 = (*from_4);
    c_7 = ((_e336 * _e337) - (_e339 * dot(_e340, _e341)));
    let _e345 = a_12;
    if (abs(_e345) < 0.00001f) {
        let _e348 = a_12;
        a_12 = select(0.00001f, -0.00001f, (_e348 < 0f));
    }
    let _e351 = b_7;
    let _e352 = b_7;
    let _e354 = a_12;
    let _e355 = c_7;
    root = ((_e351 * _e352) - (_e354 * _e355));
    let _e358 = root;
    if (_e358 <= 0f) {
        let _e360 = a_12;
        let _e362 = (*span_2);
        return select(_e362, vec2<f32>(1f, 0f), vec2((_e360 < 0f)));
    }
    let _e365 = root;
    root = sqrt(_e365);
    let _e367 = b_7;
    let _e369 = root;
    let _e371 = a_12;
    first_4 = ((-(_e367) - _e369) / _e371);
    let _e373 = b_7;
    let _e375 = root;
    let _e377 = a_12;
    second_1 = ((-(_e373) + _e375) / _e377);
    let _e379 = first_4;
    let _e380 = second_1;
    lo_1 = min(_e379, _e380);
    let _e382 = first_4;
    let _e383 = second_1;
    hi_1 = max(_e382, _e383);
    let _e385 = a_12;
    if (_e385 < 0f) {
        let _e387 = start;
        let _e388 = along_3;
        let _e390 = lo_1;
        let _e391 = hi_1;
        if ((_e387 + ((_e388 * 0.5f) * (_e390 + _e391))) > 0f) {
            let _e397 = (*span_2)[0u];
            let _e398 = lo_1;
            let _e401 = (*span_2)[1u];
            let _e402 = hi_1;
            local_32 = vec2<f32>(max(_e397, _e398), min(_e401, _e402));
        } else {
            local_32 = vec2<f32>(1f, 0f);
        }
        let _e405 = local_32;
        return _e405;
    }
    let _e406 = along_3;
    if (_e406 > 0f) {
        let _e409 = (*span_2)[0u];
        let _e410 = hi_1;
        let _e413 = (*span_2)[1u];
        local_33 = vec2<f32>(max(_e409, _e410), _e413);
    } else {
        let _e416 = (*span_2)[0u];
        let _e418 = (*span_2)[1u];
        let _e419 = lo_1;
        local_33 = vec2<f32>(_e416, min(_e418, _e419));
    }
    let _e422 = local_33;
    return _e422;
}

fn lampGlow_u0028_vf3_u003b_vf3_u003b_f1_u003b_f1_u003b_vi2_u003b_f1_u003b_f1_u003b_vf2_u003b_vf4_u003b_vf4_u003b(eye_6: ptr<function, vec3<f32>>, ray_14: ptr<function, vec3<f32>>, limit_3: ptr<function, f32>, offset_2: ptr<function, f32>, tile_3: ptr<function, vec2<i32>>, rainHaze: ptr<function, f32>, snowHaze: ptr<function, f32>, cover_3: ptr<function, vec2<f32>>, early: ptr<function, vec4<f32>>, late: ptr<function, vec4<f32>>) -> vec3<f32> {
    var grid_2: vec4<f32>;
    var slices_1: vec4<f32>;
    var g_5: f32;
    var k_4: f32;
    var low_2: f32;
    var below_1: f32;
    var local_34: f32;
    var sum_2: vec3<f32>;
    var taps: i32;
    var direct: bool;
    var slice_1: i32;
    var local_35: i32;
    var first_5: i32;
    var count_4: i32;
    var cluster_1: i32;
    var ranges_1: vec4<f32>;
    var param_161: i32;
    var entry_1: vec2<f32>;
    var local_36: vec2<f32>;
    var m: i32;
    var item_1: i32;
    var i_7: i32;
    var local_37: i32;
    var param_162: i32;
    var source_1: vec4<f32>;
    var param_163: i32;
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
    var param_164: i32;
    var intensity_1: vec4<f32>;
    var param_165: i32;
    var cone_1: vec4<f32>;
    var spot: bool;
    var moreAt: i32;
    var more_2: vec4<f32>;
    var local_39: vec4<f32>;
    var param_166: i32;
    var own: f32;
    var area: bool;
    var side_6: vec3<f32>;
    var rise_3: vec3<f32>;
    var param_167: i32;
    var param_168: vec2<f32>;
    var param_169: vec3<f32>;
    var param_170: vec3<f32>;
    var param_171: vec3<f32>;
    var param_172: f32;
    var h_3: f32;
    var shift: f32;
    var along_4: f32;
    var plane: f32;
    var param_173: i32;
    var param_174: i32;
    var nearest: vec2<f32>;
    var param_175: vec3<f32>;
    var param_176: vec3<f32>;
    var param_177: vec3<f32>;
    var param_178: vec3<f32>;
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
    var shadowed: bool;
    var both: bool;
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
    var p_19: vec3<f32>;
    var light_2: f32;
    var param_179: vec3<f32>;
    var param_180: vec3<f32>;
    var param_181: vec3<f32>;
    var param_182: vec3<f32>;
    var param_183: f32;
    var angle_3: f32;
    var local_45: f32;
    var high_3: f32;
    var thin: f32;
    var fog: f32;
    var depth_3: f32;
    var local_46: f32;
    var param_184: vec3<f32>;
    var param_185: vec3<f32>;
    var param_186: f32;
    var local_47: f32;
    var open: bool;
    var local_48: f32;
    var param_187: vec3<f32>;
    var param_188: i32;
    var local_49: f32;
    var param_189: vec3<f32>;
    var param_190: i32;
    var param_191: vec3<f32>;
    var eighth: f32;
    var part_2: i32;
    var before_1: f32;
    var local_50: f32;
    var local_51: f32;
    var after: f32;
    var local_52: f32;
    var thicker: f32;
    var local_53: f32;
    var param_192: f32;
    var param_193: vec3<f32>;
    var param_194: vec3<f32>;
    var param_195: f32;
    var param_196: f32;
    var param_197: i32;
    var param_198: f32;
    var param_199: f32;
    var param_200: vec3<f32>;
    var param_201: vec3<f32>;
    var local_54: f32;
    var param_202: i32;
    var param_203: f32;
    var param_204: f32;
    var param_205: vec3<f32>;
    var param_206: vec3<f32>;
    var phi_4756_: bool;
    var phi_4991_: bool;
    var phi_5512_: bool;

    let _e451 = unnamed.localLights[1i];
    grid_2 = _e451;
    let _e454 = unnamed.localLights[2i];
    slices_1 = _e454;
    let _e458 = unnamed_1.fogData[3i][2u];
    g_5 = _e458;
    let _e462 = unnamed_1.fogData[3i][1u];
    k_4 = _e462;
    let _e464 = (*eye_6)[1u];
    let _e468 = unnamed_1.fogData[3i][0u];
    low_2 = (_e464 - _e468);
    let _e470 = low_2;
    if (_e470 > 0f) {
        let _e472 = k_4;
        let _e474 = low_2;
        let _e478 = k_4;
        local_34 = ((1f - exp((-(_e472) * _e474))) / _e478);
    } else {
        let _e480 = low_2;
        local_34 = _e480;
    }
    let _e481 = local_34;
    below_1 = _e481;
    sum_2 = vec3<f32>(0f, 0f, 0f);
    let _e485 = unnamed_1.fogData[4i][2u];
    taps = clamp((4i + (i32(_e485) / 2i)), 8i, 40i);
    let _e493 = unnamed_1.fogData[50i][3u];
    direct = (_e493 > 0.5f);
    slice_1 = 0i;
    loop {
        let _e495 = slice_1;
        let _e496 = direct;
        if _e496 {
            local_35 = 1i;
        } else {
            let _e498 = grid_2[2u];
            local_35 = i32(_e498);
        }
        let _e500 = local_35;
        if (_e495 < _e500) {
            first_5 = 0i;
            let _e505 = unnamed.localLights[0i][0u];
            count_4 = i32(_e505);
            let _e507 = direct;
            if !(_e507) {
                let _e509 = slice_1;
                let _e510 = (_e509 > 0i);
                phi_4756_ = _e510;
                if _e510 {
                    let _e512 = slices_1[0u];
                    let _e513 = slice_1;
                    let _e516 = slices_1[1u];
                    let _e520 = (*limit_3);
                    phi_4756_ = ((_e512 * exp((f32(_e513) / _e516))) > _e520);
                }
                let _e523 = phi_4756_;
                if _e523 {
                    break;
                }
                let _e524 = slice_1;
                let _e526 = grid_2[1u];
                let _e530 = (*tile_3)[1u];
                let _e533 = grid_2[0u];
                let _e537 = (*tile_3)[0u];
                cluster_1 = ((((_e524 * i32(_e526)) + _e530) * i32(_e533)) + _e537);
                let _e540 = grid_2[3u];
                let _e542 = cluster_1;
                param_161 = (i32(_e540) + (_e542 / 2i));
                let _e545 = lightTexel_u0028_i1_u003b((&param_161));
                ranges_1 = _e545;
                let _e546 = cluster_1;
                if ((_e546 & 1i) == 0i) {
                    let _e549 = ranges_1;
                    local_36 = _e549.xy;
                } else {
                    let _e551 = ranges_1;
                    local_36 = _e551.zw;
                }
                let _e553 = local_36;
                entry_1 = _e553;
                let _e555 = entry_1[0u];
                first_5 = i32(_e555);
                let _e558 = entry_1[1u];
                count_4 = i32(_e558);
            }
            m = 0i;
            loop {
                let _e560 = m;
                let _e561 = count_4;
                if (_e560 < _e561) {
                    let _e563 = first_5;
                    let _e564 = m;
                    item_1 = (_e563 + _e564);
                    let _e566 = direct;
                    if _e566 {
                        let _e567 = item_1;
                        local_37 = _e567;
                    } else {
                        let _e569 = slices_1[2u];
                        let _e571 = item_1;
                        param_162 = (i32(_e569) + (_e571 / 4i));
                        let _e574 = lightTexel_u0028_i1_u003b((&param_162));
                        let _e575 = item_1;
                        let _e576 = (_e575 & 3i);
                        local_37 = i32(select(select(select(_e574[0i], _e574[1i], (1i == _e576)), _e574[2i], (2i == _e576)), _e574[3i], (3i == _e576)));
                    }
                    let _e592 = local_37;
                    i_7 = _e592;
                    let _e593 = i_7;
                    param_163 = (4i * _e593);
                    let _e595 = lightTexel_u0028_i1_u003b((&param_163));
                    source_1 = _e595;
                    let _e596 = (*eye_6);
                    let _e597 = source_1;
                    from_5 = (_e596 - _e597.xyz);
                    let _e600 = from_5;
                    let _e601 = (*ray_14);
                    middle_1 = -(dot(_e600, _e601));
                    let _e605 = source_1[3u];
                    let _e607 = source_1[3u];
                    r2_2 = (_e605 * _e607);
                    let _e609 = from_5;
                    let _e610 = from_5;
                    let _e612 = middle_1;
                    let _e613 = middle_1;
                    near2_ = max((dot(_e609, _e610) - (_e612 * _e613)), 0f);
                    let _e617 = near2_;
                    let _e618 = r2_2;
                    if (_e617 >= _e618) {
                        continue;
                    }
                    let _e620 = r2_2;
                    let _e621 = near2_;
                    reach_1 = sqrt((_e620 - _e621));
                    let _e624 = middle_1;
                    let _e625 = reach_1;
                    let _e628 = middle_1;
                    let _e629 = reach_1;
                    let _e631 = (*limit_3);
                    span_3 = vec2<f32>(max((_e624 - _e625), 0f), min((_e628 + _e629), _e631));
                    let _e635 = span_3[1u];
                    let _e637 = span_3[0u];
                    if (_e635 <= _e637) {
                        continue;
                    }
                    let _e639 = direct;
                    if !(_e639) {
                        let _e642 = span_3[0u];
                        let _e644 = span_3[1u];
                        enter = mix(_e642, _e644, 0.001f);
                        let _e646 = enter;
                        let _e648 = slices_1[0u];
                        if (_e646 <= _e648) {
                            local_38 = 0i;
                        } else {
                            let _e650 = enter;
                            let _e652 = slices_1[0u];
                            let _e656 = slices_1[1u];
                            local_38 = i32(floor((log((_e650 / _e652)) * _e656)));
                        }
                        let _e660 = local_38;
                        home = _e660;
                        let _e661 = home;
                        let _e662 = slice_1;
                        if (_e661 != _e662) {
                            continue;
                        }
                    }
                    let _e664 = i_7;
                    param_164 = ((4i * _e664) + 3i);
                    let _e667 = lightTexel_u0028_i1_u003b((&param_164));
                    settings_1 = _e667;
                    let _e668 = i_7;
                    param_165 = ((4i * _e668) + 1i);
                    let _e671 = lightTexel_u0028_i1_u003b((&param_165));
                    intensity_1 = _e671;
                    cone_1 = vec4<f32>(0f, 0f, 0f, 0f);
                    let _e673 = settings_1[2u];
                    if (_e673 <= 0f) {
                        continue;
                    }
                    let _e676 = intensity_1[3u];
                    spot = (_e676 > 0.5f);
                    let _e679 = grid_2[3u];
                    let _e681 = i_7;
                    let _e685 = unnamed.localLights[0i][0u];
                    moreAt = (i32(_e679) + (3i * (_e681 - i32(_e685))));
                    let _e691 = intensity_1[3u];
                    if (abs((_e691 - 0.5f)) > 1f) {
                        let _e695 = moreAt;
                        param_166 = _e695;
                        let _e696 = lightTexel_u0028_i1_u003b((&param_166));
                        local_39 = _e696;
                    } else {
                        local_39 = vec4<f32>(0f, 0f, 0f, 0f);
                    }
                    let _e697 = local_39;
                    more_2 = _e697;
                    let _e699 = more_2[1u];
                    own = _e699;
                    let _e700 = spot;
                    phi_4991_ = _e700;
                    if _e700 {
                        let _e702 = more_2[2u];
                        phi_4991_ = (_e702 > 0f);
                    }
                    let _e705 = phi_4991_;
                    area = _e705;
                    side_6 = vec3<f32>(0f, 0f, 0f);
                    rise_3 = vec3<f32>(0f, 0f, 0f);
                    let _e706 = spot;
                    if _e706 {
                        let _e707 = i_7;
                        param_167 = ((4i * _e707) + 2i);
                        let _e710 = lightTexel_u0028_i1_u003b((&param_167));
                        cone_1 = _e710;
                        let _e712 = cone_1[3u];
                        if (_e712 > 0f) {
                            let _e714 = span_3;
                            param_168 = _e714;
                            let _e715 = from_5;
                            param_169 = _e715;
                            let _e716 = (*ray_14);
                            param_170 = _e716;
                            let _e717 = cone_1;
                            param_171 = _e717.xyz;
                            let _e720 = cone_1[3u];
                            param_172 = _e720;
                            let _e721 = clipCone_u0028_vf2_u003b_vf3_u003b_vf3_u003b_vf3_u003b_f1_u003b((&param_168), (&param_169), (&param_170), (&param_171), (&param_172));
                            span_3 = _e721;
                        }
                        let _e723 = span_3[1u];
                        let _e725 = span_3[0u];
                        if (_e723 <= _e725) {
                            continue;
                        }
                    }
                    let _e727 = near2_;
                    h_3 = max(sqrt(_e727), 0.1f);
                    shift = 0f;
                    let _e730 = area;
                    if _e730 {
                        let _e731 = cone_1;
                        let _e733 = (*ray_14);
                        along_4 = dot(_e731.xyz, _e733);
                        let _e735 = cone_1;
                        let _e737 = from_5;
                        plane = -(dot(_e735.xyz, _e737));
                        let _e740 = along_4;
                        if (abs(_e740) < 0.00001f) {
                            let _e743 = plane;
                            if (_e743 > 0f) {
                                continue;
                            }
                        } else {
                            let _e745 = along_4;
                            if (_e745 > 0f) {
                                let _e748 = span_3[0u];
                                let _e749 = plane;
                                let _e750 = along_4;
                                span_3[0u] = max(_e748, (_e749 / _e750));
                            } else {
                                let _e755 = span_3[1u];
                                let _e756 = plane;
                                let _e757 = along_4;
                                span_3[1u] = min(_e755, (_e756 / _e757));
                            }
                        }
                        let _e762 = span_3[1u];
                        let _e764 = span_3[0u];
                        if (_e762 <= _e764) {
                            continue;
                        }
                        let _e766 = moreAt;
                        param_173 = (_e766 + 1i);
                        let _e768 = lightTexel_u0028_i1_u003b((&param_173));
                        side_6 = _e768.xyz;
                        let _e770 = moreAt;
                        param_174 = (_e770 + 2i);
                        let _e772 = lightTexel_u0028_i1_u003b((&param_174));
                        rise_3 = _e772.xyz;
                        let _e774 = from_5;
                        param_175 = _e774;
                        let _e775 = (*ray_14);
                        param_176 = _e775;
                        let _e776 = side_6;
                        param_177 = _e776;
                        let _e777 = rise_3;
                        param_178 = _e777;
                        let _e778 = areaNearest_u0028_vf3_u003b_vf3_u003b_vf3_u003b_vf3_u003b((&param_175), (&param_176), (&param_177), (&param_178));
                        nearest = _e778;
                        let _e780 = nearest[0u];
                        let _e781 = middle_1;
                        shift = (_e780 - _e781);
                        let _e784 = nearest[0u];
                        middle_1 = _e784;
                        let _e786 = nearest[1u];
                        let _e787 = side_6;
                        let _e789 = rise_3;
                        h_3 = max(max(_e786, min(length(_e787), length(_e789))), 0.1f);
                    }
                    let _e795 = span_3[0u];
                    let _e796 = middle_1;
                    let _e798 = h_3;
                    a_13 = atan(((_e795 - _e796) / _e798));
                    let _e802 = span_3[1u];
                    let _e803 = middle_1;
                    let _e805 = h_3;
                    b_8 = atan(((_e802 - _e803) / _e805));
                    let _e808 = a_13;
                    let _e809 = b_8;
                    center_1 = tan((0.5f * (_e808 + _e809)));
                    let _e813 = b_8;
                    let _e814 = a_13;
                    sides = tan((vec2<f32>(0.5384693f, 0.9061798f) * (0.5f * (_e813 - _e814))));
                    total = 0f;
                    whole = 0f;
                    lit_3 = 0f;
                    let _e822 = unnamed_1.fogData[54i][2u];
                    smoothTaps = select(5i, 14i, (_e822 > 0f));
                    nearest_1 = 0f;
                    reaches = 0f;
                    let _e825 = smoothTaps;
                    if (_e825 > 5i) {
                        let _e828 = span_3[0u];
                        let _e829 = middle_1;
                        let _e831 = h_3;
                        nearest_1 = asinh(((_e828 - _e829) / _e831));
                        let _e835 = span_3[1u];
                        let _e836 = middle_1;
                        let _e838 = h_3;
                        let _e841 = nearest_1;
                        reaches = (asinh(((_e835 - _e836) / _e838)) - _e841);
                    }
                    let _e844 = settings_1[1u];
                    shadowed = (_e844 > 0.5f);
                    let _e846 = shadowed;
                    let _e847 = smoothTaps;
                    both = (_e846 && (_e847 > 5i));
                    let _e850 = shadowed;
                    let _e851 = both;
                    if (_e850 && !(_e851)) {
                        let _e854 = smoothTaps;
                        let _e855 = taps;
                        local_40 = (_e854 + _e855);
                    } else {
                        let _e857 = smoothTaps;
                        local_40 = _e857;
                    }
                    let _e858 = local_40;
                    last_1 = _e858;
                    n_5 = 0i;
                    loop {
                        let _e859 = n_5;
                        let _e860 = last_1;
                        if (_e859 < _e860) {
                            let _e862 = n_5;
                            if (_e862 == 2i) {
                                local_41 = 0f;
                            } else {
                                let _e864 = n_5;
                                if (_e864 == 0i) {
                                    let _e867 = sides[1u];
                                    local_42 = -(_e867);
                                } else {
                                    let _e869 = n_5;
                                    if (_e869 == 1i) {
                                        let _e872 = sides[0u];
                                        local_43 = -(_e872);
                                    } else {
                                        let _e874 = n_5;
                                        if (_e874 == 3i) {
                                            let _e877 = sides[0u];
                                            local_44 = _e877;
                                        } else {
                                            let _e879 = sides[1u];
                                            local_44 = _e879;
                                        }
                                        let _e880 = local_44;
                                        local_43 = _e880;
                                    }
                                    let _e881 = local_43;
                                    local_42 = _e881;
                                }
                                let _e882 = local_42;
                                local_41 = _e882;
                            }
                            let _e883 = local_41;
                            place_1 = _e883;
                            let _e884 = n_5;
                            let _e885 = smoothTaps;
                            if (_e884 >= _e885) {
                                let _e887 = b_8;
                                let _e888 = a_13;
                                let _e890 = n_5;
                                let _e891 = smoothTaps;
                                let _e894 = (*offset_2);
                                let _e896 = taps;
                                place_1 = tan(((_e887 - _e888) * (((f32((_e890 - _e891)) + _e894) / f32(_e896)) - 0.5f)));
                            }
                            let _e902 = h_3;
                            let _e903 = center_1;
                            let _e904 = place_1;
                            let _e907 = center_1;
                            let _e908 = place_1;
                            x_4 = ((_e902 * (_e903 + _e904)) / (1f - (_e907 * _e908)));
                            let _e912 = smoothTaps;
                            let _e914 = n_5;
                            let _e915 = smoothTaps;
                            if ((_e912 > 5i) && (_e914 < _e915)) {
                                let _e918 = h_3;
                                let _e919 = nearest_1;
                                let _e920 = reaches;
                                let _e921 = n_5;
                                let _e923 = (*offset_2);
                                let _e926 = smoothTaps;
                                x_4 = (_e918 * sinh((_e919 + ((_e920 * (f32(_e921) + _e923)) / f32(_e926)))));
                            }
                            let _e932 = middle_1;
                            let _e933 = x_4;
                            t_6 = (_e932 + _e933);
                            let _e935 = x_4;
                            let _e936 = shift;
                            y_5 = (_e935 + _e936);
                            let _e938 = near2_;
                            let _e939 = y_5;
                            let _e940 = y_5;
                            d2_3 = max((_e938 + (_e939 * _e940)), 0.00000001f);
                            let _e944 = d2_3;
                            let _e945 = r2_2;
                            ratio_2 = min((_e944 / _e945), 1f);
                            let _e948 = y_5;
                            let _e950 = d2_3;
                            cosine_1 = (-(_e948) * inverseSqrt(_e950));
                            glow_2 = vec4<f32>(0f, 0f, 0f, 0f);
                            let _e953 = (*eye_6);
                            let _e954 = (*ray_14);
                            let _e955 = t_6;
                            p_19 = (_e953 + (_e954 * _e955));
                            let _e958 = ratio_2;
                            let _e959 = ratio_2;
                            let _e962 = ratio_2;
                            let _e963 = ratio_2;
                            let _e967 = h_3;
                            let _e968 = h_3;
                            let _e970 = x_4;
                            let _e971 = x_4;
                            let _e975 = h_3;
                            let _e976 = d2_3;
                            light_2 = ((((1f - (_e958 * _e959)) * (1f - (_e962 * _e963))) * ((_e967 * _e968) + (_e970 * _e971))) / (_e975 * max(_e976, 0.01f)));
                            let _e980 = own;
                            if (_e980 != 0f) {
                                let _e982 = d2_3;
                                let _e984 = own;
                                let _e986 = light_2;
                                light_2 = (_e986 * pow(max(_e982, 0.0001f), _e984));
                            }
                            let _e988 = area;
                            if _e988 {
                                let _e989 = p_19;
                                let _e990 = source_1;
                                param_179 = (_e989 - _e990.xyz);
                                let _e993 = cone_1;
                                param_180 = _e993.xyz;
                                let _e995 = side_6;
                                param_181 = _e995;
                                let _e996 = rise_3;
                                param_182 = _e996;
                                let _e998 = more_2[2u];
                                param_183 = _e998;
                                let _e999 = areaGlow_u0028_vf3_u003b_vf3_u003b_vf3_u003b_vf3_u003b_f1_u003b((&param_179), (&param_180), (&param_181), (&param_182), (&param_183));
                                glow_2 = _e999;
                                let _e1000 = d2_3;
                                let _e1003 = glow_2[3u];
                                let _e1005 = light_2;
                                light_2 = (_e1005 * (max(_e1000, 0.01f) * _e1003));
                            } else {
                                let _e1007 = spot;
                                if _e1007 {
                                    let _e1008 = cone_1;
                                    let _e1010 = p_19;
                                    let _e1011 = source_1;
                                    let _e1015 = d2_3;
                                    angle_3 = (dot(_e1008.xyz, (_e1010 - _e1011.xyz)) * inverseSqrt(_e1015));
                                    let _e1019 = settings_1[0u];
                                    let _e1021 = cone_1[3u];
                                    if (_e1019 > _e1021) {
                                        let _e1024 = cone_1[3u];
                                        let _e1026 = settings_1[0u];
                                        let _e1027 = angle_3;
                                        local_45 = smoothstep(_e1024, _e1026, _e1027);
                                    } else {
                                        let _e1030 = cone_1[3u];
                                        let _e1031 = angle_3;
                                        local_45 = step(_e1030, _e1031);
                                    }
                                    let _e1033 = local_45;
                                    let _e1034 = light_2;
                                    light_2 = (_e1034 * _e1033);
                                }
                            }
                            let _e1036 = light_2;
                            if (_e1036 <= 0f) {
                                continue;
                            }
                            let _e1039 = p_19[1u];
                            let _e1043 = unnamed_1.fogData[3i][0u];
                            high_3 = (_e1039 - _e1043);
                            let _e1045 = k_4;
                            let _e1047 = high_3;
                            thin = exp((-(_e1045) * max(_e1047, 0f)));
                            let _e1054 = unnamed_1.fogData[2i][3u];
                            let _e1055 = thin;
                            fog = (_e1054 * _e1055);
                            let _e1057 = high_3;
                            let _e1058 = low_2;
                            let _e1061 = k_4;
                            if ((abs((_e1057 - _e1058)) * _e1061) < 0.01f) {
                                let _e1064 = (*eye_6);
                                param_184 = _e1064;
                                let _e1065 = (*ray_14);
                                param_185 = _e1065;
                                let _e1066 = t_6;
                                param_186 = _e1066;
                                let _e1067 = fogDepth_u0028_vf3_u003b_vf3_u003b_f1_u003b((&param_184), (&param_185), (&param_186));
                                local_46 = _e1067;
                            } else {
                                let _e1071 = unnamed_1.fogData[2i][3u];
                                let _e1072 = high_3;
                                if (_e1072 > 0f) {
                                    let _e1074 = thin;
                                    let _e1076 = k_4;
                                    local_47 = ((1f - _e1074) / _e1076);
                                } else {
                                    let _e1078 = high_3;
                                    local_47 = _e1078;
                                }
                                let _e1079 = local_47;
                                let _e1080 = below_1;
                                let _e1084 = (*ray_14)[1u];
                                local_46 = ((_e1071 * (_e1079 - _e1080)) / _e1084);
                            }
                            let _e1086 = local_46;
                            depth_3 = _e1086;
                            let _e1087 = t_6;
                            let _e1089 = (*cover_3)[0u];
                            let _e1090 = (_e1087 < _e1089);
                            phi_5512_ = _e1090;
                            if !(_e1090) {
                                let _e1092 = t_6;
                                let _e1094 = (*cover_3)[1u];
                                phi_5512_ = (_e1092 > _e1094);
                            }
                            let _e1097 = phi_5512_;
                            open = _e1097;
                            let _e1098 = (*rainHaze);
                            if (_e1098 > 0f) {
                                let _e1100 = open;
                                if _e1100 {
                                    let _e1101 = (*rainHaze);
                                    local_48 = _e1101;
                                } else {
                                    let _e1102 = (*rainHaze);
                                    let _e1103 = p_19;
                                    param_187 = _e1103;
                                    param_188 = 0i;
                                    let _e1104 = airCover_u0028_vf3_u003b_i1_u003b((&param_187), (&param_188));
                                    local_48 = (_e1102 * (1f - _e1104));
                                }
                                let _e1107 = local_48;
                                let _e1108 = fog;
                                fog = (_e1108 + _e1107);
                            }
                            let _e1110 = (*snowHaze);
                            if (_e1110 > 0f) {
                                let _e1112 = open;
                                if _e1112 {
                                    let _e1113 = (*snowHaze);
                                    local_49 = _e1113;
                                } else {
                                    let _e1114 = (*snowHaze);
                                    let _e1115 = p_19;
                                    param_189 = _e1115;
                                    param_190 = 1i;
                                    let _e1116 = airCover_u0028_vf3_u003b_i1_u003b((&param_189), (&param_190));
                                    local_49 = (_e1114 * (1f - _e1116));
                                }
                                let _e1119 = local_49;
                                let _e1120 = fog;
                                fog = (_e1120 + _e1119);
                            }
                            let _e1122 = p_19;
                            param_191 = _e1122;
                            let _e1123 = mistDensity_u0028_vf3_u003b((&param_191));
                            let _e1124 = fog;
                            fog = (_e1124 + _e1123);
                            let _e1126 = t_6;
                            let _e1128 = (*limit_3);
                            eighth = clamp(((8f * _e1126) / _e1128), 0f, 7.999f);
                            let _e1131 = eighth;
                            part_2 = i32(_e1131);
                            let _e1133 = part_2;
                            if (_e1133 == 0i) {
                                local_50 = 0f;
                            } else {
                                let _e1135 = part_2;
                                if (_e1135 <= 4i) {
                                    let _e1137 = part_2;
                                    let _e1140 = (*early)[(_e1137 - 1i)];
                                    local_51 = _e1140;
                                } else {
                                    let _e1141 = part_2;
                                    let _e1144 = (*late)[(_e1141 - 5i)];
                                    local_51 = _e1144;
                                }
                                let _e1145 = local_51;
                                local_50 = _e1145;
                            }
                            let _e1146 = local_50;
                            before_1 = _e1146;
                            let _e1147 = part_2;
                            if (_e1147 < 4i) {
                                let _e1149 = part_2;
                                let _e1151 = (*early)[_e1149];
                                local_52 = _e1151;
                            } else {
                                let _e1152 = part_2;
                                let _e1155 = (*late)[(_e1152 - 4i)];
                                local_52 = _e1155;
                            }
                            let _e1156 = local_52;
                            after = _e1156;
                            let _e1157 = before_1;
                            let _e1158 = after;
                            let _e1159 = eighth;
                            thicker = mix(_e1157, _e1158, fract(_e1159));
                            let _e1162 = fog;
                            let _e1163 = depth_3;
                            let _e1165 = thicker;
                            let _e1169 = area;
                            if _e1169 {
                                let _e1170 = g_5;
                                param_192 = _e1170;
                                let _e1171 = (*ray_14);
                                param_193 = _e1171;
                                let _e1172 = glow_2;
                                param_194 = _e1172.xyz;
                                let _e1174 = areaPhase_u0028_f1_u003b_vf3_u003b_vf3_u003b((&param_192), (&param_193), (&param_194));
                                local_53 = _e1174;
                            } else {
                                let _e1175 = g_5;
                                param_195 = _e1175;
                                let _e1176 = cosine_1;
                                param_196 = _e1176;
                                let _e1177 = phase_u0028_f1_u003b_f1_u003b((&param_195), (&param_196));
                                local_53 = _e1177;
                            }
                            let _e1178 = local_53;
                            let _e1180 = light_2;
                            light_2 = (_e1180 * ((_e1162 * exp((-(_e1163) - _e1165))) * _e1178));
                            let _e1182 = smoothTaps;
                            if (_e1182 > 5i) {
                                let _e1184 = both;
                                let _e1185 = light_2;
                                if (_e1184 && (_e1185 > 0f)) {
                                    let _e1188 = i_7;
                                    param_197 = _e1188;
                                    let _e1190 = settings_1[1u];
                                    param_198 = _e1190;
                                    let _e1192 = intensity_1[3u];
                                    param_199 = _e1192;
                                    let _e1193 = source_1;
                                    param_200 = _e1193.xyz;
                                    let _e1195 = p_19;
                                    param_201 = _e1195;
                                    let _e1196 = lampVisibility_u0028_i1_u003b_f1_u003b_f1_u003b_vf3_u003b_vf3_u003b((&param_197), (&param_198), (&param_199), (&param_200), (&param_201));
                                    let _e1197 = light_2;
                                    light_2 = (_e1197 * _e1196);
                                }
                                let _e1199 = light_2;
                                let _e1201 = h_3;
                                let _e1203 = h_3;
                                let _e1204 = h_3;
                                let _e1206 = x_4;
                                let _e1207 = x_4;
                                let _e1212 = reaches;
                                let _e1214 = smoothTaps;
                                let _e1216 = b_8;
                                let _e1217 = a_13;
                                let _e1221 = total;
                                total = (_e1221 + (((((2f * _e1199) * _e1201) * inverseSqrt(((_e1203 * _e1204) + (_e1206 * _e1207)))) * _e1212) / (f32(_e1214) * (_e1216 - _e1217))));
                            } else {
                                let _e1223 = n_5;
                                let _e1224 = smoothTaps;
                                if (_e1223 < _e1224) {
                                    let _e1226 = n_5;
                                    if (_e1226 == 2i) {
                                        local_54 = 0.5688889f;
                                    } else {
                                        let _e1228 = n_5;
                                        let _e1230 = n_5;
                                        local_54 = select(0.2369269f, 0.4786287f, ((_e1228 == 1i) || (_e1230 == 3i)));
                                    }
                                    let _e1234 = local_54;
                                    let _e1235 = light_2;
                                    let _e1237 = total;
                                    total = (_e1237 + (_e1234 * _e1235));
                                } else {
                                    let _e1239 = light_2;
                                    let _e1240 = whole;
                                    whole = (_e1240 + _e1239);
                                    let _e1242 = light_2;
                                    let _e1243 = i_7;
                                    param_202 = _e1243;
                                    let _e1245 = settings_1[1u];
                                    param_203 = _e1245;
                                    let _e1247 = intensity_1[3u];
                                    param_204 = _e1247;
                                    let _e1248 = source_1;
                                    param_205 = _e1248.xyz;
                                    let _e1250 = p_19;
                                    param_206 = _e1250;
                                    let _e1251 = lampVisibility_u0028_i1_u003b_f1_u003b_f1_u003b_vf3_u003b_vf3_u003b((&param_202), (&param_203), (&param_204), (&param_205), (&param_206));
                                    let _e1253 = lit_3;
                                    lit_3 = (_e1253 + (_e1242 * _e1251));
                                }
                            }
                            continue;
                        } else {
                            break;
                        }
                        continuing {
                            let _e1255 = n_5;
                            n_5 = (_e1255 + 1i);
                        }
                    }
                    let _e1257 = whole;
                    if (_e1257 > 0f) {
                        let _e1259 = lit_3;
                        let _e1260 = whole;
                        let _e1262 = total;
                        total = (_e1262 * (_e1259 / _e1260));
                    }
                    let _e1264 = intensity_1;
                    let _e1267 = settings_1[2u];
                    let _e1269 = total;
                    let _e1272 = b_8;
                    let _e1273 = a_13;
                    let _e1276 = sum_2;
                    sum_2 = (_e1276 + ((((_e1264.xyz * _e1267) * _e1269) * 0.5f) * (_e1272 - _e1273)));
                    continue;
                } else {
                    break;
                }
                continuing {
                    let _e1278 = m;
                    m = (_e1278 + 1i);
                }
            }
            continue;
        } else {
            break;
        }
        continuing {
            let _e1280 = slice_1;
            slice_1 = (_e1280 + 1i);
        }
    }
    let _e1285 = unnamed_1.fogData[4i][1u];
    let _e1288 = unnamed_1.fogData[2i];
    let _e1291 = sum_2;
    return ((_e1288.xyz * _e1285) * _e1291);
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

    let _e318 = unnamed.rainMap[2i][2u];
    let _e322 = unnamed.rainMap[2i][3u];
    if ((_e318 + _e322) > 0.5f) {
        let _e325 = (*limit_4);
        return vec2<f32>(0f, _e325);
    }
    let _e330 = unnamed.weatherData[1i][3u];
    count_5 = i32(_e330);
    let _e334 = unnamed.weatherData[2i];
    let _e339 = unnamed.weatherData[3i][3u];
    slant_1 = (_e334.xy / vec2(max(_e339, 0.001f)));
    let _e343 = (*limit_4);
    span_4 = vec2<f32>(_e343, 0f);
    i_8 = 0i;
    loop {
        let _e345 = i_8;
        if (_e345 < 8i) {
            let _e347 = i_8;
            let _e348 = count_5;
            if (_e347 >= _e348) {
                break;
            }
            let _e350 = i_8;
            let _e355 = unnamed.weatherData[(4i + (2i * _e350))];
            lo_2 = _e355.xyz;
            let _e357 = i_8;
            let _e362 = unnamed.weatherData[(5i + (2i * _e357))];
            hi_2 = _e362.xyz;
            let _e365 = lo_2[1u];
            let _e367 = (*eye_7)[1u];
            h_4 = (_e365 - _e367);
            let _e369 = h_4;
            edge_3 = (0.081f + (0.03f * _e369));
            let _e373 = (*ray_15)[1u];
            wider = (-0.03f * _e373);
            let _e375 = (*eye_7);
            let _e377 = slant_1;
            let _e378 = h_4;
            q_10 = (_e375.xz - (_e377 * _e378));
            let _e381 = (*ray_15);
            let _e383 = slant_1;
            let _e385 = (*ray_15)[1u];
            turn_2 = (_e381.xz + (_e383 * _e385));
            let _e388 = q_10;
            let _e389 = lo_2;
            let _e391 = (_e388 - _e389.xz);
            let _e392 = hi_2;
            let _e394 = q_10;
            let _e395 = (_e392.xz - _e394);
            let _e401 = edge_3;
            at_11 = (vec4<f32>(_e391.x, _e391.y, _e395.x, _e395.y) + vec4(_e401));
            let _e404 = turn_2;
            let _e405 = turn_2;
            let _e406 = -(_e405);
            let _e412 = wider;
            by = (vec4<f32>(_e404.x, _e404.y, _e406.x, _e406.y) + vec4(_e412));
            let _e415 = (*limit_4);
            part_3 = vec2<f32>(0f, _e415);
            let _e418 = (*ray_15)[1u];
            if (abs(_e418) > 0.000001f) {
                let _e422 = (*ray_15)[1u];
                if (_e422 > 0f) {
                    let _e424 = (*limit_4);
                    let _e425 = h_4;
                    let _e427 = (*ray_15)[1u];
                    local_55 = vec2<f32>(0f, min(_e424, (_e425 / _e427)));
                } else {
                    let _e431 = h_4;
                    let _e433 = (*ray_15)[1u];
                    let _e436 = (*limit_4);
                    local_55 = vec2<f32>(max(0f, (_e431 / _e433)), _e436);
                }
                let _e438 = local_55;
                part_3 = _e438;
            } else {
                let _e439 = h_4;
                if (_e439 < 0f) {
                    continue;
                }
            }
            k_5 = 0i;
            loop {
                let _e441 = k_5;
                if (_e441 < 4i) {
                    let _e443 = k_5;
                    let _e445 = by[_e443];
                    if (abs(_e445) > 0.000001f) {
                        let _e448 = k_5;
                        let _e450 = by[_e448];
                        if (_e450 > 0f) {
                            let _e453 = part_3[0u];
                            let _e454 = k_5;
                            let _e456 = at_11[_e454];
                            let _e458 = k_5;
                            let _e460 = by[_e458];
                            let _e464 = part_3[1u];
                            local_56 = vec2<f32>(max(_e453, (-(_e456) / _e460)), _e464);
                        } else {
                            let _e467 = part_3[0u];
                            let _e469 = part_3[1u];
                            let _e470 = k_5;
                            let _e472 = at_11[_e470];
                            let _e474 = k_5;
                            let _e476 = by[_e474];
                            local_56 = vec2<f32>(_e467, min(_e469, (-(_e472) / _e476)));
                        }
                        let _e480 = local_56;
                        part_3 = _e480;
                    } else {
                        let _e481 = k_5;
                        let _e483 = at_11[_e481];
                        if (_e483 < 0f) {
                            part_3[1u] = 0f;
                        }
                    }
                    continue;
                } else {
                    break;
                }
                continuing {
                    let _e486 = k_5;
                    k_5 = (_e486 + 1i);
                }
            }
            let _e489 = part_3[1u];
            let _e491 = part_3[0u];
            if (_e489 > _e491) {
                let _e494 = span_4[0u];
                let _e496 = part_3[0u];
                let _e499 = span_4[1u];
                let _e501 = part_3[1u];
                span_4 = vec2<f32>(min(_e494, _e496), max(_e499, _e501));
            }
            continue;
        } else {
            break;
        }
        continuing {
            let _e504 = i_8;
            i_8 = (_e504 + 1i);
        }
    }
    let _e506 = span_4;
    return _e506;
}

fn march_u0028_vf3_u003b_vf3_u003b_vf3_u003b_f1_u003b_i1_u003b_f1_u003b_vi2_u003b_vf3_u003b_f1_u003b(eye_8: ptr<function, vec3<f32>>, ray_16: ptr<function, vec3<f32>>, l_4: ptr<function, vec3<f32>>, limit_5: ptr<function, f32>, steps_1: ptr<function, i32>, offset_3: ptr<function, f32>, tile_4: ptr<function, vec2<i32>>, scattered_1: ptr<function, vec3<f32>>, transmittance: ptr<function, f32>) {
    var time_3: f32;
    var g_6: f32;
    var volumes_1: i32;
    var clouds_2: bool;
    var sunPhase: f32;
    var local_57: f32;
    var param_207: f32;
    var param_208: f32;
    var sunlit: bool;
    var rainHaze_1: f32;
    var snowHaze_1: f32;
    var lamps: bool;
    var halos: bool;
    var cover_4: vec2<f32>;
    var local_58: vec2<f32>;
    var param_209: vec3<f32>;
    var param_210: vec3<f32>;
    var param_211: f32;
    var haze: f32;
    var param_212: vec3<f32>;
    var param_213: vec3<f32>;
    var param_214: f32;
    var param_215: vec3<f32>;
    var param_216: vec3<f32>;
    var param_217: f32;
    var param_218: f32;
    var param_219: vec2<i32>;
    var param_220: f32;
    var param_221: f32;
    var param_222: vec2<f32>;
    var param_223: vec4<f32>;
    var param_224: vec4<f32>;
    var span_5: vec2<f32>;
    var param_225: vec3<f32>;
    var param_226: vec3<f32>;
    var param_227: f32;
    var param_228: i32;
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
    var p_20: vec3<f32>;
    var fog_1: f32;
    var base: f32;
    var open_1: bool;
    var local_62: f32;
    var param_229: vec3<f32>;
    var param_230: i32;
    var local_63: f32;
    var param_231: vec3<f32>;
    var param_232: i32;
    var param_233: vec3<f32>;
    var extinction: f32;
    var smoke: vec3<f32>;
    var v_5: i32;
    var density_4: f32;
    var param_234: i32;
    var param_235: vec3<f32>;
    var param_236: f32;
    var material: vec4<f32>;
    var sun_2: f32;
    var local_64: f32;
    var param_237: vec3<f32>;
    var param_238: vec3<f32>;
    var param_239: vec3<f32>;
    var param_240: vec3<f32>;
    var param_241: vec4<f32>;
    var param_242: vec4<f32>;
    var light_3: vec3<f32>;
    var source_2: vec3<f32>;
    var param_243: vec3<f32>;
    var param_244: f32;
    var param_245: vec2<i32>;
    var param_246: vec3<f32>;
    var param_247: f32;
    var fade: f32;
    var passed: vec4<f32>;
    var param_248: vec3<f32>;
    var param_249: vec3<f32>;
    var param_250: f32;
    var param_251: f32;
    var param_252: vec2<i32>;
    var param_253: f32;
    var param_254: f32;
    var param_255: vec2<f32>;
    var param_256: vec4<f32>;
    var param_257: vec4<f32>;
    var phi_5797_: bool;
    var phi_5829_: bool;
    var phi_5847_: bool;
    var phi_5862_: bool;
    var phi_5892_: bool;
    var phi_5900_: bool;
    var phi_6155_: bool;
    var phi_6320_: bool;

    let _e408 = unnamed_1.fogData[0i][3u];
    time_3 = _e408;
    let _e412 = unnamed_1.fogData[3i][2u];
    g_6 = _e412;
    let _e416 = unnamed_1.fogData[5i][3u];
    volumes_1 = i32(_e416);
    let _e421 = unnamed_1.fogData[6i][1u];
    let _e422 = (_e421 > 0f);
    phi_5797_ = _e422;
    if _e422 {
        let _e426 = unnamed_1.fogData[7i][3u];
        phi_5797_ = (_e426 > 0f);
    }
    let _e429 = phi_5797_;
    clouds_2 = _e429;
    let _e430 = (*l_4);
    let _e431 = (*l_4);
    if (dot(_e430, _e431) > 0f) {
        let _e437 = unnamed_1.fogData[4i][0u];
        local_57 = _e437;
    } else {
        local_57 = 0f;
    }
    let _e438 = local_57;
    let _e440 = (*ray_16);
    let _e441 = (*l_4);
    let _e443 = g_6;
    param_207 = _e443;
    param_208 = dot(_e440, _e441);
    let _e444 = phase_u0028_f1_u003b_f1_u003b((&param_207), (&param_208));
    sunPhase = ((3.1415927f * _e438) * _e444);
    let _e446 = sunPhase;
    let _e447 = (_e446 > 0f);
    phi_5829_ = _e447;
    if _e447 {
        let _e450 = unnamed_1.fogData[48i];
        phi_5829_ = any((_e450.xyz > vec3<f32>(0f, 0f, 0f)));
    }
    let _e455 = phi_5829_;
    sunlit = _e455;
    let _e459 = unnamed.weatherData[0i][3u];
    rainHaze_1 = (0.012f * _e459);
    let _e464 = unnamed.weatherData[2i][2u];
    snowHaze_1 = (0.03f * _e464);
    let _e469 = unnamed_1.fogData[4i][1u];
    let _e470 = (_e469 > 0f);
    phi_5847_ = _e470;
    if _e470 {
        let _e474 = unnamed.localLights[0i][0u];
        phi_5847_ = (_e474 > 0.5f);
    }
    let _e477 = phi_5847_;
    lamps = _e477;
    let _e478 = lamps;
    phi_5862_ = _e478;
    if _e478 {
        let _e482 = unnamed_1.fogData[2i][3u];
        let _e483 = rainHaze_1;
        let _e485 = snowHaze_1;
        let _e490 = unnamed_1.fogData[54i][2u];
        phi_5862_ = ((((_e482 + _e483) + _e485) + _e490) > 0f);
    }
    let _e494 = phi_5862_;
    halos = _e494;
    let _e495 = rainHaze_1;
    let _e496 = snowHaze_1;
    if ((_e495 + _e496) > 0f) {
        let _e499 = (*eye_8);
        param_209 = _e499;
        let _e500 = (*ray_16);
        param_210 = _e500;
        let _e501 = (*limit_5);
        param_211 = _e501;
        let _e502 = coverSpan_u0028_vf3_u003b_vf3_u003b_f1_u003b((&param_209), (&param_210), (&param_211));
        local_58 = _e502;
    } else {
        let _e503 = (*limit_5);
        local_58 = vec2<f32>(_e503, 0f);
    }
    let _e505 = local_58;
    cover_4 = _e505;
    let _e506 = sunlit;
    let _e508 = volumes_1;
    let _e510 = (!(_e506) && (_e508 == 0i));
    phi_5892_ = _e510;
    if _e510 {
        let _e514 = unnamed_1.fogData[54i][2u];
        phi_5892_ = (_e514 <= 0f);
    }
    let _e517 = phi_5892_;
    phi_5900_ = _e517;
    if _e517 {
        let _e519 = cover_4[1u];
        let _e521 = cover_4[0u];
        phi_5900_ = (_e519 <= _e521);
    }
    let _e524 = phi_5900_;
    if _e524 {
        let _e525 = rainHaze_1;
        let _e526 = snowHaze_1;
        haze = (_e525 + _e526);
        let _e528 = (*eye_8);
        param_212 = _e528;
        let _e529 = (*ray_16);
        param_213 = _e529;
        let _e530 = (*limit_5);
        param_214 = _e530;
        let _e531 = fogDepth_u0028_vf3_u003b_vf3_u003b_f1_u003b((&param_212), (&param_213), (&param_214));
        let _e533 = haze;
        let _e534 = (*limit_5);
        (*transmittance) = exp((-(_e531) - (_e533 * _e534)));
        let _e540 = unnamed_1.fogData[2i];
        let _e544 = unnamed_1.fogData[5i];
        let _e547 = (*transmittance);
        (*scattered_1) = ((_e540.xyz * _e544.xyz) * (1f - _e547));
        let _e550 = halos;
        if _e550 {
            let _e551 = haze;
            let _e552 = (*limit_5);
            let _e555 = haze;
            let _e556 = (*limit_5);
            let _e559 = (*eye_8);
            param_215 = _e559;
            let _e560 = (*ray_16);
            param_216 = _e560;
            let _e561 = (*limit_5);
            param_217 = _e561;
            let _e562 = (*offset_3);
            param_218 = _e562;
            let _e563 = (*tile_4);
            param_219 = _e563;
            let _e564 = rainHaze_1;
            param_220 = _e564;
            let _e565 = snowHaze_1;
            param_221 = _e565;
            let _e566 = cover_4;
            param_222 = _e566;
            param_223 = (vec4<f32>(0.125f, 0.25f, 0.375f, 0.5f) * (_e551 * _e552));
            param_224 = (vec4<f32>(0.625f, 0.75f, 0.875f, 1f) * (_e555 * _e556));
            let _e567 = lampGlow_u0028_vf3_u003b_vf3_u003b_f1_u003b_f1_u003b_vi2_u003b_f1_u003b_f1_u003b_vf2_u003b_vf4_u003b_vf4_u003b((&param_215), (&param_216), (&param_217), (&param_218), (&param_219), (&param_220), (&param_221), (&param_222), (&param_223), (&param_224));
            let _e568 = (*scattered_1);
            (*scattered_1) = (_e568 + _e567);
        }
        return;
    }
    let _e570 = (*eye_8);
    param_225 = _e570;
    let _e571 = (*ray_16);
    param_226 = _e571;
    let _e572 = (*limit_5);
    param_227 = _e572;
    let _e573 = volumes_1;
    param_228 = _e573;
    let _e574 = boxSpan_u0028_vf3_u003b_vf3_u003b_f1_u003b_i1_u003b((&param_225), (&param_226), (&param_227), (&param_228));
    span_5 = _e574;
    let _e575 = (*limit_5);
    let _e576 = (*steps_1);
    even_1 = (_e575 / f32(_e576));
    let _e580 = span_5[1u];
    let _e582 = span_5[0u];
    crossed = max((_e580 - _e582), 0f);
    let _e585 = crossed;
    let _e586 = (*limit_5);
    let _e590 = crossed;
    let _e592 = crossed;
    let _e593 = even_1;
    extra = (((0.5f * (1f - (_e585 / _e586))) * _e590) / (_e592 + _e593));
    let _e596 = extra;
    let _e598 = (*limit_5);
    sparse = ((1f - _e596) / _e598);
    let _e600 = crossed;
    if (_e600 > 0f) {
        let _e602 = sparse;
        let _e603 = extra;
        let _e604 = crossed;
        local_59 = (_e602 + (_e603 / _e604));
    } else {
        let _e607 = sparse;
        local_59 = _e607;
    }
    let _e608 = local_59;
    dense = _e608;
    let _e609 = crossed;
    if (_e609 > 0f) {
        let _e612 = span_5[0u];
        let _e613 = sparse;
        local_60 = (_e612 * _e613);
    } else {
        local_60 = 2f;
    }
    let _e615 = local_60;
    enter_1 = _e615;
    let _e616 = enter_1;
    let _e617 = crossed;
    let _e618 = dense;
    leave = (_e616 + (_e617 * _e618));
    (*scattered_1) = vec3<f32>(0f, 0f, 0f);
    (*transmittance) = 1f;
    early_1 = vec4<f32>(0f, 0f, 0f, 0f);
    late_1 = vec4<f32>(0f, 0f, 0f, 0f);
    thicker_1 = 0f;
    k_6 = 0i;
    loop {
        let _e621 = k_6;
        if (_e621 < 256i) {
            let _e623 = k_6;
            let _e624 = (*steps_1);
            if (_e623 >= _e624) {
                break;
            }
            let _e626 = k_6;
            let _e628 = (*offset_3);
            let _e630 = (*steps_1);
            share_3 = ((f32(_e626) + _e628) / f32(_e630));
            let _e633 = share_3;
            let _e634 = sparse;
            t_7 = (_e633 / _e634);
            let _e636 = even_1;
            dt_1 = _e636;
            let _e637 = extra;
            if (_e637 > 0f) {
                let _e639 = share_3;
                let _e640 = enter_1;
                let _e642 = share_3;
                let _e643 = leave;
                within = ((_e639 >= _e640) && (_e642 < _e643));
                let _e646 = share_3;
                let _e647 = enter_1;
                if (_e646 >= _e647) {
                    let _e649 = within;
                    if _e649 {
                        let _e651 = span_5[0u];
                        let _e652 = share_3;
                        let _e653 = enter_1;
                        let _e655 = dense;
                        local_61 = (_e651 + ((_e652 - _e653) / _e655));
                    } else {
                        let _e659 = span_5[1u];
                        let _e660 = share_3;
                        let _e661 = leave;
                        let _e663 = sparse;
                        local_61 = (_e659 + ((_e660 - _e661) / _e663));
                    }
                    let _e666 = local_61;
                    t_7 = _e666;
                }
                let _e667 = (*steps_1);
                let _e669 = within;
                let _e670 = dense;
                let _e671 = sparse;
                dt_1 = (1f / (f32(_e667) * select(_e671, _e670, _e669)));
            }
            let _e675 = (*eye_8);
            let _e676 = (*ray_16);
            let _e677 = t_7;
            p_20 = (_e675 + (_e676 * _e677));
            let _e683 = unnamed_1.fogData[2i][3u];
            let _e687 = unnamed_1.fogData[3i][1u];
            let _e690 = p_20[1u];
            let _e694 = unnamed_1.fogData[3i][0u];
            fog_1 = (_e683 * exp((-(_e687) * max((_e690 - _e694), 0f))));
            let _e700 = fog_1;
            base = _e700;
            let _e701 = t_7;
            let _e703 = cover_4[0u];
            let _e704 = (_e701 < _e703);
            phi_6155_ = _e704;
            if !(_e704) {
                let _e706 = t_7;
                let _e708 = cover_4[1u];
                phi_6155_ = (_e706 > _e708);
            }
            let _e711 = phi_6155_;
            open_1 = _e711;
            let _e712 = rainHaze_1;
            if (_e712 > 0f) {
                let _e714 = open_1;
                if _e714 {
                    let _e715 = rainHaze_1;
                    local_62 = _e715;
                } else {
                    let _e716 = rainHaze_1;
                    let _e717 = p_20;
                    param_229 = _e717;
                    param_230 = 0i;
                    let _e718 = airCover_u0028_vf3_u003b_i1_u003b((&param_229), (&param_230));
                    local_62 = (_e716 * (1f - _e718));
                }
                let _e721 = local_62;
                let _e722 = fog_1;
                fog_1 = (_e722 + _e721);
            }
            let _e724 = snowHaze_1;
            if (_e724 > 0f) {
                let _e726 = open_1;
                if _e726 {
                    let _e727 = snowHaze_1;
                    local_63 = _e727;
                } else {
                    let _e728 = snowHaze_1;
                    let _e729 = p_20;
                    param_231 = _e729;
                    param_232 = 1i;
                    let _e730 = airCover_u0028_vf3_u003b_i1_u003b((&param_231), (&param_232));
                    local_63 = (_e728 * (1f - _e730));
                }
                let _e733 = local_63;
                let _e734 = fog_1;
                fog_1 = (_e734 + _e733);
            }
            let _e736 = p_20;
            param_233 = _e736;
            let _e737 = mistDensity_u0028_vf3_u003b((&param_233));
            let _e738 = fog_1;
            fog_1 = (_e738 + _e737);
            let _e740 = fog_1;
            extinction = _e740;
            smoke = vec3<f32>(0f, 0f, 0f);
            v_5 = 0i;
            loop {
                let _e741 = v_5;
                if (_e741 < 8i) {
                    let _e743 = v_5;
                    let _e744 = volumes_1;
                    if (_e743 >= _e744) {
                        break;
                    }
                    let _e746 = v_5;
                    param_234 = _e746;
                    let _e747 = p_20;
                    param_235 = _e747;
                    let _e748 = time_3;
                    param_236 = _e748;
                    let _e749 = volumeDensity_u0028_i1_u003b_vf3_u003b_f1_u003b((&param_234), (&param_235), (&param_236));
                    density_4 = _e749;
                    let _e750 = density_4;
                    if (_e750 <= 0f) {
                        continue;
                    }
                    let _e752 = v_5;
                    let _e758 = unnamed_1.fogData[((8i + (5i * _e752)) + 1i)];
                    material = _e758;
                    let _e759 = density_4;
                    let _e760 = extinction;
                    extinction = (_e760 + _e759);
                    let _e762 = material;
                    let _e764 = density_4;
                    let _e766 = smoke;
                    smoke = (_e766 + (_e762.xyz * _e764));
                    continue;
                } else {
                    break;
                }
                continuing {
                    let _e768 = v_5;
                    v_5 = (_e768 + 1i);
                }
            }
            let _e770 = extinction;
            if (_e770 <= 0.0000001f) {
                continue;
            }
            let _e772 = sunlit;
            if _e772 {
                let _e773 = p_20;
                param_237 = _e773;
                let _e774 = sunShadow_u0028_vf3_u003b((&param_237));
                local_64 = _e774;
            } else {
                local_64 = 0f;
            }
            let _e775 = local_64;
            sun_2 = _e775;
            let _e776 = sun_2;
            if (_e776 > 0f) {
                let _e778 = p_20;
                param_238 = _e778;
                let _e779 = smokeSun_u0028_vf3_u003b((&param_238));
                let _e780 = sun_2;
                sun_2 = (_e780 * _e779);
            }
            let _e782 = clouds_2;
            let _e783 = sun_2;
            if (_e782 && (_e783 > 0f)) {
                let _e786 = p_20;
                param_239 = _e786;
                let _e787 = (*l_4);
                param_240 = _e787;
                let _e789 = unnamed.cloudLayer;
                param_241 = _e789;
                let _e791 = unnamed.cloudMap;
                param_242 = _e791;
                let _e792 = cloudShadow_u0028_vf3_u003b_vf3_u003b_vf4_u003b_vf4_u003b((&param_239), (&param_240), (&param_241), (&param_242));
                let _e793 = sun_2;
                sun_2 = (_e793 * _e792);
            }
            let _e795 = sunPhase;
            let _e796 = sun_2;
            let _e800 = unnamed_1.fogData[48i];
            let _e805 = unnamed_1.fogData[5i];
            light_3 = ((_e800.xyz * (_e795 * _e796)) + _e805.xyz);
            let _e810 = unnamed_1.fogData[2i];
            let _e812 = fog_1;
            let _e814 = smoke;
            let _e816 = light_3;
            source_2 = (((_e810.xyz * _e812) + _e814) * _e816);
            let _e818 = lamps;
            phi_6320_ = _e818;
            if _e818 {
                let _e819 = smoke;
                phi_6320_ = any((_e819 > vec3<f32>(0f, 0f, 0f)));
            }
            let _e823 = phi_6320_;
            if _e823 {
                let _e824 = smoke;
                let _e828 = unnamed_1.fogData[4i][1u];
                let _e830 = p_20;
                param_243 = _e830;
                let _e831 = t_7;
                param_244 = _e831;
                let _e832 = (*tile_4);
                param_245 = _e832;
                let _e833 = (*ray_16);
                param_246 = _e833;
                let _e834 = g_6;
                param_247 = _e834;
                let _e835 = localScatter_u0028_vf3_u003b_f1_u003b_vi2_u003b_vf3_u003b_f1_u003b((&param_243), (&param_244), (&param_245), (&param_246), (&param_247));
                let _e837 = source_2;
                source_2 = (_e837 + ((_e824 * _e828) * _e835));
            }
            let _e839 = extinction;
            let _e841 = dt_1;
            fade = exp((-(_e839) * _e841));
            let _e844 = (*transmittance);
            let _e845 = source_2;
            let _e847 = fade;
            let _e850 = extinction;
            let _e853 = (*scattered_1);
            (*scattered_1) = (_e853 + (((_e845 * _e844) * (1f - _e847)) / vec3(_e850)));
            let _e855 = fade;
            let _e856 = (*transmittance);
            (*transmittance) = (_e856 * _e855);
            let _e858 = extinction;
            let _e859 = base;
            let _e861 = dt_1;
            let _e863 = thicker_1;
            thicker_1 = (_e863 + ((_e858 - _e859) * _e861));
            let _e865 = t_7;
            let _e866 = dt_1;
            passed = vec4((_e865 + (0.5f * _e866)));
            let _e870 = early_1;
            let _e871 = thicker_1;
            let _e873 = (*limit_5);
            let _e875 = passed;
            early_1 = select(_e870, vec4(_e871), ((vec4<f32>(0.125f, 0.25f, 0.375f, 0.5f) * _e873) >= _e875));
            let _e878 = late_1;
            let _e879 = thicker_1;
            let _e881 = (*limit_5);
            let _e883 = passed;
            late_1 = select(_e878, vec4(_e879), ((vec4<f32>(0.625f, 0.75f, 0.875f, 2f) * _e881) >= _e883));
            continue;
        } else {
            break;
        }
        continuing {
            let _e886 = k_6;
            k_6 = (_e886 + 1i);
        }
    }
    let _e888 = halos;
    if _e888 {
        let _e889 = (*eye_8);
        param_248 = _e889;
        let _e890 = (*ray_16);
        param_249 = _e890;
        let _e891 = (*limit_5);
        param_250 = _e891;
        let _e892 = (*offset_3);
        param_251 = _e892;
        let _e893 = (*tile_4);
        param_252 = _e893;
        let _e894 = rainHaze_1;
        param_253 = _e894;
        let _e895 = snowHaze_1;
        param_254 = _e895;
        let _e896 = cover_4;
        param_255 = _e896;
        let _e897 = early_1;
        param_256 = _e897;
        let _e898 = late_1;
        param_257 = _e898;
        let _e899 = lampGlow_u0028_vf3_u003b_vf3_u003b_f1_u003b_f1_u003b_vi2_u003b_f1_u003b_f1_u003b_vf2_u003b_vf4_u003b_vf4_u003b((&param_248), (&param_249), (&param_250), (&param_251), (&param_252), (&param_253), (&param_254), (&param_255), (&param_256), (&param_257));
        let _e900 = (*scattered_1);
        (*scattered_1) = (_e900 + _e899);
    }
    return;
}

fn sameBoxes_u0028_vf3_u003b_vf3_u003b_f1_u003b_vf4_u003b(eye_9: ptr<function, vec3<f32>>, ray_17: ptr<function, vec3<f32>>, limit_6: ptr<function, f32>, other_1: ptr<function, vec4<f32>>) -> bool {
    var volumes_2: i32;
    var v_6: i32;
    var a_14: vec2<f32>;
    var param_258: i32;
    var param_259: vec3<f32>;
    var param_260: vec3<f32>;
    var param_261: f32;
    var b_9: vec2<f32>;
    var param_262: i32;
    var param_263: vec3<f32>;
    var param_264: vec3<f32>;
    var param_265: f32;
    var phi_6563_: bool;
    var phi_6580_: bool;

    let _e314 = unnamed_1.fogData[5i][3u];
    volumes_2 = i32(_e314);
    v_6 = 0i;
    loop {
        let _e316 = v_6;
        if (_e316 < 8i) {
            let _e318 = v_6;
            let _e319 = volumes_2;
            if (_e318 >= _e319) {
                break;
            }
            let _e321 = v_6;
            let _e328 = unnamed_1.fogData[((8i + (5i * _e321)) + 4i)][0u];
            if (_e328 <= 0f) {
                continue;
            }
            let _e330 = v_6;
            param_258 = _e330;
            let _e331 = (*eye_9);
            param_259 = _e331;
            let _e332 = (*ray_17);
            param_260 = _e332;
            let _e333 = (*limit_6);
            param_261 = _e333;
            let _e334 = boxPart_u0028_i1_u003b_vf3_u003b_vf3_u003b_f1_u003b((&param_258), (&param_259), (&param_260), (&param_261));
            a_14 = _e334;
            let _e335 = v_6;
            param_262 = _e335;
            let _e336 = (*eye_9);
            param_263 = _e336;
            let _e337 = (*other_1);
            param_264 = _e337.xyz;
            let _e340 = (*other_1)[3u];
            param_265 = _e340;
            let _e341 = boxPart_u0028_i1_u003b_vf3_u003b_vf3_u003b_f1_u003b((&param_262), (&param_263), (&param_264), (&param_265));
            b_9 = _e341;
            let _e343 = a_14[1u];
            let _e345 = a_14[0u];
            let _e346 = (_e343 <= _e345);
            phi_6563_ = _e346;
            if _e346 {
                let _e348 = b_9[1u];
                let _e350 = b_9[0u];
                phi_6563_ = (_e348 <= _e350);
            }
            let _e353 = phi_6563_;
            if _e353 {
                continue;
            }
            let _e355 = a_14[1u];
            let _e357 = a_14[0u];
            let _e358 = (_e355 <= _e357);
            phi_6580_ = _e358;
            if !(_e358) {
                let _e361 = b_9[1u];
                let _e363 = b_9[0u];
                phi_6580_ = (_e361 <= _e363);
            }
            let _e366 = phi_6580_;
            if _e366 {
                return false;
            }
            let _e368 = a_14[0u];
            let _e370 = b_9[0u];
            let _e374 = a_14[1u];
            let _e376 = b_9[1u];
            let _e380 = v_6;
            let _e387 = unnamed_1.fogData[((8i + (5i * _e380)) + 1i)][3u];
            if ((max(abs((_e368 - _e370)), abs((_e374 - _e376))) * _e387) > 0.05f) {
                return false;
            }
            continue;
        } else {
            break;
        }
        continuing {
            let _e390 = v_6;
            v_6 = (_e390 + 1i);
        }
    }
    return true;
}

fn densest_u0028_vf3_u003b_vf3_u003b_f1_u003b_f1_u003b(eye_10: ptr<function, vec3<f32>>, ray_18: ptr<function, vec3<f32>>, near_2: ptr<function, f32>, far_2: ptr<function, f32>) -> f32 {
    var low_3: f32;
    var sum_3: f32;
    var k_7: i32;
    var p_21: vec3<f32>;
    var here_2: vec2<f32>;
    var param_266: vec2<f32>;
    var volumes_3: i32;
    var v_7: i32;
    var part_4: vec2<f32>;
    var param_267: i32;
    var param_268: vec3<f32>;
    var param_269: vec3<f32>;
    var param_270: f32;
    var sphere_1: vec4<f32>;
    var local_65: vec3<f32>;
    var middle_2: f32;
    var r2_3: f32;
    var inside_5: f32;
    var reach_2: f32;
    var depth_4: f32;
    var phi_6700_: bool;
    var phi_6822_: bool;

    let _e320 = (*eye_10)[1u];
    let _e322 = (*ray_18)[1u];
    let _e323 = (*near_2);
    let _e327 = (*eye_10)[1u];
    let _e329 = (*ray_18)[1u];
    let _e330 = (*far_2);
    low_3 = min((_e320 + (_e322 * _e323)), (_e327 + (_e329 * _e330)));
    let _e337 = unnamed_1.fogData[2i][3u];
    let _e341 = unnamed_1.fogData[3i][1u];
    let _e343 = low_3;
    let _e347 = unnamed_1.fogData[3i][0u];
    let _e356 = unnamed.weatherData[0i][3u];
    let _e362 = unnamed.weatherData[2i][2u];
    sum_3 = (((_e337 * exp((-(_e341) * max((_e343 - _e347), 0f)))) + (0.012f * _e356)) + (0.03f * _e362));
    let _e368 = unnamed_1.fogData[54i][2u];
    if (_e368 > 0f) {
        k_7 = 0i;
        loop {
            let _e370 = k_7;
            if (_e370 < 3i) {
                let _e372 = (*eye_10);
                let _e373 = (*ray_18);
                let _e374 = (*near_2);
                let _e375 = (*far_2);
                let _e376 = k_7;
                p_21 = (_e372 + (_e373 * mix(_e374, _e375, (0.5f * f32(_e376)))));
                let _e382 = p_21;
                param_266 = _e382.xz;
                let _e384 = mistAt_u0028_vf2_u003b((&param_266));
                here_2 = _e384;
                let _e386 = here_2[1u];
                let _e387 = (_e386 > 0f);
                phi_6700_ = _e387;
                if _e387 {
                    let _e389 = p_21[1u];
                    let _e391 = here_2[0u];
                    let _e395 = unnamed_1.fogData[54i][0u];
                    let _e400 = unnamed_1.fogData[54i][3u];
                    let _e404 = unnamed_1.fogData[54i][1u];
                    phi_6700_ = (_e389 < ((_e391 + _e395) + (_e400 * _e404)));
                }
                let _e409 = phi_6700_;
                if _e409 {
                    let _e413 = unnamed_1.fogData[54i][2u];
                    let _e414 = sum_3;
                    sum_3 = (_e414 + _e413);
                    break;
                }
                continue;
            } else {
                break;
            }
            continuing {
                let _e416 = k_7;
                k_7 = (_e416 + 1i);
            }
        }
    }
    let _e421 = unnamed_1.fogData[5i][3u];
    volumes_3 = i32(_e421);
    v_7 = 0i;
    loop {
        let _e423 = v_7;
        if (_e423 < 8i) {
            let _e425 = v_7;
            let _e426 = volumes_3;
            if (_e425 >= _e426) {
                break;
            }
            let _e428 = v_7;
            let _e435 = unnamed_1.fogData[((8i + (5i * _e428)) + 4i)][0u];
            if (_e435 > 0f) {
                let _e437 = v_7;
                param_267 = _e437;
                let _e438 = (*eye_10);
                param_268 = _e438;
                let _e439 = (*ray_18);
                param_269 = _e439;
                let _e440 = (*far_2);
                param_270 = _e440;
                let _e441 = boxPart_u0028_i1_u003b_vf3_u003b_vf3_u003b_f1_u003b((&param_267), (&param_268), (&param_269), (&param_270));
                part_4 = _e441;
                let _e443 = part_4[1u];
                let _e445 = part_4[0u];
                let _e446 = (*near_2);
                if (_e443 > max(_e445, _e446)) {
                    let _e449 = v_7;
                    let _e456 = unnamed_1.fogData[((8i + (5i * _e449)) + 1i)][3u];
                    let _e458 = sum_3;
                    sum_3 = (_e458 + (1.7f * _e456));
                }
                continue;
            }
            let _e460 = v_7;
            let _e466 = unnamed_1.fogData[((8i + (5i * _e460)) + 0i)];
            sphere_1 = _e466;
            let _e467 = sphere_1;
            let _e469 = (*eye_10);
            local_65 = (_e467.xyz - _e469);
            let _e471 = local_65;
            let _e472 = (*ray_18);
            middle_2 = dot(_e471, _e472);
            let _e475 = sphere_1[3u];
            let _e477 = sphere_1[3u];
            r2_3 = (_e475 * _e477);
            let _e479 = r2_3;
            let _e480 = local_65;
            let _e481 = local_65;
            let _e483 = middle_2;
            let _e484 = middle_2;
            inside_5 = (_e479 - (dot(_e480, _e481) - (_e483 * _e484)));
            let _e488 = inside_5;
            if (_e488 <= 0f) {
                continue;
            }
            let _e490 = inside_5;
            reach_2 = sqrt(_e490);
            let _e492 = inside_5;
            let _e493 = r2_3;
            depth_4 = (_e492 / _e493);
            let _e495 = middle_2;
            let _e496 = reach_2;
            let _e498 = (*far_2);
            let _e499 = ((_e495 - _e496) < _e498);
            phi_6822_ = _e499;
            if _e499 {
                let _e500 = middle_2;
                let _e501 = reach_2;
                let _e503 = (*near_2);
                phi_6822_ = ((_e500 + _e501) > _e503);
            }
            let _e506 = phi_6822_;
            if _e506 {
                let _e507 = depth_4;
                let _e509 = depth_4;
                let _e511 = v_7;
                let _e518 = unnamed_1.fogData[((8i + (5i * _e511)) + 1i)][3u];
                let _e520 = sum_3;
                sum_3 = (_e520 + (((1.7f * _e507) * _e509) * _e518));
            }
            continue;
        } else {
            break;
        }
        continuing {
            let _e522 = v_7;
            v_7 = (_e522 + 1i);
        }
    }
    let _e524 = sum_3;
    return _e524;
}

fn ndcAt_u0028_vf2_u003b_vi2_u003b(position_1: ptr<function, vec2<f32>>, size_7: ptr<function, vec2<i32>>) -> vec2<f32> {
    var ndc: vec2<f32>;

    let _e298 = (*position_1);
    let _e299 = (*size_7);
    ndc = (((_e298 / vec2<f32>(_e299)) * 2f) - vec2(1f));
    let _e306 = ndc[1u];
    ndc[1u] = -(_e306);
    let _e309 = ndc;
    return _e309;
}

fn marchedRay_u0028_vi2_u003b_vi2_u003b(at_12: ptr<function, vec2<i32>>, size_8: ptr<function, vec2<i32>>) -> vec4<f32> {
    var texel_5: vec2<i32>;
    var hit: vec4<f32>;
    var param_271: vec2<f32>;
    var param_272: vec2<i32>;
    var path: vec3<f32>;
    var dist_1: f32;
    var local_66: vec4<f32>;

    let _e304 = (*at_12);
    texel_5 = (vec2(2i) * _e304);
    let _e309 = unnamed_1.fogMatrices[0i];
    let _e310 = texel_5;
    param_271 = (vec2<f32>(_e310) + vec2(1f));
    let _e314 = (*size_8);
    param_272 = _e314;
    let _e315 = ndcAt_u0028_vf2_u003b_vi2_u003b((&param_271), (&param_272));
    let _e316 = texel_5;
    let _e317 = textureLoad(sceneDepthTexture, _e316, 0i);
    hit = (_e309 * vec4<f32>(_e315.x, _e315.y, _e317.x, 1f));
    let _e323 = hit;
    let _e326 = hit[3u];
    let _e331 = unnamed_1.fogData[0i];
    path = ((_e323.xyz / vec3(_e326)) - _e331.xyz);
    let _e334 = path;
    dist_1 = length(_e334);
    let _e336 = dist_1;
    let _e338 = dist_1;
    if ((_e336 > 0.00001f) && (_e338 < 1000000000000000000000000000000f)) {
        let _e341 = path;
        let _e342 = dist_1;
        let _e344 = (_e341 / vec3(_e342));
        let _e345 = dist_1;
        let _e349 = unnamed_1.fogData[3i][3u];
        local_66 = vec4<f32>(_e344.x, _e344.y, _e344.z, min(_e345, _e349));
    } else {
        local_66 = vec4<f32>(0f, 0f, 0f, 0f);
    }
    let _e355 = local_66;
    return _e355;
}

fn spline_u0028_f1_u003b(f_8: ptr<function, f32>) -> vec4<f32> {
    var g_7: f32;
    var f2_: f32;
    var g2_: f32;

    let _e299 = (*f_8);
    g_7 = (1f - _e299);
    let _e301 = (*f_8);
    let _e302 = (*f_8);
    f2_ = (_e301 * _e302);
    let _e304 = g_7;
    let _e305 = g_7;
    g2_ = (_e304 * _e305);
    let _e307 = g2_;
    let _e308 = g_7;
    let _e310 = f2_;
    let _e312 = (*f_8);
    let _e316 = g2_;
    let _e318 = g_7;
    let _e322 = f2_;
    let _e323 = (*f_8);
    return (vec4<f32>((_e307 * _e308), (4f - ((3f * _e310) * (2f - _e312))), (4f - ((3f * _e316) * (2f - _e318))), (_e322 * _e323)) / vec4(6f));
}

fn blendWide_u0028_vi2_u003b_vi2_u003b_vf3_u003b_vf3_u003b_f1_u003b_vf4_u003b(texel_6: ptr<function, vec2<i32>>, size_9: ptr<function, vec2<i32>>, eye_11: ptr<function, vec3<f32>>, ray_19: ptr<function, vec3<f32>>, limit_7: ptr<function, f32>, fog_2: ptr<function, vec4<f32>>) -> bool {
    var last_2: vec2<i32>;
    var first_6: vec2<i32>;
    var f_9: vec2<f32>;
    var across_3: vec4<f32>;
    var param_273: f32;
    var down_1: vec4<f32>;
    var param_274: f32;
    var sum_4: vec4<f32>;
    var total_1: f32;
    var mean_1: f32;
    var near_3: f32;
    var far_3: f32;
    var endAt: f32;
    var param_275: vec2<i32>;
    var param_276: vec2<i32>;
    var ends: array<f32, 16>;
    var endAt_1: f32;
    var param_277: vec2<i32>;
    var param_278: vec2<i32>;
    var endAt_2: f32;
    var param_279: vec2<i32>;
    var param_280: vec2<i32>;
    var endAt_3: f32;
    var param_281: vec2<i32>;
    var param_282: vec2<i32>;
    var endAt_4: f32;
    var param_283: vec2<i32>;
    var param_284: vec2<i32>;
    var endAt_5: f32;
    var param_285: vec2<i32>;
    var param_286: vec2<i32>;
    var endAt_6: f32;
    var param_287: vec2<i32>;
    var param_288: vec2<i32>;
    var endAt_7: f32;
    var param_289: vec2<i32>;
    var param_290: vec2<i32>;
    var endAt_8: f32;
    var param_291: vec2<i32>;
    var param_292: vec2<i32>;
    var endAt_9: f32;
    var param_293: vec2<i32>;
    var param_294: vec2<i32>;
    var endAt_10: f32;
    var param_295: vec2<i32>;
    var param_296: vec2<i32>;
    var endAt_11: f32;
    var param_297: vec2<i32>;
    var param_298: vec2<i32>;
    var endAt_12: f32;
    var param_299: vec2<i32>;
    var param_300: vec2<i32>;
    var endAt_13: f32;
    var param_301: vec2<i32>;
    var param_302: vec2<i32>;
    var endAt_14: f32;
    var param_303: vec2<i32>;
    var param_304: vec2<i32>;
    var endAt_15: f32;
    var param_305: vec2<i32>;
    var param_306: vec2<i32>;
    var density_5: f32;
    var param_307: vec3<f32>;
    var param_308: vec3<f32>;
    var param_309: f32;
    var param_310: f32;
    var whole_1: bool;
    var weight: f32;
    var marchedFog: vec4<f32>;
    var weight_1: f32;
    var marchedFog_1: vec4<f32>;
    var weight_2: f32;
    var marchedFog_2: vec4<f32>;
    var weight_3: f32;
    var marchedFog_3: vec4<f32>;
    var weight_4: f32;
    var marchedFog_4: vec4<f32>;
    var weight_5: f32;
    var marchedFog_5: vec4<f32>;
    var weight_6: f32;
    var marchedFog_6: vec4<f32>;
    var weight_7: f32;
    var marchedFog_7: vec4<f32>;
    var weight_8: f32;
    var marchedFog_8: vec4<f32>;
    var weight_9: f32;
    var marchedFog_9: vec4<f32>;
    var weight_10: f32;
    var marchedFog_10: vec4<f32>;
    var weight_11: f32;
    var marchedFog_11: vec4<f32>;
    var weight_12: f32;
    var marchedFog_12: vec4<f32>;
    var weight_13: f32;
    var marchedFog_13: vec4<f32>;
    var weight_14: f32;
    var marchedFog_14: vec4<f32>;
    var weight_15: f32;
    var marchedFog_15: vec4<f32>;
    var phi_7393_: bool;
    var phi_7428_: bool;
    var phi_7470_: bool;
    var phi_7512_: bool;
    var phi_7554_: bool;
    var phi_7596_: bool;
    var phi_7638_: bool;
    var phi_7680_: bool;
    var phi_7722_: bool;
    var phi_7764_: bool;
    var phi_7806_: bool;
    var phi_7848_: bool;
    var phi_7890_: bool;
    var phi_7932_: bool;
    var phi_7974_: bool;
    var phi_8016_: bool;
    var phi_8058_: bool;

    let _e400 = (*size_9);
    last_2 = ((_e400 - vec2(1i)) >> vec2<u32>(vec2(1i)));
    let _e406 = (*texel_6);
    first_6 = (((_e406 - vec2(1i)) >> vec2<u32>(vec2(1i))) - vec2(1i));
    let _e414 = (*texel_6);
    f_9 = (vec2(0.75f) - (vec2<f32>((_e414 & vec2(1i))) * 0.5f));
    let _e422 = f_9[0u];
    param_273 = _e422;
    let _e423 = spline_u0028_f1_u003b((&param_273));
    across_3 = _e423;
    let _e425 = f_9[1u];
    param_274 = _e425;
    let _e426 = spline_u0028_f1_u003b((&param_274));
    down_1 = _e426;
    sum_4 = vec4<f32>(0f, 0f, 0f, 0f);
    total_1 = 0f;
    mean_1 = 0f;
    let _e427 = (*limit_7);
    near_3 = _e427;
    let _e428 = (*limit_7);
    far_3 = _e428;
    let _e429 = first_6;
    let _e431 = last_2;
    param_275 = clamp((_e429 + vec2<i32>(0i, 0i)), vec2<i32>(0i, 0i), _e431);
    let _e433 = (*size_9);
    param_276 = _e433;
    let _e434 = marchedRay_u0028_vi2_u003b_vi2_u003b((&param_275), (&param_276));
    endAt = _e434.w;
    let _e436 = endAt;
    ends[0i] = _e436;
    let _e438 = near_3;
    let _e439 = endAt;
    near_3 = min(_e438, _e439);
    let _e441 = far_3;
    let _e442 = endAt;
    far_3 = max(_e441, _e442);
    let _e445 = across_3[0u];
    let _e447 = down_1[0u];
    let _e449 = endAt;
    let _e451 = mean_1;
    mean_1 = (_e451 + ((_e445 * _e447) * _e449));
    let _e453 = first_6;
    let _e455 = last_2;
    param_277 = clamp((_e453 + vec2<i32>(1i, 0i)), vec2<i32>(0i, 0i), _e455);
    let _e457 = (*size_9);
    param_278 = _e457;
    let _e458 = marchedRay_u0028_vi2_u003b_vi2_u003b((&param_277), (&param_278));
    endAt_1 = _e458.w;
    let _e460 = endAt_1;
    ends[1i] = _e460;
    let _e462 = near_3;
    let _e463 = endAt_1;
    near_3 = min(_e462, _e463);
    let _e465 = far_3;
    let _e466 = endAt_1;
    far_3 = max(_e465, _e466);
    let _e469 = across_3[1u];
    let _e471 = down_1[0u];
    let _e473 = endAt_1;
    let _e475 = mean_1;
    mean_1 = (_e475 + ((_e469 * _e471) * _e473));
    let _e477 = first_6;
    let _e479 = last_2;
    param_279 = clamp((_e477 + vec2<i32>(2i, 0i)), vec2<i32>(0i, 0i), _e479);
    let _e481 = (*size_9);
    param_280 = _e481;
    let _e482 = marchedRay_u0028_vi2_u003b_vi2_u003b((&param_279), (&param_280));
    endAt_2 = _e482.w;
    let _e484 = endAt_2;
    ends[2i] = _e484;
    let _e486 = near_3;
    let _e487 = endAt_2;
    near_3 = min(_e486, _e487);
    let _e489 = far_3;
    let _e490 = endAt_2;
    far_3 = max(_e489, _e490);
    let _e493 = across_3[2u];
    let _e495 = down_1[0u];
    let _e497 = endAt_2;
    let _e499 = mean_1;
    mean_1 = (_e499 + ((_e493 * _e495) * _e497));
    let _e501 = first_6;
    let _e503 = last_2;
    param_281 = clamp((_e501 + vec2<i32>(3i, 0i)), vec2<i32>(0i, 0i), _e503);
    let _e505 = (*size_9);
    param_282 = _e505;
    let _e506 = marchedRay_u0028_vi2_u003b_vi2_u003b((&param_281), (&param_282));
    endAt_3 = _e506.w;
    let _e508 = endAt_3;
    ends[3i] = _e508;
    let _e510 = near_3;
    let _e511 = endAt_3;
    near_3 = min(_e510, _e511);
    let _e513 = far_3;
    let _e514 = endAt_3;
    far_3 = max(_e513, _e514);
    let _e517 = across_3[3u];
    let _e519 = down_1[0u];
    let _e521 = endAt_3;
    let _e523 = mean_1;
    mean_1 = (_e523 + ((_e517 * _e519) * _e521));
    let _e525 = first_6;
    let _e527 = last_2;
    param_283 = clamp((_e525 + vec2<i32>(0i, 1i)), vec2<i32>(0i, 0i), _e527);
    let _e529 = (*size_9);
    param_284 = _e529;
    let _e530 = marchedRay_u0028_vi2_u003b_vi2_u003b((&param_283), (&param_284));
    endAt_4 = _e530.w;
    let _e532 = endAt_4;
    ends[4i] = _e532;
    let _e534 = near_3;
    let _e535 = endAt_4;
    near_3 = min(_e534, _e535);
    let _e537 = far_3;
    let _e538 = endAt_4;
    far_3 = max(_e537, _e538);
    let _e541 = across_3[0u];
    let _e543 = down_1[1u];
    let _e545 = endAt_4;
    let _e547 = mean_1;
    mean_1 = (_e547 + ((_e541 * _e543) * _e545));
    let _e549 = first_6;
    let _e551 = last_2;
    param_285 = clamp((_e549 + vec2<i32>(1i, 1i)), vec2<i32>(0i, 0i), _e551);
    let _e553 = (*size_9);
    param_286 = _e553;
    let _e554 = marchedRay_u0028_vi2_u003b_vi2_u003b((&param_285), (&param_286));
    endAt_5 = _e554.w;
    let _e556 = endAt_5;
    ends[5i] = _e556;
    let _e558 = near_3;
    let _e559 = endAt_5;
    near_3 = min(_e558, _e559);
    let _e561 = far_3;
    let _e562 = endAt_5;
    far_3 = max(_e561, _e562);
    let _e565 = across_3[1u];
    let _e567 = down_1[1u];
    let _e569 = endAt_5;
    let _e571 = mean_1;
    mean_1 = (_e571 + ((_e565 * _e567) * _e569));
    let _e573 = first_6;
    let _e575 = last_2;
    param_287 = clamp((_e573 + vec2<i32>(2i, 1i)), vec2<i32>(0i, 0i), _e575);
    let _e577 = (*size_9);
    param_288 = _e577;
    let _e578 = marchedRay_u0028_vi2_u003b_vi2_u003b((&param_287), (&param_288));
    endAt_6 = _e578.w;
    let _e580 = endAt_6;
    ends[6i] = _e580;
    let _e582 = near_3;
    let _e583 = endAt_6;
    near_3 = min(_e582, _e583);
    let _e585 = far_3;
    let _e586 = endAt_6;
    far_3 = max(_e585, _e586);
    let _e589 = across_3[2u];
    let _e591 = down_1[1u];
    let _e593 = endAt_6;
    let _e595 = mean_1;
    mean_1 = (_e595 + ((_e589 * _e591) * _e593));
    let _e597 = first_6;
    let _e599 = last_2;
    param_289 = clamp((_e597 + vec2<i32>(3i, 1i)), vec2<i32>(0i, 0i), _e599);
    let _e601 = (*size_9);
    param_290 = _e601;
    let _e602 = marchedRay_u0028_vi2_u003b_vi2_u003b((&param_289), (&param_290));
    endAt_7 = _e602.w;
    let _e604 = endAt_7;
    ends[7i] = _e604;
    let _e606 = near_3;
    let _e607 = endAt_7;
    near_3 = min(_e606, _e607);
    let _e609 = far_3;
    let _e610 = endAt_7;
    far_3 = max(_e609, _e610);
    let _e613 = across_3[3u];
    let _e615 = down_1[1u];
    let _e617 = endAt_7;
    let _e619 = mean_1;
    mean_1 = (_e619 + ((_e613 * _e615) * _e617));
    let _e621 = first_6;
    let _e623 = last_2;
    param_291 = clamp((_e621 + vec2<i32>(0i, 2i)), vec2<i32>(0i, 0i), _e623);
    let _e625 = (*size_9);
    param_292 = _e625;
    let _e626 = marchedRay_u0028_vi2_u003b_vi2_u003b((&param_291), (&param_292));
    endAt_8 = _e626.w;
    let _e628 = endAt_8;
    ends[8i] = _e628;
    let _e630 = near_3;
    let _e631 = endAt_8;
    near_3 = min(_e630, _e631);
    let _e633 = far_3;
    let _e634 = endAt_8;
    far_3 = max(_e633, _e634);
    let _e637 = across_3[0u];
    let _e639 = down_1[2u];
    let _e641 = endAt_8;
    let _e643 = mean_1;
    mean_1 = (_e643 + ((_e637 * _e639) * _e641));
    let _e645 = first_6;
    let _e647 = last_2;
    param_293 = clamp((_e645 + vec2<i32>(1i, 2i)), vec2<i32>(0i, 0i), _e647);
    let _e649 = (*size_9);
    param_294 = _e649;
    let _e650 = marchedRay_u0028_vi2_u003b_vi2_u003b((&param_293), (&param_294));
    endAt_9 = _e650.w;
    let _e652 = endAt_9;
    ends[9i] = _e652;
    let _e654 = near_3;
    let _e655 = endAt_9;
    near_3 = min(_e654, _e655);
    let _e657 = far_3;
    let _e658 = endAt_9;
    far_3 = max(_e657, _e658);
    let _e661 = across_3[1u];
    let _e663 = down_1[2u];
    let _e665 = endAt_9;
    let _e667 = mean_1;
    mean_1 = (_e667 + ((_e661 * _e663) * _e665));
    let _e669 = first_6;
    let _e671 = last_2;
    param_295 = clamp((_e669 + vec2<i32>(2i, 2i)), vec2<i32>(0i, 0i), _e671);
    let _e673 = (*size_9);
    param_296 = _e673;
    let _e674 = marchedRay_u0028_vi2_u003b_vi2_u003b((&param_295), (&param_296));
    endAt_10 = _e674.w;
    let _e676 = endAt_10;
    ends[10i] = _e676;
    let _e678 = near_3;
    let _e679 = endAt_10;
    near_3 = min(_e678, _e679);
    let _e681 = far_3;
    let _e682 = endAt_10;
    far_3 = max(_e681, _e682);
    let _e685 = across_3[2u];
    let _e687 = down_1[2u];
    let _e689 = endAt_10;
    let _e691 = mean_1;
    mean_1 = (_e691 + ((_e685 * _e687) * _e689));
    let _e693 = first_6;
    let _e695 = last_2;
    param_297 = clamp((_e693 + vec2<i32>(3i, 2i)), vec2<i32>(0i, 0i), _e695);
    let _e697 = (*size_9);
    param_298 = _e697;
    let _e698 = marchedRay_u0028_vi2_u003b_vi2_u003b((&param_297), (&param_298));
    endAt_11 = _e698.w;
    let _e700 = endAt_11;
    ends[11i] = _e700;
    let _e702 = near_3;
    let _e703 = endAt_11;
    near_3 = min(_e702, _e703);
    let _e705 = far_3;
    let _e706 = endAt_11;
    far_3 = max(_e705, _e706);
    let _e709 = across_3[3u];
    let _e711 = down_1[2u];
    let _e713 = endAt_11;
    let _e715 = mean_1;
    mean_1 = (_e715 + ((_e709 * _e711) * _e713));
    let _e717 = first_6;
    let _e719 = last_2;
    param_299 = clamp((_e717 + vec2<i32>(0i, 3i)), vec2<i32>(0i, 0i), _e719);
    let _e721 = (*size_9);
    param_300 = _e721;
    let _e722 = marchedRay_u0028_vi2_u003b_vi2_u003b((&param_299), (&param_300));
    endAt_12 = _e722.w;
    let _e724 = endAt_12;
    ends[12i] = _e724;
    let _e726 = near_3;
    let _e727 = endAt_12;
    near_3 = min(_e726, _e727);
    let _e729 = far_3;
    let _e730 = endAt_12;
    far_3 = max(_e729, _e730);
    let _e733 = across_3[0u];
    let _e735 = down_1[3u];
    let _e737 = endAt_12;
    let _e739 = mean_1;
    mean_1 = (_e739 + ((_e733 * _e735) * _e737));
    let _e741 = first_6;
    let _e743 = last_2;
    param_301 = clamp((_e741 + vec2<i32>(1i, 3i)), vec2<i32>(0i, 0i), _e743);
    let _e745 = (*size_9);
    param_302 = _e745;
    let _e746 = marchedRay_u0028_vi2_u003b_vi2_u003b((&param_301), (&param_302));
    endAt_13 = _e746.w;
    let _e748 = endAt_13;
    ends[13i] = _e748;
    let _e750 = near_3;
    let _e751 = endAt_13;
    near_3 = min(_e750, _e751);
    let _e753 = far_3;
    let _e754 = endAt_13;
    far_3 = max(_e753, _e754);
    let _e757 = across_3[1u];
    let _e759 = down_1[3u];
    let _e761 = endAt_13;
    let _e763 = mean_1;
    mean_1 = (_e763 + ((_e757 * _e759) * _e761));
    let _e765 = first_6;
    let _e767 = last_2;
    param_303 = clamp((_e765 + vec2<i32>(2i, 3i)), vec2<i32>(0i, 0i), _e767);
    let _e769 = (*size_9);
    param_304 = _e769;
    let _e770 = marchedRay_u0028_vi2_u003b_vi2_u003b((&param_303), (&param_304));
    endAt_14 = _e770.w;
    let _e772 = endAt_14;
    ends[14i] = _e772;
    let _e774 = near_3;
    let _e775 = endAt_14;
    near_3 = min(_e774, _e775);
    let _e777 = far_3;
    let _e778 = endAt_14;
    far_3 = max(_e777, _e778);
    let _e781 = across_3[2u];
    let _e783 = down_1[3u];
    let _e785 = endAt_14;
    let _e787 = mean_1;
    mean_1 = (_e787 + ((_e781 * _e783) * _e785));
    let _e789 = first_6;
    let _e791 = last_2;
    param_305 = clamp((_e789 + vec2<i32>(3i, 3i)), vec2<i32>(0i, 0i), _e791);
    let _e793 = (*size_9);
    param_306 = _e793;
    let _e794 = marchedRay_u0028_vi2_u003b_vi2_u003b((&param_305), (&param_306));
    endAt_15 = _e794.w;
    let _e796 = endAt_15;
    ends[15i] = _e796;
    let _e798 = near_3;
    let _e799 = endAt_15;
    near_3 = min(_e798, _e799);
    let _e801 = far_3;
    let _e802 = endAt_15;
    far_3 = max(_e801, _e802);
    let _e805 = across_3[3u];
    let _e807 = down_1[3u];
    let _e809 = endAt_15;
    let _e811 = mean_1;
    mean_1 = (_e811 + ((_e805 * _e807) * _e809));
    let _e813 = (*eye_11);
    param_307 = _e813;
    let _e814 = (*ray_19);
    param_308 = _e814;
    let _e815 = near_3;
    param_309 = _e815;
    let _e816 = far_3;
    param_310 = _e816;
    let _e817 = densest_u0028_vf3_u003b_vf3_u003b_f1_u003b_f1_u003b((&param_307), (&param_308), (&param_309), (&param_310));
    density_5 = _e817;
    let _e818 = far_3;
    let _e819 = near_3;
    let _e821 = density_5;
    let _e823 = (((_e818 - _e819) * _e821) < 0.25f);
    phi_7393_ = _e823;
    if _e823 {
        let _e824 = mean_1;
        let _e825 = (*limit_7);
        let _e828 = density_5;
        phi_7393_ = ((abs((_e824 - _e825)) * _e828) < 0.02f);
    }
    let _e832 = phi_7393_;
    whole_1 = _e832;
    let _e834 = across_3[0u];
    let _e836 = down_1[0u];
    weight = (_e834 * _e836);
    let _e838 = first_6;
    let _e840 = last_2;
    let _e842 = textureLoad(marchedTexture, clamp((_e838 + vec2<i32>(0i, 0i)), vec2<i32>(0i, 0i), _e840), 0i);
    marchedFog = _e842;
    let _e843 = whole_1;
    phi_7428_ = _e843;
    if !(_e843) {
        let _e846 = ends[0i];
        let _e847 = (*limit_7);
        let _e850 = density_5;
        let _e853 = marchedFog[3u];
        phi_7428_ = (((abs((_e846 - _e847)) * _e850) * _e853) <= 0.035f);
    }
    let _e857 = phi_7428_;
    if _e857 {
        let _e858 = weight;
        let _e859 = marchedFog;
        let _e861 = sum_4;
        sum_4 = (_e861 + (_e859 * _e858));
        let _e863 = weight;
        let _e864 = total_1;
        total_1 = (_e864 + _e863);
    }
    let _e867 = across_3[1u];
    let _e869 = down_1[0u];
    weight_1 = (_e867 * _e869);
    let _e871 = first_6;
    let _e873 = last_2;
    let _e875 = textureLoad(marchedTexture, clamp((_e871 + vec2<i32>(1i, 0i)), vec2<i32>(0i, 0i), _e873), 0i);
    marchedFog_1 = _e875;
    let _e876 = whole_1;
    phi_7470_ = _e876;
    if !(_e876) {
        let _e879 = ends[1i];
        let _e880 = (*limit_7);
        let _e883 = density_5;
        let _e886 = marchedFog_1[3u];
        phi_7470_ = (((abs((_e879 - _e880)) * _e883) * _e886) <= 0.035f);
    }
    let _e890 = phi_7470_;
    if _e890 {
        let _e891 = weight_1;
        let _e892 = marchedFog_1;
        let _e894 = sum_4;
        sum_4 = (_e894 + (_e892 * _e891));
        let _e896 = weight_1;
        let _e897 = total_1;
        total_1 = (_e897 + _e896);
    }
    let _e900 = across_3[2u];
    let _e902 = down_1[0u];
    weight_2 = (_e900 * _e902);
    let _e904 = first_6;
    let _e906 = last_2;
    let _e908 = textureLoad(marchedTexture, clamp((_e904 + vec2<i32>(2i, 0i)), vec2<i32>(0i, 0i), _e906), 0i);
    marchedFog_2 = _e908;
    let _e909 = whole_1;
    phi_7512_ = _e909;
    if !(_e909) {
        let _e912 = ends[2i];
        let _e913 = (*limit_7);
        let _e916 = density_5;
        let _e919 = marchedFog_2[3u];
        phi_7512_ = (((abs((_e912 - _e913)) * _e916) * _e919) <= 0.035f);
    }
    let _e923 = phi_7512_;
    if _e923 {
        let _e924 = weight_2;
        let _e925 = marchedFog_2;
        let _e927 = sum_4;
        sum_4 = (_e927 + (_e925 * _e924));
        let _e929 = weight_2;
        let _e930 = total_1;
        total_1 = (_e930 + _e929);
    }
    let _e933 = across_3[3u];
    let _e935 = down_1[0u];
    weight_3 = (_e933 * _e935);
    let _e937 = first_6;
    let _e939 = last_2;
    let _e941 = textureLoad(marchedTexture, clamp((_e937 + vec2<i32>(3i, 0i)), vec2<i32>(0i, 0i), _e939), 0i);
    marchedFog_3 = _e941;
    let _e942 = whole_1;
    phi_7554_ = _e942;
    if !(_e942) {
        let _e945 = ends[3i];
        let _e946 = (*limit_7);
        let _e949 = density_5;
        let _e952 = marchedFog_3[3u];
        phi_7554_ = (((abs((_e945 - _e946)) * _e949) * _e952) <= 0.035f);
    }
    let _e956 = phi_7554_;
    if _e956 {
        let _e957 = weight_3;
        let _e958 = marchedFog_3;
        let _e960 = sum_4;
        sum_4 = (_e960 + (_e958 * _e957));
        let _e962 = weight_3;
        let _e963 = total_1;
        total_1 = (_e963 + _e962);
    }
    let _e966 = across_3[0u];
    let _e968 = down_1[1u];
    weight_4 = (_e966 * _e968);
    let _e970 = first_6;
    let _e972 = last_2;
    let _e974 = textureLoad(marchedTexture, clamp((_e970 + vec2<i32>(0i, 1i)), vec2<i32>(0i, 0i), _e972), 0i);
    marchedFog_4 = _e974;
    let _e975 = whole_1;
    phi_7596_ = _e975;
    if !(_e975) {
        let _e978 = ends[4i];
        let _e979 = (*limit_7);
        let _e982 = density_5;
        let _e985 = marchedFog_4[3u];
        phi_7596_ = (((abs((_e978 - _e979)) * _e982) * _e985) <= 0.035f);
    }
    let _e989 = phi_7596_;
    if _e989 {
        let _e990 = weight_4;
        let _e991 = marchedFog_4;
        let _e993 = sum_4;
        sum_4 = (_e993 + (_e991 * _e990));
        let _e995 = weight_4;
        let _e996 = total_1;
        total_1 = (_e996 + _e995);
    }
    let _e999 = across_3[1u];
    let _e1001 = down_1[1u];
    weight_5 = (_e999 * _e1001);
    let _e1003 = first_6;
    let _e1005 = last_2;
    let _e1007 = textureLoad(marchedTexture, clamp((_e1003 + vec2<i32>(1i, 1i)), vec2<i32>(0i, 0i), _e1005), 0i);
    marchedFog_5 = _e1007;
    let _e1008 = whole_1;
    phi_7638_ = _e1008;
    if !(_e1008) {
        let _e1011 = ends[5i];
        let _e1012 = (*limit_7);
        let _e1015 = density_5;
        let _e1018 = marchedFog_5[3u];
        phi_7638_ = (((abs((_e1011 - _e1012)) * _e1015) * _e1018) <= 0.035f);
    }
    let _e1022 = phi_7638_;
    if _e1022 {
        let _e1023 = weight_5;
        let _e1024 = marchedFog_5;
        let _e1026 = sum_4;
        sum_4 = (_e1026 + (_e1024 * _e1023));
        let _e1028 = weight_5;
        let _e1029 = total_1;
        total_1 = (_e1029 + _e1028);
    }
    let _e1032 = across_3[2u];
    let _e1034 = down_1[1u];
    weight_6 = (_e1032 * _e1034);
    let _e1036 = first_6;
    let _e1038 = last_2;
    let _e1040 = textureLoad(marchedTexture, clamp((_e1036 + vec2<i32>(2i, 1i)), vec2<i32>(0i, 0i), _e1038), 0i);
    marchedFog_6 = _e1040;
    let _e1041 = whole_1;
    phi_7680_ = _e1041;
    if !(_e1041) {
        let _e1044 = ends[6i];
        let _e1045 = (*limit_7);
        let _e1048 = density_5;
        let _e1051 = marchedFog_6[3u];
        phi_7680_ = (((abs((_e1044 - _e1045)) * _e1048) * _e1051) <= 0.035f);
    }
    let _e1055 = phi_7680_;
    if _e1055 {
        let _e1056 = weight_6;
        let _e1057 = marchedFog_6;
        let _e1059 = sum_4;
        sum_4 = (_e1059 + (_e1057 * _e1056));
        let _e1061 = weight_6;
        let _e1062 = total_1;
        total_1 = (_e1062 + _e1061);
    }
    let _e1065 = across_3[3u];
    let _e1067 = down_1[1u];
    weight_7 = (_e1065 * _e1067);
    let _e1069 = first_6;
    let _e1071 = last_2;
    let _e1073 = textureLoad(marchedTexture, clamp((_e1069 + vec2<i32>(3i, 1i)), vec2<i32>(0i, 0i), _e1071), 0i);
    marchedFog_7 = _e1073;
    let _e1074 = whole_1;
    phi_7722_ = _e1074;
    if !(_e1074) {
        let _e1077 = ends[7i];
        let _e1078 = (*limit_7);
        let _e1081 = density_5;
        let _e1084 = marchedFog_7[3u];
        phi_7722_ = (((abs((_e1077 - _e1078)) * _e1081) * _e1084) <= 0.035f);
    }
    let _e1088 = phi_7722_;
    if _e1088 {
        let _e1089 = weight_7;
        let _e1090 = marchedFog_7;
        let _e1092 = sum_4;
        sum_4 = (_e1092 + (_e1090 * _e1089));
        let _e1094 = weight_7;
        let _e1095 = total_1;
        total_1 = (_e1095 + _e1094);
    }
    let _e1098 = across_3[0u];
    let _e1100 = down_1[2u];
    weight_8 = (_e1098 * _e1100);
    let _e1102 = first_6;
    let _e1104 = last_2;
    let _e1106 = textureLoad(marchedTexture, clamp((_e1102 + vec2<i32>(0i, 2i)), vec2<i32>(0i, 0i), _e1104), 0i);
    marchedFog_8 = _e1106;
    let _e1107 = whole_1;
    phi_7764_ = _e1107;
    if !(_e1107) {
        let _e1110 = ends[8i];
        let _e1111 = (*limit_7);
        let _e1114 = density_5;
        let _e1117 = marchedFog_8[3u];
        phi_7764_ = (((abs((_e1110 - _e1111)) * _e1114) * _e1117) <= 0.035f);
    }
    let _e1121 = phi_7764_;
    if _e1121 {
        let _e1122 = weight_8;
        let _e1123 = marchedFog_8;
        let _e1125 = sum_4;
        sum_4 = (_e1125 + (_e1123 * _e1122));
        let _e1127 = weight_8;
        let _e1128 = total_1;
        total_1 = (_e1128 + _e1127);
    }
    let _e1131 = across_3[1u];
    let _e1133 = down_1[2u];
    weight_9 = (_e1131 * _e1133);
    let _e1135 = first_6;
    let _e1137 = last_2;
    let _e1139 = textureLoad(marchedTexture, clamp((_e1135 + vec2<i32>(1i, 2i)), vec2<i32>(0i, 0i), _e1137), 0i);
    marchedFog_9 = _e1139;
    let _e1140 = whole_1;
    phi_7806_ = _e1140;
    if !(_e1140) {
        let _e1143 = ends[9i];
        let _e1144 = (*limit_7);
        let _e1147 = density_5;
        let _e1150 = marchedFog_9[3u];
        phi_7806_ = (((abs((_e1143 - _e1144)) * _e1147) * _e1150) <= 0.035f);
    }
    let _e1154 = phi_7806_;
    if _e1154 {
        let _e1155 = weight_9;
        let _e1156 = marchedFog_9;
        let _e1158 = sum_4;
        sum_4 = (_e1158 + (_e1156 * _e1155));
        let _e1160 = weight_9;
        let _e1161 = total_1;
        total_1 = (_e1161 + _e1160);
    }
    let _e1164 = across_3[2u];
    let _e1166 = down_1[2u];
    weight_10 = (_e1164 * _e1166);
    let _e1168 = first_6;
    let _e1170 = last_2;
    let _e1172 = textureLoad(marchedTexture, clamp((_e1168 + vec2<i32>(2i, 2i)), vec2<i32>(0i, 0i), _e1170), 0i);
    marchedFog_10 = _e1172;
    let _e1173 = whole_1;
    phi_7848_ = _e1173;
    if !(_e1173) {
        let _e1176 = ends[10i];
        let _e1177 = (*limit_7);
        let _e1180 = density_5;
        let _e1183 = marchedFog_10[3u];
        phi_7848_ = (((abs((_e1176 - _e1177)) * _e1180) * _e1183) <= 0.035f);
    }
    let _e1187 = phi_7848_;
    if _e1187 {
        let _e1188 = weight_10;
        let _e1189 = marchedFog_10;
        let _e1191 = sum_4;
        sum_4 = (_e1191 + (_e1189 * _e1188));
        let _e1193 = weight_10;
        let _e1194 = total_1;
        total_1 = (_e1194 + _e1193);
    }
    let _e1197 = across_3[3u];
    let _e1199 = down_1[2u];
    weight_11 = (_e1197 * _e1199);
    let _e1201 = first_6;
    let _e1203 = last_2;
    let _e1205 = textureLoad(marchedTexture, clamp((_e1201 + vec2<i32>(3i, 2i)), vec2<i32>(0i, 0i), _e1203), 0i);
    marchedFog_11 = _e1205;
    let _e1206 = whole_1;
    phi_7890_ = _e1206;
    if !(_e1206) {
        let _e1209 = ends[11i];
        let _e1210 = (*limit_7);
        let _e1213 = density_5;
        let _e1216 = marchedFog_11[3u];
        phi_7890_ = (((abs((_e1209 - _e1210)) * _e1213) * _e1216) <= 0.035f);
    }
    let _e1220 = phi_7890_;
    if _e1220 {
        let _e1221 = weight_11;
        let _e1222 = marchedFog_11;
        let _e1224 = sum_4;
        sum_4 = (_e1224 + (_e1222 * _e1221));
        let _e1226 = weight_11;
        let _e1227 = total_1;
        total_1 = (_e1227 + _e1226);
    }
    let _e1230 = across_3[0u];
    let _e1232 = down_1[3u];
    weight_12 = (_e1230 * _e1232);
    let _e1234 = first_6;
    let _e1236 = last_2;
    let _e1238 = textureLoad(marchedTexture, clamp((_e1234 + vec2<i32>(0i, 3i)), vec2<i32>(0i, 0i), _e1236), 0i);
    marchedFog_12 = _e1238;
    let _e1239 = whole_1;
    phi_7932_ = _e1239;
    if !(_e1239) {
        let _e1242 = ends[12i];
        let _e1243 = (*limit_7);
        let _e1246 = density_5;
        let _e1249 = marchedFog_12[3u];
        phi_7932_ = (((abs((_e1242 - _e1243)) * _e1246) * _e1249) <= 0.035f);
    }
    let _e1253 = phi_7932_;
    if _e1253 {
        let _e1254 = weight_12;
        let _e1255 = marchedFog_12;
        let _e1257 = sum_4;
        sum_4 = (_e1257 + (_e1255 * _e1254));
        let _e1259 = weight_12;
        let _e1260 = total_1;
        total_1 = (_e1260 + _e1259);
    }
    let _e1263 = across_3[1u];
    let _e1265 = down_1[3u];
    weight_13 = (_e1263 * _e1265);
    let _e1267 = first_6;
    let _e1269 = last_2;
    let _e1271 = textureLoad(marchedTexture, clamp((_e1267 + vec2<i32>(1i, 3i)), vec2<i32>(0i, 0i), _e1269), 0i);
    marchedFog_13 = _e1271;
    let _e1272 = whole_1;
    phi_7974_ = _e1272;
    if !(_e1272) {
        let _e1275 = ends[13i];
        let _e1276 = (*limit_7);
        let _e1279 = density_5;
        let _e1282 = marchedFog_13[3u];
        phi_7974_ = (((abs((_e1275 - _e1276)) * _e1279) * _e1282) <= 0.035f);
    }
    let _e1286 = phi_7974_;
    if _e1286 {
        let _e1287 = weight_13;
        let _e1288 = marchedFog_13;
        let _e1290 = sum_4;
        sum_4 = (_e1290 + (_e1288 * _e1287));
        let _e1292 = weight_13;
        let _e1293 = total_1;
        total_1 = (_e1293 + _e1292);
    }
    let _e1296 = across_3[2u];
    let _e1298 = down_1[3u];
    weight_14 = (_e1296 * _e1298);
    let _e1300 = first_6;
    let _e1302 = last_2;
    let _e1304 = textureLoad(marchedTexture, clamp((_e1300 + vec2<i32>(2i, 3i)), vec2<i32>(0i, 0i), _e1302), 0i);
    marchedFog_14 = _e1304;
    let _e1305 = whole_1;
    phi_8016_ = _e1305;
    if !(_e1305) {
        let _e1308 = ends[14i];
        let _e1309 = (*limit_7);
        let _e1312 = density_5;
        let _e1315 = marchedFog_14[3u];
        phi_8016_ = (((abs((_e1308 - _e1309)) * _e1312) * _e1315) <= 0.035f);
    }
    let _e1319 = phi_8016_;
    if _e1319 {
        let _e1320 = weight_14;
        let _e1321 = marchedFog_14;
        let _e1323 = sum_4;
        sum_4 = (_e1323 + (_e1321 * _e1320));
        let _e1325 = weight_14;
        let _e1326 = total_1;
        total_1 = (_e1326 + _e1325);
    }
    let _e1329 = across_3[3u];
    let _e1331 = down_1[3u];
    weight_15 = (_e1329 * _e1331);
    let _e1333 = first_6;
    let _e1335 = last_2;
    let _e1337 = textureLoad(marchedTexture, clamp((_e1333 + vec2<i32>(3i, 3i)), vec2<i32>(0i, 0i), _e1335), 0i);
    marchedFog_15 = _e1337;
    let _e1338 = whole_1;
    phi_8058_ = _e1338;
    if !(_e1338) {
        let _e1341 = ends[15i];
        let _e1342 = (*limit_7);
        let _e1345 = density_5;
        let _e1348 = marchedFog_15[3u];
        phi_8058_ = (((abs((_e1341 - _e1342)) * _e1345) * _e1348) <= 0.035f);
    }
    let _e1352 = phi_8058_;
    if _e1352 {
        let _e1353 = weight_15;
        let _e1354 = marchedFog_15;
        let _e1356 = sum_4;
        sum_4 = (_e1356 + (_e1354 * _e1353));
        let _e1358 = weight_15;
        let _e1359 = total_1;
        total_1 = (_e1359 + _e1358);
    }
    let _e1361 = sum_4;
    let _e1362 = total_1;
    (*fog_2) = (_e1361 / vec4(max(_e1362, 0.00001f)));
    let _e1366 = total_1;
    return (_e1366 > 0.15f);
}

fn blendMarched_u0028_vi2_u003b_vi2_u003b_vf3_u003b_vf3_u003b_f1_u003b_vf4_u003b(texel_7: ptr<function, vec2<i32>>, size_10: ptr<function, vec2<i32>>, eye_12: ptr<function, vec3<f32>>, ray_20: ptr<function, vec3<f32>>, limit_8: ptr<function, f32>, fog_3: ptr<function, vec4<f32>>) -> bool {
    var param_311: vec2<i32>;
    var param_312: vec2<i32>;
    var param_313: vec3<f32>;
    var param_314: vec3<f32>;
    var param_315: f32;
    var param_316: vec4<f32>;
    var last_3: vec2<i32>;
    var first_7: vec2<i32>;
    var f_10: vec2<f32>;
    var weights: vec4<f32>;
    var across_4: vec2<i32>;
    var right_1: vec2<i32>;
    var below_2: vec2<i32>;
    var a_15: vec4<f32>;
    var param_317: vec2<i32>;
    var param_318: vec2<i32>;
    var b_10: vec4<f32>;
    var param_319: vec2<i32>;
    var param_320: vec2<i32>;
    var c_8: vec4<f32>;
    var param_321: vec2<i32>;
    var param_322: vec2<i32>;
    var d_5: vec4<f32>;
    var param_323: vec2<i32>;
    var param_324: vec2<i32>;
    var ends_1: vec4<f32>;
    var near_4: f32;
    var far_4: f32;
    var density_6: f32;
    var param_325: vec3<f32>;
    var param_326: vec3<f32>;
    var param_327: f32;
    var param_328: f32;
    var param_329: vec3<f32>;
    var param_330: vec3<f32>;
    var param_331: f32;
    var param_332: vec4<f32>;
    var param_333: vec3<f32>;
    var param_334: vec3<f32>;
    var param_335: f32;
    var param_336: vec4<f32>;
    var param_337: vec3<f32>;
    var param_338: vec3<f32>;
    var param_339: f32;
    var param_340: vec4<f32>;
    var param_341: vec3<f32>;
    var param_342: vec3<f32>;
    var param_343: f32;
    var param_344: vec4<f32>;
    var sum_5: f32;
    var phi_8096_: bool;
    var phi_8256_: bool;

    let _e354 = unnamed_1.fogData[5i][3u];
    let _e355 = (_e354 <= 0f);
    phi_8096_ = _e355;
    if _e355 {
        let _e356 = (*texel_7);
        param_311 = _e356;
        let _e357 = (*size_10);
        param_312 = _e357;
        let _e358 = (*eye_12);
        param_313 = _e358;
        let _e359 = (*ray_20);
        param_314 = _e359;
        let _e360 = (*limit_8);
        param_315 = _e360;
        let _e361 = blendWide_u0028_vi2_u003b_vi2_u003b_vf3_u003b_vf3_u003b_f1_u003b_vf4_u003b((&param_311), (&param_312), (&param_313), (&param_314), (&param_315), (&param_316));
        let _e362 = param_316;
        (*fog_3) = _e362;
        phi_8096_ = _e361;
    }
    let _e364 = phi_8096_;
    if _e364 {
        return true;
    }
    let _e365 = (*size_10);
    last_3 = ((_e365 - vec2(1i)) >> vec2<u32>(vec2(1i)));
    let _e371 = (*texel_7);
    first_7 = ((_e371 - vec2(1i)) >> vec2<u32>(vec2(1i)));
    let _e377 = (*texel_7);
    f_10 = (vec2(0.75f) - (vec2<f32>((_e377 & vec2(1i))) * 0.5f));
    let _e385 = f_10[0u];
    let _e388 = f_10[1u];
    let _e392 = f_10[0u];
    let _e394 = f_10[1u];
    let _e398 = f_10[0u];
    let _e401 = f_10[1u];
    let _e404 = f_10[0u];
    let _e406 = f_10[1u];
    weights = vec4<f32>(((1f - _e385) * (1f - _e388)), (_e392 * (1f - _e394)), ((1f - _e398) * _e401), (_e404 * _e406));
    let _e409 = first_7;
    let _e412 = last_3;
    across_4 = min((_e409 + vec2(1i)), _e412);
    let _e414 = first_7;
    first_7 = max(_e414, vec2<i32>(0i, 0i));
    let _e417 = across_4[0u];
    let _e419 = first_7[1u];
    right_1 = vec2<i32>(_e417, _e419);
    let _e422 = first_7[0u];
    let _e424 = across_4[1u];
    below_2 = vec2<i32>(_e422, _e424);
    let _e426 = first_7;
    param_317 = _e426;
    let _e427 = (*size_10);
    param_318 = _e427;
    let _e428 = marchedRay_u0028_vi2_u003b_vi2_u003b((&param_317), (&param_318));
    a_15 = _e428;
    let _e429 = right_1;
    param_319 = _e429;
    let _e430 = (*size_10);
    param_320 = _e430;
    let _e431 = marchedRay_u0028_vi2_u003b_vi2_u003b((&param_319), (&param_320));
    b_10 = _e431;
    let _e432 = below_2;
    param_321 = _e432;
    let _e433 = (*size_10);
    param_322 = _e433;
    let _e434 = marchedRay_u0028_vi2_u003b_vi2_u003b((&param_321), (&param_322));
    c_8 = _e434;
    let _e435 = across_4;
    param_323 = _e435;
    let _e436 = (*size_10);
    param_324 = _e436;
    let _e437 = marchedRay_u0028_vi2_u003b_vi2_u003b((&param_323), (&param_324));
    d_5 = _e437;
    let _e439 = a_15[3u];
    let _e441 = b_10[3u];
    let _e443 = c_8[3u];
    let _e445 = d_5[3u];
    ends_1 = vec4<f32>(_e439, _e441, _e443, _e445);
    let _e447 = (*limit_8);
    let _e449 = ends_1[0u];
    let _e451 = ends_1[1u];
    let _e454 = ends_1[2u];
    let _e456 = ends_1[3u];
    near_4 = min(_e447, min(min(_e449, _e451), min(_e454, _e456)));
    let _e460 = (*limit_8);
    let _e462 = ends_1[0u];
    let _e464 = ends_1[1u];
    let _e467 = ends_1[2u];
    let _e469 = ends_1[3u];
    far_4 = max(_e460, max(max(_e462, _e464), max(_e467, _e469)));
    let _e473 = (*eye_12);
    param_325 = _e473;
    let _e474 = (*ray_20);
    param_326 = _e474;
    let _e475 = near_4;
    param_327 = _e475;
    let _e476 = far_4;
    param_328 = _e476;
    let _e477 = densest_u0028_vf3_u003b_vf3_u003b_f1_u003b_f1_u003b((&param_325), (&param_326), (&param_327), (&param_328));
    density_6 = _e477;
    let _e478 = far_4;
    let _e479 = near_4;
    let _e481 = density_6;
    let _e483 = (((_e478 - _e479) * _e481) > 0.25f);
    phi_8256_ = _e483;
    if !(_e483) {
        let _e485 = weights;
        let _e486 = ends_1;
        let _e488 = (*limit_8);
        let _e491 = density_6;
        phi_8256_ = ((abs((dot(_e485, _e486) - _e488)) * _e491) > 0.02f);
    }
    let _e495 = phi_8256_;
    if _e495 {
        let _e496 = ends_1;
        let _e497 = (*limit_8);
        let _e501 = density_6;
        let _e505 = weights;
        weights = (_e505 * select(vec4<f32>(0f, 0f, 0f, 0f), vec4<f32>(1f, 1f, 1f, 1f), ((abs((_e496 - vec4(_e497))) * _e501) <= vec4<f32>(0.02f, 0.02f, 0.02f, 0.02f))));
    }
    let _e510 = unnamed_1.fogData[5i][3u];
    if (_e510 > 0f) {
        let _e512 = (*eye_12);
        param_329 = _e512;
        let _e513 = (*ray_20);
        param_330 = _e513;
        let _e514 = (*limit_8);
        param_331 = _e514;
        let _e515 = a_15;
        param_332 = _e515;
        let _e516 = sameBoxes_u0028_vf3_u003b_vf3_u003b_f1_u003b_vf4_u003b((&param_329), (&param_330), (&param_331), (&param_332));
        let _e518 = (*eye_12);
        param_333 = _e518;
        let _e519 = (*ray_20);
        param_334 = _e519;
        let _e520 = (*limit_8);
        param_335 = _e520;
        let _e521 = b_10;
        param_336 = _e521;
        let _e522 = sameBoxes_u0028_vf3_u003b_vf3_u003b_f1_u003b_vf4_u003b((&param_333), (&param_334), (&param_335), (&param_336));
        let _e524 = (*eye_12);
        param_337 = _e524;
        let _e525 = (*ray_20);
        param_338 = _e525;
        let _e526 = (*limit_8);
        param_339 = _e526;
        let _e527 = c_8;
        param_340 = _e527;
        let _e528 = sameBoxes_u0028_vf3_u003b_vf3_u003b_f1_u003b_vf4_u003b((&param_337), (&param_338), (&param_339), (&param_340));
        let _e530 = (*eye_12);
        param_341 = _e530;
        let _e531 = (*ray_20);
        param_342 = _e531;
        let _e532 = (*limit_8);
        param_343 = _e532;
        let _e533 = d_5;
        param_344 = _e533;
        let _e534 = sameBoxes_u0028_vf3_u003b_vf3_u003b_f1_u003b_vf4_u003b((&param_341), (&param_342), (&param_343), (&param_344));
        let _e537 = weights;
        weights = (_e537 * vec4<f32>(select(0f, 1f, _e516), select(0f, 1f, _e522), select(0f, 1f, _e528), select(0f, 1f, _e534)));
    }
    let _e539 = weights;
    sum_5 = dot(_e539, vec4<f32>(1f, 1f, 1f, 1f));
    let _e541 = sum_5;
    if (_e541 <= 0f) {
        return false;
    }
    let _e544 = weights[0u];
    let _e545 = first_7;
    let _e546 = textureLoad(marchedTexture, _e545, 0i);
    let _e549 = weights[1u];
    let _e550 = right_1;
    let _e551 = textureLoad(marchedTexture, _e550, 0i);
    let _e555 = weights[2u];
    let _e556 = below_2;
    let _e557 = textureLoad(marchedTexture, _e556, 0i);
    let _e561 = weights[3u];
    let _e562 = across_4;
    let _e563 = textureLoad(marchedTexture, _e562, 0i);
    let _e566 = sum_5;
    (*fog_3) = (((((_e546 * _e544) + (_e551 * _e549)) + (_e557 * _e555)) + (_e563 * _e561)) / vec4(_e566));
    return true;
}

fn dither_u0028_vf2_u003b(p_22: ptr<function, vec2<f32>>) -> f32 {
    let _e296 = (*p_22);
    return fract((52.982918f * fract(dot(_e296, vec2<f32>(0.06711056f, 0.00583715f)))));
}

fn unitOr_u0028_vf3_u003b_vf3_u003b(v_8: ptr<function, vec3<f32>>, fallback: ptr<function, vec3<f32>>) -> vec3<f32> {
    var length2_: f32;
    var local_67: vec3<f32>;

    let _e299 = (*v_8);
    let _e300 = (*v_8);
    length2_ = dot(_e299, _e300);
    let _e302 = length2_;
    if (_e302 > 0.00000000000000000001f) {
        let _e304 = (*v_8);
        let _e305 = length2_;
        local_67 = (_e304 * inverseSqrt(_e305));
    } else {
        let _e308 = (*fallback);
        local_67 = _e308;
    }
    let _e309 = local_67;
    return _e309;
}

fn main_1() {
    var size_11: vec2<i32>;
    var texel_8: vec2<i32>;
    var local_68: vec2<i32>;
    var position_2: vec2<f32>;
    var local_69: vec2<f32>;
    var ndc_1: vec2<f32>;
    var param_345: vec2<f32>;
    var param_346: vec2<i32>;
    var d_6: f32;
    var sky_1: bool;
    var hit_1: vec4<f32>;
    var eye_13: vec3<f32>;
    var l_5: vec3<f32>;
    var param_347: vec3<f32>;
    var param_348: vec3<f32>;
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
    var param_349: vec2<f32>;
    var grid_3: vec4<f32>;
    var tile_5: vec2<i32>;
    var clouds_3: bool;
    var blended: vec4<f32>;
    var param_350: vec2<i32>;
    var param_351: vec2<i32>;
    var param_352: vec3<f32>;
    var param_353: vec3<f32>;
    var param_354: f32;
    var param_355: vec4<f32>;
    var scattered_2: vec3<f32>;
    var transmittance_1: f32;
    var param_356: vec3<f32>;
    var param_357: vec3<f32>;
    var param_358: vec3<f32>;
    var param_359: f32;
    var param_360: i32;
    var param_361: f32;
    var param_362: vec2<i32>;
    var param_363: vec3<f32>;
    var param_364: f32;
    var clearing_1: f32;
    var smoke_1: vec4<f32>;
    var air: vec4<f32>;
    var smokeAt: f32;
    var layered: vec4<f32>;
    var weight_16: f32;
    var param_365: vec3<f32>;
    var param_366: vec3<f32>;
    var param_367: vec3<f32>;
    var param_368: f32;
    var param_369: i32;
    var param_370: f32;
    var param_371: vec2<i32>;
    var param_372: vec3<f32>;
    var param_373: f32;
    var layer_5: bool;
    var span_6: vec2<f32>;
    var param_374: vec3<f32>;
    var param_375: vec3<f32>;
    var cloud_1: vec4<f32>;
    var uv_7: vec2<f32>;
    var right_2: vec4<f32>;
    var param_376: vec2<f32>;
    var param_377: vec2<i32>;
    var down_2: vec4<f32>;
    var param_378: vec2<f32>;
    var param_379: vec2<i32>;
    var param_380: vec2<f32>;
    var param_381: vec3<f32>;
    var param_382: vec3<f32>;
    var param_383: vec3<f32>;
    var param_384: vec2<f32>;
    var param_385: vec3<f32>;
    var param_386: vec3<f32>;
    var param_387: vec2<f32>;
    var param_388: f32;
    var glow_3: vec3<f32>;
    var pixelAngle_1: f32;
    var flakes: vec4<f32>;
    var param_389: vec3<f32>;
    var param_390: vec3<f32>;
    var param_391: f32;
    var param_392: f32;
    var param_393: vec3<f32>;
    var param_394: vec2<i32>;
    var param_395: bool;
    var param_396: f32;
    var param_397: f32;
    var param_398: f32;
    var param_399: vec3<f32>;
    var radiance_1: vec3<f32>;
    var nearer: vec3<f32>;
    var open_2: f32;
    var coverage_1: f32;
    var display: vec3<f32>;
    var param_400: vec3<f32>;
    var param_401: f32;
    var param_402: vec3<f32>;
    var param_403: f32;
    var added: vec3<f32>;
    var param_404: vec3<f32>;
    var veil: f32;
    var phi_9109_: bool;
    var phi_9193_: bool;
    var phi_9214_: bool;
    var phi_9300_: bool;
    var phi_9417_: bool;
    var phi_9418_: bool;

    let _e405 = textureDimensions(sceneDepthTexture, 0i);
    size_11 = vec2<i32>(_e405);
    let _e410 = unnamed_1.fogData[52i][3u];
    if (i32(_e410) == 1i) {
        let _e413 = gl_FragCoord_1;
        local_68 = (vec2(2i) * vec2<i32>(_e413.xy));
    } else {
        let _e418 = gl_FragCoord_1;
        local_68 = vec2<i32>(_e418.xy);
    }
    let _e421 = local_68;
    let _e422 = size_11;
    texel_8 = min(_e421, (_e422 - vec2(1i)));
    let _e429 = unnamed_1.fogData[52i][3u];
    if (i32(_e429) == 1i) {
        let _e432 = texel_8;
        local_69 = (vec2<f32>(_e432) + vec2(1f));
    } else {
        let _e436 = gl_FragCoord_1;
        local_69 = _e436.xy;
    }
    let _e438 = local_69;
    position_2 = _e438;
    let _e439 = position_2;
    param_345 = _e439;
    let _e440 = size_11;
    param_346 = _e440;
    let _e441 = ndcAt_u0028_vf2_u003b_vi2_u003b((&param_345), (&param_346));
    ndc_1 = _e441;
    let _e442 = texel_8;
    let _e443 = textureLoad(sceneDepthTexture, _e442, 0i);
    d_6 = _e443.x;
    let _e445 = d_6;
    sky_1 = (_e445 <= 0f);
    let _e449 = unnamed_1.fogMatrices[0i];
    let _e450 = ndc_1;
    let _e451 = d_6;
    hit_1 = (_e449 * vec4<f32>(_e450.x, _e450.y, _e451, 1f));
    let _e458 = unnamed_1.fogData[0i];
    eye_13 = _e458.xyz;
    let _e462 = unnamed_1.fogData[1i];
    param_347 = _e462.xyz;
    param_348 = vec3<f32>(0f, 0f, 0f);
    let _e464 = unitOr_u0028_vf3_u003b_vf3_u003b((&param_347), (&param_348));
    l_5 = _e464;
    let _e465 = l_5;
    let _e466 = l_5;
    if (dot(_e465, _e466) > 0f) {
        let _e472 = unnamed_1.fogData[4i][0u];
        local_70 = _e472;
    } else {
        local_70 = 0f;
    }
    let _e473 = local_70;
    sunScale = _e473;
    let _e474 = hit_1;
    let _e477 = hit_1[3u];
    let _e480 = eye_13;
    path_1 = ((_e474.xyz / vec3(_e477)) - _e480);
    let _e482 = path_1;
    dist_2 = length(_e482);
    let _e484 = dist_2;
    let _e486 = !((_e484 > 0.00001f));
    phi_9109_ = _e486;
    if !(_e486) {
        let _e488 = dist_2;
        phi_9109_ = !((_e488 < 1000000000000000000000000000000f));
    }
    let _e492 = phi_9109_;
    if _e492 {
        pixel = vec4<f32>(0f, 0f, 0f, 1f);
        return;
    }
    let _e493 = path_1;
    let _e494 = dist_2;
    ray_21 = (_e493 / vec3(_e494));
    let _e500 = unnamed_1.fogData[0i][3u];
    time_4 = _e500;
    let _e501 = dist_2;
    let _e505 = unnamed_1.fogData[3i][3u];
    limit_9 = min(_e501, _e505);
    let _e510 = unnamed_1.fogData[4i][2u];
    steps_2 = max(i32(_e510), 1i);
    let _e513 = gl_FragCoord_1;
    rows_1 = _e513.xy;
    let _e518 = unnamed_1.fogData[52i][3u];
    if (i32(_e518) == 1i) {
        let _e522 = size_11[1u];
        local_71 = ((_e522 + 1i) / 2i);
    } else {
        let _e526 = size_11[1u];
        local_71 = _e526;
    }
    let _e527 = local_71;
    let _e530 = rows_1[1u];
    rows_1[1u] = (f32(_e527) - _e530);
    let _e533 = rows_1;
    param_349 = _e533;
    let _e534 = dither_u0028_vf2_u003b((&param_349));
    let _e538 = unnamed_1.fogData[52i][3u];
    offset_4 = fract((_e534 + fract(_e538)));
    let _e544 = unnamed.localLights[1i];
    grid_3 = _e544;
    let _e545 = ndc_1;
    let _e549 = grid_3;
    let _e553 = grid_3;
    tile_5 = vec2<i32>(clamp(floor((((_e545 * 0.5f) + vec2(0.5f)) * _e549.xy)), vec2<f32>(0f, 0f), max((_e553.xy - vec2(1f)), vec2<f32>(0f, 0f))));
    let _e563 = unnamed_1.fogData[6i][1u];
    let _e564 = (_e563 > 0f);
    phi_9193_ = _e564;
    if _e564 {
        let _e568 = unnamed_1.fogData[7i][3u];
        phi_9193_ = (_e568 > 0f);
    }
    let _e571 = phi_9193_;
    clouds_3 = _e571;
    blended = vec4<f32>(0f, 0f, 0f, 0f);
    let _e575 = unnamed_1.fogData[52i][3u];
    let _e577 = (i32(_e575) == 2i);
    phi_9214_ = _e577;
    if _e577 {
        let _e578 = texel_8;
        param_350 = _e578;
        let _e579 = size_11;
        param_351 = _e579;
        let _e580 = eye_13;
        param_352 = _e580;
        let _e581 = ray_21;
        param_353 = _e581;
        let _e582 = limit_9;
        param_354 = _e582;
        let _e583 = blendMarched_u0028_vi2_u003b_vi2_u003b_vf3_u003b_vf3_u003b_f1_u003b_vf4_u003b((&param_350), (&param_351), (&param_352), (&param_353), (&param_354), (&param_355));
        let _e584 = param_355;
        blended = _e584;
        phi_9214_ = _e583;
    }
    let _e586 = phi_9214_;
    if _e586 {
        let _e587 = blended;
        scattered_2 = _e587.xyz;
        let _e590 = blended[3u];
        transmittance_1 = _e590;
    } else {
        let _e591 = eye_13;
        param_356 = _e591;
        let _e592 = ray_21;
        param_357 = _e592;
        let _e593 = l_5;
        param_358 = _e593;
        let _e594 = limit_9;
        param_359 = _e594;
        let _e595 = steps_2;
        param_360 = _e595;
        let _e596 = offset_4;
        param_361 = _e596;
        let _e597 = tile_5;
        param_362 = _e597;
        march_u0028_vf3_u003b_vf3_u003b_vf3_u003b_f1_u003b_i1_u003b_f1_u003b_vi2_u003b_vf3_u003b_f1_u003b((&param_356), (&param_357), (&param_358), (&param_359), (&param_360), (&param_361), (&param_362), (&param_363), (&param_364));
        let _e598 = param_363;
        scattered_2 = _e598;
        let _e599 = param_364;
        transmittance_1 = _e599;
    }
    let _e603 = unnamed_1.fogData[52i][3u];
    if (i32(_e603) == 1i) {
        let _e606 = scattered_2;
        let _e609 = clamp(_e606, vec3(0f), vec3(65504f));
        let _e610 = transmittance_1;
        pixel = vec4<f32>(_e609.x, _e609.y, _e609.z, _e610);
        return;
    }
    let _e615 = transmittance_1;
    clearing_1 = _e615;
    smoke_1 = vec4<f32>(0f, 0f, 0f, 0f);
    air = vec4<f32>(0f, 0f, 0f, 1f);
    let _e616 = dist_2;
    smokeAt = _e616;
    let _e620 = unnamed_1.fogData[48i][3u];
    if (i32(_e620) > 0i) {
        let _e623 = texel_8;
        let _e624 = textureLoad(resolvedSmokeTexture, _e623, 0i);
        smoke_1 = _e624;
        let _e626 = smoke_1[3u];
        smoke_1[3u] = clamp(_e626, 0f, 1f);
        let _e629 = scattered_2;
        let _e630 = transmittance_1;
        air = vec4<f32>(_e629.x, _e629.y, _e629.z, _e630);
        let _e636 = smoke_1[3u];
        let _e637 = (_e636 > 0f);
        phi_9300_ = _e637;
        if !(_e637) {
            let _e639 = smoke_1;
            phi_9300_ = any((_e639.xyz > vec3<f32>(0f, 0f, 0f)));
        }
        let _e644 = phi_9300_;
        if _e644 {
            let _e645 = texel_8;
            let _e646 = textureLoad(accumulationLayerTexture, _e645, 0i);
            layered = _e646;
            let _e650 = unnamed_1.fogData[48i][3u];
            let _e655 = layered[((i32(_e650) - 1i) / 4i)];
            weight_16 = _e655;
            let _e656 = weight_16;
            if (_e656 > 0.0001f) {
                let _e661 = unnamed_1.fogData[48i][3u];
                let _e666 = layered[((i32(_e661) - 1i) & 3i)];
                let _e667 = weight_16;
                let _e669 = dist_2;
                smokeAt = clamp((_e666 / _e667), 0.001f, _e669);
            }
            let _e671 = smokeAt;
            let _e672 = limit_9;
            if (_e671 < _e672) {
                let _e674 = steps_2;
                let _e677 = eye_13;
                param_365 = _e677;
                let _e678 = ray_21;
                param_366 = _e678;
                let _e679 = l_5;
                param_367 = _e679;
                let _e680 = smokeAt;
                param_368 = _e680;
                param_369 = clamp((_e674 / 3i), 1i, 16i);
                let _e681 = offset_4;
                param_370 = _e681;
                let _e682 = tile_5;
                param_371 = _e682;
                march_u0028_vf3_u003b_vf3_u003b_vf3_u003b_f1_u003b_i1_u003b_f1_u003b_vi2_u003b_vf3_u003b_f1_u003b((&param_365), (&param_366), (&param_367), (&param_368), (&param_369), (&param_370), (&param_371), (&param_372), (&param_373));
                let _e683 = param_372;
                air[0u] = _e683.x;
                air[1u] = _e683.y;
                air[2u] = _e683.z;
                let _e690 = param_373;
                air[3u] = _e690;
            }
        }
    }
    let _e695 = unnamed_1.fogData[6i][1u];
    layer_5 = (_e695 > 0f);
    if NO_CLOUD_SHADOWS {
        layer_5 = false;
    }
    let _e697 = layer_5;
    if _e697 {
        let _e698 = eye_13;
        param_374 = _e698;
        let _e699 = ray_21;
        param_375 = _e699;
        let _e700 = cloudSpan_u0028_vf3_u003b_vf3_u003b((&param_374), (&param_375));
        span_6 = _e700;
        let _e701 = sky_1;
        if !(_e701) {
            let _e704 = span_6[1u];
            let _e705 = dist_2;
            span_6[1u] = min(_e704, _e705);
        }
        let _e709 = span_6[1u];
        let _e711 = span_6[0u];
        if (_e709 > _e711) {
            cloud_1 = vec4<f32>(0f, 0f, 0f, -1f);
            let _e716 = unnamed_1.fogData[49i][3u];
            let _e717 = (_e716 > 0.5f);
            phi_9418_ = _e717;
            if _e717 {
                let _e718 = sky_1;
                phi_9417_ = _e718;
                if !(_e718) {
                    let _e720 = dist_2;
                    let _e722 = span_6[1u];
                    phi_9417_ = (_e720 > _e722);
                }
                let _e725 = phi_9417_;
                phi_9418_ = _e725;
            }
            let _e727 = phi_9418_;
            if _e727 {
                let _e728 = gl_FragCoord_1;
                let _e730 = size_11;
                uv_7 = (_e728.xy / vec2<f32>(_e730));
                let _e736 = unnamed_1.fogData[50i][2u];
                if (_e736 > 0f) {
                    let _e740 = unnamed_1.fogMatrices[0i];
                    let _e741 = gl_FragCoord_1;
                    param_376 = (_e741.xy + vec2<f32>(1f, 0f));
                    let _e744 = size_11;
                    param_377 = _e744;
                    let _e745 = ndcAt_u0028_vf2_u003b_vi2_u003b((&param_376), (&param_377));
                    let _e746 = d_6;
                    right_2 = (_e740 * vec4<f32>(_e745.x, _e745.y, _e746, 1f));
                    let _e753 = unnamed_1.fogMatrices[0i];
                    let _e754 = gl_FragCoord_1;
                    param_378 = (_e754.xy + vec2<f32>(0f, 1f));
                    let _e757 = size_11;
                    param_379 = _e757;
                    let _e758 = ndcAt_u0028_vf2_u003b_vi2_u003b((&param_378), (&param_379));
                    let _e759 = d_6;
                    down_2 = (_e753 * vec4<f32>(_e758.x, _e758.y, _e759, 1f));
                    let _e764 = right_2;
                    let _e767 = right_2[3u];
                    let _e770 = eye_13;
                    let _e773 = ray_21;
                    let _e776 = size_11[0u];
                    let _e779 = down_2;
                    let _e782 = down_2[3u];
                    let _e785 = eye_13;
                    let _e788 = ray_21;
                    let _e791 = size_11[1u];
                    let _e794 = uv_7;
                    param_380 = _e794;
                    let _e795 = ray_21;
                    param_381 = _e795;
                    param_382 = ((normalize(((_e764.xyz / vec3(_e767)) - _e770)) - _e773) * f32(_e776));
                    param_383 = ((normalize(((_e779.xyz / vec3(_e782)) - _e785)) - _e788) * f32(_e791));
                    let _e796 = cloudStrokes_u0028_vf2_u003b_vf3_u003b_vf3_u003b_vf3_u003b((&param_380), (&param_381), (&param_382), (&param_383));
                    cloud_1 = _e796;
                } else {
                    let _e797 = uv_7;
                    param_384 = _e797;
                    let _e798 = cloudPicture_u0028_vf2_u003b((&param_384));
                    cloud_1 = _e798;
                }
            }
            let _e800 = cloud_1[3u];
            if (_e800 < 0f) {
                let _e802 = eye_13;
                param_385 = _e802;
                let _e803 = ray_21;
                param_386 = _e803;
                let _e804 = span_6;
                param_387 = _e804;
                let _e805 = offset_4;
                param_388 = _e805;
                let _e806 = marchClouds_u0028_vf3_u003b_vf3_u003b_vf2_u003b_f1_u003b((&param_385), (&param_386), (&param_387), (&param_388));
                cloud_1 = _e806;
            }
            let _e807 = transmittance_1;
            let _e808 = cloud_1;
            let _e811 = scattered_2;
            scattered_2 = (_e811 + (_e808.xyz * _e807));
            let _e814 = cloud_1[3u];
            let _e815 = transmittance_1;
            transmittance_1 = (_e815 * _e814);
            let _e817 = smokeAt;
            let _e819 = span_6[1u];
            if (_e817 > _e819) {
                let _e821 = air;
                let _e824 = air[3u];
                let _e825 = cloud_1;
                let _e828 = (_e821.xyz + (_e825.xyz * _e824));
                let _e830 = air[3u];
                let _e832 = cloud_1[3u];
                air = vec4<f32>(_e828.x, _e828.y, _e828.z, (_e830 * _e832));
            }
        }
    }
    glow_3 = vec3<f32>(0f, 0f, 0f);
    let _e841 = unnamed.weatherData[21i][0u];
    let _e845 = unnamed.weatherData[21i][1u];
    if ((_e841 + _e845) > 0f) {
        let _e851 = unnamed_1.fogMatrices[0i][0];
        let _e856 = size_11[0u];
        let _e859 = hit_1[3u];
        let _e861 = dist_2;
        pixelAngle_1 = ((2f * length(_e851.xyz)) / (f32(_e856) * max((abs(_e859) * _e861), 0.00000000000000000001f)));
        let _e866 = eye_13;
        param_389 = _e866;
        let _e867 = ray_21;
        param_390 = _e867;
        let _e868 = dist_2;
        param_391 = _e868;
        let _e869 = time_4;
        param_392 = _e869;
        let _e870 = l_5;
        param_393 = _e870;
        let _e871 = tile_5;
        param_394 = _e871;
        let _e872 = clouds_3;
        param_395 = _e872;
        let _e873 = clearing_1;
        param_396 = _e873;
        let _e874 = limit_9;
        param_397 = _e874;
        let _e875 = pixelAngle_1;
        param_398 = _e875;
        let _e876 = precipitation_u0028_vf3_u003b_vf3_u003b_f1_u003b_f1_u003b_vf3_u003b_vi2_u003b_b1_u003b_f1_u003b_f1_u003b_f1_u003b_vf3_u003b((&param_389), (&param_390), (&param_391), (&param_392), (&param_393), (&param_394), (&param_395), (&param_396), (&param_397), (&param_398), (&param_399));
        let _e877 = param_399;
        glow_3 = _e877;
        flakes = _e876;
        let _e878 = scattered_2;
        let _e880 = flakes[3u];
        let _e883 = flakes;
        scattered_2 = ((_e878 * (1f - _e880)) + _e883.xyz);
        let _e887 = flakes[3u];
        let _e889 = transmittance_1;
        transmittance_1 = (_e889 * (1f - _e887));
        let _e891 = air;
        let _e894 = flakes[3u];
        let _e897 = flakes;
        let _e899 = ((_e891.xyz * (1f - _e894)) + _e897.xyz);
        let _e901 = air[3u];
        let _e903 = flakes[3u];
        air = vec4<f32>(_e899.x, _e899.y, _e899.z, (_e901 * (1f - _e903)));
        let _e913 = unnamed_1.fogData[1i][3u];
        let _e914 = glow_3;
        glow_3 = (_e914 * _e913);
    }
    let _e916 = scattered_2;
    let _e920 = unnamed_1.fogData[1i][3u];
    radiance_1 = (_e916 * _e920);
    let _e922 = air;
    let _e927 = unnamed_1.fogData[1i][3u];
    nearer = (_e922.xyz * _e927);
    let _e930 = smoke_1[3u];
    open_2 = (1f - _e930);
    let _e935 = unnamed_1.fogData[4i][3u];
    if (_e935 > 0.5f) {
        let _e937 = radiance_1;
        let _e938 = open_2;
        let _e940 = nearer;
        let _e942 = smoke_1[3u];
        let _e945 = smoke_1;
        let _e948 = air[3u];
        let _e951 = glow_3;
        let _e955 = clamp(((((_e937 * _e938) + (_e940 * _e942)) + (_e945.xyz * _e948)) + _e951), vec3(0f), vec3(65504f));
        let _e956 = transmittance_1;
        let _e957 = open_2;
        pixel = vec4<f32>(_e955.x, _e955.y, _e955.z, (_e956 * _e957));
        return;
    }
    let _e963 = transmittance_1;
    coverage_1 = (1f - _e963);
    let _e965 = radiance_1;
    param_400 = _e965;
    let _e966 = coverage_1;
    param_401 = _e966;
    let _e967 = fogDisplay_u0028_vf3_u003b_f1_u003b((&param_400), (&param_401));
    display = _e967;
    let _e968 = display;
    let _e969 = offset_4;
    let _e972 = coverage_1;
    display = max((_e968 + vec3((((_e969 - 0.5f) / 255f) * _e972))), vec3(0f));
    let _e981 = unnamed_1.fogData[48i][3u];
    if (i32(_e981) > 0i) {
        let _e984 = display;
        let _e985 = open_2;
        let _e988 = air[3u];
        let _e990 = nearer;
        param_402 = _e990;
        param_403 = (1f - _e988);
        let _e991 = fogDisplay_u0028_vf3_u003b_f1_u003b((&param_402), (&param_403));
        let _e993 = smoke_1[3u];
        let _e996 = smoke_1;
        let _e999 = air[3u];
        display = (((_e984 * _e985) + (_e991 * _e993)) + (_e996.xyz * _e999));
    }
    let _e1002 = glow_3;
    param_404 = _e1002;
    let _e1003 = linearToSrgb_u0028_vf3_u003b((&param_404));
    added = (_e1003 * 0.5f);
    let _e1006 = added[0u];
    let _e1008 = added[1u];
    let _e1010 = added[2u];
    veil = min(_e1006, min(_e1008, _e1010));
    let _e1013 = display;
    let _e1014 = veil;
    let _e1017 = added;
    let _e1018 = ((_e1013 * (1f - _e1014)) + _e1017);
    let _e1019 = transmittance_1;
    let _e1020 = open_2;
    let _e1022 = veil;
    pixel = vec4<f32>(_e1018.x, _e1018.y, _e1018.z, ((_e1019 * _e1020) * (1f - _e1022)));
    return;
}

@fragment
fn main(@builtin(position) gl_FragCoord: vec4<f32>) -> @location(0) vec4<f32> {
    gl_FragCoord_1 = gl_FragCoord;
    main_1();
    let _e3 = pixel;
    return _e3;
}
