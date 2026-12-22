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
    let _e388 = unnamed.hazeColors[1i];
    let _e390 = (*light);
    let _e393 = (*light);
    return (_e388.xyz * ((0.42f * pow(_e390, 38f)) + (0.29f * pow(_e393, 7f))));
}

fn hazeColor_u0028_f1_u003b(light_1: ptr<function, f32>) -> vec3<f32> {
    var away: f32;
    var local: f32;

    let _e389 = unnamed_1.sun;
    let _e392 = unnamed_1.sun;
    if (dot(_e389.xyz, _e392.xyz) > 0.00000000000000000001f) {
        let _e396 = (*light_1);
        local = (0.74f * (1f - pow(_e396, 4f)));
    } else {
        local = 0f;
    }
    let _e400 = local;
    away = _e400;
    let _e402 = unnamed_1.fog;
    let _e406 = unnamed.hazeColors[0i];
    let _e408 = away;
    return mix(_e402.xyz, _e406.xyz, vec3(_e408));
}

fn hash21_u0028_vf2_u003b(p: ptr<function, vec2<f32>>) -> f32 {
    var a: vec3<f32>;

    let _e387 = (*p);
    a = fract((_e387.xyx * vec3<f32>(0.1031f, 0.103f, 0.0973f)));
    let _e391 = a;
    let _e392 = a;
    let _e397 = a;
    a = (_e397 + vec3(dot(_e391, (_e392.yzx + vec3(33.33f)))));
    let _e401 = a[0u];
    let _e403 = a[1u];
    let _e406 = a[2u];
    return fract(((_e401 + _e403) * _e406));
}

fn noise2_u0028_vf2_u003b(p_1: ptr<function, vec2<f32>>) -> f32 {
    var q: vec2<f32>;
    var f: vec2<f32>;
    var param: vec2<f32>;
    var param_1: vec2<f32>;
    var param_2: vec2<f32>;
    var param_3: vec2<f32>;

    let _e392 = (*p_1);
    q = floor(_e392);
    let _e394 = (*p_1);
    f = fract(_e394);
    let _e396 = f;
    let _e397 = f;
    let _e399 = f;
    f = ((_e396 * _e397) * (vec2(3f) - (_e399 * 2f)));
    let _e404 = q;
    param = _e404;
    let _e405 = hash21_u0028_vf2_u003b((&param));
    let _e406 = q;
    param_1 = (_e406 + vec2<f32>(1f, 0f));
    let _e408 = hash21_u0028_vf2_u003b((&param_1));
    let _e410 = f[0u];
    let _e412 = q;
    param_2 = (_e412 + vec2<f32>(0f, 1f));
    let _e414 = hash21_u0028_vf2_u003b((&param_2));
    let _e415 = q;
    param_3 = (_e415 + vec2<f32>(1f, 1f));
    let _e417 = hash21_u0028_vf2_u003b((&param_3));
    let _e419 = f[0u];
    let _e422 = f[1u];
    return mix(mix(_e405, _e408, _e410), mix(_e414, _e417, _e419), _e422);
}

fn srgbToLinear_u0028_vf3_u003b(c: ptr<function, vec3<f32>>) -> vec3<f32> {
    let _e386 = (*c);
    let _e392 = (*c);
    let _e395 = (*c);
    return select(pow(((_e386 + vec3(0.055f)) / vec3(1.055f)), vec3<f32>(2.4f, 2.4f, 2.4f)), (_e392 / vec3(12.92f)), (_e395 <= vec3<f32>(0.04045f, 0.04045f, 0.04045f)));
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
    var phi_1340_: bool;
    var phi_1386_: bool;
    var phi_1518_: bool;
    var phi_1525_: bool;

    let _e418 = unnamed.cascadeSettings[2u];
    reach = _e418;
    let _e419 = reach;
    let _e421 = (NO_CONTACT_SHADOWS || (_e419 <= 0f));
    phi_1340_ = _e421;
    if !(_e421) {
        let _e423 = (*n);
        let _e424 = (*l);
        phi_1340_ = (dot(_e423, _e424) <= 0f);
    }
    let _e428 = phi_1340_;
    if _e428 {
        return 1f;
    }
    let _e429 = textureDimensions(sceneDepthTexture, 0i);
    size = vec2<f32>(vec2<i32>(_e429));
    let _e433 = unnamed.cameraViewProjection;
    let _e434 = (*p_2);
    origin = (_e433 * vec4<f32>(_e434.x, _e434.y, _e434.z, 1f));
    let _e441 = unnamed.cameraViewProjection;
    let _e442 = (*l);
    let _e443 = reach;
    let _e444 = (_e442 * _e443);
    delta = (_e441 * vec4<f32>(_e444.x, _e444.y, _e444.z, 0f));
    let _e450 = origin;
    let _e451 = delta;
    end = (_e450 + _e451);
    let _e454 = origin[3u];
    let _e455 = (_e454 <= 0f);
    phi_1386_ = _e455;
    if !(_e455) {
        let _e458 = end[3u];
        phi_1386_ = (_e458 <= 0f);
    }
    let _e461 = phi_1386_;
    if _e461 {
        return 1f;
    }
    let _e462 = origin;
    let _e465 = origin[3u];
    screen = (_e462.xy / vec2(_e465));
    let _e468 = end;
    let _e471 = end[3u];
    let _e474 = screen;
    let _e476 = size;
    pixels = length((((_e468.xy / vec2(_e471)) - _e474) * (_e476 * 0.5f)));
    let _e480 = pixels;
    if (_e480 <= 1f) {
        return 1f;
    }
    let _e482 = pixels;
    weight = smoothstep(1f, 4f, _e482);
    let _e484 = (*dpdx_);
    let _e485 = (*dpdy_);
    plane = cross(_e484, _e485);
    let _e487 = plane;
    let _e488 = plane;
    area = dot(_e487, _e488);
    let _e490 = area;
    if (_e490 > 0.00000000000000000001f) {
        let _e492 = plane;
        let _e493 = area;
        local_1 = (_e492 * inverseSqrt(_e493));
    } else {
        let _e496 = (*n);
        local_1 = _e496;
    }
    let _e497 = local_1;
    plane = _e497;
    let _e498 = plane;
    let _e499 = (*l);
    if (dot(_e498, _e499) < 0f) {
        let _e502 = plane;
        plane = -(_e502);
    }
    let _e504 = reach;
    let _e506 = (*dpdx_);
    let _e508 = (*dpdy_);
    clearance = max((0.01f * _e504), (0.1f * min(length(_e506), length(_e508))));
    let _e513 = origin;
    let _e515 = unnamed.cameraViewProjection;
    let _e516 = plane;
    let _e517 = reach;
    let _e519 = (_e516 * (0.02f * _e517));
    start = (_e513 + (_e515 * vec4<f32>(_e519.x, _e519.y, _e519.z, 0f)));
    k = 1i;
    loop {
        let _e526 = k;
        if (_e526 <= 8i) {
            let _e528 = k;
            t = (f32(_e528) / 8f);
            let _e531 = start;
            let _e532 = delta;
            let _e533 = t;
            clip = (_e531 + (_e532 * _e533));
            let _e537 = clip[3u];
            if (_e537 <= 0f) {
                break;
            }
            let _e539 = clip;
            let _e542 = clip[3u];
            ndc = (_e539.xyz / vec3(_e542));
            let _e545 = ndc;
            let _e549 = any((abs(_e545.xy) > vec2<f32>(1f, 1f)));
            phi_1518_ = _e549;
            if !(_e549) {
                let _e552 = ndc[2u];
                phi_1518_ = (_e552 < 0f);
            }
            let _e555 = phi_1518_;
            phi_1525_ = _e555;
            if !(_e555) {
                let _e558 = ndc[2u];
                phi_1525_ = (_e558 > 1f);
            }
            let _e561 = phi_1525_;
            if _e561 {
                break;
            }
            let _e562 = ndc;
            let _e567 = size;
            let _e569 = size;
            let _e576 = size;
            uv = ((floor(clamp((((_e562.xy * 0.5f) + vec2(0.5f)) * _e567), vec2<f32>(0f, 0f), (_e569 - vec2(1f)))) + vec2(0.5f)) / _e576);
            let _e578 = uv;
            center = ((_e578 * 2f) - vec2(1f));
            let _e583 = uv[1u];
            uv[1u] = (1f - _e583);
            let _e586 = uv;
            let _e587 = textureSampleLevel(sceneDepthTexture, sceneDepthSampler, _e586, 0f);
            d = _e587.x;
            let _e589 = d;
            let _e591 = ndc[2u];
            if (_e589 >= _e591) {
                continue;
            }
            let _e593 = uv;
            let _e594 = size;
            let _e596 = gl_FragCoord_1;
            offset = ((_e593 * _e594) - _e596.xy);
            let _e600 = gl_FragCoord_1[2u];
            let _e601 = (*depthSlope);
            let _e602 = offset;
            expected = (_e600 + dot(_e601, _e602));
            let _e605 = d;
            let _e606 = expected;
            let _e610 = offset[0u];
            let _e614 = offset[1u];
            if (abs((_e605 - _e606)) <= (0.0000004f * ((1f + abs(_e610)) + abs(_e614)))) {
                continue;
            }
            let _e620 = unnamed.cameraInverse;
            let _e621 = center;
            let _e622 = d;
            hit = (_e620 * vec4<f32>(_e621.x, _e621.y, _e622, 1f));
            let _e628 = hit[3u];
            let _e629 = hit;
            let _e632 = (_e629.xyz / vec3(_e628));
            hit[0u] = _e632.x;
            hit[1u] = _e632.y;
            hit[2u] = _e632.z;
            let _e639 = hit;
            let _e641 = (*p_2);
            let _e643 = plane;
            let _e645 = clearance;
            if (dot((_e639.xyz - _e641), _e643) <= _e645) {
                continue;
            }
            let _e647 = (*p_2);
            let _e648 = plane;
            let _e650 = (*l);
            let _e651 = t;
            let _e654 = reach;
            q_1 = (_e647 + (((_e648 * 0.02f) + (_e650 * _e651)) * _e654));
            let _e658 = unnamed_1.camera;
            let _e660 = q_1;
            let _e663 = unnamed_1.camera;
            let _e665 = hit;
            gap = (distance(_e658.xyz, _e660) - distance(_e663.xyz, _e665.xyz));
            let _e669 = gap;
            let _e670 = reach;
            let _e673 = gap;
            let _e674 = reach;
            if ((_e669 > (0.01f * _e670)) && (_e673 < _e674)) {
                let _e677 = k;
                let _e681 = weight;
                return mix(1f, (f32((_e677 - 1i)) / 8f), _e681);
            }
            continue;
        } else {
            break;
        }
        continuing {
            let _e683 = k;
            k = (_e683 + 1i);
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

    let _e445 = (*i);
    let _e448 = unnamed.cascadeTexels[_e445];
    texel = _e448;
    let _e451 = unnamed.cascadeView[3u];
    count = _e451;
    let _e452 = textureDimensions(shadowMapTexture, 0i);
    size_1 = f32(vec2<i32>(_e452).y);
    let _e458 = unnamed.cascadeSettings[1u];
    let _e459 = texel;
    let _e460 = size_1;
    let _e463 = size_1;
    radius = max((_e458 / (_e459 * _e460)), (1.5f / _e463));
    let _e466 = (*i);
    let _e469 = unnamed.cascadeMatrices[_e466];
    m = _e469;
    let _e470 = m;
    let _e471 = (*p_3);
    let _e472 = (*n_1);
    let _e473 = texel;
    let _e476 = (_e471 + (_e472 * (1.4f * _e473)));
    c_1 = (_e470 * vec4<f32>(_e476.x, _e476.y, _e476.z, 1f));
    let _e482 = m;
    let _e483 = (*dpdx_1);
    ex = (_e482 * vec4<f32>(_e483.x, _e483.y, _e483.z, 0f)).xyz;
    let _e490 = m;
    let _e491 = (*dpdy_1);
    ey = (_e490 * vec4<f32>(_e491.x, _e491.y, _e491.z, 0f)).xyz;
    let _e498 = ex;
    ux = (_e498.xy * 0.5f);
    let _e501 = ey;
    uy = (_e501.xy * 0.5f);
    let _e504 = c_1;
    uv_1 = ((_e504.xy * 0.5f) + vec2(0.5f));
    let _e510 = uv_1[1u];
    uv_1[1u] = (1f - _e510);
    let _e514 = ux[1u];
    ux[1u] = -(_e514);
    let _e518 = uy[1u];
    uy[1u] = -(_e518);
    let _e522 = ux[0u];
    let _e524 = uy[1u];
    let _e527 = ux[1u];
    let _e529 = uy[0u];
    det = ((_e522 * _e524) - (_e527 * _e529));
    let _e532 = det;
    if (abs(_e532) > 0.00000000000001f) {
        let _e536 = ex[2u];
        let _e538 = uy[1u];
        let _e541 = ey[2u];
        let _e543 = ux[1u];
        let _e547 = ey[2u];
        let _e549 = ux[0u];
        let _e552 = ex[2u];
        let _e554 = uy[0u];
        let _e558 = det;
        local_2 = (vec2<f32>(((_e536 * _e538) - (_e541 * _e543)), ((_e547 * _e549) - (_e552 * _e554))) / vec2(_e558));
    } else {
        local_2 = vec2<f32>(0f, 0f);
    }
    let _e561 = local_2;
    slope = _e561;
    let _e562 = radius;
    let _e564 = texel;
    let _e566 = size_1;
    let _e568 = (*i);
    let _e571 = unnamed.cascadeDepths[_e568];
    limit = ((((4f * _e562) * _e564) * _e566) / _e571);
    let _e574 = c_1[2u];
    let _e575 = texel;
    let _e577 = (*i);
    let _e580 = unnamed.cascadeDepths[_e577];
    let _e583 = slope;
    let _e585 = size_1;
    let _e587 = limit;
    z = ((_e574 - ((0.6f * _e575) / _e580)) - min((length(_e583) / _e585), _e587));
    let _e590 = size_1;
    lo = vec2((0.5f / _e590));
    let _e593 = lo;
    hi = (vec2<f32>(1f, 1f) - _e593);
    v = 0f;
    let _e595 = radius;
    offset_1 = (vec2<f32>(-0.326f, -0.406f) * _e595);
    let _e597 = uv_1;
    let _e598 = offset_1;
    let _e600 = lo;
    let _e601 = hi;
    q_2 = clamp((_e597 + _e598), _e600, _e601);
    let _e603 = z;
    let _e604 = slope;
    let _e605 = offset_1;
    let _e607 = limit;
    let _e609 = limit;
    plane_1 = (_e603 + clamp(dot(_e604, _e605), -(_e607), _e609));
    let _e612 = plane_1;
    let _e613 = (*i);
    let _e616 = q_2[0u];
    let _e618 = count;
    let _e621 = q_2[1u];
    let _e623 = textureSampleLevel(shadowMapTexture, shadowMapSampler, vec2<f32>(((f32(_e613) + _e616) / _e618), _e621), 0f);
    let _e626 = v;
    v = (_e626 + step(_e612, _e623.x));
    let _e628 = radius;
    offset_2 = (vec2<f32>(-0.84f, -0.074f) * _e628);
    let _e630 = uv_1;
    let _e631 = offset_2;
    let _e633 = lo;
    let _e634 = hi;
    q_3 = clamp((_e630 + _e631), _e633, _e634);
    let _e636 = z;
    let _e637 = slope;
    let _e638 = offset_2;
    let _e640 = limit;
    let _e642 = limit;
    plane_2 = (_e636 + clamp(dot(_e637, _e638), -(_e640), _e642));
    let _e645 = plane_2;
    let _e646 = (*i);
    let _e649 = q_3[0u];
    let _e651 = count;
    let _e654 = q_3[1u];
    let _e656 = textureSampleLevel(shadowMapTexture, shadowMapSampler, vec2<f32>(((f32(_e646) + _e649) / _e651), _e654), 0f);
    let _e659 = v;
    v = (_e659 + step(_e645, _e656.x));
    let _e661 = radius;
    offset_3 = (vec2<f32>(-0.696f, 0.457f) * _e661);
    let _e663 = uv_1;
    let _e664 = offset_3;
    let _e666 = lo;
    let _e667 = hi;
    q_4 = clamp((_e663 + _e664), _e666, _e667);
    let _e669 = z;
    let _e670 = slope;
    let _e671 = offset_3;
    let _e673 = limit;
    let _e675 = limit;
    plane_3 = (_e669 + clamp(dot(_e670, _e671), -(_e673), _e675));
    let _e678 = plane_3;
    let _e679 = (*i);
    let _e682 = q_4[0u];
    let _e684 = count;
    let _e687 = q_4[1u];
    let _e689 = textureSampleLevel(shadowMapTexture, shadowMapSampler, vec2<f32>(((f32(_e679) + _e682) / _e684), _e687), 0f);
    let _e692 = v;
    v = (_e692 + step(_e678, _e689.x));
    let _e694 = radius;
    offset_4 = (vec2<f32>(-0.203f, 0.621f) * _e694);
    let _e696 = uv_1;
    let _e697 = offset_4;
    let _e699 = lo;
    let _e700 = hi;
    q_5 = clamp((_e696 + _e697), _e699, _e700);
    let _e702 = z;
    let _e703 = slope;
    let _e704 = offset_4;
    let _e706 = limit;
    let _e708 = limit;
    plane_4 = (_e702 + clamp(dot(_e703, _e704), -(_e706), _e708));
    let _e711 = plane_4;
    let _e712 = (*i);
    let _e715 = q_5[0u];
    let _e717 = count;
    let _e720 = q_5[1u];
    let _e722 = textureSampleLevel(shadowMapTexture, shadowMapSampler, vec2<f32>(((f32(_e712) + _e715) / _e717), _e720), 0f);
    let _e725 = v;
    v = (_e725 + step(_e711, _e722.x));
    let _e727 = radius;
    offset_5 = (vec2<f32>(0.962f, -0.195f) * _e727);
    let _e729 = uv_1;
    let _e730 = offset_5;
    let _e732 = lo;
    let _e733 = hi;
    q_6 = clamp((_e729 + _e730), _e732, _e733);
    let _e735 = z;
    let _e736 = slope;
    let _e737 = offset_5;
    let _e739 = limit;
    let _e741 = limit;
    plane_5 = (_e735 + clamp(dot(_e736, _e737), -(_e739), _e741));
    let _e744 = plane_5;
    let _e745 = (*i);
    let _e748 = q_6[0u];
    let _e750 = count;
    let _e753 = q_6[1u];
    let _e755 = textureSampleLevel(shadowMapTexture, shadowMapSampler, vec2<f32>(((f32(_e745) + _e748) / _e750), _e753), 0f);
    let _e758 = v;
    v = (_e758 + step(_e744, _e755.x));
    let _e760 = radius;
    offset_6 = (vec2<f32>(0.473f, -0.48f) * _e760);
    let _e762 = uv_1;
    let _e763 = offset_6;
    let _e765 = lo;
    let _e766 = hi;
    q_7 = clamp((_e762 + _e763), _e765, _e766);
    let _e768 = z;
    let _e769 = slope;
    let _e770 = offset_6;
    let _e772 = limit;
    let _e774 = limit;
    plane_6 = (_e768 + clamp(dot(_e769, _e770), -(_e772), _e774));
    let _e777 = plane_6;
    let _e778 = (*i);
    let _e781 = q_7[0u];
    let _e783 = count;
    let _e786 = q_7[1u];
    let _e788 = textureSampleLevel(shadowMapTexture, shadowMapSampler, vec2<f32>(((f32(_e778) + _e781) / _e783), _e786), 0f);
    let _e791 = v;
    v = (_e791 + step(_e777, _e788.x));
    let _e793 = radius;
    offset_7 = (vec2<f32>(0.519f, 0.767f) * _e793);
    let _e795 = uv_1;
    let _e796 = offset_7;
    let _e798 = lo;
    let _e799 = hi;
    q_8 = clamp((_e795 + _e796), _e798, _e799);
    let _e801 = z;
    let _e802 = slope;
    let _e803 = offset_7;
    let _e805 = limit;
    let _e807 = limit;
    plane_7 = (_e801 + clamp(dot(_e802, _e803), -(_e805), _e807));
    let _e810 = plane_7;
    let _e811 = (*i);
    let _e814 = q_8[0u];
    let _e816 = count;
    let _e819 = q_8[1u];
    let _e821 = textureSampleLevel(shadowMapTexture, shadowMapSampler, vec2<f32>(((f32(_e811) + _e814) / _e816), _e819), 0f);
    let _e824 = v;
    v = (_e824 + step(_e810, _e821.x));
    let _e826 = radius;
    offset_8 = (vec2<f32>(0.185f, -0.893f) * _e826);
    let _e828 = uv_1;
    let _e829 = offset_8;
    let _e831 = lo;
    let _e832 = hi;
    q_9 = clamp((_e828 + _e829), _e831, _e832);
    let _e834 = z;
    let _e835 = slope;
    let _e836 = offset_8;
    let _e838 = limit;
    let _e840 = limit;
    plane_8 = (_e834 + clamp(dot(_e835, _e836), -(_e838), _e840));
    let _e843 = plane_8;
    let _e844 = (*i);
    let _e847 = q_9[0u];
    let _e849 = count;
    let _e852 = q_9[1u];
    let _e854 = textureSampleLevel(shadowMapTexture, shadowMapSampler, vec2<f32>(((f32(_e844) + _e847) / _e849), _e852), 0f);
    let _e857 = v;
    v = (_e857 + step(_e843, _e854.x));
    let _e859 = radius;
    offset_9 = (vec2<f32>(0.507f, 0.064f) * _e859);
    let _e861 = uv_1;
    let _e862 = offset_9;
    let _e864 = lo;
    let _e865 = hi;
    q_10 = clamp((_e861 + _e862), _e864, _e865);
    let _e867 = z;
    let _e868 = slope;
    let _e869 = offset_9;
    let _e871 = limit;
    let _e873 = limit;
    plane_9 = (_e867 + clamp(dot(_e868, _e869), -(_e871), _e873));
    let _e876 = plane_9;
    let _e877 = (*i);
    let _e880 = q_10[0u];
    let _e882 = count;
    let _e885 = q_10[1u];
    let _e887 = textureSampleLevel(shadowMapTexture, shadowMapSampler, vec2<f32>(((f32(_e877) + _e880) / _e882), _e885), 0f);
    let _e890 = v;
    v = (_e890 + step(_e876, _e887.x));
    let _e892 = radius;
    offset_10 = (vec2<f32>(0.896f, 0.412f) * _e892);
    let _e894 = uv_1;
    let _e895 = offset_10;
    let _e897 = lo;
    let _e898 = hi;
    q_11 = clamp((_e894 + _e895), _e897, _e898);
    let _e900 = z;
    let _e901 = slope;
    let _e902 = offset_10;
    let _e904 = limit;
    let _e906 = limit;
    plane_10 = (_e900 + clamp(dot(_e901, _e902), -(_e904), _e906));
    let _e909 = plane_10;
    let _e910 = (*i);
    let _e913 = q_11[0u];
    let _e915 = count;
    let _e918 = q_11[1u];
    let _e920 = textureSampleLevel(shadowMapTexture, shadowMapSampler, vec2<f32>(((f32(_e910) + _e913) / _e915), _e918), 0f);
    let _e923 = v;
    v = (_e923 + step(_e909, _e920.x));
    let _e925 = radius;
    offset_11 = (vec2<f32>(-0.322f, -0.933f) * _e925);
    let _e927 = uv_1;
    let _e928 = offset_11;
    let _e930 = lo;
    let _e931 = hi;
    q_12 = clamp((_e927 + _e928), _e930, _e931);
    let _e933 = z;
    let _e934 = slope;
    let _e935 = offset_11;
    let _e937 = limit;
    let _e939 = limit;
    plane_11 = (_e933 + clamp(dot(_e934, _e935), -(_e937), _e939));
    let _e942 = plane_11;
    let _e943 = (*i);
    let _e946 = q_12[0u];
    let _e948 = count;
    let _e951 = q_12[1u];
    let _e953 = textureSampleLevel(shadowMapTexture, shadowMapSampler, vec2<f32>(((f32(_e943) + _e946) / _e948), _e951), 0f);
    let _e956 = v;
    v = (_e956 + step(_e942, _e953.x));
    let _e958 = radius;
    offset_12 = (vec2<f32>(-0.792f, -0.598f) * _e958);
    let _e960 = uv_1;
    let _e961 = offset_12;
    let _e963 = lo;
    let _e964 = hi;
    q_13 = clamp((_e960 + _e961), _e963, _e964);
    let _e966 = z;
    let _e967 = slope;
    let _e968 = offset_12;
    let _e970 = limit;
    let _e972 = limit;
    plane_12 = (_e966 + clamp(dot(_e967, _e968), -(_e970), _e972));
    let _e975 = plane_12;
    let _e976 = (*i);
    let _e979 = q_13[0u];
    let _e981 = count;
    let _e984 = q_13[1u];
    let _e986 = textureSampleLevel(shadowMapTexture, shadowMapSampler, vec2<f32>(((f32(_e976) + _e979) / _e981), _e984), 0f);
    let _e989 = v;
    v = (_e989 + step(_e975, _e986.x));
    let _e991 = v;
    return (_e991 / 12f);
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

    let _e409 = (*p_4);
    let _e411 = unnamed_1.camera;
    let _e415 = unnamed.cascadeView;
    depth = dot((_e409 - _e411.xyz), _e415.xyz);
    let _e420 = unnamed.cascadeView[3u];
    count_1 = i32(_e420);
    let _e424 = unnamed.cascadeSettings[3u];
    previous = _e424;
    i_1 = 0i;
    loop {
        let _e425 = i_1;
        if (_e425 < 4i) {
            let _e427 = i_1;
            let _e428 = count_1;
            if (_e427 >= _e428) {
                break;
            }
            let _e430 = i_1;
            let _e433 = unnamed.cascadeSplits[_e430];
            split = _e433;
            let _e434 = depth;
            let _e435 = split;
            if (_e434 <= _e435) {
                let _e437 = i_1;
                param_4 = _e437;
                let _e438 = (*p_4);
                param_5 = _e438;
                let _e439 = (*n_2);
                param_6 = _e439;
                let _e440 = (*dpdx_2);
                param_7 = _e440;
                let _e441 = (*dpdy_2);
                param_8 = _e441;
                let _e442 = cascadeVisibility_u0028_i1_u003b_vf3_u003b_vf3_u003b_vf3_u003b_vf3_u003b((&param_4), (&param_5), (&param_6), (&param_7), (&param_8));
                v_1 = _e442;
                let _e443 = split;
                let _e444 = previous;
                let _e448 = unnamed.cascadeSettings[0u];
                band = ((_e443 - _e444) * _e448);
                let _e450 = band;
                if (_e450 > 0f) {
                    let _e452 = split;
                    let _e453 = band;
                    let _e455 = split;
                    let _e456 = depth;
                    local_3 = smoothstep((_e452 - _e453), _e455, _e456);
                } else {
                    local_3 = 0f;
                }
                let _e458 = local_3;
                f_1 = _e458;
                let _e459 = f_1;
                if (_e459 > 0f) {
                    let _e461 = v_1;
                    let _e462 = i_1;
                    let _e464 = count_1;
                    if ((_e462 + 1i) < _e464) {
                        let _e466 = i_1;
                        param_9 = (_e466 + 1i);
                        let _e468 = (*p_4);
                        param_10 = _e468;
                        let _e469 = (*n_2);
                        param_11 = _e469;
                        let _e470 = (*dpdx_2);
                        param_12 = _e470;
                        let _e471 = (*dpdy_2);
                        param_13 = _e471;
                        let _e472 = cascadeVisibility_u0028_i1_u003b_vf3_u003b_vf3_u003b_vf3_u003b_vf3_u003b((&param_9), (&param_10), (&param_11), (&param_12), (&param_13));
                        local_4 = _e472;
                    } else {
                        local_4 = 1f;
                    }
                    let _e473 = local_4;
                    let _e474 = f_1;
                    v_1 = mix(_e461, _e473, _e474);
                }
                let _e476 = v_1;
                return _e476;
            }
            let _e477 = split;
            previous = _e477;
            continue;
        } else {
            break;
        }
        continuing {
            let _e478 = i_1;
            i_1 = (_e478 + 1i);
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
    var phi_388_: bool;
    var phi_395_: bool;

    let _e393 = (*p_5);
    let _e395 = (*p_5);
    edge = min(_e393.xy, (vec2(1f) - _e395.xy));
    let _e401 = edge[0u];
    let _e403 = edge[1u];
    fade = smoothstep(0f, 0.065f, min(_e401, _e403));
    let _e406 = fade;
    let _e407 = (_e406 == 0f);
    phi_388_ = _e407;
    if !(_e407) {
        let _e410 = (*p_5)[2u];
        phi_388_ = (_e410 < 0f);
    }
    let _e413 = phi_388_;
    phi_395_ = _e413;
    if !(_e413) {
        let _e416 = (*p_5)[2u];
        phi_395_ = (_e416 > 1f);
    }
    let _e419 = phi_395_;
    if _e419 {
        return 1f;
    }
    let _e420 = textureDimensions(shadowMapTexture, 0i);
    d_1 = (vec2(0.78f) / vec2<f32>(vec2<i32>(_e420)));
    let _e426 = (*p_5)[2u];
    z_1 = (_e426 - 0.00024f);
    let _e428 = z_1;
    let _e429 = (*p_5);
    let _e431 = textureSample(shadowMapTexture, shadowMapSampler, _e429.xy);
    v_2 = step(_e428, _e431.x);
    let _e434 = d_1;
    a_1 = (_e434 * vec2<f32>(0.53f, 1.23f));
    let _e436 = d_1;
    b = (_e436 * vec2<f32>(1.23f, -0.53f));
    let _e438 = z_1;
    let _e439 = (*p_5);
    let _e441 = a_1;
    let _e443 = textureSample(shadowMapTexture, shadowMapSampler, (_e439.xy + _e441));
    let _e446 = z_1;
    let _e447 = (*p_5);
    let _e449 = a_1;
    let _e451 = textureSample(shadowMapTexture, shadowMapSampler, (_e447.xy - _e449));
    let _e455 = v_2;
    v_2 = (_e455 + (step(_e438, _e443.x) + step(_e446, _e451.x)));
    let _e457 = z_1;
    let _e458 = (*p_5);
    let _e460 = b;
    let _e462 = textureSample(shadowMapTexture, shadowMapSampler, (_e458.xy + _e460));
    let _e465 = z_1;
    let _e466 = (*p_5);
    let _e468 = b;
    let _e470 = textureSample(shadowMapTexture, shadowMapSampler, (_e466.xy - _e468));
    let _e474 = v_2;
    v_2 = (_e474 + (step(_e457, _e462.x) + step(_e465, _e470.x)));
    let _e476 = v_2;
    let _e478 = fade;
    return mix(1f, (_e476 * 0.2f), _e478);
}

fn cloudCover_u0028_vf2_u003b_f1_u003b_vf4_u003b_vf4_u003b(xz: ptr<function, vec2<f32>>, time: ptr<function, f32>, layer: ptr<function, vec4<f32>>, motion: ptr<function, vec4<f32>>) -> f32 {
    var p_6: vec2<f32>;
    var n_3: f32;
    var param_14: vec2<f32>;
    var param_15: vec2<f32>;
    var param_16: vec2<f32>;

    let _e394 = (*xz);
    let _e395 = (*motion);
    let _e397 = (*time);
    let _e401 = (*motion)[2u];
    p_6 = ((_e394 - (_e395.xy * _e397)) / vec2(_e401));
    let _e404 = p_6;
    param_14 = _e404;
    let _e405 = noise2_u0028_vf2_u003b((&param_14));
    let _e407 = p_6;
    param_15 = ((_e407 * 2.03f) + vec2(7.1f));
    let _e411 = noise2_u0028_vf2_u003b((&param_15));
    let _e414 = p_6;
    param_16 = ((_e414 * 4.11f) + vec2(2.3f));
    let _e418 = noise2_u0028_vf2_u003b((&param_16));
    n_3 = (((0.5f * _e405) + (0.3f * _e411)) + (0.2f * _e418));
    let _e422 = (*layer)[2u];
    let _e426 = (*layer)[2u];
    let _e429 = n_3;
    return smoothstep(((1f - _e422) - 0.12f), ((1f - _e426) + 0.12f), _e429);
}

fn cloudShadow_u0028_vf3_u003b_vf3_u003b_f1_u003b_vf4_u003b_vf4_u003b(p_7: ptr<function, vec3<f32>>, l_1: ptr<function, vec3<f32>>, time_1: ptr<function, f32>, layer_1: ptr<function, vec4<f32>>, motion_1: ptr<function, vec4<f32>>) -> f32 {
    var t_1: f32;
    var depth_1: f32;
    var param_17: vec2<f32>;
    var param_18: f32;
    var param_19: vec4<f32>;
    var param_20: vec4<f32>;
    var phi_1827_: bool;
    var phi_1834_: bool;
    var phi_1841_: bool;

    phi_1827_ = NO_CLOUD_SHADOWS;
    if !(NO_CLOUD_SHADOWS) {
        let _e398 = (*layer_1)[1u];
        phi_1827_ = (_e398 <= 0f);
    }
    let _e401 = phi_1827_;
    phi_1834_ = _e401;
    if !(_e401) {
        let _e404 = (*motion_1)[3u];
        phi_1834_ = (_e404 <= 0f);
    }
    let _e407 = phi_1834_;
    phi_1841_ = _e407;
    if !(_e407) {
        let _e410 = (*l_1)[1u];
        phi_1841_ = (_e410 <= 0.01f);
    }
    let _e413 = phi_1841_;
    if _e413 {
        return 1f;
    }
    let _e415 = (*layer_1)[0u];
    let _e417 = (*layer_1)[1u];
    let _e421 = (*p_7)[1u];
    let _e424 = (*l_1)[1u];
    t_1 = (((_e415 + (0.5f * _e417)) - _e421) / _e424);
    let _e426 = t_1;
    if (_e426 <= 0f) {
        return 1f;
    }
    let _e428 = (*p_7);
    let _e430 = (*l_1);
    let _e432 = t_1;
    param_17 = (_e428.xz + (_e430.xz * _e432));
    let _e435 = (*time_1);
    param_18 = _e435;
    let _e436 = (*layer_1);
    param_19 = _e436;
    let _e437 = (*motion_1);
    param_20 = _e437;
    let _e438 = cloudCover_u0028_vf2_u003b_f1_u003b_vf4_u003b_vf4_u003b((&param_17), (&param_18), (&param_19), (&param_20));
    let _e440 = (*layer_1)[3u];
    let _e443 = (*layer_1)[1u];
    let _e447 = (*l_1)[1u];
    depth_1 = ((((_e438 * _e440) * _e443) * 0.6f) / _e447);
    let _e449 = depth_1;
    let _e453 = (*motion_1)[3u];
    return mix(1f, exp(-(_e449)), _e453);
}

fn unitOr_u0028_vf3_u003b_vf3_u003b(v_3: ptr<function, vec3<f32>>, fallback: ptr<function, vec3<f32>>) -> vec3<f32> {
    var length2_: f32;
    var local_5: vec3<f32>;

    let _e389 = (*v_3);
    let _e390 = (*v_3);
    length2_ = dot(_e389, _e390);
    let _e392 = length2_;
    if (_e392 > 0.00000000000000000001f) {
        let _e394 = (*v_3);
        let _e395 = length2_;
        local_5 = (_e394 * inverseSqrt(_e395));
    } else {
        let _e398 = (*fallback);
        local_5 = _e398;
    }
    let _e399 = local_5;
    return _e399;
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
    var mapped: f32;
    var param_34: vec3<f32>;
    var param_35: vec3<f32>;
    var param_36: vec3<f32>;
    var param_37: vec3<f32>;
    var local_7: f32;
    var param_38: vec3<f32>;
    var param_39: vec3<f32>;
    var param_40: vec3<f32>;
    var param_41: vec3<f32>;
    var param_42: vec3<f32>;
    var param_43: vec2<f32>;
    var phi_1947_: bool;

    let _e421 = unnamed_1.sun;
    param_21 = _e421.xyz;
    param_22 = vec3<f32>(0f, 0f, 0f);
    let _e423 = unitOr_u0028_vf3_u003b_vf3_u003b((&param_21), (&param_22));
    l_2 = _e423;
    let _e424 = world_1;
    param_23 = _e424;
    let _e425 = l_2;
    param_24 = _e425;
    let _e428 = unnamed_1.camera[3u];
    param_25 = _e428;
    let _e430 = unnamed.cloudLayer;
    param_26 = _e430;
    let _e432 = unnamed.cloudMotion;
    param_27 = _e432;
    let _e433 = cloudShadow_u0028_vf3_u003b_vf3_u003b_f1_u003b_vf4_u003b_vf4_u003b((&param_23), (&param_24), (&param_25), (&param_26), (&param_27));
    clouds = _e433;
    phi_1947_ = NO_CASCADES;
    if !(NO_CASCADES) {
        let _e437 = unnamed.cascadeView[3u];
        phi_1947_ = (_e437 < 0.5f);
    }
    let _e440 = phi_1947_;
    if _e440 {
        let _e442 = unnamed_1.drawLightProjection;
        let _e443 = world_1;
        let _e444 = surfaceNormal_1;
        let _e446 = (_e443 + (_e444 * 0.022f));
        shadowCoord = (_e442 * vec4<f32>(_e446.x, _e446.y, _e446.z, 1f)).xyz;
        let _e453 = shadowCoord;
        let _e457 = ((_e453.xy * vec2<f32>(0.5f, -0.5f)) + vec2(0.5f));
        shadowCoord[0u] = _e457.x;
        shadowCoord[1u] = _e457.y;
        let _e462 = (*through);
        if (_e462 > 0f) {
            let _e464 = shadowCoord;
            let _e466 = unnamed_1.drawLightProjection;
            let _e467 = l_2;
            let _e468 = (*through);
            let _e469 = (_e467 * _e468);
            param_28 = (_e464 + ((_e466 * vec4<f32>(_e469.x, _e469.y, _e469.z, 0f)).xyz * vec3<f32>(0.5f, -0.5f, 1f)));
            let _e478 = visibility_u0028_vf3_u003b((&param_28));
            let _e479 = clouds;
            return (_e478 * _e479);
        }
        let _e481 = shadowCoord;
        param_29 = _e481;
        let _e482 = visibility_u0028_vf3_u003b((&param_29));
        let _e483 = clouds;
        return (_e482 * _e483);
    }
    let _e485 = (*n_4);
    let _e486 = l_2;
    if (dot(_e485, _e486) < 0f) {
        let _e489 = (*n_4);
        local_6 = -(_e489);
    } else {
        let _e491 = (*n_4);
        local_6 = _e491;
    }
    let _e492 = local_6;
    b_1 = _e492;
    let _e493 = (*through);
    if (_e493 > 0f) {
        let _e495 = world_1;
        let _e496 = l_2;
        let _e497 = (*through);
        param_30 = (_e495 + (_e496 * _e497));
        let _e500 = b_1;
        param_31 = _e500;
        let _e501 = (*dpdx_3);
        param_32 = _e501;
        let _e502 = (*dpdy_3);
        param_33 = _e502;
        let _e503 = cascadedVisibility_u0028_vf3_u003b_vf3_u003b_vf3_u003b_vf3_u003b((&param_30), (&param_31), (&param_32), (&param_33));
        let _e504 = clouds;
        return (_e503 * _e504);
    }
    let _e506 = world_1;
    param_34 = _e506;
    let _e507 = b_1;
    param_35 = _e507;
    let _e508 = (*dpdx_3);
    param_36 = _e508;
    let _e509 = (*dpdy_3);
    param_37 = _e509;
    let _e510 = cascadedVisibility_u0028_vf3_u003b_vf3_u003b_vf3_u003b_vf3_u003b((&param_34), (&param_35), (&param_36), (&param_37));
    mapped = _e510;
    let _e511 = mapped;
    if (_e511 > 0f) {
        let _e513 = mapped;
        let _e514 = world_1;
        param_38 = _e514;
        let _e515 = b_1;
        param_39 = _e515;
        let _e516 = l_2;
        param_40 = _e516;
        let _e517 = (*dpdx_3);
        param_41 = _e517;
        let _e518 = (*dpdy_3);
        param_42 = _e518;
        let _e519 = (*depthSlope_1);
        param_43 = _e519;
        let _e520 = contactShadow_u0028_vf3_u003b_vf3_u003b_vf3_u003b_vf3_u003b_vf3_u003b_vf2_u003b((&param_38), (&param_39), (&param_40), (&param_41), (&param_42), (&param_43));
        let _e522 = clouds;
        local_7 = ((_e513 * _e520) * _e522);
    } else {
        local_7 = 0f;
    }
    let _e524 = local_7;
    return _e524;
}

fn debugDraw_u0028_() -> i32 {
    let _e386 = surfaceMode[2u];
    return i32(_e386);
}

fn linearToSrgb_u0028_vf3_u003b(c_2: ptr<function, vec3<f32>>) -> vec3<f32> {
    let _e386 = (*c_2);
    (*c_2) = clamp(_e386, vec3(0f), vec3(1f));
    let _e390 = (*c_2);
    let _e395 = (*c_2);
    let _e397 = (*c_2);
    return select(((pow(_e390, vec3<f32>(0.41666666f, 0.41666666f, 0.41666666f)) * 1.055f) - vec3(0.055f)), (_e395 * 12.92f), (_e397 <= vec3<f32>(0.0031308f, 0.0031308f, 0.0031308f)));
}

fn debugPixel_u0028_i1_u003b_vf3_u003b_vf3_u003b_f1_u003b_vf3_u003b_vf3_u003b_vf3_u003b_f1_u003b(view: ptr<function, i32>, base: ptr<function, vec3<f32>>, n_5: ptr<function, vec3<f32>>, roughness: ptr<function, f32>, direct: ptr<function, vec3<f32>>, indirect: ptr<function, vec3<f32>>, reflection: ptr<function, vec3<f32>>, shadow: ptr<function, f32>) -> vec4<f32> {
    var c_3: vec3<f32>;
    var param_44: vec3<f32>;
    var id: u32;
    var param_45: vec3<f32>;
    var param_46: vec3<f32>;
    var param_47: vec3<f32>;

    c_3 = vec3<f32>(0f, 0f, 0f);
    let _e399 = (*view);
    if (_e399 == 1i) {
        let _e401 = (*base);
        param_44 = _e401;
        let _e402 = linearToSrgb_u0028_vf3_u003b((&param_44));
        c_3 = _e402;
    } else {
        let _e403 = (*view);
        if (_e403 == 2i) {
            let _e405 = (*n_5);
            c_3 = clamp(((_e405 * 0.5f) + vec3(0.5f)), vec3(0f), vec3(1f));
        } else {
            let _e412 = (*view);
            if (_e412 == 3i) {
                let _e414 = (*roughness);
                c_3 = vec3(_e414);
            } else {
                let _e416 = (*view);
                if (_e416 == 4i) {
                    let _e418 = world_1;
                    let _e420 = unnamed_1.camera;
                    c_3 = vec3(clamp((1f - (log2((1f + distance(_e418, _e420.xyz))) / 10.001409f)), 0f, 1f));
                } else {
                    let _e429 = (*view);
                    if (_e429 == 5i) {
                        let _e431 = debugDraw_u0028_();
                        id = ((bitcast<u32>((_e431 + 1i)) * 10368889u) & 16777215u);
                        let _e436 = id;
                        let _e440 = id;
                        let _e445 = id;
                        c_3 = (vec3<f32>(f32((_e436 >> u32(16i))), f32(((_e440 >> u32(8i)) & 255u)), f32((_e445 & 255u))) / vec3(255f));
                    } else {
                        let _e451 = (*view);
                        if (_e451 == 6i) {
                            let _e453 = (*direct);
                            param_45 = _e453;
                            let _e454 = linearToSrgb_u0028_vf3_u003b((&param_45));
                            c_3 = _e454;
                        } else {
                            let _e455 = (*view);
                            if (_e455 == 7i) {
                                let _e457 = (*indirect);
                                param_46 = _e457;
                                let _e458 = linearToSrgb_u0028_vf3_u003b((&param_46));
                                c_3 = _e458;
                            } else {
                                let _e459 = (*view);
                                if (_e459 == 8i) {
                                    let _e461 = (*reflection);
                                    param_47 = _e461;
                                    let _e462 = linearToSrgb_u0028_vf3_u003b((&param_47));
                                    c_3 = _e462;
                                } else {
                                    let _e463 = (*view);
                                    if (_e463 == 9i) {
                                        let _e465 = (*shadow);
                                        c_3 = vec3(_e465);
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
    let _e467 = c_3;
    return vec4<f32>(_e467.x, _e467.y, _e467.z, 1f);
}

fn grade_u0028_vf3_u003b_vf2_u003b(c_4: ptr<function, vec3<f32>>, ndc_1: ptr<function, vec2<f32>>) -> vec3<f32> {
    var toe: vec3<f32>;

    let _e390 = unnamed_1.sun[3u];
    let _e391 = (*c_4);
    (*c_4) = (_e391 * _e390);
    let _e393 = (*c_4);
    toe = max(vec3<f32>(0f, 0f, 0f), (_e393 - vec3(0.68f)));
    let _e397 = (*c_4);
    let _e399 = toe;
    let _e401 = toe;
    (*c_4) = (min(_e397, vec3<f32>(0.68f, 0.68f, 0.68f)) + ((_e399 * 0.34f) / (_e401 + vec3(0.34f))));
    let _e406 = (*c_4);
    (*c_4) = (((_e406 - vec3(0.43f)) * 1.105f) + vec3(0.43f));
    let _e412 = (*c_4);
    let _e415 = (*c_4);
    (*c_4) = mix(vec3(dot(_e412, vec3<f32>(0.24f, 0.67f, 0.09f))), _e415, vec3(1.11f));
    let _e419 = (*c_4)[2u];
    let _e423 = (*c_4);
    (*c_4) = (_e423 + (vec3<f32>(0.012f, 0.021f, 0.046f) * (1f - smoothstep(0f, 0.52f, _e419))));
    let _e425 = (*c_4);
    let _e426 = (*ndc_1);
    let _e427 = (*ndc_1);
    return (_e425 * (1f - (0.105f * dot(_e426, _e427))));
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

    let _e398 = (*dir)[1u];
    up = max(_e398, 0f);
    let _e401 = unnamed_1.fog;
    let _e403 = up;
    c_5 = mix(_e401.xyz, vec3<f32>(0.23f, 0.53f, 0.74f), vec3(smoothstep(0f, 0.54f, _e403)));
    let _e407 = c_5;
    let _e408 = up;
    c_5 = mix(_e407, vec3<f32>(0.105f, 0.275f, 0.52f), vec3(smoothstep(0.46f, 1f, _e408)));
    let _e412 = (*light_2);
    halo = pow(_e412, 9f);
    let _e414 = halo;
    let _e416 = c_5;
    c_5 = (_e416 + (vec3<f32>(0.39f, 0.205f, 0.035f) * _e414));
    let _e418 = (*dir);
    let _e420 = up;
    let _e426 = unnamed_1.camera[3u];
    st = ((_e418.xz * (1.65f / (_e420 + 0.085f))) + vec2<f32>((_e426 * 0.009f), 0f));
    let _e430 = st;
    param_48 = _e430;
    let _e431 = noise2_u0028_vf2_u003b((&param_48));
    let _e433 = st;
    param_49 = (_e433 * 2.15f);
    let _e435 = noise2_u0028_vf2_u003b((&param_49));
    let _e438 = st;
    param_50 = (_e438 * 5.2f);
    let _e440 = noise2_u0028_vf2_u003b((&param_50));
    cloud = (((0.55f * _e431) + (0.29f * _e435)) + (0.16f * _e440));
    let _e443 = cloud;
    let _e445 = up;
    cover = (smoothstep(0.48f, 0.72f, _e443) * smoothstep(0.015f, 0.19f, _e445));
    let _e448 = cloud;
    cloudTint = mix(vec3<f32>(1f, 0.904f, 0.766f), vec3<f32>(0.606f, 0.655f, 0.733f), vec3(smoothstep(0.54f, 0.75f, _e448)));
    let _e452 = c_5;
    let _e453 = cloudTint;
    let _e454 = halo;
    let _e457 = cover;
    c_5 = mix(_e452, (_e453 + (vec3<f32>(0.28f, 0.152f, 0.025f) * _e454)), vec3((_e457 * 0.85f)));
    let _e461 = (*light_2);
    let _e464 = (*light_2);
    let _e469 = c_5;
    c_5 = (_e469 + (vec3<f32>(1f, 0.725f, 0.386f) * ((pow(_e461, 74f) * 0.55f) + (0.62f * pow(_e464, 580f)))));
    let _e471 = c_5;
    let _e472 = (*light_2);
    return (_e471 + (vec3<f32>(2f, 2f, 2f) * smoothstep(0.99965f, 0.99978f, _e472)));
}

fn softEdge_u0028_() -> f32 {
    var reach_1: f32;
    var ndc_2: vec2<f32>;
    var uv_2: vec2<f32>;
    var d_2: f32;
    var hit_1: vec4<f32>;
    var behind: vec3<f32>;
    var gap_1: f32;
    var local_8: f32;

    let _e394 = screenPosition[3u];
    reach_1 = _e394;
    let _e395 = reach_1;
    if (_e395 <= 0f) {
        return 1f;
    }
    let _e397 = screenPosition;
    let _e400 = screenPosition[2u];
    ndc_2 = (_e397.xy / vec2(_e400));
    let _e403 = ndc_2;
    uv_2 = ((_e403 * 0.5f) + vec2(0.5f));
    let _e408 = uv_2[1u];
    uv_2[1u] = (1f - _e408);
    let _e411 = uv_2;
    let _e412 = textureSampleLevel(sceneDepthTexture, sceneDepthSampler, _e411, 0f);
    d_2 = _e412.x;
    let _e414 = d_2;
    if (_e414 >= 0.9999998f) {
        return 1f;
    }
    let _e417 = unnamed.cameraInverse;
    let _e418 = ndc_2;
    let _e419 = d_2;
    hit_1 = (_e417 * vec4<f32>(_e418.x, _e418.y, _e419, 1f));
    let _e425 = hit_1[3u];
    let _e426 = hit_1;
    let _e429 = (_e426.xyz / vec3(_e425));
    hit_1[0u] = _e429.x;
    hit_1[1u] = _e429.y;
    hit_1[2u] = _e429.z;
    let _e436 = hit_1;
    let _e438 = world_1;
    behind = (_e436.xyz - _e438);
    let _e440 = behind;
    let _e441 = world_1;
    let _e443 = unnamed_1.camera;
    if (dot(_e440, (_e441 - _e443.xyz)) > 0f) {
        let _e448 = behind;
        local_8 = length(_e448);
    } else {
        local_8 = 0f;
    }
    let _e450 = local_8;
    gap_1 = _e450;
    let _e451 = reach_1;
    let _e452 = gap_1;
    return smoothstep(0f, _e451, _e452);
}

fn debugView_u0028_() -> i32 {
    if NO_DEBUG_VIEWS {
        return 0i;
    }
    let _e386 = surfaceMode[3u];
    return i32(_e386);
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

    let _e396 = unnamed_1.fog[3u];
    if (_e396 <= 0f) {
        let _e398 = (*c_6);
        return _e398;
    }
    let _e399 = world_1;
    let _e401 = unnamed_1.camera;
    path = (_e399 - _e401.xyz);
    let _e404 = path;
    dist = length(_e404);
    let _e406 = path;
    let _e407 = dist;
    let _e412 = unnamed_1.sun;
    light_3 = max(0f, dot((_e406 / vec3(max(_e407, 0.001f))), _e412.xyz));
    let _e418 = unnamed_1.fog[3u];
    let _e420 = dist;
    let _e425 = world_1[1u];
    air = (1f - exp(((-(_e418) * max(0f, (_e420 - 3f))) * (0.86f + (0.14f * clamp((1f - (_e425 * 0.05f)), 0f, 1f))))));
    let _e434 = light_3;
    param_51 = _e434;
    let _e435 = hazeColor_u0028_f1_u003b((&param_51));
    let _e436 = light_3;
    param_52 = _e436;
    let _e437 = hazeGlow_u0028_f1_u003b((&param_52));
    airColor = (_e435 + _e437);
    let _e439 = (*c_6);
    let _e440 = airColor;
    param_53 = _e440;
    let _e441 = srgbToLinear_u0028_vf3_u003b((&param_53));
    let _e442 = air;
    return mix(_e439, _e441, vec3(_e442));
}

fn rainHeight_u0028_vi2_u003b_i1_u003b(at: ptr<function, vec2<i32>>, layer_2: ptr<function, i32>) -> f32 {
    var side: i32;

    let _e391 = unnamed.rainMap[2i][1u];
    side = i32(_e391);
    let _e393 = side;
    let _e395 = (*at);
    (*at) = (_e395 & vec2((_e393 - 1i)));
    let _e398 = (*layer_2);
    let _e399 = side;
    let _e405 = (*at)[0u];
    let _e410 = (*at)[1u];
    let _e412 = textureLoad(localLightDataTexture, vec2<i32>(((256i + (_e398 * (_e399 >> u32(2i)))) + (_e405 >> u32(2i))), _e410), 0i);
    let _e414 = (*at)[0u];
    let _e415 = (_e414 & 3i);
    return select(select(select(_e412[0i], _e412[1i], (1i == _e415)), _e412[2i], (2i == _e415)), _e412[3i], (3i == _e415));
}

fn mapCover_u0028_vf3_u003b_vf3_u003b_i1_u003b(p_8: ptr<function, vec3<f32>>, n_6: ptr<function, vec3<f32>>, layer_3: ptr<function, i32>) -> f32 {
    var local_9: f32;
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
    var phi_2284_: bool;

    let _e406 = (*layer_3);
    if (_e406 == 0i) {
        let _e411 = unnamed.rainMap[2i][2u];
        local_9 = _e411;
    } else {
        let _e415 = unnamed.rainMap[2i][3u];
        local_9 = _e415;
    }
    let _e416 = local_9;
    if (_e416 < 0.5f) {
        return 0f;
    }
    let _e418 = (*layer_3);
    let _e421 = unnamed.rainMap[_e418];
    window = _e421;
    let _e422 = (*p_8);
    let _e424 = window;
    let _e427 = (*p_8)[1u];
    let _e433 = unnamed.rainMap[2i][0u];
    let _e436 = (*n_6);
    at_1 = ((((_e422.xz + (_e424.zw * _e427)) / vec2(_e433)) + (_e436.xz * 1.5f)) - vec2(0.5f));
    let _e443 = (*p_8)[1u];
    let _e447 = unnamed.rainMap[2i][0u];
    let _e450 = (*n_6)[1u];
    height = (_e443 + ((1.5f * _e447) * _e450));
    let _e453 = at_1;
    first = floor(_e453);
    let _e455 = first;
    let _e456 = window;
    inside = (_e455 - _e456.xy);
    let _e459 = inside;
    let _e461 = any((_e459 < vec2<f32>(0f, 0f)));
    phi_2284_ = _e461;
    if !(_e461) {
        let _e463 = inside;
        let _e467 = unnamed.rainMap[2i][1u];
        phi_2284_ = any((_e463 >= vec2((_e467 - 1f))));
    }
    let _e473 = phi_2284_;
    if _e473 {
        return 0f;
    }
    let _e474 = first;
    texel_1 = vec2<i32>(_e474);
    let _e476 = at_1;
    let _e477 = first;
    f_2 = (_e476 - _e477);
    let _e479 = texel_1;
    param_54 = _e479;
    let _e480 = (*layer_3);
    param_55 = _e480;
    let _e481 = rainHeight_u0028_vi2_u003b_i1_u003b((&param_54), (&param_55));
    let _e482 = texel_1;
    param_56 = (_e482 + vec2<i32>(1i, 0i));
    let _e484 = (*layer_3);
    param_57 = _e484;
    let _e485 = rainHeight_u0028_vi2_u003b_i1_u003b((&param_56), (&param_57));
    let _e486 = texel_1;
    param_58 = (_e486 + vec2<i32>(0i, 1i));
    let _e488 = (*layer_3);
    param_59 = _e488;
    let _e489 = rainHeight_u0028_vi2_u003b_i1_u003b((&param_58), (&param_59));
    let _e490 = texel_1;
    param_60 = (_e490 + vec2<i32>(1i, 1i));
    let _e492 = (*layer_3);
    param_61 = _e492;
    let _e493 = rainHeight_u0028_vi2_u003b_i1_u003b((&param_60), (&param_61));
    above = vec4<f32>(_e481, _e485, _e489, _e493);
    let _e495 = above;
    let _e496 = height;
    covered = select(vec4<f32>(0f, 0f, 0f, 0f), vec4<f32>(1f, 1f, 1f, 1f), (_e495 > vec4(_e496)));
    let _e501 = covered[0u];
    let _e503 = covered[1u];
    let _e505 = f_2[0u];
    let _e508 = covered[2u];
    let _e510 = covered[3u];
    let _e512 = f_2[0u];
    let _e515 = f_2[1u];
    return mix(mix(_e501, _e503, _e505), mix(_e508, _e510, _e512), _e515);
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

    let _e399 = unnamed.weatherData[1i][3u];
    count_2 = i32(_e399);
    let _e403 = unnamed.weatherData[2i];
    let _e408 = unnamed.weatherData[3i][3u];
    slant = (_e403.xy / vec2(max(_e408, 0.001f)));
    cover_1 = 0f;
    i_2 = 0i;
    loop {
        let _e412 = i_2;
        if (_e412 < 8i) {
            let _e414 = i_2;
            let _e415 = count_2;
            if (_e414 >= _e415) {
                break;
            }
            let _e417 = i_2;
            let _e422 = unnamed.weatherData[(4i + (2i * _e417))];
            lo_1 = _e422.xyz;
            let _e424 = i_2;
            let _e429 = unnamed.weatherData[(5i + (2i * _e424))];
            hi_1 = _e429.xyz;
            let _e432 = lo_1[1u];
            let _e434 = (*p_9)[1u];
            h = (_e432 - _e434);
            let _e436 = h;
            if (_e436 < 0f) {
                continue;
            }
            let _e438 = (*p_9);
            let _e440 = slant;
            let _e441 = h;
            q_14 = (_e438.xz - (_e440 * _e441));
            let _e445 = q_14[0u];
            let _e447 = lo_1[0u];
            let _e450 = hi_1[0u];
            let _e452 = q_14[0u];
            let _e456 = q_14[1u];
            let _e458 = lo_1[2u];
            let _e461 = hi_1[2u];
            let _e463 = q_14[1u];
            inside_1 = min(min((_e445 - _e447), (_e450 - _e452)), min((_e456 - _e458), (_e461 - _e463)));
            let _e467 = h;
            edge_1 = (0.08f + (0.03f * _e467));
            let _e470 = cover_1;
            let _e471 = edge_1;
            let _e473 = edge_1;
            let _e474 = inside_1;
            cover_1 = max(_e470, smoothstep(-(_e471), _e473, _e474));
            continue;
        } else {
            break;
        }
        continuing {
            let _e477 = i_2;
            i_2 = (_e477 + 1i);
        }
    }
    let _e479 = cover_1;
    return _e479;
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

    let _e401 = unnamed.weatherData[1i][2u];
    flash = _e401;
    let _e402 = flash;
    if (NO_WEATHER || (_e402 <= 0f)) {
        return vec3<f32>(0f, 0f, 0f);
    }
    let _e405 = world_1;
    param_62 = _e405;
    let _e406 = shelterCover_u0028_vf3_u003b((&param_62));
    let _e407 = surfaceNormal_1;
    param_63 = _e407;
    param_64 = vec3<f32>(0f, 1f, 0f);
    let _e408 = unitOr_u0028_vf3_u003b_vf3_u003b((&param_63), (&param_64));
    let _e409 = world_1;
    param_65 = _e409;
    param_66 = _e408;
    param_67 = 0i;
    let _e410 = mapCover_u0028_vf3_u003b_vf3_u003b_i1_u003b((&param_65), (&param_66), (&param_67));
    cover_2 = max(_e406, _e410);
    let _e412 = cover_2;
    open = (1f - (0.75f * _e412));
    let _e415 = flash;
    let _e416 = open;
    let _e420 = unnamed.weatherData[3i];
    let _e423 = (*base_1);
    let _e425 = (*metallic);
    let _e428 = (*ao);
    let _e431 = (*n_7)[1u];
    return (((((_e420.xyz * (_e415 * _e416)) * _e423) * (1f - _e425)) * _e428) * (0.35f + (0.65f * max(_e431, 0f))));
}

fn innerTile_u0028_vf2_u003b_f1_u003b(uv_3: ptr<function, vec2<f32>>, pitch: ptr<function, f32>) -> vec2<f32> {
    let _e387 = (*uv_3);
    let _e388 = (*pitch);
    let _e393 = (*pitch);
    return ((vec2(1f) + (_e387 * (_e388 - 2f))) / vec2(_e393));
}

fn pointFace_u0028_vf3_u003b(ray: ptr<function, vec3<f32>>) -> i32 {
    var a_2: vec3<f32>;
    var phi_3013_: bool;

    let _e387 = (*ray);
    a_2 = abs(_e387);
    let _e390 = a_2[0u];
    let _e392 = a_2[1u];
    let _e393 = (_e390 >= _e392);
    phi_3013_ = _e393;
    if _e393 {
        let _e395 = a_2[0u];
        let _e397 = a_2[2u];
        phi_3013_ = (_e395 >= _e397);
    }
    let _e400 = phi_3013_;
    if _e400 {
        let _e402 = (*ray)[0u];
        return select(1i, 0i, (_e402 >= 0f));
    }
    let _e406 = a_2[1u];
    let _e408 = a_2[2u];
    if (_e406 >= _e408) {
        let _e411 = (*ray)[1u];
        return select(3i, 2i, (_e411 >= 0f));
    }
    let _e415 = (*ray)[2u];
    return select(5i, 4i, (_e415 >= 0f));
}

fn cubeFace_u0028_vf3_u003b_f1_u003b(d_3: ptr<function, vec3<f32>>, pitch_1: ptr<function, f32>) -> vec2<f32> {
    var face: i32;
    var param_68: vec3<f32>;
    var st_1: vec2<f32>;
    var local_10: f32;
    var local_11: f32;
    var local_12: f32;
    var param_69: vec2<f32>;
    var param_70: f32;

    let _e395 = (*d_3);
    param_68 = _e395;
    let _e396 = pointFace_u0028_vf3_u003b((&param_68));
    face = _e396;
    let _e397 = face;
    if (_e397 < 2i) {
        let _e399 = face;
        if (_e399 == 0i) {
            let _e402 = (*d_3)[2u];
            local_10 = -(_e402);
        } else {
            let _e405 = (*d_3)[2u];
            local_10 = _e405;
        }
        let _e406 = local_10;
        let _e408 = (*d_3)[1u];
        let _e412 = (*d_3)[0u];
        st_1 = (vec2<f32>(_e406, -(_e408)) / vec2(abs(_e412)));
    } else {
        let _e416 = face;
        if (_e416 < 4i) {
            let _e419 = (*d_3)[0u];
            let _e420 = face;
            if (_e420 == 2i) {
                let _e423 = (*d_3)[2u];
                local_11 = _e423;
            } else {
                let _e425 = (*d_3)[2u];
                local_11 = -(_e425);
            }
            let _e427 = local_11;
            let _e430 = (*d_3)[1u];
            st_1 = (vec2<f32>(_e419, _e427) / vec2(abs(_e430)));
        } else {
            let _e434 = face;
            if (_e434 == 4i) {
                let _e437 = (*d_3)[0u];
                local_12 = _e437;
            } else {
                let _e439 = (*d_3)[0u];
                local_12 = -(_e439);
            }
            let _e441 = local_12;
            let _e443 = (*d_3)[1u];
            let _e447 = (*d_3)[2u];
            st_1 = (vec2<f32>(_e441, -(_e443)) / vec2(abs(_e447)));
        }
    }
    let _e451 = face;
    let _e454 = st_1;
    param_69 = ((_e454 * 0.5f) + vec2(0.5f));
    let _e458 = (*pitch_1);
    param_70 = _e458;
    let _e459 = innerTile_u0028_vf2_u003b_f1_u003b((&param_69), (&param_70));
    return (vec2<f32>(f32(_e451), 0f) + _e459);
}

fn environmentFace_u0028_vf3_u003b_f1_u003b(direction: ptr<function, vec3<f32>>, pitch_2: ptr<function, f32>) -> vec2<f32> {
    var c_7: f32;
    var s: f32;
    var param_71: vec3<f32>;
    var param_72: f32;

    let _e394 = unnamed.localLights[0i][2u];
    c_7 = _e394;
    let _e398 = unnamed.localLights[0i][3u];
    s = _e398;
    let _e399 = c_7;
    let _e401 = (*direction)[0u];
    let _e403 = s;
    let _e405 = (*direction)[2u];
    let _e409 = (*direction)[1u];
    let _e410 = s;
    let _e412 = (*direction)[0u];
    let _e414 = c_7;
    let _e416 = (*direction)[2u];
    param_71 = vec3<f32>(((_e399 * _e401) - (_e403 * _e405)), _e409, ((_e410 * _e412) + (_e414 * _e416)));
    let _e420 = (*pitch_2);
    param_72 = _e420;
    let _e421 = cubeFace_u0028_vf3_u003b_f1_u003b((&param_71), (&param_72));
    return _e421;
}

fn layerDiffuse_u0028_vf2_u003b_f1_u003b_vf2_u003b(face_1: ptr<function, vec2<f32>>, layer_4: ptr<function, f32>, grid: ptr<function, vec2<f32>>) -> vec3<f32> {
    let _e388 = (*face_1);
    let _e389 = (*layer_4);
    let _e394 = (*grid);
    let _e396 = textureSampleLevel(environmentMapTexture, environmentMapSampler, ((_e388 + vec2<f32>(0f, (6f + (8f * _e389)))) / _e394), 0f);
    return _e396.xyz;
}

fn layerSpecular_u0028_vf2_u003b_f1_u003b_f1_u003b_vf2_u003b(face_2: ptr<function, vec2<f32>>, layer_5: ptr<function, f32>, roughness_1: ptr<function, f32>, grid_1: ptr<function, vec2<f32>>) -> vec3<f32> {
    var row: f32;
    var lo_2: vec2<f32>;
    var hi_2: vec2<f32>;

    let _e392 = (*roughness_1);
    row = (_e392 * 5f);
    let _e394 = (*face_2);
    let _e395 = row;
    let _e397 = (*layer_5);
    lo_2 = (_e394 + vec2<f32>(0f, (floor(_e395) + (8f * _e397))));
    let _e402 = (*face_2);
    let _e403 = row;
    let _e405 = (*layer_5);
    hi_2 = (_e402 + vec2<f32>(0f, (ceil(_e403) + (8f * _e405))));
    let _e410 = lo_2;
    let _e411 = (*grid_1);
    let _e413 = textureSampleLevel(environmentMapTexture, environmentMapSampler, (_e410 / _e411), 0f);
    let _e415 = hi_2;
    let _e416 = (*grid_1);
    let _e418 = textureSampleLevel(environmentMapTexture, environmentMapSampler, (_e415 / _e416), 0f);
    let _e420 = row;
    return mix(_e413.xyz, _e418.xyz, vec3(fract(_e420)));
}

fn probeDirection_u0028_i1_u003b_vf3_u003b_vf3_u003b(i_3: ptr<function, i32>, p_10: ptr<function, vec3<f32>>, r: ptr<function, vec3<f32>>) -> vec3<f32> {
    var center_1: vec3<f32>;
    var extents: vec3<f32>;
    var low: vec3<f32>;
    var high: vec3<f32>;
    var t_2: f32;
    var axis: i32;
    var local_13: vec3<f32>;

    let _e395 = (*i_3);
    let _e400 = unnamed.reflectionData[(4i + (2i * _e395))];
    center_1 = _e400.xyz;
    let _e402 = (*i_3);
    let _e407 = unnamed.reflectionData[(5i + (2i * _e402))];
    extents = _e407.xyz;
    let _e409 = center_1;
    let _e410 = extents;
    let _e412 = (*p_10);
    low = ((_e409 - _e410) - _e412);
    let _e414 = center_1;
    let _e415 = extents;
    let _e417 = (*p_10);
    high = ((_e414 + _e415) - _e417);
    t_2 = 1000000000000000000000000000000f;
    axis = 0i;
    loop {
        let _e419 = axis;
        if (_e419 < 3i) {
            let _e421 = axis;
            let _e423 = (*r)[_e421];
            if (abs(_e423) >= 0.000001f) {
                let _e426 = t_2;
                let _e427 = axis;
                let _e429 = low[_e427];
                let _e430 = axis;
                let _e432 = (*r)[_e430];
                let _e434 = axis;
                let _e436 = high[_e434];
                let _e437 = axis;
                let _e439 = (*r)[_e437];
                t_2 = min(_e426, max((_e429 / _e432), (_e436 / _e439)));
            }
            continue;
        } else {
            break;
        }
        continuing {
            let _e443 = axis;
            axis = (_e443 + 1i);
        }
    }
    let _e445 = t_2;
    if (_e445 < 100000000000000000000000000000f) {
        let _e447 = (*p_10);
        let _e448 = (*r);
        let _e449 = t_2;
        let _e453 = center_1;
        local_13 = ((_e447 + (_e448 * max(_e449, 0f))) - _e453);
    } else {
        let _e455 = (*r);
        local_13 = _e455;
    }
    let _e456 = local_13;
    return _e456;
}

fn probeWeight_u0028_i1_u003b_vf3_u003b(i_4: ptr<function, i32>, p_11: ptr<function, vec3<f32>>) -> f32 {
    var shape: vec4<f32>;
    var size_2: vec4<f32>;
    var inside_2: vec3<f32>;
    var margin: f32;
    var local_14: f32;

    let _e392 = (*i_4);
    let _e397 = unnamed.reflectionData[(4i + (2i * _e392))];
    shape = _e397;
    let _e398 = (*i_4);
    let _e403 = unnamed.reflectionData[(5i + (2i * _e398))];
    size_2 = _e403;
    let _e404 = size_2;
    let _e406 = (*p_11);
    let _e407 = shape;
    inside_2 = (_e404.xyz - abs((_e406 - _e407.xyz)));
    let _e413 = inside_2[0u];
    let _e415 = inside_2[1u];
    let _e417 = inside_2[2u];
    margin = min(_e413, min(_e415, _e417));
    let _e420 = margin;
    if (_e420 <= 0f) {
        return 0f;
    }
    let _e423 = shape[3u];
    if (_e423 > 0f) {
        let _e425 = margin;
        let _e427 = shape[3u];
        local_14 = min((_e425 / _e427), 1f);
    } else {
        local_14 = 1f;
    }
    let _e430 = local_14;
    return _e430;
}

fn bakedTexel_u0028_i1_u003b_i1_u003b(x: ptr<function, i32>, y: ptr<function, i32>) -> vec4<f32> {
    let _e389 = unnamed.bakedLight[0i];
    let _e392 = (*x);
    let _e393 = (*y);
    let _e396 = textureLoad(environmentMapTexture, (vec2<i32>(_e389.xy) + vec2<i32>(_e392, _e393)), 0i);
    return _e396;
}

fn octahedral_u0028_vf3_u003b(d_4: ptr<function, vec3<f32>>) -> vec2<f32> {
    var a_3: vec3<f32>;
    var p_12: vec2<f32>;

    let _e388 = (*d_4);
    a_3 = abs(_e388);
    let _e390 = (*d_4);
    let _e393 = a_3[0u];
    let _e395 = a_3[1u];
    let _e398 = a_3[2u];
    p_12 = (_e390.xy / vec2(((_e393 + _e395) + _e398)));
    let _e403 = (*d_4)[2u];
    if (_e403 < 0f) {
        let _e405 = p_12;
        let _e411 = p_12[0u];
        let _e415 = p_12[1u];
        p_12 = ((vec2(1f) - abs(_e405.yx)) * vec2<f32>(select(-1f, 1f, (_e411 >= 0f)), select(-1f, 1f, (_e415 >= 0f))));
    }
    let _e420 = p_12;
    return ((_e420 * 0.5f) + vec2(0.5f));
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

    let _e433 = unnamed.bakedLight[3i];
    count_3 = vec3<i32>(_e433.xyz);
    let _e437 = count_3[0u];
    if (_e437 < 1i) {
        return vec4<f32>(0f, 0f, 0f, 0f);
    }
    let _e441 = unnamed.bakedLight[2i];
    spacing = _e441.xyz;
    let _e443 = count_3;
    last = vec3<f32>((_e443 - vec3(1i)));
    let _e447 = world_1;
    let _e450 = unnamed.bakedLight[1i];
    let _e453 = spacing;
    cell = ((_e447 - _e450.xyz) / _e453);
    let _e455 = cell;
    let _e457 = cell;
    let _e458 = last;
    beyond = max(max(-(_e455), (_e457 - _e458)), vec3<f32>(0f, 0f, 0f));
    let _e463 = beyond[0u];
    let _e465 = beyond[1u];
    let _e467 = beyond[2u];
    inside_3 = min((2f - (2f * max(_e463, max(_e465, _e467)))), 1f);
    let _e473 = inside_3;
    if (_e473 <= 0f) {
        return vec4<f32>(0f, 0f, 0f, 0f);
    }
    let _e476 = spacing[0u];
    let _e478 = spacing[1u];
    let _e480 = spacing[2u];
    nearest = min(_e476, min(_e478, _e480));
    let _e483 = world_1;
    let _e484 = (*n_8);
    let _e486 = (*v_4);
    let _e490 = nearest;
    from_ = (_e483 + ((((_e484 * 0.6f) + (_e486 * 0.4f)) * 0.25f) * _e490));
    let _e493 = cell;
    let _e495 = last;
    low_1 = vec3<i32>(clamp(floor(_e493), vec3<f32>(0f, 0f, 0f), _e495));
    let _e498 = cell;
    let _e499 = low_1;
    part = clamp((_e498 - vec3<f32>(_e499)), vec3<f32>(0f, 0f, 0f), vec3<f32>(1f, 1f, 1f));
    let _e506 = unnamed.bakedLight[0i][2u];
    columns = (i32(_e506) / 8i);
    let _e509 = (*n_8);
    across = vec4<f32>(1f, _e509.x, _e509.y, _e509.z);
    light_4 = vec3<f32>(0f, 0f, 0f);
    total = 0f;
    i_5 = 0i;
    loop {
        let _e514 = i_5;
        if (_e514 < 8i) {
            let _e516 = i_5;
            let _e518 = i_5;
            let _e522 = i_5;
            corner = vec3<i32>((_e516 & 1i), ((_e518 >> u32(1i)) & 1i), (_e522 >> u32(2i)));
            let _e526 = part;
            let _e529 = part;
            let _e530 = corner;
            share = mix((vec3(1f) - _e526), _e529, vec3<f32>(_e530));
            let _e534 = share[0u];
            let _e536 = share[1u];
            let _e539 = share[2u];
            weight_1 = ((_e534 * _e536) * _e539);
            let _e541 = weight_1;
            if (_e541 < 0.0001f) {
                continue;
            }
            let _e543 = low_1;
            let _e544 = corner;
            let _e546 = count_3;
            at_2 = min((_e543 + _e544), (_e546 - vec3(1i)));
            let _e551 = at_2[2u];
            let _e553 = count_3[1u];
            let _e556 = at_2[1u];
            let _e559 = count_3[0u];
            let _e562 = at_2[0u];
            index = ((((_e551 * _e553) + _e556) * _e559) + _e562);
            let _e564 = index;
            let _e565 = columns;
            x_1 = ((_e564 - (i32(floor((f32(_e564) / f32(_e565)))) * _e565)) * 8i);
            let _e577 = unnamed.bakedLight[1i][3u];
            let _e579 = index;
            let _e580 = columns;
            y_1 = (i32(_e577) + ((_e579 / _e580) * 9i));
            let _e586 = unnamed.bakedLight[1i];
            let _e588 = at_2;
            let _e590 = spacing;
            probe = (_e586.xyz + (vec3<f32>(_e588) * _e590));
            let _e593 = probe;
            let _e594 = world_1;
            param_73 = (_e593 - _e594);
            let _e596 = (*n_8);
            param_74 = _e596;
            let _e597 = unitOr_u0028_vf3_u003b_vf3_u003b((&param_73), (&param_74));
            let _e598 = (*n_8);
            facing = ((0.5f * dot(_e597, _e598)) + 0.5f);
            let _e602 = facing;
            let _e603 = facing;
            let _e606 = weight_1;
            weight_1 = (_e606 * ((_e602 * _e603) + 0.05f));
            let _e608 = from_;
            let _e609 = probe;
            away_1 = (_e608 - _e609);
            let _e611 = away_1;
            range = length(_e611);
            let _e613 = x_1;
            let _e615 = y_1;
            let _e621 = away_1;
            param_75 = _e621;
            let _e622 = (*n_8);
            param_76 = _e622;
            let _e623 = unitOr_u0028_vf3_u003b_vf3_u003b((&param_75), (&param_76));
            param_77 = _e623;
            let _e624 = octahedral_u0028_vf3_u003b((&param_77));
            tile = ((vec2<f32>(f32(_e613), f32((_e615 + 1i))) + vec2(1f)) + (_e624 * 6f));
            let _e629 = unnamed.bakedLight[0i];
            let _e631 = tile;
            let _e633 = textureDimensions(environmentMapTexture, 0i);
            let _e637 = textureSampleLevel(environmentMapTexture, environmentMapSampler, ((_e629.xy + _e631) / vec2<f32>(vec2<i32>(_e633))), 0f);
            moments = _e637.xy;
            let _e639 = range;
            let _e641 = moments[0u];
            if (_e639 > _e641) {
                let _e644 = moments[1u];
                let _e646 = moments[0u];
                let _e648 = moments[0u];
                variance = abs((_e644 - (_e646 * _e648)));
                let _e652 = range;
                let _e654 = moments[0u];
                past = (_e652 - _e654);
                let _e656 = variance;
                let _e657 = variance;
                let _e658 = past;
                let _e659 = past;
                seen = (_e656 / max((_e657 + (_e658 * _e659)), 0.00000001f));
                let _e664 = seen;
                let _e665 = seen;
                let _e667 = seen;
                let _e670 = weight_1;
                weight_1 = (_e670 * max(((_e664 * _e665) * _e667), 0.0001f));
            }
            let _e672 = x_1;
            param_78 = (_e672 + 3i);
            let _e674 = y_1;
            param_79 = _e674;
            let _e675 = bakedTexel_u0028_i1_u003b_i1_u003b((&param_78), (&param_79));
            if (_e675.x < 0.5f) {
                let _e678 = weight_1;
                weight_1 = (_e678 * 0.001f);
            }
            let _e680 = weight_1;
            let _e681 = x_1;
            param_80 = _e681;
            let _e682 = y_1;
            param_81 = _e682;
            let _e683 = bakedTexel_u0028_i1_u003b_i1_u003b((&param_80), (&param_81));
            let _e684 = across;
            let _e686 = x_1;
            param_82 = (_e686 + 1i);
            let _e688 = y_1;
            param_83 = _e688;
            let _e689 = bakedTexel_u0028_i1_u003b_i1_u003b((&param_82), (&param_83));
            let _e690 = across;
            let _e692 = x_1;
            param_84 = (_e692 + 2i);
            let _e694 = y_1;
            param_85 = _e694;
            let _e695 = bakedTexel_u0028_i1_u003b_i1_u003b((&param_84), (&param_85));
            let _e696 = across;
            let _e701 = light_4;
            light_4 = (_e701 + (max(vec3<f32>(dot(_e683, _e684), dot(_e689, _e690), dot(_e695, _e696)), vec3<f32>(0f, 0f, 0f)) * _e680));
            let _e703 = weight_1;
            let _e704 = total;
            total = (_e704 + _e703);
            continue;
        } else {
            break;
        }
        continuing {
            let _e706 = i_5;
            i_5 = (_e706 + 1i);
        }
    }
    let _e708 = light_4;
    let _e709 = total;
    let _e712 = (_e708 / vec3(max(_e709, 0.000000000001f)));
    let _e713 = inside_3;
    return vec4<f32>(_e712.x, _e712.y, _e712.z, _e713);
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

    let _e399 = lightmapCoord_1[2u];
    chart = i32((_e399 + 0.5f));
    let _e405 = unnamed.bakedLight[0i][2u];
    width = i32(_e405);
    let _e407 = chart;
    let _e408 = width;
    let _e419 = unnamed.bakedLight[2i][3u];
    let _e421 = chart;
    let _e422 = width;
    param_86 = (_e407 - (i32(floor((f32(_e407) / f32(_e408)))) * _e408));
    param_87 = (i32(_e419) + (_e421 / _e422));
    let _e425 = bakedTexel_u0028_i1_u003b_i1_u003b((&param_86), (&param_87));
    place = _e425;
    let _e428 = unnamed.bakedLight[0i];
    let _e430 = place;
    let _e435 = lightmapCoord_1;
    let _e438 = place;
    at_3 = (((_e428.xy + _e430.xy) + vec2(0.5f)) + (clamp(_e435.xy, vec2<f32>(0f, 0f), vec2<f32>(1f, 1f)) * (_e438.zw - vec2(1f))));
    let _e444 = textureDimensions(environmentMapTexture, 0i);
    size_3 = vec2<f32>(vec2<i32>(_e444));
    let _e447 = at_3;
    let _e448 = size_3;
    let _e450 = textureSampleLevel(environmentMapTexture, environmentMapSampler, (_e447 / _e448), 0f);
    light_5 = _e450.xyz;
    let _e452 = at_3;
    let _e456 = unnamed.bakedLight[0i][3u];
    let _e459 = size_3;
    let _e461 = textureSampleLevel(environmentMapTexture, environmentMapSampler, ((_e452 + vec2<f32>(0f, _e456)) / _e459), 0f);
    from_1 = _e461.xyz;
    let _e463 = from_1;
    let _e464 = surfaceNormal_1;
    param_88 = _e464;
    let _e465 = (*n_9);
    param_89 = _e465;
    let _e466 = unitOr_u0028_vf3_u003b_vf3_u003b((&param_88), (&param_89));
    flatLight = (1f + max(dot(_e463, _e466), 0f));
    let _e470 = light_5;
    let _e471 = from_1;
    let _e472 = (*n_9);
    let _e475 = flatLight;
    return (_e470 * clamp(((1f + dot(_e471, _e472)) / _e475), 0f, 2f));
}

fn bakedIrradiance_u0028_vf3_u003b_vf3_u003b(n_10: ptr<function, vec3<f32>>, v_5: ptr<function, vec3<f32>>) -> vec4<f32> {
    var local_15: vec4<f32>;
    var param_90: vec3<f32>;
    var param_91: vec3<f32>;
    var param_92: vec3<f32>;
    var phi_5277_: bool;

    phi_5277_ = NO_BAKED_LIGHT;
    if !(NO_BAKED_LIGHT) {
        let _e395 = unnamed.bakedLight[0i][2u];
        phi_5277_ = (_e395 < 0.5f);
    }
    let _e398 = phi_5277_;
    if _e398 {
        return vec4<f32>(0f, 0f, 0f, 0f);
    }
    let _e401 = unnamed.skyLight[1i];
    let _e402 = _e401.xyz;
    let _e408 = lightmapCoord_1[2u];
    if (_e408 > -0.5f) {
        let _e410 = (*n_10);
        param_90 = _e410;
        let _e411 = lightmapLight_u0028_vf3_u003b((&param_90));
        local_15 = vec4<f32>(_e411.x, _e411.y, _e411.z, 1f);
    } else {
        let _e416 = (*n_10);
        param_91 = _e416;
        let _e417 = (*v_5);
        param_92 = _e417;
        let _e418 = probeLight_u0028_vf3_u003b_vf3_u003b((&param_91), (&param_92));
        local_15 = _e418;
    }
    let _e419 = local_15;
    return (vec4<f32>(_e402.x, _e402.y, _e402.z, 1f) * _e419);
}

fn screenOcclusion_u0028_() -> f32 {
    var phi_4758_: bool;

    phi_4758_ = NO_SCREEN_OCCLUSION;
    if !(NO_SCREEN_OCCLUSION) {
        let _e389 = unnamed.reflectionData[3i][0u];
        phi_4758_ = (_e389 < 0.5f);
    }
    let _e392 = phi_4758_;
    if _e392 {
        return 1f;
    }
    let _e393 = gl_FragCoord_1;
    let _e396 = textureLoad(ambientOcclusionTexture, vec2<i32>(_e393.xy), 0i);
    return _e396.x;
}

fn historyUV_u0028_vf3_u003b(ndc_3: ptr<function, vec3<f32>>) -> vec2<f32> {
    var uv_4: vec2<f32>;

    let _e387 = (*ndc_3);
    uv_4 = ((_e387.xy * 0.5f) + vec2(0.5f));
    let _e393 = uv_4[1u];
    uv_4[1u] = (1f - _e393);
    let _e396 = uv_4;
    return _e396;
}

fn screenReflection_u0028_vf3_u003b_vf3_u003b_f1_u003b(n_11: ptr<function, vec3<f32>>, v_6: ptr<function, vec3<f32>>, roughness_2: ptr<function, f32>) -> vec4<f32> {
    var settings: vec4<f32>;
    var history: vec4<f32>;
    var r_1: vec3<f32>;
    var fade_1: f32;
    var reach_2: f32;
    var thickness: f32;
    var steps: i32;
    var eyeDistance: f32;
    var start_1: vec3<f32>;
    var origin_1: vec4<f32>;
    var along: vec4<f32>;
    var early: f32;
    var local_16: f32;
    var last_1: f32;
    var found: f32;
    var k_1: i32;
    var f_3: f32;
    var t_3: f32;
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
    var phi_4132_: bool;
    var phi_4139_: bool;
    var phi_4147_: bool;
    var phi_4154_: bool;
    var phi_4314_: bool;
    var phi_4335_: bool;

    let _e444 = unnamed.reflectionData[0i];
    settings = _e444;
    let _e447 = unnamed.reflectionData[1i];
    history = _e447;
    phi_4132_ = NO_SCREEN_REFLECTIONS;
    if !(NO_SCREEN_REFLECTIONS) {
        let _e452 = unnamed.reflectionData[3i][1u];
        phi_4132_ = (_e452 < 0.5f);
    }
    let _e455 = phi_4132_;
    phi_4139_ = _e455;
    if !(_e455) {
        let _e458 = history[2u];
        phi_4139_ = (_e458 < 0.5f);
    }
    let _e461 = phi_4139_;
    phi_4147_ = _e461;
    if !(_e461) {
        let _e463 = (*roughness_2);
        let _e465 = history[0u];
        phi_4147_ = (_e463 >= _e465);
    }
    let _e468 = phi_4147_;
    phi_4154_ = _e468;
    if !(_e468) {
        let _e471 = settings[0u];
        phi_4154_ = (_e471 <= 0f);
    }
    let _e474 = phi_4154_;
    if _e474 {
        return vec4<f32>(0f, 0f, 0f, 0f);
    }
    let _e475 = (*v_6);
    let _e477 = (*n_11);
    r_1 = reflect(-(_e475), _e477);
    let _e480 = history[0u];
    let _e483 = history[0u];
    let _e484 = (*roughness_2);
    let _e487 = r_1;
    let _e488 = (*v_6);
    fade_1 = ((1f - smoothstep((0.7f * _e480), _e483, _e484)) * (1f - smoothstep(0.55f, 0.9f, dot(_e487, _e488))));
    let _e493 = fade_1;
    if (_e493 <= 0f) {
        return vec4<f32>(0f, 0f, 0f, 0f);
    }
    let _e496 = settings[1u];
    reach_2 = _e496;
    let _e498 = settings[3u];
    thickness = _e498;
    let _e500 = settings[2u];
    steps = i32(_e500);
    let _e503 = unnamed_1.camera;
    let _e505 = world_1;
    eyeDistance = distance(_e503.xyz, _e505);
    let _e507 = world_1;
    let _e508 = (*n_11);
    let _e509 = eyeDistance;
    start_1 = (_e507 + (_e508 * max(0.01f, (0.002f * _e509))));
    let _e516 = unnamed.reflectionMatrices[0i];
    let _e517 = start_1;
    origin_1 = (_e516 * vec4<f32>(_e517.x, _e517.y, _e517.z, 1f));
    let _e525 = unnamed.reflectionMatrices[0i];
    let _e526 = r_1;
    along = (_e525 * vec4<f32>(_e526.x, _e526.y, _e526.z, 0f));
    let _e533 = history[1u];
    if (_e533 < 0f) {
        local_16 = 0f;
    } else {
        let _e535 = gl_FragCoord_1;
        let _e538 = history[1u];
        local_16 = fract((52.982918f * fract(dot((_e535.xy + vec2((5.588238f * _e538))), vec2<f32>(0.06711056f, 0.00583715f)))));
    }
    let _e546 = local_16;
    early = _e546;
    last_1 = 0f;
    found = -1f;
    k_1 = 1i;
    loop {
        let _e547 = k_1;
        if (_e547 <= 64i) {
            let _e549 = k_1;
            let _e550 = steps;
            if (_e549 > _e550) {
                break;
            }
            let _e552 = k_1;
            let _e554 = early;
            let _e556 = steps;
            f_3 = ((f32(_e552) - _e554) / f32(_e556));
            let _e559 = reach_2;
            let _e560 = f_3;
            let _e562 = f_3;
            t_3 = ((_e559 * _e560) * _e562);
            let _e564 = origin_1;
            let _e565 = along;
            let _e566 = t_3;
            clip_1 = (_e564 + (_e565 * _e566));
            let _e570 = clip_1[3u];
            if (_e570 <= 0f) {
                break;
            }
            let _e572 = clip_1;
            let _e575 = clip_1[3u];
            ndc_4 = (_e572.xyz / vec3(_e575));
            let _e578 = ndc_4;
            let _e582 = any((abs(_e578.xy) > vec2<f32>(1f, 1f)));
            phi_4314_ = _e582;
            if !(_e582) {
                let _e585 = ndc_4[2u];
                phi_4314_ = (_e585 > 1f);
            }
            let _e588 = phi_4314_;
            if _e588 {
                break;
            }
            let _e589 = ndc_4;
            param_93 = _e589;
            let _e590 = historyUV_u0028_vf3_u003b((&param_93));
            let _e591 = textureSampleLevel(sceneDepthTexture, sceneDepthSampler, _e590, 0f);
            d_5 = _e591.x;
            let _e593 = d_5;
            let _e594 = (_e593 < 0.9999998f);
            phi_4335_ = _e594;
            if _e594 {
                let _e595 = d_5;
                let _e597 = ndc_4[2u];
                phi_4335_ = (_e595 < _e597);
            }
            let _e600 = phi_4335_;
            if _e600 {
                let _e603 = unnamed.reflectionMatrices[1i];
                let _e604 = ndc_4;
                let _e605 = _e604.xy;
                let _e606 = d_5;
                h_1 = (_e603 * vec4<f32>(_e605.x, _e605.y, _e606, 1f));
                let _e612 = unnamed_1.camera;
                let _e614 = start_1;
                let _e615 = r_1;
                let _e616 = t_3;
                let _e621 = unnamed_1.camera;
                let _e623 = h_1;
                let _e626 = h_1[3u];
                gap_2 = (distance(_e612.xyz, (_e614 + (_e615 * _e616))) - distance(_e621.xyz, (_e623.xyz / vec3(_e626))));
                let _e631 = gap_2;
                let _e632 = thickness;
                let _e633 = t_3;
                let _e634 = last_1;
                if (_e631 < (_e632 + (_e633 - _e634))) {
                    let _e638 = t_3;
                    found = _e638;
                    break;
                }
            }
            let _e639 = t_3;
            last_1 = _e639;
            continue;
        } else {
            break;
        }
        continuing {
            let _e640 = k_1;
            k_1 = (_e640 + 1i);
        }
    }
    let _e642 = found;
    if (_e642 < 0f) {
        return vec4<f32>(0f, 0f, 0f, 0f);
    }
    let _e644 = last_1;
    lo_3 = _e644;
    let _e645 = found;
    hi_3 = _e645;
    k_2 = 0i;
    loop {
        let _e646 = k_2;
        if (_e646 < 6i) {
            let _e648 = lo_3;
            let _e649 = hi_3;
            mid = (0.5f * (_e648 + _e649));
            let _e652 = origin_1;
            let _e653 = along;
            let _e654 = mid;
            clip_2 = (_e652 + (_e653 * _e654));
            let _e657 = clip_2;
            let _e660 = clip_2[3u];
            ndc_5 = (_e657.xyz / vec3(_e660));
            let _e663 = ndc_5;
            param_94 = _e663;
            let _e664 = historyUV_u0028_vf3_u003b((&param_94));
            let _e665 = textureSampleLevel(sceneDepthTexture, sceneDepthSampler, _e664, 0f);
            d_6 = _e665.x;
            let _e667 = d_6;
            let _e669 = ndc_5[2u];
            if (_e667 < _e669) {
                let _e671 = mid;
                hi_3 = _e671;
            } else {
                let _e672 = mid;
                lo_3 = _e672;
            }
            continue;
        } else {
            break;
        }
        continuing {
            let _e673 = k_2;
            k_2 = (_e673 + 1i);
        }
    }
    let _e675 = origin_1;
    let _e676 = along;
    let _e677 = hi_3;
    clip_3 = (_e675 + (_e676 * _e677));
    let _e680 = clip_3;
    let _e683 = clip_3[3u];
    ndc_6 = (_e680.xyz / vec3(_e683));
    let _e686 = ndc_6;
    param_95 = _e686;
    let _e687 = historyUV_u0028_vf3_u003b((&param_95));
    uv_5 = _e687;
    let _e688 = uv_5;
    let _e689 = textureSampleLevel(sceneDepthTexture, sceneDepthSampler, _e688, 0f);
    d_7 = _e689.x;
    let _e691 = d_7;
    if (_e691 >= 0.9999998f) {
        return vec4<f32>(0f, 0f, 0f, 0f);
    }
    let _e695 = unnamed.reflectionMatrices[1i];
    let _e696 = ndc_6;
    let _e697 = _e696.xy;
    let _e698 = d_7;
    h_2 = (_e695 * vec4<f32>(_e697.x, _e697.y, _e698, 1f));
    let _e703 = h_2;
    let _e706 = h_2[3u];
    hit_2 = (_e703.xyz / vec3(_e706));
    let _e711 = unnamed.reflectionMatrices[2i];
    let _e712 = hit_2;
    before = (_e711 * vec4<f32>(_e712.x, _e712.y, _e712.z, 1f));
    let _e719 = before[3u];
    if (_e719 <= 0f) {
        return vec4<f32>(0f, 0f, 0f, 0f);
    }
    let _e721 = before;
    let _e724 = before[3u];
    previous_1 = (_e721.xyz / vec3(_e724));
    let _e727 = previous_1;
    if any((abs(_e727.xy) > vec2<f32>(1f, 1f))) {
        return vec4<f32>(0f, 0f, 0f, 0f);
    }
    let _e732 = previous_1;
    param_96 = _e732;
    let _e733 = historyUV_u0028_vf3_u003b((&param_96));
    back = _e733;
    let _e734 = back;
    let _e735 = textureSampleLevel(previousDepthTexture, previousDepthSampler, _e734, 0f);
    pd = _e735.x;
    let _e737 = pd;
    if (_e737 >= 0.9999998f) {
        return vec4<f32>(0f, 0f, 0f, 0f);
    }
    let _e741 = unnamed.reflectionMatrices[3i];
    let _e742 = previous_1;
    let _e743 = _e742.xy;
    let _e744 = pd;
    ph = (_e741 * vec4<f32>(_e743.x, _e743.y, _e744, 1f));
    let _e749 = thickness;
    let _e752 = unnamed_1.camera;
    let _e754 = hit_2;
    tolerance = max((0.5f * _e749), (0.02f * distance(_e752.xyz, _e754)));
    let _e758 = ph;
    let _e761 = ph[3u];
    let _e764 = hit_2;
    let _e766 = tolerance;
    if (distance((_e758.xyz / vec3(_e761)), _e764) > _e766) {
        return vec4<f32>(0f, 0f, 0f, 0f);
    }
    let _e768 = textureDimensions(reflectionHistoryTexture, 0i);
    size_4 = vec2<f32>(vec2<i32>(_e768));
    let _e771 = size_4;
    limit_1 = (vec2(1f) - (vec2(0.5f) / _e771));
    let _e776 = back;
    let _e777 = size_4;
    let _e780 = limit_1;
    let _e782 = textureSampleLevel(reflectionHistoryTexture, reflectionHistorySampler, clamp(_e776, (vec2(0.5f) / _e777), _e780), 0f);
    c_8 = _e782.xyz;
    let _e784 = (*roughness_2);
    let _e785 = (*roughness_2);
    let _e787 = hi_3;
    let _e790 = unnamed_1.camera;
    let _e792 = hit_2;
    spread = min((((_e784 * _e785) * _e787) / max(distance(_e790.xyz, _e792), 0.1f)), 0.05f);
    let _e797 = spread;
    let _e799 = size_4[1u];
    if ((_e797 * _e799) >= 1f) {
        let _e802 = spread;
        let _e804 = size_4[1u];
        let _e807 = size_4[0u];
        let _e809 = spread;
        o = vec2<f32>(((_e802 * _e804) / _e807), _e809);
        let _e811 = back;
        let _e812 = o;
        let _e814 = size_4;
        let _e817 = limit_1;
        let _e819 = textureSampleLevel(reflectionHistoryTexture, reflectionHistorySampler, clamp((_e811 + _e812), (vec2(0.5f) / _e814), _e817), 0f);
        let _e821 = c_8;
        c_8 = (_e821 + _e819.xyz);
        let _e823 = back;
        let _e824 = o;
        let _e826 = size_4;
        let _e829 = limit_1;
        let _e831 = textureSampleLevel(reflectionHistoryTexture, reflectionHistorySampler, clamp((_e823 - _e824), (vec2(0.5f) / _e826), _e829), 0f);
        let _e833 = c_8;
        c_8 = (_e833 + _e831.xyz);
        let _e835 = back;
        let _e837 = o[0u];
        let _e839 = o[1u];
        let _e843 = size_4;
        let _e846 = limit_1;
        let _e848 = textureSampleLevel(reflectionHistoryTexture, reflectionHistorySampler, clamp((_e835 + vec2<f32>(_e837, -(_e839))), (vec2(0.5f) / _e843), _e846), 0f);
        let _e850 = c_8;
        c_8 = (_e850 + _e848.xyz);
        let _e852 = back;
        let _e854 = o[0u];
        let _e857 = o[1u];
        let _e860 = size_4;
        let _e863 = limit_1;
        let _e865 = textureSampleLevel(reflectionHistoryTexture, reflectionHistorySampler, clamp((_e852 + vec2<f32>(-(_e854), _e857)), (vec2(0.5f) / _e860), _e863), 0f);
        let _e867 = c_8;
        c_8 = (_e867 + _e865.xyz);
        let _e869 = c_8;
        c_8 = (_e869 * 0.2f);
    }
    let _e872 = surfaceMode[1u];
    if (_e872 < 0.5f) {
        let _e874 = c_8;
        param_97 = _e874;
        let _e875 = srgbToLinear_u0028_vf3_u003b((&param_97));
        c_8 = _e875;
    }
    let _e878 = unnamed_1.sun[3u];
    let _e880 = c_8;
    c_8 = (_e880 / vec3(max(_e878, 0.000001f)));
    let _e883 = uv_5;
    let _e884 = uv_5;
    let _e888 = back;
    let _e889 = back;
    edge_2 = min(min(_e883, (vec2(1f) - _e884)), min(_e888, (vec2(1f) - _e889)));
    let _e894 = fade_1;
    let _e896 = edge_2[0u];
    let _e898 = edge_2[1u];
    confidence = (_e894 * smoothstep(0f, 0.06f, min(_e896, _e898)));
    let _e902 = hi_3;
    let _e903 = reach_2;
    let _e907 = confidence;
    confidence = (_e907 * (1f - smoothstep(0.75f, 1f, (_e902 / _e903))));
    let _e909 = c_8;
    let _e910 = max(_e909, vec3<f32>(0f, 0f, 0f));
    let _e911 = confidence;
    let _e913 = settings[0u];
    return vec4<f32>(_e910.x, _e910.y, _e910.z, (_e911 * _e913));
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
    var q_15: vec4<f32>;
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

    let _e455 = unnamed.localLights[0i][1u];
    intensity = _e455;
    (*reflection_1) = vec3<f32>(0f, 0f, 0f);
    let _e456 = (*n_12);
    param_98 = _e456;
    let _e457 = (*v_7);
    param_99 = _e457;
    let _e458 = (*roughness_3);
    param_100 = _e458;
    let _e459 = screenReflection_u0028_vf3_u003b_vf3_u003b_f1_u003b((&param_98), (&param_99), (&param_100));
    traced = _e459;
    let _e460 = screenOcclusion_u0028_();
    let _e461 = (*ao_1);
    (*ao_1) = (_e461 * _e460);
    let _e463 = (*n_12);
    param_101 = _e463;
    let _e464 = (*v_7);
    param_102 = _e464;
    let _e465 = bakedIrradiance_u0028_vf3_u003b_vf3_u003b((&param_101), (&param_102));
    baked = _e465;
    let _e466 = intensity;
    if (_e466 < 0f) {
        let _e468 = baked;
        let _e471 = baked[3u];
        let _e474 = (*base_2);
        let _e476 = (*metallic_1);
        ambient = ((mix(vec3<f32>(0.12f, 0.12f, 0.12f), _e468.xyz, vec3(_e471)) * _e474) * (1f - _e476));
        let _e480 = traced[3u];
        if (_e480 > 0f) {
            let _e482 = (*n_12);
            let _e483 = (*v_7);
            nv = clamp(dot(_e482, _e483), 0f, 1f);
            c0_ = vec4<f32>(-1f, -0.0275f, -0.572f, 0.022f);
            c1_ = vec4<f32>(1f, 0.0425f, 1.04f, -0.04f);
            let _e486 = (*roughness_3);
            let _e487 = c0_;
            let _e489 = c1_;
            q_15 = ((_e487 * _e486) + _e489);
            let _e492 = q_15[0u];
            let _e494 = q_15[0u];
            let _e496 = nv;
            let _e501 = q_15[0u];
            let _e504 = q_15[1u];
            a004_ = ((min((_e492 * _e494), exp2((-9.28f * _e496))) * _e501) + _e504);
            let _e506 = a004_;
            let _e508 = q_15;
            ab = ((vec2<f32>(-1.04f, 1.04f) * _e506) + _e508.zw);
            let _e511 = traced;
            let _e514 = traced[3u];
            let _e516 = (*base_2);
            let _e517 = (*metallic_1);
            let _e521 = ab[0u];
            let _e524 = ab[1u];
            let _e528 = (*ao_1);
            (*reflection_1) = (((_e511.xyz * _e514) * ((mix(vec3<f32>(0.04f, 0.04f, 0.04f), _e516, vec3(_e517)) * _e521) + vec3(_e524))) * _e528);
        }
        let _e530 = ambient;
        let _e531 = (*ao_1);
        let _e533 = (*reflection_1);
        return ((_e530 * _e531) + _e533);
    }
    let _e538 = unnamed.reflectionData[2i][1u];
    layers = max(_e538, 1f);
    let _e540 = layers;
    grid_2 = vec2<f32>(6f, (8f * _e540));
    let _e543 = textureDimensions(environmentMapTexture, 0i);
    pitch_3 = (f32(vec2<i32>(_e543).x) / 6f);
    let _e551 = unnamed.bakedLight[3i][3u];
    if (_e551 > 0f) {
        let _e556 = unnamed.bakedLight[3i][3u];
        pitch_3 = _e556;
        let _e557 = textureDimensions(environmentMapTexture, 0i);
        let _e560 = pitch_3;
        grid_2 = (vec2<f32>(vec2<i32>(_e557)) / vec2(_e560));
    }
    let _e563 = (*v_7);
    let _e565 = (*n_12);
    r_2 = reflect(-(_e563), _e565);
    prefiltered = vec3<f32>(0f, 0f, 0f);
    irradianceOverPi = vec3<f32>(0f, 0f, 0f);
    rest = 1f;
    let _e570 = unnamed.reflectionData[2i][0u];
    probes = i32(_e570);
    if NO_PROBES {
        probes = 0i;
    }
    i_6 = 0i;
    loop {
        let _e572 = i_6;
        if (_e572 < 4i) {
            let _e574 = i_6;
            let _e575 = probes;
            let _e577 = rest;
            if ((_e574 >= _e575) || (_e577 <= 0f)) {
                break;
            }
            let _e580 = i_6;
            param_103 = _e580;
            let _e581 = world_1;
            param_104 = _e581;
            let _e582 = probeWeight_u0028_i1_u003b_vf3_u003b((&param_103), (&param_104));
            let _e583 = rest;
            w = min(_e582, _e583);
            let _e585 = w;
            if (_e585 <= 0f) {
                continue;
            }
            let _e587 = w;
            let _e588 = i_6;
            let _e594 = unnamed.reflectionData[(5i + (2i * _e588))][3u];
            scale = (_e587 * _e594);
            let _e596 = scale;
            let _e597 = i_6;
            param_105 = _e597;
            let _e598 = world_1;
            param_106 = _e598;
            let _e599 = r_2;
            param_107 = _e599;
            let _e600 = probeDirection_u0028_i1_u003b_vf3_u003b_vf3_u003b((&param_105), (&param_106), (&param_107));
            param_108 = _e600;
            let _e601 = pitch_3;
            param_109 = _e601;
            let _e602 = cubeFace_u0028_vf3_u003b_f1_u003b((&param_108), (&param_109));
            let _e603 = i_6;
            param_110 = _e602;
            param_111 = f32((_e603 + 1i));
            let _e606 = (*roughness_3);
            param_112 = _e606;
            let _e607 = grid_2;
            param_113 = _e607;
            let _e608 = layerSpecular_u0028_vf2_u003b_f1_u003b_f1_u003b_vf2_u003b((&param_110), (&param_111), (&param_112), (&param_113));
            let _e610 = prefiltered;
            prefiltered = (_e610 + (_e608 * _e596));
            let _e612 = scale;
            let _e613 = (*n_12);
            param_114 = _e613;
            let _e614 = pitch_3;
            param_115 = _e614;
            let _e615 = cubeFace_u0028_vf3_u003b_f1_u003b((&param_114), (&param_115));
            let _e616 = i_6;
            param_116 = _e615;
            param_117 = f32((_e616 + 1i));
            let _e619 = grid_2;
            param_118 = _e619;
            let _e620 = layerDiffuse_u0028_vf2_u003b_f1_u003b_vf2_u003b((&param_116), (&param_117), (&param_118));
            let _e622 = irradianceOverPi;
            irradianceOverPi = (_e622 + (_e620 * _e612));
            let _e624 = w;
            let _e625 = rest;
            rest = (_e625 - _e624);
            continue;
        } else {
            break;
        }
        continuing {
            let _e627 = i_6;
            i_6 = (_e627 + 1i);
        }
    }
    let _e629 = rest;
    if (_e629 > 0f) {
        let _e631 = rest;
        let _e632 = intensity;
        let _e634 = r_2;
        param_119 = _e634;
        let _e635 = pitch_3;
        param_120 = _e635;
        let _e636 = environmentFace_u0028_vf3_u003b_f1_u003b((&param_119), (&param_120));
        param_121 = _e636;
        param_122 = 0f;
        let _e637 = (*roughness_3);
        param_123 = _e637;
        let _e638 = grid_2;
        param_124 = _e638;
        let _e639 = layerSpecular_u0028_vf2_u003b_f1_u003b_f1_u003b_vf2_u003b((&param_121), (&param_122), (&param_123), (&param_124));
        let _e641 = prefiltered;
        prefiltered = (_e641 + (_e639 * (_e631 * _e632)));
        let _e643 = rest;
        let _e644 = intensity;
        let _e646 = (*n_12);
        param_125 = _e646;
        let _e647 = pitch_3;
        param_126 = _e647;
        let _e648 = environmentFace_u0028_vf3_u003b_f1_u003b((&param_125), (&param_126));
        param_127 = _e648;
        param_128 = 0f;
        let _e649 = grid_2;
        param_129 = _e649;
        let _e650 = layerDiffuse_u0028_vf2_u003b_f1_u003b_vf2_u003b((&param_127), (&param_128), (&param_129));
        let _e652 = irradianceOverPi;
        irradianceOverPi = (_e652 + (_e650 * (_e643 * _e644)));
    }
    let _e655 = baked[3u];
    if (_e655 > 0f) {
        let _e657 = baked;
        let _e660 = irradianceOverPi;
        dark = min(1f, (dot(_e657.xyz, vec3<f32>(0.2126f, 0.7152f, 0.0722f)) / max(dot(_e660, vec3<f32>(0.2126f, 0.7152f, 0.0722f)), 0.0001f)));
        let _e665 = dark;
        let _e667 = baked[3u];
        let _e669 = prefiltered;
        prefiltered = (_e669 * mix(1f, _e665, _e667));
        let _e671 = irradianceOverPi;
        let _e672 = baked;
        let _e675 = baked[3u];
        irradianceOverPi = mix(_e671, _e672.xyz, vec3(_e675));
    }
    let _e678 = prefiltered;
    let _e679 = traced;
    let _e682 = traced[3u];
    prefiltered = mix(_e678, _e679.xyz, vec3(_e682));
    let _e685 = (*n_12);
    let _e686 = (*v_7);
    let _e689 = (*roughness_3);
    param_130 = vec2<f32>(clamp(dot(_e685, _e686), 0f, 1f), _e689);
    let _e691 = pitch_3;
    param_131 = _e691;
    let _e692 = innerTile_u0028_vf2_u003b_f1_u003b((&param_130), (&param_131));
    lut = _e692;
    let _e693 = lut;
    let _e695 = grid_2;
    let _e697 = textureSampleLevel(environmentMapTexture, environmentMapSampler, ((_e693 + vec2<f32>(0f, 7f)) / _e695), 0f);
    ab_1 = _e697.xy;
    let _e699 = (*base_2);
    let _e700 = (*metallic_1);
    f0_ = mix(vec3<f32>(0.04f, 0.04f, 0.04f), _e699, vec3(_e700));
    let _e703 = f0_;
    let _e705 = ab_1[0u];
    let _e708 = ab_1[1u];
    f_4 = ((_e703 * _e705) + vec3(_e708));
    let _e711 = (*ao_1);
    let _e712 = prefiltered;
    let _e714 = f_4;
    (*reflection_1) = ((_e712 * _e711) * _e714);
    let _e716 = (*reflection_1);
    let _e717 = (*ao_1);
    let _e718 = irradianceOverPi;
    let _e720 = (*base_2);
    let _e722 = (*metallic_1);
    let _e725 = f_4;
    return (_e716 + ((((_e718 * _e717) * _e720) * (1f - _e722)) * (vec3(1f) - _e725)));
}

fn lightTexel_u0028_i1_u003b(index_1: ptr<function, i32>) -> vec4<f32> {
    let _e386 = (*index_1);
    let _e388 = (*index_1);
    let _e392 = textureLoad(localLightDataTexture, vec2<i32>((_e386 & 255i), (_e388 >> u32(8i))), 0i);
    return _e392;
}

fn localShadowMatrix_u0028_i1_u003b(tile_1: ptr<function, i32>) -> mat4x4<f32> {
    var at_4: i32;
    var param_132: i32;
    var param_133: i32;
    var param_134: i32;
    var param_135: i32;

    let _e394 = unnamed.localLights[0i][0u];
    let _e397 = (*tile_1);
    at_4 = ((4i * i32(_e394)) + (4i * _e397));
    let _e400 = at_4;
    param_132 = _e400;
    let _e401 = lightTexel_u0028_i1_u003b((&param_132));
    let _e402 = at_4;
    param_133 = (_e402 + 1i);
    let _e404 = lightTexel_u0028_i1_u003b((&param_133));
    let _e405 = at_4;
    param_134 = (_e405 + 2i);
    let _e407 = lightTexel_u0028_i1_u003b((&param_134));
    let _e408 = at_4;
    param_135 = (_e408 + 3i);
    let _e410 = lightTexel_u0028_i1_u003b((&param_135));
    return mat4x4<f32>(vec4<f32>(_e401.x, _e401.y, _e401.z, _e401.w), vec4<f32>(_e404.x, _e404.y, _e404.z, _e404.w), vec4<f32>(_e407.x, _e407.y, _e407.z, _e407.w), vec4<f32>(_e410.x, _e410.y, _e410.z, _e410.w));
}

fn localVisibility_u0028_f1_u003b_b1_u003b_vf3_u003b_vf3_u003b_f1_u003b_f1_u003b(setting: ptr<function, f32>, spot: ptr<function, bool>, position: ptr<function, vec3<f32>>, l_3: ptr<function, vec3<f32>>, distanceToLight: ptr<function, f32>, outerCos: ptr<function, f32>) -> f32 {
    var size_5: vec2<f32>;
    var tile_2: vec2<f32>;
    var slot: i32;
    var rows: i32;
    var footprint: f32;
    var normal: vec3<f32>;
    var param_136: vec3<f32>;
    var param_137: vec3<f32>;
    var nl: f32;
    var receiver: vec3<f32>;
    var face_3: i32;
    var local_17: i32;
    var param_138: vec3<f32>;
    var cell_1: vec2<i32>;
    var clip_4: vec4<f32>;
    var param_139: i32;
    var p_13: vec3<f32>;
    var uv_6: vec2<f32>;
    var texel_2: vec2<f32>;
    var first_1: vec2<f32>;
    var origin_2: vec2<f32>;
    var lo_4: vec2<f32>;
    var hi_4: vec2<f32>;
    var f_5: vec2<f32>;
    var z_2: f32;
    var a_4: f32;
    var b_2: f32;
    var c_9: f32;
    var d_8: f32;
    var phi_3237_: bool;
    var phi_3248_: bool;

    let _e420 = textureDimensions(localShadowMapTexture, 0i);
    size_5 = vec2<f32>(vec2<i32>(_e420));
    let _e424 = size_5[0u];
    tile_2 = vec2((_e424 / 6f));
    let _e427 = (*setting);
    slot = (i32(_e427) - 1i);
    let _e431 = size_5[1u];
    let _e433 = tile_2[1u];
    rows = i32(((_e431 / _e433) + 0.5f));
    let _e437 = (*distanceToLight);
    let _e440 = tile_2[0u];
    footprint = ((2f * _e437) / _e440);
    let _e442 = (*spot);
    if _e442 {
        let _e443 = (*outerCos);
        let _e444 = (*outerCos);
        let _e449 = (*outerCos);
        let _e453 = footprint;
        footprint = (_e453 * min(1f, (sqrt(max(0f, (1f - (_e443 * _e444)))) / max(0.001f, _e449))));
    }
    let _e455 = surfaceNormal_1;
    param_136 = _e455;
    param_137 = vec3<f32>(0f, 1f, 0f);
    let _e456 = unitOr_u0028_vf3_u003b_vf3_u003b((&param_136), (&param_137));
    normal = _e456;
    let _e457 = normal;
    let _e458 = (*l_3);
    nl = dot(_e457, _e458);
    let _e460 = nl;
    if (_e460 < 0f) {
        let _e462 = normal;
        normal = -(_e462);
    }
    let _e464 = world_1;
    let _e465 = footprint;
    let _e466 = normal;
    let _e467 = nl;
    let _e468 = nl;
    let _e474 = (*l_3);
    receiver = (_e464 + (((_e466 * sqrt(max(0f, (1f - (_e467 * _e468))))) + (_e474 * 0.125f)) * _e465));
    let _e479 = (*spot);
    if _e479 {
        local_17 = 0i;
    } else {
        let _e480 = receiver;
        let _e481 = (*position);
        param_138 = (_e480 - _e481);
        let _e483 = pointFace_u0028_vf3_u003b((&param_138));
        local_17 = _e483;
    }
    let _e484 = local_17;
    face_3 = _e484;
    let _e485 = slot;
    let _e486 = rows;
    let _e488 = face_3;
    let _e490 = slot;
    let _e491 = rows;
    cell_1 = vec2<i32>(((_e485 / _e486) + _e488), (_e490 - (i32(floor((f32(_e490) / f32(_e491)))) * _e491)));
    let _e501 = cell_1[1u];
    let _e504 = cell_1[0u];
    param_139 = ((6i * _e501) + _e504);
    let _e506 = localShadowMatrix_u0028_i1_u003b((&param_139));
    let _e507 = receiver;
    clip_4 = (_e506 * vec4<f32>(_e507.x, _e507.y, _e507.z, 1f));
    let _e514 = clip_4[3u];
    if (_e514 <= 0f) {
        return 1f;
    }
    let _e516 = clip_4;
    let _e519 = clip_4[3u];
    p_13 = (_e516.xyz / vec3(_e519));
    let _e523 = p_13[2u];
    let _e524 = (_e523 < 0f);
    phi_3237_ = _e524;
    if !(_e524) {
        let _e527 = p_13[2u];
        phi_3237_ = (_e527 > 1f);
    }
    let _e530 = phi_3237_;
    phi_3248_ = _e530;
    if !(_e530) {
        let _e532 = p_13;
        phi_3248_ = any((abs(_e532.xy) > vec2<f32>(1.00001f, 1.00001f)));
    }
    let _e538 = phi_3248_;
    if _e538 {
        return 1f;
    }
    let _e539 = p_13;
    uv_6 = ((_e539.xy * 0.5f) + vec2(0.5f));
    let _e545 = uv_6[1u];
    uv_6[1u] = (1f - _e545);
    let _e548 = uv_6;
    let _e549 = tile_2;
    texel_2 = ((_e548 * _e549) - vec2(0.5f));
    let _e553 = texel_2;
    first_1 = (floor(_e553) + vec2(0.5f));
    let _e557 = tile_2;
    let _e558 = cell_1;
    origin_2 = (_e557 * vec2<f32>(_e558));
    let _e561 = origin_2;
    let _e562 = first_1;
    let _e563 = tile_2;
    let _e568 = size_5;
    lo_4 = ((_e561 + clamp(_e562, vec2<f32>(0.5f, 0.5f), (_e563 - vec2(0.5f)))) / _e568);
    let _e570 = origin_2;
    let _e571 = first_1;
    let _e574 = tile_2;
    let _e579 = size_5;
    hi_4 = ((_e570 + clamp((_e571 + vec2(1f)), vec2<f32>(0.5f, 0.5f), (_e574 - vec2(0.5f)))) / _e579);
    let _e581 = texel_2;
    f_5 = fract(_e581);
    let _e584 = p_13[2u];
    z_2 = (_e584 - 0.0000005f);
    let _e586 = z_2;
    let _e587 = lo_4;
    let _e588 = textureSampleLevel(localShadowMapTexture, localShadowMapSampler, _e587, 0f);
    a_4 = step(_e586, _e588.x);
    let _e591 = z_2;
    let _e593 = hi_4[0u];
    let _e595 = lo_4[1u];
    let _e597 = textureSampleLevel(localShadowMapTexture, localShadowMapSampler, vec2<f32>(_e593, _e595), 0f);
    b_2 = step(_e591, _e597.x);
    let _e600 = z_2;
    let _e602 = lo_4[0u];
    let _e604 = hi_4[1u];
    let _e606 = textureSampleLevel(localShadowMapTexture, localShadowMapSampler, vec2<f32>(_e602, _e604), 0f);
    c_9 = step(_e600, _e606.x);
    let _e609 = z_2;
    let _e610 = hi_4;
    let _e611 = textureSampleLevel(localShadowMapTexture, localShadowMapSampler, _e610, 0f);
    d_8 = step(_e609, _e611.x);
    let _e614 = a_4;
    let _e615 = b_2;
    let _e617 = f_5[0u];
    let _e619 = c_9;
    let _e620 = d_8;
    let _e622 = f_5[0u];
    let _e625 = f_5[1u];
    let _e627 = (*setting);
    return mix(mix(mix(_e614, _e615, _e617), mix(_e619, _e620, _e622), _e625), 1f, fract(_e627));
}

fn directBrdf_u0028_vf3_u003b_f1_u003b_f1_u003b_f1_u003b_vf3_u003b_vf3_u003b_vf3_u003b(base_3: ptr<function, vec3<f32>>, metallic_2: ptr<function, f32>, roughness_4: ptr<function, f32>, highlight: ptr<function, f32>, n_13: ptr<function, vec3<f32>>, v_8: ptr<function, vec3<f32>>, l_4: ptr<function, vec3<f32>>) -> vec3<f32> {
    var h_3: vec3<f32>;
    var param_140: vec3<f32>;
    var param_141: vec3<f32>;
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
    var local_18: f32;
    var schlick: f32;
    var dielectric: vec3<f32>;
    var metal: vec3<f32>;

    let _e409 = (*v_8);
    let _e410 = (*l_4);
    param_140 = (_e409 + _e410);
    let _e412 = (*n_13);
    param_141 = _e412;
    let _e413 = unitOr_u0028_vf3_u003b_vf3_u003b((&param_140), (&param_141));
    h_3 = _e413;
    let _e414 = (*n_13);
    let _e415 = (*l_4);
    nl_1 = clamp(dot(_e414, _e415), 0f, 1f);
    let _e418 = (*n_13);
    let _e419 = (*v_8);
    nv_1 = clamp(dot(_e418, _e419), 0f, 1f);
    let _e422 = (*n_13);
    let _e423 = h_3;
    nh = clamp(dot(_e422, _e423), 0f, 1f);
    let _e426 = (*v_8);
    let _e427 = h_3;
    vh = clamp(dot(_e426, _e427), 0f, 1f);
    let _e430 = (*roughness_4);
    let _e431 = (*roughness_4);
    alpha = (_e430 * _e431);
    let _e433 = alpha;
    let _e434 = alpha;
    a2_ = (_e433 * _e434);
    let _e436 = nh;
    let _e437 = nh;
    let _e440 = a2_;
    let _e441 = nh;
    let _e443 = nh;
    f_6 = ((1f - (_e436 * _e437)) + ((_e440 * _e441) * _e443));
    let _e446 = a2_;
    let _e447 = f_6;
    let _e449 = f_6;
    distribution = (_e446 / ((3.1415927f * _e447) * _e449));
    let _e452 = nl_1;
    let _e453 = nv_1;
    let _e454 = nv_1;
    let _e456 = a2_;
    let _e459 = a2_;
    let _e463 = nv_1;
    let _e464 = nl_1;
    let _e465 = nl_1;
    let _e467 = a2_;
    let _e470 = a2_;
    smith = ((_e452 * sqrt((((_e453 * _e454) * (1f - _e456)) + _e459))) + (_e463 * sqrt((((_e464 * _e465) * (1f - _e467)) + _e470))));
    let _e475 = smith;
    if (_e475 > 0f) {
        let _e477 = (*highlight);
        let _e478 = distribution;
        let _e480 = smith;
        local_18 = ((_e477 * _e478) * (0.5f / _e480));
    } else {
        local_18 = 0f;
    }
    let _e483 = local_18;
    specular = _e483;
    let _e484 = vh;
    schlick = pow((1f - _e484), 5f);
    let _e487 = (*base_3);
    let _e490 = specular;
    let _e492 = schlick;
    dielectric = mix((_e487 / vec3(3.1415927f)), vec3(_e490), vec3((0.04f + (0.96f * _e492))));
    let _e497 = (*base_3);
    let _e498 = schlick;
    let _e501 = specular;
    metal = (mix(_e497, vec3<f32>(1f, 1f, 1f), vec3(_e498)) * _e501);
    let _e503 = nl_1;
    let _e505 = dielectric;
    let _e506 = metal;
    let _e507 = (*metallic_2);
    return (mix(_e505, _e506, vec3(_e507)) * (3.1415927f * _e503));
}

fn ripples_u0028_vf2_u003b_f1_u003b(xz_1: ptr<function, vec2<f32>>, time_2: ptr<function, f32>) -> vec2<f32> {
    var slope_1: vec2<f32>;
    var layer_6: i32;
    var p_14: vec2<f32>;
    var cell_2: vec2<f32>;
    var seed: f32;
    var param_142: vec2<f32>;
    var center_2: vec2<f32>;
    var param_143: vec2<f32>;
    var age: f32;
    var d_9: vec2<f32>;
    var r_3: f32;
    var ring: f32;
    var wave: f32;
    var local_19: vec2<f32>;

    slope_1 = vec2<f32>(0f, 0f);
    layer_6 = 0i;
    loop {
        let _e401 = layer_6;
        if (_e401 < 2i) {
            let _e403 = (*xz_1);
            let _e405 = layer_6;
            let _e408 = layer_6;
            p_14 = ((_e403 * 3.1f) + vec2<f32>((f32(_e405) * 17.3f), (f32(_e408) * 7.9f)));
            let _e413 = p_14;
            cell_2 = floor(_e413);
            let _e415 = cell_2;
            let _e416 = layer_6;
            param_142 = (_e415 + vec2((f32(_e416) * 31f)));
            let _e421 = hash21_u0028_vf2_u003b((&param_142));
            seed = _e421;
            let _e422 = cell_2;
            let _e425 = seed;
            let _e426 = cell_2;
            param_143 = (_e426 + vec2(5.7f));
            let _e429 = hash21_u0028_vf2_u003b((&param_143));
            center_2 = ((_e422 + vec2(0.25f)) + (vec2<f32>(_e425, _e429) * 0.5f));
            let _e433 = (*time_2);
            let _e435 = seed;
            age = fract(((_e433 * 1.1f) + (_e435 * 7.3f)));
            let _e439 = p_14;
            let _e440 = center_2;
            d_9 = (_e439 - _e440);
            let _e442 = d_9;
            r_3 = length(_e442);
            let _e444 = r_3;
            let _e445 = age;
            ring = (_e444 - (_e445 * 0.45f));
            let _e448 = ring;
            let _e451 = ring;
            let _e453 = ring;
            let _e458 = age;
            wave = ((sin((_e448 * 42f)) * exp(((-(_e451) * _e453) * 160f))) * (1f - _e458));
            let _e461 = r_3;
            if (_e461 > 0.0001f) {
                let _e463 = d_9;
                let _e464 = r_3;
                let _e467 = wave;
                local_19 = ((_e463 / vec2(_e464)) * _e467);
            } else {
                local_19 = vec2<f32>(0f, 0f);
            }
            let _e469 = local_19;
            let _e470 = slope_1;
            slope_1 = (_e470 + _e469);
            continue;
        } else {
            break;
        }
        continuing {
            let _e472 = layer_6;
            layer_6 = (_e472 + 1i);
        }
    }
    let _e474 = slope_1;
    return (_e474 * 0.5f);
}

fn applyWeather_u0028_vf3_u003b_f1_u003b_f1_u003b_f1_u003b_vf3_u003b_vf3_u003b(base_4: ptr<function, vec3<f32>>, metallic_3: ptr<function, f32>, roughness_5: ptr<function, f32>, ao_2: ptr<function, f32>, n_14: ptr<function, vec3<f32>>, geometric: ptr<function, vec3<f32>>) {
    var boxes: f32;
    var param_144: vec3<f32>;
    var cover_3: f32;
    var param_145: vec3<f32>;
    var param_146: vec3<f32>;
    var param_147: i32;
    var wet: f32;
    var snow: f32;
    var param_148: vec3<f32>;
    var param_149: vec3<f32>;
    var param_150: i32;
    var puddles: f32;
    var rings: f32;
    var up_1: f32;
    var xz_2: vec2<f32>;
    var pattern: f32;
    var param_151: vec2<f32>;
    var param_152: vec2<f32>;
    var param_153: vec2<f32>;
    var w_1: f32;
    var water: f32;
    var slope_2: vec2<f32>;
    var local_20: vec2<f32>;
    var param_154: vec2<f32>;
    var param_155: f32;
    var level: f32;
    var lying: f32;
    var param_156: vec2<f32>;

    let _e419 = world_1;
    param_144 = _e419;
    let _e420 = shelterCover_u0028_vf3_u003b((&param_144));
    boxes = _e420;
    let _e421 = boxes;
    let _e422 = world_1;
    param_145 = _e422;
    let _e423 = (*geometric);
    param_146 = _e423;
    param_147 = 0i;
    let _e424 = mapCover_u0028_vf3_u003b_vf3_u003b_i1_u003b((&param_145), (&param_146), (&param_147));
    cover_3 = max(_e421, _e424);
    let _e429 = unnamed.weatherData[0i][0u];
    let _e433 = unnamed.weatherData[1i][0u];
    let _e434 = cover_3;
    wet = mix(_e429, _e433, _e434);
    snow = 0f;
    let _e439 = unnamed.weatherData[0i][2u];
    let _e443 = unnamed.weatherData[1i][1u];
    if ((_e439 + _e443) > 0f) {
        let _e449 = unnamed.weatherData[0i][2u];
        let _e453 = unnamed.weatherData[1i][1u];
        let _e454 = boxes;
        let _e455 = world_1;
        param_148 = _e455;
        let _e456 = (*geometric);
        param_149 = _e456;
        param_150 = 1i;
        let _e457 = mapCover_u0028_vf3_u003b_vf3_u003b_i1_u003b((&param_148), (&param_149), (&param_150));
        snow = mix(_e449, _e453, max(_e454, _e457));
    }
    let _e463 = unnamed.weatherData[0i][1u];
    let _e464 = cover_3;
    puddles = (_e463 * (1f - _e464));
    let _e470 = unnamed.weatherData[20i][3u];
    let _e471 = cover_3;
    rings = (_e470 * (1f - _e471));
    let _e475 = (*geometric)[1u];
    up_1 = clamp(_e475, 0f, 1f);
    let _e477 = world_1;
    let _e482 = unnamed.weatherData[2i][3u];
    xz_2 = (_e477.xz / vec2(max(_e482, 0.001f)));
    let _e486 = xz_2;
    param_151 = _e486;
    let _e487 = noise2_u0028_vf2_u003b((&param_151));
    let _e489 = xz_2;
    param_152 = ((_e489 * 2.7f) + vec2(3.1f));
    let _e493 = noise2_u0028_vf2_u003b((&param_152));
    let _e496 = xz_2;
    param_153 = ((_e496 * 7.3f) + vec2(1.7f));
    let _e500 = noise2_u0028_vf2_u003b((&param_153));
    pattern = (((0.62f * _e487) + (0.26f * _e493)) + (0.12f * _e500));
    let _e503 = wet;
    if (_e503 > 0f) {
        let _e505 = wet;
        let _e506 = up_1;
        let _e510 = pattern;
        w_1 = ((_e505 * (0.45f + (0.55f * _e506))) * (0.85f + (0.3f * _e510)));
        let _e514 = w_1;
        w_1 = clamp(_e514, 0f, 1f);
        let _e516 = w_1;
        let _e518 = (*metallic_3);
        let _e522 = (*base_4);
        (*base_4) = (_e522 * (1f - ((0.5f * _e516) * (1f - _e518))));
        let _e524 = (*roughness_5);
        let _e525 = (*roughness_5);
        let _e527 = w_1;
        (*roughness_5) = mix(_e524, min(_e525, 0.12f), _e527);
    }
    let _e529 = puddles;
    let _e531 = up_1;
    if ((_e529 > 0f) && (_e531 > 0.9f)) {
        let _e534 = puddles;
        let _e537 = puddles;
        let _e540 = pattern;
        let _e543 = up_1;
        water = (smoothstep(((1f - _e534) - 0.04f), ((1f - _e537) + 0.04f), (1f - _e540)) * smoothstep(0.9f, 0.97f, _e543));
        let _e546 = water;
        let _e548 = (*metallic_3);
        let _e552 = (*base_4);
        (*base_4) = (_e552 * (1f - ((0.35f * _e546) * (1f - _e548))));
        let _e554 = (*metallic_3);
        let _e555 = water;
        (*metallic_3) = mix(_e554, 0f, _e555);
        let _e557 = (*roughness_5);
        let _e558 = water;
        (*roughness_5) = mix(_e557, 0.02f, _e558);
        let _e560 = (*ao_2);
        let _e561 = water;
        (*ao_2) = mix(_e560, 1f, _e561);
        let _e563 = rings;
        if (_e563 > 0f) {
            let _e565 = rings;
            let _e566 = world_1;
            param_154 = _e566.xz;
            let _e570 = unnamed_1.camera[3u];
            param_155 = _e570;
            let _e571 = ripples_u0028_vf2_u003b_f1_u003b((&param_154), (&param_155));
            local_20 = (_e571 * _e565);
        } else {
            local_20 = vec2<f32>(0f, 0f);
        }
        let _e573 = local_20;
        slope_2 = _e573;
        let _e574 = (*n_14);
        let _e576 = slope_2[0u];
        let _e579 = slope_2[1u];
        let _e583 = water;
        (*n_14) = normalize(mix(_e574, normalize(vec3<f32>(-(_e576), 1f, -(_e579))), vec3(_e583)));
    }
    let _e587 = snow;
    if (_e587 > 0f) {
        let _e589 = up_1;
        level = smoothstep(0.35f, 0.8f, _e589);
        let _e591 = level;
        let _e592 = snow;
        let _e595 = snow;
        let _e598 = pattern;
        let _e601 = world_1;
        param_156 = (_e601.xz * 9.1f);
        let _e604 = noise2_u0028_vf2_u003b((&param_156));
        lying = (_e591 * smoothstep(((1f - _e592) - 0.1f), ((1f - _e595) + 0.1f), ((1f - (0.5f * _e598)) - (0.5f * _e604))));
        let _e609 = lying;
        snowCover = _e609;
        let _e610 = (*base_4);
        let _e611 = lying;
        (*base_4) = mix(_e610, vec3<f32>(0.88f, 0.9f, 0.93f), vec3(_e611));
        let _e614 = (*metallic_3);
        let _e615 = lying;
        (*metallic_3) = mix(_e614, 0f, _e615);
        let _e617 = (*roughness_5);
        let _e618 = lying;
        (*roughness_5) = mix(_e617, 0.7f, _e618);
        let _e620 = (*ao_2);
        let _e621 = lying;
        (*ao_2) = mix(_e620, 1f, _e621);
        let _e623 = (*n_14);
        let _e624 = (*geometric);
        let _e625 = lying;
        (*n_14) = normalize(mix(_e623, _e624, vec3(_e625)));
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
    var local_21: vec3<f32>;
    var param_157: vec3<f32>;
    var param_158: vec3<f32>;

    let _e400 = world_1;
    let _e401 = dpdx(_e400);
    dx = _e401;
    let _e402 = world_1;
    let _e403 = dpdy(_e402);
    dy = _e403;
    let _e404 = coord_1;
    let _e405 = dpdx(_e404);
    uvX = _e405;
    let _e406 = coord_1;
    let _e407 = dpdy(_e406);
    uvY = _e407;
    let _e409 = uvX[0u];
    let _e411 = uvY[1u];
    let _e414 = uvX[1u];
    let _e416 = uvY[0u];
    det_1 = ((_e409 * _e411) - (_e414 * _e416));
    let _e419 = det_1;
    let _e420 = det_1;
    let _e422 = uvX;
    let _e423 = uvX;
    let _e426 = uvY;
    let _e427 = uvY;
    if ((_e419 * _e420) <= ((0.0000000001f * dot(_e422, _e423)) * dot(_e426, _e427))) {
        let _e431 = (*n_15);
        return _e431;
    }
    let _e432 = dx;
    let _e434 = uvY[1u];
    let _e436 = dy;
    let _e438 = uvX[1u];
    let _e441 = det_1;
    du = (((_e432 * _e434) - (_e436 * _e438)) * sign(_e441));
    let _e444 = dy;
    let _e446 = uvX[0u];
    let _e448 = dx;
    let _e450 = uvY[0u];
    let _e453 = det_1;
    dv = (((_e444 * _e446) - (_e448 * _e450)) * sign(_e453));
    let _e456 = du;
    let _e457 = (*n_15);
    let _e458 = (*n_15);
    let _e459 = du;
    tangent = (_e456 - (_e457 * dot(_e458, _e459)));
    let _e463 = tangent;
    let _e464 = tangent;
    let _e466 = du;
    let _e467 = du;
    if (dot(_e463, _e464) <= (0.0000000001f * dot(_e466, _e467))) {
        let _e471 = (*n_15);
        return _e471;
    }
    let _e472 = tangent;
    tangent = normalize(_e472);
    let _e474 = (*n_15);
    let _e475 = tangent;
    bitangent = cross(_e474, _e475);
    let _e477 = bitangent;
    let _e478 = dv;
    handedness = dot(_e477, _e478);
    let _e480 = handedness;
    let _e481 = handedness;
    let _e483 = dv;
    let _e484 = dv;
    if ((_e480 * _e481) <= (0.0000000001f * dot(_e483, _e484))) {
        let _e488 = (*n_15);
        return _e488;
    }
    let _e489 = (*sampleRGB);
    local_21 = ((_e489 * 2f) - vec3(1f));
    let _e495 = unnamed_1.emissionNormal[3u];
    let _e496 = local_21;
    let _e498 = (_e496.xy * _e495);
    local_21[0u] = _e498.x;
    local_21[1u] = _e498.y;
    let _e503 = tangent;
    let _e505 = local_21[0u];
    let _e507 = bitangent;
    let _e508 = handedness;
    let _e512 = local_21[1u];
    let _e515 = (*n_15);
    let _e517 = local_21[2u];
    param_157 = (((_e503 * _e505) + ((_e507 * sign(_e508)) * _e512)) + (_e515 * _e517));
    let _e520 = (*n_15);
    param_158 = _e520;
    let _e521 = unitOr_u0028_vf3_u003b_vf3_u003b((&param_157), (&param_158));
    return _e521;
}

fn physicalColor_u0028_() -> vec4<f32> {
    var base_5: vec4<f32>;
    var emission: vec3<f32>;
    var orm: vec3<f32>;
    var n_16: vec3<f32>;
    var param_159: vec3<f32>;
    var param_160: vec3<f32>;
    var dpdx_4: vec3<f32>;
    var dpdy_4: vec3<f32>;
    var depthSlope_2: vec2<f32>;
    var tile_3: vec2<f32>;
    var edge_3: vec2<f32>;
    var uv_7: vec2<f32>;
    var colorMap: vec4<f32>;
    var param_161: vec3<f32>;
    var param_162: vec3<f32>;
    var param_163: vec3<f32>;
    var param_164: vec3<f32>;
    var metallic_4: f32;
    var roughness_6: f32;
    var ao_3: f32;
    var thin: vec3<f32>;
    var weather: bool;
    var b_3: vec3<f32>;
    var param_165: vec3<f32>;
    var param_166: vec3<f32>;
    var param_167: vec3<f32>;
    var param_168: f32;
    var param_169: f32;
    var param_170: f32;
    var param_171: vec3<f32>;
    var param_172: vec3<f32>;
    var shadedBase: vec3<f32>;
    var translucent: bool;
    var farBase: vec3<f32>;
    var v_9: vec3<f32>;
    var param_173: vec3<f32>;
    var param_174: vec3<f32>;
    var l_5: vec3<f32>;
    var param_175: vec3<f32>;
    var param_176: vec3<f32>;
    var shadow_1: f32;
    var direct_1: vec3<f32>;
    var param_177: vec3<f32>;
    var param_178: vec3<f32>;
    var local_22: f32;
    var param_179: vec3<f32>;
    var param_180: vec3<f32>;
    var param_181: vec3<f32>;
    var param_182: vec2<f32>;
    var param_183: f32;
    var param_184: vec3<f32>;
    var param_185: f32;
    var param_186: f32;
    var param_187: f32;
    var param_188: vec3<f32>;
    var param_189: vec3<f32>;
    var param_190: vec3<f32>;
    var first_2: i32;
    var count_4: i32;
    var clustered: bool;
    var grid_3: vec4<f32>;
    var slices: vec4<f32>;
    var ndc_7: vec2<f32>;
    var tile_4: vec2<i32>;
    var range_1: f32;
    var slice: i32;
    var local_23: i32;
    var cluster: i32;
    var ranges: vec4<f32>;
    var param_191: i32;
    var entry: vec2<f32>;
    var local_24: vec2<f32>;
    var k_3: i32;
    var item: i32;
    var i_7: i32;
    var param_192: i32;
    var offset_13: i32;
    var source: vec4<f32>;
    var param_193: i32;
    var intensity_1: vec4<f32>;
    var param_194: i32;
    var delta_1: vec3<f32>;
    var d2_: f32;
    var r2_: f32;
    var toward: vec3<f32>;
    var ratio: f32;
    var cutoff: f32;
    var attenuation: f32;
    var spot_1: bool;
    var cone: vec4<f32>;
    var param_195: i32;
    var settings_1: vec4<f32>;
    var param_196: i32;
    var angle: f32;
    var param_197: f32;
    var param_198: bool;
    var param_199: vec3<f32>;
    var param_200: vec3<f32>;
    var param_201: f32;
    var param_202: f32;
    var reflected: vec3<f32>;
    var param_203: vec3<f32>;
    var param_204: f32;
    var param_205: f32;
    var param_206: f32;
    var param_207: vec3<f32>;
    var param_208: vec3<f32>;
    var param_209: vec3<f32>;
    var ambient_1: vec3<f32>;
    var reflection_2: vec3<f32>;
    var param_210: vec3<f32>;
    var param_211: f32;
    var param_212: f32;
    var param_213: f32;
    var param_214: vec3<f32>;
    var param_215: vec3<f32>;
    var param_216: vec3<f32>;
    var behind_1: vec3<f32>;
    var mirrored: vec3<f32>;
    var param_217: vec3<f32>;
    var param_218: f32;
    var param_219: f32;
    var param_220: f32;
    var param_221: vec3<f32>;
    var param_222: vec3<f32>;
    var param_223: vec3<f32>;
    var flash_1: vec3<f32>;
    var param_224: vec3<f32>;
    var param_225: f32;
    var param_226: f32;
    var param_227: vec3<f32>;
    var view_1: i32;
    var param_228: i32;
    var param_229: vec3<f32>;
    var param_230: vec3<f32>;
    var param_231: f32;
    var param_232: vec3<f32>;
    var param_233: vec3<f32>;
    var param_234: vec3<f32>;
    var param_235: f32;
    var radiance: vec3<f32>;
    var param_236: vec3<f32>;
    var param_237: vec3<f32>;
    var phi_5964_: bool;
    var phi_6053_: bool;
    var phi_6061_: bool;
    var phi_6069_: bool;
    var phi_6084_: bool;

    let _e529 = unnamed_1.baseFactor;
    let _e530 = albedo_1;
    base_5 = (_e529 * _e530);
    let _e533 = unnamed_1.emissionNormal;
    emission = _e533.xyz;
    orm = vec3<f32>(1f, 1f, 1f);
    let _e535 = surfaceNormal_1;
    param_159 = _e535;
    param_160 = vec3<f32>(0f, 1f, 0f);
    let _e536 = unitOr_u0028_vf3_u003b_vf3_u003b((&param_159), (&param_160));
    n_16 = _e536;
    let _e537 = world_1;
    let _e538 = dpdx(_e537);
    dpdx_4 = _e538;
    let _e539 = world_1;
    let _e540 = dpdy(_e539);
    dpdy_4 = _e540;
    let _e542 = gl_FragCoord_1[2u];
    let _e543 = dpdx(_e542);
    let _e545 = gl_FragCoord_1[2u];
    let _e546 = dpdy(_e545);
    depthSlope_2 = vec2<f32>(_e543, _e546);
    let _e549 = metalRoughOcclusion[3u];
    if (_e549 > 0.5f) {
        let _e551 = mapRegion;
        tile_3 = (_e551.zw * 0.5f);
        let _e554 = textureDimensions(atlasTexture, 0i);
        edge_3 = (vec2(0.5f) / vec2<f32>(vec2<i32>(_e554)));
        let _e559 = mapRegion;
        let _e561 = coord_1;
        let _e562 = tile_3;
        let _e564 = edge_3;
        let _e565 = edge_3;
        let _e566 = tile_3;
        let _e567 = edge_3;
        uv_7 = (_e559.xy + clamp((_e561 * _e562), _e564, max(_e565, (_e566 - _e567))));
        let _e572 = uv_7;
        let _e573 = textureSample(atlasTexture, atlasSampler, _e572);
        colorMap = _e573;
        let _e574 = colorMap;
        param_161 = _e574.xyz;
        let _e576 = srgbToLinear_u0028_vf3_u003b((&param_161));
        let _e578 = colorMap[3u];
        let _e583 = base_5;
        base_5 = (_e583 * vec4<f32>(_e576.x, _e576.y, _e576.z, _e578));
        let _e585 = uv_7;
        let _e587 = tile_3[0u];
        let _e590 = textureSample(atlasTexture, atlasSampler, (_e585 + vec2<f32>(_e587, 0f)));
        let _e591 = n_16;
        param_162 = _e591;
        param_163 = _e590.xyz;
        let _e593 = mappedNormal_u0028_vf3_u003b_vf3_u003b((&param_162), (&param_163));
        n_16 = _e593;
        let _e594 = uv_7;
        let _e596 = tile_3[1u];
        let _e599 = textureSample(atlasTexture, atlasSampler, (_e594 + vec2<f32>(0f, _e596)));
        orm = _e599.xyz;
        let _e601 = uv_7;
        let _e602 = tile_3;
        let _e604 = textureSample(atlasTexture, atlasSampler, (_e601 + _e602));
        param_164 = _e604.xyz;
        let _e606 = srgbToLinear_u0028_vf3_u003b((&param_164));
        let _e607 = emission;
        emission = (_e607 * _e606);
    }
    let _e610 = metalRoughOcclusion[0u];
    let _e612 = orm[2u];
    metallic_4 = clamp((_e610 * _e612), 0f, 1f);
    let _e616 = metalRoughOcclusion[1u];
    let _e618 = orm[1u];
    roughness_6 = clamp((_e616 * _e618), 0.045f, 1f);
    let _e622 = orm[0u];
    let _e624 = metalRoughOcclusion[2u];
    ao_3 = mix(1f, _e622, _e624);
    let _e627 = unnamed_1.drawThin;
    thin = _e627.xyz;
    let _e632 = unnamed.weatherData[1i][3u];
    let _e633 = (_e632 > 0f);
    phi_5964_ = _e633;
    if !(_e633) {
        let _e637 = unnamed.weatherData[0i];
        let _e640 = unnamed.weatherData[0i];
        let _e645 = unnamed.weatherData[1i][0u];
        let _e650 = unnamed.weatherData[1i][1u];
        phi_5964_ = (((dot(_e637, _e640) + _e645) + _e650) > 0f);
    }
    let _e654 = phi_5964_;
    weather = _e654;
    if NO_WEATHER {
        weather = false;
    }
    let _e655 = weather;
    if _e655 {
        let _e656 = base_5;
        b_3 = _e656.xyz;
        let _e658 = surfaceNormal_1;
        param_165 = _e658;
        param_166 = vec3<f32>(0f, 1f, 0f);
        let _e659 = unitOr_u0028_vf3_u003b_vf3_u003b((&param_165), (&param_166));
        let _e660 = b_3;
        param_167 = _e660;
        let _e661 = metallic_4;
        param_168 = _e661;
        let _e662 = roughness_6;
        param_169 = _e662;
        let _e663 = ao_3;
        param_170 = _e663;
        let _e664 = n_16;
        param_171 = _e664;
        param_172 = _e659;
        applyWeather_u0028_vf3_u003b_f1_u003b_f1_u003b_f1_u003b_vf3_u003b_vf3_u003b((&param_167), (&param_168), (&param_169), (&param_170), (&param_171), (&param_172));
        let _e665 = param_167;
        b_3 = _e665;
        let _e666 = param_168;
        metallic_4 = _e666;
        let _e667 = param_169;
        roughness_6 = _e667;
        let _e668 = param_170;
        ao_3 = _e668;
        let _e669 = param_171;
        n_16 = _e669;
        let _e670 = b_3;
        base_5[0u] = _e670.x;
        base_5[1u] = _e670.y;
        base_5[2u] = _e670.z;
    }
    let _e677 = base_5;
    shadedBase = _e677.xyz;
    let _e679 = metallic_4;
    let _e681 = snowCover;
    let _e684 = thin;
    thin = (_e684 * ((1f - _e679) * (1f - _e681)));
    let _e686 = thin;
    translucent = any((_e686 > vec3<f32>(0f, 0f, 0f)));
    let _e689 = shadedBase;
    let _e690 = thin;
    let _e695 = shadedBase;
    shadedBase = (_e695 / max(vec3<f32>(1f, 1f, 1f), (_e689 * (vec3(1f) + _e690))));
    let _e697 = shadedBase;
    let _e698 = thin;
    farBase = (_e697 * _e698);
    let _e701 = unnamed_1.camera;
    let _e703 = world_1;
    param_173 = (_e701.xyz - _e703);
    let _e705 = n_16;
    param_174 = _e705;
    let _e706 = unitOr_u0028_vf3_u003b_vf3_u003b((&param_173), (&param_174));
    v_9 = _e706;
    let _e708 = unnamed_1.sun;
    param_175 = _e708.xyz;
    param_176 = vec3<f32>(0f, 0f, 0f);
    let _e710 = unitOr_u0028_vf3_u003b_vf3_u003b((&param_175), (&param_176));
    l_5 = _e710;
    shadow_1 = 1f;
    direct_1 = vec3<f32>(0f, 0f, 0f);
    phi_6053_ = NO_CASCADES;
    if !(NO_CASCADES) {
        let _e714 = unnamed.cascadeView[3u];
        phi_6053_ = (_e714 < 0.5f);
    }
    let _e717 = phi_6053_;
    phi_6061_ = _e717;
    if !(_e717) {
        let _e719 = n_16;
        let _e720 = l_5;
        phi_6061_ = (dot(_e719, _e720) > 0f);
    }
    let _e724 = phi_6061_;
    let _e725 = translucent;
    let _e726 = (_e724 || _e725);
    phi_6069_ = _e726;
    if !(_e726) {
        let _e728 = debugView_u0028_();
        phi_6069_ = (_e728 == 9i);
    }
    let _e731 = phi_6069_;
    if _e731 {
        let _e732 = surfaceNormal_1;
        param_177 = _e732;
        let _e733 = n_16;
        param_178 = _e733;
        let _e734 = unitOr_u0028_vf3_u003b_vf3_u003b((&param_177), (&param_178));
        let _e735 = translucent;
        phi_6084_ = _e735;
        if _e735 {
            let _e736 = n_16;
            let _e737 = l_5;
            phi_6084_ = (dot(_e736, _e737) < 0f);
        }
        let _e741 = phi_6084_;
        if _e741 {
            let _e744 = unnamed_1.drawThin[3u];
            local_22 = _e744;
        } else {
            local_22 = 0f;
        }
        param_179 = _e734;
        let _e745 = dpdx_4;
        param_180 = _e745;
        let _e746 = dpdy_4;
        param_181 = _e746;
        let _e747 = depthSlope_2;
        param_182 = _e747;
        let _e748 = local_22;
        param_183 = _e748;
        let _e749 = sunVisibility_u0028_vf3_u003b_vf3_u003b_vf3_u003b_vf2_u003b_f1_u003b((&param_179), (&param_180), (&param_181), (&param_182), (&param_183));
        shadow_1 = _e749;
        let _e750 = shadow_1;
        if (_e750 > 0f) {
            let _e752 = shadedBase;
            param_184 = _e752;
            let _e753 = metallic_4;
            param_185 = _e753;
            let _e754 = roughness_6;
            param_186 = _e754;
            param_187 = 1f;
            let _e755 = n_16;
            param_188 = _e755;
            let _e756 = v_9;
            param_189 = _e756;
            let _e757 = l_5;
            param_190 = _e757;
            let _e758 = directBrdf_u0028_vf3_u003b_f1_u003b_f1_u003b_f1_u003b_vf3_u003b_vf3_u003b_vf3_u003b((&param_184), (&param_185), (&param_186), (&param_187), (&param_188), (&param_189), (&param_190));
            direct_1 = _e758;
            let _e759 = translucent;
            if _e759 {
                let _e760 = farBase;
                let _e761 = n_16;
                let _e762 = l_5;
                let _e768 = direct_1;
                direct_1 = (_e768 + (_e760 * (0.96f * max(-(dot(_e761, _e762)), 0f))));
            }
            let _e772 = unnamed.skyLight[0i];
            let _e774 = shadow_1;
            let _e776 = direct_1;
            direct_1 = (_e776 * (_e772.xyz * _e774));
        }
    }
    first_2 = 0i;
    count_4 = 0i;
    let _e781 = unnamed.localLights[0i][0u];
    clustered = (_e781 > 0.5f);
    if NO_LOCAL_LIGHTS {
        clustered = false;
    }
    let _e783 = clustered;
    if _e783 {
        let _e786 = unnamed.localLights[1i];
        grid_3 = _e786;
        let _e789 = unnamed.localLights[2i];
        slices = _e789;
        let _e790 = screenPosition;
        let _e793 = screenPosition[2u];
        ndc_7 = (_e790.xy / vec2(_e793));
        let _e796 = ndc_7;
        let _e800 = grid_3;
        let _e804 = grid_3;
        tile_4 = vec2<i32>(clamp(floor((((_e796 * 0.5f) + vec2(0.5f)) * _e800.xy)), vec2<f32>(0f, 0f), (_e804.xy - vec2(1f))));
        let _e810 = world_1;
        let _e812 = unnamed_1.camera;
        range_1 = length((_e810 - _e812.xyz));
        let _e816 = range_1;
        let _e818 = slices[0u];
        if (_e816 <= _e818) {
            local_23 = 0i;
        } else {
            let _e820 = range_1;
            let _e822 = slices[0u];
            let _e826 = slices[1u];
            local_23 = i32(floor((log((_e820 / _e822)) * _e826)));
        }
        let _e830 = local_23;
        slice = _e830;
        let _e831 = slice;
        let _e833 = grid_3[2u];
        if (_e831 < i32(_e833)) {
            let _e836 = slice;
            let _e838 = grid_3[1u];
            let _e842 = tile_4[1u];
            let _e845 = grid_3[0u];
            let _e849 = tile_4[0u];
            cluster = ((((_e836 * i32(_e838)) + _e842) * i32(_e845)) + _e849);
            let _e852 = grid_3[3u];
            let _e854 = cluster;
            param_191 = (i32(_e852) + (_e854 / 2i));
            let _e857 = lightTexel_u0028_i1_u003b((&param_191));
            ranges = _e857;
            let _e858 = cluster;
            if ((_e858 & 1i) == 0i) {
                let _e861 = ranges;
                local_24 = _e861.xy;
            } else {
                let _e863 = ranges;
                local_24 = _e863.zw;
            }
            let _e865 = local_24;
            entry = _e865;
            let _e867 = entry[0u];
            first_2 = i32(_e867);
            let _e870 = entry[1u];
            count_4 = i32(_e870);
        }
    }
    k_3 = 0i;
    loop {
        let _e872 = k_3;
        let _e873 = count_4;
        if (_e872 < _e873) {
            let _e875 = first_2;
            let _e876 = k_3;
            item = (_e875 + _e876);
            let _e881 = unnamed.localLights[2i][2u];
            let _e883 = item;
            param_192 = (i32(_e881) + (_e883 / 4i));
            let _e886 = lightTexel_u0028_i1_u003b((&param_192));
            let _e887 = item;
            let _e888 = (_e887 & 3i);
            i_7 = i32(select(select(select(_e886[0i], _e886[1i], (1i == _e888)), _e886[2i], (2i == _e888)), _e886[3i], (3i == _e888)));
            let _e904 = i_7;
            offset_13 = (4i * _e904);
            let _e906 = offset_13;
            param_193 = _e906;
            let _e907 = lightTexel_u0028_i1_u003b((&param_193));
            source = _e907;
            let _e908 = offset_13;
            param_194 = (_e908 + 1i);
            let _e910 = lightTexel_u0028_i1_u003b((&param_194));
            intensity_1 = _e910;
            let _e911 = intensity_1;
            if !(any((_e911.xyz > vec3<f32>(0f, 0f, 0f)))) {
                continue;
            }
            let _e916 = source;
            let _e918 = world_1;
            delta_1 = (_e916.xyz - _e918);
            let _e920 = delta_1;
            let _e921 = delta_1;
            d2_ = dot(_e920, _e921);
            let _e924 = source[3u];
            let _e926 = source[3u];
            r2_ = (_e924 * _e926);
            let _e928 = d2_;
            let _e930 = d2_;
            let _e931 = r2_;
            if ((_e928 <= 0.00000000000000000001f) || (_e930 >= _e931)) {
                continue;
            }
            let _e934 = delta_1;
            let _e935 = d2_;
            toward = (_e934 * inverseSqrt(_e935));
            let _e938 = n_16;
            let _e939 = toward;
            let _e942 = translucent;
            if ((dot(_e938, _e939) <= 0f) && !(_e942)) {
                continue;
            }
            let _e945 = d2_;
            let _e946 = r2_;
            ratio = (_e945 / _e946);
            let _e948 = ratio;
            let _e949 = ratio;
            cutoff = max(0f, (1f - (_e948 * _e949)));
            let _e953 = cutoff;
            let _e954 = cutoff;
            let _e956 = d2_;
            attenuation = ((_e953 * _e954) / max(_e956, 0.0001f));
            let _e960 = intensity_1[3u];
            spot_1 = (_e960 > 0.5f);
            let _e962 = offset_13;
            param_195 = (_e962 + 2i);
            let _e964 = lightTexel_u0028_i1_u003b((&param_195));
            cone = _e964;
            let _e965 = offset_13;
            param_196 = (_e965 + 3i);
            let _e967 = lightTexel_u0028_i1_u003b((&param_196));
            settings_1 = _e967;
            let _e968 = spot_1;
            if _e968 {
                let _e969 = cone;
                let _e971 = toward;
                angle = dot(_e969.xyz, -(_e971));
                let _e974 = angle;
                let _e976 = cone[3u];
                if (_e974 <= _e976) {
                    continue;
                }
                let _e979 = settings_1[0u];
                let _e981 = cone[3u];
                if (_e979 > _e981) {
                    let _e984 = cone[3u];
                    let _e986 = settings_1[0u];
                    let _e987 = angle;
                    let _e989 = attenuation;
                    attenuation = (_e989 * smoothstep(_e984, _e986, _e987));
                }
            }
            let _e992 = settings_1[1u];
            if (_e992 > 0.5f) {
                let _e994 = d2_;
                let _e997 = settings_1[1u];
                param_197 = _e997;
                let _e998 = spot_1;
                param_198 = _e998;
                let _e999 = source;
                param_199 = _e999.xyz;
                let _e1001 = toward;
                param_200 = _e1001;
                param_201 = sqrt(_e994);
                let _e1003 = cone[3u];
                param_202 = _e1003;
                let _e1004 = localVisibility_u0028_f1_u003b_b1_u003b_vf3_u003b_vf3_u003b_f1_u003b_f1_u003b((&param_197), (&param_198), (&param_199), (&param_200), (&param_201), (&param_202));
                let _e1005 = attenuation;
                attenuation = (_e1005 * _e1004);
            }
            let _e1007 = shadedBase;
            param_203 = _e1007;
            let _e1008 = metallic_4;
            param_204 = _e1008;
            let _e1009 = roughness_6;
            param_205 = _e1009;
            let _e1011 = settings_1[3u];
            param_206 = _e1011;
            let _e1012 = n_16;
            param_207 = _e1012;
            let _e1013 = v_9;
            param_208 = _e1013;
            let _e1014 = toward;
            param_209 = _e1014;
            let _e1015 = directBrdf_u0028_vf3_u003b_f1_u003b_f1_u003b_f1_u003b_vf3_u003b_vf3_u003b_vf3_u003b((&param_203), (&param_204), (&param_205), (&param_206), (&param_207), (&param_208), (&param_209));
            reflected = _e1015;
            let _e1016 = translucent;
            if _e1016 {
                let _e1017 = farBase;
                let _e1018 = n_16;
                let _e1019 = toward;
                let _e1025 = reflected;
                reflected = (_e1025 + (_e1017 * (0.96f * max(-(dot(_e1018, _e1019)), 0f))));
            }
            let _e1027 = reflected;
            let _e1028 = intensity_1;
            let _e1031 = attenuation;
            let _e1034 = direct_1;
            direct_1 = (_e1034 + ((_e1027 * _e1028.xyz) * (_e1031 / 3.1415927f)));
            continue;
        } else {
            break;
        }
        continuing {
            let _e1036 = k_3;
            k_3 = (_e1036 + 1i);
        }
    }
    let _e1038 = shadedBase;
    param_210 = _e1038;
    let _e1039 = metallic_4;
    param_211 = _e1039;
    let _e1040 = roughness_6;
    param_212 = _e1040;
    let _e1041 = ao_3;
    param_213 = _e1041;
    let _e1042 = n_16;
    param_214 = _e1042;
    let _e1043 = v_9;
    param_215 = _e1043;
    let _e1044 = indirectLight_u0028_vf3_u003b_f1_u003b_f1_u003b_f1_u003b_vf3_u003b_vf3_u003b_vf3_u003b((&param_210), (&param_211), (&param_212), (&param_213), (&param_214), (&param_215), (&param_216));
    let _e1045 = param_216;
    reflection_2 = _e1045;
    ambient_1 = _e1044;
    let _e1046 = translucent;
    if _e1046 {
        let _e1047 = n_16;
        let _e1049 = farBase;
        param_217 = _e1049;
        param_218 = 0f;
        param_219 = 1f;
        let _e1050 = ao_3;
        param_220 = _e1050;
        param_221 = -(_e1047);
        let _e1051 = v_9;
        param_222 = _e1051;
        let _e1052 = indirectLight_u0028_vf3_u003b_f1_u003b_f1_u003b_f1_u003b_vf3_u003b_vf3_u003b_vf3_u003b((&param_217), (&param_218), (&param_219), (&param_220), (&param_221), (&param_222), (&param_223));
        let _e1053 = param_223;
        mirrored = _e1053;
        behind_1 = _e1052;
        let _e1054 = behind_1;
        let _e1055 = mirrored;
        let _e1057 = ambient_1;
        ambient_1 = (_e1057 + (_e1054 - _e1055));
    }
    let _e1059 = shadedBase;
    param_224 = _e1059;
    let _e1060 = metallic_4;
    param_225 = _e1060;
    let _e1061 = ao_3;
    param_226 = _e1061;
    let _e1062 = n_16;
    param_227 = _e1062;
    let _e1063 = lightningLight_u0028_vf3_u003b_f1_u003b_f1_u003b_vf3_u003b((&param_224), (&param_225), (&param_226), (&param_227));
    flash_1 = _e1063;
    let _e1064 = debugView_u0028_();
    view_1 = _e1064;
    let _e1065 = view_1;
    if (_e1065 != 0i) {
        let _e1067 = direct_1;
        let _e1068 = flash_1;
        let _e1072 = unnamed_1.sun[3u];
        let _e1074 = ambient_1;
        let _e1075 = reflection_2;
        let _e1079 = unnamed_1.sun[3u];
        let _e1081 = reflection_2;
        let _e1084 = unnamed_1.sun[3u];
        let _e1086 = view_1;
        param_228 = _e1086;
        let _e1087 = base_5;
        param_229 = _e1087.xyz;
        let _e1089 = n_16;
        param_230 = _e1089;
        let _e1090 = roughness_6;
        param_231 = _e1090;
        param_232 = ((_e1067 + _e1068) * _e1072);
        param_233 = ((_e1074 - _e1075) * _e1079);
        param_234 = (_e1081 * _e1084);
        let _e1091 = shadow_1;
        param_235 = _e1091;
        let _e1092 = debugPixel_u0028_i1_u003b_vf3_u003b_vf3_u003b_f1_u003b_vf3_u003b_vf3_u003b_vf3_u003b_f1_u003b((&param_228), (&param_229), (&param_230), (&param_231), (&param_232), (&param_233), (&param_234), (&param_235));
        return _e1092;
    }
    let _e1093 = flash_1;
    let _e1094 = ambient_1;
    ambient_1 = (_e1094 + _e1093);
    let _e1096 = direct_1;
    let _e1097 = ambient_1;
    let _e1099 = emission;
    param_236 = ((_e1096 + _e1097) + _e1099);
    let _e1101 = applyHaze_u0028_vf3_u003b((&param_236));
    let _e1104 = unnamed_1.sun[3u];
    radiance = (_e1101 * _e1104);
    let _e1107 = surfaceMode[1u];
    if (_e1107 > 0.5f) {
        let _e1109 = radiance;
        let _e1112 = clamp(_e1109, vec3(0f), vec3(65504f));
        let _e1114 = base_5[3u];
        return vec4<f32>(_e1112.x, _e1112.y, _e1112.z, _e1114);
    }
    let _e1119 = radiance;
    param_237 = _e1119;
    let _e1120 = linearToSrgb_u0028_vf3_u003b((&param_237));
    let _e1122 = base_5[3u];
    return vec4<f32>(_e1120.x, _e1120.y, _e1120.z, _e1122);
}

fn main_1() {
    var kind: f32;
    var path_1: vec3<f32>;
    var dist_1: f32;
    var ray_1: vec3<f32>;
    var light_6: f32;
    var ndc_8: vec2<f32>;
    var view_2: i32;
    var local_25: vec4<f32>;
    var param_238: vec3<f32>;
    var param_239: f32;
    var param_240: vec3<f32>;
    var param_241: vec2<f32>;
    var local_26: vec4<f32>;
    var param_242: i32;
    var param_243: vec3<f32>;
    var param_244: vec3<f32>;
    var param_245: f32;
    var param_246: vec3<f32>;
    var param_247: vec3<f32>;
    var param_248: vec3<f32>;
    var param_249: f32;
    var base_6: vec4<f32>;
    var n_17: vec3<f32>;
    var h_4: vec3<f32>;
    var rgb: vec3<f32>;
    var shadow_2: f32;
    var param_250: vec3<f32>;
    var param_251: vec3<f32>;
    var param_252: vec3<f32>;
    var param_253: vec2<f32>;
    var param_254: f32;
    var daylight: f32;
    var skyTerm: vec3<f32>;
    var param_255: vec3<f32>;
    var param_256: vec3<f32>;
    var param_257: vec3<f32>;
    var param_258: i32;
    var param_259: vec3<f32>;
    var param_260: vec3<f32>;
    var param_261: f32;
    var param_262: vec3<f32>;
    var param_263: vec3<f32>;
    var param_264: vec3<f32>;
    var param_265: f32;
    var time_3: f32;
    var plane_13: vec2<f32>;
    var detail: f32;
    var param_266: vec2<f32>;
    var mottling: f32;
    var param_267: vec2<f32>;
    var local_27: f32;
    var flashDist: f32;
    var heat: f32;
    var p_15: vec2<f32>;
    var wave_1: f32;
    var param_268: vec2<f32>;
    var swell: f32;
    var wn: vec3<f32>;
    var r_4: vec3<f32>;
    var fresnel: f32;
    var glint: f32;
    var c_10: vec3<f32>;
    var param_269: vec2<f32>;
    var ambient_2: vec3<f32>;
    var direct_2: vec3<f32>;
    var wet_1: f32;
    var param_270: vec2<f32>;
    var sheen: f32;
    var air_1: f32;
    var airColor_1: vec3<f32>;
    var param_271: f32;
    var param_272: f32;
    var param_273: vec3<f32>;
    var param_274: vec2<f32>;
    var phi_7097_: bool;

    snowCover = 0f;
    let _e459 = gl_FragCoord_1;
    let _e462 = unnamed_1.pixelToNdc;
    let _e466 = unnamed_1.pixelToNdc;
    let _e468 = ((_e459.xy * _e462.xy) + _e466.zw);
    let _e471 = unnamed_1.drawTransmission[3u];
    screenPosition = vec4<f32>(_e468.x, _e468.y, 1f, _e471);
    let _e476 = unnamed_1.drawMaterial;
    surfaceMode = _e476;
    let _e478 = unnamed_1.drawFactors;
    metalRoughOcclusion = _e478;
    let _e480 = unnamed_1.drawRegion;
    mapRegion = _e480;
    let _e482 = surfaceMode[0u];
    kind = _e482;
    let _e483 = kind;
    if (_e483 == 8f) {
        let _e485 = physicalColor_u0028_();
        pixel = _e485;
        let _e486 = debugView_u0028_();
        if (_e486 == 0i) {
            let _e488 = softEdge_u0028_();
            let _e490 = pixel[3u];
            pixel[3u] = (_e490 * _e488);
        }
        return;
    }
    let _e493 = world_1;
    let _e495 = unnamed_1.camera;
    path_1 = (_e493 - _e495.xyz);
    let _e498 = path_1;
    dist_1 = max(0.001f, length(_e498));
    let _e501 = path_1;
    let _e502 = dist_1;
    ray_1 = (_e501 / vec3(_e502));
    let _e505 = ray_1;
    let _e507 = unnamed_1.sun;
    light_6 = max(0f, dot(_e505, _e507.xyz));
    let _e511 = screenPosition;
    let _e514 = screenPosition[2u];
    ndc_8 = (_e511.xy / vec2(_e514));
    let _e517 = debugView_u0028_();
    view_2 = _e517;
    let _e518 = kind;
    if (_e518 == 7f) {
        let _e520 = view_2;
        if (_e520 == 0i) {
            let _e522 = ray_1;
            param_238 = _e522;
            let _e523 = light_6;
            param_239 = _e523;
            let _e524 = sky_u0028_vf3_u003b_f1_u003b((&param_238), (&param_239));
            param_240 = _e524;
            let _e525 = ndc_8;
            param_241 = _e525;
            let _e526 = grade_u0028_vf3_u003b_vf2_u003b((&param_240), (&param_241));
            local_25 = vec4<f32>(_e526.x, _e526.y, _e526.z, 1f);
        } else {
            let _e531 = view_2;
            let _e533 = view_2;
            if ((_e531 == 5i) || (_e533 > 9i)) {
                let _e536 = view_2;
                param_242 = _e536;
                param_243 = vec3<f32>(0f, 0f, 0f);
                param_244 = vec3<f32>(0f, 0f, 0f);
                param_245 = 1f;
                param_246 = vec3<f32>(0f, 0f, 0f);
                param_247 = vec3<f32>(0f, 0f, 0f);
                param_248 = vec3<f32>(0f, 0f, 0f);
                param_249 = 1f;
                let _e537 = debugPixel_u0028_i1_u003b_vf3_u003b_vf3_u003b_f1_u003b_vf3_u003b_vf3_u003b_vf3_u003b_f1_u003b((&param_242), (&param_243), (&param_244), (&param_245), (&param_246), (&param_247), (&param_248), (&param_249));
                local_26 = _e537;
            } else {
                local_26 = vec4<f32>(0f, 0f, 0f, 1f);
            }
            let _e538 = local_26;
            local_25 = _e538;
        }
        let _e539 = local_25;
        pixel = _e539;
        return;
    }
    let _e540 = albedo_1;
    let _e541 = coord_1;
    let _e542 = textureSample(atlasTexture, atlasSampler, _e541);
    base_6 = (_e540 * _e542);
    let _e544 = surfaceNormal_1;
    n_17 = normalize(_e544);
    let _e547 = unnamed_1.sun;
    let _e549 = ray_1;
    h_4 = normalize((_e547.xyz - _e549));
    let _e552 = base_6;
    rgb = _e552.xyz;
    let _e554 = world_1;
    let _e555 = dpdx(_e554);
    let _e556 = world_1;
    let _e557 = dpdy(_e556);
    let _e559 = gl_FragCoord_1[2u];
    let _e560 = dpdx(_e559);
    let _e562 = gl_FragCoord_1[2u];
    let _e563 = dpdy(_e562);
    let _e565 = n_17;
    param_250 = _e565;
    param_251 = _e555;
    param_252 = _e557;
    param_253 = vec2<f32>(_e560, _e563);
    param_254 = 0f;
    let _e566 = sunVisibility_u0028_vf3_u003b_vf3_u003b_vf3_u003b_vf2_u003b_f1_u003b((&param_250), (&param_251), (&param_252), (&param_253), (&param_254));
    shadow_2 = _e566;
    let _e567 = n_17;
    let _e569 = unnamed_1.sun;
    daylight = max(0f, dot(_e567, _e569.xyz));
    let _e573 = view_2;
    if (_e573 != 0i) {
        let _e576 = n_17[1u];
        skyTerm = mix(vec3<f32>(0.35f, 0.3f, 0.34f), vec3<f32>(0.67f, 0.774f, 0.924f), vec3((0.5f + (0.5f * _e576))));
        let _e581 = rgb;
        param_255 = _e581;
        let _e582 = srgbToLinear_u0028_vf3_u003b((&param_255));
        let _e583 = rgb;
        let _e585 = daylight;
        let _e587 = shadow_2;
        param_256 = clamp((((_e583 * vec3<f32>(1.04f, 0.66f, 0.314f)) * _e585) * _e587), vec3(0f), vec3(1f));
        let _e592 = srgbToLinear_u0028_vf3_u003b((&param_256));
        let _e593 = rgb;
        let _e594 = skyTerm;
        param_257 = clamp((_e593 * _e594), vec3(0f), vec3(1f));
        let _e599 = srgbToLinear_u0028_vf3_u003b((&param_257));
        let _e600 = view_2;
        param_258 = _e600;
        param_259 = _e582;
        let _e601 = n_17;
        param_260 = _e601;
        param_261 = 1f;
        param_262 = _e592;
        param_263 = _e599;
        param_264 = vec3<f32>(0f, 0f, 0f);
        let _e602 = shadow_2;
        param_265 = _e602;
        let _e603 = debugPixel_u0028_i1_u003b_vf3_u003b_vf3_u003b_f1_u003b_vf3_u003b_vf3_u003b_vf3_u003b_f1_u003b((&param_258), (&param_259), (&param_260), (&param_261), (&param_262), (&param_263), (&param_264), (&param_265));
        pixel = _e603;
        return;
    }
    let _e606 = unnamed_1.camera[3u];
    time_3 = _e606;
    let _e607 = world_1;
    let _e610 = world_1[1u];
    plane_13 = (_e607.xz + (vec2<f32>(0.371f, 1.033f) * _e610));
    let _e613 = plane_13;
    param_266 = floor((_e613 * 24f));
    let _e616 = hash21_u0028_vf2_u003b((&param_266));
    detail = (_e616 - 0.5f);
    let _e618 = plane_13;
    param_267 = (_e618 * 2.4f);
    let _e620 = noise2_u0028_vf2_u003b((&param_267));
    mottling = (_e620 - 0.5f);
    let _e622 = detail;
    let _e625 = mottling;
    local_27 = ((1f + (0.094f * _e622)) + (0.115f * _e625));
    let _e628 = world_1;
    let _e630 = unnamed_1.drawFlash;
    flashDist = length((_e628 - _e630.xyz));
    let _e636 = unnamed_1.drawFlash[3u];
    let _e637 = flashDist;
    let _e638 = flashDist;
    heat = (_e636 / (1f + ((_e637 * _e638) * 0.11f)));
    let _e643 = kind;
    if (_e643 == 2f) {
        let _e645 = world_1;
        p_15 = _e645.xz;
        let _e647 = p_15;
        let _e649 = time_3;
        let _e651 = time_3;
        param_268 = ((_e647 * vec2<f32>(1.9f, 9f)) + vec2<f32>((_e649 * 0.55f), (_e651 * 0.87f)));
        let _e655 = noise2_u0028_vf2_u003b((&param_268));
        wave_1 = _e655;
        let _e657 = p_15[1u];
        let _e660 = p_15[0u];
        let _e663 = time_3;
        swell = sin((((_e657 * 5f) + (_e660 * 2.1f)) + (_e663 * 2.4f)));
        let _e667 = swell;
        let _e669 = wave_1;
        let _e673 = wave_1;
        let _e676 = swell;
        wn = normalize(vec3<f32>(((0.07f * _e667) + (0.14f * (_e669 - 0.5f))), 1f, ((0.21f * (_e673 - 0.5f)) + (0.038f * _e676))));
        let _e681 = ray_1;
        let _e682 = wn;
        r_4 = reflect(_e681, _e682);
        let _e684 = wn;
        let _e685 = ray_1;
        fresnel = (0.14f + (0.78f * pow((1f - clamp(dot(_e684, -(_e685)), 0f, 1f)), 3f)));
        let _e693 = r_4;
        let _e695 = unnamed_1.sun;
        glint = pow(max(dot(_e693, _e695.xyz), 0f), 138f);
        let _e700 = rgb;
        let _e701 = wave_1;
        let _e706 = unnamed_1.fog;
        let _e709 = r_4[1u];
        let _e714 = fresnel;
        c_10 = mix((_e700 * (0.63f + (_e701 * 0.17f))), mix(_e706.xyz, vec3<f32>(0.25f, 0.49f, 0.61f), vec3(clamp((_e709 * 1.9f), 0f, 1f))), vec3(_e714));
        let _e717 = c_10;
        let _e718 = shadow_2;
        let _e722 = glint;
        let _e724 = light_6;
        let _e729 = shadow_2;
        c_10 = ((_e717 * (0.55f + (0.45f * _e718))) + ((vec3<f32>(1f, 0.725f, 0.386f) * ((_e722 * 2.1f) + (0.22f * pow(_e724, 9f)))) * _e729));
    } else {
        let _e732 = kind;
        if (_e732 == 3f) {
            let _e734 = rgb;
            c_10 = ((_e734 * 1.63f) + vec3<f32>(0.07f, 0.044f, 0.008f));
        } else {
            let _e737 = kind;
            if (_e737 == 5f) {
                let _e739 = rgb;
                let _e740 = shadow_2;
                let _e744 = heat;
                c_10 = ((_e739 * (0.76f + (0.24f * _e740))) + ((vec3<f32>(1f, 0.725f, 0.386f) * _e744) * 0.93f));
            } else {
                let _e748 = kind;
                if (_e748 == 6f) {
                    let _e750 = plane_13;
                    param_269 = (_e750 * vec2<f32>(3f, 29f));
                    let _e752 = noise2_u0028_vf2_u003b((&param_269));
                    let _e755 = local_27;
                    local_27 = (_e755 + (0.13f * (_e752 - 0.5f)));
                }
                let _e758 = n_17[1u];
                ambient_2 = mix(vec3<f32>(0.35f, 0.3f, 0.34f), vec3<f32>(0.67f, 0.774f, 0.924f), vec3((0.5f + (0.5f * _e758))));
                let _e764 = world_1[1u];
                let _e768 = ambient_2;
                ambient_2 = (_e768 * (0.84f + (0.16f * smoothstep(0f, 1.3f, _e764))));
                let _e770 = daylight;
                direct_2 = (vec3<f32>(1.04f, 0.66f, 0.314f) * _e770);
                let _e772 = kind;
                if (_e772 == 1f) {
                    let _e774 = light_6;
                    let _e777 = direct_2;
                    direct_2 = (_e777 + (vec3<f32>(0.35f, 0.25375f, 0.1351f) * pow(_e774, 3.5f)));
                    let _e779 = ambient_2;
                    ambient_2 = (_e779 * vec3<f32>(0.94f, 1.04f, 0.9f));
                }
                let _e781 = ray_1;
                let _e783 = n_17;
                let _e787 = dist_1;
                let _e791 = ambient_2;
                ambient_2 = (_e791 + ((vec3<f32>(0.122f, 0.114f, 0.106f) * max(dot(-(_e781), _e783), 0f)) * (1f - smoothstep(1f, 8f, _e787))));
                let _e793 = rgb;
                let _e794 = ambient_2;
                let _e795 = shadow_2;
                let _e796 = direct_2;
                let _e800 = local_27;
                c_10 = ((_e793 * (_e794 + (_e796 * _e795))) * _e800);
                let _e802 = kind;
                let _e803 = (_e802 == 4f);
                phi_7097_ = _e803;
                if _e803 {
                    let _e805 = n_17[1u];
                    phi_7097_ = (_e805 > 0.8f);
                }
                let _e808 = phi_7097_;
                if _e808 {
                    let _e809 = world_1;
                    param_270 = (_e809.xz * 0.54f);
                    let _e812 = noise2_u0028_vf2_u003b((&param_270));
                    let _e813 = mottling;
                    wet_1 = smoothstep(0.31f, 0.64f, (_e812 + (_e813 * 0.16f)));
                    let _e817 = n_17;
                    let _e818 = ray_1;
                    sheen = pow((1f - min(1f, abs(dot(_e817, _e818)))), 3f);
                    let _e824 = wet_1;
                    let _e827 = c_10;
                    c_10 = (_e827 * (1f - (0.23f * _e824)));
                    let _e829 = wet_1;
                    let _e831 = sheen;
                    let _e833 = detail;
                    let _e837 = c_10;
                    c_10 = (_e837 + (((vec3<f32>(0.23f, 0.273f, 0.292f) * _e829) * _e831) * (0.75f + (_e833 * 0.32f))));
                    let _e839 = shadow_2;
                    let _e841 = n_17;
                    let _e842 = h_4;
                    let _e844 = mottling;
                    let _e850 = wet_1;
                    let _e854 = c_10;
                    c_10 = (_e854 + (((vec3<f32>(1f, 0.725f, 0.386f) * _e839) * pow(max((dot(_e841, _e842) + (0.022f * _e844)), 0f), 74f)) * (0.1f + (0.64f * _e850))));
                }
                let _e856 = heat;
                let _e857 = rgb;
                let _e861 = c_10;
                c_10 = (_e861 + (((_e857 + vec3<f32>(0.22f, 0.22f, 0.22f)) * _e856) * vec3<f32>(1.45f, 0.57f, 0.12f)));
                let _e863 = shadow_2;
                let _e865 = ray_1;
                let _e866 = n_17;
                let _e873 = light_6;
                let _e875 = c_10;
                c_10 = (_e875 + (((vec3<f32>(0.26f, 0.146f, 0.07f) * _e863) * pow(max((1f - abs(dot(_e865, _e866))), 0f), 3f)) * _e873));
            }
        }
    }
    let _e879 = unnamed_1.fog[3u];
    let _e881 = dist_1;
    let _e886 = world_1[1u];
    air_1 = (1f - exp(((-(_e879) * max(0f, (_e881 - 3f))) * (0.86f + (0.14f * clamp((1f - (_e886 * 0.05f)), 0f, 1f))))));
    let _e895 = light_6;
    param_271 = _e895;
    let _e896 = hazeColor_u0028_f1_u003b((&param_271));
    airColor_1 = _e896;
    let _e897 = c_10;
    let _e898 = airColor_1;
    let _e899 = air_1;
    c_10 = mix(_e897, _e898, vec3(_e899));
    let _e902 = light_6;
    param_272 = _e902;
    let _e903 = hazeGlow_u0028_f1_u003b((&param_272));
    let _e904 = air_1;
    let _e907 = c_10;
    c_10 = (_e907 + (_e903 * (_e904 + 0.055f)));
    let _e909 = c_10;
    param_273 = _e909;
    let _e910 = ndc_8;
    param_274 = _e910;
    let _e911 = grade_u0028_vf3_u003b_vf2_u003b((&param_273), (&param_274));
    let _e913 = base_6[3u];
    let _e914 = softEdge_u0028_();
    pixel = vec4<f32>(_e911.x, _e911.y, _e911.z, (_e913 * _e914));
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
