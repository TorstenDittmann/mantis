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
    let _e421 = unnamed_1.hazeColors[1i];
    let _e423 = (*light);
    let _e426 = (*light);
    return (_e421.xyz * ((0.42f * pow(_e423, 38f)) + (0.29f * pow(_e426, 7f))));
}

fn hazeColor_u0028_f1_u003b(light_1: ptr<function, f32>) -> vec3<f32> {
    var away: f32;
    var local: f32;

    let _e422 = unnamed.sun;
    let _e425 = unnamed.sun;
    if (dot(_e422.xyz, _e425.xyz) > 0.00000000000000000001f) {
        let _e429 = (*light_1);
        local = (0.74f * (1f - pow(_e429, 4f)));
    } else {
        local = 0f;
    }
    let _e433 = local;
    away = _e433;
    let _e435 = unnamed.fog;
    let _e439 = unnamed_1.hazeColors[0i];
    let _e441 = away;
    return mix(_e435.xyz, _e439.xyz, vec3(_e441));
}

fn hash21_u0028_vf2_u003b(p: ptr<function, vec2<f32>>) -> f32 {
    var a: vec3<f32>;

    let _e420 = (*p);
    a = fract((_e420.xyx * vec3<f32>(0.1031f, 0.103f, 0.0973f)));
    let _e424 = a;
    let _e425 = a;
    let _e430 = a;
    a = (_e430 + vec3(dot(_e424, (_e425.yzx + vec3(33.33f)))));
    let _e434 = a[0u];
    let _e436 = a[1u];
    let _e439 = a[2u];
    return fract(((_e434 + _e436) * _e439));
}

fn noise2_u0028_vf2_u003b(p_1: ptr<function, vec2<f32>>) -> f32 {
    var q: vec2<f32>;
    var f: vec2<f32>;
    var param: vec2<f32>;
    var param_1: vec2<f32>;
    var param_2: vec2<f32>;
    var param_3: vec2<f32>;

    let _e425 = (*p_1);
    q = floor(_e425);
    let _e427 = (*p_1);
    f = fract(_e427);
    let _e429 = f;
    let _e430 = f;
    let _e432 = f;
    f = ((_e429 * _e430) * (vec2(3f) - (_e432 * 2f)));
    let _e437 = q;
    param = _e437;
    let _e438 = hash21_u0028_vf2_u003b((&param));
    let _e439 = q;
    param_1 = (_e439 + vec2<f32>(1f, 0f));
    let _e441 = hash21_u0028_vf2_u003b((&param_1));
    let _e443 = f[0u];
    let _e445 = q;
    param_2 = (_e445 + vec2<f32>(0f, 1f));
    let _e447 = hash21_u0028_vf2_u003b((&param_2));
    let _e448 = q;
    param_3 = (_e448 + vec2<f32>(1f, 1f));
    let _e450 = hash21_u0028_vf2_u003b((&param_3));
    let _e452 = f[0u];
    let _e455 = f[1u];
    return mix(mix(_e438, _e441, _e443), mix(_e447, _e450, _e452), _e455);
}

fn srgbToLinear_u0028_vf3_u003b(c: ptr<function, vec3<f32>>) -> vec3<f32> {
    let _e419 = (*c);
    let _e425 = (*c);
    let _e428 = (*c);
    return select(pow(((_e419 + vec3(0.055f)) / vec3(1.055f)), vec3<f32>(2.4f, 2.4f, 2.4f)), (_e425 / vec3(12.92f)), (_e428 <= vec3<f32>(0.04045f, 0.04045f, 0.04045f)));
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
    var phi_1703_: bool;
    var phi_1711_: bool;
    var phi_1757_: bool;
    var phi_1889_: bool;
    var phi_1896_: bool;

    let _e451 = unnamed_1.cascadeSettings[2u];
    reach = _e451;
    let _e452 = reach;
    let _e454 = (NO_CONTACT_SHADOWS || (_e452 <= 0f));
    phi_1703_ = _e454;
    if !(_e454) {
        let _e458 = unnamed.drawLayers[1u];
        phi_1703_ = (_e458 > 0.5f);
    }
    let _e461 = phi_1703_;
    phi_1711_ = _e461;
    if !(_e461) {
        let _e463 = (*n);
        let _e464 = (*l);
        phi_1711_ = (dot(_e463, _e464) <= 0f);
    }
    let _e468 = phi_1711_;
    if _e468 {
        return 1f;
    }
    let _e469 = textureDimensions(sceneDepthTexture, 0i);
    size = vec2<f32>(vec2<i32>(_e469));
    let _e473 = unnamed_1.cameraViewProjection;
    let _e474 = (*p_2);
    origin = (_e473 * vec4<f32>(_e474.x, _e474.y, _e474.z, 1f));
    let _e481 = unnamed_1.cameraViewProjection;
    let _e482 = (*l);
    let _e483 = reach;
    let _e484 = (_e482 * _e483);
    delta = (_e481 * vec4<f32>(_e484.x, _e484.y, _e484.z, 0f));
    let _e490 = origin;
    let _e491 = delta;
    end = (_e490 + _e491);
    let _e494 = origin[3u];
    let _e495 = (_e494 <= 0f);
    phi_1757_ = _e495;
    if !(_e495) {
        let _e498 = end[3u];
        phi_1757_ = (_e498 <= 0f);
    }
    let _e501 = phi_1757_;
    if _e501 {
        return 1f;
    }
    let _e502 = origin;
    let _e505 = origin[3u];
    screen = (_e502.xy / vec2(_e505));
    let _e508 = end;
    let _e511 = end[3u];
    let _e514 = screen;
    let _e516 = size;
    pixels = length((((_e508.xy / vec2(_e511)) - _e514) * (_e516 * 0.5f)));
    let _e520 = pixels;
    if (_e520 <= 1f) {
        return 1f;
    }
    let _e522 = pixels;
    weight = smoothstep(1f, 4f, _e522);
    let _e524 = (*dpdx_);
    let _e525 = (*dpdy_);
    plane = cross(_e524, _e525);
    let _e527 = plane;
    let _e528 = plane;
    area = dot(_e527, _e528);
    let _e530 = area;
    if (_e530 > 0.00000000000000000001f) {
        let _e532 = plane;
        let _e533 = area;
        local_1 = (_e532 * inverseSqrt(_e533));
    } else {
        let _e536 = (*n);
        local_1 = _e536;
    }
    let _e537 = local_1;
    plane = _e537;
    let _e538 = plane;
    let _e539 = (*l);
    if (dot(_e538, _e539) < 0f) {
        let _e542 = plane;
        plane = -(_e542);
    }
    let _e544 = reach;
    let _e546 = (*dpdx_);
    let _e548 = (*dpdy_);
    clearance = max((0.01f * _e544), (0.1f * min(length(_e546), length(_e548))));
    let _e553 = origin;
    let _e555 = unnamed_1.cameraViewProjection;
    let _e556 = plane;
    let _e557 = reach;
    let _e559 = (_e556 * (0.02f * _e557));
    start = (_e553 + (_e555 * vec4<f32>(_e559.x, _e559.y, _e559.z, 0f)));
    k = 1i;
    loop {
        let _e566 = k;
        if (_e566 <= 8i) {
            let _e568 = k;
            t = (f32(_e568) / 8f);
            let _e571 = start;
            let _e572 = delta;
            let _e573 = t;
            clip = (_e571 + (_e572 * _e573));
            let _e577 = clip[3u];
            if (_e577 <= 0f) {
                break;
            }
            let _e579 = clip;
            let _e582 = clip[3u];
            ndc = (_e579.xyz / vec3(_e582));
            let _e585 = ndc;
            let _e589 = any((abs(_e585.xy) > vec2<f32>(1f, 1f)));
            phi_1889_ = _e589;
            if !(_e589) {
                let _e592 = ndc[2u];
                phi_1889_ = (_e592 < 0f);
            }
            let _e595 = phi_1889_;
            phi_1896_ = _e595;
            if !(_e595) {
                let _e598 = ndc[2u];
                phi_1896_ = (_e598 > 1f);
            }
            let _e601 = phi_1896_;
            if _e601 {
                break;
            }
            let _e602 = ndc;
            let _e607 = size;
            let _e609 = size;
            let _e616 = size;
            uv = ((floor(clamp((((_e602.xy * 0.5f) + vec2(0.5f)) * _e607), vec2<f32>(0f, 0f), (_e609 - vec2(1f)))) + vec2(0.5f)) / _e616);
            let _e618 = uv;
            center = ((_e618 * 2f) - vec2(1f));
            let _e623 = uv[1u];
            uv[1u] = (1f - _e623);
            let _e626 = uv;
            let _e627 = textureSampleLevel(sceneDepthTexture, sceneDepthSampler, _e626, 0f);
            d = _e627.x;
            let _e629 = d;
            let _e631 = ndc[2u];
            if (_e629 <= _e631) {
                continue;
            }
            let _e633 = uv;
            let _e634 = size;
            let _e636 = gl_FragCoord_1;
            offset = ((_e633 * _e634) - _e636.xy);
            let _e640 = gl_FragCoord_1[2u];
            let _e641 = (*depthSlope);
            let _e642 = offset;
            expected = (_e640 + dot(_e641, _e642));
            let _e645 = d;
            let _e646 = expected;
            let _e650 = gl_FragCoord_1[2u];
            let _e654 = offset[0u];
            let _e658 = offset[1u];
            if (abs((_e645 - _e646)) <= ((0.0000001f + (0.000002f * _e650)) * ((1f + abs(_e654)) + abs(_e658)))) {
                continue;
            }
            let _e664 = unnamed_1.cameraInverse;
            let _e665 = center;
            let _e666 = d;
            hit = (_e664 * vec4<f32>(_e665.x, _e665.y, _e666, 1f));
            let _e672 = hit[3u];
            let _e673 = hit;
            let _e676 = (_e673.xyz / vec3(_e672));
            hit[0u] = _e676.x;
            hit[1u] = _e676.y;
            hit[2u] = _e676.z;
            let _e683 = hit;
            let _e685 = (*p_2);
            let _e687 = plane;
            let _e689 = clearance;
            if (dot((_e683.xyz - _e685), _e687) <= _e689) {
                continue;
            }
            let _e691 = (*p_2);
            let _e692 = plane;
            let _e694 = (*l);
            let _e695 = t;
            let _e698 = reach;
            q_1 = (_e691 + (((_e692 * 0.02f) + (_e694 * _e695)) * _e698));
            let _e702 = unnamed.camera;
            let _e704 = q_1;
            let _e707 = unnamed.camera;
            let _e709 = hit;
            gap = (distance(_e702.xyz, _e704) - distance(_e707.xyz, _e709.xyz));
            let _e713 = gap;
            let _e714 = reach;
            let _e717 = gap;
            let _e718 = reach;
            if ((_e713 > (0.01f * _e714)) && (_e717 < _e718)) {
                let _e721 = k;
                let _e725 = weight;
                return mix(1f, (f32((_e721 - 1i)) / 8f), _e725);
            }
            continue;
        } else {
            break;
        }
        continuing {
            let _e727 = k;
            k = (_e727 + 1i);
        }
    }
    return 1f;
}

fn pastOccluder_u0028_f1_u003b(gap_1: ptr<function, f32>) -> f32 {
    var local_2: f32;

    let _e420 = (*gap_1);
    if (_e420 <= 0f) {
        local_2 = 1f;
    } else {
        let _e422 = (*gap_1);
        let _e424 = lightDepth;
        local_2 = exp((-(_e422) / max(_e424, 0.000001f)));
    }
    let _e428 = local_2;
    return _e428;
}

fn entersSurface_u0028_() -> bool {
    if NO_SCATTER {
        if NO_FIBER {
            return false;
        }
    }
    let _e418 = lightDepth;
    return (_e418 > 0f);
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

    let _e515 = (*i);
    let _e518 = unnamed_1.cascadeTexels[_e515];
    texel = _e518;
    let _e521 = unnamed_1.cascadeView[3u];
    count = _e521;
    let _e522 = textureDimensions(shadowMapTexture, 0i);
    size_1 = f32(vec2<i32>(_e522).y);
    let _e528 = unnamed_1.cascadeSettings[1u];
    let _e529 = texel;
    let _e530 = size_1;
    let _e533 = size_1;
    radius = max((_e528 / (_e529 * _e530)), (1.5f / _e533));
    let _e536 = (*i);
    let _e539 = unnamed_1.cascadeMatrices[_e536];
    m = _e539;
    let _e540 = m;
    let _e541 = (*p_3);
    let _e542 = (*n_1);
    let _e543 = texel;
    let _e546 = (_e541 + (_e542 * (1.4f * _e543)));
    c_1 = (_e540 * vec4<f32>(_e546.x, _e546.y, _e546.z, 1f));
    let _e552 = m;
    let _e553 = (*dpdx_1);
    ex = (_e552 * vec4<f32>(_e553.x, _e553.y, _e553.z, 0f)).xyz;
    let _e560 = m;
    let _e561 = (*dpdy_1);
    ey = (_e560 * vec4<f32>(_e561.x, _e561.y, _e561.z, 0f)).xyz;
    let _e568 = ex;
    ux = (_e568.xy * 0.5f);
    let _e571 = ey;
    uy = (_e571.xy * 0.5f);
    let _e574 = c_1;
    uv_1 = ((_e574.xy * 0.5f) + vec2(0.5f));
    let _e580 = uv_1[1u];
    uv_1[1u] = (1f - _e580);
    let _e584 = ux[1u];
    ux[1u] = -(_e584);
    let _e588 = uy[1u];
    uy[1u] = -(_e588);
    let _e592 = ux[0u];
    let _e594 = uy[1u];
    let _e597 = ux[1u];
    let _e599 = uy[0u];
    det = ((_e592 * _e594) - (_e597 * _e599));
    let _e602 = det;
    if (abs(_e602) > 0.00000000000001f) {
        let _e606 = ex[2u];
        let _e608 = uy[1u];
        let _e611 = ey[2u];
        let _e613 = ux[1u];
        let _e617 = ey[2u];
        let _e619 = ux[0u];
        let _e622 = ex[2u];
        let _e624 = uy[0u];
        let _e628 = det;
        local_3 = (vec2<f32>(((_e606 * _e608) - (_e611 * _e613)), ((_e617 * _e619) - (_e622 * _e624))) / vec2(_e628));
    } else {
        local_3 = vec2<f32>(0f, 0f);
    }
    let _e631 = local_3;
    slope = _e631;
    let _e632 = radius;
    let _e634 = texel;
    let _e636 = size_1;
    let _e638 = (*i);
    let _e641 = unnamed_1.cascadeDepths[_e638];
    limit = ((((4f * _e632) * _e634) * _e636) / _e641);
    let _e644 = c_1[2u];
    let _e645 = texel;
    let _e647 = (*i);
    let _e650 = unnamed_1.cascadeDepths[_e647];
    let _e653 = slope;
    let _e655 = size_1;
    let _e657 = limit;
    z = ((_e644 - ((0.6f * _e645) / _e650)) - min((length(_e653) / _e655), _e657));
    let _e660 = size_1;
    lo = vec2((0.5f / _e660));
    let _e663 = lo;
    hi = (vec2<f32>(1f, 1f) - _e663);
    v = 0f;
    let _e665 = entersSurface_u0028_();
    lightEnters = _e665;
    let _e666 = radius;
    offset_1 = (vec2<f32>(-0.326f, -0.406f) * _e666);
    let _e668 = uv_1;
    let _e669 = offset_1;
    let _e671 = lo;
    let _e672 = hi;
    q_2 = clamp((_e668 + _e669), _e671, _e672);
    let _e674 = z;
    let _e675 = slope;
    let _e676 = offset_1;
    let _e678 = limit;
    let _e680 = limit;
    plane_1 = (_e674 + clamp(dot(_e675, _e676), -(_e678), _e680));
    let _e683 = (*i);
    let _e686 = q_2[0u];
    let _e688 = count;
    let _e691 = q_2[1u];
    let _e693 = textureSampleLevel(shadowMapTexture, shadowMapSampler, vec2<f32>(((f32(_e683) + _e686) / _e688), _e691), 0f);
    d_1 = _e693.x;
    let _e695 = lightEnters;
    if _e695 {
        let _e696 = plane_1;
        let _e697 = d_1;
        let _e699 = (*i);
        let _e702 = unnamed_1.cascadeDepths[_e699];
        param_4 = ((_e696 - _e697) * _e702);
        let _e704 = pastOccluder_u0028_f1_u003b((&param_4));
        local_4 = _e704;
    } else {
        let _e705 = plane_1;
        let _e706 = d_1;
        local_4 = step(_e705, _e706);
    }
    let _e708 = local_4;
    let _e709 = v;
    v = (_e709 + _e708);
    let _e711 = radius;
    offset_2 = (vec2<f32>(-0.84f, -0.074f) * _e711);
    let _e713 = uv_1;
    let _e714 = offset_2;
    let _e716 = lo;
    let _e717 = hi;
    q_3 = clamp((_e713 + _e714), _e716, _e717);
    let _e719 = z;
    let _e720 = slope;
    let _e721 = offset_2;
    let _e723 = limit;
    let _e725 = limit;
    plane_2 = (_e719 + clamp(dot(_e720, _e721), -(_e723), _e725));
    let _e728 = (*i);
    let _e731 = q_3[0u];
    let _e733 = count;
    let _e736 = q_3[1u];
    let _e738 = textureSampleLevel(shadowMapTexture, shadowMapSampler, vec2<f32>(((f32(_e728) + _e731) / _e733), _e736), 0f);
    d_2 = _e738.x;
    let _e740 = lightEnters;
    if _e740 {
        let _e741 = plane_2;
        let _e742 = d_2;
        let _e744 = (*i);
        let _e747 = unnamed_1.cascadeDepths[_e744];
        param_5 = ((_e741 - _e742) * _e747);
        let _e749 = pastOccluder_u0028_f1_u003b((&param_5));
        local_5 = _e749;
    } else {
        let _e750 = plane_2;
        let _e751 = d_2;
        local_5 = step(_e750, _e751);
    }
    let _e753 = local_5;
    let _e754 = v;
    v = (_e754 + _e753);
    let _e756 = radius;
    offset_3 = (vec2<f32>(-0.696f, 0.457f) * _e756);
    let _e758 = uv_1;
    let _e759 = offset_3;
    let _e761 = lo;
    let _e762 = hi;
    q_4 = clamp((_e758 + _e759), _e761, _e762);
    let _e764 = z;
    let _e765 = slope;
    let _e766 = offset_3;
    let _e768 = limit;
    let _e770 = limit;
    plane_3 = (_e764 + clamp(dot(_e765, _e766), -(_e768), _e770));
    let _e773 = (*i);
    let _e776 = q_4[0u];
    let _e778 = count;
    let _e781 = q_4[1u];
    let _e783 = textureSampleLevel(shadowMapTexture, shadowMapSampler, vec2<f32>(((f32(_e773) + _e776) / _e778), _e781), 0f);
    d_3 = _e783.x;
    let _e785 = lightEnters;
    if _e785 {
        let _e786 = plane_3;
        let _e787 = d_3;
        let _e789 = (*i);
        let _e792 = unnamed_1.cascadeDepths[_e789];
        param_6 = ((_e786 - _e787) * _e792);
        let _e794 = pastOccluder_u0028_f1_u003b((&param_6));
        local_6 = _e794;
    } else {
        let _e795 = plane_3;
        let _e796 = d_3;
        local_6 = step(_e795, _e796);
    }
    let _e798 = local_6;
    let _e799 = v;
    v = (_e799 + _e798);
    let _e801 = radius;
    offset_4 = (vec2<f32>(-0.203f, 0.621f) * _e801);
    let _e803 = uv_1;
    let _e804 = offset_4;
    let _e806 = lo;
    let _e807 = hi;
    q_5 = clamp((_e803 + _e804), _e806, _e807);
    let _e809 = z;
    let _e810 = slope;
    let _e811 = offset_4;
    let _e813 = limit;
    let _e815 = limit;
    plane_4 = (_e809 + clamp(dot(_e810, _e811), -(_e813), _e815));
    let _e818 = (*i);
    let _e821 = q_5[0u];
    let _e823 = count;
    let _e826 = q_5[1u];
    let _e828 = textureSampleLevel(shadowMapTexture, shadowMapSampler, vec2<f32>(((f32(_e818) + _e821) / _e823), _e826), 0f);
    d_4 = _e828.x;
    let _e830 = lightEnters;
    if _e830 {
        let _e831 = plane_4;
        let _e832 = d_4;
        let _e834 = (*i);
        let _e837 = unnamed_1.cascadeDepths[_e834];
        param_7 = ((_e831 - _e832) * _e837);
        let _e839 = pastOccluder_u0028_f1_u003b((&param_7));
        local_7 = _e839;
    } else {
        let _e840 = plane_4;
        let _e841 = d_4;
        local_7 = step(_e840, _e841);
    }
    let _e843 = local_7;
    let _e844 = v;
    v = (_e844 + _e843);
    let _e846 = radius;
    offset_5 = (vec2<f32>(0.962f, -0.195f) * _e846);
    let _e848 = uv_1;
    let _e849 = offset_5;
    let _e851 = lo;
    let _e852 = hi;
    q_6 = clamp((_e848 + _e849), _e851, _e852);
    let _e854 = z;
    let _e855 = slope;
    let _e856 = offset_5;
    let _e858 = limit;
    let _e860 = limit;
    plane_5 = (_e854 + clamp(dot(_e855, _e856), -(_e858), _e860));
    let _e863 = (*i);
    let _e866 = q_6[0u];
    let _e868 = count;
    let _e871 = q_6[1u];
    let _e873 = textureSampleLevel(shadowMapTexture, shadowMapSampler, vec2<f32>(((f32(_e863) + _e866) / _e868), _e871), 0f);
    d_5 = _e873.x;
    let _e875 = lightEnters;
    if _e875 {
        let _e876 = plane_5;
        let _e877 = d_5;
        let _e879 = (*i);
        let _e882 = unnamed_1.cascadeDepths[_e879];
        param_8 = ((_e876 - _e877) * _e882);
        let _e884 = pastOccluder_u0028_f1_u003b((&param_8));
        local_8 = _e884;
    } else {
        let _e885 = plane_5;
        let _e886 = d_5;
        local_8 = step(_e885, _e886);
    }
    let _e888 = local_8;
    let _e889 = v;
    v = (_e889 + _e888);
    let _e891 = radius;
    offset_6 = (vec2<f32>(0.473f, -0.48f) * _e891);
    let _e893 = uv_1;
    let _e894 = offset_6;
    let _e896 = lo;
    let _e897 = hi;
    q_7 = clamp((_e893 + _e894), _e896, _e897);
    let _e899 = z;
    let _e900 = slope;
    let _e901 = offset_6;
    let _e903 = limit;
    let _e905 = limit;
    plane_6 = (_e899 + clamp(dot(_e900, _e901), -(_e903), _e905));
    let _e908 = (*i);
    let _e911 = q_7[0u];
    let _e913 = count;
    let _e916 = q_7[1u];
    let _e918 = textureSampleLevel(shadowMapTexture, shadowMapSampler, vec2<f32>(((f32(_e908) + _e911) / _e913), _e916), 0f);
    d_6 = _e918.x;
    let _e920 = lightEnters;
    if _e920 {
        let _e921 = plane_6;
        let _e922 = d_6;
        let _e924 = (*i);
        let _e927 = unnamed_1.cascadeDepths[_e924];
        param_9 = ((_e921 - _e922) * _e927);
        let _e929 = pastOccluder_u0028_f1_u003b((&param_9));
        local_9 = _e929;
    } else {
        let _e930 = plane_6;
        let _e931 = d_6;
        local_9 = step(_e930, _e931);
    }
    let _e933 = local_9;
    let _e934 = v;
    v = (_e934 + _e933);
    let _e936 = radius;
    offset_7 = (vec2<f32>(0.519f, 0.767f) * _e936);
    let _e938 = uv_1;
    let _e939 = offset_7;
    let _e941 = lo;
    let _e942 = hi;
    q_8 = clamp((_e938 + _e939), _e941, _e942);
    let _e944 = z;
    let _e945 = slope;
    let _e946 = offset_7;
    let _e948 = limit;
    let _e950 = limit;
    plane_7 = (_e944 + clamp(dot(_e945, _e946), -(_e948), _e950));
    let _e953 = (*i);
    let _e956 = q_8[0u];
    let _e958 = count;
    let _e961 = q_8[1u];
    let _e963 = textureSampleLevel(shadowMapTexture, shadowMapSampler, vec2<f32>(((f32(_e953) + _e956) / _e958), _e961), 0f);
    d_7 = _e963.x;
    let _e965 = lightEnters;
    if _e965 {
        let _e966 = plane_7;
        let _e967 = d_7;
        let _e969 = (*i);
        let _e972 = unnamed_1.cascadeDepths[_e969];
        param_10 = ((_e966 - _e967) * _e972);
        let _e974 = pastOccluder_u0028_f1_u003b((&param_10));
        local_10 = _e974;
    } else {
        let _e975 = plane_7;
        let _e976 = d_7;
        local_10 = step(_e975, _e976);
    }
    let _e978 = local_10;
    let _e979 = v;
    v = (_e979 + _e978);
    let _e981 = radius;
    offset_8 = (vec2<f32>(0.185f, -0.893f) * _e981);
    let _e983 = uv_1;
    let _e984 = offset_8;
    let _e986 = lo;
    let _e987 = hi;
    q_9 = clamp((_e983 + _e984), _e986, _e987);
    let _e989 = z;
    let _e990 = slope;
    let _e991 = offset_8;
    let _e993 = limit;
    let _e995 = limit;
    plane_8 = (_e989 + clamp(dot(_e990, _e991), -(_e993), _e995));
    let _e998 = (*i);
    let _e1001 = q_9[0u];
    let _e1003 = count;
    let _e1006 = q_9[1u];
    let _e1008 = textureSampleLevel(shadowMapTexture, shadowMapSampler, vec2<f32>(((f32(_e998) + _e1001) / _e1003), _e1006), 0f);
    d_8 = _e1008.x;
    let _e1010 = lightEnters;
    if _e1010 {
        let _e1011 = plane_8;
        let _e1012 = d_8;
        let _e1014 = (*i);
        let _e1017 = unnamed_1.cascadeDepths[_e1014];
        param_11 = ((_e1011 - _e1012) * _e1017);
        let _e1019 = pastOccluder_u0028_f1_u003b((&param_11));
        local_11 = _e1019;
    } else {
        let _e1020 = plane_8;
        let _e1021 = d_8;
        local_11 = step(_e1020, _e1021);
    }
    let _e1023 = local_11;
    let _e1024 = v;
    v = (_e1024 + _e1023);
    let _e1026 = radius;
    offset_9 = (vec2<f32>(0.507f, 0.064f) * _e1026);
    let _e1028 = uv_1;
    let _e1029 = offset_9;
    let _e1031 = lo;
    let _e1032 = hi;
    q_10 = clamp((_e1028 + _e1029), _e1031, _e1032);
    let _e1034 = z;
    let _e1035 = slope;
    let _e1036 = offset_9;
    let _e1038 = limit;
    let _e1040 = limit;
    plane_9 = (_e1034 + clamp(dot(_e1035, _e1036), -(_e1038), _e1040));
    let _e1043 = (*i);
    let _e1046 = q_10[0u];
    let _e1048 = count;
    let _e1051 = q_10[1u];
    let _e1053 = textureSampleLevel(shadowMapTexture, shadowMapSampler, vec2<f32>(((f32(_e1043) + _e1046) / _e1048), _e1051), 0f);
    d_9 = _e1053.x;
    let _e1055 = lightEnters;
    if _e1055 {
        let _e1056 = plane_9;
        let _e1057 = d_9;
        let _e1059 = (*i);
        let _e1062 = unnamed_1.cascadeDepths[_e1059];
        param_12 = ((_e1056 - _e1057) * _e1062);
        let _e1064 = pastOccluder_u0028_f1_u003b((&param_12));
        local_12 = _e1064;
    } else {
        let _e1065 = plane_9;
        let _e1066 = d_9;
        local_12 = step(_e1065, _e1066);
    }
    let _e1068 = local_12;
    let _e1069 = v;
    v = (_e1069 + _e1068);
    let _e1071 = radius;
    offset_10 = (vec2<f32>(0.896f, 0.412f) * _e1071);
    let _e1073 = uv_1;
    let _e1074 = offset_10;
    let _e1076 = lo;
    let _e1077 = hi;
    q_11 = clamp((_e1073 + _e1074), _e1076, _e1077);
    let _e1079 = z;
    let _e1080 = slope;
    let _e1081 = offset_10;
    let _e1083 = limit;
    let _e1085 = limit;
    plane_10 = (_e1079 + clamp(dot(_e1080, _e1081), -(_e1083), _e1085));
    let _e1088 = (*i);
    let _e1091 = q_11[0u];
    let _e1093 = count;
    let _e1096 = q_11[1u];
    let _e1098 = textureSampleLevel(shadowMapTexture, shadowMapSampler, vec2<f32>(((f32(_e1088) + _e1091) / _e1093), _e1096), 0f);
    d_10 = _e1098.x;
    let _e1100 = lightEnters;
    if _e1100 {
        let _e1101 = plane_10;
        let _e1102 = d_10;
        let _e1104 = (*i);
        let _e1107 = unnamed_1.cascadeDepths[_e1104];
        param_13 = ((_e1101 - _e1102) * _e1107);
        let _e1109 = pastOccluder_u0028_f1_u003b((&param_13));
        local_13 = _e1109;
    } else {
        let _e1110 = plane_10;
        let _e1111 = d_10;
        local_13 = step(_e1110, _e1111);
    }
    let _e1113 = local_13;
    let _e1114 = v;
    v = (_e1114 + _e1113);
    let _e1116 = radius;
    offset_11 = (vec2<f32>(-0.322f, -0.933f) * _e1116);
    let _e1118 = uv_1;
    let _e1119 = offset_11;
    let _e1121 = lo;
    let _e1122 = hi;
    q_12 = clamp((_e1118 + _e1119), _e1121, _e1122);
    let _e1124 = z;
    let _e1125 = slope;
    let _e1126 = offset_11;
    let _e1128 = limit;
    let _e1130 = limit;
    plane_11 = (_e1124 + clamp(dot(_e1125, _e1126), -(_e1128), _e1130));
    let _e1133 = (*i);
    let _e1136 = q_12[0u];
    let _e1138 = count;
    let _e1141 = q_12[1u];
    let _e1143 = textureSampleLevel(shadowMapTexture, shadowMapSampler, vec2<f32>(((f32(_e1133) + _e1136) / _e1138), _e1141), 0f);
    d_11 = _e1143.x;
    let _e1145 = lightEnters;
    if _e1145 {
        let _e1146 = plane_11;
        let _e1147 = d_11;
        let _e1149 = (*i);
        let _e1152 = unnamed_1.cascadeDepths[_e1149];
        param_14 = ((_e1146 - _e1147) * _e1152);
        let _e1154 = pastOccluder_u0028_f1_u003b((&param_14));
        local_14 = _e1154;
    } else {
        let _e1155 = plane_11;
        let _e1156 = d_11;
        local_14 = step(_e1155, _e1156);
    }
    let _e1158 = local_14;
    let _e1159 = v;
    v = (_e1159 + _e1158);
    let _e1161 = radius;
    offset_12 = (vec2<f32>(-0.792f, -0.598f) * _e1161);
    let _e1163 = uv_1;
    let _e1164 = offset_12;
    let _e1166 = lo;
    let _e1167 = hi;
    q_13 = clamp((_e1163 + _e1164), _e1166, _e1167);
    let _e1169 = z;
    let _e1170 = slope;
    let _e1171 = offset_12;
    let _e1173 = limit;
    let _e1175 = limit;
    plane_12 = (_e1169 + clamp(dot(_e1170, _e1171), -(_e1173), _e1175));
    let _e1178 = (*i);
    let _e1181 = q_13[0u];
    let _e1183 = count;
    let _e1186 = q_13[1u];
    let _e1188 = textureSampleLevel(shadowMapTexture, shadowMapSampler, vec2<f32>(((f32(_e1178) + _e1181) / _e1183), _e1186), 0f);
    d_12 = _e1188.x;
    let _e1190 = lightEnters;
    if _e1190 {
        let _e1191 = plane_12;
        let _e1192 = d_12;
        let _e1194 = (*i);
        let _e1197 = unnamed_1.cascadeDepths[_e1194];
        param_15 = ((_e1191 - _e1192) * _e1197);
        let _e1199 = pastOccluder_u0028_f1_u003b((&param_15));
        local_15 = _e1199;
    } else {
        let _e1200 = plane_12;
        let _e1201 = d_12;
        local_15 = step(_e1200, _e1201);
    }
    let _e1203 = local_15;
    let _e1204 = v;
    v = (_e1204 + _e1203);
    let _e1206 = v;
    return (_e1206 / 12f);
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

    let _e442 = (*p_4);
    let _e444 = unnamed.camera;
    let _e448 = unnamed_1.cascadeView;
    depth = dot((_e442 - _e444.xyz), _e448.xyz);
    let _e453 = unnamed_1.cascadeView[3u];
    count_1 = i32(_e453);
    let _e457 = unnamed_1.cascadeSettings[3u];
    previous = _e457;
    i_1 = 0i;
    loop {
        let _e458 = i_1;
        if (_e458 < 4i) {
            let _e460 = i_1;
            let _e461 = count_1;
            if (_e460 >= _e461) {
                break;
            }
            let _e463 = i_1;
            let _e466 = unnamed_1.cascadeSplits[_e463];
            split = _e466;
            let _e467 = depth;
            let _e468 = split;
            if (_e467 <= _e468) {
                let _e470 = i_1;
                param_16 = _e470;
                let _e471 = (*p_4);
                param_17 = _e471;
                let _e472 = (*n_2);
                param_18 = _e472;
                let _e473 = (*dpdx_2);
                param_19 = _e473;
                let _e474 = (*dpdy_2);
                param_20 = _e474;
                let _e475 = cascadeVisibility_u0028_i1_u003b_vf3_u003b_vf3_u003b_vf3_u003b_vf3_u003b((&param_16), (&param_17), (&param_18), (&param_19), (&param_20));
                v_1 = _e475;
                let _e476 = split;
                let _e477 = previous;
                let _e481 = unnamed_1.cascadeSettings[0u];
                band = ((_e476 - _e477) * _e481);
                let _e483 = band;
                if (_e483 > 0f) {
                    let _e485 = split;
                    let _e486 = band;
                    let _e488 = split;
                    let _e489 = depth;
                    local_16 = smoothstep((_e485 - _e486), _e488, _e489);
                } else {
                    local_16 = 0f;
                }
                let _e491 = local_16;
                f_1 = _e491;
                let _e492 = f_1;
                if (_e492 > 0f) {
                    let _e494 = v_1;
                    let _e495 = i_1;
                    let _e497 = count_1;
                    if ((_e495 + 1i) < _e497) {
                        let _e499 = i_1;
                        param_21 = (_e499 + 1i);
                        let _e501 = (*p_4);
                        param_22 = _e501;
                        let _e502 = (*n_2);
                        param_23 = _e502;
                        let _e503 = (*dpdx_2);
                        param_24 = _e503;
                        let _e504 = (*dpdy_2);
                        param_25 = _e504;
                        let _e505 = cascadeVisibility_u0028_i1_u003b_vf3_u003b_vf3_u003b_vf3_u003b_vf3_u003b((&param_21), (&param_22), (&param_23), (&param_24), (&param_25));
                        local_17 = _e505;
                    } else {
                        local_17 = 1f;
                    }
                    let _e506 = local_17;
                    let _e507 = f_1;
                    v_1 = mix(_e494, _e506, _e507);
                }
                let _e509 = v_1;
                return _e509;
            }
            let _e510 = split;
            previous = _e510;
            continue;
        } else {
            break;
        }
        continuing {
            let _e511 = i_1;
            i_1 = (_e511 + 1i);
        }
    }
    return 1f;
}

fn sunTap_u0028_f1_u003b_vf2_u003b_f1_u003b(z_1: ptr<function, f32>, uv_2: ptr<function, vec2<f32>>, range: ptr<function, f32>) -> f32 {
    var d_13: f32;
    var local_18: f32;
    var param_26: f32;

    let _e424 = (*uv_2);
    let _e425 = textureSample(shadowMapTexture, shadowMapSampler, _e424);
    d_13 = _e425.x;
    let _e427 = entersSurface_u0028_();
    if _e427 {
        let _e428 = (*z_1);
        let _e429 = d_13;
        let _e431 = (*range);
        param_26 = ((_e428 - _e429) * _e431);
        let _e433 = pastOccluder_u0028_f1_u003b((&param_26));
        local_18 = _e433;
    } else {
        let _e434 = (*z_1);
        let _e435 = d_13;
        local_18 = step(_e434, _e435);
    }
    let _e437 = local_18;
    return _e437;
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
    var phi_544_: bool;
    var phi_551_: bool;

    let _e442 = (*p_5);
    let _e444 = (*p_5);
    edge = min(_e442.xy, (vec2(1f) - _e444.xy));
    let _e450 = edge[0u];
    let _e452 = edge[1u];
    fade = smoothstep(0f, 0.065f, min(_e450, _e452));
    let _e455 = fade;
    let _e456 = (_e455 == 0f);
    phi_544_ = _e456;
    if !(_e456) {
        let _e459 = (*p_5)[2u];
        phi_544_ = (_e459 < 0f);
    }
    let _e462 = phi_544_;
    phi_551_ = _e462;
    if !(_e462) {
        let _e465 = (*p_5)[2u];
        phi_551_ = (_e465 > 1f);
    }
    let _e468 = phi_551_;
    if _e468 {
        return 1f;
    }
    let _e469 = textureDimensions(shadowMapTexture, 0i);
    d_14 = (vec2(0.78f) / vec2<f32>(vec2<i32>(_e469)));
    let _e475 = (*p_5)[2u];
    z_2 = (_e475 - 0.00024f);
    range_1 = 0f;
    let _e480 = unnamed.drawLightProjection[0][2u];
    let _e484 = unnamed.drawLightProjection[1][2u];
    let _e488 = unnamed.drawLightProjection[2][2u];
    range_1 = (1f / max(length(vec3<f32>(_e480, _e484, _e488)), 0.000001f));
    let _e493 = z_2;
    param_27 = _e493;
    let _e494 = (*p_5);
    param_28 = _e494.xy;
    let _e496 = range_1;
    param_29 = _e496;
    let _e497 = sunTap_u0028_f1_u003b_vf2_u003b_f1_u003b((&param_27), (&param_28), (&param_29));
    v_2 = _e497;
    let _e498 = d_14;
    a_1 = (_e498 * vec2<f32>(0.53f, 1.23f));
    let _e500 = d_14;
    b = (_e500 * vec2<f32>(1.23f, -0.53f));
    let _e502 = (*p_5);
    let _e504 = a_1;
    let _e506 = z_2;
    param_30 = _e506;
    param_31 = (_e502.xy + _e504);
    let _e507 = range_1;
    param_32 = _e507;
    let _e508 = sunTap_u0028_f1_u003b_vf2_u003b_f1_u003b((&param_30), (&param_31), (&param_32));
    let _e509 = (*p_5);
    let _e511 = a_1;
    let _e513 = z_2;
    param_33 = _e513;
    param_34 = (_e509.xy - _e511);
    let _e514 = range_1;
    param_35 = _e514;
    let _e515 = sunTap_u0028_f1_u003b_vf2_u003b_f1_u003b((&param_33), (&param_34), (&param_35));
    let _e517 = v_2;
    v_2 = (_e517 + (_e508 + _e515));
    let _e519 = (*p_5);
    let _e521 = b;
    let _e523 = z_2;
    param_36 = _e523;
    param_37 = (_e519.xy + _e521);
    let _e524 = range_1;
    param_38 = _e524;
    let _e525 = sunTap_u0028_f1_u003b_vf2_u003b_f1_u003b((&param_36), (&param_37), (&param_38));
    let _e526 = (*p_5);
    let _e528 = b;
    let _e530 = z_2;
    param_39 = _e530;
    param_40 = (_e526.xy - _e528);
    let _e531 = range_1;
    param_41 = _e531;
    let _e532 = sunTap_u0028_f1_u003b_vf2_u003b_f1_u003b((&param_39), (&param_40), (&param_41));
    let _e534 = v_2;
    v_2 = (_e534 + (_e525 + _e532));
    let _e536 = v_2;
    let _e538 = fade;
    return mix(1f, (_e536 * 0.2f), _e538);
}

fn smokePass_u0028_vf4_u003b_vf4_u003b_f1_u003b(smokeNear: ptr<function, vec4<f32>>, smokeFar: ptr<function, vec4<f32>>, at: ptr<function, f32>) -> f32 {
    var k_1: i32;
    var before: f32;
    var local_19: f32;
    var local_20: f32;
    var smokeAfter: f32;
    var local_21: f32;

    let _e427 = (*at);
    (*at) = clamp(_e427, 0f, 8f);
    let _e429 = (*at);
    k_1 = min(i32(_e429), 7i);
    let _e432 = k_1;
    if (_e432 == 0i) {
        local_19 = 0f;
    } else {
        let _e434 = k_1;
        if (_e434 <= 4i) {
            let _e436 = k_1;
            let _e439 = (*smokeNear)[(_e436 - 1i)];
            local_20 = _e439;
        } else {
            let _e440 = k_1;
            let _e443 = (*smokeFar)[(_e440 - 5i)];
            local_20 = _e443;
        }
        let _e444 = local_20;
        local_19 = _e444;
    }
    let _e445 = local_19;
    before = _e445;
    let _e446 = k_1;
    if (_e446 < 4i) {
        let _e448 = k_1;
        let _e450 = (*smokeNear)[_e448];
        local_21 = _e450;
    } else {
        let _e451 = k_1;
        let _e454 = (*smokeFar)[(_e451 - 4i)];
        local_21 = _e454;
    }
    let _e455 = local_21;
    smokeAfter = _e455;
    let _e456 = before;
    let _e457 = smokeAfter;
    let _e458 = (*at);
    let _e459 = k_1;
    return exp(-(mix(_e456, _e457, (_e458 - f32(_e459)))));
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
    var phi_2415_: bool;
    var phi_2454_: bool;
    var phi_2465_: bool;

    phi_2415_ = NO_SMOKE_SHADOWS;
    if !(NO_SMOKE_SHADOWS) {
        let _e440 = unnamed_1.smokeMap[3i][2u];
        phi_2415_ = (_e440 < 0.5f);
    }
    let _e443 = phi_2415_;
    if _e443 {
        return 1f;
    }
    let _e446 = unnamed_1.smokeMap[2i];
    let _e447 = (*p_6);
    at_1 = dot(_e446, vec4<f32>(_e447.x, _e447.y, _e447.z, 1f));
    let _e455 = unnamed_1.smokeMap[0i];
    let _e456 = (*p_6);
    let _e464 = unnamed_1.smokeMap[1i];
    let _e465 = (*p_6);
    uv_3 = vec2<f32>(dot(_e455, vec4<f32>(_e456.x, _e456.y, _e456.z, 1f)), dot(_e464, vec4<f32>(_e465.x, _e465.y, _e465.z, 1f)));
    let _e472 = at_1;
    let _e473 = (_e472 <= 0f);
    phi_2454_ = _e473;
    if !(_e473) {
        let _e475 = uv_3;
        phi_2454_ = any((_e475 < vec2<f32>(0f, 0f)));
    }
    let _e479 = phi_2454_;
    phi_2465_ = _e479;
    if !(_e479) {
        let _e481 = uv_3;
        let _e485 = unnamed_1.smokeMap[3i][1u];
        phi_2465_ = any((_e481 >= vec2((_e485 - 1f))));
    }
    let _e491 = phi_2465_;
    if _e491 {
        return 1f;
    }
    let _e492 = uv_3;
    a_2 = vec2<i32>(_e492);
    side = vec2<i32>(2i, 1i);
    let _e497 = unnamed_1.smokeMap[3i][0u];
    let _e500 = a_2;
    let _e501 = side;
    corner = (vec2<i32>(i32(_e497), 0i) + (_e500 * _e501));
    let _e504 = uv_3;
    let _e505 = a_2;
    f_2 = (_e504 - vec2<f32>(_e505));
    smokeNear_1 = vec4<f32>(0f, 0f, 0f, 0f);
    smokeFar_1 = vec4<f32>(0f, 0f, 0f, 0f);
    n_3 = 0i;
    loop {
        let _e508 = n_3;
        if (_e508 < 4i) {
            let _e510 = n_3;
            let _e512 = n_3;
            smokeStep = vec2<i32>((_e510 & 1i), (_e512 >> u32(1i)));
            let _e516 = corner;
            let _e517 = smokeStep;
            let _e518 = side;
            texel_1 = (_e516 + (_e517 * _e518));
            let _e522 = smokeStep[0u];
            if (_e522 == 1i) {
                let _e525 = f_2[0u];
                local_22 = _e525;
            } else {
                let _e527 = f_2[0u];
                local_22 = (1f - _e527);
            }
            let _e529 = local_22;
            let _e531 = smokeStep[1u];
            if (_e531 == 1i) {
                let _e534 = f_2[1u];
                local_23 = _e534;
            } else {
                let _e536 = f_2[1u];
                local_23 = (1f - _e536);
            }
            let _e538 = local_23;
            share = (_e529 * _e538);
            let _e540 = share;
            let _e541 = texel_1;
            let _e542 = textureLoad(localLightDataTexture, _e541, 0i);
            let _e544 = smokeNear_1;
            smokeNear_1 = (_e544 + (_e542 * _e540));
            let _e546 = share;
            let _e547 = texel_1;
            let _e549 = textureLoad(localLightDataTexture, (_e547 + vec2<i32>(1i, 0i)), 0i);
            let _e551 = smokeFar_1;
            smokeFar_1 = (_e551 + (_e549 * _e546));
            continue;
        } else {
            break;
        }
        continuing {
            let _e553 = n_3;
            n_3 = (_e553 + 1i);
        }
    }
    let _e555 = smokeNear_1;
    param_42 = _e555;
    let _e556 = smokeFar_1;
    param_43 = _e556;
    let _e557 = at_1;
    param_44 = _e557;
    let _e558 = smokePass_u0028_vf4_u003b_vf4_u003b_f1_u003b((&param_42), (&param_43), (&param_44));
    return _e558;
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
    var phi_2151_: bool;
    var phi_2158_: bool;
    var phi_2165_: bool;

    phi_2151_ = NO_CLOUD_SHADOWS;
    if !(NO_CLOUD_SHADOWS) {
        let _e434 = (*layer)[1u];
        phi_2151_ = (_e434 <= 0f);
    }
    let _e437 = phi_2151_;
    phi_2158_ = _e437;
    if !(_e437) {
        let _e440 = (*map)[3u];
        phi_2158_ = (_e440 <= 0f);
    }
    let _e443 = phi_2158_;
    phi_2165_ = _e443;
    if !(_e443) {
        let _e446 = (*l_1)[1u];
        phi_2165_ = (_e446 <= 0.01f);
    }
    let _e449 = phi_2165_;
    if _e449 {
        return 1f;
    }
    let _e451 = (*p_7)[1u];
    let _e453 = (*layer)[0u];
    let _e456 = (*layer)[1u];
    h = max(((_e451 - _e453) / _e456), 0f);
    let _e459 = h;
    if (_e459 >= 1f) {
        return 1f;
    }
    let _e461 = (*p_7);
    let _e463 = (*l_1);
    let _e466 = (*layer)[0u];
    let _e468 = (*p_7)[1u];
    let _e471 = (*l_1)[1u];
    let _e475 = (*layer);
    let _e479 = (*map)[0u];
    at_2 = ((((_e461.xz + (_e463.xz * ((_e466 - _e468) / _e471))) - _e475.zw) * _e479) - vec2(0.5f));
    let _e483 = at_2;
    side_1 = abs(((_e483 / vec2(127.5f)) - vec2(1f)));
    let _e490 = side_1[0u];
    let _e492 = side_1[1u];
    inside = (1f - smoothstep(0.85f, 0.99f, max(_e490, _e492)));
    let _e497 = (*map)[2u];
    light_2 = _e497;
    let _e498 = inside;
    if (_e498 > 0f) {
        let _e500 = at_2;
        let _e503 = (*map)[1u];
        texel_2 = (vec2<i32>(_e500) + vec2<i32>(i32(_e503), 0i));
        let _e507 = at_2;
        f_3 = fract(_e507);
        let _e509 = texel_2;
        let _e510 = textureLoad(localLightDataTexture, _e509, 0i);
        let _e511 = texel_2;
        let _e513 = textureLoad(localLightDataTexture, (_e511 + vec2<i32>(1i, 0i)), 0i);
        let _e515 = f_3[0u];
        let _e518 = texel_2;
        let _e520 = textureLoad(localLightDataTexture, (_e518 + vec2<i32>(0i, 1i)), 0i);
        let _e521 = texel_2;
        let _e523 = textureLoad(localLightDataTexture, (_e521 + vec2<i32>(1i, 1i)), 0i);
        let _e525 = f_3[0u];
        let _e529 = f_3[1u];
        depth_1 = mix(mix(_e510, _e513, vec4(_e515)), mix(_e520, _e523, vec4(_e525)), vec4(_e529));
        let _e532 = h;
        part = i32((4f * _e532));
        let _e535 = light_2;
        let _e536 = part;
        let _e538 = depth_1[_e536];
        let _e539 = part;
        if (_e539 < 3i) {
            let _e541 = part;
            let _e544 = depth_1[(_e541 + 1i)];
            local_24 = _e544;
        } else {
            local_24 = 0f;
        }
        let _e545 = local_24;
        let _e546 = h;
        let _e552 = inside;
        light_2 = mix(_e535, exp(-(mix(_e538, _e545, fract((4f * _e546))))), _e552);
    }
    let _e554 = light_2;
    let _e556 = (*map)[3u];
    return mix(1f, _e554, _e556);
}

fn unitOr_u0028_vf3_u003b_vf3_u003b(v_3: ptr<function, vec3<f32>>, fallback: ptr<function, vec3<f32>>) -> vec3<f32> {
    var length2_: f32;
    var local_25: vec3<f32>;

    let _e422 = (*v_3);
    let _e423 = (*v_3);
    length2_ = dot(_e422, _e423);
    let _e425 = length2_;
    if (_e425 > 0.00000000000000000001f) {
        let _e427 = (*v_3);
        let _e428 = length2_;
        local_25 = (_e427 * inverseSqrt(_e428));
    } else {
        let _e431 = (*fallback);
        local_25 = _e431;
    }
    let _e432 = local_25;
    return _e432;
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
    var phi_2847_: bool;

    let _e460 = unnamed.sun;
    param_45 = _e460.xyz;
    param_46 = vec3<f32>(0f, 0f, 0f);
    let _e462 = unitOr_u0028_vf3_u003b_vf3_u003b((&param_45), (&param_46));
    l_2 = _e462;
    let _e463 = world_1;
    param_47 = _e463;
    let _e464 = l_2;
    param_48 = _e464;
    let _e466 = unnamed_1.cloudLayer;
    param_49 = _e466;
    let _e468 = unnamed_1.cloudMap;
    param_50 = _e468;
    let _e469 = cloudShadow_u0028_vf3_u003b_vf3_u003b_vf4_u003b_vf4_u003b((&param_47), (&param_48), (&param_49), (&param_50));
    clouds = _e469;
    let _e470 = world_1;
    let _e471 = smokeBall;
    let _e475 = smokeBall[3u];
    let _e476 = l_2;
    param_51 = ((_e470 + _e471.xyz) + (_e476 * _e475));
    let _e479 = smokeSun_u0028_vf3_u003b((&param_51));
    let _e480 = clouds;
    clouds = (_e480 * _e479);
    phi_2847_ = NO_CASCADES;
    if !(NO_CASCADES) {
        let _e485 = unnamed_1.cascadeView[3u];
        phi_2847_ = (_e485 < 0.5f);
    }
    let _e488 = phi_2847_;
    if _e488 {
        let _e490 = unnamed.drawLightProjection;
        let _e491 = world_1;
        let _e492 = surfaceNormal_1;
        let _e494 = (_e491 + (_e492 * 0.022f));
        shadowCoord = (_e490 * vec4<f32>(_e494.x, _e494.y, _e494.z, 1f)).xyz;
        let _e501 = shadowCoord;
        let _e505 = ((_e501.xy * vec2<f32>(0.5f, -0.5f)) + vec2(0.5f));
        shadowCoord[0u] = _e505.x;
        shadowCoord[1u] = _e505.y;
        let _e510 = entersSurface_u0028_();
        if _e510 {
            let _e512 = unnamed.drawLightProjection;
            let _e513 = world_1;
            let _e514 = shadowOffset;
            let _e515 = (_e513 + _e514);
            param_52 = (((_e512 * vec4<f32>(_e515.x, _e515.y, _e515.z, 1f)).xyz * vec3<f32>(0.5f, -0.5f, 1f)) + vec3<f32>(0.5f, 0.5f, 0f));
            let _e524 = visibility_u0028_vf3_u003b((&param_52));
            let _e525 = clouds;
            return (_e524 * _e525);
        }
        let _e527 = (*through);
        if (_e527 > 0f) {
            let _e529 = shadowCoord;
            let _e531 = unnamed.drawLightProjection;
            let _e532 = l_2;
            let _e533 = (*through);
            let _e534 = (_e532 * _e533);
            param_53 = (_e529 + ((_e531 * vec4<f32>(_e534.x, _e534.y, _e534.z, 0f)).xyz * vec3<f32>(0.5f, -0.5f, 1f)));
            let _e543 = visibility_u0028_vf3_u003b((&param_53));
            let _e544 = clouds;
            return (_e543 * _e544);
        }
        let _e546 = shadowCoord;
        param_54 = _e546;
        let _e547 = visibility_u0028_vf3_u003b((&param_54));
        let _e548 = clouds;
        return (_e547 * _e548);
    }
    let _e550 = (*n_4);
    let _e551 = l_2;
    if (dot(_e550, _e551) < 0f) {
        let _e554 = (*n_4);
        local_26 = -(_e554);
    } else {
        let _e556 = (*n_4);
        local_26 = _e556;
    }
    let _e557 = local_26;
    b_1 = _e557;
    let _e558 = entersSurface_u0028_();
    lightEnters_1 = _e558;
    let _e559 = lightEnters_1;
    if _e559 {
        let _e560 = world_1;
        let _e561 = shadowOffset;
        param_55 = (_e560 + _e561);
        let _e563 = l_2;
        param_56 = _e563;
        let _e564 = (*dpdx_3);
        param_57 = _e564;
        let _e565 = (*dpdy_3);
        param_58 = _e565;
        let _e566 = cascadedVisibility_u0028_vf3_u003b_vf3_u003b_vf3_u003b_vf3_u003b((&param_55), (&param_56), (&param_57), (&param_58));
        let _e567 = clouds;
        return (_e566 * _e567);
    }
    let _e569 = (*through);
    if (_e569 > 0f) {
        let _e571 = world_1;
        let _e572 = l_2;
        let _e573 = (*through);
        param_59 = (_e571 + (_e572 * _e573));
        let _e576 = b_1;
        param_60 = _e576;
        let _e577 = (*dpdx_3);
        param_61 = _e577;
        let _e578 = (*dpdy_3);
        param_62 = _e578;
        let _e579 = cascadedVisibility_u0028_vf3_u003b_vf3_u003b_vf3_u003b_vf3_u003b((&param_59), (&param_60), (&param_61), (&param_62));
        let _e580 = clouds;
        return (_e579 * _e580);
    }
    let _e582 = world_1;
    param_63 = _e582;
    let _e583 = b_1;
    param_64 = _e583;
    let _e584 = (*dpdx_3);
    param_65 = _e584;
    let _e585 = (*dpdy_3);
    param_66 = _e585;
    let _e586 = cascadedVisibility_u0028_vf3_u003b_vf3_u003b_vf3_u003b_vf3_u003b((&param_63), (&param_64), (&param_65), (&param_66));
    mapped = _e586;
    let _e587 = mapped;
    if (_e587 > 0f) {
        let _e589 = mapped;
        let _e590 = world_1;
        param_67 = _e590;
        let _e591 = b_1;
        param_68 = _e591;
        let _e592 = l_2;
        param_69 = _e592;
        let _e593 = (*dpdx_3);
        param_70 = _e593;
        let _e594 = (*dpdy_3);
        param_71 = _e594;
        let _e595 = (*depthSlope_1);
        param_72 = _e595;
        let _e596 = contactShadow_u0028_vf3_u003b_vf3_u003b_vf3_u003b_vf3_u003b_vf3_u003b_vf2_u003b((&param_67), (&param_68), (&param_69), (&param_70), (&param_71), (&param_72));
        let _e598 = clouds;
        local_27 = ((_e589 * _e596) * _e598);
    } else {
        local_27 = 0f;
    }
    let _e600 = local_27;
    return _e600;
}

fn linearToSrgb_u0028_vf3_u003b(c_2: ptr<function, vec3<f32>>) -> vec3<f32> {
    let _e419 = (*c_2);
    (*c_2) = clamp(_e419, vec3(0f), vec3(1f));
    let _e423 = (*c_2);
    let _e428 = (*c_2);
    let _e430 = (*c_2);
    return select(((pow(_e423, vec3<f32>(0.41666666f, 0.41666666f, 0.41666666f)) * 1.055f) - vec3(0.055f)), (_e428 * 12.92f), (_e430 <= vec3<f32>(0.0031308f, 0.0031308f, 0.0031308f)));
}

fn bakedTexel_u0028_i1_u003b_i1_u003b(x: ptr<function, i32>, y: ptr<function, i32>) -> vec4<f32> {
    let _e422 = unnamed_1.bakedLight[0i];
    let _e425 = (*x);
    let _e426 = (*y);
    let _e429 = textureLoad(environmentMapTexture, (vec2<i32>(_e422.xy) + vec2<i32>(_e425, _e426)), 0i);
    return _e429;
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
    var phi_5176_: bool;
    var phi_5183_: bool;

    let _e441 = unnamed_1.bakedLight[3i];
    count_2 = vec3<i32>(_e441.xyz);
    phi_5176_ = NO_BAKED_LIGHT;
    if !(NO_BAKED_LIGHT) {
        let _e448 = unnamed_1.bakedLight[0i][2u];
        phi_5176_ = (_e448 < 0.5f);
    }
    let _e451 = phi_5176_;
    phi_5183_ = _e451;
    if !(_e451) {
        let _e454 = count_2[0u];
        phi_5183_ = (_e454 < 1i);
    }
    let _e457 = phi_5183_;
    if _e457 {
        return vec3<f32>(0f, 0f, 0f);
    }
    let _e458 = world_1;
    let _e461 = unnamed_1.bakedLight[1i];
    let _e466 = unnamed_1.bakedLight[2i];
    cell = ((_e458 - _e461.xyz) / _e466.xyz);
    let _e469 = count_2;
    last = vec3<f32>((_e469 - vec3(1i)));
    let _e473 = cell;
    let _e475 = cell;
    let _e476 = last;
    beyond = max(-(_e473), (_e475 - _e476));
    let _e480 = beyond[0u];
    let _e482 = beyond[1u];
    let _e484 = beyond[2u];
    if (max(_e480, max(_e482, _e484)) >= 1f) {
        return vec3<f32>(0f, 0f, 0f);
    }
    let _e488 = cell;
    let _e492 = last;
    at_3 = vec3<i32>(clamp(floor((_e488 + vec3(0.5f))), vec3<f32>(0f, 0f, 0f), _e492));
    let _e498 = unnamed_1.bakedLight[0i][2u];
    columns = (i32(_e498) / 8i);
    let _e502 = at_3[2u];
    let _e504 = count_2[1u];
    let _e507 = at_3[1u];
    let _e510 = count_2[0u];
    let _e513 = at_3[0u];
    index = ((((_e502 * _e504) + _e507) * _e510) + _e513);
    let _e515 = index;
    let _e516 = columns;
    x_1 = ((_e515 - (i32(floor((f32(_e515) / f32(_e516)))) * _e516)) * 8i);
    let _e528 = unnamed_1.bakedLight[1i][3u];
    let _e530 = index;
    let _e531 = columns;
    y_1 = (i32(_e528) + ((_e530 / _e531) * 9i));
    let _e535 = x_1;
    param_73 = (_e535 + 3i);
    let _e537 = y_1;
    param_74 = _e537;
    let _e538 = bakedTexel_u0028_i1_u003b_i1_u003b((&param_73), (&param_74));
    if (_e538.x < 0.5f) {
        return vec3<f32>(1f, 0f, 1f);
    }
    let _e541 = (*n_5);
    across = vec4<f32>(1f, _e541.x, _e541.y, _e541.z);
    let _e546 = x_1;
    param_75 = _e546;
    let _e547 = y_1;
    param_76 = _e547;
    let _e548 = bakedTexel_u0028_i1_u003b_i1_u003b((&param_75), (&param_76));
    let _e549 = across;
    let _e551 = x_1;
    param_77 = (_e551 + 1i);
    let _e553 = y_1;
    param_78 = _e553;
    let _e554 = bakedTexel_u0028_i1_u003b_i1_u003b((&param_77), (&param_78));
    let _e555 = across;
    let _e557 = x_1;
    param_79 = (_e557 + 2i);
    let _e559 = y_1;
    param_80 = _e559;
    let _e560 = bakedTexel_u0028_i1_u003b_i1_u003b((&param_79), (&param_80));
    let _e561 = across;
    light_3 = vec3<f32>(dot(_e548, _e549), dot(_e554, _e555), dot(_e560, _e561));
    let _e564 = light_3;
    let _e568 = unnamed_1.skyLight[1i];
    let _e573 = unnamed.sun[3u];
    param_81 = ((max(_e564, vec3<f32>(0f, 0f, 0f)) * _e568.xyz) * _e573);
    let _e575 = linearToSrgb_u0028_vf3_u003b((&param_81));
    return _e575;
}

fn debugDraw_u0028_() -> i32 {
    let _e419 = surfaceMode[2u];
    return i32(_e419);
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
    let _e433 = (*view);
    if (_e433 == 1i) {
        let _e435 = (*base);
        param_82 = _e435;
        let _e436 = linearToSrgb_u0028_vf3_u003b((&param_82));
        c_3 = _e436;
    } else {
        let _e437 = (*view);
        if (_e437 == 2i) {
            let _e439 = (*n_6);
            c_3 = clamp(((_e439 * 0.5f) + vec3(0.5f)), vec3(0f), vec3(1f));
        } else {
            let _e446 = (*view);
            if (_e446 == 3i) {
                let _e448 = (*roughness);
                c_3 = vec3(_e448);
            } else {
                let _e450 = (*view);
                if (_e450 == 4i) {
                    let _e452 = world_1;
                    let _e454 = unnamed.camera;
                    c_3 = vec3(clamp((1f - (log2((1f + distance(_e452, _e454.xyz))) / 10.001409f)), 0f, 1f));
                } else {
                    let _e463 = (*view);
                    if (_e463 == 5i) {
                        let _e465 = debugDraw_u0028_();
                        id = ((bitcast<u32>((_e465 + 1i)) * 10368889u) & 16777215u);
                        let _e470 = id;
                        let _e474 = id;
                        let _e479 = id;
                        c_3 = (vec3<f32>(f32((_e470 >> u32(16i))), f32(((_e474 >> u32(8i)) & 255u)), f32((_e479 & 255u))) / vec3(255f));
                    } else {
                        let _e485 = (*view);
                        if (_e485 == 6i) {
                            let _e487 = (*direct);
                            param_83 = _e487;
                            let _e488 = linearToSrgb_u0028_vf3_u003b((&param_83));
                            c_3 = _e488;
                        } else {
                            let _e489 = (*view);
                            if (_e489 == 7i) {
                                let _e491 = (*indirect);
                                param_84 = _e491;
                                let _e492 = linearToSrgb_u0028_vf3_u003b((&param_84));
                                c_3 = _e492;
                            } else {
                                let _e493 = (*view);
                                if (_e493 == 8i) {
                                    let _e495 = (*reflection);
                                    param_85 = _e495;
                                    let _e496 = linearToSrgb_u0028_vf3_u003b((&param_85));
                                    c_3 = _e496;
                                } else {
                                    let _e497 = (*view);
                                    if (_e497 == 9i) {
                                        let _e499 = (*shadow);
                                        c_3 = vec3(_e499);
                                    } else {
                                        let _e501 = (*view);
                                        if (_e501 == 12i) {
                                            let _e503 = (*n_6);
                                            param_86 = _e503;
                                            let _e504 = nearestProbe_u0028_vf3_u003b((&param_86));
                                            c_3 = _e504;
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
    let _e505 = c_3;
    return vec4<f32>(_e505.x, _e505.y, _e505.z, 1f);
}

fn grade_u0028_vf3_u003b_vf2_u003b(c_4: ptr<function, vec3<f32>>, ndc_1: ptr<function, vec2<f32>>) -> vec3<f32> {
    var toe: vec3<f32>;

    let _e423 = unnamed.sun[3u];
    let _e424 = (*c_4);
    (*c_4) = (_e424 * _e423);
    let _e426 = (*c_4);
    toe = max(vec3<f32>(0f, 0f, 0f), (_e426 - vec3(0.68f)));
    let _e430 = (*c_4);
    let _e432 = toe;
    let _e434 = toe;
    (*c_4) = (min(_e430, vec3<f32>(0.68f, 0.68f, 0.68f)) + ((_e432 * 0.34f) / (_e434 + vec3(0.34f))));
    let _e439 = (*c_4);
    (*c_4) = (((_e439 - vec3(0.43f)) * 1.105f) + vec3(0.43f));
    let _e445 = (*c_4);
    let _e448 = (*c_4);
    (*c_4) = mix(vec3(dot(_e445, vec3<f32>(0.24f, 0.67f, 0.09f))), _e448, vec3(1.11f));
    let _e452 = (*c_4)[2u];
    let _e456 = (*c_4);
    (*c_4) = (_e456 + (vec3<f32>(0.012f, 0.021f, 0.046f) * (1f - smoothstep(0f, 0.52f, _e452))));
    let _e458 = (*c_4);
    let _e459 = (*ndc_1);
    let _e460 = (*ndc_1);
    return (_e458 * (1f - (0.105f * dot(_e459, _e460))));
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

    let _e431 = (*dir)[1u];
    up = max(_e431, 0f);
    let _e434 = unnamed.fog;
    let _e436 = up;
    c_5 = mix(_e434.xyz, vec3<f32>(0.23f, 0.53f, 0.74f), vec3(smoothstep(0f, 0.54f, _e436)));
    let _e440 = c_5;
    let _e441 = up;
    c_5 = mix(_e440, vec3<f32>(0.105f, 0.275f, 0.52f), vec3(smoothstep(0.46f, 1f, _e441)));
    let _e445 = (*light_4);
    halo = pow(_e445, 9f);
    let _e447 = halo;
    let _e449 = c_5;
    c_5 = (_e449 + (vec3<f32>(0.39f, 0.205f, 0.035f) * _e447));
    let _e451 = (*dir);
    let _e453 = up;
    let _e459 = unnamed.camera[3u];
    st = ((_e451.xz * (1.65f / (_e453 + 0.085f))) + vec2<f32>((_e459 * 0.009f), 0f));
    let _e463 = st;
    param_87 = _e463;
    let _e464 = noise2_u0028_vf2_u003b((&param_87));
    let _e466 = st;
    param_88 = (_e466 * 2.15f);
    let _e468 = noise2_u0028_vf2_u003b((&param_88));
    let _e471 = st;
    param_89 = (_e471 * 5.2f);
    let _e473 = noise2_u0028_vf2_u003b((&param_89));
    cloud = (((0.55f * _e464) + (0.29f * _e468)) + (0.16f * _e473));
    let _e476 = cloud;
    let _e478 = up;
    cover = (smoothstep(0.48f, 0.72f, _e476) * smoothstep(0.015f, 0.19f, _e478));
    let _e481 = cloud;
    cloudTint = mix(vec3<f32>(1f, 0.904f, 0.766f), vec3<f32>(0.606f, 0.655f, 0.733f), vec3(smoothstep(0.54f, 0.75f, _e481)));
    let _e485 = c_5;
    let _e486 = cloudTint;
    let _e487 = halo;
    let _e490 = cover;
    c_5 = mix(_e485, (_e486 + (vec3<f32>(0.28f, 0.152f, 0.025f) * _e487)), vec3((_e490 * 0.85f)));
    let _e494 = (*light_4);
    let _e497 = (*light_4);
    let _e502 = c_5;
    c_5 = (_e502 + (vec3<f32>(1f, 0.725f, 0.386f) * ((pow(_e494, 74f) * 0.55f) + (0.62f * pow(_e497, 580f)))));
    let _e504 = c_5;
    let _e505 = (*light_4);
    return (_e504 + (vec3<f32>(2f, 2f, 2f) * smoothstep(0.99965f, 0.99978f, _e505)));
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

    let _e427 = screenPosition[3u];
    reach_1 = _e427;
    let _e428 = reach_1;
    if (_e428 <= 0f) {
        return 1f;
    }
    let _e430 = screenPosition;
    let _e433 = screenPosition[2u];
    ndc_2 = (_e430.xy / vec2(_e433));
    let _e436 = ndc_2;
    uv_4 = ((_e436 * 0.5f) + vec2(0.5f));
    let _e441 = uv_4[1u];
    uv_4[1u] = (1f - _e441);
    let _e444 = uv_4;
    let _e445 = textureSampleLevel(sceneDepthTexture, sceneDepthSampler, _e444, 0f);
    d_15 = _e445.x;
    let _e447 = d_15;
    if (_e447 <= 0f) {
        return 1f;
    }
    let _e450 = unnamed_1.cameraInverse;
    let _e451 = ndc_2;
    let _e452 = d_15;
    hit_1 = (_e450 * vec4<f32>(_e451.x, _e451.y, _e452, 1f));
    let _e458 = hit_1[3u];
    let _e459 = hit_1;
    let _e462 = (_e459.xyz / vec3(_e458));
    hit_1[0u] = _e462.x;
    hit_1[1u] = _e462.y;
    hit_1[2u] = _e462.z;
    let _e469 = hit_1;
    let _e471 = world_1;
    behind = (_e469.xyz - _e471);
    let _e473 = behind;
    let _e474 = world_1;
    let _e476 = unnamed.camera;
    if (dot(_e473, (_e474 - _e476.xyz)) > 0f) {
        let _e481 = behind;
        local_28 = length(_e481);
    } else {
        local_28 = 0f;
    }
    let _e483 = local_28;
    gap_2 = _e483;
    let _e484 = reach_1;
    let _e485 = gap_2;
    return smoothstep(0f, _e484, _e485);
}

fn debugView_u0028_() -> i32 {
    if NO_DEBUG_VIEWS {
        return 0i;
    }
    let _e419 = surfaceMode[3u];
    return i32(_e419);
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

    let _e429 = unnamed.fog[3u];
    if (_e429 <= 0f) {
        let _e431 = (*c_6);
        return _e431;
    }
    let _e432 = world_1;
    let _e434 = unnamed.camera;
    path = (_e432 - _e434.xyz);
    let _e437 = path;
    dist = length(_e437);
    let _e439 = path;
    let _e440 = dist;
    let _e445 = unnamed.sun;
    light_5 = max(0f, dot((_e439 / vec3(max(_e440, 0.001f))), _e445.xyz));
    let _e451 = unnamed.fog[3u];
    let _e453 = dist;
    let _e458 = world_1[1u];
    air = (1f - exp(((-(_e451) * max(0f, (_e453 - 3f))) * (0.86f + (0.14f * clamp((1f - (_e458 * 0.05f)), 0f, 1f))))));
    let _e467 = light_5;
    param_90 = _e467;
    let _e468 = hazeColor_u0028_f1_u003b((&param_90));
    let _e469 = light_5;
    param_91 = _e469;
    let _e470 = hazeGlow_u0028_f1_u003b((&param_91));
    airColor = (_e468 + _e470);
    let _e472 = (*c_6);
    let _e473 = airColor;
    param_92 = _e473;
    let _e474 = srgbToLinear_u0028_vf3_u003b((&param_92));
    let _e475 = air;
    return mix(_e472, _e474, vec3(_e475));
}

fn rainHeight_u0028_vi2_u003b_i1_u003b(at_4: ptr<function, vec2<i32>>, layer_1: ptr<function, i32>) -> f32 {
    var side_2: i32;

    let _e424 = unnamed_1.rainMap[2i][1u];
    side_2 = i32(_e424);
    let _e426 = side_2;
    let _e428 = (*at_4);
    (*at_4) = (_e428 & vec2((_e426 - 1i)));
    let _e431 = (*layer_1);
    let _e432 = side_2;
    let _e438 = (*at_4)[0u];
    let _e443 = (*at_4)[1u];
    let _e445 = textureLoad(localLightDataTexture, vec2<i32>(((256i + (_e431 * (_e432 >> u32(2i)))) + (_e438 >> u32(2i))), _e443), 0i);
    let _e447 = (*at_4)[0u];
    let _e448 = (_e447 & 3i);
    return select(select(select(_e445[0i], _e445[1i], (1i == _e448)), _e445[2i], (2i == _e448)), _e445[3i], (3i == _e448));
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
    var phi_3223_: bool;

    let _e439 = (*layer_2);
    if (_e439 == 0i) {
        let _e444 = unnamed_1.rainMap[2i][2u];
        local_29 = _e444;
    } else {
        let _e448 = unnamed_1.rainMap[2i][3u];
        local_29 = _e448;
    }
    let _e449 = local_29;
    if (_e449 < 0.5f) {
        return 0f;
    }
    let _e451 = (*layer_2);
    let _e454 = unnamed_1.rainMap[_e451];
    window = _e454;
    let _e455 = (*p_8);
    let _e457 = window;
    let _e460 = (*p_8)[1u];
    let _e466 = unnamed_1.rainMap[2i][0u];
    let _e469 = (*n_7);
    at_5 = ((((_e455.xz + (_e457.zw * _e460)) / vec2(_e466)) + (_e469.xz * 1.5f)) - vec2(0.5f));
    let _e476 = (*p_8)[1u];
    let _e480 = unnamed_1.rainMap[2i][0u];
    let _e483 = (*n_7)[1u];
    height = (_e476 + ((1.5f * _e480) * _e483));
    let _e486 = at_5;
    first = floor(_e486);
    let _e488 = first;
    let _e489 = window;
    inside_1 = (_e488 - _e489.xy);
    let _e492 = inside_1;
    let _e494 = any((_e492 < vec2<f32>(0f, 0f)));
    phi_3223_ = _e494;
    if !(_e494) {
        let _e496 = inside_1;
        let _e500 = unnamed_1.rainMap[2i][1u];
        phi_3223_ = any((_e496 >= vec2((_e500 - 1f))));
    }
    let _e506 = phi_3223_;
    if _e506 {
        return 0f;
    }
    let _e507 = first;
    texel_3 = vec2<i32>(_e507);
    let _e509 = at_5;
    let _e510 = first;
    f_4 = (_e509 - _e510);
    let _e512 = texel_3;
    param_93 = _e512;
    let _e513 = (*layer_2);
    param_94 = _e513;
    let _e514 = rainHeight_u0028_vi2_u003b_i1_u003b((&param_93), (&param_94));
    let _e515 = texel_3;
    param_95 = (_e515 + vec2<i32>(1i, 0i));
    let _e517 = (*layer_2);
    param_96 = _e517;
    let _e518 = rainHeight_u0028_vi2_u003b_i1_u003b((&param_95), (&param_96));
    let _e519 = texel_3;
    param_97 = (_e519 + vec2<i32>(0i, 1i));
    let _e521 = (*layer_2);
    param_98 = _e521;
    let _e522 = rainHeight_u0028_vi2_u003b_i1_u003b((&param_97), (&param_98));
    let _e523 = texel_3;
    param_99 = (_e523 + vec2<i32>(1i, 1i));
    let _e525 = (*layer_2);
    param_100 = _e525;
    let _e526 = rainHeight_u0028_vi2_u003b_i1_u003b((&param_99), (&param_100));
    above = vec4<f32>(_e514, _e518, _e522, _e526);
    let _e528 = above;
    let _e529 = height;
    covered = select(vec4<f32>(0f, 0f, 0f, 0f), vec4<f32>(1f, 1f, 1f, 1f), (_e528 > vec4(_e529)));
    let _e534 = covered[0u];
    let _e536 = covered[1u];
    let _e538 = f_4[0u];
    let _e541 = covered[2u];
    let _e543 = covered[3u];
    let _e545 = f_4[0u];
    let _e548 = f_4[1u];
    return mix(mix(_e534, _e536, _e538), mix(_e541, _e543, _e545), _e548);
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

    let _e432 = unnamed_1.weatherData[1i][3u];
    count_3 = i32(_e432);
    let _e436 = unnamed_1.weatherData[2i];
    let _e441 = unnamed_1.weatherData[3i][3u];
    slant = (_e436.xy / vec2(max(_e441, 0.001f)));
    cover_1 = 0f;
    i_2 = 0i;
    loop {
        let _e445 = i_2;
        if (_e445 < 8i) {
            let _e447 = i_2;
            let _e448 = count_3;
            if (_e447 >= _e448) {
                break;
            }
            let _e450 = i_2;
            let _e455 = unnamed_1.weatherData[(4i + (2i * _e450))];
            lo_1 = _e455.xyz;
            let _e457 = i_2;
            let _e462 = unnamed_1.weatherData[(5i + (2i * _e457))];
            hi_1 = _e462.xyz;
            let _e465 = lo_1[1u];
            let _e467 = (*p_9)[1u];
            h_1 = (_e465 - _e467);
            let _e469 = h_1;
            if (_e469 < 0f) {
                continue;
            }
            let _e471 = (*p_9);
            let _e473 = slant;
            let _e474 = h_1;
            q_14 = (_e471.xz - (_e473 * _e474));
            let _e478 = q_14[0u];
            let _e480 = lo_1[0u];
            let _e483 = hi_1[0u];
            let _e485 = q_14[0u];
            let _e489 = q_14[1u];
            let _e491 = lo_1[2u];
            let _e494 = hi_1[2u];
            let _e496 = q_14[1u];
            inside_2 = min(min((_e478 - _e480), (_e483 - _e485)), min((_e489 - _e491), (_e494 - _e496)));
            let _e500 = h_1;
            edge_1 = (0.08f + (0.03f * _e500));
            let _e503 = cover_1;
            let _e504 = edge_1;
            let _e506 = edge_1;
            let _e507 = inside_2;
            cover_1 = max(_e503, smoothstep(-(_e504), _e506, _e507));
            continue;
        } else {
            break;
        }
        continuing {
            let _e510 = i_2;
            i_2 = (_e510 + 1i);
        }
    }
    let _e512 = cover_1;
    return _e512;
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

    let _e434 = unnamed_1.weatherData[1i][2u];
    flash = _e434;
    let _e435 = flash;
    if (NO_WEATHER || (_e435 <= 0f)) {
        return vec3<f32>(0f, 0f, 0f);
    }
    let _e438 = world_1;
    param_101 = _e438;
    let _e439 = shelterCover_u0028_vf3_u003b((&param_101));
    let _e440 = surfaceNormal_1;
    param_102 = _e440;
    param_103 = vec3<f32>(0f, 1f, 0f);
    let _e441 = unitOr_u0028_vf3_u003b_vf3_u003b((&param_102), (&param_103));
    let _e442 = world_1;
    param_104 = _e442;
    param_105 = _e441;
    param_106 = 0i;
    let _e443 = mapCover_u0028_vf3_u003b_vf3_u003b_i1_u003b((&param_104), (&param_105), (&param_106));
    cover_2 = max(_e439, _e443);
    let _e445 = cover_2;
    open = (1f - (0.75f * _e445));
    let _e448 = flash;
    let _e449 = open;
    let _e453 = unnamed_1.weatherData[3i];
    let _e456 = (*base_1);
    let _e458 = (*metallic);
    let _e461 = (*ao);
    let _e464 = (*n_8)[1u];
    return (((((_e453.xyz * (_e448 * _e449)) * _e456) * (1f - _e458)) * _e461) * (0.35f + (0.65f * max(_e464, 0f))));
}

fn innerTile_u0028_vf2_u003b_f1_u003b(uv_5: ptr<function, vec2<f32>>, pitch: ptr<function, f32>) -> vec2<f32> {
    let _e420 = (*uv_5);
    let _e421 = (*pitch);
    let _e426 = (*pitch);
    return ((vec2(1f) + (_e420 * (_e421 - 2f))) / vec2(_e426));
}

fn pointFace_u0028_vf3_u003b(ray: ptr<function, vec3<f32>>) -> i32 {
    var a_3: vec3<f32>;
    var phi_4235_: bool;

    let _e420 = (*ray);
    a_3 = abs(_e420);
    let _e423 = a_3[0u];
    let _e425 = a_3[1u];
    let _e426 = (_e423 >= _e425);
    phi_4235_ = _e426;
    if _e426 {
        let _e428 = a_3[0u];
        let _e430 = a_3[2u];
        phi_4235_ = (_e428 >= _e430);
    }
    let _e433 = phi_4235_;
    if _e433 {
        let _e435 = (*ray)[0u];
        return select(1i, 0i, (_e435 >= 0f));
    }
    let _e439 = a_3[1u];
    let _e441 = a_3[2u];
    if (_e439 >= _e441) {
        let _e444 = (*ray)[1u];
        return select(3i, 2i, (_e444 >= 0f));
    }
    let _e448 = (*ray)[2u];
    return select(5i, 4i, (_e448 >= 0f));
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

    let _e428 = (*d_16);
    param_107 = _e428;
    let _e429 = pointFace_u0028_vf3_u003b((&param_107));
    face = _e429;
    let _e430 = face;
    if (_e430 < 2i) {
        let _e432 = face;
        if (_e432 == 0i) {
            let _e435 = (*d_16)[2u];
            local_30 = -(_e435);
        } else {
            let _e438 = (*d_16)[2u];
            local_30 = _e438;
        }
        let _e439 = local_30;
        let _e441 = (*d_16)[1u];
        let _e445 = (*d_16)[0u];
        st_1 = (vec2<f32>(_e439, -(_e441)) / vec2(abs(_e445)));
    } else {
        let _e449 = face;
        if (_e449 < 4i) {
            let _e452 = (*d_16)[0u];
            let _e453 = face;
            if (_e453 == 2i) {
                let _e456 = (*d_16)[2u];
                local_31 = _e456;
            } else {
                let _e458 = (*d_16)[2u];
                local_31 = -(_e458);
            }
            let _e460 = local_31;
            let _e463 = (*d_16)[1u];
            st_1 = (vec2<f32>(_e452, _e460) / vec2(abs(_e463)));
        } else {
            let _e467 = face;
            if (_e467 == 4i) {
                let _e470 = (*d_16)[0u];
                local_32 = _e470;
            } else {
                let _e472 = (*d_16)[0u];
                local_32 = -(_e472);
            }
            let _e474 = local_32;
            let _e476 = (*d_16)[1u];
            let _e480 = (*d_16)[2u];
            st_1 = (vec2<f32>(_e474, -(_e476)) / vec2(abs(_e480)));
        }
    }
    let _e484 = face;
    let _e487 = st_1;
    param_108 = ((_e487 * 0.5f) + vec2(0.5f));
    let _e491 = (*pitch_1);
    param_109 = _e491;
    let _e492 = innerTile_u0028_vf2_u003b_f1_u003b((&param_108), (&param_109));
    return (vec2<f32>(f32(_e484), 0f) + _e492);
}

fn environmentFace_u0028_vf3_u003b_f1_u003b(direction: ptr<function, vec3<f32>>, pitch_2: ptr<function, f32>) -> vec2<f32> {
    var c_7: f32;
    var s: f32;
    var param_110: vec3<f32>;
    var param_111: f32;

    let _e427 = unnamed_1.localLights[0i][2u];
    c_7 = _e427;
    let _e431 = unnamed_1.localLights[0i][3u];
    s = _e431;
    let _e432 = c_7;
    let _e434 = (*direction)[0u];
    let _e436 = s;
    let _e438 = (*direction)[2u];
    let _e442 = (*direction)[1u];
    let _e443 = s;
    let _e445 = (*direction)[0u];
    let _e447 = c_7;
    let _e449 = (*direction)[2u];
    param_110 = vec3<f32>(((_e432 * _e434) - (_e436 * _e438)), _e442, ((_e443 * _e445) + (_e447 * _e449)));
    let _e453 = (*pitch_2);
    param_111 = _e453;
    let _e454 = cubeFace_u0028_vf3_u003b_f1_u003b((&param_110), (&param_111));
    return _e454;
}

fn layerDiffuse_u0028_vf2_u003b_f1_u003b_vf2_u003b(face_1: ptr<function, vec2<f32>>, layer_3: ptr<function, f32>, grid: ptr<function, vec2<f32>>) -> vec3<f32> {
    let _e421 = (*face_1);
    let _e422 = (*layer_3);
    let _e427 = (*grid);
    let _e429 = textureSampleLevel(environmentMapTexture, environmentMapSampler, ((_e421 + vec2<f32>(0f, (6f + (8f * _e422)))) / _e427), 0f);
    return _e429.xyz;
}

fn layerSpecular_u0028_vf2_u003b_f1_u003b_f1_u003b_vf2_u003b(face_2: ptr<function, vec2<f32>>, layer_4: ptr<function, f32>, roughness_1: ptr<function, f32>, grid_1: ptr<function, vec2<f32>>) -> vec3<f32> {
    var row: f32;
    var lo_2: vec2<f32>;
    var hi_2: vec2<f32>;

    let _e425 = (*roughness_1);
    row = (_e425 * 5f);
    let _e427 = (*face_2);
    let _e428 = row;
    let _e430 = (*layer_4);
    lo_2 = (_e427 + vec2<f32>(0f, (floor(_e428) + (8f * _e430))));
    let _e435 = (*face_2);
    let _e436 = row;
    let _e438 = (*layer_4);
    hi_2 = (_e435 + vec2<f32>(0f, (ceil(_e436) + (8f * _e438))));
    let _e443 = lo_2;
    let _e444 = (*grid_1);
    let _e446 = textureSampleLevel(environmentMapTexture, environmentMapSampler, (_e443 / _e444), 0f);
    let _e448 = hi_2;
    let _e449 = (*grid_1);
    let _e451 = textureSampleLevel(environmentMapTexture, environmentMapSampler, (_e448 / _e449), 0f);
    let _e453 = row;
    return mix(_e446.xyz, _e451.xyz, vec3(fract(_e453)));
}

fn probeDirection_u0028_i1_u003b_vf3_u003b_vf3_u003b(i_3: ptr<function, i32>, p_10: ptr<function, vec3<f32>>, r: ptr<function, vec3<f32>>) -> vec3<f32> {
    var center_1: vec3<f32>;
    var extents: vec3<f32>;
    var low: vec3<f32>;
    var high: vec3<f32>;
    var t_1: f32;
    var axis: i32;
    var local_33: vec3<f32>;

    let _e428 = (*i_3);
    let _e433 = unnamed_1.reflectionData[(4i + (2i * _e428))];
    center_1 = _e433.xyz;
    let _e435 = (*i_3);
    let _e440 = unnamed_1.reflectionData[(5i + (2i * _e435))];
    extents = _e440.xyz;
    let _e442 = center_1;
    let _e443 = extents;
    let _e445 = (*p_10);
    low = ((_e442 - _e443) - _e445);
    let _e447 = center_1;
    let _e448 = extents;
    let _e450 = (*p_10);
    high = ((_e447 + _e448) - _e450);
    t_1 = 1000000000000000000000000000000f;
    axis = 0i;
    loop {
        let _e452 = axis;
        if (_e452 < 3i) {
            let _e454 = axis;
            let _e456 = (*r)[_e454];
            if (abs(_e456) >= 0.000001f) {
                let _e459 = t_1;
                let _e460 = axis;
                let _e462 = low[_e460];
                let _e463 = axis;
                let _e465 = (*r)[_e463];
                let _e467 = axis;
                let _e469 = high[_e467];
                let _e470 = axis;
                let _e472 = (*r)[_e470];
                t_1 = min(_e459, max((_e462 / _e465), (_e469 / _e472)));
            }
            continue;
        } else {
            break;
        }
        continuing {
            let _e476 = axis;
            axis = (_e476 + 1i);
        }
    }
    let _e478 = t_1;
    if (_e478 < 100000000000000000000000000000f) {
        let _e480 = (*p_10);
        let _e481 = (*r);
        let _e482 = t_1;
        let _e486 = center_1;
        local_33 = ((_e480 + (_e481 * max(_e482, 0f))) - _e486);
    } else {
        let _e488 = (*r);
        local_33 = _e488;
    }
    let _e489 = local_33;
    return _e489;
}

fn probeWeight_u0028_i1_u003b_vf3_u003b(i_4: ptr<function, i32>, p_11: ptr<function, vec3<f32>>) -> f32 {
    var shape: vec4<f32>;
    var size_2: vec4<f32>;
    var inside_3: vec3<f32>;
    var margin: f32;
    var local_34: f32;

    let _e425 = (*i_4);
    let _e430 = unnamed_1.reflectionData[(4i + (2i * _e425))];
    shape = _e430;
    let _e431 = (*i_4);
    let _e436 = unnamed_1.reflectionData[(5i + (2i * _e431))];
    size_2 = _e436;
    let _e437 = size_2;
    let _e439 = (*p_11);
    let _e440 = shape;
    inside_3 = (_e437.xyz - abs((_e439 - _e440.xyz)));
    let _e446 = inside_3[0u];
    let _e448 = inside_3[1u];
    let _e450 = inside_3[2u];
    margin = min(_e446, min(_e448, _e450));
    let _e453 = margin;
    if (_e453 <= 0f) {
        return 0f;
    }
    let _e456 = shape[3u];
    if (_e456 > 0f) {
        let _e458 = margin;
        let _e460 = shape[3u];
        local_34 = min((_e458 / _e460), 1f);
    } else {
        local_34 = 1f;
    }
    let _e463 = local_34;
    return _e463;
}

fn octahedral_u0028_vf3_u003b(d_17: ptr<function, vec3<f32>>) -> vec2<f32> {
    var a_4: vec3<f32>;
    var p_12: vec2<f32>;

    let _e421 = (*d_17);
    a_4 = abs(_e421);
    let _e423 = (*d_17);
    let _e426 = a_4[0u];
    let _e428 = a_4[1u];
    let _e431 = a_4[2u];
    p_12 = (_e423.xy / vec2(((_e426 + _e428) + _e431)));
    let _e436 = (*d_17)[2u];
    if (_e436 < 0f) {
        let _e438 = p_12;
        let _e444 = p_12[0u];
        let _e448 = p_12[1u];
        p_12 = ((vec2(1f) - abs(_e438.yx)) * vec2<f32>(select(-1f, 1f, (_e444 >= 0f)), select(-1f, 1f, (_e448 >= 0f))));
    }
    let _e453 = p_12;
    return ((_e453 * 0.5f) + vec2(0.5f));
}

fn probeLight_u0028_vf3_u003b_vf3_u003b(n_9: ptr<function, vec3<f32>>, v_4: ptr<function, vec3<f32>>) -> vec4<f32> {
    var count_4: vec3<i32>;
    var spacing: vec3<f32>;
    var last_1: vec3<f32>;
    var cell_1: vec3<f32>;
    var beyond_1: vec3<f32>;
    var inside_4: f32;
    var nearest: f32;
    var from_: vec3<f32>;
    var low_1: vec3<i32>;
    var part_1: vec3<f32>;
    var columns_1: i32;
    var across_1: vec4<f32>;
    var light_6: vec3<f32>;
    var total: f32;
    var i_5: i32;
    var corner_1: vec3<i32>;
    var share_1: vec3<f32>;
    var weight_1: f32;
    var at_6: vec3<i32>;
    var index_1: i32;
    var x_2: i32;
    var y_2: i32;
    var probe: vec3<f32>;
    var facing: f32;
    var param_112: vec3<f32>;
    var param_113: vec3<f32>;
    var away_1: vec3<f32>;
    var range_2: f32;
    var tile: vec2<f32>;
    var param_114: vec3<f32>;
    var param_115: vec3<f32>;
    var param_116: vec3<f32>;
    var moments: vec2<f32>;
    var variance: f32;
    var past: f32;
    var seen: f32;
    var param_117: i32;
    var param_118: i32;
    var param_119: i32;
    var param_120: i32;
    var param_121: i32;
    var param_122: i32;
    var param_123: i32;
    var param_124: i32;

    let _e466 = unnamed_1.bakedLight[3i];
    count_4 = vec3<i32>(_e466.xyz);
    let _e470 = count_4[0u];
    if (_e470 < 1i) {
        return vec4<f32>(0f, 0f, 0f, 0f);
    }
    let _e474 = unnamed_1.bakedLight[2i];
    spacing = _e474.xyz;
    let _e476 = count_4;
    last_1 = vec3<f32>((_e476 - vec3(1i)));
    let _e480 = world_1;
    let _e483 = unnamed_1.bakedLight[1i];
    let _e486 = spacing;
    cell_1 = ((_e480 - _e483.xyz) / _e486);
    let _e488 = cell_1;
    let _e490 = cell_1;
    let _e491 = last_1;
    beyond_1 = max(max(-(_e488), (_e490 - _e491)), vec3<f32>(0f, 0f, 0f));
    let _e496 = beyond_1[0u];
    let _e498 = beyond_1[1u];
    let _e500 = beyond_1[2u];
    inside_4 = min((2f - (2f * max(_e496, max(_e498, _e500)))), 1f);
    let _e506 = inside_4;
    if (_e506 <= 0f) {
        return vec4<f32>(0f, 0f, 0f, 0f);
    }
    let _e509 = spacing[0u];
    let _e511 = spacing[1u];
    let _e513 = spacing[2u];
    nearest = min(_e509, min(_e511, _e513));
    let _e516 = world_1;
    let _e517 = (*n_9);
    let _e519 = (*v_4);
    let _e523 = nearest;
    from_ = (_e516 + ((((_e517 * 0.6f) + (_e519 * 0.4f)) * 0.25f) * _e523));
    let _e526 = cell_1;
    let _e528 = last_1;
    low_1 = vec3<i32>(clamp(floor(_e526), vec3<f32>(0f, 0f, 0f), _e528));
    let _e531 = cell_1;
    let _e532 = low_1;
    part_1 = clamp((_e531 - vec3<f32>(_e532)), vec3<f32>(0f, 0f, 0f), vec3<f32>(1f, 1f, 1f));
    let _e539 = unnamed_1.bakedLight[0i][2u];
    columns_1 = (i32(_e539) / 8i);
    let _e542 = (*n_9);
    across_1 = vec4<f32>(1f, _e542.x, _e542.y, _e542.z);
    light_6 = vec3<f32>(0f, 0f, 0f);
    total = 0f;
    i_5 = 0i;
    loop {
        let _e547 = i_5;
        if (_e547 < 8i) {
            let _e549 = i_5;
            let _e551 = i_5;
            let _e555 = i_5;
            corner_1 = vec3<i32>((_e549 & 1i), ((_e551 >> u32(1i)) & 1i), (_e555 >> u32(2i)));
            let _e559 = part_1;
            let _e562 = part_1;
            let _e563 = corner_1;
            share_1 = mix((vec3(1f) - _e559), _e562, vec3<f32>(_e563));
            let _e567 = share_1[0u];
            let _e569 = share_1[1u];
            let _e572 = share_1[2u];
            weight_1 = ((_e567 * _e569) * _e572);
            let _e574 = weight_1;
            if (_e574 < 0.0001f) {
                continue;
            }
            let _e576 = low_1;
            let _e577 = corner_1;
            let _e579 = count_4;
            at_6 = min((_e576 + _e577), (_e579 - vec3(1i)));
            let _e584 = at_6[2u];
            let _e586 = count_4[1u];
            let _e589 = at_6[1u];
            let _e592 = count_4[0u];
            let _e595 = at_6[0u];
            index_1 = ((((_e584 * _e586) + _e589) * _e592) + _e595);
            let _e597 = index_1;
            let _e598 = columns_1;
            x_2 = ((_e597 - (i32(floor((f32(_e597) / f32(_e598)))) * _e598)) * 8i);
            let _e610 = unnamed_1.bakedLight[1i][3u];
            let _e612 = index_1;
            let _e613 = columns_1;
            y_2 = (i32(_e610) + ((_e612 / _e613) * 9i));
            let _e619 = unnamed_1.bakedLight[1i];
            let _e621 = at_6;
            let _e623 = spacing;
            probe = (_e619.xyz + (vec3<f32>(_e621) * _e623));
            let _e626 = probe;
            let _e627 = world_1;
            param_112 = (_e626 - _e627);
            let _e629 = (*n_9);
            param_113 = _e629;
            let _e630 = unitOr_u0028_vf3_u003b_vf3_u003b((&param_112), (&param_113));
            let _e631 = (*n_9);
            facing = ((0.5f * dot(_e630, _e631)) + 0.5f);
            let _e635 = facing;
            let _e636 = facing;
            let _e639 = weight_1;
            weight_1 = (_e639 * ((_e635 * _e636) + 0.05f));
            let _e641 = from_;
            let _e642 = probe;
            away_1 = (_e641 - _e642);
            let _e644 = away_1;
            range_2 = length(_e644);
            let _e646 = x_2;
            let _e648 = y_2;
            let _e654 = away_1;
            param_114 = _e654;
            let _e655 = (*n_9);
            param_115 = _e655;
            let _e656 = unitOr_u0028_vf3_u003b_vf3_u003b((&param_114), (&param_115));
            param_116 = _e656;
            let _e657 = octahedral_u0028_vf3_u003b((&param_116));
            tile = ((vec2<f32>(f32(_e646), f32((_e648 + 1i))) + vec2(1f)) + (_e657 * 6f));
            let _e662 = unnamed_1.bakedLight[0i];
            let _e664 = tile;
            let _e666 = textureDimensions(environmentMapTexture, 0i);
            let _e670 = textureSampleLevel(environmentMapTexture, environmentMapSampler, ((_e662.xy + _e664) / vec2<f32>(vec2<i32>(_e666))), 0f);
            moments = _e670.xy;
            let _e672 = range_2;
            let _e674 = moments[0u];
            if (_e672 > _e674) {
                let _e677 = moments[1u];
                let _e679 = moments[0u];
                let _e681 = moments[0u];
                variance = abs((_e677 - (_e679 * _e681)));
                let _e685 = range_2;
                let _e687 = moments[0u];
                past = (_e685 - _e687);
                let _e689 = variance;
                let _e690 = variance;
                let _e691 = past;
                let _e692 = past;
                seen = (_e689 / max((_e690 + (_e691 * _e692)), 0.00000001f));
                let _e697 = seen;
                let _e698 = seen;
                let _e700 = seen;
                let _e703 = weight_1;
                weight_1 = (_e703 * max(((_e697 * _e698) * _e700), 0.0001f));
            }
            let _e705 = x_2;
            param_117 = (_e705 + 3i);
            let _e707 = y_2;
            param_118 = _e707;
            let _e708 = bakedTexel_u0028_i1_u003b_i1_u003b((&param_117), (&param_118));
            if (_e708.x < 0.5f) {
                let _e711 = weight_1;
                weight_1 = (_e711 * 0.001f);
            }
            let _e713 = weight_1;
            let _e714 = x_2;
            param_119 = _e714;
            let _e715 = y_2;
            param_120 = _e715;
            let _e716 = bakedTexel_u0028_i1_u003b_i1_u003b((&param_119), (&param_120));
            let _e717 = across_1;
            let _e719 = x_2;
            param_121 = (_e719 + 1i);
            let _e721 = y_2;
            param_122 = _e721;
            let _e722 = bakedTexel_u0028_i1_u003b_i1_u003b((&param_121), (&param_122));
            let _e723 = across_1;
            let _e725 = x_2;
            param_123 = (_e725 + 2i);
            let _e727 = y_2;
            param_124 = _e727;
            let _e728 = bakedTexel_u0028_i1_u003b_i1_u003b((&param_123), (&param_124));
            let _e729 = across_1;
            let _e734 = light_6;
            light_6 = (_e734 + (max(vec3<f32>(dot(_e716, _e717), dot(_e722, _e723), dot(_e728, _e729)), vec3<f32>(0f, 0f, 0f)) * _e713));
            let _e736 = weight_1;
            let _e737 = total;
            total = (_e737 + _e736);
            continue;
        } else {
            break;
        }
        continuing {
            let _e739 = i_5;
            i_5 = (_e739 + 1i);
        }
    }
    let _e741 = light_6;
    let _e742 = total;
    let _e745 = (_e741 / vec3(max(_e742, 0.000000000001f)));
    let _e746 = inside_4;
    return vec4<f32>(_e745.x, _e745.y, _e745.z, _e746);
}

fn lightmapLight_u0028_vf3_u003b(n_10: ptr<function, vec3<f32>>) -> vec3<f32> {
    var chart: i32;
    var width: i32;
    var place: vec4<f32>;
    var param_125: i32;
    var param_126: i32;
    var at_7: vec2<f32>;
    var size_3: vec2<f32>;
    var light_7: vec3<f32>;
    var from_1: vec3<f32>;
    var flatLight: f32;
    var param_127: vec3<f32>;
    var param_128: vec3<f32>;

    let _e432 = lightmapCoord_1[2u];
    chart = i32((_e432 + 0.5f));
    let _e438 = unnamed_1.bakedLight[0i][2u];
    width = i32(_e438);
    let _e440 = chart;
    let _e441 = width;
    let _e452 = unnamed_1.bakedLight[2i][3u];
    let _e454 = chart;
    let _e455 = width;
    param_125 = (_e440 - (i32(floor((f32(_e440) / f32(_e441)))) * _e441));
    param_126 = (i32(_e452) + (_e454 / _e455));
    let _e458 = bakedTexel_u0028_i1_u003b_i1_u003b((&param_125), (&param_126));
    place = _e458;
    let _e461 = unnamed_1.bakedLight[0i];
    let _e463 = place;
    let _e468 = lightmapCoord_1;
    let _e471 = place;
    at_7 = (((_e461.xy + _e463.xy) + vec2(0.5f)) + (clamp(_e468.xy, vec2<f32>(0f, 0f), vec2<f32>(1f, 1f)) * (_e471.zw - vec2(1f))));
    let _e477 = textureDimensions(environmentMapTexture, 0i);
    size_3 = vec2<f32>(vec2<i32>(_e477));
    let _e480 = at_7;
    let _e481 = size_3;
    let _e483 = textureSampleLevel(environmentMapTexture, environmentMapSampler, (_e480 / _e481), 0f);
    light_7 = _e483.xyz;
    let _e485 = at_7;
    let _e489 = unnamed_1.bakedLight[0i][3u];
    let _e492 = size_3;
    let _e494 = textureSampleLevel(environmentMapTexture, environmentMapSampler, ((_e485 + vec2<f32>(0f, _e489)) / _e492), 0f);
    from_1 = _e494.xyz;
    let _e496 = from_1;
    let _e497 = surfaceNormal_1;
    param_127 = _e497;
    let _e498 = (*n_10);
    param_128 = _e498;
    let _e499 = unitOr_u0028_vf3_u003b_vf3_u003b((&param_127), (&param_128));
    flatLight = (1f + max(dot(_e496, _e499), 0f));
    let _e503 = light_7;
    let _e504 = from_1;
    let _e505 = (*n_10);
    let _e508 = flatLight;
    return (_e503 * clamp(((1f + dot(_e504, _e505)) / _e508), 0f, 2f));
}

fn bakedIrradiance_u0028_vf3_u003b_vf3_u003b(n_11: ptr<function, vec3<f32>>, v_5: ptr<function, vec3<f32>>) -> vec4<f32> {
    var local_35: vec4<f32>;
    var param_129: vec3<f32>;
    var param_130: vec3<f32>;
    var param_131: vec3<f32>;
    var phi_7620_: bool;

    phi_7620_ = NO_BAKED_LIGHT;
    if !(NO_BAKED_LIGHT) {
        let _e428 = unnamed_1.bakedLight[0i][2u];
        phi_7620_ = (_e428 < 0.5f);
    }
    let _e431 = phi_7620_;
    if _e431 {
        return vec4<f32>(0f, 0f, 0f, 0f);
    }
    let _e434 = unnamed_1.skyLight[1i];
    let _e435 = _e434.xyz;
    let _e441 = lightmapCoord_1[2u];
    if (_e441 > -0.5f) {
        let _e443 = (*n_11);
        param_129 = _e443;
        let _e444 = lightmapLight_u0028_vf3_u003b((&param_129));
        local_35 = vec4<f32>(_e444.x, _e444.y, _e444.z, 1f);
    } else {
        let _e449 = (*n_11);
        param_130 = _e449;
        let _e450 = (*v_5);
        param_131 = _e450;
        let _e451 = probeLight_u0028_vf3_u003b_vf3_u003b((&param_130), (&param_131));
        local_35 = _e451;
    }
    let _e452 = local_35;
    return (vec4<f32>(_e435.x, _e435.y, _e435.z, 1f) * _e452);
}

fn screenOcclusion_u0028_() -> f32 {
    var phi_7105_: bool;

    phi_7105_ = NO_SCREEN_OCCLUSION;
    if !(NO_SCREEN_OCCLUSION) {
        let _e422 = unnamed_1.reflectionData[3i][0u];
        phi_7105_ = (_e422 < 0.5f);
    }
    let _e425 = phi_7105_;
    if _e425 {
        return 1f;
    }
    let _e426 = gl_FragCoord_1;
    let _e429 = textureLoad(ambientOcclusionTexture, vec2<i32>(_e426.xy), 0i);
    return _e429.x;
}

fn historyUV_u0028_vf3_u003b(ndc_3: ptr<function, vec3<f32>>) -> vec2<f32> {
    var uv_6: vec2<f32>;

    let _e420 = (*ndc_3);
    uv_6 = ((_e420.xy * 0.5f) + vec2(0.5f));
    let _e426 = uv_6[1u];
    uv_6[1u] = (1f - _e426);
    let _e429 = uv_6;
    return _e429;
}

fn screenReflection_u0028_vf3_u003b_vf3_u003b_f1_u003b(n_12: ptr<function, vec3<f32>>, v_6: ptr<function, vec3<f32>>, roughness_2: ptr<function, f32>) -> vec4<f32> {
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
    var local_36: f32;
    var last_2: f32;
    var found: f32;
    var k_2: i32;
    var f_5: f32;
    var t_2: f32;
    var clip_1: vec4<f32>;
    var ndc_4: vec3<f32>;
    var d_18: f32;
    var param_132: vec3<f32>;
    var h_2: vec4<f32>;
    var gap_3: f32;
    var lo_3: f32;
    var hi_3: f32;
    var k_3: i32;
    var mid: f32;
    var clip_2: vec4<f32>;
    var ndc_5: vec3<f32>;
    var d_19: f32;
    var param_133: vec3<f32>;
    var clip_3: vec4<f32>;
    var ndc_6: vec3<f32>;
    var uv_7: vec2<f32>;
    var param_134: vec3<f32>;
    var d_20: f32;
    var h_3: vec4<f32>;
    var hit_2: vec3<f32>;
    var before_1: vec4<f32>;
    var previous_1: vec3<f32>;
    var back: vec2<f32>;
    var param_135: vec3<f32>;
    var pd: f32;
    var ph: vec4<f32>;
    var tolerance: f32;
    var size_4: vec2<f32>;
    var limit_1: vec2<f32>;
    var c_8: vec3<f32>;
    var spread: f32;
    var o: vec2<f32>;
    var param_136: vec3<f32>;
    var edge_2: vec2<f32>;
    var confidence: f32;
    var phi_6482_: bool;
    var phi_6489_: bool;
    var phi_6497_: bool;
    var phi_6504_: bool;
    var phi_6662_: bool;
    var phi_6683_: bool;

    let _e477 = unnamed_1.reflectionData[0i];
    settings = _e477;
    let _e480 = unnamed_1.reflectionData[1i];
    history = _e480;
    phi_6482_ = NO_SCREEN_REFLECTIONS;
    if !(NO_SCREEN_REFLECTIONS) {
        let _e485 = unnamed_1.reflectionData[3i][1u];
        phi_6482_ = (_e485 < 0.5f);
    }
    let _e488 = phi_6482_;
    phi_6489_ = _e488;
    if !(_e488) {
        let _e491 = history[2u];
        phi_6489_ = (_e491 < 0.5f);
    }
    let _e494 = phi_6489_;
    phi_6497_ = _e494;
    if !(_e494) {
        let _e496 = (*roughness_2);
        let _e498 = history[0u];
        phi_6497_ = (_e496 >= _e498);
    }
    let _e501 = phi_6497_;
    phi_6504_ = _e501;
    if !(_e501) {
        let _e504 = settings[0u];
        phi_6504_ = (_e504 <= 0f);
    }
    let _e507 = phi_6504_;
    if _e507 {
        return vec4<f32>(0f, 0f, 0f, 0f);
    }
    let _e508 = (*v_6);
    let _e510 = (*n_12);
    r_1 = reflect(-(_e508), _e510);
    let _e513 = history[0u];
    let _e516 = history[0u];
    let _e517 = (*roughness_2);
    let _e520 = r_1;
    let _e521 = (*v_6);
    fade_1 = ((1f - smoothstep((0.7f * _e513), _e516, _e517)) * (1f - smoothstep(0.55f, 0.9f, dot(_e520, _e521))));
    let _e526 = fade_1;
    if (_e526 <= 0f) {
        return vec4<f32>(0f, 0f, 0f, 0f);
    }
    let _e529 = settings[1u];
    reach_2 = _e529;
    let _e531 = settings[3u];
    thickness = _e531;
    let _e533 = settings[2u];
    steps = i32(_e533);
    let _e536 = unnamed.camera;
    let _e538 = world_1;
    eyeDistance = distance(_e536.xyz, _e538);
    let _e540 = world_1;
    let _e541 = (*n_12);
    let _e542 = eyeDistance;
    start_1 = (_e540 + (_e541 * max(0.01f, (0.002f * _e542))));
    let _e549 = unnamed_1.reflectionMatrices[0i];
    let _e550 = start_1;
    origin_1 = (_e549 * vec4<f32>(_e550.x, _e550.y, _e550.z, 1f));
    let _e558 = unnamed_1.reflectionMatrices[0i];
    let _e559 = r_1;
    along = (_e558 * vec4<f32>(_e559.x, _e559.y, _e559.z, 0f));
    let _e566 = history[1u];
    if (_e566 < 0f) {
        local_36 = 0f;
    } else {
        let _e568 = gl_FragCoord_1;
        let _e571 = history[1u];
        local_36 = fract((52.982918f * fract(dot((_e568.xy + vec2((5.588238f * _e571))), vec2<f32>(0.06711056f, 0.00583715f)))));
    }
    let _e579 = local_36;
    early = _e579;
    last_2 = 0f;
    found = -1f;
    k_2 = 1i;
    loop {
        let _e580 = k_2;
        if (_e580 <= 64i) {
            let _e582 = k_2;
            let _e583 = steps;
            if (_e582 > _e583) {
                break;
            }
            let _e585 = k_2;
            let _e587 = early;
            let _e589 = steps;
            f_5 = ((f32(_e585) - _e587) / f32(_e589));
            let _e592 = reach_2;
            let _e593 = f_5;
            let _e595 = f_5;
            t_2 = ((_e592 * _e593) * _e595);
            let _e597 = origin_1;
            let _e598 = along;
            let _e599 = t_2;
            clip_1 = (_e597 + (_e598 * _e599));
            let _e603 = clip_1[3u];
            if (_e603 <= 0f) {
                break;
            }
            let _e605 = clip_1;
            let _e608 = clip_1[3u];
            ndc_4 = (_e605.xyz / vec3(_e608));
            let _e611 = ndc_4;
            let _e615 = any((abs(_e611.xy) > vec2<f32>(1f, 1f)));
            phi_6662_ = _e615;
            if !(_e615) {
                let _e618 = ndc_4[2u];
                phi_6662_ = (_e618 < 0f);
            }
            let _e621 = phi_6662_;
            if _e621 {
                break;
            }
            let _e622 = ndc_4;
            param_132 = _e622;
            let _e623 = historyUV_u0028_vf3_u003b((&param_132));
            let _e624 = textureSampleLevel(sceneDepthTexture, sceneDepthSampler, _e623, 0f);
            d_18 = _e624.x;
            let _e626 = d_18;
            let _e627 = (_e626 > 0f);
            phi_6683_ = _e627;
            if _e627 {
                let _e628 = d_18;
                let _e630 = ndc_4[2u];
                phi_6683_ = (_e628 > _e630);
            }
            let _e633 = phi_6683_;
            if _e633 {
                let _e636 = unnamed_1.reflectionMatrices[1i];
                let _e637 = ndc_4;
                let _e638 = _e637.xy;
                let _e639 = d_18;
                h_2 = (_e636 * vec4<f32>(_e638.x, _e638.y, _e639, 1f));
                let _e645 = unnamed.camera;
                let _e647 = start_1;
                let _e648 = r_1;
                let _e649 = t_2;
                let _e654 = unnamed.camera;
                let _e656 = h_2;
                let _e659 = h_2[3u];
                gap_3 = (distance(_e645.xyz, (_e647 + (_e648 * _e649))) - distance(_e654.xyz, (_e656.xyz / vec3(_e659))));
                let _e664 = gap_3;
                let _e665 = thickness;
                let _e666 = t_2;
                let _e667 = last_2;
                if (_e664 < (_e665 + (_e666 - _e667))) {
                    let _e671 = t_2;
                    found = _e671;
                    break;
                }
            }
            let _e672 = t_2;
            last_2 = _e672;
            continue;
        } else {
            break;
        }
        continuing {
            let _e673 = k_2;
            k_2 = (_e673 + 1i);
        }
    }
    let _e675 = found;
    if (_e675 < 0f) {
        return vec4<f32>(0f, 0f, 0f, 0f);
    }
    let _e677 = last_2;
    lo_3 = _e677;
    let _e678 = found;
    hi_3 = _e678;
    k_3 = 0i;
    loop {
        let _e679 = k_3;
        if (_e679 < 6i) {
            let _e681 = lo_3;
            let _e682 = hi_3;
            mid = (0.5f * (_e681 + _e682));
            let _e685 = origin_1;
            let _e686 = along;
            let _e687 = mid;
            clip_2 = (_e685 + (_e686 * _e687));
            let _e690 = clip_2;
            let _e693 = clip_2[3u];
            ndc_5 = (_e690.xyz / vec3(_e693));
            let _e696 = ndc_5;
            param_133 = _e696;
            let _e697 = historyUV_u0028_vf3_u003b((&param_133));
            let _e698 = textureSampleLevel(sceneDepthTexture, sceneDepthSampler, _e697, 0f);
            d_19 = _e698.x;
            let _e700 = d_19;
            let _e702 = ndc_5[2u];
            if (_e700 > _e702) {
                let _e704 = mid;
                hi_3 = _e704;
            } else {
                let _e705 = mid;
                lo_3 = _e705;
            }
            continue;
        } else {
            break;
        }
        continuing {
            let _e706 = k_3;
            k_3 = (_e706 + 1i);
        }
    }
    let _e708 = origin_1;
    let _e709 = along;
    let _e710 = hi_3;
    clip_3 = (_e708 + (_e709 * _e710));
    let _e713 = clip_3;
    let _e716 = clip_3[3u];
    ndc_6 = (_e713.xyz / vec3(_e716));
    let _e719 = ndc_6;
    param_134 = _e719;
    let _e720 = historyUV_u0028_vf3_u003b((&param_134));
    uv_7 = _e720;
    let _e721 = uv_7;
    let _e722 = textureSampleLevel(sceneDepthTexture, sceneDepthSampler, _e721, 0f);
    d_20 = _e722.x;
    let _e724 = d_20;
    if (_e724 <= 0f) {
        return vec4<f32>(0f, 0f, 0f, 0f);
    }
    let _e728 = unnamed_1.reflectionMatrices[1i];
    let _e729 = ndc_6;
    let _e730 = _e729.xy;
    let _e731 = d_20;
    h_3 = (_e728 * vec4<f32>(_e730.x, _e730.y, _e731, 1f));
    let _e736 = h_3;
    let _e739 = h_3[3u];
    hit_2 = (_e736.xyz / vec3(_e739));
    let _e744 = unnamed_1.reflectionMatrices[2i];
    let _e745 = hit_2;
    before_1 = (_e744 * vec4<f32>(_e745.x, _e745.y, _e745.z, 1f));
    let _e752 = before_1[3u];
    if (_e752 <= 0f) {
        return vec4<f32>(0f, 0f, 0f, 0f);
    }
    let _e754 = before_1;
    let _e757 = before_1[3u];
    previous_1 = (_e754.xyz / vec3(_e757));
    let _e760 = previous_1;
    if any((abs(_e760.xy) > vec2<f32>(1f, 1f))) {
        return vec4<f32>(0f, 0f, 0f, 0f);
    }
    let _e765 = previous_1;
    param_135 = _e765;
    let _e766 = historyUV_u0028_vf3_u003b((&param_135));
    back = _e766;
    let _e767 = back;
    let _e768 = textureSampleLevel(previousDepthTexture, previousDepthSampler, _e767, 0f);
    pd = _e768.x;
    let _e770 = pd;
    if (_e770 <= 0f) {
        return vec4<f32>(0f, 0f, 0f, 0f);
    }
    let _e774 = unnamed_1.reflectionMatrices[3i];
    let _e775 = previous_1;
    let _e776 = _e775.xy;
    let _e777 = pd;
    ph = (_e774 * vec4<f32>(_e776.x, _e776.y, _e777, 1f));
    let _e782 = thickness;
    let _e785 = unnamed.camera;
    let _e787 = hit_2;
    tolerance = max((0.5f * _e782), (0.02f * distance(_e785.xyz, _e787)));
    let _e791 = ph;
    let _e794 = ph[3u];
    let _e797 = hit_2;
    let _e799 = tolerance;
    if (distance((_e791.xyz / vec3(_e794)), _e797) > _e799) {
        return vec4<f32>(0f, 0f, 0f, 0f);
    }
    let _e801 = textureDimensions(reflectionHistoryTexture, 0i);
    size_4 = vec2<f32>(vec2<i32>(_e801));
    let _e804 = size_4;
    limit_1 = (vec2(1f) - (vec2(0.5f) / _e804));
    let _e809 = back;
    let _e810 = size_4;
    let _e813 = limit_1;
    let _e815 = textureSampleLevel(reflectionHistoryTexture, reflectionHistorySampler, clamp(_e809, (vec2(0.5f) / _e810), _e813), 0f);
    c_8 = _e815.xyz;
    let _e817 = (*roughness_2);
    let _e818 = (*roughness_2);
    let _e820 = hi_3;
    let _e823 = unnamed.camera;
    let _e825 = hit_2;
    spread = min((((_e817 * _e818) * _e820) / max(distance(_e823.xyz, _e825), 0.1f)), 0.05f);
    let _e830 = spread;
    let _e832 = size_4[1u];
    if ((_e830 * _e832) >= 1f) {
        let _e835 = spread;
        let _e837 = size_4[1u];
        let _e840 = size_4[0u];
        let _e842 = spread;
        o = vec2<f32>(((_e835 * _e837) / _e840), _e842);
        let _e844 = back;
        let _e845 = o;
        let _e847 = size_4;
        let _e850 = limit_1;
        let _e852 = textureSampleLevel(reflectionHistoryTexture, reflectionHistorySampler, clamp((_e844 + _e845), (vec2(0.5f) / _e847), _e850), 0f);
        let _e854 = c_8;
        c_8 = (_e854 + _e852.xyz);
        let _e856 = back;
        let _e857 = o;
        let _e859 = size_4;
        let _e862 = limit_1;
        let _e864 = textureSampleLevel(reflectionHistoryTexture, reflectionHistorySampler, clamp((_e856 - _e857), (vec2(0.5f) / _e859), _e862), 0f);
        let _e866 = c_8;
        c_8 = (_e866 + _e864.xyz);
        let _e868 = back;
        let _e870 = o[0u];
        let _e872 = o[1u];
        let _e876 = size_4;
        let _e879 = limit_1;
        let _e881 = textureSampleLevel(reflectionHistoryTexture, reflectionHistorySampler, clamp((_e868 + vec2<f32>(_e870, -(_e872))), (vec2(0.5f) / _e876), _e879), 0f);
        let _e883 = c_8;
        c_8 = (_e883 + _e881.xyz);
        let _e885 = back;
        let _e887 = o[0u];
        let _e890 = o[1u];
        let _e893 = size_4;
        let _e896 = limit_1;
        let _e898 = textureSampleLevel(reflectionHistoryTexture, reflectionHistorySampler, clamp((_e885 + vec2<f32>(-(_e887), _e890)), (vec2(0.5f) / _e893), _e896), 0f);
        let _e900 = c_8;
        c_8 = (_e900 + _e898.xyz);
        let _e902 = c_8;
        c_8 = (_e902 * 0.2f);
    }
    let _e905 = surfaceMode[1u];
    if (_e905 < 0.5f) {
        let _e907 = c_8;
        param_136 = _e907;
        let _e908 = srgbToLinear_u0028_vf3_u003b((&param_136));
        c_8 = _e908;
    }
    let _e911 = unnamed.sun[3u];
    let _e913 = c_8;
    c_8 = (_e913 / vec3(max(_e911, 0.000001f)));
    let _e916 = uv_7;
    let _e917 = uv_7;
    let _e921 = back;
    let _e922 = back;
    edge_2 = min(min(_e916, (vec2(1f) - _e917)), min(_e921, (vec2(1f) - _e922)));
    let _e927 = fade_1;
    let _e929 = edge_2[0u];
    let _e931 = edge_2[1u];
    confidence = (_e927 * smoothstep(0f, 0.06f, min(_e929, _e931)));
    let _e935 = hi_3;
    let _e936 = reach_2;
    let _e940 = confidence;
    confidence = (_e940 * (1f - smoothstep(0.75f, 1f, (_e935 / _e936))));
    let _e942 = c_8;
    let _e943 = max(_e942, vec3<f32>(0f, 0f, 0f));
    let _e944 = confidence;
    let _e946 = settings[0u];
    return vec4<f32>(_e943.x, _e943.y, _e943.z, (_e944 * _e946));
}

fn indirectLight_u0028_vf3_u003b_f1_u003b_f1_u003b_f1_u003b_vf3_u003b_vf3_u003b_vf3_u003b(base_2: ptr<function, vec3<f32>>, metallic_1: ptr<function, f32>, roughness_3: ptr<function, f32>, ao_1: ptr<function, f32>, n_13: ptr<function, vec3<f32>>, v_7: ptr<function, vec3<f32>>, reflection_1: ptr<function, vec3<f32>>) -> vec3<f32> {
    var intensity: f32;
    var traced: vec4<f32>;
    var param_137: vec3<f32>;
    var param_138: vec3<f32>;
    var param_139: f32;
    var baked: vec4<f32>;
    var param_140: vec3<f32>;
    var param_141: vec3<f32>;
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
    var param_142: i32;
    var param_143: vec3<f32>;
    var scale: f32;
    var param_144: i32;
    var param_145: vec3<f32>;
    var param_146: vec3<f32>;
    var param_147: vec3<f32>;
    var param_148: f32;
    var param_149: vec2<f32>;
    var param_150: f32;
    var param_151: f32;
    var param_152: vec2<f32>;
    var param_153: vec3<f32>;
    var param_154: f32;
    var param_155: vec2<f32>;
    var param_156: f32;
    var param_157: vec2<f32>;
    var param_158: vec3<f32>;
    var param_159: f32;
    var param_160: vec2<f32>;
    var param_161: f32;
    var param_162: f32;
    var param_163: vec2<f32>;
    var param_164: vec3<f32>;
    var param_165: f32;
    var param_166: vec2<f32>;
    var param_167: f32;
    var param_168: vec2<f32>;
    var dark: f32;
    var lut: vec2<f32>;
    var param_169: vec2<f32>;
    var param_170: f32;
    var ab_1: vec2<f32>;
    var f0_: vec3<f32>;
    var f_6: vec3<f32>;

    let _e488 = unnamed_1.localLights[0i][1u];
    intensity = _e488;
    (*reflection_1) = vec3<f32>(0f, 0f, 0f);
    let _e489 = (*n_13);
    param_137 = _e489;
    let _e490 = (*v_7);
    param_138 = _e490;
    let _e491 = (*roughness_3);
    param_139 = _e491;
    let _e492 = screenReflection_u0028_vf3_u003b_vf3_u003b_f1_u003b((&param_137), (&param_138), (&param_139));
    traced = _e492;
    let _e493 = screenOcclusion_u0028_();
    let _e494 = (*ao_1);
    (*ao_1) = (_e494 * _e493);
    let _e496 = (*n_13);
    param_140 = _e496;
    let _e497 = (*v_7);
    param_141 = _e497;
    let _e498 = bakedIrradiance_u0028_vf3_u003b_vf3_u003b((&param_140), (&param_141));
    baked = _e498;
    let _e499 = intensity;
    if (_e499 < 0f) {
        let _e501 = baked;
        let _e504 = baked[3u];
        let _e507 = (*base_2);
        let _e509 = (*metallic_1);
        ambient = ((mix(vec3<f32>(0.12f, 0.12f, 0.12f), _e501.xyz, vec3(_e504)) * _e507) * (1f - _e509));
        let _e513 = traced[3u];
        if (_e513 > 0f) {
            let _e515 = (*n_13);
            let _e516 = (*v_7);
            nv = clamp(dot(_e515, _e516), 0f, 1f);
            c0_ = vec4<f32>(-1f, -0.0275f, -0.572f, 0.022f);
            c1_ = vec4<f32>(1f, 0.0425f, 1.04f, -0.04f);
            let _e519 = (*roughness_3);
            let _e520 = c0_;
            let _e522 = c1_;
            q_15 = ((_e520 * _e519) + _e522);
            let _e525 = q_15[0u];
            let _e527 = q_15[0u];
            let _e529 = nv;
            let _e534 = q_15[0u];
            let _e537 = q_15[1u];
            a004_ = ((min((_e525 * _e527), exp2((-9.28f * _e529))) * _e534) + _e537);
            let _e539 = a004_;
            let _e541 = q_15;
            ab = ((vec2<f32>(-1.04f, 1.04f) * _e539) + _e541.zw);
            let _e544 = traced;
            let _e547 = traced[3u];
            let _e549 = (*base_2);
            let _e550 = (*metallic_1);
            let _e554 = ab[0u];
            let _e557 = ab[1u];
            let _e558 = (*metallic_1);
            let _e564 = (*ao_1);
            (*reflection_1) = (((_e544.xyz * _e547) * ((mix(vec3<f32>(0.04f, 0.04f, 0.04f), _e549, vec3(_e550)) * _e554) + vec3((_e557 * mix(1f, 1f, _e558))))) * _e564);
        }
        let _e566 = ambient;
        let _e567 = (*ao_1);
        let _e569 = (*reflection_1);
        return ((_e566 * _e567) + _e569);
    }
    let _e574 = unnamed_1.reflectionData[2i][1u];
    layers = max(_e574, 1f);
    let _e576 = layers;
    grid_2 = vec2<f32>(6f, (8f * _e576));
    let _e579 = textureDimensions(environmentMapTexture, 0i);
    pitch_3 = (f32(vec2<i32>(_e579).x) / 6f);
    let _e587 = unnamed_1.bakedLight[3i][3u];
    if (_e587 > 0f) {
        let _e592 = unnamed_1.bakedLight[3i][3u];
        pitch_3 = _e592;
        let _e593 = textureDimensions(environmentMapTexture, 0i);
        let _e596 = pitch_3;
        grid_2 = (vec2<f32>(vec2<i32>(_e593)) / vec2(_e596));
    }
    let _e599 = (*v_7);
    let _e601 = (*n_13);
    r_2 = reflect(-(_e599), _e601);
    prefiltered = vec3<f32>(0f, 0f, 0f);
    irradianceOverPi = vec3<f32>(0f, 0f, 0f);
    rest = 1f;
    let _e606 = unnamed_1.reflectionData[2i][0u];
    probes = i32(_e606);
    if NO_PROBES {
        probes = 0i;
    }
    i_6 = 0i;
    loop {
        let _e608 = i_6;
        if (_e608 < 4i) {
            let _e610 = i_6;
            let _e611 = probes;
            let _e613 = rest;
            if ((_e610 >= _e611) || (_e613 <= 0f)) {
                break;
            }
            let _e616 = i_6;
            param_142 = _e616;
            let _e617 = world_1;
            param_143 = _e617;
            let _e618 = probeWeight_u0028_i1_u003b_vf3_u003b((&param_142), (&param_143));
            let _e619 = rest;
            w = min(_e618, _e619);
            let _e621 = w;
            if (_e621 <= 0f) {
                continue;
            }
            let _e623 = w;
            let _e624 = i_6;
            let _e630 = unnamed_1.reflectionData[(5i + (2i * _e624))][3u];
            scale = (_e623 * _e630);
            let _e632 = scale;
            let _e633 = i_6;
            param_144 = _e633;
            let _e634 = world_1;
            param_145 = _e634;
            let _e635 = r_2;
            param_146 = _e635;
            let _e636 = probeDirection_u0028_i1_u003b_vf3_u003b_vf3_u003b((&param_144), (&param_145), (&param_146));
            param_147 = _e636;
            let _e637 = pitch_3;
            param_148 = _e637;
            let _e638 = cubeFace_u0028_vf3_u003b_f1_u003b((&param_147), (&param_148));
            let _e639 = i_6;
            param_149 = _e638;
            param_150 = f32((_e639 + 1i));
            let _e642 = (*roughness_3);
            param_151 = _e642;
            let _e643 = grid_2;
            param_152 = _e643;
            let _e644 = layerSpecular_u0028_vf2_u003b_f1_u003b_f1_u003b_vf2_u003b((&param_149), (&param_150), (&param_151), (&param_152));
            let _e646 = prefiltered;
            prefiltered = (_e646 + (_e644 * _e632));
            let _e648 = scale;
            let _e649 = (*n_13);
            param_153 = _e649;
            let _e650 = pitch_3;
            param_154 = _e650;
            let _e651 = cubeFace_u0028_vf3_u003b_f1_u003b((&param_153), (&param_154));
            let _e652 = i_6;
            param_155 = _e651;
            param_156 = f32((_e652 + 1i));
            let _e655 = grid_2;
            param_157 = _e655;
            let _e656 = layerDiffuse_u0028_vf2_u003b_f1_u003b_vf2_u003b((&param_155), (&param_156), (&param_157));
            let _e658 = irradianceOverPi;
            irradianceOverPi = (_e658 + (_e656 * _e648));
            let _e660 = w;
            let _e661 = rest;
            rest = (_e661 - _e660);
            continue;
        } else {
            break;
        }
        continuing {
            let _e663 = i_6;
            i_6 = (_e663 + 1i);
        }
    }
    let _e665 = rest;
    if (_e665 > 0f) {
        let _e667 = rest;
        let _e668 = intensity;
        let _e670 = r_2;
        param_158 = _e670;
        let _e671 = pitch_3;
        param_159 = _e671;
        let _e672 = environmentFace_u0028_vf3_u003b_f1_u003b((&param_158), (&param_159));
        param_160 = _e672;
        param_161 = 0f;
        let _e673 = (*roughness_3);
        param_162 = _e673;
        let _e674 = grid_2;
        param_163 = _e674;
        let _e675 = layerSpecular_u0028_vf2_u003b_f1_u003b_f1_u003b_vf2_u003b((&param_160), (&param_161), (&param_162), (&param_163));
        let _e677 = prefiltered;
        prefiltered = (_e677 + (_e675 * (_e667 * _e668)));
        let _e679 = rest;
        let _e680 = intensity;
        let _e682 = (*n_13);
        param_164 = _e682;
        let _e683 = pitch_3;
        param_165 = _e683;
        let _e684 = environmentFace_u0028_vf3_u003b_f1_u003b((&param_164), (&param_165));
        param_166 = _e684;
        param_167 = 0f;
        let _e685 = grid_2;
        param_168 = _e685;
        let _e686 = layerDiffuse_u0028_vf2_u003b_f1_u003b_vf2_u003b((&param_166), (&param_167), (&param_168));
        let _e688 = irradianceOverPi;
        irradianceOverPi = (_e688 + (_e686 * (_e679 * _e680)));
    }
    let _e691 = baked[3u];
    if (_e691 > 0f) {
        let _e693 = baked;
        let _e696 = irradianceOverPi;
        dark = min(1f, (dot(_e693.xyz, vec3<f32>(0.2126f, 0.7152f, 0.0722f)) / max(dot(_e696, vec3<f32>(0.2126f, 0.7152f, 0.0722f)), 0.0001f)));
        let _e701 = dark;
        let _e703 = baked[3u];
        let _e705 = prefiltered;
        prefiltered = (_e705 * mix(1f, _e701, _e703));
        let _e707 = irradianceOverPi;
        let _e708 = baked;
        let _e711 = baked[3u];
        irradianceOverPi = mix(_e707, _e708.xyz, vec3(_e711));
    }
    let _e714 = prefiltered;
    let _e715 = traced;
    let _e718 = traced[3u];
    prefiltered = mix(_e714, _e715.xyz, vec3(_e718));
    let _e721 = (*n_13);
    let _e722 = (*v_7);
    let _e725 = (*roughness_3);
    param_169 = vec2<f32>(clamp(dot(_e721, _e722), 0f, 1f), _e725);
    let _e727 = pitch_3;
    param_170 = _e727;
    let _e728 = innerTile_u0028_vf2_u003b_f1_u003b((&param_169), (&param_170));
    lut = _e728;
    let _e729 = lut;
    let _e731 = grid_2;
    let _e733 = textureSampleLevel(environmentMapTexture, environmentMapSampler, ((_e729 + vec2<f32>(0f, 7f)) / _e731), 0f);
    ab_1 = _e733.xy;
    let _e735 = (*base_2);
    let _e736 = (*metallic_1);
    f0_ = mix(vec3<f32>(0.04f, 0.04f, 0.04f), _e735, vec3(_e736));
    let _e739 = f0_;
    let _e741 = ab_1[0u];
    let _e744 = ab_1[1u];
    let _e745 = (*metallic_1);
    f_6 = ((_e739 * _e741) + vec3((_e744 * mix(1f, 1f, _e745))));
    let _e750 = (*ao_1);
    let _e751 = prefiltered;
    let _e753 = f_6;
    (*reflection_1) = ((_e751 * _e750) * _e753);
    let _e755 = (*reflection_1);
    let _e756 = (*ao_1);
    let _e757 = irradianceOverPi;
    let _e759 = (*base_2);
    let _e761 = (*metallic_1);
    let _e764 = f_6;
    return (_e755 + ((((_e757 * _e756) * _e759) * (1f - _e761)) * (vec3(1f) - _e764)));
}

fn areaAboveHorizon_u0028_f1_u003b_f1_u003b(upright: ptr<function, f32>, areaShare: ptr<function, f32>) -> f32 {
    var areaSlope: f32;
    var areaCot: f32;
    var areaCut: f32;
    var areaChord: f32;
    var areaSum: f32;

    let _e425 = (*areaShare);
    (*areaShare) = clamp(_e425, 0.000001f, 0.9999f);
    let _e427 = (*upright);
    let _e428 = (*upright);
    let _e430 = (*areaShare);
    if ((_e427 * _e428) > _e430) {
        let _e432 = (*upright);
        return max(_e432, 0f);
    }
    let _e434 = (*upright);
    let _e435 = (*upright);
    areaSlope = sqrt(max((1f - (_e434 * _e435)), 0.000001f));
    let _e440 = (*areaShare);
    areaCot = sqrt(((1f / _e440) - 1f));
    let _e444 = areaCot;
    let _e446 = (*upright);
    let _e448 = areaSlope;
    areaCut = clamp(((-(_e444) * _e446) / _e448), -1f, 1f);
    let _e451 = areaSlope;
    let _e452 = areaCut;
    let _e453 = areaCut;
    areaChord = (_e451 * sqrt((1f - (_e452 * _e453))));
    let _e458 = (*upright);
    let _e459 = areaCut;
    let _e462 = areaCot;
    let _e463 = areaChord;
    let _e466 = (*areaShare);
    let _e468 = areaChord;
    let _e469 = areaCot;
    areaSum = ((((_e458 * acos(_e459)) - (_e462 * _e463)) * _e466) + atan2(_e468, _e469));
    let _e472 = areaSum;
    let _e473 = (*areaShare);
    return max(0f, (_e472 / (3.1415927f * _e473)));
}

fn areaEdge_u0028_vf3_u003b_vf3_u003b(a_5: ptr<function, vec3<f32>>, b_2: ptr<function, vec3<f32>>) -> vec3<f32> {
    var areaPerp: vec3<f32>;
    var areaSine: f32;
    var local_37: f32;

    let _e423 = (*a_5);
    let _e424 = (*b_2);
    areaPerp = cross(_e423, _e424);
    let _e426 = areaPerp;
    areaSine = length(_e426);
    let _e428 = areaPerp;
    let _e429 = areaSine;
    if (_e429 > 0.0001f) {
        let _e431 = areaSine;
        let _e432 = (*a_5);
        let _e433 = (*b_2);
        let _e436 = areaSine;
        local_37 = (atan2(_e431, dot(_e432, _e433)) / _e436);
    } else {
        local_37 = 1f;
    }
    let _e438 = local_37;
    return (_e428 * _e438);
}

fn areaIrradiance_u0028_vf3_u003b_vf3_u003b_vf3_u003b(areaCenter: ptr<function, vec3<f32>>, areaSide: ptr<function, vec3<f32>>, areaRise: ptr<function, vec3<f32>>) -> vec3<f32> {
    var a_6: vec3<f32>;
    var b_3: vec3<f32>;
    var c_9: vec3<f32>;
    var d_21: vec3<f32>;
    var total_1: vec3<f32>;
    var param_171: vec3<f32>;
    var param_172: vec3<f32>;
    var param_173: vec3<f32>;
    var param_174: vec3<f32>;
    var param_175: vec3<f32>;
    var param_176: vec3<f32>;
    var param_177: vec3<f32>;
    var param_178: vec3<f32>;
    var local_38: vec3<f32>;

    let _e435 = (*areaCenter);
    let _e436 = (*areaSide);
    let _e438 = (*areaRise);
    a_6 = normalize(((_e435 - _e436) - _e438));
    let _e441 = (*areaCenter);
    let _e442 = (*areaSide);
    let _e444 = (*areaRise);
    b_3 = normalize(((_e441 + _e442) - _e444));
    let _e447 = (*areaCenter);
    let _e448 = (*areaSide);
    let _e450 = (*areaRise);
    c_9 = normalize(((_e447 + _e448) + _e450));
    let _e453 = (*areaCenter);
    let _e454 = (*areaSide);
    let _e456 = (*areaRise);
    d_21 = normalize(((_e453 - _e454) + _e456));
    let _e459 = a_6;
    param_171 = _e459;
    let _e460 = b_3;
    param_172 = _e460;
    let _e461 = areaEdge_u0028_vf3_u003b_vf3_u003b((&param_171), (&param_172));
    let _e462 = b_3;
    param_173 = _e462;
    let _e463 = c_9;
    param_174 = _e463;
    let _e464 = areaEdge_u0028_vf3_u003b_vf3_u003b((&param_173), (&param_174));
    let _e466 = c_9;
    param_175 = _e466;
    let _e467 = d_21;
    param_176 = _e467;
    let _e468 = areaEdge_u0028_vf3_u003b_vf3_u003b((&param_175), (&param_176));
    let _e470 = d_21;
    param_177 = _e470;
    let _e471 = a_6;
    param_178 = _e471;
    let _e472 = areaEdge_u0028_vf3_u003b_vf3_u003b((&param_177), (&param_178));
    total_1 = ((((_e461 + _e464) + _e468) + _e472) * 0.5f);
    let _e475 = total_1;
    let _e476 = (*areaCenter);
    if (dot(_e475, _e476) < 0f) {
        let _e479 = total_1;
        local_38 = -(_e479);
    } else {
        let _e481 = total_1;
        local_38 = _e481;
    }
    let _e482 = local_38;
    return _e482;
}

fn areaHighlight_u0028_vf3_u003b_f1_u003b_f1_u003b_f1_u003b_vf3_u003b_vf3_u003b_vf3_u003b_vf3_u003b_vf3_u003b_vf3_u003b_f1_u003b(base_3: ptr<function, vec3<f32>>, metallic_2: ptr<function, f32>, roughness_4: ptr<function, f32>, highlight: ptr<function, f32>, n_14: ptr<function, vec3<f32>>, v_8: ptr<function, vec3<f32>>, areaCenter_1: ptr<function, vec3<f32>>, areaSide_1: ptr<function, vec3<f32>>, areaRise_1: ptr<function, vec3<f32>>, areaFacing: ptr<function, vec3<f32>>, solidAngle: ptr<function, f32>) -> vec3<f32> {
    var areaMirror: vec3<f32>;
    var slant_1: f32;
    var areaAhead: f32;
    var reach_3: f32;
    var local_39: f32;
    var areaPoint: vec3<f32>;
    var nearest_1: vec3<f32>;
    var l_3: vec3<f32>;
    var h_4: vec3<f32>;
    var param_179: vec3<f32>;
    var param_180: vec3<f32>;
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
    var local_40: vec3<f32>;
    var param_181: vec3<f32>;
    var param_182: vec3<f32>;
    var areaWide: f32;
    var areaNarrow: f32;
    var areaSqueeze: mat3x3<f32>;
    var areaGathered: vec3<f32>;
    var param_183: vec3<f32>;
    var param_184: vec3<f32>;
    var param_185: vec3<f32>;
    var areaShare_1: f32;
    var areaToward: vec3<f32>;
    var areaSpread: f32;
    var areaDensity: f32;
    var areaInLobe: f32;
    var local_41: f32;
    var param_186: f32;
    var param_187: f32;
    var schlick: f32;
    var areaFresnel: vec3<f32>;

    let _e471 = (*v_8);
    let _e473 = (*n_14);
    areaMirror = reflect(-(_e471), _e473);
    let _e475 = areaMirror;
    let _e476 = (*areaFacing);
    slant_1 = dot(_e475, _e476);
    let _e478 = (*areaCenter_1);
    let _e479 = (*areaFacing);
    areaAhead = dot(_e478, _e479);
    let _e481 = slant_1;
    if (_e481 < -0.0001f) {
        let _e483 = areaAhead;
        let _e484 = slant_1;
        local_39 = (_e483 / _e484);
    } else {
        let _e486 = (*areaCenter_1);
        local_39 = (10000f * length(_e486));
    }
    let _e489 = local_39;
    reach_3 = _e489;
    let _e490 = areaMirror;
    let _e491 = reach_3;
    let _e493 = (*areaCenter_1);
    areaPoint = ((_e490 * _e491) - _e493);
    let _e495 = (*areaCenter_1);
    let _e496 = (*areaSide_1);
    let _e497 = areaPoint;
    let _e498 = (*areaSide_1);
    let _e500 = (*areaSide_1);
    let _e501 = (*areaSide_1);
    let _e507 = (*areaRise_1);
    let _e508 = areaPoint;
    let _e509 = (*areaRise_1);
    let _e511 = (*areaRise_1);
    let _e512 = (*areaRise_1);
    nearest_1 = ((_e495 + (_e496 * clamp((dot(_e497, _e498) / dot(_e500, _e501)), -1f, 1f))) + (_e507 * clamp((dot(_e508, _e509) / dot(_e511, _e512)), -1f, 1f)));
    let _e518 = nearest_1;
    l_3 = normalize(_e518);
    let _e520 = (*v_8);
    let _e521 = l_3;
    param_179 = (_e520 + _e521);
    let _e523 = (*n_14);
    param_180 = _e523;
    let _e524 = unitOr_u0028_vf3_u003b_vf3_u003b((&param_179), (&param_180));
    h_4 = _e524;
    let _e525 = (*n_14);
    let _e526 = l_3;
    nl = clamp(dot(_e525, _e526), 0f, 1f);
    let _e529 = (*n_14);
    let _e530 = (*v_8);
    nv_1 = clamp(dot(_e529, _e530), 0f, 1f);
    let _e533 = (*n_14);
    let _e534 = h_4;
    nh = clamp(dot(_e533, _e534), 0f, 1f);
    let _e537 = (*v_8);
    let _e538 = h_4;
    vh = clamp(dot(_e537, _e538), 0f, 1f);
    let _e541 = (*roughness_4);
    let _e542 = (*roughness_4);
    let _e544 = (*roughness_4);
    let _e546 = (*roughness_4);
    a2_ = (((_e541 * _e542) * _e544) * _e546);
    let _e548 = nh;
    let _e549 = nh;
    let _e552 = a2_;
    let _e553 = nh;
    let _e555 = nh;
    f_7 = ((1f - (_e548 * _e549)) + ((_e552 * _e553) * _e555));
    let _e558 = nl;
    let _e559 = nv_1;
    let _e560 = nv_1;
    let _e562 = a2_;
    let _e565 = a2_;
    let _e569 = nv_1;
    let _e570 = nl;
    let _e571 = nl;
    let _e573 = a2_;
    let _e576 = a2_;
    smith = ((_e558 * sqrt((((_e559 * _e560) * (1f - _e562)) + _e565))) + (_e569 * sqrt((((_e570 * _e571) * (1f - _e573)) + _e576))));
    let _e581 = smith;
    if (_e581 <= 0f) {
        return vec3<f32>(0f, 0f, 0f);
    }
    let _e583 = a2_;
    let _e584 = f_7;
    let _e586 = f_7;
    let _e589 = smith;
    let _e592 = nl;
    areaLobe = (((_e583 / ((3.1415927f * _e584) * _e586)) * (0.5f / _e589)) * _e592);
    let _e594 = areaLobe;
    let _e595 = (*solidAngle);
    areaFilled = (1f - exp(-(min((_e594 * _e595), 50f))));
    let _e601 = (*roughness_4);
    areaRough = smoothstep(0.65f, 0.9f, _e601);
    let _e603 = areaRough;
    if (_e603 < 1f) {
        let _e605 = (*v_8);
        let _e606 = (*n_14);
        let _e609 = (*n_14)[0u];
        if (abs(_e609) < 0.9f) {
            let _e612 = (*n_14);
            local_40 = normalize(cross(_e612, vec3<f32>(1f, 0f, 0f)));
        } else {
            let _e615 = (*n_14);
            local_40 = normalize(cross(_e615, vec3<f32>(0f, 1f, 0f)));
        }
        param_181 = cross(_e605, _e606);
        let _e618 = local_40;
        param_182 = _e618;
        let _e619 = unitOr_u0028_vf3_u003b_vf3_u003b((&param_181), (&param_182));
        areaAcross = _e619;
        let _e620 = (*roughness_4);
        let _e622 = (*roughness_4);
        areaWide = ((2f * _e620) * _e622);
        let _e624 = areaWide;
        let _e625 = nv_1;
        areaNarrow = (_e624 * max(_e625, 0.05f));
        let _e628 = areaAcross;
        let _e629 = areaWide;
        let _e631 = (_e628 / vec3(_e629));
        let _e632 = areaAcross;
        let _e633 = areaMirror;
        let _e635 = areaNarrow;
        let _e637 = (cross(_e632, _e633) / vec3(_e635));
        let _e638 = areaMirror;
        areaSqueeze = transpose(mat3x3<f32>(vec3<f32>(_e631.x, _e631.y, _e631.z), vec3<f32>(_e637.x, _e637.y, _e637.z), vec3<f32>(_e638.x, _e638.y, _e638.z)));
        let _e653 = areaSqueeze;
        let _e654 = (*areaCenter_1);
        let _e656 = areaSqueeze;
        let _e657 = (*areaSide_1);
        let _e659 = areaSqueeze;
        let _e660 = (*areaRise_1);
        param_183 = (_e653 * _e654);
        param_184 = (_e656 * _e657);
        param_185 = (_e659 * _e660);
        let _e662 = areaIrradiance_u0028_vf3_u003b_vf3_u003b_vf3_u003b((&param_183), (&param_184), (&param_185));
        areaGathered = _e662;
        let _e663 = areaGathered;
        areaShare_1 = length(_e663);
        let _e665 = areaSqueeze;
        let _e666 = l_3;
        areaToward = (_e665 * _e666);
        let _e668 = areaToward;
        let _e669 = areaToward;
        areaSpread = dot(_e668, _e669);
        let _e672 = areaToward[2u];
        let _e674 = areaWide;
        let _e676 = areaNarrow;
        let _e678 = areaSpread;
        let _e680 = areaSpread;
        areaDensity = (max(_e672, 0f) / ((((3.1415927f * _e674) * _e676) * _e678) * _e680));
        let _e683 = areaShare_1;
        if (_e683 > 0.000000001f) {
            let _e685 = areaShare_1;
            let _e688 = areaGathered[2u];
            let _e689 = areaShare_1;
            let _e691 = areaShare_1;
            param_186 = (_e688 / _e689);
            param_187 = (_e691 / 3.1415927f);
            let _e693 = areaAboveHorizon_u0028_f1_u003b_f1_u003b((&param_186), (&param_187));
            let _e695 = areaLobe;
            let _e696 = areaDensity;
            local_41 = (((_e685 / 3.1415927f) * _e693) * min((_e695 / max(_e696, 0.000000001f)), 1.5f));
        } else {
            local_41 = 0f;
        }
        let _e701 = local_41;
        areaInLobe = _e701;
        let _e702 = areaInLobe;
        let _e703 = areaFilled;
        let _e704 = areaRough;
        areaFilled = mix(_e702, _e703, _e704);
    }
    let _e706 = vh;
    schlick = pow((1f - _e706), 5f);
    let _e709 = schlick;
    let _e714 = (*base_3);
    let _e715 = schlick;
    let _e718 = (*metallic_2);
    areaFresnel = mix(vec3((1f * (0.04f + (0.96f * _e709)))), mix(_e714, vec3<f32>(1f, 1f, 1f), vec3(_e715)), vec3(_e718));
    let _e721 = areaFresnel;
    let _e722 = (*highlight);
    let _e723 = areaFilled;
    let _e726 = (*solidAngle);
    return (_e721 * (((_e722 * _e723) * 3.1415927f) / max(_e726, 0.000000001f)));
}

fn lightTexel_u0028_i1_u003b(index_2: ptr<function, i32>) -> vec4<f32> {
    let _e419 = (*index_2);
    let _e421 = (*index_2);
    let _e425 = textureLoad(localLightDataTexture, vec2<i32>((_e419 & 255i), (_e421 >> u32(8i))), 0i);
    return _e425;
}

fn smokeLamp_u0028_i1_u003b_i1_u003b_vf3_u003b(i_7: ptr<function, i32>, smokeSlot: ptr<function, i32>, ray_1: ptr<function, vec3<f32>>) -> f32 {
    var smokeMore: i32;
    var at_8: f32;
    var param_188: i32;
    var param_189: i32;
    var o_1: vec3<f32>;
    var q_16: vec2<f32>;
    var local_42: vec2<f32>;
    var uv_8: vec2<f32>;
    var first_1: vec2<f32>;
    var f_8: vec2<f32>;
    var origin_2: vec2<i32>;
    var smokeNear_2: vec4<f32>;
    var smokeFar_2: vec4<f32>;
    var n_15: i32;
    var smokeStep_1: vec2<i32>;
    var texel_4: vec2<i32>;
    var share_2: f32;
    var local_43: f32;
    var local_44: f32;
    var param_190: vec4<f32>;
    var param_191: vec4<f32>;
    var param_192: f32;
    var phi_2738_: bool;
    var phi_2757_: bool;

    let _e446 = unnamed_1.localLights[1i][3u];
    let _e448 = (*i_7);
    let _e452 = unnamed_1.localLights[0i][0u];
    smokeMore = (i32(_e446) + (3i * (_e448 - i32(_e452))));
    let _e457 = (*ray_1);
    let _e459 = smokeMore;
    param_188 = (_e459 + 1i);
    let _e461 = lightTexel_u0028_i1_u003b((&param_188));
    let _e464 = smokeMore;
    param_189 = (_e464 + 2i);
    let _e466 = lightTexel_u0028_i1_u003b((&param_189));
    at_8 = ((length(_e457) - _e461.w) * _e466.w);
    let _e469 = at_8;
    if (_e469 <= 0f) {
        return 1f;
    }
    let _e471 = (*ray_1);
    let _e473 = (*ray_1)[0u];
    let _e476 = (*ray_1)[1u];
    let _e480 = (*ray_1)[2u];
    o_1 = (_e471 / vec3(max(((abs(_e473) + abs(_e476)) + abs(_e480)), 0.000000001f)));
    let _e487 = o_1[2u];
    if (_e487 >= 0f) {
        let _e489 = o_1;
        local_42 = _e489.xy;
    } else {
        let _e491 = o_1;
        let _e497 = o_1[0u];
        let _e501 = o_1[1u];
        local_42 = ((vec2(1f) - abs(_e491.yx)) * vec2<f32>(select(-1f, 1f, (_e497 >= 0f)), select(-1f, 1f, (_e501 >= 0f))));
    }
    let _e506 = local_42;
    q_16 = _e506;
    let _e507 = q_16;
    uv_8 = ((((_e507 * 0.5f) + vec2(0.5f)) * 64f) - vec2(0.5f));
    let _e514 = uv_8;
    first_1 = floor(_e514);
    let _e516 = uv_8;
    let _e517 = first_1;
    f_8 = (_e516 - _e517);
    let _e522 = unnamed_1.smokeMap[3i][0u];
    let _e524 = (*smokeSlot);
    let _e537 = unnamed_1.smokeMap[3i][1u];
    let _e539 = (*smokeSlot);
    origin_2 = vec2<i32>((i32(_e522) + (128i * (_e524 - (i32(floor((f32(_e524) / f32(2i)))) * 2i)))), (i32(_e537) + (64i * (_e539 / 2i))));
    smokeNear_2 = vec4<f32>(0f, 0f, 0f, 0f);
    smokeFar_2 = vec4<f32>(0f, 0f, 0f, 0f);
    n_15 = 0i;
    loop {
        let _e544 = n_15;
        if (_e544 < 4i) {
            let _e546 = n_15;
            let _e548 = n_15;
            smokeStep_1 = vec2<i32>((_e546 & 1i), (_e548 >> u32(1i)));
            let _e552 = first_1;
            let _e554 = smokeStep_1;
            texel_4 = (vec2<i32>(_e552) + _e554);
            let _e557 = smokeStep_1[0u];
            if (_e557 == 1i) {
                let _e560 = f_8[0u];
                local_43 = _e560;
            } else {
                let _e562 = f_8[0u];
                local_43 = (1f - _e562);
            }
            let _e564 = local_43;
            let _e566 = smokeStep_1[1u];
            if (_e566 == 1i) {
                let _e569 = f_8[1u];
                local_44 = _e569;
            } else {
                let _e571 = f_8[1u];
                local_44 = (1f - _e571);
            }
            let _e573 = local_44;
            share_2 = (_e564 * _e573);
            let _e576 = texel_4[0u];
            let _e577 = (_e576 < 0i);
            phi_2738_ = _e577;
            if !(_e577) {
                let _e580 = texel_4[0u];
                phi_2738_ = (_e580 > 63i);
            }
            let _e583 = phi_2738_;
            if _e583 {
                let _e585 = texel_4[0u];
                let _e588 = texel_4[1u];
                texel_4 = vec2<i32>(clamp(_e585, 0i, 63i), (63i - _e588));
            }
            let _e592 = texel_4[1u];
            let _e593 = (_e592 < 0i);
            phi_2757_ = _e593;
            if !(_e593) {
                let _e596 = texel_4[1u];
                phi_2757_ = (_e596 > 63i);
            }
            let _e599 = phi_2757_;
            if _e599 {
                let _e601 = texel_4[0u];
                let _e604 = texel_4[1u];
                texel_4 = vec2<i32>((63i - _e601), clamp(_e604, 0i, 63i));
            }
            let _e607 = origin_2;
            let _e608 = texel_4;
            texel_4 = (_e607 + (clamp(_e608, vec2<i32>(0i, 0i), vec2<i32>(63i, 63i)) * vec2<i32>(2i, 1i)));
            let _e612 = share_2;
            let _e613 = texel_4;
            let _e614 = textureLoad(localLightDataTexture, _e613, 0i);
            let _e616 = smokeNear_2;
            smokeNear_2 = (_e616 + (_e614 * _e612));
            let _e618 = share_2;
            let _e619 = texel_4;
            let _e621 = textureLoad(localLightDataTexture, (_e619 + vec2<i32>(1i, 0i)), 0i);
            let _e623 = smokeFar_2;
            smokeFar_2 = (_e623 + (_e621 * _e618));
            continue;
        } else {
            break;
        }
        continuing {
            let _e625 = n_15;
            n_15 = (_e625 + 1i);
        }
    }
    let _e627 = smokeNear_2;
    param_190 = _e627;
    let _e628 = smokeFar_2;
    param_191 = _e628;
    let _e629 = at_8;
    param_192 = _e629;
    let _e630 = smokePass_u0028_vf4_u003b_vf4_u003b_f1_u003b((&param_190), (&param_191), (&param_192));
    return _e630;
}

fn localShadowMatrix_u0028_i1_u003b(tile_1: ptr<function, i32>) -> mat4x4<f32> {
    var at_9: i32;
    var param_193: i32;
    var param_194: i32;
    var param_195: i32;
    var param_196: i32;

    let _e427 = unnamed_1.localLights[0i][0u];
    let _e430 = (*tile_1);
    at_9 = ((4i * i32(_e427)) + (4i * _e430));
    let _e433 = at_9;
    param_193 = _e433;
    let _e434 = lightTexel_u0028_i1_u003b((&param_193));
    let _e435 = at_9;
    param_194 = (_e435 + 1i);
    let _e437 = lightTexel_u0028_i1_u003b((&param_194));
    let _e438 = at_9;
    param_195 = (_e438 + 2i);
    let _e440 = lightTexel_u0028_i1_u003b((&param_195));
    let _e441 = at_9;
    param_196 = (_e441 + 3i);
    let _e443 = lightTexel_u0028_i1_u003b((&param_196));
    return mat4x4<f32>(vec4<f32>(_e434.x, _e434.y, _e434.z, _e434.w), vec4<f32>(_e437.x, _e437.y, _e437.z, _e437.w), vec4<f32>(_e440.x, _e440.y, _e440.z, _e440.w), vec4<f32>(_e443.x, _e443.y, _e443.z, _e443.w));
}

fn localVisibility_u0028_f1_u003b_b1_u003b_vf3_u003b_vf3_u003b_f1_u003b_f1_u003b(setting: ptr<function, f32>, spot: ptr<function, bool>, position: ptr<function, vec3<f32>>, l_4: ptr<function, vec3<f32>>, distanceToLight: ptr<function, f32>, shadowSpread: ptr<function, f32>) -> f32 {
    var size_5: vec2<f32>;
    var tile_2: vec2<f32>;
    var slot: i32;
    var rows: i32;
    var footprint: f32;
    var normal: vec3<f32>;
    var param_197: vec3<f32>;
    var param_198: vec3<f32>;
    var nl_1: f32;
    var towardLight: f32;
    var receiver: vec3<f32>;
    var face_3: i32;
    var local_45: i32;
    var param_199: vec3<f32>;
    var cell_2: vec2<i32>;
    var clip_4: vec4<f32>;
    var param_200: i32;
    var p_13: vec3<f32>;
    var uv_9: vec2<f32>;
    var texel_5: vec2<f32>;
    var first_2: vec2<f32>;
    var origin_3: vec2<f32>;
    var lo_4: vec2<f32>;
    var hi_4: vec2<f32>;
    var f_9: vec2<f32>;
    var z_3: f32;
    var storedDepth: vec4<f32>;
    var lightEnters_2: bool;
    var m_1: mat4x4<f32>;
    var param_201: i32;
    var alongZ: vec3<f32>;
    var alongW: vec3<f32>;
    var slope_1: f32;
    var start_2: f32;
    var gap_4: vec4<f32>;
    var a_7: f32;
    var param_202: f32;
    var b_4: f32;
    var param_203: f32;
    var c_10: f32;
    var param_204: f32;
    var d_22: f32;
    var param_205: f32;
    var phi_4441_: bool;
    var phi_4452_: bool;

    let _e467 = textureDimensions(localShadowMapTexture, 0i);
    size_5 = vec2<f32>(vec2<i32>(_e467));
    let _e471 = size_5[0u];
    tile_2 = vec2((_e471 / 6f));
    let _e474 = (*setting);
    slot = (i32(_e474) - 1i);
    let _e478 = size_5[1u];
    let _e480 = tile_2[1u];
    rows = i32(((_e478 / _e480) + 0.5f));
    let _e484 = (*distanceToLight);
    let _e487 = tile_2[0u];
    footprint = ((2f * _e484) / _e487);
    let _e489 = (*shadowSpread);
    let _e490 = footprint;
    footprint = (_e490 * _e489);
    let _e492 = surfaceNormal_1;
    param_197 = _e492;
    param_198 = vec3<f32>(0f, 1f, 0f);
    let _e493 = unitOr_u0028_vf3_u003b_vf3_u003b((&param_197), (&param_198));
    normal = _e493;
    let _e494 = normal;
    let _e495 = (*l_4);
    nl_1 = dot(_e494, _e495);
    let _e497 = nl_1;
    if (_e497 < 0f) {
        let _e499 = normal;
        normal = -(_e499);
    }
    let _e501 = (*shadowSpread);
    towardLight = select(0.125f, 0.5f, (_e501 > 1f));
    let _e504 = world_1;
    let _e505 = shadowOffset;
    let _e507 = footprint;
    let _e508 = normal;
    let _e509 = nl_1;
    let _e510 = nl_1;
    let _e516 = towardLight;
    let _e517 = (*l_4);
    receiver = ((_e504 + _e505) + (((_e508 * sqrt(max(0f, (1f - (_e509 * _e510))))) + (_e517 * _e516)) * _e507));
    let _e522 = (*spot);
    if _e522 {
        local_45 = 0i;
    } else {
        let _e523 = receiver;
        let _e524 = (*position);
        param_199 = (_e523 - _e524);
        let _e526 = pointFace_u0028_vf3_u003b((&param_199));
        local_45 = _e526;
    }
    let _e527 = local_45;
    face_3 = _e527;
    let _e528 = slot;
    let _e529 = rows;
    let _e531 = face_3;
    let _e533 = slot;
    let _e534 = rows;
    cell_2 = vec2<i32>(((_e528 / _e529) + _e531), (_e533 - (i32(floor((f32(_e533) / f32(_e534)))) * _e534)));
    let _e544 = cell_2[1u];
    let _e547 = cell_2[0u];
    param_200 = ((6i * _e544) + _e547);
    let _e549 = localShadowMatrix_u0028_i1_u003b((&param_200));
    let _e550 = receiver;
    clip_4 = (_e549 * vec4<f32>(_e550.x, _e550.y, _e550.z, 1f));
    let _e557 = clip_4[3u];
    if (_e557 <= 0f) {
        return 1f;
    }
    let _e559 = clip_4;
    let _e562 = clip_4[3u];
    p_13 = (_e559.xyz / vec3(_e562));
    let _e566 = p_13[2u];
    let _e567 = (_e566 < 0f);
    phi_4441_ = _e567;
    if !(_e567) {
        let _e570 = p_13[2u];
        phi_4441_ = (_e570 > 1f);
    }
    let _e573 = phi_4441_;
    phi_4452_ = _e573;
    if !(_e573) {
        let _e575 = p_13;
        phi_4452_ = any((abs(_e575.xy) > vec2<f32>(1.00001f, 1.00001f)));
    }
    let _e581 = phi_4452_;
    if _e581 {
        return 1f;
    }
    let _e582 = p_13;
    uv_9 = ((_e582.xy * 0.5f) + vec2(0.5f));
    let _e588 = uv_9[1u];
    uv_9[1u] = (1f - _e588);
    let _e591 = uv_9;
    let _e592 = tile_2;
    texel_5 = ((_e591 * _e592) - vec2(0.5f));
    let _e596 = texel_5;
    first_2 = (floor(_e596) + vec2(0.5f));
    let _e600 = tile_2;
    let _e601 = cell_2;
    origin_3 = (_e600 * vec2<f32>(_e601));
    let _e604 = origin_3;
    let _e605 = first_2;
    let _e606 = tile_2;
    let _e611 = size_5;
    lo_4 = ((_e604 + clamp(_e605, vec2<f32>(0.5f, 0.5f), (_e606 - vec2(0.5f)))) / _e611);
    let _e613 = origin_3;
    let _e614 = first_2;
    let _e617 = tile_2;
    let _e622 = size_5;
    hi_4 = ((_e613 + clamp((_e614 + vec2(1f)), vec2<f32>(0.5f, 0.5f), (_e617 - vec2(0.5f)))) / _e622);
    let _e624 = texel_5;
    f_9 = fract(_e624);
    let _e627 = p_13[2u];
    z_3 = (_e627 - 0.0000005f);
    let _e629 = lo_4;
    let _e630 = textureSampleLevel(localShadowMapTexture, localShadowMapSampler, _e629, 0f);
    let _e633 = hi_4[0u];
    let _e635 = lo_4[1u];
    let _e637 = textureSampleLevel(localShadowMapTexture, localShadowMapSampler, vec2<f32>(_e633, _e635), 0f);
    let _e640 = lo_4[0u];
    let _e642 = hi_4[1u];
    let _e644 = textureSampleLevel(localShadowMapTexture, localShadowMapSampler, vec2<f32>(_e640, _e642), 0f);
    let _e646 = hi_4;
    let _e647 = textureSampleLevel(localShadowMapTexture, localShadowMapSampler, _e646, 0f);
    storedDepth = vec4<f32>(_e630.x, _e637.x, _e644.x, _e647.x);
    let _e650 = entersSurface_u0028_();
    lightEnters_2 = _e650;
    let _e651 = lightEnters_2;
    if _e651 {
        let _e653 = cell_2[1u];
        let _e656 = cell_2[0u];
        param_201 = ((6i * _e653) + _e656);
        let _e658 = localShadowMatrix_u0028_i1_u003b((&param_201));
        m_1 = _e658;
        let _e661 = m_1[0][2u];
        let _e664 = m_1[1][2u];
        let _e667 = m_1[2][2u];
        alongZ = vec3<f32>(_e661, _e664, _e667);
        let _e671 = m_1[0][3u];
        let _e674 = m_1[1][3u];
        let _e677 = m_1[2][3u];
        alongW = vec3<f32>(_e671, _e674, _e677);
        let _e679 = alongZ;
        let _e680 = alongW;
        let _e682 = alongW;
        let _e683 = alongW;
        slope_1 = (dot(_e679, _e680) / dot(_e682, _e683));
        let _e688 = m_1[3][2u];
        let _e689 = slope_1;
        let _e692 = m_1[3][3u];
        start_2 = (_e688 - (_e689 * _e692));
        let _e696 = clip_4[3u];
        let _e697 = start_2;
        let _e698 = storedDepth;
        let _e699 = slope_1;
        gap_4 = (vec4(_e696) - (vec4(_e697) / min((_e698 - vec4(_e699)), vec4<f32>(-0.000000001f, -0.000000001f, -0.000000001f, -0.000000001f))));
        let _e708 = gap_4[0u];
        param_202 = _e708;
        let _e709 = pastOccluder_u0028_f1_u003b((&param_202));
        a_7 = _e709;
        let _e711 = gap_4[1u];
        param_203 = _e711;
        let _e712 = pastOccluder_u0028_f1_u003b((&param_203));
        b_4 = _e712;
        let _e714 = gap_4[2u];
        param_204 = _e714;
        let _e715 = pastOccluder_u0028_f1_u003b((&param_204));
        c_10 = _e715;
        let _e717 = gap_4[3u];
        param_205 = _e717;
        let _e718 = pastOccluder_u0028_f1_u003b((&param_205));
        d_22 = _e718;
    } else {
        let _e719 = z_3;
        let _e721 = storedDepth[0u];
        a_7 = step(_e719, _e721);
        let _e723 = z_3;
        let _e725 = storedDepth[1u];
        b_4 = step(_e723, _e725);
        let _e727 = z_3;
        let _e729 = storedDepth[2u];
        c_10 = step(_e727, _e729);
        let _e731 = z_3;
        let _e733 = storedDepth[3u];
        d_22 = step(_e731, _e733);
    }
    let _e735 = a_7;
    let _e736 = b_4;
    let _e738 = f_9[0u];
    let _e740 = c_10;
    let _e741 = d_22;
    let _e743 = f_9[0u];
    let _e746 = f_9[1u];
    let _e748 = (*setting);
    return mix(mix(mix(_e735, _e736, _e738), mix(_e740, _e741, _e743), _e746), 1f, fract(_e748));
}

fn directBrdf_u0028_vf3_u003b_f1_u003b_f1_u003b_f1_u003b_vf3_u003b_vf3_u003b_vf3_u003b(base_4: ptr<function, vec3<f32>>, metallic_3: ptr<function, f32>, roughness_5: ptr<function, f32>, highlight_1: ptr<function, f32>, n_16: ptr<function, vec3<f32>>, v_9: ptr<function, vec3<f32>>, l_5: ptr<function, vec3<f32>>) -> vec3<f32> {
    var h_5: vec3<f32>;
    var param_206: vec3<f32>;
    var param_207: vec3<f32>;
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
    var local_46: f32;
    var schlick_1: f32;
    var dielectric: vec3<f32>;
    var metal: vec3<f32>;

    let _e442 = (*v_9);
    let _e443 = (*l_5);
    param_206 = (_e442 + _e443);
    let _e445 = (*n_16);
    param_207 = _e445;
    let _e446 = unitOr_u0028_vf3_u003b_vf3_u003b((&param_206), (&param_207));
    h_5 = _e446;
    let _e447 = (*n_16);
    let _e448 = (*l_5);
    nl_2 = clamp(dot(_e447, _e448), 0f, 1f);
    let _e451 = (*n_16);
    let _e452 = (*v_9);
    nv_2 = clamp(dot(_e451, _e452), 0f, 1f);
    let _e455 = (*n_16);
    let _e456 = h_5;
    nh_1 = clamp(dot(_e455, _e456), 0f, 1f);
    let _e459 = (*v_9);
    let _e460 = h_5;
    vh_1 = clamp(dot(_e459, _e460), 0f, 1f);
    let _e463 = (*roughness_5);
    let _e464 = (*roughness_5);
    alpha = (_e463 * _e464);
    let _e466 = alpha;
    let _e467 = alpha;
    a2_1 = (_e466 * _e467);
    let _e469 = nh_1;
    let _e470 = nh_1;
    let _e473 = a2_1;
    let _e474 = nh_1;
    let _e476 = nh_1;
    f_10 = ((1f - (_e469 * _e470)) + ((_e473 * _e474) * _e476));
    let _e479 = a2_1;
    let _e480 = f_10;
    let _e482 = f_10;
    distribution = (_e479 / ((3.1415927f * _e480) * _e482));
    let _e485 = nl_2;
    let _e486 = nv_2;
    let _e487 = nv_2;
    let _e489 = a2_1;
    let _e492 = a2_1;
    let _e496 = nv_2;
    let _e497 = nl_2;
    let _e498 = nl_2;
    let _e500 = a2_1;
    let _e503 = a2_1;
    smith_1 = ((_e485 * sqrt((((_e486 * _e487) * (1f - _e489)) + _e492))) + (_e496 * sqrt((((_e497 * _e498) * (1f - _e500)) + _e503))));
    let _e508 = smith_1;
    if (_e508 > 0f) {
        let _e510 = (*highlight_1);
        let _e511 = distribution;
        let _e513 = smith_1;
        local_46 = ((_e510 * _e511) * (0.5f / _e513));
    } else {
        local_46 = 0f;
    }
    let _e516 = local_46;
    specular = _e516;
    let _e517 = vh_1;
    schlick_1 = pow((1f - _e517), 5f);
    let _e520 = (*base_4);
    let _e523 = specular;
    let _e525 = schlick_1;
    dielectric = mix((_e520 / vec3(3.1415927f)), vec3(_e523), vec3((1f * (0.04f + (0.96f * _e525)))));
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

    let _e422 = (*scatter)[0u];
    let _e424 = (*scatter)[1u];
    let _e426 = (*scatter)[2u];
    mostScatter = max(_e422, max(_e424, _e426));
    let _e429 = (*shadow_1);
    let _e432 = mostScatter;
    let _e433 = (*scatter);
    return pow(vec3(max(_e429, 0.00001f)), clamp((vec3(_e432) / max(_e433, vec3<f32>(0.001f, 0.001f, 0.001f))), vec3(1f), vec3(3f)));
}

fn skinLight_u0028_vf3_u003b_f1_u003b_f1_u003b_vf3_u003b_vf3_u003b_vf3_u003b_vf3_u003b_vf3_u003b(base_5: ptr<function, vec3<f32>>, roughness_6: ptr<function, f32>, highlight_2: ptr<function, f32>, scatter_1: ptr<function, vec3<f32>>, n_17: ptr<function, vec3<f32>>, smoothNormal: ptr<function, vec3<f32>>, v_10: ptr<function, vec3<f32>>, l_6: ptr<function, vec3<f32>>) -> vec3<f32> {
    var h_6: vec3<f32>;
    var param_208: vec3<f32>;
    var param_209: vec3<f32>;
    var facing_1: vec3<f32>;
    var wrapLight: vec3<f32>;
    var wrapDiffuse: vec3<f32>;
    var fresnel: f32;
    var param_210: vec3<f32>;
    var param_211: f32;
    var param_212: f32;
    var param_213: f32;
    var param_214: vec3<f32>;
    var param_215: vec3<f32>;
    var param_216: vec3<f32>;

    let _e440 = (*v_10);
    let _e441 = (*l_6);
    param_208 = (_e440 + _e441);
    let _e443 = (*n_17);
    param_209 = _e443;
    let _e444 = unitOr_u0028_vf3_u003b_vf3_u003b((&param_208), (&param_209));
    h_6 = _e444;
    let _e445 = (*n_17);
    let _e446 = (*l_6);
    let _e449 = (*smoothNormal);
    let _e450 = (*l_6);
    let _e453 = (*scatter_1);
    facing_1 = mix(vec3(dot(_e445, _e446)), vec3(dot(_e449, _e450)), min((_e453 * 2f), vec3<f32>(1f, 1f, 1f)));
    let _e457 = facing_1;
    let _e458 = (*scatter_1);
    let _e460 = (*scatter_1);
    wrapLight = clamp(((_e457 + _e458) / (vec3(1f) + _e460)), vec3(0f), vec3(1f));
    let _e467 = wrapLight;
    let _e469 = (*scatter_1);
    let _e473 = (*scatter_1);
    let _e477 = (*scatter_1);
    wrapDiffuse = ((pow(max(_e467, vec3<f32>(0.00001f, 0.00001f, 0.00001f)), (vec3(1f) + _e469)) * (vec3(2f) + _e473)) / (vec3(2f) + (_e477 * 2f)));
    let _e482 = (*v_10);
    let _e483 = h_6;
    fresnel = (1f * (0.04f + (0.96f * pow((1f - clamp(dot(_e482, _e483), 0f, 1f)), 5f))));
    let _e491 = (*base_5);
    let _e492 = fresnel;
    let _e495 = wrapDiffuse;
    param_210 = vec3<f32>(0f, 0f, 0f);
    param_211 = 0f;
    let _e497 = (*roughness_6);
    param_212 = _e497;
    let _e498 = (*highlight_2);
    param_213 = _e498;
    let _e499 = (*n_17);
    param_214 = _e499;
    let _e500 = (*v_10);
    param_215 = _e500;
    let _e501 = (*l_6);
    param_216 = _e501;
    let _e502 = directBrdf_u0028_vf3_u003b_f1_u003b_f1_u003b_f1_u003b_vf3_u003b_vf3_u003b_vf3_u003b((&param_210), (&param_211), (&param_212), (&param_213), (&param_214), (&param_215), (&param_216));
    return (((_e491 * (1f - _e492)) * _e495) + _e502);
}

fn strandLobe_u0028_f1_u003b_f1_u003b(width_1: ptr<function, f32>, offset_13: ptr<function, f32>) -> f32 {
    let _e420 = (*width_1);
    let _e422 = (*offset_13);
    let _e424 = (*offset_13);
    let _e426 = (*width_1);
    let _e427 = (*width_1);
    return ((0.3989423f / _e420) * exp((((-0.5f * _e422) * _e424) / (_e426 * _e427))));
}

fn strandLight_u0028_vf3_u003b_f1_u003b_f1_u003b_vf3_u003b_vf3_u003b_vf3_u003b_f1_u003b(base_6: ptr<function, vec3<f32>>, roughness_7: ptr<function, f32>, highlight_3: ptr<function, f32>, t_3: ptr<function, vec3<f32>>, v_11: ptr<function, vec3<f32>>, l_7: ptr<function, vec3<f32>>, shadow_2: ptr<function, f32>) -> vec3<f32> {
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
    var light_8: vec3<f32>;
    var param_217: f32;
    var param_218: f32;
    var bentIndex: f32;
    var h_7: f32;
    var passIn: f32;
    var passOnce: vec3<f32>;
    var param_219: f32;
    var param_220: f32;
    var edge_3: f32;
    var param_221: f32;
    var param_222: f32;
    var facing_2: vec3<f32>;
    var param_223: vec3<f32>;
    var param_224: vec3<f32>;
    var wrapLight_1: f32;
    var pigmentLuma: f32;

    let _e454 = (*highlight_3);
    (*highlight_3) = (_e454 * 1f);
    let _e456 = (*t_3);
    let _e457 = (*l_7);
    sinL = clamp(dot(_e456, _e457), -1f, 1f);
    let _e460 = (*t_3);
    let _e461 = (*v_11);
    sinV = clamp(dot(_e460, _e461), -1f, 1f);
    let _e464 = sinV;
    let _e466 = sinL;
    cosD = cos((0.5f * abs((asin(_e464) - asin(_e466)))));
    let _e472 = (*l_7);
    let _e473 = sinL;
    let _e474 = (*t_3);
    lAcross = (_e472 - (_e474 * _e473));
    let _e477 = (*v_11);
    let _e478 = sinV;
    let _e479 = (*t_3);
    vAcross = (_e477 - (_e479 * _e478));
    let _e482 = lAcross;
    let _e483 = vAcross;
    let _e485 = lAcross;
    let _e486 = lAcross;
    let _e488 = vAcross;
    let _e489 = vAcross;
    cosPhi = (dot(_e482, _e483) * inverseSqrt(((dot(_e485, _e486) * dot(_e488, _e489)) + 0.000001f)));
    let _e495 = cosPhi;
    cosHalf = sqrt(clamp((0.5f + (0.5f * _e495)), 0f, 1f));
    let _e500 = (*roughness_7);
    let _e501 = (*roughness_7);
    width_2 = max((_e500 * _e501), 0.03f);
    let _e506 = unnamed.drawFiber[1u];
    scaleLean = _e506;
    let _e507 = sinL;
    let _e508 = sinV;
    sinSum = (_e507 + _e508);
    let _e510 = (*v_11);
    let _e511 = (*l_7);
    grazeWeight = pow((1f - sqrt(clamp((0.5f + (0.5f * dot(_e510, _e511))), 0f, 1f))), 5f);
    let _e519 = (*base_6);
    hairPigment = clamp(_e519, vec3<f32>(0.001f, 0.001f, 0.001f), vec3<f32>(1f, 1f, 1f));
    let _e521 = (*highlight_3);
    let _e522 = sinSum;
    let _e523 = scaleLean;
    let _e526 = width_2;
    param_217 = _e526;
    param_218 = (_e522 + (2f * _e523));
    let _e527 = strandLobe_u0028_f1_u003b_f1_u003b((&param_217), (&param_218));
    let _e530 = cosHalf;
    let _e532 = grazeWeight;
    light_8 = vec3(((((_e521 * _e527) * 0.25f) * _e530) * (0.0465f + (0.9535f * _e532))));
    let _e537 = cosD;
    let _e539 = cosD;
    bentIndex = ((1.19f / _e537) + (0.36f * _e539));
    let _e542 = cosPhi;
    let _e545 = bentIndex;
    let _e548 = cosHalf;
    h_7 = ((1f + ((0.6f - (0.8f * _e542)) / _e545)) * _e548);
    let _e550 = cosD;
    let _e551 = h_7;
    let _e552 = h_7;
    passIn = (1f - (0.0465f + (0.9535f * pow((1f - (_e550 * sqrt(clamp((1f - (_e551 * _e552)), 0f, 1f)))), 5f))));
    let _e563 = hairPigment;
    let _e564 = h_7;
    let _e565 = h_7;
    let _e567 = bentIndex;
    let _e568 = bentIndex;
    let _e575 = cosD;
    passOnce = pow(_e563, vec3(((0.5f * sqrt(clamp((1f - ((_e564 * _e565) / (_e567 * _e568))), 0f, 1f))) / _e575)));
    let _e581 = unnamed.drawFiber[0u];
    let _e582 = width_2;
    let _e584 = sinSum;
    let _e585 = scaleLean;
    param_219 = (0.5f * _e582);
    param_220 = (_e584 - _e585);
    let _e587 = strandLobe_u0028_f1_u003b_f1_u003b((&param_219), (&param_220));
    let _e589 = cosPhi;
    let _e594 = passIn;
    let _e596 = passIn;
    let _e598 = passOnce;
    let _e600 = light_8;
    light_8 = (_e600 + (_e598 * ((((_e581 * _e587) * exp(((-3.65f * _e589) - 3.98f))) * _e594) * _e596)));
    let _e602 = cosD;
    edge_3 = (1f - (0.0465f + (0.9535f * pow((1f - (0.5f * _e602)), 5f))));
    let _e609 = (*highlight_3);
    let _e610 = width_2;
    let _e612 = sinSum;
    let _e613 = scaleLean;
    param_221 = (2f * _e610);
    param_222 = (_e612 - (4f * _e613));
    let _e616 = strandLobe_u0028_f1_u003b_f1_u003b((&param_221), (&param_222));
    let _e618 = cosPhi;
    let _e623 = edge_3;
    let _e625 = edge_3;
    let _e627 = edge_3;
    let _e630 = hairPigment;
    let _e631 = cosD;
    let _e636 = light_8;
    light_8 = (_e636 + (pow(_e630, vec3((0.8f / _e631))) * (((((_e609 * _e616) * exp(((17f * _e618) - 16.78f))) * _e623) * _e625) * (1f - _e627))));
    let _e638 = vAcross;
    param_223 = _e638;
    let _e639 = (*v_11);
    param_224 = _e639;
    let _e640 = unitOr_u0028_vf3_u003b_vf3_u003b((&param_223), (&param_224));
    facing_2 = _e640;
    let _e641 = facing_2;
    let _e642 = (*l_7);
    wrapLight_1 = clamp(((dot(_e641, _e642) + 1f) * 0.25f), 0f, 1f);
    let _e647 = hairPigment;
    pigmentLuma = max(dot(_e647, vec3<f32>(0.2126f, 0.7152f, 0.0722f)), 0.001f);
    let _e650 = hairPigment;
    let _e652 = wrapLight_1;
    let _e656 = hairPigment;
    let _e657 = pigmentLuma;
    let _e660 = (*shadow_2);
    let _e665 = light_8;
    light_8 = (_e665 + (((sqrt(_e650) * _e652) / vec3(3.1415927f)) * pow((_e656 / vec3(_e657)), vec3((1f - _e660)))));
    let _e667 = light_8;
    return (max(_e667, vec3<f32>(0f, 0f, 0f)) * 3.1415927f);
}

fn snowTrack_u0028_vf3_u003b(p_14: ptr<function, vec3<f32>>) -> vec3<f32> {
    var side_3: f32;
    var at_10: vec2<f32>;
    var inside_5: vec2<f32>;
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
    var texel_6: vec2<i32>;
    var pair: vec4<f32>;
    var level: vec2<f32>;
    var local_47: vec2<f32>;

    let _e440 = unnamed_1.snowTracks[0i][3u];
    side_3 = _e440;
    let _e441 = (*p_14);
    let _e446 = unnamed_1.snowTracks[0i][2u];
    at_10 = (_e441.xz / vec2(_e446));
    let _e449 = at_10;
    let _e452 = unnamed_1.snowTracks[0i];
    inside_5 = (_e449 - _e452.xy);
    let _e455 = inside_5;
    let _e456 = side_3;
    let _e457 = inside_5;
    border = min(_e455, (vec2(_e456) - _e457));
    let _e462 = border[0u];
    let _e464 = border[1u];
    if (min(_e462, _e464) < 2f) {
        return vec3<f32>(0f, 0f, 0f);
    }
    let _e467 = at_10;
    center_2 = floor(_e467);
    let _e469 = at_10;
    let _e470 = center_2;
    f_11 = (_e469 - _e470);
    let _e473 = f_11[0u];
    let _e477 = f_11[0u];
    let _e481 = f_11[0u];
    let _e484 = f_11[0u];
    let _e486 = f_11[0u];
    let _e490 = f_11[0u];
    let _e493 = f_11[0u];
    wx = vec3<f32>(((0.5f * (1f - _e473)) * (1f - _e477)), ((0.5f + _e481) - (_e484 * _e486)), ((0.5f * _e490) * _e493));
    let _e497 = f_11[1u];
    let _e501 = f_11[1u];
    let _e505 = f_11[1u];
    let _e508 = f_11[1u];
    let _e510 = f_11[1u];
    let _e514 = f_11[1u];
    let _e517 = f_11[1u];
    wz = vec3<f32>(((0.5f * (1f - _e497)) * (1f - _e501)), ((0.5f + _e505) - (_e508 * _e510)), ((0.5f * _e514) * _e517));
    let _e521 = f_11[0u];
    let _e524 = f_11[0u];
    let _e528 = f_11[0u];
    dx = vec3<f32>((_e521 - 1f), (1f - (2f * _e524)), _e528);
    let _e531 = f_11[1u];
    let _e534 = f_11[1u];
    let _e538 = f_11[1u];
    dz = vec3<f32>((_e531 - 1f), (1f - (2f * _e534)), _e538);
    let _e540 = center_2;
    first_3 = (vec2<i32>(_e540) - vec2(1i));
    track = vec3<f32>(0f, 0f, 0f);
    z_4 = 0i;
    loop {
        let _e544 = z_4;
        if (_e544 < 3i) {
            x_3 = 0i;
            loop {
                let _e546 = x_3;
                if (_e546 < 3i) {
                    let _e548 = first_3;
                    let _e549 = x_3;
                    let _e550 = z_4;
                    let _e553 = side_3;
                    texel_6 = ((_e548 + vec2<i32>(_e549, _e550)) & vec2((i32(_e553) - 1i)));
                    let _e561 = unnamed_1.snowTracks[1i][1u];
                    let _e564 = texel_6[0u];
                    let _e569 = texel_6[1u];
                    let _e571 = textureLoad(localLightDataTexture, vec2<i32>((i32(_e561) + (_e564 >> u32(1i))), _e569), 0i);
                    pair = _e571;
                    let _e573 = texel_6[0u];
                    if ((_e573 & 1i) == 0i) {
                        let _e576 = pair;
                        local_47 = _e576.xy;
                    } else {
                        let _e578 = pair;
                        local_47 = _e578.zw;
                    }
                    let _e580 = local_47;
                    level = _e580;
                    let _e582 = level[1u];
                    let _e584 = (*p_14)[1u];
                    if (abs((_e582 - _e584)) > 0.6f) {
                        continue;
                    }
                    let _e589 = level[0u];
                    let _e593 = unnamed_1.snowTracks[1i][0u];
                    let _e596 = x_3;
                    let _e598 = dx[_e596];
                    let _e599 = z_4;
                    let _e601 = wz[_e599];
                    let _e603 = x_3;
                    let _e605 = wx[_e603];
                    let _e606 = z_4;
                    let _e608 = dz[_e606];
                    let _e610 = x_3;
                    let _e612 = wx[_e610];
                    let _e613 = z_4;
                    let _e615 = wz[_e613];
                    let _e619 = track;
                    track = (_e619 + (vec3<f32>((_e598 * _e601), (_e605 * _e608), (_e612 * _e615)) * max((_e589 - _e593), 0f)));
                    continue;
                } else {
                    break;
                }
                continuing {
                    let _e621 = x_3;
                    x_3 = (_e621 + 1i);
                }
            }
            continue;
        } else {
            break;
        }
        continuing {
            let _e623 = z_4;
            z_4 = (_e623 + 1i);
        }
    }
    let _e628 = unnamed_1.snowTracks[0i][2u];
    let _e629 = track;
    let _e632 = (_e629.xy / vec2(_e628));
    track[0u] = _e632.x;
    track[1u] = _e632.y;
    let _e637 = track;
    let _e638 = side_3;
    let _e641 = border[0u];
    let _e643 = border[1u];
    return (_e637 * smoothstep(2f, (0.1f * _e638), min(_e641, _e643)));
}

fn ripples_u0028_vf2_u003b_f1_u003b(xz: ptr<function, vec2<f32>>, time: ptr<function, f32>) -> vec2<f32> {
    var slope_2: vec2<f32>;
    var layer_5: i32;
    var p_15: vec2<f32>;
    var cell_3: vec2<f32>;
    var seed: f32;
    var param_225: vec2<f32>;
    var center_3: vec2<f32>;
    var param_226: vec2<f32>;
    var age: f32;
    var d_23: vec2<f32>;
    var r_3: f32;
    var ring: f32;
    var wave: f32;
    var local_48: vec2<f32>;

    slope_2 = vec2<f32>(0f, 0f);
    layer_5 = 0i;
    loop {
        let _e434 = layer_5;
        if (_e434 < 2i) {
            let _e436 = (*xz);
            let _e438 = layer_5;
            let _e441 = layer_5;
            p_15 = ((_e436 * 3.1f) + vec2<f32>((f32(_e438) * 17.3f), (f32(_e441) * 7.9f)));
            let _e446 = p_15;
            cell_3 = floor(_e446);
            let _e448 = cell_3;
            let _e449 = layer_5;
            param_225 = (_e448 + vec2((f32(_e449) * 31f)));
            let _e454 = hash21_u0028_vf2_u003b((&param_225));
            seed = _e454;
            let _e455 = cell_3;
            let _e458 = seed;
            let _e459 = cell_3;
            param_226 = (_e459 + vec2(5.7f));
            let _e462 = hash21_u0028_vf2_u003b((&param_226));
            center_3 = ((_e455 + vec2(0.25f)) + (vec2<f32>(_e458, _e462) * 0.5f));
            let _e466 = (*time);
            let _e468 = seed;
            age = fract(((_e466 * 1.1f) + (_e468 * 7.3f)));
            let _e472 = p_15;
            let _e473 = center_3;
            d_23 = (_e472 - _e473);
            let _e475 = d_23;
            r_3 = length(_e475);
            let _e477 = r_3;
            let _e478 = age;
            ring = (_e477 - (_e478 * 0.45f));
            let _e481 = ring;
            let _e484 = ring;
            let _e486 = ring;
            let _e491 = age;
            wave = ((sin((_e481 * 42f)) * exp(((-(_e484) * _e486) * 160f))) * (1f - _e491));
            let _e494 = r_3;
            if (_e494 > 0.0001f) {
                let _e496 = d_23;
                let _e497 = r_3;
                let _e500 = wave;
                local_48 = ((_e496 / vec2(_e497)) * _e500);
            } else {
                local_48 = vec2<f32>(0f, 0f);
            }
            let _e502 = local_48;
            let _e503 = slope_2;
            slope_2 = (_e503 + _e502);
            continue;
        } else {
            break;
        }
        continuing {
            let _e505 = layer_5;
            layer_5 = (_e505 + 1i);
        }
    }
    let _e507 = slope_2;
    return (_e507 * 0.5f);
}

fn applyWeather_u0028_vf3_u003b_f1_u003b_f1_u003b_f1_u003b_vf3_u003b_vf3_u003b(base_7: ptr<function, vec3<f32>>, metallic_4: ptr<function, f32>, roughness_8: ptr<function, f32>, ao_2: ptr<function, f32>, n_18: ptr<function, vec3<f32>>, geometric: ptr<function, vec3<f32>>) {
    var boxes: f32;
    var param_227: vec3<f32>;
    var cover_3: f32;
    var param_228: vec3<f32>;
    var param_229: vec3<f32>;
    var param_230: i32;
    var wet: f32;
    var snow: f32;
    var param_231: vec3<f32>;
    var param_232: vec3<f32>;
    var param_233: i32;
    var puddles: f32;
    var rings: f32;
    var up_1: f32;
    var xz_1: vec2<f32>;
    var pattern: f32;
    var param_234: vec2<f32>;
    var param_235: vec2<f32>;
    var param_236: vec2<f32>;
    var w_1: f32;
    var water: f32;
    var slope_3: vec2<f32>;
    var local_49: vec2<f32>;
    var param_237: vec2<f32>;
    var param_238: f32;
    var level_1: f32;
    var track_1: vec3<f32>;
    var local_50: vec3<f32>;
    var param_239: vec3<f32>;
    var thickness_1: f32;
    var lying: f32;
    var param_240: vec2<f32>;

    let _e456 = world_1;
    param_227 = _e456;
    let _e457 = shelterCover_u0028_vf3_u003b((&param_227));
    boxes = _e457;
    let _e458 = boxes;
    let _e459 = world_1;
    param_228 = _e459;
    let _e460 = (*geometric);
    param_229 = _e460;
    param_230 = 0i;
    let _e461 = mapCover_u0028_vf3_u003b_vf3_u003b_i1_u003b((&param_228), (&param_229), (&param_230));
    cover_3 = max(_e458, _e461);
    let _e466 = unnamed_1.weatherData[0i][0u];
    let _e470 = unnamed_1.weatherData[1i][0u];
    let _e471 = cover_3;
    wet = mix(_e466, _e470, _e471);
    snow = 0f;
    let _e476 = unnamed_1.weatherData[0i][2u];
    let _e480 = unnamed_1.weatherData[1i][1u];
    if ((_e476 + _e480) > 0f) {
        let _e486 = unnamed_1.weatherData[0i][2u];
        let _e490 = unnamed_1.weatherData[1i][1u];
        let _e491 = boxes;
        let _e492 = world_1;
        param_231 = _e492;
        let _e493 = (*geometric);
        param_232 = _e493;
        param_233 = 1i;
        let _e494 = mapCover_u0028_vf3_u003b_vf3_u003b_i1_u003b((&param_231), (&param_232), (&param_233));
        snow = mix(_e486, _e490, max(_e491, _e494));
    }
    let _e500 = unnamed_1.weatherData[0i][1u];
    let _e501 = cover_3;
    puddles = (_e500 * (1f - _e501));
    let _e507 = unnamed_1.weatherData[20i][3u];
    let _e508 = cover_3;
    rings = (_e507 * (1f - _e508));
    let _e512 = (*geometric)[1u];
    up_1 = clamp(_e512, 0f, 1f);
    let _e514 = world_1;
    let _e519 = unnamed_1.weatherData[2i][3u];
    xz_1 = (_e514.xz / vec2(max(_e519, 0.001f)));
    let _e523 = xz_1;
    param_234 = _e523;
    let _e524 = noise2_u0028_vf2_u003b((&param_234));
    let _e526 = xz_1;
    param_235 = ((_e526 * 2.7f) + vec2(3.1f));
    let _e530 = noise2_u0028_vf2_u003b((&param_235));
    let _e533 = xz_1;
    param_236 = ((_e533 * 7.3f) + vec2(1.7f));
    let _e537 = noise2_u0028_vf2_u003b((&param_236));
    pattern = (((0.62f * _e524) + (0.26f * _e530)) + (0.12f * _e537));
    let _e540 = wet;
    if (_e540 > 0f) {
        let _e542 = wet;
        let _e543 = up_1;
        let _e547 = pattern;
        w_1 = ((_e542 * (0.45f + (0.55f * _e543))) * (0.85f + (0.3f * _e547)));
        let _e551 = w_1;
        w_1 = clamp(_e551, 0f, 1f);
        let _e553 = w_1;
        let _e555 = (*metallic_4);
        let _e559 = (*base_7);
        (*base_7) = (_e559 * (1f - ((0.5f * _e553) * (1f - _e555))));
        let _e561 = (*roughness_8);
        let _e562 = (*roughness_8);
        let _e564 = w_1;
        (*roughness_8) = mix(_e561, min(_e562, 0.12f), _e564);
    }
    let _e566 = puddles;
    let _e568 = up_1;
    if ((_e566 > 0f) && (_e568 > 0.9f)) {
        let _e571 = puddles;
        let _e574 = puddles;
        let _e577 = pattern;
        let _e580 = up_1;
        water = (smoothstep(((1f - _e571) - 0.04f), ((1f - _e574) + 0.04f), (1f - _e577)) * smoothstep(0.9f, 0.97f, _e580));
        let _e583 = water;
        let _e585 = (*metallic_4);
        let _e589 = (*base_7);
        (*base_7) = (_e589 * (1f - ((0.35f * _e583) * (1f - _e585))));
        let _e591 = (*metallic_4);
        let _e592 = water;
        (*metallic_4) = mix(_e591, 0f, _e592);
        let _e594 = (*roughness_8);
        let _e595 = water;
        (*roughness_8) = mix(_e594, 0.02f, _e595);
        let _e597 = (*ao_2);
        let _e598 = water;
        (*ao_2) = mix(_e597, 1f, _e598);
        let _e600 = rings;
        if (_e600 > 0f) {
            let _e602 = rings;
            let _e603 = world_1;
            param_237 = _e603.xz;
            let _e607 = unnamed.camera[3u];
            param_238 = _e607;
            let _e608 = ripples_u0028_vf2_u003b_f1_u003b((&param_237), (&param_238));
            local_49 = (_e608 * _e602);
        } else {
            local_49 = vec2<f32>(0f, 0f);
        }
        let _e610 = local_49;
        slope_3 = _e610;
        let _e611 = (*n_18);
        let _e613 = slope_3[0u];
        let _e616 = slope_3[1u];
        let _e620 = water;
        (*n_18) = normalize(mix(_e611, normalize(vec3<f32>(-(_e613), 1f, -(_e616))), vec3(_e620)));
    }
    let _e624 = snow;
    if (_e624 > 0f) {
        let _e626 = up_1;
        level_1 = smoothstep(0.35f, 0.8f, _e626);
        let _e631 = unnamed_1.snowTracks[1i][3u];
        if (_e631 > 0.5f) {
            let _e633 = world_1;
            param_239 = _e633;
            let _e634 = snowTrack_u0028_vf3_u003b((&param_239));
            local_50 = _e634;
        } else {
            local_50 = vec3<f32>(0f, 0f, 0f);
        }
        let _e635 = local_50;
        track_1 = _e635;
        let _e636 = snow;
        let _e640 = unnamed_1.snowTracks[1i][2u];
        thickness_1 = (_e636 * _e640);
        let _e643 = track_1[2u];
        let _e646 = snow;
        snow = (_e646 * (1f - smoothstep(0.75f, 1f, _e643)));
        let _e648 = level_1;
        let _e649 = snow;
        let _e652 = snow;
        let _e655 = pattern;
        let _e658 = world_1;
        param_240 = (_e658.xz * 9.1f);
        let _e661 = noise2_u0028_vf2_u003b((&param_240));
        lying = (_e648 * smoothstep(((1f - _e649) - 0.1f), ((1f - _e652) + 0.1f), ((1f - (0.5f * _e655)) - (0.5f * _e661))));
        let _e666 = lying;
        snowCover = _e666;
        let _e667 = (*base_7);
        let _e669 = track_1[2u];
        let _e673 = lying;
        (*base_7) = mix(_e667, (vec3<f32>(0.88f, 0.9f, 0.93f) * (1f - (0.2f * _e669))), vec3(_e673));
        let _e676 = (*metallic_4);
        let _e677 = lying;
        (*metallic_4) = mix(_e676, 0f, _e677);
        let _e679 = (*roughness_8);
        let _e680 = lying;
        (*roughness_8) = mix(_e679, 0.7f, _e680);
        let _e682 = (*ao_2);
        let _e683 = lying;
        let _e686 = track_1[2u];
        let _e688 = level_1;
        (*ao_2) = (mix(_e682, 1f, _e683) * (1f - ((0.45f * _e686) * _e688)));
        let _e692 = (*n_18);
        let _e693 = (*geometric);
        let _e694 = lying;
        let _e697 = level_1;
        let _e698 = thickness_1;
        let _e701 = track_1[0u];
        let _e703 = track_1[1u];
        (*n_18) = normalize((mix(_e692, _e693, vec3(_e694)) + (vec3<f32>(_e701, 0f, _e703) * (_e697 * _e698))));
    }
    return;
}

fn strandAxis_u0028_vf3_u003b_vf3_u003b(dpdx_4: ptr<function, vec3<f32>>, dpdy_4: ptr<function, vec3<f32>>) -> vec3<f32> {
    var uvX: vec2<f32>;
    var uvY: vec2<f32>;
    var det_1: f32;
    var param_241: vec3<f32>;
    var param_242: vec3<f32>;

    let _e425 = coord_1;
    let _e426 = dpdx(_e425);
    uvX = _e426;
    let _e427 = coord_1;
    let _e428 = dpdy(_e427);
    uvY = _e428;
    let _e430 = uvX[0u];
    let _e432 = uvY[1u];
    let _e435 = uvX[1u];
    let _e437 = uvY[0u];
    det_1 = ((_e430 * _e432) - (_e435 * _e437));
    let _e440 = (*dpdy_4);
    let _e442 = uvX[0u];
    let _e444 = (*dpdx_4);
    let _e446 = uvY[0u];
    let _e449 = det_1;
    param_241 = (((_e440 * _e442) - (_e444 * _e446)) * select(1f, -1f, (_e449 < 0f)));
    param_242 = vec3<f32>(0f, 1f, 0f);
    let _e453 = unitOr_u0028_vf3_u003b_vf3_u003b((&param_241), (&param_242));
    return _e453;
}

fn mappedNormal_u0028_vf3_u003b_vf3_u003b(n_19: ptr<function, vec3<f32>>, sampleRGB: ptr<function, vec3<f32>>) -> vec3<f32> {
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
    var local_51: vec3<f32>;
    var param_243: vec3<f32>;
    var param_244: vec3<f32>;

    let _e433 = world_1;
    let _e434 = dpdx(_e433);
    dx_1 = _e434;
    let _e435 = world_1;
    let _e436 = dpdy(_e435);
    dy = _e436;
    let _e437 = coord_1;
    let _e438 = dpdx(_e437);
    uvX_1 = _e438;
    let _e439 = coord_1;
    let _e440 = dpdy(_e439);
    uvY_1 = _e440;
    let _e442 = uvX_1[0u];
    let _e444 = uvY_1[1u];
    let _e447 = uvX_1[1u];
    let _e449 = uvY_1[0u];
    det_2 = ((_e442 * _e444) - (_e447 * _e449));
    let _e452 = det_2;
    let _e453 = det_2;
    let _e455 = uvX_1;
    let _e456 = uvX_1;
    let _e459 = uvY_1;
    let _e460 = uvY_1;
    if ((_e452 * _e453) <= ((0.0000000001f * dot(_e455, _e456)) * dot(_e459, _e460))) {
        let _e464 = (*n_19);
        return _e464;
    }
    let _e465 = dx_1;
    let _e467 = uvY_1[1u];
    let _e469 = dy;
    let _e471 = uvX_1[1u];
    let _e474 = det_2;
    du = (((_e465 * _e467) - (_e469 * _e471)) * sign(_e474));
    let _e477 = dy;
    let _e479 = uvX_1[0u];
    let _e481 = dx_1;
    let _e483 = uvY_1[0u];
    let _e486 = det_2;
    dv = (((_e477 * _e479) - (_e481 * _e483)) * sign(_e486));
    let _e489 = du;
    let _e490 = (*n_19);
    let _e491 = (*n_19);
    let _e492 = du;
    tangent = (_e489 - (_e490 * dot(_e491, _e492)));
    let _e496 = tangent;
    let _e497 = tangent;
    let _e499 = du;
    let _e500 = du;
    if (dot(_e496, _e497) <= (0.0000000001f * dot(_e499, _e500))) {
        let _e504 = (*n_19);
        return _e504;
    }
    let _e505 = tangent;
    tangent = normalize(_e505);
    let _e507 = (*n_19);
    let _e508 = tangent;
    bitangent = cross(_e507, _e508);
    let _e510 = bitangent;
    let _e511 = dv;
    handedness = dot(_e510, _e511);
    let _e513 = handedness;
    let _e514 = handedness;
    let _e516 = dv;
    let _e517 = dv;
    if ((_e513 * _e514) <= (0.0000000001f * dot(_e516, _e517))) {
        let _e521 = (*n_19);
        return _e521;
    }
    let _e522 = (*sampleRGB);
    local_51 = ((_e522 * 2f) - vec3(1f));
    let _e528 = unnamed.emissionNormal[3u];
    let _e529 = local_51;
    let _e531 = (_e529.xy * _e528);
    local_51[0u] = _e531.x;
    local_51[1u] = _e531.y;
    let _e536 = tangent;
    let _e538 = local_51[0u];
    let _e540 = bitangent;
    let _e541 = handedness;
    let _e545 = local_51[1u];
    let _e548 = (*n_19);
    let _e550 = local_51[2u];
    param_243 = (((_e536 * _e538) + ((_e540 * sign(_e541)) * _e545)) + (_e548 * _e550));
    let _e553 = (*n_19);
    param_244 = _e553;
    let _e554 = unitOr_u0028_vf3_u003b_vf3_u003b((&param_243), (&param_244));
    return _e554;
}

fn physicalColor_u0028_() -> vec4<f32> {
    var base_8: vec4<f32>;
    var emission: vec3<f32>;
    var orm: vec3<f32>;
    var n_20: vec3<f32>;
    var param_245: vec3<f32>;
    var param_246: vec3<f32>;
    var dpdx_5: vec3<f32>;
    var dpdy_5: vec3<f32>;
    var depthSlope_2: vec2<f32>;
    var tile_3: vec2<f32>;
    var edge_4: vec2<f32>;
    var uv_10: vec2<f32>;
    var colorMap: vec4<f32>;
    var param_247: vec3<f32>;
    var param_248: vec3<f32>;
    var param_249: vec3<f32>;
    var param_250: vec3<f32>;
    var strand: vec3<f32>;
    var isStrand: bool;
    var local_52: vec3<f32>;
    var param_251: vec3<f32>;
    var param_252: vec3<f32>;
    var param_253: vec3<f32>;
    var param_254: vec3<f32>;
    var scatter_2: vec3<f32>;
    var metallic_5: f32;
    var roughness_9: f32;
    var ao_3: f32;
    var thin: vec3<f32>;
    var weather: bool;
    var b_5: vec3<f32>;
    var param_255: vec3<f32>;
    var param_256: vec3<f32>;
    var param_257: vec3<f32>;
    var param_258: f32;
    var param_259: f32;
    var param_260: f32;
    var param_261: vec3<f32>;
    var param_262: vec3<f32>;
    var shadedBase: vec3<f32>;
    var isSoft: bool;
    var smoothNormal_1: vec3<f32>;
    var param_263: vec3<f32>;
    var param_264: vec3<f32>;
    var translucent: bool;
    var farBase: vec3<f32>;
    var v_12: vec3<f32>;
    var param_265: vec3<f32>;
    var param_266: vec3<f32>;
    var l_8: vec3<f32>;
    var param_267: vec3<f32>;
    var param_268: vec3<f32>;
    var local_53: vec3<f32>;
    var param_269: vec3<f32>;
    var param_270: vec3<f32>;
    var param_271: vec3<f32>;
    var param_272: vec3<f32>;
    var shadow_3: f32;
    var direct_1: vec3<f32>;
    var param_273: vec3<f32>;
    var param_274: vec3<f32>;
    var local_54: f32;
    var param_275: vec3<f32>;
    var param_276: vec3<f32>;
    var param_277: vec3<f32>;
    var param_278: vec2<f32>;
    var param_279: f32;
    var param_280: vec3<f32>;
    var param_281: f32;
    var param_282: f32;
    var param_283: vec3<f32>;
    var param_284: vec3<f32>;
    var param_285: vec3<f32>;
    var param_286: f32;
    var param_287: vec3<f32>;
    var param_288: f32;
    var param_289: f32;
    var param_290: vec3<f32>;
    var param_291: vec3<f32>;
    var param_292: vec3<f32>;
    var param_293: vec3<f32>;
    var param_294: vec3<f32>;
    var param_295: f32;
    var param_296: vec3<f32>;
    var param_297: vec3<f32>;
    var param_298: f32;
    var param_299: f32;
    var param_300: f32;
    var param_301: vec3<f32>;
    var param_302: vec3<f32>;
    var param_303: vec3<f32>;
    var first_4: i32;
    var count_5: i32;
    var clustered: bool;
    var grid_3: vec4<f32>;
    var slices: vec4<f32>;
    var ndc_7: vec2<f32>;
    var tile_4: vec2<i32>;
    var range_3: f32;
    var slice: i32;
    var local_55: i32;
    var cluster: i32;
    var ranges: vec4<f32>;
    var param_304: i32;
    var entry: vec2<f32>;
    var local_56: vec2<f32>;
    var k_4: i32;
    var item: i32;
    var i_8: i32;
    var param_305: i32;
    var offset_14: i32;
    var source: vec4<f32>;
    var param_306: i32;
    var intensity_1: vec4<f32>;
    var param_307: i32;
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
    var param_308: i32;
    var param_309: i32;
    var param_310: i32;
    var litThrough: bool;
    var ratio: f32;
    var cutoff: f32;
    var attenuation: f32;
    var cone: vec4<f32>;
    var param_311: i32;
    var settings_1: vec4<f32>;
    var param_312: i32;
    var shadowSpread_1: f32;
    var angle: f32;
    var seen_1: f32;
    var param_313: f32;
    var param_314: bool;
    var param_315: vec3<f32>;
    var param_316: vec3<f32>;
    var param_317: f32;
    var param_318: f32;
    var local_57: f32;
    var param_319: i32;
    var param_320: i32;
    var param_321: vec3<f32>;
    var lampHighlight: vec3<f32>;
    var areaArriving: vec3<f32>;
    var param_322: vec3<f32>;
    var param_323: vec3<f32>;
    var param_324: vec3<f32>;
    var solidAngle_1: f32;
    var areaUpright: f32;
    var areaRisen: f32;
    var param_325: f32;
    var param_326: f32;
    var param_327: vec3<f32>;
    var param_328: f32;
    var param_329: f32;
    var param_330: f32;
    var param_331: vec3<f32>;
    var param_332: vec3<f32>;
    var param_333: vec3<f32>;
    var param_334: vec3<f32>;
    var param_335: vec3<f32>;
    var param_336: vec3<f32>;
    var param_337: f32;
    var areaLeaning: vec3<f32>;
    var areaTilt: f32;
    var reflected: vec3<f32>;
    var param_338: vec3<f32>;
    var param_339: f32;
    var param_340: f32;
    var param_341: vec3<f32>;
    var param_342: vec3<f32>;
    var param_343: vec3<f32>;
    var param_344: f32;
    var param_345: vec3<f32>;
    var param_346: f32;
    var param_347: f32;
    var param_348: vec3<f32>;
    var param_349: vec3<f32>;
    var param_350: vec3<f32>;
    var param_351: vec3<f32>;
    var param_352: vec3<f32>;
    var param_353: f32;
    var param_354: vec3<f32>;
    var param_355: vec3<f32>;
    var param_356: f32;
    var param_357: f32;
    var param_358: f32;
    var param_359: vec3<f32>;
    var param_360: vec3<f32>;
    var param_361: vec3<f32>;
    var ambient_1: vec3<f32>;
    var local_58: f32;
    var reflection_2: vec3<f32>;
    var param_362: vec3<f32>;
    var param_363: f32;
    var param_364: f32;
    var param_365: f32;
    var param_366: vec3<f32>;
    var param_367: vec3<f32>;
    var param_368: vec3<f32>;
    var behind_1: vec3<f32>;
    var mirrored: vec3<f32>;
    var param_369: vec3<f32>;
    var param_370: f32;
    var param_371: f32;
    var param_372: f32;
    var param_373: vec3<f32>;
    var param_374: vec3<f32>;
    var param_375: vec3<f32>;
    var flash_1: vec3<f32>;
    var param_376: vec3<f32>;
    var param_377: f32;
    var param_378: f32;
    var param_379: vec3<f32>;
    var view_1: i32;
    var param_380: i32;
    var param_381: vec3<f32>;
    var param_382: vec3<f32>;
    var param_383: f32;
    var param_384: vec3<f32>;
    var param_385: vec3<f32>;
    var param_386: vec3<f32>;
    var param_387: f32;
    var radiance: vec3<f32>;
    var param_388: vec3<f32>;
    var param_389: vec3<f32>;
    var phi_8340_: bool;
    var phi_8396_: bool;
    var phi_8501_: bool;
    var phi_8509_: bool;
    var phi_8521_: bool;
    var phi_8536_: bool;
    var phi_9023_: bool;

    let _e652 = unnamed.baseFactor;
    let _e653 = albedo_1;
    base_8 = (_e652 * _e653);
    let _e656 = unnamed.emissionNormal;
    emission = _e656.xyz;
    orm = vec3<f32>(1f, 1f, 1f);
    let _e658 = surfaceNormal_1;
    param_245 = _e658;
    param_246 = vec3<f32>(0f, 1f, 0f);
    let _e659 = unitOr_u0028_vf3_u003b_vf3_u003b((&param_245), (&param_246));
    n_20 = _e659;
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
        param_247 = _e697.xyz;
        let _e699 = srgbToLinear_u0028_vf3_u003b((&param_247));
        let _e701 = colorMap[3u];
        let _e706 = base_8;
        base_8 = (_e706 * vec4<f32>(_e699.x, _e699.y, _e699.z, _e701));
        let _e708 = uv_10;
        let _e710 = tile_3[0u];
        let _e713 = textureSample(atlasTexture, atlasSampler, (_e708 + vec2<f32>(_e710, 0f)));
        let _e714 = n_20;
        param_248 = _e714;
        param_249 = _e713.xyz;
        let _e716 = mappedNormal_u0028_vf3_u003b_vf3_u003b((&param_248), (&param_249));
        n_20 = _e716;
        let _e717 = uv_10;
        let _e719 = tile_3[1u];
        let _e722 = textureSample(atlasTexture, atlasSampler, (_e717 + vec2<f32>(0f, _e719)));
        orm = _e722.xyz;
        let _e724 = uv_10;
        let _e725 = tile_3;
        let _e727 = textureSample(atlasTexture, atlasSampler, (_e724 + _e725));
        param_250 = _e727.xyz;
        let _e729 = srgbToLinear_u0028_vf3_u003b((&param_250));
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
            param_251 = _e741;
            param_252 = vec3<f32>(0f, 1f, 0f);
            let _e742 = unitOr_u0028_vf3_u003b_vf3_u003b((&param_251), (&param_252));
            local_52 = _e742;
        } else {
            let _e743 = dpdx_5;
            param_253 = _e743;
            let _e744 = dpdy_5;
            param_254 = _e744;
            let _e745 = strandAxis_u0028_vf3_u003b_vf3_u003b((&param_253), (&param_254));
            local_52 = _e745;
        }
        let _e746 = local_52;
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
    phi_8340_ = _e774;
    if !(_e774) {
        let _e778 = unnamed_1.weatherData[0i];
        let _e781 = unnamed_1.weatherData[0i];
        let _e786 = unnamed_1.weatherData[1i][0u];
        let _e791 = unnamed_1.weatherData[1i][1u];
        phi_8340_ = (((dot(_e778, _e781) + _e786) + _e791) > 0f);
    }
    let _e795 = phi_8340_;
    weather = _e795;
    if NO_WEATHER {
        weather = false;
    }
    let _e796 = weather;
    if _e796 {
        let _e797 = base_8;
        b_5 = _e797.xyz;
        let _e799 = surfaceNormal_1;
        param_255 = _e799;
        param_256 = vec3<f32>(0f, 1f, 0f);
        let _e800 = unitOr_u0028_vf3_u003b_vf3_u003b((&param_255), (&param_256));
        let _e801 = b_5;
        param_257 = _e801;
        let _e802 = metallic_5;
        param_258 = _e802;
        let _e803 = roughness_9;
        param_259 = _e803;
        let _e804 = ao_3;
        param_260 = _e804;
        let _e805 = n_20;
        param_261 = _e805;
        param_262 = _e800;
        applyWeather_u0028_vf3_u003b_f1_u003b_f1_u003b_f1_u003b_vf3_u003b_vf3_u003b((&param_257), (&param_258), (&param_259), (&param_260), (&param_261), (&param_262));
        let _e806 = param_257;
        b_5 = _e806;
        let _e807 = param_258;
        metallic_5 = _e807;
        let _e808 = param_259;
        roughness_9 = _e808;
        let _e809 = param_260;
        ao_3 = _e809;
        let _e810 = param_261;
        n_20 = _e810;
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
    phi_8396_ = _e830;
    if _e830 {
        let _e831 = scatter_2;
        phi_8396_ = any((_e831 > vec3<f32>(0f, 0f, 0f)));
    }
    let _e835 = phi_8396_;
    isSoft = _e835;
    if NO_SCATTER {
        isSoft = false;
    }
    let _e836 = surfaceNormal_1;
    param_263 = _e836;
    let _e837 = n_20;
    param_264 = _e837;
    let _e838 = unitOr_u0028_vf3_u003b_vf3_u003b((&param_263), (&param_264));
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
    param_265 = (_e876.xyz - _e878);
    let _e880 = n_20;
    param_266 = _e880;
    let _e881 = unitOr_u0028_vf3_u003b_vf3_u003b((&param_265), (&param_266));
    v_12 = _e881;
    let _e883 = unnamed.sun;
    param_267 = _e883.xyz;
    param_268 = vec3<f32>(0f, 0f, 0f);
    let _e885 = unitOr_u0028_vf3_u003b_vf3_u003b((&param_267), (&param_268));
    l_8 = _e885;
    let _e886 = isStrand;
    if _e886 {
        let _e889 = unnamed.drawFiber[3u];
        if (_e889 > 1.5f) {
            let _e891 = strand;
            let _e892 = v_12;
            param_269 = (_e891 + (_e892 * 0.5f));
            let _e895 = strand;
            param_270 = _e895;
            let _e896 = unitOr_u0028_vf3_u003b_vf3_u003b((&param_269), (&param_270));
            local_53 = _e896;
        } else {
            let _e897 = v_12;
            let _e898 = strand;
            let _e899 = v_12;
            let _e900 = strand;
            param_271 = (_e897 - (_e898 * dot(_e899, _e900)));
            let _e904 = n_20;
            param_272 = _e904;
            let _e905 = unitOr_u0028_vf3_u003b_vf3_u003b((&param_271), (&param_272));
            local_53 = _e905;
        }
        let _e906 = local_53;
        n_20 = _e906;
    }
    shadow_3 = 1f;
    direct_1 = vec3<f32>(0f, 0f, 0f);
    phi_8501_ = NO_CASCADES;
    if !(NO_CASCADES) {
        let _e910 = unnamed_1.cascadeView[3u];
        phi_8501_ = (_e910 < 0.5f);
    }
    let _e913 = phi_8501_;
    phi_8509_ = _e913;
    if !(_e913) {
        let _e915 = n_20;
        let _e916 = l_8;
        phi_8509_ = (dot(_e915, _e916) > 0f);
    }
    let _e920 = phi_8509_;
    let _e921 = translucent;
    let _e923 = isSoft;
    let _e925 = isStrand;
    let _e926 = (((_e920 || _e921) || _e923) || _e925);
    phi_8521_ = _e926;
    if !(_e926) {
        let _e928 = debugView_u0028_();
        phi_8521_ = (_e928 == 9i);
    }
    let _e931 = phi_8521_;
    if _e931 {
        let _e932 = surfaceNormal_1;
        param_273 = _e932;
        let _e933 = n_20;
        param_274 = _e933;
        let _e934 = unitOr_u0028_vf3_u003b_vf3_u003b((&param_273), (&param_274));
        let _e935 = translucent;
        phi_8536_ = _e935;
        if _e935 {
            let _e936 = n_20;
            let _e937 = l_8;
            phi_8536_ = (dot(_e936, _e937) < 0f);
        }
        let _e941 = phi_8536_;
        if _e941 {
            let _e944 = unnamed.drawThin[3u];
            local_54 = _e944;
        } else {
            local_54 = 0f;
        }
        param_275 = _e934;
        let _e945 = dpdx_5;
        param_276 = _e945;
        let _e946 = dpdy_5;
        param_277 = _e946;
        let _e947 = depthSlope_2;
        param_278 = _e947;
        let _e948 = local_54;
        param_279 = _e948;
        let _e949 = sunVisibility_u0028_vf3_u003b_vf3_u003b_vf3_u003b_vf2_u003b_f1_u003b((&param_275), (&param_276), (&param_277), (&param_278), (&param_279));
        shadow_3 = _e949;
        let _e950 = shadow_3;
        if (_e950 > 0f) {
            let _e952 = isStrand;
            if _e952 {
                let _e953 = shadedBase;
                param_280 = _e953;
                let _e954 = roughness_9;
                param_281 = _e954;
                param_282 = 1f;
                let _e955 = strand;
                param_283 = _e955;
                let _e956 = v_12;
                param_284 = _e956;
                let _e957 = l_8;
                param_285 = _e957;
                let _e958 = shadow_3;
                param_286 = _e958;
                let _e959 = strandLight_u0028_vf3_u003b_f1_u003b_f1_u003b_vf3_u003b_vf3_u003b_vf3_u003b_f1_u003b((&param_280), (&param_281), (&param_282), (&param_283), (&param_284), (&param_285), (&param_286));
                direct_1 = _e959;
            } else {
                let _e960 = isSoft;
                if _e960 {
                    let _e961 = shadedBase;
                    param_287 = _e961;
                    let _e962 = roughness_9;
                    param_288 = _e962;
                    param_289 = 1f;
                    let _e963 = scatter_2;
                    param_290 = _e963;
                    let _e964 = n_20;
                    param_291 = _e964;
                    let _e965 = smoothNormal_1;
                    param_292 = _e965;
                    let _e966 = v_12;
                    param_293 = _e966;
                    let _e967 = l_8;
                    param_294 = _e967;
                    let _e968 = skinLight_u0028_vf3_u003b_f1_u003b_f1_u003b_vf3_u003b_vf3_u003b_vf3_u003b_vf3_u003b_vf3_u003b((&param_287), (&param_288), (&param_289), (&param_290), (&param_291), (&param_292), (&param_293), (&param_294));
                    let _e969 = shadow_3;
                    param_295 = _e969;
                    let _e970 = scatter_2;
                    param_296 = _e970;
                    let _e971 = skinShadow_u0028_f1_u003b_vf3_u003b((&param_295), (&param_296));
                    let _e972 = shadow_3;
                    direct_1 = (_e968 * (_e971 / vec3(_e972)));
                } else {
                    let _e976 = shadedBase;
                    param_297 = _e976;
                    let _e977 = metallic_5;
                    param_298 = _e977;
                    let _e978 = roughness_9;
                    param_299 = _e978;
                    param_300 = 1f;
                    let _e979 = n_20;
                    param_301 = _e979;
                    let _e980 = v_12;
                    param_302 = _e980;
                    let _e981 = l_8;
                    param_303 = _e981;
                    let _e982 = directBrdf_u0028_vf3_u003b_f1_u003b_f1_u003b_f1_u003b_vf3_u003b_vf3_u003b_vf3_u003b((&param_297), (&param_298), (&param_299), (&param_300), (&param_301), (&param_302), (&param_303));
                    direct_1 = _e982;
                }
            }
            let _e983 = translucent;
            if _e983 {
                let _e984 = farBase;
                let _e985 = n_20;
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
    first_4 = 0i;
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
            local_55 = 0i;
        } else {
            let _e1044 = range_3;
            let _e1046 = slices[0u];
            let _e1050 = slices[1u];
            local_55 = i32(floor((log((_e1044 / _e1046)) * _e1050)));
        }
        let _e1054 = local_55;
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
            param_304 = (i32(_e1076) + (_e1078 / 2i));
            let _e1081 = lightTexel_u0028_i1_u003b((&param_304));
            ranges = _e1081;
            let _e1082 = cluster;
            if ((_e1082 & 1i) == 0i) {
                let _e1085 = ranges;
                local_56 = _e1085.xy;
            } else {
                let _e1087 = ranges;
                local_56 = _e1087.zw;
            }
            let _e1089 = local_56;
            entry = _e1089;
            let _e1091 = entry[0u];
            first_4 = i32(_e1091);
            let _e1094 = entry[1u];
            count_5 = i32(_e1094);
        }
    }
    k_4 = 0i;
    loop {
        let _e1096 = k_4;
        let _e1097 = count_5;
        if (_e1096 < _e1097) {
            let _e1099 = first_4;
            let _e1100 = k_4;
            item = (_e1099 + _e1100);
            let _e1105 = unnamed_1.localLights[2i][2u];
            let _e1107 = item;
            param_305 = (i32(_e1105) + (_e1107 / 4i));
            let _e1110 = lightTexel_u0028_i1_u003b((&param_305));
            let _e1111 = item;
            let _e1112 = (_e1111 & 3i);
            i_8 = i32(select(select(select(_e1110[0i], _e1110[1i], (1i == _e1112)), _e1110[2i], (2i == _e1112)), _e1110[3i], (3i == _e1112)));
            let _e1128 = i_8;
            offset_14 = (4i * _e1128);
            let _e1130 = offset_14;
            param_306 = _e1130;
            let _e1131 = lightTexel_u0028_i1_u003b((&param_306));
            source = _e1131;
            let _e1132 = offset_14;
            param_307 = (_e1132 + 1i);
            let _e1134 = lightTexel_u0028_i1_u003b((&param_307));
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
                param_308 = _e1184;
                let _e1185 = lightTexel_u0028_i1_u003b((&param_308));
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
                    param_309 = (_e1199 + 1i);
                    let _e1201 = lightTexel_u0028_i1_u003b((&param_309));
                    areaSide_2 = _e1201;
                    let _e1202 = moreAt;
                    param_310 = (_e1202 + 2i);
                    let _e1204 = lightTexel_u0028_i1_u003b((&param_310));
                    areaRise_2 = _e1204;
                }
            }
            let _e1205 = translucent;
            let _e1206 = isSoft;
            let _e1208 = isStrand;
            litThrough = ((_e1205 || _e1206) || _e1208);
            let _e1210 = n_20;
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
            param_311 = (_e1244 + 2i);
            let _e1246 = lightTexel_u0028_i1_u003b((&param_311));
            cone = _e1246;
            let _e1247 = offset_14;
            param_312 = (_e1247 + 3i);
            let _e1249 = lightTexel_u0028_i1_u003b((&param_312));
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
                param_313 = _e1297;
                let _e1298 = spot_1;
                param_314 = _e1298;
                let _e1299 = source;
                param_315 = _e1299.xyz;
                let _e1301 = toward;
                param_316 = _e1301;
                param_317 = sqrt(_e1294);
                let _e1302 = shadowSpread_1;
                param_318 = _e1302;
                let _e1303 = localVisibility_u0028_f1_u003b_b1_u003b_vf3_u003b_vf3_u003b_f1_u003b_f1_u003b((&param_313), (&param_314), (&param_315), (&param_316), (&param_317), (&param_318));
                seen_1 = _e1303;
            }
            phi_9023_ = NO_SMOKE_SHADOWS;
            if !(NO_SMOKE_SHADOWS) {
                let _e1306 = lampMore[3u];
                phi_9023_ = (_e1306 <= 0.5f);
            }
            let _e1309 = phi_9023_;
            if _e1309 {
                local_57 = 1f;
            } else {
                let _e1311 = lampMore[3u];
                let _e1314 = world_1;
                let _e1315 = smokeBall;
                let _e1319 = smokeBall[3u];
                let _e1320 = toward;
                let _e1323 = source;
                let _e1326 = i_8;
                param_319 = _e1326;
                param_320 = (i32(_e1311) - 1i);
                param_321 = (((_e1314 + _e1315.xyz) + (_e1320 * _e1319)) - _e1323.xyz);
                let _e1327 = smokeLamp_u0028_i1_u003b_i1_u003b_vf3_u003b((&param_319), (&param_320), (&param_321));
                local_57 = _e1327;
            }
            let _e1328 = local_57;
            let _e1329 = seen_1;
            seen_1 = (_e1329 * _e1328);
            let _e1331 = seen_1;
            let _e1332 = attenuation;
            attenuation = (_e1332 * _e1331);
            lampHighlight = vec3<f32>(0f, 0f, 0f);
            let _e1334 = isArea;
            if _e1334 {
                let _e1335 = cone;
                let _e1337 = toward;
                if (dot(_e1335.xyz, _e1337) >= 0f) {
                    continue;
                }
                let _e1340 = delta_1;
                param_322 = _e1340;
                let _e1341 = areaSide_2;
                param_323 = _e1341.xyz;
                let _e1343 = areaRise_2;
                param_324 = _e1343.xyz;
                let _e1345 = areaIrradiance_u0028_vf3_u003b_vf3_u003b_vf3_u003b((&param_322), (&param_323), (&param_324));
                areaArriving = _e1345;
                let _e1346 = areaArriving;
                solidAngle_1 = length(_e1346);
                let _e1348 = solidAngle_1;
                if (_e1348 <= 0.000000001f) {
                    continue;
                }
                let _e1350 = areaArriving;
                let _e1351 = solidAngle_1;
                toward = (_e1350 / vec3(_e1351));
                let _e1354 = d2_;
                let _e1356 = solidAngle_1;
                let _e1359 = lampMore[2u];
                let _e1361 = attenuation;
                attenuation = (_e1361 * ((max(_e1354, 0.0001f) * _e1356) / _e1359));
                let _e1363 = n_20;
                let _e1364 = toward;
                areaUpright = dot(_e1363, _e1364);
                let _e1366 = litThrough;
                if !(_e1366) {
                    let _e1368 = solidAngle_1;
                    let _e1370 = areaUpright;
                    param_325 = _e1370;
                    param_326 = (_e1368 / 3.1415927f);
                    let _e1371 = areaAboveHorizon_u0028_f1_u003b_f1_u003b((&param_325), (&param_326));
                    areaRisen = _e1371;
                    let _e1372 = shadedBase;
                    param_327 = _e1372;
                    let _e1373 = metallic_5;
                    param_328 = _e1373;
                    let _e1374 = roughness_9;
                    param_329 = _e1374;
                    let _e1376 = settings_1[3u];
                    param_330 = _e1376;
                    let _e1377 = n_20;
                    param_331 = _e1377;
                    let _e1378 = v_12;
                    param_332 = _e1378;
                    let _e1379 = delta_1;
                    param_333 = _e1379;
                    let _e1380 = areaSide_2;
                    param_334 = _e1380.xyz;
                    let _e1382 = areaRise_2;
                    param_335 = _e1382.xyz;
                    let _e1384 = cone;
                    param_336 = _e1384.xyz;
                    let _e1386 = solidAngle_1;
                    param_337 = _e1386;
                    let _e1387 = areaHighlight_u0028_vf3_u003b_f1_u003b_f1_u003b_f1_u003b_vf3_u003b_vf3_u003b_vf3_u003b_vf3_u003b_vf3_u003b_vf3_u003b_f1_u003b((&param_327), (&param_328), (&param_329), (&param_330), (&param_331), (&param_332), (&param_333), (&param_334), (&param_335), (&param_336), (&param_337));
                    lampHighlight = _e1387;
                    let _e1388 = toward;
                    let _e1389 = n_20;
                    let _e1390 = areaUpright;
                    areaLeaning = (_e1388 - (_e1389 * _e1390));
                    let _e1393 = areaLeaning;
                    areaTilt = length(_e1393);
                    let _e1395 = areaTilt;
                    if (_e1395 > 0.00001f) {
                        let _e1397 = n_20;
                        let _e1398 = areaRisen;
                        let _e1400 = areaLeaning;
                        let _e1401 = areaRisen;
                        let _e1402 = areaRisen;
                        let _e1407 = areaTilt;
                        toward = ((_e1397 * _e1398) + (_e1400 * (sqrt(max(0f, (1f - (_e1401 * _e1402)))) / _e1407)));
                    }
                    settings_1[3u] = 0f;
                }
            }
            let _e1412 = isStrand;
            if _e1412 {
                let _e1413 = shadedBase;
                param_338 = _e1413;
                let _e1414 = roughness_9;
                param_339 = _e1414;
                let _e1416 = settings_1[3u];
                param_340 = _e1416;
                let _e1417 = strand;
                param_341 = _e1417;
                let _e1418 = v_12;
                param_342 = _e1418;
                let _e1419 = toward;
                param_343 = _e1419;
                let _e1420 = seen_1;
                param_344 = _e1420;
                let _e1421 = strandLight_u0028_vf3_u003b_f1_u003b_f1_u003b_vf3_u003b_vf3_u003b_vf3_u003b_f1_u003b((&param_338), (&param_339), (&param_340), (&param_341), (&param_342), (&param_343), (&param_344));
                reflected = _e1421;
            } else {
                let _e1422 = isSoft;
                if _e1422 {
                    let _e1423 = shadedBase;
                    param_345 = _e1423;
                    let _e1424 = roughness_9;
                    param_346 = _e1424;
                    let _e1426 = settings_1[3u];
                    param_347 = _e1426;
                    let _e1427 = scatter_2;
                    param_348 = _e1427;
                    let _e1428 = n_20;
                    param_349 = _e1428;
                    let _e1429 = smoothNormal_1;
                    param_350 = _e1429;
                    let _e1430 = v_12;
                    param_351 = _e1430;
                    let _e1431 = toward;
                    param_352 = _e1431;
                    let _e1432 = skinLight_u0028_vf3_u003b_f1_u003b_f1_u003b_vf3_u003b_vf3_u003b_vf3_u003b_vf3_u003b_vf3_u003b((&param_345), (&param_346), (&param_347), (&param_348), (&param_349), (&param_350), (&param_351), (&param_352));
                    let _e1433 = seen_1;
                    param_353 = _e1433;
                    let _e1434 = scatter_2;
                    param_354 = _e1434;
                    let _e1435 = skinShadow_u0028_f1_u003b_vf3_u003b((&param_353), (&param_354));
                    let _e1436 = seen_1;
                    reflected = (_e1432 * (_e1435 / vec3(max(_e1436, 0.00001f))));
                } else {
                    let _e1441 = shadedBase;
                    param_355 = _e1441;
                    let _e1442 = metallic_5;
                    param_356 = _e1442;
                    let _e1443 = roughness_9;
                    param_357 = _e1443;
                    let _e1445 = settings_1[3u];
                    param_358 = _e1445;
                    let _e1446 = n_20;
                    param_359 = _e1446;
                    let _e1447 = v_12;
                    param_360 = _e1447;
                    let _e1448 = toward;
                    param_361 = _e1448;
                    let _e1449 = directBrdf_u0028_vf3_u003b_f1_u003b_f1_u003b_f1_u003b_vf3_u003b_vf3_u003b_vf3_u003b((&param_355), (&param_356), (&param_357), (&param_358), (&param_359), (&param_360), (&param_361));
                    reflected = _e1449;
                }
            }
            let _e1450 = lampHighlight;
            let _e1451 = reflected;
            reflected = (_e1451 + _e1450);
            let _e1453 = translucent;
            if _e1453 {
                let _e1454 = farBase;
                let _e1455 = n_20;
                let _e1456 = toward;
                let _e1462 = reflected;
                reflected = (_e1462 + (_e1454 * (0.96f * max(-(dot(_e1455, _e1456)), 0f))));
            }
            let _e1464 = reflected;
            let _e1465 = intensity_1;
            let _e1468 = attenuation;
            let _e1471 = direct_1;
            direct_1 = (_e1471 + ((_e1464 * _e1465.xyz) * (_e1468 / 3.1415927f)));
            continue;
        } else {
            break;
        }
        continuing {
            let _e1473 = k_4;
            k_4 = (_e1473 + 1i);
        }
    }
    let _e1475 = isStrand;
    if _e1475 {
        let _e1476 = roughness_9;
        local_58 = max(_e1476, 0.8f);
    } else {
        let _e1478 = roughness_9;
        local_58 = _e1478;
    }
    let _e1479 = shadedBase;
    param_362 = _e1479;
    let _e1480 = metallic_5;
    param_363 = _e1480;
    let _e1481 = local_58;
    param_364 = _e1481;
    let _e1482 = ao_3;
    param_365 = _e1482;
    let _e1483 = n_20;
    param_366 = _e1483;
    let _e1484 = v_12;
    param_367 = _e1484;
    let _e1485 = indirectLight_u0028_vf3_u003b_f1_u003b_f1_u003b_f1_u003b_vf3_u003b_vf3_u003b_vf3_u003b((&param_362), (&param_363), (&param_364), (&param_365), (&param_366), (&param_367), (&param_368));
    let _e1486 = param_368;
    reflection_2 = _e1486;
    ambient_1 = _e1485;
    let _e1487 = translucent;
    if _e1487 {
        let _e1488 = n_20;
        let _e1490 = farBase;
        param_369 = _e1490;
        param_370 = 0f;
        param_371 = 1f;
        let _e1491 = ao_3;
        param_372 = _e1491;
        param_373 = -(_e1488);
        let _e1492 = v_12;
        param_374 = _e1492;
        let _e1493 = indirectLight_u0028_vf3_u003b_f1_u003b_f1_u003b_f1_u003b_vf3_u003b_vf3_u003b_vf3_u003b((&param_369), (&param_370), (&param_371), (&param_372), (&param_373), (&param_374), (&param_375));
        let _e1494 = param_375;
        mirrored = _e1494;
        behind_1 = _e1493;
        let _e1495 = behind_1;
        let _e1496 = mirrored;
        let _e1498 = ambient_1;
        ambient_1 = (_e1498 + (_e1495 - _e1496));
    }
    let _e1500 = shadedBase;
    param_376 = _e1500;
    let _e1501 = metallic_5;
    param_377 = _e1501;
    let _e1502 = ao_3;
    param_378 = _e1502;
    let _e1503 = n_20;
    param_379 = _e1503;
    let _e1504 = lightningLight_u0028_vf3_u003b_f1_u003b_f1_u003b_vf3_u003b((&param_376), (&param_377), (&param_378), (&param_379));
    flash_1 = _e1504;
    let _e1505 = debugView_u0028_();
    view_1 = _e1505;
    let _e1506 = view_1;
    if (_e1506 != 0i) {
        let _e1508 = direct_1;
        let _e1509 = flash_1;
        let _e1513 = unnamed.sun[3u];
        let _e1515 = ambient_1;
        let _e1516 = reflection_2;
        let _e1520 = unnamed.sun[3u];
        let _e1522 = reflection_2;
        let _e1525 = unnamed.sun[3u];
        let _e1527 = view_1;
        param_380 = _e1527;
        let _e1528 = base_8;
        param_381 = _e1528.xyz;
        let _e1530 = n_20;
        param_382 = _e1530;
        let _e1531 = roughness_9;
        param_383 = _e1531;
        param_384 = ((_e1508 + _e1509) * _e1513);
        param_385 = ((_e1515 - _e1516) * _e1520);
        param_386 = (_e1522 * _e1525);
        let _e1532 = shadow_3;
        param_387 = _e1532;
        let _e1533 = debugPixel_u0028_i1_u003b_vf3_u003b_vf3_u003b_f1_u003b_vf3_u003b_vf3_u003b_vf3_u003b_f1_u003b((&param_380), (&param_381), (&param_382), (&param_383), (&param_384), (&param_385), (&param_386), (&param_387));
        return _e1533;
    }
    let _e1534 = flash_1;
    let _e1535 = ambient_1;
    ambient_1 = (_e1535 + _e1534);
    let _e1537 = direct_1;
    let _e1538 = ambient_1;
    let _e1540 = emission;
    param_388 = ((_e1537 + _e1538) + _e1540);
    let _e1542 = applyHaze_u0028_vf3_u003b((&param_388));
    let _e1545 = unnamed.sun[3u];
    radiance = (_e1542 * _e1545);
    let _e1548 = surfaceMode[1u];
    if (_e1548 > 0.5f) {
        let _e1550 = radiance;
        let _e1553 = clamp(_e1550, vec3(0f), vec3(65504f));
        let _e1555 = base_8[3u];
        return vec4<f32>(_e1553.x, _e1553.y, _e1553.z, _e1555);
    }
    let _e1560 = radiance;
    param_389 = _e1560;
    let _e1561 = linearToSrgb_u0028_vf3_u003b((&param_389));
    let _e1563 = base_8[3u];
    return vec4<f32>(_e1561.x, _e1561.y, _e1561.z, _e1563);
}

fn main_1() {
    var kind: f32;
    var path_1: vec3<f32>;
    var dist_1: f32;
    var ray_2: vec3<f32>;
    var light_9: f32;
    var ndc_8: vec2<f32>;
    var view_2: i32;
    var local_59: vec4<f32>;
    var param_390: vec3<f32>;
    var param_391: f32;
    var param_392: vec3<f32>;
    var param_393: vec2<f32>;
    var local_60: vec4<f32>;
    var param_394: i32;
    var param_395: vec3<f32>;
    var param_396: vec3<f32>;
    var param_397: f32;
    var param_398: vec3<f32>;
    var param_399: vec3<f32>;
    var param_400: vec3<f32>;
    var param_401: f32;
    var base_9: vec4<f32>;
    var n_21: vec3<f32>;
    var h_8: vec3<f32>;
    var rgb: vec3<f32>;
    var shadow_4: f32;
    var param_402: vec3<f32>;
    var param_403: vec3<f32>;
    var param_404: vec3<f32>;
    var param_405: vec2<f32>;
    var param_406: f32;
    var daylight: f32;
    var skyTerm: vec3<f32>;
    var param_407: vec3<f32>;
    var param_408: vec3<f32>;
    var param_409: vec3<f32>;
    var param_410: i32;
    var param_411: vec3<f32>;
    var param_412: vec3<f32>;
    var param_413: f32;
    var param_414: vec3<f32>;
    var param_415: vec3<f32>;
    var param_416: vec3<f32>;
    var param_417: f32;
    var time_1: f32;
    var plane_13: vec2<f32>;
    var detail: f32;
    var param_418: vec2<f32>;
    var mottling: f32;
    var param_419: vec2<f32>;
    var local_61: f32;
    var flashDist: f32;
    var heat: f32;
    var p_16: vec2<f32>;
    var wave_1: f32;
    var param_420: vec2<f32>;
    var swell: f32;
    var wn: vec3<f32>;
    var r_4: vec3<f32>;
    var fresnel_1: f32;
    var glint: f32;
    var c_11: vec3<f32>;
    var param_421: vec2<f32>;
    var ambient_2: vec3<f32>;
    var direct_2: vec3<f32>;
    var wet_1: f32;
    var param_422: vec2<f32>;
    var sheen: f32;
    var air_1: f32;
    var airColor_1: vec3<f32>;
    var param_423: f32;
    var param_424: f32;
    var param_425: vec3<f32>;
    var param_426: vec2<f32>;
    var phi_9509_: bool;
    var phi_9906_: bool;

    lightDepth = 0f;
    shadowOffset = vec3<f32>(0f, 0f, 0f);
    smokeBall = vec4<f32>(0f, 0f, 0f, 0f);
    snowCover = 0f;
    let _e492 = gl_FragCoord_1;
    let _e495 = unnamed.pixelToNdc;
    let _e499 = unnamed.pixelToNdc;
    let _e501 = ((_e492.xy * _e495.xy) + _e499.zw);
    let _e504 = unnamed.drawTransmission[3u];
    screenPosition = vec4<f32>(_e501.x, _e501.y, 1f, _e504);
    let _e509 = unnamed.drawMaterial;
    surfaceMode = _e509;
    let _e511 = unnamed.drawFactors;
    metalRoughOcclusion = _e511;
    let _e513 = unnamed.drawRegion;
    mapRegion = _e513;
    let _e515 = surfaceMode[0u];
    kind = _e515;
    let _e516 = kind;
    if (_e516 == 8f) {
        let _e518 = physicalColor_u0028_();
        pixel = _e518;
        let _e519 = debugView_u0028_();
        if (_e519 == 0i) {
            let _e521 = softEdge_u0028_();
            let _e523 = pixel[3u];
            pixel[3u] = (_e523 * _e521);
        }
        return;
    }
    let _e526 = world_1;
    let _e528 = unnamed.camera;
    path_1 = (_e526 - _e528.xyz);
    let _e531 = path_1;
    dist_1 = max(0.001f, length(_e531));
    let _e534 = path_1;
    let _e535 = dist_1;
    ray_2 = (_e534 / vec3(_e535));
    let _e538 = ray_2;
    let _e540 = unnamed.sun;
    light_9 = max(0f, dot(_e538, _e540.xyz));
    let _e544 = screenPosition;
    let _e547 = screenPosition[2u];
    ndc_8 = (_e544.xy / vec2(_e547));
    let _e550 = debugView_u0028_();
    view_2 = _e550;
    let _e551 = kind;
    if (_e551 == 7f) {
        let _e553 = view_2;
        if (_e553 == 0i) {
            let _e555 = ray_2;
            param_390 = _e555;
            let _e556 = light_9;
            param_391 = _e556;
            let _e557 = sky_u0028_vf3_u003b_f1_u003b((&param_390), (&param_391));
            param_392 = _e557;
            let _e558 = ndc_8;
            param_393 = _e558;
            let _e559 = grade_u0028_vf3_u003b_vf2_u003b((&param_392), (&param_393));
            local_59 = vec4<f32>(_e559.x, _e559.y, _e559.z, 1f);
        } else {
            let _e564 = view_2;
            let _e565 = (_e564 == 5i);
            phi_9509_ = _e565;
            if !(_e565) {
                let _e567 = view_2;
                let _e569 = view_2;
                phi_9509_ = ((_e567 > 9i) && (_e569 != 12i));
            }
            let _e573 = phi_9509_;
            if _e573 {
                let _e574 = view_2;
                param_394 = _e574;
                param_395 = vec3<f32>(0f, 0f, 0f);
                param_396 = vec3<f32>(0f, 0f, 0f);
                param_397 = 1f;
                param_398 = vec3<f32>(0f, 0f, 0f);
                param_399 = vec3<f32>(0f, 0f, 0f);
                param_400 = vec3<f32>(0f, 0f, 0f);
                param_401 = 1f;
                let _e575 = debugPixel_u0028_i1_u003b_vf3_u003b_vf3_u003b_f1_u003b_vf3_u003b_vf3_u003b_vf3_u003b_f1_u003b((&param_394), (&param_395), (&param_396), (&param_397), (&param_398), (&param_399), (&param_400), (&param_401));
                local_60 = _e575;
            } else {
                local_60 = vec4<f32>(0f, 0f, 0f, 1f);
            }
            let _e576 = local_60;
            local_59 = _e576;
        }
        let _e577 = local_59;
        pixel = _e577;
        return;
    }
    let _e578 = albedo_1;
    let _e579 = coord_1;
    let _e580 = textureSample(atlasTexture, atlasSampler, _e579);
    base_9 = (_e578 * _e580);
    let _e582 = surfaceNormal_1;
    n_21 = normalize(_e582);
    let _e585 = unnamed.sun;
    let _e587 = ray_2;
    h_8 = normalize((_e585.xyz - _e587));
    let _e590 = base_9;
    rgb = _e590.xyz;
    let _e592 = world_1;
    let _e593 = dpdx(_e592);
    let _e594 = world_1;
    let _e595 = dpdy(_e594);
    let _e597 = gl_FragCoord_1[2u];
    let _e598 = dpdx(_e597);
    let _e600 = gl_FragCoord_1[2u];
    let _e601 = dpdy(_e600);
    let _e603 = n_21;
    param_402 = _e603;
    param_403 = _e593;
    param_404 = _e595;
    param_405 = vec2<f32>(_e598, _e601);
    param_406 = 0f;
    let _e604 = sunVisibility_u0028_vf3_u003b_vf3_u003b_vf3_u003b_vf2_u003b_f1_u003b((&param_402), (&param_403), (&param_404), (&param_405), (&param_406));
    shadow_4 = _e604;
    let _e605 = n_21;
    let _e607 = unnamed.sun;
    daylight = max(0f, dot(_e605, _e607.xyz));
    let _e611 = view_2;
    if (_e611 != 0i) {
        let _e614 = n_21[1u];
        skyTerm = mix(vec3<f32>(0.35f, 0.3f, 0.34f), vec3<f32>(0.67f, 0.774f, 0.924f), vec3((0.5f + (0.5f * _e614))));
        let _e619 = rgb;
        param_407 = _e619;
        let _e620 = srgbToLinear_u0028_vf3_u003b((&param_407));
        let _e621 = rgb;
        let _e623 = daylight;
        let _e625 = shadow_4;
        param_408 = clamp((((_e621 * vec3<f32>(1.04f, 0.66f, 0.314f)) * _e623) * _e625), vec3(0f), vec3(1f));
        let _e630 = srgbToLinear_u0028_vf3_u003b((&param_408));
        let _e631 = rgb;
        let _e632 = skyTerm;
        param_409 = clamp((_e631 * _e632), vec3(0f), vec3(1f));
        let _e637 = srgbToLinear_u0028_vf3_u003b((&param_409));
        let _e638 = view_2;
        param_410 = _e638;
        param_411 = _e620;
        let _e639 = n_21;
        param_412 = _e639;
        param_413 = 1f;
        param_414 = _e630;
        param_415 = _e637;
        param_416 = vec3<f32>(0f, 0f, 0f);
        let _e640 = shadow_4;
        param_417 = _e640;
        let _e641 = debugPixel_u0028_i1_u003b_vf3_u003b_vf3_u003b_f1_u003b_vf3_u003b_vf3_u003b_vf3_u003b_f1_u003b((&param_410), (&param_411), (&param_412), (&param_413), (&param_414), (&param_415), (&param_416), (&param_417));
        pixel = _e641;
        return;
    }
    let _e644 = unnamed.camera[3u];
    time_1 = _e644;
    let _e645 = world_1;
    let _e648 = world_1[1u];
    plane_13 = (_e645.xz + (vec2<f32>(0.371f, 1.033f) * _e648));
    let _e651 = plane_13;
    param_418 = floor((_e651 * 24f));
    let _e654 = hash21_u0028_vf2_u003b((&param_418));
    detail = (_e654 - 0.5f);
    let _e656 = plane_13;
    param_419 = (_e656 * 2.4f);
    let _e658 = noise2_u0028_vf2_u003b((&param_419));
    mottling = (_e658 - 0.5f);
    let _e660 = detail;
    let _e663 = mottling;
    local_61 = ((1f + (0.094f * _e660)) + (0.115f * _e663));
    let _e666 = world_1;
    let _e668 = unnamed.drawFlash;
    flashDist = length((_e666 - _e668.xyz));
    let _e674 = unnamed.drawFlash[3u];
    let _e675 = flashDist;
    let _e676 = flashDist;
    heat = (_e674 / (1f + ((_e675 * _e676) * 0.11f)));
    let _e681 = kind;
    if (_e681 == 2f) {
        let _e683 = world_1;
        p_16 = _e683.xz;
        let _e685 = p_16;
        let _e687 = time_1;
        let _e689 = time_1;
        param_420 = ((_e685 * vec2<f32>(1.9f, 9f)) + vec2<f32>((_e687 * 0.55f), (_e689 * 0.87f)));
        let _e693 = noise2_u0028_vf2_u003b((&param_420));
        wave_1 = _e693;
        let _e695 = p_16[1u];
        let _e698 = p_16[0u];
        let _e701 = time_1;
        swell = sin((((_e695 * 5f) + (_e698 * 2.1f)) + (_e701 * 2.4f)));
        let _e705 = swell;
        let _e707 = wave_1;
        let _e711 = wave_1;
        let _e714 = swell;
        wn = normalize(vec3<f32>(((0.07f * _e705) + (0.14f * (_e707 - 0.5f))), 1f, ((0.21f * (_e711 - 0.5f)) + (0.038f * _e714))));
        let _e719 = ray_2;
        let _e720 = wn;
        r_4 = reflect(_e719, _e720);
        let _e722 = wn;
        let _e723 = ray_2;
        fresnel_1 = (0.14f + (0.78f * pow((1f - clamp(dot(_e722, -(_e723)), 0f, 1f)), 3f)));
        let _e731 = r_4;
        let _e733 = unnamed.sun;
        glint = pow(max(dot(_e731, _e733.xyz), 0f), 138f);
        let _e738 = rgb;
        let _e739 = wave_1;
        let _e744 = unnamed.fog;
        let _e747 = r_4[1u];
        let _e752 = fresnel_1;
        c_11 = mix((_e738 * (0.63f + (_e739 * 0.17f))), mix(_e744.xyz, vec3<f32>(0.25f, 0.49f, 0.61f), vec3(clamp((_e747 * 1.9f), 0f, 1f))), vec3(_e752));
        let _e755 = c_11;
        let _e756 = shadow_4;
        let _e760 = glint;
        let _e762 = light_9;
        let _e767 = shadow_4;
        c_11 = ((_e755 * (0.55f + (0.45f * _e756))) + ((vec3<f32>(1f, 0.725f, 0.386f) * ((_e760 * 2.1f) + (0.22f * pow(_e762, 9f)))) * _e767));
    } else {
        let _e770 = kind;
        if (_e770 == 3f) {
            let _e772 = rgb;
            c_11 = ((_e772 * 1.63f) + vec3<f32>(0.07f, 0.044f, 0.008f));
        } else {
            let _e775 = kind;
            if (_e775 == 5f) {
                let _e777 = rgb;
                let _e778 = shadow_4;
                let _e782 = heat;
                c_11 = ((_e777 * (0.76f + (0.24f * _e778))) + ((vec3<f32>(1f, 0.725f, 0.386f) * _e782) * 0.93f));
            } else {
                let _e786 = kind;
                if (_e786 == 6f) {
                    let _e788 = plane_13;
                    param_421 = (_e788 * vec2<f32>(3f, 29f));
                    let _e790 = noise2_u0028_vf2_u003b((&param_421));
                    let _e793 = local_61;
                    local_61 = (_e793 + (0.13f * (_e790 - 0.5f)));
                }
                let _e796 = n_21[1u];
                ambient_2 = mix(vec3<f32>(0.35f, 0.3f, 0.34f), vec3<f32>(0.67f, 0.774f, 0.924f), vec3((0.5f + (0.5f * _e796))));
                let _e802 = world_1[1u];
                let _e806 = ambient_2;
                ambient_2 = (_e806 * (0.84f + (0.16f * smoothstep(0f, 1.3f, _e802))));
                let _e808 = daylight;
                direct_2 = (vec3<f32>(1.04f, 0.66f, 0.314f) * _e808);
                let _e810 = kind;
                if (_e810 == 1f) {
                    let _e812 = light_9;
                    let _e815 = direct_2;
                    direct_2 = (_e815 + (vec3<f32>(0.35f, 0.25375f, 0.1351f) * pow(_e812, 3.5f)));
                    let _e817 = ambient_2;
                    ambient_2 = (_e817 * vec3<f32>(0.94f, 1.04f, 0.9f));
                }
                let _e819 = ray_2;
                let _e821 = n_21;
                let _e825 = dist_1;
                let _e829 = ambient_2;
                ambient_2 = (_e829 + ((vec3<f32>(0.122f, 0.114f, 0.106f) * max(dot(-(_e819), _e821), 0f)) * (1f - smoothstep(1f, 8f, _e825))));
                let _e831 = rgb;
                let _e832 = ambient_2;
                let _e833 = shadow_4;
                let _e834 = direct_2;
                let _e838 = local_61;
                c_11 = ((_e831 * (_e832 + (_e834 * _e833))) * _e838);
                let _e840 = kind;
                let _e841 = (_e840 == 4f);
                phi_9906_ = _e841;
                if _e841 {
                    let _e843 = n_21[1u];
                    phi_9906_ = (_e843 > 0.8f);
                }
                let _e846 = phi_9906_;
                if _e846 {
                    let _e847 = world_1;
                    param_422 = (_e847.xz * 0.54f);
                    let _e850 = noise2_u0028_vf2_u003b((&param_422));
                    let _e851 = mottling;
                    wet_1 = smoothstep(0.31f, 0.64f, (_e850 + (_e851 * 0.16f)));
                    let _e855 = n_21;
                    let _e856 = ray_2;
                    sheen = pow((1f - min(1f, abs(dot(_e855, _e856)))), 3f);
                    let _e862 = wet_1;
                    let _e865 = c_11;
                    c_11 = (_e865 * (1f - (0.23f * _e862)));
                    let _e867 = wet_1;
                    let _e869 = sheen;
                    let _e871 = detail;
                    let _e875 = c_11;
                    c_11 = (_e875 + (((vec3<f32>(0.23f, 0.273f, 0.292f) * _e867) * _e869) * (0.75f + (_e871 * 0.32f))));
                    let _e877 = shadow_4;
                    let _e879 = n_21;
                    let _e880 = h_8;
                    let _e882 = mottling;
                    let _e888 = wet_1;
                    let _e892 = c_11;
                    c_11 = (_e892 + (((vec3<f32>(1f, 0.725f, 0.386f) * _e877) * pow(max((dot(_e879, _e880) + (0.022f * _e882)), 0f), 74f)) * (0.1f + (0.64f * _e888))));
                }
                let _e894 = heat;
                let _e895 = rgb;
                let _e899 = c_11;
                c_11 = (_e899 + (((_e895 + vec3<f32>(0.22f, 0.22f, 0.22f)) * _e894) * vec3<f32>(1.45f, 0.57f, 0.12f)));
                let _e901 = shadow_4;
                let _e903 = ray_2;
                let _e904 = n_21;
                let _e911 = light_9;
                let _e913 = c_11;
                c_11 = (_e913 + (((vec3<f32>(0.26f, 0.146f, 0.07f) * _e901) * pow(max((1f - abs(dot(_e903, _e904))), 0f), 3f)) * _e911));
            }
        }
    }
    let _e917 = unnamed.fog[3u];
    let _e919 = dist_1;
    let _e924 = world_1[1u];
    air_1 = (1f - exp(((-(_e917) * max(0f, (_e919 - 3f))) * (0.86f + (0.14f * clamp((1f - (_e924 * 0.05f)), 0f, 1f))))));
    let _e933 = light_9;
    param_423 = _e933;
    let _e934 = hazeColor_u0028_f1_u003b((&param_423));
    airColor_1 = _e934;
    let _e935 = c_11;
    let _e936 = airColor_1;
    let _e937 = air_1;
    c_11 = mix(_e935, _e936, vec3(_e937));
    let _e940 = light_9;
    param_424 = _e940;
    let _e941 = hazeGlow_u0028_f1_u003b((&param_424));
    let _e942 = air_1;
    let _e945 = c_11;
    c_11 = (_e945 + (_e941 * (_e942 + 0.055f)));
    let _e947 = c_11;
    param_425 = _e947;
    let _e948 = ndc_8;
    param_426 = _e948;
    let _e949 = grade_u0028_vf3_u003b_vf2_u003b((&param_425), (&param_426));
    let _e951 = base_9[3u];
    let _e952 = softEdge_u0028_();
    pixel = vec4<f32>(_e949.x, _e949.y, _e949.z, (_e951 * _e952));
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
