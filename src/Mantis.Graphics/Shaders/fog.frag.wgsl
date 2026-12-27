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
    let _e285 = (*c);
    (*c) = clamp(_e285, vec3(0f), vec3(1f));
    let _e289 = (*c);
    let _e294 = (*c);
    let _e296 = (*c);
    return select(((pow(_e289, vec3<f32>(0.41666666f, 0.41666666f, 0.41666666f)) * 1.055f) - vec3(0.055f)), (_e294 * 12.92f), (_e296 <= vec3<f32>(0.0031308f, 0.0031308f, 0.0031308f)));
}

fn fogDisplay_u0028_vf3_u003b_f1_u003b(radiance: ptr<function, vec3<f32>>, coverage: ptr<function, f32>) -> vec3<f32> {
    var local: vec3<f32>;
    var param: vec3<f32>;

    let _e288 = (*coverage);
    if (_e288 > 0.00001f) {
        let _e290 = (*radiance);
        let _e291 = (*coverage);
        param = (_e290 / vec3(_e291));
        let _e294 = linearToSrgb_u0028_vf3_u003b((&param));
        let _e295 = (*coverage);
        local = (_e294 * _e295);
    } else {
        local = vec3<f32>(0f, 0f, 0f);
    }
    let _e297 = local;
    return _e297;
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

    let _e299 = (*layer)[1u];
    let _e300 = (_e299 <= 0f);
    phi_426_ = _e300;
    if !(_e300) {
        let _e303 = (*map)[3u];
        phi_426_ = (_e303 <= 0f);
    }
    let _e306 = phi_426_;
    phi_434_ = _e306;
    if !(_e306) {
        let _e309 = (*l)[1u];
        phi_434_ = (_e309 <= 0.01f);
    }
    let _e312 = phi_434_;
    if _e312 {
        return 1f;
    }
    let _e314 = (*p)[1u];
    let _e316 = (*layer)[0u];
    let _e319 = (*layer)[1u];
    h = max(((_e314 - _e316) / _e319), 0f);
    let _e322 = h;
    if (_e322 >= 1f) {
        return 1f;
    }
    let _e324 = (*p);
    let _e326 = (*l);
    let _e329 = (*layer)[0u];
    let _e331 = (*p)[1u];
    let _e334 = (*l)[1u];
    let _e338 = (*layer);
    let _e342 = (*map)[0u];
    at = ((((_e324.xz + (_e326.xz * ((_e329 - _e331) / _e334))) - _e338.zw) * _e342) - vec2(0.5f));
    let _e346 = at;
    side = abs(((_e346 / vec2(127.5f)) - vec2(1f)));
    let _e353 = side[0u];
    let _e355 = side[1u];
    inside = (1f - smoothstep(0.85f, 0.99f, max(_e353, _e355)));
    let _e360 = (*map)[2u];
    light = _e360;
    let _e361 = inside;
    if (_e361 > 0f) {
        let _e363 = at;
        let _e366 = (*map)[1u];
        texel = (vec2<i32>(_e363) + vec2<i32>(i32(_e366), 0i));
        let _e370 = at;
        f = fract(_e370);
        let _e372 = texel;
        let _e373 = textureLoad(localLightDataTexture, _e372, 0i);
        let _e374 = texel;
        let _e376 = textureLoad(localLightDataTexture, (_e374 + vec2<i32>(1i, 0i)), 0i);
        let _e378 = f[0u];
        let _e381 = texel;
        let _e383 = textureLoad(localLightDataTexture, (_e381 + vec2<i32>(0i, 1i)), 0i);
        let _e384 = texel;
        let _e386 = textureLoad(localLightDataTexture, (_e384 + vec2<i32>(1i, 1i)), 0i);
        let _e388 = f[0u];
        let _e392 = f[1u];
        depth = mix(mix(_e373, _e376, vec4(_e378)), mix(_e383, _e386, vec4(_e388)), vec4(_e392));
        let _e395 = h;
        part = i32((4f * _e395));
        let _e398 = light;
        let _e399 = part;
        let _e401 = depth[_e399];
        let _e402 = part;
        if (_e402 < 3i) {
            let _e404 = part;
            let _e407 = depth[(_e404 + 1i)];
            local_1 = _e407;
        } else {
            local_1 = 0f;
        }
        let _e408 = local_1;
        let _e409 = h;
        let _e415 = inside;
        light = mix(_e398, exp(-(mix(_e401, _e408, fract((4f * _e409))))), _e415);
    }
    let _e417 = light;
    let _e419 = (*map)[3u];
    return mix(1f, _e417, _e419);
}

fn smokePass_u0028_vf4_u003b_vf4_u003b_f1_u003b(smokeNear: ptr<function, vec4<f32>>, smokeFar: ptr<function, vec4<f32>>, at_1: ptr<function, f32>) -> f32 {
    var k: i32;
    var before: f32;
    var local_2: f32;
    var local_3: f32;
    var smokeAfter: f32;
    var local_4: f32;

    let _e293 = (*at_1);
    (*at_1) = clamp(_e293, 0f, 8f);
    let _e295 = (*at_1);
    k = min(i32(_e295), 7i);
    let _e298 = k;
    if (_e298 == 0i) {
        local_2 = 0f;
    } else {
        let _e300 = k;
        if (_e300 <= 4i) {
            let _e302 = k;
            let _e305 = (*smokeNear)[(_e302 - 1i)];
            local_3 = _e305;
        } else {
            let _e306 = k;
            let _e309 = (*smokeFar)[(_e306 - 5i)];
            local_3 = _e309;
        }
        let _e310 = local_3;
        local_2 = _e310;
    }
    let _e311 = local_2;
    before = _e311;
    let _e312 = k;
    if (_e312 < 4i) {
        let _e314 = k;
        let _e316 = (*smokeNear)[_e314];
        local_4 = _e316;
    } else {
        let _e317 = k;
        let _e320 = (*smokeFar)[(_e317 - 4i)];
        local_4 = _e320;
    }
    let _e321 = local_4;
    smokeAfter = _e321;
    let _e322 = before;
    let _e323 = smokeAfter;
    let _e324 = (*at_1);
    let _e325 = k;
    return exp(-(mix(_e322, _e323, (_e324 - f32(_e325)))));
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
        let _e306 = unnamed.smokeMap[3i][2u];
        phi_1499_ = (_e306 < 0.5f);
    }
    let _e309 = phi_1499_;
    if _e309 {
        return 1f;
    }
    let _e312 = unnamed.smokeMap[2i];
    let _e313 = (*p_1);
    at_2 = dot(_e312, vec4<f32>(_e313.x, _e313.y, _e313.z, 1f));
    let _e321 = unnamed.smokeMap[0i];
    let _e322 = (*p_1);
    let _e330 = unnamed.smokeMap[1i];
    let _e331 = (*p_1);
    uv = vec2<f32>(dot(_e321, vec4<f32>(_e322.x, _e322.y, _e322.z, 1f)), dot(_e330, vec4<f32>(_e331.x, _e331.y, _e331.z, 1f)));
    let _e338 = at_2;
    let _e339 = (_e338 <= 0f);
    phi_1538_ = _e339;
    if !(_e339) {
        let _e341 = uv;
        phi_1538_ = any((_e341 < vec2<f32>(0f, 0f)));
    }
    let _e345 = phi_1538_;
    phi_1549_ = _e345;
    if !(_e345) {
        let _e347 = uv;
        let _e351 = unnamed.smokeMap[3i][1u];
        phi_1549_ = any((_e347 >= vec2((_e351 - 1f))));
    }
    let _e357 = phi_1549_;
    if _e357 {
        return 1f;
    }
    let _e358 = uv;
    a = vec2<i32>(_e358);
    side_1 = vec2<i32>(2i, 1i);
    let _e363 = unnamed.smokeMap[3i][0u];
    let _e366 = a;
    let _e367 = side_1;
    corner = (vec2<i32>(i32(_e363), 0i) + (_e366 * _e367));
    let _e370 = uv;
    let _e371 = a;
    f_1 = (_e370 - vec2<f32>(_e371));
    smokeNear_1 = vec4<f32>(0f, 0f, 0f, 0f);
    smokeFar_1 = vec4<f32>(0f, 0f, 0f, 0f);
    n = 0i;
    loop {
        let _e374 = n;
        if (_e374 < 4i) {
            let _e376 = n;
            let _e378 = n;
            smokeStep = vec2<i32>((_e376 & 1i), (_e378 >> u32(1i)));
            let _e382 = corner;
            let _e383 = smokeStep;
            let _e384 = side_1;
            texel_1 = (_e382 + (_e383 * _e384));
            let _e388 = smokeStep[0u];
            if (_e388 == 1i) {
                let _e391 = f_1[0u];
                local_5 = _e391;
            } else {
                let _e393 = f_1[0u];
                local_5 = (1f - _e393);
            }
            let _e395 = local_5;
            let _e397 = smokeStep[1u];
            if (_e397 == 1i) {
                let _e400 = f_1[1u];
                local_6 = _e400;
            } else {
                let _e402 = f_1[1u];
                local_6 = (1f - _e402);
            }
            let _e404 = local_6;
            share = (_e395 * _e404);
            let _e406 = share;
            let _e407 = texel_1;
            let _e408 = textureLoad(localLightDataTexture, _e407, 0i);
            let _e410 = smokeNear_1;
            smokeNear_1 = (_e410 + (_e408 * _e406));
            let _e412 = share;
            let _e413 = texel_1;
            let _e415 = textureLoad(localLightDataTexture, (_e413 + vec2<i32>(1i, 0i)), 0i);
            let _e417 = smokeFar_1;
            smokeFar_1 = (_e417 + (_e415 * _e412));
            continue;
        } else {
            break;
        }
        continuing {
            let _e419 = n;
            n = (_e419 + 1i);
        }
    }
    let _e421 = smokeNear_1;
    param_1 = _e421;
    let _e422 = smokeFar_1;
    param_2 = _e422;
    let _e423 = at_2;
    param_3 = _e423;
    let _e424 = smokePass_u0028_vf4_u003b_vf4_u003b_f1_u003b((&param_1), (&param_2), (&param_3));
    return _e424;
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

    let _e296 = unnamed.cascadeView[3u];
    count = i32(_e296);
    let _e298 = count;
    if (_e298 == 0i) {
        let _e302 = unnamed_1.fogMatrices[1i];
        let _e303 = (*p_2);
        c_1 = (_e302 * vec4<f32>(_e303.x, _e303.y, _e303.z, 1f));
        let _e309 = c_1;
        let _e312 = c_1[3u];
        q = (_e309.xyz / vec3(_e312));
        let _e315 = q;
        uv_1 = ((_e315.xy * 0.5f) + vec2(0.5f));
        let _e321 = uv_1[1u];
        uv_1[1u] = (1f - _e321);
        let _e324 = uv_1;
        let _e326 = any((_e324 < vec2<f32>(0f, 0f)));
        phi_1253_ = _e326;
        if !(_e326) {
            let _e328 = uv_1;
            phi_1253_ = any((_e328 > vec2<f32>(1f, 1f)));
        }
        let _e332 = phi_1253_;
        phi_1260_ = _e332;
        if !(_e332) {
            let _e335 = q[2u];
            phi_1260_ = (_e335 > 1f);
        }
        let _e338 = phi_1260_;
        if _e338 {
            return 1f;
        }
        let _e340 = q[2u];
        let _e342 = uv_1;
        let _e343 = textureSampleLevel(shadowMapTexture, shadowMapSampler, _e342, 0f);
        return step((_e340 - 0.0015f), _e343.x);
    }
    let _e346 = (*p_2);
    let _e349 = unnamed_1.fogData[0i];
    let _e353 = unnamed.cascadeView;
    depth_1 = dot((_e346 - _e349.xyz), _e353.xyz);
    i = 0i;
    loop {
        let _e356 = i;
        if (_e356 < 4i) {
            let _e358 = i;
            let _e359 = count;
            if (_e358 >= _e359) {
                break;
            }
            let _e361 = depth_1;
            let _e362 = i;
            let _e365 = unnamed.cascadeSplits[_e362];
            if (_e361 > _e365) {
                continue;
            }
            let _e367 = i;
            let _e370 = unnamed.cascadeMatrices[_e367];
            let _e371 = (*p_2);
            c_2 = (_e370 * vec4<f32>(_e371.x, _e371.y, _e371.z, 1f));
            let _e377 = c_2;
            uv_2 = ((_e377.xy * 0.5f) + vec2(0.5f));
            let _e383 = uv_2[1u];
            uv_2[1u] = (1f - _e383);
            let _e386 = uv_2;
            let _e388 = any((_e386 < vec2<f32>(0f, 0f)));
            phi_1339_ = _e388;
            if !(_e388) {
                let _e390 = uv_2;
                phi_1339_ = any((_e390 > vec2<f32>(1f, 1f)));
            }
            let _e394 = phi_1339_;
            phi_1346_ = _e394;
            if !(_e394) {
                let _e397 = c_2[2u];
                phi_1346_ = (_e397 > 1f);
            }
            let _e400 = phi_1346_;
            if _e400 {
                return 1f;
            }
            let _e402 = c_2[2u];
            let _e403 = i;
            let _e406 = unnamed.cascadeTexels[_e403];
            let _e408 = i;
            let _e411 = unnamed.cascadeDepths[_e408];
            z = (_e402 - ((1.5f * _e406) / _e411));
            let _e414 = z;
            let _e415 = i;
            let _e418 = uv_2[0u];
            let _e420 = count;
            let _e424 = uv_2[1u];
            let _e426 = textureSampleLevel(shadowMapTexture, shadowMapSampler, vec2<f32>(((f32(_e415) + _e418) / f32(_e420)), _e424), 0f);
            return step(_e414, _e426.x);
        } else {
            break;
        }
        continuing {
            let _e429 = i;
            i = (_e429 + 1i);
        }
    }
    return 1f;
}

fn pointFace_u0028_vf3_u003b(ray: ptr<function, vec3<f32>>) -> i32 {
    var a_1: vec3<f32>;
    var phi_1905_: bool;

    let _e286 = (*ray);
    a_1 = abs(_e286);
    let _e289 = a_1[0u];
    let _e291 = a_1[1u];
    let _e292 = (_e289 >= _e291);
    phi_1905_ = _e292;
    if _e292 {
        let _e294 = a_1[0u];
        let _e296 = a_1[2u];
        phi_1905_ = (_e294 >= _e296);
    }
    let _e299 = phi_1905_;
    if _e299 {
        let _e301 = (*ray)[0u];
        return select(1i, 0i, (_e301 >= 0f));
    }
    let _e305 = a_1[1u];
    let _e307 = a_1[2u];
    if (_e305 >= _e307) {
        let _e310 = (*ray)[1u];
        return select(3i, 2i, (_e310 >= 0f));
    }
    let _e314 = (*ray)[2u];
    return select(5i, 4i, (_e314 >= 0f));
}

fn lightTexel_u0028_i1_u003b(index: ptr<function, i32>) -> vec4<f32> {
    let _e285 = (*index);
    let _e287 = (*index);
    let _e291 = textureLoad(localLightDataTexture, vec2<i32>((_e285 & 255i), (_e287 >> u32(8i))), 0i);
    return _e291;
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

    let _e312 = unnamed.localLights[1i][3u];
    let _e314 = (*i_1);
    let _e318 = unnamed.localLights[0i][0u];
    smokeMore = (i32(_e312) + (3i * (_e314 - i32(_e318))));
    let _e323 = (*ray_1);
    let _e325 = smokeMore;
    param_4 = (_e325 + 1i);
    let _e327 = lightTexel_u0028_i1_u003b((&param_4));
    let _e330 = smokeMore;
    param_5 = (_e330 + 2i);
    let _e332 = lightTexel_u0028_i1_u003b((&param_5));
    at_3 = ((length(_e323) - _e327.w) * _e332.w);
    let _e335 = at_3;
    if (_e335 <= 0f) {
        return 1f;
    }
    let _e337 = (*ray_1);
    let _e339 = (*ray_1)[0u];
    let _e342 = (*ray_1)[1u];
    let _e346 = (*ray_1)[2u];
    o = (_e337 / vec3(max(((abs(_e339) + abs(_e342)) + abs(_e346)), 0.000000001f)));
    let _e353 = o[2u];
    if (_e353 >= 0f) {
        let _e355 = o;
        local_7 = _e355.xy;
    } else {
        let _e357 = o;
        let _e363 = o[0u];
        let _e367 = o[1u];
        local_7 = ((vec2(1f) - abs(_e357.yx)) * vec2<f32>(select(-1f, 1f, (_e363 >= 0f)), select(-1f, 1f, (_e367 >= 0f))));
    }
    let _e372 = local_7;
    q_1 = _e372;
    let _e373 = q_1;
    uv_3 = ((((_e373 * 0.5f) + vec2(0.5f)) * 64f) - vec2(0.5f));
    let _e380 = uv_3;
    first = floor(_e380);
    let _e382 = uv_3;
    let _e383 = first;
    f_2 = (_e382 - _e383);
    let _e388 = unnamed.smokeMap[3i][0u];
    let _e390 = (*smokeSlot);
    let _e403 = unnamed.smokeMap[3i][1u];
    let _e405 = (*smokeSlot);
    origin = vec2<i32>((i32(_e388) + (128i * (_e390 - (i32(floor((f32(_e390) / f32(2i)))) * 2i)))), (i32(_e403) + (64i * (_e405 / 2i))));
    smokeNear_2 = vec4<f32>(0f, 0f, 0f, 0f);
    smokeFar_2 = vec4<f32>(0f, 0f, 0f, 0f);
    n_1 = 0i;
    loop {
        let _e410 = n_1;
        if (_e410 < 4i) {
            let _e412 = n_1;
            let _e414 = n_1;
            smokeStep_1 = vec2<i32>((_e412 & 1i), (_e414 >> u32(1i)));
            let _e418 = first;
            let _e420 = smokeStep_1;
            texel_2 = (vec2<i32>(_e418) + _e420);
            let _e423 = smokeStep_1[0u];
            if (_e423 == 1i) {
                let _e426 = f_2[0u];
                local_8 = _e426;
            } else {
                let _e428 = f_2[0u];
                local_8 = (1f - _e428);
            }
            let _e430 = local_8;
            let _e432 = smokeStep_1[1u];
            if (_e432 == 1i) {
                let _e435 = f_2[1u];
                local_9 = _e435;
            } else {
                let _e437 = f_2[1u];
                local_9 = (1f - _e437);
            }
            let _e439 = local_9;
            share_1 = (_e430 * _e439);
            let _e442 = texel_2[0u];
            let _e443 = (_e442 < 0i);
            phi_1822_ = _e443;
            if !(_e443) {
                let _e446 = texel_2[0u];
                phi_1822_ = (_e446 > 63i);
            }
            let _e449 = phi_1822_;
            if _e449 {
                let _e451 = texel_2[0u];
                let _e454 = texel_2[1u];
                texel_2 = vec2<i32>(clamp(_e451, 0i, 63i), (63i - _e454));
            }
            let _e458 = texel_2[1u];
            let _e459 = (_e458 < 0i);
            phi_1841_ = _e459;
            if !(_e459) {
                let _e462 = texel_2[1u];
                phi_1841_ = (_e462 > 63i);
            }
            let _e465 = phi_1841_;
            if _e465 {
                let _e467 = texel_2[0u];
                let _e470 = texel_2[1u];
                texel_2 = vec2<i32>((63i - _e467), clamp(_e470, 0i, 63i));
            }
            let _e473 = origin;
            let _e474 = texel_2;
            texel_2 = (_e473 + (clamp(_e474, vec2<i32>(0i, 0i), vec2<i32>(63i, 63i)) * vec2<i32>(2i, 1i)));
            let _e478 = share_1;
            let _e479 = texel_2;
            let _e480 = textureLoad(localLightDataTexture, _e479, 0i);
            let _e482 = smokeNear_2;
            smokeNear_2 = (_e482 + (_e480 * _e478));
            let _e484 = share_1;
            let _e485 = texel_2;
            let _e487 = textureLoad(localLightDataTexture, (_e485 + vec2<i32>(1i, 0i)), 0i);
            let _e489 = smokeFar_2;
            smokeFar_2 = (_e489 + (_e487 * _e484));
            continue;
        } else {
            break;
        }
        continuing {
            let _e491 = n_1;
            n_1 = (_e491 + 1i);
        }
    }
    let _e493 = smokeNear_2;
    param_6 = _e493;
    let _e494 = smokeFar_2;
    param_7 = _e494;
    let _e495 = at_3;
    param_8 = _e495;
    let _e496 = smokePass_u0028_vf4_u003b_vf4_u003b_f1_u003b((&param_6), (&param_7), (&param_8));
    return _e496;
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

    let _e315 = (*kind);
    if (abs((_e315 - 0.5f)) > 1f) {
        let _e322 = unnamed.localLights[1i][3u];
        let _e324 = (*i_2);
        let _e328 = unnamed.localLights[0i][0u];
        param_9 = (i32(_e322) + (3i * (_e324 - i32(_e328))));
        let _e333 = lightTexel_u0028_i1_u003b((&param_9));
        local_10 = _e333;
    } else {
        local_10 = vec4<f32>(0f, 0f, 0f, 0f);
    }
    let _e334 = local_10;
    more = _e334;
    phi_1960_ = NO_SMOKE_SHADOWS;
    if !(NO_SMOKE_SHADOWS) {
        let _e337 = more[3u];
        phi_1960_ = (_e337 <= 0.5f);
    }
    let _e340 = phi_1960_;
    if _e340 {
        local_11 = 1f;
    } else {
        let _e342 = more[3u];
        let _e345 = (*p_3);
        let _e346 = (*position);
        let _e348 = (*i_2);
        param_10 = _e348;
        param_11 = (i32(_e342) - 1i);
        param_12 = (_e345 - _e346);
        let _e349 = smokeLamp_u0028_i1_u003b_i1_u003b_vf3_u003b((&param_10), (&param_11), (&param_12));
        local_11 = _e349;
    }
    let _e350 = local_11;
    seen = _e350;
    let _e351 = (*setting);
    if (_e351 <= 0.5f) {
        let _e353 = seen;
        return _e353;
    }
    let _e354 = textureDimensions(localShadowMapTexture, 0i);
    size = vec2<i32>(_e354);
    let _e357 = size[0u];
    edge = (_e357 / 6i);
    let _e359 = (*setting);
    slot = (i32(_e359) - 1i);
    let _e363 = size[1u];
    let _e364 = edge;
    rows = (_e363 / _e364);
    let _e366 = (*kind);
    let _e367 = (_e366 > 0.5f);
    phi_2013_ = _e367;
    if _e367 {
        let _e369 = more[2u];
        phi_2013_ = (_e369 <= 0f);
    }
    let _e372 = phi_2013_;
    if _e372 {
        local_12 = 0i;
    } else {
        let _e373 = (*p_3);
        let _e374 = (*position);
        param_13 = (_e373 - _e374);
        let _e376 = pointFace_u0028_vf3_u003b((&param_13));
        local_12 = _e376;
    }
    let _e377 = local_12;
    face = _e377;
    let _e378 = slot;
    let _e379 = rows;
    let _e381 = face;
    let _e383 = slot;
    let _e384 = rows;
    cell = vec2<i32>(((_e378 / _e379) + _e381), (_e383 - (i32(floor((f32(_e383) / f32(_e384)))) * _e384)));
    let _e396 = unnamed.localLights[0i][0u];
    let _e400 = cell[1u];
    let _e403 = cell[0u];
    at_4 = ((4i * i32(_e396)) + (4i * ((6i * _e400) + _e403)));
    let _e407 = at_4;
    param_14 = _e407;
    let _e408 = lightTexel_u0028_i1_u003b((&param_14));
    let _e409 = at_4;
    param_15 = (_e409 + 1i);
    let _e411 = lightTexel_u0028_i1_u003b((&param_15));
    let _e412 = at_4;
    param_16 = (_e412 + 2i);
    let _e414 = lightTexel_u0028_i1_u003b((&param_16));
    let _e415 = at_4;
    param_17 = (_e415 + 3i);
    let _e417 = lightTexel_u0028_i1_u003b((&param_17));
    let _e439 = (*p_3);
    clip = (mat4x4<f32>(vec4<f32>(_e408.x, _e408.y, _e408.z, _e408.w), vec4<f32>(_e411.x, _e411.y, _e411.z, _e411.w), vec4<f32>(_e414.x, _e414.y, _e414.z, _e414.w), vec4<f32>(_e417.x, _e417.y, _e417.z, _e417.w)) * vec4<f32>(_e439.x, _e439.y, _e439.z, 1f));
    let _e446 = clip[3u];
    if (_e446 <= 0f) {
        let _e448 = seen;
        return _e448;
    }
    let _e449 = clip;
    let _e452 = clip[3u];
    q_2 = (_e449.xyz / vec3(_e452));
    let _e456 = q_2[2u];
    let _e457 = (_e456 < 0f);
    phi_2113_ = _e457;
    if !(_e457) {
        let _e460 = q_2[2u];
        phi_2113_ = (_e460 > 1f);
    }
    let _e463 = phi_2113_;
    phi_2124_ = _e463;
    if !(_e463) {
        let _e465 = q_2;
        phi_2124_ = any((abs(_e465.xy) > vec2<f32>(1.00001f, 1.00001f)));
    }
    let _e471 = phi_2124_;
    if _e471 {
        let _e472 = seen;
        return _e472;
    }
    let _e473 = q_2;
    uv_4 = ((_e473.xy * 0.5f) + vec2(0.5f));
    let _e479 = uv_4[1u];
    uv_4[1u] = (1f - _e479);
    let _e482 = uv_4;
    let _e483 = edge;
    let _e487 = edge;
    texel_3 = clamp(vec2<i32>((_e482 * f32(_e483))), vec2<i32>(0i, 0i), vec2((_e487 - 1i)));
    let _e492 = q_2[2u];
    let _e493 = edge;
    let _e494 = cell;
    let _e497 = texel_3;
    let _e499 = textureLoad(localShadowMapTexture, ((vec2(_e493) * _e494) + _e497), 0i);
    lit = step(_e492, _e499.x);
    let _e502 = seen;
    let _e503 = lit;
    let _e504 = (*setting);
    return (_e502 * mix(_e503, 1f, fract(_e504)));
}

fn phase_u0028_f1_u003b_f1_u003b(g: ptr<function, f32>, c_3: ptr<function, f32>) -> f32 {
    var d: f32;

    let _e287 = (*g);
    let _e288 = (*g);
    let _e291 = (*g);
    let _e293 = (*c_3);
    d = ((1f + (_e287 * _e288)) - ((2f * _e291) * _e293));
    let _e296 = (*g);
    let _e297 = (*g);
    let _e300 = d;
    let _e302 = d;
    return ((1f - (_e296 * _e297)) / ((12.566371f * _e300) * sqrt(_e302)));
}

fn areaPhase_u0028_f1_u003b_vf3_u003b_vf3_u003b(g_1: ptr<function, f32>, ray_2: ptr<function, vec3<f32>>, mean: ptr<function, vec3<f32>>) -> f32 {
    var even: f32;
    var param_18: f32;
    var param_19: f32;

    let _e290 = (*mean);
    even = length(_e290);
    let _e292 = (*g_1);
    let _e293 = even;
    let _e295 = (*ray_2);
    let _e296 = (*mean);
    let _e299 = even;
    param_18 = (_e292 * _e293);
    param_19 = (-(dot(_e295, _e296)) / max(_e299, 0.000001f));
    let _e302 = phase_u0028_f1_u003b_f1_u003b((&param_18), (&param_19));
    return _e302;
}

fn areaEdge_u0028_vf3_u003b_vf3_u003b(a_2: ptr<function, vec3<f32>>, b: ptr<function, vec3<f32>>) -> vec3<f32> {
    var across: vec3<f32>;
    var sine: f32;
    var local_13: vec3<f32>;

    let _e289 = (*a_2);
    let _e290 = (*b);
    across = cross(_e289, _e290);
    let _e292 = across;
    sine = length(_e292);
    let _e294 = sine;
    if (_e294 > 0.0000001f) {
        let _e296 = across;
        let _e297 = sine;
        let _e298 = (*a_2);
        let _e299 = (*b);
        let _e303 = sine;
        local_13 = (_e296 * ((0.5f * atan2(_e297, dot(_e298, _e299))) / _e303));
    } else {
        local_13 = vec3<f32>(0f, 0f, 0f);
    }
    let _e306 = local_13;
    return _e306;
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

    let _e314 = (*axis);
    let _e315 = (*offset);
    ahead = dot(_e314, _e315);
    let _e317 = (*offset);
    let _e318 = (*offset);
    d2_ = dot(_e317, _e318);
    let _e320 = ahead;
    if (_e320 <= 0.00001f) {
        return vec4<f32>(0f, 0f, 0f, 0f);
    }
    let _e322 = (*side_2);
    wide = length(_e322);
    let _e324 = (*rise);
    tall = length(_e324);
    let _e326 = d2_;
    let _e327 = wide;
    let _e328 = wide;
    let _e330 = tall;
    let _e331 = tall;
    if (_e326 > (400f * max((_e327 * _e328), (_e330 * _e331)))) {
        let _e336 = (*offset);
        let _e337 = ahead;
        let _e338 = d2_;
        let _e344 = d2_;
        return (vec4<f32>(_e336.x, _e336.y, _e336.z, (_e337 / _e338)) * inverseSqrt(_e344));
    }
    let _e347 = (*offset);
    let _e348 = (*side_2);
    let _e350 = wide;
    x = (dot(_e347, _e348) / _e350);
    let _e352 = (*offset);
    let _e353 = (*rise);
    let _e355 = tall;
    y = (dot(_e352, _e353) / _e355);
    let _e357 = x;
    let _e358 = wide;
    let _e360 = x;
    let _e361 = wide;
    u = vec2<f32>((_e357 - _e358), (_e360 + _e361));
    let _e364 = y;
    let _e365 = tall;
    let _e367 = y;
    let _e368 = tall;
    v = vec2<f32>((_e364 - _e365), (_e367 + _e368));
    let _e371 = u;
    across_1 = _e371.xyxy;
    let _e373 = v;
    up = _e373.xxyy;
    let _e375 = across_1;
    let _e376 = up;
    let _e378 = ahead;
    let _e379 = across_1;
    let _e380 = across_1;
    let _e382 = up;
    let _e383 = up;
    let _e386 = ahead;
    let _e387 = ahead;
    corner_1 = atan(((_e375 * _e376) / (sqrt((((_e379 * _e380) + (_e382 * _e383)) + vec4((_e386 * _e387)))) * _e378)));
    let _e396 = corner_1[0u];
    let _e398 = corner_1[1u];
    let _e401 = corner_1[2u];
    let _e404 = corner_1[3u];
    angle = max((((_e396 - _e398) - _e401) + _e404), 0.000000001f);
    let _e407 = (*offset);
    let _e408 = (*side_2);
    let _e410 = (*rise);
    a_3 = normalize(((_e407 - _e408) - _e410));
    let _e413 = (*offset);
    let _e414 = (*side_2);
    let _e416 = (*rise);
    b_1 = normalize(((_e413 + _e414) - _e416));
    let _e419 = (*offset);
    let _e420 = (*side_2);
    let _e422 = (*rise);
    c_4 = normalize(((_e419 + _e420) + _e422));
    let _e425 = (*offset);
    let _e426 = (*side_2);
    let _e428 = (*rise);
    d_1 = normalize(((_e425 - _e426) + _e428));
    let _e431 = a_3;
    param_20 = _e431;
    let _e432 = b_1;
    param_21 = _e432;
    let _e433 = areaEdge_u0028_vf3_u003b_vf3_u003b((&param_20), (&param_21));
    let _e434 = b_1;
    param_22 = _e434;
    let _e435 = c_4;
    param_23 = _e435;
    let _e436 = areaEdge_u0028_vf3_u003b_vf3_u003b((&param_22), (&param_23));
    let _e438 = c_4;
    param_24 = _e438;
    let _e439 = d_1;
    param_25 = _e439;
    let _e440 = areaEdge_u0028_vf3_u003b_vf3_u003b((&param_24), (&param_25));
    let _e442 = d_1;
    param_26 = _e442;
    let _e443 = a_3;
    param_27 = _e443;
    let _e444 = areaEdge_u0028_vf3_u003b_vf3_u003b((&param_26), (&param_27));
    flow = (((_e433 + _e436) + _e440) + _e444);
    let _e446 = flow;
    let _e447 = (*axis);
    let _e451 = flow;
    flow = (_e451 * select(1f, -1f, (dot(_e446, _e447) < 0f)));
    let _e453 = flow;
    let _e454 = angle;
    let _e455 = flow;
    let _e459 = (_e453 / vec3(max(_e454, length(_e455))));
    let _e460 = angle;
    let _e461 = (*size_1);
    return vec4<f32>(_e459.x, _e459.y, _e459.z, min((_e460 / _e461), 100f));
}

fn ownFalloff_u0028_i1_u003b_f1_u003b_f1_u003b(i_3: ptr<function, i32>, kind_1: ptr<function, f32>, d2_1: ptr<function, f32>) -> f32 {
    var power: f32;
    var param_28: i32;
    var local_14: f32;

    let _e290 = (*kind_1);
    if (abs((_e290 - 0.5f)) < 1f) {
        return 1f;
    }
    let _e297 = unnamed.localLights[1i][3u];
    let _e299 = (*i_3);
    let _e303 = unnamed.localLights[0i][0u];
    param_28 = (i32(_e297) + (3i * (_e299 - i32(_e303))));
    let _e308 = lightTexel_u0028_i1_u003b((&param_28));
    power = _e308.y;
    let _e310 = power;
    if (_e310 == 0f) {
        local_14 = 1f;
    } else {
        let _e312 = (*d2_1);
        let _e314 = power;
        local_14 = pow(max(_e312, 0.0001f), _e314);
    }
    let _e316 = local_14;
    return _e316;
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

    let _e353 = unnamed.localLights[0i][0u];
    if (_e353 < 0.5f) {
        return vec3<f32>(0f, 0f, 0f);
    }
    let _e357 = unnamed.localLights[1i];
    grid = _e357;
    let _e360 = unnamed.localLights[2i];
    slices = _e360;
    let _e361 = (*range);
    let _e363 = slices[0u];
    if (_e361 <= _e363) {
        local_15 = 0i;
    } else {
        let _e365 = (*range);
        let _e367 = slices[0u];
        let _e371 = slices[1u];
        local_15 = i32(floor((log((_e365 / _e367)) * _e371)));
    }
    let _e375 = local_15;
    slice = _e375;
    let _e376 = slice;
    let _e378 = grid[2u];
    if (_e376 >= i32(_e378)) {
        return vec3<f32>(0f, 0f, 0f);
    }
    let _e381 = slice;
    let _e383 = grid[1u];
    let _e387 = (*tile)[1u];
    let _e390 = grid[0u];
    let _e394 = (*tile)[0u];
    cluster = ((((_e381 * i32(_e383)) + _e387) * i32(_e390)) + _e394);
    let _e397 = grid[3u];
    let _e399 = cluster;
    param_29 = (i32(_e397) + (_e399 / 2i));
    let _e402 = lightTexel_u0028_i1_u003b((&param_29));
    ranges = _e402;
    let _e403 = cluster;
    if ((_e403 & 1i) == 0i) {
        let _e406 = ranges;
        local_16 = _e406.xy;
    } else {
        let _e408 = ranges;
        local_16 = _e408.zw;
    }
    let _e410 = local_16;
    entry = _e410;
    let _e412 = entry[0u];
    first_1 = i32(_e412);
    let _e415 = entry[1u];
    count_1 = i32(_e415);
    sum = vec3<f32>(0f, 0f, 0f);
    k_1 = 0i;
    loop {
        let _e417 = k_1;
        let _e418 = count_1;
        if (_e417 < _e418) {
            let _e420 = first_1;
            let _e421 = k_1;
            item = (_e420 + _e421);
            let _e424 = slices[2u];
            let _e426 = item;
            param_30 = (i32(_e424) + (_e426 / 4i));
            let _e429 = lightTexel_u0028_i1_u003b((&param_30));
            let _e430 = item;
            let _e431 = (_e430 & 3i);
            i_4 = i32(select(select(select(_e429[0i], _e429[1i], (1i == _e431)), _e429[2i], (2i == _e431)), _e429[3i], (3i == _e431)));
            let _e447 = i_4;
            param_31 = (4i * _e447);
            let _e449 = lightTexel_u0028_i1_u003b((&param_31));
            source = _e449;
            let _e450 = i_4;
            param_32 = ((4i * _e450) + 1i);
            let _e453 = lightTexel_u0028_i1_u003b((&param_32));
            intensity = _e453;
            let _e454 = source;
            let _e456 = (*p_4);
            delta = (_e454.xyz - _e456);
            let _e458 = delta;
            let _e459 = delta;
            d2_2 = dot(_e458, _e459);
            let _e462 = source[3u];
            let _e464 = source[3u];
            r2_ = (_e462 * _e464);
            let _e466 = d2_2;
            let _e468 = d2_2;
            let _e469 = r2_;
            if ((_e466 <= 0.00000000000000000001f) || (_e468 >= _e469)) {
                continue;
            }
            let _e472 = delta;
            let _e473 = d2_2;
            toward = (_e472 * inverseSqrt(_e473));
            scattered = 0f;
            let _e476 = d2_2;
            let _e477 = r2_;
            ratio = (_e476 / _e477);
            let _e479 = ratio;
            let _e480 = ratio;
            cutoff = max(0f, (1f - (_e479 * _e480)));
            let _e484 = cutoff;
            let _e485 = cutoff;
            let _e487 = d2_2;
            let _e490 = i_4;
            param_33 = _e490;
            let _e492 = intensity[3u];
            param_34 = _e492;
            let _e493 = d2_2;
            param_35 = _e493;
            let _e494 = ownFalloff_u0028_i1_u003b_f1_u003b_f1_u003b((&param_33), (&param_34), (&param_35));
            attenuation = (((_e484 * _e485) / max(_e487, 0.01f)) * _e494);
            let _e496 = i_4;
            param_36 = ((4i * _e496) + 3i);
            let _e499 = lightTexel_u0028_i1_u003b((&param_36));
            settings = _e499;
            let _e501 = grid[3u];
            let _e503 = i_4;
            let _e507 = unnamed.localLights[0i][0u];
            more_1 = (i32(_e501) + (3i * (_e503 - i32(_e507))));
            let _e513 = intensity[3u];
            if (_e513 > 1.5f) {
                let _e515 = more_1;
                param_37 = _e515;
                let _e516 = lightTexel_u0028_i1_u003b((&param_37));
                local_17 = _e516.z;
            } else {
                local_17 = 0f;
            }
            let _e518 = local_17;
            size_2 = _e518;
            let _e519 = size_2;
            if (_e519 > 0f) {
                let _e521 = i_4;
                param_38 = ((4i * _e521) + 2i);
                let _e524 = lightTexel_u0028_i1_u003b((&param_38));
                axis_1 = _e524.xyz;
                let _e526 = delta;
                let _e528 = more_1;
                param_39 = (_e528 + 1i);
                let _e530 = lightTexel_u0028_i1_u003b((&param_39));
                let _e531 = more_1;
                param_40 = (_e531 + 2i);
                let _e533 = lightTexel_u0028_i1_u003b((&param_40));
                param_41 = -(_e526);
                let _e534 = axis_1;
                param_42 = _e534;
                param_43 = _e530.xyz;
                param_44 = _e533.xyz;
                let _e537 = size_2;
                param_45 = _e537;
                let _e538 = areaGlow_u0028_vf3_u003b_vf3_u003b_vf3_u003b_vf3_u003b_f1_u003b((&param_41), (&param_42), (&param_43), (&param_44), (&param_45));
                glow = _e538;
                let _e540 = glow[3u];
                if (_e540 <= 0f) {
                    continue;
                }
                let _e542 = d2_2;
                let _e545 = glow[3u];
                let _e547 = attenuation;
                attenuation = (_e547 * (max(_e542, 0.01f) * _e545));
                let _e549 = (*g_2);
                param_46 = _e549;
                let _e550 = (*ray_3);
                param_47 = _e550;
                let _e551 = glow;
                param_48 = _e551.xyz;
                let _e553 = areaPhase_u0028_f1_u003b_vf3_u003b_vf3_u003b((&param_46), (&param_47), (&param_48));
                scattered = _e553;
            } else {
                let _e555 = intensity[3u];
                if (_e555 > 0.5f) {
                    let _e557 = i_4;
                    param_49 = ((4i * _e557) + 2i);
                    let _e560 = lightTexel_u0028_i1_u003b((&param_49));
                    cone = _e560;
                    let _e561 = cone;
                    let _e563 = toward;
                    angle_1 = dot(_e561.xyz, -(_e563));
                    let _e566 = angle_1;
                    let _e568 = cone[3u];
                    if (_e566 <= _e568) {
                        continue;
                    }
                    let _e571 = settings[0u];
                    let _e573 = cone[3u];
                    if (_e571 > _e573) {
                        let _e576 = cone[3u];
                        let _e578 = settings[0u];
                        let _e579 = angle_1;
                        let _e581 = attenuation;
                        attenuation = (_e581 * smoothstep(_e576, _e578, _e579));
                    }
                }
            }
            let _e584 = settings[2u];
            let _e585 = size_2;
            if (_e585 > 0f) {
                let _e587 = scattered;
                local_18 = _e587;
            } else {
                let _e588 = (*ray_3);
                let _e589 = toward;
                let _e591 = (*g_2);
                param_50 = _e591;
                param_51 = dot(_e588, _e589);
                let _e592 = phase_u0028_f1_u003b_f1_u003b((&param_50), (&param_51));
                local_18 = _e592;
            }
            let _e593 = local_18;
            let _e595 = attenuation;
            attenuation = (_e595 * (_e584 * _e593));
            let _e597 = attenuation;
            let _e598 = (_e597 > 0f);
            phi_2801_ = _e598;
            if _e598 {
                let _e600 = settings[1u];
                phi_2801_ = (_e600 > 0.5f);
            }
            let _e603 = phi_2801_;
            if _e603 {
                let _e604 = i_4;
                param_52 = _e604;
                let _e606 = settings[1u];
                param_53 = _e606;
                let _e608 = intensity[3u];
                param_54 = _e608;
                let _e609 = source;
                param_55 = _e609.xyz;
                let _e611 = (*p_4);
                param_56 = _e611;
                let _e612 = lampVisibility_u0028_i1_u003b_f1_u003b_f1_u003b_vf3_u003b_vf3_u003b((&param_52), (&param_53), (&param_54), (&param_55), (&param_56));
                let _e613 = attenuation;
                attenuation = (_e613 * _e612);
            }
            let _e615 = intensity;
            let _e617 = attenuation;
            let _e619 = sum;
            sum = (_e619 + (_e615.xyz * _e617));
            continue;
        } else {
            break;
        }
        continuing {
            let _e621 = k_1;
            k_1 = (_e621 + 1i);
        }
    }
    let _e623 = sum;
    return _e623;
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

    let _e307 = unnamed_1.fogData[5i];
    let _e313 = unnamed.weatherData[1i][2u];
    let _e316 = unnamed.weatherData[3i];
    sky = ((_e307.xyz * 3.1415927f) + (_e316.xyz * _e313));
    let _e323 = unnamed_1.fogData[4i][1u];
    if (_e323 > 0f) {
        let _e328 = unnamed_1.fogData[4i][1u];
        let _e330 = (*p_5);
        param_57 = _e330;
        let _e331 = (*t);
        param_58 = _e331;
        let _e332 = (*tile_1);
        param_59 = _e332;
        let _e333 = (*ray_4);
        param_60 = _e333;
        param_61 = 0f;
        let _e334 = localScatter_u0028_vf3_u003b_f1_u003b_vi2_u003b_vf3_u003b_f1_u003b((&param_57), (&param_58), (&param_59), (&param_60), (&param_61));
        let _e336 = sky;
        sky = (_e336 + (_e334 * (_e328 * 4f)));
    }
    let _e339 = (*l_1)[1u];
    lit_1 = (0.5f * max(_e339, 0f));
    let _e342 = lit_1;
    if (_e342 > 0f) {
        let _e344 = (*p_5);
        param_62 = _e344;
        let _e345 = sunShadow_u0028_vf3_u003b((&param_62));
        let _e346 = (*p_5);
        param_63 = _e346;
        let _e347 = smokeSun_u0028_vf3_u003b((&param_63));
        let _e349 = lit_1;
        lit_1 = (_e349 * (_e345 * _e347));
    }
    let _e351 = (*clouds);
    let _e352 = lit_1;
    if (_e351 && (_e352 > 0f)) {
        let _e355 = (*p_5);
        param_64 = _e355;
        let _e356 = (*l_1);
        param_65 = _e356;
        let _e358 = unnamed.cloudLayer;
        param_66 = _e358;
        let _e360 = unnamed.cloudMap;
        param_67 = _e360;
        let _e361 = cloudShadow_u0028_vf3_u003b_vf3_u003b_vf4_u003b_vf4_u003b((&param_64), (&param_65), (&param_66), (&param_67));
        let _e362 = lit_1;
        lit_1 = (_e362 * _e361);
    }
    let _e366 = unnamed.weatherData[20i];
    let _e368 = sky;
    let _e369 = (*sun);
    let _e370 = lit_1;
    let _e374 = unnamed_1.fogData[48i];
    return (_e366.xyz * (_e368 + (_e374.xyz * (_e369 * _e370))));
}

fn rainHeight_u0028_vi2_u003b_i1_u003b(at_5: ptr<function, vec2<i32>>, layer_1: ptr<function, i32>) -> f32 {
    var side_3: i32;

    let _e290 = unnamed.rainMap[2i][1u];
    side_3 = i32(_e290);
    let _e292 = side_3;
    let _e294 = (*at_5);
    (*at_5) = (_e294 & vec2((_e292 - 1i)));
    let _e297 = (*layer_1);
    let _e298 = side_3;
    let _e304 = (*at_5)[0u];
    let _e309 = (*at_5)[1u];
    let _e311 = textureLoad(localLightDataTexture, vec2<i32>(((256i + (_e297 * (_e298 >> u32(2i)))) + (_e304 >> u32(2i))), _e309), 0i);
    let _e313 = (*at_5)[0u];
    let _e314 = (_e313 & 3i);
    return select(select(select(_e311[0i], _e311[1i], (1i == _e314)), _e311[2i], (2i == _e314)), _e311[3i], (3i == _e314));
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

    let _e305 = (*layer_2);
    if (_e305 == 0i) {
        let _e310 = unnamed.rainMap[2i][2u];
        local_19 = _e310;
    } else {
        let _e314 = unnamed.rainMap[2i][3u];
        local_19 = _e314;
    }
    let _e315 = local_19;
    if (_e315 < 0.5f) {
        return 0f;
    }
    let _e317 = (*layer_2);
    let _e320 = unnamed.rainMap[_e317];
    window = _e320;
    let _e321 = (*p_6);
    let _e323 = window;
    let _e326 = (*p_6)[1u];
    let _e332 = unnamed.rainMap[2i][0u];
    let _e335 = (*n_2);
    at_6 = ((((_e321.xz + (_e323.zw * _e326)) / vec2(_e332)) + (_e335.xz * 1.5f)) - vec2(0.5f));
    let _e342 = (*p_6)[1u];
    let _e346 = unnamed.rainMap[2i][0u];
    let _e349 = (*n_2)[1u];
    height = (_e342 + ((1.5f * _e346) * _e349));
    let _e352 = at_6;
    first_2 = floor(_e352);
    let _e354 = first_2;
    let _e355 = window;
    inside_1 = (_e354 - _e355.xy);
    let _e358 = inside_1;
    let _e360 = any((_e358 < vec2<f32>(0f, 0f)));
    phi_835_ = _e360;
    if !(_e360) {
        let _e362 = inside_1;
        let _e366 = unnamed.rainMap[2i][1u];
        phi_835_ = any((_e362 >= vec2((_e366 - 1f))));
    }
    let _e372 = phi_835_;
    if _e372 {
        return 0f;
    }
    let _e373 = first_2;
    texel_4 = vec2<i32>(_e373);
    let _e375 = at_6;
    let _e376 = first_2;
    f_3 = (_e375 - _e376);
    let _e378 = texel_4;
    param_68 = _e378;
    let _e379 = (*layer_2);
    param_69 = _e379;
    let _e380 = rainHeight_u0028_vi2_u003b_i1_u003b((&param_68), (&param_69));
    let _e381 = texel_4;
    param_70 = (_e381 + vec2<i32>(1i, 0i));
    let _e383 = (*layer_2);
    param_71 = _e383;
    let _e384 = rainHeight_u0028_vi2_u003b_i1_u003b((&param_70), (&param_71));
    let _e385 = texel_4;
    param_72 = (_e385 + vec2<i32>(0i, 1i));
    let _e387 = (*layer_2);
    param_73 = _e387;
    let _e388 = rainHeight_u0028_vi2_u003b_i1_u003b((&param_72), (&param_73));
    let _e389 = texel_4;
    param_74 = (_e389 + vec2<i32>(1i, 1i));
    let _e391 = (*layer_2);
    param_75 = _e391;
    let _e392 = rainHeight_u0028_vi2_u003b_i1_u003b((&param_74), (&param_75));
    above = vec4<f32>(_e380, _e384, _e388, _e392);
    let _e394 = above;
    let _e395 = height;
    covered = select(vec4<f32>(0f, 0f, 0f, 0f), vec4<f32>(1f, 1f, 1f, 1f), (_e394 > vec4(_e395)));
    let _e400 = covered[0u];
    let _e402 = covered[1u];
    let _e404 = f_3[0u];
    let _e407 = covered[2u];
    let _e409 = covered[3u];
    let _e411 = f_3[0u];
    let _e414 = f_3[1u];
    return mix(mix(_e400, _e402, _e404), mix(_e407, _e409, _e411), _e414);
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

    let _e298 = unnamed.weatherData[1i][3u];
    count_2 = i32(_e298);
    let _e302 = unnamed.weatherData[2i];
    let _e307 = unnamed.weatherData[3i][3u];
    slant = (_e302.xy / vec2(max(_e307, 0.001f)));
    cover = 0f;
    i_5 = 0i;
    loop {
        let _e311 = i_5;
        if (_e311 < 8i) {
            let _e313 = i_5;
            let _e314 = count_2;
            if (_e313 >= _e314) {
                break;
            }
            let _e316 = i_5;
            let _e321 = unnamed.weatherData[(4i + (2i * _e316))];
            lo = _e321.xyz;
            let _e323 = i_5;
            let _e328 = unnamed.weatherData[(5i + (2i * _e323))];
            hi = _e328.xyz;
            let _e331 = lo[1u];
            let _e333 = (*p_7)[1u];
            h_1 = (_e331 - _e333);
            let _e335 = h_1;
            if (_e335 < 0f) {
                continue;
            }
            let _e337 = (*p_7);
            let _e339 = slant;
            let _e340 = h_1;
            q_3 = (_e337.xz - (_e339 * _e340));
            let _e344 = q_3[0u];
            let _e346 = lo[0u];
            let _e349 = hi[0u];
            let _e351 = q_3[0u];
            let _e355 = q_3[1u];
            let _e357 = lo[2u];
            let _e360 = hi[2u];
            let _e362 = q_3[1u];
            inside_2 = min(min((_e344 - _e346), (_e349 - _e351)), min((_e355 - _e357), (_e360 - _e362)));
            let _e366 = h_1;
            edge_1 = (0.08f + (0.03f * _e366));
            let _e369 = cover;
            let _e370 = edge_1;
            let _e372 = edge_1;
            let _e373 = inside_2;
            cover = max(_e369, smoothstep(-(_e370), _e372, _e373));
            continue;
        } else {
            break;
        }
        continuing {
            let _e376 = i_5;
            i_5 = (_e376 + 1i);
        }
    }
    let _e378 = cover;
    return _e378;
}

fn airCover_u0028_vf3_u003b_i1_u003b(p_8: ptr<function, vec3<f32>>, layer_3: ptr<function, i32>) -> f32 {
    var param_76: vec3<f32>;
    var param_77: vec3<f32>;
    var param_78: vec3<f32>;
    var param_79: i32;

    let _e290 = (*p_8);
    param_76 = _e290;
    let _e291 = shelterCover_u0028_vf3_u003b((&param_76));
    let _e292 = (*p_8);
    param_77 = _e292;
    param_78 = vec3<f32>(0f, 1f, 0f);
    let _e293 = (*layer_3);
    param_79 = _e293;
    let _e294 = mapCover_u0028_vf3_u003b_vf3_u003b_i1_u003b((&param_77), (&param_78), (&param_79));
    return max(_e291, _e294);
}

fn hash21_u0028_vf2_u003b(p_9: ptr<function, vec2<f32>>) -> f32 {
    var a_4: vec3<f32>;

    let _e286 = (*p_9);
    a_4 = fract((_e286.xyx * vec3<f32>(0.1031f, 0.103f, 0.0973f)));
    let _e290 = a_4;
    let _e291 = a_4;
    let _e296 = a_4;
    a_4 = (_e296 + vec3(dot(_e290, (_e291.yzx + vec3(33.33f)))));
    let _e300 = a_4[0u];
    let _e302 = a_4[1u];
    let _e305 = a_4[2u];
    return fract(((_e300 + _e302) * _e305));
}

fn noise2_u0028_vf2_u003b(p_10: ptr<function, vec2<f32>>) -> f32 {
    var q_4: vec2<f32>;
    var f_4: vec2<f32>;
    var param_80: vec2<f32>;
    var param_81: vec2<f32>;
    var param_82: vec2<f32>;
    var param_83: vec2<f32>;

    let _e291 = (*p_10);
    q_4 = floor(_e291);
    let _e293 = (*p_10);
    f_4 = fract(_e293);
    let _e295 = f_4;
    let _e296 = f_4;
    let _e298 = f_4;
    f_4 = ((_e295 * _e296) * (vec2(3f) - (_e298 * 2f)));
    let _e303 = q_4;
    param_80 = _e303;
    let _e304 = hash21_u0028_vf2_u003b((&param_80));
    let _e305 = q_4;
    param_81 = (_e305 + vec2<f32>(1f, 0f));
    let _e307 = hash21_u0028_vf2_u003b((&param_81));
    let _e309 = f_4[0u];
    let _e311 = q_4;
    param_82 = (_e311 + vec2<f32>(0f, 1f));
    let _e313 = hash21_u0028_vf2_u003b((&param_82));
    let _e314 = q_4;
    param_83 = (_e314 + vec2<f32>(1f, 1f));
    let _e316 = hash21_u0028_vf2_u003b((&param_83));
    let _e318 = f_4[0u];
    let _e321 = f_4[1u];
    return mix(mix(_e304, _e307, _e309), mix(_e313, _e316, _e318), _e321);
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
    let _e390 = unnamed.weatherData[21i][0u];
    rain = _e390;
    let _e394 = unnamed.weatherData[21i][1u];
    snow = _e394;
    let _e398 = unnamed.weatherData[21i][2u];
    heavy = min((fract(_e398) * 1.001f), 1f);
    let _e405 = unnamed.weatherData[21i][2u];
    deep = (floor(_e405) / 16f);
    let _e411 = unnamed.weatherData[21i][3u];
    varied = (_e411 - (floor((_e411 / 2f)) * 2f));
    let _e419 = unnamed.weatherData[21i][3u];
    painted = (floor((_e419 / 2f)) / 16f);
    let _e423 = (*ray_5);
    let _e425 = (*ray_5);
    flat2_ = dot(_e423.xz, _e425.xz);
    let _e428 = rain;
    let _e429 = snow;
    let _e432 = flat2_;
    if (((_e428 + _e429) <= 0f) || (_e432 < 0.0001f)) {
        return vec4<f32>(0f, 0f, 0f, 0f);
    }
    let _e435 = flat2_;
    flatLength = sqrt(_e435);
    let _e438 = (*ray_5)[2u];
    let _e440 = (*ray_5)[0u];
    angle_2 = atan2(_e438, _e440);
    let _e443 = (*ray_5)[2u];
    let _e446 = (*ray_5)[0u];
    let _e448 = flatLength;
    tangent = (vec2<f32>(-(_e443), _e446) / vec2(_e448));
    sum_1 = vec3<f32>(0f, 0f, 0f);
    covered_1 = 0f;
    let _e451 = painted;
    layers = select(6i, 5i, (_e451 > 0f));
    layer_4 = 0i;
    loop {
        let _e454 = layer_4;
        let _e455 = layers;
        if (_e454 < _e455) {
            let _e457 = layer_4;
            radius = (1.5f * exp2(f32(_e457)));
            let _e461 = radius;
            let _e462 = flatLength;
            t_1 = (_e461 / _e462);
            let _e464 = t_1;
            let _e465 = (*dist);
            if (_e464 >= _e465) {
                break;
            }
            let _e467 = (*eye);
            let _e468 = (*ray_5);
            let _e469 = t_1;
            p_11 = (_e467 + (_e468 * _e469));
            let _e472 = angle_2;
            let _e473 = radius;
            u_1 = (_e472 * _e473);
            let _e475 = layer_4;
            seed = (f32(_e475) * 13.7f);
            let _e479 = p_11[1u];
            let _e481 = (*eye)[1u];
            let _e485 = unnamed.weatherData[2i];
            let _e487 = tangent;
            lean = ((_e479 - _e481) * dot(_e485.xy, _e487));
            let _e491 = p_11[1u];
            let _e493 = (*eye)[1u];
            let _e497 = unnamed.weatherData[2i];
            let _e499 = (*ray_5);
            let _e503 = flatLength;
            let _e504 = radius;
            turn = (((_e491 - _e493) * dot(_e497.xy, _e499.xz)) / (_e503 * _e504));
            let _e507 = covered_1;
            let _e509 = (*clearing);
            let _e511 = t_1;
            let _e512 = (*limit);
            seen_1 = ((1f - _e507) * pow(max(_e509, 0.000001f), min((_e511 / _e512), 1f)));
            let _e517 = rain;
            if (_e517 > 0f) {
                let _e519 = painted;
                height_1 = mix(1.2f, 3.4f, _e519);
                let _e521 = layer_4;
                off = (f32(_e521) / 5f);
                let _e524 = heavy;
                let _e527 = off;
                let _e529 = deep;
                let _e531 = painted;
                streak = mix(mix((0.5f + (0.55f * _e524)), mix(0.24f, 0.85f, _e527), _e529), 2.1f, _e531);
                let _e533 = radius;
                let _e535 = deep;
                let _e537 = radius;
                let _e540 = painted;
                let _e544 = heavy;
                around = floor(((6.2831855f * _e533) / (((0.09f + (mix(0.02f, 0.014f, _e535) * _e537)) * (1f + (2.4f * _e540))) / (1f + (0.8f * _e544)))));
                let _e550 = radius;
                let _e552 = around;
                width = ((6.2831855f * _e550) / _e552);
                let _e554 = u_1;
                let _e555 = lean;
                let _e558 = width;
                x_1 = ((_e554 + (_e555 / 9f)) / _e558);
                let _e560 = x_1;
                let _e561 = floor(_e560);
                let _e562 = around;
                column = (_e561 - (floor((_e561 / _e562)) * _e562));
                let _e568 = p_11[1u];
                let _e569 = (*time_1);
                let _e572 = height_1;
                let _e574 = column;
                let _e575 = seed;
                param_84 = vec2<f32>(_e574, (_e575 + 5.3f));
                let _e578 = hash21_u0028_vf2_u003b((&param_84));
                y_1 = (((_e568 + (9f * _e569)) / _e572) + _e578);
                let _e580 = column;
                let _e581 = y_1;
                let _e584 = seed;
                cell_1 = (vec2<f32>(_e580, floor(_e581)) + vec2(_e584));
                let _e587 = angle_2;
                let _e589 = (*time_1);
                let _e592 = seed;
                let _e597 = angle_2;
                let _e599 = (*time_1);
                let _e602 = seed;
                curtain = ((0.5f + (0.28f * sin((((2f * _e587) + (0.5f * _e589)) + _e592)))) + (0.22f * sin((((5f * _e597) - (0.8f * _e599)) + (2f * _e602)))));
                let _e608 = (*ray_5);
                let _e611 = flatLength;
                let _e614 = (*time_1);
                let _e616 = seed;
                let _e620 = p_11[1u];
                let _e622 = (*time_1);
                let _e625 = seed;
                param_85 = (((_e608.xz * 2.6f) / vec2(_e611)) + vec2<f32>(((0.35f * _e614) + (3f * _e616)), (((0.22f * _e620) + (1.1f * _e622)) + _e625)));
                let _e629 = noise2_u0028_vf2_u003b((&param_85));
                let _e632 = painted;
                group = mix(1f, (2.4f * smoothstep(0.38f, 0.72f, _e629)), _e632);
                let _e634 = cell_1;
                param_86 = _e634;
                let _e635 = hash21_u0028_vf2_u003b((&param_86));
                let _e636 = rain;
                let _e637 = group;
                let _e639 = curtain;
                let _e642 = off;
                let _e645 = deep;
                if (_e635 < ((_e636 * _e637) * mix(1f, mix(0.55f, (0.5f + (0.8f * _e639)), smoothstep(0f, 0.6f, _e642)), _e645))) {
                    let _e649 = radius;
                    let _e652 = heavy;
                    let _e656 = radius;
                    let _e659 = deep;
                    let _e661 = painted;
                    let _e662 = cell_1;
                    param_87 = (_e662 + vec2(17.3f));
                    let _e665 = hash21_u0028_vf2_u003b((&param_87));
                    real = (mix(((0.0015f + (0.0005f * _e649)) * (1f + (0.5f * _e652))), (0.0017f + (0.0006f * _e656)), _e659) * (1f + (_e661 * (1.6f + (3.4f * _e665)))));
                    let _e671 = real;
                    let _e672 = (*pixelAngle);
                    let _e673 = t_1;
                    let _e676 = width;
                    drawn = min(max(_e671, (_e672 * _e673)), (0.2f * _e676));
                    let _e679 = x_1;
                    let _e682 = cell_1;
                    param_88 = (_e682 + vec2(3.1f));
                    let _e685 = hash21_u0028_vf2_u003b((&param_88));
                    let _e689 = width;
                    let _e691 = drawn;
                    across_2 = ((abs(((fract(_e679) - 0.2f) - (0.6f * _e685))) * _e689) / _e691);
                    let _e693 = streak;
                    let _e694 = cell_1;
                    param_89 = (_e694 + vec2(5.9f));
                    let _e697 = hash21_u0028_vf2_u003b((&param_89));
                    let _e700 = deep;
                    long = (_e693 * mix(1f, (0.6f + (0.8f * _e697)), _e700));
                    let _e703 = y_1;
                    let _e705 = cell_1;
                    param_90 = (_e705 + vec2(7.7f));
                    let _e708 = hash21_u0028_vf2_u003b((&param_90));
                    let _e709 = long;
                    let _e710 = height_1;
                    let _e715 = height_1;
                    let _e717 = long;
                    along = (((fract(_e703) - (_e708 * (1f - (_e709 / _e710)))) * _e715) / _e717);
                    let _e719 = across_2;
                    let _e722 = along;
                    let _e724 = along;
                    let _e729 = real;
                    let _e730 = drawn;
                    a_5 = ((max((1f - _e719), 0f) * clamp(((5f * _e722) * (1f - _e724)), 0f, 1f)) * min((_e729 / _e730), 1f));
                    let _e734 = off;
                    let _e737 = deep;
                    let _e740 = cell_1;
                    param_91 = (_e740 + vec2(11.9f));
                    let _e743 = hash21_u0028_vf2_u003b((&param_91));
                    let _e746 = radius;
                    let _e748 = (*dist);
                    let _e749 = t_1;
                    let _e753 = turn;
                    let _e759 = a_5;
                    a_5 = (_e759 * ((((0.3f * mix(1f, mix(2.4f, 0.85f, sqrt(_e734)), _e737)) * (0.5f + _e743)) * smoothstep(0f, (0.1f * _e746), (_e748 - _e749))) * smoothstep(0.1f, 0.4f, abs((1f - (_e753 / 9f))))));
                    let _e761 = a_5;
                    let _e762 = (_e761 > 0f);
                    phi_4037_ = _e762;
                    if _e762 {
                        let _e763 = p_11;
                        param_92 = _e763;
                        param_93 = 0i;
                        let _e764 = airCover_u0028_vf3_u003b_i1_u003b((&param_92), (&param_93));
                        phi_4037_ = (_e764 <= 0.5f);
                    }
                    let _e767 = phi_4037_;
                    if _e767 {
                        let _e768 = a_5;
                        let _e769 = seen_1;
                        let _e771 = p_11;
                        param_94 = _e771;
                        let _e772 = t_1;
                        param_95 = _e772;
                        let _e773 = (*ray_5);
                        param_96 = _e773;
                        let _e774 = (*l_2);
                        param_97 = _e774;
                        let _e775 = (*time_1);
                        param_98 = _e775;
                        let _e776 = (*tile_2);
                        param_99 = _e776;
                        let _e777 = (*clouds_1);
                        param_100 = _e777;
                        param_101 = 0.6f;
                        let _e778 = dropLight_u0028_vf3_u003b_f1_u003b_vf3_u003b_vf3_u003b_f1_u003b_vi2_u003b_b1_u003b_f1_u003b((&param_94), (&param_95), (&param_96), (&param_97), (&param_98), (&param_99), (&param_100), (&param_101));
                        let _e780 = (*glow_1);
                        (*glow_1) = (_e780 + (_e778 * (_e768 * _e769)));
                    }
                }
            }
            let _e782 = snow;
            let _e783 = (_e782 > 0f);
            phi_4071_ = _e783;
            if _e783 {
                let _e784 = layer_4;
                let _e785 = varied;
                phi_4071_ = (_e784 < select(4i, 6i, (_e785 > 0f)));
            }
            let _e790 = phi_4071_;
            if _e790 {
                fall = 1.4f;
                let _e791 = u_1;
                let _e792 = lean;
                let _e793 = fall;
                x_2 = (_e791 + (_e792 / _e793));
                let _e797 = p_11[1u];
                let _e798 = fall;
                let _e799 = (*time_1);
                y_2 = (_e797 + (_e798 * _e799));
                let _e802 = varied;
                let _e803 = y_2;
                let _e805 = (*time_1);
                let _e808 = seed;
                let _e812 = u_1;
                let _e814 = (*time_1);
                let _e817 = seed;
                let _e824 = x_2;
                x_2 = (_e824 + (_e802 * ((0.32f * sin((((0.9f * _e803) - (0.5f * _e805)) + _e808))) + (0.18f * sin((((1.7f * _e812) + (0.8f * _e814)) + (2f * _e817)))))));
                let _e826 = painted;
                let _e828 = radius;
                grid_1 = (0.35f * (1f + ((0.055f * _e826) * _e828)));
                let _e832 = layer_4;
                near = select(0f, 1f, (_e832 < 2i));
                let _e835 = x_2;
                let _e836 = y_2;
                let _e838 = grid_1;
                let _e842 = seed;
                cell_2 = ((floor((vec2<f32>(_e835, _e836) / vec2(_e838))) + vec2(_e842)) + vec2(41f));
                let _e847 = cell_2;
                param_102 = _e847;
                let _e848 = hash21_u0028_vf2_u003b((&param_102));
                let _e849 = snow;
                let _e850 = near;
                if (_e850 > 0f) {
                    local_20 = 0.3f;
                } else {
                    let _e852 = x_2;
                    let _e853 = y_2;
                    let _e855 = radius;
                    let _e860 = seed;
                    param_103 = ((vec2<f32>(_e852, _e853) / vec2((0.7f + (0.28f * _e855)))) + vec2(_e860));
                    let _e863 = noise2_u0028_vf2_u003b((&param_103));
                    local_20 = (2.6f * smoothstep(0.34f, 0.66f, _e863));
                }
                let _e866 = local_20;
                let _e867 = painted;
                if (_e848 < (_e849 * mix(1f, _e866, _e867))) {
                    let _e871 = x_2;
                    let _e872 = y_2;
                    let _e874 = grid_1;
                    let _e880 = cell_2;
                    param_104 = (_e880 + vec2(1.3f));
                    let _e883 = hash21_u0028_vf2_u003b((&param_104));
                    let _e884 = cell_2;
                    param_105 = (_e884 + vec2(9.1f));
                    let _e887 = hash21_u0028_vf2_u003b((&param_105));
                    let _e891 = grid_1;
                    center = (((floor((vec2<f32>(_e871, _e872) / vec2(_e874))) + vec2(0.2f)) + (vec2<f32>(_e883, _e887) * 0.6f)) * _e891);
                    let _e893 = (*time_1);
                    let _e895 = cell_2;
                    param_106 = (_e895 + vec2(4.4f));
                    let _e898 = hash21_u0028_vf2_u003b((&param_106));
                    let _e904 = center[0u];
                    center[0u] = (_e904 + (0.06f * sin(((_e893 * 1.7f) + (6.28f * _e898)))));
                    let _e907 = cell_2;
                    param_107 = (_e907 + vec2(6.2f));
                    let _e910 = hash21_u0028_vf2_u003b((&param_107));
                    other = _e910;
                    let _e911 = radius;
                    let _e914 = other;
                    let _e916 = other;
                    let _e919 = near;
                    let _e922 = varied;
                    let _e925 = varied;
                    let _e927 = (*pixelAngle);
                    let _e929 = t_1;
                    size_3 = max(((0.012f + (0.004f * _e911)) * mix(1f, ((0.3f + ((1.1f * _e914) * _e916)) + (0.35f * _e919)), _e922)), (((0.7f * _e925) * _e927) * _e929));
                    let _e932 = size_3;
                    let _e933 = grid_1;
                    let _e934 = near;
                    if (_e934 > 0f) {
                        local_21 = 0.085f;
                    } else {
                        let _e936 = other;
                        if (_e936 < 0.5f) {
                            local_22 = 0.05f;
                        } else {
                            let _e938 = other;
                            local_22 = select(0.15f, 0.09f, (_e938 < 0.86f));
                        }
                        let _e941 = local_22;
                        local_21 = _e941;
                    }
                    let _e942 = local_21;
                    let _e944 = (*pixelAngle);
                    let _e945 = t_1;
                    let _e948 = painted;
                    size_3 = mix(_e932, max((_e933 * _e942), (_e944 * _e945)), _e948);
                    let _e950 = x_2;
                    let _e951 = y_2;
                    let _e953 = center;
                    aside = (vec2<f32>(_e950, _e951) - _e953);
                    let _e955 = cell_2;
                    param_108 = (_e955 + vec2(3.7f));
                    let _e958 = hash21_u0028_vf2_u003b((&param_108));
                    let _e960 = (*time_1);
                    let _e961 = cell_2;
                    param_109 = (_e961 + vec2(8.8f));
                    let _e964 = hash21_u0028_vf2_u003b((&param_109));
                    turned = ((6.28f * _e958) + (_e960 * (_e964 - 0.5f)));
                    let _e968 = turned;
                    let _e971 = aside[0u];
                    let _e973 = turned;
                    let _e976 = aside[1u];
                    let _e979 = turned;
                    let _e982 = aside[1u];
                    let _e984 = turned;
                    let _e987 = aside[0u];
                    dab = (vec2<f32>(((cos(_e968) * _e971) + (sin(_e973) * _e976)), ((cos(_e979) * _e982) - (sin(_e984) * _e987))) * vec2<f32>(0.72f, 1.35f));
                    let _e992 = aside;
                    let _e993 = dab;
                    let _e994 = painted;
                    let _e998 = size_3;
                    r = (length(mix(_e992, _e993, vec2(_e994))) / _e998);
                    let _e1000 = near;
                    let _e1003 = varied;
                    let _e1005 = painted;
                    let _e1007 = r;
                    let _e1010 = near;
                    let _e1013 = varied;
                    let _e1015 = painted;
                    let _e1018 = turn;
                    let _e1019 = fall;
                    a_6 = (((1f - smoothstep(mix(mix(0.5f, (0.35f - (0.35f * _e1000)), _e1003), 0.8f, _e1005), 1f, _e1007)) * mix(mix(0.85f, (0.8f - (0.4f * _e1010)), _e1013), 0.9f, _e1015)) * smoothstep(0.1f, 0.4f, abs((1f - (_e1018 / _e1019)))));
                    let _e1025 = a_6;
                    let _e1026 = (_e1025 > 0f);
                    phi_4376_ = _e1026;
                    if _e1026 {
                        let _e1027 = p_11;
                        param_110 = _e1027;
                        param_111 = 1i;
                        let _e1028 = airCover_u0028_vf3_u003b_i1_u003b((&param_110), (&param_111));
                        phi_4376_ = (_e1028 <= 0.5f);
                    }
                    let _e1031 = phi_4376_;
                    if _e1031 {
                        let _e1032 = a_6;
                        let _e1033 = covered_1;
                        let _e1037 = p_11;
                        param_112 = _e1037;
                        let _e1038 = t_1;
                        param_113 = _e1038;
                        let _e1039 = (*ray_5);
                        param_114 = _e1039;
                        let _e1040 = (*l_2);
                        param_115 = _e1040;
                        let _e1041 = (*time_1);
                        param_116 = _e1041;
                        let _e1042 = (*tile_2);
                        param_117 = _e1042;
                        let _e1043 = (*clouds_1);
                        param_118 = _e1043;
                        param_119 = 1f;
                        let _e1044 = dropLight_u0028_vf3_u003b_f1_u003b_vf3_u003b_vf3_u003b_f1_u003b_vi2_u003b_b1_u003b_f1_u003b((&param_112), (&param_113), (&param_114), (&param_115), (&param_116), (&param_117), (&param_118), (&param_119));
                        let _e1046 = sum_1;
                        sum_1 = (_e1046 + (_e1044 * ((_e1032 * (1f - _e1033)) * 0.9f)));
                        let _e1048 = a_6;
                        let _e1049 = covered_1;
                        let _e1052 = covered_1;
                        covered_1 = (_e1052 + (_e1048 * (1f - _e1049)));
                    }
                }
            }
            continue;
        } else {
            break;
        }
        continuing {
            let _e1054 = layer_4;
            layer_4 = (_e1054 + 1i);
        }
    }
    let _e1056 = sum_1;
    let _e1057 = covered_1;
    return vec4<f32>(_e1056.x, _e1056.y, _e1056.z, _e1057);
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

    let _e299 = (*p_12)[1u];
    let _e303 = unnamed_1.fogData[6i][0u];
    let _e308 = unnamed_1.fogData[6i][1u];
    h_2 = ((_e299 - _e303) / _e308);
    let _e310 = h_2;
    let _e312 = h_2;
    if ((_e310 <= 0f) || (_e312 >= 1f)) {
        return vec2<f32>(0f, 0f);
    }
    let _e316 = (*p_12)[0u];
    let _e320 = unnamed_1.fogData[7i][0u];
    let _e323 = (*p_12)[1u];
    let _e327 = unnamed_1.fogData[6i][0u];
    let _e330 = (*p_12)[2u];
    let _e334 = unnamed_1.fogData[7i][1u];
    let _e340 = unnamed_1.fogData[7i][2u];
    q_5 = (vec3<f32>((_e316 - _e320), (_e323 - _e327), (_e330 - _e334)) / vec3(_e340));
    let _e343 = q_5;
    let _e345 = (_e343.xz * 0.23f);
    let _e349 = textureSampleLevel(cloudNoiseTexture, cloudNoiseSampler, vec3<f32>(_e345.x, _e345.y, 0.13f), 0f);
    let _e352 = q_5;
    let _e355 = ((mat2x2<f32>(vec2<f32>(0.8f, 0.6f), vec2<f32>(-0.6f, 0.8f)) * _e352.xz) * 0.57f);
    let _e359 = textureSampleLevel(cloudNoiseTexture, cloudNoiseSampler, vec3<f32>(_e355.x, _e355.y, 0.71f), 0f);
    field = ((0.62f * _e349.w) + (0.38f * _e359.w));
    let _e363 = field;
    let _e367 = unnamed_1.fogData[50i][0u];
    let _e372 = unnamed_1.fogData[50i][1u];
    place = clamp(((_e363 - _e367) * _e372), 0f, 1f);
    let _e375 = place;
    if (_e375 <= 0f) {
        return vec2<f32>(0f, 0f);
    }
    let _e377 = place;
    let _e381 = unnamed_1.fogData[49i][0u];
    top = (0.25f + (_e377 * mix(0.25f, 0.75f, _e381)));
    let _e385 = h_2;
    let _e386 = top;
    y_3 = (_e385 / _e386);
    let _e388 = y_3;
    if (_e388 >= 1f) {
        return vec2<f32>(0f, 0f);
    }
    let _e393 = unnamed_1.fogData[49i][0u];
    let _e395 = h_2;
    spread = (smoothstep(0.55f, 1f, _e393) * smoothstep(0.6f, 0.85f, _e395));
    let _e398 = h_2;
    let _e402 = unnamed_1.fogData[49i][0u];
    let _e407 = unnamed_1.fogData[49i][0u];
    let _e409 = q_5;
    let _e411 = (_e409.xz * 0.9f);
    let _e415 = textureSampleLevel(cloudNoiseTexture, cloudNoiseSampler, vec3<f32>(_e411.x, _e411.y, 0.37f), 0f);
    fold = (_e398 - (((0.1f * _e402) * _e407) * _e415.x));
    let _e419 = place;
    let _e421 = spread;
    let _e422 = place;
    let _e425 = y_3;
    let _e426 = y_3;
    let _e433 = unnamed_1.fogData[49i][0u];
    let _e438 = unnamed_1.fogData[49i][0u];
    let _e441 = fold;
    body = ((mix(sqrt(_e419), 1f, (_e421 * _e422)) * (1f - (_e425 * _e426))) * smoothstep(0f, (0.05f + ((0.12f * _e433) * _e438)), _e441));
    let _e444 = body;
    if (_e444 <= 0.05f) {
        return vec2<f32>(0f, 0f);
    }
    let _e449 = unnamed_1.fogData[49i][1u];
    let _e452 = q_5[1u];
    q_5[1u] = (_e452 - (0.1f * _e449));
    let _e455 = body;
    let _e456 = q_5;
    let _e458 = textureSampleLevel(cloudNoiseTexture, cloudNoiseSampler, (_e456 * 0.62f), 0f);
    left = (_e455 - (0.7f * (1f - _e458.x)));
    let _e463 = left;
    if (_e463 <= 0f) {
        return vec2<f32>(0f, 0f);
    }
    let _e465 = (*detail);
    if (_e465 > 0i) {
        let _e467 = (*detail);
        if (_e467 > 1i) {
            let _e469 = q_5;
            let _e471 = textureSampleLevel(cloudNoiseTexture, cloudNoiseSampler, (_e469 * vec3<f32>(2.3f, 2.7f, 2.3f)), 0f);
            local_23 = (1f - _e471.y);
        } else {
            local_23 = 0.45f;
        }
        let _e474 = local_23;
        let _e476 = left;
        left = (_e476 - (0.3f * _e474));
    }
    let _e481 = unnamed_1.fogData[6i][3u];
    let _e482 = left;
    let _e489 = unnamed_1.fogData[49i][0u];
    let _e492 = h_2;
    density = ((_e481 * clamp((7f * _e482), 0f, 1f)) * mix((0.6f - (0.35f * _e489)), 1f, smoothstep(0f, 0.3f, _e492)));
    let _e496 = density;
    let _e501 = unnamed_1.fogData[6i][3u];
    let _e505 = unnamed_1.fogData[6i][1u];
    let _e507 = top;
    let _e508 = h_2;
    let _e511 = place;
    return vec2<f32>(max(_e496, 0f), (((_e501 * _e505) * (_e507 - _e508)) * _e511));
}

fn cloudPhase_u0028_f1_u003b_f1_u003b(g_3: ptr<function, f32>, c_5: ptr<function, f32>) -> f32 {
    var d_2: f32;

    let _e287 = (*g_3);
    let _e288 = (*g_3);
    let _e291 = (*g_3);
    let _e293 = (*c_5);
    d_2 = ((1f + (_e287 * _e288)) - ((2f * _e291) * _e293));
    let _e296 = (*g_3);
    let _e297 = (*g_3);
    let _e300 = d_2;
    let _e302 = d_2;
    return ((1f - (_e296 * _e297)) / ((12.566371f * _e300) * sqrt(_e302)));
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

    let _e337 = unnamed_1.fogData[1i];
    let _e341 = unnamed_1.fogData[1i];
    if (dot(_e337.xyz, _e341.xyz) > 0.000000000001f) {
        let _e347 = unnamed_1.fogData[1i];
        local_24 = normalize(_e347.xyz);
    } else {
        local_24 = vec3<f32>(0f, 0f, 0f);
    }
    let _e350 = local_24;
    l_3 = _e350;
    let _e354 = unnamed_1.fogData[4i][2u];
    steps = floor((24f + (2f * _e354)));
    let _e358 = (*ray_6);
    let _e359 = l_3;
    facing = dot(_e358, _e359);
    let _e362 = l_3[1u];
    if (_e362 > 0f) {
        let _e367 = unnamed_1.fogData[4i][0u];
        let _e371 = unnamed_1.fogData[48i];
        let _e375 = l_3[1u];
        local_25 = ((_e371.xyz * (3.1415927f * _e367)) * smoothstep(0f, 0.02f, _e375));
    } else {
        local_25 = vec3<f32>(0f, 0f, 0f);
    }
    let _e378 = local_25;
    sun_1 = _e378;
    let _e380 = (*span)[1u];
    let _e382 = (*span)[0u];
    reach = (_e380 - _e382);
    let _e385 = (*span)[1u];
    let _e387 = (*span)[0u];
    let _e389 = (*span)[1u];
    ratio_1 = clamp((_e385 / max(_e387, (0.02f * _e389))), 1.01f, 50f);
    let _e395 = (*span)[0u];
    let _e396 = reach;
    let _e397 = ratio_1;
    behind = (_e395 - (_e396 / (_e397 - 1f)));
    let _e401 = ratio_1;
    let _e402 = steps;
    grow = (pow(_e401, (1f / _e402)) - 1f);
    let _e407 = (*span)[0u];
    let _e408 = (*offset_1);
    let _e410 = (*span)[0u];
    let _e411 = behind;
    let _e414 = grow;
    t_2 = (_e407 + ((_e408 * (_e410 - _e411)) * _e414));
    inside_3 = 0i;
    light_1 = vec3<f32>(0f, 0f, 0f);
    clear = 1f;
    far = 0f;
    param_120 = 0.78f;
    let _e417 = facing;
    param_121 = _e417;
    let _e418 = cloudPhase_u0028_f1_u003b_f1_u003b((&param_120), (&param_121));
    param_122 = -0.25f;
    let _e420 = facing;
    param_123 = _e420;
    let _e421 = cloudPhase_u0028_f1_u003b_f1_u003b((&param_122), (&param_123));
    param_124 = 0.4f;
    let _e424 = facing;
    param_125 = _e424;
    let _e425 = cloudPhase_u0028_f1_u003b_f1_u003b((&param_124), (&param_125));
    param_126 = -0.12f;
    let _e427 = facing;
    param_127 = _e427;
    let _e428 = cloudPhase_u0028_f1_u003b_f1_u003b((&param_126), (&param_127));
    round_ = vec3<f32>(((0.68f * _e418) + (0.32f * _e421)), ((0.68f * _e425) + (0.32f * _e428)), 0.07957747f);
    k_2 = 0i;
    loop {
        let _e432 = k_2;
        if (_e432 < 640i) {
            let _e434 = t_2;
            let _e436 = (*span)[1u];
            let _e438 = clear;
            if ((_e434 >= _e436) || (_e438 < 0.01f)) {
                break;
            }
            let _e441 = t_2;
            let _e442 = behind;
            let _e444 = grow;
            dt = ((_e441 - _e442) * _e444);
            let _e446 = (*eye_1);
            let _e447 = (*ray_6);
            let _e448 = t_2;
            p_13 = (_e446 + (_e447 * _e448));
            let _e451 = inside_3;
            if (_e451 == 0i) {
                let _e453 = p_13;
                param_128 = _e453;
                param_129 = 0i;
                let _e454 = cloudDensity_u0028_vf3_u003b_i1_u003b((&param_128), (&param_129));
                if (_e454.x <= 0f) {
                    let _e457 = dt;
                    let _e458 = t_2;
                    t_2 = (_e458 + _e457);
                } else {
                    inside_3 = 8i;
                    let _e460 = t_2;
                    let _e461 = dt;
                    let _e465 = (*span)[0u];
                    let _e466 = (*offset_1);
                    let _e468 = dt;
                    t_2 = max((_e460 - (0.75f * _e461)), (_e465 + ((_e466 * 0.25f) * _e468)));
                }
                continue;
            }
            let _e472 = dt;
            let _e475 = (*span)[1u];
            let _e476 = t_2;
            dt = min((0.25f * _e472), (_e475 - _e476));
            let _e479 = t_2;
            let _e480 = behind;
            let _e483 = grow;
            let _e485 = t_2;
            t_2 = (_e485 + ((0.25f * (_e479 - _e480)) * _e483));
            let _e487 = p_13;
            param_130 = _e487;
            param_131 = 2i;
            let _e488 = cloudDensity_u0028_vf3_u003b_i1_u003b((&param_130), (&param_131));
            here = _e488;
            let _e490 = here[0u];
            density_1 = _e490;
            let _e491 = density_1;
            if (_e491 > 0f) {
                local_26 = 8i;
            } else {
                let _e493 = inside_3;
                local_26 = (_e493 - 1i);
            }
            let _e495 = local_26;
            inside_3 = _e495;
            let _e496 = density_1;
            if (_e496 <= 0f) {
                continue;
            }
            depth_2 = 0f;
            at_7 = 0f;
            let _e501 = unnamed_1.fogData[6i][1u];
            stride = (0.035f * _e501);
            let _e504 = sun_1[0u];
            let _e506 = sun_1[1u];
            let _e509 = sun_1[2u];
            if (((_e504 + _e506) + _e509) > 0f) {
                n_3 = 0i;
                loop {
                    let _e512 = n_3;
                    if (_e512 < 6i) {
                        let _e514 = p_13;
                        let _e515 = l_3;
                        let _e516 = at_7;
                        let _e517 = stride;
                        let _e522 = n_3;
                        param_132 = (_e514 + (_e515 * (_e516 + (0.5f * _e517))));
                        param_133 = select(1i, 2i, (_e522 < 2i));
                        let _e525 = cloudDensity_u0028_vf3_u003b_i1_u003b((&param_132), (&param_133));
                        let _e527 = stride;
                        let _e529 = depth_2;
                        depth_2 = (_e529 + (_e525.x * _e527));
                        let _e531 = stride;
                        let _e532 = at_7;
                        at_7 = (_e532 + _e531);
                        let _e534 = stride;
                        stride = (_e534 * 1.75f);
                        continue;
                    } else {
                        break;
                    }
                    continuing {
                        let _e536 = n_3;
                        n_3 = (_e536 + 1i);
                    }
                }
            }
            let _e538 = depth_2;
            beam = (exp((vec3<f32>(1f, 0.3f, 0.08f) * -(_e538))) * vec3<f32>(0.8f, 0.75f, 0.55f));
            let _e543 = sun_1;
            let _e544 = beam;
            let _e545 = round_;
            lit_2 = (_e543 * dot(_e544, _e545));
            let _e550 = unnamed_1.fogData[5i];
            let _e554 = unnamed_1.fogData[52i];
            let _e558 = here[1u];
            let _e564 = lit_2;
            lit_2 = (_e564 + ((_e550.xyz + _e554.xyz) * (0.3f + (1.2f / (1f + (0.11f * _e558))))));
            let _e566 = density_1;
            let _e568 = dt;
            pass_ = exp((-(_e566) * _e568));
            let _e571 = clear;
            let _e572 = pass_;
            share_2 = (_e571 * (1f - _e572));
            let _e575 = share_2;
            let _e576 = lit_2;
            let _e578 = light_1;
            light_1 = (_e578 + (_e576 * _e575));
            let _e580 = share_2;
            let _e581 = p_13;
            let _e582 = (*eye_1);
            let _e585 = far;
            far = (_e585 + (_e580 * distance(_e581, _e582)));
            let _e587 = pass_;
            let _e588 = clear;
            clear = (_e588 * _e587);
            continue;
        } else {
            break;
        }
        continuing {
            let _e590 = k_2;
            k_2 = (_e590 + 1i);
        }
    }
    let _e592 = clear;
    cover_1 = (1f - _e592);
    let _e594 = cover_1;
    if (_e594 < 0.0001f) {
        return vec4<f32>(0f, 0f, 0f, 1f);
    }
    let _e596 = far;
    let _e597 = cover_1;
    let _e602 = unnamed_1.fogData[49i][2u];
    away = ((_e596 / _e597) / _e602);
    let _e604 = away;
    let _e606 = away;
    let _e609 = away;
    seen_2 = (exp(((-6f * _e604) * _e606)) * (1f - smoothstep(0.75f, 1f, _e609)));
    let _e613 = light_1;
    let _e614 = seen_2;
    let _e615 = (_e613 * _e614);
    let _e616 = cover_1;
    let _e617 = seen_2;
    return vec4<f32>(_e615.x, _e615.y, _e615.z, (1f - (_e616 * _e617)));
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

    let _e297 = textureDimensions(cloudImageTexture, 0i);
    size_4 = vec2<f32>(vec2<i32>(_e297));
    let _e300 = (*uv_5);
    let _e301 = size_4;
    at_8 = ((_e300 * _e301) - vec2(0.5f));
    let _e305 = at_8;
    f_5 = fract(_e305);
    let _e307 = f_5;
    let _e308 = at_8;
    at_8 = (_e308 - _e307);
    let _e310 = f_5;
    g_4 = (vec2(1f) - _e310);
    let _e313 = g_4;
    let _e314 = g_4;
    let _e316 = g_4;
    a_7 = (((_e313 * _e314) * _e316) / vec2(6f));
    let _e320 = f_5;
    let _e322 = f_5;
    let _e324 = f_5;
    b_2 = (vec2(0.6666667f) - (((_e320 * 0.5f) * _e322) * (vec2(2f) - _e324)));
    let _e330 = f_5;
    let _e331 = f_5;
    let _e333 = f_5;
    d_3 = (((_e330 * _e331) * _e333) / vec2(6f));
    let _e337 = a_7;
    let _e340 = b_2;
    let _e342 = d_3;
    c_6 = (((vec2(1f) - _e337) - _e340) - _e342);
    let _e344 = a_7;
    let _e345 = b_2;
    low = (_e344 + _e345);
    let _e347 = c_6;
    let _e348 = d_3;
    high = (_e347 + _e348);
    let _e350 = at_8;
    let _e353 = b_2;
    let _e354 = low;
    let _e357 = size_4;
    first_3 = (((_e350 - vec2(0.5f)) + (_e353 / _e354)) / _e357);
    let _e359 = at_8;
    let _e362 = d_3;
    let _e363 = high;
    let _e366 = size_4;
    second = (((_e359 + vec2(1.5f)) + (_e362 / _e363)) / _e366);
    let _e369 = low[1u];
    let _e371 = low[0u];
    let _e372 = first_3;
    let _e373 = textureSampleLevel(cloudImageTexture, cloudImageSampler, _e372, 0f);
    let _e376 = high[0u];
    let _e378 = second[0u];
    let _e380 = first_3[1u];
    let _e382 = textureSampleLevel(cloudImageTexture, cloudImageSampler, vec2<f32>(_e378, _e380), 0f);
    let _e387 = high[1u];
    let _e389 = low[0u];
    let _e391 = first_3[0u];
    let _e393 = second[1u];
    let _e395 = textureSampleLevel(cloudImageTexture, cloudImageSampler, vec2<f32>(_e391, _e393), 0f);
    let _e398 = high[0u];
    let _e399 = second;
    let _e400 = textureSampleLevel(cloudImageTexture, cloudImageSampler, _e399, 0f);
    return ((((_e373 * _e371) + (_e382 * _e376)) * _e369) + (((_e395 * _e389) + (_e400 * _e398)) * _e387));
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
    var phi_7655_: bool;
    var phi_7801_: bool;

    let _e333 = (*ray_7)[1u];
    up_1 = asin(clamp(_e333, -1f, 1f));
    let _e337 = (*ray_7)[2u];
    let _e339 = (*ray_7)[0u];
    round_1 = atan2(_e337, _e339);
    best = -1f;
    let _e341 = (*uv_6);
    middle = _e341;
    tone = vec4<f32>(0f, 0f, 0f, 0f);
    pass_1 = 1i;
    loop {
        let _e342 = pass_1;
        let _e344 = best;
        if ((_e342 >= 0i) && (_e344 < 0f)) {
            let _e350 = unnamed_1.fogData[50i][2u];
            let _e351 = pass_1;
            high_1 = (_e350 * select(1f, 1.7f, (_e351 == 0i)));
            let _e355 = up_1;
            let _e356 = high_1;
            row = floor((_e355 / _e356));
            y_4 = -1i;
            loop {
                let _e359 = y_4;
                if (_e359 <= 1i) {
                    let _e361 = row;
                    let _e362 = y_4;
                    line = (_e361 + f32(_e362));
                    let _e365 = line;
                    let _e367 = high_1;
                    level = ((_e365 + 0.5f) * _e367);
                    let _e369 = level;
                    let _e373 = high_1;
                    count_3 = max(floor(((6.2831855f * max(cos(_e369), 0.02f)) / (1.9f * _e373))), 3f);
                    let _e378 = count_3;
                    step_ = (6.2831855f / _e378);
                    let _e380 = round_1;
                    let _e382 = step_;
                    column_1 = floor(((_e380 + 3.1415927f) / _e382));
                    x_3 = -1i;
                    loop {
                        let _e385 = x_3;
                        if (_e385 <= 1i) {
                            let _e387 = column_1;
                            let _e388 = x_3;
                            let _e390 = (_e387 + f32(_e388));
                            let _e391 = count_3;
                            which = (_e390 - (floor((_e390 / _e391)) * _e391));
                            let _e396 = which;
                            let _e397 = line;
                            let _e398 = pass_1;
                            cell_3 = vec2<f32>(_e396, (_e397 + (173f * f32(_e398))));
                            let _e403 = cell_3;
                            param_134 = (_e403 + vec2(3.7f));
                            let _e406 = hash21_u0028_vf2_u003b((&param_134));
                            a_8 = _e406;
                            let _e407 = cell_3;
                            param_135 = ((_e407 * 1.7f) + vec2(91.3f));
                            let _e411 = hash21_u0028_vf2_u003b((&param_135));
                            b_3 = _e411;
                            let _e412 = cell_3;
                            param_136 = (_e412 + vec2(517.1f));
                            let _e415 = hash21_u0028_vf2_u003b((&param_136));
                            order = _e415;
                            let _e416 = order;
                            let _e417 = best;
                            let _e418 = (_e416 <= _e417);
                            phi_7655_ = _e418;
                            if !(_e418) {
                                let _e420 = pass_1;
                                let _e422 = a_8;
                                phi_7655_ = ((_e420 == 1i) && (_e422 > 0.62f));
                            }
                            let _e426 = phi_7655_;
                            if _e426 {
                                continue;
                            }
                            let _e427 = which;
                            let _e429 = a_8;
                            let _e433 = step_;
                            az = ((((_e427 + 0.5f) + (0.5f * (_e429 - 0.5f))) * _e433) - 3.1415927f);
                            let _e436 = level;
                            let _e437 = b_3;
                            let _e440 = high_1;
                            el = (_e436 + ((0.6f * (_e437 - 0.5f)) * _e440));
                            let _e443 = el;
                            let _e445 = az;
                            let _e448 = el;
                            let _e450 = el;
                            let _e452 = az;
                            let _e456 = (*ray_7);
                            to = (vec3<f32>((cos(_e443) * cos(_e445)), sin(_e448), (cos(_e450) * sin(_e452))) - _e456);
                            let _e459 = (*ray_7)[2u];
                            let _e462 = (*ray_7)[0u];
                            side_4 = normalize((vec3<f32>(-(_e459), 0f, _e462) + vec3<f32>(0.00001f, 0f, 0f)));
                            let _e466 = to;
                            let _e467 = side_4;
                            let _e469 = to;
                            let _e470 = side_4;
                            let _e471 = (*ray_7);
                            d_4 = -(vec2<f32>(dot(_e466, _e467), dot(_e469, cross(_e470, _e471))));
                            let _e476 = cell_3;
                            param_137 = (_e476 + vec2(41f));
                            let _e479 = hash21_u0028_vf2_u003b((&param_137));
                            turn_1 = (2.2f * (_e479 - 0.5f));
                            let _e482 = turn_1;
                            cs = cos(_e482);
                            let _e484 = turn_1;
                            sn = sin(_e484);
                            let _e486 = cs;
                            let _e488 = d_4[0u];
                            let _e490 = sn;
                            let _e492 = d_4[1u];
                            let _e495 = cs;
                            let _e497 = d_4[1u];
                            let _e499 = sn;
                            let _e501 = d_4[0u];
                            let _e505 = high_1;
                            d_4 = (vec2<f32>(((_e486 * _e488) + (_e490 * _e492)), ((_e495 * _e497) - (_e499 * _e501))) / (vec2<f32>(1.75f, 0.8f) * _e505));
                            let _e508 = a_8;
                            let _e512 = d_4[0u];
                            let _e515 = d_4[0u];
                            let _e519 = d_4[1u];
                            d_4[1u] = (_e519 + ((((0.22f * (_e508 - 0.5f)) * _e512) * _e515) * 4f));
                            let _e523 = d_4[1u];
                            let _e525 = a_8;
                            let _e528 = b_3;
                            param_138 = vec2<f32>(((_e523 * 6f) + (_e525 * 40f)), (_e528 * 20f));
                            let _e531 = noise2_u0028_vf2_u003b((&param_138));
                            end = (1f - (0.32f * _e531));
                            let _e535 = d_4[1u];
                            let _e538 = d_4[0u];
                            let _e541 = d_4[0u];
                            let _e544 = (abs(_e535) > (1f - ((0.35f * _e538) * _e541)));
                            phi_7801_ = _e544;
                            if !(_e544) {
                                let _e547 = d_4[0u];
                                let _e549 = end;
                                phi_7801_ = (abs(_e547) > _e549);
                            }
                            let _e552 = phi_7801_;
                            if _e552 {
                                continue;
                            }
                            let _e553 = order;
                            best = _e553;
                            let _e554 = (*uv_6);
                            let _e555 = to;
                            let _e556 = (*right);
                            let _e558 = (*right);
                            let _e559 = (*right);
                            let _e562 = to;
                            let _e563 = (*down);
                            let _e565 = (*down);
                            let _e566 = (*down);
                            middle = (_e554 + vec2<f32>((dot(_e555, _e556) / dot(_e558, _e559)), (dot(_e562, _e563) / dot(_e565, _e566))));
                            let _e571 = a_8;
                            let _e572 = b_3;
                            let _e573 = d_4;
                            tone = vec4<f32>(_e571, _e572, _e573.x, _e573.y);
                            continue;
                        } else {
                            break;
                        }
                        continuing {
                            let _e577 = x_3;
                            x_3 = (_e577 + 1i);
                        }
                    }
                    continue;
                } else {
                    break;
                }
                continuing {
                    let _e579 = y_4;
                    y_4 = (_e579 + 1i);
                }
            }
            continue;
        } else {
            break;
        }
        continuing {
            let _e581 = pass_1;
            pass_1 = (_e581 - 1i);
        }
    }
    let _e583 = middle;
    param_139 = clamp(_e583, vec2<f32>(0f, 0f), vec2<f32>(1f, 1f));
    let _e585 = cloudPicture_u0028_vf2_u003b((&param_139));
    cloud = _e585;
    let _e587 = cloud[3u];
    if (_e587 < 0f) {
        let _e589 = (*uv_6);
        param_140 = _e589;
        let _e590 = cloudPicture_u0028_vf2_u003b((&param_140));
        return _e590;
    }
    let _e591 = best;
    if (_e591 < 0f) {
        let _e593 = cloud;
        return _e593;
    }
    let _e595 = tone[3u];
    let _e598 = tone[0u];
    let _e602 = tone[2u];
    let _e605 = tone[1u];
    param_141 = vec2<f32>(((_e595 * 7f) + (_e598 * 50f)), ((_e602 * 1.4f) + (_e605 * 9f)));
    let _e609 = noise2_u0028_vf2_u003b((&param_141));
    hair = (_e609 - 0.5f);
    let _e612 = cloud[3u];
    cover_2 = (1f - _e612);
    let _e614 = cover_2;
    if (_e614 < 0.001f) {
        return vec4<f32>(0f, 0f, 0f, 1f);
    }
    let _e616 = cover_2;
    covers = smoothstep(0.22f, 0.72f, _e616);
    let _e618 = cloud;
    let _e620 = covers;
    let _e622 = cover_2;
    let _e624 = ((_e618.xyz * _e620) / vec3(_e622));
    let _e625 = covers;
    cloud = vec4<f32>(_e624.x, _e624.y, _e624.z, (1f - _e625));
    weigh = vec3<f32>(0.2126f, 0.7152f, 0.0722f);
    let _e634 = unnamed_1.fogData[4i][0u];
    let _e638 = unnamed_1.fogData[48i];
    let _e643 = unnamed_1.fogData[5i];
    let _e647 = weigh;
    full = dot(((_e638.xyz * (0.55f * _e634)) + (_e643.xyz * 1.2f)), _e647);
    let _e649 = cloud;
    let _e651 = weigh;
    let _e653 = covers;
    let _e654 = full;
    shade = (1f - smoothstep(0.25f, 0.85f, (dot(_e649.xyz, _e651) / max((_e653 * _e654), 0.000001f))));
    let _e660 = shade;
    let _e663 = cloud;
    let _e665 = (_e663.xyz * mix(vec3<f32>(1.04f, 1.01f, 0.97f), vec3<f32>(0.62f, 0.73f, 1f), vec3(_e660)));
    cloud[0u] = _e665.x;
    cloud[1u] = _e665.y;
    cloud[2u] = _e665.z;
    let _e673 = tone[0u];
    let _e677 = hair;
    let _e681 = tone[1u];
    let _e685 = cloud;
    let _e687 = (_e685.xyz * (mix(vec3<f32>(1.05f, 1f, 0.94f), vec3<f32>(0.95f, 1f, 1.06f), vec3(_e681)) * ((1f + (0.16f * (_e673 - 0.5f))) + (0.12f * _e677))));
    cloud[0u] = _e687.x;
    cloud[1u] = _e687.y;
    cloud[2u] = _e687.z;
    let _e694 = cloud;
    return _e694;
}

fn cloudSpan_u0028_vf3_u003b_vf3_u003b(eye_2: ptr<function, vec3<f32>>, ray_8: ptr<function, vec3<f32>>) -> vec2<f32> {
    var low_1: f32;
    var high_2: f32;
    var local_27: vec2<f32>;
    var a_9: f32;
    var b_4: f32;

    let _e294 = unnamed_1.fogData[6i][0u];
    let _e296 = (*eye_2)[1u];
    low_1 = (_e294 - _e296);
    let _e298 = low_1;
    let _e302 = unnamed_1.fogData[6i][1u];
    high_2 = (_e298 + _e302);
    let _e305 = (*ray_8)[1u];
    if (abs(_e305) < 0.00001f) {
        let _e308 = low_1;
        let _e310 = high_2;
        if ((_e308 < 0f) && (_e310 > 0f)) {
            let _e316 = unnamed_1.fogData[49i][2u];
            local_27 = vec2<f32>(0f, _e316);
        } else {
            local_27 = vec2<f32>(0f, 0f);
        }
        let _e318 = local_27;
        return _e318;
    }
    let _e319 = low_1;
    let _e321 = (*ray_8)[1u];
    a_9 = (_e319 / _e321);
    let _e323 = high_2;
    let _e325 = (*ray_8)[1u];
    b_4 = (_e323 / _e325);
    let _e327 = a_9;
    let _e328 = b_4;
    let _e331 = a_9;
    let _e332 = b_4;
    let _e337 = unnamed_1.fogData[49i][2u];
    return vec2<f32>(max(min(_e327, _e328), 0f), min(max(_e331, _e332), _e337));
}

fn turn_u0028_vf4_u003b_vf3_u003b(q_6: ptr<function, vec4<f32>>, v_1: ptr<function, vec3<f32>>) -> vec3<f32> {
    let _e286 = (*v_1);
    let _e287 = (*q_6);
    let _e289 = (*q_6);
    let _e291 = (*v_1);
    let _e294 = (*q_6)[3u];
    let _e295 = (*v_1);
    return (_e286 + (cross(_e287.xyz, (cross(_e289.xyz, _e291) + (_e295 * _e294))) * 2f));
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

    let _e301 = (*v_2);
    let _e307 = unnamed_1.fogData[((8i + (5i * _e301)) + 0i)];
    sphere = _e307;
    let _e308 = (*v_2);
    let _e314 = unnamed_1.fogData[((8i + (5i * _e308)) + 2i)];
    motion = _e314;
    let _e315 = (*v_2);
    let _e321 = unnamed_1.fogData[((8i + (5i * _e315)) + 4i)];
    box = _e321;
    let _e322 = (*p_14);
    let _e323 = sphere;
    local_28 = (_e322 - _e323.xyz);
    let _e326 = local_28;
    let _e327 = local_28;
    let _e330 = sphere[3u];
    let _e332 = sphere[3u];
    r2_1 = (dot(_e326, _e327) / (_e330 * _e332));
    let _e335 = (*v_2);
    let _e342 = unnamed_1.fogData[((8i + (5i * _e335)) + 1i)][3u];
    density_2 = _e342;
    let _e343 = r2_1;
    let _e345 = density_2;
    if ((_e343 >= 1f) || (_e345 <= 0f)) {
        return 0f;
    }
    let _e349 = box[0u];
    if (_e349 > 0f) {
        let _e351 = box;
        let _e353 = (*v_2);
        let _e359 = unnamed_1.fogData[((8i + (5i * _e353)) + 3i)];
        param_142 = _e359;
        let _e360 = local_28;
        param_143 = _e360;
        let _e361 = turn_u0028_vf4_u003b_vf3_u003b((&param_142), (&param_143));
        inside_4 = (_e351.xyz - abs(_e361));
        let _e364 = inside_4;
        if any((_e364 <= vec3<f32>(0f, 0f, 0f))) {
            return 0f;
        }
        let _e367 = box;
        let _e370 = box[3u];
        let _e375 = inside_4;
        edge_2 = smoothstep(vec3<f32>(0f, 0f, 0f), max(min(_e367.xyz, vec3(_e370)), vec3(0.000001f)), _e375);
        let _e378 = edge_2[0u];
        let _e380 = edge_2[1u];
        let _e383 = edge_2[2u];
        let _e385 = density_2;
        density_2 = (_e385 * ((_e378 * _e380) * _e383));
    } else {
        let _e387 = r2_1;
        let _e389 = r2_1;
        let _e392 = density_2;
        density_2 = (_e392 * ((1f - _e387) * (1f - _e389)));
    }
    let _e395 = motion[3u];
    if (_e395 > 0f) {
        let _e397 = local_28;
        let _e398 = motion;
        let _e400 = (*time_2);
        let _e404 = sphere[3u];
        w = ((_e397 - (_e398.xyz * _e400)) * (3f / _e404));
        let _e407 = w;
        param_144 = (_e407.xz + vec2(1.7f));
        let _e411 = noise2_u0028_vf2_u003b((&param_144));
        let _e412 = w;
        param_145 = ((_e412.xy * 1.3f) + vec2(4.1f));
        let _e417 = noise2_u0028_vf2_u003b((&param_145));
        billow = (0.5f * (_e411 + _e417));
        let _e420 = billow;
        let _e424 = motion[3u];
        let _e426 = density_2;
        density_2 = (_e426 * mix(1f, (0.3f + (1.4f * _e420)), _e424));
    }
    let _e428 = density_2;
    return _e428;
}

fn noise3_u0028_vf3_u003b(p_15: ptr<function, vec3<f32>>) -> f32 {
    var q_7: vec3<f32>;
    var f_6: vec3<f32>;

    let _e287 = (*p_15);
    q_7 = floor(_e287);
    let _e289 = (*p_15);
    let _e290 = q_7;
    f_6 = (_e289 - _e290);
    let _e292 = q_7;
    let _e293 = f_6;
    let _e294 = f_6;
    let _e296 = f_6;
    let _e306 = textureSampleLevel(cloudNoiseTexture, cloudNoiseSampler, (((_e292 + ((_e293 * _e294) * (vec3(3f) - (_e296 * 2f)))) + vec3(0.5f)) / vec3(64f)), 0f);
    return _e306.z;
}

fn mistPoint_u0028_vi2_u003b(at_9: ptr<function, vec2<i32>>) -> vec2<f32> {
    var pair: vec4<f32>;
    var local_29: vec2<f32>;

    let _e290 = unnamed_1.fogData[53i][3u];
    let _e293 = (*at_9)[0u];
    let _e298 = (*at_9)[1u];
    let _e300 = textureLoad(localLightDataTexture, vec2<i32>((i32(_e290) + (_e293 >> u32(1i))), _e298), 0i);
    pair = _e300;
    let _e302 = (*at_9)[0u];
    if ((_e302 & 1i) == 0i) {
        let _e305 = pair;
        local_29 = _e305.xy;
    } else {
        let _e307 = pair;
        local_29 = _e307.zw;
    }
    let _e309 = local_29;
    return _e309;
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

    let _e293 = (*p_16);
    let _e296 = unnamed_1.fogData[53i];
    let _e302 = unnamed_1.fogData[53i][2u];
    at_10 = ((_e293 - _e296.xy) * _e302);
    let _e307 = unnamed_1.fogData[57i][2u];
    last = (_e307 - 1f);
    let _e309 = at_10;
    let _e311 = any((_e309 < vec2<f32>(0f, 0f)));
    phi_3093_ = _e311;
    if !(_e311) {
        let _e313 = at_10;
        let _e314 = last;
        phi_3093_ = any((_e313 >= vec2(_e314)));
    }
    let _e319 = phi_3093_;
    if _e319 {
        return vec2<f32>(0f, 0f);
    }
    let _e320 = at_10;
    q_8 = vec2<i32>(_e320);
    let _e322 = at_10;
    let _e323 = q_8;
    f_7 = (_e322 - vec2<f32>(_e323));
    let _e326 = q_8;
    param_146 = _e326;
    let _e327 = mistPoint_u0028_vi2_u003b((&param_146));
    let _e328 = q_8;
    param_147 = (_e328 + vec2<i32>(1i, 0i));
    let _e330 = mistPoint_u0028_vi2_u003b((&param_147));
    let _e332 = f_7[0u];
    let _e335 = q_8;
    param_148 = (_e335 + vec2<i32>(0i, 1i));
    let _e337 = mistPoint_u0028_vi2_u003b((&param_148));
    let _e338 = q_8;
    param_149 = (_e338 + vec2<i32>(1i, 1i));
    let _e340 = mistPoint_u0028_vi2_u003b((&param_149));
    let _e342 = f_7[0u];
    let _e346 = f_7[1u];
    return mix(mix(_e327, _e330, vec2(_e332)), mix(_e337, _e340, vec2(_e342)), vec2(_e346));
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

    let _e308 = unnamed_1.fogData[54i][2u];
    if (_e308 <= 0f) {
        return 0f;
    }
    let _e310 = (*p_17);
    param_150 = _e310.xz;
    let _e312 = mistAt_u0028_vf2_u003b((&param_150));
    here_1 = _e312;
    let _e316 = unnamed_1.fogData[54i][1u];
    soft = _e316;
    let _e320 = unnamed_1.fogData[54i][3u];
    uneven = _e320;
    let _e322 = here_1[0u];
    let _e326 = unnamed_1.fogData[54i][0u];
    let _e329 = (*p_17)[1u];
    below = ((_e322 + _e326) - _e329);
    let _e332 = here_1[1u];
    let _e333 = (_e332 <= 0f);
    phi_3173_ = _e333;
    if !(_e333) {
        let _e335 = below;
        let _e336 = uneven;
        let _e338 = soft;
        phi_3173_ = (_e335 <= (-(_e336) * _e338));
    }
    let _e342 = phi_3173_;
    if _e342 {
        return 0f;
    }
    let _e346 = unnamed_1.fogData[54i][2u];
    let _e348 = here_1[1u];
    density_3 = (_e346 * _e348);
    let _e350 = uneven;
    if (_e350 > 0f) {
        let _e353 = (*p_17)[0u];
        let _e355 = (*p_17)[1u];
        let _e358 = (*p_17)[2u];
        let _e363 = unnamed_1.fogData[55i][2u];
        let _e368 = unnamed_1.fogData[55i][0u];
        let _e372 = unnamed_1.fogData[55i][3u];
        let _e376 = unnamed_1.fogData[55i][1u];
        w_1 = ((vec3<f32>(_e353, (2.2f * _e355), _e358) * _e363) - vec3<f32>(_e368, _e372, _e376));
        let _e379 = w_1;
        param_151 = _e379;
        let _e380 = noise3_u0028_vf3_u003b((&param_151));
        broad = _e380;
        let _e381 = w_1;
        let _e383 = broad;
        let _e388 = unnamed_1.fogData[55i][3u];
        param_152 = ((_e381 * 2.7f) + vec3<f32>((3.1f + _e383), (0.6f * _e388), 7.7f));
        let _e392 = noise3_u0028_vf3_u003b((&param_152));
        fine = _e392;
        let _e393 = broad;
        let _e395 = fine;
        billow_1 = ((0.65f * _e393) + (0.35f * _e395));
        let _e398 = uneven;
        let _e399 = soft;
        let _e401 = billow_1;
        let _e405 = below;
        below = (_e405 + ((_e398 * _e399) * ((2.4f * _e401) - 1.4f)));
        let _e407 = billow_1;
        let _e410 = uneven;
        let _e412 = density_3;
        density_3 = (_e412 * mix(1f, (smoothstep(0.22f, 0.72f, _e407) * 1.5f), _e410));
    }
    let _e414 = soft;
    let _e415 = below;
    let _e417 = density_3;
    density_3 = (_e417 * smoothstep(0f, _e414, _e415));
    let _e422 = unnamed_1.fogData[57i][3u];
    wakes = i32(_e422);
    i_6 = 0i;
    loop {
        let _e424 = i_6;
        if (_e424 < 6i) {
            let _e426 = i_6;
            let _e427 = wakes;
            if (_e426 >= _e427) {
                break;
            }
            let _e429 = i_6;
            let _e435 = unnamed_1.fogData[((56i + (2i * _e429)) + 0i)];
            way = _e435;
            let _e436 = i_6;
            let _e442 = unnamed_1.fogData[((56i + (2i * _e436)) + 1i)];
            size_5 = _e442;
            let _e443 = way;
            let _e445 = way;
            along_1 = (_e443.zw - _e445.xy);
            let _e448 = (*p_17);
            let _e450 = way;
            from_ = (_e448.xz - _e450.xy);
            let _e453 = from_;
            let _e454 = along_1;
            let _e456 = along_1;
            let _e457 = along_1;
            t_3 = clamp((dot(_e453, _e454) / max(dot(_e456, _e457), 0.000001f)), 0f, 1f);
            let _e462 = from_;
            let _e463 = along_1;
            let _e464 = t_3;
            let _e469 = size_5[0u];
            off_1 = (length((_e462 - (_e463 * _e464))) / _e469);
            let _e472 = size_5[1u];
            let _e473 = t_3;
            let _e477 = off_1;
            let _e482 = density_3;
            density_3 = (_e482 * (1f - ((_e472 * (1f - (0.8f * _e473))) * (1f - smoothstep(0.35f, 1f, _e477)))));
            continue;
        } else {
            break;
        }
        continuing {
            let _e484 = i_6;
            i_6 = (_e484 + 1i);
        }
    }
    let _e486 = density_3;
    return _e486;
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

    let _e299 = (*v_3);
    let _e305 = unnamed_1.fogData[((8i + (5i * _e299)) + 4i)];
    size_6 = _e305.xyz;
    let _e307 = (*v_3);
    let _e311 = (*eye_3);
    let _e312 = (*v_3);
    let _e318 = unnamed_1.fogData[((8i + (5i * _e312)) + 0i)];
    let _e323 = unnamed_1.fogData[((8i + (5i * _e307)) + 3i)];
    param_153 = _e323;
    param_154 = (_e311 - _e318.xyz);
    let _e324 = turn_u0028_vf4_u003b_vf3_u003b((&param_153), (&param_154));
    from_1 = _e324;
    let _e325 = (*v_3);
    let _e331 = unnamed_1.fogData[((8i + (5i * _e325)) + 3i)];
    param_155 = _e331;
    let _e332 = (*ray_9);
    param_156 = _e332;
    let _e333 = turn_u0028_vf4_u003b_vf3_u003b((&param_155), (&param_156));
    along_2 = _e333;
    let _e334 = along_2;
    let _e335 = along_2;
    along_2 = select(_e334, vec3<f32>(0.000001f, 0.000001f, 0.000001f), (abs(_e335) < vec3<f32>(0.000001f, 0.000001f, 0.000001f)));
    let _e339 = size_6;
    let _e341 = from_1;
    let _e343 = along_2;
    a_10 = ((-(_e339) - _e341) / _e343);
    let _e345 = size_6;
    let _e346 = from_1;
    let _e348 = along_2;
    b_5 = ((_e345 - _e346) / _e348);
    let _e350 = a_10;
    let _e351 = b_5;
    near_1 = min(_e350, _e351);
    let _e353 = a_10;
    let _e354 = b_5;
    far_1 = max(_e353, _e354);
    let _e357 = near_1[0u];
    let _e359 = near_1[1u];
    let _e362 = near_1[2u];
    let _e366 = far_1[0u];
    let _e368 = far_1[1u];
    let _e371 = far_1[2u];
    let _e372 = (*limit_1);
    return vec2<f32>(max(max(_e357, _e359), max(_e362, 0f)), min(min(_e366, _e368), min(_e371, _e372)));
}

fn boxSpan_u0028_vf3_u003b_vf3_u003b_f1_u003b_i1_u003b(eye_4: ptr<function, vec3<f32>>, ray_10: ptr<function, vec3<f32>>, limit_2: ptr<function, f32>, volumes: ptr<function, i32>) -> vec2<f32> {
    var span_1: vec2<f32>;
    var v_4: i32;
    var part_1: vec2<f32>;
    var param_157: i32;
    var param_158: vec3<f32>;
    var param_159: vec3<f32>;
    var param_160: f32;

    let _e295 = (*limit_2);
    span_1 = vec2<f32>(_e295, 0f);
    v_4 = 0i;
    loop {
        let _e297 = v_4;
        if (_e297 < 8i) {
            let _e299 = v_4;
            let _e300 = (*volumes);
            if (_e299 >= _e300) {
                break;
            }
            let _e302 = v_4;
            let _e309 = unnamed_1.fogData[((8i + (5i * _e302)) + 4i)][0u];
            if (_e309 <= 0f) {
                continue;
            }
            let _e311 = v_4;
            param_157 = _e311;
            let _e312 = (*eye_4);
            param_158 = _e312;
            let _e313 = (*ray_10);
            param_159 = _e313;
            let _e314 = (*limit_2);
            param_160 = _e314;
            let _e315 = boxPart_u0028_i1_u003b_vf3_u003b_vf3_u003b_f1_u003b((&param_157), (&param_158), (&param_159), (&param_160));
            part_1 = _e315;
            let _e317 = part_1[1u];
            let _e319 = part_1[0u];
            if (_e317 > _e319) {
                let _e322 = span_1[0u];
                let _e324 = part_1[0u];
                let _e327 = span_1[1u];
                let _e329 = part_1[1u];
                span_1 = vec2<f32>(min(_e322, _e324), max(_e327, _e329));
            }
            continue;
        } else {
            break;
        }
        continuing {
            let _e332 = v_4;
            v_4 = (_e332 + 1i);
        }
    }
    let _e334 = span_1;
    return _e334;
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

    let _e298 = unnamed_1.fogData[3i][1u];
    k_3 = _e298;
    let _e300 = (*eye_5)[1u];
    let _e304 = unnamed_1.fogData[3i][0u];
    from_2 = (_e300 - _e304);
    let _e307 = (*ray_11)[1u];
    let _e308 = (*t_4);
    rise_1 = (_e307 * _e308);
    let _e310 = from_2;
    let _e311 = rise_1;
    to_1 = (_e310 + _e311);
    let _e313 = rise_1;
    let _e315 = k_3;
    if ((abs(_e313) * _e315) < 0.01f) {
        let _e321 = unnamed_1.fogData[2i][3u];
        let _e322 = k_3;
        let _e324 = from_2;
        let _e325 = rise_1;
        let _e332 = (*t_4);
        return ((_e321 * exp((-(_e322) * max((_e324 + (0.5f * _e325)), 0f)))) * _e332);
    }
    let _e334 = from_2;
    if (_e334 > 0f) {
        let _e336 = k_3;
        let _e338 = from_2;
        let _e342 = k_3;
        local_30 = ((1f - exp((-(_e336) * _e338))) / _e342);
    } else {
        let _e344 = from_2;
        local_30 = _e344;
    }
    let _e345 = local_30;
    a_11 = _e345;
    let _e346 = to_1;
    if (_e346 > 0f) {
        let _e348 = k_3;
        let _e350 = to_1;
        let _e354 = k_3;
        local_31 = ((1f - exp((-(_e348) * _e350))) / _e354);
    } else {
        let _e356 = to_1;
        local_31 = _e356;
    }
    let _e357 = local_31;
    b_6 = _e357;
    let _e361 = unnamed_1.fogData[2i][3u];
    let _e362 = b_6;
    let _e363 = a_11;
    let _e367 = (*ray_11)[1u];
    return ((_e361 * (_e362 - _e363)) / _e367);
}

fn areaNearest_u0028_vf3_u003b_vf3_u003b_vf3_u003b_vf3_u003b(from_3: ptr<function, vec3<f32>>, ray_12: ptr<function, vec3<f32>>, side_5: ptr<function, vec3<f32>>, rise_2: ptr<function, vec3<f32>>) -> vec2<f32> {
    var t_5: f32;
    var apart: f32;
    var n_4: i32;
    var p_18: vec3<f32>;
    var q_9: vec3<f32>;

    let _e293 = (*from_3);
    let _e294 = (*ray_12);
    t_5 = -(dot(_e293, _e294));
    apart = 0f;
    n_4 = 0i;
    loop {
        let _e297 = n_4;
        if (_e297 < 3i) {
            let _e299 = (*from_3);
            let _e300 = (*ray_12);
            let _e301 = t_5;
            p_18 = (_e299 + (_e300 * _e301));
            let _e304 = (*side_5);
            let _e305 = p_18;
            let _e306 = (*side_5);
            let _e308 = (*side_5);
            let _e309 = (*side_5);
            let _e314 = (*rise_2);
            let _e315 = p_18;
            let _e316 = (*rise_2);
            let _e318 = (*rise_2);
            let _e319 = (*rise_2);
            q_9 = ((_e304 * clamp((dot(_e305, _e306) / dot(_e308, _e309)), -1f, 1f)) + (_e314 * clamp((dot(_e315, _e316) / dot(_e318, _e319)), -1f, 1f)));
            let _e325 = q_9;
            let _e326 = (*from_3);
            let _e328 = (*ray_12);
            t_5 = dot((_e325 - _e326), _e328);
            let _e330 = (*from_3);
            let _e331 = (*ray_12);
            let _e332 = t_5;
            let _e335 = q_9;
            apart = length(((_e330 + (_e331 * _e332)) - _e335));
            continue;
        } else {
            break;
        }
        continuing {
            let _e338 = n_4;
            n_4 = (_e338 + 1i);
        }
    }
    let _e340 = t_5;
    let _e341 = apart;
    return vec2<f32>(_e340, _e341);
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

    let _e302 = (*axis_2);
    let _e303 = (*ray_13);
    along_3 = dot(_e302, _e303);
    let _e305 = (*axis_2);
    let _e306 = (*from_4);
    start = dot(_e305, _e306);
    let _e308 = (*cosine);
    let _e309 = (*cosine);
    c2_ = (_e308 * _e309);
    let _e311 = along_3;
    let _e312 = along_3;
    let _e314 = c2_;
    a_12 = ((_e311 * _e312) - _e314);
    let _e316 = along_3;
    let _e317 = start;
    let _e319 = c2_;
    let _e320 = (*ray_13);
    let _e321 = (*from_4);
    b_7 = ((_e316 * _e317) - (_e319 * dot(_e320, _e321)));
    let _e325 = start;
    let _e326 = start;
    let _e328 = c2_;
    let _e329 = (*from_4);
    let _e330 = (*from_4);
    c_7 = ((_e325 * _e326) - (_e328 * dot(_e329, _e330)));
    let _e334 = a_12;
    if (abs(_e334) < 0.00001f) {
        let _e337 = a_12;
        a_12 = select(0.00001f, -0.00001f, (_e337 < 0f));
    }
    let _e340 = b_7;
    let _e341 = b_7;
    let _e343 = a_12;
    let _e344 = c_7;
    root = ((_e340 * _e341) - (_e343 * _e344));
    let _e347 = root;
    if (_e347 <= 0f) {
        let _e349 = a_12;
        let _e351 = (*span_2);
        return select(_e351, vec2<f32>(1f, 0f), vec2((_e349 < 0f)));
    }
    let _e354 = root;
    root = sqrt(_e354);
    let _e356 = b_7;
    let _e358 = root;
    let _e360 = a_12;
    first_4 = ((-(_e356) - _e358) / _e360);
    let _e362 = b_7;
    let _e364 = root;
    let _e366 = a_12;
    second_1 = ((-(_e362) + _e364) / _e366);
    let _e368 = first_4;
    let _e369 = second_1;
    lo_1 = min(_e368, _e369);
    let _e371 = first_4;
    let _e372 = second_1;
    hi_1 = max(_e371, _e372);
    let _e374 = a_12;
    if (_e374 < 0f) {
        let _e376 = start;
        let _e377 = along_3;
        let _e379 = lo_1;
        let _e380 = hi_1;
        if ((_e376 + ((_e377 * 0.5f) * (_e379 + _e380))) > 0f) {
            let _e386 = (*span_2)[0u];
            let _e387 = lo_1;
            let _e390 = (*span_2)[1u];
            let _e391 = hi_1;
            local_32 = vec2<f32>(max(_e386, _e387), min(_e390, _e391));
        } else {
            local_32 = vec2<f32>(1f, 0f);
        }
        let _e394 = local_32;
        return _e394;
    }
    let _e395 = along_3;
    if (_e395 > 0f) {
        let _e398 = (*span_2)[0u];
        let _e399 = hi_1;
        let _e402 = (*span_2)[1u];
        local_33 = vec2<f32>(max(_e398, _e399), _e402);
    } else {
        let _e405 = (*span_2)[0u];
        let _e407 = (*span_2)[1u];
        let _e408 = lo_1;
        local_33 = vec2<f32>(_e405, min(_e407, _e408));
    }
    let _e411 = local_33;
    return _e411;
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
    var few: bool;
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
    var indexable: array<f32, 5>;
    var param_202: i32;
    var param_203: f32;
    var param_204: f32;
    var param_205: vec3<f32>;
    var param_206: vec3<f32>;
    var phi_4756_: bool;
    var phi_4991_: bool;
    var phi_5512_: bool;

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
    low_2 = (_e453 - _e457);
    let _e459 = low_2;
    if (_e459 > 0f) {
        let _e461 = k_4;
        let _e463 = low_2;
        let _e467 = k_4;
        local_34 = ((1f - exp((-(_e461) * _e463))) / _e467);
    } else {
        let _e469 = low_2;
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
                phi_4756_ = _e499;
                if _e499 {
                    let _e501 = slices_1[0u];
                    let _e502 = slice_1;
                    let _e505 = slices_1[1u];
                    let _e509 = (*limit_3);
                    phi_4756_ = ((_e501 * exp((f32(_e502) / _e505))) > _e509);
                }
                let _e512 = phi_4756_;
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
                param_161 = (i32(_e529) + (_e531 / 2i));
                let _e534 = lightTexel_u0028_i1_u003b((&param_161));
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
                        param_162 = (i32(_e558) + (_e560 / 4i));
                        let _e563 = lightTexel_u0028_i1_u003b((&param_162));
                        let _e564 = item_1;
                        let _e565 = (_e564 & 3i);
                        local_37 = i32(select(select(select(_e563[0i], _e563[1i], (1i == _e565)), _e563[2i], (2i == _e565)), _e563[3i], (3i == _e565)));
                    }
                    let _e581 = local_37;
                    i_7 = _e581;
                    let _e582 = i_7;
                    param_163 = (4i * _e582);
                    let _e584 = lightTexel_u0028_i1_u003b((&param_163));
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
                    param_164 = ((4i * _e653) + 3i);
                    let _e656 = lightTexel_u0028_i1_u003b((&param_164));
                    settings_1 = _e656;
                    let _e657 = i_7;
                    param_165 = ((4i * _e657) + 1i);
                    let _e660 = lightTexel_u0028_i1_u003b((&param_165));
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
                        param_166 = _e684;
                        let _e685 = lightTexel_u0028_i1_u003b((&param_166));
                        local_39 = _e685;
                    } else {
                        local_39 = vec4<f32>(0f, 0f, 0f, 0f);
                    }
                    let _e686 = local_39;
                    more_2 = _e686;
                    let _e688 = more_2[1u];
                    own = _e688;
                    let _e689 = spot;
                    phi_4991_ = _e689;
                    if _e689 {
                        let _e691 = more_2[2u];
                        phi_4991_ = (_e691 > 0f);
                    }
                    let _e694 = phi_4991_;
                    area = _e694;
                    side_6 = vec3<f32>(0f, 0f, 0f);
                    rise_3 = vec3<f32>(0f, 0f, 0f);
                    let _e695 = spot;
                    if _e695 {
                        let _e696 = i_7;
                        param_167 = ((4i * _e696) + 2i);
                        let _e699 = lightTexel_u0028_i1_u003b((&param_167));
                        cone_1 = _e699;
                        let _e701 = cone_1[3u];
                        if (_e701 > 0f) {
                            let _e703 = span_3;
                            param_168 = _e703;
                            let _e704 = from_5;
                            param_169 = _e704;
                            let _e705 = (*ray_14);
                            param_170 = _e705;
                            let _e706 = cone_1;
                            param_171 = _e706.xyz;
                            let _e709 = cone_1[3u];
                            param_172 = _e709;
                            let _e710 = clipCone_u0028_vf2_u003b_vf3_u003b_vf3_u003b_vf3_u003b_f1_u003b((&param_168), (&param_169), (&param_170), (&param_171), (&param_172));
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
                        param_173 = (_e755 + 1i);
                        let _e757 = lightTexel_u0028_i1_u003b((&param_173));
                        side_6 = _e757.xyz;
                        let _e759 = moreAt;
                        param_174 = (_e759 + 2i);
                        let _e761 = lightTexel_u0028_i1_u003b((&param_174));
                        rise_3 = _e761.xyz;
                        let _e763 = from_5;
                        param_175 = _e763;
                        let _e764 = (*ray_14);
                        param_176 = _e764;
                        let _e765 = side_6;
                        param_177 = _e765;
                        let _e766 = rise_3;
                        param_178 = _e766;
                        let _e767 = areaNearest_u0028_vf3_u003b_vf3_u003b_vf3_u003b_vf3_u003b((&param_175), (&param_176), (&param_177), (&param_178));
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
                    shadowed = (_e833 > 0.5f);
                    let _e835 = shadowed;
                    let _e836 = smoothTaps;
                    both = (_e835 && (_e836 > 5i));
                    let _e839 = shadowed;
                    let _e840 = both;
                    if (_e839 && !(_e840)) {
                        let _e843 = smoothTaps;
                        let _e844 = taps;
                        local_40 = (_e843 + _e844);
                    } else {
                        let _e846 = smoothTaps;
                        local_40 = _e846;
                    }
                    let _e847 = local_40;
                    last_1 = _e847;
                    n_5 = 0i;
                    loop {
                        let _e848 = n_5;
                        let _e849 = last_1;
                        if (_e848 < _e849) {
                            let _e851 = n_5;
                            if (_e851 == 2i) {
                                local_41 = 0f;
                            } else {
                                let _e853 = n_5;
                                if (_e853 == 0i) {
                                    let _e856 = sides[1u];
                                    local_42 = -(_e856);
                                } else {
                                    let _e858 = n_5;
                                    if (_e858 == 1i) {
                                        let _e861 = sides[0u];
                                        local_43 = -(_e861);
                                    } else {
                                        let _e863 = n_5;
                                        if (_e863 == 3i) {
                                            let _e866 = sides[0u];
                                            local_44 = _e866;
                                        } else {
                                            let _e868 = sides[1u];
                                            local_44 = _e868;
                                        }
                                        let _e869 = local_44;
                                        local_43 = _e869;
                                    }
                                    let _e870 = local_43;
                                    local_42 = _e870;
                                }
                                let _e871 = local_42;
                                local_41 = _e871;
                            }
                            let _e872 = local_41;
                            place_1 = _e872;
                            let _e873 = n_5;
                            let _e874 = smoothTaps;
                            if (_e873 >= _e874) {
                                let _e876 = b_8;
                                let _e877 = a_13;
                                let _e879 = n_5;
                                let _e880 = smoothTaps;
                                let _e883 = (*offset_2);
                                let _e885 = taps;
                                place_1 = tan(((_e876 - _e877) * (((f32((_e879 - _e880)) + _e883) / f32(_e885)) - 0.5f)));
                            }
                            let _e891 = h_3;
                            let _e892 = center_1;
                            let _e893 = place_1;
                            let _e896 = center_1;
                            let _e897 = place_1;
                            x_4 = ((_e891 * (_e892 + _e893)) / (1f - (_e896 * _e897)));
                            let _e901 = smoothTaps;
                            let _e903 = n_5;
                            let _e904 = smoothTaps;
                            if ((_e901 > 5i) && (_e903 < _e904)) {
                                let _e907 = h_3;
                                let _e908 = nearest_1;
                                let _e909 = reaches;
                                let _e910 = n_5;
                                let _e912 = (*offset_2);
                                let _e915 = smoothTaps;
                                x_4 = (_e907 * sinh((_e908 + ((_e909 * (f32(_e910) + _e912)) / f32(_e915)))));
                            }
                            let _e921 = middle_1;
                            let _e922 = x_4;
                            t_6 = (_e921 + _e922);
                            let _e924 = x_4;
                            let _e925 = shift;
                            y_5 = (_e924 + _e925);
                            let _e927 = near2_;
                            let _e928 = y_5;
                            let _e929 = y_5;
                            d2_3 = max((_e927 + (_e928 * _e929)), 0.00000001f);
                            let _e933 = d2_3;
                            let _e934 = r2_2;
                            ratio_2 = min((_e933 / _e934), 1f);
                            let _e937 = y_5;
                            let _e939 = d2_3;
                            cosine_1 = (-(_e937) * inverseSqrt(_e939));
                            glow_2 = vec4<f32>(0f, 0f, 0f, 0f);
                            let _e942 = (*eye_6);
                            let _e943 = (*ray_14);
                            let _e944 = t_6;
                            p_19 = (_e942 + (_e943 * _e944));
                            let _e947 = ratio_2;
                            let _e948 = ratio_2;
                            let _e951 = ratio_2;
                            let _e952 = ratio_2;
                            let _e956 = h_3;
                            let _e957 = h_3;
                            let _e959 = x_4;
                            let _e960 = x_4;
                            let _e964 = h_3;
                            let _e965 = d2_3;
                            light_2 = ((((1f - (_e947 * _e948)) * (1f - (_e951 * _e952))) * ((_e956 * _e957) + (_e959 * _e960))) / (_e964 * max(_e965, 0.01f)));
                            let _e969 = own;
                            if (_e969 != 0f) {
                                let _e971 = d2_3;
                                let _e973 = own;
                                let _e975 = light_2;
                                light_2 = (_e975 * pow(max(_e971, 0.0001f), _e973));
                            }
                            let _e977 = area;
                            if _e977 {
                                let _e978 = p_19;
                                let _e979 = source_1;
                                param_179 = (_e978 - _e979.xyz);
                                let _e982 = cone_1;
                                param_180 = _e982.xyz;
                                let _e984 = side_6;
                                param_181 = _e984;
                                let _e985 = rise_3;
                                param_182 = _e985;
                                let _e987 = more_2[2u];
                                param_183 = _e987;
                                let _e988 = areaGlow_u0028_vf3_u003b_vf3_u003b_vf3_u003b_vf3_u003b_f1_u003b((&param_179), (&param_180), (&param_181), (&param_182), (&param_183));
                                glow_2 = _e988;
                                let _e989 = d2_3;
                                let _e992 = glow_2[3u];
                                let _e994 = light_2;
                                light_2 = (_e994 * (max(_e989, 0.01f) * _e992));
                            } else {
                                let _e996 = spot;
                                if _e996 {
                                    let _e997 = cone_1;
                                    let _e999 = p_19;
                                    let _e1000 = source_1;
                                    let _e1004 = d2_3;
                                    angle_3 = (dot(_e997.xyz, (_e999 - _e1000.xyz)) * inverseSqrt(_e1004));
                                    let _e1008 = settings_1[0u];
                                    let _e1010 = cone_1[3u];
                                    if (_e1008 > _e1010) {
                                        let _e1013 = cone_1[3u];
                                        let _e1015 = settings_1[0u];
                                        let _e1016 = angle_3;
                                        local_45 = smoothstep(_e1013, _e1015, _e1016);
                                    } else {
                                        let _e1019 = cone_1[3u];
                                        let _e1020 = angle_3;
                                        local_45 = step(_e1019, _e1020);
                                    }
                                    let _e1022 = local_45;
                                    let _e1023 = light_2;
                                    light_2 = (_e1023 * _e1022);
                                }
                            }
                            let _e1025 = light_2;
                            if (_e1025 <= 0f) {
                                continue;
                            }
                            let _e1028 = p_19[1u];
                            let _e1032 = unnamed_1.fogData[3i][0u];
                            high_3 = (_e1028 - _e1032);
                            let _e1034 = k_4;
                            let _e1036 = high_3;
                            thin = exp((-(_e1034) * max(_e1036, 0f)));
                            let _e1043 = unnamed_1.fogData[2i][3u];
                            let _e1044 = thin;
                            fog = (_e1043 * _e1044);
                            let _e1046 = high_3;
                            let _e1047 = low_2;
                            let _e1050 = k_4;
                            if ((abs((_e1046 - _e1047)) * _e1050) < 0.01f) {
                                let _e1053 = (*eye_6);
                                param_184 = _e1053;
                                let _e1054 = (*ray_14);
                                param_185 = _e1054;
                                let _e1055 = t_6;
                                param_186 = _e1055;
                                let _e1056 = fogDepth_u0028_vf3_u003b_vf3_u003b_f1_u003b((&param_184), (&param_185), (&param_186));
                                local_46 = _e1056;
                            } else {
                                let _e1060 = unnamed_1.fogData[2i][3u];
                                let _e1061 = high_3;
                                if (_e1061 > 0f) {
                                    let _e1063 = thin;
                                    let _e1065 = k_4;
                                    local_47 = ((1f - _e1063) / _e1065);
                                } else {
                                    let _e1067 = high_3;
                                    local_47 = _e1067;
                                }
                                let _e1068 = local_47;
                                let _e1069 = below_1;
                                let _e1073 = (*ray_14)[1u];
                                local_46 = ((_e1060 * (_e1068 - _e1069)) / _e1073);
                            }
                            let _e1075 = local_46;
                            depth_3 = _e1075;
                            let _e1076 = t_6;
                            let _e1078 = (*cover_3)[0u];
                            let _e1079 = (_e1076 < _e1078);
                            phi_5512_ = _e1079;
                            if !(_e1079) {
                                let _e1081 = t_6;
                                let _e1083 = (*cover_3)[1u];
                                phi_5512_ = (_e1081 > _e1083);
                            }
                            let _e1086 = phi_5512_;
                            open = _e1086;
                            let _e1087 = (*rainHaze);
                            if (_e1087 > 0f) {
                                let _e1089 = open;
                                if _e1089 {
                                    let _e1090 = (*rainHaze);
                                    local_48 = _e1090;
                                } else {
                                    let _e1091 = (*rainHaze);
                                    let _e1092 = p_19;
                                    param_187 = _e1092;
                                    param_188 = 0i;
                                    let _e1093 = airCover_u0028_vf3_u003b_i1_u003b((&param_187), (&param_188));
                                    local_48 = (_e1091 * (1f - _e1093));
                                }
                                let _e1096 = local_48;
                                let _e1097 = fog;
                                fog = (_e1097 + _e1096);
                            }
                            let _e1099 = (*snowHaze);
                            if (_e1099 > 0f) {
                                let _e1101 = open;
                                if _e1101 {
                                    let _e1102 = (*snowHaze);
                                    local_49 = _e1102;
                                } else {
                                    let _e1103 = (*snowHaze);
                                    let _e1104 = p_19;
                                    param_189 = _e1104;
                                    param_190 = 1i;
                                    let _e1105 = airCover_u0028_vf3_u003b_i1_u003b((&param_189), (&param_190));
                                    local_49 = (_e1103 * (1f - _e1105));
                                }
                                let _e1108 = local_49;
                                let _e1109 = fog;
                                fog = (_e1109 + _e1108);
                            }
                            let _e1111 = p_19;
                            param_191 = _e1111;
                            let _e1112 = mistDensity_u0028_vf3_u003b((&param_191));
                            let _e1113 = fog;
                            fog = (_e1113 + _e1112);
                            let _e1115 = t_6;
                            let _e1117 = (*limit_3);
                            eighth = clamp(((8f * _e1115) / _e1117), 0f, 7.999f);
                            let _e1120 = eighth;
                            part_2 = i32(_e1120);
                            let _e1122 = part_2;
                            if (_e1122 == 0i) {
                                local_50 = 0f;
                            } else {
                                let _e1124 = part_2;
                                if (_e1124 <= 4i) {
                                    let _e1126 = part_2;
                                    let _e1129 = (*early)[(_e1126 - 1i)];
                                    local_51 = _e1129;
                                } else {
                                    let _e1130 = part_2;
                                    let _e1133 = (*late)[(_e1130 - 5i)];
                                    local_51 = _e1133;
                                }
                                let _e1134 = local_51;
                                local_50 = _e1134;
                            }
                            let _e1135 = local_50;
                            before_1 = _e1135;
                            let _e1136 = part_2;
                            if (_e1136 < 4i) {
                                let _e1138 = part_2;
                                let _e1140 = (*early)[_e1138];
                                local_52 = _e1140;
                            } else {
                                let _e1141 = part_2;
                                let _e1144 = (*late)[(_e1141 - 4i)];
                                local_52 = _e1144;
                            }
                            let _e1145 = local_52;
                            after = _e1145;
                            let _e1146 = before_1;
                            let _e1147 = after;
                            let _e1148 = eighth;
                            thicker = mix(_e1146, _e1147, fract(_e1148));
                            let _e1151 = fog;
                            let _e1152 = depth_3;
                            let _e1154 = thicker;
                            let _e1158 = area;
                            if _e1158 {
                                let _e1159 = g_5;
                                param_192 = _e1159;
                                let _e1160 = (*ray_14);
                                param_193 = _e1160;
                                let _e1161 = glow_2;
                                param_194 = _e1161.xyz;
                                let _e1163 = areaPhase_u0028_f1_u003b_vf3_u003b_vf3_u003b((&param_192), (&param_193), (&param_194));
                                local_53 = _e1163;
                            } else {
                                let _e1164 = g_5;
                                param_195 = _e1164;
                                let _e1165 = cosine_1;
                                param_196 = _e1165;
                                let _e1166 = phase_u0028_f1_u003b_f1_u003b((&param_195), (&param_196));
                                local_53 = _e1166;
                            }
                            let _e1167 = local_53;
                            let _e1169 = light_2;
                            light_2 = (_e1169 * ((_e1151 * exp((-(_e1152) - _e1154))) * _e1167));
                            let _e1171 = smoothTaps;
                            if (_e1171 > 5i) {
                                let _e1173 = both;
                                let _e1174 = light_2;
                                if (_e1173 && (_e1174 > 0f)) {
                                    let _e1177 = i_7;
                                    param_197 = _e1177;
                                    let _e1179 = settings_1[1u];
                                    param_198 = _e1179;
                                    let _e1181 = intensity_1[3u];
                                    param_199 = _e1181;
                                    let _e1182 = source_1;
                                    param_200 = _e1182.xyz;
                                    let _e1184 = p_19;
                                    param_201 = _e1184;
                                    let _e1185 = lampVisibility_u0028_i1_u003b_f1_u003b_f1_u003b_vf3_u003b_vf3_u003b((&param_197), (&param_198), (&param_199), (&param_200), (&param_201));
                                    let _e1186 = light_2;
                                    light_2 = (_e1186 * _e1185);
                                }
                                let _e1188 = light_2;
                                let _e1190 = h_3;
                                let _e1192 = h_3;
                                let _e1193 = h_3;
                                let _e1195 = x_4;
                                let _e1196 = x_4;
                                let _e1201 = reaches;
                                let _e1203 = smoothTaps;
                                let _e1205 = b_8;
                                let _e1206 = a_13;
                                let _e1210 = total;
                                total = (_e1210 + (((((2f * _e1188) * _e1190) * inverseSqrt(((_e1192 * _e1193) + (_e1195 * _e1196)))) * _e1201) / (f32(_e1203) * (_e1205 - _e1206))));
                            } else {
                                let _e1212 = n_5;
                                let _e1213 = smoothTaps;
                                if (_e1212 < _e1213) {
                                    let _e1215 = n_5;
                                    indexable = array<f32, 5>(0.2369269f, 0.4786287f, 0.5688889f, 0.4786287f, 0.2369269f);
                                    let _e1217 = indexable[_e1215];
                                    let _e1218 = light_2;
                                    let _e1220 = total;
                                    total = (_e1220 + (_e1217 * _e1218));
                                } else {
                                    let _e1222 = light_2;
                                    let _e1223 = whole;
                                    whole = (_e1223 + _e1222);
                                    let _e1225 = light_2;
                                    let _e1226 = i_7;
                                    param_202 = _e1226;
                                    let _e1228 = settings_1[1u];
                                    param_203 = _e1228;
                                    let _e1230 = intensity_1[3u];
                                    param_204 = _e1230;
                                    let _e1231 = source_1;
                                    param_205 = _e1231.xyz;
                                    let _e1233 = p_19;
                                    param_206 = _e1233;
                                    let _e1234 = lampVisibility_u0028_i1_u003b_f1_u003b_f1_u003b_vf3_u003b_vf3_u003b((&param_202), (&param_203), (&param_204), (&param_205), (&param_206));
                                    let _e1236 = lit_3;
                                    lit_3 = (_e1236 + (_e1225 * _e1234));
                                }
                            }
                            continue;
                        } else {
                            break;
                        }
                        continuing {
                            let _e1238 = n_5;
                            n_5 = (_e1238 + 1i);
                        }
                    }
                    let _e1240 = whole;
                    if (_e1240 > 0f) {
                        let _e1242 = lit_3;
                        let _e1243 = whole;
                        let _e1245 = total;
                        total = (_e1245 * (_e1242 / _e1243));
                    }
                    let _e1247 = intensity_1;
                    let _e1250 = settings_1[2u];
                    let _e1252 = total;
                    let _e1255 = b_8;
                    let _e1256 = a_13;
                    let _e1259 = sum_2;
                    sum_2 = (_e1259 + ((((_e1247.xyz * _e1250) * _e1252) * 0.5f) * (_e1255 - _e1256)));
                    continue;
                } else {
                    break;
                }
                continuing {
                    let _e1261 = m;
                    m = (_e1261 + 1i);
                }
            }
            continue;
        } else {
            break;
        }
        continuing {
            let _e1263 = slice_1;
            slice_1 = (_e1263 + 1i);
        }
    }
    let _e1268 = unnamed_1.fogData[4i][1u];
    let _e1271 = unnamed_1.fogData[2i];
    let _e1274 = sum_2;
    return ((_e1271.xyz * _e1268) * _e1274);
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
    var local_54: vec2<f32>;
    var k_5: i32;
    var local_55: vec2<f32>;

    let _e307 = unnamed.rainMap[2i][2u];
    let _e311 = unnamed.rainMap[2i][3u];
    if ((_e307 + _e311) > 0.5f) {
        let _e314 = (*limit_4);
        return vec2<f32>(0f, _e314);
    }
    let _e319 = unnamed.weatherData[1i][3u];
    count_5 = i32(_e319);
    let _e323 = unnamed.weatherData[2i];
    let _e328 = unnamed.weatherData[3i][3u];
    slant_1 = (_e323.xy / vec2(max(_e328, 0.001f)));
    let _e332 = (*limit_4);
    span_4 = vec2<f32>(_e332, 0f);
    i_8 = 0i;
    loop {
        let _e334 = i_8;
        if (_e334 < 8i) {
            let _e336 = i_8;
            let _e337 = count_5;
            if (_e336 >= _e337) {
                break;
            }
            let _e339 = i_8;
            let _e344 = unnamed.weatherData[(4i + (2i * _e339))];
            lo_2 = _e344.xyz;
            let _e346 = i_8;
            let _e351 = unnamed.weatherData[(5i + (2i * _e346))];
            hi_2 = _e351.xyz;
            let _e354 = lo_2[1u];
            let _e356 = (*eye_7)[1u];
            h_4 = (_e354 - _e356);
            let _e358 = h_4;
            edge_3 = (0.081f + (0.03f * _e358));
            let _e362 = (*ray_15)[1u];
            wider = (-0.03f * _e362);
            let _e364 = (*eye_7);
            let _e366 = slant_1;
            let _e367 = h_4;
            q_10 = (_e364.xz - (_e366 * _e367));
            let _e370 = (*ray_15);
            let _e372 = slant_1;
            let _e374 = (*ray_15)[1u];
            turn_2 = (_e370.xz + (_e372 * _e374));
            let _e377 = q_10;
            let _e378 = lo_2;
            let _e380 = (_e377 - _e378.xz);
            let _e381 = hi_2;
            let _e383 = q_10;
            let _e384 = (_e381.xz - _e383);
            let _e390 = edge_3;
            at_11 = (vec4<f32>(_e380.x, _e380.y, _e384.x, _e384.y) + vec4(_e390));
            let _e393 = turn_2;
            let _e394 = turn_2;
            let _e395 = -(_e394);
            let _e401 = wider;
            by = (vec4<f32>(_e393.x, _e393.y, _e395.x, _e395.y) + vec4(_e401));
            let _e404 = (*limit_4);
            part_3 = vec2<f32>(0f, _e404);
            let _e407 = (*ray_15)[1u];
            if (abs(_e407) > 0.000001f) {
                let _e411 = (*ray_15)[1u];
                if (_e411 > 0f) {
                    let _e413 = (*limit_4);
                    let _e414 = h_4;
                    let _e416 = (*ray_15)[1u];
                    local_54 = vec2<f32>(0f, min(_e413, (_e414 / _e416)));
                } else {
                    let _e420 = h_4;
                    let _e422 = (*ray_15)[1u];
                    let _e425 = (*limit_4);
                    local_54 = vec2<f32>(max(0f, (_e420 / _e422)), _e425);
                }
                let _e427 = local_54;
                part_3 = _e427;
            } else {
                let _e428 = h_4;
                if (_e428 < 0f) {
                    continue;
                }
            }
            k_5 = 0i;
            loop {
                let _e430 = k_5;
                if (_e430 < 4i) {
                    let _e432 = k_5;
                    let _e434 = by[_e432];
                    if (abs(_e434) > 0.000001f) {
                        let _e437 = k_5;
                        let _e439 = by[_e437];
                        if (_e439 > 0f) {
                            let _e442 = part_3[0u];
                            let _e443 = k_5;
                            let _e445 = at_11[_e443];
                            let _e447 = k_5;
                            let _e449 = by[_e447];
                            let _e453 = part_3[1u];
                            local_55 = vec2<f32>(max(_e442, (-(_e445) / _e449)), _e453);
                        } else {
                            let _e456 = part_3[0u];
                            let _e458 = part_3[1u];
                            let _e459 = k_5;
                            let _e461 = at_11[_e459];
                            let _e463 = k_5;
                            let _e465 = by[_e463];
                            local_55 = vec2<f32>(_e456, min(_e458, (-(_e461) / _e465)));
                        }
                        let _e469 = local_55;
                        part_3 = _e469;
                    } else {
                        let _e470 = k_5;
                        let _e472 = at_11[_e470];
                        if (_e472 < 0f) {
                            part_3[1u] = 0f;
                        }
                    }
                    continue;
                } else {
                    break;
                }
                continuing {
                    let _e475 = k_5;
                    k_5 = (_e475 + 1i);
                }
            }
            let _e478 = part_3[1u];
            let _e480 = part_3[0u];
            if (_e478 > _e480) {
                let _e483 = span_4[0u];
                let _e485 = part_3[0u];
                let _e488 = span_4[1u];
                let _e490 = part_3[1u];
                span_4 = vec2<f32>(min(_e483, _e485), max(_e488, _e490));
            }
            continue;
        } else {
            break;
        }
        continuing {
            let _e493 = i_8;
            i_8 = (_e493 + 1i);
        }
    }
    let _e495 = span_4;
    return _e495;
}

fn march_u0028_vf3_u003b_vf3_u003b_vf3_u003b_f1_u003b_i1_u003b_f1_u003b_vi2_u003b_vf3_u003b_f1_u003b(eye_8: ptr<function, vec3<f32>>, ray_16: ptr<function, vec3<f32>>, l_4: ptr<function, vec3<f32>>, limit_5: ptr<function, f32>, steps_1: ptr<function, i32>, offset_3: ptr<function, f32>, tile_4: ptr<function, vec2<i32>>, scattered_1: ptr<function, vec3<f32>>, transmittance: ptr<function, f32>) {
    var time_3: f32;
    var g_6: f32;
    var volumes_1: i32;
    var clouds_2: bool;
    var sunPhase: f32;
    var local_56: f32;
    var param_207: f32;
    var param_208: f32;
    var sunlit: bool;
    var rainHaze_1: f32;
    var snowHaze_1: f32;
    var lamps: bool;
    var halos: bool;
    var cover_4: vec2<f32>;
    var local_57: vec2<f32>;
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
    var local_58: f32;
    var enter_1: f32;
    var local_59: f32;
    var leave: f32;
    var early_1: vec4<f32>;
    var late_1: vec4<f32>;
    var thicker_1: f32;
    var k_6: i32;
    var share_3: f32;
    var t_7: f32;
    var dt_1: f32;
    var within: bool;
    var local_60: f32;
    var p_20: vec3<f32>;
    var fog_1: f32;
    var base: f32;
    var open_1: bool;
    var local_61: f32;
    var param_229: vec3<f32>;
    var param_230: i32;
    var local_62: f32;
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
    var local_63: f32;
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
    var phi_5792_: bool;
    var phi_5824_: bool;
    var phi_5842_: bool;
    var phi_5857_: bool;
    var phi_5887_: bool;
    var phi_5895_: bool;
    var phi_6150_: bool;
    var phi_6315_: bool;

    let _e397 = unnamed_1.fogData[0i][3u];
    time_3 = _e397;
    let _e401 = unnamed_1.fogData[3i][2u];
    g_6 = _e401;
    let _e405 = unnamed_1.fogData[5i][3u];
    volumes_1 = i32(_e405);
    let _e410 = unnamed_1.fogData[6i][1u];
    let _e411 = (_e410 > 0f);
    phi_5792_ = _e411;
    if _e411 {
        let _e415 = unnamed_1.fogData[7i][3u];
        phi_5792_ = (_e415 > 0f);
    }
    let _e418 = phi_5792_;
    clouds_2 = _e418;
    let _e419 = (*l_4);
    let _e420 = (*l_4);
    if (dot(_e419, _e420) > 0f) {
        let _e426 = unnamed_1.fogData[4i][0u];
        local_56 = _e426;
    } else {
        local_56 = 0f;
    }
    let _e427 = local_56;
    let _e429 = (*ray_16);
    let _e430 = (*l_4);
    let _e432 = g_6;
    param_207 = _e432;
    param_208 = dot(_e429, _e430);
    let _e433 = phase_u0028_f1_u003b_f1_u003b((&param_207), (&param_208));
    sunPhase = ((3.1415927f * _e427) * _e433);
    let _e435 = sunPhase;
    let _e436 = (_e435 > 0f);
    phi_5824_ = _e436;
    if _e436 {
        let _e439 = unnamed_1.fogData[48i];
        phi_5824_ = any((_e439.xyz > vec3<f32>(0f, 0f, 0f)));
    }
    let _e444 = phi_5824_;
    sunlit = _e444;
    let _e448 = unnamed.weatherData[0i][3u];
    rainHaze_1 = (0.012f * _e448);
    let _e453 = unnamed.weatherData[2i][2u];
    snowHaze_1 = (0.03f * _e453);
    let _e458 = unnamed_1.fogData[4i][1u];
    let _e459 = (_e458 > 0f);
    phi_5842_ = _e459;
    if _e459 {
        let _e463 = unnamed.localLights[0i][0u];
        phi_5842_ = (_e463 > 0.5f);
    }
    let _e466 = phi_5842_;
    lamps = _e466;
    let _e467 = lamps;
    phi_5857_ = _e467;
    if _e467 {
        let _e471 = unnamed_1.fogData[2i][3u];
        let _e472 = rainHaze_1;
        let _e474 = snowHaze_1;
        let _e479 = unnamed_1.fogData[54i][2u];
        phi_5857_ = ((((_e471 + _e472) + _e474) + _e479) > 0f);
    }
    let _e483 = phi_5857_;
    halos = _e483;
    let _e484 = rainHaze_1;
    let _e485 = snowHaze_1;
    if ((_e484 + _e485) > 0f) {
        let _e488 = (*eye_8);
        param_209 = _e488;
        let _e489 = (*ray_16);
        param_210 = _e489;
        let _e490 = (*limit_5);
        param_211 = _e490;
        let _e491 = coverSpan_u0028_vf3_u003b_vf3_u003b_f1_u003b((&param_209), (&param_210), (&param_211));
        local_57 = _e491;
    } else {
        let _e492 = (*limit_5);
        local_57 = vec2<f32>(_e492, 0f);
    }
    let _e494 = local_57;
    cover_4 = _e494;
    let _e495 = sunlit;
    let _e497 = volumes_1;
    let _e499 = (!(_e495) && (_e497 == 0i));
    phi_5887_ = _e499;
    if _e499 {
        let _e503 = unnamed_1.fogData[54i][2u];
        phi_5887_ = (_e503 <= 0f);
    }
    let _e506 = phi_5887_;
    phi_5895_ = _e506;
    if _e506 {
        let _e508 = cover_4[1u];
        let _e510 = cover_4[0u];
        phi_5895_ = (_e508 <= _e510);
    }
    let _e513 = phi_5895_;
    if _e513 {
        let _e514 = rainHaze_1;
        let _e515 = snowHaze_1;
        haze = (_e514 + _e515);
        let _e517 = (*eye_8);
        param_212 = _e517;
        let _e518 = (*ray_16);
        param_213 = _e518;
        let _e519 = (*limit_5);
        param_214 = _e519;
        let _e520 = fogDepth_u0028_vf3_u003b_vf3_u003b_f1_u003b((&param_212), (&param_213), (&param_214));
        let _e522 = haze;
        let _e523 = (*limit_5);
        (*transmittance) = exp((-(_e520) - (_e522 * _e523)));
        let _e529 = unnamed_1.fogData[2i];
        let _e533 = unnamed_1.fogData[5i];
        let _e536 = (*transmittance);
        (*scattered_1) = ((_e529.xyz * _e533.xyz) * (1f - _e536));
        let _e539 = halos;
        if _e539 {
            let _e540 = haze;
            let _e541 = (*limit_5);
            let _e544 = haze;
            let _e545 = (*limit_5);
            let _e548 = (*eye_8);
            param_215 = _e548;
            let _e549 = (*ray_16);
            param_216 = _e549;
            let _e550 = (*limit_5);
            param_217 = _e550;
            let _e551 = (*offset_3);
            param_218 = _e551;
            let _e552 = (*tile_4);
            param_219 = _e552;
            let _e553 = rainHaze_1;
            param_220 = _e553;
            let _e554 = snowHaze_1;
            param_221 = _e554;
            let _e555 = cover_4;
            param_222 = _e555;
            param_223 = (vec4<f32>(0.125f, 0.25f, 0.375f, 0.5f) * (_e540 * _e541));
            param_224 = (vec4<f32>(0.625f, 0.75f, 0.875f, 1f) * (_e544 * _e545));
            let _e556 = lampGlow_u0028_vf3_u003b_vf3_u003b_f1_u003b_f1_u003b_vi2_u003b_f1_u003b_f1_u003b_vf2_u003b_vf4_u003b_vf4_u003b((&param_215), (&param_216), (&param_217), (&param_218), (&param_219), (&param_220), (&param_221), (&param_222), (&param_223), (&param_224));
            let _e557 = (*scattered_1);
            (*scattered_1) = (_e557 + _e556);
        }
        return;
    }
    let _e559 = (*eye_8);
    param_225 = _e559;
    let _e560 = (*ray_16);
    param_226 = _e560;
    let _e561 = (*limit_5);
    param_227 = _e561;
    let _e562 = volumes_1;
    param_228 = _e562;
    let _e563 = boxSpan_u0028_vf3_u003b_vf3_u003b_f1_u003b_i1_u003b((&param_225), (&param_226), (&param_227), (&param_228));
    span_5 = _e563;
    let _e564 = (*limit_5);
    let _e565 = (*steps_1);
    even_1 = (_e564 / f32(_e565));
    let _e569 = span_5[1u];
    let _e571 = span_5[0u];
    crossed = max((_e569 - _e571), 0f);
    let _e574 = crossed;
    let _e575 = (*limit_5);
    let _e579 = crossed;
    let _e581 = crossed;
    let _e582 = even_1;
    extra = (((0.5f * (1f - (_e574 / _e575))) * _e579) / (_e581 + _e582));
    let _e585 = extra;
    let _e587 = (*limit_5);
    sparse = ((1f - _e585) / _e587);
    let _e589 = crossed;
    if (_e589 > 0f) {
        let _e591 = sparse;
        let _e592 = extra;
        let _e593 = crossed;
        local_58 = (_e591 + (_e592 / _e593));
    } else {
        let _e596 = sparse;
        local_58 = _e596;
    }
    let _e597 = local_58;
    dense = _e597;
    let _e598 = crossed;
    if (_e598 > 0f) {
        let _e601 = span_5[0u];
        let _e602 = sparse;
        local_59 = (_e601 * _e602);
    } else {
        local_59 = 2f;
    }
    let _e604 = local_59;
    enter_1 = _e604;
    let _e605 = enter_1;
    let _e606 = crossed;
    let _e607 = dense;
    leave = (_e605 + (_e606 * _e607));
    (*scattered_1) = vec3<f32>(0f, 0f, 0f);
    (*transmittance) = 1f;
    early_1 = vec4<f32>(0f, 0f, 0f, 0f);
    late_1 = vec4<f32>(0f, 0f, 0f, 0f);
    thicker_1 = 0f;
    k_6 = 0i;
    loop {
        let _e610 = k_6;
        if (_e610 < 256i) {
            let _e612 = k_6;
            let _e613 = (*steps_1);
            if (_e612 >= _e613) {
                break;
            }
            let _e615 = k_6;
            let _e617 = (*offset_3);
            let _e619 = (*steps_1);
            share_3 = ((f32(_e615) + _e617) / f32(_e619));
            let _e622 = share_3;
            let _e623 = sparse;
            t_7 = (_e622 / _e623);
            let _e625 = even_1;
            dt_1 = _e625;
            let _e626 = extra;
            if (_e626 > 0f) {
                let _e628 = share_3;
                let _e629 = enter_1;
                let _e631 = share_3;
                let _e632 = leave;
                within = ((_e628 >= _e629) && (_e631 < _e632));
                let _e635 = share_3;
                let _e636 = enter_1;
                if (_e635 >= _e636) {
                    let _e638 = within;
                    if _e638 {
                        let _e640 = span_5[0u];
                        let _e641 = share_3;
                        let _e642 = enter_1;
                        let _e644 = dense;
                        local_60 = (_e640 + ((_e641 - _e642) / _e644));
                    } else {
                        let _e648 = span_5[1u];
                        let _e649 = share_3;
                        let _e650 = leave;
                        let _e652 = sparse;
                        local_60 = (_e648 + ((_e649 - _e650) / _e652));
                    }
                    let _e655 = local_60;
                    t_7 = _e655;
                }
                let _e656 = (*steps_1);
                let _e658 = within;
                let _e659 = dense;
                let _e660 = sparse;
                dt_1 = (1f / (f32(_e656) * select(_e660, _e659, _e658)));
            }
            let _e664 = (*eye_8);
            let _e665 = (*ray_16);
            let _e666 = t_7;
            p_20 = (_e664 + (_e665 * _e666));
            let _e672 = unnamed_1.fogData[2i][3u];
            let _e676 = unnamed_1.fogData[3i][1u];
            let _e679 = p_20[1u];
            let _e683 = unnamed_1.fogData[3i][0u];
            fog_1 = (_e672 * exp((-(_e676) * max((_e679 - _e683), 0f))));
            let _e689 = fog_1;
            base = _e689;
            let _e690 = t_7;
            let _e692 = cover_4[0u];
            let _e693 = (_e690 < _e692);
            phi_6150_ = _e693;
            if !(_e693) {
                let _e695 = t_7;
                let _e697 = cover_4[1u];
                phi_6150_ = (_e695 > _e697);
            }
            let _e700 = phi_6150_;
            open_1 = _e700;
            let _e701 = rainHaze_1;
            if (_e701 > 0f) {
                let _e703 = open_1;
                if _e703 {
                    let _e704 = rainHaze_1;
                    local_61 = _e704;
                } else {
                    let _e705 = rainHaze_1;
                    let _e706 = p_20;
                    param_229 = _e706;
                    param_230 = 0i;
                    let _e707 = airCover_u0028_vf3_u003b_i1_u003b((&param_229), (&param_230));
                    local_61 = (_e705 * (1f - _e707));
                }
                let _e710 = local_61;
                let _e711 = fog_1;
                fog_1 = (_e711 + _e710);
            }
            let _e713 = snowHaze_1;
            if (_e713 > 0f) {
                let _e715 = open_1;
                if _e715 {
                    let _e716 = snowHaze_1;
                    local_62 = _e716;
                } else {
                    let _e717 = snowHaze_1;
                    let _e718 = p_20;
                    param_231 = _e718;
                    param_232 = 1i;
                    let _e719 = airCover_u0028_vf3_u003b_i1_u003b((&param_231), (&param_232));
                    local_62 = (_e717 * (1f - _e719));
                }
                let _e722 = local_62;
                let _e723 = fog_1;
                fog_1 = (_e723 + _e722);
            }
            let _e725 = p_20;
            param_233 = _e725;
            let _e726 = mistDensity_u0028_vf3_u003b((&param_233));
            let _e727 = fog_1;
            fog_1 = (_e727 + _e726);
            let _e729 = fog_1;
            extinction = _e729;
            smoke = vec3<f32>(0f, 0f, 0f);
            v_5 = 0i;
            loop {
                let _e730 = v_5;
                if (_e730 < 8i) {
                    let _e732 = v_5;
                    let _e733 = volumes_1;
                    if (_e732 >= _e733) {
                        break;
                    }
                    let _e735 = v_5;
                    param_234 = _e735;
                    let _e736 = p_20;
                    param_235 = _e736;
                    let _e737 = time_3;
                    param_236 = _e737;
                    let _e738 = volumeDensity_u0028_i1_u003b_vf3_u003b_f1_u003b((&param_234), (&param_235), (&param_236));
                    density_4 = _e738;
                    let _e739 = density_4;
                    if (_e739 <= 0f) {
                        continue;
                    }
                    let _e741 = v_5;
                    let _e747 = unnamed_1.fogData[((8i + (5i * _e741)) + 1i)];
                    material = _e747;
                    let _e748 = density_4;
                    let _e749 = extinction;
                    extinction = (_e749 + _e748);
                    let _e751 = material;
                    let _e753 = density_4;
                    let _e755 = smoke;
                    smoke = (_e755 + (_e751.xyz * _e753));
                    continue;
                } else {
                    break;
                }
                continuing {
                    let _e757 = v_5;
                    v_5 = (_e757 + 1i);
                }
            }
            let _e759 = extinction;
            if (_e759 <= 0.0000001f) {
                continue;
            }
            let _e761 = sunlit;
            if _e761 {
                let _e762 = p_20;
                param_237 = _e762;
                let _e763 = sunShadow_u0028_vf3_u003b((&param_237));
                local_63 = _e763;
            } else {
                local_63 = 0f;
            }
            let _e764 = local_63;
            sun_2 = _e764;
            let _e765 = sun_2;
            if (_e765 > 0f) {
                let _e767 = p_20;
                param_238 = _e767;
                let _e768 = smokeSun_u0028_vf3_u003b((&param_238));
                let _e769 = sun_2;
                sun_2 = (_e769 * _e768);
            }
            let _e771 = clouds_2;
            let _e772 = sun_2;
            if (_e771 && (_e772 > 0f)) {
                let _e775 = p_20;
                param_239 = _e775;
                let _e776 = (*l_4);
                param_240 = _e776;
                let _e778 = unnamed.cloudLayer;
                param_241 = _e778;
                let _e780 = unnamed.cloudMap;
                param_242 = _e780;
                let _e781 = cloudShadow_u0028_vf3_u003b_vf3_u003b_vf4_u003b_vf4_u003b((&param_239), (&param_240), (&param_241), (&param_242));
                let _e782 = sun_2;
                sun_2 = (_e782 * _e781);
            }
            let _e784 = sunPhase;
            let _e785 = sun_2;
            let _e789 = unnamed_1.fogData[48i];
            let _e794 = unnamed_1.fogData[5i];
            light_3 = ((_e789.xyz * (_e784 * _e785)) + _e794.xyz);
            let _e799 = unnamed_1.fogData[2i];
            let _e801 = fog_1;
            let _e803 = smoke;
            let _e805 = light_3;
            source_2 = (((_e799.xyz * _e801) + _e803) * _e805);
            let _e807 = lamps;
            phi_6315_ = _e807;
            if _e807 {
                let _e808 = smoke;
                phi_6315_ = any((_e808 > vec3<f32>(0f, 0f, 0f)));
            }
            let _e812 = phi_6315_;
            if _e812 {
                let _e813 = smoke;
                let _e817 = unnamed_1.fogData[4i][1u];
                let _e819 = p_20;
                param_243 = _e819;
                let _e820 = t_7;
                param_244 = _e820;
                let _e821 = (*tile_4);
                param_245 = _e821;
                let _e822 = (*ray_16);
                param_246 = _e822;
                let _e823 = g_6;
                param_247 = _e823;
                let _e824 = localScatter_u0028_vf3_u003b_f1_u003b_vi2_u003b_vf3_u003b_f1_u003b((&param_243), (&param_244), (&param_245), (&param_246), (&param_247));
                let _e826 = source_2;
                source_2 = (_e826 + ((_e813 * _e817) * _e824));
            }
            let _e828 = extinction;
            let _e830 = dt_1;
            fade = exp((-(_e828) * _e830));
            let _e833 = (*transmittance);
            let _e834 = source_2;
            let _e836 = fade;
            let _e839 = extinction;
            let _e842 = (*scattered_1);
            (*scattered_1) = (_e842 + (((_e834 * _e833) * (1f - _e836)) / vec3(_e839)));
            let _e844 = fade;
            let _e845 = (*transmittance);
            (*transmittance) = (_e845 * _e844);
            let _e847 = extinction;
            let _e848 = base;
            let _e850 = dt_1;
            let _e852 = thicker_1;
            thicker_1 = (_e852 + ((_e847 - _e848) * _e850));
            let _e854 = t_7;
            let _e855 = dt_1;
            passed = vec4((_e854 + (0.5f * _e855)));
            let _e859 = early_1;
            let _e860 = thicker_1;
            let _e862 = (*limit_5);
            let _e864 = passed;
            early_1 = select(_e859, vec4(_e860), ((vec4<f32>(0.125f, 0.25f, 0.375f, 0.5f) * _e862) >= _e864));
            let _e867 = late_1;
            let _e868 = thicker_1;
            let _e870 = (*limit_5);
            let _e872 = passed;
            late_1 = select(_e867, vec4(_e868), ((vec4<f32>(0.625f, 0.75f, 0.875f, 2f) * _e870) >= _e872));
            continue;
        } else {
            break;
        }
        continuing {
            let _e875 = k_6;
            k_6 = (_e875 + 1i);
        }
    }
    let _e877 = halos;
    if _e877 {
        let _e878 = (*eye_8);
        param_248 = _e878;
        let _e879 = (*ray_16);
        param_249 = _e879;
        let _e880 = (*limit_5);
        param_250 = _e880;
        let _e881 = (*offset_3);
        param_251 = _e881;
        let _e882 = (*tile_4);
        param_252 = _e882;
        let _e883 = rainHaze_1;
        param_253 = _e883;
        let _e884 = snowHaze_1;
        param_254 = _e884;
        let _e885 = cover_4;
        param_255 = _e885;
        let _e886 = early_1;
        param_256 = _e886;
        let _e887 = late_1;
        param_257 = _e887;
        let _e888 = lampGlow_u0028_vf3_u003b_vf3_u003b_f1_u003b_f1_u003b_vi2_u003b_f1_u003b_f1_u003b_vf2_u003b_vf4_u003b_vf4_u003b((&param_248), (&param_249), (&param_250), (&param_251), (&param_252), (&param_253), (&param_254), (&param_255), (&param_256), (&param_257));
        let _e889 = (*scattered_1);
        (*scattered_1) = (_e889 + _e888);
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
    var phi_6558_: bool;
    var phi_6575_: bool;

    let _e303 = unnamed_1.fogData[5i][3u];
    volumes_2 = i32(_e303);
    v_6 = 0i;
    loop {
        let _e305 = v_6;
        if (_e305 < 8i) {
            let _e307 = v_6;
            let _e308 = volumes_2;
            if (_e307 >= _e308) {
                break;
            }
            let _e310 = v_6;
            let _e317 = unnamed_1.fogData[((8i + (5i * _e310)) + 4i)][0u];
            if (_e317 <= 0f) {
                continue;
            }
            let _e319 = v_6;
            param_258 = _e319;
            let _e320 = (*eye_9);
            param_259 = _e320;
            let _e321 = (*ray_17);
            param_260 = _e321;
            let _e322 = (*limit_6);
            param_261 = _e322;
            let _e323 = boxPart_u0028_i1_u003b_vf3_u003b_vf3_u003b_f1_u003b((&param_258), (&param_259), (&param_260), (&param_261));
            a_14 = _e323;
            let _e324 = v_6;
            param_262 = _e324;
            let _e325 = (*eye_9);
            param_263 = _e325;
            let _e326 = (*other_1);
            param_264 = _e326.xyz;
            let _e329 = (*other_1)[3u];
            param_265 = _e329;
            let _e330 = boxPart_u0028_i1_u003b_vf3_u003b_vf3_u003b_f1_u003b((&param_262), (&param_263), (&param_264), (&param_265));
            b_9 = _e330;
            let _e332 = a_14[1u];
            let _e334 = a_14[0u];
            let _e335 = (_e332 <= _e334);
            phi_6558_ = _e335;
            if _e335 {
                let _e337 = b_9[1u];
                let _e339 = b_9[0u];
                phi_6558_ = (_e337 <= _e339);
            }
            let _e342 = phi_6558_;
            if _e342 {
                continue;
            }
            let _e344 = a_14[1u];
            let _e346 = a_14[0u];
            let _e347 = (_e344 <= _e346);
            phi_6575_ = _e347;
            if !(_e347) {
                let _e350 = b_9[1u];
                let _e352 = b_9[0u];
                phi_6575_ = (_e350 <= _e352);
            }
            let _e355 = phi_6575_;
            if _e355 {
                return false;
            }
            let _e357 = a_14[0u];
            let _e359 = b_9[0u];
            let _e363 = a_14[1u];
            let _e365 = b_9[1u];
            let _e369 = v_6;
            let _e376 = unnamed_1.fogData[((8i + (5i * _e369)) + 1i)][3u];
            if ((max(abs((_e357 - _e359)), abs((_e363 - _e365))) * _e376) > 0.05f) {
                return false;
            }
            continue;
        } else {
            break;
        }
        continuing {
            let _e379 = v_6;
            v_6 = (_e379 + 1i);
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
    var local_64: vec3<f32>;
    var middle_2: f32;
    var r2_3: f32;
    var inside_5: f32;
    var reach_2: f32;
    var depth_4: f32;
    var phi_6695_: bool;
    var phi_6817_: bool;

    let _e309 = (*eye_10)[1u];
    let _e311 = (*ray_18)[1u];
    let _e312 = (*near_2);
    let _e316 = (*eye_10)[1u];
    let _e318 = (*ray_18)[1u];
    let _e319 = (*far_2);
    low_3 = min((_e309 + (_e311 * _e312)), (_e316 + (_e318 * _e319)));
    let _e326 = unnamed_1.fogData[2i][3u];
    let _e330 = unnamed_1.fogData[3i][1u];
    let _e332 = low_3;
    let _e336 = unnamed_1.fogData[3i][0u];
    let _e345 = unnamed.weatherData[0i][3u];
    let _e351 = unnamed.weatherData[2i][2u];
    sum_3 = (((_e326 * exp((-(_e330) * max((_e332 - _e336), 0f)))) + (0.012f * _e345)) + (0.03f * _e351));
    let _e357 = unnamed_1.fogData[54i][2u];
    if (_e357 > 0f) {
        k_7 = 0i;
        loop {
            let _e359 = k_7;
            if (_e359 < 3i) {
                let _e361 = (*eye_10);
                let _e362 = (*ray_18);
                let _e363 = (*near_2);
                let _e364 = (*far_2);
                let _e365 = k_7;
                p_21 = (_e361 + (_e362 * mix(_e363, _e364, (0.5f * f32(_e365)))));
                let _e371 = p_21;
                param_266 = _e371.xz;
                let _e373 = mistAt_u0028_vf2_u003b((&param_266));
                here_2 = _e373;
                let _e375 = here_2[1u];
                let _e376 = (_e375 > 0f);
                phi_6695_ = _e376;
                if _e376 {
                    let _e378 = p_21[1u];
                    let _e380 = here_2[0u];
                    let _e384 = unnamed_1.fogData[54i][0u];
                    let _e389 = unnamed_1.fogData[54i][3u];
                    let _e393 = unnamed_1.fogData[54i][1u];
                    phi_6695_ = (_e378 < ((_e380 + _e384) + (_e389 * _e393)));
                }
                let _e398 = phi_6695_;
                if _e398 {
                    let _e402 = unnamed_1.fogData[54i][2u];
                    let _e403 = sum_3;
                    sum_3 = (_e403 + _e402);
                    break;
                }
                continue;
            } else {
                break;
            }
            continuing {
                let _e405 = k_7;
                k_7 = (_e405 + 1i);
            }
        }
    }
    let _e410 = unnamed_1.fogData[5i][3u];
    volumes_3 = i32(_e410);
    v_7 = 0i;
    loop {
        let _e412 = v_7;
        if (_e412 < 8i) {
            let _e414 = v_7;
            let _e415 = volumes_3;
            if (_e414 >= _e415) {
                break;
            }
            let _e417 = v_7;
            let _e424 = unnamed_1.fogData[((8i + (5i * _e417)) + 4i)][0u];
            if (_e424 > 0f) {
                let _e426 = v_7;
                param_267 = _e426;
                let _e427 = (*eye_10);
                param_268 = _e427;
                let _e428 = (*ray_18);
                param_269 = _e428;
                let _e429 = (*far_2);
                param_270 = _e429;
                let _e430 = boxPart_u0028_i1_u003b_vf3_u003b_vf3_u003b_f1_u003b((&param_267), (&param_268), (&param_269), (&param_270));
                part_4 = _e430;
                let _e432 = part_4[1u];
                let _e434 = part_4[0u];
                let _e435 = (*near_2);
                if (_e432 > max(_e434, _e435)) {
                    let _e438 = v_7;
                    let _e445 = unnamed_1.fogData[((8i + (5i * _e438)) + 1i)][3u];
                    let _e447 = sum_3;
                    sum_3 = (_e447 + (1.7f * _e445));
                }
                continue;
            }
            let _e449 = v_7;
            let _e455 = unnamed_1.fogData[((8i + (5i * _e449)) + 0i)];
            sphere_1 = _e455;
            let _e456 = sphere_1;
            let _e458 = (*eye_10);
            local_64 = (_e456.xyz - _e458);
            let _e460 = local_64;
            let _e461 = (*ray_18);
            middle_2 = dot(_e460, _e461);
            let _e464 = sphere_1[3u];
            let _e466 = sphere_1[3u];
            r2_3 = (_e464 * _e466);
            let _e468 = r2_3;
            let _e469 = local_64;
            let _e470 = local_64;
            let _e472 = middle_2;
            let _e473 = middle_2;
            inside_5 = (_e468 - (dot(_e469, _e470) - (_e472 * _e473)));
            let _e477 = inside_5;
            if (_e477 <= 0f) {
                continue;
            }
            let _e479 = inside_5;
            reach_2 = sqrt(_e479);
            let _e481 = inside_5;
            let _e482 = r2_3;
            depth_4 = (_e481 / _e482);
            let _e484 = middle_2;
            let _e485 = reach_2;
            let _e487 = (*far_2);
            let _e488 = ((_e484 - _e485) < _e487);
            phi_6817_ = _e488;
            if _e488 {
                let _e489 = middle_2;
                let _e490 = reach_2;
                let _e492 = (*near_2);
                phi_6817_ = ((_e489 + _e490) > _e492);
            }
            let _e495 = phi_6817_;
            if _e495 {
                let _e496 = depth_4;
                let _e498 = depth_4;
                let _e500 = v_7;
                let _e507 = unnamed_1.fogData[((8i + (5i * _e500)) + 1i)][3u];
                let _e509 = sum_3;
                sum_3 = (_e509 + (((1.7f * _e496) * _e498) * _e507));
            }
            continue;
        } else {
            break;
        }
        continuing {
            let _e511 = v_7;
            v_7 = (_e511 + 1i);
        }
    }
    let _e513 = sum_3;
    return _e513;
}

fn ndcAt_u0028_vf2_u003b_vi2_u003b(position_1: ptr<function, vec2<f32>>, size_7: ptr<function, vec2<i32>>) -> vec2<f32> {
    var ndc: vec2<f32>;

    let _e287 = (*position_1);
    let _e288 = (*size_7);
    ndc = (((_e287 / vec2<f32>(_e288)) * 2f) - vec2(1f));
    let _e295 = ndc[1u];
    ndc[1u] = -(_e295);
    let _e298 = ndc;
    return _e298;
}

fn marchedRay_u0028_vi2_u003b_vi2_u003b(at_12: ptr<function, vec2<i32>>, size_8: ptr<function, vec2<i32>>) -> vec4<f32> {
    var texel_5: vec2<i32>;
    var hit: vec4<f32>;
    var param_271: vec2<f32>;
    var param_272: vec2<i32>;
    var path: vec3<f32>;
    var dist_1: f32;
    var local_65: vec4<f32>;

    let _e293 = (*at_12);
    texel_5 = (vec2(2i) * _e293);
    let _e298 = unnamed_1.fogMatrices[0i];
    let _e299 = texel_5;
    param_271 = (vec2<f32>(_e299) + vec2(1f));
    let _e303 = (*size_8);
    param_272 = _e303;
    let _e304 = ndcAt_u0028_vf2_u003b_vi2_u003b((&param_271), (&param_272));
    let _e305 = texel_5;
    let _e306 = textureLoad(sceneDepthTexture, _e305, 0i);
    hit = (_e298 * vec4<f32>(_e304.x, _e304.y, _e306.x, 1f));
    let _e312 = hit;
    let _e315 = hit[3u];
    let _e320 = unnamed_1.fogData[0i];
    path = ((_e312.xyz / vec3(_e315)) - _e320.xyz);
    let _e323 = path;
    dist_1 = length(_e323);
    let _e325 = dist_1;
    let _e327 = dist_1;
    if ((_e325 > 0.00001f) && (_e327 < 1000000000000000000000000000000f)) {
        let _e330 = path;
        let _e331 = dist_1;
        let _e333 = (_e330 / vec3(_e331));
        let _e334 = dist_1;
        let _e338 = unnamed_1.fogData[3i][3u];
        local_65 = vec4<f32>(_e333.x, _e333.y, _e333.z, min(_e334, _e338));
    } else {
        local_65 = vec4<f32>(0f, 0f, 0f, 0f);
    }
    let _e344 = local_65;
    return _e344;
}

fn spline_u0028_f1_u003b(f_8: ptr<function, f32>) -> vec4<f32> {
    var g_7: f32;
    var f2_: f32;
    var g2_: f32;

    let _e288 = (*f_8);
    g_7 = (1f - _e288);
    let _e290 = (*f_8);
    let _e291 = (*f_8);
    f2_ = (_e290 * _e291);
    let _e293 = g_7;
    let _e294 = g_7;
    g2_ = (_e293 * _e294);
    let _e296 = g2_;
    let _e297 = g_7;
    let _e299 = f2_;
    let _e301 = (*f_8);
    let _e305 = g2_;
    let _e307 = g_7;
    let _e311 = f2_;
    let _e312 = (*f_8);
    return (vec4<f32>((_e296 * _e297), (4f - ((3f * _e299) * (2f - _e301))), (4f - ((3f * _e305) * (2f - _e307))), (_e311 * _e312)) / vec4(6f));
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
    var i_9: i32;
    var ends: array<f32, 16>;
    var param_275: vec2<i32>;
    var param_276: vec2<i32>;
    var density_5: f32;
    var param_277: vec3<f32>;
    var param_278: vec3<f32>;
    var param_279: f32;
    var param_280: f32;
    var whole_1: bool;
    var i_10: i32;
    var weight: f32;
    var marchedFog: vec4<f32>;
    var phi_6994_: bool;
    var phi_7047_: bool;

    let _e315 = (*size_9);
    last_2 = ((_e315 - vec2(1i)) >> vec2<u32>(vec2(1i)));
    let _e321 = (*texel_6);
    first_6 = (((_e321 - vec2(1i)) >> vec2<u32>(vec2(1i))) - vec2(1i));
    let _e329 = (*texel_6);
    f_9 = (vec2(0.75f) - (vec2<f32>((_e329 & vec2(1i))) * 0.5f));
    let _e337 = f_9[0u];
    param_273 = _e337;
    let _e338 = spline_u0028_f1_u003b((&param_273));
    across_3 = _e338;
    let _e340 = f_9[1u];
    param_274 = _e340;
    let _e341 = spline_u0028_f1_u003b((&param_274));
    down_1 = _e341;
    sum_4 = vec4<f32>(0f, 0f, 0f, 0f);
    total_1 = 0f;
    mean_1 = 0f;
    let _e342 = (*limit_7);
    near_3 = _e342;
    let _e343 = (*limit_7);
    far_3 = _e343;
    i_9 = 0i;
    loop {
        let _e344 = i_9;
        if (_e344 < 16i) {
            let _e346 = i_9;
            let _e347 = first_6;
            let _e348 = i_9;
            let _e350 = i_9;
            let _e355 = last_2;
            param_275 = clamp((_e347 + vec2<i32>((_e348 & 3i), (_e350 >> u32(2i)))), vec2<i32>(0i, 0i), _e355);
            let _e357 = (*size_9);
            param_276 = _e357;
            let _e358 = marchedRay_u0028_vi2_u003b_vi2_u003b((&param_275), (&param_276));
            ends[_e346] = _e358.w;
            let _e361 = near_3;
            let _e362 = i_9;
            let _e364 = ends[_e362];
            near_3 = min(_e361, _e364);
            let _e366 = far_3;
            let _e367 = i_9;
            let _e369 = ends[_e367];
            far_3 = max(_e366, _e369);
            let _e371 = i_9;
            let _e374 = across_3[(_e371 & 3i)];
            let _e375 = i_9;
            let _e379 = down_1[(_e375 >> u32(2i))];
            let _e381 = i_9;
            let _e383 = ends[_e381];
            let _e385 = mean_1;
            mean_1 = (_e385 + ((_e374 * _e379) * _e383));
            continue;
        } else {
            break;
        }
        continuing {
            let _e387 = i_9;
            i_9 = (_e387 + 1i);
        }
    }
    let _e389 = (*eye_11);
    param_277 = _e389;
    let _e390 = (*ray_19);
    param_278 = _e390;
    let _e391 = near_3;
    param_279 = _e391;
    let _e392 = far_3;
    param_280 = _e392;
    let _e393 = densest_u0028_vf3_u003b_vf3_u003b_f1_u003b_f1_u003b((&param_277), (&param_278), (&param_279), (&param_280));
    density_5 = _e393;
    let _e394 = far_3;
    let _e395 = near_3;
    let _e397 = density_5;
    let _e399 = (((_e394 - _e395) * _e397) < 0.25f);
    phi_6994_ = _e399;
    if _e399 {
        let _e400 = mean_1;
        let _e401 = (*limit_7);
        let _e404 = density_5;
        phi_6994_ = ((abs((_e400 - _e401)) * _e404) < 0.02f);
    }
    let _e408 = phi_6994_;
    whole_1 = _e408;
    i_10 = 0i;
    loop {
        let _e409 = i_10;
        if (_e409 < 16i) {
            let _e411 = i_10;
            let _e414 = across_3[(_e411 & 3i)];
            let _e415 = i_10;
            let _e419 = down_1[(_e415 >> u32(2i))];
            weight = (_e414 * _e419);
            let _e421 = first_6;
            let _e422 = i_10;
            let _e424 = i_10;
            let _e429 = last_2;
            let _e431 = textureLoad(marchedTexture, clamp((_e421 + vec2<i32>((_e422 & 3i), (_e424 >> u32(2i)))), vec2<i32>(0i, 0i), _e429), 0i);
            marchedFog = _e431;
            let _e432 = whole_1;
            let _e433 = !(_e432);
            phi_7047_ = _e433;
            if _e433 {
                let _e434 = i_10;
                let _e436 = ends[_e434];
                let _e437 = (*limit_7);
                let _e440 = density_5;
                let _e443 = marchedFog[3u];
                phi_7047_ = (((abs((_e436 - _e437)) * _e440) * _e443) > 0.035f);
            }
            let _e447 = phi_7047_;
            if _e447 {
                continue;
            }
            let _e448 = weight;
            let _e449 = marchedFog;
            let _e451 = sum_4;
            sum_4 = (_e451 + (_e449 * _e448));
            let _e453 = weight;
            let _e454 = total_1;
            total_1 = (_e454 + _e453);
            continue;
        } else {
            break;
        }
        continuing {
            let _e456 = i_10;
            i_10 = (_e456 + 1i);
        }
    }
    let _e458 = sum_4;
    let _e459 = total_1;
    (*fog_2) = (_e458 / vec4(max(_e459, 0.00001f)));
    let _e463 = total_1;
    return (_e463 > 0.15f);
}

fn blendMarched_u0028_vi2_u003b_vi2_u003b_vf3_u003b_vf3_u003b_f1_u003b_vf4_u003b(texel_7: ptr<function, vec2<i32>>, size_10: ptr<function, vec2<i32>>, eye_12: ptr<function, vec3<f32>>, ray_20: ptr<function, vec3<f32>>, limit_8: ptr<function, f32>, fog_3: ptr<function, vec4<f32>>) -> bool {
    var param_281: vec2<i32>;
    var param_282: vec2<i32>;
    var param_283: vec3<f32>;
    var param_284: vec3<f32>;
    var param_285: f32;
    var param_286: vec4<f32>;
    var last_3: vec2<i32>;
    var first_7: vec2<i32>;
    var f_10: vec2<f32>;
    var weights: vec4<f32>;
    var across_4: vec2<i32>;
    var right_1: vec2<i32>;
    var below_2: vec2<i32>;
    var a_15: vec4<f32>;
    var param_287: vec2<i32>;
    var param_288: vec2<i32>;
    var b_10: vec4<f32>;
    var param_289: vec2<i32>;
    var param_290: vec2<i32>;
    var c_8: vec4<f32>;
    var param_291: vec2<i32>;
    var param_292: vec2<i32>;
    var d_5: vec4<f32>;
    var param_293: vec2<i32>;
    var param_294: vec2<i32>;
    var ends_1: vec4<f32>;
    var near_4: f32;
    var far_4: f32;
    var density_6: f32;
    var param_295: vec3<f32>;
    var param_296: vec3<f32>;
    var param_297: f32;
    var param_298: f32;
    var param_299: vec3<f32>;
    var param_300: vec3<f32>;
    var param_301: f32;
    var param_302: vec4<f32>;
    var param_303: vec3<f32>;
    var param_304: vec3<f32>;
    var param_305: f32;
    var param_306: vec4<f32>;
    var param_307: vec3<f32>;
    var param_308: vec3<f32>;
    var param_309: f32;
    var param_310: vec4<f32>;
    var param_311: vec3<f32>;
    var param_312: vec3<f32>;
    var param_313: f32;
    var param_314: vec4<f32>;
    var sum_5: f32;
    var phi_7088_: bool;
    var phi_7248_: bool;

    let _e343 = unnamed_1.fogData[5i][3u];
    let _e344 = (_e343 <= 0f);
    phi_7088_ = _e344;
    if _e344 {
        let _e345 = (*texel_7);
        param_281 = _e345;
        let _e346 = (*size_10);
        param_282 = _e346;
        let _e347 = (*eye_12);
        param_283 = _e347;
        let _e348 = (*ray_20);
        param_284 = _e348;
        let _e349 = (*limit_8);
        param_285 = _e349;
        let _e350 = blendWide_u0028_vi2_u003b_vi2_u003b_vf3_u003b_vf3_u003b_f1_u003b_vf4_u003b((&param_281), (&param_282), (&param_283), (&param_284), (&param_285), (&param_286));
        let _e351 = param_286;
        (*fog_3) = _e351;
        phi_7088_ = _e350;
    }
    let _e353 = phi_7088_;
    if _e353 {
        return true;
    }
    let _e354 = (*size_10);
    last_3 = ((_e354 - vec2(1i)) >> vec2<u32>(vec2(1i)));
    let _e360 = (*texel_7);
    first_7 = ((_e360 - vec2(1i)) >> vec2<u32>(vec2(1i)));
    let _e366 = (*texel_7);
    f_10 = (vec2(0.75f) - (vec2<f32>((_e366 & vec2(1i))) * 0.5f));
    let _e374 = f_10[0u];
    let _e377 = f_10[1u];
    let _e381 = f_10[0u];
    let _e383 = f_10[1u];
    let _e387 = f_10[0u];
    let _e390 = f_10[1u];
    let _e393 = f_10[0u];
    let _e395 = f_10[1u];
    weights = vec4<f32>(((1f - _e374) * (1f - _e377)), (_e381 * (1f - _e383)), ((1f - _e387) * _e390), (_e393 * _e395));
    let _e398 = first_7;
    let _e401 = last_3;
    across_4 = min((_e398 + vec2(1i)), _e401);
    let _e403 = first_7;
    first_7 = max(_e403, vec2<i32>(0i, 0i));
    let _e406 = across_4[0u];
    let _e408 = first_7[1u];
    right_1 = vec2<i32>(_e406, _e408);
    let _e411 = first_7[0u];
    let _e413 = across_4[1u];
    below_2 = vec2<i32>(_e411, _e413);
    let _e415 = first_7;
    param_287 = _e415;
    let _e416 = (*size_10);
    param_288 = _e416;
    let _e417 = marchedRay_u0028_vi2_u003b_vi2_u003b((&param_287), (&param_288));
    a_15 = _e417;
    let _e418 = right_1;
    param_289 = _e418;
    let _e419 = (*size_10);
    param_290 = _e419;
    let _e420 = marchedRay_u0028_vi2_u003b_vi2_u003b((&param_289), (&param_290));
    b_10 = _e420;
    let _e421 = below_2;
    param_291 = _e421;
    let _e422 = (*size_10);
    param_292 = _e422;
    let _e423 = marchedRay_u0028_vi2_u003b_vi2_u003b((&param_291), (&param_292));
    c_8 = _e423;
    let _e424 = across_4;
    param_293 = _e424;
    let _e425 = (*size_10);
    param_294 = _e425;
    let _e426 = marchedRay_u0028_vi2_u003b_vi2_u003b((&param_293), (&param_294));
    d_5 = _e426;
    let _e428 = a_15[3u];
    let _e430 = b_10[3u];
    let _e432 = c_8[3u];
    let _e434 = d_5[3u];
    ends_1 = vec4<f32>(_e428, _e430, _e432, _e434);
    let _e436 = (*limit_8);
    let _e438 = ends_1[0u];
    let _e440 = ends_1[1u];
    let _e443 = ends_1[2u];
    let _e445 = ends_1[3u];
    near_4 = min(_e436, min(min(_e438, _e440), min(_e443, _e445)));
    let _e449 = (*limit_8);
    let _e451 = ends_1[0u];
    let _e453 = ends_1[1u];
    let _e456 = ends_1[2u];
    let _e458 = ends_1[3u];
    far_4 = max(_e449, max(max(_e451, _e453), max(_e456, _e458)));
    let _e462 = (*eye_12);
    param_295 = _e462;
    let _e463 = (*ray_20);
    param_296 = _e463;
    let _e464 = near_4;
    param_297 = _e464;
    let _e465 = far_4;
    param_298 = _e465;
    let _e466 = densest_u0028_vf3_u003b_vf3_u003b_f1_u003b_f1_u003b((&param_295), (&param_296), (&param_297), (&param_298));
    density_6 = _e466;
    let _e467 = far_4;
    let _e468 = near_4;
    let _e470 = density_6;
    let _e472 = (((_e467 - _e468) * _e470) > 0.25f);
    phi_7248_ = _e472;
    if !(_e472) {
        let _e474 = weights;
        let _e475 = ends_1;
        let _e477 = (*limit_8);
        let _e480 = density_6;
        phi_7248_ = ((abs((dot(_e474, _e475) - _e477)) * _e480) > 0.02f);
    }
    let _e484 = phi_7248_;
    if _e484 {
        let _e485 = ends_1;
        let _e486 = (*limit_8);
        let _e490 = density_6;
        let _e494 = weights;
        weights = (_e494 * select(vec4<f32>(0f, 0f, 0f, 0f), vec4<f32>(1f, 1f, 1f, 1f), ((abs((_e485 - vec4(_e486))) * _e490) <= vec4<f32>(0.02f, 0.02f, 0.02f, 0.02f))));
    }
    let _e499 = unnamed_1.fogData[5i][3u];
    if (_e499 > 0f) {
        let _e501 = (*eye_12);
        param_299 = _e501;
        let _e502 = (*ray_20);
        param_300 = _e502;
        let _e503 = (*limit_8);
        param_301 = _e503;
        let _e504 = a_15;
        param_302 = _e504;
        let _e505 = sameBoxes_u0028_vf3_u003b_vf3_u003b_f1_u003b_vf4_u003b((&param_299), (&param_300), (&param_301), (&param_302));
        let _e507 = (*eye_12);
        param_303 = _e507;
        let _e508 = (*ray_20);
        param_304 = _e508;
        let _e509 = (*limit_8);
        param_305 = _e509;
        let _e510 = b_10;
        param_306 = _e510;
        let _e511 = sameBoxes_u0028_vf3_u003b_vf3_u003b_f1_u003b_vf4_u003b((&param_303), (&param_304), (&param_305), (&param_306));
        let _e513 = (*eye_12);
        param_307 = _e513;
        let _e514 = (*ray_20);
        param_308 = _e514;
        let _e515 = (*limit_8);
        param_309 = _e515;
        let _e516 = c_8;
        param_310 = _e516;
        let _e517 = sameBoxes_u0028_vf3_u003b_vf3_u003b_f1_u003b_vf4_u003b((&param_307), (&param_308), (&param_309), (&param_310));
        let _e519 = (*eye_12);
        param_311 = _e519;
        let _e520 = (*ray_20);
        param_312 = _e520;
        let _e521 = (*limit_8);
        param_313 = _e521;
        let _e522 = d_5;
        param_314 = _e522;
        let _e523 = sameBoxes_u0028_vf3_u003b_vf3_u003b_f1_u003b_vf4_u003b((&param_311), (&param_312), (&param_313), (&param_314));
        let _e526 = weights;
        weights = (_e526 * vec4<f32>(select(0f, 1f, _e505), select(0f, 1f, _e511), select(0f, 1f, _e517), select(0f, 1f, _e523)));
    }
    let _e528 = weights;
    sum_5 = dot(_e528, vec4<f32>(1f, 1f, 1f, 1f));
    let _e530 = sum_5;
    if (_e530 <= 0f) {
        return false;
    }
    let _e533 = weights[0u];
    let _e534 = first_7;
    let _e535 = textureLoad(marchedTexture, _e534, 0i);
    let _e538 = weights[1u];
    let _e539 = right_1;
    let _e540 = textureLoad(marchedTexture, _e539, 0i);
    let _e544 = weights[2u];
    let _e545 = below_2;
    let _e546 = textureLoad(marchedTexture, _e545, 0i);
    let _e550 = weights[3u];
    let _e551 = across_4;
    let _e552 = textureLoad(marchedTexture, _e551, 0i);
    let _e555 = sum_5;
    (*fog_3) = (((((_e535 * _e533) + (_e540 * _e538)) + (_e546 * _e544)) + (_e552 * _e550)) / vec4(_e555));
    return true;
}

fn dither_u0028_vf2_u003b(p_22: ptr<function, vec2<f32>>) -> f32 {
    let _e285 = (*p_22);
    return fract((52.982918f * fract(dot(_e285, vec2<f32>(0.06711056f, 0.00583715f)))));
}

fn unitOr_u0028_vf3_u003b_vf3_u003b(v_8: ptr<function, vec3<f32>>, fallback: ptr<function, vec3<f32>>) -> vec3<f32> {
    var length2_: f32;
    var local_66: vec3<f32>;

    let _e288 = (*v_8);
    let _e289 = (*v_8);
    length2_ = dot(_e288, _e289);
    let _e291 = length2_;
    if (_e291 > 0.00000000000000000001f) {
        let _e293 = (*v_8);
        let _e294 = length2_;
        local_66 = (_e293 * inverseSqrt(_e294));
    } else {
        let _e297 = (*fallback);
        local_66 = _e297;
    }
    let _e298 = local_66;
    return _e298;
}

fn main_1() {
    var size_11: vec2<i32>;
    var texel_8: vec2<i32>;
    var local_67: vec2<i32>;
    var position_2: vec2<f32>;
    var local_68: vec2<f32>;
    var ndc_1: vec2<f32>;
    var param_315: vec2<f32>;
    var param_316: vec2<i32>;
    var d_6: f32;
    var sky_1: bool;
    var hit_1: vec4<f32>;
    var eye_13: vec3<f32>;
    var l_5: vec3<f32>;
    var param_317: vec3<f32>;
    var param_318: vec3<f32>;
    var sunScale: f32;
    var local_69: f32;
    var path_1: vec3<f32>;
    var dist_2: f32;
    var ray_21: vec3<f32>;
    var time_4: f32;
    var limit_9: f32;
    var steps_2: i32;
    var rows_1: vec2<f32>;
    var local_70: i32;
    var offset_4: f32;
    var param_319: vec2<f32>;
    var grid_3: vec4<f32>;
    var tile_5: vec2<i32>;
    var clouds_3: bool;
    var blended: vec4<f32>;
    var param_320: vec2<i32>;
    var param_321: vec2<i32>;
    var param_322: vec3<f32>;
    var param_323: vec3<f32>;
    var param_324: f32;
    var param_325: vec4<f32>;
    var scattered_2: vec3<f32>;
    var transmittance_1: f32;
    var param_326: vec3<f32>;
    var param_327: vec3<f32>;
    var param_328: vec3<f32>;
    var param_329: f32;
    var param_330: i32;
    var param_331: f32;
    var param_332: vec2<i32>;
    var param_333: vec3<f32>;
    var param_334: f32;
    var clearing_1: f32;
    var smoke_1: vec4<f32>;
    var air: vec4<f32>;
    var smokeAt: f32;
    var layered: vec4<f32>;
    var weight_1: f32;
    var param_335: vec3<f32>;
    var param_336: vec3<f32>;
    var param_337: vec3<f32>;
    var param_338: f32;
    var param_339: i32;
    var param_340: f32;
    var param_341: vec2<i32>;
    var param_342: vec3<f32>;
    var param_343: f32;
    var layer_5: bool;
    var span_6: vec2<f32>;
    var param_344: vec3<f32>;
    var param_345: vec3<f32>;
    var cloud_1: vec4<f32>;
    var uv_7: vec2<f32>;
    var right_2: vec4<f32>;
    var param_346: vec2<f32>;
    var param_347: vec2<i32>;
    var down_2: vec4<f32>;
    var param_348: vec2<f32>;
    var param_349: vec2<i32>;
    var param_350: vec2<f32>;
    var param_351: vec3<f32>;
    var param_352: vec3<f32>;
    var param_353: vec3<f32>;
    var param_354: vec2<f32>;
    var param_355: vec3<f32>;
    var param_356: vec3<f32>;
    var param_357: vec2<f32>;
    var param_358: f32;
    var glow_3: vec3<f32>;
    var pixelAngle_1: f32;
    var flakes: vec4<f32>;
    var param_359: vec3<f32>;
    var param_360: vec3<f32>;
    var param_361: f32;
    var param_362: f32;
    var param_363: vec3<f32>;
    var param_364: vec2<i32>;
    var param_365: bool;
    var param_366: f32;
    var param_367: f32;
    var param_368: f32;
    var param_369: vec3<f32>;
    var radiance_1: vec3<f32>;
    var nearer: vec3<f32>;
    var open_2: f32;
    var coverage_1: f32;
    var display: vec3<f32>;
    var param_370: vec3<f32>;
    var param_371: f32;
    var param_372: vec3<f32>;
    var param_373: f32;
    var added: vec3<f32>;
    var param_374: vec3<f32>;
    var veil: f32;
    var phi_8102_: bool;
    var phi_8186_: bool;
    var phi_8207_: bool;
    var phi_8293_: bool;
    var phi_8409_: bool;
    var phi_8410_: bool;

    let _e394 = textureDimensions(sceneDepthTexture, 0i);
    size_11 = vec2<i32>(_e394);
    let _e399 = unnamed_1.fogData[52i][3u];
    if (i32(_e399) == 1i) {
        let _e402 = gl_FragCoord_1;
        local_67 = (vec2(2i) * vec2<i32>(_e402.xy));
    } else {
        let _e407 = gl_FragCoord_1;
        local_67 = vec2<i32>(_e407.xy);
    }
    let _e410 = local_67;
    let _e411 = size_11;
    texel_8 = min(_e410, (_e411 - vec2(1i)));
    let _e418 = unnamed_1.fogData[52i][3u];
    if (i32(_e418) == 1i) {
        let _e421 = texel_8;
        local_68 = (vec2<f32>(_e421) + vec2(1f));
    } else {
        let _e425 = gl_FragCoord_1;
        local_68 = _e425.xy;
    }
    let _e427 = local_68;
    position_2 = _e427;
    let _e428 = position_2;
    param_315 = _e428;
    let _e429 = size_11;
    param_316 = _e429;
    let _e430 = ndcAt_u0028_vf2_u003b_vi2_u003b((&param_315), (&param_316));
    ndc_1 = _e430;
    let _e431 = texel_8;
    let _e432 = textureLoad(sceneDepthTexture, _e431, 0i);
    d_6 = _e432.x;
    let _e434 = d_6;
    sky_1 = (_e434 <= 0f);
    let _e438 = unnamed_1.fogMatrices[0i];
    let _e439 = ndc_1;
    let _e440 = d_6;
    hit_1 = (_e438 * vec4<f32>(_e439.x, _e439.y, _e440, 1f));
    let _e447 = unnamed_1.fogData[0i];
    eye_13 = _e447.xyz;
    let _e451 = unnamed_1.fogData[1i];
    param_317 = _e451.xyz;
    param_318 = vec3<f32>(0f, 0f, 0f);
    let _e453 = unitOr_u0028_vf3_u003b_vf3_u003b((&param_317), (&param_318));
    l_5 = _e453;
    let _e454 = l_5;
    let _e455 = l_5;
    if (dot(_e454, _e455) > 0f) {
        let _e461 = unnamed_1.fogData[4i][0u];
        local_69 = _e461;
    } else {
        local_69 = 0f;
    }
    let _e462 = local_69;
    sunScale = _e462;
    let _e463 = hit_1;
    let _e466 = hit_1[3u];
    let _e469 = eye_13;
    path_1 = ((_e463.xyz / vec3(_e466)) - _e469);
    let _e471 = path_1;
    dist_2 = length(_e471);
    let _e473 = dist_2;
    let _e475 = !((_e473 > 0.00001f));
    phi_8102_ = _e475;
    if !(_e475) {
        let _e477 = dist_2;
        phi_8102_ = !((_e477 < 1000000000000000000000000000000f));
    }
    let _e481 = phi_8102_;
    if _e481 {
        pixel = vec4<f32>(0f, 0f, 0f, 1f);
        return;
    }
    let _e482 = path_1;
    let _e483 = dist_2;
    ray_21 = (_e482 / vec3(_e483));
    let _e489 = unnamed_1.fogData[0i][3u];
    time_4 = _e489;
    let _e490 = dist_2;
    let _e494 = unnamed_1.fogData[3i][3u];
    limit_9 = min(_e490, _e494);
    let _e499 = unnamed_1.fogData[4i][2u];
    steps_2 = max(i32(_e499), 1i);
    let _e502 = gl_FragCoord_1;
    rows_1 = _e502.xy;
    let _e507 = unnamed_1.fogData[52i][3u];
    if (i32(_e507) == 1i) {
        let _e511 = size_11[1u];
        local_70 = ((_e511 + 1i) / 2i);
    } else {
        let _e515 = size_11[1u];
        local_70 = _e515;
    }
    let _e516 = local_70;
    let _e519 = rows_1[1u];
    rows_1[1u] = (f32(_e516) - _e519);
    let _e522 = rows_1;
    param_319 = _e522;
    let _e523 = dither_u0028_vf2_u003b((&param_319));
    let _e527 = unnamed_1.fogData[52i][3u];
    offset_4 = fract((_e523 + fract(_e527)));
    let _e533 = unnamed.localLights[1i];
    grid_3 = _e533;
    let _e534 = ndc_1;
    let _e538 = grid_3;
    let _e542 = grid_3;
    tile_5 = vec2<i32>(clamp(floor((((_e534 * 0.5f) + vec2(0.5f)) * _e538.xy)), vec2<f32>(0f, 0f), max((_e542.xy - vec2(1f)), vec2<f32>(0f, 0f))));
    let _e552 = unnamed_1.fogData[6i][1u];
    let _e553 = (_e552 > 0f);
    phi_8186_ = _e553;
    if _e553 {
        let _e557 = unnamed_1.fogData[7i][3u];
        phi_8186_ = (_e557 > 0f);
    }
    let _e560 = phi_8186_;
    clouds_3 = _e560;
    blended = vec4<f32>(0f, 0f, 0f, 0f);
    let _e564 = unnamed_1.fogData[52i][3u];
    let _e566 = (i32(_e564) == 2i);
    phi_8207_ = _e566;
    if _e566 {
        let _e567 = texel_8;
        param_320 = _e567;
        let _e568 = size_11;
        param_321 = _e568;
        let _e569 = eye_13;
        param_322 = _e569;
        let _e570 = ray_21;
        param_323 = _e570;
        let _e571 = limit_9;
        param_324 = _e571;
        let _e572 = blendMarched_u0028_vi2_u003b_vi2_u003b_vf3_u003b_vf3_u003b_f1_u003b_vf4_u003b((&param_320), (&param_321), (&param_322), (&param_323), (&param_324), (&param_325));
        let _e573 = param_325;
        blended = _e573;
        phi_8207_ = _e572;
    }
    let _e575 = phi_8207_;
    if _e575 {
        let _e576 = blended;
        scattered_2 = _e576.xyz;
        let _e579 = blended[3u];
        transmittance_1 = _e579;
    } else {
        let _e580 = eye_13;
        param_326 = _e580;
        let _e581 = ray_21;
        param_327 = _e581;
        let _e582 = l_5;
        param_328 = _e582;
        let _e583 = limit_9;
        param_329 = _e583;
        let _e584 = steps_2;
        param_330 = _e584;
        let _e585 = offset_4;
        param_331 = _e585;
        let _e586 = tile_5;
        param_332 = _e586;
        march_u0028_vf3_u003b_vf3_u003b_vf3_u003b_f1_u003b_i1_u003b_f1_u003b_vi2_u003b_vf3_u003b_f1_u003b((&param_326), (&param_327), (&param_328), (&param_329), (&param_330), (&param_331), (&param_332), (&param_333), (&param_334));
        let _e587 = param_333;
        scattered_2 = _e587;
        let _e588 = param_334;
        transmittance_1 = _e588;
    }
    let _e592 = unnamed_1.fogData[52i][3u];
    if (i32(_e592) == 1i) {
        let _e595 = scattered_2;
        let _e598 = clamp(_e595, vec3(0f), vec3(65504f));
        let _e599 = transmittance_1;
        pixel = vec4<f32>(_e598.x, _e598.y, _e598.z, _e599);
        return;
    }
    let _e604 = transmittance_1;
    clearing_1 = _e604;
    smoke_1 = vec4<f32>(0f, 0f, 0f, 0f);
    air = vec4<f32>(0f, 0f, 0f, 1f);
    let _e605 = dist_2;
    smokeAt = _e605;
    let _e609 = unnamed_1.fogData[48i][3u];
    if (i32(_e609) > 0i) {
        let _e612 = texel_8;
        let _e613 = textureLoad(resolvedSmokeTexture, _e612, 0i);
        smoke_1 = _e613;
        let _e615 = smoke_1[3u];
        smoke_1[3u] = clamp(_e615, 0f, 1f);
        let _e618 = scattered_2;
        let _e619 = transmittance_1;
        air = vec4<f32>(_e618.x, _e618.y, _e618.z, _e619);
        let _e625 = smoke_1[3u];
        let _e626 = (_e625 > 0f);
        phi_8293_ = _e626;
        if !(_e626) {
            let _e628 = smoke_1;
            phi_8293_ = any((_e628.xyz > vec3<f32>(0f, 0f, 0f)));
        }
        let _e633 = phi_8293_;
        if _e633 {
            let _e634 = texel_8;
            let _e635 = textureLoad(accumulationLayerTexture, _e634, 0i);
            layered = _e635;
            let _e639 = unnamed_1.fogData[48i][3u];
            let _e644 = layered[((i32(_e639) - 1i) / 4i)];
            weight_1 = _e644;
            let _e645 = weight_1;
            if (_e645 > 0.0001f) {
                let _e650 = unnamed_1.fogData[48i][3u];
                let _e655 = layered[((i32(_e650) - 1i) & 3i)];
                let _e656 = weight_1;
                let _e658 = dist_2;
                smokeAt = clamp((_e655 / _e656), 0.001f, _e658);
            }
            let _e660 = smokeAt;
            let _e661 = limit_9;
            if (_e660 < _e661) {
                let _e663 = steps_2;
                let _e666 = eye_13;
                param_335 = _e666;
                let _e667 = ray_21;
                param_336 = _e667;
                let _e668 = l_5;
                param_337 = _e668;
                let _e669 = smokeAt;
                param_338 = _e669;
                param_339 = clamp((_e663 / 3i), 1i, 16i);
                let _e670 = offset_4;
                param_340 = _e670;
                let _e671 = tile_5;
                param_341 = _e671;
                march_u0028_vf3_u003b_vf3_u003b_vf3_u003b_f1_u003b_i1_u003b_f1_u003b_vi2_u003b_vf3_u003b_f1_u003b((&param_335), (&param_336), (&param_337), (&param_338), (&param_339), (&param_340), (&param_341), (&param_342), (&param_343));
                let _e672 = param_342;
                air[0u] = _e672.x;
                air[1u] = _e672.y;
                air[2u] = _e672.z;
                let _e679 = param_343;
                air[3u] = _e679;
            }
        }
    }
    let _e684 = unnamed_1.fogData[6i][1u];
    layer_5 = (_e684 > 0f);
    if NO_CLOUD_SHADOWS {
        layer_5 = false;
    }
    let _e686 = layer_5;
    if _e686 {
        let _e687 = eye_13;
        param_344 = _e687;
        let _e688 = ray_21;
        param_345 = _e688;
        let _e689 = cloudSpan_u0028_vf3_u003b_vf3_u003b((&param_344), (&param_345));
        span_6 = _e689;
        let _e690 = sky_1;
        if !(_e690) {
            let _e693 = span_6[1u];
            let _e694 = dist_2;
            span_6[1u] = min(_e693, _e694);
        }
        let _e698 = span_6[1u];
        let _e700 = span_6[0u];
        if (_e698 > _e700) {
            cloud_1 = vec4<f32>(0f, 0f, 0f, -1f);
            let _e705 = unnamed_1.fogData[49i][3u];
            let _e706 = (_e705 > 0.5f);
            phi_8410_ = _e706;
            if _e706 {
                let _e707 = sky_1;
                phi_8409_ = _e707;
                if !(_e707) {
                    let _e709 = dist_2;
                    let _e711 = span_6[1u];
                    phi_8409_ = (_e709 > _e711);
                }
                let _e714 = phi_8409_;
                phi_8410_ = _e714;
            }
            let _e716 = phi_8410_;
            if _e716 {
                let _e717 = gl_FragCoord_1;
                let _e719 = size_11;
                uv_7 = (_e717.xy / vec2<f32>(_e719));
                let _e725 = unnamed_1.fogData[50i][2u];
                if (_e725 > 0f) {
                    let _e729 = unnamed_1.fogMatrices[0i];
                    let _e730 = gl_FragCoord_1;
                    param_346 = (_e730.xy + vec2<f32>(1f, 0f));
                    let _e733 = size_11;
                    param_347 = _e733;
                    let _e734 = ndcAt_u0028_vf2_u003b_vi2_u003b((&param_346), (&param_347));
                    let _e735 = d_6;
                    right_2 = (_e729 * vec4<f32>(_e734.x, _e734.y, _e735, 1f));
                    let _e742 = unnamed_1.fogMatrices[0i];
                    let _e743 = gl_FragCoord_1;
                    param_348 = (_e743.xy + vec2<f32>(0f, 1f));
                    let _e746 = size_11;
                    param_349 = _e746;
                    let _e747 = ndcAt_u0028_vf2_u003b_vi2_u003b((&param_348), (&param_349));
                    let _e748 = d_6;
                    down_2 = (_e742 * vec4<f32>(_e747.x, _e747.y, _e748, 1f));
                    let _e753 = right_2;
                    let _e756 = right_2[3u];
                    let _e759 = eye_13;
                    let _e762 = ray_21;
                    let _e765 = size_11[0u];
                    let _e768 = down_2;
                    let _e771 = down_2[3u];
                    let _e774 = eye_13;
                    let _e777 = ray_21;
                    let _e780 = size_11[1u];
                    let _e783 = uv_7;
                    param_350 = _e783;
                    let _e784 = ray_21;
                    param_351 = _e784;
                    param_352 = ((normalize(((_e753.xyz / vec3(_e756)) - _e759)) - _e762) * f32(_e765));
                    param_353 = ((normalize(((_e768.xyz / vec3(_e771)) - _e774)) - _e777) * f32(_e780));
                    let _e785 = cloudStrokes_u0028_vf2_u003b_vf3_u003b_vf3_u003b_vf3_u003b((&param_350), (&param_351), (&param_352), (&param_353));
                    cloud_1 = _e785;
                } else {
                    let _e786 = uv_7;
                    param_354 = _e786;
                    let _e787 = cloudPicture_u0028_vf2_u003b((&param_354));
                    cloud_1 = _e787;
                }
            }
            let _e789 = cloud_1[3u];
            if (_e789 < 0f) {
                let _e791 = eye_13;
                param_355 = _e791;
                let _e792 = ray_21;
                param_356 = _e792;
                let _e793 = span_6;
                param_357 = _e793;
                let _e794 = offset_4;
                param_358 = _e794;
                let _e795 = marchClouds_u0028_vf3_u003b_vf3_u003b_vf2_u003b_f1_u003b((&param_355), (&param_356), (&param_357), (&param_358));
                cloud_1 = _e795;
            }
            let _e796 = transmittance_1;
            let _e797 = cloud_1;
            let _e800 = scattered_2;
            scattered_2 = (_e800 + (_e797.xyz * _e796));
            let _e803 = cloud_1[3u];
            let _e804 = transmittance_1;
            transmittance_1 = (_e804 * _e803);
            let _e806 = smokeAt;
            let _e808 = span_6[1u];
            if (_e806 > _e808) {
                let _e810 = air;
                let _e813 = air[3u];
                let _e814 = cloud_1;
                let _e817 = (_e810.xyz + (_e814.xyz * _e813));
                let _e819 = air[3u];
                let _e821 = cloud_1[3u];
                air = vec4<f32>(_e817.x, _e817.y, _e817.z, (_e819 * _e821));
            }
        }
    }
    glow_3 = vec3<f32>(0f, 0f, 0f);
    let _e830 = unnamed.weatherData[21i][0u];
    let _e834 = unnamed.weatherData[21i][1u];
    if ((_e830 + _e834) > 0f) {
        let _e840 = unnamed_1.fogMatrices[0i][0];
        let _e845 = size_11[0u];
        let _e848 = hit_1[3u];
        let _e850 = dist_2;
        pixelAngle_1 = ((2f * length(_e840.xyz)) / (f32(_e845) * max((abs(_e848) * _e850), 0.00000000000000000001f)));
        let _e855 = eye_13;
        param_359 = _e855;
        let _e856 = ray_21;
        param_360 = _e856;
        let _e857 = dist_2;
        param_361 = _e857;
        let _e858 = time_4;
        param_362 = _e858;
        let _e859 = l_5;
        param_363 = _e859;
        let _e860 = tile_5;
        param_364 = _e860;
        let _e861 = clouds_3;
        param_365 = _e861;
        let _e862 = clearing_1;
        param_366 = _e862;
        let _e863 = limit_9;
        param_367 = _e863;
        let _e864 = pixelAngle_1;
        param_368 = _e864;
        let _e865 = precipitation_u0028_vf3_u003b_vf3_u003b_f1_u003b_f1_u003b_vf3_u003b_vi2_u003b_b1_u003b_f1_u003b_f1_u003b_f1_u003b_vf3_u003b((&param_359), (&param_360), (&param_361), (&param_362), (&param_363), (&param_364), (&param_365), (&param_366), (&param_367), (&param_368), (&param_369));
        let _e866 = param_369;
        glow_3 = _e866;
        flakes = _e865;
        let _e867 = scattered_2;
        let _e869 = flakes[3u];
        let _e872 = flakes;
        scattered_2 = ((_e867 * (1f - _e869)) + _e872.xyz);
        let _e876 = flakes[3u];
        let _e878 = transmittance_1;
        transmittance_1 = (_e878 * (1f - _e876));
        let _e880 = air;
        let _e883 = flakes[3u];
        let _e886 = flakes;
        let _e888 = ((_e880.xyz * (1f - _e883)) + _e886.xyz);
        let _e890 = air[3u];
        let _e892 = flakes[3u];
        air = vec4<f32>(_e888.x, _e888.y, _e888.z, (_e890 * (1f - _e892)));
        let _e902 = unnamed_1.fogData[1i][3u];
        let _e903 = glow_3;
        glow_3 = (_e903 * _e902);
    }
    let _e905 = scattered_2;
    let _e909 = unnamed_1.fogData[1i][3u];
    radiance_1 = (_e905 * _e909);
    let _e911 = air;
    let _e916 = unnamed_1.fogData[1i][3u];
    nearer = (_e911.xyz * _e916);
    let _e919 = smoke_1[3u];
    open_2 = (1f - _e919);
    let _e924 = unnamed_1.fogData[4i][3u];
    if (_e924 > 0.5f) {
        let _e926 = radiance_1;
        let _e927 = open_2;
        let _e929 = nearer;
        let _e931 = smoke_1[3u];
        let _e934 = smoke_1;
        let _e937 = air[3u];
        let _e940 = glow_3;
        let _e944 = clamp(((((_e926 * _e927) + (_e929 * _e931)) + (_e934.xyz * _e937)) + _e940), vec3(0f), vec3(65504f));
        let _e945 = transmittance_1;
        let _e946 = open_2;
        pixel = vec4<f32>(_e944.x, _e944.y, _e944.z, (_e945 * _e946));
        return;
    }
    let _e952 = transmittance_1;
    coverage_1 = (1f - _e952);
    let _e954 = radiance_1;
    param_370 = _e954;
    let _e955 = coverage_1;
    param_371 = _e955;
    let _e956 = fogDisplay_u0028_vf3_u003b_f1_u003b((&param_370), (&param_371));
    display = _e956;
    let _e957 = display;
    let _e958 = offset_4;
    let _e961 = coverage_1;
    display = max((_e957 + vec3((((_e958 - 0.5f) / 255f) * _e961))), vec3(0f));
    let _e970 = unnamed_1.fogData[48i][3u];
    if (i32(_e970) > 0i) {
        let _e973 = display;
        let _e974 = open_2;
        let _e977 = air[3u];
        let _e979 = nearer;
        param_372 = _e979;
        param_373 = (1f - _e977);
        let _e980 = fogDisplay_u0028_vf3_u003b_f1_u003b((&param_372), (&param_373));
        let _e982 = smoke_1[3u];
        let _e985 = smoke_1;
        let _e988 = air[3u];
        display = (((_e973 * _e974) + (_e980 * _e982)) + (_e985.xyz * _e988));
    }
    let _e991 = glow_3;
    param_374 = _e991;
    let _e992 = linearToSrgb_u0028_vf3_u003b((&param_374));
    added = (_e992 * 0.5f);
    let _e995 = added[0u];
    let _e997 = added[1u];
    let _e999 = added[2u];
    veil = min(_e995, min(_e997, _e999));
    let _e1002 = display;
    let _e1003 = veil;
    let _e1006 = added;
    let _e1007 = ((_e1002 * (1f - _e1003)) + _e1006);
    let _e1008 = transmittance_1;
    let _e1009 = open_2;
    let _e1011 = veil;
    pixel = vec4<f32>(_e1007.x, _e1007.y, _e1007.z, ((_e1008 * _e1009) * (1f - _e1011)));
    return;
}

@fragment
fn main(@builtin(position) gl_FragCoord: vec4<f32>) -> @location(0) vec4<f32> {
    gl_FragCoord_1 = gl_FragCoord;
    main_1();
    let _e3 = pixel;
    return _e3;
}
