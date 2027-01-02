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
@id(17) override NO_LAMP_PATTERNS: bool = false;
@id(2) override NO_CLOUD_SHADOWS: bool = false;

var<private> airStep: f32;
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
    let _e305 = (*c);
    (*c) = clamp(_e305, vec3(0f), vec3(1f));
    let _e309 = (*c);
    let _e314 = (*c);
    let _e316 = (*c);
    return select(((pow(_e309, vec3<f32>(0.41666666f, 0.41666666f, 0.41666666f)) * 1.055f) - vec3(0.055f)), (_e314 * 12.92f), (_e316 <= vec3<f32>(0.0031308f, 0.0031308f, 0.0031308f)));
}

fn fogDisplay_u0028_vf3_u003b_f1_u003b(radiance: ptr<function, vec3<f32>>, coverage: ptr<function, f32>) -> vec3<f32> {
    var local: vec3<f32>;
    var param: vec3<f32>;

    let _e308 = (*coverage);
    if (_e308 > 0.00001f) {
        let _e310 = (*radiance);
        let _e311 = (*coverage);
        param = (_e310 / vec3(_e311));
        let _e314 = linearToSrgb_u0028_vf3_u003b((&param));
        let _e315 = (*coverage);
        local = (_e314 * _e315);
    } else {
        local = vec3<f32>(0f, 0f, 0f);
    }
    let _e317 = local;
    return _e317;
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
    var phi_443_: bool;
    var phi_451_: bool;

    let _e319 = (*layer)[1u];
    let _e320 = (_e319 <= 0f);
    phi_443_ = _e320;
    if !(_e320) {
        let _e323 = (*map)[3u];
        phi_443_ = (_e323 <= 0f);
    }
    let _e326 = phi_443_;
    phi_451_ = _e326;
    if !(_e326) {
        let _e329 = (*l)[1u];
        phi_451_ = (_e329 <= 0.01f);
    }
    let _e332 = phi_451_;
    if _e332 {
        return 1f;
    }
    let _e334 = (*p)[1u];
    let _e336 = (*layer)[0u];
    let _e339 = (*layer)[1u];
    h = max(((_e334 - _e336) / _e339), 0f);
    let _e342 = h;
    if (_e342 >= 1f) {
        return 1f;
    }
    let _e344 = (*p);
    let _e346 = (*l);
    let _e349 = (*layer)[0u];
    let _e351 = (*p)[1u];
    let _e354 = (*l)[1u];
    let _e358 = (*layer);
    let _e362 = (*map)[0u];
    at = ((((_e344.xz + (_e346.xz * ((_e349 - _e351) / _e354))) - _e358.zw) * _e362) - vec2(0.5f));
    let _e366 = at;
    side = abs(((_e366 / vec2(127.5f)) - vec2(1f)));
    let _e373 = side[0u];
    let _e375 = side[1u];
    inside = (1f - smoothstep(0.85f, 0.99f, max(_e373, _e375)));
    let _e380 = (*map)[2u];
    light = _e380;
    let _e381 = inside;
    if (_e381 > 0f) {
        let _e383 = at;
        let _e386 = (*map)[1u];
        texel = (vec2<i32>(_e383) + vec2<i32>(i32(_e386), 0i));
        let _e390 = at;
        f = fract(_e390);
        let _e392 = texel;
        let _e393 = textureLoad(localLightDataTexture, _e392, 0i);
        let _e394 = texel;
        let _e396 = textureLoad(localLightDataTexture, (_e394 + vec2<i32>(1i, 0i)), 0i);
        let _e398 = f[0u];
        let _e401 = texel;
        let _e403 = textureLoad(localLightDataTexture, (_e401 + vec2<i32>(0i, 1i)), 0i);
        let _e404 = texel;
        let _e406 = textureLoad(localLightDataTexture, (_e404 + vec2<i32>(1i, 1i)), 0i);
        let _e408 = f[0u];
        let _e412 = f[1u];
        depth = mix(mix(_e393, _e396, vec4(_e398)), mix(_e403, _e406, vec4(_e408)), vec4(_e412));
        let _e415 = h;
        part = i32((4f * _e415));
        let _e418 = light;
        let _e419 = part;
        let _e421 = depth[_e419];
        let _e422 = part;
        if (_e422 < 3i) {
            let _e424 = part;
            let _e427 = depth[(_e424 + 1i)];
            local_1 = _e427;
        } else {
            local_1 = 0f;
        }
        let _e428 = local_1;
        let _e429 = h;
        let _e435 = inside;
        light = mix(_e418, exp(-(mix(_e421, _e428, fract((4f * _e429))))), _e435);
    }
    let _e437 = light;
    let _e439 = (*map)[3u];
    return mix(1f, _e437, _e439);
}

fn smokePass_u0028_vf4_u003b_vf4_u003b_f1_u003b(smokeNear: ptr<function, vec4<f32>>, smokeFar: ptr<function, vec4<f32>>, at_1: ptr<function, f32>) -> f32 {
    var k: i32;
    var before: f32;
    var local_2: f32;
    var local_3: f32;
    var smokeAfter: f32;
    var local_4: f32;

    let _e313 = (*at_1);
    (*at_1) = clamp(_e313, 0f, 8f);
    let _e315 = (*at_1);
    k = min(i32(_e315), 7i);
    let _e318 = k;
    if (_e318 == 0i) {
        local_2 = 0f;
    } else {
        let _e320 = k;
        if (_e320 <= 4i) {
            let _e322 = k;
            let _e325 = (*smokeNear)[(_e322 - 1i)];
            local_3 = _e325;
        } else {
            let _e326 = k;
            let _e329 = (*smokeFar)[(_e326 - 5i)];
            local_3 = _e329;
        }
        let _e330 = local_3;
        local_2 = _e330;
    }
    let _e331 = local_2;
    before = _e331;
    let _e332 = k;
    if (_e332 < 4i) {
        let _e334 = k;
        let _e336 = (*smokeNear)[_e334];
        local_4 = _e336;
    } else {
        let _e337 = k;
        let _e340 = (*smokeFar)[(_e337 - 4i)];
        local_4 = _e340;
    }
    let _e341 = local_4;
    smokeAfter = _e341;
    let _e342 = before;
    let _e343 = smokeAfter;
    let _e344 = (*at_1);
    let _e345 = k;
    return exp(-(mix(_e342, _e343, (_e344 - f32(_e345)))));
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
    var phi_1516_: bool;
    var phi_1555_: bool;
    var phi_1566_: bool;

    phi_1516_ = NO_SMOKE_SHADOWS;
    if !(NO_SMOKE_SHADOWS) {
        let _e326 = unnamed.smokeMap[3i][2u];
        phi_1516_ = (_e326 < 0.5f);
    }
    let _e329 = phi_1516_;
    if _e329 {
        return 1f;
    }
    let _e332 = unnamed.smokeMap[2i];
    let _e333 = (*p_1);
    at_2 = dot(_e332, vec4<f32>(_e333.x, _e333.y, _e333.z, 1f));
    let _e341 = unnamed.smokeMap[0i];
    let _e342 = (*p_1);
    let _e350 = unnamed.smokeMap[1i];
    let _e351 = (*p_1);
    uv = vec2<f32>(dot(_e341, vec4<f32>(_e342.x, _e342.y, _e342.z, 1f)), dot(_e350, vec4<f32>(_e351.x, _e351.y, _e351.z, 1f)));
    let _e358 = at_2;
    let _e359 = (_e358 <= 0f);
    phi_1555_ = _e359;
    if !(_e359) {
        let _e361 = uv;
        phi_1555_ = any((_e361 < vec2<f32>(0f, 0f)));
    }
    let _e365 = phi_1555_;
    phi_1566_ = _e365;
    if !(_e365) {
        let _e367 = uv;
        let _e371 = unnamed.smokeMap[3i][1u];
        phi_1566_ = any((_e367 >= vec2((_e371 - 1f))));
    }
    let _e377 = phi_1566_;
    if _e377 {
        return 1f;
    }
    let _e378 = uv;
    a = vec2<i32>(_e378);
    side_1 = vec2<i32>(2i, 1i);
    let _e383 = unnamed.smokeMap[3i][0u];
    let _e386 = a;
    let _e387 = side_1;
    corner = (vec2<i32>(i32(_e383), 0i) + (_e386 * _e387));
    let _e390 = uv;
    let _e391 = a;
    f_1 = (_e390 - vec2<f32>(_e391));
    smokeNear_1 = vec4<f32>(0f, 0f, 0f, 0f);
    smokeFar_1 = vec4<f32>(0f, 0f, 0f, 0f);
    n = 0i;
    loop {
        let _e394 = n;
        if (_e394 < 4i) {
            let _e396 = n;
            let _e398 = n;
            smokeStep = vec2<i32>((_e396 & 1i), (_e398 >> u32(1i)));
            let _e402 = corner;
            let _e403 = smokeStep;
            let _e404 = side_1;
            texel_1 = (_e402 + (_e403 * _e404));
            let _e408 = smokeStep[0u];
            if (_e408 == 1i) {
                let _e411 = f_1[0u];
                local_5 = _e411;
            } else {
                let _e413 = f_1[0u];
                local_5 = (1f - _e413);
            }
            let _e415 = local_5;
            let _e417 = smokeStep[1u];
            if (_e417 == 1i) {
                let _e420 = f_1[1u];
                local_6 = _e420;
            } else {
                let _e422 = f_1[1u];
                local_6 = (1f - _e422);
            }
            let _e424 = local_6;
            share = (_e415 * _e424);
            let _e426 = share;
            let _e427 = texel_1;
            let _e428 = textureLoad(localLightDataTexture, _e427, 0i);
            let _e430 = smokeNear_1;
            smokeNear_1 = (_e430 + (_e428 * _e426));
            let _e432 = share;
            let _e433 = texel_1;
            let _e435 = textureLoad(localLightDataTexture, (_e433 + vec2<i32>(1i, 0i)), 0i);
            let _e437 = smokeFar_1;
            smokeFar_1 = (_e437 + (_e435 * _e432));
            continue;
        } else {
            break;
        }
        continuing {
            let _e439 = n;
            n = (_e439 + 1i);
        }
    }
    let _e441 = smokeNear_1;
    param_1 = _e441;
    let _e442 = smokeFar_1;
    param_2 = _e442;
    let _e443 = at_2;
    param_3 = _e443;
    let _e444 = smokePass_u0028_vf4_u003b_vf4_u003b_f1_u003b((&param_1), (&param_2), (&param_3));
    return _e444;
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
    var phi_1270_: bool;
    var phi_1277_: bool;
    var phi_1356_: bool;
    var phi_1363_: bool;

    let _e316 = unnamed.cascadeView[3u];
    count = i32(_e316);
    let _e318 = count;
    if (_e318 == 0i) {
        let _e322 = unnamed_1.fogMatrices[1i];
        let _e323 = (*p_2);
        c_1 = (_e322 * vec4<f32>(_e323.x, _e323.y, _e323.z, 1f));
        let _e329 = c_1;
        let _e332 = c_1[3u];
        q = (_e329.xyz / vec3(_e332));
        let _e335 = q;
        uv_1 = ((_e335.xy * 0.5f) + vec2(0.5f));
        let _e341 = uv_1[1u];
        uv_1[1u] = (1f - _e341);
        let _e344 = uv_1;
        let _e346 = any((_e344 < vec2<f32>(0f, 0f)));
        phi_1270_ = _e346;
        if !(_e346) {
            let _e348 = uv_1;
            phi_1270_ = any((_e348 > vec2<f32>(1f, 1f)));
        }
        let _e352 = phi_1270_;
        phi_1277_ = _e352;
        if !(_e352) {
            let _e355 = q[2u];
            phi_1277_ = (_e355 > 1f);
        }
        let _e358 = phi_1277_;
        if _e358 {
            return 1f;
        }
        let _e360 = q[2u];
        let _e362 = uv_1;
        let _e363 = textureSampleLevel(shadowMapTexture, shadowMapSampler, _e362, 0f);
        return step((_e360 - 0.0015f), _e363.x);
    }
    let _e366 = (*p_2);
    let _e369 = unnamed_1.fogData[0i];
    let _e373 = unnamed.cascadeView;
    depth_1 = dot((_e366 - _e369.xyz), _e373.xyz);
    i = 0i;
    loop {
        let _e376 = i;
        if (_e376 < 4i) {
            let _e378 = i;
            let _e379 = count;
            if (_e378 >= _e379) {
                break;
            }
            let _e381 = depth_1;
            let _e382 = i;
            let _e385 = unnamed.cascadeSplits[_e382];
            if (_e381 > _e385) {
                continue;
            }
            let _e387 = i;
            let _e390 = unnamed.cascadeMatrices[_e387];
            let _e391 = (*p_2);
            c_2 = (_e390 * vec4<f32>(_e391.x, _e391.y, _e391.z, 1f));
            let _e397 = c_2;
            uv_2 = ((_e397.xy * 0.5f) + vec2(0.5f));
            let _e403 = uv_2[1u];
            uv_2[1u] = (1f - _e403);
            let _e406 = uv_2;
            let _e408 = any((_e406 < vec2<f32>(0f, 0f)));
            phi_1356_ = _e408;
            if !(_e408) {
                let _e410 = uv_2;
                phi_1356_ = any((_e410 > vec2<f32>(1f, 1f)));
            }
            let _e414 = phi_1356_;
            phi_1363_ = _e414;
            if !(_e414) {
                let _e417 = c_2[2u];
                phi_1363_ = (_e417 > 1f);
            }
            let _e420 = phi_1363_;
            if _e420 {
                return 1f;
            }
            let _e422 = c_2[2u];
            let _e423 = i;
            let _e426 = unnamed.cascadeTexels[_e423];
            let _e428 = i;
            let _e431 = unnamed.cascadeDepths[_e428];
            z = (_e422 - ((1.5f * _e426) / _e431));
            let _e434 = z;
            let _e435 = i;
            let _e438 = uv_2[0u];
            let _e440 = count;
            let _e444 = uv_2[1u];
            let _e446 = textureSampleLevel(shadowMapTexture, shadowMapSampler, vec2<f32>(((f32(_e435) + _e438) / f32(_e440)), _e444), 0f);
            return step(_e434, _e446.x);
        } else {
            break;
        }
        continuing {
            let _e449 = i;
            i = (_e449 + 1i);
        }
    }
    return 1f;
}

fn pointFace_u0028_vf3_u003b(ray: ptr<function, vec3<f32>>) -> i32 {
    var a_1: vec3<f32>;
    var phi_1922_: bool;

    let _e306 = (*ray);
    a_1 = abs(_e306);
    let _e309 = a_1[0u];
    let _e311 = a_1[1u];
    let _e312 = (_e309 >= _e311);
    phi_1922_ = _e312;
    if _e312 {
        let _e314 = a_1[0u];
        let _e316 = a_1[2u];
        phi_1922_ = (_e314 >= _e316);
    }
    let _e319 = phi_1922_;
    if _e319 {
        let _e321 = (*ray)[0u];
        return select(1i, 0i, (_e321 >= 0f));
    }
    let _e325 = a_1[1u];
    let _e327 = a_1[2u];
    if (_e325 >= _e327) {
        let _e330 = (*ray)[1u];
        return select(3i, 2i, (_e330 >= 0f));
    }
    let _e334 = (*ray)[2u];
    return select(5i, 4i, (_e334 >= 0f));
}

fn lightTexel_u0028_i1_u003b(index: ptr<function, i32>) -> vec4<f32> {
    let _e305 = (*index);
    let _e307 = (*index);
    let _e311 = textureLoad(localLightDataTexture, vec2<i32>((_e305 & 255i), (_e307 >> u32(8i))), 0i);
    return _e311;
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
    var phi_1839_: bool;
    var phi_1858_: bool;

    let _e332 = unnamed.localLights[1i][3u];
    let _e334 = (*i_1);
    let _e338 = unnamed.localLights[0i][0u];
    smokeMore = (i32(_e332) + (3i * (_e334 - i32(_e338))));
    let _e343 = (*ray_1);
    let _e345 = smokeMore;
    param_4 = (_e345 + 1i);
    let _e347 = lightTexel_u0028_i1_u003b((&param_4));
    let _e350 = smokeMore;
    param_5 = (_e350 + 2i);
    let _e352 = lightTexel_u0028_i1_u003b((&param_5));
    at_3 = ((length(_e343) - _e347.w) * _e352.w);
    let _e355 = at_3;
    if (_e355 <= 0f) {
        return 1f;
    }
    let _e357 = (*ray_1);
    let _e359 = (*ray_1)[0u];
    let _e362 = (*ray_1)[1u];
    let _e366 = (*ray_1)[2u];
    o = (_e357 / vec3(max(((abs(_e359) + abs(_e362)) + abs(_e366)), 0.000000001f)));
    let _e373 = o[2u];
    if (_e373 >= 0f) {
        let _e375 = o;
        local_7 = _e375.xy;
    } else {
        let _e377 = o;
        let _e383 = o[0u];
        let _e387 = o[1u];
        local_7 = ((vec2(1f) - abs(_e377.yx)) * vec2<f32>(select(-1f, 1f, (_e383 >= 0f)), select(-1f, 1f, (_e387 >= 0f))));
    }
    let _e392 = local_7;
    q_1 = _e392;
    let _e393 = q_1;
    uv_3 = ((((_e393 * 0.5f) + vec2(0.5f)) * 64f) - vec2(0.5f));
    let _e400 = uv_3;
    first = floor(_e400);
    let _e402 = uv_3;
    let _e403 = first;
    f_2 = (_e402 - _e403);
    let _e408 = unnamed.smokeMap[3i][0u];
    let _e410 = (*smokeSlot);
    let _e423 = unnamed.smokeMap[3i][1u];
    let _e425 = (*smokeSlot);
    origin = vec2<i32>((i32(_e408) + (128i * (_e410 - (i32(floor((f32(_e410) / f32(2i)))) * 2i)))), (i32(_e423) + (64i * (_e425 / 2i))));
    smokeNear_2 = vec4<f32>(0f, 0f, 0f, 0f);
    smokeFar_2 = vec4<f32>(0f, 0f, 0f, 0f);
    n_1 = 0i;
    loop {
        let _e430 = n_1;
        if (_e430 < 4i) {
            let _e432 = n_1;
            let _e434 = n_1;
            smokeStep_1 = vec2<i32>((_e432 & 1i), (_e434 >> u32(1i)));
            let _e438 = first;
            let _e440 = smokeStep_1;
            texel_2 = (vec2<i32>(_e438) + _e440);
            let _e443 = smokeStep_1[0u];
            if (_e443 == 1i) {
                let _e446 = f_2[0u];
                local_8 = _e446;
            } else {
                let _e448 = f_2[0u];
                local_8 = (1f - _e448);
            }
            let _e450 = local_8;
            let _e452 = smokeStep_1[1u];
            if (_e452 == 1i) {
                let _e455 = f_2[1u];
                local_9 = _e455;
            } else {
                let _e457 = f_2[1u];
                local_9 = (1f - _e457);
            }
            let _e459 = local_9;
            share_1 = (_e450 * _e459);
            let _e462 = texel_2[0u];
            let _e463 = (_e462 < 0i);
            phi_1839_ = _e463;
            if !(_e463) {
                let _e466 = texel_2[0u];
                phi_1839_ = (_e466 > 63i);
            }
            let _e469 = phi_1839_;
            if _e469 {
                let _e471 = texel_2[0u];
                let _e474 = texel_2[1u];
                texel_2 = vec2<i32>(clamp(_e471, 0i, 63i), (63i - _e474));
            }
            let _e478 = texel_2[1u];
            let _e479 = (_e478 < 0i);
            phi_1858_ = _e479;
            if !(_e479) {
                let _e482 = texel_2[1u];
                phi_1858_ = (_e482 > 63i);
            }
            let _e485 = phi_1858_;
            if _e485 {
                let _e487 = texel_2[0u];
                let _e490 = texel_2[1u];
                texel_2 = vec2<i32>((63i - _e487), clamp(_e490, 0i, 63i));
            }
            let _e493 = origin;
            let _e494 = texel_2;
            texel_2 = (_e493 + (clamp(_e494, vec2<i32>(0i, 0i), vec2<i32>(63i, 63i)) * vec2<i32>(2i, 1i)));
            let _e498 = share_1;
            let _e499 = texel_2;
            let _e500 = textureLoad(localLightDataTexture, _e499, 0i);
            let _e502 = smokeNear_2;
            smokeNear_2 = (_e502 + (_e500 * _e498));
            let _e504 = share_1;
            let _e505 = texel_2;
            let _e507 = textureLoad(localLightDataTexture, (_e505 + vec2<i32>(1i, 0i)), 0i);
            let _e509 = smokeFar_2;
            smokeFar_2 = (_e509 + (_e507 * _e504));
            continue;
        } else {
            break;
        }
        continuing {
            let _e511 = n_1;
            n_1 = (_e511 + 1i);
        }
    }
    let _e513 = smokeNear_2;
    param_6 = _e513;
    let _e514 = smokeFar_2;
    param_7 = _e514;
    let _e515 = at_3;
    param_8 = _e515;
    let _e516 = smokePass_u0028_vf4_u003b_vf4_u003b_f1_u003b((&param_6), (&param_7), (&param_8));
    return _e516;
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
    var phi_1977_: bool;
    var phi_2030_: bool;
    var phi_2130_: bool;
    var phi_2141_: bool;

    let _e335 = (*kind);
    if (abs((_e335 - 0.5f)) > 1f) {
        let _e342 = unnamed.localLights[1i][3u];
        let _e344 = (*i_2);
        let _e348 = unnamed.localLights[0i][0u];
        param_9 = (i32(_e342) + (3i * (_e344 - i32(_e348))));
        let _e353 = lightTexel_u0028_i1_u003b((&param_9));
        local_10 = _e353;
    } else {
        local_10 = vec4<f32>(0f, 0f, 0f, 0f);
    }
    let _e354 = local_10;
    more = _e354;
    phi_1977_ = NO_SMOKE_SHADOWS;
    if !(NO_SMOKE_SHADOWS) {
        let _e357 = more[3u];
        phi_1977_ = (_e357 <= 0.5f);
    }
    let _e360 = phi_1977_;
    if _e360 {
        local_11 = 1f;
    } else {
        let _e362 = more[3u];
        let _e365 = (*p_3);
        let _e366 = (*position);
        let _e368 = (*i_2);
        param_10 = _e368;
        param_11 = (i32(_e362) - 1i);
        param_12 = (_e365 - _e366);
        let _e369 = smokeLamp_u0028_i1_u003b_i1_u003b_vf3_u003b((&param_10), (&param_11), (&param_12));
        local_11 = _e369;
    }
    let _e370 = local_11;
    seen = _e370;
    let _e371 = (*setting);
    if (_e371 <= 0.5f) {
        let _e373 = seen;
        return _e373;
    }
    let _e374 = textureDimensions(localShadowMapTexture, 0i);
    size = vec2<i32>(_e374);
    let _e377 = size[0u];
    edge = (_e377 / 6i);
    let _e379 = (*setting);
    slot = (i32(_e379) - 1i);
    let _e383 = size[1u];
    let _e384 = edge;
    rows = (_e383 / _e384);
    let _e386 = (*kind);
    let _e387 = (_e386 > 0.5f);
    phi_2030_ = _e387;
    if _e387 {
        let _e389 = more[2u];
        phi_2030_ = (_e389 <= 0f);
    }
    let _e392 = phi_2030_;
    if _e392 {
        local_12 = 0i;
    } else {
        let _e393 = (*p_3);
        let _e394 = (*position);
        param_13 = (_e393 - _e394);
        let _e396 = pointFace_u0028_vf3_u003b((&param_13));
        local_12 = _e396;
    }
    let _e397 = local_12;
    face = _e397;
    let _e398 = slot;
    let _e399 = rows;
    let _e401 = face;
    let _e403 = slot;
    let _e404 = rows;
    cell = vec2<i32>(((_e398 / _e399) + _e401), (_e403 - (i32(floor((f32(_e403) / f32(_e404)))) * _e404)));
    let _e416 = unnamed.localLights[0i][0u];
    let _e420 = cell[1u];
    let _e423 = cell[0u];
    at_4 = ((4i * i32(_e416)) + (4i * ((6i * _e420) + _e423)));
    let _e427 = at_4;
    param_14 = _e427;
    let _e428 = lightTexel_u0028_i1_u003b((&param_14));
    let _e429 = at_4;
    param_15 = (_e429 + 1i);
    let _e431 = lightTexel_u0028_i1_u003b((&param_15));
    let _e432 = at_4;
    param_16 = (_e432 + 2i);
    let _e434 = lightTexel_u0028_i1_u003b((&param_16));
    let _e435 = at_4;
    param_17 = (_e435 + 3i);
    let _e437 = lightTexel_u0028_i1_u003b((&param_17));
    let _e459 = (*p_3);
    clip = (mat4x4<f32>(vec4<f32>(_e428.x, _e428.y, _e428.z, _e428.w), vec4<f32>(_e431.x, _e431.y, _e431.z, _e431.w), vec4<f32>(_e434.x, _e434.y, _e434.z, _e434.w), vec4<f32>(_e437.x, _e437.y, _e437.z, _e437.w)) * vec4<f32>(_e459.x, _e459.y, _e459.z, 1f));
    let _e466 = clip[3u];
    if (_e466 <= 0f) {
        let _e468 = seen;
        return _e468;
    }
    let _e469 = clip;
    let _e472 = clip[3u];
    q_2 = (_e469.xyz / vec3(_e472));
    let _e476 = q_2[2u];
    let _e477 = (_e476 < 0f);
    phi_2130_ = _e477;
    if !(_e477) {
        let _e480 = q_2[2u];
        phi_2130_ = (_e480 > 1f);
    }
    let _e483 = phi_2130_;
    phi_2141_ = _e483;
    if !(_e483) {
        let _e485 = q_2;
        phi_2141_ = any((abs(_e485.xy) > vec2<f32>(1.00001f, 1.00001f)));
    }
    let _e491 = phi_2141_;
    if _e491 {
        let _e492 = seen;
        return _e492;
    }
    let _e493 = q_2;
    uv_4 = ((_e493.xy * 0.5f) + vec2(0.5f));
    let _e499 = uv_4[1u];
    uv_4[1u] = (1f - _e499);
    let _e502 = uv_4;
    let _e503 = edge;
    let _e507 = edge;
    texel_3 = clamp(vec2<i32>((_e502 * f32(_e503))), vec2<i32>(0i, 0i), vec2((_e507 - 1i)));
    let _e512 = q_2[2u];
    let _e513 = edge;
    let _e514 = cell;
    let _e517 = texel_3;
    let _e519 = textureLoad(localShadowMapTexture, ((vec2(_e513) * _e514) + _e517), 0i);
    lit = step(_e512, _e519.x);
    let _e522 = seen;
    let _e523 = lit;
    let _e524 = (*setting);
    return (_e522 * mix(_e523, 1f, fract(_e524)));
}

fn phase_u0028_f1_u003b_f1_u003b(g: ptr<function, f32>, c_3: ptr<function, f32>) -> f32 {
    var d: f32;

    let _e307 = (*g);
    let _e308 = (*g);
    let _e311 = (*g);
    let _e313 = (*c_3);
    d = ((1f + (_e307 * _e308)) - ((2f * _e311) * _e313));
    let _e316 = (*g);
    let _e317 = (*g);
    let _e320 = d;
    let _e322 = d;
    return ((1f - (_e316 * _e317)) / ((12.566371f * _e320) * sqrt(_e322)));
}

fn patternLevel_u0028_vi2_u003b_vf2_u003b_i1_u003b_b1_u003b(patternCorner: ptr<function, vec2<i32>>, patternSpot: ptr<function, vec2<f32>>, patternMip: ptr<function, i32>, patternPlain: ptr<function, bool>) -> vec3<f32> {
    var patternCount: i32;
    var patternAt: vec2<f32>;
    var patternEntry: vec2<i32>;
    var patternPart: vec2<f32>;
    var patternFour: vec4<f32>;
    var patternShare: vec4<f32>;
    var patternRed: vec4<f32>;
    var patternGreen: vec4<f32>;
    var patternBlue: vec4<f32>;

    let _e317 = (*patternMip);
    patternCount = (256i >> u32(_e317));
    let _e320 = (*patternSpot);
    let _e324 = patternCount;
    patternAt = ((clamp(_e320, vec2(0f), vec2(1f)) * f32((_e324 - 1i))) + vec2(0.5f));
    let _e330 = patternAt;
    let _e332 = patternCount;
    patternEntry = min(vec2<i32>(_e330), vec2((_e332 - 1i)));
    let _e336 = patternAt;
    let _e337 = patternEntry;
    patternPart = (_e336 - vec2<f32>(_e337));
    let _e340 = (*patternMip);
    if (_e340 > 0i) {
        let _e342 = (*patternMip);
        let _e347 = patternEntry;
        patternEntry = (_e347 + vec2<i32>(256i, (256i - (512i >> u32(_e342)))));
    }
    let _e349 = (*patternCorner);
    let _e350 = patternEntry;
    let _e352 = textureLoad(localLightDataTexture, (_e349 + _e350), 0i);
    patternFour = _e352;
    let _e354 = patternPart[0u];
    let _e357 = patternPart[1u];
    let _e361 = patternPart[0u];
    let _e363 = patternPart[1u];
    let _e367 = patternPart[0u];
    let _e370 = patternPart[1u];
    let _e373 = patternPart[0u];
    let _e375 = patternPart[1u];
    patternShare = vec4<f32>(((1f - _e354) * (1f - _e357)), (_e361 * (1f - _e363)), ((1f - _e367) * _e370), (_e373 * _e375));
    let _e378 = (*patternPlain);
    if _e378 {
        let _e379 = patternFour;
        let _e380 = patternShare;
        return vec3(dot(_e379, _e380));
    }
    let _e383 = patternFour;
    patternRed = floor((_e383 / vec4(65536f)));
    let _e387 = patternFour;
    let _e388 = patternRed;
    patternGreen = floor(((_e387 - (_e388 * 65536f)) / vec4(256f)));
    let _e394 = patternFour;
    let _e395 = patternRed;
    let _e398 = patternGreen;
    patternBlue = ((_e394 - (_e395 * 65536f)) - (_e398 * 256f));
    let _e401 = patternRed;
    let _e402 = patternRed;
    let _e404 = patternShare;
    let _e406 = patternGreen;
    let _e407 = patternGreen;
    let _e409 = patternShare;
    let _e411 = patternBlue;
    let _e412 = patternBlue;
    let _e414 = patternShare;
    return (vec3<f32>(dot((_e401 * _e402), _e404), dot((_e406 * _e407), _e409), dot((_e411 * _e412), _e414)) / vec3(65025f));
}

fn lampPattern_u0028_i1_u003b_vf3_u003b_vf3_u003b_vf3_u003b_vf3_u003b(patternRecord: ptr<function, i32>, patternAxis: ptr<function, vec3<f32>>, ray_2: ptr<function, vec3<f32>>, dx: ptr<function, vec3<f32>>, dy: ptr<function, vec3<f32>>) -> vec3<f32> {
    var patternRight: vec3<f32>;
    var param_18: i32;
    var patternPlace: vec3<f32>;
    var param_19: i32;
    var patternRise: vec3<f32>;
    var patternFlat: vec2<f32>;
    var patternX: vec2<f32>;
    var patternY: vec2<f32>;
    var patternAhead: f32;
    var patternKind: i32;
    var patternSpot_1: vec2<f32>;
    var patternBlur: f32;
    var patternFar: f32;
    var patternOut: f32;
    var local_13: f32;
    var patternLine: vec3<f32>;
    var patternTurn: f32;
    var patternMip_1: f32;
    var patternSharp: i32;
    var patternMix: f32;
    var patternCorner_1: vec2<i32>;
    var patternPlain_1: bool;
    var patternLight: vec3<f32>;
    var param_20: vec2<i32>;
    var param_21: vec2<f32>;
    var param_22: i32;
    var param_23: bool;
    var param_24: vec2<i32>;
    var param_25: vec2<f32>;
    var param_26: i32;
    var param_27: bool;

    let _e340 = (*patternRecord);
    param_18 = (_e340 + 1i);
    let _e342 = lightTexel_u0028_i1_u003b((&param_18));
    patternRight = _e342.xyz;
    let _e344 = (*patternRecord);
    param_19 = (_e344 + 2i);
    let _e346 = lightTexel_u0028_i1_u003b((&param_19));
    patternPlace = _e346.xyz;
    let _e348 = patternRight;
    let _e349 = (*patternAxis);
    patternRise = cross(_e348, _e349);
    let _e351 = (*ray_2);
    let _e352 = patternRight;
    let _e354 = (*ray_2);
    let _e355 = patternRise;
    patternFlat = vec2<f32>(dot(_e351, _e352), dot(_e354, _e355));
    let _e358 = (*dx);
    let _e359 = patternRight;
    let _e361 = (*dx);
    let _e362 = patternRise;
    patternX = vec2<f32>(dot(_e358, _e359), dot(_e361, _e362));
    let _e365 = (*dy);
    let _e366 = patternRight;
    let _e368 = (*dy);
    let _e369 = patternRise;
    patternY = vec2<f32>(dot(_e365, _e366), dot(_e368, _e369));
    let _e372 = (*ray_2);
    let _e373 = (*patternAxis);
    patternAhead = dot(_e372, _e373);
    let _e376 = patternPlace[2u];
    patternKind = i32(_e376);
    let _e378 = patternKind;
    if ((_e378 & 1i) == 0i) {
        let _e381 = patternAhead;
        if (_e381 <= 0.00001f) {
            return vec3<f32>(0f, 0f, 0f);
        }
        let _e383 = patternAhead;
        let _e384 = patternFlat;
        patternFlat = (_e384 / vec2(_e383));
        let _e388 = patternFlat[0u];
        let _e390 = patternFlat[1u];
        patternSpot_1 = (vec2(0.5f) + (vec2<f32>(_e388, -(_e390)) * 0.5f));
        let _e396 = patternX;
        let _e397 = patternFlat;
        let _e398 = (*dx);
        let _e399 = (*patternAxis);
        let _e404 = patternAhead;
        patternX = (((_e396 - (_e397 * dot(_e398, _e399))) * 0.5f) / vec2(_e404));
        let _e407 = patternY;
        let _e408 = patternFlat;
        let _e409 = (*dy);
        let _e410 = (*patternAxis);
        let _e415 = patternAhead;
        patternY = (((_e407 - (_e408 * dot(_e409, _e410))) * 0.5f) / vec2(_e415));
        let _e418 = patternX;
        let _e419 = patternX;
        let _e421 = patternY;
        let _e422 = patternY;
        patternBlur = max(dot(_e418, _e419), dot(_e421, _e422));
    } else {
        let _e425 = (*ray_2);
        patternFar = max(length(_e425), 0.00001f);
        let _e428 = patternFlat;
        patternOut = length(_e428);
        let _e430 = patternOut;
        let _e431 = patternFar;
        if (_e430 > (0.000001f * _e431)) {
            let _e435 = patternFlat[0u];
            let _e437 = patternFlat[1u];
            local_13 = fract((atan2(_e435, _e437) / 6.2831855f));
        } else {
            local_13 = 0f;
        }
        let _e441 = local_13;
        let _e442 = patternAhead;
        let _e444 = patternFar;
        patternSpot_1 = vec2<f32>(_e441, (acos(clamp((-(_e442) / _e444), -1f, 1f)) / 3.1415927f));
        let _e450 = (*ray_2);
        let _e451 = patternFar;
        patternLine = (_e450 / vec3(_e451));
        let _e454 = patternLine;
        let _e455 = (*dx);
        let _e456 = patternLine;
        let _e459 = (*dx);
        (*dx) = (_e459 - (_e454 * dot(_e455, _e456)));
        let _e461 = patternLine;
        let _e462 = (*dy);
        let _e463 = patternLine;
        let _e466 = (*dy);
        (*dy) = (_e466 - (_e461 * dot(_e462, _e463)));
        let _e468 = patternFar;
        let _e470 = patternOut;
        let _e472 = patternFar;
        patternTurn = ((3.1415927f * _e468) * clamp(((2f * _e470) / _e472), 0.5f, 1f));
        let _e476 = (*dx);
        let _e477 = (*dx);
        let _e479 = (*dy);
        let _e480 = (*dy);
        let _e483 = patternTurn;
        let _e484 = patternTurn;
        patternBlur = (max(dot(_e476, _e477), dot(_e479, _e480)) / (_e483 * _e484));
    }
    let _e487 = patternBlur;
    patternMip_1 = clamp((0.5f * log2(max((_e487 * 65025f), 1f))), 0f, 7f);
    let _e493 = patternMip_1;
    patternSharp = i32(_e493);
    let _e495 = patternMip_1;
    let _e496 = patternSharp;
    patternMix = (_e495 - f32(_e496));
    let _e499 = patternPlace;
    patternCorner_1 = vec2<i32>(_e499.xy);
    let _e502 = patternKind;
    patternPlain_1 = ((_e502 & 2i) != 0i);
    let _e505 = patternCorner_1;
    param_20 = _e505;
    let _e506 = patternSpot_1;
    param_21 = _e506;
    let _e507 = patternSharp;
    param_22 = _e507;
    let _e508 = patternPlain_1;
    param_23 = _e508;
    let _e509 = patternLevel_u0028_vi2_u003b_vf2_u003b_i1_u003b_b1_u003b((&param_20), (&param_21), (&param_22), (&param_23));
    patternLight = _e509;
    let _e510 = patternMix;
    let _e512 = patternSharp;
    if ((_e510 > 0f) && (_e512 < 7i)) {
        let _e515 = patternLight;
        let _e516 = patternSharp;
        let _e518 = patternCorner_1;
        param_24 = _e518;
        let _e519 = patternSpot_1;
        param_25 = _e519;
        param_26 = (_e516 + 1i);
        let _e520 = patternPlain_1;
        param_27 = _e520;
        let _e521 = patternLevel_u0028_vi2_u003b_vf2_u003b_i1_u003b_b1_u003b((&param_24), (&param_25), (&param_26), (&param_27));
        let _e522 = patternMix;
        patternLight = mix(_e515, _e521, vec3(_e522));
    }
    let _e525 = patternLight;
    return _e525;
}

fn areaPhase_u0028_f1_u003b_vf3_u003b_vf3_u003b(g_1: ptr<function, f32>, ray_3: ptr<function, vec3<f32>>, mean: ptr<function, vec3<f32>>) -> f32 {
    var even: f32;
    var param_28: f32;
    var param_29: f32;

    let _e310 = (*mean);
    even = length(_e310);
    let _e312 = (*g_1);
    let _e313 = even;
    let _e315 = (*ray_3);
    let _e316 = (*mean);
    let _e319 = even;
    param_28 = (_e312 * _e313);
    param_29 = (-(dot(_e315, _e316)) / max(_e319, 0.000001f));
    let _e322 = phase_u0028_f1_u003b_f1_u003b((&param_28), (&param_29));
    return _e322;
}

fn areaEdge_u0028_vf3_u003b_vf3_u003b(a_2: ptr<function, vec3<f32>>, b: ptr<function, vec3<f32>>) -> vec3<f32> {
    var across: vec3<f32>;
    var sine: f32;
    var local_14: vec3<f32>;

    let _e309 = (*a_2);
    let _e310 = (*b);
    across = cross(_e309, _e310);
    let _e312 = across;
    sine = length(_e312);
    let _e314 = sine;
    if (_e314 > 0.0000001f) {
        let _e316 = across;
        let _e317 = sine;
        let _e318 = (*a_2);
        let _e319 = (*b);
        let _e323 = sine;
        local_14 = (_e316 * ((0.5f * atan2(_e317, dot(_e318, _e319))) / _e323));
    } else {
        local_14 = vec3<f32>(0f, 0f, 0f);
    }
    let _e326 = local_14;
    return _e326;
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
    var param_30: vec3<f32>;
    var param_31: vec3<f32>;
    var param_32: vec3<f32>;
    var param_33: vec3<f32>;
    var param_34: vec3<f32>;
    var param_35: vec3<f32>;
    var param_36: vec3<f32>;
    var param_37: vec3<f32>;

    let _e334 = (*axis);
    let _e335 = (*offset);
    ahead = dot(_e334, _e335);
    let _e337 = (*offset);
    let _e338 = (*offset);
    d2_ = dot(_e337, _e338);
    let _e340 = ahead;
    if (_e340 <= 0.00001f) {
        return vec4<f32>(0f, 0f, 0f, 0f);
    }
    let _e342 = (*side_2);
    wide = length(_e342);
    let _e344 = (*rise);
    tall = length(_e344);
    let _e346 = d2_;
    let _e347 = wide;
    let _e348 = wide;
    let _e350 = tall;
    let _e351 = tall;
    if (_e346 > (400f * max((_e347 * _e348), (_e350 * _e351)))) {
        let _e356 = (*offset);
        let _e357 = ahead;
        let _e358 = d2_;
        let _e364 = d2_;
        return (vec4<f32>(_e356.x, _e356.y, _e356.z, (_e357 / _e358)) * inverseSqrt(_e364));
    }
    let _e367 = (*offset);
    let _e368 = (*side_2);
    let _e370 = wide;
    x = (dot(_e367, _e368) / _e370);
    let _e372 = (*offset);
    let _e373 = (*rise);
    let _e375 = tall;
    y = (dot(_e372, _e373) / _e375);
    let _e377 = x;
    let _e378 = wide;
    let _e380 = x;
    let _e381 = wide;
    u = vec2<f32>((_e377 - _e378), (_e380 + _e381));
    let _e384 = y;
    let _e385 = tall;
    let _e387 = y;
    let _e388 = tall;
    v = vec2<f32>((_e384 - _e385), (_e387 + _e388));
    let _e391 = u;
    across_1 = _e391.xyxy;
    let _e393 = v;
    up = _e393.xxyy;
    let _e395 = across_1;
    let _e396 = up;
    let _e398 = ahead;
    let _e399 = across_1;
    let _e400 = across_1;
    let _e402 = up;
    let _e403 = up;
    let _e406 = ahead;
    let _e407 = ahead;
    corner_1 = atan(((_e395 * _e396) / (sqrt((((_e399 * _e400) + (_e402 * _e403)) + vec4((_e406 * _e407)))) * _e398)));
    let _e416 = corner_1[0u];
    let _e418 = corner_1[1u];
    let _e421 = corner_1[2u];
    let _e424 = corner_1[3u];
    angle = max((((_e416 - _e418) - _e421) + _e424), 0.000000001f);
    let _e427 = (*offset);
    let _e428 = (*side_2);
    let _e430 = (*rise);
    a_3 = normalize(((_e427 - _e428) - _e430));
    let _e433 = (*offset);
    let _e434 = (*side_2);
    let _e436 = (*rise);
    b_1 = normalize(((_e433 + _e434) - _e436));
    let _e439 = (*offset);
    let _e440 = (*side_2);
    let _e442 = (*rise);
    c_4 = normalize(((_e439 + _e440) + _e442));
    let _e445 = (*offset);
    let _e446 = (*side_2);
    let _e448 = (*rise);
    d_1 = normalize(((_e445 - _e446) + _e448));
    let _e451 = a_3;
    param_30 = _e451;
    let _e452 = b_1;
    param_31 = _e452;
    let _e453 = areaEdge_u0028_vf3_u003b_vf3_u003b((&param_30), (&param_31));
    let _e454 = b_1;
    param_32 = _e454;
    let _e455 = c_4;
    param_33 = _e455;
    let _e456 = areaEdge_u0028_vf3_u003b_vf3_u003b((&param_32), (&param_33));
    let _e458 = c_4;
    param_34 = _e458;
    let _e459 = d_1;
    param_35 = _e459;
    let _e460 = areaEdge_u0028_vf3_u003b_vf3_u003b((&param_34), (&param_35));
    let _e462 = d_1;
    param_36 = _e462;
    let _e463 = a_3;
    param_37 = _e463;
    let _e464 = areaEdge_u0028_vf3_u003b_vf3_u003b((&param_36), (&param_37));
    flow = (((_e453 + _e456) + _e460) + _e464);
    let _e466 = flow;
    let _e467 = (*axis);
    let _e471 = flow;
    flow = (_e471 * select(1f, -1f, (dot(_e466, _e467) < 0f)));
    let _e473 = flow;
    let _e474 = angle;
    let _e475 = flow;
    let _e479 = (_e473 / vec3(max(_e474, length(_e475))));
    let _e480 = angle;
    let _e481 = (*size_1);
    return vec4<f32>(_e479.x, _e479.y, _e479.z, min((_e480 / _e481), 100f));
}

fn ownFalloff_u0028_i1_u003b_f1_u003b_f1_u003b(i_3: ptr<function, i32>, kind_1: ptr<function, f32>, d2_1: ptr<function, f32>) -> f32 {
    var power: f32;
    var param_38: i32;
    var local_15: f32;

    let _e310 = (*kind_1);
    if (abs((_e310 - 0.5f)) < 1f) {
        return 1f;
    }
    let _e317 = unnamed.localLights[1i][3u];
    let _e319 = (*i_3);
    let _e323 = unnamed.localLights[0i][0u];
    param_38 = (i32(_e317) + (3i * (_e319 - i32(_e323))));
    let _e328 = lightTexel_u0028_i1_u003b((&param_38));
    power = _e328.y;
    let _e330 = power;
    if (_e330 == 0f) {
        local_15 = 1f;
    } else {
        let _e332 = (*d2_1);
        let _e334 = power;
        local_15 = pow(max(_e332, 0.0001f), _e334);
    }
    let _e336 = local_15;
    return _e336;
}

fn localScatter_u0028_vf3_u003b_f1_u003b_vi2_u003b_vf3_u003b_f1_u003b(p_4: ptr<function, vec3<f32>>, range: ptr<function, f32>, tile: ptr<function, vec2<i32>>, ray_4: ptr<function, vec3<f32>>, g_2: ptr<function, f32>) -> vec3<f32> {
    var grid: vec4<f32>;
    var slices: vec4<f32>;
    var slice: i32;
    var local_16: i32;
    var cluster: i32;
    var ranges: vec4<f32>;
    var param_39: i32;
    var entry: vec2<f32>;
    var local_17: vec2<f32>;
    var first_1: i32;
    var count_1: i32;
    var sum: vec3<f32>;
    var k_1: i32;
    var item: i32;
    var i_4: i32;
    var param_40: i32;
    var source: vec4<f32>;
    var param_41: i32;
    var intensity: vec4<f32>;
    var param_42: i32;
    var delta: vec3<f32>;
    var d2_2: f32;
    var r2_: f32;
    var toward: vec3<f32>;
    var scattered: f32;
    var ratio: f32;
    var cutoff: f32;
    var attenuation: f32;
    var param_43: i32;
    var param_44: f32;
    var param_45: f32;
    var settings: vec4<f32>;
    var param_46: i32;
    var more_1: i32;
    var size_2: f32;
    var local_18: f32;
    var param_47: i32;
    var axis_1: vec3<f32>;
    var param_48: i32;
    var glow: vec4<f32>;
    var param_49: i32;
    var param_50: i32;
    var param_51: vec3<f32>;
    var param_52: vec3<f32>;
    var param_53: vec3<f32>;
    var param_54: vec3<f32>;
    var param_55: f32;
    var param_56: f32;
    var param_57: vec3<f32>;
    var param_58: vec3<f32>;
    var cone: vec4<f32>;
    var param_59: i32;
    var angle_1: f32;
    var patterned: bool;
    var param_60: i32;
    var param_61: i32;
    var param_62: i32;
    var param_63: vec3<f32>;
    var param_64: vec3<f32>;
    var param_65: vec3<f32>;
    var param_66: vec3<f32>;
    var local_19: f32;
    var param_67: f32;
    var param_68: f32;
    var param_69: i32;
    var param_70: f32;
    var param_71: f32;
    var param_72: vec3<f32>;
    var param_73: vec3<f32>;
    var phi_3224_: bool;

    let _e381 = unnamed.localLights[0i][0u];
    if (_e381 < 0.5f) {
        return vec3<f32>(0f, 0f, 0f);
    }
    let _e385 = unnamed.localLights[1i];
    grid = _e385;
    let _e388 = unnamed.localLights[2i];
    slices = _e388;
    let _e389 = (*range);
    let _e391 = slices[0u];
    if (_e389 <= _e391) {
        local_16 = 0i;
    } else {
        let _e393 = (*range);
        let _e395 = slices[0u];
        let _e399 = slices[1u];
        local_16 = i32(floor((log((_e393 / _e395)) * _e399)));
    }
    let _e403 = local_16;
    slice = _e403;
    let _e404 = slice;
    let _e406 = grid[2u];
    if (_e404 >= i32(_e406)) {
        return vec3<f32>(0f, 0f, 0f);
    }
    let _e409 = slice;
    let _e411 = grid[1u];
    let _e415 = (*tile)[1u];
    let _e418 = grid[0u];
    let _e422 = (*tile)[0u];
    cluster = ((((_e409 * i32(_e411)) + _e415) * i32(_e418)) + _e422);
    let _e425 = grid[3u];
    let _e427 = cluster;
    param_39 = (i32(_e425) + (_e427 / 2i));
    let _e430 = lightTexel_u0028_i1_u003b((&param_39));
    ranges = _e430;
    let _e431 = cluster;
    if ((_e431 & 1i) == 0i) {
        let _e434 = ranges;
        local_17 = _e434.xy;
    } else {
        let _e436 = ranges;
        local_17 = _e436.zw;
    }
    let _e438 = local_17;
    entry = _e438;
    let _e440 = entry[0u];
    first_1 = i32(_e440);
    let _e443 = entry[1u];
    count_1 = i32(_e443);
    sum = vec3<f32>(0f, 0f, 0f);
    k_1 = 0i;
    loop {
        let _e445 = k_1;
        let _e446 = count_1;
        if (_e445 < _e446) {
            let _e448 = first_1;
            let _e449 = k_1;
            item = (_e448 + _e449);
            let _e452 = slices[2u];
            let _e454 = item;
            param_40 = (i32(_e452) + (_e454 / 4i));
            let _e457 = lightTexel_u0028_i1_u003b((&param_40));
            let _e458 = item;
            let _e459 = (_e458 & 3i);
            i_4 = i32(select(select(select(_e457[0i], _e457[1i], (1i == _e459)), _e457[2i], (2i == _e459)), _e457[3i], (3i == _e459)));
            let _e475 = i_4;
            param_41 = (4i * _e475);
            let _e477 = lightTexel_u0028_i1_u003b((&param_41));
            source = _e477;
            let _e478 = i_4;
            param_42 = ((4i * _e478) + 1i);
            let _e481 = lightTexel_u0028_i1_u003b((&param_42));
            intensity = _e481;
            let _e482 = source;
            let _e484 = (*p_4);
            delta = (_e482.xyz - _e484);
            let _e486 = delta;
            let _e487 = delta;
            d2_2 = dot(_e486, _e487);
            let _e490 = source[3u];
            let _e492 = source[3u];
            r2_ = (_e490 * _e492);
            let _e494 = d2_2;
            let _e496 = d2_2;
            let _e497 = r2_;
            if ((_e494 <= 0.00000000000000000001f) || (_e496 >= _e497)) {
                continue;
            }
            let _e500 = delta;
            let _e501 = d2_2;
            toward = (_e500 * inverseSqrt(_e501));
            scattered = 0f;
            let _e504 = d2_2;
            let _e505 = r2_;
            ratio = (_e504 / _e505);
            let _e507 = ratio;
            let _e508 = ratio;
            cutoff = max(0f, (1f - (_e507 * _e508)));
            let _e512 = cutoff;
            let _e513 = cutoff;
            let _e515 = d2_2;
            let _e518 = i_4;
            param_43 = _e518;
            let _e520 = intensity[3u];
            param_44 = _e520;
            let _e521 = d2_2;
            param_45 = _e521;
            let _e522 = ownFalloff_u0028_i1_u003b_f1_u003b_f1_u003b((&param_43), (&param_44), (&param_45));
            attenuation = (((_e512 * _e513) / max(_e515, 0.01f)) * _e522);
            let _e524 = i_4;
            param_46 = ((4i * _e524) + 3i);
            let _e527 = lightTexel_u0028_i1_u003b((&param_46));
            settings = _e527;
            let _e529 = grid[3u];
            let _e531 = i_4;
            let _e535 = unnamed.localLights[0i][0u];
            more_1 = (i32(_e529) + (3i * (_e531 - i32(_e535))));
            let _e541 = intensity[3u];
            if (_e541 > 1.5f) {
                let _e543 = more_1;
                param_47 = _e543;
                let _e544 = lightTexel_u0028_i1_u003b((&param_47));
                local_18 = _e544.z;
            } else {
                local_18 = 0f;
            }
            let _e546 = local_18;
            size_2 = _e546;
            let _e547 = size_2;
            if (_e547 > 0f) {
                let _e549 = i_4;
                param_48 = ((4i * _e549) + 2i);
                let _e552 = lightTexel_u0028_i1_u003b((&param_48));
                axis_1 = _e552.xyz;
                let _e554 = delta;
                let _e556 = more_1;
                param_49 = (_e556 + 1i);
                let _e558 = lightTexel_u0028_i1_u003b((&param_49));
                let _e559 = more_1;
                param_50 = (_e559 + 2i);
                let _e561 = lightTexel_u0028_i1_u003b((&param_50));
                param_51 = -(_e554);
                let _e562 = axis_1;
                param_52 = _e562;
                param_53 = _e558.xyz;
                param_54 = _e561.xyz;
                let _e565 = size_2;
                param_55 = _e565;
                let _e566 = areaGlow_u0028_vf3_u003b_vf3_u003b_vf3_u003b_vf3_u003b_f1_u003b((&param_51), (&param_52), (&param_53), (&param_54), (&param_55));
                glow = _e566;
                let _e568 = glow[3u];
                if (_e568 <= 0f) {
                    continue;
                }
                let _e570 = d2_2;
                let _e573 = glow[3u];
                let _e575 = attenuation;
                attenuation = (_e575 * (max(_e570, 0.01f) * _e573));
                let _e577 = (*g_2);
                param_56 = _e577;
                let _e578 = (*ray_4);
                param_57 = _e578;
                let _e579 = glow;
                param_58 = _e579.xyz;
                let _e581 = areaPhase_u0028_f1_u003b_vf3_u003b_vf3_u003b((&param_56), (&param_57), (&param_58));
                scattered = _e581;
            } else {
                let _e583 = intensity[3u];
                if (_e583 > 0.5f) {
                    let _e585 = i_4;
                    param_59 = ((4i * _e585) + 2i);
                    let _e588 = lightTexel_u0028_i1_u003b((&param_59));
                    cone = _e588;
                    let _e589 = cone;
                    let _e591 = toward;
                    angle_1 = dot(_e589.xyz, -(_e591));
                    let _e594 = angle_1;
                    let _e596 = cone[3u];
                    if (_e594 <= _e596) {
                        continue;
                    }
                    let _e599 = settings[0u];
                    let _e601 = cone[3u];
                    if (_e599 > _e601) {
                        let _e604 = cone[3u];
                        let _e606 = settings[0u];
                        let _e607 = angle_1;
                        let _e609 = attenuation;
                        attenuation = (_e609 * smoothstep(_e604, _e606, _e607));
                    }
                }
            }
            let _e612 = intensity[3u];
            patterned = (abs((_e612 - 0.5f)) > 1f);
            if NO_LAMP_PATTERNS {
                patterned = false;
            }
            let _e616 = patterned;
            if _e616 {
                let _e617 = more_1;
                param_60 = _e617;
                let _e618 = lightTexel_u0028_i1_u003b((&param_60));
                patterned = (_e618.z < 0f);
            }
            let _e621 = patterned;
            if _e621 {
                let _e622 = i_4;
                param_61 = ((4i * _e622) + 2i);
                let _e625 = lightTexel_u0028_i1_u003b((&param_61));
                let _e626 = delta;
                let _e628 = (*ray_4);
                let _e629 = airStep;
                let _e632 = more_1;
                param_62 = _e632;
                param_63 = _e625.xyz;
                param_64 = -(_e626);
                param_65 = (_e628 * (0.5f * _e629));
                param_66 = vec3<f32>(0f, 0f, 0f);
                let _e634 = lampPattern_u0028_i1_u003b_vf3_u003b_vf3_u003b_vf3_u003b_vf3_u003b((&param_62), (&param_63), (&param_64), (&param_65), (&param_66));
                let _e635 = intensity;
                let _e637 = (_e635.xyz * _e634);
                intensity[0u] = _e637.x;
                intensity[1u] = _e637.y;
                intensity[2u] = _e637.z;
            }
            let _e645 = settings[2u];
            let _e646 = size_2;
            if (_e646 > 0f) {
                let _e648 = scattered;
                local_19 = _e648;
            } else {
                let _e649 = (*ray_4);
                let _e650 = toward;
                let _e652 = (*g_2);
                param_67 = _e652;
                param_68 = dot(_e649, _e650);
                let _e653 = phase_u0028_f1_u003b_f1_u003b((&param_67), (&param_68));
                local_19 = _e653;
            }
            let _e654 = local_19;
            let _e656 = attenuation;
            attenuation = (_e656 * (_e645 * _e654));
            let _e658 = attenuation;
            let _e659 = (_e658 > 0f);
            phi_3224_ = _e659;
            if _e659 {
                let _e661 = settings[1u];
                phi_3224_ = (_e661 > 0.5f);
            }
            let _e664 = phi_3224_;
            if _e664 {
                let _e665 = i_4;
                param_69 = _e665;
                let _e667 = settings[1u];
                param_70 = _e667;
                let _e669 = intensity[3u];
                param_71 = _e669;
                let _e670 = source;
                param_72 = _e670.xyz;
                let _e672 = (*p_4);
                param_73 = _e672;
                let _e673 = lampVisibility_u0028_i1_u003b_f1_u003b_f1_u003b_vf3_u003b_vf3_u003b((&param_69), (&param_70), (&param_71), (&param_72), (&param_73));
                let _e674 = attenuation;
                attenuation = (_e674 * _e673);
            }
            let _e676 = intensity;
            let _e678 = attenuation;
            let _e680 = sum;
            sum = (_e680 + (_e676.xyz * _e678));
            continue;
        } else {
            break;
        }
        continuing {
            let _e682 = k_1;
            k_1 = (_e682 + 1i);
        }
    }
    let _e684 = sum;
    return _e684;
}

fn dropLight_u0028_vf3_u003b_f1_u003b_vf3_u003b_vf3_u003b_f1_u003b_vi2_u003b_b1_u003b_f1_u003b(p_5: ptr<function, vec3<f32>>, t: ptr<function, f32>, ray_5: ptr<function, vec3<f32>>, l_1: ptr<function, vec3<f32>>, time: ptr<function, f32>, tile_1: ptr<function, vec2<i32>>, clouds: ptr<function, bool>, sun: ptr<function, f32>) -> vec3<f32> {
    var sky: vec3<f32>;
    var param_74: vec3<f32>;
    var param_75: f32;
    var param_76: vec2<i32>;
    var param_77: vec3<f32>;
    var param_78: f32;
    var lit_1: f32;
    var param_79: vec3<f32>;
    var param_80: vec3<f32>;
    var param_81: vec3<f32>;
    var param_82: vec3<f32>;
    var param_83: vec4<f32>;
    var param_84: vec4<f32>;

    let _e327 = unnamed_1.fogData[5i];
    let _e333 = unnamed.weatherData[1i][2u];
    let _e336 = unnamed.weatherData[3i];
    sky = ((_e327.xyz * 3.1415927f) + (_e336.xyz * _e333));
    let _e343 = unnamed_1.fogData[4i][1u];
    if (_e343 > 0f) {
        let _e348 = unnamed_1.fogData[4i][1u];
        let _e350 = (*p_5);
        param_74 = _e350;
        let _e351 = (*t);
        param_75 = _e351;
        let _e352 = (*tile_1);
        param_76 = _e352;
        let _e353 = (*ray_5);
        param_77 = _e353;
        param_78 = 0f;
        let _e354 = localScatter_u0028_vf3_u003b_f1_u003b_vi2_u003b_vf3_u003b_f1_u003b((&param_74), (&param_75), (&param_76), (&param_77), (&param_78));
        let _e356 = sky;
        sky = (_e356 + (_e354 * (_e348 * 4f)));
    }
    let _e359 = (*l_1)[1u];
    lit_1 = (0.5f * max(_e359, 0f));
    let _e362 = lit_1;
    if (_e362 > 0f) {
        let _e364 = (*p_5);
        param_79 = _e364;
        let _e365 = sunShadow_u0028_vf3_u003b((&param_79));
        let _e366 = (*p_5);
        param_80 = _e366;
        let _e367 = smokeSun_u0028_vf3_u003b((&param_80));
        let _e369 = lit_1;
        lit_1 = (_e369 * (_e365 * _e367));
    }
    let _e371 = (*clouds);
    let _e372 = lit_1;
    if (_e371 && (_e372 > 0f)) {
        let _e375 = (*p_5);
        param_81 = _e375;
        let _e376 = (*l_1);
        param_82 = _e376;
        let _e378 = unnamed.cloudLayer;
        param_83 = _e378;
        let _e380 = unnamed.cloudMap;
        param_84 = _e380;
        let _e381 = cloudShadow_u0028_vf3_u003b_vf3_u003b_vf4_u003b_vf4_u003b((&param_81), (&param_82), (&param_83), (&param_84));
        let _e382 = lit_1;
        lit_1 = (_e382 * _e381);
    }
    let _e386 = unnamed.weatherData[20i];
    let _e388 = sky;
    let _e389 = (*sun);
    let _e390 = lit_1;
    let _e394 = unnamed_1.fogData[48i];
    return (_e386.xyz * (_e388 + (_e394.xyz * (_e389 * _e390))));
}

fn rainHeight_u0028_vi2_u003b_i1_u003b(at_5: ptr<function, vec2<i32>>, layer_1: ptr<function, i32>) -> f32 {
    var side_3: i32;

    let _e310 = unnamed.rainMap[2i][1u];
    side_3 = i32(_e310);
    let _e312 = side_3;
    let _e314 = (*at_5);
    (*at_5) = (_e314 & vec2((_e312 - 1i)));
    let _e317 = (*layer_1);
    let _e318 = side_3;
    let _e324 = (*at_5)[0u];
    let _e329 = (*at_5)[1u];
    let _e331 = textureLoad(localLightDataTexture, vec2<i32>(((256i + (_e317 * (_e318 >> u32(2i)))) + (_e324 >> u32(2i))), _e329), 0i);
    let _e333 = (*at_5)[0u];
    let _e334 = (_e333 & 3i);
    return select(select(select(_e331[0i], _e331[1i], (1i == _e334)), _e331[2i], (2i == _e334)), _e331[3i], (3i == _e334));
}

fn mapCover_u0028_vf3_u003b_vf3_u003b_i1_u003b(p_6: ptr<function, vec3<f32>>, n_2: ptr<function, vec3<f32>>, layer_2: ptr<function, i32>) -> f32 {
    var local_20: f32;
    var window: vec4<f32>;
    var at_6: vec2<f32>;
    var height: f32;
    var first_2: vec2<f32>;
    var inside_1: vec2<f32>;
    var texel_4: vec2<i32>;
    var f_3: vec2<f32>;
    var above: vec4<f32>;
    var param_85: vec2<i32>;
    var param_86: i32;
    var param_87: vec2<i32>;
    var param_88: i32;
    var param_89: vec2<i32>;
    var param_90: i32;
    var param_91: vec2<i32>;
    var param_92: i32;
    var covered: vec4<f32>;
    var phi_852_: bool;

    let _e325 = (*layer_2);
    if (_e325 == 0i) {
        let _e330 = unnamed.rainMap[2i][2u];
        local_20 = _e330;
    } else {
        let _e334 = unnamed.rainMap[2i][3u];
        local_20 = _e334;
    }
    let _e335 = local_20;
    if (_e335 < 0.5f) {
        return 0f;
    }
    let _e337 = (*layer_2);
    let _e340 = unnamed.rainMap[_e337];
    window = _e340;
    let _e341 = (*p_6);
    let _e343 = window;
    let _e346 = (*p_6)[1u];
    let _e352 = unnamed.rainMap[2i][0u];
    let _e355 = (*n_2);
    at_6 = ((((_e341.xz + (_e343.zw * _e346)) / vec2(_e352)) + (_e355.xz * 1.5f)) - vec2(0.5f));
    let _e362 = (*p_6)[1u];
    let _e366 = unnamed.rainMap[2i][0u];
    let _e369 = (*n_2)[1u];
    height = (_e362 + ((1.5f * _e366) * _e369));
    let _e372 = at_6;
    first_2 = floor(_e372);
    let _e374 = first_2;
    let _e375 = window;
    inside_1 = (_e374 - _e375.xy);
    let _e378 = inside_1;
    let _e380 = any((_e378 < vec2<f32>(0f, 0f)));
    phi_852_ = _e380;
    if !(_e380) {
        let _e382 = inside_1;
        let _e386 = unnamed.rainMap[2i][1u];
        phi_852_ = any((_e382 >= vec2((_e386 - 1f))));
    }
    let _e392 = phi_852_;
    if _e392 {
        return 0f;
    }
    let _e393 = first_2;
    texel_4 = vec2<i32>(_e393);
    let _e395 = at_6;
    let _e396 = first_2;
    f_3 = (_e395 - _e396);
    let _e398 = texel_4;
    param_85 = _e398;
    let _e399 = (*layer_2);
    param_86 = _e399;
    let _e400 = rainHeight_u0028_vi2_u003b_i1_u003b((&param_85), (&param_86));
    let _e401 = texel_4;
    param_87 = (_e401 + vec2<i32>(1i, 0i));
    let _e403 = (*layer_2);
    param_88 = _e403;
    let _e404 = rainHeight_u0028_vi2_u003b_i1_u003b((&param_87), (&param_88));
    let _e405 = texel_4;
    param_89 = (_e405 + vec2<i32>(0i, 1i));
    let _e407 = (*layer_2);
    param_90 = _e407;
    let _e408 = rainHeight_u0028_vi2_u003b_i1_u003b((&param_89), (&param_90));
    let _e409 = texel_4;
    param_91 = (_e409 + vec2<i32>(1i, 1i));
    let _e411 = (*layer_2);
    param_92 = _e411;
    let _e412 = rainHeight_u0028_vi2_u003b_i1_u003b((&param_91), (&param_92));
    above = vec4<f32>(_e400, _e404, _e408, _e412);
    let _e414 = above;
    let _e415 = height;
    covered = select(vec4<f32>(0f, 0f, 0f, 0f), vec4<f32>(1f, 1f, 1f, 1f), (_e414 > vec4(_e415)));
    let _e420 = covered[0u];
    let _e422 = covered[1u];
    let _e424 = f_3[0u];
    let _e427 = covered[2u];
    let _e429 = covered[3u];
    let _e431 = f_3[0u];
    let _e434 = f_3[1u];
    return mix(mix(_e420, _e422, _e424), mix(_e427, _e429, _e431), _e434);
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

    let _e318 = unnamed.weatherData[1i][3u];
    count_2 = i32(_e318);
    let _e322 = unnamed.weatherData[2i];
    let _e327 = unnamed.weatherData[3i][3u];
    slant = (_e322.xy / vec2(max(_e327, 0.001f)));
    cover = 0f;
    i_5 = 0i;
    loop {
        let _e331 = i_5;
        if (_e331 < 8i) {
            let _e333 = i_5;
            let _e334 = count_2;
            if (_e333 >= _e334) {
                break;
            }
            let _e336 = i_5;
            let _e341 = unnamed.weatherData[(4i + (2i * _e336))];
            lo = _e341.xyz;
            let _e343 = i_5;
            let _e348 = unnamed.weatherData[(5i + (2i * _e343))];
            hi = _e348.xyz;
            let _e351 = lo[1u];
            let _e353 = (*p_7)[1u];
            h_1 = (_e351 - _e353);
            let _e355 = h_1;
            if (_e355 < 0f) {
                continue;
            }
            let _e357 = (*p_7);
            let _e359 = slant;
            let _e360 = h_1;
            q_3 = (_e357.xz - (_e359 * _e360));
            let _e364 = q_3[0u];
            let _e366 = lo[0u];
            let _e369 = hi[0u];
            let _e371 = q_3[0u];
            let _e375 = q_3[1u];
            let _e377 = lo[2u];
            let _e380 = hi[2u];
            let _e382 = q_3[1u];
            inside_2 = min(min((_e364 - _e366), (_e369 - _e371)), min((_e375 - _e377), (_e380 - _e382)));
            let _e386 = h_1;
            edge_1 = (0.08f + (0.03f * _e386));
            let _e389 = cover;
            let _e390 = edge_1;
            let _e392 = edge_1;
            let _e393 = inside_2;
            cover = max(_e389, smoothstep(-(_e390), _e392, _e393));
            continue;
        } else {
            break;
        }
        continuing {
            let _e396 = i_5;
            i_5 = (_e396 + 1i);
        }
    }
    let _e398 = cover;
    return _e398;
}

fn airCover_u0028_vf3_u003b_i1_u003b(p_8: ptr<function, vec3<f32>>, layer_3: ptr<function, i32>) -> f32 {
    var param_93: vec3<f32>;
    var param_94: vec3<f32>;
    var param_95: vec3<f32>;
    var param_96: i32;

    let _e310 = (*p_8);
    param_93 = _e310;
    let _e311 = shelterCover_u0028_vf3_u003b((&param_93));
    let _e312 = (*p_8);
    param_94 = _e312;
    param_95 = vec3<f32>(0f, 1f, 0f);
    let _e313 = (*layer_3);
    param_96 = _e313;
    let _e314 = mapCover_u0028_vf3_u003b_vf3_u003b_i1_u003b((&param_94), (&param_95), (&param_96));
    return max(_e311, _e314);
}

fn hash21_u0028_vf2_u003b(p_9: ptr<function, vec2<f32>>) -> f32 {
    var a_4: vec3<f32>;

    let _e306 = (*p_9);
    a_4 = fract((_e306.xyx * vec3<f32>(0.1031f, 0.103f, 0.0973f)));
    let _e310 = a_4;
    let _e311 = a_4;
    let _e316 = a_4;
    a_4 = (_e316 + vec3(dot(_e310, (_e311.yzx + vec3(33.33f)))));
    let _e320 = a_4[0u];
    let _e322 = a_4[1u];
    let _e325 = a_4[2u];
    return fract(((_e320 + _e322) * _e325));
}

fn noise2_u0028_vf2_u003b(p_10: ptr<function, vec2<f32>>) -> f32 {
    var q_4: vec2<f32>;
    var f_4: vec2<f32>;
    var param_97: vec2<f32>;
    var param_98: vec2<f32>;
    var param_99: vec2<f32>;
    var param_100: vec2<f32>;

    let _e311 = (*p_10);
    q_4 = floor(_e311);
    let _e313 = (*p_10);
    f_4 = fract(_e313);
    let _e315 = f_4;
    let _e316 = f_4;
    let _e318 = f_4;
    f_4 = ((_e315 * _e316) * (vec2(3f) - (_e318 * 2f)));
    let _e323 = q_4;
    param_97 = _e323;
    let _e324 = hash21_u0028_vf2_u003b((&param_97));
    let _e325 = q_4;
    param_98 = (_e325 + vec2<f32>(1f, 0f));
    let _e327 = hash21_u0028_vf2_u003b((&param_98));
    let _e329 = f_4[0u];
    let _e331 = q_4;
    param_99 = (_e331 + vec2<f32>(0f, 1f));
    let _e333 = hash21_u0028_vf2_u003b((&param_99));
    let _e334 = q_4;
    param_100 = (_e334 + vec2<f32>(1f, 1f));
    let _e336 = hash21_u0028_vf2_u003b((&param_100));
    let _e338 = f_4[0u];
    let _e341 = f_4[1u];
    return mix(mix(_e324, _e327, _e329), mix(_e333, _e336, _e338), _e341);
}

fn precipitation_u0028_vf3_u003b_vf3_u003b_f1_u003b_f1_u003b_vf3_u003b_vi2_u003b_b1_u003b_f1_u003b_f1_u003b_f1_u003b_vf3_u003b(eye: ptr<function, vec3<f32>>, ray_6: ptr<function, vec3<f32>>, dist: ptr<function, f32>, time_1: ptr<function, f32>, l_2: ptr<function, vec3<f32>>, tile_2: ptr<function, vec2<i32>>, clouds_1: ptr<function, bool>, clearing: ptr<function, f32>, limit: ptr<function, f32>, pixelAngle: ptr<function, f32>, glow_1: ptr<function, vec3<f32>>) -> vec4<f32> {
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
    var param_101: vec2<f32>;
    var cell_1: vec2<f32>;
    var curtain: f32;
    var group: f32;
    var param_102: vec2<f32>;
    var param_103: vec2<f32>;
    var real: f32;
    var param_104: vec2<f32>;
    var drawn: f32;
    var across_2: f32;
    var param_105: vec2<f32>;
    var long: f32;
    var param_106: vec2<f32>;
    var along: f32;
    var param_107: vec2<f32>;
    var a_5: f32;
    var param_108: vec2<f32>;
    var param_109: vec3<f32>;
    var param_110: i32;
    var param_111: vec3<f32>;
    var param_112: f32;
    var param_113: vec3<f32>;
    var param_114: vec3<f32>;
    var param_115: f32;
    var param_116: vec2<i32>;
    var param_117: bool;
    var param_118: f32;
    var fall: f32;
    var x_2: f32;
    var y_2: f32;
    var grid_1: f32;
    var near: f32;
    var cell_2: vec2<f32>;
    var param_119: vec2<f32>;
    var local_21: f32;
    var param_120: vec2<f32>;
    var center: vec2<f32>;
    var param_121: vec2<f32>;
    var param_122: vec2<f32>;
    var param_123: vec2<f32>;
    var other: f32;
    var param_124: vec2<f32>;
    var size_3: f32;
    var local_22: f32;
    var local_23: f32;
    var aside: vec2<f32>;
    var turned: f32;
    var param_125: vec2<f32>;
    var param_126: vec2<f32>;
    var dab: vec2<f32>;
    var r: f32;
    var a_6: f32;
    var param_127: vec3<f32>;
    var param_128: i32;
    var param_129: vec3<f32>;
    var param_130: f32;
    var param_131: vec3<f32>;
    var param_132: vec3<f32>;
    var param_133: f32;
    var param_134: vec2<i32>;
    var param_135: bool;
    var param_136: f32;
    var phi_4458_: bool;
    var phi_4492_: bool;
    var phi_4797_: bool;

    (*glow_1) = vec3<f32>(0f, 0f, 0f);
    let _e410 = unnamed.weatherData[21i][0u];
    rain = _e410;
    let _e414 = unnamed.weatherData[21i][1u];
    snow = _e414;
    let _e418 = unnamed.weatherData[21i][2u];
    heavy = min((fract(_e418) * 1.001f), 1f);
    let _e425 = unnamed.weatherData[21i][2u];
    deep = (floor(_e425) / 16f);
    let _e431 = unnamed.weatherData[21i][3u];
    varied = (_e431 - (floor((_e431 / 2f)) * 2f));
    let _e439 = unnamed.weatherData[21i][3u];
    painted = (floor((_e439 / 2f)) / 16f);
    let _e443 = (*ray_6);
    let _e445 = (*ray_6);
    flat2_ = dot(_e443.xz, _e445.xz);
    let _e448 = rain;
    let _e449 = snow;
    let _e452 = flat2_;
    if (((_e448 + _e449) <= 0f) || (_e452 < 0.0001f)) {
        return vec4<f32>(0f, 0f, 0f, 0f);
    }
    let _e455 = flat2_;
    flatLength = sqrt(_e455);
    let _e458 = (*ray_6)[2u];
    let _e460 = (*ray_6)[0u];
    angle_2 = atan2(_e458, _e460);
    let _e463 = (*ray_6)[2u];
    let _e466 = (*ray_6)[0u];
    let _e468 = flatLength;
    tangent = (vec2<f32>(-(_e463), _e466) / vec2(_e468));
    sum_1 = vec3<f32>(0f, 0f, 0f);
    covered_1 = 0f;
    let _e471 = painted;
    layers = select(6i, 5i, (_e471 > 0f));
    layer_4 = 0i;
    loop {
        let _e474 = layer_4;
        let _e475 = layers;
        if (_e474 < _e475) {
            let _e477 = layer_4;
            radius = (1.5f * exp2(f32(_e477)));
            let _e481 = radius;
            let _e482 = flatLength;
            t_1 = (_e481 / _e482);
            let _e484 = t_1;
            let _e485 = (*dist);
            if (_e484 >= _e485) {
                break;
            }
            let _e487 = (*eye);
            let _e488 = (*ray_6);
            let _e489 = t_1;
            p_11 = (_e487 + (_e488 * _e489));
            let _e492 = angle_2;
            let _e493 = radius;
            u_1 = (_e492 * _e493);
            let _e495 = layer_4;
            seed = (f32(_e495) * 13.7f);
            let _e499 = p_11[1u];
            let _e501 = (*eye)[1u];
            let _e505 = unnamed.weatherData[2i];
            let _e507 = tangent;
            lean = ((_e499 - _e501) * dot(_e505.xy, _e507));
            let _e511 = p_11[1u];
            let _e513 = (*eye)[1u];
            let _e517 = unnamed.weatherData[2i];
            let _e519 = (*ray_6);
            let _e523 = flatLength;
            let _e524 = radius;
            turn = (((_e511 - _e513) * dot(_e517.xy, _e519.xz)) / (_e523 * _e524));
            let _e527 = covered_1;
            let _e529 = (*clearing);
            let _e531 = t_1;
            let _e532 = (*limit);
            seen_1 = ((1f - _e527) * pow(max(_e529, 0.000001f), min((_e531 / _e532), 1f)));
            let _e537 = rain;
            if (_e537 > 0f) {
                let _e539 = painted;
                height_1 = mix(1.2f, 3.4f, _e539);
                let _e541 = layer_4;
                off = (f32(_e541) / 5f);
                let _e544 = heavy;
                let _e547 = off;
                let _e549 = deep;
                let _e551 = painted;
                streak = mix(mix((0.5f + (0.55f * _e544)), mix(0.24f, 0.85f, _e547), _e549), 2.1f, _e551);
                let _e553 = radius;
                let _e555 = deep;
                let _e557 = radius;
                let _e560 = painted;
                let _e564 = heavy;
                around = floor(((6.2831855f * _e553) / (((0.09f + (mix(0.02f, 0.014f, _e555) * _e557)) * (1f + (2.4f * _e560))) / (1f + (0.8f * _e564)))));
                let _e570 = radius;
                let _e572 = around;
                width = ((6.2831855f * _e570) / _e572);
                let _e574 = u_1;
                let _e575 = lean;
                let _e578 = width;
                x_1 = ((_e574 + (_e575 / 9f)) / _e578);
                let _e580 = x_1;
                let _e581 = floor(_e580);
                let _e582 = around;
                column = (_e581 - (floor((_e581 / _e582)) * _e582));
                let _e588 = p_11[1u];
                let _e589 = (*time_1);
                let _e592 = height_1;
                let _e594 = column;
                let _e595 = seed;
                param_101 = vec2<f32>(_e594, (_e595 + 5.3f));
                let _e598 = hash21_u0028_vf2_u003b((&param_101));
                y_1 = (((_e588 + (9f * _e589)) / _e592) + _e598);
                let _e600 = column;
                let _e601 = y_1;
                let _e604 = seed;
                cell_1 = (vec2<f32>(_e600, floor(_e601)) + vec2(_e604));
                let _e607 = angle_2;
                let _e609 = (*time_1);
                let _e612 = seed;
                let _e617 = angle_2;
                let _e619 = (*time_1);
                let _e622 = seed;
                curtain = ((0.5f + (0.28f * sin((((2f * _e607) + (0.5f * _e609)) + _e612)))) + (0.22f * sin((((5f * _e617) - (0.8f * _e619)) + (2f * _e622)))));
                let _e628 = (*ray_6);
                let _e631 = flatLength;
                let _e634 = (*time_1);
                let _e636 = seed;
                let _e640 = p_11[1u];
                let _e642 = (*time_1);
                let _e645 = seed;
                param_102 = (((_e628.xz * 2.6f) / vec2(_e631)) + vec2<f32>(((0.35f * _e634) + (3f * _e636)), (((0.22f * _e640) + (1.1f * _e642)) + _e645)));
                let _e649 = noise2_u0028_vf2_u003b((&param_102));
                let _e652 = painted;
                group = mix(1f, (2.4f * smoothstep(0.38f, 0.72f, _e649)), _e652);
                let _e654 = cell_1;
                param_103 = _e654;
                let _e655 = hash21_u0028_vf2_u003b((&param_103));
                let _e656 = rain;
                let _e657 = group;
                let _e659 = curtain;
                let _e662 = off;
                let _e665 = deep;
                if (_e655 < ((_e656 * _e657) * mix(1f, mix(0.55f, (0.5f + (0.8f * _e659)), smoothstep(0f, 0.6f, _e662)), _e665))) {
                    let _e669 = radius;
                    let _e672 = heavy;
                    let _e676 = radius;
                    let _e679 = deep;
                    let _e681 = painted;
                    let _e682 = cell_1;
                    param_104 = (_e682 + vec2(17.3f));
                    let _e685 = hash21_u0028_vf2_u003b((&param_104));
                    real = (mix(((0.0015f + (0.0005f * _e669)) * (1f + (0.5f * _e672))), (0.0017f + (0.0006f * _e676)), _e679) * (1f + (_e681 * (1.6f + (3.4f * _e685)))));
                    let _e691 = real;
                    let _e692 = (*pixelAngle);
                    let _e693 = t_1;
                    let _e696 = width;
                    drawn = min(max(_e691, (_e692 * _e693)), (0.2f * _e696));
                    let _e699 = x_1;
                    let _e702 = cell_1;
                    param_105 = (_e702 + vec2(3.1f));
                    let _e705 = hash21_u0028_vf2_u003b((&param_105));
                    let _e709 = width;
                    let _e711 = drawn;
                    across_2 = ((abs(((fract(_e699) - 0.2f) - (0.6f * _e705))) * _e709) / _e711);
                    let _e713 = streak;
                    let _e714 = cell_1;
                    param_106 = (_e714 + vec2(5.9f));
                    let _e717 = hash21_u0028_vf2_u003b((&param_106));
                    let _e720 = deep;
                    long = (_e713 * mix(1f, (0.6f + (0.8f * _e717)), _e720));
                    let _e723 = y_1;
                    let _e725 = cell_1;
                    param_107 = (_e725 + vec2(7.7f));
                    let _e728 = hash21_u0028_vf2_u003b((&param_107));
                    let _e729 = long;
                    let _e730 = height_1;
                    let _e735 = height_1;
                    let _e737 = long;
                    along = (((fract(_e723) - (_e728 * (1f - (_e729 / _e730)))) * _e735) / _e737);
                    let _e739 = across_2;
                    let _e742 = along;
                    let _e744 = along;
                    let _e749 = real;
                    let _e750 = drawn;
                    a_5 = ((max((1f - _e739), 0f) * clamp(((5f * _e742) * (1f - _e744)), 0f, 1f)) * min((_e749 / _e750), 1f));
                    let _e754 = off;
                    let _e757 = deep;
                    let _e760 = cell_1;
                    param_108 = (_e760 + vec2(11.9f));
                    let _e763 = hash21_u0028_vf2_u003b((&param_108));
                    let _e766 = radius;
                    let _e768 = (*dist);
                    let _e769 = t_1;
                    let _e773 = turn;
                    let _e779 = a_5;
                    a_5 = (_e779 * ((((0.3f * mix(1f, mix(2.4f, 0.85f, sqrt(_e754)), _e757)) * (0.5f + _e763)) * smoothstep(0f, (0.1f * _e766), (_e768 - _e769))) * smoothstep(0.1f, 0.4f, abs((1f - (_e773 / 9f))))));
                    let _e781 = a_5;
                    let _e782 = (_e781 > 0f);
                    phi_4458_ = _e782;
                    if _e782 {
                        let _e783 = p_11;
                        param_109 = _e783;
                        param_110 = 0i;
                        let _e784 = airCover_u0028_vf3_u003b_i1_u003b((&param_109), (&param_110));
                        phi_4458_ = (_e784 <= 0.5f);
                    }
                    let _e787 = phi_4458_;
                    if _e787 {
                        let _e788 = a_5;
                        let _e789 = seen_1;
                        let _e791 = p_11;
                        param_111 = _e791;
                        let _e792 = t_1;
                        param_112 = _e792;
                        let _e793 = (*ray_6);
                        param_113 = _e793;
                        let _e794 = (*l_2);
                        param_114 = _e794;
                        let _e795 = (*time_1);
                        param_115 = _e795;
                        let _e796 = (*tile_2);
                        param_116 = _e796;
                        let _e797 = (*clouds_1);
                        param_117 = _e797;
                        param_118 = 0.6f;
                        let _e798 = dropLight_u0028_vf3_u003b_f1_u003b_vf3_u003b_vf3_u003b_f1_u003b_vi2_u003b_b1_u003b_f1_u003b((&param_111), (&param_112), (&param_113), (&param_114), (&param_115), (&param_116), (&param_117), (&param_118));
                        let _e800 = (*glow_1);
                        (*glow_1) = (_e800 + (_e798 * (_e788 * _e789)));
                    }
                }
            }
            let _e802 = snow;
            let _e803 = (_e802 > 0f);
            phi_4492_ = _e803;
            if _e803 {
                let _e804 = layer_4;
                let _e805 = varied;
                phi_4492_ = (_e804 < select(4i, 6i, (_e805 > 0f)));
            }
            let _e810 = phi_4492_;
            if _e810 {
                fall = 1.4f;
                let _e811 = u_1;
                let _e812 = lean;
                let _e813 = fall;
                x_2 = (_e811 + (_e812 / _e813));
                let _e817 = p_11[1u];
                let _e818 = fall;
                let _e819 = (*time_1);
                y_2 = (_e817 + (_e818 * _e819));
                let _e822 = varied;
                let _e823 = y_2;
                let _e825 = (*time_1);
                let _e828 = seed;
                let _e832 = u_1;
                let _e834 = (*time_1);
                let _e837 = seed;
                let _e844 = x_2;
                x_2 = (_e844 + (_e822 * ((0.32f * sin((((0.9f * _e823) - (0.5f * _e825)) + _e828))) + (0.18f * sin((((1.7f * _e832) + (0.8f * _e834)) + (2f * _e837)))))));
                let _e846 = painted;
                let _e848 = radius;
                grid_1 = (0.35f * (1f + ((0.055f * _e846) * _e848)));
                let _e852 = layer_4;
                near = select(0f, 1f, (_e852 < 2i));
                let _e855 = x_2;
                let _e856 = y_2;
                let _e858 = grid_1;
                let _e862 = seed;
                cell_2 = ((floor((vec2<f32>(_e855, _e856) / vec2(_e858))) + vec2(_e862)) + vec2(41f));
                let _e867 = cell_2;
                param_119 = _e867;
                let _e868 = hash21_u0028_vf2_u003b((&param_119));
                let _e869 = snow;
                let _e870 = near;
                if (_e870 > 0f) {
                    local_21 = 0.3f;
                } else {
                    let _e872 = x_2;
                    let _e873 = y_2;
                    let _e875 = radius;
                    let _e880 = seed;
                    param_120 = ((vec2<f32>(_e872, _e873) / vec2((0.7f + (0.28f * _e875)))) + vec2(_e880));
                    let _e883 = noise2_u0028_vf2_u003b((&param_120));
                    local_21 = (2.6f * smoothstep(0.34f, 0.66f, _e883));
                }
                let _e886 = local_21;
                let _e887 = painted;
                if (_e868 < (_e869 * mix(1f, _e886, _e887))) {
                    let _e891 = x_2;
                    let _e892 = y_2;
                    let _e894 = grid_1;
                    let _e900 = cell_2;
                    param_121 = (_e900 + vec2(1.3f));
                    let _e903 = hash21_u0028_vf2_u003b((&param_121));
                    let _e904 = cell_2;
                    param_122 = (_e904 + vec2(9.1f));
                    let _e907 = hash21_u0028_vf2_u003b((&param_122));
                    let _e911 = grid_1;
                    center = (((floor((vec2<f32>(_e891, _e892) / vec2(_e894))) + vec2(0.2f)) + (vec2<f32>(_e903, _e907) * 0.6f)) * _e911);
                    let _e913 = (*time_1);
                    let _e915 = cell_2;
                    param_123 = (_e915 + vec2(4.4f));
                    let _e918 = hash21_u0028_vf2_u003b((&param_123));
                    let _e924 = center[0u];
                    center[0u] = (_e924 + (0.06f * sin(((_e913 * 1.7f) + (6.28f * _e918)))));
                    let _e927 = cell_2;
                    param_124 = (_e927 + vec2(6.2f));
                    let _e930 = hash21_u0028_vf2_u003b((&param_124));
                    other = _e930;
                    let _e931 = radius;
                    let _e934 = other;
                    let _e936 = other;
                    let _e939 = near;
                    let _e942 = varied;
                    let _e945 = varied;
                    let _e947 = (*pixelAngle);
                    let _e949 = t_1;
                    size_3 = max(((0.012f + (0.004f * _e931)) * mix(1f, ((0.3f + ((1.1f * _e934) * _e936)) + (0.35f * _e939)), _e942)), (((0.7f * _e945) * _e947) * _e949));
                    let _e952 = size_3;
                    let _e953 = grid_1;
                    let _e954 = near;
                    if (_e954 > 0f) {
                        local_22 = 0.085f;
                    } else {
                        let _e956 = other;
                        if (_e956 < 0.5f) {
                            local_23 = 0.05f;
                        } else {
                            let _e958 = other;
                            local_23 = select(0.15f, 0.09f, (_e958 < 0.86f));
                        }
                        let _e961 = local_23;
                        local_22 = _e961;
                    }
                    let _e962 = local_22;
                    let _e964 = (*pixelAngle);
                    let _e965 = t_1;
                    let _e968 = painted;
                    size_3 = mix(_e952, max((_e953 * _e962), (_e964 * _e965)), _e968);
                    let _e970 = x_2;
                    let _e971 = y_2;
                    let _e973 = center;
                    aside = (vec2<f32>(_e970, _e971) - _e973);
                    let _e975 = cell_2;
                    param_125 = (_e975 + vec2(3.7f));
                    let _e978 = hash21_u0028_vf2_u003b((&param_125));
                    let _e980 = (*time_1);
                    let _e981 = cell_2;
                    param_126 = (_e981 + vec2(8.8f));
                    let _e984 = hash21_u0028_vf2_u003b((&param_126));
                    turned = ((6.28f * _e978) + (_e980 * (_e984 - 0.5f)));
                    let _e988 = turned;
                    let _e991 = aside[0u];
                    let _e993 = turned;
                    let _e996 = aside[1u];
                    let _e999 = turned;
                    let _e1002 = aside[1u];
                    let _e1004 = turned;
                    let _e1007 = aside[0u];
                    dab = (vec2<f32>(((cos(_e988) * _e991) + (sin(_e993) * _e996)), ((cos(_e999) * _e1002) - (sin(_e1004) * _e1007))) * vec2<f32>(0.72f, 1.35f));
                    let _e1012 = aside;
                    let _e1013 = dab;
                    let _e1014 = painted;
                    let _e1018 = size_3;
                    r = (length(mix(_e1012, _e1013, vec2(_e1014))) / _e1018);
                    let _e1020 = near;
                    let _e1023 = varied;
                    let _e1025 = painted;
                    let _e1027 = r;
                    let _e1030 = near;
                    let _e1033 = varied;
                    let _e1035 = painted;
                    let _e1038 = turn;
                    let _e1039 = fall;
                    a_6 = (((1f - smoothstep(mix(mix(0.5f, (0.35f - (0.35f * _e1020)), _e1023), 0.8f, _e1025), 1f, _e1027)) * mix(mix(0.85f, (0.8f - (0.4f * _e1030)), _e1033), 0.9f, _e1035)) * smoothstep(0.1f, 0.4f, abs((1f - (_e1038 / _e1039)))));
                    let _e1045 = a_6;
                    let _e1046 = (_e1045 > 0f);
                    phi_4797_ = _e1046;
                    if _e1046 {
                        let _e1047 = p_11;
                        param_127 = _e1047;
                        param_128 = 1i;
                        let _e1048 = airCover_u0028_vf3_u003b_i1_u003b((&param_127), (&param_128));
                        phi_4797_ = (_e1048 <= 0.5f);
                    }
                    let _e1051 = phi_4797_;
                    if _e1051 {
                        let _e1052 = a_6;
                        let _e1053 = covered_1;
                        let _e1057 = p_11;
                        param_129 = _e1057;
                        let _e1058 = t_1;
                        param_130 = _e1058;
                        let _e1059 = (*ray_6);
                        param_131 = _e1059;
                        let _e1060 = (*l_2);
                        param_132 = _e1060;
                        let _e1061 = (*time_1);
                        param_133 = _e1061;
                        let _e1062 = (*tile_2);
                        param_134 = _e1062;
                        let _e1063 = (*clouds_1);
                        param_135 = _e1063;
                        param_136 = 1f;
                        let _e1064 = dropLight_u0028_vf3_u003b_f1_u003b_vf3_u003b_vf3_u003b_f1_u003b_vi2_u003b_b1_u003b_f1_u003b((&param_129), (&param_130), (&param_131), (&param_132), (&param_133), (&param_134), (&param_135), (&param_136));
                        let _e1066 = sum_1;
                        sum_1 = (_e1066 + (_e1064 * ((_e1052 * (1f - _e1053)) * 0.9f)));
                        let _e1068 = a_6;
                        let _e1069 = covered_1;
                        let _e1072 = covered_1;
                        covered_1 = (_e1072 + (_e1068 * (1f - _e1069)));
                    }
                }
            }
            continue;
        } else {
            break;
        }
        continuing {
            let _e1074 = layer_4;
            layer_4 = (_e1074 + 1i);
        }
    }
    let _e1076 = sum_1;
    let _e1077 = covered_1;
    return vec4<f32>(_e1076.x, _e1076.y, _e1076.z, _e1077);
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
    var local_24: f32;
    var density: f32;

    let _e319 = (*p_12)[1u];
    let _e323 = unnamed_1.fogData[6i][0u];
    let _e328 = unnamed_1.fogData[6i][1u];
    h_2 = ((_e319 - _e323) / _e328);
    let _e330 = h_2;
    let _e332 = h_2;
    if ((_e330 <= 0f) || (_e332 >= 1f)) {
        return vec2<f32>(0f, 0f);
    }
    let _e336 = (*p_12)[0u];
    let _e340 = unnamed_1.fogData[7i][0u];
    let _e343 = (*p_12)[1u];
    let _e347 = unnamed_1.fogData[6i][0u];
    let _e350 = (*p_12)[2u];
    let _e354 = unnamed_1.fogData[7i][1u];
    let _e360 = unnamed_1.fogData[7i][2u];
    q_5 = (vec3<f32>((_e336 - _e340), (_e343 - _e347), (_e350 - _e354)) / vec3(_e360));
    let _e363 = q_5;
    let _e365 = (_e363.xz * 0.23f);
    let _e369 = textureSampleLevel(cloudNoiseTexture, cloudNoiseSampler, vec3<f32>(_e365.x, _e365.y, 0.13f), 0f);
    let _e372 = q_5;
    let _e375 = ((mat2x2<f32>(vec2<f32>(0.8f, 0.6f), vec2<f32>(-0.6f, 0.8f)) * _e372.xz) * 0.57f);
    let _e379 = textureSampleLevel(cloudNoiseTexture, cloudNoiseSampler, vec3<f32>(_e375.x, _e375.y, 0.71f), 0f);
    field = ((0.62f * _e369.w) + (0.38f * _e379.w));
    let _e383 = field;
    let _e387 = unnamed_1.fogData[50i][0u];
    let _e392 = unnamed_1.fogData[50i][1u];
    place = clamp(((_e383 - _e387) * _e392), 0f, 1f);
    let _e395 = place;
    if (_e395 <= 0f) {
        return vec2<f32>(0f, 0f);
    }
    let _e397 = place;
    let _e401 = unnamed_1.fogData[49i][0u];
    top = (0.25f + (_e397 * mix(0.25f, 0.75f, _e401)));
    let _e405 = h_2;
    let _e406 = top;
    y_3 = (_e405 / _e406);
    let _e408 = y_3;
    if (_e408 >= 1f) {
        return vec2<f32>(0f, 0f);
    }
    let _e413 = unnamed_1.fogData[49i][0u];
    let _e415 = h_2;
    spread = (smoothstep(0.55f, 1f, _e413) * smoothstep(0.6f, 0.85f, _e415));
    let _e418 = h_2;
    let _e422 = unnamed_1.fogData[49i][0u];
    let _e427 = unnamed_1.fogData[49i][0u];
    let _e429 = q_5;
    let _e431 = (_e429.xz * 0.9f);
    let _e435 = textureSampleLevel(cloudNoiseTexture, cloudNoiseSampler, vec3<f32>(_e431.x, _e431.y, 0.37f), 0f);
    fold = (_e418 - (((0.1f * _e422) * _e427) * _e435.x));
    let _e439 = place;
    let _e441 = spread;
    let _e442 = place;
    let _e445 = y_3;
    let _e446 = y_3;
    let _e453 = unnamed_1.fogData[49i][0u];
    let _e458 = unnamed_1.fogData[49i][0u];
    let _e461 = fold;
    body = ((mix(sqrt(_e439), 1f, (_e441 * _e442)) * (1f - (_e445 * _e446))) * smoothstep(0f, (0.05f + ((0.12f * _e453) * _e458)), _e461));
    let _e464 = body;
    if (_e464 <= 0.05f) {
        return vec2<f32>(0f, 0f);
    }
    let _e469 = unnamed_1.fogData[49i][1u];
    let _e472 = q_5[1u];
    q_5[1u] = (_e472 - (0.1f * _e469));
    let _e475 = body;
    let _e476 = q_5;
    let _e478 = textureSampleLevel(cloudNoiseTexture, cloudNoiseSampler, (_e476 * 0.62f), 0f);
    left = (_e475 - (0.7f * (1f - _e478.x)));
    let _e483 = left;
    if (_e483 <= 0f) {
        return vec2<f32>(0f, 0f);
    }
    let _e485 = (*detail);
    if (_e485 > 0i) {
        let _e487 = (*detail);
        if (_e487 > 1i) {
            let _e489 = q_5;
            let _e491 = textureSampleLevel(cloudNoiseTexture, cloudNoiseSampler, (_e489 * vec3<f32>(2.3f, 2.7f, 2.3f)), 0f);
            local_24 = (1f - _e491.y);
        } else {
            local_24 = 0.45f;
        }
        let _e494 = local_24;
        let _e496 = left;
        left = (_e496 - (0.3f * _e494));
    }
    let _e501 = unnamed_1.fogData[6i][3u];
    let _e502 = left;
    let _e509 = unnamed_1.fogData[49i][0u];
    let _e512 = h_2;
    density = ((_e501 * clamp((7f * _e502), 0f, 1f)) * mix((0.6f - (0.35f * _e509)), 1f, smoothstep(0f, 0.3f, _e512)));
    let _e516 = density;
    let _e521 = unnamed_1.fogData[6i][3u];
    let _e525 = unnamed_1.fogData[6i][1u];
    let _e527 = top;
    let _e528 = h_2;
    let _e531 = place;
    return vec2<f32>(max(_e516, 0f), (((_e521 * _e525) * (_e527 - _e528)) * _e531));
}

fn cloudPhase_u0028_f1_u003b_f1_u003b(g_3: ptr<function, f32>, c_5: ptr<function, f32>) -> f32 {
    var d_2: f32;

    let _e307 = (*g_3);
    let _e308 = (*g_3);
    let _e311 = (*g_3);
    let _e313 = (*c_5);
    d_2 = ((1f + (_e307 * _e308)) - ((2f * _e311) * _e313));
    let _e316 = (*g_3);
    let _e317 = (*g_3);
    let _e320 = d_2;
    let _e322 = d_2;
    return ((1f - (_e316 * _e317)) / ((12.566371f * _e320) * sqrt(_e322)));
}

fn marchClouds_u0028_vf3_u003b_vf3_u003b_vf2_u003b_f1_u003b(eye_1: ptr<function, vec3<f32>>, ray_7: ptr<function, vec3<f32>>, span: ptr<function, vec2<f32>>, offset_1: ptr<function, f32>) -> vec4<f32> {
    var l_3: vec3<f32>;
    var local_25: vec3<f32>;
    var facing: f32;
    var sun_1: vec3<f32>;
    var local_26: vec3<f32>;
    var reach: f32;
    var least: f32;
    var steps: f32;
    var ratio_1: f32;
    var behind: f32;
    var grow: f32;
    var t_2: f32;
    var inside_3: i32;
    var light_1: vec3<f32>;
    var clear: f32;
    var far: f32;
    var round_: vec3<f32>;
    var param_137: f32;
    var param_138: f32;
    var param_139: f32;
    var param_140: f32;
    var param_141: f32;
    var param_142: f32;
    var param_143: f32;
    var param_144: f32;
    var k_2: i32;
    var dt: f32;
    var p_13: vec3<f32>;
    var param_145: vec3<f32>;
    var param_146: i32;
    var here: vec2<f32>;
    var param_147: vec3<f32>;
    var param_148: i32;
    var density_1: f32;
    var local_27: i32;
    var depth_2: f32;
    var at_7: f32;
    var stride: f32;
    var param_149: vec3<f32>;
    var param_150: i32;
    var param_151: vec3<f32>;
    var param_152: i32;
    var param_153: vec3<f32>;
    var param_154: i32;
    var param_155: vec3<f32>;
    var param_156: i32;
    var param_157: vec3<f32>;
    var param_158: i32;
    var param_159: vec3<f32>;
    var param_160: i32;
    var beam: vec3<f32>;
    var lit_2: vec3<f32>;
    var pass_: f32;
    var share_2: f32;
    var cover_1: f32;
    var away: f32;
    var seen_2: f32;

    let _e367 = unnamed_1.fogData[1i];
    let _e371 = unnamed_1.fogData[1i];
    if (dot(_e367.xyz, _e371.xyz) > 0.000000000001f) {
        let _e377 = unnamed_1.fogData[1i];
        local_25 = normalize(_e377.xyz);
    } else {
        local_25 = vec3<f32>(0f, 0f, 0f);
    }
    let _e380 = local_25;
    l_3 = _e380;
    let _e381 = (*ray_7);
    let _e382 = l_3;
    facing = dot(_e381, _e382);
    let _e385 = l_3[1u];
    if (_e385 > 0f) {
        let _e390 = unnamed_1.fogData[4i][0u];
        let _e394 = unnamed_1.fogData[48i];
        let _e398 = l_3[1u];
        local_26 = ((_e394.xyz * (3.1415927f * _e390)) * smoothstep(0f, 0.02f, _e398));
    } else {
        local_26 = vec3<f32>(0f, 0f, 0f);
    }
    let _e401 = local_26;
    sun_1 = _e401;
    let _e403 = (*span)[1u];
    let _e405 = (*span)[0u];
    reach = (_e403 - _e405);
    let _e410 = unnamed_1.fogData[6i][3u];
    let _e416 = unnamed_1.fogData[7i][2u];
    least = min((0.2f / max(_e410, 0.000001f)), (0.012f * _e416));
    let _e419 = reach;
    let _e420 = least;
    let _e426 = unnamed_1.fogData[4i][2u];
    steps = clamp((_e419 / max(_e420, 0.000001f)), 6f, floor((24f + (2f * _e426))));
    let _e432 = (*span)[1u];
    let _e434 = (*span)[0u];
    let _e436 = (*span)[1u];
    ratio_1 = clamp((_e432 / max(_e434, (0.02f * _e436))), 1.01f, 50f);
    let _e442 = (*span)[0u];
    let _e443 = reach;
    let _e444 = ratio_1;
    behind = (_e442 - (_e443 / (_e444 - 1f)));
    let _e448 = ratio_1;
    let _e449 = steps;
    grow = (pow(_e448, (1f / _e449)) - 1f);
    let _e454 = (*span)[0u];
    let _e455 = (*offset_1);
    let _e457 = (*span)[0u];
    let _e458 = behind;
    let _e461 = grow;
    t_2 = (_e454 + ((_e455 * (_e457 - _e458)) * _e461));
    inside_3 = 0i;
    light_1 = vec3<f32>(0f, 0f, 0f);
    clear = 1f;
    far = 0f;
    param_137 = 0.78f;
    let _e464 = facing;
    param_138 = _e464;
    let _e465 = cloudPhase_u0028_f1_u003b_f1_u003b((&param_137), (&param_138));
    param_139 = -0.25f;
    let _e467 = facing;
    param_140 = _e467;
    let _e468 = cloudPhase_u0028_f1_u003b_f1_u003b((&param_139), (&param_140));
    param_141 = 0.4f;
    let _e471 = facing;
    param_142 = _e471;
    let _e472 = cloudPhase_u0028_f1_u003b_f1_u003b((&param_141), (&param_142));
    param_143 = -0.12f;
    let _e474 = facing;
    param_144 = _e474;
    let _e475 = cloudPhase_u0028_f1_u003b_f1_u003b((&param_143), (&param_144));
    round_ = vec3<f32>(((0.68f * _e465) + (0.32f * _e468)), ((0.68f * _e472) + (0.32f * _e475)), 0.07957747f);
    k_2 = 0i;
    loop {
        let _e479 = k_2;
        if (_e479 < 640i) {
            let _e481 = t_2;
            let _e483 = (*span)[1u];
            let _e485 = clear;
            if ((_e481 >= _e483) || (_e485 < 0.01f)) {
                break;
            }
            let _e488 = t_2;
            let _e489 = behind;
            let _e491 = grow;
            dt = ((_e488 - _e489) * _e491);
            let _e493 = (*eye_1);
            let _e494 = (*ray_7);
            let _e495 = t_2;
            p_13 = (_e493 + (_e494 * _e495));
            let _e498 = inside_3;
            if (_e498 == 0i) {
                let _e500 = p_13;
                param_145 = _e500;
                param_146 = 0i;
                let _e501 = cloudDensity_u0028_vf3_u003b_i1_u003b((&param_145), (&param_146));
                if (_e501.x <= 0f) {
                    let _e504 = dt;
                    let _e505 = t_2;
                    t_2 = (_e505 + _e504);
                } else {
                    inside_3 = 8i;
                    let _e507 = t_2;
                    let _e508 = dt;
                    let _e512 = (*span)[0u];
                    let _e513 = (*offset_1);
                    let _e515 = dt;
                    t_2 = max((_e507 - (0.75f * _e508)), (_e512 + ((_e513 * 0.25f) * _e515)));
                }
                continue;
            }
            let _e519 = dt;
            let _e522 = (*span)[1u];
            let _e523 = t_2;
            dt = min((0.25f * _e519), (_e522 - _e523));
            let _e526 = t_2;
            let _e527 = behind;
            let _e530 = grow;
            let _e532 = t_2;
            t_2 = (_e532 + ((0.25f * (_e526 - _e527)) * _e530));
            let _e534 = p_13;
            param_147 = _e534;
            param_148 = 2i;
            let _e535 = cloudDensity_u0028_vf3_u003b_i1_u003b((&param_147), (&param_148));
            here = _e535;
            let _e537 = here[0u];
            density_1 = _e537;
            let _e538 = density_1;
            if (_e538 > 0f) {
                local_27 = 8i;
            } else {
                let _e540 = inside_3;
                local_27 = (_e540 - 1i);
            }
            let _e542 = local_27;
            inside_3 = _e542;
            let _e543 = density_1;
            if (_e543 <= 0f) {
                continue;
            }
            depth_2 = 0f;
            at_7 = 0f;
            let _e548 = unnamed_1.fogData[6i][1u];
            stride = (0.035f * _e548);
            let _e551 = sun_1[0u];
            let _e553 = sun_1[1u];
            let _e556 = sun_1[2u];
            if (((_e551 + _e553) + _e556) > 0f) {
                let _e559 = p_13;
                let _e560 = l_3;
                let _e561 = at_7;
                let _e562 = stride;
                param_149 = (_e559 + (_e560 * (_e561 + (0.5f * _e562))));
                param_150 = 2i;
                let _e567 = cloudDensity_u0028_vf3_u003b_i1_u003b((&param_149), (&param_150));
                let _e569 = stride;
                let _e571 = depth_2;
                depth_2 = (_e571 + (_e567.x * _e569));
                let _e573 = stride;
                let _e574 = at_7;
                at_7 = (_e574 + _e573);
                let _e576 = stride;
                stride = (_e576 * 1.75f);
                let _e578 = p_13;
                let _e579 = l_3;
                let _e580 = at_7;
                let _e581 = stride;
                param_151 = (_e578 + (_e579 * (_e580 + (0.5f * _e581))));
                param_152 = 2i;
                let _e586 = cloudDensity_u0028_vf3_u003b_i1_u003b((&param_151), (&param_152));
                let _e588 = stride;
                let _e590 = depth_2;
                depth_2 = (_e590 + (_e586.x * _e588));
                let _e592 = stride;
                let _e593 = at_7;
                at_7 = (_e593 + _e592);
                let _e595 = stride;
                stride = (_e595 * 1.75f);
                let _e597 = p_13;
                let _e598 = l_3;
                let _e599 = at_7;
                let _e600 = stride;
                param_153 = (_e597 + (_e598 * (_e599 + (0.5f * _e600))));
                param_154 = 1i;
                let _e605 = cloudDensity_u0028_vf3_u003b_i1_u003b((&param_153), (&param_154));
                let _e607 = stride;
                let _e609 = depth_2;
                depth_2 = (_e609 + (_e605.x * _e607));
                let _e611 = stride;
                let _e612 = at_7;
                at_7 = (_e612 + _e611);
                let _e614 = stride;
                stride = (_e614 * 1.75f);
                let _e616 = p_13;
                let _e617 = l_3;
                let _e618 = at_7;
                let _e619 = stride;
                param_155 = (_e616 + (_e617 * (_e618 + (0.5f * _e619))));
                param_156 = 1i;
                let _e624 = cloudDensity_u0028_vf3_u003b_i1_u003b((&param_155), (&param_156));
                let _e626 = stride;
                let _e628 = depth_2;
                depth_2 = (_e628 + (_e624.x * _e626));
                let _e630 = stride;
                let _e631 = at_7;
                at_7 = (_e631 + _e630);
                let _e633 = stride;
                stride = (_e633 * 1.75f);
                let _e635 = p_13;
                let _e636 = l_3;
                let _e637 = at_7;
                let _e638 = stride;
                param_157 = (_e635 + (_e636 * (_e637 + (0.5f * _e638))));
                param_158 = 1i;
                let _e643 = cloudDensity_u0028_vf3_u003b_i1_u003b((&param_157), (&param_158));
                let _e645 = stride;
                let _e647 = depth_2;
                depth_2 = (_e647 + (_e643.x * _e645));
                let _e649 = stride;
                let _e650 = at_7;
                at_7 = (_e650 + _e649);
                let _e652 = stride;
                stride = (_e652 * 1.75f);
                let _e654 = p_13;
                let _e655 = l_3;
                let _e656 = at_7;
                let _e657 = stride;
                param_159 = (_e654 + (_e655 * (_e656 + (0.5f * _e657))));
                param_160 = 1i;
                let _e662 = cloudDensity_u0028_vf3_u003b_i1_u003b((&param_159), (&param_160));
                let _e664 = stride;
                let _e666 = depth_2;
                depth_2 = (_e666 + (_e662.x * _e664));
                let _e668 = stride;
                let _e669 = at_7;
                at_7 = (_e669 + _e668);
                let _e671 = stride;
                stride = (_e671 * 1.75f);
            }
            let _e673 = depth_2;
            beam = (exp((vec3<f32>(1f, 0.3f, 0.08f) * -(_e673))) * vec3<f32>(0.8f, 0.75f, 0.55f));
            let _e678 = sun_1;
            let _e679 = beam;
            let _e680 = round_;
            lit_2 = (_e678 * dot(_e679, _e680));
            let _e685 = unnamed_1.fogData[5i];
            let _e689 = unnamed_1.fogData[52i];
            let _e693 = here[1u];
            let _e699 = lit_2;
            lit_2 = (_e699 + ((_e685.xyz + _e689.xyz) * (0.3f + (1.2f / (1f + (0.11f * _e693))))));
            let _e701 = density_1;
            let _e703 = dt;
            pass_ = exp((-(_e701) * _e703));
            let _e706 = clear;
            let _e707 = pass_;
            share_2 = (_e706 * (1f - _e707));
            let _e710 = share_2;
            let _e711 = lit_2;
            let _e713 = light_1;
            light_1 = (_e713 + (_e711 * _e710));
            let _e715 = share_2;
            let _e716 = p_13;
            let _e717 = (*eye_1);
            let _e720 = far;
            far = (_e720 + (_e715 * distance(_e716, _e717)));
            let _e722 = pass_;
            let _e723 = clear;
            clear = (_e723 * _e722);
            continue;
        } else {
            break;
        }
        continuing {
            let _e725 = k_2;
            k_2 = (_e725 + 1i);
        }
    }
    let _e727 = clear;
    cover_1 = (1f - _e727);
    let _e729 = cover_1;
    if (_e729 < 0.0001f) {
        return vec4<f32>(0f, 0f, 0f, 1f);
    }
    let _e731 = far;
    let _e732 = cover_1;
    let _e737 = unnamed_1.fogData[49i][2u];
    away = ((_e731 / _e732) / _e737);
    let _e739 = away;
    let _e741 = away;
    let _e744 = away;
    seen_2 = (exp(((-6f * _e739) * _e741)) * (1f - smoothstep(0.75f, 1f, _e744)));
    let _e748 = light_1;
    let _e749 = seen_2;
    let _e750 = (_e748 * _e749);
    let _e751 = cover_1;
    let _e752 = seen_2;
    return vec4<f32>(_e750.x, _e750.y, _e750.z, (1f - (_e751 * _e752)));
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

    let _e317 = textureDimensions(cloudImageTexture, 0i);
    size_4 = vec2<f32>(vec2<i32>(_e317));
    let _e320 = (*uv_5);
    let _e321 = size_4;
    at_8 = ((_e320 * _e321) - vec2(0.5f));
    let _e325 = at_8;
    f_5 = fract(_e325);
    let _e327 = f_5;
    let _e328 = at_8;
    at_8 = (_e328 - _e327);
    let _e330 = f_5;
    g_4 = (vec2(1f) - _e330);
    let _e333 = g_4;
    let _e334 = g_4;
    let _e336 = g_4;
    a_7 = (((_e333 * _e334) * _e336) / vec2(6f));
    let _e340 = f_5;
    let _e342 = f_5;
    let _e344 = f_5;
    b_2 = (vec2(0.6666667f) - (((_e340 * 0.5f) * _e342) * (vec2(2f) - _e344)));
    let _e350 = f_5;
    let _e351 = f_5;
    let _e353 = f_5;
    d_3 = (((_e350 * _e351) * _e353) / vec2(6f));
    let _e357 = a_7;
    let _e360 = b_2;
    let _e362 = d_3;
    c_6 = (((vec2(1f) - _e357) - _e360) - _e362);
    let _e364 = a_7;
    let _e365 = b_2;
    low = (_e364 + _e365);
    let _e367 = c_6;
    let _e368 = d_3;
    high = (_e367 + _e368);
    let _e370 = at_8;
    let _e373 = b_2;
    let _e374 = low;
    let _e377 = size_4;
    first_3 = (((_e370 - vec2(0.5f)) + (_e373 / _e374)) / _e377);
    let _e379 = at_8;
    let _e382 = d_3;
    let _e383 = high;
    let _e386 = size_4;
    second = (((_e379 + vec2(1.5f)) + (_e382 / _e383)) / _e386);
    let _e389 = low[1u];
    let _e391 = low[0u];
    let _e392 = first_3;
    let _e393 = textureSampleLevel(cloudImageTexture, cloudImageSampler, _e392, 0f);
    let _e396 = high[0u];
    let _e398 = second[0u];
    let _e400 = first_3[1u];
    let _e402 = textureSampleLevel(cloudImageTexture, cloudImageSampler, vec2<f32>(_e398, _e400), 0f);
    let _e407 = high[1u];
    let _e409 = low[0u];
    let _e411 = first_3[0u];
    let _e413 = second[1u];
    let _e415 = textureSampleLevel(cloudImageTexture, cloudImageSampler, vec2<f32>(_e411, _e413), 0f);
    let _e418 = high[0u];
    let _e419 = second;
    let _e420 = textureSampleLevel(cloudImageTexture, cloudImageSampler, _e419, 0f);
    return ((((_e393 * _e391) + (_e402 * _e396)) * _e389) + (((_e415 * _e409) + (_e420 * _e418)) * _e407));
}

fn cloudStrokes_u0028_vf2_u003b_vf3_u003b_vf3_u003b_vf3_u003b(uv_6: ptr<function, vec2<f32>>, ray_8: ptr<function, vec3<f32>>, right: ptr<function, vec3<f32>>, down: ptr<function, vec3<f32>>) -> vec4<f32> {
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
    var param_161: vec2<f32>;
    var b_3: f32;
    var param_162: vec2<f32>;
    var order: f32;
    var param_163: vec2<f32>;
    var az: f32;
    var el: f32;
    var to: vec3<f32>;
    var side_4: vec3<f32>;
    var d_4: vec2<f32>;
    var turn_1: f32;
    var param_164: vec2<f32>;
    var cs: f32;
    var sn: f32;
    var end: f32;
    var param_165: vec2<f32>;
    var cloud: vec4<f32>;
    var param_166: vec2<f32>;
    var param_167: vec2<f32>;
    var hair: f32;
    var param_168: vec2<f32>;
    var cover_2: f32;
    var covers: f32;
    var weigh: vec3<f32>;
    var full: f32;
    var shade: f32;
    var phi_9264_: bool;
    var phi_9410_: bool;

    let _e353 = (*ray_8)[1u];
    up_1 = asin(clamp(_e353, -1f, 1f));
    let _e357 = (*ray_8)[2u];
    let _e359 = (*ray_8)[0u];
    round_1 = atan2(_e357, _e359);
    best = -1f;
    let _e361 = (*uv_6);
    middle = _e361;
    tone = vec4<f32>(0f, 0f, 0f, 0f);
    pass_1 = 1i;
    loop {
        let _e362 = pass_1;
        let _e364 = best;
        if ((_e362 >= 0i) && (_e364 < 0f)) {
            let _e370 = unnamed_1.fogData[50i][2u];
            let _e371 = pass_1;
            high_1 = (_e370 * select(1f, 1.7f, (_e371 == 0i)));
            let _e375 = up_1;
            let _e376 = high_1;
            row = floor((_e375 / _e376));
            y_4 = -1i;
            loop {
                let _e379 = y_4;
                if (_e379 <= 1i) {
                    let _e381 = row;
                    let _e382 = y_4;
                    line = (_e381 + f32(_e382));
                    let _e385 = line;
                    let _e387 = high_1;
                    level = ((_e385 + 0.5f) * _e387);
                    let _e389 = level;
                    let _e393 = high_1;
                    count_3 = max(floor(((6.2831855f * max(cos(_e389), 0.02f)) / (1.9f * _e393))), 3f);
                    let _e398 = count_3;
                    step_ = (6.2831855f / _e398);
                    let _e400 = round_1;
                    let _e402 = step_;
                    column_1 = floor(((_e400 + 3.1415927f) / _e402));
                    x_3 = -1i;
                    loop {
                        let _e405 = x_3;
                        if (_e405 <= 1i) {
                            let _e407 = column_1;
                            let _e408 = x_3;
                            let _e410 = (_e407 + f32(_e408));
                            let _e411 = count_3;
                            which = (_e410 - (floor((_e410 / _e411)) * _e411));
                            let _e416 = which;
                            let _e417 = line;
                            let _e418 = pass_1;
                            cell_3 = vec2<f32>(_e416, (_e417 + (173f * f32(_e418))));
                            let _e423 = cell_3;
                            param_161 = (_e423 + vec2(3.7f));
                            let _e426 = hash21_u0028_vf2_u003b((&param_161));
                            a_8 = _e426;
                            let _e427 = cell_3;
                            param_162 = ((_e427 * 1.7f) + vec2(91.3f));
                            let _e431 = hash21_u0028_vf2_u003b((&param_162));
                            b_3 = _e431;
                            let _e432 = cell_3;
                            param_163 = (_e432 + vec2(517.1f));
                            let _e435 = hash21_u0028_vf2_u003b((&param_163));
                            order = _e435;
                            let _e436 = order;
                            let _e437 = best;
                            let _e438 = (_e436 <= _e437);
                            phi_9264_ = _e438;
                            if !(_e438) {
                                let _e440 = pass_1;
                                let _e442 = a_8;
                                phi_9264_ = ((_e440 == 1i) && (_e442 > 0.62f));
                            }
                            let _e446 = phi_9264_;
                            if _e446 {
                                continue;
                            }
                            let _e447 = which;
                            let _e449 = a_8;
                            let _e453 = step_;
                            az = ((((_e447 + 0.5f) + (0.5f * (_e449 - 0.5f))) * _e453) - 3.1415927f);
                            let _e456 = level;
                            let _e457 = b_3;
                            let _e460 = high_1;
                            el = (_e456 + ((0.6f * (_e457 - 0.5f)) * _e460));
                            let _e463 = el;
                            let _e465 = az;
                            let _e468 = el;
                            let _e470 = el;
                            let _e472 = az;
                            let _e476 = (*ray_8);
                            to = (vec3<f32>((cos(_e463) * cos(_e465)), sin(_e468), (cos(_e470) * sin(_e472))) - _e476);
                            let _e479 = (*ray_8)[2u];
                            let _e482 = (*ray_8)[0u];
                            side_4 = normalize((vec3<f32>(-(_e479), 0f, _e482) + vec3<f32>(0.00001f, 0f, 0f)));
                            let _e486 = to;
                            let _e487 = side_4;
                            let _e489 = to;
                            let _e490 = side_4;
                            let _e491 = (*ray_8);
                            d_4 = -(vec2<f32>(dot(_e486, _e487), dot(_e489, cross(_e490, _e491))));
                            let _e496 = cell_3;
                            param_164 = (_e496 + vec2(41f));
                            let _e499 = hash21_u0028_vf2_u003b((&param_164));
                            turn_1 = (2.2f * (_e499 - 0.5f));
                            let _e502 = turn_1;
                            cs = cos(_e502);
                            let _e504 = turn_1;
                            sn = sin(_e504);
                            let _e506 = cs;
                            let _e508 = d_4[0u];
                            let _e510 = sn;
                            let _e512 = d_4[1u];
                            let _e515 = cs;
                            let _e517 = d_4[1u];
                            let _e519 = sn;
                            let _e521 = d_4[0u];
                            let _e525 = high_1;
                            d_4 = (vec2<f32>(((_e506 * _e508) + (_e510 * _e512)), ((_e515 * _e517) - (_e519 * _e521))) / (vec2<f32>(1.75f, 0.8f) * _e525));
                            let _e528 = a_8;
                            let _e532 = d_4[0u];
                            let _e535 = d_4[0u];
                            let _e539 = d_4[1u];
                            d_4[1u] = (_e539 + ((((0.22f * (_e528 - 0.5f)) * _e532) * _e535) * 4f));
                            let _e543 = d_4[1u];
                            let _e545 = a_8;
                            let _e548 = b_3;
                            param_165 = vec2<f32>(((_e543 * 6f) + (_e545 * 40f)), (_e548 * 20f));
                            let _e551 = noise2_u0028_vf2_u003b((&param_165));
                            end = (1f - (0.32f * _e551));
                            let _e555 = d_4[1u];
                            let _e558 = d_4[0u];
                            let _e561 = d_4[0u];
                            let _e564 = (abs(_e555) > (1f - ((0.35f * _e558) * _e561)));
                            phi_9410_ = _e564;
                            if !(_e564) {
                                let _e567 = d_4[0u];
                                let _e569 = end;
                                phi_9410_ = (abs(_e567) > _e569);
                            }
                            let _e572 = phi_9410_;
                            if _e572 {
                                continue;
                            }
                            let _e573 = order;
                            best = _e573;
                            let _e574 = (*uv_6);
                            let _e575 = to;
                            let _e576 = (*right);
                            let _e578 = (*right);
                            let _e579 = (*right);
                            let _e582 = to;
                            let _e583 = (*down);
                            let _e585 = (*down);
                            let _e586 = (*down);
                            middle = (_e574 + vec2<f32>((dot(_e575, _e576) / dot(_e578, _e579)), (dot(_e582, _e583) / dot(_e585, _e586))));
                            let _e591 = a_8;
                            let _e592 = b_3;
                            let _e593 = d_4;
                            tone = vec4<f32>(_e591, _e592, _e593.x, _e593.y);
                            continue;
                        } else {
                            break;
                        }
                        continuing {
                            let _e597 = x_3;
                            x_3 = (_e597 + 1i);
                        }
                    }
                    continue;
                } else {
                    break;
                }
                continuing {
                    let _e599 = y_4;
                    y_4 = (_e599 + 1i);
                }
            }
            continue;
        } else {
            break;
        }
        continuing {
            let _e601 = pass_1;
            pass_1 = (_e601 - 1i);
        }
    }
    let _e603 = middle;
    param_166 = clamp(_e603, vec2<f32>(0f, 0f), vec2<f32>(1f, 1f));
    let _e605 = cloudPicture_u0028_vf2_u003b((&param_166));
    cloud = _e605;
    let _e607 = cloud[3u];
    if (_e607 < 0f) {
        let _e609 = (*uv_6);
        param_167 = _e609;
        let _e610 = cloudPicture_u0028_vf2_u003b((&param_167));
        return _e610;
    }
    let _e611 = best;
    if (_e611 < 0f) {
        let _e613 = cloud;
        return _e613;
    }
    let _e615 = tone[3u];
    let _e618 = tone[0u];
    let _e622 = tone[2u];
    let _e625 = tone[1u];
    param_168 = vec2<f32>(((_e615 * 7f) + (_e618 * 50f)), ((_e622 * 1.4f) + (_e625 * 9f)));
    let _e629 = noise2_u0028_vf2_u003b((&param_168));
    hair = (_e629 - 0.5f);
    let _e632 = cloud[3u];
    cover_2 = (1f - _e632);
    let _e634 = cover_2;
    if (_e634 < 0.001f) {
        return vec4<f32>(0f, 0f, 0f, 1f);
    }
    let _e636 = cover_2;
    covers = smoothstep(0.22f, 0.72f, _e636);
    let _e638 = cloud;
    let _e640 = covers;
    let _e642 = cover_2;
    let _e644 = ((_e638.xyz * _e640) / vec3(_e642));
    let _e645 = covers;
    cloud = vec4<f32>(_e644.x, _e644.y, _e644.z, (1f - _e645));
    weigh = vec3<f32>(0.2126f, 0.7152f, 0.0722f);
    let _e654 = unnamed_1.fogData[4i][0u];
    let _e658 = unnamed_1.fogData[48i];
    let _e663 = unnamed_1.fogData[5i];
    let _e667 = weigh;
    full = dot(((_e658.xyz * (0.55f * _e654)) + (_e663.xyz * 1.2f)), _e667);
    let _e669 = cloud;
    let _e671 = weigh;
    let _e673 = covers;
    let _e674 = full;
    shade = (1f - smoothstep(0.25f, 0.85f, (dot(_e669.xyz, _e671) / max((_e673 * _e674), 0.000001f))));
    let _e680 = shade;
    let _e683 = cloud;
    let _e685 = (_e683.xyz * mix(vec3<f32>(1.04f, 1.01f, 0.97f), vec3<f32>(0.62f, 0.73f, 1f), vec3(_e680)));
    cloud[0u] = _e685.x;
    cloud[1u] = _e685.y;
    cloud[2u] = _e685.z;
    let _e693 = tone[0u];
    let _e697 = hair;
    let _e701 = tone[1u];
    let _e705 = cloud;
    let _e707 = (_e705.xyz * (mix(vec3<f32>(1.05f, 1f, 0.94f), vec3<f32>(0.95f, 1f, 1.06f), vec3(_e701)) * ((1f + (0.16f * (_e693 - 0.5f))) + (0.12f * _e697))));
    cloud[0u] = _e707.x;
    cloud[1u] = _e707.y;
    cloud[2u] = _e707.z;
    let _e714 = cloud;
    return _e714;
}

fn cloudSpan_u0028_vf3_u003b_vf3_u003b(eye_2: ptr<function, vec3<f32>>, ray_9: ptr<function, vec3<f32>>) -> vec2<f32> {
    var low_1: f32;
    var high_2: f32;
    var local_28: vec2<f32>;
    var a_9: f32;
    var b_4: f32;

    let _e314 = unnamed_1.fogData[6i][0u];
    let _e316 = (*eye_2)[1u];
    low_1 = (_e314 - _e316);
    let _e318 = low_1;
    let _e322 = unnamed_1.fogData[6i][1u];
    high_2 = (_e318 + _e322);
    let _e325 = (*ray_9)[1u];
    if (abs(_e325) < 0.00001f) {
        let _e328 = low_1;
        let _e330 = high_2;
        if ((_e328 < 0f) && (_e330 > 0f)) {
            let _e336 = unnamed_1.fogData[49i][2u];
            local_28 = vec2<f32>(0f, _e336);
        } else {
            local_28 = vec2<f32>(0f, 0f);
        }
        let _e338 = local_28;
        return _e338;
    }
    let _e339 = low_1;
    let _e341 = (*ray_9)[1u];
    a_9 = (_e339 / _e341);
    let _e343 = high_2;
    let _e345 = (*ray_9)[1u];
    b_4 = (_e343 / _e345);
    let _e347 = a_9;
    let _e348 = b_4;
    let _e351 = a_9;
    let _e352 = b_4;
    let _e357 = unnamed_1.fogData[49i][2u];
    return vec2<f32>(max(min(_e347, _e348), 0f), min(max(_e351, _e352), _e357));
}

fn turn_u0028_vf4_u003b_vf3_u003b(q_6: ptr<function, vec4<f32>>, v_1: ptr<function, vec3<f32>>) -> vec3<f32> {
    let _e306 = (*v_1);
    let _e307 = (*q_6);
    let _e309 = (*q_6);
    let _e311 = (*v_1);
    let _e314 = (*q_6)[3u];
    let _e315 = (*v_1);
    return (_e306 + (cross(_e307.xyz, (cross(_e309.xyz, _e311) + (_e315 * _e314))) * 2f));
}

fn volumeDensity_u0028_i1_u003b_vf3_u003b_f1_u003b(v_2: ptr<function, i32>, p_14: ptr<function, vec3<f32>>, time_2: ptr<function, f32>) -> f32 {
    var sphere: vec4<f32>;
    var motion: vec4<f32>;
    var box: vec4<f32>;
    var local_29: vec3<f32>;
    var r2_1: f32;
    var density_2: f32;
    var inside_4: vec3<f32>;
    var param_169: vec4<f32>;
    var param_170: vec3<f32>;
    var edge_2: vec3<f32>;
    var w: vec3<f32>;
    var billow: f32;
    var param_171: vec2<f32>;
    var param_172: vec2<f32>;

    let _e321 = (*v_2);
    let _e327 = unnamed_1.fogData[((8i + (5i * _e321)) + 0i)];
    sphere = _e327;
    let _e328 = (*v_2);
    let _e334 = unnamed_1.fogData[((8i + (5i * _e328)) + 2i)];
    motion = _e334;
    let _e335 = (*v_2);
    let _e341 = unnamed_1.fogData[((8i + (5i * _e335)) + 4i)];
    box = _e341;
    let _e342 = (*p_14);
    let _e343 = sphere;
    local_29 = (_e342 - _e343.xyz);
    let _e346 = local_29;
    let _e347 = local_29;
    let _e350 = sphere[3u];
    let _e352 = sphere[3u];
    r2_1 = (dot(_e346, _e347) / (_e350 * _e352));
    let _e355 = (*v_2);
    let _e362 = unnamed_1.fogData[((8i + (5i * _e355)) + 1i)][3u];
    density_2 = _e362;
    let _e363 = r2_1;
    let _e365 = density_2;
    if ((_e363 >= 1f) || (_e365 <= 0f)) {
        return 0f;
    }
    let _e369 = box[0u];
    if (_e369 > 0f) {
        let _e371 = box;
        let _e373 = (*v_2);
        let _e379 = unnamed_1.fogData[((8i + (5i * _e373)) + 3i)];
        param_169 = _e379;
        let _e380 = local_29;
        param_170 = _e380;
        let _e381 = turn_u0028_vf4_u003b_vf3_u003b((&param_169), (&param_170));
        inside_4 = (_e371.xyz - abs(_e381));
        let _e384 = inside_4;
        if any((_e384 <= vec3<f32>(0f, 0f, 0f))) {
            return 0f;
        }
        let _e387 = box;
        let _e390 = box[3u];
        let _e395 = inside_4;
        edge_2 = smoothstep(vec3<f32>(0f, 0f, 0f), max(min(_e387.xyz, vec3(_e390)), vec3(0.000001f)), _e395);
        let _e398 = edge_2[0u];
        let _e400 = edge_2[1u];
        let _e403 = edge_2[2u];
        let _e405 = density_2;
        density_2 = (_e405 * ((_e398 * _e400) * _e403));
    } else {
        let _e407 = r2_1;
        let _e409 = r2_1;
        let _e412 = density_2;
        density_2 = (_e412 * ((1f - _e407) * (1f - _e409)));
    }
    let _e415 = motion[3u];
    if (_e415 > 0f) {
        let _e417 = local_29;
        let _e418 = motion;
        let _e420 = (*time_2);
        let _e424 = sphere[3u];
        w = ((_e417 - (_e418.xyz * _e420)) * (3f / _e424));
        let _e427 = w;
        param_171 = (_e427.xz + vec2(1.7f));
        let _e431 = noise2_u0028_vf2_u003b((&param_171));
        let _e432 = w;
        param_172 = ((_e432.xy * 1.3f) + vec2(4.1f));
        let _e437 = noise2_u0028_vf2_u003b((&param_172));
        billow = (0.5f * (_e431 + _e437));
        let _e440 = billow;
        let _e444 = motion[3u];
        let _e446 = density_2;
        density_2 = (_e446 * mix(1f, (0.3f + (1.4f * _e440)), _e444));
    }
    let _e448 = density_2;
    return _e448;
}

fn noise3_u0028_vf3_u003b(p_15: ptr<function, vec3<f32>>) -> f32 {
    var q_7: vec3<f32>;
    var f_6: vec3<f32>;

    let _e307 = (*p_15);
    q_7 = floor(_e307);
    let _e309 = (*p_15);
    let _e310 = q_7;
    f_6 = (_e309 - _e310);
    let _e312 = q_7;
    let _e313 = f_6;
    let _e314 = f_6;
    let _e316 = f_6;
    let _e326 = textureSampleLevel(cloudNoiseTexture, cloudNoiseSampler, (((_e312 + ((_e313 * _e314) * (vec3(3f) - (_e316 * 2f)))) + vec3(0.5f)) / vec3(64f)), 0f);
    return _e326.z;
}

fn mistPoint_u0028_vi2_u003b(at_9: ptr<function, vec2<i32>>) -> vec2<f32> {
    var pair: vec4<f32>;
    var local_30: vec2<f32>;

    let _e310 = unnamed_1.fogData[53i][3u];
    let _e313 = (*at_9)[0u];
    let _e318 = (*at_9)[1u];
    let _e320 = textureLoad(localLightDataTexture, vec2<i32>((i32(_e310) + (_e313 >> u32(1i))), _e318), 0i);
    pair = _e320;
    let _e322 = (*at_9)[0u];
    if ((_e322 & 1i) == 0i) {
        let _e325 = pair;
        local_30 = _e325.xy;
    } else {
        let _e327 = pair;
        local_30 = _e327.zw;
    }
    let _e329 = local_30;
    return _e329;
}

fn mistAt_u0028_vf2_u003b(p_16: ptr<function, vec2<f32>>) -> vec2<f32> {
    var at_10: vec2<f32>;
    var last: f32;
    var q_8: vec2<i32>;
    var f_7: vec2<f32>;
    var param_173: vec2<i32>;
    var param_174: vec2<i32>;
    var param_175: vec2<i32>;
    var param_176: vec2<i32>;
    var phi_3516_: bool;

    let _e313 = (*p_16);
    let _e316 = unnamed_1.fogData[53i];
    let _e322 = unnamed_1.fogData[53i][2u];
    at_10 = ((_e313 - _e316.xy) * _e322);
    let _e327 = unnamed_1.fogData[57i][2u];
    last = (_e327 - 1f);
    let _e329 = at_10;
    let _e331 = any((_e329 < vec2<f32>(0f, 0f)));
    phi_3516_ = _e331;
    if !(_e331) {
        let _e333 = at_10;
        let _e334 = last;
        phi_3516_ = any((_e333 >= vec2(_e334)));
    }
    let _e339 = phi_3516_;
    if _e339 {
        return vec2<f32>(0f, 0f);
    }
    let _e340 = at_10;
    q_8 = vec2<i32>(_e340);
    let _e342 = at_10;
    let _e343 = q_8;
    f_7 = (_e342 - vec2<f32>(_e343));
    let _e346 = q_8;
    param_173 = _e346;
    let _e347 = mistPoint_u0028_vi2_u003b((&param_173));
    let _e348 = q_8;
    param_174 = (_e348 + vec2<i32>(1i, 0i));
    let _e350 = mistPoint_u0028_vi2_u003b((&param_174));
    let _e352 = f_7[0u];
    let _e355 = q_8;
    param_175 = (_e355 + vec2<i32>(0i, 1i));
    let _e357 = mistPoint_u0028_vi2_u003b((&param_175));
    let _e358 = q_8;
    param_176 = (_e358 + vec2<i32>(1i, 1i));
    let _e360 = mistPoint_u0028_vi2_u003b((&param_176));
    let _e362 = f_7[0u];
    let _e366 = f_7[1u];
    return mix(mix(_e347, _e350, vec2(_e352)), mix(_e357, _e360, vec2(_e362)), vec2(_e366));
}

fn mistDensity_u0028_vf3_u003b(p_17: ptr<function, vec3<f32>>) -> f32 {
    var here_1: vec2<f32>;
    var param_177: vec2<f32>;
    var soft: f32;
    var uneven: f32;
    var below: f32;
    var density_3: f32;
    var w_1: vec3<f32>;
    var broad: f32;
    var param_178: vec3<f32>;
    var fine: f32;
    var param_179: vec3<f32>;
    var billow_1: f32;
    var wakes: i32;
    var i_6: i32;
    var way: vec4<f32>;
    var size_5: vec4<f32>;
    var along_1: vec2<f32>;
    var from_: vec2<f32>;
    var t_3: f32;
    var off_1: f32;
    var phi_3596_: bool;

    let _e328 = unnamed_1.fogData[54i][2u];
    if (_e328 <= 0f) {
        return 0f;
    }
    let _e330 = (*p_17);
    param_177 = _e330.xz;
    let _e332 = mistAt_u0028_vf2_u003b((&param_177));
    here_1 = _e332;
    let _e336 = unnamed_1.fogData[54i][1u];
    soft = _e336;
    let _e340 = unnamed_1.fogData[54i][3u];
    uneven = _e340;
    let _e342 = here_1[0u];
    let _e346 = unnamed_1.fogData[54i][0u];
    let _e349 = (*p_17)[1u];
    below = ((_e342 + _e346) - _e349);
    let _e352 = here_1[1u];
    let _e353 = (_e352 <= 0f);
    phi_3596_ = _e353;
    if !(_e353) {
        let _e355 = below;
        let _e356 = uneven;
        let _e358 = soft;
        phi_3596_ = (_e355 <= (-(_e356) * _e358));
    }
    let _e362 = phi_3596_;
    if _e362 {
        return 0f;
    }
    let _e366 = unnamed_1.fogData[54i][2u];
    let _e368 = here_1[1u];
    density_3 = (_e366 * _e368);
    let _e370 = uneven;
    if (_e370 > 0f) {
        let _e373 = (*p_17)[0u];
        let _e375 = (*p_17)[1u];
        let _e378 = (*p_17)[2u];
        let _e383 = unnamed_1.fogData[55i][2u];
        let _e388 = unnamed_1.fogData[55i][0u];
        let _e392 = unnamed_1.fogData[55i][3u];
        let _e396 = unnamed_1.fogData[55i][1u];
        w_1 = ((vec3<f32>(_e373, (2.2f * _e375), _e378) * _e383) - vec3<f32>(_e388, _e392, _e396));
        let _e399 = w_1;
        param_178 = _e399;
        let _e400 = noise3_u0028_vf3_u003b((&param_178));
        broad = _e400;
        let _e401 = w_1;
        let _e403 = broad;
        let _e408 = unnamed_1.fogData[55i][3u];
        param_179 = ((_e401 * 2.7f) + vec3<f32>((3.1f + _e403), (0.6f * _e408), 7.7f));
        let _e412 = noise3_u0028_vf3_u003b((&param_179));
        fine = _e412;
        let _e413 = broad;
        let _e415 = fine;
        billow_1 = ((0.65f * _e413) + (0.35f * _e415));
        let _e418 = uneven;
        let _e419 = soft;
        let _e421 = billow_1;
        let _e425 = below;
        below = (_e425 + ((_e418 * _e419) * ((2.4f * _e421) - 1.4f)));
        let _e427 = billow_1;
        let _e430 = uneven;
        let _e432 = density_3;
        density_3 = (_e432 * mix(1f, (smoothstep(0.22f, 0.72f, _e427) * 1.5f), _e430));
    }
    let _e434 = soft;
    let _e435 = below;
    let _e437 = density_3;
    density_3 = (_e437 * smoothstep(0f, _e434, _e435));
    let _e442 = unnamed_1.fogData[57i][3u];
    wakes = i32(_e442);
    i_6 = 0i;
    loop {
        let _e444 = i_6;
        if (_e444 < 6i) {
            let _e446 = i_6;
            let _e447 = wakes;
            if (_e446 >= _e447) {
                break;
            }
            let _e449 = i_6;
            let _e455 = unnamed_1.fogData[((56i + (2i * _e449)) + 0i)];
            way = _e455;
            let _e456 = i_6;
            let _e462 = unnamed_1.fogData[((56i + (2i * _e456)) + 1i)];
            size_5 = _e462;
            let _e463 = way;
            let _e465 = way;
            along_1 = (_e463.zw - _e465.xy);
            let _e468 = (*p_17);
            let _e470 = way;
            from_ = (_e468.xz - _e470.xy);
            let _e473 = from_;
            let _e474 = along_1;
            let _e476 = along_1;
            let _e477 = along_1;
            t_3 = clamp((dot(_e473, _e474) / max(dot(_e476, _e477), 0.000001f)), 0f, 1f);
            let _e482 = from_;
            let _e483 = along_1;
            let _e484 = t_3;
            let _e489 = size_5[0u];
            off_1 = (length((_e482 - (_e483 * _e484))) / _e489);
            let _e492 = size_5[1u];
            let _e493 = t_3;
            let _e497 = off_1;
            let _e502 = density_3;
            density_3 = (_e502 * (1f - ((_e492 * (1f - (0.8f * _e493))) * (1f - smoothstep(0.35f, 1f, _e497)))));
            continue;
        } else {
            break;
        }
        continuing {
            let _e504 = i_6;
            i_6 = (_e504 + 1i);
        }
    }
    let _e506 = density_3;
    return _e506;
}

fn boxPart_u0028_i1_u003b_vf3_u003b_vf3_u003b_f1_u003b(v_3: ptr<function, i32>, eye_3: ptr<function, vec3<f32>>, ray_10: ptr<function, vec3<f32>>, limit_1: ptr<function, f32>) -> vec2<f32> {
    var size_6: vec3<f32>;
    var from_1: vec3<f32>;
    var param_180: vec4<f32>;
    var param_181: vec3<f32>;
    var along_2: vec3<f32>;
    var param_182: vec4<f32>;
    var param_183: vec3<f32>;
    var a_10: vec3<f32>;
    var b_5: vec3<f32>;
    var near_1: vec3<f32>;
    var far_1: vec3<f32>;

    let _e319 = (*v_3);
    let _e325 = unnamed_1.fogData[((8i + (5i * _e319)) + 4i)];
    size_6 = _e325.xyz;
    let _e327 = (*v_3);
    let _e331 = (*eye_3);
    let _e332 = (*v_3);
    let _e338 = unnamed_1.fogData[((8i + (5i * _e332)) + 0i)];
    let _e343 = unnamed_1.fogData[((8i + (5i * _e327)) + 3i)];
    param_180 = _e343;
    param_181 = (_e331 - _e338.xyz);
    let _e344 = turn_u0028_vf4_u003b_vf3_u003b((&param_180), (&param_181));
    from_1 = _e344;
    let _e345 = (*v_3);
    let _e351 = unnamed_1.fogData[((8i + (5i * _e345)) + 3i)];
    param_182 = _e351;
    let _e352 = (*ray_10);
    param_183 = _e352;
    let _e353 = turn_u0028_vf4_u003b_vf3_u003b((&param_182), (&param_183));
    along_2 = _e353;
    let _e354 = along_2;
    let _e355 = along_2;
    along_2 = select(_e354, vec3<f32>(0.000001f, 0.000001f, 0.000001f), (abs(_e355) < vec3<f32>(0.000001f, 0.000001f, 0.000001f)));
    let _e359 = size_6;
    let _e361 = from_1;
    let _e363 = along_2;
    a_10 = ((-(_e359) - _e361) / _e363);
    let _e365 = size_6;
    let _e366 = from_1;
    let _e368 = along_2;
    b_5 = ((_e365 - _e366) / _e368);
    let _e370 = a_10;
    let _e371 = b_5;
    near_1 = min(_e370, _e371);
    let _e373 = a_10;
    let _e374 = b_5;
    far_1 = max(_e373, _e374);
    let _e377 = near_1[0u];
    let _e379 = near_1[1u];
    let _e382 = near_1[2u];
    let _e386 = far_1[0u];
    let _e388 = far_1[1u];
    let _e391 = far_1[2u];
    let _e392 = (*limit_1);
    return vec2<f32>(max(max(_e377, _e379), max(_e382, 0f)), min(min(_e386, _e388), min(_e391, _e392)));
}

fn boxSpan_u0028_vf3_u003b_vf3_u003b_f1_u003b_i1_u003b(eye_4: ptr<function, vec3<f32>>, ray_11: ptr<function, vec3<f32>>, limit_2: ptr<function, f32>, volumes: ptr<function, i32>) -> vec2<f32> {
    var span_1: vec2<f32>;
    var v_4: i32;
    var part_1: vec2<f32>;
    var param_184: i32;
    var param_185: vec3<f32>;
    var param_186: vec3<f32>;
    var param_187: f32;

    let _e315 = (*limit_2);
    span_1 = vec2<f32>(_e315, 0f);
    v_4 = 0i;
    loop {
        let _e317 = v_4;
        if (_e317 < 8i) {
            let _e319 = v_4;
            let _e320 = (*volumes);
            if (_e319 >= _e320) {
                break;
            }
            let _e322 = v_4;
            let _e329 = unnamed_1.fogData[((8i + (5i * _e322)) + 4i)][0u];
            if (_e329 <= 0f) {
                continue;
            }
            let _e331 = v_4;
            param_184 = _e331;
            let _e332 = (*eye_4);
            param_185 = _e332;
            let _e333 = (*ray_11);
            param_186 = _e333;
            let _e334 = (*limit_2);
            param_187 = _e334;
            let _e335 = boxPart_u0028_i1_u003b_vf3_u003b_vf3_u003b_f1_u003b((&param_184), (&param_185), (&param_186), (&param_187));
            part_1 = _e335;
            let _e337 = part_1[1u];
            let _e339 = part_1[0u];
            if (_e337 > _e339) {
                let _e342 = span_1[0u];
                let _e344 = part_1[0u];
                let _e347 = span_1[1u];
                let _e349 = part_1[1u];
                span_1 = vec2<f32>(min(_e342, _e344), max(_e347, _e349));
            }
            continue;
        } else {
            break;
        }
        continuing {
            let _e352 = v_4;
            v_4 = (_e352 + 1i);
        }
    }
    let _e354 = span_1;
    return _e354;
}

fn fogDepth_u0028_vf3_u003b_vf3_u003b_f1_u003b(eye_5: ptr<function, vec3<f32>>, ray_12: ptr<function, vec3<f32>>, t_4: ptr<function, f32>) -> f32 {
    var k_3: f32;
    var from_2: f32;
    var rise_1: f32;
    var to_1: f32;
    var a_11: f32;
    var local_31: f32;
    var b_6: f32;
    var local_32: f32;

    let _e318 = unnamed_1.fogData[3i][1u];
    k_3 = _e318;
    let _e320 = (*eye_5)[1u];
    let _e324 = unnamed_1.fogData[3i][0u];
    from_2 = (_e320 - _e324);
    let _e327 = (*ray_12)[1u];
    let _e328 = (*t_4);
    rise_1 = (_e327 * _e328);
    let _e330 = from_2;
    let _e331 = rise_1;
    to_1 = (_e330 + _e331);
    let _e333 = rise_1;
    let _e335 = k_3;
    if ((abs(_e333) * _e335) < 0.01f) {
        let _e341 = unnamed_1.fogData[2i][3u];
        let _e342 = k_3;
        let _e344 = from_2;
        let _e345 = rise_1;
        let _e352 = (*t_4);
        return ((_e341 * exp((-(_e342) * max((_e344 + (0.5f * _e345)), 0f)))) * _e352);
    }
    let _e354 = from_2;
    if (_e354 > 0f) {
        let _e356 = k_3;
        let _e358 = from_2;
        let _e362 = k_3;
        local_31 = ((1f - exp((-(_e356) * _e358))) / _e362);
    } else {
        let _e364 = from_2;
        local_31 = _e364;
    }
    let _e365 = local_31;
    a_11 = _e365;
    let _e366 = to_1;
    if (_e366 > 0f) {
        let _e368 = k_3;
        let _e370 = to_1;
        let _e374 = k_3;
        local_32 = ((1f - exp((-(_e368) * _e370))) / _e374);
    } else {
        let _e376 = to_1;
        local_32 = _e376;
    }
    let _e377 = local_32;
    b_6 = _e377;
    let _e381 = unnamed_1.fogData[2i][3u];
    let _e382 = b_6;
    let _e383 = a_11;
    let _e387 = (*ray_12)[1u];
    return ((_e381 * (_e382 - _e383)) / _e387);
}

fn areaNearest_u0028_vf3_u003b_vf3_u003b_vf3_u003b_vf3_u003b(from_3: ptr<function, vec3<f32>>, ray_13: ptr<function, vec3<f32>>, side_5: ptr<function, vec3<f32>>, rise_2: ptr<function, vec3<f32>>) -> vec2<f32> {
    var t_5: f32;
    var apart: f32;
    var n_3: i32;
    var p_18: vec3<f32>;
    var q_9: vec3<f32>;

    let _e313 = (*from_3);
    let _e314 = (*ray_13);
    t_5 = -(dot(_e313, _e314));
    apart = 0f;
    n_3 = 0i;
    loop {
        let _e317 = n_3;
        if (_e317 < 3i) {
            let _e319 = (*from_3);
            let _e320 = (*ray_13);
            let _e321 = t_5;
            p_18 = (_e319 + (_e320 * _e321));
            let _e324 = (*side_5);
            let _e325 = p_18;
            let _e326 = (*side_5);
            let _e328 = (*side_5);
            let _e329 = (*side_5);
            let _e334 = (*rise_2);
            let _e335 = p_18;
            let _e336 = (*rise_2);
            let _e338 = (*rise_2);
            let _e339 = (*rise_2);
            q_9 = ((_e324 * clamp((dot(_e325, _e326) / dot(_e328, _e329)), -1f, 1f)) + (_e334 * clamp((dot(_e335, _e336) / dot(_e338, _e339)), -1f, 1f)));
            let _e345 = q_9;
            let _e346 = (*from_3);
            let _e348 = (*ray_13);
            t_5 = dot((_e345 - _e346), _e348);
            let _e350 = (*from_3);
            let _e351 = (*ray_13);
            let _e352 = t_5;
            let _e355 = q_9;
            apart = length(((_e350 + (_e351 * _e352)) - _e355));
            continue;
        } else {
            break;
        }
        continuing {
            let _e358 = n_3;
            n_3 = (_e358 + 1i);
        }
    }
    let _e360 = t_5;
    let _e361 = apart;
    return vec2<f32>(_e360, _e361);
}

fn clipCone_u0028_vf2_u003b_vf3_u003b_vf3_u003b_vf3_u003b_f1_u003b(span_2: ptr<function, vec2<f32>>, from_4: ptr<function, vec3<f32>>, ray_14: ptr<function, vec3<f32>>, axis_2: ptr<function, vec3<f32>>, cosine: ptr<function, f32>) -> vec2<f32> {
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
    var local_33: vec2<f32>;
    var local_34: vec2<f32>;

    let _e322 = (*axis_2);
    let _e323 = (*ray_14);
    along_3 = dot(_e322, _e323);
    let _e325 = (*axis_2);
    let _e326 = (*from_4);
    start = dot(_e325, _e326);
    let _e328 = (*cosine);
    let _e329 = (*cosine);
    c2_ = (_e328 * _e329);
    let _e331 = along_3;
    let _e332 = along_3;
    let _e334 = c2_;
    a_12 = ((_e331 * _e332) - _e334);
    let _e336 = along_3;
    let _e337 = start;
    let _e339 = c2_;
    let _e340 = (*ray_14);
    let _e341 = (*from_4);
    b_7 = ((_e336 * _e337) - (_e339 * dot(_e340, _e341)));
    let _e345 = start;
    let _e346 = start;
    let _e348 = c2_;
    let _e349 = (*from_4);
    let _e350 = (*from_4);
    c_7 = ((_e345 * _e346) - (_e348 * dot(_e349, _e350)));
    let _e354 = a_12;
    if (abs(_e354) < 0.00001f) {
        let _e357 = a_12;
        a_12 = select(0.00001f, -0.00001f, (_e357 < 0f));
    }
    let _e360 = b_7;
    let _e361 = b_7;
    let _e363 = a_12;
    let _e364 = c_7;
    root = ((_e360 * _e361) - (_e363 * _e364));
    let _e367 = root;
    if (_e367 <= 0f) {
        let _e369 = a_12;
        let _e371 = (*span_2);
        return select(_e371, vec2<f32>(1f, 0f), vec2((_e369 < 0f)));
    }
    let _e374 = root;
    root = sqrt(_e374);
    let _e376 = b_7;
    let _e378 = root;
    let _e380 = a_12;
    first_4 = ((-(_e376) - _e378) / _e380);
    let _e382 = b_7;
    let _e384 = root;
    let _e386 = a_12;
    second_1 = ((-(_e382) + _e384) / _e386);
    let _e388 = first_4;
    let _e389 = second_1;
    lo_1 = min(_e388, _e389);
    let _e391 = first_4;
    let _e392 = second_1;
    hi_1 = max(_e391, _e392);
    let _e394 = a_12;
    if (_e394 < 0f) {
        let _e396 = start;
        let _e397 = along_3;
        let _e399 = lo_1;
        let _e400 = hi_1;
        if ((_e396 + ((_e397 * 0.5f) * (_e399 + _e400))) > 0f) {
            let _e406 = (*span_2)[0u];
            let _e407 = lo_1;
            let _e410 = (*span_2)[1u];
            let _e411 = hi_1;
            local_33 = vec2<f32>(max(_e406, _e407), min(_e410, _e411));
        } else {
            local_33 = vec2<f32>(1f, 0f);
        }
        let _e414 = local_33;
        return _e414;
    }
    let _e415 = along_3;
    if (_e415 > 0f) {
        let _e418 = (*span_2)[0u];
        let _e419 = hi_1;
        let _e422 = (*span_2)[1u];
        local_34 = vec2<f32>(max(_e418, _e419), _e422);
    } else {
        let _e425 = (*span_2)[0u];
        let _e427 = (*span_2)[1u];
        let _e428 = lo_1;
        local_34 = vec2<f32>(_e425, min(_e427, _e428));
    }
    let _e431 = local_34;
    return _e431;
}

fn lampGlow_u0028_vf3_u003b_vf3_u003b_f1_u003b_f1_u003b_vi2_u003b_f1_u003b_f1_u003b_vf2_u003b_vf4_u003b_vf4_u003b(eye_6: ptr<function, vec3<f32>>, ray_15: ptr<function, vec3<f32>>, limit_3: ptr<function, f32>, offset_2: ptr<function, f32>, tile_3: ptr<function, vec2<i32>>, rainHaze: ptr<function, f32>, snowHaze: ptr<function, f32>, cover_3: ptr<function, vec2<f32>>, early: ptr<function, vec4<f32>>, late: ptr<function, vec4<f32>>) -> vec3<f32> {
    var grid_2: vec4<f32>;
    var slices_1: vec4<f32>;
    var g_5: f32;
    var k_4: f32;
    var low_2: f32;
    var below_1: f32;
    var local_35: f32;
    var sum_2: vec3<f32>;
    var taps: i32;
    var clustered: bool;
    var masked: bool;
    var lights: i32;
    var lists: i32;
    var local_36: i32;
    var local_37: i32;
    var slice_1: i32;
    var first_5: i32;
    var count_4: i32;
    var mask: i32;
    var address: i32;
    var param_188: i32;
    var cluster_1: i32;
    var ranges_1: vec4<f32>;
    var param_189: i32;
    var entry_1: vec2<f32>;
    var local_38: vec2<f32>;
    var m: i32;
    var item_1: i32;
    var i_7: i32;
    var param_190: i32;
    var source_1: vec4<f32>;
    var param_191: i32;
    var from_5: vec3<f32>;
    var middle_1: f32;
    var r2_2: f32;
    var near2_: f32;
    var reach_1: f32;
    var span_3: vec2<f32>;
    var enter: f32;
    var home: i32;
    var local_39: i32;
    var settings_1: vec4<f32>;
    var param_192: i32;
    var intensity_1: vec4<f32>;
    var param_193: i32;
    var cone_1: vec4<f32>;
    var spot: bool;
    var moreAt: i32;
    var more_2: vec4<f32>;
    var local_40: vec4<f32>;
    var param_194: i32;
    var own: f32;
    var area: bool;
    var patterned_1: bool;
    var side_6: vec3<f32>;
    var rise_3: vec3<f32>;
    var param_195: i32;
    var param_196: i32;
    var param_197: vec2<f32>;
    var param_198: vec3<f32>;
    var param_199: vec3<f32>;
    var param_200: vec3<f32>;
    var param_201: f32;
    var h_3: f32;
    var shift: f32;
    var along_4: f32;
    var plane: f32;
    var param_202: i32;
    var param_203: i32;
    var nearest: vec2<f32>;
    var param_204: vec3<f32>;
    var param_205: vec3<f32>;
    var param_206: vec3<f32>;
    var param_207: vec3<f32>;
    var a_13: f32;
    var b_8: f32;
    var center_1: f32;
    var sides: vec2<f32>;
    var total: f32;
    var whole: f32;
    var lit_3: f32;
    var colored: vec3<f32>;
    var smoothTaps: i32;
    var nearest_1: f32;
    var reaches: f32;
    var shadowed: bool;
    var both: bool;
    var last_1: i32;
    var local_41: i32;
    var n_4: i32;
    var place_1: f32;
    var local_42: f32;
    var local_43: f32;
    var local_44: f32;
    var local_45: f32;
    var x_4: f32;
    var t_6: f32;
    var y_5: f32;
    var d2_3: f32;
    var ratio_2: f32;
    var cosine_1: f32;
    var glow_2: vec4<f32>;
    var p_19: vec3<f32>;
    var light_2: f32;
    var param_208: vec3<f32>;
    var param_209: vec3<f32>;
    var param_210: vec3<f32>;
    var param_211: vec3<f32>;
    var param_212: f32;
    var angle_3: f32;
    var local_46: f32;
    var high_3: f32;
    var thin: f32;
    var fog: f32;
    var depth_3: f32;
    var local_47: f32;
    var param_213: vec3<f32>;
    var param_214: vec3<f32>;
    var param_215: f32;
    var local_48: f32;
    var open: bool;
    var local_49: f32;
    var param_216: vec3<f32>;
    var param_217: i32;
    var local_50: f32;
    var param_218: vec3<f32>;
    var param_219: i32;
    var param_220: vec3<f32>;
    var eighth: f32;
    var part_2: i32;
    var before_1: f32;
    var local_51: f32;
    var local_52: f32;
    var after: f32;
    var local_53: f32;
    var thicker: f32;
    var local_54: f32;
    var param_221: f32;
    var param_222: vec3<f32>;
    var param_223: vec3<f32>;
    var param_224: f32;
    var param_225: f32;
    var passed: vec3<f32>;
    var apart_1: f32;
    var local_55: f32;
    var param_226: i32;
    var param_227: vec3<f32>;
    var param_228: vec3<f32>;
    var param_229: vec3<f32>;
    var param_230: vec3<f32>;
    var param_231: i32;
    var param_232: f32;
    var param_233: f32;
    var param_234: vec3<f32>;
    var param_235: vec3<f32>;
    var local_56: f32;
    var param_236: i32;
    var param_237: f32;
    var param_238: f32;
    var param_239: vec3<f32>;
    var param_240: vec3<f32>;
    var phi_5232_: bool;
    var phi_5476_: bool;
    var phi_6014_: bool;

    let _e477 = unnamed.localLights[1i];
    grid_2 = _e477;
    let _e480 = unnamed.localLights[2i];
    slices_1 = _e480;
    let _e484 = unnamed_1.fogData[3i][2u];
    g_5 = _e484;
    let _e488 = unnamed_1.fogData[3i][1u];
    k_4 = _e488;
    let _e490 = (*eye_6)[1u];
    let _e494 = unnamed_1.fogData[3i][0u];
    low_2 = (_e490 - _e494);
    let _e496 = low_2;
    if (_e496 > 0f) {
        let _e498 = k_4;
        let _e500 = low_2;
        let _e504 = k_4;
        local_35 = ((1f - exp((-(_e498) * _e500))) / _e504);
    } else {
        let _e506 = low_2;
        local_35 = _e506;
    }
    let _e507 = local_35;
    below_1 = _e507;
    sum_2 = vec3<f32>(0f, 0f, 0f);
    let _e511 = unnamed_1.fogData[4i][2u];
    taps = clamp((4i + (i32(_e511) / 2i)), 8i, 40i);
    let _e519 = unnamed_1.fogData[50i][3u];
    clustered = (i32(_e519) == 0i);
    let _e525 = unnamed_1.fogData[50i][3u];
    masked = (i32(_e525) > 1i);
    let _e531 = unnamed.localLights[0i][0u];
    lights = i32(_e531);
    let _e533 = clustered;
    if _e533 {
        let _e535 = grid_2[2u];
        local_36 = i32(_e535);
    } else {
        let _e537 = masked;
        if _e537 {
            let _e538 = lights;
            local_37 = ((_e538 + 23i) / 24i);
        } else {
            local_37 = 1i;
        }
        let _e541 = local_37;
        local_36 = _e541;
    }
    let _e542 = local_36;
    lists = _e542;
    slice_1 = 0i;
    loop {
        let _e543 = slice_1;
        let _e544 = lists;
        if (_e543 < _e544) {
            first_5 = 0i;
            let _e546 = lights;
            count_4 = _e546;
            mask = 0i;
            let _e547 = masked;
            if _e547 {
                let _e548 = slice_1;
                let _e551 = grid_2[1u];
                let _e555 = (*tile_3)[1u];
                let _e558 = grid_2[0u];
                let _e562 = (*tile_3)[0u];
                address = (((((_e548 / 4i) * i32(_e551)) + _e555) * i32(_e558)) + _e562);
                let _e567 = unnamed_1.fogData[50i][3u];
                let _e569 = address;
                param_188 = (i32(_e567) + _e569);
                let _e571 = lightTexel_u0028_i1_u003b((&param_188));
                let _e572 = slice_1;
                let _e573 = (_e572 & 3i);
                mask = i32(select(select(select(_e571[0i], _e571[1i], (1i == _e573)), _e571[2i], (2i == _e573)), _e571[3i], (3i == _e573)));
                let _e589 = mask;
                count_4 = countOneBits(_e589);
            } else {
                let _e591 = clustered;
                if _e591 {
                    let _e592 = slice_1;
                    let _e593 = (_e592 > 0i);
                    phi_5232_ = _e593;
                    if _e593 {
                        let _e595 = slices_1[0u];
                        let _e596 = slice_1;
                        let _e599 = slices_1[1u];
                        let _e603 = (*limit_3);
                        phi_5232_ = ((_e595 * exp((f32(_e596) / _e599))) > _e603);
                    }
                    let _e606 = phi_5232_;
                    if _e606 {
                        break;
                    }
                    let _e607 = slice_1;
                    let _e609 = grid_2[1u];
                    let _e613 = (*tile_3)[1u];
                    let _e616 = grid_2[0u];
                    let _e620 = (*tile_3)[0u];
                    cluster_1 = ((((_e607 * i32(_e609)) + _e613) * i32(_e616)) + _e620);
                    let _e623 = grid_2[3u];
                    let _e625 = cluster_1;
                    param_189 = (i32(_e623) + (_e625 / 2i));
                    let _e628 = lightTexel_u0028_i1_u003b((&param_189));
                    ranges_1 = _e628;
                    let _e629 = cluster_1;
                    if ((_e629 & 1i) == 0i) {
                        let _e632 = ranges_1;
                        local_38 = _e632.xy;
                    } else {
                        let _e634 = ranges_1;
                        local_38 = _e634.zw;
                    }
                    let _e636 = local_38;
                    entry_1 = _e636;
                    let _e638 = entry_1[0u];
                    first_5 = i32(_e638);
                    let _e641 = entry_1[1u];
                    count_4 = i32(_e641);
                }
            }
            m = 0i;
            loop {
                let _e643 = m;
                let _e644 = count_4;
                if (_e643 < _e644) {
                    let _e646 = first_5;
                    let _e647 = m;
                    item_1 = (_e646 + _e647);
                    let _e649 = item_1;
                    i_7 = _e649;
                    let _e650 = masked;
                    if _e650 {
                        let _e651 = slice_1;
                        let _e653 = mask;
                        i_7 = ((24i * _e651) + firstTrailingBit(_e653));
                        let _e656 = mask;
                        let _e658 = mask;
                        mask = (_e658 & (_e656 - 1i));
                    } else {
                        let _e660 = clustered;
                        if _e660 {
                            let _e662 = slices_1[2u];
                            let _e664 = item_1;
                            param_190 = (i32(_e662) + (_e664 / 4i));
                            let _e667 = lightTexel_u0028_i1_u003b((&param_190));
                            let _e668 = item_1;
                            let _e669 = (_e668 & 3i);
                            i_7 = i32(select(select(select(_e667[0i], _e667[1i], (1i == _e669)), _e667[2i], (2i == _e669)), _e667[3i], (3i == _e669)));
                        }
                    }
                    let _e685 = i_7;
                    param_191 = (4i * _e685);
                    let _e687 = lightTexel_u0028_i1_u003b((&param_191));
                    source_1 = _e687;
                    let _e688 = (*eye_6);
                    let _e689 = source_1;
                    from_5 = (_e688 - _e689.xyz);
                    let _e692 = from_5;
                    let _e693 = (*ray_15);
                    middle_1 = -(dot(_e692, _e693));
                    let _e697 = source_1[3u];
                    let _e699 = source_1[3u];
                    r2_2 = (_e697 * _e699);
                    let _e701 = from_5;
                    let _e702 = from_5;
                    let _e704 = middle_1;
                    let _e705 = middle_1;
                    near2_ = max((dot(_e701, _e702) - (_e704 * _e705)), 0f);
                    let _e709 = near2_;
                    let _e710 = r2_2;
                    if (_e709 >= _e710) {
                        continue;
                    }
                    let _e712 = r2_2;
                    let _e713 = near2_;
                    reach_1 = sqrt((_e712 - _e713));
                    let _e716 = middle_1;
                    let _e717 = reach_1;
                    let _e720 = middle_1;
                    let _e721 = reach_1;
                    let _e723 = (*limit_3);
                    span_3 = vec2<f32>(max((_e716 - _e717), 0f), min((_e720 + _e721), _e723));
                    let _e727 = span_3[1u];
                    let _e729 = span_3[0u];
                    if (_e727 <= _e729) {
                        continue;
                    }
                    let _e731 = clustered;
                    if _e731 {
                        let _e733 = span_3[0u];
                        let _e735 = span_3[1u];
                        enter = mix(_e733, _e735, 0.001f);
                        let _e737 = enter;
                        let _e739 = slices_1[0u];
                        if (_e737 <= _e739) {
                            local_39 = 0i;
                        } else {
                            let _e741 = enter;
                            let _e743 = slices_1[0u];
                            let _e747 = slices_1[1u];
                            local_39 = i32(floor((log((_e741 / _e743)) * _e747)));
                        }
                        let _e751 = local_39;
                        home = _e751;
                        let _e752 = home;
                        let _e753 = slice_1;
                        if (_e752 != _e753) {
                            continue;
                        }
                    }
                    let _e755 = i_7;
                    param_192 = ((4i * _e755) + 3i);
                    let _e758 = lightTexel_u0028_i1_u003b((&param_192));
                    settings_1 = _e758;
                    let _e759 = i_7;
                    param_193 = ((4i * _e759) + 1i);
                    let _e762 = lightTexel_u0028_i1_u003b((&param_193));
                    intensity_1 = _e762;
                    cone_1 = vec4<f32>(0f, 0f, 0f, 0f);
                    let _e764 = settings_1[2u];
                    if (_e764 <= 0f) {
                        continue;
                    }
                    let _e767 = intensity_1[3u];
                    spot = (_e767 > 0.5f);
                    let _e770 = grid_2[3u];
                    let _e772 = i_7;
                    let _e776 = unnamed.localLights[0i][0u];
                    moreAt = (i32(_e770) + (3i * (_e772 - i32(_e776))));
                    let _e782 = intensity_1[3u];
                    if (abs((_e782 - 0.5f)) > 1f) {
                        let _e786 = moreAt;
                        param_194 = _e786;
                        let _e787 = lightTexel_u0028_i1_u003b((&param_194));
                        local_40 = _e787;
                    } else {
                        local_40 = vec4<f32>(0f, 0f, 0f, 0f);
                    }
                    let _e788 = local_40;
                    more_2 = _e788;
                    let _e790 = more_2[1u];
                    own = _e790;
                    let _e791 = spot;
                    phi_5476_ = _e791;
                    if _e791 {
                        let _e793 = more_2[2u];
                        phi_5476_ = (_e793 > 0f);
                    }
                    let _e796 = phi_5476_;
                    area = _e796;
                    let _e798 = more_2[2u];
                    patterned_1 = (_e798 < 0f);
                    if NO_LAMP_PATTERNS {
                        patterned_1 = false;
                    }
                    side_6 = vec3<f32>(0f, 0f, 0f);
                    rise_3 = vec3<f32>(0f, 0f, 0f);
                    let _e800 = patterned_1;
                    if _e800 {
                        let _e801 = i_7;
                        param_195 = ((4i * _e801) + 2i);
                        let _e804 = lightTexel_u0028_i1_u003b((&param_195));
                        cone_1 = _e804;
                    }
                    let _e805 = spot;
                    if _e805 {
                        let _e806 = i_7;
                        param_196 = ((4i * _e806) + 2i);
                        let _e809 = lightTexel_u0028_i1_u003b((&param_196));
                        cone_1 = _e809;
                        let _e811 = cone_1[3u];
                        if (_e811 > 0f) {
                            let _e813 = span_3;
                            param_197 = _e813;
                            let _e814 = from_5;
                            param_198 = _e814;
                            let _e815 = (*ray_15);
                            param_199 = _e815;
                            let _e816 = cone_1;
                            param_200 = _e816.xyz;
                            let _e819 = cone_1[3u];
                            param_201 = _e819;
                            let _e820 = clipCone_u0028_vf2_u003b_vf3_u003b_vf3_u003b_vf3_u003b_f1_u003b((&param_197), (&param_198), (&param_199), (&param_200), (&param_201));
                            span_3 = _e820;
                        }
                        let _e822 = span_3[1u];
                        let _e824 = span_3[0u];
                        if (_e822 <= _e824) {
                            continue;
                        }
                    }
                    let _e826 = near2_;
                    h_3 = max(sqrt(_e826), 0.1f);
                    shift = 0f;
                    let _e829 = area;
                    if _e829 {
                        let _e830 = cone_1;
                        let _e832 = (*ray_15);
                        along_4 = dot(_e830.xyz, _e832);
                        let _e834 = cone_1;
                        let _e836 = from_5;
                        plane = -(dot(_e834.xyz, _e836));
                        let _e839 = along_4;
                        if (abs(_e839) < 0.00001f) {
                            let _e842 = plane;
                            if (_e842 > 0f) {
                                continue;
                            }
                        } else {
                            let _e844 = along_4;
                            if (_e844 > 0f) {
                                let _e847 = span_3[0u];
                                let _e848 = plane;
                                let _e849 = along_4;
                                span_3[0u] = max(_e847, (_e848 / _e849));
                            } else {
                                let _e854 = span_3[1u];
                                let _e855 = plane;
                                let _e856 = along_4;
                                span_3[1u] = min(_e854, (_e855 / _e856));
                            }
                        }
                        let _e861 = span_3[1u];
                        let _e863 = span_3[0u];
                        if (_e861 <= _e863) {
                            continue;
                        }
                        let _e865 = moreAt;
                        param_202 = (_e865 + 1i);
                        let _e867 = lightTexel_u0028_i1_u003b((&param_202));
                        side_6 = _e867.xyz;
                        let _e869 = moreAt;
                        param_203 = (_e869 + 2i);
                        let _e871 = lightTexel_u0028_i1_u003b((&param_203));
                        rise_3 = _e871.xyz;
                        let _e873 = from_5;
                        param_204 = _e873;
                        let _e874 = (*ray_15);
                        param_205 = _e874;
                        let _e875 = side_6;
                        param_206 = _e875;
                        let _e876 = rise_3;
                        param_207 = _e876;
                        let _e877 = areaNearest_u0028_vf3_u003b_vf3_u003b_vf3_u003b_vf3_u003b((&param_204), (&param_205), (&param_206), (&param_207));
                        nearest = _e877;
                        let _e879 = nearest[0u];
                        let _e880 = middle_1;
                        shift = (_e879 - _e880);
                        let _e883 = nearest[0u];
                        middle_1 = _e883;
                        let _e885 = nearest[1u];
                        let _e886 = side_6;
                        let _e888 = rise_3;
                        h_3 = max(max(_e885, min(length(_e886), length(_e888))), 0.1f);
                    }
                    let _e894 = span_3[0u];
                    let _e895 = middle_1;
                    let _e897 = h_3;
                    a_13 = atan(((_e894 - _e895) / _e897));
                    let _e901 = span_3[1u];
                    let _e902 = middle_1;
                    let _e904 = h_3;
                    b_8 = atan(((_e901 - _e902) / _e904));
                    let _e907 = a_13;
                    let _e908 = b_8;
                    center_1 = tan((0.5f * (_e907 + _e908)));
                    let _e912 = b_8;
                    let _e913 = a_13;
                    sides = tan((vec2<f32>(0.5384693f, 0.9061798f) * (0.5f * (_e912 - _e913))));
                    total = 0f;
                    whole = 0f;
                    lit_3 = 0f;
                    colored = vec3<f32>(0f, 0f, 0f);
                    let _e921 = unnamed_1.fogData[54i][2u];
                    smoothTaps = select(5i, 14i, (_e921 > 0f));
                    nearest_1 = 0f;
                    reaches = 0f;
                    let _e924 = smoothTaps;
                    if (_e924 > 5i) {
                        let _e927 = span_3[0u];
                        let _e928 = middle_1;
                        let _e930 = h_3;
                        nearest_1 = asinh(((_e927 - _e928) / _e930));
                        let _e934 = span_3[1u];
                        let _e935 = middle_1;
                        let _e937 = h_3;
                        let _e940 = nearest_1;
                        reaches = (asinh(((_e934 - _e935) / _e937)) - _e940);
                    }
                    let _e943 = settings_1[1u];
                    let _e945 = patterned_1;
                    shadowed = ((_e943 > 0.5f) || _e945);
                    let _e947 = shadowed;
                    let _e948 = smoothTaps;
                    both = (_e947 && (_e948 > 5i));
                    let _e951 = shadowed;
                    let _e952 = both;
                    if (_e951 && !(_e952)) {
                        let _e955 = smoothTaps;
                        let _e956 = taps;
                        local_41 = (_e955 + _e956);
                    } else {
                        let _e958 = smoothTaps;
                        local_41 = _e958;
                    }
                    let _e959 = local_41;
                    last_1 = _e959;
                    n_4 = 0i;
                    loop {
                        let _e960 = n_4;
                        let _e961 = last_1;
                        if (_e960 < _e961) {
                            let _e963 = n_4;
                            if (_e963 == 2i) {
                                local_42 = 0f;
                            } else {
                                let _e965 = n_4;
                                if (_e965 == 0i) {
                                    let _e968 = sides[1u];
                                    local_43 = -(_e968);
                                } else {
                                    let _e970 = n_4;
                                    if (_e970 == 1i) {
                                        let _e973 = sides[0u];
                                        local_44 = -(_e973);
                                    } else {
                                        let _e975 = n_4;
                                        if (_e975 == 3i) {
                                            let _e978 = sides[0u];
                                            local_45 = _e978;
                                        } else {
                                            let _e980 = sides[1u];
                                            local_45 = _e980;
                                        }
                                        let _e981 = local_45;
                                        local_44 = _e981;
                                    }
                                    let _e982 = local_44;
                                    local_43 = _e982;
                                }
                                let _e983 = local_43;
                                local_42 = _e983;
                            }
                            let _e984 = local_42;
                            place_1 = _e984;
                            let _e985 = n_4;
                            let _e986 = smoothTaps;
                            if (_e985 >= _e986) {
                                let _e988 = b_8;
                                let _e989 = a_13;
                                let _e991 = n_4;
                                let _e992 = smoothTaps;
                                let _e995 = (*offset_2);
                                let _e997 = taps;
                                place_1 = tan(((_e988 - _e989) * (((f32((_e991 - _e992)) + _e995) / f32(_e997)) - 0.5f)));
                            }
                            let _e1003 = h_3;
                            let _e1004 = center_1;
                            let _e1005 = place_1;
                            let _e1008 = center_1;
                            let _e1009 = place_1;
                            x_4 = ((_e1003 * (_e1004 + _e1005)) / (1f - (_e1008 * _e1009)));
                            let _e1013 = smoothTaps;
                            let _e1015 = n_4;
                            let _e1016 = smoothTaps;
                            if ((_e1013 > 5i) && (_e1015 < _e1016)) {
                                let _e1019 = h_3;
                                let _e1020 = nearest_1;
                                let _e1021 = reaches;
                                let _e1022 = n_4;
                                let _e1024 = (*offset_2);
                                let _e1027 = smoothTaps;
                                x_4 = (_e1019 * sinh((_e1020 + ((_e1021 * (f32(_e1022) + _e1024)) / f32(_e1027)))));
                            }
                            let _e1033 = middle_1;
                            let _e1034 = x_4;
                            t_6 = (_e1033 + _e1034);
                            let _e1036 = x_4;
                            let _e1037 = shift;
                            y_5 = (_e1036 + _e1037);
                            let _e1039 = near2_;
                            let _e1040 = y_5;
                            let _e1041 = y_5;
                            d2_3 = max((_e1039 + (_e1040 * _e1041)), 0.00000001f);
                            let _e1045 = d2_3;
                            let _e1046 = r2_2;
                            ratio_2 = min((_e1045 / _e1046), 1f);
                            let _e1049 = y_5;
                            let _e1051 = d2_3;
                            cosine_1 = (-(_e1049) * inverseSqrt(_e1051));
                            glow_2 = vec4<f32>(0f, 0f, 0f, 0f);
                            let _e1054 = (*eye_6);
                            let _e1055 = (*ray_15);
                            let _e1056 = t_6;
                            p_19 = (_e1054 + (_e1055 * _e1056));
                            let _e1059 = ratio_2;
                            let _e1060 = ratio_2;
                            let _e1063 = ratio_2;
                            let _e1064 = ratio_2;
                            let _e1068 = h_3;
                            let _e1069 = h_3;
                            let _e1071 = x_4;
                            let _e1072 = x_4;
                            let _e1076 = h_3;
                            let _e1077 = d2_3;
                            light_2 = ((((1f - (_e1059 * _e1060)) * (1f - (_e1063 * _e1064))) * ((_e1068 * _e1069) + (_e1071 * _e1072))) / (_e1076 * max(_e1077, 0.01f)));
                            let _e1081 = own;
                            if (_e1081 != 0f) {
                                let _e1083 = d2_3;
                                let _e1085 = own;
                                let _e1087 = light_2;
                                light_2 = (_e1087 * pow(max(_e1083, 0.0001f), _e1085));
                            }
                            let _e1089 = area;
                            if _e1089 {
                                let _e1090 = p_19;
                                let _e1091 = source_1;
                                param_208 = (_e1090 - _e1091.xyz);
                                let _e1094 = cone_1;
                                param_209 = _e1094.xyz;
                                let _e1096 = side_6;
                                param_210 = _e1096;
                                let _e1097 = rise_3;
                                param_211 = _e1097;
                                let _e1099 = more_2[2u];
                                param_212 = _e1099;
                                let _e1100 = areaGlow_u0028_vf3_u003b_vf3_u003b_vf3_u003b_vf3_u003b_f1_u003b((&param_208), (&param_209), (&param_210), (&param_211), (&param_212));
                                glow_2 = _e1100;
                                let _e1101 = d2_3;
                                let _e1104 = glow_2[3u];
                                let _e1106 = light_2;
                                light_2 = (_e1106 * (max(_e1101, 0.01f) * _e1104));
                            } else {
                                let _e1108 = spot;
                                if _e1108 {
                                    let _e1109 = cone_1;
                                    let _e1111 = p_19;
                                    let _e1112 = source_1;
                                    let _e1116 = d2_3;
                                    angle_3 = (dot(_e1109.xyz, (_e1111 - _e1112.xyz)) * inverseSqrt(_e1116));
                                    let _e1120 = settings_1[0u];
                                    let _e1122 = cone_1[3u];
                                    if (_e1120 > _e1122) {
                                        let _e1125 = cone_1[3u];
                                        let _e1127 = settings_1[0u];
                                        let _e1128 = angle_3;
                                        local_46 = smoothstep(_e1125, _e1127, _e1128);
                                    } else {
                                        let _e1131 = cone_1[3u];
                                        let _e1132 = angle_3;
                                        local_46 = step(_e1131, _e1132);
                                    }
                                    let _e1134 = local_46;
                                    let _e1135 = light_2;
                                    light_2 = (_e1135 * _e1134);
                                }
                            }
                            let _e1137 = light_2;
                            if (_e1137 <= 0f) {
                                continue;
                            }
                            let _e1140 = p_19[1u];
                            let _e1144 = unnamed_1.fogData[3i][0u];
                            high_3 = (_e1140 - _e1144);
                            let _e1146 = k_4;
                            let _e1148 = high_3;
                            thin = exp((-(_e1146) * max(_e1148, 0f)));
                            let _e1155 = unnamed_1.fogData[2i][3u];
                            let _e1156 = thin;
                            fog = (_e1155 * _e1156);
                            let _e1158 = high_3;
                            let _e1159 = low_2;
                            let _e1162 = k_4;
                            if ((abs((_e1158 - _e1159)) * _e1162) < 0.01f) {
                                let _e1165 = (*eye_6);
                                param_213 = _e1165;
                                let _e1166 = (*ray_15);
                                param_214 = _e1166;
                                let _e1167 = t_6;
                                param_215 = _e1167;
                                let _e1168 = fogDepth_u0028_vf3_u003b_vf3_u003b_f1_u003b((&param_213), (&param_214), (&param_215));
                                local_47 = _e1168;
                            } else {
                                let _e1172 = unnamed_1.fogData[2i][3u];
                                let _e1173 = high_3;
                                if (_e1173 > 0f) {
                                    let _e1175 = thin;
                                    let _e1177 = k_4;
                                    local_48 = ((1f - _e1175) / _e1177);
                                } else {
                                    let _e1179 = high_3;
                                    local_48 = _e1179;
                                }
                                let _e1180 = local_48;
                                let _e1181 = below_1;
                                let _e1185 = (*ray_15)[1u];
                                local_47 = ((_e1172 * (_e1180 - _e1181)) / _e1185);
                            }
                            let _e1187 = local_47;
                            depth_3 = _e1187;
                            let _e1188 = t_6;
                            let _e1190 = (*cover_3)[0u];
                            let _e1191 = (_e1188 < _e1190);
                            phi_6014_ = _e1191;
                            if !(_e1191) {
                                let _e1193 = t_6;
                                let _e1195 = (*cover_3)[1u];
                                phi_6014_ = (_e1193 > _e1195);
                            }
                            let _e1198 = phi_6014_;
                            open = _e1198;
                            let _e1199 = (*rainHaze);
                            if (_e1199 > 0f) {
                                let _e1201 = open;
                                if _e1201 {
                                    let _e1202 = (*rainHaze);
                                    local_49 = _e1202;
                                } else {
                                    let _e1203 = (*rainHaze);
                                    let _e1204 = p_19;
                                    param_216 = _e1204;
                                    param_217 = 0i;
                                    let _e1205 = airCover_u0028_vf3_u003b_i1_u003b((&param_216), (&param_217));
                                    local_49 = (_e1203 * (1f - _e1205));
                                }
                                let _e1208 = local_49;
                                let _e1209 = fog;
                                fog = (_e1209 + _e1208);
                            }
                            let _e1211 = (*snowHaze);
                            if (_e1211 > 0f) {
                                let _e1213 = open;
                                if _e1213 {
                                    let _e1214 = (*snowHaze);
                                    local_50 = _e1214;
                                } else {
                                    let _e1215 = (*snowHaze);
                                    let _e1216 = p_19;
                                    param_218 = _e1216;
                                    param_219 = 1i;
                                    let _e1217 = airCover_u0028_vf3_u003b_i1_u003b((&param_218), (&param_219));
                                    local_50 = (_e1215 * (1f - _e1217));
                                }
                                let _e1220 = local_50;
                                let _e1221 = fog;
                                fog = (_e1221 + _e1220);
                            }
                            let _e1223 = p_19;
                            param_220 = _e1223;
                            let _e1224 = mistDensity_u0028_vf3_u003b((&param_220));
                            let _e1225 = fog;
                            fog = (_e1225 + _e1224);
                            let _e1227 = t_6;
                            let _e1229 = (*limit_3);
                            eighth = clamp(((8f * _e1227) / _e1229), 0f, 7.999f);
                            let _e1232 = eighth;
                            part_2 = i32(_e1232);
                            let _e1234 = part_2;
                            if (_e1234 == 0i) {
                                local_51 = 0f;
                            } else {
                                let _e1236 = part_2;
                                if (_e1236 <= 4i) {
                                    let _e1238 = part_2;
                                    let _e1241 = (*early)[(_e1238 - 1i)];
                                    local_52 = _e1241;
                                } else {
                                    let _e1242 = part_2;
                                    let _e1245 = (*late)[(_e1242 - 5i)];
                                    local_52 = _e1245;
                                }
                                let _e1246 = local_52;
                                local_51 = _e1246;
                            }
                            let _e1247 = local_51;
                            before_1 = _e1247;
                            let _e1248 = part_2;
                            if (_e1248 < 4i) {
                                let _e1250 = part_2;
                                let _e1252 = (*early)[_e1250];
                                local_53 = _e1252;
                            } else {
                                let _e1253 = part_2;
                                let _e1256 = (*late)[(_e1253 - 4i)];
                                local_53 = _e1256;
                            }
                            let _e1257 = local_53;
                            after = _e1257;
                            let _e1258 = before_1;
                            let _e1259 = after;
                            let _e1260 = eighth;
                            thicker = mix(_e1258, _e1259, fract(_e1260));
                            let _e1263 = fog;
                            let _e1264 = depth_3;
                            let _e1266 = thicker;
                            let _e1270 = area;
                            if _e1270 {
                                let _e1271 = g_5;
                                param_221 = _e1271;
                                let _e1272 = (*ray_15);
                                param_222 = _e1272;
                                let _e1273 = glow_2;
                                param_223 = _e1273.xyz;
                                let _e1275 = areaPhase_u0028_f1_u003b_vf3_u003b_vf3_u003b((&param_221), (&param_222), (&param_223));
                                local_54 = _e1275;
                            } else {
                                let _e1276 = g_5;
                                param_224 = _e1276;
                                let _e1277 = cosine_1;
                                param_225 = _e1277;
                                let _e1278 = phase_u0028_f1_u003b_f1_u003b((&param_224), (&param_225));
                                local_54 = _e1278;
                            }
                            let _e1279 = local_54;
                            let _e1281 = light_2;
                            light_2 = (_e1281 * ((_e1263 * exp((-(_e1264) - _e1266))) * _e1279));
                            passed = vec3<f32>(1f, 1f, 1f);
                            let _e1283 = patterned_1;
                            if _e1283 {
                                let _e1284 = smoothTaps;
                                if (_e1284 > 5i) {
                                    let _e1286 = reaches;
                                    let _e1287 = smoothTaps;
                                    let _e1290 = h_3;
                                    let _e1291 = h_3;
                                    let _e1293 = x_4;
                                    let _e1294 = x_4;
                                    local_55 = ((_e1286 / f32(_e1287)) * sqrt(((_e1290 * _e1291) + (_e1293 * _e1294))));
                                } else {
                                    let _e1299 = b_8;
                                    let _e1300 = a_13;
                                    let _e1302 = taps;
                                    let _e1305 = h_3;
                                    let _e1306 = h_3;
                                    let _e1308 = x_4;
                                    let _e1309 = x_4;
                                    let _e1313 = h_3;
                                    local_55 = ((((_e1299 - _e1300) / f32(_e1302)) * ((_e1305 * _e1306) + (_e1308 * _e1309))) / _e1313);
                                }
                                let _e1315 = local_55;
                                apart_1 = _e1315;
                                let _e1316 = smoothTaps;
                                let _e1318 = n_4;
                                let _e1319 = smoothTaps;
                                if ((_e1316 > 5i) || (_e1318 >= _e1319)) {
                                    let _e1322 = p_19;
                                    let _e1323 = source_1;
                                    let _e1326 = (*ray_15);
                                    let _e1327 = apart_1;
                                    let _e1330 = moreAt;
                                    param_226 = _e1330;
                                    let _e1331 = cone_1;
                                    param_227 = _e1331.xyz;
                                    param_228 = (_e1322 - _e1323.xyz);
                                    param_229 = (_e1326 * (0.5f * _e1327));
                                    param_230 = vec3<f32>(0f, 0f, 0f);
                                    let _e1333 = lampPattern_u0028_i1_u003b_vf3_u003b_vf3_u003b_vf3_u003b_vf3_u003b((&param_226), (&param_227), (&param_228), (&param_229), (&param_230));
                                    passed = _e1333;
                                }
                            }
                            let _e1334 = smoothTaps;
                            if (_e1334 > 5i) {
                                let _e1336 = both;
                                let _e1337 = light_2;
                                if (_e1336 && (_e1337 > 0f)) {
                                    let _e1340 = i_7;
                                    param_231 = _e1340;
                                    let _e1342 = settings_1[1u];
                                    param_232 = _e1342;
                                    let _e1344 = intensity_1[3u];
                                    param_233 = _e1344;
                                    let _e1345 = source_1;
                                    param_234 = _e1345.xyz;
                                    let _e1347 = p_19;
                                    param_235 = _e1347;
                                    let _e1348 = lampVisibility_u0028_i1_u003b_f1_u003b_f1_u003b_vf3_u003b_vf3_u003b((&param_231), (&param_232), (&param_233), (&param_234), (&param_235));
                                    let _e1349 = light_2;
                                    light_2 = (_e1349 * _e1348);
                                }
                                let _e1351 = h_3;
                                let _e1353 = h_3;
                                let _e1354 = h_3;
                                let _e1356 = x_4;
                                let _e1357 = x_4;
                                let _e1362 = reaches;
                                let _e1364 = smoothTaps;
                                let _e1366 = b_8;
                                let _e1367 = a_13;
                                let _e1371 = light_2;
                                light_2 = (_e1371 * ((((2f * _e1351) * inverseSqrt(((_e1353 * _e1354) + (_e1356 * _e1357)))) * _e1362) / (f32(_e1364) * (_e1366 - _e1367))));
                                let _e1373 = light_2;
                                let _e1374 = total;
                                total = (_e1374 + _e1373);
                                let _e1376 = light_2;
                                let _e1377 = passed;
                                let _e1379 = colored;
                                colored = (_e1379 + (_e1377 * _e1376));
                            } else {
                                let _e1381 = n_4;
                                let _e1382 = smoothTaps;
                                if (_e1381 < _e1382) {
                                    let _e1384 = n_4;
                                    if (_e1384 == 2i) {
                                        local_56 = 0.5688889f;
                                    } else {
                                        let _e1386 = n_4;
                                        let _e1388 = n_4;
                                        local_56 = select(0.2369269f, 0.4786287f, ((_e1386 == 1i) || (_e1388 == 3i)));
                                    }
                                    let _e1392 = local_56;
                                    let _e1393 = light_2;
                                    let _e1395 = total;
                                    total = (_e1395 + (_e1392 * _e1393));
                                } else {
                                    let _e1397 = light_2;
                                    let _e1398 = whole;
                                    whole = (_e1398 + _e1397);
                                    let _e1400 = i_7;
                                    param_236 = _e1400;
                                    let _e1402 = settings_1[1u];
                                    param_237 = _e1402;
                                    let _e1404 = intensity_1[3u];
                                    param_238 = _e1404;
                                    let _e1405 = source_1;
                                    param_239 = _e1405.xyz;
                                    let _e1407 = p_19;
                                    param_240 = _e1407;
                                    let _e1408 = lampVisibility_u0028_i1_u003b_f1_u003b_f1_u003b_vf3_u003b_vf3_u003b((&param_236), (&param_237), (&param_238), (&param_239), (&param_240));
                                    let _e1409 = light_2;
                                    light_2 = (_e1409 * _e1408);
                                    let _e1411 = light_2;
                                    let _e1412 = lit_3;
                                    lit_3 = (_e1412 + _e1411);
                                    let _e1414 = light_2;
                                    let _e1415 = passed;
                                    let _e1417 = colored;
                                    colored = (_e1417 + (_e1415 * _e1414));
                                }
                            }
                            continue;
                        } else {
                            break;
                        }
                        continuing {
                            let _e1419 = n_4;
                            n_4 = (_e1419 + 1i);
                        }
                    }
                    let _e1421 = patterned_1;
                    if _e1421 {
                        let _e1422 = colored;
                        let _e1423 = smoothTaps;
                        let _e1425 = total;
                        let _e1426 = lit_3;
                        let _e1431 = intensity_1;
                        let _e1433 = (_e1431.xyz * (_e1422 / vec3(max(select(_e1426, _e1425, (_e1423 > 5i)), 0.00000000000000000001f))));
                        intensity_1[0u] = _e1433.x;
                        intensity_1[1u] = _e1433.y;
                        intensity_1[2u] = _e1433.z;
                    }
                    let _e1440 = whole;
                    if (_e1440 > 0f) {
                        let _e1442 = lit_3;
                        let _e1443 = whole;
                        let _e1445 = total;
                        total = (_e1445 * (_e1442 / _e1443));
                    }
                    let _e1447 = intensity_1;
                    let _e1450 = settings_1[2u];
                    let _e1452 = total;
                    let _e1455 = b_8;
                    let _e1456 = a_13;
                    let _e1459 = sum_2;
                    sum_2 = (_e1459 + ((((_e1447.xyz * _e1450) * _e1452) * 0.5f) * (_e1455 - _e1456)));
                    continue;
                } else {
                    break;
                }
                continuing {
                    let _e1461 = m;
                    m = (_e1461 + 1i);
                }
            }
            continue;
        } else {
            break;
        }
        continuing {
            let _e1463 = slice_1;
            slice_1 = (_e1463 + 1i);
        }
    }
    let _e1468 = unnamed_1.fogData[4i][1u];
    let _e1471 = unnamed_1.fogData[2i];
    let _e1474 = sum_2;
    return ((_e1471.xyz * _e1468) * _e1474);
}

fn coverSpan_u0028_vf3_u003b_vf3_u003b_f1_u003b(eye_7: ptr<function, vec3<f32>>, ray_16: ptr<function, vec3<f32>>, limit_4: ptr<function, f32>) -> vec2<f32> {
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
    var local_57: vec2<f32>;
    var k_5: i32;
    var local_58: vec2<f32>;

    let _e327 = unnamed.rainMap[2i][2u];
    let _e331 = unnamed.rainMap[2i][3u];
    if ((_e327 + _e331) > 0.5f) {
        let _e334 = (*limit_4);
        return vec2<f32>(0f, _e334);
    }
    let _e339 = unnamed.weatherData[1i][3u];
    count_5 = i32(_e339);
    let _e343 = unnamed.weatherData[2i];
    let _e348 = unnamed.weatherData[3i][3u];
    slant_1 = (_e343.xy / vec2(max(_e348, 0.001f)));
    let _e352 = (*limit_4);
    span_4 = vec2<f32>(_e352, 0f);
    i_8 = 0i;
    loop {
        let _e354 = i_8;
        if (_e354 < 8i) {
            let _e356 = i_8;
            let _e357 = count_5;
            if (_e356 >= _e357) {
                break;
            }
            let _e359 = i_8;
            let _e364 = unnamed.weatherData[(4i + (2i * _e359))];
            lo_2 = _e364.xyz;
            let _e366 = i_8;
            let _e371 = unnamed.weatherData[(5i + (2i * _e366))];
            hi_2 = _e371.xyz;
            let _e374 = lo_2[1u];
            let _e376 = (*eye_7)[1u];
            h_4 = (_e374 - _e376);
            let _e378 = h_4;
            edge_3 = (0.081f + (0.03f * _e378));
            let _e382 = (*ray_16)[1u];
            wider = (-0.03f * _e382);
            let _e384 = (*eye_7);
            let _e386 = slant_1;
            let _e387 = h_4;
            q_10 = (_e384.xz - (_e386 * _e387));
            let _e390 = (*ray_16);
            let _e392 = slant_1;
            let _e394 = (*ray_16)[1u];
            turn_2 = (_e390.xz + (_e392 * _e394));
            let _e397 = q_10;
            let _e398 = lo_2;
            let _e400 = (_e397 - _e398.xz);
            let _e401 = hi_2;
            let _e403 = q_10;
            let _e404 = (_e401.xz - _e403);
            let _e410 = edge_3;
            at_11 = (vec4<f32>(_e400.x, _e400.y, _e404.x, _e404.y) + vec4(_e410));
            let _e413 = turn_2;
            let _e414 = turn_2;
            let _e415 = -(_e414);
            let _e421 = wider;
            by = (vec4<f32>(_e413.x, _e413.y, _e415.x, _e415.y) + vec4(_e421));
            let _e424 = (*limit_4);
            part_3 = vec2<f32>(0f, _e424);
            let _e427 = (*ray_16)[1u];
            if (abs(_e427) > 0.000001f) {
                let _e431 = (*ray_16)[1u];
                if (_e431 > 0f) {
                    let _e433 = (*limit_4);
                    let _e434 = h_4;
                    let _e436 = (*ray_16)[1u];
                    local_57 = vec2<f32>(0f, min(_e433, (_e434 / _e436)));
                } else {
                    let _e440 = h_4;
                    let _e442 = (*ray_16)[1u];
                    let _e445 = (*limit_4);
                    local_57 = vec2<f32>(max(0f, (_e440 / _e442)), _e445);
                }
                let _e447 = local_57;
                part_3 = _e447;
            } else {
                let _e448 = h_4;
                if (_e448 < 0f) {
                    continue;
                }
            }
            k_5 = 0i;
            loop {
                let _e450 = k_5;
                if (_e450 < 4i) {
                    let _e452 = k_5;
                    let _e454 = by[_e452];
                    if (abs(_e454) > 0.000001f) {
                        let _e457 = k_5;
                        let _e459 = by[_e457];
                        if (_e459 > 0f) {
                            let _e462 = part_3[0u];
                            let _e463 = k_5;
                            let _e465 = at_11[_e463];
                            let _e467 = k_5;
                            let _e469 = by[_e467];
                            let _e473 = part_3[1u];
                            local_58 = vec2<f32>(max(_e462, (-(_e465) / _e469)), _e473);
                        } else {
                            let _e476 = part_3[0u];
                            let _e478 = part_3[1u];
                            let _e479 = k_5;
                            let _e481 = at_11[_e479];
                            let _e483 = k_5;
                            let _e485 = by[_e483];
                            local_58 = vec2<f32>(_e476, min(_e478, (-(_e481) / _e485)));
                        }
                        let _e489 = local_58;
                        part_3 = _e489;
                    } else {
                        let _e490 = k_5;
                        let _e492 = at_11[_e490];
                        if (_e492 < 0f) {
                            part_3[1u] = 0f;
                        }
                    }
                    continue;
                } else {
                    break;
                }
                continuing {
                    let _e495 = k_5;
                    k_5 = (_e495 + 1i);
                }
            }
            let _e498 = part_3[1u];
            let _e500 = part_3[0u];
            if (_e498 > _e500) {
                let _e503 = span_4[0u];
                let _e505 = part_3[0u];
                let _e508 = span_4[1u];
                let _e510 = part_3[1u];
                span_4 = vec2<f32>(min(_e503, _e505), max(_e508, _e510));
            }
            continue;
        } else {
            break;
        }
        continuing {
            let _e513 = i_8;
            i_8 = (_e513 + 1i);
        }
    }
    let _e515 = span_4;
    return _e515;
}

fn march_u0028_vf3_u003b_vf3_u003b_vf3_u003b_f1_u003b_i1_u003b_f1_u003b_vi2_u003b_vf3_u003b_f1_u003b(eye_8: ptr<function, vec3<f32>>, ray_17: ptr<function, vec3<f32>>, l_4: ptr<function, vec3<f32>>, limit_5: ptr<function, f32>, steps_1: ptr<function, i32>, offset_3: ptr<function, f32>, tile_4: ptr<function, vec2<i32>>, scattered_1: ptr<function, vec3<f32>>, transmittance: ptr<function, f32>) {
    var time_3: f32;
    var g_6: f32;
    var volumes_1: i32;
    var clouds_2: bool;
    var sunPhase: f32;
    var local_59: f32;
    var param_241: f32;
    var param_242: f32;
    var sunlit: bool;
    var rainHaze_1: f32;
    var snowHaze_1: f32;
    var lamps: bool;
    var halos: bool;
    var cover_4: vec2<f32>;
    var local_60: vec2<f32>;
    var param_243: vec3<f32>;
    var param_244: vec3<f32>;
    var param_245: f32;
    var haze: f32;
    var param_246: vec3<f32>;
    var param_247: vec3<f32>;
    var param_248: f32;
    var param_249: vec3<f32>;
    var param_250: vec3<f32>;
    var param_251: f32;
    var param_252: f32;
    var param_253: vec2<i32>;
    var param_254: f32;
    var param_255: f32;
    var param_256: vec2<f32>;
    var param_257: vec4<f32>;
    var param_258: vec4<f32>;
    var span_5: vec2<f32>;
    var param_259: vec3<f32>;
    var param_260: vec3<f32>;
    var param_261: f32;
    var param_262: i32;
    var even_1: f32;
    var crossed: f32;
    var extra: f32;
    var sparse: f32;
    var dense: f32;
    var local_61: f32;
    var enter_1: f32;
    var local_62: f32;
    var leave: f32;
    var early_1: vec4<f32>;
    var late_1: vec4<f32>;
    var thicker_1: f32;
    var k_6: i32;
    var share_3: f32;
    var t_7: f32;
    var dt_1: f32;
    var within: bool;
    var local_63: f32;
    var p_20: vec3<f32>;
    var fog_1: f32;
    var base: f32;
    var open_1: bool;
    var local_64: f32;
    var param_263: vec3<f32>;
    var param_264: i32;
    var local_65: f32;
    var param_265: vec3<f32>;
    var param_266: i32;
    var param_267: vec3<f32>;
    var extinction: f32;
    var smoke: vec3<f32>;
    var v_5: i32;
    var density_4: f32;
    var param_268: i32;
    var param_269: vec3<f32>;
    var param_270: f32;
    var material: vec4<f32>;
    var sun_2: f32;
    var local_66: f32;
    var param_271: vec3<f32>;
    var param_272: vec3<f32>;
    var param_273: vec3<f32>;
    var param_274: vec3<f32>;
    var param_275: vec4<f32>;
    var param_276: vec4<f32>;
    var light_3: vec3<f32>;
    var source_2: vec3<f32>;
    var param_277: vec3<f32>;
    var param_278: f32;
    var param_279: vec2<i32>;
    var param_280: vec3<f32>;
    var param_281: f32;
    var fade: f32;
    var passed_1: vec4<f32>;
    var param_282: vec3<f32>;
    var param_283: vec3<f32>;
    var param_284: f32;
    var param_285: f32;
    var param_286: vec2<i32>;
    var param_287: f32;
    var param_288: f32;
    var param_289: vec2<f32>;
    var param_290: vec4<f32>;
    var param_291: vec4<f32>;
    var phi_6399_: bool;
    var phi_6431_: bool;
    var phi_6449_: bool;
    var phi_6464_: bool;
    var phi_6494_: bool;
    var phi_6502_: bool;
    var phi_6758_: bool;
    var phi_6923_: bool;

    let _e417 = unnamed_1.fogData[0i][3u];
    time_3 = _e417;
    let _e421 = unnamed_1.fogData[3i][2u];
    g_6 = _e421;
    let _e425 = unnamed_1.fogData[5i][3u];
    volumes_1 = i32(_e425);
    let _e430 = unnamed_1.fogData[6i][1u];
    let _e431 = (_e430 > 0f);
    phi_6399_ = _e431;
    if _e431 {
        let _e435 = unnamed_1.fogData[7i][3u];
        phi_6399_ = (_e435 > 0f);
    }
    let _e438 = phi_6399_;
    clouds_2 = _e438;
    let _e439 = (*l_4);
    let _e440 = (*l_4);
    if (dot(_e439, _e440) > 0f) {
        let _e446 = unnamed_1.fogData[4i][0u];
        local_59 = _e446;
    } else {
        local_59 = 0f;
    }
    let _e447 = local_59;
    let _e449 = (*ray_17);
    let _e450 = (*l_4);
    let _e452 = g_6;
    param_241 = _e452;
    param_242 = dot(_e449, _e450);
    let _e453 = phase_u0028_f1_u003b_f1_u003b((&param_241), (&param_242));
    sunPhase = ((3.1415927f * _e447) * _e453);
    let _e455 = sunPhase;
    let _e456 = (_e455 > 0f);
    phi_6431_ = _e456;
    if _e456 {
        let _e459 = unnamed_1.fogData[48i];
        phi_6431_ = any((_e459.xyz > vec3<f32>(0f, 0f, 0f)));
    }
    let _e464 = phi_6431_;
    sunlit = _e464;
    let _e468 = unnamed.weatherData[0i][3u];
    rainHaze_1 = (0.012f * _e468);
    let _e473 = unnamed.weatherData[2i][2u];
    snowHaze_1 = (0.03f * _e473);
    let _e478 = unnamed_1.fogData[4i][1u];
    let _e479 = (_e478 > 0f);
    phi_6449_ = _e479;
    if _e479 {
        let _e483 = unnamed.localLights[0i][0u];
        phi_6449_ = (_e483 > 0.5f);
    }
    let _e486 = phi_6449_;
    lamps = _e486;
    let _e487 = lamps;
    phi_6464_ = _e487;
    if _e487 {
        let _e491 = unnamed_1.fogData[2i][3u];
        let _e492 = rainHaze_1;
        let _e494 = snowHaze_1;
        let _e499 = unnamed_1.fogData[54i][2u];
        phi_6464_ = ((((_e491 + _e492) + _e494) + _e499) > 0f);
    }
    let _e503 = phi_6464_;
    halos = _e503;
    let _e504 = rainHaze_1;
    let _e505 = snowHaze_1;
    if ((_e504 + _e505) > 0f) {
        let _e508 = (*eye_8);
        param_243 = _e508;
        let _e509 = (*ray_17);
        param_244 = _e509;
        let _e510 = (*limit_5);
        param_245 = _e510;
        let _e511 = coverSpan_u0028_vf3_u003b_vf3_u003b_f1_u003b((&param_243), (&param_244), (&param_245));
        local_60 = _e511;
    } else {
        let _e512 = (*limit_5);
        local_60 = vec2<f32>(_e512, 0f);
    }
    let _e514 = local_60;
    cover_4 = _e514;
    let _e515 = sunlit;
    let _e517 = volumes_1;
    let _e519 = (!(_e515) && (_e517 == 0i));
    phi_6494_ = _e519;
    if _e519 {
        let _e523 = unnamed_1.fogData[54i][2u];
        phi_6494_ = (_e523 <= 0f);
    }
    let _e526 = phi_6494_;
    phi_6502_ = _e526;
    if _e526 {
        let _e528 = cover_4[1u];
        let _e530 = cover_4[0u];
        phi_6502_ = (_e528 <= _e530);
    }
    let _e533 = phi_6502_;
    if _e533 {
        let _e534 = rainHaze_1;
        let _e535 = snowHaze_1;
        haze = (_e534 + _e535);
        let _e537 = (*eye_8);
        param_246 = _e537;
        let _e538 = (*ray_17);
        param_247 = _e538;
        let _e539 = (*limit_5);
        param_248 = _e539;
        let _e540 = fogDepth_u0028_vf3_u003b_vf3_u003b_f1_u003b((&param_246), (&param_247), (&param_248));
        let _e542 = haze;
        let _e543 = (*limit_5);
        (*transmittance) = exp((-(_e540) - (_e542 * _e543)));
        let _e549 = unnamed_1.fogData[2i];
        let _e553 = unnamed_1.fogData[5i];
        let _e556 = (*transmittance);
        (*scattered_1) = ((_e549.xyz * _e553.xyz) * (1f - _e556));
        let _e559 = halos;
        if _e559 {
            let _e560 = haze;
            let _e561 = (*limit_5);
            let _e564 = haze;
            let _e565 = (*limit_5);
            let _e568 = (*eye_8);
            param_249 = _e568;
            let _e569 = (*ray_17);
            param_250 = _e569;
            let _e570 = (*limit_5);
            param_251 = _e570;
            let _e571 = (*offset_3);
            param_252 = _e571;
            let _e572 = (*tile_4);
            param_253 = _e572;
            let _e573 = rainHaze_1;
            param_254 = _e573;
            let _e574 = snowHaze_1;
            param_255 = _e574;
            let _e575 = cover_4;
            param_256 = _e575;
            param_257 = (vec4<f32>(0.125f, 0.25f, 0.375f, 0.5f) * (_e560 * _e561));
            param_258 = (vec4<f32>(0.625f, 0.75f, 0.875f, 1f) * (_e564 * _e565));
            let _e576 = lampGlow_u0028_vf3_u003b_vf3_u003b_f1_u003b_f1_u003b_vi2_u003b_f1_u003b_f1_u003b_vf2_u003b_vf4_u003b_vf4_u003b((&param_249), (&param_250), (&param_251), (&param_252), (&param_253), (&param_254), (&param_255), (&param_256), (&param_257), (&param_258));
            let _e577 = (*scattered_1);
            (*scattered_1) = (_e577 + _e576);
        }
        return;
    }
    let _e579 = (*eye_8);
    param_259 = _e579;
    let _e580 = (*ray_17);
    param_260 = _e580;
    let _e581 = (*limit_5);
    param_261 = _e581;
    let _e582 = volumes_1;
    param_262 = _e582;
    let _e583 = boxSpan_u0028_vf3_u003b_vf3_u003b_f1_u003b_i1_u003b((&param_259), (&param_260), (&param_261), (&param_262));
    span_5 = _e583;
    let _e584 = (*limit_5);
    let _e585 = (*steps_1);
    even_1 = (_e584 / f32(_e585));
    let _e589 = span_5[1u];
    let _e591 = span_5[0u];
    crossed = max((_e589 - _e591), 0f);
    let _e594 = crossed;
    let _e595 = (*limit_5);
    let _e599 = crossed;
    let _e601 = crossed;
    let _e602 = even_1;
    extra = (((0.5f * (1f - (_e594 / _e595))) * _e599) / (_e601 + _e602));
    let _e605 = extra;
    let _e607 = (*limit_5);
    sparse = ((1f - _e605) / _e607);
    let _e609 = crossed;
    if (_e609 > 0f) {
        let _e611 = sparse;
        let _e612 = extra;
        let _e613 = crossed;
        local_61 = (_e611 + (_e612 / _e613));
    } else {
        let _e616 = sparse;
        local_61 = _e616;
    }
    let _e617 = local_61;
    dense = _e617;
    let _e618 = crossed;
    if (_e618 > 0f) {
        let _e621 = span_5[0u];
        let _e622 = sparse;
        local_62 = (_e621 * _e622);
    } else {
        local_62 = 2f;
    }
    let _e624 = local_62;
    enter_1 = _e624;
    let _e625 = enter_1;
    let _e626 = crossed;
    let _e627 = dense;
    leave = (_e625 + (_e626 * _e627));
    (*scattered_1) = vec3<f32>(0f, 0f, 0f);
    (*transmittance) = 1f;
    early_1 = vec4<f32>(0f, 0f, 0f, 0f);
    late_1 = vec4<f32>(0f, 0f, 0f, 0f);
    thicker_1 = 0f;
    k_6 = 0i;
    loop {
        let _e630 = k_6;
        if (_e630 < 256i) {
            let _e632 = k_6;
            let _e633 = (*steps_1);
            if (_e632 >= _e633) {
                break;
            }
            let _e635 = k_6;
            let _e637 = (*offset_3);
            let _e639 = (*steps_1);
            share_3 = ((f32(_e635) + _e637) / f32(_e639));
            let _e642 = share_3;
            let _e643 = sparse;
            t_7 = (_e642 / _e643);
            let _e645 = even_1;
            dt_1 = _e645;
            let _e646 = extra;
            if (_e646 > 0f) {
                let _e648 = share_3;
                let _e649 = enter_1;
                let _e651 = share_3;
                let _e652 = leave;
                within = ((_e648 >= _e649) && (_e651 < _e652));
                let _e655 = share_3;
                let _e656 = enter_1;
                if (_e655 >= _e656) {
                    let _e658 = within;
                    if _e658 {
                        let _e660 = span_5[0u];
                        let _e661 = share_3;
                        let _e662 = enter_1;
                        let _e664 = dense;
                        local_63 = (_e660 + ((_e661 - _e662) / _e664));
                    } else {
                        let _e668 = span_5[1u];
                        let _e669 = share_3;
                        let _e670 = leave;
                        let _e672 = sparse;
                        local_63 = (_e668 + ((_e669 - _e670) / _e672));
                    }
                    let _e675 = local_63;
                    t_7 = _e675;
                }
                let _e676 = (*steps_1);
                let _e678 = within;
                let _e679 = dense;
                let _e680 = sparse;
                dt_1 = (1f / (f32(_e676) * select(_e680, _e679, _e678)));
            }
            let _e684 = dt_1;
            airStep = _e684;
            let _e685 = (*eye_8);
            let _e686 = (*ray_17);
            let _e687 = t_7;
            p_20 = (_e685 + (_e686 * _e687));
            let _e693 = unnamed_1.fogData[2i][3u];
            let _e697 = unnamed_1.fogData[3i][1u];
            let _e700 = p_20[1u];
            let _e704 = unnamed_1.fogData[3i][0u];
            fog_1 = (_e693 * exp((-(_e697) * max((_e700 - _e704), 0f))));
            let _e710 = fog_1;
            base = _e710;
            let _e711 = t_7;
            let _e713 = cover_4[0u];
            let _e714 = (_e711 < _e713);
            phi_6758_ = _e714;
            if !(_e714) {
                let _e716 = t_7;
                let _e718 = cover_4[1u];
                phi_6758_ = (_e716 > _e718);
            }
            let _e721 = phi_6758_;
            open_1 = _e721;
            let _e722 = rainHaze_1;
            if (_e722 > 0f) {
                let _e724 = open_1;
                if _e724 {
                    let _e725 = rainHaze_1;
                    local_64 = _e725;
                } else {
                    let _e726 = rainHaze_1;
                    let _e727 = p_20;
                    param_263 = _e727;
                    param_264 = 0i;
                    let _e728 = airCover_u0028_vf3_u003b_i1_u003b((&param_263), (&param_264));
                    local_64 = (_e726 * (1f - _e728));
                }
                let _e731 = local_64;
                let _e732 = fog_1;
                fog_1 = (_e732 + _e731);
            }
            let _e734 = snowHaze_1;
            if (_e734 > 0f) {
                let _e736 = open_1;
                if _e736 {
                    let _e737 = snowHaze_1;
                    local_65 = _e737;
                } else {
                    let _e738 = snowHaze_1;
                    let _e739 = p_20;
                    param_265 = _e739;
                    param_266 = 1i;
                    let _e740 = airCover_u0028_vf3_u003b_i1_u003b((&param_265), (&param_266));
                    local_65 = (_e738 * (1f - _e740));
                }
                let _e743 = local_65;
                let _e744 = fog_1;
                fog_1 = (_e744 + _e743);
            }
            let _e746 = p_20;
            param_267 = _e746;
            let _e747 = mistDensity_u0028_vf3_u003b((&param_267));
            let _e748 = fog_1;
            fog_1 = (_e748 + _e747);
            let _e750 = fog_1;
            extinction = _e750;
            smoke = vec3<f32>(0f, 0f, 0f);
            v_5 = 0i;
            loop {
                let _e751 = v_5;
                if (_e751 < 8i) {
                    let _e753 = v_5;
                    let _e754 = volumes_1;
                    if (_e753 >= _e754) {
                        break;
                    }
                    let _e756 = v_5;
                    param_268 = _e756;
                    let _e757 = p_20;
                    param_269 = _e757;
                    let _e758 = time_3;
                    param_270 = _e758;
                    let _e759 = volumeDensity_u0028_i1_u003b_vf3_u003b_f1_u003b((&param_268), (&param_269), (&param_270));
                    density_4 = _e759;
                    let _e760 = density_4;
                    if (_e760 <= 0f) {
                        continue;
                    }
                    let _e762 = v_5;
                    let _e768 = unnamed_1.fogData[((8i + (5i * _e762)) + 1i)];
                    material = _e768;
                    let _e769 = density_4;
                    let _e770 = extinction;
                    extinction = (_e770 + _e769);
                    let _e772 = material;
                    let _e774 = density_4;
                    let _e776 = smoke;
                    smoke = (_e776 + (_e772.xyz * _e774));
                    continue;
                } else {
                    break;
                }
                continuing {
                    let _e778 = v_5;
                    v_5 = (_e778 + 1i);
                }
            }
            let _e780 = extinction;
            if (_e780 <= 0.0000001f) {
                continue;
            }
            let _e782 = sunlit;
            if _e782 {
                let _e783 = p_20;
                param_271 = _e783;
                let _e784 = sunShadow_u0028_vf3_u003b((&param_271));
                local_66 = _e784;
            } else {
                local_66 = 0f;
            }
            let _e785 = local_66;
            sun_2 = _e785;
            let _e786 = sun_2;
            if (_e786 > 0f) {
                let _e788 = p_20;
                param_272 = _e788;
                let _e789 = smokeSun_u0028_vf3_u003b((&param_272));
                let _e790 = sun_2;
                sun_2 = (_e790 * _e789);
            }
            let _e792 = clouds_2;
            let _e793 = sun_2;
            if (_e792 && (_e793 > 0f)) {
                let _e796 = p_20;
                param_273 = _e796;
                let _e797 = (*l_4);
                param_274 = _e797;
                let _e799 = unnamed.cloudLayer;
                param_275 = _e799;
                let _e801 = unnamed.cloudMap;
                param_276 = _e801;
                let _e802 = cloudShadow_u0028_vf3_u003b_vf3_u003b_vf4_u003b_vf4_u003b((&param_273), (&param_274), (&param_275), (&param_276));
                let _e803 = sun_2;
                sun_2 = (_e803 * _e802);
            }
            let _e805 = sunPhase;
            let _e806 = sun_2;
            let _e810 = unnamed_1.fogData[48i];
            let _e815 = unnamed_1.fogData[5i];
            light_3 = ((_e810.xyz * (_e805 * _e806)) + _e815.xyz);
            let _e820 = unnamed_1.fogData[2i];
            let _e822 = fog_1;
            let _e824 = smoke;
            let _e826 = light_3;
            source_2 = (((_e820.xyz * _e822) + _e824) * _e826);
            let _e828 = lamps;
            phi_6923_ = _e828;
            if _e828 {
                let _e829 = smoke;
                phi_6923_ = any((_e829 > vec3<f32>(0f, 0f, 0f)));
            }
            let _e833 = phi_6923_;
            if _e833 {
                let _e834 = smoke;
                let _e838 = unnamed_1.fogData[4i][1u];
                let _e840 = p_20;
                param_277 = _e840;
                let _e841 = t_7;
                param_278 = _e841;
                let _e842 = (*tile_4);
                param_279 = _e842;
                let _e843 = (*ray_17);
                param_280 = _e843;
                let _e844 = g_6;
                param_281 = _e844;
                let _e845 = localScatter_u0028_vf3_u003b_f1_u003b_vi2_u003b_vf3_u003b_f1_u003b((&param_277), (&param_278), (&param_279), (&param_280), (&param_281));
                let _e847 = source_2;
                source_2 = (_e847 + ((_e834 * _e838) * _e845));
            }
            let _e849 = extinction;
            let _e851 = dt_1;
            fade = exp((-(_e849) * _e851));
            let _e854 = (*transmittance);
            let _e855 = source_2;
            let _e857 = fade;
            let _e860 = extinction;
            let _e863 = (*scattered_1);
            (*scattered_1) = (_e863 + (((_e855 * _e854) * (1f - _e857)) / vec3(_e860)));
            let _e865 = fade;
            let _e866 = (*transmittance);
            (*transmittance) = (_e866 * _e865);
            let _e868 = extinction;
            let _e869 = base;
            let _e871 = dt_1;
            let _e873 = thicker_1;
            thicker_1 = (_e873 + ((_e868 - _e869) * _e871));
            let _e875 = t_7;
            let _e876 = dt_1;
            passed_1 = vec4((_e875 + (0.5f * _e876)));
            let _e880 = early_1;
            let _e881 = thicker_1;
            let _e883 = (*limit_5);
            let _e885 = passed_1;
            early_1 = select(_e880, vec4(_e881), ((vec4<f32>(0.125f, 0.25f, 0.375f, 0.5f) * _e883) >= _e885));
            let _e888 = late_1;
            let _e889 = thicker_1;
            let _e891 = (*limit_5);
            let _e893 = passed_1;
            late_1 = select(_e888, vec4(_e889), ((vec4<f32>(0.625f, 0.75f, 0.875f, 2f) * _e891) >= _e893));
            continue;
        } else {
            break;
        }
        continuing {
            let _e896 = k_6;
            k_6 = (_e896 + 1i);
        }
    }
    let _e898 = halos;
    if _e898 {
        let _e899 = (*eye_8);
        param_282 = _e899;
        let _e900 = (*ray_17);
        param_283 = _e900;
        let _e901 = (*limit_5);
        param_284 = _e901;
        let _e902 = (*offset_3);
        param_285 = _e902;
        let _e903 = (*tile_4);
        param_286 = _e903;
        let _e904 = rainHaze_1;
        param_287 = _e904;
        let _e905 = snowHaze_1;
        param_288 = _e905;
        let _e906 = cover_4;
        param_289 = _e906;
        let _e907 = early_1;
        param_290 = _e907;
        let _e908 = late_1;
        param_291 = _e908;
        let _e909 = lampGlow_u0028_vf3_u003b_vf3_u003b_f1_u003b_f1_u003b_vi2_u003b_f1_u003b_f1_u003b_vf2_u003b_vf4_u003b_vf4_u003b((&param_282), (&param_283), (&param_284), (&param_285), (&param_286), (&param_287), (&param_288), (&param_289), (&param_290), (&param_291));
        let _e910 = (*scattered_1);
        (*scattered_1) = (_e910 + _e909);
    }
    return;
}

fn sameBoxes_u0028_vf3_u003b_vf3_u003b_f1_u003b_vf4_u003b(eye_9: ptr<function, vec3<f32>>, ray_18: ptr<function, vec3<f32>>, limit_6: ptr<function, f32>, other_1: ptr<function, vec4<f32>>) -> bool {
    var volumes_2: i32;
    var v_6: i32;
    var a_14: vec2<f32>;
    var param_292: i32;
    var param_293: vec3<f32>;
    var param_294: vec3<f32>;
    var param_295: f32;
    var b_9: vec2<f32>;
    var param_296: i32;
    var param_297: vec3<f32>;
    var param_298: vec3<f32>;
    var param_299: f32;
    var phi_7166_: bool;
    var phi_7183_: bool;

    let _e323 = unnamed_1.fogData[5i][3u];
    volumes_2 = i32(_e323);
    v_6 = 0i;
    loop {
        let _e325 = v_6;
        if (_e325 < 8i) {
            let _e327 = v_6;
            let _e328 = volumes_2;
            if (_e327 >= _e328) {
                break;
            }
            let _e330 = v_6;
            let _e337 = unnamed_1.fogData[((8i + (5i * _e330)) + 4i)][0u];
            if (_e337 <= 0f) {
                continue;
            }
            let _e339 = v_6;
            param_292 = _e339;
            let _e340 = (*eye_9);
            param_293 = _e340;
            let _e341 = (*ray_18);
            param_294 = _e341;
            let _e342 = (*limit_6);
            param_295 = _e342;
            let _e343 = boxPart_u0028_i1_u003b_vf3_u003b_vf3_u003b_f1_u003b((&param_292), (&param_293), (&param_294), (&param_295));
            a_14 = _e343;
            let _e344 = v_6;
            param_296 = _e344;
            let _e345 = (*eye_9);
            param_297 = _e345;
            let _e346 = (*other_1);
            param_298 = _e346.xyz;
            let _e349 = (*other_1)[3u];
            param_299 = _e349;
            let _e350 = boxPart_u0028_i1_u003b_vf3_u003b_vf3_u003b_f1_u003b((&param_296), (&param_297), (&param_298), (&param_299));
            b_9 = _e350;
            let _e352 = a_14[1u];
            let _e354 = a_14[0u];
            let _e355 = (_e352 <= _e354);
            phi_7166_ = _e355;
            if _e355 {
                let _e357 = b_9[1u];
                let _e359 = b_9[0u];
                phi_7166_ = (_e357 <= _e359);
            }
            let _e362 = phi_7166_;
            if _e362 {
                continue;
            }
            let _e364 = a_14[1u];
            let _e366 = a_14[0u];
            let _e367 = (_e364 <= _e366);
            phi_7183_ = _e367;
            if !(_e367) {
                let _e370 = b_9[1u];
                let _e372 = b_9[0u];
                phi_7183_ = (_e370 <= _e372);
            }
            let _e375 = phi_7183_;
            if _e375 {
                return false;
            }
            let _e377 = a_14[0u];
            let _e379 = b_9[0u];
            let _e383 = a_14[1u];
            let _e385 = b_9[1u];
            let _e389 = v_6;
            let _e396 = unnamed_1.fogData[((8i + (5i * _e389)) + 1i)][3u];
            if ((max(abs((_e377 - _e379)), abs((_e383 - _e385))) * _e396) > 0.05f) {
                return false;
            }
            continue;
        } else {
            break;
        }
        continuing {
            let _e399 = v_6;
            v_6 = (_e399 + 1i);
        }
    }
    return true;
}

fn densest_u0028_vf3_u003b_vf3_u003b_f1_u003b_f1_u003b(eye_10: ptr<function, vec3<f32>>, ray_19: ptr<function, vec3<f32>>, near_2: ptr<function, f32>, far_2: ptr<function, f32>) -> f32 {
    var low_3: f32;
    var sum_3: f32;
    var k_7: i32;
    var p_21: vec3<f32>;
    var here_2: vec2<f32>;
    var param_300: vec2<f32>;
    var volumes_3: i32;
    var v_7: i32;
    var part_4: vec2<f32>;
    var param_301: i32;
    var param_302: vec3<f32>;
    var param_303: vec3<f32>;
    var param_304: f32;
    var sphere_1: vec4<f32>;
    var local_67: vec3<f32>;
    var middle_2: f32;
    var r2_3: f32;
    var inside_5: f32;
    var reach_2: f32;
    var depth_4: f32;
    var phi_7302_: bool;
    var phi_7424_: bool;

    let _e329 = (*eye_10)[1u];
    let _e331 = (*ray_19)[1u];
    let _e332 = (*near_2);
    let _e336 = (*eye_10)[1u];
    let _e338 = (*ray_19)[1u];
    let _e339 = (*far_2);
    low_3 = min((_e329 + (_e331 * _e332)), (_e336 + (_e338 * _e339)));
    let _e346 = unnamed_1.fogData[2i][3u];
    let _e350 = unnamed_1.fogData[3i][1u];
    let _e352 = low_3;
    let _e356 = unnamed_1.fogData[3i][0u];
    let _e365 = unnamed.weatherData[0i][3u];
    let _e371 = unnamed.weatherData[2i][2u];
    sum_3 = (((_e346 * exp((-(_e350) * max((_e352 - _e356), 0f)))) + (0.012f * _e365)) + (0.03f * _e371));
    let _e377 = unnamed_1.fogData[54i][2u];
    if (_e377 > 0f) {
        k_7 = 0i;
        loop {
            let _e379 = k_7;
            if (_e379 < 3i) {
                let _e381 = (*eye_10);
                let _e382 = (*ray_19);
                let _e383 = (*near_2);
                let _e384 = (*far_2);
                let _e385 = k_7;
                p_21 = (_e381 + (_e382 * mix(_e383, _e384, (0.5f * f32(_e385)))));
                let _e391 = p_21;
                param_300 = _e391.xz;
                let _e393 = mistAt_u0028_vf2_u003b((&param_300));
                here_2 = _e393;
                let _e395 = here_2[1u];
                let _e396 = (_e395 > 0f);
                phi_7302_ = _e396;
                if _e396 {
                    let _e398 = p_21[1u];
                    let _e400 = here_2[0u];
                    let _e404 = unnamed_1.fogData[54i][0u];
                    let _e409 = unnamed_1.fogData[54i][3u];
                    let _e413 = unnamed_1.fogData[54i][1u];
                    phi_7302_ = (_e398 < ((_e400 + _e404) + (_e409 * _e413)));
                }
                let _e418 = phi_7302_;
                if _e418 {
                    let _e422 = unnamed_1.fogData[54i][2u];
                    let _e423 = sum_3;
                    sum_3 = (_e423 + _e422);
                    break;
                }
                continue;
            } else {
                break;
            }
            continuing {
                let _e425 = k_7;
                k_7 = (_e425 + 1i);
            }
        }
    }
    let _e430 = unnamed_1.fogData[5i][3u];
    volumes_3 = i32(_e430);
    v_7 = 0i;
    loop {
        let _e432 = v_7;
        if (_e432 < 8i) {
            let _e434 = v_7;
            let _e435 = volumes_3;
            if (_e434 >= _e435) {
                break;
            }
            let _e437 = v_7;
            let _e444 = unnamed_1.fogData[((8i + (5i * _e437)) + 4i)][0u];
            if (_e444 > 0f) {
                let _e446 = v_7;
                param_301 = _e446;
                let _e447 = (*eye_10);
                param_302 = _e447;
                let _e448 = (*ray_19);
                param_303 = _e448;
                let _e449 = (*far_2);
                param_304 = _e449;
                let _e450 = boxPart_u0028_i1_u003b_vf3_u003b_vf3_u003b_f1_u003b((&param_301), (&param_302), (&param_303), (&param_304));
                part_4 = _e450;
                let _e452 = part_4[1u];
                let _e454 = part_4[0u];
                let _e455 = (*near_2);
                if (_e452 > max(_e454, _e455)) {
                    let _e458 = v_7;
                    let _e465 = unnamed_1.fogData[((8i + (5i * _e458)) + 1i)][3u];
                    let _e467 = sum_3;
                    sum_3 = (_e467 + (1.7f * _e465));
                }
                continue;
            }
            let _e469 = v_7;
            let _e475 = unnamed_1.fogData[((8i + (5i * _e469)) + 0i)];
            sphere_1 = _e475;
            let _e476 = sphere_1;
            let _e478 = (*eye_10);
            local_67 = (_e476.xyz - _e478);
            let _e480 = local_67;
            let _e481 = (*ray_19);
            middle_2 = dot(_e480, _e481);
            let _e484 = sphere_1[3u];
            let _e486 = sphere_1[3u];
            r2_3 = (_e484 * _e486);
            let _e488 = r2_3;
            let _e489 = local_67;
            let _e490 = local_67;
            let _e492 = middle_2;
            let _e493 = middle_2;
            inside_5 = (_e488 - (dot(_e489, _e490) - (_e492 * _e493)));
            let _e497 = inside_5;
            if (_e497 <= 0f) {
                continue;
            }
            let _e499 = inside_5;
            reach_2 = sqrt(_e499);
            let _e501 = inside_5;
            let _e502 = r2_3;
            depth_4 = (_e501 / _e502);
            let _e504 = middle_2;
            let _e505 = reach_2;
            let _e507 = (*far_2);
            let _e508 = ((_e504 - _e505) < _e507);
            phi_7424_ = _e508;
            if _e508 {
                let _e509 = middle_2;
                let _e510 = reach_2;
                let _e512 = (*near_2);
                phi_7424_ = ((_e509 + _e510) > _e512);
            }
            let _e515 = phi_7424_;
            if _e515 {
                let _e516 = depth_4;
                let _e518 = depth_4;
                let _e520 = v_7;
                let _e527 = unnamed_1.fogData[((8i + (5i * _e520)) + 1i)][3u];
                let _e529 = sum_3;
                sum_3 = (_e529 + (((1.7f * _e516) * _e518) * _e527));
            }
            continue;
        } else {
            break;
        }
        continuing {
            let _e531 = v_7;
            v_7 = (_e531 + 1i);
        }
    }
    let _e533 = sum_3;
    return _e533;
}

fn ndcAt_u0028_vf2_u003b_vi2_u003b(position_1: ptr<function, vec2<f32>>, size_7: ptr<function, vec2<i32>>) -> vec2<f32> {
    var ndc: vec2<f32>;

    let _e307 = (*position_1);
    let _e308 = (*size_7);
    ndc = (((_e307 / vec2<f32>(_e308)) * 2f) - vec2(1f));
    let _e315 = ndc[1u];
    ndc[1u] = -(_e315);
    let _e318 = ndc;
    return _e318;
}

fn marchedRay_u0028_vi2_u003b_vi2_u003b(at_12: ptr<function, vec2<i32>>, size_8: ptr<function, vec2<i32>>) -> vec4<f32> {
    var texel_5: vec2<i32>;
    var hit: vec4<f32>;
    var param_305: vec2<f32>;
    var param_306: vec2<i32>;
    var path: vec3<f32>;
    var dist_1: f32;
    var local_68: vec4<f32>;

    let _e313 = (*at_12);
    texel_5 = (vec2(2i) * _e313);
    let _e318 = unnamed_1.fogMatrices[0i];
    let _e319 = texel_5;
    param_305 = (vec2<f32>(_e319) + vec2(1f));
    let _e323 = (*size_8);
    param_306 = _e323;
    let _e324 = ndcAt_u0028_vf2_u003b_vi2_u003b((&param_305), (&param_306));
    let _e325 = texel_5;
    let _e326 = textureLoad(sceneDepthTexture, _e325, 0i);
    hit = (_e318 * vec4<f32>(_e324.x, _e324.y, _e326.x, 1f));
    let _e332 = hit;
    let _e335 = hit[3u];
    let _e340 = unnamed_1.fogData[0i];
    path = ((_e332.xyz / vec3(_e335)) - _e340.xyz);
    let _e343 = path;
    dist_1 = length(_e343);
    let _e345 = dist_1;
    let _e347 = dist_1;
    if ((_e345 > 0.00001f) && (_e347 < 1000000000000000000000000000000f)) {
        let _e350 = path;
        let _e351 = dist_1;
        let _e353 = (_e350 / vec3(_e351));
        let _e354 = dist_1;
        let _e358 = unnamed_1.fogData[3i][3u];
        local_68 = vec4<f32>(_e353.x, _e353.y, _e353.z, min(_e354, _e358));
    } else {
        local_68 = vec4<f32>(0f, 0f, 0f, 0f);
    }
    let _e364 = local_68;
    return _e364;
}

fn spline_u0028_f1_u003b(f_8: ptr<function, f32>) -> vec4<f32> {
    var g_7: f32;
    var f2_: f32;
    var g2_: f32;

    let _e308 = (*f_8);
    g_7 = (1f - _e308);
    let _e310 = (*f_8);
    let _e311 = (*f_8);
    f2_ = (_e310 * _e311);
    let _e313 = g_7;
    let _e314 = g_7;
    g2_ = (_e313 * _e314);
    let _e316 = g2_;
    let _e317 = g_7;
    let _e319 = f2_;
    let _e321 = (*f_8);
    let _e325 = g2_;
    let _e327 = g_7;
    let _e331 = f2_;
    let _e332 = (*f_8);
    return (vec4<f32>((_e316 * _e317), (4f - ((3f * _e319) * (2f - _e321))), (4f - ((3f * _e325) * (2f - _e327))), (_e331 * _e332)) / vec4(6f));
}

fn blendWide_u0028_vi2_u003b_vi2_u003b_vf3_u003b_vf3_u003b_f1_u003b_vf4_u003b(texel_6: ptr<function, vec2<i32>>, size_9: ptr<function, vec2<i32>>, eye_11: ptr<function, vec3<f32>>, ray_20: ptr<function, vec3<f32>>, limit_7: ptr<function, f32>, fog_2: ptr<function, vec4<f32>>) -> bool {
    var last_2: vec2<i32>;
    var first_6: vec2<i32>;
    var f_9: vec2<f32>;
    var across_3: vec4<f32>;
    var param_307: f32;
    var down_1: vec4<f32>;
    var param_308: f32;
    var sum_4: vec4<f32>;
    var total_1: f32;
    var mean_1: f32;
    var near_3: f32;
    var far_3: f32;
    var endAt: f32;
    var param_309: vec2<i32>;
    var param_310: vec2<i32>;
    var ends: array<f32, 16>;
    var endAt_1: f32;
    var param_311: vec2<i32>;
    var param_312: vec2<i32>;
    var endAt_2: f32;
    var param_313: vec2<i32>;
    var param_314: vec2<i32>;
    var endAt_3: f32;
    var param_315: vec2<i32>;
    var param_316: vec2<i32>;
    var endAt_4: f32;
    var param_317: vec2<i32>;
    var param_318: vec2<i32>;
    var endAt_5: f32;
    var param_319: vec2<i32>;
    var param_320: vec2<i32>;
    var endAt_6: f32;
    var param_321: vec2<i32>;
    var param_322: vec2<i32>;
    var endAt_7: f32;
    var param_323: vec2<i32>;
    var param_324: vec2<i32>;
    var endAt_8: f32;
    var param_325: vec2<i32>;
    var param_326: vec2<i32>;
    var endAt_9: f32;
    var param_327: vec2<i32>;
    var param_328: vec2<i32>;
    var endAt_10: f32;
    var param_329: vec2<i32>;
    var param_330: vec2<i32>;
    var endAt_11: f32;
    var param_331: vec2<i32>;
    var param_332: vec2<i32>;
    var endAt_12: f32;
    var param_333: vec2<i32>;
    var param_334: vec2<i32>;
    var endAt_13: f32;
    var param_335: vec2<i32>;
    var param_336: vec2<i32>;
    var endAt_14: f32;
    var param_337: vec2<i32>;
    var param_338: vec2<i32>;
    var endAt_15: f32;
    var param_339: vec2<i32>;
    var param_340: vec2<i32>;
    var density_5: f32;
    var param_341: vec3<f32>;
    var param_342: vec3<f32>;
    var param_343: f32;
    var param_344: f32;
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
    var phi_7995_: bool;
    var phi_8030_: bool;
    var phi_8072_: bool;
    var phi_8114_: bool;
    var phi_8156_: bool;
    var phi_8198_: bool;
    var phi_8240_: bool;
    var phi_8282_: bool;
    var phi_8324_: bool;
    var phi_8366_: bool;
    var phi_8408_: bool;
    var phi_8450_: bool;
    var phi_8492_: bool;
    var phi_8534_: bool;
    var phi_8576_: bool;
    var phi_8618_: bool;
    var phi_8660_: bool;

    let _e409 = (*size_9);
    last_2 = ((_e409 - vec2(1i)) >> vec2<u32>(vec2(1i)));
    let _e415 = (*texel_6);
    first_6 = (((_e415 - vec2(1i)) >> vec2<u32>(vec2(1i))) - vec2(1i));
    let _e423 = (*texel_6);
    f_9 = (vec2(0.75f) - (vec2<f32>((_e423 & vec2(1i))) * 0.5f));
    let _e431 = f_9[0u];
    param_307 = _e431;
    let _e432 = spline_u0028_f1_u003b((&param_307));
    across_3 = _e432;
    let _e434 = f_9[1u];
    param_308 = _e434;
    let _e435 = spline_u0028_f1_u003b((&param_308));
    down_1 = _e435;
    sum_4 = vec4<f32>(0f, 0f, 0f, 0f);
    total_1 = 0f;
    mean_1 = 0f;
    let _e436 = (*limit_7);
    near_3 = _e436;
    let _e437 = (*limit_7);
    far_3 = _e437;
    let _e438 = first_6;
    let _e440 = last_2;
    param_309 = clamp((_e438 + vec2<i32>(0i, 0i)), vec2<i32>(0i, 0i), _e440);
    let _e442 = (*size_9);
    param_310 = _e442;
    let _e443 = marchedRay_u0028_vi2_u003b_vi2_u003b((&param_309), (&param_310));
    endAt = _e443.w;
    let _e445 = endAt;
    ends[0i] = _e445;
    let _e447 = near_3;
    let _e448 = endAt;
    near_3 = min(_e447, _e448);
    let _e450 = far_3;
    let _e451 = endAt;
    far_3 = max(_e450, _e451);
    let _e454 = across_3[0u];
    let _e456 = down_1[0u];
    let _e458 = endAt;
    let _e460 = mean_1;
    mean_1 = (_e460 + ((_e454 * _e456) * _e458));
    let _e462 = first_6;
    let _e464 = last_2;
    param_311 = clamp((_e462 + vec2<i32>(1i, 0i)), vec2<i32>(0i, 0i), _e464);
    let _e466 = (*size_9);
    param_312 = _e466;
    let _e467 = marchedRay_u0028_vi2_u003b_vi2_u003b((&param_311), (&param_312));
    endAt_1 = _e467.w;
    let _e469 = endAt_1;
    ends[1i] = _e469;
    let _e471 = near_3;
    let _e472 = endAt_1;
    near_3 = min(_e471, _e472);
    let _e474 = far_3;
    let _e475 = endAt_1;
    far_3 = max(_e474, _e475);
    let _e478 = across_3[1u];
    let _e480 = down_1[0u];
    let _e482 = endAt_1;
    let _e484 = mean_1;
    mean_1 = (_e484 + ((_e478 * _e480) * _e482));
    let _e486 = first_6;
    let _e488 = last_2;
    param_313 = clamp((_e486 + vec2<i32>(2i, 0i)), vec2<i32>(0i, 0i), _e488);
    let _e490 = (*size_9);
    param_314 = _e490;
    let _e491 = marchedRay_u0028_vi2_u003b_vi2_u003b((&param_313), (&param_314));
    endAt_2 = _e491.w;
    let _e493 = endAt_2;
    ends[2i] = _e493;
    let _e495 = near_3;
    let _e496 = endAt_2;
    near_3 = min(_e495, _e496);
    let _e498 = far_3;
    let _e499 = endAt_2;
    far_3 = max(_e498, _e499);
    let _e502 = across_3[2u];
    let _e504 = down_1[0u];
    let _e506 = endAt_2;
    let _e508 = mean_1;
    mean_1 = (_e508 + ((_e502 * _e504) * _e506));
    let _e510 = first_6;
    let _e512 = last_2;
    param_315 = clamp((_e510 + vec2<i32>(3i, 0i)), vec2<i32>(0i, 0i), _e512);
    let _e514 = (*size_9);
    param_316 = _e514;
    let _e515 = marchedRay_u0028_vi2_u003b_vi2_u003b((&param_315), (&param_316));
    endAt_3 = _e515.w;
    let _e517 = endAt_3;
    ends[3i] = _e517;
    let _e519 = near_3;
    let _e520 = endAt_3;
    near_3 = min(_e519, _e520);
    let _e522 = far_3;
    let _e523 = endAt_3;
    far_3 = max(_e522, _e523);
    let _e526 = across_3[3u];
    let _e528 = down_1[0u];
    let _e530 = endAt_3;
    let _e532 = mean_1;
    mean_1 = (_e532 + ((_e526 * _e528) * _e530));
    let _e534 = first_6;
    let _e536 = last_2;
    param_317 = clamp((_e534 + vec2<i32>(0i, 1i)), vec2<i32>(0i, 0i), _e536);
    let _e538 = (*size_9);
    param_318 = _e538;
    let _e539 = marchedRay_u0028_vi2_u003b_vi2_u003b((&param_317), (&param_318));
    endAt_4 = _e539.w;
    let _e541 = endAt_4;
    ends[4i] = _e541;
    let _e543 = near_3;
    let _e544 = endAt_4;
    near_3 = min(_e543, _e544);
    let _e546 = far_3;
    let _e547 = endAt_4;
    far_3 = max(_e546, _e547);
    let _e550 = across_3[0u];
    let _e552 = down_1[1u];
    let _e554 = endAt_4;
    let _e556 = mean_1;
    mean_1 = (_e556 + ((_e550 * _e552) * _e554));
    let _e558 = first_6;
    let _e560 = last_2;
    param_319 = clamp((_e558 + vec2<i32>(1i, 1i)), vec2<i32>(0i, 0i), _e560);
    let _e562 = (*size_9);
    param_320 = _e562;
    let _e563 = marchedRay_u0028_vi2_u003b_vi2_u003b((&param_319), (&param_320));
    endAt_5 = _e563.w;
    let _e565 = endAt_5;
    ends[5i] = _e565;
    let _e567 = near_3;
    let _e568 = endAt_5;
    near_3 = min(_e567, _e568);
    let _e570 = far_3;
    let _e571 = endAt_5;
    far_3 = max(_e570, _e571);
    let _e574 = across_3[1u];
    let _e576 = down_1[1u];
    let _e578 = endAt_5;
    let _e580 = mean_1;
    mean_1 = (_e580 + ((_e574 * _e576) * _e578));
    let _e582 = first_6;
    let _e584 = last_2;
    param_321 = clamp((_e582 + vec2<i32>(2i, 1i)), vec2<i32>(0i, 0i), _e584);
    let _e586 = (*size_9);
    param_322 = _e586;
    let _e587 = marchedRay_u0028_vi2_u003b_vi2_u003b((&param_321), (&param_322));
    endAt_6 = _e587.w;
    let _e589 = endAt_6;
    ends[6i] = _e589;
    let _e591 = near_3;
    let _e592 = endAt_6;
    near_3 = min(_e591, _e592);
    let _e594 = far_3;
    let _e595 = endAt_6;
    far_3 = max(_e594, _e595);
    let _e598 = across_3[2u];
    let _e600 = down_1[1u];
    let _e602 = endAt_6;
    let _e604 = mean_1;
    mean_1 = (_e604 + ((_e598 * _e600) * _e602));
    let _e606 = first_6;
    let _e608 = last_2;
    param_323 = clamp((_e606 + vec2<i32>(3i, 1i)), vec2<i32>(0i, 0i), _e608);
    let _e610 = (*size_9);
    param_324 = _e610;
    let _e611 = marchedRay_u0028_vi2_u003b_vi2_u003b((&param_323), (&param_324));
    endAt_7 = _e611.w;
    let _e613 = endAt_7;
    ends[7i] = _e613;
    let _e615 = near_3;
    let _e616 = endAt_7;
    near_3 = min(_e615, _e616);
    let _e618 = far_3;
    let _e619 = endAt_7;
    far_3 = max(_e618, _e619);
    let _e622 = across_3[3u];
    let _e624 = down_1[1u];
    let _e626 = endAt_7;
    let _e628 = mean_1;
    mean_1 = (_e628 + ((_e622 * _e624) * _e626));
    let _e630 = first_6;
    let _e632 = last_2;
    param_325 = clamp((_e630 + vec2<i32>(0i, 2i)), vec2<i32>(0i, 0i), _e632);
    let _e634 = (*size_9);
    param_326 = _e634;
    let _e635 = marchedRay_u0028_vi2_u003b_vi2_u003b((&param_325), (&param_326));
    endAt_8 = _e635.w;
    let _e637 = endAt_8;
    ends[8i] = _e637;
    let _e639 = near_3;
    let _e640 = endAt_8;
    near_3 = min(_e639, _e640);
    let _e642 = far_3;
    let _e643 = endAt_8;
    far_3 = max(_e642, _e643);
    let _e646 = across_3[0u];
    let _e648 = down_1[2u];
    let _e650 = endAt_8;
    let _e652 = mean_1;
    mean_1 = (_e652 + ((_e646 * _e648) * _e650));
    let _e654 = first_6;
    let _e656 = last_2;
    param_327 = clamp((_e654 + vec2<i32>(1i, 2i)), vec2<i32>(0i, 0i), _e656);
    let _e658 = (*size_9);
    param_328 = _e658;
    let _e659 = marchedRay_u0028_vi2_u003b_vi2_u003b((&param_327), (&param_328));
    endAt_9 = _e659.w;
    let _e661 = endAt_9;
    ends[9i] = _e661;
    let _e663 = near_3;
    let _e664 = endAt_9;
    near_3 = min(_e663, _e664);
    let _e666 = far_3;
    let _e667 = endAt_9;
    far_3 = max(_e666, _e667);
    let _e670 = across_3[1u];
    let _e672 = down_1[2u];
    let _e674 = endAt_9;
    let _e676 = mean_1;
    mean_1 = (_e676 + ((_e670 * _e672) * _e674));
    let _e678 = first_6;
    let _e680 = last_2;
    param_329 = clamp((_e678 + vec2<i32>(2i, 2i)), vec2<i32>(0i, 0i), _e680);
    let _e682 = (*size_9);
    param_330 = _e682;
    let _e683 = marchedRay_u0028_vi2_u003b_vi2_u003b((&param_329), (&param_330));
    endAt_10 = _e683.w;
    let _e685 = endAt_10;
    ends[10i] = _e685;
    let _e687 = near_3;
    let _e688 = endAt_10;
    near_3 = min(_e687, _e688);
    let _e690 = far_3;
    let _e691 = endAt_10;
    far_3 = max(_e690, _e691);
    let _e694 = across_3[2u];
    let _e696 = down_1[2u];
    let _e698 = endAt_10;
    let _e700 = mean_1;
    mean_1 = (_e700 + ((_e694 * _e696) * _e698));
    let _e702 = first_6;
    let _e704 = last_2;
    param_331 = clamp((_e702 + vec2<i32>(3i, 2i)), vec2<i32>(0i, 0i), _e704);
    let _e706 = (*size_9);
    param_332 = _e706;
    let _e707 = marchedRay_u0028_vi2_u003b_vi2_u003b((&param_331), (&param_332));
    endAt_11 = _e707.w;
    let _e709 = endAt_11;
    ends[11i] = _e709;
    let _e711 = near_3;
    let _e712 = endAt_11;
    near_3 = min(_e711, _e712);
    let _e714 = far_3;
    let _e715 = endAt_11;
    far_3 = max(_e714, _e715);
    let _e718 = across_3[3u];
    let _e720 = down_1[2u];
    let _e722 = endAt_11;
    let _e724 = mean_1;
    mean_1 = (_e724 + ((_e718 * _e720) * _e722));
    let _e726 = first_6;
    let _e728 = last_2;
    param_333 = clamp((_e726 + vec2<i32>(0i, 3i)), vec2<i32>(0i, 0i), _e728);
    let _e730 = (*size_9);
    param_334 = _e730;
    let _e731 = marchedRay_u0028_vi2_u003b_vi2_u003b((&param_333), (&param_334));
    endAt_12 = _e731.w;
    let _e733 = endAt_12;
    ends[12i] = _e733;
    let _e735 = near_3;
    let _e736 = endAt_12;
    near_3 = min(_e735, _e736);
    let _e738 = far_3;
    let _e739 = endAt_12;
    far_3 = max(_e738, _e739);
    let _e742 = across_3[0u];
    let _e744 = down_1[3u];
    let _e746 = endAt_12;
    let _e748 = mean_1;
    mean_1 = (_e748 + ((_e742 * _e744) * _e746));
    let _e750 = first_6;
    let _e752 = last_2;
    param_335 = clamp((_e750 + vec2<i32>(1i, 3i)), vec2<i32>(0i, 0i), _e752);
    let _e754 = (*size_9);
    param_336 = _e754;
    let _e755 = marchedRay_u0028_vi2_u003b_vi2_u003b((&param_335), (&param_336));
    endAt_13 = _e755.w;
    let _e757 = endAt_13;
    ends[13i] = _e757;
    let _e759 = near_3;
    let _e760 = endAt_13;
    near_3 = min(_e759, _e760);
    let _e762 = far_3;
    let _e763 = endAt_13;
    far_3 = max(_e762, _e763);
    let _e766 = across_3[1u];
    let _e768 = down_1[3u];
    let _e770 = endAt_13;
    let _e772 = mean_1;
    mean_1 = (_e772 + ((_e766 * _e768) * _e770));
    let _e774 = first_6;
    let _e776 = last_2;
    param_337 = clamp((_e774 + vec2<i32>(2i, 3i)), vec2<i32>(0i, 0i), _e776);
    let _e778 = (*size_9);
    param_338 = _e778;
    let _e779 = marchedRay_u0028_vi2_u003b_vi2_u003b((&param_337), (&param_338));
    endAt_14 = _e779.w;
    let _e781 = endAt_14;
    ends[14i] = _e781;
    let _e783 = near_3;
    let _e784 = endAt_14;
    near_3 = min(_e783, _e784);
    let _e786 = far_3;
    let _e787 = endAt_14;
    far_3 = max(_e786, _e787);
    let _e790 = across_3[2u];
    let _e792 = down_1[3u];
    let _e794 = endAt_14;
    let _e796 = mean_1;
    mean_1 = (_e796 + ((_e790 * _e792) * _e794));
    let _e798 = first_6;
    let _e800 = last_2;
    param_339 = clamp((_e798 + vec2<i32>(3i, 3i)), vec2<i32>(0i, 0i), _e800);
    let _e802 = (*size_9);
    param_340 = _e802;
    let _e803 = marchedRay_u0028_vi2_u003b_vi2_u003b((&param_339), (&param_340));
    endAt_15 = _e803.w;
    let _e805 = endAt_15;
    ends[15i] = _e805;
    let _e807 = near_3;
    let _e808 = endAt_15;
    near_3 = min(_e807, _e808);
    let _e810 = far_3;
    let _e811 = endAt_15;
    far_3 = max(_e810, _e811);
    let _e814 = across_3[3u];
    let _e816 = down_1[3u];
    let _e818 = endAt_15;
    let _e820 = mean_1;
    mean_1 = (_e820 + ((_e814 * _e816) * _e818));
    let _e822 = (*eye_11);
    param_341 = _e822;
    let _e823 = (*ray_20);
    param_342 = _e823;
    let _e824 = near_3;
    param_343 = _e824;
    let _e825 = far_3;
    param_344 = _e825;
    let _e826 = densest_u0028_vf3_u003b_vf3_u003b_f1_u003b_f1_u003b((&param_341), (&param_342), (&param_343), (&param_344));
    density_5 = _e826;
    let _e827 = far_3;
    let _e828 = near_3;
    let _e830 = density_5;
    let _e832 = (((_e827 - _e828) * _e830) < 0.25f);
    phi_7995_ = _e832;
    if _e832 {
        let _e833 = mean_1;
        let _e834 = (*limit_7);
        let _e837 = density_5;
        phi_7995_ = ((abs((_e833 - _e834)) * _e837) < 0.02f);
    }
    let _e841 = phi_7995_;
    whole_1 = _e841;
    let _e843 = across_3[0u];
    let _e845 = down_1[0u];
    weight = (_e843 * _e845);
    let _e847 = first_6;
    let _e849 = last_2;
    let _e851 = textureLoad(marchedTexture, clamp((_e847 + vec2<i32>(0i, 0i)), vec2<i32>(0i, 0i), _e849), 0i);
    marchedFog = _e851;
    let _e852 = whole_1;
    phi_8030_ = _e852;
    if !(_e852) {
        let _e855 = ends[0i];
        let _e856 = (*limit_7);
        let _e859 = density_5;
        let _e862 = marchedFog[3u];
        phi_8030_ = (((abs((_e855 - _e856)) * _e859) * _e862) <= 0.035f);
    }
    let _e866 = phi_8030_;
    if _e866 {
        let _e867 = weight;
        let _e868 = marchedFog;
        let _e870 = sum_4;
        sum_4 = (_e870 + (_e868 * _e867));
        let _e872 = weight;
        let _e873 = total_1;
        total_1 = (_e873 + _e872);
    }
    let _e876 = across_3[1u];
    let _e878 = down_1[0u];
    weight_1 = (_e876 * _e878);
    let _e880 = first_6;
    let _e882 = last_2;
    let _e884 = textureLoad(marchedTexture, clamp((_e880 + vec2<i32>(1i, 0i)), vec2<i32>(0i, 0i), _e882), 0i);
    marchedFog_1 = _e884;
    let _e885 = whole_1;
    phi_8072_ = _e885;
    if !(_e885) {
        let _e888 = ends[1i];
        let _e889 = (*limit_7);
        let _e892 = density_5;
        let _e895 = marchedFog_1[3u];
        phi_8072_ = (((abs((_e888 - _e889)) * _e892) * _e895) <= 0.035f);
    }
    let _e899 = phi_8072_;
    if _e899 {
        let _e900 = weight_1;
        let _e901 = marchedFog_1;
        let _e903 = sum_4;
        sum_4 = (_e903 + (_e901 * _e900));
        let _e905 = weight_1;
        let _e906 = total_1;
        total_1 = (_e906 + _e905);
    }
    let _e909 = across_3[2u];
    let _e911 = down_1[0u];
    weight_2 = (_e909 * _e911);
    let _e913 = first_6;
    let _e915 = last_2;
    let _e917 = textureLoad(marchedTexture, clamp((_e913 + vec2<i32>(2i, 0i)), vec2<i32>(0i, 0i), _e915), 0i);
    marchedFog_2 = _e917;
    let _e918 = whole_1;
    phi_8114_ = _e918;
    if !(_e918) {
        let _e921 = ends[2i];
        let _e922 = (*limit_7);
        let _e925 = density_5;
        let _e928 = marchedFog_2[3u];
        phi_8114_ = (((abs((_e921 - _e922)) * _e925) * _e928) <= 0.035f);
    }
    let _e932 = phi_8114_;
    if _e932 {
        let _e933 = weight_2;
        let _e934 = marchedFog_2;
        let _e936 = sum_4;
        sum_4 = (_e936 + (_e934 * _e933));
        let _e938 = weight_2;
        let _e939 = total_1;
        total_1 = (_e939 + _e938);
    }
    let _e942 = across_3[3u];
    let _e944 = down_1[0u];
    weight_3 = (_e942 * _e944);
    let _e946 = first_6;
    let _e948 = last_2;
    let _e950 = textureLoad(marchedTexture, clamp((_e946 + vec2<i32>(3i, 0i)), vec2<i32>(0i, 0i), _e948), 0i);
    marchedFog_3 = _e950;
    let _e951 = whole_1;
    phi_8156_ = _e951;
    if !(_e951) {
        let _e954 = ends[3i];
        let _e955 = (*limit_7);
        let _e958 = density_5;
        let _e961 = marchedFog_3[3u];
        phi_8156_ = (((abs((_e954 - _e955)) * _e958) * _e961) <= 0.035f);
    }
    let _e965 = phi_8156_;
    if _e965 {
        let _e966 = weight_3;
        let _e967 = marchedFog_3;
        let _e969 = sum_4;
        sum_4 = (_e969 + (_e967 * _e966));
        let _e971 = weight_3;
        let _e972 = total_1;
        total_1 = (_e972 + _e971);
    }
    let _e975 = across_3[0u];
    let _e977 = down_1[1u];
    weight_4 = (_e975 * _e977);
    let _e979 = first_6;
    let _e981 = last_2;
    let _e983 = textureLoad(marchedTexture, clamp((_e979 + vec2<i32>(0i, 1i)), vec2<i32>(0i, 0i), _e981), 0i);
    marchedFog_4 = _e983;
    let _e984 = whole_1;
    phi_8198_ = _e984;
    if !(_e984) {
        let _e987 = ends[4i];
        let _e988 = (*limit_7);
        let _e991 = density_5;
        let _e994 = marchedFog_4[3u];
        phi_8198_ = (((abs((_e987 - _e988)) * _e991) * _e994) <= 0.035f);
    }
    let _e998 = phi_8198_;
    if _e998 {
        let _e999 = weight_4;
        let _e1000 = marchedFog_4;
        let _e1002 = sum_4;
        sum_4 = (_e1002 + (_e1000 * _e999));
        let _e1004 = weight_4;
        let _e1005 = total_1;
        total_1 = (_e1005 + _e1004);
    }
    let _e1008 = across_3[1u];
    let _e1010 = down_1[1u];
    weight_5 = (_e1008 * _e1010);
    let _e1012 = first_6;
    let _e1014 = last_2;
    let _e1016 = textureLoad(marchedTexture, clamp((_e1012 + vec2<i32>(1i, 1i)), vec2<i32>(0i, 0i), _e1014), 0i);
    marchedFog_5 = _e1016;
    let _e1017 = whole_1;
    phi_8240_ = _e1017;
    if !(_e1017) {
        let _e1020 = ends[5i];
        let _e1021 = (*limit_7);
        let _e1024 = density_5;
        let _e1027 = marchedFog_5[3u];
        phi_8240_ = (((abs((_e1020 - _e1021)) * _e1024) * _e1027) <= 0.035f);
    }
    let _e1031 = phi_8240_;
    if _e1031 {
        let _e1032 = weight_5;
        let _e1033 = marchedFog_5;
        let _e1035 = sum_4;
        sum_4 = (_e1035 + (_e1033 * _e1032));
        let _e1037 = weight_5;
        let _e1038 = total_1;
        total_1 = (_e1038 + _e1037);
    }
    let _e1041 = across_3[2u];
    let _e1043 = down_1[1u];
    weight_6 = (_e1041 * _e1043);
    let _e1045 = first_6;
    let _e1047 = last_2;
    let _e1049 = textureLoad(marchedTexture, clamp((_e1045 + vec2<i32>(2i, 1i)), vec2<i32>(0i, 0i), _e1047), 0i);
    marchedFog_6 = _e1049;
    let _e1050 = whole_1;
    phi_8282_ = _e1050;
    if !(_e1050) {
        let _e1053 = ends[6i];
        let _e1054 = (*limit_7);
        let _e1057 = density_5;
        let _e1060 = marchedFog_6[3u];
        phi_8282_ = (((abs((_e1053 - _e1054)) * _e1057) * _e1060) <= 0.035f);
    }
    let _e1064 = phi_8282_;
    if _e1064 {
        let _e1065 = weight_6;
        let _e1066 = marchedFog_6;
        let _e1068 = sum_4;
        sum_4 = (_e1068 + (_e1066 * _e1065));
        let _e1070 = weight_6;
        let _e1071 = total_1;
        total_1 = (_e1071 + _e1070);
    }
    let _e1074 = across_3[3u];
    let _e1076 = down_1[1u];
    weight_7 = (_e1074 * _e1076);
    let _e1078 = first_6;
    let _e1080 = last_2;
    let _e1082 = textureLoad(marchedTexture, clamp((_e1078 + vec2<i32>(3i, 1i)), vec2<i32>(0i, 0i), _e1080), 0i);
    marchedFog_7 = _e1082;
    let _e1083 = whole_1;
    phi_8324_ = _e1083;
    if !(_e1083) {
        let _e1086 = ends[7i];
        let _e1087 = (*limit_7);
        let _e1090 = density_5;
        let _e1093 = marchedFog_7[3u];
        phi_8324_ = (((abs((_e1086 - _e1087)) * _e1090) * _e1093) <= 0.035f);
    }
    let _e1097 = phi_8324_;
    if _e1097 {
        let _e1098 = weight_7;
        let _e1099 = marchedFog_7;
        let _e1101 = sum_4;
        sum_4 = (_e1101 + (_e1099 * _e1098));
        let _e1103 = weight_7;
        let _e1104 = total_1;
        total_1 = (_e1104 + _e1103);
    }
    let _e1107 = across_3[0u];
    let _e1109 = down_1[2u];
    weight_8 = (_e1107 * _e1109);
    let _e1111 = first_6;
    let _e1113 = last_2;
    let _e1115 = textureLoad(marchedTexture, clamp((_e1111 + vec2<i32>(0i, 2i)), vec2<i32>(0i, 0i), _e1113), 0i);
    marchedFog_8 = _e1115;
    let _e1116 = whole_1;
    phi_8366_ = _e1116;
    if !(_e1116) {
        let _e1119 = ends[8i];
        let _e1120 = (*limit_7);
        let _e1123 = density_5;
        let _e1126 = marchedFog_8[3u];
        phi_8366_ = (((abs((_e1119 - _e1120)) * _e1123) * _e1126) <= 0.035f);
    }
    let _e1130 = phi_8366_;
    if _e1130 {
        let _e1131 = weight_8;
        let _e1132 = marchedFog_8;
        let _e1134 = sum_4;
        sum_4 = (_e1134 + (_e1132 * _e1131));
        let _e1136 = weight_8;
        let _e1137 = total_1;
        total_1 = (_e1137 + _e1136);
    }
    let _e1140 = across_3[1u];
    let _e1142 = down_1[2u];
    weight_9 = (_e1140 * _e1142);
    let _e1144 = first_6;
    let _e1146 = last_2;
    let _e1148 = textureLoad(marchedTexture, clamp((_e1144 + vec2<i32>(1i, 2i)), vec2<i32>(0i, 0i), _e1146), 0i);
    marchedFog_9 = _e1148;
    let _e1149 = whole_1;
    phi_8408_ = _e1149;
    if !(_e1149) {
        let _e1152 = ends[9i];
        let _e1153 = (*limit_7);
        let _e1156 = density_5;
        let _e1159 = marchedFog_9[3u];
        phi_8408_ = (((abs((_e1152 - _e1153)) * _e1156) * _e1159) <= 0.035f);
    }
    let _e1163 = phi_8408_;
    if _e1163 {
        let _e1164 = weight_9;
        let _e1165 = marchedFog_9;
        let _e1167 = sum_4;
        sum_4 = (_e1167 + (_e1165 * _e1164));
        let _e1169 = weight_9;
        let _e1170 = total_1;
        total_1 = (_e1170 + _e1169);
    }
    let _e1173 = across_3[2u];
    let _e1175 = down_1[2u];
    weight_10 = (_e1173 * _e1175);
    let _e1177 = first_6;
    let _e1179 = last_2;
    let _e1181 = textureLoad(marchedTexture, clamp((_e1177 + vec2<i32>(2i, 2i)), vec2<i32>(0i, 0i), _e1179), 0i);
    marchedFog_10 = _e1181;
    let _e1182 = whole_1;
    phi_8450_ = _e1182;
    if !(_e1182) {
        let _e1185 = ends[10i];
        let _e1186 = (*limit_7);
        let _e1189 = density_5;
        let _e1192 = marchedFog_10[3u];
        phi_8450_ = (((abs((_e1185 - _e1186)) * _e1189) * _e1192) <= 0.035f);
    }
    let _e1196 = phi_8450_;
    if _e1196 {
        let _e1197 = weight_10;
        let _e1198 = marchedFog_10;
        let _e1200 = sum_4;
        sum_4 = (_e1200 + (_e1198 * _e1197));
        let _e1202 = weight_10;
        let _e1203 = total_1;
        total_1 = (_e1203 + _e1202);
    }
    let _e1206 = across_3[3u];
    let _e1208 = down_1[2u];
    weight_11 = (_e1206 * _e1208);
    let _e1210 = first_6;
    let _e1212 = last_2;
    let _e1214 = textureLoad(marchedTexture, clamp((_e1210 + vec2<i32>(3i, 2i)), vec2<i32>(0i, 0i), _e1212), 0i);
    marchedFog_11 = _e1214;
    let _e1215 = whole_1;
    phi_8492_ = _e1215;
    if !(_e1215) {
        let _e1218 = ends[11i];
        let _e1219 = (*limit_7);
        let _e1222 = density_5;
        let _e1225 = marchedFog_11[3u];
        phi_8492_ = (((abs((_e1218 - _e1219)) * _e1222) * _e1225) <= 0.035f);
    }
    let _e1229 = phi_8492_;
    if _e1229 {
        let _e1230 = weight_11;
        let _e1231 = marchedFog_11;
        let _e1233 = sum_4;
        sum_4 = (_e1233 + (_e1231 * _e1230));
        let _e1235 = weight_11;
        let _e1236 = total_1;
        total_1 = (_e1236 + _e1235);
    }
    let _e1239 = across_3[0u];
    let _e1241 = down_1[3u];
    weight_12 = (_e1239 * _e1241);
    let _e1243 = first_6;
    let _e1245 = last_2;
    let _e1247 = textureLoad(marchedTexture, clamp((_e1243 + vec2<i32>(0i, 3i)), vec2<i32>(0i, 0i), _e1245), 0i);
    marchedFog_12 = _e1247;
    let _e1248 = whole_1;
    phi_8534_ = _e1248;
    if !(_e1248) {
        let _e1251 = ends[12i];
        let _e1252 = (*limit_7);
        let _e1255 = density_5;
        let _e1258 = marchedFog_12[3u];
        phi_8534_ = (((abs((_e1251 - _e1252)) * _e1255) * _e1258) <= 0.035f);
    }
    let _e1262 = phi_8534_;
    if _e1262 {
        let _e1263 = weight_12;
        let _e1264 = marchedFog_12;
        let _e1266 = sum_4;
        sum_4 = (_e1266 + (_e1264 * _e1263));
        let _e1268 = weight_12;
        let _e1269 = total_1;
        total_1 = (_e1269 + _e1268);
    }
    let _e1272 = across_3[1u];
    let _e1274 = down_1[3u];
    weight_13 = (_e1272 * _e1274);
    let _e1276 = first_6;
    let _e1278 = last_2;
    let _e1280 = textureLoad(marchedTexture, clamp((_e1276 + vec2<i32>(1i, 3i)), vec2<i32>(0i, 0i), _e1278), 0i);
    marchedFog_13 = _e1280;
    let _e1281 = whole_1;
    phi_8576_ = _e1281;
    if !(_e1281) {
        let _e1284 = ends[13i];
        let _e1285 = (*limit_7);
        let _e1288 = density_5;
        let _e1291 = marchedFog_13[3u];
        phi_8576_ = (((abs((_e1284 - _e1285)) * _e1288) * _e1291) <= 0.035f);
    }
    let _e1295 = phi_8576_;
    if _e1295 {
        let _e1296 = weight_13;
        let _e1297 = marchedFog_13;
        let _e1299 = sum_4;
        sum_4 = (_e1299 + (_e1297 * _e1296));
        let _e1301 = weight_13;
        let _e1302 = total_1;
        total_1 = (_e1302 + _e1301);
    }
    let _e1305 = across_3[2u];
    let _e1307 = down_1[3u];
    weight_14 = (_e1305 * _e1307);
    let _e1309 = first_6;
    let _e1311 = last_2;
    let _e1313 = textureLoad(marchedTexture, clamp((_e1309 + vec2<i32>(2i, 3i)), vec2<i32>(0i, 0i), _e1311), 0i);
    marchedFog_14 = _e1313;
    let _e1314 = whole_1;
    phi_8618_ = _e1314;
    if !(_e1314) {
        let _e1317 = ends[14i];
        let _e1318 = (*limit_7);
        let _e1321 = density_5;
        let _e1324 = marchedFog_14[3u];
        phi_8618_ = (((abs((_e1317 - _e1318)) * _e1321) * _e1324) <= 0.035f);
    }
    let _e1328 = phi_8618_;
    if _e1328 {
        let _e1329 = weight_14;
        let _e1330 = marchedFog_14;
        let _e1332 = sum_4;
        sum_4 = (_e1332 + (_e1330 * _e1329));
        let _e1334 = weight_14;
        let _e1335 = total_1;
        total_1 = (_e1335 + _e1334);
    }
    let _e1338 = across_3[3u];
    let _e1340 = down_1[3u];
    weight_15 = (_e1338 * _e1340);
    let _e1342 = first_6;
    let _e1344 = last_2;
    let _e1346 = textureLoad(marchedTexture, clamp((_e1342 + vec2<i32>(3i, 3i)), vec2<i32>(0i, 0i), _e1344), 0i);
    marchedFog_15 = _e1346;
    let _e1347 = whole_1;
    phi_8660_ = _e1347;
    if !(_e1347) {
        let _e1350 = ends[15i];
        let _e1351 = (*limit_7);
        let _e1354 = density_5;
        let _e1357 = marchedFog_15[3u];
        phi_8660_ = (((abs((_e1350 - _e1351)) * _e1354) * _e1357) <= 0.035f);
    }
    let _e1361 = phi_8660_;
    if _e1361 {
        let _e1362 = weight_15;
        let _e1363 = marchedFog_15;
        let _e1365 = sum_4;
        sum_4 = (_e1365 + (_e1363 * _e1362));
        let _e1367 = weight_15;
        let _e1368 = total_1;
        total_1 = (_e1368 + _e1367);
    }
    let _e1370 = sum_4;
    let _e1371 = total_1;
    (*fog_2) = (_e1370 / vec4(max(_e1371, 0.00001f)));
    let _e1375 = total_1;
    return (_e1375 > 0.15f);
}

fn blendMarched_u0028_vi2_u003b_vi2_u003b_vf3_u003b_vf3_u003b_f1_u003b_vf4_u003b(texel_7: ptr<function, vec2<i32>>, size_10: ptr<function, vec2<i32>>, eye_12: ptr<function, vec3<f32>>, ray_21: ptr<function, vec3<f32>>, limit_8: ptr<function, f32>, fog_3: ptr<function, vec4<f32>>) -> bool {
    var param_345: vec2<i32>;
    var param_346: vec2<i32>;
    var param_347: vec3<f32>;
    var param_348: vec3<f32>;
    var param_349: f32;
    var param_350: vec4<f32>;
    var last_3: vec2<i32>;
    var first_7: vec2<i32>;
    var f_10: vec2<f32>;
    var weights: vec4<f32>;
    var across_4: vec2<i32>;
    var right_1: vec2<i32>;
    var below_2: vec2<i32>;
    var a_15: vec4<f32>;
    var param_351: vec2<i32>;
    var param_352: vec2<i32>;
    var b_10: vec4<f32>;
    var param_353: vec2<i32>;
    var param_354: vec2<i32>;
    var c_8: vec4<f32>;
    var param_355: vec2<i32>;
    var param_356: vec2<i32>;
    var d_5: vec4<f32>;
    var param_357: vec2<i32>;
    var param_358: vec2<i32>;
    var ends_1: vec4<f32>;
    var near_4: f32;
    var far_4: f32;
    var density_6: f32;
    var param_359: vec3<f32>;
    var param_360: vec3<f32>;
    var param_361: f32;
    var param_362: f32;
    var param_363: vec3<f32>;
    var param_364: vec3<f32>;
    var param_365: f32;
    var param_366: vec4<f32>;
    var param_367: vec3<f32>;
    var param_368: vec3<f32>;
    var param_369: f32;
    var param_370: vec4<f32>;
    var param_371: vec3<f32>;
    var param_372: vec3<f32>;
    var param_373: f32;
    var param_374: vec4<f32>;
    var param_375: vec3<f32>;
    var param_376: vec3<f32>;
    var param_377: f32;
    var param_378: vec4<f32>;
    var sum_5: f32;
    var phi_8698_: bool;
    var phi_8858_: bool;

    let _e363 = unnamed_1.fogData[5i][3u];
    let _e364 = (_e363 <= 0f);
    phi_8698_ = _e364;
    if _e364 {
        let _e365 = (*texel_7);
        param_345 = _e365;
        let _e366 = (*size_10);
        param_346 = _e366;
        let _e367 = (*eye_12);
        param_347 = _e367;
        let _e368 = (*ray_21);
        param_348 = _e368;
        let _e369 = (*limit_8);
        param_349 = _e369;
        let _e370 = blendWide_u0028_vi2_u003b_vi2_u003b_vf3_u003b_vf3_u003b_f1_u003b_vf4_u003b((&param_345), (&param_346), (&param_347), (&param_348), (&param_349), (&param_350));
        let _e371 = param_350;
        (*fog_3) = _e371;
        phi_8698_ = _e370;
    }
    let _e373 = phi_8698_;
    if _e373 {
        return true;
    }
    let _e374 = (*size_10);
    last_3 = ((_e374 - vec2(1i)) >> vec2<u32>(vec2(1i)));
    let _e380 = (*texel_7);
    first_7 = ((_e380 - vec2(1i)) >> vec2<u32>(vec2(1i)));
    let _e386 = (*texel_7);
    f_10 = (vec2(0.75f) - (vec2<f32>((_e386 & vec2(1i))) * 0.5f));
    let _e394 = f_10[0u];
    let _e397 = f_10[1u];
    let _e401 = f_10[0u];
    let _e403 = f_10[1u];
    let _e407 = f_10[0u];
    let _e410 = f_10[1u];
    let _e413 = f_10[0u];
    let _e415 = f_10[1u];
    weights = vec4<f32>(((1f - _e394) * (1f - _e397)), (_e401 * (1f - _e403)), ((1f - _e407) * _e410), (_e413 * _e415));
    let _e418 = first_7;
    let _e421 = last_3;
    across_4 = min((_e418 + vec2(1i)), _e421);
    let _e423 = first_7;
    first_7 = max(_e423, vec2<i32>(0i, 0i));
    let _e426 = across_4[0u];
    let _e428 = first_7[1u];
    right_1 = vec2<i32>(_e426, _e428);
    let _e431 = first_7[0u];
    let _e433 = across_4[1u];
    below_2 = vec2<i32>(_e431, _e433);
    let _e435 = first_7;
    param_351 = _e435;
    let _e436 = (*size_10);
    param_352 = _e436;
    let _e437 = marchedRay_u0028_vi2_u003b_vi2_u003b((&param_351), (&param_352));
    a_15 = _e437;
    let _e438 = right_1;
    param_353 = _e438;
    let _e439 = (*size_10);
    param_354 = _e439;
    let _e440 = marchedRay_u0028_vi2_u003b_vi2_u003b((&param_353), (&param_354));
    b_10 = _e440;
    let _e441 = below_2;
    param_355 = _e441;
    let _e442 = (*size_10);
    param_356 = _e442;
    let _e443 = marchedRay_u0028_vi2_u003b_vi2_u003b((&param_355), (&param_356));
    c_8 = _e443;
    let _e444 = across_4;
    param_357 = _e444;
    let _e445 = (*size_10);
    param_358 = _e445;
    let _e446 = marchedRay_u0028_vi2_u003b_vi2_u003b((&param_357), (&param_358));
    d_5 = _e446;
    let _e448 = a_15[3u];
    let _e450 = b_10[3u];
    let _e452 = c_8[3u];
    let _e454 = d_5[3u];
    ends_1 = vec4<f32>(_e448, _e450, _e452, _e454);
    let _e456 = (*limit_8);
    let _e458 = ends_1[0u];
    let _e460 = ends_1[1u];
    let _e463 = ends_1[2u];
    let _e465 = ends_1[3u];
    near_4 = min(_e456, min(min(_e458, _e460), min(_e463, _e465)));
    let _e469 = (*limit_8);
    let _e471 = ends_1[0u];
    let _e473 = ends_1[1u];
    let _e476 = ends_1[2u];
    let _e478 = ends_1[3u];
    far_4 = max(_e469, max(max(_e471, _e473), max(_e476, _e478)));
    let _e482 = (*eye_12);
    param_359 = _e482;
    let _e483 = (*ray_21);
    param_360 = _e483;
    let _e484 = near_4;
    param_361 = _e484;
    let _e485 = far_4;
    param_362 = _e485;
    let _e486 = densest_u0028_vf3_u003b_vf3_u003b_f1_u003b_f1_u003b((&param_359), (&param_360), (&param_361), (&param_362));
    density_6 = _e486;
    let _e487 = far_4;
    let _e488 = near_4;
    let _e490 = density_6;
    let _e492 = (((_e487 - _e488) * _e490) > 0.25f);
    phi_8858_ = _e492;
    if !(_e492) {
        let _e494 = weights;
        let _e495 = ends_1;
        let _e497 = (*limit_8);
        let _e500 = density_6;
        phi_8858_ = ((abs((dot(_e494, _e495) - _e497)) * _e500) > 0.02f);
    }
    let _e504 = phi_8858_;
    if _e504 {
        let _e505 = ends_1;
        let _e506 = (*limit_8);
        let _e510 = density_6;
        let _e514 = weights;
        weights = (_e514 * select(vec4<f32>(0f, 0f, 0f, 0f), vec4<f32>(1f, 1f, 1f, 1f), ((abs((_e505 - vec4(_e506))) * _e510) <= vec4<f32>(0.02f, 0.02f, 0.02f, 0.02f))));
    }
    let _e519 = unnamed_1.fogData[5i][3u];
    if (_e519 > 0f) {
        let _e521 = (*eye_12);
        param_363 = _e521;
        let _e522 = (*ray_21);
        param_364 = _e522;
        let _e523 = (*limit_8);
        param_365 = _e523;
        let _e524 = a_15;
        param_366 = _e524;
        let _e525 = sameBoxes_u0028_vf3_u003b_vf3_u003b_f1_u003b_vf4_u003b((&param_363), (&param_364), (&param_365), (&param_366));
        let _e527 = (*eye_12);
        param_367 = _e527;
        let _e528 = (*ray_21);
        param_368 = _e528;
        let _e529 = (*limit_8);
        param_369 = _e529;
        let _e530 = b_10;
        param_370 = _e530;
        let _e531 = sameBoxes_u0028_vf3_u003b_vf3_u003b_f1_u003b_vf4_u003b((&param_367), (&param_368), (&param_369), (&param_370));
        let _e533 = (*eye_12);
        param_371 = _e533;
        let _e534 = (*ray_21);
        param_372 = _e534;
        let _e535 = (*limit_8);
        param_373 = _e535;
        let _e536 = c_8;
        param_374 = _e536;
        let _e537 = sameBoxes_u0028_vf3_u003b_vf3_u003b_f1_u003b_vf4_u003b((&param_371), (&param_372), (&param_373), (&param_374));
        let _e539 = (*eye_12);
        param_375 = _e539;
        let _e540 = (*ray_21);
        param_376 = _e540;
        let _e541 = (*limit_8);
        param_377 = _e541;
        let _e542 = d_5;
        param_378 = _e542;
        let _e543 = sameBoxes_u0028_vf3_u003b_vf3_u003b_f1_u003b_vf4_u003b((&param_375), (&param_376), (&param_377), (&param_378));
        let _e546 = weights;
        weights = (_e546 * vec4<f32>(select(0f, 1f, _e525), select(0f, 1f, _e531), select(0f, 1f, _e537), select(0f, 1f, _e543)));
    }
    let _e548 = weights;
    sum_5 = dot(_e548, vec4<f32>(1f, 1f, 1f, 1f));
    let _e550 = sum_5;
    if (_e550 <= 0f) {
        return false;
    }
    let _e553 = weights[0u];
    let _e554 = first_7;
    let _e555 = textureLoad(marchedTexture, _e554, 0i);
    let _e558 = weights[1u];
    let _e559 = right_1;
    let _e560 = textureLoad(marchedTexture, _e559, 0i);
    let _e564 = weights[2u];
    let _e565 = below_2;
    let _e566 = textureLoad(marchedTexture, _e565, 0i);
    let _e570 = weights[3u];
    let _e571 = across_4;
    let _e572 = textureLoad(marchedTexture, _e571, 0i);
    let _e575 = sum_5;
    (*fog_3) = (((((_e555 * _e553) + (_e560 * _e558)) + (_e566 * _e564)) + (_e572 * _e570)) / vec4(_e575));
    return true;
}

fn dither_u0028_vf2_u003b(p_22: ptr<function, vec2<f32>>) -> f32 {
    let _e305 = (*p_22);
    return fract((52.982918f * fract(dot(_e305, vec2<f32>(0.06711056f, 0.00583715f)))));
}

fn unitOr_u0028_vf3_u003b_vf3_u003b(v_8: ptr<function, vec3<f32>>, fallback: ptr<function, vec3<f32>>) -> vec3<f32> {
    var length2_: f32;
    var local_69: vec3<f32>;

    let _e308 = (*v_8);
    let _e309 = (*v_8);
    length2_ = dot(_e308, _e309);
    let _e311 = length2_;
    if (_e311 > 0.00000000000000000001f) {
        let _e313 = (*v_8);
        let _e314 = length2_;
        local_69 = (_e313 * inverseSqrt(_e314));
    } else {
        let _e317 = (*fallback);
        local_69 = _e317;
    }
    let _e318 = local_69;
    return _e318;
}

fn main_1() {
    var size_11: vec2<i32>;
    var texel_8: vec2<i32>;
    var local_70: vec2<i32>;
    var position_2: vec2<f32>;
    var local_71: vec2<f32>;
    var ndc_1: vec2<f32>;
    var param_379: vec2<f32>;
    var param_380: vec2<i32>;
    var d_6: f32;
    var sky_1: bool;
    var hit_1: vec4<f32>;
    var eye_13: vec3<f32>;
    var l_5: vec3<f32>;
    var param_381: vec3<f32>;
    var param_382: vec3<f32>;
    var sunScale: f32;
    var local_72: f32;
    var path_1: vec3<f32>;
    var dist_2: f32;
    var ray_22: vec3<f32>;
    var time_4: f32;
    var limit_9: f32;
    var steps_2: i32;
    var rows_1: vec2<f32>;
    var local_73: i32;
    var offset_4: f32;
    var param_383: vec2<f32>;
    var grid_3: vec4<f32>;
    var tile_5: vec2<i32>;
    var clouds_3: bool;
    var blended: vec4<f32>;
    var param_384: vec2<i32>;
    var param_385: vec2<i32>;
    var param_386: vec3<f32>;
    var param_387: vec3<f32>;
    var param_388: f32;
    var param_389: vec4<f32>;
    var scattered_2: vec3<f32>;
    var transmittance_1: f32;
    var param_390: vec3<f32>;
    var param_391: vec3<f32>;
    var param_392: vec3<f32>;
    var param_393: f32;
    var param_394: i32;
    var param_395: f32;
    var param_396: vec2<i32>;
    var param_397: vec3<f32>;
    var param_398: f32;
    var clearing_1: f32;
    var smoke_1: vec4<f32>;
    var air: vec4<f32>;
    var smokeAt: f32;
    var layered: vec4<f32>;
    var weight_16: f32;
    var param_399: vec3<f32>;
    var param_400: vec3<f32>;
    var param_401: vec3<f32>;
    var param_402: f32;
    var param_403: i32;
    var param_404: f32;
    var param_405: vec2<i32>;
    var param_406: vec3<f32>;
    var param_407: f32;
    var layer_5: bool;
    var span_6: vec2<f32>;
    var param_408: vec3<f32>;
    var param_409: vec3<f32>;
    var cloud_1: vec4<f32>;
    var uv_7: vec2<f32>;
    var right_2: vec4<f32>;
    var param_410: vec2<f32>;
    var param_411: vec2<i32>;
    var down_2: vec4<f32>;
    var param_412: vec2<f32>;
    var param_413: vec2<i32>;
    var param_414: vec2<f32>;
    var param_415: vec3<f32>;
    var param_416: vec3<f32>;
    var param_417: vec3<f32>;
    var param_418: vec2<f32>;
    var param_419: vec3<f32>;
    var param_420: vec3<f32>;
    var param_421: vec2<f32>;
    var param_422: f32;
    var glow_3: vec3<f32>;
    var pixelAngle_1: f32;
    var flakes: vec4<f32>;
    var param_423: vec3<f32>;
    var param_424: vec3<f32>;
    var param_425: f32;
    var param_426: f32;
    var param_427: vec3<f32>;
    var param_428: vec2<i32>;
    var param_429: bool;
    var param_430: f32;
    var param_431: f32;
    var param_432: f32;
    var param_433: vec3<f32>;
    var radiance_1: vec3<f32>;
    var nearer: vec3<f32>;
    var open_2: f32;
    var coverage_1: f32;
    var display: vec3<f32>;
    var param_434: vec3<f32>;
    var param_435: f32;
    var param_436: vec3<f32>;
    var param_437: f32;
    var added: vec3<f32>;
    var param_438: vec3<f32>;
    var veil: f32;
    var phi_9710_: bool;
    var phi_9794_: bool;
    var phi_9815_: bool;
    var phi_9901_: bool;
    var phi_10018_: bool;
    var phi_10019_: bool;

    airStep = 0f;
    let _e414 = textureDimensions(sceneDepthTexture, 0i);
    size_11 = vec2<i32>(_e414);
    let _e419 = unnamed_1.fogData[52i][3u];
    if (i32(_e419) == 1i) {
        let _e422 = gl_FragCoord_1;
        local_70 = (vec2(2i) * vec2<i32>(_e422.xy));
    } else {
        let _e427 = gl_FragCoord_1;
        local_70 = vec2<i32>(_e427.xy);
    }
    let _e430 = local_70;
    let _e431 = size_11;
    texel_8 = min(_e430, (_e431 - vec2(1i)));
    let _e438 = unnamed_1.fogData[52i][3u];
    if (i32(_e438) == 1i) {
        let _e441 = texel_8;
        local_71 = (vec2<f32>(_e441) + vec2(1f));
    } else {
        let _e445 = gl_FragCoord_1;
        local_71 = _e445.xy;
    }
    let _e447 = local_71;
    position_2 = _e447;
    let _e448 = position_2;
    param_379 = _e448;
    let _e449 = size_11;
    param_380 = _e449;
    let _e450 = ndcAt_u0028_vf2_u003b_vi2_u003b((&param_379), (&param_380));
    ndc_1 = _e450;
    let _e451 = texel_8;
    let _e452 = textureLoad(sceneDepthTexture, _e451, 0i);
    d_6 = _e452.x;
    let _e454 = d_6;
    sky_1 = (_e454 <= 0f);
    let _e458 = unnamed_1.fogMatrices[0i];
    let _e459 = ndc_1;
    let _e460 = d_6;
    hit_1 = (_e458 * vec4<f32>(_e459.x, _e459.y, _e460, 1f));
    let _e467 = unnamed_1.fogData[0i];
    eye_13 = _e467.xyz;
    let _e471 = unnamed_1.fogData[1i];
    param_381 = _e471.xyz;
    param_382 = vec3<f32>(0f, 0f, 0f);
    let _e473 = unitOr_u0028_vf3_u003b_vf3_u003b((&param_381), (&param_382));
    l_5 = _e473;
    let _e474 = l_5;
    let _e475 = l_5;
    if (dot(_e474, _e475) > 0f) {
        let _e481 = unnamed_1.fogData[4i][0u];
        local_72 = _e481;
    } else {
        local_72 = 0f;
    }
    let _e482 = local_72;
    sunScale = _e482;
    let _e483 = hit_1;
    let _e486 = hit_1[3u];
    let _e489 = eye_13;
    path_1 = ((_e483.xyz / vec3(_e486)) - _e489);
    let _e491 = path_1;
    dist_2 = length(_e491);
    let _e493 = dist_2;
    let _e495 = !((_e493 > 0.00001f));
    phi_9710_ = _e495;
    if !(_e495) {
        let _e497 = dist_2;
        phi_9710_ = !((_e497 < 1000000000000000000000000000000f));
    }
    let _e501 = phi_9710_;
    if _e501 {
        pixel = vec4<f32>(0f, 0f, 0f, 1f);
        return;
    }
    let _e502 = path_1;
    let _e503 = dist_2;
    ray_22 = (_e502 / vec3(_e503));
    let _e509 = unnamed_1.fogData[0i][3u];
    time_4 = _e509;
    let _e510 = dist_2;
    let _e514 = unnamed_1.fogData[3i][3u];
    limit_9 = min(_e510, _e514);
    let _e519 = unnamed_1.fogData[4i][2u];
    steps_2 = max(i32(_e519), 1i);
    let _e522 = gl_FragCoord_1;
    rows_1 = _e522.xy;
    let _e527 = unnamed_1.fogData[52i][3u];
    if (i32(_e527) == 1i) {
        let _e531 = size_11[1u];
        local_73 = ((_e531 + 1i) / 2i);
    } else {
        let _e535 = size_11[1u];
        local_73 = _e535;
    }
    let _e536 = local_73;
    let _e539 = rows_1[1u];
    rows_1[1u] = (f32(_e536) - _e539);
    let _e542 = rows_1;
    param_383 = _e542;
    let _e543 = dither_u0028_vf2_u003b((&param_383));
    let _e547 = unnamed_1.fogData[52i][3u];
    offset_4 = fract((_e543 + fract(_e547)));
    let _e553 = unnamed.localLights[1i];
    grid_3 = _e553;
    let _e554 = ndc_1;
    let _e558 = grid_3;
    let _e562 = grid_3;
    tile_5 = vec2<i32>(clamp(floor((((_e554 * 0.5f) + vec2(0.5f)) * _e558.xy)), vec2<f32>(0f, 0f), max((_e562.xy - vec2(1f)), vec2<f32>(0f, 0f))));
    let _e572 = unnamed_1.fogData[6i][1u];
    let _e573 = (_e572 > 0f);
    phi_9794_ = _e573;
    if _e573 {
        let _e577 = unnamed_1.fogData[7i][3u];
        phi_9794_ = (_e577 > 0f);
    }
    let _e580 = phi_9794_;
    clouds_3 = _e580;
    blended = vec4<f32>(0f, 0f, 0f, 0f);
    let _e584 = unnamed_1.fogData[52i][3u];
    let _e586 = (i32(_e584) == 2i);
    phi_9815_ = _e586;
    if _e586 {
        let _e587 = texel_8;
        param_384 = _e587;
        let _e588 = size_11;
        param_385 = _e588;
        let _e589 = eye_13;
        param_386 = _e589;
        let _e590 = ray_22;
        param_387 = _e590;
        let _e591 = limit_9;
        param_388 = _e591;
        let _e592 = blendMarched_u0028_vi2_u003b_vi2_u003b_vf3_u003b_vf3_u003b_f1_u003b_vf4_u003b((&param_384), (&param_385), (&param_386), (&param_387), (&param_388), (&param_389));
        let _e593 = param_389;
        blended = _e593;
        phi_9815_ = _e592;
    }
    let _e595 = phi_9815_;
    if _e595 {
        let _e596 = blended;
        scattered_2 = _e596.xyz;
        let _e599 = blended[3u];
        transmittance_1 = _e599;
    } else {
        let _e600 = eye_13;
        param_390 = _e600;
        let _e601 = ray_22;
        param_391 = _e601;
        let _e602 = l_5;
        param_392 = _e602;
        let _e603 = limit_9;
        param_393 = _e603;
        let _e604 = steps_2;
        param_394 = _e604;
        let _e605 = offset_4;
        param_395 = _e605;
        let _e606 = tile_5;
        param_396 = _e606;
        march_u0028_vf3_u003b_vf3_u003b_vf3_u003b_f1_u003b_i1_u003b_f1_u003b_vi2_u003b_vf3_u003b_f1_u003b((&param_390), (&param_391), (&param_392), (&param_393), (&param_394), (&param_395), (&param_396), (&param_397), (&param_398));
        let _e607 = param_397;
        scattered_2 = _e607;
        let _e608 = param_398;
        transmittance_1 = _e608;
    }
    let _e612 = unnamed_1.fogData[52i][3u];
    if (i32(_e612) == 1i) {
        let _e615 = scattered_2;
        let _e618 = clamp(_e615, vec3(0f), vec3(65504f));
        let _e619 = transmittance_1;
        pixel = vec4<f32>(_e618.x, _e618.y, _e618.z, _e619);
        return;
    }
    let _e624 = transmittance_1;
    clearing_1 = _e624;
    smoke_1 = vec4<f32>(0f, 0f, 0f, 0f);
    air = vec4<f32>(0f, 0f, 0f, 1f);
    let _e625 = dist_2;
    smokeAt = _e625;
    let _e629 = unnamed_1.fogData[48i][3u];
    if (i32(_e629) > 0i) {
        let _e632 = texel_8;
        let _e633 = textureLoad(resolvedSmokeTexture, _e632, 0i);
        smoke_1 = _e633;
        let _e635 = smoke_1[3u];
        smoke_1[3u] = clamp(_e635, 0f, 1f);
        let _e638 = scattered_2;
        let _e639 = transmittance_1;
        air = vec4<f32>(_e638.x, _e638.y, _e638.z, _e639);
        let _e645 = smoke_1[3u];
        let _e646 = (_e645 > 0f);
        phi_9901_ = _e646;
        if !(_e646) {
            let _e648 = smoke_1;
            phi_9901_ = any((_e648.xyz > vec3<f32>(0f, 0f, 0f)));
        }
        let _e653 = phi_9901_;
        if _e653 {
            let _e654 = texel_8;
            let _e655 = textureLoad(accumulationLayerTexture, _e654, 0i);
            layered = _e655;
            let _e659 = unnamed_1.fogData[48i][3u];
            let _e664 = layered[((i32(_e659) - 1i) / 4i)];
            weight_16 = _e664;
            let _e665 = weight_16;
            if (_e665 > 0.0001f) {
                let _e670 = unnamed_1.fogData[48i][3u];
                let _e675 = layered[((i32(_e670) - 1i) & 3i)];
                let _e676 = weight_16;
                let _e678 = dist_2;
                smokeAt = clamp((_e675 / _e676), 0.001f, _e678);
            }
            let _e680 = smokeAt;
            let _e681 = limit_9;
            if (_e680 < _e681) {
                let _e683 = steps_2;
                let _e686 = eye_13;
                param_399 = _e686;
                let _e687 = ray_22;
                param_400 = _e687;
                let _e688 = l_5;
                param_401 = _e688;
                let _e689 = smokeAt;
                param_402 = _e689;
                param_403 = clamp((_e683 / 3i), 1i, 16i);
                let _e690 = offset_4;
                param_404 = _e690;
                let _e691 = tile_5;
                param_405 = _e691;
                march_u0028_vf3_u003b_vf3_u003b_vf3_u003b_f1_u003b_i1_u003b_f1_u003b_vi2_u003b_vf3_u003b_f1_u003b((&param_399), (&param_400), (&param_401), (&param_402), (&param_403), (&param_404), (&param_405), (&param_406), (&param_407));
                let _e692 = param_406;
                air[0u] = _e692.x;
                air[1u] = _e692.y;
                air[2u] = _e692.z;
                let _e699 = param_407;
                air[3u] = _e699;
            }
        }
    }
    let _e704 = unnamed_1.fogData[6i][1u];
    layer_5 = (_e704 > 0f);
    if NO_CLOUD_SHADOWS {
        layer_5 = false;
    }
    let _e706 = layer_5;
    if _e706 {
        let _e707 = eye_13;
        param_408 = _e707;
        let _e708 = ray_22;
        param_409 = _e708;
        let _e709 = cloudSpan_u0028_vf3_u003b_vf3_u003b((&param_408), (&param_409));
        span_6 = _e709;
        let _e710 = sky_1;
        if !(_e710) {
            let _e713 = span_6[1u];
            let _e714 = dist_2;
            span_6[1u] = min(_e713, _e714);
        }
        let _e718 = span_6[1u];
        let _e720 = span_6[0u];
        if (_e718 > _e720) {
            cloud_1 = vec4<f32>(0f, 0f, 0f, -1f);
            let _e725 = unnamed_1.fogData[49i][3u];
            let _e726 = (_e725 > 0.5f);
            phi_10019_ = _e726;
            if _e726 {
                let _e727 = sky_1;
                phi_10018_ = _e727;
                if !(_e727) {
                    let _e729 = dist_2;
                    let _e731 = span_6[1u];
                    phi_10018_ = (_e729 > _e731);
                }
                let _e734 = phi_10018_;
                phi_10019_ = _e734;
            }
            let _e736 = phi_10019_;
            if _e736 {
                let _e737 = gl_FragCoord_1;
                let _e739 = size_11;
                uv_7 = (_e737.xy / vec2<f32>(_e739));
                let _e745 = unnamed_1.fogData[50i][2u];
                if (_e745 > 0f) {
                    let _e749 = unnamed_1.fogMatrices[0i];
                    let _e750 = gl_FragCoord_1;
                    param_410 = (_e750.xy + vec2<f32>(1f, 0f));
                    let _e753 = size_11;
                    param_411 = _e753;
                    let _e754 = ndcAt_u0028_vf2_u003b_vi2_u003b((&param_410), (&param_411));
                    let _e755 = d_6;
                    right_2 = (_e749 * vec4<f32>(_e754.x, _e754.y, _e755, 1f));
                    let _e762 = unnamed_1.fogMatrices[0i];
                    let _e763 = gl_FragCoord_1;
                    param_412 = (_e763.xy + vec2<f32>(0f, 1f));
                    let _e766 = size_11;
                    param_413 = _e766;
                    let _e767 = ndcAt_u0028_vf2_u003b_vi2_u003b((&param_412), (&param_413));
                    let _e768 = d_6;
                    down_2 = (_e762 * vec4<f32>(_e767.x, _e767.y, _e768, 1f));
                    let _e773 = right_2;
                    let _e776 = right_2[3u];
                    let _e779 = eye_13;
                    let _e782 = ray_22;
                    let _e785 = size_11[0u];
                    let _e788 = down_2;
                    let _e791 = down_2[3u];
                    let _e794 = eye_13;
                    let _e797 = ray_22;
                    let _e800 = size_11[1u];
                    let _e803 = uv_7;
                    param_414 = _e803;
                    let _e804 = ray_22;
                    param_415 = _e804;
                    param_416 = ((normalize(((_e773.xyz / vec3(_e776)) - _e779)) - _e782) * f32(_e785));
                    param_417 = ((normalize(((_e788.xyz / vec3(_e791)) - _e794)) - _e797) * f32(_e800));
                    let _e805 = cloudStrokes_u0028_vf2_u003b_vf3_u003b_vf3_u003b_vf3_u003b((&param_414), (&param_415), (&param_416), (&param_417));
                    cloud_1 = _e805;
                } else {
                    let _e806 = uv_7;
                    param_418 = _e806;
                    let _e807 = cloudPicture_u0028_vf2_u003b((&param_418));
                    cloud_1 = _e807;
                }
            }
            let _e809 = cloud_1[3u];
            if (_e809 < 0f) {
                let _e811 = eye_13;
                param_419 = _e811;
                let _e812 = ray_22;
                param_420 = _e812;
                let _e813 = span_6;
                param_421 = _e813;
                let _e814 = offset_4;
                param_422 = _e814;
                let _e815 = marchClouds_u0028_vf3_u003b_vf3_u003b_vf2_u003b_f1_u003b((&param_419), (&param_420), (&param_421), (&param_422));
                cloud_1 = _e815;
            }
            let _e816 = transmittance_1;
            let _e817 = cloud_1;
            let _e820 = scattered_2;
            scattered_2 = (_e820 + (_e817.xyz * _e816));
            let _e823 = cloud_1[3u];
            let _e824 = transmittance_1;
            transmittance_1 = (_e824 * _e823);
            let _e826 = smokeAt;
            let _e828 = span_6[1u];
            if (_e826 > _e828) {
                let _e830 = air;
                let _e833 = air[3u];
                let _e834 = cloud_1;
                let _e837 = (_e830.xyz + (_e834.xyz * _e833));
                let _e839 = air[3u];
                let _e841 = cloud_1[3u];
                air = vec4<f32>(_e837.x, _e837.y, _e837.z, (_e839 * _e841));
            }
        }
    }
    glow_3 = vec3<f32>(0f, 0f, 0f);
    let _e850 = unnamed.weatherData[21i][0u];
    let _e854 = unnamed.weatherData[21i][1u];
    if ((_e850 + _e854) > 0f) {
        let _e860 = unnamed_1.fogMatrices[0i][0];
        let _e865 = size_11[0u];
        let _e868 = hit_1[3u];
        let _e870 = dist_2;
        pixelAngle_1 = ((2f * length(_e860.xyz)) / (f32(_e865) * max((abs(_e868) * _e870), 0.00000000000000000001f)));
        let _e875 = eye_13;
        param_423 = _e875;
        let _e876 = ray_22;
        param_424 = _e876;
        let _e877 = dist_2;
        param_425 = _e877;
        let _e878 = time_4;
        param_426 = _e878;
        let _e879 = l_5;
        param_427 = _e879;
        let _e880 = tile_5;
        param_428 = _e880;
        let _e881 = clouds_3;
        param_429 = _e881;
        let _e882 = clearing_1;
        param_430 = _e882;
        let _e883 = limit_9;
        param_431 = _e883;
        let _e884 = pixelAngle_1;
        param_432 = _e884;
        let _e885 = precipitation_u0028_vf3_u003b_vf3_u003b_f1_u003b_f1_u003b_vf3_u003b_vi2_u003b_b1_u003b_f1_u003b_f1_u003b_f1_u003b_vf3_u003b((&param_423), (&param_424), (&param_425), (&param_426), (&param_427), (&param_428), (&param_429), (&param_430), (&param_431), (&param_432), (&param_433));
        let _e886 = param_433;
        glow_3 = _e886;
        flakes = _e885;
        let _e887 = scattered_2;
        let _e889 = flakes[3u];
        let _e892 = flakes;
        scattered_2 = ((_e887 * (1f - _e889)) + _e892.xyz);
        let _e896 = flakes[3u];
        let _e898 = transmittance_1;
        transmittance_1 = (_e898 * (1f - _e896));
        let _e900 = air;
        let _e903 = flakes[3u];
        let _e906 = flakes;
        let _e908 = ((_e900.xyz * (1f - _e903)) + _e906.xyz);
        let _e910 = air[3u];
        let _e912 = flakes[3u];
        air = vec4<f32>(_e908.x, _e908.y, _e908.z, (_e910 * (1f - _e912)));
        let _e922 = unnamed_1.fogData[1i][3u];
        let _e923 = glow_3;
        glow_3 = (_e923 * _e922);
    }
    let _e925 = scattered_2;
    let _e929 = unnamed_1.fogData[1i][3u];
    radiance_1 = (_e925 * _e929);
    let _e931 = air;
    let _e936 = unnamed_1.fogData[1i][3u];
    nearer = (_e931.xyz * _e936);
    let _e939 = smoke_1[3u];
    open_2 = (1f - _e939);
    let _e944 = unnamed_1.fogData[4i][3u];
    if (_e944 > 0.5f) {
        let _e946 = radiance_1;
        let _e947 = open_2;
        let _e949 = nearer;
        let _e951 = smoke_1[3u];
        let _e954 = smoke_1;
        let _e957 = air[3u];
        let _e960 = glow_3;
        let _e964 = clamp(((((_e946 * _e947) + (_e949 * _e951)) + (_e954.xyz * _e957)) + _e960), vec3(0f), vec3(65504f));
        let _e965 = transmittance_1;
        let _e966 = open_2;
        pixel = vec4<f32>(_e964.x, _e964.y, _e964.z, (_e965 * _e966));
        return;
    }
    let _e972 = transmittance_1;
    coverage_1 = (1f - _e972);
    let _e974 = radiance_1;
    param_434 = _e974;
    let _e975 = coverage_1;
    param_435 = _e975;
    let _e976 = fogDisplay_u0028_vf3_u003b_f1_u003b((&param_434), (&param_435));
    display = _e976;
    let _e977 = display;
    let _e978 = offset_4;
    let _e981 = coverage_1;
    display = max((_e977 + vec3((((_e978 - 0.5f) / 255f) * _e981))), vec3(0f));
    let _e990 = unnamed_1.fogData[48i][3u];
    if (i32(_e990) > 0i) {
        let _e993 = display;
        let _e994 = open_2;
        let _e997 = air[3u];
        let _e999 = nearer;
        param_436 = _e999;
        param_437 = (1f - _e997);
        let _e1000 = fogDisplay_u0028_vf3_u003b_f1_u003b((&param_436), (&param_437));
        let _e1002 = smoke_1[3u];
        let _e1005 = smoke_1;
        let _e1008 = air[3u];
        display = (((_e993 * _e994) + (_e1000 * _e1002)) + (_e1005.xyz * _e1008));
    }
    let _e1011 = glow_3;
    param_438 = _e1011;
    let _e1012 = linearToSrgb_u0028_vf3_u003b((&param_438));
    added = (_e1012 * 0.5f);
    let _e1015 = added[0u];
    let _e1017 = added[1u];
    let _e1019 = added[2u];
    veil = min(_e1015, min(_e1017, _e1019));
    let _e1022 = display;
    let _e1023 = veil;
    let _e1026 = added;
    let _e1027 = ((_e1022 * (1f - _e1023)) + _e1026);
    let _e1028 = transmittance_1;
    let _e1029 = open_2;
    let _e1031 = veil;
    pixel = vec4<f32>(_e1027.x, _e1027.y, _e1027.z, ((_e1028 * _e1029) * (1f - _e1031)));
    return;
}

@fragment
fn main(@builtin(position) gl_FragCoord: vec4<f32>) -> @location(0) vec4<f32> {
    gl_FragCoord_1 = gl_FragCoord;
    main_1();
    let _e3 = pixel;
    return _e3;
}
