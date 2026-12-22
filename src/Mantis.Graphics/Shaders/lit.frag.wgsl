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
    let _e381 = unnamed.hazeColors[1i];
    let _e383 = (*light);
    let _e386 = (*light);
    return (_e381.xyz * ((0.42f * pow(_e383, 38f)) + (0.29f * pow(_e386, 7f))));
}

fn hazeColor_u0028_f1_u003b(light_1: ptr<function, f32>) -> vec3<f32> {
    var away: f32;
    var local: f32;

    let _e382 = unnamed_1.sun;
    let _e385 = unnamed_1.sun;
    if (dot(_e382.xyz, _e385.xyz) > 0.00000000000000000001f) {
        let _e389 = (*light_1);
        local = (0.74f * (1f - pow(_e389, 4f)));
    } else {
        local = 0f;
    }
    let _e393 = local;
    away = _e393;
    let _e395 = unnamed_1.fog;
    let _e399 = unnamed.hazeColors[0i];
    let _e401 = away;
    return mix(_e395.xyz, _e399.xyz, vec3(_e401));
}

fn hash21_u0028_vf2_u003b(p: ptr<function, vec2<f32>>) -> f32 {
    var a: vec3<f32>;

    let _e380 = (*p);
    a = fract((_e380.xyx * vec3<f32>(0.1031f, 0.103f, 0.0973f)));
    let _e384 = a;
    let _e385 = a;
    let _e390 = a;
    a = (_e390 + vec3(dot(_e384, (_e385.yzx + vec3(33.33f)))));
    let _e394 = a[0u];
    let _e396 = a[1u];
    let _e399 = a[2u];
    return fract(((_e394 + _e396) * _e399));
}

fn noise2_u0028_vf2_u003b(p_1: ptr<function, vec2<f32>>) -> f32 {
    var q: vec2<f32>;
    var f: vec2<f32>;
    var param: vec2<f32>;
    var param_1: vec2<f32>;
    var param_2: vec2<f32>;
    var param_3: vec2<f32>;

    let _e385 = (*p_1);
    q = floor(_e385);
    let _e387 = (*p_1);
    f = fract(_e387);
    let _e389 = f;
    let _e390 = f;
    let _e392 = f;
    f = ((_e389 * _e390) * (vec2(3f) - (_e392 * 2f)));
    let _e397 = q;
    param = _e397;
    let _e398 = hash21_u0028_vf2_u003b((&param));
    let _e399 = q;
    param_1 = (_e399 + vec2<f32>(1f, 0f));
    let _e401 = hash21_u0028_vf2_u003b((&param_1));
    let _e403 = f[0u];
    let _e405 = q;
    param_2 = (_e405 + vec2<f32>(0f, 1f));
    let _e407 = hash21_u0028_vf2_u003b((&param_2));
    let _e408 = q;
    param_3 = (_e408 + vec2<f32>(1f, 1f));
    let _e410 = hash21_u0028_vf2_u003b((&param_3));
    let _e412 = f[0u];
    let _e415 = f[1u];
    return mix(mix(_e398, _e401, _e403), mix(_e407, _e410, _e412), _e415);
}

fn srgbToLinear_u0028_vf3_u003b(c: ptr<function, vec3<f32>>) -> vec3<f32> {
    let _e379 = (*c);
    let _e385 = (*c);
    let _e388 = (*c);
    return select(pow(((_e379 + vec3(0.055f)) / vec3(1.055f)), vec3<f32>(2.4f, 2.4f, 2.4f)), (_e385 / vec3(12.92f)), (_e388 <= vec3<f32>(0.04045f, 0.04045f, 0.04045f)));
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
    var phi_1337_: bool;
    var phi_1383_: bool;
    var phi_1515_: bool;
    var phi_1522_: bool;

    let _e411 = unnamed.cascadeSettings[2u];
    reach = _e411;
    let _e412 = reach;
    let _e414 = (NO_CONTACT_SHADOWS || (_e412 <= 0f));
    phi_1337_ = _e414;
    if !(_e414) {
        let _e416 = (*n);
        let _e417 = (*l);
        phi_1337_ = (dot(_e416, _e417) <= 0f);
    }
    let _e421 = phi_1337_;
    if _e421 {
        return 1f;
    }
    let _e422 = textureDimensions(sceneDepthTexture, 0i);
    size = vec2<f32>(vec2<i32>(_e422));
    let _e426 = unnamed.cameraViewProjection;
    let _e427 = (*p_2);
    origin = (_e426 * vec4<f32>(_e427.x, _e427.y, _e427.z, 1f));
    let _e434 = unnamed.cameraViewProjection;
    let _e435 = (*l);
    let _e436 = reach;
    let _e437 = (_e435 * _e436);
    delta = (_e434 * vec4<f32>(_e437.x, _e437.y, _e437.z, 0f));
    let _e443 = origin;
    let _e444 = delta;
    end = (_e443 + _e444);
    let _e447 = origin[3u];
    let _e448 = (_e447 <= 0f);
    phi_1383_ = _e448;
    if !(_e448) {
        let _e451 = end[3u];
        phi_1383_ = (_e451 <= 0f);
    }
    let _e454 = phi_1383_;
    if _e454 {
        return 1f;
    }
    let _e455 = origin;
    let _e458 = origin[3u];
    screen = (_e455.xy / vec2(_e458));
    let _e461 = end;
    let _e464 = end[3u];
    let _e467 = screen;
    let _e469 = size;
    pixels = length((((_e461.xy / vec2(_e464)) - _e467) * (_e469 * 0.5f)));
    let _e473 = pixels;
    if (_e473 <= 1f) {
        return 1f;
    }
    let _e475 = pixels;
    weight = smoothstep(1f, 4f, _e475);
    let _e477 = (*dpdx_);
    let _e478 = (*dpdy_);
    plane = cross(_e477, _e478);
    let _e480 = plane;
    let _e481 = plane;
    area = dot(_e480, _e481);
    let _e483 = area;
    if (_e483 > 0.00000000000000000001f) {
        let _e485 = plane;
        let _e486 = area;
        local_1 = (_e485 * inverseSqrt(_e486));
    } else {
        let _e489 = (*n);
        local_1 = _e489;
    }
    let _e490 = local_1;
    plane = _e490;
    let _e491 = plane;
    let _e492 = (*l);
    if (dot(_e491, _e492) < 0f) {
        let _e495 = plane;
        plane = -(_e495);
    }
    let _e497 = reach;
    let _e499 = (*dpdx_);
    let _e501 = (*dpdy_);
    clearance = max((0.01f * _e497), (0.1f * min(length(_e499), length(_e501))));
    let _e506 = origin;
    let _e508 = unnamed.cameraViewProjection;
    let _e509 = plane;
    let _e510 = reach;
    let _e512 = (_e509 * (0.02f * _e510));
    start = (_e506 + (_e508 * vec4<f32>(_e512.x, _e512.y, _e512.z, 0f)));
    k = 1i;
    loop {
        let _e519 = k;
        if (_e519 <= 8i) {
            let _e521 = k;
            t = (f32(_e521) / 8f);
            let _e524 = start;
            let _e525 = delta;
            let _e526 = t;
            clip = (_e524 + (_e525 * _e526));
            let _e530 = clip[3u];
            if (_e530 <= 0f) {
                break;
            }
            let _e532 = clip;
            let _e535 = clip[3u];
            ndc = (_e532.xyz / vec3(_e535));
            let _e538 = ndc;
            let _e542 = any((abs(_e538.xy) > vec2<f32>(1f, 1f)));
            phi_1515_ = _e542;
            if !(_e542) {
                let _e545 = ndc[2u];
                phi_1515_ = (_e545 < 0f);
            }
            let _e548 = phi_1515_;
            phi_1522_ = _e548;
            if !(_e548) {
                let _e551 = ndc[2u];
                phi_1522_ = (_e551 > 1f);
            }
            let _e554 = phi_1522_;
            if _e554 {
                break;
            }
            let _e555 = ndc;
            let _e560 = size;
            let _e562 = size;
            let _e569 = size;
            uv = ((floor(clamp((((_e555.xy * 0.5f) + vec2(0.5f)) * _e560), vec2<f32>(0f, 0f), (_e562 - vec2(1f)))) + vec2(0.5f)) / _e569);
            let _e571 = uv;
            center = ((_e571 * 2f) - vec2(1f));
            let _e576 = uv[1u];
            uv[1u] = (1f - _e576);
            let _e579 = uv;
            let _e580 = textureSampleLevel(sceneDepthTexture, sceneDepthSampler, _e579, 0f);
            d = _e580.x;
            let _e582 = d;
            let _e584 = ndc[2u];
            if (_e582 >= _e584) {
                continue;
            }
            let _e586 = uv;
            let _e587 = size;
            let _e589 = gl_FragCoord_1;
            offset = ((_e586 * _e587) - _e589.xy);
            let _e593 = gl_FragCoord_1[2u];
            let _e594 = (*depthSlope);
            let _e595 = offset;
            expected = (_e593 + dot(_e594, _e595));
            let _e598 = d;
            let _e599 = expected;
            let _e603 = offset[0u];
            let _e607 = offset[1u];
            if (abs((_e598 - _e599)) <= (0.0000004f * ((1f + abs(_e603)) + abs(_e607)))) {
                continue;
            }
            let _e613 = unnamed.cameraInverse;
            let _e614 = center;
            let _e615 = d;
            hit = (_e613 * vec4<f32>(_e614.x, _e614.y, _e615, 1f));
            let _e621 = hit[3u];
            let _e622 = hit;
            let _e625 = (_e622.xyz / vec3(_e621));
            hit[0u] = _e625.x;
            hit[1u] = _e625.y;
            hit[2u] = _e625.z;
            let _e632 = hit;
            let _e634 = (*p_2);
            let _e636 = plane;
            let _e638 = clearance;
            if (dot((_e632.xyz - _e634), _e636) <= _e638) {
                continue;
            }
            let _e640 = (*p_2);
            let _e641 = plane;
            let _e643 = (*l);
            let _e644 = t;
            let _e647 = reach;
            q_1 = (_e640 + (((_e641 * 0.02f) + (_e643 * _e644)) * _e647));
            let _e651 = unnamed_1.camera;
            let _e653 = q_1;
            let _e656 = unnamed_1.camera;
            let _e658 = hit;
            gap = (distance(_e651.xyz, _e653) - distance(_e656.xyz, _e658.xyz));
            let _e662 = gap;
            let _e663 = reach;
            let _e666 = gap;
            let _e667 = reach;
            if ((_e662 > (0.01f * _e663)) && (_e666 < _e667)) {
                let _e670 = k;
                let _e674 = weight;
                return mix(1f, (f32((_e670 - 1i)) / 8f), _e674);
            }
            continue;
        } else {
            break;
        }
        continuing {
            let _e676 = k;
            k = (_e676 + 1i);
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

    let _e438 = (*i);
    let _e441 = unnamed.cascadeTexels[_e438];
    texel = _e441;
    let _e444 = unnamed.cascadeView[3u];
    count = _e444;
    let _e445 = textureDimensions(shadowMapTexture, 0i);
    size_1 = f32(vec2<i32>(_e445).y);
    let _e451 = unnamed.cascadeSettings[1u];
    let _e452 = texel;
    let _e453 = size_1;
    let _e456 = size_1;
    radius = max((_e451 / (_e452 * _e453)), (1.5f / _e456));
    let _e459 = (*i);
    let _e462 = unnamed.cascadeMatrices[_e459];
    m = _e462;
    let _e463 = m;
    let _e464 = (*p_3);
    let _e465 = (*n_1);
    let _e466 = texel;
    let _e469 = (_e464 + (_e465 * (1.4f * _e466)));
    c_1 = (_e463 * vec4<f32>(_e469.x, _e469.y, _e469.z, 1f));
    let _e475 = m;
    let _e476 = (*dpdx_1);
    ex = (_e475 * vec4<f32>(_e476.x, _e476.y, _e476.z, 0f)).xyz;
    let _e483 = m;
    let _e484 = (*dpdy_1);
    ey = (_e483 * vec4<f32>(_e484.x, _e484.y, _e484.z, 0f)).xyz;
    let _e491 = ex;
    ux = (_e491.xy * 0.5f);
    let _e494 = ey;
    uy = (_e494.xy * 0.5f);
    let _e497 = c_1;
    uv_1 = ((_e497.xy * 0.5f) + vec2(0.5f));
    let _e503 = uv_1[1u];
    uv_1[1u] = (1f - _e503);
    let _e507 = ux[1u];
    ux[1u] = -(_e507);
    let _e511 = uy[1u];
    uy[1u] = -(_e511);
    let _e515 = ux[0u];
    let _e517 = uy[1u];
    let _e520 = ux[1u];
    let _e522 = uy[0u];
    det = ((_e515 * _e517) - (_e520 * _e522));
    let _e525 = det;
    if (abs(_e525) > 0.00000000000001f) {
        let _e529 = ex[2u];
        let _e531 = uy[1u];
        let _e534 = ey[2u];
        let _e536 = ux[1u];
        let _e540 = ey[2u];
        let _e542 = ux[0u];
        let _e545 = ex[2u];
        let _e547 = uy[0u];
        let _e551 = det;
        local_2 = (vec2<f32>(((_e529 * _e531) - (_e534 * _e536)), ((_e540 * _e542) - (_e545 * _e547))) / vec2(_e551));
    } else {
        local_2 = vec2<f32>(0f, 0f);
    }
    let _e554 = local_2;
    slope = _e554;
    let _e555 = radius;
    let _e557 = texel;
    let _e559 = size_1;
    let _e561 = (*i);
    let _e564 = unnamed.cascadeDepths[_e561];
    limit = ((((4f * _e555) * _e557) * _e559) / _e564);
    let _e567 = c_1[2u];
    let _e568 = texel;
    let _e570 = (*i);
    let _e573 = unnamed.cascadeDepths[_e570];
    let _e576 = slope;
    let _e578 = size_1;
    let _e580 = limit;
    z = ((_e567 - ((0.6f * _e568) / _e573)) - min((length(_e576) / _e578), _e580));
    let _e583 = size_1;
    lo = vec2((0.5f / _e583));
    let _e586 = lo;
    hi = (vec2<f32>(1f, 1f) - _e586);
    v = 0f;
    let _e588 = radius;
    offset_1 = (vec2<f32>(-0.326f, -0.406f) * _e588);
    let _e590 = uv_1;
    let _e591 = offset_1;
    let _e593 = lo;
    let _e594 = hi;
    q_2 = clamp((_e590 + _e591), _e593, _e594);
    let _e596 = z;
    let _e597 = slope;
    let _e598 = offset_1;
    let _e600 = limit;
    let _e602 = limit;
    plane_1 = (_e596 + clamp(dot(_e597, _e598), -(_e600), _e602));
    let _e605 = plane_1;
    let _e606 = (*i);
    let _e609 = q_2[0u];
    let _e611 = count;
    let _e614 = q_2[1u];
    let _e616 = textureSampleLevel(shadowMapTexture, shadowMapSampler, vec2<f32>(((f32(_e606) + _e609) / _e611), _e614), 0f);
    let _e619 = v;
    v = (_e619 + step(_e605, _e616.x));
    let _e621 = radius;
    offset_2 = (vec2<f32>(-0.84f, -0.074f) * _e621);
    let _e623 = uv_1;
    let _e624 = offset_2;
    let _e626 = lo;
    let _e627 = hi;
    q_3 = clamp((_e623 + _e624), _e626, _e627);
    let _e629 = z;
    let _e630 = slope;
    let _e631 = offset_2;
    let _e633 = limit;
    let _e635 = limit;
    plane_2 = (_e629 + clamp(dot(_e630, _e631), -(_e633), _e635));
    let _e638 = plane_2;
    let _e639 = (*i);
    let _e642 = q_3[0u];
    let _e644 = count;
    let _e647 = q_3[1u];
    let _e649 = textureSampleLevel(shadowMapTexture, shadowMapSampler, vec2<f32>(((f32(_e639) + _e642) / _e644), _e647), 0f);
    let _e652 = v;
    v = (_e652 + step(_e638, _e649.x));
    let _e654 = radius;
    offset_3 = (vec2<f32>(-0.696f, 0.457f) * _e654);
    let _e656 = uv_1;
    let _e657 = offset_3;
    let _e659 = lo;
    let _e660 = hi;
    q_4 = clamp((_e656 + _e657), _e659, _e660);
    let _e662 = z;
    let _e663 = slope;
    let _e664 = offset_3;
    let _e666 = limit;
    let _e668 = limit;
    plane_3 = (_e662 + clamp(dot(_e663, _e664), -(_e666), _e668));
    let _e671 = plane_3;
    let _e672 = (*i);
    let _e675 = q_4[0u];
    let _e677 = count;
    let _e680 = q_4[1u];
    let _e682 = textureSampleLevel(shadowMapTexture, shadowMapSampler, vec2<f32>(((f32(_e672) + _e675) / _e677), _e680), 0f);
    let _e685 = v;
    v = (_e685 + step(_e671, _e682.x));
    let _e687 = radius;
    offset_4 = (vec2<f32>(-0.203f, 0.621f) * _e687);
    let _e689 = uv_1;
    let _e690 = offset_4;
    let _e692 = lo;
    let _e693 = hi;
    q_5 = clamp((_e689 + _e690), _e692, _e693);
    let _e695 = z;
    let _e696 = slope;
    let _e697 = offset_4;
    let _e699 = limit;
    let _e701 = limit;
    plane_4 = (_e695 + clamp(dot(_e696, _e697), -(_e699), _e701));
    let _e704 = plane_4;
    let _e705 = (*i);
    let _e708 = q_5[0u];
    let _e710 = count;
    let _e713 = q_5[1u];
    let _e715 = textureSampleLevel(shadowMapTexture, shadowMapSampler, vec2<f32>(((f32(_e705) + _e708) / _e710), _e713), 0f);
    let _e718 = v;
    v = (_e718 + step(_e704, _e715.x));
    let _e720 = radius;
    offset_5 = (vec2<f32>(0.962f, -0.195f) * _e720);
    let _e722 = uv_1;
    let _e723 = offset_5;
    let _e725 = lo;
    let _e726 = hi;
    q_6 = clamp((_e722 + _e723), _e725, _e726);
    let _e728 = z;
    let _e729 = slope;
    let _e730 = offset_5;
    let _e732 = limit;
    let _e734 = limit;
    plane_5 = (_e728 + clamp(dot(_e729, _e730), -(_e732), _e734));
    let _e737 = plane_5;
    let _e738 = (*i);
    let _e741 = q_6[0u];
    let _e743 = count;
    let _e746 = q_6[1u];
    let _e748 = textureSampleLevel(shadowMapTexture, shadowMapSampler, vec2<f32>(((f32(_e738) + _e741) / _e743), _e746), 0f);
    let _e751 = v;
    v = (_e751 + step(_e737, _e748.x));
    let _e753 = radius;
    offset_6 = (vec2<f32>(0.473f, -0.48f) * _e753);
    let _e755 = uv_1;
    let _e756 = offset_6;
    let _e758 = lo;
    let _e759 = hi;
    q_7 = clamp((_e755 + _e756), _e758, _e759);
    let _e761 = z;
    let _e762 = slope;
    let _e763 = offset_6;
    let _e765 = limit;
    let _e767 = limit;
    plane_6 = (_e761 + clamp(dot(_e762, _e763), -(_e765), _e767));
    let _e770 = plane_6;
    let _e771 = (*i);
    let _e774 = q_7[0u];
    let _e776 = count;
    let _e779 = q_7[1u];
    let _e781 = textureSampleLevel(shadowMapTexture, shadowMapSampler, vec2<f32>(((f32(_e771) + _e774) / _e776), _e779), 0f);
    let _e784 = v;
    v = (_e784 + step(_e770, _e781.x));
    let _e786 = radius;
    offset_7 = (vec2<f32>(0.519f, 0.767f) * _e786);
    let _e788 = uv_1;
    let _e789 = offset_7;
    let _e791 = lo;
    let _e792 = hi;
    q_8 = clamp((_e788 + _e789), _e791, _e792);
    let _e794 = z;
    let _e795 = slope;
    let _e796 = offset_7;
    let _e798 = limit;
    let _e800 = limit;
    plane_7 = (_e794 + clamp(dot(_e795, _e796), -(_e798), _e800));
    let _e803 = plane_7;
    let _e804 = (*i);
    let _e807 = q_8[0u];
    let _e809 = count;
    let _e812 = q_8[1u];
    let _e814 = textureSampleLevel(shadowMapTexture, shadowMapSampler, vec2<f32>(((f32(_e804) + _e807) / _e809), _e812), 0f);
    let _e817 = v;
    v = (_e817 + step(_e803, _e814.x));
    let _e819 = radius;
    offset_8 = (vec2<f32>(0.185f, -0.893f) * _e819);
    let _e821 = uv_1;
    let _e822 = offset_8;
    let _e824 = lo;
    let _e825 = hi;
    q_9 = clamp((_e821 + _e822), _e824, _e825);
    let _e827 = z;
    let _e828 = slope;
    let _e829 = offset_8;
    let _e831 = limit;
    let _e833 = limit;
    plane_8 = (_e827 + clamp(dot(_e828, _e829), -(_e831), _e833));
    let _e836 = plane_8;
    let _e837 = (*i);
    let _e840 = q_9[0u];
    let _e842 = count;
    let _e845 = q_9[1u];
    let _e847 = textureSampleLevel(shadowMapTexture, shadowMapSampler, vec2<f32>(((f32(_e837) + _e840) / _e842), _e845), 0f);
    let _e850 = v;
    v = (_e850 + step(_e836, _e847.x));
    let _e852 = radius;
    offset_9 = (vec2<f32>(0.507f, 0.064f) * _e852);
    let _e854 = uv_1;
    let _e855 = offset_9;
    let _e857 = lo;
    let _e858 = hi;
    q_10 = clamp((_e854 + _e855), _e857, _e858);
    let _e860 = z;
    let _e861 = slope;
    let _e862 = offset_9;
    let _e864 = limit;
    let _e866 = limit;
    plane_9 = (_e860 + clamp(dot(_e861, _e862), -(_e864), _e866));
    let _e869 = plane_9;
    let _e870 = (*i);
    let _e873 = q_10[0u];
    let _e875 = count;
    let _e878 = q_10[1u];
    let _e880 = textureSampleLevel(shadowMapTexture, shadowMapSampler, vec2<f32>(((f32(_e870) + _e873) / _e875), _e878), 0f);
    let _e883 = v;
    v = (_e883 + step(_e869, _e880.x));
    let _e885 = radius;
    offset_10 = (vec2<f32>(0.896f, 0.412f) * _e885);
    let _e887 = uv_1;
    let _e888 = offset_10;
    let _e890 = lo;
    let _e891 = hi;
    q_11 = clamp((_e887 + _e888), _e890, _e891);
    let _e893 = z;
    let _e894 = slope;
    let _e895 = offset_10;
    let _e897 = limit;
    let _e899 = limit;
    plane_10 = (_e893 + clamp(dot(_e894, _e895), -(_e897), _e899));
    let _e902 = plane_10;
    let _e903 = (*i);
    let _e906 = q_11[0u];
    let _e908 = count;
    let _e911 = q_11[1u];
    let _e913 = textureSampleLevel(shadowMapTexture, shadowMapSampler, vec2<f32>(((f32(_e903) + _e906) / _e908), _e911), 0f);
    let _e916 = v;
    v = (_e916 + step(_e902, _e913.x));
    let _e918 = radius;
    offset_11 = (vec2<f32>(-0.322f, -0.933f) * _e918);
    let _e920 = uv_1;
    let _e921 = offset_11;
    let _e923 = lo;
    let _e924 = hi;
    q_12 = clamp((_e920 + _e921), _e923, _e924);
    let _e926 = z;
    let _e927 = slope;
    let _e928 = offset_11;
    let _e930 = limit;
    let _e932 = limit;
    plane_11 = (_e926 + clamp(dot(_e927, _e928), -(_e930), _e932));
    let _e935 = plane_11;
    let _e936 = (*i);
    let _e939 = q_12[0u];
    let _e941 = count;
    let _e944 = q_12[1u];
    let _e946 = textureSampleLevel(shadowMapTexture, shadowMapSampler, vec2<f32>(((f32(_e936) + _e939) / _e941), _e944), 0f);
    let _e949 = v;
    v = (_e949 + step(_e935, _e946.x));
    let _e951 = radius;
    offset_12 = (vec2<f32>(-0.792f, -0.598f) * _e951);
    let _e953 = uv_1;
    let _e954 = offset_12;
    let _e956 = lo;
    let _e957 = hi;
    q_13 = clamp((_e953 + _e954), _e956, _e957);
    let _e959 = z;
    let _e960 = slope;
    let _e961 = offset_12;
    let _e963 = limit;
    let _e965 = limit;
    plane_12 = (_e959 + clamp(dot(_e960, _e961), -(_e963), _e965));
    let _e968 = plane_12;
    let _e969 = (*i);
    let _e972 = q_13[0u];
    let _e974 = count;
    let _e977 = q_13[1u];
    let _e979 = textureSampleLevel(shadowMapTexture, shadowMapSampler, vec2<f32>(((f32(_e969) + _e972) / _e974), _e977), 0f);
    let _e982 = v;
    v = (_e982 + step(_e968, _e979.x));
    let _e984 = v;
    return (_e984 / 12f);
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

    let _e402 = (*p_4);
    let _e404 = unnamed_1.camera;
    let _e408 = unnamed.cascadeView;
    depth = dot((_e402 - _e404.xyz), _e408.xyz);
    let _e413 = unnamed.cascadeView[3u];
    count_1 = i32(_e413);
    let _e417 = unnamed.cascadeSettings[3u];
    previous = _e417;
    i_1 = 0i;
    loop {
        let _e418 = i_1;
        if (_e418 < 4i) {
            let _e420 = i_1;
            let _e421 = count_1;
            if (_e420 >= _e421) {
                break;
            }
            let _e423 = i_1;
            let _e426 = unnamed.cascadeSplits[_e423];
            split = _e426;
            let _e427 = depth;
            let _e428 = split;
            if (_e427 <= _e428) {
                let _e430 = i_1;
                param_4 = _e430;
                let _e431 = (*p_4);
                param_5 = _e431;
                let _e432 = (*n_2);
                param_6 = _e432;
                let _e433 = (*dpdx_2);
                param_7 = _e433;
                let _e434 = (*dpdy_2);
                param_8 = _e434;
                let _e435 = cascadeVisibility_u0028_i1_u003b_vf3_u003b_vf3_u003b_vf3_u003b_vf3_u003b((&param_4), (&param_5), (&param_6), (&param_7), (&param_8));
                v_1 = _e435;
                let _e436 = split;
                let _e437 = previous;
                let _e441 = unnamed.cascadeSettings[0u];
                band = ((_e436 - _e437) * _e441);
                let _e443 = band;
                if (_e443 > 0f) {
                    let _e445 = split;
                    let _e446 = band;
                    let _e448 = split;
                    let _e449 = depth;
                    local_3 = smoothstep((_e445 - _e446), _e448, _e449);
                } else {
                    local_3 = 0f;
                }
                let _e451 = local_3;
                f_1 = _e451;
                let _e452 = f_1;
                if (_e452 > 0f) {
                    let _e454 = v_1;
                    let _e455 = i_1;
                    let _e457 = count_1;
                    if ((_e455 + 1i) < _e457) {
                        let _e459 = i_1;
                        param_9 = (_e459 + 1i);
                        let _e461 = (*p_4);
                        param_10 = _e461;
                        let _e462 = (*n_2);
                        param_11 = _e462;
                        let _e463 = (*dpdx_2);
                        param_12 = _e463;
                        let _e464 = (*dpdy_2);
                        param_13 = _e464;
                        let _e465 = cascadeVisibility_u0028_i1_u003b_vf3_u003b_vf3_u003b_vf3_u003b_vf3_u003b((&param_9), (&param_10), (&param_11), (&param_12), (&param_13));
                        local_4 = _e465;
                    } else {
                        local_4 = 1f;
                    }
                    let _e466 = local_4;
                    let _e467 = f_1;
                    v_1 = mix(_e454, _e466, _e467);
                }
                let _e469 = v_1;
                return _e469;
            }
            let _e470 = split;
            previous = _e470;
            continue;
        } else {
            break;
        }
        continuing {
            let _e471 = i_1;
            i_1 = (_e471 + 1i);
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
    var phi_385_: bool;
    var phi_392_: bool;

    let _e386 = (*p_5);
    let _e388 = (*p_5);
    edge = min(_e386.xy, (vec2(1f) - _e388.xy));
    let _e394 = edge[0u];
    let _e396 = edge[1u];
    fade = smoothstep(0f, 0.065f, min(_e394, _e396));
    let _e399 = fade;
    let _e400 = (_e399 == 0f);
    phi_385_ = _e400;
    if !(_e400) {
        let _e403 = (*p_5)[2u];
        phi_385_ = (_e403 < 0f);
    }
    let _e406 = phi_385_;
    phi_392_ = _e406;
    if !(_e406) {
        let _e409 = (*p_5)[2u];
        phi_392_ = (_e409 > 1f);
    }
    let _e412 = phi_392_;
    if _e412 {
        return 1f;
    }
    let _e413 = textureDimensions(shadowMapTexture, 0i);
    d_1 = (vec2(0.78f) / vec2<f32>(vec2<i32>(_e413)));
    let _e419 = (*p_5)[2u];
    z_1 = (_e419 - 0.00024f);
    let _e421 = z_1;
    let _e422 = (*p_5);
    let _e424 = textureSample(shadowMapTexture, shadowMapSampler, _e422.xy);
    v_2 = step(_e421, _e424.x);
    let _e427 = d_1;
    a_1 = (_e427 * vec2<f32>(0.53f, 1.23f));
    let _e429 = d_1;
    b = (_e429 * vec2<f32>(1.23f, -0.53f));
    let _e431 = z_1;
    let _e432 = (*p_5);
    let _e434 = a_1;
    let _e436 = textureSample(shadowMapTexture, shadowMapSampler, (_e432.xy + _e434));
    let _e439 = z_1;
    let _e440 = (*p_5);
    let _e442 = a_1;
    let _e444 = textureSample(shadowMapTexture, shadowMapSampler, (_e440.xy - _e442));
    let _e448 = v_2;
    v_2 = (_e448 + (step(_e431, _e436.x) + step(_e439, _e444.x)));
    let _e450 = z_1;
    let _e451 = (*p_5);
    let _e453 = b;
    let _e455 = textureSample(shadowMapTexture, shadowMapSampler, (_e451.xy + _e453));
    let _e458 = z_1;
    let _e459 = (*p_5);
    let _e461 = b;
    let _e463 = textureSample(shadowMapTexture, shadowMapSampler, (_e459.xy - _e461));
    let _e467 = v_2;
    v_2 = (_e467 + (step(_e450, _e455.x) + step(_e458, _e463.x)));
    let _e469 = v_2;
    let _e471 = fade;
    return mix(1f, (_e469 * 0.2f), _e471);
}

fn cloudCover_u0028_vf2_u003b_f1_u003b_vf4_u003b_vf4_u003b(xz: ptr<function, vec2<f32>>, time: ptr<function, f32>, layer: ptr<function, vec4<f32>>, motion: ptr<function, vec4<f32>>) -> f32 {
    var p_6: vec2<f32>;
    var n_3: f32;
    var param_14: vec2<f32>;
    var param_15: vec2<f32>;
    var param_16: vec2<f32>;

    let _e387 = (*xz);
    let _e388 = (*motion);
    let _e390 = (*time);
    let _e394 = (*motion)[2u];
    p_6 = ((_e387 - (_e388.xy * _e390)) / vec2(_e394));
    let _e397 = p_6;
    param_14 = _e397;
    let _e398 = noise2_u0028_vf2_u003b((&param_14));
    let _e400 = p_6;
    param_15 = ((_e400 * 2.03f) + vec2(7.1f));
    let _e404 = noise2_u0028_vf2_u003b((&param_15));
    let _e407 = p_6;
    param_16 = ((_e407 * 4.11f) + vec2(2.3f));
    let _e411 = noise2_u0028_vf2_u003b((&param_16));
    n_3 = (((0.5f * _e398) + (0.3f * _e404)) + (0.2f * _e411));
    let _e415 = (*layer)[2u];
    let _e419 = (*layer)[2u];
    let _e422 = n_3;
    return smoothstep(((1f - _e415) - 0.12f), ((1f - _e419) + 0.12f), _e422);
}

fn cloudShadow_u0028_vf3_u003b_vf3_u003b_f1_u003b_vf4_u003b_vf4_u003b(p_7: ptr<function, vec3<f32>>, l_1: ptr<function, vec3<f32>>, time_1: ptr<function, f32>, layer_1: ptr<function, vec4<f32>>, motion_1: ptr<function, vec4<f32>>) -> f32 {
    var t_1: f32;
    var depth_1: f32;
    var param_17: vec2<f32>;
    var param_18: f32;
    var param_19: vec4<f32>;
    var param_20: vec4<f32>;
    var phi_1825_: bool;
    var phi_1832_: bool;
    var phi_1839_: bool;

    phi_1825_ = NO_CLOUD_SHADOWS;
    if !(NO_CLOUD_SHADOWS) {
        let _e391 = (*layer_1)[1u];
        phi_1825_ = (_e391 <= 0f);
    }
    let _e394 = phi_1825_;
    phi_1832_ = _e394;
    if !(_e394) {
        let _e397 = (*motion_1)[3u];
        phi_1832_ = (_e397 <= 0f);
    }
    let _e400 = phi_1832_;
    phi_1839_ = _e400;
    if !(_e400) {
        let _e403 = (*l_1)[1u];
        phi_1839_ = (_e403 <= 0.01f);
    }
    let _e406 = phi_1839_;
    if _e406 {
        return 1f;
    }
    let _e408 = (*layer_1)[0u];
    let _e410 = (*layer_1)[1u];
    let _e414 = (*p_7)[1u];
    let _e417 = (*l_1)[1u];
    t_1 = (((_e408 + (0.5f * _e410)) - _e414) / _e417);
    let _e419 = t_1;
    if (_e419 <= 0f) {
        return 1f;
    }
    let _e421 = (*p_7);
    let _e423 = (*l_1);
    let _e425 = t_1;
    param_17 = (_e421.xz + (_e423.xz * _e425));
    let _e428 = (*time_1);
    param_18 = _e428;
    let _e429 = (*layer_1);
    param_19 = _e429;
    let _e430 = (*motion_1);
    param_20 = _e430;
    let _e431 = cloudCover_u0028_vf2_u003b_f1_u003b_vf4_u003b_vf4_u003b((&param_17), (&param_18), (&param_19), (&param_20));
    let _e433 = (*layer_1)[3u];
    let _e436 = (*layer_1)[1u];
    let _e440 = (*l_1)[1u];
    depth_1 = ((((_e431 * _e433) * _e436) * 0.6f) / _e440);
    let _e442 = depth_1;
    let _e446 = (*motion_1)[3u];
    return mix(1f, exp(-(_e442)), _e446);
}

fn unitOr_u0028_vf3_u003b_vf3_u003b(v_3: ptr<function, vec3<f32>>, fallback: ptr<function, vec3<f32>>) -> vec3<f32> {
    var length2_: f32;
    var local_5: vec3<f32>;

    let _e382 = (*v_3);
    let _e383 = (*v_3);
    length2_ = dot(_e382, _e383);
    let _e385 = length2_;
    if (_e385 > 0.00000000000000000001f) {
        let _e387 = (*v_3);
        let _e388 = length2_;
        local_5 = (_e387 * inverseSqrt(_e388));
    } else {
        let _e391 = (*fallback);
        local_5 = _e391;
    }
    let _e392 = local_5;
    return _e392;
}

fn sunVisibility_u0028_vf3_u003b_vf3_u003b_vf3_u003b_vf2_u003b(n_4: ptr<function, vec3<f32>>, dpdx_3: ptr<function, vec3<f32>>, dpdy_3: ptr<function, vec3<f32>>, depthSlope_1: ptr<function, vec2<f32>>) -> f32 {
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
    var b_1: vec3<f32>;
    var local_6: vec3<f32>;
    var param_29: vec3<f32>;
    var param_30: vec3<f32>;
    var param_31: vec3<f32>;
    var param_32: vec3<f32>;
    var param_33: vec3<f32>;
    var param_34: vec3<f32>;
    var param_35: vec3<f32>;
    var param_36: vec3<f32>;
    var param_37: vec3<f32>;
    var param_38: vec2<f32>;
    var phi_1945_: bool;

    let _e406 = unnamed_1.sun;
    param_21 = _e406.xyz;
    param_22 = vec3<f32>(0f, 0f, 0f);
    let _e408 = unitOr_u0028_vf3_u003b_vf3_u003b((&param_21), (&param_22));
    l_2 = _e408;
    let _e409 = world_1;
    param_23 = _e409;
    let _e410 = l_2;
    param_24 = _e410;
    let _e413 = unnamed_1.camera[3u];
    param_25 = _e413;
    let _e415 = unnamed.cloudLayer;
    param_26 = _e415;
    let _e417 = unnamed.cloudMotion;
    param_27 = _e417;
    let _e418 = cloudShadow_u0028_vf3_u003b_vf3_u003b_f1_u003b_vf4_u003b_vf4_u003b((&param_23), (&param_24), (&param_25), (&param_26), (&param_27));
    clouds = _e418;
    phi_1945_ = NO_CASCADES;
    if !(NO_CASCADES) {
        let _e422 = unnamed.cascadeView[3u];
        phi_1945_ = (_e422 < 0.5f);
    }
    let _e425 = phi_1945_;
    if _e425 {
        let _e427 = unnamed_1.drawLightProjection;
        let _e428 = world_1;
        let _e429 = surfaceNormal_1;
        let _e431 = (_e428 + (_e429 * 0.022f));
        shadowCoord = (_e427 * vec4<f32>(_e431.x, _e431.y, _e431.z, 1f)).xyz;
        let _e438 = shadowCoord;
        let _e442 = ((_e438.xy * vec2<f32>(0.5f, -0.5f)) + vec2(0.5f));
        shadowCoord[0u] = _e442.x;
        shadowCoord[1u] = _e442.y;
        let _e447 = shadowCoord;
        param_28 = _e447;
        let _e448 = visibility_u0028_vf3_u003b((&param_28));
        let _e449 = clouds;
        return (_e448 * _e449);
    }
    let _e451 = (*n_4);
    let _e452 = l_2;
    if (dot(_e451, _e452) < 0f) {
        let _e455 = (*n_4);
        local_6 = -(_e455);
    } else {
        let _e457 = (*n_4);
        local_6 = _e457;
    }
    let _e458 = local_6;
    b_1 = _e458;
    let _e459 = world_1;
    param_29 = _e459;
    let _e460 = b_1;
    param_30 = _e460;
    let _e461 = (*dpdx_3);
    param_31 = _e461;
    let _e462 = (*dpdy_3);
    param_32 = _e462;
    let _e463 = cascadedVisibility_u0028_vf3_u003b_vf3_u003b_vf3_u003b_vf3_u003b((&param_29), (&param_30), (&param_31), (&param_32));
    let _e464 = world_1;
    param_33 = _e464;
    let _e465 = b_1;
    param_34 = _e465;
    let _e466 = l_2;
    param_35 = _e466;
    let _e467 = (*dpdx_3);
    param_36 = _e467;
    let _e468 = (*dpdy_3);
    param_37 = _e468;
    let _e469 = (*depthSlope_1);
    param_38 = _e469;
    let _e470 = contactShadow_u0028_vf3_u003b_vf3_u003b_vf3_u003b_vf3_u003b_vf3_u003b_vf2_u003b((&param_33), (&param_34), (&param_35), (&param_36), (&param_37), (&param_38));
    let _e472 = clouds;
    return ((_e463 * _e470) * _e472);
}

fn debugDraw_u0028_() -> i32 {
    let _e379 = surfaceMode[2u];
    return i32(_e379);
}

fn linearToSrgb_u0028_vf3_u003b(c_2: ptr<function, vec3<f32>>) -> vec3<f32> {
    let _e379 = (*c_2);
    (*c_2) = clamp(_e379, vec3(0f), vec3(1f));
    let _e383 = (*c_2);
    let _e388 = (*c_2);
    let _e390 = (*c_2);
    return select(((pow(_e383, vec3<f32>(0.41666666f, 0.41666666f, 0.41666666f)) * 1.055f) - vec3(0.055f)), (_e388 * 12.92f), (_e390 <= vec3<f32>(0.0031308f, 0.0031308f, 0.0031308f)));
}

fn debugPixel_u0028_i1_u003b_vf3_u003b_vf3_u003b_f1_u003b_vf3_u003b_vf3_u003b_vf3_u003b_f1_u003b(view: ptr<function, i32>, base: ptr<function, vec3<f32>>, n_5: ptr<function, vec3<f32>>, roughness: ptr<function, f32>, direct: ptr<function, vec3<f32>>, indirect: ptr<function, vec3<f32>>, reflection: ptr<function, vec3<f32>>, shadow: ptr<function, f32>) -> vec4<f32> {
    var c_3: vec3<f32>;
    var param_39: vec3<f32>;
    var id: u32;
    var param_40: vec3<f32>;
    var param_41: vec3<f32>;
    var param_42: vec3<f32>;

    c_3 = vec3<f32>(0f, 0f, 0f);
    let _e392 = (*view);
    if (_e392 == 1i) {
        let _e394 = (*base);
        param_39 = _e394;
        let _e395 = linearToSrgb_u0028_vf3_u003b((&param_39));
        c_3 = _e395;
    } else {
        let _e396 = (*view);
        if (_e396 == 2i) {
            let _e398 = (*n_5);
            c_3 = clamp(((_e398 * 0.5f) + vec3(0.5f)), vec3(0f), vec3(1f));
        } else {
            let _e405 = (*view);
            if (_e405 == 3i) {
                let _e407 = (*roughness);
                c_3 = vec3(_e407);
            } else {
                let _e409 = (*view);
                if (_e409 == 4i) {
                    let _e411 = world_1;
                    let _e413 = unnamed_1.camera;
                    c_3 = vec3(clamp((1f - (log2((1f + distance(_e411, _e413.xyz))) / 10.001409f)), 0f, 1f));
                } else {
                    let _e422 = (*view);
                    if (_e422 == 5i) {
                        let _e424 = debugDraw_u0028_();
                        id = ((bitcast<u32>((_e424 + 1i)) * 10368889u) & 16777215u);
                        let _e429 = id;
                        let _e433 = id;
                        let _e438 = id;
                        c_3 = (vec3<f32>(f32((_e429 >> u32(16i))), f32(((_e433 >> u32(8i)) & 255u)), f32((_e438 & 255u))) / vec3(255f));
                    } else {
                        let _e444 = (*view);
                        if (_e444 == 6i) {
                            let _e446 = (*direct);
                            param_40 = _e446;
                            let _e447 = linearToSrgb_u0028_vf3_u003b((&param_40));
                            c_3 = _e447;
                        } else {
                            let _e448 = (*view);
                            if (_e448 == 7i) {
                                let _e450 = (*indirect);
                                param_41 = _e450;
                                let _e451 = linearToSrgb_u0028_vf3_u003b((&param_41));
                                c_3 = _e451;
                            } else {
                                let _e452 = (*view);
                                if (_e452 == 8i) {
                                    let _e454 = (*reflection);
                                    param_42 = _e454;
                                    let _e455 = linearToSrgb_u0028_vf3_u003b((&param_42));
                                    c_3 = _e455;
                                } else {
                                    let _e456 = (*view);
                                    if (_e456 == 9i) {
                                        let _e458 = (*shadow);
                                        c_3 = vec3(_e458);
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
    let _e460 = c_3;
    return vec4<f32>(_e460.x, _e460.y, _e460.z, 1f);
}

fn grade_u0028_vf3_u003b_vf2_u003b(c_4: ptr<function, vec3<f32>>, ndc_1: ptr<function, vec2<f32>>) -> vec3<f32> {
    var toe: vec3<f32>;

    let _e383 = unnamed_1.sun[3u];
    let _e384 = (*c_4);
    (*c_4) = (_e384 * _e383);
    let _e386 = (*c_4);
    toe = max(vec3<f32>(0f, 0f, 0f), (_e386 - vec3(0.68f)));
    let _e390 = (*c_4);
    let _e392 = toe;
    let _e394 = toe;
    (*c_4) = (min(_e390, vec3<f32>(0.68f, 0.68f, 0.68f)) + ((_e392 * 0.34f) / (_e394 + vec3(0.34f))));
    let _e399 = (*c_4);
    (*c_4) = (((_e399 - vec3(0.43f)) * 1.105f) + vec3(0.43f));
    let _e405 = (*c_4);
    let _e408 = (*c_4);
    (*c_4) = mix(vec3(dot(_e405, vec3<f32>(0.24f, 0.67f, 0.09f))), _e408, vec3(1.11f));
    let _e412 = (*c_4)[2u];
    let _e416 = (*c_4);
    (*c_4) = (_e416 + (vec3<f32>(0.012f, 0.021f, 0.046f) * (1f - smoothstep(0f, 0.52f, _e412))));
    let _e418 = (*c_4);
    let _e419 = (*ndc_1);
    let _e420 = (*ndc_1);
    return (_e418 * (1f - (0.105f * dot(_e419, _e420))));
}

fn sky_u0028_vf3_u003b_f1_u003b(dir: ptr<function, vec3<f32>>, light_2: ptr<function, f32>) -> vec3<f32> {
    var up: f32;
    var c_5: vec3<f32>;
    var halo: f32;
    var st: vec2<f32>;
    var cloud: f32;
    var param_43: vec2<f32>;
    var param_44: vec2<f32>;
    var param_45: vec2<f32>;
    var cover: f32;
    var cloudTint: vec3<f32>;

    let _e391 = (*dir)[1u];
    up = max(_e391, 0f);
    let _e394 = unnamed_1.fog;
    let _e396 = up;
    c_5 = mix(_e394.xyz, vec3<f32>(0.23f, 0.53f, 0.74f), vec3(smoothstep(0f, 0.54f, _e396)));
    let _e400 = c_5;
    let _e401 = up;
    c_5 = mix(_e400, vec3<f32>(0.105f, 0.275f, 0.52f), vec3(smoothstep(0.46f, 1f, _e401)));
    let _e405 = (*light_2);
    halo = pow(_e405, 9f);
    let _e407 = halo;
    let _e409 = c_5;
    c_5 = (_e409 + (vec3<f32>(0.39f, 0.205f, 0.035f) * _e407));
    let _e411 = (*dir);
    let _e413 = up;
    let _e419 = unnamed_1.camera[3u];
    st = ((_e411.xz * (1.65f / (_e413 + 0.085f))) + vec2<f32>((_e419 * 0.009f), 0f));
    let _e423 = st;
    param_43 = _e423;
    let _e424 = noise2_u0028_vf2_u003b((&param_43));
    let _e426 = st;
    param_44 = (_e426 * 2.15f);
    let _e428 = noise2_u0028_vf2_u003b((&param_44));
    let _e431 = st;
    param_45 = (_e431 * 5.2f);
    let _e433 = noise2_u0028_vf2_u003b((&param_45));
    cloud = (((0.55f * _e424) + (0.29f * _e428)) + (0.16f * _e433));
    let _e436 = cloud;
    let _e438 = up;
    cover = (smoothstep(0.48f, 0.72f, _e436) * smoothstep(0.015f, 0.19f, _e438));
    let _e441 = cloud;
    cloudTint = mix(vec3<f32>(1f, 0.904f, 0.766f), vec3<f32>(0.606f, 0.655f, 0.733f), vec3(smoothstep(0.54f, 0.75f, _e441)));
    let _e445 = c_5;
    let _e446 = cloudTint;
    let _e447 = halo;
    let _e450 = cover;
    c_5 = mix(_e445, (_e446 + (vec3<f32>(0.28f, 0.152f, 0.025f) * _e447)), vec3((_e450 * 0.85f)));
    let _e454 = (*light_2);
    let _e457 = (*light_2);
    let _e462 = c_5;
    c_5 = (_e462 + (vec3<f32>(1f, 0.725f, 0.386f) * ((pow(_e454, 74f) * 0.55f) + (0.62f * pow(_e457, 580f)))));
    let _e464 = c_5;
    let _e465 = (*light_2);
    return (_e464 + (vec3<f32>(2f, 2f, 2f) * smoothstep(0.99965f, 0.99978f, _e465)));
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

    let _e387 = screenPosition[3u];
    reach_1 = _e387;
    let _e388 = reach_1;
    if (_e388 <= 0f) {
        return 1f;
    }
    let _e390 = screenPosition;
    let _e393 = screenPosition[2u];
    ndc_2 = (_e390.xy / vec2(_e393));
    let _e396 = ndc_2;
    uv_2 = ((_e396 * 0.5f) + vec2(0.5f));
    let _e401 = uv_2[1u];
    uv_2[1u] = (1f - _e401);
    let _e404 = uv_2;
    let _e405 = textureSampleLevel(sceneDepthTexture, sceneDepthSampler, _e404, 0f);
    d_2 = _e405.x;
    let _e407 = d_2;
    if (_e407 >= 0.9999998f) {
        return 1f;
    }
    let _e410 = unnamed.cameraInverse;
    let _e411 = ndc_2;
    let _e412 = d_2;
    hit_1 = (_e410 * vec4<f32>(_e411.x, _e411.y, _e412, 1f));
    let _e418 = hit_1[3u];
    let _e419 = hit_1;
    let _e422 = (_e419.xyz / vec3(_e418));
    hit_1[0u] = _e422.x;
    hit_1[1u] = _e422.y;
    hit_1[2u] = _e422.z;
    let _e429 = hit_1;
    let _e431 = world_1;
    behind = (_e429.xyz - _e431);
    let _e433 = behind;
    let _e434 = world_1;
    let _e436 = unnamed_1.camera;
    if (dot(_e433, (_e434 - _e436.xyz)) > 0f) {
        let _e441 = behind;
        local_7 = length(_e441);
    } else {
        local_7 = 0f;
    }
    let _e443 = local_7;
    gap_1 = _e443;
    let _e444 = reach_1;
    let _e445 = gap_1;
    return smoothstep(0f, _e444, _e445);
}

fn debugView_u0028_() -> i32 {
    if NO_DEBUG_VIEWS {
        return 0i;
    }
    let _e379 = surfaceMode[3u];
    return i32(_e379);
}

fn applyHaze_u0028_vf3_u003b(c_6: ptr<function, vec3<f32>>) -> vec3<f32> {
    var path: vec3<f32>;
    var dist: f32;
    var light_3: f32;
    var air: f32;
    var airColor: vec3<f32>;
    var param_46: f32;
    var param_47: f32;
    var param_48: vec3<f32>;

    let _e389 = unnamed_1.fog[3u];
    if (_e389 <= 0f) {
        let _e391 = (*c_6);
        return _e391;
    }
    let _e392 = world_1;
    let _e394 = unnamed_1.camera;
    path = (_e392 - _e394.xyz);
    let _e397 = path;
    dist = length(_e397);
    let _e399 = path;
    let _e400 = dist;
    let _e405 = unnamed_1.sun;
    light_3 = max(0f, dot((_e399 / vec3(max(_e400, 0.001f))), _e405.xyz));
    let _e411 = unnamed_1.fog[3u];
    let _e413 = dist;
    let _e418 = world_1[1u];
    air = (1f - exp(((-(_e411) * max(0f, (_e413 - 3f))) * (0.86f + (0.14f * clamp((1f - (_e418 * 0.05f)), 0f, 1f))))));
    let _e427 = light_3;
    param_46 = _e427;
    let _e428 = hazeColor_u0028_f1_u003b((&param_46));
    let _e429 = light_3;
    param_47 = _e429;
    let _e430 = hazeGlow_u0028_f1_u003b((&param_47));
    airColor = (_e428 + _e430);
    let _e432 = (*c_6);
    let _e433 = airColor;
    param_48 = _e433;
    let _e434 = srgbToLinear_u0028_vf3_u003b((&param_48));
    let _e435 = air;
    return mix(_e432, _e434, vec3(_e435));
}

fn rainHeight_u0028_vi2_u003b_i1_u003b(at: ptr<function, vec2<i32>>, layer_2: ptr<function, i32>) -> f32 {
    var side: i32;

    let _e384 = unnamed.rainMap[2i][1u];
    side = i32(_e384);
    let _e386 = side;
    let _e388 = (*at);
    (*at) = (_e388 & vec2((_e386 - 1i)));
    let _e391 = (*layer_2);
    let _e392 = side;
    let _e398 = (*at)[0u];
    let _e403 = (*at)[1u];
    let _e405 = textureLoad(localLightDataTexture, vec2<i32>(((256i + (_e391 * (_e392 >> u32(2i)))) + (_e398 >> u32(2i))), _e403), 0i);
    let _e407 = (*at)[0u];
    let _e408 = (_e407 & 3i);
    return select(select(select(_e405[0i], _e405[1i], (1i == _e408)), _e405[2i], (2i == _e408)), _e405[3i], (3i == _e408));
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
    var param_49: vec2<i32>;
    var param_50: i32;
    var param_51: vec2<i32>;
    var param_52: i32;
    var param_53: vec2<i32>;
    var param_54: i32;
    var param_55: vec2<i32>;
    var param_56: i32;
    var covered: vec4<f32>;
    var phi_2229_: bool;

    let _e399 = (*layer_3);
    if (_e399 == 0i) {
        let _e404 = unnamed.rainMap[2i][2u];
        local_8 = _e404;
    } else {
        let _e408 = unnamed.rainMap[2i][3u];
        local_8 = _e408;
    }
    let _e409 = local_8;
    if (_e409 < 0.5f) {
        return 0f;
    }
    let _e411 = (*layer_3);
    let _e414 = unnamed.rainMap[_e411];
    window = _e414;
    let _e415 = (*p_8);
    let _e417 = window;
    let _e420 = (*p_8)[1u];
    let _e426 = unnamed.rainMap[2i][0u];
    let _e429 = (*n_6);
    at_1 = ((((_e415.xz + (_e417.zw * _e420)) / vec2(_e426)) + (_e429.xz * 1.5f)) - vec2(0.5f));
    let _e436 = (*p_8)[1u];
    let _e440 = unnamed.rainMap[2i][0u];
    let _e443 = (*n_6)[1u];
    height = (_e436 + ((1.5f * _e440) * _e443));
    let _e446 = at_1;
    first = floor(_e446);
    let _e448 = first;
    let _e449 = window;
    inside = (_e448 - _e449.xy);
    let _e452 = inside;
    let _e454 = any((_e452 < vec2<f32>(0f, 0f)));
    phi_2229_ = _e454;
    if !(_e454) {
        let _e456 = inside;
        let _e460 = unnamed.rainMap[2i][1u];
        phi_2229_ = any((_e456 >= vec2((_e460 - 1f))));
    }
    let _e466 = phi_2229_;
    if _e466 {
        return 0f;
    }
    let _e467 = first;
    texel_1 = vec2<i32>(_e467);
    let _e469 = at_1;
    let _e470 = first;
    f_2 = (_e469 - _e470);
    let _e472 = texel_1;
    param_49 = _e472;
    let _e473 = (*layer_3);
    param_50 = _e473;
    let _e474 = rainHeight_u0028_vi2_u003b_i1_u003b((&param_49), (&param_50));
    let _e475 = texel_1;
    param_51 = (_e475 + vec2<i32>(1i, 0i));
    let _e477 = (*layer_3);
    param_52 = _e477;
    let _e478 = rainHeight_u0028_vi2_u003b_i1_u003b((&param_51), (&param_52));
    let _e479 = texel_1;
    param_53 = (_e479 + vec2<i32>(0i, 1i));
    let _e481 = (*layer_3);
    param_54 = _e481;
    let _e482 = rainHeight_u0028_vi2_u003b_i1_u003b((&param_53), (&param_54));
    let _e483 = texel_1;
    param_55 = (_e483 + vec2<i32>(1i, 1i));
    let _e485 = (*layer_3);
    param_56 = _e485;
    let _e486 = rainHeight_u0028_vi2_u003b_i1_u003b((&param_55), (&param_56));
    above = vec4<f32>(_e474, _e478, _e482, _e486);
    let _e488 = above;
    let _e489 = height;
    covered = select(vec4<f32>(0f, 0f, 0f, 0f), vec4<f32>(1f, 1f, 1f, 1f), (_e488 > vec4(_e489)));
    let _e494 = covered[0u];
    let _e496 = covered[1u];
    let _e498 = f_2[0u];
    let _e501 = covered[2u];
    let _e503 = covered[3u];
    let _e505 = f_2[0u];
    let _e508 = f_2[1u];
    return mix(mix(_e494, _e496, _e498), mix(_e501, _e503, _e505), _e508);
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

    let _e392 = unnamed.weatherData[1i][3u];
    count_2 = i32(_e392);
    let _e396 = unnamed.weatherData[2i];
    let _e401 = unnamed.weatherData[3i][3u];
    slant = (_e396.xy / vec2(max(_e401, 0.001f)));
    cover_1 = 0f;
    i_2 = 0i;
    loop {
        let _e405 = i_2;
        if (_e405 < 8i) {
            let _e407 = i_2;
            let _e408 = count_2;
            if (_e407 >= _e408) {
                break;
            }
            let _e410 = i_2;
            let _e415 = unnamed.weatherData[(4i + (2i * _e410))];
            lo_1 = _e415.xyz;
            let _e417 = i_2;
            let _e422 = unnamed.weatherData[(5i + (2i * _e417))];
            hi_1 = _e422.xyz;
            let _e425 = lo_1[1u];
            let _e427 = (*p_9)[1u];
            h = (_e425 - _e427);
            let _e429 = h;
            if (_e429 < 0f) {
                continue;
            }
            let _e431 = (*p_9);
            let _e433 = slant;
            let _e434 = h;
            q_14 = (_e431.xz - (_e433 * _e434));
            let _e438 = q_14[0u];
            let _e440 = lo_1[0u];
            let _e443 = hi_1[0u];
            let _e445 = q_14[0u];
            let _e449 = q_14[1u];
            let _e451 = lo_1[2u];
            let _e454 = hi_1[2u];
            let _e456 = q_14[1u];
            inside_1 = min(min((_e438 - _e440), (_e443 - _e445)), min((_e449 - _e451), (_e454 - _e456)));
            let _e460 = h;
            edge_1 = (0.08f + (0.03f * _e460));
            let _e463 = cover_1;
            let _e464 = edge_1;
            let _e466 = edge_1;
            let _e467 = inside_1;
            cover_1 = max(_e463, smoothstep(-(_e464), _e466, _e467));
            continue;
        } else {
            break;
        }
        continuing {
            let _e470 = i_2;
            i_2 = (_e470 + 1i);
        }
    }
    let _e472 = cover_1;
    return _e472;
}

fn lightningLight_u0028_vf3_u003b_f1_u003b_f1_u003b_vf3_u003b(base_1: ptr<function, vec3<f32>>, metallic: ptr<function, f32>, ao: ptr<function, f32>, n_7: ptr<function, vec3<f32>>) -> vec3<f32> {
    var flash: f32;
    var cover_2: f32;
    var param_57: vec3<f32>;
    var param_58: vec3<f32>;
    var param_59: vec3<f32>;
    var param_60: vec3<f32>;
    var param_61: vec3<f32>;
    var param_62: i32;
    var open: f32;

    let _e394 = unnamed.weatherData[1i][2u];
    flash = _e394;
    let _e395 = flash;
    if (NO_WEATHER || (_e395 <= 0f)) {
        return vec3<f32>(0f, 0f, 0f);
    }
    let _e398 = world_1;
    param_57 = _e398;
    let _e399 = shelterCover_u0028_vf3_u003b((&param_57));
    let _e400 = surfaceNormal_1;
    param_58 = _e400;
    param_59 = vec3<f32>(0f, 1f, 0f);
    let _e401 = unitOr_u0028_vf3_u003b_vf3_u003b((&param_58), (&param_59));
    let _e402 = world_1;
    param_60 = _e402;
    param_61 = _e401;
    param_62 = 0i;
    let _e403 = mapCover_u0028_vf3_u003b_vf3_u003b_i1_u003b((&param_60), (&param_61), (&param_62));
    cover_2 = max(_e399, _e403);
    let _e405 = cover_2;
    open = (1f - (0.75f * _e405));
    let _e408 = flash;
    let _e409 = open;
    let _e413 = unnamed.weatherData[3i];
    let _e416 = (*base_1);
    let _e418 = (*metallic);
    let _e421 = (*ao);
    let _e424 = (*n_7)[1u];
    return (((((_e413.xyz * (_e408 * _e409)) * _e416) * (1f - _e418)) * _e421) * (0.35f + (0.65f * max(_e424, 0f))));
}

fn innerTile_u0028_vf2_u003b_f1_u003b(uv_3: ptr<function, vec2<f32>>, pitch: ptr<function, f32>) -> vec2<f32> {
    let _e380 = (*uv_3);
    let _e381 = (*pitch);
    let _e386 = (*pitch);
    return ((vec2(1f) + (_e380 * (_e381 - 2f))) / vec2(_e386));
}

fn pointFace_u0028_vf3_u003b(ray: ptr<function, vec3<f32>>) -> i32 {
    var a_2: vec3<f32>;
    var phi_2955_: bool;

    let _e380 = (*ray);
    a_2 = abs(_e380);
    let _e383 = a_2[0u];
    let _e385 = a_2[1u];
    let _e386 = (_e383 >= _e385);
    phi_2955_ = _e386;
    if _e386 {
        let _e388 = a_2[0u];
        let _e390 = a_2[2u];
        phi_2955_ = (_e388 >= _e390);
    }
    let _e393 = phi_2955_;
    if _e393 {
        let _e395 = (*ray)[0u];
        return select(1i, 0i, (_e395 >= 0f));
    }
    let _e399 = a_2[1u];
    let _e401 = a_2[2u];
    if (_e399 >= _e401) {
        let _e404 = (*ray)[1u];
        return select(3i, 2i, (_e404 >= 0f));
    }
    let _e408 = (*ray)[2u];
    return select(5i, 4i, (_e408 >= 0f));
}

fn cubeFace_u0028_vf3_u003b_f1_u003b(d_3: ptr<function, vec3<f32>>, pitch_1: ptr<function, f32>) -> vec2<f32> {
    var face: i32;
    var param_63: vec3<f32>;
    var st_1: vec2<f32>;
    var local_9: f32;
    var local_10: f32;
    var local_11: f32;
    var param_64: vec2<f32>;
    var param_65: f32;

    let _e388 = (*d_3);
    param_63 = _e388;
    let _e389 = pointFace_u0028_vf3_u003b((&param_63));
    face = _e389;
    let _e390 = face;
    if (_e390 < 2i) {
        let _e392 = face;
        if (_e392 == 0i) {
            let _e395 = (*d_3)[2u];
            local_9 = -(_e395);
        } else {
            let _e398 = (*d_3)[2u];
            local_9 = _e398;
        }
        let _e399 = local_9;
        let _e401 = (*d_3)[1u];
        let _e405 = (*d_3)[0u];
        st_1 = (vec2<f32>(_e399, -(_e401)) / vec2(abs(_e405)));
    } else {
        let _e409 = face;
        if (_e409 < 4i) {
            let _e412 = (*d_3)[0u];
            let _e413 = face;
            if (_e413 == 2i) {
                let _e416 = (*d_3)[2u];
                local_10 = _e416;
            } else {
                let _e418 = (*d_3)[2u];
                local_10 = -(_e418);
            }
            let _e420 = local_10;
            let _e423 = (*d_3)[1u];
            st_1 = (vec2<f32>(_e412, _e420) / vec2(abs(_e423)));
        } else {
            let _e427 = face;
            if (_e427 == 4i) {
                let _e430 = (*d_3)[0u];
                local_11 = _e430;
            } else {
                let _e432 = (*d_3)[0u];
                local_11 = -(_e432);
            }
            let _e434 = local_11;
            let _e436 = (*d_3)[1u];
            let _e440 = (*d_3)[2u];
            st_1 = (vec2<f32>(_e434, -(_e436)) / vec2(abs(_e440)));
        }
    }
    let _e444 = face;
    let _e447 = st_1;
    param_64 = ((_e447 * 0.5f) + vec2(0.5f));
    let _e451 = (*pitch_1);
    param_65 = _e451;
    let _e452 = innerTile_u0028_vf2_u003b_f1_u003b((&param_64), (&param_65));
    return (vec2<f32>(f32(_e444), 0f) + _e452);
}

fn environmentFace_u0028_vf3_u003b_f1_u003b(direction: ptr<function, vec3<f32>>, pitch_2: ptr<function, f32>) -> vec2<f32> {
    var c_7: f32;
    var s: f32;
    var param_66: vec3<f32>;
    var param_67: f32;

    let _e387 = unnamed.localLights[0i][2u];
    c_7 = _e387;
    let _e391 = unnamed.localLights[0i][3u];
    s = _e391;
    let _e392 = c_7;
    let _e394 = (*direction)[0u];
    let _e396 = s;
    let _e398 = (*direction)[2u];
    let _e402 = (*direction)[1u];
    let _e403 = s;
    let _e405 = (*direction)[0u];
    let _e407 = c_7;
    let _e409 = (*direction)[2u];
    param_66 = vec3<f32>(((_e392 * _e394) - (_e396 * _e398)), _e402, ((_e403 * _e405) + (_e407 * _e409)));
    let _e413 = (*pitch_2);
    param_67 = _e413;
    let _e414 = cubeFace_u0028_vf3_u003b_f1_u003b((&param_66), (&param_67));
    return _e414;
}

fn layerDiffuse_u0028_vf2_u003b_f1_u003b_vf2_u003b(face_1: ptr<function, vec2<f32>>, layer_4: ptr<function, f32>, grid: ptr<function, vec2<f32>>) -> vec3<f32> {
    let _e381 = (*face_1);
    let _e382 = (*layer_4);
    let _e387 = (*grid);
    let _e389 = textureSampleLevel(environmentMapTexture, environmentMapSampler, ((_e381 + vec2<f32>(0f, (6f + (8f * _e382)))) / _e387), 0f);
    return _e389.xyz;
}

fn layerSpecular_u0028_vf2_u003b_f1_u003b_f1_u003b_vf2_u003b(face_2: ptr<function, vec2<f32>>, layer_5: ptr<function, f32>, roughness_1: ptr<function, f32>, grid_1: ptr<function, vec2<f32>>) -> vec3<f32> {
    var row: f32;
    var lo_2: vec2<f32>;
    var hi_2: vec2<f32>;

    let _e385 = (*roughness_1);
    row = (_e385 * 5f);
    let _e387 = (*face_2);
    let _e388 = row;
    let _e390 = (*layer_5);
    lo_2 = (_e387 + vec2<f32>(0f, (floor(_e388) + (8f * _e390))));
    let _e395 = (*face_2);
    let _e396 = row;
    let _e398 = (*layer_5);
    hi_2 = (_e395 + vec2<f32>(0f, (ceil(_e396) + (8f * _e398))));
    let _e403 = lo_2;
    let _e404 = (*grid_1);
    let _e406 = textureSampleLevel(environmentMapTexture, environmentMapSampler, (_e403 / _e404), 0f);
    let _e408 = hi_2;
    let _e409 = (*grid_1);
    let _e411 = textureSampleLevel(environmentMapTexture, environmentMapSampler, (_e408 / _e409), 0f);
    let _e413 = row;
    return mix(_e406.xyz, _e411.xyz, vec3(fract(_e413)));
}

fn probeDirection_u0028_i1_u003b_vf3_u003b_vf3_u003b(i_3: ptr<function, i32>, p_10: ptr<function, vec3<f32>>, r: ptr<function, vec3<f32>>) -> vec3<f32> {
    var center_1: vec3<f32>;
    var extents: vec3<f32>;
    var low: vec3<f32>;
    var high: vec3<f32>;
    var t_2: f32;
    var axis: i32;
    var local_12: vec3<f32>;

    let _e388 = (*i_3);
    let _e393 = unnamed.reflectionData[(4i + (2i * _e388))];
    center_1 = _e393.xyz;
    let _e395 = (*i_3);
    let _e400 = unnamed.reflectionData[(5i + (2i * _e395))];
    extents = _e400.xyz;
    let _e402 = center_1;
    let _e403 = extents;
    let _e405 = (*p_10);
    low = ((_e402 - _e403) - _e405);
    let _e407 = center_1;
    let _e408 = extents;
    let _e410 = (*p_10);
    high = ((_e407 + _e408) - _e410);
    t_2 = 1000000000000000000000000000000f;
    axis = 0i;
    loop {
        let _e412 = axis;
        if (_e412 < 3i) {
            let _e414 = axis;
            let _e416 = (*r)[_e414];
            if (abs(_e416) >= 0.000001f) {
                let _e419 = t_2;
                let _e420 = axis;
                let _e422 = low[_e420];
                let _e423 = axis;
                let _e425 = (*r)[_e423];
                let _e427 = axis;
                let _e429 = high[_e427];
                let _e430 = axis;
                let _e432 = (*r)[_e430];
                t_2 = min(_e419, max((_e422 / _e425), (_e429 / _e432)));
            }
            continue;
        } else {
            break;
        }
        continuing {
            let _e436 = axis;
            axis = (_e436 + 1i);
        }
    }
    let _e438 = t_2;
    if (_e438 < 100000000000000000000000000000f) {
        let _e440 = (*p_10);
        let _e441 = (*r);
        let _e442 = t_2;
        let _e446 = center_1;
        local_12 = ((_e440 + (_e441 * max(_e442, 0f))) - _e446);
    } else {
        let _e448 = (*r);
        local_12 = _e448;
    }
    let _e449 = local_12;
    return _e449;
}

fn probeWeight_u0028_i1_u003b_vf3_u003b(i_4: ptr<function, i32>, p_11: ptr<function, vec3<f32>>) -> f32 {
    var shape: vec4<f32>;
    var size_2: vec4<f32>;
    var inside_2: vec3<f32>;
    var margin: f32;
    var local_13: f32;

    let _e385 = (*i_4);
    let _e390 = unnamed.reflectionData[(4i + (2i * _e385))];
    shape = _e390;
    let _e391 = (*i_4);
    let _e396 = unnamed.reflectionData[(5i + (2i * _e391))];
    size_2 = _e396;
    let _e397 = size_2;
    let _e399 = (*p_11);
    let _e400 = shape;
    inside_2 = (_e397.xyz - abs((_e399 - _e400.xyz)));
    let _e406 = inside_2[0u];
    let _e408 = inside_2[1u];
    let _e410 = inside_2[2u];
    margin = min(_e406, min(_e408, _e410));
    let _e413 = margin;
    if (_e413 <= 0f) {
        return 0f;
    }
    let _e416 = shape[3u];
    if (_e416 > 0f) {
        let _e418 = margin;
        let _e420 = shape[3u];
        local_13 = min((_e418 / _e420), 1f);
    } else {
        local_13 = 1f;
    }
    let _e423 = local_13;
    return _e423;
}

fn bakedTexel_u0028_i1_u003b_i1_u003b(x: ptr<function, i32>, y: ptr<function, i32>) -> vec4<f32> {
    let _e382 = unnamed.bakedLight[0i];
    let _e385 = (*x);
    let _e386 = (*y);
    let _e389 = textureLoad(environmentMapTexture, (vec2<i32>(_e382.xy) + vec2<i32>(_e385, _e386)), 0i);
    return _e389;
}

fn octahedral_u0028_vf3_u003b(d_4: ptr<function, vec3<f32>>) -> vec2<f32> {
    var a_3: vec3<f32>;
    var p_12: vec2<f32>;

    let _e381 = (*d_4);
    a_3 = abs(_e381);
    let _e383 = (*d_4);
    let _e386 = a_3[0u];
    let _e388 = a_3[1u];
    let _e391 = a_3[2u];
    p_12 = (_e383.xy / vec2(((_e386 + _e388) + _e391)));
    let _e396 = (*d_4)[2u];
    if (_e396 < 0f) {
        let _e398 = p_12;
        let _e404 = p_12[0u];
        let _e408 = p_12[1u];
        p_12 = ((vec2(1f) - abs(_e398.yx)) * vec2<f32>(select(-1f, 1f, (_e404 >= 0f)), select(-1f, 1f, (_e408 >= 0f))));
    }
    let _e413 = p_12;
    return ((_e413 * 0.5f) + vec2(0.5f));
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
    var param_68: vec3<f32>;
    var param_69: vec3<f32>;
    var away_1: vec3<f32>;
    var range: f32;
    var tile: vec2<f32>;
    var param_70: vec3<f32>;
    var param_71: vec3<f32>;
    var param_72: vec3<f32>;
    var moments: vec2<f32>;
    var variance: f32;
    var past: f32;
    var seen: f32;
    var param_73: i32;
    var param_74: i32;
    var param_75: i32;
    var param_76: i32;
    var param_77: i32;
    var param_78: i32;
    var param_79: i32;
    var param_80: i32;

    let _e426 = unnamed.bakedLight[3i];
    count_3 = vec3<i32>(_e426.xyz);
    let _e430 = count_3[0u];
    if (_e430 < 1i) {
        return vec4<f32>(0f, 0f, 0f, 0f);
    }
    let _e434 = unnamed.bakedLight[2i];
    spacing = _e434.xyz;
    let _e436 = count_3;
    last = vec3<f32>((_e436 - vec3(1i)));
    let _e440 = world_1;
    let _e443 = unnamed.bakedLight[1i];
    let _e446 = spacing;
    cell = ((_e440 - _e443.xyz) / _e446);
    let _e448 = cell;
    let _e450 = cell;
    let _e451 = last;
    beyond = max(max(-(_e448), (_e450 - _e451)), vec3<f32>(0f, 0f, 0f));
    let _e456 = beyond[0u];
    let _e458 = beyond[1u];
    let _e460 = beyond[2u];
    inside_3 = min((2f - (2f * max(_e456, max(_e458, _e460)))), 1f);
    let _e466 = inside_3;
    if (_e466 <= 0f) {
        return vec4<f32>(0f, 0f, 0f, 0f);
    }
    let _e469 = spacing[0u];
    let _e471 = spacing[1u];
    let _e473 = spacing[2u];
    nearest = min(_e469, min(_e471, _e473));
    let _e476 = world_1;
    let _e477 = (*n_8);
    let _e479 = (*v_4);
    let _e483 = nearest;
    from_ = (_e476 + ((((_e477 * 0.6f) + (_e479 * 0.4f)) * 0.25f) * _e483));
    let _e486 = cell;
    let _e488 = last;
    low_1 = vec3<i32>(clamp(floor(_e486), vec3<f32>(0f, 0f, 0f), _e488));
    let _e491 = cell;
    let _e492 = low_1;
    part = clamp((_e491 - vec3<f32>(_e492)), vec3<f32>(0f, 0f, 0f), vec3<f32>(1f, 1f, 1f));
    let _e499 = unnamed.bakedLight[0i][2u];
    columns = (i32(_e499) / 8i);
    let _e502 = (*n_8);
    across = vec4<f32>(1f, _e502.x, _e502.y, _e502.z);
    light_4 = vec3<f32>(0f, 0f, 0f);
    total = 0f;
    i_5 = 0i;
    loop {
        let _e507 = i_5;
        if (_e507 < 8i) {
            let _e509 = i_5;
            let _e511 = i_5;
            let _e515 = i_5;
            corner = vec3<i32>((_e509 & 1i), ((_e511 >> u32(1i)) & 1i), (_e515 >> u32(2i)));
            let _e519 = part;
            let _e522 = part;
            let _e523 = corner;
            share = mix((vec3(1f) - _e519), _e522, vec3<f32>(_e523));
            let _e527 = share[0u];
            let _e529 = share[1u];
            let _e532 = share[2u];
            weight_1 = ((_e527 * _e529) * _e532);
            let _e534 = weight_1;
            if (_e534 < 0.0001f) {
                continue;
            }
            let _e536 = low_1;
            let _e537 = corner;
            let _e539 = count_3;
            at_2 = min((_e536 + _e537), (_e539 - vec3(1i)));
            let _e544 = at_2[2u];
            let _e546 = count_3[1u];
            let _e549 = at_2[1u];
            let _e552 = count_3[0u];
            let _e555 = at_2[0u];
            index = ((((_e544 * _e546) + _e549) * _e552) + _e555);
            let _e557 = index;
            let _e558 = columns;
            x_1 = ((_e557 - (i32(floor((f32(_e557) / f32(_e558)))) * _e558)) * 8i);
            let _e570 = unnamed.bakedLight[1i][3u];
            let _e572 = index;
            let _e573 = columns;
            y_1 = (i32(_e570) + ((_e572 / _e573) * 9i));
            let _e579 = unnamed.bakedLight[1i];
            let _e581 = at_2;
            let _e583 = spacing;
            probe = (_e579.xyz + (vec3<f32>(_e581) * _e583));
            let _e586 = probe;
            let _e587 = world_1;
            param_68 = (_e586 - _e587);
            let _e589 = (*n_8);
            param_69 = _e589;
            let _e590 = unitOr_u0028_vf3_u003b_vf3_u003b((&param_68), (&param_69));
            let _e591 = (*n_8);
            facing = ((0.5f * dot(_e590, _e591)) + 0.5f);
            let _e595 = facing;
            let _e596 = facing;
            let _e599 = weight_1;
            weight_1 = (_e599 * ((_e595 * _e596) + 0.05f));
            let _e601 = from_;
            let _e602 = probe;
            away_1 = (_e601 - _e602);
            let _e604 = away_1;
            range = length(_e604);
            let _e606 = x_1;
            let _e608 = y_1;
            let _e614 = away_1;
            param_70 = _e614;
            let _e615 = (*n_8);
            param_71 = _e615;
            let _e616 = unitOr_u0028_vf3_u003b_vf3_u003b((&param_70), (&param_71));
            param_72 = _e616;
            let _e617 = octahedral_u0028_vf3_u003b((&param_72));
            tile = ((vec2<f32>(f32(_e606), f32((_e608 + 1i))) + vec2(1f)) + (_e617 * 6f));
            let _e622 = unnamed.bakedLight[0i];
            let _e624 = tile;
            let _e626 = textureDimensions(environmentMapTexture, 0i);
            let _e630 = textureSampleLevel(environmentMapTexture, environmentMapSampler, ((_e622.xy + _e624) / vec2<f32>(vec2<i32>(_e626))), 0f);
            moments = _e630.xy;
            let _e632 = range;
            let _e634 = moments[0u];
            if (_e632 > _e634) {
                let _e637 = moments[1u];
                let _e639 = moments[0u];
                let _e641 = moments[0u];
                variance = abs((_e637 - (_e639 * _e641)));
                let _e645 = range;
                let _e647 = moments[0u];
                past = (_e645 - _e647);
                let _e649 = variance;
                let _e650 = variance;
                let _e651 = past;
                let _e652 = past;
                seen = (_e649 / max((_e650 + (_e651 * _e652)), 0.00000001f));
                let _e657 = seen;
                let _e658 = seen;
                let _e660 = seen;
                let _e663 = weight_1;
                weight_1 = (_e663 * max(((_e657 * _e658) * _e660), 0.0001f));
            }
            let _e665 = x_1;
            param_73 = (_e665 + 3i);
            let _e667 = y_1;
            param_74 = _e667;
            let _e668 = bakedTexel_u0028_i1_u003b_i1_u003b((&param_73), (&param_74));
            if (_e668.x < 0.5f) {
                let _e671 = weight_1;
                weight_1 = (_e671 * 0.001f);
            }
            let _e673 = weight_1;
            let _e674 = x_1;
            param_75 = _e674;
            let _e675 = y_1;
            param_76 = _e675;
            let _e676 = bakedTexel_u0028_i1_u003b_i1_u003b((&param_75), (&param_76));
            let _e677 = across;
            let _e679 = x_1;
            param_77 = (_e679 + 1i);
            let _e681 = y_1;
            param_78 = _e681;
            let _e682 = bakedTexel_u0028_i1_u003b_i1_u003b((&param_77), (&param_78));
            let _e683 = across;
            let _e685 = x_1;
            param_79 = (_e685 + 2i);
            let _e687 = y_1;
            param_80 = _e687;
            let _e688 = bakedTexel_u0028_i1_u003b_i1_u003b((&param_79), (&param_80));
            let _e689 = across;
            let _e694 = light_4;
            light_4 = (_e694 + (max(vec3<f32>(dot(_e676, _e677), dot(_e682, _e683), dot(_e688, _e689)), vec3<f32>(0f, 0f, 0f)) * _e673));
            let _e696 = weight_1;
            let _e697 = total;
            total = (_e697 + _e696);
            continue;
        } else {
            break;
        }
        continuing {
            let _e699 = i_5;
            i_5 = (_e699 + 1i);
        }
    }
    let _e701 = light_4;
    let _e702 = total;
    let _e705 = (_e701 / vec3(max(_e702, 0.000000000001f)));
    let _e706 = inside_3;
    return vec4<f32>(_e705.x, _e705.y, _e705.z, _e706);
}

fn lightmapLight_u0028_vf3_u003b(n_9: ptr<function, vec3<f32>>) -> vec3<f32> {
    var chart: i32;
    var width: i32;
    var place: vec4<f32>;
    var param_81: i32;
    var param_82: i32;
    var at_3: vec2<f32>;
    var size_3: vec2<f32>;
    var light_5: vec3<f32>;
    var from_1: vec3<f32>;
    var flatLight: f32;
    var param_83: vec3<f32>;
    var param_84: vec3<f32>;

    let _e392 = lightmapCoord_1[2u];
    chart = i32((_e392 + 0.5f));
    let _e398 = unnamed.bakedLight[0i][2u];
    width = i32(_e398);
    let _e400 = chart;
    let _e401 = width;
    let _e412 = unnamed.bakedLight[2i][3u];
    let _e414 = chart;
    let _e415 = width;
    param_81 = (_e400 - (i32(floor((f32(_e400) / f32(_e401)))) * _e401));
    param_82 = (i32(_e412) + (_e414 / _e415));
    let _e418 = bakedTexel_u0028_i1_u003b_i1_u003b((&param_81), (&param_82));
    place = _e418;
    let _e421 = unnamed.bakedLight[0i];
    let _e423 = place;
    let _e428 = lightmapCoord_1;
    let _e431 = place;
    at_3 = (((_e421.xy + _e423.xy) + vec2(0.5f)) + (clamp(_e428.xy, vec2<f32>(0f, 0f), vec2<f32>(1f, 1f)) * (_e431.zw - vec2(1f))));
    let _e437 = textureDimensions(environmentMapTexture, 0i);
    size_3 = vec2<f32>(vec2<i32>(_e437));
    let _e440 = at_3;
    let _e441 = size_3;
    let _e443 = textureSampleLevel(environmentMapTexture, environmentMapSampler, (_e440 / _e441), 0f);
    light_5 = _e443.xyz;
    let _e445 = at_3;
    let _e449 = unnamed.bakedLight[0i][3u];
    let _e452 = size_3;
    let _e454 = textureSampleLevel(environmentMapTexture, environmentMapSampler, ((_e445 + vec2<f32>(0f, _e449)) / _e452), 0f);
    from_1 = _e454.xyz;
    let _e456 = from_1;
    let _e457 = surfaceNormal_1;
    param_83 = _e457;
    let _e458 = (*n_9);
    param_84 = _e458;
    let _e459 = unitOr_u0028_vf3_u003b_vf3_u003b((&param_83), (&param_84));
    flatLight = (1f + max(dot(_e456, _e459), 0f));
    let _e463 = light_5;
    let _e464 = from_1;
    let _e465 = (*n_9);
    let _e468 = flatLight;
    return (_e463 * clamp(((1f + dot(_e464, _e465)) / _e468), 0f, 2f));
}

fn bakedIrradiance_u0028_vf3_u003b_vf3_u003b(n_10: ptr<function, vec3<f32>>, v_5: ptr<function, vec3<f32>>) -> vec4<f32> {
    var local_14: vec4<f32>;
    var param_85: vec3<f32>;
    var param_86: vec3<f32>;
    var param_87: vec3<f32>;
    var phi_5188_: bool;

    phi_5188_ = NO_BAKED_LIGHT;
    if !(NO_BAKED_LIGHT) {
        let _e388 = unnamed.bakedLight[0i][2u];
        phi_5188_ = (_e388 < 0.5f);
    }
    let _e391 = phi_5188_;
    if _e391 {
        return vec4<f32>(0f, 0f, 0f, 0f);
    }
    let _e394 = unnamed.skyLight[1i];
    let _e395 = _e394.xyz;
    let _e401 = lightmapCoord_1[2u];
    if (_e401 > -0.5f) {
        let _e403 = (*n_10);
        param_85 = _e403;
        let _e404 = lightmapLight_u0028_vf3_u003b((&param_85));
        local_14 = vec4<f32>(_e404.x, _e404.y, _e404.z, 1f);
    } else {
        let _e409 = (*n_10);
        param_86 = _e409;
        let _e410 = (*v_5);
        param_87 = _e410;
        let _e411 = probeLight_u0028_vf3_u003b_vf3_u003b((&param_86), (&param_87));
        local_14 = _e411;
    }
    let _e412 = local_14;
    return (vec4<f32>(_e395.x, _e395.y, _e395.z, 1f) * _e412);
}

fn screenOcclusion_u0028_() -> f32 {
    var phi_4669_: bool;

    phi_4669_ = NO_SCREEN_OCCLUSION;
    if !(NO_SCREEN_OCCLUSION) {
        let _e382 = unnamed.reflectionData[3i][0u];
        phi_4669_ = (_e382 < 0.5f);
    }
    let _e385 = phi_4669_;
    if _e385 {
        return 1f;
    }
    let _e386 = gl_FragCoord_1;
    let _e389 = textureLoad(ambientOcclusionTexture, vec2<i32>(_e386.xy), 0i);
    return _e389.x;
}

fn historyUV_u0028_vf3_u003b(ndc_3: ptr<function, vec3<f32>>) -> vec2<f32> {
    var uv_4: vec2<f32>;

    let _e380 = (*ndc_3);
    uv_4 = ((_e380.xy * 0.5f) + vec2(0.5f));
    let _e386 = uv_4[1u];
    uv_4[1u] = (1f - _e386);
    let _e389 = uv_4;
    return _e389;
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
    var param_88: vec3<f32>;
    var h_1: vec4<f32>;
    var gap_2: f32;
    var lo_3: f32;
    var hi_3: f32;
    var k_2: i32;
    var mid: f32;
    var clip_2: vec4<f32>;
    var ndc_5: vec3<f32>;
    var d_6: f32;
    var param_89: vec3<f32>;
    var clip_3: vec4<f32>;
    var ndc_6: vec3<f32>;
    var uv_5: vec2<f32>;
    var param_90: vec3<f32>;
    var d_7: f32;
    var h_2: vec4<f32>;
    var hit_2: vec3<f32>;
    var before: vec4<f32>;
    var previous_1: vec3<f32>;
    var back: vec2<f32>;
    var param_91: vec3<f32>;
    var pd: f32;
    var ph: vec4<f32>;
    var tolerance: f32;
    var size_4: vec2<f32>;
    var limit_1: vec2<f32>;
    var c_8: vec3<f32>;
    var spread: f32;
    var o: vec2<f32>;
    var param_92: vec3<f32>;
    var edge_2: vec2<f32>;
    var confidence: f32;
    var phi_4074_: bool;
    var phi_4081_: bool;
    var phi_4089_: bool;
    var phi_4096_: bool;
    var phi_4200_: bool;
    var phi_4221_: bool;

    let _e433 = unnamed.reflectionData[0i];
    settings = _e433;
    let _e436 = unnamed.reflectionData[1i];
    history = _e436;
    phi_4074_ = NO_SCREEN_REFLECTIONS;
    if !(NO_SCREEN_REFLECTIONS) {
        let _e441 = unnamed.reflectionData[3i][1u];
        phi_4074_ = (_e441 < 0.5f);
    }
    let _e444 = phi_4074_;
    phi_4081_ = _e444;
    if !(_e444) {
        let _e447 = history[2u];
        phi_4081_ = (_e447 < 0.5f);
    }
    let _e450 = phi_4081_;
    phi_4089_ = _e450;
    if !(_e450) {
        let _e452 = (*roughness_2);
        let _e454 = history[0u];
        phi_4089_ = (_e452 >= _e454);
    }
    let _e457 = phi_4089_;
    phi_4096_ = _e457;
    if !(_e457) {
        let _e460 = settings[0u];
        phi_4096_ = (_e460 <= 0f);
    }
    let _e463 = phi_4096_;
    if _e463 {
        return vec4<f32>(0f, 0f, 0f, 0f);
    }
    let _e464 = (*v_6);
    let _e466 = (*n_11);
    r_1 = reflect(-(_e464), _e466);
    let _e469 = settings[1u];
    reach_2 = _e469;
    let _e471 = settings[3u];
    thickness = _e471;
    let _e473 = settings[2u];
    steps = i32(_e473);
    let _e476 = unnamed_1.camera;
    let _e478 = world_1;
    eyeDistance = distance(_e476.xyz, _e478);
    let _e480 = world_1;
    let _e481 = (*n_11);
    let _e482 = eyeDistance;
    start_1 = (_e480 + (_e481 * max(0.01f, (0.002f * _e482))));
    last_1 = 0f;
    found = -1f;
    k_1 = 1i;
    loop {
        let _e487 = k_1;
        if (_e487 <= 64i) {
            let _e489 = k_1;
            let _e490 = steps;
            if (_e489 > _e490) {
                break;
            }
            let _e492 = k_1;
            let _e494 = steps;
            f_3 = (f32(_e492) / f32(_e494));
            let _e497 = reach_2;
            let _e498 = f_3;
            let _e500 = f_3;
            t_3 = ((_e497 * _e498) * _e500);
            let _e502 = start_1;
            let _e503 = r_1;
            let _e504 = t_3;
            q_15 = (_e502 + (_e503 * _e504));
            let _e509 = unnamed.reflectionMatrices[0i];
            let _e510 = q_15;
            clip_1 = (_e509 * vec4<f32>(_e510.x, _e510.y, _e510.z, 1f));
            let _e517 = clip_1[3u];
            if (_e517 <= 0f) {
                break;
            }
            let _e519 = clip_1;
            let _e522 = clip_1[3u];
            ndc_4 = (_e519.xyz / vec3(_e522));
            let _e525 = ndc_4;
            let _e529 = any((abs(_e525.xy) > vec2<f32>(1f, 1f)));
            phi_4200_ = _e529;
            if !(_e529) {
                let _e532 = ndc_4[2u];
                phi_4200_ = (_e532 > 1f);
            }
            let _e535 = phi_4200_;
            if _e535 {
                break;
            }
            let _e536 = ndc_4;
            param_88 = _e536;
            let _e537 = historyUV_u0028_vf3_u003b((&param_88));
            let _e538 = textureSampleLevel(sceneDepthTexture, sceneDepthSampler, _e537, 0f);
            d_5 = _e538.x;
            let _e540 = d_5;
            let _e541 = (_e540 < 0.9999998f);
            phi_4221_ = _e541;
            if _e541 {
                let _e542 = d_5;
                let _e544 = ndc_4[2u];
                phi_4221_ = (_e542 < _e544);
            }
            let _e547 = phi_4221_;
            if _e547 {
                let _e550 = unnamed.reflectionMatrices[1i];
                let _e551 = ndc_4;
                let _e552 = _e551.xy;
                let _e553 = d_5;
                h_1 = (_e550 * vec4<f32>(_e552.x, _e552.y, _e553, 1f));
                let _e559 = unnamed_1.camera;
                let _e561 = q_15;
                let _e564 = unnamed_1.camera;
                let _e566 = h_1;
                let _e569 = h_1[3u];
                gap_2 = (distance(_e559.xyz, _e561) - distance(_e564.xyz, (_e566.xyz / vec3(_e569))));
                let _e574 = gap_2;
                let _e575 = thickness;
                let _e576 = t_3;
                let _e577 = last_1;
                if (_e574 < (_e575 + (_e576 - _e577))) {
                    let _e581 = t_3;
                    found = _e581;
                    break;
                }
            }
            let _e582 = t_3;
            last_1 = _e582;
            continue;
        } else {
            break;
        }
        continuing {
            let _e583 = k_1;
            k_1 = (_e583 + 1i);
        }
    }
    let _e585 = found;
    if (_e585 < 0f) {
        return vec4<f32>(0f, 0f, 0f, 0f);
    }
    let _e587 = last_1;
    lo_3 = _e587;
    let _e588 = found;
    hi_3 = _e588;
    k_2 = 0i;
    loop {
        let _e589 = k_2;
        if (_e589 < 6i) {
            let _e591 = lo_3;
            let _e592 = hi_3;
            mid = (0.5f * (_e591 + _e592));
            let _e597 = unnamed.reflectionMatrices[0i];
            let _e598 = start_1;
            let _e599 = r_1;
            let _e600 = mid;
            let _e602 = (_e598 + (_e599 * _e600));
            clip_2 = (_e597 * vec4<f32>(_e602.x, _e602.y, _e602.z, 1f));
            let _e608 = clip_2;
            let _e611 = clip_2[3u];
            ndc_5 = (_e608.xyz / vec3(_e611));
            let _e614 = ndc_5;
            param_89 = _e614;
            let _e615 = historyUV_u0028_vf3_u003b((&param_89));
            let _e616 = textureSampleLevel(sceneDepthTexture, sceneDepthSampler, _e615, 0f);
            d_6 = _e616.x;
            let _e618 = d_6;
            let _e620 = ndc_5[2u];
            if (_e618 < _e620) {
                let _e622 = mid;
                hi_3 = _e622;
            } else {
                let _e623 = mid;
                lo_3 = _e623;
            }
            continue;
        } else {
            break;
        }
        continuing {
            let _e624 = k_2;
            k_2 = (_e624 + 1i);
        }
    }
    let _e628 = unnamed.reflectionMatrices[0i];
    let _e629 = start_1;
    let _e630 = r_1;
    let _e631 = hi_3;
    let _e633 = (_e629 + (_e630 * _e631));
    clip_3 = (_e628 * vec4<f32>(_e633.x, _e633.y, _e633.z, 1f));
    let _e639 = clip_3;
    let _e642 = clip_3[3u];
    ndc_6 = (_e639.xyz / vec3(_e642));
    let _e645 = ndc_6;
    param_90 = _e645;
    let _e646 = historyUV_u0028_vf3_u003b((&param_90));
    uv_5 = _e646;
    let _e647 = uv_5;
    let _e648 = textureSampleLevel(sceneDepthTexture, sceneDepthSampler, _e647, 0f);
    d_7 = _e648.x;
    let _e650 = d_7;
    if (_e650 >= 0.9999998f) {
        return vec4<f32>(0f, 0f, 0f, 0f);
    }
    let _e654 = unnamed.reflectionMatrices[1i];
    let _e655 = ndc_6;
    let _e656 = _e655.xy;
    let _e657 = d_7;
    h_2 = (_e654 * vec4<f32>(_e656.x, _e656.y, _e657, 1f));
    let _e662 = h_2;
    let _e665 = h_2[3u];
    hit_2 = (_e662.xyz / vec3(_e665));
    let _e670 = unnamed.reflectionMatrices[2i];
    let _e671 = hit_2;
    before = (_e670 * vec4<f32>(_e671.x, _e671.y, _e671.z, 1f));
    let _e678 = before[3u];
    if (_e678 <= 0f) {
        return vec4<f32>(0f, 0f, 0f, 0f);
    }
    let _e680 = before;
    let _e683 = before[3u];
    previous_1 = (_e680.xyz / vec3(_e683));
    let _e686 = previous_1;
    if any((abs(_e686.xy) > vec2<f32>(1f, 1f))) {
        return vec4<f32>(0f, 0f, 0f, 0f);
    }
    let _e691 = previous_1;
    param_91 = _e691;
    let _e692 = historyUV_u0028_vf3_u003b((&param_91));
    back = _e692;
    let _e693 = back;
    let _e694 = textureSampleLevel(previousDepthTexture, previousDepthSampler, _e693, 0f);
    pd = _e694.x;
    let _e696 = pd;
    if (_e696 >= 0.9999998f) {
        return vec4<f32>(0f, 0f, 0f, 0f);
    }
    let _e700 = unnamed.reflectionMatrices[3i];
    let _e701 = previous_1;
    let _e702 = _e701.xy;
    let _e703 = pd;
    ph = (_e700 * vec4<f32>(_e702.x, _e702.y, _e703, 1f));
    let _e708 = thickness;
    let _e711 = unnamed_1.camera;
    let _e713 = hit_2;
    tolerance = max((0.5f * _e708), (0.02f * distance(_e711.xyz, _e713)));
    let _e717 = ph;
    let _e720 = ph[3u];
    let _e723 = hit_2;
    let _e725 = tolerance;
    if (distance((_e717.xyz / vec3(_e720)), _e723) > _e725) {
        return vec4<f32>(0f, 0f, 0f, 0f);
    }
    let _e727 = textureDimensions(reflectionHistoryTexture, 0i);
    size_4 = vec2<f32>(vec2<i32>(_e727));
    let _e730 = size_4;
    limit_1 = (vec2(1f) - (vec2(0.5f) / _e730));
    let _e735 = back;
    let _e736 = size_4;
    let _e739 = limit_1;
    let _e741 = textureSampleLevel(reflectionHistoryTexture, reflectionHistorySampler, clamp(_e735, (vec2(0.5f) / _e736), _e739), 0f);
    c_8 = _e741.xyz;
    let _e743 = (*roughness_2);
    let _e744 = (*roughness_2);
    let _e746 = hi_3;
    let _e749 = unnamed_1.camera;
    let _e751 = hit_2;
    spread = min((((_e743 * _e744) * _e746) / max(distance(_e749.xyz, _e751), 0.1f)), 0.05f);
    let _e756 = spread;
    let _e758 = size_4[1u];
    if ((_e756 * _e758) >= 1f) {
        let _e761 = spread;
        let _e763 = size_4[1u];
        let _e766 = size_4[0u];
        let _e768 = spread;
        o = vec2<f32>(((_e761 * _e763) / _e766), _e768);
        let _e770 = back;
        let _e771 = o;
        let _e773 = size_4;
        let _e776 = limit_1;
        let _e778 = textureSampleLevel(reflectionHistoryTexture, reflectionHistorySampler, clamp((_e770 + _e771), (vec2(0.5f) / _e773), _e776), 0f);
        let _e780 = c_8;
        c_8 = (_e780 + _e778.xyz);
        let _e782 = back;
        let _e783 = o;
        let _e785 = size_4;
        let _e788 = limit_1;
        let _e790 = textureSampleLevel(reflectionHistoryTexture, reflectionHistorySampler, clamp((_e782 - _e783), (vec2(0.5f) / _e785), _e788), 0f);
        let _e792 = c_8;
        c_8 = (_e792 + _e790.xyz);
        let _e794 = back;
        let _e796 = o[0u];
        let _e798 = o[1u];
        let _e802 = size_4;
        let _e805 = limit_1;
        let _e807 = textureSampleLevel(reflectionHistoryTexture, reflectionHistorySampler, clamp((_e794 + vec2<f32>(_e796, -(_e798))), (vec2(0.5f) / _e802), _e805), 0f);
        let _e809 = c_8;
        c_8 = (_e809 + _e807.xyz);
        let _e811 = back;
        let _e813 = o[0u];
        let _e816 = o[1u];
        let _e819 = size_4;
        let _e822 = limit_1;
        let _e824 = textureSampleLevel(reflectionHistoryTexture, reflectionHistorySampler, clamp((_e811 + vec2<f32>(-(_e813), _e816)), (vec2(0.5f) / _e819), _e822), 0f);
        let _e826 = c_8;
        c_8 = (_e826 + _e824.xyz);
        let _e828 = c_8;
        c_8 = (_e828 * 0.2f);
    }
    let _e831 = surfaceMode[1u];
    if (_e831 < 0.5f) {
        let _e833 = c_8;
        param_92 = _e833;
        let _e834 = srgbToLinear_u0028_vf3_u003b((&param_92));
        c_8 = _e834;
    }
    let _e837 = unnamed_1.sun[3u];
    let _e839 = c_8;
    c_8 = (_e839 / vec3(max(_e837, 0.000001f)));
    let _e842 = uv_5;
    let _e843 = uv_5;
    let _e847 = back;
    let _e848 = back;
    edge_2 = min(min(_e842, (vec2(1f) - _e843)), min(_e847, (vec2(1f) - _e848)));
    let _e854 = edge_2[0u];
    let _e856 = edge_2[1u];
    confidence = smoothstep(0f, 0.06f, min(_e854, _e856));
    let _e859 = hi_3;
    let _e860 = reach_2;
    let _e864 = confidence;
    confidence = (_e864 * (1f - smoothstep(0.75f, 1f, (_e859 / _e860))));
    let _e867 = history[0u];
    let _e870 = history[0u];
    let _e871 = (*roughness_2);
    let _e874 = confidence;
    confidence = (_e874 * (1f - smoothstep((0.7f * _e867), _e870, _e871)));
    let _e876 = r_1;
    let _e877 = (*v_6);
    let _e881 = confidence;
    confidence = (_e881 * (1f - smoothstep(0.55f, 0.9f, dot(_e876, _e877))));
    let _e883 = c_8;
    let _e884 = max(_e883, vec3<f32>(0f, 0f, 0f));
    let _e885 = confidence;
    let _e887 = settings[0u];
    return vec4<f32>(_e884.x, _e884.y, _e884.z, (_e885 * _e887));
}

fn indirectLight_u0028_vf3_u003b_f1_u003b_f1_u003b_f1_u003b_vf3_u003b_vf3_u003b_vf3_u003b(base_2: ptr<function, vec3<f32>>, metallic_1: ptr<function, f32>, roughness_3: ptr<function, f32>, ao_1: ptr<function, f32>, n_12: ptr<function, vec3<f32>>, v_7: ptr<function, vec3<f32>>, reflection_1: ptr<function, vec3<f32>>) -> vec3<f32> {
    var intensity: f32;
    var traced: vec4<f32>;
    var param_93: vec3<f32>;
    var param_94: vec3<f32>;
    var param_95: f32;
    var baked: vec4<f32>;
    var param_96: vec3<f32>;
    var param_97: vec3<f32>;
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
    var param_98: i32;
    var param_99: vec3<f32>;
    var scale: f32;
    var param_100: i32;
    var param_101: vec3<f32>;
    var param_102: vec3<f32>;
    var param_103: vec3<f32>;
    var param_104: f32;
    var param_105: vec2<f32>;
    var param_106: f32;
    var param_107: f32;
    var param_108: vec2<f32>;
    var param_109: vec3<f32>;
    var param_110: f32;
    var param_111: vec2<f32>;
    var param_112: f32;
    var param_113: vec2<f32>;
    var param_114: vec3<f32>;
    var param_115: f32;
    var param_116: vec2<f32>;
    var param_117: f32;
    var param_118: f32;
    var param_119: vec2<f32>;
    var param_120: vec3<f32>;
    var param_121: f32;
    var param_122: vec2<f32>;
    var param_123: f32;
    var param_124: vec2<f32>;
    var dark: f32;
    var lut: vec2<f32>;
    var param_125: vec2<f32>;
    var param_126: f32;
    var ab_1: vec2<f32>;
    var f0_: vec3<f32>;
    var f_4: vec3<f32>;

    let _e448 = unnamed.localLights[0i][1u];
    intensity = _e448;
    (*reflection_1) = vec3<f32>(0f, 0f, 0f);
    let _e449 = (*n_12);
    param_93 = _e449;
    let _e450 = (*v_7);
    param_94 = _e450;
    let _e451 = (*roughness_3);
    param_95 = _e451;
    let _e452 = screenReflection_u0028_vf3_u003b_vf3_u003b_f1_u003b((&param_93), (&param_94), (&param_95));
    traced = _e452;
    let _e453 = screenOcclusion_u0028_();
    let _e454 = (*ao_1);
    (*ao_1) = (_e454 * _e453);
    let _e456 = (*n_12);
    param_96 = _e456;
    let _e457 = (*v_7);
    param_97 = _e457;
    let _e458 = bakedIrradiance_u0028_vf3_u003b_vf3_u003b((&param_96), (&param_97));
    baked = _e458;
    let _e459 = intensity;
    if (_e459 < 0f) {
        let _e461 = baked;
        let _e464 = baked[3u];
        let _e467 = (*base_2);
        let _e469 = (*metallic_1);
        ambient = ((mix(vec3<f32>(0.12f, 0.12f, 0.12f), _e461.xyz, vec3(_e464)) * _e467) * (1f - _e469));
        let _e473 = traced[3u];
        if (_e473 > 0f) {
            let _e475 = (*n_12);
            let _e476 = (*v_7);
            nv = clamp(dot(_e475, _e476), 0f, 1f);
            c0_ = vec4<f32>(-1f, -0.0275f, -0.572f, 0.022f);
            c1_ = vec4<f32>(1f, 0.0425f, 1.04f, -0.04f);
            let _e479 = (*roughness_3);
            let _e480 = c0_;
            let _e482 = c1_;
            q_16 = ((_e480 * _e479) + _e482);
            let _e485 = q_16[0u];
            let _e487 = q_16[0u];
            let _e489 = nv;
            let _e494 = q_16[0u];
            let _e497 = q_16[1u];
            a004_ = ((min((_e485 * _e487), exp2((-9.28f * _e489))) * _e494) + _e497);
            let _e499 = a004_;
            let _e501 = q_16;
            ab = ((vec2<f32>(-1.04f, 1.04f) * _e499) + _e501.zw);
            let _e504 = traced;
            let _e507 = traced[3u];
            let _e509 = (*base_2);
            let _e510 = (*metallic_1);
            let _e514 = ab[0u];
            let _e517 = ab[1u];
            let _e521 = (*ao_1);
            (*reflection_1) = (((_e504.xyz * _e507) * ((mix(vec3<f32>(0.04f, 0.04f, 0.04f), _e509, vec3(_e510)) * _e514) + vec3(_e517))) * _e521);
        }
        let _e523 = ambient;
        let _e524 = (*ao_1);
        let _e526 = (*reflection_1);
        return ((_e523 * _e524) + _e526);
    }
    let _e531 = unnamed.reflectionData[2i][1u];
    layers = max(_e531, 1f);
    let _e533 = layers;
    grid_2 = vec2<f32>(6f, (8f * _e533));
    let _e536 = textureDimensions(environmentMapTexture, 0i);
    pitch_3 = (f32(vec2<i32>(_e536).x) / 6f);
    let _e544 = unnamed.bakedLight[3i][3u];
    if (_e544 > 0f) {
        let _e549 = unnamed.bakedLight[3i][3u];
        pitch_3 = _e549;
        let _e550 = textureDimensions(environmentMapTexture, 0i);
        let _e553 = pitch_3;
        grid_2 = (vec2<f32>(vec2<i32>(_e550)) / vec2(_e553));
    }
    let _e556 = (*v_7);
    let _e558 = (*n_12);
    r_2 = reflect(-(_e556), _e558);
    prefiltered = vec3<f32>(0f, 0f, 0f);
    irradianceOverPi = vec3<f32>(0f, 0f, 0f);
    rest = 1f;
    let _e563 = unnamed.reflectionData[2i][0u];
    probes = i32(_e563);
    if NO_PROBES {
        probes = 0i;
    }
    i_6 = 0i;
    loop {
        let _e565 = i_6;
        if (_e565 < 4i) {
            let _e567 = i_6;
            let _e568 = probes;
            let _e570 = rest;
            if ((_e567 >= _e568) || (_e570 <= 0f)) {
                break;
            }
            let _e573 = i_6;
            param_98 = _e573;
            let _e574 = world_1;
            param_99 = _e574;
            let _e575 = probeWeight_u0028_i1_u003b_vf3_u003b((&param_98), (&param_99));
            let _e576 = rest;
            w = min(_e575, _e576);
            let _e578 = w;
            if (_e578 <= 0f) {
                continue;
            }
            let _e580 = w;
            let _e581 = i_6;
            let _e587 = unnamed.reflectionData[(5i + (2i * _e581))][3u];
            scale = (_e580 * _e587);
            let _e589 = scale;
            let _e590 = i_6;
            param_100 = _e590;
            let _e591 = world_1;
            param_101 = _e591;
            let _e592 = r_2;
            param_102 = _e592;
            let _e593 = probeDirection_u0028_i1_u003b_vf3_u003b_vf3_u003b((&param_100), (&param_101), (&param_102));
            param_103 = _e593;
            let _e594 = pitch_3;
            param_104 = _e594;
            let _e595 = cubeFace_u0028_vf3_u003b_f1_u003b((&param_103), (&param_104));
            let _e596 = i_6;
            param_105 = _e595;
            param_106 = f32((_e596 + 1i));
            let _e599 = (*roughness_3);
            param_107 = _e599;
            let _e600 = grid_2;
            param_108 = _e600;
            let _e601 = layerSpecular_u0028_vf2_u003b_f1_u003b_f1_u003b_vf2_u003b((&param_105), (&param_106), (&param_107), (&param_108));
            let _e603 = prefiltered;
            prefiltered = (_e603 + (_e601 * _e589));
            let _e605 = scale;
            let _e606 = (*n_12);
            param_109 = _e606;
            let _e607 = pitch_3;
            param_110 = _e607;
            let _e608 = cubeFace_u0028_vf3_u003b_f1_u003b((&param_109), (&param_110));
            let _e609 = i_6;
            param_111 = _e608;
            param_112 = f32((_e609 + 1i));
            let _e612 = grid_2;
            param_113 = _e612;
            let _e613 = layerDiffuse_u0028_vf2_u003b_f1_u003b_vf2_u003b((&param_111), (&param_112), (&param_113));
            let _e615 = irradianceOverPi;
            irradianceOverPi = (_e615 + (_e613 * _e605));
            let _e617 = w;
            let _e618 = rest;
            rest = (_e618 - _e617);
            continue;
        } else {
            break;
        }
        continuing {
            let _e620 = i_6;
            i_6 = (_e620 + 1i);
        }
    }
    let _e622 = rest;
    if (_e622 > 0f) {
        let _e624 = rest;
        let _e625 = intensity;
        let _e627 = r_2;
        param_114 = _e627;
        let _e628 = pitch_3;
        param_115 = _e628;
        let _e629 = environmentFace_u0028_vf3_u003b_f1_u003b((&param_114), (&param_115));
        param_116 = _e629;
        param_117 = 0f;
        let _e630 = (*roughness_3);
        param_118 = _e630;
        let _e631 = grid_2;
        param_119 = _e631;
        let _e632 = layerSpecular_u0028_vf2_u003b_f1_u003b_f1_u003b_vf2_u003b((&param_116), (&param_117), (&param_118), (&param_119));
        let _e634 = prefiltered;
        prefiltered = (_e634 + (_e632 * (_e624 * _e625)));
        let _e636 = rest;
        let _e637 = intensity;
        let _e639 = (*n_12);
        param_120 = _e639;
        let _e640 = pitch_3;
        param_121 = _e640;
        let _e641 = environmentFace_u0028_vf3_u003b_f1_u003b((&param_120), (&param_121));
        param_122 = _e641;
        param_123 = 0f;
        let _e642 = grid_2;
        param_124 = _e642;
        let _e643 = layerDiffuse_u0028_vf2_u003b_f1_u003b_vf2_u003b((&param_122), (&param_123), (&param_124));
        let _e645 = irradianceOverPi;
        irradianceOverPi = (_e645 + (_e643 * (_e636 * _e637)));
    }
    let _e648 = baked[3u];
    if (_e648 > 0f) {
        let _e650 = baked;
        let _e653 = irradianceOverPi;
        dark = min(1f, (dot(_e650.xyz, vec3<f32>(0.2126f, 0.7152f, 0.0722f)) / max(dot(_e653, vec3<f32>(0.2126f, 0.7152f, 0.0722f)), 0.0001f)));
        let _e658 = dark;
        let _e660 = baked[3u];
        let _e662 = prefiltered;
        prefiltered = (_e662 * mix(1f, _e658, _e660));
        let _e664 = irradianceOverPi;
        let _e665 = baked;
        let _e668 = baked[3u];
        irradianceOverPi = mix(_e664, _e665.xyz, vec3(_e668));
    }
    let _e671 = prefiltered;
    let _e672 = traced;
    let _e675 = traced[3u];
    prefiltered = mix(_e671, _e672.xyz, vec3(_e675));
    let _e678 = (*n_12);
    let _e679 = (*v_7);
    let _e682 = (*roughness_3);
    param_125 = vec2<f32>(clamp(dot(_e678, _e679), 0f, 1f), _e682);
    let _e684 = pitch_3;
    param_126 = _e684;
    let _e685 = innerTile_u0028_vf2_u003b_f1_u003b((&param_125), (&param_126));
    lut = _e685;
    let _e686 = lut;
    let _e688 = grid_2;
    let _e690 = textureSampleLevel(environmentMapTexture, environmentMapSampler, ((_e686 + vec2<f32>(0f, 7f)) / _e688), 0f);
    ab_1 = _e690.xy;
    let _e692 = (*base_2);
    let _e693 = (*metallic_1);
    f0_ = mix(vec3<f32>(0.04f, 0.04f, 0.04f), _e692, vec3(_e693));
    let _e696 = f0_;
    let _e698 = ab_1[0u];
    let _e701 = ab_1[1u];
    f_4 = ((_e696 * _e698) + vec3(_e701));
    let _e704 = (*ao_1);
    let _e705 = prefiltered;
    let _e707 = f_4;
    (*reflection_1) = ((_e705 * _e704) * _e707);
    let _e709 = (*reflection_1);
    let _e710 = (*ao_1);
    let _e711 = irradianceOverPi;
    let _e713 = (*base_2);
    let _e715 = (*metallic_1);
    let _e718 = f_4;
    return (_e709 + ((((_e711 * _e710) * _e713) * (1f - _e715)) * (vec3(1f) - _e718)));
}

fn lightTexel_u0028_i1_u003b(index_1: ptr<function, i32>) -> vec4<f32> {
    let _e379 = (*index_1);
    let _e381 = (*index_1);
    let _e385 = textureLoad(localLightDataTexture, vec2<i32>((_e379 & 255i), (_e381 >> u32(8i))), 0i);
    return _e385;
}

fn localShadowMatrix_u0028_i1_u003b(tile_1: ptr<function, i32>) -> mat4x4<f32> {
    var at_4: i32;
    var param_127: i32;
    var param_128: i32;
    var param_129: i32;
    var param_130: i32;

    let _e387 = unnamed.localLights[0i][0u];
    let _e390 = (*tile_1);
    at_4 = ((4i * i32(_e387)) + (4i * _e390));
    let _e393 = at_4;
    param_127 = _e393;
    let _e394 = lightTexel_u0028_i1_u003b((&param_127));
    let _e395 = at_4;
    param_128 = (_e395 + 1i);
    let _e397 = lightTexel_u0028_i1_u003b((&param_128));
    let _e398 = at_4;
    param_129 = (_e398 + 2i);
    let _e400 = lightTexel_u0028_i1_u003b((&param_129));
    let _e401 = at_4;
    param_130 = (_e401 + 3i);
    let _e403 = lightTexel_u0028_i1_u003b((&param_130));
    return mat4x4<f32>(vec4<f32>(_e394.x, _e394.y, _e394.z, _e394.w), vec4<f32>(_e397.x, _e397.y, _e397.z, _e397.w), vec4<f32>(_e400.x, _e400.y, _e400.z, _e400.w), vec4<f32>(_e403.x, _e403.y, _e403.z, _e403.w));
}

fn localVisibility_u0028_f1_u003b_b1_u003b_vf3_u003b_vf3_u003b_f1_u003b_f1_u003b(setting: ptr<function, f32>, spot: ptr<function, bool>, position: ptr<function, vec3<f32>>, l_3: ptr<function, vec3<f32>>, distanceToLight: ptr<function, f32>, outerCos: ptr<function, f32>) -> f32 {
    var size_5: vec2<f32>;
    var tile_2: vec2<f32>;
    var slot: i32;
    var rows: i32;
    var footprint: f32;
    var normal: vec3<f32>;
    var param_131: vec3<f32>;
    var param_132: vec3<f32>;
    var nl: f32;
    var receiver: vec3<f32>;
    var face_3: i32;
    var local_15: i32;
    var param_133: vec3<f32>;
    var cell_1: vec2<i32>;
    var clip_4: vec4<f32>;
    var param_134: i32;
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
    var phi_3179_: bool;
    var phi_3190_: bool;

    let _e413 = textureDimensions(localShadowMapTexture, 0i);
    size_5 = vec2<f32>(vec2<i32>(_e413));
    let _e417 = size_5[0u];
    tile_2 = vec2((_e417 / 6f));
    let _e420 = (*setting);
    slot = (i32(_e420) - 1i);
    let _e424 = size_5[1u];
    let _e426 = tile_2[1u];
    rows = i32(((_e424 / _e426) + 0.5f));
    let _e430 = (*distanceToLight);
    let _e433 = tile_2[0u];
    footprint = ((2f * _e430) / _e433);
    let _e435 = (*spot);
    if _e435 {
        let _e436 = (*outerCos);
        let _e437 = (*outerCos);
        let _e442 = (*outerCos);
        let _e446 = footprint;
        footprint = (_e446 * min(1f, (sqrt(max(0f, (1f - (_e436 * _e437)))) / max(0.001f, _e442))));
    }
    let _e448 = surfaceNormal_1;
    param_131 = _e448;
    param_132 = vec3<f32>(0f, 1f, 0f);
    let _e449 = unitOr_u0028_vf3_u003b_vf3_u003b((&param_131), (&param_132));
    normal = _e449;
    let _e450 = normal;
    let _e451 = (*l_3);
    nl = dot(_e450, _e451);
    let _e453 = nl;
    if (_e453 < 0f) {
        let _e455 = normal;
        normal = -(_e455);
    }
    let _e457 = world_1;
    let _e458 = footprint;
    let _e459 = normal;
    let _e460 = nl;
    let _e461 = nl;
    let _e467 = (*l_3);
    receiver = (_e457 + (((_e459 * sqrt(max(0f, (1f - (_e460 * _e461))))) + (_e467 * 0.125f)) * _e458));
    let _e472 = (*spot);
    if _e472 {
        local_15 = 0i;
    } else {
        let _e473 = receiver;
        let _e474 = (*position);
        param_133 = (_e473 - _e474);
        let _e476 = pointFace_u0028_vf3_u003b((&param_133));
        local_15 = _e476;
    }
    let _e477 = local_15;
    face_3 = _e477;
    let _e478 = slot;
    let _e479 = rows;
    let _e481 = face_3;
    let _e483 = slot;
    let _e484 = rows;
    cell_1 = vec2<i32>(((_e478 / _e479) + _e481), (_e483 - (i32(floor((f32(_e483) / f32(_e484)))) * _e484)));
    let _e494 = cell_1[1u];
    let _e497 = cell_1[0u];
    param_134 = ((6i * _e494) + _e497);
    let _e499 = localShadowMatrix_u0028_i1_u003b((&param_134));
    let _e500 = receiver;
    clip_4 = (_e499 * vec4<f32>(_e500.x, _e500.y, _e500.z, 1f));
    let _e507 = clip_4[3u];
    if (_e507 <= 0f) {
        return 1f;
    }
    let _e509 = clip_4;
    let _e512 = clip_4[3u];
    p_13 = (_e509.xyz / vec3(_e512));
    let _e516 = p_13[2u];
    let _e517 = (_e516 < 0f);
    phi_3179_ = _e517;
    if !(_e517) {
        let _e520 = p_13[2u];
        phi_3179_ = (_e520 > 1f);
    }
    let _e523 = phi_3179_;
    phi_3190_ = _e523;
    if !(_e523) {
        let _e525 = p_13;
        phi_3190_ = any((abs(_e525.xy) > vec2<f32>(1.00001f, 1.00001f)));
    }
    let _e531 = phi_3190_;
    if _e531 {
        return 1f;
    }
    let _e532 = p_13;
    uv_6 = ((_e532.xy * 0.5f) + vec2(0.5f));
    let _e538 = uv_6[1u];
    uv_6[1u] = (1f - _e538);
    let _e541 = uv_6;
    let _e542 = tile_2;
    texel_2 = ((_e541 * _e542) - vec2(0.5f));
    let _e546 = texel_2;
    first_1 = (floor(_e546) + vec2(0.5f));
    let _e550 = tile_2;
    let _e551 = cell_1;
    origin_1 = (_e550 * vec2<f32>(_e551));
    let _e554 = origin_1;
    let _e555 = first_1;
    let _e556 = tile_2;
    let _e561 = size_5;
    lo_4 = ((_e554 + clamp(_e555, vec2<f32>(0.5f, 0.5f), (_e556 - vec2(0.5f)))) / _e561);
    let _e563 = origin_1;
    let _e564 = first_1;
    let _e567 = tile_2;
    let _e572 = size_5;
    hi_4 = ((_e563 + clamp((_e564 + vec2(1f)), vec2<f32>(0.5f, 0.5f), (_e567 - vec2(0.5f)))) / _e572);
    let _e574 = texel_2;
    f_5 = fract(_e574);
    let _e577 = p_13[2u];
    z_2 = (_e577 - 0.0000005f);
    let _e579 = z_2;
    let _e580 = lo_4;
    let _e581 = textureSampleLevel(localShadowMapTexture, localShadowMapSampler, _e580, 0f);
    a_4 = step(_e579, _e581.x);
    let _e584 = z_2;
    let _e586 = hi_4[0u];
    let _e588 = lo_4[1u];
    let _e590 = textureSampleLevel(localShadowMapTexture, localShadowMapSampler, vec2<f32>(_e586, _e588), 0f);
    b_2 = step(_e584, _e590.x);
    let _e593 = z_2;
    let _e595 = lo_4[0u];
    let _e597 = hi_4[1u];
    let _e599 = textureSampleLevel(localShadowMapTexture, localShadowMapSampler, vec2<f32>(_e595, _e597), 0f);
    c_9 = step(_e593, _e599.x);
    let _e602 = z_2;
    let _e603 = hi_4;
    let _e604 = textureSampleLevel(localShadowMapTexture, localShadowMapSampler, _e603, 0f);
    d_8 = step(_e602, _e604.x);
    let _e607 = a_4;
    let _e608 = b_2;
    let _e610 = f_5[0u];
    let _e612 = c_9;
    let _e613 = d_8;
    let _e615 = f_5[0u];
    let _e618 = f_5[1u];
    let _e620 = (*setting);
    return mix(mix(mix(_e607, _e608, _e610), mix(_e612, _e613, _e615), _e618), 1f, fract(_e620));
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

    let _e402 = (*v_8);
    let _e403 = (*l_4);
    param_135 = (_e402 + _e403);
    let _e405 = (*n_13);
    param_136 = _e405;
    let _e406 = unitOr_u0028_vf3_u003b_vf3_u003b((&param_135), (&param_136));
    h_3 = _e406;
    let _e407 = (*n_13);
    let _e408 = (*l_4);
    nl_1 = clamp(dot(_e407, _e408), 0f, 1f);
    let _e411 = (*n_13);
    let _e412 = (*v_8);
    nv_1 = clamp(dot(_e411, _e412), 0f, 1f);
    let _e415 = (*n_13);
    let _e416 = h_3;
    nh = clamp(dot(_e415, _e416), 0f, 1f);
    let _e419 = (*v_8);
    let _e420 = h_3;
    vh = clamp(dot(_e419, _e420), 0f, 1f);
    let _e423 = (*roughness_4);
    let _e424 = (*roughness_4);
    alpha = (_e423 * _e424);
    let _e426 = alpha;
    let _e427 = alpha;
    a2_ = (_e426 * _e427);
    let _e429 = nh;
    let _e430 = nh;
    let _e433 = a2_;
    let _e434 = nh;
    let _e436 = nh;
    f_6 = ((1f - (_e429 * _e430)) + ((_e433 * _e434) * _e436));
    let _e439 = a2_;
    let _e440 = f_6;
    let _e442 = f_6;
    distribution = (_e439 / ((3.1415927f * _e440) * _e442));
    let _e445 = nl_1;
    let _e446 = nv_1;
    let _e447 = nv_1;
    let _e449 = a2_;
    let _e452 = a2_;
    let _e456 = nv_1;
    let _e457 = nl_1;
    let _e458 = nl_1;
    let _e460 = a2_;
    let _e463 = a2_;
    smith = ((_e445 * sqrt((((_e446 * _e447) * (1f - _e449)) + _e452))) + (_e456 * sqrt((((_e457 * _e458) * (1f - _e460)) + _e463))));
    let _e468 = smith;
    if (_e468 > 0f) {
        let _e470 = (*highlight);
        let _e471 = distribution;
        let _e473 = smith;
        local_16 = ((_e470 * _e471) * (0.5f / _e473));
    } else {
        local_16 = 0f;
    }
    let _e476 = local_16;
    specular = _e476;
    let _e477 = vh;
    schlick = pow((1f - _e477), 5f);
    let _e480 = (*base_3);
    let _e483 = specular;
    let _e485 = schlick;
    dielectric = mix((_e480 / vec3(3.1415927f)), vec3(_e483), vec3((0.04f + (0.96f * _e485))));
    let _e490 = (*base_3);
    let _e491 = schlick;
    let _e494 = specular;
    metal = (mix(_e490, vec3<f32>(1f, 1f, 1f), vec3(_e491)) * _e494);
    let _e496 = nl_1;
    let _e498 = dielectric;
    let _e499 = metal;
    let _e500 = (*metallic_2);
    return (mix(_e498, _e499, vec3(_e500)) * (3.1415927f * _e496));
}

fn ripples_u0028_vf2_u003b_f1_u003b(xz_1: ptr<function, vec2<f32>>, time_2: ptr<function, f32>) -> vec2<f32> {
    var slope_1: vec2<f32>;
    var layer_6: i32;
    var p_14: vec2<f32>;
    var cell_2: vec2<f32>;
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
        let _e394 = layer_6;
        if (_e394 < 2i) {
            let _e396 = (*xz_1);
            let _e398 = layer_6;
            let _e401 = layer_6;
            p_14 = ((_e396 * 3.1f) + vec2<f32>((f32(_e398) * 17.3f), (f32(_e401) * 7.9f)));
            let _e406 = p_14;
            cell_2 = floor(_e406);
            let _e408 = cell_2;
            let _e409 = layer_6;
            param_137 = (_e408 + vec2((f32(_e409) * 31f)));
            let _e414 = hash21_u0028_vf2_u003b((&param_137));
            seed = _e414;
            let _e415 = cell_2;
            let _e418 = seed;
            let _e419 = cell_2;
            param_138 = (_e419 + vec2(5.7f));
            let _e422 = hash21_u0028_vf2_u003b((&param_138));
            center_2 = ((_e415 + vec2(0.25f)) + (vec2<f32>(_e418, _e422) * 0.5f));
            let _e426 = (*time_2);
            let _e428 = seed;
            age = fract(((_e426 * 1.1f) + (_e428 * 7.3f)));
            let _e432 = p_14;
            let _e433 = center_2;
            d_9 = (_e432 - _e433);
            let _e435 = d_9;
            r_3 = length(_e435);
            let _e437 = r_3;
            let _e438 = age;
            ring = (_e437 - (_e438 * 0.45f));
            let _e441 = ring;
            let _e444 = ring;
            let _e446 = ring;
            let _e451 = age;
            wave = ((sin((_e441 * 42f)) * exp(((-(_e444) * _e446) * 160f))) * (1f - _e451));
            let _e454 = r_3;
            if (_e454 > 0.0001f) {
                let _e456 = d_9;
                let _e457 = r_3;
                let _e460 = wave;
                local_17 = ((_e456 / vec2(_e457)) * _e460);
            } else {
                local_17 = vec2<f32>(0f, 0f);
            }
            let _e462 = local_17;
            let _e463 = slope_1;
            slope_1 = (_e463 + _e462);
            continue;
        } else {
            break;
        }
        continuing {
            let _e465 = layer_6;
            layer_6 = (_e465 + 1i);
        }
    }
    let _e467 = slope_1;
    return (_e467 * 0.5f);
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

    let _e411 = world_1;
    param_139 = _e411;
    let _e412 = shelterCover_u0028_vf3_u003b((&param_139));
    boxes = _e412;
    let _e413 = boxes;
    let _e414 = world_1;
    param_140 = _e414;
    let _e415 = (*geometric);
    param_141 = _e415;
    param_142 = 0i;
    let _e416 = mapCover_u0028_vf3_u003b_vf3_u003b_i1_u003b((&param_140), (&param_141), (&param_142));
    cover_3 = max(_e413, _e416);
    let _e421 = unnamed.weatherData[0i][0u];
    let _e425 = unnamed.weatherData[1i][0u];
    let _e426 = cover_3;
    wet = mix(_e421, _e425, _e426);
    snow = 0f;
    let _e431 = unnamed.weatherData[0i][2u];
    let _e435 = unnamed.weatherData[1i][1u];
    if ((_e431 + _e435) > 0f) {
        let _e441 = unnamed.weatherData[0i][2u];
        let _e445 = unnamed.weatherData[1i][1u];
        let _e446 = boxes;
        let _e447 = world_1;
        param_143 = _e447;
        let _e448 = (*geometric);
        param_144 = _e448;
        param_145 = 1i;
        let _e449 = mapCover_u0028_vf3_u003b_vf3_u003b_i1_u003b((&param_143), (&param_144), (&param_145));
        snow = mix(_e441, _e445, max(_e446, _e449));
    }
    let _e455 = unnamed.weatherData[0i][1u];
    let _e456 = cover_3;
    puddles = (_e455 * (1f - _e456));
    let _e462 = unnamed.weatherData[20i][3u];
    let _e463 = cover_3;
    rings = (_e462 * (1f - _e463));
    let _e467 = (*geometric)[1u];
    up_1 = clamp(_e467, 0f, 1f);
    let _e469 = world_1;
    let _e474 = unnamed.weatherData[2i][3u];
    xz_2 = (_e469.xz / vec2(max(_e474, 0.001f)));
    let _e478 = xz_2;
    param_146 = _e478;
    let _e479 = noise2_u0028_vf2_u003b((&param_146));
    let _e481 = xz_2;
    param_147 = ((_e481 * 2.7f) + vec2(3.1f));
    let _e485 = noise2_u0028_vf2_u003b((&param_147));
    let _e488 = xz_2;
    param_148 = ((_e488 * 7.3f) + vec2(1.7f));
    let _e492 = noise2_u0028_vf2_u003b((&param_148));
    pattern = (((0.62f * _e479) + (0.26f * _e485)) + (0.12f * _e492));
    let _e495 = wet;
    if (_e495 > 0f) {
        let _e497 = wet;
        let _e498 = up_1;
        let _e502 = pattern;
        w_1 = ((_e497 * (0.45f + (0.55f * _e498))) * (0.85f + (0.3f * _e502)));
        let _e506 = w_1;
        w_1 = clamp(_e506, 0f, 1f);
        let _e508 = w_1;
        let _e510 = (*metallic_3);
        let _e514 = (*base_4);
        (*base_4) = (_e514 * (1f - ((0.5f * _e508) * (1f - _e510))));
        let _e516 = (*roughness_5);
        let _e517 = (*roughness_5);
        let _e519 = w_1;
        (*roughness_5) = mix(_e516, min(_e517, 0.12f), _e519);
    }
    let _e521 = puddles;
    let _e523 = up_1;
    if ((_e521 > 0f) && (_e523 > 0.9f)) {
        let _e526 = puddles;
        let _e529 = puddles;
        let _e532 = pattern;
        let _e535 = up_1;
        water = (smoothstep(((1f - _e526) - 0.04f), ((1f - _e529) + 0.04f), (1f - _e532)) * smoothstep(0.9f, 0.97f, _e535));
        let _e538 = water;
        let _e540 = (*metallic_3);
        let _e544 = (*base_4);
        (*base_4) = (_e544 * (1f - ((0.35f * _e538) * (1f - _e540))));
        let _e546 = (*metallic_3);
        let _e547 = water;
        (*metallic_3) = mix(_e546, 0f, _e547);
        let _e549 = (*roughness_5);
        let _e550 = water;
        (*roughness_5) = mix(_e549, 0.02f, _e550);
        let _e552 = (*ao_2);
        let _e553 = water;
        (*ao_2) = mix(_e552, 1f, _e553);
        let _e555 = rings;
        if (_e555 > 0f) {
            let _e557 = rings;
            let _e558 = world_1;
            param_149 = _e558.xz;
            let _e562 = unnamed_1.camera[3u];
            param_150 = _e562;
            let _e563 = ripples_u0028_vf2_u003b_f1_u003b((&param_149), (&param_150));
            local_18 = (_e563 * _e557);
        } else {
            local_18 = vec2<f32>(0f, 0f);
        }
        let _e565 = local_18;
        slope_2 = _e565;
        let _e566 = (*n_14);
        let _e568 = slope_2[0u];
        let _e571 = slope_2[1u];
        let _e575 = water;
        (*n_14) = normalize(mix(_e566, normalize(vec3<f32>(-(_e568), 1f, -(_e571))), vec3(_e575)));
    }
    let _e579 = snow;
    if (_e579 > 0f) {
        let _e581 = up_1;
        let _e583 = snow;
        let _e586 = snow;
        let _e589 = pattern;
        let _e592 = world_1;
        param_151 = (_e592.xz * 9.1f);
        let _e595 = noise2_u0028_vf2_u003b((&param_151));
        lying = (smoothstep(0.35f, 0.8f, _e581) * smoothstep(((1f - _e583) - 0.1f), ((1f - _e586) + 0.1f), ((1f - (0.5f * _e589)) - (0.5f * _e595))));
        let _e600 = (*base_4);
        let _e601 = lying;
        (*base_4) = mix(_e600, vec3<f32>(0.88f, 0.9f, 0.93f), vec3(_e601));
        let _e604 = (*metallic_3);
        let _e605 = lying;
        (*metallic_3) = mix(_e604, 0f, _e605);
        let _e607 = (*roughness_5);
        let _e608 = lying;
        (*roughness_5) = mix(_e607, 0.7f, _e608);
        let _e610 = (*ao_2);
        let _e611 = lying;
        (*ao_2) = mix(_e610, 1f, _e611);
        let _e613 = (*n_14);
        let _e614 = (*geometric);
        let _e615 = lying;
        (*n_14) = normalize(mix(_e613, _e614, vec3(_e615)));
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

    let _e393 = world_1;
    let _e394 = dpdx(_e393);
    dx = _e394;
    let _e395 = world_1;
    let _e396 = dpdy(_e395);
    dy = _e396;
    let _e397 = coord_1;
    let _e398 = dpdx(_e397);
    uvX = _e398;
    let _e399 = coord_1;
    let _e400 = dpdy(_e399);
    uvY = _e400;
    let _e402 = uvX[0u];
    let _e404 = uvY[1u];
    let _e407 = uvX[1u];
    let _e409 = uvY[0u];
    det_1 = ((_e402 * _e404) - (_e407 * _e409));
    let _e412 = det_1;
    let _e413 = det_1;
    let _e415 = uvX;
    let _e416 = uvX;
    let _e419 = uvY;
    let _e420 = uvY;
    if ((_e412 * _e413) <= ((0.0000000001f * dot(_e415, _e416)) * dot(_e419, _e420))) {
        let _e424 = (*n_15);
        return _e424;
    }
    let _e425 = dx;
    let _e427 = uvY[1u];
    let _e429 = dy;
    let _e431 = uvX[1u];
    let _e434 = det_1;
    du = (((_e425 * _e427) - (_e429 * _e431)) * sign(_e434));
    let _e437 = dy;
    let _e439 = uvX[0u];
    let _e441 = dx;
    let _e443 = uvY[0u];
    let _e446 = det_1;
    dv = (((_e437 * _e439) - (_e441 * _e443)) * sign(_e446));
    let _e449 = du;
    let _e450 = (*n_15);
    let _e451 = (*n_15);
    let _e452 = du;
    tangent = (_e449 - (_e450 * dot(_e451, _e452)));
    let _e456 = tangent;
    let _e457 = tangent;
    let _e459 = du;
    let _e460 = du;
    if (dot(_e456, _e457) <= (0.0000000001f * dot(_e459, _e460))) {
        let _e464 = (*n_15);
        return _e464;
    }
    let _e465 = tangent;
    tangent = normalize(_e465);
    let _e467 = (*n_15);
    let _e468 = tangent;
    bitangent = cross(_e467, _e468);
    let _e470 = bitangent;
    let _e471 = dv;
    handedness = dot(_e470, _e471);
    let _e473 = handedness;
    let _e474 = handedness;
    let _e476 = dv;
    let _e477 = dv;
    if ((_e473 * _e474) <= (0.0000000001f * dot(_e476, _e477))) {
        let _e481 = (*n_15);
        return _e481;
    }
    let _e482 = (*sampleRGB);
    local_19 = ((_e482 * 2f) - vec3(1f));
    let _e488 = unnamed_1.emissionNormal[3u];
    let _e489 = local_19;
    let _e491 = (_e489.xy * _e488);
    local_19[0u] = _e491.x;
    local_19[1u] = _e491.y;
    let _e496 = tangent;
    let _e498 = local_19[0u];
    let _e500 = bitangent;
    let _e501 = handedness;
    let _e505 = local_19[1u];
    let _e508 = (*n_15);
    let _e510 = local_19[2u];
    param_152 = (((_e496 * _e498) + ((_e500 * sign(_e501)) * _e505)) + (_e508 * _e510));
    let _e513 = (*n_15);
    param_153 = _e513;
    let _e514 = unitOr_u0028_vf3_u003b_vf3_u003b((&param_152), (&param_153));
    return _e514;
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
    var tile_3: vec2<f32>;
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
    var param_174: vec3<f32>;
    var param_175: vec3<f32>;
    var param_176: vec3<f32>;
    var param_177: vec2<f32>;
    var param_178: vec3<f32>;
    var param_179: f32;
    var param_180: f32;
    var param_181: f32;
    var param_182: vec3<f32>;
    var param_183: vec3<f32>;
    var param_184: vec3<f32>;
    var first_2: i32;
    var count_4: i32;
    var clustered: bool;
    var grid_3: vec4<f32>;
    var slices: vec4<f32>;
    var ndc_7: vec2<f32>;
    var tile_4: vec2<i32>;
    var range_1: f32;
    var slice: i32;
    var local_20: i32;
    var cluster: i32;
    var ranges: vec4<f32>;
    var param_185: i32;
    var entry: vec2<f32>;
    var local_21: vec2<f32>;
    var k_3: i32;
    var item: i32;
    var i_7: i32;
    var param_186: i32;
    var offset_13: i32;
    var source: vec4<f32>;
    var param_187: i32;
    var intensity_1: vec4<f32>;
    var param_188: i32;
    var delta_1: vec3<f32>;
    var d2_: f32;
    var r2_: f32;
    var toward: vec3<f32>;
    var ratio: f32;
    var cutoff: f32;
    var attenuation: f32;
    var spot_1: bool;
    var cone: vec4<f32>;
    var param_189: i32;
    var settings_1: vec4<f32>;
    var param_190: i32;
    var angle: f32;
    var param_191: f32;
    var param_192: bool;
    var param_193: vec3<f32>;
    var param_194: vec3<f32>;
    var param_195: f32;
    var param_196: f32;
    var param_197: vec3<f32>;
    var param_198: f32;
    var param_199: f32;
    var param_200: f32;
    var param_201: vec3<f32>;
    var param_202: vec3<f32>;
    var param_203: vec3<f32>;
    var ambient_1: vec3<f32>;
    var reflection_2: vec3<f32>;
    var param_204: vec3<f32>;
    var param_205: f32;
    var param_206: f32;
    var param_207: f32;
    var param_208: vec3<f32>;
    var param_209: vec3<f32>;
    var param_210: vec3<f32>;
    var flash_1: vec3<f32>;
    var param_211: vec3<f32>;
    var param_212: f32;
    var param_213: f32;
    var param_214: vec3<f32>;
    var view_1: i32;
    var param_215: i32;
    var param_216: vec3<f32>;
    var param_217: vec3<f32>;
    var param_218: f32;
    var param_219: vec3<f32>;
    var param_220: vec3<f32>;
    var param_221: vec3<f32>;
    var param_222: f32;
    var radiance: vec3<f32>;
    var param_223: vec3<f32>;
    var param_224: vec3<f32>;
    var phi_5871_: bool;
    var phi_5937_: bool;
    var phi_5945_: bool;
    var phi_5951_: bool;

    let _e507 = unnamed_1.baseFactor;
    let _e508 = albedo_1;
    base_5 = (_e507 * _e508);
    let _e511 = unnamed_1.emissionNormal;
    emission = _e511.xyz;
    orm = vec3<f32>(1f, 1f, 1f);
    let _e513 = surfaceNormal_1;
    param_154 = _e513;
    param_155 = vec3<f32>(0f, 1f, 0f);
    let _e514 = unitOr_u0028_vf3_u003b_vf3_u003b((&param_154), (&param_155));
    n_16 = _e514;
    let _e515 = world_1;
    let _e516 = dpdx(_e515);
    dpdx_4 = _e516;
    let _e517 = world_1;
    let _e518 = dpdy(_e517);
    dpdy_4 = _e518;
    let _e520 = gl_FragCoord_1[2u];
    let _e521 = dpdx(_e520);
    let _e523 = gl_FragCoord_1[2u];
    let _e524 = dpdy(_e523);
    depthSlope_2 = vec2<f32>(_e521, _e524);
    let _e527 = metalRoughOcclusion[3u];
    if (_e527 > 0.5f) {
        let _e529 = mapRegion;
        tile_3 = (_e529.zw * 0.5f);
        let _e532 = textureDimensions(atlasTexture, 0i);
        edge_3 = (vec2(0.5f) / vec2<f32>(vec2<i32>(_e532)));
        let _e537 = mapRegion;
        let _e539 = coord_1;
        let _e540 = tile_3;
        let _e542 = edge_3;
        let _e543 = edge_3;
        let _e544 = tile_3;
        let _e545 = edge_3;
        uv_7 = (_e537.xy + clamp((_e539 * _e540), _e542, max(_e543, (_e544 - _e545))));
        let _e550 = uv_7;
        let _e551 = textureSample(atlasTexture, atlasSampler, _e550);
        colorMap = _e551;
        let _e552 = colorMap;
        param_156 = _e552.xyz;
        let _e554 = srgbToLinear_u0028_vf3_u003b((&param_156));
        let _e556 = colorMap[3u];
        let _e561 = base_5;
        base_5 = (_e561 * vec4<f32>(_e554.x, _e554.y, _e554.z, _e556));
        let _e563 = uv_7;
        let _e565 = tile_3[0u];
        let _e568 = textureSample(atlasTexture, atlasSampler, (_e563 + vec2<f32>(_e565, 0f)));
        let _e569 = n_16;
        param_157 = _e569;
        param_158 = _e568.xyz;
        let _e571 = mappedNormal_u0028_vf3_u003b_vf3_u003b((&param_157), (&param_158));
        n_16 = _e571;
        let _e572 = uv_7;
        let _e574 = tile_3[1u];
        let _e577 = textureSample(atlasTexture, atlasSampler, (_e572 + vec2<f32>(0f, _e574)));
        orm = _e577.xyz;
        let _e579 = uv_7;
        let _e580 = tile_3;
        let _e582 = textureSample(atlasTexture, atlasSampler, (_e579 + _e580));
        param_159 = _e582.xyz;
        let _e584 = srgbToLinear_u0028_vf3_u003b((&param_159));
        let _e585 = emission;
        emission = (_e585 * _e584);
    }
    let _e588 = metalRoughOcclusion[0u];
    let _e590 = orm[2u];
    metallic_4 = clamp((_e588 * _e590), 0f, 1f);
    let _e594 = metalRoughOcclusion[1u];
    let _e596 = orm[1u];
    roughness_6 = clamp((_e594 * _e596), 0.045f, 1f);
    let _e600 = orm[0u];
    let _e602 = metalRoughOcclusion[2u];
    ao_3 = mix(1f, _e600, _e602);
    let _e607 = unnamed.weatherData[1i][3u];
    let _e608 = (_e607 > 0f);
    phi_5871_ = _e608;
    if !(_e608) {
        let _e612 = unnamed.weatherData[0i];
        let _e615 = unnamed.weatherData[0i];
        let _e620 = unnamed.weatherData[1i][0u];
        let _e625 = unnamed.weatherData[1i][1u];
        phi_5871_ = (((dot(_e612, _e615) + _e620) + _e625) > 0f);
    }
    let _e629 = phi_5871_;
    weather = _e629;
    if NO_WEATHER {
        weather = false;
    }
    let _e630 = weather;
    if _e630 {
        let _e631 = base_5;
        b_3 = _e631.xyz;
        let _e633 = surfaceNormal_1;
        param_160 = _e633;
        param_161 = vec3<f32>(0f, 1f, 0f);
        let _e634 = unitOr_u0028_vf3_u003b_vf3_u003b((&param_160), (&param_161));
        let _e635 = b_3;
        param_162 = _e635;
        let _e636 = metallic_4;
        param_163 = _e636;
        let _e637 = roughness_6;
        param_164 = _e637;
        let _e638 = ao_3;
        param_165 = _e638;
        let _e639 = n_16;
        param_166 = _e639;
        param_167 = _e634;
        applyWeather_u0028_vf3_u003b_f1_u003b_f1_u003b_f1_u003b_vf3_u003b_vf3_u003b((&param_162), (&param_163), (&param_164), (&param_165), (&param_166), (&param_167));
        let _e640 = param_162;
        b_3 = _e640;
        let _e641 = param_163;
        metallic_4 = _e641;
        let _e642 = param_164;
        roughness_6 = _e642;
        let _e643 = param_165;
        ao_3 = _e643;
        let _e644 = param_166;
        n_16 = _e644;
        let _e645 = b_3;
        base_5[0u] = _e645.x;
        base_5[1u] = _e645.y;
        base_5[2u] = _e645.z;
    }
    let _e652 = base_5;
    shadedBase = _e652.xyz;
    let _e655 = unnamed_1.camera;
    let _e657 = world_1;
    param_168 = (_e655.xyz - _e657);
    let _e659 = n_16;
    param_169 = _e659;
    let _e660 = unitOr_u0028_vf3_u003b_vf3_u003b((&param_168), (&param_169));
    v_9 = _e660;
    let _e662 = unnamed_1.sun;
    param_170 = _e662.xyz;
    param_171 = vec3<f32>(0f, 0f, 0f);
    let _e664 = unitOr_u0028_vf3_u003b_vf3_u003b((&param_170), (&param_171));
    l_5 = _e664;
    shadow_1 = 1f;
    direct_1 = vec3<f32>(0f, 0f, 0f);
    phi_5937_ = NO_CASCADES;
    if !(NO_CASCADES) {
        let _e668 = unnamed.cascadeView[3u];
        phi_5937_ = (_e668 < 0.5f);
    }
    let _e671 = phi_5937_;
    phi_5945_ = _e671;
    if !(_e671) {
        let _e673 = n_16;
        let _e674 = l_5;
        phi_5945_ = (dot(_e673, _e674) > 0f);
    }
    let _e678 = phi_5945_;
    phi_5951_ = _e678;
    if !(_e678) {
        let _e680 = debugView_u0028_();
        phi_5951_ = (_e680 == 9i);
    }
    let _e683 = phi_5951_;
    if _e683 {
        let _e684 = surfaceNormal_1;
        param_172 = _e684;
        let _e685 = n_16;
        param_173 = _e685;
        let _e686 = unitOr_u0028_vf3_u003b_vf3_u003b((&param_172), (&param_173));
        param_174 = _e686;
        let _e687 = dpdx_4;
        param_175 = _e687;
        let _e688 = dpdy_4;
        param_176 = _e688;
        let _e689 = depthSlope_2;
        param_177 = _e689;
        let _e690 = sunVisibility_u0028_vf3_u003b_vf3_u003b_vf3_u003b_vf2_u003b((&param_174), (&param_175), (&param_176), (&param_177));
        shadow_1 = _e690;
        let _e691 = shadow_1;
        if (_e691 > 0f) {
            let _e695 = unnamed.skyLight[0i];
            let _e697 = shadedBase;
            param_178 = _e697;
            let _e698 = metallic_4;
            param_179 = _e698;
            let _e699 = roughness_6;
            param_180 = _e699;
            param_181 = 1f;
            let _e700 = n_16;
            param_182 = _e700;
            let _e701 = v_9;
            param_183 = _e701;
            let _e702 = l_5;
            param_184 = _e702;
            let _e703 = directBrdf_u0028_vf3_u003b_f1_u003b_f1_u003b_f1_u003b_vf3_u003b_vf3_u003b_vf3_u003b((&param_178), (&param_179), (&param_180), (&param_181), (&param_182), (&param_183), (&param_184));
            let _e705 = shadow_1;
            direct_1 = ((_e695.xyz * _e703) * _e705);
        }
    }
    first_2 = 0i;
    count_4 = 0i;
    let _e710 = unnamed.localLights[0i][0u];
    clustered = (_e710 > 0.5f);
    if NO_LOCAL_LIGHTS {
        clustered = false;
    }
    let _e712 = clustered;
    if _e712 {
        let _e715 = unnamed.localLights[1i];
        grid_3 = _e715;
        let _e718 = unnamed.localLights[2i];
        slices = _e718;
        let _e719 = screenPosition;
        let _e722 = screenPosition[2u];
        ndc_7 = (_e719.xy / vec2(_e722));
        let _e725 = ndc_7;
        let _e729 = grid_3;
        let _e733 = grid_3;
        tile_4 = vec2<i32>(clamp(floor((((_e725 * 0.5f) + vec2(0.5f)) * _e729.xy)), vec2<f32>(0f, 0f), (_e733.xy - vec2(1f))));
        let _e739 = world_1;
        let _e741 = unnamed_1.camera;
        range_1 = length((_e739 - _e741.xyz));
        let _e745 = range_1;
        let _e747 = slices[0u];
        if (_e745 <= _e747) {
            local_20 = 0i;
        } else {
            let _e749 = range_1;
            let _e751 = slices[0u];
            let _e755 = slices[1u];
            local_20 = i32(floor((log((_e749 / _e751)) * _e755)));
        }
        let _e759 = local_20;
        slice = _e759;
        let _e760 = slice;
        let _e762 = grid_3[2u];
        if (_e760 < i32(_e762)) {
            let _e765 = slice;
            let _e767 = grid_3[1u];
            let _e771 = tile_4[1u];
            let _e774 = grid_3[0u];
            let _e778 = tile_4[0u];
            cluster = ((((_e765 * i32(_e767)) + _e771) * i32(_e774)) + _e778);
            let _e781 = grid_3[3u];
            let _e783 = cluster;
            param_185 = (i32(_e781) + (_e783 / 2i));
            let _e786 = lightTexel_u0028_i1_u003b((&param_185));
            ranges = _e786;
            let _e787 = cluster;
            if ((_e787 & 1i) == 0i) {
                let _e790 = ranges;
                local_21 = _e790.xy;
            } else {
                let _e792 = ranges;
                local_21 = _e792.zw;
            }
            let _e794 = local_21;
            entry = _e794;
            let _e796 = entry[0u];
            first_2 = i32(_e796);
            let _e799 = entry[1u];
            count_4 = i32(_e799);
        }
    }
    k_3 = 0i;
    loop {
        let _e801 = k_3;
        let _e802 = count_4;
        if (_e801 < _e802) {
            let _e804 = first_2;
            let _e805 = k_3;
            item = (_e804 + _e805);
            let _e810 = unnamed.localLights[2i][2u];
            let _e812 = item;
            param_186 = (i32(_e810) + (_e812 / 4i));
            let _e815 = lightTexel_u0028_i1_u003b((&param_186));
            let _e816 = item;
            let _e817 = (_e816 & 3i);
            i_7 = i32(select(select(select(_e815[0i], _e815[1i], (1i == _e817)), _e815[2i], (2i == _e817)), _e815[3i], (3i == _e817)));
            let _e833 = i_7;
            offset_13 = (4i * _e833);
            let _e835 = offset_13;
            param_187 = _e835;
            let _e836 = lightTexel_u0028_i1_u003b((&param_187));
            source = _e836;
            let _e837 = offset_13;
            param_188 = (_e837 + 1i);
            let _e839 = lightTexel_u0028_i1_u003b((&param_188));
            intensity_1 = _e839;
            let _e840 = intensity_1;
            if !(any((_e840.xyz > vec3<f32>(0f, 0f, 0f)))) {
                continue;
            }
            let _e845 = source;
            let _e847 = world_1;
            delta_1 = (_e845.xyz - _e847);
            let _e849 = delta_1;
            let _e850 = delta_1;
            d2_ = dot(_e849, _e850);
            let _e853 = source[3u];
            let _e855 = source[3u];
            r2_ = (_e853 * _e855);
            let _e857 = d2_;
            let _e859 = d2_;
            let _e860 = r2_;
            if ((_e857 <= 0.00000000000000000001f) || (_e859 >= _e860)) {
                continue;
            }
            let _e863 = delta_1;
            let _e864 = d2_;
            toward = (_e863 * inverseSqrt(_e864));
            let _e867 = n_16;
            let _e868 = toward;
            if (dot(_e867, _e868) <= 0f) {
                continue;
            }
            let _e871 = d2_;
            let _e872 = r2_;
            ratio = (_e871 / _e872);
            let _e874 = ratio;
            let _e875 = ratio;
            cutoff = max(0f, (1f - (_e874 * _e875)));
            let _e879 = cutoff;
            let _e880 = cutoff;
            let _e882 = d2_;
            attenuation = ((_e879 * _e880) / max(_e882, 0.0001f));
            let _e886 = intensity_1[3u];
            spot_1 = (_e886 > 0.5f);
            let _e888 = offset_13;
            param_189 = (_e888 + 2i);
            let _e890 = lightTexel_u0028_i1_u003b((&param_189));
            cone = _e890;
            let _e891 = offset_13;
            param_190 = (_e891 + 3i);
            let _e893 = lightTexel_u0028_i1_u003b((&param_190));
            settings_1 = _e893;
            let _e894 = spot_1;
            if _e894 {
                let _e895 = cone;
                let _e897 = toward;
                angle = dot(_e895.xyz, -(_e897));
                let _e900 = angle;
                let _e902 = cone[3u];
                if (_e900 <= _e902) {
                    continue;
                }
                let _e905 = settings_1[0u];
                let _e907 = cone[3u];
                if (_e905 > _e907) {
                    let _e910 = cone[3u];
                    let _e912 = settings_1[0u];
                    let _e913 = angle;
                    let _e915 = attenuation;
                    attenuation = (_e915 * smoothstep(_e910, _e912, _e913));
                }
            }
            let _e918 = settings_1[1u];
            if (_e918 > 0.5f) {
                let _e920 = d2_;
                let _e923 = settings_1[1u];
                param_191 = _e923;
                let _e924 = spot_1;
                param_192 = _e924;
                let _e925 = source;
                param_193 = _e925.xyz;
                let _e927 = toward;
                param_194 = _e927;
                param_195 = sqrt(_e920);
                let _e929 = cone[3u];
                param_196 = _e929;
                let _e930 = localVisibility_u0028_f1_u003b_b1_u003b_vf3_u003b_vf3_u003b_f1_u003b_f1_u003b((&param_191), (&param_192), (&param_193), (&param_194), (&param_195), (&param_196));
                let _e931 = attenuation;
                attenuation = (_e931 * _e930);
            }
            let _e933 = shadedBase;
            param_197 = _e933;
            let _e934 = metallic_4;
            param_198 = _e934;
            let _e935 = roughness_6;
            param_199 = _e935;
            let _e937 = settings_1[3u];
            param_200 = _e937;
            let _e938 = n_16;
            param_201 = _e938;
            let _e939 = v_9;
            param_202 = _e939;
            let _e940 = toward;
            param_203 = _e940;
            let _e941 = directBrdf_u0028_vf3_u003b_f1_u003b_f1_u003b_f1_u003b_vf3_u003b_vf3_u003b_vf3_u003b((&param_197), (&param_198), (&param_199), (&param_200), (&param_201), (&param_202), (&param_203));
            let _e942 = intensity_1;
            let _e945 = attenuation;
            let _e948 = direct_1;
            direct_1 = (_e948 + ((_e941 * _e942.xyz) * (_e945 / 3.1415927f)));
            continue;
        } else {
            break;
        }
        continuing {
            let _e950 = k_3;
            k_3 = (_e950 + 1i);
        }
    }
    let _e952 = shadedBase;
    param_204 = _e952;
    let _e953 = metallic_4;
    param_205 = _e953;
    let _e954 = roughness_6;
    param_206 = _e954;
    let _e955 = ao_3;
    param_207 = _e955;
    let _e956 = n_16;
    param_208 = _e956;
    let _e957 = v_9;
    param_209 = _e957;
    let _e958 = indirectLight_u0028_vf3_u003b_f1_u003b_f1_u003b_f1_u003b_vf3_u003b_vf3_u003b_vf3_u003b((&param_204), (&param_205), (&param_206), (&param_207), (&param_208), (&param_209), (&param_210));
    let _e959 = param_210;
    reflection_2 = _e959;
    ambient_1 = _e958;
    let _e960 = shadedBase;
    param_211 = _e960;
    let _e961 = metallic_4;
    param_212 = _e961;
    let _e962 = ao_3;
    param_213 = _e962;
    let _e963 = n_16;
    param_214 = _e963;
    let _e964 = lightningLight_u0028_vf3_u003b_f1_u003b_f1_u003b_vf3_u003b((&param_211), (&param_212), (&param_213), (&param_214));
    flash_1 = _e964;
    let _e965 = debugView_u0028_();
    view_1 = _e965;
    let _e966 = view_1;
    if (_e966 != 0i) {
        let _e968 = direct_1;
        let _e969 = flash_1;
        let _e973 = unnamed_1.sun[3u];
        let _e975 = ambient_1;
        let _e976 = reflection_2;
        let _e980 = unnamed_1.sun[3u];
        let _e982 = reflection_2;
        let _e985 = unnamed_1.sun[3u];
        let _e987 = view_1;
        param_215 = _e987;
        let _e988 = base_5;
        param_216 = _e988.xyz;
        let _e990 = n_16;
        param_217 = _e990;
        let _e991 = roughness_6;
        param_218 = _e991;
        param_219 = ((_e968 + _e969) * _e973);
        param_220 = ((_e975 - _e976) * _e980);
        param_221 = (_e982 * _e985);
        let _e992 = shadow_1;
        param_222 = _e992;
        let _e993 = debugPixel_u0028_i1_u003b_vf3_u003b_vf3_u003b_f1_u003b_vf3_u003b_vf3_u003b_vf3_u003b_f1_u003b((&param_215), (&param_216), (&param_217), (&param_218), (&param_219), (&param_220), (&param_221), (&param_222));
        return _e993;
    }
    let _e994 = flash_1;
    let _e995 = ambient_1;
    ambient_1 = (_e995 + _e994);
    let _e997 = direct_1;
    let _e998 = ambient_1;
    let _e1000 = emission;
    param_223 = ((_e997 + _e998) + _e1000);
    let _e1002 = applyHaze_u0028_vf3_u003b((&param_223));
    let _e1005 = unnamed_1.sun[3u];
    radiance = (_e1002 * _e1005);
    let _e1008 = surfaceMode[1u];
    if (_e1008 > 0.5f) {
        let _e1010 = radiance;
        let _e1013 = clamp(_e1010, vec3(0f), vec3(65504f));
        let _e1015 = base_5[3u];
        return vec4<f32>(_e1013.x, _e1013.y, _e1013.z, _e1015);
    }
    let _e1020 = radiance;
    param_224 = _e1020;
    let _e1021 = linearToSrgb_u0028_vf3_u003b((&param_224));
    let _e1023 = base_5[3u];
    return vec4<f32>(_e1021.x, _e1021.y, _e1021.z, _e1023);
}

fn main_1() {
    var kind: f32;
    var path_1: vec3<f32>;
    var dist_1: f32;
    var ray_1: vec3<f32>;
    var light_6: f32;
    var ndc_8: vec2<f32>;
    var view_2: i32;
    var local_22: vec4<f32>;
    var param_225: vec3<f32>;
    var param_226: f32;
    var param_227: vec3<f32>;
    var param_228: vec2<f32>;
    var local_23: vec4<f32>;
    var param_229: i32;
    var param_230: vec3<f32>;
    var param_231: vec3<f32>;
    var param_232: f32;
    var param_233: vec3<f32>;
    var param_234: vec3<f32>;
    var param_235: vec3<f32>;
    var param_236: f32;
    var base_6: vec4<f32>;
    var n_17: vec3<f32>;
    var h_4: vec3<f32>;
    var rgb: vec3<f32>;
    var shadow_2: f32;
    var param_237: vec3<f32>;
    var param_238: vec3<f32>;
    var param_239: vec3<f32>;
    var param_240: vec2<f32>;
    var daylight: f32;
    var skyTerm: vec3<f32>;
    var param_241: vec3<f32>;
    var param_242: vec3<f32>;
    var param_243: vec3<f32>;
    var param_244: i32;
    var param_245: vec3<f32>;
    var param_246: vec3<f32>;
    var param_247: f32;
    var param_248: vec3<f32>;
    var param_249: vec3<f32>;
    var param_250: vec3<f32>;
    var param_251: f32;
    var time_3: f32;
    var plane_13: vec2<f32>;
    var detail: f32;
    var param_252: vec2<f32>;
    var mottling: f32;
    var param_253: vec2<f32>;
    var local_24: f32;
    var flashDist: f32;
    var heat: f32;
    var p_15: vec2<f32>;
    var wave_1: f32;
    var param_254: vec2<f32>;
    var swell: f32;
    var wn: vec3<f32>;
    var r_4: vec3<f32>;
    var fresnel: f32;
    var glint: f32;
    var c_10: vec3<f32>;
    var param_255: vec2<f32>;
    var ambient_2: vec3<f32>;
    var direct_2: vec3<f32>;
    var wet_1: f32;
    var param_256: vec2<f32>;
    var sheen: f32;
    var air_1: f32;
    var airColor_1: vec3<f32>;
    var param_257: f32;
    var param_258: f32;
    var param_259: vec3<f32>;
    var param_260: vec2<f32>;
    var phi_6906_: bool;

    let _e451 = gl_FragCoord_1;
    let _e454 = unnamed_1.pixelToNdc;
    let _e458 = unnamed_1.pixelToNdc;
    let _e460 = ((_e451.xy * _e454.xy) + _e458.zw);
    let _e463 = unnamed_1.drawTransmission[3u];
    screenPosition = vec4<f32>(_e460.x, _e460.y, 1f, _e463);
    let _e468 = unnamed_1.drawMaterial;
    surfaceMode = _e468;
    let _e470 = unnamed_1.drawFactors;
    metalRoughOcclusion = _e470;
    let _e472 = unnamed_1.drawRegion;
    mapRegion = _e472;
    let _e474 = surfaceMode[0u];
    kind = _e474;
    let _e475 = kind;
    if (_e475 == 8f) {
        let _e477 = physicalColor_u0028_();
        pixel = _e477;
        let _e478 = debugView_u0028_();
        if (_e478 == 0i) {
            let _e480 = softEdge_u0028_();
            let _e482 = pixel[3u];
            pixel[3u] = (_e482 * _e480);
        }
        return;
    }
    let _e485 = world_1;
    let _e487 = unnamed_1.camera;
    path_1 = (_e485 - _e487.xyz);
    let _e490 = path_1;
    dist_1 = max(0.001f, length(_e490));
    let _e493 = path_1;
    let _e494 = dist_1;
    ray_1 = (_e493 / vec3(_e494));
    let _e497 = ray_1;
    let _e499 = unnamed_1.sun;
    light_6 = max(0f, dot(_e497, _e499.xyz));
    let _e503 = screenPosition;
    let _e506 = screenPosition[2u];
    ndc_8 = (_e503.xy / vec2(_e506));
    let _e509 = debugView_u0028_();
    view_2 = _e509;
    let _e510 = kind;
    if (_e510 == 7f) {
        let _e512 = view_2;
        if (_e512 == 0i) {
            let _e514 = ray_1;
            param_225 = _e514;
            let _e515 = light_6;
            param_226 = _e515;
            let _e516 = sky_u0028_vf3_u003b_f1_u003b((&param_225), (&param_226));
            param_227 = _e516;
            let _e517 = ndc_8;
            param_228 = _e517;
            let _e518 = grade_u0028_vf3_u003b_vf2_u003b((&param_227), (&param_228));
            local_22 = vec4<f32>(_e518.x, _e518.y, _e518.z, 1f);
        } else {
            let _e523 = view_2;
            let _e525 = view_2;
            if ((_e523 == 5i) || (_e525 > 9i)) {
                let _e528 = view_2;
                param_229 = _e528;
                param_230 = vec3<f32>(0f, 0f, 0f);
                param_231 = vec3<f32>(0f, 0f, 0f);
                param_232 = 1f;
                param_233 = vec3<f32>(0f, 0f, 0f);
                param_234 = vec3<f32>(0f, 0f, 0f);
                param_235 = vec3<f32>(0f, 0f, 0f);
                param_236 = 1f;
                let _e529 = debugPixel_u0028_i1_u003b_vf3_u003b_vf3_u003b_f1_u003b_vf3_u003b_vf3_u003b_vf3_u003b_f1_u003b((&param_229), (&param_230), (&param_231), (&param_232), (&param_233), (&param_234), (&param_235), (&param_236));
                local_23 = _e529;
            } else {
                local_23 = vec4<f32>(0f, 0f, 0f, 1f);
            }
            let _e530 = local_23;
            local_22 = _e530;
        }
        let _e531 = local_22;
        pixel = _e531;
        return;
    }
    let _e532 = albedo_1;
    let _e533 = coord_1;
    let _e534 = textureSample(atlasTexture, atlasSampler, _e533);
    base_6 = (_e532 * _e534);
    let _e536 = surfaceNormal_1;
    n_17 = normalize(_e536);
    let _e539 = unnamed_1.sun;
    let _e541 = ray_1;
    h_4 = normalize((_e539.xyz - _e541));
    let _e544 = base_6;
    rgb = _e544.xyz;
    let _e546 = world_1;
    let _e547 = dpdx(_e546);
    let _e548 = world_1;
    let _e549 = dpdy(_e548);
    let _e551 = gl_FragCoord_1[2u];
    let _e552 = dpdx(_e551);
    let _e554 = gl_FragCoord_1[2u];
    let _e555 = dpdy(_e554);
    let _e557 = n_17;
    param_237 = _e557;
    param_238 = _e547;
    param_239 = _e549;
    param_240 = vec2<f32>(_e552, _e555);
    let _e558 = sunVisibility_u0028_vf3_u003b_vf3_u003b_vf3_u003b_vf2_u003b((&param_237), (&param_238), (&param_239), (&param_240));
    shadow_2 = _e558;
    let _e559 = n_17;
    let _e561 = unnamed_1.sun;
    daylight = max(0f, dot(_e559, _e561.xyz));
    let _e565 = view_2;
    if (_e565 != 0i) {
        let _e568 = n_17[1u];
        skyTerm = mix(vec3<f32>(0.35f, 0.3f, 0.34f), vec3<f32>(0.67f, 0.774f, 0.924f), vec3((0.5f + (0.5f * _e568))));
        let _e573 = rgb;
        param_241 = _e573;
        let _e574 = srgbToLinear_u0028_vf3_u003b((&param_241));
        let _e575 = rgb;
        let _e577 = daylight;
        let _e579 = shadow_2;
        param_242 = clamp((((_e575 * vec3<f32>(1.04f, 0.66f, 0.314f)) * _e577) * _e579), vec3(0f), vec3(1f));
        let _e584 = srgbToLinear_u0028_vf3_u003b((&param_242));
        let _e585 = rgb;
        let _e586 = skyTerm;
        param_243 = clamp((_e585 * _e586), vec3(0f), vec3(1f));
        let _e591 = srgbToLinear_u0028_vf3_u003b((&param_243));
        let _e592 = view_2;
        param_244 = _e592;
        param_245 = _e574;
        let _e593 = n_17;
        param_246 = _e593;
        param_247 = 1f;
        param_248 = _e584;
        param_249 = _e591;
        param_250 = vec3<f32>(0f, 0f, 0f);
        let _e594 = shadow_2;
        param_251 = _e594;
        let _e595 = debugPixel_u0028_i1_u003b_vf3_u003b_vf3_u003b_f1_u003b_vf3_u003b_vf3_u003b_vf3_u003b_f1_u003b((&param_244), (&param_245), (&param_246), (&param_247), (&param_248), (&param_249), (&param_250), (&param_251));
        pixel = _e595;
        return;
    }
    let _e598 = unnamed_1.camera[3u];
    time_3 = _e598;
    let _e599 = world_1;
    let _e602 = world_1[1u];
    plane_13 = (_e599.xz + (vec2<f32>(0.371f, 1.033f) * _e602));
    let _e605 = plane_13;
    param_252 = floor((_e605 * 24f));
    let _e608 = hash21_u0028_vf2_u003b((&param_252));
    detail = (_e608 - 0.5f);
    let _e610 = plane_13;
    param_253 = (_e610 * 2.4f);
    let _e612 = noise2_u0028_vf2_u003b((&param_253));
    mottling = (_e612 - 0.5f);
    let _e614 = detail;
    let _e617 = mottling;
    local_24 = ((1f + (0.094f * _e614)) + (0.115f * _e617));
    let _e620 = world_1;
    let _e622 = unnamed_1.drawFlash;
    flashDist = length((_e620 - _e622.xyz));
    let _e628 = unnamed_1.drawFlash[3u];
    let _e629 = flashDist;
    let _e630 = flashDist;
    heat = (_e628 / (1f + ((_e629 * _e630) * 0.11f)));
    let _e635 = kind;
    if (_e635 == 2f) {
        let _e637 = world_1;
        p_15 = _e637.xz;
        let _e639 = p_15;
        let _e641 = time_3;
        let _e643 = time_3;
        param_254 = ((_e639 * vec2<f32>(1.9f, 9f)) + vec2<f32>((_e641 * 0.55f), (_e643 * 0.87f)));
        let _e647 = noise2_u0028_vf2_u003b((&param_254));
        wave_1 = _e647;
        let _e649 = p_15[1u];
        let _e652 = p_15[0u];
        let _e655 = time_3;
        swell = sin((((_e649 * 5f) + (_e652 * 2.1f)) + (_e655 * 2.4f)));
        let _e659 = swell;
        let _e661 = wave_1;
        let _e665 = wave_1;
        let _e668 = swell;
        wn = normalize(vec3<f32>(((0.07f * _e659) + (0.14f * (_e661 - 0.5f))), 1f, ((0.21f * (_e665 - 0.5f)) + (0.038f * _e668))));
        let _e673 = ray_1;
        let _e674 = wn;
        r_4 = reflect(_e673, _e674);
        let _e676 = wn;
        let _e677 = ray_1;
        fresnel = (0.14f + (0.78f * pow((1f - clamp(dot(_e676, -(_e677)), 0f, 1f)), 3f)));
        let _e685 = r_4;
        let _e687 = unnamed_1.sun;
        glint = pow(max(dot(_e685, _e687.xyz), 0f), 138f);
        let _e692 = rgb;
        let _e693 = wave_1;
        let _e698 = unnamed_1.fog;
        let _e701 = r_4[1u];
        let _e706 = fresnel;
        c_10 = mix((_e692 * (0.63f + (_e693 * 0.17f))), mix(_e698.xyz, vec3<f32>(0.25f, 0.49f, 0.61f), vec3(clamp((_e701 * 1.9f), 0f, 1f))), vec3(_e706));
        let _e709 = c_10;
        let _e710 = shadow_2;
        let _e714 = glint;
        let _e716 = light_6;
        let _e721 = shadow_2;
        c_10 = ((_e709 * (0.55f + (0.45f * _e710))) + ((vec3<f32>(1f, 0.725f, 0.386f) * ((_e714 * 2.1f) + (0.22f * pow(_e716, 9f)))) * _e721));
    } else {
        let _e724 = kind;
        if (_e724 == 3f) {
            let _e726 = rgb;
            c_10 = ((_e726 * 1.63f) + vec3<f32>(0.07f, 0.044f, 0.008f));
        } else {
            let _e729 = kind;
            if (_e729 == 5f) {
                let _e731 = rgb;
                let _e732 = shadow_2;
                let _e736 = heat;
                c_10 = ((_e731 * (0.76f + (0.24f * _e732))) + ((vec3<f32>(1f, 0.725f, 0.386f) * _e736) * 0.93f));
            } else {
                let _e740 = kind;
                if (_e740 == 6f) {
                    let _e742 = plane_13;
                    param_255 = (_e742 * vec2<f32>(3f, 29f));
                    let _e744 = noise2_u0028_vf2_u003b((&param_255));
                    let _e747 = local_24;
                    local_24 = (_e747 + (0.13f * (_e744 - 0.5f)));
                }
                let _e750 = n_17[1u];
                ambient_2 = mix(vec3<f32>(0.35f, 0.3f, 0.34f), vec3<f32>(0.67f, 0.774f, 0.924f), vec3((0.5f + (0.5f * _e750))));
                let _e756 = world_1[1u];
                let _e760 = ambient_2;
                ambient_2 = (_e760 * (0.84f + (0.16f * smoothstep(0f, 1.3f, _e756))));
                let _e762 = daylight;
                direct_2 = (vec3<f32>(1.04f, 0.66f, 0.314f) * _e762);
                let _e764 = kind;
                if (_e764 == 1f) {
                    let _e766 = light_6;
                    let _e769 = direct_2;
                    direct_2 = (_e769 + (vec3<f32>(0.35f, 0.25375f, 0.1351f) * pow(_e766, 3.5f)));
                    let _e771 = ambient_2;
                    ambient_2 = (_e771 * vec3<f32>(0.94f, 1.04f, 0.9f));
                }
                let _e773 = ray_1;
                let _e775 = n_17;
                let _e779 = dist_1;
                let _e783 = ambient_2;
                ambient_2 = (_e783 + ((vec3<f32>(0.122f, 0.114f, 0.106f) * max(dot(-(_e773), _e775), 0f)) * (1f - smoothstep(1f, 8f, _e779))));
                let _e785 = rgb;
                let _e786 = ambient_2;
                let _e787 = shadow_2;
                let _e788 = direct_2;
                let _e792 = local_24;
                c_10 = ((_e785 * (_e786 + (_e788 * _e787))) * _e792);
                let _e794 = kind;
                let _e795 = (_e794 == 4f);
                phi_6906_ = _e795;
                if _e795 {
                    let _e797 = n_17[1u];
                    phi_6906_ = (_e797 > 0.8f);
                }
                let _e800 = phi_6906_;
                if _e800 {
                    let _e801 = world_1;
                    param_256 = (_e801.xz * 0.54f);
                    let _e804 = noise2_u0028_vf2_u003b((&param_256));
                    let _e805 = mottling;
                    wet_1 = smoothstep(0.31f, 0.64f, (_e804 + (_e805 * 0.16f)));
                    let _e809 = n_17;
                    let _e810 = ray_1;
                    sheen = pow((1f - min(1f, abs(dot(_e809, _e810)))), 3f);
                    let _e816 = wet_1;
                    let _e819 = c_10;
                    c_10 = (_e819 * (1f - (0.23f * _e816)));
                    let _e821 = wet_1;
                    let _e823 = sheen;
                    let _e825 = detail;
                    let _e829 = c_10;
                    c_10 = (_e829 + (((vec3<f32>(0.23f, 0.273f, 0.292f) * _e821) * _e823) * (0.75f + (_e825 * 0.32f))));
                    let _e831 = shadow_2;
                    let _e833 = n_17;
                    let _e834 = h_4;
                    let _e836 = mottling;
                    let _e842 = wet_1;
                    let _e846 = c_10;
                    c_10 = (_e846 + (((vec3<f32>(1f, 0.725f, 0.386f) * _e831) * pow(max((dot(_e833, _e834) + (0.022f * _e836)), 0f), 74f)) * (0.1f + (0.64f * _e842))));
                }
                let _e848 = heat;
                let _e849 = rgb;
                let _e853 = c_10;
                c_10 = (_e853 + (((_e849 + vec3<f32>(0.22f, 0.22f, 0.22f)) * _e848) * vec3<f32>(1.45f, 0.57f, 0.12f)));
                let _e855 = shadow_2;
                let _e857 = ray_1;
                let _e858 = n_17;
                let _e865 = light_6;
                let _e867 = c_10;
                c_10 = (_e867 + (((vec3<f32>(0.26f, 0.146f, 0.07f) * _e855) * pow(max((1f - abs(dot(_e857, _e858))), 0f), 3f)) * _e865));
            }
        }
    }
    let _e871 = unnamed_1.fog[3u];
    let _e873 = dist_1;
    let _e878 = world_1[1u];
    air_1 = (1f - exp(((-(_e871) * max(0f, (_e873 - 3f))) * (0.86f + (0.14f * clamp((1f - (_e878 * 0.05f)), 0f, 1f))))));
    let _e887 = light_6;
    param_257 = _e887;
    let _e888 = hazeColor_u0028_f1_u003b((&param_257));
    airColor_1 = _e888;
    let _e889 = c_10;
    let _e890 = airColor_1;
    let _e891 = air_1;
    c_10 = mix(_e889, _e890, vec3(_e891));
    let _e894 = light_6;
    param_258 = _e894;
    let _e895 = hazeGlow_u0028_f1_u003b((&param_258));
    let _e896 = air_1;
    let _e899 = c_10;
    c_10 = (_e899 + (_e895 * (_e896 + 0.055f)));
    let _e901 = c_10;
    param_259 = _e901;
    let _e902 = ndc_8;
    param_260 = _e902;
    let _e903 = grade_u0028_vf3_u003b_vf2_u003b((&param_259), (&param_260));
    let _e905 = base_6[3u];
    let _e906 = softEdge_u0028_();
    pixel = vec4<f32>(_e903.x, _e903.y, _e903.z, (_e905 * _e906));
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
