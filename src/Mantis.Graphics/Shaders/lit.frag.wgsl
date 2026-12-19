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
    weatherData: array<vec4<f32>, 20>,
    reflectionMatrices: array<mat4x4<f32>, 4>,
    reflectionData: array<vec4<f32>, 12>,
}

@id(1) override NO_CONTACT_SHADOWS: bool = false;
@id(2) override NO_CLOUD_SHADOWS: bool = false;
@id(0) override NO_CASCADES: bool = false;
@id(3) override NO_WEATHER: bool = false;
@id(9) override NO_DEBUG_VIEWS: bool = false;
@id(5) override NO_SCREEN_REFLECTIONS: bool = false;
@id(6) override NO_SCREEN_OCCLUSION: bool = false;
@id(7) override NO_PROBES: bool = false;
@id(4) override NO_LOCAL_LIGHTS: bool = false;
@id(8) override NO_TRANSMISSION: bool = false;

@group(2) @binding(2)
var shadowMapTexture: texture_2d<f32>;
@group(2) @binding(3)
var shadowMapSampler: sampler;
@group(3) @binding(0)
var<uniform> unnamed: LocalLighting;
var<private> camera_1: vec4<f32>;
@group(2) @binding(10)
var sceneDepthTexture: texture_2d<f32>;
@group(2) @binding(11)
var sceneDepthSampler: sampler;
var<private> screenPosition_1: vec4<f32>;
var<private> world_1: vec3<f32>;
var<private> sun_1: vec4<f32>;
var<private> shadowCoord_1: vec3<f32>;
var<private> fog_1: vec4<f32>;
@group(2) @binding(8)
var localLightDataTexture: texture_2d<f32>;
@group(2) @binding(9)
var localLightDataSampler: sampler;
@group(2) @binding(4)
var localShadowMapTexture: texture_2d<f32>;
@group(2) @binding(5)
var localShadowMapSampler: sampler;
var<private> surfaceNormal_1: vec3<f32>;
var<private> surfaceMode_1: vec4<f32>;
var<private> coord_1: vec2<f32>;
var<private> emissionNormal_1: vec4<f32>;
@group(2) @binding(6)
var environmentMapTexture: texture_2d<f32>;
@group(2) @binding(7)
var environmentMapSampler: sampler;
@group(2) @binding(16)
var previousDepthTexture: texture_2d<f32>;
@group(2) @binding(17)
var previousDepthSampler: sampler;
@group(2) @binding(14)
var reflectionHistoryTexture: texture_2d<f32>;
@group(2) @binding(15)
var reflectionHistorySampler: sampler;
@group(2) @binding(12)
var ambientOcclusionTexture: texture_2d<f32>;
@group(2) @binding(13)
var ambientOcclusionSampler: sampler;
var<private> gl_FragCoord_1: vec4<f32>;
var<private> baseFactor_1: vec4<f32>;
var<private> albedo_1: vec4<f32>;
var<private> metalRoughOcclusion_1: vec4<f32>;
var<private> mapRegion_1: vec4<f32>;
@group(2) @binding(0)
var atlasTexture: texture_2d<f32>;
@group(2) @binding(1)
var atlasSampler: sampler;
var<private> pixel: vec4<f32>;
var<private> pointSource_1: vec4<f32>;

fn hazeColor_u0028_f1_u003b(light: ptr<function, f32>) -> vec3<f32> {
    var away: f32;
    var local: f32;

    let _e369 = sun_1;
    let _e371 = sun_1;
    if (dot(_e369.xyz, _e371.xyz) > 0.00000000000000000001f) {
        let _e375 = (*light);
        local = (0.74f * (1f - pow(_e375, 4f)));
    } else {
        local = 0f;
    }
    let _e379 = local;
    away = _e379;
    let _e380 = fog_1;
    let _e382 = away;
    return mix(_e380.xyz, vec3<f32>(0.53f, 0.645f, 0.728f), vec3(_e382));
}

fn hash21_u0028_vf2_u003b(p: ptr<function, vec2<f32>>) -> f32 {
    var a: vec3<f32>;

    let _e368 = (*p);
    a = fract((_e368.xyx * vec3<f32>(0.1031f, 0.103f, 0.0973f)));
    let _e372 = a;
    let _e373 = a;
    let _e378 = a;
    a = (_e378 + vec3(dot(_e372, (_e373.yzx + vec3(33.33f)))));
    let _e382 = a[0u];
    let _e384 = a[1u];
    let _e387 = a[2u];
    return fract(((_e382 + _e384) * _e387));
}

fn noise2_u0028_vf2_u003b(p_1: ptr<function, vec2<f32>>) -> f32 {
    var q: vec2<f32>;
    var f: vec2<f32>;
    var param: vec2<f32>;
    var param_1: vec2<f32>;
    var param_2: vec2<f32>;
    var param_3: vec2<f32>;

    let _e373 = (*p_1);
    q = floor(_e373);
    let _e375 = (*p_1);
    f = fract(_e375);
    let _e377 = f;
    let _e378 = f;
    let _e380 = f;
    f = ((_e377 * _e378) * (vec2(3f) - (_e380 * 2f)));
    let _e385 = q;
    param = _e385;
    let _e386 = hash21_u0028_vf2_u003b((&param));
    let _e387 = q;
    param_1 = (_e387 + vec2<f32>(1f, 0f));
    let _e389 = hash21_u0028_vf2_u003b((&param_1));
    let _e391 = f[0u];
    let _e393 = q;
    param_2 = (_e393 + vec2<f32>(0f, 1f));
    let _e395 = hash21_u0028_vf2_u003b((&param_2));
    let _e396 = q;
    param_3 = (_e396 + vec2<f32>(1f, 1f));
    let _e398 = hash21_u0028_vf2_u003b((&param_3));
    let _e400 = f[0u];
    let _e403 = f[1u];
    return mix(mix(_e386, _e389, _e391), mix(_e395, _e398, _e400), _e403);
}

fn srgbToLinear_u0028_vf3_u003b(c: ptr<function, vec3<f32>>) -> vec3<f32> {
    let _e367 = (*c);
    let _e373 = (*c);
    let _e376 = (*c);
    return select(pow(((_e367 + vec3(0.055f)) / vec3(1.055f)), vec3<f32>(2.4f, 2.4f, 2.4f)), (_e373 / vec3(12.92f)), (_e376 <= vec3<f32>(0.04045f, 0.04045f, 0.04045f)));
}

fn contactShadow_u0028_vf3_u003b_vf3_u003b_vf3_u003b(p_2: ptr<function, vec3<f32>>, n: ptr<function, vec3<f32>>, l: ptr<function, vec3<f32>>) -> f32 {
    var reach: f32;
    var start: vec3<f32>;
    var k: i32;
    var q_1: vec3<f32>;
    var clip: vec4<f32>;
    var ndc: vec3<f32>;
    var uv: vec2<f32>;
    var d: f32;
    var hit: vec4<f32>;
    var gap: f32;
    var phi_876_: bool;
    var phi_941_: bool;
    var phi_948_: bool;

    let _e381 = unnamed.cascadeSettings[2u];
    reach = _e381;
    let _e382 = reach;
    let _e384 = (NO_CONTACT_SHADOWS || (_e382 <= 0f));
    phi_876_ = _e384;
    if !(_e384) {
        let _e386 = (*n);
        let _e387 = (*l);
        phi_876_ = (dot(_e386, _e387) <= 0f);
    }
    let _e391 = phi_876_;
    if _e391 {
        return 1f;
    }
    let _e392 = (*p_2);
    let _e393 = (*n);
    let _e394 = reach;
    start = (_e392 + (_e393 * (0.02f * _e394)));
    k = 1i;
    loop {
        let _e398 = k;
        if (_e398 <= 8i) {
            let _e400 = start;
            let _e401 = (*l);
            let _e402 = reach;
            let _e403 = k;
            q_1 = (_e400 + (_e401 * ((_e402 * f32(_e403)) / 8f)));
            let _e410 = unnamed.cameraViewProjection;
            let _e411 = q_1;
            clip = (_e410 * vec4<f32>(_e411.x, _e411.y, _e411.z, 1f));
            let _e418 = clip[3u];
            if (_e418 <= 0f) {
                break;
            }
            let _e420 = clip;
            let _e423 = clip[3u];
            ndc = (_e420.xyz / vec3(_e423));
            let _e426 = ndc;
            let _e430 = any((abs(_e426.xy) > vec2<f32>(1f, 1f)));
            phi_941_ = _e430;
            if !(_e430) {
                let _e433 = ndc[2u];
                phi_941_ = (_e433 < 0f);
            }
            let _e436 = phi_941_;
            phi_948_ = _e436;
            if !(_e436) {
                let _e439 = ndc[2u];
                phi_948_ = (_e439 > 1f);
            }
            let _e442 = phi_948_;
            if _e442 {
                break;
            }
            let _e443 = ndc;
            uv = ((_e443.xy * 0.5f) + vec2(0.5f));
            let _e449 = uv[1u];
            uv[1u] = (1f - _e449);
            let _e452 = uv;
            let _e453 = textureSampleLevel(sceneDepthTexture, sceneDepthSampler, _e452, 0f);
            d = _e453.x;
            let _e455 = d;
            let _e457 = ndc[2u];
            if (_e455 >= _e457) {
                continue;
            }
            let _e460 = unnamed.cameraInverse;
            let _e461 = ndc;
            let _e462 = _e461.xy;
            let _e463 = d;
            hit = (_e460 * vec4<f32>(_e462.x, _e462.y, _e463, 1f));
            let _e469 = hit[3u];
            let _e470 = hit;
            let _e473 = (_e470.xyz / vec3(_e469));
            hit[0u] = _e473.x;
            hit[1u] = _e473.y;
            hit[2u] = _e473.z;
            let _e480 = camera_1;
            let _e482 = q_1;
            let _e484 = camera_1;
            let _e486 = hit;
            gap = (distance(_e480.xyz, _e482) - distance(_e484.xyz, _e486.xyz));
            let _e490 = gap;
            let _e491 = reach;
            let _e494 = gap;
            let _e495 = reach;
            if ((_e490 > (0.01f * _e491)) && (_e494 < _e495)) {
                let _e498 = k;
                return (f32((_e498 - 1i)) / 8f);
            }
            continue;
        } else {
            break;
        }
        continuing {
            let _e502 = k;
            k = (_e502 + 1i);
        }
    }
    return 1f;
}

fn cascadeVisibility_u0028_i1_u003b_vf3_u003b_vf3_u003b_vf3_u003b_vf3_u003b(i: ptr<function, i32>, p_3: ptr<function, vec3<f32>>, n_1: ptr<function, vec3<f32>>, dpdx_: ptr<function, vec3<f32>>, dpdy_: ptr<function, vec3<f32>>) -> f32 {
    var texel: f32;
    var count: f32;
    var size: f32;
    var radius: f32;
    var m: mat4x4<f32>;
    var c_1: vec4<f32>;
    var ex: vec3<f32>;
    var ey: vec3<f32>;
    var ux: vec2<f32>;
    var uy: vec2<f32>;
    var uv_1: vec2<f32>;
    var det: f32;
    var slope: vec2<f32>;
    var local_1: vec2<f32>;
    var limit: f32;
    var z: f32;
    var lo: vec2<f32>;
    var hi: vec2<f32>;
    var v: f32;
    var k_1: i32;
    var offset: vec2<f32>;
    var indexable: array<vec2<f32>, 12>;
    var q_2: vec2<f32>;
    var plane: f32;

    let _e395 = (*i);
    let _e398 = unnamed.cascadeTexels[_e395];
    texel = _e398;
    let _e401 = unnamed.cascadeView[3u];
    count = _e401;
    let _e402 = textureDimensions(shadowMapTexture, 0i);
    size = f32(vec2<i32>(_e402).y);
    let _e408 = unnamed.cascadeSettings[1u];
    let _e409 = texel;
    let _e410 = size;
    let _e413 = size;
    radius = max((_e408 / (_e409 * _e410)), (1.5f / _e413));
    let _e416 = (*i);
    let _e419 = unnamed.cascadeMatrices[_e416];
    m = _e419;
    let _e420 = m;
    let _e421 = (*p_3);
    let _e422 = (*n_1);
    let _e423 = texel;
    let _e426 = (_e421 + (_e422 * (1.4f * _e423)));
    c_1 = (_e420 * vec4<f32>(_e426.x, _e426.y, _e426.z, 1f));
    let _e432 = m;
    let _e433 = (*dpdx_);
    ex = (_e432 * vec4<f32>(_e433.x, _e433.y, _e433.z, 0f)).xyz;
    let _e440 = m;
    let _e441 = (*dpdy_);
    ey = (_e440 * vec4<f32>(_e441.x, _e441.y, _e441.z, 0f)).xyz;
    let _e448 = ex;
    ux = (_e448.xy * 0.5f);
    let _e451 = ey;
    uy = (_e451.xy * 0.5f);
    let _e454 = c_1;
    uv_1 = ((_e454.xy * 0.5f) + vec2(0.5f));
    let _e460 = uv_1[1u];
    uv_1[1u] = (1f - _e460);
    let _e464 = ux[1u];
    ux[1u] = -(_e464);
    let _e468 = uy[1u];
    uy[1u] = -(_e468);
    let _e472 = ux[0u];
    let _e474 = uy[1u];
    let _e477 = ux[1u];
    let _e479 = uy[0u];
    det = ((_e472 * _e474) - (_e477 * _e479));
    let _e482 = det;
    if (abs(_e482) > 0.00000000000001f) {
        let _e486 = ex[2u];
        let _e488 = uy[1u];
        let _e491 = ey[2u];
        let _e493 = ux[1u];
        let _e497 = ey[2u];
        let _e499 = ux[0u];
        let _e502 = ex[2u];
        let _e504 = uy[0u];
        let _e508 = det;
        local_1 = (vec2<f32>(((_e486 * _e488) - (_e491 * _e493)), ((_e497 * _e499) - (_e502 * _e504))) / vec2(_e508));
    } else {
        local_1 = vec2<f32>(0f, 0f);
    }
    let _e511 = local_1;
    slope = _e511;
    let _e512 = radius;
    let _e514 = texel;
    let _e516 = size;
    let _e518 = (*i);
    let _e521 = unnamed.cascadeDepths[_e518];
    limit = ((((4f * _e512) * _e514) * _e516) / _e521);
    let _e524 = c_1[2u];
    let _e525 = texel;
    let _e527 = (*i);
    let _e530 = unnamed.cascadeDepths[_e527];
    let _e533 = slope;
    let _e535 = size;
    let _e537 = limit;
    z = ((_e524 - ((0.6f * _e525) / _e530)) - min((length(_e533) / _e535), _e537));
    let _e540 = size;
    lo = vec2((0.5f / _e540));
    let _e543 = lo;
    hi = (vec2<f32>(1f, 1f) - _e543);
    v = 0f;
    k_1 = 0i;
    loop {
        let _e545 = k_1;
        if (_e545 < 12i) {
            let _e547 = k_1;
            indexable = array<vec2<f32>, 12>(vec2<f32>(-0.326f, -0.406f), vec2<f32>(-0.84f, -0.074f), vec2<f32>(-0.696f, 0.457f), vec2<f32>(-0.203f, 0.621f), vec2<f32>(0.962f, -0.195f), vec2<f32>(0.473f, -0.48f), vec2<f32>(0.519f, 0.767f), vec2<f32>(0.185f, -0.893f), vec2<f32>(0.507f, 0.064f), vec2<f32>(0.896f, 0.412f), vec2<f32>(-0.322f, -0.933f), vec2<f32>(-0.792f, -0.598f));
            let _e549 = indexable[_e547];
            let _e550 = radius;
            offset = (_e549 * _e550);
            let _e552 = uv_1;
            let _e553 = offset;
            let _e555 = lo;
            let _e556 = hi;
            q_2 = clamp((_e552 + _e553), _e555, _e556);
            let _e558 = z;
            let _e559 = slope;
            let _e560 = offset;
            let _e562 = limit;
            let _e564 = limit;
            plane = (_e558 + clamp(dot(_e559, _e560), -(_e562), _e564));
            let _e567 = plane;
            let _e568 = (*i);
            let _e571 = q_2[0u];
            let _e573 = count;
            let _e576 = q_2[1u];
            let _e578 = textureSampleLevel(shadowMapTexture, shadowMapSampler, vec2<f32>(((f32(_e568) + _e571) / _e573), _e576), 0f);
            let _e581 = v;
            v = (_e581 + step(_e567, _e578.x));
            continue;
        } else {
            break;
        }
        continuing {
            let _e583 = k_1;
            k_1 = (_e583 + 1i);
        }
    }
    let _e585 = v;
    return (_e585 / 12f);
}

fn cascadedVisibility_u0028_vf3_u003b_vf3_u003b_vf3_u003b_vf3_u003b(p_4: ptr<function, vec3<f32>>, n_2: ptr<function, vec3<f32>>, dpdx_1: ptr<function, vec3<f32>>, dpdy_1: ptr<function, vec3<f32>>) -> f32 {
    var depth: f32;
    var count_1: i32;
    var previous: f32;
    var i_1: i32;
    var split: f32;
    var v_1: f32;
    var param_4: i32;
    var param_5: vec3<f32>;
    var param_6: vec3<f32>;
    var param_7: vec3<f32>;
    var param_8: vec3<f32>;
    var band: f32;
    var f_1: f32;
    var local_2: f32;
    var local_3: f32;
    var param_9: i32;
    var param_10: vec3<f32>;
    var param_11: vec3<f32>;
    var param_12: vec3<f32>;
    var param_13: vec3<f32>;

    let _e390 = (*p_4);
    let _e391 = camera_1;
    let _e395 = unnamed.cascadeView;
    depth = dot((_e390 - _e391.xyz), _e395.xyz);
    let _e400 = unnamed.cascadeView[3u];
    count_1 = i32(_e400);
    let _e404 = unnamed.cascadeSettings[3u];
    previous = _e404;
    i_1 = 0i;
    loop {
        let _e405 = i_1;
        if (_e405 < 4i) {
            let _e407 = i_1;
            let _e408 = count_1;
            if (_e407 >= _e408) {
                break;
            }
            let _e410 = i_1;
            let _e413 = unnamed.cascadeSplits[_e410];
            split = _e413;
            let _e414 = depth;
            let _e415 = split;
            if (_e414 <= _e415) {
                let _e417 = i_1;
                param_4 = _e417;
                let _e418 = (*p_4);
                param_5 = _e418;
                let _e419 = (*n_2);
                param_6 = _e419;
                let _e420 = (*dpdx_1);
                param_7 = _e420;
                let _e421 = (*dpdy_1);
                param_8 = _e421;
                let _e422 = cascadeVisibility_u0028_i1_u003b_vf3_u003b_vf3_u003b_vf3_u003b_vf3_u003b((&param_4), (&param_5), (&param_6), (&param_7), (&param_8));
                v_1 = _e422;
                let _e423 = split;
                let _e424 = previous;
                let _e428 = unnamed.cascadeSettings[0u];
                band = ((_e423 - _e424) * _e428);
                let _e430 = band;
                if (_e430 > 0f) {
                    let _e432 = split;
                    let _e433 = band;
                    let _e435 = split;
                    let _e436 = depth;
                    local_2 = smoothstep((_e432 - _e433), _e435, _e436);
                } else {
                    local_2 = 0f;
                }
                let _e438 = local_2;
                f_1 = _e438;
                let _e439 = f_1;
                if (_e439 > 0f) {
                    let _e441 = v_1;
                    let _e442 = i_1;
                    let _e444 = count_1;
                    if ((_e442 + 1i) < _e444) {
                        let _e446 = i_1;
                        param_9 = (_e446 + 1i);
                        let _e448 = (*p_4);
                        param_10 = _e448;
                        let _e449 = (*n_2);
                        param_11 = _e449;
                        let _e450 = (*dpdx_1);
                        param_12 = _e450;
                        let _e451 = (*dpdy_1);
                        param_13 = _e451;
                        let _e452 = cascadeVisibility_u0028_i1_u003b_vf3_u003b_vf3_u003b_vf3_u003b_vf3_u003b((&param_9), (&param_10), (&param_11), (&param_12), (&param_13));
                        local_3 = _e452;
                    } else {
                        local_3 = 1f;
                    }
                    let _e453 = local_3;
                    let _e454 = f_1;
                    v_1 = mix(_e441, _e453, _e454);
                }
                let _e456 = v_1;
                return _e456;
            }
            let _e457 = split;
            previous = _e457;
            continue;
        } else {
            break;
        }
        continuing {
            let _e458 = i_1;
            i_1 = (_e458 + 1i);
        }
    }
    return 1f;
}

fn visibility_u0028_vf3_u003b(p_5: ptr<function, vec3<f32>>) -> f32 {
    var edge: vec2<f32>;
    var fade: f32;
    var d_1: vec2<f32>;
    var z_1: f32;
    var v_2: f32;
    var a_1: vec2<f32>;
    var b: vec2<f32>;
    var phi_339_: bool;
    var phi_346_: bool;

    let _e374 = (*p_5);
    let _e376 = (*p_5);
    edge = min(_e374.xy, (vec2(1f) - _e376.xy));
    let _e382 = edge[0u];
    let _e384 = edge[1u];
    fade = smoothstep(0f, 0.065f, min(_e382, _e384));
    let _e387 = fade;
    let _e388 = (_e387 == 0f);
    phi_339_ = _e388;
    if !(_e388) {
        let _e391 = (*p_5)[2u];
        phi_339_ = (_e391 < 0f);
    }
    let _e394 = phi_339_;
    phi_346_ = _e394;
    if !(_e394) {
        let _e397 = (*p_5)[2u];
        phi_346_ = (_e397 > 1f);
    }
    let _e400 = phi_346_;
    if _e400 {
        return 1f;
    }
    let _e401 = textureDimensions(shadowMapTexture, 0i);
    d_1 = (vec2(0.78f) / vec2<f32>(vec2<i32>(_e401)));
    let _e407 = (*p_5)[2u];
    z_1 = (_e407 - 0.00024f);
    let _e409 = z_1;
    let _e410 = (*p_5);
    let _e412 = textureSample(shadowMapTexture, shadowMapSampler, _e410.xy);
    v_2 = step(_e409, _e412.x);
    let _e415 = d_1;
    a_1 = (_e415 * vec2<f32>(0.53f, 1.23f));
    let _e417 = d_1;
    b = (_e417 * vec2<f32>(1.23f, -0.53f));
    let _e419 = z_1;
    let _e420 = (*p_5);
    let _e422 = a_1;
    let _e424 = textureSample(shadowMapTexture, shadowMapSampler, (_e420.xy + _e422));
    let _e427 = z_1;
    let _e428 = (*p_5);
    let _e430 = a_1;
    let _e432 = textureSample(shadowMapTexture, shadowMapSampler, (_e428.xy - _e430));
    let _e436 = v_2;
    v_2 = (_e436 + (step(_e419, _e424.x) + step(_e427, _e432.x)));
    let _e438 = z_1;
    let _e439 = (*p_5);
    let _e441 = b;
    let _e443 = textureSample(shadowMapTexture, shadowMapSampler, (_e439.xy + _e441));
    let _e446 = z_1;
    let _e447 = (*p_5);
    let _e449 = b;
    let _e451 = textureSample(shadowMapTexture, shadowMapSampler, (_e447.xy - _e449));
    let _e455 = v_2;
    v_2 = (_e455 + (step(_e438, _e443.x) + step(_e446, _e451.x)));
    let _e457 = v_2;
    let _e459 = fade;
    return mix(1f, (_e457 * 0.2f), _e459);
}

fn cloudCover_u0028_vf2_u003b_f1_u003b_vf4_u003b_vf4_u003b(xz: ptr<function, vec2<f32>>, time: ptr<function, f32>, layer: ptr<function, vec4<f32>>, motion: ptr<function, vec4<f32>>) -> f32 {
    var p_6: vec2<f32>;
    var n_3: f32;
    var param_14: vec2<f32>;
    var param_15: vec2<f32>;
    var param_16: vec2<f32>;

    let _e375 = (*xz);
    let _e376 = (*motion);
    let _e378 = (*time);
    let _e382 = (*motion)[2u];
    p_6 = ((_e375 - (_e376.xy * _e378)) / vec2(_e382));
    let _e385 = p_6;
    param_14 = _e385;
    let _e386 = noise2_u0028_vf2_u003b((&param_14));
    let _e388 = p_6;
    param_15 = ((_e388 * 2.03f) + vec2(7.1f));
    let _e392 = noise2_u0028_vf2_u003b((&param_15));
    let _e395 = p_6;
    param_16 = ((_e395 * 4.11f) + vec2(2.3f));
    let _e399 = noise2_u0028_vf2_u003b((&param_16));
    n_3 = (((0.5f * _e386) + (0.3f * _e392)) + (0.2f * _e399));
    let _e403 = (*layer)[2u];
    let _e407 = (*layer)[2u];
    let _e410 = n_3;
    return smoothstep(((1f - _e403) - 0.12f), ((1f - _e407) + 0.12f), _e410);
}

fn cloudShadow_u0028_vf3_u003b_vf3_u003b_f1_u003b_vf4_u003b_vf4_u003b(p_7: ptr<function, vec3<f32>>, l_1: ptr<function, vec3<f32>>, time_1: ptr<function, f32>, layer_1: ptr<function, vec4<f32>>, motion_1: ptr<function, vec4<f32>>) -> f32 {
    var t: f32;
    var depth_1: f32;
    var param_17: vec2<f32>;
    var param_18: f32;
    var param_19: vec4<f32>;
    var param_20: vec4<f32>;
    var phi_1176_: bool;
    var phi_1183_: bool;
    var phi_1190_: bool;

    phi_1176_ = NO_CLOUD_SHADOWS;
    if !(NO_CLOUD_SHADOWS) {
        let _e379 = (*layer_1)[1u];
        phi_1176_ = (_e379 <= 0f);
    }
    let _e382 = phi_1176_;
    phi_1183_ = _e382;
    if !(_e382) {
        let _e385 = (*motion_1)[3u];
        phi_1183_ = (_e385 <= 0f);
    }
    let _e388 = phi_1183_;
    phi_1190_ = _e388;
    if !(_e388) {
        let _e391 = (*l_1)[1u];
        phi_1190_ = (_e391 <= 0.01f);
    }
    let _e394 = phi_1190_;
    if _e394 {
        return 1f;
    }
    let _e396 = (*layer_1)[0u];
    let _e398 = (*layer_1)[1u];
    let _e402 = (*p_7)[1u];
    let _e405 = (*l_1)[1u];
    t = (((_e396 + (0.5f * _e398)) - _e402) / _e405);
    let _e407 = t;
    if (_e407 <= 0f) {
        return 1f;
    }
    let _e409 = (*p_7);
    let _e411 = (*l_1);
    let _e413 = t;
    param_17 = (_e409.xz + (_e411.xz * _e413));
    let _e416 = (*time_1);
    param_18 = _e416;
    let _e417 = (*layer_1);
    param_19 = _e417;
    let _e418 = (*motion_1);
    param_20 = _e418;
    let _e419 = cloudCover_u0028_vf2_u003b_f1_u003b_vf4_u003b_vf4_u003b((&param_17), (&param_18), (&param_19), (&param_20));
    let _e421 = (*layer_1)[3u];
    let _e424 = (*layer_1)[1u];
    let _e428 = (*l_1)[1u];
    depth_1 = ((((_e419 * _e421) * _e424) * 0.6f) / _e428);
    let _e430 = depth_1;
    let _e434 = (*motion_1)[3u];
    return mix(1f, exp(-(_e430)), _e434);
}

fn sunVisibility_u0028_vf3_u003b_vf3_u003b_vf3_u003b(n_4: ptr<function, vec3<f32>>, dpdx_2: ptr<function, vec3<f32>>, dpdy_2: ptr<function, vec3<f32>>) -> f32 {
    var clouds: f32;
    var param_21: vec3<f32>;
    var param_22: vec3<f32>;
    var param_23: f32;
    var param_24: vec4<f32>;
    var param_25: vec4<f32>;
    var param_26: vec3<f32>;
    var l_2: vec3<f32>;
    var b_1: vec3<f32>;
    var local_4: vec3<f32>;
    var param_27: vec3<f32>;
    var param_28: vec3<f32>;
    var param_29: vec3<f32>;
    var param_30: vec3<f32>;
    var param_31: vec3<f32>;
    var param_32: vec3<f32>;
    var param_33: vec3<f32>;
    var phi_1273_: bool;

    let _e386 = sun_1;
    let _e389 = world_1;
    param_21 = _e389;
    param_22 = normalize(_e386.xyz);
    let _e391 = camera_1[3u];
    param_23 = _e391;
    let _e393 = unnamed.cloudLayer;
    param_24 = _e393;
    let _e395 = unnamed.cloudMotion;
    param_25 = _e395;
    let _e396 = cloudShadow_u0028_vf3_u003b_vf3_u003b_f1_u003b_vf4_u003b_vf4_u003b((&param_21), (&param_22), (&param_23), (&param_24), (&param_25));
    clouds = _e396;
    phi_1273_ = NO_CASCADES;
    if !(NO_CASCADES) {
        let _e400 = unnamed.cascadeView[3u];
        phi_1273_ = (_e400 < 0.5f);
    }
    let _e403 = phi_1273_;
    if _e403 {
        let _e404 = shadowCoord_1;
        param_26 = _e404;
        let _e405 = visibility_u0028_vf3_u003b((&param_26));
        let _e406 = clouds;
        return (_e405 * _e406);
    }
    let _e408 = sun_1;
    l_2 = normalize(_e408.xyz);
    let _e411 = (*n_4);
    let _e412 = l_2;
    if (dot(_e411, _e412) < 0f) {
        let _e415 = (*n_4);
        local_4 = -(_e415);
    } else {
        let _e417 = (*n_4);
        local_4 = _e417;
    }
    let _e418 = local_4;
    b_1 = _e418;
    let _e419 = world_1;
    param_27 = _e419;
    let _e420 = b_1;
    param_28 = _e420;
    let _e421 = (*dpdx_2);
    param_29 = _e421;
    let _e422 = (*dpdy_2);
    param_30 = _e422;
    let _e423 = cascadedVisibility_u0028_vf3_u003b_vf3_u003b_vf3_u003b_vf3_u003b((&param_27), (&param_28), (&param_29), (&param_30));
    let _e424 = world_1;
    param_31 = _e424;
    let _e425 = b_1;
    param_32 = _e425;
    let _e426 = l_2;
    param_33 = _e426;
    let _e427 = contactShadow_u0028_vf3_u003b_vf3_u003b_vf3_u003b((&param_31), (&param_32), (&param_33));
    let _e429 = clouds;
    return ((_e423 * _e427) * _e429);
}

fn debugDraw_u0028_() -> i32 {
    let _e367 = surfaceMode_1[2u];
    return i32(_e367);
}

fn linearToSrgb_u0028_vf3_u003b(c_2: ptr<function, vec3<f32>>) -> vec3<f32> {
    let _e367 = (*c_2);
    (*c_2) = clamp(_e367, vec3(0f), vec3(1f));
    let _e371 = (*c_2);
    let _e376 = (*c_2);
    let _e378 = (*c_2);
    return select(((pow(_e371, vec3<f32>(0.41666666f, 0.41666666f, 0.41666666f)) * 1.055f) - vec3(0.055f)), (_e376 * 12.92f), (_e378 <= vec3<f32>(0.0031308f, 0.0031308f, 0.0031308f)));
}

fn debugPixel_u0028_i1_u003b_vf3_u003b_vf3_u003b_f1_u003b_vf3_u003b_vf3_u003b_vf3_u003b_f1_u003b(view: ptr<function, i32>, base: ptr<function, vec3<f32>>, n_5: ptr<function, vec3<f32>>, roughness: ptr<function, f32>, direct: ptr<function, vec3<f32>>, indirect: ptr<function, vec3<f32>>, reflection: ptr<function, vec3<f32>>, shadow: ptr<function, f32>) -> vec4<f32> {
    var c_3: vec3<f32>;
    var param_34: vec3<f32>;
    var id: u32;
    var param_35: vec3<f32>;
    var param_36: vec3<f32>;
    var param_37: vec3<f32>;

    c_3 = vec3<f32>(0f, 0f, 0f);
    let _e380 = (*view);
    if (_e380 == 1i) {
        let _e382 = (*base);
        param_34 = _e382;
        let _e383 = linearToSrgb_u0028_vf3_u003b((&param_34));
        c_3 = _e383;
    } else {
        let _e384 = (*view);
        if (_e384 == 2i) {
            let _e386 = (*n_5);
            c_3 = clamp(((_e386 * 0.5f) + vec3(0.5f)), vec3(0f), vec3(1f));
        } else {
            let _e393 = (*view);
            if (_e393 == 3i) {
                let _e395 = (*roughness);
                c_3 = vec3(_e395);
            } else {
                let _e397 = (*view);
                if (_e397 == 4i) {
                    let _e399 = world_1;
                    let _e400 = camera_1;
                    c_3 = vec3(clamp((1f - (log2((1f + distance(_e399, _e400.xyz))) / 10.001409f)), 0f, 1f));
                } else {
                    let _e409 = (*view);
                    if (_e409 == 5i) {
                        let _e411 = debugDraw_u0028_();
                        id = ((bitcast<u32>((_e411 + 1i)) * 10368889u) & 16777215u);
                        let _e416 = id;
                        let _e420 = id;
                        let _e425 = id;
                        c_3 = (vec3<f32>(f32((_e416 >> u32(16i))), f32(((_e420 >> u32(8i)) & 255u)), f32((_e425 & 255u))) / vec3(255f));
                    } else {
                        let _e431 = (*view);
                        if (_e431 == 6i) {
                            let _e433 = (*direct);
                            param_35 = _e433;
                            let _e434 = linearToSrgb_u0028_vf3_u003b((&param_35));
                            c_3 = _e434;
                        } else {
                            let _e435 = (*view);
                            if (_e435 == 7i) {
                                let _e437 = (*indirect);
                                param_36 = _e437;
                                let _e438 = linearToSrgb_u0028_vf3_u003b((&param_36));
                                c_3 = _e438;
                            } else {
                                let _e439 = (*view);
                                if (_e439 == 8i) {
                                    let _e441 = (*reflection);
                                    param_37 = _e441;
                                    let _e442 = linearToSrgb_u0028_vf3_u003b((&param_37));
                                    c_3 = _e442;
                                } else {
                                    let _e443 = (*view);
                                    if (_e443 == 9i) {
                                        let _e445 = (*shadow);
                                        c_3 = vec3(_e445);
                                    } else {
                                        return vec4<f32>(0.015686275f, 0.015686275f, 0.015686275f, 0f);
                                    }
                                }
                            }
                        }
                    }
                }
            }
        }
    }
    let _e447 = c_3;
    return vec4<f32>(_e447.x, _e447.y, _e447.z, 1f);
}

fn grade_u0028_vf3_u003b_vf2_u003b(c_4: ptr<function, vec3<f32>>, ndc_1: ptr<function, vec2<f32>>) -> vec3<f32> {
    var toe: vec3<f32>;

    let _e370 = sun_1[3u];
    let _e371 = (*c_4);
    (*c_4) = (_e371 * _e370);
    let _e373 = (*c_4);
    toe = max(vec3<f32>(0f, 0f, 0f), (_e373 - vec3(0.68f)));
    let _e377 = (*c_4);
    let _e379 = toe;
    let _e381 = toe;
    (*c_4) = (min(_e377, vec3<f32>(0.68f, 0.68f, 0.68f)) + ((_e379 * 0.34f) / (_e381 + vec3(0.34f))));
    let _e386 = (*c_4);
    (*c_4) = (((_e386 - vec3(0.43f)) * 1.105f) + vec3(0.43f));
    let _e392 = (*c_4);
    let _e395 = (*c_4);
    (*c_4) = mix(vec3(dot(_e392, vec3<f32>(0.24f, 0.67f, 0.09f))), _e395, vec3(1.11f));
    let _e399 = (*c_4)[2u];
    let _e403 = (*c_4);
    (*c_4) = (_e403 + (vec3<f32>(0.012f, 0.021f, 0.046f) * (1f - smoothstep(0f, 0.52f, _e399))));
    let _e405 = (*c_4);
    let _e406 = (*ndc_1);
    let _e407 = (*ndc_1);
    return (_e405 * (1f - (0.105f * dot(_e406, _e407))));
}

fn sky_u0028_vf3_u003b_f1_u003b(dir: ptr<function, vec3<f32>>, light_1: ptr<function, f32>) -> vec3<f32> {
    var up: f32;
    var c_5: vec3<f32>;
    var halo: f32;
    var st: vec2<f32>;
    var cloud: f32;
    var param_38: vec2<f32>;
    var param_39: vec2<f32>;
    var param_40: vec2<f32>;
    var cover: f32;
    var cloudTint: vec3<f32>;

    let _e379 = (*dir)[1u];
    up = max(_e379, 0f);
    let _e381 = fog_1;
    let _e383 = up;
    c_5 = mix(_e381.xyz, vec3<f32>(0.23f, 0.53f, 0.74f), vec3(smoothstep(0f, 0.54f, _e383)));
    let _e387 = c_5;
    let _e388 = up;
    c_5 = mix(_e387, vec3<f32>(0.105f, 0.275f, 0.52f), vec3(smoothstep(0.46f, 1f, _e388)));
    let _e392 = (*light_1);
    halo = pow(_e392, 9f);
    let _e394 = halo;
    let _e396 = c_5;
    c_5 = (_e396 + (vec3<f32>(0.39f, 0.205f, 0.035f) * _e394));
    let _e398 = (*dir);
    let _e400 = up;
    let _e405 = camera_1[3u];
    st = ((_e398.xz * (1.65f / (_e400 + 0.085f))) + vec2<f32>((_e405 * 0.009f), 0f));
    let _e409 = st;
    param_38 = _e409;
    let _e410 = noise2_u0028_vf2_u003b((&param_38));
    let _e412 = st;
    param_39 = (_e412 * 2.15f);
    let _e414 = noise2_u0028_vf2_u003b((&param_39));
    let _e417 = st;
    param_40 = (_e417 * 5.2f);
    let _e419 = noise2_u0028_vf2_u003b((&param_40));
    cloud = (((0.55f * _e410) + (0.29f * _e414)) + (0.16f * _e419));
    let _e422 = cloud;
    let _e424 = up;
    cover = (smoothstep(0.48f, 0.72f, _e422) * smoothstep(0.015f, 0.19f, _e424));
    let _e427 = cloud;
    cloudTint = mix(vec3<f32>(1f, 0.904f, 0.766f), vec3<f32>(0.606f, 0.655f, 0.733f), vec3(smoothstep(0.54f, 0.75f, _e427)));
    let _e431 = c_5;
    let _e432 = cloudTint;
    let _e433 = halo;
    let _e436 = cover;
    c_5 = mix(_e431, (_e432 + (vec3<f32>(0.28f, 0.152f, 0.025f) * _e433)), vec3((_e436 * 0.85f)));
    let _e440 = (*light_1);
    let _e443 = (*light_1);
    let _e448 = c_5;
    c_5 = (_e448 + (vec3<f32>(1f, 0.725f, 0.386f) * ((pow(_e440, 74f) * 0.55f) + (0.62f * pow(_e443, 580f)))));
    let _e450 = c_5;
    let _e451 = (*light_1);
    return (_e450 + (vec3<f32>(2f, 2f, 2f) * smoothstep(0.99965f, 0.99978f, _e451)));
}

fn softEdge_u0028_() -> f32 {
    var reach_1: f32;
    var ndc_2: vec2<f32>;
    var uv_2: vec2<f32>;
    var d_2: f32;
    var hit_1: vec4<f32>;
    var behind: vec3<f32>;
    var gap_1: f32;
    var local_5: f32;

    let _e375 = screenPosition_1[3u];
    reach_1 = _e375;
    let _e376 = reach_1;
    if (_e376 <= 0f) {
        return 1f;
    }
    let _e378 = screenPosition_1;
    let _e381 = screenPosition_1[2u];
    ndc_2 = (_e378.xy / vec2(_e381));
    let _e384 = ndc_2;
    uv_2 = ((_e384 * 0.5f) + vec2(0.5f));
    let _e389 = uv_2[1u];
    uv_2[1u] = (1f - _e389);
    let _e392 = uv_2;
    let _e393 = textureSampleLevel(sceneDepthTexture, sceneDepthSampler, _e392, 0f);
    d_2 = _e393.x;
    let _e395 = d_2;
    if (_e395 >= 0.9999998f) {
        return 1f;
    }
    let _e398 = unnamed.cameraInverse;
    let _e399 = ndc_2;
    let _e400 = d_2;
    hit_1 = (_e398 * vec4<f32>(_e399.x, _e399.y, _e400, 1f));
    let _e406 = hit_1[3u];
    let _e407 = hit_1;
    let _e410 = (_e407.xyz / vec3(_e406));
    hit_1[0u] = _e410.x;
    hit_1[1u] = _e410.y;
    hit_1[2u] = _e410.z;
    let _e417 = hit_1;
    let _e419 = world_1;
    behind = (_e417.xyz - _e419);
    let _e421 = behind;
    let _e422 = world_1;
    let _e423 = camera_1;
    if (dot(_e421, (_e422 - _e423.xyz)) > 0f) {
        let _e428 = behind;
        local_5 = length(_e428);
    } else {
        local_5 = 0f;
    }
    let _e430 = local_5;
    gap_1 = _e430;
    let _e431 = reach_1;
    let _e432 = gap_1;
    return smoothstep(0f, _e431, _e432);
}

fn debugView_u0028_() -> i32 {
    if NO_DEBUG_VIEWS {
        return 0i;
    }
    let _e367 = surfaceMode_1[3u];
    return i32(_e367);
}

fn applyHaze_u0028_vf3_u003b(c_6: ptr<function, vec3<f32>>) -> vec3<f32> {
    var path: vec3<f32>;
    var dist: f32;
    var light_2: f32;
    var air: f32;
    var airColor: vec3<f32>;
    var param_41: f32;
    var param_42: vec3<f32>;

    let _e375 = fog_1[3u];
    if (_e375 <= 0f) {
        let _e377 = (*c_6);
        return _e377;
    }
    let _e378 = world_1;
    let _e379 = camera_1;
    path = (_e378 - _e379.xyz);
    let _e382 = path;
    dist = length(_e382);
    let _e384 = path;
    let _e385 = dist;
    let _e389 = sun_1;
    light_2 = max(0f, dot((_e384 / vec3(max(_e385, 0.001f))), _e389.xyz));
    let _e394 = fog_1[3u];
    let _e396 = dist;
    let _e401 = world_1[1u];
    air = (1f - exp(((-(_e394) * max(0f, (_e396 - 3f))) * (0.86f + (0.14f * clamp((1f - (_e401 * 0.05f)), 0f, 1f))))));
    let _e410 = light_2;
    param_41 = _e410;
    let _e411 = hazeColor_u0028_f1_u003b((&param_41));
    airColor = _e411;
    let _e412 = light_2;
    let _e415 = light_2;
    let _e420 = airColor;
    airColor = (_e420 + (vec3<f32>(1f, 0.725f, 0.386f) * ((0.42f * pow(_e412, 38f)) + (0.29f * pow(_e415, 7f)))));
    let _e422 = (*c_6);
    let _e423 = airColor;
    param_42 = _e423;
    let _e424 = srgbToLinear_u0028_vf3_u003b((&param_42));
    let _e425 = air;
    return mix(_e422, _e424, vec3(_e425));
}

fn shelterCover_u0028_vf3_u003b(p_8: ptr<function, vec3<f32>>) -> f32 {
    var count_2: i32;
    var slant: vec2<f32>;
    var cover_1: f32;
    var i_2: i32;
    var lo_1: vec3<f32>;
    var hi_1: vec3<f32>;
    var h: f32;
    var q_3: vec2<f32>;
    var inside: f32;
    var edge_1: f32;

    let _e380 = unnamed.weatherData[1i][3u];
    count_2 = i32(_e380);
    let _e384 = unnamed.weatherData[2i];
    let _e389 = unnamed.weatherData[3i][3u];
    slant = (_e384.xy / vec2(max(_e389, 0.001f)));
    cover_1 = 0f;
    i_2 = 0i;
    loop {
        let _e393 = i_2;
        if (_e393 < 8i) {
            let _e395 = i_2;
            let _e396 = count_2;
            if (_e395 >= _e396) {
                break;
            }
            let _e398 = i_2;
            let _e403 = unnamed.weatherData[(4i + (2i * _e398))];
            lo_1 = _e403.xyz;
            let _e405 = i_2;
            let _e410 = unnamed.weatherData[(5i + (2i * _e405))];
            hi_1 = _e410.xyz;
            let _e413 = lo_1[1u];
            let _e415 = (*p_8)[1u];
            h = (_e413 - _e415);
            let _e417 = h;
            if (_e417 < 0f) {
                continue;
            }
            let _e419 = (*p_8);
            let _e421 = slant;
            let _e422 = h;
            q_3 = (_e419.xz - (_e421 * _e422));
            let _e426 = q_3[0u];
            let _e428 = lo_1[0u];
            let _e431 = hi_1[0u];
            let _e433 = q_3[0u];
            let _e437 = q_3[1u];
            let _e439 = lo_1[2u];
            let _e442 = hi_1[2u];
            let _e444 = q_3[1u];
            inside = min(min((_e426 - _e428), (_e431 - _e433)), min((_e437 - _e439), (_e442 - _e444)));
            let _e448 = h;
            edge_1 = (0.08f + (0.03f * _e448));
            let _e451 = cover_1;
            let _e452 = edge_1;
            let _e454 = edge_1;
            let _e455 = inside;
            cover_1 = max(_e451, smoothstep(-(_e452), _e454, _e455));
            continue;
        } else {
            break;
        }
        continuing {
            let _e458 = i_2;
            i_2 = (_e458 + 1i);
        }
    }
    let _e460 = cover_1;
    return _e460;
}

fn lightningLight_u0028_vf3_u003b_f1_u003b_f1_u003b_vf3_u003b(base_1: ptr<function, vec3<f32>>, metallic: ptr<function, f32>, ao: ptr<function, f32>, n_6: ptr<function, vec3<f32>>) -> vec3<f32> {
    var flash: f32;
    var open: f32;
    var param_43: vec3<f32>;

    let _e376 = unnamed.weatherData[1i][2u];
    flash = _e376;
    let _e377 = flash;
    if (NO_WEATHER || (_e377 <= 0f)) {
        return vec3<f32>(0f, 0f, 0f);
    }
    let _e380 = world_1;
    param_43 = _e380;
    let _e381 = shelterCover_u0028_vf3_u003b((&param_43));
    open = (1f - (0.75f * _e381));
    let _e384 = flash;
    let _e385 = open;
    let _e389 = unnamed.weatherData[3i];
    let _e392 = (*base_1);
    let _e394 = (*metallic);
    let _e397 = (*ao);
    let _e400 = (*n_6)[1u];
    return (((((_e389.xyz * (_e384 * _e385)) * _e392) * (1f - _e394)) * _e397) * (0.35f + (0.65f * max(_e400, 0f))));
}

fn innerTile_u0028_vf2_u003b_f1_u003b(uv_3: ptr<function, vec2<f32>>, pitch: ptr<function, f32>) -> vec2<f32> {
    let _e368 = (*uv_3);
    let _e369 = (*pitch);
    let _e374 = (*pitch);
    return ((vec2(1f) + (_e368 * (_e369 - 2f))) / vec2(_e374));
}

fn pointFace_u0028_vf3_u003b(ray: ptr<function, vec3<f32>>) -> i32 {
    var a_2: vec3<f32>;
    var phi_2066_: bool;

    let _e368 = (*ray);
    a_2 = abs(_e368);
    let _e371 = a_2[0u];
    let _e373 = a_2[1u];
    let _e374 = (_e371 >= _e373);
    phi_2066_ = _e374;
    if _e374 {
        let _e376 = a_2[0u];
        let _e378 = a_2[2u];
        phi_2066_ = (_e376 >= _e378);
    }
    let _e381 = phi_2066_;
    if _e381 {
        let _e383 = (*ray)[0u];
        return select(1i, 0i, (_e383 >= 0f));
    }
    let _e387 = a_2[1u];
    let _e389 = a_2[2u];
    if (_e387 >= _e389) {
        let _e392 = (*ray)[1u];
        return select(3i, 2i, (_e392 >= 0f));
    }
    let _e396 = (*ray)[2u];
    return select(5i, 4i, (_e396 >= 0f));
}

fn cubeFace_u0028_vf3_u003b_f1_u003b(d_3: ptr<function, vec3<f32>>, pitch_1: ptr<function, f32>) -> vec2<f32> {
    var face: i32;
    var param_44: vec3<f32>;
    var st_1: vec2<f32>;
    var local_6: f32;
    var local_7: f32;
    var local_8: f32;
    var param_45: vec2<f32>;
    var param_46: f32;

    let _e376 = (*d_3);
    param_44 = _e376;
    let _e377 = pointFace_u0028_vf3_u003b((&param_44));
    face = _e377;
    let _e378 = face;
    if (_e378 < 2i) {
        let _e380 = face;
        if (_e380 == 0i) {
            let _e383 = (*d_3)[2u];
            local_6 = -(_e383);
        } else {
            let _e386 = (*d_3)[2u];
            local_6 = _e386;
        }
        let _e387 = local_6;
        let _e389 = (*d_3)[1u];
        let _e393 = (*d_3)[0u];
        st_1 = (vec2<f32>(_e387, -(_e389)) / vec2(abs(_e393)));
    } else {
        let _e397 = face;
        if (_e397 < 4i) {
            let _e400 = (*d_3)[0u];
            let _e401 = face;
            if (_e401 == 2i) {
                let _e404 = (*d_3)[2u];
                local_7 = _e404;
            } else {
                let _e406 = (*d_3)[2u];
                local_7 = -(_e406);
            }
            let _e408 = local_7;
            let _e411 = (*d_3)[1u];
            st_1 = (vec2<f32>(_e400, _e408) / vec2(abs(_e411)));
        } else {
            let _e415 = face;
            if (_e415 == 4i) {
                let _e418 = (*d_3)[0u];
                local_8 = _e418;
            } else {
                let _e420 = (*d_3)[0u];
                local_8 = -(_e420);
            }
            let _e422 = local_8;
            let _e424 = (*d_3)[1u];
            let _e428 = (*d_3)[2u];
            st_1 = (vec2<f32>(_e422, -(_e424)) / vec2(abs(_e428)));
        }
    }
    let _e432 = face;
    let _e435 = st_1;
    param_45 = ((_e435 * 0.5f) + vec2(0.5f));
    let _e439 = (*pitch_1);
    param_46 = _e439;
    let _e440 = innerTile_u0028_vf2_u003b_f1_u003b((&param_45), (&param_46));
    return (vec2<f32>(f32(_e432), 0f) + _e440);
}

fn environmentFace_u0028_vf3_u003b_f1_u003b(direction: ptr<function, vec3<f32>>, pitch_2: ptr<function, f32>) -> vec2<f32> {
    var c_7: f32;
    var s: f32;
    var param_47: vec3<f32>;
    var param_48: f32;

    let _e375 = unnamed.localLights[0i][2u];
    c_7 = _e375;
    let _e379 = unnamed.localLights[0i][3u];
    s = _e379;
    let _e380 = c_7;
    let _e382 = (*direction)[0u];
    let _e384 = s;
    let _e386 = (*direction)[2u];
    let _e390 = (*direction)[1u];
    let _e391 = s;
    let _e393 = (*direction)[0u];
    let _e395 = c_7;
    let _e397 = (*direction)[2u];
    param_47 = vec3<f32>(((_e380 * _e382) - (_e384 * _e386)), _e390, ((_e391 * _e393) + (_e395 * _e397)));
    let _e401 = (*pitch_2);
    param_48 = _e401;
    let _e402 = cubeFace_u0028_vf3_u003b_f1_u003b((&param_47), (&param_48));
    return _e402;
}

fn layerDiffuse_u0028_vf2_u003b_f1_u003b_vf2_u003b(face_1: ptr<function, vec2<f32>>, layer_2: ptr<function, f32>, grid: ptr<function, vec2<f32>>) -> vec3<f32> {
    let _e369 = (*face_1);
    let _e370 = (*layer_2);
    let _e375 = (*grid);
    let _e377 = textureSampleLevel(environmentMapTexture, environmentMapSampler, ((_e369 + vec2<f32>(0f, (6f + (8f * _e370)))) / _e375), 0f);
    return _e377.xyz;
}

fn layerSpecular_u0028_vf2_u003b_f1_u003b_f1_u003b_vf2_u003b(face_2: ptr<function, vec2<f32>>, layer_3: ptr<function, f32>, roughness_1: ptr<function, f32>, grid_1: ptr<function, vec2<f32>>) -> vec3<f32> {
    var row: f32;
    var lo_2: vec2<f32>;
    var hi_2: vec2<f32>;

    let _e373 = (*roughness_1);
    row = (_e373 * 5f);
    let _e375 = (*face_2);
    let _e376 = row;
    let _e378 = (*layer_3);
    lo_2 = (_e375 + vec2<f32>(0f, (floor(_e376) + (8f * _e378))));
    let _e383 = (*face_2);
    let _e384 = row;
    let _e386 = (*layer_3);
    hi_2 = (_e383 + vec2<f32>(0f, (ceil(_e384) + (8f * _e386))));
    let _e391 = lo_2;
    let _e392 = (*grid_1);
    let _e394 = textureSampleLevel(environmentMapTexture, environmentMapSampler, (_e391 / _e392), 0f);
    let _e396 = hi_2;
    let _e397 = (*grid_1);
    let _e399 = textureSampleLevel(environmentMapTexture, environmentMapSampler, (_e396 / _e397), 0f);
    let _e401 = row;
    return mix(_e394.xyz, _e399.xyz, vec3(fract(_e401)));
}

fn probeDirection_u0028_i1_u003b_vf3_u003b_vf3_u003b(i_3: ptr<function, i32>, p_9: ptr<function, vec3<f32>>, r: ptr<function, vec3<f32>>) -> vec3<f32> {
    var center: vec3<f32>;
    var extents: vec3<f32>;
    var low: vec3<f32>;
    var high: vec3<f32>;
    var t_1: f32;
    var axis: i32;
    var local_9: vec3<f32>;

    let _e376 = (*i_3);
    let _e381 = unnamed.reflectionData[(4i + (2i * _e376))];
    center = _e381.xyz;
    let _e383 = (*i_3);
    let _e388 = unnamed.reflectionData[(5i + (2i * _e383))];
    extents = _e388.xyz;
    let _e390 = center;
    let _e391 = extents;
    let _e393 = (*p_9);
    low = ((_e390 - _e391) - _e393);
    let _e395 = center;
    let _e396 = extents;
    let _e398 = (*p_9);
    high = ((_e395 + _e396) - _e398);
    t_1 = 1000000000000000000000000000000f;
    axis = 0i;
    loop {
        let _e400 = axis;
        if (_e400 < 3i) {
            let _e402 = axis;
            let _e404 = (*r)[_e402];
            if (abs(_e404) >= 0.000001f) {
                let _e407 = t_1;
                let _e408 = axis;
                let _e410 = low[_e408];
                let _e411 = axis;
                let _e413 = (*r)[_e411];
                let _e415 = axis;
                let _e417 = high[_e415];
                let _e418 = axis;
                let _e420 = (*r)[_e418];
                t_1 = min(_e407, max((_e410 / _e413), (_e417 / _e420)));
            }
            continue;
        } else {
            break;
        }
        continuing {
            let _e424 = axis;
            axis = (_e424 + 1i);
        }
    }
    let _e426 = t_1;
    if (_e426 < 100000000000000000000000000000f) {
        let _e428 = (*p_9);
        let _e429 = (*r);
        let _e430 = t_1;
        let _e434 = center;
        local_9 = ((_e428 + (_e429 * max(_e430, 0f))) - _e434);
    } else {
        let _e436 = (*r);
        local_9 = _e436;
    }
    let _e437 = local_9;
    return _e437;
}

fn probeWeight_u0028_i1_u003b_vf3_u003b(i_4: ptr<function, i32>, p_10: ptr<function, vec3<f32>>) -> f32 {
    var shape: vec4<f32>;
    var size_1: vec4<f32>;
    var inside_1: vec3<f32>;
    var margin: f32;
    var local_10: f32;

    let _e373 = (*i_4);
    let _e378 = unnamed.reflectionData[(4i + (2i * _e373))];
    shape = _e378;
    let _e379 = (*i_4);
    let _e384 = unnamed.reflectionData[(5i + (2i * _e379))];
    size_1 = _e384;
    let _e385 = size_1;
    let _e387 = (*p_10);
    let _e388 = shape;
    inside_1 = (_e385.xyz - abs((_e387 - _e388.xyz)));
    let _e394 = inside_1[0u];
    let _e396 = inside_1[1u];
    let _e398 = inside_1[2u];
    margin = min(_e394, min(_e396, _e398));
    let _e401 = margin;
    if (_e401 <= 0f) {
        return 0f;
    }
    let _e404 = shape[3u];
    if (_e404 > 0f) {
        let _e406 = margin;
        let _e408 = shape[3u];
        local_10 = min((_e406 / _e408), 1f);
    } else {
        local_10 = 1f;
    }
    let _e411 = local_10;
    return _e411;
}

fn screenOcclusion_u0028_() -> f32 {
    var phi_3707_: bool;

    phi_3707_ = NO_SCREEN_OCCLUSION;
    if !(NO_SCREEN_OCCLUSION) {
        let _e370 = unnamed.reflectionData[3i][0u];
        phi_3707_ = (_e370 < 0.5f);
    }
    let _e373 = phi_3707_;
    if _e373 {
        return 1f;
    }
    let _e374 = gl_FragCoord_1;
    let _e377 = textureLoad(ambientOcclusionTexture, vec2<i32>(_e374.xy), 0i);
    return _e377.x;
}

fn historyUV_u0028_vf3_u003b(ndc_3: ptr<function, vec3<f32>>) -> vec2<f32> {
    var uv_4: vec2<f32>;

    let _e368 = (*ndc_3);
    uv_4 = ((_e368.xy * 0.5f) + vec2(0.5f));
    let _e374 = uv_4[1u];
    uv_4[1u] = (1f - _e374);
    let _e377 = uv_4;
    return _e377;
}

fn screenReflection_u0028_vf3_u003b_vf3_u003b_f1_u003b(n_7: ptr<function, vec3<f32>>, v_3: ptr<function, vec3<f32>>, roughness_2: ptr<function, f32>) -> vec4<f32> {
    var settings: vec4<f32>;
    var history: vec4<f32>;
    var r_1: vec3<f32>;
    var reach_2: f32;
    var thickness: f32;
    var steps: i32;
    var eyeDistance: f32;
    var start_1: vec3<f32>;
    var last: f32;
    var found: f32;
    var k_2: i32;
    var f_2: f32;
    var t_2: f32;
    var q_4: vec3<f32>;
    var clip_1: vec4<f32>;
    var ndc_4: vec3<f32>;
    var d_4: f32;
    var param_49: vec3<f32>;
    var h_1: vec4<f32>;
    var gap_2: f32;
    var lo_3: f32;
    var hi_3: f32;
    var k_3: i32;
    var mid: f32;
    var clip_2: vec4<f32>;
    var ndc_5: vec3<f32>;
    var d_5: f32;
    var param_50: vec3<f32>;
    var clip_3: vec4<f32>;
    var ndc_6: vec3<f32>;
    var uv_5: vec2<f32>;
    var param_51: vec3<f32>;
    var d_6: f32;
    var h_2: vec4<f32>;
    var hit_2: vec3<f32>;
    var before: vec4<f32>;
    var previous_1: vec3<f32>;
    var back: vec2<f32>;
    var param_52: vec3<f32>;
    var pd: f32;
    var ph: vec4<f32>;
    var tolerance: f32;
    var size_2: vec2<f32>;
    var limit_1: vec2<f32>;
    var c_8: vec3<f32>;
    var spread: f32;
    var o: vec2<f32>;
    var param_53: vec3<f32>;
    var edge_2: vec2<f32>;
    var confidence: f32;
    var phi_3116_: bool;
    var phi_3123_: bool;
    var phi_3131_: bool;
    var phi_3138_: bool;
    var phi_3242_: bool;
    var phi_3263_: bool;

    let _e421 = unnamed.reflectionData[0i];
    settings = _e421;
    let _e424 = unnamed.reflectionData[1i];
    history = _e424;
    phi_3116_ = NO_SCREEN_REFLECTIONS;
    if !(NO_SCREEN_REFLECTIONS) {
        let _e429 = unnamed.reflectionData[3i][1u];
        phi_3116_ = (_e429 < 0.5f);
    }
    let _e432 = phi_3116_;
    phi_3123_ = _e432;
    if !(_e432) {
        let _e435 = history[2u];
        phi_3123_ = (_e435 < 0.5f);
    }
    let _e438 = phi_3123_;
    phi_3131_ = _e438;
    if !(_e438) {
        let _e440 = (*roughness_2);
        let _e442 = history[0u];
        phi_3131_ = (_e440 >= _e442);
    }
    let _e445 = phi_3131_;
    phi_3138_ = _e445;
    if !(_e445) {
        let _e448 = settings[0u];
        phi_3138_ = (_e448 <= 0f);
    }
    let _e451 = phi_3138_;
    if _e451 {
        return vec4<f32>(0f, 0f, 0f, 0f);
    }
    let _e452 = (*v_3);
    let _e454 = (*n_7);
    r_1 = reflect(-(_e452), _e454);
    let _e457 = settings[1u];
    reach_2 = _e457;
    let _e459 = settings[3u];
    thickness = _e459;
    let _e461 = settings[2u];
    steps = i32(_e461);
    let _e463 = camera_1;
    let _e465 = world_1;
    eyeDistance = distance(_e463.xyz, _e465);
    let _e467 = world_1;
    let _e468 = (*n_7);
    let _e469 = eyeDistance;
    start_1 = (_e467 + (_e468 * max(0.01f, (0.002f * _e469))));
    last = 0f;
    found = -1f;
    k_2 = 1i;
    loop {
        let _e474 = k_2;
        if (_e474 <= 64i) {
            let _e476 = k_2;
            let _e477 = steps;
            if (_e476 > _e477) {
                break;
            }
            let _e479 = k_2;
            let _e481 = steps;
            f_2 = (f32(_e479) / f32(_e481));
            let _e484 = reach_2;
            let _e485 = f_2;
            let _e487 = f_2;
            t_2 = ((_e484 * _e485) * _e487);
            let _e489 = start_1;
            let _e490 = r_1;
            let _e491 = t_2;
            q_4 = (_e489 + (_e490 * _e491));
            let _e496 = unnamed.reflectionMatrices[0i];
            let _e497 = q_4;
            clip_1 = (_e496 * vec4<f32>(_e497.x, _e497.y, _e497.z, 1f));
            let _e504 = clip_1[3u];
            if (_e504 <= 0f) {
                break;
            }
            let _e506 = clip_1;
            let _e509 = clip_1[3u];
            ndc_4 = (_e506.xyz / vec3(_e509));
            let _e512 = ndc_4;
            let _e516 = any((abs(_e512.xy) > vec2<f32>(1f, 1f)));
            phi_3242_ = _e516;
            if !(_e516) {
                let _e519 = ndc_4[2u];
                phi_3242_ = (_e519 > 1f);
            }
            let _e522 = phi_3242_;
            if _e522 {
                break;
            }
            let _e523 = ndc_4;
            param_49 = _e523;
            let _e524 = historyUV_u0028_vf3_u003b((&param_49));
            let _e525 = textureSampleLevel(sceneDepthTexture, sceneDepthSampler, _e524, 0f);
            d_4 = _e525.x;
            let _e527 = d_4;
            let _e528 = (_e527 < 0.9999998f);
            phi_3263_ = _e528;
            if _e528 {
                let _e529 = d_4;
                let _e531 = ndc_4[2u];
                phi_3263_ = (_e529 < _e531);
            }
            let _e534 = phi_3263_;
            if _e534 {
                let _e537 = unnamed.reflectionMatrices[1i];
                let _e538 = ndc_4;
                let _e539 = _e538.xy;
                let _e540 = d_4;
                h_1 = (_e537 * vec4<f32>(_e539.x, _e539.y, _e540, 1f));
                let _e545 = camera_1;
                let _e547 = q_4;
                let _e549 = camera_1;
                let _e551 = h_1;
                let _e554 = h_1[3u];
                gap_2 = (distance(_e545.xyz, _e547) - distance(_e549.xyz, (_e551.xyz / vec3(_e554))));
                let _e559 = gap_2;
                let _e560 = thickness;
                let _e561 = t_2;
                let _e562 = last;
                if (_e559 < (_e560 + (_e561 - _e562))) {
                    let _e566 = t_2;
                    found = _e566;
                    break;
                }
            }
            let _e567 = t_2;
            last = _e567;
            continue;
        } else {
            break;
        }
        continuing {
            let _e568 = k_2;
            k_2 = (_e568 + 1i);
        }
    }
    let _e570 = found;
    if (_e570 < 0f) {
        return vec4<f32>(0f, 0f, 0f, 0f);
    }
    let _e572 = last;
    lo_3 = _e572;
    let _e573 = found;
    hi_3 = _e573;
    k_3 = 0i;
    loop {
        let _e574 = k_3;
        if (_e574 < 6i) {
            let _e576 = lo_3;
            let _e577 = hi_3;
            mid = (0.5f * (_e576 + _e577));
            let _e582 = unnamed.reflectionMatrices[0i];
            let _e583 = start_1;
            let _e584 = r_1;
            let _e585 = mid;
            let _e587 = (_e583 + (_e584 * _e585));
            clip_2 = (_e582 * vec4<f32>(_e587.x, _e587.y, _e587.z, 1f));
            let _e593 = clip_2;
            let _e596 = clip_2[3u];
            ndc_5 = (_e593.xyz / vec3(_e596));
            let _e599 = ndc_5;
            param_50 = _e599;
            let _e600 = historyUV_u0028_vf3_u003b((&param_50));
            let _e601 = textureSampleLevel(sceneDepthTexture, sceneDepthSampler, _e600, 0f);
            d_5 = _e601.x;
            let _e603 = d_5;
            let _e605 = ndc_5[2u];
            if (_e603 < _e605) {
                let _e607 = mid;
                hi_3 = _e607;
            } else {
                let _e608 = mid;
                lo_3 = _e608;
            }
            continue;
        } else {
            break;
        }
        continuing {
            let _e609 = k_3;
            k_3 = (_e609 + 1i);
        }
    }
    let _e613 = unnamed.reflectionMatrices[0i];
    let _e614 = start_1;
    let _e615 = r_1;
    let _e616 = hi_3;
    let _e618 = (_e614 + (_e615 * _e616));
    clip_3 = (_e613 * vec4<f32>(_e618.x, _e618.y, _e618.z, 1f));
    let _e624 = clip_3;
    let _e627 = clip_3[3u];
    ndc_6 = (_e624.xyz / vec3(_e627));
    let _e630 = ndc_6;
    param_51 = _e630;
    let _e631 = historyUV_u0028_vf3_u003b((&param_51));
    uv_5 = _e631;
    let _e632 = uv_5;
    let _e633 = textureSampleLevel(sceneDepthTexture, sceneDepthSampler, _e632, 0f);
    d_6 = _e633.x;
    let _e635 = d_6;
    if (_e635 >= 0.9999998f) {
        return vec4<f32>(0f, 0f, 0f, 0f);
    }
    let _e639 = unnamed.reflectionMatrices[1i];
    let _e640 = ndc_6;
    let _e641 = _e640.xy;
    let _e642 = d_6;
    h_2 = (_e639 * vec4<f32>(_e641.x, _e641.y, _e642, 1f));
    let _e647 = h_2;
    let _e650 = h_2[3u];
    hit_2 = (_e647.xyz / vec3(_e650));
    let _e655 = unnamed.reflectionMatrices[2i];
    let _e656 = hit_2;
    before = (_e655 * vec4<f32>(_e656.x, _e656.y, _e656.z, 1f));
    let _e663 = before[3u];
    if (_e663 <= 0f) {
        return vec4<f32>(0f, 0f, 0f, 0f);
    }
    let _e665 = before;
    let _e668 = before[3u];
    previous_1 = (_e665.xyz / vec3(_e668));
    let _e671 = previous_1;
    if any((abs(_e671.xy) > vec2<f32>(1f, 1f))) {
        return vec4<f32>(0f, 0f, 0f, 0f);
    }
    let _e676 = previous_1;
    param_52 = _e676;
    let _e677 = historyUV_u0028_vf3_u003b((&param_52));
    back = _e677;
    let _e678 = back;
    let _e679 = textureSampleLevel(previousDepthTexture, previousDepthSampler, _e678, 0f);
    pd = _e679.x;
    let _e681 = pd;
    if (_e681 >= 0.9999998f) {
        return vec4<f32>(0f, 0f, 0f, 0f);
    }
    let _e685 = unnamed.reflectionMatrices[3i];
    let _e686 = previous_1;
    let _e687 = _e686.xy;
    let _e688 = pd;
    ph = (_e685 * vec4<f32>(_e687.x, _e687.y, _e688, 1f));
    let _e693 = thickness;
    let _e695 = camera_1;
    let _e697 = hit_2;
    tolerance = max((0.5f * _e693), (0.02f * distance(_e695.xyz, _e697)));
    let _e701 = ph;
    let _e704 = ph[3u];
    let _e707 = hit_2;
    let _e709 = tolerance;
    if (distance((_e701.xyz / vec3(_e704)), _e707) > _e709) {
        return vec4<f32>(0f, 0f, 0f, 0f);
    }
    let _e711 = textureDimensions(reflectionHistoryTexture, 0i);
    size_2 = vec2<f32>(vec2<i32>(_e711));
    let _e714 = size_2;
    limit_1 = (vec2(1f) - (vec2(0.5f) / _e714));
    let _e719 = back;
    let _e720 = size_2;
    let _e723 = limit_1;
    let _e725 = textureSampleLevel(reflectionHistoryTexture, reflectionHistorySampler, clamp(_e719, (vec2(0.5f) / _e720), _e723), 0f);
    c_8 = _e725.xyz;
    let _e727 = (*roughness_2);
    let _e728 = (*roughness_2);
    let _e730 = hi_3;
    let _e732 = camera_1;
    let _e734 = hit_2;
    spread = min((((_e727 * _e728) * _e730) / max(distance(_e732.xyz, _e734), 0.1f)), 0.05f);
    let _e739 = spread;
    let _e741 = size_2[1u];
    if ((_e739 * _e741) >= 1f) {
        let _e744 = spread;
        let _e746 = size_2[1u];
        let _e749 = size_2[0u];
        let _e751 = spread;
        o = vec2<f32>(((_e744 * _e746) / _e749), _e751);
        let _e753 = back;
        let _e754 = o;
        let _e756 = size_2;
        let _e759 = limit_1;
        let _e761 = textureSampleLevel(reflectionHistoryTexture, reflectionHistorySampler, clamp((_e753 + _e754), (vec2(0.5f) / _e756), _e759), 0f);
        let _e763 = c_8;
        c_8 = (_e763 + _e761.xyz);
        let _e765 = back;
        let _e766 = o;
        let _e768 = size_2;
        let _e771 = limit_1;
        let _e773 = textureSampleLevel(reflectionHistoryTexture, reflectionHistorySampler, clamp((_e765 - _e766), (vec2(0.5f) / _e768), _e771), 0f);
        let _e775 = c_8;
        c_8 = (_e775 + _e773.xyz);
        let _e777 = back;
        let _e779 = o[0u];
        let _e781 = o[1u];
        let _e785 = size_2;
        let _e788 = limit_1;
        let _e790 = textureSampleLevel(reflectionHistoryTexture, reflectionHistorySampler, clamp((_e777 + vec2<f32>(_e779, -(_e781))), (vec2(0.5f) / _e785), _e788), 0f);
        let _e792 = c_8;
        c_8 = (_e792 + _e790.xyz);
        let _e794 = back;
        let _e796 = o[0u];
        let _e799 = o[1u];
        let _e802 = size_2;
        let _e805 = limit_1;
        let _e807 = textureSampleLevel(reflectionHistoryTexture, reflectionHistorySampler, clamp((_e794 + vec2<f32>(-(_e796), _e799)), (vec2(0.5f) / _e802), _e805), 0f);
        let _e809 = c_8;
        c_8 = (_e809 + _e807.xyz);
        let _e811 = c_8;
        c_8 = (_e811 * 0.2f);
    }
    let _e814 = surfaceMode_1[1u];
    if (_e814 < 0.5f) {
        let _e816 = c_8;
        param_53 = _e816;
        let _e817 = srgbToLinear_u0028_vf3_u003b((&param_53));
        c_8 = _e817;
    }
    let _e819 = sun_1[3u];
    let _e821 = c_8;
    c_8 = (_e821 / vec3(max(_e819, 0.000001f)));
    let _e824 = uv_5;
    let _e825 = uv_5;
    let _e829 = back;
    let _e830 = back;
    edge_2 = min(min(_e824, (vec2(1f) - _e825)), min(_e829, (vec2(1f) - _e830)));
    let _e836 = edge_2[0u];
    let _e838 = edge_2[1u];
    confidence = smoothstep(0f, 0.06f, min(_e836, _e838));
    let _e841 = hi_3;
    let _e842 = reach_2;
    let _e846 = confidence;
    confidence = (_e846 * (1f - smoothstep(0.75f, 1f, (_e841 / _e842))));
    let _e849 = history[0u];
    let _e852 = history[0u];
    let _e853 = (*roughness_2);
    let _e856 = confidence;
    confidence = (_e856 * (1f - smoothstep((0.7f * _e849), _e852, _e853)));
    let _e858 = r_1;
    let _e859 = (*v_3);
    let _e863 = confidence;
    confidence = (_e863 * (1f - smoothstep(0.55f, 0.9f, dot(_e858, _e859))));
    let _e865 = c_8;
    let _e866 = max(_e865, vec3<f32>(0f, 0f, 0f));
    let _e867 = confidence;
    let _e869 = settings[0u];
    return vec4<f32>(_e866.x, _e866.y, _e866.z, (_e867 * _e869));
}

fn indirectLight_u0028_vf3_u003b_f1_u003b_f1_u003b_f1_u003b_vf3_u003b_vf3_u003b_vf3_u003b(base_2: ptr<function, vec3<f32>>, metallic_1: ptr<function, f32>, roughness_3: ptr<function, f32>, ao_1: ptr<function, f32>, n_8: ptr<function, vec3<f32>>, v_4: ptr<function, vec3<f32>>, reflection_1: ptr<function, vec3<f32>>) -> vec3<f32> {
    var intensity: f32;
    var traced: vec4<f32>;
    var param_54: vec3<f32>;
    var param_55: vec3<f32>;
    var param_56: f32;
    var ambient: vec3<f32>;
    var nv: f32;
    var c0_: vec4<f32>;
    var c1_: vec4<f32>;
    var q_5: vec4<f32>;
    var a004_: f32;
    var ab: vec2<f32>;
    var layers: f32;
    var grid_2: vec2<f32>;
    var pitch_3: f32;
    var r_2: vec3<f32>;
    var prefiltered: vec3<f32>;
    var irradianceOverPi: vec3<f32>;
    var rest: f32;
    var probes: i32;
    var i_5: i32;
    var w: f32;
    var param_57: i32;
    var param_58: vec3<f32>;
    var scale: f32;
    var param_59: i32;
    var param_60: vec3<f32>;
    var param_61: vec3<f32>;
    var param_62: vec3<f32>;
    var param_63: f32;
    var param_64: vec2<f32>;
    var param_65: f32;
    var param_66: f32;
    var param_67: vec2<f32>;
    var param_68: vec3<f32>;
    var param_69: f32;
    var param_70: vec2<f32>;
    var param_71: f32;
    var param_72: vec2<f32>;
    var param_73: vec3<f32>;
    var param_74: f32;
    var param_75: vec2<f32>;
    var param_76: f32;
    var param_77: f32;
    var param_78: vec2<f32>;
    var param_79: vec3<f32>;
    var param_80: f32;
    var param_81: vec2<f32>;
    var param_82: f32;
    var param_83: vec2<f32>;
    var lut: vec2<f32>;
    var param_84: vec2<f32>;
    var param_85: f32;
    var ab_1: vec2<f32>;
    var f0_: vec3<f32>;
    var f_3: vec3<f32>;

    let _e432 = unnamed.localLights[0i][1u];
    intensity = _e432;
    (*reflection_1) = vec3<f32>(0f, 0f, 0f);
    let _e433 = (*n_8);
    param_54 = _e433;
    let _e434 = (*v_4);
    param_55 = _e434;
    let _e435 = (*roughness_3);
    param_56 = _e435;
    let _e436 = screenReflection_u0028_vf3_u003b_vf3_u003b_f1_u003b((&param_54), (&param_55), (&param_56));
    traced = _e436;
    let _e437 = screenOcclusion_u0028_();
    let _e438 = (*ao_1);
    (*ao_1) = (_e438 * _e437);
    let _e440 = intensity;
    if (_e440 < 0f) {
        let _e442 = (*base_2);
        let _e444 = (*metallic_1);
        ambient = ((_e442 * 0.12f) * (1f - _e444));
        let _e448 = traced[3u];
        if (_e448 > 0f) {
            let _e450 = (*n_8);
            let _e451 = (*v_4);
            nv = clamp(dot(_e450, _e451), 0f, 1f);
            c0_ = vec4<f32>(-1f, -0.0275f, -0.572f, 0.022f);
            c1_ = vec4<f32>(1f, 0.0425f, 1.04f, -0.04f);
            let _e454 = (*roughness_3);
            let _e455 = c0_;
            let _e457 = c1_;
            q_5 = ((_e455 * _e454) + _e457);
            let _e460 = q_5[0u];
            let _e462 = q_5[0u];
            let _e464 = nv;
            let _e469 = q_5[0u];
            let _e472 = q_5[1u];
            a004_ = ((min((_e460 * _e462), exp2((-9.28f * _e464))) * _e469) + _e472);
            let _e474 = a004_;
            let _e476 = q_5;
            ab = ((vec2<f32>(-1.04f, 1.04f) * _e474) + _e476.zw);
            let _e479 = traced;
            let _e482 = traced[3u];
            let _e484 = (*base_2);
            let _e485 = (*metallic_1);
            let _e489 = ab[0u];
            let _e492 = ab[1u];
            let _e496 = (*ao_1);
            (*reflection_1) = (((_e479.xyz * _e482) * ((mix(vec3<f32>(0.04f, 0.04f, 0.04f), _e484, vec3(_e485)) * _e489) + vec3(_e492))) * _e496);
        }
        let _e498 = ambient;
        let _e499 = (*ao_1);
        let _e501 = (*reflection_1);
        return ((_e498 * _e499) + _e501);
    }
    let _e506 = unnamed.reflectionData[2i][1u];
    layers = max(_e506, 1f);
    let _e508 = layers;
    grid_2 = vec2<f32>(6f, (8f * _e508));
    let _e511 = textureDimensions(environmentMapTexture, 0i);
    pitch_3 = (f32(vec2<i32>(_e511).x) / 6f);
    let _e516 = (*v_4);
    let _e518 = (*n_8);
    r_2 = reflect(-(_e516), _e518);
    prefiltered = vec3<f32>(0f, 0f, 0f);
    irradianceOverPi = vec3<f32>(0f, 0f, 0f);
    rest = 1f;
    let _e523 = unnamed.reflectionData[2i][0u];
    probes = i32(_e523);
    if NO_PROBES {
        probes = 0i;
    }
    i_5 = 0i;
    loop {
        let _e525 = i_5;
        if (_e525 < 4i) {
            let _e527 = i_5;
            let _e528 = probes;
            let _e530 = rest;
            if ((_e527 >= _e528) || (_e530 <= 0f)) {
                break;
            }
            let _e533 = i_5;
            param_57 = _e533;
            let _e534 = world_1;
            param_58 = _e534;
            let _e535 = probeWeight_u0028_i1_u003b_vf3_u003b((&param_57), (&param_58));
            let _e536 = rest;
            w = min(_e535, _e536);
            let _e538 = w;
            if (_e538 <= 0f) {
                continue;
            }
            let _e540 = w;
            let _e541 = i_5;
            let _e547 = unnamed.reflectionData[(5i + (2i * _e541))][3u];
            scale = (_e540 * _e547);
            let _e549 = scale;
            let _e550 = i_5;
            param_59 = _e550;
            let _e551 = world_1;
            param_60 = _e551;
            let _e552 = r_2;
            param_61 = _e552;
            let _e553 = probeDirection_u0028_i1_u003b_vf3_u003b_vf3_u003b((&param_59), (&param_60), (&param_61));
            param_62 = _e553;
            let _e554 = pitch_3;
            param_63 = _e554;
            let _e555 = cubeFace_u0028_vf3_u003b_f1_u003b((&param_62), (&param_63));
            let _e556 = i_5;
            param_64 = _e555;
            param_65 = f32((_e556 + 1i));
            let _e559 = (*roughness_3);
            param_66 = _e559;
            let _e560 = grid_2;
            param_67 = _e560;
            let _e561 = layerSpecular_u0028_vf2_u003b_f1_u003b_f1_u003b_vf2_u003b((&param_64), (&param_65), (&param_66), (&param_67));
            let _e563 = prefiltered;
            prefiltered = (_e563 + (_e561 * _e549));
            let _e565 = scale;
            let _e566 = (*n_8);
            param_68 = _e566;
            let _e567 = pitch_3;
            param_69 = _e567;
            let _e568 = cubeFace_u0028_vf3_u003b_f1_u003b((&param_68), (&param_69));
            let _e569 = i_5;
            param_70 = _e568;
            param_71 = f32((_e569 + 1i));
            let _e572 = grid_2;
            param_72 = _e572;
            let _e573 = layerDiffuse_u0028_vf2_u003b_f1_u003b_vf2_u003b((&param_70), (&param_71), (&param_72));
            let _e575 = irradianceOverPi;
            irradianceOverPi = (_e575 + (_e573 * _e565));
            let _e577 = w;
            let _e578 = rest;
            rest = (_e578 - _e577);
            continue;
        } else {
            break;
        }
        continuing {
            let _e580 = i_5;
            i_5 = (_e580 + 1i);
        }
    }
    let _e582 = rest;
    if (_e582 > 0f) {
        let _e584 = rest;
        let _e585 = intensity;
        let _e587 = r_2;
        param_73 = _e587;
        let _e588 = pitch_3;
        param_74 = _e588;
        let _e589 = environmentFace_u0028_vf3_u003b_f1_u003b((&param_73), (&param_74));
        param_75 = _e589;
        param_76 = 0f;
        let _e590 = (*roughness_3);
        param_77 = _e590;
        let _e591 = grid_2;
        param_78 = _e591;
        let _e592 = layerSpecular_u0028_vf2_u003b_f1_u003b_f1_u003b_vf2_u003b((&param_75), (&param_76), (&param_77), (&param_78));
        let _e594 = prefiltered;
        prefiltered = (_e594 + (_e592 * (_e584 * _e585)));
        let _e596 = rest;
        let _e597 = intensity;
        let _e599 = (*n_8);
        param_79 = _e599;
        let _e600 = pitch_3;
        param_80 = _e600;
        let _e601 = environmentFace_u0028_vf3_u003b_f1_u003b((&param_79), (&param_80));
        param_81 = _e601;
        param_82 = 0f;
        let _e602 = grid_2;
        param_83 = _e602;
        let _e603 = layerDiffuse_u0028_vf2_u003b_f1_u003b_vf2_u003b((&param_81), (&param_82), (&param_83));
        let _e605 = irradianceOverPi;
        irradianceOverPi = (_e605 + (_e603 * (_e596 * _e597)));
    }
    let _e607 = prefiltered;
    let _e608 = traced;
    let _e611 = traced[3u];
    prefiltered = mix(_e607, _e608.xyz, vec3(_e611));
    let _e614 = (*n_8);
    let _e615 = (*v_4);
    let _e618 = (*roughness_3);
    param_84 = vec2<f32>(clamp(dot(_e614, _e615), 0f, 1f), _e618);
    let _e620 = pitch_3;
    param_85 = _e620;
    let _e621 = innerTile_u0028_vf2_u003b_f1_u003b((&param_84), (&param_85));
    lut = _e621;
    let _e622 = lut;
    let _e624 = grid_2;
    let _e626 = textureSampleLevel(environmentMapTexture, environmentMapSampler, ((_e622 + vec2<f32>(0f, 7f)) / _e624), 0f);
    ab_1 = _e626.xy;
    let _e628 = (*base_2);
    let _e629 = (*metallic_1);
    f0_ = mix(vec3<f32>(0.04f, 0.04f, 0.04f), _e628, vec3(_e629));
    let _e632 = f0_;
    let _e634 = ab_1[0u];
    let _e637 = ab_1[1u];
    f_3 = ((_e632 * _e634) + vec3(_e637));
    let _e640 = (*ao_1);
    let _e641 = prefiltered;
    let _e643 = f_3;
    (*reflection_1) = ((_e641 * _e640) * _e643);
    let _e645 = (*reflection_1);
    let _e646 = (*ao_1);
    let _e647 = irradianceOverPi;
    let _e649 = (*base_2);
    let _e651 = (*metallic_1);
    let _e654 = f_3;
    return (_e645 + ((((_e647 * _e646) * _e649) * (1f - _e651)) * (vec3(1f) - _e654)));
}

fn unitOr_u0028_vf3_u003b_vf3_u003b(v_5: ptr<function, vec3<f32>>, fallback: ptr<function, vec3<f32>>) -> vec3<f32> {
    var length2_: f32;
    var local_11: vec3<f32>;

    let _e370 = (*v_5);
    let _e371 = (*v_5);
    length2_ = dot(_e370, _e371);
    let _e373 = length2_;
    if (_e373 > 0.00000000000000000001f) {
        let _e375 = (*v_5);
        let _e376 = length2_;
        local_11 = (_e375 * inverseSqrt(_e376));
    } else {
        let _e379 = (*fallback);
        local_11 = _e379;
    }
    let _e380 = local_11;
    return _e380;
}

fn localVisibility_u0028_i1_u003b_b1_u003b_vf3_u003b_vf3_u003b_f1_u003b_f1_u003b(slot: ptr<function, i32>, spot: ptr<function, bool>, position: ptr<function, vec3<f32>>, l_3: ptr<function, vec3<f32>>, distanceToLight: ptr<function, f32>, outerCos: ptr<function, f32>) -> f32 {
    var size_3: vec2<f32>;
    var tile: vec2<f32>;
    var footprint: f32;
    var normal: vec3<f32>;
    var param_86: vec3<f32>;
    var param_87: vec3<f32>;
    var nl: f32;
    var receiver: vec3<f32>;
    var face_3: i32;
    var local_12: i32;
    var param_88: vec3<f32>;
    var clip_4: vec4<f32>;
    var p_11: vec3<f32>;
    var uv_6: vec2<f32>;
    var texel_1: vec2<f32>;
    var first: vec2<f32>;
    var origin: vec2<f32>;
    var lo_4: vec2<f32>;
    var hi_4: vec2<f32>;
    var f_4: vec2<f32>;
    var z_2: f32;
    var a_3: f32;
    var b_2: f32;
    var c_9: f32;
    var d_7: f32;
    var phi_2223_: bool;
    var phi_2234_: bool;

    let _e397 = textureDimensions(localShadowMapTexture, 0i);
    size_3 = vec2<f32>(vec2<i32>(_e397));
    let _e400 = size_3;
    tile = (_e400 / vec2<f32>(6f, 4f));
    let _e402 = (*distanceToLight);
    let _e405 = tile[0u];
    footprint = ((2f * _e402) / _e405);
    let _e407 = (*spot);
    if _e407 {
        let _e408 = (*outerCos);
        let _e409 = (*outerCos);
        let _e414 = (*outerCos);
        let _e418 = footprint;
        footprint = (_e418 * min(1f, (sqrt(max(0f, (1f - (_e408 * _e409)))) / max(0.001f, _e414))));
    }
    let _e420 = surfaceNormal_1;
    param_86 = _e420;
    param_87 = vec3<f32>(0f, 1f, 0f);
    let _e421 = unitOr_u0028_vf3_u003b_vf3_u003b((&param_86), (&param_87));
    normal = _e421;
    let _e422 = normal;
    let _e423 = (*l_3);
    nl = dot(_e422, _e423);
    let _e425 = nl;
    if (_e425 < 0f) {
        let _e427 = normal;
        normal = -(_e427);
    }
    let _e429 = world_1;
    let _e430 = footprint;
    let _e431 = normal;
    let _e432 = nl;
    let _e433 = nl;
    let _e439 = (*l_3);
    receiver = (_e429 + (((_e431 * sqrt(max(0f, (1f - (_e432 * _e433))))) + (_e439 * 0.125f)) * _e430));
    let _e444 = (*spot);
    if _e444 {
        local_12 = 0i;
    } else {
        let _e445 = receiver;
        let _e446 = (*position);
        param_88 = (_e445 - _e446);
        let _e448 = pointFace_u0028_vf3_u003b((&param_88));
        local_12 = _e448;
    }
    let _e449 = local_12;
    face_3 = _e449;
    let _e450 = (*slot);
    let _e452 = face_3;
    let _e456 = unnamed.localMatrices[((6i * _e450) + _e452)];
    let _e457 = receiver;
    clip_4 = (_e456 * vec4<f32>(_e457.x, _e457.y, _e457.z, 1f));
    let _e464 = clip_4[3u];
    if (_e464 <= 0f) {
        return 1f;
    }
    let _e466 = clip_4;
    let _e469 = clip_4[3u];
    p_11 = (_e466.xyz / vec3(_e469));
    let _e473 = p_11[2u];
    let _e474 = (_e473 < 0f);
    phi_2223_ = _e474;
    if !(_e474) {
        let _e477 = p_11[2u];
        phi_2223_ = (_e477 > 1f);
    }
    let _e480 = phi_2223_;
    phi_2234_ = _e480;
    if !(_e480) {
        let _e482 = p_11;
        phi_2234_ = any((abs(_e482.xy) > vec2<f32>(1.00001f, 1.00001f)));
    }
    let _e488 = phi_2234_;
    if _e488 {
        return 1f;
    }
    let _e489 = p_11;
    uv_6 = ((_e489.xy * 0.5f) + vec2(0.5f));
    let _e495 = uv_6[1u];
    uv_6[1u] = (1f - _e495);
    let _e498 = uv_6;
    let _e499 = tile;
    texel_1 = ((_e498 * _e499) - vec2(0.5f));
    let _e503 = texel_1;
    first = (floor(_e503) + vec2(0.5f));
    let _e507 = tile;
    let _e508 = face_3;
    let _e510 = (*slot);
    origin = (_e507 * vec2<f32>(f32(_e508), f32(_e510)));
    let _e514 = origin;
    let _e515 = first;
    let _e516 = tile;
    let _e521 = size_3;
    lo_4 = ((_e514 + clamp(_e515, vec2<f32>(0.5f, 0.5f), (_e516 - vec2(0.5f)))) / _e521);
    let _e523 = origin;
    let _e524 = first;
    let _e527 = tile;
    let _e532 = size_3;
    hi_4 = ((_e523 + clamp((_e524 + vec2(1f)), vec2<f32>(0.5f, 0.5f), (_e527 - vec2(0.5f)))) / _e532);
    let _e534 = texel_1;
    f_4 = fract(_e534);
    let _e537 = p_11[2u];
    z_2 = (_e537 - 0.0000005f);
    let _e539 = z_2;
    let _e540 = lo_4;
    let _e541 = textureSampleLevel(localShadowMapTexture, localShadowMapSampler, _e540, 0f);
    a_3 = step(_e539, _e541.x);
    let _e544 = z_2;
    let _e546 = hi_4[0u];
    let _e548 = lo_4[1u];
    let _e550 = textureSampleLevel(localShadowMapTexture, localShadowMapSampler, vec2<f32>(_e546, _e548), 0f);
    b_2 = step(_e544, _e550.x);
    let _e553 = z_2;
    let _e555 = lo_4[0u];
    let _e557 = hi_4[1u];
    let _e559 = textureSampleLevel(localShadowMapTexture, localShadowMapSampler, vec2<f32>(_e555, _e557), 0f);
    c_9 = step(_e553, _e559.x);
    let _e562 = z_2;
    let _e563 = hi_4;
    let _e564 = textureSampleLevel(localShadowMapTexture, localShadowMapSampler, _e563, 0f);
    d_7 = step(_e562, _e564.x);
    let _e567 = a_3;
    let _e568 = b_2;
    let _e570 = f_4[0u];
    let _e572 = c_9;
    let _e573 = d_7;
    let _e575 = f_4[0u];
    let _e578 = f_4[1u];
    return mix(mix(_e567, _e568, _e570), mix(_e572, _e573, _e575), _e578);
}

fn lightTexel_u0028_i1_u003b(index: ptr<function, i32>) -> vec4<f32> {
    let _e367 = (*index);
    let _e369 = (*index);
    let _e373 = textureLoad(localLightDataTexture, vec2<i32>((_e367 & 255i), (_e369 >> u32(8i))), 0i);
    return _e373;
}

fn directBrdf_u0028_vf3_u003b_f1_u003b_f1_u003b_vf3_u003b_vf3_u003b_vf3_u003b(base_3: ptr<function, vec3<f32>>, metallic_2: ptr<function, f32>, roughness_4: ptr<function, f32>, n_9: ptr<function, vec3<f32>>, v_6: ptr<function, vec3<f32>>, l_4: ptr<function, vec3<f32>>) -> vec3<f32> {
    var h_3: vec3<f32>;
    var param_89: vec3<f32>;
    var param_90: vec3<f32>;
    var nl_1: f32;
    var nv_1: f32;
    var nh: f32;
    var vh: f32;
    var alpha: f32;
    var a2_: f32;
    var f_5: f32;
    var distribution: f32;
    var smith: f32;
    var specular: f32;
    var local_13: f32;
    var schlick: f32;
    var dielectric: vec3<f32>;
    var metal: vec3<f32>;

    let _e389 = (*v_6);
    let _e390 = (*l_4);
    param_89 = (_e389 + _e390);
    let _e392 = (*n_9);
    param_90 = _e392;
    let _e393 = unitOr_u0028_vf3_u003b_vf3_u003b((&param_89), (&param_90));
    h_3 = _e393;
    let _e394 = (*n_9);
    let _e395 = (*l_4);
    nl_1 = clamp(dot(_e394, _e395), 0f, 1f);
    let _e398 = (*n_9);
    let _e399 = (*v_6);
    nv_1 = clamp(dot(_e398, _e399), 0f, 1f);
    let _e402 = (*n_9);
    let _e403 = h_3;
    nh = clamp(dot(_e402, _e403), 0f, 1f);
    let _e406 = (*v_6);
    let _e407 = h_3;
    vh = clamp(dot(_e406, _e407), 0f, 1f);
    let _e410 = (*roughness_4);
    let _e411 = (*roughness_4);
    alpha = (_e410 * _e411);
    let _e413 = alpha;
    let _e414 = alpha;
    a2_ = (_e413 * _e414);
    let _e416 = nh;
    let _e417 = nh;
    let _e420 = a2_;
    let _e421 = nh;
    let _e423 = nh;
    f_5 = ((1f - (_e416 * _e417)) + ((_e420 * _e421) * _e423));
    let _e426 = a2_;
    let _e427 = f_5;
    let _e429 = f_5;
    distribution = (_e426 / ((3.1415927f * _e427) * _e429));
    let _e432 = nl_1;
    let _e433 = nv_1;
    let _e434 = nv_1;
    let _e436 = a2_;
    let _e439 = a2_;
    let _e443 = nv_1;
    let _e444 = nl_1;
    let _e445 = nl_1;
    let _e447 = a2_;
    let _e450 = a2_;
    smith = ((_e432 * sqrt((((_e433 * _e434) * (1f - _e436)) + _e439))) + (_e443 * sqrt((((_e444 * _e445) * (1f - _e447)) + _e450))));
    let _e455 = smith;
    if (_e455 > 0f) {
        let _e457 = distribution;
        let _e458 = smith;
        local_13 = (_e457 * (0.5f / _e458));
    } else {
        local_13 = 0f;
    }
    let _e461 = local_13;
    specular = _e461;
    let _e462 = vh;
    schlick = pow((1f - _e462), 5f);
    let _e465 = (*base_3);
    let _e468 = specular;
    let _e470 = schlick;
    dielectric = mix((_e465 / vec3(3.1415927f)), vec3(_e468), vec3((0.04f + (0.96f * _e470))));
    let _e475 = (*base_3);
    let _e476 = schlick;
    let _e479 = specular;
    metal = (mix(_e475, vec3<f32>(1f, 1f, 1f), vec3(_e476)) * _e479);
    let _e481 = nl_1;
    let _e483 = dielectric;
    let _e484 = metal;
    let _e485 = (*metallic_2);
    return (mix(_e483, _e484, vec3(_e485)) * (3.1415927f * _e481));
}

fn ripples_u0028_vf2_u003b_f1_u003b(xz_1: ptr<function, vec2<f32>>, time_2: ptr<function, f32>) -> vec2<f32> {
    var slope_1: vec2<f32>;
    var layer_4: i32;
    var p_12: vec2<f32>;
    var cell: vec2<f32>;
    var seed: f32;
    var param_91: vec2<f32>;
    var center_1: vec2<f32>;
    var param_92: vec2<f32>;
    var age: f32;
    var d_8: vec2<f32>;
    var r_3: f32;
    var ring: f32;
    var wave: f32;
    var local_14: vec2<f32>;

    slope_1 = vec2<f32>(0f, 0f);
    layer_4 = 0i;
    loop {
        let _e382 = layer_4;
        if (_e382 < 2i) {
            let _e384 = (*xz_1);
            let _e386 = layer_4;
            let _e389 = layer_4;
            p_12 = ((_e384 * 3.1f) + vec2<f32>((f32(_e386) * 17.3f), (f32(_e389) * 7.9f)));
            let _e394 = p_12;
            cell = floor(_e394);
            let _e396 = cell;
            let _e397 = layer_4;
            param_91 = (_e396 + vec2((f32(_e397) * 31f)));
            let _e402 = hash21_u0028_vf2_u003b((&param_91));
            seed = _e402;
            let _e403 = cell;
            let _e406 = seed;
            let _e407 = cell;
            param_92 = (_e407 + vec2(5.7f));
            let _e410 = hash21_u0028_vf2_u003b((&param_92));
            center_1 = ((_e403 + vec2(0.25f)) + (vec2<f32>(_e406, _e410) * 0.5f));
            let _e414 = (*time_2);
            let _e416 = seed;
            age = fract(((_e414 * 1.1f) + (_e416 * 7.3f)));
            let _e420 = p_12;
            let _e421 = center_1;
            d_8 = (_e420 - _e421);
            let _e423 = d_8;
            r_3 = length(_e423);
            let _e425 = r_3;
            let _e426 = age;
            ring = (_e425 - (_e426 * 0.45f));
            let _e429 = ring;
            let _e432 = ring;
            let _e434 = ring;
            let _e439 = age;
            wave = ((sin((_e429 * 42f)) * exp(((-(_e432) * _e434) * 160f))) * (1f - _e439));
            let _e442 = r_3;
            if (_e442 > 0.0001f) {
                let _e444 = d_8;
                let _e445 = r_3;
                let _e448 = wave;
                local_14 = ((_e444 / vec2(_e445)) * _e448);
            } else {
                local_14 = vec2<f32>(0f, 0f);
            }
            let _e450 = local_14;
            let _e451 = slope_1;
            slope_1 = (_e451 + _e450);
            continue;
        } else {
            break;
        }
        continuing {
            let _e453 = layer_4;
            layer_4 = (_e453 + 1i);
        }
    }
    let _e455 = slope_1;
    return (_e455 * 0.5f);
}

fn applyWeather_u0028_vf3_u003b_f1_u003b_f1_u003b_f1_u003b_vf3_u003b_vf3_u003b(base_4: ptr<function, vec3<f32>>, metallic_3: ptr<function, f32>, roughness_5: ptr<function, f32>, ao_2: ptr<function, f32>, n_10: ptr<function, vec3<f32>>, geometric: ptr<function, vec3<f32>>) {
    var cover_2: f32;
    var param_93: vec3<f32>;
    var wet: f32;
    var snow: f32;
    var puddles: f32;
    var rain: f32;
    var up_1: f32;
    var xz_2: vec2<f32>;
    var pattern: f32;
    var param_94: vec2<f32>;
    var param_95: vec2<f32>;
    var param_96: vec2<f32>;
    var w_1: f32;
    var water: f32;
    var slope_2: vec2<f32>;
    var local_15: vec2<f32>;
    var param_97: vec2<f32>;
    var param_98: f32;
    var lying: f32;
    var param_99: vec2<f32>;

    let _e392 = world_1;
    param_93 = _e392;
    let _e393 = shelterCover_u0028_vf3_u003b((&param_93));
    cover_2 = _e393;
    let _e397 = unnamed.weatherData[0i][0u];
    let _e401 = unnamed.weatherData[1i][0u];
    let _e402 = cover_2;
    wet = mix(_e397, _e401, _e402);
    let _e407 = unnamed.weatherData[0i][2u];
    let _e411 = unnamed.weatherData[1i][1u];
    let _e412 = cover_2;
    snow = mix(_e407, _e411, _e412);
    let _e417 = unnamed.weatherData[0i][1u];
    let _e418 = cover_2;
    puddles = (_e417 * (1f - _e418));
    let _e424 = unnamed.weatherData[0i][3u];
    let _e425 = cover_2;
    rain = (_e424 * (1f - _e425));
    let _e429 = (*geometric)[1u];
    up_1 = clamp(_e429, 0f, 1f);
    let _e431 = world_1;
    let _e436 = unnamed.weatherData[2i][3u];
    xz_2 = (_e431.xz / vec2(max(_e436, 0.001f)));
    let _e440 = xz_2;
    param_94 = _e440;
    let _e441 = noise2_u0028_vf2_u003b((&param_94));
    let _e443 = xz_2;
    param_95 = ((_e443 * 2.7f) + vec2(3.1f));
    let _e447 = noise2_u0028_vf2_u003b((&param_95));
    let _e450 = xz_2;
    param_96 = ((_e450 * 7.3f) + vec2(1.7f));
    let _e454 = noise2_u0028_vf2_u003b((&param_96));
    pattern = (((0.62f * _e441) + (0.26f * _e447)) + (0.12f * _e454));
    let _e457 = wet;
    if (_e457 > 0f) {
        let _e459 = wet;
        let _e460 = up_1;
        let _e464 = pattern;
        w_1 = ((_e459 * (0.45f + (0.55f * _e460))) * (0.85f + (0.3f * _e464)));
        let _e468 = w_1;
        w_1 = clamp(_e468, 0f, 1f);
        let _e470 = w_1;
        let _e472 = (*metallic_3);
        let _e476 = (*base_4);
        (*base_4) = (_e476 * (1f - ((0.5f * _e470) * (1f - _e472))));
        let _e478 = (*roughness_5);
        let _e479 = (*roughness_5);
        let _e481 = w_1;
        (*roughness_5) = mix(_e478, min(_e479, 0.12f), _e481);
    }
    let _e483 = puddles;
    let _e485 = up_1;
    if ((_e483 > 0f) && (_e485 > 0.9f)) {
        let _e488 = puddles;
        let _e491 = puddles;
        let _e494 = pattern;
        let _e497 = up_1;
        water = (smoothstep(((1f - _e488) - 0.04f), ((1f - _e491) + 0.04f), (1f - _e494)) * smoothstep(0.9f, 0.97f, _e497));
        let _e500 = water;
        let _e502 = (*metallic_3);
        let _e506 = (*base_4);
        (*base_4) = (_e506 * (1f - ((0.35f * _e500) * (1f - _e502))));
        let _e508 = (*metallic_3);
        let _e509 = water;
        (*metallic_3) = mix(_e508, 0f, _e509);
        let _e511 = (*roughness_5);
        let _e512 = water;
        (*roughness_5) = mix(_e511, 0.02f, _e512);
        let _e514 = (*ao_2);
        let _e515 = water;
        (*ao_2) = mix(_e514, 1f, _e515);
        let _e517 = rain;
        if (_e517 > 0f) {
            let _e519 = rain;
            let _e520 = world_1;
            param_97 = _e520.xz;
            let _e523 = camera_1[3u];
            param_98 = _e523;
            let _e524 = ripples_u0028_vf2_u003b_f1_u003b((&param_97), (&param_98));
            local_15 = (_e524 * _e519);
        } else {
            local_15 = vec2<f32>(0f, 0f);
        }
        let _e526 = local_15;
        slope_2 = _e526;
        let _e527 = (*n_10);
        let _e529 = slope_2[0u];
        let _e532 = slope_2[1u];
        let _e536 = water;
        (*n_10) = normalize(mix(_e527, normalize(vec3<f32>(-(_e529), 1f, -(_e532))), vec3(_e536)));
    }
    let _e540 = snow;
    if (_e540 > 0f) {
        let _e542 = up_1;
        let _e544 = snow;
        let _e547 = snow;
        let _e550 = pattern;
        let _e553 = world_1;
        param_99 = (_e553.xz * 9.1f);
        let _e556 = noise2_u0028_vf2_u003b((&param_99));
        lying = (smoothstep(0.35f, 0.8f, _e542) * smoothstep(((1f - _e544) - 0.1f), ((1f - _e547) + 0.1f), ((1f - (0.5f * _e550)) - (0.5f * _e556))));
        let _e561 = (*base_4);
        let _e562 = lying;
        (*base_4) = mix(_e561, vec3<f32>(0.88f, 0.9f, 0.93f), vec3(_e562));
        let _e565 = (*metallic_3);
        let _e566 = lying;
        (*metallic_3) = mix(_e565, 0f, _e566);
        let _e568 = (*roughness_5);
        let _e569 = lying;
        (*roughness_5) = mix(_e568, 0.7f, _e569);
        let _e571 = (*ao_2);
        let _e572 = lying;
        (*ao_2) = mix(_e571, 1f, _e572);
        let _e574 = (*n_10);
        let _e575 = (*geometric);
        let _e576 = lying;
        (*n_10) = normalize(mix(_e574, _e575, vec3(_e576)));
    }
    return;
}

fn mappedNormal_u0028_vf3_u003b_vf3_u003b(n_11: ptr<function, vec3<f32>>, sampleRGB: ptr<function, vec3<f32>>) -> vec3<f32> {
    var dx: vec3<f32>;
    var dy: vec3<f32>;
    var uvX: vec2<f32>;
    var uvY: vec2<f32>;
    var det_1: f32;
    var du: vec3<f32>;
    var dv: vec3<f32>;
    var tangent: vec3<f32>;
    var bitangent: vec3<f32>;
    var handedness: f32;
    var local_16: vec3<f32>;
    var param_100: vec3<f32>;
    var param_101: vec3<f32>;

    let _e381 = world_1;
    let _e382 = dpdx(_e381);
    dx = _e382;
    let _e383 = world_1;
    let _e384 = dpdy(_e383);
    dy = _e384;
    let _e385 = coord_1;
    let _e386 = dpdx(_e385);
    uvX = _e386;
    let _e387 = coord_1;
    let _e388 = dpdy(_e387);
    uvY = _e388;
    let _e390 = uvX[0u];
    let _e392 = uvY[1u];
    let _e395 = uvX[1u];
    let _e397 = uvY[0u];
    det_1 = ((_e390 * _e392) - (_e395 * _e397));
    let _e400 = det_1;
    let _e401 = det_1;
    let _e403 = uvX;
    let _e404 = uvX;
    let _e407 = uvY;
    let _e408 = uvY;
    if ((_e400 * _e401) <= ((0.0000000001f * dot(_e403, _e404)) * dot(_e407, _e408))) {
        let _e412 = (*n_11);
        return _e412;
    }
    let _e413 = dx;
    let _e415 = uvY[1u];
    let _e417 = dy;
    let _e419 = uvX[1u];
    let _e422 = det_1;
    du = (((_e413 * _e415) - (_e417 * _e419)) * sign(_e422));
    let _e425 = dy;
    let _e427 = uvX[0u];
    let _e429 = dx;
    let _e431 = uvY[0u];
    let _e434 = det_1;
    dv = (((_e425 * _e427) - (_e429 * _e431)) * sign(_e434));
    let _e437 = du;
    let _e438 = (*n_11);
    let _e439 = (*n_11);
    let _e440 = du;
    tangent = (_e437 - (_e438 * dot(_e439, _e440)));
    let _e444 = tangent;
    let _e445 = tangent;
    let _e447 = du;
    let _e448 = du;
    if (dot(_e444, _e445) <= (0.0000000001f * dot(_e447, _e448))) {
        let _e452 = (*n_11);
        return _e452;
    }
    let _e453 = tangent;
    tangent = normalize(_e453);
    let _e455 = (*n_11);
    let _e456 = tangent;
    bitangent = cross(_e455, _e456);
    let _e458 = bitangent;
    let _e459 = dv;
    handedness = dot(_e458, _e459);
    let _e461 = handedness;
    let _e462 = handedness;
    let _e464 = dv;
    let _e465 = dv;
    if ((_e461 * _e462) <= (0.0000000001f * dot(_e464, _e465))) {
        let _e469 = (*n_11);
        return _e469;
    }
    let _e470 = (*sampleRGB);
    local_16 = ((_e470 * 2f) - vec3(1f));
    let _e475 = emissionNormal_1[3u];
    let _e476 = local_16;
    let _e478 = (_e476.xy * _e475);
    local_16[0u] = _e478.x;
    local_16[1u] = _e478.y;
    let _e483 = tangent;
    let _e485 = local_16[0u];
    let _e487 = bitangent;
    let _e488 = handedness;
    let _e492 = local_16[1u];
    let _e495 = (*n_11);
    let _e497 = local_16[2u];
    param_100 = (((_e483 * _e485) + ((_e487 * sign(_e488)) * _e492)) + (_e495 * _e497));
    let _e500 = (*n_11);
    param_101 = _e500;
    let _e501 = unitOr_u0028_vf3_u003b_vf3_u003b((&param_100), (&param_101));
    return _e501;
}

fn physicalColor_u0028_() -> vec4<f32> {
    var base_5: vec4<f32>;
    var emission: vec3<f32>;
    var orm: vec3<f32>;
    var n_12: vec3<f32>;
    var param_102: vec3<f32>;
    var param_103: vec3<f32>;
    var dpdx_3: vec3<f32>;
    var dpdy_3: vec3<f32>;
    var tile_1: vec2<f32>;
    var edge_3: vec2<f32>;
    var uv_7: vec2<f32>;
    var colorMap: vec4<f32>;
    var param_104: vec3<f32>;
    var param_105: vec3<f32>;
    var param_106: vec3<f32>;
    var param_107: vec3<f32>;
    var metallic_4: f32;
    var roughness_6: f32;
    var ao_3: f32;
    var weather: bool;
    var b_3: vec3<f32>;
    var param_108: vec3<f32>;
    var param_109: vec3<f32>;
    var param_110: vec3<f32>;
    var param_111: f32;
    var param_112: f32;
    var param_113: f32;
    var param_114: vec3<f32>;
    var param_115: vec3<f32>;
    var shadedBase: vec3<f32>;
    var v_7: vec3<f32>;
    var param_116: vec3<f32>;
    var param_117: vec3<f32>;
    var l_5: vec3<f32>;
    var param_118: vec3<f32>;
    var param_119: vec3<f32>;
    var shadow_1: f32;
    var param_120: vec3<f32>;
    var param_121: vec3<f32>;
    var param_122: vec3<f32>;
    var param_123: vec3<f32>;
    var param_124: vec3<f32>;
    var direct_1: vec3<f32>;
    var param_125: vec3<f32>;
    var param_126: f32;
    var param_127: f32;
    var param_128: vec3<f32>;
    var param_129: vec3<f32>;
    var param_130: vec3<f32>;
    var first_1: i32;
    var count_3: i32;
    var clustered: bool;
    var grid_3: vec4<f32>;
    var slices: vec4<f32>;
    var ndc_7: vec2<f32>;
    var tile_2: vec2<i32>;
    var range: f32;
    var slice: i32;
    var local_17: i32;
    var cluster: i32;
    var ranges: vec4<f32>;
    var param_131: i32;
    var entry: vec2<f32>;
    var local_18: vec2<f32>;
    var k_4: i32;
    var item: i32;
    var i_6: i32;
    var param_132: i32;
    var offset_1: i32;
    var source: vec4<f32>;
    var param_133: i32;
    var intensity_1: vec4<f32>;
    var param_134: i32;
    var delta: vec3<f32>;
    var d2_: f32;
    var r2_: f32;
    var toward: vec3<f32>;
    var ratio: f32;
    var cutoff: f32;
    var attenuation: f32;
    var spot_1: bool;
    var cone: vec4<f32>;
    var param_135: i32;
    var settings_1: vec4<f32>;
    var param_136: i32;
    var angle: f32;
    var param_137: i32;
    var param_138: bool;
    var param_139: vec3<f32>;
    var param_140: vec3<f32>;
    var param_141: f32;
    var param_142: f32;
    var param_143: vec3<f32>;
    var param_144: f32;
    var param_145: f32;
    var param_146: vec3<f32>;
    var param_147: vec3<f32>;
    var param_148: vec3<f32>;
    var ambient_1: vec3<f32>;
    var reflection_2: vec3<f32>;
    var param_149: vec3<f32>;
    var param_150: f32;
    var param_151: f32;
    var param_152: f32;
    var param_153: vec3<f32>;
    var param_154: vec3<f32>;
    var param_155: vec3<f32>;
    var flash_1: vec3<f32>;
    var param_156: vec3<f32>;
    var param_157: f32;
    var param_158: f32;
    var param_159: vec3<f32>;
    var view_1: i32;
    var param_160: i32;
    var param_161: vec3<f32>;
    var param_162: vec3<f32>;
    var param_163: f32;
    var param_164: vec3<f32>;
    var param_165: vec3<f32>;
    var param_166: vec3<f32>;
    var param_167: f32;
    var radiance: vec3<f32>;
    var param_168: vec3<f32>;
    var param_169: vec3<f32>;
    var phi_4293_: bool;

    let _e490 = baseFactor_1;
    let _e491 = albedo_1;
    base_5 = (_e490 * _e491);
    let _e493 = emissionNormal_1;
    emission = _e493.xyz;
    orm = vec3<f32>(1f, 1f, 1f);
    let _e495 = surfaceNormal_1;
    param_102 = _e495;
    param_103 = vec3<f32>(0f, 1f, 0f);
    let _e496 = unitOr_u0028_vf3_u003b_vf3_u003b((&param_102), (&param_103));
    n_12 = _e496;
    let _e497 = world_1;
    let _e498 = dpdx(_e497);
    dpdx_3 = _e498;
    let _e499 = world_1;
    let _e500 = dpdy(_e499);
    dpdy_3 = _e500;
    let _e502 = metalRoughOcclusion_1[3u];
    if (_e502 > 0.5f) {
        let _e504 = mapRegion_1;
        tile_1 = (_e504.zw * 0.5f);
        let _e507 = textureDimensions(atlasTexture, 0i);
        edge_3 = (vec2(0.5f) / vec2<f32>(vec2<i32>(_e507)));
        let _e512 = mapRegion_1;
        let _e514 = coord_1;
        let _e515 = tile_1;
        let _e517 = edge_3;
        let _e518 = edge_3;
        let _e519 = tile_1;
        let _e520 = edge_3;
        uv_7 = (_e512.xy + clamp((_e514 * _e515), _e517, max(_e518, (_e519 - _e520))));
        let _e525 = uv_7;
        let _e526 = textureSample(atlasTexture, atlasSampler, _e525);
        colorMap = _e526;
        let _e527 = colorMap;
        param_104 = _e527.xyz;
        let _e529 = srgbToLinear_u0028_vf3_u003b((&param_104));
        let _e531 = colorMap[3u];
        let _e536 = base_5;
        base_5 = (_e536 * vec4<f32>(_e529.x, _e529.y, _e529.z, _e531));
        let _e538 = uv_7;
        let _e540 = tile_1[0u];
        let _e543 = textureSample(atlasTexture, atlasSampler, (_e538 + vec2<f32>(_e540, 0f)));
        let _e544 = n_12;
        param_105 = _e544;
        param_106 = _e543.xyz;
        let _e546 = mappedNormal_u0028_vf3_u003b_vf3_u003b((&param_105), (&param_106));
        n_12 = _e546;
        let _e547 = uv_7;
        let _e549 = tile_1[1u];
        let _e552 = textureSample(atlasTexture, atlasSampler, (_e547 + vec2<f32>(0f, _e549)));
        orm = _e552.xyz;
        let _e554 = uv_7;
        let _e555 = tile_1;
        let _e557 = textureSample(atlasTexture, atlasSampler, (_e554 + _e555));
        param_107 = _e557.xyz;
        let _e559 = srgbToLinear_u0028_vf3_u003b((&param_107));
        let _e560 = emission;
        emission = (_e560 * _e559);
    }
    let _e563 = metalRoughOcclusion_1[0u];
    let _e565 = orm[2u];
    metallic_4 = clamp((_e563 * _e565), 0f, 1f);
    let _e569 = metalRoughOcclusion_1[1u];
    let _e571 = orm[1u];
    roughness_6 = clamp((_e569 * _e571), 0.045f, 1f);
    let _e575 = orm[0u];
    let _e577 = metalRoughOcclusion_1[2u];
    ao_3 = mix(1f, _e575, _e577);
    let _e582 = unnamed.weatherData[1i][3u];
    let _e583 = (_e582 > 0f);
    phi_4293_ = _e583;
    if !(_e583) {
        let _e587 = unnamed.weatherData[0i];
        let _e590 = unnamed.weatherData[0i];
        let _e595 = unnamed.weatherData[1i][0u];
        let _e600 = unnamed.weatherData[1i][1u];
        phi_4293_ = (((dot(_e587, _e590) + _e595) + _e600) > 0f);
    }
    let _e604 = phi_4293_;
    weather = _e604;
    if NO_WEATHER {
        weather = false;
    }
    let _e605 = weather;
    if _e605 {
        let _e606 = base_5;
        b_3 = _e606.xyz;
        let _e608 = surfaceNormal_1;
        param_108 = _e608;
        param_109 = vec3<f32>(0f, 1f, 0f);
        let _e609 = unitOr_u0028_vf3_u003b_vf3_u003b((&param_108), (&param_109));
        let _e610 = b_3;
        param_110 = _e610;
        let _e611 = metallic_4;
        param_111 = _e611;
        let _e612 = roughness_6;
        param_112 = _e612;
        let _e613 = ao_3;
        param_113 = _e613;
        let _e614 = n_12;
        param_114 = _e614;
        param_115 = _e609;
        applyWeather_u0028_vf3_u003b_f1_u003b_f1_u003b_f1_u003b_vf3_u003b_vf3_u003b((&param_110), (&param_111), (&param_112), (&param_113), (&param_114), (&param_115));
        let _e615 = param_110;
        b_3 = _e615;
        let _e616 = param_111;
        metallic_4 = _e616;
        let _e617 = param_112;
        roughness_6 = _e617;
        let _e618 = param_113;
        ao_3 = _e618;
        let _e619 = param_114;
        n_12 = _e619;
        let _e620 = b_3;
        base_5[0u] = _e620.x;
        base_5[1u] = _e620.y;
        base_5[2u] = _e620.z;
    }
    let _e627 = base_5;
    shadedBase = _e627.xyz;
    let _e629 = camera_1;
    let _e631 = world_1;
    param_116 = (_e629.xyz - _e631);
    let _e633 = n_12;
    param_117 = _e633;
    let _e634 = unitOr_u0028_vf3_u003b_vf3_u003b((&param_116), (&param_117));
    v_7 = _e634;
    let _e635 = sun_1;
    param_118 = _e635.xyz;
    param_119 = vec3<f32>(0f, 0f, 0f);
    let _e637 = unitOr_u0028_vf3_u003b_vf3_u003b((&param_118), (&param_119));
    l_5 = _e637;
    let _e638 = surfaceNormal_1;
    param_120 = _e638;
    let _e639 = n_12;
    param_121 = _e639;
    let _e640 = unitOr_u0028_vf3_u003b_vf3_u003b((&param_120), (&param_121));
    param_122 = _e640;
    let _e641 = dpdx_3;
    param_123 = _e641;
    let _e642 = dpdy_3;
    param_124 = _e642;
    let _e643 = sunVisibility_u0028_vf3_u003b_vf3_u003b_vf3_u003b((&param_122), (&param_123), (&param_124));
    shadow_1 = _e643;
    let _e644 = shadedBase;
    param_125 = _e644;
    let _e645 = metallic_4;
    param_126 = _e645;
    let _e646 = roughness_6;
    param_127 = _e646;
    let _e647 = n_12;
    param_128 = _e647;
    let _e648 = v_7;
    param_129 = _e648;
    let _e649 = l_5;
    param_130 = _e649;
    let _e650 = directBrdf_u0028_vf3_u003b_f1_u003b_f1_u003b_vf3_u003b_vf3_u003b_vf3_u003b((&param_125), (&param_126), (&param_127), (&param_128), (&param_129), (&param_130));
    let _e651 = shadow_1;
    direct_1 = (_e650 * _e651);
    first_1 = 0i;
    count_3 = 0i;
    let _e656 = unnamed.localLights[0i][0u];
    clustered = (_e656 > 0.5f);
    if NO_LOCAL_LIGHTS {
        clustered = false;
    }
    let _e658 = clustered;
    if _e658 {
        let _e661 = unnamed.localLights[1i];
        grid_3 = _e661;
        let _e664 = unnamed.localLights[2i];
        slices = _e664;
        let _e665 = screenPosition_1;
        let _e668 = screenPosition_1[2u];
        ndc_7 = (_e665.xy / vec2(_e668));
        let _e671 = ndc_7;
        let _e675 = grid_3;
        let _e679 = grid_3;
        tile_2 = vec2<i32>(clamp(floor((((_e671 * 0.5f) + vec2(0.5f)) * _e675.xy)), vec2<f32>(0f, 0f), (_e679.xy - vec2(1f))));
        let _e685 = world_1;
        let _e686 = camera_1;
        range = length((_e685 - _e686.xyz));
        let _e690 = range;
        let _e692 = slices[0u];
        if (_e690 <= _e692) {
            local_17 = 0i;
        } else {
            let _e694 = range;
            let _e696 = slices[0u];
            let _e700 = slices[1u];
            local_17 = i32(floor((log((_e694 / _e696)) * _e700)));
        }
        let _e704 = local_17;
        slice = _e704;
        let _e705 = slice;
        let _e707 = grid_3[2u];
        if (_e705 < i32(_e707)) {
            let _e710 = slice;
            let _e712 = grid_3[1u];
            let _e716 = tile_2[1u];
            let _e719 = grid_3[0u];
            let _e723 = tile_2[0u];
            cluster = ((((_e710 * i32(_e712)) + _e716) * i32(_e719)) + _e723);
            let _e726 = grid_3[3u];
            let _e728 = cluster;
            param_131 = (i32(_e726) + (_e728 / 2i));
            let _e731 = lightTexel_u0028_i1_u003b((&param_131));
            ranges = _e731;
            let _e732 = cluster;
            if ((_e732 & 1i) == 0i) {
                let _e735 = ranges;
                local_18 = _e735.xy;
            } else {
                let _e737 = ranges;
                local_18 = _e737.zw;
            }
            let _e739 = local_18;
            entry = _e739;
            let _e741 = entry[0u];
            first_1 = i32(_e741);
            let _e744 = entry[1u];
            count_3 = i32(_e744);
        }
    }
    k_4 = 0i;
    loop {
        let _e746 = k_4;
        let _e747 = count_3;
        if (_e746 < _e747) {
            let _e749 = first_1;
            let _e750 = k_4;
            item = (_e749 + _e750);
            let _e755 = unnamed.localLights[2i][2u];
            let _e757 = item;
            param_132 = (i32(_e755) + (_e757 / 4i));
            let _e760 = lightTexel_u0028_i1_u003b((&param_132));
            let _e761 = item;
            let _e762 = (_e761 & 3i);
            i_6 = i32(select(select(select(_e760[0i], _e760[1i], (1i == _e762)), _e760[2i], (2i == _e762)), _e760[3i], (3i == _e762)));
            let _e778 = i_6;
            offset_1 = (4i * _e778);
            let _e780 = offset_1;
            param_133 = _e780;
            let _e781 = lightTexel_u0028_i1_u003b((&param_133));
            source = _e781;
            let _e782 = offset_1;
            param_134 = (_e782 + 1i);
            let _e784 = lightTexel_u0028_i1_u003b((&param_134));
            intensity_1 = _e784;
            let _e785 = intensity_1;
            if !(any((_e785.xyz > vec3<f32>(0f, 0f, 0f)))) {
                continue;
            }
            let _e790 = source;
            let _e792 = world_1;
            delta = (_e790.xyz - _e792);
            let _e794 = delta;
            let _e795 = delta;
            d2_ = dot(_e794, _e795);
            let _e798 = source[3u];
            let _e800 = source[3u];
            r2_ = (_e798 * _e800);
            let _e802 = d2_;
            let _e804 = d2_;
            let _e805 = r2_;
            if ((_e802 <= 0.00000000000000000001f) || (_e804 >= _e805)) {
                continue;
            }
            let _e808 = delta;
            let _e809 = d2_;
            toward = (_e808 * inverseSqrt(_e809));
            let _e812 = n_12;
            let _e813 = toward;
            if (dot(_e812, _e813) <= 0f) {
                continue;
            }
            let _e816 = d2_;
            let _e817 = r2_;
            ratio = (_e816 / _e817);
            let _e819 = ratio;
            let _e820 = ratio;
            cutoff = max(0f, (1f - (_e819 * _e820)));
            let _e824 = cutoff;
            let _e825 = cutoff;
            let _e827 = d2_;
            attenuation = ((_e824 * _e825) / max(_e827, 0.0001f));
            let _e831 = intensity_1[3u];
            spot_1 = (_e831 > 0.5f);
            let _e833 = offset_1;
            param_135 = (_e833 + 2i);
            let _e835 = lightTexel_u0028_i1_u003b((&param_135));
            cone = _e835;
            let _e836 = offset_1;
            param_136 = (_e836 + 3i);
            let _e838 = lightTexel_u0028_i1_u003b((&param_136));
            settings_1 = _e838;
            let _e839 = spot_1;
            if _e839 {
                let _e840 = cone;
                let _e842 = toward;
                angle = dot(_e840.xyz, -(_e842));
                let _e845 = angle;
                let _e847 = cone[3u];
                if (_e845 <= _e847) {
                    continue;
                }
                let _e850 = settings_1[0u];
                let _e852 = cone[3u];
                if (_e850 > _e852) {
                    let _e855 = cone[3u];
                    let _e857 = settings_1[0u];
                    let _e858 = angle;
                    let _e860 = attenuation;
                    attenuation = (_e860 * smoothstep(_e855, _e857, _e858));
                }
            }
            let _e863 = settings_1[1u];
            if (_e863 > 0.5f) {
                let _e866 = settings_1[1u];
                let _e869 = d2_;
                param_137 = (i32(_e866) - 1i);
                let _e871 = spot_1;
                param_138 = _e871;
                let _e872 = source;
                param_139 = _e872.xyz;
                let _e874 = toward;
                param_140 = _e874;
                param_141 = sqrt(_e869);
                let _e876 = cone[3u];
                param_142 = _e876;
                let _e877 = localVisibility_u0028_i1_u003b_b1_u003b_vf3_u003b_vf3_u003b_f1_u003b_f1_u003b((&param_137), (&param_138), (&param_139), (&param_140), (&param_141), (&param_142));
                let _e878 = attenuation;
                attenuation = (_e878 * _e877);
            }
            let _e880 = shadedBase;
            param_143 = _e880;
            let _e881 = metallic_4;
            param_144 = _e881;
            let _e882 = roughness_6;
            param_145 = _e882;
            let _e883 = n_12;
            param_146 = _e883;
            let _e884 = v_7;
            param_147 = _e884;
            let _e885 = toward;
            param_148 = _e885;
            let _e886 = directBrdf_u0028_vf3_u003b_f1_u003b_f1_u003b_vf3_u003b_vf3_u003b_vf3_u003b((&param_143), (&param_144), (&param_145), (&param_146), (&param_147), (&param_148));
            let _e887 = intensity_1;
            let _e890 = attenuation;
            let _e893 = direct_1;
            direct_1 = (_e893 + ((_e886 * _e887.xyz) * (_e890 / 3.1415927f)));
            continue;
        } else {
            break;
        }
        continuing {
            let _e895 = k_4;
            k_4 = (_e895 + 1i);
        }
    }
    let _e897 = shadedBase;
    param_149 = _e897;
    let _e898 = metallic_4;
    param_150 = _e898;
    let _e899 = roughness_6;
    param_151 = _e899;
    let _e900 = ao_3;
    param_152 = _e900;
    let _e901 = n_12;
    param_153 = _e901;
    let _e902 = v_7;
    param_154 = _e902;
    let _e903 = indirectLight_u0028_vf3_u003b_f1_u003b_f1_u003b_f1_u003b_vf3_u003b_vf3_u003b_vf3_u003b((&param_149), (&param_150), (&param_151), (&param_152), (&param_153), (&param_154), (&param_155));
    let _e904 = param_155;
    reflection_2 = _e904;
    ambient_1 = _e903;
    let _e905 = shadedBase;
    param_156 = _e905;
    let _e906 = metallic_4;
    param_157 = _e906;
    let _e907 = ao_3;
    param_158 = _e907;
    let _e908 = n_12;
    param_159 = _e908;
    let _e909 = lightningLight_u0028_vf3_u003b_f1_u003b_f1_u003b_vf3_u003b((&param_156), (&param_157), (&param_158), (&param_159));
    flash_1 = _e909;
    let _e910 = debugView_u0028_();
    view_1 = _e910;
    let _e911 = view_1;
    if (_e911 != 0i) {
        let _e913 = direct_1;
        let _e914 = flash_1;
        let _e917 = sun_1[3u];
        let _e919 = ambient_1;
        let _e920 = reflection_2;
        let _e923 = sun_1[3u];
        let _e925 = reflection_2;
        let _e927 = sun_1[3u];
        let _e929 = view_1;
        param_160 = _e929;
        let _e930 = base_5;
        param_161 = _e930.xyz;
        let _e932 = n_12;
        param_162 = _e932;
        let _e933 = roughness_6;
        param_163 = _e933;
        param_164 = ((_e913 + _e914) * _e917);
        param_165 = ((_e919 - _e920) * _e923);
        param_166 = (_e925 * _e927);
        let _e934 = shadow_1;
        param_167 = _e934;
        let _e935 = debugPixel_u0028_i1_u003b_vf3_u003b_vf3_u003b_f1_u003b_vf3_u003b_vf3_u003b_vf3_u003b_f1_u003b((&param_160), (&param_161), (&param_162), (&param_163), (&param_164), (&param_165), (&param_166), (&param_167));
        return _e935;
    }
    let _e936 = flash_1;
    let _e937 = ambient_1;
    ambient_1 = (_e937 + _e936);
    let _e939 = direct_1;
    let _e940 = ambient_1;
    let _e942 = emission;
    param_168 = ((_e939 + _e940) + _e942);
    let _e944 = applyHaze_u0028_vf3_u003b((&param_168));
    let _e946 = sun_1[3u];
    radiance = (_e944 * _e946);
    let _e949 = surfaceMode_1[1u];
    if (_e949 > 0.5f) {
        let _e951 = radiance;
        let _e954 = clamp(_e951, vec3(0f), vec3(65504f));
        let _e956 = base_5[3u];
        return vec4<f32>(_e954.x, _e954.y, _e954.z, _e956);
    }
    let _e961 = radiance;
    param_169 = _e961;
    let _e962 = linearToSrgb_u0028_vf3_u003b((&param_169));
    let _e964 = base_5[3u];
    return vec4<f32>(_e962.x, _e962.y, _e962.z, _e964);
}

fn main_1() {
    var kind: f32;
    var path_1: vec3<f32>;
    var dist_1: f32;
    var ray_1: vec3<f32>;
    var light_3: f32;
    var ndc_8: vec2<f32>;
    var view_2: i32;
    var local_19: vec4<f32>;
    var param_170: vec3<f32>;
    var param_171: f32;
    var param_172: vec3<f32>;
    var param_173: vec2<f32>;
    var local_20: vec4<f32>;
    var param_174: i32;
    var param_175: vec3<f32>;
    var param_176: vec3<f32>;
    var param_177: f32;
    var param_178: vec3<f32>;
    var param_179: vec3<f32>;
    var param_180: vec3<f32>;
    var param_181: f32;
    var base_6: vec4<f32>;
    var n_13: vec3<f32>;
    var h_4: vec3<f32>;
    var rgb: vec3<f32>;
    var shadow_2: f32;
    var param_182: vec3<f32>;
    var param_183: vec3<f32>;
    var param_184: vec3<f32>;
    var daylight: f32;
    var skyTerm: vec3<f32>;
    var param_185: vec3<f32>;
    var param_186: vec3<f32>;
    var param_187: vec3<f32>;
    var param_188: i32;
    var param_189: vec3<f32>;
    var param_190: vec3<f32>;
    var param_191: f32;
    var param_192: vec3<f32>;
    var param_193: vec3<f32>;
    var param_194: vec3<f32>;
    var param_195: f32;
    var time_3: f32;
    var plane_1: vec2<f32>;
    var detail: f32;
    var param_196: vec2<f32>;
    var mottling: f32;
    var param_197: vec2<f32>;
    var local_21: f32;
    var flashDist: f32;
    var heat: f32;
    var p_13: vec2<f32>;
    var wave_1: f32;
    var param_198: vec2<f32>;
    var swell: f32;
    var wn: vec3<f32>;
    var r_4: vec3<f32>;
    var fresnel: f32;
    var glint: f32;
    var c_10: vec3<f32>;
    var param_199: vec2<f32>;
    var ambient_2: vec3<f32>;
    var direct_2: vec3<f32>;
    var wet_1: f32;
    var param_200: vec2<f32>;
    var sheen: f32;
    var air_1: f32;
    var airColor_1: vec3<f32>;
    var param_201: f32;
    var param_202: vec3<f32>;
    var param_203: vec2<f32>;
    var phi_5256_: bool;

    let _e438 = surfaceMode_1[0u];
    kind = _e438;
    let _e439 = kind;
    if (_e439 == 8f) {
        let _e441 = physicalColor_u0028_();
        pixel = _e441;
        let _e442 = debugView_u0028_();
        if (_e442 == 0i) {
            let _e444 = softEdge_u0028_();
            let _e446 = pixel[3u];
            pixel[3u] = (_e446 * _e444);
        }
        return;
    }
    let _e449 = world_1;
    let _e450 = camera_1;
    path_1 = (_e449 - _e450.xyz);
    let _e453 = path_1;
    dist_1 = max(0.001f, length(_e453));
    let _e456 = path_1;
    let _e457 = dist_1;
    ray_1 = (_e456 / vec3(_e457));
    let _e460 = ray_1;
    let _e461 = sun_1;
    light_3 = max(0f, dot(_e460, _e461.xyz));
    let _e465 = screenPosition_1;
    let _e468 = screenPosition_1[2u];
    ndc_8 = (_e465.xy / vec2(_e468));
    let _e471 = debugView_u0028_();
    view_2 = _e471;
    let _e472 = kind;
    if (_e472 == 7f) {
        let _e474 = view_2;
        if (_e474 == 0i) {
            let _e476 = ray_1;
            param_170 = _e476;
            let _e477 = light_3;
            param_171 = _e477;
            let _e478 = sky_u0028_vf3_u003b_f1_u003b((&param_170), (&param_171));
            param_172 = _e478;
            let _e479 = ndc_8;
            param_173 = _e479;
            let _e480 = grade_u0028_vf3_u003b_vf2_u003b((&param_172), (&param_173));
            local_19 = vec4<f32>(_e480.x, _e480.y, _e480.z, 1f);
        } else {
            let _e485 = view_2;
            let _e487 = view_2;
            if ((_e485 == 5i) || (_e487 > 9i)) {
                let _e490 = view_2;
                param_174 = _e490;
                param_175 = vec3<f32>(0f, 0f, 0f);
                param_176 = vec3<f32>(0f, 0f, 0f);
                param_177 = 1f;
                param_178 = vec3<f32>(0f, 0f, 0f);
                param_179 = vec3<f32>(0f, 0f, 0f);
                param_180 = vec3<f32>(0f, 0f, 0f);
                param_181 = 1f;
                let _e491 = debugPixel_u0028_i1_u003b_vf3_u003b_vf3_u003b_f1_u003b_vf3_u003b_vf3_u003b_vf3_u003b_f1_u003b((&param_174), (&param_175), (&param_176), (&param_177), (&param_178), (&param_179), (&param_180), (&param_181));
                local_20 = _e491;
            } else {
                local_20 = vec4<f32>(0f, 0f, 0f, 1f);
            }
            let _e492 = local_20;
            local_19 = _e492;
        }
        let _e493 = local_19;
        pixel = _e493;
        return;
    }
    let _e494 = albedo_1;
    let _e495 = coord_1;
    let _e496 = textureSample(atlasTexture, atlasSampler, _e495);
    base_6 = (_e494 * _e496);
    let _e498 = surfaceNormal_1;
    n_13 = normalize(_e498);
    let _e500 = sun_1;
    let _e502 = ray_1;
    h_4 = normalize((_e500.xyz - _e502));
    let _e505 = base_6;
    rgb = _e505.xyz;
    let _e507 = world_1;
    let _e508 = dpdx(_e507);
    let _e509 = world_1;
    let _e510 = dpdy(_e509);
    let _e511 = n_13;
    param_182 = _e511;
    param_183 = _e508;
    param_184 = _e510;
    let _e512 = sunVisibility_u0028_vf3_u003b_vf3_u003b_vf3_u003b((&param_182), (&param_183), (&param_184));
    shadow_2 = _e512;
    let _e513 = n_13;
    let _e514 = sun_1;
    daylight = max(0f, dot(_e513, _e514.xyz));
    let _e518 = view_2;
    if (_e518 != 0i) {
        let _e521 = n_13[1u];
        skyTerm = mix(vec3<f32>(0.35f, 0.3f, 0.34f), vec3<f32>(0.67f, 0.774f, 0.924f), vec3((0.5f + (0.5f * _e521))));
        let _e526 = rgb;
        param_185 = _e526;
        let _e527 = srgbToLinear_u0028_vf3_u003b((&param_185));
        let _e528 = rgb;
        let _e530 = daylight;
        let _e532 = shadow_2;
        param_186 = clamp((((_e528 * vec3<f32>(1.04f, 0.66f, 0.314f)) * _e530) * _e532), vec3(0f), vec3(1f));
        let _e537 = srgbToLinear_u0028_vf3_u003b((&param_186));
        let _e538 = rgb;
        let _e539 = skyTerm;
        param_187 = clamp((_e538 * _e539), vec3(0f), vec3(1f));
        let _e544 = srgbToLinear_u0028_vf3_u003b((&param_187));
        let _e545 = view_2;
        param_188 = _e545;
        param_189 = _e527;
        let _e546 = n_13;
        param_190 = _e546;
        param_191 = 1f;
        param_192 = _e537;
        param_193 = _e544;
        param_194 = vec3<f32>(0f, 0f, 0f);
        let _e547 = shadow_2;
        param_195 = _e547;
        let _e548 = debugPixel_u0028_i1_u003b_vf3_u003b_vf3_u003b_f1_u003b_vf3_u003b_vf3_u003b_vf3_u003b_f1_u003b((&param_188), (&param_189), (&param_190), (&param_191), (&param_192), (&param_193), (&param_194), (&param_195));
        pixel = _e548;
        return;
    }
    let _e550 = camera_1[3u];
    time_3 = _e550;
    let _e551 = world_1;
    let _e554 = world_1[1u];
    plane_1 = (_e551.xz + (vec2<f32>(0.371f, 1.033f) * _e554));
    let _e557 = plane_1;
    param_196 = floor((_e557 * 24f));
    let _e560 = hash21_u0028_vf2_u003b((&param_196));
    detail = (_e560 - 0.5f);
    let _e562 = plane_1;
    param_197 = (_e562 * 2.4f);
    let _e564 = noise2_u0028_vf2_u003b((&param_197));
    mottling = (_e564 - 0.5f);
    let _e566 = detail;
    let _e569 = mottling;
    local_21 = ((1f + (0.094f * _e566)) + (0.115f * _e569));
    let _e572 = world_1;
    let _e573 = pointSource_1;
    flashDist = length((_e572 - _e573.xyz));
    let _e578 = pointSource_1[3u];
    let _e579 = flashDist;
    let _e580 = flashDist;
    heat = (_e578 / (1f + ((_e579 * _e580) * 0.11f)));
    let _e585 = kind;
    if (_e585 == 2f) {
        let _e587 = world_1;
        p_13 = _e587.xz;
        let _e589 = p_13;
        let _e591 = time_3;
        let _e593 = time_3;
        param_198 = ((_e589 * vec2<f32>(1.9f, 9f)) + vec2<f32>((_e591 * 0.55f), (_e593 * 0.87f)));
        let _e597 = noise2_u0028_vf2_u003b((&param_198));
        wave_1 = _e597;
        let _e599 = p_13[1u];
        let _e602 = p_13[0u];
        let _e605 = time_3;
        swell = sin((((_e599 * 5f) + (_e602 * 2.1f)) + (_e605 * 2.4f)));
        let _e609 = swell;
        let _e611 = wave_1;
        let _e615 = wave_1;
        let _e618 = swell;
        wn = normalize(vec3<f32>(((0.07f * _e609) + (0.14f * (_e611 - 0.5f))), 1f, ((0.21f * (_e615 - 0.5f)) + (0.038f * _e618))));
        let _e623 = ray_1;
        let _e624 = wn;
        r_4 = reflect(_e623, _e624);
        let _e626 = wn;
        let _e627 = ray_1;
        fresnel = (0.14f + (0.78f * pow((1f - clamp(dot(_e626, -(_e627)), 0f, 1f)), 3f)));
        let _e635 = r_4;
        let _e636 = sun_1;
        glint = pow(max(dot(_e635, _e636.xyz), 0f), 138f);
        let _e641 = rgb;
        let _e642 = wave_1;
        let _e646 = fog_1;
        let _e649 = r_4[1u];
        let _e654 = fresnel;
        c_10 = mix((_e641 * (0.63f + (_e642 * 0.17f))), mix(_e646.xyz, vec3<f32>(0.25f, 0.49f, 0.61f), vec3(clamp((_e649 * 1.9f), 0f, 1f))), vec3(_e654));
        let _e657 = c_10;
        let _e658 = shadow_2;
        let _e662 = glint;
        let _e664 = light_3;
        let _e669 = shadow_2;
        c_10 = ((_e657 * (0.55f + (0.45f * _e658))) + ((vec3<f32>(1f, 0.725f, 0.386f) * ((_e662 * 2.1f) + (0.22f * pow(_e664, 9f)))) * _e669));
    } else {
        let _e672 = kind;
        if (_e672 == 3f) {
            let _e674 = rgb;
            c_10 = ((_e674 * 1.63f) + vec3<f32>(0.07f, 0.044f, 0.008f));
        } else {
            let _e677 = kind;
            if (_e677 == 5f) {
                let _e679 = rgb;
                let _e680 = shadow_2;
                let _e684 = heat;
                c_10 = ((_e679 * (0.76f + (0.24f * _e680))) + ((vec3<f32>(1f, 0.725f, 0.386f) * _e684) * 0.93f));
            } else {
                let _e688 = kind;
                if (_e688 == 6f) {
                    let _e690 = plane_1;
                    param_199 = (_e690 * vec2<f32>(3f, 29f));
                    let _e692 = noise2_u0028_vf2_u003b((&param_199));
                    let _e695 = local_21;
                    local_21 = (_e695 + (0.13f * (_e692 - 0.5f)));
                }
                let _e698 = n_13[1u];
                ambient_2 = mix(vec3<f32>(0.35f, 0.3f, 0.34f), vec3<f32>(0.67f, 0.774f, 0.924f), vec3((0.5f + (0.5f * _e698))));
                let _e704 = world_1[1u];
                let _e708 = ambient_2;
                ambient_2 = (_e708 * (0.84f + (0.16f * smoothstep(0f, 1.3f, _e704))));
                let _e710 = daylight;
                direct_2 = (vec3<f32>(1.04f, 0.66f, 0.314f) * _e710);
                let _e712 = kind;
                if (_e712 == 1f) {
                    let _e714 = light_3;
                    let _e717 = direct_2;
                    direct_2 = (_e717 + (vec3<f32>(0.35f, 0.25375f, 0.1351f) * pow(_e714, 3.5f)));
                    let _e719 = ambient_2;
                    ambient_2 = (_e719 * vec3<f32>(0.94f, 1.04f, 0.9f));
                }
                let _e721 = ray_1;
                let _e723 = n_13;
                let _e727 = dist_1;
                let _e731 = ambient_2;
                ambient_2 = (_e731 + ((vec3<f32>(0.122f, 0.114f, 0.106f) * max(dot(-(_e721), _e723), 0f)) * (1f - smoothstep(1f, 8f, _e727))));
                let _e733 = rgb;
                let _e734 = ambient_2;
                let _e735 = shadow_2;
                let _e736 = direct_2;
                let _e740 = local_21;
                c_10 = ((_e733 * (_e734 + (_e736 * _e735))) * _e740);
                let _e742 = kind;
                let _e743 = (_e742 == 4f);
                phi_5256_ = _e743;
                if _e743 {
                    let _e745 = n_13[1u];
                    phi_5256_ = (_e745 > 0.8f);
                }
                let _e748 = phi_5256_;
                if _e748 {
                    let _e749 = world_1;
                    param_200 = (_e749.xz * 0.54f);
                    let _e752 = noise2_u0028_vf2_u003b((&param_200));
                    let _e753 = mottling;
                    wet_1 = smoothstep(0.31f, 0.64f, (_e752 + (_e753 * 0.16f)));
                    let _e757 = n_13;
                    let _e758 = ray_1;
                    sheen = pow((1f - min(1f, abs(dot(_e757, _e758)))), 3f);
                    let _e764 = wet_1;
                    let _e767 = c_10;
                    c_10 = (_e767 * (1f - (0.23f * _e764)));
                    let _e769 = wet_1;
                    let _e771 = sheen;
                    let _e773 = detail;
                    let _e777 = c_10;
                    c_10 = (_e777 + (((vec3<f32>(0.23f, 0.273f, 0.292f) * _e769) * _e771) * (0.75f + (_e773 * 0.32f))));
                    let _e779 = shadow_2;
                    let _e781 = n_13;
                    let _e782 = h_4;
                    let _e784 = mottling;
                    let _e790 = wet_1;
                    let _e794 = c_10;
                    c_10 = (_e794 + (((vec3<f32>(1f, 0.725f, 0.386f) * _e779) * pow(max((dot(_e781, _e782) + (0.022f * _e784)), 0f), 74f)) * (0.1f + (0.64f * _e790))));
                }
                let _e796 = heat;
                let _e797 = rgb;
                let _e801 = c_10;
                c_10 = (_e801 + (((_e797 + vec3<f32>(0.22f, 0.22f, 0.22f)) * _e796) * vec3<f32>(1.45f, 0.57f, 0.12f)));
                let _e803 = shadow_2;
                let _e805 = ray_1;
                let _e806 = n_13;
                let _e813 = light_3;
                let _e815 = c_10;
                c_10 = (_e815 + (((vec3<f32>(0.26f, 0.146f, 0.07f) * _e803) * pow(max((1f - abs(dot(_e805, _e806))), 0f), 3f)) * _e813));
            }
        }
    }
    let _e818 = fog_1[3u];
    let _e820 = dist_1;
    let _e825 = world_1[1u];
    air_1 = (1f - exp(((-(_e818) * max(0f, (_e820 - 3f))) * (0.86f + (0.14f * clamp((1f - (_e825 * 0.05f)), 0f, 1f))))));
    let _e834 = light_3;
    param_201 = _e834;
    let _e835 = hazeColor_u0028_f1_u003b((&param_201));
    airColor_1 = _e835;
    let _e836 = c_10;
    let _e837 = airColor_1;
    let _e838 = air_1;
    c_10 = mix(_e836, _e837, vec3(_e838));
    let _e841 = light_3;
    let _e844 = light_3;
    let _e849 = air_1;
    let _e852 = c_10;
    c_10 = (_e852 + ((vec3<f32>(1f, 0.725f, 0.386f) * ((0.42f * pow(_e841, 38f)) + (0.29f * pow(_e844, 7f)))) * (_e849 + 0.055f)));
    let _e854 = c_10;
    param_202 = _e854;
    let _e855 = ndc_8;
    param_203 = _e855;
    let _e856 = grade_u0028_vf3_u003b_vf2_u003b((&param_202), (&param_203));
    let _e858 = base_6[3u];
    let _e859 = softEdge_u0028_();
    pixel = vec4<f32>(_e856.x, _e856.y, _e856.z, (_e858 * _e859));
    return;
}

@fragment
fn main(@location(5) @interpolate(flat) camera: vec4<f32>, @location(10) screenPosition: vec4<f32>, @location(2) world: vec3<f32>, @location(6) @interpolate(flat) sun: vec4<f32>, @location(4) shadowCoord: vec3<f32>, @location(8) @interpolate(flat) fog: vec4<f32>, @location(3) surfaceNormal: vec3<f32>, @location(9) @interpolate(flat) surfaceMode: vec4<f32>, @location(1) coord: vec2<f32>, @location(12) @interpolate(flat) emissionNormal: vec4<f32>, @builtin(position) gl_FragCoord: vec4<f32>, @location(11) @interpolate(flat) baseFactor: vec4<f32>, @location(0) albedo: vec4<f32>, @location(13) @interpolate(flat) metalRoughOcclusion: vec4<f32>, @location(14) @interpolate(flat) mapRegion: vec4<f32>, @location(7) @interpolate(flat) pointSource: vec4<f32>) -> @location(0) vec4<f32> {
    camera_1 = camera;
    screenPosition_1 = screenPosition;
    world_1 = world;
    sun_1 = sun;
    shadowCoord_1 = shadowCoord;
    fog_1 = fog;
    surfaceNormal_1 = surfaceNormal;
    surfaceMode_1 = surfaceMode;
    coord_1 = coord;
    emissionNormal_1 = emissionNormal;
    gl_FragCoord_1 = gl_FragCoord;
    baseFactor_1 = baseFactor;
    albedo_1 = albedo;
    metalRoughOcclusion_1 = metalRoughOcclusion;
    mapRegion_1 = mapRegion;
    pointSource_1 = pointSource;
    main_1();
    let _e33 = pixel;
    return _e33;
}
