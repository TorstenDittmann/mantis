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

    let _e357 = sun_1;
    let _e359 = sun_1;
    if (dot(_e357.xyz, _e359.xyz) > 0.00000000000000000001f) {
        let _e363 = (*light);
        local = (0.74f * (1f - pow(_e363, 4f)));
    } else {
        local = 0f;
    }
    let _e367 = local;
    away = _e367;
    let _e368 = fog_1;
    let _e370 = away;
    return mix(_e368.xyz, vec3<f32>(0.53f, 0.645f, 0.728f), vec3(_e370));
}

fn hash21_u0028_vf2_u003b(p: ptr<function, vec2<f32>>) -> f32 {
    var a: vec3<f32>;

    let _e356 = (*p);
    a = fract((_e356.xyx * vec3<f32>(0.1031f, 0.103f, 0.0973f)));
    let _e360 = a;
    let _e361 = a;
    let _e366 = a;
    a = (_e366 + vec3(dot(_e360, (_e361.yzx + vec3(33.33f)))));
    let _e370 = a[0u];
    let _e372 = a[1u];
    let _e375 = a[2u];
    return fract(((_e370 + _e372) * _e375));
}

fn noise2_u0028_vf2_u003b(p_1: ptr<function, vec2<f32>>) -> f32 {
    var q: vec2<f32>;
    var f: vec2<f32>;
    var param: vec2<f32>;
    var param_1: vec2<f32>;
    var param_2: vec2<f32>;
    var param_3: vec2<f32>;

    let _e361 = (*p_1);
    q = floor(_e361);
    let _e363 = (*p_1);
    f = fract(_e363);
    let _e365 = f;
    let _e366 = f;
    let _e368 = f;
    f = ((_e365 * _e366) * (vec2(3f) - (_e368 * 2f)));
    let _e373 = q;
    param = _e373;
    let _e374 = hash21_u0028_vf2_u003b((&param));
    let _e375 = q;
    param_1 = (_e375 + vec2<f32>(1f, 0f));
    let _e377 = hash21_u0028_vf2_u003b((&param_1));
    let _e379 = f[0u];
    let _e381 = q;
    param_2 = (_e381 + vec2<f32>(0f, 1f));
    let _e383 = hash21_u0028_vf2_u003b((&param_2));
    let _e384 = q;
    param_3 = (_e384 + vec2<f32>(1f, 1f));
    let _e386 = hash21_u0028_vf2_u003b((&param_3));
    let _e388 = f[0u];
    let _e391 = f[1u];
    return mix(mix(_e374, _e377, _e379), mix(_e383, _e386, _e388), _e391);
}

fn srgbToLinear_u0028_vf3_u003b(c: ptr<function, vec3<f32>>) -> vec3<f32> {
    let _e355 = (*c);
    let _e361 = (*c);
    let _e364 = (*c);
    return select(pow(((_e355 + vec3(0.055f)) / vec3(1.055f)), vec3<f32>(2.4f, 2.4f, 2.4f)), (_e361 / vec3(12.92f)), (_e364 <= vec3<f32>(0.04045f, 0.04045f, 0.04045f)));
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
    var phi_874_: bool;
    var phi_939_: bool;
    var phi_946_: bool;

    let _e369 = unnamed.cascadeSettings[2u];
    reach = _e369;
    let _e370 = reach;
    let _e371 = (_e370 <= 0f);
    phi_874_ = _e371;
    if !(_e371) {
        let _e373 = (*n);
        let _e374 = (*l);
        phi_874_ = (dot(_e373, _e374) <= 0f);
    }
    let _e378 = phi_874_;
    if _e378 {
        return 1f;
    }
    let _e379 = (*p_2);
    let _e380 = (*n);
    let _e381 = reach;
    start = (_e379 + (_e380 * (0.02f * _e381)));
    k = 1i;
    loop {
        let _e385 = k;
        if (_e385 <= 8i) {
            let _e387 = start;
            let _e388 = (*l);
            let _e389 = reach;
            let _e390 = k;
            q_1 = (_e387 + (_e388 * ((_e389 * f32(_e390)) / 8f)));
            let _e397 = unnamed.cameraViewProjection;
            let _e398 = q_1;
            clip = (_e397 * vec4<f32>(_e398.x, _e398.y, _e398.z, 1f));
            let _e405 = clip[3u];
            if (_e405 <= 0f) {
                break;
            }
            let _e407 = clip;
            let _e410 = clip[3u];
            ndc = (_e407.xyz / vec3(_e410));
            let _e413 = ndc;
            let _e417 = any((abs(_e413.xy) > vec2<f32>(1f, 1f)));
            phi_939_ = _e417;
            if !(_e417) {
                let _e420 = ndc[2u];
                phi_939_ = (_e420 < 0f);
            }
            let _e423 = phi_939_;
            phi_946_ = _e423;
            if !(_e423) {
                let _e426 = ndc[2u];
                phi_946_ = (_e426 > 1f);
            }
            let _e429 = phi_946_;
            if _e429 {
                break;
            }
            let _e430 = ndc;
            uv = ((_e430.xy * 0.5f) + vec2(0.5f));
            let _e436 = uv[1u];
            uv[1u] = (1f - _e436);
            let _e439 = uv;
            let _e440 = textureSampleLevel(sceneDepthTexture, sceneDepthSampler, _e439, 0f);
            d = _e440.x;
            let _e442 = d;
            let _e444 = ndc[2u];
            if (_e442 >= _e444) {
                continue;
            }
            let _e447 = unnamed.cameraInverse;
            let _e448 = ndc;
            let _e449 = _e448.xy;
            let _e450 = d;
            hit = (_e447 * vec4<f32>(_e449.x, _e449.y, _e450, 1f));
            let _e456 = hit[3u];
            let _e457 = hit;
            let _e460 = (_e457.xyz / vec3(_e456));
            hit[0u] = _e460.x;
            hit[1u] = _e460.y;
            hit[2u] = _e460.z;
            let _e467 = camera_1;
            let _e469 = q_1;
            let _e471 = camera_1;
            let _e473 = hit;
            gap = (distance(_e467.xyz, _e469) - distance(_e471.xyz, _e473.xyz));
            let _e477 = gap;
            let _e478 = reach;
            let _e481 = gap;
            let _e482 = reach;
            if ((_e477 > (0.01f * _e478)) && (_e481 < _e482)) {
                let _e485 = k;
                return (f32((_e485 - 1i)) / 8f);
            }
            continue;
        } else {
            break;
        }
        continuing {
            let _e489 = k;
            k = (_e489 + 1i);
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

    let _e383 = (*i);
    let _e386 = unnamed.cascadeTexels[_e383];
    texel = _e386;
    let _e389 = unnamed.cascadeView[3u];
    count = _e389;
    let _e390 = textureDimensions(shadowMapTexture, 0i);
    size = f32(vec2<i32>(_e390).y);
    let _e396 = unnamed.cascadeSettings[1u];
    let _e397 = texel;
    let _e398 = size;
    let _e401 = size;
    radius = max((_e396 / (_e397 * _e398)), (1.5f / _e401));
    let _e404 = (*i);
    let _e407 = unnamed.cascadeMatrices[_e404];
    m = _e407;
    let _e408 = m;
    let _e409 = (*p_3);
    let _e410 = (*n_1);
    let _e411 = texel;
    let _e414 = (_e409 + (_e410 * (1.4f * _e411)));
    c_1 = (_e408 * vec4<f32>(_e414.x, _e414.y, _e414.z, 1f));
    let _e420 = m;
    let _e421 = (*dpdx_);
    ex = (_e420 * vec4<f32>(_e421.x, _e421.y, _e421.z, 0f)).xyz;
    let _e428 = m;
    let _e429 = (*dpdy_);
    ey = (_e428 * vec4<f32>(_e429.x, _e429.y, _e429.z, 0f)).xyz;
    let _e436 = ex;
    ux = (_e436.xy * 0.5f);
    let _e439 = ey;
    uy = (_e439.xy * 0.5f);
    let _e442 = c_1;
    uv_1 = ((_e442.xy * 0.5f) + vec2(0.5f));
    let _e448 = uv_1[1u];
    uv_1[1u] = (1f - _e448);
    let _e452 = ux[1u];
    ux[1u] = -(_e452);
    let _e456 = uy[1u];
    uy[1u] = -(_e456);
    let _e460 = ux[0u];
    let _e462 = uy[1u];
    let _e465 = ux[1u];
    let _e467 = uy[0u];
    det = ((_e460 * _e462) - (_e465 * _e467));
    let _e470 = det;
    if (abs(_e470) > 0.00000000000001f) {
        let _e474 = ex[2u];
        let _e476 = uy[1u];
        let _e479 = ey[2u];
        let _e481 = ux[1u];
        let _e485 = ey[2u];
        let _e487 = ux[0u];
        let _e490 = ex[2u];
        let _e492 = uy[0u];
        let _e496 = det;
        local_1 = (vec2<f32>(((_e474 * _e476) - (_e479 * _e481)), ((_e485 * _e487) - (_e490 * _e492))) / vec2(_e496));
    } else {
        local_1 = vec2<f32>(0f, 0f);
    }
    let _e499 = local_1;
    slope = _e499;
    let _e500 = radius;
    let _e502 = texel;
    let _e504 = size;
    let _e506 = (*i);
    let _e509 = unnamed.cascadeDepths[_e506];
    limit = ((((4f * _e500) * _e502) * _e504) / _e509);
    let _e512 = c_1[2u];
    let _e513 = texel;
    let _e515 = (*i);
    let _e518 = unnamed.cascadeDepths[_e515];
    let _e521 = slope;
    let _e523 = size;
    let _e525 = limit;
    z = ((_e512 - ((0.6f * _e513) / _e518)) - min((length(_e521) / _e523), _e525));
    let _e528 = size;
    lo = vec2((0.5f / _e528));
    let _e531 = lo;
    hi = (vec2<f32>(1f, 1f) - _e531);
    v = 0f;
    k_1 = 0i;
    loop {
        let _e533 = k_1;
        if (_e533 < 12i) {
            let _e535 = k_1;
            indexable = array<vec2<f32>, 12>(vec2<f32>(-0.326f, -0.406f), vec2<f32>(-0.84f, -0.074f), vec2<f32>(-0.696f, 0.457f), vec2<f32>(-0.203f, 0.621f), vec2<f32>(0.962f, -0.195f), vec2<f32>(0.473f, -0.48f), vec2<f32>(0.519f, 0.767f), vec2<f32>(0.185f, -0.893f), vec2<f32>(0.507f, 0.064f), vec2<f32>(0.896f, 0.412f), vec2<f32>(-0.322f, -0.933f), vec2<f32>(-0.792f, -0.598f));
            let _e537 = indexable[_e535];
            let _e538 = radius;
            offset = (_e537 * _e538);
            let _e540 = uv_1;
            let _e541 = offset;
            let _e543 = lo;
            let _e544 = hi;
            q_2 = clamp((_e540 + _e541), _e543, _e544);
            let _e546 = z;
            let _e547 = slope;
            let _e548 = offset;
            let _e550 = limit;
            let _e552 = limit;
            plane = (_e546 + clamp(dot(_e547, _e548), -(_e550), _e552));
            let _e555 = plane;
            let _e556 = (*i);
            let _e559 = q_2[0u];
            let _e561 = count;
            let _e564 = q_2[1u];
            let _e566 = textureSampleLevel(shadowMapTexture, shadowMapSampler, vec2<f32>(((f32(_e556) + _e559) / _e561), _e564), 0f);
            let _e569 = v;
            v = (_e569 + step(_e555, _e566.x));
            continue;
        } else {
            break;
        }
        continuing {
            let _e571 = k_1;
            k_1 = (_e571 + 1i);
        }
    }
    let _e573 = v;
    return (_e573 / 12f);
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

    let _e378 = (*p_4);
    let _e379 = camera_1;
    let _e383 = unnamed.cascadeView;
    depth = dot((_e378 - _e379.xyz), _e383.xyz);
    let _e388 = unnamed.cascadeView[3u];
    count_1 = i32(_e388);
    let _e392 = unnamed.cascadeSettings[3u];
    previous = _e392;
    i_1 = 0i;
    loop {
        let _e393 = i_1;
        if (_e393 < 4i) {
            let _e395 = i_1;
            let _e396 = count_1;
            if (_e395 >= _e396) {
                break;
            }
            let _e398 = i_1;
            let _e401 = unnamed.cascadeSplits[_e398];
            split = _e401;
            let _e402 = depth;
            let _e403 = split;
            if (_e402 <= _e403) {
                let _e405 = i_1;
                param_4 = _e405;
                let _e406 = (*p_4);
                param_5 = _e406;
                let _e407 = (*n_2);
                param_6 = _e407;
                let _e408 = (*dpdx_1);
                param_7 = _e408;
                let _e409 = (*dpdy_1);
                param_8 = _e409;
                let _e410 = cascadeVisibility_u0028_i1_u003b_vf3_u003b_vf3_u003b_vf3_u003b_vf3_u003b((&param_4), (&param_5), (&param_6), (&param_7), (&param_8));
                v_1 = _e410;
                let _e411 = split;
                let _e412 = previous;
                let _e416 = unnamed.cascadeSettings[0u];
                band = ((_e411 - _e412) * _e416);
                let _e418 = band;
                if (_e418 > 0f) {
                    let _e420 = split;
                    let _e421 = band;
                    let _e423 = split;
                    let _e424 = depth;
                    local_2 = smoothstep((_e420 - _e421), _e423, _e424);
                } else {
                    local_2 = 0f;
                }
                let _e426 = local_2;
                f_1 = _e426;
                let _e427 = f_1;
                if (_e427 > 0f) {
                    let _e429 = v_1;
                    let _e430 = i_1;
                    let _e432 = count_1;
                    if ((_e430 + 1i) < _e432) {
                        let _e434 = i_1;
                        param_9 = (_e434 + 1i);
                        let _e436 = (*p_4);
                        param_10 = _e436;
                        let _e437 = (*n_2);
                        param_11 = _e437;
                        let _e438 = (*dpdx_1);
                        param_12 = _e438;
                        let _e439 = (*dpdy_1);
                        param_13 = _e439;
                        let _e440 = cascadeVisibility_u0028_i1_u003b_vf3_u003b_vf3_u003b_vf3_u003b_vf3_u003b((&param_9), (&param_10), (&param_11), (&param_12), (&param_13));
                        local_3 = _e440;
                    } else {
                        local_3 = 1f;
                    }
                    let _e441 = local_3;
                    let _e442 = f_1;
                    v_1 = mix(_e429, _e441, _e442);
                }
                let _e444 = v_1;
                return _e444;
            }
            let _e445 = split;
            previous = _e445;
            continue;
        } else {
            break;
        }
        continuing {
            let _e446 = i_1;
            i_1 = (_e446 + 1i);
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

    let _e362 = (*p_5);
    let _e364 = (*p_5);
    edge = min(_e362.xy, (vec2(1f) - _e364.xy));
    let _e370 = edge[0u];
    let _e372 = edge[1u];
    fade = smoothstep(0f, 0.065f, min(_e370, _e372));
    let _e375 = fade;
    let _e376 = (_e375 == 0f);
    phi_339_ = _e376;
    if !(_e376) {
        let _e379 = (*p_5)[2u];
        phi_339_ = (_e379 < 0f);
    }
    let _e382 = phi_339_;
    phi_346_ = _e382;
    if !(_e382) {
        let _e385 = (*p_5)[2u];
        phi_346_ = (_e385 > 1f);
    }
    let _e388 = phi_346_;
    if _e388 {
        return 1f;
    }
    let _e389 = textureDimensions(shadowMapTexture, 0i);
    d_1 = (vec2(0.78f) / vec2<f32>(vec2<i32>(_e389)));
    let _e395 = (*p_5)[2u];
    z_1 = (_e395 - 0.00024f);
    let _e397 = z_1;
    let _e398 = (*p_5);
    let _e400 = textureSample(shadowMapTexture, shadowMapSampler, _e398.xy);
    v_2 = step(_e397, _e400.x);
    let _e403 = d_1;
    a_1 = (_e403 * vec2<f32>(0.53f, 1.23f));
    let _e405 = d_1;
    b = (_e405 * vec2<f32>(1.23f, -0.53f));
    let _e407 = z_1;
    let _e408 = (*p_5);
    let _e410 = a_1;
    let _e412 = textureSample(shadowMapTexture, shadowMapSampler, (_e408.xy + _e410));
    let _e415 = z_1;
    let _e416 = (*p_5);
    let _e418 = a_1;
    let _e420 = textureSample(shadowMapTexture, shadowMapSampler, (_e416.xy - _e418));
    let _e424 = v_2;
    v_2 = (_e424 + (step(_e407, _e412.x) + step(_e415, _e420.x)));
    let _e426 = z_1;
    let _e427 = (*p_5);
    let _e429 = b;
    let _e431 = textureSample(shadowMapTexture, shadowMapSampler, (_e427.xy + _e429));
    let _e434 = z_1;
    let _e435 = (*p_5);
    let _e437 = b;
    let _e439 = textureSample(shadowMapTexture, shadowMapSampler, (_e435.xy - _e437));
    let _e443 = v_2;
    v_2 = (_e443 + (step(_e426, _e431.x) + step(_e434, _e439.x)));
    let _e445 = v_2;
    let _e447 = fade;
    return mix(1f, (_e445 * 0.2f), _e447);
}

fn cloudCover_u0028_vf2_u003b_f1_u003b_vf4_u003b_vf4_u003b(xz: ptr<function, vec2<f32>>, time: ptr<function, f32>, layer: ptr<function, vec4<f32>>, motion: ptr<function, vec4<f32>>) -> f32 {
    var p_6: vec2<f32>;
    var n_3: f32;
    var param_14: vec2<f32>;
    var param_15: vec2<f32>;
    var param_16: vec2<f32>;

    let _e363 = (*xz);
    let _e364 = (*motion);
    let _e366 = (*time);
    let _e370 = (*motion)[2u];
    p_6 = ((_e363 - (_e364.xy * _e366)) / vec2(_e370));
    let _e373 = p_6;
    param_14 = _e373;
    let _e374 = noise2_u0028_vf2_u003b((&param_14));
    let _e376 = p_6;
    param_15 = ((_e376 * 2.03f) + vec2(7.1f));
    let _e380 = noise2_u0028_vf2_u003b((&param_15));
    let _e383 = p_6;
    param_16 = ((_e383 * 4.11f) + vec2(2.3f));
    let _e387 = noise2_u0028_vf2_u003b((&param_16));
    n_3 = (((0.5f * _e374) + (0.3f * _e380)) + (0.2f * _e387));
    let _e391 = (*layer)[2u];
    let _e395 = (*layer)[2u];
    let _e398 = n_3;
    return smoothstep(((1f - _e391) - 0.12f), ((1f - _e395) + 0.12f), _e398);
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

    let _e366 = (*layer_1)[1u];
    let _e367 = (_e366 <= 0f);
    phi_1175_ = _e367;
    if !(_e367) {
        let _e370 = (*motion_1)[3u];
        phi_1175_ = (_e370 <= 0f);
    }
    let _e373 = phi_1175_;
    phi_1182_ = _e373;
    if !(_e373) {
        let _e376 = (*l_1)[1u];
        phi_1182_ = (_e376 <= 0.01f);
    }
    let _e379 = phi_1182_;
    if _e379 {
        return 1f;
    }
    let _e381 = (*layer_1)[0u];
    let _e383 = (*layer_1)[1u];
    let _e387 = (*p_7)[1u];
    let _e390 = (*l_1)[1u];
    t = (((_e381 + (0.5f * _e383)) - _e387) / _e390);
    let _e392 = t;
    if (_e392 <= 0f) {
        return 1f;
    }
    let _e394 = (*p_7);
    let _e396 = (*l_1);
    let _e398 = t;
    param_17 = (_e394.xz + (_e396.xz * _e398));
    let _e401 = (*time_1);
    param_18 = _e401;
    let _e402 = (*layer_1);
    param_19 = _e402;
    let _e403 = (*motion_1);
    param_20 = _e403;
    let _e404 = cloudCover_u0028_vf2_u003b_f1_u003b_vf4_u003b_vf4_u003b((&param_17), (&param_18), (&param_19), (&param_20));
    let _e406 = (*layer_1)[3u];
    let _e409 = (*layer_1)[1u];
    let _e413 = (*l_1)[1u];
    depth_1 = ((((_e404 * _e406) * _e409) * 0.6f) / _e413);
    let _e415 = depth_1;
    let _e419 = (*motion_1)[3u];
    return mix(1f, exp(-(_e415)), _e419);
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

    let _e374 = sun_1;
    let _e377 = world_1;
    param_21 = _e377;
    param_22 = normalize(_e374.xyz);
    let _e379 = camera_1[3u];
    param_23 = _e379;
    let _e381 = unnamed.cloudLayer;
    param_24 = _e381;
    let _e383 = unnamed.cloudMotion;
    param_25 = _e383;
    let _e384 = cloudShadow_u0028_vf3_u003b_vf3_u003b_f1_u003b_vf4_u003b_vf4_u003b((&param_21), (&param_22), (&param_23), (&param_24), (&param_25));
    clouds = _e384;
    let _e387 = unnamed.cascadeView[3u];
    if (_e387 < 0.5f) {
        let _e389 = shadowCoord_1;
        param_26 = _e389;
        let _e390 = visibility_u0028_vf3_u003b((&param_26));
        let _e391 = clouds;
        return (_e390 * _e391);
    }
    let _e393 = sun_1;
    l_2 = normalize(_e393.xyz);
    let _e396 = (*n_4);
    let _e397 = l_2;
    if (dot(_e396, _e397) < 0f) {
        let _e400 = (*n_4);
        local_4 = -(_e400);
    } else {
        let _e402 = (*n_4);
        local_4 = _e402;
    }
    let _e403 = local_4;
    b_1 = _e403;
    let _e404 = world_1;
    param_27 = _e404;
    let _e405 = b_1;
    param_28 = _e405;
    let _e406 = (*dpdx_2);
    param_29 = _e406;
    let _e407 = (*dpdy_2);
    param_30 = _e407;
    let _e408 = cascadedVisibility_u0028_vf3_u003b_vf3_u003b_vf3_u003b_vf3_u003b((&param_27), (&param_28), (&param_29), (&param_30));
    let _e409 = world_1;
    param_31 = _e409;
    let _e410 = b_1;
    param_32 = _e410;
    let _e411 = l_2;
    param_33 = _e411;
    let _e412 = contactShadow_u0028_vf3_u003b_vf3_u003b_vf3_u003b((&param_31), (&param_32), (&param_33));
    let _e414 = clouds;
    return ((_e408 * _e412) * _e414);
}

fn debugDraw_u0028_() -> i32 {
    let _e355 = surfaceMode_1[2u];
    return i32(_e355);
}

fn linearToSrgb_u0028_vf3_u003b(c_2: ptr<function, vec3<f32>>) -> vec3<f32> {
    let _e355 = (*c_2);
    (*c_2) = clamp(_e355, vec3(0f), vec3(1f));
    let _e359 = (*c_2);
    let _e364 = (*c_2);
    let _e366 = (*c_2);
    return select(((pow(_e359, vec3<f32>(0.41666666f, 0.41666666f, 0.41666666f)) * 1.055f) - vec3(0.055f)), (_e364 * 12.92f), (_e366 <= vec3<f32>(0.0031308f, 0.0031308f, 0.0031308f)));
}

fn debugPixel_u0028_i1_u003b_vf3_u003b_vf3_u003b_f1_u003b_vf3_u003b_vf3_u003b_vf3_u003b_f1_u003b(view: ptr<function, i32>, base: ptr<function, vec3<f32>>, n_5: ptr<function, vec3<f32>>, roughness: ptr<function, f32>, direct: ptr<function, vec3<f32>>, indirect: ptr<function, vec3<f32>>, reflection: ptr<function, vec3<f32>>, shadow: ptr<function, f32>) -> vec4<f32> {
    var c_3: vec3<f32>;
    var param_34: vec3<f32>;
    var id: u32;
    var param_35: vec3<f32>;
    var param_36: vec3<f32>;
    var param_37: vec3<f32>;

    c_3 = vec3<f32>(0f, 0f, 0f);
    let _e368 = (*view);
    if (_e368 == 1i) {
        let _e370 = (*base);
        param_34 = _e370;
        let _e371 = linearToSrgb_u0028_vf3_u003b((&param_34));
        c_3 = _e371;
    } else {
        let _e372 = (*view);
        if (_e372 == 2i) {
            let _e374 = (*n_5);
            c_3 = clamp(((_e374 * 0.5f) + vec3(0.5f)), vec3(0f), vec3(1f));
        } else {
            let _e381 = (*view);
            if (_e381 == 3i) {
                let _e383 = (*roughness);
                c_3 = vec3(_e383);
            } else {
                let _e385 = (*view);
                if (_e385 == 4i) {
                    let _e387 = world_1;
                    let _e388 = camera_1;
                    c_3 = vec3(clamp((1f - (log2((1f + distance(_e387, _e388.xyz))) / 10.001409f)), 0f, 1f));
                } else {
                    let _e397 = (*view);
                    if (_e397 == 5i) {
                        let _e399 = debugDraw_u0028_();
                        id = ((bitcast<u32>((_e399 + 1i)) * 10368889u) & 16777215u);
                        let _e404 = id;
                        let _e408 = id;
                        let _e413 = id;
                        c_3 = (vec3<f32>(f32((_e404 >> u32(16i))), f32(((_e408 >> u32(8i)) & 255u)), f32((_e413 & 255u))) / vec3(255f));
                    } else {
                        let _e419 = (*view);
                        if (_e419 == 6i) {
                            let _e421 = (*direct);
                            param_35 = _e421;
                            let _e422 = linearToSrgb_u0028_vf3_u003b((&param_35));
                            c_3 = _e422;
                        } else {
                            let _e423 = (*view);
                            if (_e423 == 7i) {
                                let _e425 = (*indirect);
                                param_36 = _e425;
                                let _e426 = linearToSrgb_u0028_vf3_u003b((&param_36));
                                c_3 = _e426;
                            } else {
                                let _e427 = (*view);
                                if (_e427 == 8i) {
                                    let _e429 = (*reflection);
                                    param_37 = _e429;
                                    let _e430 = linearToSrgb_u0028_vf3_u003b((&param_37));
                                    c_3 = _e430;
                                } else {
                                    let _e431 = (*view);
                                    if (_e431 == 9i) {
                                        let _e433 = (*shadow);
                                        c_3 = vec3(_e433);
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
    let _e435 = c_3;
    return vec4<f32>(_e435.x, _e435.y, _e435.z, 1f);
}

fn grade_u0028_vf3_u003b_vf2_u003b(c_4: ptr<function, vec3<f32>>, ndc_1: ptr<function, vec2<f32>>) -> vec3<f32> {
    var toe: vec3<f32>;

    let _e358 = sun_1[3u];
    let _e359 = (*c_4);
    (*c_4) = (_e359 * _e358);
    let _e361 = (*c_4);
    toe = max(vec3<f32>(0f, 0f, 0f), (_e361 - vec3(0.68f)));
    let _e365 = (*c_4);
    let _e367 = toe;
    let _e369 = toe;
    (*c_4) = (min(_e365, vec3<f32>(0.68f, 0.68f, 0.68f)) + ((_e367 * 0.34f) / (_e369 + vec3(0.34f))));
    let _e374 = (*c_4);
    (*c_4) = (((_e374 - vec3(0.43f)) * 1.105f) + vec3(0.43f));
    let _e380 = (*c_4);
    let _e383 = (*c_4);
    (*c_4) = mix(vec3(dot(_e380, vec3<f32>(0.24f, 0.67f, 0.09f))), _e383, vec3(1.11f));
    let _e387 = (*c_4)[2u];
    let _e391 = (*c_4);
    (*c_4) = (_e391 + (vec3<f32>(0.012f, 0.021f, 0.046f) * (1f - smoothstep(0f, 0.52f, _e387))));
    let _e393 = (*c_4);
    let _e394 = (*ndc_1);
    let _e395 = (*ndc_1);
    return (_e393 * (1f - (0.105f * dot(_e394, _e395))));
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

    let _e367 = (*dir)[1u];
    up = max(_e367, 0f);
    let _e369 = fog_1;
    let _e371 = up;
    c_5 = mix(_e369.xyz, vec3<f32>(0.23f, 0.53f, 0.74f), vec3(smoothstep(0f, 0.54f, _e371)));
    let _e375 = c_5;
    let _e376 = up;
    c_5 = mix(_e375, vec3<f32>(0.105f, 0.275f, 0.52f), vec3(smoothstep(0.46f, 1f, _e376)));
    let _e380 = (*light_1);
    halo = pow(_e380, 9f);
    let _e382 = halo;
    let _e384 = c_5;
    c_5 = (_e384 + (vec3<f32>(0.39f, 0.205f, 0.035f) * _e382));
    let _e386 = (*dir);
    let _e388 = up;
    let _e393 = camera_1[3u];
    st = ((_e386.xz * (1.65f / (_e388 + 0.085f))) + vec2<f32>((_e393 * 0.009f), 0f));
    let _e397 = st;
    param_38 = _e397;
    let _e398 = noise2_u0028_vf2_u003b((&param_38));
    let _e400 = st;
    param_39 = (_e400 * 2.15f);
    let _e402 = noise2_u0028_vf2_u003b((&param_39));
    let _e405 = st;
    param_40 = (_e405 * 5.2f);
    let _e407 = noise2_u0028_vf2_u003b((&param_40));
    cloud = (((0.55f * _e398) + (0.29f * _e402)) + (0.16f * _e407));
    let _e410 = cloud;
    let _e412 = up;
    cover = (smoothstep(0.48f, 0.72f, _e410) * smoothstep(0.015f, 0.19f, _e412));
    let _e415 = cloud;
    cloudTint = mix(vec3<f32>(1f, 0.904f, 0.766f), vec3<f32>(0.606f, 0.655f, 0.733f), vec3(smoothstep(0.54f, 0.75f, _e415)));
    let _e419 = c_5;
    let _e420 = cloudTint;
    let _e421 = halo;
    let _e424 = cover;
    c_5 = mix(_e419, (_e420 + (vec3<f32>(0.28f, 0.152f, 0.025f) * _e421)), vec3((_e424 * 0.85f)));
    let _e428 = (*light_1);
    let _e431 = (*light_1);
    let _e436 = c_5;
    c_5 = (_e436 + (vec3<f32>(1f, 0.725f, 0.386f) * ((pow(_e428, 74f) * 0.55f) + (0.62f * pow(_e431, 580f)))));
    let _e438 = c_5;
    let _e439 = (*light_1);
    return (_e438 + (vec3<f32>(2f, 2f, 2f) * smoothstep(0.99965f, 0.99978f, _e439)));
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

    let _e363 = screenPosition_1[3u];
    reach_1 = _e363;
    let _e364 = reach_1;
    if (_e364 <= 0f) {
        return 1f;
    }
    let _e366 = screenPosition_1;
    let _e369 = screenPosition_1[2u];
    ndc_2 = (_e366.xy / vec2(_e369));
    let _e372 = ndc_2;
    uv_2 = ((_e372 * 0.5f) + vec2(0.5f));
    let _e377 = uv_2[1u];
    uv_2[1u] = (1f - _e377);
    let _e380 = uv_2;
    let _e381 = textureSampleLevel(sceneDepthTexture, sceneDepthSampler, _e380, 0f);
    d_2 = _e381.x;
    let _e383 = d_2;
    if (_e383 >= 1f) {
        return 1f;
    }
    let _e386 = unnamed.cameraInverse;
    let _e387 = ndc_2;
    let _e388 = d_2;
    hit_1 = (_e386 * vec4<f32>(_e387.x, _e387.y, _e388, 1f));
    let _e394 = hit_1[3u];
    let _e395 = hit_1;
    let _e398 = (_e395.xyz / vec3(_e394));
    hit_1[0u] = _e398.x;
    hit_1[1u] = _e398.y;
    hit_1[2u] = _e398.z;
    let _e405 = hit_1;
    let _e407 = world_1;
    behind = (_e405.xyz - _e407);
    let _e409 = behind;
    let _e410 = world_1;
    let _e411 = camera_1;
    if (dot(_e409, (_e410 - _e411.xyz)) > 0f) {
        let _e416 = behind;
        local_5 = length(_e416);
    } else {
        local_5 = 0f;
    }
    let _e418 = local_5;
    gap_1 = _e418;
    let _e419 = reach_1;
    let _e420 = gap_1;
    return smoothstep(0f, _e419, _e420);
}

fn debugView_u0028_() -> i32 {
    let _e355 = surfaceMode_1[3u];
    return i32(_e355);
}

fn applyHaze_u0028_vf3_u003b(c_6: ptr<function, vec3<f32>>) -> vec3<f32> {
    var path: vec3<f32>;
    var dist: f32;
    var light_2: f32;
    var air: f32;
    var airColor: vec3<f32>;
    var param_41: f32;
    var param_42: vec3<f32>;

    let _e363 = fog_1[3u];
    if (_e363 <= 0f) {
        let _e365 = (*c_6);
        return _e365;
    }
    let _e366 = world_1;
    let _e367 = camera_1;
    path = (_e366 - _e367.xyz);
    let _e370 = path;
    dist = length(_e370);
    let _e372 = path;
    let _e373 = dist;
    let _e377 = sun_1;
    light_2 = max(0f, dot((_e372 / vec3(max(_e373, 0.001f))), _e377.xyz));
    let _e382 = fog_1[3u];
    let _e384 = dist;
    let _e389 = world_1[1u];
    air = (1f - exp(((-(_e382) * max(0f, (_e384 - 3f))) * (0.86f + (0.14f * clamp((1f - (_e389 * 0.05f)), 0f, 1f))))));
    let _e398 = light_2;
    param_41 = _e398;
    let _e399 = hazeColor_u0028_f1_u003b((&param_41));
    airColor = _e399;
    let _e400 = light_2;
    let _e403 = light_2;
    let _e408 = airColor;
    airColor = (_e408 + (vec3<f32>(1f, 0.725f, 0.386f) * ((0.42f * pow(_e400, 38f)) + (0.29f * pow(_e403, 7f)))));
    let _e410 = (*c_6);
    let _e411 = airColor;
    param_42 = _e411;
    let _e412 = srgbToLinear_u0028_vf3_u003b((&param_42));
    let _e413 = air;
    return mix(_e410, _e412, vec3(_e413));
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

    let _e368 = unnamed.weatherData[1i][3u];
    count_2 = i32(_e368);
    let _e372 = unnamed.weatherData[2i];
    let _e377 = unnamed.weatherData[3i][3u];
    slant = (_e372.xy / vec2(max(_e377, 0.001f)));
    cover_1 = 0f;
    i_2 = 0i;
    loop {
        let _e381 = i_2;
        if (_e381 < 8i) {
            let _e383 = i_2;
            let _e384 = count_2;
            if (_e383 >= _e384) {
                break;
            }
            let _e386 = i_2;
            let _e391 = unnamed.weatherData[(4i + (2i * _e386))];
            lo_1 = _e391.xyz;
            let _e393 = i_2;
            let _e398 = unnamed.weatherData[(5i + (2i * _e393))];
            hi_1 = _e398.xyz;
            let _e401 = lo_1[1u];
            let _e403 = (*p_8)[1u];
            h = (_e401 - _e403);
            let _e405 = h;
            if (_e405 < 0f) {
                continue;
            }
            let _e407 = (*p_8);
            let _e409 = slant;
            let _e410 = h;
            q_3 = (_e407.xz - (_e409 * _e410));
            let _e414 = q_3[0u];
            let _e416 = lo_1[0u];
            let _e419 = hi_1[0u];
            let _e421 = q_3[0u];
            let _e425 = q_3[1u];
            let _e427 = lo_1[2u];
            let _e430 = hi_1[2u];
            let _e432 = q_3[1u];
            inside = min(min((_e414 - _e416), (_e419 - _e421)), min((_e425 - _e427), (_e430 - _e432)));
            let _e436 = h;
            edge_1 = (0.08f + (0.03f * _e436));
            let _e439 = cover_1;
            let _e440 = edge_1;
            let _e442 = edge_1;
            let _e443 = inside;
            cover_1 = max(_e439, smoothstep(-(_e440), _e442, _e443));
            continue;
        } else {
            break;
        }
        continuing {
            let _e446 = i_2;
            i_2 = (_e446 + 1i);
        }
    }
    let _e448 = cover_1;
    return _e448;
}

fn lightningLight_u0028_vf3_u003b_f1_u003b_f1_u003b_vf3_u003b(base_1: ptr<function, vec3<f32>>, metallic: ptr<function, f32>, ao: ptr<function, f32>, n_6: ptr<function, vec3<f32>>) -> vec3<f32> {
    var flash: f32;
    var open: f32;
    var param_43: vec3<f32>;

    let _e364 = unnamed.weatherData[1i][2u];
    flash = _e364;
    let _e365 = flash;
    if (_e365 <= 0f) {
        return vec3<f32>(0f, 0f, 0f);
    }
    let _e367 = world_1;
    param_43 = _e367;
    let _e368 = shelterCover_u0028_vf3_u003b((&param_43));
    open = (1f - (0.75f * _e368));
    let _e371 = flash;
    let _e372 = open;
    let _e376 = unnamed.weatherData[3i];
    let _e379 = (*base_1);
    let _e381 = (*metallic);
    let _e384 = (*ao);
    let _e387 = (*n_6)[1u];
    return (((((_e376.xyz * (_e371 * _e372)) * _e379) * (1f - _e381)) * _e384) * (0.35f + (0.65f * max(_e387, 0f))));
}

fn innerTile_u0028_vf2_u003b_f1_u003b(uv_3: ptr<function, vec2<f32>>, pitch: ptr<function, f32>) -> vec2<f32> {
    let _e356 = (*uv_3);
    let _e357 = (*pitch);
    let _e362 = (*pitch);
    return ((vec2(1f) + (_e356 * (_e357 - 2f))) / vec2(_e362));
}

fn pointFace_u0028_vf3_u003b(ray: ptr<function, vec3<f32>>) -> i32 {
    var a_2: vec3<f32>;
    var phi_2051_: bool;

    let _e356 = (*ray);
    a_2 = abs(_e356);
    let _e359 = a_2[0u];
    let _e361 = a_2[1u];
    let _e362 = (_e359 >= _e361);
    phi_2051_ = _e362;
    if _e362 {
        let _e364 = a_2[0u];
        let _e366 = a_2[2u];
        phi_2051_ = (_e364 >= _e366);
    }
    let _e369 = phi_2051_;
    if _e369 {
        let _e371 = (*ray)[0u];
        return select(1i, 0i, (_e371 >= 0f));
    }
    let _e375 = a_2[1u];
    let _e377 = a_2[2u];
    if (_e375 >= _e377) {
        let _e380 = (*ray)[1u];
        return select(3i, 2i, (_e380 >= 0f));
    }
    let _e384 = (*ray)[2u];
    return select(5i, 4i, (_e384 >= 0f));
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

    let _e364 = (*d_3);
    param_44 = _e364;
    let _e365 = pointFace_u0028_vf3_u003b((&param_44));
    face = _e365;
    let _e366 = face;
    if (_e366 < 2i) {
        let _e368 = face;
        if (_e368 == 0i) {
            let _e371 = (*d_3)[2u];
            local_6 = -(_e371);
        } else {
            let _e374 = (*d_3)[2u];
            local_6 = _e374;
        }
        let _e375 = local_6;
        let _e377 = (*d_3)[1u];
        let _e381 = (*d_3)[0u];
        st_1 = (vec2<f32>(_e375, -(_e377)) / vec2(abs(_e381)));
    } else {
        let _e385 = face;
        if (_e385 < 4i) {
            let _e388 = (*d_3)[0u];
            let _e389 = face;
            if (_e389 == 2i) {
                let _e392 = (*d_3)[2u];
                local_7 = _e392;
            } else {
                let _e394 = (*d_3)[2u];
                local_7 = -(_e394);
            }
            let _e396 = local_7;
            let _e399 = (*d_3)[1u];
            st_1 = (vec2<f32>(_e388, _e396) / vec2(abs(_e399)));
        } else {
            let _e403 = face;
            if (_e403 == 4i) {
                let _e406 = (*d_3)[0u];
                local_8 = _e406;
            } else {
                let _e408 = (*d_3)[0u];
                local_8 = -(_e408);
            }
            let _e410 = local_8;
            let _e412 = (*d_3)[1u];
            let _e416 = (*d_3)[2u];
            st_1 = (vec2<f32>(_e410, -(_e412)) / vec2(abs(_e416)));
        }
    }
    let _e420 = face;
    let _e423 = st_1;
    param_45 = ((_e423 * 0.5f) + vec2(0.5f));
    let _e427 = (*pitch_1);
    param_46 = _e427;
    let _e428 = innerTile_u0028_vf2_u003b_f1_u003b((&param_45), (&param_46));
    return (vec2<f32>(f32(_e420), 0f) + _e428);
}

fn environmentFace_u0028_vf3_u003b_f1_u003b(direction: ptr<function, vec3<f32>>, pitch_2: ptr<function, f32>) -> vec2<f32> {
    var c_7: f32;
    var s: f32;
    var param_47: vec3<f32>;
    var param_48: f32;

    let _e363 = unnamed.localLights[0i][2u];
    c_7 = _e363;
    let _e367 = unnamed.localLights[0i][3u];
    s = _e367;
    let _e368 = c_7;
    let _e370 = (*direction)[0u];
    let _e372 = s;
    let _e374 = (*direction)[2u];
    let _e378 = (*direction)[1u];
    let _e379 = s;
    let _e381 = (*direction)[0u];
    let _e383 = c_7;
    let _e385 = (*direction)[2u];
    param_47 = vec3<f32>(((_e368 * _e370) - (_e372 * _e374)), _e378, ((_e379 * _e381) + (_e383 * _e385)));
    let _e389 = (*pitch_2);
    param_48 = _e389;
    let _e390 = cubeFace_u0028_vf3_u003b_f1_u003b((&param_47), (&param_48));
    return _e390;
}

fn layerDiffuse_u0028_vf2_u003b_f1_u003b_vf2_u003b(face_1: ptr<function, vec2<f32>>, layer_2: ptr<function, f32>, grid: ptr<function, vec2<f32>>) -> vec3<f32> {
    let _e357 = (*face_1);
    let _e358 = (*layer_2);
    let _e363 = (*grid);
    let _e365 = textureSampleLevel(environmentMapTexture, environmentMapSampler, ((_e357 + vec2<f32>(0f, (6f + (8f * _e358)))) / _e363), 0f);
    return _e365.xyz;
}

fn layerSpecular_u0028_vf2_u003b_f1_u003b_f1_u003b_vf2_u003b(face_2: ptr<function, vec2<f32>>, layer_3: ptr<function, f32>, roughness_1: ptr<function, f32>, grid_1: ptr<function, vec2<f32>>) -> vec3<f32> {
    var row: f32;
    var lo_2: vec2<f32>;
    var hi_2: vec2<f32>;

    let _e361 = (*roughness_1);
    row = (_e361 * 5f);
    let _e363 = (*face_2);
    let _e364 = row;
    let _e366 = (*layer_3);
    lo_2 = (_e363 + vec2<f32>(0f, (floor(_e364) + (8f * _e366))));
    let _e371 = (*face_2);
    let _e372 = row;
    let _e374 = (*layer_3);
    hi_2 = (_e371 + vec2<f32>(0f, (ceil(_e372) + (8f * _e374))));
    let _e379 = lo_2;
    let _e380 = (*grid_1);
    let _e382 = textureSampleLevel(environmentMapTexture, environmentMapSampler, (_e379 / _e380), 0f);
    let _e384 = hi_2;
    let _e385 = (*grid_1);
    let _e387 = textureSampleLevel(environmentMapTexture, environmentMapSampler, (_e384 / _e385), 0f);
    let _e389 = row;
    return mix(_e382.xyz, _e387.xyz, vec3(fract(_e389)));
}

fn probeDirection_u0028_i1_u003b_vf3_u003b_vf3_u003b(i_3: ptr<function, i32>, p_9: ptr<function, vec3<f32>>, r: ptr<function, vec3<f32>>) -> vec3<f32> {
    var center: vec3<f32>;
    var extents: vec3<f32>;
    var low: vec3<f32>;
    var high: vec3<f32>;
    var t_1: f32;
    var axis: i32;
    var local_9: vec3<f32>;

    let _e364 = (*i_3);
    let _e369 = unnamed.reflectionData[(4i + (2i * _e364))];
    center = _e369.xyz;
    let _e371 = (*i_3);
    let _e376 = unnamed.reflectionData[(5i + (2i * _e371))];
    extents = _e376.xyz;
    let _e378 = center;
    let _e379 = extents;
    let _e381 = (*p_9);
    low = ((_e378 - _e379) - _e381);
    let _e383 = center;
    let _e384 = extents;
    let _e386 = (*p_9);
    high = ((_e383 + _e384) - _e386);
    t_1 = 1000000000000000000000000000000f;
    axis = 0i;
    loop {
        let _e388 = axis;
        if (_e388 < 3i) {
            let _e390 = axis;
            let _e392 = (*r)[_e390];
            if (abs(_e392) >= 0.000001f) {
                let _e395 = t_1;
                let _e396 = axis;
                let _e398 = low[_e396];
                let _e399 = axis;
                let _e401 = (*r)[_e399];
                let _e403 = axis;
                let _e405 = high[_e403];
                let _e406 = axis;
                let _e408 = (*r)[_e406];
                t_1 = min(_e395, max((_e398 / _e401), (_e405 / _e408)));
            }
            continue;
        } else {
            break;
        }
        continuing {
            let _e412 = axis;
            axis = (_e412 + 1i);
        }
    }
    let _e414 = t_1;
    if (_e414 < 100000000000000000000000000000f) {
        let _e416 = (*p_9);
        let _e417 = (*r);
        let _e418 = t_1;
        let _e422 = center;
        local_9 = ((_e416 + (_e417 * max(_e418, 0f))) - _e422);
    } else {
        let _e424 = (*r);
        local_9 = _e424;
    }
    let _e425 = local_9;
    return _e425;
}

fn probeWeight_u0028_i1_u003b_vf3_u003b(i_4: ptr<function, i32>, p_10: ptr<function, vec3<f32>>) -> f32 {
    var shape: vec4<f32>;
    var size_1: vec4<f32>;
    var inside_1: vec3<f32>;
    var margin: f32;
    var local_10: f32;

    let _e361 = (*i_4);
    let _e366 = unnamed.reflectionData[(4i + (2i * _e361))];
    shape = _e366;
    let _e367 = (*i_4);
    let _e372 = unnamed.reflectionData[(5i + (2i * _e367))];
    size_1 = _e372;
    let _e373 = size_1;
    let _e375 = (*p_10);
    let _e376 = shape;
    inside_1 = (_e373.xyz - abs((_e375 - _e376.xyz)));
    let _e382 = inside_1[0u];
    let _e384 = inside_1[1u];
    let _e386 = inside_1[2u];
    margin = min(_e382, min(_e384, _e386));
    let _e389 = margin;
    if (_e389 <= 0f) {
        return 0f;
    }
    let _e392 = shape[3u];
    if (_e392 > 0f) {
        let _e394 = margin;
        let _e396 = shape[3u];
        local_10 = min((_e394 / _e396), 1f);
    } else {
        local_10 = 1f;
    }
    let _e399 = local_10;
    return _e399;
}

fn screenOcclusion_u0028_() -> f32 {
    let _e357 = unnamed.reflectionData[3i][0u];
    if (_e357 < 0.5f) {
        return 1f;
    }
    let _e359 = gl_FragCoord_1;
    let _e362 = textureLoad(ambientOcclusionTexture, vec2<i32>(_e359.xy), 0i);
    return _e362.x;
}

fn historyUV_u0028_vf3_u003b(ndc_3: ptr<function, vec3<f32>>) -> vec2<f32> {
    var uv_4: vec2<f32>;

    let _e356 = (*ndc_3);
    uv_4 = ((_e356.xy * 0.5f) + vec2(0.5f));
    let _e362 = uv_4[1u];
    uv_4[1u] = (1f - _e362);
    let _e365 = uv_4;
    return _e365;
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
    var phi_3099_: bool;
    var phi_3107_: bool;
    var phi_3114_: bool;
    var phi_3218_: bool;
    var phi_3239_: bool;

    let _e409 = unnamed.reflectionData[0i];
    settings = _e409;
    let _e412 = unnamed.reflectionData[1i];
    history = _e412;
    let _e416 = unnamed.reflectionData[3i][1u];
    let _e417 = (_e416 < 0.5f);
    phi_3099_ = _e417;
    if !(_e417) {
        let _e420 = history[2u];
        phi_3099_ = (_e420 < 0.5f);
    }
    let _e423 = phi_3099_;
    phi_3107_ = _e423;
    if !(_e423) {
        let _e425 = (*roughness_2);
        let _e427 = history[0u];
        phi_3107_ = (_e425 >= _e427);
    }
    let _e430 = phi_3107_;
    phi_3114_ = _e430;
    if !(_e430) {
        let _e433 = settings[0u];
        phi_3114_ = (_e433 <= 0f);
    }
    let _e436 = phi_3114_;
    if _e436 {
        return vec4<f32>(0f, 0f, 0f, 0f);
    }
    let _e437 = (*v_3);
    let _e439 = (*n_7);
    r_1 = reflect(-(_e437), _e439);
    let _e442 = settings[1u];
    reach_2 = _e442;
    let _e444 = settings[3u];
    thickness = _e444;
    let _e446 = settings[2u];
    steps = i32(_e446);
    let _e448 = camera_1;
    let _e450 = world_1;
    eyeDistance = distance(_e448.xyz, _e450);
    let _e452 = world_1;
    let _e453 = (*n_7);
    let _e454 = eyeDistance;
    start_1 = (_e452 + (_e453 * max(0.01f, (0.002f * _e454))));
    last = 0f;
    found = -1f;
    k_2 = 1i;
    loop {
        let _e459 = k_2;
        if (_e459 <= 64i) {
            let _e461 = k_2;
            let _e462 = steps;
            if (_e461 > _e462) {
                break;
            }
            let _e464 = k_2;
            let _e466 = steps;
            f_2 = (f32(_e464) / f32(_e466));
            let _e469 = reach_2;
            let _e470 = f_2;
            let _e472 = f_2;
            t_2 = ((_e469 * _e470) * _e472);
            let _e474 = start_1;
            let _e475 = r_1;
            let _e476 = t_2;
            q_4 = (_e474 + (_e475 * _e476));
            let _e481 = unnamed.reflectionMatrices[0i];
            let _e482 = q_4;
            clip_1 = (_e481 * vec4<f32>(_e482.x, _e482.y, _e482.z, 1f));
            let _e489 = clip_1[3u];
            if (_e489 <= 0f) {
                break;
            }
            let _e491 = clip_1;
            let _e494 = clip_1[3u];
            ndc_4 = (_e491.xyz / vec3(_e494));
            let _e497 = ndc_4;
            let _e501 = any((abs(_e497.xy) > vec2<f32>(1f, 1f)));
            phi_3218_ = _e501;
            if !(_e501) {
                let _e504 = ndc_4[2u];
                phi_3218_ = (_e504 > 1f);
            }
            let _e507 = phi_3218_;
            if _e507 {
                break;
            }
            let _e508 = ndc_4;
            param_49 = _e508;
            let _e509 = historyUV_u0028_vf3_u003b((&param_49));
            let _e510 = textureSampleLevel(sceneDepthTexture, sceneDepthSampler, _e509, 0f);
            d_4 = _e510.x;
            let _e512 = d_4;
            let _e513 = (_e512 < 1f);
            phi_3239_ = _e513;
            if _e513 {
                let _e514 = d_4;
                let _e516 = ndc_4[2u];
                phi_3239_ = (_e514 < _e516);
            }
            let _e519 = phi_3239_;
            if _e519 {
                let _e522 = unnamed.reflectionMatrices[1i];
                let _e523 = ndc_4;
                let _e524 = _e523.xy;
                let _e525 = d_4;
                h_1 = (_e522 * vec4<f32>(_e524.x, _e524.y, _e525, 1f));
                let _e530 = camera_1;
                let _e532 = q_4;
                let _e534 = camera_1;
                let _e536 = h_1;
                let _e539 = h_1[3u];
                gap_2 = (distance(_e530.xyz, _e532) - distance(_e534.xyz, (_e536.xyz / vec3(_e539))));
                let _e544 = gap_2;
                let _e545 = thickness;
                let _e546 = t_2;
                let _e547 = last;
                if (_e544 < (_e545 + (_e546 - _e547))) {
                    let _e551 = t_2;
                    found = _e551;
                    break;
                }
            }
            let _e552 = t_2;
            last = _e552;
            continue;
        } else {
            break;
        }
        continuing {
            let _e553 = k_2;
            k_2 = (_e553 + 1i);
        }
    }
    let _e555 = found;
    if (_e555 < 0f) {
        return vec4<f32>(0f, 0f, 0f, 0f);
    }
    let _e557 = last;
    lo_3 = _e557;
    let _e558 = found;
    hi_3 = _e558;
    k_3 = 0i;
    loop {
        let _e559 = k_3;
        if (_e559 < 6i) {
            let _e561 = lo_3;
            let _e562 = hi_3;
            mid = (0.5f * (_e561 + _e562));
            let _e567 = unnamed.reflectionMatrices[0i];
            let _e568 = start_1;
            let _e569 = r_1;
            let _e570 = mid;
            let _e572 = (_e568 + (_e569 * _e570));
            clip_2 = (_e567 * vec4<f32>(_e572.x, _e572.y, _e572.z, 1f));
            let _e578 = clip_2;
            let _e581 = clip_2[3u];
            ndc_5 = (_e578.xyz / vec3(_e581));
            let _e584 = ndc_5;
            param_50 = _e584;
            let _e585 = historyUV_u0028_vf3_u003b((&param_50));
            let _e586 = textureSampleLevel(sceneDepthTexture, sceneDepthSampler, _e585, 0f);
            d_5 = _e586.x;
            let _e588 = d_5;
            let _e590 = ndc_5[2u];
            if (_e588 < _e590) {
                let _e592 = mid;
                hi_3 = _e592;
            } else {
                let _e593 = mid;
                lo_3 = _e593;
            }
            continue;
        } else {
            break;
        }
        continuing {
            let _e594 = k_3;
            k_3 = (_e594 + 1i);
        }
    }
    let _e598 = unnamed.reflectionMatrices[0i];
    let _e599 = start_1;
    let _e600 = r_1;
    let _e601 = hi_3;
    let _e603 = (_e599 + (_e600 * _e601));
    clip_3 = (_e598 * vec4<f32>(_e603.x, _e603.y, _e603.z, 1f));
    let _e609 = clip_3;
    let _e612 = clip_3[3u];
    ndc_6 = (_e609.xyz / vec3(_e612));
    let _e615 = ndc_6;
    param_51 = _e615;
    let _e616 = historyUV_u0028_vf3_u003b((&param_51));
    uv_5 = _e616;
    let _e617 = uv_5;
    let _e618 = textureSampleLevel(sceneDepthTexture, sceneDepthSampler, _e617, 0f);
    d_6 = _e618.x;
    let _e620 = d_6;
    if (_e620 >= 1f) {
        return vec4<f32>(0f, 0f, 0f, 0f);
    }
    let _e624 = unnamed.reflectionMatrices[1i];
    let _e625 = ndc_6;
    let _e626 = _e625.xy;
    let _e627 = d_6;
    h_2 = (_e624 * vec4<f32>(_e626.x, _e626.y, _e627, 1f));
    let _e632 = h_2;
    let _e635 = h_2[3u];
    hit_2 = (_e632.xyz / vec3(_e635));
    let _e640 = unnamed.reflectionMatrices[2i];
    let _e641 = hit_2;
    before = (_e640 * vec4<f32>(_e641.x, _e641.y, _e641.z, 1f));
    let _e648 = before[3u];
    if (_e648 <= 0f) {
        return vec4<f32>(0f, 0f, 0f, 0f);
    }
    let _e650 = before;
    let _e653 = before[3u];
    previous_1 = (_e650.xyz / vec3(_e653));
    let _e656 = previous_1;
    if any((abs(_e656.xy) > vec2<f32>(1f, 1f))) {
        return vec4<f32>(0f, 0f, 0f, 0f);
    }
    let _e661 = previous_1;
    param_52 = _e661;
    let _e662 = historyUV_u0028_vf3_u003b((&param_52));
    back = _e662;
    let _e663 = back;
    let _e664 = textureSampleLevel(previousDepthTexture, previousDepthSampler, _e663, 0f);
    pd = _e664.x;
    let _e666 = pd;
    if (_e666 >= 1f) {
        return vec4<f32>(0f, 0f, 0f, 0f);
    }
    let _e670 = unnamed.reflectionMatrices[3i];
    let _e671 = previous_1;
    let _e672 = _e671.xy;
    let _e673 = pd;
    ph = (_e670 * vec4<f32>(_e672.x, _e672.y, _e673, 1f));
    let _e678 = thickness;
    let _e680 = camera_1;
    let _e682 = hit_2;
    tolerance = max((0.5f * _e678), (0.02f * distance(_e680.xyz, _e682)));
    let _e686 = ph;
    let _e689 = ph[3u];
    let _e692 = hit_2;
    let _e694 = tolerance;
    if (distance((_e686.xyz / vec3(_e689)), _e692) > _e694) {
        return vec4<f32>(0f, 0f, 0f, 0f);
    }
    let _e696 = textureDimensions(reflectionHistoryTexture, 0i);
    size_2 = vec2<f32>(vec2<i32>(_e696));
    let _e699 = size_2;
    limit_1 = (vec2(1f) - (vec2(0.5f) / _e699));
    let _e704 = back;
    let _e705 = size_2;
    let _e708 = limit_1;
    let _e710 = textureSampleLevel(reflectionHistoryTexture, reflectionHistorySampler, clamp(_e704, (vec2(0.5f) / _e705), _e708), 0f);
    c_8 = _e710.xyz;
    let _e712 = (*roughness_2);
    let _e713 = (*roughness_2);
    let _e715 = hi_3;
    let _e717 = camera_1;
    let _e719 = hit_2;
    spread = min((((_e712 * _e713) * _e715) / max(distance(_e717.xyz, _e719), 0.1f)), 0.05f);
    let _e724 = spread;
    let _e726 = size_2[1u];
    if ((_e724 * _e726) >= 1f) {
        let _e729 = spread;
        let _e731 = size_2[1u];
        let _e734 = size_2[0u];
        let _e736 = spread;
        o = vec2<f32>(((_e729 * _e731) / _e734), _e736);
        let _e738 = back;
        let _e739 = o;
        let _e741 = size_2;
        let _e744 = limit_1;
        let _e746 = textureSampleLevel(reflectionHistoryTexture, reflectionHistorySampler, clamp((_e738 + _e739), (vec2(0.5f) / _e741), _e744), 0f);
        let _e748 = c_8;
        c_8 = (_e748 + _e746.xyz);
        let _e750 = back;
        let _e751 = o;
        let _e753 = size_2;
        let _e756 = limit_1;
        let _e758 = textureSampleLevel(reflectionHistoryTexture, reflectionHistorySampler, clamp((_e750 - _e751), (vec2(0.5f) / _e753), _e756), 0f);
        let _e760 = c_8;
        c_8 = (_e760 + _e758.xyz);
        let _e762 = back;
        let _e764 = o[0u];
        let _e766 = o[1u];
        let _e770 = size_2;
        let _e773 = limit_1;
        let _e775 = textureSampleLevel(reflectionHistoryTexture, reflectionHistorySampler, clamp((_e762 + vec2<f32>(_e764, -(_e766))), (vec2(0.5f) / _e770), _e773), 0f);
        let _e777 = c_8;
        c_8 = (_e777 + _e775.xyz);
        let _e779 = back;
        let _e781 = o[0u];
        let _e784 = o[1u];
        let _e787 = size_2;
        let _e790 = limit_1;
        let _e792 = textureSampleLevel(reflectionHistoryTexture, reflectionHistorySampler, clamp((_e779 + vec2<f32>(-(_e781), _e784)), (vec2(0.5f) / _e787), _e790), 0f);
        let _e794 = c_8;
        c_8 = (_e794 + _e792.xyz);
        let _e796 = c_8;
        c_8 = (_e796 * 0.2f);
    }
    let _e799 = surfaceMode_1[1u];
    if (_e799 < 0.5f) {
        let _e801 = c_8;
        param_53 = _e801;
        let _e802 = srgbToLinear_u0028_vf3_u003b((&param_53));
        c_8 = _e802;
    }
    let _e804 = sun_1[3u];
    let _e806 = c_8;
    c_8 = (_e806 / vec3(max(_e804, 0.000001f)));
    let _e809 = uv_5;
    let _e810 = uv_5;
    let _e814 = back;
    let _e815 = back;
    edge_2 = min(min(_e809, (vec2(1f) - _e810)), min(_e814, (vec2(1f) - _e815)));
    let _e821 = edge_2[0u];
    let _e823 = edge_2[1u];
    confidence = smoothstep(0f, 0.06f, min(_e821, _e823));
    let _e826 = hi_3;
    let _e827 = reach_2;
    let _e831 = confidence;
    confidence = (_e831 * (1f - smoothstep(0.75f, 1f, (_e826 / _e827))));
    let _e834 = history[0u];
    let _e837 = history[0u];
    let _e838 = (*roughness_2);
    let _e841 = confidence;
    confidence = (_e841 * (1f - smoothstep((0.7f * _e834), _e837, _e838)));
    let _e843 = r_1;
    let _e844 = (*v_3);
    let _e848 = confidence;
    confidence = (_e848 * (1f - smoothstep(0.55f, 0.9f, dot(_e843, _e844))));
    let _e850 = c_8;
    let _e851 = max(_e850, vec3<f32>(0f, 0f, 0f));
    let _e852 = confidence;
    let _e854 = settings[0u];
    return vec4<f32>(_e851.x, _e851.y, _e851.z, (_e852 * _e854));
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

    let _e420 = unnamed.localLights[0i][1u];
    intensity = _e420;
    (*reflection_1) = vec3<f32>(0f, 0f, 0f);
    let _e421 = (*n_8);
    param_54 = _e421;
    let _e422 = (*v_4);
    param_55 = _e422;
    let _e423 = (*roughness_3);
    param_56 = _e423;
    let _e424 = screenReflection_u0028_vf3_u003b_vf3_u003b_f1_u003b((&param_54), (&param_55), (&param_56));
    traced = _e424;
    let _e425 = screenOcclusion_u0028_();
    let _e426 = (*ao_1);
    (*ao_1) = (_e426 * _e425);
    let _e428 = intensity;
    if (_e428 < 0f) {
        let _e430 = (*base_2);
        let _e432 = (*metallic_1);
        ambient = ((_e430 * 0.12f) * (1f - _e432));
        let _e436 = traced[3u];
        if (_e436 > 0f) {
            let _e438 = (*n_8);
            let _e439 = (*v_4);
            nv = clamp(dot(_e438, _e439), 0f, 1f);
            c0_ = vec4<f32>(-1f, -0.0275f, -0.572f, 0.022f);
            c1_ = vec4<f32>(1f, 0.0425f, 1.04f, -0.04f);
            let _e442 = (*roughness_3);
            let _e443 = c0_;
            let _e445 = c1_;
            q_5 = ((_e443 * _e442) + _e445);
            let _e448 = q_5[0u];
            let _e450 = q_5[0u];
            let _e452 = nv;
            let _e457 = q_5[0u];
            let _e460 = q_5[1u];
            a004_ = ((min((_e448 * _e450), exp2((-9.28f * _e452))) * _e457) + _e460);
            let _e462 = a004_;
            let _e464 = q_5;
            ab = ((vec2<f32>(-1.04f, 1.04f) * _e462) + _e464.zw);
            let _e467 = traced;
            let _e470 = traced[3u];
            let _e472 = (*base_2);
            let _e473 = (*metallic_1);
            let _e477 = ab[0u];
            let _e480 = ab[1u];
            let _e484 = (*ao_1);
            (*reflection_1) = (((_e467.xyz * _e470) * ((mix(vec3<f32>(0.04f, 0.04f, 0.04f), _e472, vec3(_e473)) * _e477) + vec3(_e480))) * _e484);
        }
        let _e486 = ambient;
        let _e487 = (*ao_1);
        let _e489 = (*reflection_1);
        return ((_e486 * _e487) + _e489);
    }
    let _e494 = unnamed.reflectionData[2i][1u];
    layers = max(_e494, 1f);
    let _e496 = layers;
    grid_2 = vec2<f32>(6f, (8f * _e496));
    let _e499 = textureDimensions(environmentMapTexture, 0i);
    pitch_3 = (f32(vec2<i32>(_e499).x) / 6f);
    let _e504 = (*v_4);
    let _e506 = (*n_8);
    r_2 = reflect(-(_e504), _e506);
    prefiltered = vec3<f32>(0f, 0f, 0f);
    irradianceOverPi = vec3<f32>(0f, 0f, 0f);
    rest = 1f;
    let _e511 = unnamed.reflectionData[2i][0u];
    probes = i32(_e511);
    i_5 = 0i;
    loop {
        let _e513 = i_5;
        if (_e513 < 4i) {
            let _e515 = i_5;
            let _e516 = probes;
            let _e518 = rest;
            if ((_e515 >= _e516) || (_e518 <= 0f)) {
                break;
            }
            let _e521 = i_5;
            param_57 = _e521;
            let _e522 = world_1;
            param_58 = _e522;
            let _e523 = probeWeight_u0028_i1_u003b_vf3_u003b((&param_57), (&param_58));
            let _e524 = rest;
            w = min(_e523, _e524);
            let _e526 = w;
            if (_e526 <= 0f) {
                continue;
            }
            let _e528 = w;
            let _e529 = i_5;
            let _e535 = unnamed.reflectionData[(5i + (2i * _e529))][3u];
            scale = (_e528 * _e535);
            let _e537 = scale;
            let _e538 = i_5;
            param_59 = _e538;
            let _e539 = world_1;
            param_60 = _e539;
            let _e540 = r_2;
            param_61 = _e540;
            let _e541 = probeDirection_u0028_i1_u003b_vf3_u003b_vf3_u003b((&param_59), (&param_60), (&param_61));
            param_62 = _e541;
            let _e542 = pitch_3;
            param_63 = _e542;
            let _e543 = cubeFace_u0028_vf3_u003b_f1_u003b((&param_62), (&param_63));
            let _e544 = i_5;
            param_64 = _e543;
            param_65 = f32((_e544 + 1i));
            let _e547 = (*roughness_3);
            param_66 = _e547;
            let _e548 = grid_2;
            param_67 = _e548;
            let _e549 = layerSpecular_u0028_vf2_u003b_f1_u003b_f1_u003b_vf2_u003b((&param_64), (&param_65), (&param_66), (&param_67));
            let _e551 = prefiltered;
            prefiltered = (_e551 + (_e549 * _e537));
            let _e553 = scale;
            let _e554 = (*n_8);
            param_68 = _e554;
            let _e555 = pitch_3;
            param_69 = _e555;
            let _e556 = cubeFace_u0028_vf3_u003b_f1_u003b((&param_68), (&param_69));
            let _e557 = i_5;
            param_70 = _e556;
            param_71 = f32((_e557 + 1i));
            let _e560 = grid_2;
            param_72 = _e560;
            let _e561 = layerDiffuse_u0028_vf2_u003b_f1_u003b_vf2_u003b((&param_70), (&param_71), (&param_72));
            let _e563 = irradianceOverPi;
            irradianceOverPi = (_e563 + (_e561 * _e553));
            let _e565 = w;
            let _e566 = rest;
            rest = (_e566 - _e565);
            continue;
        } else {
            break;
        }
        continuing {
            let _e568 = i_5;
            i_5 = (_e568 + 1i);
        }
    }
    let _e570 = rest;
    if (_e570 > 0f) {
        let _e572 = rest;
        let _e573 = intensity;
        let _e575 = r_2;
        param_73 = _e575;
        let _e576 = pitch_3;
        param_74 = _e576;
        let _e577 = environmentFace_u0028_vf3_u003b_f1_u003b((&param_73), (&param_74));
        param_75 = _e577;
        param_76 = 0f;
        let _e578 = (*roughness_3);
        param_77 = _e578;
        let _e579 = grid_2;
        param_78 = _e579;
        let _e580 = layerSpecular_u0028_vf2_u003b_f1_u003b_f1_u003b_vf2_u003b((&param_75), (&param_76), (&param_77), (&param_78));
        let _e582 = prefiltered;
        prefiltered = (_e582 + (_e580 * (_e572 * _e573)));
        let _e584 = rest;
        let _e585 = intensity;
        let _e587 = (*n_8);
        param_79 = _e587;
        let _e588 = pitch_3;
        param_80 = _e588;
        let _e589 = environmentFace_u0028_vf3_u003b_f1_u003b((&param_79), (&param_80));
        param_81 = _e589;
        param_82 = 0f;
        let _e590 = grid_2;
        param_83 = _e590;
        let _e591 = layerDiffuse_u0028_vf2_u003b_f1_u003b_vf2_u003b((&param_81), (&param_82), (&param_83));
        let _e593 = irradianceOverPi;
        irradianceOverPi = (_e593 + (_e591 * (_e584 * _e585)));
    }
    let _e595 = prefiltered;
    let _e596 = traced;
    let _e599 = traced[3u];
    prefiltered = mix(_e595, _e596.xyz, vec3(_e599));
    let _e602 = (*n_8);
    let _e603 = (*v_4);
    let _e606 = (*roughness_3);
    param_84 = vec2<f32>(clamp(dot(_e602, _e603), 0f, 1f), _e606);
    let _e608 = pitch_3;
    param_85 = _e608;
    let _e609 = innerTile_u0028_vf2_u003b_f1_u003b((&param_84), (&param_85));
    lut = _e609;
    let _e610 = lut;
    let _e612 = grid_2;
    let _e614 = textureSampleLevel(environmentMapTexture, environmentMapSampler, ((_e610 + vec2<f32>(0f, 7f)) / _e612), 0f);
    ab_1 = _e614.xy;
    let _e616 = (*base_2);
    let _e617 = (*metallic_1);
    f0_ = mix(vec3<f32>(0.04f, 0.04f, 0.04f), _e616, vec3(_e617));
    let _e620 = f0_;
    let _e622 = ab_1[0u];
    let _e625 = ab_1[1u];
    f_3 = ((_e620 * _e622) + vec3(_e625));
    let _e628 = (*ao_1);
    let _e629 = prefiltered;
    let _e631 = f_3;
    (*reflection_1) = ((_e629 * _e628) * _e631);
    let _e633 = (*reflection_1);
    let _e634 = (*ao_1);
    let _e635 = irradianceOverPi;
    let _e637 = (*base_2);
    let _e639 = (*metallic_1);
    let _e642 = f_3;
    return (_e633 + ((((_e635 * _e634) * _e637) * (1f - _e639)) * (vec3(1f) - _e642)));
}

fn unitOr_u0028_vf3_u003b_vf3_u003b(v_5: ptr<function, vec3<f32>>, fallback: ptr<function, vec3<f32>>) -> vec3<f32> {
    var length2_: f32;
    var local_11: vec3<f32>;

    let _e358 = (*v_5);
    let _e359 = (*v_5);
    length2_ = dot(_e358, _e359);
    let _e361 = length2_;
    if (_e361 > 0.00000000000000000001f) {
        let _e363 = (*v_5);
        let _e364 = length2_;
        local_11 = (_e363 * inverseSqrt(_e364));
    } else {
        let _e367 = (*fallback);
        local_11 = _e367;
    }
    let _e368 = local_11;
    return _e368;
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
    var phi_2208_: bool;
    var phi_2219_: bool;

    let _e385 = textureDimensions(localShadowMapTexture, 0i);
    size_3 = vec2<f32>(vec2<i32>(_e385));
    let _e388 = size_3;
    tile = (_e388 / vec2<f32>(6f, 4f));
    let _e390 = (*distanceToLight);
    let _e393 = tile[0u];
    footprint = ((2f * _e390) / _e393);
    let _e395 = (*spot);
    if _e395 {
        let _e396 = (*outerCos);
        let _e397 = (*outerCos);
        let _e402 = (*outerCos);
        let _e406 = footprint;
        footprint = (_e406 * min(1f, (sqrt(max(0f, (1f - (_e396 * _e397)))) / max(0.001f, _e402))));
    }
    let _e408 = surfaceNormal_1;
    param_86 = _e408;
    param_87 = vec3<f32>(0f, 1f, 0f);
    let _e409 = unitOr_u0028_vf3_u003b_vf3_u003b((&param_86), (&param_87));
    normal = _e409;
    let _e410 = normal;
    let _e411 = (*l_3);
    nl = dot(_e410, _e411);
    let _e413 = nl;
    if (_e413 < 0f) {
        let _e415 = normal;
        normal = -(_e415);
    }
    let _e417 = world_1;
    let _e418 = footprint;
    let _e419 = normal;
    let _e420 = nl;
    let _e421 = nl;
    let _e427 = (*l_3);
    receiver = (_e417 + (((_e419 * sqrt(max(0f, (1f - (_e420 * _e421))))) + (_e427 * 0.125f)) * _e418));
    let _e432 = (*spot);
    if _e432 {
        local_12 = 0i;
    } else {
        let _e433 = receiver;
        let _e434 = (*position);
        param_88 = (_e433 - _e434);
        let _e436 = pointFace_u0028_vf3_u003b((&param_88));
        local_12 = _e436;
    }
    let _e437 = local_12;
    face_3 = _e437;
    let _e438 = (*slot);
    let _e440 = face_3;
    let _e444 = unnamed.localMatrices[((6i * _e438) + _e440)];
    let _e445 = receiver;
    clip_4 = (_e444 * vec4<f32>(_e445.x, _e445.y, _e445.z, 1f));
    let _e452 = clip_4[3u];
    if (_e452 <= 0f) {
        return 1f;
    }
    let _e454 = clip_4;
    let _e457 = clip_4[3u];
    p_11 = (_e454.xyz / vec3(_e457));
    let _e461 = p_11[2u];
    let _e462 = (_e461 < 0f);
    phi_2208_ = _e462;
    if !(_e462) {
        let _e465 = p_11[2u];
        phi_2208_ = (_e465 > 1f);
    }
    let _e468 = phi_2208_;
    phi_2219_ = _e468;
    if !(_e468) {
        let _e470 = p_11;
        phi_2219_ = any((abs(_e470.xy) > vec2<f32>(1.00001f, 1.00001f)));
    }
    let _e476 = phi_2219_;
    if _e476 {
        return 1f;
    }
    let _e477 = p_11;
    uv_6 = ((_e477.xy * 0.5f) + vec2(0.5f));
    let _e483 = uv_6[1u];
    uv_6[1u] = (1f - _e483);
    let _e486 = uv_6;
    let _e487 = tile;
    texel_1 = ((_e486 * _e487) - vec2(0.5f));
    let _e491 = texel_1;
    first = (floor(_e491) + vec2(0.5f));
    let _e495 = tile;
    let _e496 = face_3;
    let _e498 = (*slot);
    origin = (_e495 * vec2<f32>(f32(_e496), f32(_e498)));
    let _e502 = origin;
    let _e503 = first;
    let _e504 = tile;
    let _e509 = size_3;
    lo_4 = ((_e502 + clamp(_e503, vec2<f32>(0.5f, 0.5f), (_e504 - vec2(0.5f)))) / _e509);
    let _e511 = origin;
    let _e512 = first;
    let _e515 = tile;
    let _e520 = size_3;
    hi_4 = ((_e511 + clamp((_e512 + vec2(1f)), vec2<f32>(0.5f, 0.5f), (_e515 - vec2(0.5f)))) / _e520);
    let _e522 = texel_1;
    f_4 = fract(_e522);
    let _e525 = p_11[2u];
    z_2 = (_e525 - 0.0000005f);
    let _e527 = z_2;
    let _e528 = lo_4;
    let _e529 = textureSampleLevel(localShadowMapTexture, localShadowMapSampler, _e528, 0f);
    a_3 = step(_e527, _e529.x);
    let _e532 = z_2;
    let _e534 = hi_4[0u];
    let _e536 = lo_4[1u];
    let _e538 = textureSampleLevel(localShadowMapTexture, localShadowMapSampler, vec2<f32>(_e534, _e536), 0f);
    b_2 = step(_e532, _e538.x);
    let _e541 = z_2;
    let _e543 = lo_4[0u];
    let _e545 = hi_4[1u];
    let _e547 = textureSampleLevel(localShadowMapTexture, localShadowMapSampler, vec2<f32>(_e543, _e545), 0f);
    c_9 = step(_e541, _e547.x);
    let _e550 = z_2;
    let _e551 = hi_4;
    let _e552 = textureSampleLevel(localShadowMapTexture, localShadowMapSampler, _e551, 0f);
    d_7 = step(_e550, _e552.x);
    let _e555 = a_3;
    let _e556 = b_2;
    let _e558 = f_4[0u];
    let _e560 = c_9;
    let _e561 = d_7;
    let _e563 = f_4[0u];
    let _e566 = f_4[1u];
    return mix(mix(_e555, _e556, _e558), mix(_e560, _e561, _e563), _e566);
}

fn lightTexel_u0028_i1_u003b(index: ptr<function, i32>) -> vec4<f32> {
    let _e355 = (*index);
    let _e357 = (*index);
    let _e361 = textureLoad(localLightDataTexture, vec2<i32>((_e355 & 255i), (_e357 >> u32(8i))), 0i);
    return _e361;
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

    let _e377 = (*v_6);
    let _e378 = (*l_4);
    param_89 = (_e377 + _e378);
    let _e380 = (*n_9);
    param_90 = _e380;
    let _e381 = unitOr_u0028_vf3_u003b_vf3_u003b((&param_89), (&param_90));
    h_3 = _e381;
    let _e382 = (*n_9);
    let _e383 = (*l_4);
    nl_1 = clamp(dot(_e382, _e383), 0f, 1f);
    let _e386 = (*n_9);
    let _e387 = (*v_6);
    nv_1 = clamp(dot(_e386, _e387), 0f, 1f);
    let _e390 = (*n_9);
    let _e391 = h_3;
    nh = clamp(dot(_e390, _e391), 0f, 1f);
    let _e394 = (*v_6);
    let _e395 = h_3;
    vh = clamp(dot(_e394, _e395), 0f, 1f);
    let _e398 = (*roughness_4);
    let _e399 = (*roughness_4);
    alpha = (_e398 * _e399);
    let _e401 = alpha;
    let _e402 = alpha;
    a2_ = (_e401 * _e402);
    let _e404 = nh;
    let _e405 = nh;
    let _e408 = a2_;
    let _e409 = nh;
    let _e411 = nh;
    f_5 = ((1f - (_e404 * _e405)) + ((_e408 * _e409) * _e411));
    let _e414 = a2_;
    let _e415 = f_5;
    let _e417 = f_5;
    distribution = (_e414 / ((3.1415927f * _e415) * _e417));
    let _e420 = nl_1;
    let _e421 = nv_1;
    let _e422 = nv_1;
    let _e424 = a2_;
    let _e427 = a2_;
    let _e431 = nv_1;
    let _e432 = nl_1;
    let _e433 = nl_1;
    let _e435 = a2_;
    let _e438 = a2_;
    smith = ((_e420 * sqrt((((_e421 * _e422) * (1f - _e424)) + _e427))) + (_e431 * sqrt((((_e432 * _e433) * (1f - _e435)) + _e438))));
    let _e443 = smith;
    if (_e443 > 0f) {
        let _e445 = distribution;
        let _e446 = smith;
        local_13 = (_e445 * (0.5f / _e446));
    } else {
        local_13 = 0f;
    }
    let _e449 = local_13;
    specular = _e449;
    let _e450 = vh;
    schlick = pow((1f - _e450), 5f);
    let _e453 = (*base_3);
    let _e456 = specular;
    let _e458 = schlick;
    dielectric = mix((_e453 / vec3(3.1415927f)), vec3(_e456), vec3((0.04f + (0.96f * _e458))));
    let _e463 = (*base_3);
    let _e464 = schlick;
    let _e467 = specular;
    metal = (mix(_e463, vec3<f32>(1f, 1f, 1f), vec3(_e464)) * _e467);
    let _e469 = nl_1;
    let _e471 = dielectric;
    let _e472 = metal;
    let _e473 = (*metallic_2);
    return (mix(_e471, _e472, vec3(_e473)) * (3.1415927f * _e469));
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
        let _e370 = layer_4;
        if (_e370 < 2i) {
            let _e372 = (*xz_1);
            let _e374 = layer_4;
            let _e377 = layer_4;
            p_12 = ((_e372 * 3.1f) + vec2<f32>((f32(_e374) * 17.3f), (f32(_e377) * 7.9f)));
            let _e382 = p_12;
            cell = floor(_e382);
            let _e384 = cell;
            let _e385 = layer_4;
            param_91 = (_e384 + vec2((f32(_e385) * 31f)));
            let _e390 = hash21_u0028_vf2_u003b((&param_91));
            seed = _e390;
            let _e391 = cell;
            let _e394 = seed;
            let _e395 = cell;
            param_92 = (_e395 + vec2(5.7f));
            let _e398 = hash21_u0028_vf2_u003b((&param_92));
            center_1 = ((_e391 + vec2(0.25f)) + (vec2<f32>(_e394, _e398) * 0.5f));
            let _e402 = (*time_2);
            let _e404 = seed;
            age = fract(((_e402 * 1.1f) + (_e404 * 7.3f)));
            let _e408 = p_12;
            let _e409 = center_1;
            d_8 = (_e408 - _e409);
            let _e411 = d_8;
            r_3 = length(_e411);
            let _e413 = r_3;
            let _e414 = age;
            ring = (_e413 - (_e414 * 0.45f));
            let _e417 = ring;
            let _e420 = ring;
            let _e422 = ring;
            let _e427 = age;
            wave = ((sin((_e417 * 42f)) * exp(((-(_e420) * _e422) * 160f))) * (1f - _e427));
            let _e430 = r_3;
            if (_e430 > 0.0001f) {
                let _e432 = d_8;
                let _e433 = r_3;
                let _e436 = wave;
                local_14 = ((_e432 / vec2(_e433)) * _e436);
            } else {
                local_14 = vec2<f32>(0f, 0f);
            }
            let _e438 = local_14;
            let _e439 = slope_1;
            slope_1 = (_e439 + _e438);
            continue;
        } else {
            break;
        }
        continuing {
            let _e441 = layer_4;
            layer_4 = (_e441 + 1i);
        }
    }
    let _e443 = slope_1;
    return (_e443 * 0.5f);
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

    let _e380 = world_1;
    param_93 = _e380;
    let _e381 = shelterCover_u0028_vf3_u003b((&param_93));
    cover_2 = _e381;
    let _e385 = unnamed.weatherData[0i][0u];
    let _e389 = unnamed.weatherData[1i][0u];
    let _e390 = cover_2;
    wet = mix(_e385, _e389, _e390);
    let _e395 = unnamed.weatherData[0i][2u];
    let _e399 = unnamed.weatherData[1i][1u];
    let _e400 = cover_2;
    snow = mix(_e395, _e399, _e400);
    let _e405 = unnamed.weatherData[0i][1u];
    let _e406 = cover_2;
    puddles = (_e405 * (1f - _e406));
    let _e412 = unnamed.weatherData[0i][3u];
    let _e413 = cover_2;
    rain = (_e412 * (1f - _e413));
    let _e417 = (*geometric)[1u];
    up_1 = clamp(_e417, 0f, 1f);
    let _e419 = world_1;
    let _e424 = unnamed.weatherData[2i][3u];
    xz_2 = (_e419.xz / vec2(max(_e424, 0.001f)));
    let _e428 = xz_2;
    param_94 = _e428;
    let _e429 = noise2_u0028_vf2_u003b((&param_94));
    let _e431 = xz_2;
    param_95 = ((_e431 * 2.7f) + vec2(3.1f));
    let _e435 = noise2_u0028_vf2_u003b((&param_95));
    let _e438 = xz_2;
    param_96 = ((_e438 * 7.3f) + vec2(1.7f));
    let _e442 = noise2_u0028_vf2_u003b((&param_96));
    pattern = (((0.62f * _e429) + (0.26f * _e435)) + (0.12f * _e442));
    let _e445 = wet;
    if (_e445 > 0f) {
        let _e447 = wet;
        let _e448 = up_1;
        let _e452 = pattern;
        w_1 = ((_e447 * (0.45f + (0.55f * _e448))) * (0.85f + (0.3f * _e452)));
        let _e456 = w_1;
        w_1 = clamp(_e456, 0f, 1f);
        let _e458 = w_1;
        let _e460 = (*metallic_3);
        let _e464 = (*base_4);
        (*base_4) = (_e464 * (1f - ((0.5f * _e458) * (1f - _e460))));
        let _e466 = (*roughness_5);
        let _e467 = (*roughness_5);
        let _e469 = w_1;
        (*roughness_5) = mix(_e466, min(_e467, 0.12f), _e469);
    }
    let _e471 = puddles;
    let _e473 = up_1;
    if ((_e471 > 0f) && (_e473 > 0.9f)) {
        let _e476 = puddles;
        let _e479 = puddles;
        let _e482 = pattern;
        let _e485 = up_1;
        water = (smoothstep(((1f - _e476) - 0.04f), ((1f - _e479) + 0.04f), (1f - _e482)) * smoothstep(0.9f, 0.97f, _e485));
        let _e488 = water;
        let _e490 = (*metallic_3);
        let _e494 = (*base_4);
        (*base_4) = (_e494 * (1f - ((0.35f * _e488) * (1f - _e490))));
        let _e496 = (*metallic_3);
        let _e497 = water;
        (*metallic_3) = mix(_e496, 0f, _e497);
        let _e499 = (*roughness_5);
        let _e500 = water;
        (*roughness_5) = mix(_e499, 0.02f, _e500);
        let _e502 = (*ao_2);
        let _e503 = water;
        (*ao_2) = mix(_e502, 1f, _e503);
        let _e505 = rain;
        if (_e505 > 0f) {
            let _e507 = rain;
            let _e508 = world_1;
            param_97 = _e508.xz;
            let _e511 = camera_1[3u];
            param_98 = _e511;
            let _e512 = ripples_u0028_vf2_u003b_f1_u003b((&param_97), (&param_98));
            local_15 = (_e512 * _e507);
        } else {
            local_15 = vec2<f32>(0f, 0f);
        }
        let _e514 = local_15;
        slope_2 = _e514;
        let _e515 = (*n_10);
        let _e517 = slope_2[0u];
        let _e520 = slope_2[1u];
        let _e524 = water;
        (*n_10) = normalize(mix(_e515, normalize(vec3<f32>(-(_e517), 1f, -(_e520))), vec3(_e524)));
    }
    let _e528 = snow;
    if (_e528 > 0f) {
        let _e530 = up_1;
        let _e532 = snow;
        let _e535 = snow;
        let _e538 = pattern;
        let _e541 = world_1;
        param_99 = (_e541.xz * 9.1f);
        let _e544 = noise2_u0028_vf2_u003b((&param_99));
        lying = (smoothstep(0.35f, 0.8f, _e530) * smoothstep(((1f - _e532) - 0.1f), ((1f - _e535) + 0.1f), ((1f - (0.5f * _e538)) - (0.5f * _e544))));
        let _e549 = (*base_4);
        let _e550 = lying;
        (*base_4) = mix(_e549, vec3<f32>(0.88f, 0.9f, 0.93f), vec3(_e550));
        let _e553 = (*metallic_3);
        let _e554 = lying;
        (*metallic_3) = mix(_e553, 0f, _e554);
        let _e556 = (*roughness_5);
        let _e557 = lying;
        (*roughness_5) = mix(_e556, 0.7f, _e557);
        let _e559 = (*ao_2);
        let _e560 = lying;
        (*ao_2) = mix(_e559, 1f, _e560);
        let _e562 = (*n_10);
        let _e563 = (*geometric);
        let _e564 = lying;
        (*n_10) = normalize(mix(_e562, _e563, vec3(_e564)));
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

    let _e369 = world_1;
    let _e370 = dpdx(_e369);
    dx = _e370;
    let _e371 = world_1;
    let _e372 = dpdy(_e371);
    dy = _e372;
    let _e373 = coord_1;
    let _e374 = dpdx(_e373);
    uvX = _e374;
    let _e375 = coord_1;
    let _e376 = dpdy(_e375);
    uvY = _e376;
    let _e378 = uvX[0u];
    let _e380 = uvY[1u];
    let _e383 = uvX[1u];
    let _e385 = uvY[0u];
    det_1 = ((_e378 * _e380) - (_e383 * _e385));
    let _e388 = det_1;
    let _e389 = det_1;
    let _e391 = uvX;
    let _e392 = uvX;
    let _e395 = uvY;
    let _e396 = uvY;
    if ((_e388 * _e389) <= ((0.0000000001f * dot(_e391, _e392)) * dot(_e395, _e396))) {
        let _e400 = (*n_11);
        return _e400;
    }
    let _e401 = dx;
    let _e403 = uvY[1u];
    let _e405 = dy;
    let _e407 = uvX[1u];
    let _e410 = det_1;
    du = (((_e401 * _e403) - (_e405 * _e407)) * sign(_e410));
    let _e413 = dy;
    let _e415 = uvX[0u];
    let _e417 = dx;
    let _e419 = uvY[0u];
    let _e422 = det_1;
    dv = (((_e413 * _e415) - (_e417 * _e419)) * sign(_e422));
    let _e425 = du;
    let _e426 = (*n_11);
    let _e427 = (*n_11);
    let _e428 = du;
    tangent = (_e425 - (_e426 * dot(_e427, _e428)));
    let _e432 = tangent;
    let _e433 = tangent;
    let _e435 = du;
    let _e436 = du;
    if (dot(_e432, _e433) <= (0.0000000001f * dot(_e435, _e436))) {
        let _e440 = (*n_11);
        return _e440;
    }
    let _e441 = tangent;
    tangent = normalize(_e441);
    let _e443 = (*n_11);
    let _e444 = tangent;
    bitangent = cross(_e443, _e444);
    let _e446 = bitangent;
    let _e447 = dv;
    handedness = dot(_e446, _e447);
    let _e449 = handedness;
    let _e450 = handedness;
    let _e452 = dv;
    let _e453 = dv;
    if ((_e449 * _e450) <= (0.0000000001f * dot(_e452, _e453))) {
        let _e457 = (*n_11);
        return _e457;
    }
    let _e458 = (*sampleRGB);
    local_16 = ((_e458 * 2f) - vec3(1f));
    let _e463 = emissionNormal_1[3u];
    let _e464 = local_16;
    let _e466 = (_e464.xy * _e463);
    local_16[0u] = _e466.x;
    local_16[1u] = _e466.y;
    let _e471 = tangent;
    let _e473 = local_16[0u];
    let _e475 = bitangent;
    let _e476 = handedness;
    let _e480 = local_16[1u];
    let _e483 = (*n_11);
    let _e485 = local_16[2u];
    param_100 = (((_e471 * _e473) + ((_e475 * sign(_e476)) * _e480)) + (_e483 * _e485));
    let _e488 = (*n_11);
    param_101 = _e488;
    let _e489 = unitOr_u0028_vf3_u003b_vf3_u003b((&param_100), (&param_101));
    return _e489;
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
    var phi_4260_: bool;

    let _e476 = baseFactor_1;
    let _e477 = albedo_1;
    base_5 = (_e476 * _e477);
    let _e479 = emissionNormal_1;
    emission = _e479.xyz;
    orm = vec3<f32>(1f, 1f, 1f);
    let _e481 = surfaceNormal_1;
    param_102 = _e481;
    param_103 = vec3<f32>(0f, 1f, 0f);
    let _e482 = unitOr_u0028_vf3_u003b_vf3_u003b((&param_102), (&param_103));
    n_12 = _e482;
    let _e483 = world_1;
    let _e484 = dpdx(_e483);
    dpdx_3 = _e484;
    let _e485 = world_1;
    let _e486 = dpdy(_e485);
    dpdy_3 = _e486;
    let _e488 = metalRoughOcclusion_1[3u];
    if (_e488 > 0.5f) {
        let _e490 = mapRegion_1;
        tile_1 = (_e490.zw * 0.5f);
        let _e493 = textureDimensions(atlasTexture, 0i);
        edge_3 = (vec2(0.5f) / vec2<f32>(vec2<i32>(_e493)));
        let _e498 = mapRegion_1;
        let _e500 = coord_1;
        let _e501 = tile_1;
        let _e503 = edge_3;
        let _e504 = edge_3;
        let _e505 = tile_1;
        let _e506 = edge_3;
        uv_7 = (_e498.xy + clamp((_e500 * _e501), _e503, max(_e504, (_e505 - _e506))));
        let _e511 = uv_7;
        let _e512 = textureSample(atlasTexture, atlasSampler, _e511);
        colorMap = _e512;
        let _e513 = colorMap;
        param_104 = _e513.xyz;
        let _e515 = srgbToLinear_u0028_vf3_u003b((&param_104));
        let _e517 = colorMap[3u];
        let _e522 = base_5;
        base_5 = (_e522 * vec4<f32>(_e515.x, _e515.y, _e515.z, _e517));
        let _e524 = uv_7;
        let _e526 = tile_1[0u];
        let _e529 = textureSample(atlasTexture, atlasSampler, (_e524 + vec2<f32>(_e526, 0f)));
        let _e530 = n_12;
        param_105 = _e530;
        param_106 = _e529.xyz;
        let _e532 = mappedNormal_u0028_vf3_u003b_vf3_u003b((&param_105), (&param_106));
        n_12 = _e532;
        let _e533 = uv_7;
        let _e535 = tile_1[1u];
        let _e538 = textureSample(atlasTexture, atlasSampler, (_e533 + vec2<f32>(0f, _e535)));
        orm = _e538.xyz;
        let _e540 = uv_7;
        let _e541 = tile_1;
        let _e543 = textureSample(atlasTexture, atlasSampler, (_e540 + _e541));
        param_107 = _e543.xyz;
        let _e545 = srgbToLinear_u0028_vf3_u003b((&param_107));
        let _e546 = emission;
        emission = (_e546 * _e545);
    }
    let _e549 = metalRoughOcclusion_1[0u];
    let _e551 = orm[2u];
    metallic_4 = clamp((_e549 * _e551), 0f, 1f);
    let _e555 = metalRoughOcclusion_1[1u];
    let _e557 = orm[1u];
    roughness_6 = clamp((_e555 * _e557), 0.045f, 1f);
    let _e561 = orm[0u];
    let _e563 = metalRoughOcclusion_1[2u];
    ao_3 = mix(1f, _e561, _e563);
    let _e568 = unnamed.weatherData[1i][3u];
    let _e569 = (_e568 > 0f);
    phi_4260_ = _e569;
    if !(_e569) {
        let _e573 = unnamed.weatherData[0i];
        let _e576 = unnamed.weatherData[0i];
        let _e581 = unnamed.weatherData[1i][0u];
        let _e586 = unnamed.weatherData[1i][1u];
        phi_4260_ = (((dot(_e573, _e576) + _e581) + _e586) > 0f);
    }
    let _e590 = phi_4260_;
    if _e590 {
        let _e591 = base_5;
        b_3 = _e591.xyz;
        let _e593 = surfaceNormal_1;
        param_108 = _e593;
        param_109 = vec3<f32>(0f, 1f, 0f);
        let _e594 = unitOr_u0028_vf3_u003b_vf3_u003b((&param_108), (&param_109));
        let _e595 = b_3;
        param_110 = _e595;
        let _e596 = metallic_4;
        param_111 = _e596;
        let _e597 = roughness_6;
        param_112 = _e597;
        let _e598 = ao_3;
        param_113 = _e598;
        let _e599 = n_12;
        param_114 = _e599;
        param_115 = _e594;
        applyWeather_u0028_vf3_u003b_f1_u003b_f1_u003b_f1_u003b_vf3_u003b_vf3_u003b((&param_110), (&param_111), (&param_112), (&param_113), (&param_114), (&param_115));
        let _e600 = param_110;
        b_3 = _e600;
        let _e601 = param_111;
        metallic_4 = _e601;
        let _e602 = param_112;
        roughness_6 = _e602;
        let _e603 = param_113;
        ao_3 = _e603;
        let _e604 = param_114;
        n_12 = _e604;
        let _e605 = b_3;
        base_5[0u] = _e605.x;
        base_5[1u] = _e605.y;
        base_5[2u] = _e605.z;
    }
    let _e612 = base_5;
    shadedBase = _e612.xyz;
    let _e614 = camera_1;
    let _e616 = world_1;
    param_116 = (_e614.xyz - _e616);
    let _e618 = n_12;
    param_117 = _e618;
    let _e619 = unitOr_u0028_vf3_u003b_vf3_u003b((&param_116), (&param_117));
    v_7 = _e619;
    let _e620 = sun_1;
    param_118 = _e620.xyz;
    param_119 = vec3<f32>(0f, 0f, 0f);
    let _e622 = unitOr_u0028_vf3_u003b_vf3_u003b((&param_118), (&param_119));
    l_5 = _e622;
    let _e623 = surfaceNormal_1;
    param_120 = _e623;
    let _e624 = n_12;
    param_121 = _e624;
    let _e625 = unitOr_u0028_vf3_u003b_vf3_u003b((&param_120), (&param_121));
    param_122 = _e625;
    let _e626 = dpdx_3;
    param_123 = _e626;
    let _e627 = dpdy_3;
    param_124 = _e627;
    let _e628 = sunVisibility_u0028_vf3_u003b_vf3_u003b_vf3_u003b((&param_122), (&param_123), (&param_124));
    shadow_1 = _e628;
    let _e629 = shadedBase;
    param_125 = _e629;
    let _e630 = metallic_4;
    param_126 = _e630;
    let _e631 = roughness_6;
    param_127 = _e631;
    let _e632 = n_12;
    param_128 = _e632;
    let _e633 = v_7;
    param_129 = _e633;
    let _e634 = l_5;
    param_130 = _e634;
    let _e635 = directBrdf_u0028_vf3_u003b_f1_u003b_f1_u003b_vf3_u003b_vf3_u003b_vf3_u003b((&param_125), (&param_126), (&param_127), (&param_128), (&param_129), (&param_130));
    let _e636 = shadow_1;
    direct_1 = (_e635 * _e636);
    first_1 = 0i;
    count_3 = 0i;
    let _e641 = unnamed.localLights[0i][0u];
    if (_e641 > 0.5f) {
        let _e645 = unnamed.localLights[1i];
        grid_3 = _e645;
        let _e648 = unnamed.localLights[2i];
        slices = _e648;
        let _e649 = screenPosition_1;
        let _e652 = screenPosition_1[2u];
        ndc_7 = (_e649.xy / vec2(_e652));
        let _e655 = ndc_7;
        let _e659 = grid_3;
        let _e663 = grid_3;
        tile_2 = vec2<i32>(clamp(floor((((_e655 * 0.5f) + vec2(0.5f)) * _e659.xy)), vec2<f32>(0f, 0f), (_e663.xy - vec2(1f))));
        let _e669 = world_1;
        let _e670 = camera_1;
        range = length((_e669 - _e670.xyz));
        let _e674 = range;
        let _e676 = slices[0u];
        if (_e674 <= _e676) {
            local_17 = 0i;
        } else {
            let _e678 = range;
            let _e680 = slices[0u];
            let _e684 = slices[1u];
            local_17 = i32(floor((log((_e678 / _e680)) * _e684)));
        }
        let _e688 = local_17;
        slice = _e688;
        let _e689 = slice;
        let _e691 = grid_3[2u];
        if (_e689 < i32(_e691)) {
            let _e694 = slice;
            let _e696 = grid_3[1u];
            let _e700 = tile_2[1u];
            let _e703 = grid_3[0u];
            let _e707 = tile_2[0u];
            cluster = ((((_e694 * i32(_e696)) + _e700) * i32(_e703)) + _e707);
            let _e710 = grid_3[3u];
            let _e712 = cluster;
            param_131 = (i32(_e710) + (_e712 / 2i));
            let _e715 = lightTexel_u0028_i1_u003b((&param_131));
            ranges = _e715;
            let _e716 = cluster;
            if ((_e716 & 1i) == 0i) {
                let _e719 = ranges;
                local_18 = _e719.xy;
            } else {
                let _e721 = ranges;
                local_18 = _e721.zw;
            }
            let _e723 = local_18;
            entry = _e723;
            let _e725 = entry[0u];
            first_1 = i32(_e725);
            let _e728 = entry[1u];
            count_3 = i32(_e728);
        }
    }
    k_4 = 0i;
    loop {
        let _e730 = k_4;
        let _e731 = count_3;
        if (_e730 < _e731) {
            let _e733 = first_1;
            let _e734 = k_4;
            item = (_e733 + _e734);
            let _e739 = unnamed.localLights[2i][2u];
            let _e741 = item;
            param_132 = (i32(_e739) + (_e741 / 4i));
            let _e744 = lightTexel_u0028_i1_u003b((&param_132));
            let _e745 = item;
            let _e746 = (_e745 & 3i);
            i_6 = i32(select(select(select(_e744[0i], _e744[1i], (1i == _e746)), _e744[2i], (2i == _e746)), _e744[3i], (3i == _e746)));
            let _e762 = i_6;
            offset_1 = (4i * _e762);
            let _e764 = offset_1;
            param_133 = _e764;
            let _e765 = lightTexel_u0028_i1_u003b((&param_133));
            source = _e765;
            let _e766 = offset_1;
            param_134 = (_e766 + 1i);
            let _e768 = lightTexel_u0028_i1_u003b((&param_134));
            intensity_1 = _e768;
            let _e769 = intensity_1;
            if !(any((_e769.xyz > vec3<f32>(0f, 0f, 0f)))) {
                continue;
            }
            let _e774 = source;
            let _e776 = world_1;
            delta = (_e774.xyz - _e776);
            let _e778 = delta;
            let _e779 = delta;
            d2_ = dot(_e778, _e779);
            let _e782 = source[3u];
            let _e784 = source[3u];
            r2_ = (_e782 * _e784);
            let _e786 = d2_;
            let _e788 = d2_;
            let _e789 = r2_;
            if ((_e786 <= 0.00000000000000000001f) || (_e788 >= _e789)) {
                continue;
            }
            let _e792 = delta;
            let _e793 = d2_;
            toward = (_e792 * inverseSqrt(_e793));
            let _e796 = n_12;
            let _e797 = toward;
            if (dot(_e796, _e797) <= 0f) {
                continue;
            }
            let _e800 = d2_;
            let _e801 = r2_;
            ratio = (_e800 / _e801);
            let _e803 = ratio;
            let _e804 = ratio;
            cutoff = max(0f, (1f - (_e803 * _e804)));
            let _e808 = cutoff;
            let _e809 = cutoff;
            let _e811 = d2_;
            attenuation = ((_e808 * _e809) / max(_e811, 0.0001f));
            let _e815 = intensity_1[3u];
            spot_1 = (_e815 > 0.5f);
            let _e817 = offset_1;
            param_135 = (_e817 + 2i);
            let _e819 = lightTexel_u0028_i1_u003b((&param_135));
            cone = _e819;
            let _e820 = offset_1;
            param_136 = (_e820 + 3i);
            let _e822 = lightTexel_u0028_i1_u003b((&param_136));
            settings_1 = _e822;
            let _e823 = spot_1;
            if _e823 {
                let _e824 = cone;
                let _e826 = toward;
                angle = dot(_e824.xyz, -(_e826));
                let _e829 = angle;
                let _e831 = cone[3u];
                if (_e829 <= _e831) {
                    continue;
                }
                let _e834 = settings_1[0u];
                let _e836 = cone[3u];
                if (_e834 > _e836) {
                    let _e839 = cone[3u];
                    let _e841 = settings_1[0u];
                    let _e842 = angle;
                    let _e844 = attenuation;
                    attenuation = (_e844 * smoothstep(_e839, _e841, _e842));
                }
            }
            let _e847 = settings_1[1u];
            if (_e847 > 0.5f) {
                let _e850 = settings_1[1u];
                let _e853 = d2_;
                param_137 = (i32(_e850) - 1i);
                let _e855 = spot_1;
                param_138 = _e855;
                let _e856 = source;
                param_139 = _e856.xyz;
                let _e858 = toward;
                param_140 = _e858;
                param_141 = sqrt(_e853);
                let _e860 = cone[3u];
                param_142 = _e860;
                let _e861 = localVisibility_u0028_i1_u003b_b1_u003b_vf3_u003b_vf3_u003b_f1_u003b_f1_u003b((&param_137), (&param_138), (&param_139), (&param_140), (&param_141), (&param_142));
                let _e862 = attenuation;
                attenuation = (_e862 * _e861);
            }
            let _e864 = shadedBase;
            param_143 = _e864;
            let _e865 = metallic_4;
            param_144 = _e865;
            let _e866 = roughness_6;
            param_145 = _e866;
            let _e867 = n_12;
            param_146 = _e867;
            let _e868 = v_7;
            param_147 = _e868;
            let _e869 = toward;
            param_148 = _e869;
            let _e870 = directBrdf_u0028_vf3_u003b_f1_u003b_f1_u003b_vf3_u003b_vf3_u003b_vf3_u003b((&param_143), (&param_144), (&param_145), (&param_146), (&param_147), (&param_148));
            let _e871 = intensity_1;
            let _e874 = attenuation;
            let _e877 = direct_1;
            direct_1 = (_e877 + ((_e870 * _e871.xyz) * (_e874 / 3.1415927f)));
            continue;
        } else {
            break;
        }
        continuing {
            let _e879 = k_4;
            k_4 = (_e879 + 1i);
        }
    }
    let _e881 = shadedBase;
    param_149 = _e881;
    let _e882 = metallic_4;
    param_150 = _e882;
    let _e883 = roughness_6;
    param_151 = _e883;
    let _e884 = ao_3;
    param_152 = _e884;
    let _e885 = n_12;
    param_153 = _e885;
    let _e886 = v_7;
    param_154 = _e886;
    let _e887 = indirectLight_u0028_vf3_u003b_f1_u003b_f1_u003b_f1_u003b_vf3_u003b_vf3_u003b_vf3_u003b((&param_149), (&param_150), (&param_151), (&param_152), (&param_153), (&param_154), (&param_155));
    let _e888 = param_155;
    reflection_2 = _e888;
    ambient_1 = _e887;
    let _e889 = shadedBase;
    param_156 = _e889;
    let _e890 = metallic_4;
    param_157 = _e890;
    let _e891 = ao_3;
    param_158 = _e891;
    let _e892 = n_12;
    param_159 = _e892;
    let _e893 = lightningLight_u0028_vf3_u003b_f1_u003b_f1_u003b_vf3_u003b((&param_156), (&param_157), (&param_158), (&param_159));
    flash_1 = _e893;
    let _e894 = debugView_u0028_();
    view_1 = _e894;
    let _e895 = view_1;
    if (_e895 != 0i) {
        let _e897 = direct_1;
        let _e898 = flash_1;
        let _e901 = sun_1[3u];
        let _e903 = ambient_1;
        let _e904 = reflection_2;
        let _e907 = sun_1[3u];
        let _e909 = reflection_2;
        let _e911 = sun_1[3u];
        let _e913 = view_1;
        param_160 = _e913;
        let _e914 = base_5;
        param_161 = _e914.xyz;
        let _e916 = n_12;
        param_162 = _e916;
        let _e917 = roughness_6;
        param_163 = _e917;
        param_164 = ((_e897 + _e898) * _e901);
        param_165 = ((_e903 - _e904) * _e907);
        param_166 = (_e909 * _e911);
        let _e918 = shadow_1;
        param_167 = _e918;
        let _e919 = debugPixel_u0028_i1_u003b_vf3_u003b_vf3_u003b_f1_u003b_vf3_u003b_vf3_u003b_vf3_u003b_f1_u003b((&param_160), (&param_161), (&param_162), (&param_163), (&param_164), (&param_165), (&param_166), (&param_167));
        return _e919;
    }
    let _e920 = flash_1;
    let _e921 = ambient_1;
    ambient_1 = (_e921 + _e920);
    let _e923 = direct_1;
    let _e924 = ambient_1;
    let _e926 = emission;
    param_168 = ((_e923 + _e924) + _e926);
    let _e928 = applyHaze_u0028_vf3_u003b((&param_168));
    let _e930 = sun_1[3u];
    radiance = (_e928 * _e930);
    let _e933 = surfaceMode_1[1u];
    if (_e933 > 0.5f) {
        let _e935 = radiance;
        let _e938 = clamp(_e935, vec3(0f), vec3(65504f));
        let _e940 = base_5[3u];
        return vec4<f32>(_e938.x, _e938.y, _e938.z, _e940);
    }
    let _e945 = radiance;
    param_169 = _e945;
    let _e946 = linearToSrgb_u0028_vf3_u003b((&param_169));
    let _e948 = base_5[3u];
    return vec4<f32>(_e946.x, _e946.y, _e946.z, _e948);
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
    var phi_5214_: bool;

    let _e426 = surfaceMode_1[0u];
    kind = _e426;
    let _e427 = kind;
    if (_e427 == 8f) {
        let _e429 = physicalColor_u0028_();
        pixel = _e429;
        let _e430 = debugView_u0028_();
        if (_e430 == 0i) {
            let _e432 = softEdge_u0028_();
            let _e434 = pixel[3u];
            pixel[3u] = (_e434 * _e432);
        }
        return;
    }
    let _e437 = world_1;
    let _e438 = camera_1;
    path_1 = (_e437 - _e438.xyz);
    let _e441 = path_1;
    dist_1 = max(0.001f, length(_e441));
    let _e444 = path_1;
    let _e445 = dist_1;
    ray_1 = (_e444 / vec3(_e445));
    let _e448 = ray_1;
    let _e449 = sun_1;
    light_3 = max(0f, dot(_e448, _e449.xyz));
    let _e453 = screenPosition_1;
    let _e456 = screenPosition_1[2u];
    ndc_8 = (_e453.xy / vec2(_e456));
    let _e459 = debugView_u0028_();
    view_2 = _e459;
    let _e460 = kind;
    if (_e460 == 7f) {
        let _e462 = view_2;
        if (_e462 == 0i) {
            let _e464 = ray_1;
            param_170 = _e464;
            let _e465 = light_3;
            param_171 = _e465;
            let _e466 = sky_u0028_vf3_u003b_f1_u003b((&param_170), (&param_171));
            param_172 = _e466;
            let _e467 = ndc_8;
            param_173 = _e467;
            let _e468 = grade_u0028_vf3_u003b_vf2_u003b((&param_172), (&param_173));
            local_19 = vec4<f32>(_e468.x, _e468.y, _e468.z, 1f);
        } else {
            let _e473 = view_2;
            let _e475 = view_2;
            if ((_e473 == 5i) || (_e475 > 9i)) {
                let _e478 = view_2;
                param_174 = _e478;
                param_175 = vec3<f32>(0f, 0f, 0f);
                param_176 = vec3<f32>(0f, 0f, 0f);
                param_177 = 1f;
                param_178 = vec3<f32>(0f, 0f, 0f);
                param_179 = vec3<f32>(0f, 0f, 0f);
                param_180 = vec3<f32>(0f, 0f, 0f);
                param_181 = 1f;
                let _e479 = debugPixel_u0028_i1_u003b_vf3_u003b_vf3_u003b_f1_u003b_vf3_u003b_vf3_u003b_vf3_u003b_f1_u003b((&param_174), (&param_175), (&param_176), (&param_177), (&param_178), (&param_179), (&param_180), (&param_181));
                local_20 = _e479;
            } else {
                local_20 = vec4<f32>(0f, 0f, 0f, 1f);
            }
            let _e480 = local_20;
            local_19 = _e480;
        }
        let _e481 = local_19;
        pixel = _e481;
        return;
    }
    let _e482 = albedo_1;
    let _e483 = coord_1;
    let _e484 = textureSample(atlasTexture, atlasSampler, _e483);
    base_6 = (_e482 * _e484);
    let _e486 = surfaceNormal_1;
    n_13 = normalize(_e486);
    let _e488 = sun_1;
    let _e490 = ray_1;
    h_4 = normalize((_e488.xyz - _e490));
    let _e493 = base_6;
    rgb = _e493.xyz;
    let _e495 = world_1;
    let _e496 = dpdx(_e495);
    let _e497 = world_1;
    let _e498 = dpdy(_e497);
    let _e499 = n_13;
    param_182 = _e499;
    param_183 = _e496;
    param_184 = _e498;
    let _e500 = sunVisibility_u0028_vf3_u003b_vf3_u003b_vf3_u003b((&param_182), (&param_183), (&param_184));
    shadow_2 = _e500;
    let _e501 = n_13;
    let _e502 = sun_1;
    daylight = max(0f, dot(_e501, _e502.xyz));
    let _e506 = view_2;
    if (_e506 != 0i) {
        let _e509 = n_13[1u];
        skyTerm = mix(vec3<f32>(0.35f, 0.3f, 0.34f), vec3<f32>(0.67f, 0.774f, 0.924f), vec3((0.5f + (0.5f * _e509))));
        let _e514 = rgb;
        param_185 = _e514;
        let _e515 = srgbToLinear_u0028_vf3_u003b((&param_185));
        let _e516 = rgb;
        let _e518 = daylight;
        let _e520 = shadow_2;
        param_186 = clamp((((_e516 * vec3<f32>(1.04f, 0.66f, 0.314f)) * _e518) * _e520), vec3(0f), vec3(1f));
        let _e525 = srgbToLinear_u0028_vf3_u003b((&param_186));
        let _e526 = rgb;
        let _e527 = skyTerm;
        param_187 = clamp((_e526 * _e527), vec3(0f), vec3(1f));
        let _e532 = srgbToLinear_u0028_vf3_u003b((&param_187));
        let _e533 = view_2;
        param_188 = _e533;
        param_189 = _e515;
        let _e534 = n_13;
        param_190 = _e534;
        param_191 = 1f;
        param_192 = _e525;
        param_193 = _e532;
        param_194 = vec3<f32>(0f, 0f, 0f);
        let _e535 = shadow_2;
        param_195 = _e535;
        let _e536 = debugPixel_u0028_i1_u003b_vf3_u003b_vf3_u003b_f1_u003b_vf3_u003b_vf3_u003b_vf3_u003b_f1_u003b((&param_188), (&param_189), (&param_190), (&param_191), (&param_192), (&param_193), (&param_194), (&param_195));
        pixel = _e536;
        return;
    }
    let _e538 = camera_1[3u];
    time_3 = _e538;
    let _e539 = world_1;
    let _e542 = world_1[1u];
    plane_1 = (_e539.xz + (vec2<f32>(0.371f, 1.033f) * _e542));
    let _e545 = plane_1;
    param_196 = floor((_e545 * 24f));
    let _e548 = hash21_u0028_vf2_u003b((&param_196));
    detail = (_e548 - 0.5f);
    let _e550 = plane_1;
    param_197 = (_e550 * 2.4f);
    let _e552 = noise2_u0028_vf2_u003b((&param_197));
    mottling = (_e552 - 0.5f);
    let _e554 = detail;
    let _e557 = mottling;
    local_21 = ((1f + (0.094f * _e554)) + (0.115f * _e557));
    let _e560 = world_1;
    let _e561 = pointSource_1;
    flashDist = length((_e560 - _e561.xyz));
    let _e566 = pointSource_1[3u];
    let _e567 = flashDist;
    let _e568 = flashDist;
    heat = (_e566 / (1f + ((_e567 * _e568) * 0.11f)));
    let _e573 = kind;
    if (_e573 == 2f) {
        let _e575 = world_1;
        p_13 = _e575.xz;
        let _e577 = p_13;
        let _e579 = time_3;
        let _e581 = time_3;
        param_198 = ((_e577 * vec2<f32>(1.9f, 9f)) + vec2<f32>((_e579 * 0.55f), (_e581 * 0.87f)));
        let _e585 = noise2_u0028_vf2_u003b((&param_198));
        wave_1 = _e585;
        let _e587 = p_13[1u];
        let _e590 = p_13[0u];
        let _e593 = time_3;
        swell = sin((((_e587 * 5f) + (_e590 * 2.1f)) + (_e593 * 2.4f)));
        let _e597 = swell;
        let _e599 = wave_1;
        let _e603 = wave_1;
        let _e606 = swell;
        wn = normalize(vec3<f32>(((0.07f * _e597) + (0.14f * (_e599 - 0.5f))), 1f, ((0.21f * (_e603 - 0.5f)) + (0.038f * _e606))));
        let _e611 = ray_1;
        let _e612 = wn;
        r_4 = reflect(_e611, _e612);
        let _e614 = wn;
        let _e615 = ray_1;
        fresnel = (0.14f + (0.78f * pow((1f - clamp(dot(_e614, -(_e615)), 0f, 1f)), 3f)));
        let _e623 = r_4;
        let _e624 = sun_1;
        glint = pow(max(dot(_e623, _e624.xyz), 0f), 138f);
        let _e629 = rgb;
        let _e630 = wave_1;
        let _e634 = fog_1;
        let _e637 = r_4[1u];
        let _e642 = fresnel;
        c_10 = mix((_e629 * (0.63f + (_e630 * 0.17f))), mix(_e634.xyz, vec3<f32>(0.25f, 0.49f, 0.61f), vec3(clamp((_e637 * 1.9f), 0f, 1f))), vec3(_e642));
        let _e645 = c_10;
        let _e646 = shadow_2;
        let _e650 = glint;
        let _e652 = light_3;
        let _e657 = shadow_2;
        c_10 = ((_e645 * (0.55f + (0.45f * _e646))) + ((vec3<f32>(1f, 0.725f, 0.386f) * ((_e650 * 2.1f) + (0.22f * pow(_e652, 9f)))) * _e657));
    } else {
        let _e660 = kind;
        if (_e660 == 3f) {
            let _e662 = rgb;
            c_10 = ((_e662 * 1.63f) + vec3<f32>(0.07f, 0.044f, 0.008f));
        } else {
            let _e665 = kind;
            if (_e665 == 5f) {
                let _e667 = rgb;
                let _e668 = shadow_2;
                let _e672 = heat;
                c_10 = ((_e667 * (0.76f + (0.24f * _e668))) + ((vec3<f32>(1f, 0.725f, 0.386f) * _e672) * 0.93f));
            } else {
                let _e676 = kind;
                if (_e676 == 6f) {
                    let _e678 = plane_1;
                    param_199 = (_e678 * vec2<f32>(3f, 29f));
                    let _e680 = noise2_u0028_vf2_u003b((&param_199));
                    let _e683 = local_21;
                    local_21 = (_e683 + (0.13f * (_e680 - 0.5f)));
                }
                let _e686 = n_13[1u];
                ambient_2 = mix(vec3<f32>(0.35f, 0.3f, 0.34f), vec3<f32>(0.67f, 0.774f, 0.924f), vec3((0.5f + (0.5f * _e686))));
                let _e692 = world_1[1u];
                let _e696 = ambient_2;
                ambient_2 = (_e696 * (0.84f + (0.16f * smoothstep(0f, 1.3f, _e692))));
                let _e698 = daylight;
                direct_2 = (vec3<f32>(1.04f, 0.66f, 0.314f) * _e698);
                let _e700 = kind;
                if (_e700 == 1f) {
                    let _e702 = light_3;
                    let _e705 = direct_2;
                    direct_2 = (_e705 + (vec3<f32>(0.35f, 0.25375f, 0.1351f) * pow(_e702, 3.5f)));
                    let _e707 = ambient_2;
                    ambient_2 = (_e707 * vec3<f32>(0.94f, 1.04f, 0.9f));
                }
                let _e709 = ray_1;
                let _e711 = n_13;
                let _e715 = dist_1;
                let _e719 = ambient_2;
                ambient_2 = (_e719 + ((vec3<f32>(0.122f, 0.114f, 0.106f) * max(dot(-(_e709), _e711), 0f)) * (1f - smoothstep(1f, 8f, _e715))));
                let _e721 = rgb;
                let _e722 = ambient_2;
                let _e723 = shadow_2;
                let _e724 = direct_2;
                let _e728 = local_21;
                c_10 = ((_e721 * (_e722 + (_e724 * _e723))) * _e728);
                let _e730 = kind;
                let _e731 = (_e730 == 4f);
                phi_5214_ = _e731;
                if _e731 {
                    let _e733 = n_13[1u];
                    phi_5214_ = (_e733 > 0.8f);
                }
                let _e736 = phi_5214_;
                if _e736 {
                    let _e737 = world_1;
                    param_200 = (_e737.xz * 0.54f);
                    let _e740 = noise2_u0028_vf2_u003b((&param_200));
                    let _e741 = mottling;
                    wet_1 = smoothstep(0.31f, 0.64f, (_e740 + (_e741 * 0.16f)));
                    let _e745 = n_13;
                    let _e746 = ray_1;
                    sheen = pow((1f - min(1f, abs(dot(_e745, _e746)))), 3f);
                    let _e752 = wet_1;
                    let _e755 = c_10;
                    c_10 = (_e755 * (1f - (0.23f * _e752)));
                    let _e757 = wet_1;
                    let _e759 = sheen;
                    let _e761 = detail;
                    let _e765 = c_10;
                    c_10 = (_e765 + (((vec3<f32>(0.23f, 0.273f, 0.292f) * _e757) * _e759) * (0.75f + (_e761 * 0.32f))));
                    let _e767 = shadow_2;
                    let _e769 = n_13;
                    let _e770 = h_4;
                    let _e772 = mottling;
                    let _e778 = wet_1;
                    let _e782 = c_10;
                    c_10 = (_e782 + (((vec3<f32>(1f, 0.725f, 0.386f) * _e767) * pow(max((dot(_e769, _e770) + (0.022f * _e772)), 0f), 74f)) * (0.1f + (0.64f * _e778))));
                }
                let _e784 = heat;
                let _e785 = rgb;
                let _e789 = c_10;
                c_10 = (_e789 + (((_e785 + vec3<f32>(0.22f, 0.22f, 0.22f)) * _e784) * vec3<f32>(1.45f, 0.57f, 0.12f)));
                let _e791 = shadow_2;
                let _e793 = ray_1;
                let _e794 = n_13;
                let _e801 = light_3;
                let _e803 = c_10;
                c_10 = (_e803 + (((vec3<f32>(0.26f, 0.146f, 0.07f) * _e791) * pow(max((1f - abs(dot(_e793, _e794))), 0f), 3f)) * _e801));
            }
        }
    }
    let _e806 = fog_1[3u];
    let _e808 = dist_1;
    let _e813 = world_1[1u];
    air_1 = (1f - exp(((-(_e806) * max(0f, (_e808 - 3f))) * (0.86f + (0.14f * clamp((1f - (_e813 * 0.05f)), 0f, 1f))))));
    let _e822 = light_3;
    param_201 = _e822;
    let _e823 = hazeColor_u0028_f1_u003b((&param_201));
    airColor_1 = _e823;
    let _e824 = c_10;
    let _e825 = airColor_1;
    let _e826 = air_1;
    c_10 = mix(_e824, _e825, vec3(_e826));
    let _e829 = light_3;
    let _e832 = light_3;
    let _e837 = air_1;
    let _e840 = c_10;
    c_10 = (_e840 + ((vec3<f32>(1f, 0.725f, 0.386f) * ((0.42f * pow(_e829, 38f)) + (0.29f * pow(_e832, 7f)))) * (_e837 + 0.055f)));
    let _e842 = c_10;
    param_202 = _e842;
    let _e843 = ndc_8;
    param_203 = _e843;
    let _e844 = grade_u0028_vf3_u003b_vf2_u003b((&param_202), (&param_203));
    let _e846 = base_6[3u];
    let _e847 = softEdge_u0028_();
    pixel = vec4<f32>(_e844.x, _e844.y, _e844.z, (_e846 * _e847));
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
