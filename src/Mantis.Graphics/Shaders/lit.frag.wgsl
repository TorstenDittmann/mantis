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
    cloudMap: vec4<f32>,
    weatherData: array<vec4<f32>, 22>,
    reflectionMatrices: array<mat4x4<f32>, 4>,
    reflectionData: array<vec4<f32>, 12>,
    bakedLight: array<vec4<f32>, 4>,
    skyLight: array<vec4<f32>, 2>,
    hazeColors: array<vec4<f32>, 2>,
    rainMap: array<vec4<f32>, 3>,
    smokeMap: array<vec4<f32>, 4>,
    snowTracks: array<vec4<f32>, 2>,
    liveProbes: array<vec4<f32>, 13>,
}

@id(11) override NO_SCATTER: bool = false;
@id(12) override NO_FIBER: bool = false;
@id(1) override NO_CONTACT_SHADOWS: bool = false;
@id(2) override NO_CLOUD_SHADOWS: bool = false;
@id(13) override NO_SMOKE_SHADOWS: bool = false;
@id(0) override NO_CASCADES: bool = false;
@id(3) override NO_WEATHER: bool = false;
@id(9) override NO_DEBUG_VIEWS: bool = false;
@id(10) override NO_BAKED_LIGHT: bool = false;
@id(5) override NO_SCREEN_REFLECTIONS: bool = false;
@id(6) override NO_SCREEN_OCCLUSION: bool = false;
@id(14) override NO_LIVE_REFLECTIONS: bool = false;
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
    let _e429 = unnamed_1.hazeColors[1i];
    let _e431 = (*light);
    let _e434 = (*light);
    return (_e429.xyz * ((0.42f * pow(_e431, 38f)) + (0.29f * pow(_e434, 7f))));
}

fn hazeColor_u0028_f1_u003b(light_1: ptr<function, f32>) -> vec3<f32> {
    var away: f32;
    var local: f32;

    let _e430 = unnamed.sun;
    let _e433 = unnamed.sun;
    if (dot(_e430.xyz, _e433.xyz) > 0.00000000000000000001f) {
        let _e437 = (*light_1);
        local = (0.74f * (1f - pow(_e437, 4f)));
    } else {
        local = 0f;
    }
    let _e441 = local;
    away = _e441;
    let _e443 = unnamed.fog;
    let _e447 = unnamed_1.hazeColors[0i];
    let _e449 = away;
    return mix(_e443.xyz, _e447.xyz, vec3(_e449));
}

fn hash21_u0028_vf2_u003b(p: ptr<function, vec2<f32>>) -> f32 {
    var a: vec3<f32>;

    let _e428 = (*p);
    a = fract((_e428.xyx * vec3<f32>(0.1031f, 0.103f, 0.0973f)));
    let _e432 = a;
    let _e433 = a;
    let _e438 = a;
    a = (_e438 + vec3(dot(_e432, (_e433.yzx + vec3(33.33f)))));
    let _e442 = a[0u];
    let _e444 = a[1u];
    let _e447 = a[2u];
    return fract(((_e442 + _e444) * _e447));
}

fn noise2_u0028_vf2_u003b(p_1: ptr<function, vec2<f32>>) -> f32 {
    var q: vec2<f32>;
    var f: vec2<f32>;
    var param: vec2<f32>;
    var param_1: vec2<f32>;
    var param_2: vec2<f32>;
    var param_3: vec2<f32>;

    let _e433 = (*p_1);
    q = floor(_e433);
    let _e435 = (*p_1);
    f = fract(_e435);
    let _e437 = f;
    let _e438 = f;
    let _e440 = f;
    f = ((_e437 * _e438) * (vec2(3f) - (_e440 * 2f)));
    let _e445 = q;
    param = _e445;
    let _e446 = hash21_u0028_vf2_u003b((&param));
    let _e447 = q;
    param_1 = (_e447 + vec2<f32>(1f, 0f));
    let _e449 = hash21_u0028_vf2_u003b((&param_1));
    let _e451 = f[0u];
    let _e453 = q;
    param_2 = (_e453 + vec2<f32>(0f, 1f));
    let _e455 = hash21_u0028_vf2_u003b((&param_2));
    let _e456 = q;
    param_3 = (_e456 + vec2<f32>(1f, 1f));
    let _e458 = hash21_u0028_vf2_u003b((&param_3));
    let _e460 = f[0u];
    let _e463 = f[1u];
    return mix(mix(_e446, _e449, _e451), mix(_e455, _e458, _e460), _e463);
}

fn srgbToLinear_u0028_vf3_u003b(c: ptr<function, vec3<f32>>) -> vec3<f32> {
    let _e427 = (*c);
    let _e433 = (*c);
    let _e436 = (*c);
    return select(pow(((_e427 + vec3(0.055f)) / vec3(1.055f)), vec3<f32>(2.4f, 2.4f, 2.4f)), (_e433 / vec3(12.92f)), (_e436 <= vec3<f32>(0.04045f, 0.04045f, 0.04045f)));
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
    var phi_1716_: bool;
    var phi_1724_: bool;
    var phi_1770_: bool;
    var phi_1902_: bool;
    var phi_1909_: bool;

    let _e459 = unnamed_1.cascadeSettings[2u];
    reach = _e459;
    let _e460 = reach;
    let _e462 = (NO_CONTACT_SHADOWS || (_e460 <= 0f));
    phi_1716_ = _e462;
    if !(_e462) {
        let _e466 = unnamed.drawLayers[1u];
        phi_1716_ = (_e466 > 0.5f);
    }
    let _e469 = phi_1716_;
    phi_1724_ = _e469;
    if !(_e469) {
        let _e471 = (*n);
        let _e472 = (*l);
        phi_1724_ = (dot(_e471, _e472) <= 0f);
    }
    let _e476 = phi_1724_;
    if _e476 {
        return 1f;
    }
    let _e477 = textureDimensions(sceneDepthTexture, 0i);
    size = vec2<f32>(vec2<i32>(_e477));
    let _e481 = unnamed_1.cameraViewProjection;
    let _e482 = (*p_2);
    origin = (_e481 * vec4<f32>(_e482.x, _e482.y, _e482.z, 1f));
    let _e489 = unnamed_1.cameraViewProjection;
    let _e490 = (*l);
    let _e491 = reach;
    let _e492 = (_e490 * _e491);
    delta = (_e489 * vec4<f32>(_e492.x, _e492.y, _e492.z, 0f));
    let _e498 = origin;
    let _e499 = delta;
    end = (_e498 + _e499);
    let _e502 = origin[3u];
    let _e503 = (_e502 <= 0f);
    phi_1770_ = _e503;
    if !(_e503) {
        let _e506 = end[3u];
        phi_1770_ = (_e506 <= 0f);
    }
    let _e509 = phi_1770_;
    if _e509 {
        return 1f;
    }
    let _e510 = origin;
    let _e513 = origin[3u];
    screen = (_e510.xy / vec2(_e513));
    let _e516 = end;
    let _e519 = end[3u];
    let _e522 = screen;
    let _e524 = size;
    pixels = length((((_e516.xy / vec2(_e519)) - _e522) * (_e524 * 0.5f)));
    let _e528 = pixels;
    if (_e528 <= 1f) {
        return 1f;
    }
    let _e530 = pixels;
    weight = smoothstep(1f, 4f, _e530);
    let _e532 = (*dpdx_);
    let _e533 = (*dpdy_);
    plane = cross(_e532, _e533);
    let _e535 = plane;
    let _e536 = plane;
    area = dot(_e535, _e536);
    let _e538 = area;
    if (_e538 > 0.00000000000000000001f) {
        let _e540 = plane;
        let _e541 = area;
        local_1 = (_e540 * inverseSqrt(_e541));
    } else {
        let _e544 = (*n);
        local_1 = _e544;
    }
    let _e545 = local_1;
    plane = _e545;
    let _e546 = plane;
    let _e547 = (*l);
    if (dot(_e546, _e547) < 0f) {
        let _e550 = plane;
        plane = -(_e550);
    }
    let _e552 = reach;
    let _e554 = (*dpdx_);
    let _e556 = (*dpdy_);
    clearance = max((0.01f * _e552), (0.1f * min(length(_e554), length(_e556))));
    let _e561 = origin;
    let _e563 = unnamed_1.cameraViewProjection;
    let _e564 = plane;
    let _e565 = reach;
    let _e567 = (_e564 * (0.02f * _e565));
    start = (_e561 + (_e563 * vec4<f32>(_e567.x, _e567.y, _e567.z, 0f)));
    k = 1i;
    loop {
        let _e574 = k;
        if (_e574 <= 8i) {
            let _e576 = k;
            t = (f32(_e576) / 8f);
            let _e579 = start;
            let _e580 = delta;
            let _e581 = t;
            clip = (_e579 + (_e580 * _e581));
            let _e585 = clip[3u];
            if (_e585 <= 0f) {
                break;
            }
            let _e587 = clip;
            let _e590 = clip[3u];
            ndc = (_e587.xyz / vec3(_e590));
            let _e593 = ndc;
            let _e597 = any((abs(_e593.xy) > vec2<f32>(1f, 1f)));
            phi_1902_ = _e597;
            if !(_e597) {
                let _e600 = ndc[2u];
                phi_1902_ = (_e600 < 0f);
            }
            let _e603 = phi_1902_;
            phi_1909_ = _e603;
            if !(_e603) {
                let _e606 = ndc[2u];
                phi_1909_ = (_e606 > 1f);
            }
            let _e609 = phi_1909_;
            if _e609 {
                break;
            }
            let _e610 = ndc;
            let _e615 = size;
            let _e617 = size;
            let _e624 = size;
            uv = ((floor(clamp((((_e610.xy * 0.5f) + vec2(0.5f)) * _e615), vec2<f32>(0f, 0f), (_e617 - vec2(1f)))) + vec2(0.5f)) / _e624);
            let _e626 = uv;
            center = ((_e626 * 2f) - vec2(1f));
            let _e631 = uv[1u];
            uv[1u] = (1f - _e631);
            let _e634 = uv;
            let _e635 = textureSampleLevel(sceneDepthTexture, sceneDepthSampler, _e634, 0f);
            d = _e635.x;
            let _e637 = d;
            let _e639 = ndc[2u];
            if (_e637 <= _e639) {
                continue;
            }
            let _e641 = uv;
            let _e642 = size;
            let _e644 = gl_FragCoord_1;
            offset = ((_e641 * _e642) - _e644.xy);
            let _e648 = gl_FragCoord_1[2u];
            let _e649 = (*depthSlope);
            let _e650 = offset;
            expected = (_e648 + dot(_e649, _e650));
            let _e653 = d;
            let _e654 = expected;
            let _e658 = gl_FragCoord_1[2u];
            let _e662 = offset[0u];
            let _e666 = offset[1u];
            if (abs((_e653 - _e654)) <= ((0.0000001f + (0.000002f * _e658)) * ((1f + abs(_e662)) + abs(_e666)))) {
                continue;
            }
            let _e672 = unnamed_1.cameraInverse;
            let _e673 = center;
            let _e674 = d;
            hit = (_e672 * vec4<f32>(_e673.x, _e673.y, _e674, 1f));
            let _e680 = hit[3u];
            let _e681 = hit;
            let _e684 = (_e681.xyz / vec3(_e680));
            hit[0u] = _e684.x;
            hit[1u] = _e684.y;
            hit[2u] = _e684.z;
            let _e691 = hit;
            let _e693 = (*p_2);
            let _e695 = plane;
            let _e697 = clearance;
            if (dot((_e691.xyz - _e693), _e695) <= _e697) {
                continue;
            }
            let _e699 = (*p_2);
            let _e700 = plane;
            let _e702 = (*l);
            let _e703 = t;
            let _e706 = reach;
            q_1 = (_e699 + (((_e700 * 0.02f) + (_e702 * _e703)) * _e706));
            let _e710 = unnamed.camera;
            let _e712 = q_1;
            let _e715 = unnamed.camera;
            let _e717 = hit;
            gap = (distance(_e710.xyz, _e712) - distance(_e715.xyz, _e717.xyz));
            let _e721 = gap;
            let _e722 = reach;
            let _e725 = gap;
            let _e726 = reach;
            if ((_e721 > (0.01f * _e722)) && (_e725 < _e726)) {
                let _e729 = k;
                let _e733 = weight;
                return mix(1f, (f32((_e729 - 1i)) / 8f), _e733);
            }
            continue;
        } else {
            break;
        }
        continuing {
            let _e735 = k;
            k = (_e735 + 1i);
        }
    }
    return 1f;
}

fn pastOccluder_u0028_f1_u003b(gap_1: ptr<function, f32>) -> f32 {
    var local_2: f32;

    let _e428 = (*gap_1);
    if (_e428 <= 0f) {
        local_2 = 1f;
    } else {
        let _e430 = (*gap_1);
        let _e432 = lightDepth;
        local_2 = exp((-(_e430) / max(_e432, 0.000001f)));
    }
    let _e436 = local_2;
    return _e436;
}

fn entersSurface_u0028_() -> bool {
    if NO_SCATTER {
        if NO_FIBER {
            return false;
        }
    }
    let _e426 = lightDepth;
    return (_e426 > 0f);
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

    let _e523 = (*i);
    let _e526 = unnamed_1.cascadeTexels[_e523];
    texel = _e526;
    let _e529 = unnamed_1.cascadeView[3u];
    count = _e529;
    let _e530 = textureDimensions(shadowMapTexture, 0i);
    size_1 = f32(vec2<i32>(_e530).y);
    let _e536 = unnamed_1.cascadeSettings[1u];
    let _e537 = texel;
    let _e538 = size_1;
    let _e541 = size_1;
    radius = max((_e536 / (_e537 * _e538)), (1.5f / _e541));
    let _e544 = (*i);
    let _e547 = unnamed_1.cascadeMatrices[_e544];
    m = _e547;
    let _e548 = m;
    let _e549 = (*p_3);
    let _e550 = (*n_1);
    let _e551 = texel;
    let _e554 = (_e549 + (_e550 * (1.4f * _e551)));
    c_1 = (_e548 * vec4<f32>(_e554.x, _e554.y, _e554.z, 1f));
    let _e560 = m;
    let _e561 = (*dpdx_1);
    ex = (_e560 * vec4<f32>(_e561.x, _e561.y, _e561.z, 0f)).xyz;
    let _e568 = m;
    let _e569 = (*dpdy_1);
    ey = (_e568 * vec4<f32>(_e569.x, _e569.y, _e569.z, 0f)).xyz;
    let _e576 = ex;
    ux = (_e576.xy * 0.5f);
    let _e579 = ey;
    uy = (_e579.xy * 0.5f);
    let _e582 = c_1;
    uv_1 = ((_e582.xy * 0.5f) + vec2(0.5f));
    let _e588 = uv_1[1u];
    uv_1[1u] = (1f - _e588);
    let _e592 = ux[1u];
    ux[1u] = -(_e592);
    let _e596 = uy[1u];
    uy[1u] = -(_e596);
    let _e600 = ux[0u];
    let _e602 = uy[1u];
    let _e605 = ux[1u];
    let _e607 = uy[0u];
    det = ((_e600 * _e602) - (_e605 * _e607));
    let _e610 = det;
    if (abs(_e610) > 0.00000000000001f) {
        let _e614 = ex[2u];
        let _e616 = uy[1u];
        let _e619 = ey[2u];
        let _e621 = ux[1u];
        let _e625 = ey[2u];
        let _e627 = ux[0u];
        let _e630 = ex[2u];
        let _e632 = uy[0u];
        let _e636 = det;
        local_3 = (vec2<f32>(((_e614 * _e616) - (_e619 * _e621)), ((_e625 * _e627) - (_e630 * _e632))) / vec2(_e636));
    } else {
        local_3 = vec2<f32>(0f, 0f);
    }
    let _e639 = local_3;
    slope = _e639;
    let _e640 = radius;
    let _e642 = texel;
    let _e644 = size_1;
    let _e646 = (*i);
    let _e649 = unnamed_1.cascadeDepths[_e646];
    limit = ((((4f * _e640) * _e642) * _e644) / _e649);
    let _e652 = c_1[2u];
    let _e653 = texel;
    let _e655 = (*i);
    let _e658 = unnamed_1.cascadeDepths[_e655];
    let _e661 = slope;
    let _e663 = size_1;
    let _e665 = limit;
    z = ((_e652 - ((0.6f * _e653) / _e658)) - min((length(_e661) / _e663), _e665));
    let _e668 = size_1;
    lo = vec2((0.5f / _e668));
    let _e671 = lo;
    hi = (vec2<f32>(1f, 1f) - _e671);
    v = 0f;
    let _e673 = entersSurface_u0028_();
    lightEnters = _e673;
    let _e674 = radius;
    offset_1 = (vec2<f32>(-0.326f, -0.406f) * _e674);
    let _e676 = uv_1;
    let _e677 = offset_1;
    let _e679 = lo;
    let _e680 = hi;
    q_2 = clamp((_e676 + _e677), _e679, _e680);
    let _e682 = z;
    let _e683 = slope;
    let _e684 = offset_1;
    let _e686 = limit;
    let _e688 = limit;
    plane_1 = (_e682 + clamp(dot(_e683, _e684), -(_e686), _e688));
    let _e691 = (*i);
    let _e694 = q_2[0u];
    let _e696 = count;
    let _e699 = q_2[1u];
    let _e701 = textureSampleLevel(shadowMapTexture, shadowMapSampler, vec2<f32>(((f32(_e691) + _e694) / _e696), _e699), 0f);
    d_1 = _e701.x;
    let _e703 = lightEnters;
    if _e703 {
        let _e704 = plane_1;
        let _e705 = d_1;
        let _e707 = (*i);
        let _e710 = unnamed_1.cascadeDepths[_e707];
        param_4 = ((_e704 - _e705) * _e710);
        let _e712 = pastOccluder_u0028_f1_u003b((&param_4));
        local_4 = _e712;
    } else {
        let _e713 = plane_1;
        let _e714 = d_1;
        local_4 = step(_e713, _e714);
    }
    let _e716 = local_4;
    let _e717 = v;
    v = (_e717 + _e716);
    let _e719 = radius;
    offset_2 = (vec2<f32>(-0.84f, -0.074f) * _e719);
    let _e721 = uv_1;
    let _e722 = offset_2;
    let _e724 = lo;
    let _e725 = hi;
    q_3 = clamp((_e721 + _e722), _e724, _e725);
    let _e727 = z;
    let _e728 = slope;
    let _e729 = offset_2;
    let _e731 = limit;
    let _e733 = limit;
    plane_2 = (_e727 + clamp(dot(_e728, _e729), -(_e731), _e733));
    let _e736 = (*i);
    let _e739 = q_3[0u];
    let _e741 = count;
    let _e744 = q_3[1u];
    let _e746 = textureSampleLevel(shadowMapTexture, shadowMapSampler, vec2<f32>(((f32(_e736) + _e739) / _e741), _e744), 0f);
    d_2 = _e746.x;
    let _e748 = lightEnters;
    if _e748 {
        let _e749 = plane_2;
        let _e750 = d_2;
        let _e752 = (*i);
        let _e755 = unnamed_1.cascadeDepths[_e752];
        param_5 = ((_e749 - _e750) * _e755);
        let _e757 = pastOccluder_u0028_f1_u003b((&param_5));
        local_5 = _e757;
    } else {
        let _e758 = plane_2;
        let _e759 = d_2;
        local_5 = step(_e758, _e759);
    }
    let _e761 = local_5;
    let _e762 = v;
    v = (_e762 + _e761);
    let _e764 = radius;
    offset_3 = (vec2<f32>(-0.696f, 0.457f) * _e764);
    let _e766 = uv_1;
    let _e767 = offset_3;
    let _e769 = lo;
    let _e770 = hi;
    q_4 = clamp((_e766 + _e767), _e769, _e770);
    let _e772 = z;
    let _e773 = slope;
    let _e774 = offset_3;
    let _e776 = limit;
    let _e778 = limit;
    plane_3 = (_e772 + clamp(dot(_e773, _e774), -(_e776), _e778));
    let _e781 = (*i);
    let _e784 = q_4[0u];
    let _e786 = count;
    let _e789 = q_4[1u];
    let _e791 = textureSampleLevel(shadowMapTexture, shadowMapSampler, vec2<f32>(((f32(_e781) + _e784) / _e786), _e789), 0f);
    d_3 = _e791.x;
    let _e793 = lightEnters;
    if _e793 {
        let _e794 = plane_3;
        let _e795 = d_3;
        let _e797 = (*i);
        let _e800 = unnamed_1.cascadeDepths[_e797];
        param_6 = ((_e794 - _e795) * _e800);
        let _e802 = pastOccluder_u0028_f1_u003b((&param_6));
        local_6 = _e802;
    } else {
        let _e803 = plane_3;
        let _e804 = d_3;
        local_6 = step(_e803, _e804);
    }
    let _e806 = local_6;
    let _e807 = v;
    v = (_e807 + _e806);
    let _e809 = radius;
    offset_4 = (vec2<f32>(-0.203f, 0.621f) * _e809);
    let _e811 = uv_1;
    let _e812 = offset_4;
    let _e814 = lo;
    let _e815 = hi;
    q_5 = clamp((_e811 + _e812), _e814, _e815);
    let _e817 = z;
    let _e818 = slope;
    let _e819 = offset_4;
    let _e821 = limit;
    let _e823 = limit;
    plane_4 = (_e817 + clamp(dot(_e818, _e819), -(_e821), _e823));
    let _e826 = (*i);
    let _e829 = q_5[0u];
    let _e831 = count;
    let _e834 = q_5[1u];
    let _e836 = textureSampleLevel(shadowMapTexture, shadowMapSampler, vec2<f32>(((f32(_e826) + _e829) / _e831), _e834), 0f);
    d_4 = _e836.x;
    let _e838 = lightEnters;
    if _e838 {
        let _e839 = plane_4;
        let _e840 = d_4;
        let _e842 = (*i);
        let _e845 = unnamed_1.cascadeDepths[_e842];
        param_7 = ((_e839 - _e840) * _e845);
        let _e847 = pastOccluder_u0028_f1_u003b((&param_7));
        local_7 = _e847;
    } else {
        let _e848 = plane_4;
        let _e849 = d_4;
        local_7 = step(_e848, _e849);
    }
    let _e851 = local_7;
    let _e852 = v;
    v = (_e852 + _e851);
    let _e854 = radius;
    offset_5 = (vec2<f32>(0.962f, -0.195f) * _e854);
    let _e856 = uv_1;
    let _e857 = offset_5;
    let _e859 = lo;
    let _e860 = hi;
    q_6 = clamp((_e856 + _e857), _e859, _e860);
    let _e862 = z;
    let _e863 = slope;
    let _e864 = offset_5;
    let _e866 = limit;
    let _e868 = limit;
    plane_5 = (_e862 + clamp(dot(_e863, _e864), -(_e866), _e868));
    let _e871 = (*i);
    let _e874 = q_6[0u];
    let _e876 = count;
    let _e879 = q_6[1u];
    let _e881 = textureSampleLevel(shadowMapTexture, shadowMapSampler, vec2<f32>(((f32(_e871) + _e874) / _e876), _e879), 0f);
    d_5 = _e881.x;
    let _e883 = lightEnters;
    if _e883 {
        let _e884 = plane_5;
        let _e885 = d_5;
        let _e887 = (*i);
        let _e890 = unnamed_1.cascadeDepths[_e887];
        param_8 = ((_e884 - _e885) * _e890);
        let _e892 = pastOccluder_u0028_f1_u003b((&param_8));
        local_8 = _e892;
    } else {
        let _e893 = plane_5;
        let _e894 = d_5;
        local_8 = step(_e893, _e894);
    }
    let _e896 = local_8;
    let _e897 = v;
    v = (_e897 + _e896);
    let _e899 = radius;
    offset_6 = (vec2<f32>(0.473f, -0.48f) * _e899);
    let _e901 = uv_1;
    let _e902 = offset_6;
    let _e904 = lo;
    let _e905 = hi;
    q_7 = clamp((_e901 + _e902), _e904, _e905);
    let _e907 = z;
    let _e908 = slope;
    let _e909 = offset_6;
    let _e911 = limit;
    let _e913 = limit;
    plane_6 = (_e907 + clamp(dot(_e908, _e909), -(_e911), _e913));
    let _e916 = (*i);
    let _e919 = q_7[0u];
    let _e921 = count;
    let _e924 = q_7[1u];
    let _e926 = textureSampleLevel(shadowMapTexture, shadowMapSampler, vec2<f32>(((f32(_e916) + _e919) / _e921), _e924), 0f);
    d_6 = _e926.x;
    let _e928 = lightEnters;
    if _e928 {
        let _e929 = plane_6;
        let _e930 = d_6;
        let _e932 = (*i);
        let _e935 = unnamed_1.cascadeDepths[_e932];
        param_9 = ((_e929 - _e930) * _e935);
        let _e937 = pastOccluder_u0028_f1_u003b((&param_9));
        local_9 = _e937;
    } else {
        let _e938 = plane_6;
        let _e939 = d_6;
        local_9 = step(_e938, _e939);
    }
    let _e941 = local_9;
    let _e942 = v;
    v = (_e942 + _e941);
    let _e944 = radius;
    offset_7 = (vec2<f32>(0.519f, 0.767f) * _e944);
    let _e946 = uv_1;
    let _e947 = offset_7;
    let _e949 = lo;
    let _e950 = hi;
    q_8 = clamp((_e946 + _e947), _e949, _e950);
    let _e952 = z;
    let _e953 = slope;
    let _e954 = offset_7;
    let _e956 = limit;
    let _e958 = limit;
    plane_7 = (_e952 + clamp(dot(_e953, _e954), -(_e956), _e958));
    let _e961 = (*i);
    let _e964 = q_8[0u];
    let _e966 = count;
    let _e969 = q_8[1u];
    let _e971 = textureSampleLevel(shadowMapTexture, shadowMapSampler, vec2<f32>(((f32(_e961) + _e964) / _e966), _e969), 0f);
    d_7 = _e971.x;
    let _e973 = lightEnters;
    if _e973 {
        let _e974 = plane_7;
        let _e975 = d_7;
        let _e977 = (*i);
        let _e980 = unnamed_1.cascadeDepths[_e977];
        param_10 = ((_e974 - _e975) * _e980);
        let _e982 = pastOccluder_u0028_f1_u003b((&param_10));
        local_10 = _e982;
    } else {
        let _e983 = plane_7;
        let _e984 = d_7;
        local_10 = step(_e983, _e984);
    }
    let _e986 = local_10;
    let _e987 = v;
    v = (_e987 + _e986);
    let _e989 = radius;
    offset_8 = (vec2<f32>(0.185f, -0.893f) * _e989);
    let _e991 = uv_1;
    let _e992 = offset_8;
    let _e994 = lo;
    let _e995 = hi;
    q_9 = clamp((_e991 + _e992), _e994, _e995);
    let _e997 = z;
    let _e998 = slope;
    let _e999 = offset_8;
    let _e1001 = limit;
    let _e1003 = limit;
    plane_8 = (_e997 + clamp(dot(_e998, _e999), -(_e1001), _e1003));
    let _e1006 = (*i);
    let _e1009 = q_9[0u];
    let _e1011 = count;
    let _e1014 = q_9[1u];
    let _e1016 = textureSampleLevel(shadowMapTexture, shadowMapSampler, vec2<f32>(((f32(_e1006) + _e1009) / _e1011), _e1014), 0f);
    d_8 = _e1016.x;
    let _e1018 = lightEnters;
    if _e1018 {
        let _e1019 = plane_8;
        let _e1020 = d_8;
        let _e1022 = (*i);
        let _e1025 = unnamed_1.cascadeDepths[_e1022];
        param_11 = ((_e1019 - _e1020) * _e1025);
        let _e1027 = pastOccluder_u0028_f1_u003b((&param_11));
        local_11 = _e1027;
    } else {
        let _e1028 = plane_8;
        let _e1029 = d_8;
        local_11 = step(_e1028, _e1029);
    }
    let _e1031 = local_11;
    let _e1032 = v;
    v = (_e1032 + _e1031);
    let _e1034 = radius;
    offset_9 = (vec2<f32>(0.507f, 0.064f) * _e1034);
    let _e1036 = uv_1;
    let _e1037 = offset_9;
    let _e1039 = lo;
    let _e1040 = hi;
    q_10 = clamp((_e1036 + _e1037), _e1039, _e1040);
    let _e1042 = z;
    let _e1043 = slope;
    let _e1044 = offset_9;
    let _e1046 = limit;
    let _e1048 = limit;
    plane_9 = (_e1042 + clamp(dot(_e1043, _e1044), -(_e1046), _e1048));
    let _e1051 = (*i);
    let _e1054 = q_10[0u];
    let _e1056 = count;
    let _e1059 = q_10[1u];
    let _e1061 = textureSampleLevel(shadowMapTexture, shadowMapSampler, vec2<f32>(((f32(_e1051) + _e1054) / _e1056), _e1059), 0f);
    d_9 = _e1061.x;
    let _e1063 = lightEnters;
    if _e1063 {
        let _e1064 = plane_9;
        let _e1065 = d_9;
        let _e1067 = (*i);
        let _e1070 = unnamed_1.cascadeDepths[_e1067];
        param_12 = ((_e1064 - _e1065) * _e1070);
        let _e1072 = pastOccluder_u0028_f1_u003b((&param_12));
        local_12 = _e1072;
    } else {
        let _e1073 = plane_9;
        let _e1074 = d_9;
        local_12 = step(_e1073, _e1074);
    }
    let _e1076 = local_12;
    let _e1077 = v;
    v = (_e1077 + _e1076);
    let _e1079 = radius;
    offset_10 = (vec2<f32>(0.896f, 0.412f) * _e1079);
    let _e1081 = uv_1;
    let _e1082 = offset_10;
    let _e1084 = lo;
    let _e1085 = hi;
    q_11 = clamp((_e1081 + _e1082), _e1084, _e1085);
    let _e1087 = z;
    let _e1088 = slope;
    let _e1089 = offset_10;
    let _e1091 = limit;
    let _e1093 = limit;
    plane_10 = (_e1087 + clamp(dot(_e1088, _e1089), -(_e1091), _e1093));
    let _e1096 = (*i);
    let _e1099 = q_11[0u];
    let _e1101 = count;
    let _e1104 = q_11[1u];
    let _e1106 = textureSampleLevel(shadowMapTexture, shadowMapSampler, vec2<f32>(((f32(_e1096) + _e1099) / _e1101), _e1104), 0f);
    d_10 = _e1106.x;
    let _e1108 = lightEnters;
    if _e1108 {
        let _e1109 = plane_10;
        let _e1110 = d_10;
        let _e1112 = (*i);
        let _e1115 = unnamed_1.cascadeDepths[_e1112];
        param_13 = ((_e1109 - _e1110) * _e1115);
        let _e1117 = pastOccluder_u0028_f1_u003b((&param_13));
        local_13 = _e1117;
    } else {
        let _e1118 = plane_10;
        let _e1119 = d_10;
        local_13 = step(_e1118, _e1119);
    }
    let _e1121 = local_13;
    let _e1122 = v;
    v = (_e1122 + _e1121);
    let _e1124 = radius;
    offset_11 = (vec2<f32>(-0.322f, -0.933f) * _e1124);
    let _e1126 = uv_1;
    let _e1127 = offset_11;
    let _e1129 = lo;
    let _e1130 = hi;
    q_12 = clamp((_e1126 + _e1127), _e1129, _e1130);
    let _e1132 = z;
    let _e1133 = slope;
    let _e1134 = offset_11;
    let _e1136 = limit;
    let _e1138 = limit;
    plane_11 = (_e1132 + clamp(dot(_e1133, _e1134), -(_e1136), _e1138));
    let _e1141 = (*i);
    let _e1144 = q_12[0u];
    let _e1146 = count;
    let _e1149 = q_12[1u];
    let _e1151 = textureSampleLevel(shadowMapTexture, shadowMapSampler, vec2<f32>(((f32(_e1141) + _e1144) / _e1146), _e1149), 0f);
    d_11 = _e1151.x;
    let _e1153 = lightEnters;
    if _e1153 {
        let _e1154 = plane_11;
        let _e1155 = d_11;
        let _e1157 = (*i);
        let _e1160 = unnamed_1.cascadeDepths[_e1157];
        param_14 = ((_e1154 - _e1155) * _e1160);
        let _e1162 = pastOccluder_u0028_f1_u003b((&param_14));
        local_14 = _e1162;
    } else {
        let _e1163 = plane_11;
        let _e1164 = d_11;
        local_14 = step(_e1163, _e1164);
    }
    let _e1166 = local_14;
    let _e1167 = v;
    v = (_e1167 + _e1166);
    let _e1169 = radius;
    offset_12 = (vec2<f32>(-0.792f, -0.598f) * _e1169);
    let _e1171 = uv_1;
    let _e1172 = offset_12;
    let _e1174 = lo;
    let _e1175 = hi;
    q_13 = clamp((_e1171 + _e1172), _e1174, _e1175);
    let _e1177 = z;
    let _e1178 = slope;
    let _e1179 = offset_12;
    let _e1181 = limit;
    let _e1183 = limit;
    plane_12 = (_e1177 + clamp(dot(_e1178, _e1179), -(_e1181), _e1183));
    let _e1186 = (*i);
    let _e1189 = q_13[0u];
    let _e1191 = count;
    let _e1194 = q_13[1u];
    let _e1196 = textureSampleLevel(shadowMapTexture, shadowMapSampler, vec2<f32>(((f32(_e1186) + _e1189) / _e1191), _e1194), 0f);
    d_12 = _e1196.x;
    let _e1198 = lightEnters;
    if _e1198 {
        let _e1199 = plane_12;
        let _e1200 = d_12;
        let _e1202 = (*i);
        let _e1205 = unnamed_1.cascadeDepths[_e1202];
        param_15 = ((_e1199 - _e1200) * _e1205);
        let _e1207 = pastOccluder_u0028_f1_u003b((&param_15));
        local_15 = _e1207;
    } else {
        let _e1208 = plane_12;
        let _e1209 = d_12;
        local_15 = step(_e1208, _e1209);
    }
    let _e1211 = local_15;
    let _e1212 = v;
    v = (_e1212 + _e1211);
    let _e1214 = v;
    return (_e1214 / 12f);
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

    let _e450 = (*p_4);
    let _e452 = unnamed.camera;
    let _e456 = unnamed_1.cascadeView;
    depth = dot((_e450 - _e452.xyz), _e456.xyz);
    let _e461 = unnamed_1.cascadeView[3u];
    count_1 = i32(_e461);
    let _e465 = unnamed_1.cascadeSettings[3u];
    previous = _e465;
    i_1 = 0i;
    loop {
        let _e466 = i_1;
        if (_e466 < 4i) {
            let _e468 = i_1;
            let _e469 = count_1;
            if (_e468 >= _e469) {
                break;
            }
            let _e471 = i_1;
            let _e474 = unnamed_1.cascadeSplits[_e471];
            split = _e474;
            let _e475 = depth;
            let _e476 = split;
            if (_e475 <= _e476) {
                let _e478 = i_1;
                param_16 = _e478;
                let _e479 = (*p_4);
                param_17 = _e479;
                let _e480 = (*n_2);
                param_18 = _e480;
                let _e481 = (*dpdx_2);
                param_19 = _e481;
                let _e482 = (*dpdy_2);
                param_20 = _e482;
                let _e483 = cascadeVisibility_u0028_i1_u003b_vf3_u003b_vf3_u003b_vf3_u003b_vf3_u003b((&param_16), (&param_17), (&param_18), (&param_19), (&param_20));
                v_1 = _e483;
                let _e484 = split;
                let _e485 = previous;
                let _e489 = unnamed_1.cascadeSettings[0u];
                band = ((_e484 - _e485) * _e489);
                let _e491 = band;
                if (_e491 > 0f) {
                    let _e493 = split;
                    let _e494 = band;
                    let _e496 = split;
                    let _e497 = depth;
                    local_16 = smoothstep((_e493 - _e494), _e496, _e497);
                } else {
                    local_16 = 0f;
                }
                let _e499 = local_16;
                f_1 = _e499;
                let _e500 = f_1;
                if (_e500 > 0f) {
                    let _e502 = v_1;
                    let _e503 = i_1;
                    let _e505 = count_1;
                    if ((_e503 + 1i) < _e505) {
                        let _e507 = i_1;
                        param_21 = (_e507 + 1i);
                        let _e509 = (*p_4);
                        param_22 = _e509;
                        let _e510 = (*n_2);
                        param_23 = _e510;
                        let _e511 = (*dpdx_2);
                        param_24 = _e511;
                        let _e512 = (*dpdy_2);
                        param_25 = _e512;
                        let _e513 = cascadeVisibility_u0028_i1_u003b_vf3_u003b_vf3_u003b_vf3_u003b_vf3_u003b((&param_21), (&param_22), (&param_23), (&param_24), (&param_25));
                        local_17 = _e513;
                    } else {
                        local_17 = 1f;
                    }
                    let _e514 = local_17;
                    let _e515 = f_1;
                    v_1 = mix(_e502, _e514, _e515);
                }
                let _e517 = v_1;
                return _e517;
            }
            let _e518 = split;
            previous = _e518;
            continue;
        } else {
            break;
        }
        continuing {
            let _e519 = i_1;
            i_1 = (_e519 + 1i);
        }
    }
    return 1f;
}

fn sunTap_u0028_f1_u003b_vf2_u003b_f1_u003b(z_1: ptr<function, f32>, uv_2: ptr<function, vec2<f32>>, range: ptr<function, f32>) -> f32 {
    var d_13: f32;
    var local_18: f32;
    var param_26: f32;

    let _e432 = (*uv_2);
    let _e433 = textureSample(shadowMapTexture, shadowMapSampler, _e432);
    d_13 = _e433.x;
    let _e435 = entersSurface_u0028_();
    if _e435 {
        let _e436 = (*z_1);
        let _e437 = d_13;
        let _e439 = (*range);
        param_26 = ((_e436 - _e437) * _e439);
        let _e441 = pastOccluder_u0028_f1_u003b((&param_26));
        local_18 = _e441;
    } else {
        let _e442 = (*z_1);
        let _e443 = d_13;
        local_18 = step(_e442, _e443);
    }
    let _e445 = local_18;
    return _e445;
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
    var phi_555_: bool;
    var phi_562_: bool;

    let _e450 = (*p_5);
    let _e452 = (*p_5);
    edge = min(_e450.xy, (vec2(1f) - _e452.xy));
    let _e458 = edge[0u];
    let _e460 = edge[1u];
    fade = smoothstep(0f, 0.065f, min(_e458, _e460));
    let _e463 = fade;
    let _e464 = (_e463 == 0f);
    phi_555_ = _e464;
    if !(_e464) {
        let _e467 = (*p_5)[2u];
        phi_555_ = (_e467 < 0f);
    }
    let _e470 = phi_555_;
    phi_562_ = _e470;
    if !(_e470) {
        let _e473 = (*p_5)[2u];
        phi_562_ = (_e473 > 1f);
    }
    let _e476 = phi_562_;
    if _e476 {
        return 1f;
    }
    let _e477 = textureDimensions(shadowMapTexture, 0i);
    d_14 = (vec2(0.78f) / vec2<f32>(vec2<i32>(_e477)));
    let _e483 = (*p_5)[2u];
    z_2 = (_e483 - 0.00024f);
    range_1 = 0f;
    let _e488 = unnamed.drawLightProjection[0][2u];
    let _e492 = unnamed.drawLightProjection[1][2u];
    let _e496 = unnamed.drawLightProjection[2][2u];
    range_1 = (1f / max(length(vec3<f32>(_e488, _e492, _e496)), 0.000001f));
    let _e501 = z_2;
    param_27 = _e501;
    let _e502 = (*p_5);
    param_28 = _e502.xy;
    let _e504 = range_1;
    param_29 = _e504;
    let _e505 = sunTap_u0028_f1_u003b_vf2_u003b_f1_u003b((&param_27), (&param_28), (&param_29));
    v_2 = _e505;
    let _e506 = d_14;
    a_1 = (_e506 * vec2<f32>(0.53f, 1.23f));
    let _e508 = d_14;
    b = (_e508 * vec2<f32>(1.23f, -0.53f));
    let _e510 = (*p_5);
    let _e512 = a_1;
    let _e514 = z_2;
    param_30 = _e514;
    param_31 = (_e510.xy + _e512);
    let _e515 = range_1;
    param_32 = _e515;
    let _e516 = sunTap_u0028_f1_u003b_vf2_u003b_f1_u003b((&param_30), (&param_31), (&param_32));
    let _e517 = (*p_5);
    let _e519 = a_1;
    let _e521 = z_2;
    param_33 = _e521;
    param_34 = (_e517.xy - _e519);
    let _e522 = range_1;
    param_35 = _e522;
    let _e523 = sunTap_u0028_f1_u003b_vf2_u003b_f1_u003b((&param_33), (&param_34), (&param_35));
    let _e525 = v_2;
    v_2 = (_e525 + (_e516 + _e523));
    let _e527 = (*p_5);
    let _e529 = b;
    let _e531 = z_2;
    param_36 = _e531;
    param_37 = (_e527.xy + _e529);
    let _e532 = range_1;
    param_38 = _e532;
    let _e533 = sunTap_u0028_f1_u003b_vf2_u003b_f1_u003b((&param_36), (&param_37), (&param_38));
    let _e534 = (*p_5);
    let _e536 = b;
    let _e538 = z_2;
    param_39 = _e538;
    param_40 = (_e534.xy - _e536);
    let _e539 = range_1;
    param_41 = _e539;
    let _e540 = sunTap_u0028_f1_u003b_vf2_u003b_f1_u003b((&param_39), (&param_40), (&param_41));
    let _e542 = v_2;
    v_2 = (_e542 + (_e533 + _e540));
    let _e544 = v_2;
    let _e546 = fade;
    return mix(1f, (_e544 * 0.2f), _e546);
}

fn smokePass_u0028_vf4_u003b_vf4_u003b_f1_u003b(smokeNear: ptr<function, vec4<f32>>, smokeFar: ptr<function, vec4<f32>>, at: ptr<function, f32>) -> f32 {
    var k_1: i32;
    var before: f32;
    var local_19: f32;
    var local_20: f32;
    var smokeAfter: f32;
    var local_21: f32;

    let _e435 = (*at);
    (*at) = clamp(_e435, 0f, 8f);
    let _e437 = (*at);
    k_1 = min(i32(_e437), 7i);
    let _e440 = k_1;
    if (_e440 == 0i) {
        local_19 = 0f;
    } else {
        let _e442 = k_1;
        if (_e442 <= 4i) {
            let _e444 = k_1;
            let _e447 = (*smokeNear)[(_e444 - 1i)];
            local_20 = _e447;
        } else {
            let _e448 = k_1;
            let _e451 = (*smokeFar)[(_e448 - 5i)];
            local_20 = _e451;
        }
        let _e452 = local_20;
        local_19 = _e452;
    }
    let _e453 = local_19;
    before = _e453;
    let _e454 = k_1;
    if (_e454 < 4i) {
        let _e456 = k_1;
        let _e458 = (*smokeNear)[_e456];
        local_21 = _e458;
    } else {
        let _e459 = k_1;
        let _e462 = (*smokeFar)[(_e459 - 4i)];
        local_21 = _e462;
    }
    let _e463 = local_21;
    smokeAfter = _e463;
    let _e464 = before;
    let _e465 = smokeAfter;
    let _e466 = (*at);
    let _e467 = k_1;
    return exp(-(mix(_e464, _e465, (_e466 - f32(_e467)))));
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
    var phi_2428_: bool;
    var phi_2467_: bool;
    var phi_2478_: bool;

    phi_2428_ = NO_SMOKE_SHADOWS;
    if !(NO_SMOKE_SHADOWS) {
        let _e448 = unnamed_1.smokeMap[3i][2u];
        phi_2428_ = (_e448 < 0.5f);
    }
    let _e451 = phi_2428_;
    if _e451 {
        return 1f;
    }
    let _e454 = unnamed_1.smokeMap[2i];
    let _e455 = (*p_6);
    at_1 = dot(_e454, vec4<f32>(_e455.x, _e455.y, _e455.z, 1f));
    let _e463 = unnamed_1.smokeMap[0i];
    let _e464 = (*p_6);
    let _e472 = unnamed_1.smokeMap[1i];
    let _e473 = (*p_6);
    uv_3 = vec2<f32>(dot(_e463, vec4<f32>(_e464.x, _e464.y, _e464.z, 1f)), dot(_e472, vec4<f32>(_e473.x, _e473.y, _e473.z, 1f)));
    let _e480 = at_1;
    let _e481 = (_e480 <= 0f);
    phi_2467_ = _e481;
    if !(_e481) {
        let _e483 = uv_3;
        phi_2467_ = any((_e483 < vec2<f32>(0f, 0f)));
    }
    let _e487 = phi_2467_;
    phi_2478_ = _e487;
    if !(_e487) {
        let _e489 = uv_3;
        let _e493 = unnamed_1.smokeMap[3i][1u];
        phi_2478_ = any((_e489 >= vec2((_e493 - 1f))));
    }
    let _e499 = phi_2478_;
    if _e499 {
        return 1f;
    }
    let _e500 = uv_3;
    a_2 = vec2<i32>(_e500);
    side = vec2<i32>(2i, 1i);
    let _e505 = unnamed_1.smokeMap[3i][0u];
    let _e508 = a_2;
    let _e509 = side;
    corner = (vec2<i32>(i32(_e505), 0i) + (_e508 * _e509));
    let _e512 = uv_3;
    let _e513 = a_2;
    f_2 = (_e512 - vec2<f32>(_e513));
    smokeNear_1 = vec4<f32>(0f, 0f, 0f, 0f);
    smokeFar_1 = vec4<f32>(0f, 0f, 0f, 0f);
    n_3 = 0i;
    loop {
        let _e516 = n_3;
        if (_e516 < 4i) {
            let _e518 = n_3;
            let _e520 = n_3;
            smokeStep = vec2<i32>((_e518 & 1i), (_e520 >> u32(1i)));
            let _e524 = corner;
            let _e525 = smokeStep;
            let _e526 = side;
            texel_1 = (_e524 + (_e525 * _e526));
            let _e530 = smokeStep[0u];
            if (_e530 == 1i) {
                let _e533 = f_2[0u];
                local_22 = _e533;
            } else {
                let _e535 = f_2[0u];
                local_22 = (1f - _e535);
            }
            let _e537 = local_22;
            let _e539 = smokeStep[1u];
            if (_e539 == 1i) {
                let _e542 = f_2[1u];
                local_23 = _e542;
            } else {
                let _e544 = f_2[1u];
                local_23 = (1f - _e544);
            }
            let _e546 = local_23;
            share = (_e537 * _e546);
            let _e548 = share;
            let _e549 = texel_1;
            let _e550 = textureLoad(localLightDataTexture, _e549, 0i);
            let _e552 = smokeNear_1;
            smokeNear_1 = (_e552 + (_e550 * _e548));
            let _e554 = share;
            let _e555 = texel_1;
            let _e557 = textureLoad(localLightDataTexture, (_e555 + vec2<i32>(1i, 0i)), 0i);
            let _e559 = smokeFar_1;
            smokeFar_1 = (_e559 + (_e557 * _e554));
            continue;
        } else {
            break;
        }
        continuing {
            let _e561 = n_3;
            n_3 = (_e561 + 1i);
        }
    }
    let _e563 = smokeNear_1;
    param_42 = _e563;
    let _e564 = smokeFar_1;
    param_43 = _e564;
    let _e565 = at_1;
    param_44 = _e565;
    let _e566 = smokePass_u0028_vf4_u003b_vf4_u003b_f1_u003b((&param_42), (&param_43), (&param_44));
    return _e566;
}

fn cloudShadow_u0028_vf3_u003b_vf3_u003b_vf4_u003b_vf4_u003b(p_7: ptr<function, vec3<f32>>, l_1: ptr<function, vec3<f32>>, layer: ptr<function, vec4<f32>>, map: ptr<function, vec4<f32>>) -> f32 {
    var h: f32;
    var at_2: vec2<f32>;
    var side_1: vec2<f32>;
    var inside: f32;
    var light_2: f32;
    var texel_2: vec2<i32>;
    var f_3: vec2<f32>;
    var depth_1: vec4<f32>;
    var part: i32;
    var local_24: f32;
    var phi_2164_: bool;
    var phi_2171_: bool;
    var phi_2178_: bool;

    phi_2164_ = NO_CLOUD_SHADOWS;
    if !(NO_CLOUD_SHADOWS) {
        let _e442 = (*layer)[1u];
        phi_2164_ = (_e442 <= 0f);
    }
    let _e445 = phi_2164_;
    phi_2171_ = _e445;
    if !(_e445) {
        let _e448 = (*map)[3u];
        phi_2171_ = (_e448 <= 0f);
    }
    let _e451 = phi_2171_;
    phi_2178_ = _e451;
    if !(_e451) {
        let _e454 = (*l_1)[1u];
        phi_2178_ = (_e454 <= 0.01f);
    }
    let _e457 = phi_2178_;
    if _e457 {
        return 1f;
    }
    let _e459 = (*p_7)[1u];
    let _e461 = (*layer)[0u];
    let _e464 = (*layer)[1u];
    h = max(((_e459 - _e461) / _e464), 0f);
    let _e467 = h;
    if (_e467 >= 1f) {
        return 1f;
    }
    let _e469 = (*p_7);
    let _e471 = (*l_1);
    let _e474 = (*layer)[0u];
    let _e476 = (*p_7)[1u];
    let _e479 = (*l_1)[1u];
    let _e483 = (*layer);
    let _e487 = (*map)[0u];
    at_2 = ((((_e469.xz + (_e471.xz * ((_e474 - _e476) / _e479))) - _e483.zw) * _e487) - vec2(0.5f));
    let _e491 = at_2;
    side_1 = abs(((_e491 / vec2(127.5f)) - vec2(1f)));
    let _e498 = side_1[0u];
    let _e500 = side_1[1u];
    inside = (1f - smoothstep(0.85f, 0.99f, max(_e498, _e500)));
    let _e505 = (*map)[2u];
    light_2 = _e505;
    let _e506 = inside;
    if (_e506 > 0f) {
        let _e508 = at_2;
        let _e511 = (*map)[1u];
        texel_2 = (vec2<i32>(_e508) + vec2<i32>(i32(_e511), 0i));
        let _e515 = at_2;
        f_3 = fract(_e515);
        let _e517 = texel_2;
        let _e518 = textureLoad(localLightDataTexture, _e517, 0i);
        let _e519 = texel_2;
        let _e521 = textureLoad(localLightDataTexture, (_e519 + vec2<i32>(1i, 0i)), 0i);
        let _e523 = f_3[0u];
        let _e526 = texel_2;
        let _e528 = textureLoad(localLightDataTexture, (_e526 + vec2<i32>(0i, 1i)), 0i);
        let _e529 = texel_2;
        let _e531 = textureLoad(localLightDataTexture, (_e529 + vec2<i32>(1i, 1i)), 0i);
        let _e533 = f_3[0u];
        let _e537 = f_3[1u];
        depth_1 = mix(mix(_e518, _e521, vec4(_e523)), mix(_e528, _e531, vec4(_e533)), vec4(_e537));
        let _e540 = h;
        part = i32((4f * _e540));
        let _e543 = light_2;
        let _e544 = part;
        let _e546 = depth_1[_e544];
        let _e547 = part;
        if (_e547 < 3i) {
            let _e549 = part;
            let _e552 = depth_1[(_e549 + 1i)];
            local_24 = _e552;
        } else {
            local_24 = 0f;
        }
        let _e553 = local_24;
        let _e554 = h;
        let _e560 = inside;
        light_2 = mix(_e543, exp(-(mix(_e546, _e553, fract((4f * _e554))))), _e560);
    }
    let _e562 = light_2;
    let _e564 = (*map)[3u];
    return mix(1f, _e562, _e564);
}

fn unitOr_u0028_vf3_u003b_vf3_u003b(v_3: ptr<function, vec3<f32>>, fallback: ptr<function, vec3<f32>>) -> vec3<f32> {
    var length2_: f32;
    var local_25: vec3<f32>;

    let _e430 = (*v_3);
    let _e431 = (*v_3);
    length2_ = dot(_e430, _e431);
    let _e433 = length2_;
    if (_e433 > 0.00000000000000000001f) {
        let _e435 = (*v_3);
        let _e436 = length2_;
        local_25 = (_e435 * inverseSqrt(_e436));
    } else {
        let _e439 = (*fallback);
        local_25 = _e439;
    }
    let _e440 = local_25;
    return _e440;
}

fn sunVisibility_u0028_vf3_u003b_vf3_u003b_vf3_u003b_vf2_u003b_f1_u003b(n_4: ptr<function, vec3<f32>>, dpdx_3: ptr<function, vec3<f32>>, dpdy_3: ptr<function, vec3<f32>>, depthSlope_1: ptr<function, vec2<f32>>, through: ptr<function, f32>) -> f32 {
    var l_2: vec3<f32>;
    var param_45: vec3<f32>;
    var param_46: vec3<f32>;
    var clouds: f32;
    var param_47: vec3<f32>;
    var param_48: vec3<f32>;
    var param_49: vec4<f32>;
    var param_50: vec4<f32>;
    var param_51: vec3<f32>;
    var shadowCoord: vec3<f32>;
    var param_52: vec3<f32>;
    var param_53: vec3<f32>;
    var param_54: vec3<f32>;
    var b_1: vec3<f32>;
    var local_26: vec3<f32>;
    var lightEnters_1: bool;
    var param_55: vec3<f32>;
    var param_56: vec3<f32>;
    var param_57: vec3<f32>;
    var param_58: vec3<f32>;
    var param_59: vec3<f32>;
    var param_60: vec3<f32>;
    var param_61: vec3<f32>;
    var param_62: vec3<f32>;
    var mapped: f32;
    var param_63: vec3<f32>;
    var param_64: vec3<f32>;
    var param_65: vec3<f32>;
    var param_66: vec3<f32>;
    var local_27: f32;
    var param_67: vec3<f32>;
    var param_68: vec3<f32>;
    var param_69: vec3<f32>;
    var param_70: vec3<f32>;
    var param_71: vec3<f32>;
    var param_72: vec2<f32>;
    var phi_2860_: bool;

    let _e468 = unnamed.sun;
    param_45 = _e468.xyz;
    param_46 = vec3<f32>(0f, 0f, 0f);
    let _e470 = unitOr_u0028_vf3_u003b_vf3_u003b((&param_45), (&param_46));
    l_2 = _e470;
    let _e471 = world_1;
    param_47 = _e471;
    let _e472 = l_2;
    param_48 = _e472;
    let _e474 = unnamed_1.cloudLayer;
    param_49 = _e474;
    let _e476 = unnamed_1.cloudMap;
    param_50 = _e476;
    let _e477 = cloudShadow_u0028_vf3_u003b_vf3_u003b_vf4_u003b_vf4_u003b((&param_47), (&param_48), (&param_49), (&param_50));
    clouds = _e477;
    let _e478 = world_1;
    let _e479 = smokeBall;
    let _e483 = smokeBall[3u];
    let _e484 = l_2;
    param_51 = ((_e478 + _e479.xyz) + (_e484 * _e483));
    let _e487 = smokeSun_u0028_vf3_u003b((&param_51));
    let _e488 = clouds;
    clouds = (_e488 * _e487);
    phi_2860_ = NO_CASCADES;
    if !(NO_CASCADES) {
        let _e493 = unnamed_1.cascadeView[3u];
        phi_2860_ = (_e493 < 0.5f);
    }
    let _e496 = phi_2860_;
    if _e496 {
        let _e498 = unnamed.drawLightProjection;
        let _e499 = world_1;
        let _e500 = surfaceNormal_1;
        let _e502 = (_e499 + (_e500 * 0.022f));
        shadowCoord = (_e498 * vec4<f32>(_e502.x, _e502.y, _e502.z, 1f)).xyz;
        let _e509 = shadowCoord;
        let _e513 = ((_e509.xy * vec2<f32>(0.5f, -0.5f)) + vec2(0.5f));
        shadowCoord[0u] = _e513.x;
        shadowCoord[1u] = _e513.y;
        let _e518 = entersSurface_u0028_();
        if _e518 {
            let _e520 = unnamed.drawLightProjection;
            let _e521 = world_1;
            let _e522 = shadowOffset;
            let _e523 = (_e521 + _e522);
            param_52 = (((_e520 * vec4<f32>(_e523.x, _e523.y, _e523.z, 1f)).xyz * vec3<f32>(0.5f, -0.5f, 1f)) + vec3<f32>(0.5f, 0.5f, 0f));
            let _e532 = visibility_u0028_vf3_u003b((&param_52));
            let _e533 = clouds;
            return (_e532 * _e533);
        }
        let _e535 = (*through);
        if (_e535 > 0f) {
            let _e537 = shadowCoord;
            let _e539 = unnamed.drawLightProjection;
            let _e540 = l_2;
            let _e541 = (*through);
            let _e542 = (_e540 * _e541);
            param_53 = (_e537 + ((_e539 * vec4<f32>(_e542.x, _e542.y, _e542.z, 0f)).xyz * vec3<f32>(0.5f, -0.5f, 1f)));
            let _e551 = visibility_u0028_vf3_u003b((&param_53));
            let _e552 = clouds;
            return (_e551 * _e552);
        }
        let _e554 = shadowCoord;
        param_54 = _e554;
        let _e555 = visibility_u0028_vf3_u003b((&param_54));
        let _e556 = clouds;
        return (_e555 * _e556);
    }
    let _e558 = (*n_4);
    let _e559 = l_2;
    if (dot(_e558, _e559) < 0f) {
        let _e562 = (*n_4);
        local_26 = -(_e562);
    } else {
        let _e564 = (*n_4);
        local_26 = _e564;
    }
    let _e565 = local_26;
    b_1 = _e565;
    let _e566 = entersSurface_u0028_();
    lightEnters_1 = _e566;
    let _e567 = lightEnters_1;
    if _e567 {
        let _e568 = world_1;
        let _e569 = shadowOffset;
        param_55 = (_e568 + _e569);
        let _e571 = l_2;
        param_56 = _e571;
        let _e572 = (*dpdx_3);
        param_57 = _e572;
        let _e573 = (*dpdy_3);
        param_58 = _e573;
        let _e574 = cascadedVisibility_u0028_vf3_u003b_vf3_u003b_vf3_u003b_vf3_u003b((&param_55), (&param_56), (&param_57), (&param_58));
        let _e575 = clouds;
        return (_e574 * _e575);
    }
    let _e577 = (*through);
    if (_e577 > 0f) {
        let _e579 = world_1;
        let _e580 = l_2;
        let _e581 = (*through);
        param_59 = (_e579 + (_e580 * _e581));
        let _e584 = b_1;
        param_60 = _e584;
        let _e585 = (*dpdx_3);
        param_61 = _e585;
        let _e586 = (*dpdy_3);
        param_62 = _e586;
        let _e587 = cascadedVisibility_u0028_vf3_u003b_vf3_u003b_vf3_u003b_vf3_u003b((&param_59), (&param_60), (&param_61), (&param_62));
        let _e588 = clouds;
        return (_e587 * _e588);
    }
    let _e590 = world_1;
    param_63 = _e590;
    let _e591 = b_1;
    param_64 = _e591;
    let _e592 = (*dpdx_3);
    param_65 = _e592;
    let _e593 = (*dpdy_3);
    param_66 = _e593;
    let _e594 = cascadedVisibility_u0028_vf3_u003b_vf3_u003b_vf3_u003b_vf3_u003b((&param_63), (&param_64), (&param_65), (&param_66));
    mapped = _e594;
    let _e595 = mapped;
    if (_e595 > 0f) {
        let _e597 = mapped;
        let _e598 = world_1;
        param_67 = _e598;
        let _e599 = b_1;
        param_68 = _e599;
        let _e600 = l_2;
        param_69 = _e600;
        let _e601 = (*dpdx_3);
        param_70 = _e601;
        let _e602 = (*dpdy_3);
        param_71 = _e602;
        let _e603 = (*depthSlope_1);
        param_72 = _e603;
        let _e604 = contactShadow_u0028_vf3_u003b_vf3_u003b_vf3_u003b_vf3_u003b_vf3_u003b_vf2_u003b((&param_67), (&param_68), (&param_69), (&param_70), (&param_71), (&param_72));
        let _e606 = clouds;
        local_27 = ((_e597 * _e604) * _e606);
    } else {
        local_27 = 0f;
    }
    let _e608 = local_27;
    return _e608;
}

fn linearToSrgb_u0028_vf3_u003b(c_2: ptr<function, vec3<f32>>) -> vec3<f32> {
    let _e427 = (*c_2);
    (*c_2) = clamp(_e427, vec3(0f), vec3(1f));
    let _e431 = (*c_2);
    let _e436 = (*c_2);
    let _e438 = (*c_2);
    return select(((pow(_e431, vec3<f32>(0.41666666f, 0.41666666f, 0.41666666f)) * 1.055f) - vec3(0.055f)), (_e436 * 12.92f), (_e438 <= vec3<f32>(0.0031308f, 0.0031308f, 0.0031308f)));
}

fn bakedTexel_u0028_i1_u003b_i1_u003b(x: ptr<function, i32>, y: ptr<function, i32>) -> vec4<f32> {
    let _e430 = unnamed_1.bakedLight[0i];
    let _e433 = (*x);
    let _e434 = (*y);
    let _e437 = textureLoad(environmentMapTexture, (vec2<i32>(_e430.xy) + vec2<i32>(_e433, _e434)), 0i);
    return _e437;
}

fn nearestProbe_u0028_vf3_u003b(n_5: ptr<function, vec3<f32>>) -> vec3<f32> {
    var count_2: vec3<i32>;
    var cell: vec3<f32>;
    var last: vec3<f32>;
    var beyond: vec3<f32>;
    var at_3: vec3<i32>;
    var columns: i32;
    var index: i32;
    var x_1: i32;
    var y_1: i32;
    var param_73: i32;
    var param_74: i32;
    var across: vec4<f32>;
    var light_3: vec3<f32>;
    var param_75: i32;
    var param_76: i32;
    var param_77: i32;
    var param_78: i32;
    var param_79: i32;
    var param_80: i32;
    var param_81: vec3<f32>;
    var phi_5189_: bool;
    var phi_5196_: bool;

    let _e449 = unnamed_1.bakedLight[3i];
    count_2 = vec3<i32>(_e449.xyz);
    phi_5189_ = NO_BAKED_LIGHT;
    if !(NO_BAKED_LIGHT) {
        let _e456 = unnamed_1.bakedLight[0i][2u];
        phi_5189_ = (_e456 < 0.5f);
    }
    let _e459 = phi_5189_;
    phi_5196_ = _e459;
    if !(_e459) {
        let _e462 = count_2[0u];
        phi_5196_ = (_e462 < 1i);
    }
    let _e465 = phi_5196_;
    if _e465 {
        return vec3<f32>(0f, 0f, 0f);
    }
    let _e466 = world_1;
    let _e469 = unnamed_1.bakedLight[1i];
    let _e474 = unnamed_1.bakedLight[2i];
    cell = ((_e466 - _e469.xyz) / _e474.xyz);
    let _e477 = count_2;
    last = vec3<f32>((_e477 - vec3(1i)));
    let _e481 = cell;
    let _e483 = cell;
    let _e484 = last;
    beyond = max(-(_e481), (_e483 - _e484));
    let _e488 = beyond[0u];
    let _e490 = beyond[1u];
    let _e492 = beyond[2u];
    if (max(_e488, max(_e490, _e492)) >= 1f) {
        return vec3<f32>(0f, 0f, 0f);
    }
    let _e496 = cell;
    let _e500 = last;
    at_3 = vec3<i32>(clamp(floor((_e496 + vec3(0.5f))), vec3<f32>(0f, 0f, 0f), _e500));
    let _e506 = unnamed_1.bakedLight[0i][2u];
    columns = (i32(_e506) / 8i);
    let _e510 = at_3[2u];
    let _e512 = count_2[1u];
    let _e515 = at_3[1u];
    let _e518 = count_2[0u];
    let _e521 = at_3[0u];
    index = ((((_e510 * _e512) + _e515) * _e518) + _e521);
    let _e523 = index;
    let _e524 = columns;
    x_1 = ((_e523 - (i32(floor((f32(_e523) / f32(_e524)))) * _e524)) * 8i);
    let _e536 = unnamed_1.bakedLight[1i][3u];
    let _e538 = index;
    let _e539 = columns;
    y_1 = (i32(_e536) + ((_e538 / _e539) * 9i));
    let _e543 = x_1;
    param_73 = (_e543 + 3i);
    let _e545 = y_1;
    param_74 = _e545;
    let _e546 = bakedTexel_u0028_i1_u003b_i1_u003b((&param_73), (&param_74));
    if (_e546.x < 0.5f) {
        return vec3<f32>(1f, 0f, 1f);
    }
    let _e549 = (*n_5);
    across = vec4<f32>(1f, _e549.x, _e549.y, _e549.z);
    let _e554 = x_1;
    param_75 = _e554;
    let _e555 = y_1;
    param_76 = _e555;
    let _e556 = bakedTexel_u0028_i1_u003b_i1_u003b((&param_75), (&param_76));
    let _e557 = across;
    let _e559 = x_1;
    param_77 = (_e559 + 1i);
    let _e561 = y_1;
    param_78 = _e561;
    let _e562 = bakedTexel_u0028_i1_u003b_i1_u003b((&param_77), (&param_78));
    let _e563 = across;
    let _e565 = x_1;
    param_79 = (_e565 + 2i);
    let _e567 = y_1;
    param_80 = _e567;
    let _e568 = bakedTexel_u0028_i1_u003b_i1_u003b((&param_79), (&param_80));
    let _e569 = across;
    light_3 = vec3<f32>(dot(_e556, _e557), dot(_e562, _e563), dot(_e568, _e569));
    let _e572 = light_3;
    let _e576 = unnamed_1.skyLight[1i];
    let _e581 = unnamed.sun[3u];
    param_81 = ((max(_e572, vec3<f32>(0f, 0f, 0f)) * _e576.xyz) * _e581);
    let _e583 = linearToSrgb_u0028_vf3_u003b((&param_81));
    return _e583;
}

fn debugDraw_u0028_() -> i32 {
    let _e427 = surfaceMode[2u];
    return i32(_e427);
}

fn debugPixel_u0028_i1_u003b_vf3_u003b_vf3_u003b_f1_u003b_vf3_u003b_vf3_u003b_vf3_u003b_f1_u003b(view: ptr<function, i32>, base: ptr<function, vec3<f32>>, n_6: ptr<function, vec3<f32>>, roughness: ptr<function, f32>, direct: ptr<function, vec3<f32>>, indirect: ptr<function, vec3<f32>>, reflection: ptr<function, vec3<f32>>, shadow: ptr<function, f32>) -> vec4<f32> {
    var c_3: vec3<f32>;
    var param_82: vec3<f32>;
    var id: u32;
    var param_83: vec3<f32>;
    var param_84: vec3<f32>;
    var param_85: vec3<f32>;
    var param_86: vec3<f32>;

    c_3 = vec3<f32>(0f, 0f, 0f);
    let _e441 = (*view);
    if (_e441 == 1i) {
        let _e443 = (*base);
        param_82 = _e443;
        let _e444 = linearToSrgb_u0028_vf3_u003b((&param_82));
        c_3 = _e444;
    } else {
        let _e445 = (*view);
        if (_e445 == 2i) {
            let _e447 = (*n_6);
            c_3 = clamp(((_e447 * 0.5f) + vec3(0.5f)), vec3(0f), vec3(1f));
        } else {
            let _e454 = (*view);
            if (_e454 == 3i) {
                let _e456 = (*roughness);
                c_3 = vec3(_e456);
            } else {
                let _e458 = (*view);
                if (_e458 == 4i) {
                    let _e460 = world_1;
                    let _e462 = unnamed.camera;
                    c_3 = vec3(clamp((1f - (log2((1f + distance(_e460, _e462.xyz))) / 10.001409f)), 0f, 1f));
                } else {
                    let _e471 = (*view);
                    if (_e471 == 5i) {
                        let _e473 = debugDraw_u0028_();
                        id = ((bitcast<u32>((_e473 + 1i)) * 10368889u) & 16777215u);
                        let _e478 = id;
                        let _e482 = id;
                        let _e487 = id;
                        c_3 = (vec3<f32>(f32((_e478 >> u32(16i))), f32(((_e482 >> u32(8i)) & 255u)), f32((_e487 & 255u))) / vec3(255f));
                    } else {
                        let _e493 = (*view);
                        if (_e493 == 6i) {
                            let _e495 = (*direct);
                            param_83 = _e495;
                            let _e496 = linearToSrgb_u0028_vf3_u003b((&param_83));
                            c_3 = _e496;
                        } else {
                            let _e497 = (*view);
                            if (_e497 == 7i) {
                                let _e499 = (*indirect);
                                param_84 = _e499;
                                let _e500 = linearToSrgb_u0028_vf3_u003b((&param_84));
                                c_3 = _e500;
                            } else {
                                let _e501 = (*view);
                                if (_e501 == 8i) {
                                    let _e503 = (*reflection);
                                    param_85 = _e503;
                                    let _e504 = linearToSrgb_u0028_vf3_u003b((&param_85));
                                    c_3 = _e504;
                                } else {
                                    let _e505 = (*view);
                                    if (_e505 == 9i) {
                                        let _e507 = (*shadow);
                                        c_3 = vec3(_e507);
                                    } else {
                                        let _e509 = (*view);
                                        if (_e509 == 12i) {
                                            let _e511 = (*n_6);
                                            param_86 = _e511;
                                            let _e512 = nearestProbe_u0028_vf3_u003b((&param_86));
                                            c_3 = _e512;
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
    let _e513 = c_3;
    return vec4<f32>(_e513.x, _e513.y, _e513.z, 1f);
}

fn grade_u0028_vf3_u003b_vf2_u003b(c_4: ptr<function, vec3<f32>>, ndc_1: ptr<function, vec2<f32>>) -> vec3<f32> {
    var toe: vec3<f32>;

    let _e431 = unnamed.sun[3u];
    let _e432 = (*c_4);
    (*c_4) = (_e432 * _e431);
    let _e434 = (*c_4);
    toe = max(vec3<f32>(0f, 0f, 0f), (_e434 - vec3(0.68f)));
    let _e438 = (*c_4);
    let _e440 = toe;
    let _e442 = toe;
    (*c_4) = (min(_e438, vec3<f32>(0.68f, 0.68f, 0.68f)) + ((_e440 * 0.34f) / (_e442 + vec3(0.34f))));
    let _e447 = (*c_4);
    (*c_4) = (((_e447 - vec3(0.43f)) * 1.105f) + vec3(0.43f));
    let _e453 = (*c_4);
    let _e456 = (*c_4);
    (*c_4) = mix(vec3(dot(_e453, vec3<f32>(0.24f, 0.67f, 0.09f))), _e456, vec3(1.11f));
    let _e460 = (*c_4)[2u];
    let _e464 = (*c_4);
    (*c_4) = (_e464 + (vec3<f32>(0.012f, 0.021f, 0.046f) * (1f - smoothstep(0f, 0.52f, _e460))));
    let _e466 = (*c_4);
    let _e467 = (*ndc_1);
    let _e468 = (*ndc_1);
    return (_e466 * (1f - (0.105f * dot(_e467, _e468))));
}

fn sky_u0028_vf3_u003b_f1_u003b(dir: ptr<function, vec3<f32>>, light_4: ptr<function, f32>) -> vec3<f32> {
    var up: f32;
    var c_5: vec3<f32>;
    var halo: f32;
    var st: vec2<f32>;
    var cloud: f32;
    var param_87: vec2<f32>;
    var param_88: vec2<f32>;
    var param_89: vec2<f32>;
    var cover: f32;
    var cloudTint: vec3<f32>;

    let _e439 = (*dir)[1u];
    up = max(_e439, 0f);
    let _e442 = unnamed.fog;
    let _e444 = up;
    c_5 = mix(_e442.xyz, vec3<f32>(0.23f, 0.53f, 0.74f), vec3(smoothstep(0f, 0.54f, _e444)));
    let _e448 = c_5;
    let _e449 = up;
    c_5 = mix(_e448, vec3<f32>(0.105f, 0.275f, 0.52f), vec3(smoothstep(0.46f, 1f, _e449)));
    let _e453 = (*light_4);
    halo = pow(_e453, 9f);
    let _e455 = halo;
    let _e457 = c_5;
    c_5 = (_e457 + (vec3<f32>(0.39f, 0.205f, 0.035f) * _e455));
    let _e459 = (*dir);
    let _e461 = up;
    let _e467 = unnamed.camera[3u];
    st = ((_e459.xz * (1.65f / (_e461 + 0.085f))) + vec2<f32>((_e467 * 0.009f), 0f));
    let _e471 = st;
    param_87 = _e471;
    let _e472 = noise2_u0028_vf2_u003b((&param_87));
    let _e474 = st;
    param_88 = (_e474 * 2.15f);
    let _e476 = noise2_u0028_vf2_u003b((&param_88));
    let _e479 = st;
    param_89 = (_e479 * 5.2f);
    let _e481 = noise2_u0028_vf2_u003b((&param_89));
    cloud = (((0.55f * _e472) + (0.29f * _e476)) + (0.16f * _e481));
    let _e484 = cloud;
    let _e486 = up;
    cover = (smoothstep(0.48f, 0.72f, _e484) * smoothstep(0.015f, 0.19f, _e486));
    let _e489 = cloud;
    cloudTint = mix(vec3<f32>(1f, 0.904f, 0.766f), vec3<f32>(0.606f, 0.655f, 0.733f), vec3(smoothstep(0.54f, 0.75f, _e489)));
    let _e493 = c_5;
    let _e494 = cloudTint;
    let _e495 = halo;
    let _e498 = cover;
    c_5 = mix(_e493, (_e494 + (vec3<f32>(0.28f, 0.152f, 0.025f) * _e495)), vec3((_e498 * 0.85f)));
    let _e502 = (*light_4);
    let _e505 = (*light_4);
    let _e510 = c_5;
    c_5 = (_e510 + (vec3<f32>(1f, 0.725f, 0.386f) * ((pow(_e502, 74f) * 0.55f) + (0.62f * pow(_e505, 580f)))));
    let _e512 = c_5;
    let _e513 = (*light_4);
    return (_e512 + (vec3<f32>(2f, 2f, 2f) * smoothstep(0.99965f, 0.99978f, _e513)));
}

fn softEdge_u0028_() -> f32 {
    var reach_1: f32;
    var ndc_2: vec2<f32>;
    var uv_4: vec2<f32>;
    var d_15: f32;
    var hit_1: vec4<f32>;
    var behind: vec3<f32>;
    var gap_2: f32;
    var local_28: f32;

    let _e435 = screenPosition[3u];
    reach_1 = _e435;
    let _e436 = reach_1;
    if (_e436 <= 0f) {
        return 1f;
    }
    let _e438 = screenPosition;
    let _e441 = screenPosition[2u];
    ndc_2 = (_e438.xy / vec2(_e441));
    let _e444 = ndc_2;
    uv_4 = ((_e444 * 0.5f) + vec2(0.5f));
    let _e449 = uv_4[1u];
    uv_4[1u] = (1f - _e449);
    let _e452 = uv_4;
    let _e453 = textureSampleLevel(sceneDepthTexture, sceneDepthSampler, _e452, 0f);
    d_15 = _e453.x;
    let _e455 = d_15;
    if (_e455 <= 0f) {
        return 1f;
    }
    let _e458 = unnamed_1.cameraInverse;
    let _e459 = ndc_2;
    let _e460 = d_15;
    hit_1 = (_e458 * vec4<f32>(_e459.x, _e459.y, _e460, 1f));
    let _e466 = hit_1[3u];
    let _e467 = hit_1;
    let _e470 = (_e467.xyz / vec3(_e466));
    hit_1[0u] = _e470.x;
    hit_1[1u] = _e470.y;
    hit_1[2u] = _e470.z;
    let _e477 = hit_1;
    let _e479 = world_1;
    behind = (_e477.xyz - _e479);
    let _e481 = behind;
    let _e482 = world_1;
    let _e484 = unnamed.camera;
    if (dot(_e481, (_e482 - _e484.xyz)) > 0f) {
        let _e489 = behind;
        local_28 = length(_e489);
    } else {
        local_28 = 0f;
    }
    let _e491 = local_28;
    gap_2 = _e491;
    let _e492 = reach_1;
    let _e493 = gap_2;
    return smoothstep(0f, _e492, _e493);
}

fn debugView_u0028_() -> i32 {
    if NO_DEBUG_VIEWS {
        return 0i;
    }
    let _e427 = surfaceMode[3u];
    return i32(_e427);
}

fn applyHaze_u0028_vf3_u003b(c_6: ptr<function, vec3<f32>>) -> vec3<f32> {
    var path: vec3<f32>;
    var dist: f32;
    var light_5: f32;
    var air: f32;
    var airColor: vec3<f32>;
    var param_90: f32;
    var param_91: f32;
    var param_92: vec3<f32>;

    let _e437 = unnamed.fog[3u];
    if (_e437 <= 0f) {
        let _e439 = (*c_6);
        return _e439;
    }
    let _e440 = world_1;
    let _e442 = unnamed.camera;
    path = (_e440 - _e442.xyz);
    let _e445 = path;
    dist = length(_e445);
    let _e447 = path;
    let _e448 = dist;
    let _e453 = unnamed.sun;
    light_5 = max(0f, dot((_e447 / vec3(max(_e448, 0.001f))), _e453.xyz));
    let _e459 = unnamed.fog[3u];
    let _e461 = dist;
    let _e466 = world_1[1u];
    air = (1f - exp(((-(_e459) * max(0f, (_e461 - 3f))) * (0.86f + (0.14f * clamp((1f - (_e466 * 0.05f)), 0f, 1f))))));
    let _e475 = light_5;
    param_90 = _e475;
    let _e476 = hazeColor_u0028_f1_u003b((&param_90));
    let _e477 = light_5;
    param_91 = _e477;
    let _e478 = hazeGlow_u0028_f1_u003b((&param_91));
    airColor = (_e476 + _e478);
    let _e480 = (*c_6);
    let _e481 = airColor;
    param_92 = _e481;
    let _e482 = srgbToLinear_u0028_vf3_u003b((&param_92));
    let _e483 = air;
    return mix(_e480, _e482, vec3(_e483));
}

fn rainHeight_u0028_vi2_u003b_i1_u003b(at_4: ptr<function, vec2<i32>>, layer_1: ptr<function, i32>) -> f32 {
    var side_2: i32;

    let _e432 = unnamed_1.rainMap[2i][1u];
    side_2 = i32(_e432);
    let _e434 = side_2;
    let _e436 = (*at_4);
    (*at_4) = (_e436 & vec2((_e434 - 1i)));
    let _e439 = (*layer_1);
    let _e440 = side_2;
    let _e446 = (*at_4)[0u];
    let _e451 = (*at_4)[1u];
    let _e453 = textureLoad(localLightDataTexture, vec2<i32>(((256i + (_e439 * (_e440 >> u32(2i)))) + (_e446 >> u32(2i))), _e451), 0i);
    let _e455 = (*at_4)[0u];
    let _e456 = (_e455 & 3i);
    return select(select(select(_e453[0i], _e453[1i], (1i == _e456)), _e453[2i], (2i == _e456)), _e453[3i], (3i == _e456));
}

fn mapCover_u0028_vf3_u003b_vf3_u003b_i1_u003b(p_8: ptr<function, vec3<f32>>, n_7: ptr<function, vec3<f32>>, layer_2: ptr<function, i32>) -> f32 {
    var local_29: f32;
    var window: vec4<f32>;
    var at_5: vec2<f32>;
    var height: f32;
    var first: vec2<f32>;
    var inside_1: vec2<f32>;
    var texel_3: vec2<i32>;
    var f_4: vec2<f32>;
    var above: vec4<f32>;
    var param_93: vec2<i32>;
    var param_94: i32;
    var param_95: vec2<i32>;
    var param_96: i32;
    var param_97: vec2<i32>;
    var param_98: i32;
    var param_99: vec2<i32>;
    var param_100: i32;
    var covered: vec4<f32>;
    var phi_3236_: bool;

    let _e447 = (*layer_2);
    if (_e447 == 0i) {
        let _e452 = unnamed_1.rainMap[2i][2u];
        local_29 = _e452;
    } else {
        let _e456 = unnamed_1.rainMap[2i][3u];
        local_29 = _e456;
    }
    let _e457 = local_29;
    if (_e457 < 0.5f) {
        return 0f;
    }
    let _e459 = (*layer_2);
    let _e462 = unnamed_1.rainMap[_e459];
    window = _e462;
    let _e463 = (*p_8);
    let _e465 = window;
    let _e468 = (*p_8)[1u];
    let _e474 = unnamed_1.rainMap[2i][0u];
    let _e477 = (*n_7);
    at_5 = ((((_e463.xz + (_e465.zw * _e468)) / vec2(_e474)) + (_e477.xz * 1.5f)) - vec2(0.5f));
    let _e484 = (*p_8)[1u];
    let _e488 = unnamed_1.rainMap[2i][0u];
    let _e491 = (*n_7)[1u];
    height = (_e484 + ((1.5f * _e488) * _e491));
    let _e494 = at_5;
    first = floor(_e494);
    let _e496 = first;
    let _e497 = window;
    inside_1 = (_e496 - _e497.xy);
    let _e500 = inside_1;
    let _e502 = any((_e500 < vec2<f32>(0f, 0f)));
    phi_3236_ = _e502;
    if !(_e502) {
        let _e504 = inside_1;
        let _e508 = unnamed_1.rainMap[2i][1u];
        phi_3236_ = any((_e504 >= vec2((_e508 - 1f))));
    }
    let _e514 = phi_3236_;
    if _e514 {
        return 0f;
    }
    let _e515 = first;
    texel_3 = vec2<i32>(_e515);
    let _e517 = at_5;
    let _e518 = first;
    f_4 = (_e517 - _e518);
    let _e520 = texel_3;
    param_93 = _e520;
    let _e521 = (*layer_2);
    param_94 = _e521;
    let _e522 = rainHeight_u0028_vi2_u003b_i1_u003b((&param_93), (&param_94));
    let _e523 = texel_3;
    param_95 = (_e523 + vec2<i32>(1i, 0i));
    let _e525 = (*layer_2);
    param_96 = _e525;
    let _e526 = rainHeight_u0028_vi2_u003b_i1_u003b((&param_95), (&param_96));
    let _e527 = texel_3;
    param_97 = (_e527 + vec2<i32>(0i, 1i));
    let _e529 = (*layer_2);
    param_98 = _e529;
    let _e530 = rainHeight_u0028_vi2_u003b_i1_u003b((&param_97), (&param_98));
    let _e531 = texel_3;
    param_99 = (_e531 + vec2<i32>(1i, 1i));
    let _e533 = (*layer_2);
    param_100 = _e533;
    let _e534 = rainHeight_u0028_vi2_u003b_i1_u003b((&param_99), (&param_100));
    above = vec4<f32>(_e522, _e526, _e530, _e534);
    let _e536 = above;
    let _e537 = height;
    covered = select(vec4<f32>(0f, 0f, 0f, 0f), vec4<f32>(1f, 1f, 1f, 1f), (_e536 > vec4(_e537)));
    let _e542 = covered[0u];
    let _e544 = covered[1u];
    let _e546 = f_4[0u];
    let _e549 = covered[2u];
    let _e551 = covered[3u];
    let _e553 = f_4[0u];
    let _e556 = f_4[1u];
    return mix(mix(_e542, _e544, _e546), mix(_e549, _e551, _e553), _e556);
}

fn shelterCover_u0028_vf3_u003b(p_9: ptr<function, vec3<f32>>) -> f32 {
    var count_3: i32;
    var slant: vec2<f32>;
    var cover_1: f32;
    var i_2: i32;
    var lo_1: vec3<f32>;
    var hi_1: vec3<f32>;
    var h_1: f32;
    var q_14: vec2<f32>;
    var inside_2: f32;
    var edge_1: f32;

    let _e440 = unnamed_1.weatherData[1i][3u];
    count_3 = i32(_e440);
    let _e444 = unnamed_1.weatherData[2i];
    let _e449 = unnamed_1.weatherData[3i][3u];
    slant = (_e444.xy / vec2(max(_e449, 0.001f)));
    cover_1 = 0f;
    i_2 = 0i;
    loop {
        let _e453 = i_2;
        if (_e453 < 8i) {
            let _e455 = i_2;
            let _e456 = count_3;
            if (_e455 >= _e456) {
                break;
            }
            let _e458 = i_2;
            let _e463 = unnamed_1.weatherData[(4i + (2i * _e458))];
            lo_1 = _e463.xyz;
            let _e465 = i_2;
            let _e470 = unnamed_1.weatherData[(5i + (2i * _e465))];
            hi_1 = _e470.xyz;
            let _e473 = lo_1[1u];
            let _e475 = (*p_9)[1u];
            h_1 = (_e473 - _e475);
            let _e477 = h_1;
            if (_e477 < 0f) {
                continue;
            }
            let _e479 = (*p_9);
            let _e481 = slant;
            let _e482 = h_1;
            q_14 = (_e479.xz - (_e481 * _e482));
            let _e486 = q_14[0u];
            let _e488 = lo_1[0u];
            let _e491 = hi_1[0u];
            let _e493 = q_14[0u];
            let _e497 = q_14[1u];
            let _e499 = lo_1[2u];
            let _e502 = hi_1[2u];
            let _e504 = q_14[1u];
            inside_2 = min(min((_e486 - _e488), (_e491 - _e493)), min((_e497 - _e499), (_e502 - _e504)));
            let _e508 = h_1;
            edge_1 = (0.08f + (0.03f * _e508));
            let _e511 = cover_1;
            let _e512 = edge_1;
            let _e514 = edge_1;
            let _e515 = inside_2;
            cover_1 = max(_e511, smoothstep(-(_e512), _e514, _e515));
            continue;
        } else {
            break;
        }
        continuing {
            let _e518 = i_2;
            i_2 = (_e518 + 1i);
        }
    }
    let _e520 = cover_1;
    return _e520;
}

fn lightningLight_u0028_vf3_u003b_f1_u003b_f1_u003b_vf3_u003b(base_1: ptr<function, vec3<f32>>, metallic: ptr<function, f32>, ao: ptr<function, f32>, n_8: ptr<function, vec3<f32>>) -> vec3<f32> {
    var flash: f32;
    var cover_2: f32;
    var param_101: vec3<f32>;
    var param_102: vec3<f32>;
    var param_103: vec3<f32>;
    var param_104: vec3<f32>;
    var param_105: vec3<f32>;
    var param_106: i32;
    var open: f32;

    let _e442 = unnamed_1.weatherData[1i][2u];
    flash = _e442;
    let _e443 = flash;
    if (NO_WEATHER || (_e443 <= 0f)) {
        return vec3<f32>(0f, 0f, 0f);
    }
    let _e446 = world_1;
    param_101 = _e446;
    let _e447 = shelterCover_u0028_vf3_u003b((&param_101));
    let _e448 = surfaceNormal_1;
    param_102 = _e448;
    param_103 = vec3<f32>(0f, 1f, 0f);
    let _e449 = unitOr_u0028_vf3_u003b_vf3_u003b((&param_102), (&param_103));
    let _e450 = world_1;
    param_104 = _e450;
    param_105 = _e449;
    param_106 = 0i;
    let _e451 = mapCover_u0028_vf3_u003b_vf3_u003b_i1_u003b((&param_104), (&param_105), (&param_106));
    cover_2 = max(_e447, _e451);
    let _e453 = cover_2;
    open = (1f - (0.75f * _e453));
    let _e456 = flash;
    let _e457 = open;
    let _e461 = unnamed_1.weatherData[3i];
    let _e464 = (*base_1);
    let _e466 = (*metallic);
    let _e469 = (*ao);
    let _e472 = (*n_8)[1u];
    return (((((_e461.xyz * (_e456 * _e457)) * _e464) * (1f - _e466)) * _e469) * (0.35f + (0.65f * max(_e472, 0f))));
}

fn innerTile_u0028_vf2_u003b_f1_u003b(uv_5: ptr<function, vec2<f32>>, pitch: ptr<function, f32>) -> vec2<f32> {
    let _e428 = (*uv_5);
    let _e429 = (*pitch);
    let _e434 = (*pitch);
    return ((vec2(1f) + (_e428 * (_e429 - 2f))) / vec2(_e434));
}

fn pointFace_u0028_vf3_u003b(ray: ptr<function, vec3<f32>>) -> i32 {
    var a_3: vec3<f32>;
    var phi_4248_: bool;

    let _e428 = (*ray);
    a_3 = abs(_e428);
    let _e431 = a_3[0u];
    let _e433 = a_3[1u];
    let _e434 = (_e431 >= _e433);
    phi_4248_ = _e434;
    if _e434 {
        let _e436 = a_3[0u];
        let _e438 = a_3[2u];
        phi_4248_ = (_e436 >= _e438);
    }
    let _e441 = phi_4248_;
    if _e441 {
        let _e443 = (*ray)[0u];
        return select(1i, 0i, (_e443 >= 0f));
    }
    let _e447 = a_3[1u];
    let _e449 = a_3[2u];
    if (_e447 >= _e449) {
        let _e452 = (*ray)[1u];
        return select(3i, 2i, (_e452 >= 0f));
    }
    let _e456 = (*ray)[2u];
    return select(5i, 4i, (_e456 >= 0f));
}

fn cubeFace_u0028_vf3_u003b_f1_u003b(d_16: ptr<function, vec3<f32>>, pitch_1: ptr<function, f32>) -> vec2<f32> {
    var face: i32;
    var param_107: vec3<f32>;
    var st_1: vec2<f32>;
    var local_30: f32;
    var local_31: f32;
    var local_32: f32;
    var param_108: vec2<f32>;
    var param_109: f32;

    let _e436 = (*d_16);
    param_107 = _e436;
    let _e437 = pointFace_u0028_vf3_u003b((&param_107));
    face = _e437;
    let _e438 = face;
    if (_e438 < 2i) {
        let _e440 = face;
        if (_e440 == 0i) {
            let _e443 = (*d_16)[2u];
            local_30 = -(_e443);
        } else {
            let _e446 = (*d_16)[2u];
            local_30 = _e446;
        }
        let _e447 = local_30;
        let _e449 = (*d_16)[1u];
        let _e453 = (*d_16)[0u];
        st_1 = (vec2<f32>(_e447, -(_e449)) / vec2(abs(_e453)));
    } else {
        let _e457 = face;
        if (_e457 < 4i) {
            let _e460 = (*d_16)[0u];
            let _e461 = face;
            if (_e461 == 2i) {
                let _e464 = (*d_16)[2u];
                local_31 = _e464;
            } else {
                let _e466 = (*d_16)[2u];
                local_31 = -(_e466);
            }
            let _e468 = local_31;
            let _e471 = (*d_16)[1u];
            st_1 = (vec2<f32>(_e460, _e468) / vec2(abs(_e471)));
        } else {
            let _e475 = face;
            if (_e475 == 4i) {
                let _e478 = (*d_16)[0u];
                local_32 = _e478;
            } else {
                let _e480 = (*d_16)[0u];
                local_32 = -(_e480);
            }
            let _e482 = local_32;
            let _e484 = (*d_16)[1u];
            let _e488 = (*d_16)[2u];
            st_1 = (vec2<f32>(_e482, -(_e484)) / vec2(abs(_e488)));
        }
    }
    let _e492 = face;
    let _e495 = st_1;
    param_108 = ((_e495 * 0.5f) + vec2(0.5f));
    let _e499 = (*pitch_1);
    param_109 = _e499;
    let _e500 = innerTile_u0028_vf2_u003b_f1_u003b((&param_108), (&param_109));
    return (vec2<f32>(f32(_e492), 0f) + _e500);
}

fn liveTexel_u0028_vf4_u003b_vf3_u003b_i1_u003b(area_1: ptr<function, vec4<f32>>, d_17: ptr<function, vec3<f32>>, level: ptr<function, i32>) -> vec4<f32> {
    var side_3: f32;
    var firstRow: f32;
    var i_3: i32;
    var at_6: vec2<f32>;
    var param_110: vec3<f32>;
    var param_111: f32;

    let _e436 = (*area_1)[2u];
    side_3 = _e436;
    firstRow = 0f;
    i_3 = 0i;
    loop {
        let _e437 = i_3;
        let _e438 = (*level);
        if (_e437 < _e438) {
            let _e440 = side_3;
            let _e442 = firstRow;
            firstRow = (_e442 + (_e440 + 2f));
            let _e444 = side_3;
            side_3 = max((0.5f * _e444), 8f);
            continue;
        } else {
            break;
        }
        continuing {
            let _e447 = i_3;
            i_3 = (_e447 + 1i);
        }
    }
    let _e449 = side_3;
    let _e451 = (*d_17);
    param_110 = _e451;
    param_111 = (_e449 + 2f);
    let _e452 = cubeFace_u0028_vf3_u003b_f1_u003b((&param_110), (&param_111));
    let _e453 = side_3;
    at_6 = (_e452 * (_e453 + 2f));
    let _e456 = (*area_1);
    let _e459 = at_6[0u];
    let _e461 = at_6[1u];
    let _e462 = firstRow;
    let _e466 = textureDimensions(environmentMapTexture, 0i);
    let _e470 = textureSampleLevel(environmentMapTexture, environmentMapSampler, ((_e456.xy + vec2<f32>(_e459, (_e461 + _e462))) / vec2<f32>(vec2<i32>(_e466))), 0f);
    return _e470;
}

fn liveReflection_u0028_vf3_u003b_vf3_u003b_f1_u003b(n_9: ptr<function, vec3<f32>>, r: ptr<function, vec3<f32>>, roughness_1: ptr<function, f32>) -> vec4<f32> {
    var liveSum: vec4<f32>;
    var count_4: i32;
    var i_4: i32;
    var shape: vec4<f32>;
    var size_2: vec4<f32>;
    var area_2: vec4<f32>;
    var inside_3: vec3<f32>;
    var margin: f32;
    var w: f32;
    var local_33: f32;
    var from_: vec3<f32>;
    var start_1: vec3<f32>;
    var away_1: f32;
    var side_4: vec3<f32>;
    var across_1: vec3<f32>;
    var rayBend: f32;
    var rayArc: f32;
    var steps: i32;
    var open_1: bool;
    var param_112: vec4<f32>;
    var param_113: vec3<f32>;
    var param_114: i32;
    var rayHidden: bool;
    var last_1: f32;
    var hit_2: f32;
    var texel_4: f32;
    var edge_2: f32;
    var gap_3: f32;
    var edgeFar: f32;
    var rayRun: f32;
    var at_7: vec3<f32>;
    var k_2: i32;
    var angle: f32;
    var d_18: vec3<f32>;
    var rayFar: f32;
    var param_115: vec4<f32>;
    var param_116: vec3<f32>;
    var param_117: i32;
    var lo_2: f32;
    var hi_2: f32;
    var b_2: i32;
    var mid: f32;
    var param_118: vec4<f32>;
    var param_119: vec3<f32>;
    var param_120: i32;
    var beyond_1: f32;
    var param_121: vec4<f32>;
    var param_122: vec3<f32>;
    var param_123: i32;
    var param_124: vec4<f32>;
    var param_125: vec3<f32>;
    var param_126: i32;
    var coneWidth: f32;
    var local_34: f32;
    var param_127: vec4<f32>;
    var param_128: vec3<f32>;
    var param_129: i32;
    var level_1: f32;
    var light_6: vec3<f32>;
    var param_130: vec4<f32>;
    var param_131: vec3<f32>;
    var param_132: i32;
    var param_133: vec4<f32>;
    var param_134: vec3<f32>;
    var param_135: i32;
    var phi_7750_: bool;
    var phi_8097_: bool;

    liveSum = vec4<f32>(0f, 0f, 0f, 0f);
    if NO_LIVE_REFLECTIONS {
        let _e494 = liveSum;
        return _e494;
    }
    let _e498 = unnamed_1.liveProbes[0i][0u];
    count_4 = i32(_e498);
    i_4 = 0i;
    loop {
        let _e500 = i_4;
        if (_e500 < 4i) {
            let _e502 = i_4;
            let _e503 = count_4;
            let _e504 = (_e502 >= _e503);
            phi_7750_ = _e504;
            if !(_e504) {
                let _e507 = liveSum[3u];
                phi_7750_ = (_e507 >= 1f);
            }
            let _e510 = phi_7750_;
            if _e510 {
                break;
            }
            let _e511 = i_4;
            let _e516 = unnamed_1.liveProbes[(1i + (3i * _e511))];
            shape = _e516;
            let _e517 = i_4;
            let _e522 = unnamed_1.liveProbes[(2i + (3i * _e517))];
            size_2 = _e522;
            let _e523 = i_4;
            let _e528 = unnamed_1.liveProbes[(3i + (3i * _e523))];
            area_2 = _e528;
            let _e529 = size_2;
            let _e531 = world_1;
            let _e532 = shape;
            inside_3 = (_e529.xyz - abs((_e531 - _e532.xyz)));
            let _e538 = inside_3[0u];
            let _e540 = inside_3[1u];
            let _e542 = inside_3[2u];
            margin = min(_e538, min(_e540, _e542));
            let _e545 = margin;
            if (_e545 <= 0f) {
                continue;
            }
            let _e548 = shape[3u];
            if (_e548 > 0f) {
                let _e550 = margin;
                let _e552 = shape[3u];
                local_33 = min((_e550 / _e552), 1f);
            } else {
                local_33 = 1f;
            }
            let _e555 = local_33;
            let _e557 = liveSum[3u];
            w = min(_e555, (1f - _e557));
            let _e560 = world_1;
            let _e561 = shape;
            from_ = (_e560 - _e561.xyz);
            let _e564 = from_;
            let _e565 = (*n_9);
            let _e566 = from_;
            start_1 = (_e564 + (_e565 * (0.02f + (0.01f * length(_e566)))));
            let _e572 = start_1;
            away_1 = length(_e572);
            let _e574 = start_1;
            let _e575 = away_1;
            side_4 = (_e574 / vec3(_e575));
            let _e578 = (*r);
            let _e579 = (*r);
            let _e580 = side_4;
            let _e582 = side_4;
            across_1 = (_e578 - (_e582 * dot(_e579, _e580)));
            let _e585 = across_1;
            rayBend = length(_e585);
            let _e587 = rayBend;
            let _e588 = (*r);
            let _e589 = side_4;
            rayArc = atan2(_e587, dot(_e588, _e589));
            let _e592 = rayBend;
            let _e594 = across_1;
            across_1 = (_e594 / vec3(max(_e592, 0.0001f)));
            let _e597 = rayArc;
            steps = i32(clamp(ceil((_e597 * 14f)), 2f, 40f));
            let _e602 = away_1;
            let _e603 = area_2;
            param_112 = _e603;
            let _e604 = side_4;
            param_113 = _e604;
            param_114 = 0i;
            let _e605 = liveTexel_u0028_vf4_u003b_vf3_u003b_i1_u003b((&param_112), (&param_113), (&param_114));
            open_1 = ((_e602 * _e605.w) < 1.04f);
            let _e609 = open_1;
            rayHidden = !(_e609);
            last_1 = 0f;
            hit_2 = -1f;
            let _e612 = area_2[2u];
            texel_4 = (3f / _e612);
            edge_2 = 0f;
            gap_3 = 1000000000000000000000000000000f;
            edgeFar = 0f;
            rayRun = 0f;
            let _e614 = (*r);
            at_7 = _e614;
            k_2 = 1i;
            loop {
                let _e615 = k_2;
                if (_e615 <= 40i) {
                    let _e617 = k_2;
                    let _e618 = steps;
                    if (_e617 > _e618) {
                        break;
                    }
                    let _e620 = rayArc;
                    let _e621 = k_2;
                    let _e624 = steps;
                    angle = ((_e620 * f32(_e621)) / f32(_e624));
                    let _e627 = angle;
                    let _e629 = side_4;
                    let _e631 = angle;
                    let _e633 = across_1;
                    d_18 = ((_e629 * cos(_e627)) + (_e633 * sin(_e631)));
                    let _e636 = away_1;
                    let _e637 = rayBend;
                    let _e639 = rayArc;
                    let _e640 = angle;
                    rayFar = ((_e636 * _e637) / max(sin((_e639 - _e640)), 0.00001f));
                    let _e645 = rayFar;
                    let _e646 = area_2;
                    param_115 = _e646;
                    let _e647 = d_18;
                    param_116 = _e647;
                    param_117 = 0i;
                    let _e648 = liveTexel_u0028_vf4_u003b_vf3_u003b_i1_u003b((&param_115), (&param_116), (&param_117));
                    if ((_e645 * _e648.w) <= 1.02f) {
                        open_1 = true;
                        rayHidden = false;
                        let _e652 = d_18;
                        at_7 = _e652;
                    } else {
                        let _e653 = open_1;
                        if _e653 {
                            let _e654 = last_1;
                            lo_2 = _e654;
                            let _e655 = angle;
                            hi_2 = _e655;
                            b_2 = 0i;
                            loop {
                                let _e656 = b_2;
                                if (_e656 < 5i) {
                                    let _e658 = lo_2;
                                    let _e659 = hi_2;
                                    mid = (0.5f * (_e658 + _e659));
                                    let _e662 = mid;
                                    let _e664 = side_4;
                                    let _e666 = mid;
                                    let _e668 = across_1;
                                    d_18 = ((_e664 * cos(_e662)) + (_e668 * sin(_e666)));
                                    let _e671 = away_1;
                                    let _e672 = rayBend;
                                    let _e674 = area_2;
                                    param_118 = _e674;
                                    let _e675 = d_18;
                                    param_119 = _e675;
                                    param_120 = 0i;
                                    let _e676 = liveTexel_u0028_vf4_u003b_vf3_u003b_i1_u003b((&param_118), (&param_119), (&param_120));
                                    let _e679 = rayArc;
                                    let _e680 = mid;
                                    if (((_e671 * _e672) * _e676.w) > sin((_e679 - _e680))) {
                                        let _e684 = mid;
                                        hi_2 = _e684;
                                    } else {
                                        let _e685 = mid;
                                        lo_2 = _e685;
                                    }
                                    continue;
                                } else {
                                    break;
                                }
                                continuing {
                                    let _e686 = b_2;
                                    b_2 = (_e686 + 1i);
                                }
                            }
                            let _e688 = hi_2;
                            let _e689 = texel_4;
                            let _e692 = side_4;
                            let _e694 = hi_2;
                            let _e695 = texel_4;
                            let _e698 = across_1;
                            let _e701 = area_2;
                            param_121 = _e701;
                            param_122 = ((_e692 * cos((_e688 + _e689))) + (_e698 * sin((_e694 + _e695))));
                            param_123 = 0i;
                            let _e702 = liveTexel_u0028_vf4_u003b_vf3_u003b_i1_u003b((&param_121), (&param_122), (&param_123));
                            beyond_1 = _e702.w;
                            let _e704 = away_1;
                            let _e705 = hi_2;
                            let _e708 = rayArc;
                            let _e709 = hi_2;
                            rayRun = ((_e704 * sin(_e705)) / max(sin((_e708 - _e709)), 0.00001f));
                            let _e714 = hi_2;
                            let _e715 = texel_4;
                            let _e718 = side_4;
                            let _e720 = hi_2;
                            let _e721 = texel_4;
                            let _e724 = across_1;
                            at_7 = ((_e718 * cos((_e714 - _e715))) + (_e724 * sin((_e720 - _e721))));
                            let _e727 = area_2;
                            param_124 = _e727;
                            let _e728 = at_7;
                            param_125 = _e728;
                            param_126 = 0i;
                            let _e729 = liveTexel_u0028_vf4_u003b_vf3_u003b_i1_u003b((&param_124), (&param_125), (&param_126));
                            let _e731 = beyond_1;
                            if (_e729.w > (0.85f * _e731)) {
                                let _e734 = hi_2;
                                let _e736 = side_4;
                                let _e738 = hi_2;
                                let _e740 = across_1;
                                at_7 = ((_e736 * cos(_e734)) + (_e740 * sin(_e738)));
                                let _e743 = rayRun;
                                hit_2 = _e743;
                                break;
                            }
                            open_1 = false;
                            let _e744 = hi_2;
                            edge_2 = _e744;
                            let _e745 = beyond_1;
                            edgeFar = (1f / max(_e745, 0.0001f));
                            let _e748 = away_1;
                            let _e749 = rayBend;
                            let _e751 = rayArc;
                            let _e752 = hi_2;
                            let _e757 = edgeFar;
                            gap_3 = (((_e748 * _e749) / max(sin((_e751 - _e752)), 0.00001f)) - _e757);
                        }
                    }
                    let _e759 = open_1;
                    let _e760 = !(_e759);
                    phi_8097_ = _e760;
                    if _e760 {
                        let _e761 = gap_3;
                        let _e762 = angle;
                        let _e763 = edge_2;
                        let _e766 = edgeFar;
                        phi_8097_ = (_e761 < min(((0.7f * (_e762 - _e763)) * _e766), 1f));
                    }
                    let _e771 = phi_8097_;
                    if _e771 {
                        let _e772 = edge_2;
                        let _e773 = texel_4;
                        let _e776 = side_4;
                        let _e778 = edge_2;
                        let _e779 = texel_4;
                        let _e782 = across_1;
                        at_7 = ((_e776 * cos((_e772 + _e773))) + (_e782 * sin((_e778 + _e779))));
                        let _e785 = rayRun;
                        hit_2 = _e785;
                        break;
                    }
                    let _e786 = angle;
                    last_1 = _e786;
                    continue;
                } else {
                    break;
                }
                continuing {
                    let _e787 = k_2;
                    k_2 = (_e787 + 1i);
                }
            }
            let _e789 = rayHidden;
            if _e789 {
                let _e790 = (*roughness_1);
                local_34 = max(_e790, 0.5f);
            } else {
                let _e792 = (*roughness_1);
                local_34 = _e792;
            }
            let _e793 = local_34;
            coneWidth = _e793;
            let _e794 = hit_2;
            if (_e794 >= 0f) {
                let _e796 = (*roughness_1);
                let _e797 = hit_2;
                let _e798 = area_2;
                param_127 = _e798;
                let _e799 = at_7;
                param_128 = _e799;
                param_129 = 0i;
                let _e800 = liveTexel_u0028_vf4_u003b_vf3_u003b_i1_u003b((&param_127), (&param_128), (&param_129));
                coneWidth = min((_e796 * sqrt(min((_e797 * _e800.w), 4f))), 1f);
            }
            let _e807 = coneWidth;
            level_1 = (5f * _e807);
            let _e809 = level_1;
            let _e812 = area_2;
            param_130 = _e812;
            let _e813 = at_7;
            param_131 = _e813;
            param_132 = i32(floor(_e809));
            let _e814 = liveTexel_u0028_vf4_u003b_vf3_u003b_i1_u003b((&param_130), (&param_131), (&param_132));
            let _e816 = level_1;
            let _e819 = area_2;
            param_133 = _e819;
            let _e820 = at_7;
            param_134 = _e820;
            param_135 = i32(ceil(_e816));
            let _e821 = liveTexel_u0028_vf4_u003b_vf3_u003b_i1_u003b((&param_133), (&param_134), (&param_135));
            let _e823 = level_1;
            light_6 = mix(_e814.xyz, _e821.xyz, vec3(fract(_e823)));
            let _e827 = light_6;
            let _e829 = size_2[3u];
            let _e830 = (_e827 * _e829);
            let _e835 = w;
            let _e837 = liveSum;
            liveSum = (_e837 + (vec4<f32>(_e830.x, _e830.y, _e830.z, 1f) * _e835));
            continue;
        } else {
            break;
        }
        continuing {
            let _e839 = i_4;
            i_4 = (_e839 + 1i);
        }
    }
    let _e841 = liveSum;
    return _e841;
}

fn environmentFace_u0028_vf3_u003b_f1_u003b(direction: ptr<function, vec3<f32>>, pitch_2: ptr<function, f32>) -> vec2<f32> {
    var c_7: f32;
    var s: f32;
    var param_136: vec3<f32>;
    var param_137: f32;

    let _e435 = unnamed_1.localLights[0i][2u];
    c_7 = _e435;
    let _e439 = unnamed_1.localLights[0i][3u];
    s = _e439;
    let _e440 = c_7;
    let _e442 = (*direction)[0u];
    let _e444 = s;
    let _e446 = (*direction)[2u];
    let _e450 = (*direction)[1u];
    let _e451 = s;
    let _e453 = (*direction)[0u];
    let _e455 = c_7;
    let _e457 = (*direction)[2u];
    param_136 = vec3<f32>(((_e440 * _e442) - (_e444 * _e446)), _e450, ((_e451 * _e453) + (_e455 * _e457)));
    let _e461 = (*pitch_2);
    param_137 = _e461;
    let _e462 = cubeFace_u0028_vf3_u003b_f1_u003b((&param_136), (&param_137));
    return _e462;
}

fn layerDiffuse_u0028_vf2_u003b_f1_u003b_vf2_u003b(face_1: ptr<function, vec2<f32>>, layer_3: ptr<function, f32>, grid: ptr<function, vec2<f32>>) -> vec3<f32> {
    let _e429 = (*face_1);
    let _e430 = (*layer_3);
    let _e435 = (*grid);
    let _e437 = textureSampleLevel(environmentMapTexture, environmentMapSampler, ((_e429 + vec2<f32>(0f, (6f + (8f * _e430)))) / _e435), 0f);
    return _e437.xyz;
}

fn layerSpecular_u0028_vf2_u003b_f1_u003b_f1_u003b_vf2_u003b(face_2: ptr<function, vec2<f32>>, layer_4: ptr<function, f32>, roughness_2: ptr<function, f32>, grid_1: ptr<function, vec2<f32>>) -> vec3<f32> {
    var row: f32;
    var lo_3: vec2<f32>;
    var hi_3: vec2<f32>;

    let _e433 = (*roughness_2);
    row = (_e433 * 5f);
    let _e435 = (*face_2);
    let _e436 = row;
    let _e438 = (*layer_4);
    lo_3 = (_e435 + vec2<f32>(0f, (floor(_e436) + (8f * _e438))));
    let _e443 = (*face_2);
    let _e444 = row;
    let _e446 = (*layer_4);
    hi_3 = (_e443 + vec2<f32>(0f, (ceil(_e444) + (8f * _e446))));
    let _e451 = lo_3;
    let _e452 = (*grid_1);
    let _e454 = textureSampleLevel(environmentMapTexture, environmentMapSampler, (_e451 / _e452), 0f);
    let _e456 = hi_3;
    let _e457 = (*grid_1);
    let _e459 = textureSampleLevel(environmentMapTexture, environmentMapSampler, (_e456 / _e457), 0f);
    let _e461 = row;
    return mix(_e454.xyz, _e459.xyz, vec3(fract(_e461)));
}

fn probeDirection_u0028_i1_u003b_vf3_u003b_vf3_u003b(i_5: ptr<function, i32>, p_10: ptr<function, vec3<f32>>, r_1: ptr<function, vec3<f32>>) -> vec3<f32> {
    var center_1: vec3<f32>;
    var extents: vec3<f32>;
    var low: vec3<f32>;
    var high: vec3<f32>;
    var t_1: f32;
    var axis: i32;
    var local_35: vec3<f32>;

    let _e436 = (*i_5);
    let _e441 = unnamed_1.reflectionData[(4i + (2i * _e436))];
    center_1 = _e441.xyz;
    let _e443 = (*i_5);
    let _e448 = unnamed_1.reflectionData[(5i + (2i * _e443))];
    extents = _e448.xyz;
    let _e450 = center_1;
    let _e451 = extents;
    let _e453 = (*p_10);
    low = ((_e450 - _e451) - _e453);
    let _e455 = center_1;
    let _e456 = extents;
    let _e458 = (*p_10);
    high = ((_e455 + _e456) - _e458);
    t_1 = 1000000000000000000000000000000f;
    axis = 0i;
    loop {
        let _e460 = axis;
        if (_e460 < 3i) {
            let _e462 = axis;
            let _e464 = (*r_1)[_e462];
            if (abs(_e464) >= 0.000001f) {
                let _e467 = t_1;
                let _e468 = axis;
                let _e470 = low[_e468];
                let _e471 = axis;
                let _e473 = (*r_1)[_e471];
                let _e475 = axis;
                let _e477 = high[_e475];
                let _e478 = axis;
                let _e480 = (*r_1)[_e478];
                t_1 = min(_e467, max((_e470 / _e473), (_e477 / _e480)));
            }
            continue;
        } else {
            break;
        }
        continuing {
            let _e484 = axis;
            axis = (_e484 + 1i);
        }
    }
    let _e486 = t_1;
    if (_e486 < 100000000000000000000000000000f) {
        let _e488 = (*p_10);
        let _e489 = (*r_1);
        let _e490 = t_1;
        let _e494 = center_1;
        local_35 = ((_e488 + (_e489 * max(_e490, 0f))) - _e494);
    } else {
        let _e496 = (*r_1);
        local_35 = _e496;
    }
    let _e497 = local_35;
    return _e497;
}

fn probeWeight_u0028_i1_u003b_vf3_u003b(i_6: ptr<function, i32>, p_11: ptr<function, vec3<f32>>) -> f32 {
    var shape_1: vec4<f32>;
    var size_3: vec4<f32>;
    var inside_4: vec3<f32>;
    var margin_1: f32;
    var local_36: f32;

    let _e433 = (*i_6);
    let _e438 = unnamed_1.reflectionData[(4i + (2i * _e433))];
    shape_1 = _e438;
    let _e439 = (*i_6);
    let _e444 = unnamed_1.reflectionData[(5i + (2i * _e439))];
    size_3 = _e444;
    let _e445 = size_3;
    let _e447 = (*p_11);
    let _e448 = shape_1;
    inside_4 = (_e445.xyz - abs((_e447 - _e448.xyz)));
    let _e454 = inside_4[0u];
    let _e456 = inside_4[1u];
    let _e458 = inside_4[2u];
    margin_1 = min(_e454, min(_e456, _e458));
    let _e461 = margin_1;
    if (_e461 <= 0f) {
        return 0f;
    }
    let _e464 = shape_1[3u];
    if (_e464 > 0f) {
        let _e466 = margin_1;
        let _e468 = shape_1[3u];
        local_36 = min((_e466 / _e468), 1f);
    } else {
        local_36 = 1f;
    }
    let _e471 = local_36;
    return _e471;
}

fn octahedral_u0028_vf3_u003b(d_19: ptr<function, vec3<f32>>) -> vec2<f32> {
    var a_4: vec3<f32>;
    var p_12: vec2<f32>;

    let _e429 = (*d_19);
    a_4 = abs(_e429);
    let _e431 = (*d_19);
    let _e434 = a_4[0u];
    let _e436 = a_4[1u];
    let _e439 = a_4[2u];
    p_12 = (_e431.xy / vec2(((_e434 + _e436) + _e439)));
    let _e444 = (*d_19)[2u];
    if (_e444 < 0f) {
        let _e446 = p_12;
        let _e452 = p_12[0u];
        let _e456 = p_12[1u];
        p_12 = ((vec2(1f) - abs(_e446.yx)) * vec2<f32>(select(-1f, 1f, (_e452 >= 0f)), select(-1f, 1f, (_e456 >= 0f))));
    }
    let _e461 = p_12;
    return ((_e461 * 0.5f) + vec2(0.5f));
}

fn probeLight_u0028_vf3_u003b_vf3_u003b(n_10: ptr<function, vec3<f32>>, v_4: ptr<function, vec3<f32>>) -> vec4<f32> {
    var count_5: vec3<i32>;
    var spacing: vec3<f32>;
    var last_2: vec3<f32>;
    var cell_1: vec3<f32>;
    var beyond_2: vec3<f32>;
    var inside_5: f32;
    var nearest: f32;
    var from_1: vec3<f32>;
    var low_1: vec3<i32>;
    var part_1: vec3<f32>;
    var columns_1: i32;
    var across_2: vec4<f32>;
    var light_7: vec3<f32>;
    var total: f32;
    var i_7: i32;
    var corner_1: vec3<i32>;
    var share_1: vec3<f32>;
    var weight_1: f32;
    var at_8: vec3<i32>;
    var index_1: i32;
    var x_2: i32;
    var y_2: i32;
    var probe: vec3<f32>;
    var facing: f32;
    var param_138: vec3<f32>;
    var param_139: vec3<f32>;
    var away_2: vec3<f32>;
    var range_2: f32;
    var tile: vec2<f32>;
    var param_140: vec3<f32>;
    var param_141: vec3<f32>;
    var param_142: vec3<f32>;
    var moments: vec2<f32>;
    var variance: f32;
    var past: f32;
    var seen: f32;
    var param_143: i32;
    var param_144: i32;
    var param_145: i32;
    var param_146: i32;
    var param_147: i32;
    var param_148: i32;
    var param_149: i32;
    var param_150: i32;

    let _e474 = unnamed_1.bakedLight[3i];
    count_5 = vec3<i32>(_e474.xyz);
    let _e478 = count_5[0u];
    if (_e478 < 1i) {
        return vec4<f32>(0f, 0f, 0f, 0f);
    }
    let _e482 = unnamed_1.bakedLight[2i];
    spacing = _e482.xyz;
    let _e484 = count_5;
    last_2 = vec3<f32>((_e484 - vec3(1i)));
    let _e488 = world_1;
    let _e491 = unnamed_1.bakedLight[1i];
    let _e494 = spacing;
    cell_1 = ((_e488 - _e491.xyz) / _e494);
    let _e496 = cell_1;
    let _e498 = cell_1;
    let _e499 = last_2;
    beyond_2 = max(max(-(_e496), (_e498 - _e499)), vec3<f32>(0f, 0f, 0f));
    let _e504 = beyond_2[0u];
    let _e506 = beyond_2[1u];
    let _e508 = beyond_2[2u];
    inside_5 = min((2f - (2f * max(_e504, max(_e506, _e508)))), 1f);
    let _e514 = inside_5;
    if (_e514 <= 0f) {
        return vec4<f32>(0f, 0f, 0f, 0f);
    }
    let _e517 = spacing[0u];
    let _e519 = spacing[1u];
    let _e521 = spacing[2u];
    nearest = min(_e517, min(_e519, _e521));
    let _e524 = world_1;
    let _e525 = (*n_10);
    let _e527 = (*v_4);
    let _e531 = nearest;
    from_1 = (_e524 + ((((_e525 * 0.6f) + (_e527 * 0.4f)) * 0.25f) * _e531));
    let _e534 = cell_1;
    let _e536 = last_2;
    low_1 = vec3<i32>(clamp(floor(_e534), vec3<f32>(0f, 0f, 0f), _e536));
    let _e539 = cell_1;
    let _e540 = low_1;
    part_1 = clamp((_e539 - vec3<f32>(_e540)), vec3<f32>(0f, 0f, 0f), vec3<f32>(1f, 1f, 1f));
    let _e547 = unnamed_1.bakedLight[0i][2u];
    columns_1 = (i32(_e547) / 8i);
    let _e550 = (*n_10);
    across_2 = vec4<f32>(1f, _e550.x, _e550.y, _e550.z);
    light_7 = vec3<f32>(0f, 0f, 0f);
    total = 0f;
    i_7 = 0i;
    loop {
        let _e555 = i_7;
        if (_e555 < 8i) {
            let _e557 = i_7;
            let _e559 = i_7;
            let _e563 = i_7;
            corner_1 = vec3<i32>((_e557 & 1i), ((_e559 >> u32(1i)) & 1i), (_e563 >> u32(2i)));
            let _e567 = part_1;
            let _e570 = part_1;
            let _e571 = corner_1;
            share_1 = mix((vec3(1f) - _e567), _e570, vec3<f32>(_e571));
            let _e575 = share_1[0u];
            let _e577 = share_1[1u];
            let _e580 = share_1[2u];
            weight_1 = ((_e575 * _e577) * _e580);
            let _e582 = weight_1;
            if (_e582 < 0.0001f) {
                continue;
            }
            let _e584 = low_1;
            let _e585 = corner_1;
            let _e587 = count_5;
            at_8 = min((_e584 + _e585), (_e587 - vec3(1i)));
            let _e592 = at_8[2u];
            let _e594 = count_5[1u];
            let _e597 = at_8[1u];
            let _e600 = count_5[0u];
            let _e603 = at_8[0u];
            index_1 = ((((_e592 * _e594) + _e597) * _e600) + _e603);
            let _e605 = index_1;
            let _e606 = columns_1;
            x_2 = ((_e605 - (i32(floor((f32(_e605) / f32(_e606)))) * _e606)) * 8i);
            let _e618 = unnamed_1.bakedLight[1i][3u];
            let _e620 = index_1;
            let _e621 = columns_1;
            y_2 = (i32(_e618) + ((_e620 / _e621) * 9i));
            let _e627 = unnamed_1.bakedLight[1i];
            let _e629 = at_8;
            let _e631 = spacing;
            probe = (_e627.xyz + (vec3<f32>(_e629) * _e631));
            let _e634 = probe;
            let _e635 = world_1;
            param_138 = (_e634 - _e635);
            let _e637 = (*n_10);
            param_139 = _e637;
            let _e638 = unitOr_u0028_vf3_u003b_vf3_u003b((&param_138), (&param_139));
            let _e639 = (*n_10);
            facing = ((0.5f * dot(_e638, _e639)) + 0.5f);
            let _e643 = facing;
            let _e644 = facing;
            let _e647 = weight_1;
            weight_1 = (_e647 * ((_e643 * _e644) + 0.05f));
            let _e649 = from_1;
            let _e650 = probe;
            away_2 = (_e649 - _e650);
            let _e652 = away_2;
            range_2 = length(_e652);
            let _e654 = x_2;
            let _e656 = y_2;
            let _e662 = away_2;
            param_140 = _e662;
            let _e663 = (*n_10);
            param_141 = _e663;
            let _e664 = unitOr_u0028_vf3_u003b_vf3_u003b((&param_140), (&param_141));
            param_142 = _e664;
            let _e665 = octahedral_u0028_vf3_u003b((&param_142));
            tile = ((vec2<f32>(f32(_e654), f32((_e656 + 1i))) + vec2(1f)) + (_e665 * 6f));
            let _e670 = unnamed_1.bakedLight[0i];
            let _e672 = tile;
            let _e674 = textureDimensions(environmentMapTexture, 0i);
            let _e678 = textureSampleLevel(environmentMapTexture, environmentMapSampler, ((_e670.xy + _e672) / vec2<f32>(vec2<i32>(_e674))), 0f);
            moments = _e678.xy;
            let _e680 = range_2;
            let _e682 = moments[0u];
            if (_e680 > _e682) {
                let _e685 = moments[1u];
                let _e687 = moments[0u];
                let _e689 = moments[0u];
                variance = abs((_e685 - (_e687 * _e689)));
                let _e693 = range_2;
                let _e695 = moments[0u];
                past = (_e693 - _e695);
                let _e697 = variance;
                let _e698 = variance;
                let _e699 = past;
                let _e700 = past;
                seen = (_e697 / max((_e698 + (_e699 * _e700)), 0.00000001f));
                let _e705 = seen;
                let _e706 = seen;
                let _e708 = seen;
                let _e711 = weight_1;
                weight_1 = (_e711 * max(((_e705 * _e706) * _e708), 0.0001f));
            }
            let _e713 = x_2;
            param_143 = (_e713 + 3i);
            let _e715 = y_2;
            param_144 = _e715;
            let _e716 = bakedTexel_u0028_i1_u003b_i1_u003b((&param_143), (&param_144));
            if (_e716.x < 0.5f) {
                let _e719 = weight_1;
                weight_1 = (_e719 * 0.001f);
            }
            let _e721 = weight_1;
            let _e722 = x_2;
            param_145 = _e722;
            let _e723 = y_2;
            param_146 = _e723;
            let _e724 = bakedTexel_u0028_i1_u003b_i1_u003b((&param_145), (&param_146));
            let _e725 = across_2;
            let _e727 = x_2;
            param_147 = (_e727 + 1i);
            let _e729 = y_2;
            param_148 = _e729;
            let _e730 = bakedTexel_u0028_i1_u003b_i1_u003b((&param_147), (&param_148));
            let _e731 = across_2;
            let _e733 = x_2;
            param_149 = (_e733 + 2i);
            let _e735 = y_2;
            param_150 = _e735;
            let _e736 = bakedTexel_u0028_i1_u003b_i1_u003b((&param_149), (&param_150));
            let _e737 = across_2;
            let _e742 = light_7;
            light_7 = (_e742 + (max(vec3<f32>(dot(_e724, _e725), dot(_e730, _e731), dot(_e736, _e737)), vec3<f32>(0f, 0f, 0f)) * _e721));
            let _e744 = weight_1;
            let _e745 = total;
            total = (_e745 + _e744);
            continue;
        } else {
            break;
        }
        continuing {
            let _e747 = i_7;
            i_7 = (_e747 + 1i);
        }
    }
    let _e749 = light_7;
    let _e750 = total;
    let _e753 = (_e749 / vec3(max(_e750, 0.000000000001f)));
    let _e754 = inside_5;
    return vec4<f32>(_e753.x, _e753.y, _e753.z, _e754);
}

fn lightmapLight_u0028_vf3_u003b(n_11: ptr<function, vec3<f32>>) -> vec3<f32> {
    var chart: i32;
    var width: i32;
    var place: vec4<f32>;
    var param_151: i32;
    var param_152: i32;
    var at_9: vec2<f32>;
    var size_4: vec2<f32>;
    var light_8: vec3<f32>;
    var from_2: vec3<f32>;
    var flatLight: f32;
    var param_153: vec3<f32>;
    var param_154: vec3<f32>;

    let _e440 = lightmapCoord_1[2u];
    chart = i32((_e440 + 0.5f));
    let _e446 = unnamed_1.bakedLight[0i][2u];
    width = i32(_e446);
    let _e448 = chart;
    let _e449 = width;
    let _e460 = unnamed_1.bakedLight[2i][3u];
    let _e462 = chart;
    let _e463 = width;
    param_151 = (_e448 - (i32(floor((f32(_e448) / f32(_e449)))) * _e449));
    param_152 = (i32(_e460) + (_e462 / _e463));
    let _e466 = bakedTexel_u0028_i1_u003b_i1_u003b((&param_151), (&param_152));
    place = _e466;
    let _e469 = unnamed_1.bakedLight[0i];
    let _e471 = place;
    let _e476 = lightmapCoord_1;
    let _e479 = place;
    at_9 = (((_e469.xy + _e471.xy) + vec2(0.5f)) + (clamp(_e476.xy, vec2<f32>(0f, 0f), vec2<f32>(1f, 1f)) * (_e479.zw - vec2(1f))));
    let _e485 = textureDimensions(environmentMapTexture, 0i);
    size_4 = vec2<f32>(vec2<i32>(_e485));
    let _e488 = at_9;
    let _e489 = size_4;
    let _e491 = textureSampleLevel(environmentMapTexture, environmentMapSampler, (_e488 / _e489), 0f);
    light_8 = _e491.xyz;
    let _e493 = at_9;
    let _e497 = unnamed_1.bakedLight[0i][3u];
    let _e500 = size_4;
    let _e502 = textureSampleLevel(environmentMapTexture, environmentMapSampler, ((_e493 + vec2<f32>(0f, _e497)) / _e500), 0f);
    from_2 = _e502.xyz;
    let _e504 = from_2;
    let _e505 = surfaceNormal_1;
    param_153 = _e505;
    let _e506 = (*n_11);
    param_154 = _e506;
    let _e507 = unitOr_u0028_vf3_u003b_vf3_u003b((&param_153), (&param_154));
    flatLight = (1f + max(dot(_e504, _e507), 0f));
    let _e511 = light_8;
    let _e512 = from_2;
    let _e513 = (*n_11);
    let _e516 = flatLight;
    return (_e511 * clamp(((1f + dot(_e512, _e513)) / _e516), 0f, 2f));
}

fn bakedIrradiance_u0028_vf3_u003b_vf3_u003b(n_12: ptr<function, vec3<f32>>, v_5: ptr<function, vec3<f32>>) -> vec4<f32> {
    var local_37: vec4<f32>;
    var param_155: vec3<f32>;
    var param_156: vec3<f32>;
    var param_157: vec3<f32>;
    var phi_7633_: bool;

    phi_7633_ = NO_BAKED_LIGHT;
    if !(NO_BAKED_LIGHT) {
        let _e436 = unnamed_1.bakedLight[0i][2u];
        phi_7633_ = (_e436 < 0.5f);
    }
    let _e439 = phi_7633_;
    if _e439 {
        return vec4<f32>(0f, 0f, 0f, 0f);
    }
    let _e442 = unnamed_1.skyLight[1i];
    let _e443 = _e442.xyz;
    let _e449 = lightmapCoord_1[2u];
    if (_e449 > -0.5f) {
        let _e451 = (*n_12);
        param_155 = _e451;
        let _e452 = lightmapLight_u0028_vf3_u003b((&param_155));
        local_37 = vec4<f32>(_e452.x, _e452.y, _e452.z, 1f);
    } else {
        let _e457 = (*n_12);
        param_156 = _e457;
        let _e458 = (*v_5);
        param_157 = _e458;
        let _e459 = probeLight_u0028_vf3_u003b_vf3_u003b((&param_156), (&param_157));
        local_37 = _e459;
    }
    let _e460 = local_37;
    return (vec4<f32>(_e443.x, _e443.y, _e443.z, 1f) * _e460);
}

fn screenOcclusion_u0028_() -> f32 {
    var phi_7118_: bool;

    phi_7118_ = NO_SCREEN_OCCLUSION;
    if !(NO_SCREEN_OCCLUSION) {
        let _e430 = unnamed_1.reflectionData[3i][0u];
        phi_7118_ = (_e430 < 0.5f);
    }
    let _e433 = phi_7118_;
    if _e433 {
        return 1f;
    }
    let _e434 = gl_FragCoord_1;
    let _e437 = textureLoad(ambientOcclusionTexture, vec2<i32>(_e434.xy), 0i);
    return _e437.x;
}

fn historyUV_u0028_vf3_u003b(ndc_3: ptr<function, vec3<f32>>) -> vec2<f32> {
    var uv_6: vec2<f32>;

    let _e428 = (*ndc_3);
    uv_6 = ((_e428.xy * 0.5f) + vec2(0.5f));
    let _e434 = uv_6[1u];
    uv_6[1u] = (1f - _e434);
    let _e437 = uv_6;
    return _e437;
}

fn screenReflection_u0028_vf3_u003b_vf3_u003b_f1_u003b(n_13: ptr<function, vec3<f32>>, v_6: ptr<function, vec3<f32>>, roughness_3: ptr<function, f32>) -> vec4<f32> {
    var settings: vec4<f32>;
    var history: vec4<f32>;
    var r_2: vec3<f32>;
    var fade_1: f32;
    var reach_2: f32;
    var thickness: f32;
    var steps_1: i32;
    var eyeDistance: f32;
    var start_2: vec3<f32>;
    var origin_1: vec4<f32>;
    var along: vec4<f32>;
    var early: f32;
    var local_38: f32;
    var last_3: f32;
    var found: f32;
    var k_3: i32;
    var f_5: f32;
    var t_2: f32;
    var clip_1: vec4<f32>;
    var ndc_4: vec3<f32>;
    var d_20: f32;
    var param_158: vec3<f32>;
    var h_2: vec4<f32>;
    var gap_4: f32;
    var lo_4: f32;
    var hi_4: f32;
    var k_4: i32;
    var mid_1: f32;
    var clip_2: vec4<f32>;
    var ndc_5: vec3<f32>;
    var d_21: f32;
    var param_159: vec3<f32>;
    var clip_3: vec4<f32>;
    var ndc_6: vec3<f32>;
    var uv_7: vec2<f32>;
    var param_160: vec3<f32>;
    var d_22: f32;
    var h_3: vec4<f32>;
    var hit_3: vec3<f32>;
    var before_1: vec4<f32>;
    var previous_1: vec3<f32>;
    var back: vec2<f32>;
    var param_161: vec3<f32>;
    var pd: f32;
    var ph: vec4<f32>;
    var tolerance: f32;
    var size_5: vec2<f32>;
    var limit_1: vec2<f32>;
    var c_8: vec3<f32>;
    var spread: f32;
    var o: vec2<f32>;
    var param_162: vec3<f32>;
    var edge_3: vec2<f32>;
    var confidence: f32;
    var phi_6495_: bool;
    var phi_6502_: bool;
    var phi_6510_: bool;
    var phi_6517_: bool;
    var phi_6675_: bool;
    var phi_6696_: bool;

    let _e485 = unnamed_1.reflectionData[0i];
    settings = _e485;
    let _e488 = unnamed_1.reflectionData[1i];
    history = _e488;
    phi_6495_ = NO_SCREEN_REFLECTIONS;
    if !(NO_SCREEN_REFLECTIONS) {
        let _e493 = unnamed_1.reflectionData[3i][1u];
        phi_6495_ = (_e493 < 0.5f);
    }
    let _e496 = phi_6495_;
    phi_6502_ = _e496;
    if !(_e496) {
        let _e499 = history[2u];
        phi_6502_ = (_e499 < 0.5f);
    }
    let _e502 = phi_6502_;
    phi_6510_ = _e502;
    if !(_e502) {
        let _e504 = (*roughness_3);
        let _e506 = history[0u];
        phi_6510_ = (_e504 >= _e506);
    }
    let _e509 = phi_6510_;
    phi_6517_ = _e509;
    if !(_e509) {
        let _e512 = settings[0u];
        phi_6517_ = (_e512 <= 0f);
    }
    let _e515 = phi_6517_;
    if _e515 {
        return vec4<f32>(0f, 0f, 0f, 0f);
    }
    let _e516 = (*v_6);
    let _e518 = (*n_13);
    r_2 = reflect(-(_e516), _e518);
    let _e521 = history[0u];
    let _e524 = history[0u];
    let _e525 = (*roughness_3);
    let _e528 = r_2;
    let _e529 = (*v_6);
    fade_1 = ((1f - smoothstep((0.7f * _e521), _e524, _e525)) * (1f - smoothstep(0.55f, 0.9f, dot(_e528, _e529))));
    let _e534 = fade_1;
    if (_e534 <= 0f) {
        return vec4<f32>(0f, 0f, 0f, 0f);
    }
    let _e537 = settings[1u];
    reach_2 = _e537;
    let _e539 = settings[3u];
    thickness = _e539;
    let _e541 = settings[2u];
    steps_1 = i32(_e541);
    let _e544 = unnamed.camera;
    let _e546 = world_1;
    eyeDistance = distance(_e544.xyz, _e546);
    let _e548 = world_1;
    let _e549 = (*n_13);
    let _e550 = eyeDistance;
    start_2 = (_e548 + (_e549 * max(0.01f, (0.002f * _e550))));
    let _e557 = unnamed_1.reflectionMatrices[0i];
    let _e558 = start_2;
    origin_1 = (_e557 * vec4<f32>(_e558.x, _e558.y, _e558.z, 1f));
    let _e566 = unnamed_1.reflectionMatrices[0i];
    let _e567 = r_2;
    along = (_e566 * vec4<f32>(_e567.x, _e567.y, _e567.z, 0f));
    let _e574 = history[1u];
    if (_e574 < 0f) {
        local_38 = 0f;
    } else {
        let _e576 = gl_FragCoord_1;
        let _e579 = history[1u];
        local_38 = fract((52.982918f * fract(dot((_e576.xy + vec2((5.588238f * _e579))), vec2<f32>(0.06711056f, 0.00583715f)))));
    }
    let _e587 = local_38;
    early = _e587;
    last_3 = 0f;
    found = -1f;
    k_3 = 1i;
    loop {
        let _e588 = k_3;
        if (_e588 <= 64i) {
            let _e590 = k_3;
            let _e591 = steps_1;
            if (_e590 > _e591) {
                break;
            }
            let _e593 = k_3;
            let _e595 = early;
            let _e597 = steps_1;
            f_5 = ((f32(_e593) - _e595) / f32(_e597));
            let _e600 = reach_2;
            let _e601 = f_5;
            let _e603 = f_5;
            t_2 = ((_e600 * _e601) * _e603);
            let _e605 = origin_1;
            let _e606 = along;
            let _e607 = t_2;
            clip_1 = (_e605 + (_e606 * _e607));
            let _e611 = clip_1[3u];
            if (_e611 <= 0f) {
                break;
            }
            let _e613 = clip_1;
            let _e616 = clip_1[3u];
            ndc_4 = (_e613.xyz / vec3(_e616));
            let _e619 = ndc_4;
            let _e623 = any((abs(_e619.xy) > vec2<f32>(1f, 1f)));
            phi_6675_ = _e623;
            if !(_e623) {
                let _e626 = ndc_4[2u];
                phi_6675_ = (_e626 < 0f);
            }
            let _e629 = phi_6675_;
            if _e629 {
                break;
            }
            let _e630 = ndc_4;
            param_158 = _e630;
            let _e631 = historyUV_u0028_vf3_u003b((&param_158));
            let _e632 = textureSampleLevel(sceneDepthTexture, sceneDepthSampler, _e631, 0f);
            d_20 = _e632.x;
            let _e634 = d_20;
            let _e635 = (_e634 > 0f);
            phi_6696_ = _e635;
            if _e635 {
                let _e636 = d_20;
                let _e638 = ndc_4[2u];
                phi_6696_ = (_e636 > _e638);
            }
            let _e641 = phi_6696_;
            if _e641 {
                let _e644 = unnamed_1.reflectionMatrices[1i];
                let _e645 = ndc_4;
                let _e646 = _e645.xy;
                let _e647 = d_20;
                h_2 = (_e644 * vec4<f32>(_e646.x, _e646.y, _e647, 1f));
                let _e653 = unnamed.camera;
                let _e655 = start_2;
                let _e656 = r_2;
                let _e657 = t_2;
                let _e662 = unnamed.camera;
                let _e664 = h_2;
                let _e667 = h_2[3u];
                gap_4 = (distance(_e653.xyz, (_e655 + (_e656 * _e657))) - distance(_e662.xyz, (_e664.xyz / vec3(_e667))));
                let _e672 = gap_4;
                let _e673 = thickness;
                let _e674 = t_2;
                let _e675 = last_3;
                if (_e672 < (_e673 + (_e674 - _e675))) {
                    let _e679 = t_2;
                    found = _e679;
                    break;
                }
            }
            let _e680 = t_2;
            last_3 = _e680;
            continue;
        } else {
            break;
        }
        continuing {
            let _e681 = k_3;
            k_3 = (_e681 + 1i);
        }
    }
    let _e683 = found;
    if (_e683 < 0f) {
        return vec4<f32>(0f, 0f, 0f, 0f);
    }
    let _e685 = last_3;
    lo_4 = _e685;
    let _e686 = found;
    hi_4 = _e686;
    k_4 = 0i;
    loop {
        let _e687 = k_4;
        if (_e687 < 6i) {
            let _e689 = lo_4;
            let _e690 = hi_4;
            mid_1 = (0.5f * (_e689 + _e690));
            let _e693 = origin_1;
            let _e694 = along;
            let _e695 = mid_1;
            clip_2 = (_e693 + (_e694 * _e695));
            let _e698 = clip_2;
            let _e701 = clip_2[3u];
            ndc_5 = (_e698.xyz / vec3(_e701));
            let _e704 = ndc_5;
            param_159 = _e704;
            let _e705 = historyUV_u0028_vf3_u003b((&param_159));
            let _e706 = textureSampleLevel(sceneDepthTexture, sceneDepthSampler, _e705, 0f);
            d_21 = _e706.x;
            let _e708 = d_21;
            let _e710 = ndc_5[2u];
            if (_e708 > _e710) {
                let _e712 = mid_1;
                hi_4 = _e712;
            } else {
                let _e713 = mid_1;
                lo_4 = _e713;
            }
            continue;
        } else {
            break;
        }
        continuing {
            let _e714 = k_4;
            k_4 = (_e714 + 1i);
        }
    }
    let _e716 = origin_1;
    let _e717 = along;
    let _e718 = hi_4;
    clip_3 = (_e716 + (_e717 * _e718));
    let _e721 = clip_3;
    let _e724 = clip_3[3u];
    ndc_6 = (_e721.xyz / vec3(_e724));
    let _e727 = ndc_6;
    param_160 = _e727;
    let _e728 = historyUV_u0028_vf3_u003b((&param_160));
    uv_7 = _e728;
    let _e729 = uv_7;
    let _e730 = textureSampleLevel(sceneDepthTexture, sceneDepthSampler, _e729, 0f);
    d_22 = _e730.x;
    let _e732 = d_22;
    if (_e732 <= 0f) {
        return vec4<f32>(0f, 0f, 0f, 0f);
    }
    let _e736 = unnamed_1.reflectionMatrices[1i];
    let _e737 = ndc_6;
    let _e738 = _e737.xy;
    let _e739 = d_22;
    h_3 = (_e736 * vec4<f32>(_e738.x, _e738.y, _e739, 1f));
    let _e744 = h_3;
    let _e747 = h_3[3u];
    hit_3 = (_e744.xyz / vec3(_e747));
    let _e752 = unnamed_1.reflectionMatrices[2i];
    let _e753 = hit_3;
    before_1 = (_e752 * vec4<f32>(_e753.x, _e753.y, _e753.z, 1f));
    let _e760 = before_1[3u];
    if (_e760 <= 0f) {
        return vec4<f32>(0f, 0f, 0f, 0f);
    }
    let _e762 = before_1;
    let _e765 = before_1[3u];
    previous_1 = (_e762.xyz / vec3(_e765));
    let _e768 = previous_1;
    if any((abs(_e768.xy) > vec2<f32>(1f, 1f))) {
        return vec4<f32>(0f, 0f, 0f, 0f);
    }
    let _e773 = previous_1;
    param_161 = _e773;
    let _e774 = historyUV_u0028_vf3_u003b((&param_161));
    back = _e774;
    let _e775 = back;
    let _e776 = textureSampleLevel(previousDepthTexture, previousDepthSampler, _e775, 0f);
    pd = _e776.x;
    let _e778 = pd;
    if (_e778 <= 0f) {
        return vec4<f32>(0f, 0f, 0f, 0f);
    }
    let _e782 = unnamed_1.reflectionMatrices[3i];
    let _e783 = previous_1;
    let _e784 = _e783.xy;
    let _e785 = pd;
    ph = (_e782 * vec4<f32>(_e784.x, _e784.y, _e785, 1f));
    let _e790 = thickness;
    let _e793 = unnamed.camera;
    let _e795 = hit_3;
    tolerance = max((0.5f * _e790), (0.02f * distance(_e793.xyz, _e795)));
    let _e799 = ph;
    let _e802 = ph[3u];
    let _e805 = hit_3;
    let _e807 = tolerance;
    if (distance((_e799.xyz / vec3(_e802)), _e805) > _e807) {
        return vec4<f32>(0f, 0f, 0f, 0f);
    }
    let _e809 = textureDimensions(reflectionHistoryTexture, 0i);
    size_5 = vec2<f32>(vec2<i32>(_e809));
    let _e812 = size_5;
    limit_1 = (vec2(1f) - (vec2(0.5f) / _e812));
    let _e817 = back;
    let _e818 = size_5;
    let _e821 = limit_1;
    let _e823 = textureSampleLevel(reflectionHistoryTexture, reflectionHistorySampler, clamp(_e817, (vec2(0.5f) / _e818), _e821), 0f);
    c_8 = _e823.xyz;
    let _e825 = (*roughness_3);
    let _e826 = (*roughness_3);
    let _e828 = hi_4;
    let _e831 = unnamed.camera;
    let _e833 = hit_3;
    spread = min((((_e825 * _e826) * _e828) / max(distance(_e831.xyz, _e833), 0.1f)), 0.05f);
    let _e838 = spread;
    let _e840 = size_5[1u];
    if ((_e838 * _e840) >= 1f) {
        let _e843 = spread;
        let _e845 = size_5[1u];
        let _e848 = size_5[0u];
        let _e850 = spread;
        o = vec2<f32>(((_e843 * _e845) / _e848), _e850);
        let _e852 = back;
        let _e853 = o;
        let _e855 = size_5;
        let _e858 = limit_1;
        let _e860 = textureSampleLevel(reflectionHistoryTexture, reflectionHistorySampler, clamp((_e852 + _e853), (vec2(0.5f) / _e855), _e858), 0f);
        let _e862 = c_8;
        c_8 = (_e862 + _e860.xyz);
        let _e864 = back;
        let _e865 = o;
        let _e867 = size_5;
        let _e870 = limit_1;
        let _e872 = textureSampleLevel(reflectionHistoryTexture, reflectionHistorySampler, clamp((_e864 - _e865), (vec2(0.5f) / _e867), _e870), 0f);
        let _e874 = c_8;
        c_8 = (_e874 + _e872.xyz);
        let _e876 = back;
        let _e878 = o[0u];
        let _e880 = o[1u];
        let _e884 = size_5;
        let _e887 = limit_1;
        let _e889 = textureSampleLevel(reflectionHistoryTexture, reflectionHistorySampler, clamp((_e876 + vec2<f32>(_e878, -(_e880))), (vec2(0.5f) / _e884), _e887), 0f);
        let _e891 = c_8;
        c_8 = (_e891 + _e889.xyz);
        let _e893 = back;
        let _e895 = o[0u];
        let _e898 = o[1u];
        let _e901 = size_5;
        let _e904 = limit_1;
        let _e906 = textureSampleLevel(reflectionHistoryTexture, reflectionHistorySampler, clamp((_e893 + vec2<f32>(-(_e895), _e898)), (vec2(0.5f) / _e901), _e904), 0f);
        let _e908 = c_8;
        c_8 = (_e908 + _e906.xyz);
        let _e910 = c_8;
        c_8 = (_e910 * 0.2f);
    }
    let _e913 = surfaceMode[1u];
    if (_e913 < 0.5f) {
        let _e915 = c_8;
        param_162 = _e915;
        let _e916 = srgbToLinear_u0028_vf3_u003b((&param_162));
        c_8 = _e916;
    }
    let _e919 = unnamed.sun[3u];
    let _e921 = c_8;
    c_8 = (_e921 / vec3(max(_e919, 0.000001f)));
    let _e924 = uv_7;
    let _e925 = uv_7;
    let _e929 = back;
    let _e930 = back;
    edge_3 = min(min(_e924, (vec2(1f) - _e925)), min(_e929, (vec2(1f) - _e930)));
    let _e935 = fade_1;
    let _e937 = edge_3[0u];
    let _e939 = edge_3[1u];
    confidence = (_e935 * smoothstep(0f, 0.06f, min(_e937, _e939)));
    let _e943 = hi_4;
    let _e944 = reach_2;
    let _e948 = confidence;
    confidence = (_e948 * (1f - smoothstep(0.75f, 1f, (_e943 / _e944))));
    let _e950 = c_8;
    let _e951 = max(_e950, vec3<f32>(0f, 0f, 0f));
    let _e952 = confidence;
    let _e954 = settings[0u];
    return vec4<f32>(_e951.x, _e951.y, _e951.z, (_e952 * _e954));
}

fn indirectLight_u0028_vf3_u003b_f1_u003b_f1_u003b_f1_u003b_vf3_u003b_vf3_u003b_vf3_u003b(base_2: ptr<function, vec3<f32>>, metallic_1: ptr<function, f32>, roughness_4: ptr<function, f32>, ao_1: ptr<function, f32>, n_14: ptr<function, vec3<f32>>, v_7: ptr<function, vec3<f32>>, reflection_1: ptr<function, vec3<f32>>) -> vec3<f32> {
    var intensity: f32;
    var traced: vec4<f32>;
    var param_163: vec3<f32>;
    var param_164: vec3<f32>;
    var param_165: f32;
    var baked: vec4<f32>;
    var param_166: vec3<f32>;
    var param_167: vec3<f32>;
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
    var r_3: vec3<f32>;
    var prefiltered: vec3<f32>;
    var irradianceOverPi: vec3<f32>;
    var rest: f32;
    var probes: i32;
    var i_8: i32;
    var w_1: f32;
    var param_168: i32;
    var param_169: vec3<f32>;
    var scale: f32;
    var param_170: i32;
    var param_171: vec3<f32>;
    var param_172: vec3<f32>;
    var param_173: vec3<f32>;
    var param_174: f32;
    var param_175: vec2<f32>;
    var param_176: f32;
    var param_177: f32;
    var param_178: vec2<f32>;
    var param_179: vec3<f32>;
    var param_180: f32;
    var param_181: vec2<f32>;
    var param_182: f32;
    var param_183: vec2<f32>;
    var param_184: vec3<f32>;
    var param_185: f32;
    var param_186: vec2<f32>;
    var param_187: f32;
    var param_188: f32;
    var param_189: vec2<f32>;
    var param_190: vec3<f32>;
    var param_191: f32;
    var param_192: vec2<f32>;
    var param_193: f32;
    var param_194: vec2<f32>;
    var dark: f32;
    var liveLight: vec4<f32>;
    var param_195: vec3<f32>;
    var param_196: vec3<f32>;
    var param_197: f32;
    var lut: vec2<f32>;
    var param_198: vec2<f32>;
    var param_199: f32;
    var ab_1: vec2<f32>;
    var f0_: vec3<f32>;
    var f_6: vec3<f32>;

    let _e500 = unnamed_1.localLights[0i][1u];
    intensity = _e500;
    (*reflection_1) = vec3<f32>(0f, 0f, 0f);
    let _e501 = (*n_14);
    param_163 = _e501;
    let _e502 = (*v_7);
    param_164 = _e502;
    let _e503 = (*roughness_4);
    param_165 = _e503;
    let _e504 = screenReflection_u0028_vf3_u003b_vf3_u003b_f1_u003b((&param_163), (&param_164), (&param_165));
    traced = _e504;
    let _e505 = screenOcclusion_u0028_();
    let _e506 = (*ao_1);
    (*ao_1) = (_e506 * _e505);
    let _e508 = (*n_14);
    param_166 = _e508;
    let _e509 = (*v_7);
    param_167 = _e509;
    let _e510 = bakedIrradiance_u0028_vf3_u003b_vf3_u003b((&param_166), (&param_167));
    baked = _e510;
    let _e511 = intensity;
    if (_e511 < 0f) {
        let _e513 = baked;
        let _e516 = baked[3u];
        let _e519 = (*base_2);
        let _e521 = (*metallic_1);
        ambient = ((mix(vec3<f32>(0.12f, 0.12f, 0.12f), _e513.xyz, vec3(_e516)) * _e519) * (1f - _e521));
        let _e525 = traced[3u];
        if (_e525 > 0f) {
            let _e527 = (*n_14);
            let _e528 = (*v_7);
            nv = clamp(dot(_e527, _e528), 0f, 1f);
            c0_ = vec4<f32>(-1f, -0.0275f, -0.572f, 0.022f);
            c1_ = vec4<f32>(1f, 0.0425f, 1.04f, -0.04f);
            let _e531 = (*roughness_4);
            let _e532 = c0_;
            let _e534 = c1_;
            q_15 = ((_e532 * _e531) + _e534);
            let _e537 = q_15[0u];
            let _e539 = q_15[0u];
            let _e541 = nv;
            let _e546 = q_15[0u];
            let _e549 = q_15[1u];
            a004_ = ((min((_e537 * _e539), exp2((-9.28f * _e541))) * _e546) + _e549);
            let _e551 = a004_;
            let _e553 = q_15;
            ab = ((vec2<f32>(-1.04f, 1.04f) * _e551) + _e553.zw);
            let _e556 = traced;
            let _e559 = traced[3u];
            let _e561 = (*base_2);
            let _e562 = (*metallic_1);
            let _e566 = ab[0u];
            let _e569 = ab[1u];
            let _e570 = (*metallic_1);
            let _e576 = (*ao_1);
            (*reflection_1) = (((_e556.xyz * _e559) * ((mix(vec3<f32>(0.04f, 0.04f, 0.04f), _e561, vec3(_e562)) * _e566) + vec3((_e569 * mix(1f, 1f, _e570))))) * _e576);
        }
        let _e578 = ambient;
        let _e579 = (*ao_1);
        let _e581 = (*reflection_1);
        return ((_e578 * _e579) + _e581);
    }
    let _e586 = unnamed_1.reflectionData[2i][1u];
    layers = max(_e586, 1f);
    let _e588 = layers;
    grid_2 = vec2<f32>(6f, (8f * _e588));
    let _e591 = textureDimensions(environmentMapTexture, 0i);
    pitch_3 = (f32(vec2<i32>(_e591).x) / 6f);
    let _e599 = unnamed_1.bakedLight[3i][3u];
    if (_e599 > 0f) {
        let _e604 = unnamed_1.bakedLight[3i][3u];
        pitch_3 = _e604;
        let _e605 = textureDimensions(environmentMapTexture, 0i);
        let _e608 = pitch_3;
        grid_2 = (vec2<f32>(vec2<i32>(_e605)) / vec2(_e608));
    }
    let _e611 = (*v_7);
    let _e613 = (*n_14);
    r_3 = reflect(-(_e611), _e613);
    prefiltered = vec3<f32>(0f, 0f, 0f);
    irradianceOverPi = vec3<f32>(0f, 0f, 0f);
    rest = 1f;
    let _e618 = unnamed_1.reflectionData[2i][0u];
    probes = i32(_e618);
    if NO_PROBES {
        probes = 0i;
    }
    i_8 = 0i;
    loop {
        let _e620 = i_8;
        if (_e620 < 4i) {
            let _e622 = i_8;
            let _e623 = probes;
            let _e625 = rest;
            if ((_e622 >= _e623) || (_e625 <= 0f)) {
                break;
            }
            let _e628 = i_8;
            param_168 = _e628;
            let _e629 = world_1;
            param_169 = _e629;
            let _e630 = probeWeight_u0028_i1_u003b_vf3_u003b((&param_168), (&param_169));
            let _e631 = rest;
            w_1 = min(_e630, _e631);
            let _e633 = w_1;
            if (_e633 <= 0f) {
                continue;
            }
            let _e635 = w_1;
            let _e636 = i_8;
            let _e642 = unnamed_1.reflectionData[(5i + (2i * _e636))][3u];
            scale = (_e635 * _e642);
            let _e644 = scale;
            let _e645 = i_8;
            param_170 = _e645;
            let _e646 = world_1;
            param_171 = _e646;
            let _e647 = r_3;
            param_172 = _e647;
            let _e648 = probeDirection_u0028_i1_u003b_vf3_u003b_vf3_u003b((&param_170), (&param_171), (&param_172));
            param_173 = _e648;
            let _e649 = pitch_3;
            param_174 = _e649;
            let _e650 = cubeFace_u0028_vf3_u003b_f1_u003b((&param_173), (&param_174));
            let _e651 = i_8;
            param_175 = _e650;
            param_176 = f32((_e651 + 1i));
            let _e654 = (*roughness_4);
            param_177 = _e654;
            let _e655 = grid_2;
            param_178 = _e655;
            let _e656 = layerSpecular_u0028_vf2_u003b_f1_u003b_f1_u003b_vf2_u003b((&param_175), (&param_176), (&param_177), (&param_178));
            let _e658 = prefiltered;
            prefiltered = (_e658 + (_e656 * _e644));
            let _e660 = scale;
            let _e661 = (*n_14);
            param_179 = _e661;
            let _e662 = pitch_3;
            param_180 = _e662;
            let _e663 = cubeFace_u0028_vf3_u003b_f1_u003b((&param_179), (&param_180));
            let _e664 = i_8;
            param_181 = _e663;
            param_182 = f32((_e664 + 1i));
            let _e667 = grid_2;
            param_183 = _e667;
            let _e668 = layerDiffuse_u0028_vf2_u003b_f1_u003b_vf2_u003b((&param_181), (&param_182), (&param_183));
            let _e670 = irradianceOverPi;
            irradianceOverPi = (_e670 + (_e668 * _e660));
            let _e672 = w_1;
            let _e673 = rest;
            rest = (_e673 - _e672);
            continue;
        } else {
            break;
        }
        continuing {
            let _e675 = i_8;
            i_8 = (_e675 + 1i);
        }
    }
    let _e677 = rest;
    if (_e677 > 0f) {
        let _e679 = rest;
        let _e680 = intensity;
        let _e682 = r_3;
        param_184 = _e682;
        let _e683 = pitch_3;
        param_185 = _e683;
        let _e684 = environmentFace_u0028_vf3_u003b_f1_u003b((&param_184), (&param_185));
        param_186 = _e684;
        param_187 = 0f;
        let _e685 = (*roughness_4);
        param_188 = _e685;
        let _e686 = grid_2;
        param_189 = _e686;
        let _e687 = layerSpecular_u0028_vf2_u003b_f1_u003b_f1_u003b_vf2_u003b((&param_186), (&param_187), (&param_188), (&param_189));
        let _e689 = prefiltered;
        prefiltered = (_e689 + (_e687 * (_e679 * _e680)));
        let _e691 = rest;
        let _e692 = intensity;
        let _e694 = (*n_14);
        param_190 = _e694;
        let _e695 = pitch_3;
        param_191 = _e695;
        let _e696 = environmentFace_u0028_vf3_u003b_f1_u003b((&param_190), (&param_191));
        param_192 = _e696;
        param_193 = 0f;
        let _e697 = grid_2;
        param_194 = _e697;
        let _e698 = layerDiffuse_u0028_vf2_u003b_f1_u003b_vf2_u003b((&param_192), (&param_193), (&param_194));
        let _e700 = irradianceOverPi;
        irradianceOverPi = (_e700 + (_e698 * (_e691 * _e692)));
    }
    let _e703 = baked[3u];
    if (_e703 > 0f) {
        let _e705 = baked;
        let _e708 = irradianceOverPi;
        dark = min(1f, (dot(_e705.xyz, vec3<f32>(0.2126f, 0.7152f, 0.0722f)) / max(dot(_e708, vec3<f32>(0.2126f, 0.7152f, 0.0722f)), 0.0001f)));
        let _e713 = dark;
        let _e715 = baked[3u];
        let _e717 = prefiltered;
        prefiltered = (_e717 * mix(1f, _e713, _e715));
        let _e719 = irradianceOverPi;
        let _e720 = baked;
        let _e723 = baked[3u];
        irradianceOverPi = mix(_e719, _e720.xyz, vec3(_e723));
    }
    let _e726 = (*n_14);
    param_195 = _e726;
    let _e727 = r_3;
    param_196 = _e727;
    let _e728 = (*roughness_4);
    param_197 = _e728;
    let _e729 = liveReflection_u0028_vf3_u003b_vf3_u003b_f1_u003b((&param_195), (&param_196), (&param_197));
    liveLight = _e729;
    let _e730 = prefiltered;
    let _e732 = liveLight[3u];
    let _e735 = liveLight;
    let _e738 = traced;
    let _e741 = traced[3u];
    prefiltered = mix(((_e730 * (1f - _e732)) + _e735.xyz), _e738.xyz, vec3(_e741));
    let _e744 = (*n_14);
    let _e745 = (*v_7);
    let _e748 = (*roughness_4);
    param_198 = vec2<f32>(clamp(dot(_e744, _e745), 0f, 1f), _e748);
    let _e750 = pitch_3;
    param_199 = _e750;
    let _e751 = innerTile_u0028_vf2_u003b_f1_u003b((&param_198), (&param_199));
    lut = _e751;
    let _e752 = lut;
    let _e754 = grid_2;
    let _e756 = textureSampleLevel(environmentMapTexture, environmentMapSampler, ((_e752 + vec2<f32>(0f, 7f)) / _e754), 0f);
    ab_1 = _e756.xy;
    let _e758 = (*base_2);
    let _e759 = (*metallic_1);
    f0_ = mix(vec3<f32>(0.04f, 0.04f, 0.04f), _e758, vec3(_e759));
    let _e762 = f0_;
    let _e764 = ab_1[0u];
    let _e767 = ab_1[1u];
    let _e768 = (*metallic_1);
    f_6 = ((_e762 * _e764) + vec3((_e767 * mix(1f, 1f, _e768))));
    let _e773 = (*ao_1);
    let _e774 = prefiltered;
    let _e776 = f_6;
    (*reflection_1) = ((_e774 * _e773) * _e776);
    let _e778 = (*reflection_1);
    let _e779 = (*ao_1);
    let _e780 = irradianceOverPi;
    let _e782 = (*base_2);
    let _e784 = (*metallic_1);
    let _e787 = f_6;
    return (_e778 + ((((_e780 * _e779) * _e782) * (1f - _e784)) * (vec3(1f) - _e787)));
}

fn areaAboveHorizon_u0028_f1_u003b_f1_u003b(upright: ptr<function, f32>, areaShare: ptr<function, f32>) -> f32 {
    var areaSlope: f32;
    var areaCot: f32;
    var areaCut: f32;
    var areaChord: f32;
    var areaSum: f32;

    let _e433 = (*areaShare);
    (*areaShare) = clamp(_e433, 0.000001f, 0.9999f);
    let _e435 = (*upright);
    let _e436 = (*upright);
    let _e438 = (*areaShare);
    if ((_e435 * _e436) > _e438) {
        let _e440 = (*upright);
        return max(_e440, 0f);
    }
    let _e442 = (*upright);
    let _e443 = (*upright);
    areaSlope = sqrt(max((1f - (_e442 * _e443)), 0.000001f));
    let _e448 = (*areaShare);
    areaCot = sqrt(((1f / _e448) - 1f));
    let _e452 = areaCot;
    let _e454 = (*upright);
    let _e456 = areaSlope;
    areaCut = clamp(((-(_e452) * _e454) / _e456), -1f, 1f);
    let _e459 = areaSlope;
    let _e460 = areaCut;
    let _e461 = areaCut;
    areaChord = (_e459 * sqrt((1f - (_e460 * _e461))));
    let _e466 = (*upright);
    let _e467 = areaCut;
    let _e470 = areaCot;
    let _e471 = areaChord;
    let _e474 = (*areaShare);
    let _e476 = areaChord;
    let _e477 = areaCot;
    areaSum = ((((_e466 * acos(_e467)) - (_e470 * _e471)) * _e474) + atan2(_e476, _e477));
    let _e480 = areaSum;
    let _e481 = (*areaShare);
    return max(0f, (_e480 / (3.1415927f * _e481)));
}

fn areaEdge_u0028_vf3_u003b_vf3_u003b(a_5: ptr<function, vec3<f32>>, b_3: ptr<function, vec3<f32>>) -> vec3<f32> {
    var areaPerp: vec3<f32>;
    var areaSine: f32;
    var local_39: f32;

    let _e431 = (*a_5);
    let _e432 = (*b_3);
    areaPerp = cross(_e431, _e432);
    let _e434 = areaPerp;
    areaSine = length(_e434);
    let _e436 = areaPerp;
    let _e437 = areaSine;
    if (_e437 > 0.0001f) {
        let _e439 = areaSine;
        let _e440 = (*a_5);
        let _e441 = (*b_3);
        let _e444 = areaSine;
        local_39 = (atan2(_e439, dot(_e440, _e441)) / _e444);
    } else {
        local_39 = 1f;
    }
    let _e446 = local_39;
    return (_e436 * _e446);
}

fn areaIrradiance_u0028_vf3_u003b_vf3_u003b_vf3_u003b(areaCenter: ptr<function, vec3<f32>>, areaSide: ptr<function, vec3<f32>>, areaRise: ptr<function, vec3<f32>>) -> vec3<f32> {
    var a_6: vec3<f32>;
    var b_4: vec3<f32>;
    var c_9: vec3<f32>;
    var d_23: vec3<f32>;
    var total_1: vec3<f32>;
    var param_200: vec3<f32>;
    var param_201: vec3<f32>;
    var param_202: vec3<f32>;
    var param_203: vec3<f32>;
    var param_204: vec3<f32>;
    var param_205: vec3<f32>;
    var param_206: vec3<f32>;
    var param_207: vec3<f32>;
    var local_40: vec3<f32>;

    let _e443 = (*areaCenter);
    let _e444 = (*areaSide);
    let _e446 = (*areaRise);
    a_6 = normalize(((_e443 - _e444) - _e446));
    let _e449 = (*areaCenter);
    let _e450 = (*areaSide);
    let _e452 = (*areaRise);
    b_4 = normalize(((_e449 + _e450) - _e452));
    let _e455 = (*areaCenter);
    let _e456 = (*areaSide);
    let _e458 = (*areaRise);
    c_9 = normalize(((_e455 + _e456) + _e458));
    let _e461 = (*areaCenter);
    let _e462 = (*areaSide);
    let _e464 = (*areaRise);
    d_23 = normalize(((_e461 - _e462) + _e464));
    let _e467 = a_6;
    param_200 = _e467;
    let _e468 = b_4;
    param_201 = _e468;
    let _e469 = areaEdge_u0028_vf3_u003b_vf3_u003b((&param_200), (&param_201));
    let _e470 = b_4;
    param_202 = _e470;
    let _e471 = c_9;
    param_203 = _e471;
    let _e472 = areaEdge_u0028_vf3_u003b_vf3_u003b((&param_202), (&param_203));
    let _e474 = c_9;
    param_204 = _e474;
    let _e475 = d_23;
    param_205 = _e475;
    let _e476 = areaEdge_u0028_vf3_u003b_vf3_u003b((&param_204), (&param_205));
    let _e478 = d_23;
    param_206 = _e478;
    let _e479 = a_6;
    param_207 = _e479;
    let _e480 = areaEdge_u0028_vf3_u003b_vf3_u003b((&param_206), (&param_207));
    total_1 = ((((_e469 + _e472) + _e476) + _e480) * 0.5f);
    let _e483 = total_1;
    let _e484 = (*areaCenter);
    if (dot(_e483, _e484) < 0f) {
        let _e487 = total_1;
        local_40 = -(_e487);
    } else {
        let _e489 = total_1;
        local_40 = _e489;
    }
    let _e490 = local_40;
    return _e490;
}

fn areaHighlight_u0028_vf3_u003b_f1_u003b_f1_u003b_f1_u003b_vf3_u003b_vf3_u003b_vf3_u003b_vf3_u003b_vf3_u003b_vf3_u003b_f1_u003b(base_3: ptr<function, vec3<f32>>, metallic_2: ptr<function, f32>, roughness_5: ptr<function, f32>, highlight: ptr<function, f32>, n_15: ptr<function, vec3<f32>>, v_8: ptr<function, vec3<f32>>, areaCenter_1: ptr<function, vec3<f32>>, areaSide_1: ptr<function, vec3<f32>>, areaRise_1: ptr<function, vec3<f32>>, areaFacing: ptr<function, vec3<f32>>, solidAngle: ptr<function, f32>) -> vec3<f32> {
    var areaMirror: vec3<f32>;
    var slant_1: f32;
    var areaAhead: f32;
    var reach_3: f32;
    var local_41: f32;
    var areaPoint: vec3<f32>;
    var nearest_1: vec3<f32>;
    var l_3: vec3<f32>;
    var h_4: vec3<f32>;
    var param_208: vec3<f32>;
    var param_209: vec3<f32>;
    var nl: f32;
    var nv_1: f32;
    var nh: f32;
    var vh: f32;
    var a2_: f32;
    var f_7: f32;
    var smith: f32;
    var areaLobe: f32;
    var areaFilled: f32;
    var areaRough: f32;
    var areaAcross: vec3<f32>;
    var local_42: vec3<f32>;
    var param_210: vec3<f32>;
    var param_211: vec3<f32>;
    var areaWide: f32;
    var areaNarrow: f32;
    var areaSqueeze: mat3x3<f32>;
    var areaGathered: vec3<f32>;
    var param_212: vec3<f32>;
    var param_213: vec3<f32>;
    var param_214: vec3<f32>;
    var areaShare_1: f32;
    var areaToward: vec3<f32>;
    var areaSpread: f32;
    var areaDensity: f32;
    var areaInLobe: f32;
    var local_43: f32;
    var param_215: f32;
    var param_216: f32;
    var schlick: f32;
    var areaFresnel: vec3<f32>;

    let _e479 = (*v_8);
    let _e481 = (*n_15);
    areaMirror = reflect(-(_e479), _e481);
    let _e483 = areaMirror;
    let _e484 = (*areaFacing);
    slant_1 = dot(_e483, _e484);
    let _e486 = (*areaCenter_1);
    let _e487 = (*areaFacing);
    areaAhead = dot(_e486, _e487);
    let _e489 = slant_1;
    if (_e489 < -0.0001f) {
        let _e491 = areaAhead;
        let _e492 = slant_1;
        local_41 = (_e491 / _e492);
    } else {
        let _e494 = (*areaCenter_1);
        local_41 = (10000f * length(_e494));
    }
    let _e497 = local_41;
    reach_3 = _e497;
    let _e498 = areaMirror;
    let _e499 = reach_3;
    let _e501 = (*areaCenter_1);
    areaPoint = ((_e498 * _e499) - _e501);
    let _e503 = (*areaCenter_1);
    let _e504 = (*areaSide_1);
    let _e505 = areaPoint;
    let _e506 = (*areaSide_1);
    let _e508 = (*areaSide_1);
    let _e509 = (*areaSide_1);
    let _e515 = (*areaRise_1);
    let _e516 = areaPoint;
    let _e517 = (*areaRise_1);
    let _e519 = (*areaRise_1);
    let _e520 = (*areaRise_1);
    nearest_1 = ((_e503 + (_e504 * clamp((dot(_e505, _e506) / dot(_e508, _e509)), -1f, 1f))) + (_e515 * clamp((dot(_e516, _e517) / dot(_e519, _e520)), -1f, 1f)));
    let _e526 = nearest_1;
    l_3 = normalize(_e526);
    let _e528 = (*v_8);
    let _e529 = l_3;
    param_208 = (_e528 + _e529);
    let _e531 = (*n_15);
    param_209 = _e531;
    let _e532 = unitOr_u0028_vf3_u003b_vf3_u003b((&param_208), (&param_209));
    h_4 = _e532;
    let _e533 = (*n_15);
    let _e534 = l_3;
    nl = clamp(dot(_e533, _e534), 0f, 1f);
    let _e537 = (*n_15);
    let _e538 = (*v_8);
    nv_1 = clamp(dot(_e537, _e538), 0f, 1f);
    let _e541 = (*n_15);
    let _e542 = h_4;
    nh = clamp(dot(_e541, _e542), 0f, 1f);
    let _e545 = (*v_8);
    let _e546 = h_4;
    vh = clamp(dot(_e545, _e546), 0f, 1f);
    let _e549 = (*roughness_5);
    let _e550 = (*roughness_5);
    let _e552 = (*roughness_5);
    let _e554 = (*roughness_5);
    a2_ = (((_e549 * _e550) * _e552) * _e554);
    let _e556 = nh;
    let _e557 = nh;
    let _e560 = a2_;
    let _e561 = nh;
    let _e563 = nh;
    f_7 = ((1f - (_e556 * _e557)) + ((_e560 * _e561) * _e563));
    let _e566 = nl;
    let _e567 = nv_1;
    let _e568 = nv_1;
    let _e570 = a2_;
    let _e573 = a2_;
    let _e577 = nv_1;
    let _e578 = nl;
    let _e579 = nl;
    let _e581 = a2_;
    let _e584 = a2_;
    smith = ((_e566 * sqrt((((_e567 * _e568) * (1f - _e570)) + _e573))) + (_e577 * sqrt((((_e578 * _e579) * (1f - _e581)) + _e584))));
    let _e589 = smith;
    if (_e589 <= 0f) {
        return vec3<f32>(0f, 0f, 0f);
    }
    let _e591 = a2_;
    let _e592 = f_7;
    let _e594 = f_7;
    let _e597 = smith;
    let _e600 = nl;
    areaLobe = (((_e591 / ((3.1415927f * _e592) * _e594)) * (0.5f / _e597)) * _e600);
    let _e602 = areaLobe;
    let _e603 = (*solidAngle);
    areaFilled = (1f - exp(-(min((_e602 * _e603), 50f))));
    let _e609 = (*roughness_5);
    areaRough = smoothstep(0.65f, 0.9f, _e609);
    let _e611 = areaRough;
    if (_e611 < 1f) {
        let _e613 = (*v_8);
        let _e614 = (*n_15);
        let _e617 = (*n_15)[0u];
        if (abs(_e617) < 0.9f) {
            let _e620 = (*n_15);
            local_42 = normalize(cross(_e620, vec3<f32>(1f, 0f, 0f)));
        } else {
            let _e623 = (*n_15);
            local_42 = normalize(cross(_e623, vec3<f32>(0f, 1f, 0f)));
        }
        param_210 = cross(_e613, _e614);
        let _e626 = local_42;
        param_211 = _e626;
        let _e627 = unitOr_u0028_vf3_u003b_vf3_u003b((&param_210), (&param_211));
        areaAcross = _e627;
        let _e628 = (*roughness_5);
        let _e630 = (*roughness_5);
        areaWide = ((2f * _e628) * _e630);
        let _e632 = areaWide;
        let _e633 = nv_1;
        areaNarrow = (_e632 * max(_e633, 0.05f));
        let _e636 = areaAcross;
        let _e637 = areaWide;
        let _e639 = (_e636 / vec3(_e637));
        let _e640 = areaAcross;
        let _e641 = areaMirror;
        let _e643 = areaNarrow;
        let _e645 = (cross(_e640, _e641) / vec3(_e643));
        let _e646 = areaMirror;
        areaSqueeze = transpose(mat3x3<f32>(vec3<f32>(_e639.x, _e639.y, _e639.z), vec3<f32>(_e645.x, _e645.y, _e645.z), vec3<f32>(_e646.x, _e646.y, _e646.z)));
        let _e661 = areaSqueeze;
        let _e662 = (*areaCenter_1);
        let _e664 = areaSqueeze;
        let _e665 = (*areaSide_1);
        let _e667 = areaSqueeze;
        let _e668 = (*areaRise_1);
        param_212 = (_e661 * _e662);
        param_213 = (_e664 * _e665);
        param_214 = (_e667 * _e668);
        let _e670 = areaIrradiance_u0028_vf3_u003b_vf3_u003b_vf3_u003b((&param_212), (&param_213), (&param_214));
        areaGathered = _e670;
        let _e671 = areaGathered;
        areaShare_1 = length(_e671);
        let _e673 = areaSqueeze;
        let _e674 = l_3;
        areaToward = (_e673 * _e674);
        let _e676 = areaToward;
        let _e677 = areaToward;
        areaSpread = dot(_e676, _e677);
        let _e680 = areaToward[2u];
        let _e682 = areaWide;
        let _e684 = areaNarrow;
        let _e686 = areaSpread;
        let _e688 = areaSpread;
        areaDensity = (max(_e680, 0f) / ((((3.1415927f * _e682) * _e684) * _e686) * _e688));
        let _e691 = areaShare_1;
        if (_e691 > 0.000000001f) {
            let _e693 = areaShare_1;
            let _e696 = areaGathered[2u];
            let _e697 = areaShare_1;
            let _e699 = areaShare_1;
            param_215 = (_e696 / _e697);
            param_216 = (_e699 / 3.1415927f);
            let _e701 = areaAboveHorizon_u0028_f1_u003b_f1_u003b((&param_215), (&param_216));
            let _e703 = areaLobe;
            let _e704 = areaDensity;
            local_43 = (((_e693 / 3.1415927f) * _e701) * min((_e703 / max(_e704, 0.000000001f)), 1.5f));
        } else {
            local_43 = 0f;
        }
        let _e709 = local_43;
        areaInLobe = _e709;
        let _e710 = areaInLobe;
        let _e711 = areaFilled;
        let _e712 = areaRough;
        areaFilled = mix(_e710, _e711, _e712);
    }
    let _e714 = vh;
    schlick = pow((1f - _e714), 5f);
    let _e717 = schlick;
    let _e722 = (*base_3);
    let _e723 = schlick;
    let _e726 = (*metallic_2);
    areaFresnel = mix(vec3((1f * (0.04f + (0.96f * _e717)))), mix(_e722, vec3<f32>(1f, 1f, 1f), vec3(_e723)), vec3(_e726));
    let _e729 = areaFresnel;
    let _e730 = (*highlight);
    let _e731 = areaFilled;
    let _e734 = (*solidAngle);
    return (_e729 * (((_e730 * _e731) * 3.1415927f) / max(_e734, 0.000000001f)));
}

fn lightTexel_u0028_i1_u003b(index_2: ptr<function, i32>) -> vec4<f32> {
    let _e427 = (*index_2);
    let _e429 = (*index_2);
    let _e433 = textureLoad(localLightDataTexture, vec2<i32>((_e427 & 255i), (_e429 >> u32(8i))), 0i);
    return _e433;
}

fn smokeLamp_u0028_i1_u003b_i1_u003b_vf3_u003b(i_9: ptr<function, i32>, smokeSlot: ptr<function, i32>, ray_1: ptr<function, vec3<f32>>) -> f32 {
    var smokeMore: i32;
    var at_10: f32;
    var param_217: i32;
    var param_218: i32;
    var o_1: vec3<f32>;
    var q_16: vec2<f32>;
    var local_44: vec2<f32>;
    var uv_8: vec2<f32>;
    var first_1: vec2<f32>;
    var f_8: vec2<f32>;
    var origin_2: vec2<i32>;
    var smokeNear_2: vec4<f32>;
    var smokeFar_2: vec4<f32>;
    var n_16: i32;
    var smokeStep_1: vec2<i32>;
    var texel_5: vec2<i32>;
    var share_2: f32;
    var local_45: f32;
    var local_46: f32;
    var param_219: vec4<f32>;
    var param_220: vec4<f32>;
    var param_221: f32;
    var phi_2751_: bool;
    var phi_2770_: bool;

    let _e454 = unnamed_1.localLights[1i][3u];
    let _e456 = (*i_9);
    let _e460 = unnamed_1.localLights[0i][0u];
    smokeMore = (i32(_e454) + (3i * (_e456 - i32(_e460))));
    let _e465 = (*ray_1);
    let _e467 = smokeMore;
    param_217 = (_e467 + 1i);
    let _e469 = lightTexel_u0028_i1_u003b((&param_217));
    let _e472 = smokeMore;
    param_218 = (_e472 + 2i);
    let _e474 = lightTexel_u0028_i1_u003b((&param_218));
    at_10 = ((length(_e465) - _e469.w) * _e474.w);
    let _e477 = at_10;
    if (_e477 <= 0f) {
        return 1f;
    }
    let _e479 = (*ray_1);
    let _e481 = (*ray_1)[0u];
    let _e484 = (*ray_1)[1u];
    let _e488 = (*ray_1)[2u];
    o_1 = (_e479 / vec3(max(((abs(_e481) + abs(_e484)) + abs(_e488)), 0.000000001f)));
    let _e495 = o_1[2u];
    if (_e495 >= 0f) {
        let _e497 = o_1;
        local_44 = _e497.xy;
    } else {
        let _e499 = o_1;
        let _e505 = o_1[0u];
        let _e509 = o_1[1u];
        local_44 = ((vec2(1f) - abs(_e499.yx)) * vec2<f32>(select(-1f, 1f, (_e505 >= 0f)), select(-1f, 1f, (_e509 >= 0f))));
    }
    let _e514 = local_44;
    q_16 = _e514;
    let _e515 = q_16;
    uv_8 = ((((_e515 * 0.5f) + vec2(0.5f)) * 64f) - vec2(0.5f));
    let _e522 = uv_8;
    first_1 = floor(_e522);
    let _e524 = uv_8;
    let _e525 = first_1;
    f_8 = (_e524 - _e525);
    let _e530 = unnamed_1.smokeMap[3i][0u];
    let _e532 = (*smokeSlot);
    let _e545 = unnamed_1.smokeMap[3i][1u];
    let _e547 = (*smokeSlot);
    origin_2 = vec2<i32>((i32(_e530) + (128i * (_e532 - (i32(floor((f32(_e532) / f32(2i)))) * 2i)))), (i32(_e545) + (64i * (_e547 / 2i))));
    smokeNear_2 = vec4<f32>(0f, 0f, 0f, 0f);
    smokeFar_2 = vec4<f32>(0f, 0f, 0f, 0f);
    n_16 = 0i;
    loop {
        let _e552 = n_16;
        if (_e552 < 4i) {
            let _e554 = n_16;
            let _e556 = n_16;
            smokeStep_1 = vec2<i32>((_e554 & 1i), (_e556 >> u32(1i)));
            let _e560 = first_1;
            let _e562 = smokeStep_1;
            texel_5 = (vec2<i32>(_e560) + _e562);
            let _e565 = smokeStep_1[0u];
            if (_e565 == 1i) {
                let _e568 = f_8[0u];
                local_45 = _e568;
            } else {
                let _e570 = f_8[0u];
                local_45 = (1f - _e570);
            }
            let _e572 = local_45;
            let _e574 = smokeStep_1[1u];
            if (_e574 == 1i) {
                let _e577 = f_8[1u];
                local_46 = _e577;
            } else {
                let _e579 = f_8[1u];
                local_46 = (1f - _e579);
            }
            let _e581 = local_46;
            share_2 = (_e572 * _e581);
            let _e584 = texel_5[0u];
            let _e585 = (_e584 < 0i);
            phi_2751_ = _e585;
            if !(_e585) {
                let _e588 = texel_5[0u];
                phi_2751_ = (_e588 > 63i);
            }
            let _e591 = phi_2751_;
            if _e591 {
                let _e593 = texel_5[0u];
                let _e596 = texel_5[1u];
                texel_5 = vec2<i32>(clamp(_e593, 0i, 63i), (63i - _e596));
            }
            let _e600 = texel_5[1u];
            let _e601 = (_e600 < 0i);
            phi_2770_ = _e601;
            if !(_e601) {
                let _e604 = texel_5[1u];
                phi_2770_ = (_e604 > 63i);
            }
            let _e607 = phi_2770_;
            if _e607 {
                let _e609 = texel_5[0u];
                let _e612 = texel_5[1u];
                texel_5 = vec2<i32>((63i - _e609), clamp(_e612, 0i, 63i));
            }
            let _e615 = origin_2;
            let _e616 = texel_5;
            texel_5 = (_e615 + (clamp(_e616, vec2<i32>(0i, 0i), vec2<i32>(63i, 63i)) * vec2<i32>(2i, 1i)));
            let _e620 = share_2;
            let _e621 = texel_5;
            let _e622 = textureLoad(localLightDataTexture, _e621, 0i);
            let _e624 = smokeNear_2;
            smokeNear_2 = (_e624 + (_e622 * _e620));
            let _e626 = share_2;
            let _e627 = texel_5;
            let _e629 = textureLoad(localLightDataTexture, (_e627 + vec2<i32>(1i, 0i)), 0i);
            let _e631 = smokeFar_2;
            smokeFar_2 = (_e631 + (_e629 * _e626));
            continue;
        } else {
            break;
        }
        continuing {
            let _e633 = n_16;
            n_16 = (_e633 + 1i);
        }
    }
    let _e635 = smokeNear_2;
    param_219 = _e635;
    let _e636 = smokeFar_2;
    param_220 = _e636;
    let _e637 = at_10;
    param_221 = _e637;
    let _e638 = smokePass_u0028_vf4_u003b_vf4_u003b_f1_u003b((&param_219), (&param_220), (&param_221));
    return _e638;
}

fn localShadowMatrix_u0028_i1_u003b(tile_1: ptr<function, i32>) -> mat4x4<f32> {
    var at_11: i32;
    var param_222: i32;
    var param_223: i32;
    var param_224: i32;
    var param_225: i32;

    let _e435 = unnamed_1.localLights[0i][0u];
    let _e438 = (*tile_1);
    at_11 = ((4i * i32(_e435)) + (4i * _e438));
    let _e441 = at_11;
    param_222 = _e441;
    let _e442 = lightTexel_u0028_i1_u003b((&param_222));
    let _e443 = at_11;
    param_223 = (_e443 + 1i);
    let _e445 = lightTexel_u0028_i1_u003b((&param_223));
    let _e446 = at_11;
    param_224 = (_e446 + 2i);
    let _e448 = lightTexel_u0028_i1_u003b((&param_224));
    let _e449 = at_11;
    param_225 = (_e449 + 3i);
    let _e451 = lightTexel_u0028_i1_u003b((&param_225));
    return mat4x4<f32>(vec4<f32>(_e442.x, _e442.y, _e442.z, _e442.w), vec4<f32>(_e445.x, _e445.y, _e445.z, _e445.w), vec4<f32>(_e448.x, _e448.y, _e448.z, _e448.w), vec4<f32>(_e451.x, _e451.y, _e451.z, _e451.w));
}

fn localVisibility_u0028_f1_u003b_b1_u003b_vf3_u003b_vf3_u003b_f1_u003b_f1_u003b(setting: ptr<function, f32>, spot: ptr<function, bool>, position: ptr<function, vec3<f32>>, l_4: ptr<function, vec3<f32>>, distanceToLight: ptr<function, f32>, shadowSpread: ptr<function, f32>) -> f32 {
    var size_6: vec2<f32>;
    var tile_2: vec2<f32>;
    var slot: i32;
    var rows: i32;
    var footprint: f32;
    var normal: vec3<f32>;
    var param_226: vec3<f32>;
    var param_227: vec3<f32>;
    var nl_1: f32;
    var towardLight: f32;
    var receiver: vec3<f32>;
    var face_3: i32;
    var local_47: i32;
    var param_228: vec3<f32>;
    var cell_2: vec2<i32>;
    var clip_4: vec4<f32>;
    var param_229: i32;
    var p_13: vec3<f32>;
    var uv_9: vec2<f32>;
    var texel_6: vec2<f32>;
    var first_2: vec2<f32>;
    var origin_3: vec2<f32>;
    var lo_5: vec2<f32>;
    var hi_5: vec2<f32>;
    var f_9: vec2<f32>;
    var z_3: f32;
    var storedDepth: vec4<f32>;
    var lightEnters_2: bool;
    var m_1: mat4x4<f32>;
    var param_230: i32;
    var alongZ: vec3<f32>;
    var alongW: vec3<f32>;
    var slope_1: f32;
    var start_3: f32;
    var gap_5: vec4<f32>;
    var a_7: f32;
    var param_231: f32;
    var b_5: f32;
    var param_232: f32;
    var c_10: f32;
    var param_233: f32;
    var d_24: f32;
    var param_234: f32;
    var phi_4454_: bool;
    var phi_4465_: bool;

    let _e475 = textureDimensions(localShadowMapTexture, 0i);
    size_6 = vec2<f32>(vec2<i32>(_e475));
    let _e479 = size_6[0u];
    tile_2 = vec2((_e479 / 6f));
    let _e482 = (*setting);
    slot = (i32(_e482) - 1i);
    let _e486 = size_6[1u];
    let _e488 = tile_2[1u];
    rows = i32(((_e486 / _e488) + 0.5f));
    let _e492 = (*distanceToLight);
    let _e495 = tile_2[0u];
    footprint = ((2f * _e492) / _e495);
    let _e497 = (*shadowSpread);
    let _e498 = footprint;
    footprint = (_e498 * _e497);
    let _e500 = surfaceNormal_1;
    param_226 = _e500;
    param_227 = vec3<f32>(0f, 1f, 0f);
    let _e501 = unitOr_u0028_vf3_u003b_vf3_u003b((&param_226), (&param_227));
    normal = _e501;
    let _e502 = normal;
    let _e503 = (*l_4);
    nl_1 = dot(_e502, _e503);
    let _e505 = nl_1;
    if (_e505 < 0f) {
        let _e507 = normal;
        normal = -(_e507);
    }
    let _e509 = (*shadowSpread);
    towardLight = select(0.125f, 0.5f, (_e509 > 1f));
    let _e512 = world_1;
    let _e513 = shadowOffset;
    let _e515 = footprint;
    let _e516 = normal;
    let _e517 = nl_1;
    let _e518 = nl_1;
    let _e524 = towardLight;
    let _e525 = (*l_4);
    receiver = ((_e512 + _e513) + (((_e516 * sqrt(max(0f, (1f - (_e517 * _e518))))) + (_e525 * _e524)) * _e515));
    let _e530 = (*spot);
    if _e530 {
        local_47 = 0i;
    } else {
        let _e531 = receiver;
        let _e532 = (*position);
        param_228 = (_e531 - _e532);
        let _e534 = pointFace_u0028_vf3_u003b((&param_228));
        local_47 = _e534;
    }
    let _e535 = local_47;
    face_3 = _e535;
    let _e536 = slot;
    let _e537 = rows;
    let _e539 = face_3;
    let _e541 = slot;
    let _e542 = rows;
    cell_2 = vec2<i32>(((_e536 / _e537) + _e539), (_e541 - (i32(floor((f32(_e541) / f32(_e542)))) * _e542)));
    let _e552 = cell_2[1u];
    let _e555 = cell_2[0u];
    param_229 = ((6i * _e552) + _e555);
    let _e557 = localShadowMatrix_u0028_i1_u003b((&param_229));
    let _e558 = receiver;
    clip_4 = (_e557 * vec4<f32>(_e558.x, _e558.y, _e558.z, 1f));
    let _e565 = clip_4[3u];
    if (_e565 <= 0f) {
        return 1f;
    }
    let _e567 = clip_4;
    let _e570 = clip_4[3u];
    p_13 = (_e567.xyz / vec3(_e570));
    let _e574 = p_13[2u];
    let _e575 = (_e574 < 0f);
    phi_4454_ = _e575;
    if !(_e575) {
        let _e578 = p_13[2u];
        phi_4454_ = (_e578 > 1f);
    }
    let _e581 = phi_4454_;
    phi_4465_ = _e581;
    if !(_e581) {
        let _e583 = p_13;
        phi_4465_ = any((abs(_e583.xy) > vec2<f32>(1.00001f, 1.00001f)));
    }
    let _e589 = phi_4465_;
    if _e589 {
        return 1f;
    }
    let _e590 = p_13;
    uv_9 = ((_e590.xy * 0.5f) + vec2(0.5f));
    let _e596 = uv_9[1u];
    uv_9[1u] = (1f - _e596);
    let _e599 = uv_9;
    let _e600 = tile_2;
    texel_6 = ((_e599 * _e600) - vec2(0.5f));
    let _e604 = texel_6;
    first_2 = (floor(_e604) + vec2(0.5f));
    let _e608 = tile_2;
    let _e609 = cell_2;
    origin_3 = (_e608 * vec2<f32>(_e609));
    let _e612 = origin_3;
    let _e613 = first_2;
    let _e614 = tile_2;
    let _e619 = size_6;
    lo_5 = ((_e612 + clamp(_e613, vec2<f32>(0.5f, 0.5f), (_e614 - vec2(0.5f)))) / _e619);
    let _e621 = origin_3;
    let _e622 = first_2;
    let _e625 = tile_2;
    let _e630 = size_6;
    hi_5 = ((_e621 + clamp((_e622 + vec2(1f)), vec2<f32>(0.5f, 0.5f), (_e625 - vec2(0.5f)))) / _e630);
    let _e632 = texel_6;
    f_9 = fract(_e632);
    let _e635 = p_13[2u];
    z_3 = (_e635 - 0.0000005f);
    let _e637 = lo_5;
    let _e638 = textureSampleLevel(localShadowMapTexture, localShadowMapSampler, _e637, 0f);
    let _e641 = hi_5[0u];
    let _e643 = lo_5[1u];
    let _e645 = textureSampleLevel(localShadowMapTexture, localShadowMapSampler, vec2<f32>(_e641, _e643), 0f);
    let _e648 = lo_5[0u];
    let _e650 = hi_5[1u];
    let _e652 = textureSampleLevel(localShadowMapTexture, localShadowMapSampler, vec2<f32>(_e648, _e650), 0f);
    let _e654 = hi_5;
    let _e655 = textureSampleLevel(localShadowMapTexture, localShadowMapSampler, _e654, 0f);
    storedDepth = vec4<f32>(_e638.x, _e645.x, _e652.x, _e655.x);
    let _e658 = entersSurface_u0028_();
    lightEnters_2 = _e658;
    let _e659 = lightEnters_2;
    if _e659 {
        let _e661 = cell_2[1u];
        let _e664 = cell_2[0u];
        param_230 = ((6i * _e661) + _e664);
        let _e666 = localShadowMatrix_u0028_i1_u003b((&param_230));
        m_1 = _e666;
        let _e669 = m_1[0][2u];
        let _e672 = m_1[1][2u];
        let _e675 = m_1[2][2u];
        alongZ = vec3<f32>(_e669, _e672, _e675);
        let _e679 = m_1[0][3u];
        let _e682 = m_1[1][3u];
        let _e685 = m_1[2][3u];
        alongW = vec3<f32>(_e679, _e682, _e685);
        let _e687 = alongZ;
        let _e688 = alongW;
        let _e690 = alongW;
        let _e691 = alongW;
        slope_1 = (dot(_e687, _e688) / dot(_e690, _e691));
        let _e696 = m_1[3][2u];
        let _e697 = slope_1;
        let _e700 = m_1[3][3u];
        start_3 = (_e696 - (_e697 * _e700));
        let _e704 = clip_4[3u];
        let _e705 = start_3;
        let _e706 = storedDepth;
        let _e707 = slope_1;
        gap_5 = (vec4(_e704) - (vec4(_e705) / min((_e706 - vec4(_e707)), vec4<f32>(-0.000000001f, -0.000000001f, -0.000000001f, -0.000000001f))));
        let _e716 = gap_5[0u];
        param_231 = _e716;
        let _e717 = pastOccluder_u0028_f1_u003b((&param_231));
        a_7 = _e717;
        let _e719 = gap_5[1u];
        param_232 = _e719;
        let _e720 = pastOccluder_u0028_f1_u003b((&param_232));
        b_5 = _e720;
        let _e722 = gap_5[2u];
        param_233 = _e722;
        let _e723 = pastOccluder_u0028_f1_u003b((&param_233));
        c_10 = _e723;
        let _e725 = gap_5[3u];
        param_234 = _e725;
        let _e726 = pastOccluder_u0028_f1_u003b((&param_234));
        d_24 = _e726;
    } else {
        let _e727 = z_3;
        let _e729 = storedDepth[0u];
        a_7 = step(_e727, _e729);
        let _e731 = z_3;
        let _e733 = storedDepth[1u];
        b_5 = step(_e731, _e733);
        let _e735 = z_3;
        let _e737 = storedDepth[2u];
        c_10 = step(_e735, _e737);
        let _e739 = z_3;
        let _e741 = storedDepth[3u];
        d_24 = step(_e739, _e741);
    }
    let _e743 = a_7;
    let _e744 = b_5;
    let _e746 = f_9[0u];
    let _e748 = c_10;
    let _e749 = d_24;
    let _e751 = f_9[0u];
    let _e754 = f_9[1u];
    let _e756 = (*setting);
    return mix(mix(mix(_e743, _e744, _e746), mix(_e748, _e749, _e751), _e754), 1f, fract(_e756));
}

fn directBrdf_u0028_vf3_u003b_f1_u003b_f1_u003b_f1_u003b_vf3_u003b_vf3_u003b_vf3_u003b(base_4: ptr<function, vec3<f32>>, metallic_3: ptr<function, f32>, roughness_6: ptr<function, f32>, highlight_1: ptr<function, f32>, n_17: ptr<function, vec3<f32>>, v_9: ptr<function, vec3<f32>>, l_5: ptr<function, vec3<f32>>) -> vec3<f32> {
    var h_5: vec3<f32>;
    var param_235: vec3<f32>;
    var param_236: vec3<f32>;
    var nl_2: f32;
    var nv_2: f32;
    var nh_1: f32;
    var vh_1: f32;
    var alpha: f32;
    var a2_1: f32;
    var f_10: f32;
    var distribution: f32;
    var smith_1: f32;
    var specular: f32;
    var local_48: f32;
    var schlick_1: f32;
    var dielectric: vec3<f32>;
    var metal: vec3<f32>;

    let _e450 = (*v_9);
    let _e451 = (*l_5);
    param_235 = (_e450 + _e451);
    let _e453 = (*n_17);
    param_236 = _e453;
    let _e454 = unitOr_u0028_vf3_u003b_vf3_u003b((&param_235), (&param_236));
    h_5 = _e454;
    let _e455 = (*n_17);
    let _e456 = (*l_5);
    nl_2 = clamp(dot(_e455, _e456), 0f, 1f);
    let _e459 = (*n_17);
    let _e460 = (*v_9);
    nv_2 = clamp(dot(_e459, _e460), 0f, 1f);
    let _e463 = (*n_17);
    let _e464 = h_5;
    nh_1 = clamp(dot(_e463, _e464), 0f, 1f);
    let _e467 = (*v_9);
    let _e468 = h_5;
    vh_1 = clamp(dot(_e467, _e468), 0f, 1f);
    let _e471 = (*roughness_6);
    let _e472 = (*roughness_6);
    alpha = (_e471 * _e472);
    let _e474 = alpha;
    let _e475 = alpha;
    a2_1 = (_e474 * _e475);
    let _e477 = nh_1;
    let _e478 = nh_1;
    let _e481 = a2_1;
    let _e482 = nh_1;
    let _e484 = nh_1;
    f_10 = ((1f - (_e477 * _e478)) + ((_e481 * _e482) * _e484));
    let _e487 = a2_1;
    let _e488 = f_10;
    let _e490 = f_10;
    distribution = (_e487 / ((3.1415927f * _e488) * _e490));
    let _e493 = nl_2;
    let _e494 = nv_2;
    let _e495 = nv_2;
    let _e497 = a2_1;
    let _e500 = a2_1;
    let _e504 = nv_2;
    let _e505 = nl_2;
    let _e506 = nl_2;
    let _e508 = a2_1;
    let _e511 = a2_1;
    smith_1 = ((_e493 * sqrt((((_e494 * _e495) * (1f - _e497)) + _e500))) + (_e504 * sqrt((((_e505 * _e506) * (1f - _e508)) + _e511))));
    let _e516 = smith_1;
    if (_e516 > 0f) {
        let _e518 = (*highlight_1);
        let _e519 = distribution;
        let _e521 = smith_1;
        local_48 = ((_e518 * _e519) * (0.5f / _e521));
    } else {
        local_48 = 0f;
    }
    let _e524 = local_48;
    specular = _e524;
    let _e525 = vh_1;
    schlick_1 = pow((1f - _e525), 5f);
    let _e528 = (*base_4);
    let _e531 = specular;
    let _e533 = schlick_1;
    dielectric = mix((_e528 / vec3(3.1415927f)), vec3(_e531), vec3((1f * (0.04f + (0.96f * _e533)))));
    let _e539 = (*base_4);
    let _e540 = schlick_1;
    let _e543 = specular;
    metal = (mix(_e539, vec3<f32>(1f, 1f, 1f), vec3(_e540)) * _e543);
    let _e545 = nl_2;
    let _e547 = dielectric;
    let _e548 = metal;
    let _e549 = (*metallic_3);
    return (mix(_e547, _e548, vec3(_e549)) * (3.1415927f * _e545));
}

fn skinShadow_u0028_f1_u003b_vf3_u003b(shadow_1: ptr<function, f32>, scatter: ptr<function, vec3<f32>>) -> vec3<f32> {
    var mostScatter: f32;

    let _e430 = (*scatter)[0u];
    let _e432 = (*scatter)[1u];
    let _e434 = (*scatter)[2u];
    mostScatter = max(_e430, max(_e432, _e434));
    let _e437 = (*shadow_1);
    let _e440 = mostScatter;
    let _e441 = (*scatter);
    return pow(vec3(max(_e437, 0.00001f)), clamp((vec3(_e440) / max(_e441, vec3<f32>(0.001f, 0.001f, 0.001f))), vec3(1f), vec3(3f)));
}

fn skinLight_u0028_vf3_u003b_f1_u003b_f1_u003b_vf3_u003b_vf3_u003b_vf3_u003b_vf3_u003b_vf3_u003b(base_5: ptr<function, vec3<f32>>, roughness_7: ptr<function, f32>, highlight_2: ptr<function, f32>, scatter_1: ptr<function, vec3<f32>>, n_18: ptr<function, vec3<f32>>, smoothNormal: ptr<function, vec3<f32>>, v_10: ptr<function, vec3<f32>>, l_6: ptr<function, vec3<f32>>) -> vec3<f32> {
    var h_6: vec3<f32>;
    var param_237: vec3<f32>;
    var param_238: vec3<f32>;
    var facing_1: vec3<f32>;
    var wrapLight: vec3<f32>;
    var wrapDiffuse: vec3<f32>;
    var fresnel: f32;
    var param_239: vec3<f32>;
    var param_240: f32;
    var param_241: f32;
    var param_242: f32;
    var param_243: vec3<f32>;
    var param_244: vec3<f32>;
    var param_245: vec3<f32>;

    let _e448 = (*v_10);
    let _e449 = (*l_6);
    param_237 = (_e448 + _e449);
    let _e451 = (*n_18);
    param_238 = _e451;
    let _e452 = unitOr_u0028_vf3_u003b_vf3_u003b((&param_237), (&param_238));
    h_6 = _e452;
    let _e453 = (*n_18);
    let _e454 = (*l_6);
    let _e457 = (*smoothNormal);
    let _e458 = (*l_6);
    let _e461 = (*scatter_1);
    facing_1 = mix(vec3(dot(_e453, _e454)), vec3(dot(_e457, _e458)), min((_e461 * 2f), vec3<f32>(1f, 1f, 1f)));
    let _e465 = facing_1;
    let _e466 = (*scatter_1);
    let _e468 = (*scatter_1);
    wrapLight = clamp(((_e465 + _e466) / (vec3(1f) + _e468)), vec3(0f), vec3(1f));
    let _e475 = wrapLight;
    let _e477 = (*scatter_1);
    let _e481 = (*scatter_1);
    let _e485 = (*scatter_1);
    wrapDiffuse = ((pow(max(_e475, vec3<f32>(0.00001f, 0.00001f, 0.00001f)), (vec3(1f) + _e477)) * (vec3(2f) + _e481)) / (vec3(2f) + (_e485 * 2f)));
    let _e490 = (*v_10);
    let _e491 = h_6;
    fresnel = (1f * (0.04f + (0.96f * pow((1f - clamp(dot(_e490, _e491), 0f, 1f)), 5f))));
    let _e499 = (*base_5);
    let _e500 = fresnel;
    let _e503 = wrapDiffuse;
    param_239 = vec3<f32>(0f, 0f, 0f);
    param_240 = 0f;
    let _e505 = (*roughness_7);
    param_241 = _e505;
    let _e506 = (*highlight_2);
    param_242 = _e506;
    let _e507 = (*n_18);
    param_243 = _e507;
    let _e508 = (*v_10);
    param_244 = _e508;
    let _e509 = (*l_6);
    param_245 = _e509;
    let _e510 = directBrdf_u0028_vf3_u003b_f1_u003b_f1_u003b_f1_u003b_vf3_u003b_vf3_u003b_vf3_u003b((&param_239), (&param_240), (&param_241), (&param_242), (&param_243), (&param_244), (&param_245));
    return (((_e499 * (1f - _e500)) * _e503) + _e510);
}

fn strandLobe_u0028_f1_u003b_f1_u003b(width_1: ptr<function, f32>, offset_13: ptr<function, f32>) -> f32 {
    let _e428 = (*width_1);
    let _e430 = (*offset_13);
    let _e432 = (*offset_13);
    let _e434 = (*width_1);
    let _e435 = (*width_1);
    return ((0.3989423f / _e428) * exp((((-0.5f * _e430) * _e432) / (_e434 * _e435))));
}

fn strandLight_u0028_vf3_u003b_f1_u003b_f1_u003b_vf3_u003b_vf3_u003b_vf3_u003b_f1_u003b(base_6: ptr<function, vec3<f32>>, roughness_8: ptr<function, f32>, highlight_3: ptr<function, f32>, t_3: ptr<function, vec3<f32>>, v_11: ptr<function, vec3<f32>>, l_7: ptr<function, vec3<f32>>, shadow_2: ptr<function, f32>) -> vec3<f32> {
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
    var light_9: vec3<f32>;
    var param_246: f32;
    var param_247: f32;
    var bentIndex: f32;
    var h_7: f32;
    var passIn: f32;
    var passOnce: vec3<f32>;
    var param_248: f32;
    var param_249: f32;
    var edge_4: f32;
    var param_250: f32;
    var param_251: f32;
    var facing_2: vec3<f32>;
    var param_252: vec3<f32>;
    var param_253: vec3<f32>;
    var wrapLight_1: f32;
    var pigmentLuma: f32;

    let _e462 = (*highlight_3);
    (*highlight_3) = (_e462 * 1f);
    let _e464 = (*t_3);
    let _e465 = (*l_7);
    sinL = clamp(dot(_e464, _e465), -1f, 1f);
    let _e468 = (*t_3);
    let _e469 = (*v_11);
    sinV = clamp(dot(_e468, _e469), -1f, 1f);
    let _e472 = sinV;
    let _e474 = sinL;
    cosD = cos((0.5f * abs((asin(_e472) - asin(_e474)))));
    let _e480 = (*l_7);
    let _e481 = sinL;
    let _e482 = (*t_3);
    lAcross = (_e480 - (_e482 * _e481));
    let _e485 = (*v_11);
    let _e486 = sinV;
    let _e487 = (*t_3);
    vAcross = (_e485 - (_e487 * _e486));
    let _e490 = lAcross;
    let _e491 = vAcross;
    let _e493 = lAcross;
    let _e494 = lAcross;
    let _e496 = vAcross;
    let _e497 = vAcross;
    cosPhi = (dot(_e490, _e491) * inverseSqrt(((dot(_e493, _e494) * dot(_e496, _e497)) + 0.000001f)));
    let _e503 = cosPhi;
    cosHalf = sqrt(clamp((0.5f + (0.5f * _e503)), 0f, 1f));
    let _e508 = (*roughness_8);
    let _e509 = (*roughness_8);
    width_2 = max((_e508 * _e509), 0.03f);
    let _e514 = unnamed.drawFiber[1u];
    scaleLean = _e514;
    let _e515 = sinL;
    let _e516 = sinV;
    sinSum = (_e515 + _e516);
    let _e518 = (*v_11);
    let _e519 = (*l_7);
    grazeWeight = pow((1f - sqrt(clamp((0.5f + (0.5f * dot(_e518, _e519))), 0f, 1f))), 5f);
    let _e527 = (*base_6);
    hairPigment = clamp(_e527, vec3<f32>(0.001f, 0.001f, 0.001f), vec3<f32>(1f, 1f, 1f));
    let _e529 = (*highlight_3);
    let _e530 = sinSum;
    let _e531 = scaleLean;
    let _e534 = width_2;
    param_246 = _e534;
    param_247 = (_e530 + (2f * _e531));
    let _e535 = strandLobe_u0028_f1_u003b_f1_u003b((&param_246), (&param_247));
    let _e538 = cosHalf;
    let _e540 = grazeWeight;
    light_9 = vec3(((((_e529 * _e535) * 0.25f) * _e538) * (0.0465f + (0.9535f * _e540))));
    let _e545 = cosD;
    let _e547 = cosD;
    bentIndex = ((1.19f / _e545) + (0.36f * _e547));
    let _e550 = cosPhi;
    let _e553 = bentIndex;
    let _e556 = cosHalf;
    h_7 = ((1f + ((0.6f - (0.8f * _e550)) / _e553)) * _e556);
    let _e558 = cosD;
    let _e559 = h_7;
    let _e560 = h_7;
    passIn = (1f - (0.0465f + (0.9535f * pow((1f - (_e558 * sqrt(clamp((1f - (_e559 * _e560)), 0f, 1f)))), 5f))));
    let _e571 = hairPigment;
    let _e572 = h_7;
    let _e573 = h_7;
    let _e575 = bentIndex;
    let _e576 = bentIndex;
    let _e583 = cosD;
    passOnce = pow(_e571, vec3(((0.5f * sqrt(clamp((1f - ((_e572 * _e573) / (_e575 * _e576))), 0f, 1f))) / _e583)));
    let _e589 = unnamed.drawFiber[0u];
    let _e590 = width_2;
    let _e592 = sinSum;
    let _e593 = scaleLean;
    param_248 = (0.5f * _e590);
    param_249 = (_e592 - _e593);
    let _e595 = strandLobe_u0028_f1_u003b_f1_u003b((&param_248), (&param_249));
    let _e597 = cosPhi;
    let _e602 = passIn;
    let _e604 = passIn;
    let _e606 = passOnce;
    let _e608 = light_9;
    light_9 = (_e608 + (_e606 * ((((_e589 * _e595) * exp(((-3.65f * _e597) - 3.98f))) * _e602) * _e604)));
    let _e610 = cosD;
    edge_4 = (1f - (0.0465f + (0.9535f * pow((1f - (0.5f * _e610)), 5f))));
    let _e617 = (*highlight_3);
    let _e618 = width_2;
    let _e620 = sinSum;
    let _e621 = scaleLean;
    param_250 = (2f * _e618);
    param_251 = (_e620 - (4f * _e621));
    let _e624 = strandLobe_u0028_f1_u003b_f1_u003b((&param_250), (&param_251));
    let _e626 = cosPhi;
    let _e631 = edge_4;
    let _e633 = edge_4;
    let _e635 = edge_4;
    let _e638 = hairPigment;
    let _e639 = cosD;
    let _e644 = light_9;
    light_9 = (_e644 + (pow(_e638, vec3((0.8f / _e639))) * (((((_e617 * _e624) * exp(((17f * _e626) - 16.78f))) * _e631) * _e633) * (1f - _e635))));
    let _e646 = vAcross;
    param_252 = _e646;
    let _e647 = (*v_11);
    param_253 = _e647;
    let _e648 = unitOr_u0028_vf3_u003b_vf3_u003b((&param_252), (&param_253));
    facing_2 = _e648;
    let _e649 = facing_2;
    let _e650 = (*l_7);
    wrapLight_1 = clamp(((dot(_e649, _e650) + 1f) * 0.25f), 0f, 1f);
    let _e655 = hairPigment;
    pigmentLuma = max(dot(_e655, vec3<f32>(0.2126f, 0.7152f, 0.0722f)), 0.001f);
    let _e658 = hairPigment;
    let _e660 = wrapLight_1;
    let _e664 = hairPigment;
    let _e665 = pigmentLuma;
    let _e668 = (*shadow_2);
    let _e673 = light_9;
    light_9 = (_e673 + (((sqrt(_e658) * _e660) / vec3(3.1415927f)) * pow((_e664 / vec3(_e665)), vec3((1f - _e668)))));
    let _e675 = light_9;
    return (max(_e675, vec3<f32>(0f, 0f, 0f)) * 3.1415927f);
}

fn snowTrack_u0028_vf3_u003b(p_14: ptr<function, vec3<f32>>) -> vec3<f32> {
    var side_5: f32;
    var at_12: vec2<f32>;
    var inside_6: vec2<f32>;
    var border: vec2<f32>;
    var center_2: vec2<f32>;
    var f_11: vec2<f32>;
    var wx: vec3<f32>;
    var wz: vec3<f32>;
    var dx: vec3<f32>;
    var dz: vec3<f32>;
    var first_3: vec2<i32>;
    var track: vec3<f32>;
    var z_4: i32;
    var x_3: i32;
    var texel_7: vec2<i32>;
    var pair: vec4<f32>;
    var level_2: vec2<f32>;
    var local_49: vec2<f32>;

    let _e448 = unnamed_1.snowTracks[0i][3u];
    side_5 = _e448;
    let _e449 = (*p_14);
    let _e454 = unnamed_1.snowTracks[0i][2u];
    at_12 = (_e449.xz / vec2(_e454));
    let _e457 = at_12;
    let _e460 = unnamed_1.snowTracks[0i];
    inside_6 = (_e457 - _e460.xy);
    let _e463 = inside_6;
    let _e464 = side_5;
    let _e465 = inside_6;
    border = min(_e463, (vec2(_e464) - _e465));
    let _e470 = border[0u];
    let _e472 = border[1u];
    if (min(_e470, _e472) < 2f) {
        return vec3<f32>(0f, 0f, 0f);
    }
    let _e475 = at_12;
    center_2 = floor(_e475);
    let _e477 = at_12;
    let _e478 = center_2;
    f_11 = (_e477 - _e478);
    let _e481 = f_11[0u];
    let _e485 = f_11[0u];
    let _e489 = f_11[0u];
    let _e492 = f_11[0u];
    let _e494 = f_11[0u];
    let _e498 = f_11[0u];
    let _e501 = f_11[0u];
    wx = vec3<f32>(((0.5f * (1f - _e481)) * (1f - _e485)), ((0.5f + _e489) - (_e492 * _e494)), ((0.5f * _e498) * _e501));
    let _e505 = f_11[1u];
    let _e509 = f_11[1u];
    let _e513 = f_11[1u];
    let _e516 = f_11[1u];
    let _e518 = f_11[1u];
    let _e522 = f_11[1u];
    let _e525 = f_11[1u];
    wz = vec3<f32>(((0.5f * (1f - _e505)) * (1f - _e509)), ((0.5f + _e513) - (_e516 * _e518)), ((0.5f * _e522) * _e525));
    let _e529 = f_11[0u];
    let _e532 = f_11[0u];
    let _e536 = f_11[0u];
    dx = vec3<f32>((_e529 - 1f), (1f - (2f * _e532)), _e536);
    let _e539 = f_11[1u];
    let _e542 = f_11[1u];
    let _e546 = f_11[1u];
    dz = vec3<f32>((_e539 - 1f), (1f - (2f * _e542)), _e546);
    let _e548 = center_2;
    first_3 = (vec2<i32>(_e548) - vec2(1i));
    track = vec3<f32>(0f, 0f, 0f);
    z_4 = 0i;
    loop {
        let _e552 = z_4;
        if (_e552 < 3i) {
            x_3 = 0i;
            loop {
                let _e554 = x_3;
                if (_e554 < 3i) {
                    let _e556 = first_3;
                    let _e557 = x_3;
                    let _e558 = z_4;
                    let _e561 = side_5;
                    texel_7 = ((_e556 + vec2<i32>(_e557, _e558)) & vec2((i32(_e561) - 1i)));
                    let _e569 = unnamed_1.snowTracks[1i][1u];
                    let _e572 = texel_7[0u];
                    let _e577 = texel_7[1u];
                    let _e579 = textureLoad(localLightDataTexture, vec2<i32>((i32(_e569) + (_e572 >> u32(1i))), _e577), 0i);
                    pair = _e579;
                    let _e581 = texel_7[0u];
                    if ((_e581 & 1i) == 0i) {
                        let _e584 = pair;
                        local_49 = _e584.xy;
                    } else {
                        let _e586 = pair;
                        local_49 = _e586.zw;
                    }
                    let _e588 = local_49;
                    level_2 = _e588;
                    let _e590 = level_2[1u];
                    let _e592 = (*p_14)[1u];
                    if (abs((_e590 - _e592)) > 0.6f) {
                        continue;
                    }
                    let _e597 = level_2[0u];
                    let _e601 = unnamed_1.snowTracks[1i][0u];
                    let _e604 = x_3;
                    let _e606 = dx[_e604];
                    let _e607 = z_4;
                    let _e609 = wz[_e607];
                    let _e611 = x_3;
                    let _e613 = wx[_e611];
                    let _e614 = z_4;
                    let _e616 = dz[_e614];
                    let _e618 = x_3;
                    let _e620 = wx[_e618];
                    let _e621 = z_4;
                    let _e623 = wz[_e621];
                    let _e627 = track;
                    track = (_e627 + (vec3<f32>((_e606 * _e609), (_e613 * _e616), (_e620 * _e623)) * max((_e597 - _e601), 0f)));
                    continue;
                } else {
                    break;
                }
                continuing {
                    let _e629 = x_3;
                    x_3 = (_e629 + 1i);
                }
            }
            continue;
        } else {
            break;
        }
        continuing {
            let _e631 = z_4;
            z_4 = (_e631 + 1i);
        }
    }
    let _e636 = unnamed_1.snowTracks[0i][2u];
    let _e637 = track;
    let _e640 = (_e637.xy / vec2(_e636));
    track[0u] = _e640.x;
    track[1u] = _e640.y;
    let _e645 = track;
    let _e646 = side_5;
    let _e649 = border[0u];
    let _e651 = border[1u];
    return (_e645 * smoothstep(2f, (0.1f * _e646), min(_e649, _e651)));
}

fn ripples_u0028_vf2_u003b_f1_u003b(xz: ptr<function, vec2<f32>>, time: ptr<function, f32>) -> vec2<f32> {
    var slope_2: vec2<f32>;
    var layer_5: i32;
    var p_15: vec2<f32>;
    var cell_3: vec2<f32>;
    var seed: f32;
    var param_254: vec2<f32>;
    var center_3: vec2<f32>;
    var param_255: vec2<f32>;
    var age: f32;
    var d_25: vec2<f32>;
    var r_4: f32;
    var ring: f32;
    var wave: f32;
    var local_50: vec2<f32>;

    slope_2 = vec2<f32>(0f, 0f);
    layer_5 = 0i;
    loop {
        let _e442 = layer_5;
        if (_e442 < 2i) {
            let _e444 = (*xz);
            let _e446 = layer_5;
            let _e449 = layer_5;
            p_15 = ((_e444 * 3.1f) + vec2<f32>((f32(_e446) * 17.3f), (f32(_e449) * 7.9f)));
            let _e454 = p_15;
            cell_3 = floor(_e454);
            let _e456 = cell_3;
            let _e457 = layer_5;
            param_254 = (_e456 + vec2((f32(_e457) * 31f)));
            let _e462 = hash21_u0028_vf2_u003b((&param_254));
            seed = _e462;
            let _e463 = cell_3;
            let _e466 = seed;
            let _e467 = cell_3;
            param_255 = (_e467 + vec2(5.7f));
            let _e470 = hash21_u0028_vf2_u003b((&param_255));
            center_3 = ((_e463 + vec2(0.25f)) + (vec2<f32>(_e466, _e470) * 0.5f));
            let _e474 = (*time);
            let _e476 = seed;
            age = fract(((_e474 * 1.1f) + (_e476 * 7.3f)));
            let _e480 = p_15;
            let _e481 = center_3;
            d_25 = (_e480 - _e481);
            let _e483 = d_25;
            r_4 = length(_e483);
            let _e485 = r_4;
            let _e486 = age;
            ring = (_e485 - (_e486 * 0.45f));
            let _e489 = ring;
            let _e492 = ring;
            let _e494 = ring;
            let _e499 = age;
            wave = ((sin((_e489 * 42f)) * exp(((-(_e492) * _e494) * 160f))) * (1f - _e499));
            let _e502 = r_4;
            if (_e502 > 0.0001f) {
                let _e504 = d_25;
                let _e505 = r_4;
                let _e508 = wave;
                local_50 = ((_e504 / vec2(_e505)) * _e508);
            } else {
                local_50 = vec2<f32>(0f, 0f);
            }
            let _e510 = local_50;
            let _e511 = slope_2;
            slope_2 = (_e511 + _e510);
            continue;
        } else {
            break;
        }
        continuing {
            let _e513 = layer_5;
            layer_5 = (_e513 + 1i);
        }
    }
    let _e515 = slope_2;
    return (_e515 * 0.5f);
}

fn applyWeather_u0028_vf3_u003b_f1_u003b_f1_u003b_f1_u003b_vf3_u003b_vf3_u003b(base_7: ptr<function, vec3<f32>>, metallic_4: ptr<function, f32>, roughness_9: ptr<function, f32>, ao_2: ptr<function, f32>, n_19: ptr<function, vec3<f32>>, geometric: ptr<function, vec3<f32>>) {
    var boxes: f32;
    var param_256: vec3<f32>;
    var cover_3: f32;
    var param_257: vec3<f32>;
    var param_258: vec3<f32>;
    var param_259: i32;
    var wet: f32;
    var snow: f32;
    var param_260: vec3<f32>;
    var param_261: vec3<f32>;
    var param_262: i32;
    var puddles: f32;
    var rings: f32;
    var up_1: f32;
    var xz_1: vec2<f32>;
    var pattern: f32;
    var param_263: vec2<f32>;
    var param_264: vec2<f32>;
    var param_265: vec2<f32>;
    var w_2: f32;
    var water: f32;
    var slope_3: vec2<f32>;
    var local_51: vec2<f32>;
    var param_266: vec2<f32>;
    var param_267: f32;
    var level_3: f32;
    var track_1: vec3<f32>;
    var local_52: vec3<f32>;
    var param_268: vec3<f32>;
    var thickness_1: f32;
    var lying: f32;
    var param_269: vec2<f32>;

    let _e464 = world_1;
    param_256 = _e464;
    let _e465 = shelterCover_u0028_vf3_u003b((&param_256));
    boxes = _e465;
    let _e466 = boxes;
    let _e467 = world_1;
    param_257 = _e467;
    let _e468 = (*geometric);
    param_258 = _e468;
    param_259 = 0i;
    let _e469 = mapCover_u0028_vf3_u003b_vf3_u003b_i1_u003b((&param_257), (&param_258), (&param_259));
    cover_3 = max(_e466, _e469);
    let _e474 = unnamed_1.weatherData[0i][0u];
    let _e478 = unnamed_1.weatherData[1i][0u];
    let _e479 = cover_3;
    wet = mix(_e474, _e478, _e479);
    snow = 0f;
    let _e484 = unnamed_1.weatherData[0i][2u];
    let _e488 = unnamed_1.weatherData[1i][1u];
    if ((_e484 + _e488) > 0f) {
        let _e494 = unnamed_1.weatherData[0i][2u];
        let _e498 = unnamed_1.weatherData[1i][1u];
        let _e499 = boxes;
        let _e500 = world_1;
        param_260 = _e500;
        let _e501 = (*geometric);
        param_261 = _e501;
        param_262 = 1i;
        let _e502 = mapCover_u0028_vf3_u003b_vf3_u003b_i1_u003b((&param_260), (&param_261), (&param_262));
        snow = mix(_e494, _e498, max(_e499, _e502));
    }
    let _e508 = unnamed_1.weatherData[0i][1u];
    let _e509 = cover_3;
    puddles = (_e508 * (1f - _e509));
    let _e515 = unnamed_1.weatherData[20i][3u];
    let _e516 = cover_3;
    rings = (_e515 * (1f - _e516));
    let _e520 = (*geometric)[1u];
    up_1 = clamp(_e520, 0f, 1f);
    let _e522 = world_1;
    let _e527 = unnamed_1.weatherData[2i][3u];
    xz_1 = (_e522.xz / vec2(max(_e527, 0.001f)));
    let _e531 = xz_1;
    param_263 = _e531;
    let _e532 = noise2_u0028_vf2_u003b((&param_263));
    let _e534 = xz_1;
    param_264 = ((_e534 * 2.7f) + vec2(3.1f));
    let _e538 = noise2_u0028_vf2_u003b((&param_264));
    let _e541 = xz_1;
    param_265 = ((_e541 * 7.3f) + vec2(1.7f));
    let _e545 = noise2_u0028_vf2_u003b((&param_265));
    pattern = (((0.62f * _e532) + (0.26f * _e538)) + (0.12f * _e545));
    let _e548 = wet;
    if (_e548 > 0f) {
        let _e550 = wet;
        let _e551 = up_1;
        let _e555 = pattern;
        w_2 = ((_e550 * (0.45f + (0.55f * _e551))) * (0.85f + (0.3f * _e555)));
        let _e559 = w_2;
        w_2 = clamp(_e559, 0f, 1f);
        let _e561 = w_2;
        let _e563 = (*metallic_4);
        let _e567 = (*base_7);
        (*base_7) = (_e567 * (1f - ((0.5f * _e561) * (1f - _e563))));
        let _e569 = (*roughness_9);
        let _e570 = (*roughness_9);
        let _e572 = w_2;
        (*roughness_9) = mix(_e569, min(_e570, 0.12f), _e572);
    }
    let _e574 = puddles;
    let _e576 = up_1;
    if ((_e574 > 0f) && (_e576 > 0.9f)) {
        let _e579 = puddles;
        let _e582 = puddles;
        let _e585 = pattern;
        let _e588 = up_1;
        water = (smoothstep(((1f - _e579) - 0.04f), ((1f - _e582) + 0.04f), (1f - _e585)) * smoothstep(0.9f, 0.97f, _e588));
        let _e591 = water;
        let _e593 = (*metallic_4);
        let _e597 = (*base_7);
        (*base_7) = (_e597 * (1f - ((0.35f * _e591) * (1f - _e593))));
        let _e599 = (*metallic_4);
        let _e600 = water;
        (*metallic_4) = mix(_e599, 0f, _e600);
        let _e602 = (*roughness_9);
        let _e603 = water;
        (*roughness_9) = mix(_e602, 0.02f, _e603);
        let _e605 = (*ao_2);
        let _e606 = water;
        (*ao_2) = mix(_e605, 1f, _e606);
        let _e608 = rings;
        if (_e608 > 0f) {
            let _e610 = rings;
            let _e611 = world_1;
            param_266 = _e611.xz;
            let _e615 = unnamed.camera[3u];
            param_267 = _e615;
            let _e616 = ripples_u0028_vf2_u003b_f1_u003b((&param_266), (&param_267));
            local_51 = (_e616 * _e610);
        } else {
            local_51 = vec2<f32>(0f, 0f);
        }
        let _e618 = local_51;
        slope_3 = _e618;
        let _e619 = (*n_19);
        let _e621 = slope_3[0u];
        let _e624 = slope_3[1u];
        let _e628 = water;
        (*n_19) = normalize(mix(_e619, normalize(vec3<f32>(-(_e621), 1f, -(_e624))), vec3(_e628)));
    }
    let _e632 = snow;
    if (_e632 > 0f) {
        let _e634 = up_1;
        level_3 = smoothstep(0.35f, 0.8f, _e634);
        let _e639 = unnamed_1.snowTracks[1i][3u];
        if (_e639 > 0.5f) {
            let _e641 = world_1;
            param_268 = _e641;
            let _e642 = snowTrack_u0028_vf3_u003b((&param_268));
            local_52 = _e642;
        } else {
            local_52 = vec3<f32>(0f, 0f, 0f);
        }
        let _e643 = local_52;
        track_1 = _e643;
        let _e644 = snow;
        let _e648 = unnamed_1.snowTracks[1i][2u];
        thickness_1 = (_e644 * _e648);
        let _e651 = track_1[2u];
        let _e654 = snow;
        snow = (_e654 * (1f - smoothstep(0.75f, 1f, _e651)));
        let _e656 = level_3;
        let _e657 = snow;
        let _e660 = snow;
        let _e663 = pattern;
        let _e666 = world_1;
        param_269 = (_e666.xz * 9.1f);
        let _e669 = noise2_u0028_vf2_u003b((&param_269));
        lying = (_e656 * smoothstep(((1f - _e657) - 0.1f), ((1f - _e660) + 0.1f), ((1f - (0.5f * _e663)) - (0.5f * _e669))));
        let _e674 = lying;
        snowCover = _e674;
        let _e675 = (*base_7);
        let _e677 = track_1[2u];
        let _e681 = lying;
        (*base_7) = mix(_e675, (vec3<f32>(0.88f, 0.9f, 0.93f) * (1f - (0.2f * _e677))), vec3(_e681));
        let _e684 = (*metallic_4);
        let _e685 = lying;
        (*metallic_4) = mix(_e684, 0f, _e685);
        let _e687 = (*roughness_9);
        let _e688 = lying;
        (*roughness_9) = mix(_e687, 0.7f, _e688);
        let _e690 = (*ao_2);
        let _e691 = lying;
        let _e694 = track_1[2u];
        let _e696 = level_3;
        (*ao_2) = (mix(_e690, 1f, _e691) * (1f - ((0.45f * _e694) * _e696)));
        let _e700 = (*n_19);
        let _e701 = (*geometric);
        let _e702 = lying;
        let _e705 = level_3;
        let _e706 = thickness_1;
        let _e709 = track_1[0u];
        let _e711 = track_1[1u];
        (*n_19) = normalize((mix(_e700, _e701, vec3(_e702)) + (vec3<f32>(_e709, 0f, _e711) * (_e705 * _e706))));
    }
    return;
}

fn strandAxis_u0028_vf3_u003b_vf3_u003b(dpdx_4: ptr<function, vec3<f32>>, dpdy_4: ptr<function, vec3<f32>>) -> vec3<f32> {
    var uvX: vec2<f32>;
    var uvY: vec2<f32>;
    var det_1: f32;
    var param_270: vec3<f32>;
    var param_271: vec3<f32>;

    let _e433 = coord_1;
    let _e434 = dpdx(_e433);
    uvX = _e434;
    let _e435 = coord_1;
    let _e436 = dpdy(_e435);
    uvY = _e436;
    let _e438 = uvX[0u];
    let _e440 = uvY[1u];
    let _e443 = uvX[1u];
    let _e445 = uvY[0u];
    det_1 = ((_e438 * _e440) - (_e443 * _e445));
    let _e448 = (*dpdy_4);
    let _e450 = uvX[0u];
    let _e452 = (*dpdx_4);
    let _e454 = uvY[0u];
    let _e457 = det_1;
    param_270 = (((_e448 * _e450) - (_e452 * _e454)) * select(1f, -1f, (_e457 < 0f)));
    param_271 = vec3<f32>(0f, 1f, 0f);
    let _e461 = unitOr_u0028_vf3_u003b_vf3_u003b((&param_270), (&param_271));
    return _e461;
}

fn mappedNormal_u0028_vf3_u003b_vf3_u003b(n_20: ptr<function, vec3<f32>>, sampleRGB: ptr<function, vec3<f32>>) -> vec3<f32> {
    var dx_1: vec3<f32>;
    var dy: vec3<f32>;
    var uvX_1: vec2<f32>;
    var uvY_1: vec2<f32>;
    var det_2: f32;
    var du: vec3<f32>;
    var dv: vec3<f32>;
    var tangent: vec3<f32>;
    var bitangent: vec3<f32>;
    var handedness: f32;
    var local_53: vec3<f32>;
    var param_272: vec3<f32>;
    var param_273: vec3<f32>;

    let _e441 = world_1;
    let _e442 = dpdx(_e441);
    dx_1 = _e442;
    let _e443 = world_1;
    let _e444 = dpdy(_e443);
    dy = _e444;
    let _e445 = coord_1;
    let _e446 = dpdx(_e445);
    uvX_1 = _e446;
    let _e447 = coord_1;
    let _e448 = dpdy(_e447);
    uvY_1 = _e448;
    let _e450 = uvX_1[0u];
    let _e452 = uvY_1[1u];
    let _e455 = uvX_1[1u];
    let _e457 = uvY_1[0u];
    det_2 = ((_e450 * _e452) - (_e455 * _e457));
    let _e460 = det_2;
    let _e461 = det_2;
    let _e463 = uvX_1;
    let _e464 = uvX_1;
    let _e467 = uvY_1;
    let _e468 = uvY_1;
    if ((_e460 * _e461) <= ((0.0000000001f * dot(_e463, _e464)) * dot(_e467, _e468))) {
        let _e472 = (*n_20);
        return _e472;
    }
    let _e473 = dx_1;
    let _e475 = uvY_1[1u];
    let _e477 = dy;
    let _e479 = uvX_1[1u];
    let _e482 = det_2;
    du = (((_e473 * _e475) - (_e477 * _e479)) * sign(_e482));
    let _e485 = dy;
    let _e487 = uvX_1[0u];
    let _e489 = dx_1;
    let _e491 = uvY_1[0u];
    let _e494 = det_2;
    dv = (((_e485 * _e487) - (_e489 * _e491)) * sign(_e494));
    let _e497 = du;
    let _e498 = (*n_20);
    let _e499 = (*n_20);
    let _e500 = du;
    tangent = (_e497 - (_e498 * dot(_e499, _e500)));
    let _e504 = tangent;
    let _e505 = tangent;
    let _e507 = du;
    let _e508 = du;
    if (dot(_e504, _e505) <= (0.0000000001f * dot(_e507, _e508))) {
        let _e512 = (*n_20);
        return _e512;
    }
    let _e513 = tangent;
    tangent = normalize(_e513);
    let _e515 = (*n_20);
    let _e516 = tangent;
    bitangent = cross(_e515, _e516);
    let _e518 = bitangent;
    let _e519 = dv;
    handedness = dot(_e518, _e519);
    let _e521 = handedness;
    let _e522 = handedness;
    let _e524 = dv;
    let _e525 = dv;
    if ((_e521 * _e522) <= (0.0000000001f * dot(_e524, _e525))) {
        let _e529 = (*n_20);
        return _e529;
    }
    let _e530 = (*sampleRGB);
    local_53 = ((_e530 * 2f) - vec3(1f));
    let _e536 = unnamed.emissionNormal[3u];
    let _e537 = local_53;
    let _e539 = (_e537.xy * _e536);
    local_53[0u] = _e539.x;
    local_53[1u] = _e539.y;
    let _e544 = tangent;
    let _e546 = local_53[0u];
    let _e548 = bitangent;
    let _e549 = handedness;
    let _e553 = local_53[1u];
    let _e556 = (*n_20);
    let _e558 = local_53[2u];
    param_272 = (((_e544 * _e546) + ((_e548 * sign(_e549)) * _e553)) + (_e556 * _e558));
    let _e561 = (*n_20);
    param_273 = _e561;
    let _e562 = unitOr_u0028_vf3_u003b_vf3_u003b((&param_272), (&param_273));
    return _e562;
}

fn physicalColor_u0028_() -> vec4<f32> {
    var base_8: vec4<f32>;
    var emission: vec3<f32>;
    var orm: vec3<f32>;
    var n_21: vec3<f32>;
    var param_274: vec3<f32>;
    var param_275: vec3<f32>;
    var dpdx_5: vec3<f32>;
    var dpdy_5: vec3<f32>;
    var depthSlope_2: vec2<f32>;
    var tile_3: vec2<f32>;
    var edge_5: vec2<f32>;
    var uv_10: vec2<f32>;
    var colorMap: vec4<f32>;
    var param_276: vec3<f32>;
    var param_277: vec3<f32>;
    var param_278: vec3<f32>;
    var param_279: vec3<f32>;
    var strand: vec3<f32>;
    var isStrand: bool;
    var local_54: vec3<f32>;
    var param_280: vec3<f32>;
    var param_281: vec3<f32>;
    var param_282: vec3<f32>;
    var param_283: vec3<f32>;
    var scatter_2: vec3<f32>;
    var metallic_5: f32;
    var roughness_10: f32;
    var ao_3: f32;
    var thin: vec3<f32>;
    var weather: bool;
    var b_6: vec3<f32>;
    var param_284: vec3<f32>;
    var param_285: vec3<f32>;
    var param_286: vec3<f32>;
    var param_287: f32;
    var param_288: f32;
    var param_289: f32;
    var param_290: vec3<f32>;
    var param_291: vec3<f32>;
    var shadedBase: vec3<f32>;
    var isSoft: bool;
    var smoothNormal_1: vec3<f32>;
    var param_292: vec3<f32>;
    var param_293: vec3<f32>;
    var translucent: bool;
    var farBase: vec3<f32>;
    var v_12: vec3<f32>;
    var param_294: vec3<f32>;
    var param_295: vec3<f32>;
    var l_8: vec3<f32>;
    var param_296: vec3<f32>;
    var param_297: vec3<f32>;
    var local_55: vec3<f32>;
    var param_298: vec3<f32>;
    var param_299: vec3<f32>;
    var param_300: vec3<f32>;
    var param_301: vec3<f32>;
    var shadow_3: f32;
    var direct_1: vec3<f32>;
    var param_302: vec3<f32>;
    var param_303: vec3<f32>;
    var local_56: f32;
    var param_304: vec3<f32>;
    var param_305: vec3<f32>;
    var param_306: vec3<f32>;
    var param_307: vec2<f32>;
    var param_308: f32;
    var param_309: vec3<f32>;
    var param_310: f32;
    var param_311: f32;
    var param_312: vec3<f32>;
    var param_313: vec3<f32>;
    var param_314: vec3<f32>;
    var param_315: f32;
    var param_316: vec3<f32>;
    var param_317: f32;
    var param_318: f32;
    var param_319: vec3<f32>;
    var param_320: vec3<f32>;
    var param_321: vec3<f32>;
    var param_322: vec3<f32>;
    var param_323: vec3<f32>;
    var param_324: f32;
    var param_325: vec3<f32>;
    var param_326: vec3<f32>;
    var param_327: f32;
    var param_328: f32;
    var param_329: f32;
    var param_330: vec3<f32>;
    var param_331: vec3<f32>;
    var param_332: vec3<f32>;
    var first_4: i32;
    var count_6: i32;
    var clustered: bool;
    var grid_3: vec4<f32>;
    var slices: vec4<f32>;
    var ndc_7: vec2<f32>;
    var tile_4: vec2<i32>;
    var range_3: f32;
    var slice: i32;
    var local_57: i32;
    var cluster: i32;
    var ranges: vec4<f32>;
    var param_333: i32;
    var entry: vec2<f32>;
    var local_58: vec2<f32>;
    var k_5: i32;
    var item: i32;
    var i_10: i32;
    var param_334: i32;
    var offset_14: i32;
    var source: vec4<f32>;
    var param_335: i32;
    var intensity_1: vec4<f32>;
    var param_336: i32;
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
    var param_337: i32;
    var param_338: i32;
    var param_339: i32;
    var litThrough: bool;
    var ratio: f32;
    var cutoff: f32;
    var attenuation: f32;
    var cone: vec4<f32>;
    var param_340: i32;
    var settings_1: vec4<f32>;
    var param_341: i32;
    var shadowSpread_1: f32;
    var angle_1: f32;
    var seen_1: f32;
    var param_342: f32;
    var param_343: bool;
    var param_344: vec3<f32>;
    var param_345: vec3<f32>;
    var param_346: f32;
    var param_347: f32;
    var local_59: f32;
    var param_348: i32;
    var param_349: i32;
    var param_350: vec3<f32>;
    var lampHighlight: vec3<f32>;
    var areaArriving: vec3<f32>;
    var param_351: vec3<f32>;
    var param_352: vec3<f32>;
    var param_353: vec3<f32>;
    var solidAngle_1: f32;
    var areaUpright: f32;
    var areaRisen: f32;
    var param_354: f32;
    var param_355: f32;
    var param_356: vec3<f32>;
    var param_357: f32;
    var param_358: f32;
    var param_359: f32;
    var param_360: vec3<f32>;
    var param_361: vec3<f32>;
    var param_362: vec3<f32>;
    var param_363: vec3<f32>;
    var param_364: vec3<f32>;
    var param_365: vec3<f32>;
    var param_366: f32;
    var areaLeaning: vec3<f32>;
    var areaTilt: f32;
    var reflected: vec3<f32>;
    var param_367: vec3<f32>;
    var param_368: f32;
    var param_369: f32;
    var param_370: vec3<f32>;
    var param_371: vec3<f32>;
    var param_372: vec3<f32>;
    var param_373: f32;
    var param_374: vec3<f32>;
    var param_375: f32;
    var param_376: f32;
    var param_377: vec3<f32>;
    var param_378: vec3<f32>;
    var param_379: vec3<f32>;
    var param_380: vec3<f32>;
    var param_381: vec3<f32>;
    var param_382: f32;
    var param_383: vec3<f32>;
    var param_384: vec3<f32>;
    var param_385: f32;
    var param_386: f32;
    var param_387: f32;
    var param_388: vec3<f32>;
    var param_389: vec3<f32>;
    var param_390: vec3<f32>;
    var ambient_1: vec3<f32>;
    var local_60: f32;
    var reflection_2: vec3<f32>;
    var param_391: vec3<f32>;
    var param_392: f32;
    var param_393: f32;
    var param_394: f32;
    var param_395: vec3<f32>;
    var param_396: vec3<f32>;
    var param_397: vec3<f32>;
    var behind_1: vec3<f32>;
    var mirrored: vec3<f32>;
    var param_398: vec3<f32>;
    var param_399: f32;
    var param_400: f32;
    var param_401: f32;
    var param_402: vec3<f32>;
    var param_403: vec3<f32>;
    var param_404: vec3<f32>;
    var flash_1: vec3<f32>;
    var param_405: vec3<f32>;
    var param_406: f32;
    var param_407: f32;
    var param_408: vec3<f32>;
    var view_1: i32;
    var param_409: i32;
    var param_410: vec3<f32>;
    var param_411: vec3<f32>;
    var param_412: f32;
    var param_413: vec3<f32>;
    var param_414: vec3<f32>;
    var param_415: vec3<f32>;
    var param_416: f32;
    var radiance: vec3<f32>;
    var param_417: vec3<f32>;
    var param_418: vec3<f32>;
    var phi_8891_: bool;
    var phi_8947_: bool;
    var phi_9052_: bool;
    var phi_9060_: bool;
    var phi_9072_: bool;
    var phi_9087_: bool;
    var phi_9574_: bool;

    let _e660 = unnamed.baseFactor;
    let _e661 = albedo_1;
    base_8 = (_e660 * _e661);
    let _e664 = unnamed.emissionNormal;
    emission = _e664.xyz;
    orm = vec3<f32>(1f, 1f, 1f);
    let _e666 = surfaceNormal_1;
    param_274 = _e666;
    param_275 = vec3<f32>(0f, 1f, 0f);
    let _e667 = unitOr_u0028_vf3_u003b_vf3_u003b((&param_274), (&param_275));
    n_21 = _e667;
    let _e668 = world_1;
    let _e669 = dpdx(_e668);
    dpdx_5 = _e669;
    let _e670 = world_1;
    let _e671 = dpdy(_e670);
    dpdy_5 = _e671;
    let _e673 = gl_FragCoord_1[2u];
    let _e674 = dpdx(_e673);
    let _e676 = gl_FragCoord_1[2u];
    let _e677 = dpdy(_e676);
    depthSlope_2 = vec2<f32>(_e674, _e677);
    let _e680 = metalRoughOcclusion[3u];
    if (_e680 > 0.5f) {
        let _e682 = mapRegion;
        tile_3 = (_e682.zw * 0.5f);
        let _e685 = textureDimensions(atlasTexture, 0i);
        edge_5 = (vec2(0.5f) / vec2<f32>(vec2<i32>(_e685)));
        let _e690 = mapRegion;
        let _e692 = coord_1;
        let _e693 = tile_3;
        let _e695 = edge_5;
        let _e696 = edge_5;
        let _e697 = tile_3;
        let _e698 = edge_5;
        uv_10 = (_e690.xy + clamp((_e692 * _e693), _e695, max(_e696, (_e697 - _e698))));
        let _e703 = uv_10;
        let _e704 = textureSample(atlasTexture, atlasSampler, _e703);
        colorMap = _e704;
        let _e705 = colorMap;
        param_276 = _e705.xyz;
        let _e707 = srgbToLinear_u0028_vf3_u003b((&param_276));
        let _e709 = colorMap[3u];
        let _e714 = base_8;
        base_8 = (_e714 * vec4<f32>(_e707.x, _e707.y, _e707.z, _e709));
        let _e716 = uv_10;
        let _e718 = tile_3[0u];
        let _e721 = textureSample(atlasTexture, atlasSampler, (_e716 + vec2<f32>(_e718, 0f)));
        let _e722 = n_21;
        param_277 = _e722;
        param_278 = _e721.xyz;
        let _e724 = mappedNormal_u0028_vf3_u003b_vf3_u003b((&param_277), (&param_278));
        n_21 = _e724;
        let _e725 = uv_10;
        let _e727 = tile_3[1u];
        let _e730 = textureSample(atlasTexture, atlasSampler, (_e725 + vec2<f32>(0f, _e727)));
        orm = _e730.xyz;
        let _e732 = uv_10;
        let _e733 = tile_3;
        let _e735 = textureSample(atlasTexture, atlasSampler, (_e732 + _e733));
        param_279 = _e735.xyz;
        let _e737 = srgbToLinear_u0028_vf3_u003b((&param_279));
        let _e738 = emission;
        emission = (_e738 * _e737);
    }
    strand = vec3<f32>(0f, 0f, 0f);
    let _e742 = unnamed.drawFiber[3u];
    isStrand = (_e742 > 0.5f);
    if NO_FIBER {
        isStrand = false;
    }
    let _e744 = isStrand;
    if _e744 {
        let _e747 = unnamed.drawFiber[3u];
        if (_e747 > 1.5f) {
            let _e749 = surfaceNormal_1;
            param_280 = _e749;
            param_281 = vec3<f32>(0f, 1f, 0f);
            let _e750 = unitOr_u0028_vf3_u003b_vf3_u003b((&param_280), (&param_281));
            local_54 = _e750;
        } else {
            let _e751 = dpdx_5;
            param_282 = _e751;
            let _e752 = dpdy_5;
            param_283 = _e752;
            let _e753 = strandAxis_u0028_vf3_u003b_vf3_u003b((&param_282), (&param_283));
            local_54 = _e753;
        }
        let _e754 = local_54;
        strand = _e754;
    }
    let _e756 = unnamed.drawScatter;
    scatter_2 = _e756.xyz;
    let _e759 = metalRoughOcclusion[0u];
    let _e761 = orm[2u];
    metallic_5 = clamp((_e759 * _e761), 0f, 1f);
    let _e765 = metalRoughOcclusion[1u];
    let _e767 = orm[1u];
    roughness_10 = clamp((_e765 * _e767), 0.045f, 1f);
    let _e771 = orm[0u];
    let _e773 = metalRoughOcclusion[2u];
    ao_3 = mix(1f, _e771, _e773);
    let _e776 = unnamed.drawThin;
    thin = _e776.xyz;
    let _e781 = unnamed_1.weatherData[1i][3u];
    let _e782 = (_e781 > 0f);
    phi_8891_ = _e782;
    if !(_e782) {
        let _e786 = unnamed_1.weatherData[0i];
        let _e789 = unnamed_1.weatherData[0i];
        let _e794 = unnamed_1.weatherData[1i][0u];
        let _e799 = unnamed_1.weatherData[1i][1u];
        phi_8891_ = (((dot(_e786, _e789) + _e794) + _e799) > 0f);
    }
    let _e803 = phi_8891_;
    weather = _e803;
    if NO_WEATHER {
        weather = false;
    }
    let _e804 = weather;
    if _e804 {
        let _e805 = base_8;
        b_6 = _e805.xyz;
        let _e807 = surfaceNormal_1;
        param_284 = _e807;
        param_285 = vec3<f32>(0f, 1f, 0f);
        let _e808 = unitOr_u0028_vf3_u003b_vf3_u003b((&param_284), (&param_285));
        let _e809 = b_6;
        param_286 = _e809;
        let _e810 = metallic_5;
        param_287 = _e810;
        let _e811 = roughness_10;
        param_288 = _e811;
        let _e812 = ao_3;
        param_289 = _e812;
        let _e813 = n_21;
        param_290 = _e813;
        param_291 = _e808;
        applyWeather_u0028_vf3_u003b_f1_u003b_f1_u003b_f1_u003b_vf3_u003b_vf3_u003b((&param_286), (&param_287), (&param_288), (&param_289), (&param_290), (&param_291));
        let _e814 = param_286;
        b_6 = _e814;
        let _e815 = param_287;
        metallic_5 = _e815;
        let _e816 = param_288;
        roughness_10 = _e816;
        let _e817 = param_289;
        ao_3 = _e817;
        let _e818 = param_290;
        n_21 = _e818;
        let _e819 = b_6;
        base_8[0u] = _e819.x;
        base_8[1u] = _e819.y;
        base_8[2u] = _e819.z;
    }
    let _e826 = base_8;
    shadedBase = _e826.xyz;
    let _e828 = metallic_5;
    let _e830 = snowCover;
    let _e833 = scatter_2;
    scatter_2 = (_e833 * ((1f - _e828) * (1f - _e830)));
    let _e837 = unnamed.drawScatter[3u];
    let _e838 = (_e837 > 0f);
    phi_8947_ = _e838;
    if _e838 {
        let _e839 = scatter_2;
        phi_8947_ = any((_e839 > vec3<f32>(0f, 0f, 0f)));
    }
    let _e843 = phi_8947_;
    isSoft = _e843;
    if NO_SCATTER {
        isSoft = false;
    }
    let _e844 = surfaceNormal_1;
    param_292 = _e844;
    let _e845 = n_21;
    param_293 = _e845;
    let _e846 = unitOr_u0028_vf3_u003b_vf3_u003b((&param_292), (&param_293));
    smoothNormal_1 = _e846;
    let _e847 = snowCover;
    if (_e847 > 0.5f) {
        isStrand = false;
    }
    let _e849 = isSoft;
    if _e849 {
        let _e852 = unnamed.drawScatter[3u];
        lightDepth = _e852;
        let _e853 = smoothNormal_1;
        let _e856 = unnamed.drawScatter[3u];
        shadowOffset = (_e853 * _e856);
    }
    let _e858 = isStrand;
    if _e858 {
        isSoft = false;
        let _e861 = unnamed.drawFiber[2u];
        lightDepth = _e861;
        shadowOffset = vec3<f32>(0f, 0f, 0f);
        dpdy_5 = vec3<f32>(0f, 0f, 0f);
        dpdx_5 = vec3<f32>(0f, 0f, 0f);
    }
    let _e862 = metallic_5;
    let _e864 = snowCover;
    let _e867 = thin;
    thin = (_e867 * ((1f - _e862) * (1f - _e864)));
    let _e869 = thin;
    translucent = any((_e869 > vec3<f32>(0f, 0f, 0f)));
    let _e872 = shadedBase;
    let _e873 = thin;
    let _e878 = shadedBase;
    shadedBase = (_e878 / max(vec3<f32>(1f, 1f, 1f), (_e872 * (vec3(1f) + _e873))));
    let _e880 = shadedBase;
    let _e881 = thin;
    farBase = (_e880 * _e881);
    let _e884 = unnamed.camera;
    let _e886 = world_1;
    param_294 = (_e884.xyz - _e886);
    let _e888 = n_21;
    param_295 = _e888;
    let _e889 = unitOr_u0028_vf3_u003b_vf3_u003b((&param_294), (&param_295));
    v_12 = _e889;
    let _e891 = unnamed.sun;
    param_296 = _e891.xyz;
    param_297 = vec3<f32>(0f, 0f, 0f);
    let _e893 = unitOr_u0028_vf3_u003b_vf3_u003b((&param_296), (&param_297));
    l_8 = _e893;
    let _e894 = isStrand;
    if _e894 {
        let _e897 = unnamed.drawFiber[3u];
        if (_e897 > 1.5f) {
            let _e899 = strand;
            let _e900 = v_12;
            param_298 = (_e899 + (_e900 * 0.5f));
            let _e903 = strand;
            param_299 = _e903;
            let _e904 = unitOr_u0028_vf3_u003b_vf3_u003b((&param_298), (&param_299));
            local_55 = _e904;
        } else {
            let _e905 = v_12;
            let _e906 = strand;
            let _e907 = v_12;
            let _e908 = strand;
            param_300 = (_e905 - (_e906 * dot(_e907, _e908)));
            let _e912 = n_21;
            param_301 = _e912;
            let _e913 = unitOr_u0028_vf3_u003b_vf3_u003b((&param_300), (&param_301));
            local_55 = _e913;
        }
        let _e914 = local_55;
        n_21 = _e914;
    }
    shadow_3 = 1f;
    direct_1 = vec3<f32>(0f, 0f, 0f);
    phi_9052_ = NO_CASCADES;
    if !(NO_CASCADES) {
        let _e918 = unnamed_1.cascadeView[3u];
        phi_9052_ = (_e918 < 0.5f);
    }
    let _e921 = phi_9052_;
    phi_9060_ = _e921;
    if !(_e921) {
        let _e923 = n_21;
        let _e924 = l_8;
        phi_9060_ = (dot(_e923, _e924) > 0f);
    }
    let _e928 = phi_9060_;
    let _e929 = translucent;
    let _e931 = isSoft;
    let _e933 = isStrand;
    let _e934 = (((_e928 || _e929) || _e931) || _e933);
    phi_9072_ = _e934;
    if !(_e934) {
        let _e936 = debugView_u0028_();
        phi_9072_ = (_e936 == 9i);
    }
    let _e939 = phi_9072_;
    if _e939 {
        let _e940 = surfaceNormal_1;
        param_302 = _e940;
        let _e941 = n_21;
        param_303 = _e941;
        let _e942 = unitOr_u0028_vf3_u003b_vf3_u003b((&param_302), (&param_303));
        let _e943 = translucent;
        phi_9087_ = _e943;
        if _e943 {
            let _e944 = n_21;
            let _e945 = l_8;
            phi_9087_ = (dot(_e944, _e945) < 0f);
        }
        let _e949 = phi_9087_;
        if _e949 {
            let _e952 = unnamed.drawThin[3u];
            local_56 = _e952;
        } else {
            local_56 = 0f;
        }
        param_304 = _e942;
        let _e953 = dpdx_5;
        param_305 = _e953;
        let _e954 = dpdy_5;
        param_306 = _e954;
        let _e955 = depthSlope_2;
        param_307 = _e955;
        let _e956 = local_56;
        param_308 = _e956;
        let _e957 = sunVisibility_u0028_vf3_u003b_vf3_u003b_vf3_u003b_vf2_u003b_f1_u003b((&param_304), (&param_305), (&param_306), (&param_307), (&param_308));
        shadow_3 = _e957;
        let _e958 = shadow_3;
        if (_e958 > 0f) {
            let _e960 = isStrand;
            if _e960 {
                let _e961 = shadedBase;
                param_309 = _e961;
                let _e962 = roughness_10;
                param_310 = _e962;
                param_311 = 1f;
                let _e963 = strand;
                param_312 = _e963;
                let _e964 = v_12;
                param_313 = _e964;
                let _e965 = l_8;
                param_314 = _e965;
                let _e966 = shadow_3;
                param_315 = _e966;
                let _e967 = strandLight_u0028_vf3_u003b_f1_u003b_f1_u003b_vf3_u003b_vf3_u003b_vf3_u003b_f1_u003b((&param_309), (&param_310), (&param_311), (&param_312), (&param_313), (&param_314), (&param_315));
                direct_1 = _e967;
            } else {
                let _e968 = isSoft;
                if _e968 {
                    let _e969 = shadedBase;
                    param_316 = _e969;
                    let _e970 = roughness_10;
                    param_317 = _e970;
                    param_318 = 1f;
                    let _e971 = scatter_2;
                    param_319 = _e971;
                    let _e972 = n_21;
                    param_320 = _e972;
                    let _e973 = smoothNormal_1;
                    param_321 = _e973;
                    let _e974 = v_12;
                    param_322 = _e974;
                    let _e975 = l_8;
                    param_323 = _e975;
                    let _e976 = skinLight_u0028_vf3_u003b_f1_u003b_f1_u003b_vf3_u003b_vf3_u003b_vf3_u003b_vf3_u003b_vf3_u003b((&param_316), (&param_317), (&param_318), (&param_319), (&param_320), (&param_321), (&param_322), (&param_323));
                    let _e977 = shadow_3;
                    param_324 = _e977;
                    let _e978 = scatter_2;
                    param_325 = _e978;
                    let _e979 = skinShadow_u0028_f1_u003b_vf3_u003b((&param_324), (&param_325));
                    let _e980 = shadow_3;
                    direct_1 = (_e976 * (_e979 / vec3(_e980)));
                } else {
                    let _e984 = shadedBase;
                    param_326 = _e984;
                    let _e985 = metallic_5;
                    param_327 = _e985;
                    let _e986 = roughness_10;
                    param_328 = _e986;
                    param_329 = 1f;
                    let _e987 = n_21;
                    param_330 = _e987;
                    let _e988 = v_12;
                    param_331 = _e988;
                    let _e989 = l_8;
                    param_332 = _e989;
                    let _e990 = directBrdf_u0028_vf3_u003b_f1_u003b_f1_u003b_f1_u003b_vf3_u003b_vf3_u003b_vf3_u003b((&param_326), (&param_327), (&param_328), (&param_329), (&param_330), (&param_331), (&param_332));
                    direct_1 = _e990;
                }
            }
            let _e991 = translucent;
            if _e991 {
                let _e992 = farBase;
                let _e993 = n_21;
                let _e994 = l_8;
                let _e1000 = direct_1;
                direct_1 = (_e1000 + (_e992 * (0.96f * max(-(dot(_e993, _e994)), 0f))));
            }
            let _e1004 = unnamed_1.skyLight[0i];
            let _e1006 = shadow_3;
            let _e1008 = direct_1;
            direct_1 = (_e1008 * (_e1004.xyz * _e1006));
        }
    }
    first_4 = 0i;
    count_6 = 0i;
    let _e1013 = unnamed_1.localLights[0i][0u];
    clustered = (_e1013 > 0.5f);
    if NO_LOCAL_LIGHTS {
        clustered = false;
    }
    let _e1015 = clustered;
    if _e1015 {
        let _e1018 = unnamed_1.localLights[1i];
        grid_3 = _e1018;
        let _e1021 = unnamed_1.localLights[2i];
        slices = _e1021;
        let _e1022 = screenPosition;
        let _e1025 = screenPosition[2u];
        ndc_7 = (_e1022.xy / vec2(_e1025));
        let _e1028 = ndc_7;
        let _e1032 = grid_3;
        let _e1036 = grid_3;
        tile_4 = vec2<i32>(clamp(floor((((_e1028 * 0.5f) + vec2(0.5f)) * _e1032.xy)), vec2<f32>(0f, 0f), (_e1036.xy - vec2(1f))));
        let _e1042 = world_1;
        let _e1044 = unnamed.camera;
        range_3 = length((_e1042 - _e1044.xyz));
        let _e1048 = range_3;
        let _e1050 = slices[0u];
        if (_e1048 <= _e1050) {
            local_57 = 0i;
        } else {
            let _e1052 = range_3;
            let _e1054 = slices[0u];
            let _e1058 = slices[1u];
            local_57 = i32(floor((log((_e1052 / _e1054)) * _e1058)));
        }
        let _e1062 = local_57;
        slice = _e1062;
        let _e1063 = slice;
        let _e1065 = grid_3[2u];
        if (_e1063 < i32(_e1065)) {
            let _e1068 = slice;
            let _e1070 = grid_3[1u];
            let _e1074 = tile_4[1u];
            let _e1077 = grid_3[0u];
            let _e1081 = tile_4[0u];
            cluster = ((((_e1068 * i32(_e1070)) + _e1074) * i32(_e1077)) + _e1081);
            let _e1084 = grid_3[3u];
            let _e1086 = cluster;
            param_333 = (i32(_e1084) + (_e1086 / 2i));
            let _e1089 = lightTexel_u0028_i1_u003b((&param_333));
            ranges = _e1089;
            let _e1090 = cluster;
            if ((_e1090 & 1i) == 0i) {
                let _e1093 = ranges;
                local_58 = _e1093.xy;
            } else {
                let _e1095 = ranges;
                local_58 = _e1095.zw;
            }
            let _e1097 = local_58;
            entry = _e1097;
            let _e1099 = entry[0u];
            first_4 = i32(_e1099);
            let _e1102 = entry[1u];
            count_6 = i32(_e1102);
        }
    }
    k_5 = 0i;
    loop {
        let _e1104 = k_5;
        let _e1105 = count_6;
        if (_e1104 < _e1105) {
            let _e1107 = first_4;
            let _e1108 = k_5;
            item = (_e1107 + _e1108);
            let _e1113 = unnamed_1.localLights[2i][2u];
            let _e1115 = item;
            param_334 = (i32(_e1113) + (_e1115 / 4i));
            let _e1118 = lightTexel_u0028_i1_u003b((&param_334));
            let _e1119 = item;
            let _e1120 = (_e1119 & 3i);
            i_10 = i32(select(select(select(_e1118[0i], _e1118[1i], (1i == _e1120)), _e1118[2i], (2i == _e1120)), _e1118[3i], (3i == _e1120)));
            let _e1136 = i_10;
            offset_14 = (4i * _e1136);
            let _e1138 = offset_14;
            param_335 = _e1138;
            let _e1139 = lightTexel_u0028_i1_u003b((&param_335));
            source = _e1139;
            let _e1140 = offset_14;
            param_336 = (_e1140 + 1i);
            let _e1142 = lightTexel_u0028_i1_u003b((&param_336));
            intensity_1 = _e1142;
            let _e1143 = intensity_1;
            if !(any((_e1143.xyz > vec3<f32>(0f, 0f, 0f)))) {
                continue;
            }
            let _e1148 = source;
            let _e1150 = world_1;
            delta_1 = (_e1148.xyz - _e1150);
            let _e1152 = delta_1;
            let _e1153 = delta_1;
            d2_ = dot(_e1152, _e1153);
            let _e1156 = source[3u];
            let _e1158 = source[3u];
            r2_ = (_e1156 * _e1158);
            let _e1160 = d2_;
            let _e1162 = d2_;
            let _e1163 = r2_;
            if ((_e1160 <= 0.00000000000000000001f) || (_e1162 >= _e1163)) {
                continue;
            }
            let _e1166 = delta_1;
            let _e1167 = d2_;
            toward = (_e1166 * inverseSqrt(_e1167));
            let _e1171 = intensity_1[3u];
            spot_1 = (_e1171 > 0.5f);
            isArea = false;
            lampMore = vec4<f32>(0f, 0f, 0f, 0f);
            areaSide_2 = vec4<f32>(0f, 0f, 0f, 0f);
            areaRise_2 = vec4<f32>(0f, 0f, 0f, 0f);
            let _e1174 = intensity_1[3u];
            if (abs((_e1174 - 0.5f)) > 1f) {
                let _e1181 = unnamed_1.localLights[1i][3u];
                let _e1183 = i_10;
                let _e1187 = unnamed_1.localLights[0i][0u];
                moreAt = (i32(_e1181) + (3i * (_e1183 - i32(_e1187))));
                let _e1192 = moreAt;
                param_337 = _e1192;
                let _e1193 = lightTexel_u0028_i1_u003b((&param_337));
                lampMore = _e1193;
                let _e1195 = lampMore[0u];
                let _e1199 = unnamed.drawLayers[0u];
                if ((i32(_e1195) & i32(_e1199)) == 0i) {
                    continue;
                }
                let _e1204 = lampMore[2u];
                isArea = (_e1204 > 0f);
                let _e1206 = isArea;
                if _e1206 {
                    spot_1 = false;
                    let _e1207 = moreAt;
                    param_338 = (_e1207 + 1i);
                    let _e1209 = lightTexel_u0028_i1_u003b((&param_338));
                    areaSide_2 = _e1209;
                    let _e1210 = moreAt;
                    param_339 = (_e1210 + 2i);
                    let _e1212 = lightTexel_u0028_i1_u003b((&param_339));
                    areaRise_2 = _e1212;
                }
            }
            let _e1213 = translucent;
            let _e1214 = isSoft;
            let _e1216 = isStrand;
            litThrough = ((_e1213 || _e1214) || _e1216);
            let _e1218 = n_21;
            let _e1219 = toward;
            let _e1222 = litThrough;
            let _e1225 = isArea;
            if (((dot(_e1218, _e1219) <= 0f) && !(_e1222)) && !(_e1225)) {
                continue;
            }
            let _e1228 = d2_;
            let _e1229 = r2_;
            ratio = (_e1228 / _e1229);
            let _e1231 = ratio;
            let _e1232 = ratio;
            cutoff = max(0f, (1f - (_e1231 * _e1232)));
            let _e1236 = cutoff;
            let _e1237 = cutoff;
            let _e1239 = d2_;
            attenuation = ((_e1236 * _e1237) / max(_e1239, 0.0001f));
            let _e1243 = lampMore[1u];
            if (_e1243 != 0f) {
                let _e1245 = d2_;
                let _e1248 = lampMore[1u];
                let _e1250 = attenuation;
                attenuation = (_e1250 * pow(max(_e1245, 0.0001f), _e1248));
            }
            let _e1252 = offset_14;
            param_340 = (_e1252 + 2i);
            let _e1254 = lightTexel_u0028_i1_u003b((&param_340));
            cone = _e1254;
            let _e1255 = offset_14;
            param_341 = (_e1255 + 3i);
            let _e1257 = lightTexel_u0028_i1_u003b((&param_341));
            settings_1 = _e1257;
            shadowSpread_1 = 1f;
            let _e1258 = spot_1;
            if _e1258 {
                let _e1259 = cone;
                let _e1261 = toward;
                angle_1 = dot(_e1259.xyz, -(_e1261));
                let _e1264 = angle_1;
                let _e1266 = cone[3u];
                if (_e1264 <= _e1266) {
                    continue;
                }
                let _e1269 = settings_1[0u];
                let _e1271 = cone[3u];
                if (_e1269 > _e1271) {
                    let _e1274 = cone[3u];
                    let _e1276 = settings_1[0u];
                    let _e1277 = angle_1;
                    let _e1279 = attenuation;
                    attenuation = (_e1279 * smoothstep(_e1274, _e1276, _e1277));
                }
                let _e1282 = cone[3u];
                let _e1284 = cone[3u];
                let _e1290 = cone[3u];
                shadowSpread_1 = (sqrt(max(0f, (1f - (_e1282 * _e1284)))) / max(0.001f, _e1290));
                let _e1293 = shadowSpread_1;
                if (_e1293 > 1f) {
                    let _e1295 = shadowSpread_1;
                    let _e1296 = angle_1;
                    shadowSpread_1 = max(1f, (_e1295 * _e1296));
                }
            }
            seen_1 = 1f;
            let _e1300 = settings_1[1u];
            if (_e1300 > 0.5f) {
                let _e1302 = d2_;
                let _e1305 = settings_1[1u];
                param_342 = _e1305;
                let _e1306 = spot_1;
                param_343 = _e1306;
                let _e1307 = source;
                param_344 = _e1307.xyz;
                let _e1309 = toward;
                param_345 = _e1309;
                param_346 = sqrt(_e1302);
                let _e1310 = shadowSpread_1;
                param_347 = _e1310;
                let _e1311 = localVisibility_u0028_f1_u003b_b1_u003b_vf3_u003b_vf3_u003b_f1_u003b_f1_u003b((&param_342), (&param_343), (&param_344), (&param_345), (&param_346), (&param_347));
                seen_1 = _e1311;
            }
            phi_9574_ = NO_SMOKE_SHADOWS;
            if !(NO_SMOKE_SHADOWS) {
                let _e1314 = lampMore[3u];
                phi_9574_ = (_e1314 <= 0.5f);
            }
            let _e1317 = phi_9574_;
            if _e1317 {
                local_59 = 1f;
            } else {
                let _e1319 = lampMore[3u];
                let _e1322 = world_1;
                let _e1323 = smokeBall;
                let _e1327 = smokeBall[3u];
                let _e1328 = toward;
                let _e1331 = source;
                let _e1334 = i_10;
                param_348 = _e1334;
                param_349 = (i32(_e1319) - 1i);
                param_350 = (((_e1322 + _e1323.xyz) + (_e1328 * _e1327)) - _e1331.xyz);
                let _e1335 = smokeLamp_u0028_i1_u003b_i1_u003b_vf3_u003b((&param_348), (&param_349), (&param_350));
                local_59 = _e1335;
            }
            let _e1336 = local_59;
            let _e1337 = seen_1;
            seen_1 = (_e1337 * _e1336);
            let _e1339 = seen_1;
            let _e1340 = attenuation;
            attenuation = (_e1340 * _e1339);
            lampHighlight = vec3<f32>(0f, 0f, 0f);
            let _e1342 = isArea;
            if _e1342 {
                let _e1343 = cone;
                let _e1345 = toward;
                if (dot(_e1343.xyz, _e1345) >= 0f) {
                    continue;
                }
                let _e1348 = delta_1;
                param_351 = _e1348;
                let _e1349 = areaSide_2;
                param_352 = _e1349.xyz;
                let _e1351 = areaRise_2;
                param_353 = _e1351.xyz;
                let _e1353 = areaIrradiance_u0028_vf3_u003b_vf3_u003b_vf3_u003b((&param_351), (&param_352), (&param_353));
                areaArriving = _e1353;
                let _e1354 = areaArriving;
                solidAngle_1 = length(_e1354);
                let _e1356 = solidAngle_1;
                if (_e1356 <= 0.000000001f) {
                    continue;
                }
                let _e1358 = areaArriving;
                let _e1359 = solidAngle_1;
                toward = (_e1358 / vec3(_e1359));
                let _e1362 = d2_;
                let _e1364 = solidAngle_1;
                let _e1367 = lampMore[2u];
                let _e1369 = attenuation;
                attenuation = (_e1369 * ((max(_e1362, 0.0001f) * _e1364) / _e1367));
                let _e1371 = n_21;
                let _e1372 = toward;
                areaUpright = dot(_e1371, _e1372);
                let _e1374 = litThrough;
                if !(_e1374) {
                    let _e1376 = solidAngle_1;
                    let _e1378 = areaUpright;
                    param_354 = _e1378;
                    param_355 = (_e1376 / 3.1415927f);
                    let _e1379 = areaAboveHorizon_u0028_f1_u003b_f1_u003b((&param_354), (&param_355));
                    areaRisen = _e1379;
                    let _e1380 = shadedBase;
                    param_356 = _e1380;
                    let _e1381 = metallic_5;
                    param_357 = _e1381;
                    let _e1382 = roughness_10;
                    param_358 = _e1382;
                    let _e1384 = settings_1[3u];
                    param_359 = _e1384;
                    let _e1385 = n_21;
                    param_360 = _e1385;
                    let _e1386 = v_12;
                    param_361 = _e1386;
                    let _e1387 = delta_1;
                    param_362 = _e1387;
                    let _e1388 = areaSide_2;
                    param_363 = _e1388.xyz;
                    let _e1390 = areaRise_2;
                    param_364 = _e1390.xyz;
                    let _e1392 = cone;
                    param_365 = _e1392.xyz;
                    let _e1394 = solidAngle_1;
                    param_366 = _e1394;
                    let _e1395 = areaHighlight_u0028_vf3_u003b_f1_u003b_f1_u003b_f1_u003b_vf3_u003b_vf3_u003b_vf3_u003b_vf3_u003b_vf3_u003b_vf3_u003b_f1_u003b((&param_356), (&param_357), (&param_358), (&param_359), (&param_360), (&param_361), (&param_362), (&param_363), (&param_364), (&param_365), (&param_366));
                    lampHighlight = _e1395;
                    let _e1396 = toward;
                    let _e1397 = n_21;
                    let _e1398 = areaUpright;
                    areaLeaning = (_e1396 - (_e1397 * _e1398));
                    let _e1401 = areaLeaning;
                    areaTilt = length(_e1401);
                    let _e1403 = areaTilt;
                    if (_e1403 > 0.00001f) {
                        let _e1405 = n_21;
                        let _e1406 = areaRisen;
                        let _e1408 = areaLeaning;
                        let _e1409 = areaRisen;
                        let _e1410 = areaRisen;
                        let _e1415 = areaTilt;
                        toward = ((_e1405 * _e1406) + (_e1408 * (sqrt(max(0f, (1f - (_e1409 * _e1410)))) / _e1415)));
                    }
                    settings_1[3u] = 0f;
                }
            }
            let _e1420 = isStrand;
            if _e1420 {
                let _e1421 = shadedBase;
                param_367 = _e1421;
                let _e1422 = roughness_10;
                param_368 = _e1422;
                let _e1424 = settings_1[3u];
                param_369 = _e1424;
                let _e1425 = strand;
                param_370 = _e1425;
                let _e1426 = v_12;
                param_371 = _e1426;
                let _e1427 = toward;
                param_372 = _e1427;
                let _e1428 = seen_1;
                param_373 = _e1428;
                let _e1429 = strandLight_u0028_vf3_u003b_f1_u003b_f1_u003b_vf3_u003b_vf3_u003b_vf3_u003b_f1_u003b((&param_367), (&param_368), (&param_369), (&param_370), (&param_371), (&param_372), (&param_373));
                reflected = _e1429;
            } else {
                let _e1430 = isSoft;
                if _e1430 {
                    let _e1431 = shadedBase;
                    param_374 = _e1431;
                    let _e1432 = roughness_10;
                    param_375 = _e1432;
                    let _e1434 = settings_1[3u];
                    param_376 = _e1434;
                    let _e1435 = scatter_2;
                    param_377 = _e1435;
                    let _e1436 = n_21;
                    param_378 = _e1436;
                    let _e1437 = smoothNormal_1;
                    param_379 = _e1437;
                    let _e1438 = v_12;
                    param_380 = _e1438;
                    let _e1439 = toward;
                    param_381 = _e1439;
                    let _e1440 = skinLight_u0028_vf3_u003b_f1_u003b_f1_u003b_vf3_u003b_vf3_u003b_vf3_u003b_vf3_u003b_vf3_u003b((&param_374), (&param_375), (&param_376), (&param_377), (&param_378), (&param_379), (&param_380), (&param_381));
                    let _e1441 = seen_1;
                    param_382 = _e1441;
                    let _e1442 = scatter_2;
                    param_383 = _e1442;
                    let _e1443 = skinShadow_u0028_f1_u003b_vf3_u003b((&param_382), (&param_383));
                    let _e1444 = seen_1;
                    reflected = (_e1440 * (_e1443 / vec3(max(_e1444, 0.00001f))));
                } else {
                    let _e1449 = shadedBase;
                    param_384 = _e1449;
                    let _e1450 = metallic_5;
                    param_385 = _e1450;
                    let _e1451 = roughness_10;
                    param_386 = _e1451;
                    let _e1453 = settings_1[3u];
                    param_387 = _e1453;
                    let _e1454 = n_21;
                    param_388 = _e1454;
                    let _e1455 = v_12;
                    param_389 = _e1455;
                    let _e1456 = toward;
                    param_390 = _e1456;
                    let _e1457 = directBrdf_u0028_vf3_u003b_f1_u003b_f1_u003b_f1_u003b_vf3_u003b_vf3_u003b_vf3_u003b((&param_384), (&param_385), (&param_386), (&param_387), (&param_388), (&param_389), (&param_390));
                    reflected = _e1457;
                }
            }
            let _e1458 = lampHighlight;
            let _e1459 = reflected;
            reflected = (_e1459 + _e1458);
            let _e1461 = translucent;
            if _e1461 {
                let _e1462 = farBase;
                let _e1463 = n_21;
                let _e1464 = toward;
                let _e1470 = reflected;
                reflected = (_e1470 + (_e1462 * (0.96f * max(-(dot(_e1463, _e1464)), 0f))));
            }
            let _e1472 = reflected;
            let _e1473 = intensity_1;
            let _e1476 = attenuation;
            let _e1479 = direct_1;
            direct_1 = (_e1479 + ((_e1472 * _e1473.xyz) * (_e1476 / 3.1415927f)));
            continue;
        } else {
            break;
        }
        continuing {
            let _e1481 = k_5;
            k_5 = (_e1481 + 1i);
        }
    }
    let _e1483 = isStrand;
    if _e1483 {
        let _e1484 = roughness_10;
        local_60 = max(_e1484, 0.8f);
    } else {
        let _e1486 = roughness_10;
        local_60 = _e1486;
    }
    let _e1487 = shadedBase;
    param_391 = _e1487;
    let _e1488 = metallic_5;
    param_392 = _e1488;
    let _e1489 = local_60;
    param_393 = _e1489;
    let _e1490 = ao_3;
    param_394 = _e1490;
    let _e1491 = n_21;
    param_395 = _e1491;
    let _e1492 = v_12;
    param_396 = _e1492;
    let _e1493 = indirectLight_u0028_vf3_u003b_f1_u003b_f1_u003b_f1_u003b_vf3_u003b_vf3_u003b_vf3_u003b((&param_391), (&param_392), (&param_393), (&param_394), (&param_395), (&param_396), (&param_397));
    let _e1494 = param_397;
    reflection_2 = _e1494;
    ambient_1 = _e1493;
    let _e1495 = translucent;
    if _e1495 {
        let _e1496 = n_21;
        let _e1498 = farBase;
        param_398 = _e1498;
        param_399 = 0f;
        param_400 = 1f;
        let _e1499 = ao_3;
        param_401 = _e1499;
        param_402 = -(_e1496);
        let _e1500 = v_12;
        param_403 = _e1500;
        let _e1501 = indirectLight_u0028_vf3_u003b_f1_u003b_f1_u003b_f1_u003b_vf3_u003b_vf3_u003b_vf3_u003b((&param_398), (&param_399), (&param_400), (&param_401), (&param_402), (&param_403), (&param_404));
        let _e1502 = param_404;
        mirrored = _e1502;
        behind_1 = _e1501;
        let _e1503 = behind_1;
        let _e1504 = mirrored;
        let _e1506 = ambient_1;
        ambient_1 = (_e1506 + (_e1503 - _e1504));
    }
    let _e1508 = shadedBase;
    param_405 = _e1508;
    let _e1509 = metallic_5;
    param_406 = _e1509;
    let _e1510 = ao_3;
    param_407 = _e1510;
    let _e1511 = n_21;
    param_408 = _e1511;
    let _e1512 = lightningLight_u0028_vf3_u003b_f1_u003b_f1_u003b_vf3_u003b((&param_405), (&param_406), (&param_407), (&param_408));
    flash_1 = _e1512;
    let _e1513 = debugView_u0028_();
    view_1 = _e1513;
    let _e1514 = view_1;
    if (_e1514 != 0i) {
        let _e1516 = direct_1;
        let _e1517 = flash_1;
        let _e1521 = unnamed.sun[3u];
        let _e1523 = ambient_1;
        let _e1524 = reflection_2;
        let _e1528 = unnamed.sun[3u];
        let _e1530 = reflection_2;
        let _e1533 = unnamed.sun[3u];
        let _e1535 = view_1;
        param_409 = _e1535;
        let _e1536 = base_8;
        param_410 = _e1536.xyz;
        let _e1538 = n_21;
        param_411 = _e1538;
        let _e1539 = roughness_10;
        param_412 = _e1539;
        param_413 = ((_e1516 + _e1517) * _e1521);
        param_414 = ((_e1523 - _e1524) * _e1528);
        param_415 = (_e1530 * _e1533);
        let _e1540 = shadow_3;
        param_416 = _e1540;
        let _e1541 = debugPixel_u0028_i1_u003b_vf3_u003b_vf3_u003b_f1_u003b_vf3_u003b_vf3_u003b_vf3_u003b_f1_u003b((&param_409), (&param_410), (&param_411), (&param_412), (&param_413), (&param_414), (&param_415), (&param_416));
        return _e1541;
    }
    let _e1542 = flash_1;
    let _e1543 = ambient_1;
    ambient_1 = (_e1543 + _e1542);
    let _e1545 = direct_1;
    let _e1546 = ambient_1;
    let _e1548 = emission;
    param_417 = ((_e1545 + _e1546) + _e1548);
    let _e1550 = applyHaze_u0028_vf3_u003b((&param_417));
    let _e1553 = unnamed.sun[3u];
    radiance = (_e1550 * _e1553);
    let _e1556 = surfaceMode[1u];
    if (_e1556 > 0.5f) {
        let _e1558 = radiance;
        let _e1561 = clamp(_e1558, vec3(0f), vec3(65504f));
        let _e1563 = base_8[3u];
        return vec4<f32>(_e1561.x, _e1561.y, _e1561.z, _e1563);
    }
    let _e1568 = radiance;
    param_418 = _e1568;
    let _e1569 = linearToSrgb_u0028_vf3_u003b((&param_418));
    let _e1571 = base_8[3u];
    return vec4<f32>(_e1569.x, _e1569.y, _e1569.z, _e1571);
}

fn main_1() {
    var kind: f32;
    var path_1: vec3<f32>;
    var dist_1: f32;
    var ray_2: vec3<f32>;
    var light_10: f32;
    var ndc_8: vec2<f32>;
    var view_2: i32;
    var local_61: vec4<f32>;
    var param_419: vec3<f32>;
    var param_420: f32;
    var param_421: vec3<f32>;
    var param_422: vec2<f32>;
    var local_62: vec4<f32>;
    var param_423: i32;
    var param_424: vec3<f32>;
    var param_425: vec3<f32>;
    var param_426: f32;
    var param_427: vec3<f32>;
    var param_428: vec3<f32>;
    var param_429: vec3<f32>;
    var param_430: f32;
    var base_9: vec4<f32>;
    var n_22: vec3<f32>;
    var h_8: vec3<f32>;
    var rgb: vec3<f32>;
    var shadow_4: f32;
    var param_431: vec3<f32>;
    var param_432: vec3<f32>;
    var param_433: vec3<f32>;
    var param_434: vec2<f32>;
    var param_435: f32;
    var daylight: f32;
    var skyTerm: vec3<f32>;
    var param_436: vec3<f32>;
    var param_437: vec3<f32>;
    var param_438: vec3<f32>;
    var param_439: i32;
    var param_440: vec3<f32>;
    var param_441: vec3<f32>;
    var param_442: f32;
    var param_443: vec3<f32>;
    var param_444: vec3<f32>;
    var param_445: vec3<f32>;
    var param_446: f32;
    var time_1: f32;
    var plane_13: vec2<f32>;
    var detail: f32;
    var param_447: vec2<f32>;
    var mottling: f32;
    var param_448: vec2<f32>;
    var local_63: f32;
    var flashDist: f32;
    var heat: f32;
    var p_16: vec2<f32>;
    var wave_1: f32;
    var param_449: vec2<f32>;
    var swell: f32;
    var wn: vec3<f32>;
    var r_5: vec3<f32>;
    var fresnel_1: f32;
    var glint: f32;
    var c_11: vec3<f32>;
    var param_450: vec2<f32>;
    var ambient_2: vec3<f32>;
    var direct_2: vec3<f32>;
    var wet_1: f32;
    var param_451: vec2<f32>;
    var sheen: f32;
    var air_1: f32;
    var airColor_1: vec3<f32>;
    var param_452: f32;
    var param_453: f32;
    var param_454: vec3<f32>;
    var param_455: vec2<f32>;
    var phi_10060_: bool;
    var phi_10457_: bool;

    lightDepth = 0f;
    shadowOffset = vec3<f32>(0f, 0f, 0f);
    smokeBall = vec4<f32>(0f, 0f, 0f, 0f);
    snowCover = 0f;
    let _e500 = gl_FragCoord_1;
    let _e503 = unnamed.pixelToNdc;
    let _e507 = unnamed.pixelToNdc;
    let _e509 = ((_e500.xy * _e503.xy) + _e507.zw);
    let _e512 = unnamed.drawTransmission[3u];
    screenPosition = vec4<f32>(_e509.x, _e509.y, 1f, _e512);
    let _e517 = unnamed.drawMaterial;
    surfaceMode = _e517;
    let _e519 = unnamed.drawFactors;
    metalRoughOcclusion = _e519;
    let _e521 = unnamed.drawRegion;
    mapRegion = _e521;
    let _e523 = surfaceMode[0u];
    kind = _e523;
    let _e524 = kind;
    if (_e524 == 8f) {
        let _e526 = physicalColor_u0028_();
        pixel = _e526;
        let _e527 = debugView_u0028_();
        if (_e527 == 0i) {
            let _e529 = softEdge_u0028_();
            let _e531 = pixel[3u];
            pixel[3u] = (_e531 * _e529);
        }
        return;
    }
    let _e534 = world_1;
    let _e536 = unnamed.camera;
    path_1 = (_e534 - _e536.xyz);
    let _e539 = path_1;
    dist_1 = max(0.001f, length(_e539));
    let _e542 = path_1;
    let _e543 = dist_1;
    ray_2 = (_e542 / vec3(_e543));
    let _e546 = ray_2;
    let _e548 = unnamed.sun;
    light_10 = max(0f, dot(_e546, _e548.xyz));
    let _e552 = screenPosition;
    let _e555 = screenPosition[2u];
    ndc_8 = (_e552.xy / vec2(_e555));
    let _e558 = debugView_u0028_();
    view_2 = _e558;
    let _e559 = kind;
    if (_e559 == 7f) {
        let _e561 = view_2;
        if (_e561 == 0i) {
            let _e563 = ray_2;
            param_419 = _e563;
            let _e564 = light_10;
            param_420 = _e564;
            let _e565 = sky_u0028_vf3_u003b_f1_u003b((&param_419), (&param_420));
            param_421 = _e565;
            let _e566 = ndc_8;
            param_422 = _e566;
            let _e567 = grade_u0028_vf3_u003b_vf2_u003b((&param_421), (&param_422));
            local_61 = vec4<f32>(_e567.x, _e567.y, _e567.z, 1f);
        } else {
            let _e572 = view_2;
            let _e573 = (_e572 == 5i);
            phi_10060_ = _e573;
            if !(_e573) {
                let _e575 = view_2;
                let _e577 = view_2;
                phi_10060_ = ((_e575 > 9i) && (_e577 != 12i));
            }
            let _e581 = phi_10060_;
            if _e581 {
                let _e582 = view_2;
                param_423 = _e582;
                param_424 = vec3<f32>(0f, 0f, 0f);
                param_425 = vec3<f32>(0f, 0f, 0f);
                param_426 = 1f;
                param_427 = vec3<f32>(0f, 0f, 0f);
                param_428 = vec3<f32>(0f, 0f, 0f);
                param_429 = vec3<f32>(0f, 0f, 0f);
                param_430 = 1f;
                let _e583 = debugPixel_u0028_i1_u003b_vf3_u003b_vf3_u003b_f1_u003b_vf3_u003b_vf3_u003b_vf3_u003b_f1_u003b((&param_423), (&param_424), (&param_425), (&param_426), (&param_427), (&param_428), (&param_429), (&param_430));
                local_62 = _e583;
            } else {
                local_62 = vec4<f32>(0f, 0f, 0f, 1f);
            }
            let _e584 = local_62;
            local_61 = _e584;
        }
        let _e585 = local_61;
        pixel = _e585;
        return;
    }
    let _e586 = albedo_1;
    let _e587 = coord_1;
    let _e588 = textureSample(atlasTexture, atlasSampler, _e587);
    base_9 = (_e586 * _e588);
    let _e590 = surfaceNormal_1;
    n_22 = normalize(_e590);
    let _e593 = unnamed.sun;
    let _e595 = ray_2;
    h_8 = normalize((_e593.xyz - _e595));
    let _e598 = base_9;
    rgb = _e598.xyz;
    let _e600 = world_1;
    let _e601 = dpdx(_e600);
    let _e602 = world_1;
    let _e603 = dpdy(_e602);
    let _e605 = gl_FragCoord_1[2u];
    let _e606 = dpdx(_e605);
    let _e608 = gl_FragCoord_1[2u];
    let _e609 = dpdy(_e608);
    let _e611 = n_22;
    param_431 = _e611;
    param_432 = _e601;
    param_433 = _e603;
    param_434 = vec2<f32>(_e606, _e609);
    param_435 = 0f;
    let _e612 = sunVisibility_u0028_vf3_u003b_vf3_u003b_vf3_u003b_vf2_u003b_f1_u003b((&param_431), (&param_432), (&param_433), (&param_434), (&param_435));
    shadow_4 = _e612;
    let _e613 = n_22;
    let _e615 = unnamed.sun;
    daylight = max(0f, dot(_e613, _e615.xyz));
    let _e619 = view_2;
    if (_e619 != 0i) {
        let _e622 = n_22[1u];
        skyTerm = mix(vec3<f32>(0.35f, 0.3f, 0.34f), vec3<f32>(0.67f, 0.774f, 0.924f), vec3((0.5f + (0.5f * _e622))));
        let _e627 = rgb;
        param_436 = _e627;
        let _e628 = srgbToLinear_u0028_vf3_u003b((&param_436));
        let _e629 = rgb;
        let _e631 = daylight;
        let _e633 = shadow_4;
        param_437 = clamp((((_e629 * vec3<f32>(1.04f, 0.66f, 0.314f)) * _e631) * _e633), vec3(0f), vec3(1f));
        let _e638 = srgbToLinear_u0028_vf3_u003b((&param_437));
        let _e639 = rgb;
        let _e640 = skyTerm;
        param_438 = clamp((_e639 * _e640), vec3(0f), vec3(1f));
        let _e645 = srgbToLinear_u0028_vf3_u003b((&param_438));
        let _e646 = view_2;
        param_439 = _e646;
        param_440 = _e628;
        let _e647 = n_22;
        param_441 = _e647;
        param_442 = 1f;
        param_443 = _e638;
        param_444 = _e645;
        param_445 = vec3<f32>(0f, 0f, 0f);
        let _e648 = shadow_4;
        param_446 = _e648;
        let _e649 = debugPixel_u0028_i1_u003b_vf3_u003b_vf3_u003b_f1_u003b_vf3_u003b_vf3_u003b_vf3_u003b_f1_u003b((&param_439), (&param_440), (&param_441), (&param_442), (&param_443), (&param_444), (&param_445), (&param_446));
        pixel = _e649;
        return;
    }
    let _e652 = unnamed.camera[3u];
    time_1 = _e652;
    let _e653 = world_1;
    let _e656 = world_1[1u];
    plane_13 = (_e653.xz + (vec2<f32>(0.371f, 1.033f) * _e656));
    let _e659 = plane_13;
    param_447 = floor((_e659 * 24f));
    let _e662 = hash21_u0028_vf2_u003b((&param_447));
    detail = (_e662 - 0.5f);
    let _e664 = plane_13;
    param_448 = (_e664 * 2.4f);
    let _e666 = noise2_u0028_vf2_u003b((&param_448));
    mottling = (_e666 - 0.5f);
    let _e668 = detail;
    let _e671 = mottling;
    local_63 = ((1f + (0.094f * _e668)) + (0.115f * _e671));
    let _e674 = world_1;
    let _e676 = unnamed.drawFlash;
    flashDist = length((_e674 - _e676.xyz));
    let _e682 = unnamed.drawFlash[3u];
    let _e683 = flashDist;
    let _e684 = flashDist;
    heat = (_e682 / (1f + ((_e683 * _e684) * 0.11f)));
    let _e689 = kind;
    if (_e689 == 2f) {
        let _e691 = world_1;
        p_16 = _e691.xz;
        let _e693 = p_16;
        let _e695 = time_1;
        let _e697 = time_1;
        param_449 = ((_e693 * vec2<f32>(1.9f, 9f)) + vec2<f32>((_e695 * 0.55f), (_e697 * 0.87f)));
        let _e701 = noise2_u0028_vf2_u003b((&param_449));
        wave_1 = _e701;
        let _e703 = p_16[1u];
        let _e706 = p_16[0u];
        let _e709 = time_1;
        swell = sin((((_e703 * 5f) + (_e706 * 2.1f)) + (_e709 * 2.4f)));
        let _e713 = swell;
        let _e715 = wave_1;
        let _e719 = wave_1;
        let _e722 = swell;
        wn = normalize(vec3<f32>(((0.07f * _e713) + (0.14f * (_e715 - 0.5f))), 1f, ((0.21f * (_e719 - 0.5f)) + (0.038f * _e722))));
        let _e727 = ray_2;
        let _e728 = wn;
        r_5 = reflect(_e727, _e728);
        let _e730 = wn;
        let _e731 = ray_2;
        fresnel_1 = (0.14f + (0.78f * pow((1f - clamp(dot(_e730, -(_e731)), 0f, 1f)), 3f)));
        let _e739 = r_5;
        let _e741 = unnamed.sun;
        glint = pow(max(dot(_e739, _e741.xyz), 0f), 138f);
        let _e746 = rgb;
        let _e747 = wave_1;
        let _e752 = unnamed.fog;
        let _e755 = r_5[1u];
        let _e760 = fresnel_1;
        c_11 = mix((_e746 * (0.63f + (_e747 * 0.17f))), mix(_e752.xyz, vec3<f32>(0.25f, 0.49f, 0.61f), vec3(clamp((_e755 * 1.9f), 0f, 1f))), vec3(_e760));
        let _e763 = c_11;
        let _e764 = shadow_4;
        let _e768 = glint;
        let _e770 = light_10;
        let _e775 = shadow_4;
        c_11 = ((_e763 * (0.55f + (0.45f * _e764))) + ((vec3<f32>(1f, 0.725f, 0.386f) * ((_e768 * 2.1f) + (0.22f * pow(_e770, 9f)))) * _e775));
    } else {
        let _e778 = kind;
        if (_e778 == 3f) {
            let _e780 = rgb;
            c_11 = ((_e780 * 1.63f) + vec3<f32>(0.07f, 0.044f, 0.008f));
        } else {
            let _e783 = kind;
            if (_e783 == 5f) {
                let _e785 = rgb;
                let _e786 = shadow_4;
                let _e790 = heat;
                c_11 = ((_e785 * (0.76f + (0.24f * _e786))) + ((vec3<f32>(1f, 0.725f, 0.386f) * _e790) * 0.93f));
            } else {
                let _e794 = kind;
                if (_e794 == 6f) {
                    let _e796 = plane_13;
                    param_450 = (_e796 * vec2<f32>(3f, 29f));
                    let _e798 = noise2_u0028_vf2_u003b((&param_450));
                    let _e801 = local_63;
                    local_63 = (_e801 + (0.13f * (_e798 - 0.5f)));
                }
                let _e804 = n_22[1u];
                ambient_2 = mix(vec3<f32>(0.35f, 0.3f, 0.34f), vec3<f32>(0.67f, 0.774f, 0.924f), vec3((0.5f + (0.5f * _e804))));
                let _e810 = world_1[1u];
                let _e814 = ambient_2;
                ambient_2 = (_e814 * (0.84f + (0.16f * smoothstep(0f, 1.3f, _e810))));
                let _e816 = daylight;
                direct_2 = (vec3<f32>(1.04f, 0.66f, 0.314f) * _e816);
                let _e818 = kind;
                if (_e818 == 1f) {
                    let _e820 = light_10;
                    let _e823 = direct_2;
                    direct_2 = (_e823 + (vec3<f32>(0.35f, 0.25375f, 0.1351f) * pow(_e820, 3.5f)));
                    let _e825 = ambient_2;
                    ambient_2 = (_e825 * vec3<f32>(0.94f, 1.04f, 0.9f));
                }
                let _e827 = ray_2;
                let _e829 = n_22;
                let _e833 = dist_1;
                let _e837 = ambient_2;
                ambient_2 = (_e837 + ((vec3<f32>(0.122f, 0.114f, 0.106f) * max(dot(-(_e827), _e829), 0f)) * (1f - smoothstep(1f, 8f, _e833))));
                let _e839 = rgb;
                let _e840 = ambient_2;
                let _e841 = shadow_4;
                let _e842 = direct_2;
                let _e846 = local_63;
                c_11 = ((_e839 * (_e840 + (_e842 * _e841))) * _e846);
                let _e848 = kind;
                let _e849 = (_e848 == 4f);
                phi_10457_ = _e849;
                if _e849 {
                    let _e851 = n_22[1u];
                    phi_10457_ = (_e851 > 0.8f);
                }
                let _e854 = phi_10457_;
                if _e854 {
                    let _e855 = world_1;
                    param_451 = (_e855.xz * 0.54f);
                    let _e858 = noise2_u0028_vf2_u003b((&param_451));
                    let _e859 = mottling;
                    wet_1 = smoothstep(0.31f, 0.64f, (_e858 + (_e859 * 0.16f)));
                    let _e863 = n_22;
                    let _e864 = ray_2;
                    sheen = pow((1f - min(1f, abs(dot(_e863, _e864)))), 3f);
                    let _e870 = wet_1;
                    let _e873 = c_11;
                    c_11 = (_e873 * (1f - (0.23f * _e870)));
                    let _e875 = wet_1;
                    let _e877 = sheen;
                    let _e879 = detail;
                    let _e883 = c_11;
                    c_11 = (_e883 + (((vec3<f32>(0.23f, 0.273f, 0.292f) * _e875) * _e877) * (0.75f + (_e879 * 0.32f))));
                    let _e885 = shadow_4;
                    let _e887 = n_22;
                    let _e888 = h_8;
                    let _e890 = mottling;
                    let _e896 = wet_1;
                    let _e900 = c_11;
                    c_11 = (_e900 + (((vec3<f32>(1f, 0.725f, 0.386f) * _e885) * pow(max((dot(_e887, _e888) + (0.022f * _e890)), 0f), 74f)) * (0.1f + (0.64f * _e896))));
                }
                let _e902 = heat;
                let _e903 = rgb;
                let _e907 = c_11;
                c_11 = (_e907 + (((_e903 + vec3<f32>(0.22f, 0.22f, 0.22f)) * _e902) * vec3<f32>(1.45f, 0.57f, 0.12f)));
                let _e909 = shadow_4;
                let _e911 = ray_2;
                let _e912 = n_22;
                let _e919 = light_10;
                let _e921 = c_11;
                c_11 = (_e921 + (((vec3<f32>(0.26f, 0.146f, 0.07f) * _e909) * pow(max((1f - abs(dot(_e911, _e912))), 0f), 3f)) * _e919));
            }
        }
    }
    let _e925 = unnamed.fog[3u];
    let _e927 = dist_1;
    let _e932 = world_1[1u];
    air_1 = (1f - exp(((-(_e925) * max(0f, (_e927 - 3f))) * (0.86f + (0.14f * clamp((1f - (_e932 * 0.05f)), 0f, 1f))))));
    let _e941 = light_10;
    param_452 = _e941;
    let _e942 = hazeColor_u0028_f1_u003b((&param_452));
    airColor_1 = _e942;
    let _e943 = c_11;
    let _e944 = airColor_1;
    let _e945 = air_1;
    c_11 = mix(_e943, _e944, vec3(_e945));
    let _e948 = light_10;
    param_453 = _e948;
    let _e949 = hazeGlow_u0028_f1_u003b((&param_453));
    let _e950 = air_1;
    let _e953 = c_11;
    c_11 = (_e953 + (_e949 * (_e950 + 0.055f)));
    let _e955 = c_11;
    param_454 = _e955;
    let _e956 = ndc_8;
    param_455 = _e956;
    let _e957 = grade_u0028_vf3_u003b_vf2_u003b((&param_454), (&param_455));
    let _e959 = base_9[3u];
    let _e960 = softEdge_u0028_();
    pixel = vec4<f32>(_e957.x, _e957.y, _e957.z, (_e959 * _e960));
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
