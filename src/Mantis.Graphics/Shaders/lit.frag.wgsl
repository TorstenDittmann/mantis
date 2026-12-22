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
    let _e376 = unnamed.hazeColors[1i];
    let _e378 = (*light);
    let _e381 = (*light);
    return (_e376.xyz * ((0.42f * pow(_e378, 38f)) + (0.29f * pow(_e381, 7f))));
}

fn hazeColor_u0028_f1_u003b(light_1: ptr<function, f32>) -> vec3<f32> {
    var away: f32;
    var local: f32;

    let _e377 = unnamed_1.sun;
    let _e380 = unnamed_1.sun;
    if (dot(_e377.xyz, _e380.xyz) > 0.00000000000000000001f) {
        let _e384 = (*light_1);
        local = (0.74f * (1f - pow(_e384, 4f)));
    } else {
        local = 0f;
    }
    let _e388 = local;
    away = _e388;
    let _e390 = unnamed_1.fog;
    let _e394 = unnamed.hazeColors[0i];
    let _e396 = away;
    return mix(_e390.xyz, _e394.xyz, vec3(_e396));
}

fn hash21_u0028_vf2_u003b(p: ptr<function, vec2<f32>>) -> f32 {
    var a: vec3<f32>;

    let _e375 = (*p);
    a = fract((_e375.xyx * vec3<f32>(0.1031f, 0.103f, 0.0973f)));
    let _e379 = a;
    let _e380 = a;
    let _e385 = a;
    a = (_e385 + vec3(dot(_e379, (_e380.yzx + vec3(33.33f)))));
    let _e389 = a[0u];
    let _e391 = a[1u];
    let _e394 = a[2u];
    return fract(((_e389 + _e391) * _e394));
}

fn noise2_u0028_vf2_u003b(p_1: ptr<function, vec2<f32>>) -> f32 {
    var q: vec2<f32>;
    var f: vec2<f32>;
    var param: vec2<f32>;
    var param_1: vec2<f32>;
    var param_2: vec2<f32>;
    var param_3: vec2<f32>;

    let _e380 = (*p_1);
    q = floor(_e380);
    let _e382 = (*p_1);
    f = fract(_e382);
    let _e384 = f;
    let _e385 = f;
    let _e387 = f;
    f = ((_e384 * _e385) * (vec2(3f) - (_e387 * 2f)));
    let _e392 = q;
    param = _e392;
    let _e393 = hash21_u0028_vf2_u003b((&param));
    let _e394 = q;
    param_1 = (_e394 + vec2<f32>(1f, 0f));
    let _e396 = hash21_u0028_vf2_u003b((&param_1));
    let _e398 = f[0u];
    let _e400 = q;
    param_2 = (_e400 + vec2<f32>(0f, 1f));
    let _e402 = hash21_u0028_vf2_u003b((&param_2));
    let _e403 = q;
    param_3 = (_e403 + vec2<f32>(1f, 1f));
    let _e405 = hash21_u0028_vf2_u003b((&param_3));
    let _e407 = f[0u];
    let _e410 = f[1u];
    return mix(mix(_e393, _e396, _e398), mix(_e402, _e405, _e407), _e410);
}

fn srgbToLinear_u0028_vf3_u003b(c: ptr<function, vec3<f32>>) -> vec3<f32> {
    let _e374 = (*c);
    let _e380 = (*c);
    let _e383 = (*c);
    return select(pow(((_e374 + vec3(0.055f)) / vec3(1.055f)), vec3<f32>(2.4f, 2.4f, 2.4f)), (_e380 / vec3(12.92f)), (_e383 <= vec3<f32>(0.04045f, 0.04045f, 0.04045f)));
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
    var phi_1320_: bool;
    var phi_1366_: bool;
    var phi_1498_: bool;
    var phi_1505_: bool;

    let _e406 = unnamed.cascadeSettings[2u];
    reach = _e406;
    let _e407 = reach;
    let _e409 = (NO_CONTACT_SHADOWS || (_e407 <= 0f));
    phi_1320_ = _e409;
    if !(_e409) {
        let _e411 = (*n);
        let _e412 = (*l);
        phi_1320_ = (dot(_e411, _e412) <= 0f);
    }
    let _e416 = phi_1320_;
    if _e416 {
        return 1f;
    }
    let _e417 = textureDimensions(sceneDepthTexture, 0i);
    size = vec2<f32>(vec2<i32>(_e417));
    let _e421 = unnamed.cameraViewProjection;
    let _e422 = (*p_2);
    origin = (_e421 * vec4<f32>(_e422.x, _e422.y, _e422.z, 1f));
    let _e429 = unnamed.cameraViewProjection;
    let _e430 = (*l);
    let _e431 = reach;
    let _e432 = (_e430 * _e431);
    delta = (_e429 * vec4<f32>(_e432.x, _e432.y, _e432.z, 0f));
    let _e438 = origin;
    let _e439 = delta;
    end = (_e438 + _e439);
    let _e442 = origin[3u];
    let _e443 = (_e442 <= 0f);
    phi_1366_ = _e443;
    if !(_e443) {
        let _e446 = end[3u];
        phi_1366_ = (_e446 <= 0f);
    }
    let _e449 = phi_1366_;
    if _e449 {
        return 1f;
    }
    let _e450 = origin;
    let _e453 = origin[3u];
    screen = (_e450.xy / vec2(_e453));
    let _e456 = end;
    let _e459 = end[3u];
    let _e462 = screen;
    let _e464 = size;
    pixels = length((((_e456.xy / vec2(_e459)) - _e462) * (_e464 * 0.5f)));
    let _e468 = pixels;
    if (_e468 <= 1f) {
        return 1f;
    }
    let _e470 = pixels;
    weight = smoothstep(1f, 4f, _e470);
    let _e472 = (*dpdx_);
    let _e473 = (*dpdy_);
    plane = cross(_e472, _e473);
    let _e475 = plane;
    let _e476 = plane;
    area = dot(_e475, _e476);
    let _e478 = area;
    if (_e478 > 0.00000000000000000001f) {
        let _e480 = plane;
        let _e481 = area;
        local_1 = (_e480 * inverseSqrt(_e481));
    } else {
        let _e484 = (*n);
        local_1 = _e484;
    }
    let _e485 = local_1;
    plane = _e485;
    let _e486 = plane;
    let _e487 = (*l);
    if (dot(_e486, _e487) < 0f) {
        let _e490 = plane;
        plane = -(_e490);
    }
    let _e492 = reach;
    let _e494 = (*dpdx_);
    let _e496 = (*dpdy_);
    clearance = max((0.01f * _e492), (0.1f * min(length(_e494), length(_e496))));
    let _e501 = origin;
    let _e503 = unnamed.cameraViewProjection;
    let _e504 = plane;
    let _e505 = reach;
    let _e507 = (_e504 * (0.02f * _e505));
    start = (_e501 + (_e503 * vec4<f32>(_e507.x, _e507.y, _e507.z, 0f)));
    k = 1i;
    loop {
        let _e514 = k;
        if (_e514 <= 8i) {
            let _e516 = k;
            t = (f32(_e516) / 8f);
            let _e519 = start;
            let _e520 = delta;
            let _e521 = t;
            clip = (_e519 + (_e520 * _e521));
            let _e525 = clip[3u];
            if (_e525 <= 0f) {
                break;
            }
            let _e527 = clip;
            let _e530 = clip[3u];
            ndc = (_e527.xyz / vec3(_e530));
            let _e533 = ndc;
            let _e537 = any((abs(_e533.xy) > vec2<f32>(1f, 1f)));
            phi_1498_ = _e537;
            if !(_e537) {
                let _e540 = ndc[2u];
                phi_1498_ = (_e540 < 0f);
            }
            let _e543 = phi_1498_;
            phi_1505_ = _e543;
            if !(_e543) {
                let _e546 = ndc[2u];
                phi_1505_ = (_e546 > 1f);
            }
            let _e549 = phi_1505_;
            if _e549 {
                break;
            }
            let _e550 = ndc;
            let _e555 = size;
            let _e557 = size;
            let _e564 = size;
            uv = ((floor(clamp((((_e550.xy * 0.5f) + vec2(0.5f)) * _e555), vec2<f32>(0f, 0f), (_e557 - vec2(1f)))) + vec2(0.5f)) / _e564);
            let _e566 = uv;
            center = ((_e566 * 2f) - vec2(1f));
            let _e571 = uv[1u];
            uv[1u] = (1f - _e571);
            let _e574 = uv;
            let _e575 = textureSampleLevel(sceneDepthTexture, sceneDepthSampler, _e574, 0f);
            d = _e575.x;
            let _e577 = d;
            let _e579 = ndc[2u];
            if (_e577 >= _e579) {
                continue;
            }
            let _e581 = uv;
            let _e582 = size;
            let _e584 = gl_FragCoord_1;
            offset = ((_e581 * _e582) - _e584.xy);
            let _e588 = gl_FragCoord_1[2u];
            let _e589 = (*depthSlope);
            let _e590 = offset;
            expected = (_e588 + dot(_e589, _e590));
            let _e593 = d;
            let _e594 = expected;
            let _e598 = offset[0u];
            let _e602 = offset[1u];
            if (abs((_e593 - _e594)) <= (0.0000004f * ((1f + abs(_e598)) + abs(_e602)))) {
                continue;
            }
            let _e608 = unnamed.cameraInverse;
            let _e609 = center;
            let _e610 = d;
            hit = (_e608 * vec4<f32>(_e609.x, _e609.y, _e610, 1f));
            let _e616 = hit[3u];
            let _e617 = hit;
            let _e620 = (_e617.xyz / vec3(_e616));
            hit[0u] = _e620.x;
            hit[1u] = _e620.y;
            hit[2u] = _e620.z;
            let _e627 = hit;
            let _e629 = (*p_2);
            let _e631 = plane;
            let _e633 = clearance;
            if (dot((_e627.xyz - _e629), _e631) <= _e633) {
                continue;
            }
            let _e635 = (*p_2);
            let _e636 = plane;
            let _e638 = (*l);
            let _e639 = t;
            let _e642 = reach;
            q_1 = (_e635 + (((_e636 * 0.02f) + (_e638 * _e639)) * _e642));
            let _e646 = unnamed_1.camera;
            let _e648 = q_1;
            let _e651 = unnamed_1.camera;
            let _e653 = hit;
            gap = (distance(_e646.xyz, _e648) - distance(_e651.xyz, _e653.xyz));
            let _e657 = gap;
            let _e658 = reach;
            let _e661 = gap;
            let _e662 = reach;
            if ((_e657 > (0.01f * _e658)) && (_e661 < _e662)) {
                let _e665 = k;
                let _e669 = weight;
                return mix(1f, (f32((_e665 - 1i)) / 8f), _e669);
            }
            continue;
        } else {
            break;
        }
        continuing {
            let _e671 = k;
            k = (_e671 + 1i);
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

    let _e433 = (*i);
    let _e436 = unnamed.cascadeTexels[_e433];
    texel = _e436;
    let _e439 = unnamed.cascadeView[3u];
    count = _e439;
    let _e440 = textureDimensions(shadowMapTexture, 0i);
    size_1 = f32(vec2<i32>(_e440).y);
    let _e446 = unnamed.cascadeSettings[1u];
    let _e447 = texel;
    let _e448 = size_1;
    let _e451 = size_1;
    radius = max((_e446 / (_e447 * _e448)), (1.5f / _e451));
    let _e454 = (*i);
    let _e457 = unnamed.cascadeMatrices[_e454];
    m = _e457;
    let _e458 = m;
    let _e459 = (*p_3);
    let _e460 = (*n_1);
    let _e461 = texel;
    let _e464 = (_e459 + (_e460 * (1.4f * _e461)));
    c_1 = (_e458 * vec4<f32>(_e464.x, _e464.y, _e464.z, 1f));
    let _e470 = m;
    let _e471 = (*dpdx_1);
    ex = (_e470 * vec4<f32>(_e471.x, _e471.y, _e471.z, 0f)).xyz;
    let _e478 = m;
    let _e479 = (*dpdy_1);
    ey = (_e478 * vec4<f32>(_e479.x, _e479.y, _e479.z, 0f)).xyz;
    let _e486 = ex;
    ux = (_e486.xy * 0.5f);
    let _e489 = ey;
    uy = (_e489.xy * 0.5f);
    let _e492 = c_1;
    uv_1 = ((_e492.xy * 0.5f) + vec2(0.5f));
    let _e498 = uv_1[1u];
    uv_1[1u] = (1f - _e498);
    let _e502 = ux[1u];
    ux[1u] = -(_e502);
    let _e506 = uy[1u];
    uy[1u] = -(_e506);
    let _e510 = ux[0u];
    let _e512 = uy[1u];
    let _e515 = ux[1u];
    let _e517 = uy[0u];
    det = ((_e510 * _e512) - (_e515 * _e517));
    let _e520 = det;
    if (abs(_e520) > 0.00000000000001f) {
        let _e524 = ex[2u];
        let _e526 = uy[1u];
        let _e529 = ey[2u];
        let _e531 = ux[1u];
        let _e535 = ey[2u];
        let _e537 = ux[0u];
        let _e540 = ex[2u];
        let _e542 = uy[0u];
        let _e546 = det;
        local_2 = (vec2<f32>(((_e524 * _e526) - (_e529 * _e531)), ((_e535 * _e537) - (_e540 * _e542))) / vec2(_e546));
    } else {
        local_2 = vec2<f32>(0f, 0f);
    }
    let _e549 = local_2;
    slope = _e549;
    let _e550 = radius;
    let _e552 = texel;
    let _e554 = size_1;
    let _e556 = (*i);
    let _e559 = unnamed.cascadeDepths[_e556];
    limit = ((((4f * _e550) * _e552) * _e554) / _e559);
    let _e562 = c_1[2u];
    let _e563 = texel;
    let _e565 = (*i);
    let _e568 = unnamed.cascadeDepths[_e565];
    let _e571 = slope;
    let _e573 = size_1;
    let _e575 = limit;
    z = ((_e562 - ((0.6f * _e563) / _e568)) - min((length(_e571) / _e573), _e575));
    let _e578 = size_1;
    lo = vec2((0.5f / _e578));
    let _e581 = lo;
    hi = (vec2<f32>(1f, 1f) - _e581);
    v = 0f;
    let _e583 = radius;
    offset_1 = (vec2<f32>(-0.326f, -0.406f) * _e583);
    let _e585 = uv_1;
    let _e586 = offset_1;
    let _e588 = lo;
    let _e589 = hi;
    q_2 = clamp((_e585 + _e586), _e588, _e589);
    let _e591 = z;
    let _e592 = slope;
    let _e593 = offset_1;
    let _e595 = limit;
    let _e597 = limit;
    plane_1 = (_e591 + clamp(dot(_e592, _e593), -(_e595), _e597));
    let _e600 = plane_1;
    let _e601 = (*i);
    let _e604 = q_2[0u];
    let _e606 = count;
    let _e609 = q_2[1u];
    let _e611 = textureSampleLevel(shadowMapTexture, shadowMapSampler, vec2<f32>(((f32(_e601) + _e604) / _e606), _e609), 0f);
    let _e614 = v;
    v = (_e614 + step(_e600, _e611.x));
    let _e616 = radius;
    offset_2 = (vec2<f32>(-0.84f, -0.074f) * _e616);
    let _e618 = uv_1;
    let _e619 = offset_2;
    let _e621 = lo;
    let _e622 = hi;
    q_3 = clamp((_e618 + _e619), _e621, _e622);
    let _e624 = z;
    let _e625 = slope;
    let _e626 = offset_2;
    let _e628 = limit;
    let _e630 = limit;
    plane_2 = (_e624 + clamp(dot(_e625, _e626), -(_e628), _e630));
    let _e633 = plane_2;
    let _e634 = (*i);
    let _e637 = q_3[0u];
    let _e639 = count;
    let _e642 = q_3[1u];
    let _e644 = textureSampleLevel(shadowMapTexture, shadowMapSampler, vec2<f32>(((f32(_e634) + _e637) / _e639), _e642), 0f);
    let _e647 = v;
    v = (_e647 + step(_e633, _e644.x));
    let _e649 = radius;
    offset_3 = (vec2<f32>(-0.696f, 0.457f) * _e649);
    let _e651 = uv_1;
    let _e652 = offset_3;
    let _e654 = lo;
    let _e655 = hi;
    q_4 = clamp((_e651 + _e652), _e654, _e655);
    let _e657 = z;
    let _e658 = slope;
    let _e659 = offset_3;
    let _e661 = limit;
    let _e663 = limit;
    plane_3 = (_e657 + clamp(dot(_e658, _e659), -(_e661), _e663));
    let _e666 = plane_3;
    let _e667 = (*i);
    let _e670 = q_4[0u];
    let _e672 = count;
    let _e675 = q_4[1u];
    let _e677 = textureSampleLevel(shadowMapTexture, shadowMapSampler, vec2<f32>(((f32(_e667) + _e670) / _e672), _e675), 0f);
    let _e680 = v;
    v = (_e680 + step(_e666, _e677.x));
    let _e682 = radius;
    offset_4 = (vec2<f32>(-0.203f, 0.621f) * _e682);
    let _e684 = uv_1;
    let _e685 = offset_4;
    let _e687 = lo;
    let _e688 = hi;
    q_5 = clamp((_e684 + _e685), _e687, _e688);
    let _e690 = z;
    let _e691 = slope;
    let _e692 = offset_4;
    let _e694 = limit;
    let _e696 = limit;
    plane_4 = (_e690 + clamp(dot(_e691, _e692), -(_e694), _e696));
    let _e699 = plane_4;
    let _e700 = (*i);
    let _e703 = q_5[0u];
    let _e705 = count;
    let _e708 = q_5[1u];
    let _e710 = textureSampleLevel(shadowMapTexture, shadowMapSampler, vec2<f32>(((f32(_e700) + _e703) / _e705), _e708), 0f);
    let _e713 = v;
    v = (_e713 + step(_e699, _e710.x));
    let _e715 = radius;
    offset_5 = (vec2<f32>(0.962f, -0.195f) * _e715);
    let _e717 = uv_1;
    let _e718 = offset_5;
    let _e720 = lo;
    let _e721 = hi;
    q_6 = clamp((_e717 + _e718), _e720, _e721);
    let _e723 = z;
    let _e724 = slope;
    let _e725 = offset_5;
    let _e727 = limit;
    let _e729 = limit;
    plane_5 = (_e723 + clamp(dot(_e724, _e725), -(_e727), _e729));
    let _e732 = plane_5;
    let _e733 = (*i);
    let _e736 = q_6[0u];
    let _e738 = count;
    let _e741 = q_6[1u];
    let _e743 = textureSampleLevel(shadowMapTexture, shadowMapSampler, vec2<f32>(((f32(_e733) + _e736) / _e738), _e741), 0f);
    let _e746 = v;
    v = (_e746 + step(_e732, _e743.x));
    let _e748 = radius;
    offset_6 = (vec2<f32>(0.473f, -0.48f) * _e748);
    let _e750 = uv_1;
    let _e751 = offset_6;
    let _e753 = lo;
    let _e754 = hi;
    q_7 = clamp((_e750 + _e751), _e753, _e754);
    let _e756 = z;
    let _e757 = slope;
    let _e758 = offset_6;
    let _e760 = limit;
    let _e762 = limit;
    plane_6 = (_e756 + clamp(dot(_e757, _e758), -(_e760), _e762));
    let _e765 = plane_6;
    let _e766 = (*i);
    let _e769 = q_7[0u];
    let _e771 = count;
    let _e774 = q_7[1u];
    let _e776 = textureSampleLevel(shadowMapTexture, shadowMapSampler, vec2<f32>(((f32(_e766) + _e769) / _e771), _e774), 0f);
    let _e779 = v;
    v = (_e779 + step(_e765, _e776.x));
    let _e781 = radius;
    offset_7 = (vec2<f32>(0.519f, 0.767f) * _e781);
    let _e783 = uv_1;
    let _e784 = offset_7;
    let _e786 = lo;
    let _e787 = hi;
    q_8 = clamp((_e783 + _e784), _e786, _e787);
    let _e789 = z;
    let _e790 = slope;
    let _e791 = offset_7;
    let _e793 = limit;
    let _e795 = limit;
    plane_7 = (_e789 + clamp(dot(_e790, _e791), -(_e793), _e795));
    let _e798 = plane_7;
    let _e799 = (*i);
    let _e802 = q_8[0u];
    let _e804 = count;
    let _e807 = q_8[1u];
    let _e809 = textureSampleLevel(shadowMapTexture, shadowMapSampler, vec2<f32>(((f32(_e799) + _e802) / _e804), _e807), 0f);
    let _e812 = v;
    v = (_e812 + step(_e798, _e809.x));
    let _e814 = radius;
    offset_8 = (vec2<f32>(0.185f, -0.893f) * _e814);
    let _e816 = uv_1;
    let _e817 = offset_8;
    let _e819 = lo;
    let _e820 = hi;
    q_9 = clamp((_e816 + _e817), _e819, _e820);
    let _e822 = z;
    let _e823 = slope;
    let _e824 = offset_8;
    let _e826 = limit;
    let _e828 = limit;
    plane_8 = (_e822 + clamp(dot(_e823, _e824), -(_e826), _e828));
    let _e831 = plane_8;
    let _e832 = (*i);
    let _e835 = q_9[0u];
    let _e837 = count;
    let _e840 = q_9[1u];
    let _e842 = textureSampleLevel(shadowMapTexture, shadowMapSampler, vec2<f32>(((f32(_e832) + _e835) / _e837), _e840), 0f);
    let _e845 = v;
    v = (_e845 + step(_e831, _e842.x));
    let _e847 = radius;
    offset_9 = (vec2<f32>(0.507f, 0.064f) * _e847);
    let _e849 = uv_1;
    let _e850 = offset_9;
    let _e852 = lo;
    let _e853 = hi;
    q_10 = clamp((_e849 + _e850), _e852, _e853);
    let _e855 = z;
    let _e856 = slope;
    let _e857 = offset_9;
    let _e859 = limit;
    let _e861 = limit;
    plane_9 = (_e855 + clamp(dot(_e856, _e857), -(_e859), _e861));
    let _e864 = plane_9;
    let _e865 = (*i);
    let _e868 = q_10[0u];
    let _e870 = count;
    let _e873 = q_10[1u];
    let _e875 = textureSampleLevel(shadowMapTexture, shadowMapSampler, vec2<f32>(((f32(_e865) + _e868) / _e870), _e873), 0f);
    let _e878 = v;
    v = (_e878 + step(_e864, _e875.x));
    let _e880 = radius;
    offset_10 = (vec2<f32>(0.896f, 0.412f) * _e880);
    let _e882 = uv_1;
    let _e883 = offset_10;
    let _e885 = lo;
    let _e886 = hi;
    q_11 = clamp((_e882 + _e883), _e885, _e886);
    let _e888 = z;
    let _e889 = slope;
    let _e890 = offset_10;
    let _e892 = limit;
    let _e894 = limit;
    plane_10 = (_e888 + clamp(dot(_e889, _e890), -(_e892), _e894));
    let _e897 = plane_10;
    let _e898 = (*i);
    let _e901 = q_11[0u];
    let _e903 = count;
    let _e906 = q_11[1u];
    let _e908 = textureSampleLevel(shadowMapTexture, shadowMapSampler, vec2<f32>(((f32(_e898) + _e901) / _e903), _e906), 0f);
    let _e911 = v;
    v = (_e911 + step(_e897, _e908.x));
    let _e913 = radius;
    offset_11 = (vec2<f32>(-0.322f, -0.933f) * _e913);
    let _e915 = uv_1;
    let _e916 = offset_11;
    let _e918 = lo;
    let _e919 = hi;
    q_12 = clamp((_e915 + _e916), _e918, _e919);
    let _e921 = z;
    let _e922 = slope;
    let _e923 = offset_11;
    let _e925 = limit;
    let _e927 = limit;
    plane_11 = (_e921 + clamp(dot(_e922, _e923), -(_e925), _e927));
    let _e930 = plane_11;
    let _e931 = (*i);
    let _e934 = q_12[0u];
    let _e936 = count;
    let _e939 = q_12[1u];
    let _e941 = textureSampleLevel(shadowMapTexture, shadowMapSampler, vec2<f32>(((f32(_e931) + _e934) / _e936), _e939), 0f);
    let _e944 = v;
    v = (_e944 + step(_e930, _e941.x));
    let _e946 = radius;
    offset_12 = (vec2<f32>(-0.792f, -0.598f) * _e946);
    let _e948 = uv_1;
    let _e949 = offset_12;
    let _e951 = lo;
    let _e952 = hi;
    q_13 = clamp((_e948 + _e949), _e951, _e952);
    let _e954 = z;
    let _e955 = slope;
    let _e956 = offset_12;
    let _e958 = limit;
    let _e960 = limit;
    plane_12 = (_e954 + clamp(dot(_e955, _e956), -(_e958), _e960));
    let _e963 = plane_12;
    let _e964 = (*i);
    let _e967 = q_13[0u];
    let _e969 = count;
    let _e972 = q_13[1u];
    let _e974 = textureSampleLevel(shadowMapTexture, shadowMapSampler, vec2<f32>(((f32(_e964) + _e967) / _e969), _e972), 0f);
    let _e977 = v;
    v = (_e977 + step(_e963, _e974.x));
    let _e979 = v;
    return (_e979 / 12f);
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

    let _e397 = (*p_4);
    let _e399 = unnamed_1.camera;
    let _e403 = unnamed.cascadeView;
    depth = dot((_e397 - _e399.xyz), _e403.xyz);
    let _e408 = unnamed.cascadeView[3u];
    count_1 = i32(_e408);
    let _e412 = unnamed.cascadeSettings[3u];
    previous = _e412;
    i_1 = 0i;
    loop {
        let _e413 = i_1;
        if (_e413 < 4i) {
            let _e415 = i_1;
            let _e416 = count_1;
            if (_e415 >= _e416) {
                break;
            }
            let _e418 = i_1;
            let _e421 = unnamed.cascadeSplits[_e418];
            split = _e421;
            let _e422 = depth;
            let _e423 = split;
            if (_e422 <= _e423) {
                let _e425 = i_1;
                param_4 = _e425;
                let _e426 = (*p_4);
                param_5 = _e426;
                let _e427 = (*n_2);
                param_6 = _e427;
                let _e428 = (*dpdx_2);
                param_7 = _e428;
                let _e429 = (*dpdy_2);
                param_8 = _e429;
                let _e430 = cascadeVisibility_u0028_i1_u003b_vf3_u003b_vf3_u003b_vf3_u003b_vf3_u003b((&param_4), (&param_5), (&param_6), (&param_7), (&param_8));
                v_1 = _e430;
                let _e431 = split;
                let _e432 = previous;
                let _e436 = unnamed.cascadeSettings[0u];
                band = ((_e431 - _e432) * _e436);
                let _e438 = band;
                if (_e438 > 0f) {
                    let _e440 = split;
                    let _e441 = band;
                    let _e443 = split;
                    let _e444 = depth;
                    local_3 = smoothstep((_e440 - _e441), _e443, _e444);
                } else {
                    local_3 = 0f;
                }
                let _e446 = local_3;
                f_1 = _e446;
                let _e447 = f_1;
                if (_e447 > 0f) {
                    let _e449 = v_1;
                    let _e450 = i_1;
                    let _e452 = count_1;
                    if ((_e450 + 1i) < _e452) {
                        let _e454 = i_1;
                        param_9 = (_e454 + 1i);
                        let _e456 = (*p_4);
                        param_10 = _e456;
                        let _e457 = (*n_2);
                        param_11 = _e457;
                        let _e458 = (*dpdx_2);
                        param_12 = _e458;
                        let _e459 = (*dpdy_2);
                        param_13 = _e459;
                        let _e460 = cascadeVisibility_u0028_i1_u003b_vf3_u003b_vf3_u003b_vf3_u003b_vf3_u003b((&param_9), (&param_10), (&param_11), (&param_12), (&param_13));
                        local_4 = _e460;
                    } else {
                        local_4 = 1f;
                    }
                    let _e461 = local_4;
                    let _e462 = f_1;
                    v_1 = mix(_e449, _e461, _e462);
                }
                let _e464 = v_1;
                return _e464;
            }
            let _e465 = split;
            previous = _e465;
            continue;
        } else {
            break;
        }
        continuing {
            let _e466 = i_1;
            i_1 = (_e466 + 1i);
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
    var phi_367_: bool;
    var phi_374_: bool;

    let _e381 = (*p_5);
    let _e383 = (*p_5);
    edge = min(_e381.xy, (vec2(1f) - _e383.xy));
    let _e389 = edge[0u];
    let _e391 = edge[1u];
    fade = smoothstep(0f, 0.065f, min(_e389, _e391));
    let _e394 = fade;
    let _e395 = (_e394 == 0f);
    phi_367_ = _e395;
    if !(_e395) {
        let _e398 = (*p_5)[2u];
        phi_367_ = (_e398 < 0f);
    }
    let _e401 = phi_367_;
    phi_374_ = _e401;
    if !(_e401) {
        let _e404 = (*p_5)[2u];
        phi_374_ = (_e404 > 1f);
    }
    let _e407 = phi_374_;
    if _e407 {
        return 1f;
    }
    let _e408 = textureDimensions(shadowMapTexture, 0i);
    d_1 = (vec2(0.78f) / vec2<f32>(vec2<i32>(_e408)));
    let _e414 = (*p_5)[2u];
    z_1 = (_e414 - 0.00024f);
    let _e416 = z_1;
    let _e417 = (*p_5);
    let _e419 = textureSample(shadowMapTexture, shadowMapSampler, _e417.xy);
    v_2 = step(_e416, _e419.x);
    let _e422 = d_1;
    a_1 = (_e422 * vec2<f32>(0.53f, 1.23f));
    let _e424 = d_1;
    b = (_e424 * vec2<f32>(1.23f, -0.53f));
    let _e426 = z_1;
    let _e427 = (*p_5);
    let _e429 = a_1;
    let _e431 = textureSample(shadowMapTexture, shadowMapSampler, (_e427.xy + _e429));
    let _e434 = z_1;
    let _e435 = (*p_5);
    let _e437 = a_1;
    let _e439 = textureSample(shadowMapTexture, shadowMapSampler, (_e435.xy - _e437));
    let _e443 = v_2;
    v_2 = (_e443 + (step(_e426, _e431.x) + step(_e434, _e439.x)));
    let _e445 = z_1;
    let _e446 = (*p_5);
    let _e448 = b;
    let _e450 = textureSample(shadowMapTexture, shadowMapSampler, (_e446.xy + _e448));
    let _e453 = z_1;
    let _e454 = (*p_5);
    let _e456 = b;
    let _e458 = textureSample(shadowMapTexture, shadowMapSampler, (_e454.xy - _e456));
    let _e462 = v_2;
    v_2 = (_e462 + (step(_e445, _e450.x) + step(_e453, _e458.x)));
    let _e464 = v_2;
    let _e466 = fade;
    return mix(1f, (_e464 * 0.2f), _e466);
}

fn cloudCover_u0028_vf2_u003b_f1_u003b_vf4_u003b_vf4_u003b(xz: ptr<function, vec2<f32>>, time: ptr<function, f32>, layer: ptr<function, vec4<f32>>, motion: ptr<function, vec4<f32>>) -> f32 {
    var p_6: vec2<f32>;
    var n_3: f32;
    var param_14: vec2<f32>;
    var param_15: vec2<f32>;
    var param_16: vec2<f32>;

    let _e382 = (*xz);
    let _e383 = (*motion);
    let _e385 = (*time);
    let _e389 = (*motion)[2u];
    p_6 = ((_e382 - (_e383.xy * _e385)) / vec2(_e389));
    let _e392 = p_6;
    param_14 = _e392;
    let _e393 = noise2_u0028_vf2_u003b((&param_14));
    let _e395 = p_6;
    param_15 = ((_e395 * 2.03f) + vec2(7.1f));
    let _e399 = noise2_u0028_vf2_u003b((&param_15));
    let _e402 = p_6;
    param_16 = ((_e402 * 4.11f) + vec2(2.3f));
    let _e406 = noise2_u0028_vf2_u003b((&param_16));
    n_3 = (((0.5f * _e393) + (0.3f * _e399)) + (0.2f * _e406));
    let _e410 = (*layer)[2u];
    let _e414 = (*layer)[2u];
    let _e417 = n_3;
    return smoothstep(((1f - _e410) - 0.12f), ((1f - _e414) + 0.12f), _e417);
}

fn cloudShadow_u0028_vf3_u003b_vf3_u003b_f1_u003b_vf4_u003b_vf4_u003b(p_7: ptr<function, vec3<f32>>, l_1: ptr<function, vec3<f32>>, time_1: ptr<function, f32>, layer_1: ptr<function, vec4<f32>>, motion_1: ptr<function, vec4<f32>>) -> f32 {
    var t_1: f32;
    var depth_1: f32;
    var param_17: vec2<f32>;
    var param_18: f32;
    var param_19: vec4<f32>;
    var param_20: vec4<f32>;
    var phi_1808_: bool;
    var phi_1815_: bool;
    var phi_1822_: bool;

    phi_1808_ = NO_CLOUD_SHADOWS;
    if !(NO_CLOUD_SHADOWS) {
        let _e386 = (*layer_1)[1u];
        phi_1808_ = (_e386 <= 0f);
    }
    let _e389 = phi_1808_;
    phi_1815_ = _e389;
    if !(_e389) {
        let _e392 = (*motion_1)[3u];
        phi_1815_ = (_e392 <= 0f);
    }
    let _e395 = phi_1815_;
    phi_1822_ = _e395;
    if !(_e395) {
        let _e398 = (*l_1)[1u];
        phi_1822_ = (_e398 <= 0.01f);
    }
    let _e401 = phi_1822_;
    if _e401 {
        return 1f;
    }
    let _e403 = (*layer_1)[0u];
    let _e405 = (*layer_1)[1u];
    let _e409 = (*p_7)[1u];
    let _e412 = (*l_1)[1u];
    t_1 = (((_e403 + (0.5f * _e405)) - _e409) / _e412);
    let _e414 = t_1;
    if (_e414 <= 0f) {
        return 1f;
    }
    let _e416 = (*p_7);
    let _e418 = (*l_1);
    let _e420 = t_1;
    param_17 = (_e416.xz + (_e418.xz * _e420));
    let _e423 = (*time_1);
    param_18 = _e423;
    let _e424 = (*layer_1);
    param_19 = _e424;
    let _e425 = (*motion_1);
    param_20 = _e425;
    let _e426 = cloudCover_u0028_vf2_u003b_f1_u003b_vf4_u003b_vf4_u003b((&param_17), (&param_18), (&param_19), (&param_20));
    let _e428 = (*layer_1)[3u];
    let _e431 = (*layer_1)[1u];
    let _e435 = (*l_1)[1u];
    depth_1 = ((((_e426 * _e428) * _e431) * 0.6f) / _e435);
    let _e437 = depth_1;
    let _e441 = (*motion_1)[3u];
    return mix(1f, exp(-(_e437)), _e441);
}

fn unitOr_u0028_vf3_u003b_vf3_u003b(v_3: ptr<function, vec3<f32>>, fallback: ptr<function, vec3<f32>>) -> vec3<f32> {
    var length2_: f32;
    var local_5: vec3<f32>;

    let _e377 = (*v_3);
    let _e378 = (*v_3);
    length2_ = dot(_e377, _e378);
    let _e380 = length2_;
    if (_e380 > 0.00000000000000000001f) {
        let _e382 = (*v_3);
        let _e383 = length2_;
        local_5 = (_e382 * inverseSqrt(_e383));
    } else {
        let _e386 = (*fallback);
        local_5 = _e386;
    }
    let _e387 = local_5;
    return _e387;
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
    var phi_1928_: bool;

    let _e401 = unnamed_1.sun;
    param_21 = _e401.xyz;
    param_22 = vec3<f32>(0f, 0f, 0f);
    let _e403 = unitOr_u0028_vf3_u003b_vf3_u003b((&param_21), (&param_22));
    l_2 = _e403;
    let _e404 = world_1;
    param_23 = _e404;
    let _e405 = l_2;
    param_24 = _e405;
    let _e408 = unnamed_1.camera[3u];
    param_25 = _e408;
    let _e410 = unnamed.cloudLayer;
    param_26 = _e410;
    let _e412 = unnamed.cloudMotion;
    param_27 = _e412;
    let _e413 = cloudShadow_u0028_vf3_u003b_vf3_u003b_f1_u003b_vf4_u003b_vf4_u003b((&param_23), (&param_24), (&param_25), (&param_26), (&param_27));
    clouds = _e413;
    phi_1928_ = NO_CASCADES;
    if !(NO_CASCADES) {
        let _e417 = unnamed.cascadeView[3u];
        phi_1928_ = (_e417 < 0.5f);
    }
    let _e420 = phi_1928_;
    if _e420 {
        let _e422 = unnamed_1.drawLightProjection;
        let _e423 = world_1;
        let _e424 = surfaceNormal_1;
        let _e426 = (_e423 + (_e424 * 0.022f));
        shadowCoord = (_e422 * vec4<f32>(_e426.x, _e426.y, _e426.z, 1f)).xyz;
        let _e433 = shadowCoord;
        let _e437 = ((_e433.xy * vec2<f32>(0.5f, -0.5f)) + vec2(0.5f));
        shadowCoord[0u] = _e437.x;
        shadowCoord[1u] = _e437.y;
        let _e442 = shadowCoord;
        param_28 = _e442;
        let _e443 = visibility_u0028_vf3_u003b((&param_28));
        let _e444 = clouds;
        return (_e443 * _e444);
    }
    let _e446 = (*n_4);
    let _e447 = l_2;
    if (dot(_e446, _e447) < 0f) {
        let _e450 = (*n_4);
        local_6 = -(_e450);
    } else {
        let _e452 = (*n_4);
        local_6 = _e452;
    }
    let _e453 = local_6;
    b_1 = _e453;
    let _e454 = world_1;
    param_29 = _e454;
    let _e455 = b_1;
    param_30 = _e455;
    let _e456 = (*dpdx_3);
    param_31 = _e456;
    let _e457 = (*dpdy_3);
    param_32 = _e457;
    let _e458 = cascadedVisibility_u0028_vf3_u003b_vf3_u003b_vf3_u003b_vf3_u003b((&param_29), (&param_30), (&param_31), (&param_32));
    let _e459 = world_1;
    param_33 = _e459;
    let _e460 = b_1;
    param_34 = _e460;
    let _e461 = l_2;
    param_35 = _e461;
    let _e462 = (*dpdx_3);
    param_36 = _e462;
    let _e463 = (*dpdy_3);
    param_37 = _e463;
    let _e464 = (*depthSlope_1);
    param_38 = _e464;
    let _e465 = contactShadow_u0028_vf3_u003b_vf3_u003b_vf3_u003b_vf3_u003b_vf3_u003b_vf2_u003b((&param_33), (&param_34), (&param_35), (&param_36), (&param_37), (&param_38));
    let _e467 = clouds;
    return ((_e458 * _e465) * _e467);
}

fn debugDraw_u0028_() -> i32 {
    let _e374 = surfaceMode[2u];
    return i32(_e374);
}

fn linearToSrgb_u0028_vf3_u003b(c_2: ptr<function, vec3<f32>>) -> vec3<f32> {
    let _e374 = (*c_2);
    (*c_2) = clamp(_e374, vec3(0f), vec3(1f));
    let _e378 = (*c_2);
    let _e383 = (*c_2);
    let _e385 = (*c_2);
    return select(((pow(_e378, vec3<f32>(0.41666666f, 0.41666666f, 0.41666666f)) * 1.055f) - vec3(0.055f)), (_e383 * 12.92f), (_e385 <= vec3<f32>(0.0031308f, 0.0031308f, 0.0031308f)));
}

fn debugPixel_u0028_i1_u003b_vf3_u003b_vf3_u003b_f1_u003b_vf3_u003b_vf3_u003b_vf3_u003b_f1_u003b(view: ptr<function, i32>, base: ptr<function, vec3<f32>>, n_5: ptr<function, vec3<f32>>, roughness: ptr<function, f32>, direct: ptr<function, vec3<f32>>, indirect: ptr<function, vec3<f32>>, reflection: ptr<function, vec3<f32>>, shadow: ptr<function, f32>) -> vec4<f32> {
    var c_3: vec3<f32>;
    var param_39: vec3<f32>;
    var id: u32;
    var param_40: vec3<f32>;
    var param_41: vec3<f32>;
    var param_42: vec3<f32>;

    c_3 = vec3<f32>(0f, 0f, 0f);
    let _e387 = (*view);
    if (_e387 == 1i) {
        let _e389 = (*base);
        param_39 = _e389;
        let _e390 = linearToSrgb_u0028_vf3_u003b((&param_39));
        c_3 = _e390;
    } else {
        let _e391 = (*view);
        if (_e391 == 2i) {
            let _e393 = (*n_5);
            c_3 = clamp(((_e393 * 0.5f) + vec3(0.5f)), vec3(0f), vec3(1f));
        } else {
            let _e400 = (*view);
            if (_e400 == 3i) {
                let _e402 = (*roughness);
                c_3 = vec3(_e402);
            } else {
                let _e404 = (*view);
                if (_e404 == 4i) {
                    let _e406 = world_1;
                    let _e408 = unnamed_1.camera;
                    c_3 = vec3(clamp((1f - (log2((1f + distance(_e406, _e408.xyz))) / 10.001409f)), 0f, 1f));
                } else {
                    let _e417 = (*view);
                    if (_e417 == 5i) {
                        let _e419 = debugDraw_u0028_();
                        id = ((bitcast<u32>((_e419 + 1i)) * 10368889u) & 16777215u);
                        let _e424 = id;
                        let _e428 = id;
                        let _e433 = id;
                        c_3 = (vec3<f32>(f32((_e424 >> u32(16i))), f32(((_e428 >> u32(8i)) & 255u)), f32((_e433 & 255u))) / vec3(255f));
                    } else {
                        let _e439 = (*view);
                        if (_e439 == 6i) {
                            let _e441 = (*direct);
                            param_40 = _e441;
                            let _e442 = linearToSrgb_u0028_vf3_u003b((&param_40));
                            c_3 = _e442;
                        } else {
                            let _e443 = (*view);
                            if (_e443 == 7i) {
                                let _e445 = (*indirect);
                                param_41 = _e445;
                                let _e446 = linearToSrgb_u0028_vf3_u003b((&param_41));
                                c_3 = _e446;
                            } else {
                                let _e447 = (*view);
                                if (_e447 == 8i) {
                                    let _e449 = (*reflection);
                                    param_42 = _e449;
                                    let _e450 = linearToSrgb_u0028_vf3_u003b((&param_42));
                                    c_3 = _e450;
                                } else {
                                    let _e451 = (*view);
                                    if (_e451 == 9i) {
                                        let _e453 = (*shadow);
                                        c_3 = vec3(_e453);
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
    let _e455 = c_3;
    return vec4<f32>(_e455.x, _e455.y, _e455.z, 1f);
}

fn grade_u0028_vf3_u003b_vf2_u003b(c_4: ptr<function, vec3<f32>>, ndc_1: ptr<function, vec2<f32>>) -> vec3<f32> {
    var toe: vec3<f32>;

    let _e378 = unnamed_1.sun[3u];
    let _e379 = (*c_4);
    (*c_4) = (_e379 * _e378);
    let _e381 = (*c_4);
    toe = max(vec3<f32>(0f, 0f, 0f), (_e381 - vec3(0.68f)));
    let _e385 = (*c_4);
    let _e387 = toe;
    let _e389 = toe;
    (*c_4) = (min(_e385, vec3<f32>(0.68f, 0.68f, 0.68f)) + ((_e387 * 0.34f) / (_e389 + vec3(0.34f))));
    let _e394 = (*c_4);
    (*c_4) = (((_e394 - vec3(0.43f)) * 1.105f) + vec3(0.43f));
    let _e400 = (*c_4);
    let _e403 = (*c_4);
    (*c_4) = mix(vec3(dot(_e400, vec3<f32>(0.24f, 0.67f, 0.09f))), _e403, vec3(1.11f));
    let _e407 = (*c_4)[2u];
    let _e411 = (*c_4);
    (*c_4) = (_e411 + (vec3<f32>(0.012f, 0.021f, 0.046f) * (1f - smoothstep(0f, 0.52f, _e407))));
    let _e413 = (*c_4);
    let _e414 = (*ndc_1);
    let _e415 = (*ndc_1);
    return (_e413 * (1f - (0.105f * dot(_e414, _e415))));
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

    let _e386 = (*dir)[1u];
    up = max(_e386, 0f);
    let _e389 = unnamed_1.fog;
    let _e391 = up;
    c_5 = mix(_e389.xyz, vec3<f32>(0.23f, 0.53f, 0.74f), vec3(smoothstep(0f, 0.54f, _e391)));
    let _e395 = c_5;
    let _e396 = up;
    c_5 = mix(_e395, vec3<f32>(0.105f, 0.275f, 0.52f), vec3(smoothstep(0.46f, 1f, _e396)));
    let _e400 = (*light_2);
    halo = pow(_e400, 9f);
    let _e402 = halo;
    let _e404 = c_5;
    c_5 = (_e404 + (vec3<f32>(0.39f, 0.205f, 0.035f) * _e402));
    let _e406 = (*dir);
    let _e408 = up;
    let _e414 = unnamed_1.camera[3u];
    st = ((_e406.xz * (1.65f / (_e408 + 0.085f))) + vec2<f32>((_e414 * 0.009f), 0f));
    let _e418 = st;
    param_43 = _e418;
    let _e419 = noise2_u0028_vf2_u003b((&param_43));
    let _e421 = st;
    param_44 = (_e421 * 2.15f);
    let _e423 = noise2_u0028_vf2_u003b((&param_44));
    let _e426 = st;
    param_45 = (_e426 * 5.2f);
    let _e428 = noise2_u0028_vf2_u003b((&param_45));
    cloud = (((0.55f * _e419) + (0.29f * _e423)) + (0.16f * _e428));
    let _e431 = cloud;
    let _e433 = up;
    cover = (smoothstep(0.48f, 0.72f, _e431) * smoothstep(0.015f, 0.19f, _e433));
    let _e436 = cloud;
    cloudTint = mix(vec3<f32>(1f, 0.904f, 0.766f), vec3<f32>(0.606f, 0.655f, 0.733f), vec3(smoothstep(0.54f, 0.75f, _e436)));
    let _e440 = c_5;
    let _e441 = cloudTint;
    let _e442 = halo;
    let _e445 = cover;
    c_5 = mix(_e440, (_e441 + (vec3<f32>(0.28f, 0.152f, 0.025f) * _e442)), vec3((_e445 * 0.85f)));
    let _e449 = (*light_2);
    let _e452 = (*light_2);
    let _e457 = c_5;
    c_5 = (_e457 + (vec3<f32>(1f, 0.725f, 0.386f) * ((pow(_e449, 74f) * 0.55f) + (0.62f * pow(_e452, 580f)))));
    let _e459 = c_5;
    let _e460 = (*light_2);
    return (_e459 + (vec3<f32>(2f, 2f, 2f) * smoothstep(0.99965f, 0.99978f, _e460)));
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

    let _e382 = screenPosition[3u];
    reach_1 = _e382;
    let _e383 = reach_1;
    if (_e383 <= 0f) {
        return 1f;
    }
    let _e385 = screenPosition;
    let _e388 = screenPosition[2u];
    ndc_2 = (_e385.xy / vec2(_e388));
    let _e391 = ndc_2;
    uv_2 = ((_e391 * 0.5f) + vec2(0.5f));
    let _e396 = uv_2[1u];
    uv_2[1u] = (1f - _e396);
    let _e399 = uv_2;
    let _e400 = textureSampleLevel(sceneDepthTexture, sceneDepthSampler, _e399, 0f);
    d_2 = _e400.x;
    let _e402 = d_2;
    if (_e402 >= 0.9999998f) {
        return 1f;
    }
    let _e405 = unnamed.cameraInverse;
    let _e406 = ndc_2;
    let _e407 = d_2;
    hit_1 = (_e405 * vec4<f32>(_e406.x, _e406.y, _e407, 1f));
    let _e413 = hit_1[3u];
    let _e414 = hit_1;
    let _e417 = (_e414.xyz / vec3(_e413));
    hit_1[0u] = _e417.x;
    hit_1[1u] = _e417.y;
    hit_1[2u] = _e417.z;
    let _e424 = hit_1;
    let _e426 = world_1;
    behind = (_e424.xyz - _e426);
    let _e428 = behind;
    let _e429 = world_1;
    let _e431 = unnamed_1.camera;
    if (dot(_e428, (_e429 - _e431.xyz)) > 0f) {
        let _e436 = behind;
        local_7 = length(_e436);
    } else {
        local_7 = 0f;
    }
    let _e438 = local_7;
    gap_1 = _e438;
    let _e439 = reach_1;
    let _e440 = gap_1;
    return smoothstep(0f, _e439, _e440);
}

fn debugView_u0028_() -> i32 {
    if NO_DEBUG_VIEWS {
        return 0i;
    }
    let _e374 = surfaceMode[3u];
    return i32(_e374);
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

    let _e384 = unnamed_1.fog[3u];
    if (_e384 <= 0f) {
        let _e386 = (*c_6);
        return _e386;
    }
    let _e387 = world_1;
    let _e389 = unnamed_1.camera;
    path = (_e387 - _e389.xyz);
    let _e392 = path;
    dist = length(_e392);
    let _e394 = path;
    let _e395 = dist;
    let _e400 = unnamed_1.sun;
    light_3 = max(0f, dot((_e394 / vec3(max(_e395, 0.001f))), _e400.xyz));
    let _e406 = unnamed_1.fog[3u];
    let _e408 = dist;
    let _e413 = world_1[1u];
    air = (1f - exp(((-(_e406) * max(0f, (_e408 - 3f))) * (0.86f + (0.14f * clamp((1f - (_e413 * 0.05f)), 0f, 1f))))));
    let _e422 = light_3;
    param_46 = _e422;
    let _e423 = hazeColor_u0028_f1_u003b((&param_46));
    let _e424 = light_3;
    param_47 = _e424;
    let _e425 = hazeGlow_u0028_f1_u003b((&param_47));
    airColor = (_e423 + _e425);
    let _e427 = (*c_6);
    let _e428 = airColor;
    param_48 = _e428;
    let _e429 = srgbToLinear_u0028_vf3_u003b((&param_48));
    let _e430 = air;
    return mix(_e427, _e429, vec3(_e430));
}

fn shelterCover_u0028_vf3_u003b(p_8: ptr<function, vec3<f32>>) -> f32 {
    var count_2: i32;
    var slant: vec2<f32>;
    var cover_1: f32;
    var i_2: i32;
    var lo_1: vec3<f32>;
    var hi_1: vec3<f32>;
    var h: f32;
    var q_14: vec2<f32>;
    var inside: f32;
    var edge_1: f32;

    let _e387 = unnamed.weatherData[1i][3u];
    count_2 = i32(_e387);
    let _e391 = unnamed.weatherData[2i];
    let _e396 = unnamed.weatherData[3i][3u];
    slant = (_e391.xy / vec2(max(_e396, 0.001f)));
    cover_1 = 0f;
    i_2 = 0i;
    loop {
        let _e400 = i_2;
        if (_e400 < 8i) {
            let _e402 = i_2;
            let _e403 = count_2;
            if (_e402 >= _e403) {
                break;
            }
            let _e405 = i_2;
            let _e410 = unnamed.weatherData[(4i + (2i * _e405))];
            lo_1 = _e410.xyz;
            let _e412 = i_2;
            let _e417 = unnamed.weatherData[(5i + (2i * _e412))];
            hi_1 = _e417.xyz;
            let _e420 = lo_1[1u];
            let _e422 = (*p_8)[1u];
            h = (_e420 - _e422);
            let _e424 = h;
            if (_e424 < 0f) {
                continue;
            }
            let _e426 = (*p_8);
            let _e428 = slant;
            let _e429 = h;
            q_14 = (_e426.xz - (_e428 * _e429));
            let _e433 = q_14[0u];
            let _e435 = lo_1[0u];
            let _e438 = hi_1[0u];
            let _e440 = q_14[0u];
            let _e444 = q_14[1u];
            let _e446 = lo_1[2u];
            let _e449 = hi_1[2u];
            let _e451 = q_14[1u];
            inside = min(min((_e433 - _e435), (_e438 - _e440)), min((_e444 - _e446), (_e449 - _e451)));
            let _e455 = h;
            edge_1 = (0.08f + (0.03f * _e455));
            let _e458 = cover_1;
            let _e459 = edge_1;
            let _e461 = edge_1;
            let _e462 = inside;
            cover_1 = max(_e458, smoothstep(-(_e459), _e461, _e462));
            continue;
        } else {
            break;
        }
        continuing {
            let _e465 = i_2;
            i_2 = (_e465 + 1i);
        }
    }
    let _e467 = cover_1;
    return _e467;
}

fn lightningLight_u0028_vf3_u003b_f1_u003b_f1_u003b_vf3_u003b(base_1: ptr<function, vec3<f32>>, metallic: ptr<function, f32>, ao: ptr<function, f32>, n_6: ptr<function, vec3<f32>>) -> vec3<f32> {
    var flash: f32;
    var open: f32;
    var param_49: vec3<f32>;

    let _e383 = unnamed.weatherData[1i][2u];
    flash = _e383;
    let _e384 = flash;
    if (NO_WEATHER || (_e384 <= 0f)) {
        return vec3<f32>(0f, 0f, 0f);
    }
    let _e387 = world_1;
    param_49 = _e387;
    let _e388 = shelterCover_u0028_vf3_u003b((&param_49));
    open = (1f - (0.75f * _e388));
    let _e391 = flash;
    let _e392 = open;
    let _e396 = unnamed.weatherData[3i];
    let _e399 = (*base_1);
    let _e401 = (*metallic);
    let _e404 = (*ao);
    let _e407 = (*n_6)[1u];
    return (((((_e396.xyz * (_e391 * _e392)) * _e399) * (1f - _e401)) * _e404) * (0.35f + (0.65f * max(_e407, 0f))));
}

fn innerTile_u0028_vf2_u003b_f1_u003b(uv_3: ptr<function, vec2<f32>>, pitch: ptr<function, f32>) -> vec2<f32> {
    let _e375 = (*uv_3);
    let _e376 = (*pitch);
    let _e381 = (*pitch);
    return ((vec2(1f) + (_e375 * (_e376 - 2f))) / vec2(_e381));
}

fn pointFace_u0028_vf3_u003b(ray: ptr<function, vec3<f32>>) -> i32 {
    var a_2: vec3<f32>;
    var phi_2729_: bool;

    let _e375 = (*ray);
    a_2 = abs(_e375);
    let _e378 = a_2[0u];
    let _e380 = a_2[1u];
    let _e381 = (_e378 >= _e380);
    phi_2729_ = _e381;
    if _e381 {
        let _e383 = a_2[0u];
        let _e385 = a_2[2u];
        phi_2729_ = (_e383 >= _e385);
    }
    let _e388 = phi_2729_;
    if _e388 {
        let _e390 = (*ray)[0u];
        return select(1i, 0i, (_e390 >= 0f));
    }
    let _e394 = a_2[1u];
    let _e396 = a_2[2u];
    if (_e394 >= _e396) {
        let _e399 = (*ray)[1u];
        return select(3i, 2i, (_e399 >= 0f));
    }
    let _e403 = (*ray)[2u];
    return select(5i, 4i, (_e403 >= 0f));
}

fn cubeFace_u0028_vf3_u003b_f1_u003b(d_3: ptr<function, vec3<f32>>, pitch_1: ptr<function, f32>) -> vec2<f32> {
    var face: i32;
    var param_50: vec3<f32>;
    var st_1: vec2<f32>;
    var local_8: f32;
    var local_9: f32;
    var local_10: f32;
    var param_51: vec2<f32>;
    var param_52: f32;

    let _e383 = (*d_3);
    param_50 = _e383;
    let _e384 = pointFace_u0028_vf3_u003b((&param_50));
    face = _e384;
    let _e385 = face;
    if (_e385 < 2i) {
        let _e387 = face;
        if (_e387 == 0i) {
            let _e390 = (*d_3)[2u];
            local_8 = -(_e390);
        } else {
            let _e393 = (*d_3)[2u];
            local_8 = _e393;
        }
        let _e394 = local_8;
        let _e396 = (*d_3)[1u];
        let _e400 = (*d_3)[0u];
        st_1 = (vec2<f32>(_e394, -(_e396)) / vec2(abs(_e400)));
    } else {
        let _e404 = face;
        if (_e404 < 4i) {
            let _e407 = (*d_3)[0u];
            let _e408 = face;
            if (_e408 == 2i) {
                let _e411 = (*d_3)[2u];
                local_9 = _e411;
            } else {
                let _e413 = (*d_3)[2u];
                local_9 = -(_e413);
            }
            let _e415 = local_9;
            let _e418 = (*d_3)[1u];
            st_1 = (vec2<f32>(_e407, _e415) / vec2(abs(_e418)));
        } else {
            let _e422 = face;
            if (_e422 == 4i) {
                let _e425 = (*d_3)[0u];
                local_10 = _e425;
            } else {
                let _e427 = (*d_3)[0u];
                local_10 = -(_e427);
            }
            let _e429 = local_10;
            let _e431 = (*d_3)[1u];
            let _e435 = (*d_3)[2u];
            st_1 = (vec2<f32>(_e429, -(_e431)) / vec2(abs(_e435)));
        }
    }
    let _e439 = face;
    let _e442 = st_1;
    param_51 = ((_e442 * 0.5f) + vec2(0.5f));
    let _e446 = (*pitch_1);
    param_52 = _e446;
    let _e447 = innerTile_u0028_vf2_u003b_f1_u003b((&param_51), (&param_52));
    return (vec2<f32>(f32(_e439), 0f) + _e447);
}

fn environmentFace_u0028_vf3_u003b_f1_u003b(direction: ptr<function, vec3<f32>>, pitch_2: ptr<function, f32>) -> vec2<f32> {
    var c_7: f32;
    var s: f32;
    var param_53: vec3<f32>;
    var param_54: f32;

    let _e382 = unnamed.localLights[0i][2u];
    c_7 = _e382;
    let _e386 = unnamed.localLights[0i][3u];
    s = _e386;
    let _e387 = c_7;
    let _e389 = (*direction)[0u];
    let _e391 = s;
    let _e393 = (*direction)[2u];
    let _e397 = (*direction)[1u];
    let _e398 = s;
    let _e400 = (*direction)[0u];
    let _e402 = c_7;
    let _e404 = (*direction)[2u];
    param_53 = vec3<f32>(((_e387 * _e389) - (_e391 * _e393)), _e397, ((_e398 * _e400) + (_e402 * _e404)));
    let _e408 = (*pitch_2);
    param_54 = _e408;
    let _e409 = cubeFace_u0028_vf3_u003b_f1_u003b((&param_53), (&param_54));
    return _e409;
}

fn layerDiffuse_u0028_vf2_u003b_f1_u003b_vf2_u003b(face_1: ptr<function, vec2<f32>>, layer_2: ptr<function, f32>, grid: ptr<function, vec2<f32>>) -> vec3<f32> {
    let _e376 = (*face_1);
    let _e377 = (*layer_2);
    let _e382 = (*grid);
    let _e384 = textureSampleLevel(environmentMapTexture, environmentMapSampler, ((_e376 + vec2<f32>(0f, (6f + (8f * _e377)))) / _e382), 0f);
    return _e384.xyz;
}

fn layerSpecular_u0028_vf2_u003b_f1_u003b_f1_u003b_vf2_u003b(face_2: ptr<function, vec2<f32>>, layer_3: ptr<function, f32>, roughness_1: ptr<function, f32>, grid_1: ptr<function, vec2<f32>>) -> vec3<f32> {
    var row: f32;
    var lo_2: vec2<f32>;
    var hi_2: vec2<f32>;

    let _e380 = (*roughness_1);
    row = (_e380 * 5f);
    let _e382 = (*face_2);
    let _e383 = row;
    let _e385 = (*layer_3);
    lo_2 = (_e382 + vec2<f32>(0f, (floor(_e383) + (8f * _e385))));
    let _e390 = (*face_2);
    let _e391 = row;
    let _e393 = (*layer_3);
    hi_2 = (_e390 + vec2<f32>(0f, (ceil(_e391) + (8f * _e393))));
    let _e398 = lo_2;
    let _e399 = (*grid_1);
    let _e401 = textureSampleLevel(environmentMapTexture, environmentMapSampler, (_e398 / _e399), 0f);
    let _e403 = hi_2;
    let _e404 = (*grid_1);
    let _e406 = textureSampleLevel(environmentMapTexture, environmentMapSampler, (_e403 / _e404), 0f);
    let _e408 = row;
    return mix(_e401.xyz, _e406.xyz, vec3(fract(_e408)));
}

fn probeDirection_u0028_i1_u003b_vf3_u003b_vf3_u003b(i_3: ptr<function, i32>, p_9: ptr<function, vec3<f32>>, r: ptr<function, vec3<f32>>) -> vec3<f32> {
    var center_1: vec3<f32>;
    var extents: vec3<f32>;
    var low: vec3<f32>;
    var high: vec3<f32>;
    var t_2: f32;
    var axis: i32;
    var local_11: vec3<f32>;

    let _e383 = (*i_3);
    let _e388 = unnamed.reflectionData[(4i + (2i * _e383))];
    center_1 = _e388.xyz;
    let _e390 = (*i_3);
    let _e395 = unnamed.reflectionData[(5i + (2i * _e390))];
    extents = _e395.xyz;
    let _e397 = center_1;
    let _e398 = extents;
    let _e400 = (*p_9);
    low = ((_e397 - _e398) - _e400);
    let _e402 = center_1;
    let _e403 = extents;
    let _e405 = (*p_9);
    high = ((_e402 + _e403) - _e405);
    t_2 = 1000000000000000000000000000000f;
    axis = 0i;
    loop {
        let _e407 = axis;
        if (_e407 < 3i) {
            let _e409 = axis;
            let _e411 = (*r)[_e409];
            if (abs(_e411) >= 0.000001f) {
                let _e414 = t_2;
                let _e415 = axis;
                let _e417 = low[_e415];
                let _e418 = axis;
                let _e420 = (*r)[_e418];
                let _e422 = axis;
                let _e424 = high[_e422];
                let _e425 = axis;
                let _e427 = (*r)[_e425];
                t_2 = min(_e414, max((_e417 / _e420), (_e424 / _e427)));
            }
            continue;
        } else {
            break;
        }
        continuing {
            let _e431 = axis;
            axis = (_e431 + 1i);
        }
    }
    let _e433 = t_2;
    if (_e433 < 100000000000000000000000000000f) {
        let _e435 = (*p_9);
        let _e436 = (*r);
        let _e437 = t_2;
        let _e441 = center_1;
        local_11 = ((_e435 + (_e436 * max(_e437, 0f))) - _e441);
    } else {
        let _e443 = (*r);
        local_11 = _e443;
    }
    let _e444 = local_11;
    return _e444;
}

fn probeWeight_u0028_i1_u003b_vf3_u003b(i_4: ptr<function, i32>, p_10: ptr<function, vec3<f32>>) -> f32 {
    var shape: vec4<f32>;
    var size_2: vec4<f32>;
    var inside_1: vec3<f32>;
    var margin: f32;
    var local_12: f32;

    let _e380 = (*i_4);
    let _e385 = unnamed.reflectionData[(4i + (2i * _e380))];
    shape = _e385;
    let _e386 = (*i_4);
    let _e391 = unnamed.reflectionData[(5i + (2i * _e386))];
    size_2 = _e391;
    let _e392 = size_2;
    let _e394 = (*p_10);
    let _e395 = shape;
    inside_1 = (_e392.xyz - abs((_e394 - _e395.xyz)));
    let _e401 = inside_1[0u];
    let _e403 = inside_1[1u];
    let _e405 = inside_1[2u];
    margin = min(_e401, min(_e403, _e405));
    let _e408 = margin;
    if (_e408 <= 0f) {
        return 0f;
    }
    let _e411 = shape[3u];
    if (_e411 > 0f) {
        let _e413 = margin;
        let _e415 = shape[3u];
        local_12 = min((_e413 / _e415), 1f);
    } else {
        local_12 = 1f;
    }
    let _e418 = local_12;
    return _e418;
}

fn bakedTexel_u0028_i1_u003b_i1_u003b(x: ptr<function, i32>, y: ptr<function, i32>) -> vec4<f32> {
    let _e377 = unnamed.bakedLight[0i];
    let _e380 = (*x);
    let _e381 = (*y);
    let _e384 = textureLoad(environmentMapTexture, (vec2<i32>(_e377.xy) + vec2<i32>(_e380, _e381)), 0i);
    return _e384;
}

fn octahedral_u0028_vf3_u003b(d_4: ptr<function, vec3<f32>>) -> vec2<f32> {
    var a_3: vec3<f32>;
    var p_11: vec2<f32>;

    let _e376 = (*d_4);
    a_3 = abs(_e376);
    let _e378 = (*d_4);
    let _e381 = a_3[0u];
    let _e383 = a_3[1u];
    let _e386 = a_3[2u];
    p_11 = (_e378.xy / vec2(((_e381 + _e383) + _e386)));
    let _e391 = (*d_4)[2u];
    if (_e391 < 0f) {
        let _e393 = p_11;
        let _e399 = p_11[0u];
        let _e403 = p_11[1u];
        p_11 = ((vec2(1f) - abs(_e393.yx)) * vec2<f32>(select(-1f, 1f, (_e399 >= 0f)), select(-1f, 1f, (_e403 >= 0f))));
    }
    let _e408 = p_11;
    return ((_e408 * 0.5f) + vec2(0.5f));
}

fn probeLight_u0028_vf3_u003b_vf3_u003b(n_7: ptr<function, vec3<f32>>, v_4: ptr<function, vec3<f32>>) -> vec4<f32> {
    var count_3: vec3<i32>;
    var spacing: vec3<f32>;
    var last: vec3<f32>;
    var cell: vec3<f32>;
    var beyond: vec3<f32>;
    var inside_2: f32;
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
    var at: vec3<i32>;
    var index: i32;
    var x_1: i32;
    var y_1: i32;
    var probe: vec3<f32>;
    var facing: f32;
    var param_55: vec3<f32>;
    var param_56: vec3<f32>;
    var away_1: vec3<f32>;
    var range: f32;
    var tile: vec2<f32>;
    var param_57: vec3<f32>;
    var param_58: vec3<f32>;
    var param_59: vec3<f32>;
    var moments: vec2<f32>;
    var variance: f32;
    var past: f32;
    var seen: f32;
    var param_60: i32;
    var param_61: i32;
    var param_62: i32;
    var param_63: i32;
    var param_64: i32;
    var param_65: i32;
    var param_66: i32;
    var param_67: i32;

    let _e421 = unnamed.bakedLight[3i];
    count_3 = vec3<i32>(_e421.xyz);
    let _e425 = count_3[0u];
    if (_e425 < 1i) {
        return vec4<f32>(0f, 0f, 0f, 0f);
    }
    let _e429 = unnamed.bakedLight[2i];
    spacing = _e429.xyz;
    let _e431 = count_3;
    last = vec3<f32>((_e431 - vec3(1i)));
    let _e435 = world_1;
    let _e438 = unnamed.bakedLight[1i];
    let _e441 = spacing;
    cell = ((_e435 - _e438.xyz) / _e441);
    let _e443 = cell;
    let _e445 = cell;
    let _e446 = last;
    beyond = max(max(-(_e443), (_e445 - _e446)), vec3<f32>(0f, 0f, 0f));
    let _e451 = beyond[0u];
    let _e453 = beyond[1u];
    let _e455 = beyond[2u];
    inside_2 = min((2f - (2f * max(_e451, max(_e453, _e455)))), 1f);
    let _e461 = inside_2;
    if (_e461 <= 0f) {
        return vec4<f32>(0f, 0f, 0f, 0f);
    }
    let _e464 = spacing[0u];
    let _e466 = spacing[1u];
    let _e468 = spacing[2u];
    nearest = min(_e464, min(_e466, _e468));
    let _e471 = world_1;
    let _e472 = (*n_7);
    let _e474 = (*v_4);
    let _e478 = nearest;
    from_ = (_e471 + ((((_e472 * 0.6f) + (_e474 * 0.4f)) * 0.25f) * _e478));
    let _e481 = cell;
    let _e483 = last;
    low_1 = vec3<i32>(clamp(floor(_e481), vec3<f32>(0f, 0f, 0f), _e483));
    let _e486 = cell;
    let _e487 = low_1;
    part = clamp((_e486 - vec3<f32>(_e487)), vec3<f32>(0f, 0f, 0f), vec3<f32>(1f, 1f, 1f));
    let _e494 = unnamed.bakedLight[0i][2u];
    columns = (i32(_e494) / 8i);
    let _e497 = (*n_7);
    across = vec4<f32>(1f, _e497.x, _e497.y, _e497.z);
    light_4 = vec3<f32>(0f, 0f, 0f);
    total = 0f;
    i_5 = 0i;
    loop {
        let _e502 = i_5;
        if (_e502 < 8i) {
            let _e504 = i_5;
            let _e506 = i_5;
            let _e510 = i_5;
            corner = vec3<i32>((_e504 & 1i), ((_e506 >> u32(1i)) & 1i), (_e510 >> u32(2i)));
            let _e514 = part;
            let _e517 = part;
            let _e518 = corner;
            share = mix((vec3(1f) - _e514), _e517, vec3<f32>(_e518));
            let _e522 = share[0u];
            let _e524 = share[1u];
            let _e527 = share[2u];
            weight_1 = ((_e522 * _e524) * _e527);
            let _e529 = weight_1;
            if (_e529 < 0.0001f) {
                continue;
            }
            let _e531 = low_1;
            let _e532 = corner;
            let _e534 = count_3;
            at = min((_e531 + _e532), (_e534 - vec3(1i)));
            let _e539 = at[2u];
            let _e541 = count_3[1u];
            let _e544 = at[1u];
            let _e547 = count_3[0u];
            let _e550 = at[0u];
            index = ((((_e539 * _e541) + _e544) * _e547) + _e550);
            let _e552 = index;
            let _e553 = columns;
            x_1 = ((_e552 - (i32(floor((f32(_e552) / f32(_e553)))) * _e553)) * 8i);
            let _e565 = unnamed.bakedLight[1i][3u];
            let _e567 = index;
            let _e568 = columns;
            y_1 = (i32(_e565) + ((_e567 / _e568) * 9i));
            let _e574 = unnamed.bakedLight[1i];
            let _e576 = at;
            let _e578 = spacing;
            probe = (_e574.xyz + (vec3<f32>(_e576) * _e578));
            let _e581 = probe;
            let _e582 = world_1;
            param_55 = (_e581 - _e582);
            let _e584 = (*n_7);
            param_56 = _e584;
            let _e585 = unitOr_u0028_vf3_u003b_vf3_u003b((&param_55), (&param_56));
            let _e586 = (*n_7);
            facing = ((0.5f * dot(_e585, _e586)) + 0.5f);
            let _e590 = facing;
            let _e591 = facing;
            let _e594 = weight_1;
            weight_1 = (_e594 * ((_e590 * _e591) + 0.05f));
            let _e596 = from_;
            let _e597 = probe;
            away_1 = (_e596 - _e597);
            let _e599 = away_1;
            range = length(_e599);
            let _e601 = x_1;
            let _e603 = y_1;
            let _e609 = away_1;
            param_57 = _e609;
            let _e610 = (*n_7);
            param_58 = _e610;
            let _e611 = unitOr_u0028_vf3_u003b_vf3_u003b((&param_57), (&param_58));
            param_59 = _e611;
            let _e612 = octahedral_u0028_vf3_u003b((&param_59));
            tile = ((vec2<f32>(f32(_e601), f32((_e603 + 1i))) + vec2(1f)) + (_e612 * 6f));
            let _e617 = unnamed.bakedLight[0i];
            let _e619 = tile;
            let _e621 = textureDimensions(environmentMapTexture, 0i);
            let _e625 = textureSampleLevel(environmentMapTexture, environmentMapSampler, ((_e617.xy + _e619) / vec2<f32>(vec2<i32>(_e621))), 0f);
            moments = _e625.xy;
            let _e627 = range;
            let _e629 = moments[0u];
            if (_e627 > _e629) {
                let _e632 = moments[1u];
                let _e634 = moments[0u];
                let _e636 = moments[0u];
                variance = abs((_e632 - (_e634 * _e636)));
                let _e640 = range;
                let _e642 = moments[0u];
                past = (_e640 - _e642);
                let _e644 = variance;
                let _e645 = variance;
                let _e646 = past;
                let _e647 = past;
                seen = (_e644 / max((_e645 + (_e646 * _e647)), 0.00000001f));
                let _e652 = seen;
                let _e653 = seen;
                let _e655 = seen;
                let _e658 = weight_1;
                weight_1 = (_e658 * max(((_e652 * _e653) * _e655), 0.0001f));
            }
            let _e660 = x_1;
            param_60 = (_e660 + 3i);
            let _e662 = y_1;
            param_61 = _e662;
            let _e663 = bakedTexel_u0028_i1_u003b_i1_u003b((&param_60), (&param_61));
            if (_e663.x < 0.5f) {
                let _e666 = weight_1;
                weight_1 = (_e666 * 0.001f);
            }
            let _e668 = weight_1;
            let _e669 = x_1;
            param_62 = _e669;
            let _e670 = y_1;
            param_63 = _e670;
            let _e671 = bakedTexel_u0028_i1_u003b_i1_u003b((&param_62), (&param_63));
            let _e672 = across;
            let _e674 = x_1;
            param_64 = (_e674 + 1i);
            let _e676 = y_1;
            param_65 = _e676;
            let _e677 = bakedTexel_u0028_i1_u003b_i1_u003b((&param_64), (&param_65));
            let _e678 = across;
            let _e680 = x_1;
            param_66 = (_e680 + 2i);
            let _e682 = y_1;
            param_67 = _e682;
            let _e683 = bakedTexel_u0028_i1_u003b_i1_u003b((&param_66), (&param_67));
            let _e684 = across;
            let _e689 = light_4;
            light_4 = (_e689 + (max(vec3<f32>(dot(_e671, _e672), dot(_e677, _e678), dot(_e683, _e684)), vec3<f32>(0f, 0f, 0f)) * _e668));
            let _e691 = weight_1;
            let _e692 = total;
            total = (_e692 + _e691);
            continue;
        } else {
            break;
        }
        continuing {
            let _e694 = i_5;
            i_5 = (_e694 + 1i);
        }
    }
    let _e696 = light_4;
    let _e697 = total;
    let _e700 = (_e696 / vec3(max(_e697, 0.000000000001f)));
    let _e701 = inside_2;
    return vec4<f32>(_e700.x, _e700.y, _e700.z, _e701);
}

fn lightmapLight_u0028_vf3_u003b(n_8: ptr<function, vec3<f32>>) -> vec3<f32> {
    var chart: i32;
    var width: i32;
    var place: vec4<f32>;
    var param_68: i32;
    var param_69: i32;
    var at_1: vec2<f32>;
    var size_3: vec2<f32>;
    var light_5: vec3<f32>;
    var from_1: vec3<f32>;
    var flatLight: f32;
    var param_70: vec3<f32>;
    var param_71: vec3<f32>;

    let _e387 = lightmapCoord_1[2u];
    chart = i32((_e387 + 0.5f));
    let _e393 = unnamed.bakedLight[0i][2u];
    width = i32(_e393);
    let _e395 = chart;
    let _e396 = width;
    let _e407 = unnamed.bakedLight[2i][3u];
    let _e409 = chart;
    let _e410 = width;
    param_68 = (_e395 - (i32(floor((f32(_e395) / f32(_e396)))) * _e396));
    param_69 = (i32(_e407) + (_e409 / _e410));
    let _e413 = bakedTexel_u0028_i1_u003b_i1_u003b((&param_68), (&param_69));
    place = _e413;
    let _e416 = unnamed.bakedLight[0i];
    let _e418 = place;
    let _e423 = lightmapCoord_1;
    let _e426 = place;
    at_1 = (((_e416.xy + _e418.xy) + vec2(0.5f)) + (clamp(_e423.xy, vec2<f32>(0f, 0f), vec2<f32>(1f, 1f)) * (_e426.zw - vec2(1f))));
    let _e432 = textureDimensions(environmentMapTexture, 0i);
    size_3 = vec2<f32>(vec2<i32>(_e432));
    let _e435 = at_1;
    let _e436 = size_3;
    let _e438 = textureSampleLevel(environmentMapTexture, environmentMapSampler, (_e435 / _e436), 0f);
    light_5 = _e438.xyz;
    let _e440 = at_1;
    let _e444 = unnamed.bakedLight[0i][3u];
    let _e447 = size_3;
    let _e449 = textureSampleLevel(environmentMapTexture, environmentMapSampler, ((_e440 + vec2<f32>(0f, _e444)) / _e447), 0f);
    from_1 = _e449.xyz;
    let _e451 = from_1;
    let _e452 = surfaceNormal_1;
    param_70 = _e452;
    let _e453 = (*n_8);
    param_71 = _e453;
    let _e454 = unitOr_u0028_vf3_u003b_vf3_u003b((&param_70), (&param_71));
    flatLight = (1f + max(dot(_e451, _e454), 0f));
    let _e458 = light_5;
    let _e459 = from_1;
    let _e460 = (*n_8);
    let _e463 = flatLight;
    return (_e458 * clamp(((1f + dot(_e459, _e460)) / _e463), 0f, 2f));
}

fn bakedIrradiance_u0028_vf3_u003b_vf3_u003b(n_9: ptr<function, vec3<f32>>, v_5: ptr<function, vec3<f32>>) -> vec4<f32> {
    var local_13: vec4<f32>;
    var param_72: vec3<f32>;
    var param_73: vec3<f32>;
    var param_74: vec3<f32>;
    var phi_4895_: bool;

    phi_4895_ = NO_BAKED_LIGHT;
    if !(NO_BAKED_LIGHT) {
        let _e383 = unnamed.bakedLight[0i][2u];
        phi_4895_ = (_e383 < 0.5f);
    }
    let _e386 = phi_4895_;
    if _e386 {
        return vec4<f32>(0f, 0f, 0f, 0f);
    }
    let _e389 = unnamed.skyLight[1i];
    let _e390 = _e389.xyz;
    let _e396 = lightmapCoord_1[2u];
    if (_e396 > -0.5f) {
        let _e398 = (*n_9);
        param_72 = _e398;
        let _e399 = lightmapLight_u0028_vf3_u003b((&param_72));
        local_13 = vec4<f32>(_e399.x, _e399.y, _e399.z, 1f);
    } else {
        let _e404 = (*n_9);
        param_73 = _e404;
        let _e405 = (*v_5);
        param_74 = _e405;
        let _e406 = probeLight_u0028_vf3_u003b_vf3_u003b((&param_73), (&param_74));
        local_13 = _e406;
    }
    let _e407 = local_13;
    return (vec4<f32>(_e390.x, _e390.y, _e390.z, 1f) * _e407);
}

fn screenOcclusion_u0028_() -> f32 {
    var phi_4376_: bool;

    phi_4376_ = NO_SCREEN_OCCLUSION;
    if !(NO_SCREEN_OCCLUSION) {
        let _e377 = unnamed.reflectionData[3i][0u];
        phi_4376_ = (_e377 < 0.5f);
    }
    let _e380 = phi_4376_;
    if _e380 {
        return 1f;
    }
    let _e381 = gl_FragCoord_1;
    let _e384 = textureLoad(ambientOcclusionTexture, vec2<i32>(_e381.xy), 0i);
    return _e384.x;
}

fn historyUV_u0028_vf3_u003b(ndc_3: ptr<function, vec3<f32>>) -> vec2<f32> {
    var uv_4: vec2<f32>;

    let _e375 = (*ndc_3);
    uv_4 = ((_e375.xy * 0.5f) + vec2(0.5f));
    let _e381 = uv_4[1u];
    uv_4[1u] = (1f - _e381);
    let _e384 = uv_4;
    return _e384;
}

fn screenReflection_u0028_vf3_u003b_vf3_u003b_f1_u003b(n_10: ptr<function, vec3<f32>>, v_6: ptr<function, vec3<f32>>, roughness_2: ptr<function, f32>) -> vec4<f32> {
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
    var f_2: f32;
    var t_3: f32;
    var q_15: vec3<f32>;
    var clip_1: vec4<f32>;
    var ndc_4: vec3<f32>;
    var d_5: f32;
    var param_75: vec3<f32>;
    var h_1: vec4<f32>;
    var gap_2: f32;
    var lo_3: f32;
    var hi_3: f32;
    var k_2: i32;
    var mid: f32;
    var clip_2: vec4<f32>;
    var ndc_5: vec3<f32>;
    var d_6: f32;
    var param_76: vec3<f32>;
    var clip_3: vec4<f32>;
    var ndc_6: vec3<f32>;
    var uv_5: vec2<f32>;
    var param_77: vec3<f32>;
    var d_7: f32;
    var h_2: vec4<f32>;
    var hit_2: vec3<f32>;
    var before: vec4<f32>;
    var previous_1: vec3<f32>;
    var back: vec2<f32>;
    var param_78: vec3<f32>;
    var pd: f32;
    var ph: vec4<f32>;
    var tolerance: f32;
    var size_4: vec2<f32>;
    var limit_1: vec2<f32>;
    var c_8: vec3<f32>;
    var spread: f32;
    var o: vec2<f32>;
    var param_79: vec3<f32>;
    var edge_2: vec2<f32>;
    var confidence: f32;
    var phi_3780_: bool;
    var phi_3787_: bool;
    var phi_3795_: bool;
    var phi_3802_: bool;
    var phi_3907_: bool;
    var phi_3928_: bool;

    let _e428 = unnamed.reflectionData[0i];
    settings = _e428;
    let _e431 = unnamed.reflectionData[1i];
    history = _e431;
    phi_3780_ = NO_SCREEN_REFLECTIONS;
    if !(NO_SCREEN_REFLECTIONS) {
        let _e436 = unnamed.reflectionData[3i][1u];
        phi_3780_ = (_e436 < 0.5f);
    }
    let _e439 = phi_3780_;
    phi_3787_ = _e439;
    if !(_e439) {
        let _e442 = history[2u];
        phi_3787_ = (_e442 < 0.5f);
    }
    let _e445 = phi_3787_;
    phi_3795_ = _e445;
    if !(_e445) {
        let _e447 = (*roughness_2);
        let _e449 = history[0u];
        phi_3795_ = (_e447 >= _e449);
    }
    let _e452 = phi_3795_;
    phi_3802_ = _e452;
    if !(_e452) {
        let _e455 = settings[0u];
        phi_3802_ = (_e455 <= 0f);
    }
    let _e458 = phi_3802_;
    if _e458 {
        return vec4<f32>(0f, 0f, 0f, 0f);
    }
    let _e459 = (*v_6);
    let _e461 = (*n_10);
    r_1 = reflect(-(_e459), _e461);
    let _e464 = settings[1u];
    reach_2 = _e464;
    let _e466 = settings[3u];
    thickness = _e466;
    let _e468 = settings[2u];
    steps = i32(_e468);
    let _e471 = unnamed_1.camera;
    let _e473 = world_1;
    eyeDistance = distance(_e471.xyz, _e473);
    let _e475 = world_1;
    let _e476 = (*n_10);
    let _e477 = eyeDistance;
    start_1 = (_e475 + (_e476 * max(0.01f, (0.002f * _e477))));
    last_1 = 0f;
    found = -1f;
    k_1 = 1i;
    loop {
        let _e482 = k_1;
        if (_e482 <= 64i) {
            let _e484 = k_1;
            let _e485 = steps;
            if (_e484 > _e485) {
                break;
            }
            let _e487 = k_1;
            let _e489 = steps;
            f_2 = (f32(_e487) / f32(_e489));
            let _e492 = reach_2;
            let _e493 = f_2;
            let _e495 = f_2;
            t_3 = ((_e492 * _e493) * _e495);
            let _e497 = start_1;
            let _e498 = r_1;
            let _e499 = t_3;
            q_15 = (_e497 + (_e498 * _e499));
            let _e504 = unnamed.reflectionMatrices[0i];
            let _e505 = q_15;
            clip_1 = (_e504 * vec4<f32>(_e505.x, _e505.y, _e505.z, 1f));
            let _e512 = clip_1[3u];
            if (_e512 <= 0f) {
                break;
            }
            let _e514 = clip_1;
            let _e517 = clip_1[3u];
            ndc_4 = (_e514.xyz / vec3(_e517));
            let _e520 = ndc_4;
            let _e524 = any((abs(_e520.xy) > vec2<f32>(1f, 1f)));
            phi_3907_ = _e524;
            if !(_e524) {
                let _e527 = ndc_4[2u];
                phi_3907_ = (_e527 > 1f);
            }
            let _e530 = phi_3907_;
            if _e530 {
                break;
            }
            let _e531 = ndc_4;
            param_75 = _e531;
            let _e532 = historyUV_u0028_vf3_u003b((&param_75));
            let _e533 = textureSampleLevel(sceneDepthTexture, sceneDepthSampler, _e532, 0f);
            d_5 = _e533.x;
            let _e535 = d_5;
            let _e536 = (_e535 < 0.9999998f);
            phi_3928_ = _e536;
            if _e536 {
                let _e537 = d_5;
                let _e539 = ndc_4[2u];
                phi_3928_ = (_e537 < _e539);
            }
            let _e542 = phi_3928_;
            if _e542 {
                let _e545 = unnamed.reflectionMatrices[1i];
                let _e546 = ndc_4;
                let _e547 = _e546.xy;
                let _e548 = d_5;
                h_1 = (_e545 * vec4<f32>(_e547.x, _e547.y, _e548, 1f));
                let _e554 = unnamed_1.camera;
                let _e556 = q_15;
                let _e559 = unnamed_1.camera;
                let _e561 = h_1;
                let _e564 = h_1[3u];
                gap_2 = (distance(_e554.xyz, _e556) - distance(_e559.xyz, (_e561.xyz / vec3(_e564))));
                let _e569 = gap_2;
                let _e570 = thickness;
                let _e571 = t_3;
                let _e572 = last_1;
                if (_e569 < (_e570 + (_e571 - _e572))) {
                    let _e576 = t_3;
                    found = _e576;
                    break;
                }
            }
            let _e577 = t_3;
            last_1 = _e577;
            continue;
        } else {
            break;
        }
        continuing {
            let _e578 = k_1;
            k_1 = (_e578 + 1i);
        }
    }
    let _e580 = found;
    if (_e580 < 0f) {
        return vec4<f32>(0f, 0f, 0f, 0f);
    }
    let _e582 = last_1;
    lo_3 = _e582;
    let _e583 = found;
    hi_3 = _e583;
    k_2 = 0i;
    loop {
        let _e584 = k_2;
        if (_e584 < 6i) {
            let _e586 = lo_3;
            let _e587 = hi_3;
            mid = (0.5f * (_e586 + _e587));
            let _e592 = unnamed.reflectionMatrices[0i];
            let _e593 = start_1;
            let _e594 = r_1;
            let _e595 = mid;
            let _e597 = (_e593 + (_e594 * _e595));
            clip_2 = (_e592 * vec4<f32>(_e597.x, _e597.y, _e597.z, 1f));
            let _e603 = clip_2;
            let _e606 = clip_2[3u];
            ndc_5 = (_e603.xyz / vec3(_e606));
            let _e609 = ndc_5;
            param_76 = _e609;
            let _e610 = historyUV_u0028_vf3_u003b((&param_76));
            let _e611 = textureSampleLevel(sceneDepthTexture, sceneDepthSampler, _e610, 0f);
            d_6 = _e611.x;
            let _e613 = d_6;
            let _e615 = ndc_5[2u];
            if (_e613 < _e615) {
                let _e617 = mid;
                hi_3 = _e617;
            } else {
                let _e618 = mid;
                lo_3 = _e618;
            }
            continue;
        } else {
            break;
        }
        continuing {
            let _e619 = k_2;
            k_2 = (_e619 + 1i);
        }
    }
    let _e623 = unnamed.reflectionMatrices[0i];
    let _e624 = start_1;
    let _e625 = r_1;
    let _e626 = hi_3;
    let _e628 = (_e624 + (_e625 * _e626));
    clip_3 = (_e623 * vec4<f32>(_e628.x, _e628.y, _e628.z, 1f));
    let _e634 = clip_3;
    let _e637 = clip_3[3u];
    ndc_6 = (_e634.xyz / vec3(_e637));
    let _e640 = ndc_6;
    param_77 = _e640;
    let _e641 = historyUV_u0028_vf3_u003b((&param_77));
    uv_5 = _e641;
    let _e642 = uv_5;
    let _e643 = textureSampleLevel(sceneDepthTexture, sceneDepthSampler, _e642, 0f);
    d_7 = _e643.x;
    let _e645 = d_7;
    if (_e645 >= 0.9999998f) {
        return vec4<f32>(0f, 0f, 0f, 0f);
    }
    let _e649 = unnamed.reflectionMatrices[1i];
    let _e650 = ndc_6;
    let _e651 = _e650.xy;
    let _e652 = d_7;
    h_2 = (_e649 * vec4<f32>(_e651.x, _e651.y, _e652, 1f));
    let _e657 = h_2;
    let _e660 = h_2[3u];
    hit_2 = (_e657.xyz / vec3(_e660));
    let _e665 = unnamed.reflectionMatrices[2i];
    let _e666 = hit_2;
    before = (_e665 * vec4<f32>(_e666.x, _e666.y, _e666.z, 1f));
    let _e673 = before[3u];
    if (_e673 <= 0f) {
        return vec4<f32>(0f, 0f, 0f, 0f);
    }
    let _e675 = before;
    let _e678 = before[3u];
    previous_1 = (_e675.xyz / vec3(_e678));
    let _e681 = previous_1;
    if any((abs(_e681.xy) > vec2<f32>(1f, 1f))) {
        return vec4<f32>(0f, 0f, 0f, 0f);
    }
    let _e686 = previous_1;
    param_78 = _e686;
    let _e687 = historyUV_u0028_vf3_u003b((&param_78));
    back = _e687;
    let _e688 = back;
    let _e689 = textureSampleLevel(previousDepthTexture, previousDepthSampler, _e688, 0f);
    pd = _e689.x;
    let _e691 = pd;
    if (_e691 >= 0.9999998f) {
        return vec4<f32>(0f, 0f, 0f, 0f);
    }
    let _e695 = unnamed.reflectionMatrices[3i];
    let _e696 = previous_1;
    let _e697 = _e696.xy;
    let _e698 = pd;
    ph = (_e695 * vec4<f32>(_e697.x, _e697.y, _e698, 1f));
    let _e703 = thickness;
    let _e706 = unnamed_1.camera;
    let _e708 = hit_2;
    tolerance = max((0.5f * _e703), (0.02f * distance(_e706.xyz, _e708)));
    let _e712 = ph;
    let _e715 = ph[3u];
    let _e718 = hit_2;
    let _e720 = tolerance;
    if (distance((_e712.xyz / vec3(_e715)), _e718) > _e720) {
        return vec4<f32>(0f, 0f, 0f, 0f);
    }
    let _e722 = textureDimensions(reflectionHistoryTexture, 0i);
    size_4 = vec2<f32>(vec2<i32>(_e722));
    let _e725 = size_4;
    limit_1 = (vec2(1f) - (vec2(0.5f) / _e725));
    let _e730 = back;
    let _e731 = size_4;
    let _e734 = limit_1;
    let _e736 = textureSampleLevel(reflectionHistoryTexture, reflectionHistorySampler, clamp(_e730, (vec2(0.5f) / _e731), _e734), 0f);
    c_8 = _e736.xyz;
    let _e738 = (*roughness_2);
    let _e739 = (*roughness_2);
    let _e741 = hi_3;
    let _e744 = unnamed_1.camera;
    let _e746 = hit_2;
    spread = min((((_e738 * _e739) * _e741) / max(distance(_e744.xyz, _e746), 0.1f)), 0.05f);
    let _e751 = spread;
    let _e753 = size_4[1u];
    if ((_e751 * _e753) >= 1f) {
        let _e756 = spread;
        let _e758 = size_4[1u];
        let _e761 = size_4[0u];
        let _e763 = spread;
        o = vec2<f32>(((_e756 * _e758) / _e761), _e763);
        let _e765 = back;
        let _e766 = o;
        let _e768 = size_4;
        let _e771 = limit_1;
        let _e773 = textureSampleLevel(reflectionHistoryTexture, reflectionHistorySampler, clamp((_e765 + _e766), (vec2(0.5f) / _e768), _e771), 0f);
        let _e775 = c_8;
        c_8 = (_e775 + _e773.xyz);
        let _e777 = back;
        let _e778 = o;
        let _e780 = size_4;
        let _e783 = limit_1;
        let _e785 = textureSampleLevel(reflectionHistoryTexture, reflectionHistorySampler, clamp((_e777 - _e778), (vec2(0.5f) / _e780), _e783), 0f);
        let _e787 = c_8;
        c_8 = (_e787 + _e785.xyz);
        let _e789 = back;
        let _e791 = o[0u];
        let _e793 = o[1u];
        let _e797 = size_4;
        let _e800 = limit_1;
        let _e802 = textureSampleLevel(reflectionHistoryTexture, reflectionHistorySampler, clamp((_e789 + vec2<f32>(_e791, -(_e793))), (vec2(0.5f) / _e797), _e800), 0f);
        let _e804 = c_8;
        c_8 = (_e804 + _e802.xyz);
        let _e806 = back;
        let _e808 = o[0u];
        let _e811 = o[1u];
        let _e814 = size_4;
        let _e817 = limit_1;
        let _e819 = textureSampleLevel(reflectionHistoryTexture, reflectionHistorySampler, clamp((_e806 + vec2<f32>(-(_e808), _e811)), (vec2(0.5f) / _e814), _e817), 0f);
        let _e821 = c_8;
        c_8 = (_e821 + _e819.xyz);
        let _e823 = c_8;
        c_8 = (_e823 * 0.2f);
    }
    let _e826 = surfaceMode[1u];
    if (_e826 < 0.5f) {
        let _e828 = c_8;
        param_79 = _e828;
        let _e829 = srgbToLinear_u0028_vf3_u003b((&param_79));
        c_8 = _e829;
    }
    let _e832 = unnamed_1.sun[3u];
    let _e834 = c_8;
    c_8 = (_e834 / vec3(max(_e832, 0.000001f)));
    let _e837 = uv_5;
    let _e838 = uv_5;
    let _e842 = back;
    let _e843 = back;
    edge_2 = min(min(_e837, (vec2(1f) - _e838)), min(_e842, (vec2(1f) - _e843)));
    let _e849 = edge_2[0u];
    let _e851 = edge_2[1u];
    confidence = smoothstep(0f, 0.06f, min(_e849, _e851));
    let _e854 = hi_3;
    let _e855 = reach_2;
    let _e859 = confidence;
    confidence = (_e859 * (1f - smoothstep(0.75f, 1f, (_e854 / _e855))));
    let _e862 = history[0u];
    let _e865 = history[0u];
    let _e866 = (*roughness_2);
    let _e869 = confidence;
    confidence = (_e869 * (1f - smoothstep((0.7f * _e862), _e865, _e866)));
    let _e871 = r_1;
    let _e872 = (*v_6);
    let _e876 = confidence;
    confidence = (_e876 * (1f - smoothstep(0.55f, 0.9f, dot(_e871, _e872))));
    let _e878 = c_8;
    let _e879 = max(_e878, vec3<f32>(0f, 0f, 0f));
    let _e880 = confidence;
    let _e882 = settings[0u];
    return vec4<f32>(_e879.x, _e879.y, _e879.z, (_e880 * _e882));
}

fn indirectLight_u0028_vf3_u003b_f1_u003b_f1_u003b_f1_u003b_vf3_u003b_vf3_u003b_vf3_u003b(base_2: ptr<function, vec3<f32>>, metallic_1: ptr<function, f32>, roughness_3: ptr<function, f32>, ao_1: ptr<function, f32>, n_11: ptr<function, vec3<f32>>, v_7: ptr<function, vec3<f32>>, reflection_1: ptr<function, vec3<f32>>) -> vec3<f32> {
    var intensity: f32;
    var traced: vec4<f32>;
    var param_80: vec3<f32>;
    var param_81: vec3<f32>;
    var param_82: f32;
    var baked: vec4<f32>;
    var param_83: vec3<f32>;
    var param_84: vec3<f32>;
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
    var param_85: i32;
    var param_86: vec3<f32>;
    var scale: f32;
    var param_87: i32;
    var param_88: vec3<f32>;
    var param_89: vec3<f32>;
    var param_90: vec3<f32>;
    var param_91: f32;
    var param_92: vec2<f32>;
    var param_93: f32;
    var param_94: f32;
    var param_95: vec2<f32>;
    var param_96: vec3<f32>;
    var param_97: f32;
    var param_98: vec2<f32>;
    var param_99: f32;
    var param_100: vec2<f32>;
    var param_101: vec3<f32>;
    var param_102: f32;
    var param_103: vec2<f32>;
    var param_104: f32;
    var param_105: f32;
    var param_106: vec2<f32>;
    var param_107: vec3<f32>;
    var param_108: f32;
    var param_109: vec2<f32>;
    var param_110: f32;
    var param_111: vec2<f32>;
    var dark: f32;
    var lut: vec2<f32>;
    var param_112: vec2<f32>;
    var param_113: f32;
    var ab_1: vec2<f32>;
    var f0_: vec3<f32>;
    var f_3: vec3<f32>;

    let _e443 = unnamed.localLights[0i][1u];
    intensity = _e443;
    (*reflection_1) = vec3<f32>(0f, 0f, 0f);
    let _e444 = (*n_11);
    param_80 = _e444;
    let _e445 = (*v_7);
    param_81 = _e445;
    let _e446 = (*roughness_3);
    param_82 = _e446;
    let _e447 = screenReflection_u0028_vf3_u003b_vf3_u003b_f1_u003b((&param_80), (&param_81), (&param_82));
    traced = _e447;
    let _e448 = screenOcclusion_u0028_();
    let _e449 = (*ao_1);
    (*ao_1) = (_e449 * _e448);
    let _e451 = (*n_11);
    param_83 = _e451;
    let _e452 = (*v_7);
    param_84 = _e452;
    let _e453 = bakedIrradiance_u0028_vf3_u003b_vf3_u003b((&param_83), (&param_84));
    baked = _e453;
    let _e454 = intensity;
    if (_e454 < 0f) {
        let _e456 = baked;
        let _e459 = baked[3u];
        let _e462 = (*base_2);
        let _e464 = (*metallic_1);
        ambient = ((mix(vec3<f32>(0.12f, 0.12f, 0.12f), _e456.xyz, vec3(_e459)) * _e462) * (1f - _e464));
        let _e468 = traced[3u];
        if (_e468 > 0f) {
            let _e470 = (*n_11);
            let _e471 = (*v_7);
            nv = clamp(dot(_e470, _e471), 0f, 1f);
            c0_ = vec4<f32>(-1f, -0.0275f, -0.572f, 0.022f);
            c1_ = vec4<f32>(1f, 0.0425f, 1.04f, -0.04f);
            let _e474 = (*roughness_3);
            let _e475 = c0_;
            let _e477 = c1_;
            q_16 = ((_e475 * _e474) + _e477);
            let _e480 = q_16[0u];
            let _e482 = q_16[0u];
            let _e484 = nv;
            let _e489 = q_16[0u];
            let _e492 = q_16[1u];
            a004_ = ((min((_e480 * _e482), exp2((-9.28f * _e484))) * _e489) + _e492);
            let _e494 = a004_;
            let _e496 = q_16;
            ab = ((vec2<f32>(-1.04f, 1.04f) * _e494) + _e496.zw);
            let _e499 = traced;
            let _e502 = traced[3u];
            let _e504 = (*base_2);
            let _e505 = (*metallic_1);
            let _e509 = ab[0u];
            let _e512 = ab[1u];
            let _e516 = (*ao_1);
            (*reflection_1) = (((_e499.xyz * _e502) * ((mix(vec3<f32>(0.04f, 0.04f, 0.04f), _e504, vec3(_e505)) * _e509) + vec3(_e512))) * _e516);
        }
        let _e518 = ambient;
        let _e519 = (*ao_1);
        let _e521 = (*reflection_1);
        return ((_e518 * _e519) + _e521);
    }
    let _e526 = unnamed.reflectionData[2i][1u];
    layers = max(_e526, 1f);
    let _e528 = layers;
    grid_2 = vec2<f32>(6f, (8f * _e528));
    let _e531 = textureDimensions(environmentMapTexture, 0i);
    pitch_3 = (f32(vec2<i32>(_e531).x) / 6f);
    let _e539 = unnamed.bakedLight[3i][3u];
    if (_e539 > 0f) {
        let _e544 = unnamed.bakedLight[3i][3u];
        pitch_3 = _e544;
        let _e545 = textureDimensions(environmentMapTexture, 0i);
        let _e548 = pitch_3;
        grid_2 = (vec2<f32>(vec2<i32>(_e545)) / vec2(_e548));
    }
    let _e551 = (*v_7);
    let _e553 = (*n_11);
    r_2 = reflect(-(_e551), _e553);
    prefiltered = vec3<f32>(0f, 0f, 0f);
    irradianceOverPi = vec3<f32>(0f, 0f, 0f);
    rest = 1f;
    let _e558 = unnamed.reflectionData[2i][0u];
    probes = i32(_e558);
    if NO_PROBES {
        probes = 0i;
    }
    i_6 = 0i;
    loop {
        let _e560 = i_6;
        if (_e560 < 4i) {
            let _e562 = i_6;
            let _e563 = probes;
            let _e565 = rest;
            if ((_e562 >= _e563) || (_e565 <= 0f)) {
                break;
            }
            let _e568 = i_6;
            param_85 = _e568;
            let _e569 = world_1;
            param_86 = _e569;
            let _e570 = probeWeight_u0028_i1_u003b_vf3_u003b((&param_85), (&param_86));
            let _e571 = rest;
            w = min(_e570, _e571);
            let _e573 = w;
            if (_e573 <= 0f) {
                continue;
            }
            let _e575 = w;
            let _e576 = i_6;
            let _e582 = unnamed.reflectionData[(5i + (2i * _e576))][3u];
            scale = (_e575 * _e582);
            let _e584 = scale;
            let _e585 = i_6;
            param_87 = _e585;
            let _e586 = world_1;
            param_88 = _e586;
            let _e587 = r_2;
            param_89 = _e587;
            let _e588 = probeDirection_u0028_i1_u003b_vf3_u003b_vf3_u003b((&param_87), (&param_88), (&param_89));
            param_90 = _e588;
            let _e589 = pitch_3;
            param_91 = _e589;
            let _e590 = cubeFace_u0028_vf3_u003b_f1_u003b((&param_90), (&param_91));
            let _e591 = i_6;
            param_92 = _e590;
            param_93 = f32((_e591 + 1i));
            let _e594 = (*roughness_3);
            param_94 = _e594;
            let _e595 = grid_2;
            param_95 = _e595;
            let _e596 = layerSpecular_u0028_vf2_u003b_f1_u003b_f1_u003b_vf2_u003b((&param_92), (&param_93), (&param_94), (&param_95));
            let _e598 = prefiltered;
            prefiltered = (_e598 + (_e596 * _e584));
            let _e600 = scale;
            let _e601 = (*n_11);
            param_96 = _e601;
            let _e602 = pitch_3;
            param_97 = _e602;
            let _e603 = cubeFace_u0028_vf3_u003b_f1_u003b((&param_96), (&param_97));
            let _e604 = i_6;
            param_98 = _e603;
            param_99 = f32((_e604 + 1i));
            let _e607 = grid_2;
            param_100 = _e607;
            let _e608 = layerDiffuse_u0028_vf2_u003b_f1_u003b_vf2_u003b((&param_98), (&param_99), (&param_100));
            let _e610 = irradianceOverPi;
            irradianceOverPi = (_e610 + (_e608 * _e600));
            let _e612 = w;
            let _e613 = rest;
            rest = (_e613 - _e612);
            continue;
        } else {
            break;
        }
        continuing {
            let _e615 = i_6;
            i_6 = (_e615 + 1i);
        }
    }
    let _e617 = rest;
    if (_e617 > 0f) {
        let _e619 = rest;
        let _e620 = intensity;
        let _e622 = r_2;
        param_101 = _e622;
        let _e623 = pitch_3;
        param_102 = _e623;
        let _e624 = environmentFace_u0028_vf3_u003b_f1_u003b((&param_101), (&param_102));
        param_103 = _e624;
        param_104 = 0f;
        let _e625 = (*roughness_3);
        param_105 = _e625;
        let _e626 = grid_2;
        param_106 = _e626;
        let _e627 = layerSpecular_u0028_vf2_u003b_f1_u003b_f1_u003b_vf2_u003b((&param_103), (&param_104), (&param_105), (&param_106));
        let _e629 = prefiltered;
        prefiltered = (_e629 + (_e627 * (_e619 * _e620)));
        let _e631 = rest;
        let _e632 = intensity;
        let _e634 = (*n_11);
        param_107 = _e634;
        let _e635 = pitch_3;
        param_108 = _e635;
        let _e636 = environmentFace_u0028_vf3_u003b_f1_u003b((&param_107), (&param_108));
        param_109 = _e636;
        param_110 = 0f;
        let _e637 = grid_2;
        param_111 = _e637;
        let _e638 = layerDiffuse_u0028_vf2_u003b_f1_u003b_vf2_u003b((&param_109), (&param_110), (&param_111));
        let _e640 = irradianceOverPi;
        irradianceOverPi = (_e640 + (_e638 * (_e631 * _e632)));
    }
    let _e643 = baked[3u];
    if (_e643 > 0f) {
        let _e645 = baked;
        let _e648 = irradianceOverPi;
        dark = min(1f, (dot(_e645.xyz, vec3<f32>(0.2126f, 0.7152f, 0.0722f)) / max(dot(_e648, vec3<f32>(0.2126f, 0.7152f, 0.0722f)), 0.0001f)));
        let _e653 = dark;
        let _e655 = baked[3u];
        let _e657 = prefiltered;
        prefiltered = (_e657 * mix(1f, _e653, _e655));
        let _e659 = irradianceOverPi;
        let _e660 = baked;
        let _e663 = baked[3u];
        irradianceOverPi = mix(_e659, _e660.xyz, vec3(_e663));
    }
    let _e666 = prefiltered;
    let _e667 = traced;
    let _e670 = traced[3u];
    prefiltered = mix(_e666, _e667.xyz, vec3(_e670));
    let _e673 = (*n_11);
    let _e674 = (*v_7);
    let _e677 = (*roughness_3);
    param_112 = vec2<f32>(clamp(dot(_e673, _e674), 0f, 1f), _e677);
    let _e679 = pitch_3;
    param_113 = _e679;
    let _e680 = innerTile_u0028_vf2_u003b_f1_u003b((&param_112), (&param_113));
    lut = _e680;
    let _e681 = lut;
    let _e683 = grid_2;
    let _e685 = textureSampleLevel(environmentMapTexture, environmentMapSampler, ((_e681 + vec2<f32>(0f, 7f)) / _e683), 0f);
    ab_1 = _e685.xy;
    let _e687 = (*base_2);
    let _e688 = (*metallic_1);
    f0_ = mix(vec3<f32>(0.04f, 0.04f, 0.04f), _e687, vec3(_e688));
    let _e691 = f0_;
    let _e693 = ab_1[0u];
    let _e696 = ab_1[1u];
    f_3 = ((_e691 * _e693) + vec3(_e696));
    let _e699 = (*ao_1);
    let _e700 = prefiltered;
    let _e702 = f_3;
    (*reflection_1) = ((_e700 * _e699) * _e702);
    let _e704 = (*reflection_1);
    let _e705 = (*ao_1);
    let _e706 = irradianceOverPi;
    let _e708 = (*base_2);
    let _e710 = (*metallic_1);
    let _e713 = f_3;
    return (_e704 + ((((_e706 * _e705) * _e708) * (1f - _e710)) * (vec3(1f) - _e713)));
}

fn localVisibility_u0028_i1_u003b_b1_u003b_vf3_u003b_vf3_u003b_f1_u003b_f1_u003b(slot: ptr<function, i32>, spot: ptr<function, bool>, position: ptr<function, vec3<f32>>, l_3: ptr<function, vec3<f32>>, distanceToLight: ptr<function, f32>, outerCos: ptr<function, f32>) -> f32 {
    var size_5: vec2<f32>;
    var tile_1: vec2<f32>;
    var footprint: f32;
    var normal: vec3<f32>;
    var param_114: vec3<f32>;
    var param_115: vec3<f32>;
    var nl: f32;
    var receiver: vec3<f32>;
    var face_3: i32;
    var local_14: i32;
    var param_116: vec3<f32>;
    var clip_4: vec4<f32>;
    var p_12: vec3<f32>;
    var uv_6: vec2<f32>;
    var texel_1: vec2<f32>;
    var first: vec2<f32>;
    var origin_1: vec2<f32>;
    var lo_4: vec2<f32>;
    var hi_4: vec2<f32>;
    var f_4: vec2<f32>;
    var z_2: f32;
    var a_4: f32;
    var b_2: f32;
    var c_9: f32;
    var d_8: f32;
    var phi_2885_: bool;
    var phi_2896_: bool;

    let _e404 = textureDimensions(localShadowMapTexture, 0i);
    size_5 = vec2<f32>(vec2<i32>(_e404));
    let _e407 = size_5;
    tile_1 = (_e407 / vec2<f32>(6f, 4f));
    let _e409 = (*distanceToLight);
    let _e412 = tile_1[0u];
    footprint = ((2f * _e409) / _e412);
    let _e414 = (*spot);
    if _e414 {
        let _e415 = (*outerCos);
        let _e416 = (*outerCos);
        let _e421 = (*outerCos);
        let _e425 = footprint;
        footprint = (_e425 * min(1f, (sqrt(max(0f, (1f - (_e415 * _e416)))) / max(0.001f, _e421))));
    }
    let _e427 = surfaceNormal_1;
    param_114 = _e427;
    param_115 = vec3<f32>(0f, 1f, 0f);
    let _e428 = unitOr_u0028_vf3_u003b_vf3_u003b((&param_114), (&param_115));
    normal = _e428;
    let _e429 = normal;
    let _e430 = (*l_3);
    nl = dot(_e429, _e430);
    let _e432 = nl;
    if (_e432 < 0f) {
        let _e434 = normal;
        normal = -(_e434);
    }
    let _e436 = world_1;
    let _e437 = footprint;
    let _e438 = normal;
    let _e439 = nl;
    let _e440 = nl;
    let _e446 = (*l_3);
    receiver = (_e436 + (((_e438 * sqrt(max(0f, (1f - (_e439 * _e440))))) + (_e446 * 0.125f)) * _e437));
    let _e451 = (*spot);
    if _e451 {
        local_14 = 0i;
    } else {
        let _e452 = receiver;
        let _e453 = (*position);
        param_116 = (_e452 - _e453);
        let _e455 = pointFace_u0028_vf3_u003b((&param_116));
        local_14 = _e455;
    }
    let _e456 = local_14;
    face_3 = _e456;
    let _e457 = (*slot);
    let _e459 = face_3;
    let _e463 = unnamed.localMatrices[((6i * _e457) + _e459)];
    let _e464 = receiver;
    clip_4 = (_e463 * vec4<f32>(_e464.x, _e464.y, _e464.z, 1f));
    let _e471 = clip_4[3u];
    if (_e471 <= 0f) {
        return 1f;
    }
    let _e473 = clip_4;
    let _e476 = clip_4[3u];
    p_12 = (_e473.xyz / vec3(_e476));
    let _e480 = p_12[2u];
    let _e481 = (_e480 < 0f);
    phi_2885_ = _e481;
    if !(_e481) {
        let _e484 = p_12[2u];
        phi_2885_ = (_e484 > 1f);
    }
    let _e487 = phi_2885_;
    phi_2896_ = _e487;
    if !(_e487) {
        let _e489 = p_12;
        phi_2896_ = any((abs(_e489.xy) > vec2<f32>(1.00001f, 1.00001f)));
    }
    let _e495 = phi_2896_;
    if _e495 {
        return 1f;
    }
    let _e496 = p_12;
    uv_6 = ((_e496.xy * 0.5f) + vec2(0.5f));
    let _e502 = uv_6[1u];
    uv_6[1u] = (1f - _e502);
    let _e505 = uv_6;
    let _e506 = tile_1;
    texel_1 = ((_e505 * _e506) - vec2(0.5f));
    let _e510 = texel_1;
    first = (floor(_e510) + vec2(0.5f));
    let _e514 = tile_1;
    let _e515 = face_3;
    let _e517 = (*slot);
    origin_1 = (_e514 * vec2<f32>(f32(_e515), f32(_e517)));
    let _e521 = origin_1;
    let _e522 = first;
    let _e523 = tile_1;
    let _e528 = size_5;
    lo_4 = ((_e521 + clamp(_e522, vec2<f32>(0.5f, 0.5f), (_e523 - vec2(0.5f)))) / _e528);
    let _e530 = origin_1;
    let _e531 = first;
    let _e534 = tile_1;
    let _e539 = size_5;
    hi_4 = ((_e530 + clamp((_e531 + vec2(1f)), vec2<f32>(0.5f, 0.5f), (_e534 - vec2(0.5f)))) / _e539);
    let _e541 = texel_1;
    f_4 = fract(_e541);
    let _e544 = p_12[2u];
    z_2 = (_e544 - 0.0000005f);
    let _e546 = z_2;
    let _e547 = lo_4;
    let _e548 = textureSampleLevel(localShadowMapTexture, localShadowMapSampler, _e547, 0f);
    a_4 = step(_e546, _e548.x);
    let _e551 = z_2;
    let _e553 = hi_4[0u];
    let _e555 = lo_4[1u];
    let _e557 = textureSampleLevel(localShadowMapTexture, localShadowMapSampler, vec2<f32>(_e553, _e555), 0f);
    b_2 = step(_e551, _e557.x);
    let _e560 = z_2;
    let _e562 = lo_4[0u];
    let _e564 = hi_4[1u];
    let _e566 = textureSampleLevel(localShadowMapTexture, localShadowMapSampler, vec2<f32>(_e562, _e564), 0f);
    c_9 = step(_e560, _e566.x);
    let _e569 = z_2;
    let _e570 = hi_4;
    let _e571 = textureSampleLevel(localShadowMapTexture, localShadowMapSampler, _e570, 0f);
    d_8 = step(_e569, _e571.x);
    let _e574 = a_4;
    let _e575 = b_2;
    let _e577 = f_4[0u];
    let _e579 = c_9;
    let _e580 = d_8;
    let _e582 = f_4[0u];
    let _e585 = f_4[1u];
    return mix(mix(_e574, _e575, _e577), mix(_e579, _e580, _e582), _e585);
}

fn lightTexel_u0028_i1_u003b(index_1: ptr<function, i32>) -> vec4<f32> {
    let _e374 = (*index_1);
    let _e376 = (*index_1);
    let _e380 = textureLoad(localLightDataTexture, vec2<i32>((_e374 & 255i), (_e376 >> u32(8i))), 0i);
    return _e380;
}

fn directBrdf_u0028_vf3_u003b_f1_u003b_f1_u003b_f1_u003b_vf3_u003b_vf3_u003b_vf3_u003b(base_3: ptr<function, vec3<f32>>, metallic_2: ptr<function, f32>, roughness_4: ptr<function, f32>, highlight: ptr<function, f32>, n_12: ptr<function, vec3<f32>>, v_8: ptr<function, vec3<f32>>, l_4: ptr<function, vec3<f32>>) -> vec3<f32> {
    var h_3: vec3<f32>;
    var param_117: vec3<f32>;
    var param_118: vec3<f32>;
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
    var local_15: f32;
    var schlick: f32;
    var dielectric: vec3<f32>;
    var metal: vec3<f32>;

    let _e397 = (*v_8);
    let _e398 = (*l_4);
    param_117 = (_e397 + _e398);
    let _e400 = (*n_12);
    param_118 = _e400;
    let _e401 = unitOr_u0028_vf3_u003b_vf3_u003b((&param_117), (&param_118));
    h_3 = _e401;
    let _e402 = (*n_12);
    let _e403 = (*l_4);
    nl_1 = clamp(dot(_e402, _e403), 0f, 1f);
    let _e406 = (*n_12);
    let _e407 = (*v_8);
    nv_1 = clamp(dot(_e406, _e407), 0f, 1f);
    let _e410 = (*n_12);
    let _e411 = h_3;
    nh = clamp(dot(_e410, _e411), 0f, 1f);
    let _e414 = (*v_8);
    let _e415 = h_3;
    vh = clamp(dot(_e414, _e415), 0f, 1f);
    let _e418 = (*roughness_4);
    let _e419 = (*roughness_4);
    alpha = (_e418 * _e419);
    let _e421 = alpha;
    let _e422 = alpha;
    a2_ = (_e421 * _e422);
    let _e424 = nh;
    let _e425 = nh;
    let _e428 = a2_;
    let _e429 = nh;
    let _e431 = nh;
    f_5 = ((1f - (_e424 * _e425)) + ((_e428 * _e429) * _e431));
    let _e434 = a2_;
    let _e435 = f_5;
    let _e437 = f_5;
    distribution = (_e434 / ((3.1415927f * _e435) * _e437));
    let _e440 = nl_1;
    let _e441 = nv_1;
    let _e442 = nv_1;
    let _e444 = a2_;
    let _e447 = a2_;
    let _e451 = nv_1;
    let _e452 = nl_1;
    let _e453 = nl_1;
    let _e455 = a2_;
    let _e458 = a2_;
    smith = ((_e440 * sqrt((((_e441 * _e442) * (1f - _e444)) + _e447))) + (_e451 * sqrt((((_e452 * _e453) * (1f - _e455)) + _e458))));
    let _e463 = smith;
    if (_e463 > 0f) {
        let _e465 = (*highlight);
        let _e466 = distribution;
        let _e468 = smith;
        local_15 = ((_e465 * _e466) * (0.5f / _e468));
    } else {
        local_15 = 0f;
    }
    let _e471 = local_15;
    specular = _e471;
    let _e472 = vh;
    schlick = pow((1f - _e472), 5f);
    let _e475 = (*base_3);
    let _e478 = specular;
    let _e480 = schlick;
    dielectric = mix((_e475 / vec3(3.1415927f)), vec3(_e478), vec3((0.04f + (0.96f * _e480))));
    let _e485 = (*base_3);
    let _e486 = schlick;
    let _e489 = specular;
    metal = (mix(_e485, vec3<f32>(1f, 1f, 1f), vec3(_e486)) * _e489);
    let _e491 = nl_1;
    let _e493 = dielectric;
    let _e494 = metal;
    let _e495 = (*metallic_2);
    return (mix(_e493, _e494, vec3(_e495)) * (3.1415927f * _e491));
}

fn ripples_u0028_vf2_u003b_f1_u003b(xz_1: ptr<function, vec2<f32>>, time_2: ptr<function, f32>) -> vec2<f32> {
    var slope_1: vec2<f32>;
    var layer_4: i32;
    var p_13: vec2<f32>;
    var cell_1: vec2<f32>;
    var seed: f32;
    var param_119: vec2<f32>;
    var center_2: vec2<f32>;
    var param_120: vec2<f32>;
    var age: f32;
    var d_9: vec2<f32>;
    var r_3: f32;
    var ring: f32;
    var wave: f32;
    var local_16: vec2<f32>;

    slope_1 = vec2<f32>(0f, 0f);
    layer_4 = 0i;
    loop {
        let _e389 = layer_4;
        if (_e389 < 2i) {
            let _e391 = (*xz_1);
            let _e393 = layer_4;
            let _e396 = layer_4;
            p_13 = ((_e391 * 3.1f) + vec2<f32>((f32(_e393) * 17.3f), (f32(_e396) * 7.9f)));
            let _e401 = p_13;
            cell_1 = floor(_e401);
            let _e403 = cell_1;
            let _e404 = layer_4;
            param_119 = (_e403 + vec2((f32(_e404) * 31f)));
            let _e409 = hash21_u0028_vf2_u003b((&param_119));
            seed = _e409;
            let _e410 = cell_1;
            let _e413 = seed;
            let _e414 = cell_1;
            param_120 = (_e414 + vec2(5.7f));
            let _e417 = hash21_u0028_vf2_u003b((&param_120));
            center_2 = ((_e410 + vec2(0.25f)) + (vec2<f32>(_e413, _e417) * 0.5f));
            let _e421 = (*time_2);
            let _e423 = seed;
            age = fract(((_e421 * 1.1f) + (_e423 * 7.3f)));
            let _e427 = p_13;
            let _e428 = center_2;
            d_9 = (_e427 - _e428);
            let _e430 = d_9;
            r_3 = length(_e430);
            let _e432 = r_3;
            let _e433 = age;
            ring = (_e432 - (_e433 * 0.45f));
            let _e436 = ring;
            let _e439 = ring;
            let _e441 = ring;
            let _e446 = age;
            wave = ((sin((_e436 * 42f)) * exp(((-(_e439) * _e441) * 160f))) * (1f - _e446));
            let _e449 = r_3;
            if (_e449 > 0.0001f) {
                let _e451 = d_9;
                let _e452 = r_3;
                let _e455 = wave;
                local_16 = ((_e451 / vec2(_e452)) * _e455);
            } else {
                local_16 = vec2<f32>(0f, 0f);
            }
            let _e457 = local_16;
            let _e458 = slope_1;
            slope_1 = (_e458 + _e457);
            continue;
        } else {
            break;
        }
        continuing {
            let _e460 = layer_4;
            layer_4 = (_e460 + 1i);
        }
    }
    let _e462 = slope_1;
    return (_e462 * 0.5f);
}

fn applyWeather_u0028_vf3_u003b_f1_u003b_f1_u003b_f1_u003b_vf3_u003b_vf3_u003b(base_4: ptr<function, vec3<f32>>, metallic_3: ptr<function, f32>, roughness_5: ptr<function, f32>, ao_2: ptr<function, f32>, n_13: ptr<function, vec3<f32>>, geometric: ptr<function, vec3<f32>>) {
    var cover_2: f32;
    var param_121: vec3<f32>;
    var wet: f32;
    var snow: f32;
    var puddles: f32;
    var rings: f32;
    var up_1: f32;
    var xz_2: vec2<f32>;
    var pattern: f32;
    var param_122: vec2<f32>;
    var param_123: vec2<f32>;
    var param_124: vec2<f32>;
    var w_1: f32;
    var water: f32;
    var slope_2: vec2<f32>;
    var local_17: vec2<f32>;
    var param_125: vec2<f32>;
    var param_126: f32;
    var lying: f32;
    var param_127: vec2<f32>;

    let _e399 = world_1;
    param_121 = _e399;
    let _e400 = shelterCover_u0028_vf3_u003b((&param_121));
    cover_2 = _e400;
    let _e404 = unnamed.weatherData[0i][0u];
    let _e408 = unnamed.weatherData[1i][0u];
    let _e409 = cover_2;
    wet = mix(_e404, _e408, _e409);
    let _e414 = unnamed.weatherData[0i][2u];
    let _e418 = unnamed.weatherData[1i][1u];
    let _e419 = cover_2;
    snow = mix(_e414, _e418, _e419);
    let _e424 = unnamed.weatherData[0i][1u];
    let _e425 = cover_2;
    puddles = (_e424 * (1f - _e425));
    let _e431 = unnamed.weatherData[20i][3u];
    let _e432 = cover_2;
    rings = (_e431 * (1f - _e432));
    let _e436 = (*geometric)[1u];
    up_1 = clamp(_e436, 0f, 1f);
    let _e438 = world_1;
    let _e443 = unnamed.weatherData[2i][3u];
    xz_2 = (_e438.xz / vec2(max(_e443, 0.001f)));
    let _e447 = xz_2;
    param_122 = _e447;
    let _e448 = noise2_u0028_vf2_u003b((&param_122));
    let _e450 = xz_2;
    param_123 = ((_e450 * 2.7f) + vec2(3.1f));
    let _e454 = noise2_u0028_vf2_u003b((&param_123));
    let _e457 = xz_2;
    param_124 = ((_e457 * 7.3f) + vec2(1.7f));
    let _e461 = noise2_u0028_vf2_u003b((&param_124));
    pattern = (((0.62f * _e448) + (0.26f * _e454)) + (0.12f * _e461));
    let _e464 = wet;
    if (_e464 > 0f) {
        let _e466 = wet;
        let _e467 = up_1;
        let _e471 = pattern;
        w_1 = ((_e466 * (0.45f + (0.55f * _e467))) * (0.85f + (0.3f * _e471)));
        let _e475 = w_1;
        w_1 = clamp(_e475, 0f, 1f);
        let _e477 = w_1;
        let _e479 = (*metallic_3);
        let _e483 = (*base_4);
        (*base_4) = (_e483 * (1f - ((0.5f * _e477) * (1f - _e479))));
        let _e485 = (*roughness_5);
        let _e486 = (*roughness_5);
        let _e488 = w_1;
        (*roughness_5) = mix(_e485, min(_e486, 0.12f), _e488);
    }
    let _e490 = puddles;
    let _e492 = up_1;
    if ((_e490 > 0f) && (_e492 > 0.9f)) {
        let _e495 = puddles;
        let _e498 = puddles;
        let _e501 = pattern;
        let _e504 = up_1;
        water = (smoothstep(((1f - _e495) - 0.04f), ((1f - _e498) + 0.04f), (1f - _e501)) * smoothstep(0.9f, 0.97f, _e504));
        let _e507 = water;
        let _e509 = (*metallic_3);
        let _e513 = (*base_4);
        (*base_4) = (_e513 * (1f - ((0.35f * _e507) * (1f - _e509))));
        let _e515 = (*metallic_3);
        let _e516 = water;
        (*metallic_3) = mix(_e515, 0f, _e516);
        let _e518 = (*roughness_5);
        let _e519 = water;
        (*roughness_5) = mix(_e518, 0.02f, _e519);
        let _e521 = (*ao_2);
        let _e522 = water;
        (*ao_2) = mix(_e521, 1f, _e522);
        let _e524 = rings;
        if (_e524 > 0f) {
            let _e526 = rings;
            let _e527 = world_1;
            param_125 = _e527.xz;
            let _e531 = unnamed_1.camera[3u];
            param_126 = _e531;
            let _e532 = ripples_u0028_vf2_u003b_f1_u003b((&param_125), (&param_126));
            local_17 = (_e532 * _e526);
        } else {
            local_17 = vec2<f32>(0f, 0f);
        }
        let _e534 = local_17;
        slope_2 = _e534;
        let _e535 = (*n_13);
        let _e537 = slope_2[0u];
        let _e540 = slope_2[1u];
        let _e544 = water;
        (*n_13) = normalize(mix(_e535, normalize(vec3<f32>(-(_e537), 1f, -(_e540))), vec3(_e544)));
    }
    let _e548 = snow;
    if (_e548 > 0f) {
        let _e550 = up_1;
        let _e552 = snow;
        let _e555 = snow;
        let _e558 = pattern;
        let _e561 = world_1;
        param_127 = (_e561.xz * 9.1f);
        let _e564 = noise2_u0028_vf2_u003b((&param_127));
        lying = (smoothstep(0.35f, 0.8f, _e550) * smoothstep(((1f - _e552) - 0.1f), ((1f - _e555) + 0.1f), ((1f - (0.5f * _e558)) - (0.5f * _e564))));
        let _e569 = (*base_4);
        let _e570 = lying;
        (*base_4) = mix(_e569, vec3<f32>(0.88f, 0.9f, 0.93f), vec3(_e570));
        let _e573 = (*metallic_3);
        let _e574 = lying;
        (*metallic_3) = mix(_e573, 0f, _e574);
        let _e576 = (*roughness_5);
        let _e577 = lying;
        (*roughness_5) = mix(_e576, 0.7f, _e577);
        let _e579 = (*ao_2);
        let _e580 = lying;
        (*ao_2) = mix(_e579, 1f, _e580);
        let _e582 = (*n_13);
        let _e583 = (*geometric);
        let _e584 = lying;
        (*n_13) = normalize(mix(_e582, _e583, vec3(_e584)));
    }
    return;
}

fn mappedNormal_u0028_vf3_u003b_vf3_u003b(n_14: ptr<function, vec3<f32>>, sampleRGB: ptr<function, vec3<f32>>) -> vec3<f32> {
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
    var local_18: vec3<f32>;
    var param_128: vec3<f32>;
    var param_129: vec3<f32>;

    let _e388 = world_1;
    let _e389 = dpdx(_e388);
    dx = _e389;
    let _e390 = world_1;
    let _e391 = dpdy(_e390);
    dy = _e391;
    let _e392 = coord_1;
    let _e393 = dpdx(_e392);
    uvX = _e393;
    let _e394 = coord_1;
    let _e395 = dpdy(_e394);
    uvY = _e395;
    let _e397 = uvX[0u];
    let _e399 = uvY[1u];
    let _e402 = uvX[1u];
    let _e404 = uvY[0u];
    det_1 = ((_e397 * _e399) - (_e402 * _e404));
    let _e407 = det_1;
    let _e408 = det_1;
    let _e410 = uvX;
    let _e411 = uvX;
    let _e414 = uvY;
    let _e415 = uvY;
    if ((_e407 * _e408) <= ((0.0000000001f * dot(_e410, _e411)) * dot(_e414, _e415))) {
        let _e419 = (*n_14);
        return _e419;
    }
    let _e420 = dx;
    let _e422 = uvY[1u];
    let _e424 = dy;
    let _e426 = uvX[1u];
    let _e429 = det_1;
    du = (((_e420 * _e422) - (_e424 * _e426)) * sign(_e429));
    let _e432 = dy;
    let _e434 = uvX[0u];
    let _e436 = dx;
    let _e438 = uvY[0u];
    let _e441 = det_1;
    dv = (((_e432 * _e434) - (_e436 * _e438)) * sign(_e441));
    let _e444 = du;
    let _e445 = (*n_14);
    let _e446 = (*n_14);
    let _e447 = du;
    tangent = (_e444 - (_e445 * dot(_e446, _e447)));
    let _e451 = tangent;
    let _e452 = tangent;
    let _e454 = du;
    let _e455 = du;
    if (dot(_e451, _e452) <= (0.0000000001f * dot(_e454, _e455))) {
        let _e459 = (*n_14);
        return _e459;
    }
    let _e460 = tangent;
    tangent = normalize(_e460);
    let _e462 = (*n_14);
    let _e463 = tangent;
    bitangent = cross(_e462, _e463);
    let _e465 = bitangent;
    let _e466 = dv;
    handedness = dot(_e465, _e466);
    let _e468 = handedness;
    let _e469 = handedness;
    let _e471 = dv;
    let _e472 = dv;
    if ((_e468 * _e469) <= (0.0000000001f * dot(_e471, _e472))) {
        let _e476 = (*n_14);
        return _e476;
    }
    let _e477 = (*sampleRGB);
    local_18 = ((_e477 * 2f) - vec3(1f));
    let _e483 = unnamed_1.emissionNormal[3u];
    let _e484 = local_18;
    let _e486 = (_e484.xy * _e483);
    local_18[0u] = _e486.x;
    local_18[1u] = _e486.y;
    let _e491 = tangent;
    let _e493 = local_18[0u];
    let _e495 = bitangent;
    let _e496 = handedness;
    let _e500 = local_18[1u];
    let _e503 = (*n_14);
    let _e505 = local_18[2u];
    param_128 = (((_e491 * _e493) + ((_e495 * sign(_e496)) * _e500)) + (_e503 * _e505));
    let _e508 = (*n_14);
    param_129 = _e508;
    let _e509 = unitOr_u0028_vf3_u003b_vf3_u003b((&param_128), (&param_129));
    return _e509;
}

fn physicalColor_u0028_() -> vec4<f32> {
    var base_5: vec4<f32>;
    var emission: vec3<f32>;
    var orm: vec3<f32>;
    var n_15: vec3<f32>;
    var param_130: vec3<f32>;
    var param_131: vec3<f32>;
    var dpdx_4: vec3<f32>;
    var dpdy_4: vec3<f32>;
    var depthSlope_2: vec2<f32>;
    var tile_2: vec2<f32>;
    var edge_3: vec2<f32>;
    var uv_7: vec2<f32>;
    var colorMap: vec4<f32>;
    var param_132: vec3<f32>;
    var param_133: vec3<f32>;
    var param_134: vec3<f32>;
    var param_135: vec3<f32>;
    var metallic_4: f32;
    var roughness_6: f32;
    var ao_3: f32;
    var weather: bool;
    var b_3: vec3<f32>;
    var param_136: vec3<f32>;
    var param_137: vec3<f32>;
    var param_138: vec3<f32>;
    var param_139: f32;
    var param_140: f32;
    var param_141: f32;
    var param_142: vec3<f32>;
    var param_143: vec3<f32>;
    var shadedBase: vec3<f32>;
    var v_9: vec3<f32>;
    var param_144: vec3<f32>;
    var param_145: vec3<f32>;
    var l_5: vec3<f32>;
    var param_146: vec3<f32>;
    var param_147: vec3<f32>;
    var shadow_1: f32;
    var direct_1: vec3<f32>;
    var param_148: vec3<f32>;
    var param_149: vec3<f32>;
    var param_150: vec3<f32>;
    var param_151: vec3<f32>;
    var param_152: vec3<f32>;
    var param_153: vec2<f32>;
    var param_154: vec3<f32>;
    var param_155: f32;
    var param_156: f32;
    var param_157: f32;
    var param_158: vec3<f32>;
    var param_159: vec3<f32>;
    var param_160: vec3<f32>;
    var first_1: i32;
    var count_4: i32;
    var clustered: bool;
    var grid_3: vec4<f32>;
    var slices: vec4<f32>;
    var ndc_7: vec2<f32>;
    var tile_3: vec2<i32>;
    var range_1: f32;
    var slice: i32;
    var local_19: i32;
    var cluster: i32;
    var ranges: vec4<f32>;
    var param_161: i32;
    var entry: vec2<f32>;
    var local_20: vec2<f32>;
    var k_3: i32;
    var item: i32;
    var i_7: i32;
    var param_162: i32;
    var offset_13: i32;
    var source: vec4<f32>;
    var param_163: i32;
    var intensity_1: vec4<f32>;
    var param_164: i32;
    var delta_1: vec3<f32>;
    var d2_: f32;
    var r2_: f32;
    var toward: vec3<f32>;
    var ratio: f32;
    var cutoff: f32;
    var attenuation: f32;
    var spot_1: bool;
    var cone: vec4<f32>;
    var param_165: i32;
    var settings_1: vec4<f32>;
    var param_166: i32;
    var angle: f32;
    var param_167: i32;
    var param_168: bool;
    var param_169: vec3<f32>;
    var param_170: vec3<f32>;
    var param_171: f32;
    var param_172: f32;
    var param_173: vec3<f32>;
    var param_174: f32;
    var param_175: f32;
    var param_176: f32;
    var param_177: vec3<f32>;
    var param_178: vec3<f32>;
    var param_179: vec3<f32>;
    var ambient_1: vec3<f32>;
    var reflection_2: vec3<f32>;
    var param_180: vec3<f32>;
    var param_181: f32;
    var param_182: f32;
    var param_183: f32;
    var param_184: vec3<f32>;
    var param_185: vec3<f32>;
    var param_186: vec3<f32>;
    var flash_1: vec3<f32>;
    var param_187: vec3<f32>;
    var param_188: f32;
    var param_189: f32;
    var param_190: vec3<f32>;
    var view_1: i32;
    var param_191: i32;
    var param_192: vec3<f32>;
    var param_193: vec3<f32>;
    var param_194: f32;
    var param_195: vec3<f32>;
    var param_196: vec3<f32>;
    var param_197: vec3<f32>;
    var param_198: f32;
    var radiance: vec3<f32>;
    var param_199: vec3<f32>;
    var param_200: vec3<f32>;
    var phi_5578_: bool;
    var phi_5644_: bool;
    var phi_5652_: bool;
    var phi_5658_: bool;

    let _e502 = unnamed_1.baseFactor;
    let _e503 = albedo_1;
    base_5 = (_e502 * _e503);
    let _e506 = unnamed_1.emissionNormal;
    emission = _e506.xyz;
    orm = vec3<f32>(1f, 1f, 1f);
    let _e508 = surfaceNormal_1;
    param_130 = _e508;
    param_131 = vec3<f32>(0f, 1f, 0f);
    let _e509 = unitOr_u0028_vf3_u003b_vf3_u003b((&param_130), (&param_131));
    n_15 = _e509;
    let _e510 = world_1;
    let _e511 = dpdx(_e510);
    dpdx_4 = _e511;
    let _e512 = world_1;
    let _e513 = dpdy(_e512);
    dpdy_4 = _e513;
    let _e515 = gl_FragCoord_1[2u];
    let _e516 = dpdx(_e515);
    let _e518 = gl_FragCoord_1[2u];
    let _e519 = dpdy(_e518);
    depthSlope_2 = vec2<f32>(_e516, _e519);
    let _e522 = metalRoughOcclusion[3u];
    if (_e522 > 0.5f) {
        let _e524 = mapRegion;
        tile_2 = (_e524.zw * 0.5f);
        let _e527 = textureDimensions(atlasTexture, 0i);
        edge_3 = (vec2(0.5f) / vec2<f32>(vec2<i32>(_e527)));
        let _e532 = mapRegion;
        let _e534 = coord_1;
        let _e535 = tile_2;
        let _e537 = edge_3;
        let _e538 = edge_3;
        let _e539 = tile_2;
        let _e540 = edge_3;
        uv_7 = (_e532.xy + clamp((_e534 * _e535), _e537, max(_e538, (_e539 - _e540))));
        let _e545 = uv_7;
        let _e546 = textureSample(atlasTexture, atlasSampler, _e545);
        colorMap = _e546;
        let _e547 = colorMap;
        param_132 = _e547.xyz;
        let _e549 = srgbToLinear_u0028_vf3_u003b((&param_132));
        let _e551 = colorMap[3u];
        let _e556 = base_5;
        base_5 = (_e556 * vec4<f32>(_e549.x, _e549.y, _e549.z, _e551));
        let _e558 = uv_7;
        let _e560 = tile_2[0u];
        let _e563 = textureSample(atlasTexture, atlasSampler, (_e558 + vec2<f32>(_e560, 0f)));
        let _e564 = n_15;
        param_133 = _e564;
        param_134 = _e563.xyz;
        let _e566 = mappedNormal_u0028_vf3_u003b_vf3_u003b((&param_133), (&param_134));
        n_15 = _e566;
        let _e567 = uv_7;
        let _e569 = tile_2[1u];
        let _e572 = textureSample(atlasTexture, atlasSampler, (_e567 + vec2<f32>(0f, _e569)));
        orm = _e572.xyz;
        let _e574 = uv_7;
        let _e575 = tile_2;
        let _e577 = textureSample(atlasTexture, atlasSampler, (_e574 + _e575));
        param_135 = _e577.xyz;
        let _e579 = srgbToLinear_u0028_vf3_u003b((&param_135));
        let _e580 = emission;
        emission = (_e580 * _e579);
    }
    let _e583 = metalRoughOcclusion[0u];
    let _e585 = orm[2u];
    metallic_4 = clamp((_e583 * _e585), 0f, 1f);
    let _e589 = metalRoughOcclusion[1u];
    let _e591 = orm[1u];
    roughness_6 = clamp((_e589 * _e591), 0.045f, 1f);
    let _e595 = orm[0u];
    let _e597 = metalRoughOcclusion[2u];
    ao_3 = mix(1f, _e595, _e597);
    let _e602 = unnamed.weatherData[1i][3u];
    let _e603 = (_e602 > 0f);
    phi_5578_ = _e603;
    if !(_e603) {
        let _e607 = unnamed.weatherData[0i];
        let _e610 = unnamed.weatherData[0i];
        let _e615 = unnamed.weatherData[1i][0u];
        let _e620 = unnamed.weatherData[1i][1u];
        phi_5578_ = (((dot(_e607, _e610) + _e615) + _e620) > 0f);
    }
    let _e624 = phi_5578_;
    weather = _e624;
    if NO_WEATHER {
        weather = false;
    }
    let _e625 = weather;
    if _e625 {
        let _e626 = base_5;
        b_3 = _e626.xyz;
        let _e628 = surfaceNormal_1;
        param_136 = _e628;
        param_137 = vec3<f32>(0f, 1f, 0f);
        let _e629 = unitOr_u0028_vf3_u003b_vf3_u003b((&param_136), (&param_137));
        let _e630 = b_3;
        param_138 = _e630;
        let _e631 = metallic_4;
        param_139 = _e631;
        let _e632 = roughness_6;
        param_140 = _e632;
        let _e633 = ao_3;
        param_141 = _e633;
        let _e634 = n_15;
        param_142 = _e634;
        param_143 = _e629;
        applyWeather_u0028_vf3_u003b_f1_u003b_f1_u003b_f1_u003b_vf3_u003b_vf3_u003b((&param_138), (&param_139), (&param_140), (&param_141), (&param_142), (&param_143));
        let _e635 = param_138;
        b_3 = _e635;
        let _e636 = param_139;
        metallic_4 = _e636;
        let _e637 = param_140;
        roughness_6 = _e637;
        let _e638 = param_141;
        ao_3 = _e638;
        let _e639 = param_142;
        n_15 = _e639;
        let _e640 = b_3;
        base_5[0u] = _e640.x;
        base_5[1u] = _e640.y;
        base_5[2u] = _e640.z;
    }
    let _e647 = base_5;
    shadedBase = _e647.xyz;
    let _e650 = unnamed_1.camera;
    let _e652 = world_1;
    param_144 = (_e650.xyz - _e652);
    let _e654 = n_15;
    param_145 = _e654;
    let _e655 = unitOr_u0028_vf3_u003b_vf3_u003b((&param_144), (&param_145));
    v_9 = _e655;
    let _e657 = unnamed_1.sun;
    param_146 = _e657.xyz;
    param_147 = vec3<f32>(0f, 0f, 0f);
    let _e659 = unitOr_u0028_vf3_u003b_vf3_u003b((&param_146), (&param_147));
    l_5 = _e659;
    shadow_1 = 1f;
    direct_1 = vec3<f32>(0f, 0f, 0f);
    phi_5644_ = NO_CASCADES;
    if !(NO_CASCADES) {
        let _e663 = unnamed.cascadeView[3u];
        phi_5644_ = (_e663 < 0.5f);
    }
    let _e666 = phi_5644_;
    phi_5652_ = _e666;
    if !(_e666) {
        let _e668 = n_15;
        let _e669 = l_5;
        phi_5652_ = (dot(_e668, _e669) > 0f);
    }
    let _e673 = phi_5652_;
    phi_5658_ = _e673;
    if !(_e673) {
        let _e675 = debugView_u0028_();
        phi_5658_ = (_e675 == 9i);
    }
    let _e678 = phi_5658_;
    if _e678 {
        let _e679 = surfaceNormal_1;
        param_148 = _e679;
        let _e680 = n_15;
        param_149 = _e680;
        let _e681 = unitOr_u0028_vf3_u003b_vf3_u003b((&param_148), (&param_149));
        param_150 = _e681;
        let _e682 = dpdx_4;
        param_151 = _e682;
        let _e683 = dpdy_4;
        param_152 = _e683;
        let _e684 = depthSlope_2;
        param_153 = _e684;
        let _e685 = sunVisibility_u0028_vf3_u003b_vf3_u003b_vf3_u003b_vf2_u003b((&param_150), (&param_151), (&param_152), (&param_153));
        shadow_1 = _e685;
        let _e686 = shadow_1;
        if (_e686 > 0f) {
            let _e690 = unnamed.skyLight[0i];
            let _e692 = shadedBase;
            param_154 = _e692;
            let _e693 = metallic_4;
            param_155 = _e693;
            let _e694 = roughness_6;
            param_156 = _e694;
            param_157 = 1f;
            let _e695 = n_15;
            param_158 = _e695;
            let _e696 = v_9;
            param_159 = _e696;
            let _e697 = l_5;
            param_160 = _e697;
            let _e698 = directBrdf_u0028_vf3_u003b_f1_u003b_f1_u003b_f1_u003b_vf3_u003b_vf3_u003b_vf3_u003b((&param_154), (&param_155), (&param_156), (&param_157), (&param_158), (&param_159), (&param_160));
            let _e700 = shadow_1;
            direct_1 = ((_e690.xyz * _e698) * _e700);
        }
    }
    first_1 = 0i;
    count_4 = 0i;
    let _e705 = unnamed.localLights[0i][0u];
    clustered = (_e705 > 0.5f);
    if NO_LOCAL_LIGHTS {
        clustered = false;
    }
    let _e707 = clustered;
    if _e707 {
        let _e710 = unnamed.localLights[1i];
        grid_3 = _e710;
        let _e713 = unnamed.localLights[2i];
        slices = _e713;
        let _e714 = screenPosition;
        let _e717 = screenPosition[2u];
        ndc_7 = (_e714.xy / vec2(_e717));
        let _e720 = ndc_7;
        let _e724 = grid_3;
        let _e728 = grid_3;
        tile_3 = vec2<i32>(clamp(floor((((_e720 * 0.5f) + vec2(0.5f)) * _e724.xy)), vec2<f32>(0f, 0f), (_e728.xy - vec2(1f))));
        let _e734 = world_1;
        let _e736 = unnamed_1.camera;
        range_1 = length((_e734 - _e736.xyz));
        let _e740 = range_1;
        let _e742 = slices[0u];
        if (_e740 <= _e742) {
            local_19 = 0i;
        } else {
            let _e744 = range_1;
            let _e746 = slices[0u];
            let _e750 = slices[1u];
            local_19 = i32(floor((log((_e744 / _e746)) * _e750)));
        }
        let _e754 = local_19;
        slice = _e754;
        let _e755 = slice;
        let _e757 = grid_3[2u];
        if (_e755 < i32(_e757)) {
            let _e760 = slice;
            let _e762 = grid_3[1u];
            let _e766 = tile_3[1u];
            let _e769 = grid_3[0u];
            let _e773 = tile_3[0u];
            cluster = ((((_e760 * i32(_e762)) + _e766) * i32(_e769)) + _e773);
            let _e776 = grid_3[3u];
            let _e778 = cluster;
            param_161 = (i32(_e776) + (_e778 / 2i));
            let _e781 = lightTexel_u0028_i1_u003b((&param_161));
            ranges = _e781;
            let _e782 = cluster;
            if ((_e782 & 1i) == 0i) {
                let _e785 = ranges;
                local_20 = _e785.xy;
            } else {
                let _e787 = ranges;
                local_20 = _e787.zw;
            }
            let _e789 = local_20;
            entry = _e789;
            let _e791 = entry[0u];
            first_1 = i32(_e791);
            let _e794 = entry[1u];
            count_4 = i32(_e794);
        }
    }
    k_3 = 0i;
    loop {
        let _e796 = k_3;
        let _e797 = count_4;
        if (_e796 < _e797) {
            let _e799 = first_1;
            let _e800 = k_3;
            item = (_e799 + _e800);
            let _e805 = unnamed.localLights[2i][2u];
            let _e807 = item;
            param_162 = (i32(_e805) + (_e807 / 4i));
            let _e810 = lightTexel_u0028_i1_u003b((&param_162));
            let _e811 = item;
            let _e812 = (_e811 & 3i);
            i_7 = i32(select(select(select(_e810[0i], _e810[1i], (1i == _e812)), _e810[2i], (2i == _e812)), _e810[3i], (3i == _e812)));
            let _e828 = i_7;
            offset_13 = (4i * _e828);
            let _e830 = offset_13;
            param_163 = _e830;
            let _e831 = lightTexel_u0028_i1_u003b((&param_163));
            source = _e831;
            let _e832 = offset_13;
            param_164 = (_e832 + 1i);
            let _e834 = lightTexel_u0028_i1_u003b((&param_164));
            intensity_1 = _e834;
            let _e835 = intensity_1;
            if !(any((_e835.xyz > vec3<f32>(0f, 0f, 0f)))) {
                continue;
            }
            let _e840 = source;
            let _e842 = world_1;
            delta_1 = (_e840.xyz - _e842);
            let _e844 = delta_1;
            let _e845 = delta_1;
            d2_ = dot(_e844, _e845);
            let _e848 = source[3u];
            let _e850 = source[3u];
            r2_ = (_e848 * _e850);
            let _e852 = d2_;
            let _e854 = d2_;
            let _e855 = r2_;
            if ((_e852 <= 0.00000000000000000001f) || (_e854 >= _e855)) {
                continue;
            }
            let _e858 = delta_1;
            let _e859 = d2_;
            toward = (_e858 * inverseSqrt(_e859));
            let _e862 = n_15;
            let _e863 = toward;
            if (dot(_e862, _e863) <= 0f) {
                continue;
            }
            let _e866 = d2_;
            let _e867 = r2_;
            ratio = (_e866 / _e867);
            let _e869 = ratio;
            let _e870 = ratio;
            cutoff = max(0f, (1f - (_e869 * _e870)));
            let _e874 = cutoff;
            let _e875 = cutoff;
            let _e877 = d2_;
            attenuation = ((_e874 * _e875) / max(_e877, 0.0001f));
            let _e881 = intensity_1[3u];
            spot_1 = (_e881 > 0.5f);
            let _e883 = offset_13;
            param_165 = (_e883 + 2i);
            let _e885 = lightTexel_u0028_i1_u003b((&param_165));
            cone = _e885;
            let _e886 = offset_13;
            param_166 = (_e886 + 3i);
            let _e888 = lightTexel_u0028_i1_u003b((&param_166));
            settings_1 = _e888;
            let _e889 = spot_1;
            if _e889 {
                let _e890 = cone;
                let _e892 = toward;
                angle = dot(_e890.xyz, -(_e892));
                let _e895 = angle;
                let _e897 = cone[3u];
                if (_e895 <= _e897) {
                    continue;
                }
                let _e900 = settings_1[0u];
                let _e902 = cone[3u];
                if (_e900 > _e902) {
                    let _e905 = cone[3u];
                    let _e907 = settings_1[0u];
                    let _e908 = angle;
                    let _e910 = attenuation;
                    attenuation = (_e910 * smoothstep(_e905, _e907, _e908));
                }
            }
            let _e913 = settings_1[1u];
            if (_e913 > 0.5f) {
                let _e916 = settings_1[1u];
                let _e919 = d2_;
                param_167 = (i32(_e916) - 1i);
                let _e921 = spot_1;
                param_168 = _e921;
                let _e922 = source;
                param_169 = _e922.xyz;
                let _e924 = toward;
                param_170 = _e924;
                param_171 = sqrt(_e919);
                let _e926 = cone[3u];
                param_172 = _e926;
                let _e927 = localVisibility_u0028_i1_u003b_b1_u003b_vf3_u003b_vf3_u003b_f1_u003b_f1_u003b((&param_167), (&param_168), (&param_169), (&param_170), (&param_171), (&param_172));
                let _e928 = attenuation;
                attenuation = (_e928 * _e927);
            }
            let _e930 = shadedBase;
            param_173 = _e930;
            let _e931 = metallic_4;
            param_174 = _e931;
            let _e932 = roughness_6;
            param_175 = _e932;
            let _e934 = settings_1[3u];
            param_176 = _e934;
            let _e935 = n_15;
            param_177 = _e935;
            let _e936 = v_9;
            param_178 = _e936;
            let _e937 = toward;
            param_179 = _e937;
            let _e938 = directBrdf_u0028_vf3_u003b_f1_u003b_f1_u003b_f1_u003b_vf3_u003b_vf3_u003b_vf3_u003b((&param_173), (&param_174), (&param_175), (&param_176), (&param_177), (&param_178), (&param_179));
            let _e939 = intensity_1;
            let _e942 = attenuation;
            let _e945 = direct_1;
            direct_1 = (_e945 + ((_e938 * _e939.xyz) * (_e942 / 3.1415927f)));
            continue;
        } else {
            break;
        }
        continuing {
            let _e947 = k_3;
            k_3 = (_e947 + 1i);
        }
    }
    let _e949 = shadedBase;
    param_180 = _e949;
    let _e950 = metallic_4;
    param_181 = _e950;
    let _e951 = roughness_6;
    param_182 = _e951;
    let _e952 = ao_3;
    param_183 = _e952;
    let _e953 = n_15;
    param_184 = _e953;
    let _e954 = v_9;
    param_185 = _e954;
    let _e955 = indirectLight_u0028_vf3_u003b_f1_u003b_f1_u003b_f1_u003b_vf3_u003b_vf3_u003b_vf3_u003b((&param_180), (&param_181), (&param_182), (&param_183), (&param_184), (&param_185), (&param_186));
    let _e956 = param_186;
    reflection_2 = _e956;
    ambient_1 = _e955;
    let _e957 = shadedBase;
    param_187 = _e957;
    let _e958 = metallic_4;
    param_188 = _e958;
    let _e959 = ao_3;
    param_189 = _e959;
    let _e960 = n_15;
    param_190 = _e960;
    let _e961 = lightningLight_u0028_vf3_u003b_f1_u003b_f1_u003b_vf3_u003b((&param_187), (&param_188), (&param_189), (&param_190));
    flash_1 = _e961;
    let _e962 = debugView_u0028_();
    view_1 = _e962;
    let _e963 = view_1;
    if (_e963 != 0i) {
        let _e965 = direct_1;
        let _e966 = flash_1;
        let _e970 = unnamed_1.sun[3u];
        let _e972 = ambient_1;
        let _e973 = reflection_2;
        let _e977 = unnamed_1.sun[3u];
        let _e979 = reflection_2;
        let _e982 = unnamed_1.sun[3u];
        let _e984 = view_1;
        param_191 = _e984;
        let _e985 = base_5;
        param_192 = _e985.xyz;
        let _e987 = n_15;
        param_193 = _e987;
        let _e988 = roughness_6;
        param_194 = _e988;
        param_195 = ((_e965 + _e966) * _e970);
        param_196 = ((_e972 - _e973) * _e977);
        param_197 = (_e979 * _e982);
        let _e989 = shadow_1;
        param_198 = _e989;
        let _e990 = debugPixel_u0028_i1_u003b_vf3_u003b_vf3_u003b_f1_u003b_vf3_u003b_vf3_u003b_vf3_u003b_f1_u003b((&param_191), (&param_192), (&param_193), (&param_194), (&param_195), (&param_196), (&param_197), (&param_198));
        return _e990;
    }
    let _e991 = flash_1;
    let _e992 = ambient_1;
    ambient_1 = (_e992 + _e991);
    let _e994 = direct_1;
    let _e995 = ambient_1;
    let _e997 = emission;
    param_199 = ((_e994 + _e995) + _e997);
    let _e999 = applyHaze_u0028_vf3_u003b((&param_199));
    let _e1002 = unnamed_1.sun[3u];
    radiance = (_e999 * _e1002);
    let _e1005 = surfaceMode[1u];
    if (_e1005 > 0.5f) {
        let _e1007 = radiance;
        let _e1010 = clamp(_e1007, vec3(0f), vec3(65504f));
        let _e1012 = base_5[3u];
        return vec4<f32>(_e1010.x, _e1010.y, _e1010.z, _e1012);
    }
    let _e1017 = radiance;
    param_200 = _e1017;
    let _e1018 = linearToSrgb_u0028_vf3_u003b((&param_200));
    let _e1020 = base_5[3u];
    return vec4<f32>(_e1018.x, _e1018.y, _e1018.z, _e1020);
}

fn main_1() {
    var kind: f32;
    var path_1: vec3<f32>;
    var dist_1: f32;
    var ray_1: vec3<f32>;
    var light_6: f32;
    var ndc_8: vec2<f32>;
    var view_2: i32;
    var local_21: vec4<f32>;
    var param_201: vec3<f32>;
    var param_202: f32;
    var param_203: vec3<f32>;
    var param_204: vec2<f32>;
    var local_22: vec4<f32>;
    var param_205: i32;
    var param_206: vec3<f32>;
    var param_207: vec3<f32>;
    var param_208: f32;
    var param_209: vec3<f32>;
    var param_210: vec3<f32>;
    var param_211: vec3<f32>;
    var param_212: f32;
    var base_6: vec4<f32>;
    var n_16: vec3<f32>;
    var h_4: vec3<f32>;
    var rgb: vec3<f32>;
    var shadow_2: f32;
    var param_213: vec3<f32>;
    var param_214: vec3<f32>;
    var param_215: vec3<f32>;
    var param_216: vec2<f32>;
    var daylight: f32;
    var skyTerm: vec3<f32>;
    var param_217: vec3<f32>;
    var param_218: vec3<f32>;
    var param_219: vec3<f32>;
    var param_220: i32;
    var param_221: vec3<f32>;
    var param_222: vec3<f32>;
    var param_223: f32;
    var param_224: vec3<f32>;
    var param_225: vec3<f32>;
    var param_226: vec3<f32>;
    var param_227: f32;
    var time_3: f32;
    var plane_13: vec2<f32>;
    var detail: f32;
    var param_228: vec2<f32>;
    var mottling: f32;
    var param_229: vec2<f32>;
    var local_23: f32;
    var flashDist: f32;
    var heat: f32;
    var p_14: vec2<f32>;
    var wave_1: f32;
    var param_230: vec2<f32>;
    var swell: f32;
    var wn: vec3<f32>;
    var r_4: vec3<f32>;
    var fresnel: f32;
    var glint: f32;
    var c_10: vec3<f32>;
    var param_231: vec2<f32>;
    var ambient_2: vec3<f32>;
    var direct_2: vec3<f32>;
    var wet_1: f32;
    var param_232: vec2<f32>;
    var sheen: f32;
    var air_1: f32;
    var airColor_1: vec3<f32>;
    var param_233: f32;
    var param_234: f32;
    var param_235: vec3<f32>;
    var param_236: vec2<f32>;
    var phi_6616_: bool;

    let _e446 = gl_FragCoord_1;
    let _e449 = unnamed_1.pixelToNdc;
    let _e453 = unnamed_1.pixelToNdc;
    let _e455 = ((_e446.xy * _e449.xy) + _e453.zw);
    let _e458 = unnamed_1.drawTransmission[3u];
    screenPosition = vec4<f32>(_e455.x, _e455.y, 1f, _e458);
    let _e463 = unnamed_1.drawMaterial;
    surfaceMode = _e463;
    let _e465 = unnamed_1.drawFactors;
    metalRoughOcclusion = _e465;
    let _e467 = unnamed_1.drawRegion;
    mapRegion = _e467;
    let _e469 = surfaceMode[0u];
    kind = _e469;
    let _e470 = kind;
    if (_e470 == 8f) {
        let _e472 = physicalColor_u0028_();
        pixel = _e472;
        let _e473 = debugView_u0028_();
        if (_e473 == 0i) {
            let _e475 = softEdge_u0028_();
            let _e477 = pixel[3u];
            pixel[3u] = (_e477 * _e475);
        }
        return;
    }
    let _e480 = world_1;
    let _e482 = unnamed_1.camera;
    path_1 = (_e480 - _e482.xyz);
    let _e485 = path_1;
    dist_1 = max(0.001f, length(_e485));
    let _e488 = path_1;
    let _e489 = dist_1;
    ray_1 = (_e488 / vec3(_e489));
    let _e492 = ray_1;
    let _e494 = unnamed_1.sun;
    light_6 = max(0f, dot(_e492, _e494.xyz));
    let _e498 = screenPosition;
    let _e501 = screenPosition[2u];
    ndc_8 = (_e498.xy / vec2(_e501));
    let _e504 = debugView_u0028_();
    view_2 = _e504;
    let _e505 = kind;
    if (_e505 == 7f) {
        let _e507 = view_2;
        if (_e507 == 0i) {
            let _e509 = ray_1;
            param_201 = _e509;
            let _e510 = light_6;
            param_202 = _e510;
            let _e511 = sky_u0028_vf3_u003b_f1_u003b((&param_201), (&param_202));
            param_203 = _e511;
            let _e512 = ndc_8;
            param_204 = _e512;
            let _e513 = grade_u0028_vf3_u003b_vf2_u003b((&param_203), (&param_204));
            local_21 = vec4<f32>(_e513.x, _e513.y, _e513.z, 1f);
        } else {
            let _e518 = view_2;
            let _e520 = view_2;
            if ((_e518 == 5i) || (_e520 > 9i)) {
                let _e523 = view_2;
                param_205 = _e523;
                param_206 = vec3<f32>(0f, 0f, 0f);
                param_207 = vec3<f32>(0f, 0f, 0f);
                param_208 = 1f;
                param_209 = vec3<f32>(0f, 0f, 0f);
                param_210 = vec3<f32>(0f, 0f, 0f);
                param_211 = vec3<f32>(0f, 0f, 0f);
                param_212 = 1f;
                let _e524 = debugPixel_u0028_i1_u003b_vf3_u003b_vf3_u003b_f1_u003b_vf3_u003b_vf3_u003b_vf3_u003b_f1_u003b((&param_205), (&param_206), (&param_207), (&param_208), (&param_209), (&param_210), (&param_211), (&param_212));
                local_22 = _e524;
            } else {
                local_22 = vec4<f32>(0f, 0f, 0f, 1f);
            }
            let _e525 = local_22;
            local_21 = _e525;
        }
        let _e526 = local_21;
        pixel = _e526;
        return;
    }
    let _e527 = albedo_1;
    let _e528 = coord_1;
    let _e529 = textureSample(atlasTexture, atlasSampler, _e528);
    base_6 = (_e527 * _e529);
    let _e531 = surfaceNormal_1;
    n_16 = normalize(_e531);
    let _e534 = unnamed_1.sun;
    let _e536 = ray_1;
    h_4 = normalize((_e534.xyz - _e536));
    let _e539 = base_6;
    rgb = _e539.xyz;
    let _e541 = world_1;
    let _e542 = dpdx(_e541);
    let _e543 = world_1;
    let _e544 = dpdy(_e543);
    let _e546 = gl_FragCoord_1[2u];
    let _e547 = dpdx(_e546);
    let _e549 = gl_FragCoord_1[2u];
    let _e550 = dpdy(_e549);
    let _e552 = n_16;
    param_213 = _e552;
    param_214 = _e542;
    param_215 = _e544;
    param_216 = vec2<f32>(_e547, _e550);
    let _e553 = sunVisibility_u0028_vf3_u003b_vf3_u003b_vf3_u003b_vf2_u003b((&param_213), (&param_214), (&param_215), (&param_216));
    shadow_2 = _e553;
    let _e554 = n_16;
    let _e556 = unnamed_1.sun;
    daylight = max(0f, dot(_e554, _e556.xyz));
    let _e560 = view_2;
    if (_e560 != 0i) {
        let _e563 = n_16[1u];
        skyTerm = mix(vec3<f32>(0.35f, 0.3f, 0.34f), vec3<f32>(0.67f, 0.774f, 0.924f), vec3((0.5f + (0.5f * _e563))));
        let _e568 = rgb;
        param_217 = _e568;
        let _e569 = srgbToLinear_u0028_vf3_u003b((&param_217));
        let _e570 = rgb;
        let _e572 = daylight;
        let _e574 = shadow_2;
        param_218 = clamp((((_e570 * vec3<f32>(1.04f, 0.66f, 0.314f)) * _e572) * _e574), vec3(0f), vec3(1f));
        let _e579 = srgbToLinear_u0028_vf3_u003b((&param_218));
        let _e580 = rgb;
        let _e581 = skyTerm;
        param_219 = clamp((_e580 * _e581), vec3(0f), vec3(1f));
        let _e586 = srgbToLinear_u0028_vf3_u003b((&param_219));
        let _e587 = view_2;
        param_220 = _e587;
        param_221 = _e569;
        let _e588 = n_16;
        param_222 = _e588;
        param_223 = 1f;
        param_224 = _e579;
        param_225 = _e586;
        param_226 = vec3<f32>(0f, 0f, 0f);
        let _e589 = shadow_2;
        param_227 = _e589;
        let _e590 = debugPixel_u0028_i1_u003b_vf3_u003b_vf3_u003b_f1_u003b_vf3_u003b_vf3_u003b_vf3_u003b_f1_u003b((&param_220), (&param_221), (&param_222), (&param_223), (&param_224), (&param_225), (&param_226), (&param_227));
        pixel = _e590;
        return;
    }
    let _e593 = unnamed_1.camera[3u];
    time_3 = _e593;
    let _e594 = world_1;
    let _e597 = world_1[1u];
    plane_13 = (_e594.xz + (vec2<f32>(0.371f, 1.033f) * _e597));
    let _e600 = plane_13;
    param_228 = floor((_e600 * 24f));
    let _e603 = hash21_u0028_vf2_u003b((&param_228));
    detail = (_e603 - 0.5f);
    let _e605 = plane_13;
    param_229 = (_e605 * 2.4f);
    let _e607 = noise2_u0028_vf2_u003b((&param_229));
    mottling = (_e607 - 0.5f);
    let _e609 = detail;
    let _e612 = mottling;
    local_23 = ((1f + (0.094f * _e609)) + (0.115f * _e612));
    let _e615 = world_1;
    let _e617 = unnamed_1.drawFlash;
    flashDist = length((_e615 - _e617.xyz));
    let _e623 = unnamed_1.drawFlash[3u];
    let _e624 = flashDist;
    let _e625 = flashDist;
    heat = (_e623 / (1f + ((_e624 * _e625) * 0.11f)));
    let _e630 = kind;
    if (_e630 == 2f) {
        let _e632 = world_1;
        p_14 = _e632.xz;
        let _e634 = p_14;
        let _e636 = time_3;
        let _e638 = time_3;
        param_230 = ((_e634 * vec2<f32>(1.9f, 9f)) + vec2<f32>((_e636 * 0.55f), (_e638 * 0.87f)));
        let _e642 = noise2_u0028_vf2_u003b((&param_230));
        wave_1 = _e642;
        let _e644 = p_14[1u];
        let _e647 = p_14[0u];
        let _e650 = time_3;
        swell = sin((((_e644 * 5f) + (_e647 * 2.1f)) + (_e650 * 2.4f)));
        let _e654 = swell;
        let _e656 = wave_1;
        let _e660 = wave_1;
        let _e663 = swell;
        wn = normalize(vec3<f32>(((0.07f * _e654) + (0.14f * (_e656 - 0.5f))), 1f, ((0.21f * (_e660 - 0.5f)) + (0.038f * _e663))));
        let _e668 = ray_1;
        let _e669 = wn;
        r_4 = reflect(_e668, _e669);
        let _e671 = wn;
        let _e672 = ray_1;
        fresnel = (0.14f + (0.78f * pow((1f - clamp(dot(_e671, -(_e672)), 0f, 1f)), 3f)));
        let _e680 = r_4;
        let _e682 = unnamed_1.sun;
        glint = pow(max(dot(_e680, _e682.xyz), 0f), 138f);
        let _e687 = rgb;
        let _e688 = wave_1;
        let _e693 = unnamed_1.fog;
        let _e696 = r_4[1u];
        let _e701 = fresnel;
        c_10 = mix((_e687 * (0.63f + (_e688 * 0.17f))), mix(_e693.xyz, vec3<f32>(0.25f, 0.49f, 0.61f), vec3(clamp((_e696 * 1.9f), 0f, 1f))), vec3(_e701));
        let _e704 = c_10;
        let _e705 = shadow_2;
        let _e709 = glint;
        let _e711 = light_6;
        let _e716 = shadow_2;
        c_10 = ((_e704 * (0.55f + (0.45f * _e705))) + ((vec3<f32>(1f, 0.725f, 0.386f) * ((_e709 * 2.1f) + (0.22f * pow(_e711, 9f)))) * _e716));
    } else {
        let _e719 = kind;
        if (_e719 == 3f) {
            let _e721 = rgb;
            c_10 = ((_e721 * 1.63f) + vec3<f32>(0.07f, 0.044f, 0.008f));
        } else {
            let _e724 = kind;
            if (_e724 == 5f) {
                let _e726 = rgb;
                let _e727 = shadow_2;
                let _e731 = heat;
                c_10 = ((_e726 * (0.76f + (0.24f * _e727))) + ((vec3<f32>(1f, 0.725f, 0.386f) * _e731) * 0.93f));
            } else {
                let _e735 = kind;
                if (_e735 == 6f) {
                    let _e737 = plane_13;
                    param_231 = (_e737 * vec2<f32>(3f, 29f));
                    let _e739 = noise2_u0028_vf2_u003b((&param_231));
                    let _e742 = local_23;
                    local_23 = (_e742 + (0.13f * (_e739 - 0.5f)));
                }
                let _e745 = n_16[1u];
                ambient_2 = mix(vec3<f32>(0.35f, 0.3f, 0.34f), vec3<f32>(0.67f, 0.774f, 0.924f), vec3((0.5f + (0.5f * _e745))));
                let _e751 = world_1[1u];
                let _e755 = ambient_2;
                ambient_2 = (_e755 * (0.84f + (0.16f * smoothstep(0f, 1.3f, _e751))));
                let _e757 = daylight;
                direct_2 = (vec3<f32>(1.04f, 0.66f, 0.314f) * _e757);
                let _e759 = kind;
                if (_e759 == 1f) {
                    let _e761 = light_6;
                    let _e764 = direct_2;
                    direct_2 = (_e764 + (vec3<f32>(0.35f, 0.25375f, 0.1351f) * pow(_e761, 3.5f)));
                    let _e766 = ambient_2;
                    ambient_2 = (_e766 * vec3<f32>(0.94f, 1.04f, 0.9f));
                }
                let _e768 = ray_1;
                let _e770 = n_16;
                let _e774 = dist_1;
                let _e778 = ambient_2;
                ambient_2 = (_e778 + ((vec3<f32>(0.122f, 0.114f, 0.106f) * max(dot(-(_e768), _e770), 0f)) * (1f - smoothstep(1f, 8f, _e774))));
                let _e780 = rgb;
                let _e781 = ambient_2;
                let _e782 = shadow_2;
                let _e783 = direct_2;
                let _e787 = local_23;
                c_10 = ((_e780 * (_e781 + (_e783 * _e782))) * _e787);
                let _e789 = kind;
                let _e790 = (_e789 == 4f);
                phi_6616_ = _e790;
                if _e790 {
                    let _e792 = n_16[1u];
                    phi_6616_ = (_e792 > 0.8f);
                }
                let _e795 = phi_6616_;
                if _e795 {
                    let _e796 = world_1;
                    param_232 = (_e796.xz * 0.54f);
                    let _e799 = noise2_u0028_vf2_u003b((&param_232));
                    let _e800 = mottling;
                    wet_1 = smoothstep(0.31f, 0.64f, (_e799 + (_e800 * 0.16f)));
                    let _e804 = n_16;
                    let _e805 = ray_1;
                    sheen = pow((1f - min(1f, abs(dot(_e804, _e805)))), 3f);
                    let _e811 = wet_1;
                    let _e814 = c_10;
                    c_10 = (_e814 * (1f - (0.23f * _e811)));
                    let _e816 = wet_1;
                    let _e818 = sheen;
                    let _e820 = detail;
                    let _e824 = c_10;
                    c_10 = (_e824 + (((vec3<f32>(0.23f, 0.273f, 0.292f) * _e816) * _e818) * (0.75f + (_e820 * 0.32f))));
                    let _e826 = shadow_2;
                    let _e828 = n_16;
                    let _e829 = h_4;
                    let _e831 = mottling;
                    let _e837 = wet_1;
                    let _e841 = c_10;
                    c_10 = (_e841 + (((vec3<f32>(1f, 0.725f, 0.386f) * _e826) * pow(max((dot(_e828, _e829) + (0.022f * _e831)), 0f), 74f)) * (0.1f + (0.64f * _e837))));
                }
                let _e843 = heat;
                let _e844 = rgb;
                let _e848 = c_10;
                c_10 = (_e848 + (((_e844 + vec3<f32>(0.22f, 0.22f, 0.22f)) * _e843) * vec3<f32>(1.45f, 0.57f, 0.12f)));
                let _e850 = shadow_2;
                let _e852 = ray_1;
                let _e853 = n_16;
                let _e860 = light_6;
                let _e862 = c_10;
                c_10 = (_e862 + (((vec3<f32>(0.26f, 0.146f, 0.07f) * _e850) * pow(max((1f - abs(dot(_e852, _e853))), 0f), 3f)) * _e860));
            }
        }
    }
    let _e866 = unnamed_1.fog[3u];
    let _e868 = dist_1;
    let _e873 = world_1[1u];
    air_1 = (1f - exp(((-(_e866) * max(0f, (_e868 - 3f))) * (0.86f + (0.14f * clamp((1f - (_e873 * 0.05f)), 0f, 1f))))));
    let _e882 = light_6;
    param_233 = _e882;
    let _e883 = hazeColor_u0028_f1_u003b((&param_233));
    airColor_1 = _e883;
    let _e884 = c_10;
    let _e885 = airColor_1;
    let _e886 = air_1;
    c_10 = mix(_e884, _e885, vec3(_e886));
    let _e889 = light_6;
    param_234 = _e889;
    let _e890 = hazeGlow_u0028_f1_u003b((&param_234));
    let _e891 = air_1;
    let _e894 = c_10;
    c_10 = (_e894 + (_e890 * (_e891 + 0.055f)));
    let _e896 = c_10;
    param_235 = _e896;
    let _e897 = ndc_8;
    param_236 = _e897;
    let _e898 = grade_u0028_vf3_u003b_vf2_u003b((&param_235), (&param_236));
    let _e900 = base_6[3u];
    let _e901 = softEdge_u0028_();
    pixel = vec4<f32>(_e898.x, _e898.y, _e898.z, (_e900 * _e901));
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
