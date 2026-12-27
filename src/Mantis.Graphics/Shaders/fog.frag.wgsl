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
    let _e298 = (*c);
    (*c) = clamp(_e298, vec3(0f), vec3(1f));
    let _e302 = (*c);
    let _e307 = (*c);
    let _e309 = (*c);
    return select(((pow(_e302, vec3<f32>(0.41666666f, 0.41666666f, 0.41666666f)) * 1.055f) - vec3(0.055f)), (_e307 * 12.92f), (_e309 <= vec3<f32>(0.0031308f, 0.0031308f, 0.0031308f)));
}

fn fogDisplay_u0028_vf3_u003b_f1_u003b(radiance: ptr<function, vec3<f32>>, coverage: ptr<function, f32>) -> vec3<f32> {
    var local: vec3<f32>;
    var param: vec3<f32>;

    let _e301 = (*coverage);
    if (_e301 > 0.00001f) {
        let _e303 = (*radiance);
        let _e304 = (*coverage);
        param = (_e303 / vec3(_e304));
        let _e307 = linearToSrgb_u0028_vf3_u003b((&param));
        let _e308 = (*coverage);
        local = (_e307 * _e308);
    } else {
        local = vec3<f32>(0f, 0f, 0f);
    }
    let _e310 = local;
    return _e310;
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

    let _e312 = (*layer)[1u];
    let _e313 = (_e312 <= 0f);
    phi_426_ = _e313;
    if !(_e313) {
        let _e316 = (*map)[3u];
        phi_426_ = (_e316 <= 0f);
    }
    let _e319 = phi_426_;
    phi_434_ = _e319;
    if !(_e319) {
        let _e322 = (*l)[1u];
        phi_434_ = (_e322 <= 0.01f);
    }
    let _e325 = phi_434_;
    if _e325 {
        return 1f;
    }
    let _e327 = (*p)[1u];
    let _e329 = (*layer)[0u];
    let _e332 = (*layer)[1u];
    h = max(((_e327 - _e329) / _e332), 0f);
    let _e335 = h;
    if (_e335 >= 1f) {
        return 1f;
    }
    let _e337 = (*p);
    let _e339 = (*l);
    let _e342 = (*layer)[0u];
    let _e344 = (*p)[1u];
    let _e347 = (*l)[1u];
    let _e351 = (*layer);
    let _e355 = (*map)[0u];
    at = ((((_e337.xz + (_e339.xz * ((_e342 - _e344) / _e347))) - _e351.zw) * _e355) - vec2(0.5f));
    let _e359 = at;
    side = abs(((_e359 / vec2(127.5f)) - vec2(1f)));
    let _e366 = side[0u];
    let _e368 = side[1u];
    inside = (1f - smoothstep(0.85f, 0.99f, max(_e366, _e368)));
    let _e373 = (*map)[2u];
    light = _e373;
    let _e374 = inside;
    if (_e374 > 0f) {
        let _e376 = at;
        let _e379 = (*map)[1u];
        texel = (vec2<i32>(_e376) + vec2<i32>(i32(_e379), 0i));
        let _e383 = at;
        f = fract(_e383);
        let _e385 = texel;
        let _e386 = textureLoad(localLightDataTexture, _e385, 0i);
        let _e387 = texel;
        let _e389 = textureLoad(localLightDataTexture, (_e387 + vec2<i32>(1i, 0i)), 0i);
        let _e391 = f[0u];
        let _e394 = texel;
        let _e396 = textureLoad(localLightDataTexture, (_e394 + vec2<i32>(0i, 1i)), 0i);
        let _e397 = texel;
        let _e399 = textureLoad(localLightDataTexture, (_e397 + vec2<i32>(1i, 1i)), 0i);
        let _e401 = f[0u];
        let _e405 = f[1u];
        depth = mix(mix(_e386, _e389, vec4(_e391)), mix(_e396, _e399, vec4(_e401)), vec4(_e405));
        let _e408 = h;
        part = i32((4f * _e408));
        let _e411 = light;
        let _e412 = part;
        let _e414 = depth[_e412];
        let _e415 = part;
        if (_e415 < 3i) {
            let _e417 = part;
            let _e420 = depth[(_e417 + 1i)];
            local_1 = _e420;
        } else {
            local_1 = 0f;
        }
        let _e421 = local_1;
        let _e422 = h;
        let _e428 = inside;
        light = mix(_e411, exp(-(mix(_e414, _e421, fract((4f * _e422))))), _e428);
    }
    let _e430 = light;
    let _e432 = (*map)[3u];
    return mix(1f, _e430, _e432);
}

fn smokePass_u0028_vf4_u003b_vf4_u003b_f1_u003b(smokeNear: ptr<function, vec4<f32>>, smokeFar: ptr<function, vec4<f32>>, at_1: ptr<function, f32>) -> f32 {
    var k: i32;
    var before: f32;
    var local_2: f32;
    var local_3: f32;
    var smokeAfter: f32;
    var local_4: f32;

    let _e306 = (*at_1);
    (*at_1) = clamp(_e306, 0f, 8f);
    let _e308 = (*at_1);
    k = min(i32(_e308), 7i);
    let _e311 = k;
    if (_e311 == 0i) {
        local_2 = 0f;
    } else {
        let _e313 = k;
        if (_e313 <= 4i) {
            let _e315 = k;
            let _e318 = (*smokeNear)[(_e315 - 1i)];
            local_3 = _e318;
        } else {
            let _e319 = k;
            let _e322 = (*smokeFar)[(_e319 - 5i)];
            local_3 = _e322;
        }
        let _e323 = local_3;
        local_2 = _e323;
    }
    let _e324 = local_2;
    before = _e324;
    let _e325 = k;
    if (_e325 < 4i) {
        let _e327 = k;
        let _e329 = (*smokeNear)[_e327];
        local_4 = _e329;
    } else {
        let _e330 = k;
        let _e333 = (*smokeFar)[(_e330 - 4i)];
        local_4 = _e333;
    }
    let _e334 = local_4;
    smokeAfter = _e334;
    let _e335 = before;
    let _e336 = smokeAfter;
    let _e337 = (*at_1);
    let _e338 = k;
    return exp(-(mix(_e335, _e336, (_e337 - f32(_e338)))));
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
        let _e319 = unnamed.smokeMap[3i][2u];
        phi_1499_ = (_e319 < 0.5f);
    }
    let _e322 = phi_1499_;
    if _e322 {
        return 1f;
    }
    let _e325 = unnamed.smokeMap[2i];
    let _e326 = (*p_1);
    at_2 = dot(_e325, vec4<f32>(_e326.x, _e326.y, _e326.z, 1f));
    let _e334 = unnamed.smokeMap[0i];
    let _e335 = (*p_1);
    let _e343 = unnamed.smokeMap[1i];
    let _e344 = (*p_1);
    uv = vec2<f32>(dot(_e334, vec4<f32>(_e335.x, _e335.y, _e335.z, 1f)), dot(_e343, vec4<f32>(_e344.x, _e344.y, _e344.z, 1f)));
    let _e351 = at_2;
    let _e352 = (_e351 <= 0f);
    phi_1538_ = _e352;
    if !(_e352) {
        let _e354 = uv;
        phi_1538_ = any((_e354 < vec2<f32>(0f, 0f)));
    }
    let _e358 = phi_1538_;
    phi_1549_ = _e358;
    if !(_e358) {
        let _e360 = uv;
        let _e364 = unnamed.smokeMap[3i][1u];
        phi_1549_ = any((_e360 >= vec2((_e364 - 1f))));
    }
    let _e370 = phi_1549_;
    if _e370 {
        return 1f;
    }
    let _e371 = uv;
    a = vec2<i32>(_e371);
    side_1 = vec2<i32>(2i, 1i);
    let _e376 = unnamed.smokeMap[3i][0u];
    let _e379 = a;
    let _e380 = side_1;
    corner = (vec2<i32>(i32(_e376), 0i) + (_e379 * _e380));
    let _e383 = uv;
    let _e384 = a;
    f_1 = (_e383 - vec2<f32>(_e384));
    smokeNear_1 = vec4<f32>(0f, 0f, 0f, 0f);
    smokeFar_1 = vec4<f32>(0f, 0f, 0f, 0f);
    n = 0i;
    loop {
        let _e387 = n;
        if (_e387 < 4i) {
            let _e389 = n;
            let _e391 = n;
            smokeStep = vec2<i32>((_e389 & 1i), (_e391 >> u32(1i)));
            let _e395 = corner;
            let _e396 = smokeStep;
            let _e397 = side_1;
            texel_1 = (_e395 + (_e396 * _e397));
            let _e401 = smokeStep[0u];
            if (_e401 == 1i) {
                let _e404 = f_1[0u];
                local_5 = _e404;
            } else {
                let _e406 = f_1[0u];
                local_5 = (1f - _e406);
            }
            let _e408 = local_5;
            let _e410 = smokeStep[1u];
            if (_e410 == 1i) {
                let _e413 = f_1[1u];
                local_6 = _e413;
            } else {
                let _e415 = f_1[1u];
                local_6 = (1f - _e415);
            }
            let _e417 = local_6;
            share = (_e408 * _e417);
            let _e419 = share;
            let _e420 = texel_1;
            let _e421 = textureLoad(localLightDataTexture, _e420, 0i);
            let _e423 = smokeNear_1;
            smokeNear_1 = (_e423 + (_e421 * _e419));
            let _e425 = share;
            let _e426 = texel_1;
            let _e428 = textureLoad(localLightDataTexture, (_e426 + vec2<i32>(1i, 0i)), 0i);
            let _e430 = smokeFar_1;
            smokeFar_1 = (_e430 + (_e428 * _e425));
            continue;
        } else {
            break;
        }
        continuing {
            let _e432 = n;
            n = (_e432 + 1i);
        }
    }
    let _e434 = smokeNear_1;
    param_1 = _e434;
    let _e435 = smokeFar_1;
    param_2 = _e435;
    let _e436 = at_2;
    param_3 = _e436;
    let _e437 = smokePass_u0028_vf4_u003b_vf4_u003b_f1_u003b((&param_1), (&param_2), (&param_3));
    return _e437;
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

    let _e309 = unnamed.cascadeView[3u];
    count = i32(_e309);
    let _e311 = count;
    if (_e311 == 0i) {
        let _e315 = unnamed_1.fogMatrices[1i];
        let _e316 = (*p_2);
        c_1 = (_e315 * vec4<f32>(_e316.x, _e316.y, _e316.z, 1f));
        let _e322 = c_1;
        let _e325 = c_1[3u];
        q = (_e322.xyz / vec3(_e325));
        let _e328 = q;
        uv_1 = ((_e328.xy * 0.5f) + vec2(0.5f));
        let _e334 = uv_1[1u];
        uv_1[1u] = (1f - _e334);
        let _e337 = uv_1;
        let _e339 = any((_e337 < vec2<f32>(0f, 0f)));
        phi_1253_ = _e339;
        if !(_e339) {
            let _e341 = uv_1;
            phi_1253_ = any((_e341 > vec2<f32>(1f, 1f)));
        }
        let _e345 = phi_1253_;
        phi_1260_ = _e345;
        if !(_e345) {
            let _e348 = q[2u];
            phi_1260_ = (_e348 > 1f);
        }
        let _e351 = phi_1260_;
        if _e351 {
            return 1f;
        }
        let _e353 = q[2u];
        let _e355 = uv_1;
        let _e356 = textureSampleLevel(shadowMapTexture, shadowMapSampler, _e355, 0f);
        return step((_e353 - 0.0015f), _e356.x);
    }
    let _e359 = (*p_2);
    let _e362 = unnamed_1.fogData[0i];
    let _e366 = unnamed.cascadeView;
    depth_1 = dot((_e359 - _e362.xyz), _e366.xyz);
    i = 0i;
    loop {
        let _e369 = i;
        if (_e369 < 4i) {
            let _e371 = i;
            let _e372 = count;
            if (_e371 >= _e372) {
                break;
            }
            let _e374 = depth_1;
            let _e375 = i;
            let _e378 = unnamed.cascadeSplits[_e375];
            if (_e374 > _e378) {
                continue;
            }
            let _e380 = i;
            let _e383 = unnamed.cascadeMatrices[_e380];
            let _e384 = (*p_2);
            c_2 = (_e383 * vec4<f32>(_e384.x, _e384.y, _e384.z, 1f));
            let _e390 = c_2;
            uv_2 = ((_e390.xy * 0.5f) + vec2(0.5f));
            let _e396 = uv_2[1u];
            uv_2[1u] = (1f - _e396);
            let _e399 = uv_2;
            let _e401 = any((_e399 < vec2<f32>(0f, 0f)));
            phi_1339_ = _e401;
            if !(_e401) {
                let _e403 = uv_2;
                phi_1339_ = any((_e403 > vec2<f32>(1f, 1f)));
            }
            let _e407 = phi_1339_;
            phi_1346_ = _e407;
            if !(_e407) {
                let _e410 = c_2[2u];
                phi_1346_ = (_e410 > 1f);
            }
            let _e413 = phi_1346_;
            if _e413 {
                return 1f;
            }
            let _e415 = c_2[2u];
            let _e416 = i;
            let _e419 = unnamed.cascadeTexels[_e416];
            let _e421 = i;
            let _e424 = unnamed.cascadeDepths[_e421];
            z = (_e415 - ((1.5f * _e419) / _e424));
            let _e427 = z;
            let _e428 = i;
            let _e431 = uv_2[0u];
            let _e433 = count;
            let _e437 = uv_2[1u];
            let _e439 = textureSampleLevel(shadowMapTexture, shadowMapSampler, vec2<f32>(((f32(_e428) + _e431) / f32(_e433)), _e437), 0f);
            return step(_e427, _e439.x);
        } else {
            break;
        }
        continuing {
            let _e442 = i;
            i = (_e442 + 1i);
        }
    }
    return 1f;
}

fn pointFace_u0028_vf3_u003b(ray: ptr<function, vec3<f32>>) -> i32 {
    var a_1: vec3<f32>;
    var phi_1905_: bool;

    let _e299 = (*ray);
    a_1 = abs(_e299);
    let _e302 = a_1[0u];
    let _e304 = a_1[1u];
    let _e305 = (_e302 >= _e304);
    phi_1905_ = _e305;
    if _e305 {
        let _e307 = a_1[0u];
        let _e309 = a_1[2u];
        phi_1905_ = (_e307 >= _e309);
    }
    let _e312 = phi_1905_;
    if _e312 {
        let _e314 = (*ray)[0u];
        return select(1i, 0i, (_e314 >= 0f));
    }
    let _e318 = a_1[1u];
    let _e320 = a_1[2u];
    if (_e318 >= _e320) {
        let _e323 = (*ray)[1u];
        return select(3i, 2i, (_e323 >= 0f));
    }
    let _e327 = (*ray)[2u];
    return select(5i, 4i, (_e327 >= 0f));
}

fn lightTexel_u0028_i1_u003b(index: ptr<function, i32>) -> vec4<f32> {
    let _e298 = (*index);
    let _e300 = (*index);
    let _e304 = textureLoad(localLightDataTexture, vec2<i32>((_e298 & 255i), (_e300 >> u32(8i))), 0i);
    return _e304;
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

    let _e325 = unnamed.localLights[1i][3u];
    let _e327 = (*i_1);
    let _e331 = unnamed.localLights[0i][0u];
    smokeMore = (i32(_e325) + (3i * (_e327 - i32(_e331))));
    let _e336 = (*ray_1);
    let _e338 = smokeMore;
    param_4 = (_e338 + 1i);
    let _e340 = lightTexel_u0028_i1_u003b((&param_4));
    let _e343 = smokeMore;
    param_5 = (_e343 + 2i);
    let _e345 = lightTexel_u0028_i1_u003b((&param_5));
    at_3 = ((length(_e336) - _e340.w) * _e345.w);
    let _e348 = at_3;
    if (_e348 <= 0f) {
        return 1f;
    }
    let _e350 = (*ray_1);
    let _e352 = (*ray_1)[0u];
    let _e355 = (*ray_1)[1u];
    let _e359 = (*ray_1)[2u];
    o = (_e350 / vec3(max(((abs(_e352) + abs(_e355)) + abs(_e359)), 0.000000001f)));
    let _e366 = o[2u];
    if (_e366 >= 0f) {
        let _e368 = o;
        local_7 = _e368.xy;
    } else {
        let _e370 = o;
        let _e376 = o[0u];
        let _e380 = o[1u];
        local_7 = ((vec2(1f) - abs(_e370.yx)) * vec2<f32>(select(-1f, 1f, (_e376 >= 0f)), select(-1f, 1f, (_e380 >= 0f))));
    }
    let _e385 = local_7;
    q_1 = _e385;
    let _e386 = q_1;
    uv_3 = ((((_e386 * 0.5f) + vec2(0.5f)) * 64f) - vec2(0.5f));
    let _e393 = uv_3;
    first = floor(_e393);
    let _e395 = uv_3;
    let _e396 = first;
    f_2 = (_e395 - _e396);
    let _e401 = unnamed.smokeMap[3i][0u];
    let _e403 = (*smokeSlot);
    let _e416 = unnamed.smokeMap[3i][1u];
    let _e418 = (*smokeSlot);
    origin = vec2<i32>((i32(_e401) + (128i * (_e403 - (i32(floor((f32(_e403) / f32(2i)))) * 2i)))), (i32(_e416) + (64i * (_e418 / 2i))));
    smokeNear_2 = vec4<f32>(0f, 0f, 0f, 0f);
    smokeFar_2 = vec4<f32>(0f, 0f, 0f, 0f);
    n_1 = 0i;
    loop {
        let _e423 = n_1;
        if (_e423 < 4i) {
            let _e425 = n_1;
            let _e427 = n_1;
            smokeStep_1 = vec2<i32>((_e425 & 1i), (_e427 >> u32(1i)));
            let _e431 = first;
            let _e433 = smokeStep_1;
            texel_2 = (vec2<i32>(_e431) + _e433);
            let _e436 = smokeStep_1[0u];
            if (_e436 == 1i) {
                let _e439 = f_2[0u];
                local_8 = _e439;
            } else {
                let _e441 = f_2[0u];
                local_8 = (1f - _e441);
            }
            let _e443 = local_8;
            let _e445 = smokeStep_1[1u];
            if (_e445 == 1i) {
                let _e448 = f_2[1u];
                local_9 = _e448;
            } else {
                let _e450 = f_2[1u];
                local_9 = (1f - _e450);
            }
            let _e452 = local_9;
            share_1 = (_e443 * _e452);
            let _e455 = texel_2[0u];
            let _e456 = (_e455 < 0i);
            phi_1822_ = _e456;
            if !(_e456) {
                let _e459 = texel_2[0u];
                phi_1822_ = (_e459 > 63i);
            }
            let _e462 = phi_1822_;
            if _e462 {
                let _e464 = texel_2[0u];
                let _e467 = texel_2[1u];
                texel_2 = vec2<i32>(clamp(_e464, 0i, 63i), (63i - _e467));
            }
            let _e471 = texel_2[1u];
            let _e472 = (_e471 < 0i);
            phi_1841_ = _e472;
            if !(_e472) {
                let _e475 = texel_2[1u];
                phi_1841_ = (_e475 > 63i);
            }
            let _e478 = phi_1841_;
            if _e478 {
                let _e480 = texel_2[0u];
                let _e483 = texel_2[1u];
                texel_2 = vec2<i32>((63i - _e480), clamp(_e483, 0i, 63i));
            }
            let _e486 = origin;
            let _e487 = texel_2;
            texel_2 = (_e486 + (clamp(_e487, vec2<i32>(0i, 0i), vec2<i32>(63i, 63i)) * vec2<i32>(2i, 1i)));
            let _e491 = share_1;
            let _e492 = texel_2;
            let _e493 = textureLoad(localLightDataTexture, _e492, 0i);
            let _e495 = smokeNear_2;
            smokeNear_2 = (_e495 + (_e493 * _e491));
            let _e497 = share_1;
            let _e498 = texel_2;
            let _e500 = textureLoad(localLightDataTexture, (_e498 + vec2<i32>(1i, 0i)), 0i);
            let _e502 = smokeFar_2;
            smokeFar_2 = (_e502 + (_e500 * _e497));
            continue;
        } else {
            break;
        }
        continuing {
            let _e504 = n_1;
            n_1 = (_e504 + 1i);
        }
    }
    let _e506 = smokeNear_2;
    param_6 = _e506;
    let _e507 = smokeFar_2;
    param_7 = _e507;
    let _e508 = at_3;
    param_8 = _e508;
    let _e509 = smokePass_u0028_vf4_u003b_vf4_u003b_f1_u003b((&param_6), (&param_7), (&param_8));
    return _e509;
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

    let _e328 = (*kind);
    if (abs((_e328 - 0.5f)) > 1f) {
        let _e335 = unnamed.localLights[1i][3u];
        let _e337 = (*i_2);
        let _e341 = unnamed.localLights[0i][0u];
        param_9 = (i32(_e335) + (3i * (_e337 - i32(_e341))));
        let _e346 = lightTexel_u0028_i1_u003b((&param_9));
        local_10 = _e346;
    } else {
        local_10 = vec4<f32>(0f, 0f, 0f, 0f);
    }
    let _e347 = local_10;
    more = _e347;
    phi_1960_ = NO_SMOKE_SHADOWS;
    if !(NO_SMOKE_SHADOWS) {
        let _e350 = more[3u];
        phi_1960_ = (_e350 <= 0.5f);
    }
    let _e353 = phi_1960_;
    if _e353 {
        local_11 = 1f;
    } else {
        let _e355 = more[3u];
        let _e358 = (*p_3);
        let _e359 = (*position);
        let _e361 = (*i_2);
        param_10 = _e361;
        param_11 = (i32(_e355) - 1i);
        param_12 = (_e358 - _e359);
        let _e362 = smokeLamp_u0028_i1_u003b_i1_u003b_vf3_u003b((&param_10), (&param_11), (&param_12));
        local_11 = _e362;
    }
    let _e363 = local_11;
    seen = _e363;
    let _e364 = (*setting);
    if (_e364 <= 0.5f) {
        let _e366 = seen;
        return _e366;
    }
    let _e367 = textureDimensions(localShadowMapTexture, 0i);
    size = vec2<i32>(_e367);
    let _e370 = size[0u];
    edge = (_e370 / 6i);
    let _e372 = (*setting);
    slot = (i32(_e372) - 1i);
    let _e376 = size[1u];
    let _e377 = edge;
    rows = (_e376 / _e377);
    let _e379 = (*kind);
    let _e380 = (_e379 > 0.5f);
    phi_2013_ = _e380;
    if _e380 {
        let _e382 = more[2u];
        phi_2013_ = (_e382 <= 0f);
    }
    let _e385 = phi_2013_;
    if _e385 {
        local_12 = 0i;
    } else {
        let _e386 = (*p_3);
        let _e387 = (*position);
        param_13 = (_e386 - _e387);
        let _e389 = pointFace_u0028_vf3_u003b((&param_13));
        local_12 = _e389;
    }
    let _e390 = local_12;
    face = _e390;
    let _e391 = slot;
    let _e392 = rows;
    let _e394 = face;
    let _e396 = slot;
    let _e397 = rows;
    cell = vec2<i32>(((_e391 / _e392) + _e394), (_e396 - (i32(floor((f32(_e396) / f32(_e397)))) * _e397)));
    let _e409 = unnamed.localLights[0i][0u];
    let _e413 = cell[1u];
    let _e416 = cell[0u];
    at_4 = ((4i * i32(_e409)) + (4i * ((6i * _e413) + _e416)));
    let _e420 = at_4;
    param_14 = _e420;
    let _e421 = lightTexel_u0028_i1_u003b((&param_14));
    let _e422 = at_4;
    param_15 = (_e422 + 1i);
    let _e424 = lightTexel_u0028_i1_u003b((&param_15));
    let _e425 = at_4;
    param_16 = (_e425 + 2i);
    let _e427 = lightTexel_u0028_i1_u003b((&param_16));
    let _e428 = at_4;
    param_17 = (_e428 + 3i);
    let _e430 = lightTexel_u0028_i1_u003b((&param_17));
    let _e452 = (*p_3);
    clip = (mat4x4<f32>(vec4<f32>(_e421.x, _e421.y, _e421.z, _e421.w), vec4<f32>(_e424.x, _e424.y, _e424.z, _e424.w), vec4<f32>(_e427.x, _e427.y, _e427.z, _e427.w), vec4<f32>(_e430.x, _e430.y, _e430.z, _e430.w)) * vec4<f32>(_e452.x, _e452.y, _e452.z, 1f));
    let _e459 = clip[3u];
    if (_e459 <= 0f) {
        let _e461 = seen;
        return _e461;
    }
    let _e462 = clip;
    let _e465 = clip[3u];
    q_2 = (_e462.xyz / vec3(_e465));
    let _e469 = q_2[2u];
    let _e470 = (_e469 < 0f);
    phi_2113_ = _e470;
    if !(_e470) {
        let _e473 = q_2[2u];
        phi_2113_ = (_e473 > 1f);
    }
    let _e476 = phi_2113_;
    phi_2124_ = _e476;
    if !(_e476) {
        let _e478 = q_2;
        phi_2124_ = any((abs(_e478.xy) > vec2<f32>(1.00001f, 1.00001f)));
    }
    let _e484 = phi_2124_;
    if _e484 {
        let _e485 = seen;
        return _e485;
    }
    let _e486 = q_2;
    uv_4 = ((_e486.xy * 0.5f) + vec2(0.5f));
    let _e492 = uv_4[1u];
    uv_4[1u] = (1f - _e492);
    let _e495 = uv_4;
    let _e496 = edge;
    let _e500 = edge;
    texel_3 = clamp(vec2<i32>((_e495 * f32(_e496))), vec2<i32>(0i, 0i), vec2((_e500 - 1i)));
    let _e505 = q_2[2u];
    let _e506 = edge;
    let _e507 = cell;
    let _e510 = texel_3;
    let _e512 = textureLoad(localShadowMapTexture, ((vec2(_e506) * _e507) + _e510), 0i);
    lit = step(_e505, _e512.x);
    let _e515 = seen;
    let _e516 = lit;
    let _e517 = (*setting);
    return (_e515 * mix(_e516, 1f, fract(_e517)));
}

fn phase_u0028_f1_u003b_f1_u003b(g: ptr<function, f32>, c_3: ptr<function, f32>) -> f32 {
    var d: f32;

    let _e300 = (*g);
    let _e301 = (*g);
    let _e304 = (*g);
    let _e306 = (*c_3);
    d = ((1f + (_e300 * _e301)) - ((2f * _e304) * _e306));
    let _e309 = (*g);
    let _e310 = (*g);
    let _e313 = d;
    let _e315 = d;
    return ((1f - (_e309 * _e310)) / ((12.566371f * _e313) * sqrt(_e315)));
}

fn areaPhase_u0028_f1_u003b_vf3_u003b_vf3_u003b(g_1: ptr<function, f32>, ray_2: ptr<function, vec3<f32>>, mean: ptr<function, vec3<f32>>) -> f32 {
    var even: f32;
    var param_18: f32;
    var param_19: f32;

    let _e303 = (*mean);
    even = length(_e303);
    let _e305 = (*g_1);
    let _e306 = even;
    let _e308 = (*ray_2);
    let _e309 = (*mean);
    let _e312 = even;
    param_18 = (_e305 * _e306);
    param_19 = (-(dot(_e308, _e309)) / max(_e312, 0.000001f));
    let _e315 = phase_u0028_f1_u003b_f1_u003b((&param_18), (&param_19));
    return _e315;
}

fn areaEdge_u0028_vf3_u003b_vf3_u003b(a_2: ptr<function, vec3<f32>>, b: ptr<function, vec3<f32>>) -> vec3<f32> {
    var across: vec3<f32>;
    var sine: f32;
    var local_13: vec3<f32>;

    let _e302 = (*a_2);
    let _e303 = (*b);
    across = cross(_e302, _e303);
    let _e305 = across;
    sine = length(_e305);
    let _e307 = sine;
    if (_e307 > 0.0000001f) {
        let _e309 = across;
        let _e310 = sine;
        let _e311 = (*a_2);
        let _e312 = (*b);
        let _e316 = sine;
        local_13 = (_e309 * ((0.5f * atan2(_e310, dot(_e311, _e312))) / _e316));
    } else {
        local_13 = vec3<f32>(0f, 0f, 0f);
    }
    let _e319 = local_13;
    return _e319;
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

    let _e327 = (*axis);
    let _e328 = (*offset);
    ahead = dot(_e327, _e328);
    let _e330 = (*offset);
    let _e331 = (*offset);
    d2_ = dot(_e330, _e331);
    let _e333 = ahead;
    if (_e333 <= 0.00001f) {
        return vec4<f32>(0f, 0f, 0f, 0f);
    }
    let _e335 = (*side_2);
    wide = length(_e335);
    let _e337 = (*rise);
    tall = length(_e337);
    let _e339 = d2_;
    let _e340 = wide;
    let _e341 = wide;
    let _e343 = tall;
    let _e344 = tall;
    if (_e339 > (400f * max((_e340 * _e341), (_e343 * _e344)))) {
        let _e349 = (*offset);
        let _e350 = ahead;
        let _e351 = d2_;
        let _e357 = d2_;
        return (vec4<f32>(_e349.x, _e349.y, _e349.z, (_e350 / _e351)) * inverseSqrt(_e357));
    }
    let _e360 = (*offset);
    let _e361 = (*side_2);
    let _e363 = wide;
    x = (dot(_e360, _e361) / _e363);
    let _e365 = (*offset);
    let _e366 = (*rise);
    let _e368 = tall;
    y = (dot(_e365, _e366) / _e368);
    let _e370 = x;
    let _e371 = wide;
    let _e373 = x;
    let _e374 = wide;
    u = vec2<f32>((_e370 - _e371), (_e373 + _e374));
    let _e377 = y;
    let _e378 = tall;
    let _e380 = y;
    let _e381 = tall;
    v = vec2<f32>((_e377 - _e378), (_e380 + _e381));
    let _e384 = u;
    across_1 = _e384.xyxy;
    let _e386 = v;
    up = _e386.xxyy;
    let _e388 = across_1;
    let _e389 = up;
    let _e391 = ahead;
    let _e392 = across_1;
    let _e393 = across_1;
    let _e395 = up;
    let _e396 = up;
    let _e399 = ahead;
    let _e400 = ahead;
    corner_1 = atan(((_e388 * _e389) / (sqrt((((_e392 * _e393) + (_e395 * _e396)) + vec4((_e399 * _e400)))) * _e391)));
    let _e409 = corner_1[0u];
    let _e411 = corner_1[1u];
    let _e414 = corner_1[2u];
    let _e417 = corner_1[3u];
    angle = max((((_e409 - _e411) - _e414) + _e417), 0.000000001f);
    let _e420 = (*offset);
    let _e421 = (*side_2);
    let _e423 = (*rise);
    a_3 = normalize(((_e420 - _e421) - _e423));
    let _e426 = (*offset);
    let _e427 = (*side_2);
    let _e429 = (*rise);
    b_1 = normalize(((_e426 + _e427) - _e429));
    let _e432 = (*offset);
    let _e433 = (*side_2);
    let _e435 = (*rise);
    c_4 = normalize(((_e432 + _e433) + _e435));
    let _e438 = (*offset);
    let _e439 = (*side_2);
    let _e441 = (*rise);
    d_1 = normalize(((_e438 - _e439) + _e441));
    let _e444 = a_3;
    param_20 = _e444;
    let _e445 = b_1;
    param_21 = _e445;
    let _e446 = areaEdge_u0028_vf3_u003b_vf3_u003b((&param_20), (&param_21));
    let _e447 = b_1;
    param_22 = _e447;
    let _e448 = c_4;
    param_23 = _e448;
    let _e449 = areaEdge_u0028_vf3_u003b_vf3_u003b((&param_22), (&param_23));
    let _e451 = c_4;
    param_24 = _e451;
    let _e452 = d_1;
    param_25 = _e452;
    let _e453 = areaEdge_u0028_vf3_u003b_vf3_u003b((&param_24), (&param_25));
    let _e455 = d_1;
    param_26 = _e455;
    let _e456 = a_3;
    param_27 = _e456;
    let _e457 = areaEdge_u0028_vf3_u003b_vf3_u003b((&param_26), (&param_27));
    flow = (((_e446 + _e449) + _e453) + _e457);
    let _e459 = flow;
    let _e460 = (*axis);
    let _e464 = flow;
    flow = (_e464 * select(1f, -1f, (dot(_e459, _e460) < 0f)));
    let _e466 = flow;
    let _e467 = angle;
    let _e468 = flow;
    let _e472 = (_e466 / vec3(max(_e467, length(_e468))));
    let _e473 = angle;
    let _e474 = (*size_1);
    return vec4<f32>(_e472.x, _e472.y, _e472.z, min((_e473 / _e474), 100f));
}

fn ownFalloff_u0028_i1_u003b_f1_u003b_f1_u003b(i_3: ptr<function, i32>, kind_1: ptr<function, f32>, d2_1: ptr<function, f32>) -> f32 {
    var power: f32;
    var param_28: i32;
    var local_14: f32;

    let _e303 = (*kind_1);
    if (abs((_e303 - 0.5f)) < 1f) {
        return 1f;
    }
    let _e310 = unnamed.localLights[1i][3u];
    let _e312 = (*i_3);
    let _e316 = unnamed.localLights[0i][0u];
    param_28 = (i32(_e310) + (3i * (_e312 - i32(_e316))));
    let _e321 = lightTexel_u0028_i1_u003b((&param_28));
    power = _e321.y;
    let _e323 = power;
    if (_e323 == 0f) {
        local_14 = 1f;
    } else {
        let _e325 = (*d2_1);
        let _e327 = power;
        local_14 = pow(max(_e325, 0.0001f), _e327);
    }
    let _e329 = local_14;
    return _e329;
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

    let _e366 = unnamed.localLights[0i][0u];
    if (_e366 < 0.5f) {
        return vec3<f32>(0f, 0f, 0f);
    }
    let _e370 = unnamed.localLights[1i];
    grid = _e370;
    let _e373 = unnamed.localLights[2i];
    slices = _e373;
    let _e374 = (*range);
    let _e376 = slices[0u];
    if (_e374 <= _e376) {
        local_15 = 0i;
    } else {
        let _e378 = (*range);
        let _e380 = slices[0u];
        let _e384 = slices[1u];
        local_15 = i32(floor((log((_e378 / _e380)) * _e384)));
    }
    let _e388 = local_15;
    slice = _e388;
    let _e389 = slice;
    let _e391 = grid[2u];
    if (_e389 >= i32(_e391)) {
        return vec3<f32>(0f, 0f, 0f);
    }
    let _e394 = slice;
    let _e396 = grid[1u];
    let _e400 = (*tile)[1u];
    let _e403 = grid[0u];
    let _e407 = (*tile)[0u];
    cluster = ((((_e394 * i32(_e396)) + _e400) * i32(_e403)) + _e407);
    let _e410 = grid[3u];
    let _e412 = cluster;
    param_29 = (i32(_e410) + (_e412 / 2i));
    let _e415 = lightTexel_u0028_i1_u003b((&param_29));
    ranges = _e415;
    let _e416 = cluster;
    if ((_e416 & 1i) == 0i) {
        let _e419 = ranges;
        local_16 = _e419.xy;
    } else {
        let _e421 = ranges;
        local_16 = _e421.zw;
    }
    let _e423 = local_16;
    entry = _e423;
    let _e425 = entry[0u];
    first_1 = i32(_e425);
    let _e428 = entry[1u];
    count_1 = i32(_e428);
    sum = vec3<f32>(0f, 0f, 0f);
    k_1 = 0i;
    loop {
        let _e430 = k_1;
        let _e431 = count_1;
        if (_e430 < _e431) {
            let _e433 = first_1;
            let _e434 = k_1;
            item = (_e433 + _e434);
            let _e437 = slices[2u];
            let _e439 = item;
            param_30 = (i32(_e437) + (_e439 / 4i));
            let _e442 = lightTexel_u0028_i1_u003b((&param_30));
            let _e443 = item;
            let _e444 = (_e443 & 3i);
            i_4 = i32(select(select(select(_e442[0i], _e442[1i], (1i == _e444)), _e442[2i], (2i == _e444)), _e442[3i], (3i == _e444)));
            let _e460 = i_4;
            param_31 = (4i * _e460);
            let _e462 = lightTexel_u0028_i1_u003b((&param_31));
            source = _e462;
            let _e463 = i_4;
            param_32 = ((4i * _e463) + 1i);
            let _e466 = lightTexel_u0028_i1_u003b((&param_32));
            intensity = _e466;
            let _e467 = source;
            let _e469 = (*p_4);
            delta = (_e467.xyz - _e469);
            let _e471 = delta;
            let _e472 = delta;
            d2_2 = dot(_e471, _e472);
            let _e475 = source[3u];
            let _e477 = source[3u];
            r2_ = (_e475 * _e477);
            let _e479 = d2_2;
            let _e481 = d2_2;
            let _e482 = r2_;
            if ((_e479 <= 0.00000000000000000001f) || (_e481 >= _e482)) {
                continue;
            }
            let _e485 = delta;
            let _e486 = d2_2;
            toward = (_e485 * inverseSqrt(_e486));
            scattered = 0f;
            let _e489 = d2_2;
            let _e490 = r2_;
            ratio = (_e489 / _e490);
            let _e492 = ratio;
            let _e493 = ratio;
            cutoff = max(0f, (1f - (_e492 * _e493)));
            let _e497 = cutoff;
            let _e498 = cutoff;
            let _e500 = d2_2;
            let _e503 = i_4;
            param_33 = _e503;
            let _e505 = intensity[3u];
            param_34 = _e505;
            let _e506 = d2_2;
            param_35 = _e506;
            let _e507 = ownFalloff_u0028_i1_u003b_f1_u003b_f1_u003b((&param_33), (&param_34), (&param_35));
            attenuation = (((_e497 * _e498) / max(_e500, 0.01f)) * _e507);
            let _e509 = i_4;
            param_36 = ((4i * _e509) + 3i);
            let _e512 = lightTexel_u0028_i1_u003b((&param_36));
            settings = _e512;
            let _e514 = grid[3u];
            let _e516 = i_4;
            let _e520 = unnamed.localLights[0i][0u];
            more_1 = (i32(_e514) + (3i * (_e516 - i32(_e520))));
            let _e526 = intensity[3u];
            if (_e526 > 1.5f) {
                let _e528 = more_1;
                param_37 = _e528;
                let _e529 = lightTexel_u0028_i1_u003b((&param_37));
                local_17 = _e529.z;
            } else {
                local_17 = 0f;
            }
            let _e531 = local_17;
            size_2 = _e531;
            let _e532 = size_2;
            if (_e532 > 0f) {
                let _e534 = i_4;
                param_38 = ((4i * _e534) + 2i);
                let _e537 = lightTexel_u0028_i1_u003b((&param_38));
                axis_1 = _e537.xyz;
                let _e539 = delta;
                let _e541 = more_1;
                param_39 = (_e541 + 1i);
                let _e543 = lightTexel_u0028_i1_u003b((&param_39));
                let _e544 = more_1;
                param_40 = (_e544 + 2i);
                let _e546 = lightTexel_u0028_i1_u003b((&param_40));
                param_41 = -(_e539);
                let _e547 = axis_1;
                param_42 = _e547;
                param_43 = _e543.xyz;
                param_44 = _e546.xyz;
                let _e550 = size_2;
                param_45 = _e550;
                let _e551 = areaGlow_u0028_vf3_u003b_vf3_u003b_vf3_u003b_vf3_u003b_f1_u003b((&param_41), (&param_42), (&param_43), (&param_44), (&param_45));
                glow = _e551;
                let _e553 = glow[3u];
                if (_e553 <= 0f) {
                    continue;
                }
                let _e555 = d2_2;
                let _e558 = glow[3u];
                let _e560 = attenuation;
                attenuation = (_e560 * (max(_e555, 0.01f) * _e558));
                let _e562 = (*g_2);
                param_46 = _e562;
                let _e563 = (*ray_3);
                param_47 = _e563;
                let _e564 = glow;
                param_48 = _e564.xyz;
                let _e566 = areaPhase_u0028_f1_u003b_vf3_u003b_vf3_u003b((&param_46), (&param_47), (&param_48));
                scattered = _e566;
            } else {
                let _e568 = intensity[3u];
                if (_e568 > 0.5f) {
                    let _e570 = i_4;
                    param_49 = ((4i * _e570) + 2i);
                    let _e573 = lightTexel_u0028_i1_u003b((&param_49));
                    cone = _e573;
                    let _e574 = cone;
                    let _e576 = toward;
                    angle_1 = dot(_e574.xyz, -(_e576));
                    let _e579 = angle_1;
                    let _e581 = cone[3u];
                    if (_e579 <= _e581) {
                        continue;
                    }
                    let _e584 = settings[0u];
                    let _e586 = cone[3u];
                    if (_e584 > _e586) {
                        let _e589 = cone[3u];
                        let _e591 = settings[0u];
                        let _e592 = angle_1;
                        let _e594 = attenuation;
                        attenuation = (_e594 * smoothstep(_e589, _e591, _e592));
                    }
                }
            }
            let _e597 = settings[2u];
            let _e598 = size_2;
            if (_e598 > 0f) {
                let _e600 = scattered;
                local_18 = _e600;
            } else {
                let _e601 = (*ray_3);
                let _e602 = toward;
                let _e604 = (*g_2);
                param_50 = _e604;
                param_51 = dot(_e601, _e602);
                let _e605 = phase_u0028_f1_u003b_f1_u003b((&param_50), (&param_51));
                local_18 = _e605;
            }
            let _e606 = local_18;
            let _e608 = attenuation;
            attenuation = (_e608 * (_e597 * _e606));
            let _e610 = attenuation;
            let _e611 = (_e610 > 0f);
            phi_2801_ = _e611;
            if _e611 {
                let _e613 = settings[1u];
                phi_2801_ = (_e613 > 0.5f);
            }
            let _e616 = phi_2801_;
            if _e616 {
                let _e617 = i_4;
                param_52 = _e617;
                let _e619 = settings[1u];
                param_53 = _e619;
                let _e621 = intensity[3u];
                param_54 = _e621;
                let _e622 = source;
                param_55 = _e622.xyz;
                let _e624 = (*p_4);
                param_56 = _e624;
                let _e625 = lampVisibility_u0028_i1_u003b_f1_u003b_f1_u003b_vf3_u003b_vf3_u003b((&param_52), (&param_53), (&param_54), (&param_55), (&param_56));
                let _e626 = attenuation;
                attenuation = (_e626 * _e625);
            }
            let _e628 = intensity;
            let _e630 = attenuation;
            let _e632 = sum;
            sum = (_e632 + (_e628.xyz * _e630));
            continue;
        } else {
            break;
        }
        continuing {
            let _e634 = k_1;
            k_1 = (_e634 + 1i);
        }
    }
    let _e636 = sum;
    return _e636;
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

    let _e320 = unnamed_1.fogData[5i];
    let _e326 = unnamed.weatherData[1i][2u];
    let _e329 = unnamed.weatherData[3i];
    sky = ((_e320.xyz * 3.1415927f) + (_e329.xyz * _e326));
    let _e336 = unnamed_1.fogData[4i][1u];
    if (_e336 > 0f) {
        let _e341 = unnamed_1.fogData[4i][1u];
        let _e343 = (*p_5);
        param_57 = _e343;
        let _e344 = (*t);
        param_58 = _e344;
        let _e345 = (*tile_1);
        param_59 = _e345;
        let _e346 = (*ray_4);
        param_60 = _e346;
        param_61 = 0f;
        let _e347 = localScatter_u0028_vf3_u003b_f1_u003b_vi2_u003b_vf3_u003b_f1_u003b((&param_57), (&param_58), (&param_59), (&param_60), (&param_61));
        let _e349 = sky;
        sky = (_e349 + (_e347 * (_e341 * 4f)));
    }
    let _e352 = (*l_1)[1u];
    lit_1 = (0.5f * max(_e352, 0f));
    let _e355 = lit_1;
    if (_e355 > 0f) {
        let _e357 = (*p_5);
        param_62 = _e357;
        let _e358 = sunShadow_u0028_vf3_u003b((&param_62));
        let _e359 = (*p_5);
        param_63 = _e359;
        let _e360 = smokeSun_u0028_vf3_u003b((&param_63));
        let _e362 = lit_1;
        lit_1 = (_e362 * (_e358 * _e360));
    }
    let _e364 = (*clouds);
    let _e365 = lit_1;
    if (_e364 && (_e365 > 0f)) {
        let _e368 = (*p_5);
        param_64 = _e368;
        let _e369 = (*l_1);
        param_65 = _e369;
        let _e371 = unnamed.cloudLayer;
        param_66 = _e371;
        let _e373 = unnamed.cloudMap;
        param_67 = _e373;
        let _e374 = cloudShadow_u0028_vf3_u003b_vf3_u003b_vf4_u003b_vf4_u003b((&param_64), (&param_65), (&param_66), (&param_67));
        let _e375 = lit_1;
        lit_1 = (_e375 * _e374);
    }
    let _e379 = unnamed.weatherData[20i];
    let _e381 = sky;
    let _e382 = (*sun);
    let _e383 = lit_1;
    let _e387 = unnamed_1.fogData[48i];
    return (_e379.xyz * (_e381 + (_e387.xyz * (_e382 * _e383))));
}

fn rainHeight_u0028_vi2_u003b_i1_u003b(at_5: ptr<function, vec2<i32>>, layer_1: ptr<function, i32>) -> f32 {
    var side_3: i32;

    let _e303 = unnamed.rainMap[2i][1u];
    side_3 = i32(_e303);
    let _e305 = side_3;
    let _e307 = (*at_5);
    (*at_5) = (_e307 & vec2((_e305 - 1i)));
    let _e310 = (*layer_1);
    let _e311 = side_3;
    let _e317 = (*at_5)[0u];
    let _e322 = (*at_5)[1u];
    let _e324 = textureLoad(localLightDataTexture, vec2<i32>(((256i + (_e310 * (_e311 >> u32(2i)))) + (_e317 >> u32(2i))), _e322), 0i);
    let _e326 = (*at_5)[0u];
    let _e327 = (_e326 & 3i);
    return select(select(select(_e324[0i], _e324[1i], (1i == _e327)), _e324[2i], (2i == _e327)), _e324[3i], (3i == _e327));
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

    let _e318 = (*layer_2);
    if (_e318 == 0i) {
        let _e323 = unnamed.rainMap[2i][2u];
        local_19 = _e323;
    } else {
        let _e327 = unnamed.rainMap[2i][3u];
        local_19 = _e327;
    }
    let _e328 = local_19;
    if (_e328 < 0.5f) {
        return 0f;
    }
    let _e330 = (*layer_2);
    let _e333 = unnamed.rainMap[_e330];
    window = _e333;
    let _e334 = (*p_6);
    let _e336 = window;
    let _e339 = (*p_6)[1u];
    let _e345 = unnamed.rainMap[2i][0u];
    let _e348 = (*n_2);
    at_6 = ((((_e334.xz + (_e336.zw * _e339)) / vec2(_e345)) + (_e348.xz * 1.5f)) - vec2(0.5f));
    let _e355 = (*p_6)[1u];
    let _e359 = unnamed.rainMap[2i][0u];
    let _e362 = (*n_2)[1u];
    height = (_e355 + ((1.5f * _e359) * _e362));
    let _e365 = at_6;
    first_2 = floor(_e365);
    let _e367 = first_2;
    let _e368 = window;
    inside_1 = (_e367 - _e368.xy);
    let _e371 = inside_1;
    let _e373 = any((_e371 < vec2<f32>(0f, 0f)));
    phi_835_ = _e373;
    if !(_e373) {
        let _e375 = inside_1;
        let _e379 = unnamed.rainMap[2i][1u];
        phi_835_ = any((_e375 >= vec2((_e379 - 1f))));
    }
    let _e385 = phi_835_;
    if _e385 {
        return 0f;
    }
    let _e386 = first_2;
    texel_4 = vec2<i32>(_e386);
    let _e388 = at_6;
    let _e389 = first_2;
    f_3 = (_e388 - _e389);
    let _e391 = texel_4;
    param_68 = _e391;
    let _e392 = (*layer_2);
    param_69 = _e392;
    let _e393 = rainHeight_u0028_vi2_u003b_i1_u003b((&param_68), (&param_69));
    let _e394 = texel_4;
    param_70 = (_e394 + vec2<i32>(1i, 0i));
    let _e396 = (*layer_2);
    param_71 = _e396;
    let _e397 = rainHeight_u0028_vi2_u003b_i1_u003b((&param_70), (&param_71));
    let _e398 = texel_4;
    param_72 = (_e398 + vec2<i32>(0i, 1i));
    let _e400 = (*layer_2);
    param_73 = _e400;
    let _e401 = rainHeight_u0028_vi2_u003b_i1_u003b((&param_72), (&param_73));
    let _e402 = texel_4;
    param_74 = (_e402 + vec2<i32>(1i, 1i));
    let _e404 = (*layer_2);
    param_75 = _e404;
    let _e405 = rainHeight_u0028_vi2_u003b_i1_u003b((&param_74), (&param_75));
    above = vec4<f32>(_e393, _e397, _e401, _e405);
    let _e407 = above;
    let _e408 = height;
    covered = select(vec4<f32>(0f, 0f, 0f, 0f), vec4<f32>(1f, 1f, 1f, 1f), (_e407 > vec4(_e408)));
    let _e413 = covered[0u];
    let _e415 = covered[1u];
    let _e417 = f_3[0u];
    let _e420 = covered[2u];
    let _e422 = covered[3u];
    let _e424 = f_3[0u];
    let _e427 = f_3[1u];
    return mix(mix(_e413, _e415, _e417), mix(_e420, _e422, _e424), _e427);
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

    let _e311 = unnamed.weatherData[1i][3u];
    count_2 = i32(_e311);
    let _e315 = unnamed.weatherData[2i];
    let _e320 = unnamed.weatherData[3i][3u];
    slant = (_e315.xy / vec2(max(_e320, 0.001f)));
    cover = 0f;
    i_5 = 0i;
    loop {
        let _e324 = i_5;
        if (_e324 < 8i) {
            let _e326 = i_5;
            let _e327 = count_2;
            if (_e326 >= _e327) {
                break;
            }
            let _e329 = i_5;
            let _e334 = unnamed.weatherData[(4i + (2i * _e329))];
            lo = _e334.xyz;
            let _e336 = i_5;
            let _e341 = unnamed.weatherData[(5i + (2i * _e336))];
            hi = _e341.xyz;
            let _e344 = lo[1u];
            let _e346 = (*p_7)[1u];
            h_1 = (_e344 - _e346);
            let _e348 = h_1;
            if (_e348 < 0f) {
                continue;
            }
            let _e350 = (*p_7);
            let _e352 = slant;
            let _e353 = h_1;
            q_3 = (_e350.xz - (_e352 * _e353));
            let _e357 = q_3[0u];
            let _e359 = lo[0u];
            let _e362 = hi[0u];
            let _e364 = q_3[0u];
            let _e368 = q_3[1u];
            let _e370 = lo[2u];
            let _e373 = hi[2u];
            let _e375 = q_3[1u];
            inside_2 = min(min((_e357 - _e359), (_e362 - _e364)), min((_e368 - _e370), (_e373 - _e375)));
            let _e379 = h_1;
            edge_1 = (0.08f + (0.03f * _e379));
            let _e382 = cover;
            let _e383 = edge_1;
            let _e385 = edge_1;
            let _e386 = inside_2;
            cover = max(_e382, smoothstep(-(_e383), _e385, _e386));
            continue;
        } else {
            break;
        }
        continuing {
            let _e389 = i_5;
            i_5 = (_e389 + 1i);
        }
    }
    let _e391 = cover;
    return _e391;
}

fn airCover_u0028_vf3_u003b_i1_u003b(p_8: ptr<function, vec3<f32>>, layer_3: ptr<function, i32>) -> f32 {
    var param_76: vec3<f32>;
    var param_77: vec3<f32>;
    var param_78: vec3<f32>;
    var param_79: i32;

    let _e303 = (*p_8);
    param_76 = _e303;
    let _e304 = shelterCover_u0028_vf3_u003b((&param_76));
    let _e305 = (*p_8);
    param_77 = _e305;
    param_78 = vec3<f32>(0f, 1f, 0f);
    let _e306 = (*layer_3);
    param_79 = _e306;
    let _e307 = mapCover_u0028_vf3_u003b_vf3_u003b_i1_u003b((&param_77), (&param_78), (&param_79));
    return max(_e304, _e307);
}

fn hash21_u0028_vf2_u003b(p_9: ptr<function, vec2<f32>>) -> f32 {
    var a_4: vec3<f32>;

    let _e299 = (*p_9);
    a_4 = fract((_e299.xyx * vec3<f32>(0.1031f, 0.103f, 0.0973f)));
    let _e303 = a_4;
    let _e304 = a_4;
    let _e309 = a_4;
    a_4 = (_e309 + vec3(dot(_e303, (_e304.yzx + vec3(33.33f)))));
    let _e313 = a_4[0u];
    let _e315 = a_4[1u];
    let _e318 = a_4[2u];
    return fract(((_e313 + _e315) * _e318));
}

fn noise2_u0028_vf2_u003b(p_10: ptr<function, vec2<f32>>) -> f32 {
    var q_4: vec2<f32>;
    var f_4: vec2<f32>;
    var param_80: vec2<f32>;
    var param_81: vec2<f32>;
    var param_82: vec2<f32>;
    var param_83: vec2<f32>;

    let _e304 = (*p_10);
    q_4 = floor(_e304);
    let _e306 = (*p_10);
    f_4 = fract(_e306);
    let _e308 = f_4;
    let _e309 = f_4;
    let _e311 = f_4;
    f_4 = ((_e308 * _e309) * (vec2(3f) - (_e311 * 2f)));
    let _e316 = q_4;
    param_80 = _e316;
    let _e317 = hash21_u0028_vf2_u003b((&param_80));
    let _e318 = q_4;
    param_81 = (_e318 + vec2<f32>(1f, 0f));
    let _e320 = hash21_u0028_vf2_u003b((&param_81));
    let _e322 = f_4[0u];
    let _e324 = q_4;
    param_82 = (_e324 + vec2<f32>(0f, 1f));
    let _e326 = hash21_u0028_vf2_u003b((&param_82));
    let _e327 = q_4;
    param_83 = (_e327 + vec2<f32>(1f, 1f));
    let _e329 = hash21_u0028_vf2_u003b((&param_83));
    let _e331 = f_4[0u];
    let _e334 = f_4[1u];
    return mix(mix(_e317, _e320, _e322), mix(_e326, _e329, _e331), _e334);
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
    let _e403 = unnamed.weatherData[21i][0u];
    rain = _e403;
    let _e407 = unnamed.weatherData[21i][1u];
    snow = _e407;
    let _e411 = unnamed.weatherData[21i][2u];
    heavy = min((fract(_e411) * 1.001f), 1f);
    let _e418 = unnamed.weatherData[21i][2u];
    deep = (floor(_e418) / 16f);
    let _e424 = unnamed.weatherData[21i][3u];
    varied = (_e424 - (floor((_e424 / 2f)) * 2f));
    let _e432 = unnamed.weatherData[21i][3u];
    painted = (floor((_e432 / 2f)) / 16f);
    let _e436 = (*ray_5);
    let _e438 = (*ray_5);
    flat2_ = dot(_e436.xz, _e438.xz);
    let _e441 = rain;
    let _e442 = snow;
    let _e445 = flat2_;
    if (((_e441 + _e442) <= 0f) || (_e445 < 0.0001f)) {
        return vec4<f32>(0f, 0f, 0f, 0f);
    }
    let _e448 = flat2_;
    flatLength = sqrt(_e448);
    let _e451 = (*ray_5)[2u];
    let _e453 = (*ray_5)[0u];
    angle_2 = atan2(_e451, _e453);
    let _e456 = (*ray_5)[2u];
    let _e459 = (*ray_5)[0u];
    let _e461 = flatLength;
    tangent = (vec2<f32>(-(_e456), _e459) / vec2(_e461));
    sum_1 = vec3<f32>(0f, 0f, 0f);
    covered_1 = 0f;
    let _e464 = painted;
    layers = select(6i, 5i, (_e464 > 0f));
    layer_4 = 0i;
    loop {
        let _e467 = layer_4;
        let _e468 = layers;
        if (_e467 < _e468) {
            let _e470 = layer_4;
            radius = (1.5f * exp2(f32(_e470)));
            let _e474 = radius;
            let _e475 = flatLength;
            t_1 = (_e474 / _e475);
            let _e477 = t_1;
            let _e478 = (*dist);
            if (_e477 >= _e478) {
                break;
            }
            let _e480 = (*eye);
            let _e481 = (*ray_5);
            let _e482 = t_1;
            p_11 = (_e480 + (_e481 * _e482));
            let _e485 = angle_2;
            let _e486 = radius;
            u_1 = (_e485 * _e486);
            let _e488 = layer_4;
            seed = (f32(_e488) * 13.7f);
            let _e492 = p_11[1u];
            let _e494 = (*eye)[1u];
            let _e498 = unnamed.weatherData[2i];
            let _e500 = tangent;
            lean = ((_e492 - _e494) * dot(_e498.xy, _e500));
            let _e504 = p_11[1u];
            let _e506 = (*eye)[1u];
            let _e510 = unnamed.weatherData[2i];
            let _e512 = (*ray_5);
            let _e516 = flatLength;
            let _e517 = radius;
            turn = (((_e504 - _e506) * dot(_e510.xy, _e512.xz)) / (_e516 * _e517));
            let _e520 = covered_1;
            let _e522 = (*clearing);
            let _e524 = t_1;
            let _e525 = (*limit);
            seen_1 = ((1f - _e520) * pow(max(_e522, 0.000001f), min((_e524 / _e525), 1f)));
            let _e530 = rain;
            if (_e530 > 0f) {
                let _e532 = painted;
                height_1 = mix(1.2f, 3.4f, _e532);
                let _e534 = layer_4;
                off = (f32(_e534) / 5f);
                let _e537 = heavy;
                let _e540 = off;
                let _e542 = deep;
                let _e544 = painted;
                streak = mix(mix((0.5f + (0.55f * _e537)), mix(0.24f, 0.85f, _e540), _e542), 2.1f, _e544);
                let _e546 = radius;
                let _e548 = deep;
                let _e550 = radius;
                let _e553 = painted;
                let _e557 = heavy;
                around = floor(((6.2831855f * _e546) / (((0.09f + (mix(0.02f, 0.014f, _e548) * _e550)) * (1f + (2.4f * _e553))) / (1f + (0.8f * _e557)))));
                let _e563 = radius;
                let _e565 = around;
                width = ((6.2831855f * _e563) / _e565);
                let _e567 = u_1;
                let _e568 = lean;
                let _e571 = width;
                x_1 = ((_e567 + (_e568 / 9f)) / _e571);
                let _e573 = x_1;
                let _e574 = floor(_e573);
                let _e575 = around;
                column = (_e574 - (floor((_e574 / _e575)) * _e575));
                let _e581 = p_11[1u];
                let _e582 = (*time_1);
                let _e585 = height_1;
                let _e587 = column;
                let _e588 = seed;
                param_84 = vec2<f32>(_e587, (_e588 + 5.3f));
                let _e591 = hash21_u0028_vf2_u003b((&param_84));
                y_1 = (((_e581 + (9f * _e582)) / _e585) + _e591);
                let _e593 = column;
                let _e594 = y_1;
                let _e597 = seed;
                cell_1 = (vec2<f32>(_e593, floor(_e594)) + vec2(_e597));
                let _e600 = angle_2;
                let _e602 = (*time_1);
                let _e605 = seed;
                let _e610 = angle_2;
                let _e612 = (*time_1);
                let _e615 = seed;
                curtain = ((0.5f + (0.28f * sin((((2f * _e600) + (0.5f * _e602)) + _e605)))) + (0.22f * sin((((5f * _e610) - (0.8f * _e612)) + (2f * _e615)))));
                let _e621 = (*ray_5);
                let _e624 = flatLength;
                let _e627 = (*time_1);
                let _e629 = seed;
                let _e633 = p_11[1u];
                let _e635 = (*time_1);
                let _e638 = seed;
                param_85 = (((_e621.xz * 2.6f) / vec2(_e624)) + vec2<f32>(((0.35f * _e627) + (3f * _e629)), (((0.22f * _e633) + (1.1f * _e635)) + _e638)));
                let _e642 = noise2_u0028_vf2_u003b((&param_85));
                let _e645 = painted;
                group = mix(1f, (2.4f * smoothstep(0.38f, 0.72f, _e642)), _e645);
                let _e647 = cell_1;
                param_86 = _e647;
                let _e648 = hash21_u0028_vf2_u003b((&param_86));
                let _e649 = rain;
                let _e650 = group;
                let _e652 = curtain;
                let _e655 = off;
                let _e658 = deep;
                if (_e648 < ((_e649 * _e650) * mix(1f, mix(0.55f, (0.5f + (0.8f * _e652)), smoothstep(0f, 0.6f, _e655)), _e658))) {
                    let _e662 = radius;
                    let _e665 = heavy;
                    let _e669 = radius;
                    let _e672 = deep;
                    let _e674 = painted;
                    let _e675 = cell_1;
                    param_87 = (_e675 + vec2(17.3f));
                    let _e678 = hash21_u0028_vf2_u003b((&param_87));
                    real = (mix(((0.0015f + (0.0005f * _e662)) * (1f + (0.5f * _e665))), (0.0017f + (0.0006f * _e669)), _e672) * (1f + (_e674 * (1.6f + (3.4f * _e678)))));
                    let _e684 = real;
                    let _e685 = (*pixelAngle);
                    let _e686 = t_1;
                    let _e689 = width;
                    drawn = min(max(_e684, (_e685 * _e686)), (0.2f * _e689));
                    let _e692 = x_1;
                    let _e695 = cell_1;
                    param_88 = (_e695 + vec2(3.1f));
                    let _e698 = hash21_u0028_vf2_u003b((&param_88));
                    let _e702 = width;
                    let _e704 = drawn;
                    across_2 = ((abs(((fract(_e692) - 0.2f) - (0.6f * _e698))) * _e702) / _e704);
                    let _e706 = streak;
                    let _e707 = cell_1;
                    param_89 = (_e707 + vec2(5.9f));
                    let _e710 = hash21_u0028_vf2_u003b((&param_89));
                    let _e713 = deep;
                    long = (_e706 * mix(1f, (0.6f + (0.8f * _e710)), _e713));
                    let _e716 = y_1;
                    let _e718 = cell_1;
                    param_90 = (_e718 + vec2(7.7f));
                    let _e721 = hash21_u0028_vf2_u003b((&param_90));
                    let _e722 = long;
                    let _e723 = height_1;
                    let _e728 = height_1;
                    let _e730 = long;
                    along = (((fract(_e716) - (_e721 * (1f - (_e722 / _e723)))) * _e728) / _e730);
                    let _e732 = across_2;
                    let _e735 = along;
                    let _e737 = along;
                    let _e742 = real;
                    let _e743 = drawn;
                    a_5 = ((max((1f - _e732), 0f) * clamp(((5f * _e735) * (1f - _e737)), 0f, 1f)) * min((_e742 / _e743), 1f));
                    let _e747 = off;
                    let _e750 = deep;
                    let _e753 = cell_1;
                    param_91 = (_e753 + vec2(11.9f));
                    let _e756 = hash21_u0028_vf2_u003b((&param_91));
                    let _e759 = radius;
                    let _e761 = (*dist);
                    let _e762 = t_1;
                    let _e766 = turn;
                    let _e772 = a_5;
                    a_5 = (_e772 * ((((0.3f * mix(1f, mix(2.4f, 0.85f, sqrt(_e747)), _e750)) * (0.5f + _e756)) * smoothstep(0f, (0.1f * _e759), (_e761 - _e762))) * smoothstep(0.1f, 0.4f, abs((1f - (_e766 / 9f))))));
                    let _e774 = a_5;
                    let _e775 = (_e774 > 0f);
                    phi_4037_ = _e775;
                    if _e775 {
                        let _e776 = p_11;
                        param_92 = _e776;
                        param_93 = 0i;
                        let _e777 = airCover_u0028_vf3_u003b_i1_u003b((&param_92), (&param_93));
                        phi_4037_ = (_e777 <= 0.5f);
                    }
                    let _e780 = phi_4037_;
                    if _e780 {
                        let _e781 = a_5;
                        let _e782 = seen_1;
                        let _e784 = p_11;
                        param_94 = _e784;
                        let _e785 = t_1;
                        param_95 = _e785;
                        let _e786 = (*ray_5);
                        param_96 = _e786;
                        let _e787 = (*l_2);
                        param_97 = _e787;
                        let _e788 = (*time_1);
                        param_98 = _e788;
                        let _e789 = (*tile_2);
                        param_99 = _e789;
                        let _e790 = (*clouds_1);
                        param_100 = _e790;
                        param_101 = 0.6f;
                        let _e791 = dropLight_u0028_vf3_u003b_f1_u003b_vf3_u003b_vf3_u003b_f1_u003b_vi2_u003b_b1_u003b_f1_u003b((&param_94), (&param_95), (&param_96), (&param_97), (&param_98), (&param_99), (&param_100), (&param_101));
                        let _e793 = (*glow_1);
                        (*glow_1) = (_e793 + (_e791 * (_e781 * _e782)));
                    }
                }
            }
            let _e795 = snow;
            let _e796 = (_e795 > 0f);
            phi_4071_ = _e796;
            if _e796 {
                let _e797 = layer_4;
                let _e798 = varied;
                phi_4071_ = (_e797 < select(4i, 6i, (_e798 > 0f)));
            }
            let _e803 = phi_4071_;
            if _e803 {
                fall = 1.4f;
                let _e804 = u_1;
                let _e805 = lean;
                let _e806 = fall;
                x_2 = (_e804 + (_e805 / _e806));
                let _e810 = p_11[1u];
                let _e811 = fall;
                let _e812 = (*time_1);
                y_2 = (_e810 + (_e811 * _e812));
                let _e815 = varied;
                let _e816 = y_2;
                let _e818 = (*time_1);
                let _e821 = seed;
                let _e825 = u_1;
                let _e827 = (*time_1);
                let _e830 = seed;
                let _e837 = x_2;
                x_2 = (_e837 + (_e815 * ((0.32f * sin((((0.9f * _e816) - (0.5f * _e818)) + _e821))) + (0.18f * sin((((1.7f * _e825) + (0.8f * _e827)) + (2f * _e830)))))));
                let _e839 = painted;
                let _e841 = radius;
                grid_1 = (0.35f * (1f + ((0.055f * _e839) * _e841)));
                let _e845 = layer_4;
                near = select(0f, 1f, (_e845 < 2i));
                let _e848 = x_2;
                let _e849 = y_2;
                let _e851 = grid_1;
                let _e855 = seed;
                cell_2 = ((floor((vec2<f32>(_e848, _e849) / vec2(_e851))) + vec2(_e855)) + vec2(41f));
                let _e860 = cell_2;
                param_102 = _e860;
                let _e861 = hash21_u0028_vf2_u003b((&param_102));
                let _e862 = snow;
                let _e863 = near;
                if (_e863 > 0f) {
                    local_20 = 0.3f;
                } else {
                    let _e865 = x_2;
                    let _e866 = y_2;
                    let _e868 = radius;
                    let _e873 = seed;
                    param_103 = ((vec2<f32>(_e865, _e866) / vec2((0.7f + (0.28f * _e868)))) + vec2(_e873));
                    let _e876 = noise2_u0028_vf2_u003b((&param_103));
                    local_20 = (2.6f * smoothstep(0.34f, 0.66f, _e876));
                }
                let _e879 = local_20;
                let _e880 = painted;
                if (_e861 < (_e862 * mix(1f, _e879, _e880))) {
                    let _e884 = x_2;
                    let _e885 = y_2;
                    let _e887 = grid_1;
                    let _e893 = cell_2;
                    param_104 = (_e893 + vec2(1.3f));
                    let _e896 = hash21_u0028_vf2_u003b((&param_104));
                    let _e897 = cell_2;
                    param_105 = (_e897 + vec2(9.1f));
                    let _e900 = hash21_u0028_vf2_u003b((&param_105));
                    let _e904 = grid_1;
                    center = (((floor((vec2<f32>(_e884, _e885) / vec2(_e887))) + vec2(0.2f)) + (vec2<f32>(_e896, _e900) * 0.6f)) * _e904);
                    let _e906 = (*time_1);
                    let _e908 = cell_2;
                    param_106 = (_e908 + vec2(4.4f));
                    let _e911 = hash21_u0028_vf2_u003b((&param_106));
                    let _e917 = center[0u];
                    center[0u] = (_e917 + (0.06f * sin(((_e906 * 1.7f) + (6.28f * _e911)))));
                    let _e920 = cell_2;
                    param_107 = (_e920 + vec2(6.2f));
                    let _e923 = hash21_u0028_vf2_u003b((&param_107));
                    other = _e923;
                    let _e924 = radius;
                    let _e927 = other;
                    let _e929 = other;
                    let _e932 = near;
                    let _e935 = varied;
                    let _e938 = varied;
                    let _e940 = (*pixelAngle);
                    let _e942 = t_1;
                    size_3 = max(((0.012f + (0.004f * _e924)) * mix(1f, ((0.3f + ((1.1f * _e927) * _e929)) + (0.35f * _e932)), _e935)), (((0.7f * _e938) * _e940) * _e942));
                    let _e945 = size_3;
                    let _e946 = grid_1;
                    let _e947 = near;
                    if (_e947 > 0f) {
                        local_21 = 0.085f;
                    } else {
                        let _e949 = other;
                        if (_e949 < 0.5f) {
                            local_22 = 0.05f;
                        } else {
                            let _e951 = other;
                            local_22 = select(0.15f, 0.09f, (_e951 < 0.86f));
                        }
                        let _e954 = local_22;
                        local_21 = _e954;
                    }
                    let _e955 = local_21;
                    let _e957 = (*pixelAngle);
                    let _e958 = t_1;
                    let _e961 = painted;
                    size_3 = mix(_e945, max((_e946 * _e955), (_e957 * _e958)), _e961);
                    let _e963 = x_2;
                    let _e964 = y_2;
                    let _e966 = center;
                    aside = (vec2<f32>(_e963, _e964) - _e966);
                    let _e968 = cell_2;
                    param_108 = (_e968 + vec2(3.7f));
                    let _e971 = hash21_u0028_vf2_u003b((&param_108));
                    let _e973 = (*time_1);
                    let _e974 = cell_2;
                    param_109 = (_e974 + vec2(8.8f));
                    let _e977 = hash21_u0028_vf2_u003b((&param_109));
                    turned = ((6.28f * _e971) + (_e973 * (_e977 - 0.5f)));
                    let _e981 = turned;
                    let _e984 = aside[0u];
                    let _e986 = turned;
                    let _e989 = aside[1u];
                    let _e992 = turned;
                    let _e995 = aside[1u];
                    let _e997 = turned;
                    let _e1000 = aside[0u];
                    dab = (vec2<f32>(((cos(_e981) * _e984) + (sin(_e986) * _e989)), ((cos(_e992) * _e995) - (sin(_e997) * _e1000))) * vec2<f32>(0.72f, 1.35f));
                    let _e1005 = aside;
                    let _e1006 = dab;
                    let _e1007 = painted;
                    let _e1011 = size_3;
                    r = (length(mix(_e1005, _e1006, vec2(_e1007))) / _e1011);
                    let _e1013 = near;
                    let _e1016 = varied;
                    let _e1018 = painted;
                    let _e1020 = r;
                    let _e1023 = near;
                    let _e1026 = varied;
                    let _e1028 = painted;
                    let _e1031 = turn;
                    let _e1032 = fall;
                    a_6 = (((1f - smoothstep(mix(mix(0.5f, (0.35f - (0.35f * _e1013)), _e1016), 0.8f, _e1018), 1f, _e1020)) * mix(mix(0.85f, (0.8f - (0.4f * _e1023)), _e1026), 0.9f, _e1028)) * smoothstep(0.1f, 0.4f, abs((1f - (_e1031 / _e1032)))));
                    let _e1038 = a_6;
                    let _e1039 = (_e1038 > 0f);
                    phi_4376_ = _e1039;
                    if _e1039 {
                        let _e1040 = p_11;
                        param_110 = _e1040;
                        param_111 = 1i;
                        let _e1041 = airCover_u0028_vf3_u003b_i1_u003b((&param_110), (&param_111));
                        phi_4376_ = (_e1041 <= 0.5f);
                    }
                    let _e1044 = phi_4376_;
                    if _e1044 {
                        let _e1045 = a_6;
                        let _e1046 = covered_1;
                        let _e1050 = p_11;
                        param_112 = _e1050;
                        let _e1051 = t_1;
                        param_113 = _e1051;
                        let _e1052 = (*ray_5);
                        param_114 = _e1052;
                        let _e1053 = (*l_2);
                        param_115 = _e1053;
                        let _e1054 = (*time_1);
                        param_116 = _e1054;
                        let _e1055 = (*tile_2);
                        param_117 = _e1055;
                        let _e1056 = (*clouds_1);
                        param_118 = _e1056;
                        param_119 = 1f;
                        let _e1057 = dropLight_u0028_vf3_u003b_f1_u003b_vf3_u003b_vf3_u003b_f1_u003b_vi2_u003b_b1_u003b_f1_u003b((&param_112), (&param_113), (&param_114), (&param_115), (&param_116), (&param_117), (&param_118), (&param_119));
                        let _e1059 = sum_1;
                        sum_1 = (_e1059 + (_e1057 * ((_e1045 * (1f - _e1046)) * 0.9f)));
                        let _e1061 = a_6;
                        let _e1062 = covered_1;
                        let _e1065 = covered_1;
                        covered_1 = (_e1065 + (_e1061 * (1f - _e1062)));
                    }
                }
            }
            continue;
        } else {
            break;
        }
        continuing {
            let _e1067 = layer_4;
            layer_4 = (_e1067 + 1i);
        }
    }
    let _e1069 = sum_1;
    let _e1070 = covered_1;
    return vec4<f32>(_e1069.x, _e1069.y, _e1069.z, _e1070);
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

    let _e312 = (*p_12)[1u];
    let _e316 = unnamed_1.fogData[6i][0u];
    let _e321 = unnamed_1.fogData[6i][1u];
    h_2 = ((_e312 - _e316) / _e321);
    let _e323 = h_2;
    let _e325 = h_2;
    if ((_e323 <= 0f) || (_e325 >= 1f)) {
        return vec2<f32>(0f, 0f);
    }
    let _e329 = (*p_12)[0u];
    let _e333 = unnamed_1.fogData[7i][0u];
    let _e336 = (*p_12)[1u];
    let _e340 = unnamed_1.fogData[6i][0u];
    let _e343 = (*p_12)[2u];
    let _e347 = unnamed_1.fogData[7i][1u];
    let _e353 = unnamed_1.fogData[7i][2u];
    q_5 = (vec3<f32>((_e329 - _e333), (_e336 - _e340), (_e343 - _e347)) / vec3(_e353));
    let _e356 = q_5;
    let _e358 = (_e356.xz * 0.23f);
    let _e362 = textureSampleLevel(cloudNoiseTexture, cloudNoiseSampler, vec3<f32>(_e358.x, _e358.y, 0.13f), 0f);
    let _e365 = q_5;
    let _e368 = ((mat2x2<f32>(vec2<f32>(0.8f, 0.6f), vec2<f32>(-0.6f, 0.8f)) * _e365.xz) * 0.57f);
    let _e372 = textureSampleLevel(cloudNoiseTexture, cloudNoiseSampler, vec3<f32>(_e368.x, _e368.y, 0.71f), 0f);
    field = ((0.62f * _e362.w) + (0.38f * _e372.w));
    let _e376 = field;
    let _e380 = unnamed_1.fogData[50i][0u];
    let _e385 = unnamed_1.fogData[50i][1u];
    place = clamp(((_e376 - _e380) * _e385), 0f, 1f);
    let _e388 = place;
    if (_e388 <= 0f) {
        return vec2<f32>(0f, 0f);
    }
    let _e390 = place;
    let _e394 = unnamed_1.fogData[49i][0u];
    top = (0.25f + (_e390 * mix(0.25f, 0.75f, _e394)));
    let _e398 = h_2;
    let _e399 = top;
    y_3 = (_e398 / _e399);
    let _e401 = y_3;
    if (_e401 >= 1f) {
        return vec2<f32>(0f, 0f);
    }
    let _e406 = unnamed_1.fogData[49i][0u];
    let _e408 = h_2;
    spread = (smoothstep(0.55f, 1f, _e406) * smoothstep(0.6f, 0.85f, _e408));
    let _e411 = h_2;
    let _e415 = unnamed_1.fogData[49i][0u];
    let _e420 = unnamed_1.fogData[49i][0u];
    let _e422 = q_5;
    let _e424 = (_e422.xz * 0.9f);
    let _e428 = textureSampleLevel(cloudNoiseTexture, cloudNoiseSampler, vec3<f32>(_e424.x, _e424.y, 0.37f), 0f);
    fold = (_e411 - (((0.1f * _e415) * _e420) * _e428.x));
    let _e432 = place;
    let _e434 = spread;
    let _e435 = place;
    let _e438 = y_3;
    let _e439 = y_3;
    let _e446 = unnamed_1.fogData[49i][0u];
    let _e451 = unnamed_1.fogData[49i][0u];
    let _e454 = fold;
    body = ((mix(sqrt(_e432), 1f, (_e434 * _e435)) * (1f - (_e438 * _e439))) * smoothstep(0f, (0.05f + ((0.12f * _e446) * _e451)), _e454));
    let _e457 = body;
    if (_e457 <= 0.05f) {
        return vec2<f32>(0f, 0f);
    }
    let _e462 = unnamed_1.fogData[49i][1u];
    let _e465 = q_5[1u];
    q_5[1u] = (_e465 - (0.1f * _e462));
    let _e468 = body;
    let _e469 = q_5;
    let _e471 = textureSampleLevel(cloudNoiseTexture, cloudNoiseSampler, (_e469 * 0.62f), 0f);
    left = (_e468 - (0.7f * (1f - _e471.x)));
    let _e476 = left;
    if (_e476 <= 0f) {
        return vec2<f32>(0f, 0f);
    }
    let _e478 = (*detail);
    if (_e478 > 0i) {
        let _e480 = (*detail);
        if (_e480 > 1i) {
            let _e482 = q_5;
            let _e484 = textureSampleLevel(cloudNoiseTexture, cloudNoiseSampler, (_e482 * vec3<f32>(2.3f, 2.7f, 2.3f)), 0f);
            local_23 = (1f - _e484.y);
        } else {
            local_23 = 0.45f;
        }
        let _e487 = local_23;
        let _e489 = left;
        left = (_e489 - (0.3f * _e487));
    }
    let _e494 = unnamed_1.fogData[6i][3u];
    let _e495 = left;
    let _e502 = unnamed_1.fogData[49i][0u];
    let _e505 = h_2;
    density = ((_e494 * clamp((7f * _e495), 0f, 1f)) * mix((0.6f - (0.35f * _e502)), 1f, smoothstep(0f, 0.3f, _e505)));
    let _e509 = density;
    let _e514 = unnamed_1.fogData[6i][3u];
    let _e518 = unnamed_1.fogData[6i][1u];
    let _e520 = top;
    let _e521 = h_2;
    let _e524 = place;
    return vec2<f32>(max(_e509, 0f), (((_e514 * _e518) * (_e520 - _e521)) * _e524));
}

fn cloudPhase_u0028_f1_u003b_f1_u003b(g_3: ptr<function, f32>, c_5: ptr<function, f32>) -> f32 {
    var d_2: f32;

    let _e300 = (*g_3);
    let _e301 = (*g_3);
    let _e304 = (*g_3);
    let _e306 = (*c_5);
    d_2 = ((1f + (_e300 * _e301)) - ((2f * _e304) * _e306));
    let _e309 = (*g_3);
    let _e310 = (*g_3);
    let _e313 = d_2;
    let _e315 = d_2;
    return ((1f - (_e309 * _e310)) / ((12.566371f * _e313) * sqrt(_e315)));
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
    var param_132: vec3<f32>;
    var param_133: i32;
    var param_134: vec3<f32>;
    var param_135: i32;
    var param_136: vec3<f32>;
    var param_137: i32;
    var param_138: vec3<f32>;
    var param_139: i32;
    var param_140: vec3<f32>;
    var param_141: i32;
    var param_142: vec3<f32>;
    var param_143: i32;
    var beam: vec3<f32>;
    var lit_2: vec3<f32>;
    var pass_: f32;
    var share_2: f32;
    var cover_1: f32;
    var away: f32;
    var seen_2: f32;

    let _e359 = unnamed_1.fogData[1i];
    let _e363 = unnamed_1.fogData[1i];
    if (dot(_e359.xyz, _e363.xyz) > 0.000000000001f) {
        let _e369 = unnamed_1.fogData[1i];
        local_24 = normalize(_e369.xyz);
    } else {
        local_24 = vec3<f32>(0f, 0f, 0f);
    }
    let _e372 = local_24;
    l_3 = _e372;
    let _e376 = unnamed_1.fogData[4i][2u];
    steps = floor((24f + (2f * _e376)));
    let _e380 = (*ray_6);
    let _e381 = l_3;
    facing = dot(_e380, _e381);
    let _e384 = l_3[1u];
    if (_e384 > 0f) {
        let _e389 = unnamed_1.fogData[4i][0u];
        let _e393 = unnamed_1.fogData[48i];
        let _e397 = l_3[1u];
        local_25 = ((_e393.xyz * (3.1415927f * _e389)) * smoothstep(0f, 0.02f, _e397));
    } else {
        local_25 = vec3<f32>(0f, 0f, 0f);
    }
    let _e400 = local_25;
    sun_1 = _e400;
    let _e402 = (*span)[1u];
    let _e404 = (*span)[0u];
    reach = (_e402 - _e404);
    let _e407 = (*span)[1u];
    let _e409 = (*span)[0u];
    let _e411 = (*span)[1u];
    ratio_1 = clamp((_e407 / max(_e409, (0.02f * _e411))), 1.01f, 50f);
    let _e417 = (*span)[0u];
    let _e418 = reach;
    let _e419 = ratio_1;
    behind = (_e417 - (_e418 / (_e419 - 1f)));
    let _e423 = ratio_1;
    let _e424 = steps;
    grow = (pow(_e423, (1f / _e424)) - 1f);
    let _e429 = (*span)[0u];
    let _e430 = (*offset_1);
    let _e432 = (*span)[0u];
    let _e433 = behind;
    let _e436 = grow;
    t_2 = (_e429 + ((_e430 * (_e432 - _e433)) * _e436));
    inside_3 = 0i;
    light_1 = vec3<f32>(0f, 0f, 0f);
    clear = 1f;
    far = 0f;
    param_120 = 0.78f;
    let _e439 = facing;
    param_121 = _e439;
    let _e440 = cloudPhase_u0028_f1_u003b_f1_u003b((&param_120), (&param_121));
    param_122 = -0.25f;
    let _e442 = facing;
    param_123 = _e442;
    let _e443 = cloudPhase_u0028_f1_u003b_f1_u003b((&param_122), (&param_123));
    param_124 = 0.4f;
    let _e446 = facing;
    param_125 = _e446;
    let _e447 = cloudPhase_u0028_f1_u003b_f1_u003b((&param_124), (&param_125));
    param_126 = -0.12f;
    let _e449 = facing;
    param_127 = _e449;
    let _e450 = cloudPhase_u0028_f1_u003b_f1_u003b((&param_126), (&param_127));
    round_ = vec3<f32>(((0.68f * _e440) + (0.32f * _e443)), ((0.68f * _e447) + (0.32f * _e450)), 0.07957747f);
    k_2 = 0i;
    loop {
        let _e454 = k_2;
        if (_e454 < 640i) {
            let _e456 = t_2;
            let _e458 = (*span)[1u];
            let _e460 = clear;
            if ((_e456 >= _e458) || (_e460 < 0.01f)) {
                break;
            }
            let _e463 = t_2;
            let _e464 = behind;
            let _e466 = grow;
            dt = ((_e463 - _e464) * _e466);
            let _e468 = (*eye_1);
            let _e469 = (*ray_6);
            let _e470 = t_2;
            p_13 = (_e468 + (_e469 * _e470));
            let _e473 = inside_3;
            if (_e473 == 0i) {
                let _e475 = p_13;
                param_128 = _e475;
                param_129 = 0i;
                let _e476 = cloudDensity_u0028_vf3_u003b_i1_u003b((&param_128), (&param_129));
                if (_e476.x <= 0f) {
                    let _e479 = dt;
                    let _e480 = t_2;
                    t_2 = (_e480 + _e479);
                } else {
                    inside_3 = 8i;
                    let _e482 = t_2;
                    let _e483 = dt;
                    let _e487 = (*span)[0u];
                    let _e488 = (*offset_1);
                    let _e490 = dt;
                    t_2 = max((_e482 - (0.75f * _e483)), (_e487 + ((_e488 * 0.25f) * _e490)));
                }
                continue;
            }
            let _e494 = dt;
            let _e497 = (*span)[1u];
            let _e498 = t_2;
            dt = min((0.25f * _e494), (_e497 - _e498));
            let _e501 = t_2;
            let _e502 = behind;
            let _e505 = grow;
            let _e507 = t_2;
            t_2 = (_e507 + ((0.25f * (_e501 - _e502)) * _e505));
            let _e509 = p_13;
            param_130 = _e509;
            param_131 = 2i;
            let _e510 = cloudDensity_u0028_vf3_u003b_i1_u003b((&param_130), (&param_131));
            here = _e510;
            let _e512 = here[0u];
            density_1 = _e512;
            let _e513 = density_1;
            if (_e513 > 0f) {
                local_26 = 8i;
            } else {
                let _e515 = inside_3;
                local_26 = (_e515 - 1i);
            }
            let _e517 = local_26;
            inside_3 = _e517;
            let _e518 = density_1;
            if (_e518 <= 0f) {
                continue;
            }
            depth_2 = 0f;
            at_7 = 0f;
            let _e523 = unnamed_1.fogData[6i][1u];
            stride = (0.035f * _e523);
            let _e526 = sun_1[0u];
            let _e528 = sun_1[1u];
            let _e531 = sun_1[2u];
            if (((_e526 + _e528) + _e531) > 0f) {
                let _e534 = p_13;
                let _e535 = l_3;
                let _e536 = at_7;
                let _e537 = stride;
                param_132 = (_e534 + (_e535 * (_e536 + (0.5f * _e537))));
                param_133 = 2i;
                let _e542 = cloudDensity_u0028_vf3_u003b_i1_u003b((&param_132), (&param_133));
                let _e544 = stride;
                let _e546 = depth_2;
                depth_2 = (_e546 + (_e542.x * _e544));
                let _e548 = stride;
                let _e549 = at_7;
                at_7 = (_e549 + _e548);
                let _e551 = stride;
                stride = (_e551 * 1.75f);
                let _e553 = p_13;
                let _e554 = l_3;
                let _e555 = at_7;
                let _e556 = stride;
                param_134 = (_e553 + (_e554 * (_e555 + (0.5f * _e556))));
                param_135 = 2i;
                let _e561 = cloudDensity_u0028_vf3_u003b_i1_u003b((&param_134), (&param_135));
                let _e563 = stride;
                let _e565 = depth_2;
                depth_2 = (_e565 + (_e561.x * _e563));
                let _e567 = stride;
                let _e568 = at_7;
                at_7 = (_e568 + _e567);
                let _e570 = stride;
                stride = (_e570 * 1.75f);
                let _e572 = p_13;
                let _e573 = l_3;
                let _e574 = at_7;
                let _e575 = stride;
                param_136 = (_e572 + (_e573 * (_e574 + (0.5f * _e575))));
                param_137 = 1i;
                let _e580 = cloudDensity_u0028_vf3_u003b_i1_u003b((&param_136), (&param_137));
                let _e582 = stride;
                let _e584 = depth_2;
                depth_2 = (_e584 + (_e580.x * _e582));
                let _e586 = stride;
                let _e587 = at_7;
                at_7 = (_e587 + _e586);
                let _e589 = stride;
                stride = (_e589 * 1.75f);
                let _e591 = p_13;
                let _e592 = l_3;
                let _e593 = at_7;
                let _e594 = stride;
                param_138 = (_e591 + (_e592 * (_e593 + (0.5f * _e594))));
                param_139 = 1i;
                let _e599 = cloudDensity_u0028_vf3_u003b_i1_u003b((&param_138), (&param_139));
                let _e601 = stride;
                let _e603 = depth_2;
                depth_2 = (_e603 + (_e599.x * _e601));
                let _e605 = stride;
                let _e606 = at_7;
                at_7 = (_e606 + _e605);
                let _e608 = stride;
                stride = (_e608 * 1.75f);
                let _e610 = p_13;
                let _e611 = l_3;
                let _e612 = at_7;
                let _e613 = stride;
                param_140 = (_e610 + (_e611 * (_e612 + (0.5f * _e613))));
                param_141 = 1i;
                let _e618 = cloudDensity_u0028_vf3_u003b_i1_u003b((&param_140), (&param_141));
                let _e620 = stride;
                let _e622 = depth_2;
                depth_2 = (_e622 + (_e618.x * _e620));
                let _e624 = stride;
                let _e625 = at_7;
                at_7 = (_e625 + _e624);
                let _e627 = stride;
                stride = (_e627 * 1.75f);
                let _e629 = p_13;
                let _e630 = l_3;
                let _e631 = at_7;
                let _e632 = stride;
                param_142 = (_e629 + (_e630 * (_e631 + (0.5f * _e632))));
                param_143 = 1i;
                let _e637 = cloudDensity_u0028_vf3_u003b_i1_u003b((&param_142), (&param_143));
                let _e639 = stride;
                let _e641 = depth_2;
                depth_2 = (_e641 + (_e637.x * _e639));
                let _e643 = stride;
                let _e644 = at_7;
                at_7 = (_e644 + _e643);
                let _e646 = stride;
                stride = (_e646 * 1.75f);
            }
            let _e648 = depth_2;
            beam = (exp((vec3<f32>(1f, 0.3f, 0.08f) * -(_e648))) * vec3<f32>(0.8f, 0.75f, 0.55f));
            let _e653 = sun_1;
            let _e654 = beam;
            let _e655 = round_;
            lit_2 = (_e653 * dot(_e654, _e655));
            let _e660 = unnamed_1.fogData[5i];
            let _e664 = unnamed_1.fogData[52i];
            let _e668 = here[1u];
            let _e674 = lit_2;
            lit_2 = (_e674 + ((_e660.xyz + _e664.xyz) * (0.3f + (1.2f / (1f + (0.11f * _e668))))));
            let _e676 = density_1;
            let _e678 = dt;
            pass_ = exp((-(_e676) * _e678));
            let _e681 = clear;
            let _e682 = pass_;
            share_2 = (_e681 * (1f - _e682));
            let _e685 = share_2;
            let _e686 = lit_2;
            let _e688 = light_1;
            light_1 = (_e688 + (_e686 * _e685));
            let _e690 = share_2;
            let _e691 = p_13;
            let _e692 = (*eye_1);
            let _e695 = far;
            far = (_e695 + (_e690 * distance(_e691, _e692)));
            let _e697 = pass_;
            let _e698 = clear;
            clear = (_e698 * _e697);
            continue;
        } else {
            break;
        }
        continuing {
            let _e700 = k_2;
            k_2 = (_e700 + 1i);
        }
    }
    let _e702 = clear;
    cover_1 = (1f - _e702);
    let _e704 = cover_1;
    if (_e704 < 0.0001f) {
        return vec4<f32>(0f, 0f, 0f, 1f);
    }
    let _e706 = far;
    let _e707 = cover_1;
    let _e712 = unnamed_1.fogData[49i][2u];
    away = ((_e706 / _e707) / _e712);
    let _e714 = away;
    let _e716 = away;
    let _e719 = away;
    seen_2 = (exp(((-6f * _e714) * _e716)) * (1f - smoothstep(0.75f, 1f, _e719)));
    let _e723 = light_1;
    let _e724 = seen_2;
    let _e725 = (_e723 * _e724);
    let _e726 = cover_1;
    let _e727 = seen_2;
    return vec4<f32>(_e725.x, _e725.y, _e725.z, (1f - (_e726 * _e727)));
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

    let _e310 = textureDimensions(cloudImageTexture, 0i);
    size_4 = vec2<f32>(vec2<i32>(_e310));
    let _e313 = (*uv_5);
    let _e314 = size_4;
    at_8 = ((_e313 * _e314) - vec2(0.5f));
    let _e318 = at_8;
    f_5 = fract(_e318);
    let _e320 = f_5;
    let _e321 = at_8;
    at_8 = (_e321 - _e320);
    let _e323 = f_5;
    g_4 = (vec2(1f) - _e323);
    let _e326 = g_4;
    let _e327 = g_4;
    let _e329 = g_4;
    a_7 = (((_e326 * _e327) * _e329) / vec2(6f));
    let _e333 = f_5;
    let _e335 = f_5;
    let _e337 = f_5;
    b_2 = (vec2(0.6666667f) - (((_e333 * 0.5f) * _e335) * (vec2(2f) - _e337)));
    let _e343 = f_5;
    let _e344 = f_5;
    let _e346 = f_5;
    d_3 = (((_e343 * _e344) * _e346) / vec2(6f));
    let _e350 = a_7;
    let _e353 = b_2;
    let _e355 = d_3;
    c_6 = (((vec2(1f) - _e350) - _e353) - _e355);
    let _e357 = a_7;
    let _e358 = b_2;
    low = (_e357 + _e358);
    let _e360 = c_6;
    let _e361 = d_3;
    high = (_e360 + _e361);
    let _e363 = at_8;
    let _e366 = b_2;
    let _e367 = low;
    let _e370 = size_4;
    first_3 = (((_e363 - vec2(0.5f)) + (_e366 / _e367)) / _e370);
    let _e372 = at_8;
    let _e375 = d_3;
    let _e376 = high;
    let _e379 = size_4;
    second = (((_e372 + vec2(1.5f)) + (_e375 / _e376)) / _e379);
    let _e382 = low[1u];
    let _e384 = low[0u];
    let _e385 = first_3;
    let _e386 = textureSampleLevel(cloudImageTexture, cloudImageSampler, _e385, 0f);
    let _e389 = high[0u];
    let _e391 = second[0u];
    let _e393 = first_3[1u];
    let _e395 = textureSampleLevel(cloudImageTexture, cloudImageSampler, vec2<f32>(_e391, _e393), 0f);
    let _e400 = high[1u];
    let _e402 = low[0u];
    let _e404 = first_3[0u];
    let _e406 = second[1u];
    let _e408 = textureSampleLevel(cloudImageTexture, cloudImageSampler, vec2<f32>(_e404, _e406), 0f);
    let _e411 = high[0u];
    let _e412 = second;
    let _e413 = textureSampleLevel(cloudImageTexture, cloudImageSampler, _e412, 0f);
    return ((((_e386 * _e384) + (_e395 * _e389)) * _e382) + (((_e408 * _e402) + (_e413 * _e411)) * _e400));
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
    var param_144: vec2<f32>;
    var b_3: f32;
    var param_145: vec2<f32>;
    var order: f32;
    var param_146: vec2<f32>;
    var az: f32;
    var el: f32;
    var to: vec3<f32>;
    var side_4: vec3<f32>;
    var d_4: vec2<f32>;
    var turn_1: f32;
    var param_147: vec2<f32>;
    var cs: f32;
    var sn: f32;
    var end: f32;
    var param_148: vec2<f32>;
    var cloud: vec4<f32>;
    var param_149: vec2<f32>;
    var param_150: vec2<f32>;
    var hair: f32;
    var param_151: vec2<f32>;
    var cover_2: f32;
    var covers: f32;
    var weigh: vec3<f32>;
    var full: f32;
    var shade: f32;
    var phi_8726_: bool;
    var phi_8872_: bool;

    let _e346 = (*ray_7)[1u];
    up_1 = asin(clamp(_e346, -1f, 1f));
    let _e350 = (*ray_7)[2u];
    let _e352 = (*ray_7)[0u];
    round_1 = atan2(_e350, _e352);
    best = -1f;
    let _e354 = (*uv_6);
    middle = _e354;
    tone = vec4<f32>(0f, 0f, 0f, 0f);
    pass_1 = 1i;
    loop {
        let _e355 = pass_1;
        let _e357 = best;
        if ((_e355 >= 0i) && (_e357 < 0f)) {
            let _e363 = unnamed_1.fogData[50i][2u];
            let _e364 = pass_1;
            high_1 = (_e363 * select(1f, 1.7f, (_e364 == 0i)));
            let _e368 = up_1;
            let _e369 = high_1;
            row = floor((_e368 / _e369));
            y_4 = -1i;
            loop {
                let _e372 = y_4;
                if (_e372 <= 1i) {
                    let _e374 = row;
                    let _e375 = y_4;
                    line = (_e374 + f32(_e375));
                    let _e378 = line;
                    let _e380 = high_1;
                    level = ((_e378 + 0.5f) * _e380);
                    let _e382 = level;
                    let _e386 = high_1;
                    count_3 = max(floor(((6.2831855f * max(cos(_e382), 0.02f)) / (1.9f * _e386))), 3f);
                    let _e391 = count_3;
                    step_ = (6.2831855f / _e391);
                    let _e393 = round_1;
                    let _e395 = step_;
                    column_1 = floor(((_e393 + 3.1415927f) / _e395));
                    x_3 = -1i;
                    loop {
                        let _e398 = x_3;
                        if (_e398 <= 1i) {
                            let _e400 = column_1;
                            let _e401 = x_3;
                            let _e403 = (_e400 + f32(_e401));
                            let _e404 = count_3;
                            which = (_e403 - (floor((_e403 / _e404)) * _e404));
                            let _e409 = which;
                            let _e410 = line;
                            let _e411 = pass_1;
                            cell_3 = vec2<f32>(_e409, (_e410 + (173f * f32(_e411))));
                            let _e416 = cell_3;
                            param_144 = (_e416 + vec2(3.7f));
                            let _e419 = hash21_u0028_vf2_u003b((&param_144));
                            a_8 = _e419;
                            let _e420 = cell_3;
                            param_145 = ((_e420 * 1.7f) + vec2(91.3f));
                            let _e424 = hash21_u0028_vf2_u003b((&param_145));
                            b_3 = _e424;
                            let _e425 = cell_3;
                            param_146 = (_e425 + vec2(517.1f));
                            let _e428 = hash21_u0028_vf2_u003b((&param_146));
                            order = _e428;
                            let _e429 = order;
                            let _e430 = best;
                            let _e431 = (_e429 <= _e430);
                            phi_8726_ = _e431;
                            if !(_e431) {
                                let _e433 = pass_1;
                                let _e435 = a_8;
                                phi_8726_ = ((_e433 == 1i) && (_e435 > 0.62f));
                            }
                            let _e439 = phi_8726_;
                            if _e439 {
                                continue;
                            }
                            let _e440 = which;
                            let _e442 = a_8;
                            let _e446 = step_;
                            az = ((((_e440 + 0.5f) + (0.5f * (_e442 - 0.5f))) * _e446) - 3.1415927f);
                            let _e449 = level;
                            let _e450 = b_3;
                            let _e453 = high_1;
                            el = (_e449 + ((0.6f * (_e450 - 0.5f)) * _e453));
                            let _e456 = el;
                            let _e458 = az;
                            let _e461 = el;
                            let _e463 = el;
                            let _e465 = az;
                            let _e469 = (*ray_7);
                            to = (vec3<f32>((cos(_e456) * cos(_e458)), sin(_e461), (cos(_e463) * sin(_e465))) - _e469);
                            let _e472 = (*ray_7)[2u];
                            let _e475 = (*ray_7)[0u];
                            side_4 = normalize((vec3<f32>(-(_e472), 0f, _e475) + vec3<f32>(0.00001f, 0f, 0f)));
                            let _e479 = to;
                            let _e480 = side_4;
                            let _e482 = to;
                            let _e483 = side_4;
                            let _e484 = (*ray_7);
                            d_4 = -(vec2<f32>(dot(_e479, _e480), dot(_e482, cross(_e483, _e484))));
                            let _e489 = cell_3;
                            param_147 = (_e489 + vec2(41f));
                            let _e492 = hash21_u0028_vf2_u003b((&param_147));
                            turn_1 = (2.2f * (_e492 - 0.5f));
                            let _e495 = turn_1;
                            cs = cos(_e495);
                            let _e497 = turn_1;
                            sn = sin(_e497);
                            let _e499 = cs;
                            let _e501 = d_4[0u];
                            let _e503 = sn;
                            let _e505 = d_4[1u];
                            let _e508 = cs;
                            let _e510 = d_4[1u];
                            let _e512 = sn;
                            let _e514 = d_4[0u];
                            let _e518 = high_1;
                            d_4 = (vec2<f32>(((_e499 * _e501) + (_e503 * _e505)), ((_e508 * _e510) - (_e512 * _e514))) / (vec2<f32>(1.75f, 0.8f) * _e518));
                            let _e521 = a_8;
                            let _e525 = d_4[0u];
                            let _e528 = d_4[0u];
                            let _e532 = d_4[1u];
                            d_4[1u] = (_e532 + ((((0.22f * (_e521 - 0.5f)) * _e525) * _e528) * 4f));
                            let _e536 = d_4[1u];
                            let _e538 = a_8;
                            let _e541 = b_3;
                            param_148 = vec2<f32>(((_e536 * 6f) + (_e538 * 40f)), (_e541 * 20f));
                            let _e544 = noise2_u0028_vf2_u003b((&param_148));
                            end = (1f - (0.32f * _e544));
                            let _e548 = d_4[1u];
                            let _e551 = d_4[0u];
                            let _e554 = d_4[0u];
                            let _e557 = (abs(_e548) > (1f - ((0.35f * _e551) * _e554)));
                            phi_8872_ = _e557;
                            if !(_e557) {
                                let _e560 = d_4[0u];
                                let _e562 = end;
                                phi_8872_ = (abs(_e560) > _e562);
                            }
                            let _e565 = phi_8872_;
                            if _e565 {
                                continue;
                            }
                            let _e566 = order;
                            best = _e566;
                            let _e567 = (*uv_6);
                            let _e568 = to;
                            let _e569 = (*right);
                            let _e571 = (*right);
                            let _e572 = (*right);
                            let _e575 = to;
                            let _e576 = (*down);
                            let _e578 = (*down);
                            let _e579 = (*down);
                            middle = (_e567 + vec2<f32>((dot(_e568, _e569) / dot(_e571, _e572)), (dot(_e575, _e576) / dot(_e578, _e579))));
                            let _e584 = a_8;
                            let _e585 = b_3;
                            let _e586 = d_4;
                            tone = vec4<f32>(_e584, _e585, _e586.x, _e586.y);
                            continue;
                        } else {
                            break;
                        }
                        continuing {
                            let _e590 = x_3;
                            x_3 = (_e590 + 1i);
                        }
                    }
                    continue;
                } else {
                    break;
                }
                continuing {
                    let _e592 = y_4;
                    y_4 = (_e592 + 1i);
                }
            }
            continue;
        } else {
            break;
        }
        continuing {
            let _e594 = pass_1;
            pass_1 = (_e594 - 1i);
        }
    }
    let _e596 = middle;
    param_149 = clamp(_e596, vec2<f32>(0f, 0f), vec2<f32>(1f, 1f));
    let _e598 = cloudPicture_u0028_vf2_u003b((&param_149));
    cloud = _e598;
    let _e600 = cloud[3u];
    if (_e600 < 0f) {
        let _e602 = (*uv_6);
        param_150 = _e602;
        let _e603 = cloudPicture_u0028_vf2_u003b((&param_150));
        return _e603;
    }
    let _e604 = best;
    if (_e604 < 0f) {
        let _e606 = cloud;
        return _e606;
    }
    let _e608 = tone[3u];
    let _e611 = tone[0u];
    let _e615 = tone[2u];
    let _e618 = tone[1u];
    param_151 = vec2<f32>(((_e608 * 7f) + (_e611 * 50f)), ((_e615 * 1.4f) + (_e618 * 9f)));
    let _e622 = noise2_u0028_vf2_u003b((&param_151));
    hair = (_e622 - 0.5f);
    let _e625 = cloud[3u];
    cover_2 = (1f - _e625);
    let _e627 = cover_2;
    if (_e627 < 0.001f) {
        return vec4<f32>(0f, 0f, 0f, 1f);
    }
    let _e629 = cover_2;
    covers = smoothstep(0.22f, 0.72f, _e629);
    let _e631 = cloud;
    let _e633 = covers;
    let _e635 = cover_2;
    let _e637 = ((_e631.xyz * _e633) / vec3(_e635));
    let _e638 = covers;
    cloud = vec4<f32>(_e637.x, _e637.y, _e637.z, (1f - _e638));
    weigh = vec3<f32>(0.2126f, 0.7152f, 0.0722f);
    let _e647 = unnamed_1.fogData[4i][0u];
    let _e651 = unnamed_1.fogData[48i];
    let _e656 = unnamed_1.fogData[5i];
    let _e660 = weigh;
    full = dot(((_e651.xyz * (0.55f * _e647)) + (_e656.xyz * 1.2f)), _e660);
    let _e662 = cloud;
    let _e664 = weigh;
    let _e666 = covers;
    let _e667 = full;
    shade = (1f - smoothstep(0.25f, 0.85f, (dot(_e662.xyz, _e664) / max((_e666 * _e667), 0.000001f))));
    let _e673 = shade;
    let _e676 = cloud;
    let _e678 = (_e676.xyz * mix(vec3<f32>(1.04f, 1.01f, 0.97f), vec3<f32>(0.62f, 0.73f, 1f), vec3(_e673)));
    cloud[0u] = _e678.x;
    cloud[1u] = _e678.y;
    cloud[2u] = _e678.z;
    let _e686 = tone[0u];
    let _e690 = hair;
    let _e694 = tone[1u];
    let _e698 = cloud;
    let _e700 = (_e698.xyz * (mix(vec3<f32>(1.05f, 1f, 0.94f), vec3<f32>(0.95f, 1f, 1.06f), vec3(_e694)) * ((1f + (0.16f * (_e686 - 0.5f))) + (0.12f * _e690))));
    cloud[0u] = _e700.x;
    cloud[1u] = _e700.y;
    cloud[2u] = _e700.z;
    let _e707 = cloud;
    return _e707;
}

fn cloudSpan_u0028_vf3_u003b_vf3_u003b(eye_2: ptr<function, vec3<f32>>, ray_8: ptr<function, vec3<f32>>) -> vec2<f32> {
    var low_1: f32;
    var high_2: f32;
    var local_27: vec2<f32>;
    var a_9: f32;
    var b_4: f32;

    let _e307 = unnamed_1.fogData[6i][0u];
    let _e309 = (*eye_2)[1u];
    low_1 = (_e307 - _e309);
    let _e311 = low_1;
    let _e315 = unnamed_1.fogData[6i][1u];
    high_2 = (_e311 + _e315);
    let _e318 = (*ray_8)[1u];
    if (abs(_e318) < 0.00001f) {
        let _e321 = low_1;
        let _e323 = high_2;
        if ((_e321 < 0f) && (_e323 > 0f)) {
            let _e329 = unnamed_1.fogData[49i][2u];
            local_27 = vec2<f32>(0f, _e329);
        } else {
            local_27 = vec2<f32>(0f, 0f);
        }
        let _e331 = local_27;
        return _e331;
    }
    let _e332 = low_1;
    let _e334 = (*ray_8)[1u];
    a_9 = (_e332 / _e334);
    let _e336 = high_2;
    let _e338 = (*ray_8)[1u];
    b_4 = (_e336 / _e338);
    let _e340 = a_9;
    let _e341 = b_4;
    let _e344 = a_9;
    let _e345 = b_4;
    let _e350 = unnamed_1.fogData[49i][2u];
    return vec2<f32>(max(min(_e340, _e341), 0f), min(max(_e344, _e345), _e350));
}

fn turn_u0028_vf4_u003b_vf3_u003b(q_6: ptr<function, vec4<f32>>, v_1: ptr<function, vec3<f32>>) -> vec3<f32> {
    let _e299 = (*v_1);
    let _e300 = (*q_6);
    let _e302 = (*q_6);
    let _e304 = (*v_1);
    let _e307 = (*q_6)[3u];
    let _e308 = (*v_1);
    return (_e299 + (cross(_e300.xyz, (cross(_e302.xyz, _e304) + (_e308 * _e307))) * 2f));
}

fn volumeDensity_u0028_i1_u003b_vf3_u003b_f1_u003b(v_2: ptr<function, i32>, p_14: ptr<function, vec3<f32>>, time_2: ptr<function, f32>) -> f32 {
    var sphere: vec4<f32>;
    var motion: vec4<f32>;
    var box: vec4<f32>;
    var local_28: vec3<f32>;
    var r2_1: f32;
    var density_2: f32;
    var inside_4: vec3<f32>;
    var param_152: vec4<f32>;
    var param_153: vec3<f32>;
    var edge_2: vec3<f32>;
    var w: vec3<f32>;
    var billow: f32;
    var param_154: vec2<f32>;
    var param_155: vec2<f32>;

    let _e314 = (*v_2);
    let _e320 = unnamed_1.fogData[((8i + (5i * _e314)) + 0i)];
    sphere = _e320;
    let _e321 = (*v_2);
    let _e327 = unnamed_1.fogData[((8i + (5i * _e321)) + 2i)];
    motion = _e327;
    let _e328 = (*v_2);
    let _e334 = unnamed_1.fogData[((8i + (5i * _e328)) + 4i)];
    box = _e334;
    let _e335 = (*p_14);
    let _e336 = sphere;
    local_28 = (_e335 - _e336.xyz);
    let _e339 = local_28;
    let _e340 = local_28;
    let _e343 = sphere[3u];
    let _e345 = sphere[3u];
    r2_1 = (dot(_e339, _e340) / (_e343 * _e345));
    let _e348 = (*v_2);
    let _e355 = unnamed_1.fogData[((8i + (5i * _e348)) + 1i)][3u];
    density_2 = _e355;
    let _e356 = r2_1;
    let _e358 = density_2;
    if ((_e356 >= 1f) || (_e358 <= 0f)) {
        return 0f;
    }
    let _e362 = box[0u];
    if (_e362 > 0f) {
        let _e364 = box;
        let _e366 = (*v_2);
        let _e372 = unnamed_1.fogData[((8i + (5i * _e366)) + 3i)];
        param_152 = _e372;
        let _e373 = local_28;
        param_153 = _e373;
        let _e374 = turn_u0028_vf4_u003b_vf3_u003b((&param_152), (&param_153));
        inside_4 = (_e364.xyz - abs(_e374));
        let _e377 = inside_4;
        if any((_e377 <= vec3<f32>(0f, 0f, 0f))) {
            return 0f;
        }
        let _e380 = box;
        let _e383 = box[3u];
        let _e388 = inside_4;
        edge_2 = smoothstep(vec3<f32>(0f, 0f, 0f), max(min(_e380.xyz, vec3(_e383)), vec3(0.000001f)), _e388);
        let _e391 = edge_2[0u];
        let _e393 = edge_2[1u];
        let _e396 = edge_2[2u];
        let _e398 = density_2;
        density_2 = (_e398 * ((_e391 * _e393) * _e396));
    } else {
        let _e400 = r2_1;
        let _e402 = r2_1;
        let _e405 = density_2;
        density_2 = (_e405 * ((1f - _e400) * (1f - _e402)));
    }
    let _e408 = motion[3u];
    if (_e408 > 0f) {
        let _e410 = local_28;
        let _e411 = motion;
        let _e413 = (*time_2);
        let _e417 = sphere[3u];
        w = ((_e410 - (_e411.xyz * _e413)) * (3f / _e417));
        let _e420 = w;
        param_154 = (_e420.xz + vec2(1.7f));
        let _e424 = noise2_u0028_vf2_u003b((&param_154));
        let _e425 = w;
        param_155 = ((_e425.xy * 1.3f) + vec2(4.1f));
        let _e430 = noise2_u0028_vf2_u003b((&param_155));
        billow = (0.5f * (_e424 + _e430));
        let _e433 = billow;
        let _e437 = motion[3u];
        let _e439 = density_2;
        density_2 = (_e439 * mix(1f, (0.3f + (1.4f * _e433)), _e437));
    }
    let _e441 = density_2;
    return _e441;
}

fn noise3_u0028_vf3_u003b(p_15: ptr<function, vec3<f32>>) -> f32 {
    var q_7: vec3<f32>;
    var f_6: vec3<f32>;

    let _e300 = (*p_15);
    q_7 = floor(_e300);
    let _e302 = (*p_15);
    let _e303 = q_7;
    f_6 = (_e302 - _e303);
    let _e305 = q_7;
    let _e306 = f_6;
    let _e307 = f_6;
    let _e309 = f_6;
    let _e319 = textureSampleLevel(cloudNoiseTexture, cloudNoiseSampler, (((_e305 + ((_e306 * _e307) * (vec3(3f) - (_e309 * 2f)))) + vec3(0.5f)) / vec3(64f)), 0f);
    return _e319.z;
}

fn mistPoint_u0028_vi2_u003b(at_9: ptr<function, vec2<i32>>) -> vec2<f32> {
    var pair: vec4<f32>;
    var local_29: vec2<f32>;

    let _e303 = unnamed_1.fogData[53i][3u];
    let _e306 = (*at_9)[0u];
    let _e311 = (*at_9)[1u];
    let _e313 = textureLoad(localLightDataTexture, vec2<i32>((i32(_e303) + (_e306 >> u32(1i))), _e311), 0i);
    pair = _e313;
    let _e315 = (*at_9)[0u];
    if ((_e315 & 1i) == 0i) {
        let _e318 = pair;
        local_29 = _e318.xy;
    } else {
        let _e320 = pair;
        local_29 = _e320.zw;
    }
    let _e322 = local_29;
    return _e322;
}

fn mistAt_u0028_vf2_u003b(p_16: ptr<function, vec2<f32>>) -> vec2<f32> {
    var at_10: vec2<f32>;
    var last: f32;
    var q_8: vec2<i32>;
    var f_7: vec2<f32>;
    var param_156: vec2<i32>;
    var param_157: vec2<i32>;
    var param_158: vec2<i32>;
    var param_159: vec2<i32>;
    var phi_3093_: bool;

    let _e306 = (*p_16);
    let _e309 = unnamed_1.fogData[53i];
    let _e315 = unnamed_1.fogData[53i][2u];
    at_10 = ((_e306 - _e309.xy) * _e315);
    let _e320 = unnamed_1.fogData[57i][2u];
    last = (_e320 - 1f);
    let _e322 = at_10;
    let _e324 = any((_e322 < vec2<f32>(0f, 0f)));
    phi_3093_ = _e324;
    if !(_e324) {
        let _e326 = at_10;
        let _e327 = last;
        phi_3093_ = any((_e326 >= vec2(_e327)));
    }
    let _e332 = phi_3093_;
    if _e332 {
        return vec2<f32>(0f, 0f);
    }
    let _e333 = at_10;
    q_8 = vec2<i32>(_e333);
    let _e335 = at_10;
    let _e336 = q_8;
    f_7 = (_e335 - vec2<f32>(_e336));
    let _e339 = q_8;
    param_156 = _e339;
    let _e340 = mistPoint_u0028_vi2_u003b((&param_156));
    let _e341 = q_8;
    param_157 = (_e341 + vec2<i32>(1i, 0i));
    let _e343 = mistPoint_u0028_vi2_u003b((&param_157));
    let _e345 = f_7[0u];
    let _e348 = q_8;
    param_158 = (_e348 + vec2<i32>(0i, 1i));
    let _e350 = mistPoint_u0028_vi2_u003b((&param_158));
    let _e351 = q_8;
    param_159 = (_e351 + vec2<i32>(1i, 1i));
    let _e353 = mistPoint_u0028_vi2_u003b((&param_159));
    let _e355 = f_7[0u];
    let _e359 = f_7[1u];
    return mix(mix(_e340, _e343, vec2(_e345)), mix(_e350, _e353, vec2(_e355)), vec2(_e359));
}

fn mistDensity_u0028_vf3_u003b(p_17: ptr<function, vec3<f32>>) -> f32 {
    var here_1: vec2<f32>;
    var param_160: vec2<f32>;
    var soft: f32;
    var uneven: f32;
    var below: f32;
    var density_3: f32;
    var w_1: vec3<f32>;
    var broad: f32;
    var param_161: vec3<f32>;
    var fine: f32;
    var param_162: vec3<f32>;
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

    let _e321 = unnamed_1.fogData[54i][2u];
    if (_e321 <= 0f) {
        return 0f;
    }
    let _e323 = (*p_17);
    param_160 = _e323.xz;
    let _e325 = mistAt_u0028_vf2_u003b((&param_160));
    here_1 = _e325;
    let _e329 = unnamed_1.fogData[54i][1u];
    soft = _e329;
    let _e333 = unnamed_1.fogData[54i][3u];
    uneven = _e333;
    let _e335 = here_1[0u];
    let _e339 = unnamed_1.fogData[54i][0u];
    let _e342 = (*p_17)[1u];
    below = ((_e335 + _e339) - _e342);
    let _e345 = here_1[1u];
    let _e346 = (_e345 <= 0f);
    phi_3173_ = _e346;
    if !(_e346) {
        let _e348 = below;
        let _e349 = uneven;
        let _e351 = soft;
        phi_3173_ = (_e348 <= (-(_e349) * _e351));
    }
    let _e355 = phi_3173_;
    if _e355 {
        return 0f;
    }
    let _e359 = unnamed_1.fogData[54i][2u];
    let _e361 = here_1[1u];
    density_3 = (_e359 * _e361);
    let _e363 = uneven;
    if (_e363 > 0f) {
        let _e366 = (*p_17)[0u];
        let _e368 = (*p_17)[1u];
        let _e371 = (*p_17)[2u];
        let _e376 = unnamed_1.fogData[55i][2u];
        let _e381 = unnamed_1.fogData[55i][0u];
        let _e385 = unnamed_1.fogData[55i][3u];
        let _e389 = unnamed_1.fogData[55i][1u];
        w_1 = ((vec3<f32>(_e366, (2.2f * _e368), _e371) * _e376) - vec3<f32>(_e381, _e385, _e389));
        let _e392 = w_1;
        param_161 = _e392;
        let _e393 = noise3_u0028_vf3_u003b((&param_161));
        broad = _e393;
        let _e394 = w_1;
        let _e396 = broad;
        let _e401 = unnamed_1.fogData[55i][3u];
        param_162 = ((_e394 * 2.7f) + vec3<f32>((3.1f + _e396), (0.6f * _e401), 7.7f));
        let _e405 = noise3_u0028_vf3_u003b((&param_162));
        fine = _e405;
        let _e406 = broad;
        let _e408 = fine;
        billow_1 = ((0.65f * _e406) + (0.35f * _e408));
        let _e411 = uneven;
        let _e412 = soft;
        let _e414 = billow_1;
        let _e418 = below;
        below = (_e418 + ((_e411 * _e412) * ((2.4f * _e414) - 1.4f)));
        let _e420 = billow_1;
        let _e423 = uneven;
        let _e425 = density_3;
        density_3 = (_e425 * mix(1f, (smoothstep(0.22f, 0.72f, _e420) * 1.5f), _e423));
    }
    let _e427 = soft;
    let _e428 = below;
    let _e430 = density_3;
    density_3 = (_e430 * smoothstep(0f, _e427, _e428));
    let _e435 = unnamed_1.fogData[57i][3u];
    wakes = i32(_e435);
    i_6 = 0i;
    loop {
        let _e437 = i_6;
        if (_e437 < 6i) {
            let _e439 = i_6;
            let _e440 = wakes;
            if (_e439 >= _e440) {
                break;
            }
            let _e442 = i_6;
            let _e448 = unnamed_1.fogData[((56i + (2i * _e442)) + 0i)];
            way = _e448;
            let _e449 = i_6;
            let _e455 = unnamed_1.fogData[((56i + (2i * _e449)) + 1i)];
            size_5 = _e455;
            let _e456 = way;
            let _e458 = way;
            along_1 = (_e456.zw - _e458.xy);
            let _e461 = (*p_17);
            let _e463 = way;
            from_ = (_e461.xz - _e463.xy);
            let _e466 = from_;
            let _e467 = along_1;
            let _e469 = along_1;
            let _e470 = along_1;
            t_3 = clamp((dot(_e466, _e467) / max(dot(_e469, _e470), 0.000001f)), 0f, 1f);
            let _e475 = from_;
            let _e476 = along_1;
            let _e477 = t_3;
            let _e482 = size_5[0u];
            off_1 = (length((_e475 - (_e476 * _e477))) / _e482);
            let _e485 = size_5[1u];
            let _e486 = t_3;
            let _e490 = off_1;
            let _e495 = density_3;
            density_3 = (_e495 * (1f - ((_e485 * (1f - (0.8f * _e486))) * (1f - smoothstep(0.35f, 1f, _e490)))));
            continue;
        } else {
            break;
        }
        continuing {
            let _e497 = i_6;
            i_6 = (_e497 + 1i);
        }
    }
    let _e499 = density_3;
    return _e499;
}

fn boxPart_u0028_i1_u003b_vf3_u003b_vf3_u003b_f1_u003b(v_3: ptr<function, i32>, eye_3: ptr<function, vec3<f32>>, ray_9: ptr<function, vec3<f32>>, limit_1: ptr<function, f32>) -> vec2<f32> {
    var size_6: vec3<f32>;
    var from_1: vec3<f32>;
    var param_163: vec4<f32>;
    var param_164: vec3<f32>;
    var along_2: vec3<f32>;
    var param_165: vec4<f32>;
    var param_166: vec3<f32>;
    var a_10: vec3<f32>;
    var b_5: vec3<f32>;
    var near_1: vec3<f32>;
    var far_1: vec3<f32>;

    let _e312 = (*v_3);
    let _e318 = unnamed_1.fogData[((8i + (5i * _e312)) + 4i)];
    size_6 = _e318.xyz;
    let _e320 = (*v_3);
    let _e324 = (*eye_3);
    let _e325 = (*v_3);
    let _e331 = unnamed_1.fogData[((8i + (5i * _e325)) + 0i)];
    let _e336 = unnamed_1.fogData[((8i + (5i * _e320)) + 3i)];
    param_163 = _e336;
    param_164 = (_e324 - _e331.xyz);
    let _e337 = turn_u0028_vf4_u003b_vf3_u003b((&param_163), (&param_164));
    from_1 = _e337;
    let _e338 = (*v_3);
    let _e344 = unnamed_1.fogData[((8i + (5i * _e338)) + 3i)];
    param_165 = _e344;
    let _e345 = (*ray_9);
    param_166 = _e345;
    let _e346 = turn_u0028_vf4_u003b_vf3_u003b((&param_165), (&param_166));
    along_2 = _e346;
    let _e347 = along_2;
    let _e348 = along_2;
    along_2 = select(_e347, vec3<f32>(0.000001f, 0.000001f, 0.000001f), (abs(_e348) < vec3<f32>(0.000001f, 0.000001f, 0.000001f)));
    let _e352 = size_6;
    let _e354 = from_1;
    let _e356 = along_2;
    a_10 = ((-(_e352) - _e354) / _e356);
    let _e358 = size_6;
    let _e359 = from_1;
    let _e361 = along_2;
    b_5 = ((_e358 - _e359) / _e361);
    let _e363 = a_10;
    let _e364 = b_5;
    near_1 = min(_e363, _e364);
    let _e366 = a_10;
    let _e367 = b_5;
    far_1 = max(_e366, _e367);
    let _e370 = near_1[0u];
    let _e372 = near_1[1u];
    let _e375 = near_1[2u];
    let _e379 = far_1[0u];
    let _e381 = far_1[1u];
    let _e384 = far_1[2u];
    let _e385 = (*limit_1);
    return vec2<f32>(max(max(_e370, _e372), max(_e375, 0f)), min(min(_e379, _e381), min(_e384, _e385)));
}

fn boxSpan_u0028_vf3_u003b_vf3_u003b_f1_u003b_i1_u003b(eye_4: ptr<function, vec3<f32>>, ray_10: ptr<function, vec3<f32>>, limit_2: ptr<function, f32>, volumes: ptr<function, i32>) -> vec2<f32> {
    var span_1: vec2<f32>;
    var v_4: i32;
    var part_1: vec2<f32>;
    var param_167: i32;
    var param_168: vec3<f32>;
    var param_169: vec3<f32>;
    var param_170: f32;

    let _e308 = (*limit_2);
    span_1 = vec2<f32>(_e308, 0f);
    v_4 = 0i;
    loop {
        let _e310 = v_4;
        if (_e310 < 8i) {
            let _e312 = v_4;
            let _e313 = (*volumes);
            if (_e312 >= _e313) {
                break;
            }
            let _e315 = v_4;
            let _e322 = unnamed_1.fogData[((8i + (5i * _e315)) + 4i)][0u];
            if (_e322 <= 0f) {
                continue;
            }
            let _e324 = v_4;
            param_167 = _e324;
            let _e325 = (*eye_4);
            param_168 = _e325;
            let _e326 = (*ray_10);
            param_169 = _e326;
            let _e327 = (*limit_2);
            param_170 = _e327;
            let _e328 = boxPart_u0028_i1_u003b_vf3_u003b_vf3_u003b_f1_u003b((&param_167), (&param_168), (&param_169), (&param_170));
            part_1 = _e328;
            let _e330 = part_1[1u];
            let _e332 = part_1[0u];
            if (_e330 > _e332) {
                let _e335 = span_1[0u];
                let _e337 = part_1[0u];
                let _e340 = span_1[1u];
                let _e342 = part_1[1u];
                span_1 = vec2<f32>(min(_e335, _e337), max(_e340, _e342));
            }
            continue;
        } else {
            break;
        }
        continuing {
            let _e345 = v_4;
            v_4 = (_e345 + 1i);
        }
    }
    let _e347 = span_1;
    return _e347;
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

    let _e311 = unnamed_1.fogData[3i][1u];
    k_3 = _e311;
    let _e313 = (*eye_5)[1u];
    let _e317 = unnamed_1.fogData[3i][0u];
    from_2 = (_e313 - _e317);
    let _e320 = (*ray_11)[1u];
    let _e321 = (*t_4);
    rise_1 = (_e320 * _e321);
    let _e323 = from_2;
    let _e324 = rise_1;
    to_1 = (_e323 + _e324);
    let _e326 = rise_1;
    let _e328 = k_3;
    if ((abs(_e326) * _e328) < 0.01f) {
        let _e334 = unnamed_1.fogData[2i][3u];
        let _e335 = k_3;
        let _e337 = from_2;
        let _e338 = rise_1;
        let _e345 = (*t_4);
        return ((_e334 * exp((-(_e335) * max((_e337 + (0.5f * _e338)), 0f)))) * _e345);
    }
    let _e347 = from_2;
    if (_e347 > 0f) {
        let _e349 = k_3;
        let _e351 = from_2;
        let _e355 = k_3;
        local_30 = ((1f - exp((-(_e349) * _e351))) / _e355);
    } else {
        let _e357 = from_2;
        local_30 = _e357;
    }
    let _e358 = local_30;
    a_11 = _e358;
    let _e359 = to_1;
    if (_e359 > 0f) {
        let _e361 = k_3;
        let _e363 = to_1;
        let _e367 = k_3;
        local_31 = ((1f - exp((-(_e361) * _e363))) / _e367);
    } else {
        let _e369 = to_1;
        local_31 = _e369;
    }
    let _e370 = local_31;
    b_6 = _e370;
    let _e374 = unnamed_1.fogData[2i][3u];
    let _e375 = b_6;
    let _e376 = a_11;
    let _e380 = (*ray_11)[1u];
    return ((_e374 * (_e375 - _e376)) / _e380);
}

fn areaNearest_u0028_vf3_u003b_vf3_u003b_vf3_u003b_vf3_u003b(from_3: ptr<function, vec3<f32>>, ray_12: ptr<function, vec3<f32>>, side_5: ptr<function, vec3<f32>>, rise_2: ptr<function, vec3<f32>>) -> vec2<f32> {
    var t_5: f32;
    var apart: f32;
    var n_3: i32;
    var p_18: vec3<f32>;
    var q_9: vec3<f32>;

    let _e306 = (*from_3);
    let _e307 = (*ray_12);
    t_5 = -(dot(_e306, _e307));
    apart = 0f;
    n_3 = 0i;
    loop {
        let _e310 = n_3;
        if (_e310 < 3i) {
            let _e312 = (*from_3);
            let _e313 = (*ray_12);
            let _e314 = t_5;
            p_18 = (_e312 + (_e313 * _e314));
            let _e317 = (*side_5);
            let _e318 = p_18;
            let _e319 = (*side_5);
            let _e321 = (*side_5);
            let _e322 = (*side_5);
            let _e327 = (*rise_2);
            let _e328 = p_18;
            let _e329 = (*rise_2);
            let _e331 = (*rise_2);
            let _e332 = (*rise_2);
            q_9 = ((_e317 * clamp((dot(_e318, _e319) / dot(_e321, _e322)), -1f, 1f)) + (_e327 * clamp((dot(_e328, _e329) / dot(_e331, _e332)), -1f, 1f)));
            let _e338 = q_9;
            let _e339 = (*from_3);
            let _e341 = (*ray_12);
            t_5 = dot((_e338 - _e339), _e341);
            let _e343 = (*from_3);
            let _e344 = (*ray_12);
            let _e345 = t_5;
            let _e348 = q_9;
            apart = length(((_e343 + (_e344 * _e345)) - _e348));
            continue;
        } else {
            break;
        }
        continuing {
            let _e351 = n_3;
            n_3 = (_e351 + 1i);
        }
    }
    let _e353 = t_5;
    let _e354 = apart;
    return vec2<f32>(_e353, _e354);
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

    let _e315 = (*axis_2);
    let _e316 = (*ray_13);
    along_3 = dot(_e315, _e316);
    let _e318 = (*axis_2);
    let _e319 = (*from_4);
    start = dot(_e318, _e319);
    let _e321 = (*cosine);
    let _e322 = (*cosine);
    c2_ = (_e321 * _e322);
    let _e324 = along_3;
    let _e325 = along_3;
    let _e327 = c2_;
    a_12 = ((_e324 * _e325) - _e327);
    let _e329 = along_3;
    let _e330 = start;
    let _e332 = c2_;
    let _e333 = (*ray_13);
    let _e334 = (*from_4);
    b_7 = ((_e329 * _e330) - (_e332 * dot(_e333, _e334)));
    let _e338 = start;
    let _e339 = start;
    let _e341 = c2_;
    let _e342 = (*from_4);
    let _e343 = (*from_4);
    c_7 = ((_e338 * _e339) - (_e341 * dot(_e342, _e343)));
    let _e347 = a_12;
    if (abs(_e347) < 0.00001f) {
        let _e350 = a_12;
        a_12 = select(0.00001f, -0.00001f, (_e350 < 0f));
    }
    let _e353 = b_7;
    let _e354 = b_7;
    let _e356 = a_12;
    let _e357 = c_7;
    root = ((_e353 * _e354) - (_e356 * _e357));
    let _e360 = root;
    if (_e360 <= 0f) {
        let _e362 = a_12;
        let _e364 = (*span_2);
        return select(_e364, vec2<f32>(1f, 0f), vec2((_e362 < 0f)));
    }
    let _e367 = root;
    root = sqrt(_e367);
    let _e369 = b_7;
    let _e371 = root;
    let _e373 = a_12;
    first_4 = ((-(_e369) - _e371) / _e373);
    let _e375 = b_7;
    let _e377 = root;
    let _e379 = a_12;
    second_1 = ((-(_e375) + _e377) / _e379);
    let _e381 = first_4;
    let _e382 = second_1;
    lo_1 = min(_e381, _e382);
    let _e384 = first_4;
    let _e385 = second_1;
    hi_1 = max(_e384, _e385);
    let _e387 = a_12;
    if (_e387 < 0f) {
        let _e389 = start;
        let _e390 = along_3;
        let _e392 = lo_1;
        let _e393 = hi_1;
        if ((_e389 + ((_e390 * 0.5f) * (_e392 + _e393))) > 0f) {
            let _e399 = (*span_2)[0u];
            let _e400 = lo_1;
            let _e403 = (*span_2)[1u];
            let _e404 = hi_1;
            local_32 = vec2<f32>(max(_e399, _e400), min(_e403, _e404));
        } else {
            local_32 = vec2<f32>(1f, 0f);
        }
        let _e407 = local_32;
        return _e407;
    }
    let _e408 = along_3;
    if (_e408 > 0f) {
        let _e411 = (*span_2)[0u];
        let _e412 = hi_1;
        let _e415 = (*span_2)[1u];
        local_33 = vec2<f32>(max(_e411, _e412), _e415);
    } else {
        let _e418 = (*span_2)[0u];
        let _e420 = (*span_2)[1u];
        let _e421 = lo_1;
        local_33 = vec2<f32>(_e418, min(_e420, _e421));
    }
    let _e424 = local_33;
    return _e424;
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
    var clustered: bool;
    var masked: bool;
    var lights: i32;
    var lists: i32;
    var local_35: i32;
    var local_36: i32;
    var slice_1: i32;
    var first_5: i32;
    var count_4: i32;
    var mask: i32;
    var address: i32;
    var param_171: i32;
    var cluster_1: i32;
    var ranges_1: vec4<f32>;
    var param_172: i32;
    var entry_1: vec2<f32>;
    var local_37: vec2<f32>;
    var m: i32;
    var item_1: i32;
    var i_7: i32;
    var param_173: i32;
    var source_1: vec4<f32>;
    var param_174: i32;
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
    var param_175: i32;
    var intensity_1: vec4<f32>;
    var param_176: i32;
    var cone_1: vec4<f32>;
    var spot: bool;
    var moreAt: i32;
    var more_2: vec4<f32>;
    var local_39: vec4<f32>;
    var param_177: i32;
    var own: f32;
    var area: bool;
    var side_6: vec3<f32>;
    var rise_3: vec3<f32>;
    var param_178: i32;
    var param_179: vec2<f32>;
    var param_180: vec3<f32>;
    var param_181: vec3<f32>;
    var param_182: vec3<f32>;
    var param_183: f32;
    var h_3: f32;
    var shift: f32;
    var along_4: f32;
    var plane: f32;
    var param_184: i32;
    var param_185: i32;
    var nearest: vec2<f32>;
    var param_186: vec3<f32>;
    var param_187: vec3<f32>;
    var param_188: vec3<f32>;
    var param_189: vec3<f32>;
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
    var n_4: i32;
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
    var param_190: vec3<f32>;
    var param_191: vec3<f32>;
    var param_192: vec3<f32>;
    var param_193: vec3<f32>;
    var param_194: f32;
    var angle_3: f32;
    var local_45: f32;
    var high_3: f32;
    var thin: f32;
    var fog: f32;
    var depth_3: f32;
    var local_46: f32;
    var param_195: vec3<f32>;
    var param_196: vec3<f32>;
    var param_197: f32;
    var local_47: f32;
    var open: bool;
    var local_48: f32;
    var param_198: vec3<f32>;
    var param_199: i32;
    var local_49: f32;
    var param_200: vec3<f32>;
    var param_201: i32;
    var param_202: vec3<f32>;
    var eighth: f32;
    var part_2: i32;
    var before_1: f32;
    var local_50: f32;
    var local_51: f32;
    var after: f32;
    var local_52: f32;
    var thicker: f32;
    var local_53: f32;
    var param_203: f32;
    var param_204: vec3<f32>;
    var param_205: vec3<f32>;
    var param_206: f32;
    var param_207: f32;
    var param_208: i32;
    var param_209: f32;
    var param_210: f32;
    var param_211: vec3<f32>;
    var param_212: vec3<f32>;
    var local_54: f32;
    var param_213: i32;
    var param_214: f32;
    var param_215: f32;
    var param_216: vec3<f32>;
    var param_217: vec3<f32>;
    var phi_4811_: bool;
    var phi_5055_: bool;
    var phi_5576_: bool;

    let _e459 = unnamed.localLights[1i];
    grid_2 = _e459;
    let _e462 = unnamed.localLights[2i];
    slices_1 = _e462;
    let _e466 = unnamed_1.fogData[3i][2u];
    g_5 = _e466;
    let _e470 = unnamed_1.fogData[3i][1u];
    k_4 = _e470;
    let _e472 = (*eye_6)[1u];
    let _e476 = unnamed_1.fogData[3i][0u];
    low_2 = (_e472 - _e476);
    let _e478 = low_2;
    if (_e478 > 0f) {
        let _e480 = k_4;
        let _e482 = low_2;
        let _e486 = k_4;
        local_34 = ((1f - exp((-(_e480) * _e482))) / _e486);
    } else {
        let _e488 = low_2;
        local_34 = _e488;
    }
    let _e489 = local_34;
    below_1 = _e489;
    sum_2 = vec3<f32>(0f, 0f, 0f);
    let _e493 = unnamed_1.fogData[4i][2u];
    taps = clamp((4i + (i32(_e493) / 2i)), 8i, 40i);
    let _e501 = unnamed_1.fogData[50i][3u];
    clustered = (i32(_e501) == 0i);
    let _e507 = unnamed_1.fogData[50i][3u];
    masked = (i32(_e507) > 1i);
    let _e513 = unnamed.localLights[0i][0u];
    lights = i32(_e513);
    let _e515 = clustered;
    if _e515 {
        let _e517 = grid_2[2u];
        local_35 = i32(_e517);
    } else {
        let _e519 = masked;
        if _e519 {
            let _e520 = lights;
            local_36 = ((_e520 + 23i) / 24i);
        } else {
            local_36 = 1i;
        }
        let _e523 = local_36;
        local_35 = _e523;
    }
    let _e524 = local_35;
    lists = _e524;
    slice_1 = 0i;
    loop {
        let _e525 = slice_1;
        let _e526 = lists;
        if (_e525 < _e526) {
            first_5 = 0i;
            let _e528 = lights;
            count_4 = _e528;
            mask = 0i;
            let _e529 = masked;
            if _e529 {
                let _e530 = slice_1;
                let _e533 = grid_2[1u];
                let _e537 = (*tile_3)[1u];
                let _e540 = grid_2[0u];
                let _e544 = (*tile_3)[0u];
                address = (((((_e530 / 4i) * i32(_e533)) + _e537) * i32(_e540)) + _e544);
                let _e549 = unnamed_1.fogData[50i][3u];
                let _e551 = address;
                param_171 = (i32(_e549) + _e551);
                let _e553 = lightTexel_u0028_i1_u003b((&param_171));
                let _e554 = slice_1;
                let _e555 = (_e554 & 3i);
                mask = i32(select(select(select(_e553[0i], _e553[1i], (1i == _e555)), _e553[2i], (2i == _e555)), _e553[3i], (3i == _e555)));
                let _e571 = mask;
                count_4 = countOneBits(_e571);
            } else {
                let _e573 = clustered;
                if _e573 {
                    let _e574 = slice_1;
                    let _e575 = (_e574 > 0i);
                    phi_4811_ = _e575;
                    if _e575 {
                        let _e577 = slices_1[0u];
                        let _e578 = slice_1;
                        let _e581 = slices_1[1u];
                        let _e585 = (*limit_3);
                        phi_4811_ = ((_e577 * exp((f32(_e578) / _e581))) > _e585);
                    }
                    let _e588 = phi_4811_;
                    if _e588 {
                        break;
                    }
                    let _e589 = slice_1;
                    let _e591 = grid_2[1u];
                    let _e595 = (*tile_3)[1u];
                    let _e598 = grid_2[0u];
                    let _e602 = (*tile_3)[0u];
                    cluster_1 = ((((_e589 * i32(_e591)) + _e595) * i32(_e598)) + _e602);
                    let _e605 = grid_2[3u];
                    let _e607 = cluster_1;
                    param_172 = (i32(_e605) + (_e607 / 2i));
                    let _e610 = lightTexel_u0028_i1_u003b((&param_172));
                    ranges_1 = _e610;
                    let _e611 = cluster_1;
                    if ((_e611 & 1i) == 0i) {
                        let _e614 = ranges_1;
                        local_37 = _e614.xy;
                    } else {
                        let _e616 = ranges_1;
                        local_37 = _e616.zw;
                    }
                    let _e618 = local_37;
                    entry_1 = _e618;
                    let _e620 = entry_1[0u];
                    first_5 = i32(_e620);
                    let _e623 = entry_1[1u];
                    count_4 = i32(_e623);
                }
            }
            m = 0i;
            loop {
                let _e625 = m;
                let _e626 = count_4;
                if (_e625 < _e626) {
                    let _e628 = first_5;
                    let _e629 = m;
                    item_1 = (_e628 + _e629);
                    let _e631 = item_1;
                    i_7 = _e631;
                    let _e632 = masked;
                    if _e632 {
                        let _e633 = slice_1;
                        let _e635 = mask;
                        i_7 = ((24i * _e633) + firstTrailingBit(_e635));
                        let _e638 = mask;
                        let _e640 = mask;
                        mask = (_e640 & (_e638 - 1i));
                    } else {
                        let _e642 = clustered;
                        if _e642 {
                            let _e644 = slices_1[2u];
                            let _e646 = item_1;
                            param_173 = (i32(_e644) + (_e646 / 4i));
                            let _e649 = lightTexel_u0028_i1_u003b((&param_173));
                            let _e650 = item_1;
                            let _e651 = (_e650 & 3i);
                            i_7 = i32(select(select(select(_e649[0i], _e649[1i], (1i == _e651)), _e649[2i], (2i == _e651)), _e649[3i], (3i == _e651)));
                        }
                    }
                    let _e667 = i_7;
                    param_174 = (4i * _e667);
                    let _e669 = lightTexel_u0028_i1_u003b((&param_174));
                    source_1 = _e669;
                    let _e670 = (*eye_6);
                    let _e671 = source_1;
                    from_5 = (_e670 - _e671.xyz);
                    let _e674 = from_5;
                    let _e675 = (*ray_14);
                    middle_1 = -(dot(_e674, _e675));
                    let _e679 = source_1[3u];
                    let _e681 = source_1[3u];
                    r2_2 = (_e679 * _e681);
                    let _e683 = from_5;
                    let _e684 = from_5;
                    let _e686 = middle_1;
                    let _e687 = middle_1;
                    near2_ = max((dot(_e683, _e684) - (_e686 * _e687)), 0f);
                    let _e691 = near2_;
                    let _e692 = r2_2;
                    if (_e691 >= _e692) {
                        continue;
                    }
                    let _e694 = r2_2;
                    let _e695 = near2_;
                    reach_1 = sqrt((_e694 - _e695));
                    let _e698 = middle_1;
                    let _e699 = reach_1;
                    let _e702 = middle_1;
                    let _e703 = reach_1;
                    let _e705 = (*limit_3);
                    span_3 = vec2<f32>(max((_e698 - _e699), 0f), min((_e702 + _e703), _e705));
                    let _e709 = span_3[1u];
                    let _e711 = span_3[0u];
                    if (_e709 <= _e711) {
                        continue;
                    }
                    let _e713 = clustered;
                    if _e713 {
                        let _e715 = span_3[0u];
                        let _e717 = span_3[1u];
                        enter = mix(_e715, _e717, 0.001f);
                        let _e719 = enter;
                        let _e721 = slices_1[0u];
                        if (_e719 <= _e721) {
                            local_38 = 0i;
                        } else {
                            let _e723 = enter;
                            let _e725 = slices_1[0u];
                            let _e729 = slices_1[1u];
                            local_38 = i32(floor((log((_e723 / _e725)) * _e729)));
                        }
                        let _e733 = local_38;
                        home = _e733;
                        let _e734 = home;
                        let _e735 = slice_1;
                        if (_e734 != _e735) {
                            continue;
                        }
                    }
                    let _e737 = i_7;
                    param_175 = ((4i * _e737) + 3i);
                    let _e740 = lightTexel_u0028_i1_u003b((&param_175));
                    settings_1 = _e740;
                    let _e741 = i_7;
                    param_176 = ((4i * _e741) + 1i);
                    let _e744 = lightTexel_u0028_i1_u003b((&param_176));
                    intensity_1 = _e744;
                    cone_1 = vec4<f32>(0f, 0f, 0f, 0f);
                    let _e746 = settings_1[2u];
                    if (_e746 <= 0f) {
                        continue;
                    }
                    let _e749 = intensity_1[3u];
                    spot = (_e749 > 0.5f);
                    let _e752 = grid_2[3u];
                    let _e754 = i_7;
                    let _e758 = unnamed.localLights[0i][0u];
                    moreAt = (i32(_e752) + (3i * (_e754 - i32(_e758))));
                    let _e764 = intensity_1[3u];
                    if (abs((_e764 - 0.5f)) > 1f) {
                        let _e768 = moreAt;
                        param_177 = _e768;
                        let _e769 = lightTexel_u0028_i1_u003b((&param_177));
                        local_39 = _e769;
                    } else {
                        local_39 = vec4<f32>(0f, 0f, 0f, 0f);
                    }
                    let _e770 = local_39;
                    more_2 = _e770;
                    let _e772 = more_2[1u];
                    own = _e772;
                    let _e773 = spot;
                    phi_5055_ = _e773;
                    if _e773 {
                        let _e775 = more_2[2u];
                        phi_5055_ = (_e775 > 0f);
                    }
                    let _e778 = phi_5055_;
                    area = _e778;
                    side_6 = vec3<f32>(0f, 0f, 0f);
                    rise_3 = vec3<f32>(0f, 0f, 0f);
                    let _e779 = spot;
                    if _e779 {
                        let _e780 = i_7;
                        param_178 = ((4i * _e780) + 2i);
                        let _e783 = lightTexel_u0028_i1_u003b((&param_178));
                        cone_1 = _e783;
                        let _e785 = cone_1[3u];
                        if (_e785 > 0f) {
                            let _e787 = span_3;
                            param_179 = _e787;
                            let _e788 = from_5;
                            param_180 = _e788;
                            let _e789 = (*ray_14);
                            param_181 = _e789;
                            let _e790 = cone_1;
                            param_182 = _e790.xyz;
                            let _e793 = cone_1[3u];
                            param_183 = _e793;
                            let _e794 = clipCone_u0028_vf2_u003b_vf3_u003b_vf3_u003b_vf3_u003b_f1_u003b((&param_179), (&param_180), (&param_181), (&param_182), (&param_183));
                            span_3 = _e794;
                        }
                        let _e796 = span_3[1u];
                        let _e798 = span_3[0u];
                        if (_e796 <= _e798) {
                            continue;
                        }
                    }
                    let _e800 = near2_;
                    h_3 = max(sqrt(_e800), 0.1f);
                    shift = 0f;
                    let _e803 = area;
                    if _e803 {
                        let _e804 = cone_1;
                        let _e806 = (*ray_14);
                        along_4 = dot(_e804.xyz, _e806);
                        let _e808 = cone_1;
                        let _e810 = from_5;
                        plane = -(dot(_e808.xyz, _e810));
                        let _e813 = along_4;
                        if (abs(_e813) < 0.00001f) {
                            let _e816 = plane;
                            if (_e816 > 0f) {
                                continue;
                            }
                        } else {
                            let _e818 = along_4;
                            if (_e818 > 0f) {
                                let _e821 = span_3[0u];
                                let _e822 = plane;
                                let _e823 = along_4;
                                span_3[0u] = max(_e821, (_e822 / _e823));
                            } else {
                                let _e828 = span_3[1u];
                                let _e829 = plane;
                                let _e830 = along_4;
                                span_3[1u] = min(_e828, (_e829 / _e830));
                            }
                        }
                        let _e835 = span_3[1u];
                        let _e837 = span_3[0u];
                        if (_e835 <= _e837) {
                            continue;
                        }
                        let _e839 = moreAt;
                        param_184 = (_e839 + 1i);
                        let _e841 = lightTexel_u0028_i1_u003b((&param_184));
                        side_6 = _e841.xyz;
                        let _e843 = moreAt;
                        param_185 = (_e843 + 2i);
                        let _e845 = lightTexel_u0028_i1_u003b((&param_185));
                        rise_3 = _e845.xyz;
                        let _e847 = from_5;
                        param_186 = _e847;
                        let _e848 = (*ray_14);
                        param_187 = _e848;
                        let _e849 = side_6;
                        param_188 = _e849;
                        let _e850 = rise_3;
                        param_189 = _e850;
                        let _e851 = areaNearest_u0028_vf3_u003b_vf3_u003b_vf3_u003b_vf3_u003b((&param_186), (&param_187), (&param_188), (&param_189));
                        nearest = _e851;
                        let _e853 = nearest[0u];
                        let _e854 = middle_1;
                        shift = (_e853 - _e854);
                        let _e857 = nearest[0u];
                        middle_1 = _e857;
                        let _e859 = nearest[1u];
                        let _e860 = side_6;
                        let _e862 = rise_3;
                        h_3 = max(max(_e859, min(length(_e860), length(_e862))), 0.1f);
                    }
                    let _e868 = span_3[0u];
                    let _e869 = middle_1;
                    let _e871 = h_3;
                    a_13 = atan(((_e868 - _e869) / _e871));
                    let _e875 = span_3[1u];
                    let _e876 = middle_1;
                    let _e878 = h_3;
                    b_8 = atan(((_e875 - _e876) / _e878));
                    let _e881 = a_13;
                    let _e882 = b_8;
                    center_1 = tan((0.5f * (_e881 + _e882)));
                    let _e886 = b_8;
                    let _e887 = a_13;
                    sides = tan((vec2<f32>(0.5384693f, 0.9061798f) * (0.5f * (_e886 - _e887))));
                    total = 0f;
                    whole = 0f;
                    lit_3 = 0f;
                    let _e895 = unnamed_1.fogData[54i][2u];
                    smoothTaps = select(5i, 14i, (_e895 > 0f));
                    nearest_1 = 0f;
                    reaches = 0f;
                    let _e898 = smoothTaps;
                    if (_e898 > 5i) {
                        let _e901 = span_3[0u];
                        let _e902 = middle_1;
                        let _e904 = h_3;
                        nearest_1 = asinh(((_e901 - _e902) / _e904));
                        let _e908 = span_3[1u];
                        let _e909 = middle_1;
                        let _e911 = h_3;
                        let _e914 = nearest_1;
                        reaches = (asinh(((_e908 - _e909) / _e911)) - _e914);
                    }
                    let _e917 = settings_1[1u];
                    shadowed = (_e917 > 0.5f);
                    let _e919 = shadowed;
                    let _e920 = smoothTaps;
                    both = (_e919 && (_e920 > 5i));
                    let _e923 = shadowed;
                    let _e924 = both;
                    if (_e923 && !(_e924)) {
                        let _e927 = smoothTaps;
                        let _e928 = taps;
                        local_40 = (_e927 + _e928);
                    } else {
                        let _e930 = smoothTaps;
                        local_40 = _e930;
                    }
                    let _e931 = local_40;
                    last_1 = _e931;
                    n_4 = 0i;
                    loop {
                        let _e932 = n_4;
                        let _e933 = last_1;
                        if (_e932 < _e933) {
                            let _e935 = n_4;
                            if (_e935 == 2i) {
                                local_41 = 0f;
                            } else {
                                let _e937 = n_4;
                                if (_e937 == 0i) {
                                    let _e940 = sides[1u];
                                    local_42 = -(_e940);
                                } else {
                                    let _e942 = n_4;
                                    if (_e942 == 1i) {
                                        let _e945 = sides[0u];
                                        local_43 = -(_e945);
                                    } else {
                                        let _e947 = n_4;
                                        if (_e947 == 3i) {
                                            let _e950 = sides[0u];
                                            local_44 = _e950;
                                        } else {
                                            let _e952 = sides[1u];
                                            local_44 = _e952;
                                        }
                                        let _e953 = local_44;
                                        local_43 = _e953;
                                    }
                                    let _e954 = local_43;
                                    local_42 = _e954;
                                }
                                let _e955 = local_42;
                                local_41 = _e955;
                            }
                            let _e956 = local_41;
                            place_1 = _e956;
                            let _e957 = n_4;
                            let _e958 = smoothTaps;
                            if (_e957 >= _e958) {
                                let _e960 = b_8;
                                let _e961 = a_13;
                                let _e963 = n_4;
                                let _e964 = smoothTaps;
                                let _e967 = (*offset_2);
                                let _e969 = taps;
                                place_1 = tan(((_e960 - _e961) * (((f32((_e963 - _e964)) + _e967) / f32(_e969)) - 0.5f)));
                            }
                            let _e975 = h_3;
                            let _e976 = center_1;
                            let _e977 = place_1;
                            let _e980 = center_1;
                            let _e981 = place_1;
                            x_4 = ((_e975 * (_e976 + _e977)) / (1f - (_e980 * _e981)));
                            let _e985 = smoothTaps;
                            let _e987 = n_4;
                            let _e988 = smoothTaps;
                            if ((_e985 > 5i) && (_e987 < _e988)) {
                                let _e991 = h_3;
                                let _e992 = nearest_1;
                                let _e993 = reaches;
                                let _e994 = n_4;
                                let _e996 = (*offset_2);
                                let _e999 = smoothTaps;
                                x_4 = (_e991 * sinh((_e992 + ((_e993 * (f32(_e994) + _e996)) / f32(_e999)))));
                            }
                            let _e1005 = middle_1;
                            let _e1006 = x_4;
                            t_6 = (_e1005 + _e1006);
                            let _e1008 = x_4;
                            let _e1009 = shift;
                            y_5 = (_e1008 + _e1009);
                            let _e1011 = near2_;
                            let _e1012 = y_5;
                            let _e1013 = y_5;
                            d2_3 = max((_e1011 + (_e1012 * _e1013)), 0.00000001f);
                            let _e1017 = d2_3;
                            let _e1018 = r2_2;
                            ratio_2 = min((_e1017 / _e1018), 1f);
                            let _e1021 = y_5;
                            let _e1023 = d2_3;
                            cosine_1 = (-(_e1021) * inverseSqrt(_e1023));
                            glow_2 = vec4<f32>(0f, 0f, 0f, 0f);
                            let _e1026 = (*eye_6);
                            let _e1027 = (*ray_14);
                            let _e1028 = t_6;
                            p_19 = (_e1026 + (_e1027 * _e1028));
                            let _e1031 = ratio_2;
                            let _e1032 = ratio_2;
                            let _e1035 = ratio_2;
                            let _e1036 = ratio_2;
                            let _e1040 = h_3;
                            let _e1041 = h_3;
                            let _e1043 = x_4;
                            let _e1044 = x_4;
                            let _e1048 = h_3;
                            let _e1049 = d2_3;
                            light_2 = ((((1f - (_e1031 * _e1032)) * (1f - (_e1035 * _e1036))) * ((_e1040 * _e1041) + (_e1043 * _e1044))) / (_e1048 * max(_e1049, 0.01f)));
                            let _e1053 = own;
                            if (_e1053 != 0f) {
                                let _e1055 = d2_3;
                                let _e1057 = own;
                                let _e1059 = light_2;
                                light_2 = (_e1059 * pow(max(_e1055, 0.0001f), _e1057));
                            }
                            let _e1061 = area;
                            if _e1061 {
                                let _e1062 = p_19;
                                let _e1063 = source_1;
                                param_190 = (_e1062 - _e1063.xyz);
                                let _e1066 = cone_1;
                                param_191 = _e1066.xyz;
                                let _e1068 = side_6;
                                param_192 = _e1068;
                                let _e1069 = rise_3;
                                param_193 = _e1069;
                                let _e1071 = more_2[2u];
                                param_194 = _e1071;
                                let _e1072 = areaGlow_u0028_vf3_u003b_vf3_u003b_vf3_u003b_vf3_u003b_f1_u003b((&param_190), (&param_191), (&param_192), (&param_193), (&param_194));
                                glow_2 = _e1072;
                                let _e1073 = d2_3;
                                let _e1076 = glow_2[3u];
                                let _e1078 = light_2;
                                light_2 = (_e1078 * (max(_e1073, 0.01f) * _e1076));
                            } else {
                                let _e1080 = spot;
                                if _e1080 {
                                    let _e1081 = cone_1;
                                    let _e1083 = p_19;
                                    let _e1084 = source_1;
                                    let _e1088 = d2_3;
                                    angle_3 = (dot(_e1081.xyz, (_e1083 - _e1084.xyz)) * inverseSqrt(_e1088));
                                    let _e1092 = settings_1[0u];
                                    let _e1094 = cone_1[3u];
                                    if (_e1092 > _e1094) {
                                        let _e1097 = cone_1[3u];
                                        let _e1099 = settings_1[0u];
                                        let _e1100 = angle_3;
                                        local_45 = smoothstep(_e1097, _e1099, _e1100);
                                    } else {
                                        let _e1103 = cone_1[3u];
                                        let _e1104 = angle_3;
                                        local_45 = step(_e1103, _e1104);
                                    }
                                    let _e1106 = local_45;
                                    let _e1107 = light_2;
                                    light_2 = (_e1107 * _e1106);
                                }
                            }
                            let _e1109 = light_2;
                            if (_e1109 <= 0f) {
                                continue;
                            }
                            let _e1112 = p_19[1u];
                            let _e1116 = unnamed_1.fogData[3i][0u];
                            high_3 = (_e1112 - _e1116);
                            let _e1118 = k_4;
                            let _e1120 = high_3;
                            thin = exp((-(_e1118) * max(_e1120, 0f)));
                            let _e1127 = unnamed_1.fogData[2i][3u];
                            let _e1128 = thin;
                            fog = (_e1127 * _e1128);
                            let _e1130 = high_3;
                            let _e1131 = low_2;
                            let _e1134 = k_4;
                            if ((abs((_e1130 - _e1131)) * _e1134) < 0.01f) {
                                let _e1137 = (*eye_6);
                                param_195 = _e1137;
                                let _e1138 = (*ray_14);
                                param_196 = _e1138;
                                let _e1139 = t_6;
                                param_197 = _e1139;
                                let _e1140 = fogDepth_u0028_vf3_u003b_vf3_u003b_f1_u003b((&param_195), (&param_196), (&param_197));
                                local_46 = _e1140;
                            } else {
                                let _e1144 = unnamed_1.fogData[2i][3u];
                                let _e1145 = high_3;
                                if (_e1145 > 0f) {
                                    let _e1147 = thin;
                                    let _e1149 = k_4;
                                    local_47 = ((1f - _e1147) / _e1149);
                                } else {
                                    let _e1151 = high_3;
                                    local_47 = _e1151;
                                }
                                let _e1152 = local_47;
                                let _e1153 = below_1;
                                let _e1157 = (*ray_14)[1u];
                                local_46 = ((_e1144 * (_e1152 - _e1153)) / _e1157);
                            }
                            let _e1159 = local_46;
                            depth_3 = _e1159;
                            let _e1160 = t_6;
                            let _e1162 = (*cover_3)[0u];
                            let _e1163 = (_e1160 < _e1162);
                            phi_5576_ = _e1163;
                            if !(_e1163) {
                                let _e1165 = t_6;
                                let _e1167 = (*cover_3)[1u];
                                phi_5576_ = (_e1165 > _e1167);
                            }
                            let _e1170 = phi_5576_;
                            open = _e1170;
                            let _e1171 = (*rainHaze);
                            if (_e1171 > 0f) {
                                let _e1173 = open;
                                if _e1173 {
                                    let _e1174 = (*rainHaze);
                                    local_48 = _e1174;
                                } else {
                                    let _e1175 = (*rainHaze);
                                    let _e1176 = p_19;
                                    param_198 = _e1176;
                                    param_199 = 0i;
                                    let _e1177 = airCover_u0028_vf3_u003b_i1_u003b((&param_198), (&param_199));
                                    local_48 = (_e1175 * (1f - _e1177));
                                }
                                let _e1180 = local_48;
                                let _e1181 = fog;
                                fog = (_e1181 + _e1180);
                            }
                            let _e1183 = (*snowHaze);
                            if (_e1183 > 0f) {
                                let _e1185 = open;
                                if _e1185 {
                                    let _e1186 = (*snowHaze);
                                    local_49 = _e1186;
                                } else {
                                    let _e1187 = (*snowHaze);
                                    let _e1188 = p_19;
                                    param_200 = _e1188;
                                    param_201 = 1i;
                                    let _e1189 = airCover_u0028_vf3_u003b_i1_u003b((&param_200), (&param_201));
                                    local_49 = (_e1187 * (1f - _e1189));
                                }
                                let _e1192 = local_49;
                                let _e1193 = fog;
                                fog = (_e1193 + _e1192);
                            }
                            let _e1195 = p_19;
                            param_202 = _e1195;
                            let _e1196 = mistDensity_u0028_vf3_u003b((&param_202));
                            let _e1197 = fog;
                            fog = (_e1197 + _e1196);
                            let _e1199 = t_6;
                            let _e1201 = (*limit_3);
                            eighth = clamp(((8f * _e1199) / _e1201), 0f, 7.999f);
                            let _e1204 = eighth;
                            part_2 = i32(_e1204);
                            let _e1206 = part_2;
                            if (_e1206 == 0i) {
                                local_50 = 0f;
                            } else {
                                let _e1208 = part_2;
                                if (_e1208 <= 4i) {
                                    let _e1210 = part_2;
                                    let _e1213 = (*early)[(_e1210 - 1i)];
                                    local_51 = _e1213;
                                } else {
                                    let _e1214 = part_2;
                                    let _e1217 = (*late)[(_e1214 - 5i)];
                                    local_51 = _e1217;
                                }
                                let _e1218 = local_51;
                                local_50 = _e1218;
                            }
                            let _e1219 = local_50;
                            before_1 = _e1219;
                            let _e1220 = part_2;
                            if (_e1220 < 4i) {
                                let _e1222 = part_2;
                                let _e1224 = (*early)[_e1222];
                                local_52 = _e1224;
                            } else {
                                let _e1225 = part_2;
                                let _e1228 = (*late)[(_e1225 - 4i)];
                                local_52 = _e1228;
                            }
                            let _e1229 = local_52;
                            after = _e1229;
                            let _e1230 = before_1;
                            let _e1231 = after;
                            let _e1232 = eighth;
                            thicker = mix(_e1230, _e1231, fract(_e1232));
                            let _e1235 = fog;
                            let _e1236 = depth_3;
                            let _e1238 = thicker;
                            let _e1242 = area;
                            if _e1242 {
                                let _e1243 = g_5;
                                param_203 = _e1243;
                                let _e1244 = (*ray_14);
                                param_204 = _e1244;
                                let _e1245 = glow_2;
                                param_205 = _e1245.xyz;
                                let _e1247 = areaPhase_u0028_f1_u003b_vf3_u003b_vf3_u003b((&param_203), (&param_204), (&param_205));
                                local_53 = _e1247;
                            } else {
                                let _e1248 = g_5;
                                param_206 = _e1248;
                                let _e1249 = cosine_1;
                                param_207 = _e1249;
                                let _e1250 = phase_u0028_f1_u003b_f1_u003b((&param_206), (&param_207));
                                local_53 = _e1250;
                            }
                            let _e1251 = local_53;
                            let _e1253 = light_2;
                            light_2 = (_e1253 * ((_e1235 * exp((-(_e1236) - _e1238))) * _e1251));
                            let _e1255 = smoothTaps;
                            if (_e1255 > 5i) {
                                let _e1257 = both;
                                let _e1258 = light_2;
                                if (_e1257 && (_e1258 > 0f)) {
                                    let _e1261 = i_7;
                                    param_208 = _e1261;
                                    let _e1263 = settings_1[1u];
                                    param_209 = _e1263;
                                    let _e1265 = intensity_1[3u];
                                    param_210 = _e1265;
                                    let _e1266 = source_1;
                                    param_211 = _e1266.xyz;
                                    let _e1268 = p_19;
                                    param_212 = _e1268;
                                    let _e1269 = lampVisibility_u0028_i1_u003b_f1_u003b_f1_u003b_vf3_u003b_vf3_u003b((&param_208), (&param_209), (&param_210), (&param_211), (&param_212));
                                    let _e1270 = light_2;
                                    light_2 = (_e1270 * _e1269);
                                }
                                let _e1272 = light_2;
                                let _e1274 = h_3;
                                let _e1276 = h_3;
                                let _e1277 = h_3;
                                let _e1279 = x_4;
                                let _e1280 = x_4;
                                let _e1285 = reaches;
                                let _e1287 = smoothTaps;
                                let _e1289 = b_8;
                                let _e1290 = a_13;
                                let _e1294 = total;
                                total = (_e1294 + (((((2f * _e1272) * _e1274) * inverseSqrt(((_e1276 * _e1277) + (_e1279 * _e1280)))) * _e1285) / (f32(_e1287) * (_e1289 - _e1290))));
                            } else {
                                let _e1296 = n_4;
                                let _e1297 = smoothTaps;
                                if (_e1296 < _e1297) {
                                    let _e1299 = n_4;
                                    if (_e1299 == 2i) {
                                        local_54 = 0.5688889f;
                                    } else {
                                        let _e1301 = n_4;
                                        let _e1303 = n_4;
                                        local_54 = select(0.2369269f, 0.4786287f, ((_e1301 == 1i) || (_e1303 == 3i)));
                                    }
                                    let _e1307 = local_54;
                                    let _e1308 = light_2;
                                    let _e1310 = total;
                                    total = (_e1310 + (_e1307 * _e1308));
                                } else {
                                    let _e1312 = light_2;
                                    let _e1313 = whole;
                                    whole = (_e1313 + _e1312);
                                    let _e1315 = light_2;
                                    let _e1316 = i_7;
                                    param_213 = _e1316;
                                    let _e1318 = settings_1[1u];
                                    param_214 = _e1318;
                                    let _e1320 = intensity_1[3u];
                                    param_215 = _e1320;
                                    let _e1321 = source_1;
                                    param_216 = _e1321.xyz;
                                    let _e1323 = p_19;
                                    param_217 = _e1323;
                                    let _e1324 = lampVisibility_u0028_i1_u003b_f1_u003b_f1_u003b_vf3_u003b_vf3_u003b((&param_213), (&param_214), (&param_215), (&param_216), (&param_217));
                                    let _e1326 = lit_3;
                                    lit_3 = (_e1326 + (_e1315 * _e1324));
                                }
                            }
                            continue;
                        } else {
                            break;
                        }
                        continuing {
                            let _e1328 = n_4;
                            n_4 = (_e1328 + 1i);
                        }
                    }
                    let _e1330 = whole;
                    if (_e1330 > 0f) {
                        let _e1332 = lit_3;
                        let _e1333 = whole;
                        let _e1335 = total;
                        total = (_e1335 * (_e1332 / _e1333));
                    }
                    let _e1337 = intensity_1;
                    let _e1340 = settings_1[2u];
                    let _e1342 = total;
                    let _e1345 = b_8;
                    let _e1346 = a_13;
                    let _e1349 = sum_2;
                    sum_2 = (_e1349 + ((((_e1337.xyz * _e1340) * _e1342) * 0.5f) * (_e1345 - _e1346)));
                    continue;
                } else {
                    break;
                }
                continuing {
                    let _e1351 = m;
                    m = (_e1351 + 1i);
                }
            }
            continue;
        } else {
            break;
        }
        continuing {
            let _e1353 = slice_1;
            slice_1 = (_e1353 + 1i);
        }
    }
    let _e1358 = unnamed_1.fogData[4i][1u];
    let _e1361 = unnamed_1.fogData[2i];
    let _e1364 = sum_2;
    return ((_e1361.xyz * _e1358) * _e1364);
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

    let _e320 = unnamed.rainMap[2i][2u];
    let _e324 = unnamed.rainMap[2i][3u];
    if ((_e320 + _e324) > 0.5f) {
        let _e327 = (*limit_4);
        return vec2<f32>(0f, _e327);
    }
    let _e332 = unnamed.weatherData[1i][3u];
    count_5 = i32(_e332);
    let _e336 = unnamed.weatherData[2i];
    let _e341 = unnamed.weatherData[3i][3u];
    slant_1 = (_e336.xy / vec2(max(_e341, 0.001f)));
    let _e345 = (*limit_4);
    span_4 = vec2<f32>(_e345, 0f);
    i_8 = 0i;
    loop {
        let _e347 = i_8;
        if (_e347 < 8i) {
            let _e349 = i_8;
            let _e350 = count_5;
            if (_e349 >= _e350) {
                break;
            }
            let _e352 = i_8;
            let _e357 = unnamed.weatherData[(4i + (2i * _e352))];
            lo_2 = _e357.xyz;
            let _e359 = i_8;
            let _e364 = unnamed.weatherData[(5i + (2i * _e359))];
            hi_2 = _e364.xyz;
            let _e367 = lo_2[1u];
            let _e369 = (*eye_7)[1u];
            h_4 = (_e367 - _e369);
            let _e371 = h_4;
            edge_3 = (0.081f + (0.03f * _e371));
            let _e375 = (*ray_15)[1u];
            wider = (-0.03f * _e375);
            let _e377 = (*eye_7);
            let _e379 = slant_1;
            let _e380 = h_4;
            q_10 = (_e377.xz - (_e379 * _e380));
            let _e383 = (*ray_15);
            let _e385 = slant_1;
            let _e387 = (*ray_15)[1u];
            turn_2 = (_e383.xz + (_e385 * _e387));
            let _e390 = q_10;
            let _e391 = lo_2;
            let _e393 = (_e390 - _e391.xz);
            let _e394 = hi_2;
            let _e396 = q_10;
            let _e397 = (_e394.xz - _e396);
            let _e403 = edge_3;
            at_11 = (vec4<f32>(_e393.x, _e393.y, _e397.x, _e397.y) + vec4(_e403));
            let _e406 = turn_2;
            let _e407 = turn_2;
            let _e408 = -(_e407);
            let _e414 = wider;
            by = (vec4<f32>(_e406.x, _e406.y, _e408.x, _e408.y) + vec4(_e414));
            let _e417 = (*limit_4);
            part_3 = vec2<f32>(0f, _e417);
            let _e420 = (*ray_15)[1u];
            if (abs(_e420) > 0.000001f) {
                let _e424 = (*ray_15)[1u];
                if (_e424 > 0f) {
                    let _e426 = (*limit_4);
                    let _e427 = h_4;
                    let _e429 = (*ray_15)[1u];
                    local_55 = vec2<f32>(0f, min(_e426, (_e427 / _e429)));
                } else {
                    let _e433 = h_4;
                    let _e435 = (*ray_15)[1u];
                    let _e438 = (*limit_4);
                    local_55 = vec2<f32>(max(0f, (_e433 / _e435)), _e438);
                }
                let _e440 = local_55;
                part_3 = _e440;
            } else {
                let _e441 = h_4;
                if (_e441 < 0f) {
                    continue;
                }
            }
            k_5 = 0i;
            loop {
                let _e443 = k_5;
                if (_e443 < 4i) {
                    let _e445 = k_5;
                    let _e447 = by[_e445];
                    if (abs(_e447) > 0.000001f) {
                        let _e450 = k_5;
                        let _e452 = by[_e450];
                        if (_e452 > 0f) {
                            let _e455 = part_3[0u];
                            let _e456 = k_5;
                            let _e458 = at_11[_e456];
                            let _e460 = k_5;
                            let _e462 = by[_e460];
                            let _e466 = part_3[1u];
                            local_56 = vec2<f32>(max(_e455, (-(_e458) / _e462)), _e466);
                        } else {
                            let _e469 = part_3[0u];
                            let _e471 = part_3[1u];
                            let _e472 = k_5;
                            let _e474 = at_11[_e472];
                            let _e476 = k_5;
                            let _e478 = by[_e476];
                            local_56 = vec2<f32>(_e469, min(_e471, (-(_e474) / _e478)));
                        }
                        let _e482 = local_56;
                        part_3 = _e482;
                    } else {
                        let _e483 = k_5;
                        let _e485 = at_11[_e483];
                        if (_e485 < 0f) {
                            part_3[1u] = 0f;
                        }
                    }
                    continue;
                } else {
                    break;
                }
                continuing {
                    let _e488 = k_5;
                    k_5 = (_e488 + 1i);
                }
            }
            let _e491 = part_3[1u];
            let _e493 = part_3[0u];
            if (_e491 > _e493) {
                let _e496 = span_4[0u];
                let _e498 = part_3[0u];
                let _e501 = span_4[1u];
                let _e503 = part_3[1u];
                span_4 = vec2<f32>(min(_e496, _e498), max(_e501, _e503));
            }
            continue;
        } else {
            break;
        }
        continuing {
            let _e506 = i_8;
            i_8 = (_e506 + 1i);
        }
    }
    let _e508 = span_4;
    return _e508;
}

fn march_u0028_vf3_u003b_vf3_u003b_vf3_u003b_f1_u003b_i1_u003b_f1_u003b_vi2_u003b_vf3_u003b_f1_u003b(eye_8: ptr<function, vec3<f32>>, ray_16: ptr<function, vec3<f32>>, l_4: ptr<function, vec3<f32>>, limit_5: ptr<function, f32>, steps_1: ptr<function, i32>, offset_3: ptr<function, f32>, tile_4: ptr<function, vec2<i32>>, scattered_1: ptr<function, vec3<f32>>, transmittance: ptr<function, f32>) {
    var time_3: f32;
    var g_6: f32;
    var volumes_1: i32;
    var clouds_2: bool;
    var sunPhase: f32;
    var local_57: f32;
    var param_218: f32;
    var param_219: f32;
    var sunlit: bool;
    var rainHaze_1: f32;
    var snowHaze_1: f32;
    var lamps: bool;
    var halos: bool;
    var cover_4: vec2<f32>;
    var local_58: vec2<f32>;
    var param_220: vec3<f32>;
    var param_221: vec3<f32>;
    var param_222: f32;
    var haze: f32;
    var param_223: vec3<f32>;
    var param_224: vec3<f32>;
    var param_225: f32;
    var param_226: vec3<f32>;
    var param_227: vec3<f32>;
    var param_228: f32;
    var param_229: f32;
    var param_230: vec2<i32>;
    var param_231: f32;
    var param_232: f32;
    var param_233: vec2<f32>;
    var param_234: vec4<f32>;
    var param_235: vec4<f32>;
    var span_5: vec2<f32>;
    var param_236: vec3<f32>;
    var param_237: vec3<f32>;
    var param_238: f32;
    var param_239: i32;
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
    var param_240: vec3<f32>;
    var param_241: i32;
    var local_63: f32;
    var param_242: vec3<f32>;
    var param_243: i32;
    var param_244: vec3<f32>;
    var extinction: f32;
    var smoke: vec3<f32>;
    var v_5: i32;
    var density_4: f32;
    var param_245: i32;
    var param_246: vec3<f32>;
    var param_247: f32;
    var material: vec4<f32>;
    var sun_2: f32;
    var local_64: f32;
    var param_248: vec3<f32>;
    var param_249: vec3<f32>;
    var param_250: vec3<f32>;
    var param_251: vec3<f32>;
    var param_252: vec4<f32>;
    var param_253: vec4<f32>;
    var light_3: vec3<f32>;
    var source_2: vec3<f32>;
    var param_254: vec3<f32>;
    var param_255: f32;
    var param_256: vec2<i32>;
    var param_257: vec3<f32>;
    var param_258: f32;
    var fade: f32;
    var passed: vec4<f32>;
    var param_259: vec3<f32>;
    var param_260: vec3<f32>;
    var param_261: f32;
    var param_262: f32;
    var param_263: vec2<i32>;
    var param_264: f32;
    var param_265: f32;
    var param_266: vec2<f32>;
    var param_267: vec4<f32>;
    var param_268: vec4<f32>;
    var phi_5861_: bool;
    var phi_5893_: bool;
    var phi_5911_: bool;
    var phi_5926_: bool;
    var phi_5956_: bool;
    var phi_5964_: bool;
    var phi_6219_: bool;
    var phi_6384_: bool;

    let _e410 = unnamed_1.fogData[0i][3u];
    time_3 = _e410;
    let _e414 = unnamed_1.fogData[3i][2u];
    g_6 = _e414;
    let _e418 = unnamed_1.fogData[5i][3u];
    volumes_1 = i32(_e418);
    let _e423 = unnamed_1.fogData[6i][1u];
    let _e424 = (_e423 > 0f);
    phi_5861_ = _e424;
    if _e424 {
        let _e428 = unnamed_1.fogData[7i][3u];
        phi_5861_ = (_e428 > 0f);
    }
    let _e431 = phi_5861_;
    clouds_2 = _e431;
    let _e432 = (*l_4);
    let _e433 = (*l_4);
    if (dot(_e432, _e433) > 0f) {
        let _e439 = unnamed_1.fogData[4i][0u];
        local_57 = _e439;
    } else {
        local_57 = 0f;
    }
    let _e440 = local_57;
    let _e442 = (*ray_16);
    let _e443 = (*l_4);
    let _e445 = g_6;
    param_218 = _e445;
    param_219 = dot(_e442, _e443);
    let _e446 = phase_u0028_f1_u003b_f1_u003b((&param_218), (&param_219));
    sunPhase = ((3.1415927f * _e440) * _e446);
    let _e448 = sunPhase;
    let _e449 = (_e448 > 0f);
    phi_5893_ = _e449;
    if _e449 {
        let _e452 = unnamed_1.fogData[48i];
        phi_5893_ = any((_e452.xyz > vec3<f32>(0f, 0f, 0f)));
    }
    let _e457 = phi_5893_;
    sunlit = _e457;
    let _e461 = unnamed.weatherData[0i][3u];
    rainHaze_1 = (0.012f * _e461);
    let _e466 = unnamed.weatherData[2i][2u];
    snowHaze_1 = (0.03f * _e466);
    let _e471 = unnamed_1.fogData[4i][1u];
    let _e472 = (_e471 > 0f);
    phi_5911_ = _e472;
    if _e472 {
        let _e476 = unnamed.localLights[0i][0u];
        phi_5911_ = (_e476 > 0.5f);
    }
    let _e479 = phi_5911_;
    lamps = _e479;
    let _e480 = lamps;
    phi_5926_ = _e480;
    if _e480 {
        let _e484 = unnamed_1.fogData[2i][3u];
        let _e485 = rainHaze_1;
        let _e487 = snowHaze_1;
        let _e492 = unnamed_1.fogData[54i][2u];
        phi_5926_ = ((((_e484 + _e485) + _e487) + _e492) > 0f);
    }
    let _e496 = phi_5926_;
    halos = _e496;
    let _e497 = rainHaze_1;
    let _e498 = snowHaze_1;
    if ((_e497 + _e498) > 0f) {
        let _e501 = (*eye_8);
        param_220 = _e501;
        let _e502 = (*ray_16);
        param_221 = _e502;
        let _e503 = (*limit_5);
        param_222 = _e503;
        let _e504 = coverSpan_u0028_vf3_u003b_vf3_u003b_f1_u003b((&param_220), (&param_221), (&param_222));
        local_58 = _e504;
    } else {
        let _e505 = (*limit_5);
        local_58 = vec2<f32>(_e505, 0f);
    }
    let _e507 = local_58;
    cover_4 = _e507;
    let _e508 = sunlit;
    let _e510 = volumes_1;
    let _e512 = (!(_e508) && (_e510 == 0i));
    phi_5956_ = _e512;
    if _e512 {
        let _e516 = unnamed_1.fogData[54i][2u];
        phi_5956_ = (_e516 <= 0f);
    }
    let _e519 = phi_5956_;
    phi_5964_ = _e519;
    if _e519 {
        let _e521 = cover_4[1u];
        let _e523 = cover_4[0u];
        phi_5964_ = (_e521 <= _e523);
    }
    let _e526 = phi_5964_;
    if _e526 {
        let _e527 = rainHaze_1;
        let _e528 = snowHaze_1;
        haze = (_e527 + _e528);
        let _e530 = (*eye_8);
        param_223 = _e530;
        let _e531 = (*ray_16);
        param_224 = _e531;
        let _e532 = (*limit_5);
        param_225 = _e532;
        let _e533 = fogDepth_u0028_vf3_u003b_vf3_u003b_f1_u003b((&param_223), (&param_224), (&param_225));
        let _e535 = haze;
        let _e536 = (*limit_5);
        (*transmittance) = exp((-(_e533) - (_e535 * _e536)));
        let _e542 = unnamed_1.fogData[2i];
        let _e546 = unnamed_1.fogData[5i];
        let _e549 = (*transmittance);
        (*scattered_1) = ((_e542.xyz * _e546.xyz) * (1f - _e549));
        let _e552 = halos;
        if _e552 {
            let _e553 = haze;
            let _e554 = (*limit_5);
            let _e557 = haze;
            let _e558 = (*limit_5);
            let _e561 = (*eye_8);
            param_226 = _e561;
            let _e562 = (*ray_16);
            param_227 = _e562;
            let _e563 = (*limit_5);
            param_228 = _e563;
            let _e564 = (*offset_3);
            param_229 = _e564;
            let _e565 = (*tile_4);
            param_230 = _e565;
            let _e566 = rainHaze_1;
            param_231 = _e566;
            let _e567 = snowHaze_1;
            param_232 = _e567;
            let _e568 = cover_4;
            param_233 = _e568;
            param_234 = (vec4<f32>(0.125f, 0.25f, 0.375f, 0.5f) * (_e553 * _e554));
            param_235 = (vec4<f32>(0.625f, 0.75f, 0.875f, 1f) * (_e557 * _e558));
            let _e569 = lampGlow_u0028_vf3_u003b_vf3_u003b_f1_u003b_f1_u003b_vi2_u003b_f1_u003b_f1_u003b_vf2_u003b_vf4_u003b_vf4_u003b((&param_226), (&param_227), (&param_228), (&param_229), (&param_230), (&param_231), (&param_232), (&param_233), (&param_234), (&param_235));
            let _e570 = (*scattered_1);
            (*scattered_1) = (_e570 + _e569);
        }
        return;
    }
    let _e572 = (*eye_8);
    param_236 = _e572;
    let _e573 = (*ray_16);
    param_237 = _e573;
    let _e574 = (*limit_5);
    param_238 = _e574;
    let _e575 = volumes_1;
    param_239 = _e575;
    let _e576 = boxSpan_u0028_vf3_u003b_vf3_u003b_f1_u003b_i1_u003b((&param_236), (&param_237), (&param_238), (&param_239));
    span_5 = _e576;
    let _e577 = (*limit_5);
    let _e578 = (*steps_1);
    even_1 = (_e577 / f32(_e578));
    let _e582 = span_5[1u];
    let _e584 = span_5[0u];
    crossed = max((_e582 - _e584), 0f);
    let _e587 = crossed;
    let _e588 = (*limit_5);
    let _e592 = crossed;
    let _e594 = crossed;
    let _e595 = even_1;
    extra = (((0.5f * (1f - (_e587 / _e588))) * _e592) / (_e594 + _e595));
    let _e598 = extra;
    let _e600 = (*limit_5);
    sparse = ((1f - _e598) / _e600);
    let _e602 = crossed;
    if (_e602 > 0f) {
        let _e604 = sparse;
        let _e605 = extra;
        let _e606 = crossed;
        local_59 = (_e604 + (_e605 / _e606));
    } else {
        let _e609 = sparse;
        local_59 = _e609;
    }
    let _e610 = local_59;
    dense = _e610;
    let _e611 = crossed;
    if (_e611 > 0f) {
        let _e614 = span_5[0u];
        let _e615 = sparse;
        local_60 = (_e614 * _e615);
    } else {
        local_60 = 2f;
    }
    let _e617 = local_60;
    enter_1 = _e617;
    let _e618 = enter_1;
    let _e619 = crossed;
    let _e620 = dense;
    leave = (_e618 + (_e619 * _e620));
    (*scattered_1) = vec3<f32>(0f, 0f, 0f);
    (*transmittance) = 1f;
    early_1 = vec4<f32>(0f, 0f, 0f, 0f);
    late_1 = vec4<f32>(0f, 0f, 0f, 0f);
    thicker_1 = 0f;
    k_6 = 0i;
    loop {
        let _e623 = k_6;
        if (_e623 < 256i) {
            let _e625 = k_6;
            let _e626 = (*steps_1);
            if (_e625 >= _e626) {
                break;
            }
            let _e628 = k_6;
            let _e630 = (*offset_3);
            let _e632 = (*steps_1);
            share_3 = ((f32(_e628) + _e630) / f32(_e632));
            let _e635 = share_3;
            let _e636 = sparse;
            t_7 = (_e635 / _e636);
            let _e638 = even_1;
            dt_1 = _e638;
            let _e639 = extra;
            if (_e639 > 0f) {
                let _e641 = share_3;
                let _e642 = enter_1;
                let _e644 = share_3;
                let _e645 = leave;
                within = ((_e641 >= _e642) && (_e644 < _e645));
                let _e648 = share_3;
                let _e649 = enter_1;
                if (_e648 >= _e649) {
                    let _e651 = within;
                    if _e651 {
                        let _e653 = span_5[0u];
                        let _e654 = share_3;
                        let _e655 = enter_1;
                        let _e657 = dense;
                        local_61 = (_e653 + ((_e654 - _e655) / _e657));
                    } else {
                        let _e661 = span_5[1u];
                        let _e662 = share_3;
                        let _e663 = leave;
                        let _e665 = sparse;
                        local_61 = (_e661 + ((_e662 - _e663) / _e665));
                    }
                    let _e668 = local_61;
                    t_7 = _e668;
                }
                let _e669 = (*steps_1);
                let _e671 = within;
                let _e672 = dense;
                let _e673 = sparse;
                dt_1 = (1f / (f32(_e669) * select(_e673, _e672, _e671)));
            }
            let _e677 = (*eye_8);
            let _e678 = (*ray_16);
            let _e679 = t_7;
            p_20 = (_e677 + (_e678 * _e679));
            let _e685 = unnamed_1.fogData[2i][3u];
            let _e689 = unnamed_1.fogData[3i][1u];
            let _e692 = p_20[1u];
            let _e696 = unnamed_1.fogData[3i][0u];
            fog_1 = (_e685 * exp((-(_e689) * max((_e692 - _e696), 0f))));
            let _e702 = fog_1;
            base = _e702;
            let _e703 = t_7;
            let _e705 = cover_4[0u];
            let _e706 = (_e703 < _e705);
            phi_6219_ = _e706;
            if !(_e706) {
                let _e708 = t_7;
                let _e710 = cover_4[1u];
                phi_6219_ = (_e708 > _e710);
            }
            let _e713 = phi_6219_;
            open_1 = _e713;
            let _e714 = rainHaze_1;
            if (_e714 > 0f) {
                let _e716 = open_1;
                if _e716 {
                    let _e717 = rainHaze_1;
                    local_62 = _e717;
                } else {
                    let _e718 = rainHaze_1;
                    let _e719 = p_20;
                    param_240 = _e719;
                    param_241 = 0i;
                    let _e720 = airCover_u0028_vf3_u003b_i1_u003b((&param_240), (&param_241));
                    local_62 = (_e718 * (1f - _e720));
                }
                let _e723 = local_62;
                let _e724 = fog_1;
                fog_1 = (_e724 + _e723);
            }
            let _e726 = snowHaze_1;
            if (_e726 > 0f) {
                let _e728 = open_1;
                if _e728 {
                    let _e729 = snowHaze_1;
                    local_63 = _e729;
                } else {
                    let _e730 = snowHaze_1;
                    let _e731 = p_20;
                    param_242 = _e731;
                    param_243 = 1i;
                    let _e732 = airCover_u0028_vf3_u003b_i1_u003b((&param_242), (&param_243));
                    local_63 = (_e730 * (1f - _e732));
                }
                let _e735 = local_63;
                let _e736 = fog_1;
                fog_1 = (_e736 + _e735);
            }
            let _e738 = p_20;
            param_244 = _e738;
            let _e739 = mistDensity_u0028_vf3_u003b((&param_244));
            let _e740 = fog_1;
            fog_1 = (_e740 + _e739);
            let _e742 = fog_1;
            extinction = _e742;
            smoke = vec3<f32>(0f, 0f, 0f);
            v_5 = 0i;
            loop {
                let _e743 = v_5;
                if (_e743 < 8i) {
                    let _e745 = v_5;
                    let _e746 = volumes_1;
                    if (_e745 >= _e746) {
                        break;
                    }
                    let _e748 = v_5;
                    param_245 = _e748;
                    let _e749 = p_20;
                    param_246 = _e749;
                    let _e750 = time_3;
                    param_247 = _e750;
                    let _e751 = volumeDensity_u0028_i1_u003b_vf3_u003b_f1_u003b((&param_245), (&param_246), (&param_247));
                    density_4 = _e751;
                    let _e752 = density_4;
                    if (_e752 <= 0f) {
                        continue;
                    }
                    let _e754 = v_5;
                    let _e760 = unnamed_1.fogData[((8i + (5i * _e754)) + 1i)];
                    material = _e760;
                    let _e761 = density_4;
                    let _e762 = extinction;
                    extinction = (_e762 + _e761);
                    let _e764 = material;
                    let _e766 = density_4;
                    let _e768 = smoke;
                    smoke = (_e768 + (_e764.xyz * _e766));
                    continue;
                } else {
                    break;
                }
                continuing {
                    let _e770 = v_5;
                    v_5 = (_e770 + 1i);
                }
            }
            let _e772 = extinction;
            if (_e772 <= 0.0000001f) {
                continue;
            }
            let _e774 = sunlit;
            if _e774 {
                let _e775 = p_20;
                param_248 = _e775;
                let _e776 = sunShadow_u0028_vf3_u003b((&param_248));
                local_64 = _e776;
            } else {
                local_64 = 0f;
            }
            let _e777 = local_64;
            sun_2 = _e777;
            let _e778 = sun_2;
            if (_e778 > 0f) {
                let _e780 = p_20;
                param_249 = _e780;
                let _e781 = smokeSun_u0028_vf3_u003b((&param_249));
                let _e782 = sun_2;
                sun_2 = (_e782 * _e781);
            }
            let _e784 = clouds_2;
            let _e785 = sun_2;
            if (_e784 && (_e785 > 0f)) {
                let _e788 = p_20;
                param_250 = _e788;
                let _e789 = (*l_4);
                param_251 = _e789;
                let _e791 = unnamed.cloudLayer;
                param_252 = _e791;
                let _e793 = unnamed.cloudMap;
                param_253 = _e793;
                let _e794 = cloudShadow_u0028_vf3_u003b_vf3_u003b_vf4_u003b_vf4_u003b((&param_250), (&param_251), (&param_252), (&param_253));
                let _e795 = sun_2;
                sun_2 = (_e795 * _e794);
            }
            let _e797 = sunPhase;
            let _e798 = sun_2;
            let _e802 = unnamed_1.fogData[48i];
            let _e807 = unnamed_1.fogData[5i];
            light_3 = ((_e802.xyz * (_e797 * _e798)) + _e807.xyz);
            let _e812 = unnamed_1.fogData[2i];
            let _e814 = fog_1;
            let _e816 = smoke;
            let _e818 = light_3;
            source_2 = (((_e812.xyz * _e814) + _e816) * _e818);
            let _e820 = lamps;
            phi_6384_ = _e820;
            if _e820 {
                let _e821 = smoke;
                phi_6384_ = any((_e821 > vec3<f32>(0f, 0f, 0f)));
            }
            let _e825 = phi_6384_;
            if _e825 {
                let _e826 = smoke;
                let _e830 = unnamed_1.fogData[4i][1u];
                let _e832 = p_20;
                param_254 = _e832;
                let _e833 = t_7;
                param_255 = _e833;
                let _e834 = (*tile_4);
                param_256 = _e834;
                let _e835 = (*ray_16);
                param_257 = _e835;
                let _e836 = g_6;
                param_258 = _e836;
                let _e837 = localScatter_u0028_vf3_u003b_f1_u003b_vi2_u003b_vf3_u003b_f1_u003b((&param_254), (&param_255), (&param_256), (&param_257), (&param_258));
                let _e839 = source_2;
                source_2 = (_e839 + ((_e826 * _e830) * _e837));
            }
            let _e841 = extinction;
            let _e843 = dt_1;
            fade = exp((-(_e841) * _e843));
            let _e846 = (*transmittance);
            let _e847 = source_2;
            let _e849 = fade;
            let _e852 = extinction;
            let _e855 = (*scattered_1);
            (*scattered_1) = (_e855 + (((_e847 * _e846) * (1f - _e849)) / vec3(_e852)));
            let _e857 = fade;
            let _e858 = (*transmittance);
            (*transmittance) = (_e858 * _e857);
            let _e860 = extinction;
            let _e861 = base;
            let _e863 = dt_1;
            let _e865 = thicker_1;
            thicker_1 = (_e865 + ((_e860 - _e861) * _e863));
            let _e867 = t_7;
            let _e868 = dt_1;
            passed = vec4((_e867 + (0.5f * _e868)));
            let _e872 = early_1;
            let _e873 = thicker_1;
            let _e875 = (*limit_5);
            let _e877 = passed;
            early_1 = select(_e872, vec4(_e873), ((vec4<f32>(0.125f, 0.25f, 0.375f, 0.5f) * _e875) >= _e877));
            let _e880 = late_1;
            let _e881 = thicker_1;
            let _e883 = (*limit_5);
            let _e885 = passed;
            late_1 = select(_e880, vec4(_e881), ((vec4<f32>(0.625f, 0.75f, 0.875f, 2f) * _e883) >= _e885));
            continue;
        } else {
            break;
        }
        continuing {
            let _e888 = k_6;
            k_6 = (_e888 + 1i);
        }
    }
    let _e890 = halos;
    if _e890 {
        let _e891 = (*eye_8);
        param_259 = _e891;
        let _e892 = (*ray_16);
        param_260 = _e892;
        let _e893 = (*limit_5);
        param_261 = _e893;
        let _e894 = (*offset_3);
        param_262 = _e894;
        let _e895 = (*tile_4);
        param_263 = _e895;
        let _e896 = rainHaze_1;
        param_264 = _e896;
        let _e897 = snowHaze_1;
        param_265 = _e897;
        let _e898 = cover_4;
        param_266 = _e898;
        let _e899 = early_1;
        param_267 = _e899;
        let _e900 = late_1;
        param_268 = _e900;
        let _e901 = lampGlow_u0028_vf3_u003b_vf3_u003b_f1_u003b_f1_u003b_vi2_u003b_f1_u003b_f1_u003b_vf2_u003b_vf4_u003b_vf4_u003b((&param_259), (&param_260), (&param_261), (&param_262), (&param_263), (&param_264), (&param_265), (&param_266), (&param_267), (&param_268));
        let _e902 = (*scattered_1);
        (*scattered_1) = (_e902 + _e901);
    }
    return;
}

fn sameBoxes_u0028_vf3_u003b_vf3_u003b_f1_u003b_vf4_u003b(eye_9: ptr<function, vec3<f32>>, ray_17: ptr<function, vec3<f32>>, limit_6: ptr<function, f32>, other_1: ptr<function, vec4<f32>>) -> bool {
    var volumes_2: i32;
    var v_6: i32;
    var a_14: vec2<f32>;
    var param_269: i32;
    var param_270: vec3<f32>;
    var param_271: vec3<f32>;
    var param_272: f32;
    var b_9: vec2<f32>;
    var param_273: i32;
    var param_274: vec3<f32>;
    var param_275: vec3<f32>;
    var param_276: f32;
    var phi_6627_: bool;
    var phi_6644_: bool;

    let _e316 = unnamed_1.fogData[5i][3u];
    volumes_2 = i32(_e316);
    v_6 = 0i;
    loop {
        let _e318 = v_6;
        if (_e318 < 8i) {
            let _e320 = v_6;
            let _e321 = volumes_2;
            if (_e320 >= _e321) {
                break;
            }
            let _e323 = v_6;
            let _e330 = unnamed_1.fogData[((8i + (5i * _e323)) + 4i)][0u];
            if (_e330 <= 0f) {
                continue;
            }
            let _e332 = v_6;
            param_269 = _e332;
            let _e333 = (*eye_9);
            param_270 = _e333;
            let _e334 = (*ray_17);
            param_271 = _e334;
            let _e335 = (*limit_6);
            param_272 = _e335;
            let _e336 = boxPart_u0028_i1_u003b_vf3_u003b_vf3_u003b_f1_u003b((&param_269), (&param_270), (&param_271), (&param_272));
            a_14 = _e336;
            let _e337 = v_6;
            param_273 = _e337;
            let _e338 = (*eye_9);
            param_274 = _e338;
            let _e339 = (*other_1);
            param_275 = _e339.xyz;
            let _e342 = (*other_1)[3u];
            param_276 = _e342;
            let _e343 = boxPart_u0028_i1_u003b_vf3_u003b_vf3_u003b_f1_u003b((&param_273), (&param_274), (&param_275), (&param_276));
            b_9 = _e343;
            let _e345 = a_14[1u];
            let _e347 = a_14[0u];
            let _e348 = (_e345 <= _e347);
            phi_6627_ = _e348;
            if _e348 {
                let _e350 = b_9[1u];
                let _e352 = b_9[0u];
                phi_6627_ = (_e350 <= _e352);
            }
            let _e355 = phi_6627_;
            if _e355 {
                continue;
            }
            let _e357 = a_14[1u];
            let _e359 = a_14[0u];
            let _e360 = (_e357 <= _e359);
            phi_6644_ = _e360;
            if !(_e360) {
                let _e363 = b_9[1u];
                let _e365 = b_9[0u];
                phi_6644_ = (_e363 <= _e365);
            }
            let _e368 = phi_6644_;
            if _e368 {
                return false;
            }
            let _e370 = a_14[0u];
            let _e372 = b_9[0u];
            let _e376 = a_14[1u];
            let _e378 = b_9[1u];
            let _e382 = v_6;
            let _e389 = unnamed_1.fogData[((8i + (5i * _e382)) + 1i)][3u];
            if ((max(abs((_e370 - _e372)), abs((_e376 - _e378))) * _e389) > 0.05f) {
                return false;
            }
            continue;
        } else {
            break;
        }
        continuing {
            let _e392 = v_6;
            v_6 = (_e392 + 1i);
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
    var param_277: vec2<f32>;
    var volumes_3: i32;
    var v_7: i32;
    var part_4: vec2<f32>;
    var param_278: i32;
    var param_279: vec3<f32>;
    var param_280: vec3<f32>;
    var param_281: f32;
    var sphere_1: vec4<f32>;
    var local_65: vec3<f32>;
    var middle_2: f32;
    var r2_3: f32;
    var inside_5: f32;
    var reach_2: f32;
    var depth_4: f32;
    var phi_6764_: bool;
    var phi_6886_: bool;

    let _e322 = (*eye_10)[1u];
    let _e324 = (*ray_18)[1u];
    let _e325 = (*near_2);
    let _e329 = (*eye_10)[1u];
    let _e331 = (*ray_18)[1u];
    let _e332 = (*far_2);
    low_3 = min((_e322 + (_e324 * _e325)), (_e329 + (_e331 * _e332)));
    let _e339 = unnamed_1.fogData[2i][3u];
    let _e343 = unnamed_1.fogData[3i][1u];
    let _e345 = low_3;
    let _e349 = unnamed_1.fogData[3i][0u];
    let _e358 = unnamed.weatherData[0i][3u];
    let _e364 = unnamed.weatherData[2i][2u];
    sum_3 = (((_e339 * exp((-(_e343) * max((_e345 - _e349), 0f)))) + (0.012f * _e358)) + (0.03f * _e364));
    let _e370 = unnamed_1.fogData[54i][2u];
    if (_e370 > 0f) {
        k_7 = 0i;
        loop {
            let _e372 = k_7;
            if (_e372 < 3i) {
                let _e374 = (*eye_10);
                let _e375 = (*ray_18);
                let _e376 = (*near_2);
                let _e377 = (*far_2);
                let _e378 = k_7;
                p_21 = (_e374 + (_e375 * mix(_e376, _e377, (0.5f * f32(_e378)))));
                let _e384 = p_21;
                param_277 = _e384.xz;
                let _e386 = mistAt_u0028_vf2_u003b((&param_277));
                here_2 = _e386;
                let _e388 = here_2[1u];
                let _e389 = (_e388 > 0f);
                phi_6764_ = _e389;
                if _e389 {
                    let _e391 = p_21[1u];
                    let _e393 = here_2[0u];
                    let _e397 = unnamed_1.fogData[54i][0u];
                    let _e402 = unnamed_1.fogData[54i][3u];
                    let _e406 = unnamed_1.fogData[54i][1u];
                    phi_6764_ = (_e391 < ((_e393 + _e397) + (_e402 * _e406)));
                }
                let _e411 = phi_6764_;
                if _e411 {
                    let _e415 = unnamed_1.fogData[54i][2u];
                    let _e416 = sum_3;
                    sum_3 = (_e416 + _e415);
                    break;
                }
                continue;
            } else {
                break;
            }
            continuing {
                let _e418 = k_7;
                k_7 = (_e418 + 1i);
            }
        }
    }
    let _e423 = unnamed_1.fogData[5i][3u];
    volumes_3 = i32(_e423);
    v_7 = 0i;
    loop {
        let _e425 = v_7;
        if (_e425 < 8i) {
            let _e427 = v_7;
            let _e428 = volumes_3;
            if (_e427 >= _e428) {
                break;
            }
            let _e430 = v_7;
            let _e437 = unnamed_1.fogData[((8i + (5i * _e430)) + 4i)][0u];
            if (_e437 > 0f) {
                let _e439 = v_7;
                param_278 = _e439;
                let _e440 = (*eye_10);
                param_279 = _e440;
                let _e441 = (*ray_18);
                param_280 = _e441;
                let _e442 = (*far_2);
                param_281 = _e442;
                let _e443 = boxPart_u0028_i1_u003b_vf3_u003b_vf3_u003b_f1_u003b((&param_278), (&param_279), (&param_280), (&param_281));
                part_4 = _e443;
                let _e445 = part_4[1u];
                let _e447 = part_4[0u];
                let _e448 = (*near_2);
                if (_e445 > max(_e447, _e448)) {
                    let _e451 = v_7;
                    let _e458 = unnamed_1.fogData[((8i + (5i * _e451)) + 1i)][3u];
                    let _e460 = sum_3;
                    sum_3 = (_e460 + (1.7f * _e458));
                }
                continue;
            }
            let _e462 = v_7;
            let _e468 = unnamed_1.fogData[((8i + (5i * _e462)) + 0i)];
            sphere_1 = _e468;
            let _e469 = sphere_1;
            let _e471 = (*eye_10);
            local_65 = (_e469.xyz - _e471);
            let _e473 = local_65;
            let _e474 = (*ray_18);
            middle_2 = dot(_e473, _e474);
            let _e477 = sphere_1[3u];
            let _e479 = sphere_1[3u];
            r2_3 = (_e477 * _e479);
            let _e481 = r2_3;
            let _e482 = local_65;
            let _e483 = local_65;
            let _e485 = middle_2;
            let _e486 = middle_2;
            inside_5 = (_e481 - (dot(_e482, _e483) - (_e485 * _e486)));
            let _e490 = inside_5;
            if (_e490 <= 0f) {
                continue;
            }
            let _e492 = inside_5;
            reach_2 = sqrt(_e492);
            let _e494 = inside_5;
            let _e495 = r2_3;
            depth_4 = (_e494 / _e495);
            let _e497 = middle_2;
            let _e498 = reach_2;
            let _e500 = (*far_2);
            let _e501 = ((_e497 - _e498) < _e500);
            phi_6886_ = _e501;
            if _e501 {
                let _e502 = middle_2;
                let _e503 = reach_2;
                let _e505 = (*near_2);
                phi_6886_ = ((_e502 + _e503) > _e505);
            }
            let _e508 = phi_6886_;
            if _e508 {
                let _e509 = depth_4;
                let _e511 = depth_4;
                let _e513 = v_7;
                let _e520 = unnamed_1.fogData[((8i + (5i * _e513)) + 1i)][3u];
                let _e522 = sum_3;
                sum_3 = (_e522 + (((1.7f * _e509) * _e511) * _e520));
            }
            continue;
        } else {
            break;
        }
        continuing {
            let _e524 = v_7;
            v_7 = (_e524 + 1i);
        }
    }
    let _e526 = sum_3;
    return _e526;
}

fn ndcAt_u0028_vf2_u003b_vi2_u003b(position_1: ptr<function, vec2<f32>>, size_7: ptr<function, vec2<i32>>) -> vec2<f32> {
    var ndc: vec2<f32>;

    let _e300 = (*position_1);
    let _e301 = (*size_7);
    ndc = (((_e300 / vec2<f32>(_e301)) * 2f) - vec2(1f));
    let _e308 = ndc[1u];
    ndc[1u] = -(_e308);
    let _e311 = ndc;
    return _e311;
}

fn marchedRay_u0028_vi2_u003b_vi2_u003b(at_12: ptr<function, vec2<i32>>, size_8: ptr<function, vec2<i32>>) -> vec4<f32> {
    var texel_5: vec2<i32>;
    var hit: vec4<f32>;
    var param_282: vec2<f32>;
    var param_283: vec2<i32>;
    var path: vec3<f32>;
    var dist_1: f32;
    var local_66: vec4<f32>;

    let _e306 = (*at_12);
    texel_5 = (vec2(2i) * _e306);
    let _e311 = unnamed_1.fogMatrices[0i];
    let _e312 = texel_5;
    param_282 = (vec2<f32>(_e312) + vec2(1f));
    let _e316 = (*size_8);
    param_283 = _e316;
    let _e317 = ndcAt_u0028_vf2_u003b_vi2_u003b((&param_282), (&param_283));
    let _e318 = texel_5;
    let _e319 = textureLoad(sceneDepthTexture, _e318, 0i);
    hit = (_e311 * vec4<f32>(_e317.x, _e317.y, _e319.x, 1f));
    let _e325 = hit;
    let _e328 = hit[3u];
    let _e333 = unnamed_1.fogData[0i];
    path = ((_e325.xyz / vec3(_e328)) - _e333.xyz);
    let _e336 = path;
    dist_1 = length(_e336);
    let _e338 = dist_1;
    let _e340 = dist_1;
    if ((_e338 > 0.00001f) && (_e340 < 1000000000000000000000000000000f)) {
        let _e343 = path;
        let _e344 = dist_1;
        let _e346 = (_e343 / vec3(_e344));
        let _e347 = dist_1;
        let _e351 = unnamed_1.fogData[3i][3u];
        local_66 = vec4<f32>(_e346.x, _e346.y, _e346.z, min(_e347, _e351));
    } else {
        local_66 = vec4<f32>(0f, 0f, 0f, 0f);
    }
    let _e357 = local_66;
    return _e357;
}

fn spline_u0028_f1_u003b(f_8: ptr<function, f32>) -> vec4<f32> {
    var g_7: f32;
    var f2_: f32;
    var g2_: f32;

    let _e301 = (*f_8);
    g_7 = (1f - _e301);
    let _e303 = (*f_8);
    let _e304 = (*f_8);
    f2_ = (_e303 * _e304);
    let _e306 = g_7;
    let _e307 = g_7;
    g2_ = (_e306 * _e307);
    let _e309 = g2_;
    let _e310 = g_7;
    let _e312 = f2_;
    let _e314 = (*f_8);
    let _e318 = g2_;
    let _e320 = g_7;
    let _e324 = f2_;
    let _e325 = (*f_8);
    return (vec4<f32>((_e309 * _e310), (4f - ((3f * _e312) * (2f - _e314))), (4f - ((3f * _e318) * (2f - _e320))), (_e324 * _e325)) / vec4(6f));
}

fn blendWide_u0028_vi2_u003b_vi2_u003b_vf3_u003b_vf3_u003b_f1_u003b_vf4_u003b(texel_6: ptr<function, vec2<i32>>, size_9: ptr<function, vec2<i32>>, eye_11: ptr<function, vec3<f32>>, ray_19: ptr<function, vec3<f32>>, limit_7: ptr<function, f32>, fog_2: ptr<function, vec4<f32>>) -> bool {
    var last_2: vec2<i32>;
    var first_6: vec2<i32>;
    var f_9: vec2<f32>;
    var across_3: vec4<f32>;
    var param_284: f32;
    var down_1: vec4<f32>;
    var param_285: f32;
    var sum_4: vec4<f32>;
    var total_1: f32;
    var mean_1: f32;
    var near_3: f32;
    var far_3: f32;
    var endAt: f32;
    var param_286: vec2<i32>;
    var param_287: vec2<i32>;
    var ends: array<f32, 16>;
    var endAt_1: f32;
    var param_288: vec2<i32>;
    var param_289: vec2<i32>;
    var endAt_2: f32;
    var param_290: vec2<i32>;
    var param_291: vec2<i32>;
    var endAt_3: f32;
    var param_292: vec2<i32>;
    var param_293: vec2<i32>;
    var endAt_4: f32;
    var param_294: vec2<i32>;
    var param_295: vec2<i32>;
    var endAt_5: f32;
    var param_296: vec2<i32>;
    var param_297: vec2<i32>;
    var endAt_6: f32;
    var param_298: vec2<i32>;
    var param_299: vec2<i32>;
    var endAt_7: f32;
    var param_300: vec2<i32>;
    var param_301: vec2<i32>;
    var endAt_8: f32;
    var param_302: vec2<i32>;
    var param_303: vec2<i32>;
    var endAt_9: f32;
    var param_304: vec2<i32>;
    var param_305: vec2<i32>;
    var endAt_10: f32;
    var param_306: vec2<i32>;
    var param_307: vec2<i32>;
    var endAt_11: f32;
    var param_308: vec2<i32>;
    var param_309: vec2<i32>;
    var endAt_12: f32;
    var param_310: vec2<i32>;
    var param_311: vec2<i32>;
    var endAt_13: f32;
    var param_312: vec2<i32>;
    var param_313: vec2<i32>;
    var endAt_14: f32;
    var param_314: vec2<i32>;
    var param_315: vec2<i32>;
    var endAt_15: f32;
    var param_316: vec2<i32>;
    var param_317: vec2<i32>;
    var density_5: f32;
    var param_318: vec3<f32>;
    var param_319: vec3<f32>;
    var param_320: f32;
    var param_321: f32;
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
    var phi_7457_: bool;
    var phi_7492_: bool;
    var phi_7534_: bool;
    var phi_7576_: bool;
    var phi_7618_: bool;
    var phi_7660_: bool;
    var phi_7702_: bool;
    var phi_7744_: bool;
    var phi_7786_: bool;
    var phi_7828_: bool;
    var phi_7870_: bool;
    var phi_7912_: bool;
    var phi_7954_: bool;
    var phi_7996_: bool;
    var phi_8038_: bool;
    var phi_8080_: bool;
    var phi_8122_: bool;

    let _e402 = (*size_9);
    last_2 = ((_e402 - vec2(1i)) >> vec2<u32>(vec2(1i)));
    let _e408 = (*texel_6);
    first_6 = (((_e408 - vec2(1i)) >> vec2<u32>(vec2(1i))) - vec2(1i));
    let _e416 = (*texel_6);
    f_9 = (vec2(0.75f) - (vec2<f32>((_e416 & vec2(1i))) * 0.5f));
    let _e424 = f_9[0u];
    param_284 = _e424;
    let _e425 = spline_u0028_f1_u003b((&param_284));
    across_3 = _e425;
    let _e427 = f_9[1u];
    param_285 = _e427;
    let _e428 = spline_u0028_f1_u003b((&param_285));
    down_1 = _e428;
    sum_4 = vec4<f32>(0f, 0f, 0f, 0f);
    total_1 = 0f;
    mean_1 = 0f;
    let _e429 = (*limit_7);
    near_3 = _e429;
    let _e430 = (*limit_7);
    far_3 = _e430;
    let _e431 = first_6;
    let _e433 = last_2;
    param_286 = clamp((_e431 + vec2<i32>(0i, 0i)), vec2<i32>(0i, 0i), _e433);
    let _e435 = (*size_9);
    param_287 = _e435;
    let _e436 = marchedRay_u0028_vi2_u003b_vi2_u003b((&param_286), (&param_287));
    endAt = _e436.w;
    let _e438 = endAt;
    ends[0i] = _e438;
    let _e440 = near_3;
    let _e441 = endAt;
    near_3 = min(_e440, _e441);
    let _e443 = far_3;
    let _e444 = endAt;
    far_3 = max(_e443, _e444);
    let _e447 = across_3[0u];
    let _e449 = down_1[0u];
    let _e451 = endAt;
    let _e453 = mean_1;
    mean_1 = (_e453 + ((_e447 * _e449) * _e451));
    let _e455 = first_6;
    let _e457 = last_2;
    param_288 = clamp((_e455 + vec2<i32>(1i, 0i)), vec2<i32>(0i, 0i), _e457);
    let _e459 = (*size_9);
    param_289 = _e459;
    let _e460 = marchedRay_u0028_vi2_u003b_vi2_u003b((&param_288), (&param_289));
    endAt_1 = _e460.w;
    let _e462 = endAt_1;
    ends[1i] = _e462;
    let _e464 = near_3;
    let _e465 = endAt_1;
    near_3 = min(_e464, _e465);
    let _e467 = far_3;
    let _e468 = endAt_1;
    far_3 = max(_e467, _e468);
    let _e471 = across_3[1u];
    let _e473 = down_1[0u];
    let _e475 = endAt_1;
    let _e477 = mean_1;
    mean_1 = (_e477 + ((_e471 * _e473) * _e475));
    let _e479 = first_6;
    let _e481 = last_2;
    param_290 = clamp((_e479 + vec2<i32>(2i, 0i)), vec2<i32>(0i, 0i), _e481);
    let _e483 = (*size_9);
    param_291 = _e483;
    let _e484 = marchedRay_u0028_vi2_u003b_vi2_u003b((&param_290), (&param_291));
    endAt_2 = _e484.w;
    let _e486 = endAt_2;
    ends[2i] = _e486;
    let _e488 = near_3;
    let _e489 = endAt_2;
    near_3 = min(_e488, _e489);
    let _e491 = far_3;
    let _e492 = endAt_2;
    far_3 = max(_e491, _e492);
    let _e495 = across_3[2u];
    let _e497 = down_1[0u];
    let _e499 = endAt_2;
    let _e501 = mean_1;
    mean_1 = (_e501 + ((_e495 * _e497) * _e499));
    let _e503 = first_6;
    let _e505 = last_2;
    param_292 = clamp((_e503 + vec2<i32>(3i, 0i)), vec2<i32>(0i, 0i), _e505);
    let _e507 = (*size_9);
    param_293 = _e507;
    let _e508 = marchedRay_u0028_vi2_u003b_vi2_u003b((&param_292), (&param_293));
    endAt_3 = _e508.w;
    let _e510 = endAt_3;
    ends[3i] = _e510;
    let _e512 = near_3;
    let _e513 = endAt_3;
    near_3 = min(_e512, _e513);
    let _e515 = far_3;
    let _e516 = endAt_3;
    far_3 = max(_e515, _e516);
    let _e519 = across_3[3u];
    let _e521 = down_1[0u];
    let _e523 = endAt_3;
    let _e525 = mean_1;
    mean_1 = (_e525 + ((_e519 * _e521) * _e523));
    let _e527 = first_6;
    let _e529 = last_2;
    param_294 = clamp((_e527 + vec2<i32>(0i, 1i)), vec2<i32>(0i, 0i), _e529);
    let _e531 = (*size_9);
    param_295 = _e531;
    let _e532 = marchedRay_u0028_vi2_u003b_vi2_u003b((&param_294), (&param_295));
    endAt_4 = _e532.w;
    let _e534 = endAt_4;
    ends[4i] = _e534;
    let _e536 = near_3;
    let _e537 = endAt_4;
    near_3 = min(_e536, _e537);
    let _e539 = far_3;
    let _e540 = endAt_4;
    far_3 = max(_e539, _e540);
    let _e543 = across_3[0u];
    let _e545 = down_1[1u];
    let _e547 = endAt_4;
    let _e549 = mean_1;
    mean_1 = (_e549 + ((_e543 * _e545) * _e547));
    let _e551 = first_6;
    let _e553 = last_2;
    param_296 = clamp((_e551 + vec2<i32>(1i, 1i)), vec2<i32>(0i, 0i), _e553);
    let _e555 = (*size_9);
    param_297 = _e555;
    let _e556 = marchedRay_u0028_vi2_u003b_vi2_u003b((&param_296), (&param_297));
    endAt_5 = _e556.w;
    let _e558 = endAt_5;
    ends[5i] = _e558;
    let _e560 = near_3;
    let _e561 = endAt_5;
    near_3 = min(_e560, _e561);
    let _e563 = far_3;
    let _e564 = endAt_5;
    far_3 = max(_e563, _e564);
    let _e567 = across_3[1u];
    let _e569 = down_1[1u];
    let _e571 = endAt_5;
    let _e573 = mean_1;
    mean_1 = (_e573 + ((_e567 * _e569) * _e571));
    let _e575 = first_6;
    let _e577 = last_2;
    param_298 = clamp((_e575 + vec2<i32>(2i, 1i)), vec2<i32>(0i, 0i), _e577);
    let _e579 = (*size_9);
    param_299 = _e579;
    let _e580 = marchedRay_u0028_vi2_u003b_vi2_u003b((&param_298), (&param_299));
    endAt_6 = _e580.w;
    let _e582 = endAt_6;
    ends[6i] = _e582;
    let _e584 = near_3;
    let _e585 = endAt_6;
    near_3 = min(_e584, _e585);
    let _e587 = far_3;
    let _e588 = endAt_6;
    far_3 = max(_e587, _e588);
    let _e591 = across_3[2u];
    let _e593 = down_1[1u];
    let _e595 = endAt_6;
    let _e597 = mean_1;
    mean_1 = (_e597 + ((_e591 * _e593) * _e595));
    let _e599 = first_6;
    let _e601 = last_2;
    param_300 = clamp((_e599 + vec2<i32>(3i, 1i)), vec2<i32>(0i, 0i), _e601);
    let _e603 = (*size_9);
    param_301 = _e603;
    let _e604 = marchedRay_u0028_vi2_u003b_vi2_u003b((&param_300), (&param_301));
    endAt_7 = _e604.w;
    let _e606 = endAt_7;
    ends[7i] = _e606;
    let _e608 = near_3;
    let _e609 = endAt_7;
    near_3 = min(_e608, _e609);
    let _e611 = far_3;
    let _e612 = endAt_7;
    far_3 = max(_e611, _e612);
    let _e615 = across_3[3u];
    let _e617 = down_1[1u];
    let _e619 = endAt_7;
    let _e621 = mean_1;
    mean_1 = (_e621 + ((_e615 * _e617) * _e619));
    let _e623 = first_6;
    let _e625 = last_2;
    param_302 = clamp((_e623 + vec2<i32>(0i, 2i)), vec2<i32>(0i, 0i), _e625);
    let _e627 = (*size_9);
    param_303 = _e627;
    let _e628 = marchedRay_u0028_vi2_u003b_vi2_u003b((&param_302), (&param_303));
    endAt_8 = _e628.w;
    let _e630 = endAt_8;
    ends[8i] = _e630;
    let _e632 = near_3;
    let _e633 = endAt_8;
    near_3 = min(_e632, _e633);
    let _e635 = far_3;
    let _e636 = endAt_8;
    far_3 = max(_e635, _e636);
    let _e639 = across_3[0u];
    let _e641 = down_1[2u];
    let _e643 = endAt_8;
    let _e645 = mean_1;
    mean_1 = (_e645 + ((_e639 * _e641) * _e643));
    let _e647 = first_6;
    let _e649 = last_2;
    param_304 = clamp((_e647 + vec2<i32>(1i, 2i)), vec2<i32>(0i, 0i), _e649);
    let _e651 = (*size_9);
    param_305 = _e651;
    let _e652 = marchedRay_u0028_vi2_u003b_vi2_u003b((&param_304), (&param_305));
    endAt_9 = _e652.w;
    let _e654 = endAt_9;
    ends[9i] = _e654;
    let _e656 = near_3;
    let _e657 = endAt_9;
    near_3 = min(_e656, _e657);
    let _e659 = far_3;
    let _e660 = endAt_9;
    far_3 = max(_e659, _e660);
    let _e663 = across_3[1u];
    let _e665 = down_1[2u];
    let _e667 = endAt_9;
    let _e669 = mean_1;
    mean_1 = (_e669 + ((_e663 * _e665) * _e667));
    let _e671 = first_6;
    let _e673 = last_2;
    param_306 = clamp((_e671 + vec2<i32>(2i, 2i)), vec2<i32>(0i, 0i), _e673);
    let _e675 = (*size_9);
    param_307 = _e675;
    let _e676 = marchedRay_u0028_vi2_u003b_vi2_u003b((&param_306), (&param_307));
    endAt_10 = _e676.w;
    let _e678 = endAt_10;
    ends[10i] = _e678;
    let _e680 = near_3;
    let _e681 = endAt_10;
    near_3 = min(_e680, _e681);
    let _e683 = far_3;
    let _e684 = endAt_10;
    far_3 = max(_e683, _e684);
    let _e687 = across_3[2u];
    let _e689 = down_1[2u];
    let _e691 = endAt_10;
    let _e693 = mean_1;
    mean_1 = (_e693 + ((_e687 * _e689) * _e691));
    let _e695 = first_6;
    let _e697 = last_2;
    param_308 = clamp((_e695 + vec2<i32>(3i, 2i)), vec2<i32>(0i, 0i), _e697);
    let _e699 = (*size_9);
    param_309 = _e699;
    let _e700 = marchedRay_u0028_vi2_u003b_vi2_u003b((&param_308), (&param_309));
    endAt_11 = _e700.w;
    let _e702 = endAt_11;
    ends[11i] = _e702;
    let _e704 = near_3;
    let _e705 = endAt_11;
    near_3 = min(_e704, _e705);
    let _e707 = far_3;
    let _e708 = endAt_11;
    far_3 = max(_e707, _e708);
    let _e711 = across_3[3u];
    let _e713 = down_1[2u];
    let _e715 = endAt_11;
    let _e717 = mean_1;
    mean_1 = (_e717 + ((_e711 * _e713) * _e715));
    let _e719 = first_6;
    let _e721 = last_2;
    param_310 = clamp((_e719 + vec2<i32>(0i, 3i)), vec2<i32>(0i, 0i), _e721);
    let _e723 = (*size_9);
    param_311 = _e723;
    let _e724 = marchedRay_u0028_vi2_u003b_vi2_u003b((&param_310), (&param_311));
    endAt_12 = _e724.w;
    let _e726 = endAt_12;
    ends[12i] = _e726;
    let _e728 = near_3;
    let _e729 = endAt_12;
    near_3 = min(_e728, _e729);
    let _e731 = far_3;
    let _e732 = endAt_12;
    far_3 = max(_e731, _e732);
    let _e735 = across_3[0u];
    let _e737 = down_1[3u];
    let _e739 = endAt_12;
    let _e741 = mean_1;
    mean_1 = (_e741 + ((_e735 * _e737) * _e739));
    let _e743 = first_6;
    let _e745 = last_2;
    param_312 = clamp((_e743 + vec2<i32>(1i, 3i)), vec2<i32>(0i, 0i), _e745);
    let _e747 = (*size_9);
    param_313 = _e747;
    let _e748 = marchedRay_u0028_vi2_u003b_vi2_u003b((&param_312), (&param_313));
    endAt_13 = _e748.w;
    let _e750 = endAt_13;
    ends[13i] = _e750;
    let _e752 = near_3;
    let _e753 = endAt_13;
    near_3 = min(_e752, _e753);
    let _e755 = far_3;
    let _e756 = endAt_13;
    far_3 = max(_e755, _e756);
    let _e759 = across_3[1u];
    let _e761 = down_1[3u];
    let _e763 = endAt_13;
    let _e765 = mean_1;
    mean_1 = (_e765 + ((_e759 * _e761) * _e763));
    let _e767 = first_6;
    let _e769 = last_2;
    param_314 = clamp((_e767 + vec2<i32>(2i, 3i)), vec2<i32>(0i, 0i), _e769);
    let _e771 = (*size_9);
    param_315 = _e771;
    let _e772 = marchedRay_u0028_vi2_u003b_vi2_u003b((&param_314), (&param_315));
    endAt_14 = _e772.w;
    let _e774 = endAt_14;
    ends[14i] = _e774;
    let _e776 = near_3;
    let _e777 = endAt_14;
    near_3 = min(_e776, _e777);
    let _e779 = far_3;
    let _e780 = endAt_14;
    far_3 = max(_e779, _e780);
    let _e783 = across_3[2u];
    let _e785 = down_1[3u];
    let _e787 = endAt_14;
    let _e789 = mean_1;
    mean_1 = (_e789 + ((_e783 * _e785) * _e787));
    let _e791 = first_6;
    let _e793 = last_2;
    param_316 = clamp((_e791 + vec2<i32>(3i, 3i)), vec2<i32>(0i, 0i), _e793);
    let _e795 = (*size_9);
    param_317 = _e795;
    let _e796 = marchedRay_u0028_vi2_u003b_vi2_u003b((&param_316), (&param_317));
    endAt_15 = _e796.w;
    let _e798 = endAt_15;
    ends[15i] = _e798;
    let _e800 = near_3;
    let _e801 = endAt_15;
    near_3 = min(_e800, _e801);
    let _e803 = far_3;
    let _e804 = endAt_15;
    far_3 = max(_e803, _e804);
    let _e807 = across_3[3u];
    let _e809 = down_1[3u];
    let _e811 = endAt_15;
    let _e813 = mean_1;
    mean_1 = (_e813 + ((_e807 * _e809) * _e811));
    let _e815 = (*eye_11);
    param_318 = _e815;
    let _e816 = (*ray_19);
    param_319 = _e816;
    let _e817 = near_3;
    param_320 = _e817;
    let _e818 = far_3;
    param_321 = _e818;
    let _e819 = densest_u0028_vf3_u003b_vf3_u003b_f1_u003b_f1_u003b((&param_318), (&param_319), (&param_320), (&param_321));
    density_5 = _e819;
    let _e820 = far_3;
    let _e821 = near_3;
    let _e823 = density_5;
    let _e825 = (((_e820 - _e821) * _e823) < 0.25f);
    phi_7457_ = _e825;
    if _e825 {
        let _e826 = mean_1;
        let _e827 = (*limit_7);
        let _e830 = density_5;
        phi_7457_ = ((abs((_e826 - _e827)) * _e830) < 0.02f);
    }
    let _e834 = phi_7457_;
    whole_1 = _e834;
    let _e836 = across_3[0u];
    let _e838 = down_1[0u];
    weight = (_e836 * _e838);
    let _e840 = first_6;
    let _e842 = last_2;
    let _e844 = textureLoad(marchedTexture, clamp((_e840 + vec2<i32>(0i, 0i)), vec2<i32>(0i, 0i), _e842), 0i);
    marchedFog = _e844;
    let _e845 = whole_1;
    phi_7492_ = _e845;
    if !(_e845) {
        let _e848 = ends[0i];
        let _e849 = (*limit_7);
        let _e852 = density_5;
        let _e855 = marchedFog[3u];
        phi_7492_ = (((abs((_e848 - _e849)) * _e852) * _e855) <= 0.035f);
    }
    let _e859 = phi_7492_;
    if _e859 {
        let _e860 = weight;
        let _e861 = marchedFog;
        let _e863 = sum_4;
        sum_4 = (_e863 + (_e861 * _e860));
        let _e865 = weight;
        let _e866 = total_1;
        total_1 = (_e866 + _e865);
    }
    let _e869 = across_3[1u];
    let _e871 = down_1[0u];
    weight_1 = (_e869 * _e871);
    let _e873 = first_6;
    let _e875 = last_2;
    let _e877 = textureLoad(marchedTexture, clamp((_e873 + vec2<i32>(1i, 0i)), vec2<i32>(0i, 0i), _e875), 0i);
    marchedFog_1 = _e877;
    let _e878 = whole_1;
    phi_7534_ = _e878;
    if !(_e878) {
        let _e881 = ends[1i];
        let _e882 = (*limit_7);
        let _e885 = density_5;
        let _e888 = marchedFog_1[3u];
        phi_7534_ = (((abs((_e881 - _e882)) * _e885) * _e888) <= 0.035f);
    }
    let _e892 = phi_7534_;
    if _e892 {
        let _e893 = weight_1;
        let _e894 = marchedFog_1;
        let _e896 = sum_4;
        sum_4 = (_e896 + (_e894 * _e893));
        let _e898 = weight_1;
        let _e899 = total_1;
        total_1 = (_e899 + _e898);
    }
    let _e902 = across_3[2u];
    let _e904 = down_1[0u];
    weight_2 = (_e902 * _e904);
    let _e906 = first_6;
    let _e908 = last_2;
    let _e910 = textureLoad(marchedTexture, clamp((_e906 + vec2<i32>(2i, 0i)), vec2<i32>(0i, 0i), _e908), 0i);
    marchedFog_2 = _e910;
    let _e911 = whole_1;
    phi_7576_ = _e911;
    if !(_e911) {
        let _e914 = ends[2i];
        let _e915 = (*limit_7);
        let _e918 = density_5;
        let _e921 = marchedFog_2[3u];
        phi_7576_ = (((abs((_e914 - _e915)) * _e918) * _e921) <= 0.035f);
    }
    let _e925 = phi_7576_;
    if _e925 {
        let _e926 = weight_2;
        let _e927 = marchedFog_2;
        let _e929 = sum_4;
        sum_4 = (_e929 + (_e927 * _e926));
        let _e931 = weight_2;
        let _e932 = total_1;
        total_1 = (_e932 + _e931);
    }
    let _e935 = across_3[3u];
    let _e937 = down_1[0u];
    weight_3 = (_e935 * _e937);
    let _e939 = first_6;
    let _e941 = last_2;
    let _e943 = textureLoad(marchedTexture, clamp((_e939 + vec2<i32>(3i, 0i)), vec2<i32>(0i, 0i), _e941), 0i);
    marchedFog_3 = _e943;
    let _e944 = whole_1;
    phi_7618_ = _e944;
    if !(_e944) {
        let _e947 = ends[3i];
        let _e948 = (*limit_7);
        let _e951 = density_5;
        let _e954 = marchedFog_3[3u];
        phi_7618_ = (((abs((_e947 - _e948)) * _e951) * _e954) <= 0.035f);
    }
    let _e958 = phi_7618_;
    if _e958 {
        let _e959 = weight_3;
        let _e960 = marchedFog_3;
        let _e962 = sum_4;
        sum_4 = (_e962 + (_e960 * _e959));
        let _e964 = weight_3;
        let _e965 = total_1;
        total_1 = (_e965 + _e964);
    }
    let _e968 = across_3[0u];
    let _e970 = down_1[1u];
    weight_4 = (_e968 * _e970);
    let _e972 = first_6;
    let _e974 = last_2;
    let _e976 = textureLoad(marchedTexture, clamp((_e972 + vec2<i32>(0i, 1i)), vec2<i32>(0i, 0i), _e974), 0i);
    marchedFog_4 = _e976;
    let _e977 = whole_1;
    phi_7660_ = _e977;
    if !(_e977) {
        let _e980 = ends[4i];
        let _e981 = (*limit_7);
        let _e984 = density_5;
        let _e987 = marchedFog_4[3u];
        phi_7660_ = (((abs((_e980 - _e981)) * _e984) * _e987) <= 0.035f);
    }
    let _e991 = phi_7660_;
    if _e991 {
        let _e992 = weight_4;
        let _e993 = marchedFog_4;
        let _e995 = sum_4;
        sum_4 = (_e995 + (_e993 * _e992));
        let _e997 = weight_4;
        let _e998 = total_1;
        total_1 = (_e998 + _e997);
    }
    let _e1001 = across_3[1u];
    let _e1003 = down_1[1u];
    weight_5 = (_e1001 * _e1003);
    let _e1005 = first_6;
    let _e1007 = last_2;
    let _e1009 = textureLoad(marchedTexture, clamp((_e1005 + vec2<i32>(1i, 1i)), vec2<i32>(0i, 0i), _e1007), 0i);
    marchedFog_5 = _e1009;
    let _e1010 = whole_1;
    phi_7702_ = _e1010;
    if !(_e1010) {
        let _e1013 = ends[5i];
        let _e1014 = (*limit_7);
        let _e1017 = density_5;
        let _e1020 = marchedFog_5[3u];
        phi_7702_ = (((abs((_e1013 - _e1014)) * _e1017) * _e1020) <= 0.035f);
    }
    let _e1024 = phi_7702_;
    if _e1024 {
        let _e1025 = weight_5;
        let _e1026 = marchedFog_5;
        let _e1028 = sum_4;
        sum_4 = (_e1028 + (_e1026 * _e1025));
        let _e1030 = weight_5;
        let _e1031 = total_1;
        total_1 = (_e1031 + _e1030);
    }
    let _e1034 = across_3[2u];
    let _e1036 = down_1[1u];
    weight_6 = (_e1034 * _e1036);
    let _e1038 = first_6;
    let _e1040 = last_2;
    let _e1042 = textureLoad(marchedTexture, clamp((_e1038 + vec2<i32>(2i, 1i)), vec2<i32>(0i, 0i), _e1040), 0i);
    marchedFog_6 = _e1042;
    let _e1043 = whole_1;
    phi_7744_ = _e1043;
    if !(_e1043) {
        let _e1046 = ends[6i];
        let _e1047 = (*limit_7);
        let _e1050 = density_5;
        let _e1053 = marchedFog_6[3u];
        phi_7744_ = (((abs((_e1046 - _e1047)) * _e1050) * _e1053) <= 0.035f);
    }
    let _e1057 = phi_7744_;
    if _e1057 {
        let _e1058 = weight_6;
        let _e1059 = marchedFog_6;
        let _e1061 = sum_4;
        sum_4 = (_e1061 + (_e1059 * _e1058));
        let _e1063 = weight_6;
        let _e1064 = total_1;
        total_1 = (_e1064 + _e1063);
    }
    let _e1067 = across_3[3u];
    let _e1069 = down_1[1u];
    weight_7 = (_e1067 * _e1069);
    let _e1071 = first_6;
    let _e1073 = last_2;
    let _e1075 = textureLoad(marchedTexture, clamp((_e1071 + vec2<i32>(3i, 1i)), vec2<i32>(0i, 0i), _e1073), 0i);
    marchedFog_7 = _e1075;
    let _e1076 = whole_1;
    phi_7786_ = _e1076;
    if !(_e1076) {
        let _e1079 = ends[7i];
        let _e1080 = (*limit_7);
        let _e1083 = density_5;
        let _e1086 = marchedFog_7[3u];
        phi_7786_ = (((abs((_e1079 - _e1080)) * _e1083) * _e1086) <= 0.035f);
    }
    let _e1090 = phi_7786_;
    if _e1090 {
        let _e1091 = weight_7;
        let _e1092 = marchedFog_7;
        let _e1094 = sum_4;
        sum_4 = (_e1094 + (_e1092 * _e1091));
        let _e1096 = weight_7;
        let _e1097 = total_1;
        total_1 = (_e1097 + _e1096);
    }
    let _e1100 = across_3[0u];
    let _e1102 = down_1[2u];
    weight_8 = (_e1100 * _e1102);
    let _e1104 = first_6;
    let _e1106 = last_2;
    let _e1108 = textureLoad(marchedTexture, clamp((_e1104 + vec2<i32>(0i, 2i)), vec2<i32>(0i, 0i), _e1106), 0i);
    marchedFog_8 = _e1108;
    let _e1109 = whole_1;
    phi_7828_ = _e1109;
    if !(_e1109) {
        let _e1112 = ends[8i];
        let _e1113 = (*limit_7);
        let _e1116 = density_5;
        let _e1119 = marchedFog_8[3u];
        phi_7828_ = (((abs((_e1112 - _e1113)) * _e1116) * _e1119) <= 0.035f);
    }
    let _e1123 = phi_7828_;
    if _e1123 {
        let _e1124 = weight_8;
        let _e1125 = marchedFog_8;
        let _e1127 = sum_4;
        sum_4 = (_e1127 + (_e1125 * _e1124));
        let _e1129 = weight_8;
        let _e1130 = total_1;
        total_1 = (_e1130 + _e1129);
    }
    let _e1133 = across_3[1u];
    let _e1135 = down_1[2u];
    weight_9 = (_e1133 * _e1135);
    let _e1137 = first_6;
    let _e1139 = last_2;
    let _e1141 = textureLoad(marchedTexture, clamp((_e1137 + vec2<i32>(1i, 2i)), vec2<i32>(0i, 0i), _e1139), 0i);
    marchedFog_9 = _e1141;
    let _e1142 = whole_1;
    phi_7870_ = _e1142;
    if !(_e1142) {
        let _e1145 = ends[9i];
        let _e1146 = (*limit_7);
        let _e1149 = density_5;
        let _e1152 = marchedFog_9[3u];
        phi_7870_ = (((abs((_e1145 - _e1146)) * _e1149) * _e1152) <= 0.035f);
    }
    let _e1156 = phi_7870_;
    if _e1156 {
        let _e1157 = weight_9;
        let _e1158 = marchedFog_9;
        let _e1160 = sum_4;
        sum_4 = (_e1160 + (_e1158 * _e1157));
        let _e1162 = weight_9;
        let _e1163 = total_1;
        total_1 = (_e1163 + _e1162);
    }
    let _e1166 = across_3[2u];
    let _e1168 = down_1[2u];
    weight_10 = (_e1166 * _e1168);
    let _e1170 = first_6;
    let _e1172 = last_2;
    let _e1174 = textureLoad(marchedTexture, clamp((_e1170 + vec2<i32>(2i, 2i)), vec2<i32>(0i, 0i), _e1172), 0i);
    marchedFog_10 = _e1174;
    let _e1175 = whole_1;
    phi_7912_ = _e1175;
    if !(_e1175) {
        let _e1178 = ends[10i];
        let _e1179 = (*limit_7);
        let _e1182 = density_5;
        let _e1185 = marchedFog_10[3u];
        phi_7912_ = (((abs((_e1178 - _e1179)) * _e1182) * _e1185) <= 0.035f);
    }
    let _e1189 = phi_7912_;
    if _e1189 {
        let _e1190 = weight_10;
        let _e1191 = marchedFog_10;
        let _e1193 = sum_4;
        sum_4 = (_e1193 + (_e1191 * _e1190));
        let _e1195 = weight_10;
        let _e1196 = total_1;
        total_1 = (_e1196 + _e1195);
    }
    let _e1199 = across_3[3u];
    let _e1201 = down_1[2u];
    weight_11 = (_e1199 * _e1201);
    let _e1203 = first_6;
    let _e1205 = last_2;
    let _e1207 = textureLoad(marchedTexture, clamp((_e1203 + vec2<i32>(3i, 2i)), vec2<i32>(0i, 0i), _e1205), 0i);
    marchedFog_11 = _e1207;
    let _e1208 = whole_1;
    phi_7954_ = _e1208;
    if !(_e1208) {
        let _e1211 = ends[11i];
        let _e1212 = (*limit_7);
        let _e1215 = density_5;
        let _e1218 = marchedFog_11[3u];
        phi_7954_ = (((abs((_e1211 - _e1212)) * _e1215) * _e1218) <= 0.035f);
    }
    let _e1222 = phi_7954_;
    if _e1222 {
        let _e1223 = weight_11;
        let _e1224 = marchedFog_11;
        let _e1226 = sum_4;
        sum_4 = (_e1226 + (_e1224 * _e1223));
        let _e1228 = weight_11;
        let _e1229 = total_1;
        total_1 = (_e1229 + _e1228);
    }
    let _e1232 = across_3[0u];
    let _e1234 = down_1[3u];
    weight_12 = (_e1232 * _e1234);
    let _e1236 = first_6;
    let _e1238 = last_2;
    let _e1240 = textureLoad(marchedTexture, clamp((_e1236 + vec2<i32>(0i, 3i)), vec2<i32>(0i, 0i), _e1238), 0i);
    marchedFog_12 = _e1240;
    let _e1241 = whole_1;
    phi_7996_ = _e1241;
    if !(_e1241) {
        let _e1244 = ends[12i];
        let _e1245 = (*limit_7);
        let _e1248 = density_5;
        let _e1251 = marchedFog_12[3u];
        phi_7996_ = (((abs((_e1244 - _e1245)) * _e1248) * _e1251) <= 0.035f);
    }
    let _e1255 = phi_7996_;
    if _e1255 {
        let _e1256 = weight_12;
        let _e1257 = marchedFog_12;
        let _e1259 = sum_4;
        sum_4 = (_e1259 + (_e1257 * _e1256));
        let _e1261 = weight_12;
        let _e1262 = total_1;
        total_1 = (_e1262 + _e1261);
    }
    let _e1265 = across_3[1u];
    let _e1267 = down_1[3u];
    weight_13 = (_e1265 * _e1267);
    let _e1269 = first_6;
    let _e1271 = last_2;
    let _e1273 = textureLoad(marchedTexture, clamp((_e1269 + vec2<i32>(1i, 3i)), vec2<i32>(0i, 0i), _e1271), 0i);
    marchedFog_13 = _e1273;
    let _e1274 = whole_1;
    phi_8038_ = _e1274;
    if !(_e1274) {
        let _e1277 = ends[13i];
        let _e1278 = (*limit_7);
        let _e1281 = density_5;
        let _e1284 = marchedFog_13[3u];
        phi_8038_ = (((abs((_e1277 - _e1278)) * _e1281) * _e1284) <= 0.035f);
    }
    let _e1288 = phi_8038_;
    if _e1288 {
        let _e1289 = weight_13;
        let _e1290 = marchedFog_13;
        let _e1292 = sum_4;
        sum_4 = (_e1292 + (_e1290 * _e1289));
        let _e1294 = weight_13;
        let _e1295 = total_1;
        total_1 = (_e1295 + _e1294);
    }
    let _e1298 = across_3[2u];
    let _e1300 = down_1[3u];
    weight_14 = (_e1298 * _e1300);
    let _e1302 = first_6;
    let _e1304 = last_2;
    let _e1306 = textureLoad(marchedTexture, clamp((_e1302 + vec2<i32>(2i, 3i)), vec2<i32>(0i, 0i), _e1304), 0i);
    marchedFog_14 = _e1306;
    let _e1307 = whole_1;
    phi_8080_ = _e1307;
    if !(_e1307) {
        let _e1310 = ends[14i];
        let _e1311 = (*limit_7);
        let _e1314 = density_5;
        let _e1317 = marchedFog_14[3u];
        phi_8080_ = (((abs((_e1310 - _e1311)) * _e1314) * _e1317) <= 0.035f);
    }
    let _e1321 = phi_8080_;
    if _e1321 {
        let _e1322 = weight_14;
        let _e1323 = marchedFog_14;
        let _e1325 = sum_4;
        sum_4 = (_e1325 + (_e1323 * _e1322));
        let _e1327 = weight_14;
        let _e1328 = total_1;
        total_1 = (_e1328 + _e1327);
    }
    let _e1331 = across_3[3u];
    let _e1333 = down_1[3u];
    weight_15 = (_e1331 * _e1333);
    let _e1335 = first_6;
    let _e1337 = last_2;
    let _e1339 = textureLoad(marchedTexture, clamp((_e1335 + vec2<i32>(3i, 3i)), vec2<i32>(0i, 0i), _e1337), 0i);
    marchedFog_15 = _e1339;
    let _e1340 = whole_1;
    phi_8122_ = _e1340;
    if !(_e1340) {
        let _e1343 = ends[15i];
        let _e1344 = (*limit_7);
        let _e1347 = density_5;
        let _e1350 = marchedFog_15[3u];
        phi_8122_ = (((abs((_e1343 - _e1344)) * _e1347) * _e1350) <= 0.035f);
    }
    let _e1354 = phi_8122_;
    if _e1354 {
        let _e1355 = weight_15;
        let _e1356 = marchedFog_15;
        let _e1358 = sum_4;
        sum_4 = (_e1358 + (_e1356 * _e1355));
        let _e1360 = weight_15;
        let _e1361 = total_1;
        total_1 = (_e1361 + _e1360);
    }
    let _e1363 = sum_4;
    let _e1364 = total_1;
    (*fog_2) = (_e1363 / vec4(max(_e1364, 0.00001f)));
    let _e1368 = total_1;
    return (_e1368 > 0.15f);
}

fn blendMarched_u0028_vi2_u003b_vi2_u003b_vf3_u003b_vf3_u003b_f1_u003b_vf4_u003b(texel_7: ptr<function, vec2<i32>>, size_10: ptr<function, vec2<i32>>, eye_12: ptr<function, vec3<f32>>, ray_20: ptr<function, vec3<f32>>, limit_8: ptr<function, f32>, fog_3: ptr<function, vec4<f32>>) -> bool {
    var param_322: vec2<i32>;
    var param_323: vec2<i32>;
    var param_324: vec3<f32>;
    var param_325: vec3<f32>;
    var param_326: f32;
    var param_327: vec4<f32>;
    var last_3: vec2<i32>;
    var first_7: vec2<i32>;
    var f_10: vec2<f32>;
    var weights: vec4<f32>;
    var across_4: vec2<i32>;
    var right_1: vec2<i32>;
    var below_2: vec2<i32>;
    var a_15: vec4<f32>;
    var param_328: vec2<i32>;
    var param_329: vec2<i32>;
    var b_10: vec4<f32>;
    var param_330: vec2<i32>;
    var param_331: vec2<i32>;
    var c_8: vec4<f32>;
    var param_332: vec2<i32>;
    var param_333: vec2<i32>;
    var d_5: vec4<f32>;
    var param_334: vec2<i32>;
    var param_335: vec2<i32>;
    var ends_1: vec4<f32>;
    var near_4: f32;
    var far_4: f32;
    var density_6: f32;
    var param_336: vec3<f32>;
    var param_337: vec3<f32>;
    var param_338: f32;
    var param_339: f32;
    var param_340: vec3<f32>;
    var param_341: vec3<f32>;
    var param_342: f32;
    var param_343: vec4<f32>;
    var param_344: vec3<f32>;
    var param_345: vec3<f32>;
    var param_346: f32;
    var param_347: vec4<f32>;
    var param_348: vec3<f32>;
    var param_349: vec3<f32>;
    var param_350: f32;
    var param_351: vec4<f32>;
    var param_352: vec3<f32>;
    var param_353: vec3<f32>;
    var param_354: f32;
    var param_355: vec4<f32>;
    var sum_5: f32;
    var phi_8160_: bool;
    var phi_8320_: bool;

    let _e356 = unnamed_1.fogData[5i][3u];
    let _e357 = (_e356 <= 0f);
    phi_8160_ = _e357;
    if _e357 {
        let _e358 = (*texel_7);
        param_322 = _e358;
        let _e359 = (*size_10);
        param_323 = _e359;
        let _e360 = (*eye_12);
        param_324 = _e360;
        let _e361 = (*ray_20);
        param_325 = _e361;
        let _e362 = (*limit_8);
        param_326 = _e362;
        let _e363 = blendWide_u0028_vi2_u003b_vi2_u003b_vf3_u003b_vf3_u003b_f1_u003b_vf4_u003b((&param_322), (&param_323), (&param_324), (&param_325), (&param_326), (&param_327));
        let _e364 = param_327;
        (*fog_3) = _e364;
        phi_8160_ = _e363;
    }
    let _e366 = phi_8160_;
    if _e366 {
        return true;
    }
    let _e367 = (*size_10);
    last_3 = ((_e367 - vec2(1i)) >> vec2<u32>(vec2(1i)));
    let _e373 = (*texel_7);
    first_7 = ((_e373 - vec2(1i)) >> vec2<u32>(vec2(1i)));
    let _e379 = (*texel_7);
    f_10 = (vec2(0.75f) - (vec2<f32>((_e379 & vec2(1i))) * 0.5f));
    let _e387 = f_10[0u];
    let _e390 = f_10[1u];
    let _e394 = f_10[0u];
    let _e396 = f_10[1u];
    let _e400 = f_10[0u];
    let _e403 = f_10[1u];
    let _e406 = f_10[0u];
    let _e408 = f_10[1u];
    weights = vec4<f32>(((1f - _e387) * (1f - _e390)), (_e394 * (1f - _e396)), ((1f - _e400) * _e403), (_e406 * _e408));
    let _e411 = first_7;
    let _e414 = last_3;
    across_4 = min((_e411 + vec2(1i)), _e414);
    let _e416 = first_7;
    first_7 = max(_e416, vec2<i32>(0i, 0i));
    let _e419 = across_4[0u];
    let _e421 = first_7[1u];
    right_1 = vec2<i32>(_e419, _e421);
    let _e424 = first_7[0u];
    let _e426 = across_4[1u];
    below_2 = vec2<i32>(_e424, _e426);
    let _e428 = first_7;
    param_328 = _e428;
    let _e429 = (*size_10);
    param_329 = _e429;
    let _e430 = marchedRay_u0028_vi2_u003b_vi2_u003b((&param_328), (&param_329));
    a_15 = _e430;
    let _e431 = right_1;
    param_330 = _e431;
    let _e432 = (*size_10);
    param_331 = _e432;
    let _e433 = marchedRay_u0028_vi2_u003b_vi2_u003b((&param_330), (&param_331));
    b_10 = _e433;
    let _e434 = below_2;
    param_332 = _e434;
    let _e435 = (*size_10);
    param_333 = _e435;
    let _e436 = marchedRay_u0028_vi2_u003b_vi2_u003b((&param_332), (&param_333));
    c_8 = _e436;
    let _e437 = across_4;
    param_334 = _e437;
    let _e438 = (*size_10);
    param_335 = _e438;
    let _e439 = marchedRay_u0028_vi2_u003b_vi2_u003b((&param_334), (&param_335));
    d_5 = _e439;
    let _e441 = a_15[3u];
    let _e443 = b_10[3u];
    let _e445 = c_8[3u];
    let _e447 = d_5[3u];
    ends_1 = vec4<f32>(_e441, _e443, _e445, _e447);
    let _e449 = (*limit_8);
    let _e451 = ends_1[0u];
    let _e453 = ends_1[1u];
    let _e456 = ends_1[2u];
    let _e458 = ends_1[3u];
    near_4 = min(_e449, min(min(_e451, _e453), min(_e456, _e458)));
    let _e462 = (*limit_8);
    let _e464 = ends_1[0u];
    let _e466 = ends_1[1u];
    let _e469 = ends_1[2u];
    let _e471 = ends_1[3u];
    far_4 = max(_e462, max(max(_e464, _e466), max(_e469, _e471)));
    let _e475 = (*eye_12);
    param_336 = _e475;
    let _e476 = (*ray_20);
    param_337 = _e476;
    let _e477 = near_4;
    param_338 = _e477;
    let _e478 = far_4;
    param_339 = _e478;
    let _e479 = densest_u0028_vf3_u003b_vf3_u003b_f1_u003b_f1_u003b((&param_336), (&param_337), (&param_338), (&param_339));
    density_6 = _e479;
    let _e480 = far_4;
    let _e481 = near_4;
    let _e483 = density_6;
    let _e485 = (((_e480 - _e481) * _e483) > 0.25f);
    phi_8320_ = _e485;
    if !(_e485) {
        let _e487 = weights;
        let _e488 = ends_1;
        let _e490 = (*limit_8);
        let _e493 = density_6;
        phi_8320_ = ((abs((dot(_e487, _e488) - _e490)) * _e493) > 0.02f);
    }
    let _e497 = phi_8320_;
    if _e497 {
        let _e498 = ends_1;
        let _e499 = (*limit_8);
        let _e503 = density_6;
        let _e507 = weights;
        weights = (_e507 * select(vec4<f32>(0f, 0f, 0f, 0f), vec4<f32>(1f, 1f, 1f, 1f), ((abs((_e498 - vec4(_e499))) * _e503) <= vec4<f32>(0.02f, 0.02f, 0.02f, 0.02f))));
    }
    let _e512 = unnamed_1.fogData[5i][3u];
    if (_e512 > 0f) {
        let _e514 = (*eye_12);
        param_340 = _e514;
        let _e515 = (*ray_20);
        param_341 = _e515;
        let _e516 = (*limit_8);
        param_342 = _e516;
        let _e517 = a_15;
        param_343 = _e517;
        let _e518 = sameBoxes_u0028_vf3_u003b_vf3_u003b_f1_u003b_vf4_u003b((&param_340), (&param_341), (&param_342), (&param_343));
        let _e520 = (*eye_12);
        param_344 = _e520;
        let _e521 = (*ray_20);
        param_345 = _e521;
        let _e522 = (*limit_8);
        param_346 = _e522;
        let _e523 = b_10;
        param_347 = _e523;
        let _e524 = sameBoxes_u0028_vf3_u003b_vf3_u003b_f1_u003b_vf4_u003b((&param_344), (&param_345), (&param_346), (&param_347));
        let _e526 = (*eye_12);
        param_348 = _e526;
        let _e527 = (*ray_20);
        param_349 = _e527;
        let _e528 = (*limit_8);
        param_350 = _e528;
        let _e529 = c_8;
        param_351 = _e529;
        let _e530 = sameBoxes_u0028_vf3_u003b_vf3_u003b_f1_u003b_vf4_u003b((&param_348), (&param_349), (&param_350), (&param_351));
        let _e532 = (*eye_12);
        param_352 = _e532;
        let _e533 = (*ray_20);
        param_353 = _e533;
        let _e534 = (*limit_8);
        param_354 = _e534;
        let _e535 = d_5;
        param_355 = _e535;
        let _e536 = sameBoxes_u0028_vf3_u003b_vf3_u003b_f1_u003b_vf4_u003b((&param_352), (&param_353), (&param_354), (&param_355));
        let _e539 = weights;
        weights = (_e539 * vec4<f32>(select(0f, 1f, _e518), select(0f, 1f, _e524), select(0f, 1f, _e530), select(0f, 1f, _e536)));
    }
    let _e541 = weights;
    sum_5 = dot(_e541, vec4<f32>(1f, 1f, 1f, 1f));
    let _e543 = sum_5;
    if (_e543 <= 0f) {
        return false;
    }
    let _e546 = weights[0u];
    let _e547 = first_7;
    let _e548 = textureLoad(marchedTexture, _e547, 0i);
    let _e551 = weights[1u];
    let _e552 = right_1;
    let _e553 = textureLoad(marchedTexture, _e552, 0i);
    let _e557 = weights[2u];
    let _e558 = below_2;
    let _e559 = textureLoad(marchedTexture, _e558, 0i);
    let _e563 = weights[3u];
    let _e564 = across_4;
    let _e565 = textureLoad(marchedTexture, _e564, 0i);
    let _e568 = sum_5;
    (*fog_3) = (((((_e548 * _e546) + (_e553 * _e551)) + (_e559 * _e557)) + (_e565 * _e563)) / vec4(_e568));
    return true;
}

fn dither_u0028_vf2_u003b(p_22: ptr<function, vec2<f32>>) -> f32 {
    let _e298 = (*p_22);
    return fract((52.982918f * fract(dot(_e298, vec2<f32>(0.06711056f, 0.00583715f)))));
}

fn unitOr_u0028_vf3_u003b_vf3_u003b(v_8: ptr<function, vec3<f32>>, fallback: ptr<function, vec3<f32>>) -> vec3<f32> {
    var length2_: f32;
    var local_67: vec3<f32>;

    let _e301 = (*v_8);
    let _e302 = (*v_8);
    length2_ = dot(_e301, _e302);
    let _e304 = length2_;
    if (_e304 > 0.00000000000000000001f) {
        let _e306 = (*v_8);
        let _e307 = length2_;
        local_67 = (_e306 * inverseSqrt(_e307));
    } else {
        let _e310 = (*fallback);
        local_67 = _e310;
    }
    let _e311 = local_67;
    return _e311;
}

fn main_1() {
    var size_11: vec2<i32>;
    var texel_8: vec2<i32>;
    var local_68: vec2<i32>;
    var position_2: vec2<f32>;
    var local_69: vec2<f32>;
    var ndc_1: vec2<f32>;
    var param_356: vec2<f32>;
    var param_357: vec2<i32>;
    var d_6: f32;
    var sky_1: bool;
    var hit_1: vec4<f32>;
    var eye_13: vec3<f32>;
    var l_5: vec3<f32>;
    var param_358: vec3<f32>;
    var param_359: vec3<f32>;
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
    var param_360: vec2<f32>;
    var grid_3: vec4<f32>;
    var tile_5: vec2<i32>;
    var clouds_3: bool;
    var blended: vec4<f32>;
    var param_361: vec2<i32>;
    var param_362: vec2<i32>;
    var param_363: vec3<f32>;
    var param_364: vec3<f32>;
    var param_365: f32;
    var param_366: vec4<f32>;
    var scattered_2: vec3<f32>;
    var transmittance_1: f32;
    var param_367: vec3<f32>;
    var param_368: vec3<f32>;
    var param_369: vec3<f32>;
    var param_370: f32;
    var param_371: i32;
    var param_372: f32;
    var param_373: vec2<i32>;
    var param_374: vec3<f32>;
    var param_375: f32;
    var clearing_1: f32;
    var smoke_1: vec4<f32>;
    var air: vec4<f32>;
    var smokeAt: f32;
    var layered: vec4<f32>;
    var weight_16: f32;
    var param_376: vec3<f32>;
    var param_377: vec3<f32>;
    var param_378: vec3<f32>;
    var param_379: f32;
    var param_380: i32;
    var param_381: f32;
    var param_382: vec2<i32>;
    var param_383: vec3<f32>;
    var param_384: f32;
    var layer_5: bool;
    var span_6: vec2<f32>;
    var param_385: vec3<f32>;
    var param_386: vec3<f32>;
    var cloud_1: vec4<f32>;
    var uv_7: vec2<f32>;
    var right_2: vec4<f32>;
    var param_387: vec2<f32>;
    var param_388: vec2<i32>;
    var down_2: vec4<f32>;
    var param_389: vec2<f32>;
    var param_390: vec2<i32>;
    var param_391: vec2<f32>;
    var param_392: vec3<f32>;
    var param_393: vec3<f32>;
    var param_394: vec3<f32>;
    var param_395: vec2<f32>;
    var param_396: vec3<f32>;
    var param_397: vec3<f32>;
    var param_398: vec2<f32>;
    var param_399: f32;
    var glow_3: vec3<f32>;
    var pixelAngle_1: f32;
    var flakes: vec4<f32>;
    var param_400: vec3<f32>;
    var param_401: vec3<f32>;
    var param_402: f32;
    var param_403: f32;
    var param_404: vec3<f32>;
    var param_405: vec2<i32>;
    var param_406: bool;
    var param_407: f32;
    var param_408: f32;
    var param_409: f32;
    var param_410: vec3<f32>;
    var radiance_1: vec3<f32>;
    var nearer: vec3<f32>;
    var open_2: f32;
    var coverage_1: f32;
    var display: vec3<f32>;
    var param_411: vec3<f32>;
    var param_412: f32;
    var param_413: vec3<f32>;
    var param_414: f32;
    var added: vec3<f32>;
    var param_415: vec3<f32>;
    var veil: f32;
    var phi_9173_: bool;
    var phi_9257_: bool;
    var phi_9278_: bool;
    var phi_9364_: bool;
    var phi_9481_: bool;
    var phi_9482_: bool;

    let _e407 = textureDimensions(sceneDepthTexture, 0i);
    size_11 = vec2<i32>(_e407);
    let _e412 = unnamed_1.fogData[52i][3u];
    if (i32(_e412) == 1i) {
        let _e415 = gl_FragCoord_1;
        local_68 = (vec2(2i) * vec2<i32>(_e415.xy));
    } else {
        let _e420 = gl_FragCoord_1;
        local_68 = vec2<i32>(_e420.xy);
    }
    let _e423 = local_68;
    let _e424 = size_11;
    texel_8 = min(_e423, (_e424 - vec2(1i)));
    let _e431 = unnamed_1.fogData[52i][3u];
    if (i32(_e431) == 1i) {
        let _e434 = texel_8;
        local_69 = (vec2<f32>(_e434) + vec2(1f));
    } else {
        let _e438 = gl_FragCoord_1;
        local_69 = _e438.xy;
    }
    let _e440 = local_69;
    position_2 = _e440;
    let _e441 = position_2;
    param_356 = _e441;
    let _e442 = size_11;
    param_357 = _e442;
    let _e443 = ndcAt_u0028_vf2_u003b_vi2_u003b((&param_356), (&param_357));
    ndc_1 = _e443;
    let _e444 = texel_8;
    let _e445 = textureLoad(sceneDepthTexture, _e444, 0i);
    d_6 = _e445.x;
    let _e447 = d_6;
    sky_1 = (_e447 <= 0f);
    let _e451 = unnamed_1.fogMatrices[0i];
    let _e452 = ndc_1;
    let _e453 = d_6;
    hit_1 = (_e451 * vec4<f32>(_e452.x, _e452.y, _e453, 1f));
    let _e460 = unnamed_1.fogData[0i];
    eye_13 = _e460.xyz;
    let _e464 = unnamed_1.fogData[1i];
    param_358 = _e464.xyz;
    param_359 = vec3<f32>(0f, 0f, 0f);
    let _e466 = unitOr_u0028_vf3_u003b_vf3_u003b((&param_358), (&param_359));
    l_5 = _e466;
    let _e467 = l_5;
    let _e468 = l_5;
    if (dot(_e467, _e468) > 0f) {
        let _e474 = unnamed_1.fogData[4i][0u];
        local_70 = _e474;
    } else {
        local_70 = 0f;
    }
    let _e475 = local_70;
    sunScale = _e475;
    let _e476 = hit_1;
    let _e479 = hit_1[3u];
    let _e482 = eye_13;
    path_1 = ((_e476.xyz / vec3(_e479)) - _e482);
    let _e484 = path_1;
    dist_2 = length(_e484);
    let _e486 = dist_2;
    let _e488 = !((_e486 > 0.00001f));
    phi_9173_ = _e488;
    if !(_e488) {
        let _e490 = dist_2;
        phi_9173_ = !((_e490 < 1000000000000000000000000000000f));
    }
    let _e494 = phi_9173_;
    if _e494 {
        pixel = vec4<f32>(0f, 0f, 0f, 1f);
        return;
    }
    let _e495 = path_1;
    let _e496 = dist_2;
    ray_21 = (_e495 / vec3(_e496));
    let _e502 = unnamed_1.fogData[0i][3u];
    time_4 = _e502;
    let _e503 = dist_2;
    let _e507 = unnamed_1.fogData[3i][3u];
    limit_9 = min(_e503, _e507);
    let _e512 = unnamed_1.fogData[4i][2u];
    steps_2 = max(i32(_e512), 1i);
    let _e515 = gl_FragCoord_1;
    rows_1 = _e515.xy;
    let _e520 = unnamed_1.fogData[52i][3u];
    if (i32(_e520) == 1i) {
        let _e524 = size_11[1u];
        local_71 = ((_e524 + 1i) / 2i);
    } else {
        let _e528 = size_11[1u];
        local_71 = _e528;
    }
    let _e529 = local_71;
    let _e532 = rows_1[1u];
    rows_1[1u] = (f32(_e529) - _e532);
    let _e535 = rows_1;
    param_360 = _e535;
    let _e536 = dither_u0028_vf2_u003b((&param_360));
    let _e540 = unnamed_1.fogData[52i][3u];
    offset_4 = fract((_e536 + fract(_e540)));
    let _e546 = unnamed.localLights[1i];
    grid_3 = _e546;
    let _e547 = ndc_1;
    let _e551 = grid_3;
    let _e555 = grid_3;
    tile_5 = vec2<i32>(clamp(floor((((_e547 * 0.5f) + vec2(0.5f)) * _e551.xy)), vec2<f32>(0f, 0f), max((_e555.xy - vec2(1f)), vec2<f32>(0f, 0f))));
    let _e565 = unnamed_1.fogData[6i][1u];
    let _e566 = (_e565 > 0f);
    phi_9257_ = _e566;
    if _e566 {
        let _e570 = unnamed_1.fogData[7i][3u];
        phi_9257_ = (_e570 > 0f);
    }
    let _e573 = phi_9257_;
    clouds_3 = _e573;
    blended = vec4<f32>(0f, 0f, 0f, 0f);
    let _e577 = unnamed_1.fogData[52i][3u];
    let _e579 = (i32(_e577) == 2i);
    phi_9278_ = _e579;
    if _e579 {
        let _e580 = texel_8;
        param_361 = _e580;
        let _e581 = size_11;
        param_362 = _e581;
        let _e582 = eye_13;
        param_363 = _e582;
        let _e583 = ray_21;
        param_364 = _e583;
        let _e584 = limit_9;
        param_365 = _e584;
        let _e585 = blendMarched_u0028_vi2_u003b_vi2_u003b_vf3_u003b_vf3_u003b_f1_u003b_vf4_u003b((&param_361), (&param_362), (&param_363), (&param_364), (&param_365), (&param_366));
        let _e586 = param_366;
        blended = _e586;
        phi_9278_ = _e585;
    }
    let _e588 = phi_9278_;
    if _e588 {
        let _e589 = blended;
        scattered_2 = _e589.xyz;
        let _e592 = blended[3u];
        transmittance_1 = _e592;
    } else {
        let _e593 = eye_13;
        param_367 = _e593;
        let _e594 = ray_21;
        param_368 = _e594;
        let _e595 = l_5;
        param_369 = _e595;
        let _e596 = limit_9;
        param_370 = _e596;
        let _e597 = steps_2;
        param_371 = _e597;
        let _e598 = offset_4;
        param_372 = _e598;
        let _e599 = tile_5;
        param_373 = _e599;
        march_u0028_vf3_u003b_vf3_u003b_vf3_u003b_f1_u003b_i1_u003b_f1_u003b_vi2_u003b_vf3_u003b_f1_u003b((&param_367), (&param_368), (&param_369), (&param_370), (&param_371), (&param_372), (&param_373), (&param_374), (&param_375));
        let _e600 = param_374;
        scattered_2 = _e600;
        let _e601 = param_375;
        transmittance_1 = _e601;
    }
    let _e605 = unnamed_1.fogData[52i][3u];
    if (i32(_e605) == 1i) {
        let _e608 = scattered_2;
        let _e611 = clamp(_e608, vec3(0f), vec3(65504f));
        let _e612 = transmittance_1;
        pixel = vec4<f32>(_e611.x, _e611.y, _e611.z, _e612);
        return;
    }
    let _e617 = transmittance_1;
    clearing_1 = _e617;
    smoke_1 = vec4<f32>(0f, 0f, 0f, 0f);
    air = vec4<f32>(0f, 0f, 0f, 1f);
    let _e618 = dist_2;
    smokeAt = _e618;
    let _e622 = unnamed_1.fogData[48i][3u];
    if (i32(_e622) > 0i) {
        let _e625 = texel_8;
        let _e626 = textureLoad(resolvedSmokeTexture, _e625, 0i);
        smoke_1 = _e626;
        let _e628 = smoke_1[3u];
        smoke_1[3u] = clamp(_e628, 0f, 1f);
        let _e631 = scattered_2;
        let _e632 = transmittance_1;
        air = vec4<f32>(_e631.x, _e631.y, _e631.z, _e632);
        let _e638 = smoke_1[3u];
        let _e639 = (_e638 > 0f);
        phi_9364_ = _e639;
        if !(_e639) {
            let _e641 = smoke_1;
            phi_9364_ = any((_e641.xyz > vec3<f32>(0f, 0f, 0f)));
        }
        let _e646 = phi_9364_;
        if _e646 {
            let _e647 = texel_8;
            let _e648 = textureLoad(accumulationLayerTexture, _e647, 0i);
            layered = _e648;
            let _e652 = unnamed_1.fogData[48i][3u];
            let _e657 = layered[((i32(_e652) - 1i) / 4i)];
            weight_16 = _e657;
            let _e658 = weight_16;
            if (_e658 > 0.0001f) {
                let _e663 = unnamed_1.fogData[48i][3u];
                let _e668 = layered[((i32(_e663) - 1i) & 3i)];
                let _e669 = weight_16;
                let _e671 = dist_2;
                smokeAt = clamp((_e668 / _e669), 0.001f, _e671);
            }
            let _e673 = smokeAt;
            let _e674 = limit_9;
            if (_e673 < _e674) {
                let _e676 = steps_2;
                let _e679 = eye_13;
                param_376 = _e679;
                let _e680 = ray_21;
                param_377 = _e680;
                let _e681 = l_5;
                param_378 = _e681;
                let _e682 = smokeAt;
                param_379 = _e682;
                param_380 = clamp((_e676 / 3i), 1i, 16i);
                let _e683 = offset_4;
                param_381 = _e683;
                let _e684 = tile_5;
                param_382 = _e684;
                march_u0028_vf3_u003b_vf3_u003b_vf3_u003b_f1_u003b_i1_u003b_f1_u003b_vi2_u003b_vf3_u003b_f1_u003b((&param_376), (&param_377), (&param_378), (&param_379), (&param_380), (&param_381), (&param_382), (&param_383), (&param_384));
                let _e685 = param_383;
                air[0u] = _e685.x;
                air[1u] = _e685.y;
                air[2u] = _e685.z;
                let _e692 = param_384;
                air[3u] = _e692;
            }
        }
    }
    let _e697 = unnamed_1.fogData[6i][1u];
    layer_5 = (_e697 > 0f);
    if NO_CLOUD_SHADOWS {
        layer_5 = false;
    }
    let _e699 = layer_5;
    if _e699 {
        let _e700 = eye_13;
        param_385 = _e700;
        let _e701 = ray_21;
        param_386 = _e701;
        let _e702 = cloudSpan_u0028_vf3_u003b_vf3_u003b((&param_385), (&param_386));
        span_6 = _e702;
        let _e703 = sky_1;
        if !(_e703) {
            let _e706 = span_6[1u];
            let _e707 = dist_2;
            span_6[1u] = min(_e706, _e707);
        }
        let _e711 = span_6[1u];
        let _e713 = span_6[0u];
        if (_e711 > _e713) {
            cloud_1 = vec4<f32>(0f, 0f, 0f, -1f);
            let _e718 = unnamed_1.fogData[49i][3u];
            let _e719 = (_e718 > 0.5f);
            phi_9482_ = _e719;
            if _e719 {
                let _e720 = sky_1;
                phi_9481_ = _e720;
                if !(_e720) {
                    let _e722 = dist_2;
                    let _e724 = span_6[1u];
                    phi_9481_ = (_e722 > _e724);
                }
                let _e727 = phi_9481_;
                phi_9482_ = _e727;
            }
            let _e729 = phi_9482_;
            if _e729 {
                let _e730 = gl_FragCoord_1;
                let _e732 = size_11;
                uv_7 = (_e730.xy / vec2<f32>(_e732));
                let _e738 = unnamed_1.fogData[50i][2u];
                if (_e738 > 0f) {
                    let _e742 = unnamed_1.fogMatrices[0i];
                    let _e743 = gl_FragCoord_1;
                    param_387 = (_e743.xy + vec2<f32>(1f, 0f));
                    let _e746 = size_11;
                    param_388 = _e746;
                    let _e747 = ndcAt_u0028_vf2_u003b_vi2_u003b((&param_387), (&param_388));
                    let _e748 = d_6;
                    right_2 = (_e742 * vec4<f32>(_e747.x, _e747.y, _e748, 1f));
                    let _e755 = unnamed_1.fogMatrices[0i];
                    let _e756 = gl_FragCoord_1;
                    param_389 = (_e756.xy + vec2<f32>(0f, 1f));
                    let _e759 = size_11;
                    param_390 = _e759;
                    let _e760 = ndcAt_u0028_vf2_u003b_vi2_u003b((&param_389), (&param_390));
                    let _e761 = d_6;
                    down_2 = (_e755 * vec4<f32>(_e760.x, _e760.y, _e761, 1f));
                    let _e766 = right_2;
                    let _e769 = right_2[3u];
                    let _e772 = eye_13;
                    let _e775 = ray_21;
                    let _e778 = size_11[0u];
                    let _e781 = down_2;
                    let _e784 = down_2[3u];
                    let _e787 = eye_13;
                    let _e790 = ray_21;
                    let _e793 = size_11[1u];
                    let _e796 = uv_7;
                    param_391 = _e796;
                    let _e797 = ray_21;
                    param_392 = _e797;
                    param_393 = ((normalize(((_e766.xyz / vec3(_e769)) - _e772)) - _e775) * f32(_e778));
                    param_394 = ((normalize(((_e781.xyz / vec3(_e784)) - _e787)) - _e790) * f32(_e793));
                    let _e798 = cloudStrokes_u0028_vf2_u003b_vf3_u003b_vf3_u003b_vf3_u003b((&param_391), (&param_392), (&param_393), (&param_394));
                    cloud_1 = _e798;
                } else {
                    let _e799 = uv_7;
                    param_395 = _e799;
                    let _e800 = cloudPicture_u0028_vf2_u003b((&param_395));
                    cloud_1 = _e800;
                }
            }
            let _e802 = cloud_1[3u];
            if (_e802 < 0f) {
                let _e804 = eye_13;
                param_396 = _e804;
                let _e805 = ray_21;
                param_397 = _e805;
                let _e806 = span_6;
                param_398 = _e806;
                let _e807 = offset_4;
                param_399 = _e807;
                let _e808 = marchClouds_u0028_vf3_u003b_vf3_u003b_vf2_u003b_f1_u003b((&param_396), (&param_397), (&param_398), (&param_399));
                cloud_1 = _e808;
            }
            let _e809 = transmittance_1;
            let _e810 = cloud_1;
            let _e813 = scattered_2;
            scattered_2 = (_e813 + (_e810.xyz * _e809));
            let _e816 = cloud_1[3u];
            let _e817 = transmittance_1;
            transmittance_1 = (_e817 * _e816);
            let _e819 = smokeAt;
            let _e821 = span_6[1u];
            if (_e819 > _e821) {
                let _e823 = air;
                let _e826 = air[3u];
                let _e827 = cloud_1;
                let _e830 = (_e823.xyz + (_e827.xyz * _e826));
                let _e832 = air[3u];
                let _e834 = cloud_1[3u];
                air = vec4<f32>(_e830.x, _e830.y, _e830.z, (_e832 * _e834));
            }
        }
    }
    glow_3 = vec3<f32>(0f, 0f, 0f);
    let _e843 = unnamed.weatherData[21i][0u];
    let _e847 = unnamed.weatherData[21i][1u];
    if ((_e843 + _e847) > 0f) {
        let _e853 = unnamed_1.fogMatrices[0i][0];
        let _e858 = size_11[0u];
        let _e861 = hit_1[3u];
        let _e863 = dist_2;
        pixelAngle_1 = ((2f * length(_e853.xyz)) / (f32(_e858) * max((abs(_e861) * _e863), 0.00000000000000000001f)));
        let _e868 = eye_13;
        param_400 = _e868;
        let _e869 = ray_21;
        param_401 = _e869;
        let _e870 = dist_2;
        param_402 = _e870;
        let _e871 = time_4;
        param_403 = _e871;
        let _e872 = l_5;
        param_404 = _e872;
        let _e873 = tile_5;
        param_405 = _e873;
        let _e874 = clouds_3;
        param_406 = _e874;
        let _e875 = clearing_1;
        param_407 = _e875;
        let _e876 = limit_9;
        param_408 = _e876;
        let _e877 = pixelAngle_1;
        param_409 = _e877;
        let _e878 = precipitation_u0028_vf3_u003b_vf3_u003b_f1_u003b_f1_u003b_vf3_u003b_vi2_u003b_b1_u003b_f1_u003b_f1_u003b_f1_u003b_vf3_u003b((&param_400), (&param_401), (&param_402), (&param_403), (&param_404), (&param_405), (&param_406), (&param_407), (&param_408), (&param_409), (&param_410));
        let _e879 = param_410;
        glow_3 = _e879;
        flakes = _e878;
        let _e880 = scattered_2;
        let _e882 = flakes[3u];
        let _e885 = flakes;
        scattered_2 = ((_e880 * (1f - _e882)) + _e885.xyz);
        let _e889 = flakes[3u];
        let _e891 = transmittance_1;
        transmittance_1 = (_e891 * (1f - _e889));
        let _e893 = air;
        let _e896 = flakes[3u];
        let _e899 = flakes;
        let _e901 = ((_e893.xyz * (1f - _e896)) + _e899.xyz);
        let _e903 = air[3u];
        let _e905 = flakes[3u];
        air = vec4<f32>(_e901.x, _e901.y, _e901.z, (_e903 * (1f - _e905)));
        let _e915 = unnamed_1.fogData[1i][3u];
        let _e916 = glow_3;
        glow_3 = (_e916 * _e915);
    }
    let _e918 = scattered_2;
    let _e922 = unnamed_1.fogData[1i][3u];
    radiance_1 = (_e918 * _e922);
    let _e924 = air;
    let _e929 = unnamed_1.fogData[1i][3u];
    nearer = (_e924.xyz * _e929);
    let _e932 = smoke_1[3u];
    open_2 = (1f - _e932);
    let _e937 = unnamed_1.fogData[4i][3u];
    if (_e937 > 0.5f) {
        let _e939 = radiance_1;
        let _e940 = open_2;
        let _e942 = nearer;
        let _e944 = smoke_1[3u];
        let _e947 = smoke_1;
        let _e950 = air[3u];
        let _e953 = glow_3;
        let _e957 = clamp(((((_e939 * _e940) + (_e942 * _e944)) + (_e947.xyz * _e950)) + _e953), vec3(0f), vec3(65504f));
        let _e958 = transmittance_1;
        let _e959 = open_2;
        pixel = vec4<f32>(_e957.x, _e957.y, _e957.z, (_e958 * _e959));
        return;
    }
    let _e965 = transmittance_1;
    coverage_1 = (1f - _e965);
    let _e967 = radiance_1;
    param_411 = _e967;
    let _e968 = coverage_1;
    param_412 = _e968;
    let _e969 = fogDisplay_u0028_vf3_u003b_f1_u003b((&param_411), (&param_412));
    display = _e969;
    let _e970 = display;
    let _e971 = offset_4;
    let _e974 = coverage_1;
    display = max((_e970 + vec3((((_e971 - 0.5f) / 255f) * _e974))), vec3(0f));
    let _e983 = unnamed_1.fogData[48i][3u];
    if (i32(_e983) > 0i) {
        let _e986 = display;
        let _e987 = open_2;
        let _e990 = air[3u];
        let _e992 = nearer;
        param_413 = _e992;
        param_414 = (1f - _e990);
        let _e993 = fogDisplay_u0028_vf3_u003b_f1_u003b((&param_413), (&param_414));
        let _e995 = smoke_1[3u];
        let _e998 = smoke_1;
        let _e1001 = air[3u];
        display = (((_e986 * _e987) + (_e993 * _e995)) + (_e998.xyz * _e1001));
    }
    let _e1004 = glow_3;
    param_415 = _e1004;
    let _e1005 = linearToSrgb_u0028_vf3_u003b((&param_415));
    added = (_e1005 * 0.5f);
    let _e1008 = added[0u];
    let _e1010 = added[1u];
    let _e1012 = added[2u];
    veil = min(_e1008, min(_e1010, _e1012));
    let _e1015 = display;
    let _e1016 = veil;
    let _e1019 = added;
    let _e1020 = ((_e1015 * (1f - _e1016)) + _e1019);
    let _e1021 = transmittance_1;
    let _e1022 = open_2;
    let _e1024 = veil;
    pixel = vec4<f32>(_e1020.x, _e1020.y, _e1020.z, ((_e1021 * _e1022) * (1f - _e1024)));
    return;
}

@fragment
fn main(@builtin(position) gl_FragCoord: vec4<f32>) -> @location(0) vec4<f32> {
    gl_FragCoord_1 = gl_FragCoord;
    main_1();
    let _e3 = pixel;
    return _e3;
}
