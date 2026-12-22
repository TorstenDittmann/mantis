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

struct MantisDraw {
    drawViewProjection: mat4x4<f32>,
    drawLightProjection: mat4x4<f32>,
    camera: vec4<f32>,
    sun: vec4<f32>,
    drawFlash: vec4<f32>,
    fog: vec4<f32>,
    drawMaterial: vec4<f32>,
    baseFactor: vec4<f32>,
    emissionNormal: vec4<f32>,
    drawFactors: vec4<f32>,
    drawRegion: vec4<f32>,
    drawTransmission: vec4<f32>,
    pixelToNdc: vec4<f32>,
    drawThin: vec4<f32>,
}

@id(1) override NO_CONTACT_SHADOWS: bool = false;
@id(2) override NO_CLOUD_SHADOWS: bool = false;
@id(0) override NO_CASCADES: bool = false;
@id(3) override NO_WEATHER: bool = false;
@id(9) override NO_DEBUG_VIEWS: bool = false;
@id(5) override NO_SCREEN_REFLECTIONS: bool = false;
@id(6) override NO_SCREEN_OCCLUSION: bool = false;
@id(10) override NO_BAKED_LIGHT: bool = false;
@id(7) override NO_PROBES: bool = false;
@id(4) override NO_LOCAL_LIGHTS: bool = false;
@id(8) override NO_TRANSMISSION: bool = false;

var<private> snowCover: f32;
@group(2) @binding(2)
var shadowMapTexture: texture_2d<f32>;
@group(2) @binding(3)
var shadowMapSampler: sampler;
@group(3) @binding(0)
var<uniform> unnamed: LocalLighting;
@group(1) @binding(0)
var<uniform> unnamed_1: MantisDraw;
@group(2) @binding(10)
var sceneDepthTexture: texture_2d<f32>;
@group(2) @binding(11)
var sceneDepthSampler: sampler;
var<private> gl_FragCoord_1: vec4<f32>;
var<private> screenPosition: vec4<f32>;
var<private> world_1: vec3<f32>;
var<private> surfaceNormal_1: vec3<f32>;
@group(2) @binding(8)
var localLightDataTexture: texture_2d<f32>;
@group(2) @binding(9)
var localLightDataSampler: sampler;
@group(2) @binding(4)
var localShadowMapTexture: texture_2d<f32>;
@group(2) @binding(5)
var localShadowMapSampler: sampler;
var<private> surfaceMode: vec4<f32>;
var<private> coord_1: vec2<f32>;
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
var<private> lightmapCoord_1: vec3<f32>;
var<private> albedo_1: vec4<f32>;
var<private> metalRoughOcclusion: vec4<f32>;
var<private> mapRegion: vec4<f32>;
@group(2) @binding(0)
var atlasTexture: texture_2d<f32>;
@group(2) @binding(1)
var atlasSampler: sampler;
var<private> pixel: vec4<f32>;

fn hazeGlow_u0028_f1_u003b(light: ptr<function, f32>) -> vec3<f32> {
    let _e384 = unnamed.hazeColors[1i];
    let _e386 = (*light);
    let _e389 = (*light);
    return (_e384.xyz * ((0.42f * pow(_e386, 38f)) + (0.29f * pow(_e389, 7f))));
}

fn hazeColor_u0028_f1_u003b(light_1: ptr<function, f32>) -> vec3<f32> {
    var away: f32;
    var local: f32;

    let _e385 = unnamed_1.sun;
    let _e388 = unnamed_1.sun;
    if (dot(_e385.xyz, _e388.xyz) > 0.00000000000000000001f) {
        let _e392 = (*light_1);
        local = (0.74f * (1f - pow(_e392, 4f)));
    } else {
        local = 0f;
    }
    let _e396 = local;
    away = _e396;
    let _e398 = unnamed_1.fog;
    let _e402 = unnamed.hazeColors[0i];
    let _e404 = away;
    return mix(_e398.xyz, _e402.xyz, vec3(_e404));
}

fn hash21_u0028_vf2_u003b(p: ptr<function, vec2<f32>>) -> f32 {
    var a: vec3<f32>;

    let _e383 = (*p);
    a = fract((_e383.xyx * vec3<f32>(0.1031f, 0.103f, 0.0973f)));
    let _e387 = a;
    let _e388 = a;
    let _e393 = a;
    a = (_e393 + vec3(dot(_e387, (_e388.yzx + vec3(33.33f)))));
    let _e397 = a[0u];
    let _e399 = a[1u];
    let _e402 = a[2u];
    return fract(((_e397 + _e399) * _e402));
}

fn noise2_u0028_vf2_u003b(p_1: ptr<function, vec2<f32>>) -> f32 {
    var q: vec2<f32>;
    var f: vec2<f32>;
    var param: vec2<f32>;
    var param_1: vec2<f32>;
    var param_2: vec2<f32>;
    var param_3: vec2<f32>;

    let _e388 = (*p_1);
    q = floor(_e388);
    let _e390 = (*p_1);
    f = fract(_e390);
    let _e392 = f;
    let _e393 = f;
    let _e395 = f;
    f = ((_e392 * _e393) * (vec2(3f) - (_e395 * 2f)));
    let _e400 = q;
    param = _e400;
    let _e401 = hash21_u0028_vf2_u003b((&param));
    let _e402 = q;
    param_1 = (_e402 + vec2<f32>(1f, 0f));
    let _e404 = hash21_u0028_vf2_u003b((&param_1));
    let _e406 = f[0u];
    let _e408 = q;
    param_2 = (_e408 + vec2<f32>(0f, 1f));
    let _e410 = hash21_u0028_vf2_u003b((&param_2));
    let _e411 = q;
    param_3 = (_e411 + vec2<f32>(1f, 1f));
    let _e413 = hash21_u0028_vf2_u003b((&param_3));
    let _e415 = f[0u];
    let _e418 = f[1u];
    return mix(mix(_e401, _e404, _e406), mix(_e410, _e413, _e415), _e418);
}

fn srgbToLinear_u0028_vf3_u003b(c: ptr<function, vec3<f32>>) -> vec3<f32> {
    let _e382 = (*c);
    let _e388 = (*c);
    let _e391 = (*c);
    return select(pow(((_e382 + vec3(0.055f)) / vec3(1.055f)), vec3<f32>(2.4f, 2.4f, 2.4f)), (_e388 / vec3(12.92f)), (_e391 <= vec3<f32>(0.04045f, 0.04045f, 0.04045f)));
}

fn contactShadow_u0028_vf3_u003b_vf3_u003b_vf3_u003b_vf3_u003b_vf3_u003b_vf2_u003b(p_2: ptr<function, vec3<f32>>, n: ptr<function, vec3<f32>>, l: ptr<function, vec3<f32>>, dpdx_: ptr<function, vec3<f32>>, dpdy_: ptr<function, vec3<f32>>, depthSlope: ptr<function, vec2<f32>>) -> f32 {
    var reach: f32;
    var size: vec2<f32>;
    var origin: vec4<f32>;
    var delta: vec4<f32>;
    var end: vec4<f32>;
    var screen: vec2<f32>;
    var pixels: f32;
    var weight: f32;
    var plane: vec3<f32>;
    var area: f32;
    var local_1: vec3<f32>;
    var clearance: f32;
    var start: vec4<f32>;
    var k: i32;
    var t: f32;
    var clip: vec4<f32>;
    var ndc: vec3<f32>;
    var uv: vec2<f32>;
    var center: vec2<f32>;
    var d: f32;
    var offset: vec2<f32>;
    var expected: f32;
    var hit: vec4<f32>;
    var q_1: vec3<f32>;
    var gap: f32;
    var phi_1336_: bool;
    var phi_1382_: bool;
    var phi_1514_: bool;
    var phi_1521_: bool;

    let _e414 = unnamed.cascadeSettings[2u];
    reach = _e414;
    let _e415 = reach;
    let _e417 = (NO_CONTACT_SHADOWS || (_e415 <= 0f));
    phi_1336_ = _e417;
    if !(_e417) {
        let _e419 = (*n);
        let _e420 = (*l);
        phi_1336_ = (dot(_e419, _e420) <= 0f);
    }
    let _e424 = phi_1336_;
    if _e424 {
        return 1f;
    }
    let _e425 = textureDimensions(sceneDepthTexture, 0i);
    size = vec2<f32>(vec2<i32>(_e425));
    let _e429 = unnamed.cameraViewProjection;
    let _e430 = (*p_2);
    origin = (_e429 * vec4<f32>(_e430.x, _e430.y, _e430.z, 1f));
    let _e437 = unnamed.cameraViewProjection;
    let _e438 = (*l);
    let _e439 = reach;
    let _e440 = (_e438 * _e439);
    delta = (_e437 * vec4<f32>(_e440.x, _e440.y, _e440.z, 0f));
    let _e446 = origin;
    let _e447 = delta;
    end = (_e446 + _e447);
    let _e450 = origin[3u];
    let _e451 = (_e450 <= 0f);
    phi_1382_ = _e451;
    if !(_e451) {
        let _e454 = end[3u];
        phi_1382_ = (_e454 <= 0f);
    }
    let _e457 = phi_1382_;
    if _e457 {
        return 1f;
    }
    let _e458 = origin;
    let _e461 = origin[3u];
    screen = (_e458.xy / vec2(_e461));
    let _e464 = end;
    let _e467 = end[3u];
    let _e470 = screen;
    let _e472 = size;
    pixels = length((((_e464.xy / vec2(_e467)) - _e470) * (_e472 * 0.5f)));
    let _e476 = pixels;
    if (_e476 <= 1f) {
        return 1f;
    }
    let _e478 = pixels;
    weight = smoothstep(1f, 4f, _e478);
    let _e480 = (*dpdx_);
    let _e481 = (*dpdy_);
    plane = cross(_e480, _e481);
    let _e483 = plane;
    let _e484 = plane;
    area = dot(_e483, _e484);
    let _e486 = area;
    if (_e486 > 0.00000000000000000001f) {
        let _e488 = plane;
        let _e489 = area;
        local_1 = (_e488 * inverseSqrt(_e489));
    } else {
        let _e492 = (*n);
        local_1 = _e492;
    }
    let _e493 = local_1;
    plane = _e493;
    let _e494 = plane;
    let _e495 = (*l);
    if (dot(_e494, _e495) < 0f) {
        let _e498 = plane;
        plane = -(_e498);
    }
    let _e500 = reach;
    let _e502 = (*dpdx_);
    let _e504 = (*dpdy_);
    clearance = max((0.01f * _e500), (0.1f * min(length(_e502), length(_e504))));
    let _e509 = origin;
    let _e511 = unnamed.cameraViewProjection;
    let _e512 = plane;
    let _e513 = reach;
    let _e515 = (_e512 * (0.02f * _e513));
    start = (_e509 + (_e511 * vec4<f32>(_e515.x, _e515.y, _e515.z, 0f)));
    k = 1i;
    loop {
        let _e522 = k;
        if (_e522 <= 8i) {
            let _e524 = k;
            t = (f32(_e524) / 8f);
            let _e527 = start;
            let _e528 = delta;
            let _e529 = t;
            clip = (_e527 + (_e528 * _e529));
            let _e533 = clip[3u];
            if (_e533 <= 0f) {
                break;
            }
            let _e535 = clip;
            let _e538 = clip[3u];
            ndc = (_e535.xyz / vec3(_e538));
            let _e541 = ndc;
            let _e545 = any((abs(_e541.xy) > vec2<f32>(1f, 1f)));
            phi_1514_ = _e545;
            if !(_e545) {
                let _e548 = ndc[2u];
                phi_1514_ = (_e548 < 0f);
            }
            let _e551 = phi_1514_;
            phi_1521_ = _e551;
            if !(_e551) {
                let _e554 = ndc[2u];
                phi_1521_ = (_e554 > 1f);
            }
            let _e557 = phi_1521_;
            if _e557 {
                break;
            }
            let _e558 = ndc;
            let _e563 = size;
            let _e565 = size;
            let _e572 = size;
            uv = ((floor(clamp((((_e558.xy * 0.5f) + vec2(0.5f)) * _e563), vec2<f32>(0f, 0f), (_e565 - vec2(1f)))) + vec2(0.5f)) / _e572);
            let _e574 = uv;
            center = ((_e574 * 2f) - vec2(1f));
            let _e579 = uv[1u];
            uv[1u] = (1f - _e579);
            let _e582 = uv;
            let _e583 = textureSampleLevel(sceneDepthTexture, sceneDepthSampler, _e582, 0f);
            d = _e583.x;
            let _e585 = d;
            let _e587 = ndc[2u];
            if (_e585 >= _e587) {
                continue;
            }
            let _e589 = uv;
            let _e590 = size;
            let _e592 = gl_FragCoord_1;
            offset = ((_e589 * _e590) - _e592.xy);
            let _e596 = gl_FragCoord_1[2u];
            let _e597 = (*depthSlope);
            let _e598 = offset;
            expected = (_e596 + dot(_e597, _e598));
            let _e601 = d;
            let _e602 = expected;
            let _e606 = offset[0u];
            let _e610 = offset[1u];
            if (abs((_e601 - _e602)) <= (0.0000004f * ((1f + abs(_e606)) + abs(_e610)))) {
                continue;
            }
            let _e616 = unnamed.cameraInverse;
            let _e617 = center;
            let _e618 = d;
            hit = (_e616 * vec4<f32>(_e617.x, _e617.y, _e618, 1f));
            let _e624 = hit[3u];
            let _e625 = hit;
            let _e628 = (_e625.xyz / vec3(_e624));
            hit[0u] = _e628.x;
            hit[1u] = _e628.y;
            hit[2u] = _e628.z;
            let _e635 = hit;
            let _e637 = (*p_2);
            let _e639 = plane;
            let _e641 = clearance;
            if (dot((_e635.xyz - _e637), _e639) <= _e641) {
                continue;
            }
            let _e643 = (*p_2);
            let _e644 = plane;
            let _e646 = (*l);
            let _e647 = t;
            let _e650 = reach;
            q_1 = (_e643 + (((_e644 * 0.02f) + (_e646 * _e647)) * _e650));
            let _e654 = unnamed_1.camera;
            let _e656 = q_1;
            let _e659 = unnamed_1.camera;
            let _e661 = hit;
            gap = (distance(_e654.xyz, _e656) - distance(_e659.xyz, _e661.xyz));
            let _e665 = gap;
            let _e666 = reach;
            let _e669 = gap;
            let _e670 = reach;
            if ((_e665 > (0.01f * _e666)) && (_e669 < _e670)) {
                let _e673 = k;
                let _e677 = weight;
                return mix(1f, (f32((_e673 - 1i)) / 8f), _e677);
            }
            continue;
        } else {
            break;
        }
        continuing {
            let _e679 = k;
            k = (_e679 + 1i);
        }
    }
    return 1f;
}

fn cascadeVisibility_u0028_i1_u003b_vf3_u003b_vf3_u003b_vf3_u003b_vf3_u003b(i: ptr<function, i32>, p_3: ptr<function, vec3<f32>>, n_1: ptr<function, vec3<f32>>, dpdx_1: ptr<function, vec3<f32>>, dpdy_1: ptr<function, vec3<f32>>) -> f32 {
    var texel: f32;
    var count: f32;
    var size_1: f32;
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
    var local_2: vec2<f32>;
    var limit: f32;
    var z: f32;
    var lo: vec2<f32>;
    var hi: vec2<f32>;
    var v: f32;
    var offset_1: vec2<f32>;
    var q_2: vec2<f32>;
    var plane_1: f32;
    var offset_2: vec2<f32>;
    var q_3: vec2<f32>;
    var plane_2: f32;
    var offset_3: vec2<f32>;
    var q_4: vec2<f32>;
    var plane_3: f32;
    var offset_4: vec2<f32>;
    var q_5: vec2<f32>;
    var plane_4: f32;
    var offset_5: vec2<f32>;
    var q_6: vec2<f32>;
    var plane_5: f32;
    var offset_6: vec2<f32>;
    var q_7: vec2<f32>;
    var plane_6: f32;
    var offset_7: vec2<f32>;
    var q_8: vec2<f32>;
    var plane_7: f32;
    var offset_8: vec2<f32>;
    var q_9: vec2<f32>;
    var plane_8: f32;
    var offset_9: vec2<f32>;
    var q_10: vec2<f32>;
    var plane_9: f32;
    var offset_10: vec2<f32>;
    var q_11: vec2<f32>;
    var plane_10: f32;
    var offset_11: vec2<f32>;
    var q_12: vec2<f32>;
    var plane_11: f32;
    var offset_12: vec2<f32>;
    var q_13: vec2<f32>;
    var plane_12: f32;

    let _e441 = (*i);
    let _e444 = unnamed.cascadeTexels[_e441];
    texel = _e444;
    let _e447 = unnamed.cascadeView[3u];
    count = _e447;
    let _e448 = textureDimensions(shadowMapTexture, 0i);
    size_1 = f32(vec2<i32>(_e448).y);
    let _e454 = unnamed.cascadeSettings[1u];
    let _e455 = texel;
    let _e456 = size_1;
    let _e459 = size_1;
    radius = max((_e454 / (_e455 * _e456)), (1.5f / _e459));
    let _e462 = (*i);
    let _e465 = unnamed.cascadeMatrices[_e462];
    m = _e465;
    let _e466 = m;
    let _e467 = (*p_3);
    let _e468 = (*n_1);
    let _e469 = texel;
    let _e472 = (_e467 + (_e468 * (1.4f * _e469)));
    c_1 = (_e466 * vec4<f32>(_e472.x, _e472.y, _e472.z, 1f));
    let _e478 = m;
    let _e479 = (*dpdx_1);
    ex = (_e478 * vec4<f32>(_e479.x, _e479.y, _e479.z, 0f)).xyz;
    let _e486 = m;
    let _e487 = (*dpdy_1);
    ey = (_e486 * vec4<f32>(_e487.x, _e487.y, _e487.z, 0f)).xyz;
    let _e494 = ex;
    ux = (_e494.xy * 0.5f);
    let _e497 = ey;
    uy = (_e497.xy * 0.5f);
    let _e500 = c_1;
    uv_1 = ((_e500.xy * 0.5f) + vec2(0.5f));
    let _e506 = uv_1[1u];
    uv_1[1u] = (1f - _e506);
    let _e510 = ux[1u];
    ux[1u] = -(_e510);
    let _e514 = uy[1u];
    uy[1u] = -(_e514);
    let _e518 = ux[0u];
    let _e520 = uy[1u];
    let _e523 = ux[1u];
    let _e525 = uy[0u];
    det = ((_e518 * _e520) - (_e523 * _e525));
    let _e528 = det;
    if (abs(_e528) > 0.00000000000001f) {
        let _e532 = ex[2u];
        let _e534 = uy[1u];
        let _e537 = ey[2u];
        let _e539 = ux[1u];
        let _e543 = ey[2u];
        let _e545 = ux[0u];
        let _e548 = ex[2u];
        let _e550 = uy[0u];
        let _e554 = det;
        local_2 = (vec2<f32>(((_e532 * _e534) - (_e537 * _e539)), ((_e543 * _e545) - (_e548 * _e550))) / vec2(_e554));
    } else {
        local_2 = vec2<f32>(0f, 0f);
    }
    let _e557 = local_2;
    slope = _e557;
    let _e558 = radius;
    let _e560 = texel;
    let _e562 = size_1;
    let _e564 = (*i);
    let _e567 = unnamed.cascadeDepths[_e564];
    limit = ((((4f * _e558) * _e560) * _e562) / _e567);
    let _e570 = c_1[2u];
    let _e571 = texel;
    let _e573 = (*i);
    let _e576 = unnamed.cascadeDepths[_e573];
    let _e579 = slope;
    let _e581 = size_1;
    let _e583 = limit;
    z = ((_e570 - ((0.6f * _e571) / _e576)) - min((length(_e579) / _e581), _e583));
    let _e586 = size_1;
    lo = vec2((0.5f / _e586));
    let _e589 = lo;
    hi = (vec2<f32>(1f, 1f) - _e589);
    v = 0f;
    let _e591 = radius;
    offset_1 = (vec2<f32>(-0.326f, -0.406f) * _e591);
    let _e593 = uv_1;
    let _e594 = offset_1;
    let _e596 = lo;
    let _e597 = hi;
    q_2 = clamp((_e593 + _e594), _e596, _e597);
    let _e599 = z;
    let _e600 = slope;
    let _e601 = offset_1;
    let _e603 = limit;
    let _e605 = limit;
    plane_1 = (_e599 + clamp(dot(_e600, _e601), -(_e603), _e605));
    let _e608 = plane_1;
    let _e609 = (*i);
    let _e612 = q_2[0u];
    let _e614 = count;
    let _e617 = q_2[1u];
    let _e619 = textureSampleLevel(shadowMapTexture, shadowMapSampler, vec2<f32>(((f32(_e609) + _e612) / _e614), _e617), 0f);
    let _e622 = v;
    v = (_e622 + step(_e608, _e619.x));
    let _e624 = radius;
    offset_2 = (vec2<f32>(-0.84f, -0.074f) * _e624);
    let _e626 = uv_1;
    let _e627 = offset_2;
    let _e629 = lo;
    let _e630 = hi;
    q_3 = clamp((_e626 + _e627), _e629, _e630);
    let _e632 = z;
    let _e633 = slope;
    let _e634 = offset_2;
    let _e636 = limit;
    let _e638 = limit;
    plane_2 = (_e632 + clamp(dot(_e633, _e634), -(_e636), _e638));
    let _e641 = plane_2;
    let _e642 = (*i);
    let _e645 = q_3[0u];
    let _e647 = count;
    let _e650 = q_3[1u];
    let _e652 = textureSampleLevel(shadowMapTexture, shadowMapSampler, vec2<f32>(((f32(_e642) + _e645) / _e647), _e650), 0f);
    let _e655 = v;
    v = (_e655 + step(_e641, _e652.x));
    let _e657 = radius;
    offset_3 = (vec2<f32>(-0.696f, 0.457f) * _e657);
    let _e659 = uv_1;
    let _e660 = offset_3;
    let _e662 = lo;
    let _e663 = hi;
    q_4 = clamp((_e659 + _e660), _e662, _e663);
    let _e665 = z;
    let _e666 = slope;
    let _e667 = offset_3;
    let _e669 = limit;
    let _e671 = limit;
    plane_3 = (_e665 + clamp(dot(_e666, _e667), -(_e669), _e671));
    let _e674 = plane_3;
    let _e675 = (*i);
    let _e678 = q_4[0u];
    let _e680 = count;
    let _e683 = q_4[1u];
    let _e685 = textureSampleLevel(shadowMapTexture, shadowMapSampler, vec2<f32>(((f32(_e675) + _e678) / _e680), _e683), 0f);
    let _e688 = v;
    v = (_e688 + step(_e674, _e685.x));
    let _e690 = radius;
    offset_4 = (vec2<f32>(-0.203f, 0.621f) * _e690);
    let _e692 = uv_1;
    let _e693 = offset_4;
    let _e695 = lo;
    let _e696 = hi;
    q_5 = clamp((_e692 + _e693), _e695, _e696);
    let _e698 = z;
    let _e699 = slope;
    let _e700 = offset_4;
    let _e702 = limit;
    let _e704 = limit;
    plane_4 = (_e698 + clamp(dot(_e699, _e700), -(_e702), _e704));
    let _e707 = plane_4;
    let _e708 = (*i);
    let _e711 = q_5[0u];
    let _e713 = count;
    let _e716 = q_5[1u];
    let _e718 = textureSampleLevel(shadowMapTexture, shadowMapSampler, vec2<f32>(((f32(_e708) + _e711) / _e713), _e716), 0f);
    let _e721 = v;
    v = (_e721 + step(_e707, _e718.x));
    let _e723 = radius;
    offset_5 = (vec2<f32>(0.962f, -0.195f) * _e723);
    let _e725 = uv_1;
    let _e726 = offset_5;
    let _e728 = lo;
    let _e729 = hi;
    q_6 = clamp((_e725 + _e726), _e728, _e729);
    let _e731 = z;
    let _e732 = slope;
    let _e733 = offset_5;
    let _e735 = limit;
    let _e737 = limit;
    plane_5 = (_e731 + clamp(dot(_e732, _e733), -(_e735), _e737));
    let _e740 = plane_5;
    let _e741 = (*i);
    let _e744 = q_6[0u];
    let _e746 = count;
    let _e749 = q_6[1u];
    let _e751 = textureSampleLevel(shadowMapTexture, shadowMapSampler, vec2<f32>(((f32(_e741) + _e744) / _e746), _e749), 0f);
    let _e754 = v;
    v = (_e754 + step(_e740, _e751.x));
    let _e756 = radius;
    offset_6 = (vec2<f32>(0.473f, -0.48f) * _e756);
    let _e758 = uv_1;
    let _e759 = offset_6;
    let _e761 = lo;
    let _e762 = hi;
    q_7 = clamp((_e758 + _e759), _e761, _e762);
    let _e764 = z;
    let _e765 = slope;
    let _e766 = offset_6;
    let _e768 = limit;
    let _e770 = limit;
    plane_6 = (_e764 + clamp(dot(_e765, _e766), -(_e768), _e770));
    let _e773 = plane_6;
    let _e774 = (*i);
    let _e777 = q_7[0u];
    let _e779 = count;
    let _e782 = q_7[1u];
    let _e784 = textureSampleLevel(shadowMapTexture, shadowMapSampler, vec2<f32>(((f32(_e774) + _e777) / _e779), _e782), 0f);
    let _e787 = v;
    v = (_e787 + step(_e773, _e784.x));
    let _e789 = radius;
    offset_7 = (vec2<f32>(0.519f, 0.767f) * _e789);
    let _e791 = uv_1;
    let _e792 = offset_7;
    let _e794 = lo;
    let _e795 = hi;
    q_8 = clamp((_e791 + _e792), _e794, _e795);
    let _e797 = z;
    let _e798 = slope;
    let _e799 = offset_7;
    let _e801 = limit;
    let _e803 = limit;
    plane_7 = (_e797 + clamp(dot(_e798, _e799), -(_e801), _e803));
    let _e806 = plane_7;
    let _e807 = (*i);
    let _e810 = q_8[0u];
    let _e812 = count;
    let _e815 = q_8[1u];
    let _e817 = textureSampleLevel(shadowMapTexture, shadowMapSampler, vec2<f32>(((f32(_e807) + _e810) / _e812), _e815), 0f);
    let _e820 = v;
    v = (_e820 + step(_e806, _e817.x));
    let _e822 = radius;
    offset_8 = (vec2<f32>(0.185f, -0.893f) * _e822);
    let _e824 = uv_1;
    let _e825 = offset_8;
    let _e827 = lo;
    let _e828 = hi;
    q_9 = clamp((_e824 + _e825), _e827, _e828);
    let _e830 = z;
    let _e831 = slope;
    let _e832 = offset_8;
    let _e834 = limit;
    let _e836 = limit;
    plane_8 = (_e830 + clamp(dot(_e831, _e832), -(_e834), _e836));
    let _e839 = plane_8;
    let _e840 = (*i);
    let _e843 = q_9[0u];
    let _e845 = count;
    let _e848 = q_9[1u];
    let _e850 = textureSampleLevel(shadowMapTexture, shadowMapSampler, vec2<f32>(((f32(_e840) + _e843) / _e845), _e848), 0f);
    let _e853 = v;
    v = (_e853 + step(_e839, _e850.x));
    let _e855 = radius;
    offset_9 = (vec2<f32>(0.507f, 0.064f) * _e855);
    let _e857 = uv_1;
    let _e858 = offset_9;
    let _e860 = lo;
    let _e861 = hi;
    q_10 = clamp((_e857 + _e858), _e860, _e861);
    let _e863 = z;
    let _e864 = slope;
    let _e865 = offset_9;
    let _e867 = limit;
    let _e869 = limit;
    plane_9 = (_e863 + clamp(dot(_e864, _e865), -(_e867), _e869));
    let _e872 = plane_9;
    let _e873 = (*i);
    let _e876 = q_10[0u];
    let _e878 = count;
    let _e881 = q_10[1u];
    let _e883 = textureSampleLevel(shadowMapTexture, shadowMapSampler, vec2<f32>(((f32(_e873) + _e876) / _e878), _e881), 0f);
    let _e886 = v;
    v = (_e886 + step(_e872, _e883.x));
    let _e888 = radius;
    offset_10 = (vec2<f32>(0.896f, 0.412f) * _e888);
    let _e890 = uv_1;
    let _e891 = offset_10;
    let _e893 = lo;
    let _e894 = hi;
    q_11 = clamp((_e890 + _e891), _e893, _e894);
    let _e896 = z;
    let _e897 = slope;
    let _e898 = offset_10;
    let _e900 = limit;
    let _e902 = limit;
    plane_10 = (_e896 + clamp(dot(_e897, _e898), -(_e900), _e902));
    let _e905 = plane_10;
    let _e906 = (*i);
    let _e909 = q_11[0u];
    let _e911 = count;
    let _e914 = q_11[1u];
    let _e916 = textureSampleLevel(shadowMapTexture, shadowMapSampler, vec2<f32>(((f32(_e906) + _e909) / _e911), _e914), 0f);
    let _e919 = v;
    v = (_e919 + step(_e905, _e916.x));
    let _e921 = radius;
    offset_11 = (vec2<f32>(-0.322f, -0.933f) * _e921);
    let _e923 = uv_1;
    let _e924 = offset_11;
    let _e926 = lo;
    let _e927 = hi;
    q_12 = clamp((_e923 + _e924), _e926, _e927);
    let _e929 = z;
    let _e930 = slope;
    let _e931 = offset_11;
    let _e933 = limit;
    let _e935 = limit;
    plane_11 = (_e929 + clamp(dot(_e930, _e931), -(_e933), _e935));
    let _e938 = plane_11;
    let _e939 = (*i);
    let _e942 = q_12[0u];
    let _e944 = count;
    let _e947 = q_12[1u];
    let _e949 = textureSampleLevel(shadowMapTexture, shadowMapSampler, vec2<f32>(((f32(_e939) + _e942) / _e944), _e947), 0f);
    let _e952 = v;
    v = (_e952 + step(_e938, _e949.x));
    let _e954 = radius;
    offset_12 = (vec2<f32>(-0.792f, -0.598f) * _e954);
    let _e956 = uv_1;
    let _e957 = offset_12;
    let _e959 = lo;
    let _e960 = hi;
    q_13 = clamp((_e956 + _e957), _e959, _e960);
    let _e962 = z;
    let _e963 = slope;
    let _e964 = offset_12;
    let _e966 = limit;
    let _e968 = limit;
    plane_12 = (_e962 + clamp(dot(_e963, _e964), -(_e966), _e968));
    let _e971 = plane_12;
    let _e972 = (*i);
    let _e975 = q_13[0u];
    let _e977 = count;
    let _e980 = q_13[1u];
    let _e982 = textureSampleLevel(shadowMapTexture, shadowMapSampler, vec2<f32>(((f32(_e972) + _e975) / _e977), _e980), 0f);
    let _e985 = v;
    v = (_e985 + step(_e971, _e982.x));
    let _e987 = v;
    return (_e987 / 12f);
}

fn cascadedVisibility_u0028_vf3_u003b_vf3_u003b_vf3_u003b_vf3_u003b(p_4: ptr<function, vec3<f32>>, n_2: ptr<function, vec3<f32>>, dpdx_2: ptr<function, vec3<f32>>, dpdy_2: ptr<function, vec3<f32>>) -> f32 {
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
    var local_3: f32;
    var local_4: f32;
    var param_9: i32;
    var param_10: vec3<f32>;
    var param_11: vec3<f32>;
    var param_12: vec3<f32>;
    var param_13: vec3<f32>;

    let _e405 = (*p_4);
    let _e407 = unnamed_1.camera;
    let _e411 = unnamed.cascadeView;
    depth = dot((_e405 - _e407.xyz), _e411.xyz);
    let _e416 = unnamed.cascadeView[3u];
    count_1 = i32(_e416);
    let _e420 = unnamed.cascadeSettings[3u];
    previous = _e420;
    i_1 = 0i;
    loop {
        let _e421 = i_1;
        if (_e421 < 4i) {
            let _e423 = i_1;
            let _e424 = count_1;
            if (_e423 >= _e424) {
                break;
            }
            let _e426 = i_1;
            let _e429 = unnamed.cascadeSplits[_e426];
            split = _e429;
            let _e430 = depth;
            let _e431 = split;
            if (_e430 <= _e431) {
                let _e433 = i_1;
                param_4 = _e433;
                let _e434 = (*p_4);
                param_5 = _e434;
                let _e435 = (*n_2);
                param_6 = _e435;
                let _e436 = (*dpdx_2);
                param_7 = _e436;
                let _e437 = (*dpdy_2);
                param_8 = _e437;
                let _e438 = cascadeVisibility_u0028_i1_u003b_vf3_u003b_vf3_u003b_vf3_u003b_vf3_u003b((&param_4), (&param_5), (&param_6), (&param_7), (&param_8));
                v_1 = _e438;
                let _e439 = split;
                let _e440 = previous;
                let _e444 = unnamed.cascadeSettings[0u];
                band = ((_e439 - _e440) * _e444);
                let _e446 = band;
                if (_e446 > 0f) {
                    let _e448 = split;
                    let _e449 = band;
                    let _e451 = split;
                    let _e452 = depth;
                    local_3 = smoothstep((_e448 - _e449), _e451, _e452);
                } else {
                    local_3 = 0f;
                }
                let _e454 = local_3;
                f_1 = _e454;
                let _e455 = f_1;
                if (_e455 > 0f) {
                    let _e457 = v_1;
                    let _e458 = i_1;
                    let _e460 = count_1;
                    if ((_e458 + 1i) < _e460) {
                        let _e462 = i_1;
                        param_9 = (_e462 + 1i);
                        let _e464 = (*p_4);
                        param_10 = _e464;
                        let _e465 = (*n_2);
                        param_11 = _e465;
                        let _e466 = (*dpdx_2);
                        param_12 = _e466;
                        let _e467 = (*dpdy_2);
                        param_13 = _e467;
                        let _e468 = cascadeVisibility_u0028_i1_u003b_vf3_u003b_vf3_u003b_vf3_u003b_vf3_u003b((&param_9), (&param_10), (&param_11), (&param_12), (&param_13));
                        local_4 = _e468;
                    } else {
                        local_4 = 1f;
                    }
                    let _e469 = local_4;
                    let _e470 = f_1;
                    v_1 = mix(_e457, _e469, _e470);
                }
                let _e472 = v_1;
                return _e472;
            }
            let _e473 = split;
            previous = _e473;
            continue;
        } else {
            break;
        }
        continuing {
            let _e474 = i_1;
            i_1 = (_e474 + 1i);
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
    var phi_383_: bool;
    var phi_390_: bool;

    let _e389 = (*p_5);
    let _e391 = (*p_5);
    edge = min(_e389.xy, (vec2(1f) - _e391.xy));
    let _e397 = edge[0u];
    let _e399 = edge[1u];
    fade = smoothstep(0f, 0.065f, min(_e397, _e399));
    let _e402 = fade;
    let _e403 = (_e402 == 0f);
    phi_383_ = _e403;
    if !(_e403) {
        let _e406 = (*p_5)[2u];
        phi_383_ = (_e406 < 0f);
    }
    let _e409 = phi_383_;
    phi_390_ = _e409;
    if !(_e409) {
        let _e412 = (*p_5)[2u];
        phi_390_ = (_e412 > 1f);
    }
    let _e415 = phi_390_;
    if _e415 {
        return 1f;
    }
    let _e416 = textureDimensions(shadowMapTexture, 0i);
    d_1 = (vec2(0.78f) / vec2<f32>(vec2<i32>(_e416)));
    let _e422 = (*p_5)[2u];
    z_1 = (_e422 - 0.00024f);
    let _e424 = z_1;
    let _e425 = (*p_5);
    let _e427 = textureSample(shadowMapTexture, shadowMapSampler, _e425.xy);
    v_2 = step(_e424, _e427.x);
    let _e430 = d_1;
    a_1 = (_e430 * vec2<f32>(0.53f, 1.23f));
    let _e432 = d_1;
    b = (_e432 * vec2<f32>(1.23f, -0.53f));
    let _e434 = z_1;
    let _e435 = (*p_5);
    let _e437 = a_1;
    let _e439 = textureSample(shadowMapTexture, shadowMapSampler, (_e435.xy + _e437));
    let _e442 = z_1;
    let _e443 = (*p_5);
    let _e445 = a_1;
    let _e447 = textureSample(shadowMapTexture, shadowMapSampler, (_e443.xy - _e445));
    let _e451 = v_2;
    v_2 = (_e451 + (step(_e434, _e439.x) + step(_e442, _e447.x)));
    let _e453 = z_1;
    let _e454 = (*p_5);
    let _e456 = b;
    let _e458 = textureSample(shadowMapTexture, shadowMapSampler, (_e454.xy + _e456));
    let _e461 = z_1;
    let _e462 = (*p_5);
    let _e464 = b;
    let _e466 = textureSample(shadowMapTexture, shadowMapSampler, (_e462.xy - _e464));
    let _e470 = v_2;
    v_2 = (_e470 + (step(_e453, _e458.x) + step(_e461, _e466.x)));
    let _e472 = v_2;
    let _e474 = fade;
    return mix(1f, (_e472 * 0.2f), _e474);
}

fn cloudCover_u0028_vf2_u003b_f1_u003b_vf4_u003b_vf4_u003b(xz: ptr<function, vec2<f32>>, time: ptr<function, f32>, layer: ptr<function, vec4<f32>>, motion: ptr<function, vec4<f32>>) -> f32 {
    var p_6: vec2<f32>;
    var n_3: f32;
    var param_14: vec2<f32>;
    var param_15: vec2<f32>;
    var param_16: vec2<f32>;

    let _e390 = (*xz);
    let _e391 = (*motion);
    let _e393 = (*time);
    let _e397 = (*motion)[2u];
    p_6 = ((_e390 - (_e391.xy * _e393)) / vec2(_e397));
    let _e400 = p_6;
    param_14 = _e400;
    let _e401 = noise2_u0028_vf2_u003b((&param_14));
    let _e403 = p_6;
    param_15 = ((_e403 * 2.03f) + vec2(7.1f));
    let _e407 = noise2_u0028_vf2_u003b((&param_15));
    let _e410 = p_6;
    param_16 = ((_e410 * 4.11f) + vec2(2.3f));
    let _e414 = noise2_u0028_vf2_u003b((&param_16));
    n_3 = (((0.5f * _e401) + (0.3f * _e407)) + (0.2f * _e414));
    let _e418 = (*layer)[2u];
    let _e422 = (*layer)[2u];
    let _e425 = n_3;
    return smoothstep(((1f - _e418) - 0.12f), ((1f - _e422) + 0.12f), _e425);
}

fn cloudShadow_u0028_vf3_u003b_vf3_u003b_f1_u003b_vf4_u003b_vf4_u003b(p_7: ptr<function, vec3<f32>>, l_1: ptr<function, vec3<f32>>, time_1: ptr<function, f32>, layer_1: ptr<function, vec4<f32>>, motion_1: ptr<function, vec4<f32>>) -> f32 {
    var t_1: f32;
    var depth_1: f32;
    var param_17: vec2<f32>;
    var param_18: f32;
    var param_19: vec4<f32>;
    var param_20: vec4<f32>;
    var phi_1823_: bool;
    var phi_1830_: bool;
    var phi_1837_: bool;

    phi_1823_ = NO_CLOUD_SHADOWS;
    if !(NO_CLOUD_SHADOWS) {
        let _e394 = (*layer_1)[1u];
        phi_1823_ = (_e394 <= 0f);
    }
    let _e397 = phi_1823_;
    phi_1830_ = _e397;
    if !(_e397) {
        let _e400 = (*motion_1)[3u];
        phi_1830_ = (_e400 <= 0f);
    }
    let _e403 = phi_1830_;
    phi_1837_ = _e403;
    if !(_e403) {
        let _e406 = (*l_1)[1u];
        phi_1837_ = (_e406 <= 0.01f);
    }
    let _e409 = phi_1837_;
    if _e409 {
        return 1f;
    }
    let _e411 = (*layer_1)[0u];
    let _e413 = (*layer_1)[1u];
    let _e417 = (*p_7)[1u];
    let _e420 = (*l_1)[1u];
    t_1 = (((_e411 + (0.5f * _e413)) - _e417) / _e420);
    let _e422 = t_1;
    if (_e422 <= 0f) {
        return 1f;
    }
    let _e424 = (*p_7);
    let _e426 = (*l_1);
    let _e428 = t_1;
    param_17 = (_e424.xz + (_e426.xz * _e428));
    let _e431 = (*time_1);
    param_18 = _e431;
    let _e432 = (*layer_1);
    param_19 = _e432;
    let _e433 = (*motion_1);
    param_20 = _e433;
    let _e434 = cloudCover_u0028_vf2_u003b_f1_u003b_vf4_u003b_vf4_u003b((&param_17), (&param_18), (&param_19), (&param_20));
    let _e436 = (*layer_1)[3u];
    let _e439 = (*layer_1)[1u];
    let _e443 = (*l_1)[1u];
    depth_1 = ((((_e434 * _e436) * _e439) * 0.6f) / _e443);
    let _e445 = depth_1;
    let _e449 = (*motion_1)[3u];
    return mix(1f, exp(-(_e445)), _e449);
}

fn unitOr_u0028_vf3_u003b_vf3_u003b(v_3: ptr<function, vec3<f32>>, fallback: ptr<function, vec3<f32>>) -> vec3<f32> {
    var length2_: f32;
    var local_5: vec3<f32>;

    let _e385 = (*v_3);
    let _e386 = (*v_3);
    length2_ = dot(_e385, _e386);
    let _e388 = length2_;
    if (_e388 > 0.00000000000000000001f) {
        let _e390 = (*v_3);
        let _e391 = length2_;
        local_5 = (_e390 * inverseSqrt(_e391));
    } else {
        let _e394 = (*fallback);
        local_5 = _e394;
    }
    let _e395 = local_5;
    return _e395;
}

fn sunVisibility_u0028_vf3_u003b_vf3_u003b_vf3_u003b_vf2_u003b_f1_u003b(n_4: ptr<function, vec3<f32>>, dpdx_3: ptr<function, vec3<f32>>, dpdy_3: ptr<function, vec3<f32>>, depthSlope_1: ptr<function, vec2<f32>>, through: ptr<function, f32>) -> f32 {
    var l_2: vec3<f32>;
    var param_21: vec3<f32>;
    var param_22: vec3<f32>;
    var clouds: f32;
    var param_23: vec3<f32>;
    var param_24: vec3<f32>;
    var param_25: f32;
    var param_26: vec4<f32>;
    var param_27: vec4<f32>;
    var shadowCoord: vec3<f32>;
    var param_28: vec3<f32>;
    var param_29: vec3<f32>;
    var b_1: vec3<f32>;
    var local_6: vec3<f32>;
    var param_30: vec3<f32>;
    var param_31: vec3<f32>;
    var param_32: vec3<f32>;
    var param_33: vec3<f32>;
    var param_34: vec3<f32>;
    var param_35: vec3<f32>;
    var param_36: vec3<f32>;
    var param_37: vec3<f32>;
    var param_38: vec3<f32>;
    var param_39: vec3<f32>;
    var param_40: vec3<f32>;
    var param_41: vec3<f32>;
    var param_42: vec3<f32>;
    var param_43: vec2<f32>;
    var phi_1943_: bool;

    let _e415 = unnamed_1.sun;
    param_21 = _e415.xyz;
    param_22 = vec3<f32>(0f, 0f, 0f);
    let _e417 = unitOr_u0028_vf3_u003b_vf3_u003b((&param_21), (&param_22));
    l_2 = _e417;
    let _e418 = world_1;
    param_23 = _e418;
    let _e419 = l_2;
    param_24 = _e419;
    let _e422 = unnamed_1.camera[3u];
    param_25 = _e422;
    let _e424 = unnamed.cloudLayer;
    param_26 = _e424;
    let _e426 = unnamed.cloudMotion;
    param_27 = _e426;
    let _e427 = cloudShadow_u0028_vf3_u003b_vf3_u003b_f1_u003b_vf4_u003b_vf4_u003b((&param_23), (&param_24), (&param_25), (&param_26), (&param_27));
    clouds = _e427;
    phi_1943_ = NO_CASCADES;
    if !(NO_CASCADES) {
        let _e431 = unnamed.cascadeView[3u];
        phi_1943_ = (_e431 < 0.5f);
    }
    let _e434 = phi_1943_;
    if _e434 {
        let _e436 = unnamed_1.drawLightProjection;
        let _e437 = world_1;
        let _e438 = surfaceNormal_1;
        let _e440 = (_e437 + (_e438 * 0.022f));
        shadowCoord = (_e436 * vec4<f32>(_e440.x, _e440.y, _e440.z, 1f)).xyz;
        let _e447 = shadowCoord;
        let _e451 = ((_e447.xy * vec2<f32>(0.5f, -0.5f)) + vec2(0.5f));
        shadowCoord[0u] = _e451.x;
        shadowCoord[1u] = _e451.y;
        let _e456 = (*through);
        if (_e456 > 0f) {
            let _e458 = shadowCoord;
            let _e460 = unnamed_1.drawLightProjection;
            let _e461 = l_2;
            let _e462 = (*through);
            let _e463 = (_e461 * _e462);
            param_28 = (_e458 + ((_e460 * vec4<f32>(_e463.x, _e463.y, _e463.z, 0f)).xyz * vec3<f32>(0.5f, -0.5f, 1f)));
            let _e472 = visibility_u0028_vf3_u003b((&param_28));
            let _e473 = clouds;
            return (_e472 * _e473);
        }
        let _e475 = shadowCoord;
        param_29 = _e475;
        let _e476 = visibility_u0028_vf3_u003b((&param_29));
        let _e477 = clouds;
        return (_e476 * _e477);
    }
    let _e479 = (*n_4);
    let _e480 = l_2;
    if (dot(_e479, _e480) < 0f) {
        let _e483 = (*n_4);
        local_6 = -(_e483);
    } else {
        let _e485 = (*n_4);
        local_6 = _e485;
    }
    let _e486 = local_6;
    b_1 = _e486;
    let _e487 = (*through);
    if (_e487 > 0f) {
        let _e489 = world_1;
        let _e490 = l_2;
        let _e491 = (*through);
        param_30 = (_e489 + (_e490 * _e491));
        let _e494 = b_1;
        param_31 = _e494;
        let _e495 = (*dpdx_3);
        param_32 = _e495;
        let _e496 = (*dpdy_3);
        param_33 = _e496;
        let _e497 = cascadedVisibility_u0028_vf3_u003b_vf3_u003b_vf3_u003b_vf3_u003b((&param_30), (&param_31), (&param_32), (&param_33));
        let _e498 = clouds;
        return (_e497 * _e498);
    }
    let _e500 = world_1;
    param_34 = _e500;
    let _e501 = b_1;
    param_35 = _e501;
    let _e502 = (*dpdx_3);
    param_36 = _e502;
    let _e503 = (*dpdy_3);
    param_37 = _e503;
    let _e504 = cascadedVisibility_u0028_vf3_u003b_vf3_u003b_vf3_u003b_vf3_u003b((&param_34), (&param_35), (&param_36), (&param_37));
    let _e505 = world_1;
    param_38 = _e505;
    let _e506 = b_1;
    param_39 = _e506;
    let _e507 = l_2;
    param_40 = _e507;
    let _e508 = (*dpdx_3);
    param_41 = _e508;
    let _e509 = (*dpdy_3);
    param_42 = _e509;
    let _e510 = (*depthSlope_1);
    param_43 = _e510;
    let _e511 = contactShadow_u0028_vf3_u003b_vf3_u003b_vf3_u003b_vf3_u003b_vf3_u003b_vf2_u003b((&param_38), (&param_39), (&param_40), (&param_41), (&param_42), (&param_43));
    let _e513 = clouds;
    return ((_e504 * _e511) * _e513);
}

fn debugDraw_u0028_() -> i32 {
    let _e382 = surfaceMode[2u];
    return i32(_e382);
}

fn linearToSrgb_u0028_vf3_u003b(c_2: ptr<function, vec3<f32>>) -> vec3<f32> {
    let _e382 = (*c_2);
    (*c_2) = clamp(_e382, vec3(0f), vec3(1f));
    let _e386 = (*c_2);
    let _e391 = (*c_2);
    let _e393 = (*c_2);
    return select(((pow(_e386, vec3<f32>(0.41666666f, 0.41666666f, 0.41666666f)) * 1.055f) - vec3(0.055f)), (_e391 * 12.92f), (_e393 <= vec3<f32>(0.0031308f, 0.0031308f, 0.0031308f)));
}

fn debugPixel_u0028_i1_u003b_vf3_u003b_vf3_u003b_f1_u003b_vf3_u003b_vf3_u003b_vf3_u003b_f1_u003b(view: ptr<function, i32>, base: ptr<function, vec3<f32>>, n_5: ptr<function, vec3<f32>>, roughness: ptr<function, f32>, direct: ptr<function, vec3<f32>>, indirect: ptr<function, vec3<f32>>, reflection: ptr<function, vec3<f32>>, shadow: ptr<function, f32>) -> vec4<f32> {
    var c_3: vec3<f32>;
    var param_44: vec3<f32>;
    var id: u32;
    var param_45: vec3<f32>;
    var param_46: vec3<f32>;
    var param_47: vec3<f32>;

    c_3 = vec3<f32>(0f, 0f, 0f);
    let _e395 = (*view);
    if (_e395 == 1i) {
        let _e397 = (*base);
        param_44 = _e397;
        let _e398 = linearToSrgb_u0028_vf3_u003b((&param_44));
        c_3 = _e398;
    } else {
        let _e399 = (*view);
        if (_e399 == 2i) {
            let _e401 = (*n_5);
            c_3 = clamp(((_e401 * 0.5f) + vec3(0.5f)), vec3(0f), vec3(1f));
        } else {
            let _e408 = (*view);
            if (_e408 == 3i) {
                let _e410 = (*roughness);
                c_3 = vec3(_e410);
            } else {
                let _e412 = (*view);
                if (_e412 == 4i) {
                    let _e414 = world_1;
                    let _e416 = unnamed_1.camera;
                    c_3 = vec3(clamp((1f - (log2((1f + distance(_e414, _e416.xyz))) / 10.001409f)), 0f, 1f));
                } else {
                    let _e425 = (*view);
                    if (_e425 == 5i) {
                        let _e427 = debugDraw_u0028_();
                        id = ((bitcast<u32>((_e427 + 1i)) * 10368889u) & 16777215u);
                        let _e432 = id;
                        let _e436 = id;
                        let _e441 = id;
                        c_3 = (vec3<f32>(f32((_e432 >> u32(16i))), f32(((_e436 >> u32(8i)) & 255u)), f32((_e441 & 255u))) / vec3(255f));
                    } else {
                        let _e447 = (*view);
                        if (_e447 == 6i) {
                            let _e449 = (*direct);
                            param_45 = _e449;
                            let _e450 = linearToSrgb_u0028_vf3_u003b((&param_45));
                            c_3 = _e450;
                        } else {
                            let _e451 = (*view);
                            if (_e451 == 7i) {
                                let _e453 = (*indirect);
                                param_46 = _e453;
                                let _e454 = linearToSrgb_u0028_vf3_u003b((&param_46));
                                c_3 = _e454;
                            } else {
                                let _e455 = (*view);
                                if (_e455 == 8i) {
                                    let _e457 = (*reflection);
                                    param_47 = _e457;
                                    let _e458 = linearToSrgb_u0028_vf3_u003b((&param_47));
                                    c_3 = _e458;
                                } else {
                                    let _e459 = (*view);
                                    if (_e459 == 9i) {
                                        let _e461 = (*shadow);
                                        c_3 = vec3(_e461);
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
    let _e463 = c_3;
    return vec4<f32>(_e463.x, _e463.y, _e463.z, 1f);
}

fn grade_u0028_vf3_u003b_vf2_u003b(c_4: ptr<function, vec3<f32>>, ndc_1: ptr<function, vec2<f32>>) -> vec3<f32> {
    var toe: vec3<f32>;

    let _e386 = unnamed_1.sun[3u];
    let _e387 = (*c_4);
    (*c_4) = (_e387 * _e386);
    let _e389 = (*c_4);
    toe = max(vec3<f32>(0f, 0f, 0f), (_e389 - vec3(0.68f)));
    let _e393 = (*c_4);
    let _e395 = toe;
    let _e397 = toe;
    (*c_4) = (min(_e393, vec3<f32>(0.68f, 0.68f, 0.68f)) + ((_e395 * 0.34f) / (_e397 + vec3(0.34f))));
    let _e402 = (*c_4);
    (*c_4) = (((_e402 - vec3(0.43f)) * 1.105f) + vec3(0.43f));
    let _e408 = (*c_4);
    let _e411 = (*c_4);
    (*c_4) = mix(vec3(dot(_e408, vec3<f32>(0.24f, 0.67f, 0.09f))), _e411, vec3(1.11f));
    let _e415 = (*c_4)[2u];
    let _e419 = (*c_4);
    (*c_4) = (_e419 + (vec3<f32>(0.012f, 0.021f, 0.046f) * (1f - smoothstep(0f, 0.52f, _e415))));
    let _e421 = (*c_4);
    let _e422 = (*ndc_1);
    let _e423 = (*ndc_1);
    return (_e421 * (1f - (0.105f * dot(_e422, _e423))));
}

fn sky_u0028_vf3_u003b_f1_u003b(dir: ptr<function, vec3<f32>>, light_2: ptr<function, f32>) -> vec3<f32> {
    var up: f32;
    var c_5: vec3<f32>;
    var halo: f32;
    var st: vec2<f32>;
    var cloud: f32;
    var param_48: vec2<f32>;
    var param_49: vec2<f32>;
    var param_50: vec2<f32>;
    var cover: f32;
    var cloudTint: vec3<f32>;

    let _e394 = (*dir)[1u];
    up = max(_e394, 0f);
    let _e397 = unnamed_1.fog;
    let _e399 = up;
    c_5 = mix(_e397.xyz, vec3<f32>(0.23f, 0.53f, 0.74f), vec3(smoothstep(0f, 0.54f, _e399)));
    let _e403 = c_5;
    let _e404 = up;
    c_5 = mix(_e403, vec3<f32>(0.105f, 0.275f, 0.52f), vec3(smoothstep(0.46f, 1f, _e404)));
    let _e408 = (*light_2);
    halo = pow(_e408, 9f);
    let _e410 = halo;
    let _e412 = c_5;
    c_5 = (_e412 + (vec3<f32>(0.39f, 0.205f, 0.035f) * _e410));
    let _e414 = (*dir);
    let _e416 = up;
    let _e422 = unnamed_1.camera[3u];
    st = ((_e414.xz * (1.65f / (_e416 + 0.085f))) + vec2<f32>((_e422 * 0.009f), 0f));
    let _e426 = st;
    param_48 = _e426;
    let _e427 = noise2_u0028_vf2_u003b((&param_48));
    let _e429 = st;
    param_49 = (_e429 * 2.15f);
    let _e431 = noise2_u0028_vf2_u003b((&param_49));
    let _e434 = st;
    param_50 = (_e434 * 5.2f);
    let _e436 = noise2_u0028_vf2_u003b((&param_50));
    cloud = (((0.55f * _e427) + (0.29f * _e431)) + (0.16f * _e436));
    let _e439 = cloud;
    let _e441 = up;
    cover = (smoothstep(0.48f, 0.72f, _e439) * smoothstep(0.015f, 0.19f, _e441));
    let _e444 = cloud;
    cloudTint = mix(vec3<f32>(1f, 0.904f, 0.766f), vec3<f32>(0.606f, 0.655f, 0.733f), vec3(smoothstep(0.54f, 0.75f, _e444)));
    let _e448 = c_5;
    let _e449 = cloudTint;
    let _e450 = halo;
    let _e453 = cover;
    c_5 = mix(_e448, (_e449 + (vec3<f32>(0.28f, 0.152f, 0.025f) * _e450)), vec3((_e453 * 0.85f)));
    let _e457 = (*light_2);
    let _e460 = (*light_2);
    let _e465 = c_5;
    c_5 = (_e465 + (vec3<f32>(1f, 0.725f, 0.386f) * ((pow(_e457, 74f) * 0.55f) + (0.62f * pow(_e460, 580f)))));
    let _e467 = c_5;
    let _e468 = (*light_2);
    return (_e467 + (vec3<f32>(2f, 2f, 2f) * smoothstep(0.99965f, 0.99978f, _e468)));
}

fn softEdge_u0028_() -> f32 {
    var reach_1: f32;
    var ndc_2: vec2<f32>;
    var uv_2: vec2<f32>;
    var d_2: f32;
    var hit_1: vec4<f32>;
    var behind: vec3<f32>;
    var gap_1: f32;
    var local_7: f32;

    let _e390 = screenPosition[3u];
    reach_1 = _e390;
    let _e391 = reach_1;
    if (_e391 <= 0f) {
        return 1f;
    }
    let _e393 = screenPosition;
    let _e396 = screenPosition[2u];
    ndc_2 = (_e393.xy / vec2(_e396));
    let _e399 = ndc_2;
    uv_2 = ((_e399 * 0.5f) + vec2(0.5f));
    let _e404 = uv_2[1u];
    uv_2[1u] = (1f - _e404);
    let _e407 = uv_2;
    let _e408 = textureSampleLevel(sceneDepthTexture, sceneDepthSampler, _e407, 0f);
    d_2 = _e408.x;
    let _e410 = d_2;
    if (_e410 >= 0.9999998f) {
        return 1f;
    }
    let _e413 = unnamed.cameraInverse;
    let _e414 = ndc_2;
    let _e415 = d_2;
    hit_1 = (_e413 * vec4<f32>(_e414.x, _e414.y, _e415, 1f));
    let _e421 = hit_1[3u];
    let _e422 = hit_1;
    let _e425 = (_e422.xyz / vec3(_e421));
    hit_1[0u] = _e425.x;
    hit_1[1u] = _e425.y;
    hit_1[2u] = _e425.z;
    let _e432 = hit_1;
    let _e434 = world_1;
    behind = (_e432.xyz - _e434);
    let _e436 = behind;
    let _e437 = world_1;
    let _e439 = unnamed_1.camera;
    if (dot(_e436, (_e437 - _e439.xyz)) > 0f) {
        let _e444 = behind;
        local_7 = length(_e444);
    } else {
        local_7 = 0f;
    }
    let _e446 = local_7;
    gap_1 = _e446;
    let _e447 = reach_1;
    let _e448 = gap_1;
    return smoothstep(0f, _e447, _e448);
}

fn debugView_u0028_() -> i32 {
    if NO_DEBUG_VIEWS {
        return 0i;
    }
    let _e382 = surfaceMode[3u];
    return i32(_e382);
}

fn applyHaze_u0028_vf3_u003b(c_6: ptr<function, vec3<f32>>) -> vec3<f32> {
    var path: vec3<f32>;
    var dist: f32;
    var light_3: f32;
    var air: f32;
    var airColor: vec3<f32>;
    var param_51: f32;
    var param_52: f32;
    var param_53: vec3<f32>;

    let _e392 = unnamed_1.fog[3u];
    if (_e392 <= 0f) {
        let _e394 = (*c_6);
        return _e394;
    }
    let _e395 = world_1;
    let _e397 = unnamed_1.camera;
    path = (_e395 - _e397.xyz);
    let _e400 = path;
    dist = length(_e400);
    let _e402 = path;
    let _e403 = dist;
    let _e408 = unnamed_1.sun;
    light_3 = max(0f, dot((_e402 / vec3(max(_e403, 0.001f))), _e408.xyz));
    let _e414 = unnamed_1.fog[3u];
    let _e416 = dist;
    let _e421 = world_1[1u];
    air = (1f - exp(((-(_e414) * max(0f, (_e416 - 3f))) * (0.86f + (0.14f * clamp((1f - (_e421 * 0.05f)), 0f, 1f))))));
    let _e430 = light_3;
    param_51 = _e430;
    let _e431 = hazeColor_u0028_f1_u003b((&param_51));
    let _e432 = light_3;
    param_52 = _e432;
    let _e433 = hazeGlow_u0028_f1_u003b((&param_52));
    airColor = (_e431 + _e433);
    let _e435 = (*c_6);
    let _e436 = airColor;
    param_53 = _e436;
    let _e437 = srgbToLinear_u0028_vf3_u003b((&param_53));
    let _e438 = air;
    return mix(_e435, _e437, vec3(_e438));
}

fn rainHeight_u0028_vi2_u003b_i1_u003b(at: ptr<function, vec2<i32>>, layer_2: ptr<function, i32>) -> f32 {
    var side: i32;

    let _e387 = unnamed.rainMap[2i][1u];
    side = i32(_e387);
    let _e389 = side;
    let _e391 = (*at);
    (*at) = (_e391 & vec2((_e389 - 1i)));
    let _e394 = (*layer_2);
    let _e395 = side;
    let _e401 = (*at)[0u];
    let _e406 = (*at)[1u];
    let _e408 = textureLoad(localLightDataTexture, vec2<i32>(((256i + (_e394 * (_e395 >> u32(2i)))) + (_e401 >> u32(2i))), _e406), 0i);
    let _e410 = (*at)[0u];
    let _e411 = (_e410 & 3i);
    return select(select(select(_e408[0i], _e408[1i], (1i == _e411)), _e408[2i], (2i == _e411)), _e408[3i], (3i == _e411));
}

fn mapCover_u0028_vf3_u003b_vf3_u003b_i1_u003b(p_8: ptr<function, vec3<f32>>, n_6: ptr<function, vec3<f32>>, layer_3: ptr<function, i32>) -> f32 {
    var local_8: f32;
    var window: vec4<f32>;
    var at_1: vec2<f32>;
    var height: f32;
    var first: vec2<f32>;
    var inside: vec2<f32>;
    var texel_1: vec2<i32>;
    var f_2: vec2<f32>;
    var above: vec4<f32>;
    var param_54: vec2<i32>;
    var param_55: i32;
    var param_56: vec2<i32>;
    var param_57: i32;
    var param_58: vec2<i32>;
    var param_59: i32;
    var param_60: vec2<i32>;
    var param_61: i32;
    var covered: vec4<f32>;
    var phi_2271_: bool;

    let _e402 = (*layer_3);
    if (_e402 == 0i) {
        let _e407 = unnamed.rainMap[2i][2u];
        local_8 = _e407;
    } else {
        let _e411 = unnamed.rainMap[2i][3u];
        local_8 = _e411;
    }
    let _e412 = local_8;
    if (_e412 < 0.5f) {
        return 0f;
    }
    let _e414 = (*layer_3);
    let _e417 = unnamed.rainMap[_e414];
    window = _e417;
    let _e418 = (*p_8);
    let _e420 = window;
    let _e423 = (*p_8)[1u];
    let _e429 = unnamed.rainMap[2i][0u];
    let _e432 = (*n_6);
    at_1 = ((((_e418.xz + (_e420.zw * _e423)) / vec2(_e429)) + (_e432.xz * 1.5f)) - vec2(0.5f));
    let _e439 = (*p_8)[1u];
    let _e443 = unnamed.rainMap[2i][0u];
    let _e446 = (*n_6)[1u];
    height = (_e439 + ((1.5f * _e443) * _e446));
    let _e449 = at_1;
    first = floor(_e449);
    let _e451 = first;
    let _e452 = window;
    inside = (_e451 - _e452.xy);
    let _e455 = inside;
    let _e457 = any((_e455 < vec2<f32>(0f, 0f)));
    phi_2271_ = _e457;
    if !(_e457) {
        let _e459 = inside;
        let _e463 = unnamed.rainMap[2i][1u];
        phi_2271_ = any((_e459 >= vec2((_e463 - 1f))));
    }
    let _e469 = phi_2271_;
    if _e469 {
        return 0f;
    }
    let _e470 = first;
    texel_1 = vec2<i32>(_e470);
    let _e472 = at_1;
    let _e473 = first;
    f_2 = (_e472 - _e473);
    let _e475 = texel_1;
    param_54 = _e475;
    let _e476 = (*layer_3);
    param_55 = _e476;
    let _e477 = rainHeight_u0028_vi2_u003b_i1_u003b((&param_54), (&param_55));
    let _e478 = texel_1;
    param_56 = (_e478 + vec2<i32>(1i, 0i));
    let _e480 = (*layer_3);
    param_57 = _e480;
    let _e481 = rainHeight_u0028_vi2_u003b_i1_u003b((&param_56), (&param_57));
    let _e482 = texel_1;
    param_58 = (_e482 + vec2<i32>(0i, 1i));
    let _e484 = (*layer_3);
    param_59 = _e484;
    let _e485 = rainHeight_u0028_vi2_u003b_i1_u003b((&param_58), (&param_59));
    let _e486 = texel_1;
    param_60 = (_e486 + vec2<i32>(1i, 1i));
    let _e488 = (*layer_3);
    param_61 = _e488;
    let _e489 = rainHeight_u0028_vi2_u003b_i1_u003b((&param_60), (&param_61));
    above = vec4<f32>(_e477, _e481, _e485, _e489);
    let _e491 = above;
    let _e492 = height;
    covered = select(vec4<f32>(0f, 0f, 0f, 0f), vec4<f32>(1f, 1f, 1f, 1f), (_e491 > vec4(_e492)));
    let _e497 = covered[0u];
    let _e499 = covered[1u];
    let _e501 = f_2[0u];
    let _e504 = covered[2u];
    let _e506 = covered[3u];
    let _e508 = f_2[0u];
    let _e511 = f_2[1u];
    return mix(mix(_e497, _e499, _e501), mix(_e504, _e506, _e508), _e511);
}

fn shelterCover_u0028_vf3_u003b(p_9: ptr<function, vec3<f32>>) -> f32 {
    var count_2: i32;
    var slant: vec2<f32>;
    var cover_1: f32;
    var i_2: i32;
    var lo_1: vec3<f32>;
    var hi_1: vec3<f32>;
    var h: f32;
    var q_14: vec2<f32>;
    var inside_1: f32;
    var edge_1: f32;

    let _e395 = unnamed.weatherData[1i][3u];
    count_2 = i32(_e395);
    let _e399 = unnamed.weatherData[2i];
    let _e404 = unnamed.weatherData[3i][3u];
    slant = (_e399.xy / vec2(max(_e404, 0.001f)));
    cover_1 = 0f;
    i_2 = 0i;
    loop {
        let _e408 = i_2;
        if (_e408 < 8i) {
            let _e410 = i_2;
            let _e411 = count_2;
            if (_e410 >= _e411) {
                break;
            }
            let _e413 = i_2;
            let _e418 = unnamed.weatherData[(4i + (2i * _e413))];
            lo_1 = _e418.xyz;
            let _e420 = i_2;
            let _e425 = unnamed.weatherData[(5i + (2i * _e420))];
            hi_1 = _e425.xyz;
            let _e428 = lo_1[1u];
            let _e430 = (*p_9)[1u];
            h = (_e428 - _e430);
            let _e432 = h;
            if (_e432 < 0f) {
                continue;
            }
            let _e434 = (*p_9);
            let _e436 = slant;
            let _e437 = h;
            q_14 = (_e434.xz - (_e436 * _e437));
            let _e441 = q_14[0u];
            let _e443 = lo_1[0u];
            let _e446 = hi_1[0u];
            let _e448 = q_14[0u];
            let _e452 = q_14[1u];
            let _e454 = lo_1[2u];
            let _e457 = hi_1[2u];
            let _e459 = q_14[1u];
            inside_1 = min(min((_e441 - _e443), (_e446 - _e448)), min((_e452 - _e454), (_e457 - _e459)));
            let _e463 = h;
            edge_1 = (0.08f + (0.03f * _e463));
            let _e466 = cover_1;
            let _e467 = edge_1;
            let _e469 = edge_1;
            let _e470 = inside_1;
            cover_1 = max(_e466, smoothstep(-(_e467), _e469, _e470));
            continue;
        } else {
            break;
        }
        continuing {
            let _e473 = i_2;
            i_2 = (_e473 + 1i);
        }
    }
    let _e475 = cover_1;
    return _e475;
}

fn lightningLight_u0028_vf3_u003b_f1_u003b_f1_u003b_vf3_u003b(base_1: ptr<function, vec3<f32>>, metallic: ptr<function, f32>, ao: ptr<function, f32>, n_7: ptr<function, vec3<f32>>) -> vec3<f32> {
    var flash: f32;
    var cover_2: f32;
    var param_62: vec3<f32>;
    var param_63: vec3<f32>;
    var param_64: vec3<f32>;
    var param_65: vec3<f32>;
    var param_66: vec3<f32>;
    var param_67: i32;
    var open: f32;

    let _e397 = unnamed.weatherData[1i][2u];
    flash = _e397;
    let _e398 = flash;
    if (NO_WEATHER || (_e398 <= 0f)) {
        return vec3<f32>(0f, 0f, 0f);
    }
    let _e401 = world_1;
    param_62 = _e401;
    let _e402 = shelterCover_u0028_vf3_u003b((&param_62));
    let _e403 = surfaceNormal_1;
    param_63 = _e403;
    param_64 = vec3<f32>(0f, 1f, 0f);
    let _e404 = unitOr_u0028_vf3_u003b_vf3_u003b((&param_63), (&param_64));
    let _e405 = world_1;
    param_65 = _e405;
    param_66 = _e404;
    param_67 = 0i;
    let _e406 = mapCover_u0028_vf3_u003b_vf3_u003b_i1_u003b((&param_65), (&param_66), (&param_67));
    cover_2 = max(_e402, _e406);
    let _e408 = cover_2;
    open = (1f - (0.75f * _e408));
    let _e411 = flash;
    let _e412 = open;
    let _e416 = unnamed.weatherData[3i];
    let _e419 = (*base_1);
    let _e421 = (*metallic);
    let _e424 = (*ao);
    let _e427 = (*n_7)[1u];
    return (((((_e416.xyz * (_e411 * _e412)) * _e419) * (1f - _e421)) * _e424) * (0.35f + (0.65f * max(_e427, 0f))));
}

fn innerTile_u0028_vf2_u003b_f1_u003b(uv_3: ptr<function, vec2<f32>>, pitch: ptr<function, f32>) -> vec2<f32> {
    let _e383 = (*uv_3);
    let _e384 = (*pitch);
    let _e389 = (*pitch);
    return ((vec2(1f) + (_e383 * (_e384 - 2f))) / vec2(_e389));
}

fn pointFace_u0028_vf3_u003b(ray: ptr<function, vec3<f32>>) -> i32 {
    var a_2: vec3<f32>;
    var phi_2998_: bool;

    let _e383 = (*ray);
    a_2 = abs(_e383);
    let _e386 = a_2[0u];
    let _e388 = a_2[1u];
    let _e389 = (_e386 >= _e388);
    phi_2998_ = _e389;
    if _e389 {
        let _e391 = a_2[0u];
        let _e393 = a_2[2u];
        phi_2998_ = (_e391 >= _e393);
    }
    let _e396 = phi_2998_;
    if _e396 {
        let _e398 = (*ray)[0u];
        return select(1i, 0i, (_e398 >= 0f));
    }
    let _e402 = a_2[1u];
    let _e404 = a_2[2u];
    if (_e402 >= _e404) {
        let _e407 = (*ray)[1u];
        return select(3i, 2i, (_e407 >= 0f));
    }
    let _e411 = (*ray)[2u];
    return select(5i, 4i, (_e411 >= 0f));
}

fn cubeFace_u0028_vf3_u003b_f1_u003b(d_3: ptr<function, vec3<f32>>, pitch_1: ptr<function, f32>) -> vec2<f32> {
    var face: i32;
    var param_68: vec3<f32>;
    var st_1: vec2<f32>;
    var local_9: f32;
    var local_10: f32;
    var local_11: f32;
    var param_69: vec2<f32>;
    var param_70: f32;

    let _e391 = (*d_3);
    param_68 = _e391;
    let _e392 = pointFace_u0028_vf3_u003b((&param_68));
    face = _e392;
    let _e393 = face;
    if (_e393 < 2i) {
        let _e395 = face;
        if (_e395 == 0i) {
            let _e398 = (*d_3)[2u];
            local_9 = -(_e398);
        } else {
            let _e401 = (*d_3)[2u];
            local_9 = _e401;
        }
        let _e402 = local_9;
        let _e404 = (*d_3)[1u];
        let _e408 = (*d_3)[0u];
        st_1 = (vec2<f32>(_e402, -(_e404)) / vec2(abs(_e408)));
    } else {
        let _e412 = face;
        if (_e412 < 4i) {
            let _e415 = (*d_3)[0u];
            let _e416 = face;
            if (_e416 == 2i) {
                let _e419 = (*d_3)[2u];
                local_10 = _e419;
            } else {
                let _e421 = (*d_3)[2u];
                local_10 = -(_e421);
            }
            let _e423 = local_10;
            let _e426 = (*d_3)[1u];
            st_1 = (vec2<f32>(_e415, _e423) / vec2(abs(_e426)));
        } else {
            let _e430 = face;
            if (_e430 == 4i) {
                let _e433 = (*d_3)[0u];
                local_11 = _e433;
            } else {
                let _e435 = (*d_3)[0u];
                local_11 = -(_e435);
            }
            let _e437 = local_11;
            let _e439 = (*d_3)[1u];
            let _e443 = (*d_3)[2u];
            st_1 = (vec2<f32>(_e437, -(_e439)) / vec2(abs(_e443)));
        }
    }
    let _e447 = face;
    let _e450 = st_1;
    param_69 = ((_e450 * 0.5f) + vec2(0.5f));
    let _e454 = (*pitch_1);
    param_70 = _e454;
    let _e455 = innerTile_u0028_vf2_u003b_f1_u003b((&param_69), (&param_70));
    return (vec2<f32>(f32(_e447), 0f) + _e455);
}

fn environmentFace_u0028_vf3_u003b_f1_u003b(direction: ptr<function, vec3<f32>>, pitch_2: ptr<function, f32>) -> vec2<f32> {
    var c_7: f32;
    var s: f32;
    var param_71: vec3<f32>;
    var param_72: f32;

    let _e390 = unnamed.localLights[0i][2u];
    c_7 = _e390;
    let _e394 = unnamed.localLights[0i][3u];
    s = _e394;
    let _e395 = c_7;
    let _e397 = (*direction)[0u];
    let _e399 = s;
    let _e401 = (*direction)[2u];
    let _e405 = (*direction)[1u];
    let _e406 = s;
    let _e408 = (*direction)[0u];
    let _e410 = c_7;
    let _e412 = (*direction)[2u];
    param_71 = vec3<f32>(((_e395 * _e397) - (_e399 * _e401)), _e405, ((_e406 * _e408) + (_e410 * _e412)));
    let _e416 = (*pitch_2);
    param_72 = _e416;
    let _e417 = cubeFace_u0028_vf3_u003b_f1_u003b((&param_71), (&param_72));
    return _e417;
}

fn layerDiffuse_u0028_vf2_u003b_f1_u003b_vf2_u003b(face_1: ptr<function, vec2<f32>>, layer_4: ptr<function, f32>, grid: ptr<function, vec2<f32>>) -> vec3<f32> {
    let _e384 = (*face_1);
    let _e385 = (*layer_4);
    let _e390 = (*grid);
    let _e392 = textureSampleLevel(environmentMapTexture, environmentMapSampler, ((_e384 + vec2<f32>(0f, (6f + (8f * _e385)))) / _e390), 0f);
    return _e392.xyz;
}

fn layerSpecular_u0028_vf2_u003b_f1_u003b_f1_u003b_vf2_u003b(face_2: ptr<function, vec2<f32>>, layer_5: ptr<function, f32>, roughness_1: ptr<function, f32>, grid_1: ptr<function, vec2<f32>>) -> vec3<f32> {
    var row: f32;
    var lo_2: vec2<f32>;
    var hi_2: vec2<f32>;

    let _e388 = (*roughness_1);
    row = (_e388 * 5f);
    let _e390 = (*face_2);
    let _e391 = row;
    let _e393 = (*layer_5);
    lo_2 = (_e390 + vec2<f32>(0f, (floor(_e391) + (8f * _e393))));
    let _e398 = (*face_2);
    let _e399 = row;
    let _e401 = (*layer_5);
    hi_2 = (_e398 + vec2<f32>(0f, (ceil(_e399) + (8f * _e401))));
    let _e406 = lo_2;
    let _e407 = (*grid_1);
    let _e409 = textureSampleLevel(environmentMapTexture, environmentMapSampler, (_e406 / _e407), 0f);
    let _e411 = hi_2;
    let _e412 = (*grid_1);
    let _e414 = textureSampleLevel(environmentMapTexture, environmentMapSampler, (_e411 / _e412), 0f);
    let _e416 = row;
    return mix(_e409.xyz, _e414.xyz, vec3(fract(_e416)));
}

fn probeDirection_u0028_i1_u003b_vf3_u003b_vf3_u003b(i_3: ptr<function, i32>, p_10: ptr<function, vec3<f32>>, r: ptr<function, vec3<f32>>) -> vec3<f32> {
    var center_1: vec3<f32>;
    var extents: vec3<f32>;
    var low: vec3<f32>;
    var high: vec3<f32>;
    var t_2: f32;
    var axis: i32;
    var local_12: vec3<f32>;

    let _e391 = (*i_3);
    let _e396 = unnamed.reflectionData[(4i + (2i * _e391))];
    center_1 = _e396.xyz;
    let _e398 = (*i_3);
    let _e403 = unnamed.reflectionData[(5i + (2i * _e398))];
    extents = _e403.xyz;
    let _e405 = center_1;
    let _e406 = extents;
    let _e408 = (*p_10);
    low = ((_e405 - _e406) - _e408);
    let _e410 = center_1;
    let _e411 = extents;
    let _e413 = (*p_10);
    high = ((_e410 + _e411) - _e413);
    t_2 = 1000000000000000000000000000000f;
    axis = 0i;
    loop {
        let _e415 = axis;
        if (_e415 < 3i) {
            let _e417 = axis;
            let _e419 = (*r)[_e417];
            if (abs(_e419) >= 0.000001f) {
                let _e422 = t_2;
                let _e423 = axis;
                let _e425 = low[_e423];
                let _e426 = axis;
                let _e428 = (*r)[_e426];
                let _e430 = axis;
                let _e432 = high[_e430];
                let _e433 = axis;
                let _e435 = (*r)[_e433];
                t_2 = min(_e422, max((_e425 / _e428), (_e432 / _e435)));
            }
            continue;
        } else {
            break;
        }
        continuing {
            let _e439 = axis;
            axis = (_e439 + 1i);
        }
    }
    let _e441 = t_2;
    if (_e441 < 100000000000000000000000000000f) {
        let _e443 = (*p_10);
        let _e444 = (*r);
        let _e445 = t_2;
        let _e449 = center_1;
        local_12 = ((_e443 + (_e444 * max(_e445, 0f))) - _e449);
    } else {
        let _e451 = (*r);
        local_12 = _e451;
    }
    let _e452 = local_12;
    return _e452;
}

fn probeWeight_u0028_i1_u003b_vf3_u003b(i_4: ptr<function, i32>, p_11: ptr<function, vec3<f32>>) -> f32 {
    var shape: vec4<f32>;
    var size_2: vec4<f32>;
    var inside_2: vec3<f32>;
    var margin: f32;
    var local_13: f32;

    let _e388 = (*i_4);
    let _e393 = unnamed.reflectionData[(4i + (2i * _e388))];
    shape = _e393;
    let _e394 = (*i_4);
    let _e399 = unnamed.reflectionData[(5i + (2i * _e394))];
    size_2 = _e399;
    let _e400 = size_2;
    let _e402 = (*p_11);
    let _e403 = shape;
    inside_2 = (_e400.xyz - abs((_e402 - _e403.xyz)));
    let _e409 = inside_2[0u];
    let _e411 = inside_2[1u];
    let _e413 = inside_2[2u];
    margin = min(_e409, min(_e411, _e413));
    let _e416 = margin;
    if (_e416 <= 0f) {
        return 0f;
    }
    let _e419 = shape[3u];
    if (_e419 > 0f) {
        let _e421 = margin;
        let _e423 = shape[3u];
        local_13 = min((_e421 / _e423), 1f);
    } else {
        local_13 = 1f;
    }
    let _e426 = local_13;
    return _e426;
}

fn bakedTexel_u0028_i1_u003b_i1_u003b(x: ptr<function, i32>, y: ptr<function, i32>) -> vec4<f32> {
    let _e385 = unnamed.bakedLight[0i];
    let _e388 = (*x);
    let _e389 = (*y);
    let _e392 = textureLoad(environmentMapTexture, (vec2<i32>(_e385.xy) + vec2<i32>(_e388, _e389)), 0i);
    return _e392;
}

fn octahedral_u0028_vf3_u003b(d_4: ptr<function, vec3<f32>>) -> vec2<f32> {
    var a_3: vec3<f32>;
    var p_12: vec2<f32>;

    let _e384 = (*d_4);
    a_3 = abs(_e384);
    let _e386 = (*d_4);
    let _e389 = a_3[0u];
    let _e391 = a_3[1u];
    let _e394 = a_3[2u];
    p_12 = (_e386.xy / vec2(((_e389 + _e391) + _e394)));
    let _e399 = (*d_4)[2u];
    if (_e399 < 0f) {
        let _e401 = p_12;
        let _e407 = p_12[0u];
        let _e411 = p_12[1u];
        p_12 = ((vec2(1f) - abs(_e401.yx)) * vec2<f32>(select(-1f, 1f, (_e407 >= 0f)), select(-1f, 1f, (_e411 >= 0f))));
    }
    let _e416 = p_12;
    return ((_e416 * 0.5f) + vec2(0.5f));
}

fn probeLight_u0028_vf3_u003b_vf3_u003b(n_8: ptr<function, vec3<f32>>, v_4: ptr<function, vec3<f32>>) -> vec4<f32> {
    var count_3: vec3<i32>;
    var spacing: vec3<f32>;
    var last: vec3<f32>;
    var cell: vec3<f32>;
    var beyond: vec3<f32>;
    var inside_3: f32;
    var nearest: f32;
    var from_: vec3<f32>;
    var low_1: vec3<i32>;
    var part: vec3<f32>;
    var columns: i32;
    var across: vec4<f32>;
    var light_4: vec3<f32>;
    var total: f32;
    var i_5: i32;
    var corner: vec3<i32>;
    var share: vec3<f32>;
    var weight_1: f32;
    var at_2: vec3<i32>;
    var index: i32;
    var x_1: i32;
    var y_1: i32;
    var probe: vec3<f32>;
    var facing: f32;
    var param_73: vec3<f32>;
    var param_74: vec3<f32>;
    var away_1: vec3<f32>;
    var range: f32;
    var tile: vec2<f32>;
    var param_75: vec3<f32>;
    var param_76: vec3<f32>;
    var param_77: vec3<f32>;
    var moments: vec2<f32>;
    var variance: f32;
    var past: f32;
    var seen: f32;
    var param_78: i32;
    var param_79: i32;
    var param_80: i32;
    var param_81: i32;
    var param_82: i32;
    var param_83: i32;
    var param_84: i32;
    var param_85: i32;

    let _e429 = unnamed.bakedLight[3i];
    count_3 = vec3<i32>(_e429.xyz);
    let _e433 = count_3[0u];
    if (_e433 < 1i) {
        return vec4<f32>(0f, 0f, 0f, 0f);
    }
    let _e437 = unnamed.bakedLight[2i];
    spacing = _e437.xyz;
    let _e439 = count_3;
    last = vec3<f32>((_e439 - vec3(1i)));
    let _e443 = world_1;
    let _e446 = unnamed.bakedLight[1i];
    let _e449 = spacing;
    cell = ((_e443 - _e446.xyz) / _e449);
    let _e451 = cell;
    let _e453 = cell;
    let _e454 = last;
    beyond = max(max(-(_e451), (_e453 - _e454)), vec3<f32>(0f, 0f, 0f));
    let _e459 = beyond[0u];
    let _e461 = beyond[1u];
    let _e463 = beyond[2u];
    inside_3 = min((2f - (2f * max(_e459, max(_e461, _e463)))), 1f);
    let _e469 = inside_3;
    if (_e469 <= 0f) {
        return vec4<f32>(0f, 0f, 0f, 0f);
    }
    let _e472 = spacing[0u];
    let _e474 = spacing[1u];
    let _e476 = spacing[2u];
    nearest = min(_e472, min(_e474, _e476));
    let _e479 = world_1;
    let _e480 = (*n_8);
    let _e482 = (*v_4);
    let _e486 = nearest;
    from_ = (_e479 + ((((_e480 * 0.6f) + (_e482 * 0.4f)) * 0.25f) * _e486));
    let _e489 = cell;
    let _e491 = last;
    low_1 = vec3<i32>(clamp(floor(_e489), vec3<f32>(0f, 0f, 0f), _e491));
    let _e494 = cell;
    let _e495 = low_1;
    part = clamp((_e494 - vec3<f32>(_e495)), vec3<f32>(0f, 0f, 0f), vec3<f32>(1f, 1f, 1f));
    let _e502 = unnamed.bakedLight[0i][2u];
    columns = (i32(_e502) / 8i);
    let _e505 = (*n_8);
    across = vec4<f32>(1f, _e505.x, _e505.y, _e505.z);
    light_4 = vec3<f32>(0f, 0f, 0f);
    total = 0f;
    i_5 = 0i;
    loop {
        let _e510 = i_5;
        if (_e510 < 8i) {
            let _e512 = i_5;
            let _e514 = i_5;
            let _e518 = i_5;
            corner = vec3<i32>((_e512 & 1i), ((_e514 >> u32(1i)) & 1i), (_e518 >> u32(2i)));
            let _e522 = part;
            let _e525 = part;
            let _e526 = corner;
            share = mix((vec3(1f) - _e522), _e525, vec3<f32>(_e526));
            let _e530 = share[0u];
            let _e532 = share[1u];
            let _e535 = share[2u];
            weight_1 = ((_e530 * _e532) * _e535);
            let _e537 = weight_1;
            if (_e537 < 0.0001f) {
                continue;
            }
            let _e539 = low_1;
            let _e540 = corner;
            let _e542 = count_3;
            at_2 = min((_e539 + _e540), (_e542 - vec3(1i)));
            let _e547 = at_2[2u];
            let _e549 = count_3[1u];
            let _e552 = at_2[1u];
            let _e555 = count_3[0u];
            let _e558 = at_2[0u];
            index = ((((_e547 * _e549) + _e552) * _e555) + _e558);
            let _e560 = index;
            let _e561 = columns;
            x_1 = ((_e560 - (i32(floor((f32(_e560) / f32(_e561)))) * _e561)) * 8i);
            let _e573 = unnamed.bakedLight[1i][3u];
            let _e575 = index;
            let _e576 = columns;
            y_1 = (i32(_e573) + ((_e575 / _e576) * 9i));
            let _e582 = unnamed.bakedLight[1i];
            let _e584 = at_2;
            let _e586 = spacing;
            probe = (_e582.xyz + (vec3<f32>(_e584) * _e586));
            let _e589 = probe;
            let _e590 = world_1;
            param_73 = (_e589 - _e590);
            let _e592 = (*n_8);
            param_74 = _e592;
            let _e593 = unitOr_u0028_vf3_u003b_vf3_u003b((&param_73), (&param_74));
            let _e594 = (*n_8);
            facing = ((0.5f * dot(_e593, _e594)) + 0.5f);
            let _e598 = facing;
            let _e599 = facing;
            let _e602 = weight_1;
            weight_1 = (_e602 * ((_e598 * _e599) + 0.05f));
            let _e604 = from_;
            let _e605 = probe;
            away_1 = (_e604 - _e605);
            let _e607 = away_1;
            range = length(_e607);
            let _e609 = x_1;
            let _e611 = y_1;
            let _e617 = away_1;
            param_75 = _e617;
            let _e618 = (*n_8);
            param_76 = _e618;
            let _e619 = unitOr_u0028_vf3_u003b_vf3_u003b((&param_75), (&param_76));
            param_77 = _e619;
            let _e620 = octahedral_u0028_vf3_u003b((&param_77));
            tile = ((vec2<f32>(f32(_e609), f32((_e611 + 1i))) + vec2(1f)) + (_e620 * 6f));
            let _e625 = unnamed.bakedLight[0i];
            let _e627 = tile;
            let _e629 = textureDimensions(environmentMapTexture, 0i);
            let _e633 = textureSampleLevel(environmentMapTexture, environmentMapSampler, ((_e625.xy + _e627) / vec2<f32>(vec2<i32>(_e629))), 0f);
            moments = _e633.xy;
            let _e635 = range;
            let _e637 = moments[0u];
            if (_e635 > _e637) {
                let _e640 = moments[1u];
                let _e642 = moments[0u];
                let _e644 = moments[0u];
                variance = abs((_e640 - (_e642 * _e644)));
                let _e648 = range;
                let _e650 = moments[0u];
                past = (_e648 - _e650);
                let _e652 = variance;
                let _e653 = variance;
                let _e654 = past;
                let _e655 = past;
                seen = (_e652 / max((_e653 + (_e654 * _e655)), 0.00000001f));
                let _e660 = seen;
                let _e661 = seen;
                let _e663 = seen;
                let _e666 = weight_1;
                weight_1 = (_e666 * max(((_e660 * _e661) * _e663), 0.0001f));
            }
            let _e668 = x_1;
            param_78 = (_e668 + 3i);
            let _e670 = y_1;
            param_79 = _e670;
            let _e671 = bakedTexel_u0028_i1_u003b_i1_u003b((&param_78), (&param_79));
            if (_e671.x < 0.5f) {
                let _e674 = weight_1;
                weight_1 = (_e674 * 0.001f);
            }
            let _e676 = weight_1;
            let _e677 = x_1;
            param_80 = _e677;
            let _e678 = y_1;
            param_81 = _e678;
            let _e679 = bakedTexel_u0028_i1_u003b_i1_u003b((&param_80), (&param_81));
            let _e680 = across;
            let _e682 = x_1;
            param_82 = (_e682 + 1i);
            let _e684 = y_1;
            param_83 = _e684;
            let _e685 = bakedTexel_u0028_i1_u003b_i1_u003b((&param_82), (&param_83));
            let _e686 = across;
            let _e688 = x_1;
            param_84 = (_e688 + 2i);
            let _e690 = y_1;
            param_85 = _e690;
            let _e691 = bakedTexel_u0028_i1_u003b_i1_u003b((&param_84), (&param_85));
            let _e692 = across;
            let _e697 = light_4;
            light_4 = (_e697 + (max(vec3<f32>(dot(_e679, _e680), dot(_e685, _e686), dot(_e691, _e692)), vec3<f32>(0f, 0f, 0f)) * _e676));
            let _e699 = weight_1;
            let _e700 = total;
            total = (_e700 + _e699);
            continue;
        } else {
            break;
        }
        continuing {
            let _e702 = i_5;
            i_5 = (_e702 + 1i);
        }
    }
    let _e704 = light_4;
    let _e705 = total;
    let _e708 = (_e704 / vec3(max(_e705, 0.000000000001f)));
    let _e709 = inside_3;
    return vec4<f32>(_e708.x, _e708.y, _e708.z, _e709);
}

fn lightmapLight_u0028_vf3_u003b(n_9: ptr<function, vec3<f32>>) -> vec3<f32> {
    var chart: i32;
    var width: i32;
    var place: vec4<f32>;
    var param_86: i32;
    var param_87: i32;
    var at_3: vec2<f32>;
    var size_3: vec2<f32>;
    var light_5: vec3<f32>;
    var from_1: vec3<f32>;
    var flatLight: f32;
    var param_88: vec3<f32>;
    var param_89: vec3<f32>;

    let _e395 = lightmapCoord_1[2u];
    chart = i32((_e395 + 0.5f));
    let _e401 = unnamed.bakedLight[0i][2u];
    width = i32(_e401);
    let _e403 = chart;
    let _e404 = width;
    let _e415 = unnamed.bakedLight[2i][3u];
    let _e417 = chart;
    let _e418 = width;
    param_86 = (_e403 - (i32(floor((f32(_e403) / f32(_e404)))) * _e404));
    param_87 = (i32(_e415) + (_e417 / _e418));
    let _e421 = bakedTexel_u0028_i1_u003b_i1_u003b((&param_86), (&param_87));
    place = _e421;
    let _e424 = unnamed.bakedLight[0i];
    let _e426 = place;
    let _e431 = lightmapCoord_1;
    let _e434 = place;
    at_3 = (((_e424.xy + _e426.xy) + vec2(0.5f)) + (clamp(_e431.xy, vec2<f32>(0f, 0f), vec2<f32>(1f, 1f)) * (_e434.zw - vec2(1f))));
    let _e440 = textureDimensions(environmentMapTexture, 0i);
    size_3 = vec2<f32>(vec2<i32>(_e440));
    let _e443 = at_3;
    let _e444 = size_3;
    let _e446 = textureSampleLevel(environmentMapTexture, environmentMapSampler, (_e443 / _e444), 0f);
    light_5 = _e446.xyz;
    let _e448 = at_3;
    let _e452 = unnamed.bakedLight[0i][3u];
    let _e455 = size_3;
    let _e457 = textureSampleLevel(environmentMapTexture, environmentMapSampler, ((_e448 + vec2<f32>(0f, _e452)) / _e455), 0f);
    from_1 = _e457.xyz;
    let _e459 = from_1;
    let _e460 = surfaceNormal_1;
    param_88 = _e460;
    let _e461 = (*n_9);
    param_89 = _e461;
    let _e462 = unitOr_u0028_vf3_u003b_vf3_u003b((&param_88), (&param_89));
    flatLight = (1f + max(dot(_e459, _e462), 0f));
    let _e466 = light_5;
    let _e467 = from_1;
    let _e468 = (*n_9);
    let _e471 = flatLight;
    return (_e466 * clamp(((1f + dot(_e467, _e468)) / _e471), 0f, 2f));
}

fn bakedIrradiance_u0028_vf3_u003b_vf3_u003b(n_10: ptr<function, vec3<f32>>, v_5: ptr<function, vec3<f32>>) -> vec4<f32> {
    var local_14: vec4<f32>;
    var param_90: vec3<f32>;
    var param_91: vec3<f32>;
    var param_92: vec3<f32>;
    var phi_5160_: bool;

    phi_5160_ = NO_BAKED_LIGHT;
    if !(NO_BAKED_LIGHT) {
        let _e391 = unnamed.bakedLight[0i][2u];
        phi_5160_ = (_e391 < 0.5f);
    }
    let _e394 = phi_5160_;
    if _e394 {
        return vec4<f32>(0f, 0f, 0f, 0f);
    }
    let _e397 = unnamed.skyLight[1i];
    let _e398 = _e397.xyz;
    let _e404 = lightmapCoord_1[2u];
    if (_e404 > -0.5f) {
        let _e406 = (*n_10);
        param_90 = _e406;
        let _e407 = lightmapLight_u0028_vf3_u003b((&param_90));
        local_14 = vec4<f32>(_e407.x, _e407.y, _e407.z, 1f);
    } else {
        let _e412 = (*n_10);
        param_91 = _e412;
        let _e413 = (*v_5);
        param_92 = _e413;
        let _e414 = probeLight_u0028_vf3_u003b_vf3_u003b((&param_91), (&param_92));
        local_14 = _e414;
    }
    let _e415 = local_14;
    return (vec4<f32>(_e398.x, _e398.y, _e398.z, 1f) * _e415);
}

fn screenOcclusion_u0028_() -> f32 {
    var phi_4641_: bool;

    phi_4641_ = NO_SCREEN_OCCLUSION;
    if !(NO_SCREEN_OCCLUSION) {
        let _e385 = unnamed.reflectionData[3i][0u];
        phi_4641_ = (_e385 < 0.5f);
    }
    let _e388 = phi_4641_;
    if _e388 {
        return 1f;
    }
    let _e389 = gl_FragCoord_1;
    let _e392 = textureLoad(ambientOcclusionTexture, vec2<i32>(_e389.xy), 0i);
    return _e392.x;
}

fn historyUV_u0028_vf3_u003b(ndc_3: ptr<function, vec3<f32>>) -> vec2<f32> {
    var uv_4: vec2<f32>;

    let _e383 = (*ndc_3);
    uv_4 = ((_e383.xy * 0.5f) + vec2(0.5f));
    let _e389 = uv_4[1u];
    uv_4[1u] = (1f - _e389);
    let _e392 = uv_4;
    return _e392;
}

fn screenReflection_u0028_vf3_u003b_vf3_u003b_f1_u003b(n_11: ptr<function, vec3<f32>>, v_6: ptr<function, vec3<f32>>, roughness_2: ptr<function, f32>) -> vec4<f32> {
    var settings: vec4<f32>;
    var history: vec4<f32>;
    var r_1: vec3<f32>;
    var reach_2: f32;
    var thickness: f32;
    var steps: i32;
    var eyeDistance: f32;
    var start_1: vec3<f32>;
    var last_1: f32;
    var found: f32;
    var k_1: i32;
    var f_3: f32;
    var t_3: f32;
    var q_15: vec3<f32>;
    var clip_1: vec4<f32>;
    var ndc_4: vec3<f32>;
    var d_5: f32;
    var param_93: vec3<f32>;
    var h_1: vec4<f32>;
    var gap_2: f32;
    var lo_3: f32;
    var hi_3: f32;
    var k_2: i32;
    var mid: f32;
    var clip_2: vec4<f32>;
    var ndc_5: vec3<f32>;
    var d_6: f32;
    var param_94: vec3<f32>;
    var clip_3: vec4<f32>;
    var ndc_6: vec3<f32>;
    var uv_5: vec2<f32>;
    var param_95: vec3<f32>;
    var d_7: f32;
    var h_2: vec4<f32>;
    var hit_2: vec3<f32>;
    var before: vec4<f32>;
    var previous_1: vec3<f32>;
    var back: vec2<f32>;
    var param_96: vec3<f32>;
    var pd: f32;
    var ph: vec4<f32>;
    var tolerance: f32;
    var size_4: vec2<f32>;
    var limit_1: vec2<f32>;
    var c_8: vec3<f32>;
    var spread: f32;
    var o: vec2<f32>;
    var param_97: vec3<f32>;
    var edge_2: vec2<f32>;
    var confidence: f32;
    var phi_4046_: bool;
    var phi_4053_: bool;
    var phi_4061_: bool;
    var phi_4068_: bool;
    var phi_4172_: bool;
    var phi_4193_: bool;

    let _e436 = unnamed.reflectionData[0i];
    settings = _e436;
    let _e439 = unnamed.reflectionData[1i];
    history = _e439;
    phi_4046_ = NO_SCREEN_REFLECTIONS;
    if !(NO_SCREEN_REFLECTIONS) {
        let _e444 = unnamed.reflectionData[3i][1u];
        phi_4046_ = (_e444 < 0.5f);
    }
    let _e447 = phi_4046_;
    phi_4053_ = _e447;
    if !(_e447) {
        let _e450 = history[2u];
        phi_4053_ = (_e450 < 0.5f);
    }
    let _e453 = phi_4053_;
    phi_4061_ = _e453;
    if !(_e453) {
        let _e455 = (*roughness_2);
        let _e457 = history[0u];
        phi_4061_ = (_e455 >= _e457);
    }
    let _e460 = phi_4061_;
    phi_4068_ = _e460;
    if !(_e460) {
        let _e463 = settings[0u];
        phi_4068_ = (_e463 <= 0f);
    }
    let _e466 = phi_4068_;
    if _e466 {
        return vec4<f32>(0f, 0f, 0f, 0f);
    }
    let _e467 = (*v_6);
    let _e469 = (*n_11);
    r_1 = reflect(-(_e467), _e469);
    let _e472 = settings[1u];
    reach_2 = _e472;
    let _e474 = settings[3u];
    thickness = _e474;
    let _e476 = settings[2u];
    steps = i32(_e476);
    let _e479 = unnamed_1.camera;
    let _e481 = world_1;
    eyeDistance = distance(_e479.xyz, _e481);
    let _e483 = world_1;
    let _e484 = (*n_11);
    let _e485 = eyeDistance;
    start_1 = (_e483 + (_e484 * max(0.01f, (0.002f * _e485))));
    last_1 = 0f;
    found = -1f;
    k_1 = 1i;
    loop {
        let _e490 = k_1;
        if (_e490 <= 64i) {
            let _e492 = k_1;
            let _e493 = steps;
            if (_e492 > _e493) {
                break;
            }
            let _e495 = k_1;
            let _e497 = steps;
            f_3 = (f32(_e495) / f32(_e497));
            let _e500 = reach_2;
            let _e501 = f_3;
            let _e503 = f_3;
            t_3 = ((_e500 * _e501) * _e503);
            let _e505 = start_1;
            let _e506 = r_1;
            let _e507 = t_3;
            q_15 = (_e505 + (_e506 * _e507));
            let _e512 = unnamed.reflectionMatrices[0i];
            let _e513 = q_15;
            clip_1 = (_e512 * vec4<f32>(_e513.x, _e513.y, _e513.z, 1f));
            let _e520 = clip_1[3u];
            if (_e520 <= 0f) {
                break;
            }
            let _e522 = clip_1;
            let _e525 = clip_1[3u];
            ndc_4 = (_e522.xyz / vec3(_e525));
            let _e528 = ndc_4;
            let _e532 = any((abs(_e528.xy) > vec2<f32>(1f, 1f)));
            phi_4172_ = _e532;
            if !(_e532) {
                let _e535 = ndc_4[2u];
                phi_4172_ = (_e535 > 1f);
            }
            let _e538 = phi_4172_;
            if _e538 {
                break;
            }
            let _e539 = ndc_4;
            param_93 = _e539;
            let _e540 = historyUV_u0028_vf3_u003b((&param_93));
            let _e541 = textureSampleLevel(sceneDepthTexture, sceneDepthSampler, _e540, 0f);
            d_5 = _e541.x;
            let _e543 = d_5;
            let _e544 = (_e543 < 0.9999998f);
            phi_4193_ = _e544;
            if _e544 {
                let _e545 = d_5;
                let _e547 = ndc_4[2u];
                phi_4193_ = (_e545 < _e547);
            }
            let _e550 = phi_4193_;
            if _e550 {
                let _e553 = unnamed.reflectionMatrices[1i];
                let _e554 = ndc_4;
                let _e555 = _e554.xy;
                let _e556 = d_5;
                h_1 = (_e553 * vec4<f32>(_e555.x, _e555.y, _e556, 1f));
                let _e562 = unnamed_1.camera;
                let _e564 = q_15;
                let _e567 = unnamed_1.camera;
                let _e569 = h_1;
                let _e572 = h_1[3u];
                gap_2 = (distance(_e562.xyz, _e564) - distance(_e567.xyz, (_e569.xyz / vec3(_e572))));
                let _e577 = gap_2;
                let _e578 = thickness;
                let _e579 = t_3;
                let _e580 = last_1;
                if (_e577 < (_e578 + (_e579 - _e580))) {
                    let _e584 = t_3;
                    found = _e584;
                    break;
                }
            }
            let _e585 = t_3;
            last_1 = _e585;
            continue;
        } else {
            break;
        }
        continuing {
            let _e586 = k_1;
            k_1 = (_e586 + 1i);
        }
    }
    let _e588 = found;
    if (_e588 < 0f) {
        return vec4<f32>(0f, 0f, 0f, 0f);
    }
    let _e590 = last_1;
    lo_3 = _e590;
    let _e591 = found;
    hi_3 = _e591;
    k_2 = 0i;
    loop {
        let _e592 = k_2;
        if (_e592 < 6i) {
            let _e594 = lo_3;
            let _e595 = hi_3;
            mid = (0.5f * (_e594 + _e595));
            let _e600 = unnamed.reflectionMatrices[0i];
            let _e601 = start_1;
            let _e602 = r_1;
            let _e603 = mid;
            let _e605 = (_e601 + (_e602 * _e603));
            clip_2 = (_e600 * vec4<f32>(_e605.x, _e605.y, _e605.z, 1f));
            let _e611 = clip_2;
            let _e614 = clip_2[3u];
            ndc_5 = (_e611.xyz / vec3(_e614));
            let _e617 = ndc_5;
            param_94 = _e617;
            let _e618 = historyUV_u0028_vf3_u003b((&param_94));
            let _e619 = textureSampleLevel(sceneDepthTexture, sceneDepthSampler, _e618, 0f);
            d_6 = _e619.x;
            let _e621 = d_6;
            let _e623 = ndc_5[2u];
            if (_e621 < _e623) {
                let _e625 = mid;
                hi_3 = _e625;
            } else {
                let _e626 = mid;
                lo_3 = _e626;
            }
            continue;
        } else {
            break;
        }
        continuing {
            let _e627 = k_2;
            k_2 = (_e627 + 1i);
        }
    }
    let _e631 = unnamed.reflectionMatrices[0i];
    let _e632 = start_1;
    let _e633 = r_1;
    let _e634 = hi_3;
    let _e636 = (_e632 + (_e633 * _e634));
    clip_3 = (_e631 * vec4<f32>(_e636.x, _e636.y, _e636.z, 1f));
    let _e642 = clip_3;
    let _e645 = clip_3[3u];
    ndc_6 = (_e642.xyz / vec3(_e645));
    let _e648 = ndc_6;
    param_95 = _e648;
    let _e649 = historyUV_u0028_vf3_u003b((&param_95));
    uv_5 = _e649;
    let _e650 = uv_5;
    let _e651 = textureSampleLevel(sceneDepthTexture, sceneDepthSampler, _e650, 0f);
    d_7 = _e651.x;
    let _e653 = d_7;
    if (_e653 >= 0.9999998f) {
        return vec4<f32>(0f, 0f, 0f, 0f);
    }
    let _e657 = unnamed.reflectionMatrices[1i];
    let _e658 = ndc_6;
    let _e659 = _e658.xy;
    let _e660 = d_7;
    h_2 = (_e657 * vec4<f32>(_e659.x, _e659.y, _e660, 1f));
    let _e665 = h_2;
    let _e668 = h_2[3u];
    hit_2 = (_e665.xyz / vec3(_e668));
    let _e673 = unnamed.reflectionMatrices[2i];
    let _e674 = hit_2;
    before = (_e673 * vec4<f32>(_e674.x, _e674.y, _e674.z, 1f));
    let _e681 = before[3u];
    if (_e681 <= 0f) {
        return vec4<f32>(0f, 0f, 0f, 0f);
    }
    let _e683 = before;
    let _e686 = before[3u];
    previous_1 = (_e683.xyz / vec3(_e686));
    let _e689 = previous_1;
    if any((abs(_e689.xy) > vec2<f32>(1f, 1f))) {
        return vec4<f32>(0f, 0f, 0f, 0f);
    }
    let _e694 = previous_1;
    param_96 = _e694;
    let _e695 = historyUV_u0028_vf3_u003b((&param_96));
    back = _e695;
    let _e696 = back;
    let _e697 = textureSampleLevel(previousDepthTexture, previousDepthSampler, _e696, 0f);
    pd = _e697.x;
    let _e699 = pd;
    if (_e699 >= 0.9999998f) {
        return vec4<f32>(0f, 0f, 0f, 0f);
    }
    let _e703 = unnamed.reflectionMatrices[3i];
    let _e704 = previous_1;
    let _e705 = _e704.xy;
    let _e706 = pd;
    ph = (_e703 * vec4<f32>(_e705.x, _e705.y, _e706, 1f));
    let _e711 = thickness;
    let _e714 = unnamed_1.camera;
    let _e716 = hit_2;
    tolerance = max((0.5f * _e711), (0.02f * distance(_e714.xyz, _e716)));
    let _e720 = ph;
    let _e723 = ph[3u];
    let _e726 = hit_2;
    let _e728 = tolerance;
    if (distance((_e720.xyz / vec3(_e723)), _e726) > _e728) {
        return vec4<f32>(0f, 0f, 0f, 0f);
    }
    let _e730 = textureDimensions(reflectionHistoryTexture, 0i);
    size_4 = vec2<f32>(vec2<i32>(_e730));
    let _e733 = size_4;
    limit_1 = (vec2(1f) - (vec2(0.5f) / _e733));
    let _e738 = back;
    let _e739 = size_4;
    let _e742 = limit_1;
    let _e744 = textureSampleLevel(reflectionHistoryTexture, reflectionHistorySampler, clamp(_e738, (vec2(0.5f) / _e739), _e742), 0f);
    c_8 = _e744.xyz;
    let _e746 = (*roughness_2);
    let _e747 = (*roughness_2);
    let _e749 = hi_3;
    let _e752 = unnamed_1.camera;
    let _e754 = hit_2;
    spread = min((((_e746 * _e747) * _e749) / max(distance(_e752.xyz, _e754), 0.1f)), 0.05f);
    let _e759 = spread;
    let _e761 = size_4[1u];
    if ((_e759 * _e761) >= 1f) {
        let _e764 = spread;
        let _e766 = size_4[1u];
        let _e769 = size_4[0u];
        let _e771 = spread;
        o = vec2<f32>(((_e764 * _e766) / _e769), _e771);
        let _e773 = back;
        let _e774 = o;
        let _e776 = size_4;
        let _e779 = limit_1;
        let _e781 = textureSampleLevel(reflectionHistoryTexture, reflectionHistorySampler, clamp((_e773 + _e774), (vec2(0.5f) / _e776), _e779), 0f);
        let _e783 = c_8;
        c_8 = (_e783 + _e781.xyz);
        let _e785 = back;
        let _e786 = o;
        let _e788 = size_4;
        let _e791 = limit_1;
        let _e793 = textureSampleLevel(reflectionHistoryTexture, reflectionHistorySampler, clamp((_e785 - _e786), (vec2(0.5f) / _e788), _e791), 0f);
        let _e795 = c_8;
        c_8 = (_e795 + _e793.xyz);
        let _e797 = back;
        let _e799 = o[0u];
        let _e801 = o[1u];
        let _e805 = size_4;
        let _e808 = limit_1;
        let _e810 = textureSampleLevel(reflectionHistoryTexture, reflectionHistorySampler, clamp((_e797 + vec2<f32>(_e799, -(_e801))), (vec2(0.5f) / _e805), _e808), 0f);
        let _e812 = c_8;
        c_8 = (_e812 + _e810.xyz);
        let _e814 = back;
        let _e816 = o[0u];
        let _e819 = o[1u];
        let _e822 = size_4;
        let _e825 = limit_1;
        let _e827 = textureSampleLevel(reflectionHistoryTexture, reflectionHistorySampler, clamp((_e814 + vec2<f32>(-(_e816), _e819)), (vec2(0.5f) / _e822), _e825), 0f);
        let _e829 = c_8;
        c_8 = (_e829 + _e827.xyz);
        let _e831 = c_8;
        c_8 = (_e831 * 0.2f);
    }
    let _e834 = surfaceMode[1u];
    if (_e834 < 0.5f) {
        let _e836 = c_8;
        param_97 = _e836;
        let _e837 = srgbToLinear_u0028_vf3_u003b((&param_97));
        c_8 = _e837;
    }
    let _e840 = unnamed_1.sun[3u];
    let _e842 = c_8;
    c_8 = (_e842 / vec3(max(_e840, 0.000001f)));
    let _e845 = uv_5;
    let _e846 = uv_5;
    let _e850 = back;
    let _e851 = back;
    edge_2 = min(min(_e845, (vec2(1f) - _e846)), min(_e850, (vec2(1f) - _e851)));
    let _e857 = edge_2[0u];
    let _e859 = edge_2[1u];
    confidence = smoothstep(0f, 0.06f, min(_e857, _e859));
    let _e862 = hi_3;
    let _e863 = reach_2;
    let _e867 = confidence;
    confidence = (_e867 * (1f - smoothstep(0.75f, 1f, (_e862 / _e863))));
    let _e870 = history[0u];
    let _e873 = history[0u];
    let _e874 = (*roughness_2);
    let _e877 = confidence;
    confidence = (_e877 * (1f - smoothstep((0.7f * _e870), _e873, _e874)));
    let _e879 = r_1;
    let _e880 = (*v_6);
    let _e884 = confidence;
    confidence = (_e884 * (1f - smoothstep(0.55f, 0.9f, dot(_e879, _e880))));
    let _e886 = c_8;
    let _e887 = max(_e886, vec3<f32>(0f, 0f, 0f));
    let _e888 = confidence;
    let _e890 = settings[0u];
    return vec4<f32>(_e887.x, _e887.y, _e887.z, (_e888 * _e890));
}

fn indirectLight_u0028_vf3_u003b_f1_u003b_f1_u003b_f1_u003b_vf3_u003b_vf3_u003b_vf3_u003b(base_2: ptr<function, vec3<f32>>, metallic_1: ptr<function, f32>, roughness_3: ptr<function, f32>, ao_1: ptr<function, f32>, n_12: ptr<function, vec3<f32>>, v_7: ptr<function, vec3<f32>>, reflection_1: ptr<function, vec3<f32>>) -> vec3<f32> {
    var intensity: f32;
    var traced: vec4<f32>;
    var param_98: vec3<f32>;
    var param_99: vec3<f32>;
    var param_100: f32;
    var baked: vec4<f32>;
    var param_101: vec3<f32>;
    var param_102: vec3<f32>;
    var ambient: vec3<f32>;
    var nv: f32;
    var c0_: vec4<f32>;
    var c1_: vec4<f32>;
    var q_16: vec4<f32>;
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
    var i_6: i32;
    var w: f32;
    var param_103: i32;
    var param_104: vec3<f32>;
    var scale: f32;
    var param_105: i32;
    var param_106: vec3<f32>;
    var param_107: vec3<f32>;
    var param_108: vec3<f32>;
    var param_109: f32;
    var param_110: vec2<f32>;
    var param_111: f32;
    var param_112: f32;
    var param_113: vec2<f32>;
    var param_114: vec3<f32>;
    var param_115: f32;
    var param_116: vec2<f32>;
    var param_117: f32;
    var param_118: vec2<f32>;
    var param_119: vec3<f32>;
    var param_120: f32;
    var param_121: vec2<f32>;
    var param_122: f32;
    var param_123: f32;
    var param_124: vec2<f32>;
    var param_125: vec3<f32>;
    var param_126: f32;
    var param_127: vec2<f32>;
    var param_128: f32;
    var param_129: vec2<f32>;
    var dark: f32;
    var lut: vec2<f32>;
    var param_130: vec2<f32>;
    var param_131: f32;
    var ab_1: vec2<f32>;
    var f0_: vec3<f32>;
    var f_4: vec3<f32>;

    let _e451 = unnamed.localLights[0i][1u];
    intensity = _e451;
    (*reflection_1) = vec3<f32>(0f, 0f, 0f);
    let _e452 = (*n_12);
    param_98 = _e452;
    let _e453 = (*v_7);
    param_99 = _e453;
    let _e454 = (*roughness_3);
    param_100 = _e454;
    let _e455 = screenReflection_u0028_vf3_u003b_vf3_u003b_f1_u003b((&param_98), (&param_99), (&param_100));
    traced = _e455;
    let _e456 = screenOcclusion_u0028_();
    let _e457 = (*ao_1);
    (*ao_1) = (_e457 * _e456);
    let _e459 = (*n_12);
    param_101 = _e459;
    let _e460 = (*v_7);
    param_102 = _e460;
    let _e461 = bakedIrradiance_u0028_vf3_u003b_vf3_u003b((&param_101), (&param_102));
    baked = _e461;
    let _e462 = intensity;
    if (_e462 < 0f) {
        let _e464 = baked;
        let _e467 = baked[3u];
        let _e470 = (*base_2);
        let _e472 = (*metallic_1);
        ambient = ((mix(vec3<f32>(0.12f, 0.12f, 0.12f), _e464.xyz, vec3(_e467)) * _e470) * (1f - _e472));
        let _e476 = traced[3u];
        if (_e476 > 0f) {
            let _e478 = (*n_12);
            let _e479 = (*v_7);
            nv = clamp(dot(_e478, _e479), 0f, 1f);
            c0_ = vec4<f32>(-1f, -0.0275f, -0.572f, 0.022f);
            c1_ = vec4<f32>(1f, 0.0425f, 1.04f, -0.04f);
            let _e482 = (*roughness_3);
            let _e483 = c0_;
            let _e485 = c1_;
            q_16 = ((_e483 * _e482) + _e485);
            let _e488 = q_16[0u];
            let _e490 = q_16[0u];
            let _e492 = nv;
            let _e497 = q_16[0u];
            let _e500 = q_16[1u];
            a004_ = ((min((_e488 * _e490), exp2((-9.28f * _e492))) * _e497) + _e500);
            let _e502 = a004_;
            let _e504 = q_16;
            ab = ((vec2<f32>(-1.04f, 1.04f) * _e502) + _e504.zw);
            let _e507 = traced;
            let _e510 = traced[3u];
            let _e512 = (*base_2);
            let _e513 = (*metallic_1);
            let _e517 = ab[0u];
            let _e520 = ab[1u];
            let _e524 = (*ao_1);
            (*reflection_1) = (((_e507.xyz * _e510) * ((mix(vec3<f32>(0.04f, 0.04f, 0.04f), _e512, vec3(_e513)) * _e517) + vec3(_e520))) * _e524);
        }
        let _e526 = ambient;
        let _e527 = (*ao_1);
        let _e529 = (*reflection_1);
        return ((_e526 * _e527) + _e529);
    }
    let _e534 = unnamed.reflectionData[2i][1u];
    layers = max(_e534, 1f);
    let _e536 = layers;
    grid_2 = vec2<f32>(6f, (8f * _e536));
    let _e539 = textureDimensions(environmentMapTexture, 0i);
    pitch_3 = (f32(vec2<i32>(_e539).x) / 6f);
    let _e547 = unnamed.bakedLight[3i][3u];
    if (_e547 > 0f) {
        let _e552 = unnamed.bakedLight[3i][3u];
        pitch_3 = _e552;
        let _e553 = textureDimensions(environmentMapTexture, 0i);
        let _e556 = pitch_3;
        grid_2 = (vec2<f32>(vec2<i32>(_e553)) / vec2(_e556));
    }
    let _e559 = (*v_7);
    let _e561 = (*n_12);
    r_2 = reflect(-(_e559), _e561);
    prefiltered = vec3<f32>(0f, 0f, 0f);
    irradianceOverPi = vec3<f32>(0f, 0f, 0f);
    rest = 1f;
    let _e566 = unnamed.reflectionData[2i][0u];
    probes = i32(_e566);
    if NO_PROBES {
        probes = 0i;
    }
    i_6 = 0i;
    loop {
        let _e568 = i_6;
        if (_e568 < 4i) {
            let _e570 = i_6;
            let _e571 = probes;
            let _e573 = rest;
            if ((_e570 >= _e571) || (_e573 <= 0f)) {
                break;
            }
            let _e576 = i_6;
            param_103 = _e576;
            let _e577 = world_1;
            param_104 = _e577;
            let _e578 = probeWeight_u0028_i1_u003b_vf3_u003b((&param_103), (&param_104));
            let _e579 = rest;
            w = min(_e578, _e579);
            let _e581 = w;
            if (_e581 <= 0f) {
                continue;
            }
            let _e583 = w;
            let _e584 = i_6;
            let _e590 = unnamed.reflectionData[(5i + (2i * _e584))][3u];
            scale = (_e583 * _e590);
            let _e592 = scale;
            let _e593 = i_6;
            param_105 = _e593;
            let _e594 = world_1;
            param_106 = _e594;
            let _e595 = r_2;
            param_107 = _e595;
            let _e596 = probeDirection_u0028_i1_u003b_vf3_u003b_vf3_u003b((&param_105), (&param_106), (&param_107));
            param_108 = _e596;
            let _e597 = pitch_3;
            param_109 = _e597;
            let _e598 = cubeFace_u0028_vf3_u003b_f1_u003b((&param_108), (&param_109));
            let _e599 = i_6;
            param_110 = _e598;
            param_111 = f32((_e599 + 1i));
            let _e602 = (*roughness_3);
            param_112 = _e602;
            let _e603 = grid_2;
            param_113 = _e603;
            let _e604 = layerSpecular_u0028_vf2_u003b_f1_u003b_f1_u003b_vf2_u003b((&param_110), (&param_111), (&param_112), (&param_113));
            let _e606 = prefiltered;
            prefiltered = (_e606 + (_e604 * _e592));
            let _e608 = scale;
            let _e609 = (*n_12);
            param_114 = _e609;
            let _e610 = pitch_3;
            param_115 = _e610;
            let _e611 = cubeFace_u0028_vf3_u003b_f1_u003b((&param_114), (&param_115));
            let _e612 = i_6;
            param_116 = _e611;
            param_117 = f32((_e612 + 1i));
            let _e615 = grid_2;
            param_118 = _e615;
            let _e616 = layerDiffuse_u0028_vf2_u003b_f1_u003b_vf2_u003b((&param_116), (&param_117), (&param_118));
            let _e618 = irradianceOverPi;
            irradianceOverPi = (_e618 + (_e616 * _e608));
            let _e620 = w;
            let _e621 = rest;
            rest = (_e621 - _e620);
            continue;
        } else {
            break;
        }
        continuing {
            let _e623 = i_6;
            i_6 = (_e623 + 1i);
        }
    }
    let _e625 = rest;
    if (_e625 > 0f) {
        let _e627 = rest;
        let _e628 = intensity;
        let _e630 = r_2;
        param_119 = _e630;
        let _e631 = pitch_3;
        param_120 = _e631;
        let _e632 = environmentFace_u0028_vf3_u003b_f1_u003b((&param_119), (&param_120));
        param_121 = _e632;
        param_122 = 0f;
        let _e633 = (*roughness_3);
        param_123 = _e633;
        let _e634 = grid_2;
        param_124 = _e634;
        let _e635 = layerSpecular_u0028_vf2_u003b_f1_u003b_f1_u003b_vf2_u003b((&param_121), (&param_122), (&param_123), (&param_124));
        let _e637 = prefiltered;
        prefiltered = (_e637 + (_e635 * (_e627 * _e628)));
        let _e639 = rest;
        let _e640 = intensity;
        let _e642 = (*n_12);
        param_125 = _e642;
        let _e643 = pitch_3;
        param_126 = _e643;
        let _e644 = environmentFace_u0028_vf3_u003b_f1_u003b((&param_125), (&param_126));
        param_127 = _e644;
        param_128 = 0f;
        let _e645 = grid_2;
        param_129 = _e645;
        let _e646 = layerDiffuse_u0028_vf2_u003b_f1_u003b_vf2_u003b((&param_127), (&param_128), (&param_129));
        let _e648 = irradianceOverPi;
        irradianceOverPi = (_e648 + (_e646 * (_e639 * _e640)));
    }
    let _e651 = baked[3u];
    if (_e651 > 0f) {
        let _e653 = baked;
        let _e656 = irradianceOverPi;
        dark = min(1f, (dot(_e653.xyz, vec3<f32>(0.2126f, 0.7152f, 0.0722f)) / max(dot(_e656, vec3<f32>(0.2126f, 0.7152f, 0.0722f)), 0.0001f)));
        let _e661 = dark;
        let _e663 = baked[3u];
        let _e665 = prefiltered;
        prefiltered = (_e665 * mix(1f, _e661, _e663));
        let _e667 = irradianceOverPi;
        let _e668 = baked;
        let _e671 = baked[3u];
        irradianceOverPi = mix(_e667, _e668.xyz, vec3(_e671));
    }
    let _e674 = prefiltered;
    let _e675 = traced;
    let _e678 = traced[3u];
    prefiltered = mix(_e674, _e675.xyz, vec3(_e678));
    let _e681 = (*n_12);
    let _e682 = (*v_7);
    let _e685 = (*roughness_3);
    param_130 = vec2<f32>(clamp(dot(_e681, _e682), 0f, 1f), _e685);
    let _e687 = pitch_3;
    param_131 = _e687;
    let _e688 = innerTile_u0028_vf2_u003b_f1_u003b((&param_130), (&param_131));
    lut = _e688;
    let _e689 = lut;
    let _e691 = grid_2;
    let _e693 = textureSampleLevel(environmentMapTexture, environmentMapSampler, ((_e689 + vec2<f32>(0f, 7f)) / _e691), 0f);
    ab_1 = _e693.xy;
    let _e695 = (*base_2);
    let _e696 = (*metallic_1);
    f0_ = mix(vec3<f32>(0.04f, 0.04f, 0.04f), _e695, vec3(_e696));
    let _e699 = f0_;
    let _e701 = ab_1[0u];
    let _e704 = ab_1[1u];
    f_4 = ((_e699 * _e701) + vec3(_e704));
    let _e707 = (*ao_1);
    let _e708 = prefiltered;
    let _e710 = f_4;
    (*reflection_1) = ((_e708 * _e707) * _e710);
    let _e712 = (*reflection_1);
    let _e713 = (*ao_1);
    let _e714 = irradianceOverPi;
    let _e716 = (*base_2);
    let _e718 = (*metallic_1);
    let _e721 = f_4;
    return (_e712 + ((((_e714 * _e713) * _e716) * (1f - _e718)) * (vec3(1f) - _e721)));
}

fn localVisibility_u0028_i1_u003b_b1_u003b_vf3_u003b_vf3_u003b_f1_u003b_f1_u003b(slot: ptr<function, i32>, spot: ptr<function, bool>, position: ptr<function, vec3<f32>>, l_3: ptr<function, vec3<f32>>, distanceToLight: ptr<function, f32>, outerCos: ptr<function, f32>) -> f32 {
    var size_5: vec2<f32>;
    var tile_1: vec2<f32>;
    var footprint: f32;
    var normal: vec3<f32>;
    var param_132: vec3<f32>;
    var param_133: vec3<f32>;
    var nl: f32;
    var receiver: vec3<f32>;
    var face_3: i32;
    var local_15: i32;
    var param_134: vec3<f32>;
    var clip_4: vec4<f32>;
    var p_13: vec3<f32>;
    var uv_6: vec2<f32>;
    var texel_2: vec2<f32>;
    var first_1: vec2<f32>;
    var origin_1: vec2<f32>;
    var lo_4: vec2<f32>;
    var hi_4: vec2<f32>;
    var f_5: vec2<f32>;
    var z_2: f32;
    var a_4: f32;
    var b_2: f32;
    var c_9: f32;
    var d_8: f32;
    var phi_3151_: bool;
    var phi_3162_: bool;

    let _e412 = textureDimensions(localShadowMapTexture, 0i);
    size_5 = vec2<f32>(vec2<i32>(_e412));
    let _e415 = size_5;
    tile_1 = (_e415 / vec2<f32>(6f, 4f));
    let _e417 = (*distanceToLight);
    let _e420 = tile_1[0u];
    footprint = ((2f * _e417) / _e420);
    let _e422 = (*spot);
    if _e422 {
        let _e423 = (*outerCos);
        let _e424 = (*outerCos);
        let _e429 = (*outerCos);
        let _e433 = footprint;
        footprint = (_e433 * min(1f, (sqrt(max(0f, (1f - (_e423 * _e424)))) / max(0.001f, _e429))));
    }
    let _e435 = surfaceNormal_1;
    param_132 = _e435;
    param_133 = vec3<f32>(0f, 1f, 0f);
    let _e436 = unitOr_u0028_vf3_u003b_vf3_u003b((&param_132), (&param_133));
    normal = _e436;
    let _e437 = normal;
    let _e438 = (*l_3);
    nl = dot(_e437, _e438);
    let _e440 = nl;
    if (_e440 < 0f) {
        let _e442 = normal;
        normal = -(_e442);
    }
    let _e444 = world_1;
    let _e445 = footprint;
    let _e446 = normal;
    let _e447 = nl;
    let _e448 = nl;
    let _e454 = (*l_3);
    receiver = (_e444 + (((_e446 * sqrt(max(0f, (1f - (_e447 * _e448))))) + (_e454 * 0.125f)) * _e445));
    let _e459 = (*spot);
    if _e459 {
        local_15 = 0i;
    } else {
        let _e460 = receiver;
        let _e461 = (*position);
        param_134 = (_e460 - _e461);
        let _e463 = pointFace_u0028_vf3_u003b((&param_134));
        local_15 = _e463;
    }
    let _e464 = local_15;
    face_3 = _e464;
    let _e465 = (*slot);
    let _e467 = face_3;
    let _e471 = unnamed.localMatrices[((6i * _e465) + _e467)];
    let _e472 = receiver;
    clip_4 = (_e471 * vec4<f32>(_e472.x, _e472.y, _e472.z, 1f));
    let _e479 = clip_4[3u];
    if (_e479 <= 0f) {
        return 1f;
    }
    let _e481 = clip_4;
    let _e484 = clip_4[3u];
    p_13 = (_e481.xyz / vec3(_e484));
    let _e488 = p_13[2u];
    let _e489 = (_e488 < 0f);
    phi_3151_ = _e489;
    if !(_e489) {
        let _e492 = p_13[2u];
        phi_3151_ = (_e492 > 1f);
    }
    let _e495 = phi_3151_;
    phi_3162_ = _e495;
    if !(_e495) {
        let _e497 = p_13;
        phi_3162_ = any((abs(_e497.xy) > vec2<f32>(1.00001f, 1.00001f)));
    }
    let _e503 = phi_3162_;
    if _e503 {
        return 1f;
    }
    let _e504 = p_13;
    uv_6 = ((_e504.xy * 0.5f) + vec2(0.5f));
    let _e510 = uv_6[1u];
    uv_6[1u] = (1f - _e510);
    let _e513 = uv_6;
    let _e514 = tile_1;
    texel_2 = ((_e513 * _e514) - vec2(0.5f));
    let _e518 = texel_2;
    first_1 = (floor(_e518) + vec2(0.5f));
    let _e522 = tile_1;
    let _e523 = face_3;
    let _e525 = (*slot);
    origin_1 = (_e522 * vec2<f32>(f32(_e523), f32(_e525)));
    let _e529 = origin_1;
    let _e530 = first_1;
    let _e531 = tile_1;
    let _e536 = size_5;
    lo_4 = ((_e529 + clamp(_e530, vec2<f32>(0.5f, 0.5f), (_e531 - vec2(0.5f)))) / _e536);
    let _e538 = origin_1;
    let _e539 = first_1;
    let _e542 = tile_1;
    let _e547 = size_5;
    hi_4 = ((_e538 + clamp((_e539 + vec2(1f)), vec2<f32>(0.5f, 0.5f), (_e542 - vec2(0.5f)))) / _e547);
    let _e549 = texel_2;
    f_5 = fract(_e549);
    let _e552 = p_13[2u];
    z_2 = (_e552 - 0.0000005f);
    let _e554 = z_2;
    let _e555 = lo_4;
    let _e556 = textureSampleLevel(localShadowMapTexture, localShadowMapSampler, _e555, 0f);
    a_4 = step(_e554, _e556.x);
    let _e559 = z_2;
    let _e561 = hi_4[0u];
    let _e563 = lo_4[1u];
    let _e565 = textureSampleLevel(localShadowMapTexture, localShadowMapSampler, vec2<f32>(_e561, _e563), 0f);
    b_2 = step(_e559, _e565.x);
    let _e568 = z_2;
    let _e570 = lo_4[0u];
    let _e572 = hi_4[1u];
    let _e574 = textureSampleLevel(localShadowMapTexture, localShadowMapSampler, vec2<f32>(_e570, _e572), 0f);
    c_9 = step(_e568, _e574.x);
    let _e577 = z_2;
    let _e578 = hi_4;
    let _e579 = textureSampleLevel(localShadowMapTexture, localShadowMapSampler, _e578, 0f);
    d_8 = step(_e577, _e579.x);
    let _e582 = a_4;
    let _e583 = b_2;
    let _e585 = f_5[0u];
    let _e587 = c_9;
    let _e588 = d_8;
    let _e590 = f_5[0u];
    let _e593 = f_5[1u];
    return mix(mix(_e582, _e583, _e585), mix(_e587, _e588, _e590), _e593);
}

fn lightTexel_u0028_i1_u003b(index_1: ptr<function, i32>) -> vec4<f32> {
    let _e382 = (*index_1);
    let _e384 = (*index_1);
    let _e388 = textureLoad(localLightDataTexture, vec2<i32>((_e382 & 255i), (_e384 >> u32(8i))), 0i);
    return _e388;
}

fn directBrdf_u0028_vf3_u003b_f1_u003b_f1_u003b_f1_u003b_vf3_u003b_vf3_u003b_vf3_u003b(base_3: ptr<function, vec3<f32>>, metallic_2: ptr<function, f32>, roughness_4: ptr<function, f32>, highlight: ptr<function, f32>, n_13: ptr<function, vec3<f32>>, v_8: ptr<function, vec3<f32>>, l_4: ptr<function, vec3<f32>>) -> vec3<f32> {
    var h_3: vec3<f32>;
    var param_135: vec3<f32>;
    var param_136: vec3<f32>;
    var nl_1: f32;
    var nv_1: f32;
    var nh: f32;
    var vh: f32;
    var alpha: f32;
    var a2_: f32;
    var f_6: f32;
    var distribution: f32;
    var smith: f32;
    var specular: f32;
    var local_16: f32;
    var schlick: f32;
    var dielectric: vec3<f32>;
    var metal: vec3<f32>;

    let _e405 = (*v_8);
    let _e406 = (*l_4);
    param_135 = (_e405 + _e406);
    let _e408 = (*n_13);
    param_136 = _e408;
    let _e409 = unitOr_u0028_vf3_u003b_vf3_u003b((&param_135), (&param_136));
    h_3 = _e409;
    let _e410 = (*n_13);
    let _e411 = (*l_4);
    nl_1 = clamp(dot(_e410, _e411), 0f, 1f);
    let _e414 = (*n_13);
    let _e415 = (*v_8);
    nv_1 = clamp(dot(_e414, _e415), 0f, 1f);
    let _e418 = (*n_13);
    let _e419 = h_3;
    nh = clamp(dot(_e418, _e419), 0f, 1f);
    let _e422 = (*v_8);
    let _e423 = h_3;
    vh = clamp(dot(_e422, _e423), 0f, 1f);
    let _e426 = (*roughness_4);
    let _e427 = (*roughness_4);
    alpha = (_e426 * _e427);
    let _e429 = alpha;
    let _e430 = alpha;
    a2_ = (_e429 * _e430);
    let _e432 = nh;
    let _e433 = nh;
    let _e436 = a2_;
    let _e437 = nh;
    let _e439 = nh;
    f_6 = ((1f - (_e432 * _e433)) + ((_e436 * _e437) * _e439));
    let _e442 = a2_;
    let _e443 = f_6;
    let _e445 = f_6;
    distribution = (_e442 / ((3.1415927f * _e443) * _e445));
    let _e448 = nl_1;
    let _e449 = nv_1;
    let _e450 = nv_1;
    let _e452 = a2_;
    let _e455 = a2_;
    let _e459 = nv_1;
    let _e460 = nl_1;
    let _e461 = nl_1;
    let _e463 = a2_;
    let _e466 = a2_;
    smith = ((_e448 * sqrt((((_e449 * _e450) * (1f - _e452)) + _e455))) + (_e459 * sqrt((((_e460 * _e461) * (1f - _e463)) + _e466))));
    let _e471 = smith;
    if (_e471 > 0f) {
        let _e473 = (*highlight);
        let _e474 = distribution;
        let _e476 = smith;
        local_16 = ((_e473 * _e474) * (0.5f / _e476));
    } else {
        local_16 = 0f;
    }
    let _e479 = local_16;
    specular = _e479;
    let _e480 = vh;
    schlick = pow((1f - _e480), 5f);
    let _e483 = (*base_3);
    let _e486 = specular;
    let _e488 = schlick;
    dielectric = mix((_e483 / vec3(3.1415927f)), vec3(_e486), vec3((0.04f + (0.96f * _e488))));
    let _e493 = (*base_3);
    let _e494 = schlick;
    let _e497 = specular;
    metal = (mix(_e493, vec3<f32>(1f, 1f, 1f), vec3(_e494)) * _e497);
    let _e499 = nl_1;
    let _e501 = dielectric;
    let _e502 = metal;
    let _e503 = (*metallic_2);
    return (mix(_e501, _e502, vec3(_e503)) * (3.1415927f * _e499));
}

fn ripples_u0028_vf2_u003b_f1_u003b(xz_1: ptr<function, vec2<f32>>, time_2: ptr<function, f32>) -> vec2<f32> {
    var slope_1: vec2<f32>;
    var layer_6: i32;
    var p_14: vec2<f32>;
    var cell_1: vec2<f32>;
    var seed: f32;
    var param_137: vec2<f32>;
    var center_2: vec2<f32>;
    var param_138: vec2<f32>;
    var age: f32;
    var d_9: vec2<f32>;
    var r_3: f32;
    var ring: f32;
    var wave: f32;
    var local_17: vec2<f32>;

    slope_1 = vec2<f32>(0f, 0f);
    layer_6 = 0i;
    loop {
        let _e397 = layer_6;
        if (_e397 < 2i) {
            let _e399 = (*xz_1);
            let _e401 = layer_6;
            let _e404 = layer_6;
            p_14 = ((_e399 * 3.1f) + vec2<f32>((f32(_e401) * 17.3f), (f32(_e404) * 7.9f)));
            let _e409 = p_14;
            cell_1 = floor(_e409);
            let _e411 = cell_1;
            let _e412 = layer_6;
            param_137 = (_e411 + vec2((f32(_e412) * 31f)));
            let _e417 = hash21_u0028_vf2_u003b((&param_137));
            seed = _e417;
            let _e418 = cell_1;
            let _e421 = seed;
            let _e422 = cell_1;
            param_138 = (_e422 + vec2(5.7f));
            let _e425 = hash21_u0028_vf2_u003b((&param_138));
            center_2 = ((_e418 + vec2(0.25f)) + (vec2<f32>(_e421, _e425) * 0.5f));
            let _e429 = (*time_2);
            let _e431 = seed;
            age = fract(((_e429 * 1.1f) + (_e431 * 7.3f)));
            let _e435 = p_14;
            let _e436 = center_2;
            d_9 = (_e435 - _e436);
            let _e438 = d_9;
            r_3 = length(_e438);
            let _e440 = r_3;
            let _e441 = age;
            ring = (_e440 - (_e441 * 0.45f));
            let _e444 = ring;
            let _e447 = ring;
            let _e449 = ring;
            let _e454 = age;
            wave = ((sin((_e444 * 42f)) * exp(((-(_e447) * _e449) * 160f))) * (1f - _e454));
            let _e457 = r_3;
            if (_e457 > 0.0001f) {
                let _e459 = d_9;
                let _e460 = r_3;
                let _e463 = wave;
                local_17 = ((_e459 / vec2(_e460)) * _e463);
            } else {
                local_17 = vec2<f32>(0f, 0f);
            }
            let _e465 = local_17;
            let _e466 = slope_1;
            slope_1 = (_e466 + _e465);
            continue;
        } else {
            break;
        }
        continuing {
            let _e468 = layer_6;
            layer_6 = (_e468 + 1i);
        }
    }
    let _e470 = slope_1;
    return (_e470 * 0.5f);
}

fn applyWeather_u0028_vf3_u003b_f1_u003b_f1_u003b_f1_u003b_vf3_u003b_vf3_u003b(base_4: ptr<function, vec3<f32>>, metallic_3: ptr<function, f32>, roughness_5: ptr<function, f32>, ao_2: ptr<function, f32>, n_14: ptr<function, vec3<f32>>, geometric: ptr<function, vec3<f32>>) {
    var boxes: f32;
    var param_139: vec3<f32>;
    var cover_3: f32;
    var param_140: vec3<f32>;
    var param_141: vec3<f32>;
    var param_142: i32;
    var wet: f32;
    var snow: f32;
    var param_143: vec3<f32>;
    var param_144: vec3<f32>;
    var param_145: i32;
    var puddles: f32;
    var rings: f32;
    var up_1: f32;
    var xz_2: vec2<f32>;
    var pattern: f32;
    var param_146: vec2<f32>;
    var param_147: vec2<f32>;
    var param_148: vec2<f32>;
    var w_1: f32;
    var water: f32;
    var slope_2: vec2<f32>;
    var local_18: vec2<f32>;
    var param_149: vec2<f32>;
    var param_150: f32;
    var lying: f32;
    var param_151: vec2<f32>;

    let _e414 = world_1;
    param_139 = _e414;
    let _e415 = shelterCover_u0028_vf3_u003b((&param_139));
    boxes = _e415;
    let _e416 = boxes;
    let _e417 = world_1;
    param_140 = _e417;
    let _e418 = (*geometric);
    param_141 = _e418;
    param_142 = 0i;
    let _e419 = mapCover_u0028_vf3_u003b_vf3_u003b_i1_u003b((&param_140), (&param_141), (&param_142));
    cover_3 = max(_e416, _e419);
    let _e424 = unnamed.weatherData[0i][0u];
    let _e428 = unnamed.weatherData[1i][0u];
    let _e429 = cover_3;
    wet = mix(_e424, _e428, _e429);
    snow = 0f;
    let _e434 = unnamed.weatherData[0i][2u];
    let _e438 = unnamed.weatherData[1i][1u];
    if ((_e434 + _e438) > 0f) {
        let _e444 = unnamed.weatherData[0i][2u];
        let _e448 = unnamed.weatherData[1i][1u];
        let _e449 = boxes;
        let _e450 = world_1;
        param_143 = _e450;
        let _e451 = (*geometric);
        param_144 = _e451;
        param_145 = 1i;
        let _e452 = mapCover_u0028_vf3_u003b_vf3_u003b_i1_u003b((&param_143), (&param_144), (&param_145));
        snow = mix(_e444, _e448, max(_e449, _e452));
    }
    let _e458 = unnamed.weatherData[0i][1u];
    let _e459 = cover_3;
    puddles = (_e458 * (1f - _e459));
    let _e465 = unnamed.weatherData[20i][3u];
    let _e466 = cover_3;
    rings = (_e465 * (1f - _e466));
    let _e470 = (*geometric)[1u];
    up_1 = clamp(_e470, 0f, 1f);
    let _e472 = world_1;
    let _e477 = unnamed.weatherData[2i][3u];
    xz_2 = (_e472.xz / vec2(max(_e477, 0.001f)));
    let _e481 = xz_2;
    param_146 = _e481;
    let _e482 = noise2_u0028_vf2_u003b((&param_146));
    let _e484 = xz_2;
    param_147 = ((_e484 * 2.7f) + vec2(3.1f));
    let _e488 = noise2_u0028_vf2_u003b((&param_147));
    let _e491 = xz_2;
    param_148 = ((_e491 * 7.3f) + vec2(1.7f));
    let _e495 = noise2_u0028_vf2_u003b((&param_148));
    pattern = (((0.62f * _e482) + (0.26f * _e488)) + (0.12f * _e495));
    let _e498 = wet;
    if (_e498 > 0f) {
        let _e500 = wet;
        let _e501 = up_1;
        let _e505 = pattern;
        w_1 = ((_e500 * (0.45f + (0.55f * _e501))) * (0.85f + (0.3f * _e505)));
        let _e509 = w_1;
        w_1 = clamp(_e509, 0f, 1f);
        let _e511 = w_1;
        let _e513 = (*metallic_3);
        let _e517 = (*base_4);
        (*base_4) = (_e517 * (1f - ((0.5f * _e511) * (1f - _e513))));
        let _e519 = (*roughness_5);
        let _e520 = (*roughness_5);
        let _e522 = w_1;
        (*roughness_5) = mix(_e519, min(_e520, 0.12f), _e522);
    }
    let _e524 = puddles;
    let _e526 = up_1;
    if ((_e524 > 0f) && (_e526 > 0.9f)) {
        let _e529 = puddles;
        let _e532 = puddles;
        let _e535 = pattern;
        let _e538 = up_1;
        water = (smoothstep(((1f - _e529) - 0.04f), ((1f - _e532) + 0.04f), (1f - _e535)) * smoothstep(0.9f, 0.97f, _e538));
        let _e541 = water;
        let _e543 = (*metallic_3);
        let _e547 = (*base_4);
        (*base_4) = (_e547 * (1f - ((0.35f * _e541) * (1f - _e543))));
        let _e549 = (*metallic_3);
        let _e550 = water;
        (*metallic_3) = mix(_e549, 0f, _e550);
        let _e552 = (*roughness_5);
        let _e553 = water;
        (*roughness_5) = mix(_e552, 0.02f, _e553);
        let _e555 = (*ao_2);
        let _e556 = water;
        (*ao_2) = mix(_e555, 1f, _e556);
        let _e558 = rings;
        if (_e558 > 0f) {
            let _e560 = rings;
            let _e561 = world_1;
            param_149 = _e561.xz;
            let _e565 = unnamed_1.camera[3u];
            param_150 = _e565;
            let _e566 = ripples_u0028_vf2_u003b_f1_u003b((&param_149), (&param_150));
            local_18 = (_e566 * _e560);
        } else {
            local_18 = vec2<f32>(0f, 0f);
        }
        let _e568 = local_18;
        slope_2 = _e568;
        let _e569 = (*n_14);
        let _e571 = slope_2[0u];
        let _e574 = slope_2[1u];
        let _e578 = water;
        (*n_14) = normalize(mix(_e569, normalize(vec3<f32>(-(_e571), 1f, -(_e574))), vec3(_e578)));
    }
    let _e582 = snow;
    if (_e582 > 0f) {
        let _e584 = up_1;
        let _e586 = snow;
        let _e589 = snow;
        let _e592 = pattern;
        let _e595 = world_1;
        param_151 = (_e595.xz * 9.1f);
        let _e598 = noise2_u0028_vf2_u003b((&param_151));
        lying = (smoothstep(0.35f, 0.8f, _e584) * smoothstep(((1f - _e586) - 0.1f), ((1f - _e589) + 0.1f), ((1f - (0.5f * _e592)) - (0.5f * _e598))));
        let _e603 = lying;
        snowCover = _e603;
        let _e604 = (*base_4);
        let _e605 = lying;
        (*base_4) = mix(_e604, vec3<f32>(0.88f, 0.9f, 0.93f), vec3(_e605));
        let _e608 = (*metallic_3);
        let _e609 = lying;
        (*metallic_3) = mix(_e608, 0f, _e609);
        let _e611 = (*roughness_5);
        let _e612 = lying;
        (*roughness_5) = mix(_e611, 0.7f, _e612);
        let _e614 = (*ao_2);
        let _e615 = lying;
        (*ao_2) = mix(_e614, 1f, _e615);
        let _e617 = (*n_14);
        let _e618 = (*geometric);
        let _e619 = lying;
        (*n_14) = normalize(mix(_e617, _e618, vec3(_e619)));
    }
    return;
}

fn mappedNormal_u0028_vf3_u003b_vf3_u003b(n_15: ptr<function, vec3<f32>>, sampleRGB: ptr<function, vec3<f32>>) -> vec3<f32> {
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
    var local_19: vec3<f32>;
    var param_152: vec3<f32>;
    var param_153: vec3<f32>;

    let _e396 = world_1;
    let _e397 = dpdx(_e396);
    dx = _e397;
    let _e398 = world_1;
    let _e399 = dpdy(_e398);
    dy = _e399;
    let _e400 = coord_1;
    let _e401 = dpdx(_e400);
    uvX = _e401;
    let _e402 = coord_1;
    let _e403 = dpdy(_e402);
    uvY = _e403;
    let _e405 = uvX[0u];
    let _e407 = uvY[1u];
    let _e410 = uvX[1u];
    let _e412 = uvY[0u];
    det_1 = ((_e405 * _e407) - (_e410 * _e412));
    let _e415 = det_1;
    let _e416 = det_1;
    let _e418 = uvX;
    let _e419 = uvX;
    let _e422 = uvY;
    let _e423 = uvY;
    if ((_e415 * _e416) <= ((0.0000000001f * dot(_e418, _e419)) * dot(_e422, _e423))) {
        let _e427 = (*n_15);
        return _e427;
    }
    let _e428 = dx;
    let _e430 = uvY[1u];
    let _e432 = dy;
    let _e434 = uvX[1u];
    let _e437 = det_1;
    du = (((_e428 * _e430) - (_e432 * _e434)) * sign(_e437));
    let _e440 = dy;
    let _e442 = uvX[0u];
    let _e444 = dx;
    let _e446 = uvY[0u];
    let _e449 = det_1;
    dv = (((_e440 * _e442) - (_e444 * _e446)) * sign(_e449));
    let _e452 = du;
    let _e453 = (*n_15);
    let _e454 = (*n_15);
    let _e455 = du;
    tangent = (_e452 - (_e453 * dot(_e454, _e455)));
    let _e459 = tangent;
    let _e460 = tangent;
    let _e462 = du;
    let _e463 = du;
    if (dot(_e459, _e460) <= (0.0000000001f * dot(_e462, _e463))) {
        let _e467 = (*n_15);
        return _e467;
    }
    let _e468 = tangent;
    tangent = normalize(_e468);
    let _e470 = (*n_15);
    let _e471 = tangent;
    bitangent = cross(_e470, _e471);
    let _e473 = bitangent;
    let _e474 = dv;
    handedness = dot(_e473, _e474);
    let _e476 = handedness;
    let _e477 = handedness;
    let _e479 = dv;
    let _e480 = dv;
    if ((_e476 * _e477) <= (0.0000000001f * dot(_e479, _e480))) {
        let _e484 = (*n_15);
        return _e484;
    }
    let _e485 = (*sampleRGB);
    local_19 = ((_e485 * 2f) - vec3(1f));
    let _e491 = unnamed_1.emissionNormal[3u];
    let _e492 = local_19;
    let _e494 = (_e492.xy * _e491);
    local_19[0u] = _e494.x;
    local_19[1u] = _e494.y;
    let _e499 = tangent;
    let _e501 = local_19[0u];
    let _e503 = bitangent;
    let _e504 = handedness;
    let _e508 = local_19[1u];
    let _e511 = (*n_15);
    let _e513 = local_19[2u];
    param_152 = (((_e499 * _e501) + ((_e503 * sign(_e504)) * _e508)) + (_e511 * _e513));
    let _e516 = (*n_15);
    param_153 = _e516;
    let _e517 = unitOr_u0028_vf3_u003b_vf3_u003b((&param_152), (&param_153));
    return _e517;
}

fn physicalColor_u0028_() -> vec4<f32> {
    var base_5: vec4<f32>;
    var emission: vec3<f32>;
    var orm: vec3<f32>;
    var n_16: vec3<f32>;
    var param_154: vec3<f32>;
    var param_155: vec3<f32>;
    var dpdx_4: vec3<f32>;
    var dpdy_4: vec3<f32>;
    var depthSlope_2: vec2<f32>;
    var tile_2: vec2<f32>;
    var edge_3: vec2<f32>;
    var uv_7: vec2<f32>;
    var colorMap: vec4<f32>;
    var param_156: vec3<f32>;
    var param_157: vec3<f32>;
    var param_158: vec3<f32>;
    var param_159: vec3<f32>;
    var metallic_4: f32;
    var roughness_6: f32;
    var ao_3: f32;
    var thin: vec3<f32>;
    var weather: bool;
    var b_3: vec3<f32>;
    var param_160: vec3<f32>;
    var param_161: vec3<f32>;
    var param_162: vec3<f32>;
    var param_163: f32;
    var param_164: f32;
    var param_165: f32;
    var param_166: vec3<f32>;
    var param_167: vec3<f32>;
    var shadedBase: vec3<f32>;
    var translucent: bool;
    var farBase: vec3<f32>;
    var v_9: vec3<f32>;
    var param_168: vec3<f32>;
    var param_169: vec3<f32>;
    var l_5: vec3<f32>;
    var param_170: vec3<f32>;
    var param_171: vec3<f32>;
    var shadow_1: f32;
    var direct_1: vec3<f32>;
    var param_172: vec3<f32>;
    var param_173: vec3<f32>;
    var local_20: f32;
    var param_174: vec3<f32>;
    var param_175: vec3<f32>;
    var param_176: vec3<f32>;
    var param_177: vec2<f32>;
    var param_178: f32;
    var param_179: vec3<f32>;
    var param_180: f32;
    var param_181: f32;
    var param_182: f32;
    var param_183: vec3<f32>;
    var param_184: vec3<f32>;
    var param_185: vec3<f32>;
    var first_2: i32;
    var count_4: i32;
    var clustered: bool;
    var grid_3: vec4<f32>;
    var slices: vec4<f32>;
    var ndc_7: vec2<f32>;
    var tile_3: vec2<i32>;
    var range_1: f32;
    var slice: i32;
    var local_21: i32;
    var cluster: i32;
    var ranges: vec4<f32>;
    var param_186: i32;
    var entry: vec2<f32>;
    var local_22: vec2<f32>;
    var k_3: i32;
    var item: i32;
    var i_7: i32;
    var param_187: i32;
    var offset_13: i32;
    var source: vec4<f32>;
    var param_188: i32;
    var intensity_1: vec4<f32>;
    var param_189: i32;
    var delta_1: vec3<f32>;
    var d2_: f32;
    var r2_: f32;
    var toward: vec3<f32>;
    var ratio: f32;
    var cutoff: f32;
    var attenuation: f32;
    var spot_1: bool;
    var cone: vec4<f32>;
    var param_190: i32;
    var settings_1: vec4<f32>;
    var param_191: i32;
    var angle: f32;
    var param_192: i32;
    var param_193: bool;
    var param_194: vec3<f32>;
    var param_195: vec3<f32>;
    var param_196: f32;
    var param_197: f32;
    var reflected: vec3<f32>;
    var param_198: vec3<f32>;
    var param_199: f32;
    var param_200: f32;
    var param_201: f32;
    var param_202: vec3<f32>;
    var param_203: vec3<f32>;
    var param_204: vec3<f32>;
    var ambient_1: vec3<f32>;
    var reflection_2: vec3<f32>;
    var param_205: vec3<f32>;
    var param_206: f32;
    var param_207: f32;
    var param_208: f32;
    var param_209: vec3<f32>;
    var param_210: vec3<f32>;
    var param_211: vec3<f32>;
    var behind_1: vec3<f32>;
    var mirrored: vec3<f32>;
    var param_212: vec3<f32>;
    var param_213: f32;
    var param_214: f32;
    var param_215: f32;
    var param_216: vec3<f32>;
    var param_217: vec3<f32>;
    var param_218: vec3<f32>;
    var flash_1: vec3<f32>;
    var param_219: vec3<f32>;
    var param_220: f32;
    var param_221: f32;
    var param_222: vec3<f32>;
    var view_1: i32;
    var param_223: i32;
    var param_224: vec3<f32>;
    var param_225: vec3<f32>;
    var param_226: f32;
    var param_227: vec3<f32>;
    var param_228: vec3<f32>;
    var param_229: vec3<f32>;
    var param_230: f32;
    var radiance: vec3<f32>;
    var param_231: vec3<f32>;
    var param_232: vec3<f32>;
    var phi_5847_: bool;
    var phi_5936_: bool;
    var phi_5944_: bool;
    var phi_5952_: bool;
    var phi_5967_: bool;

    let _e525 = unnamed_1.baseFactor;
    let _e526 = albedo_1;
    base_5 = (_e525 * _e526);
    let _e529 = unnamed_1.emissionNormal;
    emission = _e529.xyz;
    orm = vec3<f32>(1f, 1f, 1f);
    let _e531 = surfaceNormal_1;
    param_154 = _e531;
    param_155 = vec3<f32>(0f, 1f, 0f);
    let _e532 = unitOr_u0028_vf3_u003b_vf3_u003b((&param_154), (&param_155));
    n_16 = _e532;
    let _e533 = world_1;
    let _e534 = dpdx(_e533);
    dpdx_4 = _e534;
    let _e535 = world_1;
    let _e536 = dpdy(_e535);
    dpdy_4 = _e536;
    let _e538 = gl_FragCoord_1[2u];
    let _e539 = dpdx(_e538);
    let _e541 = gl_FragCoord_1[2u];
    let _e542 = dpdy(_e541);
    depthSlope_2 = vec2<f32>(_e539, _e542);
    let _e545 = metalRoughOcclusion[3u];
    if (_e545 > 0.5f) {
        let _e547 = mapRegion;
        tile_2 = (_e547.zw * 0.5f);
        let _e550 = textureDimensions(atlasTexture, 0i);
        edge_3 = (vec2(0.5f) / vec2<f32>(vec2<i32>(_e550)));
        let _e555 = mapRegion;
        let _e557 = coord_1;
        let _e558 = tile_2;
        let _e560 = edge_3;
        let _e561 = edge_3;
        let _e562 = tile_2;
        let _e563 = edge_3;
        uv_7 = (_e555.xy + clamp((_e557 * _e558), _e560, max(_e561, (_e562 - _e563))));
        let _e568 = uv_7;
        let _e569 = textureSample(atlasTexture, atlasSampler, _e568);
        colorMap = _e569;
        let _e570 = colorMap;
        param_156 = _e570.xyz;
        let _e572 = srgbToLinear_u0028_vf3_u003b((&param_156));
        let _e574 = colorMap[3u];
        let _e579 = base_5;
        base_5 = (_e579 * vec4<f32>(_e572.x, _e572.y, _e572.z, _e574));
        let _e581 = uv_7;
        let _e583 = tile_2[0u];
        let _e586 = textureSample(atlasTexture, atlasSampler, (_e581 + vec2<f32>(_e583, 0f)));
        let _e587 = n_16;
        param_157 = _e587;
        param_158 = _e586.xyz;
        let _e589 = mappedNormal_u0028_vf3_u003b_vf3_u003b((&param_157), (&param_158));
        n_16 = _e589;
        let _e590 = uv_7;
        let _e592 = tile_2[1u];
        let _e595 = textureSample(atlasTexture, atlasSampler, (_e590 + vec2<f32>(0f, _e592)));
        orm = _e595.xyz;
        let _e597 = uv_7;
        let _e598 = tile_2;
        let _e600 = textureSample(atlasTexture, atlasSampler, (_e597 + _e598));
        param_159 = _e600.xyz;
        let _e602 = srgbToLinear_u0028_vf3_u003b((&param_159));
        let _e603 = emission;
        emission = (_e603 * _e602);
    }
    let _e606 = metalRoughOcclusion[0u];
    let _e608 = orm[2u];
    metallic_4 = clamp((_e606 * _e608), 0f, 1f);
    let _e612 = metalRoughOcclusion[1u];
    let _e614 = orm[1u];
    roughness_6 = clamp((_e612 * _e614), 0.045f, 1f);
    let _e618 = orm[0u];
    let _e620 = metalRoughOcclusion[2u];
    ao_3 = mix(1f, _e618, _e620);
    let _e623 = unnamed_1.drawThin;
    thin = _e623.xyz;
    let _e628 = unnamed.weatherData[1i][3u];
    let _e629 = (_e628 > 0f);
    phi_5847_ = _e629;
    if !(_e629) {
        let _e633 = unnamed.weatherData[0i];
        let _e636 = unnamed.weatherData[0i];
        let _e641 = unnamed.weatherData[1i][0u];
        let _e646 = unnamed.weatherData[1i][1u];
        phi_5847_ = (((dot(_e633, _e636) + _e641) + _e646) > 0f);
    }
    let _e650 = phi_5847_;
    weather = _e650;
    if NO_WEATHER {
        weather = false;
    }
    let _e651 = weather;
    if _e651 {
        let _e652 = base_5;
        b_3 = _e652.xyz;
        let _e654 = surfaceNormal_1;
        param_160 = _e654;
        param_161 = vec3<f32>(0f, 1f, 0f);
        let _e655 = unitOr_u0028_vf3_u003b_vf3_u003b((&param_160), (&param_161));
        let _e656 = b_3;
        param_162 = _e656;
        let _e657 = metallic_4;
        param_163 = _e657;
        let _e658 = roughness_6;
        param_164 = _e658;
        let _e659 = ao_3;
        param_165 = _e659;
        let _e660 = n_16;
        param_166 = _e660;
        param_167 = _e655;
        applyWeather_u0028_vf3_u003b_f1_u003b_f1_u003b_f1_u003b_vf3_u003b_vf3_u003b((&param_162), (&param_163), (&param_164), (&param_165), (&param_166), (&param_167));
        let _e661 = param_162;
        b_3 = _e661;
        let _e662 = param_163;
        metallic_4 = _e662;
        let _e663 = param_164;
        roughness_6 = _e663;
        let _e664 = param_165;
        ao_3 = _e664;
        let _e665 = param_166;
        n_16 = _e665;
        let _e666 = b_3;
        base_5[0u] = _e666.x;
        base_5[1u] = _e666.y;
        base_5[2u] = _e666.z;
    }
    let _e673 = base_5;
    shadedBase = _e673.xyz;
    let _e675 = metallic_4;
    let _e677 = snowCover;
    let _e680 = thin;
    thin = (_e680 * ((1f - _e675) * (1f - _e677)));
    let _e682 = thin;
    translucent = any((_e682 > vec3<f32>(0f, 0f, 0f)));
    let _e685 = shadedBase;
    let _e686 = thin;
    let _e691 = shadedBase;
    shadedBase = (_e691 / max(vec3<f32>(1f, 1f, 1f), (_e685 * (vec3(1f) + _e686))));
    let _e693 = shadedBase;
    let _e694 = thin;
    farBase = (_e693 * _e694);
    let _e697 = unnamed_1.camera;
    let _e699 = world_1;
    param_168 = (_e697.xyz - _e699);
    let _e701 = n_16;
    param_169 = _e701;
    let _e702 = unitOr_u0028_vf3_u003b_vf3_u003b((&param_168), (&param_169));
    v_9 = _e702;
    let _e704 = unnamed_1.sun;
    param_170 = _e704.xyz;
    param_171 = vec3<f32>(0f, 0f, 0f);
    let _e706 = unitOr_u0028_vf3_u003b_vf3_u003b((&param_170), (&param_171));
    l_5 = _e706;
    shadow_1 = 1f;
    direct_1 = vec3<f32>(0f, 0f, 0f);
    phi_5936_ = NO_CASCADES;
    if !(NO_CASCADES) {
        let _e710 = unnamed.cascadeView[3u];
        phi_5936_ = (_e710 < 0.5f);
    }
    let _e713 = phi_5936_;
    phi_5944_ = _e713;
    if !(_e713) {
        let _e715 = n_16;
        let _e716 = l_5;
        phi_5944_ = (dot(_e715, _e716) > 0f);
    }
    let _e720 = phi_5944_;
    let _e721 = translucent;
    let _e722 = (_e720 || _e721);
    phi_5952_ = _e722;
    if !(_e722) {
        let _e724 = debugView_u0028_();
        phi_5952_ = (_e724 == 9i);
    }
    let _e727 = phi_5952_;
    if _e727 {
        let _e728 = surfaceNormal_1;
        param_172 = _e728;
        let _e729 = n_16;
        param_173 = _e729;
        let _e730 = unitOr_u0028_vf3_u003b_vf3_u003b((&param_172), (&param_173));
        let _e731 = translucent;
        phi_5967_ = _e731;
        if _e731 {
            let _e732 = n_16;
            let _e733 = l_5;
            phi_5967_ = (dot(_e732, _e733) < 0f);
        }
        let _e737 = phi_5967_;
        if _e737 {
            let _e740 = unnamed_1.drawThin[3u];
            local_20 = _e740;
        } else {
            local_20 = 0f;
        }
        param_174 = _e730;
        let _e741 = dpdx_4;
        param_175 = _e741;
        let _e742 = dpdy_4;
        param_176 = _e742;
        let _e743 = depthSlope_2;
        param_177 = _e743;
        let _e744 = local_20;
        param_178 = _e744;
        let _e745 = sunVisibility_u0028_vf3_u003b_vf3_u003b_vf3_u003b_vf2_u003b_f1_u003b((&param_174), (&param_175), (&param_176), (&param_177), (&param_178));
        shadow_1 = _e745;
        let _e746 = shadow_1;
        if (_e746 > 0f) {
            let _e748 = shadedBase;
            param_179 = _e748;
            let _e749 = metallic_4;
            param_180 = _e749;
            let _e750 = roughness_6;
            param_181 = _e750;
            param_182 = 1f;
            let _e751 = n_16;
            param_183 = _e751;
            let _e752 = v_9;
            param_184 = _e752;
            let _e753 = l_5;
            param_185 = _e753;
            let _e754 = directBrdf_u0028_vf3_u003b_f1_u003b_f1_u003b_f1_u003b_vf3_u003b_vf3_u003b_vf3_u003b((&param_179), (&param_180), (&param_181), (&param_182), (&param_183), (&param_184), (&param_185));
            direct_1 = _e754;
            let _e755 = translucent;
            if _e755 {
                let _e756 = farBase;
                let _e757 = n_16;
                let _e758 = l_5;
                let _e764 = direct_1;
                direct_1 = (_e764 + (_e756 * (0.96f * max(-(dot(_e757, _e758)), 0f))));
            }
            let _e768 = unnamed.skyLight[0i];
            let _e770 = shadow_1;
            let _e772 = direct_1;
            direct_1 = (_e772 * (_e768.xyz * _e770));
        }
    }
    first_2 = 0i;
    count_4 = 0i;
    let _e777 = unnamed.localLights[0i][0u];
    clustered = (_e777 > 0.5f);
    if NO_LOCAL_LIGHTS {
        clustered = false;
    }
    let _e779 = clustered;
    if _e779 {
        let _e782 = unnamed.localLights[1i];
        grid_3 = _e782;
        let _e785 = unnamed.localLights[2i];
        slices = _e785;
        let _e786 = screenPosition;
        let _e789 = screenPosition[2u];
        ndc_7 = (_e786.xy / vec2(_e789));
        let _e792 = ndc_7;
        let _e796 = grid_3;
        let _e800 = grid_3;
        tile_3 = vec2<i32>(clamp(floor((((_e792 * 0.5f) + vec2(0.5f)) * _e796.xy)), vec2<f32>(0f, 0f), (_e800.xy - vec2(1f))));
        let _e806 = world_1;
        let _e808 = unnamed_1.camera;
        range_1 = length((_e806 - _e808.xyz));
        let _e812 = range_1;
        let _e814 = slices[0u];
        if (_e812 <= _e814) {
            local_21 = 0i;
        } else {
            let _e816 = range_1;
            let _e818 = slices[0u];
            let _e822 = slices[1u];
            local_21 = i32(floor((log((_e816 / _e818)) * _e822)));
        }
        let _e826 = local_21;
        slice = _e826;
        let _e827 = slice;
        let _e829 = grid_3[2u];
        if (_e827 < i32(_e829)) {
            let _e832 = slice;
            let _e834 = grid_3[1u];
            let _e838 = tile_3[1u];
            let _e841 = grid_3[0u];
            let _e845 = tile_3[0u];
            cluster = ((((_e832 * i32(_e834)) + _e838) * i32(_e841)) + _e845);
            let _e848 = grid_3[3u];
            let _e850 = cluster;
            param_186 = (i32(_e848) + (_e850 / 2i));
            let _e853 = lightTexel_u0028_i1_u003b((&param_186));
            ranges = _e853;
            let _e854 = cluster;
            if ((_e854 & 1i) == 0i) {
                let _e857 = ranges;
                local_22 = _e857.xy;
            } else {
                let _e859 = ranges;
                local_22 = _e859.zw;
            }
            let _e861 = local_22;
            entry = _e861;
            let _e863 = entry[0u];
            first_2 = i32(_e863);
            let _e866 = entry[1u];
            count_4 = i32(_e866);
        }
    }
    k_3 = 0i;
    loop {
        let _e868 = k_3;
        let _e869 = count_4;
        if (_e868 < _e869) {
            let _e871 = first_2;
            let _e872 = k_3;
            item = (_e871 + _e872);
            let _e877 = unnamed.localLights[2i][2u];
            let _e879 = item;
            param_187 = (i32(_e877) + (_e879 / 4i));
            let _e882 = lightTexel_u0028_i1_u003b((&param_187));
            let _e883 = item;
            let _e884 = (_e883 & 3i);
            i_7 = i32(select(select(select(_e882[0i], _e882[1i], (1i == _e884)), _e882[2i], (2i == _e884)), _e882[3i], (3i == _e884)));
            let _e900 = i_7;
            offset_13 = (4i * _e900);
            let _e902 = offset_13;
            param_188 = _e902;
            let _e903 = lightTexel_u0028_i1_u003b((&param_188));
            source = _e903;
            let _e904 = offset_13;
            param_189 = (_e904 + 1i);
            let _e906 = lightTexel_u0028_i1_u003b((&param_189));
            intensity_1 = _e906;
            let _e907 = intensity_1;
            if !(any((_e907.xyz > vec3<f32>(0f, 0f, 0f)))) {
                continue;
            }
            let _e912 = source;
            let _e914 = world_1;
            delta_1 = (_e912.xyz - _e914);
            let _e916 = delta_1;
            let _e917 = delta_1;
            d2_ = dot(_e916, _e917);
            let _e920 = source[3u];
            let _e922 = source[3u];
            r2_ = (_e920 * _e922);
            let _e924 = d2_;
            let _e926 = d2_;
            let _e927 = r2_;
            if ((_e924 <= 0.00000000000000000001f) || (_e926 >= _e927)) {
                continue;
            }
            let _e930 = delta_1;
            let _e931 = d2_;
            toward = (_e930 * inverseSqrt(_e931));
            let _e934 = n_16;
            let _e935 = toward;
            let _e938 = translucent;
            if ((dot(_e934, _e935) <= 0f) && !(_e938)) {
                continue;
            }
            let _e941 = d2_;
            let _e942 = r2_;
            ratio = (_e941 / _e942);
            let _e944 = ratio;
            let _e945 = ratio;
            cutoff = max(0f, (1f - (_e944 * _e945)));
            let _e949 = cutoff;
            let _e950 = cutoff;
            let _e952 = d2_;
            attenuation = ((_e949 * _e950) / max(_e952, 0.0001f));
            let _e956 = intensity_1[3u];
            spot_1 = (_e956 > 0.5f);
            let _e958 = offset_13;
            param_190 = (_e958 + 2i);
            let _e960 = lightTexel_u0028_i1_u003b((&param_190));
            cone = _e960;
            let _e961 = offset_13;
            param_191 = (_e961 + 3i);
            let _e963 = lightTexel_u0028_i1_u003b((&param_191));
            settings_1 = _e963;
            let _e964 = spot_1;
            if _e964 {
                let _e965 = cone;
                let _e967 = toward;
                angle = dot(_e965.xyz, -(_e967));
                let _e970 = angle;
                let _e972 = cone[3u];
                if (_e970 <= _e972) {
                    continue;
                }
                let _e975 = settings_1[0u];
                let _e977 = cone[3u];
                if (_e975 > _e977) {
                    let _e980 = cone[3u];
                    let _e982 = settings_1[0u];
                    let _e983 = angle;
                    let _e985 = attenuation;
                    attenuation = (_e985 * smoothstep(_e980, _e982, _e983));
                }
            }
            let _e988 = settings_1[1u];
            if (_e988 > 0.5f) {
                let _e991 = settings_1[1u];
                let _e994 = d2_;
                param_192 = (i32(_e991) - 1i);
                let _e996 = spot_1;
                param_193 = _e996;
                let _e997 = source;
                param_194 = _e997.xyz;
                let _e999 = toward;
                param_195 = _e999;
                param_196 = sqrt(_e994);
                let _e1001 = cone[3u];
                param_197 = _e1001;
                let _e1002 = localVisibility_u0028_i1_u003b_b1_u003b_vf3_u003b_vf3_u003b_f1_u003b_f1_u003b((&param_192), (&param_193), (&param_194), (&param_195), (&param_196), (&param_197));
                let _e1003 = attenuation;
                attenuation = (_e1003 * _e1002);
            }
            let _e1005 = shadedBase;
            param_198 = _e1005;
            let _e1006 = metallic_4;
            param_199 = _e1006;
            let _e1007 = roughness_6;
            param_200 = _e1007;
            let _e1009 = settings_1[3u];
            param_201 = _e1009;
            let _e1010 = n_16;
            param_202 = _e1010;
            let _e1011 = v_9;
            param_203 = _e1011;
            let _e1012 = toward;
            param_204 = _e1012;
            let _e1013 = directBrdf_u0028_vf3_u003b_f1_u003b_f1_u003b_f1_u003b_vf3_u003b_vf3_u003b_vf3_u003b((&param_198), (&param_199), (&param_200), (&param_201), (&param_202), (&param_203), (&param_204));
            reflected = _e1013;
            let _e1014 = translucent;
            if _e1014 {
                let _e1015 = farBase;
                let _e1016 = n_16;
                let _e1017 = toward;
                let _e1023 = reflected;
                reflected = (_e1023 + (_e1015 * (0.96f * max(-(dot(_e1016, _e1017)), 0f))));
            }
            let _e1025 = reflected;
            let _e1026 = intensity_1;
            let _e1029 = attenuation;
            let _e1032 = direct_1;
            direct_1 = (_e1032 + ((_e1025 * _e1026.xyz) * (_e1029 / 3.1415927f)));
            continue;
        } else {
            break;
        }
        continuing {
            let _e1034 = k_3;
            k_3 = (_e1034 + 1i);
        }
    }
    let _e1036 = shadedBase;
    param_205 = _e1036;
    let _e1037 = metallic_4;
    param_206 = _e1037;
    let _e1038 = roughness_6;
    param_207 = _e1038;
    let _e1039 = ao_3;
    param_208 = _e1039;
    let _e1040 = n_16;
    param_209 = _e1040;
    let _e1041 = v_9;
    param_210 = _e1041;
    let _e1042 = indirectLight_u0028_vf3_u003b_f1_u003b_f1_u003b_f1_u003b_vf3_u003b_vf3_u003b_vf3_u003b((&param_205), (&param_206), (&param_207), (&param_208), (&param_209), (&param_210), (&param_211));
    let _e1043 = param_211;
    reflection_2 = _e1043;
    ambient_1 = _e1042;
    let _e1044 = translucent;
    if _e1044 {
        let _e1045 = n_16;
        let _e1047 = farBase;
        param_212 = _e1047;
        param_213 = 0f;
        param_214 = 1f;
        let _e1048 = ao_3;
        param_215 = _e1048;
        param_216 = -(_e1045);
        let _e1049 = v_9;
        param_217 = _e1049;
        let _e1050 = indirectLight_u0028_vf3_u003b_f1_u003b_f1_u003b_f1_u003b_vf3_u003b_vf3_u003b_vf3_u003b((&param_212), (&param_213), (&param_214), (&param_215), (&param_216), (&param_217), (&param_218));
        let _e1051 = param_218;
        mirrored = _e1051;
        behind_1 = _e1050;
        let _e1052 = behind_1;
        let _e1053 = mirrored;
        let _e1055 = ambient_1;
        ambient_1 = (_e1055 + (_e1052 - _e1053));
    }
    let _e1057 = shadedBase;
    param_219 = _e1057;
    let _e1058 = metallic_4;
    param_220 = _e1058;
    let _e1059 = ao_3;
    param_221 = _e1059;
    let _e1060 = n_16;
    param_222 = _e1060;
    let _e1061 = lightningLight_u0028_vf3_u003b_f1_u003b_f1_u003b_vf3_u003b((&param_219), (&param_220), (&param_221), (&param_222));
    flash_1 = _e1061;
    let _e1062 = debugView_u0028_();
    view_1 = _e1062;
    let _e1063 = view_1;
    if (_e1063 != 0i) {
        let _e1065 = direct_1;
        let _e1066 = flash_1;
        let _e1070 = unnamed_1.sun[3u];
        let _e1072 = ambient_1;
        let _e1073 = reflection_2;
        let _e1077 = unnamed_1.sun[3u];
        let _e1079 = reflection_2;
        let _e1082 = unnamed_1.sun[3u];
        let _e1084 = view_1;
        param_223 = _e1084;
        let _e1085 = base_5;
        param_224 = _e1085.xyz;
        let _e1087 = n_16;
        param_225 = _e1087;
        let _e1088 = roughness_6;
        param_226 = _e1088;
        param_227 = ((_e1065 + _e1066) * _e1070);
        param_228 = ((_e1072 - _e1073) * _e1077);
        param_229 = (_e1079 * _e1082);
        let _e1089 = shadow_1;
        param_230 = _e1089;
        let _e1090 = debugPixel_u0028_i1_u003b_vf3_u003b_vf3_u003b_f1_u003b_vf3_u003b_vf3_u003b_vf3_u003b_f1_u003b((&param_223), (&param_224), (&param_225), (&param_226), (&param_227), (&param_228), (&param_229), (&param_230));
        return _e1090;
    }
    let _e1091 = flash_1;
    let _e1092 = ambient_1;
    ambient_1 = (_e1092 + _e1091);
    let _e1094 = direct_1;
    let _e1095 = ambient_1;
    let _e1097 = emission;
    param_231 = ((_e1094 + _e1095) + _e1097);
    let _e1099 = applyHaze_u0028_vf3_u003b((&param_231));
    let _e1102 = unnamed_1.sun[3u];
    radiance = (_e1099 * _e1102);
    let _e1105 = surfaceMode[1u];
    if (_e1105 > 0.5f) {
        let _e1107 = radiance;
        let _e1110 = clamp(_e1107, vec3(0f), vec3(65504f));
        let _e1112 = base_5[3u];
        return vec4<f32>(_e1110.x, _e1110.y, _e1110.z, _e1112);
    }
    let _e1117 = radiance;
    param_232 = _e1117;
    let _e1118 = linearToSrgb_u0028_vf3_u003b((&param_232));
    let _e1120 = base_5[3u];
    return vec4<f32>(_e1118.x, _e1118.y, _e1118.z, _e1120);
}

fn main_1() {
    var kind: f32;
    var path_1: vec3<f32>;
    var dist_1: f32;
    var ray_1: vec3<f32>;
    var light_6: f32;
    var ndc_8: vec2<f32>;
    var view_2: i32;
    var local_23: vec4<f32>;
    var param_233: vec3<f32>;
    var param_234: f32;
    var param_235: vec3<f32>;
    var param_236: vec2<f32>;
    var local_24: vec4<f32>;
    var param_237: i32;
    var param_238: vec3<f32>;
    var param_239: vec3<f32>;
    var param_240: f32;
    var param_241: vec3<f32>;
    var param_242: vec3<f32>;
    var param_243: vec3<f32>;
    var param_244: f32;
    var base_6: vec4<f32>;
    var n_17: vec3<f32>;
    var h_4: vec3<f32>;
    var rgb: vec3<f32>;
    var shadow_2: f32;
    var param_245: vec3<f32>;
    var param_246: vec3<f32>;
    var param_247: vec3<f32>;
    var param_248: vec2<f32>;
    var param_249: f32;
    var daylight: f32;
    var skyTerm: vec3<f32>;
    var param_250: vec3<f32>;
    var param_251: vec3<f32>;
    var param_252: vec3<f32>;
    var param_253: i32;
    var param_254: vec3<f32>;
    var param_255: vec3<f32>;
    var param_256: f32;
    var param_257: vec3<f32>;
    var param_258: vec3<f32>;
    var param_259: vec3<f32>;
    var param_260: f32;
    var time_3: f32;
    var plane_13: vec2<f32>;
    var detail: f32;
    var param_261: vec2<f32>;
    var mottling: f32;
    var param_262: vec2<f32>;
    var local_25: f32;
    var flashDist: f32;
    var heat: f32;
    var p_15: vec2<f32>;
    var wave_1: f32;
    var param_263: vec2<f32>;
    var swell: f32;
    var wn: vec3<f32>;
    var r_4: vec3<f32>;
    var fresnel: f32;
    var glint: f32;
    var c_10: vec3<f32>;
    var param_264: vec2<f32>;
    var ambient_2: vec3<f32>;
    var direct_2: vec3<f32>;
    var wet_1: f32;
    var param_265: vec2<f32>;
    var sheen: f32;
    var air_1: f32;
    var airColor_1: vec3<f32>;
    var param_266: f32;
    var param_267: f32;
    var param_268: vec3<f32>;
    var param_269: vec2<f32>;
    var phi_6982_: bool;

    snowCover = 0f;
    let _e455 = gl_FragCoord_1;
    let _e458 = unnamed_1.pixelToNdc;
    let _e462 = unnamed_1.pixelToNdc;
    let _e464 = ((_e455.xy * _e458.xy) + _e462.zw);
    let _e467 = unnamed_1.drawTransmission[3u];
    screenPosition = vec4<f32>(_e464.x, _e464.y, 1f, _e467);
    let _e472 = unnamed_1.drawMaterial;
    surfaceMode = _e472;
    let _e474 = unnamed_1.drawFactors;
    metalRoughOcclusion = _e474;
    let _e476 = unnamed_1.drawRegion;
    mapRegion = _e476;
    let _e478 = surfaceMode[0u];
    kind = _e478;
    let _e479 = kind;
    if (_e479 == 8f) {
        let _e481 = physicalColor_u0028_();
        pixel = _e481;
        let _e482 = debugView_u0028_();
        if (_e482 == 0i) {
            let _e484 = softEdge_u0028_();
            let _e486 = pixel[3u];
            pixel[3u] = (_e486 * _e484);
        }
        return;
    }
    let _e489 = world_1;
    let _e491 = unnamed_1.camera;
    path_1 = (_e489 - _e491.xyz);
    let _e494 = path_1;
    dist_1 = max(0.001f, length(_e494));
    let _e497 = path_1;
    let _e498 = dist_1;
    ray_1 = (_e497 / vec3(_e498));
    let _e501 = ray_1;
    let _e503 = unnamed_1.sun;
    light_6 = max(0f, dot(_e501, _e503.xyz));
    let _e507 = screenPosition;
    let _e510 = screenPosition[2u];
    ndc_8 = (_e507.xy / vec2(_e510));
    let _e513 = debugView_u0028_();
    view_2 = _e513;
    let _e514 = kind;
    if (_e514 == 7f) {
        let _e516 = view_2;
        if (_e516 == 0i) {
            let _e518 = ray_1;
            param_233 = _e518;
            let _e519 = light_6;
            param_234 = _e519;
            let _e520 = sky_u0028_vf3_u003b_f1_u003b((&param_233), (&param_234));
            param_235 = _e520;
            let _e521 = ndc_8;
            param_236 = _e521;
            let _e522 = grade_u0028_vf3_u003b_vf2_u003b((&param_235), (&param_236));
            local_23 = vec4<f32>(_e522.x, _e522.y, _e522.z, 1f);
        } else {
            let _e527 = view_2;
            let _e529 = view_2;
            if ((_e527 == 5i) || (_e529 > 9i)) {
                let _e532 = view_2;
                param_237 = _e532;
                param_238 = vec3<f32>(0f, 0f, 0f);
                param_239 = vec3<f32>(0f, 0f, 0f);
                param_240 = 1f;
                param_241 = vec3<f32>(0f, 0f, 0f);
                param_242 = vec3<f32>(0f, 0f, 0f);
                param_243 = vec3<f32>(0f, 0f, 0f);
                param_244 = 1f;
                let _e533 = debugPixel_u0028_i1_u003b_vf3_u003b_vf3_u003b_f1_u003b_vf3_u003b_vf3_u003b_vf3_u003b_f1_u003b((&param_237), (&param_238), (&param_239), (&param_240), (&param_241), (&param_242), (&param_243), (&param_244));
                local_24 = _e533;
            } else {
                local_24 = vec4<f32>(0f, 0f, 0f, 1f);
            }
            let _e534 = local_24;
            local_23 = _e534;
        }
        let _e535 = local_23;
        pixel = _e535;
        return;
    }
    let _e536 = albedo_1;
    let _e537 = coord_1;
    let _e538 = textureSample(atlasTexture, atlasSampler, _e537);
    base_6 = (_e536 * _e538);
    let _e540 = surfaceNormal_1;
    n_17 = normalize(_e540);
    let _e543 = unnamed_1.sun;
    let _e545 = ray_1;
    h_4 = normalize((_e543.xyz - _e545));
    let _e548 = base_6;
    rgb = _e548.xyz;
    let _e550 = world_1;
    let _e551 = dpdx(_e550);
    let _e552 = world_1;
    let _e553 = dpdy(_e552);
    let _e555 = gl_FragCoord_1[2u];
    let _e556 = dpdx(_e555);
    let _e558 = gl_FragCoord_1[2u];
    let _e559 = dpdy(_e558);
    let _e561 = n_17;
    param_245 = _e561;
    param_246 = _e551;
    param_247 = _e553;
    param_248 = vec2<f32>(_e556, _e559);
    param_249 = 0f;
    let _e562 = sunVisibility_u0028_vf3_u003b_vf3_u003b_vf3_u003b_vf2_u003b_f1_u003b((&param_245), (&param_246), (&param_247), (&param_248), (&param_249));
    shadow_2 = _e562;
    let _e563 = n_17;
    let _e565 = unnamed_1.sun;
    daylight = max(0f, dot(_e563, _e565.xyz));
    let _e569 = view_2;
    if (_e569 != 0i) {
        let _e572 = n_17[1u];
        skyTerm = mix(vec3<f32>(0.35f, 0.3f, 0.34f), vec3<f32>(0.67f, 0.774f, 0.924f), vec3((0.5f + (0.5f * _e572))));
        let _e577 = rgb;
        param_250 = _e577;
        let _e578 = srgbToLinear_u0028_vf3_u003b((&param_250));
        let _e579 = rgb;
        let _e581 = daylight;
        let _e583 = shadow_2;
        param_251 = clamp((((_e579 * vec3<f32>(1.04f, 0.66f, 0.314f)) * _e581) * _e583), vec3(0f), vec3(1f));
        let _e588 = srgbToLinear_u0028_vf3_u003b((&param_251));
        let _e589 = rgb;
        let _e590 = skyTerm;
        param_252 = clamp((_e589 * _e590), vec3(0f), vec3(1f));
        let _e595 = srgbToLinear_u0028_vf3_u003b((&param_252));
        let _e596 = view_2;
        param_253 = _e596;
        param_254 = _e578;
        let _e597 = n_17;
        param_255 = _e597;
        param_256 = 1f;
        param_257 = _e588;
        param_258 = _e595;
        param_259 = vec3<f32>(0f, 0f, 0f);
        let _e598 = shadow_2;
        param_260 = _e598;
        let _e599 = debugPixel_u0028_i1_u003b_vf3_u003b_vf3_u003b_f1_u003b_vf3_u003b_vf3_u003b_vf3_u003b_f1_u003b((&param_253), (&param_254), (&param_255), (&param_256), (&param_257), (&param_258), (&param_259), (&param_260));
        pixel = _e599;
        return;
    }
    let _e602 = unnamed_1.camera[3u];
    time_3 = _e602;
    let _e603 = world_1;
    let _e606 = world_1[1u];
    plane_13 = (_e603.xz + (vec2<f32>(0.371f, 1.033f) * _e606));
    let _e609 = plane_13;
    param_261 = floor((_e609 * 24f));
    let _e612 = hash21_u0028_vf2_u003b((&param_261));
    detail = (_e612 - 0.5f);
    let _e614 = plane_13;
    param_262 = (_e614 * 2.4f);
    let _e616 = noise2_u0028_vf2_u003b((&param_262));
    mottling = (_e616 - 0.5f);
    let _e618 = detail;
    let _e621 = mottling;
    local_25 = ((1f + (0.094f * _e618)) + (0.115f * _e621));
    let _e624 = world_1;
    let _e626 = unnamed_1.drawFlash;
    flashDist = length((_e624 - _e626.xyz));
    let _e632 = unnamed_1.drawFlash[3u];
    let _e633 = flashDist;
    let _e634 = flashDist;
    heat = (_e632 / (1f + ((_e633 * _e634) * 0.11f)));
    let _e639 = kind;
    if (_e639 == 2f) {
        let _e641 = world_1;
        p_15 = _e641.xz;
        let _e643 = p_15;
        let _e645 = time_3;
        let _e647 = time_3;
        param_263 = ((_e643 * vec2<f32>(1.9f, 9f)) + vec2<f32>((_e645 * 0.55f), (_e647 * 0.87f)));
        let _e651 = noise2_u0028_vf2_u003b((&param_263));
        wave_1 = _e651;
        let _e653 = p_15[1u];
        let _e656 = p_15[0u];
        let _e659 = time_3;
        swell = sin((((_e653 * 5f) + (_e656 * 2.1f)) + (_e659 * 2.4f)));
        let _e663 = swell;
        let _e665 = wave_1;
        let _e669 = wave_1;
        let _e672 = swell;
        wn = normalize(vec3<f32>(((0.07f * _e663) + (0.14f * (_e665 - 0.5f))), 1f, ((0.21f * (_e669 - 0.5f)) + (0.038f * _e672))));
        let _e677 = ray_1;
        let _e678 = wn;
        r_4 = reflect(_e677, _e678);
        let _e680 = wn;
        let _e681 = ray_1;
        fresnel = (0.14f + (0.78f * pow((1f - clamp(dot(_e680, -(_e681)), 0f, 1f)), 3f)));
        let _e689 = r_4;
        let _e691 = unnamed_1.sun;
        glint = pow(max(dot(_e689, _e691.xyz), 0f), 138f);
        let _e696 = rgb;
        let _e697 = wave_1;
        let _e702 = unnamed_1.fog;
        let _e705 = r_4[1u];
        let _e710 = fresnel;
        c_10 = mix((_e696 * (0.63f + (_e697 * 0.17f))), mix(_e702.xyz, vec3<f32>(0.25f, 0.49f, 0.61f), vec3(clamp((_e705 * 1.9f), 0f, 1f))), vec3(_e710));
        let _e713 = c_10;
        let _e714 = shadow_2;
        let _e718 = glint;
        let _e720 = light_6;
        let _e725 = shadow_2;
        c_10 = ((_e713 * (0.55f + (0.45f * _e714))) + ((vec3<f32>(1f, 0.725f, 0.386f) * ((_e718 * 2.1f) + (0.22f * pow(_e720, 9f)))) * _e725));
    } else {
        let _e728 = kind;
        if (_e728 == 3f) {
            let _e730 = rgb;
            c_10 = ((_e730 * 1.63f) + vec3<f32>(0.07f, 0.044f, 0.008f));
        } else {
            let _e733 = kind;
            if (_e733 == 5f) {
                let _e735 = rgb;
                let _e736 = shadow_2;
                let _e740 = heat;
                c_10 = ((_e735 * (0.76f + (0.24f * _e736))) + ((vec3<f32>(1f, 0.725f, 0.386f) * _e740) * 0.93f));
            } else {
                let _e744 = kind;
                if (_e744 == 6f) {
                    let _e746 = plane_13;
                    param_264 = (_e746 * vec2<f32>(3f, 29f));
                    let _e748 = noise2_u0028_vf2_u003b((&param_264));
                    let _e751 = local_25;
                    local_25 = (_e751 + (0.13f * (_e748 - 0.5f)));
                }
                let _e754 = n_17[1u];
                ambient_2 = mix(vec3<f32>(0.35f, 0.3f, 0.34f), vec3<f32>(0.67f, 0.774f, 0.924f), vec3((0.5f + (0.5f * _e754))));
                let _e760 = world_1[1u];
                let _e764 = ambient_2;
                ambient_2 = (_e764 * (0.84f + (0.16f * smoothstep(0f, 1.3f, _e760))));
                let _e766 = daylight;
                direct_2 = (vec3<f32>(1.04f, 0.66f, 0.314f) * _e766);
                let _e768 = kind;
                if (_e768 == 1f) {
                    let _e770 = light_6;
                    let _e773 = direct_2;
                    direct_2 = (_e773 + (vec3<f32>(0.35f, 0.25375f, 0.1351f) * pow(_e770, 3.5f)));
                    let _e775 = ambient_2;
                    ambient_2 = (_e775 * vec3<f32>(0.94f, 1.04f, 0.9f));
                }
                let _e777 = ray_1;
                let _e779 = n_17;
                let _e783 = dist_1;
                let _e787 = ambient_2;
                ambient_2 = (_e787 + ((vec3<f32>(0.122f, 0.114f, 0.106f) * max(dot(-(_e777), _e779), 0f)) * (1f - smoothstep(1f, 8f, _e783))));
                let _e789 = rgb;
                let _e790 = ambient_2;
                let _e791 = shadow_2;
                let _e792 = direct_2;
                let _e796 = local_25;
                c_10 = ((_e789 * (_e790 + (_e792 * _e791))) * _e796);
                let _e798 = kind;
                let _e799 = (_e798 == 4f);
                phi_6982_ = _e799;
                if _e799 {
                    let _e801 = n_17[1u];
                    phi_6982_ = (_e801 > 0.8f);
                }
                let _e804 = phi_6982_;
                if _e804 {
                    let _e805 = world_1;
                    param_265 = (_e805.xz * 0.54f);
                    let _e808 = noise2_u0028_vf2_u003b((&param_265));
                    let _e809 = mottling;
                    wet_1 = smoothstep(0.31f, 0.64f, (_e808 + (_e809 * 0.16f)));
                    let _e813 = n_17;
                    let _e814 = ray_1;
                    sheen = pow((1f - min(1f, abs(dot(_e813, _e814)))), 3f);
                    let _e820 = wet_1;
                    let _e823 = c_10;
                    c_10 = (_e823 * (1f - (0.23f * _e820)));
                    let _e825 = wet_1;
                    let _e827 = sheen;
                    let _e829 = detail;
                    let _e833 = c_10;
                    c_10 = (_e833 + (((vec3<f32>(0.23f, 0.273f, 0.292f) * _e825) * _e827) * (0.75f + (_e829 * 0.32f))));
                    let _e835 = shadow_2;
                    let _e837 = n_17;
                    let _e838 = h_4;
                    let _e840 = mottling;
                    let _e846 = wet_1;
                    let _e850 = c_10;
                    c_10 = (_e850 + (((vec3<f32>(1f, 0.725f, 0.386f) * _e835) * pow(max((dot(_e837, _e838) + (0.022f * _e840)), 0f), 74f)) * (0.1f + (0.64f * _e846))));
                }
                let _e852 = heat;
                let _e853 = rgb;
                let _e857 = c_10;
                c_10 = (_e857 + (((_e853 + vec3<f32>(0.22f, 0.22f, 0.22f)) * _e852) * vec3<f32>(1.45f, 0.57f, 0.12f)));
                let _e859 = shadow_2;
                let _e861 = ray_1;
                let _e862 = n_17;
                let _e869 = light_6;
                let _e871 = c_10;
                c_10 = (_e871 + (((vec3<f32>(0.26f, 0.146f, 0.07f) * _e859) * pow(max((1f - abs(dot(_e861, _e862))), 0f), 3f)) * _e869));
            }
        }
    }
    let _e875 = unnamed_1.fog[3u];
    let _e877 = dist_1;
    let _e882 = world_1[1u];
    air_1 = (1f - exp(((-(_e875) * max(0f, (_e877 - 3f))) * (0.86f + (0.14f * clamp((1f - (_e882 * 0.05f)), 0f, 1f))))));
    let _e891 = light_6;
    param_266 = _e891;
    let _e892 = hazeColor_u0028_f1_u003b((&param_266));
    airColor_1 = _e892;
    let _e893 = c_10;
    let _e894 = airColor_1;
    let _e895 = air_1;
    c_10 = mix(_e893, _e894, vec3(_e895));
    let _e898 = light_6;
    param_267 = _e898;
    let _e899 = hazeGlow_u0028_f1_u003b((&param_267));
    let _e900 = air_1;
    let _e903 = c_10;
    c_10 = (_e903 + (_e899 * (_e900 + 0.055f)));
    let _e905 = c_10;
    param_268 = _e905;
    let _e906 = ndc_8;
    param_269 = _e906;
    let _e907 = grade_u0028_vf3_u003b_vf2_u003b((&param_268), (&param_269));
    let _e909 = base_6[3u];
    let _e910 = softEdge_u0028_();
    pixel = vec4<f32>(_e907.x, _e907.y, _e907.z, (_e909 * _e910));
    return;
}

@fragment
fn main(@builtin(position) gl_FragCoord: vec4<f32>, @location(2) world: vec3<f32>, @location(3) surfaceNormal: vec3<f32>, @location(1) coord: vec2<f32>, @location(5) lightmapCoord: vec3<f32>, @location(0) albedo: vec4<f32>) -> @location(0) vec4<f32> {
    gl_FragCoord_1 = gl_FragCoord;
    world_1 = world;
    surfaceNormal_1 = surfaceNormal;
    coord_1 = coord;
    lightmapCoord_1 = lightmapCoord;
    albedo_1 = albedo;
    main_1();
    let _e13 = pixel;
    return _e13;
}
