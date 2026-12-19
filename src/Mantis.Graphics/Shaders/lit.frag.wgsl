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

    let _e368 = sun_1;
    let _e370 = sun_1;
    if (dot(_e368.xyz, _e370.xyz) > 0.00000000000000000001f) {
        let _e374 = (*light);
        local = (0.74f * (1f - pow(_e374, 4f)));
    } else {
        local = 0f;
    }
    let _e378 = local;
    away = _e378;
    let _e379 = fog_1;
    let _e381 = away;
    return mix(_e379.xyz, vec3<f32>(0.53f, 0.645f, 0.728f), vec3(_e381));
}

fn hash21_u0028_vf2_u003b(p: ptr<function, vec2<f32>>) -> f32 {
    var a: vec3<f32>;

    let _e367 = (*p);
    a = fract((_e367.xyx * vec3<f32>(0.1031f, 0.103f, 0.0973f)));
    let _e371 = a;
    let _e372 = a;
    let _e377 = a;
    a = (_e377 + vec3(dot(_e371, (_e372.yzx + vec3(33.33f)))));
    let _e381 = a[0u];
    let _e383 = a[1u];
    let _e386 = a[2u];
    return fract(((_e381 + _e383) * _e386));
}

fn noise2_u0028_vf2_u003b(p_1: ptr<function, vec2<f32>>) -> f32 {
    var q: vec2<f32>;
    var f: vec2<f32>;
    var param: vec2<f32>;
    var param_1: vec2<f32>;
    var param_2: vec2<f32>;
    var param_3: vec2<f32>;

    let _e372 = (*p_1);
    q = floor(_e372);
    let _e374 = (*p_1);
    f = fract(_e374);
    let _e376 = f;
    let _e377 = f;
    let _e379 = f;
    f = ((_e376 * _e377) * (vec2(3f) - (_e379 * 2f)));
    let _e384 = q;
    param = _e384;
    let _e385 = hash21_u0028_vf2_u003b((&param));
    let _e386 = q;
    param_1 = (_e386 + vec2<f32>(1f, 0f));
    let _e388 = hash21_u0028_vf2_u003b((&param_1));
    let _e390 = f[0u];
    let _e392 = q;
    param_2 = (_e392 + vec2<f32>(0f, 1f));
    let _e394 = hash21_u0028_vf2_u003b((&param_2));
    let _e395 = q;
    param_3 = (_e395 + vec2<f32>(1f, 1f));
    let _e397 = hash21_u0028_vf2_u003b((&param_3));
    let _e399 = f[0u];
    let _e402 = f[1u];
    return mix(mix(_e385, _e388, _e390), mix(_e394, _e397, _e399), _e402);
}

fn srgbToLinear_u0028_vf3_u003b(c: ptr<function, vec3<f32>>) -> vec3<f32> {
    let _e366 = (*c);
    let _e372 = (*c);
    let _e375 = (*c);
    return select(pow(((_e366 + vec3(0.055f)) / vec3(1.055f)), vec3<f32>(2.4f, 2.4f, 2.4f)), (_e372 / vec3(12.92f)), (_e375 <= vec3<f32>(0.04045f, 0.04045f, 0.04045f)));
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

    let _e380 = unnamed.cascadeSettings[2u];
    reach = _e380;
    let _e381 = reach;
    let _e383 = (NO_CONTACT_SHADOWS || (_e381 <= 0f));
    phi_876_ = _e383;
    if !(_e383) {
        let _e385 = (*n);
        let _e386 = (*l);
        phi_876_ = (dot(_e385, _e386) <= 0f);
    }
    let _e390 = phi_876_;
    if _e390 {
        return 1f;
    }
    let _e391 = (*p_2);
    let _e392 = (*n);
    let _e393 = reach;
    start = (_e391 + (_e392 * (0.02f * _e393)));
    k = 1i;
    loop {
        let _e397 = k;
        if (_e397 <= 8i) {
            let _e399 = start;
            let _e400 = (*l);
            let _e401 = reach;
            let _e402 = k;
            q_1 = (_e399 + (_e400 * ((_e401 * f32(_e402)) / 8f)));
            let _e409 = unnamed.cameraViewProjection;
            let _e410 = q_1;
            clip = (_e409 * vec4<f32>(_e410.x, _e410.y, _e410.z, 1f));
            let _e417 = clip[3u];
            if (_e417 <= 0f) {
                break;
            }
            let _e419 = clip;
            let _e422 = clip[3u];
            ndc = (_e419.xyz / vec3(_e422));
            let _e425 = ndc;
            let _e429 = any((abs(_e425.xy) > vec2<f32>(1f, 1f)));
            phi_941_ = _e429;
            if !(_e429) {
                let _e432 = ndc[2u];
                phi_941_ = (_e432 < 0f);
            }
            let _e435 = phi_941_;
            phi_948_ = _e435;
            if !(_e435) {
                let _e438 = ndc[2u];
                phi_948_ = (_e438 > 1f);
            }
            let _e441 = phi_948_;
            if _e441 {
                break;
            }
            let _e442 = ndc;
            uv = ((_e442.xy * 0.5f) + vec2(0.5f));
            let _e448 = uv[1u];
            uv[1u] = (1f - _e448);
            let _e451 = uv;
            let _e452 = textureSampleLevel(sceneDepthTexture, sceneDepthSampler, _e451, 0f);
            d = _e452.x;
            let _e454 = d;
            let _e456 = ndc[2u];
            if (_e454 >= _e456) {
                continue;
            }
            let _e459 = unnamed.cameraInverse;
            let _e460 = ndc;
            let _e461 = _e460.xy;
            let _e462 = d;
            hit = (_e459 * vec4<f32>(_e461.x, _e461.y, _e462, 1f));
            let _e468 = hit[3u];
            let _e469 = hit;
            let _e472 = (_e469.xyz / vec3(_e468));
            hit[0u] = _e472.x;
            hit[1u] = _e472.y;
            hit[2u] = _e472.z;
            let _e479 = camera_1;
            let _e481 = q_1;
            let _e483 = camera_1;
            let _e485 = hit;
            gap = (distance(_e479.xyz, _e481) - distance(_e483.xyz, _e485.xyz));
            let _e489 = gap;
            let _e490 = reach;
            let _e493 = gap;
            let _e494 = reach;
            if ((_e489 > (0.01f * _e490)) && (_e493 < _e494)) {
                let _e497 = k;
                return (f32((_e497 - 1i)) / 8f);
            }
            continue;
        } else {
            break;
        }
        continuing {
            let _e501 = k;
            k = (_e501 + 1i);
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

    let _e394 = (*i);
    let _e397 = unnamed.cascadeTexels[_e394];
    texel = _e397;
    let _e400 = unnamed.cascadeView[3u];
    count = _e400;
    let _e401 = textureDimensions(shadowMapTexture, 0i);
    size = f32(vec2<i32>(_e401).y);
    let _e407 = unnamed.cascadeSettings[1u];
    let _e408 = texel;
    let _e409 = size;
    let _e412 = size;
    radius = max((_e407 / (_e408 * _e409)), (1.5f / _e412));
    let _e415 = (*i);
    let _e418 = unnamed.cascadeMatrices[_e415];
    m = _e418;
    let _e419 = m;
    let _e420 = (*p_3);
    let _e421 = (*n_1);
    let _e422 = texel;
    let _e425 = (_e420 + (_e421 * (1.4f * _e422)));
    c_1 = (_e419 * vec4<f32>(_e425.x, _e425.y, _e425.z, 1f));
    let _e431 = m;
    let _e432 = (*dpdx_);
    ex = (_e431 * vec4<f32>(_e432.x, _e432.y, _e432.z, 0f)).xyz;
    let _e439 = m;
    let _e440 = (*dpdy_);
    ey = (_e439 * vec4<f32>(_e440.x, _e440.y, _e440.z, 0f)).xyz;
    let _e447 = ex;
    ux = (_e447.xy * 0.5f);
    let _e450 = ey;
    uy = (_e450.xy * 0.5f);
    let _e453 = c_1;
    uv_1 = ((_e453.xy * 0.5f) + vec2(0.5f));
    let _e459 = uv_1[1u];
    uv_1[1u] = (1f - _e459);
    let _e463 = ux[1u];
    ux[1u] = -(_e463);
    let _e467 = uy[1u];
    uy[1u] = -(_e467);
    let _e471 = ux[0u];
    let _e473 = uy[1u];
    let _e476 = ux[1u];
    let _e478 = uy[0u];
    det = ((_e471 * _e473) - (_e476 * _e478));
    let _e481 = det;
    if (abs(_e481) > 0.00000000000001f) {
        let _e485 = ex[2u];
        let _e487 = uy[1u];
        let _e490 = ey[2u];
        let _e492 = ux[1u];
        let _e496 = ey[2u];
        let _e498 = ux[0u];
        let _e501 = ex[2u];
        let _e503 = uy[0u];
        let _e507 = det;
        local_1 = (vec2<f32>(((_e485 * _e487) - (_e490 * _e492)), ((_e496 * _e498) - (_e501 * _e503))) / vec2(_e507));
    } else {
        local_1 = vec2<f32>(0f, 0f);
    }
    let _e510 = local_1;
    slope = _e510;
    let _e511 = radius;
    let _e513 = texel;
    let _e515 = size;
    let _e517 = (*i);
    let _e520 = unnamed.cascadeDepths[_e517];
    limit = ((((4f * _e511) * _e513) * _e515) / _e520);
    let _e523 = c_1[2u];
    let _e524 = texel;
    let _e526 = (*i);
    let _e529 = unnamed.cascadeDepths[_e526];
    let _e532 = slope;
    let _e534 = size;
    let _e536 = limit;
    z = ((_e523 - ((0.6f * _e524) / _e529)) - min((length(_e532) / _e534), _e536));
    let _e539 = size;
    lo = vec2((0.5f / _e539));
    let _e542 = lo;
    hi = (vec2<f32>(1f, 1f) - _e542);
    v = 0f;
    k_1 = 0i;
    loop {
        let _e544 = k_1;
        if (_e544 < 12i) {
            let _e546 = k_1;
            indexable = array<vec2<f32>, 12>(vec2<f32>(-0.326f, -0.406f), vec2<f32>(-0.84f, -0.074f), vec2<f32>(-0.696f, 0.457f), vec2<f32>(-0.203f, 0.621f), vec2<f32>(0.962f, -0.195f), vec2<f32>(0.473f, -0.48f), vec2<f32>(0.519f, 0.767f), vec2<f32>(0.185f, -0.893f), vec2<f32>(0.507f, 0.064f), vec2<f32>(0.896f, 0.412f), vec2<f32>(-0.322f, -0.933f), vec2<f32>(-0.792f, -0.598f));
            let _e548 = indexable[_e546];
            let _e549 = radius;
            offset = (_e548 * _e549);
            let _e551 = uv_1;
            let _e552 = offset;
            let _e554 = lo;
            let _e555 = hi;
            q_2 = clamp((_e551 + _e552), _e554, _e555);
            let _e557 = z;
            let _e558 = slope;
            let _e559 = offset;
            let _e561 = limit;
            let _e563 = limit;
            plane = (_e557 + clamp(dot(_e558, _e559), -(_e561), _e563));
            let _e566 = plane;
            let _e567 = (*i);
            let _e570 = q_2[0u];
            let _e572 = count;
            let _e575 = q_2[1u];
            let _e577 = textureSampleLevel(shadowMapTexture, shadowMapSampler, vec2<f32>(((f32(_e567) + _e570) / _e572), _e575), 0f);
            let _e580 = v;
            v = (_e580 + step(_e566, _e577.x));
            continue;
        } else {
            break;
        }
        continuing {
            let _e582 = k_1;
            k_1 = (_e582 + 1i);
        }
    }
    let _e584 = v;
    return (_e584 / 12f);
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

    let _e389 = (*p_4);
    let _e390 = camera_1;
    let _e394 = unnamed.cascadeView;
    depth = dot((_e389 - _e390.xyz), _e394.xyz);
    let _e399 = unnamed.cascadeView[3u];
    count_1 = i32(_e399);
    let _e403 = unnamed.cascadeSettings[3u];
    previous = _e403;
    i_1 = 0i;
    loop {
        let _e404 = i_1;
        if (_e404 < 4i) {
            let _e406 = i_1;
            let _e407 = count_1;
            if (_e406 >= _e407) {
                break;
            }
            let _e409 = i_1;
            let _e412 = unnamed.cascadeSplits[_e409];
            split = _e412;
            let _e413 = depth;
            let _e414 = split;
            if (_e413 <= _e414) {
                let _e416 = i_1;
                param_4 = _e416;
                let _e417 = (*p_4);
                param_5 = _e417;
                let _e418 = (*n_2);
                param_6 = _e418;
                let _e419 = (*dpdx_1);
                param_7 = _e419;
                let _e420 = (*dpdy_1);
                param_8 = _e420;
                let _e421 = cascadeVisibility_u0028_i1_u003b_vf3_u003b_vf3_u003b_vf3_u003b_vf3_u003b((&param_4), (&param_5), (&param_6), (&param_7), (&param_8));
                v_1 = _e421;
                let _e422 = split;
                let _e423 = previous;
                let _e427 = unnamed.cascadeSettings[0u];
                band = ((_e422 - _e423) * _e427);
                let _e429 = band;
                if (_e429 > 0f) {
                    let _e431 = split;
                    let _e432 = band;
                    let _e434 = split;
                    let _e435 = depth;
                    local_2 = smoothstep((_e431 - _e432), _e434, _e435);
                } else {
                    local_2 = 0f;
                }
                let _e437 = local_2;
                f_1 = _e437;
                let _e438 = f_1;
                if (_e438 > 0f) {
                    let _e440 = v_1;
                    let _e441 = i_1;
                    let _e443 = count_1;
                    if ((_e441 + 1i) < _e443) {
                        let _e445 = i_1;
                        param_9 = (_e445 + 1i);
                        let _e447 = (*p_4);
                        param_10 = _e447;
                        let _e448 = (*n_2);
                        param_11 = _e448;
                        let _e449 = (*dpdx_1);
                        param_12 = _e449;
                        let _e450 = (*dpdy_1);
                        param_13 = _e450;
                        let _e451 = cascadeVisibility_u0028_i1_u003b_vf3_u003b_vf3_u003b_vf3_u003b_vf3_u003b((&param_9), (&param_10), (&param_11), (&param_12), (&param_13));
                        local_3 = _e451;
                    } else {
                        local_3 = 1f;
                    }
                    let _e452 = local_3;
                    let _e453 = f_1;
                    v_1 = mix(_e440, _e452, _e453);
                }
                let _e455 = v_1;
                return _e455;
            }
            let _e456 = split;
            previous = _e456;
            continue;
        } else {
            break;
        }
        continuing {
            let _e457 = i_1;
            i_1 = (_e457 + 1i);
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

    let _e373 = (*p_5);
    let _e375 = (*p_5);
    edge = min(_e373.xy, (vec2(1f) - _e375.xy));
    let _e381 = edge[0u];
    let _e383 = edge[1u];
    fade = smoothstep(0f, 0.065f, min(_e381, _e383));
    let _e386 = fade;
    let _e387 = (_e386 == 0f);
    phi_339_ = _e387;
    if !(_e387) {
        let _e390 = (*p_5)[2u];
        phi_339_ = (_e390 < 0f);
    }
    let _e393 = phi_339_;
    phi_346_ = _e393;
    if !(_e393) {
        let _e396 = (*p_5)[2u];
        phi_346_ = (_e396 > 1f);
    }
    let _e399 = phi_346_;
    if _e399 {
        return 1f;
    }
    let _e400 = textureDimensions(shadowMapTexture, 0i);
    d_1 = (vec2(0.78f) / vec2<f32>(vec2<i32>(_e400)));
    let _e406 = (*p_5)[2u];
    z_1 = (_e406 - 0.00024f);
    let _e408 = z_1;
    let _e409 = (*p_5);
    let _e411 = textureSample(shadowMapTexture, shadowMapSampler, _e409.xy);
    v_2 = step(_e408, _e411.x);
    let _e414 = d_1;
    a_1 = (_e414 * vec2<f32>(0.53f, 1.23f));
    let _e416 = d_1;
    b = (_e416 * vec2<f32>(1.23f, -0.53f));
    let _e418 = z_1;
    let _e419 = (*p_5);
    let _e421 = a_1;
    let _e423 = textureSample(shadowMapTexture, shadowMapSampler, (_e419.xy + _e421));
    let _e426 = z_1;
    let _e427 = (*p_5);
    let _e429 = a_1;
    let _e431 = textureSample(shadowMapTexture, shadowMapSampler, (_e427.xy - _e429));
    let _e435 = v_2;
    v_2 = (_e435 + (step(_e418, _e423.x) + step(_e426, _e431.x)));
    let _e437 = z_1;
    let _e438 = (*p_5);
    let _e440 = b;
    let _e442 = textureSample(shadowMapTexture, shadowMapSampler, (_e438.xy + _e440));
    let _e445 = z_1;
    let _e446 = (*p_5);
    let _e448 = b;
    let _e450 = textureSample(shadowMapTexture, shadowMapSampler, (_e446.xy - _e448));
    let _e454 = v_2;
    v_2 = (_e454 + (step(_e437, _e442.x) + step(_e445, _e450.x)));
    let _e456 = v_2;
    let _e458 = fade;
    return mix(1f, (_e456 * 0.2f), _e458);
}

fn cloudCover_u0028_vf2_u003b_f1_u003b_vf4_u003b_vf4_u003b(xz: ptr<function, vec2<f32>>, time: ptr<function, f32>, layer: ptr<function, vec4<f32>>, motion: ptr<function, vec4<f32>>) -> f32 {
    var p_6: vec2<f32>;
    var n_3: f32;
    var param_14: vec2<f32>;
    var param_15: vec2<f32>;
    var param_16: vec2<f32>;

    let _e374 = (*xz);
    let _e375 = (*motion);
    let _e377 = (*time);
    let _e381 = (*motion)[2u];
    p_6 = ((_e374 - (_e375.xy * _e377)) / vec2(_e381));
    let _e384 = p_6;
    param_14 = _e384;
    let _e385 = noise2_u0028_vf2_u003b((&param_14));
    let _e387 = p_6;
    param_15 = ((_e387 * 2.03f) + vec2(7.1f));
    let _e391 = noise2_u0028_vf2_u003b((&param_15));
    let _e394 = p_6;
    param_16 = ((_e394 * 4.11f) + vec2(2.3f));
    let _e398 = noise2_u0028_vf2_u003b((&param_16));
    n_3 = (((0.5f * _e385) + (0.3f * _e391)) + (0.2f * _e398));
    let _e402 = (*layer)[2u];
    let _e406 = (*layer)[2u];
    let _e409 = n_3;
    return smoothstep(((1f - _e402) - 0.12f), ((1f - _e406) + 0.12f), _e409);
}

fn cloudShadow_u0028_vf3_u003b_vf3_u003b_f1_u003b_vf4_u003b_vf4_u003b(p_7: ptr<function, vec3<f32>>, l_1: ptr<function, vec3<f32>>, time_1: ptr<function, f32>, layer_1: ptr<function, vec4<f32>>, motion_1: ptr<function, vec4<f32>>) -> f32 {
    var t: f32;
    var depth_1: f32;
    var param_17: vec2<f32>;
    var param_18: f32;
    var param_19: vec4<f32>;
    var param_20: vec4<f32>;
    var phi_1175_: bool;
    var phi_1182_: bool;
    var phi_1189_: bool;

    phi_1175_ = NO_CLOUD_SHADOWS;
    if !(NO_CLOUD_SHADOWS) {
        let _e378 = (*layer_1)[1u];
        phi_1175_ = (_e378 <= 0f);
    }
    let _e381 = phi_1175_;
    phi_1182_ = _e381;
    if !(_e381) {
        let _e384 = (*motion_1)[3u];
        phi_1182_ = (_e384 <= 0f);
    }
    let _e387 = phi_1182_;
    phi_1189_ = _e387;
    if !(_e387) {
        let _e390 = (*l_1)[1u];
        phi_1189_ = (_e390 <= 0.01f);
    }
    let _e393 = phi_1189_;
    if _e393 {
        return 1f;
    }
    let _e395 = (*layer_1)[0u];
    let _e397 = (*layer_1)[1u];
    let _e401 = (*p_7)[1u];
    let _e404 = (*l_1)[1u];
    t = (((_e395 + (0.5f * _e397)) - _e401) / _e404);
    let _e406 = t;
    if (_e406 <= 0f) {
        return 1f;
    }
    let _e408 = (*p_7);
    let _e410 = (*l_1);
    let _e412 = t;
    param_17 = (_e408.xz + (_e410.xz * _e412));
    let _e415 = (*time_1);
    param_18 = _e415;
    let _e416 = (*layer_1);
    param_19 = _e416;
    let _e417 = (*motion_1);
    param_20 = _e417;
    let _e418 = cloudCover_u0028_vf2_u003b_f1_u003b_vf4_u003b_vf4_u003b((&param_17), (&param_18), (&param_19), (&param_20));
    let _e420 = (*layer_1)[3u];
    let _e423 = (*layer_1)[1u];
    let _e427 = (*l_1)[1u];
    depth_1 = ((((_e418 * _e420) * _e423) * 0.6f) / _e427);
    let _e429 = depth_1;
    let _e433 = (*motion_1)[3u];
    return mix(1f, exp(-(_e429)), _e433);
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
    var phi_1272_: bool;

    let _e385 = sun_1;
    let _e388 = world_1;
    param_21 = _e388;
    param_22 = normalize(_e385.xyz);
    let _e390 = camera_1[3u];
    param_23 = _e390;
    let _e392 = unnamed.cloudLayer;
    param_24 = _e392;
    let _e394 = unnamed.cloudMotion;
    param_25 = _e394;
    let _e395 = cloudShadow_u0028_vf3_u003b_vf3_u003b_f1_u003b_vf4_u003b_vf4_u003b((&param_21), (&param_22), (&param_23), (&param_24), (&param_25));
    clouds = _e395;
    phi_1272_ = NO_CASCADES;
    if !(NO_CASCADES) {
        let _e399 = unnamed.cascadeView[3u];
        phi_1272_ = (_e399 < 0.5f);
    }
    let _e402 = phi_1272_;
    if _e402 {
        let _e403 = shadowCoord_1;
        param_26 = _e403;
        let _e404 = visibility_u0028_vf3_u003b((&param_26));
        let _e405 = clouds;
        return (_e404 * _e405);
    }
    let _e407 = sun_1;
    l_2 = normalize(_e407.xyz);
    let _e410 = (*n_4);
    let _e411 = l_2;
    if (dot(_e410, _e411) < 0f) {
        let _e414 = (*n_4);
        local_4 = -(_e414);
    } else {
        let _e416 = (*n_4);
        local_4 = _e416;
    }
    let _e417 = local_4;
    b_1 = _e417;
    let _e418 = world_1;
    param_27 = _e418;
    let _e419 = b_1;
    param_28 = _e419;
    let _e420 = (*dpdx_2);
    param_29 = _e420;
    let _e421 = (*dpdy_2);
    param_30 = _e421;
    let _e422 = cascadedVisibility_u0028_vf3_u003b_vf3_u003b_vf3_u003b_vf3_u003b((&param_27), (&param_28), (&param_29), (&param_30));
    let _e423 = world_1;
    param_31 = _e423;
    let _e424 = b_1;
    param_32 = _e424;
    let _e425 = l_2;
    param_33 = _e425;
    let _e426 = contactShadow_u0028_vf3_u003b_vf3_u003b_vf3_u003b((&param_31), (&param_32), (&param_33));
    let _e428 = clouds;
    return ((_e422 * _e426) * _e428);
}

fn debugDraw_u0028_() -> i32 {
    let _e366 = surfaceMode_1[2u];
    return i32(_e366);
}

fn linearToSrgb_u0028_vf3_u003b(c_2: ptr<function, vec3<f32>>) -> vec3<f32> {
    let _e366 = (*c_2);
    (*c_2) = clamp(_e366, vec3(0f), vec3(1f));
    let _e370 = (*c_2);
    let _e375 = (*c_2);
    let _e377 = (*c_2);
    return select(((pow(_e370, vec3<f32>(0.41666666f, 0.41666666f, 0.41666666f)) * 1.055f) - vec3(0.055f)), (_e375 * 12.92f), (_e377 <= vec3<f32>(0.0031308f, 0.0031308f, 0.0031308f)));
}

fn debugPixel_u0028_i1_u003b_vf3_u003b_vf3_u003b_f1_u003b_vf3_u003b_vf3_u003b_vf3_u003b_f1_u003b(view: ptr<function, i32>, base: ptr<function, vec3<f32>>, n_5: ptr<function, vec3<f32>>, roughness: ptr<function, f32>, direct: ptr<function, vec3<f32>>, indirect: ptr<function, vec3<f32>>, reflection: ptr<function, vec3<f32>>, shadow: ptr<function, f32>) -> vec4<f32> {
    var c_3: vec3<f32>;
    var param_34: vec3<f32>;
    var id: u32;
    var param_35: vec3<f32>;
    var param_36: vec3<f32>;
    var param_37: vec3<f32>;

    c_3 = vec3<f32>(0f, 0f, 0f);
    let _e379 = (*view);
    if (_e379 == 1i) {
        let _e381 = (*base);
        param_34 = _e381;
        let _e382 = linearToSrgb_u0028_vf3_u003b((&param_34));
        c_3 = _e382;
    } else {
        let _e383 = (*view);
        if (_e383 == 2i) {
            let _e385 = (*n_5);
            c_3 = clamp(((_e385 * 0.5f) + vec3(0.5f)), vec3(0f), vec3(1f));
        } else {
            let _e392 = (*view);
            if (_e392 == 3i) {
                let _e394 = (*roughness);
                c_3 = vec3(_e394);
            } else {
                let _e396 = (*view);
                if (_e396 == 4i) {
                    let _e398 = world_1;
                    let _e399 = camera_1;
                    c_3 = vec3(clamp((1f - (log2((1f + distance(_e398, _e399.xyz))) / 10.001409f)), 0f, 1f));
                } else {
                    let _e408 = (*view);
                    if (_e408 == 5i) {
                        let _e410 = debugDraw_u0028_();
                        id = ((bitcast<u32>((_e410 + 1i)) * 10368889u) & 16777215u);
                        let _e415 = id;
                        let _e419 = id;
                        let _e424 = id;
                        c_3 = (vec3<f32>(f32((_e415 >> u32(16i))), f32(((_e419 >> u32(8i)) & 255u)), f32((_e424 & 255u))) / vec3(255f));
                    } else {
                        let _e430 = (*view);
                        if (_e430 == 6i) {
                            let _e432 = (*direct);
                            param_35 = _e432;
                            let _e433 = linearToSrgb_u0028_vf3_u003b((&param_35));
                            c_3 = _e433;
                        } else {
                            let _e434 = (*view);
                            if (_e434 == 7i) {
                                let _e436 = (*indirect);
                                param_36 = _e436;
                                let _e437 = linearToSrgb_u0028_vf3_u003b((&param_36));
                                c_3 = _e437;
                            } else {
                                let _e438 = (*view);
                                if (_e438 == 8i) {
                                    let _e440 = (*reflection);
                                    param_37 = _e440;
                                    let _e441 = linearToSrgb_u0028_vf3_u003b((&param_37));
                                    c_3 = _e441;
                                } else {
                                    let _e442 = (*view);
                                    if (_e442 == 9i) {
                                        let _e444 = (*shadow);
                                        c_3 = vec3(_e444);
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
    let _e446 = c_3;
    return vec4<f32>(_e446.x, _e446.y, _e446.z, 1f);
}

fn grade_u0028_vf3_u003b_vf2_u003b(c_4: ptr<function, vec3<f32>>, ndc_1: ptr<function, vec2<f32>>) -> vec3<f32> {
    var toe: vec3<f32>;

    let _e369 = sun_1[3u];
    let _e370 = (*c_4);
    (*c_4) = (_e370 * _e369);
    let _e372 = (*c_4);
    toe = max(vec3<f32>(0f, 0f, 0f), (_e372 - vec3(0.68f)));
    let _e376 = (*c_4);
    let _e378 = toe;
    let _e380 = toe;
    (*c_4) = (min(_e376, vec3<f32>(0.68f, 0.68f, 0.68f)) + ((_e378 * 0.34f) / (_e380 + vec3(0.34f))));
    let _e385 = (*c_4);
    (*c_4) = (((_e385 - vec3(0.43f)) * 1.105f) + vec3(0.43f));
    let _e391 = (*c_4);
    let _e394 = (*c_4);
    (*c_4) = mix(vec3(dot(_e391, vec3<f32>(0.24f, 0.67f, 0.09f))), _e394, vec3(1.11f));
    let _e398 = (*c_4)[2u];
    let _e402 = (*c_4);
    (*c_4) = (_e402 + (vec3<f32>(0.012f, 0.021f, 0.046f) * (1f - smoothstep(0f, 0.52f, _e398))));
    let _e404 = (*c_4);
    let _e405 = (*ndc_1);
    let _e406 = (*ndc_1);
    return (_e404 * (1f - (0.105f * dot(_e405, _e406))));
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

    let _e378 = (*dir)[1u];
    up = max(_e378, 0f);
    let _e380 = fog_1;
    let _e382 = up;
    c_5 = mix(_e380.xyz, vec3<f32>(0.23f, 0.53f, 0.74f), vec3(smoothstep(0f, 0.54f, _e382)));
    let _e386 = c_5;
    let _e387 = up;
    c_5 = mix(_e386, vec3<f32>(0.105f, 0.275f, 0.52f), vec3(smoothstep(0.46f, 1f, _e387)));
    let _e391 = (*light_1);
    halo = pow(_e391, 9f);
    let _e393 = halo;
    let _e395 = c_5;
    c_5 = (_e395 + (vec3<f32>(0.39f, 0.205f, 0.035f) * _e393));
    let _e397 = (*dir);
    let _e399 = up;
    let _e404 = camera_1[3u];
    st = ((_e397.xz * (1.65f / (_e399 + 0.085f))) + vec2<f32>((_e404 * 0.009f), 0f));
    let _e408 = st;
    param_38 = _e408;
    let _e409 = noise2_u0028_vf2_u003b((&param_38));
    let _e411 = st;
    param_39 = (_e411 * 2.15f);
    let _e413 = noise2_u0028_vf2_u003b((&param_39));
    let _e416 = st;
    param_40 = (_e416 * 5.2f);
    let _e418 = noise2_u0028_vf2_u003b((&param_40));
    cloud = (((0.55f * _e409) + (0.29f * _e413)) + (0.16f * _e418));
    let _e421 = cloud;
    let _e423 = up;
    cover = (smoothstep(0.48f, 0.72f, _e421) * smoothstep(0.015f, 0.19f, _e423));
    let _e426 = cloud;
    cloudTint = mix(vec3<f32>(1f, 0.904f, 0.766f), vec3<f32>(0.606f, 0.655f, 0.733f), vec3(smoothstep(0.54f, 0.75f, _e426)));
    let _e430 = c_5;
    let _e431 = cloudTint;
    let _e432 = halo;
    let _e435 = cover;
    c_5 = mix(_e430, (_e431 + (vec3<f32>(0.28f, 0.152f, 0.025f) * _e432)), vec3((_e435 * 0.85f)));
    let _e439 = (*light_1);
    let _e442 = (*light_1);
    let _e447 = c_5;
    c_5 = (_e447 + (vec3<f32>(1f, 0.725f, 0.386f) * ((pow(_e439, 74f) * 0.55f) + (0.62f * pow(_e442, 580f)))));
    let _e449 = c_5;
    let _e450 = (*light_1);
    return (_e449 + (vec3<f32>(2f, 2f, 2f) * smoothstep(0.99965f, 0.99978f, _e450)));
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

    let _e374 = screenPosition_1[3u];
    reach_1 = _e374;
    let _e375 = reach_1;
    if (_e375 <= 0f) {
        return 1f;
    }
    let _e377 = screenPosition_1;
    let _e380 = screenPosition_1[2u];
    ndc_2 = (_e377.xy / vec2(_e380));
    let _e383 = ndc_2;
    uv_2 = ((_e383 * 0.5f) + vec2(0.5f));
    let _e388 = uv_2[1u];
    uv_2[1u] = (1f - _e388);
    let _e391 = uv_2;
    let _e392 = textureSampleLevel(sceneDepthTexture, sceneDepthSampler, _e391, 0f);
    d_2 = _e392.x;
    let _e394 = d_2;
    if (_e394 >= 1f) {
        return 1f;
    }
    let _e397 = unnamed.cameraInverse;
    let _e398 = ndc_2;
    let _e399 = d_2;
    hit_1 = (_e397 * vec4<f32>(_e398.x, _e398.y, _e399, 1f));
    let _e405 = hit_1[3u];
    let _e406 = hit_1;
    let _e409 = (_e406.xyz / vec3(_e405));
    hit_1[0u] = _e409.x;
    hit_1[1u] = _e409.y;
    hit_1[2u] = _e409.z;
    let _e416 = hit_1;
    let _e418 = world_1;
    behind = (_e416.xyz - _e418);
    let _e420 = behind;
    let _e421 = world_1;
    let _e422 = camera_1;
    if (dot(_e420, (_e421 - _e422.xyz)) > 0f) {
        let _e427 = behind;
        local_5 = length(_e427);
    } else {
        local_5 = 0f;
    }
    let _e429 = local_5;
    gap_1 = _e429;
    let _e430 = reach_1;
    let _e431 = gap_1;
    return smoothstep(0f, _e430, _e431);
}

fn debugView_u0028_() -> i32 {
    if NO_DEBUG_VIEWS {
        return 0i;
    }
    let _e366 = surfaceMode_1[3u];
    return i32(_e366);
}

fn applyHaze_u0028_vf3_u003b(c_6: ptr<function, vec3<f32>>) -> vec3<f32> {
    var path: vec3<f32>;
    var dist: f32;
    var light_2: f32;
    var air: f32;
    var airColor: vec3<f32>;
    var param_41: f32;
    var param_42: vec3<f32>;

    let _e374 = fog_1[3u];
    if (_e374 <= 0f) {
        let _e376 = (*c_6);
        return _e376;
    }
    let _e377 = world_1;
    let _e378 = camera_1;
    path = (_e377 - _e378.xyz);
    let _e381 = path;
    dist = length(_e381);
    let _e383 = path;
    let _e384 = dist;
    let _e388 = sun_1;
    light_2 = max(0f, dot((_e383 / vec3(max(_e384, 0.001f))), _e388.xyz));
    let _e393 = fog_1[3u];
    let _e395 = dist;
    let _e400 = world_1[1u];
    air = (1f - exp(((-(_e393) * max(0f, (_e395 - 3f))) * (0.86f + (0.14f * clamp((1f - (_e400 * 0.05f)), 0f, 1f))))));
    let _e409 = light_2;
    param_41 = _e409;
    let _e410 = hazeColor_u0028_f1_u003b((&param_41));
    airColor = _e410;
    let _e411 = light_2;
    let _e414 = light_2;
    let _e419 = airColor;
    airColor = (_e419 + (vec3<f32>(1f, 0.725f, 0.386f) * ((0.42f * pow(_e411, 38f)) + (0.29f * pow(_e414, 7f)))));
    let _e421 = (*c_6);
    let _e422 = airColor;
    param_42 = _e422;
    let _e423 = srgbToLinear_u0028_vf3_u003b((&param_42));
    let _e424 = air;
    return mix(_e421, _e423, vec3(_e424));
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

    let _e379 = unnamed.weatherData[1i][3u];
    count_2 = i32(_e379);
    let _e383 = unnamed.weatherData[2i];
    let _e388 = unnamed.weatherData[3i][3u];
    slant = (_e383.xy / vec2(max(_e388, 0.001f)));
    cover_1 = 0f;
    i_2 = 0i;
    loop {
        let _e392 = i_2;
        if (_e392 < 8i) {
            let _e394 = i_2;
            let _e395 = count_2;
            if (_e394 >= _e395) {
                break;
            }
            let _e397 = i_2;
            let _e402 = unnamed.weatherData[(4i + (2i * _e397))];
            lo_1 = _e402.xyz;
            let _e404 = i_2;
            let _e409 = unnamed.weatherData[(5i + (2i * _e404))];
            hi_1 = _e409.xyz;
            let _e412 = lo_1[1u];
            let _e414 = (*p_8)[1u];
            h = (_e412 - _e414);
            let _e416 = h;
            if (_e416 < 0f) {
                continue;
            }
            let _e418 = (*p_8);
            let _e420 = slant;
            let _e421 = h;
            q_3 = (_e418.xz - (_e420 * _e421));
            let _e425 = q_3[0u];
            let _e427 = lo_1[0u];
            let _e430 = hi_1[0u];
            let _e432 = q_3[0u];
            let _e436 = q_3[1u];
            let _e438 = lo_1[2u];
            let _e441 = hi_1[2u];
            let _e443 = q_3[1u];
            inside = min(min((_e425 - _e427), (_e430 - _e432)), min((_e436 - _e438), (_e441 - _e443)));
            let _e447 = h;
            edge_1 = (0.08f + (0.03f * _e447));
            let _e450 = cover_1;
            let _e451 = edge_1;
            let _e453 = edge_1;
            let _e454 = inside;
            cover_1 = max(_e450, smoothstep(-(_e451), _e453, _e454));
            continue;
        } else {
            break;
        }
        continuing {
            let _e457 = i_2;
            i_2 = (_e457 + 1i);
        }
    }
    let _e459 = cover_1;
    return _e459;
}

fn lightningLight_u0028_vf3_u003b_f1_u003b_f1_u003b_vf3_u003b(base_1: ptr<function, vec3<f32>>, metallic: ptr<function, f32>, ao: ptr<function, f32>, n_6: ptr<function, vec3<f32>>) -> vec3<f32> {
    var flash: f32;
    var open: f32;
    var param_43: vec3<f32>;

    let _e375 = unnamed.weatherData[1i][2u];
    flash = _e375;
    let _e376 = flash;
    if (NO_WEATHER || (_e376 <= 0f)) {
        return vec3<f32>(0f, 0f, 0f);
    }
    let _e379 = world_1;
    param_43 = _e379;
    let _e380 = shelterCover_u0028_vf3_u003b((&param_43));
    open = (1f - (0.75f * _e380));
    let _e383 = flash;
    let _e384 = open;
    let _e388 = unnamed.weatherData[3i];
    let _e391 = (*base_1);
    let _e393 = (*metallic);
    let _e396 = (*ao);
    let _e399 = (*n_6)[1u];
    return (((((_e388.xyz * (_e383 * _e384)) * _e391) * (1f - _e393)) * _e396) * (0.35f + (0.65f * max(_e399, 0f))));
}

fn innerTile_u0028_vf2_u003b_f1_u003b(uv_3: ptr<function, vec2<f32>>, pitch: ptr<function, f32>) -> vec2<f32> {
    let _e367 = (*uv_3);
    let _e368 = (*pitch);
    let _e373 = (*pitch);
    return ((vec2(1f) + (_e367 * (_e368 - 2f))) / vec2(_e373));
}

fn pointFace_u0028_vf3_u003b(ray: ptr<function, vec3<f32>>) -> i32 {
    var a_2: vec3<f32>;
    var phi_2065_: bool;

    let _e367 = (*ray);
    a_2 = abs(_e367);
    let _e370 = a_2[0u];
    let _e372 = a_2[1u];
    let _e373 = (_e370 >= _e372);
    phi_2065_ = _e373;
    if _e373 {
        let _e375 = a_2[0u];
        let _e377 = a_2[2u];
        phi_2065_ = (_e375 >= _e377);
    }
    let _e380 = phi_2065_;
    if _e380 {
        let _e382 = (*ray)[0u];
        return select(1i, 0i, (_e382 >= 0f));
    }
    let _e386 = a_2[1u];
    let _e388 = a_2[2u];
    if (_e386 >= _e388) {
        let _e391 = (*ray)[1u];
        return select(3i, 2i, (_e391 >= 0f));
    }
    let _e395 = (*ray)[2u];
    return select(5i, 4i, (_e395 >= 0f));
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

    let _e375 = (*d_3);
    param_44 = _e375;
    let _e376 = pointFace_u0028_vf3_u003b((&param_44));
    face = _e376;
    let _e377 = face;
    if (_e377 < 2i) {
        let _e379 = face;
        if (_e379 == 0i) {
            let _e382 = (*d_3)[2u];
            local_6 = -(_e382);
        } else {
            let _e385 = (*d_3)[2u];
            local_6 = _e385;
        }
        let _e386 = local_6;
        let _e388 = (*d_3)[1u];
        let _e392 = (*d_3)[0u];
        st_1 = (vec2<f32>(_e386, -(_e388)) / vec2(abs(_e392)));
    } else {
        let _e396 = face;
        if (_e396 < 4i) {
            let _e399 = (*d_3)[0u];
            let _e400 = face;
            if (_e400 == 2i) {
                let _e403 = (*d_3)[2u];
                local_7 = _e403;
            } else {
                let _e405 = (*d_3)[2u];
                local_7 = -(_e405);
            }
            let _e407 = local_7;
            let _e410 = (*d_3)[1u];
            st_1 = (vec2<f32>(_e399, _e407) / vec2(abs(_e410)));
        } else {
            let _e414 = face;
            if (_e414 == 4i) {
                let _e417 = (*d_3)[0u];
                local_8 = _e417;
            } else {
                let _e419 = (*d_3)[0u];
                local_8 = -(_e419);
            }
            let _e421 = local_8;
            let _e423 = (*d_3)[1u];
            let _e427 = (*d_3)[2u];
            st_1 = (vec2<f32>(_e421, -(_e423)) / vec2(abs(_e427)));
        }
    }
    let _e431 = face;
    let _e434 = st_1;
    param_45 = ((_e434 * 0.5f) + vec2(0.5f));
    let _e438 = (*pitch_1);
    param_46 = _e438;
    let _e439 = innerTile_u0028_vf2_u003b_f1_u003b((&param_45), (&param_46));
    return (vec2<f32>(f32(_e431), 0f) + _e439);
}

fn environmentFace_u0028_vf3_u003b_f1_u003b(direction: ptr<function, vec3<f32>>, pitch_2: ptr<function, f32>) -> vec2<f32> {
    var c_7: f32;
    var s: f32;
    var param_47: vec3<f32>;
    var param_48: f32;

    let _e374 = unnamed.localLights[0i][2u];
    c_7 = _e374;
    let _e378 = unnamed.localLights[0i][3u];
    s = _e378;
    let _e379 = c_7;
    let _e381 = (*direction)[0u];
    let _e383 = s;
    let _e385 = (*direction)[2u];
    let _e389 = (*direction)[1u];
    let _e390 = s;
    let _e392 = (*direction)[0u];
    let _e394 = c_7;
    let _e396 = (*direction)[2u];
    param_47 = vec3<f32>(((_e379 * _e381) - (_e383 * _e385)), _e389, ((_e390 * _e392) + (_e394 * _e396)));
    let _e400 = (*pitch_2);
    param_48 = _e400;
    let _e401 = cubeFace_u0028_vf3_u003b_f1_u003b((&param_47), (&param_48));
    return _e401;
}

fn layerDiffuse_u0028_vf2_u003b_f1_u003b_vf2_u003b(face_1: ptr<function, vec2<f32>>, layer_2: ptr<function, f32>, grid: ptr<function, vec2<f32>>) -> vec3<f32> {
    let _e368 = (*face_1);
    let _e369 = (*layer_2);
    let _e374 = (*grid);
    let _e376 = textureSampleLevel(environmentMapTexture, environmentMapSampler, ((_e368 + vec2<f32>(0f, (6f + (8f * _e369)))) / _e374), 0f);
    return _e376.xyz;
}

fn layerSpecular_u0028_vf2_u003b_f1_u003b_f1_u003b_vf2_u003b(face_2: ptr<function, vec2<f32>>, layer_3: ptr<function, f32>, roughness_1: ptr<function, f32>, grid_1: ptr<function, vec2<f32>>) -> vec3<f32> {
    var row: f32;
    var lo_2: vec2<f32>;
    var hi_2: vec2<f32>;

    let _e372 = (*roughness_1);
    row = (_e372 * 5f);
    let _e374 = (*face_2);
    let _e375 = row;
    let _e377 = (*layer_3);
    lo_2 = (_e374 + vec2<f32>(0f, (floor(_e375) + (8f * _e377))));
    let _e382 = (*face_2);
    let _e383 = row;
    let _e385 = (*layer_3);
    hi_2 = (_e382 + vec2<f32>(0f, (ceil(_e383) + (8f * _e385))));
    let _e390 = lo_2;
    let _e391 = (*grid_1);
    let _e393 = textureSampleLevel(environmentMapTexture, environmentMapSampler, (_e390 / _e391), 0f);
    let _e395 = hi_2;
    let _e396 = (*grid_1);
    let _e398 = textureSampleLevel(environmentMapTexture, environmentMapSampler, (_e395 / _e396), 0f);
    let _e400 = row;
    return mix(_e393.xyz, _e398.xyz, vec3(fract(_e400)));
}

fn probeDirection_u0028_i1_u003b_vf3_u003b_vf3_u003b(i_3: ptr<function, i32>, p_9: ptr<function, vec3<f32>>, r: ptr<function, vec3<f32>>) -> vec3<f32> {
    var center: vec3<f32>;
    var extents: vec3<f32>;
    var low: vec3<f32>;
    var high: vec3<f32>;
    var t_1: f32;
    var axis: i32;
    var local_9: vec3<f32>;

    let _e375 = (*i_3);
    let _e380 = unnamed.reflectionData[(4i + (2i * _e375))];
    center = _e380.xyz;
    let _e382 = (*i_3);
    let _e387 = unnamed.reflectionData[(5i + (2i * _e382))];
    extents = _e387.xyz;
    let _e389 = center;
    let _e390 = extents;
    let _e392 = (*p_9);
    low = ((_e389 - _e390) - _e392);
    let _e394 = center;
    let _e395 = extents;
    let _e397 = (*p_9);
    high = ((_e394 + _e395) - _e397);
    t_1 = 1000000000000000000000000000000f;
    axis = 0i;
    loop {
        let _e399 = axis;
        if (_e399 < 3i) {
            let _e401 = axis;
            let _e403 = (*r)[_e401];
            if (abs(_e403) >= 0.000001f) {
                let _e406 = t_1;
                let _e407 = axis;
                let _e409 = low[_e407];
                let _e410 = axis;
                let _e412 = (*r)[_e410];
                let _e414 = axis;
                let _e416 = high[_e414];
                let _e417 = axis;
                let _e419 = (*r)[_e417];
                t_1 = min(_e406, max((_e409 / _e412), (_e416 / _e419)));
            }
            continue;
        } else {
            break;
        }
        continuing {
            let _e423 = axis;
            axis = (_e423 + 1i);
        }
    }
    let _e425 = t_1;
    if (_e425 < 100000000000000000000000000000f) {
        let _e427 = (*p_9);
        let _e428 = (*r);
        let _e429 = t_1;
        let _e433 = center;
        local_9 = ((_e427 + (_e428 * max(_e429, 0f))) - _e433);
    } else {
        let _e435 = (*r);
        local_9 = _e435;
    }
    let _e436 = local_9;
    return _e436;
}

fn probeWeight_u0028_i1_u003b_vf3_u003b(i_4: ptr<function, i32>, p_10: ptr<function, vec3<f32>>) -> f32 {
    var shape: vec4<f32>;
    var size_1: vec4<f32>;
    var inside_1: vec3<f32>;
    var margin: f32;
    var local_10: f32;

    let _e372 = (*i_4);
    let _e377 = unnamed.reflectionData[(4i + (2i * _e372))];
    shape = _e377;
    let _e378 = (*i_4);
    let _e383 = unnamed.reflectionData[(5i + (2i * _e378))];
    size_1 = _e383;
    let _e384 = size_1;
    let _e386 = (*p_10);
    let _e387 = shape;
    inside_1 = (_e384.xyz - abs((_e386 - _e387.xyz)));
    let _e393 = inside_1[0u];
    let _e395 = inside_1[1u];
    let _e397 = inside_1[2u];
    margin = min(_e393, min(_e395, _e397));
    let _e400 = margin;
    if (_e400 <= 0f) {
        return 0f;
    }
    let _e403 = shape[3u];
    if (_e403 > 0f) {
        let _e405 = margin;
        let _e407 = shape[3u];
        local_10 = min((_e405 / _e407), 1f);
    } else {
        local_10 = 1f;
    }
    let _e410 = local_10;
    return _e410;
}

fn screenOcclusion_u0028_() -> f32 {
    var phi_3706_: bool;

    phi_3706_ = NO_SCREEN_OCCLUSION;
    if !(NO_SCREEN_OCCLUSION) {
        let _e369 = unnamed.reflectionData[3i][0u];
        phi_3706_ = (_e369 < 0.5f);
    }
    let _e372 = phi_3706_;
    if _e372 {
        return 1f;
    }
    let _e373 = gl_FragCoord_1;
    let _e376 = textureLoad(ambientOcclusionTexture, vec2<i32>(_e373.xy), 0i);
    return _e376.x;
}

fn historyUV_u0028_vf3_u003b(ndc_3: ptr<function, vec3<f32>>) -> vec2<f32> {
    var uv_4: vec2<f32>;

    let _e367 = (*ndc_3);
    uv_4 = ((_e367.xy * 0.5f) + vec2(0.5f));
    let _e373 = uv_4[1u];
    uv_4[1u] = (1f - _e373);
    let _e376 = uv_4;
    return _e376;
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
    var phi_3115_: bool;
    var phi_3122_: bool;
    var phi_3130_: bool;
    var phi_3137_: bool;
    var phi_3241_: bool;
    var phi_3262_: bool;

    let _e420 = unnamed.reflectionData[0i];
    settings = _e420;
    let _e423 = unnamed.reflectionData[1i];
    history = _e423;
    phi_3115_ = NO_SCREEN_REFLECTIONS;
    if !(NO_SCREEN_REFLECTIONS) {
        let _e428 = unnamed.reflectionData[3i][1u];
        phi_3115_ = (_e428 < 0.5f);
    }
    let _e431 = phi_3115_;
    phi_3122_ = _e431;
    if !(_e431) {
        let _e434 = history[2u];
        phi_3122_ = (_e434 < 0.5f);
    }
    let _e437 = phi_3122_;
    phi_3130_ = _e437;
    if !(_e437) {
        let _e439 = (*roughness_2);
        let _e441 = history[0u];
        phi_3130_ = (_e439 >= _e441);
    }
    let _e444 = phi_3130_;
    phi_3137_ = _e444;
    if !(_e444) {
        let _e447 = settings[0u];
        phi_3137_ = (_e447 <= 0f);
    }
    let _e450 = phi_3137_;
    if _e450 {
        return vec4<f32>(0f, 0f, 0f, 0f);
    }
    let _e451 = (*v_3);
    let _e453 = (*n_7);
    r_1 = reflect(-(_e451), _e453);
    let _e456 = settings[1u];
    reach_2 = _e456;
    let _e458 = settings[3u];
    thickness = _e458;
    let _e460 = settings[2u];
    steps = i32(_e460);
    let _e462 = camera_1;
    let _e464 = world_1;
    eyeDistance = distance(_e462.xyz, _e464);
    let _e466 = world_1;
    let _e467 = (*n_7);
    let _e468 = eyeDistance;
    start_1 = (_e466 + (_e467 * max(0.01f, (0.002f * _e468))));
    last = 0f;
    found = -1f;
    k_2 = 1i;
    loop {
        let _e473 = k_2;
        if (_e473 <= 64i) {
            let _e475 = k_2;
            let _e476 = steps;
            if (_e475 > _e476) {
                break;
            }
            let _e478 = k_2;
            let _e480 = steps;
            f_2 = (f32(_e478) / f32(_e480));
            let _e483 = reach_2;
            let _e484 = f_2;
            let _e486 = f_2;
            t_2 = ((_e483 * _e484) * _e486);
            let _e488 = start_1;
            let _e489 = r_1;
            let _e490 = t_2;
            q_4 = (_e488 + (_e489 * _e490));
            let _e495 = unnamed.reflectionMatrices[0i];
            let _e496 = q_4;
            clip_1 = (_e495 * vec4<f32>(_e496.x, _e496.y, _e496.z, 1f));
            let _e503 = clip_1[3u];
            if (_e503 <= 0f) {
                break;
            }
            let _e505 = clip_1;
            let _e508 = clip_1[3u];
            ndc_4 = (_e505.xyz / vec3(_e508));
            let _e511 = ndc_4;
            let _e515 = any((abs(_e511.xy) > vec2<f32>(1f, 1f)));
            phi_3241_ = _e515;
            if !(_e515) {
                let _e518 = ndc_4[2u];
                phi_3241_ = (_e518 > 1f);
            }
            let _e521 = phi_3241_;
            if _e521 {
                break;
            }
            let _e522 = ndc_4;
            param_49 = _e522;
            let _e523 = historyUV_u0028_vf3_u003b((&param_49));
            let _e524 = textureSampleLevel(sceneDepthTexture, sceneDepthSampler, _e523, 0f);
            d_4 = _e524.x;
            let _e526 = d_4;
            let _e527 = (_e526 < 1f);
            phi_3262_ = _e527;
            if _e527 {
                let _e528 = d_4;
                let _e530 = ndc_4[2u];
                phi_3262_ = (_e528 < _e530);
            }
            let _e533 = phi_3262_;
            if _e533 {
                let _e536 = unnamed.reflectionMatrices[1i];
                let _e537 = ndc_4;
                let _e538 = _e537.xy;
                let _e539 = d_4;
                h_1 = (_e536 * vec4<f32>(_e538.x, _e538.y, _e539, 1f));
                let _e544 = camera_1;
                let _e546 = q_4;
                let _e548 = camera_1;
                let _e550 = h_1;
                let _e553 = h_1[3u];
                gap_2 = (distance(_e544.xyz, _e546) - distance(_e548.xyz, (_e550.xyz / vec3(_e553))));
                let _e558 = gap_2;
                let _e559 = thickness;
                let _e560 = t_2;
                let _e561 = last;
                if (_e558 < (_e559 + (_e560 - _e561))) {
                    let _e565 = t_2;
                    found = _e565;
                    break;
                }
            }
            let _e566 = t_2;
            last = _e566;
            continue;
        } else {
            break;
        }
        continuing {
            let _e567 = k_2;
            k_2 = (_e567 + 1i);
        }
    }
    let _e569 = found;
    if (_e569 < 0f) {
        return vec4<f32>(0f, 0f, 0f, 0f);
    }
    let _e571 = last;
    lo_3 = _e571;
    let _e572 = found;
    hi_3 = _e572;
    k_3 = 0i;
    loop {
        let _e573 = k_3;
        if (_e573 < 6i) {
            let _e575 = lo_3;
            let _e576 = hi_3;
            mid = (0.5f * (_e575 + _e576));
            let _e581 = unnamed.reflectionMatrices[0i];
            let _e582 = start_1;
            let _e583 = r_1;
            let _e584 = mid;
            let _e586 = (_e582 + (_e583 * _e584));
            clip_2 = (_e581 * vec4<f32>(_e586.x, _e586.y, _e586.z, 1f));
            let _e592 = clip_2;
            let _e595 = clip_2[3u];
            ndc_5 = (_e592.xyz / vec3(_e595));
            let _e598 = ndc_5;
            param_50 = _e598;
            let _e599 = historyUV_u0028_vf3_u003b((&param_50));
            let _e600 = textureSampleLevel(sceneDepthTexture, sceneDepthSampler, _e599, 0f);
            d_5 = _e600.x;
            let _e602 = d_5;
            let _e604 = ndc_5[2u];
            if (_e602 < _e604) {
                let _e606 = mid;
                hi_3 = _e606;
            } else {
                let _e607 = mid;
                lo_3 = _e607;
            }
            continue;
        } else {
            break;
        }
        continuing {
            let _e608 = k_3;
            k_3 = (_e608 + 1i);
        }
    }
    let _e612 = unnamed.reflectionMatrices[0i];
    let _e613 = start_1;
    let _e614 = r_1;
    let _e615 = hi_3;
    let _e617 = (_e613 + (_e614 * _e615));
    clip_3 = (_e612 * vec4<f32>(_e617.x, _e617.y, _e617.z, 1f));
    let _e623 = clip_3;
    let _e626 = clip_3[3u];
    ndc_6 = (_e623.xyz / vec3(_e626));
    let _e629 = ndc_6;
    param_51 = _e629;
    let _e630 = historyUV_u0028_vf3_u003b((&param_51));
    uv_5 = _e630;
    let _e631 = uv_5;
    let _e632 = textureSampleLevel(sceneDepthTexture, sceneDepthSampler, _e631, 0f);
    d_6 = _e632.x;
    let _e634 = d_6;
    if (_e634 >= 1f) {
        return vec4<f32>(0f, 0f, 0f, 0f);
    }
    let _e638 = unnamed.reflectionMatrices[1i];
    let _e639 = ndc_6;
    let _e640 = _e639.xy;
    let _e641 = d_6;
    h_2 = (_e638 * vec4<f32>(_e640.x, _e640.y, _e641, 1f));
    let _e646 = h_2;
    let _e649 = h_2[3u];
    hit_2 = (_e646.xyz / vec3(_e649));
    let _e654 = unnamed.reflectionMatrices[2i];
    let _e655 = hit_2;
    before = (_e654 * vec4<f32>(_e655.x, _e655.y, _e655.z, 1f));
    let _e662 = before[3u];
    if (_e662 <= 0f) {
        return vec4<f32>(0f, 0f, 0f, 0f);
    }
    let _e664 = before;
    let _e667 = before[3u];
    previous_1 = (_e664.xyz / vec3(_e667));
    let _e670 = previous_1;
    if any((abs(_e670.xy) > vec2<f32>(1f, 1f))) {
        return vec4<f32>(0f, 0f, 0f, 0f);
    }
    let _e675 = previous_1;
    param_52 = _e675;
    let _e676 = historyUV_u0028_vf3_u003b((&param_52));
    back = _e676;
    let _e677 = back;
    let _e678 = textureSampleLevel(previousDepthTexture, previousDepthSampler, _e677, 0f);
    pd = _e678.x;
    let _e680 = pd;
    if (_e680 >= 1f) {
        return vec4<f32>(0f, 0f, 0f, 0f);
    }
    let _e684 = unnamed.reflectionMatrices[3i];
    let _e685 = previous_1;
    let _e686 = _e685.xy;
    let _e687 = pd;
    ph = (_e684 * vec4<f32>(_e686.x, _e686.y, _e687, 1f));
    let _e692 = thickness;
    let _e694 = camera_1;
    let _e696 = hit_2;
    tolerance = max((0.5f * _e692), (0.02f * distance(_e694.xyz, _e696)));
    let _e700 = ph;
    let _e703 = ph[3u];
    let _e706 = hit_2;
    let _e708 = tolerance;
    if (distance((_e700.xyz / vec3(_e703)), _e706) > _e708) {
        return vec4<f32>(0f, 0f, 0f, 0f);
    }
    let _e710 = textureDimensions(reflectionHistoryTexture, 0i);
    size_2 = vec2<f32>(vec2<i32>(_e710));
    let _e713 = size_2;
    limit_1 = (vec2(1f) - (vec2(0.5f) / _e713));
    let _e718 = back;
    let _e719 = size_2;
    let _e722 = limit_1;
    let _e724 = textureSampleLevel(reflectionHistoryTexture, reflectionHistorySampler, clamp(_e718, (vec2(0.5f) / _e719), _e722), 0f);
    c_8 = _e724.xyz;
    let _e726 = (*roughness_2);
    let _e727 = (*roughness_2);
    let _e729 = hi_3;
    let _e731 = camera_1;
    let _e733 = hit_2;
    spread = min((((_e726 * _e727) * _e729) / max(distance(_e731.xyz, _e733), 0.1f)), 0.05f);
    let _e738 = spread;
    let _e740 = size_2[1u];
    if ((_e738 * _e740) >= 1f) {
        let _e743 = spread;
        let _e745 = size_2[1u];
        let _e748 = size_2[0u];
        let _e750 = spread;
        o = vec2<f32>(((_e743 * _e745) / _e748), _e750);
        let _e752 = back;
        let _e753 = o;
        let _e755 = size_2;
        let _e758 = limit_1;
        let _e760 = textureSampleLevel(reflectionHistoryTexture, reflectionHistorySampler, clamp((_e752 + _e753), (vec2(0.5f) / _e755), _e758), 0f);
        let _e762 = c_8;
        c_8 = (_e762 + _e760.xyz);
        let _e764 = back;
        let _e765 = o;
        let _e767 = size_2;
        let _e770 = limit_1;
        let _e772 = textureSampleLevel(reflectionHistoryTexture, reflectionHistorySampler, clamp((_e764 - _e765), (vec2(0.5f) / _e767), _e770), 0f);
        let _e774 = c_8;
        c_8 = (_e774 + _e772.xyz);
        let _e776 = back;
        let _e778 = o[0u];
        let _e780 = o[1u];
        let _e784 = size_2;
        let _e787 = limit_1;
        let _e789 = textureSampleLevel(reflectionHistoryTexture, reflectionHistorySampler, clamp((_e776 + vec2<f32>(_e778, -(_e780))), (vec2(0.5f) / _e784), _e787), 0f);
        let _e791 = c_8;
        c_8 = (_e791 + _e789.xyz);
        let _e793 = back;
        let _e795 = o[0u];
        let _e798 = o[1u];
        let _e801 = size_2;
        let _e804 = limit_1;
        let _e806 = textureSampleLevel(reflectionHistoryTexture, reflectionHistorySampler, clamp((_e793 + vec2<f32>(-(_e795), _e798)), (vec2(0.5f) / _e801), _e804), 0f);
        let _e808 = c_8;
        c_8 = (_e808 + _e806.xyz);
        let _e810 = c_8;
        c_8 = (_e810 * 0.2f);
    }
    let _e813 = surfaceMode_1[1u];
    if (_e813 < 0.5f) {
        let _e815 = c_8;
        param_53 = _e815;
        let _e816 = srgbToLinear_u0028_vf3_u003b((&param_53));
        c_8 = _e816;
    }
    let _e818 = sun_1[3u];
    let _e820 = c_8;
    c_8 = (_e820 / vec3(max(_e818, 0.000001f)));
    let _e823 = uv_5;
    let _e824 = uv_5;
    let _e828 = back;
    let _e829 = back;
    edge_2 = min(min(_e823, (vec2(1f) - _e824)), min(_e828, (vec2(1f) - _e829)));
    let _e835 = edge_2[0u];
    let _e837 = edge_2[1u];
    confidence = smoothstep(0f, 0.06f, min(_e835, _e837));
    let _e840 = hi_3;
    let _e841 = reach_2;
    let _e845 = confidence;
    confidence = (_e845 * (1f - smoothstep(0.75f, 1f, (_e840 / _e841))));
    let _e848 = history[0u];
    let _e851 = history[0u];
    let _e852 = (*roughness_2);
    let _e855 = confidence;
    confidence = (_e855 * (1f - smoothstep((0.7f * _e848), _e851, _e852)));
    let _e857 = r_1;
    let _e858 = (*v_3);
    let _e862 = confidence;
    confidence = (_e862 * (1f - smoothstep(0.55f, 0.9f, dot(_e857, _e858))));
    let _e864 = c_8;
    let _e865 = max(_e864, vec3<f32>(0f, 0f, 0f));
    let _e866 = confidence;
    let _e868 = settings[0u];
    return vec4<f32>(_e865.x, _e865.y, _e865.z, (_e866 * _e868));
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

    let _e431 = unnamed.localLights[0i][1u];
    intensity = _e431;
    (*reflection_1) = vec3<f32>(0f, 0f, 0f);
    let _e432 = (*n_8);
    param_54 = _e432;
    let _e433 = (*v_4);
    param_55 = _e433;
    let _e434 = (*roughness_3);
    param_56 = _e434;
    let _e435 = screenReflection_u0028_vf3_u003b_vf3_u003b_f1_u003b((&param_54), (&param_55), (&param_56));
    traced = _e435;
    let _e436 = screenOcclusion_u0028_();
    let _e437 = (*ao_1);
    (*ao_1) = (_e437 * _e436);
    let _e439 = intensity;
    if (_e439 < 0f) {
        let _e441 = (*base_2);
        let _e443 = (*metallic_1);
        ambient = ((_e441 * 0.12f) * (1f - _e443));
        let _e447 = traced[3u];
        if (_e447 > 0f) {
            let _e449 = (*n_8);
            let _e450 = (*v_4);
            nv = clamp(dot(_e449, _e450), 0f, 1f);
            c0_ = vec4<f32>(-1f, -0.0275f, -0.572f, 0.022f);
            c1_ = vec4<f32>(1f, 0.0425f, 1.04f, -0.04f);
            let _e453 = (*roughness_3);
            let _e454 = c0_;
            let _e456 = c1_;
            q_5 = ((_e454 * _e453) + _e456);
            let _e459 = q_5[0u];
            let _e461 = q_5[0u];
            let _e463 = nv;
            let _e468 = q_5[0u];
            let _e471 = q_5[1u];
            a004_ = ((min((_e459 * _e461), exp2((-9.28f * _e463))) * _e468) + _e471);
            let _e473 = a004_;
            let _e475 = q_5;
            ab = ((vec2<f32>(-1.04f, 1.04f) * _e473) + _e475.zw);
            let _e478 = traced;
            let _e481 = traced[3u];
            let _e483 = (*base_2);
            let _e484 = (*metallic_1);
            let _e488 = ab[0u];
            let _e491 = ab[1u];
            let _e495 = (*ao_1);
            (*reflection_1) = (((_e478.xyz * _e481) * ((mix(vec3<f32>(0.04f, 0.04f, 0.04f), _e483, vec3(_e484)) * _e488) + vec3(_e491))) * _e495);
        }
        let _e497 = ambient;
        let _e498 = (*ao_1);
        let _e500 = (*reflection_1);
        return ((_e497 * _e498) + _e500);
    }
    let _e505 = unnamed.reflectionData[2i][1u];
    layers = max(_e505, 1f);
    let _e507 = layers;
    grid_2 = vec2<f32>(6f, (8f * _e507));
    let _e510 = textureDimensions(environmentMapTexture, 0i);
    pitch_3 = (f32(vec2<i32>(_e510).x) / 6f);
    let _e515 = (*v_4);
    let _e517 = (*n_8);
    r_2 = reflect(-(_e515), _e517);
    prefiltered = vec3<f32>(0f, 0f, 0f);
    irradianceOverPi = vec3<f32>(0f, 0f, 0f);
    rest = 1f;
    let _e522 = unnamed.reflectionData[2i][0u];
    probes = i32(_e522);
    if NO_PROBES {
        probes = 0i;
    }
    i_5 = 0i;
    loop {
        let _e524 = i_5;
        if (_e524 < 4i) {
            let _e526 = i_5;
            let _e527 = probes;
            let _e529 = rest;
            if ((_e526 >= _e527) || (_e529 <= 0f)) {
                break;
            }
            let _e532 = i_5;
            param_57 = _e532;
            let _e533 = world_1;
            param_58 = _e533;
            let _e534 = probeWeight_u0028_i1_u003b_vf3_u003b((&param_57), (&param_58));
            let _e535 = rest;
            w = min(_e534, _e535);
            let _e537 = w;
            if (_e537 <= 0f) {
                continue;
            }
            let _e539 = w;
            let _e540 = i_5;
            let _e546 = unnamed.reflectionData[(5i + (2i * _e540))][3u];
            scale = (_e539 * _e546);
            let _e548 = scale;
            let _e549 = i_5;
            param_59 = _e549;
            let _e550 = world_1;
            param_60 = _e550;
            let _e551 = r_2;
            param_61 = _e551;
            let _e552 = probeDirection_u0028_i1_u003b_vf3_u003b_vf3_u003b((&param_59), (&param_60), (&param_61));
            param_62 = _e552;
            let _e553 = pitch_3;
            param_63 = _e553;
            let _e554 = cubeFace_u0028_vf3_u003b_f1_u003b((&param_62), (&param_63));
            let _e555 = i_5;
            param_64 = _e554;
            param_65 = f32((_e555 + 1i));
            let _e558 = (*roughness_3);
            param_66 = _e558;
            let _e559 = grid_2;
            param_67 = _e559;
            let _e560 = layerSpecular_u0028_vf2_u003b_f1_u003b_f1_u003b_vf2_u003b((&param_64), (&param_65), (&param_66), (&param_67));
            let _e562 = prefiltered;
            prefiltered = (_e562 + (_e560 * _e548));
            let _e564 = scale;
            let _e565 = (*n_8);
            param_68 = _e565;
            let _e566 = pitch_3;
            param_69 = _e566;
            let _e567 = cubeFace_u0028_vf3_u003b_f1_u003b((&param_68), (&param_69));
            let _e568 = i_5;
            param_70 = _e567;
            param_71 = f32((_e568 + 1i));
            let _e571 = grid_2;
            param_72 = _e571;
            let _e572 = layerDiffuse_u0028_vf2_u003b_f1_u003b_vf2_u003b((&param_70), (&param_71), (&param_72));
            let _e574 = irradianceOverPi;
            irradianceOverPi = (_e574 + (_e572 * _e564));
            let _e576 = w;
            let _e577 = rest;
            rest = (_e577 - _e576);
            continue;
        } else {
            break;
        }
        continuing {
            let _e579 = i_5;
            i_5 = (_e579 + 1i);
        }
    }
    let _e581 = rest;
    if (_e581 > 0f) {
        let _e583 = rest;
        let _e584 = intensity;
        let _e586 = r_2;
        param_73 = _e586;
        let _e587 = pitch_3;
        param_74 = _e587;
        let _e588 = environmentFace_u0028_vf3_u003b_f1_u003b((&param_73), (&param_74));
        param_75 = _e588;
        param_76 = 0f;
        let _e589 = (*roughness_3);
        param_77 = _e589;
        let _e590 = grid_2;
        param_78 = _e590;
        let _e591 = layerSpecular_u0028_vf2_u003b_f1_u003b_f1_u003b_vf2_u003b((&param_75), (&param_76), (&param_77), (&param_78));
        let _e593 = prefiltered;
        prefiltered = (_e593 + (_e591 * (_e583 * _e584)));
        let _e595 = rest;
        let _e596 = intensity;
        let _e598 = (*n_8);
        param_79 = _e598;
        let _e599 = pitch_3;
        param_80 = _e599;
        let _e600 = environmentFace_u0028_vf3_u003b_f1_u003b((&param_79), (&param_80));
        param_81 = _e600;
        param_82 = 0f;
        let _e601 = grid_2;
        param_83 = _e601;
        let _e602 = layerDiffuse_u0028_vf2_u003b_f1_u003b_vf2_u003b((&param_81), (&param_82), (&param_83));
        let _e604 = irradianceOverPi;
        irradianceOverPi = (_e604 + (_e602 * (_e595 * _e596)));
    }
    let _e606 = prefiltered;
    let _e607 = traced;
    let _e610 = traced[3u];
    prefiltered = mix(_e606, _e607.xyz, vec3(_e610));
    let _e613 = (*n_8);
    let _e614 = (*v_4);
    let _e617 = (*roughness_3);
    param_84 = vec2<f32>(clamp(dot(_e613, _e614), 0f, 1f), _e617);
    let _e619 = pitch_3;
    param_85 = _e619;
    let _e620 = innerTile_u0028_vf2_u003b_f1_u003b((&param_84), (&param_85));
    lut = _e620;
    let _e621 = lut;
    let _e623 = grid_2;
    let _e625 = textureSampleLevel(environmentMapTexture, environmentMapSampler, ((_e621 + vec2<f32>(0f, 7f)) / _e623), 0f);
    ab_1 = _e625.xy;
    let _e627 = (*base_2);
    let _e628 = (*metallic_1);
    f0_ = mix(vec3<f32>(0.04f, 0.04f, 0.04f), _e627, vec3(_e628));
    let _e631 = f0_;
    let _e633 = ab_1[0u];
    let _e636 = ab_1[1u];
    f_3 = ((_e631 * _e633) + vec3(_e636));
    let _e639 = (*ao_1);
    let _e640 = prefiltered;
    let _e642 = f_3;
    (*reflection_1) = ((_e640 * _e639) * _e642);
    let _e644 = (*reflection_1);
    let _e645 = (*ao_1);
    let _e646 = irradianceOverPi;
    let _e648 = (*base_2);
    let _e650 = (*metallic_1);
    let _e653 = f_3;
    return (_e644 + ((((_e646 * _e645) * _e648) * (1f - _e650)) * (vec3(1f) - _e653)));
}

fn unitOr_u0028_vf3_u003b_vf3_u003b(v_5: ptr<function, vec3<f32>>, fallback: ptr<function, vec3<f32>>) -> vec3<f32> {
    var length2_: f32;
    var local_11: vec3<f32>;

    let _e369 = (*v_5);
    let _e370 = (*v_5);
    length2_ = dot(_e369, _e370);
    let _e372 = length2_;
    if (_e372 > 0.00000000000000000001f) {
        let _e374 = (*v_5);
        let _e375 = length2_;
        local_11 = (_e374 * inverseSqrt(_e375));
    } else {
        let _e378 = (*fallback);
        local_11 = _e378;
    }
    let _e379 = local_11;
    return _e379;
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
    var phi_2222_: bool;
    var phi_2233_: bool;

    let _e396 = textureDimensions(localShadowMapTexture, 0i);
    size_3 = vec2<f32>(vec2<i32>(_e396));
    let _e399 = size_3;
    tile = (_e399 / vec2<f32>(6f, 4f));
    let _e401 = (*distanceToLight);
    let _e404 = tile[0u];
    footprint = ((2f * _e401) / _e404);
    let _e406 = (*spot);
    if _e406 {
        let _e407 = (*outerCos);
        let _e408 = (*outerCos);
        let _e413 = (*outerCos);
        let _e417 = footprint;
        footprint = (_e417 * min(1f, (sqrt(max(0f, (1f - (_e407 * _e408)))) / max(0.001f, _e413))));
    }
    let _e419 = surfaceNormal_1;
    param_86 = _e419;
    param_87 = vec3<f32>(0f, 1f, 0f);
    let _e420 = unitOr_u0028_vf3_u003b_vf3_u003b((&param_86), (&param_87));
    normal = _e420;
    let _e421 = normal;
    let _e422 = (*l_3);
    nl = dot(_e421, _e422);
    let _e424 = nl;
    if (_e424 < 0f) {
        let _e426 = normal;
        normal = -(_e426);
    }
    let _e428 = world_1;
    let _e429 = footprint;
    let _e430 = normal;
    let _e431 = nl;
    let _e432 = nl;
    let _e438 = (*l_3);
    receiver = (_e428 + (((_e430 * sqrt(max(0f, (1f - (_e431 * _e432))))) + (_e438 * 0.125f)) * _e429));
    let _e443 = (*spot);
    if _e443 {
        local_12 = 0i;
    } else {
        let _e444 = receiver;
        let _e445 = (*position);
        param_88 = (_e444 - _e445);
        let _e447 = pointFace_u0028_vf3_u003b((&param_88));
        local_12 = _e447;
    }
    let _e448 = local_12;
    face_3 = _e448;
    let _e449 = (*slot);
    let _e451 = face_3;
    let _e455 = unnamed.localMatrices[((6i * _e449) + _e451)];
    let _e456 = receiver;
    clip_4 = (_e455 * vec4<f32>(_e456.x, _e456.y, _e456.z, 1f));
    let _e463 = clip_4[3u];
    if (_e463 <= 0f) {
        return 1f;
    }
    let _e465 = clip_4;
    let _e468 = clip_4[3u];
    p_11 = (_e465.xyz / vec3(_e468));
    let _e472 = p_11[2u];
    let _e473 = (_e472 < 0f);
    phi_2222_ = _e473;
    if !(_e473) {
        let _e476 = p_11[2u];
        phi_2222_ = (_e476 > 1f);
    }
    let _e479 = phi_2222_;
    phi_2233_ = _e479;
    if !(_e479) {
        let _e481 = p_11;
        phi_2233_ = any((abs(_e481.xy) > vec2<f32>(1.00001f, 1.00001f)));
    }
    let _e487 = phi_2233_;
    if _e487 {
        return 1f;
    }
    let _e488 = p_11;
    uv_6 = ((_e488.xy * 0.5f) + vec2(0.5f));
    let _e494 = uv_6[1u];
    uv_6[1u] = (1f - _e494);
    let _e497 = uv_6;
    let _e498 = tile;
    texel_1 = ((_e497 * _e498) - vec2(0.5f));
    let _e502 = texel_1;
    first = (floor(_e502) + vec2(0.5f));
    let _e506 = tile;
    let _e507 = face_3;
    let _e509 = (*slot);
    origin = (_e506 * vec2<f32>(f32(_e507), f32(_e509)));
    let _e513 = origin;
    let _e514 = first;
    let _e515 = tile;
    let _e520 = size_3;
    lo_4 = ((_e513 + clamp(_e514, vec2<f32>(0.5f, 0.5f), (_e515 - vec2(0.5f)))) / _e520);
    let _e522 = origin;
    let _e523 = first;
    let _e526 = tile;
    let _e531 = size_3;
    hi_4 = ((_e522 + clamp((_e523 + vec2(1f)), vec2<f32>(0.5f, 0.5f), (_e526 - vec2(0.5f)))) / _e531);
    let _e533 = texel_1;
    f_4 = fract(_e533);
    let _e536 = p_11[2u];
    z_2 = (_e536 - 0.0000005f);
    let _e538 = z_2;
    let _e539 = lo_4;
    let _e540 = textureSampleLevel(localShadowMapTexture, localShadowMapSampler, _e539, 0f);
    a_3 = step(_e538, _e540.x);
    let _e543 = z_2;
    let _e545 = hi_4[0u];
    let _e547 = lo_4[1u];
    let _e549 = textureSampleLevel(localShadowMapTexture, localShadowMapSampler, vec2<f32>(_e545, _e547), 0f);
    b_2 = step(_e543, _e549.x);
    let _e552 = z_2;
    let _e554 = lo_4[0u];
    let _e556 = hi_4[1u];
    let _e558 = textureSampleLevel(localShadowMapTexture, localShadowMapSampler, vec2<f32>(_e554, _e556), 0f);
    c_9 = step(_e552, _e558.x);
    let _e561 = z_2;
    let _e562 = hi_4;
    let _e563 = textureSampleLevel(localShadowMapTexture, localShadowMapSampler, _e562, 0f);
    d_7 = step(_e561, _e563.x);
    let _e566 = a_3;
    let _e567 = b_2;
    let _e569 = f_4[0u];
    let _e571 = c_9;
    let _e572 = d_7;
    let _e574 = f_4[0u];
    let _e577 = f_4[1u];
    return mix(mix(_e566, _e567, _e569), mix(_e571, _e572, _e574), _e577);
}

fn lightTexel_u0028_i1_u003b(index: ptr<function, i32>) -> vec4<f32> {
    let _e366 = (*index);
    let _e368 = (*index);
    let _e372 = textureLoad(localLightDataTexture, vec2<i32>((_e366 & 255i), (_e368 >> u32(8i))), 0i);
    return _e372;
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

    let _e388 = (*v_6);
    let _e389 = (*l_4);
    param_89 = (_e388 + _e389);
    let _e391 = (*n_9);
    param_90 = _e391;
    let _e392 = unitOr_u0028_vf3_u003b_vf3_u003b((&param_89), (&param_90));
    h_3 = _e392;
    let _e393 = (*n_9);
    let _e394 = (*l_4);
    nl_1 = clamp(dot(_e393, _e394), 0f, 1f);
    let _e397 = (*n_9);
    let _e398 = (*v_6);
    nv_1 = clamp(dot(_e397, _e398), 0f, 1f);
    let _e401 = (*n_9);
    let _e402 = h_3;
    nh = clamp(dot(_e401, _e402), 0f, 1f);
    let _e405 = (*v_6);
    let _e406 = h_3;
    vh = clamp(dot(_e405, _e406), 0f, 1f);
    let _e409 = (*roughness_4);
    let _e410 = (*roughness_4);
    alpha = (_e409 * _e410);
    let _e412 = alpha;
    let _e413 = alpha;
    a2_ = (_e412 * _e413);
    let _e415 = nh;
    let _e416 = nh;
    let _e419 = a2_;
    let _e420 = nh;
    let _e422 = nh;
    f_5 = ((1f - (_e415 * _e416)) + ((_e419 * _e420) * _e422));
    let _e425 = a2_;
    let _e426 = f_5;
    let _e428 = f_5;
    distribution = (_e425 / ((3.1415927f * _e426) * _e428));
    let _e431 = nl_1;
    let _e432 = nv_1;
    let _e433 = nv_1;
    let _e435 = a2_;
    let _e438 = a2_;
    let _e442 = nv_1;
    let _e443 = nl_1;
    let _e444 = nl_1;
    let _e446 = a2_;
    let _e449 = a2_;
    smith = ((_e431 * sqrt((((_e432 * _e433) * (1f - _e435)) + _e438))) + (_e442 * sqrt((((_e443 * _e444) * (1f - _e446)) + _e449))));
    let _e454 = smith;
    if (_e454 > 0f) {
        let _e456 = distribution;
        let _e457 = smith;
        local_13 = (_e456 * (0.5f / _e457));
    } else {
        local_13 = 0f;
    }
    let _e460 = local_13;
    specular = _e460;
    let _e461 = vh;
    schlick = pow((1f - _e461), 5f);
    let _e464 = (*base_3);
    let _e467 = specular;
    let _e469 = schlick;
    dielectric = mix((_e464 / vec3(3.1415927f)), vec3(_e467), vec3((0.04f + (0.96f * _e469))));
    let _e474 = (*base_3);
    let _e475 = schlick;
    let _e478 = specular;
    metal = (mix(_e474, vec3<f32>(1f, 1f, 1f), vec3(_e475)) * _e478);
    let _e480 = nl_1;
    let _e482 = dielectric;
    let _e483 = metal;
    let _e484 = (*metallic_2);
    return (mix(_e482, _e483, vec3(_e484)) * (3.1415927f * _e480));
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
        let _e381 = layer_4;
        if (_e381 < 2i) {
            let _e383 = (*xz_1);
            let _e385 = layer_4;
            let _e388 = layer_4;
            p_12 = ((_e383 * 3.1f) + vec2<f32>((f32(_e385) * 17.3f), (f32(_e388) * 7.9f)));
            let _e393 = p_12;
            cell = floor(_e393);
            let _e395 = cell;
            let _e396 = layer_4;
            param_91 = (_e395 + vec2((f32(_e396) * 31f)));
            let _e401 = hash21_u0028_vf2_u003b((&param_91));
            seed = _e401;
            let _e402 = cell;
            let _e405 = seed;
            let _e406 = cell;
            param_92 = (_e406 + vec2(5.7f));
            let _e409 = hash21_u0028_vf2_u003b((&param_92));
            center_1 = ((_e402 + vec2(0.25f)) + (vec2<f32>(_e405, _e409) * 0.5f));
            let _e413 = (*time_2);
            let _e415 = seed;
            age = fract(((_e413 * 1.1f) + (_e415 * 7.3f)));
            let _e419 = p_12;
            let _e420 = center_1;
            d_8 = (_e419 - _e420);
            let _e422 = d_8;
            r_3 = length(_e422);
            let _e424 = r_3;
            let _e425 = age;
            ring = (_e424 - (_e425 * 0.45f));
            let _e428 = ring;
            let _e431 = ring;
            let _e433 = ring;
            let _e438 = age;
            wave = ((sin((_e428 * 42f)) * exp(((-(_e431) * _e433) * 160f))) * (1f - _e438));
            let _e441 = r_3;
            if (_e441 > 0.0001f) {
                let _e443 = d_8;
                let _e444 = r_3;
                let _e447 = wave;
                local_14 = ((_e443 / vec2(_e444)) * _e447);
            } else {
                local_14 = vec2<f32>(0f, 0f);
            }
            let _e449 = local_14;
            let _e450 = slope_1;
            slope_1 = (_e450 + _e449);
            continue;
        } else {
            break;
        }
        continuing {
            let _e452 = layer_4;
            layer_4 = (_e452 + 1i);
        }
    }
    let _e454 = slope_1;
    return (_e454 * 0.5f);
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

    let _e391 = world_1;
    param_93 = _e391;
    let _e392 = shelterCover_u0028_vf3_u003b((&param_93));
    cover_2 = _e392;
    let _e396 = unnamed.weatherData[0i][0u];
    let _e400 = unnamed.weatherData[1i][0u];
    let _e401 = cover_2;
    wet = mix(_e396, _e400, _e401);
    let _e406 = unnamed.weatherData[0i][2u];
    let _e410 = unnamed.weatherData[1i][1u];
    let _e411 = cover_2;
    snow = mix(_e406, _e410, _e411);
    let _e416 = unnamed.weatherData[0i][1u];
    let _e417 = cover_2;
    puddles = (_e416 * (1f - _e417));
    let _e423 = unnamed.weatherData[0i][3u];
    let _e424 = cover_2;
    rain = (_e423 * (1f - _e424));
    let _e428 = (*geometric)[1u];
    up_1 = clamp(_e428, 0f, 1f);
    let _e430 = world_1;
    let _e435 = unnamed.weatherData[2i][3u];
    xz_2 = (_e430.xz / vec2(max(_e435, 0.001f)));
    let _e439 = xz_2;
    param_94 = _e439;
    let _e440 = noise2_u0028_vf2_u003b((&param_94));
    let _e442 = xz_2;
    param_95 = ((_e442 * 2.7f) + vec2(3.1f));
    let _e446 = noise2_u0028_vf2_u003b((&param_95));
    let _e449 = xz_2;
    param_96 = ((_e449 * 7.3f) + vec2(1.7f));
    let _e453 = noise2_u0028_vf2_u003b((&param_96));
    pattern = (((0.62f * _e440) + (0.26f * _e446)) + (0.12f * _e453));
    let _e456 = wet;
    if (_e456 > 0f) {
        let _e458 = wet;
        let _e459 = up_1;
        let _e463 = pattern;
        w_1 = ((_e458 * (0.45f + (0.55f * _e459))) * (0.85f + (0.3f * _e463)));
        let _e467 = w_1;
        w_1 = clamp(_e467, 0f, 1f);
        let _e469 = w_1;
        let _e471 = (*metallic_3);
        let _e475 = (*base_4);
        (*base_4) = (_e475 * (1f - ((0.5f * _e469) * (1f - _e471))));
        let _e477 = (*roughness_5);
        let _e478 = (*roughness_5);
        let _e480 = w_1;
        (*roughness_5) = mix(_e477, min(_e478, 0.12f), _e480);
    }
    let _e482 = puddles;
    let _e484 = up_1;
    if ((_e482 > 0f) && (_e484 > 0.9f)) {
        let _e487 = puddles;
        let _e490 = puddles;
        let _e493 = pattern;
        let _e496 = up_1;
        water = (smoothstep(((1f - _e487) - 0.04f), ((1f - _e490) + 0.04f), (1f - _e493)) * smoothstep(0.9f, 0.97f, _e496));
        let _e499 = water;
        let _e501 = (*metallic_3);
        let _e505 = (*base_4);
        (*base_4) = (_e505 * (1f - ((0.35f * _e499) * (1f - _e501))));
        let _e507 = (*metallic_3);
        let _e508 = water;
        (*metallic_3) = mix(_e507, 0f, _e508);
        let _e510 = (*roughness_5);
        let _e511 = water;
        (*roughness_5) = mix(_e510, 0.02f, _e511);
        let _e513 = (*ao_2);
        let _e514 = water;
        (*ao_2) = mix(_e513, 1f, _e514);
        let _e516 = rain;
        if (_e516 > 0f) {
            let _e518 = rain;
            let _e519 = world_1;
            param_97 = _e519.xz;
            let _e522 = camera_1[3u];
            param_98 = _e522;
            let _e523 = ripples_u0028_vf2_u003b_f1_u003b((&param_97), (&param_98));
            local_15 = (_e523 * _e518);
        } else {
            local_15 = vec2<f32>(0f, 0f);
        }
        let _e525 = local_15;
        slope_2 = _e525;
        let _e526 = (*n_10);
        let _e528 = slope_2[0u];
        let _e531 = slope_2[1u];
        let _e535 = water;
        (*n_10) = normalize(mix(_e526, normalize(vec3<f32>(-(_e528), 1f, -(_e531))), vec3(_e535)));
    }
    let _e539 = snow;
    if (_e539 > 0f) {
        let _e541 = up_1;
        let _e543 = snow;
        let _e546 = snow;
        let _e549 = pattern;
        let _e552 = world_1;
        param_99 = (_e552.xz * 9.1f);
        let _e555 = noise2_u0028_vf2_u003b((&param_99));
        lying = (smoothstep(0.35f, 0.8f, _e541) * smoothstep(((1f - _e543) - 0.1f), ((1f - _e546) + 0.1f), ((1f - (0.5f * _e549)) - (0.5f * _e555))));
        let _e560 = (*base_4);
        let _e561 = lying;
        (*base_4) = mix(_e560, vec3<f32>(0.88f, 0.9f, 0.93f), vec3(_e561));
        let _e564 = (*metallic_3);
        let _e565 = lying;
        (*metallic_3) = mix(_e564, 0f, _e565);
        let _e567 = (*roughness_5);
        let _e568 = lying;
        (*roughness_5) = mix(_e567, 0.7f, _e568);
        let _e570 = (*ao_2);
        let _e571 = lying;
        (*ao_2) = mix(_e570, 1f, _e571);
        let _e573 = (*n_10);
        let _e574 = (*geometric);
        let _e575 = lying;
        (*n_10) = normalize(mix(_e573, _e574, vec3(_e575)));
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

    let _e380 = world_1;
    let _e381 = dpdx(_e380);
    dx = _e381;
    let _e382 = world_1;
    let _e383 = dpdy(_e382);
    dy = _e383;
    let _e384 = coord_1;
    let _e385 = dpdx(_e384);
    uvX = _e385;
    let _e386 = coord_1;
    let _e387 = dpdy(_e386);
    uvY = _e387;
    let _e389 = uvX[0u];
    let _e391 = uvY[1u];
    let _e394 = uvX[1u];
    let _e396 = uvY[0u];
    det_1 = ((_e389 * _e391) - (_e394 * _e396));
    let _e399 = det_1;
    let _e400 = det_1;
    let _e402 = uvX;
    let _e403 = uvX;
    let _e406 = uvY;
    let _e407 = uvY;
    if ((_e399 * _e400) <= ((0.0000000001f * dot(_e402, _e403)) * dot(_e406, _e407))) {
        let _e411 = (*n_11);
        return _e411;
    }
    let _e412 = dx;
    let _e414 = uvY[1u];
    let _e416 = dy;
    let _e418 = uvX[1u];
    let _e421 = det_1;
    du = (((_e412 * _e414) - (_e416 * _e418)) * sign(_e421));
    let _e424 = dy;
    let _e426 = uvX[0u];
    let _e428 = dx;
    let _e430 = uvY[0u];
    let _e433 = det_1;
    dv = (((_e424 * _e426) - (_e428 * _e430)) * sign(_e433));
    let _e436 = du;
    let _e437 = (*n_11);
    let _e438 = (*n_11);
    let _e439 = du;
    tangent = (_e436 - (_e437 * dot(_e438, _e439)));
    let _e443 = tangent;
    let _e444 = tangent;
    let _e446 = du;
    let _e447 = du;
    if (dot(_e443, _e444) <= (0.0000000001f * dot(_e446, _e447))) {
        let _e451 = (*n_11);
        return _e451;
    }
    let _e452 = tangent;
    tangent = normalize(_e452);
    let _e454 = (*n_11);
    let _e455 = tangent;
    bitangent = cross(_e454, _e455);
    let _e457 = bitangent;
    let _e458 = dv;
    handedness = dot(_e457, _e458);
    let _e460 = handedness;
    let _e461 = handedness;
    let _e463 = dv;
    let _e464 = dv;
    if ((_e460 * _e461) <= (0.0000000001f * dot(_e463, _e464))) {
        let _e468 = (*n_11);
        return _e468;
    }
    let _e469 = (*sampleRGB);
    local_16 = ((_e469 * 2f) - vec3(1f));
    let _e474 = emissionNormal_1[3u];
    let _e475 = local_16;
    let _e477 = (_e475.xy * _e474);
    local_16[0u] = _e477.x;
    local_16[1u] = _e477.y;
    let _e482 = tangent;
    let _e484 = local_16[0u];
    let _e486 = bitangent;
    let _e487 = handedness;
    let _e491 = local_16[1u];
    let _e494 = (*n_11);
    let _e496 = local_16[2u];
    param_100 = (((_e482 * _e484) + ((_e486 * sign(_e487)) * _e491)) + (_e494 * _e496));
    let _e499 = (*n_11);
    param_101 = _e499;
    let _e500 = unitOr_u0028_vf3_u003b_vf3_u003b((&param_100), (&param_101));
    return _e500;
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
    var phi_4292_: bool;

    let _e489 = baseFactor_1;
    let _e490 = albedo_1;
    base_5 = (_e489 * _e490);
    let _e492 = emissionNormal_1;
    emission = _e492.xyz;
    orm = vec3<f32>(1f, 1f, 1f);
    let _e494 = surfaceNormal_1;
    param_102 = _e494;
    param_103 = vec3<f32>(0f, 1f, 0f);
    let _e495 = unitOr_u0028_vf3_u003b_vf3_u003b((&param_102), (&param_103));
    n_12 = _e495;
    let _e496 = world_1;
    let _e497 = dpdx(_e496);
    dpdx_3 = _e497;
    let _e498 = world_1;
    let _e499 = dpdy(_e498);
    dpdy_3 = _e499;
    let _e501 = metalRoughOcclusion_1[3u];
    if (_e501 > 0.5f) {
        let _e503 = mapRegion_1;
        tile_1 = (_e503.zw * 0.5f);
        let _e506 = textureDimensions(atlasTexture, 0i);
        edge_3 = (vec2(0.5f) / vec2<f32>(vec2<i32>(_e506)));
        let _e511 = mapRegion_1;
        let _e513 = coord_1;
        let _e514 = tile_1;
        let _e516 = edge_3;
        let _e517 = edge_3;
        let _e518 = tile_1;
        let _e519 = edge_3;
        uv_7 = (_e511.xy + clamp((_e513 * _e514), _e516, max(_e517, (_e518 - _e519))));
        let _e524 = uv_7;
        let _e525 = textureSample(atlasTexture, atlasSampler, _e524);
        colorMap = _e525;
        let _e526 = colorMap;
        param_104 = _e526.xyz;
        let _e528 = srgbToLinear_u0028_vf3_u003b((&param_104));
        let _e530 = colorMap[3u];
        let _e535 = base_5;
        base_5 = (_e535 * vec4<f32>(_e528.x, _e528.y, _e528.z, _e530));
        let _e537 = uv_7;
        let _e539 = tile_1[0u];
        let _e542 = textureSample(atlasTexture, atlasSampler, (_e537 + vec2<f32>(_e539, 0f)));
        let _e543 = n_12;
        param_105 = _e543;
        param_106 = _e542.xyz;
        let _e545 = mappedNormal_u0028_vf3_u003b_vf3_u003b((&param_105), (&param_106));
        n_12 = _e545;
        let _e546 = uv_7;
        let _e548 = tile_1[1u];
        let _e551 = textureSample(atlasTexture, atlasSampler, (_e546 + vec2<f32>(0f, _e548)));
        orm = _e551.xyz;
        let _e553 = uv_7;
        let _e554 = tile_1;
        let _e556 = textureSample(atlasTexture, atlasSampler, (_e553 + _e554));
        param_107 = _e556.xyz;
        let _e558 = srgbToLinear_u0028_vf3_u003b((&param_107));
        let _e559 = emission;
        emission = (_e559 * _e558);
    }
    let _e562 = metalRoughOcclusion_1[0u];
    let _e564 = orm[2u];
    metallic_4 = clamp((_e562 * _e564), 0f, 1f);
    let _e568 = metalRoughOcclusion_1[1u];
    let _e570 = orm[1u];
    roughness_6 = clamp((_e568 * _e570), 0.045f, 1f);
    let _e574 = orm[0u];
    let _e576 = metalRoughOcclusion_1[2u];
    ao_3 = mix(1f, _e574, _e576);
    let _e581 = unnamed.weatherData[1i][3u];
    let _e582 = (_e581 > 0f);
    phi_4292_ = _e582;
    if !(_e582) {
        let _e586 = unnamed.weatherData[0i];
        let _e589 = unnamed.weatherData[0i];
        let _e594 = unnamed.weatherData[1i][0u];
        let _e599 = unnamed.weatherData[1i][1u];
        phi_4292_ = (((dot(_e586, _e589) + _e594) + _e599) > 0f);
    }
    let _e603 = phi_4292_;
    weather = _e603;
    if NO_WEATHER {
        weather = false;
    }
    let _e604 = weather;
    if _e604 {
        let _e605 = base_5;
        b_3 = _e605.xyz;
        let _e607 = surfaceNormal_1;
        param_108 = _e607;
        param_109 = vec3<f32>(0f, 1f, 0f);
        let _e608 = unitOr_u0028_vf3_u003b_vf3_u003b((&param_108), (&param_109));
        let _e609 = b_3;
        param_110 = _e609;
        let _e610 = metallic_4;
        param_111 = _e610;
        let _e611 = roughness_6;
        param_112 = _e611;
        let _e612 = ao_3;
        param_113 = _e612;
        let _e613 = n_12;
        param_114 = _e613;
        param_115 = _e608;
        applyWeather_u0028_vf3_u003b_f1_u003b_f1_u003b_f1_u003b_vf3_u003b_vf3_u003b((&param_110), (&param_111), (&param_112), (&param_113), (&param_114), (&param_115));
        let _e614 = param_110;
        b_3 = _e614;
        let _e615 = param_111;
        metallic_4 = _e615;
        let _e616 = param_112;
        roughness_6 = _e616;
        let _e617 = param_113;
        ao_3 = _e617;
        let _e618 = param_114;
        n_12 = _e618;
        let _e619 = b_3;
        base_5[0u] = _e619.x;
        base_5[1u] = _e619.y;
        base_5[2u] = _e619.z;
    }
    let _e626 = base_5;
    shadedBase = _e626.xyz;
    let _e628 = camera_1;
    let _e630 = world_1;
    param_116 = (_e628.xyz - _e630);
    let _e632 = n_12;
    param_117 = _e632;
    let _e633 = unitOr_u0028_vf3_u003b_vf3_u003b((&param_116), (&param_117));
    v_7 = _e633;
    let _e634 = sun_1;
    param_118 = _e634.xyz;
    param_119 = vec3<f32>(0f, 0f, 0f);
    let _e636 = unitOr_u0028_vf3_u003b_vf3_u003b((&param_118), (&param_119));
    l_5 = _e636;
    let _e637 = surfaceNormal_1;
    param_120 = _e637;
    let _e638 = n_12;
    param_121 = _e638;
    let _e639 = unitOr_u0028_vf3_u003b_vf3_u003b((&param_120), (&param_121));
    param_122 = _e639;
    let _e640 = dpdx_3;
    param_123 = _e640;
    let _e641 = dpdy_3;
    param_124 = _e641;
    let _e642 = sunVisibility_u0028_vf3_u003b_vf3_u003b_vf3_u003b((&param_122), (&param_123), (&param_124));
    shadow_1 = _e642;
    let _e643 = shadedBase;
    param_125 = _e643;
    let _e644 = metallic_4;
    param_126 = _e644;
    let _e645 = roughness_6;
    param_127 = _e645;
    let _e646 = n_12;
    param_128 = _e646;
    let _e647 = v_7;
    param_129 = _e647;
    let _e648 = l_5;
    param_130 = _e648;
    let _e649 = directBrdf_u0028_vf3_u003b_f1_u003b_f1_u003b_vf3_u003b_vf3_u003b_vf3_u003b((&param_125), (&param_126), (&param_127), (&param_128), (&param_129), (&param_130));
    let _e650 = shadow_1;
    direct_1 = (_e649 * _e650);
    first_1 = 0i;
    count_3 = 0i;
    let _e655 = unnamed.localLights[0i][0u];
    clustered = (_e655 > 0.5f);
    if NO_LOCAL_LIGHTS {
        clustered = false;
    }
    let _e657 = clustered;
    if _e657 {
        let _e660 = unnamed.localLights[1i];
        grid_3 = _e660;
        let _e663 = unnamed.localLights[2i];
        slices = _e663;
        let _e664 = screenPosition_1;
        let _e667 = screenPosition_1[2u];
        ndc_7 = (_e664.xy / vec2(_e667));
        let _e670 = ndc_7;
        let _e674 = grid_3;
        let _e678 = grid_3;
        tile_2 = vec2<i32>(clamp(floor((((_e670 * 0.5f) + vec2(0.5f)) * _e674.xy)), vec2<f32>(0f, 0f), (_e678.xy - vec2(1f))));
        let _e684 = world_1;
        let _e685 = camera_1;
        range = length((_e684 - _e685.xyz));
        let _e689 = range;
        let _e691 = slices[0u];
        if (_e689 <= _e691) {
            local_17 = 0i;
        } else {
            let _e693 = range;
            let _e695 = slices[0u];
            let _e699 = slices[1u];
            local_17 = i32(floor((log((_e693 / _e695)) * _e699)));
        }
        let _e703 = local_17;
        slice = _e703;
        let _e704 = slice;
        let _e706 = grid_3[2u];
        if (_e704 < i32(_e706)) {
            let _e709 = slice;
            let _e711 = grid_3[1u];
            let _e715 = tile_2[1u];
            let _e718 = grid_3[0u];
            let _e722 = tile_2[0u];
            cluster = ((((_e709 * i32(_e711)) + _e715) * i32(_e718)) + _e722);
            let _e725 = grid_3[3u];
            let _e727 = cluster;
            param_131 = (i32(_e725) + (_e727 / 2i));
            let _e730 = lightTexel_u0028_i1_u003b((&param_131));
            ranges = _e730;
            let _e731 = cluster;
            if ((_e731 & 1i) == 0i) {
                let _e734 = ranges;
                local_18 = _e734.xy;
            } else {
                let _e736 = ranges;
                local_18 = _e736.zw;
            }
            let _e738 = local_18;
            entry = _e738;
            let _e740 = entry[0u];
            first_1 = i32(_e740);
            let _e743 = entry[1u];
            count_3 = i32(_e743);
        }
    }
    k_4 = 0i;
    loop {
        let _e745 = k_4;
        let _e746 = count_3;
        if (_e745 < _e746) {
            let _e748 = first_1;
            let _e749 = k_4;
            item = (_e748 + _e749);
            let _e754 = unnamed.localLights[2i][2u];
            let _e756 = item;
            param_132 = (i32(_e754) + (_e756 / 4i));
            let _e759 = lightTexel_u0028_i1_u003b((&param_132));
            let _e760 = item;
            let _e761 = (_e760 & 3i);
            i_6 = i32(select(select(select(_e759[0i], _e759[1i], (1i == _e761)), _e759[2i], (2i == _e761)), _e759[3i], (3i == _e761)));
            let _e777 = i_6;
            offset_1 = (4i * _e777);
            let _e779 = offset_1;
            param_133 = _e779;
            let _e780 = lightTexel_u0028_i1_u003b((&param_133));
            source = _e780;
            let _e781 = offset_1;
            param_134 = (_e781 + 1i);
            let _e783 = lightTexel_u0028_i1_u003b((&param_134));
            intensity_1 = _e783;
            let _e784 = intensity_1;
            if !(any((_e784.xyz > vec3<f32>(0f, 0f, 0f)))) {
                continue;
            }
            let _e789 = source;
            let _e791 = world_1;
            delta = (_e789.xyz - _e791);
            let _e793 = delta;
            let _e794 = delta;
            d2_ = dot(_e793, _e794);
            let _e797 = source[3u];
            let _e799 = source[3u];
            r2_ = (_e797 * _e799);
            let _e801 = d2_;
            let _e803 = d2_;
            let _e804 = r2_;
            if ((_e801 <= 0.00000000000000000001f) || (_e803 >= _e804)) {
                continue;
            }
            let _e807 = delta;
            let _e808 = d2_;
            toward = (_e807 * inverseSqrt(_e808));
            let _e811 = n_12;
            let _e812 = toward;
            if (dot(_e811, _e812) <= 0f) {
                continue;
            }
            let _e815 = d2_;
            let _e816 = r2_;
            ratio = (_e815 / _e816);
            let _e818 = ratio;
            let _e819 = ratio;
            cutoff = max(0f, (1f - (_e818 * _e819)));
            let _e823 = cutoff;
            let _e824 = cutoff;
            let _e826 = d2_;
            attenuation = ((_e823 * _e824) / max(_e826, 0.0001f));
            let _e830 = intensity_1[3u];
            spot_1 = (_e830 > 0.5f);
            let _e832 = offset_1;
            param_135 = (_e832 + 2i);
            let _e834 = lightTexel_u0028_i1_u003b((&param_135));
            cone = _e834;
            let _e835 = offset_1;
            param_136 = (_e835 + 3i);
            let _e837 = lightTexel_u0028_i1_u003b((&param_136));
            settings_1 = _e837;
            let _e838 = spot_1;
            if _e838 {
                let _e839 = cone;
                let _e841 = toward;
                angle = dot(_e839.xyz, -(_e841));
                let _e844 = angle;
                let _e846 = cone[3u];
                if (_e844 <= _e846) {
                    continue;
                }
                let _e849 = settings_1[0u];
                let _e851 = cone[3u];
                if (_e849 > _e851) {
                    let _e854 = cone[3u];
                    let _e856 = settings_1[0u];
                    let _e857 = angle;
                    let _e859 = attenuation;
                    attenuation = (_e859 * smoothstep(_e854, _e856, _e857));
                }
            }
            let _e862 = settings_1[1u];
            if (_e862 > 0.5f) {
                let _e865 = settings_1[1u];
                let _e868 = d2_;
                param_137 = (i32(_e865) - 1i);
                let _e870 = spot_1;
                param_138 = _e870;
                let _e871 = source;
                param_139 = _e871.xyz;
                let _e873 = toward;
                param_140 = _e873;
                param_141 = sqrt(_e868);
                let _e875 = cone[3u];
                param_142 = _e875;
                let _e876 = localVisibility_u0028_i1_u003b_b1_u003b_vf3_u003b_vf3_u003b_f1_u003b_f1_u003b((&param_137), (&param_138), (&param_139), (&param_140), (&param_141), (&param_142));
                let _e877 = attenuation;
                attenuation = (_e877 * _e876);
            }
            let _e879 = shadedBase;
            param_143 = _e879;
            let _e880 = metallic_4;
            param_144 = _e880;
            let _e881 = roughness_6;
            param_145 = _e881;
            let _e882 = n_12;
            param_146 = _e882;
            let _e883 = v_7;
            param_147 = _e883;
            let _e884 = toward;
            param_148 = _e884;
            let _e885 = directBrdf_u0028_vf3_u003b_f1_u003b_f1_u003b_vf3_u003b_vf3_u003b_vf3_u003b((&param_143), (&param_144), (&param_145), (&param_146), (&param_147), (&param_148));
            let _e886 = intensity_1;
            let _e889 = attenuation;
            let _e892 = direct_1;
            direct_1 = (_e892 + ((_e885 * _e886.xyz) * (_e889 / 3.1415927f)));
            continue;
        } else {
            break;
        }
        continuing {
            let _e894 = k_4;
            k_4 = (_e894 + 1i);
        }
    }
    let _e896 = shadedBase;
    param_149 = _e896;
    let _e897 = metallic_4;
    param_150 = _e897;
    let _e898 = roughness_6;
    param_151 = _e898;
    let _e899 = ao_3;
    param_152 = _e899;
    let _e900 = n_12;
    param_153 = _e900;
    let _e901 = v_7;
    param_154 = _e901;
    let _e902 = indirectLight_u0028_vf3_u003b_f1_u003b_f1_u003b_f1_u003b_vf3_u003b_vf3_u003b_vf3_u003b((&param_149), (&param_150), (&param_151), (&param_152), (&param_153), (&param_154), (&param_155));
    let _e903 = param_155;
    reflection_2 = _e903;
    ambient_1 = _e902;
    let _e904 = shadedBase;
    param_156 = _e904;
    let _e905 = metallic_4;
    param_157 = _e905;
    let _e906 = ao_3;
    param_158 = _e906;
    let _e907 = n_12;
    param_159 = _e907;
    let _e908 = lightningLight_u0028_vf3_u003b_f1_u003b_f1_u003b_vf3_u003b((&param_156), (&param_157), (&param_158), (&param_159));
    flash_1 = _e908;
    let _e909 = debugView_u0028_();
    view_1 = _e909;
    let _e910 = view_1;
    if (_e910 != 0i) {
        let _e912 = direct_1;
        let _e913 = flash_1;
        let _e916 = sun_1[3u];
        let _e918 = ambient_1;
        let _e919 = reflection_2;
        let _e922 = sun_1[3u];
        let _e924 = reflection_2;
        let _e926 = sun_1[3u];
        let _e928 = view_1;
        param_160 = _e928;
        let _e929 = base_5;
        param_161 = _e929.xyz;
        let _e931 = n_12;
        param_162 = _e931;
        let _e932 = roughness_6;
        param_163 = _e932;
        param_164 = ((_e912 + _e913) * _e916);
        param_165 = ((_e918 - _e919) * _e922);
        param_166 = (_e924 * _e926);
        let _e933 = shadow_1;
        param_167 = _e933;
        let _e934 = debugPixel_u0028_i1_u003b_vf3_u003b_vf3_u003b_f1_u003b_vf3_u003b_vf3_u003b_vf3_u003b_f1_u003b((&param_160), (&param_161), (&param_162), (&param_163), (&param_164), (&param_165), (&param_166), (&param_167));
        return _e934;
    }
    let _e935 = flash_1;
    let _e936 = ambient_1;
    ambient_1 = (_e936 + _e935);
    let _e938 = direct_1;
    let _e939 = ambient_1;
    let _e941 = emission;
    param_168 = ((_e938 + _e939) + _e941);
    let _e943 = applyHaze_u0028_vf3_u003b((&param_168));
    let _e945 = sun_1[3u];
    radiance = (_e943 * _e945);
    let _e948 = surfaceMode_1[1u];
    if (_e948 > 0.5f) {
        let _e950 = radiance;
        let _e953 = clamp(_e950, vec3(0f), vec3(65504f));
        let _e955 = base_5[3u];
        return vec4<f32>(_e953.x, _e953.y, _e953.z, _e955);
    }
    let _e960 = radiance;
    param_169 = _e960;
    let _e961 = linearToSrgb_u0028_vf3_u003b((&param_169));
    let _e963 = base_5[3u];
    return vec4<f32>(_e961.x, _e961.y, _e961.z, _e963);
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
    var phi_5255_: bool;

    let _e437 = surfaceMode_1[0u];
    kind = _e437;
    let _e438 = kind;
    if (_e438 == 8f) {
        let _e440 = physicalColor_u0028_();
        pixel = _e440;
        let _e441 = debugView_u0028_();
        if (_e441 == 0i) {
            let _e443 = softEdge_u0028_();
            let _e445 = pixel[3u];
            pixel[3u] = (_e445 * _e443);
        }
        return;
    }
    let _e448 = world_1;
    let _e449 = camera_1;
    path_1 = (_e448 - _e449.xyz);
    let _e452 = path_1;
    dist_1 = max(0.001f, length(_e452));
    let _e455 = path_1;
    let _e456 = dist_1;
    ray_1 = (_e455 / vec3(_e456));
    let _e459 = ray_1;
    let _e460 = sun_1;
    light_3 = max(0f, dot(_e459, _e460.xyz));
    let _e464 = screenPosition_1;
    let _e467 = screenPosition_1[2u];
    ndc_8 = (_e464.xy / vec2(_e467));
    let _e470 = debugView_u0028_();
    view_2 = _e470;
    let _e471 = kind;
    if (_e471 == 7f) {
        let _e473 = view_2;
        if (_e473 == 0i) {
            let _e475 = ray_1;
            param_170 = _e475;
            let _e476 = light_3;
            param_171 = _e476;
            let _e477 = sky_u0028_vf3_u003b_f1_u003b((&param_170), (&param_171));
            param_172 = _e477;
            let _e478 = ndc_8;
            param_173 = _e478;
            let _e479 = grade_u0028_vf3_u003b_vf2_u003b((&param_172), (&param_173));
            local_19 = vec4<f32>(_e479.x, _e479.y, _e479.z, 1f);
        } else {
            let _e484 = view_2;
            let _e486 = view_2;
            if ((_e484 == 5i) || (_e486 > 9i)) {
                let _e489 = view_2;
                param_174 = _e489;
                param_175 = vec3<f32>(0f, 0f, 0f);
                param_176 = vec3<f32>(0f, 0f, 0f);
                param_177 = 1f;
                param_178 = vec3<f32>(0f, 0f, 0f);
                param_179 = vec3<f32>(0f, 0f, 0f);
                param_180 = vec3<f32>(0f, 0f, 0f);
                param_181 = 1f;
                let _e490 = debugPixel_u0028_i1_u003b_vf3_u003b_vf3_u003b_f1_u003b_vf3_u003b_vf3_u003b_vf3_u003b_f1_u003b((&param_174), (&param_175), (&param_176), (&param_177), (&param_178), (&param_179), (&param_180), (&param_181));
                local_20 = _e490;
            } else {
                local_20 = vec4<f32>(0f, 0f, 0f, 1f);
            }
            let _e491 = local_20;
            local_19 = _e491;
        }
        let _e492 = local_19;
        pixel = _e492;
        return;
    }
    let _e493 = albedo_1;
    let _e494 = coord_1;
    let _e495 = textureSample(atlasTexture, atlasSampler, _e494);
    base_6 = (_e493 * _e495);
    let _e497 = surfaceNormal_1;
    n_13 = normalize(_e497);
    let _e499 = sun_1;
    let _e501 = ray_1;
    h_4 = normalize((_e499.xyz - _e501));
    let _e504 = base_6;
    rgb = _e504.xyz;
    let _e506 = world_1;
    let _e507 = dpdx(_e506);
    let _e508 = world_1;
    let _e509 = dpdy(_e508);
    let _e510 = n_13;
    param_182 = _e510;
    param_183 = _e507;
    param_184 = _e509;
    let _e511 = sunVisibility_u0028_vf3_u003b_vf3_u003b_vf3_u003b((&param_182), (&param_183), (&param_184));
    shadow_2 = _e511;
    let _e512 = n_13;
    let _e513 = sun_1;
    daylight = max(0f, dot(_e512, _e513.xyz));
    let _e517 = view_2;
    if (_e517 != 0i) {
        let _e520 = n_13[1u];
        skyTerm = mix(vec3<f32>(0.35f, 0.3f, 0.34f), vec3<f32>(0.67f, 0.774f, 0.924f), vec3((0.5f + (0.5f * _e520))));
        let _e525 = rgb;
        param_185 = _e525;
        let _e526 = srgbToLinear_u0028_vf3_u003b((&param_185));
        let _e527 = rgb;
        let _e529 = daylight;
        let _e531 = shadow_2;
        param_186 = clamp((((_e527 * vec3<f32>(1.04f, 0.66f, 0.314f)) * _e529) * _e531), vec3(0f), vec3(1f));
        let _e536 = srgbToLinear_u0028_vf3_u003b((&param_186));
        let _e537 = rgb;
        let _e538 = skyTerm;
        param_187 = clamp((_e537 * _e538), vec3(0f), vec3(1f));
        let _e543 = srgbToLinear_u0028_vf3_u003b((&param_187));
        let _e544 = view_2;
        param_188 = _e544;
        param_189 = _e526;
        let _e545 = n_13;
        param_190 = _e545;
        param_191 = 1f;
        param_192 = _e536;
        param_193 = _e543;
        param_194 = vec3<f32>(0f, 0f, 0f);
        let _e546 = shadow_2;
        param_195 = _e546;
        let _e547 = debugPixel_u0028_i1_u003b_vf3_u003b_vf3_u003b_f1_u003b_vf3_u003b_vf3_u003b_vf3_u003b_f1_u003b((&param_188), (&param_189), (&param_190), (&param_191), (&param_192), (&param_193), (&param_194), (&param_195));
        pixel = _e547;
        return;
    }
    let _e549 = camera_1[3u];
    time_3 = _e549;
    let _e550 = world_1;
    let _e553 = world_1[1u];
    plane_1 = (_e550.xz + (vec2<f32>(0.371f, 1.033f) * _e553));
    let _e556 = plane_1;
    param_196 = floor((_e556 * 24f));
    let _e559 = hash21_u0028_vf2_u003b((&param_196));
    detail = (_e559 - 0.5f);
    let _e561 = plane_1;
    param_197 = (_e561 * 2.4f);
    let _e563 = noise2_u0028_vf2_u003b((&param_197));
    mottling = (_e563 - 0.5f);
    let _e565 = detail;
    let _e568 = mottling;
    local_21 = ((1f + (0.094f * _e565)) + (0.115f * _e568));
    let _e571 = world_1;
    let _e572 = pointSource_1;
    flashDist = length((_e571 - _e572.xyz));
    let _e577 = pointSource_1[3u];
    let _e578 = flashDist;
    let _e579 = flashDist;
    heat = (_e577 / (1f + ((_e578 * _e579) * 0.11f)));
    let _e584 = kind;
    if (_e584 == 2f) {
        let _e586 = world_1;
        p_13 = _e586.xz;
        let _e588 = p_13;
        let _e590 = time_3;
        let _e592 = time_3;
        param_198 = ((_e588 * vec2<f32>(1.9f, 9f)) + vec2<f32>((_e590 * 0.55f), (_e592 * 0.87f)));
        let _e596 = noise2_u0028_vf2_u003b((&param_198));
        wave_1 = _e596;
        let _e598 = p_13[1u];
        let _e601 = p_13[0u];
        let _e604 = time_3;
        swell = sin((((_e598 * 5f) + (_e601 * 2.1f)) + (_e604 * 2.4f)));
        let _e608 = swell;
        let _e610 = wave_1;
        let _e614 = wave_1;
        let _e617 = swell;
        wn = normalize(vec3<f32>(((0.07f * _e608) + (0.14f * (_e610 - 0.5f))), 1f, ((0.21f * (_e614 - 0.5f)) + (0.038f * _e617))));
        let _e622 = ray_1;
        let _e623 = wn;
        r_4 = reflect(_e622, _e623);
        let _e625 = wn;
        let _e626 = ray_1;
        fresnel = (0.14f + (0.78f * pow((1f - clamp(dot(_e625, -(_e626)), 0f, 1f)), 3f)));
        let _e634 = r_4;
        let _e635 = sun_1;
        glint = pow(max(dot(_e634, _e635.xyz), 0f), 138f);
        let _e640 = rgb;
        let _e641 = wave_1;
        let _e645 = fog_1;
        let _e648 = r_4[1u];
        let _e653 = fresnel;
        c_10 = mix((_e640 * (0.63f + (_e641 * 0.17f))), mix(_e645.xyz, vec3<f32>(0.25f, 0.49f, 0.61f), vec3(clamp((_e648 * 1.9f), 0f, 1f))), vec3(_e653));
        let _e656 = c_10;
        let _e657 = shadow_2;
        let _e661 = glint;
        let _e663 = light_3;
        let _e668 = shadow_2;
        c_10 = ((_e656 * (0.55f + (0.45f * _e657))) + ((vec3<f32>(1f, 0.725f, 0.386f) * ((_e661 * 2.1f) + (0.22f * pow(_e663, 9f)))) * _e668));
    } else {
        let _e671 = kind;
        if (_e671 == 3f) {
            let _e673 = rgb;
            c_10 = ((_e673 * 1.63f) + vec3<f32>(0.07f, 0.044f, 0.008f));
        } else {
            let _e676 = kind;
            if (_e676 == 5f) {
                let _e678 = rgb;
                let _e679 = shadow_2;
                let _e683 = heat;
                c_10 = ((_e678 * (0.76f + (0.24f * _e679))) + ((vec3<f32>(1f, 0.725f, 0.386f) * _e683) * 0.93f));
            } else {
                let _e687 = kind;
                if (_e687 == 6f) {
                    let _e689 = plane_1;
                    param_199 = (_e689 * vec2<f32>(3f, 29f));
                    let _e691 = noise2_u0028_vf2_u003b((&param_199));
                    let _e694 = local_21;
                    local_21 = (_e694 + (0.13f * (_e691 - 0.5f)));
                }
                let _e697 = n_13[1u];
                ambient_2 = mix(vec3<f32>(0.35f, 0.3f, 0.34f), vec3<f32>(0.67f, 0.774f, 0.924f), vec3((0.5f + (0.5f * _e697))));
                let _e703 = world_1[1u];
                let _e707 = ambient_2;
                ambient_2 = (_e707 * (0.84f + (0.16f * smoothstep(0f, 1.3f, _e703))));
                let _e709 = daylight;
                direct_2 = (vec3<f32>(1.04f, 0.66f, 0.314f) * _e709);
                let _e711 = kind;
                if (_e711 == 1f) {
                    let _e713 = light_3;
                    let _e716 = direct_2;
                    direct_2 = (_e716 + (vec3<f32>(0.35f, 0.25375f, 0.1351f) * pow(_e713, 3.5f)));
                    let _e718 = ambient_2;
                    ambient_2 = (_e718 * vec3<f32>(0.94f, 1.04f, 0.9f));
                }
                let _e720 = ray_1;
                let _e722 = n_13;
                let _e726 = dist_1;
                let _e730 = ambient_2;
                ambient_2 = (_e730 + ((vec3<f32>(0.122f, 0.114f, 0.106f) * max(dot(-(_e720), _e722), 0f)) * (1f - smoothstep(1f, 8f, _e726))));
                let _e732 = rgb;
                let _e733 = ambient_2;
                let _e734 = shadow_2;
                let _e735 = direct_2;
                let _e739 = local_21;
                c_10 = ((_e732 * (_e733 + (_e735 * _e734))) * _e739);
                let _e741 = kind;
                let _e742 = (_e741 == 4f);
                phi_5255_ = _e742;
                if _e742 {
                    let _e744 = n_13[1u];
                    phi_5255_ = (_e744 > 0.8f);
                }
                let _e747 = phi_5255_;
                if _e747 {
                    let _e748 = world_1;
                    param_200 = (_e748.xz * 0.54f);
                    let _e751 = noise2_u0028_vf2_u003b((&param_200));
                    let _e752 = mottling;
                    wet_1 = smoothstep(0.31f, 0.64f, (_e751 + (_e752 * 0.16f)));
                    let _e756 = n_13;
                    let _e757 = ray_1;
                    sheen = pow((1f - min(1f, abs(dot(_e756, _e757)))), 3f);
                    let _e763 = wet_1;
                    let _e766 = c_10;
                    c_10 = (_e766 * (1f - (0.23f * _e763)));
                    let _e768 = wet_1;
                    let _e770 = sheen;
                    let _e772 = detail;
                    let _e776 = c_10;
                    c_10 = (_e776 + (((vec3<f32>(0.23f, 0.273f, 0.292f) * _e768) * _e770) * (0.75f + (_e772 * 0.32f))));
                    let _e778 = shadow_2;
                    let _e780 = n_13;
                    let _e781 = h_4;
                    let _e783 = mottling;
                    let _e789 = wet_1;
                    let _e793 = c_10;
                    c_10 = (_e793 + (((vec3<f32>(1f, 0.725f, 0.386f) * _e778) * pow(max((dot(_e780, _e781) + (0.022f * _e783)), 0f), 74f)) * (0.1f + (0.64f * _e789))));
                }
                let _e795 = heat;
                let _e796 = rgb;
                let _e800 = c_10;
                c_10 = (_e800 + (((_e796 + vec3<f32>(0.22f, 0.22f, 0.22f)) * _e795) * vec3<f32>(1.45f, 0.57f, 0.12f)));
                let _e802 = shadow_2;
                let _e804 = ray_1;
                let _e805 = n_13;
                let _e812 = light_3;
                let _e814 = c_10;
                c_10 = (_e814 + (((vec3<f32>(0.26f, 0.146f, 0.07f) * _e802) * pow(max((1f - abs(dot(_e804, _e805))), 0f), 3f)) * _e812));
            }
        }
    }
    let _e817 = fog_1[3u];
    let _e819 = dist_1;
    let _e824 = world_1[1u];
    air_1 = (1f - exp(((-(_e817) * max(0f, (_e819 - 3f))) * (0.86f + (0.14f * clamp((1f - (_e824 * 0.05f)), 0f, 1f))))));
    let _e833 = light_3;
    param_201 = _e833;
    let _e834 = hazeColor_u0028_f1_u003b((&param_201));
    airColor_1 = _e834;
    let _e835 = c_10;
    let _e836 = airColor_1;
    let _e837 = air_1;
    c_10 = mix(_e835, _e836, vec3(_e837));
    let _e840 = light_3;
    let _e843 = light_3;
    let _e848 = air_1;
    let _e851 = c_10;
    c_10 = (_e851 + ((vec3<f32>(1f, 0.725f, 0.386f) * ((0.42f * pow(_e840, 38f)) + (0.29f * pow(_e843, 7f)))) * (_e848 + 0.055f)));
    let _e853 = c_10;
    param_202 = _e853;
    let _e854 = ndc_8;
    param_203 = _e854;
    let _e855 = grade_u0028_vf3_u003b_vf2_u003b((&param_202), (&param_203));
    let _e857 = base_6[3u];
    let _e858 = softEdge_u0028_();
    pixel = vec4<f32>(_e855.x, _e855.y, _e855.z, (_e857 * _e858));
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
