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
    drawScatter: vec4<f32>,
    drawFiber: vec4<f32>,
    drawLayers: vec4<f32>,
}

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
    smokeMap: array<vec4<f32>, 4>,
}

@id(11) override NO_SCATTER: bool = false;
@id(12) override NO_FIBER: bool = false;
@id(1) override NO_CONTACT_SHADOWS: bool = false;
@id(2) override NO_CLOUD_SHADOWS: bool = false;
@id(0) override NO_CASCADES: bool = false;
@id(3) override NO_WEATHER: bool = false;
@id(9) override NO_DEBUG_VIEWS: bool = false;
@id(10) override NO_BAKED_LIGHT: bool = false;
@id(5) override NO_SCREEN_REFLECTIONS: bool = false;
@id(6) override NO_SCREEN_OCCLUSION: bool = false;
@id(7) override NO_PROBES: bool = false;
@id(4) override NO_LOCAL_LIGHTS: bool = false;
@id(8) override NO_TRANSMISSION: bool = false;

var<private> lightDepth: f32;
var<private> shadowOffset: vec3<f32>;
var<private> smokeBall: vec4<f32>;
var<private> snowCover: f32;
@group(2) @binding(2)
var shadowMapTexture: texture_2d<f32>;
@group(2) @binding(3)
var shadowMapSampler: sampler;
@group(1) @binding(0)
var<uniform> unnamed: MantisDraw;
@group(3) @binding(0)
var<uniform> unnamed_1: LocalLighting;
@group(2) @binding(10)
var sceneDepthTexture: texture_2d<f32>;
@group(2) @binding(11)
var sceneDepthSampler: sampler;
var<private> gl_FragCoord_1: vec4<f32>;
var<private> screenPosition: vec4<f32>;
var<private> world_1: vec3<f32>;
@group(2) @binding(8)
var localLightDataTexture: texture_2d<f32>;
@group(2) @binding(9)
var localLightDataSampler: sampler;
var<private> surfaceNormal_1: vec3<f32>;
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
    let _e422 = unnamed_1.hazeColors[1i];
    let _e424 = (*light);
    let _e427 = (*light);
    return (_e422.xyz * ((0.42f * pow(_e424, 38f)) + (0.29f * pow(_e427, 7f))));
}

fn hazeColor_u0028_f1_u003b(light_1: ptr<function, f32>) -> vec3<f32> {
    var away: f32;
    var local: f32;

    let _e423 = unnamed.sun;
    let _e426 = unnamed.sun;
    if (dot(_e423.xyz, _e426.xyz) > 0.00000000000000000001f) {
        let _e430 = (*light_1);
        local = (0.74f * (1f - pow(_e430, 4f)));
    } else {
        local = 0f;
    }
    let _e434 = local;
    away = _e434;
    let _e436 = unnamed.fog;
    let _e440 = unnamed_1.hazeColors[0i];
    let _e442 = away;
    return mix(_e436.xyz, _e440.xyz, vec3(_e442));
}

fn hash21_u0028_vf2_u003b(p: ptr<function, vec2<f32>>) -> f32 {
    var a: vec3<f32>;

    let _e421 = (*p);
    a = fract((_e421.xyx * vec3<f32>(0.1031f, 0.103f, 0.0973f)));
    let _e425 = a;
    let _e426 = a;
    let _e431 = a;
    a = (_e431 + vec3(dot(_e425, (_e426.yzx + vec3(33.33f)))));
    let _e435 = a[0u];
    let _e437 = a[1u];
    let _e440 = a[2u];
    return fract(((_e435 + _e437) * _e440));
}

fn noise2_u0028_vf2_u003b(p_1: ptr<function, vec2<f32>>) -> f32 {
    var q: vec2<f32>;
    var f: vec2<f32>;
    var param: vec2<f32>;
    var param_1: vec2<f32>;
    var param_2: vec2<f32>;
    var param_3: vec2<f32>;

    let _e426 = (*p_1);
    q = floor(_e426);
    let _e428 = (*p_1);
    f = fract(_e428);
    let _e430 = f;
    let _e431 = f;
    let _e433 = f;
    f = ((_e430 * _e431) * (vec2(3f) - (_e433 * 2f)));
    let _e438 = q;
    param = _e438;
    let _e439 = hash21_u0028_vf2_u003b((&param));
    let _e440 = q;
    param_1 = (_e440 + vec2<f32>(1f, 0f));
    let _e442 = hash21_u0028_vf2_u003b((&param_1));
    let _e444 = f[0u];
    let _e446 = q;
    param_2 = (_e446 + vec2<f32>(0f, 1f));
    let _e448 = hash21_u0028_vf2_u003b((&param_2));
    let _e449 = q;
    param_3 = (_e449 + vec2<f32>(1f, 1f));
    let _e451 = hash21_u0028_vf2_u003b((&param_3));
    let _e453 = f[0u];
    let _e456 = f[1u];
    return mix(mix(_e439, _e442, _e444), mix(_e448, _e451, _e453), _e456);
}

fn srgbToLinear_u0028_vf3_u003b(c: ptr<function, vec3<f32>>) -> vec3<f32> {
    let _e420 = (*c);
    let _e426 = (*c);
    let _e429 = (*c);
    return select(pow(((_e420 + vec3(0.055f)) / vec3(1.055f)), vec3<f32>(2.4f, 2.4f, 2.4f)), (_e426 / vec3(12.92f)), (_e429 <= vec3<f32>(0.04045f, 0.04045f, 0.04045f)));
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
    var phi_1707_: bool;
    var phi_1753_: bool;
    var phi_1885_: bool;
    var phi_1892_: bool;

    let _e452 = unnamed_1.cascadeSettings[2u];
    reach = _e452;
    let _e453 = reach;
    let _e455 = (NO_CONTACT_SHADOWS || (_e453 <= 0f));
    phi_1707_ = _e455;
    if !(_e455) {
        let _e457 = (*n);
        let _e458 = (*l);
        phi_1707_ = (dot(_e457, _e458) <= 0f);
    }
    let _e462 = phi_1707_;
    if _e462 {
        return 1f;
    }
    let _e463 = textureDimensions(sceneDepthTexture, 0i);
    size = vec2<f32>(vec2<i32>(_e463));
    let _e467 = unnamed_1.cameraViewProjection;
    let _e468 = (*p_2);
    origin = (_e467 * vec4<f32>(_e468.x, _e468.y, _e468.z, 1f));
    let _e475 = unnamed_1.cameraViewProjection;
    let _e476 = (*l);
    let _e477 = reach;
    let _e478 = (_e476 * _e477);
    delta = (_e475 * vec4<f32>(_e478.x, _e478.y, _e478.z, 0f));
    let _e484 = origin;
    let _e485 = delta;
    end = (_e484 + _e485);
    let _e488 = origin[3u];
    let _e489 = (_e488 <= 0f);
    phi_1753_ = _e489;
    if !(_e489) {
        let _e492 = end[3u];
        phi_1753_ = (_e492 <= 0f);
    }
    let _e495 = phi_1753_;
    if _e495 {
        return 1f;
    }
    let _e496 = origin;
    let _e499 = origin[3u];
    screen = (_e496.xy / vec2(_e499));
    let _e502 = end;
    let _e505 = end[3u];
    let _e508 = screen;
    let _e510 = size;
    pixels = length((((_e502.xy / vec2(_e505)) - _e508) * (_e510 * 0.5f)));
    let _e514 = pixels;
    if (_e514 <= 1f) {
        return 1f;
    }
    let _e516 = pixels;
    weight = smoothstep(1f, 4f, _e516);
    let _e518 = (*dpdx_);
    let _e519 = (*dpdy_);
    plane = cross(_e518, _e519);
    let _e521 = plane;
    let _e522 = plane;
    area = dot(_e521, _e522);
    let _e524 = area;
    if (_e524 > 0.00000000000000000001f) {
        let _e526 = plane;
        let _e527 = area;
        local_1 = (_e526 * inverseSqrt(_e527));
    } else {
        let _e530 = (*n);
        local_1 = _e530;
    }
    let _e531 = local_1;
    plane = _e531;
    let _e532 = plane;
    let _e533 = (*l);
    if (dot(_e532, _e533) < 0f) {
        let _e536 = plane;
        plane = -(_e536);
    }
    let _e538 = reach;
    let _e540 = (*dpdx_);
    let _e542 = (*dpdy_);
    clearance = max((0.01f * _e538), (0.1f * min(length(_e540), length(_e542))));
    let _e547 = origin;
    let _e549 = unnamed_1.cameraViewProjection;
    let _e550 = plane;
    let _e551 = reach;
    let _e553 = (_e550 * (0.02f * _e551));
    start = (_e547 + (_e549 * vec4<f32>(_e553.x, _e553.y, _e553.z, 0f)));
    k = 1i;
    loop {
        let _e560 = k;
        if (_e560 <= 8i) {
            let _e562 = k;
            t = (f32(_e562) / 8f);
            let _e565 = start;
            let _e566 = delta;
            let _e567 = t;
            clip = (_e565 + (_e566 * _e567));
            let _e571 = clip[3u];
            if (_e571 <= 0f) {
                break;
            }
            let _e573 = clip;
            let _e576 = clip[3u];
            ndc = (_e573.xyz / vec3(_e576));
            let _e579 = ndc;
            let _e583 = any((abs(_e579.xy) > vec2<f32>(1f, 1f)));
            phi_1885_ = _e583;
            if !(_e583) {
                let _e586 = ndc[2u];
                phi_1885_ = (_e586 < 0f);
            }
            let _e589 = phi_1885_;
            phi_1892_ = _e589;
            if !(_e589) {
                let _e592 = ndc[2u];
                phi_1892_ = (_e592 > 1f);
            }
            let _e595 = phi_1892_;
            if _e595 {
                break;
            }
            let _e596 = ndc;
            let _e601 = size;
            let _e603 = size;
            let _e610 = size;
            uv = ((floor(clamp((((_e596.xy * 0.5f) + vec2(0.5f)) * _e601), vec2<f32>(0f, 0f), (_e603 - vec2(1f)))) + vec2(0.5f)) / _e610);
            let _e612 = uv;
            center = ((_e612 * 2f) - vec2(1f));
            let _e617 = uv[1u];
            uv[1u] = (1f - _e617);
            let _e620 = uv;
            let _e621 = textureSampleLevel(sceneDepthTexture, sceneDepthSampler, _e620, 0f);
            d = _e621.x;
            let _e623 = d;
            let _e625 = ndc[2u];
            if (_e623 >= _e625) {
                continue;
            }
            let _e627 = uv;
            let _e628 = size;
            let _e630 = gl_FragCoord_1;
            offset = ((_e627 * _e628) - _e630.xy);
            let _e634 = gl_FragCoord_1[2u];
            let _e635 = (*depthSlope);
            let _e636 = offset;
            expected = (_e634 + dot(_e635, _e636));
            let _e639 = d;
            let _e640 = expected;
            let _e644 = offset[0u];
            let _e648 = offset[1u];
            if (abs((_e639 - _e640)) <= (0.0000004f * ((1f + abs(_e644)) + abs(_e648)))) {
                continue;
            }
            let _e654 = unnamed_1.cameraInverse;
            let _e655 = center;
            let _e656 = d;
            hit = (_e654 * vec4<f32>(_e655.x, _e655.y, _e656, 1f));
            let _e662 = hit[3u];
            let _e663 = hit;
            let _e666 = (_e663.xyz / vec3(_e662));
            hit[0u] = _e666.x;
            hit[1u] = _e666.y;
            hit[2u] = _e666.z;
            let _e673 = hit;
            let _e675 = (*p_2);
            let _e677 = plane;
            let _e679 = clearance;
            if (dot((_e673.xyz - _e675), _e677) <= _e679) {
                continue;
            }
            let _e681 = (*p_2);
            let _e682 = plane;
            let _e684 = (*l);
            let _e685 = t;
            let _e688 = reach;
            q_1 = (_e681 + (((_e682 * 0.02f) + (_e684 * _e685)) * _e688));
            let _e692 = unnamed.camera;
            let _e694 = q_1;
            let _e697 = unnamed.camera;
            let _e699 = hit;
            gap = (distance(_e692.xyz, _e694) - distance(_e697.xyz, _e699.xyz));
            let _e703 = gap;
            let _e704 = reach;
            let _e707 = gap;
            let _e708 = reach;
            if ((_e703 > (0.01f * _e704)) && (_e707 < _e708)) {
                let _e711 = k;
                let _e715 = weight;
                return mix(1f, (f32((_e711 - 1i)) / 8f), _e715);
            }
            continue;
        } else {
            break;
        }
        continuing {
            let _e717 = k;
            k = (_e717 + 1i);
        }
    }
    return 1f;
}

fn pastOccluder_u0028_f1_u003b(gap_1: ptr<function, f32>) -> f32 {
    var local_2: f32;

    let _e421 = (*gap_1);
    if (_e421 <= 0f) {
        local_2 = 1f;
    } else {
        let _e423 = (*gap_1);
        let _e425 = lightDepth;
        local_2 = exp((-(_e423) / max(_e425, 0.000001f)));
    }
    let _e429 = local_2;
    return _e429;
}

fn entersSurface_u0028_() -> bool {
    if NO_SCATTER {
        if NO_FIBER {
            return false;
        }
    }
    let _e419 = lightDepth;
    return (_e419 > 0f);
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
    var local_3: vec2<f32>;
    var limit: f32;
    var z: f32;
    var lo: vec2<f32>;
    var hi: vec2<f32>;
    var v: f32;
    var lightEnters: bool;
    var offset_1: vec2<f32>;
    var q_2: vec2<f32>;
    var plane_1: f32;
    var d_1: f32;
    var local_4: f32;
    var param_4: f32;
    var offset_2: vec2<f32>;
    var q_3: vec2<f32>;
    var plane_2: f32;
    var d_2: f32;
    var local_5: f32;
    var param_5: f32;
    var offset_3: vec2<f32>;
    var q_4: vec2<f32>;
    var plane_3: f32;
    var d_3: f32;
    var local_6: f32;
    var param_6: f32;
    var offset_4: vec2<f32>;
    var q_5: vec2<f32>;
    var plane_4: f32;
    var d_4: f32;
    var local_7: f32;
    var param_7: f32;
    var offset_5: vec2<f32>;
    var q_6: vec2<f32>;
    var plane_5: f32;
    var d_5: f32;
    var local_8: f32;
    var param_8: f32;
    var offset_6: vec2<f32>;
    var q_7: vec2<f32>;
    var plane_6: f32;
    var d_6: f32;
    var local_9: f32;
    var param_9: f32;
    var offset_7: vec2<f32>;
    var q_8: vec2<f32>;
    var plane_7: f32;
    var d_7: f32;
    var local_10: f32;
    var param_10: f32;
    var offset_8: vec2<f32>;
    var q_9: vec2<f32>;
    var plane_8: f32;
    var d_8: f32;
    var local_11: f32;
    var param_11: f32;
    var offset_9: vec2<f32>;
    var q_10: vec2<f32>;
    var plane_9: f32;
    var d_9: f32;
    var local_12: f32;
    var param_12: f32;
    var offset_10: vec2<f32>;
    var q_11: vec2<f32>;
    var plane_10: f32;
    var d_10: f32;
    var local_13: f32;
    var param_13: f32;
    var offset_11: vec2<f32>;
    var q_12: vec2<f32>;
    var plane_11: f32;
    var d_11: f32;
    var local_14: f32;
    var param_14: f32;
    var offset_12: vec2<f32>;
    var q_13: vec2<f32>;
    var plane_12: f32;
    var d_12: f32;
    var local_15: f32;
    var param_15: f32;

    let _e516 = (*i);
    let _e519 = unnamed_1.cascadeTexels[_e516];
    texel = _e519;
    let _e522 = unnamed_1.cascadeView[3u];
    count = _e522;
    let _e523 = textureDimensions(shadowMapTexture, 0i);
    size_1 = f32(vec2<i32>(_e523).y);
    let _e529 = unnamed_1.cascadeSettings[1u];
    let _e530 = texel;
    let _e531 = size_1;
    let _e534 = size_1;
    radius = max((_e529 / (_e530 * _e531)), (1.5f / _e534));
    let _e537 = (*i);
    let _e540 = unnamed_1.cascadeMatrices[_e537];
    m = _e540;
    let _e541 = m;
    let _e542 = (*p_3);
    let _e543 = (*n_1);
    let _e544 = texel;
    let _e547 = (_e542 + (_e543 * (1.4f * _e544)));
    c_1 = (_e541 * vec4<f32>(_e547.x, _e547.y, _e547.z, 1f));
    let _e553 = m;
    let _e554 = (*dpdx_1);
    ex = (_e553 * vec4<f32>(_e554.x, _e554.y, _e554.z, 0f)).xyz;
    let _e561 = m;
    let _e562 = (*dpdy_1);
    ey = (_e561 * vec4<f32>(_e562.x, _e562.y, _e562.z, 0f)).xyz;
    let _e569 = ex;
    ux = (_e569.xy * 0.5f);
    let _e572 = ey;
    uy = (_e572.xy * 0.5f);
    let _e575 = c_1;
    uv_1 = ((_e575.xy * 0.5f) + vec2(0.5f));
    let _e581 = uv_1[1u];
    uv_1[1u] = (1f - _e581);
    let _e585 = ux[1u];
    ux[1u] = -(_e585);
    let _e589 = uy[1u];
    uy[1u] = -(_e589);
    let _e593 = ux[0u];
    let _e595 = uy[1u];
    let _e598 = ux[1u];
    let _e600 = uy[0u];
    det = ((_e593 * _e595) - (_e598 * _e600));
    let _e603 = det;
    if (abs(_e603) > 0.00000000000001f) {
        let _e607 = ex[2u];
        let _e609 = uy[1u];
        let _e612 = ey[2u];
        let _e614 = ux[1u];
        let _e618 = ey[2u];
        let _e620 = ux[0u];
        let _e623 = ex[2u];
        let _e625 = uy[0u];
        let _e629 = det;
        local_3 = (vec2<f32>(((_e607 * _e609) - (_e612 * _e614)), ((_e618 * _e620) - (_e623 * _e625))) / vec2(_e629));
    } else {
        local_3 = vec2<f32>(0f, 0f);
    }
    let _e632 = local_3;
    slope = _e632;
    let _e633 = radius;
    let _e635 = texel;
    let _e637 = size_1;
    let _e639 = (*i);
    let _e642 = unnamed_1.cascadeDepths[_e639];
    limit = ((((4f * _e633) * _e635) * _e637) / _e642);
    let _e645 = c_1[2u];
    let _e646 = texel;
    let _e648 = (*i);
    let _e651 = unnamed_1.cascadeDepths[_e648];
    let _e654 = slope;
    let _e656 = size_1;
    let _e658 = limit;
    z = ((_e645 - ((0.6f * _e646) / _e651)) - min((length(_e654) / _e656), _e658));
    let _e661 = size_1;
    lo = vec2((0.5f / _e661));
    let _e664 = lo;
    hi = (vec2<f32>(1f, 1f) - _e664);
    v = 0f;
    let _e666 = entersSurface_u0028_();
    lightEnters = _e666;
    let _e667 = radius;
    offset_1 = (vec2<f32>(-0.326f, -0.406f) * _e667);
    let _e669 = uv_1;
    let _e670 = offset_1;
    let _e672 = lo;
    let _e673 = hi;
    q_2 = clamp((_e669 + _e670), _e672, _e673);
    let _e675 = z;
    let _e676 = slope;
    let _e677 = offset_1;
    let _e679 = limit;
    let _e681 = limit;
    plane_1 = (_e675 + clamp(dot(_e676, _e677), -(_e679), _e681));
    let _e684 = (*i);
    let _e687 = q_2[0u];
    let _e689 = count;
    let _e692 = q_2[1u];
    let _e694 = textureSampleLevel(shadowMapTexture, shadowMapSampler, vec2<f32>(((f32(_e684) + _e687) / _e689), _e692), 0f);
    d_1 = _e694.x;
    let _e696 = lightEnters;
    if _e696 {
        let _e697 = plane_1;
        let _e698 = d_1;
        let _e700 = (*i);
        let _e703 = unnamed_1.cascadeDepths[_e700];
        param_4 = ((_e697 - _e698) * _e703);
        let _e705 = pastOccluder_u0028_f1_u003b((&param_4));
        local_4 = _e705;
    } else {
        let _e706 = plane_1;
        let _e707 = d_1;
        local_4 = step(_e706, _e707);
    }
    let _e709 = local_4;
    let _e710 = v;
    v = (_e710 + _e709);
    let _e712 = radius;
    offset_2 = (vec2<f32>(-0.84f, -0.074f) * _e712);
    let _e714 = uv_1;
    let _e715 = offset_2;
    let _e717 = lo;
    let _e718 = hi;
    q_3 = clamp((_e714 + _e715), _e717, _e718);
    let _e720 = z;
    let _e721 = slope;
    let _e722 = offset_2;
    let _e724 = limit;
    let _e726 = limit;
    plane_2 = (_e720 + clamp(dot(_e721, _e722), -(_e724), _e726));
    let _e729 = (*i);
    let _e732 = q_3[0u];
    let _e734 = count;
    let _e737 = q_3[1u];
    let _e739 = textureSampleLevel(shadowMapTexture, shadowMapSampler, vec2<f32>(((f32(_e729) + _e732) / _e734), _e737), 0f);
    d_2 = _e739.x;
    let _e741 = lightEnters;
    if _e741 {
        let _e742 = plane_2;
        let _e743 = d_2;
        let _e745 = (*i);
        let _e748 = unnamed_1.cascadeDepths[_e745];
        param_5 = ((_e742 - _e743) * _e748);
        let _e750 = pastOccluder_u0028_f1_u003b((&param_5));
        local_5 = _e750;
    } else {
        let _e751 = plane_2;
        let _e752 = d_2;
        local_5 = step(_e751, _e752);
    }
    let _e754 = local_5;
    let _e755 = v;
    v = (_e755 + _e754);
    let _e757 = radius;
    offset_3 = (vec2<f32>(-0.696f, 0.457f) * _e757);
    let _e759 = uv_1;
    let _e760 = offset_3;
    let _e762 = lo;
    let _e763 = hi;
    q_4 = clamp((_e759 + _e760), _e762, _e763);
    let _e765 = z;
    let _e766 = slope;
    let _e767 = offset_3;
    let _e769 = limit;
    let _e771 = limit;
    plane_3 = (_e765 + clamp(dot(_e766, _e767), -(_e769), _e771));
    let _e774 = (*i);
    let _e777 = q_4[0u];
    let _e779 = count;
    let _e782 = q_4[1u];
    let _e784 = textureSampleLevel(shadowMapTexture, shadowMapSampler, vec2<f32>(((f32(_e774) + _e777) / _e779), _e782), 0f);
    d_3 = _e784.x;
    let _e786 = lightEnters;
    if _e786 {
        let _e787 = plane_3;
        let _e788 = d_3;
        let _e790 = (*i);
        let _e793 = unnamed_1.cascadeDepths[_e790];
        param_6 = ((_e787 - _e788) * _e793);
        let _e795 = pastOccluder_u0028_f1_u003b((&param_6));
        local_6 = _e795;
    } else {
        let _e796 = plane_3;
        let _e797 = d_3;
        local_6 = step(_e796, _e797);
    }
    let _e799 = local_6;
    let _e800 = v;
    v = (_e800 + _e799);
    let _e802 = radius;
    offset_4 = (vec2<f32>(-0.203f, 0.621f) * _e802);
    let _e804 = uv_1;
    let _e805 = offset_4;
    let _e807 = lo;
    let _e808 = hi;
    q_5 = clamp((_e804 + _e805), _e807, _e808);
    let _e810 = z;
    let _e811 = slope;
    let _e812 = offset_4;
    let _e814 = limit;
    let _e816 = limit;
    plane_4 = (_e810 + clamp(dot(_e811, _e812), -(_e814), _e816));
    let _e819 = (*i);
    let _e822 = q_5[0u];
    let _e824 = count;
    let _e827 = q_5[1u];
    let _e829 = textureSampleLevel(shadowMapTexture, shadowMapSampler, vec2<f32>(((f32(_e819) + _e822) / _e824), _e827), 0f);
    d_4 = _e829.x;
    let _e831 = lightEnters;
    if _e831 {
        let _e832 = plane_4;
        let _e833 = d_4;
        let _e835 = (*i);
        let _e838 = unnamed_1.cascadeDepths[_e835];
        param_7 = ((_e832 - _e833) * _e838);
        let _e840 = pastOccluder_u0028_f1_u003b((&param_7));
        local_7 = _e840;
    } else {
        let _e841 = plane_4;
        let _e842 = d_4;
        local_7 = step(_e841, _e842);
    }
    let _e844 = local_7;
    let _e845 = v;
    v = (_e845 + _e844);
    let _e847 = radius;
    offset_5 = (vec2<f32>(0.962f, -0.195f) * _e847);
    let _e849 = uv_1;
    let _e850 = offset_5;
    let _e852 = lo;
    let _e853 = hi;
    q_6 = clamp((_e849 + _e850), _e852, _e853);
    let _e855 = z;
    let _e856 = slope;
    let _e857 = offset_5;
    let _e859 = limit;
    let _e861 = limit;
    plane_5 = (_e855 + clamp(dot(_e856, _e857), -(_e859), _e861));
    let _e864 = (*i);
    let _e867 = q_6[0u];
    let _e869 = count;
    let _e872 = q_6[1u];
    let _e874 = textureSampleLevel(shadowMapTexture, shadowMapSampler, vec2<f32>(((f32(_e864) + _e867) / _e869), _e872), 0f);
    d_5 = _e874.x;
    let _e876 = lightEnters;
    if _e876 {
        let _e877 = plane_5;
        let _e878 = d_5;
        let _e880 = (*i);
        let _e883 = unnamed_1.cascadeDepths[_e880];
        param_8 = ((_e877 - _e878) * _e883);
        let _e885 = pastOccluder_u0028_f1_u003b((&param_8));
        local_8 = _e885;
    } else {
        let _e886 = plane_5;
        let _e887 = d_5;
        local_8 = step(_e886, _e887);
    }
    let _e889 = local_8;
    let _e890 = v;
    v = (_e890 + _e889);
    let _e892 = radius;
    offset_6 = (vec2<f32>(0.473f, -0.48f) * _e892);
    let _e894 = uv_1;
    let _e895 = offset_6;
    let _e897 = lo;
    let _e898 = hi;
    q_7 = clamp((_e894 + _e895), _e897, _e898);
    let _e900 = z;
    let _e901 = slope;
    let _e902 = offset_6;
    let _e904 = limit;
    let _e906 = limit;
    plane_6 = (_e900 + clamp(dot(_e901, _e902), -(_e904), _e906));
    let _e909 = (*i);
    let _e912 = q_7[0u];
    let _e914 = count;
    let _e917 = q_7[1u];
    let _e919 = textureSampleLevel(shadowMapTexture, shadowMapSampler, vec2<f32>(((f32(_e909) + _e912) / _e914), _e917), 0f);
    d_6 = _e919.x;
    let _e921 = lightEnters;
    if _e921 {
        let _e922 = plane_6;
        let _e923 = d_6;
        let _e925 = (*i);
        let _e928 = unnamed_1.cascadeDepths[_e925];
        param_9 = ((_e922 - _e923) * _e928);
        let _e930 = pastOccluder_u0028_f1_u003b((&param_9));
        local_9 = _e930;
    } else {
        let _e931 = plane_6;
        let _e932 = d_6;
        local_9 = step(_e931, _e932);
    }
    let _e934 = local_9;
    let _e935 = v;
    v = (_e935 + _e934);
    let _e937 = radius;
    offset_7 = (vec2<f32>(0.519f, 0.767f) * _e937);
    let _e939 = uv_1;
    let _e940 = offset_7;
    let _e942 = lo;
    let _e943 = hi;
    q_8 = clamp((_e939 + _e940), _e942, _e943);
    let _e945 = z;
    let _e946 = slope;
    let _e947 = offset_7;
    let _e949 = limit;
    let _e951 = limit;
    plane_7 = (_e945 + clamp(dot(_e946, _e947), -(_e949), _e951));
    let _e954 = (*i);
    let _e957 = q_8[0u];
    let _e959 = count;
    let _e962 = q_8[1u];
    let _e964 = textureSampleLevel(shadowMapTexture, shadowMapSampler, vec2<f32>(((f32(_e954) + _e957) / _e959), _e962), 0f);
    d_7 = _e964.x;
    let _e966 = lightEnters;
    if _e966 {
        let _e967 = plane_7;
        let _e968 = d_7;
        let _e970 = (*i);
        let _e973 = unnamed_1.cascadeDepths[_e970];
        param_10 = ((_e967 - _e968) * _e973);
        let _e975 = pastOccluder_u0028_f1_u003b((&param_10));
        local_10 = _e975;
    } else {
        let _e976 = plane_7;
        let _e977 = d_7;
        local_10 = step(_e976, _e977);
    }
    let _e979 = local_10;
    let _e980 = v;
    v = (_e980 + _e979);
    let _e982 = radius;
    offset_8 = (vec2<f32>(0.185f, -0.893f) * _e982);
    let _e984 = uv_1;
    let _e985 = offset_8;
    let _e987 = lo;
    let _e988 = hi;
    q_9 = clamp((_e984 + _e985), _e987, _e988);
    let _e990 = z;
    let _e991 = slope;
    let _e992 = offset_8;
    let _e994 = limit;
    let _e996 = limit;
    plane_8 = (_e990 + clamp(dot(_e991, _e992), -(_e994), _e996));
    let _e999 = (*i);
    let _e1002 = q_9[0u];
    let _e1004 = count;
    let _e1007 = q_9[1u];
    let _e1009 = textureSampleLevel(shadowMapTexture, shadowMapSampler, vec2<f32>(((f32(_e999) + _e1002) / _e1004), _e1007), 0f);
    d_8 = _e1009.x;
    let _e1011 = lightEnters;
    if _e1011 {
        let _e1012 = plane_8;
        let _e1013 = d_8;
        let _e1015 = (*i);
        let _e1018 = unnamed_1.cascadeDepths[_e1015];
        param_11 = ((_e1012 - _e1013) * _e1018);
        let _e1020 = pastOccluder_u0028_f1_u003b((&param_11));
        local_11 = _e1020;
    } else {
        let _e1021 = plane_8;
        let _e1022 = d_8;
        local_11 = step(_e1021, _e1022);
    }
    let _e1024 = local_11;
    let _e1025 = v;
    v = (_e1025 + _e1024);
    let _e1027 = radius;
    offset_9 = (vec2<f32>(0.507f, 0.064f) * _e1027);
    let _e1029 = uv_1;
    let _e1030 = offset_9;
    let _e1032 = lo;
    let _e1033 = hi;
    q_10 = clamp((_e1029 + _e1030), _e1032, _e1033);
    let _e1035 = z;
    let _e1036 = slope;
    let _e1037 = offset_9;
    let _e1039 = limit;
    let _e1041 = limit;
    plane_9 = (_e1035 + clamp(dot(_e1036, _e1037), -(_e1039), _e1041));
    let _e1044 = (*i);
    let _e1047 = q_10[0u];
    let _e1049 = count;
    let _e1052 = q_10[1u];
    let _e1054 = textureSampleLevel(shadowMapTexture, shadowMapSampler, vec2<f32>(((f32(_e1044) + _e1047) / _e1049), _e1052), 0f);
    d_9 = _e1054.x;
    let _e1056 = lightEnters;
    if _e1056 {
        let _e1057 = plane_9;
        let _e1058 = d_9;
        let _e1060 = (*i);
        let _e1063 = unnamed_1.cascadeDepths[_e1060];
        param_12 = ((_e1057 - _e1058) * _e1063);
        let _e1065 = pastOccluder_u0028_f1_u003b((&param_12));
        local_12 = _e1065;
    } else {
        let _e1066 = plane_9;
        let _e1067 = d_9;
        local_12 = step(_e1066, _e1067);
    }
    let _e1069 = local_12;
    let _e1070 = v;
    v = (_e1070 + _e1069);
    let _e1072 = radius;
    offset_10 = (vec2<f32>(0.896f, 0.412f) * _e1072);
    let _e1074 = uv_1;
    let _e1075 = offset_10;
    let _e1077 = lo;
    let _e1078 = hi;
    q_11 = clamp((_e1074 + _e1075), _e1077, _e1078);
    let _e1080 = z;
    let _e1081 = slope;
    let _e1082 = offset_10;
    let _e1084 = limit;
    let _e1086 = limit;
    plane_10 = (_e1080 + clamp(dot(_e1081, _e1082), -(_e1084), _e1086));
    let _e1089 = (*i);
    let _e1092 = q_11[0u];
    let _e1094 = count;
    let _e1097 = q_11[1u];
    let _e1099 = textureSampleLevel(shadowMapTexture, shadowMapSampler, vec2<f32>(((f32(_e1089) + _e1092) / _e1094), _e1097), 0f);
    d_10 = _e1099.x;
    let _e1101 = lightEnters;
    if _e1101 {
        let _e1102 = plane_10;
        let _e1103 = d_10;
        let _e1105 = (*i);
        let _e1108 = unnamed_1.cascadeDepths[_e1105];
        param_13 = ((_e1102 - _e1103) * _e1108);
        let _e1110 = pastOccluder_u0028_f1_u003b((&param_13));
        local_13 = _e1110;
    } else {
        let _e1111 = plane_10;
        let _e1112 = d_10;
        local_13 = step(_e1111, _e1112);
    }
    let _e1114 = local_13;
    let _e1115 = v;
    v = (_e1115 + _e1114);
    let _e1117 = radius;
    offset_11 = (vec2<f32>(-0.322f, -0.933f) * _e1117);
    let _e1119 = uv_1;
    let _e1120 = offset_11;
    let _e1122 = lo;
    let _e1123 = hi;
    q_12 = clamp((_e1119 + _e1120), _e1122, _e1123);
    let _e1125 = z;
    let _e1126 = slope;
    let _e1127 = offset_11;
    let _e1129 = limit;
    let _e1131 = limit;
    plane_11 = (_e1125 + clamp(dot(_e1126, _e1127), -(_e1129), _e1131));
    let _e1134 = (*i);
    let _e1137 = q_12[0u];
    let _e1139 = count;
    let _e1142 = q_12[1u];
    let _e1144 = textureSampleLevel(shadowMapTexture, shadowMapSampler, vec2<f32>(((f32(_e1134) + _e1137) / _e1139), _e1142), 0f);
    d_11 = _e1144.x;
    let _e1146 = lightEnters;
    if _e1146 {
        let _e1147 = plane_11;
        let _e1148 = d_11;
        let _e1150 = (*i);
        let _e1153 = unnamed_1.cascadeDepths[_e1150];
        param_14 = ((_e1147 - _e1148) * _e1153);
        let _e1155 = pastOccluder_u0028_f1_u003b((&param_14));
        local_14 = _e1155;
    } else {
        let _e1156 = plane_11;
        let _e1157 = d_11;
        local_14 = step(_e1156, _e1157);
    }
    let _e1159 = local_14;
    let _e1160 = v;
    v = (_e1160 + _e1159);
    let _e1162 = radius;
    offset_12 = (vec2<f32>(-0.792f, -0.598f) * _e1162);
    let _e1164 = uv_1;
    let _e1165 = offset_12;
    let _e1167 = lo;
    let _e1168 = hi;
    q_13 = clamp((_e1164 + _e1165), _e1167, _e1168);
    let _e1170 = z;
    let _e1171 = slope;
    let _e1172 = offset_12;
    let _e1174 = limit;
    let _e1176 = limit;
    plane_12 = (_e1170 + clamp(dot(_e1171, _e1172), -(_e1174), _e1176));
    let _e1179 = (*i);
    let _e1182 = q_13[0u];
    let _e1184 = count;
    let _e1187 = q_13[1u];
    let _e1189 = textureSampleLevel(shadowMapTexture, shadowMapSampler, vec2<f32>(((f32(_e1179) + _e1182) / _e1184), _e1187), 0f);
    d_12 = _e1189.x;
    let _e1191 = lightEnters;
    if _e1191 {
        let _e1192 = plane_12;
        let _e1193 = d_12;
        let _e1195 = (*i);
        let _e1198 = unnamed_1.cascadeDepths[_e1195];
        param_15 = ((_e1192 - _e1193) * _e1198);
        let _e1200 = pastOccluder_u0028_f1_u003b((&param_15));
        local_15 = _e1200;
    } else {
        let _e1201 = plane_12;
        let _e1202 = d_12;
        local_15 = step(_e1201, _e1202);
    }
    let _e1204 = local_15;
    let _e1205 = v;
    v = (_e1205 + _e1204);
    let _e1207 = v;
    return (_e1207 / 12f);
}

fn cascadedVisibility_u0028_vf3_u003b_vf3_u003b_vf3_u003b_vf3_u003b(p_4: ptr<function, vec3<f32>>, n_2: ptr<function, vec3<f32>>, dpdx_2: ptr<function, vec3<f32>>, dpdy_2: ptr<function, vec3<f32>>) -> f32 {
    var depth: f32;
    var count_1: i32;
    var previous: f32;
    var i_1: i32;
    var split: f32;
    var v_1: f32;
    var param_16: i32;
    var param_17: vec3<f32>;
    var param_18: vec3<f32>;
    var param_19: vec3<f32>;
    var param_20: vec3<f32>;
    var band: f32;
    var f_1: f32;
    var local_16: f32;
    var local_17: f32;
    var param_21: i32;
    var param_22: vec3<f32>;
    var param_23: vec3<f32>;
    var param_24: vec3<f32>;
    var param_25: vec3<f32>;

    let _e443 = (*p_4);
    let _e445 = unnamed.camera;
    let _e449 = unnamed_1.cascadeView;
    depth = dot((_e443 - _e445.xyz), _e449.xyz);
    let _e454 = unnamed_1.cascadeView[3u];
    count_1 = i32(_e454);
    let _e458 = unnamed_1.cascadeSettings[3u];
    previous = _e458;
    i_1 = 0i;
    loop {
        let _e459 = i_1;
        if (_e459 < 4i) {
            let _e461 = i_1;
            let _e462 = count_1;
            if (_e461 >= _e462) {
                break;
            }
            let _e464 = i_1;
            let _e467 = unnamed_1.cascadeSplits[_e464];
            split = _e467;
            let _e468 = depth;
            let _e469 = split;
            if (_e468 <= _e469) {
                let _e471 = i_1;
                param_16 = _e471;
                let _e472 = (*p_4);
                param_17 = _e472;
                let _e473 = (*n_2);
                param_18 = _e473;
                let _e474 = (*dpdx_2);
                param_19 = _e474;
                let _e475 = (*dpdy_2);
                param_20 = _e475;
                let _e476 = cascadeVisibility_u0028_i1_u003b_vf3_u003b_vf3_u003b_vf3_u003b_vf3_u003b((&param_16), (&param_17), (&param_18), (&param_19), (&param_20));
                v_1 = _e476;
                let _e477 = split;
                let _e478 = previous;
                let _e482 = unnamed_1.cascadeSettings[0u];
                band = ((_e477 - _e478) * _e482);
                let _e484 = band;
                if (_e484 > 0f) {
                    let _e486 = split;
                    let _e487 = band;
                    let _e489 = split;
                    let _e490 = depth;
                    local_16 = smoothstep((_e486 - _e487), _e489, _e490);
                } else {
                    local_16 = 0f;
                }
                let _e492 = local_16;
                f_1 = _e492;
                let _e493 = f_1;
                if (_e493 > 0f) {
                    let _e495 = v_1;
                    let _e496 = i_1;
                    let _e498 = count_1;
                    if ((_e496 + 1i) < _e498) {
                        let _e500 = i_1;
                        param_21 = (_e500 + 1i);
                        let _e502 = (*p_4);
                        param_22 = _e502;
                        let _e503 = (*n_2);
                        param_23 = _e503;
                        let _e504 = (*dpdx_2);
                        param_24 = _e504;
                        let _e505 = (*dpdy_2);
                        param_25 = _e505;
                        let _e506 = cascadeVisibility_u0028_i1_u003b_vf3_u003b_vf3_u003b_vf3_u003b_vf3_u003b((&param_21), (&param_22), (&param_23), (&param_24), (&param_25));
                        local_17 = _e506;
                    } else {
                        local_17 = 1f;
                    }
                    let _e507 = local_17;
                    let _e508 = f_1;
                    v_1 = mix(_e495, _e507, _e508);
                }
                let _e510 = v_1;
                return _e510;
            }
            let _e511 = split;
            previous = _e511;
            continue;
        } else {
            break;
        }
        continuing {
            let _e512 = i_1;
            i_1 = (_e512 + 1i);
        }
    }
    return 1f;
}

fn sunTap_u0028_f1_u003b_vf2_u003b_f1_u003b(z_1: ptr<function, f32>, uv_2: ptr<function, vec2<f32>>, range: ptr<function, f32>) -> f32 {
    var d_13: f32;
    var local_18: f32;
    var param_26: f32;

    let _e425 = (*uv_2);
    let _e426 = textureSample(shadowMapTexture, shadowMapSampler, _e425);
    d_13 = _e426.x;
    let _e428 = entersSurface_u0028_();
    if _e428 {
        let _e429 = (*z_1);
        let _e430 = d_13;
        let _e432 = (*range);
        param_26 = ((_e429 - _e430) * _e432);
        let _e434 = pastOccluder_u0028_f1_u003b((&param_26));
        local_18 = _e434;
    } else {
        let _e435 = (*z_1);
        let _e436 = d_13;
        local_18 = step(_e435, _e436);
    }
    let _e438 = local_18;
    return _e438;
}

fn visibility_u0028_vf3_u003b(p_5: ptr<function, vec3<f32>>) -> f32 {
    var edge: vec2<f32>;
    var fade: f32;
    var d_14: vec2<f32>;
    var z_2: f32;
    var range_1: f32;
    var v_2: f32;
    var param_27: f32;
    var param_28: vec2<f32>;
    var param_29: f32;
    var a_1: vec2<f32>;
    var b: vec2<f32>;
    var param_30: f32;
    var param_31: vec2<f32>;
    var param_32: f32;
    var param_33: f32;
    var param_34: vec2<f32>;
    var param_35: f32;
    var param_36: f32;
    var param_37: vec2<f32>;
    var param_38: f32;
    var param_39: f32;
    var param_40: vec2<f32>;
    var param_41: f32;
    var phi_549_: bool;
    var phi_556_: bool;

    let _e443 = (*p_5);
    let _e445 = (*p_5);
    edge = min(_e443.xy, (vec2(1f) - _e445.xy));
    let _e451 = edge[0u];
    let _e453 = edge[1u];
    fade = smoothstep(0f, 0.065f, min(_e451, _e453));
    let _e456 = fade;
    let _e457 = (_e456 == 0f);
    phi_549_ = _e457;
    if !(_e457) {
        let _e460 = (*p_5)[2u];
        phi_549_ = (_e460 < 0f);
    }
    let _e463 = phi_549_;
    phi_556_ = _e463;
    if !(_e463) {
        let _e466 = (*p_5)[2u];
        phi_556_ = (_e466 > 1f);
    }
    let _e469 = phi_556_;
    if _e469 {
        return 1f;
    }
    let _e470 = textureDimensions(shadowMapTexture, 0i);
    d_14 = (vec2(0.78f) / vec2<f32>(vec2<i32>(_e470)));
    let _e476 = (*p_5)[2u];
    z_2 = (_e476 - 0.00024f);
    range_1 = 0f;
    let _e481 = unnamed.drawLightProjection[0][2u];
    let _e485 = unnamed.drawLightProjection[1][2u];
    let _e489 = unnamed.drawLightProjection[2][2u];
    range_1 = (1f / max(length(vec3<f32>(_e481, _e485, _e489)), 0.000001f));
    let _e494 = z_2;
    param_27 = _e494;
    let _e495 = (*p_5);
    param_28 = _e495.xy;
    let _e497 = range_1;
    param_29 = _e497;
    let _e498 = sunTap_u0028_f1_u003b_vf2_u003b_f1_u003b((&param_27), (&param_28), (&param_29));
    v_2 = _e498;
    let _e499 = d_14;
    a_1 = (_e499 * vec2<f32>(0.53f, 1.23f));
    let _e501 = d_14;
    b = (_e501 * vec2<f32>(1.23f, -0.53f));
    let _e503 = (*p_5);
    let _e505 = a_1;
    let _e507 = z_2;
    param_30 = _e507;
    param_31 = (_e503.xy + _e505);
    let _e508 = range_1;
    param_32 = _e508;
    let _e509 = sunTap_u0028_f1_u003b_vf2_u003b_f1_u003b((&param_30), (&param_31), (&param_32));
    let _e510 = (*p_5);
    let _e512 = a_1;
    let _e514 = z_2;
    param_33 = _e514;
    param_34 = (_e510.xy - _e512);
    let _e515 = range_1;
    param_35 = _e515;
    let _e516 = sunTap_u0028_f1_u003b_vf2_u003b_f1_u003b((&param_33), (&param_34), (&param_35));
    let _e518 = v_2;
    v_2 = (_e518 + (_e509 + _e516));
    let _e520 = (*p_5);
    let _e522 = b;
    let _e524 = z_2;
    param_36 = _e524;
    param_37 = (_e520.xy + _e522);
    let _e525 = range_1;
    param_38 = _e525;
    let _e526 = sunTap_u0028_f1_u003b_vf2_u003b_f1_u003b((&param_36), (&param_37), (&param_38));
    let _e527 = (*p_5);
    let _e529 = b;
    let _e531 = z_2;
    param_39 = _e531;
    param_40 = (_e527.xy - _e529);
    let _e532 = range_1;
    param_41 = _e532;
    let _e533 = sunTap_u0028_f1_u003b_vf2_u003b_f1_u003b((&param_39), (&param_40), (&param_41));
    let _e535 = v_2;
    v_2 = (_e535 + (_e526 + _e533));
    let _e537 = v_2;
    let _e539 = fade;
    return mix(1f, (_e537 * 0.2f), _e539);
}

fn smokePass_u0028_vf4_u003b_vf4_u003b_f1_u003b(smokeNear: ptr<function, vec4<f32>>, smokeFar: ptr<function, vec4<f32>>, at: ptr<function, f32>) -> f32 {
    var k_1: i32;
    var before: f32;
    var local_19: f32;
    var local_20: f32;
    var smokeAfter: f32;
    var local_21: f32;

    let _e428 = (*at);
    (*at) = clamp(_e428, 0f, 8f);
    let _e430 = (*at);
    k_1 = min(i32(_e430), 7i);
    let _e433 = k_1;
    if (_e433 == 0i) {
        local_19 = 0f;
    } else {
        let _e435 = k_1;
        if (_e435 <= 4i) {
            let _e437 = k_1;
            let _e440 = (*smokeNear)[(_e437 - 1i)];
            local_20 = _e440;
        } else {
            let _e441 = k_1;
            let _e444 = (*smokeFar)[(_e441 - 5i)];
            local_20 = _e444;
        }
        let _e445 = local_20;
        local_19 = _e445;
    }
    let _e446 = local_19;
    before = _e446;
    let _e447 = k_1;
    if (_e447 < 4i) {
        let _e449 = k_1;
        let _e451 = (*smokeNear)[_e449];
        local_21 = _e451;
    } else {
        let _e452 = k_1;
        let _e455 = (*smokeFar)[(_e452 - 4i)];
        local_21 = _e455;
    }
    let _e456 = local_21;
    smokeAfter = _e456;
    let _e457 = before;
    let _e458 = smokeAfter;
    let _e459 = (*at);
    let _e460 = k_1;
    return exp(-(mix(_e457, _e458, (_e459 - f32(_e460)))));
}

fn smokeSun_u0028_vf3_u003b(p_6: ptr<function, vec3<f32>>) -> f32 {
    var at_1: f32;
    var uv_3: vec2<f32>;
    var a_2: vec2<i32>;
    var side: vec2<i32>;
    var corner: vec2<i32>;
    var f_2: vec2<f32>;
    var smokeNear_1: vec4<f32>;
    var smokeFar_1: vec4<f32>;
    var n_3: i32;
    var smokeStep: vec2<i32>;
    var texel_1: vec2<i32>;
    var share: f32;
    var local_22: f32;
    var local_23: f32;
    var param_42: vec4<f32>;
    var param_43: vec4<f32>;
    var param_44: f32;
    var phi_2393_: bool;
    var phi_2404_: bool;

    let _e440 = unnamed_1.smokeMap[3i][2u];
    if (_e440 < 0.5f) {
        return 1f;
    }
    let _e444 = unnamed_1.smokeMap[2i];
    let _e445 = (*p_6);
    at_1 = dot(_e444, vec4<f32>(_e445.x, _e445.y, _e445.z, 1f));
    let _e453 = unnamed_1.smokeMap[0i];
    let _e454 = (*p_6);
    let _e462 = unnamed_1.smokeMap[1i];
    let _e463 = (*p_6);
    uv_3 = vec2<f32>(dot(_e453, vec4<f32>(_e454.x, _e454.y, _e454.z, 1f)), dot(_e462, vec4<f32>(_e463.x, _e463.y, _e463.z, 1f)));
    let _e470 = at_1;
    let _e471 = (_e470 <= 0f);
    phi_2393_ = _e471;
    if !(_e471) {
        let _e473 = uv_3;
        phi_2393_ = any((_e473 < vec2<f32>(0f, 0f)));
    }
    let _e477 = phi_2393_;
    phi_2404_ = _e477;
    if !(_e477) {
        let _e479 = uv_3;
        let _e483 = unnamed_1.smokeMap[3i][1u];
        phi_2404_ = any((_e479 >= vec2((_e483 - 1f))));
    }
    let _e489 = phi_2404_;
    if _e489 {
        return 1f;
    }
    let _e490 = uv_3;
    a_2 = vec2<i32>(_e490);
    side = vec2<i32>(2i, 1i);
    let _e495 = unnamed_1.smokeMap[3i][0u];
    let _e498 = a_2;
    let _e499 = side;
    corner = (vec2<i32>(i32(_e495), 0i) + (_e498 * _e499));
    let _e502 = uv_3;
    let _e503 = a_2;
    f_2 = (_e502 - vec2<f32>(_e503));
    smokeNear_1 = vec4<f32>(0f, 0f, 0f, 0f);
    smokeFar_1 = vec4<f32>(0f, 0f, 0f, 0f);
    n_3 = 0i;
    loop {
        let _e506 = n_3;
        if (_e506 < 4i) {
            let _e508 = n_3;
            let _e510 = n_3;
            smokeStep = vec2<i32>((_e508 & 1i), (_e510 >> u32(1i)));
            let _e514 = corner;
            let _e515 = smokeStep;
            let _e516 = side;
            texel_1 = (_e514 + (_e515 * _e516));
            let _e520 = smokeStep[0u];
            if (_e520 == 1i) {
                let _e523 = f_2[0u];
                local_22 = _e523;
            } else {
                let _e525 = f_2[0u];
                local_22 = (1f - _e525);
            }
            let _e527 = local_22;
            let _e529 = smokeStep[1u];
            if (_e529 == 1i) {
                let _e532 = f_2[1u];
                local_23 = _e532;
            } else {
                let _e534 = f_2[1u];
                local_23 = (1f - _e534);
            }
            let _e536 = local_23;
            share = (_e527 * _e536);
            let _e538 = share;
            let _e539 = texel_1;
            let _e540 = textureLoad(localLightDataTexture, _e539, 0i);
            let _e542 = smokeNear_1;
            smokeNear_1 = (_e542 + (_e540 * _e538));
            let _e544 = share;
            let _e545 = texel_1;
            let _e547 = textureLoad(localLightDataTexture, (_e545 + vec2<i32>(1i, 0i)), 0i);
            let _e549 = smokeFar_1;
            smokeFar_1 = (_e549 + (_e547 * _e544));
            continue;
        } else {
            break;
        }
        continuing {
            let _e551 = n_3;
            n_3 = (_e551 + 1i);
        }
    }
    let _e553 = smokeNear_1;
    param_42 = _e553;
    let _e554 = smokeFar_1;
    param_43 = _e554;
    let _e555 = at_1;
    param_44 = _e555;
    let _e556 = smokePass_u0028_vf4_u003b_vf4_u003b_f1_u003b((&param_42), (&param_43), (&param_44));
    return _e556;
}

fn cloudCover_u0028_vf2_u003b_f1_u003b_vf4_u003b_vf4_u003b(xz: ptr<function, vec2<f32>>, time: ptr<function, f32>, layer: ptr<function, vec4<f32>>, motion: ptr<function, vec4<f32>>) -> f32 {
    var p_7: vec2<f32>;
    var n_4: f32;
    var param_45: vec2<f32>;
    var param_46: vec2<f32>;
    var param_47: vec2<f32>;

    let _e428 = (*xz);
    let _e429 = (*motion);
    let _e431 = (*time);
    let _e435 = (*motion)[2u];
    p_7 = ((_e428 - (_e429.xy * _e431)) / vec2(_e435));
    let _e438 = p_7;
    param_45 = _e438;
    let _e439 = noise2_u0028_vf2_u003b((&param_45));
    let _e441 = p_7;
    param_46 = ((_e441 * 2.03f) + vec2(7.1f));
    let _e445 = noise2_u0028_vf2_u003b((&param_46));
    let _e448 = p_7;
    param_47 = ((_e448 * 4.11f) + vec2(2.3f));
    let _e452 = noise2_u0028_vf2_u003b((&param_47));
    n_4 = (((0.5f * _e439) + (0.3f * _e445)) + (0.2f * _e452));
    let _e456 = (*layer)[2u];
    let _e460 = (*layer)[2u];
    let _e463 = n_4;
    return smoothstep(((1f - _e456) - 0.12f), ((1f - _e460) + 0.12f), _e463);
}

fn cloudShadow_u0028_vf3_u003b_vf3_u003b_f1_u003b_vf4_u003b_vf4_u003b(p_8: ptr<function, vec3<f32>>, l_1: ptr<function, vec3<f32>>, time_1: ptr<function, f32>, layer_1: ptr<function, vec4<f32>>, motion_1: ptr<function, vec4<f32>>) -> f32 {
    var t_1: f32;
    var depth_1: f32;
    var param_48: vec2<f32>;
    var param_49: f32;
    var param_50: vec4<f32>;
    var param_51: vec4<f32>;
    var phi_2193_: bool;
    var phi_2200_: bool;
    var phi_2207_: bool;

    phi_2193_ = NO_CLOUD_SHADOWS;
    if !(NO_CLOUD_SHADOWS) {
        let _e432 = (*layer_1)[1u];
        phi_2193_ = (_e432 <= 0f);
    }
    let _e435 = phi_2193_;
    phi_2200_ = _e435;
    if !(_e435) {
        let _e438 = (*motion_1)[3u];
        phi_2200_ = (_e438 <= 0f);
    }
    let _e441 = phi_2200_;
    phi_2207_ = _e441;
    if !(_e441) {
        let _e444 = (*l_1)[1u];
        phi_2207_ = (_e444 <= 0.01f);
    }
    let _e447 = phi_2207_;
    if _e447 {
        return 1f;
    }
    let _e449 = (*layer_1)[0u];
    let _e451 = (*layer_1)[1u];
    let _e455 = (*p_8)[1u];
    let _e458 = (*l_1)[1u];
    t_1 = (((_e449 + (0.5f * _e451)) - _e455) / _e458);
    let _e460 = t_1;
    if (_e460 <= 0f) {
        return 1f;
    }
    let _e462 = (*p_8);
    let _e464 = (*l_1);
    let _e466 = t_1;
    param_48 = (_e462.xz + (_e464.xz * _e466));
    let _e469 = (*time_1);
    param_49 = _e469;
    let _e470 = (*layer_1);
    param_50 = _e470;
    let _e471 = (*motion_1);
    param_51 = _e471;
    let _e472 = cloudCover_u0028_vf2_u003b_f1_u003b_vf4_u003b_vf4_u003b((&param_48), (&param_49), (&param_50), (&param_51));
    let _e474 = (*layer_1)[3u];
    let _e477 = (*layer_1)[1u];
    let _e481 = (*l_1)[1u];
    depth_1 = ((((_e472 * _e474) * _e477) * 0.6f) / _e481);
    let _e483 = depth_1;
    let _e487 = (*motion_1)[3u];
    return mix(1f, exp(-(_e483)), _e487);
}

fn unitOr_u0028_vf3_u003b_vf3_u003b(v_3: ptr<function, vec3<f32>>, fallback: ptr<function, vec3<f32>>) -> vec3<f32> {
    var length2_: f32;
    var local_24: vec3<f32>;

    let _e423 = (*v_3);
    let _e424 = (*v_3);
    length2_ = dot(_e423, _e424);
    let _e426 = length2_;
    if (_e426 > 0.00000000000000000001f) {
        let _e428 = (*v_3);
        let _e429 = length2_;
        local_24 = (_e428 * inverseSqrt(_e429));
    } else {
        let _e432 = (*fallback);
        local_24 = _e432;
    }
    let _e433 = local_24;
    return _e433;
}

fn sunVisibility_u0028_vf3_u003b_vf3_u003b_vf3_u003b_vf2_u003b_f1_u003b(n_5: ptr<function, vec3<f32>>, dpdx_3: ptr<function, vec3<f32>>, dpdy_3: ptr<function, vec3<f32>>, depthSlope_1: ptr<function, vec2<f32>>, through: ptr<function, f32>) -> f32 {
    var l_2: vec3<f32>;
    var param_52: vec3<f32>;
    var param_53: vec3<f32>;
    var clouds: f32;
    var param_54: vec3<f32>;
    var param_55: vec3<f32>;
    var param_56: f32;
    var param_57: vec4<f32>;
    var param_58: vec4<f32>;
    var param_59: vec3<f32>;
    var shadowCoord: vec3<f32>;
    var param_60: vec3<f32>;
    var param_61: vec3<f32>;
    var param_62: vec3<f32>;
    var b_1: vec3<f32>;
    var local_25: vec3<f32>;
    var lightEnters_1: bool;
    var param_63: vec3<f32>;
    var param_64: vec3<f32>;
    var param_65: vec3<f32>;
    var param_66: vec3<f32>;
    var param_67: vec3<f32>;
    var param_68: vec3<f32>;
    var param_69: vec3<f32>;
    var param_70: vec3<f32>;
    var mapped: f32;
    var param_71: vec3<f32>;
    var param_72: vec3<f32>;
    var param_73: vec3<f32>;
    var param_74: vec3<f32>;
    var local_26: f32;
    var param_75: vec3<f32>;
    var param_76: vec3<f32>;
    var param_77: vec3<f32>;
    var param_78: vec3<f32>;
    var param_79: vec3<f32>;
    var param_80: vec2<f32>;
    var phi_2790_: bool;

    let _e462 = unnamed.sun;
    param_52 = _e462.xyz;
    param_53 = vec3<f32>(0f, 0f, 0f);
    let _e464 = unitOr_u0028_vf3_u003b_vf3_u003b((&param_52), (&param_53));
    l_2 = _e464;
    let _e465 = world_1;
    param_54 = _e465;
    let _e466 = l_2;
    param_55 = _e466;
    let _e469 = unnamed.camera[3u];
    param_56 = _e469;
    let _e471 = unnamed_1.cloudLayer;
    param_57 = _e471;
    let _e473 = unnamed_1.cloudMotion;
    param_58 = _e473;
    let _e474 = cloudShadow_u0028_vf3_u003b_vf3_u003b_f1_u003b_vf4_u003b_vf4_u003b((&param_54), (&param_55), (&param_56), (&param_57), (&param_58));
    clouds = _e474;
    let _e475 = world_1;
    let _e476 = smokeBall;
    let _e480 = smokeBall[3u];
    let _e481 = l_2;
    param_59 = ((_e475 + _e476.xyz) + (_e481 * _e480));
    let _e484 = smokeSun_u0028_vf3_u003b((&param_59));
    let _e485 = clouds;
    clouds = (_e485 * _e484);
    phi_2790_ = NO_CASCADES;
    if !(NO_CASCADES) {
        let _e490 = unnamed_1.cascadeView[3u];
        phi_2790_ = (_e490 < 0.5f);
    }
    let _e493 = phi_2790_;
    if _e493 {
        let _e495 = unnamed.drawLightProjection;
        let _e496 = world_1;
        let _e497 = surfaceNormal_1;
        let _e499 = (_e496 + (_e497 * 0.022f));
        shadowCoord = (_e495 * vec4<f32>(_e499.x, _e499.y, _e499.z, 1f)).xyz;
        let _e506 = shadowCoord;
        let _e510 = ((_e506.xy * vec2<f32>(0.5f, -0.5f)) + vec2(0.5f));
        shadowCoord[0u] = _e510.x;
        shadowCoord[1u] = _e510.y;
        let _e515 = entersSurface_u0028_();
        if _e515 {
            let _e517 = unnamed.drawLightProjection;
            let _e518 = world_1;
            let _e519 = shadowOffset;
            let _e520 = (_e518 + _e519);
            param_60 = (((_e517 * vec4<f32>(_e520.x, _e520.y, _e520.z, 1f)).xyz * vec3<f32>(0.5f, -0.5f, 1f)) + vec3<f32>(0.5f, 0.5f, 0f));
            let _e529 = visibility_u0028_vf3_u003b((&param_60));
            let _e530 = clouds;
            return (_e529 * _e530);
        }
        let _e532 = (*through);
        if (_e532 > 0f) {
            let _e534 = shadowCoord;
            let _e536 = unnamed.drawLightProjection;
            let _e537 = l_2;
            let _e538 = (*through);
            let _e539 = (_e537 * _e538);
            param_61 = (_e534 + ((_e536 * vec4<f32>(_e539.x, _e539.y, _e539.z, 0f)).xyz * vec3<f32>(0.5f, -0.5f, 1f)));
            let _e548 = visibility_u0028_vf3_u003b((&param_61));
            let _e549 = clouds;
            return (_e548 * _e549);
        }
        let _e551 = shadowCoord;
        param_62 = _e551;
        let _e552 = visibility_u0028_vf3_u003b((&param_62));
        let _e553 = clouds;
        return (_e552 * _e553);
    }
    let _e555 = (*n_5);
    let _e556 = l_2;
    if (dot(_e555, _e556) < 0f) {
        let _e559 = (*n_5);
        local_25 = -(_e559);
    } else {
        let _e561 = (*n_5);
        local_25 = _e561;
    }
    let _e562 = local_25;
    b_1 = _e562;
    let _e563 = entersSurface_u0028_();
    lightEnters_1 = _e563;
    let _e564 = lightEnters_1;
    if _e564 {
        let _e565 = world_1;
        let _e566 = shadowOffset;
        param_63 = (_e565 + _e566);
        let _e568 = l_2;
        param_64 = _e568;
        let _e569 = (*dpdx_3);
        param_65 = _e569;
        let _e570 = (*dpdy_3);
        param_66 = _e570;
        let _e571 = cascadedVisibility_u0028_vf3_u003b_vf3_u003b_vf3_u003b_vf3_u003b((&param_63), (&param_64), (&param_65), (&param_66));
        let _e572 = clouds;
        return (_e571 * _e572);
    }
    let _e574 = (*through);
    if (_e574 > 0f) {
        let _e576 = world_1;
        let _e577 = l_2;
        let _e578 = (*through);
        param_67 = (_e576 + (_e577 * _e578));
        let _e581 = b_1;
        param_68 = _e581;
        let _e582 = (*dpdx_3);
        param_69 = _e582;
        let _e583 = (*dpdy_3);
        param_70 = _e583;
        let _e584 = cascadedVisibility_u0028_vf3_u003b_vf3_u003b_vf3_u003b_vf3_u003b((&param_67), (&param_68), (&param_69), (&param_70));
        let _e585 = clouds;
        return (_e584 * _e585);
    }
    let _e587 = world_1;
    param_71 = _e587;
    let _e588 = b_1;
    param_72 = _e588;
    let _e589 = (*dpdx_3);
    param_73 = _e589;
    let _e590 = (*dpdy_3);
    param_74 = _e590;
    let _e591 = cascadedVisibility_u0028_vf3_u003b_vf3_u003b_vf3_u003b_vf3_u003b((&param_71), (&param_72), (&param_73), (&param_74));
    mapped = _e591;
    let _e592 = mapped;
    if (_e592 > 0f) {
        let _e594 = mapped;
        let _e595 = world_1;
        param_75 = _e595;
        let _e596 = b_1;
        param_76 = _e596;
        let _e597 = l_2;
        param_77 = _e597;
        let _e598 = (*dpdx_3);
        param_78 = _e598;
        let _e599 = (*dpdy_3);
        param_79 = _e599;
        let _e600 = (*depthSlope_1);
        param_80 = _e600;
        let _e601 = contactShadow_u0028_vf3_u003b_vf3_u003b_vf3_u003b_vf3_u003b_vf3_u003b_vf2_u003b((&param_75), (&param_76), (&param_77), (&param_78), (&param_79), (&param_80));
        let _e603 = clouds;
        local_26 = ((_e594 * _e601) * _e603);
    } else {
        local_26 = 0f;
    }
    let _e605 = local_26;
    return _e605;
}

fn linearToSrgb_u0028_vf3_u003b(c_2: ptr<function, vec3<f32>>) -> vec3<f32> {
    let _e420 = (*c_2);
    (*c_2) = clamp(_e420, vec3(0f), vec3(1f));
    let _e424 = (*c_2);
    let _e429 = (*c_2);
    let _e431 = (*c_2);
    return select(((pow(_e424, vec3<f32>(0.41666666f, 0.41666666f, 0.41666666f)) * 1.055f) - vec3(0.055f)), (_e429 * 12.92f), (_e431 <= vec3<f32>(0.0031308f, 0.0031308f, 0.0031308f)));
}

fn bakedTexel_u0028_i1_u003b_i1_u003b(x: ptr<function, i32>, y: ptr<function, i32>) -> vec4<f32> {
    let _e423 = unnamed_1.bakedLight[0i];
    let _e426 = (*x);
    let _e427 = (*y);
    let _e430 = textureLoad(environmentMapTexture, (vec2<i32>(_e423.xy) + vec2<i32>(_e426, _e427)), 0i);
    return _e430;
}

fn nearestProbe_u0028_vf3_u003b(n_6: ptr<function, vec3<f32>>) -> vec3<f32> {
    var count_2: vec3<i32>;
    var cell: vec3<f32>;
    var last: vec3<f32>;
    var beyond: vec3<f32>;
    var at_2: vec3<i32>;
    var columns: i32;
    var index: i32;
    var x_1: i32;
    var y_1: i32;
    var param_81: i32;
    var param_82: i32;
    var across: vec4<f32>;
    var light_2: vec3<f32>;
    var param_83: i32;
    var param_84: i32;
    var param_85: i32;
    var param_86: i32;
    var param_87: i32;
    var param_88: i32;
    var param_89: vec3<f32>;
    var phi_4833_: bool;
    var phi_4840_: bool;

    let _e442 = unnamed_1.bakedLight[3i];
    count_2 = vec3<i32>(_e442.xyz);
    phi_4833_ = NO_BAKED_LIGHT;
    if !(NO_BAKED_LIGHT) {
        let _e449 = unnamed_1.bakedLight[0i][2u];
        phi_4833_ = (_e449 < 0.5f);
    }
    let _e452 = phi_4833_;
    phi_4840_ = _e452;
    if !(_e452) {
        let _e455 = count_2[0u];
        phi_4840_ = (_e455 < 1i);
    }
    let _e458 = phi_4840_;
    if _e458 {
        return vec3<f32>(0f, 0f, 0f);
    }
    let _e459 = world_1;
    let _e462 = unnamed_1.bakedLight[1i];
    let _e467 = unnamed_1.bakedLight[2i];
    cell = ((_e459 - _e462.xyz) / _e467.xyz);
    let _e470 = count_2;
    last = vec3<f32>((_e470 - vec3(1i)));
    let _e474 = cell;
    let _e476 = cell;
    let _e477 = last;
    beyond = max(-(_e474), (_e476 - _e477));
    let _e481 = beyond[0u];
    let _e483 = beyond[1u];
    let _e485 = beyond[2u];
    if (max(_e481, max(_e483, _e485)) >= 1f) {
        return vec3<f32>(0f, 0f, 0f);
    }
    let _e489 = cell;
    let _e493 = last;
    at_2 = vec3<i32>(clamp(floor((_e489 + vec3(0.5f))), vec3<f32>(0f, 0f, 0f), _e493));
    let _e499 = unnamed_1.bakedLight[0i][2u];
    columns = (i32(_e499) / 8i);
    let _e503 = at_2[2u];
    let _e505 = count_2[1u];
    let _e508 = at_2[1u];
    let _e511 = count_2[0u];
    let _e514 = at_2[0u];
    index = ((((_e503 * _e505) + _e508) * _e511) + _e514);
    let _e516 = index;
    let _e517 = columns;
    x_1 = ((_e516 - (i32(floor((f32(_e516) / f32(_e517)))) * _e517)) * 8i);
    let _e529 = unnamed_1.bakedLight[1i][3u];
    let _e531 = index;
    let _e532 = columns;
    y_1 = (i32(_e529) + ((_e531 / _e532) * 9i));
    let _e536 = x_1;
    param_81 = (_e536 + 3i);
    let _e538 = y_1;
    param_82 = _e538;
    let _e539 = bakedTexel_u0028_i1_u003b_i1_u003b((&param_81), (&param_82));
    if (_e539.x < 0.5f) {
        return vec3<f32>(1f, 0f, 1f);
    }
    let _e542 = (*n_6);
    across = vec4<f32>(1f, _e542.x, _e542.y, _e542.z);
    let _e547 = x_1;
    param_83 = _e547;
    let _e548 = y_1;
    param_84 = _e548;
    let _e549 = bakedTexel_u0028_i1_u003b_i1_u003b((&param_83), (&param_84));
    let _e550 = across;
    let _e552 = x_1;
    param_85 = (_e552 + 1i);
    let _e554 = y_1;
    param_86 = _e554;
    let _e555 = bakedTexel_u0028_i1_u003b_i1_u003b((&param_85), (&param_86));
    let _e556 = across;
    let _e558 = x_1;
    param_87 = (_e558 + 2i);
    let _e560 = y_1;
    param_88 = _e560;
    let _e561 = bakedTexel_u0028_i1_u003b_i1_u003b((&param_87), (&param_88));
    let _e562 = across;
    light_2 = vec3<f32>(dot(_e549, _e550), dot(_e555, _e556), dot(_e561, _e562));
    let _e565 = light_2;
    let _e569 = unnamed_1.skyLight[1i];
    let _e574 = unnamed.sun[3u];
    param_89 = ((max(_e565, vec3<f32>(0f, 0f, 0f)) * _e569.xyz) * _e574);
    let _e576 = linearToSrgb_u0028_vf3_u003b((&param_89));
    return _e576;
}

fn debugDraw_u0028_() -> i32 {
    let _e420 = surfaceMode[2u];
    return i32(_e420);
}

fn debugPixel_u0028_i1_u003b_vf3_u003b_vf3_u003b_f1_u003b_vf3_u003b_vf3_u003b_vf3_u003b_f1_u003b(view: ptr<function, i32>, base: ptr<function, vec3<f32>>, n_7: ptr<function, vec3<f32>>, roughness: ptr<function, f32>, direct: ptr<function, vec3<f32>>, indirect: ptr<function, vec3<f32>>, reflection: ptr<function, vec3<f32>>, shadow: ptr<function, f32>) -> vec4<f32> {
    var c_3: vec3<f32>;
    var param_90: vec3<f32>;
    var id: u32;
    var param_91: vec3<f32>;
    var param_92: vec3<f32>;
    var param_93: vec3<f32>;
    var param_94: vec3<f32>;

    c_3 = vec3<f32>(0f, 0f, 0f);
    let _e434 = (*view);
    if (_e434 == 1i) {
        let _e436 = (*base);
        param_90 = _e436;
        let _e437 = linearToSrgb_u0028_vf3_u003b((&param_90));
        c_3 = _e437;
    } else {
        let _e438 = (*view);
        if (_e438 == 2i) {
            let _e440 = (*n_7);
            c_3 = clamp(((_e440 * 0.5f) + vec3(0.5f)), vec3(0f), vec3(1f));
        } else {
            let _e447 = (*view);
            if (_e447 == 3i) {
                let _e449 = (*roughness);
                c_3 = vec3(_e449);
            } else {
                let _e451 = (*view);
                if (_e451 == 4i) {
                    let _e453 = world_1;
                    let _e455 = unnamed.camera;
                    c_3 = vec3(clamp((1f - (log2((1f + distance(_e453, _e455.xyz))) / 10.001409f)), 0f, 1f));
                } else {
                    let _e464 = (*view);
                    if (_e464 == 5i) {
                        let _e466 = debugDraw_u0028_();
                        id = ((bitcast<u32>((_e466 + 1i)) * 10368889u) & 16777215u);
                        let _e471 = id;
                        let _e475 = id;
                        let _e480 = id;
                        c_3 = (vec3<f32>(f32((_e471 >> u32(16i))), f32(((_e475 >> u32(8i)) & 255u)), f32((_e480 & 255u))) / vec3(255f));
                    } else {
                        let _e486 = (*view);
                        if (_e486 == 6i) {
                            let _e488 = (*direct);
                            param_91 = _e488;
                            let _e489 = linearToSrgb_u0028_vf3_u003b((&param_91));
                            c_3 = _e489;
                        } else {
                            let _e490 = (*view);
                            if (_e490 == 7i) {
                                let _e492 = (*indirect);
                                param_92 = _e492;
                                let _e493 = linearToSrgb_u0028_vf3_u003b((&param_92));
                                c_3 = _e493;
                            } else {
                                let _e494 = (*view);
                                if (_e494 == 8i) {
                                    let _e496 = (*reflection);
                                    param_93 = _e496;
                                    let _e497 = linearToSrgb_u0028_vf3_u003b((&param_93));
                                    c_3 = _e497;
                                } else {
                                    let _e498 = (*view);
                                    if (_e498 == 9i) {
                                        let _e500 = (*shadow);
                                        c_3 = vec3(_e500);
                                    } else {
                                        let _e502 = (*view);
                                        if (_e502 == 12i) {
                                            let _e504 = (*n_7);
                                            param_94 = _e504;
                                            let _e505 = nearestProbe_u0028_vf3_u003b((&param_94));
                                            c_3 = _e505;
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
    }
    let _e506 = c_3;
    return vec4<f32>(_e506.x, _e506.y, _e506.z, 1f);
}

fn grade_u0028_vf3_u003b_vf2_u003b(c_4: ptr<function, vec3<f32>>, ndc_1: ptr<function, vec2<f32>>) -> vec3<f32> {
    var toe: vec3<f32>;

    let _e424 = unnamed.sun[3u];
    let _e425 = (*c_4);
    (*c_4) = (_e425 * _e424);
    let _e427 = (*c_4);
    toe = max(vec3<f32>(0f, 0f, 0f), (_e427 - vec3(0.68f)));
    let _e431 = (*c_4);
    let _e433 = toe;
    let _e435 = toe;
    (*c_4) = (min(_e431, vec3<f32>(0.68f, 0.68f, 0.68f)) + ((_e433 * 0.34f) / (_e435 + vec3(0.34f))));
    let _e440 = (*c_4);
    (*c_4) = (((_e440 - vec3(0.43f)) * 1.105f) + vec3(0.43f));
    let _e446 = (*c_4);
    let _e449 = (*c_4);
    (*c_4) = mix(vec3(dot(_e446, vec3<f32>(0.24f, 0.67f, 0.09f))), _e449, vec3(1.11f));
    let _e453 = (*c_4)[2u];
    let _e457 = (*c_4);
    (*c_4) = (_e457 + (vec3<f32>(0.012f, 0.021f, 0.046f) * (1f - smoothstep(0f, 0.52f, _e453))));
    let _e459 = (*c_4);
    let _e460 = (*ndc_1);
    let _e461 = (*ndc_1);
    return (_e459 * (1f - (0.105f * dot(_e460, _e461))));
}

fn sky_u0028_vf3_u003b_f1_u003b(dir: ptr<function, vec3<f32>>, light_3: ptr<function, f32>) -> vec3<f32> {
    var up: f32;
    var c_5: vec3<f32>;
    var halo: f32;
    var st: vec2<f32>;
    var cloud: f32;
    var param_95: vec2<f32>;
    var param_96: vec2<f32>;
    var param_97: vec2<f32>;
    var cover: f32;
    var cloudTint: vec3<f32>;

    let _e432 = (*dir)[1u];
    up = max(_e432, 0f);
    let _e435 = unnamed.fog;
    let _e437 = up;
    c_5 = mix(_e435.xyz, vec3<f32>(0.23f, 0.53f, 0.74f), vec3(smoothstep(0f, 0.54f, _e437)));
    let _e441 = c_5;
    let _e442 = up;
    c_5 = mix(_e441, vec3<f32>(0.105f, 0.275f, 0.52f), vec3(smoothstep(0.46f, 1f, _e442)));
    let _e446 = (*light_3);
    halo = pow(_e446, 9f);
    let _e448 = halo;
    let _e450 = c_5;
    c_5 = (_e450 + (vec3<f32>(0.39f, 0.205f, 0.035f) * _e448));
    let _e452 = (*dir);
    let _e454 = up;
    let _e460 = unnamed.camera[3u];
    st = ((_e452.xz * (1.65f / (_e454 + 0.085f))) + vec2<f32>((_e460 * 0.009f), 0f));
    let _e464 = st;
    param_95 = _e464;
    let _e465 = noise2_u0028_vf2_u003b((&param_95));
    let _e467 = st;
    param_96 = (_e467 * 2.15f);
    let _e469 = noise2_u0028_vf2_u003b((&param_96));
    let _e472 = st;
    param_97 = (_e472 * 5.2f);
    let _e474 = noise2_u0028_vf2_u003b((&param_97));
    cloud = (((0.55f * _e465) + (0.29f * _e469)) + (0.16f * _e474));
    let _e477 = cloud;
    let _e479 = up;
    cover = (smoothstep(0.48f, 0.72f, _e477) * smoothstep(0.015f, 0.19f, _e479));
    let _e482 = cloud;
    cloudTint = mix(vec3<f32>(1f, 0.904f, 0.766f), vec3<f32>(0.606f, 0.655f, 0.733f), vec3(smoothstep(0.54f, 0.75f, _e482)));
    let _e486 = c_5;
    let _e487 = cloudTint;
    let _e488 = halo;
    let _e491 = cover;
    c_5 = mix(_e486, (_e487 + (vec3<f32>(0.28f, 0.152f, 0.025f) * _e488)), vec3((_e491 * 0.85f)));
    let _e495 = (*light_3);
    let _e498 = (*light_3);
    let _e503 = c_5;
    c_5 = (_e503 + (vec3<f32>(1f, 0.725f, 0.386f) * ((pow(_e495, 74f) * 0.55f) + (0.62f * pow(_e498, 580f)))));
    let _e505 = c_5;
    let _e506 = (*light_3);
    return (_e505 + (vec3<f32>(2f, 2f, 2f) * smoothstep(0.99965f, 0.99978f, _e506)));
}

fn softEdge_u0028_() -> f32 {
    var reach_1: f32;
    var ndc_2: vec2<f32>;
    var uv_4: vec2<f32>;
    var d_15: f32;
    var hit_1: vec4<f32>;
    var behind: vec3<f32>;
    var gap_2: f32;
    var local_27: f32;

    let _e428 = screenPosition[3u];
    reach_1 = _e428;
    let _e429 = reach_1;
    if (_e429 <= 0f) {
        return 1f;
    }
    let _e431 = screenPosition;
    let _e434 = screenPosition[2u];
    ndc_2 = (_e431.xy / vec2(_e434));
    let _e437 = ndc_2;
    uv_4 = ((_e437 * 0.5f) + vec2(0.5f));
    let _e442 = uv_4[1u];
    uv_4[1u] = (1f - _e442);
    let _e445 = uv_4;
    let _e446 = textureSampleLevel(sceneDepthTexture, sceneDepthSampler, _e445, 0f);
    d_15 = _e446.x;
    let _e448 = d_15;
    if (_e448 >= 0.9999998f) {
        return 1f;
    }
    let _e451 = unnamed_1.cameraInverse;
    let _e452 = ndc_2;
    let _e453 = d_15;
    hit_1 = (_e451 * vec4<f32>(_e452.x, _e452.y, _e453, 1f));
    let _e459 = hit_1[3u];
    let _e460 = hit_1;
    let _e463 = (_e460.xyz / vec3(_e459));
    hit_1[0u] = _e463.x;
    hit_1[1u] = _e463.y;
    hit_1[2u] = _e463.z;
    let _e470 = hit_1;
    let _e472 = world_1;
    behind = (_e470.xyz - _e472);
    let _e474 = behind;
    let _e475 = world_1;
    let _e477 = unnamed.camera;
    if (dot(_e474, (_e475 - _e477.xyz)) > 0f) {
        let _e482 = behind;
        local_27 = length(_e482);
    } else {
        local_27 = 0f;
    }
    let _e484 = local_27;
    gap_2 = _e484;
    let _e485 = reach_1;
    let _e486 = gap_2;
    return smoothstep(0f, _e485, _e486);
}

fn debugView_u0028_() -> i32 {
    if NO_DEBUG_VIEWS {
        return 0i;
    }
    let _e420 = surfaceMode[3u];
    return i32(_e420);
}

fn applyHaze_u0028_vf3_u003b(c_6: ptr<function, vec3<f32>>) -> vec3<f32> {
    var path: vec3<f32>;
    var dist: f32;
    var light_4: f32;
    var air: f32;
    var airColor: vec3<f32>;
    var param_98: f32;
    var param_99: f32;
    var param_100: vec3<f32>;

    let _e430 = unnamed.fog[3u];
    if (_e430 <= 0f) {
        let _e432 = (*c_6);
        return _e432;
    }
    let _e433 = world_1;
    let _e435 = unnamed.camera;
    path = (_e433 - _e435.xyz);
    let _e438 = path;
    dist = length(_e438);
    let _e440 = path;
    let _e441 = dist;
    let _e446 = unnamed.sun;
    light_4 = max(0f, dot((_e440 / vec3(max(_e441, 0.001f))), _e446.xyz));
    let _e452 = unnamed.fog[3u];
    let _e454 = dist;
    let _e459 = world_1[1u];
    air = (1f - exp(((-(_e452) * max(0f, (_e454 - 3f))) * (0.86f + (0.14f * clamp((1f - (_e459 * 0.05f)), 0f, 1f))))));
    let _e468 = light_4;
    param_98 = _e468;
    let _e469 = hazeColor_u0028_f1_u003b((&param_98));
    let _e470 = light_4;
    param_99 = _e470;
    let _e471 = hazeGlow_u0028_f1_u003b((&param_99));
    airColor = (_e469 + _e471);
    let _e473 = (*c_6);
    let _e474 = airColor;
    param_100 = _e474;
    let _e475 = srgbToLinear_u0028_vf3_u003b((&param_100));
    let _e476 = air;
    return mix(_e473, _e475, vec3(_e476));
}

fn rainHeight_u0028_vi2_u003b_i1_u003b(at_3: ptr<function, vec2<i32>>, layer_2: ptr<function, i32>) -> f32 {
    var side_1: i32;

    let _e425 = unnamed_1.rainMap[2i][1u];
    side_1 = i32(_e425);
    let _e427 = side_1;
    let _e429 = (*at_3);
    (*at_3) = (_e429 & vec2((_e427 - 1i)));
    let _e432 = (*layer_2);
    let _e433 = side_1;
    let _e439 = (*at_3)[0u];
    let _e444 = (*at_3)[1u];
    let _e446 = textureLoad(localLightDataTexture, vec2<i32>(((256i + (_e432 * (_e433 >> u32(2i)))) + (_e439 >> u32(2i))), _e444), 0i);
    let _e448 = (*at_3)[0u];
    let _e449 = (_e448 & 3i);
    return select(select(select(_e446[0i], _e446[1i], (1i == _e449)), _e446[2i], (2i == _e449)), _e446[3i], (3i == _e449));
}

fn mapCover_u0028_vf3_u003b_vf3_u003b_i1_u003b(p_9: ptr<function, vec3<f32>>, n_8: ptr<function, vec3<f32>>, layer_3: ptr<function, i32>) -> f32 {
    var local_28: f32;
    var window: vec4<f32>;
    var at_4: vec2<f32>;
    var height: f32;
    var first: vec2<f32>;
    var inside: vec2<f32>;
    var texel_2: vec2<i32>;
    var f_3: vec2<f32>;
    var above: vec4<f32>;
    var param_101: vec2<i32>;
    var param_102: i32;
    var param_103: vec2<i32>;
    var param_104: i32;
    var param_105: vec2<i32>;
    var param_106: i32;
    var param_107: vec2<i32>;
    var param_108: i32;
    var covered: vec4<f32>;
    var phi_3166_: bool;

    let _e440 = (*layer_3);
    if (_e440 == 0i) {
        let _e445 = unnamed_1.rainMap[2i][2u];
        local_28 = _e445;
    } else {
        let _e449 = unnamed_1.rainMap[2i][3u];
        local_28 = _e449;
    }
    let _e450 = local_28;
    if (_e450 < 0.5f) {
        return 0f;
    }
    let _e452 = (*layer_3);
    let _e455 = unnamed_1.rainMap[_e452];
    window = _e455;
    let _e456 = (*p_9);
    let _e458 = window;
    let _e461 = (*p_9)[1u];
    let _e467 = unnamed_1.rainMap[2i][0u];
    let _e470 = (*n_8);
    at_4 = ((((_e456.xz + (_e458.zw * _e461)) / vec2(_e467)) + (_e470.xz * 1.5f)) - vec2(0.5f));
    let _e477 = (*p_9)[1u];
    let _e481 = unnamed_1.rainMap[2i][0u];
    let _e484 = (*n_8)[1u];
    height = (_e477 + ((1.5f * _e481) * _e484));
    let _e487 = at_4;
    first = floor(_e487);
    let _e489 = first;
    let _e490 = window;
    inside = (_e489 - _e490.xy);
    let _e493 = inside;
    let _e495 = any((_e493 < vec2<f32>(0f, 0f)));
    phi_3166_ = _e495;
    if !(_e495) {
        let _e497 = inside;
        let _e501 = unnamed_1.rainMap[2i][1u];
        phi_3166_ = any((_e497 >= vec2((_e501 - 1f))));
    }
    let _e507 = phi_3166_;
    if _e507 {
        return 0f;
    }
    let _e508 = first;
    texel_2 = vec2<i32>(_e508);
    let _e510 = at_4;
    let _e511 = first;
    f_3 = (_e510 - _e511);
    let _e513 = texel_2;
    param_101 = _e513;
    let _e514 = (*layer_3);
    param_102 = _e514;
    let _e515 = rainHeight_u0028_vi2_u003b_i1_u003b((&param_101), (&param_102));
    let _e516 = texel_2;
    param_103 = (_e516 + vec2<i32>(1i, 0i));
    let _e518 = (*layer_3);
    param_104 = _e518;
    let _e519 = rainHeight_u0028_vi2_u003b_i1_u003b((&param_103), (&param_104));
    let _e520 = texel_2;
    param_105 = (_e520 + vec2<i32>(0i, 1i));
    let _e522 = (*layer_3);
    param_106 = _e522;
    let _e523 = rainHeight_u0028_vi2_u003b_i1_u003b((&param_105), (&param_106));
    let _e524 = texel_2;
    param_107 = (_e524 + vec2<i32>(1i, 1i));
    let _e526 = (*layer_3);
    param_108 = _e526;
    let _e527 = rainHeight_u0028_vi2_u003b_i1_u003b((&param_107), (&param_108));
    above = vec4<f32>(_e515, _e519, _e523, _e527);
    let _e529 = above;
    let _e530 = height;
    covered = select(vec4<f32>(0f, 0f, 0f, 0f), vec4<f32>(1f, 1f, 1f, 1f), (_e529 > vec4(_e530)));
    let _e535 = covered[0u];
    let _e537 = covered[1u];
    let _e539 = f_3[0u];
    let _e542 = covered[2u];
    let _e544 = covered[3u];
    let _e546 = f_3[0u];
    let _e549 = f_3[1u];
    return mix(mix(_e535, _e537, _e539), mix(_e542, _e544, _e546), _e549);
}

fn shelterCover_u0028_vf3_u003b(p_10: ptr<function, vec3<f32>>) -> f32 {
    var count_3: i32;
    var slant: vec2<f32>;
    var cover_1: f32;
    var i_2: i32;
    var lo_1: vec3<f32>;
    var hi_1: vec3<f32>;
    var h: f32;
    var q_14: vec2<f32>;
    var inside_1: f32;
    var edge_1: f32;

    let _e433 = unnamed_1.weatherData[1i][3u];
    count_3 = i32(_e433);
    let _e437 = unnamed_1.weatherData[2i];
    let _e442 = unnamed_1.weatherData[3i][3u];
    slant = (_e437.xy / vec2(max(_e442, 0.001f)));
    cover_1 = 0f;
    i_2 = 0i;
    loop {
        let _e446 = i_2;
        if (_e446 < 8i) {
            let _e448 = i_2;
            let _e449 = count_3;
            if (_e448 >= _e449) {
                break;
            }
            let _e451 = i_2;
            let _e456 = unnamed_1.weatherData[(4i + (2i * _e451))];
            lo_1 = _e456.xyz;
            let _e458 = i_2;
            let _e463 = unnamed_1.weatherData[(5i + (2i * _e458))];
            hi_1 = _e463.xyz;
            let _e466 = lo_1[1u];
            let _e468 = (*p_10)[1u];
            h = (_e466 - _e468);
            let _e470 = h;
            if (_e470 < 0f) {
                continue;
            }
            let _e472 = (*p_10);
            let _e474 = slant;
            let _e475 = h;
            q_14 = (_e472.xz - (_e474 * _e475));
            let _e479 = q_14[0u];
            let _e481 = lo_1[0u];
            let _e484 = hi_1[0u];
            let _e486 = q_14[0u];
            let _e490 = q_14[1u];
            let _e492 = lo_1[2u];
            let _e495 = hi_1[2u];
            let _e497 = q_14[1u];
            inside_1 = min(min((_e479 - _e481), (_e484 - _e486)), min((_e490 - _e492), (_e495 - _e497)));
            let _e501 = h;
            edge_1 = (0.08f + (0.03f * _e501));
            let _e504 = cover_1;
            let _e505 = edge_1;
            let _e507 = edge_1;
            let _e508 = inside_1;
            cover_1 = max(_e504, smoothstep(-(_e505), _e507, _e508));
            continue;
        } else {
            break;
        }
        continuing {
            let _e511 = i_2;
            i_2 = (_e511 + 1i);
        }
    }
    let _e513 = cover_1;
    return _e513;
}

fn lightningLight_u0028_vf3_u003b_f1_u003b_f1_u003b_vf3_u003b(base_1: ptr<function, vec3<f32>>, metallic: ptr<function, f32>, ao: ptr<function, f32>, n_9: ptr<function, vec3<f32>>) -> vec3<f32> {
    var flash: f32;
    var cover_2: f32;
    var param_109: vec3<f32>;
    var param_110: vec3<f32>;
    var param_111: vec3<f32>;
    var param_112: vec3<f32>;
    var param_113: vec3<f32>;
    var param_114: i32;
    var open: f32;

    let _e435 = unnamed_1.weatherData[1i][2u];
    flash = _e435;
    let _e436 = flash;
    if (NO_WEATHER || (_e436 <= 0f)) {
        return vec3<f32>(0f, 0f, 0f);
    }
    let _e439 = world_1;
    param_109 = _e439;
    let _e440 = shelterCover_u0028_vf3_u003b((&param_109));
    let _e441 = surfaceNormal_1;
    param_110 = _e441;
    param_111 = vec3<f32>(0f, 1f, 0f);
    let _e442 = unitOr_u0028_vf3_u003b_vf3_u003b((&param_110), (&param_111));
    let _e443 = world_1;
    param_112 = _e443;
    param_113 = _e442;
    param_114 = 0i;
    let _e444 = mapCover_u0028_vf3_u003b_vf3_u003b_i1_u003b((&param_112), (&param_113), (&param_114));
    cover_2 = max(_e440, _e444);
    let _e446 = cover_2;
    open = (1f - (0.75f * _e446));
    let _e449 = flash;
    let _e450 = open;
    let _e454 = unnamed_1.weatherData[3i];
    let _e457 = (*base_1);
    let _e459 = (*metallic);
    let _e462 = (*ao);
    let _e465 = (*n_9)[1u];
    return (((((_e454.xyz * (_e449 * _e450)) * _e457) * (1f - _e459)) * _e462) * (0.35f + (0.65f * max(_e465, 0f))));
}

fn innerTile_u0028_vf2_u003b_f1_u003b(uv_5: ptr<function, vec2<f32>>, pitch: ptr<function, f32>) -> vec2<f32> {
    let _e421 = (*uv_5);
    let _e422 = (*pitch);
    let _e427 = (*pitch);
    return ((vec2(1f) + (_e421 * (_e422 - 2f))) / vec2(_e427));
}

fn pointFace_u0028_vf3_u003b(ray: ptr<function, vec3<f32>>) -> i32 {
    var a_3: vec3<f32>;
    var phi_3893_: bool;

    let _e421 = (*ray);
    a_3 = abs(_e421);
    let _e424 = a_3[0u];
    let _e426 = a_3[1u];
    let _e427 = (_e424 >= _e426);
    phi_3893_ = _e427;
    if _e427 {
        let _e429 = a_3[0u];
        let _e431 = a_3[2u];
        phi_3893_ = (_e429 >= _e431);
    }
    let _e434 = phi_3893_;
    if _e434 {
        let _e436 = (*ray)[0u];
        return select(1i, 0i, (_e436 >= 0f));
    }
    let _e440 = a_3[1u];
    let _e442 = a_3[2u];
    if (_e440 >= _e442) {
        let _e445 = (*ray)[1u];
        return select(3i, 2i, (_e445 >= 0f));
    }
    let _e449 = (*ray)[2u];
    return select(5i, 4i, (_e449 >= 0f));
}

fn cubeFace_u0028_vf3_u003b_f1_u003b(d_16: ptr<function, vec3<f32>>, pitch_1: ptr<function, f32>) -> vec2<f32> {
    var face: i32;
    var param_115: vec3<f32>;
    var st_1: vec2<f32>;
    var local_29: f32;
    var local_30: f32;
    var local_31: f32;
    var param_116: vec2<f32>;
    var param_117: f32;

    let _e429 = (*d_16);
    param_115 = _e429;
    let _e430 = pointFace_u0028_vf3_u003b((&param_115));
    face = _e430;
    let _e431 = face;
    if (_e431 < 2i) {
        let _e433 = face;
        if (_e433 == 0i) {
            let _e436 = (*d_16)[2u];
            local_29 = -(_e436);
        } else {
            let _e439 = (*d_16)[2u];
            local_29 = _e439;
        }
        let _e440 = local_29;
        let _e442 = (*d_16)[1u];
        let _e446 = (*d_16)[0u];
        st_1 = (vec2<f32>(_e440, -(_e442)) / vec2(abs(_e446)));
    } else {
        let _e450 = face;
        if (_e450 < 4i) {
            let _e453 = (*d_16)[0u];
            let _e454 = face;
            if (_e454 == 2i) {
                let _e457 = (*d_16)[2u];
                local_30 = _e457;
            } else {
                let _e459 = (*d_16)[2u];
                local_30 = -(_e459);
            }
            let _e461 = local_30;
            let _e464 = (*d_16)[1u];
            st_1 = (vec2<f32>(_e453, _e461) / vec2(abs(_e464)));
        } else {
            let _e468 = face;
            if (_e468 == 4i) {
                let _e471 = (*d_16)[0u];
                local_31 = _e471;
            } else {
                let _e473 = (*d_16)[0u];
                local_31 = -(_e473);
            }
            let _e475 = local_31;
            let _e477 = (*d_16)[1u];
            let _e481 = (*d_16)[2u];
            st_1 = (vec2<f32>(_e475, -(_e477)) / vec2(abs(_e481)));
        }
    }
    let _e485 = face;
    let _e488 = st_1;
    param_116 = ((_e488 * 0.5f) + vec2(0.5f));
    let _e492 = (*pitch_1);
    param_117 = _e492;
    let _e493 = innerTile_u0028_vf2_u003b_f1_u003b((&param_116), (&param_117));
    return (vec2<f32>(f32(_e485), 0f) + _e493);
}

fn environmentFace_u0028_vf3_u003b_f1_u003b(direction: ptr<function, vec3<f32>>, pitch_2: ptr<function, f32>) -> vec2<f32> {
    var c_7: f32;
    var s: f32;
    var param_118: vec3<f32>;
    var param_119: f32;

    let _e428 = unnamed_1.localLights[0i][2u];
    c_7 = _e428;
    let _e432 = unnamed_1.localLights[0i][3u];
    s = _e432;
    let _e433 = c_7;
    let _e435 = (*direction)[0u];
    let _e437 = s;
    let _e439 = (*direction)[2u];
    let _e443 = (*direction)[1u];
    let _e444 = s;
    let _e446 = (*direction)[0u];
    let _e448 = c_7;
    let _e450 = (*direction)[2u];
    param_118 = vec3<f32>(((_e433 * _e435) - (_e437 * _e439)), _e443, ((_e444 * _e446) + (_e448 * _e450)));
    let _e454 = (*pitch_2);
    param_119 = _e454;
    let _e455 = cubeFace_u0028_vf3_u003b_f1_u003b((&param_118), (&param_119));
    return _e455;
}

fn layerDiffuse_u0028_vf2_u003b_f1_u003b_vf2_u003b(face_1: ptr<function, vec2<f32>>, layer_4: ptr<function, f32>, grid: ptr<function, vec2<f32>>) -> vec3<f32> {
    let _e422 = (*face_1);
    let _e423 = (*layer_4);
    let _e428 = (*grid);
    let _e430 = textureSampleLevel(environmentMapTexture, environmentMapSampler, ((_e422 + vec2<f32>(0f, (6f + (8f * _e423)))) / _e428), 0f);
    return _e430.xyz;
}

fn layerSpecular_u0028_vf2_u003b_f1_u003b_f1_u003b_vf2_u003b(face_2: ptr<function, vec2<f32>>, layer_5: ptr<function, f32>, roughness_1: ptr<function, f32>, grid_1: ptr<function, vec2<f32>>) -> vec3<f32> {
    var row: f32;
    var lo_2: vec2<f32>;
    var hi_2: vec2<f32>;

    let _e426 = (*roughness_1);
    row = (_e426 * 5f);
    let _e428 = (*face_2);
    let _e429 = row;
    let _e431 = (*layer_5);
    lo_2 = (_e428 + vec2<f32>(0f, (floor(_e429) + (8f * _e431))));
    let _e436 = (*face_2);
    let _e437 = row;
    let _e439 = (*layer_5);
    hi_2 = (_e436 + vec2<f32>(0f, (ceil(_e437) + (8f * _e439))));
    let _e444 = lo_2;
    let _e445 = (*grid_1);
    let _e447 = textureSampleLevel(environmentMapTexture, environmentMapSampler, (_e444 / _e445), 0f);
    let _e449 = hi_2;
    let _e450 = (*grid_1);
    let _e452 = textureSampleLevel(environmentMapTexture, environmentMapSampler, (_e449 / _e450), 0f);
    let _e454 = row;
    return mix(_e447.xyz, _e452.xyz, vec3(fract(_e454)));
}

fn probeDirection_u0028_i1_u003b_vf3_u003b_vf3_u003b(i_3: ptr<function, i32>, p_11: ptr<function, vec3<f32>>, r: ptr<function, vec3<f32>>) -> vec3<f32> {
    var center_1: vec3<f32>;
    var extents: vec3<f32>;
    var low: vec3<f32>;
    var high: vec3<f32>;
    var t_2: f32;
    var axis: i32;
    var local_32: vec3<f32>;

    let _e429 = (*i_3);
    let _e434 = unnamed_1.reflectionData[(4i + (2i * _e429))];
    center_1 = _e434.xyz;
    let _e436 = (*i_3);
    let _e441 = unnamed_1.reflectionData[(5i + (2i * _e436))];
    extents = _e441.xyz;
    let _e443 = center_1;
    let _e444 = extents;
    let _e446 = (*p_11);
    low = ((_e443 - _e444) - _e446);
    let _e448 = center_1;
    let _e449 = extents;
    let _e451 = (*p_11);
    high = ((_e448 + _e449) - _e451);
    t_2 = 1000000000000000000000000000000f;
    axis = 0i;
    loop {
        let _e453 = axis;
        if (_e453 < 3i) {
            let _e455 = axis;
            let _e457 = (*r)[_e455];
            if (abs(_e457) >= 0.000001f) {
                let _e460 = t_2;
                let _e461 = axis;
                let _e463 = low[_e461];
                let _e464 = axis;
                let _e466 = (*r)[_e464];
                let _e468 = axis;
                let _e470 = high[_e468];
                let _e471 = axis;
                let _e473 = (*r)[_e471];
                t_2 = min(_e460, max((_e463 / _e466), (_e470 / _e473)));
            }
            continue;
        } else {
            break;
        }
        continuing {
            let _e477 = axis;
            axis = (_e477 + 1i);
        }
    }
    let _e479 = t_2;
    if (_e479 < 100000000000000000000000000000f) {
        let _e481 = (*p_11);
        let _e482 = (*r);
        let _e483 = t_2;
        let _e487 = center_1;
        local_32 = ((_e481 + (_e482 * max(_e483, 0f))) - _e487);
    } else {
        let _e489 = (*r);
        local_32 = _e489;
    }
    let _e490 = local_32;
    return _e490;
}

fn probeWeight_u0028_i1_u003b_vf3_u003b(i_4: ptr<function, i32>, p_12: ptr<function, vec3<f32>>) -> f32 {
    var shape: vec4<f32>;
    var size_2: vec4<f32>;
    var inside_2: vec3<f32>;
    var margin: f32;
    var local_33: f32;

    let _e426 = (*i_4);
    let _e431 = unnamed_1.reflectionData[(4i + (2i * _e426))];
    shape = _e431;
    let _e432 = (*i_4);
    let _e437 = unnamed_1.reflectionData[(5i + (2i * _e432))];
    size_2 = _e437;
    let _e438 = size_2;
    let _e440 = (*p_12);
    let _e441 = shape;
    inside_2 = (_e438.xyz - abs((_e440 - _e441.xyz)));
    let _e447 = inside_2[0u];
    let _e449 = inside_2[1u];
    let _e451 = inside_2[2u];
    margin = min(_e447, min(_e449, _e451));
    let _e454 = margin;
    if (_e454 <= 0f) {
        return 0f;
    }
    let _e457 = shape[3u];
    if (_e457 > 0f) {
        let _e459 = margin;
        let _e461 = shape[3u];
        local_33 = min((_e459 / _e461), 1f);
    } else {
        local_33 = 1f;
    }
    let _e464 = local_33;
    return _e464;
}

fn octahedral_u0028_vf3_u003b(d_17: ptr<function, vec3<f32>>) -> vec2<f32> {
    var a_4: vec3<f32>;
    var p_13: vec2<f32>;

    let _e422 = (*d_17);
    a_4 = abs(_e422);
    let _e424 = (*d_17);
    let _e427 = a_4[0u];
    let _e429 = a_4[1u];
    let _e432 = a_4[2u];
    p_13 = (_e424.xy / vec2(((_e427 + _e429) + _e432)));
    let _e437 = (*d_17)[2u];
    if (_e437 < 0f) {
        let _e439 = p_13;
        let _e445 = p_13[0u];
        let _e449 = p_13[1u];
        p_13 = ((vec2(1f) - abs(_e439.yx)) * vec2<f32>(select(-1f, 1f, (_e445 >= 0f)), select(-1f, 1f, (_e449 >= 0f))));
    }
    let _e454 = p_13;
    return ((_e454 * 0.5f) + vec2(0.5f));
}

fn probeLight_u0028_vf3_u003b_vf3_u003b(n_10: ptr<function, vec3<f32>>, v_4: ptr<function, vec3<f32>>) -> vec4<f32> {
    var count_4: vec3<i32>;
    var spacing: vec3<f32>;
    var last_1: vec3<f32>;
    var cell_1: vec3<f32>;
    var beyond_1: vec3<f32>;
    var inside_3: f32;
    var nearest: f32;
    var from_: vec3<f32>;
    var low_1: vec3<i32>;
    var part: vec3<f32>;
    var columns_1: i32;
    var across_1: vec4<f32>;
    var light_5: vec3<f32>;
    var total: f32;
    var i_5: i32;
    var corner_1: vec3<i32>;
    var share_1: vec3<f32>;
    var weight_1: f32;
    var at_5: vec3<i32>;
    var index_1: i32;
    var x_2: i32;
    var y_2: i32;
    var probe: vec3<f32>;
    var facing: f32;
    var param_120: vec3<f32>;
    var param_121: vec3<f32>;
    var away_1: vec3<f32>;
    var range_2: f32;
    var tile: vec2<f32>;
    var param_122: vec3<f32>;
    var param_123: vec3<f32>;
    var param_124: vec3<f32>;
    var moments: vec2<f32>;
    var variance: f32;
    var past: f32;
    var seen: f32;
    var param_125: i32;
    var param_126: i32;
    var param_127: i32;
    var param_128: i32;
    var param_129: i32;
    var param_130: i32;
    var param_131: i32;
    var param_132: i32;

    let _e467 = unnamed_1.bakedLight[3i];
    count_4 = vec3<i32>(_e467.xyz);
    let _e471 = count_4[0u];
    if (_e471 < 1i) {
        return vec4<f32>(0f, 0f, 0f, 0f);
    }
    let _e475 = unnamed_1.bakedLight[2i];
    spacing = _e475.xyz;
    let _e477 = count_4;
    last_1 = vec3<f32>((_e477 - vec3(1i)));
    let _e481 = world_1;
    let _e484 = unnamed_1.bakedLight[1i];
    let _e487 = spacing;
    cell_1 = ((_e481 - _e484.xyz) / _e487);
    let _e489 = cell_1;
    let _e491 = cell_1;
    let _e492 = last_1;
    beyond_1 = max(max(-(_e489), (_e491 - _e492)), vec3<f32>(0f, 0f, 0f));
    let _e497 = beyond_1[0u];
    let _e499 = beyond_1[1u];
    let _e501 = beyond_1[2u];
    inside_3 = min((2f - (2f * max(_e497, max(_e499, _e501)))), 1f);
    let _e507 = inside_3;
    if (_e507 <= 0f) {
        return vec4<f32>(0f, 0f, 0f, 0f);
    }
    let _e510 = spacing[0u];
    let _e512 = spacing[1u];
    let _e514 = spacing[2u];
    nearest = min(_e510, min(_e512, _e514));
    let _e517 = world_1;
    let _e518 = (*n_10);
    let _e520 = (*v_4);
    let _e524 = nearest;
    from_ = (_e517 + ((((_e518 * 0.6f) + (_e520 * 0.4f)) * 0.25f) * _e524));
    let _e527 = cell_1;
    let _e529 = last_1;
    low_1 = vec3<i32>(clamp(floor(_e527), vec3<f32>(0f, 0f, 0f), _e529));
    let _e532 = cell_1;
    let _e533 = low_1;
    part = clamp((_e532 - vec3<f32>(_e533)), vec3<f32>(0f, 0f, 0f), vec3<f32>(1f, 1f, 1f));
    let _e540 = unnamed_1.bakedLight[0i][2u];
    columns_1 = (i32(_e540) / 8i);
    let _e543 = (*n_10);
    across_1 = vec4<f32>(1f, _e543.x, _e543.y, _e543.z);
    light_5 = vec3<f32>(0f, 0f, 0f);
    total = 0f;
    i_5 = 0i;
    loop {
        let _e548 = i_5;
        if (_e548 < 8i) {
            let _e550 = i_5;
            let _e552 = i_5;
            let _e556 = i_5;
            corner_1 = vec3<i32>((_e550 & 1i), ((_e552 >> u32(1i)) & 1i), (_e556 >> u32(2i)));
            let _e560 = part;
            let _e563 = part;
            let _e564 = corner_1;
            share_1 = mix((vec3(1f) - _e560), _e563, vec3<f32>(_e564));
            let _e568 = share_1[0u];
            let _e570 = share_1[1u];
            let _e573 = share_1[2u];
            weight_1 = ((_e568 * _e570) * _e573);
            let _e575 = weight_1;
            if (_e575 < 0.0001f) {
                continue;
            }
            let _e577 = low_1;
            let _e578 = corner_1;
            let _e580 = count_4;
            at_5 = min((_e577 + _e578), (_e580 - vec3(1i)));
            let _e585 = at_5[2u];
            let _e587 = count_4[1u];
            let _e590 = at_5[1u];
            let _e593 = count_4[0u];
            let _e596 = at_5[0u];
            index_1 = ((((_e585 * _e587) + _e590) * _e593) + _e596);
            let _e598 = index_1;
            let _e599 = columns_1;
            x_2 = ((_e598 - (i32(floor((f32(_e598) / f32(_e599)))) * _e599)) * 8i);
            let _e611 = unnamed_1.bakedLight[1i][3u];
            let _e613 = index_1;
            let _e614 = columns_1;
            y_2 = (i32(_e611) + ((_e613 / _e614) * 9i));
            let _e620 = unnamed_1.bakedLight[1i];
            let _e622 = at_5;
            let _e624 = spacing;
            probe = (_e620.xyz + (vec3<f32>(_e622) * _e624));
            let _e627 = probe;
            let _e628 = world_1;
            param_120 = (_e627 - _e628);
            let _e630 = (*n_10);
            param_121 = _e630;
            let _e631 = unitOr_u0028_vf3_u003b_vf3_u003b((&param_120), (&param_121));
            let _e632 = (*n_10);
            facing = ((0.5f * dot(_e631, _e632)) + 0.5f);
            let _e636 = facing;
            let _e637 = facing;
            let _e640 = weight_1;
            weight_1 = (_e640 * ((_e636 * _e637) + 0.05f));
            let _e642 = from_;
            let _e643 = probe;
            away_1 = (_e642 - _e643);
            let _e645 = away_1;
            range_2 = length(_e645);
            let _e647 = x_2;
            let _e649 = y_2;
            let _e655 = away_1;
            param_122 = _e655;
            let _e656 = (*n_10);
            param_123 = _e656;
            let _e657 = unitOr_u0028_vf3_u003b_vf3_u003b((&param_122), (&param_123));
            param_124 = _e657;
            let _e658 = octahedral_u0028_vf3_u003b((&param_124));
            tile = ((vec2<f32>(f32(_e647), f32((_e649 + 1i))) + vec2(1f)) + (_e658 * 6f));
            let _e663 = unnamed_1.bakedLight[0i];
            let _e665 = tile;
            let _e667 = textureDimensions(environmentMapTexture, 0i);
            let _e671 = textureSampleLevel(environmentMapTexture, environmentMapSampler, ((_e663.xy + _e665) / vec2<f32>(vec2<i32>(_e667))), 0f);
            moments = _e671.xy;
            let _e673 = range_2;
            let _e675 = moments[0u];
            if (_e673 > _e675) {
                let _e678 = moments[1u];
                let _e680 = moments[0u];
                let _e682 = moments[0u];
                variance = abs((_e678 - (_e680 * _e682)));
                let _e686 = range_2;
                let _e688 = moments[0u];
                past = (_e686 - _e688);
                let _e690 = variance;
                let _e691 = variance;
                let _e692 = past;
                let _e693 = past;
                seen = (_e690 / max((_e691 + (_e692 * _e693)), 0.00000001f));
                let _e698 = seen;
                let _e699 = seen;
                let _e701 = seen;
                let _e704 = weight_1;
                weight_1 = (_e704 * max(((_e698 * _e699) * _e701), 0.0001f));
            }
            let _e706 = x_2;
            param_125 = (_e706 + 3i);
            let _e708 = y_2;
            param_126 = _e708;
            let _e709 = bakedTexel_u0028_i1_u003b_i1_u003b((&param_125), (&param_126));
            if (_e709.x < 0.5f) {
                let _e712 = weight_1;
                weight_1 = (_e712 * 0.001f);
            }
            let _e714 = weight_1;
            let _e715 = x_2;
            param_127 = _e715;
            let _e716 = y_2;
            param_128 = _e716;
            let _e717 = bakedTexel_u0028_i1_u003b_i1_u003b((&param_127), (&param_128));
            let _e718 = across_1;
            let _e720 = x_2;
            param_129 = (_e720 + 1i);
            let _e722 = y_2;
            param_130 = _e722;
            let _e723 = bakedTexel_u0028_i1_u003b_i1_u003b((&param_129), (&param_130));
            let _e724 = across_1;
            let _e726 = x_2;
            param_131 = (_e726 + 2i);
            let _e728 = y_2;
            param_132 = _e728;
            let _e729 = bakedTexel_u0028_i1_u003b_i1_u003b((&param_131), (&param_132));
            let _e730 = across_1;
            let _e735 = light_5;
            light_5 = (_e735 + (max(vec3<f32>(dot(_e717, _e718), dot(_e723, _e724), dot(_e729, _e730)), vec3<f32>(0f, 0f, 0f)) * _e714));
            let _e737 = weight_1;
            let _e738 = total;
            total = (_e738 + _e737);
            continue;
        } else {
            break;
        }
        continuing {
            let _e740 = i_5;
            i_5 = (_e740 + 1i);
        }
    }
    let _e742 = light_5;
    let _e743 = total;
    let _e746 = (_e742 / vec3(max(_e743, 0.000000000001f)));
    let _e747 = inside_3;
    return vec4<f32>(_e746.x, _e746.y, _e746.z, _e747);
}

fn lightmapLight_u0028_vf3_u003b(n_11: ptr<function, vec3<f32>>) -> vec3<f32> {
    var chart: i32;
    var width: i32;
    var place: vec4<f32>;
    var param_133: i32;
    var param_134: i32;
    var at_6: vec2<f32>;
    var size_3: vec2<f32>;
    var light_6: vec3<f32>;
    var from_1: vec3<f32>;
    var flatLight: f32;
    var param_135: vec3<f32>;
    var param_136: vec3<f32>;

    let _e433 = lightmapCoord_1[2u];
    chart = i32((_e433 + 0.5f));
    let _e439 = unnamed_1.bakedLight[0i][2u];
    width = i32(_e439);
    let _e441 = chart;
    let _e442 = width;
    let _e453 = unnamed_1.bakedLight[2i][3u];
    let _e455 = chart;
    let _e456 = width;
    param_133 = (_e441 - (i32(floor((f32(_e441) / f32(_e442)))) * _e442));
    param_134 = (i32(_e453) + (_e455 / _e456));
    let _e459 = bakedTexel_u0028_i1_u003b_i1_u003b((&param_133), (&param_134));
    place = _e459;
    let _e462 = unnamed_1.bakedLight[0i];
    let _e464 = place;
    let _e469 = lightmapCoord_1;
    let _e472 = place;
    at_6 = (((_e462.xy + _e464.xy) + vec2(0.5f)) + (clamp(_e469.xy, vec2<f32>(0f, 0f), vec2<f32>(1f, 1f)) * (_e472.zw - vec2(1f))));
    let _e478 = textureDimensions(environmentMapTexture, 0i);
    size_3 = vec2<f32>(vec2<i32>(_e478));
    let _e481 = at_6;
    let _e482 = size_3;
    let _e484 = textureSampleLevel(environmentMapTexture, environmentMapSampler, (_e481 / _e482), 0f);
    light_6 = _e484.xyz;
    let _e486 = at_6;
    let _e490 = unnamed_1.bakedLight[0i][3u];
    let _e493 = size_3;
    let _e495 = textureSampleLevel(environmentMapTexture, environmentMapSampler, ((_e486 + vec2<f32>(0f, _e490)) / _e493), 0f);
    from_1 = _e495.xyz;
    let _e497 = from_1;
    let _e498 = surfaceNormal_1;
    param_135 = _e498;
    let _e499 = (*n_11);
    param_136 = _e499;
    let _e500 = unitOr_u0028_vf3_u003b_vf3_u003b((&param_135), (&param_136));
    flatLight = (1f + max(dot(_e497, _e500), 0f));
    let _e504 = light_6;
    let _e505 = from_1;
    let _e506 = (*n_11);
    let _e509 = flatLight;
    return (_e504 * clamp(((1f + dot(_e505, _e506)) / _e509), 0f, 2f));
}

fn bakedIrradiance_u0028_vf3_u003b_vf3_u003b(n_12: ptr<function, vec3<f32>>, v_5: ptr<function, vec3<f32>>) -> vec4<f32> {
    var local_34: vec4<f32>;
    var param_137: vec3<f32>;
    var param_138: vec3<f32>;
    var param_139: vec3<f32>;
    var phi_7274_: bool;

    phi_7274_ = NO_BAKED_LIGHT;
    if !(NO_BAKED_LIGHT) {
        let _e429 = unnamed_1.bakedLight[0i][2u];
        phi_7274_ = (_e429 < 0.5f);
    }
    let _e432 = phi_7274_;
    if _e432 {
        return vec4<f32>(0f, 0f, 0f, 0f);
    }
    let _e435 = unnamed_1.skyLight[1i];
    let _e436 = _e435.xyz;
    let _e442 = lightmapCoord_1[2u];
    if (_e442 > -0.5f) {
        let _e444 = (*n_12);
        param_137 = _e444;
        let _e445 = lightmapLight_u0028_vf3_u003b((&param_137));
        local_34 = vec4<f32>(_e445.x, _e445.y, _e445.z, 1f);
    } else {
        let _e450 = (*n_12);
        param_138 = _e450;
        let _e451 = (*v_5);
        param_139 = _e451;
        let _e452 = probeLight_u0028_vf3_u003b_vf3_u003b((&param_138), (&param_139));
        local_34 = _e452;
    }
    let _e453 = local_34;
    return (vec4<f32>(_e436.x, _e436.y, _e436.z, 1f) * _e453);
}

fn screenOcclusion_u0028_() -> f32 {
    var phi_6759_: bool;

    phi_6759_ = NO_SCREEN_OCCLUSION;
    if !(NO_SCREEN_OCCLUSION) {
        let _e423 = unnamed_1.reflectionData[3i][0u];
        phi_6759_ = (_e423 < 0.5f);
    }
    let _e426 = phi_6759_;
    if _e426 {
        return 1f;
    }
    let _e427 = gl_FragCoord_1;
    let _e430 = textureLoad(ambientOcclusionTexture, vec2<i32>(_e427.xy), 0i);
    return _e430.x;
}

fn historyUV_u0028_vf3_u003b(ndc_3: ptr<function, vec3<f32>>) -> vec2<f32> {
    var uv_6: vec2<f32>;

    let _e421 = (*ndc_3);
    uv_6 = ((_e421.xy * 0.5f) + vec2(0.5f));
    let _e427 = uv_6[1u];
    uv_6[1u] = (1f - _e427);
    let _e430 = uv_6;
    return _e430;
}

fn screenReflection_u0028_vf3_u003b_vf3_u003b_f1_u003b(n_13: ptr<function, vec3<f32>>, v_6: ptr<function, vec3<f32>>, roughness_2: ptr<function, f32>) -> vec4<f32> {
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
    var local_35: f32;
    var last_2: f32;
    var found: f32;
    var k_2: i32;
    var f_4: f32;
    var t_3: f32;
    var clip_1: vec4<f32>;
    var ndc_4: vec3<f32>;
    var d_18: f32;
    var param_140: vec3<f32>;
    var h_1: vec4<f32>;
    var gap_3: f32;
    var lo_3: f32;
    var hi_3: f32;
    var k_3: i32;
    var mid: f32;
    var clip_2: vec4<f32>;
    var ndc_5: vec3<f32>;
    var d_19: f32;
    var param_141: vec3<f32>;
    var clip_3: vec4<f32>;
    var ndc_6: vec3<f32>;
    var uv_7: vec2<f32>;
    var param_142: vec3<f32>;
    var d_20: f32;
    var h_2: vec4<f32>;
    var hit_2: vec3<f32>;
    var before_1: vec4<f32>;
    var previous_1: vec3<f32>;
    var back: vec2<f32>;
    var param_143: vec3<f32>;
    var pd: f32;
    var ph: vec4<f32>;
    var tolerance: f32;
    var size_4: vec2<f32>;
    var limit_1: vec2<f32>;
    var c_8: vec3<f32>;
    var spread: f32;
    var o: vec2<f32>;
    var param_144: vec3<f32>;
    var edge_2: vec2<f32>;
    var confidence: f32;
    var phi_6136_: bool;
    var phi_6143_: bool;
    var phi_6151_: bool;
    var phi_6158_: bool;
    var phi_6316_: bool;
    var phi_6337_: bool;

    let _e478 = unnamed_1.reflectionData[0i];
    settings = _e478;
    let _e481 = unnamed_1.reflectionData[1i];
    history = _e481;
    phi_6136_ = NO_SCREEN_REFLECTIONS;
    if !(NO_SCREEN_REFLECTIONS) {
        let _e486 = unnamed_1.reflectionData[3i][1u];
        phi_6136_ = (_e486 < 0.5f);
    }
    let _e489 = phi_6136_;
    phi_6143_ = _e489;
    if !(_e489) {
        let _e492 = history[2u];
        phi_6143_ = (_e492 < 0.5f);
    }
    let _e495 = phi_6143_;
    phi_6151_ = _e495;
    if !(_e495) {
        let _e497 = (*roughness_2);
        let _e499 = history[0u];
        phi_6151_ = (_e497 >= _e499);
    }
    let _e502 = phi_6151_;
    phi_6158_ = _e502;
    if !(_e502) {
        let _e505 = settings[0u];
        phi_6158_ = (_e505 <= 0f);
    }
    let _e508 = phi_6158_;
    if _e508 {
        return vec4<f32>(0f, 0f, 0f, 0f);
    }
    let _e509 = (*v_6);
    let _e511 = (*n_13);
    r_1 = reflect(-(_e509), _e511);
    let _e514 = history[0u];
    let _e517 = history[0u];
    let _e518 = (*roughness_2);
    let _e521 = r_1;
    let _e522 = (*v_6);
    fade_1 = ((1f - smoothstep((0.7f * _e514), _e517, _e518)) * (1f - smoothstep(0.55f, 0.9f, dot(_e521, _e522))));
    let _e527 = fade_1;
    if (_e527 <= 0f) {
        return vec4<f32>(0f, 0f, 0f, 0f);
    }
    let _e530 = settings[1u];
    reach_2 = _e530;
    let _e532 = settings[3u];
    thickness = _e532;
    let _e534 = settings[2u];
    steps = i32(_e534);
    let _e537 = unnamed.camera;
    let _e539 = world_1;
    eyeDistance = distance(_e537.xyz, _e539);
    let _e541 = world_1;
    let _e542 = (*n_13);
    let _e543 = eyeDistance;
    start_1 = (_e541 + (_e542 * max(0.01f, (0.002f * _e543))));
    let _e550 = unnamed_1.reflectionMatrices[0i];
    let _e551 = start_1;
    origin_1 = (_e550 * vec4<f32>(_e551.x, _e551.y, _e551.z, 1f));
    let _e559 = unnamed_1.reflectionMatrices[0i];
    let _e560 = r_1;
    along = (_e559 * vec4<f32>(_e560.x, _e560.y, _e560.z, 0f));
    let _e567 = history[1u];
    if (_e567 < 0f) {
        local_35 = 0f;
    } else {
        let _e569 = gl_FragCoord_1;
        let _e572 = history[1u];
        local_35 = fract((52.982918f * fract(dot((_e569.xy + vec2((5.588238f * _e572))), vec2<f32>(0.06711056f, 0.00583715f)))));
    }
    let _e580 = local_35;
    early = _e580;
    last_2 = 0f;
    found = -1f;
    k_2 = 1i;
    loop {
        let _e581 = k_2;
        if (_e581 <= 64i) {
            let _e583 = k_2;
            let _e584 = steps;
            if (_e583 > _e584) {
                break;
            }
            let _e586 = k_2;
            let _e588 = early;
            let _e590 = steps;
            f_4 = ((f32(_e586) - _e588) / f32(_e590));
            let _e593 = reach_2;
            let _e594 = f_4;
            let _e596 = f_4;
            t_3 = ((_e593 * _e594) * _e596);
            let _e598 = origin_1;
            let _e599 = along;
            let _e600 = t_3;
            clip_1 = (_e598 + (_e599 * _e600));
            let _e604 = clip_1[3u];
            if (_e604 <= 0f) {
                break;
            }
            let _e606 = clip_1;
            let _e609 = clip_1[3u];
            ndc_4 = (_e606.xyz / vec3(_e609));
            let _e612 = ndc_4;
            let _e616 = any((abs(_e612.xy) > vec2<f32>(1f, 1f)));
            phi_6316_ = _e616;
            if !(_e616) {
                let _e619 = ndc_4[2u];
                phi_6316_ = (_e619 > 1f);
            }
            let _e622 = phi_6316_;
            if _e622 {
                break;
            }
            let _e623 = ndc_4;
            param_140 = _e623;
            let _e624 = historyUV_u0028_vf3_u003b((&param_140));
            let _e625 = textureSampleLevel(sceneDepthTexture, sceneDepthSampler, _e624, 0f);
            d_18 = _e625.x;
            let _e627 = d_18;
            let _e628 = (_e627 < 0.9999998f);
            phi_6337_ = _e628;
            if _e628 {
                let _e629 = d_18;
                let _e631 = ndc_4[2u];
                phi_6337_ = (_e629 < _e631);
            }
            let _e634 = phi_6337_;
            if _e634 {
                let _e637 = unnamed_1.reflectionMatrices[1i];
                let _e638 = ndc_4;
                let _e639 = _e638.xy;
                let _e640 = d_18;
                h_1 = (_e637 * vec4<f32>(_e639.x, _e639.y, _e640, 1f));
                let _e646 = unnamed.camera;
                let _e648 = start_1;
                let _e649 = r_1;
                let _e650 = t_3;
                let _e655 = unnamed.camera;
                let _e657 = h_1;
                let _e660 = h_1[3u];
                gap_3 = (distance(_e646.xyz, (_e648 + (_e649 * _e650))) - distance(_e655.xyz, (_e657.xyz / vec3(_e660))));
                let _e665 = gap_3;
                let _e666 = thickness;
                let _e667 = t_3;
                let _e668 = last_2;
                if (_e665 < (_e666 + (_e667 - _e668))) {
                    let _e672 = t_3;
                    found = _e672;
                    break;
                }
            }
            let _e673 = t_3;
            last_2 = _e673;
            continue;
        } else {
            break;
        }
        continuing {
            let _e674 = k_2;
            k_2 = (_e674 + 1i);
        }
    }
    let _e676 = found;
    if (_e676 < 0f) {
        return vec4<f32>(0f, 0f, 0f, 0f);
    }
    let _e678 = last_2;
    lo_3 = _e678;
    let _e679 = found;
    hi_3 = _e679;
    k_3 = 0i;
    loop {
        let _e680 = k_3;
        if (_e680 < 6i) {
            let _e682 = lo_3;
            let _e683 = hi_3;
            mid = (0.5f * (_e682 + _e683));
            let _e686 = origin_1;
            let _e687 = along;
            let _e688 = mid;
            clip_2 = (_e686 + (_e687 * _e688));
            let _e691 = clip_2;
            let _e694 = clip_2[3u];
            ndc_5 = (_e691.xyz / vec3(_e694));
            let _e697 = ndc_5;
            param_141 = _e697;
            let _e698 = historyUV_u0028_vf3_u003b((&param_141));
            let _e699 = textureSampleLevel(sceneDepthTexture, sceneDepthSampler, _e698, 0f);
            d_19 = _e699.x;
            let _e701 = d_19;
            let _e703 = ndc_5[2u];
            if (_e701 < _e703) {
                let _e705 = mid;
                hi_3 = _e705;
            } else {
                let _e706 = mid;
                lo_3 = _e706;
            }
            continue;
        } else {
            break;
        }
        continuing {
            let _e707 = k_3;
            k_3 = (_e707 + 1i);
        }
    }
    let _e709 = origin_1;
    let _e710 = along;
    let _e711 = hi_3;
    clip_3 = (_e709 + (_e710 * _e711));
    let _e714 = clip_3;
    let _e717 = clip_3[3u];
    ndc_6 = (_e714.xyz / vec3(_e717));
    let _e720 = ndc_6;
    param_142 = _e720;
    let _e721 = historyUV_u0028_vf3_u003b((&param_142));
    uv_7 = _e721;
    let _e722 = uv_7;
    let _e723 = textureSampleLevel(sceneDepthTexture, sceneDepthSampler, _e722, 0f);
    d_20 = _e723.x;
    let _e725 = d_20;
    if (_e725 >= 0.9999998f) {
        return vec4<f32>(0f, 0f, 0f, 0f);
    }
    let _e729 = unnamed_1.reflectionMatrices[1i];
    let _e730 = ndc_6;
    let _e731 = _e730.xy;
    let _e732 = d_20;
    h_2 = (_e729 * vec4<f32>(_e731.x, _e731.y, _e732, 1f));
    let _e737 = h_2;
    let _e740 = h_2[3u];
    hit_2 = (_e737.xyz / vec3(_e740));
    let _e745 = unnamed_1.reflectionMatrices[2i];
    let _e746 = hit_2;
    before_1 = (_e745 * vec4<f32>(_e746.x, _e746.y, _e746.z, 1f));
    let _e753 = before_1[3u];
    if (_e753 <= 0f) {
        return vec4<f32>(0f, 0f, 0f, 0f);
    }
    let _e755 = before_1;
    let _e758 = before_1[3u];
    previous_1 = (_e755.xyz / vec3(_e758));
    let _e761 = previous_1;
    if any((abs(_e761.xy) > vec2<f32>(1f, 1f))) {
        return vec4<f32>(0f, 0f, 0f, 0f);
    }
    let _e766 = previous_1;
    param_143 = _e766;
    let _e767 = historyUV_u0028_vf3_u003b((&param_143));
    back = _e767;
    let _e768 = back;
    let _e769 = textureSampleLevel(previousDepthTexture, previousDepthSampler, _e768, 0f);
    pd = _e769.x;
    let _e771 = pd;
    if (_e771 >= 0.9999998f) {
        return vec4<f32>(0f, 0f, 0f, 0f);
    }
    let _e775 = unnamed_1.reflectionMatrices[3i];
    let _e776 = previous_1;
    let _e777 = _e776.xy;
    let _e778 = pd;
    ph = (_e775 * vec4<f32>(_e777.x, _e777.y, _e778, 1f));
    let _e783 = thickness;
    let _e786 = unnamed.camera;
    let _e788 = hit_2;
    tolerance = max((0.5f * _e783), (0.02f * distance(_e786.xyz, _e788)));
    let _e792 = ph;
    let _e795 = ph[3u];
    let _e798 = hit_2;
    let _e800 = tolerance;
    if (distance((_e792.xyz / vec3(_e795)), _e798) > _e800) {
        return vec4<f32>(0f, 0f, 0f, 0f);
    }
    let _e802 = textureDimensions(reflectionHistoryTexture, 0i);
    size_4 = vec2<f32>(vec2<i32>(_e802));
    let _e805 = size_4;
    limit_1 = (vec2(1f) - (vec2(0.5f) / _e805));
    let _e810 = back;
    let _e811 = size_4;
    let _e814 = limit_1;
    let _e816 = textureSampleLevel(reflectionHistoryTexture, reflectionHistorySampler, clamp(_e810, (vec2(0.5f) / _e811), _e814), 0f);
    c_8 = _e816.xyz;
    let _e818 = (*roughness_2);
    let _e819 = (*roughness_2);
    let _e821 = hi_3;
    let _e824 = unnamed.camera;
    let _e826 = hit_2;
    spread = min((((_e818 * _e819) * _e821) / max(distance(_e824.xyz, _e826), 0.1f)), 0.05f);
    let _e831 = spread;
    let _e833 = size_4[1u];
    if ((_e831 * _e833) >= 1f) {
        let _e836 = spread;
        let _e838 = size_4[1u];
        let _e841 = size_4[0u];
        let _e843 = spread;
        o = vec2<f32>(((_e836 * _e838) / _e841), _e843);
        let _e845 = back;
        let _e846 = o;
        let _e848 = size_4;
        let _e851 = limit_1;
        let _e853 = textureSampleLevel(reflectionHistoryTexture, reflectionHistorySampler, clamp((_e845 + _e846), (vec2(0.5f) / _e848), _e851), 0f);
        let _e855 = c_8;
        c_8 = (_e855 + _e853.xyz);
        let _e857 = back;
        let _e858 = o;
        let _e860 = size_4;
        let _e863 = limit_1;
        let _e865 = textureSampleLevel(reflectionHistoryTexture, reflectionHistorySampler, clamp((_e857 - _e858), (vec2(0.5f) / _e860), _e863), 0f);
        let _e867 = c_8;
        c_8 = (_e867 + _e865.xyz);
        let _e869 = back;
        let _e871 = o[0u];
        let _e873 = o[1u];
        let _e877 = size_4;
        let _e880 = limit_1;
        let _e882 = textureSampleLevel(reflectionHistoryTexture, reflectionHistorySampler, clamp((_e869 + vec2<f32>(_e871, -(_e873))), (vec2(0.5f) / _e877), _e880), 0f);
        let _e884 = c_8;
        c_8 = (_e884 + _e882.xyz);
        let _e886 = back;
        let _e888 = o[0u];
        let _e891 = o[1u];
        let _e894 = size_4;
        let _e897 = limit_1;
        let _e899 = textureSampleLevel(reflectionHistoryTexture, reflectionHistorySampler, clamp((_e886 + vec2<f32>(-(_e888), _e891)), (vec2(0.5f) / _e894), _e897), 0f);
        let _e901 = c_8;
        c_8 = (_e901 + _e899.xyz);
        let _e903 = c_8;
        c_8 = (_e903 * 0.2f);
    }
    let _e906 = surfaceMode[1u];
    if (_e906 < 0.5f) {
        let _e908 = c_8;
        param_144 = _e908;
        let _e909 = srgbToLinear_u0028_vf3_u003b((&param_144));
        c_8 = _e909;
    }
    let _e912 = unnamed.sun[3u];
    let _e914 = c_8;
    c_8 = (_e914 / vec3(max(_e912, 0.000001f)));
    let _e917 = uv_7;
    let _e918 = uv_7;
    let _e922 = back;
    let _e923 = back;
    edge_2 = min(min(_e917, (vec2(1f) - _e918)), min(_e922, (vec2(1f) - _e923)));
    let _e928 = fade_1;
    let _e930 = edge_2[0u];
    let _e932 = edge_2[1u];
    confidence = (_e928 * smoothstep(0f, 0.06f, min(_e930, _e932)));
    let _e936 = hi_3;
    let _e937 = reach_2;
    let _e941 = confidence;
    confidence = (_e941 * (1f - smoothstep(0.75f, 1f, (_e936 / _e937))));
    let _e943 = c_8;
    let _e944 = max(_e943, vec3<f32>(0f, 0f, 0f));
    let _e945 = confidence;
    let _e947 = settings[0u];
    return vec4<f32>(_e944.x, _e944.y, _e944.z, (_e945 * _e947));
}

fn indirectLight_u0028_vf3_u003b_f1_u003b_f1_u003b_f1_u003b_vf3_u003b_vf3_u003b_vf3_u003b(base_2: ptr<function, vec3<f32>>, metallic_1: ptr<function, f32>, roughness_3: ptr<function, f32>, ao_1: ptr<function, f32>, n_14: ptr<function, vec3<f32>>, v_7: ptr<function, vec3<f32>>, reflection_1: ptr<function, vec3<f32>>) -> vec3<f32> {
    var intensity: f32;
    var traced: vec4<f32>;
    var param_145: vec3<f32>;
    var param_146: vec3<f32>;
    var param_147: f32;
    var baked: vec4<f32>;
    var param_148: vec3<f32>;
    var param_149: vec3<f32>;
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
    var param_150: i32;
    var param_151: vec3<f32>;
    var scale: f32;
    var param_152: i32;
    var param_153: vec3<f32>;
    var param_154: vec3<f32>;
    var param_155: vec3<f32>;
    var param_156: f32;
    var param_157: vec2<f32>;
    var param_158: f32;
    var param_159: f32;
    var param_160: vec2<f32>;
    var param_161: vec3<f32>;
    var param_162: f32;
    var param_163: vec2<f32>;
    var param_164: f32;
    var param_165: vec2<f32>;
    var param_166: vec3<f32>;
    var param_167: f32;
    var param_168: vec2<f32>;
    var param_169: f32;
    var param_170: f32;
    var param_171: vec2<f32>;
    var param_172: vec3<f32>;
    var param_173: f32;
    var param_174: vec2<f32>;
    var param_175: f32;
    var param_176: vec2<f32>;
    var dark: f32;
    var lut: vec2<f32>;
    var param_177: vec2<f32>;
    var param_178: f32;
    var ab_1: vec2<f32>;
    var f0_: vec3<f32>;
    var f_5: vec3<f32>;

    let _e489 = unnamed_1.localLights[0i][1u];
    intensity = _e489;
    (*reflection_1) = vec3<f32>(0f, 0f, 0f);
    let _e490 = (*n_14);
    param_145 = _e490;
    let _e491 = (*v_7);
    param_146 = _e491;
    let _e492 = (*roughness_3);
    param_147 = _e492;
    let _e493 = screenReflection_u0028_vf3_u003b_vf3_u003b_f1_u003b((&param_145), (&param_146), (&param_147));
    traced = _e493;
    let _e494 = screenOcclusion_u0028_();
    let _e495 = (*ao_1);
    (*ao_1) = (_e495 * _e494);
    let _e497 = (*n_14);
    param_148 = _e497;
    let _e498 = (*v_7);
    param_149 = _e498;
    let _e499 = bakedIrradiance_u0028_vf3_u003b_vf3_u003b((&param_148), (&param_149));
    baked = _e499;
    let _e500 = intensity;
    if (_e500 < 0f) {
        let _e502 = baked;
        let _e505 = baked[3u];
        let _e508 = (*base_2);
        let _e510 = (*metallic_1);
        ambient = ((mix(vec3<f32>(0.12f, 0.12f, 0.12f), _e502.xyz, vec3(_e505)) * _e508) * (1f - _e510));
        let _e514 = traced[3u];
        if (_e514 > 0f) {
            let _e516 = (*n_14);
            let _e517 = (*v_7);
            nv = clamp(dot(_e516, _e517), 0f, 1f);
            c0_ = vec4<f32>(-1f, -0.0275f, -0.572f, 0.022f);
            c1_ = vec4<f32>(1f, 0.0425f, 1.04f, -0.04f);
            let _e520 = (*roughness_3);
            let _e521 = c0_;
            let _e523 = c1_;
            q_15 = ((_e521 * _e520) + _e523);
            let _e526 = q_15[0u];
            let _e528 = q_15[0u];
            let _e530 = nv;
            let _e535 = q_15[0u];
            let _e538 = q_15[1u];
            a004_ = ((min((_e526 * _e528), exp2((-9.28f * _e530))) * _e535) + _e538);
            let _e540 = a004_;
            let _e542 = q_15;
            ab = ((vec2<f32>(-1.04f, 1.04f) * _e540) + _e542.zw);
            let _e545 = traced;
            let _e548 = traced[3u];
            let _e550 = (*base_2);
            let _e551 = (*metallic_1);
            let _e555 = ab[0u];
            let _e558 = ab[1u];
            let _e562 = (*ao_1);
            (*reflection_1) = (((_e545.xyz * _e548) * ((mix(vec3<f32>(0.04f, 0.04f, 0.04f), _e550, vec3(_e551)) * _e555) + vec3(_e558))) * _e562);
        }
        let _e564 = ambient;
        let _e565 = (*ao_1);
        let _e567 = (*reflection_1);
        return ((_e564 * _e565) + _e567);
    }
    let _e572 = unnamed_1.reflectionData[2i][1u];
    layers = max(_e572, 1f);
    let _e574 = layers;
    grid_2 = vec2<f32>(6f, (8f * _e574));
    let _e577 = textureDimensions(environmentMapTexture, 0i);
    pitch_3 = (f32(vec2<i32>(_e577).x) / 6f);
    let _e585 = unnamed_1.bakedLight[3i][3u];
    if (_e585 > 0f) {
        let _e590 = unnamed_1.bakedLight[3i][3u];
        pitch_3 = _e590;
        let _e591 = textureDimensions(environmentMapTexture, 0i);
        let _e594 = pitch_3;
        grid_2 = (vec2<f32>(vec2<i32>(_e591)) / vec2(_e594));
    }
    let _e597 = (*v_7);
    let _e599 = (*n_14);
    r_2 = reflect(-(_e597), _e599);
    prefiltered = vec3<f32>(0f, 0f, 0f);
    irradianceOverPi = vec3<f32>(0f, 0f, 0f);
    rest = 1f;
    let _e604 = unnamed_1.reflectionData[2i][0u];
    probes = i32(_e604);
    if NO_PROBES {
        probes = 0i;
    }
    i_6 = 0i;
    loop {
        let _e606 = i_6;
        if (_e606 < 4i) {
            let _e608 = i_6;
            let _e609 = probes;
            let _e611 = rest;
            if ((_e608 >= _e609) || (_e611 <= 0f)) {
                break;
            }
            let _e614 = i_6;
            param_150 = _e614;
            let _e615 = world_1;
            param_151 = _e615;
            let _e616 = probeWeight_u0028_i1_u003b_vf3_u003b((&param_150), (&param_151));
            let _e617 = rest;
            w = min(_e616, _e617);
            let _e619 = w;
            if (_e619 <= 0f) {
                continue;
            }
            let _e621 = w;
            let _e622 = i_6;
            let _e628 = unnamed_1.reflectionData[(5i + (2i * _e622))][3u];
            scale = (_e621 * _e628);
            let _e630 = scale;
            let _e631 = i_6;
            param_152 = _e631;
            let _e632 = world_1;
            param_153 = _e632;
            let _e633 = r_2;
            param_154 = _e633;
            let _e634 = probeDirection_u0028_i1_u003b_vf3_u003b_vf3_u003b((&param_152), (&param_153), (&param_154));
            param_155 = _e634;
            let _e635 = pitch_3;
            param_156 = _e635;
            let _e636 = cubeFace_u0028_vf3_u003b_f1_u003b((&param_155), (&param_156));
            let _e637 = i_6;
            param_157 = _e636;
            param_158 = f32((_e637 + 1i));
            let _e640 = (*roughness_3);
            param_159 = _e640;
            let _e641 = grid_2;
            param_160 = _e641;
            let _e642 = layerSpecular_u0028_vf2_u003b_f1_u003b_f1_u003b_vf2_u003b((&param_157), (&param_158), (&param_159), (&param_160));
            let _e644 = prefiltered;
            prefiltered = (_e644 + (_e642 * _e630));
            let _e646 = scale;
            let _e647 = (*n_14);
            param_161 = _e647;
            let _e648 = pitch_3;
            param_162 = _e648;
            let _e649 = cubeFace_u0028_vf3_u003b_f1_u003b((&param_161), (&param_162));
            let _e650 = i_6;
            param_163 = _e649;
            param_164 = f32((_e650 + 1i));
            let _e653 = grid_2;
            param_165 = _e653;
            let _e654 = layerDiffuse_u0028_vf2_u003b_f1_u003b_vf2_u003b((&param_163), (&param_164), (&param_165));
            let _e656 = irradianceOverPi;
            irradianceOverPi = (_e656 + (_e654 * _e646));
            let _e658 = w;
            let _e659 = rest;
            rest = (_e659 - _e658);
            continue;
        } else {
            break;
        }
        continuing {
            let _e661 = i_6;
            i_6 = (_e661 + 1i);
        }
    }
    let _e663 = rest;
    if (_e663 > 0f) {
        let _e665 = rest;
        let _e666 = intensity;
        let _e668 = r_2;
        param_166 = _e668;
        let _e669 = pitch_3;
        param_167 = _e669;
        let _e670 = environmentFace_u0028_vf3_u003b_f1_u003b((&param_166), (&param_167));
        param_168 = _e670;
        param_169 = 0f;
        let _e671 = (*roughness_3);
        param_170 = _e671;
        let _e672 = grid_2;
        param_171 = _e672;
        let _e673 = layerSpecular_u0028_vf2_u003b_f1_u003b_f1_u003b_vf2_u003b((&param_168), (&param_169), (&param_170), (&param_171));
        let _e675 = prefiltered;
        prefiltered = (_e675 + (_e673 * (_e665 * _e666)));
        let _e677 = rest;
        let _e678 = intensity;
        let _e680 = (*n_14);
        param_172 = _e680;
        let _e681 = pitch_3;
        param_173 = _e681;
        let _e682 = environmentFace_u0028_vf3_u003b_f1_u003b((&param_172), (&param_173));
        param_174 = _e682;
        param_175 = 0f;
        let _e683 = grid_2;
        param_176 = _e683;
        let _e684 = layerDiffuse_u0028_vf2_u003b_f1_u003b_vf2_u003b((&param_174), (&param_175), (&param_176));
        let _e686 = irradianceOverPi;
        irradianceOverPi = (_e686 + (_e684 * (_e677 * _e678)));
    }
    let _e689 = baked[3u];
    if (_e689 > 0f) {
        let _e691 = baked;
        let _e694 = irradianceOverPi;
        dark = min(1f, (dot(_e691.xyz, vec3<f32>(0.2126f, 0.7152f, 0.0722f)) / max(dot(_e694, vec3<f32>(0.2126f, 0.7152f, 0.0722f)), 0.0001f)));
        let _e699 = dark;
        let _e701 = baked[3u];
        let _e703 = prefiltered;
        prefiltered = (_e703 * mix(1f, _e699, _e701));
        let _e705 = irradianceOverPi;
        let _e706 = baked;
        let _e709 = baked[3u];
        irradianceOverPi = mix(_e705, _e706.xyz, vec3(_e709));
    }
    let _e712 = prefiltered;
    let _e713 = traced;
    let _e716 = traced[3u];
    prefiltered = mix(_e712, _e713.xyz, vec3(_e716));
    let _e719 = (*n_14);
    let _e720 = (*v_7);
    let _e723 = (*roughness_3);
    param_177 = vec2<f32>(clamp(dot(_e719, _e720), 0f, 1f), _e723);
    let _e725 = pitch_3;
    param_178 = _e725;
    let _e726 = innerTile_u0028_vf2_u003b_f1_u003b((&param_177), (&param_178));
    lut = _e726;
    let _e727 = lut;
    let _e729 = grid_2;
    let _e731 = textureSampleLevel(environmentMapTexture, environmentMapSampler, ((_e727 + vec2<f32>(0f, 7f)) / _e729), 0f);
    ab_1 = _e731.xy;
    let _e733 = (*base_2);
    let _e734 = (*metallic_1);
    f0_ = mix(vec3<f32>(0.04f, 0.04f, 0.04f), _e733, vec3(_e734));
    let _e737 = f0_;
    let _e739 = ab_1[0u];
    let _e742 = ab_1[1u];
    f_5 = ((_e737 * _e739) + vec3(_e742));
    let _e745 = (*ao_1);
    let _e746 = prefiltered;
    let _e748 = f_5;
    (*reflection_1) = ((_e746 * _e745) * _e748);
    let _e750 = (*reflection_1);
    let _e751 = (*ao_1);
    let _e752 = irradianceOverPi;
    let _e754 = (*base_2);
    let _e756 = (*metallic_1);
    let _e759 = f_5;
    return (_e750 + ((((_e752 * _e751) * _e754) * (1f - _e756)) * (vec3(1f) - _e759)));
}

fn areaAboveHorizon_u0028_f1_u003b_f1_u003b(upright: ptr<function, f32>, areaShare: ptr<function, f32>) -> f32 {
    var areaSlope: f32;
    var areaCot: f32;
    var areaCut: f32;
    var areaChord: f32;
    var areaSum: f32;

    let _e426 = (*areaShare);
    (*areaShare) = clamp(_e426, 0.000001f, 0.9999f);
    let _e428 = (*upright);
    let _e429 = (*upright);
    let _e431 = (*areaShare);
    if ((_e428 * _e429) > _e431) {
        let _e433 = (*upright);
        return max(_e433, 0f);
    }
    let _e435 = (*upright);
    let _e436 = (*upright);
    areaSlope = sqrt(max((1f - (_e435 * _e436)), 0.000001f));
    let _e441 = (*areaShare);
    areaCot = sqrt(((1f / _e441) - 1f));
    let _e445 = areaCot;
    let _e447 = (*upright);
    let _e449 = areaSlope;
    areaCut = clamp(((-(_e445) * _e447) / _e449), -1f, 1f);
    let _e452 = areaSlope;
    let _e453 = areaCut;
    let _e454 = areaCut;
    areaChord = (_e452 * sqrt((1f - (_e453 * _e454))));
    let _e459 = (*upright);
    let _e460 = areaCut;
    let _e463 = areaCot;
    let _e464 = areaChord;
    let _e467 = (*areaShare);
    let _e469 = areaChord;
    let _e470 = areaCot;
    areaSum = ((((_e459 * acos(_e460)) - (_e463 * _e464)) * _e467) + atan2(_e469, _e470));
    let _e473 = areaSum;
    let _e474 = (*areaShare);
    return max(0f, (_e473 / (3.1415927f * _e474)));
}

fn areaEdge_u0028_vf3_u003b_vf3_u003b(a_5: ptr<function, vec3<f32>>, b_2: ptr<function, vec3<f32>>) -> vec3<f32> {
    var areaPerp: vec3<f32>;
    var areaSine: f32;
    var local_36: f32;

    let _e424 = (*a_5);
    let _e425 = (*b_2);
    areaPerp = cross(_e424, _e425);
    let _e427 = areaPerp;
    areaSine = length(_e427);
    let _e429 = areaPerp;
    let _e430 = areaSine;
    if (_e430 > 0.0001f) {
        let _e432 = areaSine;
        let _e433 = (*a_5);
        let _e434 = (*b_2);
        let _e437 = areaSine;
        local_36 = (atan2(_e432, dot(_e433, _e434)) / _e437);
    } else {
        local_36 = 1f;
    }
    let _e439 = local_36;
    return (_e429 * _e439);
}

fn areaIrradiance_u0028_vf3_u003b_vf3_u003b_vf3_u003b(areaCenter: ptr<function, vec3<f32>>, areaSide: ptr<function, vec3<f32>>, areaRise: ptr<function, vec3<f32>>) -> vec3<f32> {
    var a_6: vec3<f32>;
    var b_3: vec3<f32>;
    var c_9: vec3<f32>;
    var d_21: vec3<f32>;
    var total_1: vec3<f32>;
    var param_179: vec3<f32>;
    var param_180: vec3<f32>;
    var param_181: vec3<f32>;
    var param_182: vec3<f32>;
    var param_183: vec3<f32>;
    var param_184: vec3<f32>;
    var param_185: vec3<f32>;
    var param_186: vec3<f32>;
    var local_37: vec3<f32>;

    let _e436 = (*areaCenter);
    let _e437 = (*areaSide);
    let _e439 = (*areaRise);
    a_6 = normalize(((_e436 - _e437) - _e439));
    let _e442 = (*areaCenter);
    let _e443 = (*areaSide);
    let _e445 = (*areaRise);
    b_3 = normalize(((_e442 + _e443) - _e445));
    let _e448 = (*areaCenter);
    let _e449 = (*areaSide);
    let _e451 = (*areaRise);
    c_9 = normalize(((_e448 + _e449) + _e451));
    let _e454 = (*areaCenter);
    let _e455 = (*areaSide);
    let _e457 = (*areaRise);
    d_21 = normalize(((_e454 - _e455) + _e457));
    let _e460 = a_6;
    param_179 = _e460;
    let _e461 = b_3;
    param_180 = _e461;
    let _e462 = areaEdge_u0028_vf3_u003b_vf3_u003b((&param_179), (&param_180));
    let _e463 = b_3;
    param_181 = _e463;
    let _e464 = c_9;
    param_182 = _e464;
    let _e465 = areaEdge_u0028_vf3_u003b_vf3_u003b((&param_181), (&param_182));
    let _e467 = c_9;
    param_183 = _e467;
    let _e468 = d_21;
    param_184 = _e468;
    let _e469 = areaEdge_u0028_vf3_u003b_vf3_u003b((&param_183), (&param_184));
    let _e471 = d_21;
    param_185 = _e471;
    let _e472 = a_6;
    param_186 = _e472;
    let _e473 = areaEdge_u0028_vf3_u003b_vf3_u003b((&param_185), (&param_186));
    total_1 = ((((_e462 + _e465) + _e469) + _e473) * 0.5f);
    let _e476 = total_1;
    let _e477 = (*areaCenter);
    if (dot(_e476, _e477) < 0f) {
        let _e480 = total_1;
        local_37 = -(_e480);
    } else {
        let _e482 = total_1;
        local_37 = _e482;
    }
    let _e483 = local_37;
    return _e483;
}

fn areaHighlight_u0028_vf3_u003b_f1_u003b_f1_u003b_f1_u003b_vf3_u003b_vf3_u003b_vf3_u003b_vf3_u003b_vf3_u003b_vf3_u003b_f1_u003b(base_3: ptr<function, vec3<f32>>, metallic_2: ptr<function, f32>, roughness_4: ptr<function, f32>, highlight: ptr<function, f32>, n_15: ptr<function, vec3<f32>>, v_8: ptr<function, vec3<f32>>, areaCenter_1: ptr<function, vec3<f32>>, areaSide_1: ptr<function, vec3<f32>>, areaRise_1: ptr<function, vec3<f32>>, areaFacing: ptr<function, vec3<f32>>, solidAngle: ptr<function, f32>) -> vec3<f32> {
    var areaMirror: vec3<f32>;
    var slant_1: f32;
    var areaAhead: f32;
    var reach_3: f32;
    var local_38: f32;
    var areaPoint: vec3<f32>;
    var nearest_1: vec3<f32>;
    var l_3: vec3<f32>;
    var h_3: vec3<f32>;
    var param_187: vec3<f32>;
    var param_188: vec3<f32>;
    var nl: f32;
    var nv_1: f32;
    var nh: f32;
    var vh: f32;
    var a2_: f32;
    var f_6: f32;
    var smith: f32;
    var areaLobe: f32;
    var areaFilled: f32;
    var areaRough: f32;
    var areaAcross: vec3<f32>;
    var local_39: vec3<f32>;
    var param_189: vec3<f32>;
    var param_190: vec3<f32>;
    var areaWide: f32;
    var areaNarrow: f32;
    var areaSqueeze: mat3x3<f32>;
    var areaGathered: vec3<f32>;
    var param_191: vec3<f32>;
    var param_192: vec3<f32>;
    var param_193: vec3<f32>;
    var areaShare_1: f32;
    var areaToward: vec3<f32>;
    var areaSpread: f32;
    var areaDensity: f32;
    var areaInLobe: f32;
    var local_40: f32;
    var param_194: f32;
    var param_195: f32;
    var schlick: f32;
    var areaFresnel: vec3<f32>;

    let _e472 = (*v_8);
    let _e474 = (*n_15);
    areaMirror = reflect(-(_e472), _e474);
    let _e476 = areaMirror;
    let _e477 = (*areaFacing);
    slant_1 = dot(_e476, _e477);
    let _e479 = (*areaCenter_1);
    let _e480 = (*areaFacing);
    areaAhead = dot(_e479, _e480);
    let _e482 = slant_1;
    if (_e482 < -0.0001f) {
        let _e484 = areaAhead;
        let _e485 = slant_1;
        local_38 = (_e484 / _e485);
    } else {
        let _e487 = (*areaCenter_1);
        local_38 = (10000f * length(_e487));
    }
    let _e490 = local_38;
    reach_3 = _e490;
    let _e491 = areaMirror;
    let _e492 = reach_3;
    let _e494 = (*areaCenter_1);
    areaPoint = ((_e491 * _e492) - _e494);
    let _e496 = (*areaCenter_1);
    let _e497 = (*areaSide_1);
    let _e498 = areaPoint;
    let _e499 = (*areaSide_1);
    let _e501 = (*areaSide_1);
    let _e502 = (*areaSide_1);
    let _e508 = (*areaRise_1);
    let _e509 = areaPoint;
    let _e510 = (*areaRise_1);
    let _e512 = (*areaRise_1);
    let _e513 = (*areaRise_1);
    nearest_1 = ((_e496 + (_e497 * clamp((dot(_e498, _e499) / dot(_e501, _e502)), -1f, 1f))) + (_e508 * clamp((dot(_e509, _e510) / dot(_e512, _e513)), -1f, 1f)));
    let _e519 = nearest_1;
    l_3 = normalize(_e519);
    let _e521 = (*v_8);
    let _e522 = l_3;
    param_187 = (_e521 + _e522);
    let _e524 = (*n_15);
    param_188 = _e524;
    let _e525 = unitOr_u0028_vf3_u003b_vf3_u003b((&param_187), (&param_188));
    h_3 = _e525;
    let _e526 = (*n_15);
    let _e527 = l_3;
    nl = clamp(dot(_e526, _e527), 0f, 1f);
    let _e530 = (*n_15);
    let _e531 = (*v_8);
    nv_1 = clamp(dot(_e530, _e531), 0f, 1f);
    let _e534 = (*n_15);
    let _e535 = h_3;
    nh = clamp(dot(_e534, _e535), 0f, 1f);
    let _e538 = (*v_8);
    let _e539 = h_3;
    vh = clamp(dot(_e538, _e539), 0f, 1f);
    let _e542 = (*roughness_4);
    let _e543 = (*roughness_4);
    let _e545 = (*roughness_4);
    let _e547 = (*roughness_4);
    a2_ = (((_e542 * _e543) * _e545) * _e547);
    let _e549 = nh;
    let _e550 = nh;
    let _e553 = a2_;
    let _e554 = nh;
    let _e556 = nh;
    f_6 = ((1f - (_e549 * _e550)) + ((_e553 * _e554) * _e556));
    let _e559 = nl;
    let _e560 = nv_1;
    let _e561 = nv_1;
    let _e563 = a2_;
    let _e566 = a2_;
    let _e570 = nv_1;
    let _e571 = nl;
    let _e572 = nl;
    let _e574 = a2_;
    let _e577 = a2_;
    smith = ((_e559 * sqrt((((_e560 * _e561) * (1f - _e563)) + _e566))) + (_e570 * sqrt((((_e571 * _e572) * (1f - _e574)) + _e577))));
    let _e582 = smith;
    if (_e582 <= 0f) {
        return vec3<f32>(0f, 0f, 0f);
    }
    let _e584 = a2_;
    let _e585 = f_6;
    let _e587 = f_6;
    let _e590 = smith;
    let _e593 = nl;
    areaLobe = (((_e584 / ((3.1415927f * _e585) * _e587)) * (0.5f / _e590)) * _e593);
    let _e595 = areaLobe;
    let _e596 = (*solidAngle);
    areaFilled = (1f - exp(-(min((_e595 * _e596), 50f))));
    let _e602 = (*roughness_4);
    areaRough = smoothstep(0.65f, 0.9f, _e602);
    let _e604 = areaRough;
    if (_e604 < 1f) {
        let _e606 = (*v_8);
        let _e607 = (*n_15);
        let _e610 = (*n_15)[0u];
        if (abs(_e610) < 0.9f) {
            let _e613 = (*n_15);
            local_39 = normalize(cross(_e613, vec3<f32>(1f, 0f, 0f)));
        } else {
            let _e616 = (*n_15);
            local_39 = normalize(cross(_e616, vec3<f32>(0f, 1f, 0f)));
        }
        param_189 = cross(_e606, _e607);
        let _e619 = local_39;
        param_190 = _e619;
        let _e620 = unitOr_u0028_vf3_u003b_vf3_u003b((&param_189), (&param_190));
        areaAcross = _e620;
        let _e621 = (*roughness_4);
        let _e623 = (*roughness_4);
        areaWide = ((2f * _e621) * _e623);
        let _e625 = areaWide;
        let _e626 = nv_1;
        areaNarrow = (_e625 * max(_e626, 0.05f));
        let _e629 = areaAcross;
        let _e630 = areaWide;
        let _e632 = (_e629 / vec3(_e630));
        let _e633 = areaAcross;
        let _e634 = areaMirror;
        let _e636 = areaNarrow;
        let _e638 = (cross(_e633, _e634) / vec3(_e636));
        let _e639 = areaMirror;
        areaSqueeze = transpose(mat3x3<f32>(vec3<f32>(_e632.x, _e632.y, _e632.z), vec3<f32>(_e638.x, _e638.y, _e638.z), vec3<f32>(_e639.x, _e639.y, _e639.z)));
        let _e654 = areaSqueeze;
        let _e655 = (*areaCenter_1);
        let _e657 = areaSqueeze;
        let _e658 = (*areaSide_1);
        let _e660 = areaSqueeze;
        let _e661 = (*areaRise_1);
        param_191 = (_e654 * _e655);
        param_192 = (_e657 * _e658);
        param_193 = (_e660 * _e661);
        let _e663 = areaIrradiance_u0028_vf3_u003b_vf3_u003b_vf3_u003b((&param_191), (&param_192), (&param_193));
        areaGathered = _e663;
        let _e664 = areaGathered;
        areaShare_1 = length(_e664);
        let _e666 = areaSqueeze;
        let _e667 = l_3;
        areaToward = (_e666 * _e667);
        let _e669 = areaToward;
        let _e670 = areaToward;
        areaSpread = dot(_e669, _e670);
        let _e673 = areaToward[2u];
        let _e675 = areaWide;
        let _e677 = areaNarrow;
        let _e679 = areaSpread;
        let _e681 = areaSpread;
        areaDensity = (max(_e673, 0f) / ((((3.1415927f * _e675) * _e677) * _e679) * _e681));
        let _e684 = areaShare_1;
        if (_e684 > 0.000000001f) {
            let _e686 = areaShare_1;
            let _e689 = areaGathered[2u];
            let _e690 = areaShare_1;
            let _e692 = areaShare_1;
            param_194 = (_e689 / _e690);
            param_195 = (_e692 / 3.1415927f);
            let _e694 = areaAboveHorizon_u0028_f1_u003b_f1_u003b((&param_194), (&param_195));
            let _e696 = areaLobe;
            let _e697 = areaDensity;
            local_40 = (((_e686 / 3.1415927f) * _e694) * min((_e696 / max(_e697, 0.000000001f)), 1.5f));
        } else {
            local_40 = 0f;
        }
        let _e702 = local_40;
        areaInLobe = _e702;
        let _e703 = areaInLobe;
        let _e704 = areaFilled;
        let _e705 = areaRough;
        areaFilled = mix(_e703, _e704, _e705);
    }
    let _e707 = vh;
    schlick = pow((1f - _e707), 5f);
    let _e710 = schlick;
    let _e714 = (*base_3);
    let _e715 = schlick;
    let _e718 = (*metallic_2);
    areaFresnel = mix(vec3((0.04f + (0.96f * _e710))), mix(_e714, vec3<f32>(1f, 1f, 1f), vec3(_e715)), vec3(_e718));
    let _e721 = areaFresnel;
    let _e722 = (*highlight);
    let _e723 = areaFilled;
    let _e726 = (*solidAngle);
    return (_e721 * (((_e722 * _e723) * 3.1415927f) / max(_e726, 0.000000001f)));
}

fn lightTexel_u0028_i1_u003b(index_2: ptr<function, i32>) -> vec4<f32> {
    let _e420 = (*index_2);
    let _e422 = (*index_2);
    let _e426 = textureLoad(localLightDataTexture, vec2<i32>((_e420 & 255i), (_e422 >> u32(8i))), 0i);
    return _e426;
}

fn smokeLamp_u0028_i1_u003b_i1_u003b_vf3_u003b(i_7: ptr<function, i32>, smokeSlot: ptr<function, i32>, ray_1: ptr<function, vec3<f32>>) -> f32 {
    var smokeMore: i32;
    var at_7: f32;
    var param_196: i32;
    var param_197: i32;
    var o_1: vec3<f32>;
    var q_16: vec2<f32>;
    var local_41: vec2<f32>;
    var uv_8: vec2<f32>;
    var first_1: vec2<f32>;
    var f_7: vec2<f32>;
    var origin_2: vec2<i32>;
    var smokeNear_2: vec4<f32>;
    var smokeFar_2: vec4<f32>;
    var n_16: i32;
    var smokeStep_1: vec2<i32>;
    var texel_3: vec2<i32>;
    var share_2: f32;
    var local_42: f32;
    var local_43: f32;
    var param_198: vec4<f32>;
    var param_199: vec4<f32>;
    var param_200: f32;
    var phi_2678_: bool;
    var phi_2697_: bool;

    let _e447 = unnamed_1.localLights[1i][3u];
    let _e449 = (*i_7);
    let _e453 = unnamed_1.localLights[0i][0u];
    smokeMore = (i32(_e447) + (3i * (_e449 - i32(_e453))));
    let _e458 = (*ray_1);
    let _e460 = smokeMore;
    param_196 = (_e460 + 1i);
    let _e462 = lightTexel_u0028_i1_u003b((&param_196));
    let _e465 = smokeMore;
    param_197 = (_e465 + 2i);
    let _e467 = lightTexel_u0028_i1_u003b((&param_197));
    at_7 = ((length(_e458) - _e462.w) * _e467.w);
    let _e470 = at_7;
    if (_e470 <= 0f) {
        return 1f;
    }
    let _e472 = (*ray_1);
    let _e474 = (*ray_1)[0u];
    let _e477 = (*ray_1)[1u];
    let _e481 = (*ray_1)[2u];
    o_1 = (_e472 / vec3(max(((abs(_e474) + abs(_e477)) + abs(_e481)), 0.000000001f)));
    let _e488 = o_1[2u];
    if (_e488 >= 0f) {
        let _e490 = o_1;
        local_41 = _e490.xy;
    } else {
        let _e492 = o_1;
        let _e498 = o_1[0u];
        let _e502 = o_1[1u];
        local_41 = ((vec2(1f) - abs(_e492.yx)) * vec2<f32>(select(-1f, 1f, (_e498 >= 0f)), select(-1f, 1f, (_e502 >= 0f))));
    }
    let _e507 = local_41;
    q_16 = _e507;
    let _e508 = q_16;
    uv_8 = ((((_e508 * 0.5f) + vec2(0.5f)) * 64f) - vec2(0.5f));
    let _e515 = uv_8;
    first_1 = floor(_e515);
    let _e517 = uv_8;
    let _e518 = first_1;
    f_7 = (_e517 - _e518);
    let _e523 = unnamed_1.smokeMap[3i][0u];
    let _e525 = (*smokeSlot);
    let _e538 = unnamed_1.smokeMap[3i][1u];
    let _e540 = (*smokeSlot);
    origin_2 = vec2<i32>((i32(_e523) + (128i * (_e525 - (i32(floor((f32(_e525) / f32(2i)))) * 2i)))), (i32(_e538) + (64i * (_e540 / 2i))));
    smokeNear_2 = vec4<f32>(0f, 0f, 0f, 0f);
    smokeFar_2 = vec4<f32>(0f, 0f, 0f, 0f);
    n_16 = 0i;
    loop {
        let _e545 = n_16;
        if (_e545 < 4i) {
            let _e547 = n_16;
            let _e549 = n_16;
            smokeStep_1 = vec2<i32>((_e547 & 1i), (_e549 >> u32(1i)));
            let _e553 = first_1;
            let _e555 = smokeStep_1;
            texel_3 = (vec2<i32>(_e553) + _e555);
            let _e558 = smokeStep_1[0u];
            if (_e558 == 1i) {
                let _e561 = f_7[0u];
                local_42 = _e561;
            } else {
                let _e563 = f_7[0u];
                local_42 = (1f - _e563);
            }
            let _e565 = local_42;
            let _e567 = smokeStep_1[1u];
            if (_e567 == 1i) {
                let _e570 = f_7[1u];
                local_43 = _e570;
            } else {
                let _e572 = f_7[1u];
                local_43 = (1f - _e572);
            }
            let _e574 = local_43;
            share_2 = (_e565 * _e574);
            let _e577 = texel_3[0u];
            let _e578 = (_e577 < 0i);
            phi_2678_ = _e578;
            if !(_e578) {
                let _e581 = texel_3[0u];
                phi_2678_ = (_e581 > 63i);
            }
            let _e584 = phi_2678_;
            if _e584 {
                let _e586 = texel_3[0u];
                let _e589 = texel_3[1u];
                texel_3 = vec2<i32>(clamp(_e586, 0i, 63i), (63i - _e589));
            }
            let _e593 = texel_3[1u];
            let _e594 = (_e593 < 0i);
            phi_2697_ = _e594;
            if !(_e594) {
                let _e597 = texel_3[1u];
                phi_2697_ = (_e597 > 63i);
            }
            let _e600 = phi_2697_;
            if _e600 {
                let _e602 = texel_3[0u];
                let _e605 = texel_3[1u];
                texel_3 = vec2<i32>((63i - _e602), clamp(_e605, 0i, 63i));
            }
            let _e608 = origin_2;
            let _e609 = texel_3;
            texel_3 = (_e608 + (clamp(_e609, vec2<i32>(0i, 0i), vec2<i32>(63i, 63i)) * vec2<i32>(2i, 1i)));
            let _e613 = share_2;
            let _e614 = texel_3;
            let _e615 = textureLoad(localLightDataTexture, _e614, 0i);
            let _e617 = smokeNear_2;
            smokeNear_2 = (_e617 + (_e615 * _e613));
            let _e619 = share_2;
            let _e620 = texel_3;
            let _e622 = textureLoad(localLightDataTexture, (_e620 + vec2<i32>(1i, 0i)), 0i);
            let _e624 = smokeFar_2;
            smokeFar_2 = (_e624 + (_e622 * _e619));
            continue;
        } else {
            break;
        }
        continuing {
            let _e626 = n_16;
            n_16 = (_e626 + 1i);
        }
    }
    let _e628 = smokeNear_2;
    param_198 = _e628;
    let _e629 = smokeFar_2;
    param_199 = _e629;
    let _e630 = at_7;
    param_200 = _e630;
    let _e631 = smokePass_u0028_vf4_u003b_vf4_u003b_f1_u003b((&param_198), (&param_199), (&param_200));
    return _e631;
}

fn localShadowMatrix_u0028_i1_u003b(tile_1: ptr<function, i32>) -> mat4x4<f32> {
    var at_8: i32;
    var param_201: i32;
    var param_202: i32;
    var param_203: i32;
    var param_204: i32;

    let _e428 = unnamed_1.localLights[0i][0u];
    let _e431 = (*tile_1);
    at_8 = ((4i * i32(_e428)) + (4i * _e431));
    let _e434 = at_8;
    param_201 = _e434;
    let _e435 = lightTexel_u0028_i1_u003b((&param_201));
    let _e436 = at_8;
    param_202 = (_e436 + 1i);
    let _e438 = lightTexel_u0028_i1_u003b((&param_202));
    let _e439 = at_8;
    param_203 = (_e439 + 2i);
    let _e441 = lightTexel_u0028_i1_u003b((&param_203));
    let _e442 = at_8;
    param_204 = (_e442 + 3i);
    let _e444 = lightTexel_u0028_i1_u003b((&param_204));
    return mat4x4<f32>(vec4<f32>(_e435.x, _e435.y, _e435.z, _e435.w), vec4<f32>(_e438.x, _e438.y, _e438.z, _e438.w), vec4<f32>(_e441.x, _e441.y, _e441.z, _e441.w), vec4<f32>(_e444.x, _e444.y, _e444.z, _e444.w));
}

fn localVisibility_u0028_f1_u003b_b1_u003b_vf3_u003b_vf3_u003b_f1_u003b_f1_u003b(setting: ptr<function, f32>, spot: ptr<function, bool>, position: ptr<function, vec3<f32>>, l_4: ptr<function, vec3<f32>>, distanceToLight: ptr<function, f32>, shadowSpread: ptr<function, f32>) -> f32 {
    var size_5: vec2<f32>;
    var tile_2: vec2<f32>;
    var slot: i32;
    var rows: i32;
    var footprint: f32;
    var normal: vec3<f32>;
    var param_205: vec3<f32>;
    var param_206: vec3<f32>;
    var nl_1: f32;
    var towardLight: f32;
    var receiver: vec3<f32>;
    var face_3: i32;
    var local_44: i32;
    var param_207: vec3<f32>;
    var cell_2: vec2<i32>;
    var clip_4: vec4<f32>;
    var param_208: i32;
    var p_14: vec3<f32>;
    var uv_9: vec2<f32>;
    var texel_4: vec2<f32>;
    var first_2: vec2<f32>;
    var origin_3: vec2<f32>;
    var lo_4: vec2<f32>;
    var hi_4: vec2<f32>;
    var f_8: vec2<f32>;
    var z_3: f32;
    var storedDepth: vec4<f32>;
    var lightEnters_2: bool;
    var m_1: mat4x4<f32>;
    var param_209: i32;
    var alongZ: vec3<f32>;
    var alongW: vec3<f32>;
    var slope_1: f32;
    var start_2: f32;
    var gap_4: vec4<f32>;
    var a_7: f32;
    var param_210: f32;
    var b_4: f32;
    var param_211: f32;
    var c_10: f32;
    var param_212: f32;
    var d_22: f32;
    var param_213: f32;
    var phi_4099_: bool;
    var phi_4110_: bool;

    let _e468 = textureDimensions(localShadowMapTexture, 0i);
    size_5 = vec2<f32>(vec2<i32>(_e468));
    let _e472 = size_5[0u];
    tile_2 = vec2((_e472 / 6f));
    let _e475 = (*setting);
    slot = (i32(_e475) - 1i);
    let _e479 = size_5[1u];
    let _e481 = tile_2[1u];
    rows = i32(((_e479 / _e481) + 0.5f));
    let _e485 = (*distanceToLight);
    let _e488 = tile_2[0u];
    footprint = ((2f * _e485) / _e488);
    let _e490 = (*shadowSpread);
    let _e491 = footprint;
    footprint = (_e491 * _e490);
    let _e493 = surfaceNormal_1;
    param_205 = _e493;
    param_206 = vec3<f32>(0f, 1f, 0f);
    let _e494 = unitOr_u0028_vf3_u003b_vf3_u003b((&param_205), (&param_206));
    normal = _e494;
    let _e495 = normal;
    let _e496 = (*l_4);
    nl_1 = dot(_e495, _e496);
    let _e498 = nl_1;
    if (_e498 < 0f) {
        let _e500 = normal;
        normal = -(_e500);
    }
    let _e502 = (*shadowSpread);
    towardLight = select(0.125f, 0.5f, (_e502 > 1f));
    let _e505 = world_1;
    let _e506 = shadowOffset;
    let _e508 = footprint;
    let _e509 = normal;
    let _e510 = nl_1;
    let _e511 = nl_1;
    let _e517 = towardLight;
    let _e518 = (*l_4);
    receiver = ((_e505 + _e506) + (((_e509 * sqrt(max(0f, (1f - (_e510 * _e511))))) + (_e518 * _e517)) * _e508));
    let _e523 = (*spot);
    if _e523 {
        local_44 = 0i;
    } else {
        let _e524 = receiver;
        let _e525 = (*position);
        param_207 = (_e524 - _e525);
        let _e527 = pointFace_u0028_vf3_u003b((&param_207));
        local_44 = _e527;
    }
    let _e528 = local_44;
    face_3 = _e528;
    let _e529 = slot;
    let _e530 = rows;
    let _e532 = face_3;
    let _e534 = slot;
    let _e535 = rows;
    cell_2 = vec2<i32>(((_e529 / _e530) + _e532), (_e534 - (i32(floor((f32(_e534) / f32(_e535)))) * _e535)));
    let _e545 = cell_2[1u];
    let _e548 = cell_2[0u];
    param_208 = ((6i * _e545) + _e548);
    let _e550 = localShadowMatrix_u0028_i1_u003b((&param_208));
    let _e551 = receiver;
    clip_4 = (_e550 * vec4<f32>(_e551.x, _e551.y, _e551.z, 1f));
    let _e558 = clip_4[3u];
    if (_e558 <= 0f) {
        return 1f;
    }
    let _e560 = clip_4;
    let _e563 = clip_4[3u];
    p_14 = (_e560.xyz / vec3(_e563));
    let _e567 = p_14[2u];
    let _e568 = (_e567 < 0f);
    phi_4099_ = _e568;
    if !(_e568) {
        let _e571 = p_14[2u];
        phi_4099_ = (_e571 > 1f);
    }
    let _e574 = phi_4099_;
    phi_4110_ = _e574;
    if !(_e574) {
        let _e576 = p_14;
        phi_4110_ = any((abs(_e576.xy) > vec2<f32>(1.00001f, 1.00001f)));
    }
    let _e582 = phi_4110_;
    if _e582 {
        return 1f;
    }
    let _e583 = p_14;
    uv_9 = ((_e583.xy * 0.5f) + vec2(0.5f));
    let _e589 = uv_9[1u];
    uv_9[1u] = (1f - _e589);
    let _e592 = uv_9;
    let _e593 = tile_2;
    texel_4 = ((_e592 * _e593) - vec2(0.5f));
    let _e597 = texel_4;
    first_2 = (floor(_e597) + vec2(0.5f));
    let _e601 = tile_2;
    let _e602 = cell_2;
    origin_3 = (_e601 * vec2<f32>(_e602));
    let _e605 = origin_3;
    let _e606 = first_2;
    let _e607 = tile_2;
    let _e612 = size_5;
    lo_4 = ((_e605 + clamp(_e606, vec2<f32>(0.5f, 0.5f), (_e607 - vec2(0.5f)))) / _e612);
    let _e614 = origin_3;
    let _e615 = first_2;
    let _e618 = tile_2;
    let _e623 = size_5;
    hi_4 = ((_e614 + clamp((_e615 + vec2(1f)), vec2<f32>(0.5f, 0.5f), (_e618 - vec2(0.5f)))) / _e623);
    let _e625 = texel_4;
    f_8 = fract(_e625);
    let _e628 = p_14[2u];
    z_3 = (_e628 - 0.0000005f);
    let _e630 = lo_4;
    let _e631 = textureSampleLevel(localShadowMapTexture, localShadowMapSampler, _e630, 0f);
    let _e634 = hi_4[0u];
    let _e636 = lo_4[1u];
    let _e638 = textureSampleLevel(localShadowMapTexture, localShadowMapSampler, vec2<f32>(_e634, _e636), 0f);
    let _e641 = lo_4[0u];
    let _e643 = hi_4[1u];
    let _e645 = textureSampleLevel(localShadowMapTexture, localShadowMapSampler, vec2<f32>(_e641, _e643), 0f);
    let _e647 = hi_4;
    let _e648 = textureSampleLevel(localShadowMapTexture, localShadowMapSampler, _e647, 0f);
    storedDepth = vec4<f32>(_e631.x, _e638.x, _e645.x, _e648.x);
    let _e651 = entersSurface_u0028_();
    lightEnters_2 = _e651;
    let _e652 = lightEnters_2;
    if _e652 {
        let _e654 = cell_2[1u];
        let _e657 = cell_2[0u];
        param_209 = ((6i * _e654) + _e657);
        let _e659 = localShadowMatrix_u0028_i1_u003b((&param_209));
        m_1 = _e659;
        let _e662 = m_1[0][2u];
        let _e665 = m_1[1][2u];
        let _e668 = m_1[2][2u];
        alongZ = vec3<f32>(_e662, _e665, _e668);
        let _e672 = m_1[0][3u];
        let _e675 = m_1[1][3u];
        let _e678 = m_1[2][3u];
        alongW = vec3<f32>(_e672, _e675, _e678);
        let _e680 = alongZ;
        let _e681 = alongW;
        let _e683 = alongW;
        let _e684 = alongW;
        slope_1 = (dot(_e680, _e681) / dot(_e683, _e684));
        let _e689 = m_1[3][2u];
        let _e690 = slope_1;
        let _e693 = m_1[3][3u];
        start_2 = (_e689 - (_e690 * _e693));
        let _e697 = clip_4[3u];
        let _e698 = start_2;
        let _e699 = storedDepth;
        let _e700 = slope_1;
        gap_4 = (vec4(_e697) - (vec4(_e698) / min((_e699 - vec4(_e700)), vec4<f32>(-0.000000001f, -0.000000001f, -0.000000001f, -0.000000001f))));
        let _e709 = gap_4[0u];
        param_210 = _e709;
        let _e710 = pastOccluder_u0028_f1_u003b((&param_210));
        a_7 = _e710;
        let _e712 = gap_4[1u];
        param_211 = _e712;
        let _e713 = pastOccluder_u0028_f1_u003b((&param_211));
        b_4 = _e713;
        let _e715 = gap_4[2u];
        param_212 = _e715;
        let _e716 = pastOccluder_u0028_f1_u003b((&param_212));
        c_10 = _e716;
        let _e718 = gap_4[3u];
        param_213 = _e718;
        let _e719 = pastOccluder_u0028_f1_u003b((&param_213));
        d_22 = _e719;
    } else {
        let _e720 = z_3;
        let _e722 = storedDepth[0u];
        a_7 = step(_e720, _e722);
        let _e724 = z_3;
        let _e726 = storedDepth[1u];
        b_4 = step(_e724, _e726);
        let _e728 = z_3;
        let _e730 = storedDepth[2u];
        c_10 = step(_e728, _e730);
        let _e732 = z_3;
        let _e734 = storedDepth[3u];
        d_22 = step(_e732, _e734);
    }
    let _e736 = a_7;
    let _e737 = b_4;
    let _e739 = f_8[0u];
    let _e741 = c_10;
    let _e742 = d_22;
    let _e744 = f_8[0u];
    let _e747 = f_8[1u];
    let _e749 = (*setting);
    return mix(mix(mix(_e736, _e737, _e739), mix(_e741, _e742, _e744), _e747), 1f, fract(_e749));
}

fn directBrdf_u0028_vf3_u003b_f1_u003b_f1_u003b_f1_u003b_vf3_u003b_vf3_u003b_vf3_u003b(base_4: ptr<function, vec3<f32>>, metallic_3: ptr<function, f32>, roughness_5: ptr<function, f32>, highlight_1: ptr<function, f32>, n_17: ptr<function, vec3<f32>>, v_9: ptr<function, vec3<f32>>, l_5: ptr<function, vec3<f32>>) -> vec3<f32> {
    var h_4: vec3<f32>;
    var param_214: vec3<f32>;
    var param_215: vec3<f32>;
    var nl_2: f32;
    var nv_2: f32;
    var nh_1: f32;
    var vh_1: f32;
    var alpha: f32;
    var a2_1: f32;
    var f_9: f32;
    var distribution: f32;
    var smith_1: f32;
    var specular: f32;
    var local_45: f32;
    var schlick_1: f32;
    var dielectric: vec3<f32>;
    var metal: vec3<f32>;

    let _e443 = (*v_9);
    let _e444 = (*l_5);
    param_214 = (_e443 + _e444);
    let _e446 = (*n_17);
    param_215 = _e446;
    let _e447 = unitOr_u0028_vf3_u003b_vf3_u003b((&param_214), (&param_215));
    h_4 = _e447;
    let _e448 = (*n_17);
    let _e449 = (*l_5);
    nl_2 = clamp(dot(_e448, _e449), 0f, 1f);
    let _e452 = (*n_17);
    let _e453 = (*v_9);
    nv_2 = clamp(dot(_e452, _e453), 0f, 1f);
    let _e456 = (*n_17);
    let _e457 = h_4;
    nh_1 = clamp(dot(_e456, _e457), 0f, 1f);
    let _e460 = (*v_9);
    let _e461 = h_4;
    vh_1 = clamp(dot(_e460, _e461), 0f, 1f);
    let _e464 = (*roughness_5);
    let _e465 = (*roughness_5);
    alpha = (_e464 * _e465);
    let _e467 = alpha;
    let _e468 = alpha;
    a2_1 = (_e467 * _e468);
    let _e470 = nh_1;
    let _e471 = nh_1;
    let _e474 = a2_1;
    let _e475 = nh_1;
    let _e477 = nh_1;
    f_9 = ((1f - (_e470 * _e471)) + ((_e474 * _e475) * _e477));
    let _e480 = a2_1;
    let _e481 = f_9;
    let _e483 = f_9;
    distribution = (_e480 / ((3.1415927f * _e481) * _e483));
    let _e486 = nl_2;
    let _e487 = nv_2;
    let _e488 = nv_2;
    let _e490 = a2_1;
    let _e493 = a2_1;
    let _e497 = nv_2;
    let _e498 = nl_2;
    let _e499 = nl_2;
    let _e501 = a2_1;
    let _e504 = a2_1;
    smith_1 = ((_e486 * sqrt((((_e487 * _e488) * (1f - _e490)) + _e493))) + (_e497 * sqrt((((_e498 * _e499) * (1f - _e501)) + _e504))));
    let _e509 = smith_1;
    if (_e509 > 0f) {
        let _e511 = (*highlight_1);
        let _e512 = distribution;
        let _e514 = smith_1;
        local_45 = ((_e511 * _e512) * (0.5f / _e514));
    } else {
        local_45 = 0f;
    }
    let _e517 = local_45;
    specular = _e517;
    let _e518 = vh_1;
    schlick_1 = pow((1f - _e518), 5f);
    let _e521 = (*base_4);
    let _e524 = specular;
    let _e526 = schlick_1;
    dielectric = mix((_e521 / vec3(3.1415927f)), vec3(_e524), vec3((0.04f + (0.96f * _e526))));
    let _e531 = (*base_4);
    let _e532 = schlick_1;
    let _e535 = specular;
    metal = (mix(_e531, vec3<f32>(1f, 1f, 1f), vec3(_e532)) * _e535);
    let _e537 = nl_2;
    let _e539 = dielectric;
    let _e540 = metal;
    let _e541 = (*metallic_3);
    return (mix(_e539, _e540, vec3(_e541)) * (3.1415927f * _e537));
}

fn skinShadow_u0028_f1_u003b_vf3_u003b(shadow_1: ptr<function, f32>, scatter: ptr<function, vec3<f32>>) -> vec3<f32> {
    var mostScatter: f32;

    let _e423 = (*scatter)[0u];
    let _e425 = (*scatter)[1u];
    let _e427 = (*scatter)[2u];
    mostScatter = max(_e423, max(_e425, _e427));
    let _e430 = (*shadow_1);
    let _e433 = mostScatter;
    let _e434 = (*scatter);
    return pow(vec3(max(_e430, 0.00001f)), clamp((vec3(_e433) / max(_e434, vec3<f32>(0.001f, 0.001f, 0.001f))), vec3(1f), vec3(3f)));
}

fn skinLight_u0028_vf3_u003b_f1_u003b_f1_u003b_vf3_u003b_vf3_u003b_vf3_u003b_vf3_u003b_vf3_u003b(base_5: ptr<function, vec3<f32>>, roughness_6: ptr<function, f32>, highlight_2: ptr<function, f32>, scatter_1: ptr<function, vec3<f32>>, n_18: ptr<function, vec3<f32>>, smoothNormal: ptr<function, vec3<f32>>, v_10: ptr<function, vec3<f32>>, l_6: ptr<function, vec3<f32>>) -> vec3<f32> {
    var h_5: vec3<f32>;
    var param_216: vec3<f32>;
    var param_217: vec3<f32>;
    var facing_1: vec3<f32>;
    var wrapLight: vec3<f32>;
    var wrapDiffuse: vec3<f32>;
    var fresnel: f32;
    var param_218: vec3<f32>;
    var param_219: f32;
    var param_220: f32;
    var param_221: f32;
    var param_222: vec3<f32>;
    var param_223: vec3<f32>;
    var param_224: vec3<f32>;

    let _e441 = (*v_10);
    let _e442 = (*l_6);
    param_216 = (_e441 + _e442);
    let _e444 = (*n_18);
    param_217 = _e444;
    let _e445 = unitOr_u0028_vf3_u003b_vf3_u003b((&param_216), (&param_217));
    h_5 = _e445;
    let _e446 = (*n_18);
    let _e447 = (*l_6);
    let _e450 = (*smoothNormal);
    let _e451 = (*l_6);
    let _e454 = (*scatter_1);
    facing_1 = mix(vec3(dot(_e446, _e447)), vec3(dot(_e450, _e451)), min((_e454 * 2f), vec3<f32>(1f, 1f, 1f)));
    let _e458 = facing_1;
    let _e459 = (*scatter_1);
    let _e461 = (*scatter_1);
    wrapLight = clamp(((_e458 + _e459) / (vec3(1f) + _e461)), vec3(0f), vec3(1f));
    let _e468 = wrapLight;
    let _e470 = (*scatter_1);
    let _e474 = (*scatter_1);
    let _e478 = (*scatter_1);
    wrapDiffuse = ((pow(max(_e468, vec3<f32>(0.00001f, 0.00001f, 0.00001f)), (vec3(1f) + _e470)) * (vec3(2f) + _e474)) / (vec3(2f) + (_e478 * 2f)));
    let _e483 = (*v_10);
    let _e484 = h_5;
    fresnel = (0.04f + (0.96f * pow((1f - clamp(dot(_e483, _e484), 0f, 1f)), 5f)));
    let _e491 = (*base_5);
    let _e492 = fresnel;
    let _e495 = wrapDiffuse;
    param_218 = vec3<f32>(0f, 0f, 0f);
    param_219 = 0f;
    let _e497 = (*roughness_6);
    param_220 = _e497;
    let _e498 = (*highlight_2);
    param_221 = _e498;
    let _e499 = (*n_18);
    param_222 = _e499;
    let _e500 = (*v_10);
    param_223 = _e500;
    let _e501 = (*l_6);
    param_224 = _e501;
    let _e502 = directBrdf_u0028_vf3_u003b_f1_u003b_f1_u003b_f1_u003b_vf3_u003b_vf3_u003b_vf3_u003b((&param_218), (&param_219), (&param_220), (&param_221), (&param_222), (&param_223), (&param_224));
    return (((_e491 * (1f - _e492)) * _e495) + _e502);
}

fn strandLobe_u0028_f1_u003b_f1_u003b(width_1: ptr<function, f32>, offset_13: ptr<function, f32>) -> f32 {
    let _e421 = (*width_1);
    let _e423 = (*offset_13);
    let _e425 = (*offset_13);
    let _e427 = (*width_1);
    let _e428 = (*width_1);
    return ((0.3989423f / _e421) * exp((((-0.5f * _e423) * _e425) / (_e427 * _e428))));
}

fn strandLight_u0028_vf3_u003b_f1_u003b_f1_u003b_vf3_u003b_vf3_u003b_vf3_u003b_f1_u003b(base_6: ptr<function, vec3<f32>>, roughness_7: ptr<function, f32>, highlight_3: ptr<function, f32>, t_4: ptr<function, vec3<f32>>, v_11: ptr<function, vec3<f32>>, l_7: ptr<function, vec3<f32>>, shadow_2: ptr<function, f32>) -> vec3<f32> {
    var sinL: f32;
    var sinV: f32;
    var cosD: f32;
    var lAcross: vec3<f32>;
    var vAcross: vec3<f32>;
    var cosPhi: f32;
    var cosHalf: f32;
    var width_2: f32;
    var scaleLean: f32;
    var sinSum: f32;
    var grazeWeight: f32;
    var hairPigment: vec3<f32>;
    var light_7: vec3<f32>;
    var param_225: f32;
    var param_226: f32;
    var bentIndex: f32;
    var h_6: f32;
    var passIn: f32;
    var passOnce: vec3<f32>;
    var param_227: f32;
    var param_228: f32;
    var edge_3: f32;
    var param_229: f32;
    var param_230: f32;
    var facing_2: vec3<f32>;
    var param_231: vec3<f32>;
    var param_232: vec3<f32>;
    var wrapLight_1: f32;
    var pigmentLuma: f32;

    let _e455 = (*t_4);
    let _e456 = (*l_7);
    sinL = clamp(dot(_e455, _e456), -1f, 1f);
    let _e459 = (*t_4);
    let _e460 = (*v_11);
    sinV = clamp(dot(_e459, _e460), -1f, 1f);
    let _e463 = sinV;
    let _e465 = sinL;
    cosD = cos((0.5f * abs((asin(_e463) - asin(_e465)))));
    let _e471 = (*l_7);
    let _e472 = sinL;
    let _e473 = (*t_4);
    lAcross = (_e471 - (_e473 * _e472));
    let _e476 = (*v_11);
    let _e477 = sinV;
    let _e478 = (*t_4);
    vAcross = (_e476 - (_e478 * _e477));
    let _e481 = lAcross;
    let _e482 = vAcross;
    let _e484 = lAcross;
    let _e485 = lAcross;
    let _e487 = vAcross;
    let _e488 = vAcross;
    cosPhi = (dot(_e481, _e482) * inverseSqrt(((dot(_e484, _e485) * dot(_e487, _e488)) + 0.000001f)));
    let _e494 = cosPhi;
    cosHalf = sqrt(clamp((0.5f + (0.5f * _e494)), 0f, 1f));
    let _e499 = (*roughness_7);
    let _e500 = (*roughness_7);
    width_2 = max((_e499 * _e500), 0.03f);
    let _e505 = unnamed.drawFiber[1u];
    scaleLean = _e505;
    let _e506 = sinL;
    let _e507 = sinV;
    sinSum = (_e506 + _e507);
    let _e509 = (*v_11);
    let _e510 = (*l_7);
    grazeWeight = pow((1f - sqrt(clamp((0.5f + (0.5f * dot(_e509, _e510))), 0f, 1f))), 5f);
    let _e518 = (*base_6);
    hairPigment = clamp(_e518, vec3<f32>(0.001f, 0.001f, 0.001f), vec3<f32>(1f, 1f, 1f));
    let _e520 = (*highlight_3);
    let _e521 = sinSum;
    let _e522 = scaleLean;
    let _e525 = width_2;
    param_225 = _e525;
    param_226 = (_e521 + (2f * _e522));
    let _e526 = strandLobe_u0028_f1_u003b_f1_u003b((&param_225), (&param_226));
    let _e529 = cosHalf;
    let _e531 = grazeWeight;
    light_7 = vec3(((((_e520 * _e526) * 0.25f) * _e529) * (0.0465f + (0.9535f * _e531))));
    let _e536 = cosD;
    let _e538 = cosD;
    bentIndex = ((1.19f / _e536) + (0.36f * _e538));
    let _e541 = cosPhi;
    let _e544 = bentIndex;
    let _e547 = cosHalf;
    h_6 = ((1f + ((0.6f - (0.8f * _e541)) / _e544)) * _e547);
    let _e549 = cosD;
    let _e550 = h_6;
    let _e551 = h_6;
    passIn = (1f - (0.0465f + (0.9535f * pow((1f - (_e549 * sqrt(clamp((1f - (_e550 * _e551)), 0f, 1f)))), 5f))));
    let _e562 = hairPigment;
    let _e563 = h_6;
    let _e564 = h_6;
    let _e566 = bentIndex;
    let _e567 = bentIndex;
    let _e574 = cosD;
    passOnce = pow(_e562, vec3(((0.5f * sqrt(clamp((1f - ((_e563 * _e564) / (_e566 * _e567))), 0f, 1f))) / _e574)));
    let _e580 = unnamed.drawFiber[0u];
    let _e581 = width_2;
    let _e583 = sinSum;
    let _e584 = scaleLean;
    param_227 = (0.5f * _e581);
    param_228 = (_e583 - _e584);
    let _e586 = strandLobe_u0028_f1_u003b_f1_u003b((&param_227), (&param_228));
    let _e588 = cosPhi;
    let _e593 = passIn;
    let _e595 = passIn;
    let _e597 = passOnce;
    let _e599 = light_7;
    light_7 = (_e599 + (_e597 * ((((_e580 * _e586) * exp(((-3.65f * _e588) - 3.98f))) * _e593) * _e595)));
    let _e601 = cosD;
    edge_3 = (1f - (0.0465f + (0.9535f * pow((1f - (0.5f * _e601)), 5f))));
    let _e608 = (*highlight_3);
    let _e609 = width_2;
    let _e611 = sinSum;
    let _e612 = scaleLean;
    param_229 = (2f * _e609);
    param_230 = (_e611 - (4f * _e612));
    let _e615 = strandLobe_u0028_f1_u003b_f1_u003b((&param_229), (&param_230));
    let _e617 = cosPhi;
    let _e622 = edge_3;
    let _e624 = edge_3;
    let _e626 = edge_3;
    let _e629 = hairPigment;
    let _e630 = cosD;
    let _e635 = light_7;
    light_7 = (_e635 + (pow(_e629, vec3((0.8f / _e630))) * (((((_e608 * _e615) * exp(((17f * _e617) - 16.78f))) * _e622) * _e624) * (1f - _e626))));
    let _e637 = vAcross;
    param_231 = _e637;
    let _e638 = (*v_11);
    param_232 = _e638;
    let _e639 = unitOr_u0028_vf3_u003b_vf3_u003b((&param_231), (&param_232));
    facing_2 = _e639;
    let _e640 = facing_2;
    let _e641 = (*l_7);
    wrapLight_1 = clamp(((dot(_e640, _e641) + 1f) * 0.25f), 0f, 1f);
    let _e646 = hairPigment;
    pigmentLuma = max(dot(_e646, vec3<f32>(0.2126f, 0.7152f, 0.0722f)), 0.001f);
    let _e649 = hairPigment;
    let _e651 = wrapLight_1;
    let _e655 = hairPigment;
    let _e656 = pigmentLuma;
    let _e659 = (*shadow_2);
    let _e664 = light_7;
    light_7 = (_e664 + (((sqrt(_e649) * _e651) / vec3(3.1415927f)) * pow((_e655 / vec3(_e656)), vec3((1f - _e659)))));
    let _e666 = light_7;
    return (max(_e666, vec3<f32>(0f, 0f, 0f)) * 3.1415927f);
}

fn ripples_u0028_vf2_u003b_f1_u003b(xz_1: ptr<function, vec2<f32>>, time_2: ptr<function, f32>) -> vec2<f32> {
    var slope_2: vec2<f32>;
    var layer_6: i32;
    var p_15: vec2<f32>;
    var cell_3: vec2<f32>;
    var seed: f32;
    var param_233: vec2<f32>;
    var center_2: vec2<f32>;
    var param_234: vec2<f32>;
    var age: f32;
    var d_23: vec2<f32>;
    var r_3: f32;
    var ring: f32;
    var wave: f32;
    var local_46: vec2<f32>;

    slope_2 = vec2<f32>(0f, 0f);
    layer_6 = 0i;
    loop {
        let _e435 = layer_6;
        if (_e435 < 2i) {
            let _e437 = (*xz_1);
            let _e439 = layer_6;
            let _e442 = layer_6;
            p_15 = ((_e437 * 3.1f) + vec2<f32>((f32(_e439) * 17.3f), (f32(_e442) * 7.9f)));
            let _e447 = p_15;
            cell_3 = floor(_e447);
            let _e449 = cell_3;
            let _e450 = layer_6;
            param_233 = (_e449 + vec2((f32(_e450) * 31f)));
            let _e455 = hash21_u0028_vf2_u003b((&param_233));
            seed = _e455;
            let _e456 = cell_3;
            let _e459 = seed;
            let _e460 = cell_3;
            param_234 = (_e460 + vec2(5.7f));
            let _e463 = hash21_u0028_vf2_u003b((&param_234));
            center_2 = ((_e456 + vec2(0.25f)) + (vec2<f32>(_e459, _e463) * 0.5f));
            let _e467 = (*time_2);
            let _e469 = seed;
            age = fract(((_e467 * 1.1f) + (_e469 * 7.3f)));
            let _e473 = p_15;
            let _e474 = center_2;
            d_23 = (_e473 - _e474);
            let _e476 = d_23;
            r_3 = length(_e476);
            let _e478 = r_3;
            let _e479 = age;
            ring = (_e478 - (_e479 * 0.45f));
            let _e482 = ring;
            let _e485 = ring;
            let _e487 = ring;
            let _e492 = age;
            wave = ((sin((_e482 * 42f)) * exp(((-(_e485) * _e487) * 160f))) * (1f - _e492));
            let _e495 = r_3;
            if (_e495 > 0.0001f) {
                let _e497 = d_23;
                let _e498 = r_3;
                let _e501 = wave;
                local_46 = ((_e497 / vec2(_e498)) * _e501);
            } else {
                local_46 = vec2<f32>(0f, 0f);
            }
            let _e503 = local_46;
            let _e504 = slope_2;
            slope_2 = (_e504 + _e503);
            continue;
        } else {
            break;
        }
        continuing {
            let _e506 = layer_6;
            layer_6 = (_e506 + 1i);
        }
    }
    let _e508 = slope_2;
    return (_e508 * 0.5f);
}

fn applyWeather_u0028_vf3_u003b_f1_u003b_f1_u003b_f1_u003b_vf3_u003b_vf3_u003b(base_7: ptr<function, vec3<f32>>, metallic_4: ptr<function, f32>, roughness_8: ptr<function, f32>, ao_2: ptr<function, f32>, n_19: ptr<function, vec3<f32>>, geometric: ptr<function, vec3<f32>>) {
    var boxes: f32;
    var param_235: vec3<f32>;
    var cover_3: f32;
    var param_236: vec3<f32>;
    var param_237: vec3<f32>;
    var param_238: i32;
    var wet: f32;
    var snow: f32;
    var param_239: vec3<f32>;
    var param_240: vec3<f32>;
    var param_241: i32;
    var puddles: f32;
    var rings: f32;
    var up_1: f32;
    var xz_2: vec2<f32>;
    var pattern: f32;
    var param_242: vec2<f32>;
    var param_243: vec2<f32>;
    var param_244: vec2<f32>;
    var w_1: f32;
    var water: f32;
    var slope_3: vec2<f32>;
    var local_47: vec2<f32>;
    var param_245: vec2<f32>;
    var param_246: f32;
    var level: f32;
    var lying: f32;
    var param_247: vec2<f32>;

    let _e453 = world_1;
    param_235 = _e453;
    let _e454 = shelterCover_u0028_vf3_u003b((&param_235));
    boxes = _e454;
    let _e455 = boxes;
    let _e456 = world_1;
    param_236 = _e456;
    let _e457 = (*geometric);
    param_237 = _e457;
    param_238 = 0i;
    let _e458 = mapCover_u0028_vf3_u003b_vf3_u003b_i1_u003b((&param_236), (&param_237), (&param_238));
    cover_3 = max(_e455, _e458);
    let _e463 = unnamed_1.weatherData[0i][0u];
    let _e467 = unnamed_1.weatherData[1i][0u];
    let _e468 = cover_3;
    wet = mix(_e463, _e467, _e468);
    snow = 0f;
    let _e473 = unnamed_1.weatherData[0i][2u];
    let _e477 = unnamed_1.weatherData[1i][1u];
    if ((_e473 + _e477) > 0f) {
        let _e483 = unnamed_1.weatherData[0i][2u];
        let _e487 = unnamed_1.weatherData[1i][1u];
        let _e488 = boxes;
        let _e489 = world_1;
        param_239 = _e489;
        let _e490 = (*geometric);
        param_240 = _e490;
        param_241 = 1i;
        let _e491 = mapCover_u0028_vf3_u003b_vf3_u003b_i1_u003b((&param_239), (&param_240), (&param_241));
        snow = mix(_e483, _e487, max(_e488, _e491));
    }
    let _e497 = unnamed_1.weatherData[0i][1u];
    let _e498 = cover_3;
    puddles = (_e497 * (1f - _e498));
    let _e504 = unnamed_1.weatherData[20i][3u];
    let _e505 = cover_3;
    rings = (_e504 * (1f - _e505));
    let _e509 = (*geometric)[1u];
    up_1 = clamp(_e509, 0f, 1f);
    let _e511 = world_1;
    let _e516 = unnamed_1.weatherData[2i][3u];
    xz_2 = (_e511.xz / vec2(max(_e516, 0.001f)));
    let _e520 = xz_2;
    param_242 = _e520;
    let _e521 = noise2_u0028_vf2_u003b((&param_242));
    let _e523 = xz_2;
    param_243 = ((_e523 * 2.7f) + vec2(3.1f));
    let _e527 = noise2_u0028_vf2_u003b((&param_243));
    let _e530 = xz_2;
    param_244 = ((_e530 * 7.3f) + vec2(1.7f));
    let _e534 = noise2_u0028_vf2_u003b((&param_244));
    pattern = (((0.62f * _e521) + (0.26f * _e527)) + (0.12f * _e534));
    let _e537 = wet;
    if (_e537 > 0f) {
        let _e539 = wet;
        let _e540 = up_1;
        let _e544 = pattern;
        w_1 = ((_e539 * (0.45f + (0.55f * _e540))) * (0.85f + (0.3f * _e544)));
        let _e548 = w_1;
        w_1 = clamp(_e548, 0f, 1f);
        let _e550 = w_1;
        let _e552 = (*metallic_4);
        let _e556 = (*base_7);
        (*base_7) = (_e556 * (1f - ((0.5f * _e550) * (1f - _e552))));
        let _e558 = (*roughness_8);
        let _e559 = (*roughness_8);
        let _e561 = w_1;
        (*roughness_8) = mix(_e558, min(_e559, 0.12f), _e561);
    }
    let _e563 = puddles;
    let _e565 = up_1;
    if ((_e563 > 0f) && (_e565 > 0.9f)) {
        let _e568 = puddles;
        let _e571 = puddles;
        let _e574 = pattern;
        let _e577 = up_1;
        water = (smoothstep(((1f - _e568) - 0.04f), ((1f - _e571) + 0.04f), (1f - _e574)) * smoothstep(0.9f, 0.97f, _e577));
        let _e580 = water;
        let _e582 = (*metallic_4);
        let _e586 = (*base_7);
        (*base_7) = (_e586 * (1f - ((0.35f * _e580) * (1f - _e582))));
        let _e588 = (*metallic_4);
        let _e589 = water;
        (*metallic_4) = mix(_e588, 0f, _e589);
        let _e591 = (*roughness_8);
        let _e592 = water;
        (*roughness_8) = mix(_e591, 0.02f, _e592);
        let _e594 = (*ao_2);
        let _e595 = water;
        (*ao_2) = mix(_e594, 1f, _e595);
        let _e597 = rings;
        if (_e597 > 0f) {
            let _e599 = rings;
            let _e600 = world_1;
            param_245 = _e600.xz;
            let _e604 = unnamed.camera[3u];
            param_246 = _e604;
            let _e605 = ripples_u0028_vf2_u003b_f1_u003b((&param_245), (&param_246));
            local_47 = (_e605 * _e599);
        } else {
            local_47 = vec2<f32>(0f, 0f);
        }
        let _e607 = local_47;
        slope_3 = _e607;
        let _e608 = (*n_19);
        let _e610 = slope_3[0u];
        let _e613 = slope_3[1u];
        let _e617 = water;
        (*n_19) = normalize(mix(_e608, normalize(vec3<f32>(-(_e610), 1f, -(_e613))), vec3(_e617)));
    }
    let _e621 = snow;
    if (_e621 > 0f) {
        let _e623 = up_1;
        level = smoothstep(0.35f, 0.8f, _e623);
        let _e625 = level;
        let _e626 = snow;
        let _e629 = snow;
        let _e632 = pattern;
        let _e635 = world_1;
        param_247 = (_e635.xz * 9.1f);
        let _e638 = noise2_u0028_vf2_u003b((&param_247));
        lying = (_e625 * smoothstep(((1f - _e626) - 0.1f), ((1f - _e629) + 0.1f), ((1f - (0.5f * _e632)) - (0.5f * _e638))));
        let _e643 = lying;
        snowCover = _e643;
        let _e644 = (*base_7);
        let _e645 = lying;
        (*base_7) = mix(_e644, vec3<f32>(0.88f, 0.9f, 0.93f), vec3(_e645));
        let _e648 = (*metallic_4);
        let _e649 = lying;
        (*metallic_4) = mix(_e648, 0f, _e649);
        let _e651 = (*roughness_8);
        let _e652 = lying;
        (*roughness_8) = mix(_e651, 0.7f, _e652);
        let _e654 = (*ao_2);
        let _e655 = lying;
        (*ao_2) = mix(_e654, 1f, _e655);
        let _e657 = (*n_19);
        let _e658 = (*geometric);
        let _e659 = lying;
        (*n_19) = normalize(mix(_e657, _e658, vec3(_e659)));
    }
    return;
}

fn strandAxis_u0028_vf3_u003b_vf3_u003b(dpdx_4: ptr<function, vec3<f32>>, dpdy_4: ptr<function, vec3<f32>>) -> vec3<f32> {
    var uvX: vec2<f32>;
    var uvY: vec2<f32>;
    var det_1: f32;
    var param_248: vec3<f32>;
    var param_249: vec3<f32>;

    let _e426 = coord_1;
    let _e427 = dpdx(_e426);
    uvX = _e427;
    let _e428 = coord_1;
    let _e429 = dpdy(_e428);
    uvY = _e429;
    let _e431 = uvX[0u];
    let _e433 = uvY[1u];
    let _e436 = uvX[1u];
    let _e438 = uvY[0u];
    det_1 = ((_e431 * _e433) - (_e436 * _e438));
    let _e441 = (*dpdy_4);
    let _e443 = uvX[0u];
    let _e445 = (*dpdx_4);
    let _e447 = uvY[0u];
    let _e450 = det_1;
    param_248 = (((_e441 * _e443) - (_e445 * _e447)) * select(1f, -1f, (_e450 < 0f)));
    param_249 = vec3<f32>(0f, 1f, 0f);
    let _e454 = unitOr_u0028_vf3_u003b_vf3_u003b((&param_248), (&param_249));
    return _e454;
}

fn mappedNormal_u0028_vf3_u003b_vf3_u003b(n_20: ptr<function, vec3<f32>>, sampleRGB: ptr<function, vec3<f32>>) -> vec3<f32> {
    var dx: vec3<f32>;
    var dy: vec3<f32>;
    var uvX_1: vec2<f32>;
    var uvY_1: vec2<f32>;
    var det_2: f32;
    var du: vec3<f32>;
    var dv: vec3<f32>;
    var tangent: vec3<f32>;
    var bitangent: vec3<f32>;
    var handedness: f32;
    var local_48: vec3<f32>;
    var param_250: vec3<f32>;
    var param_251: vec3<f32>;

    let _e434 = world_1;
    let _e435 = dpdx(_e434);
    dx = _e435;
    let _e436 = world_1;
    let _e437 = dpdy(_e436);
    dy = _e437;
    let _e438 = coord_1;
    let _e439 = dpdx(_e438);
    uvX_1 = _e439;
    let _e440 = coord_1;
    let _e441 = dpdy(_e440);
    uvY_1 = _e441;
    let _e443 = uvX_1[0u];
    let _e445 = uvY_1[1u];
    let _e448 = uvX_1[1u];
    let _e450 = uvY_1[0u];
    det_2 = ((_e443 * _e445) - (_e448 * _e450));
    let _e453 = det_2;
    let _e454 = det_2;
    let _e456 = uvX_1;
    let _e457 = uvX_1;
    let _e460 = uvY_1;
    let _e461 = uvY_1;
    if ((_e453 * _e454) <= ((0.0000000001f * dot(_e456, _e457)) * dot(_e460, _e461))) {
        let _e465 = (*n_20);
        return _e465;
    }
    let _e466 = dx;
    let _e468 = uvY_1[1u];
    let _e470 = dy;
    let _e472 = uvX_1[1u];
    let _e475 = det_2;
    du = (((_e466 * _e468) - (_e470 * _e472)) * sign(_e475));
    let _e478 = dy;
    let _e480 = uvX_1[0u];
    let _e482 = dx;
    let _e484 = uvY_1[0u];
    let _e487 = det_2;
    dv = (((_e478 * _e480) - (_e482 * _e484)) * sign(_e487));
    let _e490 = du;
    let _e491 = (*n_20);
    let _e492 = (*n_20);
    let _e493 = du;
    tangent = (_e490 - (_e491 * dot(_e492, _e493)));
    let _e497 = tangent;
    let _e498 = tangent;
    let _e500 = du;
    let _e501 = du;
    if (dot(_e497, _e498) <= (0.0000000001f * dot(_e500, _e501))) {
        let _e505 = (*n_20);
        return _e505;
    }
    let _e506 = tangent;
    tangent = normalize(_e506);
    let _e508 = (*n_20);
    let _e509 = tangent;
    bitangent = cross(_e508, _e509);
    let _e511 = bitangent;
    let _e512 = dv;
    handedness = dot(_e511, _e512);
    let _e514 = handedness;
    let _e515 = handedness;
    let _e517 = dv;
    let _e518 = dv;
    if ((_e514 * _e515) <= (0.0000000001f * dot(_e517, _e518))) {
        let _e522 = (*n_20);
        return _e522;
    }
    let _e523 = (*sampleRGB);
    local_48 = ((_e523 * 2f) - vec3(1f));
    let _e529 = unnamed.emissionNormal[3u];
    let _e530 = local_48;
    let _e532 = (_e530.xy * _e529);
    local_48[0u] = _e532.x;
    local_48[1u] = _e532.y;
    let _e537 = tangent;
    let _e539 = local_48[0u];
    let _e541 = bitangent;
    let _e542 = handedness;
    let _e546 = local_48[1u];
    let _e549 = (*n_20);
    let _e551 = local_48[2u];
    param_250 = (((_e537 * _e539) + ((_e541 * sign(_e542)) * _e546)) + (_e549 * _e551));
    let _e554 = (*n_20);
    param_251 = _e554;
    let _e555 = unitOr_u0028_vf3_u003b_vf3_u003b((&param_250), (&param_251));
    return _e555;
}

fn physicalColor_u0028_() -> vec4<f32> {
    var base_8: vec4<f32>;
    var emission: vec3<f32>;
    var orm: vec3<f32>;
    var n_21: vec3<f32>;
    var param_252: vec3<f32>;
    var param_253: vec3<f32>;
    var dpdx_5: vec3<f32>;
    var dpdy_5: vec3<f32>;
    var depthSlope_2: vec2<f32>;
    var tile_3: vec2<f32>;
    var edge_4: vec2<f32>;
    var uv_10: vec2<f32>;
    var colorMap: vec4<f32>;
    var param_254: vec3<f32>;
    var param_255: vec3<f32>;
    var param_256: vec3<f32>;
    var param_257: vec3<f32>;
    var strand: vec3<f32>;
    var isStrand: bool;
    var local_49: vec3<f32>;
    var param_258: vec3<f32>;
    var param_259: vec3<f32>;
    var param_260: vec3<f32>;
    var param_261: vec3<f32>;
    var scatter_2: vec3<f32>;
    var metallic_5: f32;
    var roughness_9: f32;
    var ao_3: f32;
    var thin: vec3<f32>;
    var weather: bool;
    var b_5: vec3<f32>;
    var param_262: vec3<f32>;
    var param_263: vec3<f32>;
    var param_264: vec3<f32>;
    var param_265: f32;
    var param_266: f32;
    var param_267: f32;
    var param_268: vec3<f32>;
    var param_269: vec3<f32>;
    var shadedBase: vec3<f32>;
    var isSoft: bool;
    var smoothNormal_1: vec3<f32>;
    var param_270: vec3<f32>;
    var param_271: vec3<f32>;
    var translucent: bool;
    var farBase: vec3<f32>;
    var v_12: vec3<f32>;
    var param_272: vec3<f32>;
    var param_273: vec3<f32>;
    var l_8: vec3<f32>;
    var param_274: vec3<f32>;
    var param_275: vec3<f32>;
    var local_50: vec3<f32>;
    var param_276: vec3<f32>;
    var param_277: vec3<f32>;
    var param_278: vec3<f32>;
    var param_279: vec3<f32>;
    var shadow_3: f32;
    var direct_1: vec3<f32>;
    var param_280: vec3<f32>;
    var param_281: vec3<f32>;
    var local_51: f32;
    var param_282: vec3<f32>;
    var param_283: vec3<f32>;
    var param_284: vec3<f32>;
    var param_285: vec2<f32>;
    var param_286: f32;
    var param_287: vec3<f32>;
    var param_288: f32;
    var param_289: f32;
    var param_290: vec3<f32>;
    var param_291: vec3<f32>;
    var param_292: vec3<f32>;
    var param_293: f32;
    var param_294: vec3<f32>;
    var param_295: f32;
    var param_296: f32;
    var param_297: vec3<f32>;
    var param_298: vec3<f32>;
    var param_299: vec3<f32>;
    var param_300: vec3<f32>;
    var param_301: vec3<f32>;
    var param_302: f32;
    var param_303: vec3<f32>;
    var param_304: vec3<f32>;
    var param_305: f32;
    var param_306: f32;
    var param_307: f32;
    var param_308: vec3<f32>;
    var param_309: vec3<f32>;
    var param_310: vec3<f32>;
    var first_3: i32;
    var count_5: i32;
    var clustered: bool;
    var grid_3: vec4<f32>;
    var slices: vec4<f32>;
    var ndc_7: vec2<f32>;
    var tile_4: vec2<i32>;
    var range_3: f32;
    var slice: i32;
    var local_52: i32;
    var cluster: i32;
    var ranges: vec4<f32>;
    var param_311: i32;
    var entry: vec2<f32>;
    var local_53: vec2<f32>;
    var k_4: i32;
    var item: i32;
    var i_8: i32;
    var param_312: i32;
    var offset_14: i32;
    var source: vec4<f32>;
    var param_313: i32;
    var intensity_1: vec4<f32>;
    var param_314: i32;
    var delta_1: vec3<f32>;
    var d2_: f32;
    var r2_: f32;
    var toward: vec3<f32>;
    var spot_1: bool;
    var isArea: bool;
    var lampMore: vec4<f32>;
    var areaSide_2: vec4<f32>;
    var areaRise_2: vec4<f32>;
    var moreAt: i32;
    var param_315: i32;
    var param_316: i32;
    var param_317: i32;
    var litThrough: bool;
    var ratio: f32;
    var cutoff: f32;
    var attenuation: f32;
    var cone: vec4<f32>;
    var param_318: i32;
    var settings_1: vec4<f32>;
    var param_319: i32;
    var shadowSpread_1: f32;
    var angle: f32;
    var seen_1: f32;
    var param_320: f32;
    var param_321: bool;
    var param_322: vec3<f32>;
    var param_323: vec3<f32>;
    var param_324: f32;
    var param_325: f32;
    var param_326: i32;
    var param_327: i32;
    var param_328: vec3<f32>;
    var lampHighlight: vec3<f32>;
    var areaArriving: vec3<f32>;
    var param_329: vec3<f32>;
    var param_330: vec3<f32>;
    var param_331: vec3<f32>;
    var solidAngle_1: f32;
    var areaUpright: f32;
    var areaRisen: f32;
    var param_332: f32;
    var param_333: f32;
    var param_334: vec3<f32>;
    var param_335: f32;
    var param_336: f32;
    var param_337: f32;
    var param_338: vec3<f32>;
    var param_339: vec3<f32>;
    var param_340: vec3<f32>;
    var param_341: vec3<f32>;
    var param_342: vec3<f32>;
    var param_343: vec3<f32>;
    var param_344: f32;
    var areaLeaning: vec3<f32>;
    var areaTilt: f32;
    var reflected: vec3<f32>;
    var param_345: vec3<f32>;
    var param_346: f32;
    var param_347: f32;
    var param_348: vec3<f32>;
    var param_349: vec3<f32>;
    var param_350: vec3<f32>;
    var param_351: f32;
    var param_352: vec3<f32>;
    var param_353: f32;
    var param_354: f32;
    var param_355: vec3<f32>;
    var param_356: vec3<f32>;
    var param_357: vec3<f32>;
    var param_358: vec3<f32>;
    var param_359: vec3<f32>;
    var param_360: f32;
    var param_361: vec3<f32>;
    var param_362: vec3<f32>;
    var param_363: f32;
    var param_364: f32;
    var param_365: f32;
    var param_366: vec3<f32>;
    var param_367: vec3<f32>;
    var param_368: vec3<f32>;
    var ambient_1: vec3<f32>;
    var local_54: f32;
    var reflection_2: vec3<f32>;
    var param_369: vec3<f32>;
    var param_370: f32;
    var param_371: f32;
    var param_372: f32;
    var param_373: vec3<f32>;
    var param_374: vec3<f32>;
    var param_375: vec3<f32>;
    var behind_1: vec3<f32>;
    var mirrored: vec3<f32>;
    var param_376: vec3<f32>;
    var param_377: f32;
    var param_378: f32;
    var param_379: f32;
    var param_380: vec3<f32>;
    var param_381: vec3<f32>;
    var param_382: vec3<f32>;
    var flash_1: vec3<f32>;
    var param_383: vec3<f32>;
    var param_384: f32;
    var param_385: f32;
    var param_386: vec3<f32>;
    var view_1: i32;
    var param_387: i32;
    var param_388: vec3<f32>;
    var param_389: vec3<f32>;
    var param_390: f32;
    var param_391: vec3<f32>;
    var param_392: vec3<f32>;
    var param_393: vec3<f32>;
    var param_394: f32;
    var radiance: vec3<f32>;
    var param_395: vec3<f32>;
    var param_396: vec3<f32>;
    var phi_7988_: bool;
    var phi_8044_: bool;
    var phi_8149_: bool;
    var phi_8157_: bool;
    var phi_8169_: bool;
    var phi_8184_: bool;

    let _e652 = unnamed.baseFactor;
    let _e653 = albedo_1;
    base_8 = (_e652 * _e653);
    let _e656 = unnamed.emissionNormal;
    emission = _e656.xyz;
    orm = vec3<f32>(1f, 1f, 1f);
    let _e658 = surfaceNormal_1;
    param_252 = _e658;
    param_253 = vec3<f32>(0f, 1f, 0f);
    let _e659 = unitOr_u0028_vf3_u003b_vf3_u003b((&param_252), (&param_253));
    n_21 = _e659;
    let _e660 = world_1;
    let _e661 = dpdx(_e660);
    dpdx_5 = _e661;
    let _e662 = world_1;
    let _e663 = dpdy(_e662);
    dpdy_5 = _e663;
    let _e665 = gl_FragCoord_1[2u];
    let _e666 = dpdx(_e665);
    let _e668 = gl_FragCoord_1[2u];
    let _e669 = dpdy(_e668);
    depthSlope_2 = vec2<f32>(_e666, _e669);
    let _e672 = metalRoughOcclusion[3u];
    if (_e672 > 0.5f) {
        let _e674 = mapRegion;
        tile_3 = (_e674.zw * 0.5f);
        let _e677 = textureDimensions(atlasTexture, 0i);
        edge_4 = (vec2(0.5f) / vec2<f32>(vec2<i32>(_e677)));
        let _e682 = mapRegion;
        let _e684 = coord_1;
        let _e685 = tile_3;
        let _e687 = edge_4;
        let _e688 = edge_4;
        let _e689 = tile_3;
        let _e690 = edge_4;
        uv_10 = (_e682.xy + clamp((_e684 * _e685), _e687, max(_e688, (_e689 - _e690))));
        let _e695 = uv_10;
        let _e696 = textureSample(atlasTexture, atlasSampler, _e695);
        colorMap = _e696;
        let _e697 = colorMap;
        param_254 = _e697.xyz;
        let _e699 = srgbToLinear_u0028_vf3_u003b((&param_254));
        let _e701 = colorMap[3u];
        let _e706 = base_8;
        base_8 = (_e706 * vec4<f32>(_e699.x, _e699.y, _e699.z, _e701));
        let _e708 = uv_10;
        let _e710 = tile_3[0u];
        let _e713 = textureSample(atlasTexture, atlasSampler, (_e708 + vec2<f32>(_e710, 0f)));
        let _e714 = n_21;
        param_255 = _e714;
        param_256 = _e713.xyz;
        let _e716 = mappedNormal_u0028_vf3_u003b_vf3_u003b((&param_255), (&param_256));
        n_21 = _e716;
        let _e717 = uv_10;
        let _e719 = tile_3[1u];
        let _e722 = textureSample(atlasTexture, atlasSampler, (_e717 + vec2<f32>(0f, _e719)));
        orm = _e722.xyz;
        let _e724 = uv_10;
        let _e725 = tile_3;
        let _e727 = textureSample(atlasTexture, atlasSampler, (_e724 + _e725));
        param_257 = _e727.xyz;
        let _e729 = srgbToLinear_u0028_vf3_u003b((&param_257));
        let _e730 = emission;
        emission = (_e730 * _e729);
    }
    strand = vec3<f32>(0f, 0f, 0f);
    let _e734 = unnamed.drawFiber[3u];
    isStrand = (_e734 > 0.5f);
    if NO_FIBER {
        isStrand = false;
    }
    let _e736 = isStrand;
    if _e736 {
        let _e739 = unnamed.drawFiber[3u];
        if (_e739 > 1.5f) {
            let _e741 = surfaceNormal_1;
            param_258 = _e741;
            param_259 = vec3<f32>(0f, 1f, 0f);
            let _e742 = unitOr_u0028_vf3_u003b_vf3_u003b((&param_258), (&param_259));
            local_49 = _e742;
        } else {
            let _e743 = dpdx_5;
            param_260 = _e743;
            let _e744 = dpdy_5;
            param_261 = _e744;
            let _e745 = strandAxis_u0028_vf3_u003b_vf3_u003b((&param_260), (&param_261));
            local_49 = _e745;
        }
        let _e746 = local_49;
        strand = _e746;
    }
    let _e748 = unnamed.drawScatter;
    scatter_2 = _e748.xyz;
    let _e751 = metalRoughOcclusion[0u];
    let _e753 = orm[2u];
    metallic_5 = clamp((_e751 * _e753), 0f, 1f);
    let _e757 = metalRoughOcclusion[1u];
    let _e759 = orm[1u];
    roughness_9 = clamp((_e757 * _e759), 0.045f, 1f);
    let _e763 = orm[0u];
    let _e765 = metalRoughOcclusion[2u];
    ao_3 = mix(1f, _e763, _e765);
    let _e768 = unnamed.drawThin;
    thin = _e768.xyz;
    let _e773 = unnamed_1.weatherData[1i][3u];
    let _e774 = (_e773 > 0f);
    phi_7988_ = _e774;
    if !(_e774) {
        let _e778 = unnamed_1.weatherData[0i];
        let _e781 = unnamed_1.weatherData[0i];
        let _e786 = unnamed_1.weatherData[1i][0u];
        let _e791 = unnamed_1.weatherData[1i][1u];
        phi_7988_ = (((dot(_e778, _e781) + _e786) + _e791) > 0f);
    }
    let _e795 = phi_7988_;
    weather = _e795;
    if NO_WEATHER {
        weather = false;
    }
    let _e796 = weather;
    if _e796 {
        let _e797 = base_8;
        b_5 = _e797.xyz;
        let _e799 = surfaceNormal_1;
        param_262 = _e799;
        param_263 = vec3<f32>(0f, 1f, 0f);
        let _e800 = unitOr_u0028_vf3_u003b_vf3_u003b((&param_262), (&param_263));
        let _e801 = b_5;
        param_264 = _e801;
        let _e802 = metallic_5;
        param_265 = _e802;
        let _e803 = roughness_9;
        param_266 = _e803;
        let _e804 = ao_3;
        param_267 = _e804;
        let _e805 = n_21;
        param_268 = _e805;
        param_269 = _e800;
        applyWeather_u0028_vf3_u003b_f1_u003b_f1_u003b_f1_u003b_vf3_u003b_vf3_u003b((&param_264), (&param_265), (&param_266), (&param_267), (&param_268), (&param_269));
        let _e806 = param_264;
        b_5 = _e806;
        let _e807 = param_265;
        metallic_5 = _e807;
        let _e808 = param_266;
        roughness_9 = _e808;
        let _e809 = param_267;
        ao_3 = _e809;
        let _e810 = param_268;
        n_21 = _e810;
        let _e811 = b_5;
        base_8[0u] = _e811.x;
        base_8[1u] = _e811.y;
        base_8[2u] = _e811.z;
    }
    let _e818 = base_8;
    shadedBase = _e818.xyz;
    let _e820 = metallic_5;
    let _e822 = snowCover;
    let _e825 = scatter_2;
    scatter_2 = (_e825 * ((1f - _e820) * (1f - _e822)));
    let _e829 = unnamed.drawScatter[3u];
    let _e830 = (_e829 > 0f);
    phi_8044_ = _e830;
    if _e830 {
        let _e831 = scatter_2;
        phi_8044_ = any((_e831 > vec3<f32>(0f, 0f, 0f)));
    }
    let _e835 = phi_8044_;
    isSoft = _e835;
    if NO_SCATTER {
        isSoft = false;
    }
    let _e836 = surfaceNormal_1;
    param_270 = _e836;
    let _e837 = n_21;
    param_271 = _e837;
    let _e838 = unitOr_u0028_vf3_u003b_vf3_u003b((&param_270), (&param_271));
    smoothNormal_1 = _e838;
    let _e839 = snowCover;
    if (_e839 > 0.5f) {
        isStrand = false;
    }
    let _e841 = isSoft;
    if _e841 {
        let _e844 = unnamed.drawScatter[3u];
        lightDepth = _e844;
        let _e845 = smoothNormal_1;
        let _e848 = unnamed.drawScatter[3u];
        shadowOffset = (_e845 * _e848);
    }
    let _e850 = isStrand;
    if _e850 {
        isSoft = false;
        let _e853 = unnamed.drawFiber[2u];
        lightDepth = _e853;
        shadowOffset = vec3<f32>(0f, 0f, 0f);
        dpdy_5 = vec3<f32>(0f, 0f, 0f);
        dpdx_5 = vec3<f32>(0f, 0f, 0f);
    }
    let _e854 = metallic_5;
    let _e856 = snowCover;
    let _e859 = thin;
    thin = (_e859 * ((1f - _e854) * (1f - _e856)));
    let _e861 = thin;
    translucent = any((_e861 > vec3<f32>(0f, 0f, 0f)));
    let _e864 = shadedBase;
    let _e865 = thin;
    let _e870 = shadedBase;
    shadedBase = (_e870 / max(vec3<f32>(1f, 1f, 1f), (_e864 * (vec3(1f) + _e865))));
    let _e872 = shadedBase;
    let _e873 = thin;
    farBase = (_e872 * _e873);
    let _e876 = unnamed.camera;
    let _e878 = world_1;
    param_272 = (_e876.xyz - _e878);
    let _e880 = n_21;
    param_273 = _e880;
    let _e881 = unitOr_u0028_vf3_u003b_vf3_u003b((&param_272), (&param_273));
    v_12 = _e881;
    let _e883 = unnamed.sun;
    param_274 = _e883.xyz;
    param_275 = vec3<f32>(0f, 0f, 0f);
    let _e885 = unitOr_u0028_vf3_u003b_vf3_u003b((&param_274), (&param_275));
    l_8 = _e885;
    let _e886 = isStrand;
    if _e886 {
        let _e889 = unnamed.drawFiber[3u];
        if (_e889 > 1.5f) {
            let _e891 = strand;
            let _e892 = v_12;
            param_276 = (_e891 + (_e892 * 0.5f));
            let _e895 = strand;
            param_277 = _e895;
            let _e896 = unitOr_u0028_vf3_u003b_vf3_u003b((&param_276), (&param_277));
            local_50 = _e896;
        } else {
            let _e897 = v_12;
            let _e898 = strand;
            let _e899 = v_12;
            let _e900 = strand;
            param_278 = (_e897 - (_e898 * dot(_e899, _e900)));
            let _e904 = n_21;
            param_279 = _e904;
            let _e905 = unitOr_u0028_vf3_u003b_vf3_u003b((&param_278), (&param_279));
            local_50 = _e905;
        }
        let _e906 = local_50;
        n_21 = _e906;
    }
    shadow_3 = 1f;
    direct_1 = vec3<f32>(0f, 0f, 0f);
    phi_8149_ = NO_CASCADES;
    if !(NO_CASCADES) {
        let _e910 = unnamed_1.cascadeView[3u];
        phi_8149_ = (_e910 < 0.5f);
    }
    let _e913 = phi_8149_;
    phi_8157_ = _e913;
    if !(_e913) {
        let _e915 = n_21;
        let _e916 = l_8;
        phi_8157_ = (dot(_e915, _e916) > 0f);
    }
    let _e920 = phi_8157_;
    let _e921 = translucent;
    let _e923 = isSoft;
    let _e925 = isStrand;
    let _e926 = (((_e920 || _e921) || _e923) || _e925);
    phi_8169_ = _e926;
    if !(_e926) {
        let _e928 = debugView_u0028_();
        phi_8169_ = (_e928 == 9i);
    }
    let _e931 = phi_8169_;
    if _e931 {
        let _e932 = surfaceNormal_1;
        param_280 = _e932;
        let _e933 = n_21;
        param_281 = _e933;
        let _e934 = unitOr_u0028_vf3_u003b_vf3_u003b((&param_280), (&param_281));
        let _e935 = translucent;
        phi_8184_ = _e935;
        if _e935 {
            let _e936 = n_21;
            let _e937 = l_8;
            phi_8184_ = (dot(_e936, _e937) < 0f);
        }
        let _e941 = phi_8184_;
        if _e941 {
            let _e944 = unnamed.drawThin[3u];
            local_51 = _e944;
        } else {
            local_51 = 0f;
        }
        param_282 = _e934;
        let _e945 = dpdx_5;
        param_283 = _e945;
        let _e946 = dpdy_5;
        param_284 = _e946;
        let _e947 = depthSlope_2;
        param_285 = _e947;
        let _e948 = local_51;
        param_286 = _e948;
        let _e949 = sunVisibility_u0028_vf3_u003b_vf3_u003b_vf3_u003b_vf2_u003b_f1_u003b((&param_282), (&param_283), (&param_284), (&param_285), (&param_286));
        shadow_3 = _e949;
        let _e950 = shadow_3;
        if (_e950 > 0f) {
            let _e952 = isStrand;
            if _e952 {
                let _e953 = shadedBase;
                param_287 = _e953;
                let _e954 = roughness_9;
                param_288 = _e954;
                param_289 = 1f;
                let _e955 = strand;
                param_290 = _e955;
                let _e956 = v_12;
                param_291 = _e956;
                let _e957 = l_8;
                param_292 = _e957;
                let _e958 = shadow_3;
                param_293 = _e958;
                let _e959 = strandLight_u0028_vf3_u003b_f1_u003b_f1_u003b_vf3_u003b_vf3_u003b_vf3_u003b_f1_u003b((&param_287), (&param_288), (&param_289), (&param_290), (&param_291), (&param_292), (&param_293));
                direct_1 = _e959;
            } else {
                let _e960 = isSoft;
                if _e960 {
                    let _e961 = shadedBase;
                    param_294 = _e961;
                    let _e962 = roughness_9;
                    param_295 = _e962;
                    param_296 = 1f;
                    let _e963 = scatter_2;
                    param_297 = _e963;
                    let _e964 = n_21;
                    param_298 = _e964;
                    let _e965 = smoothNormal_1;
                    param_299 = _e965;
                    let _e966 = v_12;
                    param_300 = _e966;
                    let _e967 = l_8;
                    param_301 = _e967;
                    let _e968 = skinLight_u0028_vf3_u003b_f1_u003b_f1_u003b_vf3_u003b_vf3_u003b_vf3_u003b_vf3_u003b_vf3_u003b((&param_294), (&param_295), (&param_296), (&param_297), (&param_298), (&param_299), (&param_300), (&param_301));
                    let _e969 = shadow_3;
                    param_302 = _e969;
                    let _e970 = scatter_2;
                    param_303 = _e970;
                    let _e971 = skinShadow_u0028_f1_u003b_vf3_u003b((&param_302), (&param_303));
                    let _e972 = shadow_3;
                    direct_1 = (_e968 * (_e971 / vec3(_e972)));
                } else {
                    let _e976 = shadedBase;
                    param_304 = _e976;
                    let _e977 = metallic_5;
                    param_305 = _e977;
                    let _e978 = roughness_9;
                    param_306 = _e978;
                    param_307 = 1f;
                    let _e979 = n_21;
                    param_308 = _e979;
                    let _e980 = v_12;
                    param_309 = _e980;
                    let _e981 = l_8;
                    param_310 = _e981;
                    let _e982 = directBrdf_u0028_vf3_u003b_f1_u003b_f1_u003b_f1_u003b_vf3_u003b_vf3_u003b_vf3_u003b((&param_304), (&param_305), (&param_306), (&param_307), (&param_308), (&param_309), (&param_310));
                    direct_1 = _e982;
                }
            }
            let _e983 = translucent;
            if _e983 {
                let _e984 = farBase;
                let _e985 = n_21;
                let _e986 = l_8;
                let _e992 = direct_1;
                direct_1 = (_e992 + (_e984 * (0.96f * max(-(dot(_e985, _e986)), 0f))));
            }
            let _e996 = unnamed_1.skyLight[0i];
            let _e998 = shadow_3;
            let _e1000 = direct_1;
            direct_1 = (_e1000 * (_e996.xyz * _e998));
        }
    }
    first_3 = 0i;
    count_5 = 0i;
    let _e1005 = unnamed_1.localLights[0i][0u];
    clustered = (_e1005 > 0.5f);
    if NO_LOCAL_LIGHTS {
        clustered = false;
    }
    let _e1007 = clustered;
    if _e1007 {
        let _e1010 = unnamed_1.localLights[1i];
        grid_3 = _e1010;
        let _e1013 = unnamed_1.localLights[2i];
        slices = _e1013;
        let _e1014 = screenPosition;
        let _e1017 = screenPosition[2u];
        ndc_7 = (_e1014.xy / vec2(_e1017));
        let _e1020 = ndc_7;
        let _e1024 = grid_3;
        let _e1028 = grid_3;
        tile_4 = vec2<i32>(clamp(floor((((_e1020 * 0.5f) + vec2(0.5f)) * _e1024.xy)), vec2<f32>(0f, 0f), (_e1028.xy - vec2(1f))));
        let _e1034 = world_1;
        let _e1036 = unnamed.camera;
        range_3 = length((_e1034 - _e1036.xyz));
        let _e1040 = range_3;
        let _e1042 = slices[0u];
        if (_e1040 <= _e1042) {
            local_52 = 0i;
        } else {
            let _e1044 = range_3;
            let _e1046 = slices[0u];
            let _e1050 = slices[1u];
            local_52 = i32(floor((log((_e1044 / _e1046)) * _e1050)));
        }
        let _e1054 = local_52;
        slice = _e1054;
        let _e1055 = slice;
        let _e1057 = grid_3[2u];
        if (_e1055 < i32(_e1057)) {
            let _e1060 = slice;
            let _e1062 = grid_3[1u];
            let _e1066 = tile_4[1u];
            let _e1069 = grid_3[0u];
            let _e1073 = tile_4[0u];
            cluster = ((((_e1060 * i32(_e1062)) + _e1066) * i32(_e1069)) + _e1073);
            let _e1076 = grid_3[3u];
            let _e1078 = cluster;
            param_311 = (i32(_e1076) + (_e1078 / 2i));
            let _e1081 = lightTexel_u0028_i1_u003b((&param_311));
            ranges = _e1081;
            let _e1082 = cluster;
            if ((_e1082 & 1i) == 0i) {
                let _e1085 = ranges;
                local_53 = _e1085.xy;
            } else {
                let _e1087 = ranges;
                local_53 = _e1087.zw;
            }
            let _e1089 = local_53;
            entry = _e1089;
            let _e1091 = entry[0u];
            first_3 = i32(_e1091);
            let _e1094 = entry[1u];
            count_5 = i32(_e1094);
        }
    }
    k_4 = 0i;
    loop {
        let _e1096 = k_4;
        let _e1097 = count_5;
        if (_e1096 < _e1097) {
            let _e1099 = first_3;
            let _e1100 = k_4;
            item = (_e1099 + _e1100);
            let _e1105 = unnamed_1.localLights[2i][2u];
            let _e1107 = item;
            param_312 = (i32(_e1105) + (_e1107 / 4i));
            let _e1110 = lightTexel_u0028_i1_u003b((&param_312));
            let _e1111 = item;
            let _e1112 = (_e1111 & 3i);
            i_8 = i32(select(select(select(_e1110[0i], _e1110[1i], (1i == _e1112)), _e1110[2i], (2i == _e1112)), _e1110[3i], (3i == _e1112)));
            let _e1128 = i_8;
            offset_14 = (4i * _e1128);
            let _e1130 = offset_14;
            param_313 = _e1130;
            let _e1131 = lightTexel_u0028_i1_u003b((&param_313));
            source = _e1131;
            let _e1132 = offset_14;
            param_314 = (_e1132 + 1i);
            let _e1134 = lightTexel_u0028_i1_u003b((&param_314));
            intensity_1 = _e1134;
            let _e1135 = intensity_1;
            if !(any((_e1135.xyz > vec3<f32>(0f, 0f, 0f)))) {
                continue;
            }
            let _e1140 = source;
            let _e1142 = world_1;
            delta_1 = (_e1140.xyz - _e1142);
            let _e1144 = delta_1;
            let _e1145 = delta_1;
            d2_ = dot(_e1144, _e1145);
            let _e1148 = source[3u];
            let _e1150 = source[3u];
            r2_ = (_e1148 * _e1150);
            let _e1152 = d2_;
            let _e1154 = d2_;
            let _e1155 = r2_;
            if ((_e1152 <= 0.00000000000000000001f) || (_e1154 >= _e1155)) {
                continue;
            }
            let _e1158 = delta_1;
            let _e1159 = d2_;
            toward = (_e1158 * inverseSqrt(_e1159));
            let _e1163 = intensity_1[3u];
            spot_1 = (_e1163 > 0.5f);
            isArea = false;
            lampMore = vec4<f32>(0f, 0f, 0f, 0f);
            areaSide_2 = vec4<f32>(0f, 0f, 0f, 0f);
            areaRise_2 = vec4<f32>(0f, 0f, 0f, 0f);
            let _e1166 = intensity_1[3u];
            if (abs((_e1166 - 0.5f)) > 1f) {
                let _e1173 = unnamed_1.localLights[1i][3u];
                let _e1175 = i_8;
                let _e1179 = unnamed_1.localLights[0i][0u];
                moreAt = (i32(_e1173) + (3i * (_e1175 - i32(_e1179))));
                let _e1184 = moreAt;
                param_315 = _e1184;
                let _e1185 = lightTexel_u0028_i1_u003b((&param_315));
                lampMore = _e1185;
                let _e1187 = lampMore[0u];
                let _e1191 = unnamed.drawLayers[0u];
                if ((i32(_e1187) & i32(_e1191)) == 0i) {
                    continue;
                }
                let _e1196 = lampMore[2u];
                isArea = (_e1196 > 0f);
                let _e1198 = isArea;
                if _e1198 {
                    spot_1 = false;
                    let _e1199 = moreAt;
                    param_316 = (_e1199 + 1i);
                    let _e1201 = lightTexel_u0028_i1_u003b((&param_316));
                    areaSide_2 = _e1201;
                    let _e1202 = moreAt;
                    param_317 = (_e1202 + 2i);
                    let _e1204 = lightTexel_u0028_i1_u003b((&param_317));
                    areaRise_2 = _e1204;
                }
            }
            let _e1205 = translucent;
            let _e1206 = isSoft;
            let _e1208 = isStrand;
            litThrough = ((_e1205 || _e1206) || _e1208);
            let _e1210 = n_21;
            let _e1211 = toward;
            let _e1214 = litThrough;
            let _e1217 = isArea;
            if (((dot(_e1210, _e1211) <= 0f) && !(_e1214)) && !(_e1217)) {
                continue;
            }
            let _e1220 = d2_;
            let _e1221 = r2_;
            ratio = (_e1220 / _e1221);
            let _e1223 = ratio;
            let _e1224 = ratio;
            cutoff = max(0f, (1f - (_e1223 * _e1224)));
            let _e1228 = cutoff;
            let _e1229 = cutoff;
            let _e1231 = d2_;
            attenuation = ((_e1228 * _e1229) / max(_e1231, 0.0001f));
            let _e1235 = lampMore[1u];
            if (_e1235 != 0f) {
                let _e1237 = d2_;
                let _e1240 = lampMore[1u];
                let _e1242 = attenuation;
                attenuation = (_e1242 * pow(max(_e1237, 0.0001f), _e1240));
            }
            let _e1244 = offset_14;
            param_318 = (_e1244 + 2i);
            let _e1246 = lightTexel_u0028_i1_u003b((&param_318));
            cone = _e1246;
            let _e1247 = offset_14;
            param_319 = (_e1247 + 3i);
            let _e1249 = lightTexel_u0028_i1_u003b((&param_319));
            settings_1 = _e1249;
            shadowSpread_1 = 1f;
            let _e1250 = spot_1;
            if _e1250 {
                let _e1251 = cone;
                let _e1253 = toward;
                angle = dot(_e1251.xyz, -(_e1253));
                let _e1256 = angle;
                let _e1258 = cone[3u];
                if (_e1256 <= _e1258) {
                    continue;
                }
                let _e1261 = settings_1[0u];
                let _e1263 = cone[3u];
                if (_e1261 > _e1263) {
                    let _e1266 = cone[3u];
                    let _e1268 = settings_1[0u];
                    let _e1269 = angle;
                    let _e1271 = attenuation;
                    attenuation = (_e1271 * smoothstep(_e1266, _e1268, _e1269));
                }
                let _e1274 = cone[3u];
                let _e1276 = cone[3u];
                let _e1282 = cone[3u];
                shadowSpread_1 = (sqrt(max(0f, (1f - (_e1274 * _e1276)))) / max(0.001f, _e1282));
                let _e1285 = shadowSpread_1;
                if (_e1285 > 1f) {
                    let _e1287 = shadowSpread_1;
                    let _e1288 = angle;
                    shadowSpread_1 = max(1f, (_e1287 * _e1288));
                }
            }
            seen_1 = 1f;
            let _e1292 = settings_1[1u];
            if (_e1292 > 0.5f) {
                let _e1294 = d2_;
                let _e1297 = settings_1[1u];
                param_320 = _e1297;
                let _e1298 = spot_1;
                param_321 = _e1298;
                let _e1299 = source;
                param_322 = _e1299.xyz;
                let _e1301 = toward;
                param_323 = _e1301;
                param_324 = sqrt(_e1294);
                let _e1302 = shadowSpread_1;
                param_325 = _e1302;
                let _e1303 = localVisibility_u0028_f1_u003b_b1_u003b_vf3_u003b_vf3_u003b_f1_u003b_f1_u003b((&param_320), (&param_321), (&param_322), (&param_323), (&param_324), (&param_325));
                seen_1 = _e1303;
            }
            let _e1305 = lampMore[3u];
            if (_e1305 > 0.5f) {
                let _e1308 = lampMore[3u];
                let _e1311 = world_1;
                let _e1312 = smokeBall;
                let _e1316 = smokeBall[3u];
                let _e1317 = toward;
                let _e1320 = source;
                let _e1323 = i_8;
                param_326 = _e1323;
                param_327 = (i32(_e1308) - 1i);
                param_328 = (((_e1311 + _e1312.xyz) + (_e1317 * _e1316)) - _e1320.xyz);
                let _e1324 = smokeLamp_u0028_i1_u003b_i1_u003b_vf3_u003b((&param_326), (&param_327), (&param_328));
                let _e1325 = seen_1;
                seen_1 = (_e1325 * _e1324);
            }
            let _e1327 = seen_1;
            let _e1328 = attenuation;
            attenuation = (_e1328 * _e1327);
            lampHighlight = vec3<f32>(0f, 0f, 0f);
            let _e1330 = isArea;
            if _e1330 {
                let _e1331 = cone;
                let _e1333 = toward;
                if (dot(_e1331.xyz, _e1333) >= 0f) {
                    continue;
                }
                let _e1336 = delta_1;
                param_329 = _e1336;
                let _e1337 = areaSide_2;
                param_330 = _e1337.xyz;
                let _e1339 = areaRise_2;
                param_331 = _e1339.xyz;
                let _e1341 = areaIrradiance_u0028_vf3_u003b_vf3_u003b_vf3_u003b((&param_329), (&param_330), (&param_331));
                areaArriving = _e1341;
                let _e1342 = areaArriving;
                solidAngle_1 = length(_e1342);
                let _e1344 = solidAngle_1;
                if (_e1344 <= 0.000000001f) {
                    continue;
                }
                let _e1346 = areaArriving;
                let _e1347 = solidAngle_1;
                toward = (_e1346 / vec3(_e1347));
                let _e1350 = d2_;
                let _e1352 = solidAngle_1;
                let _e1355 = lampMore[2u];
                let _e1357 = attenuation;
                attenuation = (_e1357 * ((max(_e1350, 0.0001f) * _e1352) / _e1355));
                let _e1359 = n_21;
                let _e1360 = toward;
                areaUpright = dot(_e1359, _e1360);
                let _e1362 = litThrough;
                if !(_e1362) {
                    let _e1364 = solidAngle_1;
                    let _e1366 = areaUpright;
                    param_332 = _e1366;
                    param_333 = (_e1364 / 3.1415927f);
                    let _e1367 = areaAboveHorizon_u0028_f1_u003b_f1_u003b((&param_332), (&param_333));
                    areaRisen = _e1367;
                    let _e1368 = shadedBase;
                    param_334 = _e1368;
                    let _e1369 = metallic_5;
                    param_335 = _e1369;
                    let _e1370 = roughness_9;
                    param_336 = _e1370;
                    let _e1372 = settings_1[3u];
                    param_337 = _e1372;
                    let _e1373 = n_21;
                    param_338 = _e1373;
                    let _e1374 = v_12;
                    param_339 = _e1374;
                    let _e1375 = delta_1;
                    param_340 = _e1375;
                    let _e1376 = areaSide_2;
                    param_341 = _e1376.xyz;
                    let _e1378 = areaRise_2;
                    param_342 = _e1378.xyz;
                    let _e1380 = cone;
                    param_343 = _e1380.xyz;
                    let _e1382 = solidAngle_1;
                    param_344 = _e1382;
                    let _e1383 = areaHighlight_u0028_vf3_u003b_f1_u003b_f1_u003b_f1_u003b_vf3_u003b_vf3_u003b_vf3_u003b_vf3_u003b_vf3_u003b_vf3_u003b_f1_u003b((&param_334), (&param_335), (&param_336), (&param_337), (&param_338), (&param_339), (&param_340), (&param_341), (&param_342), (&param_343), (&param_344));
                    lampHighlight = _e1383;
                    let _e1384 = toward;
                    let _e1385 = n_21;
                    let _e1386 = areaUpright;
                    areaLeaning = (_e1384 - (_e1385 * _e1386));
                    let _e1389 = areaLeaning;
                    areaTilt = length(_e1389);
                    let _e1391 = areaTilt;
                    if (_e1391 > 0.00001f) {
                        let _e1393 = n_21;
                        let _e1394 = areaRisen;
                        let _e1396 = areaLeaning;
                        let _e1397 = areaRisen;
                        let _e1398 = areaRisen;
                        let _e1403 = areaTilt;
                        toward = ((_e1393 * _e1394) + (_e1396 * (sqrt(max(0f, (1f - (_e1397 * _e1398)))) / _e1403)));
                    }
                    settings_1[3u] = 0f;
                }
            }
            let _e1408 = isStrand;
            if _e1408 {
                let _e1409 = shadedBase;
                param_345 = _e1409;
                let _e1410 = roughness_9;
                param_346 = _e1410;
                let _e1412 = settings_1[3u];
                param_347 = _e1412;
                let _e1413 = strand;
                param_348 = _e1413;
                let _e1414 = v_12;
                param_349 = _e1414;
                let _e1415 = toward;
                param_350 = _e1415;
                let _e1416 = seen_1;
                param_351 = _e1416;
                let _e1417 = strandLight_u0028_vf3_u003b_f1_u003b_f1_u003b_vf3_u003b_vf3_u003b_vf3_u003b_f1_u003b((&param_345), (&param_346), (&param_347), (&param_348), (&param_349), (&param_350), (&param_351));
                reflected = _e1417;
            } else {
                let _e1418 = isSoft;
                if _e1418 {
                    let _e1419 = shadedBase;
                    param_352 = _e1419;
                    let _e1420 = roughness_9;
                    param_353 = _e1420;
                    let _e1422 = settings_1[3u];
                    param_354 = _e1422;
                    let _e1423 = scatter_2;
                    param_355 = _e1423;
                    let _e1424 = n_21;
                    param_356 = _e1424;
                    let _e1425 = smoothNormal_1;
                    param_357 = _e1425;
                    let _e1426 = v_12;
                    param_358 = _e1426;
                    let _e1427 = toward;
                    param_359 = _e1427;
                    let _e1428 = skinLight_u0028_vf3_u003b_f1_u003b_f1_u003b_vf3_u003b_vf3_u003b_vf3_u003b_vf3_u003b_vf3_u003b((&param_352), (&param_353), (&param_354), (&param_355), (&param_356), (&param_357), (&param_358), (&param_359));
                    let _e1429 = seen_1;
                    param_360 = _e1429;
                    let _e1430 = scatter_2;
                    param_361 = _e1430;
                    let _e1431 = skinShadow_u0028_f1_u003b_vf3_u003b((&param_360), (&param_361));
                    let _e1432 = seen_1;
                    reflected = (_e1428 * (_e1431 / vec3(max(_e1432, 0.00001f))));
                } else {
                    let _e1437 = shadedBase;
                    param_362 = _e1437;
                    let _e1438 = metallic_5;
                    param_363 = _e1438;
                    let _e1439 = roughness_9;
                    param_364 = _e1439;
                    let _e1441 = settings_1[3u];
                    param_365 = _e1441;
                    let _e1442 = n_21;
                    param_366 = _e1442;
                    let _e1443 = v_12;
                    param_367 = _e1443;
                    let _e1444 = toward;
                    param_368 = _e1444;
                    let _e1445 = directBrdf_u0028_vf3_u003b_f1_u003b_f1_u003b_f1_u003b_vf3_u003b_vf3_u003b_vf3_u003b((&param_362), (&param_363), (&param_364), (&param_365), (&param_366), (&param_367), (&param_368));
                    reflected = _e1445;
                }
            }
            let _e1446 = lampHighlight;
            let _e1447 = reflected;
            reflected = (_e1447 + _e1446);
            let _e1449 = translucent;
            if _e1449 {
                let _e1450 = farBase;
                let _e1451 = n_21;
                let _e1452 = toward;
                let _e1458 = reflected;
                reflected = (_e1458 + (_e1450 * (0.96f * max(-(dot(_e1451, _e1452)), 0f))));
            }
            let _e1460 = reflected;
            let _e1461 = intensity_1;
            let _e1464 = attenuation;
            let _e1467 = direct_1;
            direct_1 = (_e1467 + ((_e1460 * _e1461.xyz) * (_e1464 / 3.1415927f)));
            continue;
        } else {
            break;
        }
        continuing {
            let _e1469 = k_4;
            k_4 = (_e1469 + 1i);
        }
    }
    let _e1471 = isStrand;
    if _e1471 {
        let _e1472 = roughness_9;
        local_54 = max(_e1472, 0.8f);
    } else {
        let _e1474 = roughness_9;
        local_54 = _e1474;
    }
    let _e1475 = shadedBase;
    param_369 = _e1475;
    let _e1476 = metallic_5;
    param_370 = _e1476;
    let _e1477 = local_54;
    param_371 = _e1477;
    let _e1478 = ao_3;
    param_372 = _e1478;
    let _e1479 = n_21;
    param_373 = _e1479;
    let _e1480 = v_12;
    param_374 = _e1480;
    let _e1481 = indirectLight_u0028_vf3_u003b_f1_u003b_f1_u003b_f1_u003b_vf3_u003b_vf3_u003b_vf3_u003b((&param_369), (&param_370), (&param_371), (&param_372), (&param_373), (&param_374), (&param_375));
    let _e1482 = param_375;
    reflection_2 = _e1482;
    ambient_1 = _e1481;
    let _e1483 = translucent;
    if _e1483 {
        let _e1484 = n_21;
        let _e1486 = farBase;
        param_376 = _e1486;
        param_377 = 0f;
        param_378 = 1f;
        let _e1487 = ao_3;
        param_379 = _e1487;
        param_380 = -(_e1484);
        let _e1488 = v_12;
        param_381 = _e1488;
        let _e1489 = indirectLight_u0028_vf3_u003b_f1_u003b_f1_u003b_f1_u003b_vf3_u003b_vf3_u003b_vf3_u003b((&param_376), (&param_377), (&param_378), (&param_379), (&param_380), (&param_381), (&param_382));
        let _e1490 = param_382;
        mirrored = _e1490;
        behind_1 = _e1489;
        let _e1491 = behind_1;
        let _e1492 = mirrored;
        let _e1494 = ambient_1;
        ambient_1 = (_e1494 + (_e1491 - _e1492));
    }
    let _e1496 = shadedBase;
    param_383 = _e1496;
    let _e1497 = metallic_5;
    param_384 = _e1497;
    let _e1498 = ao_3;
    param_385 = _e1498;
    let _e1499 = n_21;
    param_386 = _e1499;
    let _e1500 = lightningLight_u0028_vf3_u003b_f1_u003b_f1_u003b_vf3_u003b((&param_383), (&param_384), (&param_385), (&param_386));
    flash_1 = _e1500;
    let _e1501 = debugView_u0028_();
    view_1 = _e1501;
    let _e1502 = view_1;
    if (_e1502 != 0i) {
        let _e1504 = direct_1;
        let _e1505 = flash_1;
        let _e1509 = unnamed.sun[3u];
        let _e1511 = ambient_1;
        let _e1512 = reflection_2;
        let _e1516 = unnamed.sun[3u];
        let _e1518 = reflection_2;
        let _e1521 = unnamed.sun[3u];
        let _e1523 = view_1;
        param_387 = _e1523;
        let _e1524 = base_8;
        param_388 = _e1524.xyz;
        let _e1526 = n_21;
        param_389 = _e1526;
        let _e1527 = roughness_9;
        param_390 = _e1527;
        param_391 = ((_e1504 + _e1505) * _e1509);
        param_392 = ((_e1511 - _e1512) * _e1516);
        param_393 = (_e1518 * _e1521);
        let _e1528 = shadow_3;
        param_394 = _e1528;
        let _e1529 = debugPixel_u0028_i1_u003b_vf3_u003b_vf3_u003b_f1_u003b_vf3_u003b_vf3_u003b_vf3_u003b_f1_u003b((&param_387), (&param_388), (&param_389), (&param_390), (&param_391), (&param_392), (&param_393), (&param_394));
        return _e1529;
    }
    let _e1530 = flash_1;
    let _e1531 = ambient_1;
    ambient_1 = (_e1531 + _e1530);
    let _e1533 = direct_1;
    let _e1534 = ambient_1;
    let _e1536 = emission;
    param_395 = ((_e1533 + _e1534) + _e1536);
    let _e1538 = applyHaze_u0028_vf3_u003b((&param_395));
    let _e1541 = unnamed.sun[3u];
    radiance = (_e1538 * _e1541);
    let _e1544 = surfaceMode[1u];
    if (_e1544 > 0.5f) {
        let _e1546 = radiance;
        let _e1549 = clamp(_e1546, vec3(0f), vec3(65504f));
        let _e1551 = base_8[3u];
        return vec4<f32>(_e1549.x, _e1549.y, _e1549.z, _e1551);
    }
    let _e1556 = radiance;
    param_396 = _e1556;
    let _e1557 = linearToSrgb_u0028_vf3_u003b((&param_396));
    let _e1559 = base_8[3u];
    return vec4<f32>(_e1557.x, _e1557.y, _e1557.z, _e1559);
}

fn main_1() {
    var kind: f32;
    var path_1: vec3<f32>;
    var dist_1: f32;
    var ray_2: vec3<f32>;
    var light_8: f32;
    var ndc_8: vec2<f32>;
    var view_2: i32;
    var local_55: vec4<f32>;
    var param_397: vec3<f32>;
    var param_398: f32;
    var param_399: vec3<f32>;
    var param_400: vec2<f32>;
    var local_56: vec4<f32>;
    var param_401: i32;
    var param_402: vec3<f32>;
    var param_403: vec3<f32>;
    var param_404: f32;
    var param_405: vec3<f32>;
    var param_406: vec3<f32>;
    var param_407: vec3<f32>;
    var param_408: f32;
    var base_9: vec4<f32>;
    var n_22: vec3<f32>;
    var h_7: vec3<f32>;
    var rgb: vec3<f32>;
    var shadow_4: f32;
    var param_409: vec3<f32>;
    var param_410: vec3<f32>;
    var param_411: vec3<f32>;
    var param_412: vec2<f32>;
    var param_413: f32;
    var daylight: f32;
    var skyTerm: vec3<f32>;
    var param_414: vec3<f32>;
    var param_415: vec3<f32>;
    var param_416: vec3<f32>;
    var param_417: i32;
    var param_418: vec3<f32>;
    var param_419: vec3<f32>;
    var param_420: f32;
    var param_421: vec3<f32>;
    var param_422: vec3<f32>;
    var param_423: vec3<f32>;
    var param_424: f32;
    var time_3: f32;
    var plane_13: vec2<f32>;
    var detail: f32;
    var param_425: vec2<f32>;
    var mottling: f32;
    var param_426: vec2<f32>;
    var local_57: f32;
    var flashDist: f32;
    var heat: f32;
    var p_16: vec2<f32>;
    var wave_1: f32;
    var param_427: vec2<f32>;
    var swell: f32;
    var wn: vec3<f32>;
    var r_4: vec3<f32>;
    var fresnel_1: f32;
    var glint: f32;
    var c_11: vec3<f32>;
    var param_428: vec2<f32>;
    var ambient_2: vec3<f32>;
    var direct_2: vec3<f32>;
    var wet_1: f32;
    var param_429: vec2<f32>;
    var sheen: f32;
    var air_1: f32;
    var airColor_1: vec3<f32>;
    var param_430: f32;
    var param_431: f32;
    var param_432: vec3<f32>;
    var param_433: vec2<f32>;
    var phi_9150_: bool;
    var phi_9547_: bool;

    lightDepth = 0f;
    shadowOffset = vec3<f32>(0f, 0f, 0f);
    smokeBall = vec4<f32>(0f, 0f, 0f, 0f);
    snowCover = 0f;
    let _e493 = gl_FragCoord_1;
    let _e496 = unnamed.pixelToNdc;
    let _e500 = unnamed.pixelToNdc;
    let _e502 = ((_e493.xy * _e496.xy) + _e500.zw);
    let _e505 = unnamed.drawTransmission[3u];
    screenPosition = vec4<f32>(_e502.x, _e502.y, 1f, _e505);
    let _e510 = unnamed.drawMaterial;
    surfaceMode = _e510;
    let _e512 = unnamed.drawFactors;
    metalRoughOcclusion = _e512;
    let _e514 = unnamed.drawRegion;
    mapRegion = _e514;
    let _e516 = surfaceMode[0u];
    kind = _e516;
    let _e517 = kind;
    if (_e517 == 8f) {
        let _e519 = physicalColor_u0028_();
        pixel = _e519;
        let _e520 = debugView_u0028_();
        if (_e520 == 0i) {
            let _e522 = softEdge_u0028_();
            let _e524 = pixel[3u];
            pixel[3u] = (_e524 * _e522);
        }
        return;
    }
    let _e527 = world_1;
    let _e529 = unnamed.camera;
    path_1 = (_e527 - _e529.xyz);
    let _e532 = path_1;
    dist_1 = max(0.001f, length(_e532));
    let _e535 = path_1;
    let _e536 = dist_1;
    ray_2 = (_e535 / vec3(_e536));
    let _e539 = ray_2;
    let _e541 = unnamed.sun;
    light_8 = max(0f, dot(_e539, _e541.xyz));
    let _e545 = screenPosition;
    let _e548 = screenPosition[2u];
    ndc_8 = (_e545.xy / vec2(_e548));
    let _e551 = debugView_u0028_();
    view_2 = _e551;
    let _e552 = kind;
    if (_e552 == 7f) {
        let _e554 = view_2;
        if (_e554 == 0i) {
            let _e556 = ray_2;
            param_397 = _e556;
            let _e557 = light_8;
            param_398 = _e557;
            let _e558 = sky_u0028_vf3_u003b_f1_u003b((&param_397), (&param_398));
            param_399 = _e558;
            let _e559 = ndc_8;
            param_400 = _e559;
            let _e560 = grade_u0028_vf3_u003b_vf2_u003b((&param_399), (&param_400));
            local_55 = vec4<f32>(_e560.x, _e560.y, _e560.z, 1f);
        } else {
            let _e565 = view_2;
            let _e566 = (_e565 == 5i);
            phi_9150_ = _e566;
            if !(_e566) {
                let _e568 = view_2;
                let _e570 = view_2;
                phi_9150_ = ((_e568 > 9i) && (_e570 != 12i));
            }
            let _e574 = phi_9150_;
            if _e574 {
                let _e575 = view_2;
                param_401 = _e575;
                param_402 = vec3<f32>(0f, 0f, 0f);
                param_403 = vec3<f32>(0f, 0f, 0f);
                param_404 = 1f;
                param_405 = vec3<f32>(0f, 0f, 0f);
                param_406 = vec3<f32>(0f, 0f, 0f);
                param_407 = vec3<f32>(0f, 0f, 0f);
                param_408 = 1f;
                let _e576 = debugPixel_u0028_i1_u003b_vf3_u003b_vf3_u003b_f1_u003b_vf3_u003b_vf3_u003b_vf3_u003b_f1_u003b((&param_401), (&param_402), (&param_403), (&param_404), (&param_405), (&param_406), (&param_407), (&param_408));
                local_56 = _e576;
            } else {
                local_56 = vec4<f32>(0f, 0f, 0f, 1f);
            }
            let _e577 = local_56;
            local_55 = _e577;
        }
        let _e578 = local_55;
        pixel = _e578;
        return;
    }
    let _e579 = albedo_1;
    let _e580 = coord_1;
    let _e581 = textureSample(atlasTexture, atlasSampler, _e580);
    base_9 = (_e579 * _e581);
    let _e583 = surfaceNormal_1;
    n_22 = normalize(_e583);
    let _e586 = unnamed.sun;
    let _e588 = ray_2;
    h_7 = normalize((_e586.xyz - _e588));
    let _e591 = base_9;
    rgb = _e591.xyz;
    let _e593 = world_1;
    let _e594 = dpdx(_e593);
    let _e595 = world_1;
    let _e596 = dpdy(_e595);
    let _e598 = gl_FragCoord_1[2u];
    let _e599 = dpdx(_e598);
    let _e601 = gl_FragCoord_1[2u];
    let _e602 = dpdy(_e601);
    let _e604 = n_22;
    param_409 = _e604;
    param_410 = _e594;
    param_411 = _e596;
    param_412 = vec2<f32>(_e599, _e602);
    param_413 = 0f;
    let _e605 = sunVisibility_u0028_vf3_u003b_vf3_u003b_vf3_u003b_vf2_u003b_f1_u003b((&param_409), (&param_410), (&param_411), (&param_412), (&param_413));
    shadow_4 = _e605;
    let _e606 = n_22;
    let _e608 = unnamed.sun;
    daylight = max(0f, dot(_e606, _e608.xyz));
    let _e612 = view_2;
    if (_e612 != 0i) {
        let _e615 = n_22[1u];
        skyTerm = mix(vec3<f32>(0.35f, 0.3f, 0.34f), vec3<f32>(0.67f, 0.774f, 0.924f), vec3((0.5f + (0.5f * _e615))));
        let _e620 = rgb;
        param_414 = _e620;
        let _e621 = srgbToLinear_u0028_vf3_u003b((&param_414));
        let _e622 = rgb;
        let _e624 = daylight;
        let _e626 = shadow_4;
        param_415 = clamp((((_e622 * vec3<f32>(1.04f, 0.66f, 0.314f)) * _e624) * _e626), vec3(0f), vec3(1f));
        let _e631 = srgbToLinear_u0028_vf3_u003b((&param_415));
        let _e632 = rgb;
        let _e633 = skyTerm;
        param_416 = clamp((_e632 * _e633), vec3(0f), vec3(1f));
        let _e638 = srgbToLinear_u0028_vf3_u003b((&param_416));
        let _e639 = view_2;
        param_417 = _e639;
        param_418 = _e621;
        let _e640 = n_22;
        param_419 = _e640;
        param_420 = 1f;
        param_421 = _e631;
        param_422 = _e638;
        param_423 = vec3<f32>(0f, 0f, 0f);
        let _e641 = shadow_4;
        param_424 = _e641;
        let _e642 = debugPixel_u0028_i1_u003b_vf3_u003b_vf3_u003b_f1_u003b_vf3_u003b_vf3_u003b_vf3_u003b_f1_u003b((&param_417), (&param_418), (&param_419), (&param_420), (&param_421), (&param_422), (&param_423), (&param_424));
        pixel = _e642;
        return;
    }
    let _e645 = unnamed.camera[3u];
    time_3 = _e645;
    let _e646 = world_1;
    let _e649 = world_1[1u];
    plane_13 = (_e646.xz + (vec2<f32>(0.371f, 1.033f) * _e649));
    let _e652 = plane_13;
    param_425 = floor((_e652 * 24f));
    let _e655 = hash21_u0028_vf2_u003b((&param_425));
    detail = (_e655 - 0.5f);
    let _e657 = plane_13;
    param_426 = (_e657 * 2.4f);
    let _e659 = noise2_u0028_vf2_u003b((&param_426));
    mottling = (_e659 - 0.5f);
    let _e661 = detail;
    let _e664 = mottling;
    local_57 = ((1f + (0.094f * _e661)) + (0.115f * _e664));
    let _e667 = world_1;
    let _e669 = unnamed.drawFlash;
    flashDist = length((_e667 - _e669.xyz));
    let _e675 = unnamed.drawFlash[3u];
    let _e676 = flashDist;
    let _e677 = flashDist;
    heat = (_e675 / (1f + ((_e676 * _e677) * 0.11f)));
    let _e682 = kind;
    if (_e682 == 2f) {
        let _e684 = world_1;
        p_16 = _e684.xz;
        let _e686 = p_16;
        let _e688 = time_3;
        let _e690 = time_3;
        param_427 = ((_e686 * vec2<f32>(1.9f, 9f)) + vec2<f32>((_e688 * 0.55f), (_e690 * 0.87f)));
        let _e694 = noise2_u0028_vf2_u003b((&param_427));
        wave_1 = _e694;
        let _e696 = p_16[1u];
        let _e699 = p_16[0u];
        let _e702 = time_3;
        swell = sin((((_e696 * 5f) + (_e699 * 2.1f)) + (_e702 * 2.4f)));
        let _e706 = swell;
        let _e708 = wave_1;
        let _e712 = wave_1;
        let _e715 = swell;
        wn = normalize(vec3<f32>(((0.07f * _e706) + (0.14f * (_e708 - 0.5f))), 1f, ((0.21f * (_e712 - 0.5f)) + (0.038f * _e715))));
        let _e720 = ray_2;
        let _e721 = wn;
        r_4 = reflect(_e720, _e721);
        let _e723 = wn;
        let _e724 = ray_2;
        fresnel_1 = (0.14f + (0.78f * pow((1f - clamp(dot(_e723, -(_e724)), 0f, 1f)), 3f)));
        let _e732 = r_4;
        let _e734 = unnamed.sun;
        glint = pow(max(dot(_e732, _e734.xyz), 0f), 138f);
        let _e739 = rgb;
        let _e740 = wave_1;
        let _e745 = unnamed.fog;
        let _e748 = r_4[1u];
        let _e753 = fresnel_1;
        c_11 = mix((_e739 * (0.63f + (_e740 * 0.17f))), mix(_e745.xyz, vec3<f32>(0.25f, 0.49f, 0.61f), vec3(clamp((_e748 * 1.9f), 0f, 1f))), vec3(_e753));
        let _e756 = c_11;
        let _e757 = shadow_4;
        let _e761 = glint;
        let _e763 = light_8;
        let _e768 = shadow_4;
        c_11 = ((_e756 * (0.55f + (0.45f * _e757))) + ((vec3<f32>(1f, 0.725f, 0.386f) * ((_e761 * 2.1f) + (0.22f * pow(_e763, 9f)))) * _e768));
    } else {
        let _e771 = kind;
        if (_e771 == 3f) {
            let _e773 = rgb;
            c_11 = ((_e773 * 1.63f) + vec3<f32>(0.07f, 0.044f, 0.008f));
        } else {
            let _e776 = kind;
            if (_e776 == 5f) {
                let _e778 = rgb;
                let _e779 = shadow_4;
                let _e783 = heat;
                c_11 = ((_e778 * (0.76f + (0.24f * _e779))) + ((vec3<f32>(1f, 0.725f, 0.386f) * _e783) * 0.93f));
            } else {
                let _e787 = kind;
                if (_e787 == 6f) {
                    let _e789 = plane_13;
                    param_428 = (_e789 * vec2<f32>(3f, 29f));
                    let _e791 = noise2_u0028_vf2_u003b((&param_428));
                    let _e794 = local_57;
                    local_57 = (_e794 + (0.13f * (_e791 - 0.5f)));
                }
                let _e797 = n_22[1u];
                ambient_2 = mix(vec3<f32>(0.35f, 0.3f, 0.34f), vec3<f32>(0.67f, 0.774f, 0.924f), vec3((0.5f + (0.5f * _e797))));
                let _e803 = world_1[1u];
                let _e807 = ambient_2;
                ambient_2 = (_e807 * (0.84f + (0.16f * smoothstep(0f, 1.3f, _e803))));
                let _e809 = daylight;
                direct_2 = (vec3<f32>(1.04f, 0.66f, 0.314f) * _e809);
                let _e811 = kind;
                if (_e811 == 1f) {
                    let _e813 = light_8;
                    let _e816 = direct_2;
                    direct_2 = (_e816 + (vec3<f32>(0.35f, 0.25375f, 0.1351f) * pow(_e813, 3.5f)));
                    let _e818 = ambient_2;
                    ambient_2 = (_e818 * vec3<f32>(0.94f, 1.04f, 0.9f));
                }
                let _e820 = ray_2;
                let _e822 = n_22;
                let _e826 = dist_1;
                let _e830 = ambient_2;
                ambient_2 = (_e830 + ((vec3<f32>(0.122f, 0.114f, 0.106f) * max(dot(-(_e820), _e822), 0f)) * (1f - smoothstep(1f, 8f, _e826))));
                let _e832 = rgb;
                let _e833 = ambient_2;
                let _e834 = shadow_4;
                let _e835 = direct_2;
                let _e839 = local_57;
                c_11 = ((_e832 * (_e833 + (_e835 * _e834))) * _e839);
                let _e841 = kind;
                let _e842 = (_e841 == 4f);
                phi_9547_ = _e842;
                if _e842 {
                    let _e844 = n_22[1u];
                    phi_9547_ = (_e844 > 0.8f);
                }
                let _e847 = phi_9547_;
                if _e847 {
                    let _e848 = world_1;
                    param_429 = (_e848.xz * 0.54f);
                    let _e851 = noise2_u0028_vf2_u003b((&param_429));
                    let _e852 = mottling;
                    wet_1 = smoothstep(0.31f, 0.64f, (_e851 + (_e852 * 0.16f)));
                    let _e856 = n_22;
                    let _e857 = ray_2;
                    sheen = pow((1f - min(1f, abs(dot(_e856, _e857)))), 3f);
                    let _e863 = wet_1;
                    let _e866 = c_11;
                    c_11 = (_e866 * (1f - (0.23f * _e863)));
                    let _e868 = wet_1;
                    let _e870 = sheen;
                    let _e872 = detail;
                    let _e876 = c_11;
                    c_11 = (_e876 + (((vec3<f32>(0.23f, 0.273f, 0.292f) * _e868) * _e870) * (0.75f + (_e872 * 0.32f))));
                    let _e878 = shadow_4;
                    let _e880 = n_22;
                    let _e881 = h_7;
                    let _e883 = mottling;
                    let _e889 = wet_1;
                    let _e893 = c_11;
                    c_11 = (_e893 + (((vec3<f32>(1f, 0.725f, 0.386f) * _e878) * pow(max((dot(_e880, _e881) + (0.022f * _e883)), 0f), 74f)) * (0.1f + (0.64f * _e889))));
                }
                let _e895 = heat;
                let _e896 = rgb;
                let _e900 = c_11;
                c_11 = (_e900 + (((_e896 + vec3<f32>(0.22f, 0.22f, 0.22f)) * _e895) * vec3<f32>(1.45f, 0.57f, 0.12f)));
                let _e902 = shadow_4;
                let _e904 = ray_2;
                let _e905 = n_22;
                let _e912 = light_8;
                let _e914 = c_11;
                c_11 = (_e914 + (((vec3<f32>(0.26f, 0.146f, 0.07f) * _e902) * pow(max((1f - abs(dot(_e904, _e905))), 0f), 3f)) * _e912));
            }
        }
    }
    let _e918 = unnamed.fog[3u];
    let _e920 = dist_1;
    let _e925 = world_1[1u];
    air_1 = (1f - exp(((-(_e918) * max(0f, (_e920 - 3f))) * (0.86f + (0.14f * clamp((1f - (_e925 * 0.05f)), 0f, 1f))))));
    let _e934 = light_8;
    param_430 = _e934;
    let _e935 = hazeColor_u0028_f1_u003b((&param_430));
    airColor_1 = _e935;
    let _e936 = c_11;
    let _e937 = airColor_1;
    let _e938 = air_1;
    c_11 = mix(_e936, _e937, vec3(_e938));
    let _e941 = light_8;
    param_431 = _e941;
    let _e942 = hazeGlow_u0028_f1_u003b((&param_431));
    let _e943 = air_1;
    let _e946 = c_11;
    c_11 = (_e946 + (_e942 * (_e943 + 0.055f)));
    let _e948 = c_11;
    param_432 = _e948;
    let _e949 = ndc_8;
    param_433 = _e949;
    let _e950 = grade_u0028_vf3_u003b_vf2_u003b((&param_432), (&param_433));
    let _e952 = base_9[3u];
    let _e953 = softEdge_u0028_();
    pixel = vec4<f32>(_e950.x, _e950.y, _e950.z, (_e952 * _e953));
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
